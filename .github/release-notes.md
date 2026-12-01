## ItsNotPasttelito VI {TAG}

### What's new in v1.0.5 (since v1.0.2)

#### Making shaders: no longer at every update

- **From 1.0.5 on, updating no longer means making the shaders again. Before, every update needed it.**
- **It is only needed if you change your driver or graphics card, if you move the launcher to another folder, or if the emulator changes something important in how it translates shaders. The launcher tells you.**
- **Making them is not required to play, but it helps performance a lot: what is not ready is made while you play, with stutters.**
- Moving to 1.0.5 does need it once, because it brings big changes. With frame generation on, that happens before the game opens the first time: it can take a while, and you can cancel it to play now.

#### New in 1.0.5: the game

- Includes all of VIctory-NVIDIA up to November 29, joined with our fixes, and one fix of theirs from the 30th.
- Water: fixed water that looked wrong (checked in play on an RTX 4060).
- Full light and shadows: 77 shaders of indirect light, shadows, reflections and particles that NVIDIA cards did not draw before. It can be turned off in Settings > Game.
- Textures: far fewer without colour or black, and they load a little faster (in our test session).
- Video memory: what is no longer used is freed better. On an 8 GB RTX 4060 the peak went from 10.4 to 7.2 GB between two different long sessions.
- Free old textures: on by itself on 8 GB cards; off with more memory.
- Reflection estimate off by default (it painted cars in odd colours).
- Intel processors: turned off a change that could close the game (error 0xc000001d).
- The lists of used shaders are saved every 30 seconds: if the game closes badly, only the latest part can be lost.

#### Launcher

- Uses far less processor while idle (measured on our PC: from 45% to 12% of a core).
- Making shaders prepares only what you really used (once you have played a while), and "Shaders up to date" no longer keeps asking for what cannot be made.
- The progress bar follows the real progress. Cancelling no longer shows false notices or closes the game.
- New F1 options in Settings too: controls, vehicle camera auto-center, shadow lift and automatic DLSS model.
- Tells you if another game is already open, instead of opening a second one.
- Settings are not lost in a power cut or when the file is busy.
- The window adapts to small screens.
- The notice of a new version is no longer lost, and Esc no longer answers "no" to the DLSS or FSR downloads.
- Three quick qualities: 540p, 720p and 1440p (Series X); there are more in Settings. The 1080p of Series S with DLAA is gone: the game stopped at the start with it. Whoever had it moves to 720p.

#### Cards under 12 GB (8 GB ones, for example)

- Not very stable yet: their memory fills up quickly.
- Some textures may not load in time and look gray, black or blurry, mostly when going fast.
- In cinematic mode, while you are still in a vehicle, the FPS can drop a lot because of the motion blur and other effects of that camera. They go up again when you drive.
- They can also drop in very busy areas.
- Recommended: 540p. Series X (1440p) may be slow or close.

#### Important

- Saves, settings and shaders now live in their own folder (`%LOCALAPPDATA%\ItsNotPasttelito\victory`). The first time it asks whether to copy your VIctory saves; the old folder is left alone.
- Tested only on an 8 GB RTX 4060; not verified on other cards.

Found a bug? Report it in the **#bugs-report** channel of [our Discord](https://discord.gg/CtDcumvRTD). If you like the project, **a star on GitHub helps us a lot** ⭐

<details>
<summary><b>Novedades de la v1.0.5 (español)</b></summary>

#### Compilar shaders: ya no en cada actualización

- **Desde la 1.0.5, actualizar ya no obliga a compilar los shaders otra vez. Antes había que hacerlo con cualquier actualización.**
- **Solo hará falta si cambias de driver o de gráfica, si mueves el launcher a otra carpeta, o si el emulador cambia algo importante en cómo traduce los shaders. El launcher te avisa.**
- **Compilar no es obligatorio para jugar, pero ayuda mucho al rendimiento: lo que no esté listo se prepara mientras juegas y da tirones.**
- Al pasar a la 1.0.5 sí hace falta una vez, porque trae cambios grandes. Con frame gen activado se hace antes de abrir el juego la primera vez: puede tardar, y puedes cancelarlo para jugar ya.

