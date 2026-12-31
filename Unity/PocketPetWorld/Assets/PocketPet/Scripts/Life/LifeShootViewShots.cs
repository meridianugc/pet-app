using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "shootview" (2660-2679): the shoot house, turning all the way round in the middle of every room, in its corners and
    /// in its doorways. The view may never be on the far side of a wall, and every target has to be in it. "eyesshootview" is the
    /// same through your eyes. The first one also drives the truck out of the ambush from everywhere. Report: shootview-report.txt.
    public partial class Life
    {
        IEnumerator ShootViewShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "shootview-report.txt"), log.ToString()); }
            void Check(string what, bool ok, string more = "") { if (!ok) bad++; Note((ok ? "PASS  " : "FAIL  ") + what + (more == "" ? "" : "  (" + more + ")")); }
            var errors = new List<string>(); Application.LogCallback hook = (msg, stack, type) => { if ((type == LogType.Exception || type == LogType.Error) && errors.Count < 30) errors.Add(type + ": " + msg + "\n" + stack); }; Application.logMessageReceived += hook;
            Time.captureDeltaTime = 1 / 30f; bool eyes = OnlyShots.StartsWith("eyes"); string pre = eyes ? "e" : "";
            IEnumerator Play(float seconds) { for (float t = 0; t < seconds; t += Time.deltaTime) yield return null; }
            IEnumerator Still(string name) { bool on = Rig.Cam.enabled; Rig.Cam.enabled = true; yield return null; yield return null; Time.timeScale = 0; yield return snap(pre + name, 0.3f); Time.timeScale = 1; Rig.Cam.enabled = on; }
            // Its own look at the walls, spot by spot along the line, so it can't share a mistake with the camera.
            bool Through(Vector3 a, Vector3 b) { for (int i = 1; i < 120; i++) { var p = Vector3.Lerp(a, b, i / 120f); var q = new Vector2(p.x, p.z); foreach (var r in FightMap.Exact) if (r.Contains(q)) return true; } return false; }
            bool Outside(Vector3 p) { float x = p.x - karsa.O.x, z = p.z - karsa.O.z; return x < 44 || x > 72 || z < 40 || z > 68; }

            Hud.CloseModal(); if (InCar) ExitCar(); You.ResetAll(); SetSpeed(1); Save.day = 10; Save.minute = 14 * 60; Save.money = 90000; Save.wanted = 0; Save.lakeDay = 2; Save.lakeScores = new int[9]; Save.lakeScores[0] = Save.lakeScores[1] = 80; Save.dayRate = 0; Save.role = Save.role2 = -1; Save.vetTier = 0; if (CameraRig.FirstPerson != eyes) SwitchView();
            You.Place(new Vector3(-26, 0, -60.2f), 90); yield return Play(1); UnityEngine.Random.InitState(7); GoToLake(2);
            for (float t = 0; t < 30 && (contractBusy || !lakeOn || lakeDay != 2); t += Time.deltaTime) yield return null; yield return Play(1); Check("at the shoot house", lakeOn && lakeDay == 2 && pops.Count > 5); if (!lakeOn || pops.Count == 0) { Finish(); yield break; }

            var spots = new List<(string n, float x, float z)>();
            for (int i = 0; i < HouseRooms.Length; i++) { var r = HouseRooms[i]; string n = "room " + (i + 1); spots.Add((n + " middle", r.center.x, r.center.y)); foreach (var (cx, cz) in new[] { (0, 0), (1, 0), (0, 1), (1, 1) }) spots.Add((n + " corner", cx == 0 ? r.xMin + 0.45f : r.xMax - 0.45f, cz == 0 ? r.yMin + 0.45f : r.yMax - 0.45f)); spots.Add((n + " wall", r.center.x, r.yMin + 0.4f)); }
            foreach (var (x, z) in new[] { (50.5f, 40f), (47.5f, 50f), (66.5f, 50f), (58.5f, 59f), (69.5f, 59f), (58f, 45.5f), (54f, 54.5f), (64f, 63.5f) }) spots.Add(("doorway", x, z));
            Rig.Cam.enabled = false; int looks = 0, jamb = 0, through = 0, outside = 0, close = 0; float jump = 0, back = 0;
            foreach (var (n, x, z) in spots)
            {
                if (!karsa.Grid.Stand(K(x, z), 0.2f)) { Note("INFO  something stands at " + n + " " + x + ", " + z); continue; }
                int t0 = through, o0 = outside; You.Place(K(x, z), 0); Rig.ShoulderFrom(0); Rig.Snap(); yield return null; var was = Rig.Cam.transform.position;
                foreach (float pitch in new[] { 0f, 24f, -16f })
                    for (int a = 0; a <= 360; a += 9)
                    {
                        Rig.Yaw = a; Rig.ShoulderPitch = pitch; yield return null; yield return new WaitForEndOfFrame(); var me = You.transform.position; var c = Rig.Cam.transform.position; looks++; back += Flat(c - me).magnitude;
                        if (Through(new Vector3(me.x, 0, me.z), new Vector3(c.x, 0, c.z)) && n == "doorway") jamb++; else if (Through(new Vector3(me.x, 0, me.z), new Vector3(c.x, 0, c.z))) { if (through < 12) Note("INFO  through a wall: " + n + ", turned " + a + ", you " + (me - karsa.O).ToString("0.00") + ", view " + (c - karsa.O).ToString("0.00")); through++; }
                        if (n != "doorway" && Outside(c)) outside++; if (c.y > 3) close++; jump = Mathf.Max(jump, (c - was).magnitude); was = c;
                    }
                if (through > t0 || outside > o0) Note("INFO  " + n + " " + x + ", " + z + ": " + (through - t0) + " through, " + (outside - o0) + " outside");
            }
            Check("the view never goes through a wall", through == 0, through + " of " + looks + ", past a door post " + jamb); Check("door posts are seldom in the way", jamb < 8); Check("the view never leaves the house", outside == 0, outside + " of " + looks); Check("the view stays under the walkway", close == 0, close + "");
            Note("INFO  biggest step in one frame " + jump.ToString("0.00") + " m, on average " + (back / Mathf.Max(1, looks)).ToString("0.00") + " m behind you");

            // Every target, from the middle of its room.
            int seen = 0, hid = 0, pics = 0;
            for (int i = 0; i < HouseRooms.Length; i++)
            {
                var m = HouseRooms[i].center; var at = K(m.x, m.y); for (float r = 0.3f; !karsa.Grid.Stand(at, 0.3f) && r < 2; r += 0.3f) at = K(m.x + r, m.y); You.Place(at, 0); Rig.ShoulderFrom(0); Rig.Snap(); yield return Play(1.2f);
                foreach (var p in pops.Where(q => q.Room == i && !q.Done).ToList())
                {
                    for (int f = 0; f < 14; f++) { var aim = p.Board.TransformPoint(new Vector3(0, 1.2f, 0)) - Rig.Cam.transform.position; Rig.Yaw = Quaternion.LookRotation(aim).eulerAngles.y; Rig.ShoulderPitch = Mathf.Clamp(-Mathf.Asin(aim.normalized.y) * Mathf.Rad2Deg, -20, 20); yield return null; }
                    yield return new WaitForEndOfFrame(); var head = p.Board.TransformPoint(new Vector3(0, 1.3f, 0)); var v = Rig.Cam.WorldToViewportPoint(head); var c = Rig.Cam.transform.position; bool ok = v.z > 0 && v.x > 0.1f && v.x < 0.9f && v.y > 0.1f && v.y < 0.95f && !Through(new Vector3(c.x, 0, c.z), new Vector3(head.x, 0, head.z));
                    if (ok) seen++; else { hid++; Note("INFO  target hidden in room " + (i + 1) + " at " + (p.At - karsa.O).ToString("0.0") + ", in view at " + v.ToString("0.00")); }
                    if (pics <= i) { pics = i + 1; yield return Still("2660-room-" + (i + 1)); }
                }
            }
            Check("every target can be seen", hid == 0 && seen > 5, seen + " seen, " + hid + " hidden");
            // The tightest it gets: your back in a corner, along a wall, and just through a door.
            foreach (var (n, x, z, yaw) in new[] { ("2670-corner", 44.45f, 50.5f, 45f), ("2671-along-a-wall", 60f, 40.45f, 90f), ("2672-just-inside", 50.5f, 40.6f, 0f), ("2673-in-a-doorway", 58.5f, 59f, 0f), ("2674-facing-a-wall", 60f, 49.6f, 0f), ("2675-back-to-a-wall", 62f, 50.45f, 0f) })
            { You.Place(K(x, z), yaw); Rig.ShoulderFrom(yaw); Rig.ShoulderPitch = 4; Rig.Snap(); yield return Play(0.5f); yield return Still(n); }
            if (eyes) { Finish(); yield break; }

            // The truck, out of the ambush: from every place and heading it may end up in, holding the stick toward the cross road.
            LakeGo(3); for (float t = 0; t < 30 && (contractBusy || lakeDay != 3 || truck == null); t += Time.deltaTime) yield return null; yield return Play(1); if (truck == null) { Check("the truck is there", false); Finish(); yield break; }
            float unit = Hud.Canvas.scaleFactor; var thumb = new Vector2(150 * unit, 150 * unit); void Push(Vector2 way) => Hud.Stick.ShotThumb = Hud.Stick.ShotThumb == null ? thumb : thumb + Vector2.ClampMagnitude(way, 1) * (85 * unit);
            Rig.Cam.enabled = false; int made = 0, tries = 0, deep = 0; float slow = 0; truckFlat = true;
            foreach (float sx in new[] { 93.6f, 96f, 98.2f }) foreach (float sz in new[] { 90f, 94f, 97.5f, 101f }) foreach (float sy in new[] { -35f, 0f, 35f, 80f })
            {
                truck.Root.position = K(sx, sz); truck.Yaw = sy; truck.Speed = 0; lakeStep = 3; truckKill = 0; if (!lakeRide) GetInTruck(); if (TruckInto(truck.Pos, sy, out _)) continue; tries++; float took = 0; bool there = false;
                for (; took < 25 && !there; took += Time.deltaTime)
                {
                    var to = K(110, 92) - truck.Pos; float off = Mathf.DeltaAngle(truck.Yaw, Quaternion.LookRotation(Flat(to)).eulerAngles.y); Push(new Vector2(Mathf.Clamp(off / 25, -0.8f, 0.8f), 0.6f)); yield return null;
                    if (TruckInto(truck.Pos, truck.Yaw, out var by) && by.magnitude > 0.25f) deep++; there = truck.Pos.x - karsa.O.x > 103.5f;
                }
                if (there) made++; else Note("INFO  truck held from " + sx + ", " + sz + " turned " + sy + ": at " + (truck.Pos - karsa.O).ToString("0.0") + " yaw " + truck.Yaw.ToString("0")); slow = Mathf.Max(slow, took);
            }
            Check("the truck always gets out of the alley's mouth", made == tries && tries > 20, made + " of " + tries + ", slowest " + slow.ToString("0") + " s"); Check("and never through anything", deep < 6, deep + "");
            // Backing out with the stick held crooked, and into the dead cars of the roadblock.
            int back2 = 0; for (int i = 0; i < 6; i++)
            {
                truck.Root.position = K(96, 121); truck.Yaw = 0; truck.Speed = 0; truckFlat = false; lakeStep = 2; truckKill = 0; if (!lakeRide) GetInTruck(); float took = 0; for (; took < 30 && truck.Pos.z - karsa.O.z > 76; took += Time.deltaTime) { if (lakeStep == 4) lakeStep = 3; Push(new Vector2(Mathf.Sin(took * 1.3f + i) * 0.7f, -0.9f)); yield return null; if (lakeStep == 4) break; }
                if (truck.Pos.z - karsa.O.z <= 96) back2++; else Note("INFO  backing out " + i + " ended at " + (truck.Pos - karsa.O).ToString("0.0") + " yaw " + truck.Yaw.ToString("0"));
            }
            Hud.Stick.ShotThumb = null; Check("backing out works however crooked", back2 == 6, back2 + " of 6");
            Finish();
            void Finish() { foreach (var e in errors) Note("ERROR " + e); Check("no errors", errors.Count == 0, errors.Count + ""); Note(bad == 0 ? "ALL PASS" : bad + " FAILED"); Application.logMessageReceived -= hook; Time.captureDeltaTime = 0; Rig.Cam.enabled = true; }
        }
    }
}
