// KerbalChronicles - Datenschicht. Liest nur: Spielstand im Speicher, Final Frontier und KerbalTalk (beide freiwillig).
// Eigene Aufzeichnungen liegen in GameData/KerbalChronicles/PluginData/<Karriere>/fluege.cfg.
using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using System.Reflection; using System.Security.Cryptography; using System.Text;
using UnityEngine;

namespace KerbalChronicles
{
    public enum Art { Luft, All, Fern, FernBemannt }

    public class Orden { public string Wer, Code, Name, Text; public double Zeit; public Texture Bild; public bool Erster, Fern; }

    public class Flug
    {
        public string Id = "", Name = "", Motto = "", Bild = "", Koerper = "", Pilot = "";
        public double Start, Zuletzt, Ende = -1, Hoehe, Tempo, Wissenschaft;
        public int Landungen, Experimente, Funk, StartNr; public uint Schiff; public long EchtStart;
        public bool Ungefaehr, ImAll, Verloren, Eigen;
        public List<string> Crew = new List<string>(), Zeilen = new List<string>(), Fotos = new List<string>();
        public List<Orden> Orden = new List<Orden>();
        public bool Laeuft { get { return Ende < 0; } }
        public double Bis(double jetzt) { return Laeuft ? Math.Max(Start, jetzt) : Ende; }
        public double Dauer(double jetzt) { return Bis(jetzt) - Start; }
        public Art Art { get { return Koerper != "" ? (Crew.Count > 0 ? Art.FernBemannt : Art.Fern) : ImAll ? Art.All : Art.Luft; } }

        public static Flug Lies(ConfigNode n)
        {
            var f = new Flug { Id = W(n, "id"), Name = W(n, "name"), Motto = W(n, "motto"), Bild = W(n, "bild"), Koerper = W(n, "koerper"), Pilot = W(n, "pilot"),
                Start = Z(n, "start", 0), Ende = Z(n, "ende", -1), Hoehe = Z(n, "hoehe", 0), Tempo = Z(n, "tempo", 0), Wissenschaft = Z(n, "wissenschaft", 0),
                Landungen = (int)Z(n, "landungen", 0), Experimente = (int)Z(n, "experimente", 0), StartNr = (int)Z(n, "startNr", 0), Schiff = (uint)Z(n, "schiff", 0),
                Ungefaehr = W(n, "ungefaehr") == "True", ImAll = W(n, "imAll") == "True", Verloren = W(n, "verloren") == "True", Eigen = true };
            long.TryParse(W(n, "echtStart"), out f.EchtStart);
            f.Crew = W(n, "crew").Split(',').Select(s => s.Trim()).Where(s => s != "").ToList(); f.Zeilen = n.GetValues("zeile").ToList(); f.Fotos = n.GetValues("foto").ToList();
            return f;
        }
        public ConfigNode Schreibe()
        {
            var n = new ConfigNode("FLUG"); var k = CultureInfo.InvariantCulture;
            n.AddValue("id", Id); n.AddValue("name", Name); n.AddValue("start", Start.ToString("F1", k)); n.AddValue("ende", Ende.ToString("F1", k));
            if (Ungefaehr) n.AddValue("ungefaehr", true); if (ImAll) n.AddValue("imAll", true); if (Verloren) n.AddValue("verloren", true);
            foreach (var p in new[] { new[] { "motto", Motto }, new[] { "koerper", Koerper }, new[] { "pilot", Pilot }, new[] { "bild", Bild }, new[] { "crew", string.Join(", ", Crew.ToArray()) } }) if (p[1] != "") n.AddValue(p[0], p[1]);
            if (Hoehe > 0) n.AddValue("hoehe", Hoehe.ToString("F0", k)); if (Tempo > 0) n.AddValue("tempo", Tempo.ToString("F0", k)); if (Wissenschaft > 0) n.AddValue("wissenschaft", Wissenschaft.ToString("F1", k));
            if (Landungen > 0) n.AddValue("landungen", Landungen); if (Experimente > 0) n.AddValue("experimente", Experimente);
            if (StartNr > 0) n.AddValue("startNr", StartNr); if (Schiff > 0) n.AddValue("schiff", Schiff); if (EchtStart > 0) n.AddValue("echtStart", EchtStart);
            foreach (string z in Zeilen) n.AddValue("zeile", z); foreach (string z in Fotos) n.AddValue("foto", z);
            return n;
        }
        static string W(ConfigNode n, string k) { return (n.GetValue(k) ?? "").Trim(); }
        static double Z(ConfigNode n, string k, double sonst) { double d; return double.TryParse(W(n, k), NumberStyles.Float, CultureInfo.InvariantCulture, out d) ? d : sonst; }
    }

