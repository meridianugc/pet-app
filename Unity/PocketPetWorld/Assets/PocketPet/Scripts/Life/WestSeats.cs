using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Where somebody can sit or lie down out west: the makers of benches, cafe tables and beach things say so as they
    /// put them out (Seat), and LifeWestSitters.cs puts people there.
    public partial class Town
    {
        public enum Rest { Chair, Towel, Stand }
        public struct Seat { public Vector3 At; public float Yaw; public Rest How; }

        /// Who gets the seats of what is being made right now; null while nobody asks.
        static List<Seat> seating;
        /// A seat: the spot on the ground (or the top of the towel), the way they look, and how they rest. Heights are the seat's own.
        static void SeatAt(Vector3 at, float yaw, Rest how) => seating?.Add(new Seat { At = at, Yaw = yaw, How = how });

        /// Every seat within reach of p that stands there now, in the world.
        public void SeatsNear(Vector3 p, float reach, List<Seat> found)
        {
            void Take(Parcel s, List<Seat> seats, Vector3 shift)
            {
                if (s == null || !s.Ready || s.Root == null) return; float turn = s.Root.eulerAngles.y;
                foreach (var q in seats) { var at = s.Root.TransformPoint(q.At + shift); if (new Vector2(at.x - p.x, at.z - p.z).sqrMagnitude < reach * reach) found.Add(new Seat { At = at, Yaw = q.Yaw + turn, How = q.How }); }
            }
            foreach (var s in WestParcels) if (s.Seats.Count > 0) Take(s, s.Seats, Vector3.zero);
            foreach (var f in cityFronts) if (f.Seats.Count > 0 && f.Near != null && f.Ready) Take(f.Frame, f.Seats, f.Shift);
        }
    }
}
