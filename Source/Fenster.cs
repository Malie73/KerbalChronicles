// Das Museumsfenster im Raumfahrtzentrum: Zeitleiste mit Plakette und Ruhmeshalle.
using System; using System.Collections.Generic; using System.IO; using System.Linq; using KSP.UI.Screens; using UnityEngine;

namespace KerbalChronicles
{
    [KSPAddon(KSPAddon.Startup.SpaceCentre, false)]
    public class Fenster : MonoBehaviour
    {
        const float B = 1180, H = 926, Rand = 28; const string Sperre = "KerbalChronicles";
        public static Fenster Instanz; public Museum M; public bool Offen { get { return offen; } }
        bool offen, umbenennen, fokus, gesperrt, zieht; string neuerName = "", hinweis = ""; int raum, spruchNr; Flug wahl; float s = 1; Rect platz; Vector2 rolle; static Vector2 letzterPlatz = new Vector2(-1, -1);
        ApplicationLauncherButton knopf; Font normal, fett; bool schriftGeprueft; GUIStyle leer; float neuSeit; List<string> fotos = new List<string>(); Flug fotosVon; bool bildGeaendert;
        double von, bis; Malen.Leinwand leinwand; Texture2D zeitbild; bool malen; Flug drueber; float zugX; bool gezogen;
        class Marke { public Rect R; public string Text; public Color F; public Flug Flug; public bool Gross; } readonly List<Marke> marken = new List<Marke>(); readonly Dictionary<string, List<KeyValuePair<string, string>>> spruchCache = new Dictionary<string, List<KeyValuePair<string, string>>>();

        static readonly Color Creme = Malen.Hx("FDECCB"), Gold = Malen.Hx("FFD27A"), Weiss10 = new Color(1, 1, 1, .11f);
        // Grundton ist Rosa (Farbton 0,91). Die Chronik uebernimmt den Farbton der Firmenflagge, alle Toene drehen sich gemeinsam mit.
        const float Grundton = .9147f; static float dreh, satt = 1; static readonly Dictionary<string, Color> toene = new Dictionary<string, Color>();
        static Color Th(string hex, float a = 1) { Color c; if (!toene.TryGetValue(hex, out c)) { float h, q, v; Color.RGBToHSV(Malen.Hx(hex), out h, out q, out v); toene[hex] = c = Color.HSVToRGB(Mathf.Repeat(dreh == 0 ? h : Grundton + dreh + (h - Grundton) * .3f, 1), q * satt, v); } c.a = a; return c; }
        static Color Pink { get { return Th("FF5CAD"); } } static Color Knall { get { return Th("FB0383"); } } static Color Matt { get { return Th("B98FA8"); } } static Color Zart { get { return Th("FF9ACB"); } }
        Texture Flagge() { string f = M.Akte.Flagge; Texture t = f != "" ? Malen.Datei(Path.Combine(M.Akte.Ordner, f)) : null; return t != null ? t : GameDatabase.Instance.GetTexture(HighLogic.CurrentGame.flagURL ?? "", false); }
        void Einfaerben() { float h, q, v; Color c = M.Akte.Farbe.a > 0 ? M.Akte.Farbe : Malen.Leitfarbe(Flagge()); Color.RGBToHSV(c, out h, out q, out v); if (q < .15f) h = .6f; float d = h - Grundton; if (Mathf.Abs(d) < .02f) d = 0; if (d != dreh) { dreh = d; toene.Clear(); } }
        static Color ArtFarbe(Art a) { return a == Art.Luft ? Malen.Hx("7FC8FF") : a == Art.All ? Gold : a == Art.Fern ? Malen.Hx("FF5CAD") : Malen.Hx("FFF0CC"); }
        static float ArtHoehe(Art a) { return a == Art.Luft ? 26 : a == Art.All ? 58 : a == Art.Fern ? 100 : 122; }
        static string Mod { get { return Path.Combine(KSPUtil.ApplicationRootPath, "GameData/KerbalChronicles"); } }

        void Start()
        {
            Instanz = this; GameEvents.onGUIApplicationLauncherReady.Add(Knopf); if (ApplicationLauncher.Ready) Knopf();
            string p = Path.Combine(Mod, "PluginData/Schrift/"); normal = Schrift(p + "NotoSans-Regular.ttf"); fett = Schrift(p + "NotoSans-Bold.ttf");
        }
        static Font Schrift(string datei) { try { if (File.Exists(datei)) { var f = new Font(datei); f.hideFlags = HideFlags.HideAndDontSave; return f; } } catch (Exception e) { Debug.LogWarning("[KerbalChronicles] Schrift: " + e.Message); } return null; }
        void Knopf()
        {
            if (knopf != null || ApplicationLauncher.Instance == null) return; Texture t = Malen.Datei(Path.Combine(Mod, "PluginData/Symbole/knopf.png"));
            knopf = ApplicationLauncher.Instance.AddModApplication(Oeffnen, Schliessen, null, null, null, null, ApplicationLauncher.AppScenes.SPACECENTER, t != null ? t : Texture2D.whiteTexture);
        }
        void OnDestroy() { Schliessen(); GameEvents.onGUIApplicationLauncherReady.Remove(Knopf); if (knopf != null && ApplicationLauncher.Instance != null) ApplicationLauncher.Instance.RemoveModApplication(knopf); if (leinwand != null) leinwand.Weg(); if (Instanz == this) Instanz = null; }

