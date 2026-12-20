// ItsNotPasttelito VI - the search box of Settings. Nothing is listed by hand: when a search begins every section is built, as it would be
// shown, and parted into its settings. The results are those settings themselves, with their controls, under the name of their section.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Pasttelito
{
    /// A setting as its section shows it: its title, its controls and the notes under them.
    internal sealed class SettingBlock
    {
        internal string[] Place;
        internal UIElement Heading;
        internal string Group = "", Title = "", More = "";
        internal readonly List<UIElement> Parts = new List<UIElement>();
        string title, group, rest;

        /// What people call the same thing: a word of a row finds the others too.
        static readonly string[][] Same = {
            new[] { "mando", "control", "controller", "gamepad", "pad", "dualsense", "ps5", "playstation" },
            new[] { "vibracion", "haptics", "haptica", "rumble" }, new[] { "gatillos", "gatillo", "triggers", "trigger" },
            new[] { "teclas", "tecla", "teclado", "keyboard", "keys", "key", "atajos", "bindings" }, new[] { "raton", "mouse", "puntero" },
            new[] { "fps", "cuadros", "fotogramas", "frames" }, new[] { "framegen", "mfg", "generacion", "generation" },
            new[] { "vram", "memoria", "memory" }, new[] { "graficos", "grafica", "graphics", "calidad", "quality" },
            new[] { "pantalla", "screen", "display", "monitor" }, new[] { "ventana", "window", "borderless" }, new[] { "resolucion", "resolution" },
            new[] { "idioma", "lenguaje", "language" }, new[] { "texturas", "textura", "textures", "texture" }, new[] { "sombras", "shadows", "shadow" },
            new[] { "shaders", "shader", "compilar", "cache" }, new[] { "partidas", "partida", "saves", "guardado", "save" }, new[] { "copia", "copias", "backup", "respaldo" },
            new[] { "actualizar", "actualizacion", "actualizaciones", "update", "updates" }, new[] { "carpeta", "carpetas", "folder", "ruta", "path" },
            new[] { "perfil", "perfiles", "jugador", "profile", "cuenta" }, new[] { "clima", "tiempo", "lluvia", "weather", "rain" },
            new[] { "intro", "video", "introduccion" }, new[] { "brillo", "gamma", "hdr", "brightness" }, new[] { "trucos", "cheats", "trainer", "menu" },
            new[] { "borrar", "restablecer", "reset", "quitar", "eliminar" }, new[] { "volante", "wheel" }, new[] { "tirones", "stutter" },
            new[] { "fov", "camara", "camera" }, new[] { "coche", "coches", "auto", "vehiculo", "cars", "car" } };

        internal static string Plain(string text)
        {
            var b = new StringBuilder();
            foreach (char c in (text ?? "").Normalize(NormalizationForm.FormD))
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) b.Append(char.ToLowerInvariant(c));
            return b.ToString();
        }

        internal static string[] Words(string query) { return Plain(query).Split(new[] { ' ', ',', '.' }, StringSplitOptions.RemoveEmptyEntries).Distinct().ToArray(); }

        static bool Starts(string text, string word) { return Regex.IsMatch(text, @"(?<![\w])" + Regex.Escape(word)); }

        /// 0: not one of the results. Every word has to be somewhere; best in its title, then its group and section, then its notes and choices.
        internal int Score(string[] words)
        {
            if (title == null) { title = Plain(Title); group = Plain(Group + " " + Place[2]); rest = Plain(More); }
            int score = 0;
            foreach (string word in words)
            {
                int best = Rate(word);
                if (word.Length >= 3)
                    foreach (string[] row in Same.Where(r => r.Any(x => x == word || word.Length >= 4 && x.StartsWith(word, StringComparison.Ordinal))))
                        foreach (string other in row) best = Math.Max(best, Rate(other) * 2 / 3);
                if (best == 0) return 0;
                score += best;
            }
            if (title == string.Join(" ", words)) score += 60;
            return score;
        }

        int Rate(string word)
        {
            if (title.StartsWith(word, StringComparison.Ordinal)) return 60;
            if (Starts(title, word)) return 50;
            if (word.Length >= 3 && title.Contains(word)) return 36;
            if (Starts(group, word)) return 24;
            if (Starts(rest, word)) return 15;
            return word.Length >= 4 && rest.Contains(word) ? 9 : 0;
        }
    }

    public sealed partial class Ui
    {
        TextBox settingsSearch;
        TextBlock settingsSearchHint;
        Button settingsSearchClear;
        List<SettingBlock> settingsIndex;
        bool indexing;
        DispatcherTimer searchWait;

        bool Searching { get { return !indexing && settingsSearch != null && settingsSearch.Text.Trim().Length > 0; } }

        void InitSearch()
        {
            settingsSearch = (TextBox)w.FindName("SettingsSearch");
            // The same setting may be in two sections: changed in one, the results are shown again with what is set now.
            RoutedEventHandler changed = (o, e) => { if (Searching && !indexing && (e.OriginalSource is CheckBox || e.RoutedEvent == System.Windows.Controls.Primitives.ToggleButton.CheckedEvent)) BuildSettingsLater(); };
            settingsBody.AddHandler(System.Windows.Controls.Primitives.ToggleButton.CheckedEvent, changed);
            settingsBody.AddHandler(System.Windows.Controls.Primitives.ToggleButton.UncheckedEvent, changed);
            settingsSearchHint = (TextBlock)w.FindName("SettingsSearchHint");
            settingsSearchClear = (Button)w.FindName("SettingsSearchClear");
            DispatcherTimer wait = searchWait = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(140) };
            wait.Tick += (o, e) =>
            {
                wait.Stop();
                if (overlaySettings.Visibility != Visibility.Visible) return;
                // (What was built for this search is kept while it is typed.)
                if (Searching && settingsIndex != null) SearchResults(); else BuildSettings();
                settingsScroll.ScrollToTop();
            };
            settingsSearch.TextChanged += (o, e) =>
            {
                bool any = settingsSearch.Text.Length > 0;
                settingsSearchHint.Visibility = any ? Visibility.Collapsed : Visibility.Visible;
                settingsSearchClear.Visibility = any ? Visibility.Visible : Visibility.Collapsed;
                if (!any) settingsIndex = null;   // (made anew by the next search)
                wait.Stop();
                wait.Start();
            };
            settingsSearch.PreviewKeyDown += (o, e) =>
            {
                if (e.Key == Key.Escape && settingsSearch.Text.Length > 0) { settingsSearch.Clear(); e.Handled = true; }
            };
            settingsSearchClear.Click += (o, e) => { settingsSearch.Clear(); settingsSearch.Focus(); };
            overlaySettings.PreviewKeyDown += (o, e) =>
            {
                if (e.Key != Key.F || Keyboard.Modifiers != ModifierKeys.Control || overlayDialog.Visibility == Visibility.Visible) return;
                settingsSearch.Focus();
                settingsSearch.SelectAll();
                e.Handled = true;
            };
        }

        void SearchTexts()
        {
            if (settingsSearch == null) return;
            settingsSearchHint.Text = L.T("Buscar ajuste", "Find a setting");
            settingsSearch.ToolTip = L.T("Buscar ajuste (Ctrl+F)", "Find a setting (Ctrl+F)");
            System.Windows.Automation.AutomationProperties.SetName(settingsSearch, settingsSearchHint.Text);
            settingsIndex = null;
        }

        /// Without building anything: the section asked for follows.
        void EndSearch()
        {
            if (settingsSearch == null) return;
            settingsSearch.Clear();
            searchWait.Stop();
            settingsIndex = null;
        }

        /// The sections as the menu on the left has them now: id, page inside of it, name, icon, what it has.
        List<string[]> SearchPlaces()
        {
            var places = new List<string[]>();
            foreach (string[] t in SettingsTabs.Where(t => t[0] != "#" && TabShown(t[0])))
            {
                string name = L.T(t[1], t[2]);
                if (t[0] == "vodka") foreach (string[] page in VodkaPages) places.Add(new[] { t[0], page[0], name + "  ›  " + L.T(page[1], page[2]), t[3] });
                else places.Add(new[] { t[0], null, name, t[3] });
            }
            return places;
        }

        static bool TabShown(string id) { return id != "vodka" || Engines.Active.Key == "vodka"; }

        void ShowPlace(string[] place)
        {
            EndSearch();
            settingsTab = place[0];
            if (place[1] != null) vodkaPage = place[1];
            BuildSettings();
            settingsScroll.ScrollToTop();
        }

        void IndexSettings()
        {
            string tab = settingsTab, page = vodkaPage;
            bool expanded = vodkaExpanded;
            vodkaExpanded = true;
            var all = new List<SettingBlock>();
            indexing = true;
            try
            {
                foreach (string[] place in SearchPlaces())
                {
                    settingsTab = place[0];
                    if (place[1] != null) vodkaPage = place[1];
                    try { BuildSettings(); }
                    catch (Exception e) { AppLog.Write("Search: " + place[0] + ": " + e.Message); continue; }
                    List<UIElement> parts = settingsBody.Children.Cast<UIElement>().ToList();
                    settingsBody.Children.Clear();
                    Part(parts, place, all);
                }
            }
            finally
            {
                indexing = false;
                settingsTab = tab;
                vodkaPage = page;
                vodkaExpanded = expanded;
                settingsBody.Children.Clear();
            }
            settingsIndex = all;
        }

        /// One section into its settings: a title with what follows it, a switch, or a card. A heading is kept for those under it.
        void Part(List<UIElement> parts, string[] place, List<SettingBlock> all)
        {
            UIElement heading = null;
            string group = "";
            SettingBlock block = null;
            foreach (UIElement part in parts)
            {
                var text = part as TextBlock;
                bool label = text != null && text.Style == w.FindResource("Label");
                if (text != null && (text.Style == w.FindResource("H2") || label && text.Text == text.Text.ToUpperInvariant()))
                {
                    heading = part;
                    group = text.Text;
                    block = null;
                    continue;
                }
                if (block == null || label || text != null && block.Parts[block.Parts.Count - 1] is Border || !(text != null || part is WrapPanel || part is TextBox))
                    all.Add(block = new SettingBlock { Place = place, Heading = heading, Group = group });
                block.Parts.Add(part);
                if (text != null && !label && block.Parts.Count == 1) continue;   // (a loose note: it goes with its heading)
                // (The same choice may be in two sections, shown together here.)
                foreach (RadioButton choice in Within<RadioButton>(part)) if (!string.IsNullOrEmpty(choice.GroupName)) choice.GroupName += "@" + place[0] + place[1];
                var card = part as Border;
                if (card != null && card.Tag is string) block.More += " " + card.Tag;   // (what a menu of choices has, made when it opens)
                foreach (TextBlock t in Within<TextBlock>(part))
                {
                    if (t.FontFamily.Source.Contains("MDL2")) continue;
                    if (t.FontSize >= 13.5 && t.FontWeight.ToOpenTypeWeight() >= 600) block.Title += (block.Title.Length == 0 ? "" : " ") + t.Text;
                    else block.More += " " + t.Text;
                }
                foreach (ContentControl c in Within<ContentControl>(part)) if (c.Content is string) block.More += " " + c.Content;
                foreach (ComboBox list in Within<ComboBox>(part))
                    foreach (object item in list.Items) { var one = item as ContentControl; block.More += " " + (one == null ? item : one.Content); }
            }
        }

        static IEnumerable<T> Within<T>(DependencyObject node) where T : DependencyObject
        {
            var me = node as T;
            if (me != null) yield return me;
            foreach (object child in LogicalTreeHelper.GetChildren(node))
            {
                var inside = child as DependencyObject;
                if (inside != null) foreach (T found in Within<T>(inside)) yield return found;
            }
        }

        void SearchResults()
        {
            string query = settingsSearch.Text.Trim();
            string[] words = SettingBlock.Words(query);
            settingsBody.Children.Clear();
            foreach (var old in settingsIndex) { var had = LogicalTreeHelper.GetParent(old.Heading ?? old.Parts[0]) as Panel; if (had != null) had.Children.Clear(); }
            settingsPage.Text = L.T("Resultados", "Results");
            var scored = settingsIndex.Where(b => b.Title.Length + b.Group.Length > 0).Select(b => new { b, score = b.Score(words) }).Where(x => x.score > 0).ToList();
            // With settings named so, those that only mention it are left out.
            int least = scored.Count == 0 ? 0 : scored.Count(x => x.score >= 30 * words.Length) >= 3 ? 24 * words.Length : scored.Max(x => x.score) / 4;
            scored = scored.Where(x => x.score >= least).ToList();
            settingsPageSub.Text = scored.Count == 0 ? string.Format(L.T("No hay ningún ajuste con «{0}»", "No setting for “{0}”"), query)
                : string.Format(scored.Count == 1 ? L.T("1 ajuste con «{0}»", "1 setting for “{0}”") : L.T("{1} ajustes con «{0}»", "{1} settings for “{0}”"), query, scored.Count);
            if (scored.Count == 0)
            {
                Note(L.T("Prueba con otra palabra, como fps, mando, texturas, idioma o shaders.", "Try another word, such as fps, controller, textures, language or shaders."), null);
                return;
            }
            bool first = true;
            foreach (var section in scored.GroupBy(x => x.b.Place).OrderByDescending(g => g.Max(x => x.score)))
            {
                settingsBody.Children.Add(PlaceHeading(section.Key, first));
                first = false;
                UIElement heading = null;
                foreach (var x in section)   // (in the order the section has them)
                {
                    if (x.b.Heading != null && x.b.Heading != heading)
                    {
                        // (Right under the name of the section its own space is enough.)
                        bool top = heading == null;
                        settingsBody.Children.Add(heading = x.b.Heading);
                        var title = (TextBlock)heading;
                        if (title.Tag == null) title.Tag = title.Margin.Top;
                        title.Margin = new Thickness(0, top ? 0 : (double)title.Tag, 0, title.Margin.Bottom);
                    }
                    foreach (UIElement part in x.b.Parts) settingsBody.Children.Add(part);
                }
            }
        }

        /// The name of a section over its settings, with the way to it.
        FrameworkElement PlaceHeading(string[] place, bool first)
        {
            var row = new DockPanel { Margin = new Thickness(0, first ? 0 : 34, 0, 0), LastChildFill = false };
            row.Children.Add(new TextBlock { Text = place[3], FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"), FontSize = 17, VerticalAlignment = VerticalAlignment.Center,
                                             Foreground = (Brush)w.FindResource("Muted"), Margin = new Thickness(0, 1, 11, 0) });
            row.Children.Add(new TextBlock { Text = place[2], FontSize = 18, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center });
            var open = new Button { Content = L.T("Ver sección  ›", "Open section  ›"), FontSize = 12.5, Foreground = (Brush)w.FindResource("Muted"), Cursor = Cursors.Hand,
                                    Background = Brushes.Transparent, BorderThickness = new Thickness(0), Padding = new Thickness(8, 4, 0, 4), VerticalAlignment = VerticalAlignment.Center };
            open.Template = (ControlTemplate)w.FindResource("PlainLink");
            open.Click += (o, e) => ShowPlace(place);
            System.Windows.Automation.AutomationProperties.SetName(open, L.T("Ir a ", "Go to ") + place[2]);
            DockPanel.SetDock(open, Dock.Right);
            row.Children.Add(open);
            return new Border { Child = row, BorderBrush = (Brush)w.FindResource("Line"), BorderThickness = new Thickness(0, 0, 0, 1), Padding = new Thickness(0, 0, 0, 10), Margin = new Thickness(0, 0, 0, 14) };
        }
    }
}
