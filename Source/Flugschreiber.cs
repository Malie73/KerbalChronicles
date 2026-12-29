// Schreibt neue Fluege mit: Name, Crew, Start, Ende, Hoehe, Tempo, Landungen, Wissenschaft und den letzten Screenshot.
using System; using System.IO; using System.Linq; using UnityEngine;

namespace KerbalChronicles
{
    [KSPAddon(KSPAddon.Startup.Instantly, true)]
    public class Flugschreiber : MonoBehaviour
    {
        float naechste; bool offen, defekt; Flug letzter; Vessel letztes; Vessel.Situations vorher; int rampe;

        void Awake()
        {
            DontDestroyOnLoad(gameObject);
            GameEvents.onVesselRecovered.Add(Geborgen); GameEvents.OnScienceRecieved.Add(Wissenschaft); GameEvents.onGameStateSaved.Add(Gespeichert);
        }
        void OnDestroy() { GameEvents.onVesselRecovered.Remove(Geborgen); GameEvents.OnScienceRecieved.Remove(Wissenschaft); GameEvents.onGameStateSaved.Remove(Gespeichert); }
        static bool Karriere { get { return HighLogic.CurrentGame != null && !string.IsNullOrEmpty(HighLogic.SaveFolder) && (HighLogic.CurrentGame.Mode == Game.Modes.CAREER || HighLogic.CurrentGame.Mode == Game.Modes.SCIENCE_SANDBOX || HighLogic.CurrentGame.Mode == Game.Modes.SANDBOX); } }

        void Update()
        {
            if (defekt || Time.unscaledTime < naechste) return; naechste = Time.unscaledTime + 1f;
            if (!HighLogic.LoadedSceneIsFlight || !FlightGlobals.ready || !Karriere) { if (letzter != null && letzter.Laeuft) try { Fotografiert(letzter); } catch (Exception e) { Fehler(e); } letztes = null; letzter = null; Vermisste(); return; }
            try { Mitschreiben(); } catch (Exception e) { Fehler(e); }
        }
        void Fehler(Exception e) { defekt = true; Debug.LogError("[KerbalChronicles] Flugschreiber angehalten: " + e); }

        void Mitschreiben()
        {
            var v = FlightGlobals.ActiveVessel; if (v == null || v.rootPart == null) return;
            if (v.situation == Vessel.Situations.PRELAUNCH) { rampe = (int)v.rootPart.launchID; letztes = null; return; }
            if (v.isEVA || v.vesselType == VesselType.Flag || v.vesselType == VesselType.Debris || v.vesselType == VesselType.SpaceObject) return;
            bool fliegt = v.situation == Vessel.Situations.FLYING || v.situation == Vessel.Situations.SUB_ORBITAL || v.situation == Vessel.Situations.ORBITING || v.situation == Vessel.Situations.ESCAPING;
            if (rampe > 0 && !fliegt) return; // Rollen auf der Startbahn ist noch kein Flug
            if (letztes != v) { letztes = v; letzter = Finde(v, rampe > 0 && rampe == (int)v.rootPart.launchID); rampe = 0; vorher = v.situation; blick = DateTime.UtcNow; }
            var f = letzter; if (f == null || !f.Laeuft) return;
            if (Time.unscaledTime > naechsterBlick || v.state == Vessel.State.DEAD) Fotografiert(f);
            if (v.state == Vessel.State.DEAD) { f.Verloren = true; Beende(f); return; }
            if (f.EchtStart == 0) f.EchtStart = DateTime.UtcNow.Ticks;
            f.Zuletzt = Planetarium.GetUniversalTime(); f.Schiff = v.persistentId; foreach (var k in v.GetVesselCrew()) if (!f.Crew.Contains(k.name)) { f.Crew.Add(k.name); offen = true; }
            var heimat = FlightGlobals.GetHomeBody(); var b = v.mainBody;
            if (b == heimat)
            {
                if (v.altitude > f.Hoehe) f.Hoehe = v.altitude;
                if (v.altitude < b.atmosphereDepth) { if (v.srfSpeed > f.Tempo) f.Tempo = v.srfSpeed; } else f.ImAll = true;
            }
            else if (b != Planetarium.fetch.Sun) { if (f.Koerper != b.bodyName) { f.Koerper = b.bodyName; offen = true; } f.ImAll = true; }
            if (vorher != v.situation)
            {
                bool unten = v.situation == Vessel.Situations.LANDED || v.situation == Vessel.Situations.SPLASHED, flog = vorher == Vessel.Situations.FLYING || vorher == Vessel.Situations.SUB_ORBITAL || vorher == Vessel.Situations.ORBITING || vorher == Vessel.Situations.ESCAPING;
                if (unten && v.srfSpeed > 1) return; // erst zaehlen, wenn das Schiff steht
                if (unten && flog && b != heimat) { f.Landungen++; offen = true; }
                vorher = v.situation;
            }
        }

