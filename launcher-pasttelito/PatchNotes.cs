// ItsNotPasttelito VI - what a version brings, shown once when it first opens (in the chosen language).
// Each section: a title, then its lines; a line is one point ("**" at its start: it stands out).
namespace Pasttelito
{
    public static class PatchNotes
    {
        public static readonly string[][] Es =
        {
            new[] { "Componentes de Vodka",
                "**Generación de frames x3 y x4 también en RTX 40, y x2 a x4 en RTX 20 y 30: el launcher ya descarga lo que Vodka necesita para ello.",
                "**Con x4 y el desbloqueo de frames (MFG-Unlocker) el juego puede llegar a unos 180 FPS con generación de frames, según tu PC y tus ajustes.",
                "Ajustes > Componentes tiene las mismas descargas opcionales que el launcher de Vodka: Streamline, MFG-Unlocker, Frame Warp, DLSS INT8, XeSS, SDL3 y DLSS 5 (Ray Reconstruction ya viene incluido). Solo ves las de tu tarjeta.",
                "Si activas en F10 algo que falta, el launcher te ofrece descargarlo con su pantalla de carga. Si no instalas nada, todo sigue como antes." },
            new[] { "Ajustes de Vodka y buscador",
                "**Ajustes > Ajustes de Vodka: todas las opciones del launcher de Vodka (gráficos, pantalla, controles, juego y avanzado), con perfiles de calidad, mando de PS5 y editor de teclas. Sale cuando usas Vodka y vale para todos los perfiles.",
                "Con Vodka 0.8 o posterior, la resolución en Auto se ajusta a tu monitor, igual que en el launcher de Vodka. Puedes elegir otra en Ajustes de Vodka > Pantalla.",
                "**Buscador en Ajustes (Ctrl+F): escribe lo que buscas y salen esos ajustes, ordenados por sección, para cambiarlos ahí mismo." },
            new[] { "Más mods, con un botón para actualizarlos",
                "**Siete mods nuevos en Ajustes > Mods: Vice Patch, Radio Wheel, Persistent Cars, Vehicle Care, Hidden Map Blips, Wheel Bridge y Leonida Voices. Cada uno dice qué hace y se descarga de su página oficial al activarlo. Cada perfil enciende los suyos.",
                "**Buscar actualizaciones mira todos los mods que tienes activados y los actualiza de una vez. Tus ajustes se conservan." },
            new[] { "PS5 Pro y 120 FPS con Vodka",
                "Con Vodka 0.8 o posterior puedes elegir el perfil PS5 Pro de Vodka: el mismo juego con casi todos los gráficos al máximo, para tarjetas de 12 GB o más. Al volver a Series S o X se recuperan tus ajustes.",
                "También puedes buscar 120 FPS en Ajustes > Juego." },
            new[] { "Agrega tus mods",
                "**Ajustes > Mods > Agregar mod: elige un .zip, .asi o .dll (o arrástralo) y el launcher lo pone en su sitio. Cada uno tiene su tarjeta para apagarlo o quitarlo.",
                "Valen los mods para Vodka, larp y ViceHook. Los de VISE y los que cambian archivos del juego no, y el launcher te avisa." },
            new[] { "Shaders en otro disco",
                "**Ajustes > Carpetas y ayuda > Shaders > Cambiar: copia los shaders a otra carpeta o disco, comprueba la copia y sigue usándolos desde allí.",
                "Siempre ves una fila para Vodka, otra para larp y otra por cada motor o carpeta tuya que agregues; cada carpeta nueva guarda sus propios shaders.",
                "Puedes volver a la carpeta original cuando quieras. Si el disco no está conectado, el launcher te avisa antes de jugar." },
            new[] { "Compilar shaders con Vodka",
                "**Ya no parece parado en 0 %: ves los archivos leídos y los shaders procesados mientras Vodka lee el juego.",
                "Si el juego está en un disco duro (HDD), esa lectura puede tardar bastante; el launcher te lo dice." },
            new[] { "Apóyanos",
                "Si encuentras errores, repórtalos en el canal #bugs-report de nuestro Discord. Una estrella en GitHub nos ayuda muchísimo. ¡Gracias!" },
        };

        public static readonly string[][] En =
        {
            new[] { "Vodka components",
                "**3x and 4x frame generation on RTX 40 too, and 2x to 4x on RTX 20 and 30: the launcher now downloads what Vodka needs for it.",
                "**With 4x and the frame unlocker (MFG-Unlocker) the game can reach about 180 FPS with frame generation, depending on your PC and settings.",
                "Settings > Components has the same optional downloads as Vodka's launcher: Streamline, MFG-Unlocker, Frame Warp, DLSS INT8, XeSS, SDL3 and DLSS 5 (Ray Reconstruction is already included). You only see those for your card.",
                "If you turn on something missing in F10, the launcher offers to download it, with its progress. If you install nothing, everything stays as before." },
            new[] { "Vodka settings and a search box",
                "**Settings > Vodka settings: every option of Vodka's launcher (graphics, screen, controls, game and advanced), with quality presets, PS5 controller options and a key editor. Shown while you use Vodka, the same for every profile.",
                "With Vodka 0.8 or later, Auto resolution follows your monitor, as in Vodka's launcher. You can choose another in Vodka settings > Screen.",
                "**A search box in Settings (Ctrl+F): type what you want and those settings come up, ordered by section, ready to change right there." },
            new[] { "More mods, and a button to update them",
                "**Seven new mods in Settings > Mods: Vice Patch, Radio Wheel, Persistent Cars, Vehicle Care, Hidden Map Blips, Wheel Bridge and Leonida Voices. Each says what it does and is downloaded from its official page when you turn it on. Each profile turns on its own.",
                "**Check for updates looks at every mod you have on and updates them in one go. Your settings are kept." },
            new[] { "PS5 Pro and 120 FPS with Vodka",
                "With Vodka 0.8 or later you can choose Vodka's PS5 Pro profile: the same game with almost every graphics setting at its highest, for cards with 12 GB or more. Going back to Series S or X brings your settings back.",
                "You can also aim for 120 FPS in Settings > Game." },
            new[] { "Add your own mods",
                "**Settings > Mods > Add mod: choose a .zip, .asi or .dll (or drop it) and the launcher puts it where it goes. Each has its card to turn it off or remove it.",
                "Mods for Vodka, larp and ViceHook work. Those for VISE or that change the game's files do not, and the launcher tells you." },
            new[] { "Shaders on another disk",
                "**Settings > Folders and help > Shaders > Change: copies the shaders to another folder or disk, checks the copy and goes on using them from there.",
                "There is always a row for Vodka, one for larp and one for each engine or folder of yours; each new folder keeps its own shaders.",
                "You can go back to the original folder at any time. If the disk is not connected, the launcher tells you before you play." },
            new[] { "Making shaders with Vodka",
                "**It no longer looks stuck at 0%: you see the files read and the shaders processed while Vodka reads the game.",
                "If the game is on a hard disk (HDD), reading it can take a while; the launcher says so." },
            new[] { "Support us",
                "If you find bugs, report them in the #bugs-report channel of our Discord. A star on GitHub helps us a lot. Thank you!" },
        };
    }
}
