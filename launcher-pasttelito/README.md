# ItsNotPasttelito VI

Launcher para [VIctory-NVIDIA](https://github.com/trustno1-coder/VIctory-NVIDIA) (basado en foxhound/VIctory). Es una app de Windows: se abre con doble clic. *(English below.)*

## Qué hace

- **Agregar juego:** eliges `game_scarlett_master.exe` de tu copia. El launcher solo lee esa carpeta: no copia ni cambia nada.
- **JUGAR:** abre el juego a pantalla completa con `victory play` y tus ajustes.
- **Calidad:** 540p, 720p, 1080p (Series S con DLSS Rendimiento, Calidad o DLAA) y 1440p (Series X).
- **Ajustes:**
  - Series S o X, y la resolución de Series X.
  - Modo de DLSS, frame gen 2x/3x/4x (DLSS de NVIDIA o FSR 3 de AMD) y límite de FPS.
  - Pantalla completa, FPS arriba, ahorro de memoria de vídeo, luz del agua y ray tracing.
  - Consola, prioridad, idioma y carpetas.
- **Ajustes por gráfica:** la primera vez elige ajustes según la gráfica que detecta.
  - RTX con 12 GB o más: Series X 1440p y DLSS Calidad.
  - RTX 40 con 8 GB: Series S, DLSS Rendimiento y frame gen 2x.
  - Todo se puede cambiar.
- **Compilar shaders:** el botón aparece cuando hace falta:
  - la primera vez;
  - si cambian el juego, `victory.exe` o el driver;
  - cuando el juego guardó gráficos nuevos de zonas que exploraste.

  Muestra una barra de progreso. Lo hecho se guarda aunque canceles.
- **Menú F1:** lo que cambias con F1 dentro del juego aparece en el launcher al cerrarlo. Comparten el archivo `%LOCALAPPDATA%\victory\victory-settings.txt`.
- **DLSS de NVIDIA y FSR 3 de AMD:** no vienen incluidos. Si los quieres, el launcher los descarga de los GitHub oficiales de NVIDIA y AMD con `victory get-dlss` y `victory get-fsr`.

## Compilar

```powershell
powershell -ExecutionPolicy Bypass -File launcher-pasttelito\build-pasttelito.ps1 -Victory target\release\victory.exe
```

- Usa el compilador de C# de .NET Framework 4 que trae Windows 10/11. No hace falta SDK ni descargas.
- Sale en `target\pasttelito\ItsNotPasttelito VI.exe`, con `victory.exe` al lado.
- Para revisar el aspecto sin abrir la ventana: `"ItsNotPasttelito VI.exe" --snapshot captura.png [main|settings|compile|setup|dialog|shaders]`.

## Archivos del launcher

- Ajustes: `%LOCALAPPDATA%\ItsNotPasttelito\settings.ini`.
- Por defecto, también ahí: la caché de shaders, las partidas (`data`) y los registros.

## Licencia

GPL-3.0, como VIctory. No incluye el juego ni nada suyo. DLSS es de NVIDIA y FSR de AMD, cada uno con su licencia.

---

## English

A double-click Windows app for VIctory-NVIDIA:

- add your game;
- PLAY in fullscreen;
- quality presets and settings, with defaults picked for your graphics card;
- a "make shaders" button that shows up whenever it is needed, with a progress bar;
- F1 menu changes synced back.

Build it with `build-pasttelito.ps1`. It needs only Windows' own .NET Framework compiler.
