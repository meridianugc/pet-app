using System;
using System.Collections;
using UnityEngine;

namespace PocketPet
{
    public partial class Life
    {
        /// The test trip's stop in Tokyo: the neon after dark, and up and down the orange tower.
        IEnumerator TokyoShots(Func<string, Vector3, Vector3, float, float, IEnumerator> look, Action<string, bool> test, Func<float, float, float, Vector3> at, Func<string, float, IEnumerator> snap)
        {
            // A few game seconds at every spot first, with the camera off, so that whoever belongs there has come.
            IEnumerator Fill(Vector3 eye, float hour, float seconds, Func<bool> then = null)
            {
                Save.minute = hour * 60; You.ResetAll(); You.Grid = null; You.Place(new Vector3(eye.x, Abroad.H(eye.x, eye.z), eye.z), 0); Abroad.Stream(eye, true); Rig.Cam.enabled = false; Time.captureDeltaTime = 0.05f; for (float t = 0; t < seconds || then != null && !then() && t < seconds + 45; t += 0.05f) yield return null; Time.captureDeltaTime = 0; Rig.Cam.enabled = true;
            }
            int At(float x0, float x1) { int n = 0; foreach (var a in tokyoCast.Values) if (a != null) { float x = a.transform.position.x - Abroad.Here.Origin.x; if (x > x0 && x < x1) n++; } return n; }
            foreach (var (name, l) in TokyoViews)
            {
                var eye = at(l[0], l[1], l[2]); bool crossing = name.StartsWith("crossing"); yield return Fill(eye, l[7], name.EndsWith("air-night") ? 1 : 7, crossing ? () => TokyoPhase is > 8 and < 9 : (Func<bool>)null);
                if (crossing) { int on = 0; foreach (var w in tokyoCrowd) if (w.A != null && Flat(w.A.transform.position - Tokyo.Cross).magnitude < 11) on++; test($"{name}: {tokyoCrowd.Count} people, {on} of them out on the crossing", tokyoCrowd.Count >= 24 && on >= 8); }
                if (name == "drones-night") { swarmT = 0; swarmShape = -1; yield return Fill(eye, l[7], 1); test("the drones are up", tokyoSwarmGo != null && tokyoSwarmGo.activeSelf); }
                if (name == "dog-corner-night") test("the dog's in the screen", tokyoDog != null && tokyoDog.gameObject.activeSelf); if (name == "hologram-night") test("the dancer of light is there", tokyoHolo != null && tokyoHoloRig.gameObject.activeSelf);
                yield return look(name, eye, at(l[3], l[4], l[5]), l[6], l[7]);
            }
            foreach (var (name, x0, x1, least) in new[] { ("karaoke", -123.4f, -102f, 6), ("arcade", -102f, -81.4f, 8), ("club", -74.6f, -54f, 5), ("robots", -54f, -33.6f, 2) })
            {
                float mid = (x0 + x1) / 2; SetSpeed(1); yield return Fill(at(mid, 1.7f, 70), 21.5f, 5); int n = At(x0, x1), lamps = 0; foreach (var l in tokyoLamps.Values) if (l != null && l.enabled) lamps++; test($"{name}: {n} people busy in there, {lamps} lamps", n >= least && lamps >= 2); if (name == "robots") test($"{tokyoShow.Count} robots dance", tokyoShow.Count == 2);
                // In from the street on your own feet, through the open door.
                Hud.Root.gameObject.SetActive(true); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; SetSpeed(1); Rooftops.On = null; SetLow(at(mid, 0, 61), 0); Abroad.Stream(You.transform.position, true); yield return null; Rig.Cam.enabled = false; Time.captureDeltaTime = 0.05f; for (float t = 0; t < 7; t += 0.05f) { Hud.Stick.ShotPush = Vector2.up; Rig.Yaw = 0; yield return null; }
                Hud.Stick.ShotPush = null; Time.captureDeltaTime = 0; Rig.Cam.enabled = true; float z = You.transform.position.z - Abroad.Here.Origin.y; test($"{name}: you walk in, {z - 65.1f:0.0} m", z > 67);
            }
            test("the big screens show something", tokyoAds.Count > 0 && tokyoAds.TrueForAll(s => s.Length > 0));

            Hud.Root.gameObject.SetActive(true); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Cam.fieldOfView = 60; Save.day = 9; Save.minute = 11 * 60; SetSpeed(1); You.ResetAll(); Rooftops.On = null;
            var gate = TokyoLiftGate(false); You.Place(gate, 0); upLast = gate; Abroad.Stream(gate, true); yield return null; yield return null;
            test("the tower's lift is there", tokyoLift != null); if (tokyoLift == null) yield break;
            for (int up = 1; up >= 0; up--)
            {
                float t = 0; bool rode = false; tokyoLift.Armed = true; tokyoLift.Y = up == 1 ? tokyoLift.Low : tokyoLift.High; Go(tokyoLift, You.transform.position, tokyoLift.At(tokyoLift.Y), false);
                while (t < 90) { t += Time.deltaTime; rode |= tokyoLift.Riding; if (rode && !tokyoLift.Riding && tokyoLift.Glide < 0) break; yield return null; }
                float y = You.transform.position.y; test($"tower lift {(up == 1 ? "up" : "down")} to {y:0} m in {t:0} s", rode && (up == 1 ? Rooftops.On == Tokyo.TowerTop && Mathf.Abs(y - Tokyo.TowerFoot.y - Tokyo.TowerDeck) < 0.2f : Rooftops.On == null && Town.Walkable(You.transform.position)));
                if (up == 1) yield return snap("2351-from-the-tower", 1);
            }
        }

