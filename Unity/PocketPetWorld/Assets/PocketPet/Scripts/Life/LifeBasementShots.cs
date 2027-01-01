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
        /// places, and a picture from above with them drawn in (1540-<home>.png, rampsites-report.txt). "rampfar" looks
        /// wider for the homes abroad, and says what small things would have to move.
        IEnumerator RampSiteShots(System.Func<string, float, IEnumerator> snap, string folder, bool far = false)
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
                if (far && land == "") continue;
                var list = far ? FindRampsFar(h, door, Note) : FindRamps(h, door, 60, 6.4f, 21); if (list.Count == 0 && !far) list = FindRamps(h, door, 110, 6.4f, 21);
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
                Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Rig.Cam.fieldOfView = 60; var eye = new Vector3(door.x, GroundAt(door.x, door.z) + (far ? 290 : 95), door.z); Rig.Focus = door; Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.Euler(90, 0, 0));
                yield return snap("1540-" + h.Key, 1.2f); foreach (var g in marks) Destroy(g);
            }
        }

        /// Tour "bizsites": everything you can own, where its door is, and the ground round it as a picture a program can
        /// read (1 m to a dot: red = wall 200, small thing 120, road 60; green = can be walked on; blue = height, 8 cm a step
        /// from the number in the report), with a photo from above. For choosing where the ramps under the businesses go.
        IEnumerator BizSiteShots(System.Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "bizsites-report.txt"), log.ToString()); }
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); Save.minute = 12.5f * 60; string land = ""; var seen = new List<Vector3>();
            var list = new List<OwnPlace>(EveryPlace); list.Sort((a, b) => string.CompareOrdinal(a.Land, b.Land));
            foreach (var p in list)
            {
                if (p.Home != null) continue;
                if (p.Land != land)
                {
                    if (Abroad.Here != null) { var old = Abroad.Here; old.Root.gameObject.SetActive(false); Abroad.Here = null; Abroad.Unload(old); }
                    var to = Abroad.Lands.Find(l => l.Id == p.Land); yield return BuildLand(to, null); Save.abroad = p.Land; to.Root.gameObject.SetActive(true); yield return null;
                    You.ResetAll(); You.Grid = null; You.Place(to.Arrive, 0); Abroad.Here = to; land = p.Land;
                }
                if (!DoorOf(p, out var door, out float face)) { Note(p.Key + " (" + p.Name + "): no door"); continue; }
                string line = $"{p.Key}|{p.Name}|{p.Land}|{WhereOf(p)}|{door.x:0.0}|{door.z:0.0}|{face:0}";
                int near = seen.FindIndex(s => Flat(s - door).magnitude < 25); if (near >= 0) { Note(line + "|same view as number " + near); continue; }
                seen.Add(door); door.y = 0; You.ResetAll(); You.Grid = null; You.Place(door, 0); if (land != "") Abroad.Stream(door, true);
                for (float t = 0; t < 2; t += Time.unscaledDeltaTime) yield return null;
                float low = GroundMap(door, Path.Combine(folder, "map-" + (seen.Count - 1) + ".png"));
                Note(line + $"|map {seen.Count - 1}|from {Mathf.FloorToInt(door.x) - MapR}|{Mathf.FloorToInt(door.z) - MapR}|low {low:0.00}");
                Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Rig.Cam.fieldOfView = 60; Rig.Focus = door; Rig.Cam.transform.SetPositionAndRotation(new Vector3(door.x, GroundAt(door.x, door.z) + 150, door.z), Quaternion.Euler(90, 0, 0));
                yield return snap("2200-" + p.Key, 1);
            }
        }

        const int MapR = 160;
        float GroundMap(Vector3 door, string file)
        {
            const int N = MapR * 2; var land = door.z < -5000 ? Abroad.At(door) : null; var zone = new Rect(Mathf.FloorToInt(door.x) - MapR, Mathf.FloorToInt(door.z) - MapR, N, N);
            var red = new byte[N, N]; var high = new float[N, N]; var open = new bool[N, N]; float low = 9999;
            void Draw(Rect r)
            {
                if (!r.Overlaps(zone)) return; bool little = r.width < 1.6f && r.height < 1.6f;
                int x0 = Mathf.Max(0, Mathf.FloorToInt(r.xMin - zone.x)), x1 = Mathf.Min(N - 1, Mathf.FloorToInt(r.xMax - zone.x)), z0 = Mathf.Max(0, Mathf.FloorToInt(r.yMin - zone.y)), z1 = Mathf.Min(N - 1, Mathf.FloorToInt(r.yMax - zone.y));
                for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++) red[x, z] = (byte)Mathf.Max(red[x, z], little ? 120 : 200);
            }
            foreach (var r in land != null ? land.Solids : Car.Solids) Draw(r); if (land == null) { foreach (var r in Town.Solids) Draw(r); foreach (var r in ParkingGarage.Keep) Draw(r); }
            foreach (var r in land != null ? land.Parking : Town.Parking) Draw(r); foreach (var r in Upright(zone)) Draw(r);
            foreach (var t in FindObjectsOfType<Thing>()) if (zone.Contains(new Vector2(t.Stand.x, t.Stand.z))) Draw(new Rect(t.Stand.x - 0.7f, t.Stand.z - 0.7f, 1.4f, 1.4f));
            for (int x = 0; x < N; x++) for (int z = 0; z < N; z++)
                {
                    var p = new Vector3(zone.x + x + 0.5f, 0, zone.y + z + 0.5f); if (red[x, z] < 200 && Town.OnRoad(p)) red[x, z] = 60;
                    if (land != null && land.OnWater(new Vector2(p.x, p.z))) red[x, z] = 200;
                    open[x, z] = Town.Walkable(p); high[x, z] = GroundAt(p.x, p.z); low = Mathf.Min(low, high[x, z]);
                }
            var dots = new Color32[N * N]; for (int x = 0; x < N; x++) for (int z = 0; z < N; z++) dots[z * N + x] = new Color32(red[x, z], (byte)(open[x, z] ? 255 : 0), (byte)Mathf.Clamp(Mathf.RoundToInt((high[x, z] - low) / 0.08f), 0, 255), 255);
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false); tex.SetPixels32(dots); File.WriteAllBytes(file, tex.EncodeToPNG()); Destroy(tex);
            return low;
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

        /// The same for a narrow one-lane ramp, up to 190 m out. Everything is drawn into a
        /// 1 m grid first, so it's quick. Small things (a tree, a lamp) may be in the way: they're counted, not ruled out.
        List<(Vector3 at, float yaw, float score, float rough, float road)> FindRampsFar(HomePlace h, Vector3 door, System.Action<string> note)
        {
            const int R = 230, N = R * 2; const float reach = 190; var land = Abroad.At(door); var zone = new Rect(door.x - R, door.z - R, N, N);
            var big = new bool[N, N]; var small = new byte[N, N]; var road = new bool[N, N]; var open = new bool[N, N]; var high = new float[N, N];
            bool Wet(int i, int j) => land.OnWater(new Vector2(zone.x + i + 0.5f, zone.y + j + 0.5f));
            void Draw(Rect r)
            {
                if (!r.Overlaps(zone)) return; bool little = r.width < 1.6f && r.height < 1.6f;
                int x0 = Mathf.Max(0, Mathf.FloorToInt(r.xMin - zone.x)), x1 = Mathf.Min(N - 1, Mathf.FloorToInt(r.xMax - zone.x)), z0 = Mathf.Max(0, Mathf.FloorToInt(r.yMin - zone.y)), z1 = Mathf.Min(N - 1, Mathf.FloorToInt(r.yMax - zone.y));
                for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++) if (little) small[x, z] = 1; else big[x, z] = true;
            }
            foreach (var r in land.Solids) Draw(r); foreach (var r in land.Parking) Draw(r); foreach (var r in Upright(zone)) Draw(r);
            foreach (var t in FindObjectsOfType<Thing>()) if (zone.Contains(new Vector2(t.Stand.x, t.Stand.z))) Draw(new Rect(t.Stand.x - 1, t.Stand.z - 1, 2, 2));
            for (int x = 0; x < N; x++) for (int z = 0; z < N; z++) { var p = new Vector3(zone.x + x + 0.5f, 0, zone.y + z + 0.5f); road[x, z] = Town.OnRoad(p); open[x, z] = Town.Walkable(p); high[x, z] = GroundAt(p.x, p.z); }
            var all = new List<(Vector3 at, float yaw, float score, float rough, float road)>(); int walls = 0, steep = 0, noRoad = 0; var trees = new Dictionary<Vector3, int>();
            for (float x = -reach; x <= reach; x += 1.5f) for (float z = -reach; z <= reach; z += 1.5f) for (int k = 0; k < 12; k += 3)
                    {
                        float away = Mathf.Sqrt(x * x + z * z); if (away > reach) continue;
                        var q = Quaternion.Euler(0, k * 30, 0); Vector3 ax = q * Vector3.right, az = q * Vector3.forward; bool ok = true; int little = 0; float lo = 9999, hi = -9999;
                        bool Cell(float a, float b, out int i, out int j) { i = Mathf.FloorToInt(R + x + ax.x * a + az.x * b); j = Mathf.FloorToInt(R + z + ax.z * a + az.z * b); return i >= 0 && j >= 0 && i < N && j < N; }
                        for (int a = -3; a <= 3 && ok; a++) for (int b = -1; b <= 18 && ok; b++)
                            {
                                if (!Cell(a, b, out int i, out int j) || big[i, j] || !Cell(a * 3, b, out int i3, out int j3) || Wet(i3, j3)) { ok = false; break; }      // not on a bridge either
                                if (small[i, j] > 0) { little++; if (little > 6) ok = false; } else if (!open[i, j] || road[i, j]) ok = false;
                                lo = Mathf.Min(lo, high[i, j]); hi = Mathf.Max(hi, high[i, j]);
                            }
                        if (!ok) { walls++; continue; }
                        float level = (lo + hi) / 2;
                        for (int a = -4; a <= 20 && ok; a += 2) for (int b = 20; b <= 39 && ok; b += 2) if (!Cell(a, b, out int i, out int j) || Wet(i, j) || high[i, j] < level - 3) ok = false;
                        if (!ok) { walls++; continue; }
                        if (hi - lo > 3.6f) { steep++; continue; }
                        float reached = -1; for (int b = 2; b < 45 && ok; b++) for (int a = -2; a <= 2 && ok; a++) { if (!Cell(a, -b, out int i, out int j) || big[i, j] || Wet(i, j) || Mathf.Abs(high[i, j] - level) > 1 + b * 0.14f) { ok = false; if (b > 14) reached = 30; } else if (a == 0 && road[i, j]) { reached = b; ok = false; } }
                        if (ok) reached = 30;           // no street, but open ground to drive off over
                        if (reached < 0) { noRoad++; continue; }
                        var at = new Vector3(door.x + x, level, door.z + z); all.Add((at, k * 30, away * 0.5f + reached + (hi - lo) * 9 + little * 4, hi - lo, reached)); trees[at + Vector3.up * k * 1000] = little;
                    }
            note($"   {h.Key}: {all.Count} spots work; {walls} blocked by walls or water, {steep} too steep, {noRoad} with no street to pull out onto");
            all.Sort((a, b) => a.score.CompareTo(b.score)); var few = new List<(Vector3 at, float yaw, float score, float rough, float road)>();
            foreach (var a in all) { if (few.Count == 4) break; if (few.Exists(f => Flat(f.at - a.at).magnitude < 14)) continue; few.Add(a); note($"      number {few.Count}: {(trees.TryGetValue(a.at + Vector3.up * Mathf.RoundToInt(a.yaw / 30) * 1000, out int few1) ? few1 : 0)} m2 of small things to move"); }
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
                yield return Go(new[] { (42.6f, 6f), (42.6f, 20f), (42.4f, 30f), (42.4f, 41f), (41, 47.5f), (36, 51.6f), (28, 52), (13, 51.4f), (8, 49), (5.2f, 44.5f), (4.6f, 39), (6.4f, 34), (12, 32), (22, 32) }, first ? new Dictionary<int, string> { { 2, "1522-ramp" }, { 4, "1523-hall" }, { 8, "1524-aisle" }, { 13, "1525-lobby-side" } } : null, r => ok = r);
                Check(name + " drives down and round, " + bumps + " bumps" + where, ok && bumps == 0); bumps = 0; where = "";
                if (!first) { MyCar.transform.SetPositionAndRotation(b.World(24, -b.Deep, 34), Quaternion.Euler(0, 270 + b.Yaw, 0)); yield return Go(new[] { (12f, 34f), (8, 36), (6.4f, 42), (8.4f, 46.6f), (14, 48.4f), (33, 48.6f), (38, 46), (39.8f, 40), (39.8f, 30), (39.8f, 12), (39.8f, -3) }, new Dictionary<int, string> { { 8, "1533-way-out" } }, r => ok = r); Check(name + " drives back out, " + bumps + " bumps" + where + " ends " + At(MyCar.transform.position), ok && bumps == 0 && Basement.Here == null); MyCar.Bumped -= Bump; continue; }
                MyCar.Bumped -= Bump;

                // Into the first of your own bays.
                MyCar.transform.SetPositionAndRotation(b.BaySpot(0) + b.Turn * new Vector3(0.3f, 0, 0.8f), Quaternion.Euler(0, b.BayYaw(0) + 6, 0)); MyCar.Stop(); Rig.Snap(); yield return snap("1526-your-bay", 2);
                bool can = ParkAction(out var text, out var act); Check("park button: " + text, can); act?.Invoke(); yield return new WaitForSecondsRealtime(3);
                Check("parked in garage " + Save.carGarage + " bay " + Save.carBay + ", you at " + At(You.transform.position) + " feet " + ParkingGarage.FootY.ToString("0.0"), Save.carGarage == b.Id && !InCar && Mathf.Abs(ParkingGarage.FootY + b.Deep) < 0.1f);
                yield return snap("1527-out-of-car", 1); Dash.ShotGas = -1;
                int cant = 0; for (int i = 0; i < b.Bays.Length; i++) if (b.Valid(i) && i != 0) { var way = Basement.Route(You.transform.position, b.BaySpot(i), ParkingGarage.FootY); if (way == null || way.Count == 0) cant++; } Check("free bays you can't walk to: " + cant, cant == 0);
                You.WalkTo(b.LiftStand); float w = 0; while (You.Moving && w < 30) { w += Time.deltaTime; yield return null; }
                Check("walked to the elevator, " + At(You.transform.position), (You.transform.position - b.LiftStand).magnitude < 0.8f); You.transform.rotation = Quaternion.Euler(0, b.LiftOut + 180, 0); Rig.ShoulderFrom(b.LiftOut + 180); yield return snap("1528-elevator", 2.5f);
                You.StepTo(b.LiftCab); w = 0; while (!Hud.Busy && w < 6) { w += Time.deltaTime; yield return null; } Check("floor buttons come up when you step in", Hud.Busy); yield return snap("1529-buttons", 1.5f); Hud.CloseModal();
                StartCoroutine(RideFromGarage(b, 24)); w = 0; while (!(garageRide && ParkingGarage.FootY > -4) && w < 12) { w += Time.deltaTime; yield return null; } Shot("1530-going-up"); while (!InTower && w < 20) { w += Time.deltaTime; yield return null; } yield return snap("1531-glass-ride", 3);
                w = 0; while (towerRide && w < 40) { w += Time.deltaTime; yield return null; } Check("on floor " + Tower.OnFloor, InTower && Tower.OnFloor == 24 && !towerRide); yield return snap("1532-penthouse", 1);
                OpenFloorPicker(); yield return snap("1534-tower-buttons", 1.5f); Hud.CloseModal();
                StartCoroutine(RideToGarage(b)); w = 0; yield return null; while ((towerRide || garageRide) && w < 60) { w += Time.deltaTime; yield return null; }
                Check("back in the garage, " + At(You.transform.position) + " feet " + ParkingGarage.FootY.ToString("0.0"), Basement.Here == b && !InTower && Mathf.Abs(ParkingGarage.FootY + b.Deep) < 0.1f); yield return snap("1535-back-down", 1.5f);
                Note("  camera " + At(Rig.Cam.transform.position) + " turned " + Rig.Cam.transform.eulerAngles.ToString("0") + " mode " + Rig.Mode + " shoulder " + Rig.Shoulder + " follows " + (Rig.FollowTarget != null ? Rig.FollowTarget.name : "nothing") + " you face " + You.transform.eulerAngles.y.ToString("0") + " riding " + Basement.Riding);

                // Up the ramp on foot, and the car is still there after closing the game.
                You.WalkTo(b.World(39.6f, 0, -2)); w = 0; while (You.Moving && w < 70) { w += Time.deltaTime; yield return null; } Check("walked up the ramp to the street, " + At(You.transform.position) + " feet " + ParkingGarage.FootY.ToString("0.0"), b.Local(You.transform.position.x, You.transform.position.z).y < 0 && Mathf.Abs(ParkingGarage.FootY) < 0.1f);
                Destroy(MyCar.gameObject); yield return null; Shooting = false; SpawnMyCar(); Shooting = true; Check("after a restart the car is at " + At(MyCar.transform.position), (MyCar.transform.position - b.BaySpot(0)).magnitude < 0.5f);
            }
            if (InCar) { MyCar.Stop(); ExitCar(); }
            Save.minute = 21 * 60 + 30; You.Place(b.World(35, 0, -3), 0); Cam(b.World(41.2f, -1, 14), 8, 16, 22); yield return snap("1536-night", 3);
            Note(bad == 0 ? "ALL OK" : bad + " WRONG");

            void Shot(string n) => ScreenCapture.CaptureScreenshot(Path.Combine(folder, n + ".png"));
            IEnumerator Go((float x, float z)[] way, Dictionary<int, string> pics, System.Action<bool> done) => DriveThrough(b, way, pics, folder, Note, done);
        }

        /// Drives your car through these spots of a garage's own plan, with pictures on the way.
        IEnumerator DriveThrough(Basement b, (float x, float z)[] way, Dictionary<int, string> pics, string folder, System.Action<string> note, System.Action<bool> done)
        {
            Time.captureDeltaTime = 1 / 15f; int mask = Rig.Cam.cullingMask; Rig.Cam.cullingMask = 0; bool fine = true;
            for (int i = 0; i < way.Length && fine; i++)
            {
                var to = b.World(way[i].x, 0, way[i].z); float t = 0;
                while (true)
                {
                    var p = MyCar.transform.position; var d = to - p; d.y = 0; if (d.magnitude < 2.4f) break;
                    Dash.ShotSteer = GarageTour.Steer(p, MyCar.transform.eulerAngles.y, to); Dash.ShotGas = MyCar.Speed < (Mathf.Abs(Dash.ShotSteer) > 0.4f ? 3.2f : 5.5f) ? 1 : 0; t += Time.deltaTime;
                    if (t > 15) { note("  STUCK at " + b.Local(p.x, p.z) + " going to " + way[i]); fine = false; break; }
                    yield return null;
                }
                if (pics != null && pics.TryGetValue(i, out var name)) { Rig.Cam.cullingMask = mask; yield return null; yield return null; ScreenCapture.CaptureScreenshot(Path.Combine(folder, name + ".png")); yield return null; yield return null; Rig.Cam.cullingMask = 0; }
            }
            Dash.ShotGas = Dash.ShotSteer = 0; float stop = 0; while (Mathf.Abs(MyCar.Speed) > 0.3f && stop < 8) { stop += Time.deltaTime; yield return null; } MyCar.Stop();
            Rig.Cam.cullingMask = mask; Time.captureDeltaTime = 0; done(fine);
        }

        /// Tours "homepark1" (this country), "homepark2" (the cabins) "homepark3" (abroad) and "homepark4" (the countryside ones abroad): the garage under every house. From above, from the street, down the ramp in
        /// a car, park, walk to the elevator, up into the house, down to the vault, back to the car and out on foot.
        /// Pictures 1560-<home>-..., homepark-report.txt. "bizpark1" to "bizpark6" do the same at the garages under your
        /// businesses, eight garages each (5 and 6 are Italy and Sweden), and look at where the elevator is in every shop.
        /// "westpark1" to "westpark6": those out west, homes first, eight garages each, and how long the steps are that put one up.
        IEnumerator HomeParkShots(System.Func<string, float, IEnumerator> snap, string folder, char part, bool biz = false, bool west = false)
        {
            var log = new StringBuilder(); int bad = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "homepark-report.txt"), log.ToString()); }
            void Check(string what, bool ok) { if (!ok) bad++; Note((ok ? "ok    " : "WRONG ") + what); }
            Hud.CloseModal(); You.ResetAll(); Save.minute = 13 * 60; Save.money = 900000; Save.day = 9; Save.villa = 1; Save.cottage = Mathf.Max(1, Save.cottage); if (!Save.carClaimed) { ClaimCar(); Hud.CloseModal(); }
            foreach (var h in Homes) { if (h.Kind == "beach") Save.beachHomes[h.K] = 1; if (h.Kind == "cabin") Save.pineCabins[h.K] = 1; if (h.Kind == "italy") Save.italyHomes[h.K] = 1; if (h.Kind == "west") Save.westHomes[h.K] = 1; if (h.Kind == "sweden") Save.swedenHomes[h.K] = 1; }
            Save.garage = 2; ApplyGarage(); Save.tunnelLine = true; Save.warehouse |= WareHall; foreach (var h in Homes) if (h.Kind != "maple") { GiveUp(h, UpGarage); GiveUp(h, UpVault); GiveUp(h, UpTunnel); }
            IEnumerator Ride(Basement b, HomePlace from, HomeStop at, HomePlace to, HomeStop stop, System.Action mid = null, string shop = null)
            {
                StartCoroutine(RideSafely(HomeRide(b, from, at, to, stop, shop))); yield return null; float w = 0;
                while (garageRide && w < 40) { w += Time.deltaTime; if (w > 2.6f && mid != null) { mid(); mid = null; } yield return null; }
                Check(Tag(b) + " ride " + at + " to " + stop + " took " + w.ToString("0.0") + " s", !garageRide && w < 40);
            }
            string Tag(Basement b) => b.Homes.Length > 0 ? b.Homes[0] : PlaceKey(b.Shops[0]); int nth = -1;
            using var draws = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count"); using var tris = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Triangles Count");
            if (west)
            {
                var land = Abroad.Coast; westSteps.Clear(); westSteps.Push(BuildWest(land)); while (!westWhole && Advance(westSteps)) { } Abroad.Here = land; Save.abroad = "west"; land.Root.gameObject.SetActive(true); You.ResetAll(); You.Grid = null;
                // Stand out west while the pieces go up, or the game takes you for someone at home and puts the West away.
                { var first = Basement.Western[0]; Abroad.Feet = first.Origin.y; You.Place(first.World(4.5f, 0, -2), first.Yaw); yield return null; }
                var clock = new System.Diagnostics.Stopwatch(); float worst = 0; string slow = ""; int ramps = 0; float before = HeldMB();
                foreach (var p in Town.WestParcels) if (p.Ramp != null) { ramps++; bool up = false; int step = 0; while (!up) { clock.Restart(); up = Town.ParcelStep(p); float ms = (float)clock.Elapsed.TotalMilliseconds; step++; if (ms > worst) { worst = ms; slow = p.Name + " step " + step; } } Town.ParcelDown(p); yield return null; }
                Note($"{ramps} garages, longest step {worst:0.0} ms ({slow}), memory {before} before and {HeldMB()} MB after putting up and taking down every one");
            }
            foreach (var b in Basement.All)
            {
                if (west != b.West) continue; if (west) { if (part != (char)('1' + Basement.Western.IndexOf(b) / 8)) continue; }
                else if (biz) { if (b.Shops.Length == 0) continue; if (b.Id == 179 != (part == '7')) continue; string land0 = part == '7' ? "show" : PlaceOf(PlaceKey(b.Shops[0])).Land; if (land0 == "") nth++; if (part != (land0 == "italy" ? '5' : land0 == "sweden" ? '6' : land0 == "show" ? '7' : (char)('1' + nth / 10))) continue; }
                else if (b.Homes.Length == 0 || b.Tower >= 0 || part != (b.Far ? '3' : b.Homes[0].StartsWith("cabin") ? '2' : '1') && !(part == '4' && System.Array.IndexOf(new[] { 116, 118, 122, 123, 124 }, b.Id) >= 0)) continue;
                if (west) { if (InCar) { MyCar.Stop(); ExitCar(); } var stand = b.World(4.5f, 0, -2); Abroad.Feet = b.Origin.y; You.ResetAll(); You.Grid = null; You.Place(stand, b.Yaw); WestRush(stand, 260); Town.FrontsNow(stand); yield return null; }
                else if (b.Far)
                {
                    if (InCar) { MyCar.Stop(); ExitCar(); }
                    string id = b.Homes.Length > 0 ? HomeOf(b.Homes[0]).Land : PlaceOf(PlaceKey(b.Shops[0])).Land;
                    if (Abroad.Here == null || Abroad.Here.Id != id)
                    {
                        if (renting) ReturnRental(); if (Abroad.Here != null) { var old = Abroad.Here; old.Root.gameObject.SetActive(false); Abroad.Here = null; Abroad.Unload(old); }
                        var land = Abroad.Lands.Find(l => l.Id == id); yield return BuildLand(land, null); Save.abroad = id; land.Root.gameObject.SetActive(true); yield return null;
                        You.ResetAll(); You.Grid = null; You.Place(land.Arrive, 0); Abroad.Here = land; yield return null; StartRental(land); yield return null; MyCar.Stop(); ExitCar(); yield return null;
                    }
                    You.ResetAll(); You.Place(b.World(4.5f, 0, -2), b.Yaw); Abroad.Stream(b.Origin, true); yield return null;
                }
                string n = "1560-" + Tag(b); float D = b.Deep, back = b.RampB - 23.5f;
                if (InCar) { MyCar.Stop(); ExitCar(); }
                You.ResetAll(); You.Grid = null; You.Place(b.World(4.5f, 0, -2), b.Yaw); for (float t = 0; t < 1.5f; t += Time.unscaledDeltaTime) yield return null;
                float lo = 9, hi = -9; foreach (var r in b.Rooms) for (float x = r.xMin; x <= r.xMax; x += 3) for (float z = r.yMin; z <= r.yMax; z += 3) { var p = b.World(x, 0, z); float g = west ? West.Ground(West.S(p.x, p.z).x, West.S(p.x, p.z).y) - b.Origin.y : b.Far ? Abroad.H(p.x, p.z) - b.Origin.y : Mtn.In(p.x, p.z) ? Mtn.H(p.x, p.z) : 0; lo = Mathf.Min(lo, g); hi = Mathf.Max(hi, g); }
                Note(b.Id + " " + b.Name + ", ground over the hall " + lo.ToString("0.0") + " to " + hi.ToString("0.0")); if (lo < -0.5f) Check("ground covers the hall", false);
                // A car can come at the ramp straight, and from one side at least.
                var stood = b.Far ? Abroad.At(b.Origin).Solids : Car.Solids; bool Free(float x0, float z0, float x1, float z1) { var r = b.OnMap(Rect.MinMaxRect(x0, z0, x1, z1)); return !stood.Exists(s => s.Overlaps(r)); }
                bool ahead = Free(-1.5f, -7, 1.5f, -0.5f), left = Free(-10, -7.5f, 0, -3.5f), right = Free(0, -7.5f, 10, -3.5f), on = Free(-1.5f, -14, 1.5f, -6); Check("room to drive in: ahead " + ahead + ", from the left " + left + ", the right " + right + ", straight on " + on, ahead && (left || right || on));
                Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Rig.Cam.fieldOfView = 55; var over = b.World(4, 0, 12); Rig.Focus = over; Rig.Cam.transform.SetPositionAndRotation(over + Vector3.up * 48, Quaternion.Euler(90, b.Yaw, 0)); yield return snap(n + "-a-above", 1.2f);
                Rig.Cam.transform.position = b.World(-5.5f, 3.2f, -8); Rig.Cam.transform.rotation = Quaternion.LookRotation(b.World(1, -1.2f, 9) - Rig.Cam.transform.position); yield return snap(n + "-b-street", 1.2f); if (west) Note($"{n}: draws {draws.LastValue}, triangles {tris.LastValue}, {HeldMB()} MB held");

                You.ResetAll(); EnterCar(); int bumps = 0; string where = ""; void Bump(float v) { bumps++; if (bumps < 5) where += " " + b.Local(MyCar.transform.position.x, MyCar.transform.position.z); } MyCar.Bumped += Bump;
                Dash.ShotGas = Dash.ShotSteer = 0; Dash.ShotBrake = false; MyCar.transform.SetPositionAndRotation(b.World(0, 0, b.Far ? -1.5f : -3), b.Turn); MyCar.Stop(); MyCar.Fuel = 100; Rig.Mode = CameraRig.View.Chase; Rig.Walker = MyCar.transform; Rig.Snap();
                bool ok = false; yield return DriveThrough(b, new[] { (0f, 8f), (0f, 17f), (0.6f, 25.6f + back), (2.3f, 28.6f + back), (6.1f, 32f + back) }, new Dictionary<int, string> { { 0, n + "-c-ramp" }, { 2, n + "-d-hall" } }, folder, Note, r => ok = r);
                Check("drove in, " + bumps + " bumps" + where, ok && bumps == 0); MyCar.Bumped -= Bump;
                if (Abroad.Here != null && Abroad.Here.Root != null)
                {
                    int empty = 0; string which = ""; foreach (var f in Abroad.Here.Root.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null && (ShapeShelf.Shelved(f.sharedMesh) || f.sharedMesh.vertexCount == 0)) { if (empty++ < 4) which += " " + f.name + " on " + f.transform.parent?.name; }
                    Check("nothing here borrows a shape from the town, " + empty + which, empty == 0);
                }
                MyCar.transform.SetPositionAndRotation(b.BaySpot(2) + b.Turn * new Vector3(0.2f, 0, -0.5f), Quaternion.Euler(0, b.BayYaw(2) + 5, 0)); MyCar.Stop(); yield return null;
                bool can = ParkAction(out var text, out var act); act?.Invoke(); yield return new WaitForSecondsRealtime(2.5f); Check("park button: " + text + ", garage " + Save.carGarage + " bay " + Save.carBay + ", feet " + ParkingGarage.FootY.ToString("0.0"), can && (b.Far && !west || Save.carGarage == b.Id) && !InCar && Mathf.Abs(ParkingGarage.FootY - b.Origin.y + D) < 0.1f); Dash.ShotGas = -1;
                Sim.TellStops = true; You.WalkTo(b.LiftStand); float w = 0; while (You.Moving && w < 30) { w += Time.deltaTime; yield return null; } Sim.TellStops = false; float off = (You.transform.position - b.LiftStand).magnitude; Check("walked to the elevator" + (off < 0.8f ? "" : ", " + off.ToString("0.0") + " m short after " + w.ToString("0.0") + " s" + (You.Moving ? ", still walking" : "") + (OnFootFree ? "" : ", held") + (Hud.Busy ? ", a page is open" : "")), off < 0.8f);
                Rig.ShoulderFrom(b.LiftOut + 180); yield return snap(n + "-e-elevator", 1.5f);
                You.StepTo(b.LiftCab); w = 0; while (!Hud.Busy && w < 6) { w += Time.deltaTime; yield return null; } Check("buttons come up", Hud.Busy); yield return snap(n + "-f-buttons", 1); Hud.CloseModal();
                foreach (var key in b.Homes)
                {
                    var h = HomeOf(key); yield return Ride(b, null, HomeStop.Garage, h, HomeStop.Home);
                    bool there = h.Kind == "maple" ? ShopIn == null && Flat(You.transform.position - Home.GaragePanelStand).magnitude < 3 : h.Manor ? Manor.In(You.transform.position) : ShopIn != null && ShopIn.Elevator != null; Check("up in " + h.Name, there && Basement.Here == null);
                    yield return snap(n + "-g-home" + h.K, 1);
                    if (ShopIn != null && ShopIn.Elevator != null) { var o = ShopIn.Elevator.transform.position; Rig.ShoulderFrom(90); You.Place(o + new Vector3(-2.2f, 0, 0), 90); Rig.Snap(); yield return snap(n + "-h-doors" + h.K, 1.5f); }
                    yield return Ride(b, h, HomeStop.Home, h, HomeStop.Garage); Check("back at the cars", Basement.Here == b && ShopIn == null && Mathf.Abs(ParkingGarage.FootY - b.Origin.y + D) < 0.1f);
                }
                foreach (var key in b.Shops)
                {
                    if (b.Tower >= 0)
                    {
                        R.office = true; StartCoroutine(RideFromGarage(b, 1)); w = 0; yield return null; while ((garageRide || towerRide) && w < 60) { w += Time.deltaTime; yield return null; } Check("up in the lobby of " + key, InTower && Tower.OnFloor == 1); yield return snap(n + "-g-lobby", 1.2f);
                        StartCoroutine(RideToGarage(b)); w = 0; yield return null; while ((garageRide || towerRide) && w < 60) { w += Time.deltaTime; yield return null; } Check("back at the cars", Basement.Here == b && !InTower); continue;
                    }
                    yield return Ride(b, null, HomeStop.Garage, null, HomeStop.Shop, null, key); if (key == WorldKey)
                    {
                        Check("up in the showroom", Town.WorldLift != null && Flat(You.transform.position - Town.WorldLift.Out).magnitude < 1 && Basement.Here == null && ShopIn == null); yield return snap(n + "-g-lobby", 1);
                        Rig.ShoulderFrom(180); You.Place(Town.WorldLift.Out + new Vector3(0.4f, 0, 2.2f), 180); Rig.Snap(); yield return snap(n + "-h-doors", 1.2f); You.Place(Town.WorldLift.Out + new Vector3(0, 0, 3.4f), 180); yield return null;
                        yield return Ride(b, null, HomeStop.Shop, null, HomeStop.Garage, null, key); Check("back at the cars", Basement.Here == b && ShopIn == null && Mathf.Abs(ParkingGarage.FootY - b.Origin.y + D) < 0.1f); continue;
                    }
                    bool there = ShopIn != null && ShopIn.Elevator != null; Check("up in " + key, there && Basement.Here == null); if (!there) { LeaveShopFor(b.LiftCab); continue; }
                    var q = You.transform.position - ShopIn.O; Check("room to step out in " + key + " at " + q.x.ToString("0.0") + ", " + q.z.ToString("0.0"), ShopIn.Grid.Walkable(HouseGrid.ToCell(You.transform.position)));
                    var o = ShopIn.Elevator.transform.position; Rig.ShoulderFrom(270); You.Place(o + new Vector3(3.6f, 0, -0.6f), 270); Rig.Snap(); yield return snap(n + "-h-doors-" + PlaceKey(key), 1.2f);
                    yield return Ride(b, null, HomeStop.Shop, null, HomeStop.Garage, null, key); Check("back at the cars", Basement.Here == b && ShopIn == null && Mathf.Abs(ParkingGarage.FootY - b.Origin.y + D) < 0.1f);
                }
                var low = HomeWithVault(b); if (low != null) yield return Ride(b, null, HomeStop.Garage, low, HomeStop.Vault); if (low != null) { Check("in the vault", ShopIn == Vault); yield return Ride(b, null, HomeStop.Vault, low, HomeStop.Garage); Check("up from the vault", Basement.Here == b && ShopIn == null); }
                if (b.Id == 101 || b.Id == 108) { yield return Ride(b, null, HomeStop.Garage, low, HomeStop.Warehouse); Check("in the warehouse", ShopIn == warehouse && warehouse != null); yield return snap(n + "-i-warehouse", 1); yield return Ride(b, null, HomeStop.Warehouse, low, HomeStop.Tunnel); Check("in the station", ShopIn == station && station != null); yield return Ride(b, null, HomeStop.Tunnel, low, HomeStop.Garage); }
                You.WalkTo(b.World(0.8f, 0, -2)); w = 0; while (You.Moving && w < 60) { w += Time.deltaTime; yield return null; } Check("walked out to the street", b.Local(You.transform.position.x, You.transform.position.z).y < 0.6f && Mathf.Abs(ParkingGarage.FootY) < 0.3f);
            }
            foreach (var g in Glitches) Note("GLITCH " + g);
            Note(bad == 0 ? "ALL OK" : bad + " WRONG");
        }
    }
}
