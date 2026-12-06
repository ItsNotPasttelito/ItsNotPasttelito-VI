# vX.Y.Z

## What's new

<!-- List the launcher changes players will notice. Include save migration details when relevant. -->

## Fixed

<!-- Describe the symptoms addressed in this release. -->

## Known issues

<!-- List issues verified for this launcher and larp version. -->
See [larp troubleshooting](https://github.com/gamingwithhomie/larp/blob/v1.1.6/docs/troubleshooting-and-crashes.md).

## Download

Extract **ItsNotPasttelito-VI-X.Y.Z.zip** into a writable folder and open `ItsNotPasttelito VI.exe`. Keep the adjacent `larp\` folder intact.

**SHA-256 of the launcher ZIP:** `<insert published ZIP hash>`

This release bundles the runtime from `larp-v1.1.6-windows-nvidia-FULL.zip` (commit `c048b3a`, GPL-3.0-or-later). The release workflow verifies the upstream archive’s SHA-256 before packaging. [larp source](https://github.com/gamingwithhomie/larp/tree/v1.1.6)

> [!NOTE]
> Windows SmartScreen may warn on first launch because the executable is unsigned. Check the SHA-256 of the launcher ZIP above before running it, or build the launcher from source.

## Requirements

- Windows 10 or 11 x64 and a dedicated DirectX 12 Ultimate GPU with hardware ray tracing and Shader Model 6.6. This release uses larp’s Windows NVIDIA package.
- Your legally obtained, unpacked Xbox Series v1.0.2.1 game, including `game_scarlett_master.exe`, its `.rpf` archives and texture database.