#### Novedades de la 1.0.5: el juego

- Incluye todo VIctory-NVIDIA hasta el 29 de noviembre, unido con nuestros arreglos, y un arreglo suyo del 30.
- Agua: arreglada el agua que se veía mal (comprobado jugando en una RTX 4060).
- Luz y sombras completas: 77 shaders de luz indirecta, sombras, reflejos y partículas que antes no se dibujaban en gráficas NVIDIA. Se puede apagar en Ajustes > Juego.
- Texturas: muchas menos sin color o negras, y cargan un poco más rápido (en nuestra partida de prueba).
- Memoria de vídeo: libera mejor lo que ya no se usa. En una RTX 4060 de 8 GB, el máximo bajó de 10,4 a 7,2 GB entre dos partidas largas distintas.
- Liberar texturas viejas: en gráficas de 8 GB se activa solo; con más memoria queda apagado.
- Reflejos estimados apagados por defecto (pintaban coches de colores raros).
- Procesadores Intel: apagado un cambio que podía cerrar el juego (error 0xc000001d).
- Las listas de shaders usados se guardan cada 30 segundos: si el juego se cierra mal, se pierde como mucho lo último.

#### Launcher

- Gasta mucho menos procesador en reposo (medido en nuestro PC: del 45 % al 12 % de un núcleo).
- Compilar prepara solo lo que de verdad usaste (cuando ya jugaste un rato), y "Shaders al día" ya no se queda pidiendo compilar lo que no se puede preparar.
- Barra de progreso según el avance real. Cancelar ya no muestra avisos falsos ni cierra el juego.
- Opciones nuevas de F1 también en Ajustes: controles, centrar la cámara en vehículos, aclarar sombras y modelo de DLSS automático.
- Avisa si ya hay otro juego abierto, en vez de abrir un segundo.
- Los ajustes no se pierden si se corta la luz o el archivo está ocupado.
- La ventana se adapta a pantallas pequeñas.
- El aviso de versión nueva ya no se pierde, y Esc ya no responde "no" a las descargas de DLSS o FSR.
- Tres calidades rápidas: 540p, 720p y 1440p (Series X); hay más en Ajustes. Quitado el 1080p de Series S con DLAA: el juego se paraba al arrancar con él. Quien lo tenía pasa a 720p.

#### Gráficas de menos de 12 GB (por ejemplo, de 8 GB)

- Todavía no son muy estables: su memoria se llena rápido.
- Algunas texturas pueden no cargar a tiempo y verse grises, negras o borrosas, sobre todo al ir rápido.
- En modo cinemático, cuando estás quieto en un vehículo, los FPS pueden bajar mucho por el desenfoque en movimiento y otros efectos de esa cámara. Al volver a conducir suben.
- También pueden bajar en zonas muy cargadas.
- Recomendado: 540p. Series X (1440p) puede ir lento o cerrarse.

#### Importante

- Partidas, ajustes y shaders van ahora en su propia carpeta (`%LOCALAPPDATA%\ItsNotPasttelito\victory`). La primera vez te pregunta si copiar tus partidas de VIctory; la carpeta antigua no se toca.
- Probado solo en una RTX 4060 de 8 GB; en otras gráficas no está comprobado.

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

Windows 10/11 64-bit, an NVIDIA RTX card (RTX 40/50 for DLSS frame generation), 32 GB of RAM
recommended, an SSD, hardware-accelerated GPU scheduling on, and your own copy of the game's
Xbox Series files (v1.0.2.1). Experimental: expect slow first runs while shaders are made,
missing or dark parts in some scenes, and crashes.

### Credits

Marvisak/VIctory (the original project), trustno1-coder/VIctory-NVIDIA (the base of `victory.exe`),
readmet3xt-lab/foxhound, fxceless and every contributor named in the README. NVIDIA DLSS and AMD
FSR 3 are downloaded from their official sources only if you accept, under their own licences.
