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
> Windows SmartScreen puede avisarte al abrir el launcher por primera vez porque el ejecutable está sin firmar. Antes de abrirlo, puedes comparar el SHA-256 del ZIP con el de la release oficial o [compilar el launcher](#compilarlo-tú-mismo).

## ¿Qué es?

ItsNotPasttelito VI es un launcher portátil para Windows. Desde la **1.0.7**, ejecuta tu copia de Grand Theft Auto VI de Xbox Series con **larp v1.1.6** (commit `c048b3a`), el fork comunitario de VIctory de Marvisak que mantienen gamingwithhomie y sus colaboradores. El código del launcher está en `launcher-pasttelito\`. [Código de larp de esta versión](https://github.com/gamingwithhomie/larp/tree/v1.1.6)

## Primeros pasos

1. Descarga el ZIP del launcher desde el enlace de arriba y extráelo en una carpeta donde puedas escribir. Deja `ItsNotPasttelito VI.exe` y la carpeta `larp\` completa juntos.
2. Abre `ItsNotPasttelito VI.exe` y selecciona `game_scarlett_master.exe` de tu copia descomprimida de Xbox Series **v1.0.2.1**. Debe incluir sus archivos `.rpf` y `data\ttdb\graphics\ttdb_graphics.ttpf`.
3. Elige el perfil de consola y pulsa **JUGAR**. En la pantalla de título, espera a que la preparación de shaders llegue al 100 % para usar el teclado, el ratón o el mando.

## Compatibilidad

Esta versión experimental incluye el paquete **Windows NVIDIA** de larp. Necesitas Windows 10 u 11 x64 y una GPU dedicada con DirectX 12 Ultimate, trazado de rayos por hardware y Shader Model 6.6. Si el PC tiene dos GPU, selecciona **Alto rendimiento** para `larp\bin\larp.exe` en los ajustes de gráficos de Windows.

| VRAM | Ajustes recomendados en el launcher |
|---|---|
| 6 GB | Series S, presupuesto de texturas de 1500 MB. La memoria va justa. |
| 8–10 GB | Series S, 2500 MB |
| 12 GB | Series S, o Series X con un presupuesto de 3000 MB |
| 16 GB o más | Series X, presupuesto predeterminado |

Para NVIDIA, larp recomienda configurar una vez la memoria reservada para shaders. Abre PowerShell como administrador en la carpeta del launcher y ejecuta `.\larp\bin\larp.exe nv-profile --mb 1024` para 8–10 GB de VRAM o usa `--mb 2048` para 12 GB o más. [Guía de configuración de larp](https://github.com/gamingwithhomie/larp/blob/v1.1.6/docs/setup-and-quickstart.md)

## Ajustes y shaders

- **En los ajustes del launcher** eliges Series S/X, 30/40/60 FPS, el presupuesto de texturas y si quieres ver la intro. La primera vez, el launcher elige el perfil de consola según tu GPU. También puedes cambiar el idioma del launcher, buscar actualizaciones y crear un acceso directo.
- **En el juego**, pulsa **F10** para ajustar la resolución, DLSS/FSR, la generación de fotogramas y el idioma del juego. **F9** abre el panel de rendimiento y **F7** alterna la primera persona.
- **Las asignaciones de teclas** van en `larp\controls.ini`, junto a `larp\controls.example.ini` en la carpeta del launcher. Copia el ejemplo como `controls.ini` y edita la copia.
- **Compilar shaders** se habilita después de jugar una vez, cuando larp ya ha registrado pipelines. Ejecuta la precarga de larp para esas sesiones anteriores, muestra cuántos pipelines quedan y termina al completarse. Puedes cancelarla.

## Partidas y carpetas

Al abrir la 1.0.7 por primera vez, si el destino está vacío de partidas, el launcher migra automáticamente tus partidas de la 1.0.5. Si sigue sin haber partidas, puedes copiar las de VIctory-NVIDIA o de otra instalación de larp, en ese momento o más tarde desde Ajustes. La instalación externa conserva los originales.

| Dentro de `%LOCALAPPDATA%\ItsNotPasttelito\` | Contenido |
|---|---|
| `larp\data\7952987A\` | Partidas (`saves\` y `storage\`) y `settings.ini` de los ajustes en el juego |
| `larp\cache\` | Caché de shaders y pipelines |
| `larp\logs\` | `play.log` y `play.log.err` de la última ejecución |
| `settings.ini` | Preferencias del launcher |

## Reportar un fallo

Usa **Ver registro** después del fallo. Antes de volver a iniciar el juego, adjunta al informe `play.log` y `play.log.err` de `%LOCALAPPDATA%\ItsNotPasttelito\larp\logs\`. Si el juego se cerró, incluye `larp\data\7952987A\crashes.log` si existe. Si falló el launcher, incluye `launcher-errores.txt` de la carpeta ItsNotPasttelito si existe. Indica la versión del launcher, GPU/VRAM, controlador, versión de Windows y perfil de consola. [Reportar un fallo](https://github.com/ItsNotPasttelito/ItsNotPasttelito-VI/issues/new/choose) · [Solución de problemas de larp](https://github.com/gamingwithhomie/larp/blob/v1.1.6/docs/troubleshooting-and-crashes.md)

## Compilarlo tú mismo

Descarga `larp-v1.1.6-windows-nvidia-FULL.zip` y extráelo. Desde la raíz de este repositorio en Windows, pasa al script del launcher la carpeta `Larp` extraída que contiene `bin\larp.exe`. El script usa el compilador de C# incluido con .NET Framework en Windows. [Versión oficial de larp v1.1.6](https://github.com/gamingwithhomie/larp/releases/tag/v1.1.6)

```powershell
powershell -ExecutionPolicy Bypass -File launcher-pasttelito\build-pasttelito.ps1 -Larp "C:\Downloads\Larp" -Version 1.0.7 -Repo ItsNotPasttelito/ItsNotPasttelito-VI -Package
```

El archivo resultante `target\pasttelito-release\ItsNotPasttelito-VI-1.0.7.zip` contiene el launcher y `larp\bin\larp.exe` junto a `D3D12\`, `dlss\`, `fsr\` y `shader-replace\` en `larp\bin\`. El workflow de publicación compila el launcher y comprueba el SHA-256 fijado del ZIP FULL oficial de larp antes de empaquetarlo. El SHA-256 publicado corresponde al ZIP final del launcher.

## Créditos y licencia

- **ItsNotPasttelito** desarrolla el launcher. Se agradecen las contribuciones, traducciones y pruebas en distintos equipos. [Cómo contribuir](CONTRIBUTING.md)
- **gamingwithhomie y sus colaboradores** mantienen larp, basado en **VIctory de Marvisak** y con aportaciones de **Darner**. [Créditos y código de larp](https://github.com/gamingwithhomie/larp/tree/v1.1.6) · [VIctory](https://github.com/Marvisak/VIctory)
- Las versiones anteriores del launcher usaban **VIctory-NVIDIA de trustno1-coder**, basado en **foxhound de readmet3xt-lab**. [VIctory-NVIDIA](https://github.com/trustno1-coder/VIctory-NVIDIA) · [foxhound](https://github.com/readmet3xt-lab/foxhound)
- El mod menu opcional es **Kerosene de ACDevkit** sobre **ViceHook de 0x000NULL** (con **MinHook de TsudaKageyu**), todo MIT, compilado desde su código. [Kerosene](https://github.com/ACDevkit/Kerosene) · [ViceHook](https://github.com/0x000NULL/vicehook)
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
