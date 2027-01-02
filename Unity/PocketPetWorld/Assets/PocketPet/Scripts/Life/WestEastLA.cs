using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Across the river from downtown: the Los Angeles River in its concrete bed, with a ramp down into it on each bank, four more bridges
    /// beside the interstate's white arches, and Boyle Heights behind it, in two halves with the interstate between them. Everything up top
    /// stands at the town's height. This file says where everything goes; WestRiver.cs and WestBoyle.cs build it. Its blocks and houses are
    /// the very last, so nobody else's number changes.
    public static partial class West
    {
        public const float RiverBed = TownY - 6.5f, EaBank = 3889, MissionZ = 3912, BoyleZ = 4022, SotoZ = 4136, EaEnd = 4151, EaX0 = -675, EaX1 = 305, RiverRampHalf = 4.6f, RampWestX = -135, RampEastX = 140;
        public static readonly Rect EastFlat = Rect.MinMaxRect(EaX0 - 8, 3886, EaX1 + 8, EaEnd + 6);
        /// The bridges: whose street, half the asphalt, half of all of it, how it looks.
        public static readonly (string name, float x, float half, float side, int look)[] RiverBridges = { ("Cesar E Chavez Ave", -660, 8, 12, 0), ("1st St", -530, 7, 10, 1), ("7th St", -265, 7, 10, 2), ("Washington Blvd", 290, 8, 12, 3) };
        public static bool InEastLA(float x, float z, float pad = 0) => In(EastFlat, x, z, pad);

        static void PlanEastRoads()
        {
            const float T = TownY; void Join(Road a, Road b) { a.Next = b; b.Prev = a; } float[] zs = { MissionZ, BoyleZ, SotoZ }, xs = { -660, -530, -400, -265, -135, 140, 290 };
            Road Old(float x) => LaRoads.Find(r => r.P.Count > 1 && Mathf.Abs(r.P[0].x - x) < 1 && Mathf.Abs(r.P[1].x - x) < 1 && Mathf.Abs(r.P[r.P.Count - 1].z - LaZ1) < 1);
            foreach (var b in RiverBridges)
            {
                bool seventh = b.x == -265; var road = FlatStreet(b.name, b.half, b.side - b.half, b.half >= 8, true, b.x, LaZ1, seventh ? MissionZ : SotoZ, T, zs); var old = Old(b.x); if (old != null) Join(old, road);
                if (seventh) Join(road, FlatStreet("Whittier Blvd", 7, 3, true, true, b.x, MissionZ, SotoZ, T, zs));
            }
            FlatStreet("4th St", 7, 3, false, true, -400, MissionZ, SotoZ, T, zs); FlatStreet("8th St", 6.5f, 3, false, true, -135, MissionZ, SotoZ, T, zs); FlatStreet("Olympic Blvd", 8, 4, true, true, 140, MissionZ, SotoZ, T, zs);
            foreach (var (from, to) in new[] { (-135f, -660f), (290f, 140f) }) { FlatStreet("Mission Rd", 6, 3, false, false, MissionZ, from, to, T, xs); FlatStreet("Boyle Ave", 7, 3, false, false, BoyleZ, from, to, T, xs); FlatStreet("Soto St", 8, 3, true, false, SotoZ, from, to, T, xs); }
        }

        // ---------- The blocks ----------

        static void PlanEastCells(System.Action<float, float, float, float> block)
        {
            int from = Cells.Count; void Is(Lot k, int least, int most, bool busy, string name = null) { var c = Cells[Cells.Count - 1]; c.Kind = k; c.Least = least; c.Most = most; c.Busy = busy; c.Name = name; }
            block(-660, MissionZ, -530, BoyleZ); Is(Lot.Keep, 1, 3, true, "Mariachi Plaza"); block(-660, BoyleZ, -530, SotoZ); Is(Lot.Homes, 1, 2, true);
            block(-530, MissionZ, -400, BoyleZ); Is(Lot.Flats, 2, 3, true); block(-530, BoyleZ, -400, SotoZ); Is(Lot.Keep, 1, 3, true, "El Mercadito");
            block(-400, MissionZ, -265, BoyleZ); Is(Lot.Homes, 1, 1, false); block(-400, BoyleZ, -265, SotoZ); Is(Lot.Homes, 1, 1, false);
            block(-265, MissionZ, -135, BoyleZ); Is(Lot.Shops, 1, 2, true); block(-265, BoyleZ, -135, SotoZ); Is(Lot.Shops, 1, 2, true);
            block(140, MissionZ, 290, BoyleZ); Is(Lot.Arts, 1, 2, true); block(140, BoyleZ, 290, SotoZ); Is(Lot.Flats, 2, 2, false);
            // Beside the interstate: the park with its lake on the north side, the tower of the old mail order house on the south side.
            Cells.Add(new Cell { N = Cells.Count, R = Rect.MinMaxRect(RampWestX + 9.5f, MissionZ - 8, -17, EaEnd - 2), Kind = Lot.Keep, Name = "Hollenbeck Park", X0 = 3, Least = 1, Most = 2 });
            Cells.Add(new Cell { N = Cells.Count, R = Rect.MinMaxRect(17, MissionZ - 8, RampEastX - 12, EaEnd - 2), Kind = Lot.Keep, Name = "Olympic Tower", X1 = 4, Least = 1, Most = 2, Busy = true });
            for (int i = from; i < Cells.Count; i++) Cells[i].Late = true;
        }

        // ---------- Limits, bridges, names, map ----------

        static void PlanEastEdges(EdgeAdd add)
        {
            Vector2 V(float x, float z) => new Vector2(x, z); const float Gate = RiverRampHalf + 0.3f, Off = PassHalf + 4;
            // Along both banks, open at every bridge and ramp. What stops you beside a bridge is its own rail.
            void Bank(float z, float a, float b, params (float x, float half)[] gaps) { float at = a; foreach (var (x, half) in gaps) { if (x - half > at + 0.5f) add(Rim.Low, null, V(at, z), V(x - half, z)); at = x + half; } if (b > at + 0.5f) add(Rim.Low, null, V(at, z), V(b, z)); }
            Bank(LaRiver, -706, LaSouth, (-660, 12), (-530, 10), (-265, 10), (RampWestX, Gate), (0, BridgeSide), (290, 12)); Bank(EaBank, EaX0, EaX1, (-660, 12), (-530, 10), (-265, 10), (0, BridgeSide), (RampEastX, Gate), (290, 12));
            // The river itself is closed off across its bed, far up and far down.
            add(Rim.Fence, null, V(-706, LaRiver), V(-706, 3806), V(-706, 3816), V(-706, 3872), V(-706, 3882), V(-706, EaBank)); add(Rim.Fence, null, V(LaSouth, LaRiver), V(LaSouth, 3806), V(LaSouth, 3816), V(LaSouth, 3872), V(LaSouth, 3882), V(LaSouth, EaBank)); add(Rim.Fence, null, V(-706, EaBank), V(EaX0, EaBank)); add(Rim.Fence, null, V(EaX1, EaBank), V(LaSouth, EaBank));
            add(Rim.Wall, null, V(EaX0, EaBank), V(EaX0, EaEnd), V(-Off, EaEnd)); add(Rim.Wall, null, V(Off, EaEnd), V(EaX1, EaEnd), V(EaX1, EaBank));
        }

        /// The middle of the ramp down into the river. It leaves the end of 8th Street, bends, and runs down along the bank; the one on the other bank the same, from Olympic.
        public static List<Vector3> RiverRamp(bool east)
        {
            var l = new List<Vector3>(); float x0 = east ? RampEastX : RampWestX; float Z(float z) => east ? 7688 - z : z; void P(float dx, float z) => l.Add(new Vector3(x0 - dx, TownY, Z(z)));
            P(0, 3789.5f); P(0, 3804); for (int i = 1; i <= 8; i++) { float a = i * Mathf.PI / 16; P(20.5f * (1 - Mathf.Cos(a)), 3804 + 20.5f * Mathf.Sin(a)); } for (int i = 1; i <= 16; i++) P(20.5f + i * 5, 3824.5f);
            float s = 0; var at = new float[l.Count]; for (int i = 1; i < l.Count; i++) { s += new Vector2(l[i].x - l[i - 1].x, l[i].z - l[i - 1].z).magnitude; at[i] = s; } const float Flat = 15; for (int i = 0; i < l.Count; i++) { float u = Mathf.Clamp01((at[i] - Flat) / (s - 2 - Flat)); var p = l[i]; p.y = Mathf.Lerp(TownY, RiverBed + 0.03f, u); l[i] = p; } return l;
        }

        static void PlanRiver(Abroad.Land l)
        {
            foreach (var b in RiverBridges)
            {
                l.Decks.Add(Deck(b.name + " bridge", b.side, 0, new[] { new Vector3(b.x, TownY, BridgeZ0), new Vector3(b.x, TownY, BridgeZ1) })); foreach (int e in new[] { -1, 1 }) l.Solid(W(Rect.MinMaxRect(b.x + e * b.side - 0.3f, LaRiver - 0.5f, b.x + e * b.side + 0.3f, EaBank + 0.5f)), TownY - 1.2f, TownY + 30);
                foreach (float z in PierZ) l.Solid(W(Rect.MinMaxRect(b.x - b.side * 0.85f, z - 0.8f, b.x + b.side * 0.85f, z + 0.8f)), TownY - 9, TownY - 1.9f);
            }
            // The interstate's: round piers in threes, and the feet of the arches.
            foreach (float z in PierZ) foreach (int e in new[] { -1, 0, 1 }) l.Solid(W(Rect.MinMaxRect(e * BridgeSide * 0.6f - 0.6f, z - 0.6f, e * BridgeSide * 0.6f + 0.6f, z + 0.6f)), TownY - 9, TownY - 1.9f);
            for (int i = 1; i < 3; i++) foreach (int e in new[] { -1, 1 }) { float z = BridgeZ0 + 2 + i * (BridgeZ1 - BridgeZ0 - 4) / 3; l.Solid(W(Rect.MinMaxRect(e * 14.1f - 0.75f, z - 0.75f, e * 14.1f + 0.75f, z + 0.75f)), TownY - 9, TownY - 2); }
            foreach (bool east in new[] { false, true })
            {
                var p = RiverRamp(east); var d = Deck("River ramp", RiverRampHalf, 0, p); d.Fill = true; l.Decks.Add(d);
                // Its two walls, a step at a time: they stop you on the ramp and down beside it.
                float s = 0; for (int i = 0; i + 1 < p.Count; i++) { var a = p[i]; var b = p[i + 1]; float len = (b - a).magnitude; int n = Mathf.CeilToInt(len / 0.7f); var dir = b - a; dir.y = 0; dir.Normalize(); var side = new Vector3(dir.z, 0, -dir.x); for (int j = 0; j < n; j++) { var q = Vector3.Lerp(a, b, (j + 0.5f) / n); s += len / n; if (s < 6.5f) continue; foreach (int e in new[] { -1, 1 }) { var w = q + side * e * RiverRampHalf; l.Solid(W(Rect.MinMaxRect(w.x - 0.38f, w.z - 0.38f, w.x + 0.38f, w.z + 0.38f)), TownY - 9, q.y + 3); } } }
            }
        }
        /// Where the piers of every bridge stand.
        public static readonly float[] PierZ = { 3819, 3844, 3869 };

        static void PlanEastMap(System.Action<string, int, float, float, float, float> M)
        {
            M("#D9D3C6", 1, EaX0, EaBank, EaX1, EaEnd); M("#B9B5AA", 2, -706, 3806, LaSouth, 3882); M("#7FB0B8", 3, -706, 3842, LaSouth, 3846.5f); foreach (bool east in new[] { false, true }) { float x = east ? RampEastX : RampWestX, z = east ? 7688 - 3824.5f : 3824.5f; M("#8E8D8A", 3, x - 100, z - 4.5f, x - 16, z + 4.5f); M("#8E8D8A", 3, x - 18, Mathf.Min(z, east ? MissionZ - 6 : 3786), x + 4.5f, Mathf.Max(z, east ? MissionZ - 6 : 3786)); }
            M("#9BB77C", 2, -125, 3904, -17, 4149); M("#6FB3C8", 3, -84, 3946, -48, 4088); M("#F4F1E8", 3, 52, 4066, 94, 4110); M("#C9683E", 3, -500, 4060, -430, 4104); M("#D9A552", 3, -556, 3996, -546, 4006); M("#8C8478", 2, EaX0, 3893, -17, 3900);
        }

        static void EastDistricts(System.Action<string, float, float, float, float> D) { D("Los Angeles River", -706, 3797, LaSouth, EaBank); D("Whittier Boulevard", -280, MissionZ, -250, EaEnd); D("Boyle Heights", EaX0, EaBank, EaX1, EaEnd); }
    }
}
