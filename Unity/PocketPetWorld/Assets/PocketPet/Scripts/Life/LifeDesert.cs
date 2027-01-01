using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The desert for the player: its places on the map, the measured mile on the dry lake, and its test tours ("westdesert" and
    /// "westdesert2": pictures 2300-2339; "westdesertroads": every wall, lane and edge, and the long drives).
    public partial class Life
    {
        static void DesertSpots(Action<string, float, float, float, float> spot)
        {
            const float T = West.TownY; void S(string n, float x, float z, float yaw) => spot(n, x, T, z, yaw);
            S("Blackbird Airpark", -4166, 1920, 270); S("Palmdale", -3500, 1700, 90); S("The BLVD, Lancaster", -5471.5f, 1700, 90); S("Dry Lake Speedway", -4545, 3700, 270); S("Plane Graveyard", -5775, 2320, 270); S("Poppy Reserve", -5200, 1272, 180); S("Devil's Punchbowl", -3275, 3380, 0); S("Joshua Tree Inn", -4640, 1420, 270);
        }

        /// The sidewalks of the two towns. Out in the open nobody walks.
        static void DesertWalks(West.Cell c, Action<float, float, Vector3[]> walk)
        {
            if (c.Kind == West.Lot.Desert) return; const float T = West.TownY; var r = c.R; float busy = c.Busy ? 0.8f : 0.25f;
            if (c.X0 > 2) walk(0.5f, busy, new[] { new Vector3(r.xMin - 1.3f, T, r.yMin), new Vector3(r.xMin - 1.3f, T, r.yMax) }); if (c.X1 > 2) walk(0.5f, busy, new[] { new Vector3(r.xMax + 1.3f, T, r.yMin), new Vector3(r.xMax + 1.3f, T, r.yMax) }); if (c.Z0 > 2) walk(0.4f, busy * 0.4f, new[] { new Vector3(r.xMin, T, r.yMin - 1.2f), new Vector3(r.xMax, T, r.yMin - 1.2f) });
        }

        // ---------- The measured mile ----------

        float mileFrom, mileTop, mileBest; Vector3 mileLast; bool mileOn;
        /// Drive in at one gate and out at the other: your time and your top speed, and whether it's the best you've done today.
        void MileTick()
        {
            if (Abroad.Here != Abroad.Coast || !InCar || MyCar == null) { mileOn = false; return; } var at = West.S(MePos.x, MePos.z); var was = mileLast; mileLast = new Vector3(at.x, 0, at.y);
            const float A = PocketPet.Town.MileX0, B = PocketPet.Town.MileX1, Z = PocketPet.Town.MileZ; if (at.x < A - 200 || at.x > B + 200 || Mathf.Abs(at.y - Z) > 60) { mileOn = false; return; } if (Mathf.Abs(was.x - at.x) > 60) return;
            bool lane = Mathf.Abs(at.y - Z) < 13, inside = at.x > A && at.x < B, before = was.x > A && was.x < B;
            if (lane && inside && !before) { mileOn = true; mileFrom = Time.time; mileTop = 0; Hud.Say("Measured mile. Flat out!", Hud.Gold, 2); return; }
            if (!mileOn) return; if (!lane) { mileOn = false; Hud.Say("Off the line. Go back and try again.", Hud.Gold, 3); return; } mileTop = Mathf.Max(mileTop, Mathf.Abs(MyCar.Speed)); if (inside) return; mileOn = false; float took = Time.time - mileFrom; if (took < 8) return;
            float mph = mileTop * 2.237f; bool best = mph > mileBest + 0.5f; if (best) mileBest = mph; Hud.Say($"{mph:0} mph top speed, {took:0.0} s{(best ? ". Your best today!" : $". Best today {mileBest:0} mph")}", Hud.Gold, 6);
        }

        // ---------- Tests ----------

        static (string, float, bool, Vector3, Vector3, float)[] DesertViews(string tour)
        {
            const float T = West.TownY; (string, float, bool, Vector3, Vector3, float) At(string name, float x, float z, float tx, float ty, float tz, float fov = 68, float y = 1.7f, float hour = 13) => (name, hour, false, new Vector3(x, y, z), new Vector3(tx, ty, tz), fov);
            (string, float, bool, Vector3, Vector3, float) Up(string name, float x, float y, float z, float tx, float ty, float tz, float hour = 13) => (name, hour, true, new Vector3(x, y, z), new Vector3(tx, ty, tz), 62);
            (string, float, bool, Vector3, Vector3, float) On(string name, float s, float ahead) { var r = s < 700 ? West.Pass : West.Newhall; if (s >= 700) s -= 700; var p = r.At(s, out _); var q = r.At(s + ahead, out _); return (name, 13, true, p + Vector3.up * 2.2f, q + Vector3.up * 1.6f, 68); }
            return tour == "westdesert" ? new[]
            {
                On("2300-pass-start", 20, 70), On("2301-pass-climb", 420, 90), On("2302-pass-top", 1000, 90), On("2303-pass-down", 1260, 120), Up("2304-pass-from-above", -2200, 190, 900, -2700, 40, 1180), At("2305-freeway-into-desert", -3080, 1305, -3300, 3, 1300), At("2306-palmdale-blvd", -3499.5f, 1480, -3506, 5, 1640), At("2307-palmdale-homes", -3210, 1652, -3300, 4, 1622),
                At("2308-sierra-highway", -3560, 1769, -3700, 5, 1782), At("2309-end-of-town", -3510, 2246, -3513, 3, 2420), At("2310-joshua-trees", -4000, 1604, -4060, 3, 1640), At("2311-joshua-close", -4420, 1560, -4432, 3, 1570, 60), At("2312-airpark", -4158, 1880, -4210, 4, 1886, 74), At("2313-airpark-close", -4186, 1903, -4206, 3, 1886, 74), At("2314-plant-fence", -4240, 2300, -4420, 10, 2330),
                At("2315-inn", -4640, 1440, -4668, 6, 1360, 74), At("2316-lancaster-blvd", -5471, 1500, -5478, 5, 1650), At("2317-lancaster-homes", -5160, 1800, -5120, 4, 1850), Up("2318-palmdale-above", -3080, 120, 1500, -3500, 18, 1800), Up("2319-lancaster-above", -5020, 120, 1500, -5400, 18, 1750),
            } : new[]
            {
                At("2320-graveyard-gate", -5740, 2320, -5850, 5, 2330), At("2321-between-the-planes", -5868, 2420, -5868, 5, 2560, 74), Up("2322-graveyard-above", -5700, 90, 2150, -5960, 18, 2650), At("2323-poppies", -5200, 1240, -5230, 0.5f, 1140), At("2324-poppy-trail", -5080, 1112, -5160, 0.6f, 1100), At("2325-dry-lake", -4500, 3690, -4800, 3, 3700), At("2326-lake-bed", -5000, 3560, -5010, 0, 3580, 66),
                Up("2327-lake-above", -4300, 160, 3300, -5300, 18, 3750), At("2328-punchbowl-path", -3275, 3375, -3278, 9, 3500), At("2329-punchbowl-inside", -3275, 3690, -3220, 9, 3740, 74), At("2330-solar", -3845, 2900, -3900, 2, 2930), Up("2331-aqueduct", -3040, 40, 1500, -3080, 18, 1700), At("2332-windmills", -4700, 1310, -5000, 70, 650), At("2333-water-tower", -3760, 1790, -3806, 18, 1836, 74),
                Up("2334-whole-valley", -2800, 420, 1300, -4600, 0, 2300), Up("2335-valley-from-north", -6300, 260, 3200, -4600, 0, 1800), At("2336-dusk-joshuas", -4420, 1560, -4500, 6, 1100, 66, 1.7f, 19.4f), At("2337-night-inn", -4640, 1440, -4668, 6, 1360, 74, 1.7f, 21.5f), Up("2338-dusk-airpark", -4140, 24, 1990, -4210, 20, 1900, 19.3f), At("2339-back-over-pass", -3060, 1294, -2700, 40, 1230),
            };
        }

        void DesertChecks(WestWalkTest walk, Action<string> note)
        {
            const float T = West.TownY; void Go(string what, params Vector3[] line) { WestRush(West.W(line[0])); walk(what, 1, line); }
            if (OnlyShots == "westdesert") { Go("Palmdale Boulevard", V3(-3500.6f, T, 1320), V3(-3500.6f, T, 1440)); Go("to the Blackbirds", V3(-4166, T, 1920), V3(-4170, T, 1920), V3(-4170, T, 1870)); Go("the BLVD", V3(-5471.6f, T, 1480), V3(-5471.6f, T, 1600)); }
            else { Go("into the graveyard", V3(-5740, T, 2320), V3(-5868, T, 2320), V3(-5868, T, 2500)); Go("the poppy trail", V3(-5200, T, 1250), V3(-5200, T, 1105)); Go("into the Punchbowl", V3(-3275, T, 3320), V3(-3275, T, 3700)); }
            foreach (var s in Abroad.Coast.Spots) { if (West.S(s.at.x, s.at.z).x > West.DzFrom || West.S(s.at.x, s.at.z).y < 800 || West.S(s.at.x, s.at.z).y > West.TxFrom) continue; WestRush(s.at); Abroad.Feet = s.at.y; note($"{(Town.Walkable(s.at) ? "PASS" : "FAIL")}  map spot {s.name}"); }
        }

        IEnumerator DesertRoadTour(Func<string, float, IEnumerator> snap, Action<string> note)
        {
            var land = Abroad.Coast; westSteps.Clear(); westSteps.Push(BuildWest(land)); while (!westWhole && Advance(westSteps)) { } Abroad.Here = land; Save.abroad = "west"; land.Root.gameObject.SetActive(true); You.ResetAll(); You.Grid = null; var at = West.W(-3500, West.TownY, 1700); Abroad.Feet = at.y; You.Place(at, 0); Rig.Mode = CameraRig.View.Overview; Rig.Snap();
            yield return snap("2340-start", 1); yield return WestWalls(land, note, snap, 2); yield return snap("2341-walls-checked", 1); WestLanes(land, note, 2); yield return snap("2342-lanes-checked", 1); WestClosed(land, note, 2); yield return snap("2343-edges-checked", 1);
            Save.minute = 13 * 60; if (!InCar) { MyCar.gameObject.SetActive(true); EnterCar(); } Hud.CloseModal(); Rig.Bounds = Town.CamBounds; yield return WestDrives(snap, note, r => r == West.Pass || r == West.Newhall || r == West.Highway || r.Country && r.Main && r.Len > 1000); note(WestWhole());
        }
    }
}
