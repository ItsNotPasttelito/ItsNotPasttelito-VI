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
> **Es posible que Windows SmartScreen muestre una pantalla azul de advertencia la primera vez que ejecutes el .exe.** El exe no está firmado y este aviso es lo esperado en software sin firmar: no significa que el archivo sea dañino. La release se publica aquí, en este repositorio oficial de GitHub, y su SHA-256 se publica con la release, así que puedes verificar la descarga antes de ejecutarla. También puedes compilarlo tú mismo desde el código de este repo (ver [Compilarlo tú mismo](#compilarlo-tú-mismo)).

## Índice

- [¿Qué es esto?](#qué-es-esto)
- [Descargar](#descargar)
- [Lo que hace el launcher](#lo-que-hace-el-launcher)
- [Inicio rápido](#inicio-rápido)
- [Compatibilidad](#compatibilidad)
- [Componentes](#componentes)
- [Problemas conocidos](#problemas-conocidos)
- [Reportar un fallo](#reportar-un-fallo)
- [Compilarlo tú mismo](#compilarlo-tú-mismo)
- [Para mantenedores: publicar una release](#para-mantenedores-publicar-una-release)
- [Preguntas frecuentes](#preguntas-frecuentes)
- [Créditos](#créditos)
- [Licencia](#licencia)
- [Aviso legal](#aviso-legal)
- [Comunidad](#comunidad)

## ¿Qué es esto?

**ItsNotPasttelito VI** es un launcher para Windows (doble clic, sin instalar) que trabaja junto con `victory.exe`, una capa de compatibilidad. Juntos, permiten jugar en PC a la **versión de Xbox Series de Grand Theft Auto VI (build v1.0.2.1)**, usando **tus propios archivos del juego**.

Está pensado para tarjetas **NVIDIA GeForce RTX**.

> [!IMPORTANT]
> Es un **proyecto experimental**. El rendimiento varía mucho de un PC a otro — ver [Compatibilidad](#compatibilidad) y [Problemas conocidos](#problemas-conocidos).

### Formas de conseguirlo

| Forma | Cómo |
|---|---|
| **Recomendado: descargar el launcher** | Baja el `.zip` de la [última release](https://github.com/ItsNotPasttelito/ItsNotPasttelito-VI/releases/latest), descomprímelo y abre `ItsNotPasttelito VI.exe`. |
| **Solo el emulador, sin launcher** | Descarga o clona este repo y compila `victory.exe` — ver [Compilarlo tú mismo](#compilarlo-tú-mismo). El launcher es opcional: `victory.exe` es lo que corre el juego. El launcher solo es una forma cómoda de ajustar, compilar los shaders, guardar copias de las partidas y actualizar. |
| **Compilarlo todo tú mismo** | Compila el launcher y `victory.exe` desde el código de este repo — ver [Compilarlo tú mismo](#compilarlo-tú-mismo). |

## Lo que hace el launcher

- ▶️ **Botón JUGAR.** Detecta tu gráfica, tu VRAM y tu RAM y pone solos los ajustes recomendados.
- 🎚️ **Calidad en un clic:** 540p (la más rápida), 720p (equilibrada) y 1440p (Series X).
- 🧩 **Compila los shaders con una barra de progreso y un tiempo estimado.** El botón aparece solo cuando hace falta: la primera vez, cuando hay un driver o una versión nueva, o cuando hay gráficos nuevos de zonas que exploraste.
- ⚙️ **Todos los ajustes del juego están en el launcher:** consola (Series S/X), DLSS, frame generation, tipo de frame gen, límite de FPS, pantalla completa y todo lo del menú F1. Lo que cambies en F1 dentro del juego aparece en el launcher al cerrarlo.
- ⌨️ **En el juego, F1 abre el menú de ajustes y F3 las estadísticas.**
- 💾 **Copia de seguridad automática de tus partidas antes de cada inicio** (guarda las 10 últimas). Actualizar nunca toca tus partidas, tus ajustes ni tus shaders, porque viven fuera de la carpeta del programa.
- 🔄 **Actualizaciones dentro de la app:** Ajustes → Buscar actualizaciones. Descarga la nueva release de este repo con una barra de progreso, comprueba el SHA-256 que publica GitHub y se reinicia ya actualizado.
- 🖥️ **Acceso directo en el escritorio:** al abrirlo por primera vez ofrece crear uno (también desde Ajustes → Launcher).
- 🌐 **Idioma:** inglés por defecto, y español en Ajustes.
- 🎨 **Fondo animado con el arte del juego**, que se mueve despacio como en una consola. Ese arte se lee en tu PC de tus propios archivos del juego: el repo no lo incluye.
- 📦 **Es portable:** no se instala. Se descomprime en una carpeta y se abre. Recomendación: no ponerlo en `C:\Program Files`, porque ahí no podría actualizarse solo.
- ⬇️ **Puede descargar los archivos DLSS de NVIDIA** (y FSR 3 de AMD si hace falta) desde los GitHub oficiales de NVIDIA/AMD, solo si el usuario acepta.

## Inicio rápido

1. Descarga el `.zip` de la [última release](https://github.com/ItsNotPasttelito/ItsNotPasttelito-VI/releases/latest) y descomprímelo en una carpeta (por ejemplo, Documentos).
2. Abre `ItsNotPasttelito VI.exe`.
3. Elige la carpeta de tu juego (la que tiene `game_scarlett_master.exe`).
4. La primera vez compila los shaders (tarda; luego no hace falta).
5. Pulsa **JUGAR**.

## Compatibilidad

| Requisito | |
|---|---|
| Windows | Windows 10 u 11, de 64 bits |
| CPU | Con AVX2 |
| RAM | 32 GB recomendados (16 GB sin probar) |
| Almacenamiento | SSD |
| Gráfica | NVIDIA GeForce RTX con driver reciente — es para lo que está hecho y donde se probó |

> [!WARNING]
> Necesitas **tu propia copia legal del juego**: la versión de Xbox Series **v1.0.2.1** (`game_scarlett_master.exe`).

### Frame generation según la gráfica

| Gráfica | Frame generation |
|---|---|
| RTX 50 | DLSS Frame Generation, de 2x a 6x |
| RTX 40 | DLSS Frame Generation, 2x (más de 2x necesita una RTX 50). Necesita la «programación de GPU acelerada por hardware» activada en Windows. |
| RTX 20 / RTX 30 | DLSS para escalar sí; frame gen con FSR 3 de AMD, 2x como máximo |
| Otras gráficas (sin DLSS) | FSR 3, 2x como máximo, solo con el perfil Series S. Sin probar. |

> [!TIP]
> En gráficas de menos de 12 GB de VRAM se recomienda Series S. El launcher lo elige solo.

### Probado en

- **RTX 4060 8 GB + i7-14700F + 32 GB RAM, Windows 11**, Series S + DLSS Rendimiento + frame gen 2x: unos **21 fps renderizados** (con frame gen 2x se muestran fotogramas extra encima).

Es un proyecto experimental y el rendimiento varía según el PC.

## Componentes

| Componente | Qué es | Licencia / origen |
|---|---|---|
| `ItsNotPasttelito VI.exe` | El launcher. C# / WPF sobre .NET Framework 4, que ya viene con Windows 10/11. Portable, sin instalador. | GPL-3.0, este repo |
| `victory.exe` | La capa de compatibilidad (Rust) que traduce el juego a Direct3D 12 en PC. Es un fork de VIctory-NVIDIA con arreglos nuestros encima. | GPL-3.0-or-later, este repo |
| NVIDIA Streamline / DLSS / DLSS Frame Generation | Escalado y frame gen de NVIDIA | De NVIDIA, bajo su licencia. No se incluye: se descarga del GitHub oficial de NVIDIA ([NVIDIA-RTX/Streamline](https://github.com/NVIDIA-RTX/Streamline)) si el usuario acepta. |
| AMD FidelityFX FSR 3 | Frame gen en tarjetas sin DLSS FG | De AMD, bajo su licencia. No se incluye: se descarga del GitHub oficial de AMD solo si hace falta y el usuario acepta. |
| Microsoft Direct3D 12 Agility SDK | Solo en Windows 10, que se queda en shader model 6.5 cuando el juego necesita 6.6 | De Microsoft. Se descarga solo en Windows 10. |
| `bcpack-tables.bin` | Tablas del formato BCPack, necesarias para descomprimir texturas | Única excepción: no las cubre la licencia del repo (ver [docs/asset-policy.md](docs/asset-policy.md)). |

## Problemas conocidos

- **Ray tracing:** experimental, muy lento y con fallos por ahora.
- **Luz del agua:** experimental; puede verse verde y con bloques oscuros.
- **La primera compilación de shaders** tarda bastante.
- **Si el juego se cierra en gráficas de 8 GB:** activar «Texturas bajo demanda» en Ajustes.

## Reportar un fallo

¿Encontraste un problema? Abre un [issue](https://github.com/ItsNotPasttelito/ItsNotPasttelito-VI/issues/new/choose) y adjunta:

<details>
<summary>Qué adjuntar</summary>

- **El log de la partida:** `%LOCALAPPDATA%\ItsNotPasttelito\victory\logs\` (el más nuevo). El launcher tiene el enlace «Ver registro».
- **El log de cierres:** `%LOCALAPPDATA%\ItsNotPasttelito\victory\data\7952987A\crashes.log` y, si lo hay, el `.crash.log` más nuevo de `%LOCALAPPDATA%\ItsNotPasttelito\victory\data\7952987A\temp\`.
- **Los errores del launcher:** `%LOCALAPPDATA%\ItsNotPasttelito\launcher-errores.txt`.
- **Tu PC:** la gráfica, la versión de Windows (10 u 11) y la versión del launcher (Ajustes → Actualizaciones).

> [!TIP]
> Pega `%LOCALAPPDATA%` en la barra del Explorador de archivos para ir a esa carpeta.

</details>

> [!IMPORTANT]
> No se da soporte a la piratería. Las issues que la pidan se cierran.

## Compilarlo tú mismo

<details>
<summary><strong>victory.exe</strong> (Rust)</summary>

1. Instalar Rust (https://rustup.rs — la versión la fija `rust-toolchain.toml`) y Visual Studio Build Tools con «Desktop development with C++».
2. Ejecutar:

```powershell
cargo build --release --locked -p victory
```

El exe sale en `target\release\victory.exe`.

</details>

<details>
<summary><strong>Launcher</strong> (C# / WPF)</summary>

No necesita SDK. Usa el compilador de C# que trae Windows:

```powershell
powershell -ExecutionPolicy Bypass -File launcher-pasttelito\build-pasttelito.ps1 -Victory <ruta a victory.exe> -Version 1.0.1 -Repo ItsNotPasttelito/ItsNotPasttelito-VI -Package
```

Eso crea `target\pasttelito-release\ItsNotPasttelito-VI-<versión>.zip` y muestra su SHA-256.

</details>

## Para mantenedores: publicar una release

- El tag tiene que ser `v` + la misma versión que `-Version` (por ejemplo, `v1.0.1`).
- Hay que adjuntar ese `.zip` tal cual (su nombre tiene que contener «ItsNotPasttelito»).
- Los launchers ya instalados lo encuentran solos.

## Preguntas frecuentes

**¿Pierdo mis partidas al actualizar?**
No: viven fuera de la carpeta del programa y además se hace copia antes de cada inicio.

**¿Hay que instalarlo?**
No, es portable.

**¿Funciona en AMD/Intel?**
Puede, con FSR 3 y Series S, pero no está probado.

**¿Por qué tarda la primera vez?**
Compila los shaders una sola vez.

**¿Cómo cambio ajustes dentro del juego?**
Con F1. F3 muestra las estadísticas.

**¿Por qué Windows SmartScreen avisa?**
El exe no está firmado, y Windows muestra su pantalla azul de advertencia para el software sin firmar. Es lo esperado y no significa que el archivo sea dañino. No está firmado por Microsoft, pero cada release la compila GitHub Actions desde este repositorio y lleva una certificación de compilación de GitHub (prueba de dónde se hizo) y su SHA-256, para que puedas comprobarlo; o compílalo tú desde el código.

**¿Incluye el juego?**
No. Necesitas tu propia copia legal.

## Créditos

- **Marvisak** — [VIctory](https://github.com/Marvisak/VIctory), el proyecto original de la capa de compatibilidad.
- **trustno1-coder** — [VIctory-NVIDIA](https://github.com/trustno1-coder/VIctory-NVIDIA), la base de `victory.exe` (nuestros arreglos van encima).
- **readmet3xt-lab** — [foxhound](https://github.com/readmet3xt-lab/foxhound), la base de VIctory-NVIDIA (de ahí portamos también arreglos de texturas y de memoria).

Proyectos de la comunidad que VIctory-NVIDIA cita como parte del camino:

- **fxceless** — https://github.com/fxceless/victory-fork
- **avatarmanz (7900 XTX)** — https://github.com/avatarmanz/VIctory-7900XTX
- **Belobug** — https://github.com/Belobug/VIctory-Belobug-AMD
- **DexNom** — https://github.com/DexNom/VIctory
- **CGBJ (cool_fox)** — https://github.com/codec-d/cool_fox

- **NVIDIA** (Streamline/DLSS), **AMD** (FidelityFX FSR 3) y **Microsoft** (Agility SDK): sus componentes son suyos y están bajo sus licencias.
- **ItsNotPasttelito**: el launcher, los ajustes y las pruebas en PCs de 8 GB.

## Licencia

**GPL-3.0-or-later**, igual que VIctory, VIctory-NVIDIA y foxhound, de los que deriva; es obligatoria por eso.

En palabras sencillas: puedes usarlo, modificarlo y redistribuirlo, pero lo que redistribuyas tiene que seguir siendo GPL y con su código fuente. Única excepción: `bcpack-tables.bin` (ver [docs/asset-policy.md](docs/asset-policy.md)).

Texto completo: [LICENSE](LICENSE).

## Aviso legal

> [!IMPORTANT]
> - Este repositorio **no contiene archivos, código ni arte del juego**. Necesitas tu propia copia obtenida legalmente.
> - **No está afiliado ni respaldado por** Rockstar Games, Take-Two Interactive, Microsoft, NVIDIA ni AMD. Todas las marcas pertenecen a sus dueños.
> - No uses en el repo logos, carátulas ni capturas del juego. En las capturas del launcher, el fondo con el arte del juego tiene que salir difuminado o con el fondo desactivado. El icono del proyecto (la magdalena de `assets/`) es propio y sí se puede usar.
> - **No se da soporte a la piratería.** Las issues que la pidan se cierran.

## Comunidad

- 💬 **Discord oficial:** [https://discord.gg/JNZsKbdXVs](https://discord.gg/JNZsKbdXVs)
- 🛠️ **Si sabes de esto (Rust, C#, Direct3D 12, shaders), edita, arregla y mejora.** Los forks están bienvenidos y los pull requests serán revisados y aceptados si funcionan y están probados. Ver [CONTRIBUTING.md](CONTRIBUTING.md).
- Cada PR debe decir qué cambia, en qué PC se probó (gráfica, VRAM, Windows) y que no rompe las partidas guardadas ni los ajustes de los demás.

### ¿Cómo puedo ayudar?

- ⭐ Dar una estrella al repo.
- 🐛 Reportar fallos con logs.
- 🧪 Probar en otras gráficas (sobre todo RTX 20/30 y no-NVIDIA).
- 🌐 Traducir el launcher.
- 🔧 Mandar arreglos.

---

⭐ Si esto te sirvió, dale una estrella al repo: es gratis y ayuda a que más gente lo encuentre.
