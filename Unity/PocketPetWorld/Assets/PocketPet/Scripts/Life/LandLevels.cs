using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Places abroad with more than one level: a pier over the beach, a bridge over a highway, a tunnel under a
    /// street. The ground is one height per spot; decks and tunnel floors lie over and under it. Which one you're
    /// on follows from the height you're at now, so nobody drops through a bridge or pops up through a tunnel roof.
    public static partial class Abroad
    {
        /// A road or floor of its own height: its middle line in the world, how far it reaches to either side, and
        /// for a tunnel how high its ceiling is (0 = open to the sky).
        public class Deck
        {
            public string Name; public float Half, Roof;
            /// Solid under it (a wall-walk, a rampart), so nobody is ever below: the wall scan looks from its top.
            public bool Fill; public List<Vector2> Shape;
            /// A beach that goes on down under the sea, however low the sea is: you wade.
            public bool Beach;
            public bool Solidly(float x, float z)
            {
                if (!Fill) return false; if (Shape == null) return true; bool on = false; for (int i = 0, j = Shape.Count - 1; i < Shape.Count; j = i++) if (Shape[i].y > z != Shape[j].y > z && x < (Shape[j].x - Shape[i].x) * (z - Shape[i].y) / (Shape[j].y - Shape[i].y) + Shape[i].x) on = !on; return on;
            }
            public readonly List<Vector3> P = new List<Vector3>(); public readonly List<float> S = new List<float>();
            public Rect Box;
            public float Len => S[S.Count - 1];

            public Deck Close()
            {
                S.Clear(); float s = 0, x0 = 1e9f, z0 = 1e9f, x1 = -1e9f, z1 = -1e9f;
                for (int i = 0; i < P.Count; i++)
                {
                    if (i > 0) s += new Vector2(P[i].x - P[i - 1].x, P[i].z - P[i - 1].z).magnitude;
                    S.Add(s); x0 = Mathf.Min(x0, P[i].x); x1 = Mathf.Max(x1, P[i].x); z0 = Mathf.Min(z0, P[i].z); z1 = Mathf.Max(z1, P[i].z);
                }
                Box = Rect.MinMaxRect(x0 - Half - 1, z0 - Half - 1, x1 + Half + 1, z1 + Half + 1);
                return this;
            }

            /// Is (x, z) on it? lat = metres right of the middle line, s = metres along, y = its height there.
            public bool Over(float x, float z, out float lat, out float s, out float y, float pad = 0)
            {
                lat = s = y = 0; if (x < Box.xMin - pad || x > Box.xMax + pad || z < Box.yMin - pad || z > Box.yMax + pad) return false;
                float best = 1e12f; bool past = false;
                for (int i = 0; i + 1 < P.Count; i++)
                {
                    float ax = P[i + 1].x - P[i].x, az = P[i + 1].z - P[i].z, l2 = Mathf.Max(ax * ax + az * az, 1e-6f), raw = ((x - P[i].x) * ax + (z - P[i].z) * az) / l2, t = Mathf.Clamp01(raw);
                    float dx = x - P[i].x - ax * t, dz = z - P[i].z - az * t, d = dx * dx + dz * dz; if (d >= best) continue;
                    float l = Mathf.Sqrt(l2); best = d; lat = (dx * az - dz * ax) / l; s = S[i] + t * l; y = Mathf.Lerp(P[i].y, P[i + 1].y, t);
                    past = i == 0 && raw * l < -pad || i + 2 == P.Count && (raw - 1) * l > pad;
                }
                return !past && best <= (Half + pad) * (Half + pad);
            }
        }

        const float StepUp = 1.3f;      // what you roll or step up onto from below

        /// The height of the player's feet abroad: which level they're on.
        public static float Feet { get => feetAt; set { if (FeetWatch != null && value < feetAt - 3) FeetWatch(feetAt.ToString("0.0") + " to " + value.ToString("0.0") + ": " + new System.Diagnostics.StackTrace(1, false).ToString().Replace("\n", " < ")); feetAt = value; } }
        static float feetAt;
        /// For the test tours: told who takes your feet down more than three meters at once.
        public static System.Action<string> FeetWatch;

        /// The floor at (x, z) for someone at height fromY: the highest one they could be standing on, or the lowest
        /// there is when they're under all of them.
        public static float Level(float x, float z, float fromY)
        {
            float ground = H(x, z); var l = z > -5000 ? null : At(new Vector2(x, z)); if (l != null) foreach (var (r, y) in l.Piers) if (y > ground && r.Contains(new Vector2(x, z))) ground = y;
            if (l == null || l.Decks.Count == 0) return ground;
            float best = -1e9f, low = ground; if (ground <= fromY + StepUp) best = ground;
            foreach (var d in l.Decks)
            {
                if (!d.Over(x, z, out _, out _, out float y)) continue;
                low = Mathf.Min(low, y); if (y <= fromY + StepUp && y > best) best = y;
            }
            return best > -1e8f ? best : low;
        }

        /// Up on a deck (or down in a tunnel) at about height y?
        public static bool OnDeck(Vector2 q, float y)
        {
            var l = At(q); if (l == null) return false;
            foreach (var d in l.Decks) if (d.Over(q.x, q.y, out _, out _, out float h) && Mathf.Abs(h - y) < 1.6f) return true;
            return false;
        }

        /// The tunnel around someone at p, or null.
        public static Deck TunnelAt(Vector3 p, float pad = 0)
        {
            var l = p.z > -5000 ? null : At(p); if (l == null) return null;
            foreach (var d in l.Decks) if (d.Roof > 0 && d.Over(p.x, p.z, out _, out _, out float y, pad) && p.y > y - 1.5f && p.y < y + d.Roof) return d;
            return null;
        }

        /// Can a walker go from one spot to the next? Stops at cliffs, the sides of bridges and tunnel walls.
        public static bool StepsTo(Vector3 from, Vector3 to, float feet)
        {
            var l = At(to); if (l == null) return false; if (l.Decks.Count == 0) return true;
            var way = to - from; way.y = 0; float d = way.magnitude; if (d > 4) return true;        // put somewhere, not walking
            if (d < 1e-4f) return true;
            var far = from + way / d * Mathf.Max(d, 0.6f); d = Mathf.Max(d, 0.6f);
            return Mathf.Abs(Level(far.x, far.z, feet) - feet) < 0.35f + 0.8f * d;
        }

        /// The same for a car, whose nose is a couple of metres ahead of its middle.
        public static bool DropsAt(Vector3 here, Vector3 there)
        {
            var l = At(here); if (l == null || l.Decks.Count == 0) return false;
            float d = new Vector2(there.x - here.x, there.z - here.z).magnitude;
            return Mathf.Abs(Level(there.x, there.z, here.y) - here.y) > 0.6f + 0.5f * d;
        }

        /// The chase camera stays inside a tunnel with the car.
        public static Vector3 TubeFit(Vector3 car, Vector3 cam)
        {
            var t = TunnelAt(car); if (t == null || !t.Over(cam.x, cam.z, out float lat, out float s, out float y, 30)) return cam;
            float lim = t.Half - 1; int i = 0; while (i + 2 < t.P.Count && t.S[i + 1] < s) i++;
            var dir = t.P[i + 1] - t.P[i]; dir.y = 0; dir.Normalize();
            if (Mathf.Abs(lat) > lim) { float back = Mathf.Sign(lat) * (Mathf.Abs(lat) - lim); cam -= new Vector3(dir.z, 0, -dir.x) * back; }
            cam.y = Mathf.Clamp(cam.y, y + 0.8f, y + t.Roof - 0.9f);
            return cam;
        }
    }
}
