using System;
using System.Collections.Generic;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "suit" (shots 2400-2449): puts the Saltfire on in the manor's court and flies it by the same hands a
    /// thumb would move. Lift-off, hover, flat out over the city, the helmet, landing on a roof, hitting a tower,
    /// overheating and gliding, a slam, the practice targets, floating on the sea, and stepping out again.
    /// suit-report.txt has PASS or FAIL for each part, what there was to draw, and the memory.
    public partial class Life
    {
        IEnumerator SuitShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int failed = 0; void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "suit-report.txt"), log.ToString()); }
            void Check(string what, bool ok, string got = "") { if (!ok) failed++; Note((ok ? "PASS " : "FAIL ") + what + (got == "" ? "" : ": " + got)); }
            using var draws = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count"); using var tris = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Triangles Count");
            string Mem() => PerfLog.UsedGb.ToString("0.00") + " GB, " + PerfLog.Split(); string Drawn() => $"draws {draws.LastValue}, triangles {tris.LastValue / 1000}k";
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); SetSpeed(1); Save.wanted = 0; Save.heat = 0; Save.day = 23; Save.minute = 10 * 60 + 30; Rig.Bounds = Town.CamBounds;

            Save.beachHomes[ManorHome] = 0; Lab.Yours = false; FindSuitHome(); Note($"stands at {suitHome} facing {suitHomeYaw:0}, blocked {Manor.Blocked(new Vector2(suitHome.x, suitHome.z))}"); var spot = suitHome + Quaternion.Euler(0, suitHomeYaw, 0) * Vector3.forward * 5; You.Place(new Vector3(spot.x, 0, spot.z), suitHomeYaw + 180); Rig.FollowTarget = You.transform; Rig.Snap();
            for (int i = 0; i < 40; i++) yield return null; Check("it's there", suit != null && suitThing != null); if (suit == null) yield break; suitHands = null;
            yield return snap("2400-in-the-court", 2);
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = suit.transform.position + Vector3.up * 1.1f; Rig.Yaw = suitHomeYaw + 150; Rig.Pitch = 6; Rig.Distance = 4.2f; Rig.Snap(); yield return snap("2401-close", 1.5f); Rig.Yaw = suitHomeYaw + 330; Rig.Snap(); yield return snap("2402-the-back", 1);
            Note("on foot: " + Mem()); float t0 = Time.realtimeSinceStartup; suitThing.Acts[0].OnDone(this); Note($"putting it on took {(Time.realtimeSinceStartup - t0) * 1000:0} ms"); Check("wearing it", suitOn && InPlane); if (!suitOn) yield break;

            var hand = new SuitFlight.Hands { Yaw = suitYaw }; suitHands = () => hand; float wait = Time.realtimeSinceStartup; while ((!Beyond.Built || !flyAir.Ready) && Time.realtimeSinceStartup - wait < 260) yield return null; Note($"land and air map ready after {Time.realtimeSinceStartup - wait:0} s, deck pictures work {GunProbe.Works}");
            // Flies for this many seconds of the game's own time: this machine draws slowly, so several steps to a picture.
            IEnumerator Go(float seconds, Func<bool> until = null) { while (seconds > 0 && suitOn) { for (int i = 0; i < 3 && seconds > 0 && suitOn; i++) { SuitTick(); seconds -= Mathf.Min(Time.deltaTime, 0.12f); if (until != null && until()) yield break; } yield return null; } }
            void Put(Vector3 at, float yaw, float speed, float pitch = 0) { suitFly.Heat = 0.2f; suitFly.Stagger = 0; suitFly.Throw(at, Quaternion.Euler(-pitch, yaw, 0) * Vector3.forward * speed); hand = new SuitFlight.Hands { Yaw = yaw, Pitch = pitch, Rim = speed > 20, Stick = new Vector2(0, speed > 20 ? 1 : 0) }; suitCamYaw = yaw; suitCamHigh = at.y; suitCrack = 0; flyShake = 0; flyAir.Follow(at, suitFly.Vel); }
            IEnumerator Ready(Vector3 at) { float until = Time.realtimeSinceStartup + 45; for (int i = 0; i < 4; i++) yield return null; while (!flyAir.Ready && Time.realtimeSinceStartup < until) { suitFly.Pos = at; yield return null; } }
            string Where() => $"{suitFly.Now} at {suitFly.Pos}, {suitFly.Speed * SuitFlight.ToMph:0} mph, heat {suitFly.Heat:0.00}, ground {flyGround:0.0}";

            yield return Go(1); yield return snap("2403-standing", 0.5f); SuitView(true); yield return snap("2404-helmet-standing", 0.5f); SuitView(false);
            float y0 = suitFly.Pos.y; hand.Stick = new Vector2(0, 0.6f); yield return Go(1.2f); yield return snap("2405-walking", 0); hand.Stick = Vector2.zero; Check("walks on the court", suitFly.Now == SuitFlight.Way.Stand && Mathf.Abs(suitFly.Pos.y - y0) < 0.4f, Where());
            hand.Up = true; yield return Go(1.0f); yield return snap("2406-lift-off", 0); yield return Go(1.4f); hand.Up = false; Check("lifts off", suitFly.Now == SuitFlight.Way.Hover && suitFly.Pos.y > y0 + 12, Where()); yield return Go(1.2f); yield return snap("2407-hover", 0);
            hand.Rim = true; hand.Stick = Vector2.up; hand.Yaw = 60; yield return Go(1.0f); yield return snap("2408-off-it-goes", 0); yield return Go(6); Check("cruises near 200 mph", suitFly.Now == SuitFlight.Way.Cruise && suitFly.Speed > 80, Where()); yield return snap("2409-cruise", 0);

            // The city, from outside and from the helmet.
            IEnumerator Over(string name, Vector3 at, float yaw, bool inside, float pitch = 0, float bank = 0)
            {
                Put(at, yaw, 80, pitch); SuitView(inside); yield return Ready(at); Put(at, yaw, 80, pitch); for (float s = 0; s < 0.8f; s += 0.2f) { hand.Yaw = yaw + bank * s; yield return Go(0.2f); }
                yield return snap(name, 0); Note($"{name}: {Where()}, {Drawn()}, {flyRoom:0} m clear");
            }
            { Put(new Vector3(560, 150, -430), 330, 80); float until = Time.realtimeSinceStartup + 420; int w = 0; while (!ShapeShelf.FarReady && Time.realtimeSinceStartup < until) { suitFly.Pos = new Vector3(560, 150, -430); if (++w % 60 == 0) yield return snap("2410-joining", 0); else yield return null; } Note("far view ready " + ShapeShelf.FarReady + ", over the city " + Mem()); }
            yield return Over("2410-city", new Vector3(560, 120, -430), 330, false); yield return Over("2411-city-helmet", new Vector3(520, 95, -470), 335, true); yield return Over("2412-turning", new Vector3(700, 100, 60), 270, false, 0, 110); yield return Over("2413-diving", new Vector3(500, 260, -420), 350, false, -45); yield return Over("2414-coast-low", new Vector3(-60, 9, -760), 88, false); yield return Over("2415-mountains-helmet", new Vector3(-700, 230, 100), 280, true);
            // Four fast rounds over the whole town and out past Silver Bay: what memory does while everything streams by.
            {
                var way = new[] { new Vector3(560, 0, -430), new Vector3(760, 0, 300), new Vector3(1500, 0, 200), new Vector3(2850, 0, 550), new Vector3(1500, 0, -300), new Vector3(300, 0, -600), new Vector3(-600, 0, -500), new Vector3(-700, 0, 200), new Vector3(0, 0, 300) };
                var begin = new Vector3(0, 130, -400); SuitView(true); Put(begin, 90, 85); yield return Ready(begin); Put(begin, 90, 85); float first = PerfLog.UsedGb, most = first; var mean = new List<float>(); Note("fast rounds begin " + Mem());
                for (int round = 1; round <= 4 && suitOn; round++)
                {
                    float sum = 0; int seen = 0;
                    foreach (var w in way)
                    {
                        float sim = 0; while (sim < 40 && suitOn && Flat(w - suitFly.Pos).magnitude > 130) { suitFly.Heat = 0.3f; suitCrack = 0; hand.Rim = true; hand.Stick = Vector2.up; hand.Yaw = Quaternion.LookRotation(Flat(w - suitFly.Pos)).eulerAngles.y; hand.Pitch = Mathf.Clamp((150 - suitFly.Pos.y) * 0.4f, -15, 25); SuitTick(); sim += Mathf.Min(Time.deltaTime, 0.12f); float gb = PerfLog.UsedGb; sum += gb; seen++; most = Mathf.Max(most, gb); yield return null; }
                        Note($"  round {round} at {suitFly.Pos:0}{(sim >= 40 ? " (never got there)" : "")}: {suitFly.Speed * SuitFlight.ToMph:0} mph, {Mem()}, {Drawn()}");
                    }
                    mean.Add(sum / Mathf.Max(seen, 1)); Note($"  round {round}: {mean[round - 1]:0.000} GB on average"); yield return snap("2410-rounds", 0);
                }
                Check("memory levels off, round after round", mean.Count == 4 && mean[3] - mean[1] < 0.05f, $"{first:0.00} GB at first, {string.Join(", ", mean.ConvertAll(m => m.ToString("0.000")))} on average, {most:0.00} at most"); SuitView(false);
            }
            // The same picture with all four slices of shadow, to lay beside it: nothing may look different.
            FourSlices = true; yield return Over("2418-city-four-slices", new Vector3(560, 120, -430), 330, false); yield return Over("2419-helmet-four-slices", new Vector3(520, 95, -470), 335, true); FourSlices = false;
            float minute = Save.minute; Save.minute = 22 * 60; yield return Over("2416-night", new Vector3(560, 110, -430), 330, false); suitFly.Heat = 0.8f; SuitView(true); yield return Go(0.4f); yield return snap("2417-night-helmet-hot", 0); Save.minute = minute; SuitView(false);

            // Down onto a roof.
            (Rect r, float top) roof = default; foreach (var (r, top) in Town.Roofs) if (top > 18 && top < 60 && r.width > 16 && r.height > 16 && r.center.y > -640 && Mathf.Abs(r.center.x - 560) + Mathf.Abs(r.center.y + 200) < 600 && top > roof.top) roof = (r, top);
            {
                var at = new Vector3(roof.r.center.x + 3, roof.top + 26, roof.r.center.y + 3); Put(at, 20, 0); yield return Ready(at); Put(at, 20, 0); hand.Down = true; float sim = 0; while (suitFly.Now != SuitFlight.Way.Stand && sim < 12) { SuitTick(); sim += Mathf.Min(Time.deltaTime, 0.12f); yield return null; }
                hand.Down = false; Check("lands on a roof", suitFly.Now == SuitFlight.Way.Stand && suitOnDeck && suitFly.Pos.y > 10, Where() + $", roof filed at {roof.top:0.0}, deck known {suitDeck.Knows(suitFly.Pos)}, {sim:0.0} s"); for (int i = 0; i < 6; i++) yield return null; yield return snap("2420-on-the-roof", 0.5f);
                float up = suitFly.Pos.y; hand.Stick = Vector2.up * 0.7f; yield return Go(1); hand.Stick = Vector2.zero; Check("walks about up there", Mathf.Abs(suitFly.Pos.y - up) < 3, Where()); Check("no getting out on a roof", !SuitDoorOk());
                hand.Rim = true; hand.Stick = Vector2.up; yield return Go(5, () => suitFly.Now != SuitFlight.Way.Stand); Note("off the edge or at a wall: " + Where()); hand.Rim = false; hand.Stick = Vector2.zero; yield return Go(1.5f); yield return snap("2421-off-the-edge", 0); if (suitFly.Now == SuitFlight.Way.Hover) Check("the jets catch you", suitFly.Pos.y > up - 14, Where());
            }
            // Into the tallest thing in town.
            {
                (Rect r, float top) tall = default; foreach (var (r, top) in Town.Roofs) if (top > tall.top) tall = (r, top); var at = new Vector3(tall.r.center.x, tall.top * 0.6f, tall.r.yMin - 90); Put(at, 0, 80); yield return Ready(at); Put(at, 0, 80); SuitView(true); float crack = 0, sim = 0; while (sim < 4 && crack < 0.05f) { SuitTick(); crack = suitCrack; sim += Mathf.Min(Time.deltaTime, 0.12f); if (((int)(sim * 10) & 3) == 0) yield return null; }
                Check("a wall throws you back", crack > 0.05f && suitFly.Pos.z < tall.r.yMin + 1 && !flyAir.Hit(suitFly.Pos + Vector3.up), Where() + $", wall at {tall.r.yMin:0}, crack {crack:0.00}"); yield return snap("2422-cracked", 0); hand.Rim = false; hand.Stick = Vector2.zero; yield return Go(1.2f); SuitView(false); yield return snap("2423-at-the-wall", 0);
                // Slowly, straight at it: it stops you and you don't sink in.
                hand.Stick = Vector2.up * 0.7f; yield return Go(6); Check("no way in at a walking pace", suitFly.Pos.z < tall.r.yMin + 1.5f, Where()); hand.Stick = Vector2.zero;
            }
            // Too hot: the jets lock, the wings carry you, and it comes back.
            {
                var at = new Vector3(300, 420, -1000); Put(at, 90, 85); suitFly.Heat = 0; float sim = 0; while (!suitFly.Locked && sim < 90) { for (int i = 0; i < 4 && !suitFly.Locked; i++) { if (suitFly.Pos.x > 1200) hand.Yaw = 270; if (suitFly.Pos.x < -300) hand.Yaw = 90; SuitTick(); sim += Mathf.Min(Time.deltaTime, 0.12f); } yield return null; }
                Check("flat out it overheats in 15 to 45 s", suitFly.Locked && sim > 15 && sim < 45, $"{sim:0} s"); hand.Rim = false; hand.Stick = Vector2.zero; float high = suitFly.Pos.y; yield return Go(1.4f); yield return snap("2424-gliding", 0); sim = 1.4f; while (suitFly.Locked && sim < 20) { SuitTick(); sim += Mathf.Min(Time.deltaTime, 0.12f); yield return null; }
                Check("the jets come back", !suitFly.Locked && sim < 9, $"after {sim:0.0} s, {high - suitFly.Pos.y:0} m lower");
            }
            // Straight down on Main Street.
            {
                var at = new Vector3(0, 150, -20); Rect house = default; float near = 1e9f;
                foreach (var r in Town.Roads) { var c = r.Area.center; if (r.Area.width < 10 || r.Area.height < 60 || c.y < -500 || c.x < 200 || PocketPet.Town.GroundY(c.x, c.y, 90) > 0.3f || PocketPet.Town.GroundY(c.x, c.y + 8, 90) > 0.3f) continue; foreach (var (q, top) in Town.Roofs) { float d = (q.center - c).magnitude; if (top > 6 && d > 18 && d < near) { near = d; house = q; at = new Vector3(c.x, 150, c.y); } } }
                Put(at, 0, 60, -78); yield return Ready(at); Put(at, 0, 60, -78); hand.Down = true; float sim = 0; while (suitFly.Now != SuitFlight.Way.Stand && sim < 8) { SuitTick(); sim += Mathf.Min(Time.deltaTime, 0.12f); if (((int)(sim * 8) & 1) == 0) yield return null; }
                hand.Down = false; hand.Rim = false; hand.Stick = Vector2.zero; Check("a dive ends in a slam", suitFly.Now == SuitFlight.Way.Stand && suitFly.Sink > 14, Where() + $", came in at {suitFly.Sink:0} m/s"); Time.timeScale = 0.05f; yield return snap("2425-slam", 0); Time.timeScale = 1; hand.Pitch = 0; yield return Go(2.5f);
                hand.Stick = Vector2.up; hand.Yaw = Quaternion.LookRotation(new Vector3(house.center.x - suitFly.Pos.x, 0, house.center.y - suitFly.Pos.z)).eulerAngles.y; hand.Rim = true; yield return Go(6); Check("walls stop you on foot", suitFly.Now == SuitFlight.Way.Stand && !house.Contains(new Vector2(suitFly.Pos.x, suitFly.Pos.z)), Where() + ", building at " + house); hand.Rim = false; hand.Stick = Vector2.zero; yield return snap("2426-street", 0.5f);
            }
            // The practice targets: mark them, let go.
            {
                var from = new Vector3(-150, 60, -860); Put(from, 180, 0); yield return Ready(from); Put(from, 180, 0); hand.Pitch = -8; yield return Go(0.6f); splinters = SplinterMost; PressSplinters(true); for (float a = -34; a <= 34; a += 1.5f) { hand.Yaw = 180 + a; hand.Pitch = -9 + 7 * Mathf.Sin(a * 0.5f); yield return Go(0.12f); }
                int got = locked.Count; Check("suitGoals targets", got >= 6, got + " of 9"); hand.Yaw = 180; hand.Pitch = -6; yield return Go(0.3f); yield return snap("2430-marked", 0); PressSplinters(false); for (int i = 0; i < 4; i++) yield return null; Time.timeScale = 0.05f; yield return snap("2431-splinters", 0); Time.timeScale = 1; int left = 9; float sim = 0, first = -1; Note("  Splinters in the air " + darts.FindAll(q => q.On).Count); while (sim < 9 && left > 9 - got) { sim += Mathf.Min(Time.deltaTime, 0.12f); left = suitGoals.FindAll(m => m.Raft && m.Alive).Count; if (left < 9 && first < 0) { first = sim; Time.timeScale = 0.05f; yield return null; yield return snap("2432-first-hit", 0); Time.timeScale = 1; } yield return null; }
                Check("every Splinter finds its target", 9 - left == got, $"{9 - left} hit of {got} marked, {sim:0.0} s"); yield return snap("2433-hits", 0); Note("  " + Drawn() + ", " + Mem());
                SuitView(true); splinters = SplinterMost; foreach (var m in suitGoals) m.Back = 0; yield return Go(0.4f); PressSplinters(true); hand.Yaw = 195; yield return Go(0.7f); yield return snap("2434-helmet-marking", 0); PressSplinters(false); for (int i = 0; i < 4; i++) yield return null; yield return snap("2435-helmet-splinters", 0); SuitView(false); yield return Go(4);
            }
            // The sea holds you up.
            { var at = new Vector3(-150, 14, -900); Put(at, 180, 0); hand.Down = true; yield return Go(4); hand.Down = false; Check("doesn't sink", suitFly.Pos.y > PocketPet.Town.OceanY && suitFly.Pos.y < 4, Where()); yield return snap("2436-over-the-water", 0); Put(new Vector3(-250, 4, -900), 90, 85, 0); yield return Go(1.2f); yield return snap("2437-skimming", 0); Note("skimming: " + Where()); }
            // At the manor's glass, flat out, and at the cliff under it.
            { var at = new Vector3(-300, 14, -743); Put(at, 90, 85); yield return Ready(at); Put(at, 90, 85); suitCrack = 0; float sim = 0; while (sim < 4 && suitCrack < 0.05f) { SuitTick(); sim += Mathf.Min(Time.deltaTime, 0.12f); yield return null; } Check("the manor's glass stops you", suitCrack > 0.05f && !Manor.Indoors(suitFly.Pos), Where()); hand.Rim = false; hand.Stick = Vector2.zero; yield return Go(1); yield return snap("2438-at-the-manor", 0); }
            { var at = new Vector3(-146, 4, -900); Put(at, 0, 85); yield return Ready(at); Put(at, 0, 85); suitCrack = 0; float sim = 0; while (sim < 4 && suitCrack < 0.05f) { SuitTick(); sim += Mathf.Min(Time.deltaTime, 0.12f); yield return null; } Check("the cliff stops you", suitCrack > 0.05f && suitFly.Pos.y < 11, Where()); }
            // Round the map's edge.
            { var at = new Vector3(Town.World.xMax + 500, 200, 300); Put(at, 90, 85); for (float s = 0; s < 12; s += Mathf.Min(Time.deltaTime, 0.12f)) { hand.Yaw = suitYaw; SuitTick(); hand.Yaw = suitYaw; SuitTick(); hand.Yaw = suitYaw; yield return null; } Check("comes round at the edge", suitFly.Pos.x < Town.World.xMax + 1300, Where()); }

            // Home, and out of it.
            { var at = new Vector3(suitHome.x, suitHome.y + 14, suitHome.z); Put(at, suitHomeYaw, 0); yield return Ready(at); Put(at, suitHomeYaw, 0); hand.Down = true; float sim = 0; while (suitFly.Now != SuitFlight.Way.Stand && sim < 12) { SuitTick(); sim += Mathf.Min(Time.deltaTime, 0.12f); yield return null; } hand.Down = false; yield return Go(1.2f); Check("lands in the court", suitFly.Now == SuitFlight.Way.Stand && Mathf.Abs(suitFly.Pos.y - suitHome.y) < 0.5f, Where()); Check("can get out here", SuitDoorOk()); }
            LeaveSuit(); Check("out of it", !suitOn && !InPlane && You.gameObject.activeSelf && suit != null, $"you at {You.transform.position}, suit at {suit?.transform.position}, view {Rig.Cam.farClipPlane:0}"); yield return snap("2440-out", 2); suitHands = null; Note("back on foot: " + Mem());
            // Put on and off a few times, then walk away: nothing may stay behind.
            for (int i = 0; i < 3 && suitThing != null; i++) { WearSuit(); for (int k = 0; k < 6; k++) yield return null; LeaveSuit(); for (int k = 0; k < 4; k++) yield return null; } Note("after three more times: " + Mem());
            var away = suitHome + new Vector3(0, 0, 160); You.Place(new Vector3(away.x, 0, away.z), 0); Rig.Snap(); float gone = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - gone < 45) yield return null; { var op = Resources.UnloadUnusedAssets(); while (!op.isDone) yield return null; GC.Collect(); yield return null; }
            Check("it's put away when you leave", suit == null && !Beyond.Built); Note("walked away: " + Mem()); Note(Inventory.Take()); Note(failed == 0 ? "ALL PASS" : failed + " FAILED");
        }
    }
}
