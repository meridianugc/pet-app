using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// How the real car stops, corners, splits its weight and shifts. Power lives in CarPower.cs.
    /// Road tests where one could be found; where none could (most of the classics), an estimate from its weight, tires
    /// and age. A car without a line here gets sensible figures from its grip, so a new one always drives.
    public class CarFigures
    {
        public float Stop60;            // feet from 60 mph, the real car
        public float Skid;              // g round a skidpad, the real car
        public float Front;             // share of the weight on the front wheels
        public char Engine;             // 'f' front, 'm' middle, 'r' behind the back wheels
        public int Gears;
        public float Wing;              // downforce at 150 mph, as a share of its own weight

        static CarFigures F(float stop, float skid, float front, char engine, int gears, float wing = 0) => new CarFigures { Stop60 = stop, Skid = skid, Front = front / 100, Engine = engine, Gears = gears, Wing = wing };

        static readonly Dictionary<string, CarFigures> known = new Dictionary<string, CarFigures>
        {
            // Row Motors: the figures of the car each one looks like.
            { "bl-wagon", F(135, 0.78f, 61, 'f', 5) }, { "bl-hatch", F(114, 0.92f, 61, 'f', 6) }, { "bl-suv", F(125, 0.8f, 56, 'f', 8) },
            { "bl-luxe", F(112, 0.89f, 54, 'f', 8) }, { "bl-hauler", F(134, 0.76f, 57, 'f', 10) }, { "bl-comet", F(100, 1.03f, 38, 'r', 8) },
            { "bl-sprint", F(103, 1.02f, 51, 'f', 8) }, { "bl-spyder", F(106, 0.98f, 46, 'm', 6) }, { "bl-v8", F(111, 0.91f, 54, 'f', 6) },
            { "bl-v8gt", F(103, 0.97f, 54, 'f', 6) }, { "bl-trail", F(142, 0.7f, 52, 'f', 6) }, { "built", F(138, 0.74f, 42, 'm', 1) },
            { "bl-tuner-r", F(112, 0.95f, 55, 'f', 6) }, { "bl-mustang", F(94, 1.12f, 54, 'f', 6, 0.02f) }, { "bl-sti", F(108, 0.97f, 58, 'f', 6, 0.03f) },
            { "bl-370z", F(107, 0.97f, 54, 'f', 6) }, { "bl-720s", F(94, 1.12f, 42, 'm', 7, 0.12f) }, { "bl-phantom", F(92, 1.18f, 42, 'm', 7, 0.22f) },
            // Legends.
            { "bl-supra", F(109, 0.95f, 53, 'f', 6, 0.02f) }, { "bl-r34", F(110, 0.96f, 55, 'f', 6, 0.04f) }, { "bl-rx7", F(113, 0.98f, 50, 'f', 5) },
            { "bl-nsx", F(112, 0.95f, 42, 'm', 6) }, { "bl-s15", F(118, 0.9f, 55, 'f', 6) }, { "bl-evo9", F(110, 0.97f, 58, 'f', 5, 0.03f) },
            { "bl-s2000", F(114, 0.92f, 50, 'f', 6) }, { "bl-ae86", F(138, 0.82f, 53, 'f', 5) }, { "bl-charger", F(160, 0.7f, 56, 'f', 4) },
            { "bl-gt500", F(150, 0.74f, 57, 'f', 4) }, { "bl-camaro69", F(148, 0.76f, 56, 'f', 4) }, { "bl-demon", F(110, 0.92f, 57, 'f', 8) },
            { "bl-viper", F(119, 0.98f, 49, 'f', 6) }, { "bl-c8", F(94, 1.13f, 40, 'm', 8, 0.1f) }, { "bl-fordgt", F(110, 0.98f, 43, 'm', 6, 0.05f) },
            { "bl-cobra", F(135, 0.86f, 49, 'f', 4) }, { "bl-gt3rs", F(94, 1.16f, 39, 'r', 7, 0.42f) }, { "bl-m3", F(104, 1.03f, 51, 'f', 6, 0.12f) },
            { "bl-300sl", F(155, 0.72f, 48, 'f', 4) }, { "bl-quattro", F(126, 0.88f, 57, 'f', 5, 0.08f) }, { "bl-f40", F(119, 1.01f, 41, 'm', 5, 0.1f) },
            { "bl-countach", F(128, 0.93f, 42, 'm', 5) }, { "bl-svj", F(97, 1.12f, 43, 'm', 7, 0.28f) }, { "bl-chiron", F(101, 1.05f, 43, 'm', 7, 0.12f) },
            // Auto World, where the grip alone doesn't tell it.
            { "bl-raptorr", F(151, 0.71f, 58, 'f', 10) }, { "bl-trackhawk", F(114, 0.92f, 56, 'f', 8) }, { "bl-nsx22", F(100, 1.06f, 42, 'm', 9, 0.05f) },
            { "bl-gtr35", F(98, 1.07f, 54, 'f', 6, 0.14f) }, { "bl-i8", F(106, 0.96f, 49, 'm', 6) }, { "bl-r8", F(97, 1.05f, 42, 'm', 7, 0.08f) },
            { "bl-beetle", F(170, 0.65f, 41, 'r', 4) }, { "bl-mini64", F(145, 0.78f, 62, 'f', 4) }, { "bl-918", F(94, 1.1f, 43, 'm', 7, 0.18f) },
            { "bl-930", F(128, 0.86f, 38, 'r', 4, 0.02f) }, { "bl-mc20", F(97, 1.06f, 41, 'm', 8, 0.08f) }, { "bl-laferrari", F(94, 1.12f, 41, 'm', 7, 0.25f) },
            { "bl-sf90", F(93, 1.12f, 45, 'm', 8, 0.2f) }, { "bl-testarossa", F(130, 0.89f, 41, 'm', 5) }, { "bl-huracan", F(94, 1.1f, 43, 'm', 7, 0.16f) },
            { "bl-huayra", F(96, 1.12f, 44, 'm', 7, 0.16f) }, { "bl-jesko", F(94, 1.14f, 43, 'm', 9, 0.45f) }, { "bl-nevera", F(98, 1.08f, 48, 'm', 1, 0.12f) },
            { "bl-emira", F(102, 1.02f, 39, 'm', 6, 0.04f) }, { "bl-p1", F(93, 1.14f, 42, 'm', 7, 0.4f) }, { "bl-delorean", F(150, 0.76f, 35, 'r', 5) },
        };

        public static CarFigures Of(Car.Model m)
        {
            if (m.Kit != null && known.TryGetValue(m.Kit, out var f)) return f;
            bool truck = m.OffRoad || m.Weight > 5300 && m.Grip < 1;
            float skid = truck ? Mathf.Clamp(m.Grip * 0.78f, 0.55f, 0.85f) : Mathf.Clamp(0.8f + (m.Grip - 0.9f) * 0.8f, 0.68f, 1.16f);
            bool plug = m.BornElectric;
            float front = plug ? 0.5f : m.Drive == "fwd" ? 0.61f : m.AllWheels ? 0.56f : 0.53f;
            return new CarFigures { Skid = skid, Stop60 = 106 / skid, Front = front, Engine = 'f', Gears = plug ? 1 : Box(m, truck) };
        }

        static int Box(Car.Model m, bool truck)
        {
            switch (m.Engine) { case "classic6": case "fourold": case "4age": return 4; case "v8": return m.Hp > 440 ? 6 : 4; case "powerstroke": return m.Weight < 7700 ? 10 : 4; }
            return truck || m.Hp > 340 ? 8 : 6;
        }
    }

    public partial class Car
    {
        public partial class Model
        {
            /// How much stickier than stock the tires and suspension have made it. 1 is how it left the factory.
            public float GripX = 1;
            /// A wing or splitter bolted on, on top of what the car came with.
            public float WingPlus;

            CarFigures figures; string figuresOf;
            public CarFigures Figures { get { if (figures == null || figuresOf != Kit) { figures = CarFigures.Of(this); figuresOf = Kit; } return figures; } }

            /// How far the brakes have been built up, 0 stock to 1 every part.
            float Built => Mathf.Clamp01((BrakePower - 1) / 1.2f);

            /// What the air presses down, as a share of its weight. Grows with the square of the speed.
            public float Downforce(float v) => (Figures.Wing + WingPlus) * Mathf.Min(v * v / 4496f, 1.8f);

            /// The brakes bite harder at speed: from its own downforce, and never less than a helping hand gives.
            public float BrakeBite(float v)
            {
                float fast = Mathf.Clamp01((Mathf.Abs(v) - 20) / 60);
                return 1 + (Real ? Mathf.Max(Downforce(v), Mathf.Lerp(0.5f, 0.7f, Built) * fast) : 0.7f * fast);
            }

            float stopping; (float, float, float, string) stoppingFor;

            /// How hard it brakes, m/s2. Stock it stops a fifth shorter than the real car did in its road test; better brakes,
            /// tires and less weight take it from there.
            public float Stopping
            {
                get
                {
                    if (!Real) return 14 * BrakePower;
                    var key = (BrakePower, GripX, WeightX, Kit);
                    if (stopping > 0 && stoppingFor.Equals(key)) return stopping;
                    float a = 3, b = 40, goal = Figures.Stop60 * 0.8f;
                    var plain = Plain();
                    for (int i = 0; i < 16; i++) { stopping = (a + b) / 2; if (plain.StopWith(26.82f, stopping) > goal) a = stopping; else b = stopping; }
                    float real = b * Mathf.Pow(BrakePower, 0.3f) * Mathf.Pow(GripX, 0.35f) / Mathf.Sqrt(Mathf.Max(WeightX, 0.5f));
                    // With every part on, never less than before the real figures came in: big brakes save an old car.
                    float hold = Mathf.Sqrt(Grip) * Mathf.Pow(3400 / Mathf.Max(Weight * WeightX, 1500), 0.22f);
                    float parts = 14 * Mathf.Pow(BrakePower, 0.3f) * Mathf.Max(hold < 1.1f ? hold : 1.1f + (hold - 1.1f) * 0.6f, 0.78f);
                    stopping = Mathf.Lerp(real, Mathf.Max(real, parts), Built); stoppingFor = key;
                    return stopping;
                }
            }

            Model Plain() { if (BrakePower == 1 && WeightX == 1 && PowerX == 1 && WingPlus == 0) return this; var m = Copy(); m.BrakePower = m.WeightX = m.PowerX = m.TorqueX = m.TireX = m.ShiftX = m.GripX = 1; m.WingPlus = m.Unlocked = 0; return m; }

            /// Feet to a stop from this speed, the way Car.Step does it.
            public float StopFrom(float v) => StopWith(v, Stopping);
            float StopWith(float v, float brakes)
            {
                const float dt = 1 / 120f; float foot = 0.6f, road = 0; var p = Power;
                while (v > 0.3f && road < 2000)
                {
                    foot = Mathf.Min(1, foot + 4 * dt);
                    v -= (p.Hold(v) + 0.45f + 0.9f * Mathf.InverseLerp(30, 8, v) + foot * brakes * BrakeBite(v)) * dt;
                    road += Mathf.Max(v, 0) * dt;
                }
                return road * 3.281f;
            }

            /// Where a gear runs out, m/s: short low gears, a long top one.
            public float GearEdge(int g) => TopSpeed * (g >= Figures.Gears ? 1.5f : Mathf.Pow(g / (float)Figures.Gears, 0.8f));

            /// How hard the engine could push if the tires let it, m/s2: first gear multiplies it the most.
            public float EnginePush(float v, bool nitrous)
            {
                var p = Power; float low = Figures.Gears < 2 ? TopSpeed * 0.28f : GearEdge(1) * 0.8f;
                return p.Watts * (nitrous ? 1.7f : 1) / (p.Mass * Mathf.Max(v, low));
            }
        }
    }
}
