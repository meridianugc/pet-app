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
            foreach (var (name, l) in TokyoViews) yield return look(name, at(l[0], l[1], l[2]), at(l[3], l[4], l[5]), l[6], l[7]);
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
            ("neon-gate-night", new[] { -78f, 1.7f, 48, -78, 9, 90, 76, 21 }), ("neon-lane-night", new[] { -78f, 1.7f, 72, -78, 4, 120, 78, 21 }), ("little-bars-night", new[] { -76f, 1.7f, 103, -40, 3, 103, 78, 22 }), ("neon-air-night", new[] { -190f, 60, -60, -78, 8, 90, 62, 21 }), ("city-air-night", new[] { -420f, 170, -640, 20, 0, 20, 62, 21 }),
        };
    }
}
