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
