using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Echo Park and the streets north of downtown: tour "westnorth", pictures 4190 on; "westnorthroads" checks every lane there and drives them both ways.
    public partial class Life
    {
        static (string, float, bool, Vector3, Vector3, float)[] NorthViews()
        {
            var l = new List<(string, float, bool, Vector3, Vector3, float)>(); int n = 4190; const float T = West.TownY; void P(string name, float hour, float x, float y, float z, float tx, float ty, float tz, float fov = 72) => l.Add((n++ + "-" + name, hour, true, new Vector3(x, T + y, z), new Vector3(tx, T + ty, tz), fov));
            P("lake-and-skyline", 13, -965, 1.8f, 3300, -860, 6, 3268); P("lake-sign", 13, -783, 1.8f, 3292, -796, 1.5f, 3280); P("fountains", 13, -875, 1.8f, 3309, -880, 7, 3270); P("boathouse", 13, -858, 1.8f, 3226, -842, 3, 3236); P("boathouse-from-water", 13, -850, 1.8f, 3309, -843, 3, 3240); P("lotus", 13, -1002, 1.7f, 3294, -992, 0.3f, 3275); P("bridge-island", 13, -948, 1.7f, 3308, -958, 2, 3290); P("lady-of-the-lake", 13, -818, 1.7f, 3262, -807, 3, 3272); P("swan-boats", 13, -925, 1.7f, 3232, -918, 1, 3262); P("lake-from-above", 13, -1075, 60, 3200, -900, 0, 3275, 64); P("lake-night", 20.5f, -965, 1.8f, 3300, -860, 6, 3268); P("boathouse-night", 20.5f, -862, 1.8f, 3225, -842, 3, 3236);
            P("echo-park-ave", 13, -690, 1.8f, 3331, -760, 3, 3326); P("shops", 13, -776, 1.8f, 3262, -762, 4, 3285); P("flats", 13, -776, 1.8f, 3360, -760, 5, 3385); P("homes-echo", 13, -850, 1.8f, 3334, -870, 3, 3350); P("homes-baxter", 13, -980, 1.8f, 3436, -1000, 3, 3422); P("broadway-shops", 13, -700, 1.8f, 3444, -730, 4, 3455); P("spring-arts", 13, -700, 1.8f, 3666, -730, 4, 3650); P("homes-main", 13, -850, 1.8f, 3553, -872, 3, 3568);
            P("elysian-palms", 13, -912, 1.8f, 3460, -914, 6, 3540); P("elysian-park", 13, -980, 1.8f, 3470, -978, 2, 3520); P("elysian-sign", 13, -960, 1.8f, 3668, -965, 2, 3655); P("toward-downtown", 13, -900, 1.8f, 3442, -600, 30, 3440); P("north-from-above", 13, -1120, 120, 3720, -860, 0, 3420, 64); P("north-night-above", 21, -1120, 90, 3720, -860, 0, 3420, 64); return l.ToArray();
        }
        static bool NorthRoad(West.Road r) => West.LaRoads.Contains(r) && r.Box.xMin < -700 && r.Box.xMin > -1060 && r.Box.xMax < -640 && r.Box.yMin > 3200 && r.Box.yMax < 3700;

        IEnumerator NorthRoadTour(Func<string, float, IEnumerator> snap, Action<string> note)
        {
            var land = Abroad.Coast; westSteps.Clear(); westSteps.Push(BuildWest(land)); while (!westWhole && Advance(westSteps)) { } Abroad.Here = land; Save.abroad = "west"; land.Root.gameObject.SetActive(true); You.ResetAll(); You.Grid = null;
            var top = new Vector3(-780, West.TownY, 3385); var at = West.W(top); Abroad.Feet = top.y; You.Place(at, 0); Rig.Mode = CameraRig.View.Overview; Rig.Bounds = Town.CamBounds; WestRush(at, 200); Rig.Snap(); yield return snap("4220-start", 1);
            WestLanes(land, note, r => NorthRoad(r)); yield return snap("4221-lanes-checked", 1); Save.minute = 13 * 60; if (!InCar) { MyCar.gameObject.SetActive(true); EnterCar(); } Hud.CloseModal(); Rig.Bounds = Town.CamBounds; yield return WestDrives(snap, note, r => NorthRoad(r)); note(WestWhole());
        }
    }
}
