# ItsNotPasttelito VI

Launcher para Windows. Se abre con doble clic y viene sin motor. Si actualizas, conservas el larp que ya tenías. *(English below.)*

## Qué hace

- **Agregar juego:** eliges `game_scarlett_master.exe` de tu copia. El launcher solo lee esa carpeta: no copia ni cambia nada.
- En **Ajustes → Motor del juego**, elige larp, Vodka o tu propio repositorio de GitHub y descarga la versión que quieras. El launcher la descarga directamente de las publicaciones del motor en GitHub y comprueba su SHA-256. Si pulsas **JUGAR** sin un motor seleccionado, elige Vodka o larp en el aviso y pulsa **Descargar y usar**. **Otro motor o repositorio…** abre esos ajustes.
- En **Ajustes → Motor del juego → Abrir carpeta** puedes abrir la carpeta de la versión de larp que usas. Con NVIDIA seleccionada, larp v0.6.3 se instala en `%LOCALAPPDATA%\ItsNotPasttelito\larp-versions\v0.6.3-nvidia\`. Si conservas el larp de una versión anterior, sigue en `larp\` junto al launcher.
- **JUGAR:** desde esa carpeta, larp abre el juego igual que su `series-s.cmd` / `series-x.cmd`: `.\bin\larp.exe run "<juego>\game_scarlett_master.exe" --execute [--console series-s] [--stream-budget N] -- [-skipToIIS]`.
- **Ajustes del launcher** (los de `options.ini` de larp): consola Series S o X (Series S recomendada para 6-12 GB de memoria de vídeo), FPS 30/40/60, presupuesto de texturas (`stream_budget`) e intro sí/no. La primera vez elige la consola según tu gráfica.
- En larp v0.6.3, **F10** abre el panel rápido y **Mayús+F10** el menú clásico. **F9** alterna las vistas de rendimiento y **Mayús+F9** muestra el contador detallado.
- Para cambiar las **teclas** de larp v0.6.3, edita `bindings.ini` en la raíz de la versión activa antes de iniciar el juego.
- **Compilar shaders:** el mismo arranque con `LARP_PRELOAD=1`: larp prepara los gráficos de partidas anteriores y se cierra solo. Se activa después de jugar una vez. Muestra cuántos quedan y se puede cancelar.
- **Partidas:** la primera vez de la 1.0.7 copia tus partidas de las versiones anteriores, y puede copiar las de VIctory-NVIDIA o de otro larp (solo copia; el origen no se toca).

## Carpetas

- Programa: `ItsNotPasttelito VI.exe` y `engine-files\`. En `bin\` están `dlss\`, `fsr\`, `D3D12\` y las DLL de Visual C++ que Vodka necesita y no trae. En `menu\` están ViceHook y Kerosene, apagados por defecto.
- larp v0.6.3 guarda su caché en `%LOCALAPPDATA%\ItsNotPasttelito\larp\cache-v06\` y los registros en `larp\logs\`. Las partidas están en `profiles\<n>\data\` y los ajustes del launcher en `settings.ini` bajo `%LOCALAPPDATA%\ItsNotPasttelito\`.
- Nunca escribe en `%LOCALAPPDATA%\victory` (VIctory-NVIDIA), en `%LOCALAPPDATA%\larp` ni en otra instalación de larp.

## Compilar

Descarga [`larp-more-better-v0.6.3-universal.zip`](https://github.com/larp-more-better/larp-more-better/releases/download/v0.6.3/larp-more-better-v0.6.3-universal.zip). Extrae el ZIP y pasa a `-Larp` la carpeta interior que contiene `bin\`.

```powershell
powershell -ExecutionPolicy Bypass -File launcher-pasttelito\build-pasttelito.ps1 -Larp "C:\Downloads\larp-more-better-v0.6.3-universal" -Version 1.0.16 -Repo ItsNotPasttelito/ItsNotPasttelito-VI -Package
```

- Usa el compilador de C# de .NET Framework 4 que trae Windows 10/11. No hace falta SDK.
- De la carpeta `-Larp` solo se copian los archivos de apoyo a `engine-files\bin\`. El ZIP no incluye `larp.exe`, shaders ni otros archivos propios de larp.
- Sale en `target\pasttelito\ItsNotPasttelito VI.exe`, con `engine-files\` al lado; `-Package` hace el zip con `README.md`, `LICENSE` y `THIRD-PARTY.txt`.
- Para revisar el aspecto sin abrir la ventana: `"ItsNotPasttelito VI.exe" --snapshot captura.png [main|settings|compile|setup|dialog|copy-saves]`. Para pruebas, `PASTTELITO_HOME` cambia la carpeta de datos.

## Licencia

GPL-3.0, como larp (GPL-3.0-or-later). No incluye el juego ni nada suyo. Las DLL de NVIDIA, AMD y Microsoft de `engine-files\bin` vienen tal cual del paquete oficial de larp v0.6.3, cada una con su licencia.

---

## English

A double-click Windows app. No engine is bundled. Upgrading keeps your existing larp installation.

- Add your game. In **Settings → Game engine**, choose larp, Vodka or your own GitHub repository and download the version you want. The launcher downloads it directly from the engine’s GitHub releases and checks its SHA-256. If you press **PLAY** without an engine selected, choose Vodka or larp on the card and click **Download and use**. **Another engine or repository…** opens those settings.
- Use **Settings → Game engine → Open folder** for the larp version you use. With NVIDIA selected, larp v0.6.3 installs in `%LOCALAPPDATA%\ItsNotPasttelito\larp-versions\v0.6.3-nvidia\`. If you kept larp from an earlier release, it stays in `larp\` beside the launcher. Edit `bindings.ini` in the active version’s root folder before starting the game.
- With larp, PLAY starts the game as larp’s own `series-s.cmd` / `series-x.cmd` do;
- the console, frame rate, stream budget and intro of larp's `options.ini`; everything else is larp's in-game menu (F10);
- a "make shaders" button (larp's `LARP_PRELOAD=1`) with its progress, once you have played;
- your saves copied over from earlier versions, VIctory-NVIDIA or another larp (only copied).

Extract [`larp-more-better-v0.6.3-universal.zip`](https://github.com/larp-more-better/larp-more-better/releases/download/v0.6.3/larp-more-better-v0.6.3-universal.zip). Run `build-pasttelito.ps1 -Larp "C:\Downloads\larp-more-better-v0.6.3-universal"` from the script directory. It needs only Windows' own .NET Framework compiler. The script copies only the unchanged NVIDIA, AMD and Microsoft support files from the official larp v0.6.3 package into `engine-files\bin\`. Vodka needs these files but doesn’t ship them. The release ZIP also includes ViceHook and Kerosene in `engine-files\menu\`, both off by default.
