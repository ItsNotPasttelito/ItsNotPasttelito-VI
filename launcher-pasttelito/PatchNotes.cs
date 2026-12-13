// ItsNotPasttelito VI - what a version brings, shown once when it first opens (in the chosen language).
// Each section: a title, then its lines; a line is one point ("**" at its start: it stands out).
namespace Pasttelito
{
    public static class PatchNotes
    {
        public static readonly string[][] Es =
        {
            new[] { "Motor del juego",
                "**Nuevo en Ajustes > Motor del juego: elige qué emulador abre el juego. larp sigue siendo el de siempre; ahora también puedes usar Vodka o añadir el tuyo.",
                "Vodka: en nuestras pruebas con una RTX 4060 dio entre un 30 % y un 60 % más de FPS que larp, y en alguna escena casi el doble. La primera vez prepara sus shaders y puede tardar 20 minutos o más.",
                "Si tienes una NVIDIA RTX de 6 a 16 GB, el launcher te ofrece usarlo con un clic. Tú decides: nada cambia si eliges «Después».",
                "Personalizado: pega el enlace de GitHub de otro emulador derivado de larp. El launcher comprueba si es compatible y, si no lo es, te dice por qué.",
                "Instala, cambia, vuelve a una versión anterior o elimina, igual que con larp. Cada descarga se comprueba con su huella SHA-256." },
            new[] { "Partidas y shaders",
                "**Tus partidas son las mismas en todos los motores. Antes de jugar con otro se guarda una copia, que puedes restaurar en Ajustes > Carpetas y ayuda.",
                "Cada motor tiene su carpeta, sus shaders y sus ajustes de F10: no se mezclan y puedes volver a larp con un clic.",
                "¿Ya usabas Vodka en este PC? El launcher te ofrece copiar los shaders que ya hizo. Tu otro Vodka no se toca." },
            new[] { "Actualizaciones del launcher",
                "**El launcher busca versiones nuevas cada vez que lo abres y cada pocos minutos mientras sigue abierto. Antes lo hacía una vez al día y el aviso podía tardar en salir.",
                "Si falla la conexión, lo intenta de nuevo. No se actualiza con el juego abierto y comprueba siempre el paquete antes de instalarlo." },
            new[] { "Mod menu",
                "**Kerosene 0.11.0 ya se instala bien: antes el launcher rechazaba el paquete nuevo.",
                "Tus teclas se mantienen y no chocan con las del juego." },
            new[] { "Arreglos",
                "Los avisos sobre shaders dicen lo que pasa de verdad: solo se preparan otra vez si la versión nueva cambió la forma de hacerlos.",
                "Compilar shaders, el informe de errores y las carpetas muestran el motor que estás usando." },
            new[] { "Apóyanos",
                "Si encuentras errores, repórtalos en el canal #bugs-report de nuestro Discord. Una estrella en GitHub nos ayuda muchísimo. ¡Gracias!" },
        };

        public static readonly string[][] En =
        {
            new[] { "Game engine",
                "**New in Settings > Game engine: choose which emulator opens the game. larp is still the usual one; now you can also use Vodka or add your own.",
                "Vodka: in our tests with an RTX 4060 it gave 30% to 60% more FPS than larp, and almost twice as many in one scene. The first time it makes its shaders, which may take 20 minutes or more.",
                "With an NVIDIA RTX card of 6 to 16 GB, the launcher offers it to you in one click. It is your choice: nothing changes if you pick \"Later\".",
                "Custom: paste the GitHub link of another emulator that comes from larp. The launcher checks whether it is compatible and, if not, tells you why.",
                "Install, switch, go back to an earlier version or delete, the same as with larp. Every download is checked against its SHA-256." },
            new[] { "Saves and shaders",
                "**Your saves are the same in every engine. Before you play with another one a copy is kept, which you can restore in Settings > Folders and help.",
                "Each engine has its own folder, shaders and F10 settings: they never mix, and going back to larp takes one click.",
                "Already used Vodka on this PC? The launcher offers to copy the shaders it made. Your other Vodka is not touched." },
            new[] { "Launcher updates",
                "**The launcher looks for new versions every time you open it and every few minutes while it stays open. It used to do so once a day, so the notice could come late.",
                "If the connection fails, it tries again. It does not update while the game is open, and it always checks the package before installing it." },
            new[] { "Mod menu",
                "**Kerosene 0.11.0 installs correctly now: the launcher used to refuse the new package.",
                "Your keys are kept and do not clash with the game's." },
            new[] { "Fixes",
                "The notices about shaders say what really happens: they are only made again if the new version changed how they are made.",
                "Making shaders, the error report and the folders show the engine you are using." },
            new[] { "Support us",
                "If you find bugs, report them in the #bugs-report channel of our Discord. A star on GitHub helps us a lot. Thank you!" },
        };
    }
}
