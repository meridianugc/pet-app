using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The weight of a car. The tires only hold so much, so you slow down for a corner; the body sits on
    /// springs over the wheels and leans, dives and squats; hills pull at you. It stays easy with two
    /// thumbs: full stick is always the tightest turn the tires can make at that speed.
    /// The drag strip, the drift park, boats and snowmobiles keep their own handling.
    public partial class Car
    {
        /// The hardest it can corner, in m/s2: what the real one does, and about a third more to stay easy with two thumbs.
        /// Things without real figures (boats, bikes, vans) go by their grip.
        public static float CornerForce(Model m) => m.Real ? 9.81f * m.Figures.Skid * 1.3f * Mathf.Pow(m.GripX, 0.45f) : 14f * Mathf.Pow(Mathf.Max(m.Grip, 0.5f), 1.2f);
        public static float CornerSpeed(Model m, float radius) => Mathf.Sqrt(CornerForce(m) * radius);

        /// How soft it rides: trucks wallow, old muscle rolls, sports cars and better suspension stay flat.
        public static float Softness(Model m)
        {
            float s = m.Real ? Mathf.Lerp(0.85f, 1.5f, Mathf.InverseLerp(2500, 5600, m.Weight * m.WeightX)) : 1;
            if (m.Real) { if (m.OffRoad || m.Drive == "4wd") s *= 1.1f; if (m.Weight < 1) s = 1; }
            switch (m.Kit)
            {
                case "bl-hauler": case "bl-trail": case "bl-suv": case "truck": case "rgs-monster-truck": s = Mathf.Max(s, 1.55f); break;
                case "bl-wagon": case "bl-luxe": case "bl-charger": case "bl-gt500": case "bl-camaro69": case "bl-300sl": s = Mathf.Max(s, 1.25f); break;
            }
            return s * Mathf.Clamp(1.75f - 0.75f * m.Grip, 0.5f, 1.15f);
        }

        /// The engine, the air and the tires of a real car. Tires busy cornering have less left to push with:
        /// four driven wheels lose the least.
        void RealPull(float gas, float bog, float dt)
        {
            var p = Spec.Power;
            float left = 1;
            if (Weighty && GripUse > 0.3f) left -= (Spec.AllWheels ? 0.22f : Spec.Drive == "fwd" ? 0.5f : 0.42f) * Mathf.Clamp01(GripUse) * Mathf.Clamp01(GripUse);
            float push = gas * p.Push(Speed, Boosting) * Mathf.Lerp(LaunchGrip, 1, (Speed - 12) / 8) * (StripRun ? StripPower : 1) * left * GearPull(gas, dt) * TowShare;
            if (Speed >= p.Most(Boosting) || Speed >= bog) push = 0;
            thrust = push;
            Speed += push * dt;
            // Off the gas the engine holds it back too, harder in the low gears.
            float drag = p.Hold(Speed) + (1 - gas) * (0.45f + 0.9f * Mathf.InverseLerp(30, 8, Speed));
            if (Speed > p.Most(false) && !Boosting) drag += 1.5f;
            if (Speed > bog) drag += 14;
            if (Tow != null) drag += Tow.K.Drag * Speed * Speed + 0.08f;      // the air the trailer pushes
            Speed = Mathf.MoveTowards(Speed, 0, drag * dt);
        }
        float thrust;                          // how hard the engine is pushing right now, m/s2

        bool Weighty => Player && !StripRun && !Park && !Spec.Boat && !Spec.Sled;

        float brakeFoot, yawLag, slopeForce;
        float hold = 14;                       // what the tires can do right now
        /// How much of the grip you're using, 0 to 1 and a little over when you're asking for too much.
        public float GripUse { get; private set; }

        /// Brakes come on over a moment instead of all at once, and let go right away.
        float EaseBrake(float dt)
        {
            if (Brake <= 0) return brakeFoot = 0;
            return brakeFoot = Mathf.MoveTowards(Mathf.Max(brakeFoot, 0.6f * Brake), Brake, 4 * dt);
        }

        /// The brakes bite hardest at speed, right when you need them. A wet or snowy road costs you half of what it costs
        /// you in a bend.
        float BrakeBite => Spec.BrakeBite(Speed) * (Help == 0 ? 1.1f : 1) * Mathf.Lerp(1, RoadGrip(), 0.5f);

        /// Up a hill you lose speed, down it you gain some. Never so much that a car can't pull away.
        void Hill(float gas, float dt)
        {
            if (Airborne || slopeForce == 0) return;
            if (Mathf.Abs(Speed) < 1 && gas < 0.05f) return;                       // it holds itself when you stop
            float pull = slopeForce;
            if (Speed < 6 && gas > 0.3f) pull = Reverse ? Mathf.Min(pull, 0.5f) : Mathf.Max(pull, -Mathf.Max(0, Spec.Accel * 0.35f * (0.3f + 0.7f * TowShare) - 0.7f));
            Speed += pull * dt;
        }

        /// What the road leaves you: 1 dry, less in the wet, a lot less on snow. Off-road tires cope better.
        float RoadGrip()
        {
            if (Norrland.IceAt(transform.position)) return Studs ? 0.62f : Spec.OffRoad ? 0.42f : 0.34f;
            if (Norrland.SnowAt(transform.position)) return Studs ? 0.86f : Spec.OffRoad ? 0.8f : 0.6f;
            if (Mtn.Snowy(transform.position)) return Spec.OffRoad ? 0.8f : 0.55f;
            if (Dunes.OnSand(transform.position)) return Spec.OffRoad ? 0.92f : 0.6f;
            float deep = Season.DeepAt(transform.position);
            if (deep > 0.12f) return Mathf.Lerp(0.86f, Spec.OffRoad ? 0.82f : 0.62f, deep);
            return 1 - Surf.Wet * (Spec.OffRoad ? 0.2f : 0.3f);
        }

        /// Standing on the brakes: the tires squeal and leave marks.
        bool HardBraking => Weighty && brakeFoot > 0.9f && Speed > 9 && !Airborne;

        /// The steering the tires can use at this speed. Full stick asks for a little more than they have.
        float TireSteer(float angle, float wheelbase)
        {
            hold = CornerForce(Spec) * (Player ? DriveHud.SteerBite : 1);
            if (Spec.Real) hold *= (Help == 0 ? 1.25f : Help == 1 ? 1 : 0.82f) * (1 + Spec.Downforce(Speed));
            hold *= RoadGrip(); if (Tow != null) hold *= 0.72f;                    // a trailer leans on the back of it
            hold *= 1 - 0.25f * brakeFoot;                                         // braking uses some of it up
            if (Airborne) return 0;
            float v2 = Mathf.Max(Speed * Speed, 1);
            return Mathf.Min(1, Mathf.Atan(1.15f * hold * wheelbase / v2) * Mathf.Rad2Deg / Mathf.Max(FullLock, 1)) * angle;
        }

        /// Spikes in the tires: the difference between driving on a lake and visiting it.
        public bool Studs; public float TireGrip => RoadGrip();

        float FullLock;

        /// Eases a turn into what the tires hold; past it the nose pushes wide and scrubs off speed.
        float Bite(float turnRate, float dt)
        {
            float v = Mathf.Max(Mathf.Abs(Speed), 0.5f);
            float ask = turnRate * Mathf.Deg2Rad * v / Mathf.Max(hold, 0.1f), a = Mathf.Abs(ask);
            GripUse = a;
            if (Airborne) return yawLag = 0;
            float got = ask / Mathf.Pow(1 + a * a * a * a, 0.25f);
            if (a > 0.85f && Speed > 5) Speed = Mathf.MoveTowards(Speed, 0, Mathf.Min(1, (a - 0.85f) * 3) * (Spec.AllWheels ? 1.6f : 2.2f) * dt);
            float want = got * hold / v * Mathf.Rad2Deg;
            if (Spec.Real && Speed > 4 && !Reverse) want *= PowerSteer(a) * (1 - Mathf.Clamp((Spec.Figures.Front - 0.5f) * 0.7f, -0.03f, 0.07f) * Mathf.Clamp01(a));
            // It takes a moment for the weight to shift over; heavy, soft cars take longer.
            yawLag = Mathf.Lerp(yawLag, want, 1 - Mathf.Exp(-dt * 13 * (Player ? DriveHud.SteerSnap : 1) / Softness(Spec) * TurnIn));
            return yawLag;
        }

        /// Which wheels do the pushing. On the gas in a bend, front-wheel drive runs wide, rear-wheel drive
        /// tightens as the tail steps out, four-wheel drive just goes. Lift off and a front-driver tucks back in.
        /// Small on purpose: you feel it, you never have to catch it.
        float PowerSteer(float used)
        {
            float work = Mathf.Clamp01(used) * Mathf.Clamp01(thrust / Mathf.Max(hold, 1) * 2);
            if (Spec.Drive == "fwd") return Throttle < 0.1f ? 1 + 0.05f * Mathf.Clamp01(used) : 1 - (0.16f + 0.08f * Spin) * work;
            if (Spec.AllWheels) return 1 - 0.04f * work;
            return 1 + 0.1f * work;
        }

        /// The path can only bend as fast as the tires pull it round.
        float PathTurn(float degrees, float dt)
        {
            float most = hold * (Drifting ? 1f : 1.15f) / Mathf.Max(Mathf.Abs(Speed), 3) * Mathf.Rad2Deg * dt;
            return Mathf.Clamp(degrees, -most, most);
        }

        // ---------- The body on its springs ----------

        Vector3 sway, swayV;                   // x nose down, y roll, z how far the body has risen
        float speedWas, vyWas, courseWas, pushA, sideA;

        void Springs(float frame)
        {
            float v = Speed, along = (v - speedWas) / frame, side = v * Mathf.DeltaAngle(courseWas, moveYaw) * Mathf.Deg2Rad / frame;
            float drop = Vy - vyWas;
            speedWas = v; courseWas = moveYaw; vyWas = Vy;
            if (Mathf.Abs(along) > 35) along = 0;                                  // a crash or a teleport: the knock does that one
            if (Mathf.Abs(side) > 60) side = 0;
            float k = 1 - Mathf.Exp(-frame * 14);
            pushA = Mathf.Lerp(pushA, along, k); sideA = Mathf.Lerp(sideA, side, k);
            float soft = Softness(Spec);
            var rest = new Vector3(Mathf.Clamp(-pushA * 0.17f, -2.2f, 2.8f) - Squat, Mathf.Clamp(sideA * 0.2f, -3.4f, 3.4f), 0) * soft;
            swayV.z += Mathf.Clamp(-drop, -5, 5) * 0.14f * soft;
            float t = Mathf.Min(frame, 0.05f); int n = Mathf.Max(1, Mathf.CeilToInt(t / 0.01f)); float h = t / n;
            float w = 11 / Mathf.Sqrt(soft);
            for (int i = 0; i < n; i++) { swayV += ((rest - sway) * w * w - swayV * (2 * 0.5f * w)) * h; sway += swayV * h; }
            sway.z = Mathf.Clamp(sway.z, -0.1f, 0.08f);
        }

        /// For the test drives: how far it leans (x nose down, y roll, z up).
        public Vector3 Sway => sway;

        void Unspring() { sway = swayV = Vector3.zero; speedWas = vyWas = pushA = sideA = yawLag = brakeFoot = GripUse = slopeForce = kick = Spin = shiftLeft = surge = 0; Gear = 1; courseWas = transform.eulerAngles.y; }

        struct Seat { public Vector3 Rest, Set; }
        readonly Dictionary<Transform, Seat> seats = new Dictionary<Transform, Seat>();

        /// Keeps a wheel planted on the road while the body above it leans and bobs.
        void Plant(Transform w, Quaternion slope, Quaternion body, float up)
        {
            if (!seats.TryGetValue(w, out var s) || (w.localPosition - s.Set).sqrMagnitude > 1e-8f) s.Rest = w.localPosition;   // new, or the shop moved it
            var at = Body.InverseTransformPoint(w.parent.TransformPoint(s.Rest));
            var planted = Quaternion.Inverse(body) * (slope * at - Vector3.up * up);
            w.localPosition = s.Rest + w.parent.InverseTransformVector(Body.TransformVector(planted - at));
            s.Set = w.localPosition;
            seats[w] = s;
        }
    }
}
