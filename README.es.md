[English](README.md) | Español

<p align="center">
  <img src="assets/banner.jpg" alt="ItsNotPasttelito VI" width="100%">
</p>

<p align="center"><strong>Juega en tu PC con Windows a la versión de Xbox Series de Grand Theft Auto VI, con tus propios archivos del juego.</strong></p>

<p align="center">
  <a href="https://github.com/ItsNotPasttelito/ItsNotPasttelito-VI/blob/main/LICENSE"><img src="https://img.shields.io/github/license/ItsNotPasttelito/ItsNotPasttelito-VI" alt="Licencia: GPL-3.0"></a>
  <a href="https://github.com/ItsNotPasttelito/ItsNotPasttelito-VI/releases/latest"><img src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D6" alt="Windows 10 | 11"></a>
  <a href="https://github.com/ItsNotPasttelito/ItsNotPasttelito-VI/releases/latest"><img src="https://img.shields.io/github/v/release/ItsNotPasttelito/ItsNotPasttelito-VI" alt="Última release"></a>
  <a href="https://github.com/ItsNotPasttelito/ItsNotPasttelito-VI/stargazers"><img src="https://img.shields.io/github/stars/ItsNotPasttelito/ItsNotPasttelito-VI" alt="Estrellas en GitHub"></a>
  <a href="https://github.com/ItsNotPasttelito/ItsNotPasttelito-VI/releases"><img src="https://img.shields.io/github/downloads/ItsNotPasttelito/ItsNotPasttelito-VI/total" alt="Descargas"></a>
</p>

> ⭐ **Si esto te sirvió, dale una estrella al repo.** Es gratis y ayuda a que más gente lo encuentre.

## ⬇️ Descargar

<p align="center">
  <a href="https://github.com/ItsNotPasttelito/ItsNotPasttelito-VI/releases/latest"><strong>⬇️ Descargar ItsNotPasttelito VI — última release (.zip)</strong></a>
</p>

