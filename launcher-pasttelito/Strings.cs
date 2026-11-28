// ItsNotPasttelito VI - the launcher's language: Spanish or English, chosen in the settings
// ("auto": Windows' language, Spanish for any Spanish-speaking region).
using System;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using System.Xml;

namespace Pasttelito
{
    public static class L
    {
        public static bool Es = true;

        public static void Init(string language)
        {
            if (language == "es") Es = true;
            else if (language == "en") Es = false;
            else Es = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "es";
        }

        public static string T(string es, string en) { return Es ? es : en; }
    }

    /// The title's name and version, from its own MicrosoftGame.Config (as the console shows them).
    public sealed class TitleInfo
    {
        public string Name = "";
        public string Version = "";

        public static TitleInfo Read(string gameDir)
        {
            var t = new TitleInfo();
            try
            {
                string path = Path.Combine(gameDir ?? "", "MicrosoftGame.Config");
                if (!File.Exists(path)) return t;
                var doc = new XmlDocument();
                doc.XmlResolver = null;
                doc.Load(path);
                foreach (XmlNode n in doc.GetElementsByTagName("ShellVisuals"))
                {
                    var a = n.Attributes == null ? null : n.Attributes["DefaultDisplayName"];
                    if (a != null && !a.Value.StartsWith("ms-resource")) { t.Name = a.Value; break; }
                }
                foreach (XmlNode n in doc.GetElementsByTagName("Identity"))
                {
                    var a = n.Attributes == null ? null : n.Attributes["Version"];
                    if (a != null && Regex.IsMatch(a.Value, @"^\d+(\.\d+){1,3}$")) { t.Version = a.Value; break; }
                }
            }
            catch (Exception) { }
            return t;
        }
    }
}
