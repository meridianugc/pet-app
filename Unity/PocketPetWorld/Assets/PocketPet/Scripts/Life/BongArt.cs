using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The bong and what goes with it, on a little round table beside the couch: a glass beaker with water in it, a slide
    /// with a bowl, a jar of ground flower, a lighter. Everything is turned on a lathe out of a few points, at real size.
    public static class BongArt
    {
        public const float Tall = 0.36f, JarTall = 0.075f, TableTall = 0.5f;
        /// In the bong's own space: the middle of the bowl's rim.
        public static readonly Vector3 Bowl = new Vector3(0, 0.150f, 0.126f);

        public class Set
        {
            public Transform Table, Bong, Jar, Lighter, Flame, Flower;
            public Vector3 BongAt, JarAt, LighterAt;        // on the table, in the table's space
            public Material Haze, Ember, Hot; public GameObject HazeShape, Coal;
            public readonly List<Transform> Bubbles = new List<Transform>(), Crumbs = new List<Transform>();
            public Light Glow;

            public void Home()
            {
                if (Bong == null) return;
                Put(Bong, BongAt); Put(Jar, JarAt); Put(Lighter, LighterAt); Flame.gameObject.SetActive(false); Glow.enabled = false; Smoke(0); Burn(0); Char(0); Pack(0);
                foreach (var b in Bubbles) b.gameObject.SetActive(false); foreach (var c in Crumbs) c.gameObject.SetActive(false);
            }
            void Put(Transform t, Vector3 at) => t.SetPositionAndRotation(Table.TransformPoint(at), Table.rotation);
            /// How thick the smoke in the tube is.
            public void Smoke(float k) { HazeShape.SetActive(k > 0.01f); Shapes.SetColor(Haze, new Color(0.93f, 0.94f, 0.92f, 0.86f * k)); }
            /// The flower glowing: 0 is green, 1 is red hot.
            public void Burn(float k) { Coal.SetActive(k > 0.03f); Shapes.SetColor(Hot, Color.Lerp(new Color(0.16f, 0.03f, 0.01f), new Color(2.4f, 0.75f, 0.14f), k)); }
            /// From fresh green to ash.
            public void Char(float k) => Shapes.SetColor(Ember, Color.Lerp(Shapes.Hex("#5C7F35"), Shapes.Hex("#4A4744"), k));
            public void Pack(float k) { Flower.gameObject.SetActive(k > 0.02f); Flower.localScale = new Vector3(1, Mathf.Max(0.05f, k), 1); }
        }

        /// A shape turned on a lathe: points are (radius, height), from the bottom up.
        public static Mesh Lathe(int around, params Vector2[] line)
        {
            var at = new List<Vector3>(); var tri = new List<int>();
            foreach (var p in line) for (int i = 0; i < around; i++) { float a = i * Mathf.PI * 2 / around; at.Add(new Vector3(Mathf.Cos(a) * p.x, p.y, Mathf.Sin(a) * p.x)); }
            for (int r = 0; r + 1 < line.Length; r++) for (int i = 0; i < around; i++)
            {
                int a = r * around + i, b = r * around + (i + 1) % around, c = a + around, d = b + around;
                tri.Add(a); tri.Add(c); tri.Add(b); tri.Add(b); tri.Add(c); tri.Add(d);
            }
            var m = new Mesh { name = "Turned" }; m.SetVertices(at); m.SetTriangles(tri, 0); m.RecalculateNormals(); m.RecalculateBounds(); return m;
        }

        static readonly Dictionary<string, Mesh> shapes = new Dictionary<string, Mesh>();
        internal static GameObject Turned(Transform parent, string name, Material m, int around, params Vector2[] line)
        {
            if (!shapes.TryGetValue(name, out var mesh) || mesh == null) shapes[name] = mesh = Lathe(around, line);
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = m; return go;
        }
        static Vector2 P(float r, float y) => new Vector2(r, y);

        internal static Material Clear(string name, Color tint, int order)
        {
            var from = Resources.Load<Material>("PocketPet/Pane") ?? Resources.Load<Material>("PocketPet/Water");
            var m = from != null ? new Material(from) : new Material(Shapes.Mat(tint, 0.95f)); m.name = name; Shapes.SetColor(m, tint); if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.96f);
            m.renderQueue = order; return m;
        }

        static Material glass, water, teal, jarGlass;

        static void NoShadow(GameObject go) { foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }

        public static Set Make(Transform parent, Vector3 floor, float yaw)
        {
            var s = new Set(); var root = new GameObject("Bong table").transform; root.SetPositionAndRotation(floor, Quaternion.Euler(0, yaw, 0)); if (parent != null) root.SetParent(parent, true); s.Table = root;
            if (glass == null)
            {
                glass = Clear("Bong glass", new Color(0.50f, 0.86f, 0.80f, 0.26f), 3040); water = Clear("Bong water", new Color(0.55f, 0.78f, 0.82f, 0.42f), 3010);
                jarGlass = Clear("Jar glass", new Color(0.88f, 0.94f, 0.95f, 0.18f), 3040); teal = Clear("Blown glass", new Color(0.06f, 0.50f, 0.47f, 0.93f), 3045);
            }
            Material wood = Shapes.Mat(Shapes.Hex("#6E4A30"), 0.45f), dark = Shapes.Mat(Shapes.Hex("#2A2522"), 0.5f), steel = Shapes.Mat(Shapes.Hex("#C9CCD2"), 0.85f), green = Shapes.Mat(Shapes.Hex("#5C7F35"), 0.1f), lime = Shapes.Mat(Shapes.Hex("#8AA94E"), 0.1f), rust = Shapes.Mat(Shapes.Hex("#B9692C"), 0.1f), cork = Shapes.Mat(Shapes.Hex("#C49A6A"), 0.1f);

            // The table: a turned top with an eased edge, a slim stem and a foot.
            float h = TableTall; Turned(root, "Table top", wood, 40, P(0, h - 0.024f), P(0.172f, h - 0.024f), P(0.19f, h - 0.018f), P(0.193f, h - 0.011f), P(0.19f, h - 0.004f), P(0.184f, h), P(0, h));
            Turned(root, "Table stem", dark, 20, P(0.15f, 0), P(0.152f, 0.008f), P(0.12f, 0.016f), P(0.026f, 0.034f), P(0.016f, 0.07f), P(0.015f, h - 0.07f), P(0.03f, h - 0.03f), P(0.05f, h - 0.024f));
            Turned(root, "Coaster", cork, 28, P(0, 0), P(0.071f, 0), P(0.072f, 0.002f), P(0.071f, 0.005f), P(0, 0.005f)).transform.localPosition = new Vector3(0, h, 0.045f);
            // A small steel grinder and the jar's cork, left lying there.
            var grinder = Turned(root, "Grinder", steel, 26, P(0, 0), P(0.026f, 0), P(0.027f, 0.002f), P(0.027f, 0.012f), P(0.0255f, 0.0135f), P(0.027f, 0.015f), P(0.027f, 0.028f), P(0.025f, 0.031f), P(0, 0.031f)).transform; grinder.localPosition = new Vector3(0.125f, h, -0.02f);
            var lid = Turned(root, "Jar cork", cork, 18, P(0, 0), P(0.023f, 0), P(0.025f, 0.004f), P(0.026f, 0.018f), P(0, 0.019f)).transform; lid.localPosition = new Vector3(-0.085f, h, -0.080f);

            // ---------- The bong ----------
            var b = s.Bong = new GameObject("Bong").transform; b.SetParent(root, false); s.BongAt = new Vector3(0, h + 0.005f, 0.045f);
            Turned(b, "Bong water", water, 32, P(0, 0.008f), P(0.054f, 0.008f), P(0.0575f, 0.014f), P(0.0555f, 0.034f), P(0.050f, 0.056f), P(0, 0.056f));
            s.Haze = Clear("Bong smoke", Color.white, 3020); if (s.Haze.HasProperty("_Smoothness")) s.Haze.SetFloat("_Smoothness", 0.05f);
            s.HazeShape = Turned(b, "Bong smoke", s.Haze, 24, P(0, 0.057f), P(0.049f, 0.058f), P(0.041f, 0.090f), P(0.030f, 0.118f), P(0.0215f, 0.145f), P(0.0205f, 0.18f), P(0.0205f, 0.335f), P(0, 0.345f));
            Turned(b, "Bong tube", glass, 40, P(0, 0), P(0.056f, 0), P(0.061f, 0.003f), P(0.0625f, 0.009f), P(0.0605f, 0.030f), P(0.054f, 0.060f), P(0.045f, 0.090f), P(0.034f, 0.118f), P(0.0262f, 0.140f), P(0.0240f, 0.160f), P(0.0240f, 0.325f), P(0.0255f, 0.340f), P(0.0290f, 0.352f));
            Turned(b, "Bong lip", teal, 32, P(0.0285f, 0.346f), P(0.0325f, 0.349f), P(0.0335f, 0.354f), P(0.0315f, Tall), P(0.0265f, Tall), P(0.0245f, 0.354f), P(0.0245f, 0.344f));
            Turned(b, "Bong ring", teal, 32, P(0.0240f, 0.154f), P(0.0295f, 0.157f), P(0.0310f, 0.162f), P(0.0295f, 0.167f), P(0.0240f, 0.170f));
            Turned(b, "Bong foot", teal, 32, P(0.050f, -0.001f), P(0.0615f, -0.001f), P(0.0655f, 0.004f), P(0.0650f, 0.010f), P(0.0620f, 0.014f));
            // Ice notches, three dimples up the neck.
            for (int i = 0; i < 3; i++) { float a = i * 120 * Mathf.Deg2Rad; var d = Shapes.Ball(b, new Vector3(Mathf.Cos(a) * 0.0185f, 0.205f, Mathf.Sin(a) * 0.0185f), 0.014f, glass, "Ice notch"); NoShadow(d); }
            // The stem goes in through the beaker's side and down into the water; the bowl sits in its end.
            Vector3 low = new Vector3(0, 0.028f, 0.012f), high = new Vector3(0, 0.122f, 0.112f); var along = (high - low).normalized; float len = (high - low).magnitude;
            var stem = Turned(b, "Bong stem", glass, 18, P(0.0065f, 0), P(0.0075f, 0.002f), P(0.0075f, len - 0.018f), P(0.0105f, len - 0.012f), P(0.0110f, len)).transform; stem.localPosition = low; stem.localRotation = Quaternion.FromToRotation(Vector3.up, along);
            var joint = Turned(b, "Bong joint", teal, 20, P(0.0070f, 0), P(0.0125f, 0.002f), P(0.0135f, 0.008f), P(0.0125f, 0.014f), P(0.0070f, 0.016f)).transform; joint.localPosition = low + along * 0.073f; joint.localRotation = stem.localRotation;
            var bowl = new GameObject("Bowl").transform; bowl.SetParent(b, false); bowl.localPosition = high; bowl.localRotation = Quaternion.FromToRotation(Vector3.up, Vector3.Slerp(along, Vector3.up, 0.72f));
            Turned(bowl, "Bowl glass", teal, 26, P(0.0075f, 0), P(0.0085f, 0.006f), P(0.0130f, 0.013f), P(0.0185f, 0.022f), P(0.0200f, 0.031f), P(0.0195f, 0.0345f), P(0.0165f, 0.0345f), P(0.0150f, 0.030f), P(0.0115f, 0.022f), P(0, 0.018f));
            var knob = Turned(bowl, "Bowl handle", teal, 12, P(0, 0), P(0.0035f, 0.001f), P(0.0035f, 0.012f), P(0.0050f, 0.016f), P(0.0050f, 0.020f), P(0, 0.023f)).transform; knob.localPosition = new Vector3(0.016f, 0.024f, 0); knob.localRotation = Quaternion.Euler(0, 0, -78);
            s.Ember = new Material(Shapes.Mat(Shapes.Hex("#5C7F35"), 0.1f)) { name = "Flower in the bowl" }; s.Hot = new Material(Shapes.Glow(Color.white)) { name = "Ember" };
            s.Flower = new GameObject("Flower").transform; s.Flower.SetParent(bowl, false); s.Flower.localPosition = new Vector3(0, 0.022f, 0);
            Turned(s.Flower, "Flower heap", s.Ember, 14, P(0.0115f, 0), P(0.0150f, 0.008f), P(0.0140f, 0.013f), P(0.0080f, 0.018f), P(0, 0.020f));
            s.Coal = Turned(s.Flower, "Ember", s.Hot, 14, P(0.0120f, 0.0100f), P(0.0146f, 0.0118f), P(0.0128f, 0.0150f), P(0.0076f, 0.0196f), P(0, 0.0214f)); NoShadow(s.Coal);
            for (int i = 0; i < 9; i++) { float a = i * 2.4f, r = 0.011f * Mathf.Sqrt((i + 0.5f) / 9); Shapes.Ball(s.Flower, new Vector3(Mathf.Cos(a) * r, 0.0175f - r * 0.4f, Mathf.Sin(a) * r), 0.0062f, i % 4 == 3 ? rust : s.Ember, "Crumb"); }
            for (int i = 0; i < 12; i++) { var c = Shapes.Ball(b, Vector3.zero, 0.006f + 0.004f * (i % 3), Clear("Bubble", new Color(0.92f, 0.98f, 1, 0.5f), 3015), "Bubble"); NoShadow(c); s.Bubbles.Add(c.transform); }

            // ---------- A jar of ground flower ----------
            var j = s.Jar = new GameObject("Flower jar").transform; j.SetParent(root, false); s.JarAt = new Vector3(-0.025f, h, -0.110f);
            Turned(j, "Jar", jarGlass, 30, P(0, 0), P(0.025f, 0), P(0.0285f, 0.003f), P(0.0285f, 0.054f), P(0.0245f, 0.062f), P(0.0245f, 0.068f), P(0.0265f, 0.070f), P(0.0265f, JarTall), P(0.0235f, JarTall));
            Turned(j, "Jar flower", green, 20, P(0, 0.003f), P(0.0255f, 0.003f), P(0.0262f, 0.030f), P(0.019f, 0.040f), P(0, 0.043f));
            for (int i = 0; i < 16; i++) { float a = i * 2.4f, r = 0.022f * Mathf.Sqrt((i + 0.5f) / 16); Shapes.Ball(j, new Vector3(Mathf.Cos(a) * r, 0.041f - r * 0.35f, Mathf.Sin(a) * r), 0.010f, i % 5 == 4 ? rust : i % 2 == 0 ? lime : green, "Bud"); }
            Turned(j, "Jar label", Shapes.Mat(Shapes.Hex("#F0E7D2"), 0.2f), 30, P(0.0289f, 0.016f), P(0.0292f, 0.017f), P(0.0292f, 0.040f), P(0.0289f, 0.041f));
            for (int i = 0; i < 16; i++) { var c = Shapes.Ball(b, Vector3.zero, 0.0035f + 0.0015f * (i % 3), i % 6 == 5 ? rust : i % 2 == 0 ? lime : green, "Falling flower"); s.Crumbs.Add(c.transform); NoShadow(c); }

            // ---------- The lighter ----------
            var l = s.Lighter = new GameObject("Lighter").transform; l.SetParent(root, false); s.LighterAt = new Vector3(0.055f, h + 0.032f, -0.100f);
            Shapes.RoundedBox(l, Vector3.zero, new Vector3(0.024f, 0.064f, 0.013f), Shapes.Mat(Shapes.Hex("#D6332B"), 0.85f), "Lighter body", false, 0.005f);
            Shapes.RoundedBox(l, new Vector3(-0.003f, 0.039f, 0), new Vector3(0.016f, 0.015f, 0.012f), steel, "Lighter hood", false, 0.002f);
            var wheel = Shapes.Cylinder(l, new Vector3(0.0075f, 0.0375f, 0), new Vector3(0.010f, 0.0035f, 0.010f), dark, "Lighter wheel"); wheel.transform.localRotation = Quaternion.Euler(90, 0, 0);
            Shapes.RoundedBox(l, new Vector3(0.0095f, 0.033f, 0), new Vector3(0.005f, 0.004f, 0.009f), Shapes.Mat(Shapes.Hex("#1B1B1E"), 0.5f), "Lighter button", false, 0.001f);
            s.Flame = new GameObject("Lighter flame").transform; s.Flame.SetParent(l, false); s.Flame.localPosition = new Vector3(-0.003f, 0.046f, 0);
            NoShadow(Turned(s.Flame, "Flame", Flame(new Color(1, 0.48f, 0.08f, 0.75f), 3060), 14, P(0.0018f, 0), P(0.0052f, 0.006f), P(0.0064f, 0.013f), P(0.0052f, 0.023f), P(0.0026f, 0.034f), P(0, 0.043f)));
            NoShadow(Turned(s.Flame, "Flame heart", Flame(new Color(1, 0.90f, 0.55f, 1), 3061), 12, P(0.0010f, 0.002f), P(0.0032f, 0.007f), P(0.0038f, 0.013f), P(0.0026f, 0.021f), P(0, 0.029f)));
            s.Glow = new GameObject("Lighter glow").AddComponent<Light>(); s.Glow.transform.SetParent(s.Flame, false); s.Glow.transform.localPosition = new Vector3(0, 0.02f, 0); s.Glow.type = LightType.Point; s.Glow.range = 0.9f; s.Glow.intensity = 0.03f; s.Glow.color = Shapes.Hex("#FFB05A"); s.Glow.shadows = LightShadows.None; s.Glow.enabled = false;
            s.Home(); return s;
        }

        static Material Flame(Color c, int order) { var m = new Material(Shapes.Glow(new Color(c.r, c.g, c.b))) { name = "Lighter flame", renderQueue = order }; Shapes.SetColor(m, new Color(c.r * 1.6f, c.g * 1.6f, c.b * 1.6f, c.a)); return m; }
    }
}
