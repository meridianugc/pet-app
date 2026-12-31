using UnityEngine;

namespace PocketPet
{
    /// The tower's insides: the approach radar room at the bottom, stairs that wind up the shaft round a post, and the glass
    /// room at the top with a gap in its floor where you come up. The outside is AirYard.Tower.
    public partial class AirYard
    {
        /// The stairs: how far out they reach, the angle they start at (straight in from the door, which looks east), and how
        /// much of the floor at the top is open for them.
        const float StairR = 2.2f, PostR = 0.5f, StairFrom = 90, GapFrom = 140, GapWide = 130, BaseTop = 4.1f, DrumFrom = 62, DrumTo = 112;
        const int StairTurns = 4;

        static Vector3 Round(float angle, float r) => Quaternion.Euler(0, angle, 0) * V(0, 0, r);
        /// Part of a flat ring, seen from above or from below.
        static void Slice(Kit k, Material m, Vector3 at, float r0, float r1, float a0, float a1, bool up)
        {
            int n = Mathf.Max(1, Mathf.CeilToInt((a1 - a0) / 12)); for (int i = 0; i < n; i++)
            {
                float a = Mathf.Lerp(a0, a1, i / (float)n), b = Mathf.Lerp(a0, a1, (i + 1) / (float)n); Vector3 p = at + Round(a, r0), q = at + Round(a, r1), s = at + Round(b, r1), t = at + Round(b, r0); Vector2 U(Vector3 v) => V2(v.x, v.z) * 0.5f;
                if (up) k.Quad(m, p, q, s, t, U(p), U(q), U(s), U(t)); else k.Quad(m, t, s, q, p, U(t), U(s), U(q), U(p));
            }
        }
        static Vector2 V2(float x, float y) => new Vector2(x, y);

        /// The rules: where the stairs and the floors are, and the round walls.
        void TowerRules(AirHouse h, Vector3 at, float bw, float bd, float drum, float cabY, float cabR)
        {
            h.Areas.Add(Rect.MinMaxRect(at.x - bw, at.z - bd, at.x + bw, at.z + bd)); h.Floor(at.x - bw, at.z - bd, at.x + bw + 0.01f, at.z + bd, 0); float rise = cabY / (StairTurns + 0.5f); var c = V2(at.x, at.z);
            h.Stairs = new AirHouse.Winding { C = c, R0 = PostR, R1 = StairR + 0.1f, Y0 = 0, Y1 = cabY, Rise = rise, A0 = StairFrom }; h.Top = new AirHouse.Round { C = c, R = cabR, Y = cabY, GapA = GapFrom, GapW = GapWide, GapR = StairR + 0.1f };
            const float Door = 0.95f, Thick = 0.25f; h.Solid(at.x - bw, at.z - bd, at.x + bw, at.z - bd + Thick, 0, BaseTop); h.Solid(at.x - bw, at.z + bd - Thick, at.x + bw, at.z + bd, 0, BaseTop); h.Solid(at.x - bw, at.z - bd, at.x - bw + Thick, at.z + bd, 0, BaseTop); h.Solid(at.x + bw - Thick, at.z - bd, at.x + bw, at.z - Door, 0, BaseTop); h.Solid(at.x + bw - Thick, at.z + Door, at.x + bw, at.z + bd, 0, BaseTop);
            h.Shut = (q, y) =>
            {
                var o = q - c; float r = o.magnitude, a = Mathf.Repeat(Mathf.Atan2(o.x, o.y) * Mathf.Rad2Deg, 360); if (r < PostR && y < cabY - 0.3f) return true;
                if (y > cabY - 0.25f)
                {
                    // At the top: the desks all round, less the two places you can step up to the glass, and the rail round the stairs.
                    bool lookout = Mathf.Abs(Mathf.DeltaAngle(a, 45)) < 17 || Mathf.Abs(Mathf.DeltaAngle(a, 225)) < 17; if (r > (lookout ? cabR - 0.35f : cabR * 0.82f - 0.42f)) return true; float into = Mathf.Repeat(a - GapFrom, 360); return into < GapWide - 16 && r > StairR + 0.02f && r < StairR + 0.2f;
                }
                if (y > 3) return r > StairR && r < bw * 2; if (r > StairR && r < drum + 0.1f && (a < DrumFrom || a > DrumTo)) return true;
                // Down in the drum the first steps are too low to walk under.
                if (y < 0.3f && r < StairR + 0.1f) { float step = Mathf.Repeat(a - StairFrom, 360) / 360 * rise; return step > 0.75f && step < 2.1f; } return false;
            };
        }

