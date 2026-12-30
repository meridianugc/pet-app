using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// The Lady Vesper, forty-four meters of somebody else's money, at anchor off Main Beach. She's a real boat in real water:
    /// swim out, climb the stern platform and walk. Aft deck, side deck, salon and the owner's cabin, all at deck level (y 0).
    /// u runs from the stern (0) to the bow (44), v from the sea side (-4.5) to the beach side (4.5).
    public partial class Town
    {
        public const float VesperX = 160, VesperZ = -757, VesperLen = 44, VesperBeam = 4.5f, VesperHouse = 13, VesperBulk = 24, VesperEnd = 33.2f, VesperSide = -3.0f, VesperGateU = 8.5f, VesperRoof = 2.6f;
        /// Set while you ride in the tender, so the sea doesn't take you for a swimmer.
        public static bool Afloat;
        public static Vector3 Vesper(float u, float y, float v) => new Vector3(VesperX + u, y, VesperZ + v);
        public static bool OnVesper(float x, float z) { float u = x - VesperX, v = Mathf.Abs(z - VesperZ); return u >= -2.6f && u <= VesperEnd && v < (u < 0 ? 3.6f : VesperBeam); }
        /// The platform sits just above the water, with five steps up through the transom.
        public static float VesperFloor(float x) { float u = x - VesperX; return u < 0 ? -1.0f : u < 1.5f ? -1.0f + (Mathf.Floor(u / 0.3f) + 1) * 0.2f : 0; }

        void VesperPlace() => Places.Add(new PocketPet.Place { Id = "Lady Vesper", Area = Rect.MinMaxRect(VesperX - 3, VesperZ - 5, VesperX + VesperLen, VesperZ + 5), Far = VesperFar });

        void VesperSolid(float u0, float u1, float v0, float v1) => Solids.Add(Rect.MinMaxRect(VesperX + u0, VesperZ + v0, VesperX + u1, VesperZ + v1));

        /// Up the ladder from the aft deck: the sun deck on the roof and the wheelhouse. In the ship's own meters x is minus v and z is u.
        void VesperTop(Transform on)
        {
            const float r = VesperRoof + 0.2f, a = 18.6f, b = 29.8f; VesperSolid(6.0f, 7.4f, 3.15f, 4.05f);
            Moor(on, new Vessel("vesper", "Lady Vesper", Vesper(0, 0, 0), 90, 0), y =>
            {
                var white = Pt("#F5F3EC", 0.7f); var wood = Sf("panel", "#5E3A22"); var teak = Sf("planks", "#B98A58"); y.Stair(Rect.MinMaxRect(-4.0f, 4.75f, -3.2f, 7.5f), true, 0, r, teak); y.V.Gates.Add(Rect.MinMaxRect(-4.1f, 4.0f, -3.1f, 5.4f));
                y.Deck(teak, null, Rect.MinMaxRect(-4.55f, 7.5f, 4.55f, a), r + 0.012f); y.Deck(Sf("carpet", "#2F4256"), null, Rect.MinMaxRect(-3.4f, a, 3.4f, b), r + 0.02f); foreach (int e in new[] { -1, 1 }) { y.Stop(e * 4.4f - 0.02f, e * 4.4f + 0.02f, r, r + 1, 7.9f, 18.6f); y.Rail(y.Steel, V(Mathf.Min(e * 3.45f, e * 4.4f), r, 18.4f), V(Mathf.Max(e * 3.45f, e * 4.4f), r, 18.4f), 0.95f); }
                y.Stop(-3.05f, 4.4f, r, r + 1, 7.98f, 8.02f); for (int i = 0; i < 4; i++) y.Stop(-1, 1, r, r + 0.45f, 10 + i * 1.7f, 11.3f + i * 1.7f);
                Notch[] Side() => new[] { Pan(20.6f, 2.8f, 0.8f, 1.8f), Pan(24.2f, 3.2f, 0.8f, 1.8f), Pan(27.8f, 2.8f, 0.8f, 1.8f) }; y.House(white, wood, Rect.MinMaxRect(-3.4f, a, 3.4f, b), r, r + 2.15f, new[] { DoorCut(0, 1.3f, 2.0f), Pan(-2.1f, 1.6f, 0.8f, 1.8f), Pan(2.1f, 1.6f, 0.8f, 1.8f) }, new[] { Pan(-2.2f, 2.0f, 0.8f, 1.8f), Pan(0, 2.0f, 0.8f, 1.8f), Pan(2.2f, 2.0f, 0.8f, 1.8f) }, Side(), Side());
                y.Deck(white, Pt("#EDE6D6", 0.35f), Rect.MinMaxRect(-3.75f, a - 0.8f, 3.75f, b + 0.7f), r + 2.27f, null, null, false, 0.14f);
            }, null, VesperWheel, 22);
        }
        static IEnumerator VesperWheel(ShipYard y)
        {
            const float r = VesperRoof + 0.22f, b = 29.7f; var wood = Sf("panel", "#5E3A22"); var dark = Pt("#14181E", 0.8f); var hide = Sf("leather", "#EDE6D6"); y.Bulk(wood, -2.8f, 2.8f, r, r + 0.85f, b - 1.0f, b - 0.35f); y.K.Box(dark, V(0, r + 0.92f, b - 0.68f), V(5.6f, 0.05f, 0.7f), Quaternion.Euler(-14, 0, 0), Vector2.one, true, true);
            for (int i = 0; i < 5; i++) y.K.Box(Shapes.Glow(Shapes.Hex(i % 2 == 0 ? "#6FC3F0" : "#58E08A")), V(-2.2f + i * 1.1f, r + 0.955f, b - 0.66f), V(0.8f, 0.012f, 0.42f), Quaternion.Euler(-14, 0, 0), Vector2.one, true, true); BoatWheel(y, V(0, r + 0.95f, b - 1.12f), 0.26f, Sf("timber", "#7A4A2A"), Pt("#C9A24E", 0.8f), 14); yield return null;
            foreach (int e in new[] { -1, 1 }) { y.K.Cyl(y.Steel, V(e * 1.5f, r, b - 1.9f), 0.06f, 0.55f, 14); y.Box(hide, e * 1.5f - 0.3f, e * 1.5f + 0.3f, r + 0.55f, r + 0.7f, b - 2.15f, b - 1.65f); y.Box(hide, e * 1.5f - 0.29f, e * 1.5f + 0.29f, r + 0.68f, r + 1.35f, b - 2.25f, b - 2.13f); y.Stop(e * 1.5f - 0.3f, e * 1.5f + 0.3f, r, r + 1.3f, b - 2.2f, b - 1.7f); }
            y.Put("loungeDesignSofa", -2.8f, r, 23.4f, 270, 2.2f, 0.85f, 0.95f); y.Put("tableCoffeeGlass", -1.6f, r, 23.4f, 90, 0.9f, 0.4f, 0.6f); y.Put("bookcaseOpenLow", 3.0f, r, 21.2f, 90, 2.0f, 0.9f, 0.4f); y.Put("bouquet", 3.0f, r + 0.9f, 21.2f, 0, 0.35f, 0.45f, 0.35f, false); yield return null;
            y.Bulk(wood, 1.7f, 3.2f, r, r + 0.9f, 23.6f, 25.4f); y.Box(Pt("#DDE8E4", 0.2f), 1.85f, 3.05f, r + 0.9f, r + 0.912f, 23.8f, 25.2f); y.K.Tube(Pt("#C8322E"), V(2.0f, r + 0.92f, 24), V(2.8f, r + 0.92f, 24.9f), 0.008f, 5, false); y.Put("lampSquareTable", 3.0f, r + 0.91f, 23.8f, 0, 0.2f, 0.36f, 0.2f, false); y.Lamp(0, r + 2.1f, 21.5f, 7, 1.7f, "#FFE4BC"); y.Lamp(0, r + 2.1f, 26, 7, 1.7f, "#FFE4BC"); yield return null;
            var w = y.Use("helm", "The Vesper's wheel", V(0, r + 1, b - 0.9f), V(1.2f, 0.8f, 0.7f), V(0, r, b - 1.55f), 0); w.Add(new Act { Name = "Hold the wheel of forty-four meters", Minutes = 8, Main = Need.Fun, Gain = 300, Line = "Somebody else's money steers very nicely." }); w.Add(new Act { Name = "Blow the horn", Minutes = 1, Main = Need.Fun, Gain = 400, Line = "Every head on Main Beach turns.", OnDone = l => l.ShipHorn() }); yield return y.Up("Wheelhouse");
        }

        IEnumerator VesperFar(Transform on)
        {
            var navy = Pt("#16263C", 0.85f); var white = Pt("#F5F3EC", 0.7f); var cream = Pt("#EDE6D6", 0.35f); var teak = Sf("planks", "#B98A58"); var steel = Pt("#C9CED3", 0.9f); var dark = Pt("#14181E", 0.95f); var wood = Sf("panel", "#5E3A22"); var red = Pt("#7E2A26", 0.3f); var gold = Pt("#C9A24E", 0.85f); var lamp = Shapes.Glow(Shapes.Hex("#FFE3B0")); var o = Vector2.zero;
            // ---- The hull. s is the side (positive toward the sea), l the length.
            var k = new Kit { Chart = true }; Vector3 H(float s, float y, float l) => new Vector3(VesperX + l, y, VesperZ - s);
            float B(float l) => VesperBeam * (l < 27 ? Mathf.Lerp(0.95f, 1, Mathf.Min(1, l / 8)) : Mathf.Sqrt(Mathf.Max(0.0006f, 1 - Mathf.Pow((l - 27) / 17f, 2.2f)))); float Top(float l) => 1.0f + 0.9f * Mathf.Pow(Mathf.Clamp01((l - 22) / 22), 1.6f); float Rake(float l, float up) => l + (l > 27 ? (l - 27) / 17 * up * 2.4f : 0);
            const int N = 40; for (int i = 0; i < N; i++)
            {
                float a = 44f * i / N, b = 44f * (i + 1) / N; foreach (int e in new[] { -1, 1 })
                {
                    Vector3 Keel(float l) => H(e * B(l) * 0.45f, -2.3f, Rake(l, -0.6f)); Vector3 Boot(float l) => H(e * B(l) * 0.9f, -1.22f, Rake(l, 0)); Vector3 Line(float l) => H(e * B(l) * 0.905f, -1.08f, Rake(l, 0.05f)); Vector3 Mid(float l) => H(e * B(l) * 0.985f, Top(l) * 0.55f - 0.35f, Rake(l, 0.7f)); Vector3 Sheer(float l) => H(e * B(l), Top(l), Rake(l, 1));
                    void Q(Material m, Vector3 q0, Vector3 q1, Vector3 q2, Vector3 q3) { if (e > 0) k.Quad(m, q0, q1, q2, q3, o, o, o, o); else k.Quad(m, q3, q2, q1, q0, o, o, o, o); }
                    Q(red, Keel(a), Boot(a), Boot(b), Keel(b)); Q(gold, Boot(a), Line(a), Line(b), Boot(b)); Q(navy, Line(a), Mid(a), Mid(b), Line(b)); Q(navy, Mid(a), Sheer(a), Sheer(b), Mid(b));
                    // A wooden cap rail, and the white inside of the bulwark as far as you can walk.
                    k.Tube(teak, Sheer(a), Sheer(b), 0.055f, 8); if (b <= 34) { Vector3 In(float l, float y) => H(e * (B(l) - 0.13f), y, l); Q(white, In(b, 0), In(b, Top(b)), In(a, Top(a)), In(a, 0)); }
                }
                if (b <= 34) k.Quad(teak, H(-B(a), 0, a), H(-B(b), 0, b), H(B(b), 0, b), H(B(a), 0, a), new Vector2(-B(a), a) / 2, new Vector2(-B(b), b) / 2, new Vector2(B(b), b) / 2, new Vector2(B(a), a) / 2);
                else { float d0 = Top(a) - 0.28f, d1 = Top(b) - 0.28f; k.Quad(teak, H(-B(a) * 0.97f, d0, Rake(a, 1)), H(-B(b) * 0.97f, d1, Rake(b, 1)), H(B(b) * 0.97f, d1, Rake(b, 1)), H(B(a) * 0.97f, d0, Rake(a, 1)), new Vector2(-B(a), a) / 2, new Vector2(-B(b), b) / 2, new Vector2(B(b), b) / 2, new Vector2(B(a), a) / 2); }
            }
            k.Build(on, "Hull", true, true); yield return null;

            k = new Kit { Chart = true }; void X(Material m, float u0, float u1, float y0, float y1, float v0, float v1) => k.Box(m, Vesper((u0 + u1) / 2, (y0 + y1) / 2, (v0 + v1) / 2), new Vector3(u1 - u0, y1 - y0, v1 - v0)); void T(Material m, Vector3 a, Vector3 b, float r, int n = 10) => k.Tube(m, a, b, r, n);
            // ---- The stern: a teak platform at the water, steps up the middle, sun pads either side, her name across the transom.
            X(teak, -2.6f, 0.05f, -1.08f, -1.0f, -3.6f, 3.6f); X(white, -2.55f, 0, -1.3f, -1.08f, -3.5f, 3.5f); foreach (float v in new[] { -3.55f, 3.55f }) T(steel, Vesper(-2.55f, -0.97f, v), Vesper(0, -0.97f, v), 0.025f);
            for (int i = 0; i < 5; i++) X(teak, i * 0.3f, 1.55f, -1.0f + i * 0.2f, -0.8f + i * 0.2f, -1.35f, 1.35f); foreach (int e in new[] { -1, 1 }) { float a = e < 0 ? -4.25f : 1.35f, b = e < 0 ? -1.35f : 4.25f; X(navy, 0, 0.16f, -1.3f, 0.5f, a, b); X(white, 0.16f, 1.6f, -0.2f, 0.42f, a, b); X(cream, 0.2f, 1.56f, 0.42f, 0.6f, a + 0.06f, b - 0.06f); X(Pt("#2F4F6F", 0.3f), 1.2f, 1.5f, 0.6f, 0.78f, a + 0.2f, b - 0.2f); VesperSolid(-0.02f, 1.6f, a, b); T(steel, Vesper(0.1f, -0.1f, e * 1.42f), Vesper(1.5f, 0.9f, e * 1.42f), 0.022f); T(steel, Vesper(0.1f, -1, e * 1.42f), Vesper(0.1f, -0.1f, e * 1.42f), 0.022f); T(steel, Vesper(1.5f, 0, e * 1.42f), Vesper(1.5f, 0.9f, e * 1.42f), 0.022f); }
            // A ladder down into the water.
            foreach (float v in new[] { 2.3f, 2.75f }) T(steel, Vesper(-2.66f, -0.6f, v), Vesper(-2.66f, -2.4f, v), 0.02f); for (int i = 0; i < 6; i++) T(steel, Vesper(-2.66f, -0.95f - i * 0.27f, 2.3f), Vesper(-2.66f, -0.95f - i * 0.27f, 2.75f), 0.016f);
            // The sides you can't walk through, and the gate on the sea side where the jet ski lies.
            VesperSolid(0, VesperEnd, VesperBeam - 0.2f, VesperBeam + 0.15f); VesperSolid(0, VesperEnd, -VesperBeam - 0.15f, -VesperBeam + 0.2f); VesperSolid(VesperEnd, VesperLen + 2.4f, -VesperBeam, VesperBeam);
            foreach (float u in new[] { VesperGateU - 0.6f, VesperGateU + 0.6f }) T(steel, Vesper(u, 0, -4.32f), Vesper(u, 1.16f, -4.32f), 0.03f); T(steel, Vesper(VesperGateU - 0.6f, 1.1f, -4.32f), Vesper(VesperGateU + 0.6f, 1.1f, -4.32f), 0.02f); for (int i = 0; i < 4; i++) X(teak, VesperGateU - 0.45f, VesperGateU + 0.45f, -1.15f + i * 0.4f, -1.1f + i * 0.4f, -4.85f, -4.45f);
            k.Build(on, "Stern", true, true); yield return null;

            // ---- The deckhouse.
            k = new Kit { Chart = true };
            void Solid(Material inside, float u0, float u1, float v0, float v1, float y0, float y1) { X(inside, u0, u1, y0, y1, v0, v1); }
            // Along the boat (v fixed) and across it (u fixed), each with one doorway.
            void Along(Material m, float u0, float u1, float v, float door) { foreach (var (a, b) in new[] { (u0, door - 0.55f), (door + 0.55f, u1) }) { Solid(m, a, b, v - 0.06f, v + 0.06f, 0, VesperRoof); VesperSolid(a, b, v - 0.1f, v + 0.1f); } Solid(m, door - 0.55f, door + 0.55f, v - 0.06f, v + 0.06f, 2.1f, VesperRoof); foreach (float e in new[] { -0.55f, 0.55f }) X(gold, door + e - 0.03f, door + e + 0.03f, 0, 2.1f, v - 0.08f, v + 0.08f); }
            void Across(Material m, float u, float v0, float v1, float d0, float d1) { foreach (var (a, b) in new[] { (v0, d0), (d1, v1) }) { Solid(m, u - 0.06f, u + 0.06f, a, b, 0, VesperRoof); VesperSolid(u - 0.1f, u + 0.1f, a, b); } Solid(m, u - 0.06f, u + 0.06f, d0, d1, 2.1f, VesperRoof); foreach (float v in new[] { d0, d1 }) X(gold, u - 0.08f, u + 0.08f, 0, 2.1f, v - 0.03f, v + 0.03f); }
            const float hv = VesperBeam - 0.14f; Along(white, VesperHouse, VesperEnd, VesperSide, 30.5f); Across(white, VesperHouse, VesperSide, hv, -1.3f, 2.7f); Across(wood, VesperBulk, VesperSide, hv, 0.45f, 1.55f);
            // The forward end, with the owner's built-in: shelves, and a picture with something behind it.
            Solid(wood, VesperEnd - 0.08f, VesperEnd + 0.1f, VesperSide, hv, 0, VesperRoof); Solid(white, VesperEnd - 0.05f, VesperEnd + 0.1f, -hv, VesperSide, 0, VesperRoof); VesperSolid(VesperEnd - 0.1f, VesperEnd + 0.2f, -hv, hv);
            const float cu = VesperEnd - 0.62f; X(wood, cu, VesperEnd, 0, 1.12f, 1.2f, 3.2f); X(wood, cu, VesperEnd, 1.82f, VesperRoof, 1.2f, 3.2f); X(wood, cu, VesperEnd, 1.12f, 1.82f, 1.2f, 1.8f); X(wood, cu, VesperEnd, 1.12f, 1.82f, 2.6f, 3.2f); X(dark, VesperEnd - 0.12f, VesperEnd - 0.1f, 1.12f, 1.82f, 1.8f, 2.6f); VesperSolid(cu, VesperEnd, 1.2f, 3.2f);
            // The beach side: solid to the rail, a long open window, a header.
            X(white, VesperHouse, VesperEnd, 0, 1.02f, hv - 0.06f, hv + 0.02f); X(white, VesperHouse, VesperEnd, 2.12f, VesperRoof, hv - 0.06f, hv + 0.1f); for (float u = VesperHouse; u <= VesperEnd; u += 2.02f) X(dark, u - 0.05f, u + 0.05f, 1.02f, 2.12f, hv - 0.06f, hv + 0.08f); X(teak, VesperHouse, VesperEnd, 1.02f, 1.06f, hv - 0.14f, hv + 0.1f);
            // Roof, reaching back over half the aft deck; ceilings underneath; posts.
            X(white, 7.5f, 34.6f, VesperRoof, VesperRoof + 0.2f, -4.6f, 4.6f); X(cream, 7.6f, 34.4f, VesperRoof - 0.015f, VesperRoof, -4.5f, 4.5f); foreach (float v in new[] { -4.2f, 4.2f }) T(steel, Vesper(7.9f, 0.95f, v), Vesper(7.9f, VesperRoof, v), 0.05f, 14); for (float u = 9; u < 33; u += 2) foreach (float v in new[] { -3.7f, 0f, 3.6f }) { if (v == 0 && u > 23 && u < 25) continue; k.Cyl(lamp, Vesper(u, VesperRoof - 0.03f, v), 0.07f, 0.012f, 14); }
            k.Build(on, "Deckhouse", true, true); yield return null;

            // ---- Up top: the wheelhouse with its raked glass, the flybridge, the arch, radar and flags.
            k = new Kit { Chart = true }; const float r = VesperRoof + 0.2f; void Slab(Material m, float u0, float u1, float t0, float t1, float y0, float y1, float w0, float w1)
            {
                var c = new[] { Vesper(u0, y0, -w0), Vesper(u1, y0, -w0), Vesper(u1, y0, w0), Vesper(u0, y0, w0) }; var t = new[] { Vesper(t0, y1, -w1), Vesper(t1, y1, -w1), Vesper(t1, y1, w1), Vesper(t0, y1, w1) }; for (int i = 0; i < 4; i++) { int j = (i + 1) % 4; k.Quad(m, c[i], t[i], t[j], c[j], o, o, o, o); } k.Quad(m, t[0], t[3], t[2], t[1], o, o, o, o);
            }
            Slab(white, 29.9f, 35.5f, 29.9f, 34.2f, r, r + 0.75f, 3.7f, 3.4f);   // the wheelhouse itself is one you can walk into: VesperTop
             Slab(dark, 33.4f, 37.4f, 33.4f, 34.5f, 1.55f, VesperRoof, 4.0f, 3.9f); Slab(white, 33.2f, 38.2f, 33.2f, 37.4f, 0.9f, 1.55f, 4.1f, 4.0f);
            foreach (int e in new[] { -1, 1 }) { T(white, Vesper(20, r + 2.2f, e * 3.0f), Vesper(18.4f, r + 3.5f, e * 2.2f), 0.13f, 14); T(steel, Vesper(8, r + 0.95f, e * 4.4f), Vesper(18, r + 0.95f, e * 4.4f), 0.022f); T(steel, Vesper(8, r + 0.5f, e * 4.4f), Vesper(18, r + 0.5f, e * 4.4f), 0.014f); for (float u = 8; u <= 18; u += 2) T(steel, Vesper(u, r, e * 4.4f), Vesper(u, r + 0.95f, e * 4.4f), 0.018f); k.Dome(white, Vesper(18.6f, r + 3.5f, e * 1.5f), 0.42f, 0.6f, 20, 8); }
            X(white, 17.9f, 18.9f, r + 3.38f, r + 3.5f, -2.3f, 2.3f); T(steel, Vesper(8, r + 0.95f, -4.4f), Vesper(8, r + 0.95f, 3.05f), 0.022f); T(steel, Vesper(8, r, 3.05f), Vesper(8, r + 0.95f, 3.05f), 0.022f); T(steel, Vesper(18.4f, r + 3.5f, 0), Vesper(18.4f, r + 5.2f, 0), 0.04f); X(white, 18.3f, 18.5f, r + 4.1f, r + 4.22f, -0.75f, 0.75f); k.Dome(Shapes.Glow(Shapes.Hex("#FFF6E0")), Vesper(18.4f, r + 5.2f, 0), 0.06f, 0.09f, 10, 4);
            for (int i = 0; i < 4; i++) { X(white, 10 + i * 1.7f, 11.3f + i * 1.7f, r, r + 0.3f, -1.0f, 1.0f); X(cream, 10 + i * 1.7f, 11.3f + i * 1.7f, r + 0.3f, r + 0.42f, -0.95f, 0.95f); }
            T(steel, Vesper(-0.1f, 0.5f, 0.0f), Vesper(-0.9f, 2.3f, 0), 0.022f); var flag = Pt("#23416B", 0.1f); for (int i = 0; i < 6; i++) { float a = i / 6f, b = (i + 1) / 6f; Vector3 F(float t, float y) => Vesper(-0.75f - t * 1.0f, y - t * 0.25f, Mathf.Sin(t * 7) * 0.08f); k.Quad(flag, F(a, 1.5f), F(a, 2.15f), F(b, 2.15f), F(b, 1.5f), o, o, o, o); k.Quad(flag, F(b, 1.5f), F(b, 2.15f), F(a, 2.15f), F(a, 1.5f), o, o, o, o); }
            // Bow: rail, windlass, chain into the water.
            for (int i = 0; i < 12; i++) foreach (int e in new[] { -1, 1 }) { float a = 34 + i * 0.8f, b = a + 0.8f; Vector3 R(float l, float y) => H(e * B(l) * 0.98f, Top(l) + y, Rake(l, 1)); T(steel, R(a, 0.75f), R(b, 0.75f), 0.022f); T(steel, R(a, 0.38f), R(b, 0.38f), 0.013f, 6); T(steel, R(a, 0), R(a, 0.75f), 0.018f, 8); }
            k.Cyl(steel, Vesper(41, 1.5f, 0), 0.16f, 0.35f, 18); X(steel, 40.6f, 41.4f, 1.42f, 1.52f, -0.35f, 0.35f); T(steel, Vesper(46.0f, 1.6f, 0), Vesper(49.5f, -2.6f, 0.4f), 0.035f, 8); k.Build(on, "Upper works", true, true); yield return null; VesperTop(on); yield return null;

            // Strings of lights: along the rails, over the aft deck, up to the mast.
            k = new Kit(); void String(Vector3 a, Vector3 b, float sag, int n) { Vector3 At(float t) => Vector3.Lerp(a, b, t) + Vector3.down * (sag * 4 * t * (1 - t)); for (int i = 0; i < n; i++) k.Tube(dark, At(i / (float)n), At((i + 1f) / n), 0.006f, 4, false); for (int i = 1; i < n; i++) k.Dome(lamp, At(i / (float)n) + Vector3.down * 0.07f, 0.035f, 0.07f, 8, 4); }
            String(Vesper(46, 3, 0), Vesper(18.4f, r + 5.1f, 0), 0.7f, 30); String(Vesper(18.4f, r + 5.1f, 0), Vesper(-0.9f, 2.3f, 0), 0.9f, 26); foreach (float v in new[] { -4.2f, -1.4f, 1.4f, 4.2f }) String(Vesper(7.6f, 2.55f, v), Vesper(1.6f, 2.3f, v * 0.6f), 0.35f, 9); foreach (float v in new[] { -2.5f, 2.5f }) k.Tube(steel, Vesper(1.6f, 0.4f, v), Vesper(1.6f, 2.32f, v), 0.022f, 8); k.Build(on, "Deck lights", false, true); yield return null;

            // ---- Furniture.
            GameObject F2(string n, float u, float y, float v, float yaw, float w, float h, float d, bool block = true) { var g = Fit.Make(on, n, Vesper(u, y, v), yaw, new Vector3(w, h, d), Mathf.RoundToInt(u * 3 + v * 7)); if (block) { bool turn = Mathf.Abs(Mathf.Sin(yaw * Mathf.Deg2Rad)) > 0.7f; float hu = (turn ? d : w) / 2, hw = (turn ? w : d) / 2; VesperSolid(u - hu, u + hu, v - hw, v + hw); } return g; }
            F2("djDesk", 11.6f, 0, 3.2f, 0, 1.7f, 1.05f, 0.7f); foreach (float u in new[] { 10.3f, 12.6f }) F2("speakerStack", u, 0, 3.75f, 0, 0.6f, 1.5f, 0.55f); F2("longBar", 5.2f, 0, -3.35f, 180, 2.6f, 1.08f, 0.7f); yield return null;
            F2("highTable", 4.4f, 0, 1.6f, 0, 0.7f, 1.08f, 0.7f); F2("highTable", 8.2f, 0, 0.2f, 0, 0.7f, 1.08f, 0.7f); F2("bottleService", 4.4f, 1.08f, 1.6f, 0, 0.4f, 0.4f, 0.4f, false); foreach (var (u, v) in new[] { (2.2f, 3.6f), (12.6f, -2.2f) }) F2("palmPot", u, 0, v, 0, 0.9f, 1.8f, 0.9f, false); yield return null;
            // Salon: bar, piano, sofas, a rug, pictures.
            F2("homeRug", 18.2f, 0.012f, 0.6f, 90, 4.2f, 0.02f, 3.0f, false); F2("grandPiano", 21.9f, 0, 2.7f, 270, 1.5f, 1.0f, 1.9f); F2("backBar", 16.6f, 0, -2.6f, 0, 3.0f, 2.1f, 0.5f); F2("longBar", 16.6f, 0, -1.35f, 180, 3.0f, 1.08f, 0.7f); F2("spaDesk", 21.6f, 0, -2.45f, 0, 1.8f, 1.0f, 0.6f); yield return null;
            F2("bouquet", 21.6f, 1.0f, -2.45f, 0, 0.4f, 0.5f, 0.4f, false); F2("trophyShelf", 23.75f, 0, -1.6f, 90, 1.4f, 2.0f, 0.36f); F2("chandelier", 18.4f, 1.95f, 0.8f, 0, 0.8f, 0.6f, 0.8f, false); F2("sculpture", 14.0f, 0, 3.5f, 0, 0.5f, 1.6f, 0.5f); yield return null;
            // The owner's cabin.
            k = new Kit { Chart = true }; X(wood, 24.1f, 24.25f, 0, 1.35f, 2.0f, 4.2f); X(wood, 24.2f, 26.3f, 0, 0.32f, 2.1f, 4.1f); X(cream, 24.25f, 26.25f, 0.32f, 0.56f, 2.15f, 4.05f); X(Pt("#243B55", 0.2f), 25.0f, 26.28f, 0.56f, 0.6f, 2.12f, 4.08f); foreach (float v in new[] { 2.65f, 3.55f }) k.Box(Pt("#F7F4EA", 0.1f), Vesper(24.6f, 0.64f, v), new Vector3(0.42f, 0.15f, 0.7f), 0, 0.07f, true, true); VesperSolid(24.1f, 26.3f, 2.05f, 4.15f);
            X(Sf("carpet", "#36485C"), 24.1f, VesperEnd - 0.08f, 0.004f, 0.016f, VesperSide + 0.06f, hv - 0.06f); X(wood, 28.6f, 30.6f, 0.72f, 0.76f, 3.45f, 4.2f); foreach (float u in new[] { 28.65f, 30.5f }) X(wood, u, u + 0.06f, 0, 0.72f, 3.5f, 4.15f); VesperSolid(28.6f, 30.6f, 3.45f, 4.2f); X(dark, 29.3f, 29.9f, 0.76f, 0.78f, 3.65f, 4.0f); X(wood, 24.1f, 24.7f, 0, 2.3f, -2.9f, -0.6f); for (int i = 0; i < 3; i++) T(gold, Vesper(24.72f, 1.0f, -2.35f + i * 0.72f), Vesper(24.72f, 1.35f, -2.35f + i * 0.72f), 0.012f); VesperSolid(24.1f, 24.72f, -2.9f, -0.6f); k.Build(on, "Owner's cabin", true, true); yield return null;
            // Somewhere to sit, somewhere to write, things a man who lives aboard leaves lying about.
            F2("homeRug", 28.0f, 0.018f, 0.4f, 90, 3.4f, 0.02f, 2.4f, false); F2("loungeDesignChair", 27.2f, 0, -0.7f, 60, 0.8f, 0.95f, 0.8f); F2("tableCoffeeGlass", 28.3f, 0, 0.2f, 0, 0.9f, 0.4f, 0.6f); F2("bottleService", 28.3f, 0.4f, 0.2f, 0, 0.36f, 0.36f, 0.36f, false); F2("loungeDesignSofa", 32.55f, 0, -0.3f, 270, 1.9f, 0.8f, 0.85f); yield return null;
            F2("chairDesk", 29.6f, 0, 2.85f, 0, 0.6f, 1.0f, 0.6f); F2("lampSquareTable", 28.95f, 0.76f, 3.95f, 0, 0.26f, 0.42f, 0.26f, false); F2("bookcaseOpenLow", 27.6f, 0, -2.72f, 0, 2.0f, 0.9f, 0.36f); F2("lampRoundTable", 26.95f, 0.9f, -2.72f, 0, 0.26f, 0.44f, 0.26f, false); F2("sculpture", 28.2f, 0.9f, -2.72f, 0, 0.24f, 0.5f, 0.24f, false); yield return null;
            F2("sideTableDrawers", 24.45f, 0, 1.72f, 90, 0.42f, 0.56f, 0.42f); F2("lampRoundTable", 24.45f, 0.56f, 1.72f, 0, 0.24f, 0.4f, 0.24f, false); F2("palmPot", 32.6f, 0, -2.45f, 0, 0.6f, 1.5f, 0.6f); F2("viewScope", 31.6f, 0, 3.75f, 0, 0.5f, 1.4f, 0.5f);
            Sign(Vesper(-0.03f, -0.35f, 2.85f), 90, "LADY VESPER", "#16263C", 2.4f, 0.34f, on); Sign(Vesper(-0.03f, -0.35f, -2.85f), 90, "PALM SHORES", "#16263C", 2.0f, 0.24f, on);
        }
    }
}
