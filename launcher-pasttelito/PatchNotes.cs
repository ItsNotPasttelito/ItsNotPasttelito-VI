// ItsNotPasttelito VI - what a version brings, shown once when it first opens (in the chosen language).
// Each section: a title, then its lines; a line is one point ("**" at its start: it stands out).
namespace Pasttelito
{
    public static class PatchNotes
    {
        public static readonly string[][] Es =
        {
            new[] { "Homestead",
                "**Mod nuevo, opcional, de svnvs: compra casas, ten mascotas y más. Actívalo y el launcher lo descarga de su página oficial, comprueba el archivo y lo deja listo.",
                "En el juego se abre desde el menú de pausa o con la tecla H. Funciona con larp y con Vodka.",
                "Apagarlo no borra tus casas ni tus ajustes. Es una versión de prueba de su autor: después de comprar una casa, guarda la partida a mano." },
            new[] { "Apartado Mods nuevo",
                "**Ajustes > Mods ahora muestra cada mod en su tarjeta: qué hace, quién lo hizo, si está instalado y su interruptor.",
                "Están Kerosene (menú de trucos), ViceX (menú de trucos alternativo) y Homestead. Cada perfil recuerda los suyos." },
            new[] { "Tú eliges el motor",
                "**El launcher ya no trae larp instalado. Elige el tuyo (larp, Vodka u otro) en Ajustes > Motor del juego, o al pulsar JUGAR si no tienes ninguno, y se descarga solo ese.",
                "larp se descarga ahora de larp-more-better, que sigue publicando versiones. Un solo paquete, para NVIDIA y AMD.",
                "Si ya jugabas con Vodka por tu cuenta, el launcher encuentra sus partidas y las copia: al abrirlo por primera vez o en Ajustes > Carpetas.",
                "Si actualizas desde una versión anterior, conservas el larp que ya tenías y todo sigue igual." },
            new[] { "Kerosene 0.13.1",
                "**Kerosene pasa a la 0.13.1 y ViceHook a la 0.13, la versión que necesita para mostrar las fotos de los vehículos.",
                "El launcher le indica a Kerosene la carpeta de tu juego para que encuentre las fotos. Remolques, trenes y algún otro no tienen: el juego no trae su foto.",
                "Si ya usabas Kerosene, se actualiza con el launcher, o te lo ofrece al pulsar Jugar." },
            new[] { "Tus mods, más protegidos",
                "**Al borrar una versión del juego, sus mods y sus datos se guardan aparte en lugar de borrarse.",
                "Si una actualización de mods falla a medias, el launcher vuelve a poner los archivos anteriores y conserva una copia." },
            new[] { "Apóyanos",
                "Si encuentras errores, repórtalos en el canal #bugs-report de nuestro Discord. Una estrella en GitHub nos ayuda muchísimo. ¡Gracias!" },
        };

        public static readonly string[][] En =
        {
            new[] { "Homestead",
                "**A new, optional mod by svnvs: buy houses, keep pets and more. Turn it on and the launcher downloads it from its official page, checks the file and sets it up.",
                "In the game it opens from the pause menu or with the H key. It works with larp and with Vodka.",
                "Turning it off does not delete your houses or settings. Its author marks it as a test version: after buying a home, save your game by hand." },
            new[] { "New Mods section",
                "**Settings > Mods now shows each mod on its own card: what it does, who made it, whether it is installed, and its switch.",
                "It has Kerosene (trainer menu), ViceX (another trainer menu) and Homestead. Each profile remembers its own." },
            new[] { "You choose the engine",
                "**The launcher no longer comes with larp installed. Choose yours (larp, Vodka or another) in Settings > Game engine, or when you press PLAY with none, and only that one is downloaded.",
                "larp now comes from larp-more-better, which keeps publishing versions. One package, for NVIDIA and AMD.",
                "If you already played with Vodka on its own, the launcher finds its saves and copies them: the first time you open it, or in Settings > Folders.",
                "If you update from an earlier version, you keep the larp you already had and nothing changes." },
            new[] { "Kerosene 0.13.1",
                "**Kerosene moves to 0.13.1 and ViceHook to 0.13, the version it needs to show the vehicle pictures.",
                "The launcher tells Kerosene where your game is, so it finds the pictures. Trailers, trains and a few others have none: the game has no picture of them.",
                "If you already used Kerosene, it updates with the launcher, or it is offered when you press Play." },
            new[] { "Your mods, better protected",
                "**When you delete a version of the game, its mods and their data are kept aside instead of being deleted.",
                "If a mod update fails halfway, the launcher puts the previous files back and keeps a copy." },
            new[] { "Support us",
                "If you find bugs, report them in the #bugs-report channel of our Discord. A star on GitHub helps us a lot. Thank you!" },
        };
    }
}
