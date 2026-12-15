## ItsNotPasttelito VI {TAG}

### What's new

#### DLSS 5 with Vodka

- **If you turn on Neural Rendering (DLSS 5) in Vodka's F10 menu, the launcher offers to download and install it for you, as Vodka does.**
- It asks before downloading (745 MB from GitHub) and checks every file. If you cancel, the game opens anyway.
- It puts the right file for your graphics card: the one signed by NVIDIA on RTX 50, and openNR on RTX 20, 30 and 40.
- A copy is kept: when you change Vodka's version it is put back without downloading again.
- It needs an NVIDIA RTX and the upscaler on (DLSS, FSR or XeSS). Nothing changes with larp.

#### Vintage Vice City Pack

- **With Vodka, if you own the Vintage Vice City Pack, you can say so in Settings > Game engine, below the Ultimate Edition.**

#### Support us

- If you find bugs, report them in the #bugs-report channel of our Discord. A star on GitHub helps us a lot. Thank you!

<details>
<summary><b>Novedades (español)</b></summary>

#### DLSS 5 con Vodka

- **Si activas Neural Rendering (DLSS 5) en el menú F10 de Vodka, el launcher te ofrece descargarlo e instalarlo por ti, como hace Vodka.**
- Te pregunta antes de descargar (745 MB desde GitHub) y comprueba cada archivo. Si cancelas, el juego abre igual.
- Pone el archivo correcto para tu gráfica: el firmado por NVIDIA en las RTX 50, y openNR en las RTX 20, 30 y 40.
- Se guarda una copia: al cambiar de versión de Vodka se vuelve a poner sin descargar otra vez.
- Necesita una NVIDIA RTX y el escalador activo (DLSS, FSR o XeSS). Con larp no cambia nada.

#### Vintage Vice City Pack

- **Con Vodka, si tienes el Vintage Vice City Pack, puedes indicarlo en Ajustes > Motor del juego, debajo de la Ultimate Edition.**

#### Apóyanos

- Si encuentras errores, repórtalos en el canal #bugs-report de nuestro Discord. Una estrella en GitHub nos ayuda muchísimo. ¡Gracias!

</details>

### Download

`ItsNotPasttelito-VI-{VERSION}.zip` (below, under *Assets*) holds:

- `ItsNotPasttelito VI.exe` — the launcher (console, frame rate, full screen, shaders, the optional mod menu, updates, save copies);
- `larp\` — larp (LarpCity) v1.3.1, the official package (it is what runs the game; Vodka and other engines are downloaded only if you choose them);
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
  **GitHub build attestation**: `gh attestation verify ItsNotPasttelito-VI-{VERSION}.zip --repo {REPO}`
  (or see the *Attestations* page of this repository).
- SHA-256 of the zip: `{SHA256}`
- Or build it yourself from the source (see the README).

### Requirements

Windows 10/11 64-bit, an NVIDIA RTX card, 32 GB of RAM recommended, an SSD, and your own copy of the
game's Xbox Series files (v1.0.2.1). Experimental: expect stutters while shaders are made, missing or
dark parts in some scenes, and crashes.

### Credits

[larpcity/larp](https://github.com/larpcity/larp) (the engine, GPL-3.0-or-later; source of v1.3.1 at its tag),
Marvisak/VIctory (the original project), trustno1-coder/VIctory-NVIDIA (the base of earlier versions),
[ACDevkit/Kerosene](https://github.com/ACDevkit/Kerosene) and [0x000NULL/vicehook](https://github.com/0x000NULL/vicehook) (the optional mod menu, MIT)
[skuza-oss/vodka](https://github.com/skuza-oss/vodka) (the optional Vodka engine, downloaded from its own page),
and every contributor named in the README. The NVIDIA DLSS and AMD FSR files come inside larp's official package, under their own licences.
