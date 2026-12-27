using UnityEngine;

namespace PocketPet
{
    /// Jumping from a roof: a ring lies on the spot you'll come down on, and that's where you come down. It goes where
    /// you're looking if you can get that far, or else to the nearest good spot ahead. The faster you run the further you
    /// get. A roof that's higher, or just out of reach, you catch by its edge and pull yourself up.
    public partial class Life
    {
        const float LeapPull = 13f, GrabHigh = 2.2f;
        LineRenderer leapRing;

        /// How long it takes to come down this far after a small hop of up m/s.
        static float FallTime(float drop, float up) => (up + Mathf.Sqrt(Mathf.Max(0, up * up + 2 * LeapPull * drop))) / LeapPull;

        /// How far you get at this pace, onto something this much higher (or lower, below zero).
        static float RoofReach(float pace, float up) => 2.4f + 0.75f * pace + (up < 0 ? Mathf.Min(2, -up * 0.35f) : -0.9f * up);

        bool FindLanding(Vector3 me, Vector3 dir, out Hurdle h)
        {
            h = default; float feet = Rooftops.On.Y; me.y = feet;
            RoofMap.Look(me, !You.Moving);
            if (!RoofMap.Knows(me, 3) || Mathf.Abs(RoofMap.Floor(me) - feet) > 0.5f) return false;
            float pace = You.Pace, near = -1, look = Mathf.Lerp(1.3f, 3.2f, Mathf.InverseLerp(1.5f, 6, pace)), y = feet;
            for (float d = 0.1f; d < look && near < 0; d += 0.1f)
            {
                var p = me + dir * d;
                if (RoofMap.Open(p, y)) y = Mathf.Lerp(y, RoofMap.At(p), 0.7f); else near = d;
            }
            if (near < 0) return false;
            // Where you're looking.
            if (AimSpot(me, out var aim))
                for (int i = 0; i < 3; i++)
                {
                    var q = aim + dir * (i * 0.3f); var way = Flat(q - me);
                    if (way.magnitude > near && Vector3.Angle(way, dir) < (You.Moving ? 35 : 60) && RoofMap.Land(q, out float r) && Fits(me, q, r, near, pace, out h)) return true;
                }
            // The first good spot ahead, the straighter the better; the street only if there's no roof.
            bool drop = false; Hurdle down = default;
            for (float d = near + 0.3f; d < 9; d += 0.15f)
                foreach (float a in new[] { 0f, 5, -5, 10, -10, 16, -16 })
                {
                    var q = me + Quaternion.Euler(0, a, 0) * dir * d;
                    if (!RoofMap.Land(q, out float r)) continue;
                    if (r < SandFeet.Ground(q) + 1.2f)
                    {
                        if (!drop && a == 0 && d > near + 0.5f && d < near + 2.4f && CanStandAt(q) && Fits(me, q, SandFeet.Ground(q), near, pace, out down)) { down.Deck = null; down.LandY = 0; drop = true; }
                        continue;
                    }
                    // Not right on the edge, if there's more of it.
                    var on = q + Flat(q - me).normalized * 0.3f; if (RoofMap.Land(on, out float r2) && Mathf.Abs(r2 - r) < 0.3f && Fits(me, on, r2, near, pace, out h)) return true;
                    if (Fits(me, q, r, near, pace, out h)) return true;
                }
            h = down; return drop;
        }

        /// The spot in the middle of your view, on a roof or a wall's edge.
        bool AimSpot(Vector3 me, out Vector3 at)
        {
            at = default; var eye = Rig.Cam.transform.position; var way = Rig.Cam.transform.forward; float start = Mathf.Max(0.3f, Vector3.Dot(me - eye, way));
            for (float d = start; d < start + 11; d += 0.12f)
            {
                var p = eye + way * d; if (RoofMap.At(p) < p.y) continue;
                at = p; return Flat(p - me).sqrMagnitude > 0.8f;
            }
            return false;
        }

