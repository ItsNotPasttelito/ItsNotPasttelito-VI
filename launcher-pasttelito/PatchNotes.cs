// ItsNotPasttelito VI - what a version brings, shown once when it first opens (in the chosen language).
// Each section: a title, then its lines; a line is one point ("**" at its start: it stands out).
namespace Pasttelito
{
    public static class PatchNotes
    {
        public static readonly string[][] Es =
        {
            new[] { "Antes de jugar",
                "**Abre los Ajustes del launcher (el engranaje) antes de empezar: hay opciones nuevas que puedes configurar antes de abrir el juego (consola, FPS, pantalla completa, mod menu...)." },
            new[] { "Nuevo motor: larp",
                "**El juego ahora se abre con larp v1.1.6 (gamingwithhomie/larp), en lugar de VIctory. Va incluido en la carpeta larp del launcher, tal cual lo publica su autor.",
                "**Los ajustes de imagen (resolución, DLSS/FSR, frame gen, idioma del juego...) están ahora dentro del juego: pulsa F10. F9 muestra el rendimiento y F7 cambia a primera persona.",
                "En el launcher quedan la consola (Series S o X), los FPS (30, 40 o 60), el presupuesto de texturas, la intro y la pantalla completa (activada por defecto; apagada, el juego se abre en ventana).",
                "Para cambiar las teclas: copia controls.example.ini como controls.ini dentro de la carpeta larp del launcher." },
            new[] { "Mod menu (experimental)",
                "**Nuevo: mod menu opcional (Kerosene, sobre ViceHook), con trucos para el modo historia: armas, vehículos, personaje y ropa, NPCs, teletransporte (más de 1.400 lugares), noclip, cámara libre, clima y más.",
                "**Viene apagado. Se activa en Ajustes > Mod menu; apagado no se carga nada y el juego va igual que siempre.",
                "En el juego se abre con F4 (en el mando: RB + cruceta izquierda); noclip con F11. Sus teclas no chocan con las de larp (F5 a F10). El menú está en inglés.",
                "Es experimental: puede dar errores y afectar a tus partidas si guardas con algo cambiado. El launcher te avisa al activarlo y al jugar (con \"no volver a mostrar\") y guarda una copia de tus partidas en cada inicio.",
                "Si envías un informe con el mod menu activado, lleva también el final de su registro (ViceHook.log).",
                "Kerosene (ACDevkit) y ViceHook (0x000NULL), MIT, compilados desde su código. Gracias a sus autores." },
            new[] { "Shaders",
                "**Compilar shaders es opcional: no hace falta para jugar, pero ayuda mucho al rendimiento.",
                "**Funciona como en larp: prepara los gráficos que ya usaste, así que primero juega una vez. Lo que no esté listo se prepara mientras juegas (puede dar tirones).",
                "Los shaders de VIctory no sirven para larp: se borran para liberar espacio." },
            new[] { "Tus partidas",
                "**La primera vez, tus partidas del launcher se copian solas a la carpeta nueva y se comprueban byte a byte. Solo después se borra lo viejo de ItsNotPasttelito.",
                "Si no tenías partidas aquí, el launcher busca las de VIctory-NVIDIA o de otra instalación de larp y te pregunta cuál copiar. Solo copia: nunca borra ni cambia esas carpetas.",
                "A mano: con los juegos cerrados, copia saves y storage de <origen>\\data\\7952987A a %LOCALAPPDATA%\\ItsNotPasttelito\\larp\\data\\7952987A.",
                "Todo va en su propia carpeta (%LOCALAPPDATA%\\ItsNotPasttelito\\larp): no choca con larp, VIctory-NVIDIA ni otros que tengas instalados." },
            new[] { "Si el juego se cierra",
                "**En algunos PCs el juego puede cerrarse solo (error de la gráfica 0x887A0005). Seguimos trabajando en ello.",
                "En NVIDIA suele ser la memoria de shaders del driver (512 MB por defecto). Arréglalo una vez en un PowerShell de administrador: \"<carpeta del launcher>\\larp\\bin\\larp.exe\" nv-profile --mb 2048 (--mb 1024 en gráficas de 8 GB).",
                "Si sigue pasando, envíanos el informe (Ajustes > Copiar informe) en #bugs-report de nuestro Discord." },
            new[] { "Gráficas y sistemas",
                "larp funciona en NVIDIA, AMD y Linux (Proton), cada uno con su propia versión de larp. Esta versión del launcher trae la de NVIDIA para Windows; estamos trabajando en incluir las de AMD y Linux." },
            new[] { "Apóyanos",
                "Si encuentras errores, repórtalos en el canal #bugs-report de nuestro Discord. Una estrella en GitHub nos ayuda muchísimo. ¡Gracias!" },
        };

