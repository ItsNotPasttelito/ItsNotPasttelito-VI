// ItsNotPasttelito VI - "Folders and help": the larp versions on this PC (included, downloaded, custom), the one
// in use marked, each with its folder. Only shows and opens folders: installing, switching and removing stay in
// Settings > larp versions.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Pasttelito
{
    public sealed partial class Ui
    {
        void VersionsOnPc()
        {
            Header(L.T("Versiones de larp en este PC", "larp versions on this PC"));
            List<string> ids;
            try { ids = LarpVersions.Local().ToList(); }
            catch (Exception) { ids = new List<string> { "bundled" }; }
            string active = LarpVersions.Active;
            foreach (string id in ids.OrderBy(x => x == active ? 0 : x == "bundled" ? 1 : 2))
            {
                string dir = LarpVersions.PathFor(id), ver = "";
                bool there = false;
                try { there = LarpVersions.HasExe(dir); ver = there ? Game.LarpVersionIn(dir) : ""; } catch (Exception) { }
                var card = new Border
                {
                    CornerRadius = new CornerRadius(12), Padding = new Thickness(16, 12, 16, 12), Margin = new Thickness(0, 0, 0, 8),
                    Background = new SolidColorBrush(Color.FromArgb(id == active ? (byte)0x2E : (byte)0x1A, 0xFF, 0xFF, 0xFF)),
                    BorderBrush = id == active ? (Brush)w.FindResource("Accent") : (Brush)w.FindResource("Line"), BorderThickness = new Thickness(1),
                };
                var g = new Grid();
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var left = new StackPanel();
                var title = new WrapPanel();
                title.Children.Add(new TextBlock { Text = ver.Length > 0 ? "larp " + ver : L.T("larp (versión desconocida)", "larp (unknown version)"), FontSize = 15, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) });
                var badges = new List<Border>();
                if (id == active) badges.Add(Badge(L.T("En uso", "In use"), Green));
                badges.Add(id == "bundled" ? Badge(L.T("Incluida", "Included"), Blue)
                         : id.StartsWith("dl:") ? Badge(L.T("Descargada", "Downloaded"), Violet) : Badge(L.T("Personalizada", "Custom"), Orange));
                Border platform = Platform(id == "bundled" ? "nvidia" : id.StartsWith("dl:") ? (id.EndsWith("-amd") ? "amd" : "nvidia") : "");
                if (platform != null) badges.Add(platform);
                if (!there) badges.Add(Badge(id == active ? L.T("No encontrada: se usará la incluida", "Not found: the included one will be used") : L.T("No encontrada", "Not found"), Orange));
                foreach (Border b in badges) { b.Margin = new Thickness(0, 0, 6, 0); b.VerticalAlignment = VerticalAlignment.Center; title.Children.Add(b); }
                left.Children.Add(title);
                left.Children.Add(new TextBlock { Text = string.IsNullOrEmpty(dir) ? "-" : dir, FontSize = 12, Foreground = (Brush)w.FindResource("Muted"),
                                                  TextTrimming = TextTrimming.CharacterEllipsis, ToolTip = dir, Margin = new Thickness(0, 4, 12, 0) });
                g.Children.Add(left);
                if (there)
                {
                    string open = dir;
                    var b = SmallButton(L.T("Abrir carpeta", "Open folder"), () => OpenFolder(open));
                    b.VerticalAlignment = VerticalAlignment.Center;
                    Grid.SetColumn(b, 1);
                    g.Children.Add(b);
                }
                card.Child = g;
                settingsBody.Children.Add(card);
            }
            var more = new WrapPanel { Margin = new Thickness(0, 2, 0, 6) };
            more.Children.Add(SmallButton(L.T("Gestionar versiones…", "Manage versions…"), () => OpenSettings("larp")));
            settingsBody.Children.Add(more);
        }
    }
}
