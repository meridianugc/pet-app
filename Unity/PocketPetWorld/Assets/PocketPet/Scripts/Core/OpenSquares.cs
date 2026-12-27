using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Squares of rooms that furniture claimed although it only reaches a hand's width into them (the corner of a round
    /// belt, the gap beside a car lift): you'd stop there in thin air. Found by the "wallscanrooms" tour, which fails
    /// if a room gets a new one. Put something on one of these and its line has to go.
    public static class OpenSquares
    {
        static readonly (int x, int z)[] List =
        {
            // Level 4
            (8835, 2751), (8837, 2747), (8850, 2771), (8851, 2771), (8855, 2771), (8856, 2771),
            // Level 1
            (8218, 2755), (8228, 2755), (8238, 2755), (8248, 2755), (8258, 2755),
            // Level 5
            (9001, 2763), (9001, 2765), (9002, 2765), (9003, 2765), (9004, 2765), (9086, 2760), (9086, 2761), (9086, 2764), (9086, 2765), (9086, 2766),
            // Level 6
            (9245, 2737), (9246, 2737),
            // Level 7
            (9450, 2749), (9450, 2751), (9462, 2767), (9462, 2768), (9462, 2770), (9472, 2780), (9475, 2780), (9485, 2767),
            // Job mechanic
            (404, 2764), (404, 2767), (407, 2764), (407, 2767),
            // Lounge
            (521, 2705), (521, 2711),
            // Hideout
            (1012, 2738), (1013, 2738),
            // Business casino
            (4845, 2737), (4853, 2735), (4853, 2736), (4853, 2737), (4853, 2738), (4853, 2739), (4863, 2747),
            // Business eastgate
            (4893, 2731),
            // Business autobody
            (4923, 2738), (4926, 2734), (4926, 2735), (4926, 2738),
            // Business cinema
            (5055, 2738), (5055, 2739),
        };

        public static IEnumerable<Vector2Int> In(RectInt r) { foreach (var (x, z) in List) if (x >= r.xMin && x < r.xMax && z >= r.yMin && z < r.yMax) yield return new Vector2Int(x, z); }
    }
}