    public class Ersttat { public string Schluessel, Titel, Schiff = "", FFCode = ""; public double Zeit; public List<string> Wer = new List<string>(); public bool Unbemannt, Neu; public Texture Band; public Flug Flug; }
    public class Rangliste { public string Symbol, Titel, Einheit = ""; public bool Komma; public List<KeyValuePair<string, double>> Werte = new List<KeyValuePair<string, double>>(); }
    public class Person { public string Name, Kurz = ""; public Color Farbe; }

    // Eigene Aufzeichnungen einer Karriere (die einzige Stelle, an der das Museum schreibt).
    public class Akte
    {
        public readonly string Ordner; readonly string datei; public string Untertitel = "", Leitspruch = "", Flagge = ""; public Color Farbe = Color.clear;
        public readonly List<Flug> Fluege = new List<Flug>(); public readonly Dictionary<string, Person> Personen = new Dictionary<string, Person>(); public readonly HashSet<string> Gesehen = new HashSet<string>();
        public static string Wurzel { get { return Path.Combine(KSPUtil.ApplicationRootPath, "GameData/KerbalChronicles/PluginData"); } }
        static Akte aktuell; static string aktuellFuer;
        public static Akte Aktuell { get { if (aktuell == null || aktuellFuer != HighLogic.SaveFolder) { aktuell = new Akte(HighLogic.SaveFolder); aktuellFuer = HighLogic.SaveFolder; } return aktuell; } }

        Akte(string karriere)
        {
            Ordner = Path.Combine(Wurzel, karriere); datei = Path.Combine(Ordner, "fluege.cfg");
            if (!File.Exists(datei)) return;
            var k = ConfigNode.Load(datei); if (k == null) throw new IOException("fluege.cfg ist nicht lesbar"); 
            Untertitel = k.GetValue("untertitel") ?? ""; Leitspruch = k.GetValue("leitspruch") ?? ""; Flagge = k.GetValue("flagge") ?? ""; { Color fc; if (ColorUtility.TryParseHtmlString("#" + k.GetValue("farbe"), out fc)) Farbe = fc; }
            foreach (string s in k.GetValues("gesehen")) Gesehen.Add(s);
            foreach (var n in k.GetNodes("FLUG")) Fluege.Add(Flug.Lies(n));
            foreach (var n in k.GetNodes("PERSON")) { Color c; if (!ColorUtility.TryParseHtmlString("#" + n.GetValue("farbe"), out c)) c = Color.gray; Personen[n.GetValue("name")] = new Person { Name = n.GetValue("name"), Kurz = n.GetValue("kurz") ?? "", Farbe = c }; }
        }
        // fotos.cfg (freiwillig, wird nie geschrieben): weitere Bilder zu Fluegen, zugeordnet ueber die Startzeit.
        List<KeyValuePair<double, string>> beilage;
        public List<string> FotosZu(Flug f)
        {
            if (beilage == null)
            {
                beilage = new List<KeyValuePair<double, string>>(); string d = Path.Combine(Ordner, "fotos.cfg"); var k = File.Exists(d) ? ConfigNode.Load(d) : null;
                if (k != null) foreach (var n in k.GetNodes("FOTOS")) { double t; if (double.TryParse(n.GetValue("start"), NumberStyles.Float, CultureInfo.InvariantCulture, out t)) foreach (string b in n.GetValues("foto")) beilage.Add(new KeyValuePair<double, string>(t, b)); }
            }
            var l = beilage.Where(b => Math.Abs(b.Key - f.Start) < 30).Select(b => b.Value).Concat(f.Fotos).ToList(); if (f.Bild != "" && !l.Contains(f.Bild)) l.Insert(0, f.Bild);
            return l.Distinct().Where(b => File.Exists(Pfad(b))).ToList();
        }
        public string Pfad(string bild) { return Path.Combine(bild.StartsWith("Screenshots/") ? KSPUtil.ApplicationRootPath : Ordner, bild); }
        public void Speichern()
        {
            Directory.CreateDirectory(Ordner); var k = new ConfigNode();
            if (Untertitel != "") k.AddValue("untertitel", Untertitel); if (Leitspruch != "") k.AddValue("leitspruch", Leitspruch); if (Flagge != "") k.AddValue("flagge", Flagge); if (Farbe.a > 0) k.AddValue("farbe", ColorUtility.ToHtmlStringRGB(Farbe));
            foreach (string s in Gesehen) k.AddValue("gesehen", s);
            foreach (var p in Personen.Values) { var n = k.AddNode("PERSON"); n.AddValue("name", p.Name); if (p.Kurz != "") n.AddValue("kurz", p.Kurz); n.AddValue("farbe", ColorUtility.ToHtmlStringRGB(p.Farbe)); }
            foreach (var f in Fluege.OrderBy(f => f.Start)) k.AddNode(f.Schreibe());
            // Erst daneben schreiben, dann tauschen: Ein Absturz mitten im Schreiben kostet so nie die Chronik.
            string neu = datei + ".neu"; k.Save(neu); if (File.Exists(datei)) File.Replace(neu, datei, datei + ".vorher"); else File.Move(neu, datei);
        }
    }

