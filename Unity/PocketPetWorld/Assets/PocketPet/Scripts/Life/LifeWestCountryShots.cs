using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The country between the towns of the West: tour "westcountry", pictures 3000-3059.
    public partial class Life
    {
        /// What fills the edges of Santa Monica: tour "westshore", pictures 3100-3119.
        static (string, float, bool, Vector3, Vector3, float)[] ShoreViews()
        {
            var all = new List<(string, float, bool, Vector3, Vector3, float)>(); void At(string name, float x, float z, float tx, float ty, float tz, float fov = 68, float hour = 13) => all.Add((name, hour, false, new Vector3(x, 1.7f, z), new Vector3(tx, ty, tz), fov));
            void Up(string name, float x, float y, float z, float tx, float ty, float tz) => all.Add((name, 13, true, new Vector3(x, West.TownY + y, z), new Vector3(tx, ty, tz), 62));
            At("3100-park-beds", -140, 50, -200, 1, 52); At("3101-park-bars", -60, 46, -50, 1, 39); At("3102-park-shuffleboard", -165, 45, -150, 0.5f, 39); At("3103-park-cannon", -245, 45, -251, 1, 40); At("3104-park-totem", -465, 47, -450, 3, 39); At("3105-park-tables", -230, 44, -190, 0.5f, 38); At("3106-ocean-ave-lamps", -160, 73, -260, 3, 71); At("3107-promenade", -130, 214, -260, 4, 214); At("3108-pch-hill-side", -420, 9, -520, 4, 13); At("3109-pch-houses", -260, -12.5f, -330, 2, -15); At("3110-pch-open", -1100, West.C(-1100) - 8, -1180, 2, West.C(-1180) - 15); At("3111-pch-malibu", -2600, West.C(-2600) + 6, -2700, 4, West.C(-2700) + 8); At("3112-carbon-beach", -3500, West.C(-3500) - 12, -3580, 2, West.C(-3580) - 15); At("3113-sand-tracks", -560, West.C(-560) - 55, -600, 0, West.C(-600) - 66); At("3114-tide-line", -640, West.C(-640) - 92, -690, 0, West.C(-690) - 98); At("3115-truck", -140, -58, -152, 1, -54); At("3116-venice-lamps", 640, 74, 760, 3, 73); At("3117-village-lamps", -1335, 243, -1420, 3, 236); At("3118-ocean-ave-night", -160, 73, -260, 3, 71, 68, 21.5f); At("3119-second-street", -160, 145, -260, 3, 143); At("3120-sunset-climb", -1655, 246, -1600, 6, 330); At("3121-topanga", West.Topanga.At(150, out _).x + 3, West.Topanga.At(150, out _).z, West.Topanga.At(215, out _).x, 4, West.Topanga.At(215, out _).z); At("3122-neilson-hill", West.Neilson.At(60, out _).x + 3, West.Neilson.At(60, out _).z, West.Neilson.At(130, out _).x, 3, West.Neilson.At(130, out _).z); At("3123-temescal", -1500, 215, -1530, 1, 270); At("3124-village-green", -1270, 262, -1300, 1, 300); At("3125-lake-park", -262, 2930, -330, 2, 2990); At("3130-golf", -800, 1420, -700, 2, 1500); At("3131-golf-tee", -760, 1310, -755, 3, 1400); At("3132-the-slant", -560, 1417, -700, 5, 1562); At("3133-campus", -760, 1200, -792, 4, 1146); At("3134-beverly-homes", -860, 1684, -960, 4, 1676); Up("3135-yards-above", -820, 45, 1660, -930, 18, 1740); At("3136-alley", -790, 1740, -900, 3, 1740); At("3137-idaho-flats", -694, 640, -600, 4, 700); At("3126-chautauqua", -1010, 146, -1060, 30, 128); return all.ToArray();
        }

        /// What was added street by street in the cities: tour "westcity", pictures 3300 on.
        static (string, float, bool, Vector3, Vector3, float)[] CityViews()
        {
            var all = new List<(string, float, bool, Vector3, Vector3, float)>(); void At(string name, float x, float z, float tx, float ty, float tz, float fov = 70, float hour = 13) => all.Add((name, hour, false, new Vector3(x, 1.7f, z), new Vector3(tx, ty, tz), fov)); void Up(string name, float x, float y, float z, float tx, float ty, float tz) => all.Add((name, 13, true, new Vector3(x, West.TownY + y, z), new Vector3(tx, ty, tz), 62));
            At("3300-golf-halfway-house", -998, 1450, -1018, 2, 1430); At("3301-golf-first-tee", -992, 1314, -978, 1, 1332); At("3302-golf-pond", -930, 1386, -944, 1, 1402); Up("3303-golf-above", -1030, 40, 1300, -940, 0, 1440); At("3304-rodeo-gardens-sign", -774, 1562, -790, 2, 1548); At("3305-rodeo-gardens-walk", -760, 1553, -720, 1, 1553);
            At("3306-campus-bear", -778, 1222, -790, 2, 1210); At("3307-campus-club-fair", -814, 1211, -772, 2, 1213); At("3308-campus-library", -776, 1226, -800, 6, 1248); At("3310-theatre-court", -1193, 2291, -1224, 7, 2290, 76); At("3311-theatre-wall", -1204, 2284, -1212, 4, 2307, 76); At("3312-dome-tickets", -1055, 2388, -1068, 3, 2408, 74); At("3313-dome-doors", -1054, 2442, -1070, 4, 2420, 74);
            At("3314-museum-boulder", -494, 2164, -496, 4, 2194); At("3315-museum-cafe", -452, 2106, -474, 2, 2126); At("3316-tar-pond", -420, 2172, -440, 1, 2194); At("3317-swan-boats", -290, 2978, -326, 2, 2990); At("3318-lake-playground", -302, 3014, -284, 1.5f, 3032); At("3319-lake-chess", -362, 2942, -372, 1, 2932); At("3320-slant-golf", -601, 1462, -640, 3, 1502); At("3321-slant-sunset", -930, 3012, -860, 3, 3064);
            At("3322-promenade-people", -150, 214, -230, 2, 214); At("3323-ocean-avenue-people", -240, 74, -340, 2, 74); At("3324-hollywood-people", -1190, 2400, -1190, 2, 2480); At("3325-theatre-night", -1193, 2291, -1224, 7, 2290, 76, 21); return all.ToArray();
        }

        /// What stands round the big places of Texas, the desert and the mountain towns: tour "westlife", pictures 3200 on.
        static (string, float, bool, Vector3, Vector3, float)[] PlaceViews()
        {
            var all = new List<(string, float, bool, Vector3, Vector3, float)>(); void At(string name, float x, float z, float tx, float ty, float tz, float fov = 68, float hour = 13) => all.Add((name, hour, false, new Vector3(x, 1.7f, z), new Vector3(tx, ty, tz), fov));
            void Up(string name, float x, float y, float z, float tx, float ty, float tz) => all.Add((name, 13, true, new Vector3(x, West.TownY + y, z), new Vector3(tx, ty, tz), 62));
            At("3200-ranch-gate", -1287, 4770, -1200, 4, 4776); At("3201-ranch-house", -1165, 4778, -1150, 3, 4830); At("3202-ranch-cookout", -1200, 4822, -1186, 2, 4838); At("3203-ranch-garden", -1262, 4866, -1236, 1, 4884); At("3204-ranch-arena", -958, 4806, -940, 2, 4850); At("3205-ranch-bleachers", -930, 4838, -958, 2, 4812); At("3206-ranch-bunkhouse", -1012, 4995, -985, 2, 5016); At("3207-ranch-pens", -1035, 5052, -990, 2, 5078); Up("3208-ranch-above", -1290, 45, 4750, -1090, 0, 4900);
            At("3210-oil-tanks", -1800, 5272, -1790, 4, 5305); At("3211-oil-yard", -1470, 5268, -1420, 3, 5305); At("3212-lease-road", -1850, 4840, -1700, 3, 4848); At("3213-oil-flare", -1770, 5310, -1752, 8, 5324); Up("3214-oil-above", -1880, 50, 5200, -1700, 0, 5320);
            At("3220-field-gate", -1296, 5662, -1240, 4, 5690, 70, 19.6f); At("3221-field-track", -1232, 5700, -1200, 4, 5760, 70); At("3222-field-stand", -1172, 5735, -1240, 4, 5735); At("3223-field-snacks", -1274, 5688, -1256, 2, 5697); At("3224-field-buses", -1160, 5668, -1136, 2, 5700); Up("3225-field-above", -1290, 40, 5650, -1200, 0, 5740);
            At("3230-lake-gate", -1900, 5618, -1935, 2, 5640); At("3231-lake-camp", -1922, 5662, -1938, 1, 5682); At("3232-lake-ramp", -1922, 5574, -1945, 0, 5588); At("3233-lake-shore", -1944, 5630, -1965, 0, 5600); At("3234-lake-dock", -1960, 5600, -2010, 0, 5604); At("3240-cow-camp", -436, 5706, -448, 1, 5722);
            // The mountain towns: the foot of each lift, from the lodge and from the side, and homes in the snow.
            for (int i = 0; i < West.Lifts.Length; i++) { var (_, a, b, _) = West.Lifts[i]; var d = (b - a).normalized; var r = new Vector2(d.y, -d.x); var e = a - d * 4 + r * 14; var to = a + d * 30 - r * 4; At("327" + i + "-lift-" + i, e.x, e.y, to.x, West.Ground(to.x, to.y) - West.TownY + 4, to.y, 72); }
            { var (_, a, b, _) = West.Lifts[4]; var d = (b - a).normalized; var r = new Vector2(d.y, -d.x); var e = a + d * 60 + r * 20; var to = a + d * 200; Up("3277-run", e.x, West.Ground(e.x, e.y) - West.TownY + 5, e.y, to.x, West.Ground(to.x, to.y) - West.TownY + 3, to.y); }
            { int m = 0; foreach (var h in West.Homes) { if (!West.InMountains(h.At.x, h.At.z) || h.At.z < 5000 || m >= 5) continue; var q = Quaternion.Euler(0, h.Turn, 0); var e = h.At + q * new Vector3(-6, 0, h.Gap + 6); At("328" + m++ + "-winter-home", e.x, e.z, h.At.x, 1.4f, h.At.z); } }
            // The desert: one of each kind of place by the road, then speed week on the dry lake.
            var seen = new HashSet<int>(); foreach (var o in West.DzStops) { if (!seen.Add(o.Kind)) continue; var d = Quaternion.Euler(0, o.Turn, 0) * new Vector3(4, 0, -29); At("325" + o.Kind + "-desert-" + o.Kind, o.At.x + d.x, o.At.z + d.z, o.At.x, 3, o.At.z + 0.1f, 66); }
            At("3260-speed-week", Town.MileX0 + 50, Town.MileZ + 40, Town.MileX0 + 110, 3, Town.MileZ + 76); At("3261-streamliner", Town.MileX0 + 98, Town.MileZ + 66, Town.MileX0 + 103, 1, Town.MileZ + 78); Up("3262-desert-above", -4300, 60, 1900, -4500, 0, 2500);
            return all.ToArray();
        }

        static (string, float, bool, Vector3, Vector3, float)[] CountryViews()
        {
            var all = new List<(string, float, bool, Vector3, Vector3, float)>(); void At(string name, float x, float z, float tx, float ty, float tz, float fov = 68, float hour = 13) => all.Add((name, hour, false, new Vector3(x, 1.9f, z), new Vector3(tx, ty, tz), fov));
            void Up(string name, float x, float y, float z, float tx, float ty, float tz) => all.Add((name, 13, true, new Vector3(x, y, z), new Vector3(tx, ty, tz), 62));
            void Along(string name, West.Road r, float s, float far = 60) { var a = r.At(s, out _); var b = r.At(Mathf.Clamp(s + far, 0, r.Len), out _); var d = (b - a).normalized; var right = new Vector3(d.z, 0, -d.x) * 2; At(name, a.x + right.x, a.z + right.z, b.x + right.x, 3, b.z + right.z); }
            Along("3000-us40-low", West.UsForty, 420); Along("3001-us40-top", West.UsForty, 700); Along("3002-us40-down", West.UsForty, 980); At("3003-yampa-valley", -4998, 6300, -4998, 4, 6420); At("3004-yampa-valley-two", -4998, 6560, -4998, 6, 6700); Along("3005-rabbit-ears", West.RabbitEars, 160); Along("3006-rabbit-ears-top", West.RabbitEars, 620); Along("3007-rabbit-ears-down", West.RabbitEars, 1000); Along("3008-hoosier", West.HoosierPass, 180); Along("3009-hoosier-east", West.HoosierPass, 760); Along("3010-hoosier-foothills", West.HoosierPass, 1000);
            // Each kind of place by the road, from the road.
            var seen = new HashSet<int>(); foreach (var o in West.MtStops) { if (!seen.Add(o.Kind)) continue; var d = Quaternion.Euler(0, o.Turn, 0) * new Vector3(5, 0, -24); At("302" + o.Kind + "-stop-" + o.Kind, o.At.x + d.x, o.At.z + d.z, o.At.x, 4.5f, o.At.z, 64); }
            Up("3030-yampa-above", -5120, 95, 6240, -4980, 18, 6600); Up("3031-pass-above", -5160, 150, 7000, -5300, 60, 7450);
            // Texas: along its roads, then each kind of farm.
            foreach (var (name, road, s) in new[] { ("3040-farm-road-730", "Farm Rd 730", 1500f), ("3041-highway-114", "State Hwy 114", 900), ("3042-us-287", "US 287", 300), ("3043-i20", "I-20 East", 900), ("3044-farm-road-5", "Farm Rd 5", 900), ("3045-highway-9", "State Hwy 360", 900) }) { var r = West.TxRoads.Find(q => q.Name == road); if (r != null) Along(name, r, Mathf.Min(s, r.Len - 80)); }
            seen.Clear(); foreach (var c in West.Cells) if (c.Kind == West.Lot.Range) { int kind = West.FarmOf(c, out float yaw); if (kind < 0 || !seen.Add(kind)) continue; var d = Quaternion.Euler(0, yaw, 0) * new Vector3(6, 0, -44); At("305" + kind + "-farm-" + kind, c.R.center.x + d.x, c.R.center.y + d.z, c.R.center.x, 3, c.R.center.y, 64); }
            Up("3058-range-above", -1500, 90, 5900, -1850, 18, 6500); At("3059-fair-gate", 3, 9225, 0, 9, 9300, 70); At("3060-fair-tickets", 7, 9264, 40, 3, 9284, 72); At("3061-fair-howdy", -12, 9276, -34, 2, 9290, 70); At("3062-fair-midway", 0, 9296, 0, 7, 9380); At("3063-fair-cattle", -182, 9306, -206, 4, 9340, 74); At("3064-fair-in-the-barn", -211, 9318, -211, 2, 9360, 74); At("3065-fair-show-ring", -182, 9410, -155, 3, 9440, 74); At("3066-fair-coaster", -20, 9530, -70, 12, 9560, 76); At("3067-fair-bandstand", -130, 9490, -130, 5, 9520, 72); Up("3068-fair-above", 60, 95, 9230, -70, 18, 9480); At("3069-fair-night", 3, 9225, 0, 9, 9300, 70, 21.4f); return all.ToArray();
        }
    }
}
