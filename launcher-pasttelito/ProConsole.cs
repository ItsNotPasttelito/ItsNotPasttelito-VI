// ItsNotPasttelito VI - "PS5 Pro", as Vodka 0.8's own launcher has it (launcher/src/graphics-presets.ts, GPL-3.0, after recompdev/tequila
// and larp-more-better): the game's Series X with its graphics settings raised, written in the engine's F10 settings. Not another game.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Pasttelito
{
    internal static class ProConsole
    {
        const string Detail = "bvh_quality=ultra;rt_directional_shadows=low;rt_lod_light_shadows=on;rt_dynamic_shadows=on;global_illumination_quality=high;"
            + "reflection_quality=high;mirror_quality=high;directional_shadow_quality=high;local_shadow_quality=high;shadow_soft_shadows=high;"
            + "directional_screen_space_shadow_quality=2;lighting_quality=high;particle_quality=high;subsurface_scatter_quality=high;tessellation=high;"
            + "texture_quality=high;volumetrics_quality=medium;water_quality=high;async_compute_enabled=on;damage_models_enabled=on;decal_quality=high;"
            + "decoration_resolution_shift=0;deepsurface_quality=high;fur_display_quality=high;hair_gpu_memory_budget=high;hair_simulation_quality=high;"
            + "texture_streaming_quality=medium;ped_max_texture_quality=high;ped_prop_max_texture_quality=high;pom_quality=high;"
            + "shadow_alpha_shadow_quality=high;shadow_alpha_tinted_shadows=on;shadow_grass_shadows=high;shadow_long_shadows=on;shadow_particle_shadows=on;"
            + "tree_tessellation_enabled=off;vehicle_max_texture_quality=ultra;vehicle_hd_count=2;volumetrics_lighting_quality=medium;"
            + "volumetrics_raymarch_resolution_unclamped=on;water_lighting_quality=high;water_simulation_quality=high;water_surface_wave_sim_quality=high;"
            + "weapon_max_texture_quality=medium;map_msaa=on;vrs_enabled=on;timecycle_quality=medium";
        const string Nvidia = ";ray_reconstruction=on;reflex=boost";

        static Dictionary<string, string> Parse(string text)
        {
            return text.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Split('=')).Where(x => x.Length == 2)
                       .GroupBy(x => x[0]).ToDictionary(g => g.Key, g => g.Last()[1]);
        }

        /// Vodka 0.8 or newer (an earlier one has not been tried with it by its authors).
        internal static bool Offered { get { return Engines.Active == Engines.Vodka && Engines.Compare(Engines.TagOf(LarpVersions.Active), "v0.8.0") >= 0; } }

        static string Before { get { return "ProBefore." + Profiles.Active; } }


        /// Chosen here for this profile (what each setting had is kept), with Series X and most of its settings still on.
        internal static bool On(Settings s)
        {
            if (s.Console != "series-x" || !Offered || !s.Has(Before)) return false;
            try
            {
                return On(s, Components.Read(NeuralRendering.F10()));
            }
            catch (Exception) { return false; }
        }

        internal static bool On(Settings s, Dictionary<string,string> now)
        {
            if (s.Console != "series-x" || !s.Has(Before) || !Offered) return false;
            var all = Parse(Detail);
            string v;
            return all.Count(kv => now.TryGetValue(kv.Key, out v) && v == kv.Value) > all.Count / 2;
        }

        internal static string Name(Settings s) { return s.Console != "series-x" ? "Series S" : On(s) ? "PS5 Pro" : "Series X"; }

        internal static string Title(int profile)
        {
            return Path.Combine(profile == 0 ? Profiles.Data : Path.Combine(Profiles.DirectoryFor(profile), "data"), SharedSettings.Title);
        }

        internal static string FileNow(int profile) { return Engines.F10In(Title(profile), "vodka"); }

        internal static void Inherit(Settings copy, int id)
        {
            string active = Engines.Active.Key;
            foreach (string engine in new[] { active, "vodka" }.Distinct())
            {
                string source = NeuralRendering.F10(Profiles.Active, engine);
                // (Not the ones live there when they are another engine's.)
                if (source == null || source != Engines.F10In(Title(Profiles.Active), engine)) continue;
                Directory.CreateDirectory(Title(id));
                File.Copy(source, Engines.F10In(Title(id), engine));
            }
            if (copy.Has(Before)) copy.Set("ProBefore." + id, copy.Get(Before, ""));
        }

        internal static void Pick(Settings s, string console, Hardware hw)
        {
            if (console == "ps5-pro" && !Offered)
                throw new InvalidOperationException(L.T("PS5 Pro necesita Vodka 0.8 o más nuevo.", "PS5 Pro needs Vodka 0.8 or newer."));
            if (Engines.Active != Engines.Vodka) { s.Console = console; return; }
            Apply(s, s.Copy(), console, hw, null);
        }

        // Stage all files before replacing any. Keep the actual originals until settings.ini commits too.
        internal static void Apply(Settings s, Settings next, string console, Hardware hw,
            Func<int, Dictionary<string,string>, Dictionary<string,string>> changes)
        {
            if (Game.AnyGameRunning()) throw new IOException(L.T("Cierra el juego primero.", "Close the game first."));
            var files = new List<Edit>();
            bool pro = console == "ps5-pro";
            if (console != null) next.Console = pro ? "series-x" : console;
            try
            {
                if (changes != null || pro || (console != null && s.Keys.Any(k => k.StartsWith("ProBefore."))))
                foreach (int id in Profiles.Active == 0 ? new[] { 0 } : Enumerable.Range(1, 5).Where(i =>
                    i == Profiles.Active || File.Exists(Path.Combine(Profiles.DirectoryFor(i), "profile.ini"))))
                {
                    string backup = "ProBefore." + id;
                    string from = NeuralRendering.F10(id, "vodka"), file = FileNow(id);
                    var now = Components.Read(from);
                    var values = new Dictionary<string,string>();
                    var old = Parse(s.Get(backup, ""));
                    string v;
                    if (pro)
                    {
                        values = Parse(Detail + (hw != null && hw.IsNvidiaRtx ? Nvidia : ""));
                        next.Set(backup, string.Join(";", values.Select(kv => kv.Key + "=" +
                            (!now.TryGetValue(kv.Key, out v) ? "default" : v == kv.Value && old.ContainsKey(kv.Key) ? old[kv.Key] : v))));
                    }
                    else if (console != null && old.Count > 0)
                    {
                        foreach (var kv in Parse(Detail + Nvidia))
                            if (old.ContainsKey(kv.Key) && now.TryGetValue(kv.Key, out v) && v == kv.Value) values[kv.Key] = old[kv.Key];
                        next.Remove(backup);
                    }
                    if (changes != null) foreach (var item in changes(id, now)) values[item.Key] = item.Value;
                    if (values.Count == 0) continue;
                    string original = from == null ? "" : File.ReadAllText(from);
                    string result = Rewrite(original, values);
                    if (result == original) continue;
                    LarpVersions.PlainPath(Path.GetDirectoryName(file));
                    if (Directory.Exists(file) || File.Exists(file) && SharedSettings.Linked(file)) throw ModFiles.Conflict(file);
                    Directory.CreateDirectory(Path.GetDirectoryName(file));
                    var edit = new Edit { FileName = file, Temp = file + "." + Guid.NewGuid().ToString("N") };
                    files.Add(edit);
                    File.WriteAllText(edit.Temp, result);
                }
                foreach (Edit edit in files)
                {
                    if (File.Exists(edit.FileName))
                    {
                        edit.Backup = edit.Temp + ".bak";
                        File.Replace(edit.Temp, edit.FileName, edit.Backup);
                    }
                    else File.Move(edit.Temp, edit.FileName);
                    edit.Done = true;
                }
                next.Save(true);
                s.ReplaceValues(next);
            }
            catch (Exception error)
            {
                var errors = new List<Exception> { error };
                foreach (Edit edit in files.Where(e => e.Done).Reverse())
                {
                    try
                    {
                        if (edit.Backup == null) File.Delete(edit.FileName);
                        else File.Replace(edit.Backup, edit.FileName, null);
                    }
                    catch (Exception rollback) { errors.Add(rollback); }
                }
                if (errors.Count > 1) throw new AggregateException(errors);
                throw;
            }
            finally
            {
                foreach (Edit edit in files)
                    try { File.Delete(edit.Temp); } catch (IOException) { }
            }
            foreach (Edit edit in files)
                if (edit.Backup != null) try { File.Delete(edit.Backup); } catch (IOException) { }
        }

        sealed class Edit
        {
            internal string FileName, Temp, Backup;
            internal bool Done;
        }

        static readonly Regex Entry = new Regex(@"^([ \t]*([a-z0-9_]+)[ \t]*=[ \t]*)([^;#\r\n]*?)([ \t]*)([;#][^\r\n]*)?(\r?\n)?\z", RegexOptions.IgnoreCase);
        internal static string Rewrite(string original, Dictionary<string,string> values)
        {
            string newline = original.Contains("\r\n") ? "\r\n" : "\n";
            var lines = Regex.Split(original, @"(?<=\n)").ToList();
            var found = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = lines.Count - 1; i >= 0; --i)
            {
                var m = Entry.Match(lines[i]);
                string value, key = m.Groups[2].Value.ToLowerInvariant();
                if (!m.Success || !values.TryGetValue(key, out value)) continue;
                if (value == "default")
                    lines[i] = m.Groups[5].Success ? m.Groups[5].Value + m.Groups[6].Value : "";
                else if (found.Add(key))
                    lines[i] = m.Groups[1].Value + value + m.Groups[4].Value + m.Groups[5].Value + m.Groups[6].Value;
            }
            string text = string.Concat(lines);
            foreach (var pair in values)
                if (pair.Value != "default" && !found.Contains(pair.Key))
                {
                    if (text.Length != 0 && !text.EndsWith("\n")) text += newline;
                    text += pair.Key + " = " + pair.Value + newline;
                }
            return text;
        }

        /// The console was changed with another profile or engine in use: this profile's settings go back too. Nothing otherwise.
        internal static void Settle(Settings s)
        {
            if (s.Console == "series-x" || Engines.Active != Engines.Vodka || !s.Keys.Any(k => k.StartsWith("ProBefore.")) || Game.AnyGameRunning()) return;
            try { Pick(s, s.Console, null); }
            catch (Exception e) { AppLog.Write("PS5 Pro: " + e.Message); }
        }

        internal static void Forget(Settings s, int profile) { s.Remove("ProBefore." + profile); }

    }

    public sealed partial class Ui
    {
        void PickConsole(string console)
        {
            Action pick = () =>
            {
                try { ProConsole.Pick(s, console, hw); if (Engines.Active != Engines.Vodka) SaveQuietly(); }
                catch (Exception e) { Message(L.T("No se pudo cambiar", "It could not be changed"), e.Message); }
                BuildConsole();
                BuildSettingsLater();
            };
            if (console != "ps5-pro" || ProConsole.On(s) || hw.VramGb <= 0 || hw.VramGb >= 11.5) { pick(); return; }
            Ask(L.T("¿Usar PS5 Pro?", "Use PS5 Pro?"),
                string.Format(L.T("PS5 Pro sube casi todos los gráficos al máximo y pide 12 GB de memoria de vídeo o más. Tu tarjeta tiene {0:0.#} GB: irá más lento y puede dar tirones.\n\nPuedes volver a Series S cuando quieras.",
                                  "PS5 Pro raises almost every graphics setting and asks for 12 GB of video memory or more. Your card has {0:0.#} GB: it will run slower and may stutter.\n\nYou can go back to Series S any time."), hw.VramGb),
                L.T("Usar PS5 Pro", "Use PS5 Pro"), L.T("Cancelar", "Cancel"), pick, () => { BuildConsole(); BuildSettingsLater(); });
        }
    }
}
