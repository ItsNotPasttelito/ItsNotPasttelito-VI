## ItsNotPasttelito VI {TAG}

> **The first time with this version the shaders are made again (about 30 minutes): larp v1.1.7+ keeps its shader cache per graphics card and driver. Better press Make shaders before you play. It happens again when you update the graphics driver.**

### What's new

#### New engine version: larp v1.1.12

- **The engine moves from [larp](https://github.com/gamingwithhomie/larp) v1.1.6 to v1.1.12**, the official package as larp's author publishes it (checked against its SHA-256): everything from v1.1.7 to v1.1.12.
- Fixes blocky shadows and corrupted characters on NVIDIA drivers 616–620 (RTX 20, 30, 40 and 50).
- Less stutter: the waits of about 5 seconds are gone and, from the second session on, what was already drawn stays in memory (less stutter while driving).
- More FPS and fewer spikes (larp measured 12% more on an 8 GB RTX 3070 Ti), and more memory protection on 8–10 GB cards and 16–32 GB PCs.
- Fixes the RAM leak, audio cuts, RTX 50 cards closing when entering the world, and NVIDIA drivers 616–620 using tens of GB of RAM to compile.
- Series S: the default picture is capped at 1920x1080 (the interface no longer looks badly scaled) and, with DLSS or FSR, the game's TAA is skipped (less blur).
- Direct mouse camera by default. In F10: control profiles (horn G, radio Q, lights H), keyboard or pad mode, a performance preset, multi-frame generation (RTX 40/50) and 32:9 output.

#### Launcher

- **If you already use original larp (v1.1.7 or newer) and made shaders there, the launcher finds them and offers to copy them**, so you do not make them again. Only once, and only if you lack more than half. Its folder is only read (nothing in it is changed or linked): each larp keeps its own.
- Deletes only the old shader cache folder larp no longer uses (`larp\cache\pipelines\blobs`, a few GB). Once, in the background, without touching your saves.
- The game window is called **ItsNotPasttelito VI** also while making shaders and when larp restarts itself, and carries the game's logo (taken from your own copy) in the taskbar.
- The **Make shaders** button shows **Made ✓** when they are ready. Make them again after playing new areas or updating the driver.

#### Mod menu (experimental)

- An optional mod menu ([Kerosene](https://github.com/ACDevkit/Kerosene), on [ViceHook](https://github.com/0x000NULL/vicehook)) with story-mode cheats. **It comes off; turn it on in Settings → Mod menu.** Off, nothing is loaded.
- In the game **F4** opens it (on a pad: RB + d-pad left); noclip with **F11**. The menu is in English.
- It is experimental: it may cause errors and affect your saves if you save with something changed. Spawn things one at a time.

#### If the game closes

- **On some PCs the game may close by itself (a graphics card error, `0x887A0005`). larp does not promise a fix yet.**
- On NVIDIA, once, from an administrator PowerShell: `& "<launcher folder>\larp\bin\larp.exe" nv-profile --mb 2048` (`--mb 1024` on 8 GB cards). To put it back as it was: `nv-profile --remove`.
- If it keeps happening, send us the report (**Settings → Copy report**) in **#bugs-report** on our Discord.

Found a bug? Report it in the **#bugs-report** channel of [our Discord](https://discord.gg/CtDcumvRTD). If you like the project, **a star on GitHub helps us a lot** ⭐

<details>
<summary><b>Novedades (español)</b></summary>

> **La primera vez con esta versión se vuelven a compilar los shaders (unos 30 minutos): larp v1.1.7+ guarda la caché de shaders por gráfica y driver. Mejor pulsa Compilar shaders antes de jugar. Pasará de nuevo si actualizas el driver de la gráfica.**

#### Nueva versión del motor: larp v1.1.12

- **El motor pasa de [larp](https://github.com/gamingwithhomie/larp) v1.1.6 a v1.1.12**, el paquete oficial tal cual lo publica su autor (comprobado con su SHA-256): trae todo lo de v1.1.7 a v1.1.12.
- Arregla las sombras pixeladas y los personajes corruptos con los drivers NVIDIA 616–620 (RTX 20, 30, 40 y 50).
- Menos tirones: quita las esperas de unos 5 segundos y, desde la segunda partida, guarda en memoria los gráficos que ya se dibujaron (menos tirones al conducir).
- Más FPS y menos picos (larp midió un 12% más en una RTX 3070 Ti de 8 GB) y más protección de memoria en gráficas de 8–10 GB y PCs de 16–32 GB.
- Arregla la fuga de RAM, los cortes del audio, el cierre de las RTX 50 al entrar al mundo y que el driver NVIDIA 616–620 gastara decenas de GB de RAM al compilar.
- Series S: la imagen por defecto se limita a 1920x1080 (la interfaz ya no se ve mal escalada) y, con DLSS o FSR, se quita el TAA del juego (menos borroso).
- Cámara con ratón directa por defecto. En F10: perfiles de controles (claxon G, radio Q, luces H), modo teclado o mando, preset de rendimiento, generación de varios fotogramas (RTX 40/50) y salida 32:9.

#### Launcher

- **Si ya usas larp original (v1.1.7 o más nuevo) y compilaste shaders allí, el launcher lo detecta y te ofrece copiarlos**, para no compilarlos otra vez. Una sola vez, y solo si a ti te falta más de la mitad. Su carpeta solo se lee (no se cambia ni se enlaza nada): cada larp sigue con lo suyo.
- Borra solo la carpeta vieja de la caché de shaders que larp ya no usa (`larp\cache\pipelines\blobs`, unos GB). Una vez, en segundo plano, sin tocar tus partidas.
- La ventana del juego se llama **ItsNotPasttelito VI** también al compilar shaders y si larp se reinicia solo, y lleva el logo del juego (sacado de tu propia copia) en la barra de tareas.
- El botón **Compilar shaders** muestra **Compilados ✓** cuando ya están listos. Vuelve a compilar después de jugar zonas nuevas o de actualizar el driver.

#### Mod menu (experimental)

- Mod menu opcional ([Kerosene](https://github.com/ACDevkit/Kerosene), sobre [ViceHook](https://github.com/0x000NULL/vicehook)) con trucos para el modo historia. **Viene apagado; se activa en Ajustes → Mod menu.** Apagado no se carga nada.
- En el juego se abre con **F4** (en el mando: RB + cruceta izquierda); noclip con **F11**. El menú está en inglés.
- Es experimental: puede dar errores y afectar a tus partidas si guardas con algo cambiado. Spawnea las cosas de una en una.

#### Si el juego se cierra

- **En algunos PCs el juego puede cerrarse solo (error de la gráfica `0x887A0005`). larp no promete arreglarlo todavía.**
- En NVIDIA, una vez, en un PowerShell de administrador: `& "<carpeta del launcher>\larp\bin\larp.exe" nv-profile --mb 2048` (`--mb 1024` en gráficas de 8 GB). Para dejarlo como estaba: `nv-profile --remove`.
- Si sigue pasando, envíanos el informe (**Ajustes → Copiar informe**) en **#bugs-report** de nuestro Discord.

¿Encontraste un bug? Repórtalo en el canal **#bugs-report** de [nuestro Discord](https://discord.gg/CtDcumvRTD). Si te gusta el proyecto, **una estrella en GitHub nos ayuda muchísimo** ⭐

</details>

**ItsNotPasttelito VI** is a Windows launcher for [larp](https://github.com/gamingwithhomie/larp), an experimental
compatibility layer (a fork of [Marvisak/VIctory](https://github.com/Marvisak/VIctory)). It runs **your own copy**
of the game's Xbox Series files on a PC. **No game files are included.**

### Download

`ItsNotPasttelito-VI-{TAG}.zip` (below, under *Assets*) holds:

- `ItsNotPasttelito VI.exe` — the launcher (console, frame rate, full screen, shaders, the optional mod menu, updates, save copies);
- `larp\` — larp v1.1.12, the official package (it is what runs the game);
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

[gamingwithhomie/larp](https://github.com/gamingwithhomie/larp) (the engine, GPL-3.0-or-later; source of v1.1.12 at its tag),
Marvisak/VIctory (the original project), trustno1-coder/VIctory-NVIDIA (the base of earlier versions),
[ACDevkit/Kerosene](https://github.com/ACDevkit/Kerosene) and [0x000NULL/vicehook](https://github.com/0x000NULL/vicehook) (the optional mod menu, MIT)
and every contributor named in the README. The NVIDIA DLSS and AMD FSR files come inside larp's official package, under their own licences.
