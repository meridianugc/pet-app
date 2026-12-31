using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Surf Town: streets of beach cottages a block back from the sand. Four kinds of house
    /// (shingled craftsman, Spanish, two-storey clapboard, new modern), each with its own yard,
    /// porch and drive; the skate park; and the food truck yard.
    public partial class Town
    {
        static readonly string[][] CottagePaint =
        {
            // wall, trim, door, shutters
            new[] { "#9FB7A6", "#F4F1E8", "#C4562F", "#3F5F55" }, new[] { "#D9C08E", "#FBF6EA", "#2C6E76", "#7A5A3A" }, new[] { "#7F9DB0", "#F6F4EE", "#E0A23A", "#2E4A5C" },
            new[] { "#C98F78", "#F7EFE2", "#2F5F52", "#5B3A30" }, new[] { "#8C8F84", "#EFEBDF", "#B8402E", "#3C4038" }, new[] { "#B5A98F", "#F5F0E4", "#305A85", "#5C5240" },
        };
        static readonly string[][] SeasidePaint =
        {
            new[] { "#A9D3D2", "#FFFFFF", "#E8694F", "#FFFFFF" }, new[] { "#F3D98B", "#FFFFFF", "#2F7F86", "#FFFFFF" }, new[] { "#F2B8A8", "#FFFFFF", "#3F6FA0", "#FFFFFF" },
            new[] { "#F4F2EB", "#FFFFFF", "#F0B53C", "#4F86A6" }, new[] { "#B7C9E6", "#FFFFFF", "#D9486B", "#FFFFFF" }, new[] { "#BFD9A8", "#FFFFFF", "#7A4A8C", "#FFFFFF" },
        };

        /// What one house takes up: width of the body, depth back from the porch front, height of the roof.
        static readonly (float wide, float deep, float top)[] CottageSize = { (9, 12.6f, 6.3f), (9.6f, 12f, 5.4f), (8.4f, 11.4f, 8.6f), (9.6f, 12.4f, 7.2f) };

        /// The run of houses down a street: never two alike side by side.
        static readonly int[] HouseOrder = { 0, 2, 1, 3, 2, 0, 1, 2, 3, 0, 2, 1 };

        const float YardDeep = 4.4f;

        void CottageRow(Kit shell, CityFronts fronts, Rect inner, bool north, int k)
        {
            float pitch = 14.7f; int per = Mathf.FloorToInt(inner.width / pitch); pitch = inner.width / per;
            for (int i = 0; i < per; i++)
            {
                int seed = k * 11 + i * 3 + (north ? 5 : 0), kind = HouseOrder[(i + k * 3 + (north ? 5 : 0)) % HouseOrder.Length], fence = (i * 7 + i / 3 + k + (north ? 1 : 0)) % 4;
                float yaw = north ? 180 : 0; bool flip = seed % 3 == 0;
                var at = V(inner.xMin + pitch * (i + 0.5f), 0, north ? inner.yMax : inner.yMin);
                // The house stands to one side of its lot, the drive runs up the other.
                float side = flip ? 1.9f : -1.9f, half = pitch / 2;
                var (wide, deep, top) = CottageSize[kind];
                Cottage(PenAt(shell, at, yaw), PenAt(fronts.FarKit, at, yaw), null, kind, seed, side, half, fence);
                fronts.Details.Add(d => Cottage(null, null, PenAt(d, at, yaw), kind, seed, side, half, fence));
                var c = PenAt(shell, at, yaw); var a = c.P(side - wide / 2, 0, YardDeep); var b = c.P(side + wide / 2, 0, YardDeep + deep);
                Solid(Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.z, b.z), Mathf.Max(a.x, b.x), Mathf.Max(a.z, b.z)), top, MapBlock);
                // Fences you can't walk through, except by the gate and up the drive.
                if (fence != 3)
                {
                    float gate = side * 0.4f, drive = -Mathf.Sign(side) * (half - 2.0f);
                    void Fence(float x0, float x1) { if (x1 - x0 < 0.4f) return; var p = c.P(x0, 0, 0.1f); var q = c.P(x1, 0, 0.5f); Solids.Add(Rect.MinMaxRect(Mathf.Min(p.x, q.x), Mathf.Min(p.z, q.z), Mathf.Max(p.x, q.x), Mathf.Max(p.z, q.z))); }
                    if (side < 0) { Fence(-half + 0.2f, gate - 0.7f); Fence(gate + 0.7f, drive - 1.6f); } else { Fence(drive + 1.6f, gate - 0.7f); Fence(gate + 0.7f, half - 0.2f); }
                }
                if (i % 2 == 0) Palm(c.P(side > 0 ? half - 0.8f : -half + 0.8f, 0, 2.4f), 7 + seed % 3);
            }
        }

        /// One house and its yard. The origin is the front of the lot, in the middle of it.
        static void Cottage(Pen s, Pen f, Pen n, int kind, int seed, float side, float half, int fence)
        {
            // ---- the yard ----
            float gate = side * 0.4f, sgn = -Mathf.Sign(side), drive = sgn * (half - 2.0f);
            var paver = Sf("slabs", "#CFC6B4"); var pave = Sf("concrete", "#C2BCAF");
            Bit(s, pave, drive - 1.45f, drive + 1.45f, 0, 0.045f, -0.1f, YardDeep + 9.5f, false);
            if (n != null)
            {
                Bit(n, Sf("dirt", "#7C6A50"), drive - 0.02f, drive + 0.02f, 0.045f, 0.048f, 0, YardDeep + 9.4f); for (float z = 2; z < YardDeep + 9; z += 2.4f) Bit(n, Pt("#8F897C", 0.1f), drive - 1.45f, drive + 1.45f, 0.045f, 0.047f, z, z + 0.025f);
                for (int i = 0; i < 6; i++) Bit(n, paver, gate - 0.55f + i % 2 * 0.06f, gate + 0.55f + i % 2 * 0.06f, 0.02f, 0.055f, 0.05f + i * 0.72f, 0.65f + i * 0.72f);
                Mailbox(n, gate + 0.95f, -0.12f, seed % 3 == 0 ? "#2F6F86" : seed % 3 == 1 ? "#C4562F" : "#30343A");
            }
            if (fence != 3)
            {
                if (side < 0) { FrontFence(s, n, fence, -half + 0.2f, gate - 0.7f, 0.1f, seed); FrontFence(s, n, fence, gate + 0.7f, drive - 1.6f, 0.1f, seed); }
                else { FrontFence(s, n, fence, drive + 1.6f, gate - 0.7f, 0.1f, seed); FrontFence(s, n, fence, gate + 0.7f, half - 0.2f, 0.1f, seed); }
            }
            var board = Sf("boards", seed % 2 == 0 ? "#A98E6C" : "#8E8272");
            // The side fence between neighbors, and the one across the back.
            Bit(s, board, -half - 0.04f, -half + 0.04f, 0, 1.75f, YardDeep + 1, 25, false); Bit(s, board, -half, half, 0, 1.75f, 24.9f, 25, false);
            if (n != null)
            {
                string[] bloom = { "#E8567A", "#F3C64E", "#F6F0E6", "#B07CD8", "#F0803C" };
                float bed0 = side - 4.2f, bed1 = side + 4.2f;
                Bit(n, Sf("dirt", "#5E4A36"), bed0, gate - 0.8f, 0, 0.07f, YardDeep - 1.0f, YardDeep - 0.02f, false); Bit(n, Sf("dirt", "#5E4A36"), gate + 0.8f, bed1, 0, 0.07f, YardDeep - 1.0f, YardDeep - 0.02f, false);
                int j = 0;
                for (float x = bed0 + 0.5f; x < bed1; x += 0.95f, j++)
                {
                    if (Mathf.Abs(x - gate) < 1.1f) continue;
                    int h = (seed + j * 3) % 5;
                    if (h == 0) Agave(n, x, YardDeep - 0.55f, 0.75f, j + seed); else if (h == 1) Fern(PenOn(n, x, 0.05f, YardDeep - 0.5f, j * 40), 0.9f);
                    else Shrub(n, x, YardDeep - 0.5f, 0.36f + h % 2 * 0.08f, h == 2 ? "4F8A3C" : "6A9A4A", bloom[(seed + j) % 5], j + seed);
                }
                // One thing that tells you who lives here.
                float yard = side < 0 ? -half + 2.2f : half - 2.2f;
                switch (seed % 6)
                {
                    case 0: for (int i = 0; i < 3; i++) Surfboard(n, V(drive - sgn * 1.75f, 0.05f, YardDeep + 1.4f + i * 0.62f), Quaternion.Euler(0, sgn * 90, 0) * Quaternion.Euler(9, 0, 0), 2.1f + i % 2 * 0.4f, seed + i); break;
                    case 1: foreach (int e in new[] { -1, 1 }) DeckChair(n, yard + e * 0.75f, 2.0f, e * -14, seed + e); break;
                    case 2: Hammock(n, yard - 1.4f, yard + 1.4f, 2.1f); break;
                    case 3: Shrub(n, yard, 1.9f, 0.8f, "3F7A35", "#F08A3C", seed); Agave(n, yard + 1.4f, 1.3f, 0.95f, seed); break;
                    case 4: n.Cyl(Sf("concrete", "#CFC8BA"), yard, 0, 2.0f, 0.16f, 0.7f, 10, 0.1f); n.Cyl(Sf("concrete", "#CFC8BA"), yard, 0.7f, 2.0f, 0.12f, 0.12f, 14, 0.42f); n.K.Disc(Pt("#7FB4C4", 0.85f), n.P(yard, 0.8f, 2.0f), 0.38f, 14); break;
                    default: Bike(n.K, n.P(gate + 1.7f, 0.02f, 3.0f), n.Turn.eulerAngles.y + 80, seed % 4 == 1 ? "#3F9BA0" : "#E8694F"); break;
                }
                // Bins by the drive and a hose on the wall.
                foreach (int e in new[] { 0, 1 }) { float bx = drive + sgn * 1.0f, bz = YardDeep + 7.8f + e * 0.75f; Bit(n, Pt(e == 0 ? "#2F5F8A" : "#3C4247", 0.35f), bx - 0.27f, bx + 0.27f, 0.1f, 1.0f, bz - 0.3f, bz + 0.3f); Bit(n, Pt(e == 0 ? "#28527A" : "#2E3338", 0.35f), bx - 0.3f, bx + 0.3f, 1.0f, 1.07f, bz - 0.34f, bz + 0.33f); }
            }
            if (n != null) BackYard(PenOn(n, side, 0, 21.2f), seed);
            var sh = PenOn(s, side, 0, YardDeep); var fh = PenOn(f, side, 0, YardDeep); var nh = PenOn(n, side, 0, YardDeep);
            switch (kind)
            {
                case 0: Craftsman(sh, fh, nh, seed, gate - side); break;
                case 1: Spanish(sh, fh, nh, seed); break;
                case 2: Seaside(sh, fh, nh, seed); break;
                default: Modern(sh, fh, nh, seed); break;
            }
        }

        /// Behind the house: a pool, a fire bowl, a trampoline or a table and a grill.
        static void BackYard(Pen n, int seed)
        {
            int h = Mathf.Abs(seed) % 4; var stone = Sf("slabs", "#D6CCB8");
            if (h == 0) { Bit(n, stone, -3.4f, 3.4f, 0.02f, 0.1f, -1.5f, 2.4f); Bit(n, Pt("#2FA8C4", 0.88f), -2.8f, 2.8f, 0.1f, 0.115f, -0.9f, 1.7f); foreach (int e in new[] { -1, 1 }) n.Tube(Nickel, V(2.95f, 0.1f, e * 0.25f + 0.4f), V(2.65f, 0.75f, e * 0.25f + 0.4f), 0.02f, 6); Lounger(n, -3.9f, 0.6f, 180, "#F6F2E8"); }
            else if (h == 1) { n.K.Disc(stone, n.P(0, 0.05f, 0.4f), 2.2f, 24); n.Cyl(Sf("concrete", "#8C877E"), 0, 0.05f, 0.4f, 0.32f, 0.4f, 16, 0.5f); for (int i = 0; i < 4; i++) { float a = i * Mathf.PI / 2 + 0.6f; DeckChair(n, Mathf.Sin(a) * 1.5f, 0.4f + Mathf.Cos(a) * 1.5f, i * 90 + 34 + 0, seed + i); } }
            else if (h == 2) { n.K.Disc(Pt("#1E2226", 0.2f), n.P(0, 0.8f, 0.4f), 1.75f, 24); n.K.Ring(Pt("#2F6FC0", 0.4f), n.P(0, 0.72f, 0.4f), 1.95f, 0.1f, 24); n.K.Ring(Pt("#2F6FC0", 0.4f), n.P(0, 0.72f, 0.4f), 1.75f, 0.1f, 24, 0, 360, true); for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3; n.Tube(Nickel, V(Mathf.Cos(a) * 1.85f, 0, 0.4f + Mathf.Sin(a) * 1.85f), V(Mathf.Cos(a) * 1.85f, 2.4f, 0.4f + Mathf.Sin(a) * 1.85f), 0.025f, 6); } }
            else { Bit(n, Sf("planks", "#B08A60"), -2.4f, 2.4f, 0, 0.12f, -1.4f, 1.8f); Picnic(PenOn(n, -0.5f, 0.12f, 0.2f), 0, 0, 0, seed); Parasol(n, -0.5f, 0.2f, 2.3f, 1.5f, "#2FA7A0", "#F6F0E2", 0.12f); Bit(n, Pt("#22262B", 0.5f), 1.5f, 2.2f, 0.85f, 1.15f, 0.6f, 1.1f); foreach (float x in new[] { 1.55f, 2.15f }) Bit(n, Pt("#22262B", 0.5f), x - 0.02f, x + 0.02f, 0.12f, 0.85f, 0.65f, 1.05f); }
        }

        static HouseLook LookFor(string[] c, string set, float zoom = 1) => new HouseLook { Wall = Sf(set, c[0], zoom), Trim = Pt(c[1], 0.3f), Sash = Pt(c[1], 0.4f), Door = Pt(c[2], 0.5f), Shutter = Pt(c[3], 0.35f) };

        /// Shingled bungalow: a wide gable over a deep porch on stone piers.
        static void Craftsman(Pen s, Pen f, Pen n, int seed, float path)
        {
            var paint = CottagePaint[seed % 6]; var look = LookFor(paint, "siding"); look.Up = 2;
            var roof = Sf("shingle", seed % 2 == 0 ? "#5E5A54" : "#6B5648"); var stone = Sf("ashlar", "#A39683"); var deck = Sf("planks", "#9B8A74"); var gable = Sf("shingle", paint[0], 1.4f);
            const float fl = 0.5f, top = 3.4f, w = 4.5f, z0 = 2.5f, z1 = 12.1f;
            Bit(s, stone, -w - 0.04f, w + 0.04f, 0, fl, z0 - 0.04f, z1 + 0.04f, false); Bit(s, stone, -w, w, 0, fl - 0.06f, 0.08f, z0, false); Bit(s, deck, -w - 0.06f, w + 0.06f, fl - 0.06f, fl, 0, z0, false);
            Steps(s, Sf("concrete", "#B9B1A2"), -0.9f, 0.9f, fl, 0, 2);
            Pierced(WallPen(s, 0, -w, w, z0, z1), WallPen(f, 0, -w, w, z0, z1), WallPen(n, 0, -w, w, z0, z1), look, w * 2, fl, top, seed, new Hole(2.0f, 2.3f, 1.25f, 2.75f), new Hole(4.5f, 1.05f, fl, 2.65f, 1), new Hole(7.0f, 2.3f, 1.25f, 2.75f));
            foreach (int i in new[] { 1, 3 }) Pierced(WallPen(s, i, -w, w, z0, z1), WallPen(f, i, -w, w, z0, z1), WallPen(n, i, -w, w, z0, z1), look, z1 - z0, fl, top, seed + i, new Hole(1.9f, 1.2f, 1.35f, 2.75f), new Hole(4.9f, 1.8f, 1.35f, 2.75f), new Hole(7.8f, 0.9f, 1.7f, 2.75f));
            Pierced(WallPen(s, 2, -w, w, z0, z1), WallPen(f, 2, -w, w, z0, z1), WallPen(n, 2, -w, w, z0, z1), look, w * 2, fl, top, seed + 2, new Hole(2.2f, 1.4f, 1.35f, 2.75f), new Hole(6.2f, 2.2f, fl, 2.65f, 1));
            // The big front gable carries over the porch.
            Ridge(s, roof, gable, 0, top, z1 / 2 + 0.02f, z1, w * 2, 2.55f, 90, 0.55f);
            Bit(s, look.Trim, -w, w, top - 0.3f, top + 0.02f, 0, 0.22f); Sheet(s, Sf("boards", "#E9E2D2"), -w, w, top - 0.02f, top, 0.3f);
            if (s != null) s.Box(Sf("boards", "#E4DCCB"), 0, top - 0.02f, z0 / 2, w * 2, 0.03f, z0, true);
            // Barge boards down the slopes.
            foreach (int e in new[] { -1, 1 }) if (s != null) { var mid = s.P(e * (w + 0.55f) / 2, top + 2.55f / 2 - 0.16f - 0.1f, -0.56f); float len = Mathf.Sqrt((w + 0.55f) * (w + 0.55f) + 2.86f * 2.86f); s.K.Box(look.Trim, mid, V(len, 0.22f, 0.06f), s.Turn * Quaternion.Euler(0, 0, -e * Mathf.Atan2(2.86f, w + 0.55f) * Mathf.Rad2Deg), Vector2.one * 0.5f, true, true); }
            foreach (float x in new[] { -w + 0.35f, -1.5f, 1.5f, w - 0.35f }) { Bit(s, stone, x - 0.32f, x + 0.32f, fl, 1.35f, 0.04f, 0.68f, false); Bit(s, Sf("concrete", "#CFC7B8"), x - 0.37f, x + 0.37f, 1.35f, 1.43f, -0.01f, 0.73f); Taper(s, look.Trim, x, 0.36f, 1.43f, top - 0.3f, 0.42f, 0.3f); }
            foreach (int e in new[] { -1, 1 }) PorchRail(PenOn(s, 0, 0, 0), n, look.Trim, e < 0 ? -w + 0.67f : 1.82f, e < 0 ? -1.82f : w - 0.67f, fl, 0.36f, 0.8f, false);
            // Attic window under the peak, and the stone chimney.
            Bit(s, look.Trim, -0.75f, 0.75f, top + 0.6f, top + 1.45f, -0.05f, 0.02f); Bit(s, FarPane, -0.64f, 0.64f, top + 0.7f, top + 1.35f, -0.06f, 0.02f); foreach (float x in new[] { -0.22f, 0.22f }) Bit(s, look.Trim, x - 0.025f, x + 0.025f, top + 0.7f, top + 1.35f, -0.075f, 0);
            float cx = seed % 2 == 0 ? w + 0.25f : -w - 0.25f; Bit(s, stone, cx - 0.5f, cx + 0.5f, 0, 5.6f, 6.1f, 7.2f, false); Bit(s, Sf("concrete", "#A9A295"), cx - 0.58f, cx + 0.58f, 5.6f, 5.72f, 6.02f, 7.28f); s?.Cyl(Sf("rooftile", "#A65A3C", 3), cx, 5.72f, 6.65f, 0.16f, 0.35f, 10);
            if (n == null) return;
            // Rafter ends along the eaves, brackets under the peak, gutters.
            foreach (int e in new[] { -1, 1 })
            {
                for (float z = 0.1f; z < z1; z += 0.6f) n.Box(look.Trim, e * (w + 0.3f), top - 0.24f, z, 0.62f, 0.12f, 0.07f, true);
                n.K.Tube(look.Trim, n.P(e * (w + 0.6f), top - 0.3f, -0.5f), n.P(e * (w + 0.6f), top - 0.3f, z1 + 0.5f), 0.055f, 7); n.Tube(look.Trim, V(e * (w + 0.1f), top - 0.4f, z1 - 0.2f), V(e * (w + 0.1f), 0.2f, z1 - 0.2f), 0.04f);
                n.K.Tube(look.Trim, n.P(e * 2.9f, top + 0.45f, 0), n.P(e * 2.9f, top + 0.78f, -0.5f), 0.05f, 5);
            }
            // The porch: a swing on chains, a table, plants, a hanging basket.
            var wood = Sf("timber", "#9A6B42"); var chain = Pt("#5B5F64", 0.6f);
            Bit(n, wood, -3.6f, -2.0f, fl + 0.42f, fl + 0.48f, 1.25f, 1.75f); for (int i = 0; i < 3; i++) Bit(n, wood, -3.6f, -2.0f, fl + 0.6f + i * 0.14f, fl + 0.7f + i * 0.14f, 1.78f, 1.82f);
            foreach (float x in new[] { -3.55f, -2.05f }) { n.Tube(chain, V(x, fl + 0.48f, 1.3f), V(x, top - 0.03f, 1.5f), 0.01f, 4); n.Tube(chain, V(x, fl + 0.9f, 1.8f), V(x, top - 0.03f, 1.5f), 0.01f, 4); }
            foreach (int i in new[] { 0, 1 }) n.K.Box(Sf("weave", i == 0 ? "#D9714A" : "#F0E6D0"), n.P(-3.3f + i * 1.0f, fl + 0.65f, 1.68f), V(0.36f, 0.34f, 0.12f), n.Turn * Quaternion.Euler(-14, i * 12, 0), Vector2.one * 0.5f, true, true);
            RoundTable(PenOn(n, 2.5f, fl - 0.04f, 1.5f), "#B98A58", 0.3f); Chair(PenOn(n, 3.3f, fl - 0.04f, 1.5f, 70), "#A87A4A", Pt("#E9E4D8", 0.4f)); Cup(PenOn(n, 2.5f, fl - 0.04f, 1.5f), 0.08f, 0.756f, 0.05f);
            foreach (float x in new[] { -1.1f, 1.1f }) { n.Cyl(Sf("rooftile", "#B0603F", 3), x, fl, 0.35f, 0.15f, 0.3f, 12, 0.2f); Shrub(n, x, 0.35f, 0.24f, "4F8A3C", x < 0 ? "#E8567A" : "#F3C64E", seed, fl + 0.27f); }
            n.Tube(chain, V(0, top - 0.03f, 0.9f), V(0, top - 0.3f, 0.9f), 0.008f, 4); n.Ball(Shapes.Glow(Shapes.Hex("#FFE2B0")), 0, top - 0.45f, 0.9f, 0.1f); n.Cyl(Pt("#2B2E33", 0.4f), 0, top - 0.38f, 0.9f, 0.13f, 0.08f, 8, 0.05f);
        }

        /// White Spanish house: three arches across the porch, tiles on the roof, iron and bougainvillea.
        static void Spanish(Pen s, Pen f, Pen n, int seed)
        {
            string[] wash = { "#F4EBDB", "#F2DDC2", "#F6F1E6", "#EBC9A8" }; var look = LookFor(new[] { wash[seed % 4], "#7A5234", "#5B3A26", "#3E6B62" }, "stucco"); look.Sash = Pt("#5B3A26", 0.4f); look.Up = 3;
            var tile = Sf("rooftile", seed % 2 == 0 ? "#B9603C" : "#A9512F", 1.4f); var floor = Sf("tile", "#B8694A", 1.4f);
            const float fl = 0.25f, top = 3.5f, w = 4.8f, z0 = 2.4f, z1 = 11.8f;
            Bit(s, floor, -w, w, 0, fl, 0, z0, false); Bit(s, look.Wall, -w, w, 0, fl, z0, z1, false); Steps(s, floor, -1.1f, 1.1f, fl, 0, 1);
            Pierced(WallPen(s, 0, -w, w, z0, z1), WallPen(f, 0, -w, w, z0, z1), WallPen(n, 0, -w, w, z0, z1), look, w * 2, fl, top, seed, new Hole(1.75f, 1.5f, 1.0f, 2.6f), new Hole(4.8f, 1.15f, fl, 2.55f, 1), new Hole(7.85f, 1.5f, 1.0f, 2.6f));
            foreach (int i in new[] { 1, 3 }) Pierced(WallPen(s, i, -w, w, z0, z1), WallPen(f, i, -w, w, z0, z1), WallPen(n, i, -w, w, z0, z1), look, z1 - z0, fl, top, seed + i, new Hole(2.2f, 1.0f, 1.2f, 2.6f), new Hole(6.6f, 1.6f, 1.0f, 2.6f));
            Pierced(WallPen(s, 2, -w, w, z0, z1), WallPen(f, 2, -w, w, z0, z1), WallPen(n, 2, -w, w, z0, z1), look, w * 2, fl, top, seed + 2, new Hole(2.4f, 1.3f, 1.1f, 2.6f), new Hole(6.4f, 2.4f, fl, 2.6f, 1));
            // The arcade.
            if (s != null)
            {
                var front = PenOn(s, -w, 0, 0); Arches(front, look.Wall, look.Wall, 0, w * 2, fl, top, 0.36f, 2.35f, 1.75f, 1.75f, 4.8f, 7.85f);
                foreach (int e in new[] { 0, 1 }) { var sd = e == 0 ? WallPen(s, 1, -w, w, 0, z0) : WallPen(s, 3, -w, w, 0, z0); Arches(sd, look.Wall, look.Wall, 0, z0, fl, top, 0.36f, 1.4f, 1.9f, e == 0 ? 1.0f : 1.4f); }
                s.Box(Sf("timber", "#6B452B"), 0, top - 0.03f, z0 / 2, w * 2 - 0.2f, 0.04f, z0, true); for (int i = 0; i < 8; i++) s.Box(Sf("timber", "#5B3A26"), -w + 0.7f + i * 1.17f, top - 0.12f, z0 / 2, 0.12f, 0.16f, z0, true);
                s.K.Hip(tile, s.P(0, top, z1 / 2), w * 2, z1, 1.85f, s.Turn.eulerAngles.y, 0.5f);
                Bit(s, look.Trim, -w - 0.42f, w + 0.42f, top - 0.1f, top, -0.42f, z1 + 0.42f);
                // A round-topped chimney with a tile cap.
                Bit(s, look.Wall, 2.6f, 3.5f, top, top + 2.1f, 7.6f, 8.5f, false); Bit(s, tile, 2.5f, 3.6f, top + 2.1f, top + 2.22f, 7.5f, 8.6f); foreach (float x in new[] { 2.75f, 3.35f }) Bit(s, look.Wall, x - 0.08f, x + 0.08f, top + 2.22f, top + 2.5f, 7.7f, 8.4f); Bit(s, tile, 2.45f, 3.65f, top + 2.5f, top + 2.62f, 7.45f, 8.65f);
            }
            if (n == null) return;
            var iron = Pt("#232528", 0.45f);
            // Round tile ends along the front eave, exposed beams, iron grilles.
            for (float x = -w - 0.35f; x < w + 0.4f; x += 0.24f) n.K.Tube(tile, n.P(x, top + 0.03f, -0.56f), n.P(x, top + 0.2f, -0.1f), 0.085f, 6);
            foreach (float x in new[] { -3.05f, 3.05f }) { for (int i = 0; i < 7; i++) n.Tube(iron, V(x - 0.7f + i * 0.233f, 1.0f, z0 - 0.17f), V(x - 0.7f + i * 0.233f, 2.6f, z0 - 0.17f), 0.012f, 4); foreach (float y in new[] { 1.1f, 1.8f, 2.5f }) n.Tube(iron, V(x - 0.75f, y, z0 - 0.17f), V(x + 0.75f, y, z0 - 0.17f), 0.014f, 4); }
            Climber(n, seed % 2 == 0 ? -w + 0.2f : w - 0.2f, -0.05f, 3.2f, seed % 3 == 0 ? "#E0567A" : "#D93A8C", seed);
            foreach (float x in new[] { -1.55f, 1.55f }) { n.Cyl(Sf("rooftile", "#B86A44", 2), x, fl, 0.75f, 0.2f, 0.42f, 14, 0.27f); if (seed % 2 == 0) Agave(PenOn(n, x, fl + 0.38f, 0.75f), 0, 0, 0.6f, seed); else Shrub(n, x, 0.75f, 0.28f, "5B8B45", "#F6F0E6", seed, fl + 0.36f); }
            // A bench, a lantern in the middle arch, painted tiles on the steps.
            Bit(n, Sf("timber", "#7A4E2E"), -4.0f, -2.2f, fl + 0.4f, fl + 0.47f, 1.7f, 2.15f); foreach (float x in new[] { -3.9f, -2.3f }) Bit(n, Sf("timber", "#7A4E2E"), x - 0.04f, x + 0.04f, fl, fl + 0.4f, 1.75f, 2.1f);
            n.Tube(iron, V(0, top - 0.15f, 1.0f), V(0, top - 0.55f, 1.0f), 0.01f, 4); n.Cyl(Shapes.Glow(Shapes.Hex("#FFDCA0")), 0, top - 0.95f, 1.0f, 0.09f, 0.3f, 6); n.Cyl(iron, 0, top - 0.65f, 1.0f, 0.15f, 0.14f, 6, 0.02f);
            string[] glaze = { "#2F6F9F", "#F2C14E", "#F4EFE4", "#3F8F6B" }; for (int i = 0; i < 11; i++) Bit(n, Pt(glaze[i % 4], 0.7f), -1.08f + i * 0.197f, -0.9f + i * 0.197f, 0.02f, 0.11f, -0.31f, -0.295f);
        }

        /// Two storeys of clapboard in an ice cream color: porch below, balcony above, shutters.
        static void Seaside(Pen s, Pen f, Pen n, int seed)
        {
            var paint = SeasidePaint[seed % 6]; var look = LookFor(paint, "siding"); look.Up = 2; look.Across = 2;
            var roof = Sf("shingle", seed % 2 == 0 ? "#7E858A" : "#5B6A74"); var deck = Sf("planks", "#B9AD9A"); var white = look.Trim;
            const float fl = 0.6f, mid = 3.5f, top = 6.4f, w = 4.2f, z0 = 2.2f, z1 = 11.2f;
            for (int i = -3; i <= 3; i++) Bit(s, Sf("concrete", "#A9A295"), i * 1.35f - 0.15f, i * 1.35f + 0.15f, 0, fl, 0.1f, 0.4f, false);
            Bit(s, Pt("#3B3F42", 0.1f), -w + 0.05f, w - 0.05f, 0, fl - 0.12f, 0.6f, z1, false); Bit(s, deck, -w - 0.05f, w + 0.05f, fl - 0.12f, fl, 0, z0, false); Steps(s, deck, -0.2f, 1.8f, fl, 0, 3);
            Pierced(WallPen(s, 0, -w, w, z0, z1), WallPen(f, 0, -w, w, z0, z1), WallPen(n, 0, -w, w, z0, z1), look, w * 2, fl, mid, seed, new Hole(2.2f, 1.9f, 1.3f, 2.95f), new Hole(5.0f, 1.05f, fl, 2.8f, 1), new Hole(7.1f, 1.0f, 1.3f, 2.95f));
            Pierced(WallPen(s, 0, -w, w, z0, z1), WallPen(f, 0, -w, w, z0, z1), WallPen(n, 0, -w, w, z0, z1), look, w * 2, mid, top, seed + 4, new Hole(2.2f, 2.1f, mid + 0.12f, mid + 2.3f, 1), new Hole(6.2f, 1.2f, mid + 0.8f, mid + 2.3f));
            foreach (int i in new[] { 1, 3 }) foreach (float y in new[] { fl, mid }) Pierced(WallPen(s, i, -w, w, z0, z1), WallPen(f, i, -w, w, z0, z1), WallPen(n, i, -w, w, z0, z1), look, z1 - z0, y, y < 1 ? mid : top, seed + i, new Hole(2.0f, 1.1f, (y < 1 ? 0.7f : mid) + 0.75f, (y < 1 ? 0.7f : mid) + 2.25f), new Hole(6.8f, 1.1f, (y < 1 ? 0.7f : mid) + 0.75f, (y < 1 ? 0.7f : mid) + 2.25f));
            foreach (float y in new[] { fl, mid }) Pierced(WallPen(s, 2, -w, w, z0, z1), WallPen(f, 2, -w, w, z0, z1), WallPen(n, 2, -w, w, z0, z1), look, w * 2, y, y < 1 ? mid : top, seed + 2, new Hole(2.2f, 1.2f, (y < 1 ? 0.7f : mid) + 0.75f, (y < 1 ? 0.7f : mid) + 2.25f), new Hole(6.0f, 1.2f, (y < 1 ? 0.7f : mid) + 0.75f, (y < 1 ? 0.7f : mid) + 2.25f));
            foreach (int e in new[] { -1, 1 }) Bit(s, white, e * w - 0.09f, e * w + 0.09f, fl, top, z0 - 0.04f, z0 + 0.1f);
            Bit(s, white, -w - 0.04f, w + 0.04f, mid - 0.1f, mid + 0.12f, z0 - 0.05f, z1 + 0.04f);
            // Balcony over the porch.
            Bit(s, deck, -w - 0.05f, w + 0.05f, mid - 0.06f, mid + 0.06f, 0, z0); Bit(s, white, -w - 0.08f, w + 0.08f, mid - 0.28f, mid - 0.06f, -0.03f, 0.12f);
            foreach (float x in new[] { -w + 0.12f, -1.0f, 2.1f, w - 0.12f }) { Bit(s, white, x - 0.08f, x + 0.08f, fl, mid - 0.28f, 0, 0.16f); foreach (int e in new[] { -1, 1 }) if (s != null && Mathf.Abs(x + e * 0.4f) < w) s.K.Box(white, s.P(x + e * 0.24f, mid - 0.44f, 0.08f), V(0.44f, 0.07f, 0.07f), s.Turn * Quaternion.Euler(0, 0, e * 45), Vector2.one, true, true); }
            PorchRail(s, n, white, -w, w, mid + 0.06f, 0.08f); PorchRail(s, n, white, -w, -1.0f, fl, 0.08f, 0.85f, false); PorchRail(s, n, white, 2.1f, w, fl, 0.08f, 0.85f, false);
            foreach (int e in new[] { -1, 1 }) { var q = PenOn(s, e * w, 0, 0, 90); var qn = PenOn(n, e * w, 0, 0, 90); PorchRail(q, qn, white, -z0, -0.1f, mid + 0.06f, 0, 0.9f, false); PorchRail(q, qn, white, -z0, -0.1f, fl, 0, 0.85f, false); }
            // Gable to the street, fish-scale shingles in the peak and a round window.
            Ridge(s, roof, Sf("shingle", paint[0], 2), 0, top, (z0 + z1) / 2, z1 - z0, w * 2, 2.2f, 90, 0.45f);
            foreach (int e in new[] { -1, 1 }) if (s != null) { float len = Mathf.Sqrt((w + 0.45f) * (w + 0.45f) + 2.43f * 2.43f); s.K.Box(white, s.P(e * (w + 0.45f) / 2, top + 1.1f - 0.24f, z0 - 0.46f), V(len, 0.2f, 0.05f), s.Turn * Quaternion.Euler(0, 0, -e * Mathf.Atan2(2.43f, w + 0.45f) * Mathf.Rad2Deg), Vector2.one, true, true); }
            if (s != null) { s.K.Tube(white, s.P(0, top + 0.95f, z0 - 0.06f), s.P(0, top + 0.95f, z0 + 0.1f), 0.42f, 18); s.K.Tube(FarPane, s.P(0, top + 0.95f, z0 - 0.07f), s.P(0, top + 0.95f, z0 + 0.1f), 0.33f, 18); }
            if (n == null) return;
            // Shutters beside the street windows.
            void Shutters(float x, float half, float y0, float y1)
            {
                foreach (int e in new[] { -1, 1 }) { float c = -w + x + e * (half + 0.34f); Bit(n, look.Shutter, c - 0.2f, c + 0.2f, y0, y1, z0 - 0.055f, z0 - 0.01f); for (float y = y0 + 0.1f; y < y1 - 0.06f; y += 0.085f) n.Box(look.Shutter, c, y, z0 - 0.062f, 0.32f, 0.04f, 0.02f, true); }
            }
            Shutters(6.2f, 0.6f, mid + 0.8f, mid + 2.3f); Shutters(7.1f, 0.5f, 1.3f, 2.95f);
            // Two rockers and a table below; chairs, a line of towels and a flag above.
            foreach (int e in new[] { 0, 1 }) DeckChair(PenOn(n, -3.3f + e * 1.3f, fl, 1.2f), 0, 0, e == 0 ? 10 : -12, seed + e);
            foreach (int e in new[] { 0, 1 }) DeckChair(PenOn(n, 1.0f + e * 1.4f, mid + 0.06f, 1.2f), 0, 0, e == 0 ? 8 : -10, seed + 3 + e);
            for (int i = 0; i < 3; i++) Bit(n, Sf("weave", BoardPaints[(seed + i * 2) % 8]), -3.7f + i * 0.85f, -3.1f + i * 0.85f, mid + 0.35f, mid + 1.0f, 0.0f, 0.02f);
            n.Tube(white, V(w - 0.1f, mid + 0.9f, 0.05f), V(w + 0.5f, mid + 2.2f, -0.8f), 0.02f, 6);
            var fm = Sf("weave", BoardPaints[(seed + 1) % 8]); n.K.Quad(fm, n.P(w + 0.2f, mid + 1.55f, -0.37f), n.P(w + 0.5f, mid + 2.2f, -0.8f), n.P(w + 0.52f, mid + 1.35f, -0.86f), n.P(w + 0.24f, mid + 0.75f, -0.42f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); n.K.Quad(fm, n.P(w + 0.24f, mid + 0.75f, -0.42f), n.P(w + 0.52f, mid + 1.35f, -0.86f), n.P(w + 0.5f, mid + 2.2f, -0.8f), n.P(w + 0.2f, mid + 1.55f, -0.37f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
            foreach (float x in new[] { -0.35f, 1.95f }) { n.Cyl(Sf("concrete", "#D8D2C6"), x, fl, 0.35f, 0.14f, 0.32f, 12, 0.2f); Shrub(n, x, 0.35f, 0.26f, "5B8B45", "#F08AA8", seed, fl + 0.28f); }
        }

        /// New money: a cedar box sitting across a white one, a glass corner, a roof deck.
        static void Modern(Pen s, Pen f, Pen n, int seed)
        {
            var look = new HouseLook { Wall = Sf("stucco", "#F3F1EC"), Trim = Pt("#2B2E32", 0.45f), Sash = Pt("#24272B", 0.5f), Door = Sf("timber", "#A8673A"), Shutter = Pt("#24272B"), Up = 1 };
            var up = new HouseLook { Wall = Sf("boards", seed % 2 == 0 ? "#B07A4C" : "#8F8A80"), Trim = look.Trim, Sash = look.Sash, Door = look.Door, Up = 1 };
            const float w = 4.8f, mid = 3.2f, top = 6.2f, z0 = 1.6f, z1 = 12.2f;
            Pierced(WallPen(s, 0, -w, w, z0, z1), WallPen(f, 0, -w, w, z0, z1), WallPen(n, 0, -w, w, z0, z1), look, w * 2, 0, mid, seed, new Hole(2.1f, 3.0f, 0.12f, 2.65f, 3), new Hole(4.75f, 1.2f, 0.1f, 2.65f, 1), new Hole(7.6f, 3.2f, 0.02f, 2.55f, 2));
            foreach (int i in new[] { 1, 3 }) Pierced(WallPen(s, i, -w, w, z0, z1), WallPen(f, i, -w, w, z0, z1), WallPen(n, i, -w, w, z0, z1), look, z1 - z0, 0, mid, seed + i, new Hole(2.6f, 2.6f, 1.9f, 2.6f), new Hole(7.4f, 2.4f, 0.4f, 2.6f, 3));
            Pierced(WallPen(s, 2, -w, w, z0, z1), WallPen(f, 2, -w, w, z0, z1), WallPen(n, 2, -w, w, z0, z1), look, w * 2, 0, mid, seed + 2, new Hole(3.2f, 4.4f, 0.12f, 2.65f, 3), new Hole(7.8f, 1.4f, 1.2f, 2.6f));
            // The upper box hangs out over the door.
            const float ux0 = -4.8f, ux1 = 2.6f, uz0 = 0.0f, uz1 = 9.4f;
            Pierced(WallPen(s, 0, ux0, ux1, uz0, uz1), WallPen(f, 0, ux0, ux1, uz0, uz1), WallPen(n, 0, ux0, ux1, uz0, uz1), up, ux1 - ux0, mid, top, seed + 5, new Hole(3.7f, 6.2f, mid + 0.35f, mid + 2.6f, 3));
            foreach (int i in new[] { 1, 3 }) Pierced(WallPen(s, i, ux0, ux1, uz0, uz1), WallPen(f, i, ux0, ux1, uz0, uz1), WallPen(n, i, ux0, ux1, uz0, uz1), up, uz1 - uz0, mid, top, seed + i, new Hole(i == 1 ? 7.6f : 1.8f, 2.6f, mid + 0.35f, mid + 2.6f, 3), new Hole(i == 1 ? 9.05f : 6.6f, i == 1 ? 0.2f : 1.4f, mid + 1.0f, mid + 2.4f));
            Pierced(WallPen(s, 2, ux0, ux1, uz0, uz1), WallPen(f, 2, ux0, ux1, uz0, uz1), WallPen(n, 2, ux0, ux1, uz0, uz1), up, ux1 - ux0, mid, top, seed + 7, new Hole(3.6f, 2.4f, mid + 0.1f, mid + 2.4f, 1));
            if (s != null) { s.Box(Sf("boards", "#C08A58"), (ux0 + ux1) / 2, mid - 0.02f, z0 / 2, ux1 - ux0, 0.04f, z0, true); }
            Bit(s, look.Trim, ux0 - 0.05f, ux1 + 0.05f, mid - 0.04f, mid + 0.1f, uz0 - 0.05f, uz0 + 0.05f); Bit(s, look.Trim, ux0 - 0.06f, ux1 + 0.06f, top, top + 0.16f, uz0 - 0.06f, uz1 + 0.06f);
            Bit(s, Sf("planks", "#B49873"), ux1 + 0.08f, w - 0.1f, mid, mid + 0.06f, z0 + 0.1f, z1 - 0.1f, false); Bit(s, Sf("gravel", "#9A958A"), ux0 + 0.1f, w, mid, mid + 0.05f, uz1, z1 - 0.1f, false); Bit(s, look.Trim, -w - 0.04f, w + 0.04f, mid - 0.02f, mid + 0.14f, z0 - 0.04f, z0 + 0.1f);
            foreach (int e in new[] { -1, 1 }) Bit(s, look.Trim, e < 0 ? -w - 0.04f : w - 0.06f, e < 0 ? -w + 0.06f : w + 0.04f, mid - 0.02f, mid + 0.14f, z0, z1 + 0.04f);
            foreach (float x in new[] { ux0 + 0.12f, -0.4f }) Bit(s, look.Trim, x - 0.05f, x + 0.05f, 0, mid, 0.08f, 0.18f, false);
            // Solar panels on the top roof.
            if (s != null) for (int i = 0; i < 6; i++) s.K.Box(Pt("#1C2A44", 0.8f), s.P(ux0 + 1.3f + i % 3 * 1.75f, top + 0.5f, 3 + i / 3 * 2.4f), V(1.65f, 0.05f, 1.05f), s.Turn * Quaternion.Euler(-16, 0, 0), Vector2.one, true, true);
            if (n == null) return;
            // Glass rail, loungers and lights on the roof deck.
            Bit(n, Pane, ux1 + 0.15f, w - 0.08f, mid + 0.1f, mid + 1.05f, z0 + 0.03f, z0 + 0.045f); Bit(n, look.Trim, ux1 + 0.1f, w, mid + 1.05f, mid + 1.1f, z0, z0 + 0.07f); var q = PenOn(n, w, 0, 0, 90); Bit(q, Pane, -z1, -z0, mid + 0.1f, mid + 1.05f, -0.05f, -0.035f); Bit(q, look.Trim, -z1, -z0, mid + 1.05f, mid + 1.1f, -0.08f, -0.01f);
            Lounger(n, ux1 + 1.1f, 4.4f, 180, "#E7DFCF", false, mid + 0.06f); Lounger(n, ux1 + 1.1f, 7.6f, 180, "#E7DFCF", false, mid + 0.06f);
            foreach (float z in new[] { 2.2f, 10.2f }) Bit(n, look.Trim, w - 0.2f, w - 0.14f, mid, mid + 2.7f, z, z + 0.06f);
            BulbString(n.K, n.P(w - 0.17f, mid + 2.65f, 2.2f), n.P(w - 0.17f, mid + 2.65f, 10.2f), 0.35f); BulbString(n.K, n.P(w - 0.17f, mid + 2.65f, 2.2f), n.P(ux1, top, 5.2f), 0.2f);
            // Slats by the door, tall planters, big house numbers.
            for (int i = 0; i < 9; i++) Bit(n, up.Wall, 0.72f + i * 0.09f, 0.77f + i * 0.09f, 0, mid, z0 - 0.1f, z0 - 0.03f, false);
            foreach (float x in new[] { -4.4f, 1.9f }) { Bit(n, Pt("#33373B", 0.4f), x - 0.3f, x + 0.3f, 0, 0.6f, 0.5f, 1.1f, false); Agave(PenOn(n, x, 0.58f, 0.8f), 0, 0, 0.8f, seed); }
            n.Box(Shapes.Glow(Shapes.Hex("#FFE2B4")), 0, mid - 0.05f, 0.9f, 1.2f, 0.02f, 0.05f, true);
        }

        /// A low slatted beach chair.
        static void DeckChair(Pen p, float x, float z, float yaw, int seed)
        {
            if (p == null) return;
            var q = PenOn(p, x, 0, z, yaw); var m = Pt(new[] { "#F4F2EC", "#3F9BA0", "#F0B53C", "#E8694F", "#5C86B8" }[Mathf.Abs(seed) % 5], 0.35f);
            for (int i = 0; i < 5; i++) { q.K.Box(m, q.P(-0.22f + i * 0.11f, 0.66f, 0.3f), V(0.095f, 0.78f + (2 - Mathf.Abs(i - 2)) * 0.05f, 0.025f), q.Turn * Quaternion.Euler(18, 0, 0), Vector2.one, true, true); }
            for (int i = 0; i < 5; i++) q.K.Box(m, q.P(0, 0.34f - i * 0.018f + 0.02f, -0.3f + i * 0.115f), V(0.54f, 0.025f, 0.1f), q.Turn, Vector2.one, true, true);
            foreach (int e in new[] { -1, 1 }) { Bit(q, m, e * 0.35f - 0.06f, e * 0.35f + 0.06f, 0.55f, 0.58f, -0.42f, 0.32f); Bit(q, m, e * 0.31f - 0.02f, e * 0.31f + 0.02f, 0, 0.55f, -0.36f, -0.28f); q.K.Box(m, q.P(e * 0.29f, 0.17f, 0.05f), V(0.03f, 0.1f, 0.9f), q.Turn * Quaternion.Euler(16, 0, 0), Vector2.one, true, true); }
        }

        static void Hammock(Pen p, float x0, float x1, float z)
        {
            var w = Sf("timber", "#8A6242"); foreach (float x in new[] { x0, x1 }) p.Tube(w, V(x, 0, z), V(x + (x < (x0 + x1) / 2 ? -0.15f : 0.15f), 1.5f, z), 0.05f, 7);
            const int N = 10; float len = x1 - x0; float Y(float t) => 1.35f - 0.85f * 4 * t * (1 - t);
            for (int i = 0; i < N; i++)
            {
                float a = i / (float)N, b = (i + 1) / (float)N, ha = 0.42f * Mathf.Sin(Mathf.Clamp01(a) * Mathf.PI) + 0.03f, hb = 0.42f * Mathf.Sin(Mathf.Clamp01(b) * Mathf.PI) + 0.03f; var m = Sf("weave", i % 2 == 0 ? "#F1E8D4" : "#D9714A");
                Vector3 p0 = p.P(x0 + a * len, Y(a) + ha * 0.3f, z - ha), p1 = p.P(x0 + a * len, Y(a) + ha * 0.3f, z + ha), p2 = p.P(x0 + b * len, Y(b) + hb * 0.3f, z + hb), p3 = p.P(x0 + b * len, Y(b) + hb * 0.3f, z - hb);
                p.K.Quad(m, p0, p1, p2, p3, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); p.K.Quad(m, p3, p2, p1, p0, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
            }
        }

        // ---------- The middle of the block ----------

        /// The alley behind the houses: gravel, bins, a hoop, a washing line.
        static void BackLane(Pen n, float len, float wide, int seed)
        {
            if (n == null) return;
            for (float x = -len / 2 + 6; x < len / 2 - 4; x += 14.7f)
            {
                int h = (seed + Mathf.RoundToInt(x)) % 4; h = Mathf.Abs(h);
                if (h == 0) { n.Tube(Pt("#5B6066", 0.5f), V(x, 0, wide / 2 - 0.3f), V(x, 3.0f, wide / 2 - 0.3f), 0.05f, 8); Bit(n, Pt("#F4F2EC", 0.4f), x - 0.6f, x + 0.6f, 2.8f, 3.6f, wide / 2 - 0.65f, wide / 2 - 0.6f); n.K.Ring(Pt("#E0602E", 0.5f), n.P(x, 2.95f, wide / 2 - 0.9f), 0.23f, 0.02f, 14); }
                else if (h == 1) { foreach (float d in new[] { 0f, 4f }) n.Tube(Pt("#8D9298", 0.5f), V(x + d, 0, -wide / 2 + 0.6f), V(x + d, 2.1f, -wide / 2 + 0.6f), 0.03f, 6); n.Tube(Pt("#E9E6DE"), V(x, 2.05f, -wide / 2 + 0.6f), V(x + 4, 2.05f, -wide / 2 + 0.6f), 0.008f, 4); for (int i = 0; i < 5; i++) Bit(n, Sf("weave", BoardPaints[(i + seed) % 8]), x + 0.3f + i * 0.75f, x + 0.85f + i * 0.75f, 1.2f + i % 2 * 0.2f, 2.05f, -wide / 2 + 0.59f, -wide / 2 + 0.61f); }
                else foreach (int e in new[] { 0, 1, 2 }) { float bx = x + e * 0.75f; Bit(n, Pt(e == 1 ? "#2F5F8A" : e == 2 ? "#3F7A4C" : "#3C4247", 0.35f), bx - 0.28f, bx + 0.28f, 0.1f, 1.0f, wide / 2 - 0.95f, wide / 2 - 0.35f); Bit(n, Pt("#2E3338", 0.35f), bx - 0.31f, bx + 0.31f, 1.0f, 1.07f, wide / 2 - 1.0f, wide / 2 - 0.32f); }
            }
        }

        void SurfBlock(Rect inner, int k, bool surf)
        {
            var kit = new Kit { Chart = true }; var fronts = OpenFronts(inner);
            CottageRow(kit, fronts, inner, false, k); CottageRow(kit, fronts, inner, true, k);
            var c = inner.center; float wide = inner.height - 50.2f;
            var mid = Rect.MinMaxRect(inner.xMin, c.y - wide / 2, inner.xMax, c.y + wide / 2);
            if (wide < 12) { kit.Ground(Sf("gravel", "#A69C8A"), mid, 0.035f); fronts.Details.Add(d => BackLane(PenAt(d, V(c.x, 0, c.y)), inner.width, wide, k)); }
            else
            {
                if (k == 2) SkatePark(kit, fronts, mid); else TruckYard(kit, fronts, mid);
                float off = k == 2 ? 50 : 44; HoopCourt(kit, fronts, V(c.x - off, 0, c.y)); GardenPlots(kit, fronts, V(c.x + off, 0, c.y));
                fronts.Details.Add(d => { var n = PenAt(d, V(c.x, 0, c.y)); foreach (int e in new[] { -1, 1 }) for (float x = -inner.width / 2 + 3; x < inner.width / 2 - 2; x += 3.7f) Shrub(n, x, e * (wide / 2 - 0.8f), 0.55f + Mathf.Abs(x * 7 % 3) * 0.08f, "5B8B45", (int)x % 3 == 0 ? "#F08A3C" : null, (int)x); });
            }
            CloseFronts(fronts, kit, "Surf Town " + k);
        }

        /// A painted half court with a hoop at each end.
        void HoopCourt(Kit k, CityFronts fronts, Vector3 at)
        {
            var s = PenAt(k, at); var r = new Rect(at.x - 11, at.z - 6.5f, 22, 13); k.Ground(Pt("#2F7F86", 0.2f), r, 0.04f); Map.Add((r, Shapes.Hex("#2F7F86"), 3)); var line = Pt("#F4F1E8", 0.2f); var sun = Pt("#F0A13C", 0.2f);
            void Line(float x0, float x1, float z0, float z1) => Bit(s, line, x0, x1, 0.04f, 0.046f, z0, z1);
            Line(-10.6f, 10.6f, -6.2f, -6.12f); Line(-10.6f, 10.6f, 6.12f, 6.2f); Line(-10.6f, -10.52f, -6.2f, 6.2f); Line(10.52f, 10.6f, -6.2f, 6.2f); Line(-0.04f, 0.04f, -6.2f, 6.2f);
            k.Disc(sun, at + Vector3.up * 0.044f, 1.8f, 32); k.Ring(line, at + Vector3.up * 0.04f, 1.8f, 0.008f, 32);
            foreach (int e in new[] { -1, 1 })
            {
                Bit(s, sun, e < 0 ? -10.52f : 5.4f, e < 0 ? -5.4f : 10.52f, 0.04f, 0.043f, -1.8f, 1.8f); Line(e * 5.4f - 0.04f, e * 5.4f + 0.04f, -1.8f, 1.8f); foreach (float z in new[] { -1.8f, 1.8f }) Line(e < 0 ? -10.52f : 5.4f, e < 0 ? -5.4f : 10.52f, z - 0.04f, z + 0.04f);
                var steel = Pt("#2B3034", 0.5f); s.Tube(steel, V(e * 11.3f, 0, 0), V(e * 11.3f, 3.0f, 0), 0.09f, 10); s.Tube(steel, V(e * 11.3f, 2.95f, 0), V(e * 9.75f, 3.3f, 0), 0.06f, 8); Solids.Add(new Rect(at.x + e * 11.3f - 0.2f, at.z - 0.2f, 0.4f, 0.4f));
                Bit(s, Pt("#F4F4F0", 0.5f), e * 9.7f - 0.03f, e * 9.7f + 0.03f, 2.95f, 4.0f, -0.9f, 0.9f); Bit(s, Pt("#E0602E", 0.4f), e * 9.66f - 0.032f, e * 9.66f + 0.032f, 3.15f, 3.2f, -0.3f, 0.3f); Bit(s, Pt("#E0602E", 0.4f), e * 9.66f - 0.032f, e * 9.66f + 0.032f, 3.6f, 3.65f, -0.3f, 0.3f);
            }
            fronts.Details.Add(d =>
            {
                var n = PenAt(d, at);
                foreach (int e in new[] { -1, 1 })
                {
                    var c = V(e * 9.4f, 3.05f, 0); const int N = 14; var rim = Pt("#E0602E", 0.6f); var net = Pt("#F4F1E8", 0.2f);
                    for (int i = 0; i < N; i++) { float a = i * Mathf.PI * 2 / N, b = (i + 1) * Mathf.PI * 2 / N; n.Tube(rim, c + V(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.23f, c + V(Mathf.Cos(b), 0, Mathf.Sin(b)) * 0.23f, 0.012f, 5); n.Tube(net, c + V(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.23f, c + V(Mathf.Cos(b), -2.8f, Mathf.Sin(b)) * 0.14f, 0.004f, 3); n.Tube(net, c + V(Mathf.Cos(b), 0, Mathf.Sin(b)) * 0.23f, c + V(Mathf.Cos(a), -2.8f, Mathf.Sin(a)) * 0.14f, 0.004f, 3); }
                    Bench(n, e * 4, -7.1f, 180);
                }
                n.Ball(Pt("#C8662E", 0.3f), 2.5f, 0.17f, 1.4f, 0.12f, 12); n.Ball(Pt("#C8662E", 0.3f), -6.6f, 0.17f, -2.4f, 0.12f, 12);
            });
        }

        /// The neighbors' vegetable beds, with a shed and a row of sunflowers.
        void GardenPlots(Kit k, CityFronts fronts, Vector3 at)
        {
            var s = PenAt(k, at); var frame = Sf("timber", "#8E6B48"); var soil = Sf("dirt", "#5A4633"); k.Ground(Sf("gravel", "#C2B8A2"), new Rect(at.x - 10, at.z - 6.5f, 20, 13), 0.034f); Map.Add((new Rect(at.x - 10, at.z - 6.5f, 20, 13), Shapes.Hex("#8FB56A"), 3));
            for (int i = 0; i < 8; i++)
            {
                float x = -7.6f + i % 4 * 3.9f, z = i < 4 ? -3.4f : 1.0f;
                Bit(s, soil, x - 1.4f, x + 1.4f, 0.03f, 0.38f, z - 0.75f, z + 0.75f); foreach (int e in new[] { -1, 1 }) { Bit(s, frame, x - 1.5f, x + 1.5f, 0.03f, 0.45f, z + e * 0.8f - 0.05f, z + e * 0.8f + 0.05f); Bit(s, frame, x + e * 1.45f - 0.05f, x + e * 1.45f + 0.05f, 0.03f, 0.45f, z - 0.75f, z + 0.75f); }
                Solids.Add(new Rect(at.x + x - 1.5f, at.z + z - 0.85f, 3, 1.7f));
            }
            // The shed.
            Bit(s, Sf("siding", "#7FA0A6"), 5.6f, 8.8f, 0, 2.3f, 3.6f, 5.9f, false); Ridge(s, Sf("shingle", "#5E5A54"), Sf("siding", "#7FA0A6"), 7.2f, 2.3f, 4.75f, 2.3f, 3.2f, 0.9f, 90, 0.2f); Bit(s, Pt("#F4F1E8", 0.3f), 6.6f, 7.8f, 0, 2.0f, 3.55f, 3.6f, false); Bit(s, Pt("#C4562F", 0.3f), 6.7f, 7.7f, 0.05f, 1.9f, 3.53f, 3.6f, false);
            Solids.Add(new Rect(at.x + 5.6f, at.z + 3.6f, 3.2f, 2.3f));
            fronts.Details.Add(d =>
            {
                var n = PenAt(d, at); var stake = Sf("timber", "#B98A58");
                for (int i = 0; i < 8; i++)
                {
                    float x = -7.6f + i % 4 * 3.9f, z = i < 4 ? -3.4f : 1.0f; int crop = i * 3 % 5;
                    for (int j = 0; j < 6; j++)
                    {
                        float cx = x - 1.1f + j * 0.44f;
                        if (crop == 0) { n.Tube(stake, V(cx, 0.38f, z), V(cx, 1.7f, z), 0.012f, 4); Shrub(n, cx, z, 0.2f, "4E8038", null, j, 0.45f); Shrub(n, cx, z, 0.16f, "5B9040", null, j + 2, 0.85f); foreach (int e in new[] { -1, 1 }) n.Ball(Pt("#D8382A", 0.6f), cx + e * 0.13f, 0.75f + j % 3 * 0.12f, z - 0.15f, 0.045f, 7); }
                        else if (crop == 1) foreach (float o in new[] { -0.35f, 0.3f }) Shrub(n, cx, z + o, 0.17f, "8CB85A", null, j, 0.36f);
                        else if (crop == 2) foreach (float o in new[] { -0.35f, 0.3f }) { Shrub(n, cx, z + o, 0.13f, "4E8038", null, j, 0.37f); n.Ball(Pt("#E07A2A", 0.4f), cx, 0.41f, z + o - 0.16f, 0.06f, 8); }
                        else if (crop == 3) foreach (float o in new[] { -0.4f, 0, 0.4f }) Fern(PenOn(n, cx, 0.36f, z + o, j * 50), 0.6f);
                        else Shrub(n, cx, z, 0.22f, "5B8B45", new[] { "#E8567A", "#F3C64E", "#B07CD8" }[j % 3], j, 0.36f);
                    }
                }
                for (int i = 0; i < 9; i++)
                {
                    float x = -9.2f + i * 1.5f, h = 1.7f + i * 5 % 4 * 0.16f; n.Tube(Pt("#5E8A3C", 0.2f), V(x, 0, 5.6f), V(x + 0.05f, h, 5.5f), 0.018f, 5); var c = n.P(x + 0.05f, h, 5.42f); var o = Vector2.zero;
                    for (int j = 0; j < 14; j++) { float a = j * Mathf.PI / 7; var r = n.Turn * V(Mathf.Cos(a), Mathf.Sin(a), 0); var u = n.Turn * V(-Mathf.Sin(a), Mathf.Cos(a), 0) * 0.035f; d.Quad(Pt("#F5BE2E", 0.3f), c + r * 0.08f - u, c + r * 0.08f + u, c + r * 0.22f + u * 0.3f, c + r * 0.22f - u * 0.3f, o, o, o, o); d.Quad(Pt("#F5BE2E", 0.3f), c + r * 0.22f - u * 0.3f, c + r * 0.22f + u * 0.3f, c + r * 0.08f + u, c + r * 0.08f - u, o, o, o, o); }
                    n.Tube(Pt("#4A3018", 0.2f), V(x + 0.05f, h, 5.44f), V(x + 0.05f, h, 5.39f), 0.1f, 12); foreach (float y in new[] { 0.6f, 1.05f }) foreach (int e in new[] { -1, 1 }) { var l = n.P(x, y, 5.56f); var t = n.P(x + e * 0.32f, y + 0.02f, 5.5f); var w = Vector3.up * 0.09f; d.Quad(Pt("#5E8A3C", 0.2f), l, (l + t) / 2 + w, t, (l + t) / 2 - w, o, o, o, o); d.Quad(Pt("#5E8A3C", 0.2f), l, (l + t) / 2 - w, t, (l + t) / 2 + w, o, o, o, o); }
                }
                Picnic(n, 0.5f, 4.4f, 0, 1); foreach (float x in new[] { 9.3f, 9.7f }) n.Cyl(Pt("#5B7F8A", 0.4f), x - 0.2f, 0, 3.2f - (x - 9.3f) * 2, 0.16f, 0.32f, 10, 0.19f);
            });
        }

        /// A quarter pipe: `wide` along x, curving up away from the pen's front.
        static void Quarter(Pen p, Material m, Material side, float wide, float r, float deck = 1.6f)
        {
            if (p == null) return;
            const int N = 10; float h = r * 0.94f, x = wide / 2; var cop = Pt("#8E979E", 0.75f);
            Vector2 A(int i) { float a = i / (float)N * 1.4f; return new Vector2(Mathf.Sin(a) * r, r - Mathf.Cos(a) * r); }
            for (int i = 0; i < N; i++)
            {
                var a = A(i); var b = A(i + 1);
                p.K.Quad(m, p.P(-x, a.y, a.x), p.P(-x, b.y, b.x), p.P(x, b.y, b.x), p.P(x, a.y, a.x), new Vector2(0, a.x) / 2, new Vector2(0, b.x) / 2, new Vector2(wide, b.x) / 2, new Vector2(wide, a.x) / 2);
                foreach (int e in new[] { -1, 1 }) { Vector3 q0 = p.P(e * x, 0, a.x), q1 = p.P(e * x, a.y, a.x), q2 = p.P(e * x, b.y, b.x), q3 = p.P(e * x, 0, b.x); var o = Vector2.zero; if (e < 0) p.K.Quad(side, q3, q2, q1, q0, o, o, o, o); else p.K.Quad(side, q0, q1, q2, q3, o, o, o, o); }
            }
            var t = A(N); Bit(p, side, -x, x, 0, t.y, t.x, t.x + deck, false); Bit(p, m, -x, x, t.y, t.y + 0.03f, t.x, t.x + deck); p.Tube(cop, V(-x, t.y + 0.02f, t.x), V(x, t.y + 0.02f, t.x), 0.035f, 8);
            foreach (float e in new[] { -x + 0.05f, 0, x - 0.05f }) p.Tube(cop, V(e, t.y, t.x + deck - 0.06f), V(e, t.y + 1.05f, t.x + deck - 0.06f), 0.025f, 6); foreach (float y in new[] { 0.55f, 1.05f }) p.Tube(cop, V(-x, t.y + y, t.x + deck - 0.06f), V(x, t.y + y, t.x + deck - 0.06f), 0.025f, 6);
        }

        /// Kelp Street skate park: quarter pipes at both ends, a pyramid with a rail, stairs, a painted wall.
        void SkatePark(Kit k, CityFronts fronts, Rect r, string called = "KELP STREET SKATE")
        {
            var c = r.center; const float hw = 26, hd = 13; var pad = Rect.MinMaxRect(c.x - hw, c.y - hd, c.x + hw, c.y + hd);
            var smooth = Sf("concrete", "#C6C3BC", 0.7f); var dark = Sf("concrete", "#9C9992"); var steel = Pt("#A9B1B7", 0.75f);
            k.Ground(Sf("gravel", "#A69C8A"), r, 0.028f); k.Ground(smooth, pad, 0.04f); Map.Add((pad, Shapes.Hex("#C9C5BC"), 3));
            for (float x = -hw + 6.5f; x < hw; x += 6.5f) k.Box(dark, V(c.x + x, 0.042f, c.y), V(0.03f, 0.006f, hd * 2));
            var w = PenAt(k, V(c.x - hw + 6.2f, 0, c.y), 270); Quarter(w, smooth, dark, 18, 2.6f); var e = PenAt(k, V(c.x + hw - 5.2f, 0, c.y + 3), 90); Quarter(e, smooth, dark, 12, 1.9f);
            Solids.Add(Rect.MinMaxRect(c.x - hw + 2.0f, c.y - 9, c.x - hw + 5.2f, c.y + 9)); Solids.Add(Rect.MinMaxRect(c.x + hw - 4.4f, c.y - 3, c.x + hw - 1.2f, c.y + 9));
            // The pyramid.
            var p = PenAt(k, V(c.x - 5, 0, c.y));
            for (int i = 0; i < 4; i++) { var q = PenOn(p, 0, 0, 0, i * 90); float a = i % 2 == 0 ? 4.5f : 3.6f, b = i % 2 == 0 ? 3.6f : 4.5f; k.Quad(smooth, q.P(-a, 0.04f, -b), q.P(-a + 2.6f, 0.95f, -b + 2.6f), q.P(a - 2.6f, 0.95f, -b + 2.6f), q.P(a, 0.04f, -b), Vector2.zero, new Vector2(1.3f, 1.4f), new Vector2(a - 1.3f, 1.4f), new Vector2(a, 0)); }
            k.Box(smooth, p.P(0, 0.93f, 0), V(3.8f, 0.04f, 2.0f)); p.Tube(steel, V(-3.4f, 1.0f, 0), V(3.4f, 1.0f, 0), 0.035f, 8); foreach (float x in new[] { -3.2f, 0, 3.2f }) p.Tube(steel, V(x, 0.2f, 0), V(x, 1.0f, 0), 0.03f, 6);
            Solids.Add(new Rect(c.x - 7.6f, c.y - 1.9f, 5.2f, 3.8f));
            // Stairs with a rail and ledges, east of the middle.
            var st = PenAt(k, V(c.x + 9, 0, c.y - 5)); for (int i = 0; i < 4; i++) Bit(st, dark, -3, 3, 0.04f, 0.2f + i * 0.16f, i * 0.4f, 5, false); Bit(st, smooth, -3.5f, -3.0f, 0.04f, 1.0f, -0.2f, 5, false); Bit(st, smooth, 3.0f, 3.5f, 0.04f, 1.0f, -0.2f, 5, false);
            st.Tube(steel, V(0, 0.6f, -0.6f), V(0, 1.35f, 1.7f), 0.035f, 8); st.Tube(steel, V(0, 0.04f, -0.5f), V(0, 0.62f, -0.5f), 0.03f, 6); st.Tube(steel, V(0, 0.6f, 1.6f), V(0, 1.32f, 1.6f), 0.03f, 6);
            Solids.Add(new Rect(c.x + 5.5f, c.y - 5.2f, 7, 5.2f));
            Bit(PenAt(k, V(c.x - 5, 0, c.y - 9.5f)), dark, -5, 5, 0.04f, 0.5f, -0.35f, 0.35f, false); k.Box(steel, V(c.x - 5, 0.5f, c.y - 9.86f), V(10, 0.05f, 0.05f)); Solids.Add(new Rect(c.x - 10, c.y - 9.9f, 10, 0.8f));
            // The painted wall along the north side.
            var wall = PenAt(k, V(c.x, 0, c.y + hd - 0.3f)); Bit(wall, dark, -14, 14, 0, 2.6f, 0, 0.25f, false); Solids.Add(new Rect(c.x - 14, c.y + hd - 0.4f, 28, 0.5f));
            string[] spray = { "#F2486B", "#FFC83D", "#1FB5AC", "#4B5FE0", "#FF7A2F", "#7B3FE4", "#F7F4EA" };
            for (int i = 0; i < 26; i++)
            {
                float x = -13 + i * 1.02f, h = 0.7f + (i * 7 % 10) * 0.13f; var m = Pt(spray[i * 3 % 7], 0.25f);
                wall.K.Quad(m, wall.P(x - 0.8f, 0.15f, -0.006f - i % 5 * 0.002f), wall.P(x - 0.3f + i % 3 * 0.3f, 0.3f + h, -0.006f - i % 5 * 0.002f), wall.P(x + 0.9f, 0.55f + h * 0.9f, -0.006f - i % 5 * 0.002f), wall.P(x + 0.6f, 0.2f, -0.006f - i % 5 * 0.002f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                if (i % 4 == 1) for (int a = 0; a < 14; a++) { float t0 = a * Mathf.PI / 7, t1 = (a + 1) * Mathf.PI / 7; wall.K.Tri(Pt(spray[(i + 2) % 7], 0.25f), wall.P(x, 1.5f, -0.02f), wall.P(x + Mathf.Cos(t1) * 0.55f, 1.5f + Mathf.Sin(t1) * 0.55f, -0.02f), wall.P(x + Mathf.Cos(t0) * 0.55f, 1.5f + Mathf.Sin(t0) * 0.55f, -0.02f), Vector2.zero, Vector2.zero, Vector2.zero); }
            }
            fronts.Details.Add(d =>
            {
                var t = new GameObject("Skate park name").transform; t.SetParent(fronts.Near.transform, false); t.position = V(c.x, 0, c.y + hd - 0.33f); Letters(t, V(0, 1.45f, -0.06f), called, Color.white, 13, 1.2f); Bit(PenAt(d, V(c.x, 0, c.y + hd - 0.3f)), Pt("#1D2733", 0.25f), -7.2f, 7.2f, 0.75f, 2.15f, -0.03f, 0);
                var n = PenAt(d, V(c.x, 0, c.y));
                for (int i = 0; i < 4; i++) { float x = -18 + i * 12; Bench(n, x, -hd + 0.6f, 0); if (i % 2 == 0) TrashCan(d, n.P(x + 1.6f, 0.04f, -hd + 0.6f)); }
                for (int i = 0; i < 5; i++) { float x = 14 + i % 3 * 0.7f; Bit(n, Pt(BoardPaints[i], 0.4f), x - 0.1f, x + 0.1f, 0.14f, 0.16f, 6 + i * 0.6f - 0.4f, 6.4f + i * 0.6f); foreach (int f in new[] { -1, 1 }) n.K.Tube(Pt("#F4F1E8", 0.4f), n.P(x - 0.1f, 0.09f, 6 + i * 0.6f + f * 0.27f), n.P(x + 0.1f, 0.09f, 6 + i * 0.6f + f * 0.27f), 0.028f, 8); }
                foreach (float x in new[] { -hw, hw }) for (float z = -hd; z <= hd; z += 3.25f) n.Tube(steel, V(x, 0, z), V(x, 1.1f, z), 0.03f, 6);
            });
            foreach (var q in new[] { V(-28.5f, 0, -8), V(-28.5f, 0, 8), V(28.5f, 0, -8), V(28.5f, 0, 8) }) Palm(V(c.x, 0, c.y) + q, 8.5f);
        }

        static void Bench(Pen n, float x, float z, float yaw)
        {
            if (n == null) return;
            var q = PenOn(n, x, 0, z, yaw); var iron = Pt("#2B3034", 0.45f); var w = Sf("timber", "#A8794C"); foreach (int e in new[] { -1, 1 }) SeatAt(q.P(e * 0.45f, 0.46f, 0), q.Turn.eulerAngles.y + 180, Rest.Chair);
            foreach (int e in new[] { -1, 1 }) { Bit(q, iron, e * 0.78f - 0.03f, e * 0.78f + 0.03f, 0, 0.44f, -0.25f, 0.22f); q.Tube(iron, V(e * 0.78f, 0.4f, 0.2f), V(e * 0.78f, 0.95f, 0.34f), 0.025f, 5); }
            for (int i = 0; i < 4; i++) Bit(q, w, -0.95f, 0.95f, 0.44f, 0.48f, -0.27f + i * 0.13f, -0.16f + i * 0.13f); for (int i = 0; i < 3; i++) q.K.Box(w, q.P(0, 0.6f + i * 0.14f, 0.25f + i * 0.035f), V(1.9f, 0.1f, 0.03f), q.Turn * Quaternion.Euler(14, 0, 0), Vector2.one * 0.5f, true, true);
        }

        /// The Swell Yard: food trucks round a deck of picnic tables under strings of bulbs.
        void TruckYard(Kit k, CityFronts fronts, Rect r)
        {
            var c = r.center; k.Ground(Sf("gravel", "#B0A690"), r, 0.028f); var deck = new Rect(c.x - 17, c.y - 6.5f, 34, 13); k.Ground(Sf("planks", "#B08A60"), deck, 0.06f); Map.Add((deck, Shapes.Hex("#B08A60"), 3));
            foreach (int e in new[] { -1, 1 }) { k.Box(Sf("timber", "#7C5A3A"), V(c.x, 0.03f, c.y + e * 6.5f), V(34.1f, 0.06f, 0.12f)); k.Box(Sf("timber", "#7C5A3A"), V(c.x + e * 17, 0.03f, c.y), V(0.12f, 0.06f, 13)); }
            (string name, string body, string stripe, float x, float yaw)[] trucks =
            {
                ("BAJA FISH TACOS", "#2FA7A0", "#F7E9C8", -11, 0), ("SMASH SHACK", "#E2483F", "#FFE3A3", 0, 0), ("ALOHA SHAVE ICE", "#7FC7EA", "#F2A0B5", 11, 0),
            };
            foreach (var (name, body, stripe, x, yaw) in trucks)
            {
                var at = V(c.x + x, 0, c.y + 9.3f); FoodTruck(PenAt(k, at, yaw), body, stripe); Solids.Add(new Rect(at.x - 3.4f, at.z - 0.2f, 6.8f, 2.6f));
                fronts.Details.Add(d =>
                {
                    var n = PenAt(d, at, yaw); TruckDetail(n, body, stripe);
                    var t = new GameObject(name).transform; t.SetParent(fronts.Near.transform, false); t.position = at; Letters(t, V(-0.6f, 2.92f, -0.06f), name, Color.white, 4.4f, 0.42f);
                });
            }
            fronts.Details.Add(d =>
            {
                var n = PenAt(d, V(c.x, 0.06f, c.y));
                for (int i = 0; i < 8; i++) { float x = -12.6f + i % 4 * 8.4f, z = i < 4 ? -3.2f : 2.6f; Picnic(n, x, z, i % 3 * 6 - 6, i); if (i % 2 == 0) Parasol(n, x, z, 2.2f, 1.45f, new[] { "#E8694F", "#2FA7A0", "#F3C64E", "#4F86C6" }[i / 2], "#F6F0E2"); }
                var wood = Sf("timber", "#6E4E34"); var posts = new[] { V(-16.6f, 0, -6.2f), V(-5.5f, 0, -6.2f), V(5.5f, 0, -6.2f), V(16.6f, 0, -6.2f), V(16.6f, 0, 6.2f), V(5.5f, 0, 6.2f), V(-5.5f, 0, 6.2f), V(-16.6f, 0, 6.2f) };
                foreach (var q in posts) { n.Tube(wood, q, q + V(0, 4.4f, 0), 0.07f, 7); n.Cyl(Sf("timber", "#8A6242"), q.x, 0, q.z, 0.34f, 0.42f, 12, 0.38f); Shrub(n, q.x, q.z, 0.34f, "5B8B45", "#F08A3C", (int)q.x, 0.36f); }
                for (int i = 0; i < 4; i++) BulbString(d, n.P(posts[i].x, 4.3f, posts[i].z), n.P(posts[7 - i].x, 4.3f, posts[7 - i].z), 0.7f); for (int i = 0; i < 3; i++) { BulbString(d, n.P(posts[i].x, 4.3f, posts[i].z), n.P(posts[i + 1].x, 4.3f, posts[i + 1].z), 0.5f); BulbString(d, n.P(posts[i].x, 4.3f, posts[i].z), n.P(posts[6 - i].x, 4.3f, posts[6 - i].z), 0.7f); }
                TrashCan(d, n.P(-17.6f, -0.05f, 0)); TrashCan(d, n.P(17.6f, -0.05f, 0));
            });
            foreach (var q in new[] { V(-24, 0, -6), V(-24, 0, 6), V(24, 0, -6), V(24, 0, 6), V(-36, 0, 0), V(36, 0, 0) }) Palm(V(c.x, 0, c.y) + q, 8 + Mathf.Abs(q.x) % 2);
        }

        static void Picnic(Pen n, float x, float z, float yaw, int seed)
        {
            var q = PenOn(n, x, 0, z, yaw); var w = Sf("timber", seed % 2 == 0 ? "#B98A58" : "#A67A4E");
            for (int i = 0; i < 5; i++) Bit(q, w, -0.95f, 0.95f, 0.72f, 0.76f, -0.38f + i * 0.155f, -0.24f + i * 0.155f);
            foreach (int e in new[] { -1, 1 }) { Bit(q, w, -0.95f, 0.95f, 0.43f, 0.47f, e * 0.75f - 0.14f, e * 0.75f + 0.14f); foreach (int g in new[] { -1, 1 }) q.K.Box(w, q.P(g * 0.7f, 0.36f, e * 0.42f), V(0.09f, 0.86f, 0.05f), q.Turn * Quaternion.Euler(e * 32, 0, 0), Vector2.one, true, true); }
            foreach (int g in new[] { -1, 1 }) Bit(q, w, g * 0.7f - 0.04f, g * 0.7f + 0.04f, 0.36f, 0.45f, -0.85f, 0.85f);
            Cup(q, 0.4f, 0.76f, 0.1f, "#E8694F"); Bit(q, Pt("#F4EFE4"), -0.5f, -0.2f, 0.76f, 0.78f, -0.2f, 0.05f); q.Ball(Pt("#D98A3C", 0.3f), -0.35f, 0.78f, -0.08f, 0.07f, 7);
        }

        /// A step van turned kitchen, its serving side toward the street (-z).
        static void FoodTruck(Pen s, string body, string stripe)
        {
            var b = Pt(body, 0.55f); var st = Pt(stripe, 0.5f); var dark = Pt("#1E2226", 0.5f); var chrome = Pt("#C4CACF", 0.8f);
            Bit(s, b, -3.1f, 2.0f, 0.55f, 3.2f, 0, 2.15f); Bit(s, st, -3.12f, 2.02f, 1.05f, 1.3f, -0.015f, 2.165f); Bit(s, b, 2.0f, 3.1f, 0.55f, 1.6f, 0.1f, 2.05f);
            var o = Vector2.zero; s.K.Quad(Pt("#5B7688", 0.88f), s.P(3.05f, 1.6f, 0.12f), s.P(2.0f, 2.75f, 0.12f), s.P(2.0f, 2.75f, 2.03f), s.P(3.05f, 1.6f, 2.03f), o, o, o, o);
            s.K.Tri(b, s.P(2.0f, 1.6f, 0.12f), s.P(2.0f, 2.75f, 0.12f), s.P(3.05f, 1.6f, 0.12f), o, o, o); s.K.Tri(b, s.P(3.05f, 1.6f, 2.03f), s.P(2.0f, 2.75f, 2.03f), s.P(2.0f, 1.6f, 2.03f), o, o, o);
            foreach (float x in new[] { -2.0f, 2.2f }) foreach (float z in new[] { 0.02f, 1.85f }) { s.K.Tube(dark, s.P(x, 0.4f, z), s.P(x, 0.4f, z + 0.28f), 0.4f, 16); s.K.Tube(chrome, s.P(x, 0.4f, z - 0.01f), s.P(x, 0.4f, z + 0.29f), 0.2f, 12); }
            Bit(s, dark, -3.0f, 3.0f, 0.4f, 0.56f, 0.2f, 1.95f); Bit(s, chrome, 3.08f, 3.22f, 0.5f, 0.7f, 0.05f, 2.1f); foreach (float z in new[] { 0.35f, 1.8f }) s.K.Tube(Shapes.Glow(Shapes.Hex("#FFF3D0")), s.P(3.08f, 1.0f, z), s.P(3.12f, 1.0f, z), 0.13f, 12);
            // The hatch, propped open into an awning.
            Bit(s, Pt("#2A2521", 0.2f), -2.5f, 0.9f, 1.45f, 2.6f, -0.012f, 0.05f); s.K.Box(st, s.P(-0.8f, 2.95f, -0.52f), V(3.5f, 0.06f, 1.15f), s.Turn * Quaternion.Euler(-24, 0, 0), Vector2.one, true, true); foreach (float x in new[] { -2.4f, 0.8f }) s.Tube(chrome, V(x, 2.0f, -0.02f), V(x, 2.75f, -0.95f), 0.018f, 5);
            Bit(s, chrome, -2.6f, 1.0f, 1.38f, 1.45f, -0.4f, 0.05f); s.Cyl(chrome, -1.6f, 3.2f, 1.1f, 0.22f, 0.45f, 12); s.Cyl(chrome, -1.6f, 3.65f, 1.1f, 0.32f, 0.1f, 12, 0.1f); Bit(s, Pt("#D5DADD", 0.4f), -0.3f, 0.9f, 3.2f, 3.6f, 0.6f, 1.6f);
        }

        static void TruckDetail(Pen n, string body, string stripe)
        {
            var steel = Nickel; var warm = Shapes.Glow(Shapes.Hex("#FFDFA8"));
            Bit(n, warm, -2.3f, 0.7f, 2.52f, 2.56f, 0.0f, 0.03f); Bit(n, steel, -2.4f, 0.8f, 1.5f, 1.54f, -0.02f, 0.0f);
            for (int i = 0; i < 5; i++) { n.Cyl(Pt(i % 2 == 0 ? "#C8322E" : "#E0B330", 0.6f), -2.3f + i * 0.13f, 1.45f, -0.25f, 0.03f, 0.17f, 8, 0.015f); }
            for (int i = 0; i < 3; i++) { Bit(n, Pt("#F4EFE4", 0.3f), -1.1f + i * 0.55f, -0.75f + i * 0.55f, 1.45f, 1.5f, -0.34f, -0.1f); n.Ball(Pt(i == 1 ? "#D98A3C" : "#C76B35", 0.3f), -0.92f + i * 0.55f, 1.5f, -0.22f, 0.08f, 8); }
            // Menu board on an A-frame and two gas bottles.
            var q = PenOn(n, 1.7f, 0, -1.3f, 12); foreach (int e in new[] { -1, 1 }) q.K.Box(Pt("#22272B", 0.2f), q.P(0, 0.55f, e * 0.17f), V(0.7f, 1.1f, 0.03f), q.Turn * Quaternion.Euler(e * 15, 0, 0), Vector2.one, true, true);
            for (int i = 0; i < 6; i++) q.K.Box(Pt(i == 0 ? "#FFD166" : "#F1ECDF", 0.2f), q.P(-0.05f * (i % 2), 0.9f - i * 0.13f, -0.29f + i * 0.0f + (0.9f - i * 0.13f - 0.55f) * 0.27f + 0.09f), V(0.5f - i % 3 * 0.1f, 0.035f, 0.005f), q.Turn * Quaternion.Euler(-15, 0, 0), Vector2.one, true, true);
            foreach (int e in new[] { 0, 1 }) n.Cyl(Pt("#E9E6DE", 0.5f), -3.35f, 0.3f, 0.6f + e * 0.45f, 0.17f, 0.6f, 12, 0.13f);
        }
    }
}
