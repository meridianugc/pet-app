using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Mulholland Drive, the canyon roads under it, Santa Monica Canyon and Sunset: tour "westhills", pictures 3720-3762; "westhillroads" drives them.
    public partial class Life
    {
        static (string, float, bool, Vector3, Vector3, float)[] HillViews()
        {
            // From the seat of a car at the spot of the road nearest to x, z, looking along it.
            (string, float, bool, Vector3, Vector3, float) Ride(string name, West.Road r, float x, float z, bool back = false, float hour = 13)
            {
                int at = 0; float best = 1e9f; for (int i = 0; i < r.P.Count; i++) { float d = (r.P[i].x - x) * (r.P[i].x - x) + (r.P[i].z - z) * (r.P[i].z - z); if (d < best) { best = d; at = i; } }
                float s = Mathf.Clamp(r.L[at], 6, r.Len - 6), to = Mathf.Clamp(s + (back ? -32 : 32), 1, r.Len - 1); var p = r.At(s, out _); var dir = r.Dir(s); dir.y = 0; dir.Normalize(); float lane = r.Half * (back ? -0.5f : 0.5f);
                return (name, hour, true, p + new Vector3(dir.z * lane, 2.1f, -dir.x * lane), r.At(to, out _) + Vector3.up * 1.6f, 72);
            }
            (string, float, bool, Vector3, Vector3, float) Foot(string name, float x, float z, float tx, float ty, float tz, float fov = 74, float hour = 13) => (name, hour, false, new Vector3(x, 1.7f, z), new Vector3(tx, ty, tz), fov);
            (string, float, bool, Vector3, Vector3, float) Up(string name, float x, float y, float z, float tx, float ty, float tz, float hour = 13) => (name, hour, true, new Vector3(x, West.TownY + y, z), new Vector3(tx, West.TownY + ty, tz), 62);
            var m = West.Mulholland; return new[]
            {
                Ride("3720-mulholland-off-cahuenga", m, -1505, 2140), Ride("3721-mulholland-first-homes", m, -1412, 2095), Ride("3722-mulholland-bend", m, -1470, 2012), Ride("3723-mulholland-to-laurel", m, -1410, 1850),
                Ride("3724-mulholland-ridge", m, -1441, 1745), Ride("3725-mulholland-top", m, -1450, 1500), Ride("3726-mulholland-down-to-the-glen", m, -1430, 1340), Ride("3727-mulholland-over-the-405", m, -1412, 1085), Ride("3728-mulholland-west", m, -1455, 955), Ride("3729-mulholland-to-the-valley", m, -1565, 835),
                Ride("3730-mulholland-sunset", m, -1400, 1465, true, 18.3f), Ride("3731-mulholland-night", m, -1395, 1835, false, 21),
                Foot("3732-overlook-east", -1376, 2050, -1040, -16, 2010, 74), Foot("3733-overlook-valley", -1499, 1543, -1900, -40, 1500, 74), Foot("3734-overlook-west-night", -1361, 874, -1040, -24, 930, 74, 20.6f),
                Up("3735-hills-from-above", -1180, 190, 1180, -1420, 50, 1560), Up("3736-hills-laurel-from-above", -1230, 150, 2150, -1410, 50, 1850),
                Ride("3737-laurel-from-sunset", West.Laurel, -1104, 1940), Ride("3738-laurel-bend", West.Laurel, -1240, 1895), Ride("3739-coldwater", West.Coldwater, -1215, 1655), Ride("3740-beverly-glen", West.Glen, -1230, 1332), Ride("3741-laurel-down-to-the-valley", West.Laurel, -1520, 1752),
                Ride("3742-entrada-start", West.Entrada, -850, 392), Foot("3743-canyon-school", -848, 412, -815, 4, 428), Ride("3744-rustic-canyon", West.Entrada, -896, 510), Foot("3745-rustic-park", -890, 560, -840, 3, 530), Foot("3746-rustic-pool", -884, 536, -850, 1, 545),
                Ride("3747-entrada-homes", West.Entrada, -905, 640), Ride("3748-sunset-from-the-palisades", West.SunsetOn, -1100, 341), Ride("3749-sunset-bend", West.SunsetOn, -1060, 474), Foot("3750-polo-field", -1018, 640, -1090, 3, 645), Ride("3751-sunset-to-los-angeles", West.SunsetOn, -1006, 860), Ride("3752-sunset-back", West.SunsetOn, -1045, 985, true),
                Ride("3757-topanga-up-from-the-beach", West.TopangaOn, -2340, 145), Ride("3758-topanga-top", West.TopangaOn, -2300, 385), Ride("3759-topanga-homes", West.TopangaOn, -2385, 515), Ride("3760-topanga-down-to-the-valley", West.TopangaOn, -2280, 612), Foot("3761-topanga-overlook", -2424, 459, -2700, 20, 300), Up("3762-topanga-from-above", -2190, 130, 420, -2370, 50, 420),
                Ride("3763-malibu-canyon-up", West.MulHwy, -4535, -180), Ride("3764-hwy-first-homes", West.MulHwy, -4308, -170), Ride("3765-hwy-ridge", West.MulHwy, -3708, -60), Ride("3766-hwy-down", West.MulHwy, -3050, -20), Ride("3767-hwy-to-topanga", West.MulHwy, -2530, 180), Foot("3768-hwy-overlook", -4143, -236, -4150, -90, -700), Up("3769-hwy-from-above", -3700, 230, -420, -3450, 90, 40),
                Foot("3753-long-stairs-top", -801.5f, 297, -822, -5, 293.5f), Up("3754-long-stairs-bottom", -829, -5.8f, 294, -806, -1, 294), Foot("3755-adelaide", -797, 240, -802, 1.5f, 300), Up("3756-canyon-from-above", -770, 60, 330, -900, 5, 560)
            };
        }

        /// The houses themselves: one of each kind on the slope from its gate and from over the view, some on level ground, the road at dusk. Tour "westhillhouses", 3850 on.
        static (string, float, bool, Vector3, Vector3, float)[] HillHouseViews()
        {
            var l = new List<(string, float, bool, Vector3, Vector3, float)>(); int n = 3850; string[] kind = { "glass", "rainbow", "spanish", "boxes", "beams" };
            for (int q = 0; q < 5; q++)
            {
                West.HungHome h = null; int want = q; foreach (var o in West.Hung) if (o.Kind == want && o.Lift < 0.1f && (o.R == West.Mulholland || h == null)) { h = o; if (o.R == West.Mulholland && o.N > 6 + q * 2) break; } if (h == null) continue;
                Vector3 At(float x, float y, float z) { var o = h.Out(x, z); return new Vector3(o.x, h.At.y + y, o.y); } l.Add(($"{n++}-{kind[q]}-street", 13, true, At(-11, 1.9f, h.Reach + 8), At(1.5f, 2.2f, -4), 70)); l.Add(($"{n++}-{kind[q]}-view", q == 0 || q == 4 ? 19.5f : 13, true, At(-24, 2.5f, -36), At(0, 0, -8), 62));
            }
            { var h = West.Hung.Find(o => o.Lift > 0.1f); if (h != null) { Vector3 At(float x, float y, float z) { var o = h.Out(x, z); return new Vector3(o.x, h.At.y + y, o.y); } l.Add(($"{n++}-over-its-garage", 13, true, At(-11, 1.9f, h.Reach + 8), At(1.5f, 3, -4), 70)); } }
            for (int q = 0; q < 5; q++) foreach (var h in West.Homes) if (Town.HillKindOf(h) == q) { var t = Quaternion.Euler(0, h.Turn, 0); l.Add(($"{n++}-level-{kind[q]}", 13, true, h.At + t * new Vector3(-9, 2, 13.5f), h.At + t * new Vector3(1, 2, -4), 72)); break; }
            foreach (var v in HillViews()) foreach (var w in new[] { "3721", "3722", "3724", "3726", "3728", "3730", "3731", "3735", "3738", "3740", "3764", "3765", "3766", "3769" }) if (v.Item1.StartsWith(w)) l.Add(v); return l.ToArray();
        }

        /// The Getty Center on its hill: the drive in, the courtyard, the garden, the gallery, the view, from the 405 and by night. Tour "westgetty", 3960 on.
        static (string, float, bool, Vector3, Vector3, float)[] GettyViews()
        {
            var l = new List<(string, float, bool, Vector3, Vector3, float)>(); int n = 3960; var g = West.Getty; void P(string name, float hour, float x, float y, float z, float tx, float ty, float tz, float fov = 74) => l.Add((n++ + "-" + name, hour, true, new Vector3(g.xMin + x, West.GettyY + y, g.yMin + z), new Vector3(g.xMin + tx, West.GettyY + ty, g.yMin + tz), fov));
            P("from-mulholland", 13, -22, 2, 84, 40, 4, 70); P("drive-in", 13, 8, 2, 90, 60, 4, 62); P("arrival", 13, 44, 1.7f, 88, 60, 5, 48); P("courtyard", 13, 66, 1.7f, 58, 100, 4, 36); P("courtyard-back", 13, 96, 1.7f, 54, 62, 5, 24); P("gallery", 13, 101, 1.7f, 38, 117, 2.4f, 34); P("gallery-pictures", 13, 106, 1.7f, 42, 108, 2, 25); P("gallery-out", 13, 115, 1.7f, 38, 70, 4, 40);
            P("garden", 13, 26, 4, 72, 26, 0, 50); P("garden-eye", 16, 41, 1.7f, 56, 22, 2, 46); P("cactus-view", 17, 106, 1.9f, 92, 150, -6, 140); P("terrace", 13, 90, 1.7f, 86, 56, 3, 98); P("tram", 13, 64, 1.7f, 92, 54, 1.5f, 106); P("from-above", 13, -20, 48, 150, 66, 0, 45, 66); P("from-the-city", 13, 190, 22, 150, 66, 4, 50, 60);
            P("evening", 20, 50, 1.7f, 60, 90, 4, 34); P("night-from-above", 21.5f, 150, 34, 140, 66, 0, 45, 62); { var q = West.Pass.At(140, out _); l.Add((n++ + "-from-the-405", 13, true, q + new Vector3(0, 2.2f, 5), new Vector3(g.center.x, West.GettyY + 2, g.center.y), 55)); } l.Add((n++ + "-sunset-blvd", 13, true, new Vector3(-1045, West.TownY + 2, 985), new Vector3(g.center.x, West.GettyY, g.center.y), 50)); return l.ToArray();
        }

        /// The Getty Villa: its gate on the Coast Highway, the drive up, the long garden and its pool, the halls, by day and after dark. Tour "westvilla", 4160 on.
        static (string, float, bool, Vector3, Vector3, float)[] VillaViews()
        {
            var l = new List<(string, float, bool, Vector3, Vector3, float)>(); int n = 4160; var g = West.Villa; void P(string name, float hour, float x, float y, float z, float tx, float ty, float tz, float fov = 74) => l.Add((n++ + "-" + name, hour, true, new Vector3(g.xMin + x, West.VillaY + y, g.yMin + z), new Vector3(g.xMin + tx, West.VillaY + ty, g.yMin + tz), fov));
            float c = West.C(-2238); l.Add((n++ + "-gate", 13, true, new Vector3(-2240, 2, c - 4), new Vector3(-2236, 4, c + 50), 74)); { var r = West.VillaDrive; var p = r.At(62, out _); l.Add((n++ + "-drive", 13, true, p + Vector3.up * 2.1f, r.At(100, out _) + Vector3.up * 2, 74)); }
            P("parking", 13, 2, 2, 22, 30, 2, 40); P("garden", 13, 42.5f, 1.7f, 10, 51, 4, 46); P("garden-walk", 13, 29.5f, 1.7f, 12, 30.5f, 2, 44); P("front", 13, 48, 1.7f, 40.5f, 51, 4.6f, 50); P("hall", 13, 47.5f, 1.7f, 47.6f, 51, 3, 62); P("gallery", 13, 63.5f, 1.7f, 48, 65, 2, 74); P("gallery-west", 13, 36, 1.7f, 78, 34, 2, 52); P("court", 13, 45.9f, 1.7f, 77.5f, 52, 3, 58); P("theatre", 13, 73, 1.7f, 54, 84, 1.5f, 70); P("sea", 17, 24, 1.8f, 3, 60, -4, -80); P("cafe", 13, 76, 1.7f, 8, 82, 1, 20); P("from-above", 13, 20, 34, -40, 50, 0, 40, 66); P("behind", 13, 92, 26, 92, 50, 2, 40, 66); P("evening", 20, 42.5f, 1.7f, 12, 51, 4, 46); P("night-from-above", 21.5f, 20, 30, -36, 50, 0, 44, 66); l.Add((n++ + "-from-the-highway", 13, true, new Vector3(-2150, 2, West.C(-2150) - 7), new Vector3(-2170, 12, -170), 70)); l.Add((n++ + "-from-the-beach", 13, true, new Vector3(-2190, 2.5f, West.C(-2190) - 60), new Vector3(-2165, 10, -170), 60)); return l.ToArray();
        }

        /// Up Vermont Canyon to the Greek Theatre and the observatory, its hall and terrace, by day and by night. Tour "westgriffith", 3980 on.
        static (string, float, bool, Vector3, Vector3, float)[] GriffithViews()
        {
            var l = new List<(string, float, bool, Vector3, Vector3, float)>(); int n = 3980; void P(Rect g, float Y, string name, float hour, float x, float y, float z, float tx, float ty, float tz, float fov = 74) => l.Add((n++ + "-" + name, hour, true, new Vector3(g.xMin + x, Y + y, g.yMin + z), new Vector3(g.xMin + tx, Y + ty, g.yMin + tz), fov)); var o = West.Griffith; var t = West.Greek; const float OY = West.GriffithY, TY = West.GreekY;
            void Ride(string name, float s, float hour = 13) { var r = West.VermontCanyon; var p = r.At(s, out _); var d = r.Dir(s); d.y = 0; d.Normalize(); l.Add((n++ + "-" + name, hour, true, p + new Vector3(d.z * 2.7f, 2.1f, -d.x * 2.7f), r.At(s + 32, out _) + Vector3.up * 1.8f, 72)); }
            Ride("vermont-into-the-park", 20); Ride("up-to-the-greek", 120); Ride("first-bend", 300); Ride("under-the-observatory", 520); P(t, TY, "greek-gate", 13, -13, 1.7f, 61, 15, 4, 50); P(t, TY, "greek-stage", 13, 17, 1.7f, 46, 46, 4, 22); P(t, TY, "greek-night", 21, 14, 1.7f, 47.5f, 45, 4, 24);
            P(o, OY, "observatory-lot", 13, 30, 2, 92, 52, 6, 50); P(o, OY, "observatory-lawn", 13, 15, 1.7f, 56, 52, 7, 48); P(o, OY, "monument", 13, 37, 1.7f, 45, 27, 6, 50); P(o, OY, "hall", 13, 51.2f, 1.7f, 48.6f, 61, 2.6f, 53); P(o, OY, "terrace-city", 17, 79, 1.7f, 88, 190, -40, 60); P(o, OY, "terrace-to-the-sign", 13, 60, 1.7f, 4, 20, 0, -300, 60); P(o, OY, "observatory-evening", 19.6f, 20, 1.7f, 36, 56, 6, 54); P(o, OY, "city-at-night", 21.5f, 82, 1.8f, 30, 300, -50, 120); P(o, OY, "from-above", 13, 190, 40, 150, 50, 0, 45, 60);
            l.Add((n++ + "-from-hollywood-blvd", 13, true, new Vector3(-1180, West.TownY + 2, 2880), new Vector3(o.center.x, OY + 4, o.center.y), 55)); l.Add((n++ + "-canyon-from-above", 13, true, new Vector3(-1290, West.TownY + 120, 2990), new Vector3(-1500, West.TownY + 40, 2810), 66)); return l.ToArray();
        }

        /// The mansions of Beverly Hills, Bel Air and Hancock Park, each kind from the street, their gardens, the palm streets, the tar pond. Tour "westmansions", 3900 on.
        static (string, float, bool, Vector3, Vector3, float)[] MansionViews()
        {
            var l = new List<(string, float, bool, Vector3, Vector3, float)>(); int n = 3900; string[] kind = { "columns", "chateau", "villa", "tudor", "modern", "regency" }; float Y = West.TownY;
            for (int q = 0; q < 6; q++) foreach (var h in West.Homes) if (Town.MansionKindOf(h) == q && h.At.x > -1050 && h.N % 3 != 0) { var t = Quaternion.Euler(0, h.Turn, 0); l.Add(($"{n++}-{kind[q]}", 13, true, h.At + t * new Vector3(-8, 1.8f, 12.5f), h.At + t * new Vector3(0.5f, 2.8f, -4), 74)); if (q == 0 || q == 3) l.Add(($"{n++}-{kind[q]}-garden", 13, true, h.At + t * new Vector3(-13, 9, -33), h.At + t * new Vector3(0, 0, -14), 66)); break; }
            int g = 0; foreach (var h in West.Homes) if (Town.MansionKindOf(h) >= 0 && h.At.x < -1050 && h.At.z > 1400 && g < 3) { var t = Quaternion.Euler(0, h.Turn, 0); g++; l.Add(($"{n++}-bel-air-gate-{g}", g == 3 ? 20.5f : 16, true, h.At + t * new Vector3(4, 1.8f, 12.5f), h.At + t * new Vector3(-0.5f, 2.6f, -3), 74)); }
            void P(string name, float hour, float x, float y, float z, float tx, float ty, float tz, float fov = 72) => l.Add((n++ + "-" + name, hour, true, new Vector3(x, Y + y, z), new Vector3(tx, Y + ty, tz), fov));
            P("beverly-dr-palms", 16.5f, -720, 1.7f, 1680, -860, 6, 1680); P("beverly-dr-evening", 20.5f, -820, 1.7f, 1682, -960, 5, 1679); P("rodeo-homes", 13, -700, 1.7f, 1573, -840, 4, 1577); P("from-above", 13, -700, 46, 1740, -880, 0, 1670); P("hancock-park", 13, -560, 1.7f, 1945, -640, 3, 1957); P("sunset-bel-air", 13, -1056, 1.7f, 1380, -1060, 3, 1480); P("tar-pond", 13, -424, 2, 2176, -434, 1, 2196, 66); P("tar-mammoths", 13, -412, 1.8f, 2203, -418, 2, 2194, 62); return l.ToArray();
        }

        static bool HillRoad(West.Road r) => r == West.Mulholland || r == West.Laurel || r == West.Coldwater || r == West.Glen || r == West.Entrada || r == West.SunsetOn || r == West.Adelaide || r == West.TopangaOn || r == West.MulHwy || r == West.GettyDrive || r == West.VermontCanyon || r == West.VillaDrive;

        IEnumerator HillRoadTour(Func<string, float, IEnumerator> snap, Action<string> note)
        {
            var land = Abroad.Coast; westSteps.Clear(); westSteps.Push(BuildWest(land)); while (!westWhole && Advance(westSteps)) { } Abroad.Here = land; Save.abroad = "west"; land.Root.gameObject.SetActive(true); You.ResetAll(); You.Grid = null;
            var top = West.LongStairs[0]; var at = West.W(top); Abroad.Feet = top.y; You.Place(at, 0); Rig.Mode = CameraRig.View.Overview; Rig.Bounds = Town.CamBounds; WestRush(at, 200); Rig.Snap(); yield return snap("3770-start", 1);
            // The long stairs, down and up, in a person's steps, and nobody steps off their sides.
            foreach (bool down in new[] { true, false })
            {
                var line = new List<Vector3>(West.LongStairs); if (!down) line.Reverse(); var me = West.W(line[0]); Abroad.Feet = line[0].y; me.y = 0; string stuck = "";
                for (int i = 1; i < line.Count && stuck == ""; i++) { var to = West.W(line[i]); to.y = 0; for (int n = 0; n < 900; n++) { var d = to - me; if (d.magnitude < 0.12f) break; var next = me + d.normalized * 0.12f; if (!Town.Walkable(next) || !Abroad.StepsTo(me, next, Abroad.Feet)) { var s = West.S(me.x, me.z); stuck = $" stuck at {s.x:0.0},{s.y:0.0}, feet {Abroad.Feet:0.0}"; break; } me = next; Abroad.Feet = Abroad.Level(me.x, me.z, Abroad.Feet); } }
                note($"{(stuck == "" && Mathf.Abs(Abroad.Feet - line[line.Count - 1].y) < 0.3f ? "PASS" : "FAIL")}  long stairs {(down ? "down" : "up")}{stuck}, feet end at {Abroad.Feet:0.0}");
            }
            WestLanes(land, note, r => HillRoad(r)); yield return snap("3771-lanes-checked", 1);
            Save.minute = 13 * 60; if (!InCar) { MyCar.gameObject.SetActive(true); EnterCar(); } Hud.CloseModal(); Rig.Bounds = Town.CamBounds; yield return WestDrives(snap, note, HillRoad); note(WestWhole());
        }
    }
}