        void Update()
        {
            // Alt+M oeffnet und schliesst, solange nirgends getippt wird.
            if (!umbenennen && (Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt)) && Input.GetKeyDown(KeyCode.M)) { if (offen) Schliessen(); else if (knopf != null) knopf.SetTrue(true); else Oeffnen(); }
        }
        public void Oeffnen()
        {
            if (offen) return;
            try { M = Museum.Baue(); } catch (Exception e) { Debug.LogError("[KerbalChronicles] " + e); return; }
            offen = true; Einfaerben(); neuSeit = Time.unscaledTime; spruchCache.Clear(); raum = M.Ersttaten.Any(t => t.Neu) || (M.Fluege.Count == 0 && M.Ersttaten.Count > 0) ? 1 : 0;
            LiesGroesse(); Bemesse(); if (letzterPlatz.x < 0) platz.center = new Vector2(Screen.width / 2f, Screen.height / 2f); else platz.position = letzterPlatz;
            von = M.Fluege.Count > 0 ? Math.Floor(M.Fluege[0].Start / Museum.TagLaenge) * Museum.TagLaenge : 0; bis = M.Jetzt; if (bis - von < Museum.TagLaenge) bis = von + Museum.TagLaenge; else bis += (bis - von) * .01;
            minVon = von; maxBis = bis; Waehle(M.Fluege.LastOrDefault(f => f.Art == Art.FernBemannt) ?? M.Fluege.LastOrDefault()); malen = true;
        }
        double minVon, maxBis;
        // Fenstergroesse als Anteil der Bildschirmhoehe, fuer alle Karrieren gemeinsam gemerkt.
        float anteil = .76f;
        void LiesGroesse() { float w; if (float.TryParse(L.Wert("groesse"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out w)) anteil = Mathf.Clamp(w, .5f, .96f); }
        public void Sprachwechsel() { L.Naechste(); double start = wahl != null ? wahl.Start : -1; M = Museum.Baue(); spruchCache.Clear(); fotosVon = null; wahl = M.Fluege.FirstOrDefault(f => f.Start == start) ?? M.Fluege.LastOrDefault(); umbenennen = false; malen = true; }
        static string Gesperrt(string t) { return string.Join("  ", t.ToUpper(L.K).Split(' ').Select(w => string.Join(" ", w.Select(c => c.ToString()).ToArray()) + " ").ToArray()); }
        void Bemesse() { s = Mathf.Min(Screen.height * anteil / H, Screen.width * .96f / B); platz.size = new Vector2(B * s, H * s); malen = true; }
        public void Groesse(float schritt)
        {
            float neu = Mathf.Clamp(anteil + schritt, .5f, .96f); if (Mathf.Abs(neu - anteil) < .001f) return; anteil = neu; var ecke = new Vector2(platz.xMax, platz.y); Bemesse(); platz.x = ecke.x - platz.width; platz.y = Mathf.Max(0, Mathf.Min(ecke.y, Screen.height - platz.height));
            L.Merke("groesse", anteil.ToString("F2", System.Globalization.CultureInfo.InvariantCulture));
        }
        public void Schliessen()
        {
            if (!offen) return; offen = false; letzterPlatz = platz.position; if (bildGeaendert) try { M.Akte.Speichern(); } catch (Exception e) { Debug.LogError("[KerbalChronicles] Speichern: " + e); } bildGeaendert = false; fotosVon = null; M.MerkeGesehen(); Entsperren(); Malen.FotosWeg(); umbenennen = false;
            if (knopf != null && knopf.toggleButton != null && knopf.toggleButton.CurrentState == KSP.UI.UIRadioButton.State.True) knopf.SetFalse(false);
        }
        void Entsperren() { if (gesperrt) InputLockManager.RemoveControlLock(Sperre); gesperrt = false; }
        public void Waehle(Flug f) { wahl = f; spruchNr = 0; umbenennen = false; malen = true; }
        public void Raum(int r) { raum = r; }
        public void Zoome(double v, double b) { von = Math.Max(minVon, v); bis = Math.Min(maxBis, b); malen = true; }

        // ---------- Zeichenhilfen (alles in Entwurfsmassen, s ist der Bildschirmfaktor) ----------
        Rect R(float x, float y, float b, float h) { return new Rect(Mathf.Round(x * s), Mathf.Round(y * s), Mathf.Round(b * s), Mathf.Round(h * s)); }
        readonly Dictionary<string, GUIStyle> stile = new Dictionary<string, GUIStyle>(); float stileFuer;
        GUIStyle Stil(float gr, bool f, TextAnchor a, bool umbruch)
        {
            if (stileFuer != s) { stile.Clear(); stileFuer = s; } string k = gr + "|" + f + a + umbruch; GUIStyle g; if (stile.TryGetValue(k, out g)) return g;
            g = new GUIStyle { fontSize = Mathf.RoundToInt(gr * s), alignment = a, wordWrap = umbruch, clipping = TextClipping.Clip, richText = true }; if (normal != null && fett != null) g.font = f ? fett : normal; else { g.font = normal != null ? normal : GUI.skin.font; g.fontStyle = f ? FontStyle.Bold : FontStyle.Normal; }
            g.normal.textColor = Color.white; return stile[k] = g;
        }
        void T(float x, float y, float b, float h, string t, float gr, Color c, bool f = false, TextAnchor a = TextAnchor.MiddleLeft, bool umbruch = false) { var g = Stil(gr, f, a, umbruch); var alt = GUI.contentColor; GUI.contentColor = c; GUI.Label(R(x, y, b, h), t, g); GUI.contentColor = alt; }
        float Breite(string t, float gr, bool f = false) { return Stil(gr, f, TextAnchor.MiddleLeft, false).CalcSize(new GUIContent(t)).x / s; }
        void Kasten(float x, float y, float b, float h, float r, Color oben, Color unten, Color rand, float dicke = 1)
        {
            int px = Mathf.Max(1, Mathf.RoundToInt(r * s)); var t = Malen.Rund(px, oben, unten, rand, Mathf.Max(1, dicke * s)); int k = Mathf.Max(1, Mathf.Min(px + 2, Mathf.FloorToInt(Mathf.Min(b, h) * s / 2 - .01f))); var g = new GUIStyle { border = new RectOffset(k, k, k, k) }; g.normal.background = t; if (Event.current.type == EventType.Repaint) g.Draw(R(x, y, b, h), false, false, false, false);
        }
        void Kasten(float x, float y, float b, float h, float r, Color f, Color rand) { Kasten(x, y, b, h, r, f, f, rand); }
        void Flaeche(float x, float y, float b, float h, Color c) { var alt = GUI.color; GUI.color = c; GUI.DrawTexture(R(x, y, b, h), Texture2D.whiteTexture); GUI.color = alt; }
        void Bild(float x, float y, float b, float h, Texture t) { if (t != null) GUI.DrawTexture(R(x, y, b, h), t, ScaleMode.StretchToFill, true); }
        void Ausschnitt(float x, float y, float b, float h, Texture t) { if (t == null) return; float w = b / h, tw = t.width / (float)t.height; var u = tw > w ? new Rect((1 - w / tw) / 2, 0, w / tw, 1) : new Rect(0, (1 - tw / w) / 2, 1, tw / w); GUI.DrawTextureWithTexCoords(R(x, y, b, h), t, u); }
        // Die Symbole sind weiss gezeichnet und werden hier eingefaerbt.
        void Symbol(float x, float y, float g, string name, Color farbe) { var alt = GUI.color; GUI.color = farbe; Bild(x, y, g, g, Malen.Datei(Path.Combine(Mod, "PluginData/Symbole/" + name + ".png"))); GUI.color = alt; }
        bool Klick(float x, float y, float b, float h) { var e = Event.current; if (e.type == EventType.MouseDown && e.button == 0 && R(x, y, b, h).Contains(e.mousePosition)) { e.Use(); return true; } return false; }
        bool Ueber(float x, float y, float b, float h) { return R(x, y, b, h).Contains(Event.current.mousePosition); }
        void Kopf(float x, float y, float g, string name) { bool unbekannt = string.IsNullOrEmpty(name); Bild(x, y, g, g, Malen.Kreis(unbekannt ? Th("6B4A60") : M.Farbe(name))); if (!unbekannt) T(x, y, g, g, M.Kurz(name).Substring(0, 1), g * .5f, Color.white, true, TextAnchor.MiddleCenter); }
        string Kuerze(string t, float breite, float gr, bool f = false) { if (Breite(t, gr, f) <= breite) return t; while (t.Length > 1 && Breite(t + "…", gr, f) > breite) t = t.Substring(0, t.Length - 1); return t.TrimEnd() + "…"; }

        void OnGUI()
        {
            if (!offen || M == null) return; if (leer == null) leer = new GUIStyle(); GUI.depth = -10;
            if (!schriftGeprueft)
            {
                // Unity 2019 (KSP 1.12.5) laedt keine Schrift aus einer Datei und liefert stattdessen eine leere. Dann eine Systemschrift nehmen.
                schriftGeprueft = true; if (normal == null || fett == null || Breite("Mmm", 14) < 5 || Breite("Mmm", 14, true) < 5) { fett = null; normal = Font.CreateDynamicFontFromOSFont(new[] { "Noto Sans", "Segoe UI", "Arial", "Helvetica Neue", "Liberation Sans", "DejaVu Sans" }, 16); stile.Clear(); if (normal == null || Breite("Mmm", 14) < 5) { normal = null; stile.Clear(); } Debug.Log("[KerbalChronicles] Systemschrift: " + (normal != null ? string.Join(", ", normal.fontNames) : "keine, nehme die Spielschrift")); malen = true; }
            }
            platz = GUI.Window(0x5F1A7E, platz, Inhalt, GUIContent.none, leer);
            platz.x = Mathf.Clamp(platz.x, 60 - platz.width, Screen.width - 60); platz.y = Mathf.Clamp(platz.y, 0, Screen.height - 40);
            bool drin = umbenennen || platz.Contains(Event.current.mousePosition); if (drin && !gesperrt) { InputLockManager.SetControlLock(ControlTypes.KSC_ALL | ControlTypes.CAMERACONTROLS, Sperre); gesperrt = true; } else if (!drin) Entsperren();
        }

        void Inhalt(int id)
        {
            hinweis = "";
            Kasten(0, 0, B, H, 12, Th("211022", .985f), Th("150B17", .985f), new Color(Pink.r, Pink.g, Pink.b, .5f));
            Symbol(Rand - 1, 11, 20, "museum", Zart); T(Rand + 24, 10, 600, 24, Gesperrt(L.T("title")), 12, Th("D9A7C2"));
            bool zu = Ueber(B - 50, 6, 34, 30); T(B - 50, 6, 34, 30, "×", 20, zu ? Color.white : Th("D9A7C2"), false, TextAnchor.MiddleCenter); if (Klick(B - 50, 6, 34, 30)) { Schliessen(); return; }
            for (int i = 0; i < 2; i++) { float gx = B - 112 + i * 30; bool gu = Ueber(gx, 6, 28, 30); T(gx, 6, 28, 30, i == 0 ? "−" : "+", 18, gu ? Color.white : Th("D9A7C2"), false, TextAnchor.MiddleCenter); if (gu) hinweis = i == 0 ? L.T("smaller") : L.T("larger"); if (Klick(gx, 6, 28, 30)) { Groesse(i == 0 ? -.05f : .05f); return; } }
            if (L.Sprachen.Count > 1) { bool su = Ueber(B - 150, 6, 34, 30); T(B - 150, 6, 34, 30, L.Sprache.Substring(0, 2).ToUpperInvariant(), 11.5f, su ? Color.white : Th("D9A7C2"), true, TextAnchor.MiddleCenter); if (su) hinweis = L.T("language"); if (Klick(B - 150, 6, 34, 30)) { Sprachwechsel(); return; } }
            Banner(); Kacheln(); if (raum == 1) Ruhmeshalle(); else { Zeitleiste(262, 226); Plakette(500, 402); }
            if (hinweis != "") Tipp(); GUI.DragWindow(R(0, 0, B - 154, 40));
        }

        void Banner()
        {
            float y = 42, h = 112; Bild(Rand, y, B - 2 * Rand, h, Malen.Quer(Knall, Th("A8106A"), Th("5A1440"), Th("3A1535"), Th("2A1230"))); string titel = HighLogic.SaveFolder;
            Texture t = Flagge();
            float bx = Rand + 18, fb = 0; if (t != null) { fb = Mathf.Min(180, 90f * t.width / t.height); Kasten(bx, y + 11, fb, 90, 4, Malen.Hx("FDF6E9"), Color.clear); Bild(bx, y + 11, fb, 90, t); fb += 22; }
            float ty = y + 14, tx = bx + fb, tb = B - Rand - 16 - tx; var hell = Th("FFD9EA"); var blass = new Color(hell.r, hell.g, hell.b, .45f);
            if (Schreibt("untertitel")) { if (Eingabe(tx, ty - 4, Mathf.Min(tb, 620), 24, 13)) { M.Akte.Untertitel = Sauber(neuerName); Sichern(); } }
            else { string u = M.Akte.Untertitel; T(tx, ty, tb, 18, u != "" ? u : L.T("chapterEmpty"), 12, u != "" ? hell : blass); Stift(tx + Breite(u != "" ? u : L.T("chapterEmpty"), 12) + 8, ty + 2, 13, "untertitel", u, L.T("chapterEdit")); }
            T(tx, ty + 17, tb, 42, titel, 30, Color.white, true); string seit = M.Fluege.Count > 0 ? L.T("since", Museum.Zeittext(M.Fluege[0].Start)) + "   ·   " : ""; float sy = ty + 61; T(tx, sy, tb, 18, seit, 12, hell); float sx = tx + (seit != "" ? Breite(seit + ".", 12) : 0);
            if (Schreibt("leitspruch")) { if (Eingabe(sx, sy - 4, Mathf.Min(B - Rand - 16 - sx, 620), 24, 13)) { M.Akte.Leitspruch = Sauber(neuerName); Sichern(); } }
            else { string l = L.T("quote", M.Akte.Leitspruch != "" ? M.Akte.Leitspruch : L.T("defaultSlogan")); T(sx, sy, B - Rand - sx, 18, l, 12, hell); Stift(sx + Breite(l, 12) + 8, sy + 2, 13, "leitspruch", M.Akte.Leitspruch, L.T("sloganEdit")); }
        }

        // ---------- Texte aendern: immer nur ein Feld zugleich ----------
        string feld = "";
        bool Schreibt(string was) { return umbenennen && feld == was; }
        void Schreibe(string was, string text) { umbenennen = fokus = true; feld = was; neuerName = text; }
        void Stift(float x, float y, float g, string was, string text, string tipp) { bool u = Ueber(x - 3, y - 3, g + 6, g + 6); Symbol(x, y, u ? g + 2 : g, "stift", Zart); if (u) hinweis = tipp; if (Klick(x - 3, y - 3, g + 6, g + 6)) Schreibe(was, text); }
        static string Sauber(string t) { return (t ?? "").Replace("{", "(").Replace("}", ")").Replace("//", "/").Replace("\n", " ").Trim(); }
        void Behalte(Flug f) { if (!M.Akte.Fluege.Contains(f)) { f.Eigen = true; M.Akte.Fluege.Add(f); } Sichern(); }
        void Sichern() { umbenennen = false; try { M.Akte.Speichern(); } catch (Exception e) { Debug.LogError("[KerbalChronicles] Speichern: " + e); } }
        // Liefert true, wenn uebernommen werden soll. Enter speichert, Esc bricht ab.
        bool Eingabe(float x, float y, float b, float h, float gr)
        {
            float fb = b - 200; Kasten(x, y, fb, h, 6, Th("120812", .9f), Pink);
            // TextField fragt die Schrift (HasCharacter) und nimmt bei selbst geladenen Schriften keine Buchstaben an. Darum fuegen wir sie hier ein.
            var g = Stil(gr, gr > 15, TextAnchor.MiddleLeft, false); const int max = 80; var e = Event.current; bool ok = e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter || e.character == '\n'), ab = e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape; if (ok || ab) e.Use();
            if (e.type == EventType.KeyDown && e.character >= ' ' && e.character != 127 && GUI.GetNameOfFocusedControl() == "museumname")
            { var ed = (TextEditor)GUIUtility.GetStateObject(typeof(TextEditor), GUIUtility.keyboardControl); ed.text = neuerName; if (neuerName.Length < max || ed.hasSelection) ed.ReplaceSelection(e.character.ToString()); neuerName = ed.text; e.Use(); }
            GUI.SetNextControlName("museumname"); var alt = GUI.contentColor; GUI.contentColor = Creme; neuerName = GUI.TextField(R(x + 10, y + 1, fb - 20, h - 2), neuerName, max, g); GUI.contentColor = alt;
            if (fokus && Event.current.type == EventType.Repaint) { GUI.FocusControl("museumname"); fokus = false; }
            float ty = y + h / 2 - 14; if (Taste(x + b - 192, ty, 92, L.T("save"))) ok = true; if (Taste(x + b - 94, ty, 94, L.T("cancel")) || ab) umbenennen = false; return ok;
        }

