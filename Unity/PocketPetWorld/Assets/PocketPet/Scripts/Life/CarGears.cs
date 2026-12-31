using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// The gearbox, spinning wheels, and the tail stepping out: what the engine does to a real car on the road.
    public partial class Car
    {
        /// How much the car looks after you: 0 easy, 1 normal, 2 real. And whether you do the shifting.
        public static int Help = 1;
        public static bool Paddles;

        // ---------- Gears ----------

        public int Gear { get; private set; } = 1;
        public int Gears => Spec.Figures.Gears;
        /// A real car out on the road shifts for itself; the strip, the drift park and the rest have their own way.
        public bool Shifting => Spec != null && Spec.Real && Weighty && !Spec.Bike;
        /// How many times it has shifted, for whoever wants to know.
        public int Shifts { get; private set; }
        float shiftLeft, shiftTook, surge, sinceShift;

        /// A paddle. It won't take a gear that would over-rev the engine.
        public void Shift(int by)
        {
            if (!Shifting || !Paddles || Reverse) return;
            int to = Mathf.Clamp(Gear + by, 1, Gears);
            if (to == Gear || by < 0 && Speed > Spec.GearEdge(to) * 1.01f) return;
            Into(to);
        }

        void Into(int g)
        {
            bool up = g > Gear;
            Gear = g; Shifts++; sinceShift = 0;
            // Seven gears and more swap in a blink; an old stick takes a moment. A better gearbox is quicker.
            shiftTook = shiftLeft = (Gears >= 7 ? 0.07f : Gears >= 6 ? 0.11f : 0.15f) / Mathf.Pow(Mathf.Max(Spec.ShiftX, 1), 6) * (up ? 1 : 0.5f);
            surge = up ? shiftTook * 2 : 0;
        }

        /// What the gearbox leaves of the engine's pull: a beat of nothing as it shifts, then a shove that makes up for it.
        float GearPull(float gas, float dt)
        {
            if (!Shifting || Gears < 2) { Gear = 1; return 1; }
            sinceShift += dt; float v = Mathf.Max(Speed, 0), pull = 1;
            if (Reverse) { Gear = 1; return 1; }
            if (Paddles)
            {
                if (v < 1.5f && Gear > 1) Gear = 1;
                int best = 1; while (best < Gears && v > Spec.GearEdge(best)) best++;
                if (best > Gear) { pull = 0; Speed = Mathf.MoveTowards(Speed, 0, 1.2f * dt); }          // on the limiter
                else if (Gear > best) pull = Mathf.Max(0.18f, Spec.GearEdge(best) / Spec.GearEdge(Gear));  // too tall a gear bogs
                if (gas < 0.1f && Gear < Gears) Speed = Mathf.MoveTowards(Speed, 0, 1.6f * Mathf.Clamp01(v / Spec.GearEdge(Gear)) * dt);
            }
            else if (sinceShift > 0.3f && shiftLeft <= 0)
            {
                int g = Gear;
                while (g < Gears && v > Spec.GearEdge(g) * Mathf.Lerp(0.5f, 0.985f, gas)) g++;
                while (g > 1 && v < Spec.GearEdge(g - 1) * Mathf.Lerp(0.36f, 0.86f, gas)) g--;
                if (g != Gear) Into(g);
            }
            if (shiftLeft > 0) { shiftLeft -= dt; return pull * 0.25f; }
            if (surge > 0) { surge -= dt; return pull * 1.375f; }
            return pull;
        }

        // ---------- Wheelspin and slides ----------

        /// How hard the driven wheels are spinning, 0 to 1.
        public float Spin { get; private set; }
        /// How far the tail has stepped out, degrees. It never changes where the car goes, so you can always catch it.
        public float Kicked => kick;
        float kick, frontSpin;

        /// How soon the nose follows the wheel: weight in the middle turns in fast, a heavy nose takes a moment.
        float TurnIn => Spec.Real ? Mathf.Clamp(1 + (0.5f - Spec.Figures.Front) * 1.2f + (Spec.Figures.Engine == 'm' ? 0.12f : 0), 0.85f, 1.3f) : 1;

        void WheelSpin(float gas, float dt)
        {
            float want = 0;
            if (Shifting && !Reverse && !Airborne && !Drifting && gas > 0.5f && touching <= 0 && Speed > 0.3f && Speed < 60)
            {
                var f = Spec.Figures;
                // Pushing off leans the weight onto the back wheels.
                float on = Spec.AllWheels ? 1 : Spec.Drive == "fwd" ? f.Front - 0.08f : 1 - f.Front + 0.1f;
                float busy = Mathf.Sqrt(1 - 0.45f * Mathf.Clamp01(GripUse) * Mathf.Clamp01(GripUse));
                float hold = 9.81f * f.Skid * 1.25f * on * Spec.TireX * Mathf.Pow(Spec.GripX, 0.3f) * RoadGrip() * (1 + Spec.Downforce(Speed)) * busy;
                want = Mathf.Clamp01(gas * Spec.EnginePush(Speed, Boosting) / hold - 1) * (Help == 0 ? 0.3f : Help == 1 ? 0.75f : 1) * Mathf.Lerp(1, 0.2f, Mathf.InverseLerp(20, 45, Speed));
            }
            Spin = Mathf.MoveTowards(Spin, want, (want > Spin ? 4 : 6) * dt);
        }

        /// Before each step the nose goes back to where the tires have it; Kick puts the tail out again after.
        void Unkick()
        {
            if (kick == 0) return;
            if (Drifting || !Weighty) { kick = 0; return; }           // the slide you pulled yourself takes it from here
            transform.Rotate(0, -kick, 0);
        }

        /// On the gas in a bend, spinning back wheels push the tail out. Lift off mid-bend in a car with its weight at the
        /// back and it does the same. Ease off or steer into it and it comes back.
        void Kick(float gas, float turnRate, float dt)
        {
            float want = 0;
            if (Weighty && !Reverse && !Airborne && !Drifting && touching <= 0 && Speed > 4)
            {
                float bend = Mathf.Clamp01((GripUse - 0.25f) / 0.5f) * Mathf.Sign(turnRate);
                float most = (Help == 0 ? 6 : Help == 1 ? 14 : 24) * Mathf.Lerp(0.8f, 1.2f, Mathf.InverseLerp(0.8f, 1.4f, Spec.Drift));
                float share = Spec.Drive == "fwd" ? 0 : Spec.AllWheels ? 0.35f : Spec.Figures.Engine == 'r' ? 0.5f : Spec.Figures.Engine == 'm' ? 0.75f : 1;      // an engine over the driven wheels pins them down
                want = bend * most * share * Mathf.Pow(Spin, 0.7f);
                want += LiftOff(gas) * Mathf.Sign(turnRate);
            }
            float rate = Mathf.Abs(want) > Mathf.Abs(kick) && want * kick >= 0 ? 3.2f : want * kick < 0 ? 7 : 4.5f;
            kick = Mathf.Lerp(kick, want, 1 - Mathf.Exp(-rate * dt));
            if (Mathf.Abs(kick) < 0.02f && want == 0) { kick = 0; return; }
            Speed = Mathf.MoveTowards(Speed, 0, Mathf.Abs(kick) / 20 * 1.5f * dt);
            transform.Rotate(0, kick, 0);
        }

        float LiftOff(float gas)
        {
            if (Help == 0 || gas > 0.05f || Speed < 14 || GripUse < 0.8f) return 0;
            return (Help == 1 ? 4 : 9) * Mathf.Clamp01((0.47f - Spec.Figures.Front) / 0.08f);
        }
    }

    public partial class DriveHud
    {
        Image paddleUp, paddleDown;
        /// The paddles were pulled: +1 or -1.
        public Action<int> Paddle;

        void BuildPaddles(Transform root)
        {
            Hud.RoundButton(root, "plus", Glass, Color.white, 104, () => Paddle?.Invoke(1), out paddleUp); paddleUp.type = Image.Type.Simple;
            Thumbs.Put(paddleUp.rectTransform, new Vector2(494, 462), new Vector2(104, 104)); Hud.AddCaption(paddleUp.transform, "Shift up");
            Hud.RoundButton(root, "minus", Glass, Color.white, 104, () => Paddle?.Invoke(-1), out paddleDown); paddleDown.type = Image.Type.Simple;
            Thumbs.Put(paddleDown.rectTransform, new Vector2(318, 346), new Vector2(104, 104), true); Hud.AddCaption(paddleDown.transform, "Shift down");
            KeepOff.Add(paddleDown.rectTransform);
            paddleUp.gameObject.SetActive(false); paddleDown.gameObject.SetActive(false);
        }

        void ShowPaddles(Car car)
        {
            bool on = Car.Paddles && car.Shifting && car.Gears > 1;
            if (paddleUp.gameObject.activeSelf != on) { paddleUp.gameObject.SetActive(on); paddleDown.gameObject.SetActive(on); }
        }

        public bool PaddlesUp => paddleUp != null && paddleUp.gameObject.activeInHierarchy;
    }

    public partial class Life
    {
        static readonly string[] HelpNames = { "Easy", "Normal", "Real" };

        /// How much the car helps, and who does the shifting.
        void HandlingDial()
        {
            string[] subs = { "Sticks to the road, hardly slides", "Every car like itself, always catchable", "Less grip, the tail comes right out" }, art = { "helpeasy", "handling", "helpreal" };
            var items = new List<RadialDial.Item>();
            for (int i = 0; i < 3; i++) { int k = i; items.Add(new RadialDial.Item { Label = HelpNames[i], Sub = subs[i], Art = Icons.Get(art[i]), Current = Car.Help == i, Pick = () => SetHelp(k) }); }
            items.Add(new RadialDial.Item { Label = "Shift yourself", Sub = Car.Paddles ? "On: plus and minus by your thumbs" : "Off: the car shifts", Art = Icons.Get("shifter"), Current = Car.Paddles, Pick = () => SetPaddles(!Car.Paddles) });
            Hud.OpenDial("Handling", items);
        }

        void SetHelp(int k) { Save.driveHelp = Car.Help = k; Save.Write(); }
        void SetPaddles(bool on) { Save.paddles = Car.Paddles = on; Save.Write(); }
    }
}
