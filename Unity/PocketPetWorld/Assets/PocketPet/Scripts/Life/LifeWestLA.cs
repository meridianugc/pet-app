using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Los Angeles for the player: its places on the map, the people on its sidewalks, and its test tours ("westla" and "westla2":
    /// pictures 1900-1949, "westlaroads": every wall, every lane, a walk to all its edges and three long drives).
    public partial class Life
    {
        static void LaSpots(Action<string, float, float, float, float> spot)
        {
            const float T = West.TownY; void S(string n, float x, float z, float yaw) => spot(n, x, T, z, yaw);
            S("Hollywood Boulevard", -1190, 2300, 90); S("Chinese Theatre", -1194, 2290, 270); S("Vine Records", -1191, 2560, 270); S("The Dome Cinema", -1061, 2420, 270); S("Summit Pictures", -778, 2430, 270); S("Sunset Strip", -1040, 1860, 90); S("Rodeo Drive", -500, 1561, 180); S("Century City", -10.6f, 1420, 90); S("Westwood University", -520, 1210, 270);
            S("Museum Row", -390, 2150, 270); S("Koreatown", -388.5f, 2700, 90); S("MacArthur Park", -255.5f, 2985, 270); S("Memorial Coliseum", 340, 3049, 180); S("Figueroa Arena", -11, 3230, 90); S("Pershing Square", -126, 3380, 270); S("Library Tower", -256, 3412, 270); S("City Hall", -520, 3495, 270); S("Grand Avenue Concert Hall", -520.5f, 3270, 270); S("Union Station", -595, 3680, 0); S("Arts District", -260, 3773, 180);
        }

        /// Both sidewalks of the boulevards and of the avenues, a block at a time.
        static void LaWalks(Action<float, float, Vector3[]> walk)
        {
            const float T = West.TownY; foreach (var c in West.Cells)
            {
                var r = c.R; bool quiet = c.Kind == West.Lot.Homes || c.Kind == West.Lot.Under || c.Name == "Beverly Hills golf course"; float busy = c.Kind == West.Lot.Tall ? 2 : quiet ? 0.4f : 1.4f; if (c.Name == "Chinese Theatre") busy = 5;
                if (c.X0 > 0) walk(0.5f, busy, new[] { new Vector3(r.xMin - 1.3f, T, r.yMin), new Vector3(r.xMin - 1.3f, T, r.yMax) }); if (c.X1 > 0) walk(0.5f, busy, new[] { new Vector3(r.xMax + 1.3f, T, r.yMin), new Vector3(r.xMax + 1.3f, T, r.yMax) });
                if (c.Z0 > 0) walk(0.4f, busy * 0.5f, new[] { new Vector3(r.xMin, T, r.yMin - 1.2f), new Vector3(r.xMax, T, r.yMin - 1.2f) }); if (c.Z1 > 0) walk(0.4f, busy * 0.5f, new[] { new Vector3(r.xMin, T, r.yMax + 1.2f), new Vector3(r.xMax, T, r.yMax + 1.2f) });
            }
        }

        static (string, float, bool, Vector3, Vector3, float)[] LaViews(string tour)
        {
            (string, float, bool, Vector3, Vector3, float) At(string name, float x, float z, float tx, float ty, float tz, float fov = 68, float y = 1.7f, float hour = 13) => (name, hour, false, new Vector3(x, y, z), new Vector3(tx, ty, tz), fov);
            (string, float, bool, Vector3, Vector3, float) Up(string name, float x, float y, float z, float tx, float ty, float tz, float hour = 13) => (name, hour, true, new Vector3(x, y, z), new Vector3(tx, ty, tz), 62);
            return tour == "westla" ? new[]
            {
                At("1900-wilshire-from-santa-monica", -396, 384, -400, 6, 520), At("1901-lincoln-blvd", -210, 484, -330, 5, 490), At("1902-santa-monica-blvd-west", -194, 640, -200, 5, 760), At("1903-idaho-homes", -694, 640, -705, 4, 720), At("1904-westwood-village", -406, 1170, -440, 6, 1262), At("1905-campus", -760, 1200, -792, 9, 1146),
                At("1906-century-city", 6, 1290, -110, 30, 1420), At("1907-golf", -800, 1420, -700, 2, 1500), At("1908-the-slant", -560, 1417, -700, 5, 1562), At("1909-rodeo-drive", -420, 1566, -560, 5, 1571), At("1910-beverly-hills-homes", -860, 1684, -960, 4, 1676), At("1911-sunset-strip", -1046, 1820, -1052, 9, 1930),
                At("1912-museum-lamps", -396, 2110, -450, 5, 2140), At("1913-tar-pond", -440, 2186, -424, 2, 2196), At("1914-walk-of-fame", -1189, 2270, -1181, 1, 2330), At("1915-chinese-theatre", -1186, 2290, -1230, 12, 2290, 78), At("1916-stars-close", -1190, 2300, -1190, 0, 2304, 60), At("1917-record-tower", -1176, 2540, -1250, 28, 2580, 74),
                At("1918-dome-cinema", -1044, 2400, -1080, 8, 2420, 74), At("1919-studio-gate", -770, 2430, -800, 6, 2430, 74), At("1920-koreatown", -396, 2660, -402, 12, 2790), At("1921-lake-park", -262, 2930, -330, 6, 2990), At("1922-sunset-slant", -930, 3010, -800, 6, 3108), At("1923-night-hollywood", -1175, 2240, -1186, 8, 2340, 68, 1.7f, 21.5f),
            } : new[]
            {
                At("1924-coliseum", 352, 3064, 352, 8, 3000, 74), At("1925-arena", -14, 3216, 60, 9, 3270, 74), At("1926-figueroa-north", -20, 3205, -240, 40, 3212), At("1927-pershing-square", -140, 3334, -200, 9, 3380, 72), At("1928-library-tower", -250, 3420, -292, 80, 3412, 78), At("1929-broadway-theaters", -120, 3436, -250, 14, 3441),
                At("1930-city-hall", -520, 3495, -595, 45, 3495, 78), At("1931-concert-hall", -524, 3270, -590, 10, 3270, 78), At("1932-union-station", -595, 3682, -595, 9, 3720, 78), At("1933-little-tokyo", -396, 3610, -404, 5, 3668), At("1934-arts-district", -170, 3776, -260, 5, 3782), At("1935-under-the-ten", 215, 2100, 215, 4, 2200),
                Up("1940-downtown-from-above", -40, 190, 3060, -300, 60, 3400), Up("1941-hollywood-sign", -1130, 70, 2300, -1840, 100, 2350), Up("1942-observatory", -1560, 170, 2760, -1690, 110, 2850), Up("1943-basin-from-hills", -1700, 240, 2500, -300, 20, 3000), Up("1944-west-side-from-above", -300, 180, 420, -350, 18, 1100), Up("1945-whole-city", 900, 700, 1900, -500, 0, 2400),
                Up("1946-hollywood-from-above", -1000, 110, 2200, -1230, 20, 2420), Up("1947-beverly-hills-from-above", -420, 110, 1440, -700, 18, 1720), Up("1948-night-downtown", -40, 190, 3060, -300, 60, 3400, 21.5f), Up("1949-dusk-basin", -1700, 240, 2500, -300, 20, 3000, 19.4f),
            };
        }

        void LaChecks(WestWalkTest walk, Action<string> note)
        {
            const float T = West.TownY; void Go(string what, params Vector3[] line) { WestRush(West.W(line[0])); walk(what, 1, line); }
            if (OnlyShots == "westla") { Go("Wilshire out of Santa Monica", V3(-388.6f, T, 376), V3(-388.6f, T, 520)); Go("Hollywood Boulevard", V3(-1189.5f, T, 2100), V3(-1189.5f, T, 2350)); Go("the Chinese Theatre's forecourt", V3(-1192, T, 2290), V3(-1214, T, 2290)); Go("Rodeo Drive", V3(-430, T, 1561), V3(-640, T, 1561)); }
            else { Go("Figueroa Street", V3(120, T, 3200), V3(-640, T, 3200)); Go("into the Coliseum", V3(361, T, 3049), V3(361, T, 2990)); Go("Alameda Street", V3(-420, T, 3660.4f), V3(-640, T, 3660.4f)); }
            foreach (var s in Abroad.Coast.Spots) { if (West.S(s.at.x, s.at.z).y < West.InlandEnd) continue; WestRush(s.at); Abroad.Feet = s.at.y; note($"{(Town.Walkable(s.at) ? "PASS" : "FAIL")}  map spot {s.name}"); }
        }

        /// A piece of Los Angeles, whose walls its own tour checks.
        static bool LaParcel(Town.Parcel p) { var at = West.S(p.Box.center.x, p.Box.center.y); return at.y > West.InlandEnd - 2 && !p.Name.StartsWith("Tunnel"); }

        IEnumerator LaRoadTour(Func<string, float, IEnumerator> snap, Action<string> note)
        {
            var land = Abroad.Coast; westSteps.Clear(); westSteps.Push(BuildWest(land)); while (!westWhole && Advance(westSteps)) { } Abroad.Here = land; Save.abroad = "west"; land.Root.gameObject.SetActive(true); You.ResetAll(); You.Grid = null; var at = West.W(-389, West.TownY, 700); Abroad.Feet = at.y; You.Place(at, 0); Rig.Mode = CameraRig.View.Overview; Rig.Snap();
            yield return snap("1795-start", 1); yield return WestWalls(land, note, snap, true); yield return snap("1797-walls-checked", 1); WestLanes(land, note, true); yield return snap("1797-lanes-checked", 1); WestClosed(land, note, true); yield return snap("1797-edges-checked", 1);
            Save.minute = 13 * 60; if (!InCar) { MyCar.gameObject.SetActive(true); EnterCar(); } Hud.CloseModal(); Rig.Bounds = Town.CamBounds; yield return WestDrives(snap, note, r => r == West.MonicaSlant || r == West.SunsetSlant || r.Name == "Figueroa St" || r.Name == "Lincoln Blvd"); note(WestWhole());
        }
    }
}
