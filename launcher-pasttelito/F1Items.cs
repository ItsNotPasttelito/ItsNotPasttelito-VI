// ItsNotPasttelito VI - the F1 menu's other settings (crates\victory-gpu\src\host\menu.rs, ITEMS),
// with the very values the menu has, so whatever the launcher writes the game reads as F1 would.
// The first value of each is the play default (what F1's "RESET ALL TO PLAY DEFAULTS" gives).
// The launcher's own choices (DLSS, frame gen, FPS, console, picture, FPS line, fullscreen, water,
// ray tracing) are in Settings; these are the rest.
using System;
using System.Collections.Generic;

namespace Pasttelito
{
    public sealed class F1Item
    {
        public string Var, Es, En, NoteEs, NoteEn;
        public string[][] Values; // { value, es, en }
        /// Only shown for these cards (null: every card).
        public Func<Hardware, bool> Only;
        /// The translated shaders depend on it: a change means making shaders again.
        public bool Shaders;
        /// Shown in the Game section with its own explanation, not in the F1 list.
        public bool OwnRow;
        /// What each value does, shown under the choice when it is picked ({ value, es, en }).
        public string[][] Explain;

        public string ExplainFor(string v)
        {
            if (Explain != null) foreach (string[] e in Explain) if (e[0] == v) return L.T(e[1], e[2]);
            return null;
        }

        public string Default { get { return Values[0][0]; } }

        public bool Allows(string v)
        {
            foreach (string[] o in Values) if (o[0] == v) return true;
            return false;
        }

        static string[] V(string value, string es, string en) { return new[] { value, es, en }; }
        static readonly string[][] OnUnset = { V("1", "Sí", "On"), V("", "No", "Off") };
        static readonly string[][] UnsetOn = { V("", "No", "Off"), V("1", "Sí", "On") };
        static readonly string[][] Stages = { V("2", "2", "2"), V("1", "1", "1"), V("0", "0 (apagado)", "0 (off)") };

        static F1Item I(string var, string es, string en, string[][] values, string noteEs, string noteEn)
        {
            return new F1Item { Var = var, Es = es, En = en, Values = values, NoteEs = noteEs, NoteEn = noteEn };
        }

        public static readonly List<F1Item> All = new List<F1Item>
        {
            I("VICTORY_PANEL", "Panel de estadísticas (F3)", "Stats panel (F3)", new[] { V("0", "No", "Off"), V("1", "Sí", "On") }, null, null),
            I("VICTORY_MOUSE_CAPTURE", "Capturar el ratón", "Mouse capture", UnsetOn, null, null),
            I("VICTORY_CONTROLS", "Controles", "Controls",
              new[] { V("", "Automático", "Auto"), V("keyboard", "Teclado", "Keyboard"), V("gamepad", "Mando", "Gamepad"), V("dualsense", "DualSense (nativo)", "DualSense (native)") },
              "Automático: indicaciones de mando, o de teclado con \"Mouse and keyboard\" encendido en F1.", "Auto: controller prompts, or keyboard ones with F1's \"Mouse and keyboard\" on."),
            I("VICTORY_VEHICLE_AUTO_CENTER", "Centrar la cámara en vehículos", "Vehicle camera auto-center", UnsetOn, null, null),
            I("VICTORY_IME_ENGLISH", "Teclado en inglés", "English keyboard", UnsetOn, null, null),
            I("VICTORY_DLSS_PRESET", "Modelo de DLSS", "DLSS model", new[] { V("", "Por defecto", "Default"), V("auto", "Automático (según el modo)", "Auto (by mode)"), V("k", "K", "K"), V("j", "J", "J"), V("m", "M", "M"), V("l", "L", "L") }, null, null),
            I("VICTORY_AMBIENT", "Estimación de luz", "Light estimate", new[] { V("0.8", "0.8", "0.8"), V("1", "1", "1"), V("0.5", "0.5", "0.5"), V("", "No", "Off") },
              "La luz que sustituye al ray tracing de la consola.", "The light that stands in for the console's ray tracing."),
            I("VICTORY_SHADOW_LIFT", "Aclarar sombras", "Shadow lift",
              new[] { V("0", "No", "Off"), V("0.03", "10%", "10%"), V("0.06", "20%", "20%"), V("0.09", "30%", "30%"), V("0.12", "40%", "40%"), V("0.15", "50%", "50%"),
                      V("0.18", "60%", "60%"), V("0.21", "70%", "70%"), V("0.24", "80%", "80%"), V("0.27", "90%", "90%"), V("0.3", "100%", "100%") },
              "Aclara las zonas en sombra de la imagen.", "Brightens the picture's shaded parts."),
            I("VICTORY_AMBIENT_SPECULAR", "Estimación de reflejos", "Reflection estimate", UnsetOn,
              "Encendida pinta coches verdes o morados.", "On, it paints cars green or purple."),
            I("VICTORY_AMBIENT_AIR", "Tope de niebla", "Fog cap", new[] { V("1.5", "1.5", "1.5"), V("1", "1", "1"), V("2", "2", "2"), V("", "Sin tope", "None") }, null, null),
            I("VICTORY_LEAVE_OUT", "Reubicación de caras y calima", "Face relocation and heat haze",
              new[] { V("02384a60fda6f2d0,731a39171b568298", "Quitados", "Left out"), V("", "Activos (más lento, manchas)", "Run (slower, smears)") }, null, null),
            I("VICTORY_EARLY_DEPTH", "Prueba de profundidad temprana", "Early depth test", OnUnset,
              "Cambiarlo obliga a compilar los shaders otra vez.", "Changing it means making the shaders again."),
            I("VICTORY_WC_NO_BACK", "Saltar copias grandes de vuelta", "Skip big copy-backs", OnUnset, null, null),
            I("VICTORY_SOFT_VIEWS", "Vistas suaves (sin tirones en cortes)", "Soft views (no cut freezes)", new[] { V("copies", "Sí", "On"), V("", "No", "Off") }, null, null),
            I("VICTORY_TEXTURE_NO_WAIT", "Texturas sin esperar", "Texture no wait", OnUnset, null, null),
            I("VICTORY_RELAY", "Relevo (velocidad, triángulos)", "Relay (speed, triangles)", Stages, null, null),
            I("VICTORY_CARD_STEPS", "Pasos en la gráfica", "Card steps", Stages, null, null),
            I("VICTORY_INDIRECT_BATCH", "Lotes indirectos", "Indirect batch", Stages, null, null),
            I("VICTORY_CARD_BUFFERS_MIN_KB", "Comparar en la gráfica desde (KB)", "Card compares from (KB)", new[] { V("64", "64", "64"), V("1024", "1024", "1024") }, null, null),
            I("VICTORY_PORT_CONSTANTS", "Heap de constantes en sitio", "Constants heap in place", UnsetOn, null, null),
        };

