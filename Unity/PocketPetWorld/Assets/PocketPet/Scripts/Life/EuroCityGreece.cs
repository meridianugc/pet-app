using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What the cities of Greece share: the yellow kiosk that never shuts, cats, the flag, bougainvillea, and on the islands
    /// churches with blue domes, white cubes that grow out of one another, and windmills.
    public abstract class GreekCity : LusoCity
    {
        protected Material whiteA, blueA, boug;
        protected void GreekBegin() { whiteA = Surf.Get("stucco", "#F6F4EE", 1) ?? white; blueA = M("#2B6FB4", 0.35f); boug = M("#C2347E", 0.1f); }

        protected void Periptero(float x, float z, float yaw, int seed)
        {
            var s = At(x, z, yaw); var k = K(x, z); s.Box(k, M("#E8B93A", 0.3f), -1.3f, 1.3f, 0, 2.5f, 0, 2.2f); s.Box(k, whiteA, -2.2f, 2.2f, 2.5f, 2.62f, -1.3f, 3); foreach (float u in new[] { -2.1f, 2.1f }) foreach (float v in new[] { -1.2f, 2.9f }) k.Tube(steel, s.W(u, 0, v), s.W(u, 2.5f, v), 0.03f, 5); s.Box(k, warm, -0.6f, 0.6f, 1.2f, 2.1f, -0.03f, 0); s.Box(k, oak, -1.2f, 1.2f, 0.95f, 1.05f, -0.4f, 0); for (int i = 0; i < 12; i++) s.Box(k, M(Shards[(i + seed) % 8], 0.3f), -1.25f + i % 6 * 0.42f, -0.9f + i % 6 * 0.42f, 0.2f + i / 6 * 0.36f, 0.48f + i / 6 * 0.36f, -0.3f, 0); foreach (int e in new[] { -1, 1 }) { s.Box(k, blueA, e * 1.9f - 0.35f, e * 1.9f + 0.35f, 0, 1.9f, 0.4f, 1.6f); s.Box(k, glass, e * 1.9f - 0.3f, e * 1.9f + 0.3f, 0.3f, 1.7f, 0.37f, 0.4f); } On(s, 0, 2.9f, -1.32f, "ΠΕΡΙΠΤΕΡΟ", "#1F5FA8", 2.8f, 0.42f); s.Solid(-2.25f, 2.25f, 0, 2.2f); s.Solid(-1.2f, 1.2f, -0.4f, 0);
        }
        /// Every third step in Athens has one of these on it.
        protected void Cat(float x, float y, float z, float yaw, int seed)
        {
            string[] coat = { "#D98A3E", "#2A2624", "#E9E4DA", "#8E8478" }; Town.EuroThing(L, P(x, y, z), 0.7f, 1, (k, p) => { var q = Quaternion.Euler(0, yaw, 0); var m = M(coat[seed % 4], 0.1f); Vector3 V(float a, float b, float c) => p + q * new Vector3(a, b, c); if (seed % 3 == 0) { k.Dome(m, V(0, 0, 0), 0.2f, 0.16f, 9, 4); k.Dome(m, V(0.12f, 0.05f, 0.14f), 0.09f, 0.12f, 7, 3); k.Tube(m, V(-0.18f, 0.03f, 0), V(0, 0.03f, 0.22f), 0.03f, 5); } else { k.Tube(m, V(0, 0.08f, -0.1f), V(0, 0.3f, 0.06f), 0.11f, 8, true, 0.075f); k.Dome(m, V(0, 0.3f, 0.09f), 0.085f, 0.13f, 8, 4); foreach (int e in new[] { -1, 1 }) { k.Tube(m, V(e * 0.05f, 0, 0.12f), V(e * 0.05f, 0.22f, 0.08f), 0.025f, 5); k.Tube(m, V(e * 0.05f, 0.39f, 0.09f), V(e * 0.06f, 0.46f, 0.09f), 0.03f, 4, true, 0.004f); } k.Tube(m, V(0, 0.04f, -0.16f), V(0.16f, 0.03f, -0.28f), 0.022f, 5); } });
        }
        /// Nine stripes and a cross.
        protected void Greek(Kit k, Vector3 top, float yaw, float w)
        {
            var q = Quaternion.Euler(0, yaw, 0); float h = w * 0.66f; void R(Material m, float x0, float x1, float y0, float y1, float d) => k.Box(m, top + q * new Vector3((x0 + x1) / 2, -(y0 + y1) / 2, 0), new Vector3(x1 - x0, y1 - y0, d), yaw, 1, true, true); for (int i = 0; i < 9; i++) R(i % 2 == 0 ? blueA : white, 0, w, i * h / 9, (i + 1) * h / 9, 0.03f); float c = h * 5 / 9; R(blueA, 0, c, 0, c, 0.04f); R(white, c * 0.4f, c * 0.6f, 0, c, 0.05f); R(white, 0, c, c * 0.4f, c * 0.6f, 0.05f);
        }
        protected void FlagPole(float x, float z, float high, float yaw) { var k = K(x, z); k.Cyl(steel, P(x, 0, z), 0.12f, high, 8); Greek(k, P(x, high - 0.1f, z), yaw, high * 0.34f); SolidPoly(x, z, 0.16f, 6, 0); }
        /// A pink cloud growing out of a wall.
        protected void Bougainvillea(Kit k, Vector3 foot, float high, int seed) { k.Tube(oak, foot, foot + Vector3.up * high * 0.8f, 0.05f, 5); for (int i = 0; i < 9; i++) { float a = i * 2.4f + seed; k.Dome(i % 4 == 3 ? pine : boug, foot + new Vector3(Mathf.Cos(a) * 0.7f, high * (0.5f + i * 0.055f), Mathf.Sin(a) * 0.35f), 0.4f + i % 3 * 0.12f, 0.36f, 6, 3); } }

        // ---------- The islands ----------

        protected Site SiteAt(float x, float y, float z, float yaw) => new Site(L, P(x, y, z), yaw);
        /// A round roof over a site, from v0 to v1.
        protected void Vault(Kit k, Material m, Site s, float u0, float u1, float y, float rise, float v0, float v1, int n = 10)
        {
            float c = (u0 + u1) / 2, r = (u1 - u0) / 2; Vector3 V(int i, float v) { float a = i * Mathf.PI / n; return s.W(c - Mathf.Cos(a) * r, y + Mathf.Sin(a) * rise, v); }
            for (int i = 0; i < n; i++) { k.Face(m, V(i, v0), V(i, v1), V(i + 1, v1), V(i + 1, v0), Vector2.one * 0.4f); Vector3 a = s.W(c, y, v0), b = s.W(c, y, v1); k.Tri(m, a, V(i, v0), V(i + 1, v0), Vector2.zero, Vector2.up, Vector2.one); k.Tri(m, b, V(i + 1, v1), V(i, v1), Vector2.zero, Vector2.up, Vector2.one); }
        }
        /// A white church you can walk into: a round roof, a blue dome if the captain who paid for it had a good year, and a wall of bells.
        protected void Chapel(float x, float y, float z, float yaw, float W, float D, float H, bool domed, int bells)
        {
            var s = SiteAt(x, y, z, yaw); var c = s.W(0, 0, 2) - P(0, 0, 0); var k = K(c.x, c.z); c = s.W(0, 0, D * 0.7f) - P(0, 0, 0); var ki = K(c.x, c.z); Shell(k, ki, s, W, D, H, 1, 2.6f, whiteA, whiteA, marble, false, whiteA); Vault(k, whiteA, s, -W, W, H, W * 0.42f, 0, D);
            float r = W * 0.6f, top = H + W * 0.3f; if (domed) { k.Cyl(whiteA, s.W(0, top, D * 0.6f), r, r * 0.95f, 16); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; k.Box(blueA, s.W(0, top + r * 0.5f, D * 0.6f) + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * r * 0.985f, new Vector3(0.1f, r * 0.5f, r * 0.24f), -a * Mathf.Rad2Deg, 1, true, true); } k.Dome(blueA, s.W(0, top + r * 0.95f, D * 0.6f), r * 1.04f, r * 0.98f, 20, 8); k.Cyl(white, s.W(0, top + r * 1.9f, D * 0.6f), 0.12f, 0.3f, 8); s.Box(k, white, -0.05f, 0.05f, top + r * 1.9f + 0.3f, top + r * 1.9f + 1.4f, D * 0.6f - 0.05f, D * 0.6f + 0.05f); s.Box(k, white, -0.34f, 0.34f, top + r * 1.9f + 0.85f, top + r * 1.9f + 0.95f, D * 0.6f - 0.05f, D * 0.6f + 0.05f); }
            // The bells hang in holes in a wall that has no other job.
            float bw = bells * 0.75f + 0.5f; s.Box(k, whiteA, -bw, bw, H - 0.2f, H + 1.1f, -0.15f, 0.65f); for (int i = 0; i <= bells; i++) { float u = -bw + 0.25f + i * (bw * 2 - 0.5f) / bells; s.Box(k, whiteA, u - 0.25f, u + 0.25f, H + 1.1f, H + 2.8f, -0.15f, 0.65f); if (i == bells) break; float m = u + (bw * 2 - 0.5f) / bells / 2; k.Cyl(gilt, s.W(m, H + 1.7f, 0.25f), 0.34f, 0.6f, 10, true, 0.5f, 0.16f); } s.Box(k, whiteA, -bw - 0.1f, bw + 0.1f, H + 2.8f, H + 3.1f, -0.2f, 0.7f); Vault(k, whiteA, s, -bw * 0.6f, bw * 0.6f, H + 3.1f, 0.7f, -0.15f, 0.65f, 8); s.Box(k, white, -0.05f, 0.05f, H + 3.7f, H + 4.7f, 0.2f, 0.3f); s.Box(k, white, -0.3f, 0.3f, H + 4.2f, H + 4.3f, 0.2f, 0.3f);
            foreach (int e in new[] { -1, 1 }) { s.Box(k, blueA, e * 1.2f - 0.18f, e * 1.2f + 0.18f, 0, 2.7f, -0.05f, 0); } s.Box(k, blueA, -1.38f, 1.38f, 2.65f, 2.95f, -0.05f, 0); foreach (var q in new[] { s.In(-W, 0, D, 90), s.In(W, 0, 0, -90) }) for (float u = 2.4f; u < D - 1; u += 3.2f) Opening(k, q, u, 1.9f, 0.7f, 1.5f, true, blueA, glass, 0.12f);
            // Inside: gold, wax, and somebody's grandmother's lamp.
            float w = W - 0.75f; int n = Mathf.Max(3, Mathf.RoundToInt(w)); for (int i = 0; i < n; i++) { float u = -w + (i + 0.5f) * w * 2 / n, h = w / n * 0.86f; s.Box(ki, gilt, u - h, u + h, 1, 3, D - 1.75f, D - 1.65f); s.Box(ki, M(new[] { "#7A1F2A", "#2B6FB4", "#6E5A2A" }[i % 3], 0.2f), u - h + 0.12f, u + h - 0.12f, 1.12f, 2.88f, D - 1.78f, D - 1.75f); ki.Dome(M("#C98A5A", 0.2f), s.W(u, 2.1f, D - 1.8f), h * 0.36f, 0.4f, 8, 4); } s.Box(ki, oak, -w, w, 0.05f, Mathf.Min(3.4f, H - 0.4f), D - 1.65f, D - 1.45f); s.Solid(-w, w, D - 1.8f, D - 1.45f);
            { float u = -W * 0.55f, v = D * 0.35f; ki.Cyl(gilt, s.W(u, 0.05f, v), 0.34f, 0.9f, 12, true, 0.5f, 0.44f); for (int i = 0; i < 9; i++) { float a = i * 0.7f, g = i % 3 * 0.1f; ki.Cyl(warm, s.W(u + Mathf.Cos(a) * g, 0.95f, v + Mathf.Sin(a) * g), 0.015f, 0.3f, 4); } c = s.W(u, 0, v) - P(0, 0, 0); SolidPoly(c.x, c.z, 0.42f, 8, 0); ki.Tube(gilt, s.W(0, H - 0.1f, D * 0.5f), s.W(0, 2.9f, D * 0.5f), 0.015f, 4); ki.Cyl(gilt, s.W(0, 2.75f, D * 0.5f), 0.22f, 0.12f, 12); ki.Dome(warm, s.W(0, 2.87f, D * 0.5f), 0.14f, 0.16f, 8, 3); }
        }
        /// One white cube of a village: a round roof, or a small dome, or a flat one with a ladder up. door: 0 south, 1 east, 2 north, 3 west.
        protected void Cube(float x, float z, float w, float d, float h, int door, int seed, Material wall = null)
        {
            wall = wall ?? whiteA; var side = new[] { SiteAt(x, 0, z - d, 0), SiteAt(x + w, 0, z, -90), SiteAt(x, 0, z + d, 180), SiteAt(x - w, 0, z, 90) }; var dp = side[door].W(0, 0, -0.6f) - P(0, 0, 0); float y = Height(dp.x, dp.z); h = Mathf.Max(h, Mathf.Max(Mathf.Max(Height(x - w, z - d), Height(x + w, z - d)), Mathf.Max(Height(x - w, z + d), Height(x + w, z + d))) - y + 2.3f); var k = K(x, z); B(k, wall, x - w, x + w, y - 3, y + h, z - d, z + d, false); Solid(x - w, z - d, x + w, z + d);
            var paint = seed % 4 == 0 ? M("#8FB8D0", 0.3f) : seed % 4 == 1 ? oak : seed % 4 == 2 ? M("#5E8A6E", 0.3f) : blueA; int kind = seed * 7 % 5; var up = SiteAt(x, y, z - d, 0);
            if (kind < 2) Vault(k, wall, up, -w, w, y + h - y, w * 0.45f, 0, d * 2); else { foreach (int e in new[] { -1, 1 }) { B(k, wall, x - w, x + w, y + h, y + h + 0.9f, z + e * (d - 0.13f) - 0.13f, z + e * (d - 0.13f) + 0.13f, true); B(k, wall, x + e * (w - 0.13f) - 0.13f, x + e * (w - 0.13f) + 0.13f, y + h, y + h + 0.9f, z - d + 0.26f, z + d - 0.26f, true); } if (kind == 2) { k.Cyl(wall, P(x, y + h, z), Mathf.Min(w, d) * 0.6f, 0.6f, 14); k.Dome(seed % 3 == 0 ? blueA : wall, P(x, y + h + 0.6f, z), Mathf.Min(w, d) * 0.62f, Mathf.Min(w, d) * 0.5f, 16, 6); } else { var deck = High(x - w, z - d, x + w, z + d, y + h, 0.9f); int l = (door + 1) % 4; float ly = l == 0 ? 180 : l == 1 ? 90 : l == 2 ? 0 : -90; Ladder(l == 1 ? x + w + 0.02f : l == 3 ? x - w - 0.02f : x + w * 0.5f, l == 0 ? z - d - 0.02f : l == 2 ? z + d + 0.02f : z + d * 0.5f, ly, h, deck, 1.6f, y); B(k, wall, x - w + 0.5f, x - w + 1.2f, y + h, y + h + 1.5f, z - d + 0.5f, z - d + 1.2f); } }
            for (int i = 0; i < 4; i++)
            {
                var q = side[i]; q = new Site(L, new Vector3(q.O.x, y, q.O.z), q.Yaw); float half = i % 2 == 0 ? w : d; if (i == door) { Opening(k, q, 0, 0.05f, 1, 2.1f, seed % 2 == 0, wall, paint, 0.12f); q.Box(k, pale, -0.8f, 0.8f, 0, 0.14f, -0.5f, 0); if (half > 3) { Opening(k, q, -half * 0.6f, 1.2f, 0.7f, 1, false, wall, glass, 0.12f); q.Box(k, paint, -half * 0.6f - 0.75f, -half * 0.6f - 0.4f, 1.2f, 2.2f, -0.06f, 0); } foreach (int e in new[] { -1, 1 }) { k.Cyl(e < 0 ? whiteA : M("#C9562E", 0.2f), q.W(e * 1.15f, 0, -0.35f), 0.18f, 0.32f, 8, true, 0.5f, 0.24f); k.Dome(e < 0 ? boug : pine, q.W(e * 1.15f, 0.32f, -0.35f), 0.3f, 0.4f, 7, 3); } }
                else { for (int e = -1; e <= 1; e += 2) if (half > 2.6f || e < 0) Opening(k, q, half > 2.6f ? e * half * 0.45f : 0, 1.3f, 0.65f, 0.85f + (seed + i) % 2 * 0.2f, false, wall, glass, 0.12f); }
                if (i == (door + 3) % 4 && seed % 3 == 0) Bougainvillea(k, q.W(half * 0.7f, 0, -0.25f), h * 0.9f, seed);
            }
        }
        /// A round mill with a straw hat and ten arms.
        protected void Mill(float x, float y, float z, float yaw)
        {
            var s = SiteAt(x, y, z, yaw); var k = K(x, z); k.Cyl(whiteA, P(x, y - 1, z), 2.9f, 7.4f, 20, true, 0.5f, 2.5f); k.Cyl(straw2, P(x, y + 6.3f, z), 2.9f, 2.3f, 20, false, 0.5f, 0.08f); Eave(k, straw2, P(x, y + 6.35f, z), 2.4f, 2.9f, 20, 0.12f); SolidPoly(x, z, 2.9f, 12, 0); var h = s.W(0, 6.2f, -3.7f); k.Tube(oak, s.W(0, 6.4f, 0), h, 0.16f, 8); Vector3 A(int i, float r) { float a = i * Mathf.PI / 6; return h + s.W(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0) - s.W(0, 0, 0); }
            for (int i = 0; i < 12; i++) { k.Tube(oak, h, A(i, 4.3f), 0.05f, 5); k.Tube(cream, A(i, 4.3f), A(i + 1, 4.3f), 0.015f, 3, false); if (i % 2 == 0) foreach (bool back in new[] { false, true }) { Vector3 a = A(i, 0.9f), b = A(i, 4.2f), c = Vector3.Lerp(A(i + 1, 4.2f), A(i, 4.2f), 0.35f); if (back) k.Tri(whiteA, a, b, c, Vector2.zero, Vector2.up, Vector2.one); else k.Tri(whiteA, a, c, b, Vector2.zero, Vector2.up, Vector2.one); } } k.Tube(oak, h, s.W(0, 6.1f, -4.8f), 0.1f, 6);
            Opening(k, s, 0, 0.05f, 1, 2, true, whiteA, blueA, 0.1f); s.Box(k, blueA, -0.5f, 0.5f, 0, 2, -2.85f, -2.7f); foreach (float yy in new[] { 3.2f, 5 }) s.Box(k, blueA, -0.3f, 0.3f, yy, yy + 0.7f, -2.78f, -2.5f);
        }
    }
}
