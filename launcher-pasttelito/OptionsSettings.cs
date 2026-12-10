// ItsNotPasttelito VI - Settings > Game, by what the larp in use takes (LarpOptions): the launcher's own
// settings that larp does not take show greyed ("not compatible"), and larp's options the launcher has
// no setting of its own for show under "Options of larp X", from larp's own help.
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Pasttelito
{
    public sealed partial class Ui
    {
        static readonly SolidColorBrush Warn = new SolidColorBrush(Color.FromRgb(0xF2, 0xA6, 0x3B));

        /// The settings added from `from` on show greyed and off, with why, when the larp in use does not take them.
        void Gate(bool ok, int from) { Gate(ok, from, false); }

        /// env: a LARP_* variable this larp.exe does not name (the launcher still sets it; larp just takes no notice).
        void Gate(bool ok, int from, bool env)
        {
            if (ok) return;
            if (env)
            {
                for (int i = Math.Max(0, from); i < settingsBody.Children.Count; i++)
                {
                    var g = settingsBody.Children[i] as UIElement;
                    if (g != null) { g.IsEnabled = false; g.Opacity = 0.45; }
                }
                Note(string.Format(L.T("No compatible con larp {0}: esta versión no tiene este ajuste, así que no tiene efecto.", "Not compatible with larp {0}: this version has no such setting, so it has no effect."),
                                   Game.LarpVersion), null).Foreground = Warn;
                return;
            }
            for (int i = Math.Max(0, from); i < settingsBody.Children.Count; i++)
            {
                var e = settingsBody.Children[i] as UIElement;
                if (e == null) continue;
                e.IsEnabled = false;
                e.Opacity = 0.45;
            }
            Note(string.Format(L.T("No compatible con larp {0}: no se usa al jugar con esta versión.", "Not compatible with larp {0}: not used when playing with this version."),
                               Game.LarpVersion), null).Foreground = Warn;
        }

        static string Pretty(string name)
        {
            string t = name.Replace('-', ' ');
            return char.ToUpperInvariant(t[0]) + t.Substring(1);
        }

        void LarpExtraOptions(LarpOptions.Caps caps)
        {
            var extra = caps.Options.Where(o => !LarpOptions.Own.Contains(o.Name)).ToList();
            var stale = s.Keys.Where(k => k.StartsWith("LarpFlag.", StringComparison.Ordinal))
                              .Select(k => k.Substring(9)).Where(n => caps.Known && caps.Get(n) == null).ToList();
            if (!caps.Known)
            {
                Header(string.Format(L.T("Opciones de larp {0}", "Options of larp {0}"), Game.LarpVersion));
                Note(L.T("No se pudieron leer las opciones de esta versión de larp (larp run --help): el launcher pasa sus ajustes como siempre.",
                         "The options of this larp version could not be read (larp run --help): the launcher passes its settings as always."), null);
                return;
            }
            if (extra.Count == 0 && stale.Count == 0) return;
            Header(string.Format(L.T("Opciones de larp {0}", "Options of larp {0}"), Game.LarpVersion));
            Note(L.T("Las lee el launcher de la versión de larp que usas: si una versión nueva añade una opción, aparece aquí sola. La descripción es la de larp (en inglés). Sin tocar, larp usa lo suyo.",
                     "The launcher reads them from the larp version you use: when a new version adds an option, it shows here by itself. The description is larp's own. Untouched, larp uses its own."), null);
            foreach (LarpOptions.Option o in extra)
            {
                string key = "LarpFlag." + o.Name, cur = s.Get(key, "");
                string title = Pretty(o.Name) + "   --" + o.Name;
                string help = o.Help + (o.Default != null ? " (default: " + o.Default + ")" : "");
                LarpOptions.Option opt = o;
                if (o.Value == null)
                {
                    Switch(title, help, cur == "1", v => { if (v) s.Set(key, "1"); else s.Remove(key); SaveQuietly(); });
                }
                else if (o.Choices != null && o.Choices.Length > 0)
                {
                    var choices = new[] { new[] { "", L.T("Lo de larp", "larp's own"), "larp's own" } }
                        .Concat(o.Choices.Select(c => new[] { c, c, c })).ToArray();
                    Choice(title, "lf-" + o.Name, choices, LarpOptions.Valid(o, cur) ? cur : "",
                           v => { if (v.Length == 0) s.Remove(key); else s.Set(key, v); SaveQuietly(); });
                    Note(help, null);
                }
                else
                {
                    var label = new TextBlock { Text = title };
                    label.Style = (Style)w.FindResource("Label");
                    settingsBody.Children.Add(label);
                    var box = new TextBox { Text = cur, Width = 180, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 6),
                                            ToolTip = "<" + o.Value + ">" };
                    box.Style = (Style)w.FindResource("Field");
                    settingsBody.Children.Add(box);
                    TextBlock check = Note(help, null);
                    Action<string> invalid = v =>
                    {
                        check.Text = opt.Value == "MB" ? L.T("Un número entero de MB, como 2000. Vacío: lo de larp.", "A whole number of MB, as 2000. Empty: larp's own.")
                                                       : L.T("Solo letras, números, punto o guion (sin espacios). Vacío: lo de larp.", "Letters, numbers, dot or dash only (no spaces). Empty: larp's own.");
                        check.Text += L.T(" Ahora no se usa.", " Not used now.");
                        check.Foreground = Warn;
                    };
                    if (cur.Length > 0 && !LarpOptions.Valid(o, cur)) invalid(cur);
                    box.TextChanged += (x, e) =>
                    {
                        string v = box.Text.Trim();
                        if (v.Length == 0) { s.Remove(key); check.Text = help; check.ClearValue(TextBlock.ForegroundProperty); }
                        else if (LarpOptions.Valid(opt, v)) { s.Set(key, v); check.Text = help; check.ClearValue(TextBlock.ForegroundProperty); }
                        else
                        {
                            s.Remove(key);
                            invalid(v);
                        }
                        SaveQuietly();
                    };
                }
            }
            foreach (string n in stale)
            {
                string key = "LarpFlag." + n;
                var row = new WrapPanel { Margin = new Thickness(0, 4, 0, 0) };
                var t = new TextBlock { Text = "--" + n + " = " + s.Get(key, ""), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0), Opacity = 0.55 };
                row.Children.Add(t);
                row.Children.Add(SmallButton(L.T("Olvidar", "Forget"), () => { s.Remove(key); SaveQuietly(); BuildSettingsLater(); }));
                settingsBody.Children.Add(row);
                Note(string.Format(L.T("Guardada con otra versión: larp {0} no la tiene, no se usa. Vuelve a usarse con una versión que la tenga.",
                                       "Kept from another version: larp {0} does not have it, it is not used. It is used again with a version that has it."), Game.LarpVersion), null).Foreground = Warn;
            }
        }
    }
}
