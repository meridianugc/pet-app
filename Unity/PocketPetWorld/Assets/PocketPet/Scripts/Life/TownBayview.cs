using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Bayview Heights, the well-off streets in the gap east of Silver Bay: big houses (the Willow Heights
    /// house maker) up the north side of Summit Heights and both sides of Harbor View Lane, Bayview Drive
    /// between them, and the overlook at the top with coin telescopes looking back over the bay.
    /// A Place: Far is the houses, walls and trees; Near is the overlook's small parts and the yard clutter.
    public partial class Town
    {
        public const float BayviewX = 1662, HarborViewZ = 300, BayviewTop = 336;
        static readonly float[] BayviewWestX = { 1604, 1617.5f, 1631, 1644.5f };
        static readonly float[] BayviewEastX = { 1680, 1693.5f, 1707, 1720.5f, 1734 };
        static readonly HouseKind[] BayviewKinds = { HouseKind.Georgian, HouseKind.Mediterranean, HouseKind.Shingled, HouseKind.Stone, HouseKind.Farmhouse, HouseKind.Mediterranean, HouseKind.Georgian, HouseKind.Stone, HouseKind.Shingled };

        void BayviewRoads()
        {
            Roads.Add(new Road { Name = "Bayview Drive", Horizontal = false, At = BayviewX, From = BayStreetZ[4], To = BayviewTop, Width = 8 });
            Roads.Add(new Road { Name = "Harbor View Lane", Horizontal = true, At = HarborViewZ, From = 1596, To = 1744, Width = 8 });
            Places.Add(new PocketPet.Place { Id = "Bayview Heights", Area = Rect.MinMaxRect(1594, BayStreetZ[4] + 4, 1748, BayviewTop + 16), Far = BayviewFar, Near = BayviewNear });
        }

        IEnumerator BayviewFar(Transform holder)
        {
            var keep = root; root = holder; int n = 120;
            // (street z, north side?) runs: Summit Heights north side, Harbor View Lane south and north sides.
            foreach (var (z0, north) in new[] { (BayStreetZ[4], true), (HarborViewZ, false), (HarborViewZ, true) })
                foreach (var xs in new[] { BayviewWestX, BayviewEastX })
                {
                    float z = north ? z0 + 4.5f + 2 + 3.6f : z0 - 4.5f - 2 - 3.6f, back = north && z0 == HarborViewZ ? 14 : 10;
                    var kit = new Kit { Chart = true };
                    var fronts = OpenFronts(Rect.MinMaxRect(xs[0] - 7, north ? z - 3 : z - 10 - back, xs[xs.Length - 1] + 7, north ? z + 10 + back : z + 3));
                    for (int i = 0; i < xs.Length; i++, n++)
                    {
                        // A house at the corner of the ramp's pier line is left out.
                        if (xs[i] > 1710 && north && z0 == HarborViewZ) continue;
                        WillowLot(kit, fronts, V(xs[i], 0, z), north ? Vector3.back : Vector3.forward, BayviewKinds[(n * 7) % BayviewKinds.Length], n, 11.4f, 10, back, 3.4f);
                    }
                    CloseFronts(fronts, kit, "Bayview Heights " + n);
                    for (int i = 0; i + 1 < xs.Length; i++) if (i % 2 == 0) Tree(V((xs[i] + xs[i + 1]) / 2, 0, north ? z - 2.4f : z + 2.4f), 2.6f, 5.6f);
                    yield return null;
                }
            // Stone walls along the back of the Summit Heights lots and the overlook at the top of the drive.
            var k = new Kit { Chart = true }; var stone = Surf.Get("ashlar", "#B2A998", 0.7f); var cap = Surf.Get("concrete", "#CFC8BC", 0.7f);
            foreach (var (a, b) in new[] { (1597f, 1652f), (1672f, 1742f) })
            {
                k.Box(stone, V((a + b) / 2, 0.6f, BayviewTop - 1), V(b - a, 1.2f, 0.6f)); k.Box(cap, V((a + b) / 2, 1.25f, BayviewTop - 1), V(b - a + 0.1f, 0.1f, 0.75f));
                Solids.Add(Rect.MinMaxRect(a, BayviewTop - 1.3f, b, BayviewTop - 0.7f));
            }
            var deck = Rect.MinMaxRect(BayviewX - 14, BayviewTop, BayviewX + 14, BayviewTop + 12);
            Look.Ground(holder, deck, 0.02f, Surf.Get("slabs", "#B7AEA0"), "Bayview Overlook");
            k.Box(stone, V(BayviewX, 0.55f, deck.yMax), V(deck.width, 1.1f, 0.5f)); k.Box(cap, V(BayviewX, 1.15f, deck.yMax), V(deck.width + 0.1f, 0.1f, 0.65f));
            foreach (int e in new[] { -1, 1 }) { k.Box(stone, V(BayviewX + e * 14, 0.55f, deck.center.y), V(0.5f, 1.1f, deck.height)); k.Box(cap, V(BayviewX + e * 14, 1.15f, deck.center.y), V(0.65f, 0.1f, deck.height)); }
            k.Build(holder, "Bayview walls", true, true);
            Solids.Add(Rect.MinMaxRect(deck.xMin, deck.yMax - 0.3f, deck.xMax, deck.yMax + 0.3f));
            foreach (int e in new[] { -1, 1 }) Solids.Add(Rect.MinMaxRect(BayviewX + e * 14 - 0.3f, deck.yMin, BayviewX + e * 14 + 0.3f, deck.yMax));
            for (int i = 0; i < 3; i++) Bench(holder, V(BayviewX - 9 + i * 9, 0, deck.yMax - 2.2f), 0);
            foreach (int e in new[] { -1, 1 }) Tree(V(BayviewX + e * 11, 0, deck.yMin + 3), 3.0f, 6.4f);
            Sign(V(BayviewX + 6.5f, 1.8f, BayStreetZ[4] + 7), 0, "BAYVIEW HEIGHTS", "#24457A", 3.8f, 0.9f, holder);
            Pins.Add((new Vector2(BayviewX, HarborViewZ), Shapes.Hex("#24457A"), "Bayview Heights"));
            Pins.Add((new Vector2(BayviewX, deck.center.y), Shapes.Hex("#3E9AC8"), "Bayview Overlook"));
            root = keep;
        }

        IEnumerator BayviewNear(Transform holder)
        {
            var n = new Kit { Chart = true }; var steel = Shapes.Mat(Shapes.Hex("#2F3F4F"), 0.6f); var brass = Shapes.Mat(Shapes.Hex("#C9A24B"), 0.8f);
            // Coin telescopes on the overlook wall, pointed back over the bay.
            for (int i = 0; i < 3; i++)
            {
                var p = V(BayviewX - 8 + i * 8, 0, BayviewTop + 13.6f - 2.6f);
                n.Tube(steel, p, p + V(0, 1.1f, 0), 0.06f, 8); n.Box(steel, p + V(0, 1.2f, 0), V(0.32f, 0.3f, 0.3f));
                n.Tube(brass, p + V(0, 1.32f, 0.25f), p + V(0, 1.42f, -0.5f), 0.1f, 10, true, 0.08f);
                n.Tube(Shapes.Mat(Shapes.Hex("#111111"), 0.9f), p + V(0, 1.44f, -0.5f), p + V(0, 1.45f, -0.53f), 0.08f, 8);
            }
            yield return null;
            // Planters on the overlook, bins at the curbs.
            foreach (int e in new[] { -1, 1 }) { var p = V(BayviewX + e * 11, 0, BayviewTop + 1.6f); n.Box(Surf.Get("ashlar", "#B2A998", 0.7f), p + V(0, 0.35f, 0), V(1.6f, 0.7f, 1.6f)); n.Box(Pt("#3E2A1E", 0.2f), p + V(0, 0.72f, 0), V(1.4f, 0.05f, 1.4f)); }
            int lot = 0;
            foreach (var (z0, north) in new[] { (BayStreetZ[4], true), (HarborViewZ, false), (HarborViewZ, true) })
                foreach (var xs in new[] { BayviewWestX, BayviewEastX })
                    foreach (var x in xs)
                    {
                        lot++; float s = north ? 1 : -1;
                        var b = V(x + 3.6f, 0, z0 + s * 6.3f);
                        n.Box(Pt(lot % 2 == 0 ? "#2F5D3A" : "#3A3A3A", 0.4f), b + V(0, 0.5f, 0), V(0.6f, 1.0f, 0.7f)); n.Box(Pt(lot % 2 == 0 ? "#2F5D3A" : "#3A3A3A", 0.4f), b + V(0, 1.03f, -s * 0.03f), V(0.64f, 0.06f, 0.76f));
                    }
            n.Build(holder, "Bayview bits", true, true);
        }
    }
}
