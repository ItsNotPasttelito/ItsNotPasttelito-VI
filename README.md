English | [Español](README.es.md)

<p align="center">
  <img src="assets/banner.jpg" alt="ItsNotPasttelito VI" width="100%">
</p>

<p align="center"><strong>Play the Xbox Series version of Grand Theft Auto VI on your Windows PC, with your own game files.</strong></p>

<p align="center">
  <a href="https://github.com/ItsNotPasttelito/ItsNotPasttelito-VI/blob/main/LICENSE"><img src="https://img.shields.io/github/license/ItsNotPasttelito/ItsNotPasttelito-VI" alt="License: GPL-3.0"></a>
  <a href="https://github.com/ItsNotPasttelito/ItsNotPasttelito-VI/releases/latest"><img src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D6" alt="Windows 10 | 11"></a>
  <a href="https://github.com/ItsNotPasttelito/ItsNotPasttelito-VI/releases/latest"><img src="https://img.shields.io/github/v/release/ItsNotPasttelito/ItsNotPasttelito-VI" alt="Latest release"></a>
  <a href="https://github.com/ItsNotPasttelito/ItsNotPasttelito-VI/stargazers"><img src="https://img.shields.io/github/stars/ItsNotPasttelito/ItsNotPasttelito-VI" alt="GitHub stars"></a>
  <a href="https://github.com/ItsNotPasttelito/ItsNotPasttelito-VI/releases"><img src="https://img.shields.io/github/downloads/ItsNotPasttelito/ItsNotPasttelito-VI/total" alt="Downloads"></a>
</p>

> ⭐ **If this helped you, please give the repo a star.** It's free, and it helps more people find it.

## ⬇️ Download

<p align="center">
  <a href="https://github.com/ItsNotPasttelito/ItsNotPasttelito-VI/releases/latest"><strong>⬇️ Download ItsNotPasttelito VI — latest release (.zip)</strong></a>
</p>

