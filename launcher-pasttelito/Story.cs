// ItsNotPasttelito VI - how far the story is in a profile's saves: the percentage and the mission's name the
// game itself keeps in each save's header (nothing is worked out here). Only read, never written.
// <data>\7952987A\saves\<user>\<scid>\SARC<nnnn>~<hash>\v<N>\{0,1,manifest}: the highest complete v<N> of a slot
// counts. File "0" begins "ASAV": its time at 0x20 (Unix seconds), the name at 0x28 (UTF-16, 256 bytes), the
// slot at 0x128 and the percentage at 0x158 (a 4-byte float, 0 to 100). Where they are was learned from
// GTA6-Save-to-Anything (github.com/Noamb15/gta6-ps5-to-victory, MIT).
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Ellipse = System.Windows.Shapes.Ellipse;
using ShapePath = System.Windows.Shapes.Path;

namespace Pasttelito
{
    internal sealed class Story
    {
        internal double Percent;
        internal string Mission = "";
        internal DateTime When;      // the save's own time, local
        long stamp;

        /// As the game's load menu shows it: to one decimal first, then to a whole number.
        internal int Shown
        {
            get { return (int)Math.Round(Math.Round(Percent, 1, MidpointRounding.AwayFromZero), MidpointRounding.AwayFromZero); }
        }
        internal string Text { get { return Shown.ToString(CultureInfo.InvariantCulture) + "%"; } }

        static readonly Regex Slot = new Regex("^SARC[0-9]{4}~[0-9A-Fa-f]{16}$", RegexOptions.IgnoreCase);

        /// The newest save's of a data folder; null when there is none that can be read.
        internal static Story Of(string dataDir)
        {
            Story best = null;
            try
            {
                // (Only where the engines look: their one player, this game's configuration.)
                string saves = Path.Combine(dataDir, SharedSettings.Title, "saves"), box = Path.Combine(saves, Player, Scid);
                if (!Directory.Exists(box) || SharedSettings.Linked(saves)) return null;
                foreach (string slot in Directory.GetDirectories(box))
                {
                    if (!Slot.IsMatch(Path.GetFileName(slot))) continue;
                    Story one = null;
                    try { one = Newest(slot); } catch (IOException) { } catch (UnauthorizedAccessException) { }
                    if (one != null && (best == null || one.stamp > best.stamp)) best = one;
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return best;
        }

        /// The one player and the configuration larp, Vodka and VIctory open the saves under (xuser.rs, xgamesave.rs).
        internal const string Player = "0009000000000001", Scid = "00000000-0000-0000-0000-00007952987a";

        /// The version of a save's folder (<Name>~<hash>) the game would open, or null: the newest whose manifest is
        /// whole, names this folder, and whose files are all there. The same rules as larp's xgamesave.rs (current).
        internal static string Current(string slot)
        {
            foreach (string v in Directory.GetDirectories(slot).Where(d => Regex.IsMatch(Path.GetFileName(d), "^v[1-9][0-9]{0,17}$"))
                                          .OrderByDescending(d => long.Parse(Path.GetFileName(d).Substring(1), CultureInfo.InvariantCulture)))
                try { if (Opens(v, Path.GetFileName(slot))) return v; }
                catch (IOException) { }   // (the game writing it: the one before)
            return null;
        }

        static readonly UTF8Encoding Strict = new UTF8Encoding(false, true);

        /// Whether the game would open a story save in that slot: its version in use has the data and the header.
        internal static bool Whole(string slot)
        {
            string v = Slot.IsMatch(Path.GetFileName(slot)) ? Current(slot) : null;
            return v != null && File.Exists(Path.Combine(v, "0")) && File.Exists(Path.Combine(v, "1"));
        }

        static bool Opens(string v, string folder)
        {
            string file = Path.Combine(v, "manifest"), count = Path.Combine(v, "blobs");
            if (!File.Exists(file) || new FileInfo(file).Length > 256 * 1024) return false;
            byte[] m = Bytes(file);
            var names = new System.Collections.Generic.List<string>();
            for (int at = 0; at < m.Length; )
            {
                if (at + 4 > m.Length) return false;
                uint len = BitConverter.ToUInt32(m, at);
                at += 4;
                if (len > m.Length - at) return false;
                try { names.Add(Strict.GetString(m, at, (int)len)); }
                catch (ArgumentException) { return false; }
                at += (int)len;
            }
            if (names.Count < 2) return false;   // (its name, what it is shown as, then its files)
            ulong hash = 0xcbf29ce484222325UL;
            string readable = "";
            foreach (byte b in Encoding.UTF8.GetBytes(names[0]))
            {
                hash = unchecked((hash ^ b) * 0x100000001b3UL);
                char c = (char)b;
                readable += c >= 'A' && c <= 'Z' || c >= 'a' && c <= 'z' || c >= '0' && c <= '9' || c == '-' || c == '_' ? c.ToString() : "%" + b.ToString("X2");
            }
            if (readable.Length > 100) readable = readable.Substring(0, 100);
            if (!folder.Equals(readable + "~" + hash.ToString("x16"), StringComparison.OrdinalIgnoreCase)) return false;
            int files = names.Count - 2;
            if (File.Exists(count))
            {
                byte[] n = new FileInfo(count).Length == 4 ? Bytes(count) : new byte[0];
                if (n.Length != 4 || BitConverter.ToUInt32(n, 0) != files) return false;
            }
            for (int i = 0; i < files; i++) if (!File.Exists(Path.Combine(v, i.ToString(CultureInfo.InvariantCulture)))) return false;
            return true;
        }

        static byte[] Bytes(string file)
        {
            using (var fs = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var to = new MemoryStream()) { fs.CopyTo(to); return to.ToArray(); }
        }

        static Story Newest(string slot)
        {
            string v = Current(slot);
            if (v == null) return null;
            using (var fs = new FileStream(Path.Combine(v, "0"), FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) return Read(fs);
        }

        static Story Read(Stream st)
        {
            var h = new byte[0x15C];
            for (int at = 0; at < h.Length; )
            {
                int got = st.Read(h, at, h.Length - at);
                if (got <= 0) return null;
                at += got;
            }
            if (Encoding.ASCII.GetString(h, 0, 4) != "ASAV" || Encoding.ASCII.GetString(h, 0x128, 4) != "SARC") return null;
            float p = BitConverter.ToSingle(h, 0x158);
            if (float.IsNaN(p) || p < 0 || p > 100) return null;
            var s = new Story { Percent = p, stamp = BitConverter.ToInt64(h, 0x20) };
            string name = Encoding.Unicode.GetString(h, 0x28, 256);
            int end = name.IndexOf('\0');
            if (end >= 0) name = name.Substring(0, end);
            name = new string(name.Where(c => !char.IsControl(c)).ToArray()).Trim();
            // "(Autosave) Building a Life": the mission alone.
            string bare = Regex.Replace(name, @"^\([^()]{1,40}\)\s*", "");
            s.Mission = bare.Length > 0 ? bare : name;
            if (s.stamp > 0 && s.stamp < 4102444800L) s.When = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(s.stamp).ToLocalTime();
            return s;
        }
    }

    // ---- The window's side: the ring of the main screen and of each profile ------------------------------

    public sealed partial class Ui
    {
        int storyAsk;

        /// The main screen's ring: the story of the profile in use. Read off the window's thread; hidden without saves.
        void ShowStory()
        {
            var box = w.FindName("StoryBox") as Border;
            if (box == null) return;
            string data = s.DataDir;
            int ask = ++storyAsk;
            Action<Story> show = st =>
            {
                if (ask != storyAsk) return;   // (the profile changed meanwhile)
                box.Child = st == null ? null : StoryCard(st);
                box.Visibility = st == null ? Visibility.Collapsed : Visibility.Visible;
            };
            if (NoPresence) { show(Story.Of(data)); return; }
            Task.Run(() => Story.Of(data)).ContinueWith(t => w.Dispatcher.BeginInvoke(new Action(() => show(t.IsFaulted ? null : t.Result))));
        }

        /// The ring with "Story" and the mission's name beside it, on one small card (the main screen, the "Save imported" notice).
        Border StoryCard(Story st)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            row.Children.Add(StoryRing(st, 38, 10));
            var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0) };
            words.Children.Add(new TextBlock { Text = L.T("Historia", "Story"), FontSize = 10.5, Foreground = (Brush)w.FindResource("Sub") });
            if (st.Mission.Length > 0)
                words.Children.Add(new TextBlock { Text = st.Mission, FontSize = 12.5, FontWeight = FontWeights.SemiBold, MaxWidth = 190, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 1, 0, 0) });
            row.Children.Add(words);
            return new Border
            {
                Child = row, CornerRadius = new CornerRadius(12), Padding = new Thickness(8, 7, 14, 7), HorizontalAlignment = HorizontalAlignment.Left,
                Background = new SolidColorBrush(Color.FromArgb(0xE0, 0x1A, 0x12, 0x30)), BorderBrush = (Brush)w.FindResource("Line"), BorderThickness = new Thickness(1),
                ToolTip = StoryTip(st)
            };
        }

