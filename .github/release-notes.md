## ItsNotPasttelito VI {TAG}

**ItsNotPasttelito VI** is a Windows launcher for `victory.exe`, an experimental compatibility layer
(a fork of [VIctory-NVIDIA](https://github.com/trustno1-coder/VIctory-NVIDIA)). It runs **your own copy**
of the game's Xbox Series files on a PC. **No game files are included.**

### Download

`ItsNotPasttelito-VI-{TAG}.zip` (below, under *Assets*) holds:

- `ItsNotPasttelito VI.exe` — the launcher (settings, DLSS, frame generation, shaders, updates, save backups);
- `victory.exe` — the compatibility layer the launcher starts (it is what runs the game);
- `README.md` and `LICENSE` (GPL-3.0-or-later).

Unzip it into a folder of its own (for example Documents — **not** `C:\Program Files`), keep both
`.exe` files together and open `ItsNotPasttelito VI.exe`. Later versions install themselves from
the launcher (**Settings → Updates**); your settings, saves and shaders are kept.

### "Windows protected your PC" (the blue SmartScreen screen)

The `.exe` files are **not signed with a Microsoft code-signing certificate**, so Windows SmartScreen
may show a blue warning the first time. Click **More info → Run anyway**. This is normal for
unsigned software and does not mean the file is harmful.

What you can check instead:

- This release was **built by GitHub Actions** from this repository's public source code, with a
  **GitHub build attestation**: `gh attestation verify ItsNotPasttelito-VI-{TAG}.zip --repo {REPO}`
  (or see the *Attestations* page of this repository).
- SHA-256 of the zip: `{SHA256}`
- Or build it yourself from the source (see the README).

### Requirements

Windows 10/11 64-bit, an NVIDIA RTX card (RTX 40/50 for DLSS frame generation), 32 GB of RAM
recommended, an SSD, hardware-accelerated GPU scheduling on, and your own copy of the game's
Xbox Series files (v1.0.2.1). Experimental: expect slow first runs while shaders are made,
missing or dark parts in some scenes, and crashes.

### Credits

Marvisak/VIctory (the original project), trustno1-coder/VIctory-NVIDIA (the base of `victory.exe`),
readmet3xt-lab/foxhound, fxceless and every contributor named in the README. NVIDIA DLSS and AMD
FSR 3 are downloaded from their official sources only if you accept, under their own licences.
