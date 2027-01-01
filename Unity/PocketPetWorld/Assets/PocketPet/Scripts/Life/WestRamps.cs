using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The drive-down garages of the homes and businesses you can buy out west. Under a home the ramp goes down through its
    /// garage court, at a business through the gap in the row beside it or off the plaza in front. Their shape is Basement.cs and
    /// their looks TownBasement.cs, like every other; here is where they are and how the ground leaves room for them.
    public partial class Basement
    {
        static void WestPlan()
        {
            foreach (var h in WestEstate.Homes)
            {
                // From the inner edge of the sidewalk: the court of a house in town begins there, on the coast highway it's two metres on.
                bool beach = h.Look == "beach"; float edge = beach ? 3 : 4.4f, walk = h.K == 2 ? 2 : 3; if (h.K == 5 || h.K >= 14 && h.K <= 18) walk = 4; var at = h.InCourt(-h.Side * (beach ? 5.5f : 6.3f), edge - 0.4f);
                var (style, stone, accent) = h.Look == "beach" || h.Look == "spanish" ? ("shore", "#F4EFE3", h.K == 2 ? "#A8553A" : h.K == 17 ? "#2F6E8C" : "#1F8FB2") : h.Look == "desert" ? ("desert", "#CFA97C", h.K == 7 ? "#C2602E" : "#2F7F7A") : h.Look == "ranch" ? ("ranch", "#CDBB97", h.K == 9 ? "#8A2E22" : h.K == 15 ? "#3F7A6E" : h.K == 18 ? "#A8612E" : h.K == 10 ? "#26303A" : "#3F5FA0")
                    : h.Look == "lodge" ? ("pine", "#8B867C", h.K == 12 ? "#2D5DA8" : "#5B3C26") : h.Look == "cottage" ? ("cottage", "#8D8A82", "#3F5A4A") : h.Look == "modern" ? ("city", "#C9CBCA", "#2B3A48") : ("tower", "#E4DCCB", h.K == 4 ? "#1F5A4C" : "#6E4A7A");
                All.Add(Under(FirstWest + h.K, h.Key, h.Name, at.x, at.z, h.Face, walk + 0.4f, beach ? 3 : 0, style, stone, accent, h.At.y));
            }
            // x and z are the middle of the ramp's mouth on the edge of the lot, in shore metres, turn the way it goes down
            // (0 inland, 90 toward the city, 270 toward the canyon) and walk how far it is to the curb.
            void W(int id, string shops, string name, float x, float y, float z, float turn, float walk, float shorter, string style, string stone)
            {
                var p = PocketPet.West.W(x, y, z); var b = Under(id, "", name, p.x, p.z, Mathf.Repeat(PocketPet.West.Yaw + turn, 360), walk, shorter, style, stone, WestEstate.Color(shops.Split(' ')[0]), y);
                b.Shops = System.Array.ConvertAll(shops.Split(' '), s => "biz:" + s); b.Plate = "OWNER"; b.LiftSign = b.Shops.Length > 1 ? "ELEVATOR TO THE SHOPS" : "ELEVATOR"; All.Add(b);
            }
            const float T = 18; const string white = "#F4EFE3", brick = "#9A5A44", field = "#8B867C";
            W(200, "wsurf", "Breakline Surf", -291, T, 454.7f, 90, 3, 3, "shore", white);
            W(201, "wgym wcoffee", "Boardwalk Iron  ·  Blackbird", 600.5f, 0, 105.25f, 270, 3.5f, 0, "city", "#C9CBCA");
            W(202, "wfish", "Carbon Beach Fish House", -3670, 0, PocketPet.West.C(-4000) + 18, 0, 7, 1.5f, "shore", white);
            W(203, "wrodeo", "Maison Rivelle", -540, T, 1625, 270, 3, 3, "tower", "#E8DDC8");
            W(204, "wstudio", "Strip Sound", -908, T, 1851.85f, 90, 4, 3, "city", "#B9BBC2");
            W(205, "wtalent", "Marquee Talent", -908, T, 2393.35f, 90, 4, 3, "main", "#A8705A");
            W(206, "wspa", "Moonwater Spa", -413, T, 2733.2f, 270, 4, 3, "city", "#D2D6D2");
            W(207, "wbank", "Pacific Crest", -255, T, 3270.4f, 90, 3, 0, "tower", "#D8CFBC");
            W(208, "wbrew", "Boxcar Brewing", -13, T, 3726, 270, 4, 0, "port", "#A6A9AB");
            W(209, "wstore", "Desert Star", -3621, T, 1672.75f, 90, 3, 3, "desert", "#CFA97C");
            W(210, "wdiner", "Mojave Diner", -5470, T, 1725.25f, 90, 3, 3, "desert", "#C9A27A");
            W(211, "wbbq", "Lonesome Oak", -630, T, 6466.85f, 90, 3, 3, "ranch", "#CDBB97");
            W(212, "wboots", "Saddleback Boots", 12, T, 6612.5f, 90, 3, 3, "ranch", "#C9B48C");
            W(213, "woil", "Lone Mesa", -110, T, 8470, 90, 3, 0, "tower", "#C9CBCA");
            W(214, "wtap", "Copperhead", -110, T, 9005.7f, 90, 3, 3, "main", brick);
            W(215, "wski", "Powder Day", -5011, T, 5623, 270, 3, 3, "pine", field);
            W(216, "wspring", "Old Town Hot Springs", -4989, T, 5701, 90, 3, 3, "pine", field);
            W(217, "wmine", "Blue Lantern", -4158.25f, T, 8011, 0, 3, 3, "pine", field);
            W(218, "wsushi", "Hoshi Omakase", -1732, T, 1595.5f, 270, 4, 3, "city", "#C9CBCA");
            W(219, "wcustom", "Cruise Night", -2130, T, 1496.7f, 270, 3, 3, "port", "#A6A9AB");
            W(220, "wdance", "Lankershim Sound", -2130, T, 1954.35f, 270, 3, 3, "city", "#B9BBC2");
            W(221, "wprops", "Backlot Props", -2018, T, 2514.6f, 270, 4, 3, "main", brick);
            W(222, "wtailor", "Ararat Bespoke", -2130, T, 3269.65f, 270, 3, 3, "tower", "#E8DDC8");
            W(223, "wpan", "Panaderia Estrella", -2554, T, 1727.4f, 270, 3, 3, "shore", white);
            W(224, "wcoyote", "Howling Coyote", -2554, T, 2245, 270, 3, 3, "ranch", "#C9B48C");
            W(225, "wcandy", "Oakmont Sweets", -2554, T, 3154.5f, 270, 3, 3, "main", "#A8705A");
        }

        static List<Basement> western;
        /// Only those out west.
        public static List<Basement> Western { get { if (western == null || western.Count == 0 || !All.Contains(western[0])) western = All.FindAll(b => b.West); return western; } }

        /// On the way down to a garage out west, or within `side` of it: nothing stands there, from the road to the back of the ramp.
        public static bool WestWay(float x, float z, float side)
        {
            foreach (var b in Western) { if (Mathf.Abs(b.Origin.x - x) > 40 || Mathf.Abs(b.Origin.z - z) > 40) continue; var q = b.Local(x, z); if (Mathf.Abs(q.x - b.RampX) < b.Wall + 0.4f + side && q.y > b.Street - 3 - side && q.y < b.Roof + 0.5f + side) return true; }
            return false;
        }
    }

    public static partial class West
    {
        /// Is this spot (shore metres) on the way down to a garage?
        public static bool AtRamp(float x, float z, float pad = 0) { var p = W(x, 0, z); return Basement.WestWay(p.x, p.z, pad + 0.3f); }
    }

    public partial class Town
    {
        /// The same for something in the piece that's being made, where it is in that piece. Never true at home.
        bool Ramped(Vector3 at, float side = 0.3f) { if (parcel == null || parcel.Cuts == null) return false; var p = parcel.W(at); return Basement.WestWay(p.x, p.z, side); }

        /// The holes a piece has to leave open. Null when no ramp comes near it.
        static List<(Rect, float)> CutsIn(Parcel s)
        {
            if (s.Ramp != null) return null; List<(Rect, float)> l = null; bool land = s.Box.width < 0.01f; var back = Quaternion.Euler(0, -s.Yaw, 0); /* a quarter's low ground holds whole blocks, and those reach out over its edge */ float pad = s.Name.StartsWith("LA far") ? 200 : 12; var near = Rect.MinMaxRect(s.Box.xMin - pad, s.Box.yMin - pad, s.Box.xMax + pad, s.Box.yMax + pad);
            foreach (var b in Basement.Western)
            {
                if (!land && !near.Overlaps(b.Cut)) continue; Vector3 p = back * (new Vector3(b.Cut.xMin, b.Origin.y, b.Cut.yMin) - s.At), q = back * (new Vector3(b.Cut.xMax, b.Origin.y, b.Cut.yMax) - s.At);
                (l ??= new List<(Rect, float)>()).Add((Rect.MinMaxRect(Mathf.Min(p.x, q.x), Mathf.Min(p.z, q.z), Mathf.Max(p.x, q.x), Mathf.Max(p.z, q.z)), p.y));
            }
            return l;
        }

        void PlanWestRamps()
        {
            foreach (var b in Basement.Western)
            {
                var g = b; WestParcels.Add(new Parcel { Name = "Garage " + b.Id, Ramp = b, Box = b.OnMap(Rect.MinMaxRect(b.RampX - b.Wall - 1, b.Street - 1, b.RampX + b.Wall + 1, b.Roof + 1)), Up = 300, First = 20, At = b.Origin, Yaw = b.Yaw, Lo = -1, Hi = 1e5f, Make = t => t.WestRampSteps(g) });
            }
        }

        IEnumerator WestRampSteps(Basement b)
        {
            Parking.Add(Rect.MinMaxRect(b.RampX - b.Wall - 1, b.Street, b.RampX + b.Wall + 1, b.Roof + 1));
            // Over the sidewalk from the curb: an apron up from the road, a slab, and down to the top of the ramp.
            var k = new Kit { Chart = true }; bool lodge = b.Style == "pine"; var slab = Surf.Get("concrete", b.Style == "desert" || b.Style == "ranch" ? "#CDBB9C" : "#CFCAC0"); var joint = Shapes.Mat(Shapes.Hex("#8F8A80"), 0.1f); float X = b.RampX, W = b.Wall + 0.35f, up = 0.155f;
            foreach (var (z0, z1, y0, y1) in new[] { (b.Street - 0.9f, b.Street - 0.05f, 0.03f, up), (b.Street - 0.05f, b.RampA - 0.6f, up, up), (b.RampA - 0.6f, b.RampA, up, 0.045f) })
            {
                k.Face(slab, V(X - W, y0, z0), V(X - W, y1, z1), V(X + W, y1, z1), V(X + W, y0, z0), Vector2.one * 0.3f);
                foreach (int e in new[] { -1, 1 }) { float x = X + e * W; Vector3 p0 = V(x, -0.1f, z0), p1 = V(x, y0, z0), p2 = V(x, y1, z1), p3 = V(x, -0.1f, z1); Vector2 T(Vector3 p) => new Vector2(p.z, p.y) / 2; if (e > 0) k.Quad(slab, p0, p1, p2, p3, T(p0), T(p1), T(p2), T(p3)); else k.Quad(slab, p3, p2, p1, p0, T(p3), T(p2), T(p1), T(p0)); }
            }
            for (float z = b.Street + 1.2f; z < b.RampA - 0.8f; z += 1.6f) k.Box(joint, V(X, up + 0.001f, z), V(W * 2 - 0.1f, 0.004f, 0.03f), 0, 0.5f, false, true); k.Box(joint, V(X, up + 0.001f, (b.Street + b.RampA) / 2), V(0.03f, 0.004f, b.RampA - b.Street - 1), 0, 0.5f, false, true);
            var steps = k.BuildSteps(root, "Garage driveway", false, true); while (steps.MoveNext()) yield return null; yield return null;
            if (lodge) { var snow = new SnowPile(); foreach (int e in new[] { -1, 1 }) for (float z = b.RampA + 1.5f; z < b.Roof; z += 2.1f) snow.Heap(V(X + e * (b.Wall + 0.75f), 0, z), 0.7f, 0.4f + (z * 7 % 1) * 0.15f, 1, z * 40); for (float x = -b.Wall; x < b.Wall; x += 1.1f) snow.Heap(V(X + x, 0, b.Roof + 1.0f), 0.75f, 0.5f, 0.8f, x * 60); snow.Build(root, PineSnow, "Drifts"); yield return null; }
            steps = BasementSteps(b, root, true); while (steps.MoveNext()) yield return null;
        }
    }
}