        static string StoryTip(Story st)
        {
            return L.T("Historia completada: ", "Story completed: ") + st.Text
                 + (st.Mission.Length > 0 ? "\n" + L.T("Misión: ", "Mission: ") + st.Mission : "")
                 + (st.When > DateTime.MinValue ? "\n" + L.T("Guardada: ", "Saved: ") + st.When.ToString(L.T("d 'de' MMMM, HH:mm", "MMMM d, HH:mm"), Culture()) : "");
        }

        /// A ring filled up to the percentage, with the number inside.
        FrameworkElement StoryRing(Story st, double size, double font)
        {
            double line = Math.Round(size / 13), r = (size - line) / 2, c = size / 2;
            var g = new Grid { Width = size, Height = size, Background = Brushes.Transparent };
            g.Children.Add(new Ellipse { StrokeThickness = line, Stroke = new SolidColorBrush(Color.FromArgb(0xC8, 0x3A, 0x2C, 0x5E)), Fill = new SolidColorBrush(Color.FromArgb(0x90, 0x15, 0x0E, 0x26)) });
            var pink = new LinearGradientBrush(Color.FromRgb(0xFF, 0x5F, 0xA2), Color.FromRgb(0xFF, 0x8A, 0x5B), 45);
            double part = Math.Max(0, Math.Min(1, st.Percent / 100));
            if (part >= 0.9995) g.Children.Add(new Ellipse { StrokeThickness = line, Stroke = pink });
            else if (part > 0)
            {
                double a = part * 2 * Math.PI;
                var fig = new PathFigure { StartPoint = new Point(c, c - r), IsClosed = false };
                fig.Segments.Add(new ArcSegment(new Point(c + r * Math.Sin(a), c - r * Math.Cos(a)), new Size(r, r), 0, part > 0.5, SweepDirection.Clockwise, true));
                g.Children.Add(new ShapePath { Data = new PathGeometry(new[] { fig }), Stroke = pink, StrokeThickness = line, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round });
            }
            g.Children.Add(new TextBlock { Text = st.Text, FontSize = font, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center });
            System.Windows.Automation.AutomationProperties.SetName(g, L.T("Historia: ", "Story: ") + st.Text);
            return g;
        }
    }
}