    public class Museum
    {
        public double Jetzt; public bool HatFF, HatFunk; public int FunkGesamt; public Akte Akte;
        public List<Flug> Fluege = new List<Flug>(); public List<Ersttat> Ersttaten = new List<Ersttat>(); public List<Rangliste> Ranglisten = new List<Rangliste>(); public List<string> Bestwerte = new List<string>();
        readonly List<Eintrag> ff = new List<Eintrag>(); Funkeintrag[] funk = new Funkeintrag[0]; readonly Dictionary<Flug, List<Funkeintrag>> funkJe = new Dictionary<Flug, List<Funkeintrag>>();
        struct Eintrag { public double Zeit; public string Wer, Code; }

        public static Museum Baue()
        {
            var m = new Museum { Jetzt = Planetarium.GetUniversalTime(), Akte = Akte.Aktuell };
            long naechste = HighLogic.CurrentGame.launchID;
            // Zurueckgespulte Starts: Ihre Startnummer ist im geladenen Spielstand noch nicht vergeben.
            m.Fluege = m.Akte.Fluege.Where(f => f.Start <= m.Jetzt && (f.StartNr == 0 || (long)f.StartNr < naechste)).ToList();
            foreach (var f in m.Fluege) { f.Funk = 0; f.Orden.Clear(); }
            m.Sicher("Final Frontier", m.LiesFF); m.Fluege = m.Fluege.OrderBy(f => f.Start).ToList();
            m.Sicher("KerbalTalk", m.LiesFunk); m.Sicher("Piloten", m.FindePiloten); m.Sicher("Ersttaten", m.LiesErsttaten); m.Sicher("Rekorde", m.BaueRekorde);
            m.Sicher("Export", m.Exportiere);
            return m;
        }
        void Sicher(string was, Action a) { try { a(); } catch (Exception e) { Debug.LogWarning("[KerbalChronicles] " + was + " uebersprungen: " + e); } }

