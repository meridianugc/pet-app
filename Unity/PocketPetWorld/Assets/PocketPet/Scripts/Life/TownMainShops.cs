using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What's behind the glass on Main Street: a floor, walls, lights and fittings for every kind
    /// of shop, plus the two you can walk around in (Bean & Bloom and Fresh Basket).
    /// Everything is in the shop's own meters: x across, z in from the sidewalk.
    public partial class Town
    {
        static readonly string[] Goods = { "#C8452F", "#E2A32B", "#2F6F9F", "#4C8F4A", "#E8DFCB", "#7A3F6E", "#D9782E", "#2C3E50" };
        static readonly string[] Spines = { "#6E2B26", "#23425A", "#3C5A3A", "#B08B4A", "#E4DAC2", "#4A2F4F", "#8A4B2A", "#1F2630" };

        /// Moves parts from a piece of furniture's own space into the shop's.
        class Pen
        {
            public Kit K; public Vector3 At; public Quaternion Turn;
            public Pen(Kit k, float x, float z, float yaw = 0, float y = 0) { K = k; At = new Vector3(x, y, z); Turn = Quaternion.Euler(0, yaw, 0); }
            public Vector3 P(float x, float y, float z) => At + Turn * new Vector3(x, y, z);
            public void Box(Material m, float x, float y, float z, float sx, float sy, float sz, bool under = false) => K.Box(m, P(x, y, z), new Vector3(sx, sy, sz), Turn, Vector2.one * 0.5f, true, under);
            public void Cyl(Material m, float x, float y, float z, float r, float h, int sides = 12, float top = -1) => K.Cyl(m, P(x, y, z), r, h, sides, true, 0.5f, top);
            public void Tube(Material m, Vector3 a, Vector3 b, float r, int sides = 6) => K.Tube(m, P(a.x, a.y, a.z), P(b.x, b.y, b.z), r, sides);
            public void Ball(Material m, float x, float y, float z, float r, int sides = 8) { K.Dome(m, P(x, y, z), r, r, sides, 3); }
        }

        static Material Wood(string hex) => Sf("timber", hex);
        static Material Nickel => Surf.Get("brushed", "#B9BEC3") ?? Pt("#B9BEC3", 0.8f);

        void FitOut(MainShop s, Kit k, Kit glass, Transform inside, MainRoom room, float w, float deep, float door, int seed)
        {
            string floor = "planks", floorHex = "#9A7148", wallHex = "#E4DACB", backHex = "#D9CDB9";
            float floorZoom = 1;
            switch (s.Kind)
            {
                case "grocery": floor = "terrazzo"; floorHex = "#C9C2B4"; wallHex = "#E9E4D6"; backHex = "#3E6B4B"; break;
                case "cafe": floor = "planks"; floorHex = "#8A6340"; wallHex = "#EADFCB"; backHex = "#2F4A3C"; break;
                case "toys": floorHex = "#C49A66"; wallHex = "#DCE8EE"; backHex = "#8E6CDE"; break;
                case "books": floorHex = "#6E4A30"; wallHex = "#D8C9AC"; backHex = "#2A4A52"; break;
                case "salon": floor = "tile"; floorHex = "#D9D2C8"; wallHex = "#F0E1DC"; backHex = "#D9A7B4"; break;
                case "tattoo": floorHex = "#4A3528"; wallHex = "#6B3A2E"; backHex = "#2C2A2E"; break;
                case "desk": floor = "carpet"; floorHex = "#5B6470"; wallHex = "#D9D6CC"; backHex = "#8D99A6"; break;
                case "diner": floor = "tile"; floorHex = "#A9553F"; wallHex = "#E8D9BE"; backHex = "#7C2F22"; break;
                case "parts": floor = "concrete"; floorHex = "#8B8D8E"; wallHex = "#C7CBCE"; backHex = "#46566B"; break;
                case "flowers": floor = "brick"; floorHex = "#A87C62"; wallHex = "#E9EFE2"; backHex = "#A9C2A0"; break;
                case "clinic": case "pharmacy": floor = "terrazzo"; floorHex = "#D3D6D2"; wallHex = "#EEF2F0"; backHex = "#9CC9C2"; break;
                case "deli": case "bakery": floor = "tile"; floorHex = "#D7C6A4"; wallHex = "#EFE4CE"; backHex = "#A9713F"; break;
                case "laundry": floor = "tile"; floorHex = "#BFD0DA"; wallHex = "#E6EDF1"; backHex = "#7FA3C4"; break;
                case "tech": floor = "concrete"; floorHex = "#A9ABAE"; wallHex = "#DDE0E4"; backHex = "#4A5568"; break;
                case "clothes": floorHex = "#A98256"; wallHex = "#E7DFD0"; backHex = "#5A4636"; break;
                case "decor": floor = "planks"; floorHex = "#B89470"; wallHex = "#F1ECE3"; backHex = "#8FA88C"; break;
            }
            Material fm = Sf(floor, floorHex, floorZoom), wm = Sf("plaster", wallHex), bm = Sf("plaster", backHex), base1 = Pt("#EFE8DA", 0.4f);
            Slab(k, fm, -w, w, 0, 0.035f, 0.16f, deep);
            Slab(k, wm, -w, -w + 0.02f, 0, MainCeil, 0.25f, deep);
            Slab(k, wm, w - 0.02f, w, 0, MainCeil, 0.25f, deep);
            if (!s.Open) Slab(k, bm, -w, w, 0, MainCeil, deep, deep + 0.1f);
            else Slab(k, bm, -w, w, 0, MainCeil, deep - 0.02f, deep);
            Slab(k, wm, -w, w, 3.2f, MainCeil, 0.25f, 0.27f);
            // Ceiling, skirting and picture rail.
            Slab(k, Sf("plaster", "#F1EBDD"), -w, w, MainCeil, MainCeil + 0.05f, 0.25f, deep, true);
            foreach (int e in new[] { -1, 1 })
            {
                Slab(k, base1, e < 0 ? -w + 0.02f : w - 0.04f, e < 0 ? -w + 0.04f : w - 0.02f, 0.045f, 0.18f, 0.27f, deep);
                Slab(k, base1, e < 0 ? -w + 0.02f : w - 0.06f, e < 0 ? -w + 0.06f : w - 0.02f, 2.9f, 2.96f, 0.27f, deep, true);
            }
            Slab(k, base1, -w, w, 0.045f, 0.18f, deep - 0.05f, deep - 0.02f);
            // Lights: tracks or panels, and one real lamp so the room glows onto the sidewalk.
            bool cool = s.Kind == "clinic" || s.Kind == "pharmacy" || s.Kind == "laundry" || s.Kind == "tech" || s.Kind == "grocery" || s.Kind == "desk";
            var tube = Shapes.Glow(Shapes.Hex(cool ? "#F4F8FF" : "#FFE6BE"));
            for (float z = 1.4f; z < deep - 0.4f; z += 2.6f)
                for (float x = -w + 1.5f; x < w - 1; x += 2.7f)
                    if (cool) { k.Box(Pt("#D7DADD", 0.4f), V(x, MainCeil - 0.05f, z), V(1.3f, 0.08f, 0.24f), 0, 0.5f, true, true); k.Box(tube, V(x, MainCeil - 0.095f, z), V(1.2f, 0.01f, 0.16f), 0, 0.5f, true, true); }
                    else
                    {
                        k.Tube(Pt("#2B2B2E"), V(x, MainCeil, z), V(x, 2.75f, z), 0.008f, 5, false);
                        k.Cyl(Pt(seed % 2 == 0 ? "#2E3B34" : "#B07A3C", 0.6f), V(x, 2.58f, z), 0.17f, 0.18f, 14, false, 0.5f, 0.035f);
                        k.Dome(tube, V(x, 2.575f, z), 0.06f, 0.06f, 8, 2);
                    }
            int lamps = s.Open ? 2 : 1;
            for (int i = 0; i < lamps; i++)
            {
                var l = new GameObject("Shop light").AddComponent<Light>();
                l.transform.SetParent(inside, false);
                l.transform.localPosition = V(0, 2.9f, s.Open ? 2.6f + i * 4.4f : 2.0f);
                l.type = LightType.Point; l.range = s.Open ? 9 : 7.5f; l.intensity = s.Open ? 3.2f : 2.6f; l.shadows = LightShadows.None;
                l.color = Shapes.Hex(cool ? "#EAF2FF" : "#FFDDAE");
                l.enabled = false;
                room.Lamps.Add(l);
            }

            switch (s.Kind)
            {
                case "cafe": Cafe(s, k, glass, inside, w, deep); return;
                case "grocery": Grocery(s, k, glass, inside, w, deep); return;
            }
            WindowGoods(s.Kind, k, w, door, seed);
            float bz = deep - 0.25f;
            switch (s.Kind)
            {
                case "toys":
                    for (int i = 0; i < 4; i++) Shelf(new Pen(k, -w + 1.4f + i * (2 * w - 2.8f) / 3, bz), 2.0f, 2.3f, Goods, seed + i, 3, "#F2EADB");
                    Shelf(new Pen(k, -w + 0.3f, 2.4f, -90), 2.4f, 1.7f, Goods, seed + 9, 3, "#F2EADB");
                    Till(new Pen(k, 1.8f, 2.9f), 1.8f, "#F2EADB", "#8E6CDE");
                    // A train going round on its own little shelf, and a pile of bears.
                    for (int i = 0; i < 6; i++) Bear(new Pen(k, -2.6f + (i % 3) * 0.42f, 2.3f + (i / 3) * 0.4f, i * 40, i / 3 * 0.05f), i % 2 == 0 ? "#8A5A32" : "#D3B58A", 0.9f + (i % 3) * 0.2f);
                    break;
                case "decor": DecorWindow(inside, w, deep, seed); break;
                case "books":
                    for (int i = 0; i < 4; i++) Shelf(new Pen(k, -w + 1.4f + i * (2 * w - 2.8f) / 3, bz), 2.1f, 2.6f, Spines, seed + i, 1, "#5E3F28");
                    foreach (int e in new[] { -1, 1 }) Shelf(new Pen(k, e * (w - 0.3f), 2.3f, e * 90), 2.6f, 2.6f, Spines, seed + 5 + e, 1, "#5E3F28");
                    BookTable(new Pen(k, -2.2f, 2.4f, 12), seed);
                    Till(new Pen(k, 2.2f, 2.8f), 1.7f, "#5E3F28", "#1E5F74");
                    break;
                case "salon":
                    for (int i = 0; i < 3; i++)
                    {
                        float x = -w + 1.7f + i * (2 * w - 3.4f) / 2;
                        k.Box(Wood("#5A4636"), V(x, 1.55f, bz + 0.2f), V(1.1f, 1.5f, 0.06f));
                        k.Box(Pt("#DCE6EA", 0.98f), V(x, 1.55f, bz + 0.16f), V(0.96f, 1.36f, 0.03f));
                        for (int b = 0; b < 5; b++) foreach (int e in new[] { -1, 1 }) k.Dome(Shapes.Glow(Shapes.Hex("#FFF0D2")), V(x + e * 0.52f, 1.05f + b * 0.25f, bz + 0.14f), 0.035f, 0.03f, 6, 2);
                        k.Box(Wood("#CDB9A6"), V(x, 0.78f, bz), V(1.2f, 0.06f, 0.4f), 0, 0.5f, true, true);
                        for (int b = 0; b < 5; b++) k.Cyl(Pt(Goods[(b + i) % 8], 0.6f), V(x - 0.4f + b * 0.17f, 0.81f, bz + 0.05f), 0.03f, 0.12f + (b % 3) * 0.04f, 8);
                        SalonChair(new Pen(k, x, bz - 1.0f, 180));
                    }
                    break;
                case "tattoo":
                    Fit.InkWindow(k, w, deep, bz - 1.2f, seed);
                    break;
                case "desk":
                    Till(new Pen(k, 0, 2.9f), 3.6f, "#54606E", s.Color);
                    foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 2; i++) Chair(new Pen(k, e * (w - 0.6f), 1.6f + i * 0.7f, -e * 90), "#4A5560", Nickel);
                    k.Box(Pt(s.Color, 0.3f), V(0, 2.2f, deep - 0.04f), V(2.6f, 1.2f, 0.06f));
                    Letters(inside, V(0, 2.2f, deep - 0.08f), s.Name, Color.white, 2.4f, 0.8f);
                    foreach (int e in new[] { -1, 1 }) Flag(new Pen(k, e * 2.2f, deep - 0.4f), e < 0 ? "#B22234" : s.Color);
                    break;
                case "diner":
                    for (int i = 0; i < 3; i++) Booth(new Pen(k, -w + 1.2f + i * 1.9f, 2.2f), s.Color);
                    Till(new Pen(k, w - 1.7f, 3.1f), 2.8f, "#3A2620", s.Color);
                    for (int i = 0; i < 3; i++) Chalkboard(k, inside, V(w - 2.7f + i * 1.0f, 2.45f, deep - 0.05f), 0.92f, 0.75f, i, new[] { "Classics", "Specials", "Drinks" }[i]);
                    for (int i = 0; i < 4; i++) k.Box(Wood("#2E1D14"), V(-w + 0.9f + i * 1.0f, 2.0f + (i % 2) * 0.2f, deep - 0.03f), V(0.6f, 0.45f, 0.03f));
                    for (int i = 0; i < 4; i++) k.Box(Pt(Goods[i], 0.3f), V(-w + 0.9f + i * 1.0f, 2.0f + (i % 2) * 0.2f, deep - 0.05f), V(0.5f, 0.35f, 0.02f));
                    break;
                case "parts":
                    for (int i = 0; i < 4; i++) Shelf(new Pen(k, -w + 1.4f + i * (2 * w - 2.8f) / 3, bz), 2.1f, 2.4f, Goods, seed + i, 0, "#5B6570");
                    for (int i = 0; i < 4; i++) { TireStack(new Pen(k, -w + 0.8f + i * 0.75f, 2.0f), 4 - i % 2); }
                    Till(new Pen(k, 2.0f, 2.8f), 2.0f, "#3B4A63", "#E2A32B");
                    break;
                case "flowers":
                    for (int i = 0; i < 9; i++) Bucket(new Pen(k, -w + 0.7f + i * 1.0f, bz - 0.15f - (i % 2) * 0.35f, 0, i % 2 == 0 ? 0.5f : 0.045f), seed + i);
                    k.Box(Wood("#8A6A48"), V(0, 0.27f, bz), V(w * 1.9f, 0.46f, 0.5f));
                    Till(new Pen(k, 2.2f, 2.7f), 1.9f, "#C9B79C", "#5BAA6E");
                    for (int i = 0; i < 6; i++) Fern(new Pen(k, -w + 0.9f + i * 1.75f, 2.0f, i * 50, 2.35f));
                    break;
                case "clinic":
                    Till(new Pen(k, 0, 3.0f), 3.4f, "#E9EEEC", s.Color);
                    for (int i = 0; i < 4; i++) Chair(new Pen(k, -w + 0.7f, 1.3f + i * 0.62f, 90), "#7FB5AE", Nickel);
                    Fern(new Pen(k, w - 0.6f, 1.6f, 20, 0.5f)); k.Cyl(Pt("#E4E0D6"), V(w - 0.6f, 0.05f, 1.6f), 0.22f, 0.5f, 14);
                    Letters(inside, V(0, 2.3f, deep - 0.03f), "Reception", Shapes.Hex("#1F6B66"), 2.4f, 0.45f);
                    break;
                case "pharmacy":
                    for (int i = 0; i < 4; i++) Shelf(new Pen(k, -w + 1.4f + i * (2 * w - 2.8f) / 3, bz), 2.1f, 2.3f, Goods, seed + i, i % 2 * 2, "#F1F3F1");
                    foreach (int e in new[] { -1, 1 }) Shelf(new Pen(k, e * 2.8f, 2.2f), 1.8f, 1.4f, Goods, seed + 6 + e, 2, "#F1F3F1");
                    Till(new Pen(k, 0, 3.2f), 2.0f, "#E9EEEC", s.Color);
                    break;
                case "deli": case "bakery":
                    Case(new Pen(k, -0.8f, 2.9f), glass, w * 1.2f, s.Kind == "bakery", seed);
                    Till(new Pen(k, w - 1.2f, 2.9f), 1.4f, "#5A3E28", s.Color);
                    for (int i = 0; i < 3; i++) Shelf(new Pen(k, -w + 1.6f + i * 2.2f, bz), 2.0f, 2.2f, s.Kind == "bakery" ? new[] { "#B9793E", "#C98F4E", "#8F5A2C", "#D9AE72" } : Goods, seed + i, s.Kind == "bakery" ? 4 : 2, "#7A5636");
                    Chalkboard(k, inside, V(w - 1.3f, 2.35f, deep - 0.05f), 1.7f, 0.95f, seed, s.Kind == "bakery" ? "Baked today" : "Sandwiches");
                    break;
                case "laundry":
                    for (int i = 0; i < 9; i++) Washer(new Pen(k, -w + 0.75f + i * (2 * w - 1.5f) / 8, bz - 0.15f), i);
                    for (int i = 0; i < 9; i++) Washer(new Pen(k, -w + 0.75f + i * (2 * w - 1.5f) / 8, bz - 0.15f, 0, 1.02f), i + 4);
                    k.Box(Wood("#C9B28E"), V(0, 0.85f, 2.1f), V(3.2f, 0.05f, 0.9f), 0, 0.5f, true, true);
                    foreach (int e in new[] { -1, 1 }) k.Box(Nickel, V(e * 1.4f, 0.44f, 2.1f), V(0.06f, 0.8f, 0.8f));
                    for (int i = 0; i < 4; i++) k.Box(Sf("weave", Goods[i + 1]), V(-1.1f + i * 0.6f, 0.93f + (i % 2) * 0.03f, 2.1f), V(0.42f, 0.1f + (i % 2) * 0.06f, 0.34f), i * 9);
                    break;
                case "tech":
                    for (int i = 0; i < 3; i++)
                    {
                        float x = -w + 1.6f + i * (2 * w - 3.2f) / 2;
                        k.Box(Pt("#101216", 0.7f), V(x, 1.9f, deep - 0.05f), V(1.9f, 1.1f, 0.06f));
                        k.Box(Shapes.Glow(Shapes.Hex(new[] { "#3FA7FF", "#FF7A45", "#58D68D" }[i])), V(x, 1.9f, deep - 0.085f), V(1.8f, 1.0f, 0.01f));
                        k.Box(Wood("#C7A77C"), V(x, 0.85f, 2.6f), V(1.7f, 0.06f, 0.8f), 0, 0.5f, true, true);
                        foreach (int e in new[] { -1, 1 }) k.Box(Pt("#2B2E34"), V(x + e * 0.75f, 0.43f, 2.6f), V(0.05f, 0.8f, 0.7f));
                        for (int p = 0; p < 4; p++) { k.Box(Pt("#17191D", 0.8f), V(x - 0.6f + p * 0.4f, 0.92f, 2.55f), V(0.24f, 0.015f, 0.17f)); k.Box(Shapes.Glow(Shapes.Hex("#BFE3FF")), V(x - 0.6f + p * 0.4f, 1.0f, 2.64f), V(0.24f, 0.16f, 0.01f)); }
                    }
                    break;
                case "clothes":
                    for (int i = 0; i < 3; i++) Rack(new Pen(k, -w + 1.7f + i * (2 * w - 3.4f) / 2, 2.4f, i % 2 * 14), seed + i);
                    for (int i = 0; i < 4; i++) Shelf(new Pen(k, -w + 1.4f + i * (2 * w - 2.8f) / 3, bz), 2.0f, 2.0f, new[] { "#7A8B99", "#B9A78E", "#4A5A45", "#8C4B3F", "#E2D9C8", "#33404F" }, seed + i, 5, "#8A6A48");
                    break;
            }
        }

        // ---------- Fittings ----------

        /// A shelf unit against a wall (its back at local +z). fill: 0 boxes, 1 books, 2 bottles and jars, 3 toys, 4 loaves, 5 folded clothes.
        static void Shelf(Pen p, float w, float h, string[] colors, int seed, int fill, string wood)
        {
            // Pale units are painted steel; the rest are wood.
            Color.RGBToHSV(Shapes.Hex(wood), out _, out float sat, out _);
            var m = sat < 0.16f ? Pt(wood, 0.45f) : Sf("timber", wood); const float d = 0.36f;
            foreach (int e in new[] { -1, 1 }) p.Box(m, e * (w / 2 - 0.02f), h / 2, 0, 0.04f, h, d);
            p.Box(m, 0, h / 2, d / 2 - 0.01f, w, h, 0.02f);
            p.Box(m, 0, h + 0.02f, 0, w + 0.06f, 0.05f, d + 0.04f, true);
            p.Box(m, 0, 0.08f, 0, w, 0.12f, d);
            int rows = Mathf.Max(3, Mathf.RoundToInt(h / 0.4f));
            float gap = (h - 0.14f) / rows;
            var rng = new System.Random(seed * 31 + 7);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            for (int r = 0; r < rows; r++)
            {
                float y = 0.14f + r * gap;
                p.Box(m, 0, y, 0, w - 0.06f, 0.025f, d, true);
                if (fill == 0 || fill == 2) p.Box(Pt("#F4F1E8", 0.2f), 0, y + 0.0f, -d / 2 - 0.004f, w - 0.1f, 0.035f, 0.006f);
                y += 0.013f;
                float x = -w / 2 + 0.06f, room = gap - 0.05f;
                while (x < w / 2 - 0.08f)
                {
                    string hex = colors[rng.Next(colors.Length)];
                    float iw;
                    if (fill == 1)
                    {
                        // Books come in runs, with one leaning now and then.
                        iw = R(0.02f, 0.045f); float bh = Mathf.Min(room, R(0.2f, 0.3f));
                        if (x + iw > w / 2 - 0.05f) break;
                        p.Box(Pt(hex, 0.25f), x + iw / 2, y + bh / 2, -0.03f, iw - 0.002f, bh, R(0.17f, 0.23f));
                        if (rng.Next(3) == 0) p.Box(Pt("#D9B85F", 0.6f), x + iw / 2, y + bh * 0.75f, -0.146f, iw * 0.7f, 0.02f, 0.004f);
                        if (rng.Next(26) == 0) x += 0.1f;
                    }
                    else if (fill == 2)
                    {
                        iw = R(0.06f, 0.1f); float bh = Mathf.Min(room * 0.8f, R(0.12f, 0.26f));
                        var c = Pt(hex, 0.65f); int n = 1 + rng.Next(4);
                        for (int i = 0; i < n && x + iw < w / 2 - 0.05f; i++, x += iw)
                        {
                            p.Cyl(c, x + iw / 2, y, -0.08f, iw * 0.42f, bh * 0.75f, 8);
                            p.Cyl(Pt("#F2EFE6", 0.3f), x + iw / 2, y + bh * 0.2f, -0.08f, iw * 0.43f, bh * 0.3f, 8);
                            p.Cyl(Pt("#2B2D31", 0.4f), x + iw / 2, y + bh * 0.75f, -0.08f, iw * 0.2f, bh * 0.25f, 6);
                        }
                        x += 0.015f; continue;
                    }
                    else if (fill == 4)
                    {
                        iw = R(0.2f, 0.3f);
                        if (x + iw > w / 2 - 0.04f) break;
                        for (int i = 0; i < 3; i++) p.K.Dome(Pt(hex, 0.25f), p.P(x + iw / 2 + (i - 1) * iw * 0.24f, y, -0.05f), iw * 0.26f, 0.1f, 8, 3);
                    }
                    else if (fill == 5)
                    {
                        iw = 0.32f;
                        if (x + iw > w / 2 - 0.04f) break;
                        int n = 2 + rng.Next(4);
                        for (int i = 0; i < n; i++) p.Box(Sf("weave", colors[rng.Next(colors.Length)]), x + iw / 2, y + 0.02f + i * 0.042f, -0.02f, 0.28f, 0.038f, 0.26f);
                    }
                    else
                    {
                        iw = fill == 3 ? R(0.16f, 0.32f) : R(0.09f, 0.2f); float bh = Mathf.Min(room, R(0.12f, fill == 3 ? 0.3f : 0.28f));
                        int n = fill == 3 ? 1 : 1 + rng.Next(4);
                        string tag = colors[rng.Next(colors.Length)];
                        for (int i = 0; i < n && x + iw < w / 2 - 0.05f; i++, x += iw + 0.006f)
                        {
                            p.Box(Pt(hex, 0.35f), x + iw / 2, y + bh / 2, -0.02f, iw, bh, 0.24f);
                            p.Box(Pt(tag, 0.35f), x + iw / 2, y + bh * 0.62f, -0.143f, iw * 0.8f, bh * 0.3f, 0.004f);
                            p.Box(Pt("#F4F1E8", 0.3f), x + iw / 2, y + bh * 0.25f, -0.143f, iw * 0.6f, bh * 0.12f, 0.004f);
                        }
                        x += 0.02f; if (n == 0) break;
                        if (x + iw >= w / 2 - 0.05f) break;
                        continue;
                    }
                    x += iw;
                }
            }
        }

        /// The counter with a card reader, a screen and a jar of something by the till.
        static void Till(Pen p, float w, string wood, string color)
        {
            p.Box(Sf("timber", wood), 0, 0.5f, 0, w, 0.92f, 0.62f);
            p.Box(Pt(color, 0.4f), 0, 0.5f, -0.315f, w - 0.2f, 0.62f, 0.02f);
            p.Box(Sf("marble", "#D8D3C8"), 0, 0.985f, 0, w + 0.1f, 0.05f, 0.74f, true);
            p.Box(Pt("#1C1F24", 0.7f), w * 0.25f, 1.18f, 0.05f, 0.36f, 0.26f, 0.03f, true);
            p.Box(Shapes.Glow(Shapes.Hex("#CFE8FF")), w * 0.25f, 1.18f, 0.07f, 0.32f, 0.22f, 0.005f);
            p.Box(Pt("#1C1F24", 0.5f), w * 0.25f, 1.03f, 0.05f, 0.05f, 0.08f, 0.05f);
            p.Box(Pt("#2A2D33", 0.5f), w * 0.05f, 1.03f, -0.18f, 0.09f, 0.03f, 0.15f);
            p.Cyl(Pt("#DDE7E8", 0.9f), -w * 0.2f, 1.01f, -0.12f, 0.07f, 0.18f, 12);
            for (int i = 0; i < 6; i++) p.Ball(Pt(Goods[i], 0.6f), -w * 0.2f + (i % 3 - 1) * 0.03f, 1.17f, -0.12f + (i / 3 - 0.5f) * 0.04f, 0.025f, 6);
        }

        static void Chair(Pen p, string seat, Material leg)
        {
            foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) p.Tube(leg, V(e * 0.18f, 0.045f, f * 0.17f), V(e * 0.16f, 0.45f, f * 0.15f), 0.014f);
            p.Box(Sf("timber", seat), 0, 0.46f, 0, 0.42f, 0.035f, 0.4f, true);
            foreach (int e in new[] { -1, 1 }) p.Tube(leg, V(e * 0.17f, 0.46f, -0.18f), V(e * 0.17f, 0.88f, -0.24f), 0.014f);
            for (int i = 0; i < 3; i++) p.Box(Sf("timber", seat), 0, 0.64f + i * 0.1f, -0.21f - i * 0.013f, 0.38f, 0.06f, 0.015f, true);
        }

        static void Stool(Pen p, string seat)
        {
            var leg = Pt("#2B2D31", 0.5f);
            for (int i = 0; i < 4; i++) { float a = (i + 0.5f) * Mathf.PI / 2; p.Tube(leg, V(Mathf.Cos(a) * 0.2f, 0.045f, Mathf.Sin(a) * 0.2f), V(Mathf.Cos(a) * 0.12f, 0.72f, Mathf.Sin(a) * 0.12f), 0.013f); }
            p.K.Ring(leg, p.P(0, 0.28f, 0), 0.175f, 0.02f, 14);
            p.Cyl(Sf("timber", seat), 0, 0.72f, 0, 0.17f, 0.045f, 16);
        }

        static void RoundTable(Pen p, string top, float r = 0.36f)
        {
            var iron = Pt("#25272B", 0.5f);
            p.Cyl(iron, 0, 0.045f, 0, 0.24f, 0.025f, 16);
            p.Cyl(iron, 0, 0.07f, 0, 0.03f, 0.66f, 10);
            p.Cyl(Sf("timber", top), 0, 0.725f, 0, r, 0.03f, 22);
        }

        static void Cup(Pen p, float x, float y, float z, string hex = "#F2EDE2")
        {
            p.Cyl(Pt(hex, 0.7f), x, y, z, 0.065f, 0.008f, 12);
            p.Cyl(Pt(hex, 0.7f), x, y + 0.008f, z, 0.028f, 0.055f, 10, 0.04f);
            p.K.Disc(Pt("#4A2C18", 0.6f), p.P(x, y + 0.0635f, z), 0.034f, 10);
        }

        /// A chalkboard with a heading and lines of writing.
        static void Chalkboard(Kit k, Transform g, Vector3 at, float w, float h, int seed, string title)
        {
            k.Box(Wood("#6E4B30"), at, V(w + 0.08f, h + 0.08f, 0.03f), 0, 0.5f, true, true);
            k.Box(Pt("#22282A", 0.15f), at + V(0, 0, -0.012f), V(w, h, 0.02f));
            Letters(g, at + V(0, h * 0.34f, -0.026f), title, Shapes.Hex("#F3E6C4"), w * 0.9f, h * 0.24f);
            var chalk = Pt("#D9D6CA", 0.05f); var amber = Pt("#E0B060", 0.05f);
            int rows = Mathf.FloorToInt(h * 0.6f / 0.085f);
            for (int i = 0; i < rows; i++)
            {
                float y = at.y + h * 0.17f - i * 0.085f, lw = w * (0.38f + ((i * 5 + seed * 3) % 5) * 0.06f);
                k.Box(chalk, V(at.x - w * 0.42f + lw / 2, y, at.z - 0.024f), V(lw, 0.022f, 0.002f));
                k.Box(amber, V(at.x + w * 0.38f, y, at.z - 0.024f), V(w * 0.1f, 0.022f, 0.002f));
            }
        }

        static void Bear(Pen p, string hex, float s)
        {
            var m = Sf("carpet", hex); var light = Sf("carpet", "#E6D3B0");
            p.K.Dome(m, p.P(0, 0.05f, 0), 0.14f * s, 0.26f * s, 9, 4);
            p.K.Dome(m, p.P(0, 0.25f * s, 0), 0.1f * s, 0.15f * s, 9, 4);
            foreach (int e in new[] { -1, 1 })
            {
                p.K.Dome(m, p.P(e * 0.075f * s, 0.36f * s, 0), 0.035f * s, 0.05f * s, 6, 2);
                p.K.Dome(m, p.P(e * 0.1f * s, 0.05f, -0.13f * s), 0.055f * s, 0.09f * s, 7, 3);
                p.K.Dome(m, p.P(e * 0.14f * s, 0.14f * s, -0.04f * s), 0.045f * s, 0.09f * s, 7, 3);
                p.K.Dome(Pt("#17130F", 0.8f), p.P(e * 0.035f * s, 0.32f * s, -0.088f * s), 0.011f, 0.014f, 5, 2);
            }
            p.K.Dome(light, p.P(0, 0.27f * s, -0.07f * s), 0.045f * s, 0.05f * s, 7, 2);
        }

        static void BookTable(Pen p, int seed)
        {
            p.Box(Sf("timber", "#7A5436"), 0, 0.72f, 0, 1.6f, 0.05f, 0.9f, true);
            foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) p.Box(Sf("timber", "#7A5436"), e * 0.72f, 0.36f, f * 0.38f, 0.07f, 0.7f, 0.07f);
            for (int i = 0; i < 12; i++)
            {
                float x = -0.62f + (i % 4) * 0.41f, z = -0.28f + (i / 4) * 0.28f;
                int n = 2 + (i * 7 + seed) % 5;
                for (int b = 0; b < n; b++) { var q = new Pen(p.K, 0, 0) { At = p.P(x, 0.75f + b * 0.032f, z), Turn = p.Turn * Quaternion.Euler(0, (i * 17 + b * 11) % 14 - 7, 0) }; q.Box(Pt(Spines[(i + b) % 8], 0.3f), 0, 0.015f, 0, 0.17f, 0.03f, 0.23f); }
            }
        }

        static void SalonChair(Pen p)
        {
            var hide = Sf("leather", "#3A2C30");
            p.Cyl(Nickel, 0, 0.045f, 0, 0.26f, 0.03f, 16); p.Cyl(Nickel, 0, 0.07f, 0, 0.04f, 0.38f, 10);
            p.Box(hide, 0, 0.5f, 0, 0.56f, 0.12f, 0.52f, true);
            p.Box(hide, 0, 0.82f, -0.25f, 0.54f, 0.55f, 0.1f, true);
            foreach (int e in new[] { -1, 1 }) { p.Box(hide, e * 0.3f, 0.72f, 0, 0.07f, 0.05f, 0.42f, true); p.Tube(Nickel, V(e * 0.3f, 0.52f, 0.15f), V(e * 0.3f, 0.7f, 0.15f), 0.012f); }
            p.Box(Nickel, 0, 0.22f, 0.36f, 0.36f, 0.03f, 0.14f, true);
        }

        static void Booth(Pen p, string color)
        {
            var hide = Sf("leather", color); var wood = Sf("timber", "#4A3020");
            foreach (int e in new[] { -1, 1 })
            {
                p.Box(wood, e * 0.72f, 0.2f, 0, 0.42f, 0.32f, 1.1f);
                p.Box(hide, e * 0.7f, 0.42f, 0, 0.44f, 0.12f, 1.08f);
                p.Box(hide, e * 0.9f, 0.8f, 0, 0.12f, 0.66f, 1.08f);
                p.Box(wood, e * 0.9f, 1.15f, 0, 0.14f, 0.05f, 1.12f);
            }
            p.Box(Sf("marble", "#E3DCCB"), 0, 0.74f, 0, 0.72f, 0.04f, 1.0f, true);
            p.Cyl(Nickel, 0, 0.045f, 0, 0.04f, 0.68f, 10);
            p.Cyl(Pt("#C8322E", 0.6f), 0.05f, 0.76f, 0.38f, 0.025f, 0.15f, 8); p.Cyl(Pt("#E0B330", 0.6f), -0.04f, 0.76f, 0.4f, 0.025f, 0.15f, 8);
            foreach (int e in new[] { -1, 1 }) p.Cyl(Pt("#F4F1E8", 0.7f), e * 0.2f, 0.76f, -0.1f, 0.12f, 0.012f, 16);
        }

        static void TireStack(Pen p, int n)
        {
            var rubber = Pt("#1B1C1E", 0.25f);
            for (int i = 0; i < n; i++)
            {
                float y = 0.045f + i * 0.21f;
                p.K.Ring(rubber, p.P(0, y, 0), 0.31f, 0.2f, 20);
                p.K.Ring(rubber, p.P(0, y, 0), 0.2f, 0.2f, 16, 0, 360, true);
                for (int s = 0; s < 20; s++)
                {
                    float a = s * Mathf.PI / 10, b = (s + 1) * Mathf.PI / 10;
                    Vector3 D(float t, float r) => p.P(Mathf.Cos(t) * r, y + 0.2f, Mathf.Sin(t) * r);
                    p.K.Quad(rubber, D(a, 0.2f), D(b, 0.2f), D(b, 0.31f), D(a, 0.31f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                }
            }
        }

        static readonly string[] Petals = { "#D9455F", "#F2C14E", "#F4EFE4", "#B07CD8", "#F28AA8", "#E8743B" };

        /// A tin bucket of cut flowers.
        static void Bucket(Pen p, int seed)
        {
            p.Cyl(Sf("corrugated", "#A3A9AC", 4), 0, 0, 0, 0.13f, 0.3f, 12, 0.17f);
            var stem = Pt("#4C7A3C", 0.15f);
            for (int i = 0; i < 14; i++)
            {
                float a = i * 2.4f, r = 0.03f + (i % 5) * 0.035f, h = 0.5f + ((i * 7 + seed) % 5) * 0.035f;
                var q = V(Mathf.Cos(a) * r, h, Mathf.Sin(a) * r);
                p.Tube(stem, V(q.x * 0.4f, 0.28f, q.z * 0.4f), q, 0.005f, 4);
                p.K.Dome(Pt(Petals[(seed + (i % 3 == 0 ? 1 : 0)) % 6], 0.2f), p.P(q.x, q.y - 0.01f, q.z), 0.042f, 0.045f, 7, 2);
                if (i % 2 == 0) p.K.Dome(stem, p.P(q.x * 0.9f, q.y - 0.14f, q.z * 0.9f), 0.05f, 0.03f, 5, 2);
            }
        }

        /// A leafy plant: arching fronds from the middle.
        static void Fern(Pen p, float s = 1)
        {
            var a = Pt("#4F7F3F", 0.25f); var b = Pt("#6C9A4C", 0.25f);
            for (int i = 0; i < 16; i++)
            {
                float yaw = i * 137.5f, len = (0.32f + (i % 4) * 0.06f) * s, up = (0.3f - (i % 3) * 0.08f) * s;
                var d = Quaternion.Euler(0, yaw, 0) * Vector3.forward; var side = Quaternion.Euler(0, yaw + 90, 0) * Vector3.forward * 0.035f * s;
                var o = Vector3.zero; var m = d * len * 0.55f + Vector3.up * up; var e = d * len + Vector3.up * (up * 0.45f);
                var mat = i % 2 == 0 ? a : b;
                Vector3 W(Vector3 q) => p.P(q.x, q.y, q.z);
                foreach (int f in new[] { 0, 1 })
                {
                    var sd = f == 0 ? side : -side;   // both faces
                    p.K.Quad(mat, W(o - sd * 0.3f), W(m - sd), W(m + sd), W(o + sd * 0.3f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                    p.K.Tri(mat, W(m - sd), W(e), W(m + sd), Vector2.zero, Vector2.up, Vector2.right);
                }
            }
        }

        /// The glass case of cakes and pastries, or cheeses and hams.
        static void Case(Pen p, Kit glass, float w, bool sweet, int seed)
        {
            p.Box(Sf("timber", "#5A3E28"), 0, 0.3f, 0.1f, w, 0.5f, 0.7f);
            p.Box(Nickel, 0, 0.58f, 0.1f, w, 0.06f, 0.72f);
            foreach (int e in new[] { -1, 1 }) p.Box(Nickel, e * (w / 2 - 0.015f), 0.95f, 0.1f, 0.03f, 0.7f, 0.7f);
            p.Box(Nickel, 0, 1.31f, 0.12f, w, 0.04f, 0.66f, true);
            p.Box(Shapes.Glow(Shapes.Hex("#FFEFD0")), 0, 1.285f, -0.1f, w - 0.1f, 0.012f, 0.05f, true);
            glass.Box(Pane, p.P(0, 0.95f, -0.24f), V(w - 0.04f, 0.7f, 0.008f), p.Turn, Vector2.one * 0.5f);
            glass.Box(Pane, p.P(0, 0.93f, 0.02f), V(w - 0.06f, 0.012f, 0.42f), p.Turn, Vector2.one * 0.5f);
            string[] cakes = { "#C98A4B", "#5A3420", "#F0DDBE", "#E8A7B4", "#B8662E" }, meats = { "#B4574A", "#E8C15A", "#D98A7A", "#F0E0A8", "#7E3A30" };
            for (int row = 0; row < 2; row++)
            {
                float y = row == 0 ? 0.61f : 0.94f, z = row == 0 ? 0.0f : 0.06f;
                for (float x = -w / 2 + 0.2f; x < w / 2 - 0.12f; x += 0.3f)
                {
                    int i = Mathf.RoundToInt(x * 10) + seed + row * 3; i = Mathf.Abs(i);
                    p.Cyl(Pt("#F4F1E8", 0.7f), x, y, z, 0.12f, 0.012f, 14);
                    if (!sweet) { var m = Pt(meats[i % 5], 0.4f); if (i % 2 == 0) p.Box(m, x, y + 0.07f, z, 0.17f, 0.11f, 0.15f); else p.K.Tube(m, p.P(x - 0.09f, y + 0.07f, z), p.P(x + 0.09f, y + 0.07f, z), 0.06f, 12); }
                    else if (i % 3 == 0) { p.Cyl(Pt(cakes[i % 5], 0.3f), x, y + 0.012f, z, 0.1f, 0.09f, 16); p.Cyl(Pt(cakes[(i + 2) % 5], 0.4f), x, y + 0.1f, z, 0.102f, 0.02f, 16); for (int c = 0; c < 6; c++) p.Ball(Pt("#B3262E", 0.7f), x + Mathf.Cos(c) * 0.07f, y + 0.12f, z + Mathf.Sin(c) * 0.07f, 0.014f, 6); }
                    else for (int c = 0; c < 5; c++) p.K.Dome(Pt(cakes[(i + c / 3) % 5], 0.35f), p.P(x + (c % 3 - 1) * 0.07f, y + 0.012f + c / 3 * 0.04f, z + (c / 3 - 0.5f) * 0.08f), 0.045f, 0.05f, 8, 3);
                    p.Box(Pt("#FBF8EF", 0.2f), x, y + 0.03f, z - 0.17f, 0.08f, 0.045f, 0.004f);
                }
            }
        }

        static void Washer(Pen p, int i)
        {
            p.Box(Pt("#E9ECEE", 0.6f), 0, 0.53f, 0, 0.74f, 0.96f, 0.66f);
            p.Box(Pt("#2E3F63", 0.4f), 0, 0.93f, -0.335f, 0.7f, 0.12f, 0.012f);
            p.Box(Shapes.Glow(Shapes.Hex(i % 3 == 0 ? "#FF9B45" : "#7FE0B0")), 0.22f, 0.93f, -0.345f, 0.12f, 0.04f, 0.004f);
            var c = p.P(0, 0.52f, -0.32f); var f = p.Turn * Vector3.back;
            p.K.Tube(Nickel, c, c + f * 0.05f, 0.25f, 22);
            p.K.Tube(Pt("#20262C", 0.95f), c, c + f * 0.056f, 0.2f, 22);
            if (i % 3 == 0) for (int s = 0; s < 4; s++) p.K.Tube(Pt(Goods[(i + s) % 8], 0.4f), p.P((s - 1.5f) * 0.07f, 0.45f + (s % 2) * 0.05f, -0.37f), p.P((s - 1.5f) * 0.07f, 0.45f + (s % 2) * 0.05f, -0.378f), 0.05f, 8);
        }

        static void Rack(Pen p, int seed)
        {
            foreach (int e in new[] { -1, 1 }) { p.Tube(Nickel, V(e * 0.75f, 0.05f, 0), V(e * 0.75f, 1.5f, 0), 0.016f); p.Tube(Nickel, V(e * 0.75f, 0.06f, -0.22f), V(e * 0.75f, 0.06f, 0.22f), 0.016f); }
            p.Tube(Nickel, V(-0.75f, 1.5f, 0), V(0.75f, 1.5f, 0), 0.016f);
            string[] c = { "#7A8B99", "#B9A78E", "#4A5A45", "#8C4B3F", "#E2D9C8", "#33404F", "#C08A3E" };
            for (int i = 0; i < 16; i++)
            {
                var m = Sf("weave", c[(i / 2 + seed) % 7]);
                float x = -0.68f + i * 0.09f, h = 0.7f + (i / 2 + seed) % 3 * 0.12f;
                p.Box(m, x, 1.44f - h / 2, 0, 0.035f, h, 0.42f, true);
                p.Box(m, x, 1.36f, 0, 0.05f, 0.1f, 0.5f, true);
            }
        }

        static void Flag(Pen p, string color)
        {
            p.Cyl(Pt("#C9A24B", 0.8f), 0, 0.045f, 0, 0.14f, 0.04f, 12); p.Cyl(Pt("#7A5636", 0.5f), 0, 0.08f, 0, 0.015f, 2.2f, 8);
            for (int i = 0; i < 5; i++) p.Box(Sf("weave", i % 2 == 0 ? color : "#EDE7DA"), 0.06f + i * 0.055f, 1.65f, 0.02f * (i % 2), 0.06f, 1.05f - i * 0.03f, 0.02f, true);
        }

        /// What stands on the window ledge.
        static void WindowGoods(string kind, Kit k, float w, float door, int seed)
        {
            for (float x = -w + 0.6f; x < w - 0.3f; x += 0.62f)
            {
                if (Mathf.Abs(x - door) < 1.35f) continue;
                int i = Mathf.Abs(Mathf.RoundToInt(x * 7)) + seed;
                var p = new Pen(k, x, 0.48f, (i * 23) % 30 - 15, 0.55f);
                switch (kind)
                {
                    case "toys": if (i % 2 == 0) { p.At.y = 0.5f; Bear(p, i % 4 == 0 ? "#8A5A32" : "#C9A06A", 1.1f); } else for (int b = 0; b < 6; b++) p.Box(Pt(Goods[(b + i) % 8], 0.5f), (b % 3 - 1) * 0.11f + b / 3 * 0.05f, 0.05f + b / 3 * 0.1f, 0, 0.1f, 0.1f, 0.1f); break;
                    case "books": for (int b = 0; b < 2; b++) { var q = new Pen(k, x + (b - 0.5f) * 0.26f, 0.48f, 0, 0.55f); k.Box(Pt(Spines[(i + b) % 8], 0.35f), q.P(0, 0.15f, 0), V(0.2f, 0.29f, 0.03f), Quaternion.Euler(12, 0, 0), Vector2.one * 0.5f); k.Box(Pt("#E9DDBE", 0.2f), q.P(0, 0.19f, -0.02f), V(0.14f, 0.08f, 0.005f), Quaternion.Euler(12, 0, 0), Vector2.one * 0.5f); } break;
                    case "flowers": p.At.y = 0.55f; Bucket(p, i); break;
                    case "clothes":
                        // A half figure in this season's shirt.
                        p.Cyl(Pt("#3A2C22", 0.4f), 0, 0, 0, 0.12f, 0.02f, 12); p.Cyl(Pt("#C9A24B", 0.7f), 0, 0.02f, 0, 0.012f, 0.35f, 6);
                        var cloth = Sf("weave", new[] { "#8C4B3F", "#33404F", "#C9B79C", "#4A5A45" }[i % 4]);
                        p.Cyl(cloth, 0, 0.35f, 0, 0.14f, 0.3f, 12, 0.12f); p.Cyl(cloth, 0, 0.65f, 0, 0.12f, 0.24f, 12, 0.19f); p.K.Dome(cloth, p.P(0, 0.89f, 0), 0.19f, 0.07f, 12, 2); p.Cyl(Pt("#E6D9C2", 0.3f), 0, 0.93f, 0, 0.05f, 0.1f, 10);
                        break;
                    case "bakery": case "deli": case "diner":
                        p.Cyl(Pt("#EFE9DC", 0.7f), 0, 0, 0, 0.05f, 0.14f, 10); p.Cyl(Pt("#EFE9DC", 0.7f), 0, 0.14f, 0, 0.19f, 0.015f, 18);
                        for (int b = 0; b < 6; b++) p.K.Dome(Pt(new[] { "#C98A4B", "#B8662E", "#E3B878" }[(b + i) % 3], 0.3f), p.P(Mathf.Cos(b * 1.05f) * 0.1f, 0.155f, Mathf.Sin(b * 1.05f) * 0.1f), 0.055f, 0.06f, 8, 3);
                        break;
                    case "salon": case "pharmacy": case "clinic":
                        for (int b = 0; b < 4; b++) p.Cyl(Pt(new[] { "#E8B7C2", "#F4EFE6", "#9CC9C2", "#D8B36A" }[(b + i) % 4], 0.7f), (b - 1.5f) * 0.1f, 0, (b % 2) * 0.08f, 0.035f, 0.14f + (b % 3) * 0.05f, 10);
                        if (i % 3 == 0) Fern(new Pen(k, x, 0.6f, 0, 0.6f), 0.7f);
                        break;
                    case "parts": p.K.Tube(Pt("#C8322E", 0.6f), p.P(0, 0.12f, 0), p.P(0, 0.12f, 0.24f), 0.11f, 16); p.K.Tube(Nickel, p.P(0, 0.12f, -0.02f), p.P(0, 0.12f, 0.0f), 0.07f, 14); break;
                    case "tech": p.Box(Pt("#15171B", 0.8f), 0, 0.17f, 0, 0.42f, 0.27f, 0.02f, true); p.Box(Shapes.Glow(Shapes.Hex(new[] { "#59B4FF", "#FF8E5C", "#7DE0A6" }[i % 3])), 0, 0.17f, -0.012f, 0.39f, 0.24f, 0.004f); p.Box(Pt("#15171B", 0.5f), 0, 0.015f, 0.02f, 0.2f, 0.02f, 0.14f); break;
                    default: Fern(new Pen(k, x, 0.5f, i * 30, 0.72f), 0.8f); p.Cyl(Sf("rooftile", "#A8593C", 3), 0, 0, 0, 0.08f, 0.17f, 12, 0.11f); break;
                }
            }
        }

        // ---------- Bean & Bloom ----------

        void Cafe(MainShop s, Kit k, Kit glass, Transform g, float w, float deep)
        {
            var shop = g.parent;
            // Brick on the left, green panels round the counter, tile behind the machine.
            Slab(k, Sf("brick", "#A8654E", 1.6f), -w + 0.02f, -w + 0.05f, 0.18f, 2.9f, 0.27f, deep);
            Slab(k, Sf("tile", "#E6E0D2", 2), 0.4f, w - 0.03f, 0.95f, 2.05f, deep - 0.045f, deep - 0.02f);
            // Counter: an L with the pastry case at the near end.
            var front = Pt("#2F4A3C", 0.4f); var stone = Sf("marble", "#DCD5C8");
            Slab(k, front, 1.0f, 3.6f, 0.045f, 0.98f, 6.0f, 6.65f);
            for (float x = 1.15f; x < 3.5f; x += 0.42f) Slab(k, Pt("#3A5B4A", 0.4f), x, x + 0.32f, 0.2f, 0.86f, 5.985f, 6.0f);
            Slab(k, stone, 0.95f, 3.7f, 0.98f, 1.03f, 5.92f, 6.72f, true);
            Case(new Pen(k, -0.15f, 6.25f), glass, 2.1f, true, 5);
            // Behind it: the long bench, the machine, grinders, cups up to the ceiling.
            Slab(k, front, 0.2f, w - 0.05f, 0.045f, 0.88f, deep - 0.68f, deep - 0.05f);
            Slab(k, Wood("#9A6F46"), 0.15f, w - 0.05f, 0.88f, 0.94f, deep - 0.74f, deep - 0.05f, true);
            Espresso(new Pen(k, 2.3f, deep - 0.38f, 0, 0.94f));
            for (int i = 0; i < 2; i++)
            {
                var q = new Pen(k, 1.35f - i * 0.32f, deep - 0.35f, 0, 0.94f);
                q.Box(Pt("#24262A", 0.6f), 0, 0.17f, 0, 0.2f, 0.32f, 0.26f); q.Cyl(Pt("#8A6A4A", 0.85f), 0, 0.33f, 0, 0.07f, 0.2f, 12, 0.1f); q.Cyl(Pt("#24262A", 0.6f), 0, 0.53f, 0, 0.1f, 0.02f, 12);
            }
            foreach (var y in new[] { 1.55f, 1.95f })
            {
                Slab(k, Wood("#7A5436"), 0.5f, w - 0.3f, y, y + 0.035f, deep - 0.32f, deep - 0.045f, true);
                for (float x = 0.62f; x < w - 0.4f; x += 0.105f)
                {
                    int i = Mathf.RoundToInt(x * 10);
                    var c = Pt(new[] { "#F2EDE2", "#2F4A3C", "#C9764A", "#E3C58C" }[(i / 5) % 4], 0.65f);
                    k.Cyl(c, V(x, y + 0.035f, deep - 0.2f), 0.036f, 0.085f, 9, true, 0.5f, 0.042f);
                    if (i % 3 == 0) k.Cyl(c, V(x, y + 0.12f, deep - 0.2f), 0.036f, 0.085f, 9, true, 0.5f, 0.042f);
                }
            }
            string[] heads = { "Coffee", "Cold", "Bakery" };
            for (int i = 0; i < 3; i++) Chalkboard(k, g, V(1.25f + i * 1.45f, 2.68f, deep - 0.06f), 1.3f, 0.72f, i, heads[i]);
            Letters(g, V(-2.7f, 2.3f, deep - 0.03f), "bean & bloom", Shapes.Hex("#EBDDBB"), 3.4f, 0.6f);
            // Till, tip jar, a vase.
            var till = new Pen(k, 1.6f, 6.3f, 0, 1.03f);
            till.Box(Pt("#1C1F24", 0.7f), 0, 0.17f, 0.1f, 0.3f, 0.22f, 0.02f, true); till.Box(Shapes.Glow(Shapes.Hex("#CFE8FF")), 0, 0.17f, 0.114f, 0.27f, 0.19f, 0.004f); till.Box(Pt("#1C1F24", 0.5f), 0, 0.03f, 0.1f, 0.12f, 0.05f, 0.1f);
            till.Box(Pt("#2A2D33", 0.5f), 0.32f, 0.02f, -0.15f, 0.09f, 0.03f, 0.15f);
            till.Cyl(Pt("#DDE7E8", 0.9f), 0.62f, 0, -0.15f, 0.06f, 0.16f, 12); for (int i = 0; i < 5; i++) till.Box(Pt("#7C9A6A", 0.2f), 0.6f + i * 0.012f, 0.13f, -0.15f, 0.004f, 0.1f, 0.06f);
            Bucket(new Pen(k, 3.35f, 6.25f, 0, 1.03f), 3);
            for (int i = 0; i < 3; i++) for (int c = 0; c < 4; c++) k.Cyl(Pt("#F2EDE2", 0.3f), V(2.7f + i * 0.1f, 1.03f + c * 0.03f, 6.45f), 0.036f, 0.1f, 9, true, 0.5f, 0.045f);

            // Tables, each with someone's cup on it.
            var spots = new[] { V(-3.7f, 0, 2.5f), V(-3.7f, 0, 4.6f), V(-3.7f, 0, 6.7f), V(-1.6f, 0, 3.6f) };
            for (int i = 0; i < spots.Length; i++)
            {
                RoundTable(new Pen(k, spots[i].x, spots[i].z), "#A9764A");
                Chair(new Pen(k, spots[i].x, spots[i].z - 0.62f, 0), "#5E3F28", Pt("#25272B", 0.5f));
                Chair(new Pen(k, spots[i].x, spots[i].z + 0.62f, 180), "#5E3F28", Pt("#25272B", 0.5f));
                var t = new Pen(k, spots[i].x, spots[i].z, i * 35);
                if (i != 3) Cup(t, 0.12f, 0.755f, 0.1f, i % 2 == 0 ? "#F2EDE2" : "#2F4A3C");
                t.Cyl(Pt("#C9D8D6", 0.9f), -0.05f, 0.755f, -0.05f, 0.028f, 0.09f, 8); t.Ball(Pt(Petals[i % 6], 0.2f), -0.05f, 0.9f, -0.05f, 0.03f, 7); t.Tube(Pt("#4C7A3C"), V(-0.05f, 0.8f, -0.05f), V(-0.05f, 0.9f, -0.05f), 0.004f, 4);
                MainSolid(shop, spots[i].x - 0.3f, spots[i].x + 0.3f, spots[i].z - 0.3f, spots[i].z + 0.3f);
            }
            // The bar along the window, for watching the street.
            Slab(k, Wood("#8A5E3A"), 1.35f, w - 0.08f, 1.0f, 1.05f, 0.3f, 0.72f, true);
            foreach (var x in new[] { 1.5f, w - 0.3f }) k.Tube(Pt("#25272B", 0.5f), V(x, 0.045f, 0.6f), V(x, 1.0f, 0.6f), 0.02f, 8, false);
            for (int i = 0; i < 4; i++) Stool(new Pen(k, 1.9f + i * 0.85f, 1.12f), "#8A5E3A");
            Cup(new Pen(k, 2.75f, 0.52f, 0, 1.05f), 0, 0, 0); Fern(new Pen(k, 4.6f, 0.52f, 0, 1.2f), 0.6f); k.Cyl(Sf("rooftile", "#A8593C", 3), V(4.6f, 1.05f, 0.52f), 0.07f, 0.15f, 12, true, 0.5f, 0.09f);
            MainSolid(shop, 1.35f, w, 0.2f, 0.75f);
            // The Bloom half: buckets on crates by the door, plants hung in the window.
            for (int i = 0; i < 5; i++)
            {
                float x = -w + 0.6f + (i % 3) * 0.62f, z = 0.62f + (i / 3) * 0.45f, y = i < 3 ? 0.42f : 0.045f;
                if (i < 3) Crate(new Pen(k, x, z, 0, 0.045f), 0.5f, 0.36f, 0.42f);
                Bucket(new Pen(k, x + (i >= 3 ? 0.3f : 0), z, 0, y), i + 2);
            }
            MainSolid(shop, -w, -w + 2.2f, 0.2f, 1.3f);
            for (int i = 0; i < 4; i++)
            {
                float x = -w + 0.9f + i * 1.15f;
                if (Mathf.Abs(x) < 1) continue;
                k.Cyl(Pt("#C9A06A", 0.3f), V(x, 2.35f, 0.65f), 0.09f, 0.16f, 10, true, 0.5f, 0.13f); Fern(new Pen(k, x, 0.65f, i * 40, 2.5f), 1.1f);
                foreach (int e in new[] { -1, 1 }) k.Tube(Pt("#D9CDB4", 0.1f), V(x + e * 0.1f, 2.5f, 0.65f), V(x, 3.45f, 0.65f), 0.004f, 4, false);
            }
            for (int i = 0; i < 4; i++) { k.Box(Wood("#2E1D14"), V(-w + 0.07f, 1.75f + (i % 2) * 0.25f, 2.2f + i * 1.4f), V(0.03f, 0.62f, 0.5f)); k.Box(Pt(new[] { "#D8C7A0", "#7C9A8A", "#C9764A", "#3E5868" }[i], 0.15f), V(-w + 0.09f, 1.75f + (i % 2) * 0.25f, 2.2f + i * 1.4f), V(0.02f, 0.52f, 0.4f)); k.Dome(Pt("#F0E3C8", 0.15f), V(-w + 0.085f, 1.72f + (i % 2) * 0.25f, 2.2f + i * 1.4f), 0.1f, 0.13f, 10, 3); }
            // The right side: bags of beans on a dresser, two armchairs over a rug, a lamp.
            Slab(k, Pt("#3A5B4A", 0.4f), w - 0.05f, w - 0.03f, 0.18f, 1.1f, 0.9f, 5.9f); Slab(k, front, w - 0.08f, w - 0.03f, 1.1f, 1.16f, 0.9f, 5.9f, true);
            Shelf(new Pen(k, w - 0.28f, 4.9f, 90), 1.9f, 2.0f, new[] { "#C9A26B", "#2F4A3C", "#E3D3B0", "#7A4A2E", "#C9764A" }, 21, 0, "#7A5436");
            MainSolid(shop, w - 0.5f, w, 3.9f, 5.9f);
            k.Cyl(Sf("carpet", "#8C5A44"), V(3.55f, 0.04f, 3.0f), 1.15f, 0.012f, 28);
            foreach (var (ax, az, ay) in new[] { (4.3f, 3.35f, 250f), (3.0f, 2.45f, 40f) })
            {
                var c = new Pen(k, ax, az, ay); var hide = Sf("leather", "#8A5230");
                c.Box(hide, 0, 0.27f, 0, 0.74f, 0.26f, 0.7f); c.Box(hide, 0, 0.44f, 0.04f, 0.54f, 0.1f, 0.58f); c.Box(hide, 0, 0.62f, -0.32f, 0.74f, 0.52f, 0.14f);
                foreach (int e in new[] { -1, 1 }) { c.Box(hide, e * 0.33f, 0.46f, 0.02f, 0.13f, 0.2f, 0.66f); foreach (int f in new[] { -1, 1 }) c.Cyl(Pt("#2B2018"), e * 0.3f, 0.045f, f * 0.28f, 0.025f, 0.1f, 8); }
                MainSolid(shop, ax - 0.35f, ax + 0.35f, az - 0.35f, az + 0.35f);
            }
            RoundTable(new Pen(k, 3.65f, 2.9f, 0, -0.22f), "#7A5436", 0.27f); Cup(new Pen(k, 3.65f, 2.9f), 0.06f, 0.535f, 0.05f);
            k.Cyl(Pt("#25272B", 0.5f), V(w - 0.35f, 0.045f, 2.35f), 0.14f, 0.025f, 16); k.Cyl(Pt("#25272B", 0.5f), V(w - 0.35f, 0.07f, 2.35f), 0.013f, 1.5f, 8); k.Cyl(Shapes.Glow(Shapes.Hex("#FFDFA8")), V(w - 0.35f, 1.5f, 2.35f), 0.2f, 0.26f, 18, false, 0.5f, 0.14f);
            foreach (var (pz, hex, inner) in new[] { (1.5f, "#D9A441", "#7A3B30"), (3.1f, "#8FB0A4", "#F0E3C8") }) { k.Box(Wood("#2E1D14"), V(w - 0.045f, 1.95f, pz), V(0.03f, 0.8f, 0.62f)); k.Box(Pt(hex, 0.15f), V(w - 0.062f, 1.95f, pz), V(0.02f, 0.7f, 0.52f)); k.Tube(Pt(inner, 0.15f), V(w - 0.07f, 1.98f, pz), V(w - 0.076f, 1.98f, pz), 0.17f, 24); }
            k.Box(Sf("weave", "#7A3B30"), V(-1.4f, 0.052f, 2.0f), V(1.8f, 0.012f, 1.2f));
            MainSolid(shop, -1.25f, 3.7f, 5.9f, 6.75f);
            MainSolid(shop, 0.1f, w, deep - 0.75f, deep);
            // The flap in the counter keeps guests out front.
            MainSolid(shop, 3.7f, w, 6.2f, 6.5f);
            Slab(k, Wood("#7A5436"), 3.7f, w - 0.05f, 0.92f, 0.97f, 6.1f, 6.6f, true);

            // The people: a barista, two regulars and someone at the window.
            var barista = MainPerson(g, "Casual2_Female", 2, 1, 5, 0, V(2.1f, 0.045f, 7.5f), 180, false, Gesture.Kind.Pour, V(2.1f, 1.05f, 6.6f));
            MainPerson(g, "Casual_Male", 1, 2, 2, 3, V(-3.7f, 0.045f, 5.22f), 180, true, Gesture.Kind.Sip, V(-3.7f, 0.85f, 4.75f));
            MainPerson(g, "Suit_Female", 3, 0, 9, 1, V(-3.7f, 0.045f, 3.98f), 0, true, Gesture.Kind.Talk, null);
            MainPerson(g, "Casual3_Female", 0, 3, 6, 2, V(3.6f, 0.045f, 1.12f), 180, true, Gesture.Kind.Type, V(3.6f, 1.1f, 0.6f), 0.76f);

            var order = MainThing(g, "bean-counter", "Bean & Bloom counter", V(1.6f, 1.0f, 6.3f), V(1.6f, 1.2f, 0.9f), V(1.6f, 0, 5.4f), s.North ? 0 : 180);
            order.Add(new Act { Name = "Order a latte · $6", Minutes = 8, Cost = 6, Main = Need.Energy, Gain = 260, Also = new[] { (Need.Fun, 60f), (Need.Bladder, -40f) }, Prop = "mug", Line = "A latte, please. Extra foam.", Done = "She drew a little flower in the foam." });
            order.Add(new Act { Name = "Get a warm muffin · $4", Minutes = 8, Cost = 4, Main = Need.Hunger, Gain = 210, Also = new[] { (Need.Fun, 40f) }, Prop = "plate", Line = "Is that one still warm?" });
            order.Add(new Act { Name = "Buy flowers · $12", Minutes = 5, Cost = 12, Main = Need.Fun, Gain = 160, Also = new[] { (Need.Social, 60f) }, Line = "These ones, the yellow.", Done = "The whole kitchen will smell like spring." });
            order.Add(new Act { Name = "Chat with the barista", Minutes = 15, Main = Need.Social, Gain = 80, Trains = Skill.Charisma, Xp = 30, Line = "Busy morning?" });
            var seat = MainThing(g, "bean-table", "Table by the wall", V(-1.6f, 0.5f, 3.6f), V(1.0f, 1.0f, 1.6f), V(-1.6f, 0, 2.6f), s.North ? 0 : 180);
            seat.Seat = g.TransformPoint(V(-1.6f, 0.045f, 2.98f)); seat.SeatYaw = s.North ? 0 : 180; seat.SeatHeight = 0.48f;
            seat.Add(new Act { Name = "Sit with a coffee · $5", Minutes = 30, Cost = 5, Main = Need.Energy, Gain = 70, Also = new[] { (Need.Fun, 24f), (Need.Bladder, -14f) }, Pose = Pose.Sit, Prop = "mug", Line = "Best seat in town." });
            seat.Add(new Act { Name = "Read for a while", Minutes = 45, Main = Need.Fun, Gain = 30, Trains = Skill.Creativity, Xp = 20, Pose = Pose.Sit, Prop = "book" });
            if (barista != null) barista.name = "Barista";
        }

        static void Crate(Pen p, float w, float h, float d)
        {
            var m = Sf("timber", "#A98256");
            foreach (int e in new[] { -1, 1 })
            {
                for (int i = 0; i < 3; i++) { float y = h * (i + 0.5f) / 3; p.Box(m, 0, y, e * d / 2, w, h / 3 - 0.02f, 0.015f); p.Box(m, e * w / 2, y, 0, 0.015f, h / 3 - 0.02f, d); }
                foreach (int f in new[] { -1, 1 }) p.Box(m, e * (w / 2 - 0.02f), h / 2, f * (d / 2 - 0.02f), 0.035f, h, 0.035f);
            }
            p.Box(m, 0, 0.015f, 0, w, 0.02f, d);
        }

        static void Espresso(Pen p)
        {
            var red = Pt("#8E2A22", 0.75f); var dark = Pt("#1F2124", 0.5f);
            foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) p.Cyl(Nickel, e * 0.42f, 0, f * 0.2f, 0.02f, 0.08f, 8);
            p.Box(red, 0, 0.32f, 0.08f, 1.0f, 0.46f, 0.36f);
            p.Box(Nickel, 0, 0.1f, -0.04f, 0.98f, 0.05f, 0.5f); p.Box(dark, 0, 0.13f, -0.16f, 0.86f, 0.01f, 0.22f);
            p.Box(Nickel, 0, 0.5f, -0.12f, 0.98f, 0.13f, 0.16f, true); p.Box(Nickel, 0, 0.57f, 0.04f, 1.0f, 0.03f, 0.48f);
            foreach (var x in new[] { -0.24f, 0.24f })
            {
                p.Cyl(Nickel, x, 0.37f, -0.17f, 0.05f, 0.08f, 14); p.Tube(dark, V(x, 0.36f, -0.2f), V(x, 0.34f, -0.38f), 0.016f, 8);
                foreach (int e in new[] { -1, 1 }) p.Cyl(Pt("#F2EDE2", 0.7f), x + e * 0.03f, 0.135f, -0.17f, 0.024f, 0.055f, 9, 0.032f);
            }
            foreach (int e in new[] { -1, 1 }) p.Tube(Nickel, V(e * 0.44f, 0.45f, -0.22f), V(e * 0.47f, 0.18f, -0.28f), 0.008f);
            for (int i = 0; i < 8; i++) p.Cyl(Pt("#F2EDE2", 0.7f), -0.38f + i * 0.108f, 0.585f, 0.06f, 0.035f, 0.07f, 9, 0.042f);
        }

        // ---------- Fresh Basket ----------

        void Grocery(MainShop s, Kit k, Kit glass, Transform g, float w, float deep)
        {
            var shop = g.parent;
            Letters(g, V(-2.6f, 2.75f, deep - 0.03f), "Dairy & cold", Shapes.Hex("#F3EDDA"), 3f, 0.42f);
            Letters(g, V(2.7f, 2.75f, deep - 0.03f), "Fresh every day", Shapes.Hex("#F3EDDA"), 3f, 0.42f);
            // Produce up front on the left: tilted wooden trays of fruit and greens, with a striped roof.
            string[,] fruit = { { "#C8322E", "0.045" }, { "#E8862A", "0.045" }, { "#E9C93A", "0.042" }, { "#5E9A3A", "0.05" }, { "#7A2F55", "0.03" }, { "#A8C255", "0.045" }, { "#D9552E", "0.038" }, { "#3F7A3A", "0.06" } };
            for (int row = 0; row < 2; row++)
                for (int i = 0; i < 4; i++)
                {
                    float x = -w + 0.75f + i * 0.85f, z = 1.55f + row * 1.35f;
                    int kind = row * 4 + i;
                    var p = new Pen(k, x, z);
                    var wood = Sf("timber", "#A87E52");
                    p.Box(wood, 0, 0.3f, 0, 0.8f, 0.5f, 0.75f);
                    k.Box(wood, p.P(0, 0.62f, 0), V(0.82f, 0.03f, 0.8f), Quaternion.Euler(-14, 0, 0), Vector2.one * 0.5f);
                    var tilt = Quaternion.Euler(-14, 0, 0);
                    foreach (int e in new[] { -1, 1 }) { k.Box(wood, p.P(0, 0.62f, 0) + tilt * V(e * 0.4f, 0.07f, 0), V(0.02f, 0.14f, 0.8f), tilt, Vector2.one * 0.5f); k.Box(wood, p.P(0, 0.62f, 0) + tilt * V(0, 0.07f, e * 0.39f), V(0.82f, 0.14f, 0.02f), tilt, Vector2.one * 0.5f); }
                    float r = float.Parse(fruit[kind, 1], System.Globalization.CultureInfo.InvariantCulture);
                    var skin = Pt(fruit[kind, 0], 0.45f); var leaf = Pt("#4C7A3C", 0.2f);
                    int across = Mathf.FloorToInt(0.76f / (r * 2.05f)), along = Mathf.FloorToInt(0.74f / (r * 2.05f));
                    for (int a = 0; a < across; a++)
                        for (int b = 0; b < along; b++)
                        {
                            float jx = ((a * 7 + b * 13) % 5 - 2) * 0.003f, jy = ((a * 5 + b * 3) % 4) * 0.006f;
                            var c = p.P(0, 0.62f, 0) + tilt * V(-0.38f + (a + 0.5f) * r * 2.05f + jx, 0.05f + jy, -0.37f + (b + 0.5f) * r * 2.05f);
                            k.Dome(skin, c, r, r, 8, 3);
                            if (kind == 3 || kind == 7) k.Dome(leaf, c + Vector3.up * r * 0.7f, r * 0.8f, r * 0.6f, 5, 2);
                        }
                    k.Box(Pt("#22282A", 0.15f), p.P(0, 0.9f, 0.36f), V(0.3f, 0.2f, 0.012f)); k.Box(Pt("#E9E2CF", 0.1f), p.P(0, 0.92f, 0.352f), V(0.2f, 0.03f, 0.004f)); k.Box(Pt("#E0B060", 0.1f), p.P(0.03f, 0.86f, 0.352f), V(0.12f, 0.03f, 0.004f));
                }
            MainSolid(shop, -w, -w + 3.75f, 1.1f, 2.0f);
            MainSolid(shop, -w, -w + 3.75f, 2.45f, 3.35f);
            // Big painted fruit over the produce, on green boards.
            for (int i = 0; i < 4; i++)
            {
                float z = 1.2f + i * 1.75f; string[] c = { "#D9552E", "#E9B93A", "#8FB04A", "#7A2F55" };
                k.Box(Pt("#2E6B41", 0.3f), V(-w + 0.045f, 2.1f, z), V(0.03f, 1.1f, 1.35f));
                k.Box(Pt("#F1EAD6", 0.2f), V(-w + 0.062f, 2.1f, z), V(0.01f, 0.98f, 1.23f));
                k.Tube(Pt(c[i], 0.25f), V(-w + 0.065f, 2.06f, z), V(-w + 0.074f, 2.06f, z), 0.32f, 26);
                k.Tube(Pt("#F6EFDC", 0.2f), V(-w + 0.07f, 2.16f, z - 0.12f), V(-w + 0.078f, 2.16f, z - 0.12f), 0.06f, 14);
                k.Box(Pt("#5B4630"), V(-w + 0.072f, 2.42f, z), V(0.012f, 0.14f, 0.03f)); k.Tube(Pt("#4C7A3C", 0.25f), V(-w + 0.07f, 2.42f, z + 0.1f), V(-w + 0.08f, 2.42f, z + 0.1f), 0.07f, 10);
            }
            // Checkout on the right: belt, screen, bags, the rack of candy that gets you.
            var co = new Pen(k, 3.3f, 2.6f, 90);
            co.Box(Pt("#3E5C48", 0.4f), 0, 0.45f, 0, 2.2f, 0.82f, 0.62f); co.Box(Nickel, 0, 0.88f, 0, 2.24f, 0.04f, 0.66f, true); co.Box(Pt("#1D1F22", 0.35f), -0.35f, 0.905f, 0, 1.3f, 0.012f, 0.44f);
            co.Box(Pt("#1C1F24", 0.6f), 0.55f, 1.2f, 0.16f, 0.3f, 0.24f, 0.03f, true); co.Box(Shapes.Glow(Shapes.Hex("#CFE8FF")), 0.55f, 1.2f, 0.178f, 0.27f, 0.2f, 0.004f); co.Box(Pt("#1C1F24", 0.5f), 0.55f, 0.99f, 0.16f, 0.04f, 0.2f, 0.04f);
            for (int i = 0; i < 5; i++) co.Box(Pt(Goods[(i * 3) % 8], 0.4f), -0.8f + i * 0.2f, 0.96f + (i % 2) * 0.03f, 0.03f * (i % 3 - 1), 0.12f, 0.1f + (i % 2) * 0.06f, 0.09f);
            for (int i = 0; i < 2; i++) { co.Box(Sf("concrete", "#B08A5C"), 0.9f, 1.05f, -0.1f + i * 0.2f, 0.2f, 0.3f, 0.13f); }
            Slab(k, Pt("#2E6B41", 0.4f), 2.75f, 3.85f, 2.55f, 2.95f, 2.55f, 2.6f, true); Letters(g, V(3.3f, 2.75f, 2.53f), "Checkout 1", Color.white, 1f, 0.3f);
            foreach (var x in new[] { 2.9f, 3.7f }) k.Tube(Pt("#2B2D31"), V(x, 2.95f, 2.575f), V(x, MainCeil, 2.575f), 0.006f, 4, false);
            MainSolid(shop, 2.95f, 3.65f, 1.45f, 3.75f);
            Shelf(new Pen(k, 2.35f, 4.1f), 0.9f, 1.2f, Goods, 77, 0, "#C9CDC6"); MainSolid(shop, 1.9f, 2.8f, 3.9f, 4.3f);
            // Two rows of shelves down the store, stocked on both sides, with a sign over each aisle.
            foreach (var x in new[] { -2.3f, 0.9f })
            {
                foreach (int e in new[] { -1, 1 })
                    for (int i = 0; i < 2; i++) Shelf(new Pen(k, x + e * 0.19f, 5.15f + i * 1.62f, -e * 90), 1.6f, 1.75f, Goods, Mathf.RoundToInt(x * 10) + e * 3 + i * 5 + 40, (i + (e + 1) / 2) % 2 * 2, "#D5D8D0");
                MainSolid(shop, x - 0.38f, x + 0.38f, 4.3f, 7.6f);
            }
            string[] aisles = { "1  Cereal & snacks", "2  Pantry", "3  Bakery & drinks" };
            for (int i = 0; i < 3; i++)
            {
                float x = new[] { -3.8f, -0.7f, 2.6f }[i];
                k.Box(Pt("#2E6B41", 0.35f), V(x, 2.7f, 4.6f), V(1.5f, 0.36f, 0.03f), 0, 0.5f, true, true); Letters(g, V(x, 2.7f, 4.58f), aisles[i], Color.white, 1.4f, 0.26f);
                foreach (int e in new[] { -1, 1 }) k.Tube(Pt("#2B2D31"), V(x + e * 0.6f, 2.88f, 4.6f), V(x + e * 0.6f, MainCeil, 4.6f), 0.006f, 4, false);
            }
            for (int i = 0; i < 3; i++) Shelf(new Pen(k, w - 0.24f, 5.2f + i * 1.45f, 90), 1.4f, 2.1f, i == 0 ? new[] { "#B9793E", "#C98F4E", "#8F5A2C", "#D9AE72" } : Goods, 60 + i, i == 0 ? 4 : 2, "#A87E52");
            MainSolid(shop, w - 0.5f, w, 4.4f, 8.9f);
            // Cold cases across the back, lit, with glass doors.
            for (int i = 0; i < 9; i++)
            {
                float x = -w + 0.62f + i * 1.06f;
                if (x > w - 1.0f) break;
                var p = new Pen(k, x, deep - 0.4f);
                p.Box(Pt("#2B3036", 0.5f), 0, 0.12f, 0, 1.06f, 0.2f, 0.72f); p.Box(Pt("#2B3036", 0.5f), 0, 2.2f, 0, 1.06f, 0.24f, 0.72f, true);
                foreach (int e in new[] { -1, 1 }) p.Box(Pt("#2B3036", 0.5f), e * 0.51f, 1.15f, 0, 0.05f, 1.9f, 0.72f);
                p.Box(Shapes.Glow(Shapes.Hex("#DCE9F2")), 0, 1.15f, 0.33f, 0.98f, 1.9f, 0.02f);
                for (int r = 0; r < 5; r++)
                {
                    float y = 0.24f + r * 0.37f;
                    p.Box(Pt("#D6DBDF", 0.5f), 0, y, 0.05f, 0.96f, 0.02f, 0.5f, true);
                    var c1 = Pt(Goods[(i * 2 + r) % 8], 0.55f); var c2 = Pt("#F1F2EE", 0.5f);
                    for (int n = 0; n < 8; n++)
                    {
                        float bx = -0.42f + n * 0.12f;
                        if ((i + r) % 3 == 0) { p.Cyl(c2, bx, y + 0.01f, -0.1f, 0.05f, 0.18f, 8); p.Cyl(c1, bx, y + 0.19f, -0.1f, 0.022f, 0.05f, 6); }
                        else if ((i + r) % 3 == 1) { p.Box(c1, bx, y + 0.12f, -0.1f, 0.095f, 0.22f, 0.1f); p.Box(c2, bx, y + 0.15f, -0.152f, 0.075f, 0.06f, 0.004f); }
                        else { p.Cyl(c1, bx, y + 0.01f, -0.1f, 0.04f, 0.2f, 8); p.Cyl(c1, bx, y + 0.21f, -0.1f, 0.018f, 0.07f, 6); }
                    }
                }
                glass.Box(Pane, p.P(0, 1.15f, -0.34f), V(0.97f, 1.86f, 0.01f), 0, 0.5f);
                p.Box(Nickel, 0.42f, 1.15f, -0.38f, 0.025f, 0.7f, 0.03f);
            }
            MainSolid(shop, -w, w, deep - 0.8f, deep);
            // Carts and baskets just inside the door.
            for (int i = 0; i < 3; i++) Cart(new Pen(k, 1.55f, 1.0f + i * 0.3f, 0));
            MainSolid(shop, 1.3f, 1.85f, 0.6f, 2.0f);
            for (int i = 0; i < 6; i++) new Pen(k, -1.4f, 0.62f, i * 2, 0.045f + i * 0.07f).Box(Pt("#2E8A4A", 0.5f), 0, 0.05f, 0, 0.42f, 0.06f, 0.3f);
            k.Box(Sf("weave", "#3A443C"), V(0, 0.052f, 0.9f), V(1.8f, 0.012f, 1.1f));

            MainPerson(g, "Casual2_Male", 3, 0, 4, 1, V(4.15f, 0.045f, 2.2f), 270, false, Gesture.Kind.Type, V(3.5f, 1.05f, 2.2f));
            MainPerson(g, "OldClassy_Female", 1, 5, 7, 4, V(-3.0f, 0.045f, 3.85f), 180, false, Gesture.Kind.Swipe, V(-3.0f, 0.8f, 3.3f));
            MainPerson(g, "Casual_Bald", 4, 0, 10, 3, V(-0.6f, 0.045f, 6.6f), 90, false, Gesture.Kind.Text, null);

            float face = s.North ? 0 : 180;
            var bins = MainThing(g, "fresh-produce", "Fruit and vegetables", V(-w + 2, 0.7f, 2.9f), V(3.4f, 0.8f, 0.9f), V(-w + 2, 0, 3.8f), face + 180);
            bins.Add(new Act { Name = "Eat an apple · $1", Minutes = 5, Cost = 1, Main = Need.Hunger, Gain = 220, Line = "Crunchy.", Anim = "pickup", Loop = false });
            bins.Add(new Act { Name = "Fruit bowl for home · $9", Minutes = 6, Cost = 9, Main = Need.Hunger, Gain = 320, Also = new[] { (Need.Fun, 50f) }, Anim = "pickup", Loop = false, Line = "The oranges look good today." });
            var cold = MainThing(g, "fresh-cold", "Cold drinks", V(-0.6f, 1.1f, deep - 0.5f), V(3f, 2f, 0.7f), V(-0.7f, 0, deep - 1.35f), face);
            cold.Add(new Act { Name = "Grab a cold soda · $2", Minutes = 5, Cost = 2, Main = Need.Energy, Gain = 160, Also = new[] { (Need.Fun, 80f), (Need.Bladder, -60f) }, Prop = "mug", Line = "Ice cold." });
            cold.Add(new Act { Name = "Lunch box to go · $8", Minutes = 12, Cost = 8, Main = Need.Hunger, Gain = 270, Prop = "plate" });
            var pay = MainThing(g, "fresh-checkout", "Checkout", V(3.3f, 0.8f, 2.6f), V(0.8f, 1.2f, 2.2f), V(2.55f, 0, 2.6f), s.North ? 90 : 270);
            pay.Add(new Act { Name = "Do the weekly shop · $45", Minutes = 25, Cost = 45, Main = Need.Hunger, Gain = 200, Also = new[] { (Need.Social, 30f) }, Trains = Skill.Cooking, Xp = 60, Line = "Got everything? I think so.", Done = "Bags of real food. The kitchen is ready." });
            pay.Add(new Act { Name = "Chat in line", Minutes = 10, Main = Need.Social, Gain = 90, Line = "Always the slow line, huh?" });
        }

        static void Cart(Pen p)
        {
            foreach (int e in new[] { -1, 1 })
            {
                for (int i = 0; i < 4; i++) p.Tube(Nickel, V(e * 0.24f, 0.5f + i * 0.12f, -0.35f), V(e * 0.27f, 0.5f + i * 0.12f, 0.4f), 0.006f, 4);
                for (int i = 0; i < 6; i++) p.Tube(Nickel, V(e * 0.25f, 0.5f, -0.35f + i * 0.15f), V(e * 0.25f, 0.9f, -0.35f + i * 0.15f), 0.005f, 4);
                p.Tube(Nickel, V(e * 0.24f, 0.14f, -0.38f), V(e * 0.24f, 0.98f, 0.42f), 0.011f, 6);
                foreach (var z in new[] { -0.36f, 0.34f }) p.Tube(Pt("#1D1F22"), V(e * 0.24f - 0.012f, 0.11f, z), V(e * 0.24f + 0.012f, 0.11f, z), 0.06f, 10);
                p.Tube(Nickel, V(e * 0.24f, 0.17f, -0.38f), V(e * 0.24f, 0.17f, 0.36f), 0.011f, 6);
            }
            for (int i = 0; i < 6; i++) p.Tube(Nickel, V(-0.24f + i * 0.096f, 0.5f, -0.35f), V(-0.24f + i * 0.096f, 0.5f, 0.4f), 0.005f, 4);
            p.Tube(Pt("#2E8A4A", 0.5f), V(-0.27f, 0.98f, 0.44f), V(0.27f, 0.98f, 0.44f), 0.018f, 8);
        }

        // ---------- People and things in the shops ----------

        Avatar MainPerson(Transform g, string model, int skin, int hair, int top, int bottom, Vector3 at, float yaw, bool sit, Gesture.Kind kind, Vector3? touch, float seat = 0.48f)
        {
            var a = Avatar.Spawn(g, model, skin, hair, top, bottom, "Townsperson");
            if (a == null) return null;
            a.transform.localPosition = at + (sit ? Vector3.up * (seat + Sim.SitLift) : Vector3.zero);
            a.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            if (sit) a.Freeze("sitdown"); else a.Play("idle", false, true);
            if (kind != Gesture.Kind.None) a.gameObject.AddComponent<Gesture>().Set(kind, touch.HasValue ? g.TransformPoint(touch.Value) : (Vector3?)null, true);
            if (!sit && touch.HasValue && (kind == Gesture.Kind.Type || kind == Gesture.Kind.Count || kind == Gesture.Kind.Pour)) Keeper.On(a);
            return a;
        }

        Thing MainThing(Transform g, string id, string title, Vector3 at, Vector3 size, Vector3 stand, float face)
        {
            var go = new GameObject(title);
            go.transform.SetParent(g, false);
            go.transform.localPosition = at;
            go.AddComponent<BoxCollider>().size = size;
            var t = go.AddComponent<Thing>();
            t.Id = id; t.Title = title;
            t.Stand = g.TransformPoint(stand); t.Stand.y = 0; t.Face = Mathf.Repeat(face, 360); t.Seat = t.Stand;
            return t;
        }
    }
}
