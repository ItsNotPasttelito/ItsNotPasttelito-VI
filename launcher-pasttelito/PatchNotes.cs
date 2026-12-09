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
                "**La primera vez con esta versión se vuelven a compilar los shaders (de 10 a 30 minutos): larp v1.3.0 cambió el formato de la caché; al principio va lenta y luego acelera, no está colgado. Mejor pulsa Compilar shaders antes de jugar. Pasará de nuevo si actualizas el driver de la gráfica." },
            new[] { "Nuevo: larp v1.3.0",
                "**El motor pasa de larp v1.1.12 a v1.3.0 (LarpCity, larpcity/larp; paquete oficial comprobado con su SHA-256): trae todo lo de v1.2 y v1.3.0.",
                "Arregla un cierre tras unos 30 minutos de juego (\"index out of bounds\").",
                "Carga más rápida (los archivos del juego se leen unas 4 veces más rápido) y menos uso de procesador.",
                "Gráficos: sombras en escalera en NVIDIA y reflejos en cuadros de 4x4 arreglados; sin parpadeo en el coche con la generación de fotogramas de DLSS.",
                "Aviones: acelerador con W/S en la distribución de teclado clásica.",
                "El play.log empieza con la versión de larp, Windows, procesador, RAM, gráfica y driver (los informes de errores dicen más)." },
            new[] { "Launcher",
                "Si ya usas otro larp v1.3.0 o más nuevo y compilaste shaders allí, el launcher te ofrece copiarlos. Los de versiones anteriores ya no: con la 1.3.0 todos los shaders se vuelven a traducir.",
                "Al actualizar borra los shaders de reemplazo que traía larp 1.1.12 y la 1.3.0 ya no lleva (larp los seguiría usando)." },
            new[] { "Mod menu (experimental): Kerosene 0.10.0",
                "**El mod menu pasa de Kerosene 0.8.1 a 0.10.0 (compilado por nosotros desde su código). Sigue abriéndose con F4 (mando: RB + cruceta izquierda) y noclip con F11; las teclas F5 a F10 son de larp.",
                "Arreglado el menú invisible en pantalla completa.",
                "Guardarropa para cualquier personaje (NPCs, peds spawneados y modelos) y Body Shape de Jason y Lucia (experimentales, para el juego 1.0.2.1), Character Looks, y los trajes se guardan bien.",
                "310 animales (y controles al ser uno), Run Speed hasta 5x, No Ragdoll aguanta explosiones, No Trackers al spawnear coches, policía y servicios, todos los climas y nieve.",
                "Sigue siendo experimental: puede afectar a tus partidas si guardas con algo cambiado. Viene apagado (Ajustes > Mod menu)." },
            new[] { "Tus partidas",
                "Todo va en %LOCALAPPDATA%\\ItsNotPasttelito\\larp y el launcher guarda una copia de tus partidas en cada inicio." },
            new[] { "Si el juego se cierra",
                "**En algunos PCs el juego puede cerrarse solo (error de la gráfica 0x887A0005). larp no promete arreglarlo todavía.",
                "En NVIDIA, una vez, en un PowerShell de administrador: & \"<carpeta del launcher>\\larp\\bin\\larp.exe\" nv-profile --mb 2048 (--mb 1024 en gráficas de 8 GB). Para dejarlo como estaba: nv-profile --remove. Si hiciste a mano un perfil de NVIDIA Profile Inspector para larp.exe, bórralo: puede pisar este ajuste.",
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
                "**The first time with this version the shaders are made again (10 to 30 minutes): larp v1.3.0 changed its cache format; it starts slow and then speeds up, it is not stuck. Better press Make shaders before you play. It happens again when you update the graphics driver." },
            new[] { "New: larp v1.3.0",
                "**The engine moves from larp v1.1.12 to v1.3.0 (LarpCity, larpcity/larp; the official package, checked against its SHA-256): everything from v1.2 and v1.3.0.",
                "Fixes a crash after about 30 minutes of play (\"index out of bounds\").",
                "Faster loading (the game's archives are read about 4x faster) and less processor use.",
                "Graphics: stair-stepped shadows on NVIDIA and reflections in 4x4 squares fixed; no flicker on the car with DLSS frame generation.",
                "Aircraft: throttle on W/S with the Classic keyboard layout.",
                "play.log starts with larp's version, Windows, processor, RAM, card and driver (bug reports tell more)." },
            new[] { "Launcher",
                "If you already use another larp v1.3.0 or newer and made shaders there, the launcher offers to copy them. Older versions' ones are no longer offered: with 1.3.0 every shader is translated again.",
                "When updating it deletes the replacement shaders larp 1.1.12 had and 1.3.0 no longer carries (larp would still use them)." },
            new[] { "Mod menu (experimental): Kerosene 0.10.0",
                "**The mod menu moves from Kerosene 0.8.1 to 0.10.0 (built by us from its source). F4 still opens it (pad: RB + d-pad left) and F11 is noclip; F5 to F10 are larp's.",
                "Fixed the menu not showing in full screen.",
                "A wardrobe for any ped (NPCs, spawned peds and models) and Jason's and Lucia's Body Shape (experimental, for game 1.0.2.1), Character Looks, and outfits are saved properly.",
                "310 animals (and controls as one), Run Speed up to 5x, No Ragdoll holds against explosions, No Trackers when spawning cars, police and service cars, every weather and snow.",
                "Still experimental: it may affect your saves if you save with something changed. It comes off (Settings > Mod menu)." },
            new[] { "Your saves",
                "Everything lives in %LOCALAPPDATA%\\ItsNotPasttelito\\larp and the launcher keeps a copy of your saves at every start." },
            new[] { "If the game closes",
                "**On some PCs the game may close by itself (a graphics card error, 0x887A0005). larp does not promise a fix yet.",
                "On NVIDIA, once, from an administrator PowerShell: & \"<launcher folder>\\larp\\bin\\larp.exe\" nv-profile --mb 2048 (--mb 1024 on 8 GB cards). To put it back as it was: nv-profile --remove. If you made an NVIDIA Profile Inspector profile for larp.exe by hand, delete it: it can override this setting.",
                "If it keeps happening, send us the report (Settings > Copy report) in #bugs-report on our Discord." },
            new[] { "Cards and systems",
                "This version carries larp for NVIDIA on Windows; larp also has AMD and Linux (Proton) builds, which we do not include yet." },
            new[] { "Support us",
                "If you find bugs, report them in the #bugs-report channel of our Discord. A star on GitHub helps us a lot. Thank you!" },
        };
    }
}
