using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Inglewood and the airport: tour "westsouthbay", pictures 4000-4036; "westsouthroads" checks every lane there and drives the long ones.
    public partial class Life
    {
        static (string, float, bool, Vector3, Vector3, float)[] SouthBayViews()
        {
            var l = new List<(string, float, bool, Vector3, Vector3, float)>(); int n = 4000; const float T = West.TownY; void P(string name, float hour, float x, float y, float z, float tx, float ty, float tz, float fov = 72) => l.Add((n++ + "-" + name, hour, true, new Vector3(x, T + y, z), new Vector3(tx, T + ty, tz), fov));
            void Ride(West.Road r, string name, float s, float ahead = 32, float hour = 13) { var p = r.At(s, out _); var d = r.Dir(s); d.y = 0; d.Normalize(); l.Add((n++ + "-" + name, hour, true, p + new Vector3(d.z * 2.7f, 2.1f, -d.x * 2.7f), r.At(s + ahead, out _) + Vector3.up * 1.8f, 72)); }
            Ride(West.Jefferson, "jefferson-up", 30); Ride(West.Jefferson, "jefferson-bend", 260); Ride(West.WorldWay, "world-way-in", 18); Ride(West.WorldWay, "world-way-terminals", 110); Ride(West.WorldWay, "world-way-far-end", 185); Ride(West.WorldWay, "world-way-out", 330);
            P("lax-letters", 13, 1130, 1.8f, 1052, 1130, 7, 1000); P("lax-gate-night", 21.5f, 1130, 2, 1048, 1130, 9, 985); P("theme-building", 13, 1112, 1.7f, 893, 1131, 11, 858); P("theme-building-night", 21, 1152, 1.7f, 894, 1129, 11, 858); P("control-tower", 13, 1160, 1.7f, 872, 1130, 24, 905, 78); P("terminal-front", 13, 1091, 1.8f, 1010, 1078, 5, 965); P("terminal-hall", 13, 1076, 1.7f, 994, 1066, 2.6f, 962); P("terminal-hall-windows", 13, 1066, 1.7f, 950, 1050, 2, 985); P("apron", 13, 1000, 2, 1008, 1050, 3, 930); P("hangars", 13, 975, 2, 1002, 905, 8, 850); P("lax-from-above", 13, 1230, 95, 1130, 1110, 0, 880, 64); P("century-blvd", 13, 1127, 2, 1180, 1131, 6, 1020); P("century-hotels", 13, 1133, 2, 1300, 1127, 12, 1420);
            P("runway-from-imperial", 13, 1283, 2, 1500, 1344, 2, 1700); P("runway-from-above", 13, 1230, 70, 2560, 1350, 0, 1700, 60); P("runway-night", 21.5f, 1283, 3, 1900, 1352, 0, 1500);
            P("burger-stand", 13, 1124, 1.8f, 1232, 1095, 5, 1206); P("burger-inside", 13, 1095.5f, 1.7f, 1219, 1092, 1.8f, 1206); P("burger-night", 21, 1126, 1.8f, 1184, 1096, 6, 1208);
            P("forum", 13, 713, 1.8f, 2374, 774, 9, 2430); P("forum-night", 21, 842, 2, 2380, 774, 9, 2430); P("stadium", 13, 1126, 1.8f, 2236, 1000, 16, 2350); P("stadium-gate", 13, 996, 1.8f, 2250, 996, 11, 2300); P("stadium-field", 13, 1012, 1.8f, 2316, 984, 12, 2395); P("stadium-seats", 13, 980, 1.8f, 2345, 1040, 9, 2372); P("stadium-from-above", 13, 830, 90, 2200, 1000, 10, 2360, 64); P("stadium-night", 21, 858, 3, 2240, 990, 16, 2360);
            P("hollywood-park", 13, 1140, 1.8f, 2240, 1200, 5, 2330); P("casino", 13, 1172, 1.8f, 2366, 1198, 7, 2400); P("casino-night", 21, 1186, 1.8f, 2360, 1200, 8, 2400); P("stadium-field-night", 21, 1012, 1.8f, 2316, 984, 9, 2395);
            P("oil-pumps", 13, 584, 1.8f, 1936, 625, 3, 1890); P("oil-pumps-in", 13, 634, 1.8f, 1900, 600, 3, 1850); P("la-cienega", 13, 640, 2, 1937, 500, 5, 1943); P("market-street", 13, 780, 1.8f, 2073, 900, 4, 2082); P("inglewood-homes", 13, 640, 1.8f, 2290, 700, 3, 2300); P("inglewood-from-above", 13, 500, 130, 1500, 900, 0, 2200, 64); return l.ToArray();
        }
        static bool SouthRoad(West.Road r) => r == West.Jefferson || r == West.WorldWay || West.LaRoads.Contains(r) && r.Box.xMin > 425 && r.Box.xMax < 1300 && r.Box.yMin > 1000 && r.Box.yMax < 2530;

        IEnumerator SouthRoadTour(Func<string, float, IEnumerator> snap, Action<string> note)
        {
            var land = Abroad.Coast; westSteps.Clear(); westSteps.Push(BuildWest(land)); while (!westWhole && Advance(westSteps)) { } Abroad.Here = land; Save.abroad = "west"; land.Root.gameObject.SetActive(true); You.ResetAll(); You.Grid = null;
            var top = new Vector3(1120, West.TownY, 1026); var at = West.W(top); Abroad.Feet = top.y; You.Place(at, 0); Rig.Mode = CameraRig.View.Overview; Rig.Bounds = Town.CamBounds; WestRush(at, 200); Rig.Snap(); yield return snap("4045-start", 1);
            WestLanes(land, note, r => SouthRoad(r)); yield return snap("4046-lanes-checked", 1);
            Save.minute = 13 * 60; if (!InCar) { MyCar.gameObject.SetActive(true); EnterCar(); } Hud.CloseModal(); Rig.Bounds = Town.CamBounds; yield return WestDrives(snap, note, r => SouthRoad(r) && (r.Box.width < 5 || r == West.Jefferson || r == West.WorldWay || r.Name == "Sepulveda Blvd" || r.Name == "La Cienega Blvd" || r.Name == "Crenshaw Blvd")); note(WestWhole());
        }
    }
}