> [!NOTE]
> Windows SmartScreen puede avisarte al abrir el launcher por primera vez porque el ejecutable está sin firmar. Si sale la pantalla azul, pulsa «Más información» y después «Ejecutar de todos modos». Antes de abrirlo, puedes comparar el SHA-256 del ZIP con el de la release oficial, verificar la atestación de GitHub o [compilar el launcher](#compilarlo-tú-mismo).
>
> `gh attestation verify ItsNotPasttelito-VI-<versión>.zip --repo ItsNotPasttelito/ItsNotPasttelito-VI`

## ¿Qué es?

ItsNotPasttelito VI es un launcher portátil para Windows. Ejecuta tu copia de Grand Theft Auto VI de Xbox Series. El código del launcher está en `launcher-pasttelito/`. Ahora puedes descargar **larp** desde [larp-more-better](https://github.com/larp-more-better/larp-more-better). La versión estable **v0.6.3** usa el mismo ZIP para NVIDIA y AMD.

La **versión 1.0.17** viene sin motor del juego. Si actualizas, conservas el larp que ya tenías.

El [mod menu](#mods) es opcional y experimental. Viene desactivado.

## Primeros pasos

1. Descarga el ZIP del launcher desde el enlace de arriba y extráelo en una carpeta propia donde puedas escribir (por ejemplo Documentos, NO en `C:\Program Files`). Deja `ItsNotPasttelito VI.exe` y la carpeta `engine-files\` completa juntos.
2. Abre `ItsNotPasttelito VI.exe` y selecciona `game_scarlett_master.exe` de tu copia descomprimida de Xbox Series **v1.0.2.1**. Debe incluir sus archivos `.rpf` y `data\ttdb\graphics\ttdb_graphics.ttpf`.
3. En **Ajustes → Motor del juego**, elige larp, Vodka o tu propio repositorio de GitHub y descarga la versión que quieras. El launcher la descarga directamente de las publicaciones del motor en GitHub y comprueba su SHA-256. Si pulsas **JUGAR** sin un motor seleccionado, elige Vodka o larp en el aviso y pulsa **Descargar y usar**. **Otro motor o repositorio…** abre esos ajustes.
4. Pulsa **JUGAR**. En la pantalla de título, espera a que la preparación de shaders llegue al 100 % para usar el teclado, el ratón o el mando.

## Compatibilidad

Necesitas Windows 10 u 11 x64, 32 GB de RAM recomendados y un SSD. Hace falta una GPU dedicada con DirectX 12 Ultimate, trazado de rayos por hardware y Shader Model 6.6. Si usas larp en un PC con dos GPU, selecciona **Alto rendimiento** para el archivo `bin\larp.exe` de la versión de larp en uso en los ajustes de gráficos de Windows.

En **Ajustes → Motor del juego → Abrir carpeta** puedes abrir la carpeta de la versión de larp que usas. Con NVIDIA seleccionada, larp v0.6.3 se instala en `%LOCALAPPDATA%\ItsNotPasttelito\larp-versions\v0.6.3-nvidia\`. Si conservas el larp de una versión anterior, sigue en `larp\` junto al launcher.

> [!NOTE]
> Las pruebas del launcher se hicieron en una RTX 4060 de 8 GB.

| VRAM | Ajustes recomendados en el launcher |
|---|---|
| 6 GB | Series S, presupuesto de texturas de 1500 MB. La memoria va justa. |
| 8–10 GB | Series S, 2500 MB |
| 12 GB | Series S, o Series X con un presupuesto de 3000 MB |
| 16 GB o más | Series X, presupuesto predeterminado |

## Funciones del launcher

- **En los ajustes del launcher** eliges Series S/X, 30/40/60 FPS (con Vodka 0.8 o posterior, también su perfil PS5 Pro y 120 FPS), el presupuesto de texturas, si quieres ver la intro y la pantalla completa (activada por defecto; si la apagas, el juego se abre en ventana). La primera vez, el launcher elige el perfil de consola según tu GPU. También puedes cambiar el idioma del launcher, buscar actualizaciones, crear un acceso directo, abrir carpetas y copias de partidas, copiar un informe y activar o desactivar el mod menu.
- En **larp v0.6.3**, **F10** abre el panel rápido y **Mayús+F10** el menú clásico. **F9** cambia la vista de rendimiento y **Mayús+F9** muestra el contador detallado.
- Para cambiar **las teclas**, abre **Ajustes → Motor del juego → Abrir carpeta** y edita `bindings.ini` junto a `bin\`. larp lee el archivo al iniciar el juego.
- **Compilar shaders** es opcional: no hace falta para jugar, pero ayuda mucho al rendimiento. Se habilita después de jugar una vez, cuando larp ya ha registrado pipelines. Ejecuta la precarga de larp para esas sesiones anteriores, muestra cuántos pipelines quedan y termina al completarse. Puedes cancelarla. Lo que no esté listo se prepara mientras juegas (puede dar tirones). Los shaders viejos de VIctory no sirven para larp y se borran.
- **Ajustes de Vodka** (Ajustes → Ajustes de Vodka, con Vodka en uso) reúne todas las opciones de su launcher: gráficos, pantalla, controles, juego y avanzado, con perfiles de calidad y editor de teclas. Valen para todos los perfiles; lo que cambies dentro del juego con F10 se queda en el perfil en uso.
- **El buscador de Ajustes** (Ctrl+F) muestra los ajustes que coinciden, ordenados por sección, y se cambian ahí mismo.
- **Componentes** (Ajustes → Componentes, con Vodka en uso) descarga de sus páginas oficiales lo que Vodka usa de forma opcional: Streamline, MFG-Unlocker (generación de frames x3 y x4 en RTX 40, y x2 a x4 en RTX 20 y 30), Frame Warp, DLSS INT8, XeSS, SDL3 y DLSS 5. Si activas algo en F10 y falta, el launcher te ofrece descargarlo.
- **La carpeta de los shaders** se cambia en Ajustes → Carpetas y ayuda → **Cambiar**. El launcher los copia a la carpeta o disco que elijas, comprueba la copia y los usa desde allí. Hay una fila por motor y por cada carpeta tuya que agregues.
- **Las actualizaciones** se instalan desde el propio launcher (Ajustes → Actualizaciones) y conservan los ajustes y las partidas.

## Mods

> [!WARNING]
> Los mods son experimentales y opcionales. Vienen **apagados** por defecto.

Incluimos el **paquete oficial de [Kerosene](https://github.com/ACDevkit/Kerosene) 0.13.1, de ACDevkit**, con nuestra compilación de **[ViceHook](https://github.com/0x000NULL/vicehook), de 0x000NULL** (los dos MIT, con MinHook de TsudaKageyu). El launcher descarga [ViceX](https://git.gtahub.st/Draco/ViceX-Larp) (© Draco) y [Homestead](https://git.gtahub.st/seven/homestead) (© svnvs) de sus páginas oficiales. Ninguno de los dos viene incluido.

- Cada uno se activa en Ajustes → Mods. Al activar Kerosene sale un aviso de riesgos (trucos, posibles errores, puede afectar a las partidas si guardas con algo cambiado). Al pulsar JUGAR con el menú activado sale otro aviso con las opciones «Continuar» / «Desactivar y jugar» y una casilla «No volver a mostrar este aviso».
- **Más mods de la comunidad**, que se descargan de sus páginas oficiales al activarlos: [Vice Patch](https://github.com/HexAbyss/vice-patch) (arreglos con mando y menú de pausa); [Radio Wheel](https://github.com/qub3d2/gta6-radio-wheel) (rueda de radio en el coche); [Persistent Cars](https://github.com/affifuddin-hazam/persistent-cars) (guarda tus coches en casa); [Vehicle Care](https://github.com/StuartVoid/vehicle-care) (conserva daños y gasolina); [Hidden Map Blips](https://github.com/wuruoye/GTA6-Mods) (sitios secretos en el mapa); [Wheel Bridge](https://github.com/maruyamajin/wheel-bridge) (volante con fuerza); [Leonida Voices](https://github.com/ssyst3mfr/leonida-voices) (habla con los personajes con tu voz; necesita una clave gratuita de Gemini o Groq y les envía lo que dices).
- **Buscar actualizaciones** mira todos los mods activados y los actualiza conservando tus ajustes.
- **Agregar mod** instala un `.zip`, `.asi` o `.dll` que hayas descargado (también puedes arrastrarlo). Valen los mods para Vodka, larp y ViceHook, no los de VISE ni los que cambian archivos del juego. Los mods agregados valen para el motor en uso y cada perfil enciende los suyos.
- Con todos apagados no se carga ninguno: el juego va igual que sin mods.
- **F4** abre Kerosene (en el mando: RB + cruceta izquierda) y **F11** activa el noclip.
- El menú está en inglés. Es solo para el modo historia.
- Opciones: armas, vehículos, personaje y ropa, NPCs, teletransporte (más de 1.400 lugares), noclip, cámara libre, clima y más.
- Si envías un informe con el mod menu activado, incluye también el final de su registro (`ViceHook.log`).

## Partidas y carpetas

Al actualizar desde la 1.0.5, el launcher copia las partidas solo y las comprueba byte a byte. Solo después borra las viejas. Además, guarda una copia de las partidas en cada inicio. Si no hay partidas, puede copiar las de VIctory-NVIDIA o las de otra instalación de larp, sin borrar ni cambiar esas carpetas. Para copiarlas a mano, con los juegos cerrados, copia `saves` y `storage` de `<origen>\data\7952987A` a `%LOCALAPPDATA%\ItsNotPasttelito\profiles\<n>\data\7952987A` (`<n>` es el número del perfil, del 1 al 5). **Ajustes → Carpetas y ayuda → Importar partida** lo hace por ti con `saves` (no con `storage`).

| Dentro de `%LOCALAPPDATA%\ItsNotPasttelito\` | Contenido |
|---|---|
| `profiles\<n>\data\7952987A\` | Partidas (`saves\` y `storage\`), `settings.ini` de los ajustes en el juego y `crashes.log` |
| `larp\cache-v06\` | Caché de shaders y pipelines de larp v0.6.3. El larp de larpcity usa `larp\cache\`. |
| `larp\logs\` | `play.log` y `play.log.err` de la última ejecución |
| `settings.ini` | Preferencias del launcher |
| `informe-para-compartir.txt` | El último informe |
| `launcher.log` | Lo que hizo el launcher (sus últimas líneas van en el informe) |
| `launcher-errores.txt` | Errores del launcher, si los hay |

## Si el juego se cierra / reportar un fallo

En algunos PCs el juego puede cerrarse solo (error de gráfica `0x887A0005`). Se está trabajando en ello.

Con larp en NVIDIA suele ser la memoria de shaders del driver (512 MB por defecto). Se arregla una vez desde un PowerShell de administrador abierto en la carpeta de la versión de larp en uso (**Ajustes → Motor del juego → Abrir carpeta**), un nivel por encima de `bin\`.

```powershell
.\bin\larp.exe nv-profile --mb 2048
```

Usa `--mb 1024` en gráficas de 8–10 GB.

Para reportar: en el launcher, Ajustes → Copiar informe, y pégalo en #bugs-report del [Discord](https://discord.gg/CtDcumvRTD) o en un [issue de GitHub](https://github.com/ItsNotPasttelito/ItsNotPasttelito-VI/issues/new/choose). Si hace falta, adjunta `play.log`, `play.log.err`, `crashes.log`, `launcher.log` y `launcher-errores.txt` (rutas en la tabla de arriba). Indica la gráfica, la VRAM, el driver, la versión de Windows, la versión del launcher, la consola (S/X) y si el mod menu estaba activado.

## Compilarlo tú mismo

Descarga [`larp-more-better-v0.6.3-universal.zip`](https://github.com/larp-more-better/larp-more-better/releases/download/v0.6.3/larp-more-better-v0.6.3-universal.zip) y extráelo en una carpeta vacía. Desde la raíz del repositorio en Windows, pasa a `-Larp` la carpeta interior `larp-more-better-v0.6.3-universal\`, que contiene `bin\` y `bindings.ini`. El script usa el compilador de C# de .NET Framework incluido en Windows.

Mod menu (opcional; necesita Visual Studio 2022 o Build Tools con C++):

```powershell
powershell -ExecutionPolicy Bypass -File launcher-pasttelito\build-modmenu.ps1
```

Lo deja en `target\modmenu`.

Launcher y zip:

```powershell
powershell -ExecutionPolicy Bypass -File launcher-pasttelito\build-pasttelito.ps1 -Larp "C:\Downloads\larp-more-better-v0.6.3-universal" -ModMenu target\modmenu -Version 1.0.17 -Repo ItsNotPasttelito/ItsNotPasttelito-VI -Package
```

El archivo resultante `target\pasttelito-release\ItsNotPasttelito-VI-1.0.17.zip` contiene el launcher y `engine-files\`. Dentro de `bin\` están `dlss\`, `fsr\`, `D3D12\` y las DLL de Visual C++. Estos archivos de NVIDIA, AMD y Microsoft vienen sin cambios del paquete oficial de larp v0.6.3. Vodka los necesita pero no los trae. El ZIP no incluye `larp.exe`, shaders ni otros archivos propios de larp. En `engine-files\menu\` están ViceHook y Kerosene, ambos apagados por defecto.

Sin `-ModMenu` se compila sin el mod menu. El workflow de publicación compila el launcher y ViceHook desde su código, toma el paquete oficial de Kerosene (comprobado por SHA-256) y comprueba el SHA-256 fijado del ZIP universal de larp antes de copiar los archivos de apoyo. El SHA-256 publicado corresponde al ZIP final del launcher, y todo va firmado con una atestación de GitHub.

## Créditos y licencia

- **ItsNotPasttelito** desarrolla el launcher. Se agradecen las contribuciones, traducciones y pruebas en distintos equipos. [Cómo contribuir](CONTRIBUTING.md)
- El proyecto original **larpcity/larp**, de **gamingwithhomie y colaboradores**, se basó en **VIctory de Marvisak** e incorporó aportaciones de **Darner**. [VIctory](https://github.com/Marvisak/VIctory)
- Las versiones anteriores del launcher usaban **VIctory-NVIDIA de trustno1-coder**, basado en **foxhound de readmet3xt-lab**. [VIctory-NVIDIA](https://github.com/trustno1-coder/VIctory-NVIDIA) · [foxhound](https://github.com/readmet3xt-lab/foxhound)
- Incluimos el **paquete oficial de [Kerosene](https://github.com/ACDevkit/Kerosene) 0.13.1, de ACDevkit**, con nuestra compilación de **[ViceHook](https://github.com/0x000NULL/vicehook), de 0x000NULL** (los dos MIT, con MinHook de TsudaKageyu). El launcher descarga [ViceX](https://git.gtahub.st/Draco/ViceX-Larp) (© Draco) y [Homestead](https://git.gtahub.st/seven/homestead) (© svnvs) de sus páginas oficiales. Ninguno de los dos viene incluido.
- Este proyecto y larp usan **GPL-3.0-or-later**. Los componentes de NVIDIA, AMD y Microsoft del paquete oficial de larp conservan sus propias licencias. El ZIP incluye `LICENSE` y `THIRD-PARTY.txt`. [Licencia](LICENSE)
- VIctory-NVIDIA también reconoce a [fxceless](https://github.com/fxceless/victory-fork), [avatarmanz](https://github.com/avatarmanz/VIctory-7900XTX), [Belobug](https://github.com/Belobug/VIctory-Belobug-AMD), [DexNom](https://github.com/DexNom/VIctory) y [CGBJ (cool_fox)](https://github.com/codec-d/cool_fox).

## Aviso legal

> [!IMPORTANT]
> - Este repositorio **no contiene archivos, código ni arte del juego**. Necesitas tu propia copia obtenida legalmente.
> - **No está afiliado ni respaldado por** Rockstar Games, Take-Two Interactive, Microsoft, NVIDIA ni AMD. Todas las marcas pertenecen a sus dueños.
> - No uses en el repo logos, carátulas ni capturas del juego. En las capturas del launcher, el fondo con el arte del juego tiene que salir difuminado o con el fondo desactivado. El icono del proyecto (la magdalena de `assets/`) es propio y sí se puede usar.
> - **No se da soporte a la piratería.** Las issues que la pidan se cierran.

## Comunidad

💬 [Discord oficial](https://discord.gg/CtDcumvRTD)
