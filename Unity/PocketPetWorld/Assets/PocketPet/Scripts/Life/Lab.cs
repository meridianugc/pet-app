using UnityEngine;

namespace PocketPet
{
    /// The suit lab under Cliffside Manor: a curved stair goes down from the living room to a deck of workbenches behind
    /// glass, then a wide one to the round hall in the rock where the suits stand, with the cars to the east and a tunnel
    /// out through the cliff to the west. It lies right under the house, so where you are says which floor you're on: this
    /// knows. Shapes and light: LabRoom.cs. Model: Tools/blender/lab.
    public static class Lab
    {
        public enum Level { Up, Stair, Below }
        /// Where you are. Everything about standing, walking and the camera goes by it.
        public static Level At { get; private set; }
        public static bool Down => At != Level.Up;
        /// The stair is only open to whoever owns the house.
        public static bool Yours;

        // The model's own meters (x east, y north), as in Tools/blender/lab/lab.py.
        public const float Deck = 7.0f, Hall = 3.0f, Top = 12.05f, Stand = Hall + 0.184f;
        static readonly Vector2 R = new Vector2(4, -93), P = new Vector2(4, -69);
        const float StairFrom = 352, StairTo = 304, In = 9.65f, Out = 11.65f, South = -82, TunnelWest = -45.2f, Half = 2.55f;
        static Vector2 Mine(Vector3 p) => new Vector2(p.x + 150, p.z + 650);
        static float Angle(Vector2 m) => Mathf.Repeat(Mathf.Atan2(m.y - R.y, m.x - R.x) * Mathf.Rad2Deg, 360);

        /// The middle of the platform, the top of the wide stair, the mouth of the tunnel in the cliff.
        public static readonly Vector3 Platform = Manor.At(4, -69, Stand), StairTop = Manor.At(4, -83, Deck), Mouth = Manor.At(-46.7f, -69, Hall);

        static byte[] cells; static int nx, ny; static float x0, y0, cell;
        static bool Ready()
        {
            if (cells != null) return nx > 0; cells = new byte[0]; var t = Resources.Load<TextAsset>("PocketPet/War/lab/walk"); if (t == null) { Debug.LogError("[PocketPet] The lab's floor is missing."); return false; }
            var b = t.bytes; nx = System.BitConverter.ToInt32(b, 0); ny = System.BitConverter.ToInt32(b, 4); x0 = System.BitConverter.ToSingle(b, 8); y0 = System.BitConverter.ToSingle(b, 12); cell = System.BitConverter.ToSingle(b, 16); cells = new byte[nx * ny]; System.Buffer.BlockCopy(b, 20, cells, 0, cells.Length); Resources.UnloadAsset(t); return true;
        }
        static byte Cell(Vector2 m) { if (!Ready()) return 2; int i = Mathf.FloorToInt((m.x - x0) / cell), j = Mathf.FloorToInt((m.y - y0) / cell); return i < 0 || j < 0 || i >= nx || j >= ny ? (byte)2 : cells[j * nx + i]; }

        /// How high the floor is down there. NaN: rock.
        public static float Floor(Vector3 p)
        {
            var m = Mine(p); float r = (m - P).magnitude, d = (m - R).magnitude;
            if (Mathf.Abs(m.x - P.x) < 2.6f && m.y > South && m.y < South + 6.2f) return Deck - (m.y - South) / 6.2f * (Deck - Hall);
            if (r < 2.95f) return Hall + (r < 2.75f ? 0.165f : 0.05f);
            if (r < 16.4f && m.y > South) return Hall;
            if (Mathf.Abs(m.y - P.y) < Half + 0.1f && m.x > TunnelWest - 1.6f && m.x < 21.7f) return Hall;
            if (m.x > 21.6f && m.x < 38 && m.y > -75 && m.y < -60) { foreach (var c in Rounds) if ((m - c).sqrMagnitude < 2.6f * 2.6f) return Hall + 0.14f; return Hall; }
            return m.y <= South && m.y > R.y && m.x > -7.5f && m.x < 15.6f || m.y <= R.y && d < 16.7f ? Deck : float.NaN;
        }
        static readonly Vector2[] Rounds = { new Vector2(26, -71.2f), new Vector2(33.6f, -67.5f), new Vector2(26, -63.8f) };
        static float Ceiling(Vector2 m) => m.y <= South ? 11.25f : (m - P).magnitude < 15.8f ? 9.6f : m.x < P.x ? 7.0f : m.x < 21.6f ? 6.3f : 7.1f;
        static float Step(float angle) => Mathf.Lerp(Top + 0.01f, Deck, (StairFrom - angle) / (StairFrom - StairTo));

        /// Where your feet go, if you're down there or on the way.
        public static bool GroundY(Vector3 p, out float y)
        {
            y = 0; if (At == Level.Up || !Manor.In(p)) return false; if (At == Level.Stair) { y = Step(Mathf.Clamp(Angle(Mine(p)), StairTo, StairFrom)); return true; }
            y = Floor(p); if (float.IsNaN(y)) y = Deck; return true;
        }

