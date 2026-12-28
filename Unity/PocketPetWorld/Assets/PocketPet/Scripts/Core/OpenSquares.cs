using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Squares of rooms that furniture claimed although it only reaches a hand's width into them (the corner of a round
    /// belt, the gap beside a car lift): you'd stop there in thin air. Found by the "wallscanrooms" tour, which fails
    /// if a room gets a new one. Put something on one of these and its line has to go.
    /// Never list a square of the towers here: every floor of every tower shares the same squares (use Grid.Free there).
    public static class OpenSquares
    {
        /// The list is written for rooms that start at z 2700; Workplace.Lift says where they start today.
        const int Moved = (int)Workplace.Lift - 2700;

        static readonly (int x, int z)[] List =
        {
            // The great hall: beside the security gates
            (5230, 2796), (5238, 2796), (5246, 2796),
            // Level 2
            (8406, 2771),
            // Level 3
            (8642, 2763),
            // Job army
            (4003, 2913), (4001, 2919), (4025, 2930), (4024, 2931),
            // Bowling
            (861, 2739), (864, 2739), (865, 2739), (884, 2745),
            // Level 4
            (8851, 2772), (8855, 2772), (8856, 2772), (8835, 2751), (8837, 2747), (8850, 2771), (8851, 2771), (8855, 2771), (8856, 2771),
            // Level 1
            (8218, 2755), (8228, 2755), (8238, 2755), (8248, 2755), (8258, 2755),
            // Level 5
            (9000, 2763), (9000, 2764), (9000, 2765), (9001, 2763), (9001, 2764), (9001, 2765), (9002, 2765), (9003, 2765), (9004, 2765), (9086, 2760), (9086, 2761), (9086, 2764), (9086, 2765), (9086, 2766),
            // Level 6
            (9245, 2737), (9246, 2737),
            // Level 7
            (9450, 2749), (9450, 2751), (9462, 2767), (9462, 2768), (9462, 2770), (9472, 2780), (9475, 2780), (9485, 2767),
            // Level 8
            (9648, 2744), (9648, 2746), (9674, 2746), (9677, 2743), (9677, 2754),
            // Job mechanic
            (404, 2764), (404, 2767), (407, 2764), (407, 2767),
            // Hideout
            (1012, 2738), (1013, 2738),
            // Business casino
            (4845, 2737), (4846, 2737), (4847, 2737), (4848, 2737), (4849, 2737), (4850, 2737), (4851, 2737), (4852, 2737), (4853, 2735), (4853, 2736), (4853, 2737), (4853, 2738), (4853, 2739), (4863, 2747),
            // Business eastgate
            (4893, 2731),
            // Business autobody
            (4923, 2738), (4926, 2734), (4926, 2735), (4926, 2738),
            // Business cinema
            (5055, 2738), (5055, 2739),
            // The prison yard: beside the bar of the bench press
            (797, 2792),
            // Spark Lab: the paper on the floor of the two photo sets
            (4901, 2736), (4901, 2737), (4901, 2738), (4914, 2740), (4915, 2740), (4916, 2740),
            // The small Deep Line station: where the train's doors stop
            (7661, 2737), (7662, 2737),
        };

        public static IEnumerable<Vector2Int> In(RectInt r) { foreach (var (x, at) in List) { int z = at + Moved; if (x >= r.xMin && x < r.xMax && z >= r.yMin && z < r.yMax) yield return new Vector2Int(x, z); } }
    }
}
