# Asset policy (rule #1)

**Nothing from the game is ever stored in this repository.** This includes executable bytes, disassembly, strings, models, textures, shaders, audio, archives, screenshots and conversions. The rule applies to source literals, documentation and test fixtures as well as standalone files. Use synthetic inputs for tests.

## What belongs here

The public tree contains the launcher source and build script, project artwork, GitHub configuration, documentation and license. The banner and muffin icons are project artwork. Game art displayed by the launcher comes from the user’s own installation.

Keep game files, saves, shader caches, logs and built packages outside version control. The launcher stores runtime data under `%LOCALAPPDATA%\ItsNotPasttelito\larp\` in `data`, `cache` and `logs`. The release workflow downloads the official larp FULL package, checks its SHA-256 and bundles its runtime with the launcher in the release ZIP. Engine binaries and vendor DLLs belong in that ZIP.

## How CI checks tracked files

The PowerShell **Asset policy** step checks every path from `git ls-files`. It allows `.cs`, `.xaml`, `.md`, `.txt`, `.yml`, `.yaml`, `.json`, `.ps1` and `.cmd`, plus the filenames `.gitignore`, `.gitattributes` and `LICENSE`. These files may be at most 1 MiB. Review their contents for game material even when the extension passes. [CI workflow](../.github/workflows/ci.yml)

The only image paths on the allowlist are:

- `assets/banner.jpg`
- `assets/icon-256.png`
- `launcher-pasttelito/assets/ItsNotPasttelito.png`
- `launcher-pasttelito/assets/ItsNotPasttelito.ico`
- `launcher-pasttelito/assets/icon-256.png`
- `launcher-pasttelito/avatares/avatar1.jpg` … `avatar8.jpg` (the profile photos the launcher offers)

## If game material enters history

Notify the maintainers so they can remove it from the affected history and coordinate fresh clones. Deleting a file in a later commit leaves its earlier contents accessible.
