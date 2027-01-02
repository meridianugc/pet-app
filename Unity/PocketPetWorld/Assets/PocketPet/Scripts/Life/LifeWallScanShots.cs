using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Is there anything invisible that stops you? OnlyShots "wallscan" does the whole home map, "wallscanitaly",
    /// "wallscansweden" and "wallscannorrland" one land each (an hour or so; "wallscanabroad" is all three, too long for
    /// one tour machine), "wallscanwest" the West around Santa Monica, "wallscanwest1" Malibu, 2 Los Angeles, 3 the desert, 4 and 5 Texas, 6 Steamboat, 7 Breckenridge, 8 the Valley, 9 Ocean Park to Marina del Rey, 10 Inglewood and the airport, 11 the LA River and Boyle Heights, 12 Echo Park, 13 Pasadena (2100-2139 are pictures of the longest spots). How it looks:
    /// TownWallScan.cs. wallscan-report.txt says PASS or FAIL and lists every spot; the maps next to it hold every square.
    public partial class Life
    {
        const float TxPartX = -2320;
        int roomShot = 2150;

        /// A room: every square you can walk up to but not onto has to have something standing on it or right beside it.
        IEnumerator RoomScan(string name, HouseGrid g, Action<string> note, Action<int> wrong, Func<string, float, IEnumerator> snap)
        {
            // The walls between the camera and the room step aside: scanned as you see it from inside.
            foreach (var skin in FindObjectsByType<RoomSkin>(FindObjectsSortMode.None)) skin.Look(new Vector3(skin.W / 2, 1.6f, skin.D / 2));
            var scan = new Town.WallScan(Town, new Rect(g.MinX - 2, g.MinZ - 2, g.Width + 4, g.Depth + 4), null, true, name == "tower cab" ? Workplace.CabY : 0) { AtOnce = true };
            foreach (var root in gameObject.scene.GetRootGameObjects()) for (var e = scan.Read(root.transform, null, t => "off"); e.MoveNext();) { }
            scan.People(); Workplace hall = null; foreach (var w in FindObjectsByType<Workplace>(FindObjectsSortMode.None)) if (w.Grid == g && w.IsConcourse) hall = w;
            var seen = new HashSet<Vector2Int>(); var next = new Queue<Vector2Int>(); var bad = new List<Vector2Int>(); int edges = 0;
            var c0 = HouseGrid.ToCell(You.transform.position); if (!g.Walkable(c0)) c0 = g.NearestWalkable(c0, c0); seen.Add(c0); next.Enqueue(c0);
            while (next.Count > 0)
            {
                var c = next.Dequeue();
                foreach (var s in Beside)
                {
                    var q = c + s; bool wall = g.HasWall(c, q); if (!wall && g.Walkable(q)) { if (seen.Add(q)) next.Enqueue(q); continue; }
                    // What you'd see: anything on the blocked square, or up to half a metre this side of its edge.
                    edges++; float x0 = q.x, z0 = q.y, x1 = q.x + 1, z1 = q.y + 1;
                    if (s.x > 0) x0 -= 0.5f; else if (s.x < 0) x1 += 0.5f; else if (s.y > 0) z0 -= 0.5f; else z1 += 0.5f;
                    if (wall) { if (s.x > 0) x1 = x0 + 1.2f; else if (s.x < 0) x0 = x1 - 1.2f; else if (s.y > 0) z1 = z0 + 1.2f; else z0 = z1 - 1.2f; }
                    if (!scan.Stands(x0, z0, x1, z1) && !(scan.FloorAt(q.x + 0.5f, q.y + 0.5f) < scan.FloorAt(c.x + 0.5f, c.y + 0.5f) - 0.4f) && !HoleOrWater(q, c) && !GateDoor(q) && !bad.Contains(q)) bad.Add(q);      // the edge of a pool is something you see
                }
            }
            // An open gate at Maple isn't a wall: step into it and you're on the jet bridge (GateDoorTick).
            bool GateDoor(Vector2Int q) => hall != null && hall.ConGatesOf.Exists(d => !d.Shut && Mathf.Abs(d.Door.x - q.x - 0.5f) < 1.1f && Mathf.Abs(d.Door.z - q.y - 0.5f) < 1.1f);
            // An open shaft, or the glowing pools of the Nest (their beds slope down gently): you see why you stop.
            bool HoleOrWater(Vector2Int q, Vector2Int c)
            {
                if (float.IsNaN(scan.FloorAt(q.x + 0.5f, q.y + 0.5f)) && !float.IsNaN(scan.FloorAt(c.x + 0.5f, c.y + 0.5f))) return true;
                var cave = under != null ? under.Rock8 : null; if (cave == null) return false;
                float x = q.x + 0.5f - under.O.x, z = q.y + 0.5f - under.O.z; return x > 0 && z > 0 && x < 100 && z < 66 && (cave.Depth(x, z) < 0.8f || cave.Wet(x, z) > -0.75f);      // or the foot of the cave's own wall
            }
            string list = ""; for (int i = 0; i < bad.Count && i < 14; i++) list += " " + bad[i]; wrong(bad.Count);
            note((bad.Count == 0 ? "PASS  " : "FAIL  ") + name + ": " + seen.Count + " squares to walk on, " + edges + " edges, " + bad.Count + " blocked with nothing there" + list);
            if (bad.Count > 0) { var all = new StringBuilder("    all of " + name + ":"); foreach (var b in bad) all.Append(" " + b.x + "," + b.y + "/" + scan.Floor(b.x + 0.5f, b.y + 0.5f)); note(all.ToString()); }
            if (bad.Count > 0 && roomShot < 2200)
            {
                var at = HouseGrid.ToWorld(bad[bad.Count / 2]) + Vector3.up * (name == "tower cab" ? Workplace.CabY + 1 : 1); var mode = Rig.Mode; var follow = Rig.FollowTarget; Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = at; Rig.Yaw = 30; Rig.Pitch = 50; Rig.Distance = 6; Rig.Snap(); yield return snap(roomShot++ + "-" + name.Replace(' ', '-'), 0.3f); Rig.Mode = mode; Rig.FollowTarget = follow;
            }
            yield return null;
        }

        IEnumerator WallScanShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0, shot = 2100;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "wallscan-report.txt"), log.ToString()); }
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar();
            SetSpeed(1); Save.minute = 13 * 60; Rig.Cam.enabled = false;
            void Beat(string s) => File.WriteAllText(Path.Combine(folder, "beat-report.txt"), s + " " + Time.realtimeSinceStartup.ToString("0") + "\n");     // the runner stops a tour that writes nothing
            // What only shows from close by, or only from far off.
            var within = Town.ShownWithin(); if (Town.JewelRoot != null) within[Town.JewelRoot.transform] = 260; if (Town.JewelInside != null) within[Town.JewelInside.transform] = 70; var far = new HashSet<Transform>(); foreach (var b in Town.CityBlocks) if (b.Far != null) far.Add(b.Far.transform);
            foreach (var l in Abroad.Lands) foreach (var f in l.Far.Values) if (f != null) far.Add(f.transform);
            string Hides(Transform t)
            {
                bool off = false;
                for (; t != null; t = t.parent)
                {
                    if (far.Contains(t) || t.name == "Far" || t.name.StartsWith("Far ") || t.name.EndsWith(" far") || t.name.Contains("from afar")) return "far";
                    if (t.gameObject.activeSelf || within.ContainsKey(t) || t.name.StartsWith("Tile ") || t.name.StartsWith("Abroad ")) continue;
                    bool swapped = false; foreach (var w in new[] { "near", "block", "shops", "close up", "room", "circuit", "inside" }) if (t.name.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0) { swapped = true; break; }
                    if (!swapped) off = true;
                }
                return off ? "off" : null;
            }
            void Report(Town.WallScan scan, string name, bool car)
            {
                var on = car ? scan.Drive : scan.Foot; var spots = scan.Spots(on, car ? scan.CarRects : scan.FootRects); float metres = 0; foreach (var s in spots) metres += s.N * Town.WallScan.C;
                Note((spots.Count == 0 ? "PASS  " : "FAIL  ") + name + (car ? ", by car: " : ", on foot: ") + spots.Count + " spots, about " + metres.ToString("0") + " m, where nothing you can see stops you"); bad += spots.Count;
                for (int i = 0; i < spots.Count && i < 700; i++) { var s = spots[i]; Note("  " + (s.N * Town.WallScan.C).ToString("0.0") + " m at (" + s.At.x.ToString("0.0") + ", " + s.At.y.ToString("0.0") + "), x " + s.R.xMin.ToString("0") + ".." + s.R.xMax.ToString("0") + " z " + s.R.yMin.ToString("0") + ".." + s.R.yMax.ToString("0") + ", by " + s.By + (s.Off != "" ? "; " + s.Off : "") + (scan.Land == null && i < 300 ? "  (" + Town.StandsAt(s.R) + ")" : "")); }
                var shut = scan.ShutIn(on, 1200); Note("  ground you can't get to although nothing stands on it: " + shut.Count + " pieces over 300 m2"); for (int i = 0; i < shut.Count && i < 60; i++) Note("    " + (shut[i].n * Town.WallScan.C * Town.WallScan.C).ToString("0") + " m2, x " + shut[i].r.xMin.ToString("0") + ".." + shut[i].r.xMax.ToString("0") + " z " + shut[i].r.yMin.ToString("0") + ".." + shut[i].r.yMax.ToString("0") + ", one spot (" + shut[i].at.x.ToString("0") + ", " + shut[i].at.y.ToString("0") + ")");
            }
            IEnumerator Look(Town.WallScan scan, bool car, int most)
            {
                Rig.Cam.enabled = true; var spots = scan.Spots(car ? scan.Drive : scan.Foot, car ? scan.CarRects : scan.FootRects); Rig.Bounds = new Rect(-4000, -30000, 8000, 34000);
                for (int i = 0; i < spots.Count && i < most; i++)
                {
                    var at = new Vector3(spots[i].At.x, 0, spots[i].At.y); at.y = Town.GroundY(at.x, at.z, 0) + 1; You.Place(at, 0);
                    Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = at; Rig.Yaw = 30; Rig.Pitch = 38; Rig.Distance = 24; Rig.Snap();
                    Note("  picture " + shot + ": " + (car ? "car" : "foot") + " spot " + (i + 1)); yield return snap(shot++ + (car ? "-car-" : "-foot-") + (i + 1), 1.5f);
                }
                Rig.Cam.enabled = false;
            }
            IEnumerator Scan(Town.WallScan scan, string name, Vector3 from)
            {
                Beat(name + ": everything read, " + scan.Shapes + " shapes");                 float t0 = Time.realtimeSinceStartup; var cars = ParkedCars.StandAll(); scan.AtOnce = true; for (var e = scan.Read(cars, null, Hides); e.MoveNext();) { } scan.AtOnce = false; Destroy(cars.gameObject); Note(name + ": " + scan.Shapes + " shapes, " + scan.Triangles / 1000 + "k triangles read; shapes that couldn't be read: " + scan.Closed + " (" + scan.ClosedOnes() + "); triangles with no place: " + scan.Broken + "\n" + scan.Log);
                yield return scan.Rules(Car.Solids); Note("  rules known after " + (Time.realtimeSinceStartup - t0).ToString("0") + " s"); yield return null;
                int f = scan.Fill(scan.Foot, from, false); yield return null; int d = scan.Fill(scan.Drive, from, true); Note("  edges tried: " + f + " on foot, " + d + " by car"); yield return null;
                scan.Save(folder, "map-" + name); Report(scan, name, false); yield return null; Report(scan, name, true); yield return null;
                var rails = scan.Rails(); Note((rails.Count == 0 ? "PASS  " : "FAIL  ") + name + ", rails and center barriers: " + rails.Count + " stretches you can't see"); foreach (var r in rails) Note("  " + r); bad += rails.Count;
            }

            if (OnlyShots == "wallscan" || OnlyShots.StartsWith("wallscanfield"))
            {
                // "wallscanfield": the same, with Eastgate built all the way up to an international airport and the lost planes home in the yard. "wallscanfield2": with the shops, gates and lanes you can put in yourself, and an air show on the grass.
                if (OnlyShots.StartsWith("wallscanfield")) { for (int i = 0; i < LostPlane.All.Length; i++) Save.lost.Add(new LostFound { i = i, home = true }); Save.money = 90000000; You.Place(Town.FieldStand, 0); BuyBiz("eastgate"); Hud.CloseModal(); Save.fieldTier = 3; if (OnlyShots == "wallscanfield2") { var t = Save.airline.term; t.rooms = new[] { 0, 12, 13, 14, 4, 15, 16, 17, 6, 1, 4, 3 }; t.gates = new[] { 0, 2, 5, 3, 0, 4, 1 }; t.lanes = new[] { 2, 1, 0 }; t.halls = new[] { 1, 2 }; } ApplyField(); fieldNextTraffic = float.MaxValue; if (OnlyShots == "wallscanfield2") { AirDay.on = true; AirDay.size = 2; AirDay.until = 1e9; ShowUp(); } yield return null; }
                // Every plane on Summit's lot, however far off you are.
                if (OnlyShots.StartsWith("wallscanfield") && FieldTier != 3) { Note("FAIL  Eastgate isn't an international airport"); bad++; } AllFieldParts(); yield return null;
                PlanStood(); stoodDue = float.MaxValue; foreach (var st in stood) { if (!st.Up) Stand(st); yield return null; }
                var scan = new Town.WallScan(Town, Town.World, null); scan.Decks(); scan.Beat = Beat; Note("reading the shapes"); Note("fences at the edges: " + Town.LimitMetres.ToString("0") + " m, walls cut to their outline: " + Town.Fitted);
                // The two showrooms put their stock out when you walk up.
                foreach (var (hall, show) in new[] { (Town.LegendsHall, Town.LegendsRoot), (Town.IronHall, Town.IronRoot) })
                { You.Place(new Vector3(hall.center.x, 0, hall.yMin - 6), 0); for (float t = 0; t < 12; t += Time.unscaledDeltaTime) yield return null; yield return scan.Read(show, null, Hides); }
                // Auto World only shows what's near you: walk through it, hall by hall.
                foreach (var h in Town.BrandHalls)
                {
                    You.Place(h.At(0, 0, 9), 270); Rig.Focus = You.transform.position;
                    bool All() { foreach (var w in worldCars) if (!w.Rock && w.C == null && w.Hall == h) return false; return true; }
                    for (float t = 0; t < 60 && !All(); t += Time.unscaledDeltaTime) yield return null; if (!All()) Note("  Auto World " + h.Name + ": not everything came out"); yield return null; yield return scan.Read(worldRoot, null, Hides);
                }
                yield return scan.Read(transform, null, Hides); foreach (var root in gameObject.scene.GetRootGameObjects()) if (root.transform != transform) yield return scan.Read(root.transform, null, Hides);
                void Now(Transform t) { scan.AtOnce = true; for (var e = scan.Read(t, null, Hides); e.MoveNext();) { } scan.AtOnce = false; }
                foreach (var p in Town.Places)
                {
                    if (p.Near == null) continue; var mid = new Vector3(p.Area.center.x, 0, p.Area.center.y); for (int i = 0; i < 20000 && !p.Up; i++) p.Tick(Town.transform, mid);
                    var near = Town.transform.Find(p.Id + " near"); if (near != null) Now(near); Beat("place " + p.Id); yield return null;
                }
                yield return Town.EachNear(Now, Beat);
                yield return Scan(scan, "home", new Vector3(7, 0, -11)); Rig.Cam.enabled = true; Rig.Bounds = new Rect(-4000, -30000, 8000, 34000); int f = 2140;
                foreach (var (at, yaw, off) in new[] { (new Vector3(-800, 0, 497), 330f, 14f), (new Vector3(-1286, 0, 580), 300f, 14f), (new Vector3(1130, 0, 1290), 20f, 14f), (new Vector3(-1100, 0, -690), 160f, 14f), (new Vector3(-1697, 0, 220), 300f, 14f) })
                { var p = at; p.y = Town.GroundY(p.x, p.z, 0) + 1.2f; You.Place(p, 0); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = p; Rig.Yaw = yaw; Rig.Pitch = 14; Rig.Distance = off; Rig.Snap(); yield return snap(f++ + "-edge-fence", 1.5f); }
                yield return Look(scan, false, 22); yield return Look(scan, true, 12);
            }
            else
            {
                PocketPet.Town.WestHideOff = true;
                foreach (var id in OnlyShots == "wallscanabroad" ? new[] { "italy", "sweden", "norrland" } : new[] { OnlyShots.Substring(8) })
                {
                    // The West is a map of its own size, so it's scanned a part at a time.
                    int part = id.StartsWith("west") ? id.Length > 4 ? int.Parse(id.Substring(4)) : 0 : -1; bool west = part >= 0; Save.abroad = west ? "west" : id; yield return ResumeAbroad(); var land = Abroad.Here; if (land == null) { Note("FAIL  " + id + " didn't build"); bad++; continue; }
                    Rect area = land.Area; var start = land.Arrive;
                    if (west)
                    {
                        var (r, x, z) = new[] { (Rect.MinMaxRect(-2100, -620, 1110, 478), -30f, 60f), (Rect.MinMaxRect(-9000, -1100, -2100, 560), -4356f, -706f), (Rect.MinMaxRect(-1400, 470, 520, 3860), -394f, 700f), (Rect.MinMaxRect(-6300, 900, -2740, 4100), -3500f, 1700f), (Rect.MinMaxRect(TxPartX, 3790, 960, 7600), 3f, 6600f), (Rect.MinMaxRect(TxPartX, 7600, 960, 9860), -129f, 8199f), (Rect.MinMaxRect(-6400, 4040, TxPartX, 6900), West.LincolnX + 3, 5601f), (Rect.MinMaxRect(-6400, 6900, TxPartX, 9860), -4170f, 8001f), (Rect.MinMaxRect(-2760, 620, -1110, 3540), -2117f, 1660f), (Rect.MinMaxRect(95, -120, 1318, 900), 903f, 490f), (Rect.MinMaxRect(470, 580, 1430, 2520), 850f, 1500f), (Rect.MinMaxRect(-712, 3784, 485, 4156), -396f, 3935f), (Rect.MinMaxRect(-1072, 3190, -655, 3692), -780f, 3385f), (Rect.MinMaxRect(-2268, 3470, -1856, 4124), -2063f, 3850f) }[part];
                        Vector3 a = West.W(r.xMin, 0, r.yMin), b = West.W(r.xMax, 0, r.yMax); area = Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.z, b.z), Mathf.Max(a.x, b.x), Mathf.Max(a.z, b.z)); start = West.W(x, West.Ground(x, z), z);
                    }
                    if (west) foreach (var g in Town.WestFarGround) far.Add(g.transform);      // Malibu's coarse land, gone where the fine one lies
                    var scan = new Town.WallScan(Town, area, land); scan.Decks(); scan.Beat = Beat; Note(id + ": reading the shapes; fences " + land.LimitMetres.ToString("0") + " m, walls cut to their outline: " + land.Fitted); yield return scan.Read(transform, null, Hides);
                    // Streets and woods come and go with you: stand everywhere once.
                    var spots = Town.EuroSpots(land); if (west) spots.Clear(); else for (float z = land.Area.yMin + 100; z < land.Area.yMax + 100; z += 200) for (float x = land.Area.xMin + 100; x < land.Area.xMax + 100; x += 200) spots.Add(new Vector3(x, 0, z));
                    var seen = new HashSet<Vector2Int>(); int stood = 0;
                    foreach (var p in spots)
                    {
                        if (!seen.Add(new Vector2Int(Mathf.FloorToInt(p.x / 36), Mathf.FloorToInt(p.z / 36)))) continue;
                        Beat(id + ": spot " + (stood + 1) + " of " + spots.Count + " at " + p.x.ToString("0") + ", " + p.z.ToString("0") + ", " + scan.Shapes + " shapes, coming up"); var me = new Vector3(p.x, Abroad.H(p.x, p.z), p.z); You.transform.position = me; Rig.Cam.transform.position = me + Vector3.up * 3; for (int i = 0; i < 40; i++) { Abroad.Stream(me, true); if (!PocketPet.Town.EuroBusy) break; }
                        Beat(id + ": spot " + (stood + 1) + " of " + spots.Count + " at " + p.x.ToString("0") + ", " + p.z.ToString("0") + ", " + scan.Shapes + " shapes, reading"); scan.AtOnce = true; foreach (Transform t in land.Root) if (t.name.StartsWith("Streets of") || t.name == "Woods") for (var e = scan.Read(t, null, Hides); e.MoveNext();) { } scan.AtOnce = false;
                        stood++; yield return null;
                    }
                    // The coast's blocks go up as you come near, its houses in full only from a hundred metres: read each with everything out.
                    if (west) foreach (var p in Town.WestParcels)
                    {
                        if (!p.Box.Overlaps(area)) continue;
                        var mid = new Vector3(p.Box.center.x, 0, p.Box.center.y); You.transform.position = mid; WestRush(mid, 30); if (p.Root == null) { Note("FAIL  " + p.Name + " didn't go up"); bad++; continue; }
                        // A house's shapes come off the shelf a moment after it is switched on.
                        void Out() { foreach (var (near, _, _, _) in p.Swaps) if (near != null) near.SetActive(true); } Out(); if (p.Swaps.Count > 0) { for (float t = 0; t < 0.8f; t += Time.unscaledDeltaTime) yield return null; Out(); }
                        scan.Forget(); scan.AtOnce = true; for (var e = scan.Read(p.Root, null, Hides); e.MoveNext();) { } for (var e = Town.FrontsNear(p.Box, t => { for (var q = scan.Read(t, null, Hides); q.MoveNext();) { } }, Beat); e.MoveNext();) { } for (var e = Town.GasEach(p.Root, t => { for (var q = scan.Read(t, null, Hides); q.MoveNext();) { } }, Beat); e.MoveNext();) { } { var cars = ParkedCars.StandAll(p.Root); for (var e = scan.Read(cars, null, Hides); e.MoveNext();) { } Destroy(cars.gameObject); } scan.AtOnce = false; Beat("west: " + p.Name + ", " + scan.Shapes + " shapes"); yield return null;
                    }
                    if (id == "zurich") land.Shut(r => r == Zurich.DoorShut || r == Zurich.DoorSwung, false);      // the round door may have swung since its shape was read
                    yield return Scan(scan, id, start); yield return Look(scan, false, 8); yield return Look(scan, true, 4);
                }
            }
            Rig.Cam.enabled = true; Note(bad == 0 ? "ALL PASS" : bad + " FAILED"); Note("done");
        }
    }
}
