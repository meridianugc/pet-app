using UnityEngine;

namespace PocketPet
{
    /// Ironside Auto &amp; Body in Silver Bay's port: an old brick garage with three roll-up bays
    /// (one half open, the work light on), the office with its glass door, a tow truck on the
    /// apron, tires and drums by the wall, and a chain-link yard round the side full of stripped
    /// shells. The yard gate is where boosted cars get dropped for the back room.
    public partial class Town
    {
        /// Where you leave a boosted car for the chop shop (in the yard by the gate).
        public static Vector3 ChopDrop { get; private set; }

        void BayAutoBody(BizSite s, Rect inner, bool north, int seed)
        {
            var b = new BayLot(inner, north, 11) { F = OpenBay(inner) }; var k = b.K; var p = b.Pen(k); const float half = 16, deep = 18, high = 8.4f;
            var st = Tailored(0, "#7A4232", "#C2B49A", "#C4D2D6", 3.8f); var foot = b.R(-half, half, 0, deep);
            var gaps = new[] { (-11.6f, 2.6f) }; BayGround(b, st, foot, half * 2, gaps, "#22262B"); BayBack(b, st, foot, seed); Shaft(k, st, foot, ShopTall, 1, seed);
            BayShop(b, new MainShop { Name = "Front Office", Color = s.Color, Kind = "parts", Frame = "#22262B" }, -11.6f, 2.6f, 0, seed, 0, (q, glass, inside, w) => BayFit("none", q, glass, inside, w, seed, s.Color));
            BayName(b, -11.6f, 3.62f, -0.09f, "OFFICE", "#F2DDB0", 4.4f, 0.5f);
            // Three roll-up doors: ribbed steel in a painted frame, the third half up with the light on inside.
            var steelDoor = Sf("corrugated", "#B9BEC2", 1.2f); var frame = Pt("#2A3C52", 0.45f); var dark = Pt("#15171A", 0.2f); var rib = Pt("#9DA3A8", 0.55f); var work = Shapes.Glow(Shapes.Hex("#FFE7B8"));
            for (int i = 0; i < 3; i++)
            {
                float x = -3.2f + i * 6.4f; bool open = i == 2;
                p.Box(frame, x - 2.75f, 2.1f, -0.1f, 0.22f, 4.2f, 0.2f); p.Box(frame, x + 2.75f, 2.1f, -0.1f, 0.22f, 4.2f, 0.2f); p.Box(frame, x, 4.3f, -0.12f, 5.7f, 0.3f, 0.24f);
                float bottom = open ? 2.3f : 0.02f;
                p.Box(dark, x, 2.05f, -0.03f, 5.3f, 4.05f, 0.04f);
                p.Box(steelDoor, x, (bottom + 4.1f) / 2, -0.07f, 5.3f, 4.1f - bottom, 0.06f);
                for (float y = bottom + 0.25f; y < 4.05f; y += 0.32f) p.Box(rib, x, y, -0.11f, 5.28f, 0.04f, 0.02f);
                p.Box(Pt("#3A3D40", 0.4f), x, bottom + 0.05f, -0.11f, 5.3f, 0.1f, 0.05f);
                if (open) { p.Box(work, x, 2.2f, 1.2f, 3.6f, 0.06f, 0.6f); p.Box(Pt("#B3261E", 0.55f), x - 0.4f, 0.75f, 1.4f, 1.9f, 0.9f, 2.6f); foreach (int e in new[] { -1, 1 }) p.Cyl(Pt("#1C1E21", 0.4f), x - 0.4f + e * 0.85f, 0.0f, 0.4f, 0.32f, 0.32f, 12); }
                BayName(b, x, 4.62f, -0.16f, "BAY " + (i + 1), "#F2DDB0", 1.6f, 0.32f);
                // The concrete apron in front, oil stained.
                p.Box(Sf("concrete", "#A3A097"), x, 0.02f, -3.4f, 5.6f, 0.04f, 6.6f);
                p.Box(Pt("#3A3833", 0.2f), x + (i - 1) * 0.6f, 0.045f, -2.6f - i * 0.4f, 1.4f, 0.005f, 0.9f);
            }
            // Brick parapet, a low gable roof behind it, and the name painted big.
            Belt(k, st.Stone, foot, high, high + 0.25f, 0.14f);
            k.Gable(Sf("corrugated", "#5D646B"), st.Plain, b.W(0, high + 0.25f, deep / 2), deep, half * 2, 2.6f, b.Yaw + 90, 0.35f);
            BayName(b, 0, 6.4f, -0.12f, "IRONSIDE AUTO & BODY", "#F2DDB0", 13, 1.1f);
            ShadeFoot(k, foot); BayFile(foot, high + 2.8f); BayDoor(s, b, -11.6f, 0, foot);
            // The side yard: chain-link, a rolling gate, shells and wheels.
            var yard = b.R(half + 1.2f, Mathf.Min(b.X1 - 1.5f, half + 14), 1, deep + 2);
            var g = new Kit(); g.Ground(Sf("gravel", "#7F7A70"), yard, 0.03f); g.Ground(Sf("concrete", "#A9A59B"), b.R(-half, half, -7.5f, 0), 0.032f); g.Build(root, "Auto apron", false, true);
            Vector3 c0 = b.W(half + 1.2f, 0, 1), c1 = b.W(Mathf.Min(b.X1 - 1.5f, half + 14), 0, 1), c2 = b.W(Mathf.Min(b.X1 - 1.5f, half + 14), 0, deep + 2), c3 = b.W(half + 1.2f, 0, deep + 2);
            ChainLink(b.W(half + 6.2f, 0, 1), c1); ChainLink(c1, c2); ChainLink(c2, c3); ChainLink(c3, c0);
            ChopDrop = b.W(half + 3.7f, 0, -3.5f);
            b.F.Details.Add(d =>
            {
                var q = b.Pen(d); var tire = Pt("#1B1C1E", 0.35f); var rim = Pt("#9AA0A6", 0.8f); var rust = Pt("#7A4A2E", 0.3f);
                // Tires stacked by the wall, drums, the air hose reel.
                for (int t = 0; t < 3; t++) for (int h = 0; h < 4 - t % 2; h++) q.Cyl(tire, -7.6f + t * 0.8f, h * 0.24f, -0.7f, 0.36f, 0.24f, 14);
                foreach (float x in new[] { 9.6f, 10.4f }) { q.Cyl(Pt(x < 10 ? "#2F5E8A" : "#B3261E", 0.5f), x, 0, -0.6f, 0.3f, 0.9f, 14); q.Cyl(Pt("#2B2E33", 0.5f), x, 0.9f, -0.6f, 0.31f, 0.04f, 14); }
                q.Cyl(Pt("#E2B33A", 0.5f), -0.1f, 1.4f, -0.12f, 0.3f, 0.12f, 14); q.Tube(Pt("#E2B33A", 0.5f), V(-0.1f, 1.4f, -0.2f), V(0.5f, 0.05f, -1.4f), 0.02f, 5);
                // A-frame by the office: OPEN · OIL CHANGE · BODY WORK.
                var a = b.Pen(d, -8.2f, -2.4f, 20); foreach (int e in new[] { -1, 1 }) a.K.Box(Pt("#22272B", 0.2f), a.P(0, 0.55f, e * 0.17f), V(0.7f, 1.1f, 0.03f), a.Turn * Quaternion.Euler(e * 15, 0, 0), Vector2.one, true, true);
                // The tow truck on the apron.
                BayVan(d, b.W(half + 3.6f, 0.036f, -4.2f), b.Yaw + 180, "#22262B", "#F2B705");
                var tow = b.Pen(d, half + 3.6f, -4.2f, 180); tow.Box(Pt("#F2B705", 0.5f), 0, 2.7f, 0.2f, 1.2f, 0.12f, 0.3f); tow.Tube(Pt("#3A3D40", 0.5f), V(0, 1.2f, -2.4f), V(0, 2.2f, -3.6f), 0.08f, 6); tow.Tube(Pt("#2B2E33", 0.6f), V(0, 2.2f, -3.6f), V(0, 0.8f, -3.8f), 0.015f, 4);
                // In the yard: two shells with no wheels or doors, a pile of wheels, a stack of bumpers.
                for (int i = 0; i < 2; i++)
                {
                    var sh = b.Pen(d, half + 5.5f + i * 5.2f, 9 + i * 3, 90 + i * 14);
                    sh.Box(Pt(i == 0 ? "#3E5E7A" : "#6B6F72", 0.35f), 0, 0.75f, 0, 1.8f, 0.7f, 4.3f); sh.Box(Pt(i == 0 ? "#3E5E7A" : "#6B6F72", 0.35f), 0, 1.3f, -0.2f, 1.6f, 0.5f, 2.1f);
                    sh.Box(dark, 0, 1.3f, -0.2f, 1.62f, 0.38f, 1.6f); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) sh.Box(rust, e * 0.7f, 0.2f, f * 1.4f, 0.25f, 0.4f, 0.25f);
                }
                for (int i = 0; i < 7; i++) { var w = b.Pen(d, half + 11 + i % 3 * 0.7f, 3.4f + i / 3 * 0.15f, 90); w.Cyl(tire, 0, i / 3 * 0.24f, 0, 0.34f, 0.22f, 14); w.Cyl(rim, 0, i / 3 * 0.24f + 0.221f, 0, 0.2f, 0.005f, 12); }
                for (int i = 0; i < 4; i++) q.Box(Pt(new[] { "#B3261E", "#22262B", "#C4CACF", "#2F5E8A" }[i], 0.5f), half + 8.5f, 0.12f + i * 0.16f, 15.2f, 1.8f, 0.14f, 0.4f);
            });
            foreach (var r in new[] { b.R(half + 3.6f, half + 7.6f, 7.0f, 11.0f), b.R(half + 8.8f, half + 12.8f, 10.0f, 14.0f), b.R(half + 10.4f, half + 13.2f, 2.8f, 4.2f) }) Solids.Add(r);
            BayParking(b.F, b.R(-half, half, deep + 3, b.Deep - 15), seed);
            RowOn(k, b.F, inner, !north, seed + 17); CloseFronts(b.F, k, s.Name);
        }
    }
}
