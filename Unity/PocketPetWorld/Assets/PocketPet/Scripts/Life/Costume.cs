using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Something worn on the head for a holiday, or a whole bed sheet with two holes in it. It follows the head bone, so it nods,
    /// turns and falls over with them.
    [DefaultExecutionOrder(90)]
    public class Costume : MonoBehaviour
    {
        public enum Kind { None, Witch, Pumpkin, Horns, Bunny, TopHat, Ghost, Santa, Elf, Party, UncleSam, Skull }
        public Kind Now { get; private set; }
        Avatar who; Transform worn, seen, head, chest; static readonly Dictionary<Kind, GameObject> made = new Dictionary<Kind, GameObject>(); static Transform shelf;

        public static Costume On(Avatar a, Kind kind)
        {
            if (a == null) return null; if (!a.TryGetComponent<Costume>(out var c)) { if (kind == Kind.None) return null; c = a.gameObject.AddComponent<Costume>(); c.who = a; }
            if (c.Now == kind && (kind == Kind.None || c.worn != null)) return c; if (c.worn != null) Destroy(c.worn.gameObject); c.worn = null; c.Now = kind; if (kind == Kind.None) return c;
            c.worn = Instantiate(Template(kind), a.transform).transform; c.worn.name = kind.ToString(); c.worn.gameObject.SetActive(true); c.LateUpdate(); return c;
        }

        void LateUpdate()
        {
            if (worn == null || who == null || who.Body == null) return;
            if (seen != who.Body || head == null) { seen = who.Body; head = chest = null; foreach (var t in who.Body.GetComponentsInChildren<Transform>()) if (t.name == "Head") head = t; else if (t.name == "Torso") chest = t; if (head == null) return; }
            if (Now == Kind.Ghost) { worn.localPosition = Vector3.zero; worn.localRotation = Quaternion.identity; float up = transform.InverseTransformPoint(head.position).y; worn.localScale = new Vector3(1, Mathf.Max(0.3f, (up + 0.09f * (head.localScale.y)) / 1.62f), 1); return; }
            float big = transform.lossyScale.y * head.localScale.y; var axis = chest != null ? (head.position - chest.position).normalized : transform.up; var fwd = Vector3.ProjectOnPlane(Facing(), axis).normalized;
            var look = Quaternion.LookRotation(fwd.sqrMagnitude < 0.1f ? transform.forward : fwd, axis); worn.SetPositionAndRotation(head.position + axis * 0.09f * big + look * new Vector3(0, 0, 0.012f * big), look); worn.localScale = Vector3.one * head.localScale.y;
        }

        /// Where the face points: whichever of the bone's own axes ran forward when they stood straight.
        Vector3 Facing()
        {
            var f = transform.forward; Vector3 best = f; float most = 0.75f; foreach (var v in new[] { head.forward, head.up, head.right, -head.forward, -head.up, -head.right }) { float d = Vector3.Dot(v, f); if (d > most) { most = d; best = v; } } return best;
        }

        /// Lays the sheet down with its good side out (or in, for a lining), whichever way its rows happen to run.
        internal static void Skin(Kit k, Vector3[,] g, System.Func<int, int, Material> pick, bool inner = false)
        {
            int w = g.GetLength(0), h = g.GetLength(1); var mid = Vector3.zero; foreach (var p in g) mid += p; mid /= w * h; float sum = 0;
            for (int i = 0; i + 1 < w; i++) for (int j = 0; j + 1 < h; j++) sum += Vector3.Dot(Vector3.Cross(g[i, j + 1] - g[i, j], g[i + 1, j + 1] - g[i, j]), g[i, j] - mid);
            if (sum < 0 != inner) { var r = new Vector3[w, h]; for (int i = 0; i < w; i++) for (int j = 0; j < h; j++) r[i, j] = g[w - 1 - i, j]; k.Sheet(r, (i, j) => pick(w - 2 - i, j)); } else k.Sheet(g, pick);
        }

        static GameObject Template(Kind kind)
        {
            if (made.TryGetValue(kind, out var t) && t != null) return t; if (shelf == null) { shelf = new GameObject("Costumes").transform; shelf.gameObject.SetActive(false); }
            Material M(string hex, float shine = 0.25f) => Shapes.Mat(Shapes.Hex(hex), shine); var k = new Kit { Chart = true };
            // Rings of a shape turned on a lathe, a little deeper than it is wide, like a head.
            void Turned(Material m, bool inner, params (float y, float r, float z)[] ring)
            {
                const int N = 26; var g = new Vector3[ring.Length, N + 1]; for (int i = 0; i < ring.Length; i++) for (int j = 0; j <= N; j++) { float a = j * Mathf.PI * 2 / N; g[i, j] = new Vector3(Mathf.Cos(a) * ring[i].r * 0.90f, ring[i].y, Mathf.Sin(a) * ring[i].r * 1.06f + ring[i].z); } Skin(k, g, (x, y) => m, inner);
            }
            void Ball(Material m, Vector3 c, float r, float flat = 1) { var g = new Vector3[9, 13]; for (int i = 0; i <= 8; i++) for (int j = 0; j <= 12; j++) { float a = (i / 8f - 0.5f) * Mathf.PI, o = j * Mathf.PI / 6; g[i, j] = c + new Vector3(Mathf.Cos(o) * Mathf.Cos(a) * r, Mathf.Sin(a) * r * flat, Mathf.Sin(o) * Mathf.Cos(a) * r); } Skin(k, g, (x, y) => m); }
            void Soft(string cloth, string band, bool jingle)
            {
                // A knitted cap that folds over and hangs by one ear.
                var c = M(cloth, 0.12f); var w = M(band, 0.08f); const int N = 22; var path = new[] { new Vector3(0, 0.045f, -0.012f), new Vector3(0, 0.10f, -0.014f), new Vector3(0.005f, 0.155f, -0.026f), new Vector3(0.035f, 0.195f, -0.045f), new Vector3(0.085f, 0.195f, -0.065f), new Vector3(0.130f, 0.150f, -0.075f), new Vector3(0.150f, 0.085f, -0.075f) }; var rad = new[] { 0.118f, 0.112f, 0.086f, 0.060f, 0.042f, 0.026f, 0.010f }; var g = new Vector3[path.Length, N + 1];
                for (int i = 0; i < path.Length; i++) { var d = (path[Mathf.Min(i + 1, path.Length - 1)] - path[Mathf.Max(i - 1, 0)]).normalized; var q = Quaternion.FromToRotation(Vector3.up, d); for (int j = 0; j <= N; j++) { float a = j * Mathf.PI * 2 / N; g[i, j] = path[i] + q * new Vector3(Mathf.Cos(a) * rad[i] * 0.92f, 0, Mathf.Sin(a) * rad[i] * 1.06f); } } Skin(k, g, (x, y) => c);
                for (int j = 0; j < N; j++) { float a = j * Mathf.PI * 2 / N; Ball(w, new Vector3(Mathf.Cos(a) * 0.111f, 0.047f + (j % 2) * 0.006f, Mathf.Sin(a) * 0.128f - 0.012f), 0.021f); } Ball(jingle ? M("#E5B93C", 0.8f) : w, new Vector3(0.152f, 0.068f, -0.075f), jingle ? 0.018f : 0.030f);
            }
            switch (kind)
            {
                case Kind.Witch:
                    var felt = M("#1C1A22", 0.12f); Turned(felt, false, (0.052f, 0.255f, 0), (0.066f, 0.20f, 0), (0.072f, 0.118f, 0), (0.115f, 0.104f, -0.002f), (0.19f, 0.075f, -0.010f), (0.27f, 0.046f, -0.030f), (0.335f, 0.022f, -0.065f), (0.372f, 0.002f, -0.105f)); Turned(felt, true, (0.072f, 0.105f, 0), (0.064f, 0.20f, 0), (0.050f, 0.253f, 0)); Turned(M("#6B3FA0", 0.3f), false, (0.074f, 0.121f, 0), (0.108f, 0.110f, 0)); k.Box(M("#D9B03A", 0.8f), new Vector3(0, 0.091f, 0.126f), new Vector3(0.04f, 0.032f, 0.008f)); break;
                case Kind.Pumpkin:
                {
                    // Hollow, ribbed, lit from the inside, and it's the whole head.
                    var rind = M("#D9681C", 0.45f); var lit = Shapes.Glow(Shapes.Hex("#FFC046")); const int N = 40, U = 14; var g = new Vector3[U + 1, N + 1];
                    for (int i = 0; i <= U; i++) for (int j = 0; j <= N; j++) { float a = (i / (float)U - 0.5f) * Mathf.PI * 0.96f, o = j * Mathf.PI * 2 / N, rib = 1 - 0.055f * Mathf.Pow(Mathf.Abs(Mathf.Cos(o * 5)), 6); g[i, j] = new Vector3(Mathf.Sin(o) * Mathf.Pow(Mathf.Cos(a), 0.72f) * 0.185f * rib, Mathf.Sin(a) * 0.158f + 0.012f, Mathf.Cos(o) * Mathf.Pow(Mathf.Cos(a), 0.72f) * 0.185f * rib); }
                    bool Hole(int i, int j) { int x = j > N / 2 ? N - j - 1 : j; return i == 8 && x >= 1 && x <= 4 || i == 9 && x >= 2 && x <= 3 || i == 7 && x == 0 || (i == 4 || i == 5) && x <= 5 && !(i == 5 && (x == 1 || x == 4)) && !(i == 4 && x == 5); } Skin(k, g, (i, j) => Hole(i, j) ? lit : rind);
                    k.Tube(M("#5E6B2E", 0.2f), new Vector3(0, 0.155f, 0), new Vector3(0.012f, 0.215f, -0.012f), 0.022f, 7, true, 0.015f); break;
                }
                case Kind.Skull:
                {
                    var bone = M("#E9E3D2", 0.35f); var dark = M("#14110F", 0.1f); Ball(bone, new Vector3(0, 0.03f, -0.006f), 0.118f, 1.04f); k.Box(bone, new Vector3(0, -0.075f, 0.062f), new Vector3(0.105f, 0.085f, 0.085f)); foreach (int s in new[] { -1, 1 }) { Ball(dark, new Vector3(s * 0.042f, 0.012f, 0.098f), 0.027f); k.Box(dark, new Vector3(s * 0.009f, -0.028f, 0.108f), new Vector3(0.010f, 0.026f, 0.012f)); } for (int i = -3; i <= 3; i++) k.Box(dark, new Vector3(i * 0.0135f, -0.076f, 0.1055f), new Vector3(0.0022f, 0.040f, 0.002f)); k.Box(dark, new Vector3(0, -0.076f, 0.1055f), new Vector3(0.092f, 0.003f, 0.002f)); break;
                }
                case Kind.Horns:
                    var red = M("#C81E1E", 0.75f); foreach (int s in new[] { -1, 1 }) { var p = new Vector3(s * 0.050f, 0.105f, 0.03f); for (int i = 0; i < 6; i++) { var q = p + new Vector3(s * (0.013f - i * 0.004f), 0.017f, 0.004f); k.Tube(red, p, q, 0.017f - i * 0.0027f, 10, true, 0.0143f - i * 0.0027f); p = q; } } for (int i = 0; i < 14; i++) { float a = Mathf.PI * i / 14, b = Mathf.PI * (i + 1) / 14; k.Tube(M("#1B1B1E", 0.6f), new Vector3(Mathf.Cos(a) * 0.092f, Mathf.Sin(a) * 0.115f, 0.025f), new Vector3(Mathf.Cos(b) * 0.092f, Mathf.Sin(b) * 0.115f, 0.025f), 0.005f, 6); } break;
                case Kind.Bunny:
                    foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 9; i++) { float a = i / 9f, b = (i + 1) / 9f; float R(float v) => 0.006f + 0.030f * Mathf.Sin(Mathf.Pow(v, 0.8f) * Mathf.PI); var p = new Vector3(s * (0.040f + a * 0.035f), 0.105f + a * 0.22f, 0.01f - a * a * 0.04f); var q = new Vector3(s * (0.040f + b * 0.035f), 0.105f + b * 0.22f, 0.01f - b * b * 0.04f); k.Tube(M("#F5F2EE", 0.1f), p, q, R(a), 12, true, R(b)); k.Tube(M("#F0A9BC", 0.1f), p + Vector3.forward * (R(a) * 0.55f), q + Vector3.forward * (R(b) * 0.55f), R(a) * 0.55f, 8, true, R(b) * 0.55f); } for (int i = 0; i < 14; i++) { float a = Mathf.PI * i / 14, b = Mathf.PI * (i + 1) / 14; k.Tube(M("#F5F2EE", 0.2f), new Vector3(Mathf.Cos(a) * 0.092f, Mathf.Sin(a) * 0.115f, 0.01f), new Vector3(Mathf.Cos(b) * 0.092f, Mathf.Sin(b) * 0.115f, 0.01f), 0.006f, 6); } break;
                case Kind.TopHat: Hat("#16161A", "#7A1622", 0.20f); break;
                case Kind.UncleSam: Hat("#F3F1EA", "#1F3B8C", 0.22f); for (int i = 0; i < 9; i++) { float a = (i + 0.5f) * Mathf.PI * 2 / 9; var q = Quaternion.Euler(0, 90 - a * Mathf.Rad2Deg, 0); k.Box(M("#B8202C", 0.3f), new Vector3(Mathf.Cos(a) * 0.1005f, 0.205f, Mathf.Sin(a) * 0.1185f), new Vector3(0.036f, 0.155f, 0.004f), q, Vector2.one * 0.5f, true, true); k.Box(M("#FFFFFF", 0.3f), new Vector3(Mathf.Cos(a) * 0.108f, 0.098f, Mathf.Sin(a) * 0.127f), new Vector3(0.017f, 0.017f, 0.004f), q * Quaternion.Euler(0, 0, 45), Vector2.one * 0.5f, true, true); } break;
                case Kind.Ghost:
                {
                    // A sheet over the whole of them, in folds down to the shins.
                    var linen = M("#F1EFE8", 0.08f); const int N = 48, U = 16; var g = new Vector3[U + 1, N + 1];
                    for (int i = 0; i <= U; i++) for (int j = 0; j <= N; j++) { float v = i / (float)U, o = j * Mathf.PI * 2 / N, y = Mathf.Lerp(1.755f, 0.30f, v), up = 1.755f - y, r = up < 0.24f ? 0.150f * Mathf.Sqrt(Mathf.Clamp01(1 - Mathf.Pow(1 - up / 0.13f, 2) * (up < 0.13f ? 1 : 0))) : Mathf.Lerp(0.158f, 0.36f, Mathf.Pow(Mathf.InverseLerp(0.24f, 0.62f, up), 0.6f)) + Mathf.Max(0, up - 0.62f) * 0.06f, fold = Mathf.Sin(o * 9 + v * 1.7f) * 0.028f * Mathf.InverseLerp(0.4f, 1.3f, up); g[i, j] = new Vector3(Mathf.Sin(o) * (r + fold) * 0.98f, y + Mathf.Sin(o * 9) * 0.02f * v, Mathf.Cos(o) * (r * 0.98f + fold) + 0.018f * (1 - v)); } Skin(k, g, (x, y) => linen);
                    foreach (int s in new[] { -1, 1 }) Ball(M("#0E0E12", 0.1f), new Vector3(s * 0.046f, 1.628f, 0.158f), 0.023f, 1.35f); break;
                }
                case Kind.Santa: Soft("#B81D24", "#F6F3EC", false); break;
                case Kind.Elf: Soft("#2F7A3D", "#C22A2F", true); break;
                case Kind.Party: { string[] c = { "#E8476A", "#F2C230", "#2F9BD6", "#58B368" }; for (int i = 0; i < 7; i++) { float a = i / 7f, b = (i + 1) / 7f; k.Tube(M(c[i % 4], 0.7f), new Vector3(0, 0.098f + a * 0.17f, 0), new Vector3(0, 0.098f + b * 0.17f, 0), 0.066f * (1 - a) + 0.002f, 20, false, 0.066f * (1 - b) + 0.002f); } for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6; k.Tube(M("#F2D24A", 0.8f), new Vector3(0, 0.262f, 0), new Vector3(Mathf.Cos(a) * 0.026f, 0.285f + (i % 3) * 0.009f, Mathf.Sin(a) * 0.026f), 0.0022f, 4); } break; }
            }
            void Hat(string body, string band, float tall) { var b = M(body, 0.4f); Turned(b, false, (0.046f, 0.178f, 0), (0.054f, 0.182f, 0), (0.058f, 0.112f, 0), (0.075f, 0.108f, 0), (0.075f + tall * 0.9f, 0.112f, 0), (0.08f + tall, 0.110f, 0), (0.082f + tall, 0.001f, 0)); Turned(b, true, (0.058f, 0.104f, 0), (0.050f, 0.112f, 0), (0.044f, 0.178f, 0)); Turned(M(band, 0.5f), false, (0.074f, 0.1115f, 0), (0.122f, 0.1115f, 0)); }
            t = k.Build(shelf, kind.ToString(), true); made[kind] = t; return t;
        }
    }
}
