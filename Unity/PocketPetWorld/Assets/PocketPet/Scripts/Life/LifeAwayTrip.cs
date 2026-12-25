using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tours "awaysweden" and "awayitaly": a whole trip as a player has it. Fly over, watch the landing,
    /// come through passport control and the baggage hall, walk the terminal, then outside open the map,
    /// follow the blue line to a place you own in a rental car, and take the taxi there.
    /// Report: away-report.txt.
    public partial class Life
    {
        IEnumerator AwayTripShots(Func<string, float, IEnumerator> snap, string folder, string id)
        {
            var log = new StringBuilder();
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "away-report.txt"), log.ToString()); }
            void Check(string what, bool ok) => Note((ok ? "ok    " : "FAIL  ") + what);
            IEnumerator Until(Func<bool> done, float limit) { float c = 0; while (!done() && c < limit) { c += Time.unscaledDeltaTime; yield return null; } }
            IEnumerator Use(Thing t, int act = 0)
            {
                You.ResetAll(); You.Enqueue(t, t.Acts[act]); float w = 0;
                while (You.Current != null && w < 45) { w += Time.deltaTime; yield return null; }
                Check("used " + t.Title, w < 45); You.ResetAll();
            }
            bool italy = id == "italy"; int n = italy ? 1100 : 1140; string Name(string s) => n++ + "-" + s;
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar();
            SetSpeed(1); Save.day = 8; Save.minute = 9 * 60; Save.money = Mathf.Max(Save.money, 3000000); Save.wanted = 0; CameraRig.ThirdPerson = true;
            // Own a hotel or guest house there, so there's something of yours to find.
            string mine = italy ? "hotelf" : "nordstjarna"; if (E.Get(mine) == null) { BuyBiz(mine); Hud.CloseModal(); }
            string own = Ceo.Def(mine).Name; Note("owned: " + own + " " + (E.Get(mine) != null));

            // ----- The flight, and the landing in six pictures.
            EnterTerminal(airHome, airHome.Entry, 0); BuyTicket(id, 1); CheckInNow(); Save.cleared = true; Board();
            yield return new WaitForSecondsRealtime(1); StartCoroutine(Flight());
            yield return Until(() => clouds != null && clouds.gameObject.activeSelf, 90); yield return new WaitForSecondsRealtime(3); Hud.CloseModal(); skipFlight = true;
            var land = LandOf(id); yield return Until(() => Abroad.Here == land, 400); Save.minute = 13 * 60;
            for (int i = 0; i < 6 && flying; i++) yield return snap(Name("landing-" + (i + 1)), i == 0 ? 1.5f : 2.4f);
            yield return Until(() => !flying, 90);
            var w = Hall.In; Check("in the terminal over your shoulder", w != null && w.Id == "airport"); if (w == null) yield break;
            Note("terminal took " + w.LongestPiece.ToString("0") + " ms at its longest piece, " + PerfLog.UsedGb.ToString("0.00") + " GB used");
            yield return snap(Name("at-the-gate"), 1.5f);
            yield return Use(w.Passport); Check("through passport control", !arriving); Rig.Yaw = 180; Rig.Snap(); yield return snap(Name("into-the-baggage-hall"), 2f);
            yield return Use(w.BagClaim); yield return snap(Name("at-the-belt"), 1f);

            // ----- The terminal from where people stand.
            void Look(Vector3 eye, Vector3 at, float fov) { Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Rig.Focus = w.O + at; Rig.Cam.fieldOfView = fov; Rig.Cam.transform.SetPositionAndRotation(w.O + eye, Quaternion.LookRotation(at - eye)); }
            foreach (var (what, eye, at, fov) in new[]
            {
                ("baggage-hall", V3(66, 1.9f, 14.5f), V3(62, 1, 7), 70f), ("belt-close", V3(63.9f, 1.7f, 6.4f), V3(61.2f, 0.6f, 8.8f), 62f), ("mural", V3(63, 2.2f, 8), V3(72, 2.3f, 8.6f), 80f), ("front-hall", V3(36, 2, 2), V3(33, 1.9f, 14), 75f), ("desks", V3(30, 1.8f, 5.2f), V3(26, 1.5f, 12), 70f),
                ("security", V3(38, 2, 13.5f), V3(33, 1.4f, 21), 70f), ("passport", V3(66, 1.9f, 25), V3(63.5f, 1.5f, 20), 78f), ("shops", V3(37, 2, 23.6f), V3(24, 1.6f, 28), 74f), ("gates", V3(28, 2, 34), V3(36, 1.7f, 48), 75f), ("out-the-window", V3(18, 2, 44.8f), V3(30, -2, 72), 75f), ("news-and-kiosks", V3(18, 2, 3), V3(5, 1.8f, 12), 75f),
            }) { Look(eye, at, fov); yield return snap(Name(what), 1.2f); }
            Rig.Cam.fieldOfView = 60; Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Snap();
            yield return Use(w.ArriveDoor); yield return Until(() => Hall.In == null, 5); Check("outside", Hall.In == null); yield return snap(Name("outside"), 3f);

            // ----- The map, on foot.
            var places = AwayPlaces(land); var hers = places.Find(p => p.Mine); Check("your place is on the map: " + (hers != null ? hers.Name : "none"), hers != null); Note(places.Count + " places on the map");
            OpenMap(); yield return snap(Name("map"), 2f); Hud.CloseModal();
            TaxiMenu(land); yield return snap(Name("taxi-dial"), 1.5f); Hud.CloseModal();

            // ----- A rental, with the blue line home on the road and the minimap.
            StartRental(land); Hud.CloseModal(); yield return new WaitForSecondsRealtime(2); Check("in the rental", InCar);
            if (hers != null)
            {
                SetWaypoint(hers.Go, hers.Name); yield return null; yield return null; Note($"route to {hers.Name}: {PathLength(routeRaw):0} m, {routeRaw.Count} corners"); Check("there's a route by road", routeRaw.Count > 2);
                Time.captureDeltaTime = 1 / 30f; float clock = 0, stuck = 0, slow = 0; int shot = 0, frame = 0, mask = Rig.Cam.cullingMask;
                while (waypoint != null && clock < 150)
                {
                    var p = MyCar.transform.position; float acc = 0, ahead = 14 + Mathf.Abs(MyCar.Speed) * 0.3f; var cur = Flat(p); var aim = routeRaw.Count > 0 ? routeRaw[routeRaw.Count - 1] : cur;
                    for (int k = 1; k < routeRaw.Count; k++) { float l = (routeRaw[k] - cur).magnitude; if (acc + l >= ahead) { aim = Vector3.Lerp(cur, routeRaw[k], (ahead - acc) / Mathf.Max(l, 0.01f)); break; } acc += l; cur = routeRaw[k]; }
                    aim.y = p.y; Dash.ShotSteer = GarageTour.Steer(p, MyCar.transform.eulerAngles.y, aim); // Slow down for a bend that's coming up, as anybody would.
                    var beyond = PathPoint(routeRaw, Flat(p), ahead + 32) - Flat(p); bool bend = beyond.sqrMagnitude > 4 && Vector3.Angle(MyCar.transform.forward, beyond) > 14;
                    float want = Mathf.Abs(Dash.ShotSteer) > 0.5f ? 8 : bend ? 10 : 26; Dash.ShotGas = MyCar.Speed < want ? 1 : 0; Dash.ShotBrake = MyCar.Speed > want + 3;
                    clock += Time.deltaTime; stuck = Mathf.Abs(MyCar.Speed) < 0.5f ? stuck + Time.deltaTime : 0; slow = Mathf.Max(slow, stuck);
                    if (stuck > 6) { Note($"stuck at {p.x - land.Origin.x:0},{p.z - land.Origin.y:0}"); break; }
                    // Drawing is slow on the test machine: one frame in 12 keeps the country loading around us.
                    Rig.Cam.cullingMask = frame++ % 12 == 0 ? mask : 0; MyCar.Fuel = 100;
                    if (clock > 4 + shot * 18 && shot < 8) { shot++; Rig.Cam.cullingMask = mask; Time.captureDeltaTime = 0; yield return snap(Name("drive-" + shot), 0.4f); Time.captureDeltaTime = 1 / 30f; }
                    yield return null;
                }
                Rig.Cam.cullingMask = mask; Dash.ShotSteer = Dash.ShotGas = 0; Time.captureDeltaTime = 0; Note($"drove {clock:0} s, longest stop {slow:0.0} s, {(waypoint == null ? "arrived" : "not there yet")}, now at {MyCar.transform.position.x - land.Origin.x:0},{MyCar.transform.position.z - land.Origin.y:0}");
                Dash.ShotGas = -1; Dash.ShotSteer = 0; Dash.ShotBrake = false;
                OpenMap(); yield return snap(Name("map-on-the-road"), 2f); Hud.CloseModal(); ClearWaypoint(false, true);
                MyCar.Stop(); ExitCar(); yield return null; TaxiTo(land, hers, 20); yield return snap(Name("taxi-dropped-you"), 4f); Check("standing at your place", (You.transform.position - hers.Go).magnitude < 4);
            }
            Note("done, " + PerfLog.UsedGb.ToString("0.00") + " GB used");
        }

        /// The spot `along` metres further on, from `from` through the corners of a route.
        static Vector3 PathPoint(List<Vector3> route, Vector3 from, float along)
        {
            for (int i = 1; i < route.Count; i++) { float l = (route[i] - from).magnitude; if (l >= along) return Vector3.Lerp(from, route[i], along / Mathf.Max(l, 0.01f)); along -= l; from = route[i]; }
            return from;
        }
    }
}
