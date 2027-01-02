using System;
using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// Ocean Park, Venice as far as Lincoln and Marina del Rey: tour "westmarina", pictures 3800-3825; "westmarinaroads" drives them.
    public partial class Life
    {
        static (string, float, bool, Vector3, Vector3, float)[] MarinaViews()
        {
            (string, float, bool, Vector3, Vector3, float) At(string name, float x, float z, float tx, float tz, float ty = 3, float hour = 13, float up = 1.7f) => (name, hour, true, new Vector3(x, West.Ground(x, z) + up, z), new Vector3(tx, West.Ground(tx, tz) + ty, tz), 72);
            (string, float, bool, Vector3, Vector3, float) Up(string name, float x, float y, float z, float tx, float ty, float tz, float hour = 13) => (name, hour, true, new Vector3(x, y, z), new Vector3(tx, ty, tz), 64);
            return new[]
            {
                At("3800-2nd-into-main", 84, 141, 150, 138), At("3801-main-shops", 190, 141, 260, 136), At("3802-main-down-the-hill", 300, 141, 400, 140), At("3803-main-back-up", 452, 142, 340, 138), At("3804-main-to-abbot-kinney", 440, 147, 540, 144),
                At("3805-ocean-view-park", 372, 108, 430, 92), At("3806-ocean-park-homes", 287, 200, 306, 250), At("3807-marine-street", 379, 190, 388, 260), At("3808-pico", 137, 300, 130, 200), At("3809-4th-down-the-hill", 300, 295, 400, 292), At("3810-lincoln-down-the-hill", 300, 494, 400, 490),
                At("3811-rose-from-abbot", 523, 180, 520, 290), At("3812-4th-avenue-venice", 620, 295, 720, 290), At("3813-6th-avenue", 720, 387, 830, 392), At("3814-lincoln-venice", 760, 494, 870, 488), At("3815-venice-blvd", 903, 250, 898, 350), At("3816-dell-to-4th", 990, 250, 990, 300),
                At("3817-washington-from-the-beach", 1079, 20, 1073, 120), At("3818-village", 1098, 160, 1096, 260, 4), At("3819-promenade", 1106, 138, 1180, 180), At("3820-lighthouse", 1106, 262, 1097, 245, 8), At("3821-east-quay", 1150, 357, 1210, 340, 3), At("3822-marina-evening", 1108, 352, 1200, 250, 4, 19.2f), At("3823-admiralty", 1100, 387, 1200, 390),
                Up("3824-marina-from-above", 1010, 90, 60, 1190, 0, 260), Up("3825-ocean-park-from-above", 90, 110, 30, 340, 5, 320), Up("3826-venice-from-above", 480, 100, 560, 800, 0, 260), At("3827-end-wall", 1296, 60, 1300, 10), At("3828-marina-night", 1106, 200, 1200, 260, 4, 22), At("3829-boardwalk-end", 1180, -6, 1290, -8),
                At("3830-fishing-pier-foot", 1077, 4, 1075, -60, 4), Up("3831-fishing-pier-deck", 1076, 6.1f, -60, 1075, 5, -300), Up("3832-fishing-pier-head", 1073, 6.1f, -300, 1079, 5, -330), Up("3833-fishing-pier-back", 1070, 6.1f, -331, 1076, 5, -200, 17.8f), At("3834-fishing-pier-from-the-sand", 1040, -100, 1080, -260), Up("3835-fishing-pier-from-above", 1140, 45, -380, 1070, 0, -200),
            };
        }
        static bool MarinaRoad(West.Road r) => r == West.Main || r == West.FourthHill || r == West.LincolnHill || r == West.Marine || r == West.Dell || r == West.Pacific || r == West.Abbot || West.LaRoads.Contains(r) && r.Box.xMax > 104 && r.Box.yMax < 495 && r.Box.yMin < 480 || r.Flat && r.P.Count > 0 && Mathf.Abs(r.P[0].y) < 0.1f && r.Name == "Lincoln Blvd";

        IEnumerator MarinaRoadTour(Func<string, float, IEnumerator> snap, Action<string> note)
        {
            var land = Abroad.Coast; westSteps.Clear(); westSteps.Push(BuildWest(land)); while (!westWhole && Advance(westSteps)) { } Abroad.Here = land; Save.abroad = "west"; land.Root.gameObject.SetActive(true); You.ResetAll(); You.Grid = null;
            var top = new Vector3(215, West.TownY, 141); var at = West.W(top); Abroad.Feet = top.y; You.Place(at, 0); Rig.Mode = CameraRig.View.Overview; Rig.Bounds = Town.CamBounds; WestRush(at, 200); Rig.Snap(); yield return snap("3840-start", 1);
            WestLanes(land, note, r => MarinaRoad(r)); yield return snap("3841-lanes-checked", 1);
            Save.minute = 13 * 60; if (!InCar) { MyCar.gameObject.SetActive(true); EnterCar(); } Hud.CloseModal(); Rig.Bounds = Town.CamBounds; yield return WestDrives(snap, note, MarinaRoad); note(WestWhole());
        }
    }
}
