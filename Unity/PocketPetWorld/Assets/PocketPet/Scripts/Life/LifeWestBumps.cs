using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    public partial class Life
    {
        /// Tour "westbumps": down the city streets at speed, where no crossing may throw the car (Trenton, Dec 31: it jumped at every
        /// crosswalk on Ocean Avenue), and left on the bluff over the highway, from where it has to get back to the road by itself.
        IEnumerator WestBumpsTour(Func<string, float, IEnumerator> snap, Action<string> note)
        {
            var land = Abroad.Coast; westSteps.Clear(); westSteps.Push(BuildWest(land)); while (!westWhole && Advance(westSteps)) { }
            Abroad.Here = land; Save.abroad = "west"; land.Root.gameObject.SetActive(true); You.ResetAll(); You.Grid = null; var at0 = West.W(-200, West.TownY, 64); Abroad.Feet = West.TownY; You.Place(at0, 0); MyCar.gameObject.SetActive(true); MyCar.Stop(); MyCar.transform.SetPositionAndRotation(at0, Quaternion.identity); WestRush(at0, 200); yield return null; if (!InCar) EnterCar(); Hud.CloseModal();
            Save.minute = 14 * 60; int pic = 2900;
            if (OnlyShots != "westbluff") foreach (var r in West.Roads)
            {
                if (r.Name != "Lincoln Ave" && r.Name != "Pine St" && r.Name != "Ski Hill Rd" && r.Name != "Ocean Ave" || r.Len < 90) continue;
                yield return snap(pic++ + "-before-" + r.Name.Replace(' ', '-'), 0.2f);      // a tour without a new picture for twelve minutes is stopped
                foreach (bool back in new[] { false, true })
                {
                    var line = new List<Vector3>(); for (float s = 6; s < r.Len - 6; s += 5) { var p = r.At(s, out _); var d = r.Dir(s); d.y = 0; d.Normalize(); line.Add(West.W(p + new Vector3(d.z, 0, -d.x) * (back ? -1 : 1) * r.Half * 0.45f)); } if (back) line.Reverse(); if (line.Count < 4) continue;
                    int hops = 0; float air = 0; string where = ""; void Down(float t) { if (t < 0.12f) return; hops++; air = Mathf.Max(air, t); var q = West.S(MyCar.transform.position.x, MyCar.transform.position.z); if (where.Length < 160) where += $" {q.x:0},{q.y:0} ({t:0.00} s)"; }
                    MyCar.Stop(); MyCar.transform.SetPositionAndRotation(line[0] + Vector3.up * 0.05f, Quaternion.LookRotation(Flat(line[2] - line[0]))); Rig.Snap(); WestRush(MePos, 200); yield return null; for (int i = 0; i < 20; i++) yield return null;
                    MyCar.Landed += Down; var run = new WestRun(); yield return WestFollow(line, 24, run, snap, null, _ => { if (_.Contains("stuck")) note(_); }); MyCar.Landed -= Down;
                    note($"{(hops == 0 && run.Hops == 0 ? "PASS" : "FAIL")}  {r.Name}{(back ? " back" : "")}: {run.Moved:0} m, thrown in the air {hops} times, longest {air:0.00} s{where}, stuck {run.Hops}");
                }
            }
            int mask = Rig.Cam.cullingMask; if (OnlyShots == "westbluff") foreach (float x in new[] { -308f, -370, -120, -230, -290, -440, -640, -1150, -1400 }) foreach (float yaw in x == -308 || x == -370 ? new[] { 0f, 180, 90, 270 } : new[] { 0f, 90 })
            {
                float c = West.C(x), z = c + 16; while (z < c + 60 && !(Mathf.Abs(West.Ground(x, z + 1) - West.Ground(x, z - 1)) / 2 > 0.95f)) z += 0.5f; z += 3; var at = West.W(x, West.Ground(x, z), z);
                MyCar.Stop(); MyCar.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); Rig.Snap(); WestRush(MePos, 200); for (int i = 0; i < 6; i++) yield return null; if (yaw == 0 && (x == -370 || x == -308)) yield return snap(pic++ + "-on-the-bluff-" + (int)-x, 0.3f);
                float t = 0; Rig.Cam.cullingMask = 0; Time.captureDeltaTime = 1 / 30f; for (; t < 14; t += 1 / 30f) { Dash.ShotSteer = 0; Dash.ShotGas = t > 0.5f ? 1 : 0; yield return null; var q = West.S(MyCar.transform.position.x, MyCar.transform.position.z); if (t > 1 && MyCar.BankSpeed <= 0 && Mathf.Abs(MyCar.Speed) > 4) break; }
                Rig.Cam.cullingMask = mask; Dash.ShotGas = 0; var e = West.S(MyCar.transform.position.x, MyCar.transform.position.z); float y = MyCar.transform.position.y; Time.captureDeltaTime = 0; MyCar.Stop();
                note($"{(t < 14 ? "PASS" : "FAIL")}  left on the bluff at {x:0},{z:0} (height {at.y:0.0}) facing {yaw:0}: {(t < 14 ? "drives again" : "still stuck")} after {t:0.0} s at {e.x:0},{e.y:0} height {y:0.0}"); if (yaw == 0 || t >= 14) yield return snap(pic++ + "-down-from-the-bluff-" + (int)-x, 0.3f);
            }
            Dash.ShotGas = -1; Dash.ShotSteer = 0;
        }
    }
}
