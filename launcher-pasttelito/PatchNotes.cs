// ItsNotPasttelito VI - what a version brings, shown once when it first opens (in the chosen language).
// Each section: a title, then its lines; a line is one point ("**" at its start: it stands out).
namespace Pasttelito
{
    public static class PatchNotes
    {
        public static readonly string[][] Es =
        {
            new[] { "Antes de jugar",
                "**Abre los Ajustes del launcher (el engranaje) antes de empezar: hay opciones que puedes configurar antes de abrir el juego (consola, FPS, pantalla completa, mod menu...).",
                "**La primera vez con esta versión se vuelven a compilar los shaders (unos 30 minutos): larp v1.1.7+ guarda la caché por gráfica y driver. Mejor pulsa Compilar shaders antes de jugar. Pasará de nuevo si actualizas el driver de la gráfica." },
            new[] { "Nuevo: larp v1.1.12",
                "**El motor pasa de larp v1.1.6 a v1.1.12 (paquete oficial de gamingwithhomie/larp, comprobado con su SHA-256): trae todo lo de v1.1.7 a v1.1.12.",
                "Arregla las sombras pixeladas y los personajes corruptos con los drivers NVIDIA 616 a 620 (RTX 20, 30, 40 y 50).",
                "Menos tirones: quita las esperas de unos 5 segundos y, desde la segunda partida, guarda en memoria los gráficos que ya se dibujaron (menos tirones al conducir).",
                "Más FPS y menos picos (larp midió un 12% más en una RTX 3070 Ti de 8 GB) y más protección de memoria en gráficas de 8-10 GB y PCs de 16-32 GB.",
                "Arregla la fuga de RAM, los cortes del audio, el cierre de las RTX 50 al entrar al mundo y que el driver NVIDIA 616-620 gastara decenas de GB de RAM al compilar.",
                "Series S: la imagen por defecto se limita a 1920x1080 (la interfaz ya no se ve mal escalada) y, con DLSS o FSR, se quita el TAA del juego (menos borroso).",
                "Cámara con ratón directa por defecto. En F10: perfiles de controles (claxon G, radio Q, luces H), modo teclado o mando, preset de rendimiento, generación de varios fotogramas (RTX 40/50) y salida 32:9." },
            new[] { "Launcher",
                "Si ya usas larp original (v1.1.7 o más nuevo) y compilaste shaders allí, el launcher lo detecta y te ofrece copiarlos (una sola vez, y solo si a ti te falta más de la mitad). Su carpeta solo se lee: cada larp sigue con lo suyo.",
                "Borra solo la carpeta vieja de la caché que larp ya no usa (libera unos GB). Una vez, sin tocar tus partidas.",
                "La ventana del juego se llama ItsNotPasttelito VI también al compilar shaders y si larp se reinicia solo, y lleva el logo del juego (sacado de tu propia copia) en la barra de tareas.",
                "El botón Compilar shaders muestra \"Compilados ✓\" cuando ya están listos. Vuelve a compilar después de jugar zonas nuevas o de actualizar el driver." },
            new[] { "Mod menu (experimental)",
                "Mod menu opcional (Kerosene, sobre ViceHook): viene apagado y se activa en Ajustes > Mod menu; apagado no se carga nada.",
                "En el juego se abre con F4 (en el mando: RB + cruceta izquierda); noclip con F11. El menú está en inglés.",
                "Es experimental: puede dar errores y afectar a tus partidas si guardas con algo cambiado. Spawnea las cosas de una en una." },
            new[] { "Tus partidas",
                "Todo va en %LOCALAPPDATA%\\ItsNotPasttelito\\larp y el launcher guarda una copia de tus partidas en cada inicio." },
            new[] { "Si el juego se cierra",
                "**En algunos PCs el juego puede cerrarse solo (error de la gráfica 0x887A0005). larp no promete arreglarlo todavía.",
                "En NVIDIA, una vez, en un PowerShell de administrador: \"<carpeta del launcher>\\larp\\bin\\larp.exe\" nv-profile --mb 2048 (--mb 1024 en gráficas de 8 GB). Para dejarlo como estaba: nv-profile --remove.",
                "Si sigue pasando, envíanos el informe (Ajustes > Copiar informe) en #bugs-report de nuestro Discord." },
            new[] { "Gráficas y sistemas",
                "Esta versión trae larp para NVIDIA en Windows; larp también tiene versiones para AMD y Linux (Proton), que aún no incluimos." },
            new[] { "Apóyanos",
                "Si encuentras errores, repórtalos en el canal #bugs-report de nuestro Discord. Una estrella en GitHub nos ayuda muchísimo. ¡Gracias!" },
        };

