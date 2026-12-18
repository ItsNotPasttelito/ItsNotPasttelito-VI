# vX.Y.Z

## What's new

<!-- List the launcher changes players will notice. Include save migration details when relevant. -->

## Fixed

<!-- Describe the symptoms addressed in this release. -->

## Known issues

<!-- List issues verified for the launcher and engine versions tested. -->

## Download

Extract **ItsNotPasttelito-VI-X.Y.Z.zip** into a writable folder and open `ItsNotPasttelito VI.exe`. Keep the adjacent `engine-files\` folder intact.

The ZIP contains no game engine. Upgrading keeps your existing `larp\` folder beside the launcher.

[larp v0.6.3](https://github.com/larp-more-better/larp-more-better/releases/tag/v0.6.3) uses one download for NVIDIA and AMD. To change key bindings, edit `bindings.ini` in the active engine folder before starting the game.

Select your game. In **Settings → Game engine**, choose larp, Vodka or your own GitHub repository and download the version you want. The launcher downloads it directly from the engine’s GitHub releases and checks its SHA-256. If you press **PLAY** without an engine selected, choose Vodka or larp on the card and click **Download and use**. **Another engine or repository…** opens those settings.

**SHA-256 of the launcher ZIP:** `<insert published ZIP hash>`

The ZIP includes only the unchanged NVIDIA, AMD and Microsoft support files from [`larp-more-better-v0.6.3-universal.zip`](https://github.com/larp-more-better/larp-more-better/releases/download/v0.6.3/larp-more-better-v0.6.3-universal.zip) in `engine-files\bin\`. Vodka needs these files but doesn’t ship them. `engine-files\menu\` contains ViceHook and Kerosene, both off by default. The release workflow verifies the upstream archive’s SHA-256 before packaging.

> [!NOTE]
> Windows SmartScreen may warn on first launch because the executable is unsigned. Check the SHA-256 of the launcher ZIP above before running it, or build the launcher from source.

## Requirements

- Windows 10 or 11 x64 and a dedicated DirectX 12 Ultimate GPU with hardware ray tracing and Shader Model 6.6.
- Your legally obtained, unpacked Xbox Series v1.0.2.1 game, including `game_scarlett_master.exe`, its `.rpf` archives and texture database.
