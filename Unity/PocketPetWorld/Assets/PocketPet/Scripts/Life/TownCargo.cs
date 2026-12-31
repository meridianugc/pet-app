using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Sky Cargo at the airport: the truck tunnel under the east runway (its shape is CargoTunnel.cs)
    /// and the yard it comes up in, with loading docks, trailers, air-cargo cans and a gatehouse.
    /// Trucks come and go all day (WayTraffic).
    public partial class Town
    {
        public Way CargoIn, CargoOut;

        /// The two lanes, for the map and the GPS.
        void PlanCargo()
        {
            Way Lane(string name, bool back)
            {
                var w = new Way { Name = name, Half = 2.7f, Lanes = 1 }; float lat = back ? -2.6f : 2.6f;
                for (float s = 0; s < CargoTunnel.End; s += 3) w.P.Add(CargoTunnel.At(s, lat));
                w.P.Add(CargoTunnel.At(CargoTunnel.End, lat)); w.P.Add(CargoTunnel.At(CargoTunnel.End, lat) + V(-4, 0, 0));
                if (back) w.P.Reverse();
                // The way in ends where the way out begins: round in the mouth of the yard.
                else foreach (var (dx, dz) in new[] { (-6.2f, 1.8f), (-7, 0), (-6.2f, -1.8f), (-4.2f, -2.6f), (-2.5f, -2.6f) }) w.P.Add(V(CargoTunnel.YardX + dx, 0, CargoTunnel.WestZ + dz));
                w.S.Add(0); for (int i = 1; i < w.P.Count; i++) w.S.Add(w.S[i - 1] + (w.P[i] - w.P[i - 1]).magnitude);
                w.Finish(); return AddWay(w);
            }
            CargoIn = Lane("Cargo Tunnel", false); CargoOut = Lane("Cargo Tunnel", true);
        }

        /// Opens the no-go land where the ramp and the yard are, and builds it all.
        void Cargo()
        {
            foreach (var hole in new[] { CargoTunnel.Yard, CargoTunnel.Mouth, CargoTunnel.CutW, Rect.MinMaxRect(CargoTunnel.CutN.xMin, CargoTunnel.CutN.yMin, CargoTunnel.CutN.xMax, CargoTunnel.RoadZ - 3) }) OpenGround(hole);
            OpenGround(FreighterPath, 20); OpenGround(FreighterApron, 20);      // the cuts above leave strips here, one only a meter wide
            var g = new GameObject("Cargo tunnel").transform; g.SetParent(AirRoot, false);
            CargoTube(g); CargoYardWest(g); TruckBay(g); Hatches();
            Pins.Add((new Vector2(CargoTunnel.Yard.center.x, CargoTunnel.Yard.center.y), Shapes.Hex("#5E3FA8"), "Sky Cargo"));
            var t = AirRoot.gameObject.AddComponent<WayTraffic>(); t.Cargo = true; t.Begin(this); g.gameObject.AddComponent<TunnelGate>().Begin(t);
        }

        /// Cuts a piece out of the big no-go areas.
        void OpenGround(Rect h, float least = 2000)
        {
            for (int i = Solids.Count - 1; i >= 0; i--)
            {
                var s = Solids[i];
                if (s.width * s.height < least || !s.Overlaps(h)) continue;
                Solids.RemoveAt(i); bool edge = limits.Remove(s); void Keep(Rect r) { if (edge) Limit(r); else Solids.Add(r); }
                float x0 = Mathf.Max(s.xMin, h.xMin), x1 = Mathf.Min(s.xMax, h.xMax);
                if (h.xMin > s.xMin) Keep(Rect.MinMaxRect(s.xMin, s.yMin, h.xMin, s.yMax));
                if (h.xMax < s.xMax) Keep(Rect.MinMaxRect(h.xMax, s.yMin, s.xMax, s.yMax));
                if (h.yMin > s.yMin) Keep(Rect.MinMaxRect(x0, s.yMin, x1, h.yMin));
                if (h.yMax < s.yMax) Keep(Rect.MinMaxRect(x0, h.yMax, x1, s.yMax));
            }
        }

        static bool NearCargoCut(float x, float z, float pad) => x > CargoTunnel.CutN.xMin - pad && x < CargoTunnel.CutN.xMax + pad + 12 && z > CargoTunnel.CutN.yMin - pad && z < CargoTunnel.RoadZ + pad;

        void CargoTube(Transform g)
        {
            var tar = Look.Asphalt(); var tile = Sf("tile", "#E4DFD0"); var band = Sf("tile", "#5E3FA8"); var wall = Sf("ashlar", "#B9B2A2"); var trim = Sf("ashlar", "#D3CBB8"); var slab = Look.Concrete(0.35f); var curb = Look.Concrete(0.4f);
            var dark = Shapes.Mat(Shapes.Hex("#26282B"), 0.4f); var pipe = Shapes.Mat(Shapes.Hex("#8D9399"), 0.6f); var lamp = Shapes.Glow(Shapes.Hex("#FFE3B5")); var amber = Shapes.Glow(Shapes.Hex("#FFB02E")); var red = Shapes.Glow(Shapes.Hex("#FF4A3D")); var green = Shapes.Glow(Shapes.Hex("#58E08A"));
            const float W = CargoTunnel.Wall, C = CargoTunnel.Clear;
            Vector3 P(float s, float lat, float up) => CargoTunnel.At(s, lat, up);
            Vector3 Q(float s, float lat, float y) { var p = CargoTunnel.At(s, lat); p.y = y; return p; }
            var k = new Kit(); var soft = new Kit();
            Material Shine(string hex, float strength) { var m = new Material(Resources.Load<Material>("PocketPet/Particle")); var c = Shapes.Hex(hex); c.a = strength; Shapes.SetColor(m, c); return m; }
            var pool = Shine("#FFDCA6", 0.34f);
            void Flat(Material m, float a, float b, float l0, float l1, float up)
            {
                Vector3 p0 = P(a, l0, up), p1 = P(b, l0, up), p2 = P(b, l1, up), p3 = P(a, l1, up);
                k.Quad(m, p0, p1, p2, p3, new Vector2(p0.x, p0.z) / 2, new Vector2(p1.x, p1.z) / 2, new Vector2(p2.x, p2.z) / 2, new Vector2(p3.x, p3.z) / 2);
            }
            // An upright face at lateral l, from y0 to y1 at each end, looking right (1) or left (-1).
            void Side(Material m, float a, float b, float l, float y0a, float y1a, float y0b, float y1b, int face)
            {
                Vector3 p0 = Q(a, l, y0a), p1 = Q(a, l, y1a), p2 = Q(b, l, y1b), p3 = Q(b, l, y0b);
                Vector2 T(float s, float y) => new Vector2(s, y) / 2;
                if (face > 0) k.Quad(m, p0, p1, p2, p3, T(a, y0a), T(a, y1a), T(b, y1b), T(b, y0b)); else k.Quad(m, p3, p2, p1, p0, T(b, y0b), T(b, y1b), T(a, y1a), T(a, y0a));
            }
            // Cut every length at the ends of the roof, so nothing straddles them.
            var cuts = new List<float>();
            foreach (var (a, b) in new[] { (0f, CargoTunnel.RoofA), (CargoTunnel.RoofA, CargoTunnel.RoofB), (CargoTunnel.RoofB, CargoTunnel.End) }) { int n = Mathf.CeilToInt((b - a) / 3); for (int i = 0; i < n; i++) cuts.Add(Mathf.Lerp(a, b, i / (float)n)); }
            cuts.Add(CargoTunnel.End);
            // The truck lift's shutter is in the west wall here: the wall stops at both sides of it.
            const float d0 = ShutterS - 3.1f, d1 = ShutterS + 3.1f; cuts.RemoveAll(s => s > d0 - 1.7f && s < d1 + 1.7f); cuts.AddRange(new[] { d0, ShutterS, d1 }); cuts.Sort();
            for (int i = 0; i + 1 < cuts.Count; i++)
            {
                float a = cuts[i], b = cuts[i + 1], ha = CargoTunnel.Floor(a), hb = CargoTunnel.Floor(b); bool roof = CargoTunnel.Roofed((a + b) / 2);
                Flat(tar, a, b, -W, W, 0.02f);
                foreach (float l in new[] { -0.16f, 0.16f }) Flat(WayYellow, a, b, l - 0.06f, l + 0.06f, 0.035f);
                foreach (float l in new[] { -4.75f, 4.75f }) Flat(WayPaint, a, b, l - 0.07f, l + 0.07f, 0.035f);
                if (ha < -0.02f || hb < -0.02f)
                    foreach (int s in new[] { -1, 1 })
                    {
                        // A raised walkway along each wall.
                        if (s > 0 && a > d0 - 0.1f && b < d1 + 0.1f) { Flat(tar, a, b, W - 0.1f, W + 0.2f, 0.02f); Side(tile, a, b, W, ha + 4.6f, ha + C, hb + 4.6f, hb + C, -1); continue; }
                        float e = s * 5.15f; Flat(curb, a, b, Mathf.Min(e, s * W), Mathf.Max(e, s * W), 0.2f); Side(curb, a, b, e, ha, ha + 0.2f, hb, hb + 0.2f, -s);
                        if (roof)
                        {
                            Side(tile, a, b, s * W, ha, ha + C, hb, hb + C, -s); Side(band, a, b, s * (W - 0.02f), ha + 1.5f, ha + 1.95f, hb + 1.5f, hb + 1.95f, -s); Side(wall, a, b, s * (W - 0.03f), ha + 0.2f, ha + 0.8f, hb + 0.2f, hb + 0.8f, -s);
                            foreach (float y in new[] { 4.15f, 4.4f }) k.Tube(pipe, P(a, s * (W - 0.16f), y), P(b, s * (W - 0.16f), y), 0.06f, 6, false);
                            if (i % 2 == 0) k.Box(dark, P(a, s * (W - 0.1f), 4.27f), V(0.2f, 0.6f, 0.08f), YawOf(CargoTunnel.Dir(a)), 0.5f, true, true);
                        }
                        else
                        {
                            // The open cut: stone up to the ground, a coping you can't drive over, a rail on it.
                            Side(wall, a, b, s * W, ha, 0, hb, 0, -s);
                            if (Mathf.Min(ha, hb) > -0.15f) continue;
                            float o = s * (W + 0.45f); Side(trim, a, b, s * W, 0, 0.9f, 0, 0.9f, -s); Side(trim, a, b, o, -0.05f, 0.9f, -0.05f, 0.9f, s);
                            Vector3 q0 = Q(a, Mathf.Min(s * W, o), 0.9f), q1 = Q(b, Mathf.Min(s * W, o), 0.9f), q2 = Q(b, Mathf.Max(s * W, o), 0.9f), q3 = Q(a, Mathf.Max(s * W, o), 0.9f); k.Face(trim, q0, q1, q2, q3, Vector2.one * 0.5f);
                            k.Tube(Steel, Q(a, s * (W + 0.22f), 1.35f), Q(b, s * (W + 0.22f), 1.35f), 0.05f, 6, false); if (i % 2 == 0) k.Box(Steel, Q(a, s * (W + 0.22f), 1.12f), V(0.08f, 0.46f, 0.08f), 0, 0.5f, false);
                        }
                    }
                if (!roof) continue;
                // The ceiling, and above it a slab that keeps the sun out.
                { Vector3 p0 = P(a, -W, C), p1 = P(b, -W, C), p2 = P(b, W, C), p3 = P(a, W, C); k.Face(slab, p3, p2, p1, p0, Vector2.one * 0.5f); }
                { Vector3 p0 = Q(a, -W - 0.4f, -0.3f), p1 = Q(b, -W - 0.4f, -0.3f), p2 = Q(b, W + 0.4f, -0.3f), p3 = Q(a, W + 0.4f, -0.3f); k.Face(slab, p0, p1, p2, p3, Vector2.one * 0.5f); }
                float m0 = (a + b) / 2, yaw = YawOf(CargoTunnel.Dir(m0));
                foreach (float l in new[] { -2.6f, 2.6f })
                {
                    k.Box(dark, P(m0, l, C - 0.06f), V(0.5f, 0.12f, 2.3f), yaw, 0.5f, false, true); k.Box(lamp, P(m0, l, C - 0.13f), V(0.32f, 0.05f, 2.1f), yaw, 0.5f, false, true);
                    if (i % 2 == 0) { Vector3 p0 = P(m0 - 4.2f, l - 2.9f, 0.06f), p1 = P(m0 + 4.2f, l - 2.9f, 0.06f), p2 = P(m0 + 4.2f, l + 2.9f, 0.06f), p3 = P(m0 - 4.2f, l + 2.9f, 0.06f); soft.Quad(pool, p0, p1, p2, p3, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
                }
            }
            // Jet fans in pairs, green doors to the escape passage, and little red and white markers.
            for (float s = CargoTunnel.RoofA + 16; s < CargoTunnel.RoofB - 10; s += 34)
            {
                var d = CargoTunnel.Dir(s); float yaw = YawOf(d);
                foreach (float l in new[] { -0.75f, 0.75f }) { var c = P(s, l, C - 0.62f); k.Tube(pipe, c - d * 1.5f, c + d * 1.5f, 0.42f, 14); k.Tube(dark, c - d * 1.54f, c + d * 1.54f, 0.33f, 12); k.Box(dark, P(s, l, C - 0.12f), V(0.25f, 0.25f, 0.6f), yaw, 0.5f); }
                foreach (int e in new[] { -1, 1 })
                {
                    float q = s + 8 * e, y2 = YawOf(CargoTunnel.Dir(q)); void Bit(Material m, float along, float y, float proud, float tall, float wide) => k.Box(m, P(q + along, e * (W - proud / 2), y), V(proud, tall, wide), y2, 0.5f, true, true);
                    var frame = Shapes.Mat(Shapes.Hex("#C9CDCB"), 0.3f); var door = Shapes.Mat(Shapes.Hex("#24583B"), 0.35f);
                    Bit(frame, 0, 1.32f, 0.03f, 2.2f, 1.2f); Bit(door, 0, 1.27f, 0.045f, 2.04f, 1.0f); Bit(pipe, 0, 1.2f, 0.11f, 0.06f, 0.82f); Bit(frame, 0, 0.45f, 0.052f, 0.24f, 0.9f); Bit(lamp, 0.24f, 1.85f, 0.055f, 0.42f, 0.18f);
                    Bit(dark, 0, 2.62f, 0.14f, 0.3f, 0.78f); Bit(green, 0, 2.62f, 0.15f, 0.22f, 0.7f); Bit(lamp, -0.2f, 2.62f, 0.155f, 0.14f, 0.12f); Bit(lamp, 0.1f, 2.62f, 0.155f, 0.04f, 0.3f);
                }
            }
            for (float s = 20; s < CargoTunnel.End - 8; s += 8) foreach (int e in new[] { -1, 1 }) if (e < 0 || Mathf.Abs(s - ShutterS) > 3.6f) k.Box(e > 0 ? lamp : red, P(s, e * (W - 0.06f), 0.95f), V(0.1f, 0.16f, 0.22f), YawOf(CargoTunnel.Dir(s)), 0.5f, true, true);
            // The two mouths: a deep stone beam with the name on it, lamps, and flashing-amber clearance bars.
            foreach (var (s, way) in new[] { (CargoTunnel.RoofA, -1f), (CargoTunnel.RoofB, 1f) })
            {
                var d = CargoTunnel.Dir(s) * way; float yaw = YawOf(d), top = CargoTunnel.Floor(s) + C; var c = Q(s, 0, 0) - d * 0.45f;
                k.Box(trim, c + V(0, (top + 1.3f) / 2 - 0.05f, 0), V(W * 2 + 2.2f, 1.3f - top + 0.1f, 1), yaw, 0.5f, true, true); k.Box(wall, c + V(0, 1.4f, 0) + d * 0.1f, V(W * 2 + 2.8f, 0.28f, 1.4f), yaw, 0.5f, true, true);
                k.Box(amber, c + V(0, top + 0.18f, 0) + d * 0.52f, V(W * 2 - 0.4f, 0.14f, 0.06f), yaw, 0.5f, true, true);
                foreach (int e in new[] { -1, 1 }) { var p = c + Way.Right(d) * e * (W - 0.7f) + d * 0.6f + V(0, 0.4f, 0); k.Box(dark, p, V(0.4f, 0.6f, 0.25f), yaw, 0.5f, true, true); k.Box(lamp, p + d * 0.1f, V(0.28f, 0.45f, 0.12f), yaw, 0.5f, true, true); }
                Sign(c + d * 0.56f + V(0, 0.35f, 0), yaw, way < 0 ? "SKY CARGO  ·  CLEARANCE 15 FT" : "CARGO RD  ·  I-410", "#5E3FA8", 8.4f, 0.95f, g);
            }
            foreach (var (s, text) in new[] { (190f, "RUNWAY 35R  ABOVE"), (CargoTunnel.RoofB - 30, "TAXIWAY  ABOVE") }) { var d = CargoTunnel.Dir(s); Sign(P(s, W - 0.12f, 3.2f), YawOf(-Way.Right(d)), text, "#1C2A44", 4.6f, 0.8f, g); }
            k.Build(g, "Tunnel", true, true); soft.Build(g, "Tunnel light", false);

            // The turn off Cargo Road: the ground at the top of the ramp, a blue sign and a gatehouse.
            var t = new Kit(); float north = CargoTunnel.RoadZ - 4.5f;
            foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 6; i++) { float a = i / 6f * Mathf.PI / 2, b = (i + 1) / 6f * Mathf.PI / 2; Vector3 O(float q) => V(CargoTunnel.NorthX + e * (W + 5 - Mathf.Cos(q) * 5), 0.021f, north - 5 + Mathf.Sin(q) * 5); var corner = V(CargoTunnel.NorthX + e * W, 0.021f, north); if (e > 0) t.Tri(tar, corner, O(b), O(a), new Vector2(corner.x, corner.z) / 2, new Vector2(O(b).x, O(b).z) / 2, new Vector2(O(a).x, O(a).z) / 2); else t.Tri(tar, corner, O(a), O(b), new Vector2(corner.x, corner.z) / 2, new Vector2(O(a).x, O(a).z) / 2, new Vector2(O(b).x, O(b).z) / 2); }
            foreach (var (x, face) in new[] { (790f, 90f) })
            {
                var at = V(x, 0, CargoTunnel.RoadZ - 8.5f); foreach (float dz in new[] { -1.8f, 1.8f }) t.Cyl(Pole, at + V(0, 0, dz), 0.1f, 4.6f, 8); Sign(at + V(0.12f, 3.6f, 0), face, "SKY CARGO\nTRUCKS LEFT", "#5E3FA8", 4.8f, 1.9f, g);
            }
            t.Build(g, "Cargo Road turn", true, true);
            Map.Add((Rect.MinMaxRect(CargoTunnel.CutN.xMin, CargoTunnel.CutN.yMin, CargoTunnel.CutN.xMax, CargoTunnel.RoadZ), MapRoad, 2)); Map.Add((CargoTunnel.CutW, MapRoad, 2));
        }

        void CargoYardWest(Transform g)
        {
            var k = new Kit(); var y = CargoTunnel.Yard; var m = CargoTunnel.Mouth; var yellow = Shapes.Mat(Shapes.Hex("#F0C531"), 0.3f); var white = Shapes.Mat(Shapes.Hex("#F2F2EC"), 0.3f); var dark = Shapes.Mat(Shapes.Hex("#26282B"), 0.4f); var rubber = Shapes.Mat(Shapes.Hex("#1A1A1C"), 0.2f); var purple = Shapes.Mat(Shapes.Hex("#5E3FA8"), 0.45f); var wire = Shapes.Mat(Shapes.Hex("#8E949C"), 0.4f);
            var slab = Look.Concrete(0.35f); k.Ground(slab, y, 0.07f); k.Ground(slab, m, 0.068f);
            for (float z = y.yMin + 9; z < y.yMax; z += 9) k.Box(dark, V(y.center.x, 0.075f, z), V(y.width, 0.006f, 0.05f), 0, 0.5f);
            foreach (float x in new[] { 551f, 562 }) k.Box(dark, V(x, 0.075f, y.center.y), V(0.05f, 0.006f, y.height), 0, 0.5f);
            Map.Add((y, MapLot, 2)); Map.Add((m, MapLot, 2));

            // Docks along the back of the hangar: a numbered bay, bumpers, a shelter and a light at each door.
            float wallX = 583; int bay = 0;
            for (float z = 987.5f; z < 1040; z += 15)
            {
                bay++; k.Block(slab, V(wallX - 0.45f, 0, z), V(0.9f, 1.15f, 5.4f), 0, 0.5f); foreach (float dz in new[] { -1.6f, 1.6f }) k.Box(rubber, V(wallX - 0.98f, 0.8f, z + dz), V(0.2f, 0.6f, 0.4f), 0, 0.5f);
                foreach (float dz in new[] { -1.65f, 1.65f }) k.Box(rubber, V(wallX - 0.6f, 2.9f, z + dz), V(0.7f, 3.4f, 0.5f), 0, 0.5f); k.Box(rubber, V(wallX - 0.6f, 4.75f, z), V(0.7f, 0.5f, 3.8f), 0, 0.5f, true, true);
                k.Box(Shapes.Glow(Shapes.Hex(bay == 2 ? "#FF4A3D" : "#3DDC97")), V(wallX - 0.35f, 2.6f, z + 2.5f), V(0.12f, 0.3f, 0.3f), 0, 0.5f, true, true);
                Sign(V(wallX - 0.95f, 5.75f, z), 270, bay.ToString(), "#5E3FA8", 1.3f, 1.1f, g);
                foreach (float dz in new[] { -2.1f, 2.1f }) k.Box(yellow, V(wallX - 7.6f, 0.08f, z + dz), V(13, 0.008f, 0.16f), 0, 0.5f);
            }
            // Two trailers backed onto bays 1 and 4 and one waiting along the fence.
            CargoTrailer(k, V(575.4f, 0, 987.5f), 90, "#F2F2EE", purple); CargoTrailer(k, V(575.4f, 0, 1032.5f), 90, "#D8DCE2", purple); CargoTrailer(k, V(543.6f, 0, 1002), 0, "#5E3FA8", white);
            // Cans and pallets at the south end, by the fence.
            CargoYard(k, Rect.MinMaxRect(557, 969, 582, 977)); Solids.Add(Rect.MinMaxRect(557, 969, 582.6f, 976.5f));

            // Chain-link round it, with a gatehouse and a raised arm where the ramp comes up.
            void Fence(float x0, float z0, float x1, float z1)
            {
                float len = Mathf.Abs(x1 - x0) + Mathf.Abs(z1 - z0); bool ew = Mathf.Abs(x1 - x0) > Mathf.Abs(z1 - z0); Solids.Add(Rect.MinMaxRect(Mathf.Min(x0, x1) - (ew ? 0 : 0.12f), Mathf.Min(z0, z1) - (ew ? 0.12f : 0), Mathf.Max(x0, x1) + (ew ? 0 : 0.12f), Mathf.Max(z0, z1) + (ew ? 0.12f : 0))); var c = V((x0 + x1) / 2, 0, (z0 + z1) / 2); Vector3 L(float t) => ew ? V(t, 0, 0) : V(0, 0, t); Vector3 Z(float l, float h, float w) => ew ? V(l, h, w) : V(w, h, l);
                foreach (float h in new[] { 0.35f, 0.75f, 1.15f, 1.55f, 1.95f, 2.35f }) k.Box(wire, c + V(0, h, 0), Z(len, 0.025f, 0.025f), 0, 0.5f); for (float t = -len / 2; t <= len / 2 + 0.01f; t += 3) k.Box(DarkSteel, c + L(t) + V(0, 1.4f, 0), Z(0.09f, 2.8f, 0.09f), 0, 0.5f); for (float t = -len / 2; t < len / 2; t += 0.5f) k.Box(wire, c + L(t) + V(0, 1.35f, 0), Z(0.02f, 2.2f, 0.02f), 0, 0.5f, false); k.Box(DarkSteel, c + V(0, 2.65f, 0), Z(len, 0.06f, 0.06f), 0, 0.5f);
            }
            Fence(y.xMin + 0.2f, y.yMin, y.xMin + 0.2f, m.yMax); Fence(y.xMin, y.yMin + 0.2f, y.xMax, y.yMin + 0.2f); Fence(m.xMin, m.yMax - 0.2f, FreighterGateX - 2, m.yMax - 0.2f); Fence(FreighterGateX + 2, m.yMax - 0.2f, m.xMax, m.yMax - 0.2f);
            // The coping along both sides of the ramp, and over the tunnel's mouth.
            var cut = CargoTunnel.CutW; foreach (var (z0, z1) in new[] { (cut.yMin - 0.45f, cut.yMin), (cut.yMax, cut.yMax + 0.45f) }) Solids.Add(Rect.MinMaxRect(cut.xMin + 1.5f, z0, cut.xMax, z1)); Solids.Add(Rect.MinMaxRect(cut.xMax, cut.yMin - 0.45f, cut.xMax + 0.45f, cut.yMax + 0.45f));
            var hut = V(560.5f, 0, 1046.6f); k.Block(slab, hut, V(4.4f, 0.18f, 3.2f), 0, 0.5f); k.Block(white, hut + V(0, 0.18f, 0), V(3.4f, 1.0f, 2.3f), 0, 0.5f); k.Box(AirGlass, hut + V(0, 1.85f, 0), V(3.3f, 1.35f, 2.2f), 0, 0.1f); foreach (float dx in new[] { -1.65f, 1.65f }) foreach (float dz in new[] { -1.1f, 1.1f }) k.Box(DarkSteel, hut + V(dx, 1.85f, dz), V(0.12f, 1.4f, 0.12f), 0, 0.5f);
            k.Box(purple, hut + V(0, 2.7f, 0), V(4.2f, 0.34f, 3.1f), 0, 0.5f, true, true); k.Box(Shapes.Glow(Shapes.Hex("#FFE9C4")), hut + V(0, 2.5f, 0), V(1.8f, 0.06f, 0.3f), 0, 0.5f, false, true); Solids.Add(new Rect(hut.x - 2.2f, hut.z - 1.6f, 4.4f, 3.2f));
            var arm = V(556.8f, 0, 1048.4f); k.Block(yellow, arm, V(0.5f, 1.1f, 0.5f), 0, 0.5f); for (int i = 0; i < 6; i++) k.Box(i % 2 == 0 ? Shapes.Mat(Shapes.Hex("#D8362C"), 0.3f) : white, arm + V(0, 1.4f + i * 0.9f, 0.1f + i * 0.16f), V(0.12f, 0.92f, 0.12f), Quaternion.Euler(10, 0, 0), Vector2.one, true, true); Solids.Add(new Rect(arm.x - 0.25f, arm.z - 0.25f, 0.5f, 0.5f));

            // Floodlights, off by day.
            var warm = Shapes.Glow(Shapes.Hex("#FFF1D2")); var flood = new Material(Resources.Load<Material>("PocketPet/Particle")); { var c = Shapes.Hex("#FFE2B0"); c.a = 0.4f; Shapes.SetColor(flood, c); }
            foreach (float z in new[] { 980f, 1012, 1040 })
            {
                var at = V(541.2f, 0, z); 
                k.Beside(t => PocketPet.Pole.Stand(t, "cargo", at, Quaternion.identity, 12.2f, Vector3.right, LampGlows, (post, bulb, glare) =>
                {
                    post.Cyl(DarkSteel, Vector3.zero, 0.18f, 12, 8, true, 0.5f, 0.1f); post.Box(DarkSteel, V(0.6f, 12, 0), V(1.4f, 0.3f, 1.8f), 0, 0.5f, true, true); bulb.Box(warm, V(0.7f, 11.8f, 0), V(1.1f, 0.12f, 1.5f), 0, 0.5f, false, true);
                    const float r = 19; Vector3 p = V(14.8f, 0.1f, 0); glare.Quad(flood, p + V(-r, 0, -r), p + V(-r, 0, r), p + V(r, 0, r), p + V(r, 0, -r), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                }));
                Solids.Add(new Rect(at.x - 0.25f, at.z - 0.25f, 0.5f, 0.5f));
            }
            k.Build(g, "Cargo yard", true, true);
        }

        /// A parked box trailer (back end at yaw 90 is east), standing on its legs. You can bump into it.
        void CargoTrailer(Kit k, Vector3 at, float yaw, string box, Material stripe)
        {
            var q = Quaternion.Euler(0, yaw, 0); Vector3 P(float x, float y, float z) => at + q * V(x, y, z); var body = Shapes.Mat(Shapes.Hex(box), 0.35f); var steel = Shapes.Mat(Shapes.Hex("#6D737C"), 0.5f); var tyre = Shapes.Mat(Shapes.Hex("#1A1A1C"), 0.2f); var rib = Shapes.Mat(Shapes.Hex("#AEB4BC"), 0.45f);
            const float len = 12.4f, half = 1.28f;
            k.Box(body, P(0, 2.6f, 0), V(half * 2, 2.8f, len), yaw, 0.5f, true, true); k.Box(stripe, P(0, 2.15f, 0), V(half * 2 + 0.04f, 0.5f, len - 0.3f), yaw, 0.5f, true, true); k.Box(steel, P(0, 1.1f, 0), V(1.1f, 0.25f, len - 0.4f), yaw, 0.5f, true, true);
            for (float z = -len / 2 + 0.6f; z < len / 2; z += 1.24f) foreach (int s in new[] { -1, 1 }) k.Box(rib, P(s * (half + 0.03f), 2.6f, z), V(0.05f, 2.7f, 0.07f), yaw, 0.5f);
            foreach (float z in new[] { 3.4f, 4.7f }) { k.Tube(steel, P(-1.1f, 0.5f, z), P(1.1f, 0.5f, z), 0.08f, 8); foreach (int s in new[] { -1, 1 }) k.Tube(tyre, P(s * 0.72f, 0.5f, z), P(s * 1.25f, 0.5f, z), 0.5f, 16); }
            foreach (int s in new[] { -1, 1 }) { k.Block(steel, P(s * 0.8f, 0, -3.6f), V(0.14f, 1.1f, 0.14f), yaw, 0.5f); k.Block(steel, P(s * 0.8f, 0, -3.6f), V(0.34f, 0.06f, 0.34f), yaw, 0.5f); k.Box(Shapes.Glow(Shapes.Hex("#B3241C")), P(s * 1.05f, 1.15f, len / 2 + 0.02f), V(0.22f, 0.12f, 0.04f), yaw, 0.5f, true, true); }
            k.Box(steel, P(0, 0.55f, len / 2 - 0.1f), V(2.3f, 0.12f, 0.12f), yaw, 0.5f, true, true);
            bool ew = Mathf.Abs(Mathf.Sin(yaw * Mathf.Deg2Rad)) > 0.5f; float hx = ew ? len / 2 : half, hz = ew ? half : len / 2; Solids.Add(new Rect(at.x - hx, at.z - hz, hx * 2, hz * 2));
        }

        /// The trucks' round trip, as corners to be rounded off: in from Cargo Road, under the runway,
        /// past the docks and back out. The y is filled in from the tunnel's floor.
        public List<(Vector3 p, bool dock)> CargoLoop()
        {
            var l = new List<(Vector3, bool)>(); void Add(float x, float z, bool dock = false) => l.Add((V(x, 0, z), dock));
            void Line(float x0, float z0, float x1, float z1, bool dock = false) { float d = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(z1 - z0)); int n = Mathf.CeilToInt(d / 3); for (int i = 0; i < n; i++) Add(Mathf.Lerp(x0, x1, i / (float)n), Mathf.Lerp(z0, z1, i / (float)n), dock); }
            void Arc(float cx, float cz, float r, float a0, float a1) { int n = Mathf.Max(3, Mathf.CeilToInt(Mathf.Abs(a1 - a0) * Mathf.Deg2Rad * r / 2.4f)); for (int i = 0; i < n; i++) { float a = Mathf.Lerp(a0, a1, i / (float)n) * Mathf.Deg2Rad; Add(cx + Mathf.Sin(a) * r, cz + Mathf.Cos(a) * r); } }
            float Zr = CargoTunnel.RoadZ, X = CargoTunnel.NorthX, Zy = CargoTunnel.WestZ, Xy = CargoTunnel.YardX;
            Line(1560, Zr + 2.25f, X + 5.4f, Zr + 2.25f); Arc(X + 5.4f, Zr - 5.75f, 8, 0, -90);
            for (float s = 8; s < CargoTunnel.End; s += 3) { var p = CargoTunnel.At(s, 2.6f); Add(p.x, p.z); }
            Line(Xy, Zy + 2.6f, 556, Zy + 2.6f); Arc(556, Zy - 5.4f, 8, 0, -90); Line(548, Zy - 5.4f, 548, 987); Arc(556, 987, 8, 270, 180);
            Arc(556, 987, 8, 180, 90); Line(564, 987, 564, 1039, true); Arc(560, 1039, 4, 90, 0); Line(560, 1043, 557.2f, 1043); Arc(557.2f, 1048.2f, 5.2f, 180, 360);
            for (float s = CargoTunnel.End; s > 8; s -= 3) { var p = CargoTunnel.At(s, -2.6f); Add(p.x, p.z); }
            Arc(X + 7.1f, Zr - 6.75f, 4.5f, 270, 360); Line(X + 7.1f, Zr - 2.25f, 1560, Zr - 2.25f); Arc(1560, Zr, 2.25f, 180, 0);
            return l;
        }
    }
}
