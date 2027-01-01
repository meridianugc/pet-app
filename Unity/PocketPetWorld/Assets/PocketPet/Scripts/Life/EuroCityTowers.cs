using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What the cities of towers share (New York, Dubai and whoever builds higher next): ground floors with a lobby you walk into, whole
    /// blocks of tower, the list of what stands how high for whoever comes past on a parachute, and the roofs you jump from.
    public abstract class TowerCity : HillCity
    {
        protected override bool Lived => false;
        protected Material lime, gilt, black, chrome, paveG, neon, cream;
        /// The tall ones, where they stand (world) and how high.
        public static readonly List<(Rect r, float top)> Towers = new List<(Rect, float)>();
        /// Roofs you jump from, the ones whose edge is round, and the ring people pay you to land in.
        public static readonly List<Rooftops.Deck> Leaps = new List<Rooftops.Deck>(); public static List<Rooftops.Deck> LeapDecks; public static readonly List<(Vector3 at, string name)> LeapRings = new List<(Vector3, string)>(); public static string LeapWet;
        protected void TowersBegin()
        {
            Towers.Clear(); Leaps.Clear(); LeapRings.Clear(); LeapDecks = null; lime = EuroTex.Stone("#CFC6B2", 1.2f); gilt = M("#DDB04A", 0.85f); black = M("#17191C", 0.5f); chrome = M("#D9DEE2", 0.9f); paveG = EuroTex.Slabs("#A8A59D"); neon = Shapes.Glow(Shapes.Hex("#FF4A6A")); cream = M("#F0E8D4", 0.25f);
        }

        protected void Stands(float x0, float z0, float x1, float z1, float top) => Towers.Add((L.R(x0, z0, x1, z1), top));

        /// The ground floor of a tower: tall shop windows between piers on every side, and a lobby cut into the front (yaw) if lobby > 0 (half its width).
        protected void Podium(float x0, float z0, float x1, float z1, float high, Material wall, Material trim, float yaw = 0, float lobby = 0, float deep = 0, string sign = null, string ink = "#DDB04A", int seed = 0)
        {
            float cx = (x0 + x1) / 2, cz = (z0 + z1) / 2, hx = (x1 - x0) / 2, hz = (z1 - z0) / 2; for (int f = 0; f < 4; f++)
            {
                bool wideX = f % 2 == 0; float W = wideX ? hx : hz, D = wideX ? hz : hx; var s = At(cx, cz, f * 90).In(0, 0, -D); var kk = K((s.W(0, 0, 1) - P(0, 0, 0)).x, (s.W(0, 0, 1) - P(0, 0, 0)).z); bool front = lobby > 0 && Mathf.Abs(Mathf.DeltaAngle(f * 90, yaw)) < 1; int n = Mathf.Max(1, Mathf.RoundToInt(W * 2 / 5.4f)); float step = W * 2 / n;
                foreach (var (a, b) in front ? new[] { (-W, -lobby), (lobby, W) } : new[] { (-W, W) }) { s.Box(kk, wall, a, b, 0, high, 0, 0.5f); s.Box(kk, trim, a, b, 0, 0.6f, -0.16f, 0); } if (front) { s.Box(kk, wall, -lobby, lobby, high * 0.62f, high, 0, 0.5f); }
                s.Box(kk, trim, -W - 0.2f, W + 0.2f, high - 0.7f, high, -0.35f, 0.1f); s.Box(kk, trim, -W, W, high - 1.7f, high - 1.55f, -0.18f, 0);
                for (int i = 0; i <= n; i++) { float u = -W + i * step; if (front && Mathf.Abs(u) < lobby - 0.2f) continue; s.Box(kk, wall, Mathf.Max(-W, u - 0.5f), Mathf.Min(W, u + 0.5f), 0.6f, high - 1.7f, -0.2f, 0); }
                for (int i = 0; i < n; i++)
                {
                    float u = -W + (i + 0.5f) * step, r = step / 2 - 0.55f; if (front && Mathf.Abs(u) < lobby + r) continue; int pick = (seed * 7 + i * 5 + f * 3) % 9; s.Box(kk, pick % 3 == 0 ? warm : Paned, u - r, u + r, 0.6f, high - 1.8f, -0.05f, 0.02f); foreach (float g in new[] { -r, 0, r }) s.Box(kk, black, u + g - 0.05f, u + g + 0.05f, 0.6f, high - 1.8f, -0.12f, -0.03f); s.Box(kk, black, u - r, u + r, high * 0.55f - 0.06f, high * 0.55f + 0.06f, -0.13f, -0.03f);
                    if (pick is 1 or 4 or 7) { var cloth = M(new[] { "#1F5E3A", "#8E1F24", "#1F2F4E" }[pick / 3], 0.1f); Vector3 A(float q, float y, float v) => s.W(u + q, y, v); k_Awning(kk, cloth, A(-r, high * 0.55f, -0.1f), A(r, high * 0.55f, -0.1f), s, r, u, high * 0.55f); } if (pick == 2) { s.Box(kk, neon, u - 0.7f, u + 0.7f, 1.8f, 2.3f, -0.1f, -0.06f); }
                }
            }
            var o = At(cx, cz, yaw); bool ax = Mathf.Abs(Mathf.DeltaAngle(yaw, 0)) < 1 || Mathf.Abs(Mathf.DeltaAngle(yaw, 180)) < 1; float w = ax ? hx : hz, d = ax ? hz : hx; if (lobby <= 0) { Solid(x0, z0, x1, z1); return; }
            var g0 = o.In(0, 0, -d); g0.Solid(-w, -lobby, 0, 2 * d); g0.Solid(lobby, w, 0, 2 * d); if (deep < 2 * d - 0.2f) g0.Solid(-lobby, lobby, deep, 2 * d); var mid = g0.W(0, 0, deep / 2) - P(0, 0, 0); var ki = K(mid.x, mid.z); var gold2 = M("#C9A45C", 0.7f);
            // Inside: marble to the ceiling, brass, a desk nobody gets past without a good morning.
            foreach (int e in new[] { -1, 1 }) { g0.Box(ki, marble, e < 0 ? -lobby : lobby - 0.08f, e < 0 ? -lobby + 0.08f : lobby, 0, high - 0.6f, 0.5f, deep); for (float v = 2.4f; v < deep - 0.6f; v += 3) { g0.Box(ki, gold2, e < 0 ? -lobby + 0.08f : lobby - 0.16f, e < 0 ? -lobby + 0.16f : lobby - 0.08f, 0.2f, high - 1, v - 0.1f, v + 0.1f); g0.Box(ki, warm, e < 0 ? -lobby + 0.08f : lobby - 0.2f, e < 0 ? -lobby + 0.2f : lobby - 0.08f, 2.6f, 3.6f, v + 1.3f, v + 1.6f); } }
            g0.Box(ki, marble, -lobby, lobby, 0, high - 0.6f, deep - 0.08f, deep); g0.Box(ki, cream, -lobby, lobby, high - 0.6f, high - 0.5f, 0.5f, deep); for (float v = 2; v < deep; v += 4) g0.Box(ki, warm, -lobby * 0.5f, lobby * 0.5f, high - 0.68f, high - 0.6f, v, v + 0.5f); var a0 = g0.W(-lobby, 0, 0) - P(0, 0, 0); var b0 = g0.W(lobby, 0, deep) - P(0, 0, 0); ki.Ground(marble, L.R(Mathf.Min(a0.x, b0.x), Mathf.Min(a0.z, b0.z), Mathf.Max(a0.x, b0.x), Mathf.Max(a0.z, b0.z)), 0.04f, 0.5f);
            foreach (int e in new[] { -1, 1 }) { g0.Box(ki, gold2, e * lobby - 0.2f, e * lobby + 0.2f, 0, high * 0.62f, -0.4f, 0.55f); } g0.Box(ki, gold2, -lobby, lobby, high * 0.62f - 0.25f, high * 0.62f, -0.4f, 0.55f); if (sign != null) On(g0, 0, high * 0.62f + (high * 0.38f - 0.7f) / 2, -0.03f, sign, ink, Mathf.Min(lobby * 2.6f, sign.Length * 0.62f), 0.85f);
            if (lobby > 5) { g0.Box(ki, oak2, -lobby + 1, -lobby + 3.6f, 0, 1.1f, deep * 0.4f, deep * 0.4f + 0.8f); g0.Box(ki, marble, -lobby + 0.9f, -lobby + 3.7f, 1.1f, 1.18f, deep * 0.4f - 0.1f, deep * 0.4f + 0.9f); g0.Solid(-lobby + 1, -lobby + 3.6f, deep * 0.4f, deep * 0.4f + 0.8f); var p = g0.W(-lobby + 2.2f, 0, deep * 0.4f + 1.5f) - P(0, 0, 0); Someone(p.x, 0.05f, p.z, g0.Yaw + 180); }
        }
        protected Material oak2 => _oak ??= PocketPet.Look.Wood("#4A3222"); Material _oak;
        protected void k_Awning(Kit k, Material cloth, Vector3 a, Vector3 b, Site s, float r, float u, float y) { k.Face(cloth, s.W(u - r, y - 0.7f, -1.3f), s.W(u - r, y, -0.06f), s.W(u + r, y, -0.06f), s.W(u + r, y - 0.7f, -1.3f), Vector2.one); k.Face(cloth, s.W(u + r, y - 0.7f, -1.3f), s.W(u + r, y, -0.06f), s.W(u - r, y, -0.06f), s.W(u - r, y - 0.7f, -1.3f), Vector2.one); s.Box(k, cloth, u - r, u + r, y - 0.95f, y - 0.7f, -1.32f, -1.29f); }

        protected virtual Town.EuroPlant TowerTree => Town.EuroPlant.Birch;
        /// A whole block of tower: pavement, ground floors, two shafts of different height, tanks and machines on top.
        protected void FullBlock(float x0, float z0, float x1, float z1, int lookA, int lookB, int seed)
        {
            Town.EuroWalk(L, Rect.MinMaxRect(x0, z0, x1, z1), 3, 0, false, seed); x0 += 3; x1 -= 3; z0 += 3; z1 -= 3; float mid = Mathf.Lerp(x0, x1, seed % 2 == 0 ? 0.46f : 0.54f); int n = 0; K((x0 + x1) / 2, (z0 + z1) / 2).Ground(paveG, L.R(x0, z0, x1, z1), 0.05f, 0.4f);
            foreach (var (a, b, look) in new[] { (x0, mid - 2.5f, lookA), (mid + 2.5f, x1, lookB) })
            {
                int its = seed * 3 + n * 7; float back = its % 3 == 0 ? 7 : 0; float za = z0 + back, zb = z1 - (its % 4 == 1 ? 6 : 0); var k = K((a + b) / 2, (za + zb) / 2); Podium(a, za, b, zb, 7, Town.NyPlain(look), Town.NyStone(look), 0, 0, 0, null, null, its); float fl = Town.NyFloor(look); int floors = 34 + its * 11 % 30; int crown = look is 0 or 8 or 11 or 3 ? 1 : its % 5 == 0 ? 3 : its % 2 == 0 ? 2 : 0; var rs = new List<(Rect r, float y)>(); float w = b - a, d = zb - za, inset = 2.5f; float top = Town.NyTower(k, look, L.R(a + inset, za + inset, b - inset, zb - inset), 7, floors, its, crown, rs); Town.NyRoof(k, look, L.R(a, za, b, zb), 7.2f, its, false); Stands(a, za, b, zb, top + 4);
                if (back > 0) { for (float x = a + 3; x < b - 2; x += 6.5f) { Town.EuroTree(L, P(x, z0 + 3), TowerTree, 6); Solid(x - 0.3f, z0 + 2.7f, x + 0.3f, z0 + 3.3f); } Benches(a + 6, z0 + 1.4f, b - 6, z0 + 1.4f, 3, 0); } n++;
            }
        }

        /// A steel cart under an umbrella: hot dogs, or pretzels and nuts.
        protected void Cart(float x, float z, float yaw, int kind)
        {
            var s = At(x, z, yaw); var k = K(x, z); s.Box(k, chrome, -1.1f, 1.1f, 0.45f, 1.15f, -0.5f, 0.5f); s.Box(k, chrome, -1.15f, 1.15f, 1.15f, 1.2f, -0.55f, 0.55f); s.Box(k, Paned, -1, 0.2f, 1.2f, 1.7f, -0.45f, -0.4f); k.Tube(black, s.W(-0.7f, 0.3f, -0.56f), s.W(-0.7f, 0.3f, 0.56f), 0.3f, 12); k.Tube(black, s.W(0.7f, 0.3f, -0.56f), s.W(0.7f, 0.3f, 0.56f), 0.3f, 12); k.Cyl(steel, s.W(0.5f, 1.2f, 0), 0.03f, 1.5f, 6); string a = kind == 0 ? "#F2B21E" : "#1F4E9E", b = kind == 0 ? "#C8322E" : "#F2F0EA";
            for (int i = 0; i < 8; i++) { float t = i * Mathf.PI / 4, u = t + Mathf.PI / 4; var c = s.W(0.5f, 2.95f, 0); Vector3 E(float g) => c + new Vector3(Mathf.Cos(g) * 1.7f, -0.55f, Mathf.Sin(g) * 1.7f); var m = M(i % 2 == 0 ? a : b, 0.15f); k.Tri(m, E(t), c, E(u), Vector2.zero, Vector2.up, Vector2.right); k.Tri(m, E(u), c, E(t), Vector2.zero, Vector2.up, Vector2.right); }
            for (int i = 0; i < 5; i++) if (kind == 0) { k.Tube(M("#C98A44", 0.2f), s.W(-0.9f + i * 0.2f, 1.26f, -0.2f), s.W(-0.9f + i * 0.2f, 1.26f, 0.05f), 0.06f, 7); k.Tube(M("#A8382A", 0.5f), s.W(-0.9f + i * 0.2f, 1.31f, -0.23f), s.W(-0.9f + i * 0.2f, 1.31f, 0.08f), 0.035f, 7); } else k.Ring(M("#9E5E26", 0.3f), s.W(-0.8f + i * 0.2f, 1.4f, 0), 0.12f, 0.05f, 10); On(s, 0, 0.8f, -0.52f, kind == 0 ? "HOT DOGS" : "PRETZELS", kind == 0 ? "#C8322E" : "#1F4E9E", 1.7f, 0.36f); s.Solid(-1.2f, 1.2f, -0.6f, 0.6f); var p = s.W(0, 0, 1.2f) - P(0, 0, 0); Someone(p.x, 0.03f, p.z, yaw + 180); var c2 = s.W(-0.3f, 0, -1.6f) - P(0, 0, 0); if (kind == 0) Someone(c2.x, 0.03f, c2.z, yaw);
        }
    }
}
