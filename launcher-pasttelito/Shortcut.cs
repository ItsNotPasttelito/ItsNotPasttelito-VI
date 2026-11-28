// ItsNotPasttelito VI - the desktop shortcut (Windows' own WScript.Shell, nothing installed).
// It points at the launcher's exe in its folder, so updates (which replace the exe in place) keep it working.
using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace Pasttelito
{
    public static class Shortcut
    {
        public static string Self { get { return Process.GetCurrentProcess().MainModule.FileName; } }

        public static string DesktopLink
        {
            get
            {
                // PASTTELITO_DESKTOP: another folder instead of the desktop (for testing).
                string dir = Environment.GetEnvironmentVariable("PASTTELITO_DESKTOP");
                if (string.IsNullOrEmpty(dir)) dir = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                return Path.Combine(dir, "ItsNotPasttelito VI.lnk");
            }
        }

        /// True when the desktop already has our shortcut pointing at this launcher.
        public static bool OnDesktop()
        {
            try
            {
                if (!File.Exists(DesktopLink)) return false;
                string target = Read(DesktopLink);
                return target != null && string.Equals(Path.GetFullPath(target), Path.GetFullPath(Self), StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception) { return false; }
        }

        static string Read(string lnk)
        {
            object shell = null, link = null;
            try
            {
                shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
                link = shell.GetType().InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnk });
                return (string)link.GetType().InvokeMember("TargetPath", BindingFlags.GetProperty, null, link, null);
            }
            finally
            {
                if (link != null) Marshal.ReleaseComObject(link);
                if (shell != null) Marshal.ReleaseComObject(shell);
            }
        }

        /// Makes (or points again) the desktop shortcut; throws with the reason.
        public static void Create()
        {
            object shell = null, link = null;
            try
            {
                Type t = Type.GetTypeFromProgID("WScript.Shell");
                if (t == null) throw new InvalidOperationException("WScript.Shell");
                shell = Activator.CreateInstance(t);
                link = shell.GetType().InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { DesktopLink });
                Type lt = link.GetType();
                string self = Self;
                lt.InvokeMember("TargetPath", BindingFlags.SetProperty, null, link, new object[] { self });
                lt.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, link, new object[] { Path.GetDirectoryName(self) });
                lt.InvokeMember("IconLocation", BindingFlags.SetProperty, null, link, new object[] { self + ",0" });
                lt.InvokeMember("Description", BindingFlags.SetProperty, null, link, new object[] { "ItsNotPasttelito VI" });
                lt.InvokeMember("Save", BindingFlags.InvokeMethod, null, link, null);
            }
            finally
            {
                if (link != null) Marshal.ReleaseComObject(link);
                if (shell != null) Marshal.ReleaseComObject(shell);
            }
        }
    }
}
