using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Street shops you walk straight into: the doors stand open and the room behind the glass is a real room.
    /// Where you can stand in it is read from what was built there, so any fitting-out works without a plan by hand.
    public partial class Town
    {
        class ShopFloor
        {
            const float Cell = 0.1f, Half = ShopWide / 2, Deep = 4.5f, Body = 0.22f;
            readonly bool[] full; readonly int wide = Mathf.CeilToInt(ShopWide / Cell), deep = Mathf.CeilToInt(Deep / Cell); readonly float door;

            public ShopFloor(float door, params Kit[] made)
            {
                this.door = door; full = new bool[wide * deep];
                foreach (var k in made)
                    k.Boxes((lo, hi) =>
                    {
                        // Anything between your shins and your shoulders is in the way.
                        if (hi.y < 0.25f || lo.y > 1.6f || hi.z < 0.3f) return;
                        int x0 = Mathf.Max(0, At(lo.x - Body + Half)), x1 = Mathf.Min(wide - 1, At(hi.x + Body + Half)), z0 = Mathf.Max(0, At(lo.z - Body)), z1 = Mathf.Min(deep - 1, At(hi.z + Body));
                        for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) full[z * wide + x] = true;
                    });
            }

            static int At(float m) => Mathf.FloorToInt(m / Cell);

            /// Free to stand at (x across, z in from the sidewalk)? 0 = not in the shop at all.
            public int Stand(float x, float z)
            {
                if (z < -0.35f || z > Deep || Mathf.Abs(x) > Half) return 0;
                if (z < 0.95f) return Mathf.Abs(x - door) < 0.8f ? 1 : z > 0 ? -1 : 0;      // the doorway, between the window ledges
                int i = At(x + Half), j = At(z); if (i < 0 || j < 0 || i >= wide || j >= deep) return -1;
                return full[j * wide + i] ? -1 : 1;
            }

            /// How much of the floor behind the door you can really get to, in square metres.
            public float Reach()
            {
                var seen = new HashSet<int>(); var go = new Queue<int>(); int start = At(0.96f) * wide + At(door + Half); if (full[start]) return 0; go.Enqueue(start); seen.Add(start);
                while (go.Count > 0)
                {
                    int c = go.Dequeue(), x = c % wide, z = c / wide;
                    foreach (var (a, b) in new[] { (x + 1, z), (x - 1, z), (x, z + 1), (x, z - 1) }) { int n = b * wide + a; if (a < 0 || a >= wide || b < 10 || b >= deep || full[n] || !seen.Add(n)) continue; go.Enqueue(n); }
                }
                return seen.Count * Cell * Cell;
            }
        }

        readonly Dictionary<int, ShopFloor> shopFloors = new Dictionary<int, ShopFloor>();

        /// 1 = on a shop's free floor or in its doorway, -1 = against its walls or furniture, 0 = not in one.
        public int InShop(Vector2 q, float feet)
        {
            foreach (var f in cityFronts)
            {
                if (f.Frame == null || !f.Ready || Mathf.Abs(f.Frame.At.y - feet) > 2 || q.x < f.Area.xMin - 1 || q.x > f.Area.xMax + 1 || q.y < f.Area.yMin - 1 || q.y > f.Area.yMax + 1) continue;
                foreach (var (unit, at, turn) in f.Shops)
                {
                    if (!shopFloors.TryGetValue(unit, out var floor)) continue;
                    var o = f.Frame.W(at + f.Shift); float dx = q.x - o.x, dz = q.y - o.z; if (dx * dx + dz * dz > 49) continue;
                    var p = Quaternion.Inverse(f.Frame.Turn * turn) * new Vector3(dx, 0, dz); int s = floor.Stand(p.x, p.z); if (s != 0) return s;
                }
            }
            return 0;
        }

        /// For the test tours: a line per kind of shop with how much of it can be walked.
        public IEnumerable<string> ShopFloorReport() { foreach (var kv in shopFloors) { float m = kv.Value.Reach(); yield return $"{(m > 3 ? "PASS" : "FAIL")}  {ShopOf(kv.Key).Name}: {m:0.0} square metres to walk in"; } }
    }
}
