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
            I("VICTORY_IME_ENGLISH", "Teclado en inglés", "English keyboard", UnsetOn, null, null),
            I("VICTORY_DLSS_PRESET", "Modelo de DLSS", "DLSS model", new[] { V("", "Por defecto", "Default"), V("k", "K", "K"), V("j", "J", "J"), V("m", "M", "M"), V("l", "L", "L") }, null, null),
            I("VICTORY_AMBIENT", "Estimación de luz", "Light estimate", new[] { V("0.8", "0.8", "0.8"), V("1", "1", "1"), V("0.5", "0.5", "0.5"), V("", "No", "Off") },
              "La luz que sustituye al ray tracing de la consola.", "The light that stands in for the console's ray tracing."),
            I("VICTORY_AMBIENT_SPECULAR", "Estimación de reflejos", "Reflection estimate", OnUnset, null, null),
            I("VICTORY_AMBIENT_AIR", "Tope de niebla", "Fog cap", new[] { V("1.5", "1.5", "1.5"), V("1", "1", "1"), V("2", "2", "2"), V("", "Sin tope", "None") }, null, null),
            I("VICTORY_LEAVE_OUT", "Calima y desfragmentar calcomanías", "Heat haze and decal defrag",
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

        public static IEnumerable<F1Item> Every
        {
            get
            {
                foreach (F1Item i in All) yield return i;
                yield return Mfg;
            }
        }
    }
}
