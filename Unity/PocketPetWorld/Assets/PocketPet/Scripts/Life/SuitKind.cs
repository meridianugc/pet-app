using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What the save keeps about your suits.
    [System.Serializable]
    public class SuitSave
    {
        public int worn = 1;                                // the one you put on last
        public List<int> built = new List<int> { 1 };       // the ones that are real; the rest are drawings
        public List<string> paints = new List<string>();    // "suit|part|color", for what you've sprayed
        public bool flown;                                  // you've had one on
        public int next = 7;                                // the mission you're up to, once you're out of the mine
    }

    /// One of the eight, counted as in the lab: what it looks like and what it does better or worse than the Saltfire.
    public class SuitKind
    {
        public string Name, Id;
        /// Metres a second: flat out, and at the bottom of a dive. Plunge is how much of a dive turns into speed.
        public float Top = 90, Dive = 112, Plunge = 30, Quick = 1;
        /// How much of a hit gets through its plates, and how much the cell cools in a dive.
        public float Thin = 1, DiveCools;
        public string Model => "bl-" + Id; public string Sheet => "PocketPet/Suit/" + Id;

        static readonly SuitKind[] all =
        {
            null,
            new SuitKind { Name = "The Saltfire", Id = "saltfire" },
            // Built for one thing. Flat out it's a third faster, and the longer it falls the faster and cooler it gets.
            new SuitKind { Name = "Sunchaser", Id = "sunchaser", Top = 122, Dive = 176, Plunge = 56, Quick = 1.35f, Thin = 1.7f, DiveCools = 0.05f },
            null, null, null, null, null,
        };
        public static SuitKind Of(int i) => i > 0 && i < all.Length && all[i] != null ? all[i] : all[1];
        /// There's more to it than a drawing.
        public static bool Real(int i) => i > 0 && i < all.Length && all[i] != null;
    }
}