        public static readonly string[][] En =
        {
            new[] { "Before you play",
                "**Open the launcher's Settings (the gear) before you start: there are new options you can set before opening the game (console, frame rate, full screen, mod menu...)." },
            new[] { "New engine: larp",
                "**The game now starts with larp v1.1.6 (gamingwithhomie/larp) instead of VIctory. It ships in the launcher's larp folder, exactly as its author publishes it.",
                "**Picture settings (resolution, DLSS/FSR, frame generation, the game's language...) are now in the game: press F10. F9 shows the performance and F7 switches to first person.",
                "The launcher keeps the console (Series S or X), the frame rate (30, 40 or 60), the texture budget, the intro and full screen (on by default; off, the game opens in a window).",
                "To change the keys: copy controls.example.ini as controls.ini inside the launcher's larp folder." },
            new[] { "Mod menu (experimental)",
                "**New: an optional mod menu (Kerosene, on ViceHook), with story-mode cheats: weapons, vehicles, character and outfits, NPCs, teleport (over 1,400 places), noclip, free camera, weather and more.",
                "**It comes off. Turn it on in Settings > Mod menu; off, nothing is loaded and the game runs as always.",
                "In the game F4 opens it (on a pad: RB + d-pad left); noclip with F11. Its keys do not clash with larp's (F5 to F10). The menu is in English.",
                "It is experimental: it may cause errors and affect your saves if you save with something changed. The launcher warns you when you turn it on and when you play (with \"do not show again\") and keeps a copy of your saves at every start.",
                "If you send a report with the mod menu on, it carries the end of its log (ViceHook.log) too.",
                "Kerosene (ACDevkit) and ViceHook (0x000NULL), MIT, built from their source. Thanks to their authors." },
            new[] { "Shaders",
                "**Making shaders is optional: you do not need it to play, but it helps performance a lot.",
                "**It works like larp's: it prepares the pipelines you already used, so play once first. What is not ready is made while you play (it may stutter).",
                "VIctory's shaders do not work with larp: they are deleted to free space." },
            new[] { "Your saves",
                "**The first time, your launcher saves are copied to the new folder by themselves and checked byte by byte. Only then are the old ItsNotPasttelito files deleted.",
                "If you had no saves here, the launcher looks for VIctory-NVIDIA's or another larp install's and asks which to copy. It only copies: it never deletes or changes those folders.",
                "By hand: with the games closed, copy saves and storage from <source>\\data\\7952987A to %LOCALAPPDATA%\\ItsNotPasttelito\\larp\\data\\7952987A.",
                "Everything lives in its own folder (%LOCALAPPDATA%\\ItsNotPasttelito\\larp): no clash with larp, VIctory-NVIDIA or others you have installed." },
            new[] { "If the game closes",
                "**On some PCs the game may close by itself (a graphics card error, 0x887A0005). We are still working on it.",
                "On NVIDIA it is usually the driver's shader memory (512 MB by default). Fix it once from an administrator PowerShell: \"<launcher folder>\\larp\\bin\\larp.exe\" nv-profile --mb 2048 (--mb 1024 on 8 GB cards).",
                "If it keeps happening, send us the report (Settings > Copy report) in #bugs-report on our Discord." },
            new[] { "Cards and systems",
                "larp runs on NVIDIA, AMD and Linux (Proton), each with its own larp build. This launcher version carries the NVIDIA build for Windows; we are working on including the AMD and Linux ones." },
            new[] { "Support us",
                "If you find bugs, report them in the #bugs-report channel of our Discord. A star on GitHub helps us a lot. Thank you!" },
        };
    }
}
