using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Palm Shores, the beach city on the south coast. Palm Freeway comes down from Loop 1,
    /// the Coast Highway runs along the cliffs from Silver Bay (over the river mouth and through
    /// two rock tunnels). Districts: Cliffside mansions (west), Surf Town, the Boardwalk and
    /// Sunset Pier, Main Beach, the Strip (neon bars) and the Harbor (east).
    public partial class Town
    {
        public const float PalmN = -470, SunsetZ = -540, ShoreZ = -640, CoastZ = -560, CoastX = 1250;
        public const float SandEdge = -694, OceanY = RiverY, PierX = 320, PierEnd = -860, PierHalf = 6;
        public const float FreewayX = 300, CliffEast = -100, HarborWest = 590, PalmWest = -490;
        public static readonly float[] PalmAves = { -460, -100, 60, 200, 320, 440, 580, 720 };
        static readonly string[] PalmAveNames = { "Bluff Road", "Surfside Avenue", "Kelp Street", "Pacific Avenue", "Pier Way", "Neon Avenue", "Marina Avenue", "Harbor Avenue" };
        public Rect PalmArea => Rect.MinMaxRect(-470, SandEdge, 740, LoopS - 14);

        static readonly Material Stucco = Shapes.Mat(Shapes.Hex("#F4F1EA"), 0.25f);
        static readonly Material SeaGlass = Shapes.Mat(Shapes.Hex("#5FA9C9"), 0.92f);
        static readonly Material PoolWater = Shapes.Mat(Shapes.Hex("#47C6E0"), 0.95f);
        static readonly Material SandMat = Shapes.Mat(Shapes.Hex("#E9D6A8"), 0.05f);
        static readonly Material WetSand = Shapes.Mat(Shapes.Hex("#CDB580"), 0.25f);
        static readonly Material Rock = Shapes.Mat(Shapes.Hex("#8E8478"), 0.08f);
        static readonly Material RockDark = Shapes.Mat(Shapes.Hex("#6F675E"), 0.08f);
        static readonly Material Plank = Shapes.Mat(Shapes.Hex("#A8835A"), 0.15f);
        static readonly Material PalmTrunk = Shapes.Mat(Shapes.Hex("#8A6A48"), 0.1f);
        static readonly Material PalmLeaf = Shapes.Mat(Shapes.Hex("#3F9B4E"), 0.2f);

        Transform wheel;

        void PalmShoresRoads()
        {
            Roads.Add(new Road { Name = "Palm Freeway", Horizontal = false, At = FreewayX, From = PalmN, To = LoopS, Width = 16, Highway = true });
            Roads.Add(new Road { Name = "Palm Avenue", Horizontal = true, At = PalmN, From = PalmAves[0], To = PalmAves[PalmAves.Length - 1], Width = 10, City = true });
            Roads.Add(new Road { Name = "Sunset Boulevard", Horizontal = true, At = SunsetZ, From = PalmAves[0], To = PalmAves[PalmAves.Length - 1], Width = 10, City = true });
            Roads.Add(new Road { Name = "Shore Boulevard", Horizontal = true, At = ShoreZ, From = PalmAves[0], To = PalmAves[PalmAves.Length - 1], Width = 9, City = true });
            for (int i = 0; i < PalmAves.Length; i++)
                Roads.Add(new Road { Name = PalmAveNames[i], Horizontal = false, At = PalmAves[i], From = ShoreZ, To = PalmN, Width = 8, City = true });
            // The Coast Highway: east along the cliffs, over the river mouth, then north up to the Bay Loop.
            Roads.Add(new Road { Name = "Coast Highway", Horizontal = true, At = CoastZ, From = PalmAves[PalmAves.Length - 1], To = CoastX, Width = 9, City = true });
            Roads.Add(new Road { Name = "Coast Highway", Horizontal = false, At = CoastX, From = CoastZ, To = BayS, Width = 9, City = true });
        }

        float PalmHalf(float at, bool horizontal)
        {
            var r = Roads.Find(o => o.Horizontal == horizontal && Mathf.Abs(o.At - at) < 0.2f && (horizontal ? o.From < 700 && o.To > -500 && o.At < LoopS - 20 : o.To <= PalmN + 0.5f && o.From < PalmN));
            return r != null ? r.Width / 2 : 4.5f;
        }

        void PalmShores()
        {
            Ocean();
            Beach();
            CoastCliffs();
            Pier();
            Harbor();
            BeachFun();

            var xs = PalmAves;
            var zs = new[] { ShoreZ, SunsetZ, PalmN };
            int k = 0;
            for (int col = 0; col + 1 < xs.Length; col++)
                for (int row = 0; row + 1 < zs.Length; row++)
                {
                    float hw0 = PalmHalf(xs[col], false), hw1 = PalmHalf(xs[col + 1], false);
                    float hz0 = PalmHalf(zs[row], true), hz1 = PalmHalf(zs[row + 1], true);
                    var inner = Rect.MinMaxRect(xs[col] + hw0 + Sidewalk + 0.4f, zs[row] + hz0 + Sidewalk + 0.4f, xs[col + 1] - hw1 - Sidewalk - 0.4f, zs[row + 1] - hz1 - Sidewalk - 0.4f);
                    float wx0 = xs[col] + hw0 + 0.8f, wx1 = xs[col + 1] - hw1 - 0.8f, wz0 = zs[row] + hz0 + 0.8f, wz1 = zs[row + 1] - hz1 - 0.8f;
                    if (col > 0) ExtraWalks.Add(new List<Vector3> { V(wx0, 0, wz1), V(wx1, 0, wz1), V(wx1, 0, wz0), V(wx0, 0, wz0) });
                    PalmBlock(inner, k++, col, row);
                }
            // Strollers along the boardwalk.
            ExtraWalks.Add(new List<Vector3> { V(CliffEast + 4, 0, -648), V(HarborWest - 6, 0, -648), V(HarborWest - 6, 0, -652.5f), V(CliffEast + 4, 0, -652.5f) });
            ExtraWalks.Add(new List<Vector3> { V(150, 0, -648.5f), V(PierX - 2, 0, -648.5f), V(PierX - 2, 0, PierEnd + 30), V(PierX + 2, 0, PierEnd + 30), V(PierX + 2, 0, -648.5f), V(500, 0, -648.5f) });
            PalmDressing();
            PalmBizSites();
        }

        public static string PalmKind(int col, int row)
        {
            if (col == 0) return "cliff";
            if (col <= 2) return row == 0 ? "surf" : "bungalow";
            if (col == 3) return row == 0 ? "boardwalk" : "resort";
            if (col == 4 || col == 5) return "strip";
            return row == 0 ? "harbor" : "strip";
        }

        // ---------- Water, sand and cliffs ----------

        void Ocean()
        {
            var water = Shapes.Mat(Shapes.Hex("#2F8FC2"), 0.92f);
            var deep = Shapes.Mat(Shapes.Hex("#1F5F84"), 0.2f);
            var sea = Rect.MinMaxRect(World.xMin - 300, SandEdge - 900, World.xMax + 300, SandEdge + 4);
            Look.Ground(root, sea, OceanY, water, "Ocean");
            Look.Ground(root, sea, OceanY - 3, deep, "Sea bed");
            Map.Add((Rect.MinMaxRect(World.xMin, World.yMin, World.xMax, SandEdge), MapWater, 4));
            // Foam where the waves break.
            var foam = Shapes.Mat(new Color(1, 1, 1, 0.75f), 0.3f);
            Shapes.Box(root, V((CliffEast + RiverW) / 2, OceanY + 0.03f, SandEdge - 3), V(RiverW - CliffEast, 0.02f, 1.4f), foam, "Surf foam");
            Shapes.Box(root, V((CliffEast + RiverW) / 2, OceanY + 0.03f, SandEdge - 11), V(RiverW - CliffEast, 0.02f, 0.6f), foam, "Surf foam");
            // You can't walk or drive into the sea (the pier and the docks are the way out).
            // Main Beach is open for swimming out to the buoy line (Town.SwimOut); cars stay out.
            // The end of Sunset Pier is open to walk around (rides, fishing).
            float ew = PierEndHalf + 0.3f;
            Solids.Add(Rect.MinMaxRect(World.xMin - 300, SandEdge - 900, SwimArea.xMin, SandEdge + 0.5f));
            Solids.Add(Rect.MinMaxRect(SwimArea.xMin, SandEdge - 900, PierX - ew, SwimOut));
            Solids.Add(Rect.MinMaxRect(PierX - ew, PierEnd, PierX - PierHalf - 0.2f, SwimOut));
            Solids.Add(Rect.MinMaxRect(PierX + PierHalf + 0.2f, PierEnd, PierX + ew, SwimOut));
            Solids.Add(Rect.MinMaxRect(PierX + ew, SandEdge - 900, HarborWest, SwimOut));
            Solids.Add(Rect.MinMaxRect(PierX - ew, SandEdge - 900, PierX + ew, PierEnd - PierEndDepth - 0.3f));
            CarOnly.Add(SwimArea);
            // The harbor water, with the marina dock (the first one) open to walk out on.
            Solids.Add(Rect.MinMaxRect(HarborWest, SandEdge - 900, MarinaDockX - 1.5f, -680));
            Solids.Add(Rect.MinMaxRect(MarinaDockX + 1.5f, SandEdge - 900, World.xMax + 300, -680));
            Solids.Add(Rect.MinMaxRect(MarinaDockX - 1.5f, SandEdge - 900, MarinaDockX + 1.5f, MarinaDockEnd));
        }

        void Beach()
        {
            // Lawn on the cliff tops in the west, sand from Surfside Avenue to the river.
            Look.Ground(root, Rect.MinMaxRect(Mtn.East, SandEdge + 2, CliffEast - 4, ShoreZ), -0.012f, Look.Lawn(0.35f), "Cliff lawn");
            Look.Ground(root, Rect.MinMaxRect(CliffEast - 4, SandEdge - 1, HarborWest, -646.2f), 0.004f, SandMat, "Main Beach");
            // The sand runs down under the water.
            var slope = Shapes.Box(root, V((CliffEast + HarborWest) / 2 - 2, OceanY / 2 - 0.25f, SandEdge - 8), V(HarborWest - CliffEast + 4, 0.3f, 17), WetSand, "Beach slope");
            slope.transform.localRotation = Quaternion.Euler(-Mathf.Atan2(-OceanY + 0.6f, 17) * Mathf.Rad2Deg, 0, 0);
            Map.Add((Rect.MinMaxRect(CliffEast - 4, SandEdge, HarborWest, -646), Shapes.Hex("#E9D6A8"), 2));
            // The Boardwalk.
            var planks = Look.Wood("#B08B5E", 0.6f);
            Look.Ground(root, Rect.MinMaxRect(CliffEast, -654.5f, HarborWest - 2, -646.2f), 0.03f, planks, "The Boardwalk");
            Map.Add((Rect.MinMaxRect(CliffEast, -654.5f, HarborWest - 2, -646.2f), Shapes.Hex("#B08B5E"), 3));
            for (float x = CliffEast + 6; x < HarborWest - 6; x += 16)
            {
                if (Mathf.Abs(x - PierX) < 10) continue;
                Shapes.Box(root, V(x, 0.45f, -654.3f), V(0.18f, 0.9f, 0.18f), Plank, "Rail post");
                Lamp(V(x + 8, 0, -647.2f));
            }
            Shapes.Box(root, V((CliffEast + PierX - 8) / 2, 0.9f, -654.3f), V(PierX - 8 - CliffEast, 0.1f, 0.12f), Plank, "Boardwalk rail");
            Shapes.Box(root, V((PierX + 8 + HarborWest - 4) / 2, 0.9f, -654.3f), V(HarborWest - 4 - PierX - 8, 0.1f, 0.12f), Plank, "Boardwalk rail");
            // Beach life: lifeguard towers, umbrellas and towels, volleyball, fire pits, palms.
            var rng = new System.Random(77);
            string[] umb = { "#FF6B6B", "#FFD166", "#3DDC97", "#4F7CC7", "#E86A9A", "#F2A23A" };
            for (float x = CliffEast + 14; x < HarborWest - 10; x += 9 + (float)rng.NextDouble() * 8)
            {
                if (Mathf.Abs(x - PierX) < 12) continue;
                float z = -664 - (float)rng.NextDouble() * 18;
                var c = umb[rng.Next(umb.Length)];
                Shapes.Cylinder(root, V(x, 1.2f, z), V(0.07f, 1.2f, 0.07f), Pole, "Umbrella pole");
                var top = Shapes.Ball(root, V(x, 2.35f, z), 1, Shapes.Mat(Shapes.Hex(c), 0.3f), "Umbrella");
                top.transform.localScale = V(2.6f, 0.55f, 2.6f);
                Shapes.Box(root, V(x + 1.1f, 0.02f, z - 0.6f), V(0.9f, 0.02f, 1.9f), Shapes.Mat(Shapes.Hex(umb[rng.Next(umb.Length)]), 0.2f), "Towel");
            }
            foreach (var x in new[] { 40f, 210f, 470f })
                LifeguardTower(V(x, 0, -668));
            foreach (var x in new[] { 110f, 160f })
            {
                // Volleyball net.
                Shapes.Cylinder(root, V(x - 4.5f, 1.2f, -676), V(0.08f, 1.2f, 0.08f), Pole, "Net pole");
                Shapes.Cylinder(root, V(x + 4.5f, 1.2f, -676), V(0.08f, 1.2f, 0.08f), Pole, "Net pole");
                Shapes.Box(root, V(x, 2.1f, -676), V(9, 0.9f, 0.03f), Shapes.Mat(new Color(1, 1, 1, 0.55f), 0.1f), "Net");
            }
            foreach (var x in new[] { 260f, 390f, 520f })
            {
                // Fire pit ring with logs (bonfires at night come with the next build).
                for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; Shapes.Ball(root, V(x + Mathf.Cos(a) * 1.1f, 0.15f, -682 + Mathf.Sin(a) * 1.1f), 0.45f, RockDark, "Pit stone"); }
                Shapes.Box(root, V(x, 0.15f, -682), V(1.1f, 0.18f, 0.2f), PalmTrunk, "Log").transform.localRotation = Quaternion.Euler(0, 40, 0);
            }
            for (float x = CliffEast + 8; x < HarborWest; x += 22) Palm(V(x, 0, -657.5f), 7 + (x * 13 % 5));
        }

        void LifeguardTower(Vector3 at)
        {
            var g = new GameObject("Lifeguard tower").transform; g.SetParent(root, false);
            var red = Shapes.Mat(Shapes.Hex("#E2463F"), 0.3f);
            foreach (var dx in new[] { -1.1f, 1.1f }) foreach (var dz in new[] { -1.1f, 1.1f }) Shapes.Box(g, at + V(dx, 1.2f, dz), V(0.16f, 2.4f, 0.16f), Stucco, "Leg");
            Shapes.Box(g, at + V(0, 2.5f, 0), V(2.8f, 0.2f, 2.8f), Plank, "Platform");
            Shapes.Box(g, at + V(0, 3.6f, 0.2f), V(2.4f, 2.0f, 2.0f), Stucco, "Hut");
            Shapes.Box(g, at + V(0, 4.75f, 0.2f), V(2.8f, 0.3f, 2.5f), red, "Roof");
            Shapes.Box(g, at + V(0, 3.9f, -0.82f), V(2.0f, 0.5f, 0.05f), red, "Stripe");
            Shapes.Box(g, at + V(0, 1.2f, -2.2f), V(1.0f, 0.12f, 2.6f), Plank, "Ramp").transform.localRotation = Quaternion.Euler(-40, 0, 0);
            Solids.Add(new Rect(at.x - 1.5f, at.z - 1.5f, 3, 3));
        }

        void Palm(Vector3 at, float h)
        {
            var g = new GameObject("Palm").transform; g.SetParent(root, false);
            g.position = at;
            float lean = (at.x * 7 % 9) - 4;
            var trunk = new GameObject("Trunk").transform; trunk.SetParent(g, false);
            trunk.localRotation = Quaternion.Euler(lean, at.x * 3 % 360, 0);
            for (int i = 0; i < 6; i++) Shapes.Cylinder(trunk, V(0, h / 12 + i * h / 6, 0), V(0.32f - i * 0.025f, h / 12, 0.32f - i * 0.025f), PalmTrunk, "Trunk ring");
            for (int i = 0; i < 7; i++)
            {
                var leaf = Shapes.Box(trunk, V(0, h, 0), V(0.5f, 0.06f, 3.4f), PalmLeaf, "Frond");
                leaf.transform.localRotation = Quaternion.Euler(28 + (i % 2) * 10, i * 360f / 7, 0);
                leaf.transform.localPosition = V(0, h, 0) + leaf.transform.localRotation * V(0, 0, 1.5f);
            }
            Shapes.Ball(trunk, V(0, h, 0), 0.6f, PalmTrunk, "Coconuts");
            Solids.Add(new Rect(at.x - 0.3f, at.z - 0.3f, 0.6f, 0.6f));
        }

        void Lamp(Vector3 at)
        {
            Shapes.Cylinder(root, at + V(0, 2, 0), V(0.08f, 2, 0.08f), Pole, "Boardwalk lamp");
            Shapes.Ball(root, at + V(0, 4.1f, 0), 0.4f, Shapes.Glow(Shapes.Hex("#FFE7B0")), "Lamp globe");
        }

        /// Rocky headlands along the Coast Highway east of the river, and the two rock tunnels.
        void CoastCliffs()
        {
            // Lawn between the Bay Loop and the cliffs, then rock and sand down to the water.
            Look.Ground(root, Rect.MinMaxRect(RiverE, SandEdge - 1, World.xMax, CoastZ - 6), 0.0f, Shapes.Mat(Shapes.Hex("#B9A88A"), 0.05f), "Coast rock shelf");
            var rng = new System.Random(5);
            for (float x = RiverE + 14; x < World.xMax - 4; x += 11 + (float)rng.NextDouble() * 9)
            {
                float h = 6 + (float)rng.NextDouble() * 16, w = 9 + (float)rng.NextDouble() * 9;
                float z = -630 - (float)rng.NextDouble() * 40;
                var b = Shapes.Ball(root, V(x, h * 0.3f, z), 1, rng.NextDouble() < 0.5 ? Rock : RockDark, "Headland");
                b.transform.localScale = V(w, h, 12 + (float)rng.NextDouble() * 14);
                Solids.Add(new Rect(x - w * 0.4f, z - 5, w * 0.8f, 10));
            }
            // Two short rock tunnels the highway runs through.
            foreach (var tx in new[] { 980f, 1150f })
            {
                float half = 4.5f + Sidewalk, len = 16;
                foreach (int side in new[] { -1, 1 })
                {
                    float zz = CoastZ + side * (half + 2.5f);
                    Shapes.Box(root, V(tx, 3.6f, zz), V(len, 7.2f, 5), Rock, "Tunnel wall");
                    Solids.Add(new Rect(tx - len / 2, zz - 2.5f, len, 5));
                    var hill = Shapes.Ball(root, V(tx, 4, zz + side * 6), 1, RockDark, "Tunnel hill");
                    hill.transform.localScale = V(len + 22, 18, 22);
                }
                Shapes.Box(root, V(tx, 8.2f, CoastZ), V(len, 2.0f, half * 2 + 10), Rock, "Tunnel roof");
                var cap = Shapes.Ball(root, V(tx, 9.5f, CoastZ), 1, Rock, "Tunnel rock");
                cap.transform.localScale = V(len + 6, 7, half * 2 + 12);
                Shapes.Box(root, V(tx, 6.9f, CoastZ - half - 0.1f), V(len + 0.2f, 0.4f, 0.2f), Shapes.Mat(Shapes.Hex("#FFD166"), 0.3f), "Portal stripe");
                for (float x = tx - len / 2 + 2; x < tx + len / 2; x += 4) Shapes.Box(root, V(x, 6.9f, CoastZ), V(0.5f, 0.1f, 0.5f), Shapes.Glow(Shapes.Hex("#FFE7B0")), "Tunnel light");
            }
            // The coast bridge over the river mouth.
            var g = new GameObject("Coast bridge").transform;
            g.SetParent(root, false);
            Deck(CoastZ, 4.5f + Sidewalk, g);
            for (float x = RiverW + 20; x < RiverE - 10; x += 30)
                Shapes.Box(g, V(x, RiverY - 0.4f, CoastZ), V(3, 2.4f, 12), BridgeConcrete, "Pier");
            var arch = Shapes.Mat(Shapes.Hex("#E8E2D6"), 0.3f);
            foreach (int side in new[] { -1, 1 })
                for (int i = 0; i < 24; i++)
                {
                    float t0 = i / 24f, t1 = (i + 1) / 24f;
                    float x0 = Mathf.Lerp(RiverW, RiverE, t0), x1 = Mathf.Lerp(RiverW, RiverE, t1);
                    float y0 = 9 * 4 * t0 * (1 - t0), y1 = 9 * 4 * t1 * (1 - t1);
                    Seg(g, V(x0, y0, CoastZ + side * 7.2f), V(x1, y1, CoastZ + side * 7.2f), 0.6f, arch, "Arch");
                    if (i % 3 == 0 && i > 0) Seg(g, V(x0, 0.3f, CoastZ + side * 7.2f), V(x0, y0, CoastZ + side * 7.2f), 0.12f, Pole, "Hanger");
                }
            Map.Add((Rect.MinMaxRect(RiverW, CoastZ - 6, RiverE, CoastZ + 6), Shapes.Hex("#E8E2D6"), 3));
            // Ocean-view pull-outs.
            foreach (var x in new[] { 1060f, 1210f })
            {
                Look.Ground(root, new Rect(x - 12, CoastZ - 15, 24, 9), 0.02f, Look.Asphalt(), "Pull-out");
                Sign(V(x, 2.6f, CoastZ - 8), 180, "SCENIC VIEW", "#2F6E4F", 3.2f, 0.9f);
            }
        }

        void Pier()
        {
            var g = new GameObject("Sunset Pier").transform; g.SetParent(root, false);
            var deck = Look.Wood("#9C7A52", 0.5f);
            Look.Ground(g, Rect.MinMaxRect(PierX - PierHalf, PierEnd, PierX + PierHalf, -654), 0.06f, deck, "Pier deck");
            Look.Ground(g, Rect.MinMaxRect(PierX - 24, PierEnd - 40, PierX + 24, PierEnd), 0.06f, deck, "Pier end deck");
            Map.Add((Rect.MinMaxRect(PierX - PierHalf, PierEnd, PierX + PierHalf, -654), Shapes.Hex("#9C7A52"), 4));
            Map.Add((Rect.MinMaxRect(PierX - 24, PierEnd - 40, PierX + 24, PierEnd), Shapes.Hex("#9C7A52"), 4));
            Shapes.Box(g, V(PierX, -0.3f, (PierEnd - 654) / 2), V(PierHalf * 2, 0.6f, -654 - PierEnd), Plank, "Pier beam");
            Shapes.Box(g, V(PierX, -0.3f, PierEnd - 20), V(48, 0.6f, 40), Plank, "Pier end beam");
            for (float z = -660; z > PierEnd - 40; z -= 8)
                foreach (var dx in z < PierEnd ? new[] { -22f, -8f, 8f, 22f } : new[] { -PierHalf + 0.5f, PierHalf - 0.5f })
                    Shapes.Cylinder(g, V(PierX + dx, OceanY - 1, z), V(0.35f, 1.6f, 0.35f), Plank, "Piling");
            foreach (int side in new[] { -1, 1 })
            {
                float x = PierX + side * (PierHalf - 0.2f);
                Shapes.Box(g, V(x, 1.0f, (PierEnd - 654) / 2), V(0.12f, 0.1f, -654 - PierEnd), Stucco, "Pier rail");
                for (float z = -656; z > PierEnd; z -= 4) Shapes.Box(g, V(x, 0.5f, z), V(0.1f, 1.0f, 0.1f), Stucco, "Rail post");
                Solids.Add(Rect.MinMaxRect(x - 0.15f, PierEnd, x + 0.15f, SandEdge));
            }
            // Arch over the entrance.
            foreach (int side in new[] { -1, 1 }) Shapes.Box(g, V(PierX + side * (PierHalf + 0.4f), 3.5f, -652), V(0.8f, 7, 0.8f), Stucco, "Arch post");
            Shapes.Box(g, V(PierX, 7.4f, -652), V(PierHalf * 2 + 2.4f, 1.6f, 0.8f), Shapes.Mat(Shapes.Hex("#1F6FB2"), 0.4f), "Arch board");
            Sign(V(PierX, 7.4f, -652.5f), 180, "SUNSET PIER", "#1F6FB2", PierHalf * 2, 1.2f, g);
            // Booths along the pier.
            string[] booths = { "#E2463F", "#FFD166", "#3DDC97", "#4F7CC7", "#E86A9A" };
            for (int i = 0; i < 8; i++)
            {
                float z = -672 - i * 18, x = PierX + (i % 2 == 0 ? -PierHalf + 1.4f : PierHalf - 1.4f);
                Shapes.Box(g, V(x, 1.3f, z), V(2.2f, 2.6f, 3.4f), Stucco, "Booth");
                Shapes.Box(g, V(x, 2.75f, z), V(2.6f, 0.3f, 3.8f), Shapes.Mat(Shapes.Hex(booths[i % booths.Length]), 0.3f), "Booth awning");
                Solids.Add(new Rect(x - 1.1f, z - 1.7f, 2.2f, 3.4f));
            }
            // The Ferris wheel at the end of the pier.
            float wx = PierX + 12, wz = PierEnd - 22, r = 14;
            foreach (int side in new[] { -1, 1 })
            {
                Seg(g, V(wx - 6, 0, wz + side * 1.6f), V(wx, r + 2, wz + side * 1.6f), 0.5f, Stucco, "Wheel leg");
                Seg(g, V(wx + 6, 0, wz + side * 1.6f), V(wx, r + 2, wz + side * 1.6f), 0.5f, Stucco, "Wheel leg");
            }
            Solids.Add(new Rect(wx - 7, wz - 2.5f, 14, 5));
            wheel = new GameObject("Ferris wheel").transform;
            wheel.SetParent(g, false);
            wheel.position = V(wx, r + 2, wz);
            var rim = Shapes.Mat(Shapes.Hex("#F4F1EA"), 0.4f);
            int spokes = 16;
            for (int i = 0; i < spokes; i++)
            {
                float a0 = i * Mathf.PI * 2 / spokes, a1 = (i + 1) * Mathf.PI * 2 / spokes;
                var p0 = V(Mathf.Cos(a0) * r, Mathf.Sin(a0) * r, 0); var p1 = V(Mathf.Cos(a1) * r, Mathf.Sin(a1) * r, 0);
                foreach (var dz in new[] { -1.2f, 1.2f }) { SegLocal(wheel, p0 + V(0, 0, dz), p1 + V(0, 0, dz), 0.35f, rim); SegLocal(wheel, V(0, 0, dz), p0 + V(0, 0, dz), 0.12f, rim); }
                // Each gondola hangs from its pivot on the rim and stays level as the wheel turns.
                var hang = new GameObject("Gondola " + i).transform;
                hang.SetParent(wheel, false);
                hang.localPosition = p0;
                var gm = Shapes.Mat(Shapes.Hex(booths[i % booths.Length]), 0.4f);
                Shapes.Box(hang, V(0, -1.55f, 0), V(1.5f, 0.12f, 1.6f), gm, "Gondola floor").transform.localPosition = V(0, -1.55f, 0);
                Shapes.Box(hang, V(0, -1.2f, 0.75f), V(1.5f, 0.7f, 0.08f), gm, "Gondola side").transform.localPosition = V(0, -1.2f, 0.75f);
                Shapes.Box(hang, V(0, -1.2f, -0.75f), V(1.5f, 0.7f, 0.08f), gm, "Gondola side").transform.localPosition = V(0, -1.2f, -0.75f);
                Shapes.Box(hang, V(0, -0.05f, 0), V(1.6f, 0.12f, 1.7f), gm, "Gondola roof").transform.localPosition = V(0, -0.05f, 0);
                foreach (var dx in new[] { -0.7f, 0.7f }) Shapes.Box(hang, V(dx, -0.8f, 0), V(0.06f, 1.5f, 0.06f), Stucco, "Gondola post").transform.localPosition = V(dx, -0.8f, 0);
                Shapes.Box(hang, V(0, -1.3f, 0), V(1.2f, 0.25f, 0.5f), Stucco, "Gondola bench").transform.localPosition = V(0, -1.3f, 0);
                gondolas.Add(hang);
            }
            Shapes.Cylinder(wheel, V(0, 0, 0), V(0.8f, 1.6f, 0.8f), Pole, "Hub").transform.localRotation = Quaternion.Euler(90, 0, 0);
            for (int i = 0; i < spokes; i++)
            {
                float a = i * Mathf.PI * 2 / spokes;
                Shapes.Ball(wheel, V(Mathf.Cos(a) * (r + 0.3f), Mathf.Sin(a) * (r + 0.3f), -1.3f), 0.3f, Shapes.Glow(Shapes.Hex(booths[i % booths.Length])), "Bulb");
            }
            Coaster(g);
        }

        void SegLocal(Transform parent, Vector3 a, Vector3 b, float thick, Material m)
        {
            var go = Shapes.Box(parent, (a + b) / 2, V(thick, thick, (b - a).magnitude), m, "Rim");
            go.transform.localPosition = (a + b) / 2;
            go.transform.localRotation = Quaternion.LookRotation(b - a);
        }

        void Harbor()
        {
            // A quay, docks and boats at the east end of the beach.
            Look.Ground(root, Rect.MinMaxRect(HarborWest, -680, RiverW, -646.2f), 0.02f, Look.Concrete(0.3f), "Harbor quay");
            Shapes.Box(root, V((HarborWest + RiverW) / 2, OceanY / 2, -680.2f), V(RiverW - HarborWest, -OceanY + 0.2f, 0.6f), BridgeConcrete, "Quay wall");
            Map.Add((Rect.MinMaxRect(HarborWest, -680, RiverW, -646), MapLot, 3));
            var dock = Look.Wood("#8C6B48", 0.5f);
            var rng = new System.Random(31);
            string[] hulls = { "#F4F1EA", "#1F3A5F", "#C9452F", "#F4F1EA", "#2F6E4F" };
            for (float x = HarborWest + 14; x < RiverW - 8; x += 26)
            {
                Look.Ground(root, Rect.MinMaxRect(x - 1.5f, -760, x + 1.5f, -680), 0.05f, dock, "Dock");
                Shapes.Box(root, V(x, -0.3f, -720), V(3, 0.5f, 80), Plank, "Dock beam");
                foreach (var side in new[] { -1, 1 })
                    for (float z = -688; z > -756; z -= 14)
                    {
                        if (rng.NextDouble() < 0.3 || Mathf.Abs(x - MarinaDockX) < 1) continue;
                        float len = 8 + (float)rng.NextDouble() * 6;
                        var hullM = Shapes.Mat(Shapes.Hex(hulls[rng.Next(hulls.Length)]), 0.4f);
                        var bx = x + side * 5.5f;
                        Shapes.Box(root, V(bx, OceanY + 0.5f, z), V(3, 1.2f, len), hullM, "Hull");
                        Moored.Add(new Rect(bx - 2.2f, z - len / 2 - 0.8f, 4.4f, len + 1.6f));
                        Shapes.Box(root, V(bx, OceanY + 1.5f, z + 0.5f), V(2.2f, 1.0f, len * 0.45f), Stucco, "Cabin");
                        if (rng.NextDouble() < 0.5) Shapes.Cylinder(root, V(bx, OceanY + 6, z - 0.5f), V(0.08f, 5, 0.08f), Stucco, "Mast");
                    }
            }
            for (float x = HarborWest + 8; x < RiverW - 4; x += 12) Shapes.Cylinder(root, V(x, 0.35f, -679.5f), V(0.25f, 0.35f, 0.25f), Pole, "Bollard");
            Sign(V((HarborWest + RiverW) / 2, 3, -647.5f), 180, "PALM SHORES HARBOR", "#1F3A5F", 7, 1.1f);
        }

        // ---------- Blocks ----------

        void PalmBlock(Rect inner, int k, int col, int row)
        {
            string kind = PalmKind(col, row);
            var near = new GameObject("Palm block " + k);
            near.transform.SetParent(root, false);
            var far = new GameObject("Palm block far " + k);
            far.transform.SetParent(root, false);
            CityBlocks.Add(new CityBlock { Near = near, Far = far, Center = V(inner.center.x, 0, inner.center.y) });
            var paving = kind == "cliff" || kind == "bungalow" || kind == "surf" ? Look.Lawn(0.4f) : Look.Concrete(0.35f);
            Look.Ground(root, inner, 0.02f, paving, "Block paving");
            switch (kind)
            {
                case "cliff": Mansions(inner, k, near.transform, far.transform); break;
                case "surf":
                case "bungalow": Bungalows(inner, k, near.transform, far.transform, kind == "surf"); break;
                case "boardwalk": BoardwalkShops(inner, k, near.transform, far.transform); break;
                case "resort": Resort(inner, k, near.transform); break;
                case "harbor": HarborBlock(inner, k, near.transform, far.transform); break;
                default: StripBlock(inner, k, near.transform, far.transform, row == 0); break;
            }
        }

        /// White stucco and glass boxes with infinity pools: Malibu on the cliffs.
        void Mansion(Vector3 at, float yaw, int k, Transform near, Transform far)
        {
            var g = new GameObject("Mansion").transform; g.SetParent(near, false);
            g.position = at; g.rotation = Quaternion.Euler(0, yaw, 0);
            float w = 16 + k % 3 * 3, d = 12;
            Shapes.Box(g, V(0, 2, 0), V(w, 4, d), Stucco, "Lower floor");
            Shapes.Box(g, V(-w * 0.12f, 6, -1), V(w * 0.7f, 4, d * 0.8f), Stucco, "Upper floor");
            Shapes.Box(g, V(0, 2, -d / 2 - 0.05f), V(w * 0.8f, 3.2f, 0.1f), SeaGlass, "Glass wall");
            Shapes.Box(g, V(-w * 0.12f, 6, -d * 0.4f - 1.05f), V(w * 0.6f, 3.0f, 0.1f), SeaGlass, "Glass wall");
            Shapes.Box(g, V(-w * 0.12f, 8.1f, -1), V(w * 0.75f, 0.25f, d * 0.88f), Shapes.Mat(Shapes.Hex("#D9D4CA"), 0.2f), "Roof slab");
            Shapes.Box(g, V(w * 0.3f, 4.15f, -d / 2 - 1.5f), V(w * 0.3f, 0.2f, 3), Shapes.Mat(Shapes.Hex("#D9D4CA"), 0.2f), "Deck");
            // Pool on the ocean side.
            Shapes.Box(g, V(0, 0.08f, -d / 2 - 5), V(w * 0.75f, 0.16f, 5), Shapes.Mat(Shapes.Hex("#E9E4DA"), 0.2f), "Pool deck");
            Shapes.Box(g, V(0, 0.18f, -d / 2 - 5), V(w * 0.6f, 0.04f, 3.4f), PoolWater, "Infinity pool");
            var c = g.TransformPoint(V(0, 0, -2.5f));
            var foot = new Rect(c.x - (Mathf.Abs(Mathf.Sin(yaw * Mathf.Deg2Rad)) > 0.5f ? d / 2 + 3 : w / 2), c.z - (Mathf.Abs(Mathf.Sin(yaw * Mathf.Deg2Rad)) > 0.5f ? w / 2 : d / 2 + 3), Mathf.Abs(Mathf.Sin(yaw * Mathf.Deg2Rad)) > 0.5f ? d + 6 : w, Mathf.Abs(Mathf.Sin(yaw * Mathf.Deg2Rad)) > 0.5f ? w : d + 6);
            Solid(foot, 8.2f, Shapes.Hex("#F4F1EA"));
            Shapes.Box(far, at + V(0, 3.5f, 0), V(w, 7, d), Stucco, "Far mansion");
        }

        void Mansions(Rect inner, int k, Transform near, Transform far)
        {
            int per = Mathf.Max(2, Mathf.FloorToInt(inner.width / 28));
            float step = inner.width / per;
            for (int i = 0; i < per; i++)
            {
                Mansion(V(inner.xMin + step * (i + 0.5f), 0, inner.yMin + 12), 0, k + i, near, far);
                if (inner.height > 40) Mansion(V(inner.xMin + step * (i + 0.5f), 0, inner.yMax - 12), 180, k + i + 1, near, far);
                Palm(V(inner.xMin + step * i + 3, 0, inner.center.y), 8);
            }
            if (k == 0)
            {
                // The bluff-top mansions right over the water, south of Shore Boulevard.
                // Fixed to the old west edge (x -490): the world grew west for Pinecrest, and the
                // homes for sale in Realty (BeachHomeX) have their doors on these spots.
                for (float x = PalmWest + 40; x < CliffEast - 20; x += 34) Mansion(V(x, 0, -668), 0, (int)x, near, far);
                for (float x = PalmWest + 20; x < CliffEast; x += 9)
                {
                    var b = Shapes.Ball(root, V(x, -0.6f, SandEdge - 1), 1, x % 2 < 1 ? Rock : RockDark, "Bluff rock");
                    b.transform.localScale = V(10, 4 + (x * 7 % 5), 7);
                }
            }
        }

        void Bungalows(Rect inner, int k, Transform near, Transform far, bool surf)
        {
            string[] paint = { "#F2C6A0", "#A8D8C8", "#F5E19B", "#B9C9F0", "#F0B4B4", "#CDE6A8" };
            int per = Mathf.Max(3, Mathf.FloorToInt(inner.width / 13));
            float step = inner.width / per;
            for (int side = 0; side < 2; side++)
            {
                bool north = side == 1;
                float z = north ? inner.yMax - 7 : inner.yMin + 7;
                for (int i = 0; i < per; i++)
                {
                    var at = V(inner.xMin + step * (i + 0.5f), 0, z);
                    var col = Shapes.Mat(Shapes.Hex(paint[(k + i * 2 + side) % paint.Length]), 0.2f);
                    var g = new GameObject("Bungalow").transform; g.SetParent(near, false);
                    Shapes.Box(g, at + V(0, 1.7f, 0), V(8, 3.4f, 7), col, "Walls");
                    var roof = Shapes.Box(g, at + V(0, 3.9f, 0), V(8.8f, 0.3f, 5.2f), Shapes.Mat(Shapes.Hex("#7A5A44"), 0.2f), "Roof");
                    roof.transform.localRotation = Quaternion.Euler(25, 0, 0); roof.transform.position = at + V(0, 4.1f, north ? -1.3f : 1.3f);
                    var roof2 = Shapes.Box(g, at + V(0, 3.9f, 0), V(8.8f, 0.3f, 5.2f), Shapes.Mat(Shapes.Hex("#7A5A44"), 0.2f), "Roof");
                    roof2.transform.localRotation = Quaternion.Euler(-25, 0, 0); roof2.transform.position = at + V(0, 4.1f, north ? 1.3f : -1.3f);
                    float front = north ? -3.55f : 3.55f;
                    Shapes.Box(g, at + V(-1.6f, 1.1f, front), V(1.0f, 2.1f, 0.08f), Shapes.Mat(Shapes.Hex("#FFFFFF"), 0.3f), "Door");
                    Shapes.Box(g, at + V(1.6f, 1.7f, front), V(1.6f, 1.1f, 0.08f), SeaGlass, "Window");
                    Solid(new Rect(at.x - 4, at.z - 3.5f, 8, 7), 4.6f, MapBlock);
                    Shapes.Box(far, at + V(0, 2, 0), V(8, 4, 7), col, "Far bungalow");
                    if (surf && i % 2 == 0)
                    {
                        // Surfboards leaning on the porch.
                        for (int b = 0; b < 3; b++)
                        {
                            var board = Shapes.Box(g, at + V(2.6f + b * 0.5f, 1.2f, front * 1.25f), V(0.5f, 2.4f, 0.08f), Shapes.Mat(Shapes.Hex(paint[(b + i) % paint.Length]), 0.6f), "Surfboard");
                            board.transform.localRotation = Quaternion.Euler(north ? -12 : 12, 0, 0);
                        }
                    }
                    if (i % 2 == 1) Palm(at + V(step / 2, 0, north ? -2 : 2), 7.5f);
                }
            }
            if (surf && k == 1)
            {
                // A skate park in the middle of Surf Town.
                var c = inner.center;
                Look.Ground(root, new Rect(c.x - 12, c.y - 7, 24, 14), 0.03f, Look.Concrete(0.6f), "Skate park");
                var ramp = Shapes.Box(root, V(c.x - 8, 0.8f, c.y), V(5, 0.3f, 10), Shapes.Mat(Shapes.Hex("#B9B4AA"), 0.3f), "Ramp");
                ramp.transform.localRotation = Quaternion.Euler(0, 0, 20);
                var ramp2 = Shapes.Box(root, V(c.x + 8, 0.8f, c.y), V(5, 0.3f, 10), Shapes.Mat(Shapes.Hex("#B9B4AA"), 0.3f), "Ramp");
                ramp2.transform.localRotation = Quaternion.Euler(0, 0, -20);
                Shapes.Box(root, V(c.x, 0.35f, c.y), V(6, 0.1f, 0.12f), Pole, "Rail");
            }
        }

        void ShopRow(Rect inner, int k, Transform near, Transform far, bool faceSouth, (string, string)[] names, bool neon)
        {
            int per = Mathf.Max(2, Mathf.FloorToInt(inner.width / 14));
            float step = inner.width / per;
            float depth = Mathf.Min(14, inner.height / 2 - 2);
            float z = faceSouth ? inner.yMin + depth / 2 + 1 : inner.yMax - depth / 2 - 1;
            for (int i = 0; i < per; i++)
            {
                var (name, color) = names[(k * 3 + i) % names.Length];
                float x = inner.xMin + step * (i + 0.5f);
                float h = 5 + ((k + i) % 3) * 2.5f;
                var wall = Shapes.Mat(Shapes.Hex(i % 2 == 0 ? "#F4F1EA" : "#F2D9B6"), 0.2f);
                Shapes.Box(near, V(x, h / 2, z), V(step - 1, h, depth), wall, "Shop");
                float fz = faceSouth ? z - depth / 2 - 0.06f : z + depth / 2 + 0.06f;
                Shapes.Box(near, V(x, 1.6f, fz), V(step - 4, 2.6f, 0.1f), SeaGlass, "Shopfront");
                Shapes.Box(near, V(x, 3.25f, fz + (faceSouth ? -0.7f : 0.7f)), V(step - 2, 0.15f, 1.4f), Shapes.Mat(Shapes.Hex(color), 0.3f), "Awning");
                Sign(V(x, h - 1.0f, fz + (faceSouth ? -0.08f : 0.08f)), faceSouth ? 180 : 0, name.ToUpper(), color, Mathf.Min(step - 3, 7), 0.9f, near);
                if (neon) Shapes.Box(near, V(x, h + 0.1f, fz), V(step - 2, 0.18f, 0.18f), Shapes.Glow(Shapes.Hex(color)), "Neon trim");
                Solid(new Rect(x - (step - 1) / 2, z - depth / 2, step - 1, depth), h, MapBlock);
                Shapes.Box(far, V(x, h / 2, z), V(step - 1, h, depth), wall, "Far shop");
            }
        }

        static readonly (string, string)[] BoardwalkNames =
        {
            ("Salt & Swirl", "#E86A9A"), ("Tacos del Mar", "#F2A23A"), ("Shell Shack", "#3FA8A0"), ("Sunny Tees", "#FFD166"),
            ("Ink by the Sea", "#5E4B8B"), ("Corn Dog Co.", "#E2463F"), ("Board Room", "#1F6FB2"), ("Fudge Wharf", "#8A5A3C"),
        };
        static readonly (string, string)[] StripNames =
        {
            ("Neon Palms", "#FF3DA5"), ("The Salty Dog", "#3DDCFF"), ("Coconut Club", "#FFD166"), ("Riptide", "#7CFF6B"),
            ("Sunset Lounge", "#FF7A3D"), ("Hotel Flamingo", "#FF6B9A"), ("Blue Wave Bar", "#4F9BFF"), ("Club Lagoon", "#B05CFF"),
        };

        void BoardwalkShops(Rect inner, int k, Transform near, Transform far)
        {
            // Shops face the boardwalk (south), leaving Pier Way's plaza open.
            var west = Rect.MinMaxRect(inner.xMin, inner.yMin, PierX - 14, inner.yMax);
            var east = Rect.MinMaxRect(PierX + 14, inner.yMin, inner.xMax, inner.yMax);
            if (west.width > 10) ShopRow(west, k, near, far, true, BoardwalkNames, false);
            if (east.width > 10) ShopRow(east, k + 1, near, far, true, BoardwalkNames, false);
            ShopRow(inner, k + 2, near, far, false, BoardwalkNames, false);
            var plaza = Rect.MinMaxRect(PierX - 12, inner.yMin, PierX + 12, inner.center.y);
            Look.Ground(root, plaza, 0.03f, Look.Tile("#E9DFC9", "#CFC3A8", 0.5f), "Pier plaza");
            Shapes.Cylinder(root, V(PierX, 0.5f, plaza.center.y), V(3, 0.5f, 3), Stucco, "Fountain");
            Shapes.Cylinder(root, V(PierX, 1.02f, plaza.center.y), V(2.6f, 0.02f, 2.6f), PoolWater, "Fountain water");
            Solids.Add(new Rect(PierX - 3, plaza.center.y - 3, 6, 6));
            foreach (var dx in new[] { -9f, 9f }) Palm(V(PierX + dx, 0, plaza.yMin + 3), 8.5f);
        }

        void Resort(Rect inner, int k, Transform near)
        {
            // Shoreline Resort: a curved white tower over a pool deck .
            var boxes = new List<(Vector3, Vector3)>();
            float cx = inner.center.x, cz = inner.center.y + 4;
            float tw = Mathf.Round(inner.width * 0.5f / Facade.Bay) * Facade.Bay, td = Mathf.Round(14 / Facade.Bay) * Facade.Bay;
            boxes.Add((V(cx, 4 + 22, cz), V(tw, 44, td)));
            boxes.Add((V(cx - tw * 0.32f, 4 + 30, cz + 2), V(tw * 0.36f, 60, td)));
            Facade.Build(root, "Shoreline Resort", boxes);
            Shapes.Box(root, V(cx, 2, cz), V(tw + 6, 4, td + 6), Stucco, "Resort podium");
            Solid(new Rect(cx - (tw + 6) / 2, cz - (td + 6) / 2, tw + 6, td + 6), 64, MapBlock);
            var deck = Rect.MinMaxRect(inner.xMin + 3, inner.yMin + 2, inner.xMax - 3, cz - td / 2 - 4);
            if (deck.height > 4)
            {
                Look.Ground(root, deck, 0.03f, Look.Tile("#EFE8DA", "#D8CDB6", 0.5f), "Pool deck");
                Shapes.Box(root, V(deck.center.x, 0.06f, deck.center.y), V(deck.width * 0.6f, 0.04f, deck.height * 0.5f), PoolWater, "Resort pool");
                for (float x = deck.xMin + 3; x < deck.xMax - 2; x += 6) Palm(V(x, 0, deck.yMin + 1.2f), 8);
            }
            Sign(V(cx, 5.2f, cz - (td + 6) / 2 - 0.1f), 180, "SHORELINE RESORT", "#1F6FB2", 8, 1.1f, near);
            var site = Site("resort");
            if (site != null && site.Door == Vector3.zero) FrontDoor(site, V(cx, 0, cz - (td + 6) / 2), 0, Shapes.Mat(Shapes.Hex("#1F6FB2"), 0.4f));
        }

        void StripBlock(Rect inner, int k, Transform near, Transform far, bool southRow)
        {
            // Bars face Sunset Boulevard; neon comes on at night.
            ShopRow(inner, k, near, far, !southRow, StripNames, true);
            var back = southRow ? Rect.MinMaxRect(inner.xMin + 2, inner.yMin + 2, inner.xMax - 2, inner.center.y - 2) : Rect.MinMaxRect(inner.xMin + 2, inner.center.y + 2, inner.xMax - 2, inner.yMax - 2);
            ParkingBlock(back, near, null);
        }

        void HarborBlock(Rect inner, int k, Transform near, Transform far)
        {
            ShopRow(inner, k, near, far, false, new[] { ("Harbor Fish Co.", "#1F3A5F"), ("Bait & Tackle", "#2F6E4F"), ("Marina Office", "#3B4A63") }, false);
            ParkingBlock(Rect.MinMaxRect(inner.xMin + 2, inner.yMin + 2, inner.xMax - 2, inner.center.y - 2), near, "MARINA PARKING");
        }

        void PalmDressing()
        {
            Sign(V(FreewayX + 12, 3.4f, PalmN + 30), 180, "PALM SHORES", "#1F8FB2", 5, 1.2f);
            Sign(V(CoastX + 8, 3.4f, BayS - 40), 90, "PALM SHORES  ·  COAST HWY", "#2F6E4F", 7, 1.0f);
            Pins.Add((new Vector2(250, -560), Shapes.Hex("#1F8FB2"), "Palm Shores"));
            Pins.Add((new Vector2(PierX, PierEnd - 10), Shapes.Hex("#E2463F"), "Sunset Pier"));
            Pins.Add((new Vector2(180, -660), Shapes.Hex("#B08B5E"), "The Boardwalk"));
            Pins.Add((new Vector2(470, -676), Shapes.Hex("#E9C56A"), "Main Beach"));
            Pins.Add((new Vector2(-300, -620), Shapes.Hex("#F4F1EA"), "Cliffside"));
            Pins.Add((new Vector2(60, -590), Shapes.Hex("#A8D8C8"), "Surf Town"));
            Pins.Add((new Vector2(580, -540), Shapes.Hex("#FF3DA5"), "The Strip"));
            Pins.Add((new Vector2(670, -700), Shapes.Hex("#1F3A5F"), "The Harbor"));
            Pins.Add((new Vector2(1080, CoastZ), Shapes.Hex("#2F6E4F"), "Coast Highway"));
            for (float z = PalmN + 10; z < LoopS - 10; z += 20) { Palm(V(FreewayX - 12, 0, z), 9); Palm(V(FreewayX + 12, 0, z), 9); }
            for (float x = PalmAves[0] + 10; x < PalmAves[PalmAves.Length - 1]; x += 24) Palm(V(x, 0, ShoreZ - 6.5f), 8.5f);
            Billboard(V(FreewayX - 20, 0, -440), 90, 7);
        }

        void TickPalm()
        {
            if (wheel != null)
            {
                wheel.Rotate(0, 0, WheelSpeed * Time.deltaTime, Space.Self);
                foreach (var gd in gondolas) gd.rotation = Quaternion.identity;
            }
            TickWaves();
            TickPalmBiz(Time.deltaTime);
        }

        public string PalmDistrict(Vector3 p)
        {
            if (p.x > RiverW - 1) return p.z < CoastZ + 12 && p.z > CoastZ - 12 ? "Coast Highway" : "Silver Bay coast";
            if (Mathf.Abs(p.x - FreewayX) < 10 && p.z > PalmN) return "Palm Freeway";
            if (p.z < -654 && Mathf.Abs(p.x - PierX) < 26) return "Sunset Pier";
            if (p.z < SandEdge) return "The Pacific";
            if (p.x >= HarborWest && p.z < ShoreZ) return "Palm Shores · The Harbor";
            if (p.z < -646 && p.z > -655 && p.x > CliffEast) return "The Boardwalk";
            if (p.z < -646) return p.x < CliffEast ? "Palm Shores · Cliffside" : "Main Beach";
            if (p.x < CliffEast) return "Palm Shores · Cliffside";
            if (p.x < PalmAves[3]) return "Palm Shores · Surf Town";
            if (p.x >= PalmAves[5] || p.x >= PalmAves[4] && p.z > ShoreZ + 8) return "Palm Shores · The Strip";
            return "Palm Shores · Sunset Pier";
        }
    }
}
