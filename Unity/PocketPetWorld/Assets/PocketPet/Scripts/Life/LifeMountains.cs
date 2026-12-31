using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Steamboat Springs and Breckenridge for the player: their places on the map, the people on their sidewalks, and their test tours
    /// ("westmountains", "westmountains2" and "westmountains3": pictures 2500-2559; "westmountainroads": every wall, lane and edge, and the long drives).
    public partial class Life
    {
        static void MountainSpots(Action<string, float, float, float, float> spot)
        {
            const float T = West.TownY; void S(string n, float x, float z, float yaw, float up = 0) => spot(n, x, T + up, z, yaw);
            S("Steamboat Springs", -5009.5f, 5700, 0); S("Routt County Courthouse", -5009.5f, 5875, 270); S("Howelsen Hill", -4816, 5580, 90); S("Gondola Square", -4818, 6480, 90); S("The Old Barn", -5046, 6640, 270); S("Hot Springs", -5752, 5574, 270, 36); S("Fish Creek Falls", -5584, 6494, 270, 26);
            S("Breckenridge", -4170, 8009.5f, 90); S("Blue River Plaza", -4270, 7990, 180); S("Peak 8", -4520, 7762, 180); S("Peak 9", -3720, 7762, 180); S("Maggie Pond", -3588, 7784, 135); S("Boreas Pass", -3458, 8822, 180, 65); S("High Lonesome", -4072, 7074, 180, West.LonesomeUp);
        }

        /// The sidewalks of the two towns; nobody walks out in the deep snow.
        static void MountainWalks(West.Cell c, Action<float, float, Vector3[]> walk)
        {
            if (c.Kind == West.Lot.Alpine) return; const float T = West.TownY; var r = c.R; float busy = c.Busy || c.Kind == West.Lot.Keep ? 1.6f : c.Kind == West.Lot.Homes ? 0.3f : 0.8f;
            if (c.X0 > 2) walk(0.5f, busy, new[] { new Vector3(r.xMin - 1.3f, T, r.yMin), new Vector3(r.xMin - 1.3f, T, r.yMax) }); if (c.X1 > 2) walk(0.5f, busy, new[] { new Vector3(r.xMax + 1.3f, T, r.yMin), new Vector3(r.xMax + 1.3f, T, r.yMax) });
            if (c.Z0 > 2) walk(0.4f, busy, new[] { new Vector3(r.xMin, T, r.yMin - 1.2f), new Vector3(r.xMax, T, r.yMin - 1.2f) }); if (c.Z1 > 2) walk(0.4f, busy, new[] { new Vector3(r.xMin, T, r.yMax + 1.2f), new Vector3(r.xMax, T, r.yMax + 1.2f) });
        }

        /// Is the camera up in the mountains of the West? Light snow falls there.
        bool InWestSnow(Vector3 cam) { if (Abroad.Here == null || Abroad.Here.Id != "west" || Inside) return false; var s = West.S(cam.x, cam.z); return s.y > 4500 && s.x < -2700; }

        // ---------- Tests ----------

        static (string, float, bool, Vector3, Vector3, float)[] MountainViews(string tour)
        {
            (string, float, bool, Vector3, Vector3, float) At(string name, float x, float z, float tx, float ty, float tz, float fov = 68, float hour = 13) => (name, hour, false, new Vector3(x, 1.7f, z), new Vector3(tx, ty, tz), fov);
            (string, float, bool, Vector3, Vector3, float) Up(string name, float x, float y, float z, float tx, float ty, float tz, float hour = 13) => (name, hour, true, new Vector3(x, y, z), new Vector3(tx, ty, tz), 62);
            return tour == "westmountains" ? new[]
            {
                At("2500-us40-climb", -4152, 4270, -4260, 40, 4560), At("2501-chain-law", -4300, 4612, -4500, 6, 4760), At("2502-into-steamboat", -4996, 5110, -5000, 14, 5300), At("2503-lincoln-ave", -5009, 5490, -4992, 8, 5640), At("2504-lincoln-close", -5009, 5600, -5030, 4, 5625, 74), At("2505-lincoln-other-side", -4990, 5700, -4970, 5, 5730, 74), At("2506-courthouse", -4992, 5862, -5042, 9, 5876, 78), At("2507-lincoln-to-howelsen", -5004, 5555, -4700, 40, 5566),
                At("2508-yampa-street", -4932, 5700, -4945, 6, 5800), At("2509-howelsen-bridge", -4926, 5558, -4640, 40, 5566), Up("2510-river", -4880, 19.2f, 5600, -4880, 17, 5800), At("2511-oak-street", -5082, 5330, -5095, 6, 5440), At("2512-pine-homes", -5164, 5500, -5185, 5, 5560), At("2513-home-close", -5166, 5700, -5190, 4, 5712, 74), At("2514-ski-jumps", -4790, 5545, -4600, 24, 5550, 74), Up("2515-jumps-above", -4720, 70, 5420, -4590, 60, 5570), At("2516-howelsen-lodge", -4838, 5590, -4806, 7, 5618, 78), At("2517-howelsen-chair", -4800, 5648, -4700, 14, 5640, 76),
                Up("2518-steamboat-above", -4700, 150, 5300, -5060, 18, 5760), At("2519-lincoln-night", -5009, 5490, -4992, 8, 5640, 68, 21.4f),
            } : tour == "westmountains2" ? new[]
            {
                At("2520-gondola-square", -4840, 6480, -4776, 10, 6470, 80), At("2521-gondola-station", -4800, 6462, -4774, 6, 6434, 78), Up("2522-gondola-ride", -4640, 60, 6428, -4776, 18, 6440), Up("2523-werner-above", -4960, 120, 6300, -4500, 110, 6480), At("2524-lift-line", -4700, 6518, -4560, 60, 6530), At("2525-old-barn", -5034, 6612, -5092, 5, 6642, 74), At("2526b-springs-path", -5757, 5566, -5775, 1, 5564, 74); At("2526c-springs-fire", -5757, 5558, -5764, 1, 5550, 74); At("2529b-falls-tables", -5583, 6494, -5600, 3, 6480, 74); At("2526-hot-springs", -5748, 5572, -5782, 1, 5570, 78), At("2527-springs-close", -5764, 5560, -5778, 1, 5552, 70), At("2528-springs-night", -5750, 5580, -5780, 1, 5566, 78, 20.5f), At("2529-falls", -5594, 6494, -5626, 12, 6494, 80), At("2530-falls-road", -5570, 6482, -5620, 14, 6492, 72),
                At("2531-valley-snow", -5400, 6000, -5100, 10, 5800), At("2532-aspens", -5600, 6200, -5650, 6, 6260), Up("2533-hot-springs-above", -5680, 100, 5480, -5770, 52, 5574), At("2534-rabbit-ears", -5290, 7360, -5340, 6, 7560), At("2535-summit", -5338, 7480, -5320, 8, 7640), Up("2536-pass-above", -4900, 190, 7200, -5300, 60, 7500), Up("2537-steamboat-dusk", -5240, 60, 6200, -4900, 30, 5700, 19.3f), Up("2539-high-lonesome", -4044, 252, 7158, -4072, 229, 7050), At("2539b-lodge-gate", -4072, 7100, -4072, 6, 7056, 74), At("2538-gondola-night", -4840, 6480, -4776, 10, 6470, 80, 21), Up("2539-whole-steamboat", -5900, 330, 4900, -4900, 30, 6000),
            } : new[]
            {
                At("2540-breck-main-street", -4070, 8009, -4220, 7, 7994), At("2541-breck-close", -4140, 7991, -4165, 4, 8013, 74), At("2542-breck-peaks", -4180, 8009, -4170, 70, 7300), At("2543-blue-river-plaza", -4270, 7996, -4270, 8, 7960, 80), At("2544-plaza-night", -4270, 7996, -4270, 8, 7960, 80, 21), At("2545-ridge-street", -4070, 8080, -4180, 6, 8088), At("2546-french-homes", -4070, 8160, -4150, 5, 8180), At("2547-peak-8", -4520, 7800, -4520, 12, 7730, 80), At("2548-superchair", -4490, 7712, -4474, 24, 7560, 76), At("2549-peak-9", -3720, 7800, -3720, 12, 7730, 80),
                At("2550-maggie-pond", -3592, 7788, -3530, 1, 7744, 78), At("2551-pond-night", -3592, 7788, -3530, 1, 7744, 78, 20.6f), At("2552-boreas", -3458, 8840, -3440, 3, 8874, 78), At("2553-boreas-view", -3458, 8800, -4000, -40, 7800, 72), At("2554-park-ave", -4300, 7911, -4440, 6, 7918), Up("2555-breck-above", -3700, 170, 8450, -4200, 20, 7900), Up("2556-peaks-above", -4170, 90, 8150, -4170, 90, 7300), Up("2557-breck-dusk", -3900, 60, 8300, -4300, 40, 7700, 19.3f), At("2558-main-night", -4070, 8009, -4220, 7, 7994, 68, 21.4f), At("2559-hoosier-pass", -2800, 7705, -2620, 4, 7510),
            };
        }

        void MountainChecks(WestWalkTest walk, Action<string> note)
        {
            const float T = West.TownY; void Go(string what, params Vector3[] line) { WestRush(West.W(line[0])); walk(what, 1, line); } Vector3 G(float x, float z) => V3(x, West.Ground(x, z), z);
            if (OnlyShots == "westmountains") { Go("Lincoln Avenue", V3(-5009.5f, T, 5665), V3(-5009.5f, T, 5725)); Go("over the Howelsen bridge", V3(-4935, T, 5560), V3(-4830, T, 5560)); Go("up Howelsen Hill", G(-4776, 5530), G(-4700, 5530)); }
            else if (OnlyShots == "westmountains2") { Go("Gondola Square", V3(-4840, T, 6480), V3(-4786, T, 6480)); Go("to the hot springs", G(-5745, 5572), G(-5764, 5572)); Go("out to the falls", G(-5580, 6494), G(-5600, 6494)); }
            else { Go("Main Street", V3(-4205, T, 8009.5f), V3(-4135, T, 8009.5f)); Go("into the plaza", V3(-4270, T, 7994), V3(-4258, T, 7990)); Go("out on the ice", V3(-3592, T, 7786), V3(-3540, T, 7750)); Go("up Peak 8", G(-4520, 7720), G(-4520, 7600)); }
            foreach (var s in Abroad.Coast.Spots) { var q = West.S(s.at.x, s.at.z); if (!West.InMountains(q.x, q.y) || (OnlyShots == "westmountains" ? q.y > 6200 || q.x < -5300 : OnlyShots == "westmountains2" ? q.y > 7000 || q.y < 6200 && q.x > -5300 : q.y < 7000)) continue; WestRush(s.at); Abroad.Feet = s.at.y; note($"{(Town.Walkable(s.at) ? "PASS" : "FAIL")}  map spot {s.name}"); }
        }

        IEnumerator MountainRoadTour(Func<string, float, IEnumerator> snap, Action<string> note)
        {
            var land = Abroad.Coast; westSteps.Clear(); westSteps.Push(BuildWest(land)); while (!westWhole && Advance(westSteps)) { } Abroad.Here = land; Save.abroad = "west"; land.Root.gameObject.SetActive(true); You.ResetAll(); You.Grid = null; var at = West.W(West.LincolnX + 4, West.TownY, 5600); Abroad.Feet = at.y; You.Place(at, 0); Rig.Mode = CameraRig.View.Overview; Rig.Snap();
            yield return snap("2560-start", 1); yield return WestWalls(land, note, snap, 4); yield return snap("2561-walls-checked", 1); WestLanes(land, note, 4); yield return snap("2562-lanes-checked", 1); WestClosed(land, note, 4); yield return snap("2563-edges-checked", 1);
            Save.minute = 13 * 60; if (!InCar) { MyCar.gameObject.SetActive(true); EnterCar(); } Hud.CloseModal(); Rig.Bounds = Town.CamBounds; yield return WestDrives(snap, note, r => West.Region(r) == 4 && (r.Main && r.Len > 500 || West.MtPass.Contains(r))); note(WestWhole());
        }
    }
}