        // ---------- Final Frontier ----------
        static readonly HashSet<string> Buchhaltung = new HashSet<string> { "L+", "M+", "C+", "B+", "E+", "D+", "S+" };
        static object pool; static MethodInfo bandZuCode;
        static bool FFBereit()
        {
            if (pool != null) return true;
            var a = AssemblyLoader.loadedAssemblies.FirstOrDefault(x => x.assembly.GetName().Name == "FinalFrontier"); if (a == null) return false;
            var t = a.assembly.GetType("Nereid.FinalFrontier.RibbonPool"); if (t == null) return false;
            const BindingFlags alle = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
            var inst = t.GetMethod("Instance", alle); bandZuCode = t.GetMethod("GetRibbonForCode", alle, null, new[] { typeof(string) }, null);
            if (inst != null && bandZuCode != null) pool = inst.Invoke(null, null); return pool != null;
        }
        static object Ruf(object o, string methode) { return o.GetType().GetMethod(methode, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, null, Type.EmptyTypes, null).Invoke(o, null); }
        static Orden Band(string code)
        {
            if (!FFBereit()) return null; object r = bandZuCode.Invoke(pool, new object[] { code }); if (r == null) return null;
            return new Orden { Code = code, Name = Ruf(r, "GetName") as string, Text = Ruf(r, "GetDescription") as string, Bild = Ruf(r, "GetTexture") as Texture };
        }
        static ConfigNode Szenario(string name)
        {
            var p = HighLogic.CurrentGame.scenarios.FirstOrDefault(s => s.moduleName == name); if (p == null) return null;
            if (p.moduleRef == null) return p.GetData(); var n = new ConfigNode("SCENARIO"); p.moduleRef.Save(n); return n;
        }
        void LiesFF()
        {
            if (!AssemblyLoader.loadedAssemblies.Any(a => a.assembly.GetName().Name == "FinalFrontier")) return;
            var n = Szenario("HallOfFameScenarioModule"); if (n == null) return;
            foreach (var e in n.GetNodes("ENTRY")) { double t; if (double.TryParse(e.GetValue("time"), NumberStyles.Float, CultureInfo.InvariantCulture, out t) && t <= Jetzt) ff.Add(new Eintrag { Zeit = t, Wer = e.GetValue("name"), Code = (e.GetValue("code") ?? "").Trim() }); }
            HatFF = ff.Count > 0; if (!HatFF) return; ff.Sort((a, b) => a.Zeit.CompareTo(b.Zeit));
            string heimat = FlightGlobals.GetHomeBodyName();
            foreach (var g in ff.Where(e => e.Code == "L+").GroupBy(e => Math.Round(e.Zeit)).ToList())
            {
                var crew = g.Select(e => e.Wer).Distinct().ToList(); double start = g.First().Zeit;
                var enden = crew.Select(w => { double naechster = ff.Where(e => e.Wer == w && e.Code == "L+" && e.Zeit > start + 1).Select(e => e.Zeit).DefaultIfEmpty(double.MaxValue).First(); return ff.Where(e => e.Wer == w && e.Code == "M+" && e.Zeit > start && e.Zeit <= naechster).Select(e => e.Zeit).DefaultIfEmpty(-1).First(); }).ToList();
                double ende = enden.Any(x => x < 0) ? (enden.Max() > 0 ? enden.Max() : -1) : enden.Max();
                var f = Fluege.Where(x => Math.Abs(x.Start - start) < 300 && (x.Crew.Count == 0 || x.Crew.Intersect(crew).Any())).OrderBy(x => Math.Abs(x.Start - start)).FirstOrDefault();
                if (f == null) { f = new Flug { Id = "ff" + start.ToString("F0", CultureInfo.InvariantCulture), Start = start, Ende = ende }; Fluege.Add(f); }
                foreach (string w in crew) if (!f.Crew.Contains(w)) f.Crew.Add(w);
                if (f.Laeuft && ende > 0) f.Ende = ende;
            }
            foreach (var f in Fluege.Where(f => f.Crew.Count > 0))
            {
                f.Orden.Clear(); double bis = f.Bis(Jetzt) + 1;
                foreach (var e in ff.Where(e => e.Zeit >= f.Start - 1 && e.Zeit <= bis && f.Crew.Contains(e.Wer) && !Buchhaltung.Contains(e.Code)))
                {
                    string kopf = e.Code.Split(':')[0], ziel = e.Code.Contains(":") ? e.Code.Substring(e.Code.IndexOf(':') + 1) : "";
                    if (f.Koerper == "" && ziel != "" && ziel != heimat && FlightGlobals.Bodies.Any(b => b.bodyName == ziel)) f.Koerper = ziel;
                    if (kopf == "S1" || kopf == "S" || kopf == "V1" || kopf == "O1" || kopf == "O") f.ImAll = true;
                    var o = Band(e.Code); if (o == null || o.Bild == null) continue;
                    o.Wer = e.Wer; o.Zeit = e.Zeit; o.Erster = kopf.Length == 2 && kopf[1] == '1' && ziel != ""; o.Fern = ziel != "" && ziel != heimat && ziel == f.Koerper; f.Orden.Add(o);
                }
                f.Orden = f.Orden.GroupBy(o => o.Wer + "|" + o.Code).Select(g => g.First()).OrderByDescending(o => (o.Fern ? 2 : 0) + (o.Erster ? 1 : 0)).ThenByDescending(o => o.Zeit).ToList();
            }
        }