        static bool Band(Vector2 m, float wide) { float d = (m - R).magnitude; return d > In - wide && d < Out + wide; }
        static float Past(float a) => a < 180 ? a + 360 : a;      // the angles by the stair, without the jump at east

        /// Every frame, on foot: down the stair, onto the deck, and back up again.
        public static void Follow(Vector3 p)
        {
            // Brought here from somewhere else is never through the floor.
            p.y = 0; bool far = (p - last).sqrMagnitude > 25; last = p; if (!Manor.In(p) || far && At != Level.Up) { At = Level.Up; return; } var m = Mine(p); float a = Past(Angle(m)); bool on = Band(m, 0.15f);
            if (At == Level.Up) { if (on && a < StairFrom && a > StairFrom - 9 && Yours) At = Level.Stair; }
            else if (At == Level.Stair) { if (a >= StairFrom) At = Level.Up; else if (a <= StairTo) At = Level.Below; else if (!Band(m, 0.6f)) At = Level.Below; }
            else if (on && a > StairTo && a < StairTo + 9) At = Level.Stair;
        }
        /// Put somewhere at once: the platform, or back in the house.
        public static void Put(Level where, Vector3 p) { At = where; p.y = 0; last = p; }
        static Vector3 last;

        /// May you go from here to there? handled: it's ours to say.
        public static bool Stops(Vector3 from, Vector3 to, out bool handled)
        {
            handled = false; if (!Manor.In(to)) { handled = Down; return Down; } var m = Mine(to); float a = Past(Angle(m));
            if (At == Level.Up)
            {
                // The opening in the living room floor: only from its top step.
                if (!Band(m, 0.55f) || a < StairTo - 3 || a > StairFrom + 0.5f) return false; handled = true;
                return !(Yours && Past(Angle(Mine(from))) > StairFrom - 1.5f && Band(m, 0));
            }
            handled = true;
            if (At == Level.Stair) return !(Band(m, 0) || a >= StairFrom && !Manor.Blocked(new Vector2(to.x, to.z)) && Band(m, 0.2f));
            // Under the stair there's no room for your head until it's well up.
            if (a > StairTo && a < StairTo + 9 && Band(m, 0) && Past(Angle(Mine(from))) < StairTo + 10 && Band(Mine(from), 0.3f)) return false;
            if (!Open(to)) return true; float was = Floor(from), now = Floor(to); return Mathf.Abs(now - was) > 0.6f;      // in under the wide stair from its side
        }
        public static bool Open(Vector3 p)
        {
            var m = Mine(p); if ((Cell(m) & 1) == 0) return false; if (Stands && m.x < P.x && m.y < P.y) for (int i = 0; i < 4; i++) if ((m - StandMine(i)).sqrMagnitude < 0.75f * 0.75f) return false; if (Cars && m.x > 21.6f) foreach (var c in Rounds) if ((m - c).sqrMagnitude < 2.35f * 2.35f) return false; return true;
        }
        /// The three cars are on their turntables.
        public static bool Cars;
        /// The four stands with the parts you can bolt on, along the rock west of the wide stair.
        public static bool Stands; static Vector2 StandMine(int i) { float a = (199 + i * 9.4f) * Mathf.Deg2Rad; return P + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 13.5f; }
        public static Vector3 Stand4(int i) { var m = StandMine(i); return Manor.At(m.x, m.y, Hall); }
        public static Vector3 Round(int i) => Manor.At(Rounds[i].x, Rounds[i].y, Hall + 0.14f);
        /// In the round hall or on the way out, where there's room to fly.
        public static bool InHall(Vector3 p) { var m = Mine(p); return At == Level.Below && m.y > South + 6.2f; }

        /// Back from a wall, a case or the roof: how far the camera can go.
        public static Vector3 Fit(Vector3 look, Vector3 cam)
        {
            const int n = 20;
            for (int i = 1; i <= n; i++)
            {
                var q = Vector3.Lerp(look, cam, i / (float)n); var m = Mine(q); bool ok;
                if (At == Level.Stair && q.y > Deck + 1.4f) ok = (m - R).magnitude < 12.5f && (q.y < 16);
                else { float f = Floor(q); ok = !float.IsNaN(f) && q.y > f + 0.2f && q.y < Ceiling(m) && ((Cell(m) & 2) == 0 || q.y > f + 2.6f); }
                if (!ok) return Vector3.Lerp(look, cam, Mathf.Max(0.06f, (i - 1.4f) / n));
            }
            return cam;
        }

        /// Out over the water in front of the tunnel, low and coming in.
        public static bool Calling(Vector3 p, Vector3 v)
        {
            var d = p - Mouth; return d.x < 0 && d.x > -34 && Mathf.Abs(d.z) < 9 && d.y > -2.5f && d.y < 13 && v.x > 3 && v.x > Mathf.Abs(v.z) * 1.1f;
        }
    }
}