        /// MFG Unlocker (someone else's mod: DLSS frame generation on RTX 20 and 30), only offered there.
        public static readonly F1Item Mfg = new F1Item
        {
            Var = "VICTORY_MFG_UNLOCKER", Es = "MFG Unlocker (mod, RTX 20/30)", En = "MFG Unlocker (mod, RTX 20/30)", Values = UnsetOn,
            NoteEs = "Un mod que no es nuestro ni de NVIDIA: frame gen de DLSS en RTX 20 y 30. Se descarga de su GitHub en el siguiente inicio. Si el juego falla, apágalo.",
            NoteEn = "A mod, not ours nor NVIDIA's: DLSS frame generation on RTX 20 and 30. Downloaded from its GitHub at the next start. If the game fails, turn it off.",
            Only = hw => hw.IsNvidia && (hw.RtxSeries == 20 || hw.RtxSeries == 30),
        };

        /// Placed textures freed when the game lets their memory go (crates\victory-gpu\src\resource.rs
        /// forget_on): automatic is on for cards of 8 GB or less, off on larger ones.
        public static readonly F1Item FreeTextures = new F1Item
        {
            Var = "VICTORY_FORGET_PLACED", Es = "Liberar texturas viejas", En = "Free old textures", OwnRow = true,
            Values = new[] { V("", "Automático", "Automatic"), V("1", "Sí", "On"), V("0", "No", "Off") },
            NoteEs = "Devuelve la memoria de vídeo de texturas que el juego ya no usa.",
            NoteEn = "Gives back the video memory of textures the game no longer uses.",
            Explain = new[] {
                V("", "Automático: encendido si la memoria de vídeo del juego es de 8 GB o menos (ayuda a que la memoria de vídeo no se llene y a que DLSS y el frame gen no se apaguen); apagado con más memoria, que no lo necesita.",
                      "Automatic: on when the game has 8 GB of video memory or less (helps keep video memory from filling up and DLSS and frame gen from turning off); off with more memory, which does not need it."),
                V("1", "Encendido: libera la memoria de vídeo de texturas que ya no se usan. Recomendado si tu gráfica se queda sin memoria o los FPS caen al rato de jugar.",
                       "On: frees the video memory of textures no longer used. Recommended if your card runs out of memory or the FPS drop after a while."),
                V("0", "Apagado: no se libera la memoria de vídeo de las texturas que el juego ya no usa. En gráficas de 8 GB puede llenarse y apagar DLSS y el frame gen.",
                       "Off: the video memory of textures the game no longer uses is not freed. On 8 GB cards it can fill up and turn DLSS and frame gen off."),
            },
        };

        /// VIctory-NVIDIA 9bba2a20 (VICTORY_WAVE_WIDE_FALLBACK): light and shadows of 77 shaders,
        /// on by default; in the shader cache's key, so a change makes the shaders again.
        public static readonly F1Item FullLight = new F1Item
        {
            Var = "VICTORY_WAVE_WIDE_FALLBACK", Es = "Luz y sombras completas (77 shaders)", En = "Full light and shadows (77 shaders)", OwnRow = true, Shaders = true,
            Values = new[] { V("", "Sí", "On"), V("0", "No", "Off") },
            NoteEs = "Cambiarla obliga a compilar los shaders otra vez.",
            NoteEn = "Changing it means making the shaders again.",
            Explain = new[] {
                V("", "Encendida: luz indirecta, sombras, reflejos y partículas de 77 shaders que la gráfica de NVIDIA no podía hacer. Mejor imagen; gasta algo más de gráfica (según VIctory-NVIDIA, de 29 a 23 FPS en su PC).",
                      "On: indirect light, shadows, reflections and particles of 77 shaders NVIDIA cards could not run. Better picture; uses some more of the card (VIctory-NVIDIA measured 29 to 23 FPS on their PC)."),
                V("0", "Apagada: en gráficas NVIDIA esos 77 shaders no se dibujan (menos luz indirecta y sombras). Más FPS si tu gráfica va al límite.",
                       "Off: on NVIDIA cards those 77 shaders are not drawn (less indirect light and shadows). More FPS if your card is maxed out."),
            },
        };

        public static IEnumerable<F1Item> Every
        {
            get
            {
                foreach (F1Item i in All) yield return i;
                yield return Mfg;
                yield return FreeTextures;
                yield return FullLight;
            }
        }
    }
}
