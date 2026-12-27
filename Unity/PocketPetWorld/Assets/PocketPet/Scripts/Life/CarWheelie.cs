using UnityEngine;

namespace PocketPet
{
    /// Riding on the back wheel. Hold WHEELIE with the gas on and the front comes up; near the balance point
    /// it slows right down and hangs there. Keep both down and it creeps on past until it loops out, let the gas
    /// go for a moment and it sinks back, let the pedal go and it comes down.
    public partial class Car
    {
        public float Wheelie { get; private set; }          // degrees the front is up
        public event System.Action LoopedOut;               // you went over backwards
        public event System.Action<float> WheelDown;        // the front touched down from this many degrees
        public const float TooFar = 76;
        float wheelieV;

        void WheelieTick(float dt, float gas)
        {
            float balance = Spec.Balance; if (balance <= 0) return;
            bool pull = Handbrake && !Drifting && !Reverse && gas > 0.2f && Speed > 2.2f && !Airborne;
            float want;
            if (Brake > 0.1f) want = -110;                                         // the back brake brings it straight down
            else if (pull) want = Wheelie < balance ? Mathf.Lerp(8, 62 * gas, Mathf.Clamp01((balance - Wheelie) / 20)) : 8 + (Wheelie - balance) * 0.7f;
            else if (Handbrake && Speed > 2.2f && Wheelie > 1) want = -26;         // off the gas: it sinks, and you can catch it again
            else want = -62;
            if (Speed < 1.5f) want = -80;
            wheelieV = Mathf.MoveTowards(wheelieV, want, 300 * dt);
            float was = Wheelie;
            Wheelie = Mathf.Max(0, Wheelie + wheelieV * dt);
            if (Wheelie <= 0) { wheelieV = Mathf.Max(0, wheelieV); if (was > 0.5f) WheelDown?.Invoke(wheelieTop); wheelieTop = 0; }
            else wheelieTop = Mathf.Max(wheelieTop, Wheelie);
            if (Wheelie > TooFar) { Wheelie = wheelieV = wheelieTop = 0; LoopedOut?.Invoke(); }
        }
        float wheelieTop;

        /// Tests: puts the front up at once.
        public void SetWheelie(float degrees) { Wheelie = degrees; wheelieV = 0; }
    }
}
