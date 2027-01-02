using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The LA River and Boyle Heights: tour "westeast", pictures 4060 on; "westeastroads" checks every lane there, drives them, and drives both ramps down into the river and along its bed.
    public partial class Life
    {
        static (string, float, bool, Vector3, Vector3, float)[] EastViews()
        {
            var l = new List<(string, float, bool, Vector3, Vector3, float)>(); int n = 4060; const float T = West.TownY; void P(string name, float hour, float x, float y, float z, float tx, float ty, float tz, float fov = 72) => l.Add((n++ + "-" + name, hour, true, new Vector3(x, T + y, z), new Vector3(tx, T + ty, tz), fov));
            P("river-from-7th", 13, -274, 1.7f, 3844, -420, -4, 3850); P("river-bed", 13, -330, -4.6f, 3836, -500, -3, 3850); P("cat-drains", 13, -640, -4.8f, 3832, -652, -4.6f, 3816); P("mural-bank", 13, -470, -4.6f, 3840, -500, -3.5f, 3876); P("river-from-above", 13, -60, 60, 3760, -360, -4, 3850, 64); P("ramp-top", 13, -135, 2, 3778, -140, -1, 3812); P("ramp-down", 13, -160, -0.6f, 3822, -230, -5, 3826); P("ramp-east", 13, 140, 2, 3916, 145, -1, 3880);
            P("bridge-chavez", 13, -668, 1.8f, 3782, -660, 3, 3830); P("bridge-chavez-under", 13, -610, -4.6f, 3850, -655, -2, 3850); P("bridge-1st", 13, -522, 1.8f, 3786, -530, 2.6f, 3830); P("bridge-7th", 13, -272, 1.8f, 3784, -265, 2.6f, 3830); P("bridge-7th-under", 13, -225, -4.6f, 3858, -262, -2.5f, 3850); P("bridge-washington", 13, 282, 1.8f, 3784, 290, 3, 3830); P("bridge-washington-under", 13, 335, -4.6f, 3850, 295, -2, 3850); P("interstate-under", 13, 50, -4.6f, 3850, 5, -2, 3850);
            P("trains", 13, -470, 1.8f, 3904, -420, 2, 3896); P("train-yard", 13, 200, 1.8f, 3905, 230, 2, 3896); P("pylons", 13, -350, 1.7f, 3783, -465, 12, 3802); P("river-night", 21, -274, 1.7f, 3844, -420, -3, 3850);
            P("plaza", 13, -606, 1.8f, 3960, -588, 3.5f, 3985); P("plaza-hotel", 13, -575, 1.8f, 3912, -552, 7, 3936); P("plaza-metro", 13, -576, 1.8f, 3960, -553, 3, 3975); P("plaza-murals", 13, -612, 1.8f, 3965, -632, 4, 3962); P("plaza-from-above", 13, -540, 45, 4040, -594, 0, 3966, 64); P("plaza-night", 20.5f, -606, 1.8f, 3960, -588, 3.5f, 3985); P("chavez-shops", 13, -658, 1.8f, 3908, -640, 4, 3960);
            P("mercadito", 13, -500, 1.8f, 4024, -480, 6, 4060); P("mercadito-lowriders", 13, -505, 1.7f, 4030, -480, 1, 4042); P("mercadito-inside", 13, -480, 1.7f, 4060, -470, 2, 4085); P("mercadito-aisle", 13, -506, 1.7f, 4086, -470, 2, 4087); P("mercadito-night", 20.5f, -500, 1.8f, 4024, -480, 6, 4060);
            P("whittier-arch", 13, -270, 1.8f, 4050, -265, 6, 4080); P("whittier-night", 20.5f, -270, 1.8f, 4050, -265, 6, 4080); P("whittier-shops", 13, -262, 1.8f, 3930, -250, 3, 3990); P("boyle-homes", 13, -340, 1.8f, 4020, -360, 3, 4040); P("boyle-flats", 13, -470, 1.8f, 3915, -480, 4, 3930);
            P("park-lake", 13, -38, 1.8f, 3960, -80, 1, 4010); P("park-bridge", 13, -36, 1.8f, 4040, -75, 1, 4055); P("park-boathouse", 13, -44, 1.8f, 3990, -95, 3, 3997); P("park-near-end", 13, -60, 1.8f, 3908, -90, 1, 3920); P("park-from-above", 13, -20, 55, 3880, -72, 0, 4030, 64);
            P("olympic-tower", 13, 60, 1.8f, 3960, 104, 30, 4040); P("olympic-tower-door", 13, 90, 1.8f, 4010, 104, 5, 4030); P("olympic-from-street", 13, 140, 1.8f, 3990, 120, 20, 4040); P("arts-warehouses", 13, 200, 1.8f, 4014, 180, 4, 3990); P("skyline-from-boyle", 13, -400, 8, 4020, -300, 30, 3500); P("city-terrace", 13, -470, 1.8f, 4128, -440, 20, 4250); P("city-terrace-from-the-park", 13, -60, 3, 4060, -130, 16, 4250); P("city-terrace-from-the-10", 13, 2, 9, 4060, -60, 16, 4260); P("city-terrace-evening", 20.5f, -300, 40, 4040, -330, 20, 4260); P("boyle-from-above", 13, -700, 130, 4170, -250, 0, 3960, 64); P("boyle-night-above", 21, -700, 90, 4170, -250, 0, 3960, 64); return l.ToArray();
        }
        static bool EastRoad(West.Road r) => West.LaRoads.Contains(r) && r.Box.yMax > 3880 && r.Box.yMax < 4160 && r.Box.xMin > -700 && r.Box.xMax < 480;

        IEnumerator EastRoadTour(Func<string, float, IEnumerator> snap, Action<string> note)
        {
            var land = Abroad.Coast; westSteps.Clear(); westSteps.Push(BuildWest(land)); while (!westWhole && Advance(westSteps)) { } Abroad.Here = land; Save.abroad = "west"; land.Root.gameObject.SetActive(true); You.ResetAll(); You.Grid = null;
            var top = new Vector3(-135, West.TownY, 3776); var at = West.W(top); Abroad.Feet = top.y; You.Place(at, 0); Rig.Mode = CameraRig.View.Overview; Rig.Bounds = Town.CamBounds; WestRush(at, 200); Rig.Snap(); yield return snap("4130-start", 1);
            WestLanes(land, note, r => EastRoad(r)); yield return snap("4131-lanes-checked", 1); Save.minute = 13 * 60; if (!InCar) { MyCar.gameObject.SetActive(true); EnterCar(); } Hud.CloseModal(); Rig.Bounds = Town.CamBounds;
            // Down one ramp, up the river's bed to its end, back the whole way under every bridge, and out on the other bank.
            foreach (bool back in new[] { false, true })
            {
                var l = new List<Vector3> { new Vector3(-135, West.TownY, 3781) }; void To(float x, float z) { var a = l[l.Count - 1]; var b = new Vector3(x, West.RiverBed + 0.05f, z); int n = Mathf.Max(1, Mathf.CeilToInt((b - a).magnitude / 4)); for (int i = 1; i <= n; i++) l.Add(Vector3.Lerp(a, b, i / (float)n)); }
                l.AddRange(West.RiverRamp(false)); To(-300, 3829); To(-680, 3830); To(-694, 3836); To(-694, 3856); To(-680, 3861); To(40, 3861); var up = West.RiverRamp(true); up.Reverse(); To(up[0].x - 12, up[0].z); l.AddRange(up); l.Add(new Vector3(140, West.TownY, 3906)); if (back) l.Reverse(); var line = new List<Vector3>(); foreach (var p in l) if (line.Count == 0 || (West.W(p) - line[line.Count - 1]).magnitude > 2.5f) line.Add(West.W(p));
                int bumps = 0; string where = ""; void Bump(float v) { bumps++; if (where.Length < 200) { var q = West.S(MyCar.transform.position.x, MyCar.transform.position.z); where += $" {q.x:0},{q.y:0}"; } } Abroad.Feet = line[0].y; MyCar.Stop(); MyCar.transform.SetPositionAndRotation(line[0] + Vector3.up * 0.05f, Quaternion.LookRotation(Flat(line[2] - line[0]))); Rig.Snap(); WestRush(MePos, 200); yield return null; MyCar.Bumped += Bump; var run = new WestRun(); float low = 99; Rig.Cam.enabled = false; yield return WestFollow(line, 12, run, snap, null, s => { if (s.Contains("stuck")) note(s); low = Mathf.Min(low, MyCar.transform.position.y); }); Rig.Cam.enabled = true; MyCar.Bumped -= Bump; float left = Flat(MyCar.transform.position - line[line.Count - 1]).magnitude, off = Mathf.Abs(MyCar.transform.position.y - line[line.Count - 1].y);
                note($"{(run.Hops == 0 && bumps == 0 && left < 12 && off < 1 ? "PASS" : "FAIL")}  drive through the river{(back ? " back" : "")}: {run.Moved:0} m in {run.Clock:0} s, stuck {run.Hops}, bumps {bumps}{where}, {left:0} m short of the end, {off:0.0} m off its height"); yield return snap("4132-river" + (back ? "-back" : ""), 1);
            }
            yield return WestDrives(snap, note, r => EastRoad(r)); note(WestWhole());
        }
    }
}
