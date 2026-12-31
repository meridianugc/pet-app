using UnityEngine;

namespace PocketPet
{
    /// How a suit moves: standing and walking, hovering on its jets, and cruising flat out with the wings open.
    /// The suit flies where you look. The salt cell on its back is the limit: speed, climbing and firing heat it, and
    /// standing still, height, rain and water cool it. Let it get too hot and the jets lock until it has cooled off;
    /// the wings still glide. Nothing here knows about the town: whoever runs it says how high the ground is and what
    /// was hit. Pos is where the feet are when it stands upright.
    public class SuitFlight
    {
        public enum Way { Stand, Hover, Cruise }

        public Way Now { get; private set; } = Way.Stand;
        public Vector3 Pos, Vel;
        public float Yaw, Pitch, Bank;          // the body's heading, how far up its path points, and how far it leans into a turn
        public float Heat, Thrust;              // both 0 to 1
        public float Weak = 1;                  // less than 1 with a dead wing: how much of its speed is left
        public float Stagger;                   // seconds left of being knocked about
        /// The cell got too hot: no jets until it has cooled.
        public bool Locked { get; private set; }
        /// Set when it happens; whoever runs this reads it and clears it.
        public bool Lifted, Landed, TooHot, Cooled, Opened; public float Sink;

        /// Set by the suit you're in: the Saltfire does 200 miles an hour, and a little more on the way down.
        public float Top = 90, Dive = 112, Plunge = 30, Quick = 1, DiveCools, Warm = 1;
        /// Jets out, on purpose: it glides, and steers, and comes down softly. Only a suit made for it can.
        public bool Hush, Quiet; bool sprung;
        /// Too heavy to fly: its jets are good for one long jump, and it comes down like a dropped safe.
        public bool Heavy; float burn;
        /// Under water, in the one made for it: it goes where you look, slowly, and nothing falls.
        public bool Swim;
        public void Be(SuitKind k) { Hush = k.Hush; Heavy = k.Heavy; Quiet &= Hush; Top = k.Top; Dive = k.Dive; Plunge = k.Plunge; Quick = k.Quick; DiveCools = k.DiveCools; Warm = k.Warm; }
        public const float ToMph = 2.237f, Ceiling = 900;
        const float Walk = 2.4f, Run = 7.5f, Drift = 15, G = 9.81f, Glide = 24;

        public struct Hands { public Vector2 Stick; public bool Rim, Up, Down; public float Yaw, Pitch; }

        public float Speed => Vel.magnitude;
        public bool Aloft => Now != Way.Stand;

        public void Stand(Vector3 at, float yaw) { Pos = at; Yaw = yaw; Vel = Vector3.zero; Pitch = Bank = Thrust = Stagger = 0; Quiet = false; Now = Way.Stand; Lifted = Landed = TooHot = Cooled = Opened = false; }
        /// Straight into the air at this speed (the test tour).
        public void Throw(Vector3 at, Vector3 v) { Pos = at; Vel = v; Now = v.magnitude > 30 ? Way.Cruise : Way.Hover; Yaw = v.sqrMagnitude > 1 ? Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg : Yaw; Locked = false; }
        public void Add(float heat) { Heat = Mathf.Min(1, Heat + heat * Warm); }

        /// ground: how high the ground under the feet is. cool: extra cooling, 0 to 1. water: the ground here is water, which nobody stands on.
        public void Step(float dt, Hands h, float ground, bool water, float cool)
        {
            Stagger = Mathf.Max(0, Stagger - dt); if (Stagger > 0) { h.Stick = Vector2.zero; h.Rim = h.Up = h.Down = false; }
            float push = 0; var flat = Quaternion.Euler(0, h.Yaw, 0);
            // With the jets out the first push is legs: over a wall and off an edge without a sound. Pushed again, the jets light.
            if (!h.Up) sprung = false; else if (Quiet && !Locked && !sprung) { sprung = true; if (Now == Way.Stand) { Now = Way.Hover; Vel = flat * Vector3.forward * 9 + Vector3.up * 8.5f; } else { Quiet = false; Lifted = true; } }
            if (Swim) push = Swimming(dt, h, ground); else if (Now == Way.Stand) push = OnFeet(dt, h, ground, water, flat);
            else if (Heavy) push = Jump(dt, h, ground, water, flat);
            else if (Locked || Quiet) Falling(dt, h, ground, water);
            else if (Now == Way.Hover) push = Hover(dt, h, ground, water, flat);
            else push = Cruise(dt, h);
            Thrust = Mathf.MoveTowards(Thrust, push, dt * (push > Thrust ? 4 : 2.2f));
            // The cell.
            float v = Mathf.Clamp01(Speed / Top), make = Locked || Quiet || Now == Way.Stand ? 0 : Now == Way.Cruise ? 0.012f + 0.042f * v * v * v + (h.Up ? 0.008f : 0) : 0.012f + (h.Up ? 0.014f : 0);
            float lose = Now == Way.Stand ? 0.14f : Locked ? 0.1f : Quiet ? 0.05f : 0.016f; lose += cool * 0.16f; if (Now == Way.Cruise && Pitch < -20 && !Locked) lose += DiveCools;
            if (Swim) { make = Now == Way.Cruise ? 0.02f : 0; lose = 0.12f; } Heat = Mathf.Clamp01(Heat + (make * Warm - lose) * dt);
            if (!Locked && Heat >= 1 && Now != Way.Stand) { Locked = TooHot = true; }
            else if (Locked && (Heat < 0.55f || Now == Way.Stand && Heat < 0.8f)) { Locked = false; Cooled = true; }
        }

