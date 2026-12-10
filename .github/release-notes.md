## ItsNotPasttelito VI {TAG}

### What's new

#### Before you play

- **No need to compile shaders again: this update keeps your cache as it is. Open the launcher and play as always.**
- Your save, backups and settings move to your first profile by themselves, with nothing lost. After these notes you can give it your name and a photo.

#### Version management

- **New section Settings > larp versions: find and install new larp versions without waiting for a launcher update, switch between them or go back to an earlier one whenever you want.**
- Each download is checked against its SHA-256 before it is installed: if the file does not match, nothing is installed.
- Package for your graphics card: automatic (detects NVIDIA or AMD) or chosen by hand.
- Custom versions: add a larp you already have (a test or modified one). Choose the folder you get when you unzip its .zip, or its larp.exe directly; the launcher uses it where it is, without copying or changing it.
- Automatic larp updates: when the launcher opens it tells you about the recommended stable version and asks before installing it. It never installs test versions by itself.
- The options in Settings > Game follow the larp version in use: the ones it does not support are greyed out and new ones show up by themselves.
- Your saves, settings and shader cache are not touched when you install, switch or delete versions; they all share the same cache with no conflicts.
- In Folders and help you can see every version you have on this PC and which one is in use.

#### Profiles

- **Up to 5 profiles on the same PC, each with its own name and photo (8 to choose from).**
- Each profile has its own saves, backups, playtime and mod menus: ideal when several people play on one PC, or to keep one for the normal story and another with mods.
- Switch profiles from your name at the top right ("Who's playing?") or in Settings > Profiles.
- When you delete a profile, the launcher offers to keep its saves in a .zip first; deleting them too needs your explicit confirmation, and everything goes to the Recycle Bin.
- While the game is open, profiles cannot be switched, created or deleted, so nothing gets mixed up.

#### Mod menus

- **New tab Settings > Mod menu, with a card for each menu.**
- Kerosene 0.10.1, its author's official build: the launcher updates it straight from Kerosene's official page as soon as a new one is out, checks the file and that it is compatible, and sets its keys so they do not clash with larp's.
- If a new Kerosene version does not load or the game closes at the start, the launcher goes back to the previous one by itself and tells you. You can also go back yourself.
- ViceX, optional: a second mod menu, installed and updated from its official page.
- Choose each menu's key by pressing it. larp's keys (F5–F10) are protected.
- If you turn both menus on at once, the launcher warns you. Each profile remembers which menus it has on.

#### Saves

- **Export and import saves (Settings > Folders and help): give your save to a friend or to another profile.**
- Import takes the .zip exported with the launcher or the save's folder as it is: one button, and the launcher tells which one it is.
- Restore backups: go back to any of your save's automatic backups.
- Before importing or restoring, the launcher keeps your saves in a backup that is never deleted by itself: you can always go back.
- Backups are made safely: a half-made backup is never left, and two in a row do not overwrite each other.

#### If the game closes

- **If the game closes with the NVIDIA graphics error "device removed" (0x887A0005), the warning explains why and has a Fix button, which raises the NVIDIA driver's shader memory (Windows will ask for Administrator permission).**
- The same warning has the command to do it by hand, "Copy command" and "Copy error report".
- If it keeps happening, send us the report in #bugs-report on our Discord.

#### More new things

- Playtime per profile, and the date of the last session.
- Share settings: export your launcher settings to a file and give them to a friend.
- Start over: "Reset larp settings" puts the game's settings back to larp's; "Delete launcher data" leaves it as freshly installed and asks first whether to keep your saves (everything goes to the Recycle Bin).
- larp news: read what each version brings before installing it.
- New About section, with links to support us (a star on GitHub) and to our Discord.
- The new launcher version notice shows at the top, next to your profile.

#### Fixes

- Playtime counted about half of the real time.
- After importing shared settings, the next start put some values back to their defaults.
- After closing the game, some buttons in Settings could stay disabled.
- If the PC turns off in the middle of a save change, it recovers by itself before you play.
- The clean-up after an update only touches the launcher's folder.
- Many clearer texts, in Spanish and English.

#### Support us

- If you find bugs, report them in the #bugs-report channel on our Discord. A star on GitHub helps us a lot. Thank you!

<details>
<summary><b>Novedades (español)</b></summary>

#### Antes de jugar

- **No hace falta volver a compilar shaders: esta actualización conserva tu caché tal cual. Abre el launcher y juega como siempre.**
- Tu partida, tus copias y tus ajustes pasan solos a tu primer perfil, sin perder nada. Al cerrar estas notas podrás ponerle tu nombre y una foto.

#### Gestión de versiones

