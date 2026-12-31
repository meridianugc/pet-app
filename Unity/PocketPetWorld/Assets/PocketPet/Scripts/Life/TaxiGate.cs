using UnityEngine;

namespace PocketPet
{
    /// The rolling fence across the taxiway between Maple International's own runway and the long one north of it. It stands
    /// shut, because nobody walks onto the old runway, and rolls open while you taxi up to it in a plane.
    public class TaxiGate : MonoBehaviour
    {
        readonly Transform[] leaves = new Transform[2]; Vector3 mid; float half, open; Life life;

        /// From z0 to z1 across the taxiway, two leaves that part in the middle.
        public void Begin(Transform parent, Vector3 at, float z0, float z1)
        {
            transform.SetParent(parent, false); mid = new Vector3(at.x, 0, (z0 + z1) / 2); half = (z1 - z0) / 2; life = FindFirstObjectByType<Life>();
            var wire = Shapes.Mat(Shapes.Hex("#8E949C"), 0.4f); var dark = Shapes.Mat(Shapes.Hex("#2E343B"), 0.4f); var red = Shapes.Mat(Shapes.Hex("#D8362B"), 0.4f); var white = Shapes.Mat(Shapes.Hex("#F4F4F0"), 0.4f); var amber = Shapes.Glow(Shapes.Hex("#FFB13D"));
            for (int n = 0; n < 2; n++)
            {
                float e = n == 0 ? -1 : 1; var leaf = new GameObject("Leaf").transform; leaf.SetParent(transform, false); leaf.localPosition = mid; leaves[n] = leaf; var k = new Kit(); float l = half - 0.1f, c = e * (l / 2 + 0.05f);
                foreach (float y in new[] { 0.28f, 1.3f, 2.3f }) k.Box(dark, new Vector3(0, y, c), new Vector3(0.09f, 0.09f, l), 0, 0.5f, true, true);
                for (float z = 0.1f; z <= l + 0.06f; z += l / 9) k.Box(dark, new Vector3(0, 1.29f, e * z), new Vector3(0.08f, 2.1f, 0.08f)); for (float z = 0.35f; z < l; z += 0.3f) k.Box(wire, new Vector3(0, 1.29f, e * z), new Vector3(0.03f, 2.0f, 0.03f), 0, 0.5f, false);
                for (int i = 0; i < 12; i++) k.Box(i % 2 == 0 ? red : white, new Vector3(-0.07f, 0.85f, e * (l * (i + 0.5f) / 12)), new Vector3(0.03f, 0.3f, l / 12), 0, 0.5f, true, true); for (int i = 0; i < 4; i++) k.Tube(dark, new Vector3(-0.04f, 0.13f, e * (0.6f + i * (l - 1.2f) / 3)), new Vector3(0.04f, 0.13f, e * (0.6f + i * (l - 1.2f) / 3)), 0.13f, 10);
                k.Cyl(amber, new Vector3(0, 2.36f, e * 0.2f), 0.09f, 0.16f, 10); k.Build(leaf, "Taxiway gate", true, true);
            }
        }

        void Update()
        {
            if (life == null) { life = FindFirstObjectByType<Life>(); return; }
            bool want = life.InPlane && Rig != null && (Rig.position - mid).sqrMagnitude < 170 * 170 && Rig.position.y < 60; float to = Mathf.MoveTowards(open, want ? 1 : 0, Time.deltaTime * 0.45f); if (to == open) return; open = to;
            float s = Mathf.SmoothStep(0, 1, open) * half * 1.02f; leaves[0].localPosition = mid + new Vector3(0, 0, -s); leaves[1].localPosition = mid + new Vector3(0, 0, s);
        }

        static Transform Rig => Camera.main != null ? Camera.main.transform : null;
    }
}
