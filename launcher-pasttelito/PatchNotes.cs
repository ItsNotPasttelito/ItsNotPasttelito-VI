// ItsNotPasttelito VI - what a version brings, shown once when it first opens (in the chosen language).
// Each section: a title, then its lines; a line is one point ("**" at its start: it stands out).
namespace Pasttelito
{
    public static class PatchNotes
    {
        public static readonly string[][] Es =
        {
            new[] { "DLSS 5 con Vodka",
                "**Si activas Neural Rendering (DLSS 5) en el menú F10 de Vodka, el launcher te ofrece descargarlo e instalarlo por ti, como hace Vodka.",
                "Te pregunta antes de descargar (745 MB desde GitHub) y comprueba cada archivo. Si cancelas, el juego abre igual.",
                "Pone el archivo correcto para tu gráfica: el firmado por NVIDIA en las RTX 50, y openNR en las RTX 20, 30 y 40.",
                "Se guarda una copia: al cambiar de versión de Vodka se vuelve a poner sin descargar otra vez.",
                "Necesita una NVIDIA RTX y el escalador activo (DLSS, FSR o XeSS). Con larp no cambia nada." },
            new[] { "Vintage Vice City Pack",
                "**Con Vodka, si tienes el Vintage Vice City Pack, puedes indicarlo en Ajustes > Motor del juego, debajo de la Ultimate Edition." },
            new[] { "Apóyanos",
                "Si encuentras errores, repórtalos en el canal #bugs-report de nuestro Discord. Una estrella en GitHub nos ayuda muchísimo. ¡Gracias!" },
        };

        public static readonly string[][] En =
        {
            new[] { "DLSS 5 with Vodka",
                "**If you turn on Neural Rendering (DLSS 5) in Vodka's F10 menu, the launcher offers to download and install it for you, as Vodka does.",
                "It asks before downloading (745 MB from GitHub) and checks every file. If you cancel, the game opens anyway.",
                "It puts the right file for your graphics card: the one signed by NVIDIA on RTX 50, and openNR on RTX 20, 30 and 40.",
                "A copy is kept: when you change Vodka's version it is put back without downloading again.",
                "It needs an NVIDIA RTX and the upscaler on (DLSS, FSR or XeSS). Nothing changes with larp." },
            new[] { "Vintage Vice City Pack",
                "**With Vodka, if you own the Vintage Vice City Pack, you can say so in Settings > Game engine, below the Ultimate Edition." },
            new[] { "Support us",
                "If you find bugs, report them in the #bugs-report channel of our Discord. A star on GitHub helps us a lot. Thank you!" },
        };
    }
}
