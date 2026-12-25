using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Suitcases, duffels, backpacks and boxes, drawn into a Kit: what people wheel beside them, stack on
    /// trolleys and wait for at the baggage belt.
    public static class Luggage
    {
        public enum Kind { Shell, Soft, Duffel, Box, Skis, Backpack }

        static readonly string[] ShellHex = { "#26406B", "#8E2A2E", "#C9CDD2", "#2C3036", "#D8A23A", "#2F6F68", "#B96A86", "#E3DED2" };
        static readonly string[] SoftHex = { "#2A2D35", "#3A4A63", "#5B3A4E", "#3F4B3C", "#6B4A35", "#23262C" };

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Material M(string hex, float s) => Shapes.Mat(Shapes.Hex(hex), s);

        /// How thick a bag is lying down, so it can be laid on a belt or a cart.
        public static float Thick(Kind kind) => kind == Kind.Duffel ? 0.34f : kind == Kind.Box ? 0.36f : kind == Kind.Skis ? 0.16f : kind == Kind.Backpack ? 0.3f : 0.27f;

        /// One bag standing on 'foot', turned by rot around it. look picks its color. pulled: the handle is out.
        public static void Add(Kit k, Kind kind, int look, Vector3 foot, Quaternion rot, bool pulled = false)
        {
            Vector3 P(float x, float y, float z) => foot + rot * V(x, y, z);
            var black = M("#17191D", 0.35f); var metal = M("#B9BEC5", 0.85f); var one = Vector2.one * 0.5f;
            void Bit(Material m, Vector3 at, Vector3 size) => k.Box(m, P(at.x, at.y, at.z), size, rot, one, true, true);
            switch (kind)
            {
                case Kind.Shell:
                case Kind.Soft:
                {
                    bool hard = kind == Kind.Shell; string hex = hard ? ShellHex[look % ShellHex.Length] : SoftHex[look % SoftHex.Length];
                    float s = look % 3 == 0 ? 0.82f : look % 3 == 1 ? 1 : 1.1f, w = 0.46f * s, h = 0.66f * s, d = 0.26f, y = 0.06f + h / 2;
                    var body = M(hex, hard ? 0.7f : 0.12f); var trim = hard ? M(Darker(hex, 0.72f), 0.6f) : black;
                    Round(k, body, foot, rot, V(0, y, 0), V(w, h, d), 0.075f, hard ? 0.045f : 0.03f);
                    // The zip all the way round, and wheels at the corners.
                    Round(k, black, foot, rot, V(0, y, 0.01f), V(w + 0.012f, h + 0.012f, 0.024f), 0.08f, 0.004f);
                    foreach (int a in new[] { -1, 1 }) foreach (int b in hard ? new[] { -1, 1 } : new[] { 1 })
                    {
                        float wx = a * (w / 2 - 0.06f), wz = b * (d / 2 - 0.045f);
                        Bit(black, V(wx, 0.075f, wz), V(0.05f, 0.05f, 0.05f)); k.Tube(black, P(wx - 0.018f, 0.032f, wz), P(wx + 0.018f, 0.032f, wz), 0.032f, 10);
                    }
                    if (hard) for (int i = 0; i < 6; i++) foreach (int f in new[] { -1, 1 }) Bit(trim, V((i - 2.5f) * w * 0.145f, y, f * (d / 2 + 0.002f)), V(0.018f, h * 0.8f, 0.012f));
                    else
                    {
                        Round(k, body, foot, rot, V(0, y - h * 0.16f, -d / 2 - 0.02f), V(w * 0.84f, h * 0.46f, 0.07f), 0.05f, 0.02f); Round(k, body, foot, rot, V(0, y + h * 0.27f, -d / 2 - 0.012f), V(w * 0.84f, h * 0.25f, 0.05f), 0.04f, 0.015f);
                        Bit(metal, V(0, y + h * 0.05f, -d / 2 - 0.058f), V(w * 0.7f, 0.008f, 0.006f)); Bit(metal, V(w * 0.3f, y + h * 0.02f, -d / 2 - 0.062f), V(0.012f, 0.05f, 0.006f));
                    }
                    // Grips on the top and the side, and the pull handle at the back.
                    Grip(k, black, P(-0.09f, 0.06f + h, 0), P(0.09f, 0.06f + h, 0), rot * Vector3.up); Grip(k, black, P(w / 2, y - 0.09f, 0), P(w / 2, y + 0.09f, 0), rot * Vector3.right);
                    float up = pulled ? 0.42f : 0.035f; foreach (int a in new[] { -1, 1 }) k.Tube(metal, P(a * 0.1f, h - 0.02f, d / 2 - 0.035f), P(a * 0.1f, 0.06f + h + up, d / 2 - 0.035f), 0.009f, 6);
                    k.Tube(black, P(-0.12f, 0.06f + h + up, d / 2 - 0.035f), P(0.12f, 0.06f + h + up, d / 2 - 0.035f), 0.016f, 8);
                    // The airline's paper tag round the grip.
                    if (look % 2 == 0) k.Box(M("#F6F5F0", 0.2f), P(0.13f, 0.05f + h, -d / 2 + 0.03f), V(0.035f, 0.2f, 0.004f), rot * Quaternion.Euler(-24, 0, 14), one, true, true);
                    break;
                }
                case Kind.Duffel:
                {
                    var body = M(new[] { "#2F4F6E", "#7B2F2B", "#3B3F45", "#5C6B3F" }[look % 4], 0.12f); const float r = 0.17f, l = 0.3f;
                    k.Tube(body, P(-l, r, 0), P(l, r, 0), r, 14); foreach (int a in new[] { -1, 1 }) { k.Tube(body, P(a * l, r, 0), P(a * (l + 0.05f), r, 0), r, 14, true, r * 0.78f); k.Tube(black, P(a * 0.16f - 0.02f, r, 0), P(a * 0.16f + 0.02f, r, 0), r + 0.006f, 14, false); }
                    Bit(metal, V(0, 2 * r + 0.002f, 0), V(0.5f, 0.008f, 0.014f)); foreach (int a in new[] { -1, 1 }) Arc(k, black, P(-0.16f, r * 1.75f, a * 0.1f), P(0.16f, r * 1.75f, a * 0.1f), rot * V(0, 0.16f, a * 0.04f));
                    break;
                }
                case Kind.Box:
                {
                    var card = M("#B98F5E", 0.08f); Bit(card, V(0, 0.18f, 0), V(0.52f, 0.36f, 0.4f)); Bit(M("#D9C49A", 0.5f), V(0, 0.18f, 0), V(0.07f, 0.366f, 0.406f));
                    Bit(M("#C5352C", 0.2f), V(-0.15f, 0.23f, -0.2f), V(0.13f, 0.09f, 0.006f)); Bit(M("#F6F5F0", 0.2f), V(0.15f, 0.15f, -0.2f), V(0.13f, 0.17f, 0.006f)); for (int i = 0; i < 5; i++) Bit(black, V(0.105f + i * 0.022f, 0.12f, -0.204f), V(0.008f + i % 2 * 0.005f, 0.07f, 0.002f));
                    break;
                }
                case Kind.Skis:
                {
                    var body = M(new[] { "#1F3E6B", "#2A2D33", "#8E2A2E" }[look % 3], 0.15f); Round(k, body, foot, rot, V(0, 0.86f, 0), V(0.27f, 1.7f, 0.15f), 0.11f, 0.03f);
                    foreach (float y in new[] { 0.45f, 1.25f }) Round(k, black, foot, rot, V(0, y, 0), V(0.285f, 0.05f, 0.165f), 0.02f, 0.004f); Bit(M("#E9E4D8", 0.2f), V(0, 0.86f, -0.078f), V(0.09f, 0.6f, 0.006f)); Arc(k, black, P(0, 0.62f, -0.08f), P(0, 1.08f, -0.08f), rot * V(0, 0, -0.12f));
                    break;
                }
                default:
                {
                    var body = M(new[] { "#C1552F", "#2F6F68", "#39424E", "#B98A2E" }[look % 4], 0.12f); Round(k, body, foot, rot, V(0, 0.3f, 0), V(0.32f, 0.58f, 0.2f), 0.09f, 0.04f); Round(k, body, foot, rot, V(0, 0.2f, -0.13f), V(0.25f, 0.28f, 0.09f), 0.06f, 0.03f);
                    Round(k, body, foot, rot, V(0, 0.56f, -0.01f), V(0.31f, 0.1f, 0.24f), 0.045f, 0.03f); Round(k, black, foot, rot, V(0, 0.5f, -0.01f), V(0.325f, 0.018f, 0.21f), 0.008f, 0.003f); foreach (int a in new[] { -1, 1 }) { Arc(k, black, P(a * 0.09f, 0.52f, 0.1f), P(a * 0.1f, 0.08f, 0.1f), rot * V(0, 0, 0.1f)); k.Tube(M("#6E8FA8", 0.7f), P(a * 0.19f, 0.06f, 0), P(a * 0.19f, 0.26f, 0), 0.035f, 8); }
                    break;
                }
            }
        }

        /// Lying on its back on a belt or a cart, heading yaw.
        public static void Lay(Kit k, Kind kind, int look, Vector3 at, float yaw)
        {
            var turn = Quaternion.Euler(0, yaw, 0);
            if (kind == Kind.Duffel || kind == Kind.Box) { Add(k, kind, look, at, turn); return; }
            var flat = turn * Quaternion.Euler(90, 0, 0); float tall = kind == Kind.Skis ? 1.72f : 0.7f;
            Add(k, kind, look, at + Vector3.up * (Thick(kind) / 2 + 0.01f) - flat * Vector3.up * (tall / 2), flat);
        }

        /// A block with rounded corners seen from the front and a small bevel round its edges.
        static void Round(Kit k, Material m, Vector3 foot, Quaternion rot, Vector3 mid, Vector3 size, float r, float bevel)
        {
            const int Arc = 3; int n = 4 * (Arc + 1); var ring = new Vector2[n]; r = Mathf.Min(r, Mathf.Min(size.x, size.y) / 2 - 0.001f);
            for (int c = 0; c < 4; c++) for (int i = 0; i <= Arc; i++)
            {
                float a = (c * 90 + i * 90f / Arc) * Mathf.Deg2Rad; float cx = (c == 0 || c == 3 ? 1 : -1) * (size.x / 2 - r), cy = (c < 2 ? 1 : -1) * (size.y / 2 - r);
                ring[c * (Arc + 1) + i] = new Vector2(cx + Mathf.Cos(a) * r, cy + Mathf.Sin(a) * r);
            }
            Vector2 inset = new Vector2(1 - 2 * bevel / size.x, 1 - 2 * bevel / size.y); float d = size.z / 2;
            Vector3 Q(int i, bool full, float z) { var p = ring[(i + n) % n]; if (!full) p = Vector2.Scale(p, inset); return foot + rot * (mid + V(p.x, p.y, z)); }
            var u = Vector2.zero;
            for (int i = 0; i < n; i++)
            {
                k.Quad(m, Q(i + 1, true, -d + bevel), Q(i + 1, true, d - bevel), Q(i, true, d - bevel), Q(i, true, -d + bevel), u, u, u, u);
                k.Quad(m, Q(i + 1, false, -d), Q(i + 1, true, -d + bevel), Q(i, true, -d + bevel), Q(i, false, -d), u, u, u, u);
                k.Quad(m, Q(i + 1, true, d - bevel), Q(i + 1, false, d), Q(i, false, d), Q(i, true, d - bevel), u, u, u, u);
                k.Tri(m, foot + rot * (mid + V(0, 0, -d)), Q(i + 1, false, -d), Q(i, false, -d), u, u, u); k.Tri(m, foot + rot * (mid + V(0, 0, d)), Q(i, false, d), Q(i + 1, false, d), u, u, u);
            }
        }

        static void Grip(Kit k, Material m, Vector3 a, Vector3 b, Vector3 outward)
        {
            var o = outward * 0.028f; k.Tube(m, a, a + o, 0.009f, 6, false); k.Tube(m, b, b + o, 0.009f, 6, false); k.Tube(m, a + o, b + o, 0.012f, 6);
        }

        /// A strap from a to b, bowed out by 'bow'.
        static void Arc(Kit k, Material m, Vector3 a, Vector3 b, Vector3 bow)
        {
            const int n = 7; var was = a;
            for (int i = 1; i <= n; i++) { float t = i / (float)n; var p = Vector3.Lerp(a, b, t) + bow * Mathf.Sin(t * Mathf.PI); k.Tube(m, was, p, 0.013f, 5, false); was = p; }
        }

        static string Darker(string hex, float f) { var c = Shapes.Hex(hex) * f; return "#" + ColorUtility.ToHtmlStringRGB(c); }

        /// What the traveler at n might have brought.
        public static Kind Pick(int n, bool snow) => (n % 9) switch { 2 or 6 => Kind.Soft, 3 => Kind.Duffel, 5 => Kind.Backpack, 7 => snow ? Kind.Skis : Kind.Soft, 8 => Kind.Box, _ => Kind.Shell };

        /// A trolley of steel tube, its basket at the back, heading yaw; with 'bags' stacked on it.
        public static void Trolley(Kit k, Vector3 at, float yaw, int bags, int look, bool snow)
        {
            var rot = Quaternion.Euler(0, yaw, 0); Vector3 P(float x, float y, float z) => at + rot * V(x, y, z);
            var steel = M("#BFC5CB", 0.85f); var black = M("#17191D", 0.3f); var red = M("#C5352C", 0.4f);
            foreach (int a in new[] { -1, 1 })
            {
                k.Tube(steel, P(a * 0.2f, 0.2f, 0.62f), P(a * 0.29f, 0.24f, -0.34f), 0.016f, 8); k.Tube(steel, P(a * 0.29f, 0.24f, -0.34f), P(a * 0.29f, 1.02f, -0.5f), 0.016f, 8);
                k.Tube(black, P(a * 0.29f - 0.02f, 0.09f, -0.34f), P(a * 0.29f + 0.02f, 0.09f, -0.34f), 0.09f, 12); k.Tube(steel, P(a * 0.29f, 0.09f, -0.34f), P(a * 0.29f, 0.24f, -0.34f), 0.014f, 6);
            }
            k.Tube(black, P(-0.02f, 0.08f, 0.55f), P(0.02f, 0.08f, 0.55f), 0.08f, 12); k.Tube(steel, P(0, 0.08f, 0.55f), P(0, 0.2f, 0.55f), 0.014f, 6); k.Tube(steel, P(-0.2f, 0.2f, 0.62f), P(0.2f, 0.2f, 0.62f), 0.016f, 8);
            for (int i = 0; i < 5; i++) k.Tube(steel, P(-0.27f + i * 0.004f, 0.23f, -0.28f + i * 0.2f), P(0.27f - i * 0.004f, 0.23f, -0.28f + i * 0.2f), 0.009f, 6);
            k.Tube(red, P(-0.31f, 1.03f, -0.5f), P(0.31f, 1.03f, -0.5f), 0.024f, 10); for (int i = 0; i < 4; i++) k.Tube(steel, P(-0.29f, 0.4f + i * 0.17f, -0.375f - i * 0.034f), P(0.29f, 0.4f + i * 0.17f, -0.375f - i * 0.034f), 0.008f, 6);
            float y = 0.25f; for (int i = 0; i < bags; i++) { var kind = i == 0 ? Kind.Shell : Pick(look + i * 4, false); Lay(k, kind, look + i * 3, P(0, y, 0.12f), yaw + (i % 2 == 0 ? 90 : 84)); y += Thick(kind) + 0.02f; }
        }
    }

    /// A baggage belt going round: black plates overlapping like scales, and the bags riding on them.
    /// It runs while you're in the building.
    public class BagLoop : MonoBehaviour
    {
        /// How wide the belt is.
        public const float Wide = 1.0f;

        Workplace w; Vector3 at; float half, turn, len, speed, gone;
        Transform[] plates, bags; float[] askew;
        static Mesh plate; static Material rubber;

        /// A long loop standing along z: straights of 2*half meters, round ends of radius turn (to the belt's middle).
        public void Set(Workplace place, Vector3 middle, float half, float turn, float speed, int count, int seed, bool snow)
        {
            w = place; at = middle; this.half = half; this.turn = turn; this.speed = speed; len = 4 * half + 2 * Mathf.PI * turn;
            if (rubber == null) rubber = Shapes.Mat(Shapes.Hex("#24272C"), 0.45f);
            if (plate == null) plate = Shapes.RoundedBoxMesh(new Vector3(Wide, 0.03f, 0.74f), 0.014f);
            plates = new Transform[Mathf.RoundToInt(len / 0.5f)];
            for (int i = 0; i < plates.Length; i++)
            {
                var g = new GameObject("Belt plate"); g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = plate;
                var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = rubber; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; plates[i] = g.transform;
            }
            var rng = new System.Random(seed); bags = new Transform[count]; askew = new float[count];
            for (int i = 0; i < count; i++)
            {
                var k = new Kit(); var kind = Luggage.Pick(seed + i * 5, snow); Luggage.Lay(k, kind, seed + i * 3, Vector3.zero, 0);
                bags[i] = k.Build(transform, "Bag", true, true).transform; askew[i] = kind == Luggage.Kind.Skis ? rng.Next(-6, 7) : rng.Next(-32, 33) + (rng.Next(3) == 0 ? 90 : 0);
            }
            Place();
        }

        /// Where the belt is d meters along it, and which way it's going there.
        (Vector3 at, float yaw) On(float d)
        {
            d = Mathf.Repeat(d, len); float side = 2 * half, bend = Mathf.PI * turn;
            if (d < side) return (at + new Vector3(turn, 0, -half + d), 0);
            d -= side;
            if (d < bend) { float a = d / turn; return (at + new Vector3(Mathf.Cos(a) * turn, 0, half + Mathf.Sin(a) * turn), -a * Mathf.Rad2Deg); }
            d -= bend;
            if (d < side) return (at + new Vector3(-turn, 0, half - d), 180);
            d -= side; float b = d / turn; return (at + new Vector3(-Mathf.Cos(b) * turn, 0, -half - Mathf.Sin(b) * turn), 180 - b * Mathf.Rad2Deg);
        }

        void Place()
        {
            for (int i = 0; i < plates.Length; i++) { var (p, yaw) = On(gone + i * len / plates.Length); plates[i].SetPositionAndRotation(p, Quaternion.Euler(1.6f, yaw, 0)); }
            for (int i = 0; i < bags.Length; i++)
            {
                // Not evenly spaced: they came off the plane in clumps.
                var (p, yaw) = On(gone + (i + 0.3f * Mathf.Sin(i * 2.4f)) * len / bags.Length); p.y += 0.03f; bags[i].SetPositionAndRotation(p, Quaternion.Euler(0, yaw + askew[i], 0));
            }
        }

        void Update()
        {
            if (w == null || Hall.In != w) return;
            gone = Mathf.Repeat(gone + speed * Time.deltaTime, len); Place();
        }
    }
}
