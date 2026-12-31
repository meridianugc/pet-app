using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The Narrows, the road over the mountains north of Karsa (Tools/blender/karsa/ridge.py): three hundred and sixty meters of
    /// valley between cliffs. It's read like the city (WarCity), but the ground only goes as far as the rock does.
    public partial class Workplace
    {
        /// The same map with the dry riverbed closed, for people who find their own way: they take the fords and the bridge.
        public HouseGrid Dry { get; private set; }

        void Narrows() { BaseName = "The roadblock"; TownName = "The Narrows"; Outland(1); }
        /// Month three: the port on the coast, with the refinery behind it (Tools/blender/karsa/quay.py). The sea is where the floor ends.
        void PortSelka() { BaseName = "The south gate"; TownName = "Port Selka"; Outland(2); }

        /// The winter front, a town between two lines of trenches (Tools/blender/karsa/front.py). Your own company works here.
        void Sorvin() { BaseName = "The checkpoint"; TownName = "Sorvin"; Outland(3); }

        void Outland(int zone)
        {
            var corner = new Vector3(O.x - WarCity.StreetX, 0, O.z); Varos = new WarCity(root, corner, zone); int cx = (int)corner.x, cz = (int)corner.z;
            Grid = new HouseGrid(cx, cz, WarCity.Size, WarCity.Size); Dry = new HouseGrid(cx, cz, WarCity.Size, WarCity.Size);
            for (int x = 2; x < WarCity.Size - 2; x++) for (int z = 2; z < WarCity.Size - 2; z++) if (Varos.Floor(x, z)) { var c = new Vector2Int(cx + x, cz + z); Grid.SetFloor(c, true); Dry.SetFloor(c, true); }
            var solids = Varos.Solids; FightMap.Exact = new List<Rect>(solids); FightMap.ExactTops = Varos.Tops; FightMap.Beds.Clear(); FightMap.Beds.AddRange(Varos.Beds);
            foreach (var r in solids) for (int x = Mathf.CeilToInt(r.xMin - 0.5f); x + 0.5f <= r.xMax; x++) for (int z = Mathf.CeilToInt(r.yMin - 0.5f); z + 0.5f <= r.yMax; z++) { var c = new Vector2Int(x, z); Grid.Block(c); Dry.Block(c); }
            foreach (var r in Varos.Beds) for (int x = Mathf.FloorToInt(r.xMin); x < r.xMax; x++) for (int z = Mathf.FloorToInt(r.yMin); z < r.yMax; z++) Dry.Block(new Vector2Int(x, z));
            Grid.SetEdges(solids); Grid.ShutAcross(solids, 0.1f); Dry.SetEdges(solids); Dry.ShutAcross(solids, 0.1f);
            var (at, _) = Varos.Spots["south"]; FobSpawn = at; FobGate = at; entryAt = at; centerAt = at;
        }
    }
}