        // ---------- KerbalTalk ----------
        [Serializable] class Archiv { public ArchivDaten Data = null; }
        [Serializable] class ArchivDaten { public Funkeintrag[] Entries = null; }
        [Serializable] public class Funkeintrag { public string Mission, Speaker, Name, Text, Status; public double UT; }
        static Funkeintrag[] funkCache; static string funkCacheVon; static DateTime funkCacheZeit;
        static string Hex(string s, int bytes) { using (var h = SHA256.Create()) return BitConverter.ToString(h.ComputeHash(Encoding.UTF8.GetBytes(s)), 0, bytes).Replace("-", ""); }
        void LiesFunk()
        {
            string karriere = Hex(HighLogic.SaveFolder + "|" + HighLogic.CurrentGame.Seed.ToString(CultureInfo.InvariantCulture), 16);
            string datei = Path.Combine(KSPUtil.ApplicationRootPath, "GameData/KerbalTalk/PluginData/" + Hex(karriere, 32) + "/archive.json"); if (!File.Exists(datei)) return;
            DateTime stand = File.GetLastWriteTimeUtc(datei);
            if (funkCacheVon != datei || stand != funkCacheZeit)
            {
                string text; using (var s = new FileStream(datei, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) using (var r = new StreamReader(s, Encoding.UTF8)) text = r.ReadToEnd();
                var a = JsonUtility.FromJson<Archiv>(text); funkCache = a != null && a.Data != null && a.Data.Entries != null ? a.Data.Entries : new Funkeintrag[0]; funkCacheVon = datei; funkCacheZeit = stand;
            }
            funk = funkCache.Where(e => e != null && e.UT <= Jetzt && !string.IsNullOrEmpty(e.Text)).ToArray(); FunkGesamt = funk.Length; HatFunk = FunkGesamt > 0;
            // Eine KerbalTalk-Mission gehoert zu dem Flug, in dessen Zeit (samt Warten auf der Rampe) die meisten Sprueche fallen.
            foreach (var g in funk.GroupBy(e => string.IsNullOrEmpty(e.Mission) ? "?" : e.Mission))
            {
                Flug best = null; int zahl = 0;
                foreach (var f in Fluege) { int n = g.Count(e => e.UT >= f.Start - 30 && e.UT <= f.Bis(Jetzt) + 30); if (n > zahl) { zahl = n; best = f; } }
                if (best == null) best = Fluege.Where(f => f.Start > g.Max(e => e.UT) && f.Start - g.Max(e => e.UT) < 900).OrderBy(f => f.Start).FirstOrDefault();
                if (best == null) continue; best.Funk += g.Count(); List<Funkeintrag> l; if (!funkJe.TryGetValue(best, out l)) funkJe[best] = l = new List<Funkeintrag>(); l.AddRange(g);
            }
        }
        // Unbemannter Flug ohne eingetragenen Piloten: Wer dort am meisten funkt und kein Kerbal ist, sitzt am Steuer (die Sonde).
        void FindePiloten()
        {
            foreach (var p in funkJe.Where(q => q.Key.Crew.Count == 0 && q.Key.Pilot == ""))
            {
                var n = p.Value.Where(e => !string.IsNullOrEmpty(e.Name) && !e.Name.EndsWith(" Kerman") && !Boden.Contains(e.Name)).GroupBy(e => e.Name).OrderByDescending(g => g.Count()).FirstOrDefault(); if (n != null && n.Count() > 1) p.Key.Pilot = n.Key;
            }
        }
        static readonly HashSet<string> Boden = new HashSet<string> { "Mission Control", "Bodenkontrolle", "Die Stimme", "The Voice" };
        // Spruch zur Plakette: hinterlegte Zeilen zuerst, danach kurze Wortwechsel aus dem Archiv.
        public List<KeyValuePair<string, string>> Spruch(Flug f, int nr)
        {
            var r = new List<KeyValuePair<string, string>>();
            if (nr == 0 && f.Zeilen.Count > 0) { foreach (string z in f.Zeilen) { int i = z.IndexOf('|'); r.Add(new KeyValuePair<string, string>(i > 0 ? z.Substring(0, i) : "", z.Substring(i + 1))); } return r; }
            List<Funkeintrag> l; if (!funkJe.TryGetValue(f, out l) || l.Count == 0) return r; l = l.OrderBy(e => e.UT).ToList();
            var start = Enumerable.Range(0, l.Count).Where(i => l[i].Text.Length > 45 && l[i].Text.Length < 170 && Eigener(l[i].Name)).ToList(); if (start.Count == 0) start = Enumerable.Range(0, l.Count).ToList();
            int a = start[(int)((uint)(nr * 7919 + start.Count * 3 / 5) % (uint)start.Count)]; r.Add(new KeyValuePair<string, string>(l[a].Name, l[a].Text));
            if (a + 1 < l.Count && l[a + 1].Mission == l[a].Mission && l[a + 1].Name != l[a].Name && l[a + 1].Text.Length < 130 && l[a + 1].UT - l[a].UT < 60) r.Add(new KeyValuePair<string, string>(l[a + 1].Name, l[a + 1].Text));
            return r;
        }

        // ---------- Ersttaten: fuehrt KSP selbst ----------
        void LiesErsttaten()
        {
            var n = Szenario("ProgressTracking"); var p = n != null ? n.GetNode("Progress") : null; if (p == null) return; var heimat = FlightGlobals.GetHomeBody();
            Ersttat t;
            if ((t = Lies(p, "ReachedSpace", L.T("f_ReachedSpace"), "S1")) != null) Ersttaten.Add(t);
            foreach (ConfigNode k in p.nodes)
            {
                var b = FlightGlobals.Bodies.FirstOrDefault(x => x.bodyName == k.name); if (b == null) continue; string z = ImSatz(Koerpername(b.bodyName)), c = b.bodyName; bool h = b == heimat;
                var liste = h ? new[] { new[] { "Landing", "L1:" + c }, new[] { "Splashdown", "" }, new[] { "Orbit", "O1:" + c }, new[] { "Spacewalk", "V1" }, new[] { "Docking", "D1:" + c }, new[] { "StationConstruction", "" } }
                    : new[] { new[] { "Flyby", "I1:" + c }, new[] { "Orbit", "O1:" + c }, new[] { "Landing", "L1:" + c }, new[] { "Spacewalk", "V1:" + c }, new[] { "SurfaceEVA", "G1:" + c }, new[] { "FlagPlant", "F1:" + c }, new[] { "ReturnFromSurface", "" }, new[] { "Docking", "D1:" + c }, new[] { "BaseConstruction", "" }, new[] { "StationConstruction", "" } };
                foreach (var l in liste) if ((t = Lies(k, l[0], L.T("f_" + (h && l[0] != "Orbit" ? "Home" : "") + l[0], z), l[1])) != null) { t.Schluessel = c + "/" + l[0]; Ersttaten.Add(t); }
                // War die erste Landung unbemannt, bekommt die erste bemannte eine eigene Karte (Quelle: Final Frontier).
                var land = Ersttaten.FirstOrDefault(x => x.Schluessel == c + "/Landing");
                if (!h && land != null && land.Unbemannt)
                {
                    var e = ff.Where(x => x.Code == "L1:" + c).ToList();
                    if (e.Count > 0) { var neu = new Ersttat { Schluessel = c + "/Bemannt", Titel = L.T("f_Kerbals", z), Zeit = e[0].Zeit, FFCode = "L1:" + c, Wer = e.Where(x => Math.Abs(x.Zeit - e[0].Zeit) < 5).Select(x => x.Wer).Distinct().ToList() }; Ergaenze(neu); Ersttaten.Add(neu); }
                }
            }
            // Wer im Orbit ankommt, ist auch vorbeigeflogen: Beides am selben Tag waere doppelt.
            Ersttaten = Ersttaten.Where(x => !(x.Schluessel.EndsWith("/Flyby") && Ersttaten.Any(o => o.Schluessel == x.Schluessel.Replace("/Flyby", "/Orbit") && o.Zeit - x.Zeit < 21600))).OrderByDescending(x => x.Zeit).ToList(); // Neuestes haengt oben
            bool erstbesuch = !Akte.Gesehen.Contains("besucht"); foreach (var x in Ersttaten) x.Neu = !erstbesuch && !Akte.Gesehen.Contains(x.Schluessel);
        }
        public void MerkeGesehen() { bool neu = Akte.Gesehen.Add("besucht"); foreach (var x in Ersttaten) neu |= Akte.Gesehen.Add(x.Schluessel); if (neu) Sicher("Merken", Akte.Speichern); }
        Ersttat Lies(ConfigNode p, string knoten, string titel, string code)
        {
            var n = p.GetNode(knoten); double z; if (n == null || !double.TryParse(n.GetValue("completed"), NumberStyles.Float, CultureInfo.InvariantCulture, out z) || z > Jetzt) return null;
            var t = new Ersttat { Schluessel = knoten, Titel = titel, Zeit = z, FFCode = code }; var v = n.GetNode("vessel"); if (v != null) t.Schiff = KSP.Localization.Localizer.Format(v.GetValue("name") ?? "");
            var c = n.GetNode("crew"); if (c != null) t.Wer = (c.GetValue("crews") ?? "").Split(',').Select(s => s.Trim()).Where(s => s != "").ToList();
            Ergaenze(t); return t;
        }
        void Ergaenze(Ersttat t)
        {
            if (t.Wer.Count == 0 && t.FFCode != "") t.Wer = ff.Where(e => e.Code == t.FFCode && Math.Abs(e.Zeit - t.Zeit) < 30).Select(e => e.Wer).Distinct().ToList();
            var f = Fluege.Where(x => t.Zeit >= x.Start - 5 && t.Zeit <= x.Bis(Jetzt) + 60).OrderByDescending(x => t.Schiff != "" && string.Equals(x.Name, t.Schiff, StringComparison.OrdinalIgnoreCase)).ThenByDescending(x => x.Crew.Intersect(t.Wer).Count()).ThenBy(x => x.Dauer(Jetzt)).FirstOrDefault();
            if (f != null) { t.Flug = f; if (t.Schiff == "" || string.Equals(t.Schiff, f.Name, StringComparison.OrdinalIgnoreCase)) t.Schiff = f.Name; if (t.Wer.Count == 0 && f.Crew.Count == 0) { t.Unbemannt = true; if (f.Pilot != "") t.Wer.Add(f.Pilot); } else if (t.Wer.Count == 0) t.Wer.AddRange(f.Crew); }
            if (t.Wer.Count == 0) t.Unbemannt = true;
            if (HatFF && t.FFCode != "") { var o = Band(t.FFCode); if (o != null) t.Band = o.Bild; }
        }

        // ---------- Rekorde ----------
        void BaueRekorde()
        {
            var leute = Fluege.SelectMany(f => f.Crew).Distinct().ToList();
            Ranglisten.Add(Rang("fluege", L.T("recFlights"), "", false, leute.Select(w => Paar(w, Fluege.Count(f => f.Crew.Contains(w))))));
            Ranglisten.Add(Rang("uhr", L.T("recHours"), "unitHours", true, leute.Select(w => Paar(w, Fluege.Where(f => f.Crew.Contains(w)).Sum(f => f.Dauer(Jetzt)) / 3600))));
            if (HatFF) Ranglisten.Add(Rang("auftrag", L.T("recContracts"), "", false, leute.Select(w => Paar(w, ff.Count(e => e.Wer == w && e.Code == "C+")))));
            else Ranglisten.Add(Rang("mond", L.T("recWorlds"), "", false, leute.Select(w => Paar(w, Fluege.Where(f => f.Crew.Contains(w) && f.Koerper != "").Select(f => f.Koerper).Distinct().Count()))));
            if (HatFunk) Ranglisten.Add(Rang("funk", L.T("recWords"), "", false, funk.Where(e => Eigener(e.Name)).GroupBy(e => e.Name).Select(g => Paar(g.Key, g.Sum(e => e.Text.Split(new[] { ' ', '\n', '\t', '\r' }, StringSplitOptions.RemoveEmptyEntries).Length)))));
            Ranglisten.RemoveAll(r => r.Werte.Count == 0);
            var lang = Fluege.OrderByDescending(f => f.Dauer(Jetzt)).FirstOrDefault(); if (lang != null) { string d = Dauertext(lang.Dauer(Jetzt)); if (lang.Laeuft) d = L.T("stillGoing", d); if (lang.Pilot != "") d = L.T("withPilot", d, Kurz(lang.Pilot)); Bestwerte.Add(L.T("bestLongest") + "|" + Titel(lang) + ", " + d); }
            double eva = 0; string wer = "";
            foreach (var g in ff.GroupBy(e => e.Wer)) { double seit = -1; foreach (var e in g) { if (e.Code == "E+") seit = e.Zeit; else if (seit >= 0 && (e.Code == "B+" || e.Code == "M+")) { if (e.Zeit - seit > eva) { eva = e.Zeit - seit; wer = g.Key; } seit = -1; } } }
            if (eva > 60) Bestwerte.Add(L.T("bestEva") + "|" + Kurz(wer) + ", " + Dauertext(eva));
            var hoch = Fluege.Where(f => f.Funk > 0).OrderByDescending(f => f.Funk).FirstOrDefault(); if (hoch != null) Bestwerte.Add(L.T("bestTalk") + "|" + Titel(hoch) + ", " + L.Z("transmissions", hoch.Funk));
        }
        static KeyValuePair<string, double> Paar(string w, double z) { return new KeyValuePair<string, double>(w, z); }
        static Rangliste Rang(string s, string t, string e, bool komma, IEnumerable<KeyValuePair<string, double>> w) { return new Rangliste { Symbol = s, Titel = t, Einheit = e, Komma = komma, Werte = w.Where(x => x.Value > 0).OrderByDescending(x => x.Value).Take(5).ToList() }; }

        // ---------- Texte ----------
        public static CultureInfo De { get { return L.K; } }
        // Mitten im Satz klein: "First landing on the Mun".
        public static string ImSatz(string koerper) { return koerper.StartsWith("The ") ? "the " + koerper.Substring(4) : koerper; }
        public string Namen(List<string> l) { if (l.Count == 0) return L.T("uncrewed"); if (l.Count == 1) return Kurz(l[0]); return string.Join(", ", l.Take(l.Count - 1).Select(Kurz).ToArray()) + " & " + Kurz(l[l.Count - 1]); }
        public List<Ersttat> PremierenVon(Flug f) { return Ersttaten.Where(t => t.Flug == f).OrderBy(t => t.Zeit).ToList(); }
        bool Eigener(string name) { if (string.IsNullOrEmpty(name)) return false; return Fluege.Any(f => f.Pilot == name) || HighLogic.CurrentGame.CrewRoster.Crew.Any(k => k.name == name); }
        public string Titel(Flug f) { return f.Name != "" ? f.Name : L.T("flightNo", Fluege.IndexOf(f) + 1); }
        public string Kurz(string name) { Person p; if (Akte.Personen.TryGetValue(name, out p) && p.Kurz != "") return p.Kurz; return name.EndsWith(" Kerman") ? name.Substring(0, name.Length - 7) : name; }
        public static string Koerpername(string b) { var k = FlightGlobals.Bodies.FirstOrDefault(x => x.bodyName == b); if (k == null) return b; string s = k.displayName ?? b; try { s = KSP.Localization.Localizer.Format("<<1>>", s); } catch { } int i = s.IndexOf('^'); return i > 0 ? s.Substring(0, i) : s; }
        static readonly Color[] Palette = { Hx("2E9BD6"), Hx("E0A030"), Hx("9A6BE0"), Hx("45B07A"), Hx("D86060"), Hx("4FB6B0"), Hx("B58A5A"), Hx("C77DBB") };
        static Color Hx(string h) { Color c; ColorUtility.TryParseHtmlString("#" + h, out c); return c; }
        public Color Farbe(string name) { Person p; if (Akte.Personen.TryGetValue(name, out p)) return p.Farbe; uint h = 17; foreach (char c in name) h = h * 31 + c; return Palette[h % (uint)Palette.Length]; }
        public static int TagLaenge { get { return KSPUtil.dateTimeFormatter.Day; } }
        public static string Zeittext(double ut)
        {
            long tag = (long)(ut / TagLaenge), jahr = 0; int jt = KSPUtil.dateTimeFormatter.Year / TagLaenge; if (jt > 0) { jahr = tag / jt; tag %= jt; }
            int s = (int)(ut % TagLaenge); string t = L.T("day", tag + 1); return (jahr > 0 ? L.T("year", jahr + 1, t) : t) + " · " + s / 3600 + ":" + (s % 3600 / 60).ToString("00");
        }
        public static string Dauertext(double s) { int t = TagLaenge; if (s >= 5 * t) return L.T("days", (s / t).ToString("N1", De)); int m = (int)(s / 60); return m >= 60 ? L.T("hoursMin", m / 60, (m % 60).ToString("00")) : m > 0 ? L.T("minutes", m) : L.T("seconds", (int)s); }

        // ---------- Ausgabe fuer die spaetere Browserseite ----------
        void Exportiere()
        {
            var s = new StringBuilder("{\n\"stand\":" + J(Jetzt) + ",\"karriere\":" + J(HighLogic.CurrentGame.Title) + ",\"tag\":" + TagLaenge + ",\n\"fluege\":[");
            s.Append(string.Join(",", Fluege.Select(f => "\n{\"name\":" + J(Titel(f)) + ",\"start\":" + J(f.Start) + ",\"ende\":" + J(f.Ende) + ",\"art\":" + J(f.Art.ToString()) + ",\"crew\":[" + string.Join(",", f.Crew.Select(J).ToArray()) + "],\"pilot\":" + J(f.Pilot) + ",\"koerper\":" + J(f.Koerper) + ",\"landungen\":" + f.Landungen + ",\"experimente\":" + f.Experimente + ",\"funk\":" + f.Funk + ",\"orden\":[" + string.Join(",", f.Orden.Select(o => "{\"wer\":" + J(o.Wer) + ",\"name\":" + J(o.Name) + "}").ToArray()) + "]}").ToArray()));
            s.Append("\n],\n\"ersttaten\":[" + string.Join(",", Ersttaten.Select(t => "\n{\"titel\":" + J(t.Titel) + ",\"zeit\":" + J(t.Zeit) + ",\"wer\":[" + string.Join(",", t.Wer.Select(J).ToArray()) + "],\"schiff\":" + J(t.Schiff) + ",\"unbemannt\":" + (t.Unbemannt ? "true" : "false") + "}").ToArray()));
            s.Append("\n],\n\"rekorde\":[" + string.Join(",", Ranglisten.Select(r => "\n{\"titel\":" + J(r.Titel) + ",\"werte\":[" + string.Join(",", r.Werte.Select(w => "[" + J(w.Key) + "," + J(w.Value) + "]").ToArray()) + "]}").ToArray()) + "\n],\n\"bestwerte\":[" + string.Join(",", Bestwerte.Select(J).ToArray()) + "]\n}\n");
            Directory.CreateDirectory(Akte.Ordner); File.WriteAllText(Path.Combine(Akte.Ordner, "museum.json"), s.ToString(), new UTF8Encoding(false));
        }
        static string J(double d) { return d.ToString("0.##", CultureInfo.InvariantCulture); }
        static string J(string s) { var b = new StringBuilder("\""); foreach (char c in s ?? "") { if (c == '"' || c == '\\') b.Append('\\').Append(c); else if (c < 32) b.Append("\\u").Append(((int)c).ToString("x4")); else b.Append(c); } return b.Append('"').ToString(); }
    }
}
