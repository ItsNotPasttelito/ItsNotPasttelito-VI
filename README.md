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
> Windows SmartScreen may warn you the first time you open the launcher because the executable is unsigned. Before opening it, you can compare the ZIP’s SHA-256 with the one in the official release or [build the launcher yourself](#build-it-yourself).

## What is this?

ItsNotPasttelito VI is a portable Windows launcher. Starting with **1.0.7**, it runs your own Xbox Series copy of Grand Theft Auto VI with **larp v1.1.6** (commit `c048b3a`), the community fork of Marvisak’s VIctory maintained by gamingwithhomie and contributors. The launcher source lives in `launcher-pasttelito\`. [larp source for this release](https://github.com/gamingwithhomie/larp/tree/v1.1.6)

## Quick start

1. Download the latest launcher ZIP above and extract it to a writable folder. Keep `ItsNotPasttelito VI.exe` and the entire `larp\` folder together.
2. Open `ItsNotPasttelito VI.exe` and select `game_scarlett_master.exe` from your own unpacked Xbox Series **v1.0.2.1** copy. Its `.rpf` archives and `data\ttdb\graphics\ttdb_graphics.ttpf` must be present.
3. Choose a console profile and press **PLAY**. At the title screen, wait for shader preparation to reach 100% before using the keyboard, mouse or controller.

## Compatibility

This experimental release bundles larp’s **Windows NVIDIA** package. Use Windows 10 or 11 x64 and a dedicated DirectX 12 Ultimate GPU with hardware ray tracing and Shader Model 6.6. On a dual-GPU PC, select **High performance** for `larp\bin\larp.exe` in Windows graphics settings.

| VRAM | Suggested launcher settings |
|---|---|
| 6 GB | Series S, texture budget 1500 MB. Memory is tight. |
| 8–10 GB | Series S, 2500 MB |
| 12 GB | Series S, or Series X with a 3000 MB budget |
| 16 GB or more | Series X, default budget |

For NVIDIA, larp recommends setting the shader heap once. In an administrator PowerShell opened in the launcher folder, run `.\larp\bin\larp.exe nv-profile --mb 1024` for 8–10 GB VRAM or use `--mb 2048` for 12 GB or more. [larp setup guide](https://github.com/gamingwithhomie/larp/blob/v1.1.6/docs/setup-and-quickstart.md)

## Settings and shaders

- **Launcher settings** let you choose Series S/X, 30/40/60 FPS, the texture streaming budget and whether to play the intro. The launcher picks an initial console profile based on your GPU. You can also change the launcher language, check for updates and create a desktop shortcut.
- **In the game**, press **F10** for resolution, DLSS/FSR, frame generation and game language. **F9** opens the performance panel and **F7** toggles first person.
- **Key bindings** go in `larp\controls.ini` next to the launcher’s `larp\controls.example.ini`. Copy the example to `controls.ini` and edit the copy.
- **Compile shaders** becomes available after you have played once and larp has recorded pipelines. It runs larp’s preload for those previous sessions, shows how many pipelines remain and exits when finished. You can cancel it.

## Saves and folders

On your first 1.0.7 launch, if the destination has no saves, the launcher automatically migrates your 1.0.5 saves. If the destination is still empty, you can copy saves from VIctory-NVIDIA or another larp installation, then or later in Settings. The external installation keeps its originals.

| Under `%LOCALAPPDATA%\ItsNotPasttelito\` | Contents |
|---|---|
| `larp\data\7952987A\` | Game saves (`saves\` and `storage\`) and larp’s in-game `settings.ini` |
| `larp\cache\` | Shader and pipeline cache |
| `larp\logs\` | `play.log` and `play.log.err` from the most recent run |
| `settings.ini` | Launcher preferences |

## Report a bug

Use **View log** after the failed run. Before starting the game again, attach `play.log` and `play.log.err` from `%LOCALAPPDATA%\ItsNotPasttelito\larp\logs\` to the report. For a crash, include `larp\data\7952987A\crashes.log` if present. For a launcher error, include `launcher-errores.txt` from the ItsNotPasttelito folder if present. Give the launcher version, GPU/VRAM, driver, Windows version and console profile. [Report a bug](https://github.com/ItsNotPasttelito/ItsNotPasttelito-VI/issues/new/choose) · [larp troubleshooting](https://github.com/gamingwithhomie/larp/blob/v1.1.6/docs/troubleshooting-and-crashes.md)

## Build it yourself

Download `larp-v1.1.6-windows-nvidia-FULL.zip` and extract it. From the root of this repository on Windows, pass the extracted `Larp` folder containing `bin\larp.exe` to the launcher build script. It uses the C# compiler included with .NET Framework on Windows. [Official larp v1.1.6 release](https://github.com/gamingwithhomie/larp/releases/tag/v1.1.6)

```powershell
powershell -ExecutionPolicy Bypass -File launcher-pasttelito\build-pasttelito.ps1 -Larp "C:\Downloads\Larp" -Version 1.0.7 -Repo ItsNotPasttelito/ItsNotPasttelito-VI -Package
```

The resulting `target\pasttelito-release\ItsNotPasttelito-VI-1.0.7.zip` contains the launcher and `larp\bin\larp.exe` alongside `D3D12\`, `dlss\`, `fsr\` and `shader-replace\` in `larp\bin\`. GitHub Releases builds the launcher and verifies the official larp FULL ZIP against its pinned SHA-256 before packaging it. The published SHA-256 is for the finished launcher ZIP.

## Credits and license

- **ItsNotPasttelito** develops the launcher. Contributions, translations and hardware reports are welcome. [Contributing](CONTRIBUTING.md)
- **gamingwithhomie and contributors** maintain larp, based on **Marvisak’s VIctory** and incorporating work from **Darner**. [larp credits and source](https://github.com/gamingwithhomie/larp/tree/v1.1.6) · [VIctory](https://github.com/Marvisak/VIctory)
- Earlier launcher releases used **trustno1-coder’s VIctory-NVIDIA**, based on **readmet3xt-lab’s foxhound**. [VIctory-NVIDIA](https://github.com/trustno1-coder/VIctory-NVIDIA) · [foxhound](https://github.com/readmet3xt-lab/foxhound)
- The optional mod menu is **ACDevkit’s Kerosene** on **0x000NULL’s ViceHook** (with **TsudaKageyu’s MinHook**), all MIT, built from their source. [Kerosene](https://github.com/ACDevkit/Kerosene) · [ViceHook](https://github.com/0x000NULL/vicehook)
- This project and larp use **GPL-3.0-or-later**. The NVIDIA, AMD and Microsoft components supplied in larp’s official package retain their own licenses. The ZIP includes `LICENSE` and `THIRD-PARTY.txt`. [License](LICENSE)
- VIctory-NVIDIA also credits [fxceless](https://github.com/fxceless/victory-fork), [avatarmanz](https://github.com/avatarmanz/VIctory-7900XTX), [Belobug](https://github.com/Belobug/VIctory-Belobug-AMD), [DexNom](https://github.com/DexNom/VIctory) and [CGBJ (cool_fox)](https://github.com/codec-d/cool_fox).

## Legal notice

> [!IMPORTANT]
> - This repository contains **no game files, code or art**. You need your own legally obtained copy.
> - It is **not affiliated with or endorsed by** Rockstar Games, Take-Two Interactive, Microsoft, NVIDIA or AMD. All trademarks belong to their owners.
> - Don't use logos, covers or game screenshots in the repo. In launcher screenshots, the background with the game's art must come out blurred or with the background turned off. The project icon (the muffin in `assets/`) is ours and can be used.
> - **No support for piracy.** Issues asking for it will be closed.

## Community

💬 [Official Discord](https://discord.gg/CtDcumvRTD)