        void Kacheln()
        {
            int crew = M.Fluege.SelectMany(f => f.Crew).Where(n => HighLogic.CurrentGame.CrewRoster.Crew.Any(q => q.name == n && q.type == ProtoCrewMember.KerbalType.Crew)).Distinct().Count(), bemannt = M.Fluege.Count(f => f.Crew.Count > 0), land = M.Fluege.Sum(f => f.Landungen);
            string erster = M.Fluege.Count > 0 ? L.T("sinceFlight", M.Titel(M.Fluege[0])) : "";
            var k = new List<string[]> { new[] { "zeitleiste", "", L.T("timeline"), erster, "0" }, new[] { "pokal", "", L.T("hall"), L.T("hallSub"), "1" }, new[] { "rakete", M.Fluege.Count.ToString(), L.T("flights"), L.T("crewed", bemannt), "" }, new[] { "crew", crew.ToString(), L.T("crew"), L.T("crewSub"), "" } };
            if (M.HatFunk) k.Add(new[] { "funk", M.FunkGesamt.ToString("N0", L.K), L.T("radio"), L.T("radioSub"), "" }); if (land > 0) k.Add(new[] { "mond", land.ToString(), L.T("landings"), L.T("landingsSub"), "" });
            float w = (B - 2 * Rand - (k.Count - 1) * 10) / k.Count, x = Rand, y = 166, h = 54;
            foreach (var i in k)
            {
                bool tuer = i[4] != "", an = tuer && raum == int.Parse(i[4]), ueber = tuer && Ueber(x, y, w, h);
                Kasten(x, y, w, h, 9, an ? new Color(Pink.r, Pink.g, Pink.b, .16f) : tuer ? new Color(1, 1, 1, ueber ? .1f : .055f) : Color.clear, an || ueber ? Pink : tuer ? new Color(1, 1, 1, .2f) : new Color(1, 1, 1, .07f));
                Symbol(x + 11, y + 15, 24, i[0], an ? Color.white : tuer ? Creme : Zart); float tx = x + 43; if (i[1] != "") { T(tx, y, 90, h, i[1], 21, Creme, true); tx += Breite(i[1], 21, true) + 9; }
                T(tx, y + 9, x + w - tx - 4, 19, i[2], 13, Creme, true); T(tx, y + 27, x + w - tx - 4, 16, Kuerze(i[3], x + w - tx - 4, 11), 11, Matt); if (tuer && Klick(x, y, w, h)) raum = int.Parse(i[4]); x += w + 10;
            }
        }