        /// The base as a room, the shaft's inner wall, the stairs in it and the floor at the top.
        void TowerCore(Kit k, Vector3 at, float bw, float bd, float drum, float high, float cabY, float cabR, string hex)
        {
            var conc = T("concrete", "#DEDBD3"); var white = M("#EDEEF0", 0.2f); var frame = M("#2E3640", 0.5f); var steel = M("#9BA3AB", 0.6f); var glow = G("#FFF6E2"); var tread = T("concrete", "#B9BDC1"); var glass = M("#33475A", 0.9f); const float Door = 0.95f, Thick = 0.25f; float mid = BaseTop / 2;
            foreach (int e in new[] { -1, 1 }) { k.Box(conc, at + V(0, mid, e * (bd - Thick / 2)), V(bw * 2, BaseTop, Thick)); k.Box(conc, at + V(bw - Thick / 2, mid, e * (Door + bd) / 2), V(Thick, BaseTop, bd - Door)); k.Box(frame, at + V(bw - Thick / 2, 1.2f, e * Door), V(0.34f, 2.4f, 0.12f)); } k.Box(conc, at + V(-bw + Thick / 2, mid, 0), V(Thick, BaseTop, bd * 2 - Thick * 2)); k.Box(conc, at + V(bw - Thick / 2, (2.4f + BaseTop) / 2, 0), V(Thick, BaseTop - 2.4f, Door * 2), 0, 0.5f, true, true); k.Box(frame, at + V(bw - Thick / 2, 2.4f, 0), V(0.34f, 0.12f, Door * 2), 0, 0.5f, true, true);
            Flat(k, Look.Carpet("#39424E"), at.x - bw, at.z - bd, at.x + bw - Thick, at.z + bd, 0.03f); Flat(k, M("#3A3F45", 0.15f), at.x + bw - 1.4f, at.z - 0.9f, at.x + bw + 0.2f, at.z + 0.9f, 0.04f);
            // The ceiling and the flat roof over it, with the shaft going through.
            foreach (var (y, up, m) in new[] { (BaseTop, false, white), (BaseTop + 0.4f, true, M("#A9ADB1", 0.2f)) })
            {
                Slice(k, m, at + V(0, y, 0), StairR + 0.08f, 3.6f, 0, 360, up); void Rest(float x0, float z0, float x1, float z1) { Vector3 p = at + V(x0, y, z0), q = at + V(x0, y, z1), s = at + V(x1, y, z1), t = at + V(x1, y, z0); Vector2 U(Vector3 v) => V2(v.x, v.z) * 0.5f; if (up) k.Quad(m, p, q, s, t, U(p), U(q), U(s), U(t)); else k.Quad(m, t, s, q, p, U(t), U(s), U(q), U(p)); }
                Rest(-bw, -bd, -2.5f, bd); Rest(2.5f, -bd, bw, bd); Rest(-2.5f, 2.5f, 2.5f, bd); Rest(-2.5f, -bd, 2.5f, -2.5f);
            }
            // The drum the stairs stand in: open toward the door, white inside and lit.
            float wide = 360 - (DrumTo - DrumFrom); k.Ring(conc, at, drum, BaseTop, 40, DrumTo, DrumTo + wide); k.Ring(white, at, StairR + 0.08f, BaseTop, 40, DrumTo, DrumTo + wide, true); foreach (float a in new[] { DrumFrom, DrumTo }) k.Box(frame, at + Round(a, (drum + StairR) / 2) + V(0, mid, 0), V(0.14f, BaseTop, drum - StairR + 0.1f), a, 0.5f); k.Ring(white, at + V(0, BaseTop, 0), StairR + 0.08f, high - BaseTop + 0.4f, 40, 0, 360, true); k.Ring(M(hex, 0.4f), at + V(0, BaseTop, 0), StairR + 0.07f, 0.4f, 40, 0, 360, true);
            // The post and the steps round it, a rail along the wall and one round the post.
            k.Cyl(M("#D3D6DA", 0.35f), at, PostR, cabY, 20, false); float rise = cabY / (StairTurns + 0.5f); int n = Mathf.RoundToInt((StairTurns + 0.5f) * 32); for (int i = 0; i < n; i++)
            {
                float a = StairFrom + (i + 0.5f) * 360f / 32, y = (i + 1) * rise / 32; var o = at + V(0, y, 0); k.Box(tread, o + Round(a, (PostR + StairR) / 2 + 0.03f) - V(0, 0.05f, 0), V(0.36f, 0.09f, StairR - PostR + 0.06f), a, 0.5f, true, true); if (i % 2 == 0) k.Box(M("#E3B01F", 0.3f), o + Round(a - 5, (PostR + StairR) / 2) + V(0, 0.002f, 0), V(0.03f, 0.012f, StairR - PostR), a - 5, 0.5f);
                float b = a + 360f / 32; k.Tube(steel, o + Round(a, StairR - 0.02f) + V(0, 0.95f, 0), o + Round(b, StairR - 0.02f) + V(0, 0.95f + rise / 32, 0), 0.025f, 5, false); k.Tube(steel, o + Round(a, PostR + 0.09f) + V(0, 0.95f, 0), o + Round(b, PostR + 0.09f) + V(0, 0.95f + rise / 32, 0), 0.022f, 5, false); if (i % 8 == 4) { k.Box(glow, o + Round(a, StairR + 0.05f) + V(0, 2.0f, 0), V(0.5f, 0.16f, 0.06f), a, 0.5f, true, true); k.Tube(steel, o + Round(a, StairR + 0.06f) + V(0, 0.95f, 0), o + Round(a, StairR - 0.02f) + V(0, 0.95f, 0), 0.015f, 4, false); }
            }
            // How high you are, painted on the wall each time round.
            for (int t = 1; t < StairTurns; t++) Sign(at + Round(270, StairR + 0.02f) + V(0, t * rise + rise / 2 + 1.75f, 0), 90, Mathf.RoundToInt(t * rise + rise / 2) + " M", hex, 0.9f, 0.34f);
            // The floor up there, its underside, and the rail round the hole.
            foreach (bool up in new[] { true, false }) { var m = up ? Look.Carpet("#4A5260") : white; float y = up ? cabY : high - 0.02f; Slice(k, m, at + V(0, y, 0), StairR + 0.1f, up ? cabR : cabR * 1.2f, 0, 360, up); Slice(k, m, at + V(0, y, 0), 0, StairR + 0.1f, GapFrom + GapWide, GapFrom + 360, up); }
            { float y = cabY; k.Ring(white, at + V(0, high - 0.02f, 0), StairR + 0.1f, cabY - high + 0.02f, 40, GapFrom, GapFrom + GapWide, true); Vector3 At(float a, float h) => at + Round(a, StairR + 0.12f) + V(0, y + h, 0); const float To = GapWide - 16; for (int i = 0; i < 10; i++) { float a = GapFrom + To * i / 10, b = GapFrom + To * (i + 1) / 10; foreach (float h in new[] { 0.5f, 1.05f }) k.Tube(steel, At(a, h), At(b, h), 0.028f, 6, false); k.Cyl(steel, At(a, 0), 0.022f, 1.05f, 6); } k.Cyl(steel, At(GapFrom + To, 0), 0.03f, 1.07f, 8); foreach (float h in new[] { 0.5f, 1.05f }) k.Tube(steel, At(GapFrom, h), at + V(0, y + h, 0), 0.028f, 6, false); k.Cyl(steel, at + V(0, y, 0), 0.05f, 1.1f, 10); }
        }

