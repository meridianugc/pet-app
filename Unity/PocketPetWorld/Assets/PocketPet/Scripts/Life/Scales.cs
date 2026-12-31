using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// One of the lizard people: somebody with green skin, a lizard's head on a thick neck, a crest down the back of it and a
    /// tail that swings as they walk. The body and its movements are everyone else's.
    [DefaultExecutionOrder(61)]
    public class Scales : MonoBehaviour
    {
        static readonly string[] Back = { "#5E9A45", "#2F8A7A", "#8E9A3C", "#3E7F52" }, Throat = { "#C9D98A", "#A9D9C0", "#E3D79A", "#E9CF8A" }, Crest = { "#E8843A", "#E3C04A", "#B8483A", "#E0A83A" };
        static readonly Dictionary<(Material, int), Material> skins = new Dictionary<(Material, int), Material>(); static readonly Dictionary<string, Material> hides = new Dictionary<string, Material>(); static Texture2D grain;

        Avatar who; Transform bound, headBone, hips, head, jaw, eyes, crown; readonly List<Transform> tail = new List<Transform>(); Quaternion turn; int hue; float size = 1, mouth, blink, sway, wag; Vector3 last; bool sat;

        public static Scales On(Avatar a, int hue, float size = 1)
        {
            if (a == null) return null; var s = a.GetComponent<Scales>() ?? a.gameObject.AddComponent<Scales>(); s.who = a; s.hue = Mathf.Abs(hue) % 4; s.size = size; s.blink = 2 + hue; a.transform.localScale = Vector3.one * size; s.Bind(); return s;
        }

        // ---------- Hide ----------

        /// Small overlapping scales, darker at their edges.
        static Material Hide(string hex)
        {
            if (hides.TryGetValue(hex, out var m) && m != null) return m;
            const int n = 128; if (grain == null)
            {
                grain = new Texture2D(n, n, TextureFormat.RGBA32, true) { name = "Scales", wrapMode = TextureWrapMode.Repeat }; var px = new Color32[n * n];
                for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                {
                    float best = 9, second = 9, tone = 0; for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) { int row = Mathf.FloorToInt(y / 16f) + j; float cx = (Mathf.Floor(x / 16f) + i + (((row % 2) + 2) % 2) * 0.5f + 0.25f) * 16, cy = (row + 0.5f) * 16, d = new Vector2(x - cx, (y - cy) * 1.1f).magnitude / 16; if (d < best) { second = best; best = d; tone = Mathf.Repeat(Mathf.Repeat(cx, n) * 0.137f + Mathf.Repeat(cy, n) * 0.311f, 1); } else if (d < second) second = d; }
                    float edge = Mathf.Clamp01((second - best) * 5), l = Mathf.Lerp(0.42f, 0.84f + tone * 0.16f, edge); px[y * n + x] = new Color(l, l, l, 1);
                }
                grain.SetPixels32(px); grain.Apply(true, true);
            }
            m = new Material(Shapes.Mat(Shapes.Hex(hex), 0.48f)) { name = "Scaly hide" }; m.mainTexture = grain; if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", grain); return hides[hex] = m;
        }

        /// A tube of changing section along a line: at each stop, its middle, its half width, how far it goes up and down.
        static void Loft(Kit k, Material top, Material under, Vector3 origin, (Vector3 at, float w, float up, float down)[] stops, int round = 18, bool uprightRings = true)
        {
            int n = stops.Length; var g = new Vector3[n, round + 1]; var nn = new Vector3[n, round + 1]; var u = new Vector2[n, round + 1]; float run = 0;
            for (int i = 0; i < n; i++) { if (i > 0) run += (stops[i].at - stops[i - 1].at).magnitude; for (int j = 0; j <= round; j++) { float a = -Mathf.PI / 2 + j * Mathf.PI * 2 / round, c = Mathf.Cos(a), s = Mathf.Sin(a); var o = uprightRings ? new Vector3(c * stops[i].w, s * (s > 0 ? stops[i].up : stops[i].down), 0) : new Vector3(c * stops[i].w, 0, s * (s > 0 ? stops[i].up : stops[i].down)); g[i, j] = origin + stops[i].at + o; u[i, j] = new Vector2(run * 9, j / (float)round * 5); } }
            for (int i = 0; i < n; i++) for (int j = 0; j <= round; j++) { int a = Mathf.Max(0, i - 1), b = Mathf.Min(n - 1, i + 1), c = j == 0 ? round - 1 : j - 1, d = j == round ? 1 : j + 1; var v = Vector3.Cross(g[i, d] - g[i, c], g[b, j] - g[a, j]); if (Vector3.Dot(v, g[i, j] - origin - stops[i].at) < 0) v = -v; nn[i, j] = (v * 1e4f).sqrMagnitude > 1e-9f ? (v * 1e4f).normalized : Vector3.up; }
            // Whichever way the line runs, faces look outward.
            bool flip = Vector3.Dot(Vector3.Cross(g[0, 1] - g[0, 0], g[1, 0] - g[0, 0]), nn[0, 0]) < 0; bool Low(int j) { float a = (j + 0.5f) / round; return uprightRings ? a < 0.17f || a > 0.83f : Mathf.Abs(a - 0.5f) < 0.17f; }
            foreach (var low in new[] { false, true }) { var m = low ? under : top; if (m == null) continue; if (!flip) k.Skin(m, g, nn, u, 0, n - 1, 0, round, (i, j) => Low(j) == low); else { var g2 = Rev(g); var n2 = Rev(nn); var u2 = Rev(u); k.Skin(m, g2, n2, u2, 0, n - 1, 0, round, (i, j) => Low(j) == low); } }
        }
        static T[,] Rev<T>(T[,] a) { int w = a.GetLength(0), h = a.GetLength(1); var b = new T[w, h]; for (int i = 0; i < w; i++) for (int j = 0; j < h; j++) b[w - 1 - i, j] = a[i, j]; return b; }

        // ---------- Putting it on ----------

        void Drop() { foreach (var t in new[] { head, crown }) if (t != null) Destroy(t.gameObject); if (tail.Count > 0 && tail[0] != null) Destroy(tail[0].gameObject); tail.Clear(); head = jaw = eyes = crown = null; }

        void Bind()
        {
            Drop(); bound = who.Body; if (bound == null) return; headBone = hips = null; foreach (var t in bound.GetComponentsInChildren<Transform>()) { if (t.name == "Hips") hips = t; else if (t.name == "Head") headBone = t; } if (headBone == null || hips == null) return;
            foreach (var r in bound.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials; bool any = false;
                for (int i = 0; i < mats.Length; i++) { if (mats[i] == null || !mats[i].name.StartsWith("Real skin_")) continue; if (!skins.TryGetValue((mats[i], hue), out var g) || g == null) { g = new Material(mats[i]) { name = mats[i].name }; g.SetColor("_BaseColor", mats[i].GetColor("_BaseColor") * Color.Lerp(Shapes.Hex(Back[hue]), Color.white, 0.12f)); skins[(mats[i], hue)] = g; } mats[i] = g; any = true; }
                if (any) r.sharedMaterials = mats;
            }
            var hide = Hide(Back[hue]); var pale = Hide(Throat[hue]); var crest = Shapes.Mat(Shapes.Hex(Crest[hue]), 0.4f); var dark = Shapes.Mat(Shapes.Hex("#1A1712"), 0.6f); var iris = Shapes.Mat(Shapes.Hex(hue % 2 == 0 ? "#F0B02E" : "#E8D23A"), 0.93f); Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
            Transform Piece(string name, Kit k, Transform under) { var g = k.Build(under, name, true).transform; g.localPosition = Vector3.zero; g.localRotation = Quaternion.identity; return g; }
            head = new GameObject("Lizard head").transform; head.SetParent(transform, false);
            // The neck, wide where it meets the shoulders, then the skull and a long snout; the lower jaw is its own piece.
            var h = new Kit(); Loft(h, hide, pale, Vector3.zero, new[] { (V(0, -0.15f, -0.015f), 0.105f, 0.088f, 0.08f), (V(0, -0.10f, -0.01f), 0.088f, 0.082f, 0.076f), (V(0, -0.04f, 0), 0.078f, 0.08f, 0.072f), (V(0, 0.03f, 0.004f), 0.077f, 0.082f, 0.066f), (V(0, 0.08f, 0.006f), 0.07f, 0.07f, 0.06f) }, 18, false);
            Loft(h, hide, hide, V(0, 0.115f, 0), new[] { (V(0, 0.005f, -0.115f), 0.012f, 0.012f, 0.012f), (V(0, 0.006f, -0.10f), 0.05f, 0.045f, 0.045f), (V(0, 0.008f, -0.065f), 0.079f, 0.072f, 0.06f), (V(0, 0.01f, -0.015f), 0.09f, 0.085f, 0.055f), (V(0, 0.008f, 0.035f), 0.086f, 0.083f, 0.04f), (V(0, 0.0f, 0.08f), 0.073f, 0.066f, 0.028f), (V(0, -0.006f, 0.13f), 0.06f, 0.044f, 0.02f), (V(0, -0.01f, 0.18f), 0.051f, 0.034f, 0.016f), (V(0, -0.013f, 0.215f), 0.04f, 0.026f, 0.013f), (V(0, -0.016f, 0.235f), 0.02f, 0.014f, 0.008f), (V(0, -0.017f, 0.24f), 0.003f, 0.003f, 0.003f) });
            foreach (int s in new[] { -1, 1 })
            {
                h.Dome(dark, V(s * 0.02f, 0.123f, 0.214f), 0.006f, 0.005f, 8, 2); h.Tube(dark, V(s * 0.084f, 0.118f, -0.04f), V(s * 0.0885f, 0.118f, -0.042f), 0.013f, 12);
                Loft(h, hide, hide, V(s * 0.062f, 0.182f, 0), new[] { (V(0, -0.012f, -0.03f), 0.004f, 0.004f, 0.004f), (V(0, 0, 0f), 0.022f, 0.014f, 0.016f), (V(s * 0.004f, 0.003f, 0.04f), 0.026f, 0.014f, 0.012f), (V(0, -0.006f, 0.078f), 0.012f, 0.008f, 0.012f), (V(-s * 0.006f, -0.02f, 0.1f), 0.003f, 0.003f, 0.003f) }, 10);
                for (int i = 0; i < 6; i++) h.Dome(pale, V(s * (0.074f - i * 0.0065f), 0.099f - i * 0.0015f, 0.075f + i * 0.024f), 0.008f, 0.006f, 6, 2);
            }
            for (int i = 0; i < 9; i++) { float t = i / 8f; var foot = t < 0.6f ? V(0, Mathf.Lerp(0.2f, 0.105f, t / 0.6f * t / 0.6f), Mathf.Lerp(0.0f, -0.112f, t / 0.6f)) : V(0, Mathf.Lerp(0.105f, -0.1f, (t - 0.6f) / 0.4f), Mathf.Lerp(-0.105f, -0.088f, (t - 0.6f) / 0.4f)); var o = (foot - V(0, 0.1f, 0.0f)).normalized; if (t >= 0.6f) o = V(0, 0.25f, -1).normalized; float len = 0.055f * (1 - Mathf.Abs(t - 0.35f)); foreach (int s in new[] { -1, 1 }) { var along = Vector3.Cross(Vector3.right, o) * 0.02f; Vector3 a = foot - along - o * 0.012f, b = foot + along - o * 0.012f, c = foot + o * len + V(0, 0, -0.015f); if (s > 0) h.Tri(crest, a + V(0.004f, 0, 0), c, b + V(0.004f, 0, 0), Vector2.zero, Vector2.up, Vector2.one); else h.Tri(crest, b - V(0.004f, 0, 0), c, a - V(0.004f, 0, 0), Vector2.zero, Vector2.up, Vector2.one); } }
            Piece("Skull", h, head);
            var j = new Kit(); Loft(j, pale, pale, Vector3.zero, new[] { (V(0, 0, 0.0f), 0.062f, 0.012f, 0.032f), (V(0, 0, 0.05f), 0.066f, 0.010f, 0.032f), (V(0, 0.001f, 0.10f), 0.055f, 0.009f, 0.025f), (V(0, 0.002f, 0.15f), 0.047f, 0.008f, 0.019f), (V(0, 0.003f, 0.19f), 0.036f, 0.007f, 0.013f), (V(0, 0.004f, 0.208f), 0.004f, 0.004f, 0.004f) }); j.Box(Shapes.Mat(Shapes.Hex("#B0424A"), 0.6f), V(0, 0.011f, 0.1f), V(0.045f, 0.005f, 0.14f), 0, 1, true, true); foreach (int s in new[] { -1, 1 }) j.Tube(Shapes.Mat(Shapes.Hex("#C8525A"), 0.6f), V(0, 0.013f, 0.165f), V(s * 0.012f, 0.013f, 0.198f), 0.005f, 5, true, 0.0015f);
            jaw = new GameObject("Jaw").transform; jaw.SetParent(head, false); jaw.localPosition = V(0, 0.084f, 0.01f); Piece("Lower jaw", j, jaw);
            var e = new Kit(); foreach (int s in new[] { -1, 1 }) { var c = V(s * 0.0665f, 0, 0); var o = V(s * 0.86f, 0.12f, 0.5f).normalized; var g = new Vector3[13, 7]; for (int a = 0; a < 13; a++) for (int b = 0; b < 7; b++) { float u = a * Mathf.PI / 6, v = (b / 6f - 0.5f) * Mathf.PI; g[a, b] = c + V(Mathf.Cos(u) * Mathf.Cos(v), Mathf.Sin(v), Mathf.Sin(u) * Mathf.Cos(v)) * 0.0215f; } e.Sheet(g, (_, __) => iris); var side = Vector3.Cross(Vector3.up, o).normalized; Vector3 On(float x, float y) => c + (o + side * x + Vector3.up * y).normalized * 0.0222f; e.Quad(dark, On(0, -0.75f), On(-0.2f, 0), On(0, 0.75f), On(0.2f, 0), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); e.Quad(dark, On(0.2f, 0), On(0, 0.75f), On(-0.2f, 0), On(0, -0.75f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
            eyes = new GameObject("Eyes").transform; eyes.SetParent(head, false); eyes.localPosition = V(0, 0.158f, 0.038f); Piece("Eyeballs", e, eyes);
            // The tail comes out over the belt in seven pieces, each hung on the one before.
            Transform on = transform; float r0 = 0.085f; for (int i = 0; i < 7; i++) { var t = new GameObject("Tail").transform; t.SetParent(on, false); float r1 = r0 - 0.0115f, len = 0.155f; if (i > 0) t.localPosition = V(0, 0, -len); var q = new Kit(); Loft(q, hide, pale, Vector3.zero, new[] { (V(0, 0, 0.012f), r0, r0, r0 * 0.9f), (V(0, 0, -len * 0.5f), (r0 + r1) / 2, (r0 + r1) / 2, (r0 + r1) * 0.45f), (V(0, 0, -len), r1, r1, r1 * 0.9f), (V(0, 0, -len - (i == 6 ? 0.05f : 0.008f)), i == 6 ? 0.002f : r1 * 0.9f, i == 6 ? 0.002f : r1 * 0.9f, i == 6 ? 0.002f : r1 * 0.8f) }, 12); for (int p = 0; p < 2; p++) { float z = -len * (0.25f + p * 0.5f), rr = Mathf.Lerp(r0, r1, 0.25f + p * 0.5f); foreach (int s in new[] { -1, 1 }) { Vector3 a = V(s * 0.003f, rr - 0.008f, z + 0.022f), b = V(s * 0.003f, rr - 0.008f, z - 0.026f), c = V(0, rr + 0.034f * (1 - i * 0.1f), z - 0.02f); if (s > 0) q.Tri(crest, a, b, c, Vector2.zero, Vector2.up, Vector2.one); else q.Tri(crest, b, a, c, Vector2.zero, Vector2.up, Vector2.one); } } Piece("Tail piece", q, t); tail.Add(t); on = t; r0 = r1; }
            turn = Quaternion.Inverse(headBone.rotation) * transform.rotation; last = transform.position; sat = hips.position.y - transform.position.y < 0.6f * size && transform.position.y > 0.2f; Settle(0);
        }

        /// A crown to go on it: points, stones and all.
        public void Crown(bool on)
        {
            if (crown != null) Destroy(crown.gameObject); crown = null; if (!on || head == null) return;
            var k = new Kit(); CrownShape(k, Vector3.zero); crown = k.Build(head, "Crown", true).transform; crown.localPosition = new Vector3(0, 0.185f, -0.03f); crown.localRotation = Quaternion.Euler(-8, 0, 3); crown.localScale = Vector3.one * 0.74f;
        }

        /// The crown from the Lost and Found, standing on foot.
        public static void CrownShape(Kit k, Vector3 foot)
        {
            var gold = Shapes.Mat(Shapes.Hex("#D9A93A"), 0.88f); Vector3 V(float x, float y, float z) => new Vector3(x, y, z); k.Ring(gold, foot, 0.11f, 0.06f, 28); k.Ring(gold, foot, 0.104f, 0.06f, 28, 0, 360, true); foreach (var y in new[] { 0.0f, 0.052f }) k.Ring(gold, foot + Vector3.up * y, 0.114f, 0.01f, 28);
            for (int i = 0; i < 7; i++) { var turn = Quaternion.Euler(0, i * 51.4f, 0); var d = turn * V(0, 0, 0.11f); Vector3 a = foot + Vector3.up * 0.06f + Quaternion.Euler(0, 20, 0) * d, b = foot + Vector3.up * 0.06f + Quaternion.Euler(0, -20, 0) * d, c = foot + Vector3.up * 0.15f + d * 1.12f; k.Tri(gold, a, b, c, Vector2.zero, Vector2.right, Vector2.up); k.Tri(gold, b, a, c, Vector2.zero, Vector2.right, Vector2.up); k.Dome(Shapes.Glow(Shapes.Hex(i % 2 == 0 ? "#E2452F" : "#5FB8FF")), c - Vector3.up * 0.016f, 0.011f, 0.018f, 8, 3); k.Dome(Shapes.Glow(Shapes.Hex(i % 2 == 0 ? "#3FC58A" : "#E2452F")), foot + turn * V(0, 0.03f, 0.112f) - Vector3.up * 0.008f, 0.012f, 0.016f, 8, 3); }
        }

        // ---------- Every frame ----------

        void LateUpdate()
        {
            if (who == null) { Destroy(this); return; } if (bound != who.Body || headBone == null) { bool had = crown != null; Bind(); if (had) Crown(true); } if (headBone != null && head != null) Settle(Time.deltaTime);
        }

        void Settle(float dt)
        {
            headBone.localScale = Vector3.one * 0.001f; head.SetPositionAndRotation(headBone.position, headBone.rotation * turn); float now = Time.time;
            bool says = who.LookAt != null && !who.Limp; float open = says ? Mathf.Clamp01(Mathf.PerlinNoise(now * 7, hue * 9.1f) * 1.7f - 0.45f) : 0.03f; mouth = Mathf.Lerp(mouth, open, 1 - Mathf.Exp(-dt * 20)); jaw.localRotation = Quaternion.Euler(mouth * 19, 0, 0);
            blink -= dt; if (blink < -0.13f) blink = 2.2f + Mathf.Repeat(now * 7.3f + hue, 4); eyes.localScale = new Vector3(blink < 0 ? 0.9f : 1, blink < 0 || who.Limp ? 0.08f : 1, blink < 0 ? 0.9f : 1);
            var v = dt > 0 ? (transform.position - last) / dt : Vector3.zero; last = transform.position; v.y = 0; if (v.magnitude > 8) v = Vector3.zero; sway = Mathf.Lerp(sway, Mathf.Min(1, v.magnitude), 1 - Mathf.Exp(-dt * 6)); wag += dt * (1.1f + v.magnitude * 3.2f); if (tail.Count == 0) return;
            // Standing it hangs in a curve and lifts at the tip; sitting it comes round to one side.
            tail[0].position = hips.position + transform.rotation * new Vector3(0, 0.05f, -0.075f) * size; float side = sat ? 62 : 0; tail[0].rotation = transform.rotation * Quaternion.Euler(who.Limp ? 0 : sat ? -6 : -56 + sway * 12, side + Mathf.Sin(wag) * (7 + sway * 9), 0);
            for (int i = 1; i < tail.Count; i++) tail[i].localRotation = Quaternion.Euler(who.Limp ? 0 : sat ? (i < 3 ? -5 : 3) : i < 4 ? 14 : 11, (sat ? 9 : 0) + Mathf.Sin(wag - i * 0.65f) * (5 + sway * 7 + i), 0);
        }

        void OnDestroy() => Drop();
    }

    /// What the king wears: a purple cape with gold cord, and the crown once somebody has brought it back.
    public static class KingRobe
    {
        public static void On(Avatar a, bool crowned) { Robe.On(a, true, "#4E2A72", "#2F1848", false); if (a != null && a.TryGetComponent<Scales>(out var s)) s.Crown(crowned); }
    }
}
