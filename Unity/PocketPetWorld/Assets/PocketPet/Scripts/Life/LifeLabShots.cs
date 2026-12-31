using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "lab" (shots 2600-2659): down the stairs under Cliffside Manor and round the lab on foot, into the suit
    /// with the arms, out through the tunnel, back in at its mouth, out of the suit and up the stairs again.
    /// lab-report.txt has PASS or FAIL for each part, what there was to draw, and the memory.
    public partial class Life
    {
        IEnumerator LabShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int failed = 0, pic = 2600; void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "lab-report.txt"), log.ToString()); }
            void Check(string what, bool ok, string got = "") { if (!ok) failed++; Note((ok ? "PASS " : "FAIL ") + what + (got == "" ? "" : ": " + got)); }
            using var draws = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count"); using var tris = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Triangles Count"); string Drawn() => $"draws {draws.LastValue}, triangles {tris.LastValue / 1000}k";
            string Mem() => PerfLog.UsedGb.ToString("0.00") + " GB, " + PerfLog.Split(); var errors = new List<string>(); Application.LogCallback hook = (msg, stack, type) => { if ((type == LogType.Exception || type == LogType.Error) && errors.Count < 30) errors.Add(type + ": " + msg + "\n" + stack); }; Application.logMessageReceived += hook; ThumbWatch = true;
            int drawn = Rig.Cam.cullingMask; bool blind = false; IEnumerator Still(string name) { Time.timeScale = 0; Rig.Cam.cullingMask = drawn; yield return null; yield return null; string what = Drawn(); yield return snap(pic + "-" + name, 0); Note($"  {pic++} {name}: {what}"); if (blind) Rig.Cam.cullingMask = 0; Time.timeScale = 1; }
            void Blind(bool on) { blind = on; Rig.Cam.cullingMask = on ? 0 : drawn; Time.captureDeltaTime = on ? 1 / 30f : 0; }
            IEnumerator Go(float s, Func<bool> until = null) { while (s > 0 && (until == null || !until())) { s -= Time.deltaTime; yield return null; } }
            string Me() => $"{Lab.At} at {You.transform.position.x + 150:0.0}, {You.transform.position.z + 650:0.0}, feet {SandFeet.Ground(You.transform.position):0.00}";
            // Walks by the stick, from point to point, and says if it gets stuck.
            bool stuck = false; IEnumerator Walk(params Vector3[] way)
            {
                foreach (var to in way) { float still = 0, took = 0; var was = You.transform.position; while (Flat(to - You.transform.position).magnitude > 0.35f && !stuck) { var d = Flat(to - You.transform.position); You.Drive(d.normalized); yield return null; took += Time.deltaTime; if ((You.transform.position - was).magnitude < 0.01f) still += Time.deltaTime; else still = 0; was = You.transform.position; if (still > 3 || took > 40) { stuck = true; Note($"  stuck on the way to {to.x + 150:0.0}, {to.z + 650:0.0}: {Me()}"); } } }
                You.Drive(Vector3.zero);
            }
            Vector3 On(float a, float r = 10.65f) => Manor.At(4 + r * Mathf.Cos(a * Mathf.Deg2Rad), -93 + r * Mathf.Sin(a * Mathf.Deg2Rad)); Vector3 M(float x, float y) => Manor.At(x, y);
            void Look(float x, float y, float z, float tx, float ty, float tz, float fov = 62) { Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; var at = Manor.At(x, y, z); Rig.Cam.transform.SetPositionAndRotation(at, Quaternion.LookRotation(Manor.At(tx, ty, tz) - at)); Rig.Cam.fieldOfView = fov; }
            void Behind() { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Yaw = You.transform.eulerAngles.y; Rig.Snap(); }

            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); SetSpeed(1); Save.wanted = 0; Save.heat = 0; Save.day = 23; Save.minute = 11 * 60; Rig.Bounds = Town.CamBounds; Save.beachHomes[ManorHome] = 1; suitMade = false; SuitAway(); Rig.SetFirstPerson(false); CameraRig.ThirdPerson = true;
            Note("before: " + Mem()); var top = On(357); You.Place(new Vector3(top.x, 0, top.z), 180); Behind(); float t0 = Time.realtimeSinceStartup, worst = 0; int frames = 0; while ((labRoom == null || !labRoom.Ready) && Time.realtimeSinceStartup - t0 < 90) { worst = Mathf.Max(worst, Time.unscaledDeltaTime); frames++; yield return null; }
            Check("the lab is built", labRoom != null && labRoom.Ready, $"{Time.realtimeSinceStartup - t0:0.0} s, {frames} frames, the slowest {worst * 1000:0} ms"); if (labRoom == null || !labRoom.Ready) yield break; yield return Go(1.5f); Note("with the lab: " + Mem() + $", {labRoom.Triangles / 1000}k triangles"); Check("in the living room", Lab.At == Lab.Level.Up && Mathf.Abs(SandFeet.Ground(You.transform.position) - 12.06f) < 0.1f, Me()); yield return Still("top-of-the-stairs");
            // Every open spot has a floor.
            { int open = 0, bad = 0; for (float x = -47; x < 38; x += 0.5f) for (float y = -110; y < -52; y += 0.5f) if (Lab.Open(M(x, y))) { open++; if (float.IsNaN(Lab.Floor(M(x, y)))) bad++; } Check("a floor wherever you can walk", bad == 0 && open > 4000, $"{bad} of {open} without"); }

            // Down, and round.
            Blind(true); yield return Walk(On(350), On(344), On(338)); You.transform.rotation = Quaternion.Euler(0, 190, 0); Behind(); yield return Go(0.4f); yield return Still("on-the-stairs"); yield return Walk(On(332), On(326), On(320), On(314), On(308), On(302), On(296, 10)); Check("down the stairs", Lab.At == Lab.Level.Below && Mathf.Abs(SandFeet.Ground(You.transform.position) - Lab.Deck) < 0.05f, Me());
            yield return Walk(M(6.9f, -101.4f), M(6.9f, -94.6f), M(3.5f, -95.4f)); You.transform.rotation = Quaternion.Euler(0, 200, 0); Behind(); yield return Go(0.6f); yield return Still("the-drawing-table"); You.transform.rotation = Quaternion.identity; Behind(); yield return Go(0.5f); yield return Still("over-the-hall");
            stuck = false; yield return Walk(M(4, -84.5f), M(4, -80)); Behind(); yield return Go(0.3f); yield return Still("wide-stairs"); yield return Walk(M(4, -74)); Check("in the hall", Mathf.Abs(SandFeet.Ground(You.transform.position) - Lab.Hall) < 0.05f && !stuck, Me()); You.transform.rotation = Quaternion.identity; Behind(); yield return Go(0.5f); yield return Still("the-cases");
            Rig.SetFirstPerson(true); CameraRig.ThirdPerson = false; yield return Go(0.6f); yield return Still("your-own-eyes"); Rig.SetFirstPerson(false); CameraRig.ThirdPerson = true;
            yield return Walk(M(10.5f, -72), M(19, -69.5f), M(23, -67.5f)); Check("by the cars", Lab.Cars && !stuck, Me()); You.transform.rotation = Quaternion.Euler(0, 90, 0); Behind(); yield return Go(0.5f); yield return Still("the-cars"); var by = You.transform.position; You.Drive(Vector3.right + Vector3.back * 0.6f); yield return Go(3); You.Drive(Vector3.zero); { var m = You.transform.position + new Vector3(150, 0, 650); Check("a car stops you", (new Vector2(m.x, m.z) - new Vector2(26, -71.2f)).magnitude > 2.1f, Me()); }
            stuck = false; yield return Walk(M(22.8f, -67.5f), M(19, -69.5f), M(10.5f, -73), M(-3, -73.5f), M(-8, -69), M(-30, -69), M(-44, -69)); Check("to the end of the tunnel", !stuck, Me()); You.Drive(Vector3.left); yield return Go(3); You.Drive(Vector3.zero); Check("and no further", You.transform.position.x + 150 > -46.6f, Me()); You.transform.rotation = Quaternion.Euler(0, 270, 0); Behind(); yield return Go(0.5f); yield return Still("the-way-out"); Blind(false);
            foreach (var (name, x, y, z, tx, ty, tz) in new[] { ("hall", 17f, -79f, 5.2f, -6f, -62f, 4.6f), ("hall-low", -4f, -77f, 4.4f, 5f, -60f, 4.8f), ("saltfire-case", -3.4f, -63.5f, 4.7f, -7.4f, -60.6f, 4.4f), ("arms", -0.8f, -72.4f, 4.7f, 4f, -68.6f, 4.3f), ("south-glass", 4f, -72f, 4.8f, 4f, -92f, 9.4f), ("deck", 14f, -89f, 8.7f, -4f, -100f, 8.2f), ("gallery", 23f, -73.6f, 4.8f, 33f, -63f, 3.9f), ("tunnel", -10f, -69f, 4.8f, -46f, -69f, 4.9f), ("from-the-sea", -20f, -165f, 16f, 2f, -92f, 9f), ("the-mouth", -92f, -76f, 9f, -46f, -69f, 5f) }) { Look(x, y, z, tx, ty, tz); Lab.Put(x > -47 && z < 11 ? Lab.Level.Below : Lab.Level.Up, You.transform.position); yield return Go(0.6f); Look(x, y, z, tx, ty, tz); yield return Still(name); }
            Lab.Put(Lab.Level.Below, You.transform.position); Behind();

            // Into it.
            Blind(true); stuck = false; yield return Walk(M(-30, -69), M(-9, -69), M(-6, -63.5f)); Check("the Saltfire is in its case", suit != null && suitThing != null && Flat(suit.transform.position - suitHome).magnitude < 0.5f, suit == null ? "no suit" : suit.transform.position.ToString("0.0")); if (suitThing == null) { Note("1 FAILED"); Blind(false); yield break; }
            var act = suitThing.Acts[0]; Check("and you can take it", act.Blocked(Save) == null, act.Blocked(Save) ?? ""); You.Enqueue(suitThing, act); yield return Go(25, () => labDoes == LabDoes.Dress); Check("the arms begin", labDoes == LabDoes.Dress, labDoes + ", " + Me()); float began = Time.time;
            foreach (float at in new[] { 0.6f, 1.6f, 2.6f, 3.8f, 5.0f, 6.0f, 7.4f }) { yield return Go(5, () => labClock >= at || suitOn); if (!suitOn) yield return Still("suiting-up-" + at.ToString("0.0").Replace('.', '-')); } yield return Go(8, () => suitOn); Check("it's on", suitOn && suit != null, $"{Time.time - began:0.0} s"); if (!suitOn) { Blind(false); yield break; }
            var hand = new SuitFlight.Hands { Yaw = 270 }; suitHands = () => hand; SuitView(false); yield return Go(0.6f); yield return Still("on-the-platform"); SuitView(true); yield return Go(0.3f); yield return Still("in-the-helmet"); SuitView(false);
            var p0 = suitFly.Pos; hand.Yaw = 200; hand.Stick = new Vector2(0, 0.6f); yield return Go(1.4f); hand.Stick = Vector2.zero; Check("walks in it", Flat(suitFly.Pos - p0).magnitude > 1.5f && Mathf.Abs(suitFly.Pos.y - Lab.Hall) < 0.3f, suitFly.Pos.ToString("0.0")); yield return Go(0.4f); yield return Still("walking-in-it");
            hand.Up = true; yield return null; yield return null; hand.Up = false; Check("off it goes", labDoes == LabDoes.Launch, labDoes.ToString()); yield return Go(1.1f); yield return Still("lifting-off"); yield return Go(6, () => suitFly.Pos.x + 150 < -22); yield return Still("through-the-tunnel"); yield return Go(6, () => suitFly.Pos.x + 150 < -56); yield return Still("out-over-the-sea"); yield return Go(6, () => labDoes == LabDoes.Nothing); hand.Yaw = 270; hand.Rim = true; hand.Stick = Vector2.up; yield return Go(1); Check("flying by hand again", suitOn && suitFly.Now == SuitFlight.Way.Cruise && suitFly.Pos.x + 150 < -75 && Lab.At == Lab.Level.Up, $"{suitFly.Now} at {suitFly.Pos:0}, {suitFly.Speed:0} m/s"); yield return Go(1.5f); yield return Still("away");

            // And back in.
            { var at = Lab.Mouth + new Vector3(-90, 9, -5); suitFly.Heat = 0.2f; suitFly.Throw(at, Vector3.right * 38); hand = new SuitFlight.Hands { Yaw = 88, Pitch = -3, Rim = true, Stick = Vector2.up }; suitYaw = suitCamYaw = 88; suitCamHigh = at.y; } yield return Go(0.5f); yield return Still("coming-home"); yield return Go(8, () => labDoes == LabDoes.Return); Check("it takes you in", labDoes == LabDoes.Return, suitFly.Pos.ToString("0")); yield return Go(8, () => suitFly.Pos.x + 150 > -30); yield return Still("in-through-the-tunnel"); yield return Go(12, () => suitFly.Pos.x + 150 > -1); yield return Still("over-the-platform"); yield return Go(10, () => labDoes == LabDoes.Undress); Check("the arms take it off", labDoes == LabDoes.Undress, labDoes.ToString()); suitHands = null;
            yield return Go(2.2f); yield return Still("coming-off"); yield return Go(12, () => labDoes == LabDoes.Nothing); yield return Go(0.6f); Check("you're out, it's back in its case", !suitOn && You.gameObject.activeInHierarchy && suit != null && Flat(suit.transform.position - suitHome).magnitude < 0.5f && Lab.At == Lab.Level.Below, Me()); yield return Still("out-of-it");

            // Up again, the same way.
            stuck = false; yield return Walk(M(-1.6f, -69), M(-2.5f, -74), M(4, -74.6f), M(4, -84), M(4, -94.6f), M(6.9f, -94.6f), M(6.9f, -101.4f), On(296, 10), On(302), On(308), On(314), On(320), On(326), On(332), On(338), On(344), On(350), On(355), On(359)); Check("back up in the living room", Lab.At == Lab.Level.Up && !stuck && Mathf.Abs(SandFeet.Ground(You.transform.position) - 12.06f) < 0.1f, Me()); yield return Go(0.5f); Behind(); yield return Go(0.4f); yield return Still("back-upstairs"); Check("the camera's free again", CameraRig.Cave == null); Blind(false);
            // By night, with only its own lamps.
            Save.minute = 23 * 60; Lab.Put(Lab.Level.Below, You.transform.position); foreach (var (name, x, y, z, tx, ty, tz) in new[] { ("night-hall", 17f, -79f, 5.2f, -6f, -62f, 4.6f), ("night-deck", 14f, -89f, 8.7f, -4f, -100f, 8.2f), ("night-from-the-sea", -20f, -165f, 16f, 2f, -92f, 9f) }) { Lab.Put(z < 11 ? Lab.Level.Below : Lab.Level.Up, You.transform.position); Look(x, y, z, tx, ty, tz); yield return Go(1.2f); Look(x, y, z, tx, ty, tz); yield return Still(name); }
            // Far away it's all put away again.
            Lab.Put(Lab.Level.Up, You.transform.position); Behind(); You.Place(Manor.At(500, 150), 0); Rig.Snap(); t0 = Time.realtimeSinceStartup; while (labRoom != null && Time.realtimeSinceStartup - t0 < 20) yield return null; yield return null; yield return null; Check("put away when you've gone", labRoom == null && LabRoom.I == null); yield return Go(2); { var op = Resources.UnloadUnusedAssets(); while (!op.isDone) yield return null; GC.Collect(); } Note("after: " + Mem());
            Application.logMessageReceived -= hook; Check("no errors", errors.Count == 0, errors.Count == 0 ? "" : errors.Count + "\n" + string.Join("\n", errors)); Note(failed == 0 ? "ALL PASSED" : failed + " FAILED");
        }
    }
}
