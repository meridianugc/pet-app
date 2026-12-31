using UnityEngine;

namespace PocketPet
{
    /// What it's like up here: how high everything around you is, seen from straight above (GunProbe) in squares of
    /// 12 cm. Any roof in the game can be stood on this way, as it's really drawn: its slope, its edges, the wall round
    /// it and the machines on it. It's looked at again as you move.
    public static class RoofMap
    {
        const int N = 192;
        const float Half = 12, Over = 14, Under = 34, Cell = Half * 2 / N;
        /// Up a step this high while you walk, and off the edge of anything lower than that.
        public const float Step = 0.45f;
        const float Deep = -9999, Shut = 9999;

        static float[] high;
        static Vector3 mid; static float takenAt = -99, askedAt = -99; static int turn;

        public static void Forget() { high = null; takenAt = askedAt = -99; turn++; }

        /// Is there a picture that reaches at least this far round p, not older than this?
        public static bool Knows(Vector3 p, float round = 1, float old = 6) => high != null && Time.time - takenAt < old && Mathf.Abs(p.x - mid.x) < Half - round && Mathf.Abs(p.z - mid.z) < Half - round && Mathf.Abs(p.y - mid.y) < 10;

        /// Keeps the picture fresh round p (its y is the height of your feet).
        public static void Look(Vector3 p, bool still = false)
        {
            if (Time.time - askedAt < 0.25f || askedAt > takenAt && Time.time - askedAt < 1) return;
            if (Knows(p, 8, still ? 4 : 1.2f)) return;
            int mine = ++turn; var at = p; float now = Time.time;
            if (!GunProbe.FromAbove(p, Half, p.y + Over, p.y - Under, look =>
            {
                if (mine != turn) return;
                var h = look.Far; float top = look.Origin.y;
                for (int i = 0; i < h.Length; i++) h[i] = h[i] < 0 ? Deep : top - h[i];
                // A tower taller than the picture starts inside it, and from in there it looks like open air.
                if (WarCity.Here != null) { var c = WarCity.Here; for (int i = 0; i < c.Solids.Count; i++) TallOne(c.Solids[i], c.Tops[i]); }
                else if (Town.I != null) foreach (var (foot, roof) in Town.I.Roofs) TallOne(foot, roof);
                void TallOne(Rect foot, float roof)
                {
                    if (roof < top - 0.5f || foot.xMax < at.x - Half || foot.xMin > at.x + Half || foot.yMax < at.z - Half || foot.yMin > at.z + Half) return;
                    int x0 = Mathf.Clamp(Mathf.FloorToInt((foot.xMin - at.x + Half) / Cell), 0, N), x1 = Mathf.Clamp(Mathf.CeilToInt((foot.xMax - at.x + Half) / Cell), 0, N);
                    int z0 = Mathf.Clamp(Mathf.FloorToInt((foot.yMin - at.z + Half) / Cell), 0, N), z1 = Mathf.Clamp(Mathf.CeilToInt((foot.yMax - at.z + Half) / Cell), 0, N);
                    for (int z = z0; z < z1; z++) for (int x = x0; x < x1; x++) h[z * N + x] = Shut;
                }
                high = h; mid = at; takenAt = Time.time;
            }, true)) return;
            askedAt = now;
        }

        /// How high what's at this spot is. Far below zero: nothing there, or not looked at. Far above: a wall.
        public static float At(float x, float z)
        {
            if (high == null) return Deep;
            int i = Mathf.FloorToInt((x - mid.x + Half) / Cell), j = Mathf.FloorToInt((z - mid.z + Half) / Cell);
            return i < 0 || j < 0 || i >= N || j >= N ? Deep : high[j * N + i];
        }
        public static float At(Vector3 p) => At(p.x, p.z);

        /// The height under your feet here, going by the middle of a few squares, so a cable or a seam doesn't make you hop.
        public static float Floor(Vector3 p)
        {
            float a = At(p), b = At(p.x + 0.12f, p.z), c = At(p.x - 0.12f, p.z), d = At(p.x, p.z + 0.12f), e = At(p.x, p.z - 0.12f);
            float lo = Mathf.Min(a, Mathf.Min(Mathf.Min(b, c), Mathf.Min(d, e))), hi = Mathf.Max(a, Mathf.Max(Mathf.Max(b, c), Mathf.Max(d, e)));
            return hi - lo > 1 ? a : (a + b + c + d + e - lo - hi) / 3;
        }

        /// Can you step here from a spot this high? Not into a wall or a machine, and not off the edge.
        public static bool Open(Vector3 p, float feet)
        {
            float h = At(p);
            if (Mathf.Abs(h - feet) > Step) return false;
            // Between the rails at the top of a ladder there's only just room, and they're no wall.
            foreach (var c in Rooftops.Climbs) if (c.Finds && Mathf.Abs(c.B.x - p.x) < 2 && Mathf.Abs(c.B.z - p.z) < 2 && Mathf.Abs(c.B.y - feet) < 1.6f) return true;
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4;
                if (At(p.x + Mathf.Cos(a) * 0.2f, p.z + Mathf.Sin(a) * 0.2f) > feet + 0.6f) return false;
            }
            return true;
        }

        /// Room to come down on: about level, wide enough for both feet, nothing sticking up beside you. y is how high.
        /// The ridge of a steep roof will do: it may fall away more than it may rise.
        public static bool Land(Vector3 p, out float y)
        {
            y = Floor(p);
            if (y < Deep / 2 || y > Shut / 2) return false;
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4, c = Mathf.Cos(a), s = Mathf.Sin(a);
                float near = At(p.x + c * 0.16f, p.z + s * 0.16f), wide = At(p.x + c * 0.3f, p.z + s * 0.3f);
                if (near - y > 0.25f || y - near > 0.36f || wide - y > 0.4f || y - wide > 0.62f) return false;
            }
            return true;
        }

        /// The tallest thing on the line between two spots.
        public static float Peak(Vector3 a, Vector3 b)
        {
            float top = Deep; int n = Mathf.Max(1, Mathf.CeilToInt((b - a).magnitude / 0.1f));
            for (int i = 0; i <= n; i++) top = Mathf.Max(top, At(Vector3.Lerp(a, b, (float)i / n)));
            return top;
        }
    }
}
