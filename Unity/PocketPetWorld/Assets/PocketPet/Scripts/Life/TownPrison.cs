using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Red Mesa Correctional, where SR 6 runs out: a gatehouse at the end of the road, a seven-metre concrete wall with
    /// four glass-topped towers, two cell blocks with slit windows, the laundry, the yard and a water tower. Far is the walls
    /// and buildings; Near is the wire along the top, the outer fence, the bus and everything small. The inside is a room
    /// (WorkplacePrison.cs); this is what you drive up to, and where you walk out.
    public partial class Town
    {
        public static readonly Rect PrisonBasin = Rect.MinMaxRect(-812, -494, -636, -342), PrisonWalls = Rect.MinMaxRect(-756, -478, -650, -362);
        public static readonly Vector3 PrisonGate = new Vector3(-776, 0, -411), PrisonRoad = new Vector3(-812, 0, -429.5f), PrisonDitch = new Vector3(-690, 0, -355);
        public const float PrisonGateYaw = 270, PrisonDitchYaw = 300, PrisonWallH = 7;

        void PrisonGround()
        {
            // Steep walls: sloped back 80 m it took the big snowy peak out of the view from Palm Shores.
            Mtn.AddBasin("Red Mesa Correctional", PrisonBasin, 0, 30); ValleyClear.Add(PrisonBasin);
            Places.Add(new PocketPet.Place { Id = "Red Mesa Correctional", Area = PrisonBasin, Far = PrisonFar, Near = PrisonNear });
        }

        IEnumerator PrisonFar(Transform holder)
        {
            var g = new GameObject("Red Mesa Correctional").transform; g.SetParent(holder, false); var w = PrisonWalls; var wall = Surf.Get("concrete", "#B4AA9A", 0.5f); var pier = Surf.Get("concrete", "#9C9282", 0.5f); var cap = Surf.Get("concrete", "#7E766A", 0.5f); var steel = Shapes.Mat(Shapes.Hex("#4A555E"), 0.55f); var stripe = Surf.Get("concrete", "#8A4A34", 0.5f);
            Look.Ground(g, Grow(w, 0), 0.008f, Surf.Get("concrete", "#A79F92"), "Prison ground"); Look.Ground(g, Rect.MinMaxRect(-806, -444, w.xMin, -396), 0.009f, Surf.Get("asphalt", "#3A3C3F"), "Visitor lot"); Look.Ground(g, Rect.MinMaxRect(-722, -474, -662, -434), 0.012f, Surf.Get("gravel", "#A88A6A"), "Yard");
            // The wall: panels between piers, a rust-red band, a cap. The gap in the west side is the truck gate.
            var k = new Kit { Chart = true }; const float gate0 = -425, gate1 = -415;
            void Run(Vector3 a, Vector3 b)
            {
                float len = (b - a).magnitude; int n = Mathf.Max(1, Mathf.RoundToInt(len / 5.3f)); float yaw = Quaternion.LookRotation(b - a).eulerAngles.y - 90; bool alongZ = Mathf.Abs(b.z - a.z) > 1;
                var mid = (a + b) / 2; k.Box(wall, mid + V(0, PrisonWallH / 2, 0), V(len, PrisonWallH, 0.5f), yaw, 0.35f); k.Box(stripe, mid + V(0, 5.6f, 0), V(len, 0.5f, 0.54f), yaw, 0.35f); k.Box(cap, mid + V(0, PrisonWallH + 0.12f, 0), V(len, 0.24f, 0.8f), yaw, 0.5f); k.Box(pier, mid + V(0, 0.3f, 0), V(len, 0.6f, 0.66f), yaw, 0.5f);
                for (int i = 0; i <= n; i++) k.Box(pier, Vector3.Lerp(a, b, i / (float)n) + V(0, PrisonWallH / 2, 0), V(0.6f, PrisonWallH, 0.74f), yaw, 0.5f); Solids.Add(alongZ ? Rect.MinMaxRect(a.x - 0.4f, Mathf.Min(a.z, b.z), a.x + 0.4f, Mathf.Max(a.z, b.z)) : Rect.MinMaxRect(Mathf.Min(a.x, b.x), a.z - 0.4f, Mathf.Max(a.x, b.x), a.z + 0.4f));
            }
            Run(V(w.xMin, 0, w.yMin), V(w.xMax, 0, w.yMin)); Run(V(w.xMin, 0, w.yMax), V(w.xMax, 0, w.yMax)); Run(V(w.xMax, 0, w.yMin), V(w.xMax, 0, w.yMax)); yield return null; Run(V(w.xMin, 0, w.yMin), V(w.xMin, 0, gate0)); Run(V(w.xMin, 0, -403), V(w.xMin, 0, w.yMax));
            k.Build(g, "Prison wall", true, true); yield return null;
            foreach (var c in new[] { V(w.xMin, 0, w.yMin), V(w.xMax, 0, w.yMin), V(w.xMax, 0, w.yMax), V(w.xMin, 0, w.yMax) }) { GuardTower(g, c, V(w.center.x, 0, w.center.y)); yield return null; }

            // The gatehouse in the wall, beside the truck gate: where visitors go in and you come out.
            var brick = Surf.Get("brick", "#9A6A4C"); var trim = Surf.Get("concrete", "#D8D0C0", 0.5f); var glass = Shapes.Mat(Shapes.Hex("#2A3A44"), 0.9f); var h = new Kit { Chart = true }; const float hx = -760, hz = -409;
            h.Box(brick, V(hx, 2.4f, hz), V(12, 4.8f, 12), 0, 0.5f); h.Box(trim, V(hx, 4.95f, hz), V(12.6f, 0.4f, 12.6f), 0, 0.5f); h.Box(trim, V(hx, 0.25f, hz), V(12.2f, 0.5f, 12.2f), 0, 0.5f); h.Box(trim, V(hx - 7.2f, 3.15f, -411), V(2.6f, 0.22f, 4.2f), 0, 0.5f); foreach (int e in new[] { -1, 1 }) h.Box(steel, V(hx - 8.3f, 1.52f, -411 + e * 1.9f), V(0.14f, 3.05f, 0.14f), 0, 0.5f);
            foreach (var z in new[] { -406.4f, -404.6f }) { h.Box(trim, V(hx - 6.02f, 2.0f, z), V(0.12f, 1.5f, 1.4f), 0, 0.5f); h.Box(glass, V(hx - 6.06f, 2.0f, z), V(0.1f, 1.3f, 1.2f), 0, 0.5f); for (int i = 0; i < 6; i++) h.Tube(steel, V(hx - 6.16f, 1.3f, z - 0.5f + i * 0.2f), V(hx - 6.16f, 2.7f, z - 0.5f + i * 0.2f), 0.014f, 6); }
            h.Box(brick, V(hx + 0.5f, 6.0f, hz), V(5, 1.8f, 7), 0, 0.5f); h.Box(cap, V(hx + 0.5f, 6.98f, hz), V(5.4f, 0.2f, 7.4f), 0, 0.5f); for (int i = 0; i < 3; i++) h.Box(steel, V(hx - 2 + i * 2.4f, 5.45f, hz - 4.6f), V(1.3f, 0.7f, 1.1f), 0, 0.5f); h.Build(g, "Gatehouse", true, true); Fit.Door(g, V(hx - 6.08f, 0, -411), 270, "#4A555E", true, "VISITORS", "#24457A"); Solids.Add(Rect.MinMaxRect(hx - 6.1f, hz - 6.1f, hx + 6.1f, hz + 6.1f)); Solids.Add(Rect.MinMaxRect(hx - 8.4f, -413, hx - 8.2f, -412.7f)); Solids.Add(Rect.MinMaxRect(hx - 8.4f, -409.3f, hx - 8.2f, -409)); Sign(V(hx - 6.12f, 4.1f, -408.4f), 270, "RED MESA CORRECTIONAL", "#24303A", 8.4f, 0.9f, g); Sign(V(-779, 1.5f, -400.5f), 270, "RED MESA CORRECTIONAL FACILITY", "#5A3626", 7.4f, 1.3f, g);
            // The truck gate, shut.
            var t = new Kit(); foreach (var x in new[] { w.xMin, w.xMin + 16 }) { foreach (var z in new[] { gate0, gate1 }) t.Box(steel, V(x, 3.6f, z), V(0.5f, 7.2f, 0.5f), 0, 0.5f); t.Box(steel, V(x, 6.6f, (gate0 + gate1) / 2), V(0.4f, 0.6f, gate1 - gate0), 0, 0.5f); for (int i = 0; i <= 40; i++) t.Tube(steel, V(x, 0.1f, gate0 + 0.3f + i * 0.235f), V(x, 6.2f, gate0 + 0.3f + i * 0.235f), 0.022f, 6); foreach (var y in new[] { 0.3f, 2.2f, 4.2f, 6.1f }) t.Box(steel, V(x, y, -420), V(0.1f, 0.14f, 9.6f), 0, 0.5f); }
            t.Build(g, "Truck gate", true, true); Solids.Add(Rect.MinMaxRect(w.xMin - 0.3f, gate0, w.xMin + 0.3f, gate1)); yield return null;

            // Inside: two cell blocks, the admin wing between them, the canteen and laundry, and the yard.
            CellBlock(g, Rect.MinMaxRect(-735, -400, -707, -370), "A"); yield return null; CellBlock(g, Rect.MinMaxRect(-697, -400, -669, -370), "B"); yield return null;
            var b2 = new Kit { Chart = true }; b2.Box(wall, V(-702, 2.6f, -385), V(10, 5.2f, 14), 0, 0.4f); b2.Box(cap, V(-702, 5.3f, -385), V(10.4f, 0.25f, 14.4f), 0, 0.5f); b2.Box(brick, V(-702, 2.7f, -412), V(66, 5.4f, 14), 0, 0.5f); b2.Box(cap, V(-702, 5.5f, -412), V(66.6f, 0.3f, 14.6f), 0, 0.5f); b2.Box(trim, V(-702, 0.3f, -412), V(66.2f, 0.6f, 14.2f), 0, 0.5f);
            for (int i = 0; i < 16; i++) foreach (int e in new[] { -1, 1 }) { b2.Box(trim, V(-732 + i * 4, 3.4f, -412 + e * 7.02f), V(1.7f, 0.9f, 0.12f), 0, 0.5f); b2.Box(glass, V(-732 + i * 4, 3.4f, -412 + e * 7.06f), V(1.5f, 0.7f, 0.1f), 0, 0.5f); } for (int i = 0; i < 6; i++) { b2.Box(steel, V(-728 + i * 10, 6.1f, -410 - i % 2 * 4), V(2.2f, 1.0f, 1.8f), 0, 0.5f); b2.Cyl(steel, V(-724 + i * 10, 5.6f, -414), 0.22f, 1.4f, 12); }
            b2.Build(g, "Canteen and laundry", true, true); Solids.Add(Rect.MinMaxRect(-735, -419, -669, -405)); yield return null; WaterTower(g, V(-661, 0, -384)); yield return null;
            // The outer fence, with the way in open where the road comes through.
            ChainLink(V(-770, 0, -452), V(-770, 0, -427)); ChainLink(V(-770, 0, -399), V(-770, 0, -372)); yield return null;
            Pins.Add((new Vector2(-776, SR6Z), Shapes.Hex("#D0601E"), "Red Mesa Correctional")); Map.Add((Grow(w, 0), Shapes.Hex("#CFC6B8"), 1)); foreach (var r in new[] { Rect.MinMaxRect(-735, -400, -707, -370), Rect.MinMaxRect(-697, -400, -669, -370), Rect.MinMaxRect(-735, -419, -669, -405), Rect.MinMaxRect(hx - 6, hz - 6, hx + 6, hz + 6) }) Map.Add((r, Shapes.Hex("#A79C8C"), 2));
        }

        /// A corner tower: a tapered shaft, a catwalk, a cab with glass all the way round, a searchlight.
        void GuardTower(Transform g, Vector3 at, Vector3 facing)
        {
            var k = new Kit { Chart = true }; var con = Surf.Get("concrete", "#A89E8E", 0.5f); var steel = Shapes.Mat(Shapes.Hex("#4A555E"), 0.55f); var glass = Shapes.Mat(Shapes.Hex("#33505C"), 0.95f); var roof = Shapes.Mat(Shapes.Hex("#6B2E22"), 0.4f);
            k.Cyl(con, at, 2.1f, 9, 8, true, 0.4f, 1.7f); k.Cyl(con, at + V(0, 9, 0), 3.0f, 0.35f, 8, true, 0.4f); k.Cyl(con, at + V(0, 9.35f, 0), 2.1f, 1.0f, 8, true, 0.4f); k.Cyl(glass, at + V(0, 10.35f, 0), 2.05f, 1.5f, 8, false, 0.4f, 2.3f); k.Cyl(roof, at + V(0, 11.85f, 0), 3.0f, 0.25f, 8); k.Cyl(roof, at + V(0, 12.1f, 0), 2.9f, 1.1f, 8, true, 0.5f, 0.2f);
            for (int i = 0; i < 8; i++) { float a = (i + 0.5f) * Mathf.PI / 4, b = (i + 1.5f) * Mathf.PI / 4; Vector3 P(float r, float y, float q) => at + V(Mathf.Cos(q) * r, y, Mathf.Sin(q) * r); k.Tube(steel, P(2.05f, 10.35f, a), P(2.3f, 11.85f, a), 0.06f, 6); k.Tube(steel, P(2.9f, 9.35f, a), P(2.9f, 10.35f, a), 0.03f, 6); k.Tube(steel, P(2.9f, 10.35f, a), P(2.9f, 10.35f, b), 0.03f, 6); k.Tube(steel, P(2.9f, 9.85f, a), P(2.9f, 9.85f, b), 0.02f, 6); }
            k.Build(g, "Guard tower", true, true); var way = Flat2(facing - at).normalized; var lamp = new Kit(); lamp.Tube(steel, at + V(0, 12.9f, 0), at + V(0, 13.6f, 0), 0.06f, 8); lamp.Tube(steel, at + V(0, 13.6f, 0) - way * 0.4f, at + V(0, 13.4f, 0) + way * 0.4f, 0.36f, 14); lamp.Build(g, "Searchlight", true, true); var lit = new Kit(); lit.Tube(Shapes.Glow(Shapes.Hex("#FFF3D0")), at + V(0, 13.41f, 0) + way * 0.38f, at + V(0, 13.38f, 0) + way * 0.44f, 0.31f, 14); foreach (var r in lit.Build(g, "Searchlight glass", false).GetComponentsInChildren<Renderer>()) { r.enabled = false; LampGlows.Add(r); }
            Solids.Add(new Rect(at.x - 2, at.z - 2, 4, 4));
        }

        /// Three floors of slit windows with bars, a letter as tall as a man, and a parapet.
        void CellBlock(Transform g, Rect r, string letter)
        {
            var k = new Kit { Chart = true }; var wall = Surf.Get("concrete", "#B9AE9C", 0.5f); var band = Surf.Get("concrete", "#97705A", 0.5f); var trim = Surf.Get("concrete", "#857B6D", 0.5f); var glass = Shapes.Mat(Shapes.Hex("#232D34"), 0.85f); var steel = Shapes.Mat(Shapes.Hex("#4A555E"), 0.5f); const float H = 10.8f; var c = V(r.center.x, 0, r.center.y); var lit = new Kit(); var glow = Shapes.Glow(Shapes.Hex("#FFD890")); int n = 0;
            k.Box(wall, c + V(0, H / 2, 0), V(r.width, H, r.height), 0, 0.35f); k.Box(trim, c + V(0, H + 0.35f, 0), V(r.width + 0.5f, 0.7f, r.height + 0.5f), 0, 0.5f); k.Box(trim, c + V(0, 0.35f, 0), V(r.width + 0.24f, 0.7f, r.height + 0.24f), 0, 0.5f); foreach (var y in new[] { 3.7f, 7.2f }) k.Box(band, c + V(0, y, 0), V(r.width + 0.14f, 0.36f, r.height + 0.14f), 0, 0.5f);
            for (int side = 0; side < 4; side++)
            {
                bool x = side < 2; float len = x ? r.width : r.height, off = (x ? r.height : r.width) / 2; int e = side % 2 == 0 ? -1 : 1; int cells = Mathf.FloorToInt((len - 2) / 2.6f);
                for (int f = 0; f < 3; f++) for (int i = 0; i < cells; i++) { float s = (i - (cells - 1) / 2f) * 2.6f; var p = c + (x ? V(s, 0, e * off) : V(e * off, 0, s)) + V(0, 2.3f + f * 3.5f, 0); var size = x ? V(0.62f, 1.3f, 0.12f) : V(0.12f, 1.3f, 0.62f); var inSize = x ? V(0.42f, 1.1f, 0.2f) : V(0.2f, 1.1f, 0.42f); k.Box(trim, p, size, 0, 0.5f); k.Box(glass, p, inSize, 0, 0.5f); var outward = x ? V(0, 0, e * 0.12f) : V(e * 0.12f, 0, 0); foreach (var q in new[] { -0.1f, 0.1f }) k.Tube(steel, p + outward + (x ? V(q, -0.6f, 0) : V(0, -0.6f, q)), p + outward + (x ? V(q, 0.6f, 0) : V(0, 0.6f, q)), 0.018f, 5, false); if ((n++ * 7 + f * 3) % 5 < 2) lit.Box(glow, p + outward * 0.05f, inSize * 1.04f, 0, 0.5f); }
            }
            for (int i = 0; i < 4; i++) { k.Box(steel, c + V(-8 + i * 5.2f, H + 1.2f, i % 2 * 6 - 3), V(2.4f, 1.2f, 1.8f), 0, 0.5f); k.Cyl(steel, c + V(-6 + i * 5.2f, H + 0.6f, 6), 0.25f, 1.2f, 12); } k.Build(g, "Block " + letter, true, true);
            foreach (var q in lit.Build(g, "Cell lights", false).GetComponentsInChildren<Renderer>()) { q.enabled = false; LampGlows.Add(q); } Sign(V(r.xMin - 0.1f, 9.0f, r.center.y), 270, "BLOCK " + letter, "#24303A", 4.4f, 1.1f, g); Solids.Add(r);
        }

        void WaterTower(Transform g, Vector3 at)
        {
            var k = new Kit { Chart = true }; var steel = Shapes.Mat(Shapes.Hex("#5A6670"), 0.5f); var tank = Shapes.Mat(Shapes.Hex("#C9BFAE"), 0.45f); var rust = Shapes.Mat(Shapes.Hex("#8A4A34"), 0.35f);
            for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3, b = (i + 1) * Mathf.PI / 3; Vector3 P(float r, float y, float q) => at + V(Mathf.Cos(q) * r, y, Mathf.Sin(q) * r); k.Tube(steel, P(4.2f, 0, a), P(3.2f, 17, a), 0.16f, 8); for (int f = 0; f < 3; f++) { k.Tube(steel, P(4.2f - f * 0.33f, f * 5.6f, a), P(3.87f - f * 0.33f, (f + 1) * 5.6f, b), 0.04f, 5, false); k.Tube(steel, P(3.87f - f * 0.33f, (f + 1) * 5.6f, a), P(3.87f - f * 0.33f, (f + 1) * 5.6f, b), 0.07f, 6, false); } k.Tube(steel, P(4.5f, 17.1f, a), P(4.5f, 18.2f, a), 0.035f, 5); k.Tube(steel, P(4.5f, 18.2f, a), P(4.5f, 18.2f, b), 0.035f, 5, false); }
            k.Cyl(steel, at + V(0, 16.9f, 0), 4.6f, 0.2f, 24); k.Cyl(tank, at + V(0, 17.1f, 0), 3.8f, 5.2f, 28, true, 0.3f); k.Cyl(rust, at + V(0, 19.4f, 0), 3.84f, 0.9f, 28, true, 0.3f); k.Cyl(tank, at + V(0, 22.3f, 0), 4.0f, 1.9f, 28, true, 0.3f, 0.25f); k.Tube(steel, at, at + V(0, 17, 0), 0.35f, 12); k.Build(g, "Water tower", true, true); Solids.Add(new Rect(at.x - 4.3f, at.z - 4.3f, 8.6f, 8.6f));
        }

        IEnumerator PrisonNear(Transform holder)
        {
            var w = PrisonWalls; var wire = Shapes.Mat(Shapes.Hex("#B9C0C5"), 0.8f); var steel = Shapes.Mat(Shapes.Hex("#6B747B"), 0.55f); var keep = pineRoot;
            // Coils of wire along the top of the wall.
            var run = new (Vector3 a, Vector3 b)[] { (V(w.xMin + 3, 0, w.yMin), V(w.xMax - 3, 0, w.yMin)), (V(w.xMin + 3, 0, w.yMax), V(w.xMax - 3, 0, w.yMax)), (V(w.xMax, 0, w.yMin + 3), V(w.xMax, 0, w.yMax - 3)), (V(w.xMin, 0, w.yMin + 3), V(w.xMin, 0, -425.5f)), (V(w.xMin, 0, -402.5f), V(w.xMin, 0, w.yMax - 3)) };
            foreach (var (a, b) in run)
            {
                var k = new Kit(); float len = (b - a).magnitude; var way = (b - a) / len; var side = Vector3.Cross(Vector3.up, way); int turns = Mathf.RoundToInt(len / 0.62f); const int S = 9; Vector3 At(int i) { float q = i * Mathf.PI * 2 / S; return a + way * (len * i / (turns * S)) + V(0, PrisonWallH + 0.62f, 0) + side * (Mathf.Cos(q) * 0.4f) + V(0, Mathf.Sin(q) * 0.4f, 0); }
                for (int i = 0; i < turns * S; i++) { k.Tube(wire, At(i), At(i + 1), 0.011f, 3, false); if (i % 900 == 899) yield return null; } for (float s = 2; s < len; s += 5.3f) k.Tube(steel, a + way * s + V(0, PrisonWallH, 0), a + way * s + V(0, PrisonWallH + 1.05f, 0), 0.025f, 5); k.Build(holder, "Razor wire", false, true); yield return null;
            }
            // The lot: painted bays, bollards at the door, benches, a flag, cones by the gate.
            var n = new Kit { Chart = true }; var white = Shapes.Mat(Shapes.Hex("#DAD7CC"), 0.2f); var yellow = Shapes.Mat(Shapes.Hex("#D9B23A"), 0.35f); var wood = Surf.Get("timber", "#6B4830", 0.7f); var orange = Shapes.Mat(Shapes.Hex("#E2652B"), 0.4f);
            for (int i = 0; i <= 7; i++) n.Box(white, V(-804 + i * 3.1f, 0.014f, -440), V(0.12f, 0.008f, 5.2f), 0, 0.5f); for (int i = 0; i < 7; i++) n.Box(Surf.Get("concrete", "#C9C2B4"), V(-802.4f + i * 3.1f, 0.08f, -442.2f), V(1.9f, 0.16f, 0.2f), 0, 0.5f); foreach (var z in new[] { -413.6f, -408.4f }) n.Cyl(yellow, V(-770.5f, 0, z), 0.09f, 1.0f, 12); n.Box(white, V(-759.4f, 0.016f, -420), V(0.4f, 0.008f, 9), 0, 0.5f);
            foreach (var z in new[] { -404.6f, -401.8f }) { for (int i = 0; i < 3; i++) n.Box(wood, V(-767.6f + i * 0.16f, 0.46f, z), V(0.13f, 0.05f, 1.8f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) n.Box(steel, V(-767.44f, 0.22f, z + e * 0.7f), V(0.4f, 0.44f, 0.06f), 0, 0.5f); }
            foreach (var p in new[] { V(-760, 0, -427.4f), V(-762, 0, -427.9f), V(-764, 0, -427.4f) }) { n.Box(orange, p + V(0, 0.03f, 0), V(0.36f, 0.05f, 0.36f), 0, 0.5f); n.Cyl(orange, p + V(0, 0.05f, 0), 0.13f, 0.62f, 14, true, 0.5f, 0.03f); n.Cyl(white, p + V(0, 0.32f, 0), 0.09f, 0.12f, 14, true, 0.5f, 0.07f); }
            foreach (var (z, hex) in new[] { (-396.4f, "#24457A"), (-394.4f, "#D0601E") }) { n.Tube(steel, V(-774, 0, z), V(-774, 9.4f, z), 0.06f, 10, true, 0.035f); n.Dome(yellow, V(-774, 9.4f, z), 0.09f, 0.12f, 10, 3); var cloth = PocketPet.Surf.Get("weave", hex) ?? Shapes.Mat(Shapes.Hex(hex), 0.2f); for (int i = 0; i < 8; i++) { float s0 = i * 0.24f, s1 = s0 + 0.24f; Vector3 F(float s, float y) => V(-774 + s, y - s * 0.09f, z + Mathf.Sin(s * 3.6f) * 0.12f * s); Both(n, cloth, F(s0, 8.0f), F(s0, 9.2f), F(s1, 9.2f), F(s1, 8.0f)); } }
            n.Build(holder, "Visitor lot", false, true); yield return null;
            // The bus that brought you, parked at the wall.
            var b2 = new Kit { Chart = true }; var body = Shapes.Mat(Shapes.Hex("#E9E6DC"), 0.65f); var dark = Shapes.Mat(Shapes.Hex("#1F262B"), 0.85f); var tyre = Shapes.Mat(Shapes.Hex("#1B1B1B"), 0.2f); var stripe = Shapes.Mat(Shapes.Hex("#24457A"), 0.5f); var at = V(-762.4f, 0, -441);
            b2.Box(body, at + V(0, 1.75f, 0), V(2.5f, 2.3f, 9.6f), 0, 0.5f, true, true); b2.Box(body, at + V(0, 2.96f, 0), V(2.2f, 0.14f, 9.2f), 0, 0.5f); b2.Box(stripe, at + V(0, 1.15f, 0), V(2.54f, 0.22f, 9.62f), 0, 0.5f); foreach (int e in new[] { -1, 1 }) { for (int i = 0; i < 6; i++) { var c = at + V(e * 1.26f, 2.15f, -3.6f + i * 1.3f); b2.Box(dark, c, V(0.03f, 0.72f, 1.05f), 0, 0.5f); for (int q = 0; q < 5; q++) b2.Tube(steel, c + V(e * 0.03f, -0.36f, -0.42f + q * 0.21f), c + V(e * 0.03f, 0.36f, -0.42f + q * 0.21f), 0.012f, 5, false); } foreach (var z in new[] { -2.9f, 3.1f }) { b2.Tube(tyre, at + V(e * 0.95f, 0.5f, z), at + V(e * 1.27f, 0.5f, z), 0.5f, 20); b2.Tube(steel, at + V(e * 1.27f, 0.5f, z), at + V(e * 1.29f, 0.5f, z), 0.26f, 16); } } b2.Box(dark, at + V(0, 2.1f, 4.81f), V(2.1f, 1.0f, 0.04f), 0, 0.5f); b2.Box(dark, at + V(0, 2.25f, -4.81f), V(1.3f, 0.7f, 0.04f), 0, 0.5f); b2.Box(steel, at + V(0, 0.62f, 4.88f), V(2.5f, 0.24f, 0.14f), 0, 0.5f, true, true); b2.Box(steel, at + V(0, 0.62f, -4.88f), V(2.5f, 0.24f, 0.14f), 0, 0.5f, true, true);
            foreach (int e in new[] { -1, 1 }) { b2.Tube(Shapes.Mat(Shapes.Hex("#F4F1E2"), 0.9f), at + V(e * 0.95f, 1.0f, 4.8f), at + V(e * 0.95f, 1.0f, 4.86f), 0.13f, 16); b2.Box(Shapes.Mat(Shapes.Hex("#B5302A"), 0.7f), at + V(e * 1.02f, 1.1f, -4.83f), V(0.2f, 0.34f, 0.05f), 0, 0.5f); }
            b2.Build(holder, "Prison bus", true, true); if (!busStands) { busStands = true; Solids.Add(new Rect(at.x - 1.3f, at.z - 4.9f, 2.6f, 9.8f)); } yield return null;
            // Weights, a hoop and tables in the yard, for anyone looking down from the mesa.
            var y2 = new Kit { Chart = true }; for (int i = 0; i < 5; i++) { var c = V(-716 + i * 7, 0, -466); y2.Box(steel, c + V(0, 0.76f, 0), V(1.5f, 0.06f, 0.8f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) y2.Box(steel, c + V(0, 0.46f, e * 0.7f), V(1.5f, 0.05f, 0.3f), 0, 0.5f, true, true); y2.Box(steel, c + V(0, 0.38f, 0), V(0.1f, 0.76f, 0.1f), 0, 0.5f); }
            foreach (int e in new[] { -1, 1 }) { var c = V(-678 + e * 9, 0, -452); y2.Tube(steel, c, c + V(0, 3.4f, 0), 0.08f, 10); y2.Box(white, c + V(-e * 0.5f, 3.3f, 0), V(0.05f, 1.0f, 1.7f), 0, 0.5f, true, true); for (int i = 0; i < 14; i++) { float p = i * Mathf.PI / 7, q = (i + 1) * Mathf.PI / 7; y2.Tube(orange, c + V(-e * 0.78f + Mathf.Cos(p) * 0.23f, 3.0f, Mathf.Sin(p) * 0.23f), c + V(-e * 0.78f + Mathf.Cos(q) * 0.23f, 3.0f, Mathf.Sin(q) * 0.23f), 0.012f, 5, false); } } y2.Build(holder, "Yard things", false, true); pineRoot = keep;
        }
        bool busStands;
    }
}
