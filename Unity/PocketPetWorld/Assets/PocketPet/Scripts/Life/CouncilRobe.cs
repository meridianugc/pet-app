using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// A council robe over whatever somebody is wearing: a skirt that hangs from the hips and swings as they walk, a
    /// cape over the shoulders and a hood. In first person the hood folds away with your head.
    public class Robe : MonoBehaviour
    {
        Avatar who; Transform bound, hips, chest, head, skirt, coat, cape, hood; readonly List<Transform> sleeves = new List<Transform>(); bool sitting, hooded = true; string cloth0 = "#5E1D28", fold0 = "#45141D"; Vector3 last, lean; float turn; Transform thigh, knee;

        public static Robe On(Avatar a, bool sitting = false, string hex = null, string inside = null, bool hooded = true)
        {
            if (a == null) return null; var r = a.GetComponent<Robe>() ?? a.gameObject.AddComponent<Robe>(); r.who = a; r.sitting = sitting; r.hooded = hooded; if (hex != null) { r.cloth0 = hex; r.fold0 = inside ?? hex; } r.Bind(); return r;
        }

        public static void Off(Avatar a) { if (a != null && a.TryGetComponent<Robe>(out var r)) { r.Drop(); Destroy(r); } }

        void Drop() { foreach (var t in new[] { skirt, coat, cape, hood }) if (t != null) Destroy(t.gameObject); foreach (var t in sleeves) if (t != null) Destroy(t.gameObject); sleeves.Clear(); skirt = coat = cape = hood = null; }

        void Bind()
        {
            Drop(); bound = who.Body; if (bound == null) return; hips = chest = head = thigh = knee = null;
            foreach (var t in bound.GetComponentsInChildren<Transform>()) { if (t.name == "Hips") hips = t; else if (t.name == "Torso") chest = t; else if (t.name == "Head") head = t; else if (t.name == "UpperLeg.L") thigh = t; else if (t.name == "LowerLeg.L") knee = t; }
            if (hips == null || head == null) return;
            if (chest == null) chest = head.parent;
            var cloth = Surf.Get("weave", cloth0, 1.5f); var fold = Surf.Get("weave", fold0, 1.5f); var cord = Shapes.Mat(Shapes.Hex("#C9A65A"), 0.4f);
            GameObject Piece(string name, Kit k) { var g = k.Build(transform, name, true); g.transform.localPosition = Vector3.zero; g.transform.localRotation = Quaternion.identity; return g; }
            if (!sitting)
            {
                // From a hand above the hips to the ankles, wide enough for a stride, with folds.
                var k = new Kit(); const float len = 0.98f; k.Cyl(cloth, new Vector3(0, -len + 0.12f, 0), 0.40f, len, 22, false, 0.5f, 0.175f); k.Ring(fold, new Vector3(0, -len + 0.12f, 0), 0.394f, 0.02f, 22, 0, 360, true);
                for (int i = 0; i < 12; i++) { var d = Quaternion.Euler(0, i * 30 + 8, 0) * Vector3.forward; k.Tube(fold, d * 0.402f + Vector3.up * (0.13f - len), d * 0.183f + Vector3.up * 0.08f, 0.02f, 5, false, 0.008f); }
                k.Ring(cord, new Vector3(0, 0.08f, 0), 0.202f, 0.035f, 20); k.Ring(cord, new Vector3(0, 0.08f, 0), 0.2f, 0.035f, 20, 0, 360, true); k.Tube(cord, new Vector3(0.05f, 0.1f, 0.185f), new Vector3(0.07f, -0.34f, 0.265f), 0.011f, 6); k.Dome(cord, new Vector3(0.07f, -0.4f, 0.28f), 0.02f, 0.06f, 8, 3);
                skirt = Piece("Robe skirt", k).transform;
            }
            // The body of it, belt to shoulders, a meter tall here and stretched to fit whoever's inside.
            var t0 = new Kit(); t0.Cyl(cloth, Vector3.zero, 0.182f, 1, 20, false, 0.5f, 0.172f); for (int i = 0; i < 9; i++) { var d = Quaternion.Euler(0, i * 40 + 20, 0) * Vector3.forward; t0.Tube(fold, d * 0.183f, d * 0.17f + Vector3.up, 0.009f, 5, false); }
            coat = Piece("Robe body", t0).transform;
            // The cape sits on the shoulders.
            var c = new Kit(); c.Cyl(cloth, new Vector3(0, -0.24f, 0), 0.29f, 0.24f, 20, false, 0.5f, 0.15f); c.Ring(fold, new Vector3(0, -0.24f, 0), 0.287f, 0.05f, 20, 0, 360, true); c.Dome(cord, new Vector3(0, -0.06f, 0.185f), 0.022f, 0.025f, 10, 3);
            cape = Piece("Robe cape", c).transform; cape.localScale = new Vector3(1.08f, 1, 0.92f);
            // Wide sleeves, a piece on each half of each arm.
            foreach (var side in new[] { ".L", ".R" })
            {
                Transform upper = null, lower = null, fist = null; foreach (var t in bound.GetComponentsInChildren<Transform>()) { if (t.name == "UpperArm" + side) upper = t; else if (t.name == "LowerArm" + side) lower = t; else if (t.name == "Fist" + side) fist = t; }
                if (upper == null || lower == null || fist == null) continue;
                void Sleeve(Transform bone, Vector3 to, float r0, float r1, bool open)
                {
                    float len = (to - bone.position).magnitude; if (len < 0.05f || len > 0.6f) return;
                    var k = new Kit(); k.Tube(cloth, new Vector3(0, -0.02f, 0), new Vector3(0, open ? len : len + 0.02f, 0), r0, 14, false, r1); if (open) { k.Tube(fold, new Vector3(0, len * 0.78f, 0), new Vector3(0, len * 0.8f, 0), r1 * 0.88f, 14); k.Tube(fold, new Vector3(0, len - 0.014f, 0), new Vector3(0, len + 0.002f, 0), r1 + 0.003f, 14, false); } else { k.Tube(cloth, new Vector3(0, -0.052f, 0), new Vector3(0, -0.02f, 0), r0 * 0.7f, 14, true, r0); k.Tube(cloth, new Vector3(0, -0.07f, 0), new Vector3(0, -0.052f, 0), r0 * 0.3f, 14, true, r0 * 0.7f); }
                    var g = k.Build(transform, "Robe sleeve", true).transform; g.SetPositionAndRotation(bone.position, Quaternion.FromToRotation(Vector3.up, to - bone.position)); g.SetParent(bone, true); sleeves.Add(g);
                }
                Sleeve(upper, lower.position, 0.082f, 0.078f, false); Sleeve(lower, Vector3.Lerp(lower.position, fist.position, 0.9f), 0.082f, 0.125f, true);
            }
            last = transform.position; if (!hooded) { Settle(1); return; }
            // The hood: cloth drawn round the head and over it to a soft point behind, open at the face down from the brow.
            var h = new Kit(); const int round = 24, up = 14; var skin = new Vector3[round + 1, up + 1]; var lining = new Vector3[round + 1, up + 1];
            for (int j = 0; j <= up; j++)
            {
                float t = j / (float)up, y = t < 0.4f ? Mathf.Lerp(-0.14f, 0.09f, t / 0.4f) : 0.09f + 0.17f * Mathf.Sin((t - 0.4f) / 0.6f * Mathf.PI / 2), over = Mathf.Clamp01((y - 0.09f) / 0.17f), r = 0.15f * Mathf.Sqrt(1 - over * over), gap = y < 0.09f ? Mathf.Lerp(60, 50, (y + 0.14f) / 0.23f) : 50 * Mathf.Sqrt(Mathf.Max(0, 1 - Mathf.Pow((y - 0.09f) / 0.1f, 2)));
                for (int i = 0; i <= round; i++)
                {
                    float a = (360 - gap - (360 - 2 * gap) * i / round) * Mathf.Deg2Rad, edge = Mathf.Abs(i / (float)round * 2 - 1), pleat = 1 + 0.02f * Mathf.Sin(a * 7) * (1 - over); var flat = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                    skin[i, j] = flat * (r * pleat) + new Vector3(0, y, -0.035f * over * over - 0.022f * (1 - edge) + 0.03f * edge * edge * edge * (1 - over)); lining[round - i, j] = skin[i, j] - flat * 0.006f;
                }
            }
            h.Sheet(skin, (_, __) => cloth); h.Sheet(lining, (_, __) => fold);
            for (int j = 0; j < up; j++) foreach (var i in new[] { 0, round }) if ((skin[i, j] - skin[i, j + 1]).sqrMagnitude > 1e-6f && skin[i, j].y < 0.185f) h.Tube(fold, skin[i, j], skin[i, j + 1], 0.009f, 6);
            hood = Piece("Robe hood", h).transform; last = transform.position;
            // It rides the head bone, so it nods with it (and is hidden with it).
            hood.position = head.position + transform.up * 0.08f; hood.rotation = transform.rotation; var was = head.localScale; if (was.x < 0.01f) head.localScale = Vector3.one; hood.SetParent(head, true); head.localScale = was; Settle(1);
        }

        void LateUpdate()
        {
            if (who == null) { Destroy(this); return; }
            if (who.Limp) { if (skirt != null) skirt.gameObject.SetActive(false); if (coat != null) coat.gameObject.SetActive(false); }
            if (bound != who.Body || head == null) Bind();
            if (hips == null || head == null) return; Settle(1 - Mathf.Exp(-Time.deltaTime * 9));
        }

        void Settle(float k)
        {
            var v = Time.deltaTime > 0 ? (transform.position - last) / Time.deltaTime : Vector3.zero; last = transform.position; if (v.magnitude > 8) v = Vector3.zero;
            lean = Vector3.Lerp(lean, transform.InverseTransformDirection(v), k); turn += Time.deltaTime * v.magnitude * 3.4f; float sway = Mathf.Min(1, lean.magnitude);
            // It hangs straight down from the hips while you're upright, goes along with you when you lie down, and there's
            // no bell of cloth standing round somebody in a chair.
            var spine = head.position - hips.position; float upright = Vector3.Dot(spine.normalized, transform.up); var along = upright > 0.8f ? transform.rotation : Quaternion.FromToRotation(transform.up, spine) * transform.rotation;
            if (skirt != null)
            {
                bool lap = thigh != null && knee != null && upright > 0.5f && Vector3.Dot((thigh.position - knee.position).normalized, transform.up) < 0.45f; if (skirt.gameObject.activeSelf == lap) skirt.gameObject.SetActive(!lap);
                skirt.position = hips.position; skirt.rotation = along * Quaternion.Euler(lean.z * 3.2f, Mathf.Sin(turn) * 5 * sway, -lean.x * 3 + Mathf.Sin(turn) * 2.2f * sway); float stride = Mathf.InverseLerp(1.6f, 4, lean.magnitude); skirt.localScale = new Vector3(1 + 0.12f * stride, 1, 1 + 0.75f * stride);   // running lifts it out, front and back
            }
            if (cape != null) { cape.position = head.position - along * new Vector3(0, 0.055f, 0.012f); cape.rotation = along; }
            if (coat != null) { Vector3 a = hips.position + transform.up * 0.06f, b = head.position - transform.up * 0.12f; coat.position = a; coat.rotation = Quaternion.FromToRotation(transform.up, b - a) * transform.rotation; coat.localScale = new Vector3(1.02f, (b - a).magnitude, 0.86f); }
        }

        void OnDestroy() => Drop();
    }
}
