// Texte aus Localization/*.cfg im ueblichen KSP-Format. Eigene Auswahl, damit man eine andere Sprache als das Spiel nehmen kann.
using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using UnityEngine;

namespace KerbalChronicles
{
    public static class L
    {
        const string Rueckfall = "en-us"; static Dictionary<string, Dictionary<string, string>> alle; static Dictionary<string, string> jetzt, englisch;
        public static string Sprache { get; private set; } public static CultureInfo Kultur { get; private set; }
        public static List<string> Sprachen { get { Lade(); return alle.Keys.OrderBy(s => s, StringComparer.Ordinal).ToList(); } }
        static string Einstellungen { get { return Path.Combine(Akte.Wurzel, "einstellungen.cfg"); } }

        // Gemeinsame kleine Einstellungsdatei (Sprache, Fenstergroesse).
        public static string Wert(string name) { try { var k = File.Exists(Einstellungen) ? ConfigNode.Load(Einstellungen) : null; return k != null ? k.GetValue(name) ?? "" : ""; } catch (Exception e) { Debug.LogWarning("[KerbalChronicles] Einstellungen: " + e.Message); return ""; } }
        public static void Merke(string name, string wert) { try { var k = (File.Exists(Einstellungen) ? ConfigNode.Load(Einstellungen) : null) ?? new ConfigNode(); k.SetValue(name, wert, true); Directory.CreateDirectory(Akte.Wurzel); k.Save(Einstellungen); } catch (Exception e) { Debug.LogWarning("[KerbalChronicles] Einstellungen: " + e.Message); } }

        static void Lade()
        {
            if (alle != null) return; alle = new Dictionary<string, Dictionary<string, string>>(); string o = Path.Combine(KSPUtil.ApplicationRootPath, "GameData/KerbalChronicles/Localization");
            if (Directory.Exists(o)) foreach (string d in Directory.GetFiles(o, "*.cfg"))
                try
                {
                    foreach (var n in ConfigNode.Load(d).GetNodes("Localization")) foreach (ConfigNode s in n.nodes)
                    { Dictionary<string, string> t; if (!alle.TryGetValue(s.name, out t)) alle[s.name] = t = new Dictionary<string, string>(); foreach (ConfigNode.Value v in s.values) t[v.name] = v.value.Replace("\\n", "\n"); }
                }
                catch (Exception e) { Debug.LogWarning("[KerbalChronicles] Sprachdatei " + Path.GetFileName(d) + ": " + e.Message); }
            if (!alle.TryGetValue(Rueckfall, out englisch)) englisch = new Dictionary<string, string>();
            string wunsch = Wert("sprache"); Nimm(alle.ContainsKey(wunsch) ? wunsch : KSP.Localization.Localizer.CurrentLanguage ?? "");
        }
        static void Nimm(string s) { if (!alle.ContainsKey(s)) s = Rueckfall; Sprache = s; if (!alle.TryGetValue(s, out jetzt)) jetzt = englisch; try { Kultur = CultureInfo.GetCultureInfo(s); } catch { Kultur = CultureInfo.InvariantCulture; } }
        public static void Setze(string s) { Lade(); Nimm(s); Merke("sprache", Sprache); }
        public static void Naechste() { var l = Sprachen; if (l.Count > 1) Setze(l[(l.IndexOf(Sprache) + 1) % l.Count]); }

        public static string T(string schluessel, params object[] werte)
        {
            Lade(); string k = "#KC_" + schluessel, t; if (!jetzt.TryGetValue(k, out t) && !englisch.TryGetValue(k, out t)) return k;
            for (int i = 0; i < werte.Length; i++) t = t.Replace("<<" + (i + 1) + ">>", Convert.ToString(werte[i], Kultur)); return t;
        }
        // Einzahl und Mehrzahl: Schluessel_1 und Schluessel_n
        public static string Z(string schluessel, int n) { return T(schluessel + (n == 1 ? "_1" : "_n"), n.ToString("N0", Kultur)); }
        public static CultureInfo K { get { Lade(); return Kultur; } }
    }
}