        // ---------- Raum 1: Zeitleiste ----------
        float ZX(double t, float breite) { return (float)((t - von) / (bis - von) * breite); }
        void Zeitleiste(float y, float h)
        {
            float x = Rand, b = B - 2 * Rand, ix = x + 20, ib = b - 40, ih = h - 32; Kasten(x, y - 28, b, h + 24, 9, new Color(0, 0, 0, .2f), Weiss10); y -= 26;
            var r = R(ix, y, ib, ih + 24); float boden = ih - 6; var e = Event.current;
            if (malen && e.type == EventType.Repaint) { MaleBoegen(Mathf.RoundToInt(r.width), Mathf.RoundToInt(r.height), boden * s); Beschrifte(ib, boden); malen = false; }
            if (zeitbild != null) GUI.DrawTexture(r, zeitbild);
            foreach (var m in marken) T(ix + m.R.x, y + m.R.y, m.R.width, m.R.height, m.Text, m.Gross ? 14 : 12, m.F, m.Flug != null && (m.Gross || m.Flug == wahl), m.Flug == null ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter);
            // Maus: Klick waehlt, Ziehen verschiebt, Rad vergroessert um den Zeiger herum.
            bool drin = r.Contains(e.mousePosition); float mx = (e.mousePosition.x - r.x) / s, my = (e.mousePosition.y - r.y) / s; double mt = von + mx / ib * (bis - von);
            drueber = drin && !zieht ? Treffer(mx, my, ib, boden) : null; if (drueber != null) hinweis = "<b>" + M.Titel(drueber) + "</b>\n" + Museum.Zeittext(drueber.Start) + " · " + Museum.Dauertext(drueber.Dauer(M.Jetzt)) + (drueber.Crew.Count > 0 ? "\n" + string.Join(", ", drueber.Crew.Select(M.Kurz).ToArray()) : drueber.Pilot != "" ? "\n" + M.Kurz(drueber.Pilot) : "\n" + L.T("uncrewed"));
            if (drin && e.type == EventType.ScrollWheel) { double f = e.delta.y > 0 ? 1.25 : .8, sp = Math.Max(3600, Math.Min(maxBis - minVon, (bis - von) * f)); double nv = mt - (mt - von) * sp / (bis - von); nv = Math.Max(minVon, Math.Min(maxBis - sp, nv)); von = nv; bis = nv + sp; malen = true; e.Use(); }
            if (drin && e.type == EventType.MouseDown && e.button == 0) { zieht = true; gezogen = false; zugX = e.mousePosition.x; e.Use(); }
            if (zieht && e.type == EventType.MouseDrag) { float d = e.mousePosition.x - zugX; if (gezogen || Mathf.Abs(d) > 4) { gezogen = true; double v = -d / r.width * (bis - von); v = Math.Max(minVon - von, Math.Min(maxBis - bis, v)); von += v; bis += v; zugX = e.mousePosition.x; malen = true; } e.Use(); }
            if (zieht && e.rawType == EventType.MouseUp) { zieht = false; if (!gezogen) { var f = Treffer(mx, my, ib, boden); if (f != null) Waehle(f); } }
            float ly = y + h - 6; float lx = ix; 
            foreach (var a in new[] { new KeyValuePair<Art, string>(Art.Luft, L.T("kindPlane")), new KeyValuePair<Art, string>(Art.All, L.T("kindSpace")), new KeyValuePair<Art, string>(Art.Fern, L.T("kindFar")), new KeyValuePair<Art, string>(Art.FernBemannt, L.T("kindFarCrew")) }) { Flaeche(lx, ly + 7, 18, 3, ArtFarbe(a.Key)); T(lx + 25, ly, 170, 17, a.Value, 11.5f, Th("CCBBBB")); lx += Breite(a.Value, 11.5f) + 46; }
            Symbol(lx, ly + 2, 12, "stern", Gold); T(lx + 17, ly, 80, 17, L.T("premiere"), 11.5f, Th("CCBBBB")); T(ix + ib - 420, ly, 420, 17, bis - von < (maxBis - minVon) * .98 ? L.T("zoomHint") : L.T("zoomStart"), 11, Th("8A6A7E"), false, TextAnchor.MiddleRight);
        }
        Flug Treffer(float mx, float my, float ib, float boden)
        {
            foreach (var m in marken) if (m.Flug != null && m.R.Contains(new Vector2(mx, my))) return m.Flug; Flug best = null; float guete = float.MaxValue;
            foreach (var f in M.Fluege) { float a = ZX(f.Start, ib), z = Mathf.Max(ZX(f.Bis(M.Jetzt), ib), a + 5), h = ArtHoehe(f.Art); float d = Mathf.Max(0, Mathf.Max(a - mx, mx - z)); if (d > 7 || my < boden - h - 10 || my > boden + 12) continue; float g = d * 1000 + (z - a); if (g < guete) { guete = g; best = f; } } return best;
        }
        void MaleBoegen(int pb, int ph, float boden)
        {
            if (leinwand == null || leinwand.B != pb || leinwand.H != ph) { if (leinwand != null) leinwand.Weg(); leinwand = new Malen.Leinwand(pb, ph); } leinwand.Leeren(); marken.Clear(); int tag = Museum.TagLaenge; double sp = bis - von;
            double[] stufen = { tag / 6.0, tag / 2.0, tag, 2 * tag, 5 * tag, 10 * tag, 25 * tag, 50 * tag, 100 * tag, 200 * tag, 500 * tag, 1000 * tag, 5000 * tag }; double st = stufen.FirstOrDefault(q => sp / q <= 14); if (st == 0) st = sp / 10;
            for (double t = Math.Ceiling(von / st) * st; t < bis; t += st) { float x = ZX(t, pb); leinwand.Strecke(x, 1, 14 * s, boden + 8 * s, new Color(1, 1, 1, .075f)); string txt = Museum.Zeittext(t).Replace(" · 0:00", ""); if (st < tag) txt = txt.Contains(" · ") ? txt.Substring(txt.IndexOf(" · ") + 3) : txt; if (x / s < B - 2 * Rand - 90) marken.Add(new Marke { R = new Rect(x / s + 4, boden / s + 7, 120, 16), Text = txt, F = Matt }); }
            foreach (var f in M.Fluege.OrderBy(f => f == wahl).ThenByDescending(f => f.Dauer(M.Jetzt)))
            {
                float a = ZX(f.Start, pb), z = Mathf.Max(ZX(f.Bis(M.Jetzt), pb), a + 5 * s), h = ArtHoehe(f.Art) * s; if (z < 0 || a > pb) continue; Color c = ArtFarbe(f.Art); bool w = f == wahl;
                if (w) leinwand.Bogen(a, z, boden, h, 9 * s, new Color(c.r, c.g, c.b, .22f), Color.clear); leinwand.Bogen(a, z, boden, h, (w ? 3.4f : 2f) * s, c, new Color(c.r, c.g, c.b, w ? .13f : .02f)); leinwand.Scheibe(z, boden, 3 * s, f.Verloren ? Malen.Hx("FF4040") : c);
            }
            for (float x = 0; x < pb; x += 11 * s) leinwand.Waagerecht(x, x + 7 * s, boden, 2 * s, Knall); zeitbild = leinwand.Fertig();
        }
        void Beschrifte(float ib, float boden)
        {
            var belegt = new List<Rect>(); var genannt = new List<KeyValuePair<string, float>>();
            foreach (var f in M.Fluege.Where(f => f.Name != "" || f == wahl).OrderByDescending(f => f == wahl).ThenByDescending(f => f.Art).ThenByDescending(f => f.Dauer(M.Jetzt)))
            {
                float a = ZX(f.Start, ib), z = Mathf.Max(ZX(f.Bis(M.Jetzt), ib), a + 5), m = (a + z) / 2; if (z < 0 || a > ib) continue; bool gross = f == wahl; string t = M.Titel(f); if (!gross && genannt.Any(q => q.Key == t && Mathf.Abs(q.Value - m) < 170)) continue; float w = Breite(t, gross ? 14 : 12, true) + 8, x = Mathf.Clamp(m - w / 2, 0, ib - w);
                float oben = boden - ArtHoehe(f.Art) - 21; for (float y = oben; y >= (gross ? 0 : Mathf.Max(0, oben - 55)); y -= 9)
                {
                    var r = new Rect(x, y, w, 17); if (belegt.Any(o => o.Overlaps(r)) || M.Fluege.Any(o => o != f && Schneidet(o, r, ib, boden))) continue;
                    genannt.Add(new KeyValuePair<string, float>(t, m)); belegt.Add(new Rect(r.x - 2, r.y, r.width + 4, r.height)); marken.Add(new Marke { R = r, Text = t, F = ArtFarbe(f.Art), Flug = f, Gross = gross }); var c = ArtFarbe(f.Art); c.a = .35f; if (y + 18 < boden - ArtHoehe(f.Art) - 6) { leinwand.Strecke(Mathf.Clamp(m, x + 4, x + w - 4) * s, 1, (y + 18) * s, (boden - ArtHoehe(f.Art) - 2) * s, c); belegt.Add(new Rect(m - 2, y + 17, 4, boden - ArtHoehe(f.Art) - y - 19)); } break;
                }
            }
            foreach (var t in M.Ersttaten.Where(t => t.Schluessel == "ReachedSpace" || (t.Schluessel.Contains("/") && !t.Schluessel.StartsWith(FlightGlobals.GetHomeBodyName() + "/") && (t.Schluessel.EndsWith("/Orbit") || t.Schluessel.EndsWith("/Landing") || t.Schluessel.EndsWith("/SurfaceEVA"))))) { float x = ZX(t.Zeit, ib); if (x >= 0 && x <= ib) Stern(x * s, boden * s, 7.5f * s); }
            zeitbild = leinwand.Fertig();
        }
        bool Schneidet(Flug f, Rect r, float ib, float boden)
        {
            float a = ZX(f.Start, ib), z = Mathf.Max(ZX(f.Bis(M.Jetzt), ib), a + 5), h = ArtHoehe(f.Art); if (z < r.x || a > r.xMax) return false;
            for (int i = 0; i <= 24; i++) { float q = i / 24f, x = Mathf.Lerp(a, z, q), y = boden - 4 * h * q * (1 - q); if (x > r.x - 2 && x < r.xMax + 2 && y > r.y - 1 && y < r.yMax + 1) return true; } return false;
        }
        void Stern(float mx, float my, float g)
        {
            var e = new Vector2[10]; for (int i = 0; i < 10; i++) { float w = Mathf.PI * i / 5 - Mathf.PI / 2, q = i % 2 == 0 ? g : g * .42f; e[i] = new Vector2(mx + Mathf.Cos(w) * q, my + Mathf.Sin(w) * q); }
            for (int y = (int)(my - g - 1); y <= my + g + 1; y++) for (int x = (int)(mx - g - 1); x <= mx + g + 1; x++) { int n = 0; for (int k = 0; k < 9; k++) { float px = x + (k % 3 + .5f) / 3, py = y + (k / 3 + .5f) / 3; bool innen = false; for (int i = 0, j = 9; i < 10; j = i++) if ((e[i].y > py) != (e[j].y > py) && px < (e[j].x - e[i].x) * (py - e[i].y) / (e[j].y - e[i].y) + e[i].x) innen = !innen; if (innen) n++; } leinwand.Punkt(x, y, Gold, n / 9f); }
        }

