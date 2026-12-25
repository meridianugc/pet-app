using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "underpark": off Summit Street, down the ramp under The Vantage, once round the hall, park,
    /// walk to the elevator, up to the penthouse, back down, and drive out. Pictures 1520-1535, underpark-report.txt.
    public partial class Life
    {
        /// Tour "rampsites": where a ramp down to a garage could go at every other home. For each home the best few
        /// places, and a picture from above with them drawn in (1540-<home>.png, rampsites-report.txt).
        IEnumerator RampSiteShots(System.Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "rampsites-report.txt"), log.ToString()); }
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); Save.minute = 12.5f * 60; Save.villa = 1; Save.cottage = Mathf.Max(1, Save.cottage); Save.carClaimed = true;
            string land = "";
            foreach (var h in Homes)
            {
                if (h.Kind == "tower") continue;
                if (h.Land != land)
                {
                    if (Abroad.Here != null) { var old = Abroad.Here; old.Root.gameObject.SetActive(false); Abroad.Here = null; Abroad.Unload(old); }
                    var to = Abroad.Lands.Find(l => l.Id == h.Land); yield return BuildLand(to, null); Save.abroad = h.Land; to.Root.gameObject.SetActive(true); yield return null;
                    You.ResetAll(); You.Grid = null; You.Place(to.Arrive, 0); Abroad.Here = to; land = h.Land;
                }
                if (!HomeDoor(h, out var door, out float face)) { Note(h.Key + ": no door"); continue; }
                door.y = 0; You.ResetAll(); You.Grid = null; You.Place(door, 0); if (land != "") Abroad.Stream(door, true);
                for (float t = 0; t < 2; t += Time.unscaledDeltaTime) yield return null;
                var list = FindRamps(h, door, 60, 6.4f, 21); if (list.Count == 0) list = FindRamps(h, door, 110, 6.4f, 21);
                Note(h.Key + " (" + h.Name + ") door " + door.x.ToString("0.0") + ", " + door.z.ToString("0.0") + " ground " + GroundAt(door.x, door.z).ToString("0.0") + ": " + (list.Count == 0 ? "NOWHERE" : ""));
                var marks = new List<GameObject>(); int n = 0;
                foreach (var (at, yaw, score, rough, road) in list)
                {
                    Note($"   {++n}: mouth ({at.x:0.0}, {at.z:0.0}) yaw {yaw:0} height {at.y:0.00}, uneven {rough:0.00}, road {road:0} m out, {Flat(at - door).magnitude:0} m from the door, score {score:0.0}");
                    var q = Quaternion.Euler(0, yaw, 0); var tint = Shapes.Glow(Shapes.Hex(n == 1 ? "#FF3B30" : n == 2 ? "#FFB020" : "#3478F6"));
                    var g = Shapes.Box(null, at + q * new Vector3(0, 0, 10.5f) + Vector3.up * 0.8f, new Vector3(6.4f, 0.2f, 21), tint, "mark"); g.transform.rotation = q; marks.Add(g);
                    var m = Shapes.Box(null, at + Vector3.up * 1.6f, new Vector3(6.4f, 1.6f, 0.6f), tint, "mark"); m.transform.rotation = q; marks.Add(m);
                }
                var pin = Shapes.Box(null, new Vector3(door.x, GroundAt(door.x, door.z) + 2, door.z), new Vector3(1.4f, 4, 1.4f), Shapes.Glow(Shapes.Hex("#34C759")), "door"); marks.Add(pin);
                Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Rig.Cam.fieldOfView = 60; var eye = new Vector3(door.x, GroundAt(door.x, door.z) + 95, door.z); Rig.Focus = door; Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.Euler(90, 0, 0));
                yield return snap("1540-" + h.Key, 1.2f); foreach (var g in marks) Destroy(g);
            }
        }

        /// Open, level ground w wide and len long, clear of every wall, tree and road, with a road to pull out onto. The best few, best first.
        List<(Vector3 at, float yaw, float score, float rough, float road)> FindRamps(HomePlace h, Vector3 door, float reach, float w, float len)
        {
            var land = door.z < -5000 ? Abroad.At(door) : null; var walls = new List<Rect>(); var zone = new Rect(door.x - reach - 60, door.z - reach - 60, reach * 2 + 120, reach * 2 + 120);
            foreach (var r in land != null ? land.Solids : Car.Solids) if (r.Overlaps(zone)) walls.Add(r); if (land == null) foreach (var r in Town.Solids) if (r.Overlaps(zone)) walls.Add(r);
            foreach (var r in land != null ? land.Parking : Town.Parking) if (r.Overlaps(zone)) walls.Add(r); walls.AddRange(Upright(zone)); if (land == null) walls.AddRange(ParkingGarage.Keep);
            if (h.Kind != "maple" && GarageSite(h) is (Vector3 ga, float _)) walls.Add(new Rect(ga.x - 6.5f, ga.z - 6.5f, 13, 13));
            foreach (var t in FindObjectsOfType<Thing>()) if (zone.Contains(new Vector2(t.Stand.x, t.Stand.z))) walls.Add(new Rect(t.Stand.x - 0.8f, t.Stand.z - 0.8f, 1.6f, 1.6f));
            bool Hit(Rect r) { foreach (var b in walls) if (b.Overlaps(r)) return true; return false; }
            var all = new List<(Vector3 at, float yaw, float score, float rough, float road)>();
            for (float x = -reach; x <= reach; x += 1.5f) for (float z = -reach; z <= reach; z += 1.5f) for (int k = 0; k < 4; k++)
                    {
                        float away = Mathf.Sqrt(x * x + z * z); if (away > reach) continue;
                        var q = Quaternion.Euler(0, k * 90, 0); var at = new Vector3(door.x + x, 0, door.z + z); Vector3 In(float a, float b) => at + q * new Vector3(a, 0, b);
                        Vector3 c0 = In(-w / 2 - 0.4f, -1), c1 = In(w / 2 + 0.4f, len + 0.6f); var foot = Rect.MinMaxRect(Mathf.Min(c0.x, c1.x), Mathf.Min(c0.z, c1.z), Mathf.Max(c0.x, c1.x), Mathf.Max(c0.z, c1.z)); if (Hit(foot)) continue;
                        float road = -1; bool ok = true;
                        for (float a = 1; a < 30 && ok; a += 1.5f) { var p = In(0, -a); if (Town.OnRoad(p)) { road = a; break; } if (Hit(new Rect(p.x - 2.2f, p.z - 2.2f, 4.4f, 4.4f))) ok = false; }
                        if (!ok || road < 0) continue;
                        float lo = 9999, hi = -9999; for (int i = -1; i <= 1 && ok; i++) for (int j = 0; j <= 6 && ok; j++) { var p = In(i * w * 0.5f, len * j / 6f); if (Town.OnRoad(p) || !Town.Walkable(p)) ok = false; else { float g = GroundAt(p.x, p.z); lo = Mathf.Min(lo, g); hi = Mathf.Max(hi, g); } }
                        if (!ok || hi - lo > 1.6f) continue;
                        float y = GroundAt(at.x, at.z); all.Add((new Vector3(at.x, y, at.z), k * 90, away * 0.6f + road + (hi - lo) * 25, hi - lo, road));
                    }
            all.Sort((a, b) => a.score.CompareTo(b.score)); var few = new List<(Vector3 at, float yaw, float score, float rough, float road)>();
            foreach (var a in all) { if (few.Count == 3) break; if (!few.Exists(f => Flat(f.at - a.at).magnitude < 9)) few.Add(a); }
            return few;
        }

        IEnumerator BasementShots(System.Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "underpark-report.txt"), log.ToString()); }
            void Check(string what, bool ok) { if (!ok) bad++; Note((ok ? "ok    " : "WRONG ") + what); }
            Hud.CloseModal(); You.ResetAll(); Save.minute = 14 * 60; Save.money = 60000; Save.day = 9; R.apts = true;
            if (!Save.carClaimed) { ClaimCar(); Hud.CloseModal(); }
            var b = Basement.ById(Basement.FirstId); string At(Vector3 p) { var q = b.Local(p.x, p.z); return "(" + q.x.ToString("0.0") + ", " + q.y.ToString("0.0") + ", height " + p.y.ToString("0.0") + ")"; }
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; Rig.Snap(); }
            Rig.Bounds = Town.CamBounds; You.Place(b.World(35, 0, -3), 0); yield return new WaitForSecondsRealtime(1);
            Cam(b.World(41.2f, 0, 8), 12, 24, 26); yield return snap("1520-street", 3);

            // Every bay that's free can be reached on foot, and so can the elevator.
            foreach (var name in new[] { "Wagon", "Hauler" })
            {
                int index = System.Array.FindIndex(Car.Lineup, x => x.Name == name); if (index < 0) { Note("no car " + name); continue; }
                if (InCar) { MyCar.Stop(); ExitCar(); } Destroy(MyCar.gameObject); Save.car = index; Save.carGarage = 0; yield return null;
                Shooting = false; SpawnMyCar(); Shooting = true; yield return null; You.ResetAll(); EnterCar();
                int bumps = 0; string where = ""; void Bump(float v) { bumps++; if (bumps < 6) where += "  " + v.ToString("0.0") + " at " + At(MyCar.transform.position); } MyCar.Bumped += Bump;
                Dash.ShotGas = Dash.ShotSteer = 0; Dash.ShotBrake = false; bool first = name == "Wagon";
                MyCar.transform.SetPositionAndRotation(b.World(42.6f, 0, -3), b.Turn); MyCar.Stop(); MyCar.Fuel = 100; Rig.Mode = CameraRig.View.Chase; Rig.Walker = MyCar.transform; Rig.Snap();
                if (first) yield return snap("1521-top-of-ramp", 2);
                bool ok = false;
                yield return Go(new[] { (42.6f, 6f), (42.6f, 20f), (42.4f, 30f), (42.4f, 41f), (41, 47.5f), (36, 51.6f), (28, 52), (12, 52), (6, 49.5f), (4, 44), (4, 38), (6, 33.5f), (12, 32), (22, 32) }, first ? new Dictionary<int, string> { { 2, "1522-ramp" }, { 4, "1523-hall" }, { 8, "1524-aisle" }, { 13, "1525-lobby-side" } } : null, r => ok = r);
                Check(name + " drives down and round, " + bumps + " bumps" + where, ok && bumps == 0); bumps = 0; where = "";
                if (!first) { yield return Go(new[] { (30f, 33f) }, null, r => ok = r); MyCar.transform.SetPositionAndRotation(b.World(24, -Basement.Deep, 34), Quaternion.Euler(0, 270 + b.Yaw, 0)); yield return Go(new[] { (12f, 34f), (8, 36), (6.4f, 42), (8.4f, 46.6f), (14, 48.4f), (33, 48.6f), (38, 46), (39.8f, 40), (39.8f, 30), (39.8f, 12), (39.8f, -3) }, new Dictionary<int, string> { { 8, "1533-way-out" } }, r => ok = r); Check(name + " drives back out, " + bumps + " bumps" + where + " ends " + At(MyCar.transform.position), ok && bumps == 0 && Basement.Here == null); MyCar.Bumped -= Bump; continue; }
                MyCar.Bumped -= Bump;

                // Into the first of your own bays.
                MyCar.transform.SetPositionAndRotation(b.BaySpot(0) + b.Turn * new Vector3(0.3f, 0, 0.8f), Quaternion.Euler(0, b.BayYaw(0) + 6, 0)); MyCar.Stop(); Rig.Snap(); yield return snap("1526-your-bay", 2);
                bool can = ParkAction(out var text, out var act); Check("park button: " + text, can); act?.Invoke(); yield return new WaitForSecondsRealtime(3);
                Check("parked in garage " + Save.carGarage + " bay " + Save.carBay + ", you at " + At(You.transform.position) + " feet " + ParkingGarage.FootY.ToString("0.0"), Save.carGarage == b.Id && !InCar && Mathf.Abs(ParkingGarage.FootY + Basement.Deep) < 0.1f);
                yield return snap("1527-out-of-car", 1); Dash.ShotGas = -1;
                int cant = 0; for (int i = 0; i < b.Bays.Length; i++) if (b.Valid(i) && i != 0) { var way = Basement.Route(You.transform.position, b.BaySpot(i), ParkingGarage.FootY); if (way == null || way.Count == 0) cant++; } Check("free bays you can't walk to: " + cant, cant == 0);
                You.WalkTo(b.LiftStand); float w = 0; while (You.Moving && w < 30) { w += Time.deltaTime; yield return null; }
                Check("walked to the elevator, " + At(You.transform.position), (You.transform.position - b.LiftStand).magnitude < 0.8f); You.transform.rotation = Quaternion.Euler(0, b.LiftOut + 180, 0); Rig.ShoulderFrom(b.LiftOut + 180); yield return snap("1528-elevator", 2.5f);
                You.StepTo(b.LiftCab); w = 0; while (!Hud.Busy && w < 6) { w += Time.deltaTime; yield return null; } Check("floor buttons come up when you step in", Hud.Busy); yield return snap("1529-buttons", 1.5f); Hud.CloseModal();
                StartCoroutine(RideFromGarage(b, 24)); w = 0; while (!(garageRide && ParkingGarage.FootY > -4) && w < 12) { w += Time.deltaTime; yield return null; } Shot("1530-going-up"); while (!InTower && w < 20) { w += Time.deltaTime; yield return null; } yield return snap("1531-glass-ride", 3);
                w = 0; while (towerRide && w < 40) { w += Time.deltaTime; yield return null; } Check("on floor " + Tower.OnFloor, InTower && Tower.OnFloor == 24 && !towerRide); yield return snap("1532-penthouse", 1);
                OpenFloorPicker(); yield return snap("1534-tower-buttons", 1.5f); Hud.CloseModal();
                StartCoroutine(RideToGarage(b)); w = 0; yield return null; while ((towerRide || garageRide) && w < 60) { w += Time.deltaTime; yield return null; }
                Check("back in the garage, " + At(You.transform.position) + " feet " + ParkingGarage.FootY.ToString("0.0"), Basement.Here == b && !InTower && Mathf.Abs(ParkingGarage.FootY + Basement.Deep) < 0.1f); yield return snap("1535-back-down", 1.5f);

                // Up the ramp on foot, and the car is still there after closing the game.
                You.WalkTo(b.World(39.6f, 0, -2)); w = 0; while (You.Moving && w < 70) { w += Time.deltaTime; yield return null; } Check("walked up the ramp to the street, " + At(You.transform.position) + " feet " + ParkingGarage.FootY.ToString("0.0"), b.Local(You.transform.position.x, You.transform.position.z).y < 0 && Mathf.Abs(ParkingGarage.FootY) < 0.1f);
                Destroy(MyCar.gameObject); yield return null; Shooting = false; SpawnMyCar(); Shooting = true; Check("after a restart the car is at " + At(MyCar.transform.position), (MyCar.transform.position - b.BaySpot(0)).magnitude < 0.5f);
            }
            if (InCar) { MyCar.Stop(); ExitCar(); }
            Save.minute = 21 * 60 + 30; You.Place(b.World(35, 0, -3), 0); Cam(b.World(41.2f, -1, 14), 8, 16, 22); yield return snap("1536-night", 3);
            Note(bad == 0 ? "ALL OK" : bad + " WRONG");

            void Shot(string n) => ScreenCapture.CaptureScreenshot(Path.Combine(folder, n + ".png"));
            IEnumerator Go((float x, float z)[] way, Dictionary<int, string> pics, System.Action<bool> done)
            {
                Time.captureDeltaTime = 1 / 15f; int mask = Rig.Cam.cullingMask; Rig.Cam.cullingMask = 0; bool fine = true;
                for (int i = 0; i < way.Length && fine; i++)
                {
                    var to = b.World(way[i].x, 0, way[i].z); float t = 0;
                    while (true)
                    {
                        var p = MyCar.transform.position; var d = to - p; d.y = 0; if (d.magnitude < 2) break;
                        Dash.ShotSteer = GarageTour.Steer(p, MyCar.transform.eulerAngles.y, to); Dash.ShotGas = MyCar.Speed < (Mathf.Abs(Dash.ShotSteer) > 0.4f ? 3.2f : 5.5f) ? 1 : 0; t += Time.deltaTime;
                        if (t > 15) { Note("  STUCK at " + At(p) + " going to " + way[i]); fine = false; break; }
                        yield return null;
                    }
                    if (pics != null && pics.TryGetValue(i, out var name)) { Rig.Cam.cullingMask = mask; yield return null; yield return null; Shot(name); yield return null; yield return null; Rig.Cam.cullingMask = 0; }
                }
                Dash.ShotGas = Dash.ShotSteer = 0; float stop = 0; while (Mathf.Abs(MyCar.Speed) > 0.3f && stop < 8) { stop += Time.deltaTime; yield return null; } MyCar.Stop();
                Rig.Cam.cullingMask = mask; Time.captureDeltaTime = 0; done(fine);
            }
        }
    }
}
