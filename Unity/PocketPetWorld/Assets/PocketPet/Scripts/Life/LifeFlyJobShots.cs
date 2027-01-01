using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "flyjobs" (shots 1340-1399): the paid flights and the other places to land. A scenic flight past
    /// its three sights, a skydive with the canopies coming down, a passenger to the Mesa, landings at Maple
    /// International and on Main Beach, the sunset charter in the Kestrel at Eastgate Regional, a night landing by
    /// the runway lights, wind, and an empty tank. flyjobs-report.txt has the numbers.
    public partial class Life
    {
        IEnumerator FlyJobShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "flyjobs-report.txt"), log.ToString()); }
            using var draws = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count");
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); SetSpeed(1); Save.wanted = 0; Save.heat = 0; Save.money = Mathf.Max(Save.money, 12000000); Save.day = 23; Save.minute = 10 * 60 + 30; Rig.Bounds = Town.CamBounds;
            You.Place(Town.FieldStand, 0); BuyBiz("eastgate"); Hud.CloseModal(); FieldTick(); for (int i = 0; i < 5; i++) yield return null; SockTick();
            foreach (var n in new[] { "Silver Bay Circuit", "Skyline Downtown", "Coast Highway", "Sunset Pier", "Cliffside", "Pinecrest", "Red Mesa", "Bay Bridge", "The Harbor", "Redline Dragway", "Pinecrest Pass summit", "Maple City" }) Note($"sight {n}: {(SightAt(n) is Vector3 v ? v.ToString() : "MISSING")}, picture {(PlacePics.TryGetValue(n, out var p) ? p : "none")}");
            foreach (var s in Strips()) for (int e = 0; e < 2; e++)
            {
                // What stands in the way of coming in, or on the strip itself.
                int block = 0; string first = ""; for (float d = 0; d < s.Long; d += 4) foreach (var side in new[] { -1f, 0, 1 }) { var q = (e == 0 ? s.A : s.B) + s.Way(e) * d + Quaternion.Euler(0, 90, 0) * s.Way(e) * side * s.Half; foreach (var r in Town.Solids) if (r.Contains(new Vector2(q.x, q.z))) { block++; if (first == "") first = r.ToString(); } }
                Note($"strip {s.Name} end {e}: {s.Long:0} m, heading {s.Yaw(e):0}, aim {s.Aim(e)}, mark {s.Mark[e]:0} m in, glide {s.Glide[e]:0.0}, floor {PocketPet.Town.GroundY(s.Aim(e).x, s.Aim(e).z, s.A.y + 1):0.00}, blocked {block} {first}"); { var up = new StringBuilder(); for (float back = 20; back <= 420; back += 40) { var q = s.Aim(e) - s.Way(e) * back; q.y = 400; up.Append($" {FlyFloor(q) - s.A.y:0}"); } Note("  ground under the way in, every 40 m:" + up); }
            }
            Vector2 hand = Vector2.zero; flyStick = () => hand;

            // Holds a heading and a height.
            void Hold(float yaw, float high) { float turn = Mathf.DeltaAngle(flyer.Yaw, yaw); hand.x = Mathf.Clamp(turn / 25, -1, 1); hand.y = Mathf.Clamp((high - flyer.Pos.y) / 25, -0.8f, 0.55f); }
            void Put(Vector3 at, float yaw, float v = 50) { flyer.Pos = at; flyer.Yaw = yaw; flyer.V = v; flyer.Lever = flyer.Power = 0.7f; flyer.Gamma = flyer.Pitch = flyer.Bank = 0; flyer.OnGround = false; flyer.FlapSetting = 0; flyAloft = 30; flyCamYaw = yaw; flyWorst = 0; flyBounces = 0; flyAir.Follow(at, flyer.Velocity); }
            IEnumerator Ready() { float until = Time.realtimeSinceStartup + 60; var stay = flyer.Pos; while (InPlane && (!flyAir.Ready || until - Time.realtimeSinceStartup > 58) && Time.realtimeSinceStartup < until) { flyer.Pos = stay; yield return null; } }

            // Comes in over one end by the approach lights and rolls out. Pictures on the way.
            IEnumerator Land(Strip s, int end, string name, float from = 700, bool stop = true)
            {
                if (!InPlane || flyCrashed) { Note($"{name}: not flying"); yield break; }
                var d = s.Way(end); var aim = s.Aim(end); var over = new Vector3(d.z, 0, -d.x); float glide = Mathf.Tan(s.Glide[end] * Mathf.Deg2Rad), nose = -0.42f * s.Glide[end] / Gentle;
                // From as far out as the way is clear.
                float clear = 0; for (float back = 40; back <= from; back += 10) { float top = 0; for (int e = -1; e <= 1; e++) { var q = aim - d * back + over * (e * 9); q.y = 400; top = Mathf.Max(top, FlyFloor(q)); } if (s.A.y + back * glide < top + 7 && back > 130) break; clear = back - 10; } from = clear; Note($"{name}: from {from:0} m out at {s.Glide[end]:0.0} deg, mark {s.Mark[end]:0} m in");
                Put(aim - d * from + Vector3.up * from * glide + over * 5, s.Yaw(end), s.Long < 200 ? 30 : 38); flyer.FlapSetting = 3; yield return Ready(); bool tight = s.Long < 200; float vs = 0, clock = 0; bool mid = false, near = false, down = false;
                while (InPlane && !flyCrashed && clock < 90)
                {
                    float dt = Mathf.Min(Time.deltaTime, 0.12f); clock += dt; var r = aim - flyer.Pos; float away = r.x * d.x + r.z * d.z, side = -(r.x * over.x + r.z * over.z), off = s.A.y + Mathf.Max(0, away) * glide - flyer.Pos.y; vs = flyer.StallSpeed;
                    hand.x = Mathf.Clamp(Mathf.DeltaAngle(flyer.Yaw, s.Yaw(end) + Mathf.Clamp(-side * 1.5f - Vector3.Dot(flyer.Drift, over) * 1.6f, -16, 16)) / 25, -1, 1);
                    if (flyer.OnGround) { flyer.Lever = 0; hand.y = 0; if (flyer.V < 0.1f || !stop) break; }
                    else if (flyer.Pos.y - s.A.y < (tight ? 3 : 5) && away < (tight ? 8 : 60)) { flyer.Lever = 0; hand.y = 0.7f; }
                    else { flyer.Lever = Mathf.Clamp(0.34f + (vs * (tight ? 1.16f : 1.32f) - flyer.V) * 0.06f + off * 0.02f, 0, 1); hand.y = Mathf.Clamp(nose + off * 0.05f, -0.95f, 0.4f); }
                    if (!mid && away < from * 0.55f) { mid = true; yield return snap(name + "-approach", 0); Note($"  lined up: {Approach(out float an, out var to, out int en)} {to?.Name} {en}, {an:0.0} deg, wind {flyer.Wind}"); }
                    if (!near && away < 130) { near = true; if (!tight) yield return snap(name + "-short-final", 0); }
                    if (!down && flyer != null && flyer.OnGround) { down = true; Note($"  {name}: down at {flyer.Pos}, {away:0} m before the mark, {side:0.0} m off the middle, {flyer.V * FlightModel.ToKnots:0} knots, sinking {flyer.TouchSink:0.0}"); if (!tight) yield return snap(name + "-down", 0); }
                    yield return null;
                }
                Note($"{name}: {flyer?.V * FlightModel.ToKnots:0} knots at the end, {(flyCrashed ? "CRASHED " + flyWhy : "stopped")} at {flyer?.Pos}, {clock:0} s, on {(flyer != null ? StripAt(flyer.Pos, 4)?.Name ?? "nothing" : "-")}, money {Save.money}, seen {Save.stripsSeen}, last {flyLast:0.0}");
                yield return snap(name + "-stopped", 0);
            }
            IEnumerator Recover() { float w = Time.realtimeSinceStartup; while (InPlane && flyCrashed && Time.realtimeSinceStartup - w < 60) yield return null; if (InPlane) LeavePlane(); Hud.CloseModal(); Save.day = PocketPet.Num.Max(Save.day, Save.planeBackDay, Save.kestrelBackDay); Save.minute = 10 * 60 + 30; TwinGone(); if (planeOut) { planeOut = false; ApplyField(); } You.ResetAll(); You.Place(fieldPark + Quaternion.Euler(0, fieldParkYaw, 0) * Vector3.left * 2.8f, 0); FieldTick(); yield return null; }

            // Down on the mesa with a passenger, out, a full tank, and back in.
            IEnumerator Mesa()
            {
                Save.day = 23; for (int i = 0; i < 3 && Strips()[1 + (Save.day + Save.fieldFlights) % 3].Name != "Mesa Airstrip"; i++) Save.fieldFlights++;
                StartFlyJob(4); { int before = Save.money; yield return Land(Strips()[2], Strips()[2].Easy, "1360-mesa", 800); for (int i = 0; i < 10; i++) yield return null; Note($"passenger paid {Save.money - before}, job over {flyJob == null}"); }
                if (InPlane && !flyCrashed) { LeavePlane(); Note($"got out on the mesa at {You.transform.position}, plane out {planeOut}, tank {Save.planeFuel:0.00}, pump {PumpBlock(Save) ?? "yes"} ${FuelCost(Save)}"); FillPlane(); yield return snap("1361-out-on-the-mesa", 2); BoardPlane(); for (int i = 0; i < 4; i++) yield return null; Note($"back in: {InPlane} at {flyer?.Pos}, tank {flyFuel:0.00}"); }
            }
            // Tour "flymesa": only that.
            if (OnlyShots == "flymesa") { yield return Mesa(); yield return Recover(); flyStick = null; Note("done"); yield break; }

            // What a flight costs in memory: once round over the city and back without a cut, the way you'd fly it.
            void Mem(string at) => Note($"memory {at}: {PerfLog.UsedGb:0.00} GB, {PerfLog.Split()}, joined {ShapeShelf.FarBytes >> 20} MB");
            IEnumerator Wait(float s) { float w = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - w < s) yield return null; }
            {
                // First what one lot of shapes takes, so the other numbers can be read.
                Mem("before 120 MB of shapes"); var lot = new System.Collections.Generic.List<Mesh>(); var room = new byte[2 << 20]; for (int i = 0; i < 60; i++) { var m = new Mesh(); m.SetVertexBufferParams(room.Length / 32, new UnityEngine.Rendering.VertexAttributeDescriptor(UnityEngine.Rendering.VertexAttribute.Position), new UnityEngine.Rendering.VertexAttributeDescriptor(UnityEngine.Rendering.VertexAttribute.Normal), new UnityEngine.Rendering.VertexAttributeDescriptor(UnityEngine.Rendering.VertexAttribute.TexCoord0, UnityEngine.Rendering.VertexAttributeFormat.Float32, 2)); m.SetVertexBufferData(room, 0, 0, room.Length); m.UploadMeshData(true); lot.Add(m); yield return null; }
                yield return Wait(2); Mem("with them"); foreach (var m in lot) Destroy(m); yield return Wait(3); Mem("without them again");
                BoardPlane(); float w = Time.realtimeSinceStartup; while (InPlane && (!Beyond.Built || !flyAir.Ready) && Time.realtimeSinceStartup - w < 240) yield return null; Mem("in the plane");
                if (InPlane)
                {
                    Put(new Vector3(1728, 170, 900), 270); float c = 0, told = 0; int leg = 0; var way = new[] { new Vector3(1000, 180, 700), new Vector3(300, 180, 300), new Vector3(100, 170, -250), new Vector3(700, 160, -420), new Vector3(1500, 160, -200), new Vector3(1728, 120, 200) };
                    while (InPlane && !flyCrashed && leg < way.Length && c < 160) { c += Mathf.Min(Time.deltaTime, 0.12f); var to = way[leg] - flyer.Pos; if (Flat(to).magnitude < 120) leg++; Hold(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, 175); if (c > told) { told += 12; Mem($"{c:0} s at {flyer.Pos.x:0} {flyer.Pos.z:0}"); } yield return null; }
                    yield return snap("1339-over-the-city", 0); flyer.Park(new Vector3(Town.FieldRunX, 0, RunZ0(FieldTier) + 40), 0); yield return Wait(2); Mem("landed"); LeavePlane(); yield return Wait(8); Mem("on foot again"); var stood = You.transform.position; You.Place(new Vector3(1500, 0, 860), 0); Rig.Snap(); yield return Wait(12); Mem("walked away"); yield return Resources.UnloadUnusedAssets(); GC.Collect(); yield return Wait(2); Mem("after a clean-up"); You.Place(stood, 0); yield return Recover();
                }
            }

            FlyDial(); yield return snap("1340-dial", 1.5f); Hud.CloseModal(); FindFirstObjectByType<RadialDial>()?.Close(); yield return null;

            // Three sights with two tourists.
            StartFlyJob(0); Note($"scenic: in plane {InPlane}, aboard {flyJob?.Aboard.Count}, stops {flyJob?.Stops.Count}"); float t0 = Time.realtimeSinceStartup; while (InPlane && !Beyond.Built && Time.realtimeSinceStartup - t0 < 240) yield return null;
            yield return snap("1341-tourists", 1.5f); FlyLookAt(0, 0);
            if (flyJob != null)
            {
                flyLook = 100; flyLooked = Time.time + 60; yield return snap("1342-tourists-side", 0.5f); flyLook = 0; flyLooked = 0;
                for (int i = 0; i < flyJob.Stops.Count && InPlane && !flyCrashed; i++)
                {
                    var s = flyJob.Stops[i]; var from = s.At + new Vector3(0, 170, -620); from.y = Mathf.Max(from.y, FlyFloor(from) + 120); Put(from, 0); yield return Ready(); yield return snap($"1343-{i}-next", 0);
                    float c = 0; while (InPlane && !flyCrashed && !s.Done && c < 30) { c += Mathf.Min(Time.deltaTime, 0.12f); Hold(0, from.y); yield return null; }
                    Note($"  {s.Name}: seen {s.Done} after {c:0} s, mood {flyJob?.Mood:0.00}, draws {draws.LastValue}"); yield return snap($"1344-{i}-seen", 0);
                }
                int before = Save.money; yield return Land(Strips()[0], 0, "1345-scenic"); for (int i = 0; i < 12; i++) yield return null;
                Note($"scenic paid {Save.money - before}, job over {flyJob == null}"); yield return snap("1346-walking-off", 2);
            }
            yield return Recover();

            // The jump.
            Save.fieldJumps = 0; StartFlyJob(1);
            if (flyJob != null && InPlane)
            {
                var s = flyJob.Stops[0]; Put(new Vector3(s.At.x, 640, s.At.z - 260), 0); yield return Ready(); float c = 0; while (InPlane && c < 30 && Flat(s.At - flyer.Pos).magnitude > 60) { c += Mathf.Min(Time.deltaTime, 0.12f); Hold(0, 640); yield return null; }
                yield return snap("1350-over-the-target", 0); Note($"jump button {jumpButton != null && jumpButton.gameObject.activeSelf}, at {flyer.Pos}, target {s.At}"); var who = flyJob.Aboard.Count > 0 ? flyJob.Aboard[0].transform : null; JumpersAway(); Note($"near {flyJob.Drop:0.00}");
                for (int i = 0; i < 3; i++) { Hold(0, 640); yield return null; } yield return snap("1351-away", 0);
                // Watch the first one down from beside them.
                bool open = false; float w = 0; while (who != null && w < 70 && InPlane) { w += Mathf.Min(Time.deltaTime, 0.12f); Hold(flyer.Yaw + 40, 640); if (!open && who.Find("Parachute") != null) { open = true; Note($"open at {who.position.y:0} m after {w:0} s"); for (int i = 0; i < 25; i++) yield return null; yield return Watch(who, "1352-canopy", 9, 4); yield return Watch(who, "1353-canopy-wide", 26, 12); } if (who.position.y < 14) { yield return Watch(who, "1354-coming-down", 12, 3); break; } yield return null; }
                Note($"jumper at {(who != null ? who.position.ToString() : "gone")} after {w:0} s"); int before = Save.money; yield return Land(Strips()[0], 0, "1355-skydive"); for (int i = 0; i < 6; i++) yield return null; Note($"skydive paid {Save.money - before}, job over {flyJob == null}");
            }
            IEnumerator Watch(Transform who, string name, float back, float up)
            {
                var ui = flyUi.gameObject.activeSelf; flyUi.gameObject.SetActive(false); float scale = Time.timeScale; Time.timeScale = 0.01f; flyWatch = () => { if (who == null) return; var c = Rig.Cam.transform; var mid = who.position + Vector3.up * 2.8f; c.position = mid + new Vector3(back * 0.7f, up, -back); c.LookAt(mid); };
                for (int i = 0; i < 2; i++) yield return null; yield return snap(name, 0); flyWatch = null; Time.timeScale = scale; flyUi.gameObject.SetActive(ui);
            }
            yield return Recover();

            // The other places to land, with a passenger to the first.
            yield return Mesa();
            if (!InPlane || flyCrashed) { yield return Recover(); BoardPlane(); }
            yield return Land(Strips()[1], 0, "1365-maple"); if (!InPlane || flyCrashed) { yield return Recover(); BoardPlane(); }
            flyWindSet = new Vector3(1.5f, 0, 5); yield return Land(Strips()[3], Strips()[3].Easy, "1370-beach"); if (!InPlane || flyCrashed) { yield return Recover(); BoardPlane(); }
            else { LeavePlane(); SockTick(); yield return snap("1371-out-on-the-beach", 2); foreach (var s in socks) if (s != null && Mathf.Abs(s.transform.position.z + 680) < 20) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = s.transform.position + Vector3.down * 2; Rig.Yaw = 60; Rig.Pitch = 8; Rig.Distance = 13; yield return snap("1372-windsock", 2.5f); } BoardPlane(); }
            flyWindSet = null;

            // An empty tank over the farms: the propeller stops pulling and she glides.
            if (InPlane) { Put(new Vector3(1728, 160, 260), 0); flyFuel = 0.0004f; float c = 0; while (InPlane && !flyCrashed && c < 9) { c += Mathf.Min(Time.deltaTime, 0.12f); hand = Vector2.zero; flyer.Lever = 0.8f; yield return null; } Note($"dry {flyer?.Dry}, power {flyer?.Power:0.00}, {flyer?.V * FlightModel.ToKnots:0} knots, sinking {-flyer?.Climb:0.0}"); yield return snap("1375-out-of-fuel", 0); if (flyer != null) flyFuel = 0.8f; }

            // By night, by the lights.
            Save.minute = 22 * 60; for (int i = 0; i < 6; i++) yield return null; yield return Land(Strips()[1], 1, "1380-night-maple", 900); if (flyCrashed) yield return Recover(); Save.minute = 22 * 60; if (!InPlane) BoardPlane(); yield return Land(Strips()[3], Strips()[3].Easy, "1383-night-beach"); yield return Recover();

            // Eastgate Regional, and the coast at sunset in the Kestrel.
            Save.fieldTier = 2; ApplyField(); FieldTick(); Save.minute = 18 * 60 + 40; for (int i = 0; i < 6; i++) yield return null; You.Place(fieldPark + new Vector3(-6, 0, -6), 0);
            StartFlyJob(2); Note($"charter: in plane {InPlane}, twin {PlaneTwin}, aboard {flyJob?.Aboard.Count}, block {KestrelBlock() ?? "none"}"); yield return snap("1390-kestrel", 1.5f);
            if (InPlane && PlaneTwin)
            {
                FlyView1(true); yield return snap("1391-kestrel-cockpit", 1); FlyView1(false);
                float z0 = RunZ0(2) + 6, c = 0; flyer.Park(new Vector3(Town.FieldRunX, 0, z0), 0); flyCamYaw = 0; flyer.Lever = 1; while (InPlane && !flyCrashed && c < 60 && (flyer.OnGround || flyer.Pos.y < 25)) { c += Mathf.Min(Time.deltaTime, 0.12f); hand.x = 0; hand.y = flyer.OnGround ? (flyer.V > flyer.LiftSpeed * 1.02f ? 0.8f : 0) : 0.8f; yield return null; }
                Note($"kestrel off the ground: {flyer?.Pos.z - z0:0} m, {flyer?.V * FlightModel.ToKnots:0} knots, {c:0} s, crashed {flyCrashed} {flyWhy}"); yield return snap("1392-kestrel-climbing", 0);
                for (int i = 0; flyJob != null && i < flyJob.Stops.Count && InPlane && !flyCrashed; i++) { var s = flyJob.Stops[i]; Put(s.At + new Vector3(-560, 130, -60), 90, 62); yield return Ready(); float k = 0; while (InPlane && !flyCrashed && !s.Done && k < 30) { k += Mathf.Min(Time.deltaTime, 0.12f); Hold(90, 130); yield return null; } Note($"  {s.Name}: seen {s.Done}, mood {flyJob?.Mood:0.00}"); yield return snap($"1393-{i}-coast", 0); }
                int before = Save.money; yield return Land(Strips()[0], 0, "1395-charter", 900); for (int i = 0; i < 20; i++) yield return null; Note($"charter paid {Save.money - before}, job over {flyJob == null}"); yield return snap("1396-guests", 2);
                if (InPlane && !flyCrashed) { LeavePlane(); yield return snap("1397-out", 2); Note($"twin left {twinLeft != null}"); You.Place(You.transform.position + new Vector3(-120, 0, 0), 0); PlaneHomeTick(); Note($"walked off: twin left {twinLeft != null}, own plane {fieldPlane != null && fieldPlane.gameObject.activeSelf} twin {fieldPlane?.GetComponent<Skylark>().Twin}"); }
            }
            if (InPlane) yield return Recover(); flyStick = null; flyWindSet = null; Note("done");
        }

        /// Test tours look at something else than the plane.
        Action flyWatch;
    }
}