        // ---------- Plakette ----------
        void Plakette(float y, float h)
        {
            Kasten(Rand, y, B - 2 * Rand, h, 10, new Color(1, 1, 1, .03f), new Color(Pink.r, Pink.g, Pink.b, .4f)); if (wahl == null) { T(Rand + 180, y, B - 2 * Rand - 360, h, L.T(M.Ersttaten.Count > 0 ? "oldCareer" : "noPlaque"), 16, Matt, false, TextAnchor.MiddleCenter, true); return; }
            var f = wahl; float x = Rand + 14, bb = 540, bh = 303.75f; if (fotosVon != f) { fotosVon = f; fotos = M.Akte.FotosZu(f); } Texture foto = f.Bild != "" ? Malen.Datei(M.Akte.Pfad(f.Bild)) : fotos.Count > 0 ? Malen.Datei(M.Akte.Pfad(fotos[fotos.Count - 1])) : null;
            if (foto != null) Ausschnitt(x, y + 14, bb, bh, foto); else { var kb = f.Koerper != "" ? FlightGlobals.Bodies.FirstOrDefault(q => q.bodyName == f.Koerper) : null; Bild(x, y + 14, bb, bh, Malen.Kulisse(f.Art, Mathf.Abs(f.Id.GetHashCode()) % 6, kb, f.Landungen > 0)); T(x, y + 14 + bh + 9, bb, 28, L.T("noPhoto"), 11.5f, Matt, false, TextAnchor.MiddleCenter); }
            if (fotos.Count > 1)
            {
                int fi = Mathf.Max(0, f.Bild != "" ? fotos.IndexOf(f.Bild) : fotos.Count - 1); float fy = y + 14 + bh + 9; T(x, fy, bb, 28, L.T("photoOf", fi + 1, fotos.Count), 11.5f, Matt, false, TextAnchor.MiddleCenter);
                int fn = Taste(x + bb / 2 - 88, fy, 30, "‹") ? fi - 1 : Taste(x + bb / 2 + 58, fy, 30, "›") ? fi + 1 : fi; if (fn != fi) { f.Bild = fotos[(fn + fotos.Count) % fotos.Count]; bildGeaendert = true; if (!M.Akte.Fluege.Contains(f)) M.Akte.Fluege.Add(f); }
            }
            x += bb + 22; float r = B - Rand - 14, b = r - x, yy = y + 12; int nr = M.Fluege.IndexOf(f);
            if (Schreibt("name")) { if (Eingabe(x, yy, b, 34, 20)) Umbenennen(f, neuerName); }
            else
            {
                string t = Kuerze(M.Titel(f).ToUpper(L.K), b - 190, 25, true); T(x, yy, b - 180, 34, t, 25, Creme, true); float tx = x + Breite(t, 25, true) + 10; bool ue = Ueber(tx, yy + 8, 20, 20); Symbol(tx + 2, yy + 10, ue ? 17 : 15, "stift", Zart); if (ue) hinweis = L.T("rename"); if (Klick(tx, yy + 6, 24, 24)) Schreibe("name", f.Name);
                if (nr > 0 && Taste(r - 66, yy + 3, 30, "‹")) Zeige(M.Fluege[nr - 1]); if (nr < M.Fluege.Count - 1 && Taste(r - 30, yy + 3, 30, "›")) Zeige(M.Fluege[nr + 1]); T(r - 160, yy + 3, 86, 28, L.T("xOfY", nr + 1, M.Fluege.Count), 11.5f, Matt, false, TextAnchor.MiddleRight);
            }
            yy += 36; string unter = Schreibt("motto") ? "" : f.Motto != "" ? f.Motto : f.Verloren ? L.T("lost") : f.Laeuft ? L.T("ongoing") : ""; if (Schreibt("motto")) { if (Eingabe(x, yy - 2, b, 22, 13)) { f.Motto = Sauber(neuerName); Behalte(f); } }
            else { if (unter == "") { T(x, yy, b, 18, L.T("subtitleEmpty"), 13, new Color(Matt.r, Matt.g, Matt.b, .45f)); unter = L.T("subtitleEmpty"); } else T(x, yy, b, 18, unter, 13, Zart); Stift(x + Breite(unter, 13) + 8, yy + 2, 13, "motto", f.Motto, L.T("subtitleEdit")); } yy += 24;
            var leute = f.Crew.Count > 0 ? f.Crew : f.Pilot != "" ? new List<string> { f.Pilot } : new List<string>(); if (leute.Count == 0) { Kopf(x, yy, 24, ""); T(x + 32, yy, 200, 24, L.T("uncrewed"), 13.5f, Creme); yy += 30; }
            int zeigen = Math.Min(leute.Count, 4);
            if (f.Orden.Count == 0 && leute.Count > 1) { zeigen = Math.Min(leute.Count, 8); for (int i = 0; i < zeigen; i++) { float cx = x + i % 4 * (b / 4), cy = yy + i / 4 * 29; Kopf(cx, cy, 24, leute[i]); T(cx + 31, cy, b / 4 - 34, 24, Kuerze(M.Kurz(leute[i]), b / 4 - 36, 13.5f), 13.5f, Creme); } yy += (zeigen + 3) / 4 * 29; }
            else
            for (int i = 0; i < zeigen; i++)
            {
                string n = leute[i]; Kopf(x, yy, 24, n); T(x + 32, yy, 90, 24, Kuerze(M.Kurz(n), 88, 13.5f), 13.5f, Creme); var o = f.Orden.Where(q => q.Wer == n).ToList(); float ox = x + 122; int platzF = (int)((b - 122 - 30) / 71); 
                for (int j = 0; j < Math.Min(o.Count, platzF); j++) { Bild(ox, yy + 3, 66, 17.6f, o[j].Bild); if (Ueber(ox, yy + 3, 66, 18)) hinweis = "<b>" + o[j].Name + "</b>\n" + o[j].Text + "\n" + Museum.Zeittext(o[j].Zeit); ox += 71; } if (o.Count > platzF) { T(ox, yy, 40, 24, "+" + (o.Count - platzF), 12, Matt); if (Ueber(ox, yy, 30, 24)) hinweis = string.Join("\n", o.Skip(platzF).Take(16).Select(q => q.Name).ToArray()); } yy += 29;
            }
            if (leute.Count > zeigen) { T(x + 32, yy - 4, b, 16, L.T("andMore", string.Join(", ", leute.Skip(zeigen).Take(8).Select(M.Kurz).ToArray())), 11.5f, Matt); yy += 14; }
            yy += 5; var w = new List<string[]> { new[] { L.T("start"), (f.Ungefaehr ? "≈ " : "") + Museum.Zeittext(f.Start) }, new[] { f.Laeuft ? L.T("underWay") : L.T("duration"), (f.Ungefaehr ? "≈ " : "") + Museum.Dauertext(f.Dauer(M.Jetzt)) } };
            if (f.Landungen > 0) w.Add(new[] { L.T("landings"), L.T("landingsOn", f.Landungen, Museum.ImSatz(Museum.Koerpername(f.Koerper))) }); else if (f.Koerper != "") w.Add(new[] { L.T("target"), Museum.Koerpername(f.Koerper) }); if (f.Experimente > 0) w.Add(new[] { L.T("experiments"), f.Experimente.ToString("N0", L.K) }); if (f.Wissenschaft > 0) w.Add(new[] { L.T("science"), f.Wissenschaft.ToString("N0", L.K) });
            if (f.Hoehe > 0) w.Add(new[] { L.T("altitude"), f.Hoehe >= 1000 ? (f.Hoehe / 1000).ToString("N1", L.K) + " km" : f.Hoehe.ToString("N0", L.K) + " m" }); if (f.Tempo > 0 && (f.Art == Art.Luft || f.Funk == 0)) w.Add(new[] { L.T("topSpeed"), f.Tempo.ToString("N0", L.K) + " m/s" }); if (f.Funk > 0) w.Add(new[] { L.T("radioBox"), L.Z("lines", f.Funk) }); if (f.Orden.Count > 0) w.Add(new[] { L.T("ribbons"), f.Orden.Count.ToString() });
            w = w.Take(f.Funk > 0 ? 4 : 8).ToList(); int spalten = w.Count > 4 ? (w.Count == 5 || w.Count == 6 ? 3 : 4) : w.Count; float y0 = yy, bw = (b - (spalten - 1) * 8) / spalten; for (int i = 0; i < w.Count; i++) { float bx = x + i % spalten * (bw + 8); yy = y0 + i / spalten * 54; Kasten(bx, yy, bw, 46, 7, new Color(1, 1, 1, .05f), Color.clear); T(bx + 10, yy + 5, bw - 12, 15, w[i][0], 11, Th("CC99AA")); T(bx + 10, yy + 20, bw - 12, 22, Kuerze(w[i][1], bw - 14, 15.5f, true), 15.5f, Creme, true); } yy += 56;
            float rest = y + h - 14 - yy; if (rest < 44) return;
            // So viele kurze Wortwechsel, wie wirklich hineinpassen (hoechstens drei).
            var st = Stil(13.5f, false, TextAnchor.UpperLeft, true); string kopfz = f.Funk > 0 ? L.Z("transmissions", f.Funk) : L.T("fromRadio"); string txt = ""; float th = 0; int gezeigt = 0;
            for (int q = 0, bloecke = 0; q < 9 && bloecke < 3; q++)
            {
                string key = f.Id + "#" + (spruchNr + q); List<KeyValuePair<string, string>> sp; if (!spruchCache.TryGetValue(key, out sp)) spruchCache[key] = sp = M.Spruch(f, spruchNr + q); if (sp.Count == 0) break;
                string block = string.Join("\n", sp.Select(z => (z.Key != "" ? "<b>" + Ohne(M.Kurz(z.Key)) + ":</b> " : "") + L.T("quote", Ohne(z.Value))).ToArray()); if (txt != "" && sp.Any(z => txt.Contains(Ohne(z.Value)))) { gezeigt++; continue; } // bei wenig Funk keinen Satz zweimal zeigen
                string neu = txt == "" ? block : txt + "\n<size=" + Mathf.RoundToInt(7 * s) + "> </size>\n" + block; float hh = st.CalcHeight(new GUIContent(neu), (b - 26) * s) / s; if (txt != "" && hh > rest - 34) break; txt = neu; th = hh; gezeigt++; bloecke++;
            }
            if (txt == "") { Premieren(f, x, yy, b, rest); return; }
            float kh = Mathf.Min(rest, th + 34); Flaeche(x, yy, b, kh, new Color(Pink.r, Pink.g, Pink.b, .07f)); Flaeche(x, yy, 3, kh, Pink); Symbol(x + 13, yy + 7, 14, "funk", Zart); T(x + 33, yy + 5, 300, 18, kopfz, 11.5f, Matt);
            if (f.Funk > 1) { bool ue = Ueber(r - 130, yy + 4, 126, 20); T(r - 130, yy + 4, 120, 20, L.T("more"), 11.5f, ue ? Color.white : Zart, false, TextAnchor.MiddleRight); if (Klick(r - 130, yy + 4, 126, 20)) spruchNr += Mathf.Max(1, gezeigt); } T(x + 14, yy + 25, b - 26, kh - 27, txt, 13.5f, Creme, false, TextAnchor.UpperLeft, true); Premieren(f, x, yy + kh + 9, b, rest - kh - 9);
        }
        void Premieren(Flug f, float x, float y, float b, float platzH)
        {
            var l = M.PremierenVon(f); int n = Mathf.Min(l.Count, (int)((platzH - 30) / 22)); if (n < 1) return; float h = 30 + n * 22; Flaeche(x, y, b, h, new Color(Gold.r, Gold.g, Gold.b, .07f)); Flaeche(x, y, 3, h, Gold);
            T(x + 14, y + 4, b - 20, 18, L.T("firstsOnFlight"), 11.5f, Matt); for (int i = 0; i < n; i++) { Symbol(x + 14, y + 26 + i * 22, 13, "stern", Gold); string rechts = i == n - 1 && l.Count > n ? "+" + (l.Count - n) : l[i].Wer.Count > 0 && l[i].Wer.Count < f.Crew.Count ? M.Namen(l[i].Wer) : ""; T(x + 35, y + 23 + i * 22, b - 45, 20, l[i].Titel, 13.5f, Creme); T(x + 35, y + 23 + i * 22, b - 47, 20, rechts, 12.5f, Zart, false, TextAnchor.MiddleRight); }
        }
        static string Ohne(string t) { return t.Replace("<", "‹").Replace(">", "›"); }
        void Zeige(Flug f) { Waehle(f); double sp = bis - von; if (f.Start < von || f.Bis(M.Jetzt) > bis) { von = Math.Max(minVon, Math.Min(maxBis - sp, (f.Start + f.Bis(M.Jetzt)) / 2 - sp / 2)); bis = von + sp; } }
        bool Taste(float x, float y, float b, string t) { bool u = Ueber(x, y, b, 28); Kasten(x, y, b, 28, 6, u ? new Color(Pink.r, Pink.g, Pink.b, .35f) : new Color(1, 1, 1, .07f), u ? Pink : new Color(1, 1, 1, .15f)); T(x, y, b, 27, t, t.Length == 1 ? 18 : 12.5f, Creme, false, TextAnchor.MiddleCenter); return Klick(x, y, b, 28); }
        public void Umbenennen(Flug f, string name)
        {
            f.Name = Sauber(name); malen = true; foreach (var t in M.Ersttaten.Where(t => t.Schiff == "" && t.Zeit >= f.Start && t.Zeit <= f.Bis(M.Jetzt))) t.Schiff = f.Name; Behalte(f);
        }

