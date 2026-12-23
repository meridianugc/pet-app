using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour of Sunset Pier (shots 940-959): walking the deck end to end, the pier bikes and the
    /// Pacific Plunge from the ground and from the front car.
    public partial class Life
    {
        IEnumerator PierShots(Func<string, float, IEnumerator> snap, string folder)
        {
            void Cam(Vector3 eye, Vector3 target, float fov)
            {
                Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Rig.Focus = target; Rig.Cam.fieldOfView = fov; Rig.Cam.nearClipPlane = 0.08f;
                Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye));
            }
            void Behind(Vector3 at, float yaw)
            {
                You.Place(at, yaw);
                Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Yaw = yaw; Rig.Snap();
            }
            var log = new StringBuilder();
            Hud.CloseModal(); You.ResetAll();
            if (InCar) ExitCar();
            SetSpeed(1);
            Save.wanted = 0; Save.minute = 16 * 60; Save.money = Mathf.Max(Save.money, 5000);
            Rig.Bounds = Town.CamBounds;
            float x = Town.PierX;

            // Every half meter of the way out: can you step there with the stick, and is it dry?
            int wet = 0, stuck = 0;
            foreach (var lane in new[] { x - 2.2f, x, x + 2.2f })
                for (float z = -646; z > -898; z -= 0.5f)
                {
                    var p = new Vector3(lane, 0, z);
                    if (Town.SeaFloor(lane, z) < 0) { wet++; log.AppendLine("wet at " + p); }
                    if (!Town.StepOk(p, p + new Vector3(0, 0, -0.75f))) { stuck++; log.AppendLine("stuck at " + p); }
                }
            log.AppendLine("pier walk: " + wet + " wet spots, " + stuck + " blocked spots");
            log.AppendLine("swimming beside the pier still works: depth " + Town.SwimDepth(new Vector3(x - 30, 0, -730)).ToString("0.0") + ", place name at the end: " + Town.District(new Vector3(x, 0, -895)));

            // Walking where the water used to be.
            Behind(new Vector3(x, 0, -652), 180);
            yield return snap("940-pier-start", 3f);
            Behind(new Vector3(x + 1, 0, -722), 180);
            You.WalkTo(new Vector3(x + 1, 0, -760));
            yield return snap("941-walk-on-deck", 1.5f);
            log.AppendLine("walking at " + You.transform.position + ", swim depth " + You.Swim.Depth + ", body height " + You.Look.Body.localPosition.y);
            You.ResetAll();
            Cam(You.transform.position + new Vector3(3, 0.7f, -3), You.transform.position + Vector3.up * 0.7f, 45);
            yield return snap("942-feet-on-deck", 1f);

            // The bikes on their stand.
            var b = bikes[0];
            Cam(b.Home + new Vector3(-3.4f, 1.5f, 3.6f), b.Home + new Vector3(0.9f, 0.9f, 0), 45);
            yield return snap("943-pier-bikes", 2f);
            Cam(b.Home + new Vector3(-2.1f, 0.9f, 0.1f), b.Home + new Vector3(0, 0.55f, 0), 45);
            yield return snap("944-bike-close", 1.5f);

            // The stands: all of them from the deck, then up close, then one from behind.
            for (int i = 0; i < 8; i++)
            {
                float bz = -672 - i * 18, face = i % 2 == 0 ? 1 : -1, bx = x - face * 4.6f;
                Cam(new Vector3(bx + face * 5.2f, 1.7f, bz + 1.6f), new Vector3(bx, 1.75f, bz), 48);
                yield return snap("97" + i + "-stand", 1f);
            }
            Cam(new Vector3(x + 1.5f, 1.8f, -683), new Vector3(x + 5, 1.6f, -690.5f), 55);
            yield return snap("978-stand-end", 1f);

            // Ride the length of the pier at a steady 60 steps a second.
            HopOn(b);
            float t = 0, top = 0;
            for (; t < 90 && You.transform.position.z > -890; t += 1 / 60f) { b.Ride(new Vector3(Mathf.Clamp((x - You.transform.position.x) * 0.3f, -0.5f, 0.5f), 0, -1).normalized, false, 1 / 60f); top = Mathf.Max(top, b.Speed); }
            log.AppendLine("bike: from the stand to " + You.transform.position + " in " + t.ToString("0.0") + " s, top speed " + top.ToString("0.0") + " m/s");
            for (float u = 0; u < 8; u += 1 / 60f) b.Ride(Vector3.forward, false, 1 / 60f);
            log.AppendLine("bike: turned back, now at " + You.transform.position + " speed " + b.Speed.ToString("0.0"));
            for (float u = 0; u < 12; u += 1 / 60f) b.Ride(new Vector3(1, 0, 0.6f).normalized, false, 1 / 60f);
            log.AppendLine("bike: pushed along the rail to " + You.transform.position + " speed " + b.Speed.ToString("0.0"));
            // Set up a leaning turn in the middle of the pier and look at it from around.
            You.transform.SetPositionAndRotation(new Vector3(x, 0, -740), Quaternion.Euler(0, 180, 0));
            b.Dismount(); b.transform.SetPositionAndRotation(new Vector3(x, 0.02f, -738), Quaternion.Euler(0, 180, 0)); HopOn(b);
            for (float u = 0; u < 2.2f; u += 1 / 60f) b.Ride(Vector3.back, false, 1 / 60f);
            Rig.Mode = CameraRig.View.Overview; Rig.Yaw = 180; Rig.Snap();
            yield return snap("945-riding", 0.2f);
            foreach (var (name, off) in new[] { ("946-rider-side", new Vector3(3.2f, 1.2f, 0.2f)), ("947-rider-front", new Vector3(1.2f, 1.3f, -3f)) })
            {
                b.Dismount(); b.transform.SetPositionAndRotation(new Vector3(x, 0.02f, -738), Quaternion.Euler(0, 180, 0)); HopOn(b);
                for (float u = 0; u < 2.0f; u += 1 / 60f) b.Ride(Vector3.back, false, 1 / 60f);
                for (float u = 0; u < 0.35f; u += 1 / 60f) b.Ride(new Vector3(-0.7f, 0, -0.7f), false, 1 / 60f);
                b.Held = true;
                Cam(You.transform.position + off, You.transform.position + Vector3.up * 0.85f, 42);
                yield return snap(name, 0.6f);
                log.AppendLine(name + ": hands off their mark by " + b.Off.x.ToString("0.000") + " and " + b.Off.y.ToString("0.000") + " m");
                b.Held = false;
            }
            b.Dismount(); b.GoHome();

            // The coaster from outside.
            CoasterFrame(CoasterTrack.Lift + 38); PlaceTrain(CoasterTrack.Lift + 38);
            You.ResetAll(); You.Place(new Vector3(x + 3, 0, -800), 0);
            Cam(new Vector3(215, 14, -745), new Vector3(282, 9, -845), 55);
            yield return snap("948-coaster-whole", 3f);
            Cam(new Vector3(x + 1, 1.7f, -768), new Vector3(x - 11, 13, -812), 60);
            yield return snap("949-coaster-from-pier", 2f);
            PlaceTrain(0);
            Cam(new Vector3(x + 1.5f, 2.6f, -869), new Vector3(310.5f, 1.8f, -880), 55);
            yield return snap("950-station", 2f);

            // From the front car, all the way round.
            BeginPalmGame(); onCoaster = true;
            if (You.Hands != null) You.Hands.Set(PocketPet.Gesture.Kind.Rail, train[0].position + Vector3.up, false);
            int n = 951;
            foreach (var run in new[] { 3f, 60, CoasterTrack.Lift + 24, CoasterTrack.Lift + 55, 248, 300, 378, 505, CoasterTrack.Length - 14 })
            {
                CoasterFrame(run);
                yield return snap(n++ + "-ride-" + Mathf.RoundToInt(run), 1.0f);
            }
            var side = train[0];
            CoasterFrame(CoasterTrack.Lift + 40);
            Cam(side.position + side.right * 3.4f + side.up * 1.6f + side.forward * 1.5f, side.position + side.up * 1.2f, 48);
            yield return snap("960-rider-close", 1f);
            onCoaster = false; You.Hands?.Clear();
            var st = Town.CoasterStop;
            EndPalmGame(new Vector3(st.x + 3.6f, 0, st.z), 90); Rig.Yaw = 90; Rig.Snap();
            yield return snap("961-after-ride", 1f);

            // One real ride from start to finish, timed on the game clock.
            float c0 = Time.time;
            StartCoroutine(CoasterRide());
            for (float w = 0; w < 400 && palmBusy; w += Time.unscaledDeltaTime) yield return null;
            log.AppendLine("coaster: " + (palmBusy ? "DID NOT FINISH" : "finished") + " in " + (Time.time - c0).ToString("0") + " s of game time, you're at " + You.transform.position + ", rides " + Save.coasterRides);
            // And a tap on the bike does it all.
            You.Place(new Vector3(x + 1, 0, -655), 180);
            You.Enqueue(b.Spot, b.Spot.Acts[0]);
            for (float w = 0; w < 30 && You.Bike == null; w += Time.unscaledDeltaTime) yield return null;
            yield return snap("962-tapped-bike", 1f);
            log.AppendLine("tapping the bike: " + (You.Bike == b ? "riding" : "NOT riding"));
            if (You.Bike != null) You.Bike.Dismount();
            log.AppendLine("after hopping off: you're at " + You.transform.position + ", body " + You.Look.Body.localPosition + ", bike at " + b.transform.position);
            File.WriteAllText(Path.Combine(folder, "pier-report.txt"), log.ToString());
        }
    }
}
