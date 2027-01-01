using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Texas for the player: its places on the map, the people on its sidewalks, and its test tours ("westtexas", "westtexas2" and
    /// "westtexas3": pictures 2400-2459; "westtexasroads": every wall, lane and edge, and the long drives).
    public partial class Life
    {
        static void TexasSpots(Action<string, float, float, float, float> spot)
        {
            const float T = West.TownY; void S(string n, float x, float z, float yaw) => spot(n, x, T, z, yaw);
            S("Fort Worth Stockyards", -649, 6720, 0); S("Cowtown Coliseum", -652, 6764, 270); S("Big Buck's Honky-Tonk", -512, 6894, 270); S("Sundance Square", -131, 6630, 270); S("Tarrant County Courthouse", -371.5f, 6630, 270); S("Reunion Tower", -20, 7930, 270); S("Emerald Tower", -131, 8200, 270); S("Eyeball Plaza", -131, 8604, 270);
            S("Woodall Park", -374, 8340, 270); S("Deep Ellum", -248.5f, 9040, 0); S("State Fair of Texas", 0, 9272, 0); S("Frontier Flags", -529, 7331, 0); S("Lone Star Stadium", -24, 7445, 270); S("Lazy T Ranch", -1286, 4770, 90); S("Cedar Gap", -1308.7f, 5526, 0); S("Oil Field", -1322, 5050, 270); S("Lake Worth Dock", -1946, 5600, 270); S("Friday Night Field", -1290, 5735, 90); S("Longhorn Drive", -232, 5715, 270);
        }

        /// The sidewalks of the two cities and of Cedar Gap. Nobody walks out on the range.
        static void TexasWalks(West.Cell c, Action<float, float, Vector3[]> walk)
        {
            if (c.Kind == West.Lot.Range) return; const float T = West.TownY; var r = c.R; float busy = c.Kind == West.Lot.Tall ? 1.8f : c.Kind == West.Lot.Homes ? 0.3f : c.Kind == West.Lot.Arts ? 1.5f : 0.9f;
            if (c.X0 > 2) walk(0.5f, busy, new[] { new Vector3(r.xMin - 1.3f, T, r.yMin), new Vector3(r.xMin - 1.3f, T, r.yMax) }); if (c.X1 > 2) walk(0.5f, busy, new[] { new Vector3(r.xMax + 1.3f, T, r.yMin), new Vector3(r.xMax + 1.3f, T, r.yMax) });
            if (c.Z0 > 2) walk(0.4f, busy * 0.5f, new[] { new Vector3(r.xMin, T, r.yMin - 1.2f), new Vector3(r.xMax, T, r.yMin - 1.2f) }); if (c.Z1 > 2) walk(0.4f, busy * 0.5f, new[] { new Vector3(r.xMin, T, r.yMax + 1.2f), new Vector3(r.xMax, T, r.yMax + 1.2f) });
        }

        // ---------- Tests ----------

        static (string, float, bool, Vector3, Vector3, float)[] TexasViews(string tour)
        {
            (string, float, bool, Vector3, Vector3, float) At(string name, float x, float z, float tx, float ty, float tz, float fov = 68, float hour = 13) => (name, hour, false, new Vector3(x, 1.7f, z), new Vector3(tx, ty, tz), fov);
            (string, float, bool, Vector3, Vector3, float) Up(string name, float x, float y, float z, float tx, float ty, float tz, float hour = 13) => (name, hour, true, new Vector3(x, y, z), new Vector3(tx, ty, tz), 62);
            return tour == "westtexas" ? new[]
            {
                Up("2400-river-bridge", 4, 20.4f, 3780, 0, 18, 3900), Up("2401-bridge-side", 60, 26, 3790, 0, 16, 3850), At("2402-state-line", 4, 4150, 0, 5, 4400), At("2403-ranch-road", -400, 4703, -700, 3, 4698), At("2404-bluebonnets", -600, 4730, -640, 1, 4790), At("2405-ranch-gate", -1296, 4770, -1200, 4, 4780, 72), At("2406-ranch-house", -1190, 4776, -1150, 3, 4830, 72), At("2407-barn", -1050, 4790, -1030, 6, 4840, 72), At("2408-horses", -1028, 4914, -1031, 1.2f, 4940),
                Up("2409-ranch-above", -1330, 90, 4700, -1080, 18, 4900), At("2410-pump-jacks", -1400, 4790, -1470, 3, 4830), At("2411-derrick", -1560, 5260, -1600, 22, 5322, 74), Up("2412-oil-above", -1300, 110, 4700, -1620, 18, 5050), At("2413-cedar-gap", -1303, 5450, -1296, 5, 5560), At("2414-cedar-gap-light", -1320, 5492, -1290, 5, 5510), At("2415-friday-field", -1204, 5684, -1202, 4, 5780, 76), At("2416-friday-night", -1215, 5690, -1190, 6, 5790, 76, 21.3f), At("2417-lake-dock", -1952, 5600, -2050, 0, 5594), At("2418-pasture", -246, 5715, -400, 1.5f, 5720), At("2419-longhorns-close", -330, 5700, -345, 1.4f, 5712, 60),
            } : tour == "westtexas2" ? new[]
            {
                At("2420-fort-worth-from-road", 4, 6060, -80, 40, 6500), At("2421-lancaster-ave", 4, 6310, -5, 6, 6420), At("2422-main-street", -30, 6700, -300, 12, 6702), At("2423-courthouse", -330, 6632, -430, 18, 6630, 76), At("2424-sundance", -134, 6600, -200, 4, 6640, 76), At("2425-stockyards-sign", -640, 6680, -640, 7, 6720, 70), At("2426-exchange-ave", -636, 6735, -644, 5, 6860), At("2427-coliseum", -636, 6764, -700, 8, 6765, 78), At("2428-honky-tonk", -490, 6895, -540, 7, 6895, 78), At("2429-pens", -720, 6838, -735, 1.4f, 6870),
                At("2430-honky-tonk-night", -490, 6895, -540, 7, 6895, 78, 21.5f), Up("2431-fort-worth-above", 130, 170, 6250, -330, 20, 6650), Up("2432-stockyards-above", -480, 90, 6640, -680, 18, 6830), At("2433-stadium", -20, 7400, -180, 26, 7445, 76), Up("2434-stadium-above", 80, 130, 7250, -185, 30, 7445), At("2435-arch-bridge", 5, 7480, 0, 45, 7700, 76), Up("2436-arch-side", 190, 34, 7600, 0, 50, 7700), Up("2437-arch-dusk", 4, 20, 7560, 0, 50, 7700, 19.3f), At("2438-trinity-low", -1296, 7560, -1300, 1, 7800), Up("2439-river", -400, 60, 7560, -100, 14, 7720),
            } : new[]
            {
                At("2440-reunion-tower", -6, 7900, -62, 110, 7936, 88), At("2441-west-end", -122, 8010, -128, 7, 8110), At("2442-main-st-dallas", -116, 8180, -124, 26, 8330), At("2443-emerald-up", -130, 8160, -180, 170, 8200, 84), At("2444-prism", -250, 8290, -300, 100, 8340, 84), At("2445-prism-pools", -262, 8284, -300, 3, 8300), At("2446-eyeball", -140, 8610, -180, 5, 8620, 70), At("2447-woodall-park", -372, 8330, -430, 4, 8345, 74), At("2448-uptown", -484, 8480, -492, 8, 8620), At("2449-deep-ellum", -236, 8980, -244, 6, 9090),
                At("2450-fair-gate", 0, 9258, 0, 8, 9300, 74), At("2451-midway", 3, 9290, 0, 7, 9400), At("2452-cowboy", 6, 9392, 0, 9, 9372, 80), At("2453-fair-wheel", 12, 9456, -20, 32, 9505, 84), Up("2454-dallas-skyline", 60, 60, 7560, -190, 90, 8250), Up("2455-dallas-above", 170, 260, 7900, -330, 30, 8500), Up("2456-dallas-night", 60, 60, 7560, -190, 90, 8250, 21.5f), At("2457-main-st-night", -116, 8180, -124, 26, 8330, 68, 21.5f), Up("2458-fair-dusk", 90, 40, 9280, -20, 30, 9480, 19.4f), Up("2459-texas-from-above", 700, 700, 5600, -500, 0, 7600),
            };
        }

        void TexasChecks(WestWalkTest walk, Action<string> note)
        {
            const float T = West.TownY; void Go(string what, params Vector3[] line) { WestRush(West.W(line[0])); walk(what, 1, line); }
            if (OnlyShots == "westtexas") { Go("over the river bridge", V3(11.5f, T, 3780), V3(11.5f, T, 3930)); Go("in at the ranch gate", V3(-1296, T, 4770), V3(-1200, T, 4770)); Go("out on the dock", V3(-1950, T, 5600), V3(-1990, T, 5600)); }
            else if (OnlyShots == "westtexas2") { Go("under the Stockyards sign", V3(-642, T, 6700), V3(-642, T, 6800)); Go("Sundance Square", V3(-131, T, 6612), V3(-190, T, 6612)); Go("over the arch bridge", V3(11.5f, T, 7580), V3(11.5f, T, 7820)); }
            else { Go("Main Street", V3(-129, T, 8145), V3(-129, T, 8255)); Go("through the fair", V3(0, T, 9262), V3(0, T, 9350)); Go("Deep Ellum", V3(-248.5f, T, 8985), V3(-248.5f, T, 9095)); }
            foreach (var s in Abroad.Coast.Spots) { float z = West.S(s.at.x, s.at.z).y; if (z < West.TxFrom || West.InMountains(West.S(s.at.x, s.at.z).x, z) || (OnlyShots == "westtexas" ? z > 6200 : OnlyShots == "westtexas2" ? z < 6200 || z > 7850 : z < 7850)) continue; WestRush(s.at); Abroad.Feet = s.at.y; note($"{(Town.Walkable(s.at) ? "PASS" : "FAIL")}  map spot {s.name}"); }
        }

        IEnumerator TexasRoadTour(Func<string, float, IEnumerator> snap, Action<string> note)
        {
            var land = Abroad.Coast; westSteps.Clear(); westSteps.Push(BuildWest(land)); while (!westWhole && Advance(westSteps)) { } Abroad.Here = land; Save.abroad = "west"; land.Root.gameObject.SetActive(true); You.ResetAll(); You.Grid = null; var at = West.W(4, West.TownY, 6200); Abroad.Feet = at.y; You.Place(at, 0); Rig.Mode = CameraRig.View.Overview; Rig.Snap();
            yield return snap("2460-start", 1); yield return WestWalls(land, note, snap, 3); yield return snap("2461-walls-checked", 1); WestLanes(land, note, 3); yield return snap("2462-lanes-checked", 1); WestClosed(land, note, 3); yield return snap("2463-edges-checked", 1);
            Save.minute = 13 * 60; if (!InCar) { MyCar.gameObject.SetActive(true); EnterCar(); } Hud.CloseModal(); Rig.Bounds = Town.CamBounds; yield return WestDrives(snap, note, r => West.Region(r) == 3 && r.Main && r.Len > 1000); note(WestWhole());
        }
    }
}
