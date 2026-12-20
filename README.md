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

ItsNotPasttelito VI is a portable Windows launcher. It runs your own Xbox Series copy of Grand Theft Auto VI. The launcher source lives in `launcher-pasttelito/`. Download **larp** from [larp-more-better](https://github.com/larp-more-better/larp-more-better). The stable release **v0.6.3** uses the same ZIP for NVIDIA and AMD.

**Version 1.0.17** ships without a game engine. If you upgrade, you keep your existing larp installation.

The experimental [mod menu](#mods) is optional and off by default.

## Quick start

1. Download the latest launcher ZIP above and extract it to a writable folder of your own (for example Documents, not `C:\Program Files`). Keep `ItsNotPasttelito VI.exe` and the entire `engine-files\` folder together.
2. Open `ItsNotPasttelito VI.exe` and select `game_scarlett_master.exe` from your own unpacked Xbox Series **v1.0.2.1** copy. Its `.rpf` archives and `data\ttdb\graphics\ttdb_graphics.ttpf` must be present.
3. In **Settings → Game engine**, choose larp, Vodka or your own GitHub repository and download the version you want. The launcher downloads it directly from the engine’s GitHub releases and checks its SHA-256. If you press **PLAY** without an engine selected, choose Vodka or larp on the card and click **Download and use**. **Another engine or repository…** opens those settings.
4. Press **PLAY**. At the title screen, wait for shader preparation to reach 100% before using the keyboard, mouse or controller.

## Compatibility

Use Windows 10 or 11 x64, 32 GB of RAM recommended, and an SSD. You need a dedicated DirectX 12 Ultimate GPU with hardware ray tracing and Shader Model 6.6. If you use larp on a dual-GPU PC, select **High performance** for `bin\larp.exe` in the active larp folder using Windows graphics settings.

Use **Settings → Game engine → Open folder** for the larp version you use. With NVIDIA selected, larp v0.6.3 installs in `%LOCALAPPDATA%\ItsNotPasttelito\larp-versions\v0.6.3-nvidia\`. If you kept larp from an earlier release, it stays in `larp\` beside the launcher.

> [!NOTE]
> The launcher was tested on an RTX 4060 with 8 GB of VRAM.

| VRAM | Suggested launcher settings |
|---|---|
| 6 GB | Series S, texture budget 1500 MB. Memory is tight. |
| 8–10 GB | Series S, 2500 MB |
| 12 GB | Series S, or Series X with a 3000 MB budget |
| 16 GB or more | Series X, default budget |

## Launcher features

- **Launcher settings** let you choose Series S/X, 30/40/60 FPS (with Vodka 0.8 or later, also its PS5 Pro profile and 120 FPS), the texture streaming budget, whether to play the intro, and fullscreen (on by default; if you turn it off, the game opens in a window). The launcher picks an initial console profile based on your GPU. You can also change the launcher language, check for updates, create a desktop shortcut, open folders and save backups, copy a report, and turn the mod menu on or off.
- In **larp v0.6.3**, **F10** opens the quick panel and **Shift+F10** opens the classic menu. **F9** cycles through performance displays and **Shift+F9** shows the detailed counter.
- To change **key bindings**, go to **Settings → Game engine → Open folder** and edit `bindings.ini` next to `bin\`. larp reads it when the game starts.
- **Compile shaders** is optional: you don't need it to play, but it helps performance a lot. It becomes available after you have played once and larp has recorded pipelines. It runs larp's preload for those previous sessions, shows how many pipelines remain and exits when finished. You can cancel it. Shaders that aren't ready yet are prepared while you play (that can cause stutters). Old VIctory shaders don't work with larp and are deleted.
- **Vodka settings** (Settings → Vodka settings, with Vodka in use) has every option of its launcher: graphics, display, controls, game and advanced, with quality presets and a key editor. They are shared by every profile; what you change inside the game with F10 stays in the profile in use.
- **The search box in Settings** (Ctrl+F) shows the settings that match, ordered by section, ready to change right there.
- **Components** (Settings → Components, with Vodka in use) downloads Vodka's optional runtimes from their official pages: Streamline, MFG-Unlocker (3x and 4x frame generation on RTX 40, and 2x to 4x on RTX 20 and 30), Frame Warp, DLSS INT8, XeSS, SDL3 and DLSS 5. If you turn on something missing in F10, the launcher offers to download it.
- **The shaders folder** can be changed in Settings → Folders and help → **Change**. The launcher copies them to the folder or disk you choose, checks the copy and uses them from there. There is a row for each engine and for each folder of yours.
- **Updates** install from the launcher itself (Settings → Updates) and keep your settings and saves.

## Mods

> [!WARNING]
> Mods are experimental and optional. They come **off** by default.

We ship **ACDevkit's official [Kerosene](https://github.com/ACDevkit/Kerosene) 0.13.1 package** with our build of **0x000NULL's [ViceHook](https://github.com/0x000NULL/vicehook)** (both MIT, with TsudaKageyu's MinHook). The launcher downloads [ViceX](https://git.gtahub.st/Draco/ViceX-Larp) (© Draco) and [Homestead](https://git.gtahub.st/seven/homestead) (© svnvs) from their official pages. Neither is bundled.

- Turn each one on in Settings → Mods. When you turn Kerosene on, a warning about the risks appears (cheats, possible errors, it can affect your saves if you save with something changed). When you press PLAY with the menu on, another warning appears with **Continue** / **Disable and play** and a "Don't show this warning again" checkbox.
- **More community mods**, downloaded from their official pages when you turn them on: [Vice Patch](https://github.com/HexAbyss/vice-patch) (pad and pause menu fixes); [Radio Wheel](https://github.com/qub3d2/gta6-radio-wheel) (radio wheel in the car); [Persistent Cars](https://github.com/affifuddin-hazam/persistent-cars) (keeps your cars at home); [Vehicle Care](https://github.com/StuartVoid/vehicle-care) (keeps damage and fuel); [Hidden Map Blips](https://github.com/wuruoye/GTA6-Mods) (secret places on the map); [Wheel Bridge](https://github.com/maruyamajin/wheel-bridge) (racing wheels with force feedback); [Leonida Voices](https://github.com/ssyst3mfr/leonida-voices) (talk to characters with your voice; needs a free Gemini or Groq key and sends them what you say).
- **Check for updates** looks at every mod that is on and updates it, keeping your settings.
- **Add mod** installs a `.zip`, `.asi` or `.dll` you downloaded (you can also drop it). Mods for Vodka, larp and ViceHook work; those for VISE or that change the game's files do not. Added mods apply to the engine in use and each profile turns on its own.
- With every mod off, none is loaded: the game runs exactly as without mods.
- **F4** opens Kerosene (on a controller: RB + left on the d-pad) and **F11** turns on noclip.
- The menu is in English, and only for story mode.
- Options include weapons, vehicles, character and clothing, NPCs, teleport (more than 1,400 places), noclip, free camera, weather and more.
- If you send a report with the mod menu on, also include the end of its log (`ViceHook.log`).

## Saves and folders

When updating from 1.0.5, the launcher copies your saves automatically and checks them byte by byte. Only then does it delete the old ones. The launcher also keeps a backup of your saves on every launch. If there are no saves, it can copy the ones from VIctory-NVIDIA or from another larp installation, without deleting or changing those folders. To copy them by hand, with the games closed, copy `saves` and `storage` from `<source>\data\7952987A` to `%LOCALAPPDATA%\ItsNotPasttelito\profiles\<n>\data\7952987A` (`<n>` is the profile's number, 1 to 5). **Settings → Folders and help → Import save** does it for you with `saves` (not `storage`).

| Under `%LOCALAPPDATA%\ItsNotPasttelito\` | Contents |
|---|---|
| `profiles\<n>\data\7952987A\` | Game saves (`saves\` and `storage\`), larp's in-game `settings.ini`, and `crashes.log` |
| `larp\cache-v06\` | Shader and pipeline cache for larp v0.6.3. The earlier larpcity build uses `larp\cache\`. |
| `larp\logs\` | `play.log` and `play.log.err` from the most recent run |
| `settings.ini` | Launcher preferences |
| `informe-para-compartir.txt` | The last report |
| `launcher.log` | What the launcher did (its last lines go into the report) |
| `launcher-errores.txt` | Launcher errors, if any |

## If the game closes / report a bug

On some PCs the game can close on its own (graphics error `0x887A0005`). This is being worked on.

With larp on NVIDIA it is usually the driver's shader memory (512 MB by default). Fix it once from an administrator PowerShell opened in the active larp folder (**Settings → Game engine → Open folder**), one level above `bin\`.

```powershell
.\bin\larp.exe nv-profile --mb 2048
```

Use `--mb 1024` on 8–10 GB graphics cards.

To report a bug, use **Settings → Copy report** in the launcher and paste it in #bugs-report on [Discord](https://discord.gg/CtDcumvRTD) or in a [GitHub issue](https://github.com/ItsNotPasttelito/ItsNotPasttelito-VI/issues/new/choose). If needed, also attach `play.log`, `play.log.err`, `crashes.log`, `launcher.log` and `launcher-errores.txt` (paths in the table above). Say which graphics card, VRAM, driver, Windows version, launcher version, console profile (S/X) and whether the mod menu was on.

## Build it yourself

Download [`larp-more-better-v0.6.3-universal.zip`](https://github.com/larp-more-better/larp-more-better/releases/download/v0.6.3/larp-more-better-v0.6.3-universal.zip) and extract it into an empty folder. From the repository root on Windows, pass the inner `larp-more-better-v0.6.3-universal\` folder containing `bin\` and `bindings.ini` to `-Larp`. The script uses the .NET Framework C# compiler included with Windows.

Mod menu (optional; needs Visual Studio 2022 or Build Tools with C++):

```powershell
powershell -ExecutionPolicy Bypass -File launcher-pasttelito\build-modmenu.ps1
```

This leaves it in `target\modmenu`.

Launcher and ZIP:

```powershell
powershell -ExecutionPolicy Bypass -File launcher-pasttelito\build-pasttelito.ps1 -Larp "C:\Downloads\larp-more-better-v0.6.3-universal" -ModMenu target\modmenu -Version 1.0.17 -Repo ItsNotPasttelito/ItsNotPasttelito-VI -Package
```

The resulting `target\pasttelito-release\ItsNotPasttelito-VI-1.0.17.zip` contains the launcher and `engine-files\`. Its `bin\` folder contains `dlss\`, `fsr\`, `D3D12\` and the Visual C++ DLLs. These NVIDIA, AMD and Microsoft files come unchanged from the official larp v0.6.3 package. Vodka needs them but doesn’t ship them. The ZIP includes no `larp.exe`, shaders or other larp-specific files. `engine-files\menu\` contains ViceHook and Kerosene, both off by default.

Without `-ModMenu` it builds without the mod menu. GitHub Releases builds the launcher and ViceHook from their source, takes the official Kerosene package (checked by SHA-256) and verifies the official larp universal ZIP against its pinned SHA-256 before copying the support files. The published SHA-256 is for the finished launcher ZIP, and everything is signed with a GitHub attestation.

## Credits and license

- **ItsNotPasttelito** develops the launcher. Contributions, translations and hardware reports are welcome. [Contributing](CONTRIBUTING.md)
- The original **larpcity/larp** project by **gamingwithhomie and contributors** was based on **Marvisak's VIctory** and included work by **Darner**. [VIctory](https://github.com/Marvisak/VIctory)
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