        public static readonly string[][] En =
        {
            new[] { "Before you play",
                "**Open the launcher's Settings (the gear) before you start: there are options you can set before opening the game (console, frame rate, full screen, mod menu...).",
                "**The first time with this version the shaders are made again (about 30 minutes): larp v1.1.7+ keeps its cache per card and driver. Better press Make shaders before you play. It happens again when you update the graphics driver." },
            new[] { "New: larp v1.1.12",
                "**The engine moves from larp v1.1.6 to v1.1.12 (gamingwithhomie/larp's official package, checked against its SHA-256): everything from v1.1.7 to v1.1.12.",
                "Fixes blocky shadows and corrupted characters on NVIDIA drivers 616 to 620 (RTX 20, 30, 40 and 50).",
                "Less stutter: the waits of about 5 seconds are gone and, from the second session on, what was already drawn stays in memory (less stutter while driving).",
                "More FPS and fewer spikes (larp measured 12% more on an 8 GB RTX 3070 Ti), and more memory protection on 8-10 GB cards and 16-32 GB PCs.",
                "Fixes the RAM leak, audio cuts, RTX 50 cards closing when entering the world, and NVIDIA drivers 616-620 using tens of GB of RAM to compile.",
                "Series S: the default picture is capped at 1920x1080 (the interface no longer looks badly scaled) and, with DLSS or FSR, the game's TAA is skipped (less blur).",
                "Direct mouse camera by default. In F10: control profiles (horn G, radio Q, lights H), keyboard or pad mode, a performance preset, multi-frame generation (RTX 40/50) and 32:9 output." },
            new[] { "Launcher",
                "If you already use original larp (v1.1.7 or newer) and made shaders there, the launcher finds them and offers to copy them (only once, and only if you lack more than half). Its folder is only read: each larp keeps its own.",
                "Deletes only the old cache folder larp no longer uses (frees a few GB). Once, without touching your saves.",
                "The game window is called ItsNotPasttelito VI also while making shaders and when larp restarts itself, and carries the game's logo (taken from your own copy) in the taskbar.",
                "The Make shaders button shows \"Made ✓\" when they are ready. Make them again after playing new areas or updating the driver." },
            new[] { "Mod menu (experimental)",
                "An optional mod menu (Kerosene, on ViceHook): it comes off and is turned on in Settings > Mod menu; off, nothing is loaded.",
                "In the game F4 opens it (on a pad: RB + d-pad left); noclip with F11. The menu is in English.",
                "It is experimental: it may cause errors and affect your saves if you save with something changed. Spawn things one at a time." },
            new[] { "Your saves",
                "Everything lives in %LOCALAPPDATA%\\ItsNotPasttelito\\larp and the launcher keeps a copy of your saves at every start." },
            new[] { "If the game closes",
                "**On some PCs the game may close by itself (a graphics card error, 0x887A0005). larp does not promise a fix yet.",
                "On NVIDIA, once, from an administrator PowerShell: \"<launcher folder>\\larp\\bin\\larp.exe\" nv-profile --mb 2048 (--mb 1024 on 8 GB cards). To put it back as it was: nv-profile --remove.",
                "If it keeps happening, send us the report (Settings > Copy report) in #bugs-report on our Discord." },
            new[] { "Cards and systems",
                "This version carries larp for NVIDIA on Windows; larp also has AMD and Linux (Proton) builds, which we do not include yet." },
            new[] { "Support us",
                "If you find bugs, report them in the #bugs-report channel of our Discord. A star on GitHub helps us a lot. Thank you!" },
        };
    }
}
