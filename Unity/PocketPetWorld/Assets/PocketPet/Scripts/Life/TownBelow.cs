using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The cut through the ground under a home you build, seen from the street: the house on its grass, the parking garage and the ramp in the
    /// brown earth, the elevator shaft, and the vault and car warehouse in the grey rock. It stands high above the lot, where nothing else is.
    public partial class Town
    {
        /// What's there, and how it's dressed. Spots where a car can stand come back in Cars.
        public class Below
        {
            public bool Garage, Lift, Vault, Tunnel, Warehouse, Stacks, Platforms, Inner; public int Look, Hex; public float ShaftX, Cash, Gold; public int CashLevel, GoldLevel; public int[] Ups;
            public readonly List<(string set, Vector3 at, Quaternion turn)> Cars = new List<(string, Vector3, Quaternion)>(); public readonly List<Light> Lamps = new List<Light>(); public Transform Root;
            /// Where each part is on the cut, for fingers and name tags: x and y.
            public Rect Of(string part) { float s = ShaftX; return part == "garage" ? Rect.MinMaxRect(s + 1.9f, GFloor, s + 15, GTop) : part == "left" ? Rect.MinMaxRect(s - 15, GFloor, s - 1.9f, GTop) : part == "ramp" ? Rect.MinMaxRect(s + 15, GFloor, s + 31, 1.5f) : part == "lift" ? Rect.MinMaxRect(s - 1.9f, VFloor, s + 1.9f, 0) : part == "vault" ? Rect.MinMaxRect(s - 21, VFloor, s - 2.6f, VTop) : part == "tunnel" ? Rect.MinMaxRect(s - 27, VFloor - 0.2f, s - 22, VFloor + 4.4f) : Rect.MinMaxRect(s + 2.8f, WFloor, s + 27, VTop); }
        }
        public const float GTop = -1.5f, GFloor = -6.2f, VTop = -8.3f, VFloor = -14.4f, WFloor = -15.2f, Earth = -8.1f, Bottom = -34;

        public static void BelowStage(Transform on, HomePlan plan, Below b)
        {
            b.Root = new GameObject("Below the house").transform; b.Root.SetParent(on, false); var k = new Kit(); float s = b.ShaftX; const float Wide = 75, Back = 46;
            var earth = Sf("dirt", "#66493A", 0.5f) ?? Pt("#5A4436", 0.05f); var rock = Sf("rock", "#5F666D", 0.35f) ?? Pt("#565C63", 0.1f); var grass = Sf("grass", "#7FAE5A", 0.5f) ?? Pt("#4F8A35", 0.1f); var rim = Pt("#7F93A8", 0.6f); var dark = Pt("#15171B", 0.3f); var steel = Sf("brushed", "#8B929B"); var dash = Shapes.Glow(Shapes.Hex("#FFD166")); var lamp = Shapes.Glow(Shapes.Hex("#F4F8FF"));
            // The ground with everything that's dug out of it left open. Strips side by side, split where a hole starts or ends.
            var holes = new List<Rect>(); if (b.Garage) { holes.Add(Rect.MinMaxRect(s - 15, GFloor, s + 15, GTop)); } if (b.Lift) holes.Add(Rect.MinMaxRect(s - 1.9f, b.Garage ? GTop : b.Vault ? VFloor : -3.4f, s + 1.9f, 1)); if (b.Vault) { holes.Add(Rect.MinMaxRect(s - 1.9f, VFloor, s + 1.9f, b.Garage ? GFloor : 0)); holes.Add(Rect.MinMaxRect(s - 21, VFloor, s - 2.6f, VTop)); } if (b.Warehouse) holes.Add(Rect.MinMaxRect(s + 2.8f, WFloor, s + 27, VTop));
            float Ramp(float x) => Mathf.Lerp(GFloor, 0, Mathf.Clamp01((x - s - 15) / 17)); float RampEnd = s + 32;
            void Fill(Material m, float x0, float x1, float y0, float y1, float lip)
            {
                var xs = new List<float> { x0, x1 }; foreach (var h in holes) { if (h.xMin > x0 && h.xMin < x1) xs.Add(h.xMin); if (h.xMax > x0 && h.xMax < x1) xs.Add(h.xMax); } if (b.Garage) foreach (float x in new[] { s + 15, RampEnd }) if (x > x0 && x < x1) xs.Add(x); xs.Sort();
                for (int i = 0; i + 1 < xs.Count; i++)
                {
                    float a = xs[i], c = xs[i + 1]; if (c - a < 0.01f) continue; float mid = (a + c) / 2; if (b.Garage && mid > s + 15 && mid < RampEnd && y1 > GFloor)
                    {
                        if (y0 > -1) continue; float low = Mathf.Max(y0, Earth); k.Quad(m, V(a, low, lip), V(a, Ramp(a), lip), V(c, Ramp(c), lip), V(c, low, lip), new Vector2(a, low) * 0.5f, new Vector2(a, Ramp(a)) * 0.5f, new Vector2(c, Ramp(c)) * 0.5f, new Vector2(c, low) * 0.5f); continue;
                    }
                    var cut = new List<(float lo, float hi)>(); foreach (var h in holes) if (mid > h.xMin && mid < h.xMax && h.yMin < y1 && h.yMax > y0) cut.Add((h.yMin, h.yMax)); cut.Sort((p, q) => p.lo.CompareTo(q.lo)); float y = y0; foreach (var (lo, hi) in cut) { if (lo > y && lo < y1) { Slab(k, m, a, c, y, lo, lip, lip + 0.6f, true); } y = Mathf.Max(y, hi); } if (y < y1) Slab(k, m, a, c, y, y1, lip, lip + 0.6f, true);
                }
            }
            Fill(rock, -Wide, Wide, Bottom, Earth, -0.05f); Fill(earth, -Wide, Wide, Earth, -0.38f, 0); Fill(grass, -Wide, Wide, -0.38f, 0, -0.04f); var top = new Kit(); if (!b.Garage) top.Ground(grass, new Rect(-Wide, 0.5f, 2 * Wide, Back), 0); else { top.Ground(grass, Rect.MinMaxRect(-Wide, 0.5f, s + 15, Back), 0); top.Ground(grass, Rect.MinMaxRect(s + 15, 5.4f, RampEnd, Back), 0); top.Ground(grass, Rect.MinMaxRect(RampEnd, 0.5f, Wide, Back), 0); } top.Build(b.Root, "Grass", false, true);

            // A room in the cut: back, sides, floor, ceiling and the bright edge round its front.
            void Room(float x0, float x1, float y0, float y1, float deep, Material wall, Material floor, Material ceil, bool left = true, bool right = true)
            {
                Slab(k, wall, x0, x1, y0, y1, deep, deep + 0.2f, true); if (left) Slab(k, wall, x0 - 0.02f, x0 + 0.12f, y0, y1, 0.02f, deep, true); if (right) Slab(k, wall, x1 - 0.12f, x1 + 0.02f, y0, y1, 0.02f, deep, true); Slab(k, floor, x0, x1, y0 - 0.02f, y0 + 0.1f, 0.02f, deep, true); Slab(k, ceil, x0, x1, y1 - 0.1f, y1 + 0.02f, 0.02f, deep, true); Edge(x0, x1, y0, y1, left, right);
            }
            void Edge(float x0, float x1, float y0, float y1, bool left, bool right) { const float w = 0.09f, z0 = -0.14f, z1 = 0.06f; Slab(k, rim, x0 - w, x1 + w, y0 - w, y0 + w, z0, z1, true); Slab(k, rim, x0 - w, x1 + w, y1 - w, y1 + w, z0, z1, true); if (left) Slab(k, rim, x0 - w, x0 + w, y0, y1, z0, z1, true); if (right) Slab(k, rim, x1 - w, x1 + w, y0, y1, z0, z1, true); }
            void Dashes(Rect r) { const float w = 0.07f, z = -0.16f, L = 0.9f; for (float x = r.xMin; x < r.xMax - 0.2f; x += L * 1.7f) foreach (float y in new[] { r.yMin, r.yMax }) Slab(k, dash, x, Mathf.Min(x + L, r.xMax), y - w, y + w, z, z + 0.08f, true); for (float y = r.yMin; y < r.yMax - 0.2f; y += L * 1.7f) foreach (float x in new[] { r.xMin, r.xMax }) Slab(k, dash, x - w, x + w, y, Mathf.Min(y + L, r.yMax), z, z + 0.08f, true); }
            void Lamp(float x, float y, float z, float range, float bright, string hex = "#FFF4E2") { var l = new GameObject("Lamp").AddComponent<Light>(); l.transform.SetParent(b.Root, false); l.transform.localPosition = V(x, y, z); l.type = LightType.Point; l.range = range; l.intensity = bright; l.color = Shapes.Hex(hex); l.shadows = LightShadows.None; b.Lamps.Add(l); }
            var front = Quaternion.Euler(0, 180, 0);

            // ----- The parking garage and the ramp -----
            if (b.Garage)
            {
                var (_, style, hex, tint) = Basement.Looks[Mathf.Clamp(b.Look, 0, Basement.Looks.Length - 1)]; var st = GarageStyle.All[style]; var wall = Surf.Get(st.Inside, st.InsideHex); var stone = Surf.Get(st.Wall, hex); var accent = Pt(tint, 0.45f); var floor = Sf("concrete", "#9EA2A5"); var road = Sf("asphalt", "#565B61"); var paint = Pt("#F2C14E", 0.3f); var glow = Shapes.Glow(Shapes.Hex(st.Glow)); const float deep = 7.6f;
                Room(s - 15, s - 1.9f, GFloor, GTop, deep, wall, floor, wall, true, false); Room(s + 1.9f, s + 15, GFloor, GTop, deep, wall, floor, wall, false, false); foreach (var (x0, x1) in new[] { (s - 14.9f, s - 1.9f), (s + 1.9f, s + 15) }) { Slab(k, accent, x0, x1, GFloor + 0.9f, GFloor + 1.35f, deep - 0.03f, deep, true); Slab(k, stone, x0, x1, GFloor + 0.1f, GFloor + 0.9f, deep - 0.05f, deep, true); }
                foreach (float x in new[] { s - 7.7f, s + 7.9f }) { Slab(k, stone, x - 0.35f, x + 0.35f, GFloor + 0.1f, GTop - 0.1f, 0.5f, 1.2f, true); Slab(k, accent, x - 0.36f, x + 0.36f, GFloor + 0.5f, GFloor + 0.95f, 0.49f, 1.21f, true); }
                foreach (float x in new[] { s - 12.2f, s - 4.8f, s + 5f, s + 11.6f }) { Slab(k, glow, x - 1.3f, x + 1.3f, GTop - 0.2f, GTop - 0.12f, 3, 3.22f, true); Lamp(x, GTop - 1, 1.6f, 9, 1.7f); } int n = 0; foreach (float x in new[] { s - 13.1f, s - 9.9f, s - 5.6f, s - 3.1f, s + 4.0f, s + 6.5f, s + 10.1f, s + 12.9f }) if (n++ < 9) { foreach (int e in new[] { -1, 1 }) if (n % 2 == (e < 0 ? 1 : 0)) Slab(k, paint, x + e * 1.35f - 0.05f, x + e * 1.35f + 0.05f, GFloor + 0.1f, GFloor + 0.107f, 1.6f, 6.9f); b.Cars.Add(("garage", V(x, GFloor + 0.1f, 4.2f), Quaternion.Euler(0, 180 + (n % 2 == 0 ? -14 : 12), 0))); }
                // The way down: the road, its walls, grass beside it, the mouth under the lawn.
                float x2 = s + 15, x3 = RampEnd; k.Face(road, V(x2, Ramp(x2), 0), V(x2, Ramp(x2), 5.2f), V(x3, 0, 5.2f), V(x3, 0, 0), Vector2.one * 0.4f); k.Face(rim, V(x2, GFloor - 0.16f, -0.06f), V(x2, GFloor + 0.04f, -0.06f), V(x3, 0.04f, -0.06f), V(x3, -0.16f, -0.06f), Vector2.one); k.Quad(stone, V(x2, GFloor, 5.2f), V(x2, 0.35f, 5.2f), V(x3, 0.35f, 5.2f), V(x3, 0, 5.2f), new Vector2(x2, GFloor) * 0.5f, new Vector2(x2, 0.35f) * 0.5f, new Vector2(x3, 0.35f) * 0.5f, new Vector2(x3, 0) * 0.5f); Slab(k, Surf.Get(st.Trim, st.TrimHex), x2, x3, 0.35f, 0.5f, 5.1f, 5.5f, true); Slab(k, road, x3, Wide, 0, 0.03f, 0, 5.2f); Slab(k, paint, x3 + 1, Wide, 0.03f, 0.036f, 2.5f, 2.62f);
                Slab(k, stone, x2 - 0.3f, x2, GTop - 0.1f, 0.35f, 0, 5.4f, true); Slab(k, stone, x2 - 0.2f, x2, GFloor, GTop, 5.15f, deep + 0.2f, true); Slab(k, glow, x2 + 0.01f, x2 + 0.05f, GTop + 0.15f, GTop + 0.24f, 0.8f, 4.4f, true); for (int i = 0; i < 7; i++) { float a = Mathf.Lerp(x2, x3, (i + 0.25f) / 7), c = Mathf.Lerp(x2, x3, (i + 0.65f) / 7); k.Face(paint, V(a, Ramp(a) + 0.02f, 2.5f), V(a, Ramp(a) + 0.02f, 2.64f), V(c, Ramp(c) + 0.02f, 2.64f), V(c, Ramp(c) + 0.02f, 2.5f), Vector2.one); }
                b.Cars.Add(("ramp", V(s + 24.5f, Ramp(s + 24.5f), 2.1f), Quaternion.Euler(-Mathf.Atan2(-GFloor, 17) * Mathf.Rad2Deg, 90, 0)));
            }
            else { Dashes(Rect.MinMaxRect(s - 15, GFloor, s + 15, GTop)); }

            // ----- The elevator -----
            if (b.Lift || b.Vault || b.Garage)
            {
                float lo = b.Vault ? VFloor : b.Garage ? GFloor : -3.4f, hi = b.Lift ? 0 : b.Garage ? GTop : 0; var shaft = Sf("concrete", "#5E646B"); Slab(k, shaft, s - 1.9f, s + 1.9f, lo, hi, 3.4f, 3.6f, true); foreach (int e in new[] { -1, 1 }) { Slab(k, shaft, e < 0 ? s - 1.9f : s + 1.78f, e < 0 ? s - 1.78f : s + 1.9f, lo, hi, 0.02f, 3.4f, true); Slab(k, steel, s + e * 0.75f - 0.05f, s + e * 0.75f + 0.05f, lo, hi, 3.2f, 3.4f, true); k.Tube(dark, V(s + e * 0.2f, lo, 2.9f), V(s + e * 0.2f, hi, 2.9f), 0.025f, 6, false); }
                Slab(k, dark, s - 1.9f, s + 1.9f, lo - 0.02f, lo + 0.08f, 0.02f, 3.4f, true); Edge(s - 1.9f, s + 1.9f, lo, hi, true, true); if (b.Garage) foreach (float y in new[] { GFloor, GTop }) if (y > lo && y < hi) Slab(k, rim, s - 1.9f, s + 1.9f, y - 0.09f, y + 0.09f, -0.14f, 0.06f, true);
                float c0 = b.Vault ? (GFloor + VFloor) / 2 - 2.2f : lo + 0.25f, c1 = c0 + 3; var wood = Sf("planks", "#A8683C"); var gold = Pt("#D9A63A", 0.85f); Slab(k, wood, s - 1.5f, s + 1.5f, c0, c1, 2.3f, 2.4f, true); foreach (int e in new[] { -1, 1 }) Slab(k, wood, e < 0 ? s - 1.55f : s + 1.47f, e < 0 ? s - 1.47f : s + 1.55f, c0, c1, 0.25f, 2.4f, true); Slab(k, gold, s - 1.6f, s + 1.6f, c0 - 0.12f, c0 + 0.02f, 0.15f, 2.45f, true); Slab(k, gold, s - 1.6f, s + 1.6f, c1 - 0.02f, c1 + 0.1f, 0.15f, 2.45f, true); Slab(k, lamp, s - 0.7f, s + 0.7f, c1 - 0.05f, c1 - 0.02f, 0.8f, 1.6f, true); Slab(k, steel, s - 1.45f, s + 1.45f, c0 + 1.0f, c0 + 1.06f, 2.22f, 2.3f, true); Lamp(s, c1 - 0.7f, -0.2f, 5, 1.5f, "#FFD9A0");
            }
            else Dashes(Rect.MinMaxRect(s - 1.9f, -3.4f, s + 1.9f, 0));

            // ----- The vault -----
            if (b.Vault)
            {
                const float deep = 7; var wall = Sf("concrete", "#B9BEC4"); float x0 = s - 21, x1 = s - 2.6f; Room(x0, x1, VFloor, VTop, deep, wall, Sf("concrete", "#A6ABB0"), wall); var box = Pt("#6F7C8A", 0.55f); var gold = Pt("#E0A62E", 0.85f);
                for (int i = 0; i < 9; i++) for (int j = 0; j < 5; j++) { float x = x0 + 3.6f + i * 1.02f, y = VFloor + 1.05f + j * 0.95f; Slab(k, box, x - 0.48f, x + 0.48f, y - 0.44f, y + 0.44f, deep - 0.14f, deep, true); Slab(k, gold, x - 0.05f, x + 0.05f, y - 0.05f, y + 0.05f, deep - 0.18f, deep - 0.14f, true); } Slab(k, dark, x0 + 3.05f, x0 + 12.3f, VFloor + 0.5f, VFloor + 5.45f, deep - 0.05f, deep, true);
                // The round door with its wheel.
                float cx = x1 - 3.5f, cy = VFloor + 3.1f; k.Tube(steel, V(cx, cy, deep), V(cx, cy, deep - 0.35f), 2.05f, 48); k.Tube(Pt("#39424D", 0.6f), V(cx, cy, deep - 0.35f), V(cx, cy, deep - 0.5f), 1.7f, 48); for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8; k.Tube(steel, V(cx + Mathf.Cos(a) * 1.87f, cy + Mathf.Sin(a) * 1.87f, deep - 0.35f), V(cx + Mathf.Cos(a) * 1.87f, cy + Mathf.Sin(a) * 1.87f, deep - 0.42f), 0.07f, 8); } for (int i = 0; i < 3; i++) { float a = i * Mathf.PI / 3 + 0.5f; var d = V(Mathf.Cos(a), Mathf.Sin(a), 0) * 0.85f; k.Tube(gold, V(cx, cy, deep - 0.75f) - d, V(cx, cy, deep - 0.75f) + d, 0.05f, 8); } k.Tube(gold, V(cx, cy, deep - 0.5f), V(cx, cy, deep - 0.8f), 0.16f, 16);
                // Gold and cash on the floor: as much as you have.
                int bars = Mathf.RoundToInt(Mathf.Lerp(6, 55, b.Gold)), left = bars; for (int row = 0; row < 6 && left > 0; row++) for (int i = 0; i < 11 - row * 2 && left > 0; i++, left--) for (int d = 0; d < 2; d++) k.Box(gold, V(x0 + 6.4f + (i - (10 - row * 2) / 2f) * 0.42f, VFloor + 0.2f + row * 0.2f, 2.2f + d * 0.62f), V(0.36f, 0.19f, 0.56f), 0, 0.5f, true); var note = Pt("#6FB572", 0.15f); var band = Pt("#E9E4D2", 0.2f); int piles = Mathf.RoundToInt(Mathf.Lerp(2, 16, b.Cash)); for (int i = 0; i < piles; i++) { float x = x0 + 10.6f + i % 4 * 0.98f, z = 2.1f + i / 8 * 0.85f; int high = 2 + (i * 7 + 3) % 3 + (i / 4 % 2); for (int j = 0; j < high; j++) { k.Box(note, V(x, VFloor + 0.25f + j * 0.3f, z), V(0.88f, 0.27f, 0.7f), 0, 0.5f, true); k.Box(band, V(x, VFloor + 0.25f + j * 0.3f, z), V(0.16f, 0.28f, 0.71f), 0, 0.5f, true); } }
                foreach (float x in new[] { x0 + 4, x0 + 9.2f, x0 + 14.5f }) { Slab(k, lamp, x - 1.2f, x + 1.2f, VTop - 0.2f, VTop - 0.12f, 2.8f, 3.02f, true); Lamp(x, VTop - 1.4f, 1.4f, 10, 1.6f, "#F2F7FF"); }
                if (b.Tunnel)
                {
                    // The tunnel's round bore with a pod waiting on its rail.
                    float tx = s - 24.4f, ty = VFloor + 2.1f; var ring = Sf("concrete", "#8E949B"); k.Tube(rim, V(tx, ty, -0.16f), V(tx, ty, -0.04f), 2.3f, 40); k.Tube(dark, V(tx, ty, -0.18f), V(tx, ty, -0.15f), 2.12f, 40); var blue = Shapes.Glow(Shapes.Hex("#5CE1E6")); for (int i = 0; i < 3; i++) { float r = 2.0f - i * 0.42f; for (int q = 0; q < 36; q++) { float a = q * Mathf.PI / 18, c = a + Mathf.PI / 18; k.Tube(i == 0 ? ring : blue, V(tx + Mathf.Cos(a) * r, ty + Mathf.Sin(a) * r, -0.19f), V(tx + Mathf.Cos(c) * r, ty + Mathf.Sin(c) * r, -0.19f), i == 0 ? 0.05f : 0.016f, 5, false); } } Slab(k, Pt("#E9EDF2", 0.7f), tx - 0.95f, tx + 0.95f, ty - 1.25f, ty + 0.6f, -0.5f, -0.2f, true); Slab(k, Pt("#1A2A36", 0.9f), tx - 0.78f, tx + 0.78f, ty - 0.35f, ty + 0.45f, -0.53f, -0.5f, true); foreach (int e in new[] { -1, 1 }) Slab(k, lamp, tx + e * 0.62f - 0.14f, tx + e * 0.62f + 0.14f, ty - 0.9f, ty - 0.76f, -0.53f, -0.5f, true);
                }
                else Dashes(b.Of("tunnel"));
            }
            else Dashes(b.Of("vault"));

            // ----- The car warehouse -----
            if (b.Warehouse)
            {
                const float deep = 9; var wall = Pt("#2A2E35", 0.45f); var mirror = Pt("#0D0F12", 0.9f); var lit = Shapes.Glow(Shapes.Hex(Workplace.HexColors[Mathf.Clamp(b.Hex, 0, Workplace.HexColors.Length - 1)].hex)); float x0 = s + 2.8f, x1 = s + 27; Room(x0, x1, WFloor, VTop, deep, wall, mirror, dark); const float r = 1.05f; float w = r * Mathf.Sqrt(3);
                for (int j = 0; j < 4; j++) for (int i = 0; i * w < x1 - x0; i++) { float hx = x0 + 1.1f + (i + (j & 1) * 0.5f) * w, hz = 1.2f + j * r * 1.5f; if (hx + r > x1) continue; for (int q = 0; q < 3; q++) { float a = (60 * q + 30) * Mathf.Deg2Rad, c = a + 60 * Mathf.Deg2Rad; k.Tube(lit, V(hx + Mathf.Cos(a) * r, VTop - 0.28f, hz + Mathf.Sin(a) * r), V(hx + Mathf.Cos(c) * r, VTop - 0.28f, hz + Mathf.Sin(c) * r), 0.045f, 5, false); } }
                Slab(k, lit, x0 + 0.1f, x1 - 0.1f, WFloor + 0.5f, WFloor + 0.55f, deep - 0.05f, deep, true); var deck = Pt("#3A414A", 0.6f);
                for (int i = 0; i < 4; i++)
                {
                    float x = x0 + 3.5f + i * 5.75f; var turn = Quaternion.Euler(0, 180 + (i % 2 == 0 ? -32 : -24), 0); if (b.Platforms) { k.Cyl(deck, V(x, WFloor + 0.1f, 4.2f), 2.5f, 0.1f, 40); k.Ring(lit, V(x, WFloor + 0.12f, 4.2f), 2.52f, 0.05f, 40); } b.Cars.Add(("floor", V(x, WFloor + (b.Platforms ? 0.2f : 0.1f), 4.2f), turn));
                    if (!b.Stacks) continue; float y = WFloor + 3.35f; Slab(k, deck, x - 2.45f, x + 2.45f, y - 0.16f, y, 1.8f, 6.6f, true); Slab(k, lit, x - 2.45f, x + 2.45f, y - 0.11f, y - 0.06f, 1.77f, 1.8f, true); foreach (float px in new[] { x - 2.38f, x + 2.38f }) foreach (float pz in new[] { 1.9f, 6.5f }) Slab(k, steel, px - 0.07f, px + 0.07f, WFloor + 0.1f, y, pz - 0.07f, pz + 0.07f, true); b.Cars.Add(("deck", V(x, y, 4.2f), turn));
                }
                foreach (float x in new[] { x0 + 4, x0 + 12, x0 + 20 }) { Lamp(x, VTop - 0.9f, 1.2f, 11, 1.8f, "#EAF2FF"); Lamp(x, WFloor + 2.4f, -1.2f, 9, 1.1f, "#EAF2FF"); }
            }
            else Dashes(b.Of("ware"));

            k.Build(b.Root, "The cut", true, true);
            float Front() { for (int z = 0; z < plan.NZ; z++) for (int l = 0; l < HomePlan.Levels; l++) for (int x = 0; x < plan.NX; x++) if (plan.Slab[l, x, z] > 0) return plan.Z(z); return 0; }
            // The house itself, on its lawn, and a palm or two beside it.
            if (plan != null && plan.Feet() > 0) { var at = new GameObject("Home").transform; at.SetParent(b.Root, false); at.localPosition = V(0, 0, 1.6f - Front()); var look = BuildHome(at, plan, "below", Vector3.zero, 0, true); foreach (var l in look.Lamps) l.gameObject.SetActive(false); }
            foreach (var (x, z, h) in new[] { (-17.5f, 6f, 8.2f), (-15.6f, 9f, 9.4f), (s + 13.2f, 9f, 7.4f) }) { if (Mathf.Abs(x) < plan.NX * 0.25f + 0.5f) continue; var t = new Kit(); var bark = Sf("boards", "#8A7358"); Vector3 a = V(x, 0, z); for (int i = 0; i < 6; i++) { var c = a + V(0.05f + i * 0.02f, h / 6, 0); t.Tube(bark, a, c, 0.2f - i * 0.015f, 9, false, 0.185f - i * 0.015f); a = c; } var leaf = Pt("#4E7F3A", 0.15f); for (int i = 0; i < 13; i++) { float q = i * Mathf.PI * 2 / 13 + x; var o = V(Mathf.Cos(q), 0, Mathf.Sin(q)); var side = V(-o.z, 0, o.x); Vector3 p = a; for (int j = 0; j < 6; j++) { var e = a + o * (0.55f * (j + 1)) + Vector3.up * (0.55f * Mathf.Sin((j + 1) * 0.62f) - 0.06f * (j + 1) * (j + 1) * 0.75f); float w0 = 0.34f - j * 0.05f, w1 = 0.34f - (j + 1) * 0.05f; for (int f = -1; f <= 1; f += 2) { k = t; Vector3 d0 = p + f * side * w0 - Vector3.up * 0.14f, d1 = e + f * side * w1 - Vector3.up * 0.14f; t.Quad(leaf, p, e, d1, d0, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); t.Quad(leaf, p, d0, d1, e, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); } p = e; } } t.Build(b.Root, "Palm", true, true); }
        }

        /// For the preview tool: everything owned, or nothing yet.
        public static void BelowPreview(Transform root, bool all)
        {
            var p = new HomePlan(52, 80); p.Starter(); if (all) { p.Ramp = 48; p.Lift = new BuiltLift { x = 22, z = 45, t = 0 }; p.Clean(); } BelowStage(root, p, new Below { Garage = all, Lift = all, Vault = all, Tunnel = all, Warehouse = all, Stacks = all, Platforms = all, Gold = 0.7f, Cash = 0.6f });
        }
    }
}
