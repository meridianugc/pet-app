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
        public List<string> fitted = new List<string>();    // "suit|part", for what's bolted on
        public bool flown;                                  // you've had one on
        public int next = 7;                                // the mission you're up to, once you're out of the mine
        public int calls, helped;                           // after the story: calls answered, and people carried
        public bool mochi;                                  // Mochi has a helmet too
        public List<string> laps = new List<string>();      // "course|seconds", your best round each sky race
        public List<string> lines = new List<string>();     // "course|x,y,z,...", the way you flew it, twice a second
    }

    /// One of the eight, counted as in the lab: what it looks like and what it does better or worse than the Saltfire.
    public class SuitKind
    {
        public string Name, Id;
        /// Metres a second: flat out, and at the bottom of a dive. Plunge is how much of a dive turns into speed.
        public float Top = 90, Dive = 112, Plunge = 30, Quick = 1;
        /// How much of a hit gets through its plates, and how much the cell cools in a dive.
        public float Thin = 1, DiveCools;
        /// How fast the cell heats, and how many Splinters it carries.
        public float Warm = 1; public int Splinters = 12;
        /// Its jets go out when you ask, and it glides without a sound. Cameras look straight through it; there's no room for a Lance.
        public bool Hush;
        /// How big it stands next to the others, and one that walks and jumps rather than flies: nobody lifts what it lifts.
        public float Big = 1; public bool Heavy;
        /// Made for the snow: cold air keeps its cell cool, and desert air does the opposite.
        public bool Snow;
        /// Made for the water, and clumsy anywhere else.
        public bool Swims;
        /// Somebody else's: no salt cell, a cold white light.
        public bool Cold;
        /// It can let go of all its heat at once, as light.
        public bool Dawn;
        /// There's no room on it for anything you'd bolt on.
        public bool Bare;
        public string Model => "bl-" + Id; public string Sheet => "PocketPet/Suit/" + Id;

        static readonly SuitKind[] all =
        {
            null,
            new SuitKind { Name = "The Saltfire", Id = "saltfire" },
            // Built for one thing. Flat out it's a third faster, and the longer it falls the faster and cooler it gets.
            new SuitKind { Name = "Sunchaser", Id = "sunchaser", Top = 122, Dive = 176, Plunge = 56, Quick = 1.35f, Thin = 1.7f, DiveCools = 0.05f },
            // It carries next to nothing and it can go out like a lamp.
            new SuitKind { Name = "Blackout", Id = "blackout", Top = 84, Dive = 104, Quick = 1.1f, Thin = 1.25f, Splinters = 4, Hush = true },
            // A cell with more metal round it to cool. In the mountains it hardly gets warm at all; in the desert it cooks.
            new SuitKind { Name = "Frostline", Id = "frostline", Top = 88, Dive = 110, Snow = true, Thin = 0.9f, Splinters = 10 },
            // You climb into this one. It doesn't fly, it lands.
            new SuitKind { Name = "Anvil", Id = "anvil", Top = 30, Dive = 40, Quick = 0.8f, Thin = 0.38f, Warm = 1.15f, Splinters = 24, Big = 1.9f, Heavy = true, Bare = true },
            // A bell for a helmet, fins on its feet, and torpedoes instead of Splinters. On land it's a wardrobe.
            new SuitKind { Name = "Undertow", Id = "undertow", Top = 46, Dive = 60, Quick = 0.5f, Thin = 0.72f, Splinters = 10, Swims = true, Bare = true },
            // The last one, made out of pieces of all the others. What it soaks up it can give back.
            new SuitKind { Name = "Daybreak", Id = "daybreak", Top = 112, Dive = 150, Plunge = 46, Quick = 1.3f, Thin = 0.62f, DiveCools = 0.03f, Splinters = 18, Dawn = true, Bare = true },
            // The other one. It isn't yours: nothing in the lab ever counts this far.
            new SuitKind { Name = "Hollow", Id = "hollow", Top = 98, Dive = 130, Quick = 1.4f, Bare = true, Cold = true },
        };
        public static SuitKind Of(int i) => i > 0 && i < all.Length && all[i] != null ? all[i] : all[1];
        public SuitKind Copy() => (SuitKind)MemberwiseClone();
        /// There's more to it than a drawing.
        public static bool Real(int i) => i > 0 && i < all.Length && all[i] != null;
    }

    /// Something you can bolt onto any of the suits (Tools/blender/suit/extras.py). Each is good for one thing and costs a little of another.
    public class SuitPart
    {
        public string Id, Name, Good, Bad; public string[] Shapes; public System.Action<SuitKind> Does; public Vector3 Lift;
        public static readonly SuitPart[] All =
        {
            new SuitPart { Id = "cells", Name = "Hip cells", Good = "Heats up a third slower", Bad = "a little less nimble", Shapes = new[] { "CellL>ThighL", "CellR>ThighR" }, Lift = new Vector3(0, 0.62f, 0), Does = k => { k.Warm *= 0.66f; k.Quick *= 0.92f; } },
            new SuitPart { Id = "racks", Name = "Shoulder racks", Good = "Twice the Splinters", Bad = "a little slower", Shapes = new[] { "RackL>ShoulderL", "RackR>ShoulderR" }, Lift = new Vector3(0, -0.28f, 0), Does = k => { k.Splinters *= 2; k.Top *= 0.96f; } },
            new SuitPart { Id = "burners", Name = "Calf burners", Good = "Faster, and quicker off the mark", Bad = "runs hotter", Shapes = new[] { "BurnL>ShinL", "BurnR>ShinR" }, Lift = new Vector3(0, 1.02f, 0), Does = k => { k.Top *= 1.15f; k.Dive *= 1.08f; k.Quick *= 1.2f; k.Warm *= 1.2f; } },
            new SuitPart { Id = "slabs", Name = "Heavy plates", Good = "Takes nearly twice the beating", Bad = "slower", Shapes = new[] { "Slab>Chest", "SlabL>ThighL", "SlabR>ThighR" }, Lift = new Vector3(0, 0.28f, 0), Does = k => { k.Thin *= 0.55f; k.Top *= 0.9f; k.Quick *= 0.9f; } },
        };
        public static SuitPart Of(string id) => System.Array.Find(All, p => p.Id == id);
    }
}
