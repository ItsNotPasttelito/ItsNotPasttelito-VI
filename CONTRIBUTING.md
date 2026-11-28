# Contributing to ItsNotPasttelito VI

Thanks for helping! Forks are welcome, and pull requests will be reviewed and accepted if they work and are tested.

## How to contribute

1. **Fork** this repo and clone your fork.
2. Create a branch for your change.
3. Make your change. If you know Rust, C#, Direct3D 12 or shaders, this is where you shine — but docs, translations and tests help too.
4. Test it on your PC.
5. Open a **pull request** to this repo.

## Pull requests

Every PR should say:

- **What it changes.**
- **On which PC it was tested** (GPU, VRAM, Windows version).
- **That it doesn't break other people's saves or settings.**

Please also:

- Don't include game files, game art, logos or screenshots of the game.
- Don't break saved games or settings.
- Keep changes focused: one PR, one thing.

## Reporting bugs

Open an [issue](https://github.com/ItsNotPasttelito/ItsNotPasttelito-VI/issues/new/choose) and attach:

- The game log: `%LOCALAPPDATA%\victory\logs\` (the newest one). The launcher has a "View log" link.
- The crash log: `%LOCALAPPDATA%\VIctory\data\7952987A\crashes.log` and, if there is one, the newest `.crash.log` in `%LOCALAPPDATA%\VIctory\data\7952987A\temp\`.
- Launcher errors: `%LOCALAPPDATA%\ItsNotPasttelito\launcher-errores.txt`.
- Your GPU, Windows version (10 or 11) and launcher version (Settings → Updates).

Tip: paste `%LOCALAPPDATA%` in the File Explorer address bar to jump to that folder.

> [!IMPORTANT]
> No support for piracy. Issues asking for it will be closed.

## Building from source

See [README.md](README.md#build-it-yourself).

## How can I help?

- Give the repo a star.
- Report bugs with logs.
- Test on other GPUs (especially RTX 20/30 and non-NVIDIA).
- Translate the launcher.
- Send fixes.

---

## Resumen en español

¡Gracias por ayudar! Los forks son bienvenidos y los pull requests se revisan y se aceptan si funcionan y están probados. Cada PR debe decir qué cambia, en qué PC se probó (gráfica, VRAM, Windows) y que no rompe las partidas guardadas ni los ajustes de los demás. Para reportar fallos, abre un issue y adjunta los logs (ver arriba). No se da soporte a la piratería.
