using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// An umbrella held up over someone walking in the rain: opens, the arm lifts to carry it, folds away after.
    [DefaultExecutionOrder(60)]
    public class Umbrella : MonoBehaviour
    {
        static readonly string[] Colors = { "#1D1F24", "#1D1F24", "#22304A", "#7A1F2B", "#2E4A38", "#C9A23A", "#8B8F96", "#B4475E" };
        static readonly Dictionary<string, GameObject> made = new Dictionary<string, GameObject>();
        Transform upper, lower, hand, shade;
        float open;
        public bool Up;

        public static void Carry(Avatar who, bool up, int look)
        {
            var u = who.GetComponent<Umbrella>();
            if (u == null) { if (!up) return; u = who.gameObject.AddComponent<Umbrella>(); u.Make(Colors[Mathf.Abs(look) % Colors.Length]); }
            u.Up = up; if (up) u.enabled = true;
        }

        void Make(string hex)
        {
            foreach (var t in GetComponentsInChildren<Transform>())
                switch (t.name) { case "UpperArm.R": upper = t; break; case "LowerArm.R": lower = t; break; case "Fist.R": hand = t; break; }
            if (!made.TryGetValue(hex, out var first) || first == null)
            {
                var kit = new Kit(); var steel = Shapes.Mat(Shapes.Hex("#9A9DA3"), 0.7f); var grip = Shapes.Mat(Shapes.Hex("#2A2320"), 0.45f); var cloth = Shapes.Mat(Shapes.Hex(hex), 0.32f);
                kit.Tube(grip, new Vector3(0, -0.10f, 0), new Vector3(0, 0.05f, 0), 0.013f, 8);
                kit.Tube(steel, new Vector3(0, 0.05f, 0), new Vector3(0, 0.80f, 0), 0.005f, 6);
                kit.Tube(steel, new Vector3(0, 0.80f, 0), new Vector3(0, 0.86f, 0), 0.004f, 6, true, 0.0015f);
                // Eight panels pulled tight between the ribs, hollowed at the hem.
                const int ribs = 8, rings = 5, sub = 4; const float R = 0.52f, H = 0.22f;
                Vector3 P(int ring, int step)
                {
                    float k = ring / (float)rings, a = step * Mathf.PI * 2 / (ribs * sub), off = (step % sub) / (float)sub, sag = Mathf.Sin(off * Mathf.PI) * k * k;
                    float r = R * Mathf.Sin(k * 1.25f) / Mathf.Sin(1.25f) * (1 - 0.075f * sag);
                    return new Vector3(Mathf.Cos(a) * r, 0.80f - H * k * k * (1 - 0.1f * sag), Mathf.Sin(a) * r);
                }
                for (int g = 0; g < rings; g++)
                    for (int s = 0; s < ribs * sub; s++)
                    {
                        Vector3 a = P(g, s), b = P(g, s + 1), c = P(g + 1, s), d = P(g + 1, s + 1);
                        if (g > 0) { kit.Tri(cloth, a, b, d, default, default, default); kit.Tri(cloth, a, d, b, default, default, default); }
                        kit.Tri(cloth, a, d, c, default, default, default); kit.Tri(cloth, a, c, d, default, default, default);
                    }
                for (int i = 0; i < ribs; i++)
                {
                    kit.Tube(steel, P(rings, i * sub) - Vector3.up * 0.004f, P(rings, i * sub) - Vector3.up * 0.016f, 0.004f, 5);
                    kit.Tube(steel, new Vector3(0, 0.55f, 0), P(3, i * sub) - Vector3.up * 0.006f, 0.002f, 4, false);
                }
                first = kit.Build(null, "Umbrella"); first.SetActive(false); made[hex] = first;
            }
            shade = Instantiate(first, transform).transform; shade.name = "Umbrella"; shade.gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            open = Mathf.MoveTowards(open, Up ? 1 : 0, Time.deltaTime * 2.2f);
            if (open <= 0 && !Up) { if (shade != null) shade.gameObject.SetActive(false); enabled = false; return; }
            if (upper == null || lower == null || hand == null || shade == null) return;
            float ease = Mathf.SmoothStep(0, 1, open), tall = Avatar.RealHeight / 1.72f;
            var to = transform.TransformPoint(new Vector3(0.21f, 1.12f, 0.22f) * tall);
            Reach(Vector3.Lerp(hand.position, to, ease));
            shade.gameObject.SetActive(open > 0.25f);
            // The bone is the wrist: the handle runs through the palm, a little further on.
            shade.position = hand.position + (hand.position - lower.position).normalized * (0.085f * tall) - transform.forward * 0.018f;
            // Rested against the shoulder, tipped a little into the rain.
            shade.rotation = transform.rotation * Quaternion.Euler(-5, 0, 7);
            float k = Mathf.SmoothStep(0, 1, (open - 0.25f) / 0.75f); shade.localScale = new Vector3(Mathf.Lerp(0.12f, 1, k), 1, Mathf.Lerp(0.12f, 1, k));
        }

        /// Bends shoulder and elbow so the hand lands on a spot, elbow down and out.
        void Reach(Vector3 to)
        {
            Vector3 s = upper.position; float a = (lower.position - s).magnitude, b = (hand.position - lower.position).magnitude;
            var dir = to - s; float d = Mathf.Clamp(dir.magnitude, 0.05f, (a + b) * 0.995f); dir.Normalize();
            float along = (a * a - b * b + d * d) / (2 * d), off = Mathf.Sqrt(Mathf.Max(0, a * a - along * along));
            var pole = transform.rotation * new Vector3(0.45f, -1, -0.25f); pole = (pole - dir * Vector3.Dot(pole, dir)).normalized;
            var elbow = s + dir * along + pole * off;
            upper.rotation = Quaternion.FromToRotation(lower.position - s, elbow - s) * upper.rotation;
            lower.rotation = Quaternion.FromToRotation(hand.position - lower.position, s + dir * d - lower.position) * lower.rotation;
        }
    }
}
