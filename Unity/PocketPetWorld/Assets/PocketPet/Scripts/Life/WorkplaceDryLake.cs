using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Dry Lake, the Harrow Group's training camp: 136 by 168 meters of desert with a range, a shoot house, a road to drive,
    /// a field of wrecks and a walled compound, modeled and lit ahead of time (Tools/blender/karsa/camp.py).
    public partial class Workplace
    {
        public const float LakeW = 136, LakeD = 168;
        /// The windows: where, and whether the wall runs along x.
        public static readonly (float x, float z, bool alongX)[] LakeWindows =
        {
            (66, 40, true), (68, 68, true), (44, 45, false), (44, 63, false), (72, 54.5f, false), (55, 78, true), (50, 132, true), (62.5f, 132, true),
            (60, 146, true), (49, 146, true), (46, 141, false), (46, 135, false), (66.5f, 117, false), (42, 114, true),
        };
        /// Once round the camp: the march at night goes along this.
        public static readonly Vector2[] LakeTrail =
        {
            new Vector2(60, 17), new Vector2(30, 26), new Vector2(9, 27), new Vector2(5.8f, 38), new Vector2(5.8f, 90), new Vector2(5.8f, 150), new Vector2(12, 161.6f), new Vector2(40, 161.8f), new Vector2(84, 161.8f),
            new Vector2(118, 162), new Vector2(129.6f, 156), new Vector2(130.4f, 120), new Vector2(130.4f, 60), new Vector2(129, 34), new Vector2(112, 25), new Vector2(84, 24), new Vector2(62, 17),
        };

        /// Tables, crates and barriers you can shoot over: on the range, and standing free inside a room.
        static bool LakeLow(Rect r)
        {
            var c = r.center; float thin = Mathf.Min(r.width, r.height), wide = Mathf.Max(r.width, r.height);
            if (c.x > 9 && c.x < 36 && c.y > 34 && c.y < 80 && wide < 3) return true;
            bool room = c.x > 44.4f && c.x < 71.6f && c.y > 40.4f && c.y < 67.6f || c.x > 46.4f && c.x < 65.6f && c.y > 132.4f && c.y < 145.6f;
            return room && thin > 0.4f && wide < 2.6f;
        }

        void DryLake()
        {
            BaseName = "Dry Lake"; TownName = "Dry Lake";
            War = WarProps.Dressed(WarGround.Put(root, "drylake", O));
            var solids = new List<Rect>(); FightMap.Exact = new List<Rect>(); FightMap.Sills.Clear(); FightMap.Leaves.Clear();
            foreach (var r in War.Solids)
            {
                var here = new Rect(r.x + O.x, r.y + O.z, r.width, r.height); solids.Add(here);
                if (LakeLow(r)) FightMap.Sills.Add(new FightMap.Box { R = here, Top = 0.95f }); else FightMap.Exact.Add(here);
            }
            foreach (var (x, z, along) in LakeWindows)
            {
                var r = along ? new Rect(O.x + x - 0.7f, O.z + z - 0.12f, 1.4f, 0.24f) : new Rect(O.x + x - 0.12f, O.z + z - 0.7f, 0.24f, 1.4f);
                solids.Add(r); FightMap.Sills.Add(new FightMap.Box { R = r, Top = 1.0f });
            }
            // The tiles only find the way: one is closed when its middle is.
            for (int x = 0; x < W; x++) for (int z = 0; z < D; z++)
            {
                var cell = new Vector2Int((int)O.x + x, (int)O.z + z); if (z < 1 || z > 166 || x < 1 || x > 134) { Grid.SetFloor(cell, false); continue; }
                var mid = new Vector2(O.x + x + 0.5f, O.z + z + 0.5f);
                foreach (var r in solids) if (r.Contains(mid)) { Grid.Block(cell); break; }
            }
            Grid.SetEdges(solids);
            FobSpawn = P(60, 0, 20); FobGate = P(60, 0, 24); entryAt = FobSpawn; centerAt = P(60, 0, 80);
        }
    }
}
