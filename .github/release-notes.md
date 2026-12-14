## ItsNotPasttelito VI {TAG}

### What's new

#### Your story

- **New on the main screen: a ring with how much of the story your save has completed, and the mission's name.**
- Settings > Profiles shows each profile's, without switching to it.

#### Importing saves

- **You can now import saves from other PC emulators, such as Victory or Mandy, and PS5 ones already converted with GTA6 Save to Anything.**
- The launcher tells you which profile the save goes into before importing it. When it is done it shows the mission and the percentage.
- Your profile's game settings are kept when the imported save does not bring its own.

#### Engines

- **"Fix" now works with Vodka too: if the graphics card resets and the game closes ("device removed"), the launcher changes the NVIDIA driver setting for you.**
- larp 1.3.1 included: it fixes black or flickering objects and blocky shadows. The first time it makes its shaders again.
- With Vodka, if you bought the Ultimate Edition, you can say so in Settings > Game engine.

#### Error report

- The report now includes a log of what the launcher did, and it no longer shows your Windows user name.

#### Support us

- If you find bugs, report them in the #bugs-report channel of our Discord. A star on GitHub helps us a lot. Thank you!

<details>
<summary><b>Novedades (español)</b></summary>

#### Tu historia

- **Nuevo en la pantalla de inicio: un círculo con el porcentaje de la historia de tu partida y el nombre de la misión.**
- En Ajustes > Perfiles se ve el de cada perfil, sin tener que cambiar a él.

#### Importar partidas

- **Ahora puedes importar partidas de otros emuladores de PC, como Victory o Mandy, y las de PS5 ya convertidas con GTA6 Save to Anything.**
- El launcher te dice en qué perfil entra la partida antes de importarla. Al terminar te enseña la misión y el porcentaje.
- Los ajustes del juego de tu perfil se conservan si la partida importada no trae los suyos.

#### Motores

- **«Solucionar» funciona también con Vodka: si la gráfica se reinicia y el juego se cierra («device removed»), el launcher cambia el ajuste del driver de NVIDIA por ti.**
- larp 1.3.1 incluido: arregla objetos negros o que parpadean y sombras a cuadros. La primera vez vuelve a preparar los shaders.
- Con Vodka, si compraste la Ultimate Edition, puedes indicarlo en Ajustes > Motor del juego.

#### Informe de errores

- El informe incluye ahora un registro de lo que hizo el launcher y ya no muestra tu nombre de usuario de Windows.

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
