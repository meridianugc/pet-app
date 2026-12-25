using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The two city parking garages you can see: concrete decks on columns, ramps, painted bays with
    /// numbers, strip lights, a glass elevator and gates. Where the floors and walls are comes from
    /// ParkingGarage, so what you see is what you bump into.
    public partial class Town
    {
        /// Every level has its own color, on the columns and the signs, so you remember where you parked.
        static readonly string[] LevelTints = { "#2F6BFF", "#1FA37A", "#F08A24", "#8A4FE0", "#E0433A" };
        public static string LevelTint(int level) => LevelTints[level % LevelTints.Length];

        void AddGarage(int id, string name, Rect inner, Vector2 corner, int levels, string accent, int side = 0)
        {
            var g = new ParkingGarage { Side = side, Id = id, Name = name, Foot = new Rect(corner.x, corner.y, ParkingGarage.W, ParkingGarage.D), Levels = levels };
            ParkingGarage.All.Add(g);
            var near = new GameObject(name);
            near.transform.SetParent(root, false);
            var far = new GameObject(name + " far");
            far.transform.SetParent(root, false);
            CityBlocks.Add(new CityBlock { Near = near, Far = far, Center = V(inner.center.x, 0, inner.center.y) });

            Look.Ground(near.transform, inner, 0.02f, Look.Concrete(0.35f), "Garage paving");
            float behind = inner.yMax - g.Foot.yMax;
            if (behind > 5)
            {
                Look.Ground(near.transform, Rect.MinMaxRect(inner.xMin, g.Foot.yMax + 1, inner.xMax, inner.yMax), 0.03f, Look.Lawn(0.4f), "Garage lawn");
                for (int i = 0; i < 4; i++) Tree(V(inner.xMin + 6 + i * (inner.width - 12) / 3, 0, inner.yMax - behind * 0.42f), 3, 5.5f);
            }

            // Driveways out to the road, the front walk to the elevator, and nothing standing in them.
            float street = inner.yMin - Sidewalk - 0.4f;
            foreach (var gate in ParkingGarage.Gates)
            {
                var drive = Rect.MinMaxRect(g.Foot.xMin + gate.x, street - 0.4f, g.Foot.xMin + gate.y, g.Foot.yMin);
                Look.Ground(near.transform, drive, 0.036f, Look.Asphalt(), "Driveway");
                Look.Ground(near.transform, new Rect(drive.x, street - 0.1f, drive.width, 0.2f), 0.104f, Look.Asphalt(), "Dropped curb");
                ParkingGarage.Keep.Add(Rect.MinMaxRect(drive.xMin - 0.8f, street - 1, drive.xMax + 0.8f, g.Foot.yMin));
            }
            ParkingGarage.Keep.Add(Rect.MinMaxRect(g.Foot.xMin + 17, street, g.Foot.xMin + 27, g.Foot.yMin));

            var k = new Kit();
            GarageFrame(k, g, Shapes.Mat(Shapes.Hex(accent), 0.45f));
            k.Build(near.transform, "Structure", true, true);
            GaragePaint(k, g);
            if (side != 0) GarageToTerminal(k, near.transform, g);
            k.Build(near.transform, "Paint and lights", false);
            GarageSigns(near.transform, g, accent);
            near.AddComponent<GarageView>().Set(g);

            // From far away: decks, columns and the lit sign.
            var f = new Kit();
            for (int l = 1; l < levels; l++) f.Box(GarageWall, g.World(ParkingGarage.W / 2, l * ParkingGarage.H + 0.35f, ParkingGarage.D / 2), V(ParkingGarage.W, 1.45f, ParkingGarage.D), 0, 0.2f, true, true);
            for (int i = 0; i <= 5; i++)
                foreach (var z in new[] { 0.3f, ParkingGarage.D - 0.3f }) f.Block(GarageWall, g.World(0.3f + i * (ParkingGarage.W - 0.6f) / 5, 0, z), V(0.6f, g.Top, 0.6f), 0, 0.2f, false);
            f.Block(Shapes.Mat(Shapes.Hex(accent), 0.45f), g.World(1.6f, g.Top - 1, -0.3f), V(2.6f, 4.6f, 0.5f));
            f.Build(far.transform, "Far", false);
            far.SetActive(false);

            Map.Add((g.Foot, Shapes.Hex(accent), 3));
            Pins.Add((g.Foot.center, Shapes.Hex(accent), name));
        }

        static readonly Material GarageWall = Surf.Get("concrete", "#DAD7CF");
        static readonly Material GarageUnder = Surf.Get("concrete", "#C4C1B9");
        static readonly Material GarageDeck = Surf.Get("concrete", "#7C7F86");
        static readonly Material GarageRamp = Surf.Get("concrete", "#6C6F76");
        static readonly Material GarageSteel = Shapes.Mat(Shapes.Hex("#8C939E"), 0.6f);
        static readonly Material GarageDark = Shapes.Mat(Shapes.Hex("#2A2E36"), 0.5f);

        /// The concrete: decks, ramps, railings, columns, the elevator shaft's frame.
        void GarageFrame(Kit k, ParkingGarage g, Material accent)
        {
            const float W = ParkingGarage.W, D = ParkingGarage.D, H = ParkingGarage.H, S = ParkingGarage.Slab, A = ParkingGarage.RampA, B = ParkingGarage.RampB, Z = ParkingGarage.Div;
            var shaft = ParkingGarage.Shaft;
            int n = g.Levels;
            Vector3 P(float x, float y, float z) => g.World(x, y, z);
            void Slab(float x0, float z0, float x1, float z1, float top)
            {
                Vector3 a = P(x0, top, z0), b = P(x0, top, z1), c = P(x1, top, z1), d = P(x1, top, z0), dn = Vector3.down * S;
                var uv = Vector2.one * 0.25f;
                k.Face(GarageDeck, a, b, c, d, uv);
                k.Face(GarageUnder, b + dn, a + dn, d + dn, c + dn, uv);
                k.Face(GarageWall, a + dn, a, d, d + dn, uv); k.Face(GarageWall, c + dn, c, b, b + dn, uv);
                k.Face(GarageWall, b + dn, b, a, a + dn, uv); k.Face(GarageWall, d + dn, d, c, c + dn, uv);
            }
            // A railing wall along x or z, optionally rising from y0 to y1.
            void Rail(float x0, float z0, float x1, float z1, float y0, float y1, float h = 1.1f, float t = 0.2f, float down = 0)
            {
                Vector3 a = P(x0, y0, z0), b = P(x1, y1, z1), side = Vector3.Cross(Vector3.up, V(x1 - x0, 0, z1 - z0).normalized) * (t / 2), up = Vector3.up * h, dn = Vector3.up * -down;
                var uv = Vector2.one * 0.3f;
                k.Face(GarageWall, a + side + dn, a + side + up, b + side + up, b + side + dn, uv);
                k.Face(GarageWall, b - side + dn, b - side + up, a - side + up, a - side + dn, uv);
                k.Face(GarageWall, a - side + up, b - side + up, b + side + up, a + side + up, uv);
                k.Face(GarageWall, a + side + up, b + side + up, b - side + up, a - side + up, uv);
                k.Face(GarageWall, a - side + dn, a - side + up, a + side + up, a + side + dn, uv);
                k.Face(GarageWall, b + side + dn, b + side + up, b - side + up, b - side + dn, uv);
            }

            // The ground floor.
            k.Ground(GarageDeck, g.Foot, 0.034f, 0.25f);
            for (int l = 1; l < n; l++)
            {
                float y = l * H;
                Slab(0, 0, shaft.xMin, shaft.yMax, y); Slab(shaft.xMax, 0, W, shaft.yMax, y);
                Slab(0, shaft.yMax, W, Z, y);
                Slab(0, Z, A, D, y); Slab(B, Z, W, D, y);
                // Railings: around the outside, along the ramp well, and across the roof's open end.
                Rail(0, 0.1f, shaft.xMin, 0.1f, y, y); Rail(shaft.xMax, 0.1f, W, 0.1f, y, y);
                Rail(0.1f, 0, 0.1f, D, y, y); Rail(W - 0.1f, 0, W - 0.1f, D, y, y);
                Rail(0, D - 0.1f, A, D - 0.1f, y, y); Rail(B, D - 0.1f, W, D - 0.1f, y, y);
                Rail(A, Z - 0.1f, B, Z - 0.1f, y, y);
                // Beams under the deck, so the ceiling has some depth.
                for (float z = 6; z < Z; z += 6) k.Box(GarageUnder, P(W / 2, y - S - 0.12f, z), V(W - 0.4f, 0.24f, 0.35f), 0, 0.3f, false, true);
            }
            Rail(A, Z, A, D, g.Top, g.Top);

            // Street level: low walls between the gates and doorways, solid along the sides and back.
            float at = 0;
            var gaps = new List<Vector2>(ParkingGarage.Gates); gaps.AddRange(ParkingGarage.Doorways); gaps.Add(new Vector2(shaft.xMin, shaft.xMax));
            gaps.Sort((p, q) => p.x.CompareTo(q.x));
            foreach (var gap in gaps) { if (gap.x - at > 0.05f) Rail(at, 0.1f, gap.x, 0.1f, 0, 0); at = gap.y; }
            if (W - at > 0.05f) Rail(at, 0.1f, W, 0.1f, 0, 0);
            EndWall(0.1f, g.Side < 0); EndWall(W - 0.1f, g.Side > 0); Rail(0, D - 0.1f, W, D - 0.1f, 0, 0);
            void EndWall(float x, bool door)
            {
                if (!door) { Rail(x, 0, x, D, 0, 0); return; }
                Rail(x, 0, x, ParkingGarage.SideDoor.x, 0, 0); Rail(x, ParkingGarage.SideDoor.y, x, D, 0, 0);
            }

            // Ramps, all climbing west to east.
            for (int l = 0; l < n - 1; l++)
            {
                float y0 = l * H, y1 = y0 + H;
                Vector3 a = P(A, y0, Z), b = P(A, y0, D), c = P(B, y1, D), d = P(B, y1, Z), dn = Vector3.down * S;
                var uv = Vector2.one * 0.25f;
                k.Face(GarageRamp, a, b, c, d, uv);
                if (l > 0) k.Face(GarageUnder, b + dn, a + dn, d + dn, c + dn, uv);
                float skirt = l > 0 ? S : 0;
                Rail(A, Z + 0.1f, B, Z + 0.1f, y0, y1, 0.9f, 0.2f, skirt);
                Rail(A, D - 0.1f, B, D - 0.1f, y0, y1, 1.1f, 0.2f, skirt);
                if (l == 0)
                {
                    // The first ramp stands on solid fill: its side toward the aisle, its back, and its high end.
                    k.Tri(GarageWall, P(A, 0, Z), P(B, H, Z), P(B, 0, Z), Vector2.zero, new Vector2(8, 1), new Vector2(8, 0));
                    k.Tri(GarageWall, P(B, 0, D), P(B, H, D), P(A, 0, D), new Vector2(8, 0), new Vector2(8, 1), Vector2.zero);
                    k.Face(GarageWall, P(B, 0, D), P(B, H, D), P(B, H, Z), P(B, 0, Z), uv);
                    k.Face(GarageWall, P(B, 0, Z), P(B, H, Z), P(B, H, D), P(B, 0, D), uv);
                }
                // Grip grooves across the ramp.
                for (int i = 1; i < 26; i++)
                {
                    float t = i / 26f, x = Mathf.Lerp(A, B, t), y = Mathf.Lerp(y0, y1, t) + 0.012f;
                    k.Face(GarageDark, P(x - 0.05f, y, Z + 0.5f), P(x - 0.05f, y, D - 0.5f), P(x + 0.05f, y + 0.015f, D - 0.5f), P(x + 0.05f, y + 0.015f, Z + 0.5f), Vector2.one);
                }
            }

            // Columns: round the outside, down the spine and at the ramp well. A band in the level's color on each.
            var posts = new List<(float x, float z, bool outer)>();
            foreach (var x in new[] { 0.2f, 8.75f, 17.5f, 26.5f, 35.25f, W - 0.2f }) { posts.Add((x, 0.0f, true)); posts.Add((x, D, true)); }
            foreach (var z in new[] { 8f, 16f, 24f, 32f }) { posts.Add((0, z, true)); posts.Add((W, z, true)); }
            for (int i = 0; i <= 9; i += 3) posts.Add((ParkingGarage.RowX + i * ParkingGarage.BayW, ParkingGarage.Spine, false));
            posts.Add((A - 0.05f, Z - 0.05f, false)); posts.Add((B + 0.05f, Z - 0.05f, false));
            foreach (var (x, z, outer) in posts)
            {
                float w = outer ? 0.55f : 0.5f;
                k.Block(GarageWall, P(x, 0, z), V(w, outer ? g.Top + 1.25f : g.Top - 0.1f, w), 0, 0.3f);
                for (int l = 0; l < n - (outer ? 0 : 1); l++)
                {
                    var tint = Shapes.Mat(Shapes.Hex(LevelTint(l)), 0.4f);
                    if (!outer) k.Block(tint, P(x, l * H + 0.02f, z), V(w + 0.04f, 1.3f, w + 0.04f), 0, 0.3f);
                }
            }

            // Metal fins up the front over both gates, stepping through the accent color.
            var pale = Shapes.Mat(Shapes.Hex("#EEF1F5"), 0.5f);
            foreach (var x0 in new[] { 0.75f, 35.8f })
                for (int i = 0; i < 17; i++)
                    k.Block(i % 4 == 1 ? accent : pale, P(x0 + i * 0.46f, H - S, -0.38f), V(0.1f, g.Top + 1.1f + S - H + 0.5f + 0.35f * Mathf.Sin(i * 0.7f), 0.3f), 0, 0.3f);
            k.Box(GarageSteel, P(4.5f, H - 0.1f, -0.38f), V(8.2f, 0.12f, 0.12f)); k.Box(GarageSteel, P(39.5f, H - 0.1f, -0.38f), V(8.2f, 0.12f, 0.12f));

            // The elevator: steel frame all the way up, a cap over the roof stop.
            float cap = g.Top + H - 0.6f;
            foreach (var x in new[] { shaft.xMin, shaft.xMax }) foreach (var z in new[] { shaft.yMin, shaft.yMax }) k.Block(GarageDark, P(x, 0, z), V(0.16f, cap, 0.16f), 0, 0.3f);
            for (int l = 0; l <= n; l++)
            {
                float y = l < n ? l * H - 0.18f : cap;
                if (l > 0) foreach (var z in new[] { shaft.yMin, shaft.yMax }) k.Box(GarageDark, P(shaft.center.x, y, z), V(shaft.width, 0.3f, 0.14f), 0, 0.3f, true, true);
                if (l > 0) foreach (var x in new[] { shaft.xMin, shaft.xMax }) k.Box(GarageDark, P(x, y, shaft.center.y), V(0.14f, 0.3f, shaft.height), 0, 0.3f, true, true);
                if (l == n) continue;
                // Door frame: the sides beside the sliding doors and the header over them.
                float d0 = l * H;
                foreach (var x in new[] { shaft.xMin + 0.33f, shaft.xMax - 0.33f }) k.Block(accent, P(x, d0, shaft.yMax), V(0.5f, 2.5f, 0.14f), 0, 0.3f);
                k.Box(accent, P(shaft.center.x, d0 + 2.7f, shaft.yMax), V(shaft.width - 0.16f, 0.45f, 0.14f), 0, 0.3f, true, true);
            }
            k.Block(accent, P(shaft.center.x, cap, shaft.center.y), V(shaft.width + 0.9f, 0.3f, shaft.height + 0.9f), 0, 0.3f);
            k.Box(GarageWall, P(shaft.center.x, cap - 0.02f, shaft.center.y), V(shaft.width + 0.85f, 0.04f, shaft.height + 0.85f), 0, 0.3f, false, true);

            // Lamp masts on the roof.
            foreach (var x in new[] { 15f, 29f }) k.Cyl(GarageDark, P(x, g.Top, ParkingGarage.Spine), 0.09f, 5.2f, 8);
        }

        /// Bay lines and numbers, arrows, the lobby floors, bollards and strip lights.
        void GaragePaint(Kit k, ParkingGarage g)
        {
            const float W = ParkingGarage.W, H = ParkingGarage.H, Z = ParkingGarage.Div, A = ParkingGarage.RampA, B = ParkingGarage.RampB, X = ParkingGarage.RowX, BW = ParkingGarage.BayW, BL = ParkingGarage.BayL;
            var white = Shapes.Mat(Shapes.Hex("#F4F4F0"), 0.3f);
            var yellow = Shapes.Mat(Shapes.Hex("#F6C531"), 0.35f);
            var glow = Shapes.Glow(Shapes.Hex("#FFF6E2"));
            Vector3 P(float x, float y, float z) => g.World(x, y, z);
            void Flat(Material m, float x0, float z0, float x1, float z1, float y) => k.Face(m, P(x0, y, z0), P(x0, y, z1), P(x1, y, z1), P(x1, y, z0), Vector2.one * 0.5f);
            void Arrow(Material m, float x, float y, float z, Vector2 dir, float rise = 0)
            {
                // A painted arrow 3 m long, following a slope of 'rise' meters per meter along x.
                Vector3 L(float along, float across) { var q = new Vector2(x, z) + dir * along + new Vector2(dir.y, -dir.x) * across; return P(q.x, y + (q.x - x) * rise, q.y); }
                k.Face(m, L(-1.5f, -0.12f), L(0.4f, -0.12f), L(0.4f, 0.12f), L(-1.5f, 0.12f), Vector2.one);
                k.Tri(m, L(0.4f, -0.45f), L(1.5f, 0), L(0.4f, 0.45f), Vector2.zero, Vector2.up, Vector2.right);
            }
            for (int l = 0; l < g.Levels; l++)
            {
                float y = l * H + (l == 0 ? 0.048f : 0.014f);
                var tint = Shapes.Mat(Shapes.Hex(LevelTint(l)), 0.35f);
                // Bay lines.
                for (int i = 0; i <= 9; i++)
                {
                    float x = X + i * BW;
                    if (i <= 3 || i >= 6) Flat(white, x - 0.05f, 0.3f, x + 0.05f, BL + 0.3f, y);
                    Flat(white, x - 0.05f, ParkingGarage.Spine - BL, x + 0.05f, ParkingGarage.Spine + BL, y);
                }
                Flat(white, X, ParkingGarage.Spine - 0.05f, X + 9 * BW, ParkingGarage.Spine + 0.05f, y);
                // Bay numbers at the open end of each bay, read as you pull in.
                for (int i = 0; i < ParkingGarage.PerLevel; i++)
                {
                    var c = ParkingGarage.Spot(i);
                    bool north = i >= 6 && i < 15;                       // pulled into heading north
                    Digits(k, white, g, i + 1, c.x, y, c.y + (north ? -2.35f : 2.35f), north);
                }
                // The way round: along both aisles, up at the west end, down at the east end.
                foreach (var ax in new[] { 14f, 30f }) { Arrow(white, ax, y, 8.2f, Vector2.left); Arrow(white, ax, y, 10.4f, Vector2.right); Arrow(white, ax, y, 26f, Vector2.left); Arrow(white, ax, y, 28.4f, Vector2.right); }
                if (l < g.Levels - 1) { Arrow(white, 3.6f, y, 20, Vector2.up); Arrow(yellow, A + 3, l * H + 3 / (B - A) * H + 0.05f, 37.6f, Vector2.right, H / (B - A)); }
                if (l > 0) { Arrow(white, W - 3.6f, y, 24, Vector2.up); Arrow(yellow, B - 3, l * H - 3 / (B - A) * H + 0.05f, 33.4f, Vector2.left, H / (B - A)); }
                // The elevator lobby: a floor in the level's color behind yellow bollards.
                var lob = ParkingGarage.Lobby;
                Flat(tint, lob.xMin, 0.2f, ParkingGarage.Shaft.xMin, lob.yMax, y); Flat(tint, ParkingGarage.Shaft.xMax, 0.2f, lob.xMax, lob.yMax, y);
                Flat(tint, ParkingGarage.Shaft.xMin, ParkingGarage.Shaft.yMax, ParkingGarage.Shaft.xMax, lob.yMax, y);
                for (int i = 0; i <= 5; i++) k.Cyl(yellow, P(Mathf.Lerp(lob.xMin + 0.1f, lob.xMax - 0.1f, i / 5f), l * H, lob.yMax), 0.09f, 0.95f, 8);
                foreach (var x in new[] { lob.xMin + 0.1f, lob.xMax - 0.1f }) k.Cyl(yellow, P(x, l * H, 2.8f), 0.09f, 0.95f, 8);
                // Wheel stops.
                for (int i = 0; i < ParkingGarage.PerLevel; i++)
                {
                    var c = ParkingGarage.Spot(i);
                    float dz = i < 6 ? -2.35f : i < 15 ? 2.35f : -2.35f;
                    k.Block(GarageUnder, P(c.x, l * H, c.y + dz), V(1.7f, 0.12f, 0.16f), 0, 0.3f);
                }
                // Strip lights under the deck above (over the bays and aisles, and over the ramps' ends).
                if (l == g.Levels - 1) continue;
                float ly = (l + 1) * H - ParkingGarage.Slab - 0.05f;
                for (float x = 4.5f; x < W; x += 7f)
                    foreach (var z in new[] { 9f, 14.9f, 20.9f, 27f })
                    {
                        k.Box(GarageSteel, P(x, ly + 0.01f, z), V(2.6f, 0.08f, 0.34f), 0, 0.3f, false, true);
                        k.Box(glow, P(x, ly - 0.05f, z), V(2.4f, 0.06f, 0.2f), 0, 0.3f, false, true);
                    }
                foreach (var x in new[] { 4.5f, 39.5f }) k.Box(glow, P(x, ly, 35.5f), V(0.2f, 0.06f, 2.4f), 0, 0.3f, false, true);
                foreach (var x in new[] { 19.1f, 24.9f }) k.Box(glow, P(x, ly, 2.8f), V(0.2f, 0.06f, 2.0f), 0, 0.3f, false, true);
            }
            foreach (var x in new[] { 15f, 29f })
                foreach (var dz in new[] { -0.8f, 0.8f }) k.Box(glow, P(x, g.Top + 5.15f, ParkingGarage.Spine + dz), V(0.35f, 0.08f, 0.8f), 0, 0.3f, true, true);
            // Lit header bars over the gates.
            foreach (var gate in ParkingGarage.Gates) k.Box(glow, P((gate.x + gate.y) / 2, H - ParkingGarage.Slab - 0.12f, -0.06f), V(gate.y - gate.x, 0.08f, 0.08f), 0, 0.3f, true, true);
        }

        /// Seven-segment style painted numbers on the floor.
        static readonly int[] Segments = { 0x77, 0x24, 0x5D, 0x6D, 0x2E, 0x6B, 0x7B, 0x25, 0x7F, 0x6F };   // bits: top, up-left, up-right, middle, low-left, low-right, bottom

        static void Digits(Kit k, Material m, ParkingGarage g, int number, float cx, float y, float cz, bool north) => Digits(k, m, g.World, number, cx, y, cz, north);

        static void Digits(Kit k, Material m, System.Func<float, float, float, Vector3> at, int number, float cx, float y, float cz, bool north)
        {
            const float w = 0.3f, h = 0.32f, t = 0.045f, gap = 0.22f;       // half width, half height of one digit's halves
            string s = number.ToString();
            float s0 = north ? 1 : -1;                                       // which way is "up" for the driver
            for (int i = 0; i < s.Length; i++)
            {
                float ox = (i - (s.Length - 1) / 2f) * (w + gap);
                int bits = Segments[s[i] - '0'];
                void Bar(float x0, float z0, float x1, float z1)
                {
                    float ax = cx + s0 * (ox + x0), bx = cx + s0 * (ox + x1), az = cz + s0 * z0, bz = cz + s0 * z1;
                    float lx = Mathf.Min(ax, bx), hx = Mathf.Max(ax, bx), lz = Mathf.Min(az, bz), hz = Mathf.Max(az, bz);
                    k.Face(m, at(lx, y, lz), at(lx, y, hz), at(hx, y, hz), at(hx, y, lz), Vector2.one);
                }
                if ((bits & 1) != 0) Bar(-w / 2, h - t, w / 2, h + t);
                if ((bits & 2) != 0) Bar(-w / 2 - t, 0, -w / 2 + t, h);
                if ((bits & 4) != 0) Bar(w / 2 - t, 0, w / 2 + t, h);
                if ((bits & 8) != 0) Bar(-w / 2, -t, w / 2, t);
                if ((bits & 16) != 0) Bar(-w / 2 - t, -h, -w / 2 + t, 0);
                if ((bits & 32) != 0) Bar(w / 2 - t, -h, w / 2 + t, 0);
                if ((bits & 64) != 0) Bar(-w / 2, -h - t, w / 2, -h + t);
            }
        }

        void GarageSigns(Transform parent, ParkingGarage g, string accent)
        {
            const float H = ParkingGarage.H;
            // The big lit P on the corner, and the name over the elevator.
            Shapes.RoundedBox(parent, g.World(9.9f, g.Top + 0.6f, -0.45f), V(2.4f, 5.2f, 0.5f), Shapes.Mat(Shapes.Hex(accent), 0.5f), "P sign", false, 0.2f);
            Shapes.RoundedBox(parent, g.World(9.9f, g.Top + 0.6f, -0.62f), V(2.1f, 4.9f, 0.3f), Shapes.Glow(Shapes.Hex(accent)), "P sign face", false, 0.15f);
            Jet.Letters(parent, g.World(9.9f, g.Top + 1.0f, -0.8f), 180, "P", "#FFFFFF", 2.4f, 3.4f);
            Sign(g.World(22, g.Top + H + 0.6f, 0.6f), 180, g.Name.ToUpperInvariant(), accent, 11f, 1.5f, parent);
            Sign(g.World(22, H + 0.42f, 0.12f), 180, "ELEVATOR", "#2A2E36", 2.6f, 0.5f, parent);
            foreach (var gate in ParkingGarage.Gates)
                Sign(g.World((gate.x + gate.y) / 2, H + 0.45f, -0.65f), 180, "PARKING  ·  " + g.Bays + " SPACES", "#2A2E36", 5.4f, 0.8f, parent);
            for (int l = 0; l < g.Levels; l++)
            {
                string name = g.LevelName(l).ToUpperInvariant();
                Sign(g.World(19.15f, l * H + 1.9f, 0.4f), 0, name, LevelTint(l), 2.3f, 0.7f, parent);
                Sign(g.World(24.85f, l * H + 1.9f, 0.4f), 0, name, LevelTint(l), 2.3f, 0.7f, parent);
                // At the ends of the lanes, so you see which level you've reached as you come off a ramp.
                if (l < g.Levels - 1) Sign(g.World(4.5f, l * H + 2.9f, ParkingGarage.D - 0.35f), 180, "UP TO " + g.LevelName(l + 1).ToUpperInvariant(), LevelTint(l + 1), 4.4f, 0.7f, parent);
                if (l > 0) Sign(g.World(ParkingGarage.W - 4.5f, l * H + (l == g.Levels - 1 ? 1.75f : 2.9f), ParkingGarage.D - 0.35f), 180, "DOWN TO " + (l == 1 ? "STREET" : g.LevelName(l - 1).ToUpperInvariant()), LevelTint(l - 1), 4.4f, 0.7f, parent);
            }
        }
    }

    /// The moving parts of a garage: the elevator cab and its doors, the gate arms, the light that
    /// follows you under the decks, and the other cars parked near you.
    public class GarageView : MonoBehaviour
    {
        /// Where you are, feet or wheels, height included (set by Life every frame).
        public static Vector3 Viewer;
        static readonly List<GarageView> views = new List<GarageView>();
        public static GarageView Of(ParkingGarage g) => views.Find(v => v != null && v.G == g);

        public ParkingGarage G { get; private set; }
        public float CabY { get; private set; }        // the cab floor's height
        public int CabGoal = 0;                        // the level it's going to
        public bool HoldDoors;                         // shut while it carries you
        public bool CabHere(int level) => Mathf.Abs(CabY - level * ParkingGarage.H) < 0.02f;
        public float DoorsOpen(int level) => open[level];

        Transform cab;
        Transform[] left, right;
        float[] open;
        readonly List<(Transform arm, float sign)> arms = new List<(Transform, float)>();
        float armUp, cabSpeed;
        Light lamp;
        readonly Dictionary<int, GameObject> cars = new Dictionary<int, GameObject>();

        static readonly string[] Kits = { "bl-wagon", "bl-suv", "bl-hatch", "bl-luxe", "bl-sprint", "bl-hauler", "bl-suv", "bl-v8", "bl-hatch", "bl-trail", "bl-comet", "bl-wagon" };
        static readonly string[] Paints = { "#C9CDD3", "#1E1E24", "#E8E4DC", "#7A1F24", "#2F4F6F", "#5B6470", "#F1F1EE", "#3A5A45", "#B8A88E", "#24488F", "#8A8F98", "#D9443A" };

        public void Set(ParkingGarage g)
        {
            G = g;
            views.RemoveAll(v => v == null);
            views.Add(this);
            var shaft = ParkingGarage.Shaft;
            float w = shaft.width - 0.5f, d = shaft.height - 0.5f;
            var glass = new Material(Shapes.Mat(Shapes.Hex("#CFE6F2"), 0.95f)) { color = new Color(0.81f, 0.9f, 0.95f, 0.16f) };
            if (glass.HasProperty("_Surface"))
            {
                glass.SetFloat("_Surface", 1); glass.SetOverrideTag("RenderType", "Transparent"); glass.renderQueue = 3000;
                glass.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha); glass.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                glass.SetInt("_ZWrite", 0); glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            }
            var steel = Shapes.Mat(Shapes.Hex("#B9C0CA"), 0.7f);
            var dark = Shapes.Mat(Shapes.Hex("#2A2E36"), 0.5f);

            // The shaft's glass: the street side and both flanks, all the way up.
            float top = g.Top + ParkingGarage.H - 0.6f;
            Pane(g.World(shaft.center.x, top / 2, shaft.yMin), new Vector3(shaft.width, top, 0.03f));
            Pane(g.World(shaft.xMin, top / 2, shaft.center.y), new Vector3(0.03f, top, shaft.height));
            Pane(g.World(shaft.xMax, top / 2, shaft.center.y), new Vector3(0.03f, top, shaft.height));
            void Pane(Vector3 at, Vector3 size)
            {
                var p = Shapes.Box(transform, at, size, glass, "Shaft glass");
                p.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            cab = new GameObject("Elevator cab").transform;
            cab.SetParent(transform, false);
            cab.position = g.LiftCab;
            Shapes.Box(cab, new Vector3(0, -0.06f, 0), new Vector3(w, 0.12f, d), dark, "Floor");
            Shapes.Box(cab, new Vector3(0, 2.62f, 0), new Vector3(w, 0.12f, d), steel, "Roof");
            Shapes.Box(cab, new Vector3(0, 2.54f, 0), new Vector3(w * 0.7f, 0.03f, d * 0.7f), Shapes.Glow(Shapes.Hex("#FFF6E2")), "Cab light");
            foreach (var x in new[] { -w / 2 + 0.05f, w / 2 - 0.05f })
            {
                foreach (var z in new[] { -d / 2 + 0.05f, d / 2 - 0.05f }) Shapes.Box(cab, new Vector3(x, 1.28f, z), new Vector3(0.08f, 2.6f, 0.08f), steel, "Post");
                Shapes.Box(cab, new Vector3(x, 1.0f, 0), new Vector3(0.05f, 0.06f, d - 0.1f), steel, "Handrail");
            }
            Shapes.Box(cab, new Vector3(0, 1.0f, -d / 2 + 0.05f), new Vector3(w - 0.1f, 0.06f, 0.05f), steel, "Handrail");

            int n = g.Levels;
            left = new Transform[n]; right = new Transform[n]; open = new float[n];
            for (int l = 0; l < n; l++)
            {
                left[l] = Shapes.Box(transform, g.World(21.36f, l * ParkingGarage.H + 1.24f, shaft.yMax - 0.04f), new Vector3(0.86f, 2.46f, 0.06f), steel, "Elevator door").transform;
                right[l] = Shapes.Box(transform, g.World(22.64f, l * ParkingGarage.H + 1.24f, shaft.yMax - 0.04f), new Vector3(0.86f, 2.46f, 0.06f), steel, "Elevator door").transform;
            }

            // Two short striped arms at each gate, one from each side.
            var white = Shapes.Mat(Shapes.Hex("#F4F4F0"), 0.4f);
            var red = Shapes.Mat(Shapes.Hex("#D8362B"), 0.4f);
            foreach (var gate in ParkingGarage.Gates)
                foreach (var s in new[] { 1f, -1f })
                {
                    var at = g.World(s > 0 ? gate.x - 0.35f : gate.y + 0.35f, 0, -0.75f);
                    Shapes.RoundedBox(transform, at + Vector3.up * 0.55f, new Vector3(0.36f, 1.1f, 0.36f), Shapes.Mat(Shapes.Hex("#F6C531"), 0.4f), "Gate box", false, 0.06f);
                    var arm = new GameObject("Gate arm").transform;
                    arm.SetParent(transform, false);
                    arm.position = at + Vector3.up * 0.98f + Vector3.back * 0.22f;
                    for (int i = 0; i < 6; i++) Shapes.Box(arm, new Vector3(s * (0.35f + i * 0.58f), 0, 0), new Vector3(0.58f, 0.1f, 0.05f), i % 2 == 0 ? red : white, "Arm");
                    arms.Add((arm, s));
                }

            lamp = new GameObject("Garage light").AddComponent<Light>();
            lamp.transform.SetParent(transform, false);
            lamp.type = LightType.Point; lamp.range = 15; lamp.intensity = 1.5f; lamp.color = Shapes.Hex("#FFF1DA"); lamp.shadows = LightShadows.None;
            lamp.enabled = false;
        }

        void Update()
        {
            using var part = FrameParts.In("garages");
            if (G == null) return;
            float dt = Time.deltaTime;
            var v = Viewer;
            bool inside = ParkingGarage.At(v) == G;
            int level = inside ? G.LevelAt(v.y) : 0;
            var q = new Vector2(Mathf.Clamp(v.x, G.Foot.xMin, G.Foot.xMax), Mathf.Clamp(v.z, G.Foot.yMin, G.Foot.yMax));
            float away = (q - new Vector2(v.x, v.z)).magnitude;

            // The elevator comes to your level when you walk up to it.
            float toLift = new Vector2(v.x - G.LiftStand.x, v.z - G.LiftStand.z).magnitude;
            bool waiting = ParkingGarage.OnFoot || (!inside && away < 6);
            if (!HoldDoors && waiting && toLift < 9) CabGoal = level;
            float goal = CabGoal * ParkingGarage.H, left0 = goal - CabY;
            float want = Mathf.Min(HoldDoors ? 3.6f : 9f, Mathf.Sqrt(2 * 3f * Mathf.Abs(left0)) + 0.15f);
            cabSpeed = Mathf.MoveTowards(cabSpeed, Mathf.Abs(left0) < 0.001f ? 0 : want, dt * (want < cabSpeed ? 30 : 5));
            CabY = Mathf.MoveTowards(CabY, goal, cabSpeed * dt);
            cab.position = G.LiftCab + Vector3.up * CabY;
            for (int l = 0; l < open.Length; l++)
            {
                bool want1 = !HoldDoors && CabHere(l) && l == level && waiting && toLift < 4.5f;
                float o = Mathf.MoveTowards(open[l], want1 ? 1 : 0, dt * 2.4f);
                if (Mathf.Approximately(o, open[l])) continue;
                open[l] = o;
                float e = Mathf.SmoothStep(0, 1, o) * 0.62f;
                var p = left[l].position; p.x = G.Foot.xMin + 21.57f - e; left[l].position = p;
                p = right[l].position; p.x = G.Foot.xMin + 22.43f + e; right[l].position = p;
            }

            // Gate arms lift as you come up to them.
            bool near = level == 0 && (v.z - G.Foot.yMin) < 13 && away < 16;
            float up = Mathf.MoveTowards(armUp, near ? 1 : 0, dt * 2.2f);
            if (!Mathf.Approximately(up, armUp) || armUp == 0)
            {
                armUp = up;
                float a = Mathf.SmoothStep(0, 1, armUp) * 84;
                foreach (var (arm, s) in arms) arm.localRotation = Quaternion.Euler(0, 0, s * a);
            }

            lamp.enabled = inside && level < G.Levels - 1;
            if (lamp.enabled) lamp.transform.position = new Vector3(v.x, Mathf.Floor(v.y / ParkingGarage.H + 0.2f) * ParkingGarage.H + 3.2f, v.z);

            Visitors(level, away);
        }

        /// The other cars: made one a frame the first time you come near, and only shown on your level
        /// and the ones right above and below it.
        void Visitors(int level, float away)
        {
            bool made = false;
            for (int bay = 0; bay < G.Bays; bay++)
            {
                if (!G.Visitor(bay)) continue;
                int l = bay / ParkingGarage.PerLevel;
                bool show = away < 70 && Mathf.Abs(l - level) <= 1;
                if (!cars.TryGetValue(bay, out var car))
                {
                    if (!show || made) continue;
                    made = true;
                    car = cars[bay] = Make(bay, l);
                }
                if (car != null && car.activeSelf != show) car.SetActive(show);
            }
        }

        /// Somebody else's car, parked: always the same one for the same seed.
        public static GameObject StandIn(Transform parent, int h, int n, Vector3 at, float yaw)
        {
            string kit = Kits[h % Kits.Length]; var spec = new Car.Model { Brand = "", Name = kit, Kit = kit, Paint = Paints[(h / 3 + n) % Paints.Length] };
            var c = Car.Spawn(parent, spec, at + new Vector3(((h % 7) - 3) * 0.04f, 0.01f, ((h % 5) - 2) * 0.06f), yaw + (h % 5 == 0 ? 180 : 0) + ((h % 9) - 4) * 0.4f, kit, kit == "bl-hauler" ? 2.2f : 2.05f);
            c.Running = false; c.Stop(); c.SetLights(false); c.enabled = false; Car.All.Remove(c);
            foreach (var r in c.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return c.gameObject;
        }

        GameObject Make(int bay, int level)
        {
            int h = bay * 31 + G.Id * 7;
            string kit = Kits[h % Kits.Length];
            var spec = new Car.Model { Brand = "", Name = kit, Kit = kit, Paint = Paints[(h / 3 + bay) % Paints.Length] };
            bool backed = h % 5 == 0;
            var at = G.BaySpot(bay) + new Vector3(((h % 7) - 3) * 0.04f, level == 0 ? 0.034f : 0.01f, ((h % 5) - 2) * 0.06f);
            var c = Car.Spawn(transform, spec, at, G.BayYaw(bay) + (backed ? 180 : 0) + ((h % 9) - 4) * 0.4f, kit, kit == "bl-hauler" ? 2.2f : 2.05f);
            c.Running = false; c.Stop(); c.SetLights(false);
            c.enabled = false;
            Car.All.Remove(c);
            if (level < G.Levels - 1) foreach (var r in c.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return c.gameObject;
        }
    }
}
