using UnityEngine;

namespace PocketPet
{
    /// Karsa, the old city in Varos: its first street is eighty by a hundred and fifty meters, modeled and lit ahead of time
    /// (WarGround), and the rest of the city lies round it (WarCity). The street runs north from the sandbags at z 4 to the fallen house in front of the clock tower.
    public partial class Workplace
    {
        public const float KarsaW = 80, KarsaD = 150;
        public WarGround War { get; private set; }
        /// The whole city round the first street (null at Dry Lake and in the mine), and the street's shapes still to come in.
        public WarCity Varos { get; private set; }
        public System.Collections.IEnumerator Pouring;
        /// The ways into the houses you can walk through: which have a door (x, z, of metal), and which are only a window.
        public static readonly (float x, float z, bool metal)[] KarsaDoors = { (47.56f, 59.95f, false), (47.56f, 66.15f, true), (47.56f, 106.35f, false), (47.56f, 112.55f, true), (32.44f, 41.25f, false), (32.44f, 50.55f, true), (32.44f, 91.25f, true), (32.44f, 97.55f, false) };
        public static readonly (float x, float z)[] KarsaWindows = { (47.56f, 63.05f), (47.56f, 69.25f), (47.56f, 75.45f), (32.44f, 38.15f) };

        void Karsa()
        {
            BaseName = "Post Nine"; TownName = "Karsa";
            // The street's own corner is O, as it always was; the city lies all round it.
            var corner = new Vector3(O.x - WarCity.StreetX, 0, O.z); Varos = new WarCity(root, corner);
            War = WarGround.Later(root, "karsa", O, null, out Pouring); foreach (var r in Varos.Solids) War.Solids.Add(new Rect(r.x - O.x, r.y - O.z, r.width, r.height));
            Grid = new HouseGrid((int)corner.x, (int)corner.z - WarCity.Yard, WarCity.Size, WarCity.Size + WarCity.Yard);
            for (int x = 146; x < 214; x++) for (int z = -64; z < 1; z++) if (z < -1 || x >= 176 && x < 184) Grid.SetFloor(new Vector2Int((int)corner.x + x, (int)corner.z + z), true);       // Post Nine, and its gate
            for (int x = 1; x < WarCity.Size - 1; x++) for (int z = 1; z < WarCity.Size - 1; z++) Grid.SetFloor(new Vector2Int((int)corner.x + x, (int)corner.z + z), true);
            var solids = new System.Collections.Generic.List<Rect>(Varos.Solids);
            FightMap.Exact = new System.Collections.Generic.List<Rect>(solids); FightMap.ExactTops = Varos.Tops; FightMap.Beds.Clear(); FightMap.Beds.AddRange(Varos.Beds);
            foreach (var (x, z) in KarsaWindows) solids.Add(new Rect(O.x + x - 0.2f, O.z + z - 1.15f, 0.4f, 2.3f));
            // The tiles only find the way: one is closed when its middle is.
            foreach (var r in solids)
                for (int x = Mathf.CeilToInt(r.xMin - 0.5f); x + 0.5f <= r.xMax; x++) for (int z = Mathf.CeilToInt(r.yMin - 0.5f); z + 0.5f <= r.yMax; z++) Grid.Block(new Vector2Int(x, z));
            Grid.SetEdges(solids); Grid.ShutAcross(solids, 0.1f);
            FobSpawn = P(40, 0, 8); FobGate = P(40, 0, 11); entryAt = FobSpawn; centerAt = P(40, 0, 60);
        }
    }
}
