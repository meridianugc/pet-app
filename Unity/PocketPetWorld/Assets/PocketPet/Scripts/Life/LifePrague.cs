using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Prague's moving parts: the clock's show on every hour, Kafka's turning head, the metronome on Letná, the stopwatch in the
    /// mirror maze, and Karel the puppet maker, who has something to carry over the bridge at night. The places are in
    /// CityPrague.cs and CityPragueHills.cs; the lifts and the funicular run in LifeParis.cs.
    public partial class Life
    {
        int orlojHour = -1; float orlojShow = -1; int orlojRung; bool mazeIn; float mazeTime; Avatar karelMan; KarelRun karelRun;
        const int KarelTalks = 2, KarelPay = 11000; const float OrlojLong = 26;
        static Vector3 KarelAt => Prague.W3(-230.5f, 0, -70.2f); static Vector3 KarelStatue => Prague.W3(-191.2f, 0, -70);
        bool KarelNight => Save.minute >= 21 * 60 || Save.minute < 5 * 60; bool KarelOut => Save.minute >= 13 * 60 || Save.minute < 5 * 60;
        static readonly Vector2[] KarelDrops = { new Vector2(-119.6f, -170), new Vector2(-303.4f, -103), new Vector2(60, -160), new Vector2(-50, 22) };

        void WirePrague(Abroad.Land land)
        {
            var karel = SpotThing(land.Root, "karel", "Karel, puppet maker", new Aurelia.DoorSpot { Door = KarelAt, Stand = KarelAt + Vector3.back * 1.4f, Face = 0, Ok = true }, new Vector3(1.2f, 2, 1));
            karel.Add(new Act { Name = "Watch the puppets", Minutes = 15, Main = Need.Social, Gain = 20, Also = new[] { (Need.Fun, 40f) }, Trains = Skill.Creativity, Xp = 12, Anim = "idle", Blocked = s => !KarelOut ? "He's asleep" : null, OnDone = l => l.KarelTalk() });
            karel.Add(new Act { Name = "Carry something for him", Minutes = 1, Anim = "idle", Blocked = s => s.karel < KarelTalks ? "He doesn't know you well enough" : !KarelNight ? "After nine in the evening" : s.karelDay == s.day ? "One a night" : karelRun != null ? "You're on it" : null, OnDone = l => l.KarelStart() });
        }

        void KarelTalk()
        {
            Save.karel++; string line = Save.karel == 1 ? "Every puppet has twelve strings. People have more. You only have to find who holds them." : Save.karel == KarelTalks ? "You come back. Good. Come after nine, when the painters go home. I have a small box that must cross the river." : "The box is always small. What's in it is not.";
            if (karelMan != null) NpcLine(karelMan, line, 6); else Hud.Say(line, Hud.Gold, 5); if (Save.karel == KarelTalks) { Sfx("jingle_skill", 0.6f); Toast("Karel trusts you. He works nights."); }
        }

        void PragueTick()
        {
            var land = Abroad.Here; if (land == null || land.Id != "prague" || !land.Built || land.Root == null) { KarelEnd(); if (karelMan != null) Destroy(karelMan.gameObject); orlojHour = -1; orlojShow = -1; mazeIn = false; return; }
            float dt = Time.deltaTime; var me = InCar ? MePos : You.transform.position; OrlojTick(me, dt); HeadTick(me); if (Prague.Needle != null) Prague.Needle.localRotation = Quaternion.Euler(24 * Mathf.Sin(Time.time * 0.8f), 0, 0); MazeTick(me, dt); KarelTick(land, me, dt);
        }

        // ---------- The clock ----------

        /// Death pulls the rope and turns his glass, two windows open, twelve apostles look out one after the other, a bell counts the hour.
        void OrlojTick(Vector3 me, float dt)
        {
            if (Prague.Sun == null || Prague.Shutters[0] == null) return; float hour = Save.minute / 60f; int now = Mathf.FloorToInt(hour) % 24; Prague.Sun.localRotation = Quaternion.Euler(0, -90, 0) * Quaternion.Euler(0, 0, 180 - hour * 15); Prague.Moon.localRotation = Quaternion.Euler(0, -90, 0) * Quaternion.Euler(0, 0, 180 - hour * 15 + (Save.day % 28) * 360f / 28);
            float far = Flat(me - Prague.ClockAt).magnitude; if (orlojHour < 0) orlojHour = now; if (now != orlojHour) { orlojHour = now; if (far < 160 && orlojShow < 0) { orlojShow = 0; orlojRung = 0; } } if (orlojShow < 0) return;
            orlojShow += dt; float t = orlojShow, open = Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - 2) / 1.2f)) * Mathf.SmoothStep(0, 1, Mathf.Clamp01((OrlojLong - 4 - t) / 1.2f)); for (int i = 0; i < 2; i++) { int e = i == 0 ? -1 : 1; Prague.Shutters[i].position = Prague.WindowAt(e * (1.2f + 1.14f * open), 11.4f, -0.68f); }
            Prague.Death.localRotation = Quaternion.Euler(0, -90, 0) * Quaternion.Euler(0, 0, t < OrlojLong - 3 ? 26 * Mathf.Sin(t * 5) : 0); float loud = Mathf.Clamp01(1 - far / 160); int tolls = (orlojHour + 11) % 12 + 1; if (t < 2 && Mathf.FloorToInt(t * 3) != Mathf.FloorToInt((t - dt) * 3)) Sfx("ui_confirmation_002", 0.16f * loud); if (t > 3 && orlojRung < tolls && t > 3 + orlojRung * 1.5f) { orlojRung++; Sfx("impactBell_heavy_000", 0.7f * loud); }
            for (int i = 0; i < 12; i++) { float u = -2.4f - i * 1.2f + (t - 3) * 0.95f, side = u < 0 ? -1.2f : 1.2f; bool seen = open > 0.8f && Mathf.Abs(u - side) < 0.4f; var a = Prague.Apostles[i]; if (a == null) continue; if (a.gameObject.activeSelf != seen) a.gameObject.SetActive(seen); if (seen) { a.position = Prague.WindowAt(u, 11.42f, -0.7f); a.localRotation = Quaternion.Euler(0, -90 + 20 * Mathf.Sin(t * 2 + i), 0); } }
            if (t < OrlojLong) return; orlojShow = -1; foreach (var a in Prague.Apostles) if (a != null) a.gameObject.SetActive(false); if (far < 40) { bool first = Save.First("orloj"); Save[Need.Fun] += first ? 20 : 4; if (first) Hud.Say("Since 1410. They say the man who built it was blinded so he'd never build another.", Hud.Gold, 5); }
        }

        /// The layers turn one after another, some of them the wrong way, and for a moment it's a face again.
        void HeadTick(Vector3 me)
        {
            if (Prague.Head[0] == null || Flat(me - Prague.HeadAt).magnitude > 150) return; float t = Time.time % 44; for (int i = 0; i < Prague.HeadLayers; i++) { var h = Prague.Head[i]; if (h == null) return; float s = Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - 9 - i * 0.55f) / (12 + i % 3 * 2))), way = i % 4 == 3 ? -360 : 360; h.localRotation = Quaternion.Euler(0, 180 + way * s, 0); }
        }

        // ---------- The maze ----------

        void MazeTick(Vector3 me, float dt)
        {
            if (InCar || Flat(me - Prague.MazeIn).magnitude > 60) { mazeIn = false; return; } float x = me.x - Prague.OX - Prague.MazeX, z = me.z - Prague.OZ - Prague.MazeZ, w = Prague.MazeW * Prague.Cell, d = Prague.MazeD * Prague.Cell; bool inside = x > 0 && x < w && z > 0 && z < d && Mathf.Abs(me.y - Prague.Hill) < 1.5f;
            if (!mazeIn) { if (inside && x < Prague.Cell) { mazeIn = true; mazeTime = 0; Hud.Say("The way out is on the other side. Trust nobody who looks like you.", Hud.Gold, 3); } return; }
            if (inside) { mazeTime += dt; JobButton("stopwatch", null, Save.mazeBest > 0 ? Mathf.Clamp01(mazeTime / Save.mazeBest) : (mazeTime % 60) / 60, Save.mazeBest > 0 && mazeTime > Save.mazeBest ? Hud.Coral : Hud.Gold); return; }
            mazeIn = false; if (x < w - Prague.Cell - 0.3f || z < d) return; int took = Mathf.Max(1, Mathf.RoundToInt(mazeTime)); bool best = Save.mazeBest == 0 || took < Save.mazeBest; if (best) Save.mazeBest = took; Save[Need.Fun] += best ? 22 : 8; Sfx(best ? "jingle_skill" : "ui_confirmation_002", 0.5f); Hud.Say(took + " seconds" + (best ? ". Your best." : ". Your best is " + Save.mazeBest + "."), Hud.Gold, 3.5f);
        }

        // ---------- Karel's box ----------

        class KarelRun { public int Drop, Stage; public Transform Box; public Avatar Hat; public List<Vector3> Trail = new List<Vector3>(); public float Lost, Near, Told; }

        void KarelStart()
        {
            if (karelRun != null || Abroad.Here == null) return; Save.karelDay = Save.day; int drop = (Save.day * 7 + Save.karel) % KarelDrops.Length; var at = Prague.W3(KarelDrops[drop].x, 0, KarelDrops[drop].y); var go = new GameObject("Matchbox"); go.transform.SetParent(Abroad.Here.Root, false); go.transform.position = at; var k = new Kit(); var chalk = Shapes.Mat(Shapes.Hex("#F2F2EE")); foreach (int e in new[] { -1, 1 }) k.Box(chalk, new Vector3(0, 0.05f, 0), new Vector3(0.9f, 0.02f, 0.08f), e * 45, 1, true, true); k.Box(Shapes.Mat(Shapes.Hex("#B5242B")), new Vector3(0, 0.12f, 0), new Vector3(0.34f, 0.1f, 0.22f), 20, 1, true, true); k.Box(Shapes.Mat(Shapes.Hex("#E8C93A")), new Vector3(0, 0.175f, 0), new Vector3(0.26f, 0.015f, 0.15f), 20, 1, true, true); k.Build(go.transform, "Box", false, true);
            karelRun = new KarelRun { Drop = drop, Box = go.transform }; SetWaypoint(at, "Chalk mark"); string line = "Look for a chalk cross. Take the box to the saint with five gold stars. If a man in a hat walks behind you, lose him first."; if (karelMan != null) NpcLine(karelMan, line, 7); else Hud.Say(line, Hud.Gold, 6);
        }

        void KarelEnd() { if (karelRun == null) return; if (karelRun.Box != null) Destroy(karelRun.Box.gameObject); if (karelRun.Hat != null) Destroy(karelRun.Hat.gameObject); karelRun = null; }

        /// Can he see you? Not through a house.
        bool KarelSees(Vector3 a, Vector3 b) { float far = Flat(b - a).magnitude; int n = Mathf.CeilToInt(far / 1.5f); for (int i = 1; i < n; i++) if (!Town.Walkable(Vector3.Lerp(a, b, i / (float)n))) return false; return true; }

        void KarelTick(Abroad.Land land, Vector3 me, float dt)
        {
            float far = Flat(me - KarelAt).magnitude; if (karelMan == null && KarelOut && far < 110) { karelMan = Avatar.Spawn(land.Root, "OldClassy_Male", 1, 4, 2, 6, "Karel"); karelMan.transform.SetPositionAndRotation(KarelAt, Quaternion.Euler(0, 180, 0)); karelMan.Play("idle", false, true); } else if (karelMan != null && (!KarelOut || far > 140)) Destroy(karelMan.gameObject);
            var r = karelRun; if (r == null) return; if (!KarelNight) { Hud.Say("Morning. Karel will find another pair of hands for this one.", Hud.Coral, 3); KarelEnd(); return; }
            if (r.Stage == 0) { if (InCar || Hud.Busy || Flat(me - r.Box.position).magnitude > 2 || me.y > 3) return; JobButton("package", () => { var q = karelRun; if (q == null || q.Stage != 0) return; q.Stage = 1; Destroy(q.Box.gameObject); You.Look.Play("pickup"); Sfx("cloth1", 0.5f); SetWaypoint(KarelStatue, "Saint John"); q.Trail.Add(You.transform.position); }, 0, Hud.Gold); return; }
            if (r.Trail.Count == 0 || Flat(me - r.Trail[r.Trail.Count - 1]).magnitude > 0.7f) r.Trail.Add(me); if (r.Stage == 1 && r.Hat == null && r.Trail.Count > 26) { r.Hat = Avatar.Spawn(land.Root, "Suit_Male", 1, 0, 7, 7, "Man in a hat"); r.Hat.transform.position = r.Trail[0]; var k = new Kit(); var felt = Shapes.Mat(Shapes.Hex("#26282C")); k.Cyl(felt, new Vector3(0, 1.8f, 0), 0.24f, 0.02f, 16); k.Cyl(felt, new Vector3(0, 1.8f, 0), 0.14f, 0.16f, 14, true, 0.5f, 0.12f); k.Build(r.Hat.transform, "Hat", false, true); r.Hat.Play("walk", false, true); Hud.Say("Footsteps. Yours, and one pair more.", Hud.Coral, 3); }
            if (r.Hat != null)
            {
                var h = r.Hat.transform; float gap = Flat(me - h.position).magnitude, pace = gap > 26 ? 4.4f : gap > 11 ? 3 : gap > 7 ? 1.6f : InCar ? 0 : 1.1f; if (r.Trail.Count > 0) { var to = r.Trail[0]; var step = Flat(to - h.position); if (step.magnitude < 0.3f + pace * dt) { if (r.Trail.Count > 1) r.Trail.RemoveAt(0); } else { h.position = Vector3.MoveTowards(h.position, to, pace * dt); h.rotation = Quaternion.Slerp(h.rotation, Quaternion.LookRotation(step), dt * 8); } }
                bool seen = gap < 45 && KarelSees(h.position, me); r.Lost = seen ? Mathf.Max(0, r.Lost - dt * 2) : r.Lost + dt * (gap > 45 ? 3 : 1); r.Near = gap < 2.2f && !InCar ? r.Near + dt : 0; JobButton("detective", null, 1 - Mathf.Clamp01(r.Lost / 8), seen ? Hud.Coral : Hud.Gold); if (r.Near > 2.5f) { Sfx("ui_error_004", 0.5f); Hud.Say("A hand in your pocket. The box is gone, and so is he.", Hud.Coral, 4); KarelEnd(); return; }
                if (r.Lost >= 8) { Destroy(r.Hat.gameObject); r.Hat = null; r.Stage = 2; Sfx("ui_confirmation_002", 0.5f); Hud.Say("He's lost you. Now the bridge.", Hud.Gold, 3); }
            }
            if (InCar || Hud.Busy || Flat(me - KarelStatue).magnitude > 2.4f) return; if (r.Stage == 1) { if (Time.time > r.Told) { r.Told = Time.time + 6; Hud.Say("Not while he's watching.", Hud.Coral, 2); } return; }
            JobButton("package", () => { if (karelRun == null) return; KarelEnd(); int pay = Fence(KarelPay); Save.dirty += pay; Save[Need.Fun] += 10; Sfx("cash_rustle", 0.7f); You.Look.Play("pickup"); Toast("The box fits behind the plate that brings good luck. An envelope was there already: $" + pay.ToString("N0") + " in dirty cash."); }, 0, Hud.Gold);
        }

        // ---------- The tour ----------

        IEnumerator PragueShots(Func<string, Vector3, Vector3, float, float, IEnumerator> look, Action<string, bool> test, Func<string, float, IEnumerator> snap)
        {
            Vector3 W(float x, float y, float z) => Prague.W3(x, y, z); yield return look("cathedral-inside", W(-664, Prague.Fort + 1.7f, 60), W(-600, Prague.Fort + 9, 60), 84, 12); yield return look("library", W(-95, 1.7f, -146), W(-95, 5, -120), 84, 12); yield return look("bones", W(448, 1.7f, 474), W(460, 4.6f, 474), 84, 12); yield return look("bridge-night", W(-236, 1.7f, -74), W(-140, 12, -71), 66, 22); yield return look("castle-night", W(-164, 1.7f, -74.6f), W(-560, 80, 40), 50, 22); yield return look("square-night", W(20, 1.7f, -20), W(66, 26, 14), 78, 21);
            IEnumerator Play(float seconds) { for (float t = 0; t < seconds; t += Time.deltaTime) yield return null; } IEnumerator Until(Func<bool> done, float limit) { for (float t = 0; t < limit && !done(); t += Time.deltaTime) yield return null; } IEnumerator Stand(Vector3 p, float yaw) { You.ResetAll(); Rooftops.On = null; Rooftops.Aloft = false; You.Place(p, yaw); upLast = p; Rig.Yaw = yaw; Rig.Snap(); Abroad.Stream(p, true); yield return Play(0.6f); }
            Hud.Root.gameObject.SetActive(true); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Cam.fieldOfView = 60; SetSpeed(1); Save.minute = 11 * 60 + 58; yield return Stand(W(-2, 0, -30), -90); yield return Until(() => orlojShow > 6, 60); test("the clock's show starts on the hour", orlojShow > 0); bool saw = false; yield return Until(() => { foreach (var a in Prague.Apostles) saw |= a != null && a.gameObject.activeSelf; return saw; }, 8); test("apostles at the windows", saw); yield return snap("2320-the-clock", 0.1f); yield return Until(() => orlojShow < 0, 40); test("and stops", orlojShow < 0);
            yield return Stand(W(-95, 0, -196), 0); yield return Play(14); yield return snap("2321-kafka", 0.1f);
            // Through the maze the slow way: a hand on the wall, by the cells that are open.
            Save.mazeBest = 0; yield return Stand(Prague.MazeIn, 180); { Vector3 C(int i, int j) => W(Prague.MazeX + (i + 0.5f) * Prague.Cell, Prague.Hill, Prague.MazeZ + (j + 0.5f) * Prague.Cell); var from = new Dictionary<Vector2Int, Vector2Int>(); var q = new Queue<Vector2Int>(); var a = new Vector2Int(0, Prague.MazeD - 1); var goal = new Vector2Int(Prague.MazeW - 1, Prague.MazeD - 1); from[a] = a; q.Enqueue(a); while (q.Count > 0) { var c = q.Dequeue(); foreach (var v in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right }) { var n = c + v; if (n.x < 0 || n.y < 0 || n.x >= Prague.MazeW || n.y >= Prague.MazeD || from.ContainsKey(n) || !Town.Walkable((C(c.x, c.y) + C(n.x, n.y)) / 2)) continue; from[n] = c; q.Enqueue(n); } } test("the maze has a way through", from.ContainsKey(goal)); if (from.ContainsKey(goal)) { var way = new List<Vector2Int>(); for (var c = goal; c != a; c = from[c]) way.Add(c); way.Add(a); way.Reverse(); for (int i = 0; i < way.Count; i++) { var to = C(way[i].x, way[i].y); while (Flat(to - You.transform.position).magnitude > 0.1f) { var p = Vector3.MoveTowards(You.transform.position, to, 4 * Time.deltaTime); p.y = to.y; You.transform.position = upLast = p; yield return null; } if (i == way.Count / 2) yield return snap("2322-the-maze", 0.05f); } while (Flat(Prague.MazeOut - You.transform.position).magnitude > 0.1f) { You.transform.position = upLast = Vector3.MoveTowards(You.transform.position, Prague.MazeOut, 4 * Time.deltaTime); yield return null; } yield return Play(0.3f); test($"out of the maze in {Save.mazeBest} s", Save.mazeBest > 0); } }
            Save.karel = KarelTalks; Save.karelDay = -1; Save.minute = 22 * 60; yield return Stand(W(-230, 0, -72.6f), 0); test("Karel is on the bridge", karelMan != null); yield return snap("2323-karel", 0.2f); int cash = Save.dirty; KarelStart(); test("a box to fetch", karelRun != null); if (karelRun == null) yield break; foreach (var d in KarelDrops) test($"chalk mark at {d.x:0}, {d.y:0} can be reached", Town.Walkable(W(d.x, 0, d.y))); test("the saint can be reached", Town.Walkable(KarelStatue)); var box = karelRun.Box.position; yield return Stand(box, 0); karelRun.Stage = 1; Destroy(karelRun.Box.gameObject); for (int i = 0; i < 40; i++) karelRun.Trail.Add(box + new Vector3(0, 0, 0.01f * i)); yield return Until(() => karelRun == null || karelRun.Hat != null, 5); test("the man in a hat comes", karelRun != null && karelRun.Hat != null); if (karelRun == null) yield break; yield return Stand(W(-60, 0, 71), 0); yield return Until(() => karelRun == null || karelRun.Stage == 2, 30); test("and loses you", karelRun != null && karelRun.Stage == 2); yield return Stand(KarelStatue, 0); yield return snap("2324-the-saint", 0.3f); KarelEnd(); Save.dirty = cash; You.ResetAll();
        }
    }
}
