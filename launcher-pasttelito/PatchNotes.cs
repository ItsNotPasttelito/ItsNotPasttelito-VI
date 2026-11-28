// ItsNotPasttelito VI - what a version brings, shown once when it first opens (in the chosen language).
// Each section: a title, then its lines; a line is one point.
namespace Pasttelito
{
    public static class PatchNotes
    {
        public static readonly string[][] Es =
        {
            new[] { "Novedades",
                "El mar vuelve a verse azul: luz y reflejos del agua activados por defecto y sin los cuadros oscuros.",
                "Menos problemas de memoria de vídeo: en nuestras pruebas con una gráfica de 8 GB, de 36 avisos \"out of VRAM\" en 35 min a 0 en 44 min.",
                "Las texturas que tardan en cargar (negras) ahora se arreglan solas.",
                "Más rendimiento en CPUs grandes (24 hilos o más): el juego reparte más trabajo entre los núcleos.",
                "Menos tirones cuando el juego crea shaders nuevos." },
            new[] { "Launcher",
                "Selector de idioma la primera vez que lo abres (se puede cambiar en Ajustes).",
                "Lo que cambies en el menú F1 del juego se ve en Ajustes al cerrarlo.",
                "Las descargas de DLSS y FSR 3 desde Ajustes ahora muestran su progreso.",
                "Aviso si tu gráfica no es compatible con DLSS o FSR 3.",
                "Arreglado el crash con frame gen FSR 3 sin DLSS (se apaga solo en ese caso).",
                "Nuevo \"Copiar informe\": si el juego se cierra, copia un informe corto con el error al principio para pedir ayuda en Discord.",
                "Botón \"Instalar (recomendado)\" para las actualizaciones." },
            new[] { "Importante",
                "Tras actualizar, los shaders se vuelven a preparar una vez.",
                "Con frame gen activado, el primer inicio se cierra y se abre solo una vez (es normal).",
                "Si encuentras errores o bugs, repórtalos en el canal #bugs-report de nuestro Discord." },
            new[] { "Apóyanos",
                "Nos ayudaría muchísimo que nos des una estrella en GitHub: es muy importante para apoyarnos. ¡Gracias!" },
        };

        public static readonly string[][] En =
        {
            new[] { "What's new",
                "The sea is blue again: water light and reflections on by default, without the dark squares.",
                "Fewer video memory problems: in our tests on an 8 GB card, from 36 \"out of VRAM\" warnings in 35 min to 0 in 44 min.",
                "Textures that load late (black) now fix themselves.",
                "More performance on big CPUs (24 threads or more): the game spreads more work across the cores.",
                "Fewer stutters when the game makes new shaders." },
            new[] { "Launcher",
                "Language picker the first time you open it (can be changed in Settings).",
                "What you change in the game's F1 menu shows in Settings when the game closes.",
                "DLSS and FSR 3 downloads from Settings now show their progress.",
                "A notice if your card is not compatible with DLSS or FSR 3.",
                "Fixed the crash with FSR 3 frame generation without DLSS (it turns off by itself in that case).",
                "New \"Copy report\": if the game closes, it copies a short report with the error first, to ask for help on Discord.",
                "\"Install (recommended)\" button for updates." },
            new[] { "Important",
                "After updating, shaders are prepared again once.",
                "With frame generation on, the first start closes and reopens by itself once (this is normal).",
                "If you find errors or bugs, please report them in the #bugs-report channel of our Discord." },
            new[] { "Support us",
                "It would help us a lot if you give us a star on GitHub: it is very important to support us. Thank you!" },
        };
    }
}
