// Kleine Malstube: runde Flaechen, Verlaeufe, Kreise und die Flugboegen der Zeitleiste.
using System; using System.Collections.Generic; using System.IO; using UnityEngine;

namespace KerbalChronicles
{
    public static class Malen
    {
        static readonly Dictionary<string, Texture2D> lager = new Dictionary<string, Texture2D>();
        public static Color Hx(string h, float a = 1) { Color c; ColorUtility.TryParseHtmlString("#" + h, out c); c.a = a; return c; }
        static Texture2D Neu(int b, int h, Color32[] p) { var t = new Texture2D(b, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave }; t.SetPixels32(p); t.Apply(false); return t; }

        public static Texture2D Rund(int r, Color oben, Color unten, Color rand, float dicke)
        {
            string k = "r" + r + oben + unten + rand + dicke; Texture2D t; if (lager.TryGetValue(k, out t) && t != null) return t;
            int n = 2 * r + 8; var p = new Color32[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float dx = Mathf.Max(0, Mathf.Max(r - (x + .5f), x + .5f - (n - r))), dy = Mathf.Max(0, Mathf.Max(r - (y + .5f), y + .5f - (n - r)));
                float d = r > 0 ? r - Mathf.Sqrt(dx * dx + dy * dy) : 1; if (dx == 0 || dy == 0) d = Mathf.Min(Mathf.Min(x + .5f, n - x - .5f), Mathf.Min(y + .5f, n - y - .5f)); 
                float a = Mathf.Clamp01(d + .5f); Color c = Color.Lerp(unten, oben, y / (n - 1f)); float kante = dicke > 0 ? Mathf.Clamp01(dicke + .5f - d) : 0;
                float ra = rand.a * kante, ga = ra + c.a * (1 - ra); Color m = ga > 0 ? (rand * ra + c * c.a * (1 - ra)) / ga : Color.clear; m.a = ga * a; p[y * n + x] = m;
            }
            return lager[k] = Neu(n, n, p);
        }
        public static Texture2D Quer(params Color[] stufen)
        {
            string k = "q"; foreach (var c in stufen) k += c; Texture2D t; if (lager.TryGetValue(k, out t) && t != null) return t;
            var p = new Color32[256]; for (int x = 0; x < 256; x++) { float f = x / 255f * (stufen.Length - 1); int i = Mathf.Min((int)f, stufen.Length - 2); p[x] = Color.Lerp(stufen[i], stufen[i + 1], f - i); }
            return lager[k] = Neu(256, 1, p);
        }
        public static Texture2D Kreis(Color f)
        {
            string k = "k" + f; Texture2D t; if (lager.TryGetValue(k, out t) && t != null) return t; const int n = 96; var p = new Color32[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float d = n / 2f - 1 - Mathf.Sqrt((x - n / 2f + .5f) * (x - n / 2f + .5f) + (y - n / 2f + .5f) * (y - n / 2f + .5f)); var c = f; c.a *= Mathf.Clamp01(d + .5f); p[y * n + x] = c; }
            return lager[k] = Neu(n, n, p);
        }
        // Kraeftigste Farbe einer Flagge. Die Texturen liegen nur auf der Grafikkarte, deshalb der Umweg ueber eine kleine Kopie.
        public static Color Leitfarbe(Texture t)
        {
            if (t == null) return Color.gray; var rt = RenderTexture.GetTemporary(48, 32, 0, RenderTextureFormat.ARGB32); var alt = RenderTexture.active; Texture2D k = null;
            try
            {
                Graphics.Blit(t, rt); RenderTexture.active = rt; k = new Texture2D(48, 32, TextureFormat.RGBA32, false); k.ReadPixels(new Rect(0, 0, 48, 32), 0, 0); k.Apply(); var fach = new float[24]; var summe = new Color[24];
                foreach (Color c in k.GetPixels()) { float h, q, v; Color.RGBToHSV(c, out h, out q, out v); float g = c.a * q * q * v; if (g < .05f) continue; int i = (int)(h * 24) % 24; fach[i] += g; summe[i] += c * g; }
                int b = 0; for (int i = 1; i < 24; i++) if (fach[i] > fach[b]) b = i; return fach[b] > 4 ? summe[b] / fach[b] : Color.gray;
            }
            catch (Exception e) { Debug.LogWarning("[KerbalChronicles] Flaggenfarbe: " + e.Message); return Color.gray; }
            finally { RenderTexture.active = alt; RenderTexture.ReleaseTemporary(rt); if (k != null) UnityEngine.Object.Destroy(k); }
        }
        // Gemalte Kulisse fuer Fluege ohne Foto: Himmel, Weltraum oder fremde Oberflaeche.
        public static Texture2D Kulisse(Art art, int spielart, Color boden)
        {
            bool fern = art == Art.Fern || art == Art.FernBemannt; string key = "kulisse" + (fern ? "f" + boden : art.ToString()) + spielart; Texture2D t; if (lager.TryGetValue(key, out t) && t != null) return t;
            const int W = 640, Ho = 360; var p = new Color32[W * Ho]; var z = new System.Random(spielart * 97 + 13); float o = spielart * 17.3f; Color b0 = Color.Lerp(new Color(.52f, .52f, .54f), boden, .3f); b0.a = 1;
            Color[] tief = { Hx("16346B"), Hx("0F4C81"), Hx("3A2C6E"), Hx("1E5A8C"), Hx("5A2F63"), Hx("17406F") }, warm = { Hx("F2B27A"), Hx("BFE3F2"), Hx("F28C6A"), Hx("E9D9A6"), Hx("F5A3A3"), Hx("C8E6D8") };
            for (int y = 0; y < Ho; y++) for (int x = 0; x < W; x++)
            {
                float u = x / (float)W, v = y / (float)Ho; Color c;
                if (art == Art.Luft)
                {
                    const float see = .24f; if (v > see) { float q = (v - see) / (1 - see); c = Color.Lerp(warm[spielart], tief[spielart], Mathf.Pow(q, .55f)); float w = Mathf.PerlinNoise(u * 4 + o, v * 11 + o) * .65f + Mathf.PerlinNoise(u * 11 + o, v * 26) * .35f; c = Color.Lerp(c, Color.white, Mathf.SmoothStep(0, 1, (w - .56f) * 4) * .75f * Mathf.Clamp01(1.3f - q)); }
                    else { float q = v / see; c = Color.Lerp(tief[spielart] * .45f, Color.Lerp(tief[spielart], warm[spielart], .55f), q * q); c += Color.white * (Mathf.PerlinNoise(u * 26 + o, v * 160) > .7f ? .05f * q : 0); }
                }
                else
                {
                    float n = Mathf.PerlinNoise(u * 3 + o, v * 3 + o); c = Color.Lerp(Hx("05060D"), Hx("141A3A"), n * n * 1.1f);
                    if (fern)
                    {
                        float px = (u - (.2f + spielart * .11f)) * W, py = (v - .76f) * Ho, r = 34, d = Mathf.Sqrt(px * px + py * py); if (d < r + 3) { float licht = Mathf.Clamp01(.55f - (px + py * -.6f) / r * .6f), wolke = Mathf.PerlinNoise(px * .07f + o, py * .1f); var k = Color.Lerp(Hx("2A62B8"), Color.white, Mathf.SmoothStep(0, 1, (wolke - .5f) * 4) * .7f) * (.12f + licht); c = Color.Lerp(k, c, Mathf.Clamp01(d - r + .5f)); }
                        float rand = .3f + .1f * Mathf.PerlinNoise(u * 2.2f + o, 1) + .035f * Mathf.PerlinNoise(u * 9 + o, 5) + .008f * Mathf.PerlinNoise(u * 50, o); if (v < rand) { float q = (rand - v) / rand, g = Mathf.PerlinNoise(u * 14 / (.35f + q) + o, q * 26) * .5f + Mathf.PerlinNoise(u * 70, q * 70 + o) * .25f + Mathf.PerlinNoise(u * 5 + o, q * 6) * .35f; c = b0 * (.32f + g * .62f) * (1.12f - q * .55f); }
                    }
                    else
                    {
                        float px = (u - .5f - (spielart - 2.5f) * .12f) * W, py = v * Ho + 640, r = 800, d = Mathf.Sqrt(px * px + py * py); float q = (r - d) / 160;
                        if (d < r) { float w = Mathf.PerlinNoise(px * .012f + o, py * .03f) * .6f + Mathf.PerlinNoise(px * .04f, py * .09f + o) * .4f, land = Mathf.PerlinNoise(px * .006f + o * 2, py * .012f); c = Color.Lerp(Hx("174A8C"), Hx("2F6B3C"), Mathf.SmoothStep(0, 1, (land - .52f) * 8)); c = Color.Lerp(c, Color.white, Mathf.SmoothStep(0, 1, (w - .5f) * 4) * .85f) * (1.05f - q * .45f); c = Color.Lerp(Hx("9ED4FF"), c, Mathf.Clamp01(q * 7)); }
                        else c += Hx("4FA8FF") * Mathf.Exp(-(d - r) / 9) * .8f;
                    }
                }
                c.a = 1; p[y * W + x] = c;
            }
            if (art != Art.Luft) for (int i = 0; i < 260; i++) { int x = z.Next(2, W - 2), y = z.Next((int)(Ho * .3f), Ho - 2); var u = p[y * W + x]; if (u.r > 60 || u.g > 62) continue; float g = (float)z.NextDouble(); g = g * g; byte h = (byte)(70 + 185 * g); p[y * W + x] = new Color32(h, h, (byte)Mathf.Min(255, h + 18), 255); if (g > .8f) { p[y * W + x + 1] = p[y * W + x - 1] = p[(y + 1) * W + x] = p[(y - 1) * W + x] = new Color32((byte)(h / 2), (byte)(h / 2), (byte)(h / 2 + 9), 255); } }
            return lager[key] = Neu(W, Ho, p);
        }
        public static Texture2D Datei(string pfad)
        {
            Texture2D t; if (lager.TryGetValue(pfad, out t)) return t; 
            try { if (File.Exists(pfad)) { t = new Texture2D(2, 2, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, hideFlags = HideFlags.HideAndDontSave }; if (!ImageConversion.LoadImage(t, File.ReadAllBytes(pfad), true)) { UnityEngine.Object.Destroy(t); t = null; } } }
            catch (Exception e) { Debug.LogWarning("[KerbalChronicles] Bild " + pfad + ": " + e.Message); t = null; }
            return lager[pfad] = t;
        }
        // Beim Schliessen die grossen Fotos freigeben, die kleinen Flaechen duerfen bleiben.
        public static void FotosWeg() { foreach (var k in new List<string>(lager.Keys)) if (lager[k] != null && lager[k].width > 400) { UnityEngine.Object.Destroy(lager[k]); lager.Remove(k); } }

