// ItsNotPasttelito VI - Settings > Components, and the question when something turned on in F10 needs a download.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Pasttelito
{
    public sealed partial class Ui
    {
        readonly HashSet<string> componentsAsked = new HashSet<string>();

        /// What was turned on in F10 and needs a download, asked for before playing and after the game closes (as DLSS 5).
        void CheckComponents(Action then)
        {
            List<Component> missing;
            string skipped = s.Get("ComponentsSkip", "");
            if (Engines.Active != Engines.Vodka || !VersionIdle()) { then(); return; }
            try
            {
                missing = Components.Missing(Components.Read(NeuralRendering.F10()), hw, Components.Int8(s, hw), Path.Combine(Game.LarpDir, "bin"));
                // (Turned off in F10 since: it is asked again when it is back on.)
                missing.RemoveAll(c => c.Id == "mfg" && (!Components.UseMfg(s) || File.Exists(s.Get("Vk.mfgUnlocker", ""))));
                string still = string.Join(",", skipped.Split(',').Where(x => missing.Any(c => c.Id == x)));
                if (still != skipped) { s.Set("ComponentsSkip", still); skipped = still; SaveQuietly(); }
            }
            catch (Exception e) { AppLog.Write("Components: " + e.Message); then(); return; }
            componentsAsked.RemoveWhere(x => x.StartsWith(Profiles.Active + ":") && !missing.Any(c => x == Profiles.Active + ":" + c.Id));
            missing.RemoveAll(c => skipped.Split(',').Contains(c.Id) || componentsAsked.Contains(Profiles.Active + ":" + c.Id));
            if (missing.Count == 0) { then(); return; }
            foreach (Component c in missing) componentsAsked.Add(Profiles.Active + ":" + c.Id);
            Ask(L.T("Falta descargar algo para lo que activaste", "Something you turned on needs a download"),
                L.T("Lo que activaste necesita:\n\n", "What you turned on needs:\n\n")
                + string.Join("\n", missing.Select(c => "• " + c.Name + " (" + SizeOf(c) + ", " + c.From + "): " + L.T(c.Es, c.En)))
                + L.T("\n\nEl launcher lo descarga, comprueba su SHA-256 y lo deja listo.", "\n\nThe launcher downloads it, checks its SHA-256 and gets it ready."),
                L.T("Descargar", "Download"), L.T("Ahora no", "Not now"),
                () => InstallComponents(missing, then),
                () =>
                {
                    if (dialogCheck.IsChecked == true) { s.Set("ComponentsSkip", string.Join(",", skipped.Split(',').Concat(missing.Select(c => c.Id)).Where(x => x.Length > 0))); SaveQuietly(); }
                    then();
                });
            dialogCheck.Content = L.T("No volver a preguntar hasta que lo reactive en F10", "Don't ask again until I turn it back on in F10");
            dialogCheck.Visibility = Visibility.Visible;
        }

        static string SizeOf(Component c) { return c.Mb < 1 ? L.T("menos de 1 MB", "under 1 MB") : c.Mb.ToString("0") + " MB"; }

        async void InstallComponents(List<Component> list, Action then)
        {
            if (!CanChangeVersion()) return;
            nrInstalling = versionBusy = true;
            var stop = larpStop = new CancellationTokenSource();
            Visibility settings = overlaySettings.Visibility;
            ShowProgress(L.T("Componentes opcionales", "Optional components"), list[0].Name, L.T("Se comprueba el SHA-256 de cada archivo.", "Each file is checked against its SHA-256."), 0);
            Exception error = null;
            bool cancelled = false;
            try
            {
                await Task.Run(() =>
                {
                    for (int i = 0; i < list.Count; i++)
                    {
                        int at = i, last = -1;
                        Component c = list[i];
                        w.Dispatcher.BeginInvoke(new Action(() => { if (larpStop == stop) compilePhase.Text = string.Format(L.T("Descargando {0}…", "Downloading {0}…"), c.Name); }));
                        c.Install(stop.Token, n =>
                        {
                            int all = Math.Min(99, (at * 100 + Math.Min(100, n)) / list.Count);
                            if (all == last) return;
                            last = all;
                            w.Dispatcher.BeginInvoke(new Action(() => { if (larpStop == stop) SetProgress(all); }));
                        });
                    }
                });
            }
            catch (Exception e) { if (!stop.IsCancellationRequested) { error = e; AppLog.Write("Components: " + e.Message); } }
            finally
            {
                cancelled = stop.IsCancellationRequested;
                nrInstalling = versionBusy = false;
                larpStop = null;
                stop.Dispose();
                HideProgress();
                overlaySettings.Visibility = settings;
            }
            if (nrClosing) { w.Close(); return; }
            BuildSettingsLater();
            Action next = then ?? (() => { });
            // (Not declined: it is offered again the next time.)
            if (error != null) foreach (Component c in list.Where(x => !x.Ready)) componentsAsked.Remove(Profiles.Active + ":" + c.Id);
            if (error != null)
                Message(L.T("No se pudo descargar", "It could not be downloaded"), error.Message + L.T("\n\nPuedes jugar igual, sin esa opción.", "\n\nYou can still play, without that option."), next);
            else if (then == null && !cancelled)
                Message(L.T("Listo", "Ready"), string.Join(", ", list.Select(c => c.Name)) + L.T(".\n\nSe usa la próxima vez que juegues con Vodka. Las opciones están en F10.", ".\n\nIt is used the next time you play with Vodka. The options are in F10."));
            else next();
        }

        void ComponentsTab()
        {
            bool idle = VersionIdle(), vodka = Engines.Active == Engines.Vodka;
            Note(L.T("Descargas opcionales de Vodka. Si activas en F10 algo que falta, el launcher también te ofrece descargarlo.",
                     "Vodka's optional downloads. If you turn on something missing in F10, the launcher also offers to download it."), null);
            if (!vodka) Note(L.T("Ahora usas otro motor. Lo que instales aquí solo lo usa Vodka.", "You are using another engine now. Only Vodka uses what you install here."), null).Foreground = new SolidColorBrush(Orange);
            var suited = Components.All.Where(c => c.Suits(hw)).ToList();
            var wanted = suited.Where(c => !c.Ready && c.Id != "int8").ToList();
            if (wanted.Count > 1)
                settingsBody.Children.Add(new WrapPanel { Margin = new Thickness(0, 4, 0, 0), Children = {
                    Act(string.Format(L.T("Instalar todo lo de tu tarjeta ({0})", "Install everything for your card ({0})"), wanted.Count), () => InstallComponents(wanted, null), idle) } });

            SubHeader(L.T("PARA TU TARJETA", "FOR YOUR CARD") + (hw != null && hw.GpuName.Length > 0 ? " · " + hw.GpuName : ""));
            foreach (Component c in suited) ComponentCard(c, idle);
            if (hw != null && hw.IsNvidiaRtx && hw.RtxSeries >= 20 && hw.RtxSeries <= 50)
            {
                bool here = NeuralRendering.Downloaded(hw);
                Wrapped(Card("DLSS 5 · Neural Rendering", new[] { here ? Badge(L.T("Instalado", "Installed"), Green) : Badge(L.T("Sin instalar", "Not installed"), Grey) },
                     L.T("Experimental. Mejora la imagen con IA y baja los FPS. 745 MB · GitHub (ShyVortex).", "Experimental. Improves the picture with AI and lowers the frame rate. 745 MB · GitHub (ShyVortex)."),
                     here ? new Button[0] : new[] { Act(L.T("Instalar", "Install"), FetchNr, idle && vodka) }, null));
            }
            if (Components.Get("mfg").Suits(hw))
                Switch("MFG-Unlocker", null, Components.UseMfg(s), v => VodkaChange("useMfgUnlocker", v ? "true" : "false"));
            if (Components.Get("int8").Suits(hw))
            {
                Choice(L.T("Modo de DLSS INT8", "DLSS INT8 mode"), "int8", new[] {
                    new[] { "off", "Apagado", "Off" }, new[] { "auto-precision", "Automático · calidad", "Automatic · quality" }, new[] { "auto-performance", "Automático · rendimiento", "Automatic · performance" },
                    new[] { "m-int8", "M · calidad", "M · quality" }, new[] { "m-perf", "M · rendimiento", "M · performance" }, new[] { "l-int8", "L · calidad", "L · quality" }, new[] { "l-perf", "L · rendimiento", "L · performance" } },
                    Components.Int8(s, hw), v =>
                    {
                        s.Set("VodkaInt8", v); SaveQuietly();
                        Component c = Components.Get("int8");
                        if (v != "off" && !c.Ready) InstallComponents(new List<Component> { c }, null);
                    });
                Note(L.T("Experimental. Con INT8, la generación de frames DLSS usa INT8 en lugar de MFG-Unlocker.", "Experimental. With INT8, DLSS frame generation uses INT8 instead of MFG-Unlocker."), null);
            }
            var rest = Components.All.Where(c => !c.Suits(hw)).ToList();
            if (rest.Count > 0)
                Note(L.T("No son para tu tarjeta: ", "Not for your card: ") + string.Join(", ", rest.Select(c => c.Name)) + ".", null);
            SubHeader(L.T("YA INCLUIDOS", "ALREADY INCLUDED"));
            Note(L.T("Direct3D 12, NVIDIA DLSS (con Ray Reconstruction) y AMD FidelityFX (FSR) ya vienen con el launcher o con Vodka. No hay que descargar nada.",
                     "Direct3D 12, NVIDIA DLSS (with Ray Reconstruction) and AMD FidelityFX (FSR) already come with the launcher or with Vodka. Nothing to download."), null);
        }

        void ComponentCard(Component c, bool idle)
        {
            var buttons = new List<Button>();
            if (!c.Ready) buttons.Add(Act(L.T("Instalar", "Install"), () => InstallComponents(new List<Component> { c }, null), idle));
            else
            {
                buttons.Add(Act(L.T("Abrir", "Open"), () => OpenFolder(c.Dir), true));
                buttons.Add(Act(L.T("Quitar", "Remove"), () => Ask(string.Format(L.T("¿Quitar {0}?", "Remove {0}?"), c.Name),
                    L.T("Puedes volver a descargarlo cuando quieras. El juego funciona sin él.", "You can download it again any time. The game works without it."),
                    L.T("Quitar", "Remove"), L.T("Cancelar", "Cancel"), () =>
                    {
                        if (!CanChangeVersion()) return;
                        try
                        {
                            Components.Remove(c);
                            if (c.Id == "int8") { s.Set("VodkaInt8", "off"); SaveQuietly(); }
                        }
                        catch (Exception e) { Message(c.Name, e.Message); }
                        BuildSettingsLater();
                    }, null), idle));
            }
            Wrapped(Card(c.Name, new[] { c.Ready ? Badge(L.T("Instalado", "Installed"), Green) : Badge(L.T("Sin instalar", "Not installed"), Grey) },
                         L.T(c.Es, c.En) + " " + SizeOf(c) + " · " + c.From + ".", buttons, null));
        }

        /// A card whose line is read whole.
        static void Wrapped(Border card)
        {
            var t = (TextBlock)((StackPanel)((Grid)card.Child).Children[0]).Children[1];
            t.TextWrapping = TextWrapping.Wrap;
            t.TextTrimming = TextTrimming.None;
        }

        async void FetchNr()
        {
            if (!CanChangeVersion() || !NeuralRendering.Applies(hw)) return;
            var nr = new NeuralRendering(s, hw);
            NeuralRendering.State state;
            versionBusy = true;
            try { state = await Task.Run(() => nr.Inspect()); }
            catch (Exception e) { Message("DLSS 5", e.Message); return; }
            finally { versionBusy = false; }
            if (state == NeuralRendering.State.Unsupported) { Message("DLSS 5", L.T("Esta versión de Vodka no lo admite. Usa una más nueva.", "This Vodka version does not support it. Use a newer one.")); return; }
            if (state != NeuralRendering.State.Ready) InstallNr(nr, state == NeuralRendering.State.Missing, () => BuildSettingsLater());
        }
    }
}
