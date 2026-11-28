## ItsNotPasttelito VI {TAG}

### What's new in v1.0.2

- **The sea is blue again**: water light and reflections on by default, without the dark squares.
- **Fewer video memory problems**: in our tests on an 8 GB card, from 36 "out of VRAM" warnings in 35 min to 0 in 44 min.
- **Textures that load late (black) now fix themselves.**
- **More performance on big CPUs** (24 threads or more) and **fewer stutters** when the game makes new shaders.
- **Launcher**: language picker the first time, patch notes inside the launcher, DLSS / FSR 3 downloads show their progress, a notice when your card is not compatible, a fix for the FSR 3 frame generation crash without DLSS, **Copy report** to ask for help when the game closes, and **Install (recommended)** for updates.
- After updating, shaders are prepared again once; with frame generation on, the first start closes and reopens by itself once (this is normal).

Found a bug? Report it in the **#bugs-report** channel of [our Discord](https://discord.gg/CtDcumvRTD). If you like the project, **a star on GitHub helps us a lot** ⭐

<details>
<summary><b>Novedades de la v1.0.2 (español)</b></summary>

- **El mar vuelve a verse azul**: luz y reflejos del agua activados por defecto y sin los cuadros oscuros.
- **Menos problemas de memoria de vídeo**: en nuestras pruebas con una gráfica de 8 GB, de 36 avisos "out of VRAM" en 35 min a 0 en 44 min.
- **Las texturas que tardan en cargar (negras) ahora se arreglan solas.**
- **Más rendimiento en CPUs grandes** (24 hilos o más) y **menos tirones** cuando el juego crea shaders nuevos.
- **Launcher**: selector de idioma la primera vez, notas del parche dentro del launcher, las descargas de DLSS / FSR 3 muestran su progreso, aviso si tu gráfica no es compatible, arreglado el crash con frame gen FSR 3 sin DLSS, **Copiar informe** para pedir ayuda si el juego se cierra e **Instalar (recomendado)** para las actualizaciones.
- Tras actualizar, los shaders se vuelven a preparar una vez; con frame gen activado, el primer inicio se cierra y se abre solo una vez (es normal).

¿Encontraste un bug? Repórtalo en el canal **#bugs-report** de [nuestro Discord](https://discord.gg/CtDcumvRTD). Si te gusta el proyecto, **una estrella en GitHub nos ayuda muchísimo** ⭐

</details>

**ItsNotPasttelito VI** is a Windows launcher for `victory.exe`, an experimental compatibility layer
(a fork of [VIctory-NVIDIA](https://github.com/trustno1-coder/VIctory-NVIDIA)). It runs **your own copy**
of the game's Xbox Series files on a PC. **No game files are included.**

### Download

`ItsNotPasttelito-VI-{TAG}.zip` (below, under *Assets*) holds:

- `ItsNotPasttelito VI.exe` — the launcher (settings, DLSS, frame generation, shaders, updates, save backups);
- `victory.exe` — the compatibility layer the launcher starts (it is what runs the game);
- `README.md` and `LICENSE` (GPL-3.0-or-later).

Unzip it into a folder of its own (for example Documents — **not** `C:\Program Files`), keep both
`.exe` files together and open `ItsNotPasttelito VI.exe`. Later versions install themselves from
the launcher (**Settings → Updates**); your settings, saves and shaders are kept.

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

Windows 10/11 64-bit, an NVIDIA RTX card (RTX 40/50 for DLSS frame generation), 32 GB of RAM
recommended, an SSD, hardware-accelerated GPU scheduling on, and your own copy of the game's
Xbox Series files (v1.0.2.1). Experimental: expect slow first runs while shaders are made,
missing or dark parts in some scenes, and crashes.

### Credits

Marvisak/VIctory (the original project), trustno1-coder/VIctory-NVIDIA (the base of `victory.exe`),
readmet3xt-lab/foxhound, fxceless and every contributor named in the README. NVIDIA DLSS and AMD
FSR 3 are downloaded from their official sources only if you accept, under their own licences.