        /// Can you get from here to there? Fills in the jump: a clear curve through the air, or a catch of the edge.
        bool Fits(Vector3 me, Vector3 to, float y, float near, float pace, out Hurdle h)
        {
            h = default; var way = Flat(to - me); float dist = way.magnitude, up = y - me.y, reach = RoofReach(pace, up); if (dist < 0.5f) return false; way /= dist;
            h = new Hurdle { From = Flat(me), Dir = way, Near = near, Far = near + 0.5f, Land = Flat(to), LandY = y, Low = y, Deck = Rooftops.Found, FromUp = true, Fly = true, Drop = -up };
            if (up <= 0.9f && dist <= reach)
            {
                for (float t = Mathf.Max(FallTime(-Mathf.Min(up, 0), 2.4f), dist / Mathf.Clamp(pace, 3.2f, 7)); t < Mathf.Max(1.3f, FallTime(-Mathf.Min(up, 0), 6.5f)); t += 0.07f)
                    if (Clear(me, way, dist, up, t)) { h.Time = t; return true; }
            }
            // By the edge.
            if (up > GrabHigh || up < -3) return false;
            float edge = -1;
            for (float d = dist; d > 0.3f; d -= 0.1f) if (RoofMap.At(me + way * d) < y - 0.3f) { edge = d + 0.1f; break; }
            if (edge < near - 0.2f || edge < 0 || edge > RoofReach(pace, Mathf.Max(0, up - 1)) + 0.9f) return false;
            float lip = RoofMap.Peak(me + way * edge, me + way * (dist - 0.1f)); if (lip > y + 1.4f || lip > me.y + GrabHigh + 0.4f) return false;
            float hang = Mathf.Max(0.2f, edge - WallGap), rise = lip - 1.75f - me.y;
            for (float t = Mathf.Max(FallTime(-Mathf.Min(rise, 0), 2.4f), hang / Mathf.Clamp(pace, 3.2f, 7)); t < 1.4f; t += 0.07f)
                if (Clear(me, way, hang, rise, t)) { h.Time = t; h.Grab = true; h.Edge = me + way * edge; h.Edge.y = lip; h.Hang = hang; return true; }
            return false;
        }

        /// Nothing in the way of that curve.
        static bool Clear(Vector3 me, Vector3 way, float dist, float up, float time)
        {
            float v = up / time + 0.5f * LeapPull * time;
            for (float d = 0.25f; d < dist - 0.3f; d += 0.12f)
            {
                float t = d / dist * time;
                if (RoofMap.At(me + way * d) > me.y + v * t - 0.5f * LeapPull * t * t + 0.12f) return false;
            }
            return true;
        }

        /// One frame of the flight. leapAt has already moved on.
        void FlyMove(float dt)
        {
            float t = Mathf.Min(1, leapAt) * leapTime, end = over.Grab ? over.Edge.y - 1.75f : over.Low, up = end - leapFrom.y, v = up / leapTime + 0.5f * LeapPull * leapTime;
            var to = over.Grab ? over.From + over.Dir * over.Hang : over.Land;
            var p = Vector3.Lerp(Flat(leapFrom), to, Mathf.Min(1, leapAt)); p.y = leapFrom.y + v * t - 0.5f * LeapPull * t * t;
            You.transform.position = leapLast = p;
            if (Flat(to - leapFrom).sqrMagnitude > 0.3f) You.transform.rotation = Quaternion.Slerp(You.transform.rotation, Rig.Eyes ? Quaternion.Euler(0, Rig.Yaw, 0) : Quaternion.LookRotation(over.Dir), dt * 14);
            if (over.Grab && leapAt > 0.55f)
            {
                var side = Vector3.Cross(Vector3.up, over.Dir) * 0.25f; ClimbPose.On(You.Look).Hang(over.Edge - side, over.Edge + side, over.Dir, true);
            }
            // You land in control: slower than you came, so you don't run off the far side.
            You.Carry = over.Grab ? Vector3.zero : over.Dir * Mathf.Min(You.Pace, 7) * (over.Deck == null ? 1 : 0.5f);
        }

        /// The ring on the spot you'd land on.
        void ShowRing(bool on)
        {
            on &= hurdleOn && hurdle.Fly && !Leaping && !OnLadder;
            if (leapRing == null)
            {
                if (!on) return;
                leapRing = new GameObject("Landing ring").AddComponent<LineRenderer>(); leapRing.transform.SetParent(transform, false);
                leapRing.loop = true; leapRing.useWorldSpace = true; leapRing.positionCount = 28; leapRing.alignment = LineAlignment.TransformZ; leapRing.transform.rotation = Quaternion.Euler(90, 0, 0);
                leapRing.widthMultiplier = 0.05f; leapRing.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; leapRing.receiveShadows = false;
            }
            if (leapRing.enabled != on) leapRing.enabled = on;
            if (!on) return;
            leapRing.sharedMaterial = Shapes.Glow(hurdle.Deck == null && hurdle.Drop > 5 ? Shapes.Hex("#FF8A3D") : Color.white);
            float beat = 0.34f + 0.02f * Mathf.Sin(Time.time * 5); var c = hurdle.Land; c.y = hurdle.Low + 0.05f;
            for (int i = 0; i < 28; i++) { float a = i * Mathf.PI * 2 / 28; leapRing.SetPosition(i, c + new Vector3(Mathf.Cos(a) * beat, 0, Mathf.Sin(a) * beat)); }
        }
    }
}