        float OnFeet(float dt, Hands h, float ground, bool water, Quaternion flat)
        {
            var want = flat * new Vector3(h.Stick.x, 0, h.Stick.y) * (h.Rim ? Run : Walk + (Run * 0.6f - Walk) * Mathf.InverseLerp(0.5f, 1, h.Stick.magnitude));
            Vel = Vector3.MoveTowards(new Vector3(Vel.x, 0, Vel.z), want, dt * (Heavy ? 12 : 26)); Pos += Vel * dt; Pitch = 0; Bank = Mathf.MoveTowards(Bank, 0, dt * 90);
            // Looking around turns you on the spot; walking, you face where you look.
            float off = Mathf.DeltaAngle(Yaw, h.Yaw); if (want.sqrMagnitude > 0.1f || Mathf.Abs(off) > 50) Yaw = Mathf.MoveTowardsAngle(Yaw, h.Yaw, dt * (Heavy ? 170 : 300));
            if (h.Up && !Locked && !Quiet || water) { Now = Way.Hover; Lifted = true; burn = 1.3f; Vel += Vector3.up * (Heavy ? 11 : 7) + (Heavy ? want.normalized * 8 : Vector3.zero); if (Heavy) Add(0.10f); return 1; }
            // Off an edge higher than a truck: the jets catch you. Anything lower you just drop off.
            if (ground < Pos.y - 2.3f) { Now = Way.Hover; burn = 0; Vel.y = 0; return Quiet ? 0 : 0.5f; }
            Pos.y = Mathf.MoveTowards(Pos.y, ground, dt * 9); if (ground > Pos.y) Pos.y = Mathf.Lerp(Pos.y, ground, 1 - Mathf.Exp(-dt * 20));
            return 0;
        }

        float Hover(float dt, Hands h, float ground, bool water, Quaternion flat)
        {
            float high = Pos.y - ground; if (h.Rim && h.Stick.y > 0.5f && !h.Down) { Now = Way.Cruise; Opened = true; return 1; }
            var want = flat * new Vector3(h.Stick.x * Drift * 0.8f, 0, h.Stick.y * Drift) + Vector3.up * (h.Up ? 13 : h.Down ? high > 14 ? -26 : -Mathf.Lerp(4.5f, 15, high / 14) : 0);
            if (Pos.y > Ceiling) want.y = Mathf.Min(want.y, 0);
            // Over water it holds itself off the surface.
            if (water && high < 1.6f) want.y = Mathf.Max(want.y, (1.6f - high) * 4);
            float fast = Mathf.Max(0, Speed - Drift), rate = fast > 0 ? 38 : 30;      // braking out of a cruise takes a moment
            var was = Vel; Vel = Vector3.MoveTowards(Vel, want, rate * dt); Pos += Vel * dt;
            Yaw = Mathf.MoveTowardsAngle(Yaw, h.Yaw, dt * 240); Pitch = Mathf.MoveTowards(Pitch, 0, dt * 120);
            Bank = Mathf.Lerp(Bank, h.Stick.x * 14, 1 - Mathf.Exp(-dt * 5));
            Touch(ground, water, h.Down || Vel.y < -2);
            return Mathf.Clamp01(0.42f + (h.Up ? 0.45f : h.Down ? -0.25f : 0) + (Vel - was).magnitude / Mathf.Max(dt, 0.001f) * 0.006f);
        }

