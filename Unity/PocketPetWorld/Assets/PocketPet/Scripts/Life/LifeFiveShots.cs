using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The "westfive" tour: the High Five from below, from its decks and from above (2470-2489), then your car over every one of
    /// its freeways and ramps, and over the two lines the banker drives in the story.
    public partial class Life
    {
        static (string name, float hour, bool up, Vector3 eye, Vector3 target, float fov)[] FiveViews()
        {
            const float X = West.FiveX, Z = West.FiveZ, T = West.TownY; (string, float, bool, Vector3, Vector3, float) Up(string name, float x, float y, float z, float tx, float ty, float tz, float hour = 13, float fov = 68) => (name, hour, true, new Vector3(x, T + y, z), new Vector3(tx, T + ty, tz), fov);
            (string, float, bool, Vector3, Vector3, float) On(string name, West.Road r, float t, float hour = 13) { var p = r.At(r.Len * t, out _); var q = r.At(Mathf.Min(r.Len - 1, r.Len * t + 60), out _); return (name, hour, true, p + Vector3.up * 1.9f, q + Vector3.up * 1.2f, 68); }
            return new[]
            {
                Up("2470-below", X + 46, 1.7f, Z + 52, X, 17, Z), Up("2471-expressway", X + 210, 1.7f, 8694, X, 12, 8720), Up("2472-dallas-on-ramp", -756, 1.8f, Z + 3, -860, 6, Z + 2), Up("2473-way-in-114", X + 3, 1.8f, 8396, X + 3, 5, 8500),
                On("2474-on-the-75", West.Central.Up, 0.3f), On("2475-on-the-635", West.Lbj.Up, 0.2f), On("2476-top-flyover", FiveRamp(West.Central.Down, West.Lbj.Up), 0.45f), On("2477-third-level", FiveRamp(West.Lbj.Up, West.Central.Up), 0.4f),
                Up("2478-from-above", X + 230, 120, Z - 260, X, 8, Z), Up("2479-from-the-bush", West.BushX + 14, 1.8f, 9100, X, 20, Z), Up("2480-night", X + 170, 62, Z - 190, X, 12, Z, 21.5f), Up("2481-dusk-below", X - 60, 1.7f, Z + 66, X, 18, Z, 19.3f),
            };
        }

        IEnumerator FiveTour(Func<string, float, IEnumerator> snap, Action<string> note)
        {
            foreach (var r in West.FreeRoads) { if (r.P[0].z < West.TxFrom) continue; float top = 0, steep = 0; for (int i = 1; i < r.P.Count; i++) { top = Mathf.Max(top, r.P[i].y - West.TownY); var d = r.P[i] - r.P[i - 1]; steep = Mathf.Max(steep, Mathf.Abs(d.y) / Mathf.Max(0.1f, Flat(d).magnitude)); } note($"{(steep < 0.13f ? "PASS" : "FAIL")}  {r.Name}: {r.Len:0} m, {top:0.0} m up, {steep * 100:0}% at the steepest"); }
            Save.minute = 13 * 60; if (!InCar) { MyCar.gameObject.SetActive(true); EnterCar(); } Hud.CloseModal(); Rig.Bounds = Town.CamBounds; yield return WestDrives(snap, note, r => r.P[0].z > West.TxFrom, true);
            foreach (var (name, line) in new[] { ("the banker's way round", West.Through(West.Central.Up, FiveRight(), West.Lbj.Up)), ("the banker's way over the top", West.Through(West.Central.Down, FiveLeft(), West.Lbj.Up)) })
            {
                MyCar.Stop(); MyCar.transform.SetPositionAndRotation(line[0] + Vector3.up * 0.05f, Quaternion.LookRotation(Flat(line[2] - line[0]))); Rig.Snap(); WestRush(MePos, 200); yield return null; var run = new WestRun(); yield return WestFollow(line, 22, run, snap, null, _ => { if (_.Contains("stuck")) note(_); }); float left = Flat(MyCar.transform.position - line[line.Count - 1]).magnitude;
                note($"{(run.Hops == 0 && left < 12 && Mathf.Abs(MyCar.transform.position.y - line[line.Count - 1].y) < 1 ? "PASS" : "FAIL")}  {name}: {run.Moved:0} m in {run.Clock:0} s, stuck {run.Hops}, {left:0} m short"); yield return snap("2489-" + name.Replace(' ', '-').Replace("'", ""), 1);
            }
        }
    }
}
