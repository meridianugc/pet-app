using System.Collections.Generic;
using UnityEngine;
namespace PocketPet
{
    /// The iron tower after dark: gold light inside every leg from dusk until one in the morning, two beams that turn over the roofs from
    /// the top, and for the first minutes of every hour thousands of little white flashes.
    public partial class Paris
    {
        public static Transform Gold, Beams; public static readonly Renderer[] Sparks = new Renderer[8];
        public static void TowerGlow(Transform root)
        {
            var c = Middle; Gold = new GameObject("Tower lights").transform; Gold.SetParent(root, false); var k = new Kit(); var gold = Shapes.Glow(Shapes.Hex("#FFB648")); var soft = Shapes.Glow(Shapes.Hex("#E8932E")); var spark = new Kit[Sparks.Length]; for (int i = 0; i < spark.Length; i++) spark[i] = new Kit(); var white = Shapes.Glow(Shapes.Hex("#F4F8FF")); int lamp = 0;
            void Bulb(Vector3 p) { uint h = (uint)(++lamp * 2654435761u); spark[(h >> 13) % (uint)spark.Length].Box(white, p, Vector3.one * 0.42f, Quaternion.Euler(45, lamp * 37, 35), Vector2.one, true, true); }
            var ys = new List<float> { 4 }; while (ys[ys.Count - 1] < 262) { float y = ys[ys.Count - 1]; ys.Add(Mathf.Min(262, y + (y < 48 ? 7.4f : y < 150 ? 7 : 8))); }
            for (int i = 0; i + 1 < ys.Count; i++)
            {
                float y0 = ys[i], y1 = ys[i + 1]; var (h0, l0) = Shape(y0); var (h1, l1) = Shape(y1); float r = Mathf.Lerp(0.3f, 0.12f, y0 / 250);
                if (y0 < 150) foreach (int ex in new[] { -1, 1 }) foreach (int ez in new[] { -1, 1 })
                {
                    Vector3 At(int n, bool up, float more) { float h = (up ? h1 : h0) + more, l = (up ? l1 : l0) + more * 2; bool ox = n == 0 || n == 3, oz = n < 2; return c + new Vector3(ex * (ox ? h : h - l), up ? y1 : y0, ez * (oz ? h : h - l)); }
                    for (int n = 0; n < 4; n++) { int m = (n + 1) % 4; k.Tube(gold, At(n, false, -1), At(n, true, -1), r, 4, false); k.Tube(soft, At(n, false, -1), At(m, true, -1), r * 0.6f, 3, false); k.Tube(soft, At(m, false, -1), At(n, true, -1), r * 0.6f, 3, false); for (int j = 0; j < 3; j++) Bulb(Vector3.Lerp(At(n, false, 0.5f), At(n, true, 0.5f), j / 3f)); Bulb((At(n, false, 0.4f) + At(m, true, 0.4f)) / 2); }
                }
                else
                {
                    Vector3 At(int n, bool up, float more) { float h = (up ? h1 : h0) + more; return c + new Vector3(n == 0 || n == 3 ? -h : h, up ? y1 : y0, n < 2 ? -h : h); }
                    for (int n = 0; n < 4; n++) { int m = (n + 1) % 4; k.Tube(gold, At(n, false, -0.5f), At(n, true, -0.5f), r, 4, false); k.Tube(soft, At(n, false, -0.5f), At(m, true, -0.5f), r * 0.7f, 3, false); k.Tube(soft, At(m, false, -0.5f), At(n, true, -0.5f), r * 0.7f, 3, false); for (int j = 0; j < 5; j++) { Bulb(Vector3.Lerp(At(n, false, 0.4f), At(n, true, 0.4f), j / 5f)); if (j % 2 == 0) Bulb(Vector3.Lerp(At(n, false, 0.3f), At(m, true, 0.3f), (j + 0.5f) / 5)); } }
                }
            }
            // Under the edge of both platforms, and along the great arches.
            foreach (var (y, o) in new[] { (Deck1 - 3.9f, 33.2f), (Deck2 - 2.9f, 19.7f) }) for (int f = 0; f < 4; f++) { var q = Quaternion.Euler(0, f * 90, 0); k.Tube(gold, c + q * new Vector3(-o, y, -o), c + q * new Vector3(o, y, -o), 0.14f, 4, false); for (float u = -o; u <= o; u += 2.6f) Bulb(c + q * new Vector3(u, y + 1.6f, -o - 0.6f)); }
            for (int f = 0; f < 4; f++) { var q = Quaternion.Euler(0, f * 90, 0); Vector3 R(int i) { float t = Mathf.PI * i / 22; float y = 9 + Mathf.Sin(t) * 30.8f; return c + q * new Vector3(-Mathf.Cos(t) * 32.7f, y, -(Shape(y).half - 1.5f)); } for (int i = 0; i < 22; i++) { k.Tube(gold, R(i), R(i + 1), 0.16f, 4, false); Bulb(R(i) + q * new Vector3(0, 0, -1.6f)); } }
            k.Build(Gold, "Gold", false, true); for (int i = 0; i < spark.Length; i++) { Sparks[i] = spark[i].Build(Gold, "Flashes " + i, false, true).GetComponentInChildren<Renderer>(); Sparks[i].enabled = false; }
            Beams = new GameObject("Beams").transform; Beams.SetParent(Gold, false); Beams.position = c + Vector3.up * 251; var b = new Kit(); b.Cyl(Town.SeeThrough(new Color(1, 0.96f, 0.84f, 0.13f)), Vector3.zero, 0.5f, 360, 12, false, 1, 9); var ray = b.Build(Beams, "Beam", false, true); ray.transform.localRotation = Quaternion.Euler(88.5f, 0, 0); var other = Object.Instantiate(ray, Beams); other.transform.localRotation = Quaternion.Euler(88.5f, 180, 0);
        }
    }
    public partial class Life
    {
        /// Called while you're in Paris.
        void TowerNight(Transform root)
        {
            float m = Save.minute; bool dark = m >= 19 * 60 || m < 60; if (Paris.Gold == null) { if (!dark) return; Paris.TowerGlow(root); } if (Paris.Gold.gameObject.activeSelf != dark) Paris.Gold.gameObject.SetActive(dark); if (!dark) return;
            Paris.Beams.rotation = Quaternion.Euler(0, Time.time * 14 % 360, 0); bool flash = m % 60 < 8; int now = (int)(Time.time * 14); for (int i = 0; i < Paris.Sparks.Length; i++) { bool on = flash && (now * 5 + i * 3 + now / 7 * i) % 8 < 3; if (Paris.Sparks[i] != null && Paris.Sparks[i].enabled != on) Paris.Sparks[i].enabled = on; }
        }
    }
}