        float Cruise(float dt, Hands h)
        {
            if (!h.Rim && h.Stick.y < 0.35f) { Now = Way.Hover; return 0.8f; }
            float v = Speed, yaw = v > 3 ? Mathf.Atan2(Vel.x, Vel.z) * Mathf.Rad2Deg : h.Yaw, pitch = v > 3 ? Mathf.Asin(Mathf.Clamp(Vel.y / v, -1, 1)) * Mathf.Rad2Deg : 0;
            float aimPitch = Mathf.Clamp(h.Pitch + (h.Up ? 38 : h.Down ? -48 : 0), -82, 78); if (Pos.y > Ceiling - 60) aimPitch = Mathf.Min(aimPitch, (Ceiling - Pos.y) * 0.4f);
            // It answers quickly when slow and swings wide when fast.
            float turn = Mathf.Lerp(150, 74, v / Top), off = Mathf.DeltaAngle(yaw, h.Yaw), offUp = aimPitch - pitch;
            float dy = Mathf.Clamp(off * 3.4f, -turn, turn) * dt, dp = Mathf.Clamp(offUp * 3.4f, -turn, turn) * dt;
            yaw += dy; pitch = Mathf.Clamp(pitch + dp, -84, 80);
            float goal = Mathf.Lerp(46, Top, Mathf.InverseLerp(0.35f, 1, h.Rim ? 1 : h.Stick.y)), slope = Mathf.Sin(pitch * Mathf.Deg2Rad);
            goal = Mathf.Min(Dive, goal * Weak - slope * (slope > 0 ? 22 : Plunge));
            v = Mathf.MoveTowards(v, goal, dt * (v < goal ? Mathf.Lerp(40, 12, v / Top) * Quick : 13)); v += -G * slope * 0.35f * dt;
            float c = Mathf.Cos(pitch * Mathf.Deg2Rad), y = yaw * Mathf.Deg2Rad; Vel = new Vector3(Mathf.Sin(y) * c, slope, Mathf.Cos(y) * c) * v; Pos += Vel * dt;
            Yaw = yaw; Pitch = pitch; Bank = Mathf.Lerp(Bank, Mathf.Clamp(off * 1.7f, -68, 68), 1 - Mathf.Exp(-dt * 4));
            return Mathf.Clamp01(0.45f + 0.55f * (goal / Top)) * (slope < -0.35f ? 0.55f : 1);
        }

        /// No jets. With some speed the wings carry you a long way; without it you drop, and they brake you at the end.
        void Falling(float dt, Hands h, float ground, bool water)
        {
            float high = Pos.y - ground, v = new Vector2(Vel.x, Vel.z).magnitude, yaw = v > 2 ? Mathf.Atan2(Vel.x, Vel.z) * Mathf.Rad2Deg : h.Yaw;
            float off = Mathf.DeltaAngle(yaw, h.Yaw); bool easy = Quiet && !Locked, slow = h.Down || h.Stick.y < -0.3f; float most = easy ? 72 : 48; yaw += Mathf.Clamp(off * 2.2f, -most, most) * dt;
            // Out like a lamp on purpose, it's a real glider: look down and it goes faster, ask for down and it stands on its wings and drops.
            float nose = easy ? Mathf.InverseLerp(4, 50, -h.Pitch) : 0, want = easy ? slow ? 7 : Mathf.Lerp(27, 56, nose) : Glide; v = Mathf.MoveTowards(v, want, dt * (v > want ? easy && slow ? 16 : 5 : easy ? 5 + nose * 12 : 3));
            float sink = -Mathf.Lerp(30, 8, Mathf.InverseLerp(8, Glide, v)); if (easy) sink = h.Down ? -11 : -Mathf.Lerp(3.2f, 27, nose); if (high < 26) sink = Mathf.Max(sink, -Mathf.Lerp(easy ? 4.5f : 8.5f, 26, high / 26));
            Vel = Quaternion.Euler(0, yaw, 0) * Vector3.forward * v + Vector3.up * Mathf.MoveTowards(Vel.y, sink, dt * (Vel.y < sink ? 34 : 13)); Pos += Vel * dt;
            Yaw = Mathf.MoveTowardsAngle(Yaw, yaw, dt * 160); Pitch = Mathf.MoveTowards(Pitch, easy ? -4 - nose * 34 : -12, dt * 60); Bank = Mathf.Lerp(Bank, Mathf.Clamp(off, -35, 35), 1 - Mathf.Exp(-dt * 3));
            if (water && high < 1.2f) { Vel.y = Mathf.Max(Vel.y, 2.5f); Heat = Mathf.Min(Heat, 0.5f); }      // the sea cools it at once
            else { if (Now == Way.Cruise) Now = Way.Hover; Touch(ground, water, true); }
        }

