using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The roofs and fire escapes you can stand on, and the ladders and stairs that lead up to them. A deck is a flat
    /// place above the street with its own edges; while you're on one, that's all your feet know about (Town.StepOk).
    /// Up there you really are that high (your y), unlike in a parking garage or on a hill.
    public static class Rooftops
    {
        public class Deck
        {
            public Rect Area;                                   // where your feet can go
            public float Y, Wall;                               // how high it is, and how tall the wall or rail round it is
            public readonly List<Rect> Blocks = new List<Rect>();       // machines, tanks, chimneys

            /// Not filed by hand: what's under you is looked up in RoofMap, and Y goes up and down with it.
            public bool Mapped;

            /// Its edges are right as they are, and whoever filed it asks whether you're still on it: a ferry, a lift, a
            /// wheel, the roofs of the cities abroad. Never swapped for what's seen from above, or you'd be off the ferry at sea.
            public bool Kept;

            public bool Open(Vector3 p)
            {
                if (Mapped) return RoofMap.Open(p, Y);
                var q = new Vector2(p.x, p.z);
                if (!Area.Contains(q)) return false;
                foreach (var b in Blocks) if (b.Contains(q)) return false;
                return true;
            }
        }

        /// A ladder, or a flight of stairs too steep to walk.
        public class Climb
        {
            public Vector3 A, B;                // your feet at the bottom and at the top of it
            public Vector3 Foot, Land;          // where you stand before getting on, and after getting off at the top
            public float Yaw;                   // the way you face on it
            public Deck Low, High;              // what it stands on (null: the ground), and what it leads to
            public bool Stairs;
            /// A wide stair that starts by itself when you walk toward it.
            public bool Walk;
            public bool End;                    // nothing at the top: you hold on up there and come down again
            public bool Dip;                    // down a quay to the water: you get on at the top and hold on at the bottom
            public bool Finds;                  // up the side of a building: the roof at the top is found when you get there (RoofMap)
            public string Into;                 // a pool's: it gets you into the pool with this name instead
            /// One flight of a long stair: you go straight on into the next one, up or down. Only the first and last are in Climbs.
            public Climb Next, Prev;
            GameObject owner; bool owned;
            /// What it's part of, for one in a room that comes and goes.
            public GameObject Owner { set { owner = value; owned = true; } }
            public bool Gone => owned && (owner == null || !owner.activeInHierarchy);
            public float Long => (B - A).magnitude;
        }

        public static readonly List<Deck> Decks = new List<Deck>();
        public static readonly List<Climb> Climbs = new List<Climb>();
        /// The one you're standing on. Null: the ground, or a room.
        public static Deck On;

        /// Any roof, ledge or machine nobody filed by hand, wherever you are.
        public static readonly Deck Found = new Deck { Mapped = true, Wall = 0.2f };

        public static void Clear() { Decks.Clear(); Climbs.Clear(); On = null; Aloft = false; RoofMap.Forget(); }

        /// Does a way up or down that belongs to this deck start where you're standing?
        public static bool Reaches(Climb c, bool top, Deck on)
        {
            var deck = top ? c.High : c.Low;
            if (on == null || !on.Mapped) return deck == on && !(top && c.Finds);
            float y = deck != null ? deck.Y : top && c.Finds ? c.B.y : -99;
            return Mathf.Abs(y - on.Y) < 1.6f;
        }

        /// Between two flights: a level nobody ever stands on.
        static readonly Deck nowhere = new Deck { Y = -9999 };
        /// A long stair through these points, from low (null: the ground) to high. You walk into either end and keep going.
        public static void Flights(List<Vector3> way, Deck low, Deck high, GameObject owner)
        {
            Climb last = null, first = null;
            for (int i = 0; i + 1 < way.Count; i++)
            {
                var d = way[i + 1] - way[i]; d.y = 0; var c = new Climb { A = way[i], B = way[i + 1], Foot = way[i], Land = way[i + 1], Yaw = Quaternion.LookRotation(d).eulerAngles.y, Stairs = true, Walk = true, Low = nowhere, High = nowhere, Owner = owner, Prev = last };
                if (last != null) last.Next = c; else { first = c; c.Low = low; } last = c;
            }
            last.High = high; Add(first); if (last != first) Add(last);
        }

        /// Put a ladder in the game. A place that's built again replaces its old one.
        public static void Add(Climb c)
        {
            for (int i = Climbs.Count - 1; i >= 0; i--) if ((Climbs[i].A - c.A).sqrMagnitude < 0.0025f && (Climbs[i].B - c.B).sqrMagnitude < 0.0025f) Climbs.RemoveAt(i);
            Climbs.Add(c);
        }

        /// You're on a ladder or a roof: your y is your real height, so nothing lifts or sinks you onto the ground.
        public static bool Aloft;

        public static Deck Add(Rect area, float y, float wall)
        {
            var d = new Deck { Area = area, Y = y, Wall = wall, Kept = area.xMax < -90000 };
            Decks.Add(d);
            return d;
        }

        public static void Block(Deck d, float x, float z, float w, float deep)
        {
            const float body = 0.25f;
            d.Blocks.Add(new Rect(x - w / 2 - body, z - deep / 2 - body, w + body * 2, deep + body * 2));
        }

        /// The deck under this spot, near this height.
        public static Deck At(Vector3 p, float y, float within = 0.6f)
        {
            foreach (var d in Decks) if (Mathf.Abs(d.Y - y) < within && d.Area.Contains(new Vector2(p.x, p.z))) return d;
            return null;
        }

        /// Coming down here from up at y: which deck you'd land on, or null for the ground.
        public static Deck Under(Vector3 p, float y)
        {
            Deck best = null;
            foreach (var d in Decks) if (d.Y <= y && (best == null || d.Y > best.Y) && d.Open(p)) best = d;
            return best;
        }
    }
}
