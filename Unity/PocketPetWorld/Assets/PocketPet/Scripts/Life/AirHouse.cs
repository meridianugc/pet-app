using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// A building you walk straight into from the street, with floors above each other, stairs and glass you look out of:
    /// the terminal at Eastgate and its tower. No visuals in here, just the rules: where the floor is at every spot and
    /// height, and what stops you on each floor. You walk at y 0 like everywhere in town and only your body is lifted, the
    /// same as in the parking garages.
    public class AirHouse
    {
        /// A flat floor. Open is a hole in it: where the stairs come up.
        public struct Deck { public Rect R; public float Y; public Rect Open; }
        /// Stairs, or an escalator: y goes from Ya at A to Yb at B, along x or along z.
        public struct Flight { public Rect R; public bool AlongX; public float A, B, Ya, Yb; public float At(float x, float z) => Mathf.Lerp(Ya, Yb, Mathf.InverseLerp(A, B, AlongX ? x : z)); }
        /// Something that stops you, from one height to another.
        public struct Wall { public Rect R; public float Y0, Y1; }
        /// Stairs that wind round a post. They climb Rise in a full turn, starting at the angle A0 (degrees, 0 is north, clockwise).
        public class Winding
        {
            public Vector2 C; public float R0, R1, Y0, Y1, Rise, A0;
            public float Turn(float x, float z) => Mathf.Repeat(Mathf.Atan2(x - C.x, z - C.y) * Mathf.Rad2Deg - A0, 360) / 360;
            public bool Over(float x, float z) { float d = new Vector2(x - C.x, z - C.y).sqrMagnitude; return d >= R0 * R0 && d <= R1 * R1; }
        }
        /// A round floor with a gap where winding stairs come up: from the angle GapA over GapW degrees, out to GapR.
        public class Round { public Vector2 C; public float R, Y, GapA, GapW, GapR; }

        public static readonly List<AirHouse> All = new List<AirHouse>();
        public string Name;
        public readonly List<Rect> Areas = new List<Rect>();
        public readonly List<Deck> Decks = new List<Deck>();
        public readonly List<Flight> Flights = new List<Flight>();
        public readonly List<Wall> Walls = new List<Wall>();
        public Winding Stairs; public Round Top;
        /// Round walls and other odd ones: is the spot (at this height) shut?
        public System.Func<Vector2, float, bool> Shut;

        /// How high you can step up without noticing, and how far down.
        const float Step = 0.7f, Fall = 0.9f;

        public static AirHouse At(float x, float z) { var q = new Vector2(x, z); for (int i = 0; i < All.Count; i++) { var h = All[i]; for (int j = 0; j < h.Areas.Count; j++) if (h.Areas[j].Contains(q)) return h; } return null; }
        public static AirHouse At(Vector3 p) => At(p.x, p.z);

        public void Solid(float x0, float z0, float x1, float z1, float y0, float y1) => Walls.Add(new Wall { R = Rect.MinMaxRect(Mathf.Min(x0, x1), Mathf.Min(z0, z1), Mathf.Max(x0, x1), Mathf.Max(z0, z1)), Y0 = y0, Y1 = y1 });
        public void Floor(float x0, float z0, float x1, float z1, float y, Rect open = default) => Decks.Add(new Deck { R = Rect.MinMaxRect(x0, z0, x1, z1), Y = y, Open = open });

        /// Every floor over and under this spot.
        IEnumerable<float> Floors(float x, float z)
        {
            var q = new Vector2(x, z);
            foreach (var d in Decks) if (d.R.Contains(q) && !(d.Open.width > 0 && d.Open.Contains(q))) yield return d.Y;
            foreach (var f in Flights) if (f.R.Contains(q)) yield return f.At(x, z);
            if (Stairs != null && Stairs.Over(x, z)) { float t = Stairs.Turn(x, z); for (int n = 0; n < 40; n++) { float y = Stairs.Y0 + (n + t) * Stairs.Rise; if (y > Stairs.Y1 + 0.01f) break; yield return y; } }
            if (Top != null) { var o = q - Top.C; float r = o.magnitude; if (r <= Top.R && !(r < Top.GapR && Mathf.Repeat(Mathf.Atan2(o.x, o.y) * Mathf.Rad2Deg - Top.GapA, 360) < Top.GapW)) yield return Top.Y; }
        }

        /// The floor you'd be on at (x, z) coming from this height.
        public float GroundY(float x, float z, float from)
        {
            float best = -1, low = float.MaxValue; foreach (var y in Floors(x, z)) { if (y <= from + Step && y > best) best = y; low = Mathf.Min(low, y); }
            return best >= 0 ? best : low < 999 ? low : 0;
        }

        /// The first floor over your head, less its thickness.
        public float CeilingAt(float x, float z, float feet)
        {
            float c = float.MaxValue; foreach (var y in Floors(x, z)) if (y > feet + 1.6f) c = Mathf.Min(c, y - 0.4f); return c;
        }

        bool Hits(float x, float z, float y)
        {
            var q = new Vector2(x, z); foreach (var w in Walls) if (y + 0.35f < w.Y1 && y + 1.7f > w.Y0 && w.R.Contains(q)) return true;
            return Shut != null && Shut(q, y);
        }

        /// Whether something stops you going from one spot to the next at this height. Already inside something, you can always leave.
        public bool Stops(Vector3 from, Vector3 to, float y)
        {
            float next = GroundY(to.x, to.z, y); if (next < y - Fall || next > y + Step + 0.05f) return true;
            const float Pad = 0.22f; bool Any(Vector3 p, float h) => Hits(p.x, p.z, h) || Hits(p.x - Pad, p.z, h) || Hits(p.x + Pad, p.z, h) || Hits(p.x, p.z - Pad, h) || Hits(p.x, p.z + Pad, h);
            return Any(to, next) && !Any(from, y);
        }

        /// Only as far back as the first wall, floor or ceiling between you and the camera.
        public static Vector3 CameraFit(Vector3 feet, Vector3 look, Vector3 cam)
        {
            var h = At(feet); if (h == null) return cam; const int N = 16; var last = look;
            for (int i = 1; i <= N; i++)
            {
                var p = Vector3.Lerp(look, cam, i / (float)N); bool shut = false; foreach (var w in h.Walls) if (p.y > w.Y0 && p.y < w.Y1 && w.R.width + w.R.height > 1.5f && w.R.Contains(new Vector2(p.x, p.z))) { shut = true; break; }
                if (!shut && h.Shut != null && h.Shut(new Vector2(p.x, p.z), p.y - 1)) shut = true;
                if (shut || p.y > h.CeilingAt(p.x, p.z, feet.y) - 0.1f || At(p) == h && p.y < h.GroundY(p.x, p.z, feet.y) + 0.3f) return last; last = p;
            }
            return cam;
        }
    }
}
