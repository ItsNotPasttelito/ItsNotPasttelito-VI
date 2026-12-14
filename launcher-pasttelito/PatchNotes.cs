// ItsNotPasttelito VI - what a version brings, shown once when it first opens (in the chosen language).
// Each section: a title, then its lines; a line is one point ("**" at its start: it stands out).
namespace Pasttelito
{
    public static class PatchNotes
    {
        public static readonly string[][] Es =
        {
            new[] { "Tu historia",
                "**Nuevo en la pantalla de inicio: un círculo con el porcentaje de la historia de tu partida y el nombre de la misión.",
                "En Ajustes > Perfiles se ve el de cada perfil, sin tener que cambiar a él." },
            new[] { "Importar partidas",
                "**Ahora puedes importar partidas de otros emuladores de PC, como Victory o Mandy, y las de PS5 ya convertidas con GTA6 Save to Anything.",
                "El launcher te dice en qué perfil entra la partida antes de importarla. Al terminar te enseña la misión y el porcentaje.",
                "Los ajustes del juego de tu perfil se conservan si la partida importada no trae los suyos." },
            new[] { "Motores",
                "**«Solucionar» funciona también con Vodka: si la gráfica se reinicia y el juego se cierra («device removed»), el launcher cambia el ajuste del driver de NVIDIA por ti.",
                "larp 1.3.1 incluido: arregla objetos negros o que parpadean y sombras a cuadros. La primera vez vuelve a preparar los shaders.",
                "Con Vodka, si compraste la Ultimate Edition, puedes indicarlo en Ajustes > Motor del juego." },
            new[] { "Informe de errores",
                "El informe incluye ahora un registro de lo que hizo el launcher y ya no muestra tu nombre de usuario de Windows." },
            new[] { "Apóyanos",
                "Si encuentras errores, repórtalos en el canal #bugs-report de nuestro Discord. Una estrella en GitHub nos ayuda muchísimo. ¡Gracias!" },
        };

        public static readonly string[][] En =
        {
            new[] { "Your story",
                "**New on the main screen: a ring with how much of the story your save has completed, and the mission's name.",
                "Settings > Profiles shows each profile's, without switching to it." },
            new[] { "Importing saves",
                "**You can now import saves from other PC emulators, such as Victory or Mandy, and PS5 ones already converted with GTA6 Save to Anything.",
                "The launcher tells you which profile the save goes into before importing it. When it is done it shows the mission and the percentage.",
                "Your profile's game settings are kept when the imported save does not bring its own." },
            new[] { "Engines",
                "**\"Fix\" now works with Vodka too: if the graphics card resets and the game closes (\"device removed\"), the launcher changes the NVIDIA driver setting for you.",
                "larp 1.3.1 included: it fixes black or flickering objects and blocky shadows. The first time it makes its shaders again.",
                "With Vodka, if you bought the Ultimate Edition, you can say so in Settings > Game engine." },
            new[] { "Error report",
                "The report now includes a log of what the launcher did, and it no longer shows your Windows user name." },
            new[] { "Support us",
                "If you find bugs, report them in the #bugs-report channel of our Discord. A star on GitHub helps us a lot. Thank you!" },
        };
    }
}