- **Nueva sección Ajustes > Versiones de larp: busca e instala versiones nuevas de larp sin esperar a una actualización del launcher, cambia entre ellas o vuelve a una anterior cuando quieras.**
- Cada descarga se comprueba con su huella SHA-256 antes de instalarse: si el archivo no coincide, no se instala nada.
- Paquete para tu gráfica: automático (detecta NVIDIA o AMD) o elegido a mano.
- Versiones personalizadas: añade un larp que ya tengas (de prueba o modificado). Elige la carpeta que sale al descomprimir su .zip, o directamente su larp.exe; el launcher la usa donde está, sin copiarla ni cambiarla.
- Actualizaciones automáticas de larp: al abrir el launcher te avisa de la versión estable recomendada y te pregunta antes de instalarla. Nunca instala versiones de prueba por su cuenta.
- Las opciones de Ajustes > Juego se adaptan a la versión de larp en uso: las que no admite salen en gris y las nuevas aparecen solas.
- Tus partidas, ajustes y caché de shaders no se tocan al instalar, cambiar o eliminar versiones; todas comparten la misma caché sin conflictos.
- En Carpetas y ayuda puedes ver todas las versiones que tienes en el PC y cuál está en uso.

#### Perfiles

- **Hasta 5 perfiles en el mismo PC, cada uno con su nombre y su foto (8 para elegir).**
- Cada perfil tiene sus propias partidas, copias de seguridad, tiempo jugado y mod menus: ideal si varias personas juegan en el mismo PC, o para tener uno de historia normal y otro con mods.
- Cambia de perfil desde tu nombre, arriba a la derecha («¿Quién juega?»), o en Ajustes > Perfiles.
- Al eliminar un perfil, el launcher te ofrece guardar antes sus partidas en un .zip; borrarlas también hay que confirmarlo expresamente, y todo va a la Papelera.
- Con el juego abierto no se puede cambiar, crear ni eliminar perfiles, para que nada se mezcle.

#### Mod menus

- **Nueva pestaña Ajustes > Mod menu, con una tarjeta para cada menú.**
- Kerosene 0.10.1, la versión oficial de su autor: el launcher la actualiza directamente desde la página oficial de Kerosene en cuanto sale una nueva, comprueba el archivo y que sea compatible, y le pone las teclas para que no choquen con las de larp.
- Si una versión nueva de Kerosene no carga o el juego se cierra al empezar, el launcher vuelve solo a la anterior y te avisa. También puedes volver a la anterior tú mismo.
- ViceX, opcional: un segundo mod menu que se instala y se actualiza desde su página oficial.
- Elige la tecla de cada menú pulsándola. Las teclas de larp (F5–F10) están protegidas.
- Si activas los dos menús a la vez, el launcher te avisa. Cada perfil recuerda qué menús tiene activados.

#### Partidas

- **Exportar e importar partidas (Ajustes > Carpetas y ayuda): pasa tu partida a un amigo o a otro perfil.**
- Importar acepta el .zip exportado con el launcher o la carpeta de la partida tal cual: un solo botón, y el launcher detecta qué es.
- Restaurar copias: vuelve a cualquiera de las copias automáticas de tu partida.
- Antes de importar o restaurar, el launcher guarda tus partidas en una copia que no se borra sola: siempre puedes volver.
- Las copias se guardan de forma segura: nunca queda una copia a medias, y dos seguidas no se pisan.

#### Si el juego se cierra

- **Si el juego se cierra por el error de la gráfica NVIDIA «device removed» (0x887A0005), el aviso te explica por qué pasa y trae un botón Solucionar, que sube la memoria de shaders del driver de NVIDIA (Windows te pedirá permiso de administrador).**
- En el mismo aviso tienes el comando para hacerlo a mano, «Copiar comando» y «Copiar informe de error».
- Si sigue pasando, envíanos el informe en #bugs-report de nuestro Discord.

#### Otras novedades

- Tiempo jugado por perfil, y fecha de la última partida.
- Compartir ajustes: exporta tus ajustes del launcher a un archivo y pásaselos a un amigo.
- Empezar de nuevo: «Restablecer ajustes de larp» devuelve los ajustes del juego a los de larp; «Borrar datos del launcher» lo deja como recién instalado y te pregunta antes si quieres conservar tus partidas (todo va a la Papelera).
- Novedades de larp: puedes leer qué trae cada versión antes de instalarla.
- Nueva sección Acerca de, con enlaces para apoyarnos (estrella en GitHub) y a nuestro Discord.
- El aviso de nueva versión del launcher aparece arriba, junto a tu perfil.

#### Arreglos

- El tiempo jugado contaba más o menos la mitad del tiempo real.
- Al importar ajustes compartidos, el siguiente arranque volvía a poner algunos valores por defecto.
- Tras cerrar el juego, algunos botones de Ajustes podían seguir desactivados.
- Si se apaga el PC a mitad de un cambio de partidas, se recupera solo antes de jugar.
- La limpieza tras actualizar solo toca la carpeta del launcher.
- Muchos textos más claros, en español e inglés.

#### Apóyanos

- Si encuentras errores, repórtalos en el canal #bugs-report de nuestro Discord. Una estrella en GitHub nos ayuda muchísimo. ¡Gracias!

</details>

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
