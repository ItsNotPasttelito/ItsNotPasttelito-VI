## ItsNotPasttelito VI {TAG}

### What's new

#### New Mods section

- **Settings > Mods now shows each mod on its own card: what it does, who made it, whether it is installed, and its switch.**
- It has Kerosene (trainer menu), ViceX (another trainer menu) and Homestead. Each profile remembers its own.

#### Homestead

- **A new, optional mod by svnvs: buy houses, keep pets and more. Turn it on and the launcher downloads it from its official page, checks the file and sets it up.**
- In the game it opens from the pause menu or with the H key. It works with larp and with Vodka.
- Turning it off does not delete your houses or settings. Its author marks it as a test version: after buying a home, save your game by hand.

#### Kerosene 0.13.1

- **Kerosene moves to 0.13.1 and ViceHook to 0.13, the version it needs to show the vehicle pictures.**
- The launcher tells Kerosene where your game is, so it finds the pictures. Trailers, trains and a few others have none: the game has no picture of them.
- If you already used Kerosene, it updates with the launcher, or it is offered when you press Play.

#### Your mods, better protected

- **When you delete a version of the game, its mods and their data are kept aside instead of being deleted.**
- If a mod update fails halfway, the launcher puts the previous files back and keeps a copy.

#### Support us

- If you find bugs, report them in the #bugs-report channel of our Discord. A star on GitHub helps us a lot. Thank you!

<details>
<summary><b>Novedades (español)</b></summary>

#### Apartado Mods nuevo

- **Ajustes > Mods ahora muestra cada mod en su tarjeta: qué hace, quién lo hizo, si está instalado y su interruptor.**
- Están Kerosene (menú de trucos), ViceX (menú de trucos alternativo) y Homestead. Cada perfil recuerda los suyos.

#### Homestead

- **Mod nuevo, opcional, de svnvs: compra casas, ten mascotas y más. Actívalo y el launcher lo descarga de su página oficial, comprueba el archivo y lo deja listo.**
- En el juego se abre desde el menú de pausa o con la tecla H. Funciona con larp y con Vodka.
- Apagarlo no borra tus casas ni tus ajustes. Es una versión de prueba de su autor: después de comprar una casa, guarda la partida a mano.

#### Kerosene 0.13.1

- **Kerosene pasa a la 0.13.1 y ViceHook a la 0.13, la versión que necesita para mostrar las fotos de los vehículos.**
- El launcher le indica a Kerosene la carpeta de tu juego para que encuentre las fotos. Remolques, trenes y algún otro no tienen: el juego no trae su foto.
- Si ya usabas Kerosene, se actualiza con el launcher, o te lo ofrece al pulsar Jugar.

#### Tus mods, más protegidos

- **Al borrar una versión del juego, sus mods y sus datos se guardan aparte en lugar de borrarse.**
- Si una actualización de mods falla a medias, el launcher vuelve a poner los archivos anteriores y conserva una copia.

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
