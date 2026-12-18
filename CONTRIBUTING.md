# Contributing to ItsNotPasttelito VI

Thanks for helping! Forks are welcome, and pull requests will be reviewed and accepted if they work and are tested.

## How to contribute

1. **Fork** this repo and clone your fork.
2. Create a branch for your change.
3. Make your change in the C# / WPF launcher, documentation, translations or packaging. larp is maintained in the [larp repository](https://github.com/larp-more-better/larp-more-better).
4. Test it on your PC.
5. Open a **pull request** to this repo.

## Pull requests

Every PR should say:

- **What it changes.**
- **On which PC it was tested** (GPU, VRAM, Windows version).
- **That it doesn't break other people's saves or settings.**

Please also:

- Keep game material and third-party runtime binaries out of commits. [Asset policy](docs/asset-policy.md)
- Don't break saved games or settings.
- Keep changes focused: one PR, one thing.

## Reporting bugs

Open an [issue](https://github.com/ItsNotPasttelito/ItsNotPasttelito-VI/issues/new/choose) and attach:

- From the failed run, attach `%LOCALAPPDATA%\ItsNotPasttelito\larp\logs\play.log` and the adjacent `play.log.err` before starting again.
- For a game crash, include `%LOCALAPPDATA%\ItsNotPasttelito\profiles\<n>\data\7952987A\crashes.log` if present. Replace `<n>` with the active profile number.
- For a launcher error, include `%LOCALAPPDATA%\ItsNotPasttelito\launcher-errores.txt` if present.
- Include the GPU model, VRAM, driver, Windows and launcher versions, active engine and version (if any), and Series S/X profile.

Tip: paste `%LOCALAPPDATA%` in the File Explorer address bar to jump to that folder.

> [!IMPORTANT]
> No support for piracy. Issues asking for it will be closed.

## Building from source

On Windows, extract [`larp-more-better-v0.6.3-universal.zip`](https://github.com/larp-more-better/larp-more-better/releases/download/v0.6.3/larp-more-better-v0.6.3-universal.zip) and pass the inner `larp-more-better-v0.6.3-universal\` folder to `build-pasttelito.ps1 -Larp`. The script copies only the support DLLs from `bin\`. [Launcher build instructions](README.md#build-it-yourself)

## How can I help?

- Give the repo a star.
- Report bugs with logs.
- Test on other GPUs (especially RTX 20/30 and non-NVIDIA).
- Translate the launcher.
- Send fixes.

---

## Resumen en español

¡Gracias por ayudar! Los forks son bienvenidos y los pull requests se revisan y se aceptan si funcionan y están probados. Cada PR debe decir qué cambia, en qué PC se probó (gráfica, VRAM, Windows) y que no rompe las partidas guardadas ni los ajustes de los demás. Para reportar fallos, abre un issue y adjunta los logs (ver arriba). No se da soporte a la piratería.
