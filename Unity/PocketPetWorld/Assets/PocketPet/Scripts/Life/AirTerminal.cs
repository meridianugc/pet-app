using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The terminal, the pier and the tower as buildings you walk into: their real floors, walls, stairs and glass, and the
    /// rules that go with them (AirHouse). What stands in the rooms is in AirInside.cs, and only goes up when you're near.
    public partial class AirYard
    {
        /// What stops cars but not you, because you go in through the doors.
        public Action<float, float, float, float> CarSolid = (a, b, c, d) => { };

        /// How deep the check-in hall is, how high the floor upstairs is, and the ceiling of the rooms up there.
        public const float HallDeep = 18, Lift0 = 3.5f, RoomTop = 7.9f, DoorHigh = 2.9f, DoorHalf = 1.8f;
        static readonly float[] FrontDoors = { -20, 0, 20 };

        static bool AtDoor(float x, float door, float pad) { foreach (float d in FrontDoors) if (Mathf.Abs(x - door - d) < DoorHalf + pad) return true; return false; }
        static bool AtGate(float[] gates, float z) { if (gates != null) foreach (float g in gates) if (Mathf.Abs(z - g) < 4.4f) return true; return false; }

        /// Glass you see through from both sides, upright from a to b.
        void Pane(Kit g, Vector3 a, Vector3 b, float y0, float y1) { if (Clear == null) return; a.y = b.y = y0; var up = V(0, y1 - y0, 0); g.Quad(Clear, a, a + up, b + up, b, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); g.Quad(Clear, b, b + up, a + up, a, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }

        void FrontSills(Kit k, Material frame, float x0, float x1, float z0, float door)
        {
            float from = x0; foreach (float d in FrontDoors) { float a = door + d - DoorHalf, b = door + d + DoorHalf; k.Box(frame, V((from + a) / 2, 0.12f, z0), V(a - from, 0.24f, 0.22f)); from = b; foreach (float x in new[] { a, b }) k.Box(frame, V(x, DoorHigh / 2, z0), V(0.16f, DoorHigh, 0.3f)); k.Box(frame, V((a + b) / 2, DoorHigh + 0.1f, z0), V(DoorHalf * 2 + 0.3f, 0.3f, 0.5f), 0, 0.5f, true, true); k.Box(M("#3A3F45", 0.15f), V((a + b) / 2, 0.03f, z0), V(DoorHalf * 2, 0.03f, 2.6f)); }
            k.Box(frame, V((from + x1) / 2, 0.12f, z0), V(x1 - from, 0.24f, 0.22f));
        }

        void FrontGlass(Kit g, float x0, float x1, float z0, float high, float door)
        {
            float from = x0; foreach (float d in FrontDoors) { float a = door + d - DoorHalf, b = door + d + DoorHalf; Pane(g, V(from, 0, z0), V(a, 0, z0), 0, high); Pane(g, V(a, 0, z0), V(b, 0, z0), DoorHigh + 0.2f, high); from = b; } Pane(g, V(from, 0, z0), V(x1, 0, z0), 0, high);
        }

        /// Stairs up along +z between x0 and x1, from (z0, y0) to (z1, y1), closed underneath.
        static void Steps(Kit k, Material tread, Material nose, float x0, float x1, float z0, float z1, float y0, float y1, int n)
        {
            float dz = (z1 - z0) / n, dy = (y1 - y0) / n; for (int i = 0; i < n; i++) { float h = (i + 1) * dy; k.Box(tread, V((x0 + x1) / 2, y0 + h / 2, z0 + (i + 0.5f) * dz), V(x1 - x0, h, dz)); k.Box(nose, V((x0 + x1) / 2, y0 + h - 0.02f, z0 + i * dz - 0.005f), V(x1 - x0, 0.04f, 0.03f)); }
        }

        /// Everything behind the check-in hall: the slab upstairs, the rooms' walls, the glass over the ramp, the big stairs.
        void Core(Kit k, float x0, float z0, float x1, float z1, float door, string hex, string trimHex, AirHouse house)
        {
            var white = T("stucco", "#F4F5F6"); var frame = M("#2E3640", 0.5f); var steel = M("#C9CED3", 0.7f); var wood = T("timber", "#B98A5A"); var pale = M("#F1F2F3", 0.2f); var stone = M("#E4E1DA", 0.75f); var navy = M(hex, 0.4f); var trim = M(trimHex, 0.5f); var glow = G("#FFF6E2"); var carpet = Look.Carpet("#34495E"); var g = New();
            float core = z0 + HallDeep, cx = (x0 + x1) / 2, w = x1 - x0, cz = (core + z1) / 2, deep = z1 - core, claim0 = door - 8.4f, claim1 = door - 4.4f, crew0 = door + 4.4f, crew1 = door + 8.4f; const float H = 13, Low = 3.1f;
            house.Areas.Add(Rect.MinMaxRect(x0, z0, x1, z1)); house.Floor(x0, z0 - 0.01f, x1, core, 0); house.Floor(x0, core, x1, z1, 0); house.Floor(x0, core, x1, z1, Lift0);
            // The front: glass between the doors, and both ends of the hall.
            { float from = x0; foreach (float d in FrontDoors) { house.Solid(from, z0, door + d - DoorHalf, z0 + 0.15f, 0, H); from = door + d + DoorHalf; } house.Solid(from, z0, x1, z0 + 0.15f, 0, H); house.Solid(x0, z0, x0 + 0.3f, z1, 0, H); house.Solid(x1 - 0.3f, z0, x1, z1, 0, H); }
            // The slab, with stone where you walk and carpet in the operations rooms.
            k.Box(pale, V(cx, (Low + Lift0) / 2 - 0.02f, cz), V(w, Lift0 - Low - 0.04f, deep), 0, 0.5f, true, true); float hq = door + 16; Flat(k, stone, x0, core, hq, z1, Lift0); Flat(k, carpet, hq, core, x1, z1, Lift0); k.Box(navy, V(cx, (Low + Lift0) / 2, core - 0.05f), V(w, 0.5f, 0.14f), 0, 0.5f, true, true); k.Box(glow, V(cx, Low - 0.02f, core - 0.2f), V(w - 1, 0.04f, 0.08f), 0, 0.5f, false, true);
            k.Box(pale, V(cx, H - 0.3f, cz), V(w, 0.2f, deep), 0, 0.5f, false, true); Flat(k, stone, x0, core, x1, z1, 0.02f);
            // Dark bands across the stone on both floors, a broad path from the doors to the stairs, and oak fins under the roof.
            var band = M("#8F8A80", 0.7f); var deepStone = M("#4B5058", 0.75f); void Bands(float ax, float az, float bx, float bz, float y) { for (float x = Mathf.Ceil(ax / 6) * 6; x < bx; x += 6) Flat(k, band, x - 0.11f, az, x + 0.11f, bz, y); for (float z = Mathf.Ceil(az / 6) * 6; z < bz; z += 6) Flat(k, band, ax, z - 0.11f, bx, z + 0.11f, y + 0.001f); }
            Bands(x0 + 0.4f, z0 + 0.2f, x1 - 0.4f, core, 0.0235f); Bands(x0 + 0.4f, core + 0.3f, hq - 0.1f, z1 - 0.4f, Lift0 + 0.0035f); Flat(k, deepStone, door - 3.8f, z0 + 0.2f, door + 3.8f, core - 9.6f, 0.0255f); Flat(k, deepStone, x0 + 1, core - 7.6f, x1 - 1, core - 5.6f, 0.0255f); Flat(k, deepStone, x0 + 20, core + 0.5f, hq - 1.4f, core + 1.1f, Lift0 + 0.0055f);
            for (float x = x0 + 1.2f; x < x1 - 0.6f; x += 1.7f) k.Box(T("timber", "#C99C6A"), V(x, H - 0.66f, (z0 + z1) / 2), V(0.09f, 0.36f, z1 - z0 - 0.8f), 0, 0.5f, true, true);
            // The hall's back wall at the bottom, with the two ways through.
            void Low1(float a, float b) { k.Box(wood, V((a + b) / 2, Low / 2, core + 0.1f), V(b - a, Low, 0.2f)); house.Solid(a, core, b, core + 0.2f, 0, Low); }
            Low1(x0, claim0); Low1(claim1, crew0); Low1(crew1, x1); foreach (float x in new[] { claim0, claim1, crew0, crew1 }) k.Box(frame, V(x, Low / 2, core + 0.1f), V(0.16f, Low, 0.34f));
            // The two rooms down there, and the walls that close them off.
            foreach (var (a, b) in new[] { (x0 + 2, door - 4), (door + 4, door + 32) }) foreach (float x in new[] { a, b }) { k.Box(white, V(x, Low / 2, cz), V(0.2f, Low, deep)); house.Solid(x - 0.1f, core, x + 0.1f, z1, 0, Low); }
            house.Solid(x0, z1 - 0.3f, x1, z1, 0, Low);
            // Outside walls: solid at the bottom and the top, glass over the ramp where the lounge and operations are.
            foreach (float x in new[] { x0 + 0.15f, x1 - 0.15f }) { k.Box(white, V(x, Lift0 / 2, cz), V(0.3f, Lift0, deep)); k.Box(white, V(x, (RoomTop + H) / 2, cz), V(0.3f, H - RoomTop, deep)); }
            k.Box(white, V(x0 + 0.15f, (Lift0 + RoomTop) / 2, cz), V(0.3f, RoomTop - Lift0, deep)); k.Box(white, V(cx, Lift0 / 2 - 0.05f, z1 - 0.15f), V(w - 0.6f, Lift0 + 0.1f, 0.3f)); k.Box(white, V(cx, (RoomTop + H) / 2 + 0.05f, z1 - 0.15f), V(w - 0.6f, H - RoomTop + 0.1f, 0.3f));
            float pier0 = x0 + 0.4f, pier1 = x0 + 19.7f, lounge0 = door - 26, lounge1 = door - 6; void North(float a, float b, bool glass)
            {
                house.Solid(a, z1 - 0.3f, b, z1, Lift0, H); if (!glass) { k.Box(white, V((a + b) / 2, (Lift0 + RoomTop) / 2, z1 - 0.15f), V(b - a, RoomTop - Lift0, 0.3f)); return; }
                Pane(g, V(a, 0, z1 - 0.1f), V(b, 0, z1 - 0.1f), Lift0, RoomTop); int n = Mathf.RoundToInt((b - a) / 3.2f); for (int i = 0; i <= n; i++) k.Box(frame, V(Mathf.Lerp(a, b, i / (float)n), (Lift0 + RoomTop) / 2, z1 - 0.12f), V(0.1f, RoomTop - Lift0, 0.2f)); foreach (float y in new[] { Lift0 + 0.06f, Lift0 + 1.0f, RoomTop - 0.06f }) k.Box(frame, V((a + b) / 2, y, z1 - 0.12f), V(b - a, 0.09f, 0.2f), 0, 0.5f, true, true);
            }
            North(pier1, lounge0, false); North(lounge0, lounge1, true); North(lounge1, hq, true); North(hq, x1 - 0.3f, true); foreach (float x in new[] { pier0, pier1 }) k.Box(frame, V(x, (Lift0 + RoomTop) / 2, z1 - 0.1f), V(0.24f, RoomTop - Lift0, 0.5f)); k.Box(navy, V((pier0 + pier1) / 2, RoomTop + 0.35f, z1 - 0.34f), V(pier1 - pier0, 0.9f, 0.1f));
            // East, over the runway.
            Pane(g, V(x1 - 0.1f, 0, core), V(x1 - 0.1f, 0, z1), Lift0, RoomTop); for (int i = 0; i <= 7; i++) k.Box(frame, V(x1 - 0.12f, (Lift0 + RoomTop) / 2, Mathf.Lerp(core + 0.1f, z1 - 0.1f, i / 7f)), V(0.2f, RoomTop - Lift0, 0.1f)); foreach (float y in new[] { Lift0 + 0.06f, Lift0 + 1.0f, RoomTop - 0.06f }) k.Box(frame, V(x1 - 0.12f, y, cz), V(0.2f, 0.09f, deep), 0, 0.5f, true, true);
            // The lounge and the operations rooms: their ceilings, and the walls between.
            foreach (var (a, b, c, d) in new[] { (lounge0, core + 11.3f, lounge1, z1), (hq, core, x1, z1) }) { k.Box(pale, V((a + b * 0 + c) / 2, RoomTop + 0.15f, (b + d) / 2), V(c - a, 0.3f, d - b), 0, 0.5f, true, true); }
            void Inner(float ax, float az, float bx, float bz, float gapAt, bool glass, Material m)
            {
                // A wall upstairs, with a doorway in it if gapAt says where. Glass ones have a rail and thin posts.
                bool alongX = Mathf.Abs(bx - ax) > Mathf.Abs(bz - az); float a = alongX ? ax : az, b = alongX ? bx : bz; const float Gap = 1.2f; void Piece(float p, float q, float y0, float y1)
                {
                    if (q - p < 0.05f) return; var c = alongX ? V((p + q) / 2, (y0 + y1) / 2, az) : V(ax, (y0 + y1) / 2, (p + q) / 2);
                    if (!glass) k.Box(m, c, alongX ? V(q - p, y1 - y0, 0.2f) : V(0.2f, y1 - y0, q - p), 0, 0.5f, true, true);
                    else { Pane(g, alongX ? V(p, 0, az) : V(ax, 0, p), alongX ? V(q, 0, az) : V(ax, 0, q), y0, y1); int n = Mathf.Max(1, Mathf.RoundToInt((q - p) / 2.4f)); for (int i = 0; i <= n; i++) { float t = Mathf.Lerp(p, q, i / (float)n); k.Box(frame, alongX ? V(t, (y0 + y1) / 2, az) : V(ax, (y0 + y1) / 2, t), V(0.07f, y1 - y0, 0.07f)); } foreach (float y in new[] { y0 + 0.05f, y1 - 0.05f }) k.Box(frame, alongX ? V((p + q) / 2, y, az) : V(ax, y, (p + q) / 2), alongX ? V(q - p, 0.1f, 0.09f) : V(0.09f, 0.1f, q - p), 0, 0.5f, true, true); }
                    if (y0 < Lift0 + 1) { if (alongX) house.Solid(p, az - 0.1f, q, az + 0.1f, Lift0, RoomTop); else house.Solid(ax - 0.1f, p, ax + 0.1f, q, Lift0, RoomTop); }
                }
                if (gapAt < 0) { Piece(a, b, Lift0, RoomTop); return; } Piece(a, gapAt - Gap, Lift0, RoomTop); Piece(gapAt + Gap, b, Lift0, RoomTop); Piece(gapAt - Gap, gapAt + Gap, Lift0 + 2.6f, RoomTop); foreach (int e in new[] { -1, 1 }) k.Box(frame, alongX ? V(gapAt + e * Gap, Lift0 + 1.3f, az) : V(ax, Lift0 + 1.3f, gapAt + e * Gap), V(0.24f, 2.6f, 0.24f));
            }
            Inner(lounge0, core + 11.3f, lounge1, core + 11.3f, -1, false, wood); Inner(lounge0, core + 11.3f, lounge0, z1, core + 15.6f, true, null); Inner(lounge1, core + 11.3f, lounge1, z1, -1, false, white);
            Inner(hq, core, hq, z1, core + 2.6f, false, navy); Inner(hq, core + 0.15f, x1, core + 0.15f, -1, true, null); Inner(hq + 18, core + 0.2f, hq + 18, core + 9, core + 7.2f, true, null); Inner(hq + 18, core + 9, x1, core + 9, -1, false, T("timber", "#6B4A30"));
            // The edge over the hall: a glass rail. Then the big stairs with an escalator each side.
            float s0 = door - 4, s1 = door + 4, foot = core - 8.5f; foreach (var (a, b) in new[] { (x0 + 0.3f, s0), (s1, hq) }) { Pane(g, V(a, 0, core + 0.12f), V(b, 0, core + 0.12f), Lift0, Lift0 + 1.05f); k.Box(steel, V((a + b) / 2, Lift0 + 1.09f, core + 0.12f), V(b - a, 0.07f, 0.09f), 0, 0.5f, true, true); for (float x = a; x <= b + 0.01f; x += (b - a) / Mathf.Round((b - a) / 2.4f)) k.Box(steel, V(x, Lift0 + 0.52f, core + 0.12f), V(0.05f, 1.05f, 0.05f)); house.Solid(a, core, b, core + 0.24f, Lift0, Lift0 + 1.2f); }
            Steps(k, stone, frame, door - 2.2f, door + 2.2f, foot, core, 0, Lift0, 20); var dark = M("#2A2F35", 0.4f); foreach (int e in new[] { -1, 1 })
            {
                // Each escalator: its truss, black steps, glass sides with a moving rail.
                float ex = door + e * 3.1f; var tilt = Quaternion.LookRotation(V(0, Lift0, core - foot)); float len = Mathf.Sqrt(Lift0 * Lift0 + 8.5f * 8.5f); k.Box(dark, V(ex, Lift0 / 2 - 0.42f, (foot + core) / 2), V(1.5f, 0.8f, len), tilt, Vector2.one * 0.5f, true, true);
                var ride = new GameObject("Escalator steps").AddComponent<AirSlide>(); ride.transform.SetParent(Root, false); ride.Begin(V(0, Lift0, core - foot) / 26, e > 0 ? 0.7f / ((core - foot) / 26) : -0.7f / ((core - foot) / 26)); var steps = New(); for (int i = 0; i < 25; i++) { float t = (i + 0.5f) / 26; var s = steps; s.Box(M("#454B53", 0.6f), V(ex, t * Lift0 - 0.04f, Mathf.Lerp(foot, core, t)), V(1.02f, 0.16f, 0.34f)); s.Box(M("#E3B01F"), V(ex, t * Lift0 + 0.045f, Mathf.Lerp(foot, core, t) - 0.16f), V(1.02f, 0.012f, 0.025f)); } steps.Build(ride.transform, "Steps", false, true);
                for (int i = 0; i < 26; i += 25) { float t = (i + 0.5f) / 26 ; k.Box(i % 2 == 0 ? M("#4A5058", 0.6f) : M("#3A4047", 0.6f), V(ex, t * Lift0 - 0.05f, Mathf.Lerp(foot, core, t)), V(1.02f, 0.16f, 0.34f)); k.Box(M("#E3B01F"), V(ex, t * Lift0 + 0.035f, Mathf.Lerp(foot, core, t) - 0.16f), V(1.02f, 0.012f, 0.025f)); }
                foreach (float dx in new[] { -0.68f, 0.68f }) { k.Box(steel, V(ex + dx, Lift0 / 2 + 0.12f, (foot + core) / 2), V(0.2f, 0.16f, len), tilt, Vector2.one * 0.5f, true, true); k.Box(dark, V(ex + dx, Lift0 / 2 + 1.0f, (foot + core) / 2), V(0.12f, 0.09f, len + 0.5f), tilt, Vector2.one * 0.5f, true, true); if (Clear != null) { Vector3 a = V(ex + dx, 0.2f, foot), b = V(ex + dx, Lift0 + 0.2f, core), up = V(0, 0.8f, 0); g.Quad(Clear, a, a + up, b + up, b, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); g.Quad(Clear, b, b + up, a + up, a, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); } house.Solid(ex + dx - 0.08f, foot, ex + dx + 0.08f, core, 0, Lift0 + 1.2f); }
                Flat(k, M("#8E969E", 0.7f), ex - 0.7f, foot - 1.1f, ex + 0.7f, foot, 0.03f); Flat(k, M("#8E969E", 0.7f), ex - 0.7f, core, ex + 0.7f, core + 1.1f, Lift0 + 0.01f);
            }
            house.Flights.Add(new AirHouse.Flight { R = Rect.MinMaxRect(s0, foot, s1, core), A = foot, B = core, Ya = 0, Yb = Lift0 });
            // Round columns that carry it all.
            foreach (float x in new[] { x0 + 24, door - 13, door + 13, x1 - 18 }) { k.Cyl(white, V(x, 0, core - 1.2f), 0.42f, H - 0.4f, 18); k.Cyl(trim, V(x, 0, core - 1.2f), 0.46f, 0.35f, 18); house.Solid(x - 0.42f, core - 1.62f, x + 0.42f, core - 0.78f, 0, H); }
            g.Build(Root, "Terminal inner glass", false, true);
            // Glass doors that slide apart when you come near.
            foreach (float d in FrontDoors)
            {
                var leaves = new GameObject("Sliding doors").AddComponent<AirDoors>(); leaves.transform.SetParent(Root, false); leaves.transform.localPosition = V(door + d, 0, z0 + 0.2f); foreach (int e in new[] { -1, 1 }) { var t = new GameObject("Leaf").transform; t.SetParent(leaves.transform, false); t.localPosition = V(e * DoorHalf / 2, 0, 0); var l = New(); foreach (int s in new[] { -1, 1 }) l.Box(frame, V(s * (DoorHalf / 2 - 0.04f), DoorHigh / 2, 0), V(0.08f, DoorHigh - 0.04f, 0.06f)); foreach (float y in new[] { 0.07f, 1.0f, DoorHigh - 0.07f }) l.Box(frame, V(0, y, 0), V(DoorHalf, y > 0.5f && y < 2 ? 0.05f : 0.12f, 0.05f), 0, 0.5f, true, true); l.Box(trim, V(0, 1.42f, 0), V(DoorHalf - 0.16f, 0.07f, 0.02f), 0, 0.5f, true, true); if (Clear != null) Pane(l, V(-DoorHalf / 2, 0, 0), V(DoorHalf / 2, 0, 0), 0.1f, DoorHigh - 0.1f); l.Build(t, "Leaf", false, true); leaves.Leaves.Add((t, e)); }
            }
        }

        /// One length of the pier's upstairs hall: solid below, a stone lane between carpets, the west wall and the ceiling.
        void Gallery(Kit k, float x0, float x1, float a, float b, float up, float high)
        {
            var white = T("stucco", "#F4F5F6"); float cz = (a + b) / 2, l = b - a, cx = (x0 + x1) / 2; k.Box(white, V(cx, up / 2 - 0.01f, cz), V(x1 - x0, up - 0.02f, l)); k.Box(white, V(x0 + 0.15f, (up + high) / 2, cz), V(0.3f, high - up, l)); k.Box(M("#F1F2F3", 0.2f), V(cx, high - 0.05f, cz), V(x1 - x0, 0.1f, l), 0, 0.5f, false, true);
            Flat(k, M("#E4E1DA", 0.75f), x0 + 0.3f, a, x0 + 16.6f, b, up); Flat(k, Look.Carpet("#3E5570"), x0 + 16.6f, a, x1 - 0.1f, b, up); var band = M("#8F8A80", 0.7f); Flat(k, band, x0 + 16.4f, a, x0 + 16.6f, b, up + 0.003f); Flat(k, band, x0 + 8.4f, a, x0 + 8.6f, b, up + 0.003f); for (float z = Mathf.Ceil(a / 5.4f) * 5.4f; z < b; z += 5.4f) Flat(k, band, x0 + 0.3f, z - 0.08f, x0 + 16.4f, z + 0.08f, up + 0.004f); for (float z = Mathf.Ceil(a / 2.7f) * 2.7f; z < b; z += 2.7f) k.Box(T("timber", "#C99C6A"), V(cx, high - 0.34f, z), V(x1 - x0 - 0.8f, 0.3f, 0.09f), 0, 0.5f, true, true);
        }
    }

    /// Glass doors in a front: the two halves slide apart when you're close, and shut behind you.
    public class AirDoors : MonoBehaviour
    {
        public readonly List<(Transform T, int Side)> Leaves = new List<(Transform, int)>(); float open;
        void Update()
        {
            var cam = Camera.main; if (cam == null) return; var me = Avatar.Player != null && Avatar.Player.gameObject.activeInHierarchy ? Avatar.Player.position : cam.transform.position; float dx = me.x - transform.position.x, dz = me.z - transform.position.z; float goal = Mathf.Abs(dx) < 3.2f && Mathf.Abs(dz) < 3.6f ? 1 : 0; if (goal == open) return;
            if (open == 0 || open == 1) AirSounds.Under("door", 0.25f); open = Mathf.MoveTowards(open, goal, Mathf.Min(Time.deltaTime, 0.1f) * 2.2f); float t = open * open * (3 - 2 * open); foreach (var (l, e) in Leaves) l.localPosition = new Vector3(e * AirYard.DoorHalf * (0.5f + t * 0.96f), 0, 0);
        }
    }

    /// Steps or plates that all look the same and keep moving one place on, over and over.
    public class AirSlide : MonoBehaviour
    {
        Vector3 step; float speed, now; public void Begin(Vector3 one, float perSecond) { step = one; speed = perSecond; }
        void Update() { now = Mathf.Repeat(now + speed * Mathf.Min(Time.deltaTime, 0.1f), 1); transform.localPosition = step * now; }
    }
}
