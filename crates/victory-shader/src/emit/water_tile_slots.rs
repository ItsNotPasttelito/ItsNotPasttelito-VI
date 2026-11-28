//! The water light's tile lists on a host of 32-lane waves: one list slot a lane.
//!
//! The volumetric transmission tile-generation compute program puts every water
//! tile into one of two lists: tiles without local lights from the front, tiles
//! with local lights from the back. On a 64-lane console wave the program
//! reserves slots for the whole wave at once (lane 0 adds the wave's count to
//! the list counter, and each lane takes its rank on top of the returned base).
//! Run as two 32-lane host waves, the second half's rank depends on exchanging
//! the first half's lane mask across group memory; on 32-lane GPUs the second
//! half can overwrite slots written by the first half, leaving dark 16x16 water
//! patches without light.
//!
//! Here every active lane takes its own slot directly via an atomic add of 1
//! to the counter. Every slot is still allocated once and final counters match;
//! only intra-wave ordering differs, which nothing depends on. No lane mask,
//! first-lane broadcast, or inter-half exchange remains in the two appends.
//!
//! The rewrite operates directly on the console program's bytecode before
//! translation: the original instructions (atomic add, waits, size load) move
//! to the front of each append and the remainder is padded with no-ops so all
//! branch targets and subsequent code stay at identical offsets.
//!
//! Enabled by default on 32-lane hosts; `VICTORY_WATER_TILE_SLOTS=0` disables it.

use crate::native::{HwStage, NativeProgram};

/// The container's digest (bytes 4..20 of the container).
pub(super) const CONTAINER: [u8; 16] = [
    0xf5, 0xd1, 0x0c, 0xde, 0x74, 0x33, 0x37, 0x82, 0xf3, 0x0f, 0x9b, 0xb5, 0x56, 0xc0, 0x73, 0xd4,
];
/// The program's length and the FNV-1a hash of its bytes.
const BYTES: usize = 2112;
const CODE: u64 = 0x377a_8d97_4fb8_631f;

/// `v_mov_b32 v5, 0` (its source becomes the constant 1) and an `s_nop`.
const MOVE_ZERO: usize = 0x6c4;
const NOP: usize = 0x6d8;

/// An append: where it is, and the pieces of it that stay, in order.
struct Append {
    body: std::ops::Range<usize>,
    kept: &'static [std::ops::Range<usize>],
}

/// Tiles without local lights: `buffer_atomic_add v5, .., 0 glc`, `s_waitcnt vmcnt(0)`.
const FRONT: Append = Append { body: 0x6a8..0x704, kept: &[0x6dc..0x6e4, 0x6f0..0x6f4] };
/// Tiles with local lights: `buffer_atomic_add v5, .., offset:32 glc`, the load of the list's size,
/// `s_waitcnt vmcnt(0)`, `s_waitcnt lgkmcnt(0)`. The reversal of the slot that follows stays.
const BACK: Append = Append {
    body: 0x70c..0x774,
    kept: &[0x740..0x748, 0x74c..0x754, 0x75c..0x760, 0x770..0x774],
};

pub(super) fn on() -> bool {
    std::env::var_os("VICTORY_WATER_TILE_SLOTS").is_none_or(|v| v != "0")
}

fn fnv(bytes: &[u8]) -> u64 {
    bytes
        .iter()
        .fold(0xcbf2_9ce4_8422_2325, |h, &b| (h ^ u64::from(b)).wrapping_mul(0x0000_0100_0000_01b3))
}

/// Whether `native` is the program this rewrite knows byte for byte.
fn known(native: &NativeProgram) -> bool {
    native.stage == HwStage::Cs && native.wave64 && native.code.len() == BYTES && fnv(&native.code) == CODE
}

/// Rewrites the two appends of the known program; any other program is left as it is.
/// Returns whether it changed the program.
pub(super) fn rewrite(native: &mut NativeProgram) -> bool {
    if !known(native) {
        return false;
    }
    rewrite_appends(&mut native.code);
    true
}

fn rewrite_appends(code: &mut [u8]) {
    let before = code.to_vec();
    let mut one: [u8; 4] = before[MOVE_ZERO..MOVE_ZERO + 4].try_into().expect("four bytes");
    // The source operand's nine bits: 0x80 is the constant 0, 0x81 the constant 1.
    one[0] |= 1;
    let nop: [u8; 4] = before[NOP..NOP + 4].try_into().expect("four bytes");
    for append in [FRONT, BACK] {
        let mut new = one.to_vec();
        for piece in append.kept {
            new.extend_from_slice(&before[piece.clone()]);
        }
        let body = &mut code[append.body];
        debug_assert!(new.len() <= body.len() && body.len().is_multiple_of(4));
        body[..new.len()].copy_from_slice(&new);
        for word in body[new.len()..].chunks_exact_mut(4) {
            word.copy_from_slice(&nop);
        }
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    /// A program of the known length with the two instructions the rewrite copies and marks
    /// in the pieces it keeps, so the result can be read back piece by piece.
    fn stand_in() -> Vec<u8> {
        let mut code = vec![0xaa; BYTES];
        code[MOVE_ZERO..MOVE_ZERO + 4].copy_from_slice(&0x7e0a_0280u32.to_le_bytes());
        code[NOP..NOP + 4].copy_from_slice(&0xbf80_0000u32.to_le_bytes());
        for (n, piece) in FRONT.kept.iter().chain(BACK.kept).enumerate() {
            code[piece.clone()].fill(n as u8 + 1);
        }
        code
    }

    #[test]
    fn another_program_is_left_as_it_is() {
        let code = stand_in();
        let mut native = NativeProgram {
            stage: HwStage::Cs,
            wave64: true,
            vgprs: 32,
            layout: Vec::new(),
            used: Vec::new(),
            io: crate::native::StageIo::Cs(crate::native::ComputeIo { rsrc2: 0, threads: [8, 8, 1] }),
            code: code.clone(),
        };
        assert!(!rewrite(&mut native));
        assert_eq!(native.code, code);
    }

    #[test]
    fn an_append_becomes_one_add_a_lane_and_keeps_its_length() {
        let before = stand_in();
        let mut code = before.clone();
        let one = 0x7e0a_0281u32.to_le_bytes();
        let nop = 0xbf80_0000u32.to_le_bytes();
        rewrite_appends(&mut code);
        assert_eq!(code.len(), before.len());
        // Front: the move of 1, the add (8 bytes of mark 1), the wait (4 bytes of mark 2).
        assert_eq!(&code[0x6a8..0x6ac], &one);
        assert_eq!(&code[0x6ac..0x6b4], &[1; 8]);
        assert_eq!(&code[0x6b4..0x6b8], &[2; 4]);
        assert!(code[0x6b8..0x704].chunks_exact(4).all(|w| w == nop));
        // Back: the move, the add (mark 3), the size (mark 4), the two waits (marks 5, 6).
        assert_eq!(&code[0x70c..0x710], &one);
        assert_eq!(&code[0x710..0x718], &[3; 8]);
        assert_eq!(&code[0x718..0x720], &[4; 8]);
        assert_eq!(&code[0x720..0x724], &[5; 4]);
        assert_eq!(&code[0x724..0x728], &[6; 4]);
        assert!(code[0x728..0x774].chunks_exact(4).all(|w| w == nop));
        // Nothing outside the two appends moved.
        assert_eq!(&code[..0x6a8], &before[..0x6a8]);
        assert_eq!(&code[0x704..0x70c], &before[0x704..0x70c]);
        assert_eq!(&code[0x774..], &before[0x774..]);
    }
}
