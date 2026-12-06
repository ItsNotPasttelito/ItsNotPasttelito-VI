## ItsNotPasttelito VI {TAG}

> **Open the launcher's Settings (the gear) before you start: there are new options you can set before opening the game (console, frame rate, full screen, mod menu...).**

### What's new

#### New engine: larp

- **The game now starts with [larp](https://github.com/gamingwithhomie/larp) v1.1.6 instead of VIctory.** It ships in the launcher's `larp` folder, exactly as larp's author publishes it (official package, checked against its SHA-256).
- **Picture settings (resolution, DLSS/FSR, frame generation, the game's language...) are now in the game: press F10.** F9 shows the performance, F7 switches to first person.
- The launcher keeps the console (Series S or X), the frame rate (30, 40 or 60), the texture budget, the intro and **full screen** (on by default; off, the game opens in a window). The game window is now called **ItsNotPasttelito VI**.
- To change the keys: copy `controls.example.ini` as `controls.ini` inside the launcher's `larp` folder.

#### Mod menu (experimental)

- **New: an optional mod menu ([Kerosene](https://github.com/ACDevkit/Kerosene), on [ViceHook](https://github.com/0x000NULL/vicehook)), with story-mode cheats:** weapons, vehicles, character and outfits, NPCs, teleport (over 1,400 places), noclip, free camera, weather and more.
- **It comes off. Turn it on in Settings → Mod menu; off, nothing is loaded and the game runs as always.**
- In the game **F4** opens it (on a pad: RB + d-pad left); noclip with **F11**. Its keys do not clash with larp's (F5 to F10). The menu is in English.
- It is experimental: it may cause errors and affect your saves if you save with something changed. The launcher warns you when you turn it on and when you play (with "do not show again"), and keeps a copy of your saves at every start.
- If you send a report with the mod menu on, it carries the end of its log (`ViceHook.log`) too.
- Kerosene and ViceHook are MIT and built from their source by GitHub Actions (pinned commits). Thanks to their authors.

#### Shaders

- **Making shaders is optional: you do not need it to play, but it helps performance a lot.**
- **It works like larp's: it prepares the pipelines you already used, so play once first.** What is not ready is made while you play (it may stutter).
- VIctory's shaders do not work with larp: they are deleted to free space.

#### Your saves

- **The first time, your launcher saves are copied to the new folder by themselves and checked byte by byte. Only then are the old ItsNotPasttelito files deleted.**
- If you had no saves here, the launcher looks for VIctory-NVIDIA's or another larp install's and asks which to copy. It only copies: it never deletes or changes those folders.
- By hand: with the games closed, copy `saves` and `storage` from `<source>\data\7952987A` to `%LOCALAPPDATA%\ItsNotPasttelito\larp\data\7952987A`.
- Everything lives in its own folder (`%LOCALAPPDATA%\ItsNotPasttelito\larp`: `cache`, `data`, `logs`, as larp lays them out): no clash with larp, VIctory-NVIDIA or others you have installed.

#### Important

- The zip is bigger (about 130 MB): it carries larp with its DLSS and FSR files.
- Tested only on an 8 GB RTX 4060; not verified on other cards.

#### If the game closes

- **On some PCs the game may close by itself (a graphics card error, `0x887A0005`). We are still working on it.**
- On NVIDIA it is usually the driver's shader memory (512 MB by default). Fix it once from an administrator PowerShell: `& "<launcher folder>\larp\bin\larp.exe" nv-profile --mb 2048` (`--mb 1024` on 8 GB cards).
- If it keeps happening, send us the report (**Settings → Copy report**) in **#bugs-report** on our Discord.

#### Cards and systems

- larp runs on NVIDIA, AMD and Linux (Proton), each with its own larp build. This launcher version carries the **NVIDIA build for Windows**; we are working on including the AMD and Linux ones.

Found a bug? Report it in the **#bugs-report** channel of [our Discord](https://discord.gg/CtDcumvRTD). If you like the project, **a star on GitHub helps us a lot** ⭐

<details>
<summary><b>Novedades (español)</b></summary>

> **Abre los Ajustes del launcher (el engranaje) antes de empezar: hay opciones nuevas que puedes configurar antes de abrir el juego (consola, FPS, pantalla completa, mod menu...).**

#### Nuevo motor: larp

- **El juego ahora se abre con [larp](https://github.com/gamingwithhomie/larp) v1.1.6 en lugar de VIctory.** Va incluido en la carpeta `larp` del launcher, tal cual lo publica su autor (paquete oficial, comprobado con su SHA-256).
- **Los ajustes de imagen (resolución, DLSS/FSR, frame gen, idioma del juego...) están ahora dentro del juego: pulsa F10.** F9 muestra el rendimiento, F7 cambia a primera persona.
- En el launcher quedan la consola (Series S o X), los FPS (30, 40 o 60), el presupuesto de texturas, la intro y la **pantalla completa** (activada por defecto; apagada, el juego se abre en ventana). La ventana del juego ahora se llama **ItsNotPasttelito VI**.
- Para cambiar las teclas: copia `controls.example.ini` como `controls.ini` dentro de la carpeta `larp` del launcher.

#### Mod menu (experimental)

- **Nuevo: mod menu opcional ([Kerosene](https://github.com/ACDevkit/Kerosene), sobre [ViceHook](https://github.com/0x000NULL/vicehook)), con trucos para el modo historia:** armas, vehículos, personaje y ropa, NPCs, teletransporte (más de 1.400 lugares), noclip, cámara libre, clima y más.
- **Viene apagado. Se activa en Ajustes → Mod menu; apagado no se carga nada y el juego va igual que siempre.**
- En el juego se abre con **F4** (en el mando: RB + cruceta izquierda); noclip con **F11**. Sus teclas no chocan con las de larp (F5 a F10). El menú está en inglés.
- Es experimental: puede dar errores y afectar a tus partidas si guardas con algo cambiado. El launcher te avisa al activarlo y al jugar (con "no volver a mostrar"), y guarda una copia de tus partidas en cada inicio.
- Si envías un informe con el mod menu activado, lleva también el final de su registro (`ViceHook.log`).
- Kerosene y ViceHook son MIT y los compila GitHub Actions desde su código (commits fijados). Gracias a sus autores.

#### Shaders

- **Compilar shaders es opcional: no hace falta para jugar, pero ayuda mucho al rendimiento.**
- **Funciona como en larp: prepara los gráficos que ya usaste, así que primero juega una vez.** Lo que no esté listo se prepara mientras juegas (puede dar tirones).
- Los shaders de VIctory no sirven para larp: se borran para liberar espacio.

#### Tus partidas

- **La primera vez, tus partidas del launcher se copian solas a la carpeta nueva y se comprueban byte a byte. Solo después se borra lo viejo de ItsNotPasttelito.**
- Si no tenías partidas aquí, el launcher busca las de VIctory-NVIDIA o de otra instalación de larp y te pregunta cuál copiar. Solo copia: nunca borra ni cambia esas carpetas.
- A mano: con los juegos cerrados, copia `saves` y `storage` de `<origen>\data\7952987A` a `%LOCALAPPDATA%\ItsNotPasttelito\larp\data\7952987A`.
- Todo va en su propia carpeta (`%LOCALAPPDATA%\ItsNotPasttelito\larp`: `cache`, `data`, `logs`, como lo organiza larp): no choca con larp, VIctory-NVIDIA ni otros que tengas instalados.

#### Importante

- El zip pesa más (unos 130 MB): lleva larp con sus archivos de DLSS y FSR.
- Probado solo en una RTX 4060 de 8 GB; en otras gráficas no está comprobado.

#### Si el juego se cierra

- **En algunos PCs el juego puede cerrarse solo (error de la gráfica `0x887A0005`). Seguimos trabajando en ello.**
- En NVIDIA suele ser la memoria de shaders del driver (512 MB por defecto). Arréglalo una vez en un PowerShell de administrador: `& "<carpeta del launcher>\larp\bin\larp.exe" nv-profile --mb 2048` (`--mb 1024` en gráficas de 8 GB).
- Si sigue pasando, envíanos el informe (**Ajustes → Copiar informe**) en **#bugs-report** de nuestro Discord.

#### Gráficas y sistemas

- larp funciona en NVIDIA, AMD y Linux (Proton), cada uno con su propia versión de larp. Esta versión del launcher trae la de **NVIDIA para Windows**; estamos trabajando en incluir las de AMD y Linux.

¿Encontraste un bug? Repórtalo en el canal **#bugs-report** de [nuestro Discord](https://discord.gg/CtDcumvRTD). Si te gusta el proyecto, **una estrella en GitHub nos ayuda muchísimo** ⭐

</details>

**ItsNotPasttelito VI** is a Windows launcher for [larp](https://github.com/gamingwithhomie/larp), an experimental
compatibility layer (a fork of [Marvisak/VIctory](https://github.com/Marvisak/VIctory)). It runs **your own copy**
of the game's Xbox Series files on a PC. **No game files are included.**

### Download

`ItsNotPasttelito-VI-{TAG}.zip` (below, under *Assets*) holds:

- `ItsNotPasttelito VI.exe` — the launcher (console, frame rate, full screen, shaders, the optional mod menu, updates, save copies);
- `larp\` — larp v1.1.6, the official package (it is what runs the game);
- `README.md`, `LICENSE` (GPL-3.0-or-later) and `THIRD-PARTY.txt`.

Unzip it into a folder of its own (for example Documents — **not** `C:\Program Files`), keep the
`larp` folder next to the launcher and open `ItsNotPasttelito VI.exe`. Later versions install themselves from
the launcher (**Settings → Updates**); your settings and saves are kept.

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

Windows 10/11 64-bit, an NVIDIA RTX card, 32 GB of RAM recommended, an SSD, and your own copy of the
game's Xbox Series files (v1.0.2.1). Experimental: expect stutters while shaders are made, missing or
dark parts in some scenes, and crashes.

### Credits

[gamingwithhomie/larp](https://github.com/gamingwithhomie/larp) (the engine, GPL-3.0-or-later; source of v1.1.6 at its tag),
Marvisak/VIctory (the original project), trustno1-coder/VIctory-NVIDIA (the base of earlier versions),
[ACDevkit/Kerosene](https://github.com/ACDevkit/Kerosene) and [0x000NULL/vicehook](https://github.com/0x000NULL/vicehook) (the optional mod menu, MIT)
and every contributor named in the README. The NVIDIA DLSS and AMD FSR files come inside larp's official package, under their own licences.
