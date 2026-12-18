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
> Windows SmartScreen may warn you the first time you open the launcher because the executable is unsigned. If it shows a blue screen, press "More information" and then "Run anyway". Before opening it, you can compare the ZIP's SHA-256 with the one in the official release, verify the GitHub attestation, or [build the launcher yourself](#build-it-yourself).
>
> `gh attestation verify ItsNotPasttelito-VI-<version>.zip --repo ItsNotPasttelito/ItsNotPasttelito-VI`

## What is this?

ItsNotPasttelito VI is a portable Windows launcher. It runs your own Xbox Series copy of Grand Theft Auto VI with **larp (LarpCity) v1.3.1** (commit `01a5913`), the community fork of Marvisak's VIctory maintained by gamingwithhomie and contributors. The launcher source lives in `launcher-pasttelito/`. [larp source for this release](https://github.com/larpcity/larp/tree/v1.3.1)

**Version 1.0.8** adds an optional, experimental mod menu (off by default). See [Mod menu](#mods).

## Quick start

1. Download the latest launcher ZIP above and extract it to a writable folder of your own (for example Documents, not `C:\Program Files`). Keep `ItsNotPasttelito VI.exe` and the entire `larp\` folder together.
2. Open `ItsNotPasttelito VI.exe` and select `game_scarlett_master.exe` from your own unpacked Xbox Series **v1.0.2.1** copy. Its `.rpf` archives and `data\ttdb\graphics\ttdb_graphics.ttpf` must be present.
3. **Open Settings (the gear) before playing: there are new options.**
4. Press **PLAY**. At the title screen, wait for shader preparation to reach 100% before using the keyboard, mouse or controller.

## Compatibility

This experimental release bundles larp's **Windows NVIDIA** package (about 130 MB), with DLSS and FSR. Use Windows 10 or 11 x64, 32 GB of RAM recommended, and an SSD. You need a dedicated DirectX 12 Ultimate GPU with hardware ray tracing and Shader Model 6.6 — in this version, an NVIDIA RTX card. On a dual-GPU PC, select **High performance** for `larp\bin\larp.exe` in Windows graphics settings.

> [!NOTE]
> Only tested on an RTX 4060 8 GB. larp also has versions for AMD and for Linux (Proton), but the launcher does not include them yet. That is being worked on.

| VRAM | Suggested launcher settings |
|---|---|
| 6 GB | Series S, texture budget 1500 MB. Memory is tight. |
| 8–10 GB | Series S, 2500 MB |
| 12 GB | Series S, or Series X with a 3000 MB budget |
| 16 GB or more | Series X, default budget |

## Launcher features

- **Launcher settings** let you choose Series S/X, 30/40/60 FPS, the texture streaming budget, whether to play the intro, and fullscreen (on by default; if you turn it off, the game opens in a window). The launcher picks an initial console profile based on your GPU. You can also change the launcher language, check for updates, create a desktop shortcut, open folders and save backups, copy a report, and turn the mod menu on or off.
- **In the game**, press **F10** for resolution, DLSS/FSR, frame generation and game language. **F9** opens the performance panel, **F7** toggles first person, **F5** switches to on-foot mode, **F6** captures the mouse, and **F8** auto-centers the vehicle.
- **Key bindings** go in `larp\controls.ini` next to the launcher's `larp\controls.example.ini`. Copy the example to `controls.ini` and edit the copy.
- **Compile shaders** is optional: you don't need it to play, but it helps performance a lot. It becomes available after you have played once and larp has recorded pipelines. It runs larp's preload for those previous sessions, shows how many pipelines remain and exits when finished. You can cancel it. Shaders that aren't ready yet are prepared while you play (that can cause stutters). Old VIctory shaders don't work with larp and are deleted.
- **Updates** install from the launcher itself (Settings → Updates) and keep your settings and saves.

## Mods

> [!WARNING]
> Mods are experimental and optional. They come **off** by default.

We ship **ACDevkit's official [Kerosene](https://github.com/ACDevkit/Kerosene) 0.13.1 package** with our build of **0x000NULL's [ViceHook](https://github.com/0x000NULL/vicehook)** (both MIT, with TsudaKageyu's MinHook). The launcher downloads [ViceX](https://git.gtahub.st/Draco/ViceX-Larp) (© Draco) and [Homestead](https://git.gtahub.st/seven/homestead) (© svnvs) from their official pages. Neither is bundled.

- Turn each one on in Settings → Mods. When you turn Kerosene on, a warning about the risks appears (cheats, possible errors, it can affect your saves if you save with something changed). When you press PLAY with the menu on, another warning appears with **Continue** / **Disable and play** and a "Don't show this warning again" checkbox.
- With every mod off, none is loaded: the game runs exactly as without mods.
- **F4** opens Kerosene (on a controller: RB + left on the d-pad) and **F11** turns on noclip. These keys don't clash with larp's keys (F5–F10).
- The menu is in English, and only for story mode.
- Options include weapons, vehicles, character and clothing, NPCs, teleport (more than 1,400 places), noclip, free camera, weather and more.
- If you send a report with the mod menu on, also include the end of its log (`ViceHook.log`).

## Saves and folders

When updating from 1.0.5, the launcher copies your saves automatically and checks them byte by byte. Only then does it delete the old ones. The launcher also keeps a backup of your saves on every launch. If there are no saves, it can copy the ones from VIctory-NVIDIA or from another larp installation, without deleting or changing those folders. To copy them by hand, with the games closed, copy `saves` and `storage` from `<source>\data\7952987A` to `%LOCALAPPDATA%\ItsNotPasttelito\profiles\<n>\data\7952987A` (`<n>` is the profile's number, 1 to 5). **Settings → Folders and help → Import save** does it for you with `saves` (not `storage`).

| Under `%LOCALAPPDATA%\ItsNotPasttelito\` | Contents |
|---|---|
| `profiles\<n>\data\7952987A\` | Game saves (`saves\` and `storage\`), larp's in-game `settings.ini`, and `crashes.log` |
| `larp\cache\` | Shader and pipeline cache |
| `larp\logs\` | `play.log` and `play.log.err` from the most recent run |
| `settings.ini` | Launcher preferences |
| `informe-para-compartir.txt` | The last report |
| `launcher.log` | What the launcher did (its last lines go into the report) |
| `launcher-errores.txt` | Launcher errors, if any |

## If the game closes / report a bug

On some PCs the game can close on its own (graphics error `0x887A0005`). This is being worked on.

On NVIDIA it is usually the driver's shader memory (512 MB by default). Fix it once from an administrator PowerShell opened in the launcher folder:

```powershell
.\larp\bin\larp.exe nv-profile --mb 2048
```

Use `--mb 1024` on 8–10 GB graphics cards.

To report a bug, use **Settings → Copy report** in the launcher and paste it in #bugs-report on [Discord](https://discord.gg/CtDcumvRTD) or in a [GitHub issue](https://github.com/ItsNotPasttelito/ItsNotPasttelito-VI/issues/new/choose). If needed, also attach `play.log`, `play.log.err`, `crashes.log`, `launcher.log` and `launcher-errores.txt` (paths in the table above). Say which graphics card, VRAM, driver, Windows version, launcher version, console profile (S/X) and whether the mod menu was on. [larp troubleshooting](https://github.com/larpcity/larp/blob/v1.3.1/docs/troubleshooting-and-crashes.md)

## Build it yourself

Download `larp-v1.3.1-windows-FULL.zip` and extract it. From the root of this repository on Windows, pass the extracted `Larp` folder containing `bin\larp.exe` to the launcher build script. It uses the C# compiler included with .NET Framework on Windows. [Official larp v1.3.1 release](https://github.com/larpcity/larp/releases/tag/v1.3.1)

Mod menu (optional; needs Visual Studio 2022 or Build Tools with C++):

```powershell
powershell -ExecutionPolicy Bypass -File launcher-pasttelito\build-modmenu.ps1
```

This leaves it in `target\modmenu`.

Launcher and ZIP:

```powershell
powershell -ExecutionPolicy Bypass -File launcher-pasttelito\build-pasttelito.ps1 -Larp "C:\Downloads\Larp" -ModMenu target\modmenu -Version 1.0.15 -Repo ItsNotPasttelito/ItsNotPasttelito-VI -Package
```

The resulting `target\pasttelito-release\ItsNotPasttelito-VI-1.0.15.zip` contains the launcher and `larp\bin\larp.exe` alongside `D3D12\`, `dlss\`, `fsr\` and `shader-replace\` in `larp\bin\`. Without `-ModMenu` it builds without the mod menu. GitHub Releases builds the launcher and ViceHook from their source, takes the official Kerosene package (checked by SHA-256) and verifies the official larp FULL ZIP against its pinned SHA-256 before packaging it. The published SHA-256 is for the finished launcher ZIP, and everything is signed with a GitHub attestation.

## Credits and license

- **ItsNotPasttelito** develops the launcher. Contributions, translations and hardware reports are welcome. [Contributing](CONTRIBUTING.md)
- **gamingwithhomie and contributors** maintain larp, based on **Marvisak's VIctory** and incorporating work from **Darner**. [larp credits and source](https://github.com/larpcity/larp/tree/v1.3.1) · [VIctory](https://github.com/Marvisak/VIctory)
- Earlier launcher releases used **trustno1-coder's VIctory-NVIDIA**, based on **readmet3xt-lab's foxhound**. [VIctory-NVIDIA](https://github.com/trustno1-coder/VIctory-NVIDIA) · [foxhound](https://github.com/readmet3xt-lab/foxhound)
- We ship **ACDevkit's official [Kerosene](https://github.com/ACDevkit/Kerosene) 0.13.1 package** with our build of **0x000NULL's [ViceHook](https://github.com/0x000NULL/vicehook)** (both MIT, with TsudaKageyu's MinHook). The launcher downloads [ViceX](https://git.gtahub.st/Draco/ViceX-Larp) (© Draco) and [Homestead](https://git.gtahub.st/seven/homestead) (© svnvs) from their official pages. Neither is bundled.
- This project and larp use **GPL-3.0-or-later**. The NVIDIA, AMD and Microsoft components supplied in larp's official package retain their own licenses. The ZIP includes `LICENSE` and `THIRD-PARTY.txt`. [License](LICENSE)
- VIctory-NVIDIA also credits [fxceless](https://github.com/fxceless/victory-fork), [avatarmanz](https://github.com/avatarmanz/VIctory-7900XTX), [Belobug](https://github.com/Belobug/VIctory-Belobug-AMD), [DexNom](https://github.com/DexNom/VIctory) and [CGBJ (cool_fox)](https://github.com/codec-d/cool_fox).

## Legal notice

> [!IMPORTANT]
> - This repository contains **no game files, code or art**. You need your own legally obtained copy.
> - It is **not affiliated with or endorsed by** Rockstar Games, Take-Two Interactive, Microsoft, NVIDIA or AMD. All trademarks belong to their owners.
> - Don't use logos, covers or game screenshots in the repo. In launcher screenshots, the background with the game's art must come out blurred or with the background turned off. The project icon (the muffin in `assets/`) is ours and can be used.
> - **No support for piracy.** Issues asking for it will be closed.

## Community

💬 [Official Discord](https://discord.gg/CtDcumvRTD)

<sub>PortWatch: portwatch-verify-njioqjpkshfv</sub>
