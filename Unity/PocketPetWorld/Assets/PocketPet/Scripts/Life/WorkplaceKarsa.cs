using UnityEngine;

namespace PocketPet
{
    /// One street of Karsa, the old city in Varos: eighty by a hundred and fifty meters, modeled and lit ahead of time
    /// (WarGround). The street runs north from the sandbags at z 4 to the fallen house in front of the clock tower.
    public partial class Workplace
    {
        public const float KarsaW = 80, KarsaD = 150;
        public WarGround War { get; private set; }

        void Karsa()
        {
            BaseName = "Post Nine"; TownName = "Karsa";
            War = WarGround.Put(root, "karsa", O);
            var solids = new System.Collections.Generic.List<Rect>();
            foreach (var r in War.Solids) solids.Add(new Rect(r.x + O.x, r.y + O.z, r.width, r.height));
            // The tiles only find the way: one is closed when its middle is.
            for (int x = 0; x < W; x++) for (int z = 0; z < D; z++)
            {
                var mid = new Vector2(O.x + x + 0.5f, O.z + z + 0.5f); if (z < 1 || z > 131 || x < 20 || x > 60) { Grid.SetFloor(new Vector2Int((int)O.x + x, (int)O.z + z), false); continue; }
                bool shut = false;
                foreach (var r in solids) if (r.Contains(mid)) { shut = true; break; }
                if (shut) Grid.Block(new Vector2Int((int)O.x + x, (int)O.z + z));
            }
            Grid.SetEdges(solids);
            FobSpawn = P(40, 0, 8); FobGate = P(40, 0, 11); entryAt = FobSpawn; centerAt = P(40, 0, 60);
        }
    }
}
