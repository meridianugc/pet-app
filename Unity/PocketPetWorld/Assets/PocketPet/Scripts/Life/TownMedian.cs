using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The concrete center barriers down the middle of the highways, as real walls for the car
    /// you drive. They used to be thin 0.6 m boxes tested at one point on the car's nose, so the
    /// car's body sank a metre into the barrier, jittered against it and now and then slipped
    /// through. Now the whole side of the car stays clear of the barrier and slides along it.
    public partial class Town
    {
        public class Median
        {
            public Road R;
            public float S0, S1;   // where it runs along the road
            public float Half;     // half its thickness
            public bool Raised;    // on a deck or a hill: it rides at DeckOn height
        }

        public readonly List<Median> Medians = new List<Median>();
        /// The ground dividers are also walking obstacles in Solids; the car uses MedianKeep instead.
        public readonly HashSet<Rect> MedianRects = new HashSet<Rect>();

        void AddMedian(Road r, float s0, float s1, float half, bool raised)
        {
            if (s1 - s0 > 0.1f) Medians.Add(new Median { R = r, S0 = s0, S1 = s1, Half = half, Raised = raised });
        }

        void AddGroundMedian(Road r, float s0, float s1, float half, Rect solid)
        {
            AddMedian(r, s0, s1, half, false);
            Solids.Add(solid);
            MedianRects.Add(solid);
        }

        /// Keeps a car of half-width 'half' moving from 'from' to 'to' on its own side of any
        /// center barrier. Returns true when the barrier stopped or bent the move: 'to' is then
        /// the corrected spot and 'normal' points from the barrier toward the car (flat). Running
        /// into the blunt end of a barrier sends the car back to 'from', with the normal facing
        /// back along the road. It keeps no state, so it can be called any number of times a frame.
        public bool MedianKeep(Vector3 from, ref Vector3 to, float half, out Vector3 normal)
        {
            normal = Vector3.zero;
            bool hit = false;
            foreach (var m in Medians)
            {
                var r = m.R;
                float s = S(r, to);
                if (s < m.S0 - 0.3f || s > m.S1 + 0.3f) continue;
                float lt = Lat(r, to);
                if (Mathf.Abs(lt) > r.Width / 2 + 1) continue;
                // Only a barrier at the car's level: the one on the deck you're on, or on the ground under it.
                float floor = m.Raised ? DeckOn(r, Mathf.Clamp(s, m.S0, m.S1)) : 0;
                if (to.y < floor - 0.8f || to.y > floor + 1.6f) continue;
                float clear = m.Half + half;
                if (Mathf.Abs(lt) >= clear) continue;
                float lf = Lat(r, from), sf = S(r, from);
                var across = r.Horizontal ? Vector3.forward : Vector3.right;
                if ((sf < m.S0 || sf > m.S1) && Mathf.Abs(lf) < clear)
                {
                    // Head-on into the end of the barrier.
                    var back = (r.Horizontal ? Vector3.right : Vector3.forward) * Mathf.Sign(sf < m.S0 ? -1 : 1);
                    to = from; normal = back;
                    return true;
                }
                float side = Mathf.Abs(lf) > 0.02f ? Mathf.Sign(lf) : Mathf.Sign(lt == 0 ? 1 : lt);
                // Push out to the barrier's face; a car already sunk into it (left from an older
                // save, a teleport) eases out instead of popping across.
                float want = Mathf.Max(side * lt, Mathf.Min(clear, side * lf + 0.15f));
                if (want <= side * lt + 1e-4f) continue;
                to += across * (side * want - lt);
                normal = across * side;
                hit = true;
            }
            return hit;
        }
    }
}