        /// What stands in the tower: radar at the bottom, and up in the glass room strips for every flight, radios, binoculars and people at work.
        public void InTower(Vector3 at, float high, float r, string hex)
        {
            float bw = r * 1.25f, bd = r * 1.05f, cabY = high + 0.45f, cabR = r * 0.9f; var k = New(true); var dark = M("#22272D", 0.5f); var steel = M("#C9CED3", 0.75f); ground = 0; Town.Fit.Look = Style("#3C444D", "#2B3138", "#E8742A", "#3A424B", "#2D4A6A");
            // Two round radar screens and the desks they're in, racks humming at the back, clocks, a coffee corner.
            for (int i = 0; i < 2; i++)
            {
                float x = at.x - 1.9f + i * 3.4f, z = at.z + bd - 0.95f; k.Box(dark, V(x, 0.42f, z), V(2.8f, 0.84f, 0.95f)); k.Box(M("#3A424B", 0.4f), V(x, 1.2f, z + 0.25f), V(2.8f, 0.75f, 0.45f), Quaternion.Euler(-14, 0, 0), Vector2.one * 0.5f, true, true); var q = Quaternion.Euler(-14, 0, 0); var c = V(x, 1.24f, z + 0.25f) + q * V(0, 0, -0.235f); void Ring(float rr, string hexR, float l) { for (int a = 0; a < 24; a++) k.Tube(G(hexR), c + q * V(Mathf.Cos(a * 15 * Mathf.Deg2Rad) * rr, Mathf.Sin(a * 15 * Mathf.Deg2Rad) * rr, l), c + q * V(Mathf.Cos((a + 1) * 15 * Mathf.Deg2Rad) * rr, Mathf.Sin((a + 1) * 15 * Mathf.Deg2Rad) * rr, l), 0.004f, 3, false); }
                k.Tube(M("#0B2A1C", 0.6f), c, c + q * V(0, 0, -0.012f), 0.33f, 28); foreach (float rr in new[] { 0.32f, 0.21f, 0.1f }) Ring(rr, "#2F9E62", -0.016f); k.Tube(G("#7CFFB0"), c + q * V(0, 0, -0.018f), c + q * V(0.22f, 0.22f, -0.018f), 0.006f, 3, false); for (int b = 0; b < 6; b++) { float a = b * 1.9f + i, d = 0.08f + b * 0.038f; k.Box(G(b == 3 ? "#FF7A2A" : "#B6FFD0"), c + q * V(Mathf.Cos(a) * d, Mathf.Sin(a) * d, -0.02f), V(0.018f, 0.018f, 0.004f), q, Vector2.one, true, true); }
                foreach (int e in new[] { -1, 1 }) { k.Box(G("#3E8FD8"), V(x + e * 0.95f, 1.24f, z + 0.25f) + q * V(0, 0, -0.232f), V(0.62f, 0.42f, 0.01f), q, Vector2.one, true, true); k.Box(G("#F2B93A"), V(x + e * 0.95f, 1.3f, z + 0.25f) + q * V(0, 0, -0.24f), V(0.4f, 0.05f, 0.01f), q, Vector2.one, true, true); } Set(k, "chairDesk", x, z - 0.95f, 180, 0.6f, 1.05f, 0.6f, false); if (i == 0) Somebody(x, z - 0.95f, 0, Gesture.Kind.Type, "Suit_Female", 0.5f); Stop(x - 1.4f, z - 0.5f, x + 1.4f, z + 0.6f);
            }
            Sign(at + V(-0.2f, 2.9f, bd - 0.27f), 180, "APPROACH", hex, 2.4f, 0.4f); for (int i = 0; i < 3; i++) Set(k, "serverRack", at.x - bw + 0.65f, at.z + 1.4f - i * 1.05f, 90, 1.0f, 1.9f, 0.7f); Set(k, "kitchenCabinet", at.x - 1.2f, at.z - bd + 0.6f, 0, 1, 0.92f, 0.62f); Set(k, "kitchenCoffeeMachine", at.x - 1.2f, at.z - bd + 0.6f, 0, 0.4f, 0.42f, 0.36f, false, 0.92f); Set(k, "kitchenSink", at.x - 0.2f, at.z - bd + 0.6f, 0, 1, 0.92f, 0.62f); Set(k, "loungeSofa", at.x - 3.7f, at.z - bd + 0.8f, 0, 2.0f, 0.85f, 0.9f); Set(k, "coatRack", at.x + bw - 0.7f, at.z - bd + 0.7f, 0, 0.45f, 1.8f, 0.45f); Set(k, "bookcaseOpen", at.x + 2.9f, at.z - bd + 0.5f, 0, 1.6f, 2.0f, 0.4f); Tree(k, at.x + bw - 0.8f, at.z + bd - 0.8f, 2.2f); Set(k, "waterCooler", at.x + 1.1f, at.z - bd + 0.5f, 0, 0.36f, 1.25f, 0.36f);
            WeatherMap(k, at + V(-bw + 0.36f, 2.0f, 3.6f), 90, 2.6f, 1.5f); foreach (float x in new[] { -4.4f, 4.4f }) foreach (float z in new[] { -3f, 3f }) Panel(k, at.x + x, BaseTop - 0.06f, at.z + z, 1.8f, 0.5f); RadarWalls(k, at, bw, bd, hex); Up(k, "Radar room");
            // Up top: what's on the desks, the binoculars and the light gun at the two lookouts, a kettle by the stairs.
            ground = cabY; k = New(true); const int S = 8; float dr = cabR * 0.82f; for (int i = 0; i < S; i++)
            {
                float a = (i + 1) * 45; if (i == 0 || i == 4) continue; var c = at + V(0, cabY, 0); Vector3 P(float side, float y, float outward) => c + Quaternion.Euler(0, a, 0) * V(side, y, dr + outward); for (int s = 0; s < 6; s++) k.Box(M(s % 3 == 0 ? "#F2C230" : s % 3 == 1 ? "#8FC8E8" : "#F4F5F7", 0.2f), P(-0.62f + s * 0.1f, 0.86f, -0.2f), V(0.08f, 0.012f, 0.26f), a, 0.5f); k.Box(dark, P(0.5f, 0.88f, -0.16f), V(0.34f, 0.05f, 0.24f), a, 0.5f); k.Tube(dark, P(0.62f, 0.9f, -0.1f), P(0.6f, 1.2f, -0.24f), 0.01f, 5, false); k.Dome(dark, P(0.6f, 1.19f, -0.24f), 0.028f, 0.05f, 8, 3); if (i % 2 == 1) Town.Fit.Into(k, "mug", P(0.25f, 0.845f, -0.22f), 0, V(0.09f, 0.1f, 0.09f));
            }
            for (int i = 1; i < S; i += 2) { float a = (i + 1) * 45; var o = at + Round(a, dr - 0.8f); if (i != 5) { Town.Fit.Into(k, "chairDesk", V(o.x, cabY, o.z), a + 180, V(0.58f, 1.05f, 0.58f)); } if (i == 1 || i == 7) Somebody(o.x, o.z, a, i == 1 ? Gesture.Kind.Call : Gesture.Kind.Type, i == 1 ? "Suit_Male" : "Casual2_Female", 0.5f); }
            { var o = at + Round(225, cabR - 0.55f); k.Cyl(steel, V(o.x, cabY, o.z), 0.05f, 1.25f, 10); foreach (int e in new[] { -1, 1 }) k.Tube(dark, V(o.x, cabY + 1.34f, o.z) + Quaternion.Euler(0, 225, 0) * V(e * 0.05f, 0, -0.14f), V(o.x, cabY + 1.34f, o.z) + Quaternion.Euler(0, 225, 0) * V(e * 0.065f, 0, 0.16f), 0.035f, 10); o = at + Round(45, cabR - 0.55f); k.Tube(steel, V(o.x, cabY + 3.3f, o.z), V(o.x, cabY + 2.0f, o.z), 0.012f, 5, false); k.Tube(dark, V(o.x, cabY + 1.9f, o.z) - Round(45, 0.16f), V(o.x, cabY + 1.9f, o.z) + Round(45, 0.16f), 0.09f, 12); k.Tube(G("#5FE08A"), V(o.x, cabY + 1.9f, o.z) + Round(45, 0.16f), V(o.x, cabY + 1.9f, o.z) + Round(45, 0.17f), 0.075f, 12); }
            Up(k, "Tower desks");
        }
    }
}