        static Flug Finde(Vessel v, bool frisch)
        {
            var akte = Akte.Aktuell; int nr = (int)v.rootPart.launchID; double start = v.launchTime;
            var f = nr > 0 ? akte.Fluege.FirstOrDefault(x => x.StartNr == nr) : null;
            // Frisch von der Rampe, aber die Startnummer gibt es schon: Der alte Start wurde zurueckgespult.
            if (f != null && frisch && f.EchtStart > 0) { akte.Fluege.Remove(f); f = null; }
            // Schnellladen vor das Ende: Der Flug geht weiter.
            if (f != null && !f.Laeuft && f.Ende > Planetarium.GetUniversalTime() + 1) { f.Ende = -1; f.Verloren = false; }
            if (f == null) f = akte.Fluege.FirstOrDefault(x => x.StartNr == 0 && Math.Abs(x.Start - start) < 300);
            if (f == null)
            {
                f = new Flug { Id = "s" + nr + "_" + start.ToString("F0", System.Globalization.CultureInfo.InvariantCulture), Name = KSP.Localization.Localizer.Format(v.vesselName ?? ""), Start = start, StartNr = nr, Eigen = true, EchtStart = DateTime.UtcNow.Ticks };
                akte.Fluege.Add(f); akte.Speichern(); Debug.Log("[KerbalChronicles] Neuer Flug: " + f.Name);
            }
            return f;
        }

        // Kein Bergungsereignis und kein Schiff mehr: Der Flug endete mit einem Absturz. Geprueft wird je Szene einmal, sobald alle Schiffe geladen sind.
        GameScenes geprueft = GameScenes.LOADING; float pruefzeit;
        void Vermisste()
        {
            var szene = HighLogic.LoadedScene; if (szene != GameScenes.SPACECENTER && szene != GameScenes.TRACKSTATION) { geprueft = GameScenes.LOADING; pruefzeit = 0; return; }
            if (geprueft == szene || !Karriere || FlightGlobals.fetch == null) return; if (pruefzeit == 0) { pruefzeit = Time.unscaledTime + 4; return; } if (Time.unscaledTime < pruefzeit) return; geprueft = szene; pruefzeit = 0;
            try
            {
                long naechste = HighLogic.CurrentGame.launchID; double jetzt = Planetarium.GetUniversalTime();
                foreach (var f in Akte.Aktuell.Fluege.Where(x => x.Laeuft && x.StartNr > 0 && x.StartNr < naechste && x.Start <= jetzt && x.EchtStart > 0).ToList())
                {
                    if (FlightGlobals.Vessels.Any(v => v != null && v.protoVessel != null && (v.vesselType != VesselType.Debris || v.protoVessel.GetVesselCrew().Count > 0) && v.vesselType != VesselType.Flag && v.protoVessel.protoPartSnapshots.Any(p => p.launchID == f.StartNr))) continue;
                    f.Verloren = true; double z = f.Zuletzt; Beende(f); if (z > f.Start) { f.Ende = z; Akte.Aktuell.Speichern(); }
                }
            }
            catch (Exception e) { Fehler(e); }
        }

        void Beende(Flug f)
        {
            f.Ende = Planetarium.GetUniversalTime(); if (f == letzter) Fotografiert(f); if (f.Bild == "" && f.Fotos.Count > 0) f.Bild = f.Fotos[f.Fotos.Count - 1]; offen = false; Akte.Aktuell.Speichern();
            Debug.Log("[KerbalChronicles] Flug beendet: " + f.Name);
        }
        // Jeder Screenshot gehoert zu dem Flug, der gerade gesteuert wird. So mischen sich parallele Missionen nicht.
        DateTime blick; float naechsterBlick;
        void Fotografiert(Flug f)
        {
            naechsterBlick = Time.unscaledTime + 5; var o = new DirectoryInfo(Path.Combine(KSPUtil.ApplicationRootPath, "Screenshots")); o.Refresh(); if (!o.Exists) return; var seit = blick; blick = DateTime.UtcNow;
            foreach (var d in o.GetFiles().Where(x => (x.Extension.ToLowerInvariant() == ".png" || x.Extension.ToLowerInvariant() == ".jpg") && x.LastWriteTimeUtc >= seit).OrderBy(x => x.LastWriteTimeUtc)) { string n = "Screenshots/" + d.Name; if (!f.Fotos.Contains(n)) { f.Fotos.Add(n); offen = true; } }
        }

        void Geborgen(ProtoVessel p, bool schnell)
        {
            if (defekt || p == null || !Karriere) return;
            try
            {
                var f = Akte.Aktuell.Fluege.FirstOrDefault(x => x.Laeuft && x.Schiff == p.persistentId); if (f == null && p.GetVesselCrew().Count > 0) { var namen = p.GetVesselCrew().Select(k => k.name).ToList(); f = Akte.Aktuell.Fluege.FirstOrDefault(x => x.Laeuft && x.Eigen && x.EchtStart > 0 && x.Crew.Intersect(namen).Any()); }
                if (f != null) Beende(f);
            }
            catch (Exception e) { Fehler(e); }
        }
        void Wissenschaft(float punkte, ScienceSubject s, ProtoVessel p, bool umgekehrt)
        {
            if (defekt || p == null || !Karriere) return;
            try { var f = Akte.Aktuell.Fluege.FirstOrDefault(x => x.Schiff == p.persistentId && x.EchtStart > 0); if (f != null) { f.Experimente++; f.Wissenschaft += punkte; offen = true; } } catch (Exception e) { Fehler(e); }
        }
        void Gespeichert(Game g) { if (!offen || defekt || !Karriere) return; try { offen = false; Akte.Aktuell.Speichern(); } catch (Exception e) { Fehler(e); } }
    }
}
