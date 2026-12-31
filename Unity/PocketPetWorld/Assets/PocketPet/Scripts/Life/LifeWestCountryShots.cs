using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The country between the towns of the West: tour "westcountry", pictures 3000-3059.
    public partial class Life
    {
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
