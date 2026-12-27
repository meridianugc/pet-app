using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The Vantage's second floor: a sunken lap pool by the front glass, a hot tub, loungers, a sauna,
    /// a massage room, showers and a gym behind glass. The roof's infinity pool is dug the same way.
    public partial class Workplace
    {
        Rect pit;          // a hole in this floor for a pool; width 0 for none
        const float PitDeep = 1.15f;

        static Rect PitOf(int kind, int f) => kind != 1 ? default : f == 2 ? new Rect(3, 3, 12, 6) : f == 25 ? new Rect(3, 6, 12, 6) : default;

        /// The parts of the floor around the pool, or all of it.
        IEnumerable<Rect> Around(Rect all)
        {
            if (pit.width <= 0) { yield return all; yield break; }
            yield return Rect.MinMaxRect(all.xMin, all.yMin, all.xMax, pit.yMin); yield return Rect.MinMaxRect(all.xMin, pit.yMax, all.xMax, all.yMax);
            yield return Rect.MinMaxRect(all.xMin, pit.yMin, pit.xMin, pit.yMax); yield return Rect.MinMaxRect(pit.xMax, pit.yMin, all.xMax, pit.yMax);
        }

        static Material clearWater;
        static Material ClearWater() => clearWater != null ? clearWater : clearWater = Surf.Water("#2FA8C4", 0.92f, 0.1f, 1);

        /// The basin: tiled walls and bottom, a stone edge, a drain channel, lights under the water, steps in one corner and the water.
        void SunkPool(int lanes, string tileHex, string edgeHex)
        {
            var r = pit; var k = new Kit { Chart = true }; var tile = Surf.Get("mosaic", tileHex); var line = Surf.Get("mosaic", "#1F5C7A"); var edge = Surf.Get("slabs", edgeHex); var glow = Shapes.Glow(Shapes.Hex("#CFF6FF")); var steel = Shapes.Mat(Shapes.Hex("#C9CED2"), 0.8f);
            const float water = -0.12f; float cx = r.center.x, cz = r.center.y;
            k.Box(tile, P(cx, -PitDeep + 0.02f, cz), V(r.width, 0.04f, r.height));
            foreach (int e in new[] { -1, 1 })
            {
                k.Box(tile, P(cx, -PitDeep / 2, cz + e * (r.height / 2 - 0.03f)), V(r.width, PitDeep, 0.06f)); k.Box(tile, P(cx + e * (r.width / 2 - 0.03f), -PitDeep / 2, cz), V(0.06f, PitDeep, r.height));
                k.Box(line, P(cx, water + 0.0f, cz + e * (r.height / 2 - 0.063f)), V(r.width - 0.1f, 0.16f, 0.006f)); k.Box(line, P(cx + e * (r.width / 2 - 0.063f), water, cz), V(0.006f, 0.16f, r.height - 0.1f));
                // The edge stones, with a slotted drain behind them.
                k.Box(edge, P(cx, 0.02f, cz + e * (r.height / 2 + 0.17f)), V(r.width + 0.76f, 0.05f, 0.42f)); k.Box(edge, P(cx + e * (r.width / 2 + 0.17f), 0.02f, cz), V(0.42f, 0.05f, r.height));
                k.Box(steel, P(cx, 0.004f, cz + e * (r.height / 2 + 0.46f)), V(r.width + 1.1f, 0.012f, 0.1f)); k.Box(steel, P(cx + e * (r.width / 2 + 0.46f), 0.004f, cz), V(0.1f, 0.012f, r.height + 0.9f));
                for (int i = 0; i < 4; i++) { var at = P(r.xMin + r.width * (i + 0.5f) / 4, -0.62f, cz + e * (r.height / 2 - 0.06f)); k.Tube(steel, at, at + V(0, 0, -e * 0.012f), 0.13f, 18); k.Tube(glow, at + V(0, 0, -e * 0.012f), at + V(0, 0, -e * 0.016f), 0.105f, 18); }
            }
            for (int i = 0; i < lanes; i++)
            {
                float z = r.yMin + r.height * (i + 0.5f) / lanes; k.Box(line, P(cx, -PitDeep + 0.043f, z), V(r.width - 2.4f, 0.006f, 0.22f)); foreach (int e in new[] { -1, 1 }) { k.Box(line, P(cx + e * (r.width / 2 - 1.2f), -PitDeep + 0.043f, z), V(0.22f, 0.006f, 0.8f)); k.Box(line, P(cx + e * (r.width / 2 - 0.063f), -0.6f, z), V(0.006f, 0.6f, 0.2f)); }
            }
            for (int i = 0; i < 4; i++) k.Box(tile, P(r.xMax - 0.65f, -PitDeep + (4 - i) * 0.1f, r.yMin + 0.2f + i * 0.28f), V(1.2f, (4 - i) * 0.2f, 0.28f));
            k.Build(root, "Pool basin", false, true);
            var top = new Kit(); var a = P(r.xMin + 0.05f, water, r.yMin + 0.05f); var b = P(r.xMax - 0.05f, water, r.yMax - 0.05f); top.Quad(ClearWater(), a, V(a.x, a.y, b.z), b, V(b.x, a.y, a.z), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); top.Build(root, "Pool water", false, true);
            for (int i = 1; i < lanes; i++) Put(new[] { "laneRope" }, V(cx, water + 0.01f, r.yMin + r.height * i / lanes), 180, V(r.width - 0.14f, 0.1f, 0.1f), false);
            foreach (var (x, back) in new[] { (r.xMax - 2.2f, true), (r.xMin + 1.4f, false) }) { var pl = Put(new[] { "poolLadder" }, V(x, 0, back ? r.yMax : r.yMin), back ? 180 : 0, V(0.5f, 0.85f, 0.8f), false); var by = P(x, 0, back ? r.yMax + 0.75f : r.yMin - 0.75f); Rooftops.Add(new Rooftops.Climb { A = by, B = by + V(0, 0.5f, 0), Foot = by, Yaw = back ? 180 : 0, Into = "pool", Owner = pl }); }
            BlockRect(r.xMin + 0.02f, r.yMin + 0.02f, r.xMax - 0.02f, r.yMax - 0.02f);
        }

        /// The outside of a floor with a pool in it: a belt around the edge, as deep as the basin.
        void PitBelt()
        {
            var m = Shapes.Mat(Shapes.Hex("#565C68"), 0.3f); foreach (int e in new[] { -1, 1 }) { Shapes.Box(root, P(14, -0.55f - PitDeep / 2, 9 + e * (PlateD / 2 + 0.05f)), V(TowerW + 0.6f, PitDeep, 0.3f), m, "Belt"); Shapes.Box(root, P(14 + e * (TowerW / 2 + 0.15f), -0.55f - PitDeep / 2, 9), V(0.3f, PitDeep, PlateD + 0.4f), m, "Belt"); }
        }

        /// A wall from floor to ceiling with a doorway in it, finished on both sides. The wall runs along x or z.
        /// Doorways are a meter wide and must cover the middle of a square (n + 0.5).
        void Partition(float x0, float z0, float x1, float z1, Material m, Material trim, params float[] doors)
        {
            bool alongX = x1 - x0 > z1 - z0; float at = alongX ? (z0 + z1) / 2 : (x0 + x1) / 2, a = alongX ? x0 : z0, end = alongX ? x1 : z1; const float dw = 1.0f, dh = 2.2f, T = 0.12f;
            System.Array.Sort(doors); float H = Skin != null ? Skin.H : 2.8f;
            Vector3 At(float t, float y, float off = 0) => alongX ? P(t, y, at + off) : P(at + off, y, t); Vector3 Size(float len, float h, float deep) => alongX ? V(len, h, deep) : V(deep, h, len);
            void Piece(float t0, float t1)
            {
                if (t1 - t0 < 0.02f) return; float mid = (t0 + t1) / 2, len = t1 - t0; lowWalls.Box(m, At(mid, 0.55f), Size(len, 1.1f, T)); UpperWall(At(mid, (1.09f + H) / 2), Size(len, H - 1.09f, T), m);
                foreach (int e in new[] { -1, 1 }) lowWalls.Box(trim, At(mid, 0.06f, e * (T / 2 + 0.008f)), Size(len, 0.12f, 0.016f));
                if (alongX) WallOff(t0, at - T / 2, t1, at + T / 2); else WallOff(at - T / 2, t0, at + T / 2, t1);
            }
            foreach (float d in doors)
            {
                Piece(a, d - dw / 2); a = d + dw / 2; UpperWall(At(d, (dh + H) / 2), Size(dw, H - dh, T), m); UpperWall(At(d, dh + 0.045f), Size(dw + 0.2f, 0.09f, T + 0.05f), trim);
                foreach (int e in new[] { -1, 1 }) UpperWall(At(d + e * (dw / 2 + 0.03f), dh / 2), Size(0.09f, dh, T + 0.05f), trim);
            }
            Piece(a, end);
        }

        /// Upright slats on the face of a wall, from a baseboard up to the ceiling. side is which way the face looks.
        void Slats(bool alongX, float at, float a, float b, int side, Material m, Material behind, params float[] doors)
        {
            float H = Skin.H; int n = Mathf.RoundToInt((b - a) / 0.09f); foreach (var (t0, t1) in Gaps(a, b, doors)) { float mid = (t0 + t1) / 2; tallWalls.Box(behind, alongX ? P(mid, H / 2, at + side * 0.005f) : P(at + side * 0.005f, H / 2, mid), alongX ? V(t1 - t0, H, 0.01f) : V(0.01f, H, t1 - t0)); }
            for (int i = 0; i < n; i++)
            {
                float t = a + (b - a) * (i + 0.5f) / n; bool gap = false; foreach (float d in doors) gap |= Mathf.Abs(t - d) < 0.6f;
                tallWalls.Box(m, alongX ? P(t, gap ? (2.32f + H) / 2 : H / 2, at + side * 0.025f) : P(at + side * 0.025f, gap ? (2.32f + H) / 2 : H / 2, t), alongX ? V(0.05f, gap ? H - 2.32f : H, 0.035f) : V(0.035f, gap ? H - 2.32f : H, 0.05f), 0, 0.5f, false, gap);
            }
        }

        static IEnumerable<(float, float)> Gaps(float a, float b, float[] doors) { foreach (float d in doors) { yield return (a, d - 0.6f); a = d + 0.6f; } if (b - a > 0.02f) yield return (a, b); }

        /// Lines between the boards of a paneled wall.
        void BoardLines(bool alongX, float at, float a, float b, int side, Material line, float step = 0.15f)
        {
            for (float y = step; y < Skin.H - 0.05f; y += step) tallWalls.Box(line, alongX ? P((a + b) / 2, y, at + side * 0.002f) : P(at + side * 0.002f, y, (a + b) / 2), alongX ? V(b - a, 0.007f, 0.004f) : V(0.004f, 0.007f, b - a), 0, 0.5f, false, false);
        }

        void PoolSpa()
        {
            FloorMat(Surf.Get("slabs", "#C9BCA4"));
            Town.Fit.Look = PoolDecor;
            var cedar = Surf.Get("timber", "#A9744A"); var walnut = Surf.Get("timber", "#6E4C32"); var cream = Look.Paint("#EFE8DB"); var trim = Look.Paint("#F6F1E6"); var brass = Shapes.Mat(Shapes.Hex("#B8924A"), 0.8f); float H = Skin.H;

            // The lap pool.
            SunkPool(4, "#BFE4E6", "#E2D8C4");
            for (int i = 0; i < 4; i++) Put(new[] { "startBlock" }, V(2.5f, 0, 3.75f + i * 1.5f), 90, V(0.5f, 0.55f, 0.55f), false);
            BlockRect(2.05f, 3.05f, 2.95f, 8.95f);
            var pool = Spot("pool", "Lap pool", V(9, 0, 6), V(12, 0.6f, 6), V(9, 0, 9.7f), 180);
            pool.Seat = P(9, -0.36f, 5.25f); pool.SeatYaw = 90; pool.SeatHeight = 0.0f;
            var swimmer = Person("swimmer", "Swimmer", "Casual3_Female", 2, 3, 4, 2, V(6, -0.34f, 3.75f), 90, false);
            swimmer.Play("idle"); swimmer.transform.rotation = Quaternion.Euler(-80, 90, 0);
            Folk.Add(swimmer);
            for (int i = 0; i < 4; i++) Put(new[] { "sunLounger" }, V(3.6f + i * 2.4f, 0, 11.3f), 180, V(0.72f, 0.95f, 1.95f), true);
            for (int i = 0; i < 3; i++) { Put(new[] { "sideTable" }, V(4.8f + i * 2.4f, 0, 11.5f), 180, V(0.42f, 0.44f, 0.42f)); Put(new[] { i == 1 ? "candles" : "mug" }, V(4.8f + i * 2.4f, 0.44f, 11.5f), 180, i == 1 ? V(0.3f, 0.14f, 0.2f) : V(0.1f, 0.14f, 0.1f), false); }

            // The hot tub, up two cedar steps, with loungers by the side glass.
            Put(new[] { "hotTub" }, V(21.5f, 0, 4.6f), 180, V(3.4f, 0.78f, 3.4f), false); BlockRect(19.9f, 3.05f, 23.1f, 6.2f);
            for (int i = 0; i < 2; i++) Shapes.Box(root, P(21.5f, 0.11f + i * 0.11f, 6.62f - i * 0.17f), V(1.5f, 0.22f + i * 0.22f, 0.68f - i * 0.34f), cedar, "Step");
            var tub = Spot("hottub", "Hot tub", V(21.5f, 0, 4.6f), V(3.4f, 0.8f, 3.4f), V(21.5f, 0, 7.5f), 180);
            tub.Seat = P(21.5f, 0, 5.65f); tub.SeatYaw = 180; tub.SeatHeight = 0.12f;   // low enough that the water comes up to the chest
            Sitter("soaker", "Casual2_Male", 4, V(20.75f, 0, 3.85f), 45, Gesture.Kind.None, null, 0.12f);
            foreach (var z in new[] { 3.7f, 5.6f }) Put(new[] { "sunLounger" }, V(25.0f, 0, z), 270, V(0.72f, 0.95f, 1.95f));
            Put(new[] { "sideTable" }, V(25.4f, 0, 4.65f), 270, V(0.42f, 0.44f, 0.42f)); Sitter("sunbather", "OldClassy_Female", 8, V(24.75f, 0, 5.6f), 270, Gesture.Kind.Text, null, 0.42f);

            // Green between the pool and the tub.
            Put(new[] { "palmPot" }, V(16.5f, 0, 5.75f), 0, V(1.6f, 3.0f, 1.6f), false); foreach (var z in new[] { 4.25f, 7.25f }) Put(new[] { "planterBox" }, V(16.5f, 0, z), 90, V(1.7f, 0.9f, 0.5f), false); BlockRect(16.1f, 2.1f, 16.9f, 8.9f);
            foreach (var z in new[] { 2.6f, 8.6f }) FillTall("column", 16.5f, z, V(0.6f, H, 0.6f));
            foreach (var (x, z) in new[] { (0.6f, 0.6f), (27.4f, 0.6f), (0.6f, 12.4f), (27.4f, 8.3f), (12.4f, 12.3f) }) { Put(new[] { "palmPot" }, V(x, 0, z), 0, V(1.3f, 2.6f, 1.3f), false); BlockRect(x - 0.3f, z - 0.3f, x + 0.3f, z + 0.3f); }

            // Along the back: the sauna, the massage room and the showers.
            Partition(0, 12.94f, 4, 13.06f, cedar, cedar, 2.5f); Partition(4, 12.94f, 8, 13.06f, walnut, trim, 6.5f); Partition(8, 12.94f, 11, 13.06f, Surf.Get("mosaic", "#7FA9A4"), trim, 9.5f);
            Partition(3.94f, 13, 4.06f, 18, cedar, cedar); Partition(7.94f, 13, 8.06f, 18, cream, trim); Partition(10.94f, 13, 11.06f, 18, walnut, trim);
            foreach (var r0 in new[] { new Rect(0, 13, 4, 5), new Rect(4, 13, 4, 5), new Rect(8, 13, 3, 5), new Rect(20, 9, 8, 9), new Rect(11, 9, 9, 9), new Rect(0, 0, 20, 13), new Rect(20, 0, 8, 9) }) rooms.Add(new Rect(O.x + r0.x, O.z + r0.y, r0.width, r0.height));

            var gap = Shapes.Mat(Shapes.Hex("#3A2618"), 0.1f); Slats(true, 12.94f, 0.1f, 4, -1, cedar, gap, 2.5f); Slats(true, 12.94f, 4, 7.98f, -1, walnut, gap, 6.5f); Slats(false, 11.06f, 13, 17.7f, 1, walnut, gap);
            // Sauna: cedar on every side, benches along the back, the stove by the door.
            Look.Ground(root, new Rect(O.x + 0.05f, O.z + 13.05f, 3.9f, 4.9f), 0.008f, Surf.Get("planks", "#A87B54"), "Sauna floor");
            UpperWall(P(0.06f, H / 2, 15.5f), V(0.08f, H, 5), cedar); UpperWall(P(2, H / 2, 17.93f), V(4, H, 0.08f), cedar); UpperWall(P(2, 2.6f, 15.5f), V(4, 0.08f, 5), cedar);
            BoardLines(false, 0.1f, 13.06f, 17.9f, 1, gap); BoardLines(false, 3.94f, 13.06f, 17.9f, -1, gap); BoardLines(true, 17.89f, 0.1f, 3.9f, -1, gap);
            Put(new[] { "saunaBench" }, V(2, 0, 17.25f), 180, V(3.8f, 0.92f, 1.25f)); BlockRect(0, 16.7f, 3.9f, 18); Put(new[] { "saunaStove" }, V(0.65f, 0, 13.7f), 90, V(0.85f, 1.05f, 0.85f)); BlockRect(0.2f, 13.2f, 0.9f, 13.9f);
            Skin.Tall.Add(Shapes.Box(root, P(2, 2.5f, 17.8f), V(3.6f, 0.03f, 0.03f), Shapes.Glow(Shapes.Hex("#FFB56A")), "Warm strip")); Sitter("sauna1", "Casual2_Male", 5, V(1.1f, 0, 17.0f), 180, Gesture.Kind.None, null, 0.46f);
            Shapes.RoundedBox(root, P(1.1f, 0.62f, 16.72f), V(0.46f, 0.05f, 0.5f), Surf.Get("weave", "#F3F1EA"), "Lap towel", false, 0.02f); Shapes.RoundedBox(root, P(1.1f, 0.42f, 16.46f), V(0.46f, 0.4f, 0.04f), Surf.Get("weave", "#F3F1EA"), "Lap towel", false, 0.02f);

            // Massage room.
            Look.Ground(root, new Rect(O.x + 4.05f, O.z + 13.05f, 3.9f, 4.9f), 0.008f, Surf.Get("planks", "#7C5C40"), "Massage floor");
            Rug(V(6, 0.012f, 15.7f), V(2.8f, 0.01f, 3), "#BFC9BC"); Put(new[] { "massageTable" }, V(6, 0, 15.8f), 180, V(0.85f, 0.8f, 2.0f)); Put(new[] { "towelShelf" }, V(4.35f, 0, 15.8f), 90, V(1.5f, 1.6f, 0.42f)); Put(new[] { "sideTable" }, V(7.6f, 0, 17.4f), 180, V(0.5f, 0.5f, 0.5f)); Put(new[] { "candles" }, V(7.6f, 0.5f, 17.4f), 180, V(0.4f, 0.18f, 0.25f), false);
            Put(new[] { "pottedPlant" }, V(4.5f, 0.0f, 17.4f), 180, V(0.55f, 1.2f, 0.55f), false); foreach (var x in new[] { 4.6f, 7.4f }) Skin.Tall.Add(Put(new[] { "drape" }, V(x, 0, 17.75f), 180, V(1.05f, H - 0.1f, 0.2f), false)); Skin.Tall.Add(Put(new[] { "robeHooks" }, V(7.92f, 0.55f, 15.4f), 270, V(1.2f, 1.35f, 0.12f), false));
            Skin.Tall.Add(Town.Fit.Picture(root, P(5.1f, 1.7f, 13.07f), 180, 0.8f, 0.6f, 2, "#6B4F2E")); Stander("masseuse", "Casual2_Female", 5, V(7.2f, 0, 15.8f), 270, Gesture.Kind.Arms);

            // Showers.
            Look.Ground(root, new Rect(O.x + 8.05f, O.z + 13.05f, 2.9f, 4.9f), 0.008f, Surf.Get("mosaic", "#D5DEDA"), "Shower floor"); UpperWall(P(9.5f, H / 2, 17.93f), V(3, H, 0.08f), Surf.Get("mosaic", "#D9E4E0"));
            foreach (var x in new[] { 8.72f, 10.2f }) Put(new[] { "shower" }, V(x, 0, 17.2f), 180, V(1.3f, 2.4f, 1.25f), false); BlockRect(8.1f, 16.6f, 10.9f, 18);
            for (int i = 0; i < 5; i++) Put(new[] { "locker" }, V(10.7f, 0, 13.7f + i * 0.5f), 270, V(0.49f, 1.95f, 0.42f), false); BlockRect(10.3f, 13.1f, 10.9f, 15.9f); Put(new[] { "bench" }, V(8.45f, 0, 14.6f), 90, V(1.6f, 0.46f, 0.42f));

            // On the wall by the water: the pace clock, a life ring and the rules.
            Skin.Tall.Add(Put(new[] { "poolClock" }, V(10.5f, 1.75f, 12.92f), 180, V(0.75f, 0.75f, 0.07f), false)); Skin.Tall.Add(Put(new[] { "lifeRing" }, V(8.5f, 1.1f, 12.92f), 180, V(0.75f, 0.75f, 0.12f), false)); Skin.Tall.Add(Put(new[] { "robeHooks" }, V(4.95f, 0.6f, 12.89f), 180, V(1.1f, 1.35f, 0.12f), false));

            // The front desk, facing the elevator.
            Put(new[] { "spaDesk" }, V(17.4f, 0, 11.4f), 0, V(2.8f, 1.06f, 0.85f)); Stander("spahost", "Suit_Female", 1, V(17.5f, 0, 10.4f), 0, Gesture.Kind.Type, P(17.0f, 1.12f, 11.1f)); Put(new[] { "towelShelf" }, V(11.35f, 0, 14.6f), 90, V(1.8f, 1.9f, 0.45f));
            Put(new[] { "bench" }, V(19.6f, 0, 16.2f), 270, V(1.6f, 0.46f, 0.45f)); Skin.Tall.Add(Town.Fit.Picture(root, P(11.11f, 1.75f, 16.6f), 270, 0.9f, 0.7f, 1, "#6B4F2E")); Label(V(11.12f, 2.75f, 14.8f), 270, "THE VANTAGE SPA", "#3E6E68", 3.0f, 0.42f);
            Rug(V(14, 0.012f, 14.4f), V(2.6f, 0.01f, 4.4f), "#8FA79C");

            // The gym, behind glass.
            Look.Ground(root, new Rect(O.x + 20.05f, O.z + 9.05f, 7.95f, 8.95f), 0.008f, Surf.Get("terrazzo", "#34383D"), "Gym floor"); Glass(V(24, 1.3f, 9), V(8, 2.6f, 0.05f)); Glass(V(20, 1.3f, 10.5f), V(0.05f, 2.6f, 3)); Glass(V(20, 1.3f, 16), V(0.05f, 2.6f, 4)); var bar = Shapes.Mat(Shapes.Hex("#2B2F34"), 0.5f);
            UpperWall(P(24, (2.6f + H) / 2, 9), V(8, H - 2.6f, 0.1f), walnut); UpperWall(P(20, (2.6f + H) / 2, 13.5f), V(0.1f, H - 2.6f, 9), walnut); WallOff(20, 8.95f, 28, 9.05f); WallOff(19.95f, 9, 20.05f, 12); WallOff(19.95f, 14, 20.05f, 18); foreach (var z in new[] { 12f, 14f }) UpperWall(P(20, 1.3f, z), V(0.1f, 2.6f, 0.1f), bar);
            Town.Fit.Look = TowerGym;
            for (int i = 0; i < 4; i++) Put(new[] { "treadmill" }, V(21.0f + i * 1.75f, 0, 16.6f), 180, V(0.9f, 1.5f, 1.9f), false); BlockRect(20.5f, 16.05f, 26.9f, 17.6f);
            var runner = Person("runner1", "Runner", Bodies[3], 1, 2, 4, 1, V(22.75f, 0.18f, 16.4f), 0, false); runner.Play("run", false, true); Folk.Add(runner);
            Put(new[] { "dumbbells" }, V(27.5f, 0, 12.9f), 270, V(2.9f, 1.0f, 0.65f)); Spot("weights", "Free weights", V(27.5f, 0, 12.9f), V(0.8f, 1.2f, 3), V(26.2f, 0, 12.9f), 90);
            Put(new[] { "benchPress" }, V(24.0f, 0, 13.0f), 90, V(1.9f, 1.3f, 1.6f)); Put(new[] { "cableTower" }, V(22.4f, 0, 9.6f), 0, V(2.6f, 2.3f, 0.9f)); Put(new[] { "kettlebells" }, V(25.0f, 0, 9.45f), 0, V(1.7f, 0.85f, 0.5f));
            Put(new[] { "rower" }, V(21.6f, 0, 14.6f), 270, V(0.6f, 1.05f, 2.2f)); Put(new[] { "waterCooler" }, V(20.4f, 0, 11.4f), 90, V(0.34f, 1.25f, 0.34f)); Stander("lifter", "Casual3_Male", 3, V(25.6f, 0, 11.4f), 90, Gesture.Kind.Lift); Put(new[] { "yogaMat" }, V(25.6f, 0.012f, 14.9f), 90, V(0.7f, 0, 1.8f), false);
            Label(V(19.9f, 2.9f, 13), 90, "FITNESS", "#34383D", 1.6f, 0.34f);
            Town.Fit.Look = PoolDecor;

            // Over the water: cedar slats with light washing between them.
            var k = new Kit { Chart = true }; var lit = Shapes.Glow(Shapes.Hex("#FFE9C8")); for (float z = 3.2f; z < 9; z += 0.24f) k.Box(cedar, P(9, H - 0.17f, z), V(12, 0.14f, 0.05f), 0, 0.5f, true, true);
            foreach (int e in new[] { -1, 1 }) { k.Box(walnut, P(9, H - 0.16f, 6 + e * 3.03f), V(12.3f, 0.3f, 0.09f), 0, 0.5f, true, true); k.Box(walnut, P(9 + e * 6.1f, H - 0.16f, 6), V(0.09f, 0.3f, 6.1f), 0, 0.5f, true, true); k.Box(lit, P(9, H - 0.02f, 6 + e * 2.2f), V(11.6f, 0.02f, 0.12f), 0, 0.5f, true, true); }
            Skin.Tall.Add(k.Build(root, "Slat ceiling", false, true));
        }

        static readonly Town.Decor PoolDecor = Furnish("#A9764A", "#E9E1D2", "#3E8C86", "#E2DAC9", "#CFE0DC", "#8A6A3A", false, 2);

        /// Green along the side glass and nothing else: this floor is laid out piece by piece.
        void DressPool()
        {
            foreach (var x in new[] { 5.6f, 11.2f, 16.8f, 22.4f }) Fill("planterBox", x, 0.45f, 0, V(1.7f, 0.95f, 0.42f)); foreach (var z in new[] { 4.75f, 8.25f }) Fill("planterBox", 0.45f, z, 90, V(1.4f, 0.95f, 0.42f)); Fill("planterBox", 27.6f, 4.75f, 270, V(1.4f, 0.95f, 0.42f));
        }
    }
}