        // Eye, what it looks at, how wide, and the hour.
        static readonly (string, float[])[] TokyoViews =
        {
            ("crossing-night", new[] { -141.0f, 1.7f, -47, -131, 7, -20, 80, 21 }), ("crossing-rain-of-light-night", new[] { -122.0f, 1.7f, -46, -150, 12, -16, 84, 22 }), ("crossing-above-night", new[] { -111.0f, 15, -52, -136, 2, -30, 70, 21 }), ("crossing-day", new[] { -141.0f, 1.7f, -47, -131, 7, -20, 80, 13 }), ("dog-corner-night", new[] { -121.0f, 1.7f, -47, -150, 20, -17, 74, 21 }), ("palace-night", new[] { -118.0f, 1.7f, -24, -150, 12, -62, 78, 21 }), ("neon-gate-night", new[] { -78.0f, 1.7f, 57, -78, 9, 90, 76, 21 }), ("neon-row-night", new[] { -128.0f, 1.7f, 57, -60, 9, 68, 78, 22 }), ("neon-lane-night", new[] { -78.0f, 1.7f, 72, -78, 4, 120, 78, 21 }), ("little-bars-night", new[] { -76.0f, 1.7f, 103, -40, 3, 103, 78, 22 }), ("tiny-bar-night", new[] { -114.1f, 1.6f, 105.6f, -114.1f, 1.3f, 111, 86, 22 }), ("yatai-night", new[] { -100.0f, 1.7f, 12, -102, 1.4f, 18, 76, 21 }), ("karaoke-night", new[] { -112.7f, 1.7f, 66.6f, -112.7f, 2.2f, 74, 86, 21 }), ("karaoke-room-night", new[] { -109.0f, 1.6f, 74.9f, -104, 1.2f, 77, 90, 21 }), ("arcade-night", new[] { -91.7f, 1.7f, 66.4f, -91.7f, 2, 80, 84, 21 }), ("arcade-claws-night", new[] { -96.0f, 1.7f, 69.6f, -99, 1.3f, 66, 80, 21 }), ("club-night", new[] { -64.3f, 1.7f, 67, -64.3f, 2.4f, 80, 84, 23 }), ("club-bar-night", new[] { -66.0f, 1.7f, 70, -74, 1.5f, 76, 80, 23 }), ("robot-show-night", new[] { -43.8f, 1.7f, 67, -43.8f, 1.8f, 78, 84, 21 }), ("robots-near-night", new[] { -46.5f, 1.6f, 71, -43.5f, 1.2f, 74, 70, 21 }), ("akihabara-night", new[] { 344.0f, 1.7f, -100, 352, 8, -50, 80, 21 }), ("hologram-night", new[] { 344.0f, 1.7f, -140, 350, 13, -120, 80, 21 }), ("electric-side-night", new[] { 356.0f, 1.7f, -60, 350, 9, -120, 80, 22 }), ("drones-night", new[] { -124.0f, 1.7f, -22, -60, 60, 30, 76, 22 }), ("neon-air-night", new[] { -190.0f, 60, -60, -78, 8, 90, 62, 21 }), ("city-air-night", new[] { -420.0f, 170, -640, 20, 0, 20, 62, 21 }),
        };
    }
}