        /// One long jump. The jets push for as long as you hold them, a second and a bit, and catch it a little at the end.
        float Jump(float dt, Hands h, float ground, bool water, Quaternion flat)
        {
            float high = Pos.y - ground; bool up = h.Up && burn > 0 && !Locked, brake = !Locked && Vel.y < -9 && high < 7; if (up) burn -= dt; else if (!h.Up) burn = Mathf.Min(burn, 0.35f);
            var want = flat * new Vector3(h.Stick.x * 12, 0, h.Stick.y * 19); var side = Vector3.MoveTowards(new Vector3(Vel.x, 0, Vel.z), want, dt * (up ? 26 : 9));
            float y = Vel.y + (up ? 17 : -21) * dt; if (brake) y = Mathf.MoveTowards(Vel.y, -13, dt * 60); if (water && high < 1.5f) y = Mathf.Max(y, 9);      // it can't swim: the jets kick it back out
            Vel = new Vector3(side.x, Mathf.Clamp(y, -34, 17), side.z); Pos += Vel * dt; Now = Way.Hover;
            Yaw = Mathf.MoveTowardsAngle(Yaw, h.Yaw, dt * 120); Pitch = Mathf.MoveTowards(Pitch, 0, dt * 120); Bank = Mathf.Lerp(Bank, h.Stick.x * 6, 1 - Mathf.Exp(-dt * 3));
            Touch(ground, water, Vel.y < 0); return up ? 1 : brake ? 0.8f : 0.1f;
        }

        float Swimming(float dt, Hands h, float ground)
        {
            var look = Quaternion.Euler(-h.Pitch, h.Yaw, 0); bool fast = h.Rim && h.Stick.y > 0.5f && !Locked; var want = look * new Vector3(h.Stick.x * 4.2f, 0, h.Stick.y * (fast ? 14 * Weak : 5.6f)) + Vector3.up * (h.Up ? 4.6f : h.Down ? -4.6f : 0); if (Stagger > 0) want *= 0.1f;
            Vel = Vector3.MoveTowards(Vel, want, dt * (Speed > 6 && !fast ? 9 : 12)); Pos += Vel * dt; if (Pos.y < ground + 0.15f) { Pos.y = ground + 0.15f; Vel.y = Mathf.Max(0, Vel.y); }
            var was = Now; Now = fast || Now == Way.Cruise && Speed > 7 && h.Stick.y > 0.2f ? Way.Cruise : Way.Hover; if (Now == Way.Cruise && was != Way.Cruise) Opened = true;
            float off = Mathf.DeltaAngle(Yaw, h.Yaw); Yaw = Mathf.MoveTowardsAngle(Yaw, h.Yaw, dt * 170); Pitch = Mathf.MoveTowards(Pitch, Now == Way.Cruise ? h.Pitch : 0, dt * 110); Bank = Mathf.Lerp(Bank, Now == Way.Cruise ? Mathf.Clamp(off * 1.2f, -50, 50) : h.Stick.x * 10, 1 - Mathf.Exp(-dt * 3)); return Now == Way.Cruise ? 0.9f : Mathf.Clamp01(Speed / 9);
        }

        /// Out of a cruise at once, with this much speed left.
        public void Brake(Vector3 v) { Now = Way.Hover; Vel = v; }

        void Touch(float ground, bool water, bool wants)
        {
            if (water) { if (Pos.y < ground + 0.4f) { Pos.y = ground + 0.4f; Vel.y = Mathf.Max(0, Vel.y); } return; }
            if (Pos.y > ground + 0.03f) return;
            Sink = -Vel.y; Pos.y = ground;
            if (!wants) { Vel.y = Mathf.Max(0, Vel.y); return; }
            Now = Way.Stand; Landed = true; Vel = new Vector3(Vel.x, 0, Vel.z) * 0.35f;
        }

        /// Met the ground while cruising. True if it only skipped off it.
        public bool Skim(float ground, Vector3 slope)
        {
            float into = -Vector3.Dot(Vel, slope); Pos.y = ground + 0.1f; if (into <= 0) return true;
            Sink = into; Vel += slope * into * 1.25f;
            if (into < 14) return true;
            // Straight in: feet first, hard.
            Now = Way.Stand; Landed = true; Pos.y = ground; Vel = new Vector3(Vel.x, 0, Vel.z) * 0.12f; Stagger = 0.9f; return false;
        }

        /// Ran into something: thrown back off it. How hard it was, in metres a second.
        public float Hit(Vector3 back, Vector3 normal)
        {
            float into = -Vector3.Dot(Vel, normal); Pos = back; if (into <= 0) into = Speed * 0.5f;
            Vel += normal * into * (into > 12 ? 1.35f : 1.02f); if (into > 12) { Vel *= 0.4f; Stagger = Mathf.Clamp(into / 60, 0.35f, 1.1f); if (Now == Way.Cruise) Now = Way.Hover; Add(0.08f); }
            return into;
        }
    }
}
