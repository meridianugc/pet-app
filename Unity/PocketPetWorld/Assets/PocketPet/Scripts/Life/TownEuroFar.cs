using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The streets abroad seen from far away: every block that isn't up yet, or has come down behind you, still
    /// stands as its walls, rows of windows and roofs. So a city keeps its skyline from a cliff, a bridge or a plane.
    public partial class Town
    {
        const float SkylineReach = 2600;

        /// Shows the far shape of a block while the block itself isn't there. Builds a few a frame.
        static void SkylineTick(List<EuroBlock> list, Vector3 eye, bool now)
        {
            int left = now || EuroRush ? 1000 : 3;
            foreach (var b in list)
            {
                if (b.Lots.Count == 0) continue;
                bool show = !b.Ready && Off(b.Area, eye) < SkylineReach;
                if (show && b.Skyline == null) { if (left-- <= 0) continue; b.Skyline = SkylineOf(b); }
                if (b.Skyline != null && b.Skyline.activeSelf != show) b.Skyline.SetActive(show);
            }
        }

        static GameObject SkylineOf(EuroBlock b)
        {
            var k = new Kit { Chart = true };
            foreach (var l in b.Lots)
            {
                var s = EuroLookOf(l.L.Name); float y0 = l.Y, foot = y0 + EuroFoot, top = y0 + l.Tall, small = Mathf.Min(l.R.width, l.R.height); var roof = l.Roof ?? s.Roof;
                for (int i = 0; i < 4; i++)
                {
                    var e = EuroSide(l, i);
                    if (!l.On(i) && (l.Joined & (1 << i)) != 0) { EuroPlain(k, l, e, 0, e.Wide, Mathf.Clamp(y0 + l.Next[i] - 0.4f, y0, top), top); continue; }
                    EuroBays(l, i, e.Wide, out int n, out float pier, out int c0, out int f0);
                    EuroPlain(k, l, e, 0, e.Wide, y0 - l.Deep, l.Floors > 1 ? foot : top);
                    if (l.Floors < 2) continue;
                    if (n > 0) EuroWall(k, l, e, pier, e.Wide - pier, foot, top, 0, c0 * s.Cell.x, f0 * s.Cell.y);
                    EuroPlain(k, l, e, 0, n > 0 ? pier : e.Wide, foot, top); if (n > 0) EuroPlain(k, l, e, e.Wide - pier, e.Wide, foot, top);
                }
                float y = top + 0.04f;
                switch (l.Top)
                {
                    case EuroTop.Terrace: k.Ground(Sf("tile", s.Shops == 7 ? "#9A9A96" : "#C08A66"), l.R, y + 0.5f); break;
                    case EuroTop.Mansard:
                    {
                        var lo = Inset(l.R, -0.18f); var up = Inset(l.R, Mathf.Min(1.5f, small * 0.18f));
                        Vector3 A(Rect q, int i, float h) => V(i == 0 || i == 3 ? q.xMin : q.xMax, h, i < 2 ? q.yMin : q.yMax);
                        for (int i = 0; i < 4; i++) Lay(k, roof, A(lo, i, y), A(up, i, y + 3.1f), A(up, (i + 1) % 4, y + 3.1f), A(lo, (i + 1) % 4, y));
                        EuroHip(k, roof, up, y + 3.1f, small * 0.06f, 0.12f); break;
                    }
                    case EuroTop.Low: EuroHip(k, roof, l.R, y, small * 0.1f, 0.4f); break;
                    case EuroTop.Gable: EuroGable(k, l, roof, l.R, y, small * 0.24f, l.R.width >= l.R.height, 0.45f); break;
                    case EuroTop.GableOut:
                    {
                        // The ridge runs back from the lane, as in EuroRoof.
                        int front = l.On(0) ? 0 : l.On(1) ? 1 : l.On(2) ? 2 : 3; for (int i = 0; i < 4; i++) if (l.On(i) && EuroSide(l, i).Wide < EuroSide(l, front).Wide - 1) front = i;
                        EuroGable(k, l, roof, l.R, y, Mathf.Min(EuroSide(l, front).Wide * 0.575f, 4.6f), front >= 2, 0.1f); break;
                    }
                    default: EuroHip(k, roof, l.R, y, small * 0.2f, 0.55f); break;
                }
            }
            var go = k.Build(euroRoot, "Skyline", false, true); go.transform.position = b.At;
            return go;
        }

        /// Takes a block's far shape away for good (its country is being put away).
        static void SkylineDown(EuroBlock b)
        {
            if (b.Skyline == null) return;
            foreach (var m in b.Skyline.GetComponentsInChildren<MeshFilter>(true)) Object.Destroy(m.sharedMesh);
            Object.Destroy(b.Skyline); b.Skyline = null;
        }
    }
}
