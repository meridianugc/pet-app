using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The Strip: Art Deco hotels in ice cream colors, with eyebrows over the windows, a stepped
    /// tower over the door, round corners, neon that comes on at night, cafe terraces out front
    /// and pools behind.
    public partial class Town
    {
        /// The shops of Palm Shores (numbers 200 and up).
        static readonly MainShop[] PalmUnits =
        {
            new MainShop { Name = "Flamingo Room", Color = "#C93A78", Kind = "diner", Frame = "#F4EFE6", Awning = "#F08DB2" },
            new MainShop { Name = "Swell Threads", Color = "#1F8F93", Kind = "clothes", Frame = "#F4EFE6", Awning = "#58C2BC" },
            new MainShop { Name = "Gelato Luna", Color = "#E8829B", Kind = "bakery", Frame = "#FFFFFF", Awning = "#F6B7C6" },
            new MainShop { Name = "Neon Palm", Color = "#1D1A2C", Kind = "diner", Frame = "#15131F" },
            new MainShop { Name = "Sea Glass Gifts", Color = "#4C9C8C", Kind = "toys", Frame = "#F4EFE6", Awning = "#8ECFBE" },
            new MainShop { Name = "Salt & Lime", Color = "#6E9A2E", Kind = "diner", Frame = "#F5F0E0", Awning = "#B5D65A" },
            new MainShop { Name = "Sunny's Swimwear", Color = "#F0A52E", Kind = "clothes", Frame = "#FFFFFF", Awning = "#FFD166" },
            new MainShop { Name = "Golden Hour Salon", Color = "#D9764A", Kind = "salon", Frame = "#F7EFE2", Awning = "#F2A679" },
            new MainShop { Name = "Tropic Juice", Color = "#E8642E", Kind = "deli", Frame = "#FFFFFF", Awning = "#FFB347" },
            new MainShop { Name = "Club Mirage", Color = "#3A1F5C", Kind = "diner", Frame = "#1A1426" },
            new MainShop { Name = "Coral Reef Records", Color = "#C2453C", Kind = "books", Frame = "#26282B", Awning = "#E8694F" },
            new MainShop { Name = "Palm & Petal", Color = "#3F7F5C", Kind = "flowers", Frame = "#F4EFE6", Awning = "#7FBF96" },
            new MainShop { Name = "Hot Shades", Color = "#22262E", Kind = "clinic", Frame = "#F2C14E" },
            new MainShop { Name = "Midnight Tacos", Color = "#A8322E", Kind = "diner", Frame = "#2B1A16", Awning = "#D9503F" },
            new MainShop { Name = "Shoreline Vintage", Color = "#8E6A9E", Kind = "clothes", Frame = "#F1EADC", Awning = "#B99AC8" },
            new MainShop { Name = "Kelp Street Boards", Color = "#2B3A4A", Kind = "parts", Frame = "#E8642E" },
            // The Boardwalk.
            new MainShop { Name = "Big Swirl Ice Cream", Color = "#E8829B", Kind = "bakery", Frame = "#FFFFFF", Awning = "#F6B7C6" },
            new MainShop { Name = "Donut Dune", Color = "#D9668A", Kind = "bakery", Frame = "#FFFFFF", Awning = "#FFD166" },
            new MainShop { Name = "Swell Time Surf", Color = "#1F6FB2", Kind = "clothes", Frame = "#FFFFFF", Awning = "#5FB6D9" },
            new MainShop { Name = "Top Dog", Color = "#C8322E", Kind = "diner", Frame = "#F7E9C8", Awning = "#FFC23D" },
            new MainShop { Name = "Sunny Side Shades", Color = "#F0A52E", Kind = "clinic", Frame = "#22262E", Awning = "#FFD166" },
            new MainShop { Name = "Taco Tide", Color = "#2FA7A0", Kind = "diner", Frame = "#F7E9C8", Awning = "#E8642E" },
            new MainShop { Name = "The Crab Pot", Color = "#B8402E", Kind = "diner", Frame = "#F4EFE6", Awning = "#E8694F" },
            new MainShop { Name = "Salty's Taffy", Color = "#8E6CDE", Kind = "toys", Frame = "#FFFFFF", Awning = "#F2A0B5" },
            // The Harbor.
            new MainShop { Name = "Harbor Fish Co.", Color = "#1F3A5F", Kind = "deli", Frame = "#E9E4D8", Awning = "#3A6A96" },
            new MainShop { Name = "Bait & Tackle", Color = "#2F6E4F", Kind = "parts", Frame = "#E9E4D8", Awning = "#4F9A72" },
            new MainShop { Name = "Marina Office", Color = "#3B4A63", Kind = "desk", Frame = "#E9E4D8" },
            new MainShop { Name = "Knot & Anchor", Color = "#7A2E2A", Kind = "clothes", Frame = "#E9E4D8", Awning = "#A84A3E" },
            new MainShop { Name = "The Galley", Color = "#24506B", Kind = "diner", Frame = "#E9E4D8", Awning = "#4F86C6" },
        };
        static readonly int[] StripPick = { 200, 206, 203, 201, 205, 209, 202, 207, 210, 213, 204, 208, 214, 211, 212, 215 };

        class DecoHouse { public string Name, Wall, Band, Neon; public TowerStyle Style; }

        static readonly DecoHouse[] DecoHouses =
        {
            new DecoHouse { Name = "Flamingo Court", Wall = "#F3BDBB", Band = "#3FA7A3", Neon = "#FF4FA0" },
            new DecoHouse { Name = "The Tidewater", Wall = "#B5DCD6", Band = "#F08A6B", Neon = "#35E0E8" },
            new DecoHouse { Name = "Breezeway", Wall = "#F6DF9E", Band = "#3C8DAA", Neon = "#FFC23D" },
            new DecoHouse { Name = "Blue Heron", Wall = "#B3CDEB", Band = "#F6F2E8", Neon = "#4FA8FF" },
            new DecoHouse { Name = "Casa Solana", Wall = "#F3EAD8", Band = "#E98B5B", Neon = "#FF7A2F" },
            new DecoHouse { Name = "The Starlite", Wall = "#CDBBE3", Band = "#5A4A9C", Neon = "#B36BFF" },
            new DecoHouse { Name = "Hotel Azur", Wall = "#EDF0F0", Band = "#2F9FB8", Neon = "#35E0E8" },
            new DecoHouse { Name = "Coral House", Wall = "#F2A48C", Band = "#FBEFD9", Neon = "#FF5A6E" },
            new DecoHouse { Name = "La Palma", Wall = "#C9E0B0", Band = "#E86F8E", Neon = "#7CFF9A" },
            new DecoHouse { Name = "The Sandpiper", Wall = "#EBCFA8", Band = "#8A4F3A", Neon = "#FFB347" },
            new DecoHouse { Name = "Moonfish", Wall = "#9FB8C9", Band = "#F2C14E", Neon = "#FFE14F" },
        };

        static TowerStyle DecoStyle(DecoHouse d)
        {
            if (d.Style != null) return d.Style;
            var s = new TowerStyle { Set = "plaster", Hex = d.Wall, Trim = "#FBF8F0", Frame = "#F6F3EA", Glass = "#BFDCE4", Cell = new Vector4(2.8f, 3.3f, 1, 4.5f), Win = new Vector4(0.42f, 0.85f, 2.5f, 0.16f), Bars = new Vector4(2, 3, 0.05f, 0), Life = new Vector4(0.55f, 0.6f, 0.1f, 0) };
            s.Wall = TowerWall("deco" + d.Wall, s.Set, s.Hex, s.Zoom, s.Trim, s.Frame, s.Glass, s.Cell, s.Win, s.Bars, s.Life);
            s.Plain = Surf.Get(s.Set, s.Hex, s.Zoom); s.Stone = Surf.Get("stucco", s.Trim);
            return d.Style = s;
        }

        /// A neon tube: pale glass by day, lit by the second kit after dark.
        static void Neon(Kit k, Kit lit, string hex, Vector3 a, Vector3 b, float r = 0.035f)
        {
            k.Tube(Pt("#" + ColorUtility.ToHtmlStringRGB(Color.Lerp(Shapes.Hex(hex), Color.white, 0.35f)), 0.6f), a, b, r, 5, false); lit?.Tube(Shapes.Glow(Shapes.Hex(hex)), a, b, r * 1.35f, 5, false);
        }

        /// A flat ring: outer edge, top and underside.
        static void Rim(Kit k, Material m, Vector3 c, float inner, float outer, float y0, float y1, int sides = 28)
        {
            k.Ring(m, c + Vector3.up * y0, outer, y1 - y0, sides);
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2 / sides, b = (i + 1) * Mathf.PI * 2 / sides; var d0 = V(Mathf.Cos(a), 0, Mathf.Sin(a)); var d1 = V(Mathf.Cos(b), 0, Mathf.Sin(b)); var t = c + Vector3.up * y1; var u = c + Vector3.up * y0; var o = Vector2.zero;
                k.Quad(m, t + d0 * inner, t + d1 * inner, t + d1 * outer, t + d0 * outer, o, o, o, o); k.Quad(m, u + d0 * outer, u + d1 * outer, u + d1 * inner, u + d0 * inner, o, o, o, o);
            }
        }

        /// The round tower on a street corner: bands of glass between eyebrows, a drum with portholes and a stepped crown.
        static void DecoTurret(Kit k, Kit lit, DecoHouse d, Vector3 c, float r, int floors, float fh)
        {
            var s = DecoStyle(d); var white = Pt("#FBF8F0", 0.3f); var band = Pt(d.Band, 0.35f); float y0 = ShopTall, top = y0 + floors * fh; const int N = 28;
            Rim(k, white, c, 0, r + 0.25f, y0 - 0.3f, y0 + 0.02f, N); Rim(k, white, c, 0, r + 0.08f, y0 - 0.55f, y0 - 0.3f, N);
            for (int f = 0; f < floors; f++)
            {
                float y = y0 + f * fh; var foot = c + Vector3.up * y;
                k.Ring(s.Plain, foot, r, 0.85f, N); k.Ring(FarPane, foot + Vector3.up * 0.85f, r - 0.12f, 1.65f, N); k.Ring(s.Plain, foot + Vector3.up * 2.5f, r, fh - 2.5f, N);
                Rim(k, white, c, r - 0.14f, r + 0.05f, y + 0.8f, y + 0.88f, N); Rim(k, white, c, r - 0.14f, r + 0.55f, y + 2.5f, y + 2.62f, N);
                k.Ring(band, foot + Vector3.up * 0.28f, r + 0.025f, 0.09f, N); k.Ring(band, foot + Vector3.up * 0.48f, r + 0.025f, 0.09f, N);
                for (int i = 0; i < N; i++) { float a = i * Mathf.PI * 2 / N; k.Tube(white, foot + V(Mathf.Cos(a) * (r - 0.1f), 0.85f, Mathf.Sin(a) * (r - 0.1f)), foot + V(Mathf.Cos(a) * (r - 0.1f), 2.5f, Mathf.Sin(a) * (r - 0.1f)), 0.025f, 4, false); }
                k.Ring(white, foot + Vector3.up * 1.65f, r - 0.1f, 0.05f, N);
            }
            // The drum over the roof line.
            var t = c + Vector3.up * top; k.Ring(s.Plain, t, r, 2.6f, N); Rim(k, white, c, 0, r + 0.3f, top + 2.6f, top + 2.8f, N); k.Ring(band, t + Vector3.up * 2.2f, r + 0.03f, 0.12f, N); k.Ring(band, t + Vector3.up * 0.35f, r + 0.03f, 0.12f, N);
            for (int i = 0; i < 10; i++) { float a = i * Mathf.PI / 5; var dir = V(Mathf.Cos(a), 0, Mathf.Sin(a)); var p = t + dir * (r - 0.05f) + Vector3.up * 1.3f; k.Tube(white, p, p + dir * 0.13f, 0.48f, 16); k.Tube(FarPane, p, p + dir * 0.15f, 0.36f, 16); }
            float ty = top + 2.8f; foreach (var (rr, h) in new[] { (0.72f, 0.7f), (0.48f, 0.7f), (0.26f, 0.8f) }) { k.Ring(s.Plain, c + Vector3.up * ty, r * rr, h, N); Rim(k, white, c, 0, r * rr + 0.08f, ty + h, ty + h + 0.1f, N); ty += h + 0.1f; }
            k.Tube(white, c + Vector3.up * ty, c + Vector3.up * (ty + 3.4f), 0.09f, 8, true, 0.03f); foreach (float h in new[] { 0.7f, 1.4f, 2.0f }) k.Ring(band, c + Vector3.up * (ty + h), 0.32f - h * 0.08f, 0.09f, 12);
            for (int j = 0; j < 3; j++)
            {
                float y = j == 0 ? top + 2.72f : j == 1 ? y0 + 0.1f : top + 0.12f, rr = j == 0 ? r + 0.36f : j == 1 ? r + 0.32f : r + 0.09f;
                for (int i = 0; i < N; i++) { float a = i * Mathf.PI * 2 / N, b = (i + 1) * Mathf.PI * 2 / N; Neon(k, lit, d.Neon, c + V(Mathf.Cos(a) * rr, y, Mathf.Sin(a) * rr), c + V(Mathf.Cos(b) * rr, y, Mathf.Sin(b) * rr)); }
            }
            Neon(k, lit, d.Neon, c + V(0.11f, ty, 0), c + V(0.05f, ty + 3.3f, 0));
        }

        /// One hotel. `streets` and `joined` as in CityBuilding; turret: -1 none, 0 on the left corner, 1 on the right one.
        void DecoHotel(Kit k, CityFronts fronts, Kit lit, Rect foot, DecoHouse d, int floors, int streets, int joined, int seed, int turret)
        {
            var s = DecoStyle(d); float fh = s.Cell.y, y = ShopTall, top = y + floors * fh; var white = Pt("#FBF8F0", 0.3f); var band = Pt(d.Band, 0.35f);
            if (floors >= 3) StreetLevel(k, fronts, s, foot, streets, seed, 6, d.Name); else LowStreet(k, fronts, s, foot, streets, seed);
            Shaft(k, s, foot, y, floors, seed, joined, false); ShadeFoot(k, foot); Solid(foot, top + 0.9f, MapBlock);
            RoofTop(k, s, foot, top + 0.08f, 0.8f, seed, true);
            int main = (streets & 1) != 0 ? 0 : 1; const float R = 3.6f;
            for (int i = 0; i < 4; i++)
            {
                if ((streets & (1 << i)) == 0) { if ((joined & (1 << i)) == 0) new Side(foot, i).Box(k, band, 0, foot.width > 0 ? new Side(foot, i).Wide : 0, top + 0.3f, top + 0.42f, 0.03f); continue; }
                var e = new Side(foot, i); float w = e.Wide, mid = w / 2; bool front = i == main && w > 11;
                float half = front ? 1.9f : 0; float a0 = front && turret == 0 ? 4.4f : 0.3f, a1 = front && turret == 1 ? w - 4.4f : w - 0.3f;
                void Run(Material m, float y0, float y1, float reach) { if (half > 0) { e.Box(k, m, a0, mid - half, y0, y1, reach); e.Box(k, m, mid + half, a1, y0, y1, reach); } else e.Box(k, m, a0, a1, y0, y1, reach); }
                for (int f = 0; f < floors; f++)
                {
                    float fy = y + f * fh; Run(white, fy + 2.5f, fy + 2.62f, 0.62f); Run(band, fy + 0.26f, fy + 0.35f, 0.035f); Run(band, fy + 0.46f, fy + 0.55f, 0.035f);
                }
                for (int j = 0; j < 3; j++) Run(j == 1 ? white : band, top + 0.16f + j * 0.2f, top + 0.26f + j * 0.2f, 0.09f);
                Neon(k, lit, d.Neon, e.P(a0, top + 0.98f, 0.1f), e.P(front ? mid - half : a1, top + 0.98f, 0.1f)); if (front) Neon(k, lit, d.Neon, e.P(mid + half, top + 0.98f, 0.1f), e.P(a1, top + 0.98f, 0.1f));
                if (floors > 1) Neon(k, lit, d.Neon, e.P(a0, y + fh + 2.68f, 0.6f), e.P(front ? mid - half : a1, y + fh + 2.68f, 0.6f)); if (floors > 1 && front) Neon(k, lit, d.Neon, e.P(mid + half, y + fh + 2.68f, 0.6f), e.P(a1, y + fh + 2.68f, 0.6f));
                if (!front) continue;
                // The stepped tower over the door, with the name down the middle of it.
                float t1 = top + (floors >= 3 ? 1.9f : 1.3f), step = floors >= 3 ? 1.3f : 0.7f;
                e.Box(k, s.Plain, mid - 4.2f, mid + 4.2f, top + 0.9f, top + 1.35f, 0.02f, 0.26f); e.Box(k, white, mid - 4.3f, mid + 4.3f, top + 1.35f, top + 1.45f, 0.07f, 0.32f);
                e.Box(k, s.Plain, mid - 1.9f, mid + 1.9f, y, t1, 0.5f); e.Box(k, white, mid - 1.98f, mid + 1.98f, t1, t1 + 0.12f, 0.58f, 0.1f);
                e.Box(k, white, mid - 1.25f, mid + 1.25f, y, t1 + step, 0.78f, 0.3f); e.Box(k, band, mid - 0.62f, mid + 0.62f, y - 0.1f, t1 + step * 2, 1.12f, 0.3f); e.Box(k, white, mid - 0.7f, mid + 0.7f, t1 + step * 2, t1 + step * 2 + 0.14f, 1.2f, 0.36f);
                k.Cyl(white, e.P(mid, t1 + step * 2 + 0.14f, 0.45f), 0.3f, 0.34f, 14); k.Dome(band, e.P(mid, t1 + step * 2 + 0.48f, 0.45f), 0.27f, 0.27f, 14, 4);
                foreach (int g in new[] { -1, 1 })
                {
                    Neon(k, lit, d.Neon, e.P(mid + g * 0.66f, y + 0.3f, 1.12f), e.P(mid + g * 0.66f, t1 + step * 2, 1.12f)); Neon(k, lit, "#FFF3DC", e.P(mid + g * 1.3f, y + 0.3f, 0.78f), e.P(mid + g * 1.3f, t1 + step, 0.78f)); Neon(k, lit, d.Neon, e.P(mid + g * 1.95f, y + 0.3f, 0.5f), e.P(mid + g * 1.95f, t1, 0.5f));
                    for (int f = 1; f < floors; f++) { var p = e.P(mid + g * 1.57f, y + f * fh + 1.6f, 0.46f); k.Tube(white, p, p + e.Out * 0.07f, 0.26f, 12); k.Tube(FarPane, p, p + e.Out * 0.09f, 0.18f, 12); }
                }
                float tall = Mathf.Min(t1 + step * 2 - y - 0.8f, d.Name.Length * 0.95f); var at = e.P(mid, t1 + step * 2 - 0.5f - tall / 2, 1.135f); var turn = e.Turn; string stacked = string.Join("\n", d.Name.ToUpperInvariant().ToCharArray());
                if (floors >= 3) fronts.Details.Add(n => { var t = new GameObject("Hotel sign").transform; t.SetParent(fronts.Near.transform, false); t.SetPositionAndRotation(at, turn); Letters(t, Vector3.zero, stacked, Color.white, 1.05f, tall); });
                fronts.Details.Add(n =>
                {
                    // Flags on the roof line and a lamp either side of the tower.
                    foreach (float x in new[] { mid - 3.4f, mid + 3.4f }) { var b = e.P(x, top + 1.45f, -0.1f); n.Tube(white, b, b + Vector3.up * 2.8f, 0.035f, 6); FlagOn(n, b + Vector3.up * 2.75f, e.Right, x < mid ? d.Band : d.Neon); n.Tube(Nickel, e.P(x, y - 0.6f, 0.2f), e.P(x, y - 0.2f, 0.32f), 0.03f, 6); n.Tube(Shapes.Glow(Shapes.Hex("#FFE9C4")), e.P(x, y - 0.9f, 0.34f), e.P(x, y - 0.3f, 0.34f), 0.07f, 8); }
                });
            }
            if (turret >= 0) { var e = new Side(foot, main); DecoTurret(k, lit, d, e.P(turret == 0 ? R - 1.0f : e.Wide - R + 1.0f, 0, -R + 1.0f), R, floors, fh); }
        }

        static void FlagOn(Kit k, Vector3 at, Vector3 dir, string hex)
        {
            var m = Sf("weave", hex); const int N = 5; var o = Vector2.zero; var side = Vector3.Cross(Vector3.up, dir);
            Vector3 P(int i, float dy) => at + dir * (i * 0.28f) + side * (Mathf.Sin(i * 1.3f) * 0.07f * i / 2) + Vector3.down * (dy + i * 0.03f);
            for (int i = 0; i < N; i++) { k.Quad(m, P(i, 0.8f), P(i, 0), P(i + 1, 0), P(i + 1, 0.8f), new Vector2(i, 0), new Vector2(i, 1), new Vector2(i + 1, 1), new Vector2(i + 1, 0)); k.Quad(m, P(i + 1, 0.8f), P(i + 1, 0), P(i, 0), P(i, 0.8f), o, Vector2.up, Vector2.one, Vector2.right); }
        }

        /// The cafe terrace between a building and the sidewalk. The pen stands at the sidewalk, its z runs to the wall.
        static void Terrace(Pen s, Pen n, float wide, float deep, DecoHouse d, int seed)
        {
            if (s != null)
            {
                Bit(s, Sf("terrazzo", "#E9DFCB"), 0, wide, 0, 0.05f, 0, deep); var line = Pt(d.Band, 0.4f);
                foreach (float z in new[] { 0.55f, deep - 0.35f }) Bit(s, line, 0.3f, wide - 0.3f, 0.05f, 0.053f, z, z + 0.12f);
                // Low planters along the sidewalk, open in front of the door.
                for (float x = 0.4f; x + 2.6f < wide; x += 3.3f) { if (Mathf.Abs(x + 1.3f - wide / 2) < 2.9f) continue; Bit(s, Sf("stucco", d.Wall), x, x + 2.6f, 0.05f, 0.55f, 0.05f, 0.5f); Bit(s, Pt("#FBF8F0", 0.3f), x - 0.04f, x + 2.64f, 0.55f, 0.61f, 0.01f, 0.54f); Bit(s, LeafMat("4F8A3C"), x + 0.08f, x + 2.52f, 0.6f, 0.86f, 0.12f, 0.43f); }
            }
            if (n == null) return;
            string second = seed % 2 == 0 ? "#FBF8F0" : "#F7E3B0"; int i = 0;
            for (float x = 1.9f; x < wide - 1.4f; x += 3.1f, i++)
            {
                if (Mathf.Abs(x - wide / 2) < 2.7f) continue;
                float z = 1.75f + i % 2 * 0.7f; RoundTable(PenOn(n, x, 0.05f, z), "#EFE8DA", 0.36f); int seats = 2 + (seed + i) % 2;
                for (int c = 0; c < seats; c++) { float a = c * 360f / seats + 40 + i * 17; var q = Quaternion.Euler(0, a, 0) * V(0, 0, 0.72f); Chair(PenOn(n, x + q.x, 0.05f, z + q.z, a), "#D8C7A4", Pt(d.Band, 0.35f)); Cup(PenOn(n, x + q.x * 0.25f, 0.05f, z + q.z * 0.25f), 0, 0.756f, 0, c % 2 == 0 ? "#F08A3C" : "#F4F1E8"); }
                if (i % 2 == 0) Parasol(n, x, z, 2.35f, 1.45f, i % 4 == 0 ? d.Band : d.Neon, second, 0.05f);
            }
            for (float x = 0.4f; x + 2.6f < wide; x += 3.3f) if (Mathf.Abs(x + 1.3f - wide / 2) >= 2.9f) for (int f = 0; f < 5; f++) n.Ball(Pt(f % 2 == 0 ? d.Neon : "#FFF3DC", 0.2f), x + 0.3f + f * 0.5f, 0.87f, 0.18f + f % 3 * 0.09f, 0.07f, 6);
        }

        /// A pool court behind a hotel: loungers, parasols, a shower and a striped cabana.
        void PoolCourt(Kit k, CityFronts fronts, Rect r, DecoHouse d, int seed)
        {
            var c = V(r.center.x, 0, r.center.y); var s = PenAt(k, c); float hw = r.width / 2, hd = r.height / 2, pw = hw * 0.5f, pd = Mathf.Min(2.6f, hd - 2.6f); Map.Add((r, Shapes.Hex("#E9DFCB"), 3));
            Bit(s, Sf("slabs", "#E4D9C4"), -hw, hw, 0, 0.07f, -hd, hd); var water = PoolWater; var lip = Pt("#FBF8F0", 0.4f);
            Bit(s, lip, -pw - 0.25f, pw + 0.25f, 0.07f, 0.11f, -pd - 0.25f, pd + 0.25f); Bit(s, water, -pw, pw, 0.11f, 0.122f, -pd, pd); foreach (int e in new[] { -1, 1 }) { k.Cyl(lip, s.P(e * pw, 0.07f, 0), pd + 0.25f, 0.038f, 24); k.Disc(water, s.P(e * pw, 0.12f, 0), pd, 24); }
            var wall = Sf("stucco", d.Wall); foreach (int e in new[] { -1, 1 }) { Bit(s, wall, e * hw - 0.1f, e * hw + 0.1f, 0, 1.3f, -hd, hd, false); Bit(s, lip, e * hw - 0.15f, e * hw + 0.15f, 1.3f, 1.38f, -hd, hd); Solids.Add(new Rect(c.x + e * hw - 0.1f, r.yMin, 0.2f, r.height)); }
            Solids.Add(new Rect(c.x - pw - pd, c.z - pd, (pw + pd) * 2, pd * 2));
            fronts.Details.Add(kit =>
            {
                var n = PenAt(kit, c); foreach (int e in new[] { -1, 1 }) for (float x = -hw + 1.6f; x < hw - 1.2f; x += 2.0f) Lounger(n, x, e * (hd - 1.15f), e > 0 ? 0 : 180, seed % 2 == 0 ? "#F6F2E8" : d.Band, e < 0 && (int)x % 2 == 0, 0.07f);
                for (float x = -hw + 2.6f; x < hw - 2; x += 4) Parasol(n, x, hd - 1.2f, 2.3f, 1.25f, d.Band, "#FBF8F0", 0.07f);
                foreach (int e in new[] { -1, 1 }) n.Tube(Nickel, V(pw + 0.1f, 0.1f, e * 0.28f), V(pw - 0.35f, 0.85f, e * 0.28f), 0.022f, 6);
                n.K.Ring(Pt("#FF8FB0", 0.6f), n.P(-pw * 0.4f, 0.11f, 0.5f), 0.45f, 0.16f, 18); n.K.Ring(Pt("#FFD166", 0.6f), n.P(pw * 0.5f, 0.11f, -0.6f), 0.4f, 0.14f, 18);
            });
        }

        /// A parking lot with painted bays, wheel stops, planted islands with palms, and lamps.
        void PalmLot(Kit k, Kit lit, CityFronts fronts, Rect r)
        {
            var s = PenAt(k, V(r.center.x, 0, r.center.y)); float hw = r.width / 2, hd = r.height / 2; k.Ground(Sf("asphalt", "#5A5B5E"), r, 0.035f); Map.Add((r, MapLot, 2)); Parking.Add(r);
            var line = Pt("#F1EFE8", 0.2f); var curb = Sf("concrete", "#C9C3B6"); var stop = Sf("concrete", "#B3AEA4"); int bays = Mathf.FloorToInt((r.width - 1) / 2.8f); float x0 = -bays * 1.4f; bool two = r.height > 15;
            foreach (int e in two ? new[] { -1, 1 } : new[] { 1 })
                for (int i = 0; i <= bays; i++)
                {
                    float x = x0 + i * 2.8f, za = e * hd - e * 5.2f, zb = e * hd - e * 0.3f; if (Ramped(s.P(x + 1.4f, 0, (za + zb) / 2), 1.6f)) continue; Bit(s, line, x - 0.05f, x + 0.05f, 0.035f, 0.042f, Mathf.Min(za, zb), Mathf.Max(za, zb)); if (i == bays) continue;
                    if (i % 8 == 4)
                    {
                        float a = Mathf.Min(za, zb), b = Mathf.Max(za, zb); Bit(s, curb, x + 0.35f, x + 2.45f, 0.03f, 0.18f, a, b); Bit(s, Sf("grass", "#7FA24C"), x + 0.5f, x + 2.3f, 0.18f, 0.2f, a + 0.15f, b - 0.15f); if (fronts.Frame == null) Solids.Add(new Rect(r.center.x + x + 0.35f, r.center.y + a, 2.1f, b - a)); var at = s.P(x + 1.4f, 0, (a + b) / 2); Palm(at, 7.5f + i % 3);
                        fronts.Details.Add(d => { var n = PenAt(d, at); Agave(n, 0.1f, -1.6f, 0.7f, i); Agave(n, -0.1f, 1.5f, 0.8f, i + 1); Shrub(n, 0, 0.7f, 0.35f, "5B8B45", "#F08A3C", i, 0.15f); });
                    }
                    else Bit(s, stop, x + 0.5f, x + 2.3f, 0.035f, 0.15f, e * hd - e * 0.75f - 0.08f, e * hd - e * 0.75f + 0.08f);
                }
            for (float x = -hw + 6; x < hw; x += 22) { var at = s.P(x, 0, two ? 0 : -hd + 0.5f); if (Ramped(at, 0.6f)) continue; GlobeLamp(k, at, 4.6f); Solids.Add(new Rect(at.x - 0.15f, at.z - 0.15f, 0.3f, 0.3f)); }
        }

        void StripTown(Rect inner, int k, bool seaSide)
        {
            var kit = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(inner); fronts.Pick = StripPick;
            const float set = 4.3f; int n = Mathf.RoundToInt(inner.width / 31); var houses = DecoHouses; bool sells = !seaSide && Mathf.Abs(inner.xMin - PalmAves[6]) < 12;
            void Row(bool north, float deep, float back, int low, int first)
            {
                float gap = 3, unit = (inner.width - gap * (n - 1)) / n;
                for (int i = 0; i < n; i++)
                {
                    var d = houses[(first + i * 3) % houses.Length]; float x0 = inner.xMin + i * (unit + gap); int floors = low + (i * 5 + first) % 3;
                    if (!north && sells && (i == 1 || i == 2)) continue;      // the car dealership
                    var foot = north ? Rect.MinMaxRect(x0, inner.yMax - back - deep, x0 + unit, inner.yMax - back) : Rect.MinMaxRect(x0, inner.yMin + back, x0 + unit, inner.yMin + back + deep);
                    // Left and right are seen from the street in front.
                    bool west = i == 0, east = i == n - 1; int turret = low < 3 ? -1 : west ? (north ? 1 : 0) : east ? (north ? 0 : 1) : -1; int streets = (north ? 2 : 1) | (west ? 4 : 0) | (east ? 8 : 0);
                    DecoHotel(kit, fronts, lit, foot, d, floors, streets, 0, k * 13 + i * 5 + (north ? 2 : 0), turret);
                    if (back > 3)
                    {
                        var at = north ? V(x0 + unit, 0, inner.yMax) : V(x0, 0, inner.yMin); float yaw = north ? 180 : 0, w = unit; int seed = i + k;
                        Terrace(PenAt(kit, at, yaw), null, w, back, d, seed); fronts.Details.Add(dk => Terrace(null, PenAt(dk, at, yaw), w, back, d, seed));
                    }
                    if (i > 0) { var p = V(x0 - gap / 2, 0, north ? inner.yMax - 2.2f : inner.yMin + 2.2f); if (back > 3) Palm(p, 9 + i % 2); }
                    if (seaSide && !north) PoolCourt(kit, fronts, new Rect(x0, foot.yMax + 1.5f, unit, 9.5f), d, i + k);
                }
            }
            float lot0, lot1;
            if (seaSide) { Row(false, 20, set, 3, k % 11); Row(true, 18, set, 3, k + 5); lot0 = inner.yMin + set + 20 + 12.5f; lot1 = inner.yMax - set - 18 - 1.5f; }
            else { Row(false, 18, set, 3, k + 3); Row(true, 11, 0.6f, 1, k + 7); lot0 = inner.yMin + set + 18 + 1.5f; lot1 = inner.yMax - 0.6f - 11 - 1.5f; }
            if (sells)
            {
                // Halfway along Sunset Avenue: cars with the roof down between the hotels, palms either side.
                var c = PutTownLot("Palm Shores", V(inner.center.x, 0, inner.yMin), 0); foreach (int e in new[] { -1, 1 }) { float a = inner.center.x + e * 21.8f, b = inner.center.x + e * (inner.width / 2 - 1.5f); PalmLot(kit, lit, fronts, Rect.MinMaxRect(Mathf.Min(a, b), lot0, Mathf.Max(a, b), lot1)); for (float z = inner.yMin + 3; z < lot0 - 2; z += 7) Palm(V(inner.center.x + e * 25.5f, 0, z), 8 + z % 2); }
            }
            else PalmLot(kit, lit, fronts, Rect.MinMaxRect(inner.xMin + 1.5f, lot0, inner.xMax - 1.5f, lot1));
            var go = CloseFronts(fronts, kit, "The Strip " + k); LitAfterDark(lit, go.transform, "Neon");
        }
    }
}