        // ---- Leinwand fuer die Zeitleiste ----
        public class Leinwand
        {
            public readonly int B, H; readonly Color32[] p; Texture2D t;
            public Leinwand(int b, int h) { B = b; H = h; p = new Color32[b * h]; }
            public void Leeren() { Array.Clear(p, 0, p.Length); }
            public void Punkt(int x, int y, Color c, float a) // y von oben
            {
                a *= c.a; if (x < 0 || y < 0 || x >= B || y >= H || a <= .003f) return; int i = (H - 1 - y) * B + x; Color32 u = p[i]; float ua = u.a / 255f, ga = a + ua * (1 - a);
                p[i] = new Color32((byte)((c.r * 255 * a + u.r * ua * (1 - a)) / ga), (byte)((c.g * 255 * a + u.g * ua * (1 - a)) / ga), (byte)((c.b * 255 * a + u.b * ua * (1 - a)) / ga), (byte)(ga * 255));
            }
            public void Strecke(float x, float dicke, float von, float bis, Color c) { for (int y = (int)von; y < bis; y++) for (int i = Mathf.FloorToInt(x - dicke); i <= x + dicke; i++) Punkt(i, y, c, Mathf.Clamp01(dicke / 2 + .5f - Mathf.Abs(i + .5f - x))); }
            public void Waagerecht(float x0, float x1, float y, float dicke, Color c) { for (int x = Mathf.Max(0, (int)x0); x < x1 && x < B; x++) for (int j = Mathf.FloorToInt(y - dicke); j <= y + dicke; j++) Punkt(x, j, c, Mathf.Clamp01(dicke / 2 + .5f - Mathf.Abs(j + .5f - y))); }
            public void Scheibe(float x, float y, float r, Color c) { for (int j = (int)(y - r - 1); j <= y + r + 1; j++) for (int i = (int)(x - r - 1); i <= x + r + 1; i++) Punkt(i, j, c, Mathf.Clamp01(r + .5f - Mathf.Sqrt((i + .5f - x) * (i + .5f - x) + (j + .5f - y) * (j + .5f - y)))); }
            // Flugbogen: Abstand zur Parabel, je Bildpunkt genau einmal gemalt (sonst wuerden Naehte sichtbar).
            public void Bogen(float x0, float x1, float boden, float hoehe, float dicke, Color c, Color fuellung)
            {
                const int N = 72; var qx = new float[N + 1]; var qy = new float[N + 1]; for (int i = 0; i <= N; i++) { float f = i / (float)N; qx[i] = Mathf.Lerp(x0, x1, f); qy[i] = boden - 4 * hoehe * f * (1 - f); }
                var naehe = new Dictionary<int, float>();
                for (int s = 0; s < N; s++)
                {
                    float ax = qx[s], ay = qy[s], bx = qx[s + 1], by = qy[s + 1], r = dicke / 2 + 1; if (Mathf.Max(ax, bx) < -r || Mathf.Min(ax, bx) > B + r) continue; float lx = bx - ax, ly = by - ay, l2 = Mathf.Max(1e-5f, lx * lx + ly * ly);
                    for (int y = Mathf.Max(0, (int)(Mathf.Min(ay, by) - r)); y <= Mathf.Max(ay, by) + r && y < H; y++) for (int x = Mathf.Max(0, (int)(Mathf.Min(ax, bx) - r)); x <= Mathf.Max(ax, bx) + r && x < B; x++)
                    { float px = x + .5f, py = y + .5f, f = Mathf.Clamp01(((px - ax) * lx + (py - ay) * ly) / l2), ex = px - ax - f * lx, ey = py - ay - f * ly, d = Mathf.Sqrt(ex * ex + ey * ey), alt; int k = y * B + x; if (!naehe.TryGetValue(k, out alt) || d < alt) naehe[k] = d; }
                }
                if (fuellung.a > 0) for (int x = Mathf.Max(0, (int)x0); x < x1 && x < B; x++) { float f = Mathf.Clamp01((x + .5f - x0) / (x1 - x0)); for (int y = Mathf.Max(0, (int)(boden - 4 * hoehe * f * (1 - f))); y < boden; y++) Punkt(x, y, fuellung, 1); }
                foreach (var e in naehe) Punkt(e.Key % B, e.Key / B, c, Mathf.Clamp01(dicke / 2 + .5f - e.Value));
            }
            public Texture2D Fertig() { if (t == null) t = new Texture2D(B, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave }; t.SetPixels32(p); t.Apply(false); return t; }
            public void Weg() { if (t != null) UnityEngine.Object.Destroy(t); t = null; }
        }
    }
}
