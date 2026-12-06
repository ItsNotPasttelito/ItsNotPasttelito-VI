# ItsNotPasttelito VI

Launcher para [larp](https://github.com/gamingwithhomie/larp) (v1.1.12, incluido en la carpeta `larp`). Es una app de Windows: se abre con doble clic. *(English below.)*

## Qué hace

- **Agregar juego:** eliges `game_scarlett_master.exe` de tu copia. El launcher solo lee esa carpeta: no copia ni cambia nada.
- **JUGAR:** abre el juego con larp igual que su `series-s.cmd` / `series-x.cmd`: `larp\bin\larp.exe run "<juego>\game_scarlett_master.exe" --execute [--console series-s] [--stream-budget N] -- [-skipToIIS]`.
- **Ajustes del launcher** (los de `options.ini` de larp): consola Series S o X (Series S recomendada para 6-12 GB de memoria de vídeo), FPS 30/40/60, presupuesto de texturas (`stream_budget`) e intro sí/no. La primera vez elige la consola según tu gráfica.
- **En el juego:** F10 abre los ajustes de larp (resolución, DLSS o FSR, frame gen, idioma del juego…), F9 el panel de rendimiento y F7 la primera persona. larp los guarda en `data\7952987A\settings.ini`; el launcher no los toca.
- **Teclas:** copia `larp\controls.example.ini` como `larp\controls.ini` y edítalo.
- **Compilar shaders:** el mismo arranque con `LARP_PRELOAD=1`: larp prepara los gráficos de partidas anteriores y se cierra solo. Se activa después de jugar una vez. Muestra cuántos quedan y se puede cancelar.
- **Partidas:** la primera vez de la 1.0.7 copia tus partidas de las versiones anteriores, y puede copiar las de VIctory-NVIDIA o de otro larp (solo copia; el origen no se toca).

## Carpetas

- Programa: `ItsNotPasttelito VI.exe` y `larp\` (el paquete oficial de larp, sin `data`, `cache`, `logs`, `options.ini` ni los `.cmd`).
- Datos: `%LOCALAPPDATA%\ItsNotPasttelito\larp\data`, `\cache` y `\logs` (`play.log`, `play.log.err`). Los ajustes del launcher: `%LOCALAPPDATA%\ItsNotPasttelito\settings.ini`.
- Nunca escribe en `%LOCALAPPDATA%\victory` (VIctory-NVIDIA), en `%LOCALAPPDATA%\larp` ni en otra instalación de larp.

## Compilar

```powershell
powershell -ExecutionPolicy Bypass -File launcher-pasttelito\build-pasttelito.ps1 -Larp <carpeta Larp del paquete FULL> -Version 1.0.9 -Repo ItsNotPasttelito/ItsNotPasttelito-VI -Package
```

- Usa el compilador de C# de .NET Framework 4 que trae Windows 10/11. No hace falta SDK ni descargas.
- Sale en `target\pasttelito\ItsNotPasttelito VI.exe`, con `larp\` al lado; `-Package` hace el zip con `README.md`, `LICENSE` y `THIRD-PARTY.txt`.
- Para revisar el aspecto sin abrir la ventana: `"ItsNotPasttelito VI.exe" --snapshot captura.png [main|settings|compile|setup|dialog|copy-saves]`. Para pruebas, `PASTTELITO_HOME` cambia la carpeta de datos.

## Licencia

GPL-3.0, como larp (GPL-3.0-or-later). No incluye el juego ni nada suyo. Las DLL de NVIDIA, AMD y Microsoft de `larp\bin` vienen tal cual del paquete oficial de larp, cada una con su licencia.

---

## English

A double-click Windows app for larp (included in its `larp` folder):

- add your game;
- PLAY, started as larp's own `series-s.cmd` / `series-x.cmd` do;
- the console, frame rate, stream budget and intro of larp's `options.ini`; everything else is larp's in-game menu (F10);
- a "make shaders" button (larp's `LARP_PRELOAD=1`) with its progress, once you have played;
- your saves copied over from earlier versions, VIctory-NVIDIA or another larp (only copied).

Build it with `build-pasttelito.ps1 -Larp <Larp folder>`. It needs only Windows' own .NET Framework compiler.