        // ---------- Raum 2: Ruhmeshalle ----------
        void Ruhmeshalle()
        {
            float y = 232, b = B - 2 * Rand; T(Rand, y, 400, 20, Gesperrt(L.T("firsts")), 13, Th("D9A7C2")); y += 24; bool baender = M.Ersttaten.Any(q => q.Band != null); float kh = baender ? 146 : 98; float w = (b - 3 * 11) / 4; int reihen = (M.Ersttaten.Count + 3) / 4; float sicht = Mathf.Min(reihen, baender ? 2.55f : 3.55f) * (kh + 11);
            if (M.Ersttaten.Count == 0) { T(Rand, y, b, 60, L.T("noFirsts"), 15, Matt, false, TextAnchor.MiddleCenter); sicht = 70; }
            float voll = reihen * (kh + 11); bool rollt = voll > sicht + 1; if (rollt) T(B - Rand - 300, y - 24, 300, 20, L.T("firstsHint", M.Ersttaten.Count), 11, Th("8A6A7E"), false, TextAnchor.MiddleRight);
            var fl = R(Rand, y, b, sicht); if (rollt && fl.Contains(Event.current.mousePosition) && Event.current.type == EventType.ScrollWheel) { rolle.y = Mathf.Clamp(rolle.y + Event.current.delta.y * 26, 0, voll - sicht); Event.current.Use(); }
            GUI.BeginGroup(fl); for (int i = 0; i < M.Ersttaten.Count; i++) { float ky = i / 4 * (kh + 11) - rolle.y; if (ky > -kh && ky < sicht) Karte(M.Ersttaten[i], i % 4 * (w + 11), ky, w, kh); } GUI.EndGroup();
            if (rollt) { float lh = sicht * sicht / voll; Kasten(B - Rand + 7, y + rolle.y / voll * sicht, 5, lh, 2, new Color(Pink.r, Pink.g, Pink.b, .6f), Color.clear); }
            y += sicht + 6; T(Rand, y, 400, 20, Gesperrt(L.T("records")), 13, Th("D9A7C2")); y += 24; int n = Mathf.Max(1, M.Ranglisten.Count); w = (b - (n - 1) * 11) / n; float rh = 170;
            for (int i = 0; i < M.Ranglisten.Count; i++) Rang(M.Ranglisten[i], Rand + i * (w + 11), y, w, rh); y += rh + 10;
            if (M.Bestwerte.Count > 0) { float bh = Mathf.Min(40, H - 12 - y); Flaeche(Rand, y, b, bh, new Color(Pink.r, Pink.g, Pink.b, .07f)); Flaeche(Rand, y, 3, bh, Pink); Symbol(Rand + 14, y + bh / 2 - 9, 18, "medaille", Gold); T(Rand + 40, y, b - 46, bh, string.Join("   ·   ", M.Bestwerte.Select(q => "<b>" + q.Replace("|", ":</b> ")).ToArray()), 12.5f, Creme); }
        }
        void Karte(Ersttat t, float x, float y, float w, float h)
        {
            bool solo = t.Wer.Count == 1 && !t.Unbemannt; float puls = t.Neu ? .5f + .5f * Mathf.Sin((Time.unscaledTime - neuSeit) * 4) : 0;
            if (t.Neu) Kasten(x, y, w, h, 10, Malen.Hx("5A4320", .9f), Malen.Hx("2A1D16", .9f), Gold, 2); else if (solo) Kasten(x, y, w, h, 10, Th("5E2447"), Th("28142A"), Pink); else Kasten(x, y, w, h, 10, new Color(1, 1, 1, .035f), Weiss10);
            if (t.Neu) { Flaeche(x + 4, y + 4, w - 8, h - 8, new Color(1, .82f, .48f, .1f * puls)); T(x + w - 60, y + 9, 48, 17, L.T("new"), 12, Gold, true, TextAnchor.MiddleRight); }
            T(x + 14, y + 9, w - 60, 17, Museum.Zeittext(t.Zeit), 11, Matt); T(x + 14, y + 26, w - 20, 22, Kuerze(t.Titel, w - 24, 15, true), 15, Creme, true); float kx = x + 14; var leute = t.Wer.Count > 0 ? t.Wer.Take(4).ToList() : new List<string> { "" }; foreach (string n in leute) { Kopf(kx, y + 57, 26, n); kx += 19; } kx += 16;
            string wer = t.Wer.Count == 1 && t.Unbemannt ? t.Wer[0] : M.Namen(t.Wer); if (t.Wer.Count > 2 && Breite(wer, 12.5f, true) > x + w - kx - 8) wer = L.T("nKerbals", t.Wer.Count); float wg = t.Wer.Count > 2 && Breite(wer, 14, true) > x + w - kx - 8 ? 12.5f : 14;
            T(kx, y + 52, x + w - kx - 6, 19, Kuerze(wer, x + w - kx - 8, wg, true), wg, Creme, true); if (t.Schiff != "") T(kx, y + 70, x + w - kx - 6, 17, Kuerze(t.Schiff, x + w - kx - 8, 11.5f), 11.5f, Zart); if (t.Band != null) Bild(x + 14, y + 99, 120, 32, t.Band); if (Ueber(x, y, w, h) && t.Wer.Count > 2) hinweis = string.Join(", ", t.Wer.Select(M.Kurz).ToArray());
        }
        void Rang(Rangliste r, float x, float y, float w, float h)
        {
            Kasten(x, y, w, h, 10, new Color(0, 0, 0, .2f), Weiss10); Symbol(x + 14, y + 11, 16, r.Symbol, Zart); T(x + 37, y + 8, w - 45, 22, r.Titel, 13.5f, Creme, true); double max = r.Werte.Max(q => q.Value); float yy = y + 38;
            foreach (var p in r.Werte) { Kopf(x + 14, yy, 20, p.Key); T(x + 41, yy, 62, 20, Kuerze(M.Kurz(p.Key), 60, 12), 12, Creme); float bb = w - 41 - 62 - 66 - 8; Kasten(x + 103, yy + 6, bb, 9, 4, new Color(1, 1, 1, .06f), Color.clear); Kasten(x + 103, yy + 6, Mathf.Max(10, bb * (float)(p.Value / max)), 9, 4, M.Farbe(p.Key), Color.clear); T(x + w - 72, yy, 60, 20, (r.Einheit != "" ? L.T(r.Einheit, p.Value.ToString(r.Komma ? "N1" : "N0", L.K)) : p.Value.ToString(r.Komma ? "N1" : "N0", L.K)), 12, Creme, true, TextAnchor.MiddleRight); yy += 25; }
        }
        void Tipp()
        {
            if (Event.current.type != EventType.Repaint) return; var g = Stil(12, false, TextAnchor.UpperLeft, true); var c = new GUIContent(hinweis); var gr = Stil(12, false, TextAnchor.UpperLeft, false).CalcSize(c); float w = Mathf.Min(gr.x / s + 2, 330), h = g.CalcHeight(c, w * s) / s; var m = Event.current.mousePosition / s; float x = Mathf.Min(m.x + 14, B - w - 28), y = m.y + 18; if (y + h + 14 > H) y = m.y - h - 20;
            Kasten(x, y, w + 20, h + 14, 7, Th("120812", .98f), Pink); T(x + 10, y + 7, w + 2, h + 2, hinweis, 12, Creme, false, TextAnchor.UpperLeft, true);
        }
    }
}