> [!NOTE]
> **Windows SmartScreen may show a blue warning the first time you run the .exe.** The exe is not signed, and this warning is expected for unsigned software — it does not mean the file is harmful. The release is published here, in this official GitHub repository, and its SHA-256 is published with the release, so you can verify the download before running it. You can also build it yourself from the source code in this repo (see [Build it yourself](#build-it-yourself)).

## Contents

- [What is this?](#what-is-this)
- [Download](#download)
- [What the launcher does](#what-the-launcher-does)
- [Quick start](#quick-start)
- [Compatibility](#compatibility)
- [Components](#components)
- [Known issues](#known-issues)
- [Report a bug](#report-a-bug)
- [Build it yourself](#build-it-yourself)
- [For maintainers: publishing a release](#for-maintainers-publishing-a-release)
- [FAQ](#faq)
- [Credits](#credits)
- [License](#license)
- [Legal notice](#legal-notice)
- [Community](#community)

## What is this?

**ItsNotPasttelito VI** is a Windows launcher (double-click, no install) that works together with `victory.exe`, a compatibility layer. Together, they let you play the **Xbox Series version of Grand Theft Auto VI (build v1.0.2.1)** on your PC, using **your own game files**.

It is made for **NVIDIA GeForce RTX** graphics cards.

> [!IMPORTANT]
> This is an **experimental project**. Performance varies a lot from one PC to another — see [Compatibility](#compatibility) and [Known issues](#known-issues).

### Ways to get it

| Way | How |
|---|---|
| **Recommended: download the launcher** | Get the `.zip` from the [latest release](https://github.com/ItsNotPasttelito/ItsNotPasttelito-VI/releases/latest), unzip it, and open `ItsNotPasttelito VI.exe`. |
| **Just the emulator, no launcher needed** | Download or clone this repo and build `victory.exe` — see [Build it yourself](#build-it-yourself). The launcher is optional: `victory.exe` is what runs the game. The launcher is only a convenient front-end for settings, shader compilation, save backups and updates. |
| **Build it all yourself** | Compile both the launcher and `victory.exe` from the code in this repo — see [Build it yourself](#build-it-yourself). |

## What the launcher does

- ▶️ **PLAY button.** It detects your GPU, VRAM and RAM and sets the recommended settings for you.
- 🎚️ **One-click quality:** 540p (fastest), 720p (balanced) and 1440p (Series X).
- 🧩 **Shader compilation with a progress bar and estimated time.** The button only shows up when it's needed: the first time, when there is a new driver or a new version, or when there are new graphics from areas you explored.
- ⚙️ **All game settings are in the launcher:** console (Series S/X), DLSS, frame generation, frame gen type, FPS limit, fullscreen, and everything from the F1 menu. What you change in F1 inside the game shows up in the launcher when you close the game.
- ⌨️ **In the game, F1 opens the settings menu and F3 shows the statistics.**
- 💾 **Automatic backup of your saves before every launch** (it keeps the last 10). Updating never touches your saves, your settings or your shaders, because they live outside the program folder.
- 🔄 **In-app updates:** Settings → Check for updates. It downloads the new release from this repo with a progress bar, checks the SHA-256 published by GitHub, and restarts already updated.
- 🖥️ **Desktop shortcut:** the first time you open it, it offers to create one (also from Settings → Launcher).
- 🌐 **Language:** English by default, Spanish in Settings.
- 🎨 **Animated background with the game's art**, moving slowly like on a console. That art is read on your PC from your own game files — the repo does not include it.
- 📦 **Portable:** no install. Unzip it in a folder and open it. Recommendation: don't put it in `C:\Program Files`, because there it could not update itself.
- ⬇️ **It can download the DLSS files from NVIDIA** (and FSR 3 from AMD if needed) from the official NVIDIA/AMD GitHubs, only if you accept.

## Quick start

1. Download the `.zip` of the [latest release](https://github.com/ItsNotPasttelito/ItsNotPasttelito-VI/releases/latest) and unzip it in a folder (for example, Documents).
2. Open `ItsNotPasttelito VI.exe`.
3. Choose your game folder (the one with `game_scarlett_master.exe`).
4. The first time, it compiles the shaders (it takes a while; later it is not needed).
5. Press **PLAY**.

## Compatibility

| Requirement | |
|---|---|
| Windows | Windows 10 or 11, 64-bit |
| CPU | With AVX2 |
| RAM | 32 GB recommended (16 GB not tested) |
| Storage | SSD |
| GPU | NVIDIA GeForce RTX with a recent driver — this is what it is made for and where it was tested |

> [!WARNING]
> You need **your own legal copy of the game**: the Xbox Series version **v1.0.2.1** (`game_scarlett_master.exe`).

### Frame generation by GPU

| GPU | Frame generation |
|---|---|
| RTX 50 | DLSS Frame Generation, 2x to 6x |
| RTX 40 | DLSS Frame Generation, 2x (more than 2x needs an RTX 50). Needs "Hardware-accelerated GPU scheduling" turned on in Windows. |
| RTX 20 / RTX 30 | DLSS for upscaling, yes; frame gen with AMD FSR 3, 2x maximum |
| Other GPUs (no DLSS) | FSR 3, 2x maximum, only with the Series S profile. Not tested. |

> [!TIP]
> On GPUs with less than 12 GB of VRAM, Series S is recommended. The launcher chooses it for you.

### Tested on

- **RTX 4060 8 GB + i7-14700F + 32 GB RAM, Windows 11**, Series S + DLSS Performance + frame gen 2x: about **21 fps rendered** (with frame gen 2x, extra frames are shown on top).

This is an experimental project and performance varies by PC.

## Components

| Component | What it is | License / origin |
|---|---|---|
| `ItsNotPasttelito VI.exe` | The launcher. C# / WPF on .NET Framework 4, which already comes with Windows 10/11. Portable, no installer. | GPL-3.0, this repo |
| `victory.exe` | The compatibility layer (Rust) that translates the game to Direct3D 12 on PC. A fork of VIctory-NVIDIA with our fixes on top. | GPL-3.0-or-later, this repo |
| NVIDIA Streamline / DLSS / DLSS Frame Generation | NVIDIA upscaling and frame gen | From NVIDIA, under its license. Not included: downloaded from NVIDIA's official GitHub ([NVIDIA-RTX/Streamline](https://github.com/NVIDIA-RTX/Streamline)) if the user accepts. |
| AMD FidelityFX FSR 3 | Frame gen on cards without DLSS FG | From AMD, under its license. Not included: downloaded from AMD's official GitHub only if needed and the user accepts. |
| Microsoft Direct3D 12 Agility SDK | Only on Windows 10, which stays on shader model 6.5 when the game needs 6.6 | From Microsoft. Downloaded only on Windows 10. |
| `bcpack-tables.bin` | Tables of the BCPack format, needed to decompress textures | Only exception: not covered by the repo license (see [docs/asset-policy.md](docs/asset-policy.md)). |

## Known issues

- **Ray tracing:** experimental, very slow and buggy for now.
- **Water lighting:** experimental; it can look green with dark blocks.
- **First shader compilation** takes a while.
- **If the game closes on 8 GB GPUs:** turn on "On-demand textures" in Settings.

## Report a bug

Found a problem? Open an [issue](https://github.com/ItsNotPasttelito/ItsNotPasttelito-VI/issues/new/choose) and attach:

<details>
<summary>What to attach</summary>

- **Game log:** `%LOCALAPPDATA%\ItsNotPasttelito\victory\logs\` (the newest one). The launcher has a "View log" link.
- **Crash log:** `%LOCALAPPDATA%\ItsNotPasttelito\victory\data\7952987A\crashes.log` and, if there is one, the newest `.crash.log` in `%LOCALAPPDATA%\ItsNotPasttelito\victory\data\7952987A\temp\`.
- **Launcher errors:** `%LOCALAPPDATA%\ItsNotPasttelito\launcher-errores.txt`.
- **Your PC:** GPU, Windows version (10 or 11) and launcher version (Settings → Updates).

> [!TIP]
> Paste `%LOCALAPPDATA%` in the File Explorer address bar to jump to that folder.

</details>

> [!IMPORTANT]
> No support for piracy. Issues asking for it will be closed.

## Build it yourself

<details>
<summary><strong>victory.exe</strong> (Rust)</summary>

1. Install Rust (https://rustup.rs — the version is fixed by `rust-toolchain.toml`) and Visual Studio Build Tools with "Desktop development with C++".
2. Run:

```powershell
cargo build --release --locked -p victory
```

The exe is in `target\release\victory.exe`.

</details>

<details>
<summary><strong>Launcher</strong> (C# / WPF)</summary>

No SDK needed. It uses the C# compiler that comes with Windows:

```powershell
powershell -ExecutionPolicy Bypass -File launcher-pasttelito\build-pasttelito.ps1 -Victory <path to victory.exe> -Version 1.0.1 -Repo ItsNotPasttelito/ItsNotPasttelito-VI -Package
```

That creates `target\pasttelito-release\ItsNotPasttelito-VI-<version>.zip` and shows its SHA-256.

</details>

## For maintainers: publishing a release

- The tag must be `v` + the same version as `-Version` (for example, `v1.0.1`).
- Attach that `.zip` as-is (its name must contain "ItsNotPasttelito").
- Launchers already installed find it on their own.

## FAQ

**Do I lose my saves when I update?**
No. They live outside the program folder, and a backup is made before every launch.

**Do I have to install it?**
No, it's portable.

**Does it work on AMD/Intel GPUs?**
It can, with FSR 3 and Series S, but it's not tested.

**Why does it take so long the first time?**
It compiles the shaders once.

**How do I change settings inside the game?**
With F1. F3 shows the statistics.

**Why does Windows SmartScreen warn?**
The exe is not signed, so Windows SmartScreen shows its blue warning screen for unsigned software. This is expected and does not mean the file is harmful. It is not signed by Microsoft, but every release is built by GitHub Actions from this repository and carries a GitHub build attestation (proof of where it was built) and its SHA-256, so you can check it — or compile it yourself from the code.

**Does it include the game?**
No. You need your own legal copy.

## Credits

- **Marvisak** — [VIctory](https://github.com/Marvisak/VIctory), the original compatibility layer project.
- **trustno1-coder** — [VIctory-NVIDIA](https://github.com/trustno1-coder/VIctory-NVIDIA), the base of `victory.exe` (our fixes go on top).
- **readmet3xt-lab** — [foxhound](https://github.com/readmet3xt-lab/foxhound), the base of VIctory-NVIDIA (we also ported texture and memory fixes from there).

Community projects that VIctory-NVIDIA cites as part of the way:

- **fxceless** — https://github.com/fxceless/victory-fork
- **avatarmanz (7900 XTX)** — https://github.com/avatarmanz/VIctory-7900XTX
- **Belobug** — https://github.com/Belobug/VIctory-Belobug-AMD
- **DexNom** — https://github.com/DexNom/VIctory
- **CGBJ (cool_fox)** — https://github.com/codec-d/cool_fox

- **NVIDIA** (Streamline/DLSS), **AMD** (FidelityFX FSR 3) and **Microsoft** (Agility SDK): their components are theirs, under their licenses.
- **ItsNotPasttelito**: the launcher, the settings and the tests on 8 GB PCs.

## License

**GPL-3.0-or-later**, the same as VIctory, VIctory-NVIDIA and foxhound, from which it derives — that's why it is mandatory.

In simple words: you can use it, change it and share it. But anything you share must stay under the GPL, with its source code. The only exception is `bcpack-tables.bin` (see [docs/asset-policy.md](docs/asset-policy.md)).

Full text: [LICENSE](LICENSE).

## Legal notice

> [!IMPORTANT]
> - This repository contains **no game files, code or art**. You need your own legally obtained copy.
> - It is **not affiliated with or endorsed by** Rockstar Games, Take-Two Interactive, Microsoft, NVIDIA or AMD. All trademarks belong to their owners.
> - Don't use logos, covers or game screenshots in the repo. In launcher screenshots, the background with the game's art must come out blurred or with the background turned off. The project icon (the muffin in `assets/`) is ours and can be used.
> - **No support for piracy.** Issues asking for it will be closed.

## Community

- 💬 **Official Discord:** [https://discord.gg/JNZsKbdXVs](https://discord.gg/JNZsKbdXVs)
- 🛠️ **If you know about this (Rust, C#, Direct3D 12, shaders), edit, fix and improve.** Forks are welcome, and pull requests will be reviewed and accepted if they work and are tested. See [CONTRIBUTING.md](CONTRIBUTING.md).
- Each PR should say what it changes, on which PC it was tested (GPU, VRAM, Windows), and that it doesn't break other people's saves or settings.

### How can I help?

- ⭐ Give the repo a star.
- 🐛 Report bugs with logs.
- 🧪 Test on other GPUs (especially RTX 20/30 and non-NVIDIA).
- 🌐 Translate the launcher.
- 🔧 Send fixes.

---

⭐ If this helped you, please star the repo — it's free and it helps more people find it.
