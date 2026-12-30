using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PocketPet
{
    /// Test tours of climbing: "parkour" in third person, "eyesparkour" in first (pictures 1200-1239): bare walls by hand,
    /// the ladder on the side of buildings all over the map, jumps from roof to roof that have to come down in the ring, and
    /// how far you slide when you let go of the stick. Writes parkour-report.txt. "ladderplan" works out the ladder of
    /// every building at home, "ladderplanitaly" (or sweden, norrland, west) of a country: Tools/ladders.py puts the ladders-report.txt files into Resources/PocketPet.
    public partial class Life
    {
        /// A building's ladder, looked for with its street really there: you're put next to it first.
        IEnumerator GoSee(Vector3 at)
        {
            if (OnLadder) DropLadder(); if (Leaping) EndLeap(false);
            Hud.CloseModal(); Hud.CloseMenu(); You.ResetAll(); Rooftops.On = null; RoofMap.Forget(); You.Place(new Vector3(at.x, 0, at.z), 0); ParkingGarage.FootY = 0;
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.ShoulderPitch = 4; Rig.Snap(); Save.hp = 100; Save.wanted = 0; gunOut = false;
            if (Abroad.Here != null) { Abroad.Stream(at); PocketPet.Town.EuroRush = true; for (int j = 0; j < 400; j++) { PocketPet.Town.EuroTick(Abroad.Here, at, false); if (!PocketPet.Town.EuroBusy) break; if (j % 4 == 3) yield return null; } PocketPet.Town.EuroRush = false; }
            float until = Time.realtimeSinceStartup + 0.7f; for (int i = 0; i < 14 || Time.realtimeSinceStartup < until; i++) yield return null;
        }

        IEnumerator LadderPlanShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "ladderplan-report.txt"), log.ToString()); }
            Application.logMessageReceived += (msg, stack, type) => { if (type == LogType.Exception) Note("ERROR " + msg + "\n" + stack); };
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); SetSpeed(1); Save.minute = 11 * 60; Rig.Bounds = Town.CamBounds; Time.captureDeltaTime = 1 / 20f; ladderBake = true;
            string id = OnlyShots.Length > 10 ? OnlyShots.Substring(10) : null;
            if (id != null)
            {
                var land = LandOf(id); Rig.Cam.enabled = false; Save.abroad = id;
                // The coast lets go of itself while you aren't there: build it in one go, and be there.
                if (id == "west") yield return ResumeAbroad(); else yield return BuildLand(land, null);
                Rig.Cam.enabled = true;
                Abroad.Here = land; Save.abroad = land.Id; land.Root.gameObject.SetActive(true); You.ResetAll(); You.Grid = null;
            }
            yield return GoSee(id != null ? Abroad.Here.Arrive : new Vector3(-4, 0, -16.6f)); GunProbe.WarmUp(); for (int i = 0; i < 20; i++) yield return null;
            Note("height check " + GunProbe.State); FileLadders();
            var all = ladderBuildings.FindAll(b => id != null ? b.foot.y < -5000 : b.foot.y > -5000); Note(all.Count + " buildings, " + sideLadders.Count + " already planned");
            // Block by block, so each street is fetched once.
            if (id == "west")
            {
                all.Clear(); foreach (var p in Town.WestParcels)
                {
                    WestRush(new Vector3(p.Box.center.x, 0, p.Box.center.y)); if (p.Root == null) continue;
                    foreach (var (foot, top) in p.Roofs) all.Add((p.W(foot), p.At.y + top));
                }
                Note(all.Count + " buildings in the West");
            }
            var blocks = new SortedDictionary<int, List<(Rect foot, float top)>>();
            foreach (var b in all) { int x = Mathf.FloorToInt(b.foot.center.x / 90), z = Mathf.FloorToInt(b.foot.center.y / 90), key = x * 4000 + (x % 2 == 0 ? z : -z); if (!blocks.TryGetValue(key, out var some)) blocks[key] = some = new List<(Rect, float)>(); some.Add(b); }
            int done = 0, made = 0, had = 0, pic = 1240; float seen = Time.realtimeSinceStartup; var none = new List<string>(); SideLadder show = null;
            var lines = new List<string>();
            foreach (var block in blocks.Values)
            {
                var mid = Vector2.zero; foreach (var b in block) mid += b.foot.center / block.Count;
                Rig.Cam.enabled = false; if (id == "west") WestRush(new Vector3(mid.x, 0, mid.y)); yield return GoSee(new Vector3(mid.x, 0, mid.y)); FileLadders();
                foreach (var (foot, top) in block)
                {
                    done++; if (HasLadder(foot) || sideLadders.ContainsKey(foot)) { had++; continue; }
                    DropSide(foot); ladderless.Remove(foot); yield return PlanLadder(foot, top);
                    if (sideLadders.TryGetValue(foot, out var l)) { made++; lines.Add(LadderLine(l)); if (made % 12 == 1 || l.Lean && made % 5 == 0) show = l; }
                    else none.Add(foot.center.x.ToString("0") + ", " + foot.center.y.ToString("0") + "  " + foot.width.ToString("0") + " by " + foot.height.ToString("0") + ", " + top.ToString("0") + " m tall: " + ladderWhy);
                }
                File.WriteAllText(Path.Combine(folder, "ladders-report.txt"), string.Join("\n", lines));
                if (show != null && (pic < 1246 || Time.realtimeSinceStartup - seen > 150) && pic < 1275)
                {
                    seen = Time.realtimeSinceStartup; var l = show; show = null; Hang(l);
                    yield return GoSee(l.At - l.In * 5 + Vector3.Cross(Vector3.up, l.In) * 2); Rig.Yaw = l.Yaw - 18; Rig.ShoulderPitch = -10; Rig.Snap(); Rig.Cam.enabled = true; for (int i = 0; i < 6; i++) yield return null;
                    yield return snap((pic++) + "-ladder-" + l.At.x.ToString("0") + "-" + l.At.z.ToString("0"), 0.1f);
                }
            }
            Rig.Cam.enabled = true;
            Note(done + " looked at, " + made + " new ladders, " + had + " had one, " + none.Count + " without:\n" + string.Join("\n", none));
            yield return snap("1299-end", 0.1f);
        }

        IEnumerator ParkourShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "parkour-report.txt"), log.ToString()); }
            void Check(string what, bool ok, string more = "") { if (!ok) bad++; Note((ok ? "PASS  " : "FAIL  ") + what + (more == "" ? "" : "  (" + more + ")")); }
            string At(Vector3 p) => p.x.ToString("0.0") + ", " + p.y.ToString("0.0") + ", " + p.z.ToString("0.0");
            var errors = new List<string>();
            Application.logMessageReceived += (msg, stack, type) => { if (type == LogType.Exception && errors.Count < 10) { errors.Add(msg); Note("ERROR " + msg + "\n" + stack); } };
            Time.captureDeltaTime = 1 / 24f;
            IEnumerator Play(float seconds) { for (float t = 0; t < seconds; t += Time.deltaTime) yield return null; }
            IEnumerator Still(string name) { float was = Time.captureDeltaTime; Rig.Cam.enabled = true; yield return null; Time.timeScale = 0; yield return snap(name, 0.1f); Time.timeScale = 1; Time.captureDeltaTime = was; Rig.Cam.enabled = false; }
            float unit = Hud.Canvas.scaleFactor; var thumb = new Vector2(150 * unit, 150 * unit);
            IEnumerator Push(Vector2 way) { Hud.Stick.ShotThumb = thumb; yield return null; yield return null; Hud.Stick.ShotThumb = thumb + way * 90 * unit; yield return null; }
            IEnumerator Free() { Hud.Stick.ShotThumb = null; yield return null; yield return null; }
            void Press() { var e = new PointerEventData(EventSystem.current); ExecuteEvents.Execute(jumpImg.gameObject, e, ExecuteEvents.pointerDownHandler); ExecuteEvents.Execute(jumpImg.gameObject, e, ExecuteEvents.pointerUpHandler); }
            void Face(float yaw, float pitch = 4) { You.transform.rotation = Quaternion.Euler(0, yaw, 0); Rig.Yaw = yaw; Rig.ShoulderPitch = pitch; Rig.Snap(); }
            bool eyes = OnlyShots.StartsWith("eyes"); int pic = eyes ? 1220 : 1200; string Pic(string name) => (pic++) + "-" + name;

            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); SetSpeed(1); Save.minute = 11 * 60; Rig.Bounds = Town.CamBounds;
            yield return GoSee(new Vector3(-4, 0, -16.6f)); yield return Play(1);
            Check("the right view", Rig.Eyes == eyes); Check("the height check works", GunProbe.Works, GunProbe.State);

            // ----- Letting go of the stick -----
            bool spots = OnlyShots == "wallspots";
            if (!spots) foreach (bool run in new[] { false, true })
            {
                yield return GoSee(new Vector3(-10, 0, -16.6f)); Face(90); You.Run = run; yield return Push(Vector2.up); yield return Play(1.2f);
                float pace = You.Pace; var a = You.transform.position; yield return Free(); yield return Play(1); float slid = Flat(You.transform.position - a).magnitude; You.Run = false;
                Check(run ? "stops from a run" : "stops from a walk", slid < (run ? 0.75f : 0.45f), "at " + pace.ToString("0.0") + " m/s, " + slid.ToString("0.00") + " m on");
            }

            // ----- Bare walls, all over the map -----
            FileLadders(); var some = ladderBuildings.FindAll(b => b.foot.y > -5000 && b.top > 3.2f && b.top < 16); var rnd = new System.Random(5);
            for (int i = some.Count - 1; i > 0; i--) { int j = rnd.Next(i + 1); (some[i], some[j]) = (some[j], some[i]); }
            int tried = 0, up = 0, shown = 0, seen = 0, missed = 0, open = 0, rounds = 0; float sank = 0;
            if (spots) some = some.FindAll(b => WallSpots.Exists(p => new Rect(b.foot.x - 1.5f, b.foot.y - 1.5f, b.foot.width + 3, b.foot.height + 3).Contains(p)));
            // There, all along every side, and at the shops next to the second one: signs and awnings are only over part of a wall.
            var along = new List<(int side, float k)>();
            if (spots)
            {
                var near = ladderBuildings.FindAll(b => b.top > 3.2f && b.top < 16 && !some.Contains(b) && (b.foot.center - WallSpots[1]).magnitude < 60); near.Sort((a, b) => (a.foot.center - WallSpots[1]).magnitude.CompareTo((b.foot.center - WallSpots[1]).magnitude));
                some.AddRange(near.GetRange(0, Mathf.Min(4, near.Count))); var each = some; some = new List<(Rect foot, float top)>();
                foreach (var b in each) for (int side = 0; side < 4; side++) for (float k = -0.42f; k < 0.43f; k += 0.14f) { some.Add(b); along.Add((side, k)); }
            }
            foreach (var (foot, top) in some)
            {
                if (tried >= (spots ? 70 : 26)) break; seen++;
                Vector3 spot = default, into = default; bool ok = false;
                for (int side = 0; side < 4 && !ok; side++)
                {
                    if (spots && side != along[seen - 1].side) continue;
                    into = side == 0 ? Vector3.forward : side == 1 ? Vector3.left : side == 2 ? Vector3.back : Vector3.right; var mid = new Vector3(foot.center.x, 0, foot.center.y) - into * (side % 2 == 0 ? foot.height : foot.width) / 2;
                    float wide = side % 2 == 0 ? foot.width : foot.height;
                    foreach (float k in spots ? new[] { along[seen - 1].k } : new[] { 0.3f, -0.3f, 0.1f }) { spot = mid + Vector3.Cross(Vector3.up, into) * wide * k - into * 0.7f; if (CanStandAt(spot) && CanStandAt(spot - into) && !DoorBeside(spot)) { ok = true; break; } }
                }
                if (!ok) continue;
                Rig.Cam.enabled = false; tried++; yield return GoSee(spot); Face(Quaternion.LookRotation(into).eulerAngles.y); yield return Push(Vector2.up); yield return Play(0.35f); yield return Free();
                bool front = SolidAhead(into); string said = JumpOffer.word; Press(); for (float t = 0; t < 1 && !OnLadder && !Leaping; t += Time.deltaTime) yield return null;
                if (!OnLadder && !front) { for (float t = 0; t < 3 && Leaping; t += Time.deltaTime) yield return null; tried--; open++; if (missed++ < 6) yield return Still((1250 + missed) + "-open-front"); continue; }
                if (!OnLadder) { for (float t = 0; t < 3 && Leaping; t += Time.deltaTime) yield return null; Note("      at " + At(spot) + " didn't take hold (" + said + "; stood at " + At(You.transform.position) + ", wall " + faceFar.ToString("0.00") + " m off), " + top.ToString("0") + " m building"); if (missed++ < 6) yield return Still((1250 + missed) + "-no-hold"); continue; }
                yield return Push(Vector2.up); float high = 0; bool took = false, swung = false;
                for (float t = 0; t < 30 && OnLadder; t += Time.deltaTime) { high = Mathf.Max(high, You.transform.position.y); if (!took && shown < 5 && You.transform.position.y > top * 0.45f) { took = true; shown++; yield return Still(Pic("by-hand")); } if (wallPart == 2 && roundAt > 0.45f && !swung) { swung = true; rounds++; if (rounds < 4) yield return Still((1259 + rounds) + "-round"); } yield return null; }
                yield return Free(); bool there = !OnLadder && Rooftops.On != null; if (there) up++; else if (OnLadder) Note("      in front of you: " + WallSeen()); if (!there) Note("      at " + At(spot) + " on a " + top.ToString("0.0") + " m building: " + (OnLadder ? "hung at " : "fell to ") + At(You.transform.position) + ", highest " + high.ToString("0.0"));
                if (there) sank = Mathf.Max(sank, You.Look.Body.localPosition.magnitude); else if (missed++ < 6) yield return Still((1250 + missed) + "-stuck");
                if (there && shown < 9) { shown++; yield return Still(Pic("up-by-hand")); }
            }
            if (spots) { Rig.Cam.enabled = true; Note(up + " of " + tried + " climbed, " + rounds + " round something that sticks out"); yield return Still("1239-end"); yield break; }
            Check("bare walls climbed to the top", up >= tried * 0.85f && tried > 10, up + " of " + tried + ", and " + open + " fronts that are porches or stilts");

            Check("your body comes up with you", sank < 0.05f, sank.ToString("0.00") + " m out of place");

            // ----- Ladders on the side of buildings -----
            tried = up = shown = 0; laddersAt = float.MaxValue;
            foreach (var (foot, top) in some.GetRange(seen < some.Count - 40 ? seen : 0, Mathf.Min(40, some.Count)))
            {
                if (tried >= 16) break; if (HasLadder(foot)) continue;
                yield return GoSee(new Vector3(foot.center.x, 0, foot.yMin - 2)); if (!sideLadders.ContainsKey(foot)) yield return PlanLadder(foot, top);
                if (!sideLadders.TryGetValue(foot, out var l)) { Note("      no place for a ladder at " + foot.center + ", " + top.ToString("0.0") + " m"); continue; }
                tried++; Hang(l); yield return GoSee(l.Climb.Foot); Face(l.Yaw); yield return Play(0.4f); Press(); bool took = false;
                for (float t = 0; t < 1.5f && !OnLadder; t += Time.deltaTime) yield return null;
                for (float t = 0; t < 40 && OnLadder; t += Time.deltaTime) { if (!took && shown < 4 && ladderAt > l.Climb.Long * 0.5f) { took = true; shown++; yield return Still(Pic(l.Lean ? "leaning-ladder" : "side-ladder")); } yield return null; }
                bool there = !OnLadder && Rooftops.On != null && You.transform.position.y > l.Top - 2; if (there) up++; else Note("      ladder at " + At(l.At) + " to " + l.Top.ToString("0.0") + ": ended at " + At(You.transform.position) + (OnLadder ? ", still on it" : ""));
                if (!there) continue;
                // And down again.
                You.transform.position = upLast = l.Climb.Land; if (Rooftops.On.Mapped) Rooftops.On.Y = l.Climb.Land.y; Face(l.Yaw + 180, 35); yield return Play(0.4f); Press(); yield return Play(0.3f);
                if (!OnLadder) { Note("      can't get back on at the top, " + At(l.Climb.Land) + " (" + JumpOffer.word + ")"); up--; continue; }
                for (float t = 0; t < 40 && OnLadder; t += Time.deltaTime) yield return null;
                if (Rooftops.On != null || !CanStandAt(You.transform.position)) { up--; Note("      down the ladder ended at " + At(You.transform.position)); }
            }
            Check("ladders up and down", up >= tried * 0.9f && tried > 5, up + " of " + tried);

            // ----- Roof to roof -----
            tried = up = shown = 0; float worst = 0;
            foreach (var (a, ta) in some)
            {
                if (tried >= 24) break; bool found = false;
                foreach (var (b, tb) in ladderBuildings)
                {
                    if (a == b || tb < 3 || tb > ta + 2 || tb < ta - 6 || found) continue;
                    float dx = Mathf.Max(b.xMin - a.xMax, a.xMin - b.xMax), dz = Mathf.Max(b.yMin - a.yMax, a.yMin - b.yMax);
                    bool alongX = dx > 0.8f && dx < 4.5f && Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin) > 3, alongZ = dz > 0.8f && dz < 4.5f && Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin) > 3;
                    if (!alongX && !alongZ) continue; found = true;
                    var dir = alongX ? (b.center.x > a.center.x ? Vector3.right : Vector3.left) : b.center.y > a.center.y ? Vector3.forward : Vector3.back;
                    float mid = alongX ? (Mathf.Min(a.yMax, b.yMax) + Mathf.Max(a.yMin, b.yMin)) / 2 : (Mathf.Min(a.xMax, b.xMax) + Mathf.Max(a.xMin, b.xMin)) / 2;
                    var edge = alongX ? new Vector3(dir.x > 0 ? a.xMax : a.xMin, ta, mid) : new Vector3(mid, ta, dir.z > 0 ? a.yMax : a.yMin);
                    yield return GoSee(edge); RoofMap.Look(edge); yield return Play(0.6f);
                    Vector3 from = default; float y = 0; bool stand = false; foreach (float back in new[] { 3.5f, 2.5f, 4.5f, 1.8f }) { from = edge - dir * back; if (RoofMap.Land(from, out y) && Mathf.Abs(y - ta) < 2.5f) { stand = true; break; } }
                    if (!stand) { found = false; continue; }
                    from.y = y; Rooftops.Found.Y = y; Rooftops.On = Rooftops.Found; Rooftops.Aloft = true; You.transform.position = upLast = from; Face(Quaternion.LookRotation(dir).eulerAngles.y, 10); yield return Play(0.3f);
                    You.Run = true; yield return Push(Vector2.up); Hurdle aim = default; bool ring = false;
                    for (float t = 0; t < 2.5f; t += Time.deltaTime) { yield return null; if (hurdleOn && hurdle.Fly && hurdle.Deck != null) { ring = true; break; } }
                    if (!ring) { Note("      no ring from " + At(from) + " toward " + At(new Vector3(b.center.x, tb, b.center.y)) + ", now at " + At(You.transform.position) + " (" + JumpOffer.word + ")"); tried++; yield return Free(); You.Run = false; break; }
                    if (shown < 6) yield return Still(Pic("ring")); aim = hurdle; Press(); for (float t = 0; t < 0.6f && !Leaping; t += Time.deltaTime) yield return null; aim = over; bool took = false;
                    for (float t = 0; t < 5 && (Leaping || onWall); t += Time.deltaTime) { if (Leaping && leapAt > 0.5f && !took && shown < 6) { took = true; shown++; yield return Still(Pic("roof-to-roof")); } yield return null; }
                    var end = You.transform.position; yield return Free(); You.Run = false; yield return Play(0.6f); tried++;
                    float miss = Flat(end - aim.Land).magnitude, slid = Flat(You.transform.position - end).magnitude; worst = Mathf.Max(worst, miss);
                    bool good = Rooftops.On != null && miss < 0.35f && slid < 0.8f; if (good) up++; else Note("      from " + At(from) + " aimed at " + At(aim.Land) + (aim.Grab ? " by the edge" : "") + ", came down at " + At(end) + ", slid " + slid.ToString("0.0") + (Rooftops.On == null ? ", in the street" : ""));
                    break;
                }
            }
            Check("roof to roof, down in the ring", up >= tried * 0.85f && tried > 6, up + " of " + tried + ", worst " + worst.ToString("0.00") + " m off");
            Rig.Cam.enabled = true; Check("no errors", errors.Count == 0, string.Join(" | ", errors)); Note(bad == 0 ? "ALL PASSED" : bad + " FAILED"); yield return Still("1239-end");
        }

        /// Walls that a longer tour got stuck on: the tour "wallspots" tries only these.
        static readonly List<Vector2> WallSpots = new List<Vector2> { new Vector2(1134.2f, -132.4f), new Vector2(-38, -79), new Vector2(-1146.5f, 418.5f) };

        /// What the climber sees: how far the nearest thing is at each height, over a body's width.
        string WallSeen()
        {
            var p = You.transform.position; var w = wallLook; if (w.Far == null) return "nothing"; float body = Vector3.Dot(p - w.Origin, w.Forward), off = Vector3.Dot(p - w.Origin, w.Right);
            var rows = new List<string>(); for (float y = 0.1f; y < 2.8f; y += 0.2f) { float d = Near(w, off - 0.25f, off + 0.25f, p.y + y, p.y + y); rows.Add(y.ToString("0.0") + " m: " + (d > 50 ? "open" : (d - body).ToString("0.00"))); }
            RoofMap.Look(p); return string.Join(", ", rows) + "; body " + body.ToString("0.00") + ", seen " + (Time.time - wallLookAt).ToString("0.0") + " s ago, at " + p.ToString("0.0") + ", into " + wallInto.ToString("0.0") + "; over you " + (RoofMap.Knows(p, 1.5f) ? RoofMap.At(p).ToString("0.0") : "not known");
        }

        /// A wall in front of you where a person's hands and feet go, and not an open porch or the legs of a beach house.
        bool SolidAhead(Vector3 into)
        {
            float feet = SandFeet.Ground(You.transform.position); int rows = 0, on = 0;
            if (faceLook.Far == null) return true;
            for (float y = feet + 0.5f; y < feet + 2.3f; y += 0.19f) { rows++; if (Near(faceLook, -0.3f, 0.3f, y, y) < 2) on++; }
            return on >= rows * 0.6f;
        }

        /// The way across a roof, round what stands on it, in steps of 30 cm.
        static List<Vector3> RoofWay(Vector3 from, Vector3 to)
        {
            const float S = 0.3f; var came = new Dictionary<Vector2Int, Vector2Int>(); var high = new Dictionary<Vector2Int, float>(); var next = new Queue<Vector2Int>();
            Vector3 Spot(Vector2Int c) => new Vector3(from.x + c.x * S, 0, from.z + c.y * S);
            came[Vector2Int.zero] = Vector2Int.zero; high[Vector2Int.zero] = from.y; next.Enqueue(Vector2Int.zero); var best = Vector2Int.zero; float near = 1e9f;
            while (next.Count > 0)
            {
                var c = next.Dequeue(); float d = Flat(Spot(c) - to).magnitude; if (d < near) { near = d; best = c; } if (d < 0.6f) break;
                foreach (var step in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                {
                    var n = c + step; if (came.ContainsKey(n) || Mathf.Abs(n.x) > 38 || Mathf.Abs(n.y) > 38 || !RoofMap.Open(Spot(n), high[c])) continue;
                    came[n] = c; high[n] = RoofMap.At(Spot(n)); next.Enqueue(n);
                }
            }
            var way = new List<Vector3>(); for (var c = best; c != Vector2Int.zero; c = came[c]) way.Insert(0, Spot(c)); return way;
        }

        /// "nestclimb" (home), "nestclimbitaly", "nestclimbsweden", "nestclimbwest": every sniper nest there has to be reachable
        /// from the street, up its building's ladder and across the roof, and up a bare wall too. Writes nestclimb-report.txt.
        IEnumerator NestClimbShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0, pic = 1270; void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "nestclimb-report.txt"), log.ToString()); }
            void Check(string what, bool ok, string more = "") { if (!ok) bad++; Note((ok ? "PASS  " : "FAIL  ") + what + (more == "" ? "" : "  (" + more + ")")); }
            string At(Vector3 p) => p.x.ToString("0.0") + ", " + p.y.ToString("0.0") + ", " + p.z.ToString("0.0");
            Application.logMessageReceived += (msg, stack, type) => { if (type == LogType.Exception) { bad++; Note("ERROR " + msg + "\n" + stack); } };
            float unit = Hud.Canvas.scaleFactor; var thumb = new Vector2(150 * unit, 150 * unit); Time.captureDeltaTime = 1 / 24f;
            IEnumerator Play(float seconds) { for (float t = 0; t < seconds; t += Time.deltaTime) yield return null; }
            IEnumerator Push() { Hud.Stick.ShotThumb = thumb; yield return null; yield return null; Hud.Stick.ShotThumb = thumb + Vector2.up * 90 * unit; yield return null; }
            IEnumerator Free() { Hud.Stick.ShotThumb = null; yield return null; yield return null; }
            void Press() { var e = new PointerEventData(EventSystem.current); ExecuteEvents.Execute(jumpImg.gameObject, e, ExecuteEvents.pointerDownHandler); ExecuteEvents.Execute(jumpImg.gameObject, e, ExecuteEvents.pointerUpHandler); }
            void Face(float yaw, float pitch = 4) { You.transform.rotation = Quaternion.Euler(0, yaw, 0); Rig.Yaw = yaw; Rig.ShoulderPitch = pitch; Rig.Snap(); }
            IEnumerator Still(string name) { float was = Time.captureDeltaTime; Rig.Cam.enabled = true; yield return null; Time.timeScale = 0; yield return snap((pic++) + "-" + name, 0.1f); Time.timeScale = 1; Time.captureDeltaTime = was; Rig.Cam.enabled = false; }

            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); SetSpeed(1); Save.minute = 11 * 60; Rig.Bounds = Town.CamBounds;
            string id = OnlyShots.Length > 9 ? OnlyShots.Substring(9) : null;
            if (id != null) { Rig.Cam.enabled = false; Save.abroad = id; yield return ResumeAbroad(); }
            GunProbe.WarmUp(); for (int i = 0; i < 20; i++) yield return null;
            if (id != null)
                foreach (var n in cityNests.FindAll(q => q.Land == id))
                    foreach (var d in Abroad.Here.Districts)
                    {
                        if (n.P != null || !n.In(d.name)) continue;
                        var mid = new Vector3(d.r.center.x, 0, d.r.center.y); if (id == "west") WestRush(mid); yield return GoSee(mid); n.NextTry = 0; cityNestAt = 0; yield return Play(0.5f);
                    }
            foreach (var n in cityNests) if (n.Land == id && n.P == null) Check(n.Name + " has a place", false);

            foreach (var nest in new List<Perch>(perches))
            {
                if (nest.Window || nest.Roof.z < -5000 != (id != null)) continue;
                var goal = nest.Roof; Rig.Cam.enabled = false; if (id == "west") WestRush(goal); yield return GoSee(goal); laddersAt = 0; yield return Play(0.6f); FileLadders();
                Rect own = default; float top = 0, small = 1e9f;
                foreach (var b in ladderBuildings) { var r = new Rect(b.foot.x - 0.5f, b.foot.y - 0.5f, b.foot.width + 1, b.foot.height + 1); if (r.Contains(new Vector2(goal.x, goal.z)) && r.width * r.height < small && (b.top <= 0 || Mathf.Abs(b.top - goal.y) < 4)) { small = r.width * r.height; own = b.foot; top = b.top; } }
                if (own.width < 1) { Check(nest.Name, false, "no building under it at " + At(goal)); continue; }
                if (!sideLadders.ContainsKey(own) && !HasLadder(own)) { ladderless.Remove(own); yield return PlanLadder(own, top); }
                Rooftops.Climb c = sideLadders.TryGetValue(own, out var l) ? l.Climb : null;
                if (c == null) foreach (var q in Rooftops.Climbs) if (!q.Finds && q.Low == null && q.High != null && !q.Gone && new Rect(own.x - 2, own.y - 2, own.width + 4, own.height + 4).Contains(new Vector2(q.A.x, q.A.z))) { c = q; break; }
                float near = 99;
                if (c != null)
                {
                    yield return GoSee(c.Foot); Face(c.Yaw); yield return Play(0.4f); Press(); for (float t = 0; t < 1.5f && !OnLadder; t += Time.deltaTime) yield return null;
                    yield return Push(); for (float t = 0; t < 70 && OnLadder; t += Time.deltaTime) yield return null;
                    if (Rooftops.On != null)
                    {
                        // Across the roof; something low in the way is jumped over.
                        var last = You.transform.position; float still = 0, asked = -9; var way = new List<Vector3>();
                        for (float t = 0; t < 40; t += Time.deltaTime)
                        {
                            var to = Flat(goal - You.transform.position); near = to.magnitude; if (near < 1.5f || Rooftops.On == null && !Leaping && !OnLadder) break;
                            if (Time.time - asked > 1.2f && Rooftops.On != null && !Leaping) { asked = Time.time; RoofMap.Look(You.transform.position); way = RoofWay(You.transform.position, goal); }
                            while (way.Count > 0 && Flat(way[0] - You.transform.position).magnitude < 0.5f) way.RemoveAt(0);
                            if (way.Count > 0) to = Flat(way[0] - You.transform.position);
                            if (!OnLadder && !Leaping) Face(Quaternion.LookRotation(to).eulerAngles.y + (still > 1 ? 70 : 0));
                            still = (You.transform.position - last).magnitude < 0.02f ? still + Time.deltaTime : Mathf.Max(0, still - Time.deltaTime * 0.5f); last = You.transform.position; if (still > 0.5f && still < 0.55f) Press();
                            yield return null;
                        }
                    }
                    yield return Free();
                }
                RoofMap.Look(You.transform.position); yield return Play(0.4f); bool sky = RoofMap.At(goal) < goal.y + 1.2f || RoofMap.At(goal - Quaternion.Euler(0, nest.Yaw, 0) * Vector3.forward * 1.2f) < goal.y + 1.2f;
                if (!sky) Note("      " + nest.Name + " is under the roof: " + RoofMap.At(goal).ToString("0.0") + " over it");
                Check(nest.Name + ", by ladder", near < 2.5f && sky && Mathf.Abs(You.transform.position.y - goal.y) < 3.5f, c == null ? "no ladder" : near > 90 ? "never got up, at " + At(You.transform.position) : near.ToString("0.0") + " m from it, at " + At(You.transform.position));
                Face(nest.Yaw, 12); yield return Still(nest.Id);

                // And without the ladder, from any side.
                bool hand = false; string why = "";
                for (int side = 0; side < 4 && !hand; side++)
                {
                    var into = side == 0 ? Vector3.forward : side == 1 ? Vector3.left : side == 2 ? Vector3.back : Vector3.right; var mid = new Vector3(own.center.x, 0, own.center.y) - into * (side % 2 == 0 ? own.height : own.width) / 2; float wide = side % 2 == 0 ? own.width : own.height;
                    foreach (float k in new[] { 0.3f, -0.3f, 0.1f })
                    {
                        var spot = mid + Vector3.Cross(Vector3.up, into) * wide * k - into * 0.7f; if (!CanStandAt(spot) || !CanStandAt(spot - into) || DoorBeside(spot)) continue;
                        yield return GoSee(spot); Face(Quaternion.LookRotation(into).eulerAngles.y); yield return Push(); yield return Play(0.35f); yield return Free(); Press(); for (float t = 0; t < 1 && !OnLadder && !Leaping; t += Time.deltaTime) yield return null;
                        yield return Push(); for (float t = 0; t < 50 && OnLadder; t += Time.deltaTime) yield return null; yield return Free();
                        hand = !OnLadder && Rooftops.On != null && Mathf.Abs(You.transform.position.y - goal.y) < 3; if (!hand) why += At(You.transform.position) + "; "; break;
                    }
                }
                Note((hand ? "      up the wall by hand too: " : "      not by hand: ") + nest.Name + " " + why);
            }
            Rig.Cam.enabled = true; Note(bad == 0 ? "ALL PASSED" : bad + " FAILED"); yield return snap("1299-end", 0.1f);
        }
    }
}
