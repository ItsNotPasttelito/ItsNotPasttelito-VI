// ItsNotPasttelito VI - what a version brings, shown once when it first opens (in the chosen language).
// Each section: a title, then its lines; a line is one point ("**" at its start: it stands out).
namespace Pasttelito
{
    public static class PatchNotes
    {
        public static readonly string[][] Es =
        {
            new[] { "Apartado Mods nuevo",
                "**Ajustes > Mods ahora muestra cada mod en su tarjeta: qué hace, quién lo hizo, si está instalado y su interruptor.",
                "Están Kerosene (menú de trucos), ViceX (menú de trucos alternativo) y Homestead. Cada perfil recuerda los suyos." },
            new[] { "Homestead",
                "**Mod nuevo, opcional, de svnvs: compra casas, ten mascotas y más. Actívalo y el launcher lo descarga de su página oficial, comprueba el archivo y lo deja listo.",
                "En el juego se abre desde el menú de pausa o con la tecla H. Funciona con larp y con Vodka.",
                "Apagarlo no borra tus casas ni tus ajustes. Es una versión de prueba de su autor: después de comprar una casa, guarda la partida a mano." },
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
            new[] { "New Mods section",
                "**Settings > Mods now shows each mod on its own card: what it does, who made it, whether it is installed, and its switch.",
                "It has Kerosene (trainer menu), ViceX (another trainer menu) and Homestead. Each profile remembers its own." },
            new[] { "Homestead",
                "**A new, optional mod by svnvs: buy houses, keep pets and more. Turn it on and the launcher downloads it from its official page, checks the file and sets it up.",
                "In the game it opens from the pause menu or with the H key. It works with larp and with Vodka.",
                "Turning it off does not delete your houses or settings. Its author marks it as a test version: after buying a home, save your game by hand." },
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
