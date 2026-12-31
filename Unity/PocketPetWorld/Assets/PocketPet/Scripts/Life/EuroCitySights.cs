using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The kinds of great building European cities share: churches, glass arcades, castles, bridges and river walls.
    public abstract partial class EuroCity
    {
        /// A place to build at, turned any quarter: u runs to the right as you stand in front of it, v goes in, y up.
        protected struct Site
        {
            public Vector3 O; public float Yaw; Quaternion q; Abroad.Land l;
            public Site(Abroad.Land land, Vector3 at, float yaw) { l = land; O = at; Yaw = yaw; q = Quaternion.Euler(0, yaw, 0); }
            public Vector3 W(float u, float y, float v) => O + q * new Vector3(u, y, v);
            public Site In(float u, float y, float v, float turn = 0) => new Site(l, W(u, y, v), Yaw + turn);
            public void Box(Kit k, Material m, float u0, float u1, float y0, float y1, float v0, float v1) => k.Box(m, W((u0 + u1) / 2, (y0 + y1) / 2, (v0 + v1) / 2), new Vector3(u1 - u0, y1 - y0, v1 - v0), q, Vector2.one * 0.5f, true, true);
            public void Solid(float u0, float u1, float v0, float v1) { var a = W(u0, 0, v0); var b = W(u1, 0, v1); l.Solid(Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.z, b.z), Mathf.Max(a.x, b.x), Mathf.Max(a.z, b.z))); }
        }
        protected Site At(float x, float z, float yaw) => new Site(L, G(x, z), yaw);

        bool unglazed; Material leaded, paned; protected Material Leaded => leaded ??= M("#43596B", 0.85f); protected Material Paned => paned ??= M("#6F8796", 0.9f);

        /// The plain sides of a big building: a plinth, rows of framed windows between flat pillars, a ledge under the eaves. v = 0 is the wall.
        protected void Rows(Kit k, Site s, float u0, float u1, float high, Material wall, Material trim, int floors, float step = 4.6f, bool pointed = false)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt((u1 - u0) / step)); float w = (u1 - u0) / n, f = (high - 2.4f) / floors; s.Box(k, trim, u0, u1, 0, 1.1f, -0.3f, 0); Town.EuroLedge(k, trim, s.W(u0, high - 1.2f, 0), s.W(u1, high - 1.2f, 0), 0.8f, 0.7f);
            for (int i = 0; i <= n; i++) { float u = u0 + i * w; s.Box(k, wall, Mathf.Max(u0, u - 0.4f), Mathf.Min(u1, u + 0.4f), 1.1f, high - 1.2f, -0.26f, 0); if (i < n) for (int j = 0; j < floors; j++) Opening(k, s, u + w / 2, 1.5f + j * f, Mathf.Min(w * 0.42f, f * 0.5f), f * 0.7f, pointed, trim, dark, 0.2f); }
            for (int j = 1; j < floors; j++) s.Box(k, trim, u0, u1, 1.1f + j * f - 0.12f, 1.1f + j * f + 0.12f, -0.32f, 0);
            WallLife(k, s, u0, n, w, high, floors, f, trim);
        }
        /// What hangs on a wall with windows once people have lived behind it for a while.
        protected virtual void WallLife(Kit k, Site s, float u0, int n, float w, float high, int floors, float f, Material trim) { }

        /// The same round a box on the ground: sides 1 south, 2 north, 4 west, 8 east.
        protected void Rows(float x0, float z0, float x1, float z1, float high, Material wall, Material trim, int floors, int sides, float step = 4.6f, bool pointed = false)
        {
            foreach (var (bit, x, z, yaw, len) in new[] { (1, x0, z0, 0f, x1 - x0), (2, x1, z1, 180f, x1 - x0), (4, x0, z1, 90f, z1 - z0), (8, x1, z0, -90f, z1 - z0) })
                if ((sides & bit) != 0) for (float u = 0; u < len - 0.1f; u += 48) { var s = At(x, z, yaw); var c = s.W(Mathf.Min(u + 24, len / 2 + u / 2), 0, 2); Rows(K(c.x - L.Origin.x, c.z - L.Origin.y), s, u, Mathf.Min(len, u + 48), high, wall, trim, floors, step, pointed); }
        }

        /// Windows higher than this over the city's floor are drawn plainer: nobody sees a glazing bar on the twentieth floor.
        protected virtual float FineTo => 1e6f;
        /// A pointed or round window (or door) with its frame, standing a little out of a wall at v = 0.
        protected void Opening(Kit k, Site s, float u, float y, float wide, float high, bool pointed, Material frame, Material fill, float deep = 0.35f)
        {
            // A window has panes and glazing bars; only bell openings and doorways are dark behind.
            float r = wide / 2, rise = pointed ? r * 1.7f : r, spring = high - rise;
            if (s.W(0, y, 0).y - L.W(0, 0, 0).y > FineTo)
            {
                var pane = fill == dark || fill == shade || fill == glass ? pointed ? Leaded : Paned : fill; var one = Vector2.one * 0.5f; Vector3 F(float x, float h) => s.W(u + x, y + h, -0.12f); void Q(Material m, float x0, float x1, float h0, float h1) => k.Face(m, F(x0, h0), F(x0, h1), F(x1, h1), F(x1, h0), one);
                Q(pane, -r, r, 0, spring); Q(frame, -r - 0.32f, -r, 0, spring); Q(frame, r, r + 0.32f, 0, spring); s.Box(k, frame, u - r - 0.45f, u + r + 0.45f, y - 0.3f, y, -0.32f, 0); s.Box(k, frame, u - 0.05f, u + 0.05f, y, y + spring + rise * 0.96f, -0.17f, -0.1f);
                for (int i = 0; i < 4; i++) { float a = Mathf.PI * i / 4, b = a + Mathf.PI / 4; Vector3 A(float t, float more) { float c = Mathf.Cos(t); return F(-c * (r + more), spring + (pointed ? Mathf.Sqrt(Mathf.Max(0, 1 - Mathf.Pow(Mathf.Abs(c), 1.7f))) : Mathf.Sin(t)) * (rise + more)); } k.Tri(pane, F(0, spring), A(a, 0), A(b, 0), Vector2.zero, Vector2.up, Vector2.right); k.Face(frame, A(a, 0), A(a, 0.32f), A(b, 0.32f), A(b, 0), one); }
                return;
            }
            bool panes = !unglazed && y > 0.7f && wide >= 0.9f && (fill == dark || fill == shade || fill == glass); if (panes)
            {
                fill = pointed ? Leaded : Paned; float t = wide > 4 ? 0.11f : 0.05f; int up = wide > 4 ? 5 : wide > 2.6f ? 3 : 1; for (int i = 1; i <= up; i++) { float x = u - r + i * wide / (up + 1), c = (x - u) / r; s.Box(k, frame, x - t, x + t, y, y + spring + rise * (pointed ? Mathf.Sqrt(Mathf.Max(0, 1 - Mathf.Pow(Mathf.Abs(c), 1.7f))) : Mathf.Sqrt(Mathf.Max(0, 1 - c * c))), -0.24f, -0.1f); }
                int rows = Mathf.Clamp(Mathf.RoundToInt(spring / (wide > 4 ? 2.4f : 1.25f)), 1, 7); for (int i = 1; i <= rows; i++) s.Box(k, frame, u - r, u + r, y + i * spring / rows - t, y + i * spring / rows + t, -0.22f, -0.1f);
            }
            s.Box(k, frame, u - r - 0.35f, u - r, y, y + spring, -deep, 0); s.Box(k, frame, u + r, u + r + 0.35f, y, y + spring, -deep, 0); s.Box(k, frame, u - r - 0.5f, u + r + 0.5f, y - 0.35f, y, -deep - 0.1f, 0);
            Vector3 E(float t, float more, float v) { float c = Mathf.Cos(t), h = pointed ? Mathf.Sqrt(Mathf.Max(0, 1 - Mathf.Pow(Mathf.Abs(c), 1.7f))) : Mathf.Sin(t); return s.W(u - c * (r + more), y + spring + h * (rise + more), v); }
            var mid = s.W(u, y, -0.12f); k.Face(fill, s.W(u - r, y, -0.12f), s.W(u - r, y + spring, -0.12f), s.W(u + r, y + spring, -0.12f), s.W(u + r, y, -0.12f), Vector2.one * 0.5f); const int n = 8;
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.PI * i / n, b = Mathf.PI * (i + 1) / n; k.Tri(fill, s.W(u, y + spring, -0.12f), E(a, 0, -0.12f), E(b, 0, -0.12f), Vector2.zero, Vector2.up, Vector2.right);
                k.Face(frame, E(a, 0, -deep), E(a, 0.35f, -deep), E(b, 0.35f, -deep), E(b, 0, -deep), Vector2.one * 0.5f); k.Face(frame, E(a, 0.35f, -deep), E(a, 0.35f, 0), E(b, 0.35f, 0), E(b, 0.35f, -deep), Vector2.one * 0.5f); k.Face(frame, E(b, 0, -deep), E(b, 0, 0), E(a, 0, 0), E(a, 0, -deep), Vector2.one * 0.5f);
            }
        }

        /// A wheel window: a ring, spokes and dark glass.
        protected void Rose(Kit k, Site s, float u, float y, float r, Material frame, Material fill)
        {
            if (fill == dark || fill == shade) fill = Leaded;
            k.Tube(frame, s.W(u, y, 0), s.W(u, y, -0.45f), r, 28); k.Tube(fill, s.W(u, y, -0.4f), s.W(u, y, -0.5f), r * 0.82f, 28); for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6; k.Tube(frame, s.W(u, y, -0.55f), s.W(u + Mathf.Cos(a) * r * 0.82f, y + Mathf.Sin(a) * r * 0.82f, -0.55f), r * 0.03f, 4, false); }
            k.Tube(frame, s.W(u, y, -0.4f), s.W(u, y, -0.65f), r * 0.18f, 12);
        }

        /// Somebody on a horse, in bronze or stone.
        protected void Rider(Kit k, Vector3 at, float yaw, Material m)
        {
            var q = Quaternion.Euler(0, yaw, 0); Vector3 A(float x, float y, float z) => at + q * new Vector3(x, y, z) * 1.35f; foreach (var (x, z) in new[] { (-0.4f, 1.1f), (0.4f, 1.3f), (-0.4f, -1.2f), (0.4f, -1) }) k.Tube(m, A(x, 0, z), A(x * 0.8f, 1.5f, z * 0.85f), 0.18f, 7, true, 0.27f);
            k.Tube(m, A(0, 1.75f, -1.3f), A(0, 1.8f, 1.2f), 0.78f, 12); k.Tube(m, A(0, 1.9f, 1.2f), A(0, 3, 2), 0.56f, 9, true, 0.32f); k.Tube(m, A(0, 3, 1.85f), A(0, 2.65f, 2.7f), 0.32f, 8, true, 0.2f); k.Tube(m, A(0, 1.9f, -1.3f), A(0, 0.7f, -1.9f), 0.2f, 6, true, 0.07f); Town.EuroStatue(k, m, A(0, 1.7f, 0), 3.5f, yaw, 0);
        }

        /// A thin spire with a figure or a ball on top.
        protected void Spire(Kit k, Material m, Vector3 foot, float r, float shaft, float high, bool figure)
        {
            k.Cyl(m, foot, r, shaft, 8, false, 0.5f, r * 0.9f); k.Cyl(m, foot + Vector3.up * shaft, r * 1.25f, r * 0.4f, 8); k.Cyl(m, foot + Vector3.up * (shaft + r * 0.4f), r * 0.85f, high - shaft - r * 0.4f, 8, false, 0.5f, 0.08f);
            for (int i = 0; i < 4; i++) { float a = i * Mathf.PI / 2 + 0.785f; k.Cyl(m, foot + new Vector3(Mathf.Cos(a) * r, shaft, Mathf.Sin(a) * r), r * 0.22f, (high - shaft) * 0.35f, 5, false, 0.5f, 0.02f); }
            if (figure) Town.EuroStatue(k, m, foot + Vector3.up * high, Mathf.Max(1.4f, r * 1.8f), 180, (int)Mathf.Abs(foot.x * 3)); else k.Dome(gold, foot + Vector3.up * high, 0.2f, 0.3f, 8, 3);
        }

        /// The long body of a church behind its front: aisles, a higher nave, roofs, windows and buttresses down both sides.
        protected void Nave(Kit k, Site s, Material wall, Material trim, float half, float inner, float low, float high, float from, float to, bool pointed, int bays)
        {
            s.Box(k, wall, -half, half, 0, low, from, to); s.Box(k, wall, -inner, inner, low, high, from, to); float len = to - from;
            foreach (int e in new[] { -1, 1 })
            {
                var side = s.In(e * half, 0, e < 0 ? to : from, e < 0 ? 90 : -90); var up = s.In(e * inner, 0, e < 0 ? to : from, e < 0 ? 90 : -90); float bay = len / bays;
                // The lean-to roof over the aisle.
                Vector3 a = s.W(e * (half + 0.5f), low, from), b = s.W(e * inner, low + (half - inner) * 0.42f, from), c = s.W(e * inner, low + (half - inner) * 0.42f, to), d = s.W(e * (half + 0.5f), low, to); if (e < 0) k.Face(roof, d, c, b, a, Vector2.one * 0.5f); else k.Face(roof, a, b, c, d, Vector2.one * 0.5f);
                s.Box(k, trim, Mathf.Min(e * half, e * (half + 0.6f)), Mathf.Max(e * half, e * (half + 0.6f)), low - 0.7f, low, from, to); s.Box(k, trim, Mathf.Min(e * inner, e * (inner + 0.5f)), Mathf.Max(e * inner, e * (inner + 0.5f)), high - 0.7f, high, from, to);
                for (int i = 0; i <= bays; i++) { float v = from + i * bay; s.Box(k, trim, Mathf.Min(e * half, e * (half + 0.7f)), Mathf.Max(e * half, e * (half + 0.7f)), 0, low - 0.7f, Mathf.Max(from, v - 0.55f), Mathf.Min(to, v + 0.55f)); if (i == bays) break; float u = (i + 0.5f) * bay; Opening(k, side, u, low * 0.3f, Mathf.Min(bay * 0.32f, 3), low * 0.5f, pointed, trim, dark); float at = low + (half - inner) * 0.42f; if (high - at > 3.5f) Opening(k, up, u, at + 0.8f, Mathf.Min(bay * 0.28f, 2.4f), high - at - 2, pointed, trim, dark); }
            }
            // The far end: one great window over the altar and a smaller one in each aisle, buttresses between.
            { var end = s.In(0, 0, to, 180); Opening(k, end, 0, low * 0.42f, Mathf.Min(inner * 1.05f, 8), high * 0.52f + 0.5f, pointed, trim, dark, 0.45f); foreach (int e in new[] { -1, 1 }) { end.Box(k, trim, e * inner - 0.6f, e * inner + 0.6f, 0, low, -0.7f, 0); if (half - inner > 3) Opening(k, end, e * (half + inner) / 2, low * 0.3f, Mathf.Min((half - inner) * 0.4f, 2.6f), low * 0.5f, pointed, trim, dark); } }
            k.Gable(roof, wall, s.W(0, high, (from + to) / 2), len, inner * 2, inner * 0.55f, s.Yaw + 90, 0.4f, 0.5f); s.Solid(-half - 0.7f, half + 0.7f, from, to);
        }

        /// A square bell tower in stages, with openings at the top.
        protected void Belfry(Kit k, Site s, Material wall, Material trim, float half, float high, int stages, bool pointed, bool spire)
        {
            unglazed = true; s.Box(k, wall, -half, half, 0, high, -half, half); float step = high / stages; s.Solid(-half, half, -half, half);
            for (int i = 0; i <= stages; i++) s.Box(k, trim, -half - 0.35f, half + 0.35f, i * step - (i == 0 ? 0 : 0.6f), i * step + (i == 0 ? 1 : 0.2f), -half - 0.35f, half + 0.35f);
            for (int f = 0; f < 4; f++) { var side = new Site(L, s.W(0, 0, 0) + Quaternion.Euler(0, s.Yaw + f * 90, 0) * new Vector3(0, 0, -half), s.Yaw + f * 90); foreach (int e in new[] { -1, 1 }) side.Box(k, trim, e * half - 0.6f, e * half + 0.6f, 0, high, -0.25f, 0.2f); for (int i = 1; i < stages; i++) { int n = i == stages - 1 ? 1 : 2; for (int j = 0; j < n; j++) Opening(k, side, n == 1 ? 0 : (j - 0.5f) * half * 0.9f, i * step + step * 0.18f, n == 1 ? half * 0.9f : half * 0.42f, step * 0.62f, pointed, trim, dark); } }
            unglazed = false; if (spire) { Pyr(k, roof, s.W(0, high + 0.2f, 0), half + 0.35f, half * 2.2f, 0.08f, s.Yaw); k.Dome(gold, s.W(0, high + 0.2f + half * 2.2f, 0), 0.35f, 0.6f, 8, 3); }
            else { s.Box(k, trim, -half - 0.9f, half + 0.9f, high, high + 0.9f, -half - 0.9f, half + 0.9f); Town.EuroBalusters(k, trim, s.W(-half - 0.7f, high + 0.9f, -half - 0.7f), s.W(half + 0.7f, high + 0.9f, -half - 0.7f), 1.1f, true); Town.EuroBalusters(k, trim, s.W(-half - 0.7f, high + 0.9f, half + 0.7f), s.W(half + 0.7f, high + 0.9f, half + 0.7f), 1.1f, true); k.Hip(roof, s.W(0, high + 0.9f, 0), half * 1.7f, half * 1.7f, half * 0.5f, s.Yaw); }
        }

        /// A great dome on a ring of columns, ribbed (gold leaf between the ribs, or plain), with a lantern on it.
        protected void Rotunda(Kit k, Vector3 at, float r, float drum, Material skin, Material m, int columns, bool gilt)
        {
            k.Cyl(m, at, r * 1.32f, 3, 32); at += Vector3.up * 3; k.Cyl(m, at, r * 0.96f, drum + 3, 28, false); for (int i = 0; i < columns; i++) { float a = i * 2 * Mathf.PI / columns; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); Town.EuroColumn(k, m, at + d * r * 1.2f, r * 0.055f, drum * 0.8f, true, 10); if (i % 2 == 0) { var q = new Site(L, at + d * r * 0.96f, -a * Mathf.Rad2Deg - 90); Opening(k, q, 0, drum * 0.1f, r * 0.22f, drum * 0.56f, false, m, dark, 0.2f); } }
            k.Cyl(m, at + Vector3.up * drum * 0.8f, r * 1.3f, drum * 0.1f, 32); at += Vector3.up * drum; for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var q = new Site(L, at + d * r * 0.96f, -a * Mathf.Rad2Deg - 90); Opening(k, q, 0, 0.3f, r * 0.14f, 2.2f, false, m, dark, 0.14f); } k.Cyl(m, at + Vector3.up * 2.8f, r * 1.04f, 0.6f, 32); at += Vector3.up * 3.4f; k.Dome(skin, at, r, r * 1.12f, 32, 9);
            for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); for (int j = 0; j < 7; j++) { Vector3 F(float t) => at + d * Mathf.Cos(t) * r * 1.015f + Vector3.up * Mathf.Sin(t) * r * 1.135f; k.Tube(gilt ? gold : skin, F(j * 0.21f), F((j + 1) * 0.21f), r * 0.035f, 5, false); } if (gilt) for (int j = 0; j < 3; j++) { float t = 0.25f + j * 0.36f, b = a + Mathf.PI / 12; var e = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)); k.Dome(gold, at + e * Mathf.Cos(t) * r * 0.99f + Vector3.up * Mathf.Sin(t) * r * 1.11f, r * 0.12f, r * 0.14f, 8, 3); } }
            at += Vector3.up * r * 1.1f; k.Cyl(m, at, r * 0.26f, r * 0.12f, 14); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; k.Cyl(gilt ? gold : m, at + new Vector3(Mathf.Cos(a) * r * 0.2f, r * 0.12f, Mathf.Sin(a) * r * 0.2f), r * 0.03f, r * 0.42f, 6); } k.Cyl(gilt ? gold : m, at + Vector3.up * r * 0.54f, r * 0.27f, r * 0.08f, 14); k.Dome(skin, at + Vector3.up * r * 0.62f, r * 0.23f, r * 0.24f, 12, 5); k.Cyl(gilt ? gold : skin, at + Vector3.up * r * 0.84f, r * 0.07f, gilt ? r * 0.9f : r * 0.35f, 8, false, 0.5f, 0.02f);
        }

        /// A square cap or spire that lines up with the walls under it: half its width at the foot and at the top.
        protected static void Pyr(Kit k, Material m, Vector3 foot, float half, float high, float top, float yaw = 0)
        {
            var q = Quaternion.Euler(0, yaw, 0); Vector3 A(int c, bool up) { float x = c == 0 || c == 3 ? -1 : 1, z = c < 2 ? -1 : 1, w = up ? top : half; return foot + q * new Vector3(x * w, up ? high : 0, z * w); }
            for (int c = 0; c < 4; c++) { int d = (c + 1) % 4; k.Face(m, A(c, false), A(c, true), A(d, true), A(d, false), Vector2.one * 0.5f); } if (top > 0.1f) k.Face(m, A(0, true), A(3, true), A(2, true), A(1, true), Vector2.one * 0.5f);
        }

        /// Swallow-tailed or plain battlements along a wall top from a to b.
        protected void Merlons(Kit k, Material m, Vector3 a, Vector3 b, bool tailed, float wide = 1.3f, float high = 1.6f)
        {
            var d = b - a; float len = d.magnitude; int n = Mathf.Max(1, Mathf.RoundToInt(len / (wide * 1.9f))); var q = Quaternion.LookRotation(d); for (int i = 0; i < n; i++) { var p = Vector3.Lerp(a, b, (i + 0.5f) / n); k.Box(m, p + Vector3.up * high * 0.4f, new Vector3(0.6f, high * 0.8f, wide), q, Vector2.one * 0.5f); if (tailed) foreach (int e in new[] { -1, 1 }) k.Box(m, p + q * Vector3.forward * (e * wide * 0.3f) + Vector3.up * high * 0.95f, new Vector3(0.6f, high * 0.3f, wide * 0.36f), q, Vector2.one * 0.5f); else k.Box(m, p + Vector3.up * high * 0.85f, new Vector3(0.7f, high * 0.12f, wide + 0.1f), q, Vector2.one * 0.5f); }
        }

        /// A castle wall with a walk on top: from a to b (local), as thick as `deep`, with a gate when gate > 0 (its width, in the middle).
        protected void Curtain(Material m, Material trim, float ax, float az, float bx, float bz, float high, float deep, float gate, bool tailed)
        {
            bool alongX = Mathf.Abs(bx - ax) > Mathf.Abs(bz - az); float len = alongX ? Mathf.Abs(bx - ax) : Mathf.Abs(bz - az), s0 = alongX ? Mathf.Min(ax, bx) : Mathf.Min(az, bz), c = alongX ? az : ax; const float door = 7.5f;
            void Part(float a, float b, float lo, float hi) { if (b - a < 0.1f) return; float x0 = alongX ? a : c - deep / 2, x1 = alongX ? b : c + deep / 2, z0 = alongX ? c - deep / 2 : a, z1 = alongX ? c + deep / 2 : b; float y = Height((x0 + x1) / 2, (z0 + z1) / 2); var k = K((x0 + x1) / 2, (z0 + z1) / 2); B(k, m, x0, x1, y + lo, y + hi, z0, z1); if (lo < 1) { B(k, trim, x0 - 0.3f, x1 + 0.3f, y, y + 1.2f, z0 - 0.3f, z1 + 0.3f); Solid(x0 - 0.1f, z0 - 0.1f, x1 + 0.1f, z1 + 0.1f); } if (hi > high - 0.1f) { B(k, trim, x0 - 0.35f, x1 + 0.35f, y + high - 1, y + high - 0.6f, z0 - 0.35f, z1 + 0.35f); foreach (int e in new[] { -1, 1 }) Merlons(k, m, alongX ? P(x0, y + high, c + e * (deep / 2 - 0.3f)) : P(c + e * (deep / 2 - 0.3f), y + high, z0), alongX ? P(x1, y + high, c + e * (deep / 2 - 0.3f)) : P(c + e * (deep / 2 - 0.3f), y + high, z1), tailed); } }
            float mid = s0 + len / 2; if (gate <= 0) { for (float s = s0; s < s0 + len - 0.1f; s += 40) Part(s, Mathf.Min(s0 + len, s + 40), 0, high); return; }
            Part(s0, mid - gate / 2, 0, high); Part(mid + gate / 2, s0 + len, 0, high); Part(mid - gate / 2, mid + gate / 2, door, high);
        }

        /// A round castle tower with a wider head and battlements.
        protected void Tower(Material m, Material trim, float x, float z, float r, float high, int sides = 24)
        {
            float y = Height(x, z); var k = K(x, z); k.Cyl(m, P(x, y - 0.5f, z), r * 1.12f, high * 0.22f, sides, false, 0.5f, r); k.Cyl(m, P(x, y + high * 0.22f - 0.5f, z), r, high * 0.66f, sides, false); k.Cyl(trim, P(x, y + high * 0.22f - 0.6f, z), r + 0.2f, 0.5f, sides);
            float hy = y + high * 0.88f - 0.5f; for (int i = 0; i < sides; i++) { float a = i * 2 * Mathf.PI / sides; k.Box(trim, P(x + Mathf.Cos(a) * (r + 0.35f), hy - 0.8f, z + Mathf.Sin(a) * (r + 0.35f)), new Vector3(0.8f, 1.6f, 0.45f), -a * Mathf.Rad2Deg, 0.5f, true, true); } k.Cyl(m, P(x, hy, z), r + 0.8f, high * 0.12f, sides, true); k.Disc(m, P(x, hy + 0.01f, z), 0.1f, 6);
            for (int i = 0; i < sides; i += 2) { float a = (i + 0.5f) * 2 * Mathf.PI / sides; k.Box(m, P(x + Mathf.Cos(a) * (r + 0.5f), hy + high * 0.12f + 0.7f, z + Mathf.Sin(a) * (r + 0.5f)), new Vector3(0.6f, 1.5f, (r + 0.8f) * 2 * Mathf.PI / sides), -a * Mathf.Rad2Deg); }
            for (int i = 0; i < 3; i++) { float a = i * 2.1f + x; k.Box(dark, P(x + Mathf.Cos(a) * r, y + high * (0.35f + i * 0.15f), z + Mathf.Sin(a) * r), new Vector3(0.3f, 1.8f, 0.5f), -a * Mathf.Rad2Deg); }
            SolidPoly(x, z, r * 1.08f, sides, 0);
        }

        // ---------- Rivers and canals ----------

        /// Water between two walls, with a parapet along both (left open where bridges stand).
        protected void River(float x0, float x1, float z0, float z1, float level, List<Rect> bridges, bool railing, params (float z, float a, float b)[] mouths)
        {
            var wall = EuroTex.Stone("#B5A88E"); var cope = EuroTex.Stone("#D2C7AF");
            for (float x = x0; x < x1 - 0.1f; x += 50)
            {
                float b = Mathf.Min(x1, x + 50); K(x + 1, (z0 + z1) / 2).Ground(water, L.R(x, z0, b, z1), level, 0.08f);
                foreach (var (z, e) in new[] { (z0, 1), (z1, -1) }) foreach (var (xa, xb) in Cut(x, b, System.Array.ConvertAll(System.Array.FindAll(mouths, m => m.z == z && m.a < b && m.b > x), m => (m.a, m.b)))) { var k = K(xa + 1, z - e); if (e > 0) k.Face(wall, P(xb, level - 0.5f, z), P(xb, 0, z), P(xa, 0, z), P(xa, level - 0.5f, z), Vector2.one * 0.5f); else k.Face(wall, P(xa, level - 0.5f, z), P(xa, 0, z), P(xb, 0, z), P(xb, level - 0.5f, z), Vector2.one * 0.5f); B(k, cope, xa, xb, -0.1f, 0.06f, z - 0.45f, z + 0.45f, false); }
            }
            foreach (float z in new[] { z0, z1 })
            {
                var cuts = new List<(float a, float b)>(); foreach (var r in bridges) cuts.Add((r.xMin, r.xMax)); foreach (var m in mouths) if (m.z == z) cuts.Add((m.a, m.b)); cuts.Sort((p, q) => p.a.CompareTo(q.a)); cuts.Add((x1, x1)); float from = x0;
                foreach (var (a, b) in cuts) { if (a - from > 1) { float at = z == z0 ? z - 0.2f : z + 0.2f; if (railing) Town.EuroRailing(L, cope, P(from, 0, at), P(a, 0, at), 1.05f); else for (float x = from; x < a - 0.1f; x += 40) { float xe = Mathf.Min(a, x + 40); var k = K(x, at); k.Tube(iron, P(x, 0.95f, at), P(xe, 0.95f, at), 0.035f, 6, false); k.Tube(iron, P(x, 0.5f, at), P(xe, 0.5f, at), 0.025f, 5, false); for (float p = x; p < xe; p += 2) k.Cyl(iron, P(p, 0, at), 0.04f, 1, 6); } Solid(from, at - 0.22f, a, at + 0.22f); } from = b; }
            }
        }

        /// A stone bridge on arches over water that runs east and west: a level deck you walk and drive over.
        protected Rect Bridge(string name, float x, float wide, float z0, float z1, float level, int arches, string hex, bool railing = true)
        {
            var r = Rect.MinMaxRect(x - wide / 2, z0, x + wide / 2, z1); L.Dry.Add(L.R(r.xMin, r.yMin, r.xMax, r.yMax)); L.Roads.Add(L.R(r.xMin, r.yMin, r.xMax, r.yMax)); L.Map.Add((L.R(r.xMin, r.yMin, r.xMax, r.yMax), Shapes.Hex("#F3E9D6"), 3)); var m = EuroTex.Stone(hex); var cope = EuroTex.Stone("#DDD2BA"); var k = K(x, (z0 + z1) / 2); float len = z1 - z0, span = len / arches, low = level - 1;
            k.Ground(cobble, L.R(r.xMin, z0 - 0.5f, r.xMax, z1 + 0.5f), 0.02f, 0.5f); k.Box(m, P(x, -0.32f, (z0 + z1) / 2), new Vector3(wide, 0.6f, len), 0, 0.5f, false, true);
            // Its two faces, arches and all. The one on the west is seen from the west.
            foreach (var (fx, a, b) in new[] { (r.xMin, z1, z0), (r.xMax, z0, z1) }) Town.EuroArches(k, m, P(fx, low, a), P(fx, low, b), -low - 0.1f, arches, 0.8f, Mathf.Max(0.8f, -low - 0.6f - span * 0.4f), 1, wide / 2, null, cope);
            for (int i = 1; i < arches; i++) foreach (int e in new[] { -1, 1 }) { float z = z0 + i * span; k.Cyl(cope, P(x + e * wide / 2, low, z), span * 0.13f, -low - 1.2f, 10, true, 0.5f, span * 0.11f); }
            if (railing) foreach (int e in new[] { -1, 1 }) { float at = x + e * (wide / 2 - 0.25f); Town.EuroRailing(L, cope, P(at, 0, z0 - 0.4f), P(at, 0, z1 + 0.4f), 1.05f); Solid(at - 0.22f, z0 - 0.4f, at + 0.22f, z1 + 0.4f); }
            if (name != null) { Road(name, Town.WayStreet, Mathf.Min(wide - 2.6f, 9), wide > 12, x, z0 - 8, x, z1 + 8); District(name, r.xMin, z0, r.xMax, z1); }
            return r;
        }

        // ---------- A glass-roofed arcade ----------

        /// Two covered streets that cross under a glass dome, between four tall blocks with shops. You walk right through.
        protected void Galleria(float x0, float z0, float x1, float z1, float lane, float high, string look, string wall, string trimHex)
        {
            float cx = (x0 + x1) / 2, cz = (z0 + z1) / 2, w = lane / 2; int seed = 41; int floors = Mathf.RoundToInt(high / 4.6f); var trim = EuroTex.Stone(trimHex); var pane = Town.Fit.HouseGlass; var k = K(cx, cz); var face = EuroTex.Stone(wall);
            foreach (int ex in new[] { -1, 1 }) foreach (int ez in new[] { -1, 1 }) House(ex < 0 ? x0 : cx + w, ez < 0 ? z0 : cz + w, ex < 0 ? cx - w : x1, ez < 0 ? cz - w : z1, look, floors, seed += 7, 15);
            // Mosaic floor: a pale field, red and black bands, and a great star in the middle.
            var field = EuroTex.Slabs("#E6DAC4"); var red = EuroTex.Slabs("#A5543E"); var black = EuroTex.Slabs("#3C3A38"); var blue = EuroTex.Slabs("#3D6386"); k.Ground(field, L.R(cx - w, z0, cx + w, z1), 0.03f, 0.5f); k.Ground(field, L.R(x0, cz - w, cx - w, cz + w), 0.03f, 0.5f); k.Ground(field, L.R(cx + w, cz - w, x1, cz + w), 0.03f, 0.5f);
            foreach (int e in new[] { -1, 1 }) { k.Ground(red, L.R(cx + e * (w - 1) - 0.4f, z0, cx + e * (w - 1) + 0.4f, z1), 0.036f, 0.5f); k.Ground(red, L.R(x0, cz + e * (w - 1) - 0.4f, x1, cz + e * (w - 1) + 0.4f), 0.038f, 0.5f); }
            for (float z = z0 + 4; z < z1 - 2; z += 8) if (Mathf.Abs(z - cz) > w + 1) k.Ground(black, L.R(cx - w + 2, z - 0.25f, cx + w - 2, z + 0.25f), 0.036f, 0.5f); for (float x = x0 + 4; x < x1 - 2; x += 8) if (Mathf.Abs(x - cx) > w + 1) k.Ground(black, L.R(x - 0.25f, cz - w + 2, x + 0.25f, cz + w - 2), 0.036f, 0.5f);
            k.Disc(blue, P(cx, 0.045f, cz), w * 0.86f, 32); k.Disc(field, P(cx, 0.055f, cz), w * 0.74f, 32); for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8, r = i % 2 == 0 ? w * 0.7f : w * 0.45f; var o = P(cx, 0.065f, cz); Vector3 D(float g, float rr) => o + new Vector3(Mathf.Cos(g) * rr, 0, Mathf.Sin(g) * rr); k.Tri(i % 2 == 0 ? red : blue, o, D(a + 0.16f, r * 0.45f), D(a, r), Vector2.zero, Vector2.up, Vector2.one); k.Tri(i % 2 == 0 ? red : blue, o, D(a, r), D(a - 0.16f, r * 0.45f), Vector2.zero, Vector2.up, Vector2.one); }
            // The glass: a barrel over each arm on iron ribs, and the dome where they meet.
            var rib = M("#4A5650", 0.5f); float foot = floors * 4.4f; const int cut = 8;
            void Arm(bool north, float a, float b)
            {
                int n = Mathf.Max(1, Mathf.RoundToInt((b - a) / 4)); Vector3 V(int j, float s, float more = 0) { float t = Mathf.PI * j / cut, o = -Mathf.Cos(t) * (w + 0.3f + more), y = foot + Mathf.Sin(t) * (w * 0.8f + more); return north ? P(cx + o, y, s) : P(s, y, cz + o); }
                for (int i = 0; i <= n; i++) { float s = Mathf.Lerp(a, b, i / (float)n); for (int j = 0; j < cut; j++) k.Tube(rib, V(j, s), V(j + 1, s), 0.1f, 5, false); if (i == n) break; float t = Mathf.Lerp(a, b, (i + 1f) / n); for (int j = 0; j < cut; j++) { Vector3 p = V(j, s, 0.08f), q = V(j + 1, s, 0.08f), c = V(j + 1, t, 0.08f), d = V(j, t, 0.08f); k.Face(pane, p, q, c, d, Vector2.one * 0.3f); k.Face(pane, d, c, q, p, Vector2.one * 0.3f); k.Tube(rib, p, d, 0.05f, 4, false); } }
            }
            Arm(true, z0, cz - w); Arm(true, cz + w, z1); Arm(false, x0, cx - w); Arm(false, cx + w, x1);
            const int sides = 16, rings = 5; float R0 = w * 1.4f, dy = foot + w * 0.72f; Vector3 Dm(int i, int j) { float a = i * 2 * Mathf.PI / sides, f = j * Mathf.PI / 2 / rings * 0.96f; return P(cx + Mathf.Cos(a) * Mathf.Cos(f) * R0, dy + Mathf.Sin(f) * R0 * 0.95f, cz + Mathf.Sin(a) * Mathf.Cos(f) * R0); }
            k.Ring(trim, P(cx, foot - 0.4f, cz), R0 + 0.3f, w * 0.72f + 0.6f, sides); k.Ring(trim, P(cx, foot - 0.4f, cz), R0 - 0.1f, w * 0.72f + 0.6f, sides, 0, 360, true); for (int i = 0; i < sides; i++) for (int j = 0; j < rings; j++) { Vector3 p = Dm(i, j), q = Dm(i, j + 1), c = Dm(i + 1, j + 1), d = Dm(i + 1, j); k.Face(pane, p, q, c, d, Vector2.one * 0.3f); k.Face(pane, d, c, q, p, Vector2.one * 0.3f); k.Tube(rib, p, q, 0.09f, 5, false); k.Tube(rib, p, d, 0.06f, 4, false); }
            k.Cyl(rib, P(cx, dy + R0 * 0.93f, cz), 1.4f, 1.6f, 12); k.Dome(lead, P(cx, dy + R0 * 0.93f + 1.6f, cz), 1.6f, 1.3f, 12, 4);
            // The gateway to the square on the south, a triumphal arch as high as the houses, and a plain one at each other end.
            void Gate(Site s, bool grand)
            {
                float g = w + (grand ? 5 : 1.6f), top = foot + (grand ? 8 : 2.5f), open = w - 1.2f, spring = foot - open * 0.6f; foreach (int e in new[] { -1, 1 }) { s.Box(k, face, Mathf.Min(e * open, e * g), Mathf.Max(e * open, e * g), 0, spring, -1.6f, 1.2f); s.Solid(Mathf.Min(e * open, e * g), Mathf.Max(e * open, e * g), -1.6f, 1.2f); if (grand) { Town.EuroColumn(k, trim, s.W(e * (open + 1.6f), 0, -2.6f), 0.75f, spring * 0.62f); Town.EuroColumn(k, trim, s.W(e * (g - 1.2f), 0, -2.6f), 0.75f, spring * 0.62f); s.Solid(e * (open + g) / 2 - 2.4f, e * (open + g) / 2 + 2.4f, -3.6f, -1.6f); s.Box(k, trim, e * (open + g) / 2 - 3, e * (open + g) / 2 + 3, spring * 0.62f, spring * 0.62f + 0.9f, -3.6f, -1.6f); } }
                const int n = 10; for (int i = 0; i < n; i++) { float a = Mathf.PI * i / n, b = Mathf.PI * (i + 1) / n; Vector3 E(float t, float v) => s.W(-Mathf.Cos(t) * open, spring + Mathf.Sin(t) * open * 0.92f, v); Vector3 T(float t, float v) => s.W(-Mathf.Cos(t) * open, top, v); k.Face(face, E(a, -1.6f), T(a, -1.6f), T(b, -1.6f), E(b, -1.6f), Vector2.one * 0.5f); k.Face(face, E(b, 1.2f), T(b, 1.2f), T(a, 1.2f), E(a, 1.2f), Vector2.one * 0.5f); k.Face(trim, E(b, -1.6f), E(b, 1.2f), E(a, 1.2f), E(a, -1.6f), Vector2.one * 0.5f); }
                foreach (int e in new[] { -1, 1 }) s.Box(k, face, Mathf.Min(e * open, e * g), Mathf.Max(e * open, e * g), spring, top, -1.6f, 1.2f); s.Box(k, trim, -g - 0.6f, g + 0.6f, top, top + 0.9f, -2.3f, 1.6f); if (!grand) return; for (int i = 0; i < 5; i++) Town.EuroStatue(k, marble, s.W((i - 2) * g * 0.42f, top + 0.9f, -1), 3, s.Yaw + 180, i);
            }
            Gate(At(cx, z0, 0), true); Gate(At(cx, z1, 180), false); Gate(At(x0, cz, 90), false); Gate(At(x1, cz, -90), false);
            for (float z = z0 + 9; z < z1 - 6; z += 12) if (Mathf.Abs(z - cz) > w + 2) { Town.EuroCafe(L, P(cx - w + 2.4f, z), 0, null, false); k.Tube(rib, P(cx, foot + w * 0.7f, z), P(cx, foot - 4, z), 0.03f, 5, false); k.Dome(warm, P(cx, foot - 4.6f, z), 0.5f, 0.6f, 10, 4); }
            L.Map.Add((L.R(cx - w, z0, cx + w, z1), Shapes.Hex("#F3E3C2"), 3)); L.Map.Add((L.R(x0, cz - w, x1, cz + w), Shapes.Hex("#F3E3C2"), 3)); Stroll(cx + 1.5f, z0 - 6, cx + 1.5f, z1 + 4); Stroll(x0 - 4, cz - 1.5f, x1 + 4, cz - 1.5f);
        }
    }
}
