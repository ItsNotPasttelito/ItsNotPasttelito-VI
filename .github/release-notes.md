## ItsNotPasttelito VI {TAG}

### What's new

#### Game engine

- **New in Settings > Game engine: choose which emulator opens the game. larp is still the usual one; now you can also use Vodka or add your own.**
- Vodka: in our tests with an RTX 4060 it gave 30% to 60% more FPS than larp, and almost twice as many in one scene. The first time it makes its shaders, which may take 20 minutes or more.
- With an NVIDIA RTX card of 6 to 16 GB, the launcher offers it to you in one click. It is your choice: nothing changes if you pick "Later".
- Custom: paste the GitHub link of another emulator that comes from larp. The launcher checks whether it is compatible and, if not, tells you why.
- Install, switch, go back to an earlier version or delete, the same as with larp. Every download is checked against its SHA-256.

#### Saves and shaders

- **Your saves are the same in every engine. Before you play with another one a copy is kept, which you can restore in Settings > Folders and help.**
- Each engine has its own folder, shaders and F10 settings: they never mix, and going back to larp takes one click.
- Already used Vodka on this PC? The launcher offers to copy the shaders it made. Your other Vodka is not touched.

#### Launcher updates

- **The launcher looks for new versions every time you open it and every few minutes while it stays open. It used to do so once a day, so the notice could come late.**
- If the connection fails, it tries again. It does not update while the game is open, and it always checks the package before installing it.

#### Mod menu

- **Kerosene 0.11.0 installs correctly now: the launcher used to refuse the new package.**
- Your keys are kept and do not clash with the game's.

#### Fixes

- The notices about shaders say what really happens: they are only made again if the new version changed how they are made.
- Making shaders, the error report and the folders show the engine you are using.

#### Support us

- If you find bugs, report them in the #bugs-report channel of our Discord. A star on GitHub helps us a lot. Thank you!

<details>
<summary><b>Novedades (español)</b></summary>

#### Motor del juego

- **Nuevo en Ajustes > Motor del juego: elige qué emulador abre el juego. larp sigue siendo el de siempre; ahora también puedes usar Vodka o añadir el tuyo.**
- Vodka: en nuestras pruebas con una RTX 4060 dio entre un 30 % y un 60 % más de FPS que larp, y en alguna escena casi el doble. La primera vez prepara sus shaders y puede tardar 20 minutos o más.
- Si tienes una NVIDIA RTX de 6 a 16 GB, el launcher te ofrece usarlo con un clic. Tú decides: nada cambia si eliges «Después».
- Personalizado: pega el enlace de GitHub de otro emulador derivado de larp. El launcher comprueba si es compatible y, si no lo es, te dice por qué.
- Instala, cambia, vuelve a una versión anterior o elimina, igual que con larp. Cada descarga se comprueba con su huella SHA-256.

#### Partidas y shaders

- **Tus partidas son las mismas en todos los motores. Antes de jugar con otro se guarda una copia, que puedes restaurar en Ajustes > Carpetas y ayuda.**
- Cada motor tiene su carpeta, sus shaders y sus ajustes de F10: no se mezclan y puedes volver a larp con un clic.
- ¿Ya usabas Vodka en este PC? El launcher te ofrece copiar los shaders que ya hizo. Tu otro Vodka no se toca.

#### Actualizaciones del launcher

- **El launcher busca versiones nuevas cada vez que lo abres y cada pocos minutos mientras sigue abierto. Antes lo hacía una vez al día y el aviso podía tardar en salir.**
- Si falla la conexión, lo intenta de nuevo. No se actualiza con el juego abierto y comprueba siempre el paquete antes de instalarlo.

#### Mod menu

- **Kerosene 0.11.0 ya se instala bien: antes el launcher rechazaba el paquete nuevo.**
- Tus teclas se mantienen y no chocan con las del juego.

#### Arreglos

- Los avisos sobre shaders dicen lo que pasa de verdad: solo se preparan otra vez si la versión nueva cambió la forma de hacerlos.
- Compilar shaders, el informe de errores y las carpetas muestran el motor que estás usando.

#### Apóyanos

- Si encuentras errores, repórtalos en el canal #bugs-report de nuestro Discord. Una estrella en GitHub nos ayuda muchísimo. ¡Gracias!

</details>

### Download

`ItsNotPasttelito-VI-{TAG}.zip` (below, under *Assets*) holds:

- `ItsNotPasttelito VI.exe` — the launcher (console, frame rate, full screen, shaders, the optional mod menu, updates, save copies);
- `larp\` — larp (LarpCity) v1.3.0, the official package (it is what runs the game; Vodka and other engines are downloaded only if you choose them);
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
[skuza-oss/vodka](https://github.com/skuza-oss/vodka) (the optional Vodka engine, downloaded from its own page),
[skuza-oss/vodka](https://github.com/skuza-oss/vodka) (the optional Vodka engine, downloaded from its own page),
[skuza-oss/vodka](https://github.com/skuza-oss/vodka) (the optional Vodka engine, downloaded from its own page),
[skuza-oss/vodka](https://github.com/skuza-oss/vodka) (the optional Vodka engine, downloaded from its own page),
[skuza-oss/vodka](https://github.com/skuza-oss/vodka) (the optional Vodka engine, downloaded from its own page),
[skuza-oss/vodka](https://github.com/skuza-oss/vodka) (the optional Vodka engine, downloaded from its own page),
[skuza-oss/vodka](https://github.com/skuza-oss/vodka) (the optional Vodka engine, downloaded from its own page),
and every contributor named in the README. The NVIDIA DLSS and AMD FSR files come inside larp's official package, under their own licences.
