using UnityEngine;

namespace PocketPet
{
    /// A council robe over whatever somebody is wearing: a skirt that hangs from the hips and swings as they walk, a
    /// cape over the shoulders and a hood. In first person the hood folds away with your head.
    public class Robe : MonoBehaviour
    {
        Avatar who; Transform bound, hips, chest, head, skirt, cape, hood; bool sitting; Vector3 last, lean; float turn;

        public static Robe On(Avatar a, bool sitting = false)
        {
            if (a == null) return null; var r = a.GetComponent<Robe>() ?? a.gameObject.AddComponent<Robe>(); r.who = a; r.sitting = sitting; r.Bind(); return r;
        }

        public static void Off(Avatar a) { if (a != null && a.TryGetComponent<Robe>(out var r)) { r.Drop(); Destroy(r); } }

        void Drop() { foreach (var t in new[] { skirt, cape, hood }) if (t != null) Destroy(t.gameObject); skirt = cape = hood = null; }

        void Bind()
        {
            Drop(); bound = who.Body; if (bound == null) return; hips = chest = head = null;
            foreach (var t in bound.GetComponentsInChildren<Transform>()) { if (t.name == "Hips") hips = t; else if (t.name == "Torso") chest = t; else if (t.name == "Head") head = t; }
            if (hips == null || head == null) return;
            if (chest == null) chest = head.parent;
            var cloth = Surf.Get("weave", "#5E1D28", 1.5f); var fold = Surf.Get("weave", "#45141D", 1.5f); var cord = Shapes.Mat(Shapes.Hex("#C9A65A"), 0.4f);
            GameObject Piece(string name, Kit k) { var g = k.Build(transform, name, true); g.transform.localPosition = Vector3.zero; g.transform.localRotation = Quaternion.identity; return g; }
            if (!sitting)
            {
                // From a hand above the hips to the ankles, wide enough for a stride, with folds.
                var k = new Kit(); const float len = 0.98f; k.Cyl(cloth, new Vector3(0, -len + 0.12f, 0), 0.40f, len, 22, false, 0.5f, 0.175f); k.Ring(fold, new Vector3(0, -len + 0.12f, 0), 0.395f, 0.3f, 22, 0, 360, true);
                for (int i = 0; i < 12; i++) { var d = Quaternion.Euler(0, i * 30 + 8, 0) * Vector3.forward; k.Tube(fold, d * 0.402f + Vector3.up * (0.13f - len), d * 0.183f + Vector3.up * 0.08f, 0.02f, 5, false, 0.008f); }
                k.Ring(cord, new Vector3(0, 0.08f, 0), 0.182f, 0.035f, 18); k.Tube(cord, new Vector3(0.05f, 0.1f, 0.185f), new Vector3(0.07f, -0.34f, 0.265f), 0.011f, 6); k.Dome(cord, new Vector3(0.07f, -0.4f, 0.28f), 0.02f, 0.06f, 8, 3);
                skirt = Piece("Robe skirt", k).transform;
            }
            // The cape sits on the shoulders; the hood is open in front and comes down over the brow.
            var c = new Kit(); c.Cyl(cloth, new Vector3(0, -0.2f, 0), 0.25f, 0.2f, 20, false, 0.5f, 0.12f); c.Ring(fold, new Vector3(0, -0.2f, 0), 0.247f, 0.05f, 20, 0, 360, true); c.Dome(cord, new Vector3(0, -0.06f, 0.155f), 0.022f, 0.025f, 10, 3);
            cape = Piece("Robe cape", c).transform; cape.localScale = new Vector3(1.08f, 1, 0.92f);
            var h = new Kit(); const float r0 = 0.148f;
            foreach (var (r, inside, m) in new[] { (r0, false, cloth), (r0 - 0.008f, true, fold) }) h.Ring(m, new Vector3(0, -0.13f, 0), r, 0.27f, 18, 90 + 52, 90 + 308, inside);
            h.Dome(cloth, new Vector3(0, 0.14f, -0.01f), r0, 0.115f, 18, 6); h.Tube(cloth, new Vector3(-0.12f, 0.145f, 0.09f), new Vector3(0, 0.185f, 0.142f), 0.022f, 8); h.Tube(cloth, new Vector3(0.12f, 0.145f, 0.09f), new Vector3(0, 0.185f, 0.142f), 0.022f, 8); h.Dome(cloth, new Vector3(0, 0.12f, -0.1f), 0.09f, 0.1f, 12, 4);
            hood = Piece("Robe hood", h).transform; last = transform.position;
            // It rides the head bone, so it nods with it (and is hidden with it).
            hood.position = head.position + transform.up * 0.08f; hood.rotation = transform.rotation; var was = head.localScale; if (was.x < 0.01f) head.localScale = Vector3.one; hood.SetParent(head, true); head.localScale = was; Settle(1);
        }

        void LateUpdate()
        {
            if (who == null) { Destroy(this); return; }
            if (who.Limp) { if (skirt != null) skirt.gameObject.SetActive(false); }
            if (bound != who.Body || head == null) Bind();
            if (hips == null || head == null) return; Settle(1 - Mathf.Exp(-Time.deltaTime * 9));
        }

        void Settle(float k)
        {
            var v = Time.deltaTime > 0 ? (transform.position - last) / Time.deltaTime : Vector3.zero; last = transform.position; if (v.magnitude > 8) v = Vector3.zero;
            lean = Vector3.Lerp(lean, transform.InverseTransformDirection(v), k); turn += Time.deltaTime * v.magnitude * 3.4f; float sway = Mathf.Min(1, lean.magnitude);
            if (skirt != null) { skirt.position = hips.position; skirt.rotation = transform.rotation * Quaternion.Euler(lean.z * 3.2f, Mathf.Sin(turn) * 5 * sway, -lean.x * 3 + Mathf.Sin(turn) * 2.2f * sway); }
            if (cape != null) { cape.position = head.position - transform.up * 0.055f - transform.forward * 0.012f; cape.rotation = Quaternion.Slerp(transform.rotation, chest.rotation, 0); }
        }

        void OnDestroy() => Drop();
    }
}
