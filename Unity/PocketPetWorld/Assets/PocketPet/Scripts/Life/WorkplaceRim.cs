using UnityEngine;

namespace PocketPet
{
    /// The edge of a combat map is something you see: a chain-link fence, on timber posts out in the country.
    public partial class Workplace
    {
        /// Along the west, south and east edges (room meters), and the north one if it isn't the sea.
        void RimFence(float x0, float z0, float x1, float z1, bool country)
        {
            const float high = 2.4f, step = 3; var post = country ? Look.Wood("#6E5A45", 1) : Shapes.Mat(Shapes.Hex("#8E9396"), 0.6f); var wire = Town.WireMesh; var steel = Shapes.Mat(Shapes.Hex("#8E9396"), 0.6f);
            Side(V(x0, 0, z1), V(x0, 0, z0)); Side(V(x1, 0, z0), V(x1, 0, z1)); Side(V(x0, 0, z0), V(x1, 0, z0)); if (country) Side(V(x1, 0, z1), V(x0, 0, z1));

            void Side(Vector3 a, Vector3 b)
            {
                var k = new Kit { Chart = true }; a += O; b += O; float len = (b - a).magnitude; int n = Mathf.Max(1, Mathf.CeilToInt(len / step)); var up = Vector3.up;
                for (int i = 0; i <= n; i++) { var p = Vector3.Lerp(a, b, i / (float)n); if (country) k.Tube(post, p - up * 0.3f, p + up * (high + 0.12f), 0.075f, 6); else { k.Tube(post, p - up * 0.3f, p + up * (high + 0.05f), 0.035f, 6); k.Dome(post, p + up * (high + 0.05f), 0.045f, 0.04f, 6, 2); } }
                k.Tube(steel, a + up * high, b + up * high, 0.02f, 5, false); k.Tube(steel, a + up * 0.1f, b + up * 0.1f, 0.008f, 4, false);
                float u = len / 0.62f, v = (high + 0.05f) / 0.62f; Vector3 lo = up * -0.05f, hi = up * high; Vector2 t0 = Vector2.zero, t1 = new Vector2(0, v), t2 = new Vector2(u, v), t3 = new Vector2(u, 0);
                k.Quad(wire, a + lo, a + hi, b + hi, b + lo, t0, t1, t2, t3); k.Quad(wire, b + lo, b + hi, a + hi, a + lo, t3, t2, t1, t0); k.Build(root, "Edge fence", false, true);
            }
        }
    }
}
