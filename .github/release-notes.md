## ItsNotPasttelito VI {TAG}

> **The first time with this version the shaders are made again (10 to 30 minutes): larp v1.3.0 changed its shader cache format. It starts slow and then speeds up; it is not stuck. Better press Make shaders before you play. It happens again when you update the graphics driver.**

### What's new

#### New engine version: larp v1.3.0

- **The engine moves from larp v1.1.12 to [LarpCity v1.3.0](https://github.com/larpcity/larp/releases/tag/v1.3.0)**, the official package (checked against its SHA-256): everything from v1.2 and v1.3.0.
- Fixes a crash after about 30 minutes of play ("index out of bounds").
- Faster loading (the game's archives are read about 4x faster) and less processor use.
- Graphics: stair-stepped shadows on NVIDIA and reflections in 4x4 squares fixed; no flicker on the car with DLSS frame generation.
- Aircraft: throttle on W/S with the Classic keyboard layout.
- `play.log` starts with larp's version, Windows, processor, RAM, card and driver, so bug reports tell more.

#### Launcher

- If you already use another larp **v1.3.0 or newer** and made shaders there, the launcher offers to copy them. Older versions' ones are no longer offered: with 1.3.0 every shader is translated again.
- When updating it deletes the replacement shaders larp 1.1.12 had and 1.3.0 no longer carries (larp would still use them).

#### Mod menu (experimental): Kerosene 0.10.0

- **The mod menu moves from [Kerosene](https://github.com/ACDevkit/Kerosene) 0.8.1 to 0.10.0**, built by us from its source. **F4** still opens it (pad: RB + d-pad left) and **F11** is noclip; F5 to F10 are larp's.
- Fixed the menu not showing in full screen.
- A wardrobe for any ped (NPCs, spawned peds and models) and Jason's and Lucia's Body Shape (experimental, for game 1.0.2.1), Character Looks, and outfits are saved properly.
- 310 animals (and controls as one), Run Speed up to 5x, No Ragdoll holds against explosions, No Trackers when spawning cars, police and service cars, every weather and snow.
- Still experimental: it may affect your saves if you save with something changed. **It comes off; turn it on in Settings → Mod menu.**

#### If the game closes

- **On some PCs the game may close by itself (a graphics card error, `0x887A0005`).**
- On NVIDIA, once, from an administrator PowerShell: `& "<launcher folder>\larp\bin\larp.exe" nv-profile --mb 2048` (`--mb 1024` on 8 GB cards). To put it back as it was: `nv-profile --remove`. If you made an NVIDIA Profile Inspector profile for `larp.exe` by hand, delete it: it can override this setting.
- If it keeps happening, send us the report (**Settings → Copy report**) in **#bugs-report** on our Discord.

Found a bug? Report it in the **#bugs-report** channel of [our Discord](https://discord.gg/CtDcumvRTD). If you like the project, **a star on GitHub helps us a lot** ⭐

<details>
<summary><b>Novedades (español)</b></summary>

> **La primera vez con esta versión se vuelven a compilar los shaders (de 10 a 30 minutos): larp v1.3.0 cambió el formato de la caché de shaders. Al principio va lento y luego acelera; no está colgado. Mejor pulsa Compilar shaders antes de jugar. Pasará de nuevo si actualizas el driver de la gráfica.**

#### Nueva versión del motor: larp v1.3.0

- **El motor pasa de larp v1.1.12 a [LarpCity v1.3.0](https://github.com/larpcity/larp/releases/tag/v1.3.0)**, el paquete oficial (comprobado con su SHA-256): trae todo lo de v1.2 y v1.3.0.
- Arregla un cierre tras unos 30 minutos de juego ("index out of bounds").
- Carga más rápida (los archivos del juego se leen unas 4 veces más rápido) y menos uso de procesador.
- Gráficos: sombras en escalera en NVIDIA y reflejos en cuadros de 4x4 arreglados; sin parpadeo en el coche con la generación de fotogramas de DLSS.
- Aviones: acelerador con W/S en la distribución de teclado clásica.
- El `play.log` empieza con la versión de larp, Windows, procesador, RAM, gráfica y driver, así los informes de errores dicen más.

#### Launcher

- Si ya usas otro larp **v1.3.0 o más nuevo** y compilaste shaders allí, el launcher te ofrece copiarlos. Los de versiones anteriores ya no: con la 1.3.0 todos los shaders se vuelven a traducir.
- Al actualizar borra los shaders de reemplazo que traía larp 1.1.12 y la 1.3.0 ya no lleva (larp los seguiría usando).

#### Mod menu (experimental): Kerosene 0.10.0

- **El mod menu pasa de [Kerosene](https://github.com/ACDevkit/Kerosene) 0.8.1 a 0.10.0**, compilado por nosotros desde su código. Sigue abriéndose con **F4** (mando: RB + cruceta izquierda) y noclip con **F11**; las teclas F5 a F10 son de larp.
- Arreglado el menú invisible en pantalla completa.
- Guardarropa para cualquier personaje (NPCs, peds spawneados y modelos) y Body Shape de Jason y Lucia (experimentales, para el juego 1.0.2.1), Character Looks, y los trajes se guardan bien.
- 310 animales (y controles al ser uno), Run Speed hasta 5x, No Ragdoll aguanta explosiones, No Trackers al spawnear coches, policía y servicios, todos los climas y nieve.
- Sigue siendo experimental: puede afectar a tus partidas si guardas con algo cambiado. **Viene apagado; actívalo en Ajustes → Mod menu.**

#### Si el juego se cierra

- **En algunos PCs el juego puede cerrarse solo (error de la gráfica `0x887A0005`).**
- En NVIDIA, una vez, en un PowerShell de administrador: `& "<carpeta del launcher>\larp\bin\larp.exe" nv-profile --mb 2048` (`--mb 1024` en gráficas de 8 GB). Para dejarlo como estaba: `nv-profile --remove`. Si hiciste a mano un perfil de NVIDIA Profile Inspector para `larp.exe`, bórralo: puede pisar este ajuste.
- Si sigue pasando, envíanos el informe (**Ajustes → Copiar informe**) en **#bugs-report** de nuestro Discord.

¿Encontraste un bug? Repórtalo en el canal **#bugs-report** de [nuestro Discord](https://discord.gg/CtDcumvRTD). Si te gusta el proyecto, **una estrella en GitHub nos ayuda muchísimo** ⭐

</details>

**ItsNotPasttelito VI** is a Windows launcher for [larp](https://github.com/larpcity/larp), an experimental
compatibility layer (a fork of [Marvisak/VIctory](https://github.com/Marvisak/VIctory)). It runs **your own copy**
of the game's Xbox Series files on a PC. **No game files are included.**

### Download

`ItsNotPasttelito-VI-{TAG}.zip` (below, under *Assets*) holds:

- `ItsNotPasttelito VI.exe` — the launcher (console, frame rate, full screen, shaders, the optional mod menu, updates, save copies);
- `larp\` — larp (LarpCity) v1.3.0, the official package (it is what runs the game);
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

[larpcity/larp](https://github.com/larpcity/larp) (the engine, GPL-3.0-or-later; source of v1.3.0 at its tag),
Marvisak/VIctory (the original project), trustno1-coder/VIctory-NVIDIA (the base of earlier versions),
[ACDevkit/Kerosene](https://github.com/ACDevkit/Kerosene) and [0x000NULL/vicehook](https://github.com/0x000NULL/vicehook) (the optional mod menu, MIT)
and every contributor named in the README. The NVIDIA DLSS and AMD FSR files come inside larp's official package, under their own licences.
