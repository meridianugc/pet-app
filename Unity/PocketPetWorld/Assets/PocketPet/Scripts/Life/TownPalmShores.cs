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

        static readonly Material Stucco = Surf.Get("stucco", "#F4F1EA");
        static readonly Material SeaGlass = Shapes.Mat(Shapes.Hex("#5FA9C9"), 0.92f);
        static readonly Material PoolWater = Surf.Water("#2FA8C4", 0.9f);
        static readonly Material SandMat = Surf.Get("sand", "#E9D6A8", 1, true);
        static readonly Material WetSand = Surf.Get("sand", "#CDB580", 1, true, 0.6f, 3f);
        static readonly Material Rock = Surf.Get("ashlar", "#8E8478", 0.4f);
        static readonly Material RockDark = Surf.Get("ashlar", "#6F675E", 0.4f);
        static readonly Material Plank = Surf.Get("timber", "#A8835A");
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
            MoreUnits[2] = PalmUnits;
            var others = CityTree;
            CityTree = (c, h) =>
            {
                if (c.z > PalmN + 8 || c.x > RiverW) return others != null && others(c, h);
                Palm(c, 7.2f + h % 4 * 0.7f); return true;
            };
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
            var water = Surf.Water("#14607F", 0f);
            var deep = Shapes.Mat(Shapes.Hex("#1F5F84"), 0.2f);
            var sea = Rect.MinMaxRect(World.xMin - 300, SandEdge - 900, World.xMax + 300, SandEdge + 4);
            Look.Ground(root, sea, OceanY, water, "Ocean");
            Look.Ground(root, sea, OceanY - 3, deep, "Sea bed");
            // The harbor reaches in to the quay, further than the beach does.
            var harbor = Rect.MinMaxRect(HarborWest, SandEdge + 4, RiverW, -680); Look.Ground(root, harbor, OceanY, water, "Harbor water"); Look.Ground(root, harbor, OceanY - 3, deep, "Harbor bed");
            Map.Add((Rect.MinMaxRect(World.xMin, World.yMin, World.xMax, SandEdge), MapWater, 4));
            // Foam where the waves break.
            ShoreFoam(CliffEast, HarborWest - 1);      // the harbor lies still behind its breakwater
            // You can't walk or drive into the sea (the pier and the docks are the way out).
            // Main Beach is open for swimming out to the buoy line (Town.SwimOut); cars stay out.
            // The end of Sunset Pier is open to walk around (rides, fishing).
            float ew = PierEndHalf + 0.3f;
            Limit(Rect.MinMaxRect(World.xMin - 300, SandEdge - 900, MalibuSwim.xMin, SandEdge + 0.5f));
            Solids.Add(Rect.MinMaxRect(MalibuSwim.xMin, SandEdge - 900, -198, SwimOut));
            Solids.Add(Rect.MinMaxRect(-198, SandEdge - 900, -103, -764));      // Cliffside Manor's point (Manor.cs) has its own edges
            Solids.Add(Rect.MinMaxRect(-103, SandEdge - 900, SwimArea.xMin, SandEdge + 0.5f));
            Solids.Add(Rect.MinMaxRect(SwimArea.xMin, SandEdge - 900, PierX - ew, SwimOut));
            Solids.Add(Rect.MinMaxRect(PierX - ew, PierEnd, PierX - PierHalf - 0.2f, SwimOut));
            Solids.Add(Rect.MinMaxRect(PierX + PierHalf + 0.2f, PierEnd, PierX + ew, SwimOut));
            Solids.Add(Rect.MinMaxRect(PierX + ew, SandEdge - 900, HarborWest, SwimOut));
            Solids.Add(Rect.MinMaxRect(PierX - ew, SandEdge - 900, PierX + ew, PierEnd - PierEndDepth - 0.3f));
            foreach (var s in Swims) CarOnly.Add(Rect.MinMaxRect(s.xMin, s.yMin, s.xMax, WheelsWet));
            VesperPlace();
            // The harbor water, with every dock open to walk out on, to the boats tied up there.
            float wet = HarborWest; for (float x = MarinaDockX; x < RiverW - 8; x += 26) { Solids.Add(Rect.MinMaxRect(wet, MarinaDockEnd, x - 1.5f, -680)); wet = x + 1.5f; }
            Solids.Add(Rect.MinMaxRect(wet, MarinaDockEnd, CliffSwim.xMin, -680)); Solids.Add(Rect.MinMaxRect(HarborWest, SandEdge - 900, CliffSwim.xMin, MarinaDockEnd));
            Solids.Add(Rect.MinMaxRect(CliffSwim.xMin, SandEdge - 900, World.xMax + 300, SwimOut));
        }

        void Beach()
        {
            // Lawn on the cliff tops in the west, sand from Surfside Avenue to the river.
            Look.Ground(root, Rect.MinMaxRect(Mtn.East, SandEdge - 1, -196, ShoreZ - 6), 0.004f, HouseMat.Ground("Sand#EBD9B2", 3), "Malibu sand");
            Look.Ground(root, Rect.MinMaxRect(-197, -648.5f, CliffEast - 4, ShoreZ - 6), 0.004f, HouseMat.Ground("Paver#D8D2C6", 2.4f), "Manor verge");
            Map.Add((Rect.MinMaxRect(PalmWest, SandEdge, -197, -646), Shapes.Hex("#E9D6A8"), 2));
            var wet = Shapes.Box(root, V((PalmWest - 196) / 2, OceanY / 2 - 0.25f, SandEdge - 8), V(-196 - PalmWest, 0.3f, 17), WetSand, "Beach slope");
            wet.transform.localRotation = Quaternion.Euler(-Mathf.Atan2(-OceanY + 0.6f, 17) * Mathf.Rad2Deg, 0, 0);
            ShoreFoam(PalmWest, -196);
            Look.Ground(root, Rect.MinMaxRect(CliffEast - 4, SandEdge - 1, HarborWest, -646.2f), 0.004f, SandMat, "Main Beach");
            // The sand runs down under the water.
            var slope = Shapes.Box(root, V((CliffEast + HarborWest) / 2 - 2, OceanY / 2 - 0.25f, SandEdge - 8), V(HarborWest - CliffEast + 4, 0.3f, 17), WetSand, "Beach slope");
            slope.transform.localRotation = Quaternion.Euler(-Mathf.Atan2(-OceanY + 0.6f, 17) * Mathf.Rad2Deg, 0, 0);
            Map.Add((Rect.MinMaxRect(CliffEast - 4, SandEdge, HarborWest, -646), Shapes.Hex("#E9D6A8"), 2));
            // And under the Silver Bay cliffs.
            var cove = Shapes.Box(root, V((RiverE + World.xMax) / 2, OceanY / 2 - 0.25f, SandEdge - 8), V(World.xMax - RiverE, 0.3f, 17), WetSand, "Beach slope");
            cove.transform.localRotation = slope.transform.localRotation; ShoreFoam(RiverE + 1, World.xMax);
            // The Boardwalk.
            Look.Ground(root, Rect.MinMaxRect(CliffEast, -654.5f, HarborWest - 2, -646.2f), 0.03f, Sf("planks", "#B08B5E"), "The Boardwalk");
            Map.Add((Rect.MinMaxRect(CliffEast, -654.5f, HarborWest - 2, -646.2f), Shapes.Hex("#B08B5E"), 3));
            BeachLife();
        }

        /// A real palm: curved trunk, arching feathered fronds.
        void Palm(Vector3 at, float h)
        {
            if (Basement.Driveway(at.x, at.z, 1)) return;      // not on the way down to a garage
            int kind = Mathf.Abs((int)(at.x * 7 + at.z * 3)) % 3;
            var g = Malibu("palm" + kind, root, at, at.x * 53 % 360);
            if (g != null)
            {
                g.transform.localScale = Vector3.one * (h / (7.5f + kind));
                foreach (var r in g.GetComponentsInChildren<Renderer>(true)) r.gameObject.layer = 23;      // left out past 420 m: hundreds of them stood in every far view
                if (parcel != null) Grove.Take(g, 420);
            }
            Solids.Add(new Rect(at.x - 0.3f, at.z - 0.3f, 0.6f, 0.6f));
        }

        void Pier()
        {
            var g = new GameObject("Sunset Pier").transform; g.SetParent(root, false);
            var deck = Look.Wood("#9C7A52", 0.5f);
            Look.Ground(g, Rect.MinMaxRect(PierX - PierHalf, PierEnd, PierX + PierHalf, -654.5f), 0.02f, deck, "Pier deck");
            Look.Ground(g, Rect.MinMaxRect(PierX - 24, PierEnd - 40, PierX + 24, PierEnd), 0.02f, deck, "Pier end deck");
            Map.Add((Rect.MinMaxRect(PierX - PierHalf, PierEnd, PierX + PierHalf, -654), Shapes.Hex("#9C7A52"), 4));
            Map.Add((Rect.MinMaxRect(PierX - 24, PierEnd - 40, PierX + 24, PierEnd), Shapes.Hex("#9C7A52"), 4));
            Shapes.Box(g, V(PierX, -0.38f, (PierEnd - 654) / 2), V(PierHalf * 2, 0.6f, -654 - PierEnd), Plank, "Pier beam");
            Shapes.Box(g, V(PierX, -0.38f, PierEnd - 20), V(48, 0.6f, 40), Plank, "Pier end beam");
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
            // Steel posts across the deck where cars have to stop (CarOnly over the water); you and bikes go between them.
            var post = Shapes.Mat(Shapes.Hex("#B9BFC4"), 0.8f); var bandOn = Shapes.Mat(Shapes.Hex("#F6C531"), 0.4f);
            for (float dx = -PierHalf + 1.1f; dx < PierHalf - 0.6f; dx += 1.6f) { Shapes.Cylinder(g, V(PierX + dx, 0.5f, WheelsWet + 0.25f), V(0.2f, 0.5f, 0.2f), post, "Bollard"); Shapes.Cylinder(g, V(PierX + dx, 0.84f, WheelsWet + 0.25f), V(0.215f, 0.06f, 0.215f), bandOn, "Bollard band"); }
            // Arch over the entrance.
            foreach (int side in new[] { -1, 1 }) Shapes.Box(g, V(PierX + side * (PierHalf + 0.4f), 3.5f, -652), V(0.8f, 7, 0.8f), Stucco, "Arch post");
            Shapes.Box(g, V(PierX, 7.4f, -652), V(PierHalf * 2 + 2.4f, 1.6f, 0.8f), Shapes.Mat(Shapes.Hex("#1F6FB2"), 0.4f), "Arch board");
            Sign(V(PierX, 7.4f, -652.5f), 180, "SUNSET PIER", "#1F6FB2", PierHalf * 2, 1.2f, g);
            Sign(V(PierX, 7.4f, -651.5f), 0, "SUNSET PIER", "#1F6FB2", PierHalf * 2, 1.2f, g);
            BikeStand(g);
            // Booths along the pier.
            string[] booths = { "#E2463F", "#FFD166", "#3DDC97", "#4F7CC7", "#E86A9A" };
            PierBoothRow(g);
            // The Ferris wheel at the end of the pier.
            float wx = PierX + 12, wz = PierEnd - 22, r = 14;
            foreach (int side in new[] { -1, 1 })
            {
                Seg(g, V(wx - 6, 0, wz + side * 1.6f), V(wx, r + 2, wz + side * 1.6f), 0.5f, Stucco, "Wheel leg");
                Seg(g, V(wx + 6, 0, wz + side * 1.6f), V(wx, r + 2, wz + side * 1.6f), 0.5f, Stucco, "Wheel leg");
            }
            Solids.Add(new Rect(wx - 7, wz - 2.5f, 14, 5));
            // A painted fence round the spot the gondolas sweep through, so you can see what stops you there.
            var guard = Shapes.Mat(Shapes.Hex("#1F6FB2"), 0.4f);
            foreach (int e in new[] { -1, 1 })
            {
                Shapes.Box(g, V(wx, 0.32f, wz + e * 1.46f), V(8, 0.64f, 0.08f), guard, "Wheel fence"); Shapes.Box(g, V(wx, 0.68f, wz + e * 1.46f), V(8, 0.08f, 0.14f), Stucco, "Wheel fence rail");
                Shapes.Box(g, V(wx + e * 3.96f, 0.32f, wz), V(0.08f, 0.64f, 3), guard, "Wheel fence"); Shapes.Box(g, V(wx + e * 3.96f, 0.68f, wz), V(0.14f, 0.08f, 3), Stucco, "Wheel fence rail");
            }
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

        // ---------- Blocks ----------

        void PalmBlock(Rect inner, int k, int col, int row)
        {
            string kind = PalmKind(col, row);
            var paving = kind == "cliff" || kind == "bungalow" || kind == "surf" ? Look.Lawn(0.4f) : Look.Concrete(0.35f);
            Look.Ground(root, inner, 0.02f, paving, "Block paving");
            switch (kind)
            {
                case "cliff": if (k == 0) MalibuCoast(); break;
                case "surf":
                case "bungalow": SurfBlock(inner, k, kind == "surf"); break;
                case "boardwalk": BoardwalkBlock(inner, k); break;
                case "resort": Resort(inner, k); break;
                case "harbor": HarborYard(inner, k); break;
                default: StripTown(inner, k, row == 0); break;
            }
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
            for (float z = -400; z < LoopS - 10; z += 20) { Palm(V(FreewayX - 12, 0, z), 9); Palm(V(FreewayX + 12, 0, z), 9); }   // none under the beltway and Exit 75
            for (float x = PalmAves[0] + 10; x < PalmAves[PalmAves.Length - 1]; x += 24)
            {
                if (x > -123 && x < -105) continue;      // the gate to Cliffside Manor
                Palm(V(x, 0, ShoreZ - 6.5f), 8.5f);
            }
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
