using UnityEngine;

namespace PocketPet
{
    /// Drinks at the bar leave you tipsy for a few minutes: the view sways and smears, edges blur,
    /// your walk wanders and lurches, and the car drifts in its lane. A cop who sees you swerving pulls you over.
    public partial class Life
    {
        float tipsyTold, duiClock;

        /// How woozy you are right now, 0..1. One drink shows (0.42), two and you weave (0.67), four is a mess (0.89).
        float Woozy => 1 - Mathf.Exp(-0.55f * Save.buzz);

        void Sip(float drinks)
        {
            float before = Woozy;
            Save.buzz = Mathf.Min(5f, Save.buzz + drinks);
            showUntil = CameraRig.Clock + 5; drunkLine = Mathf.Min(drunkLine, 6);
            if (Woozy > 0.6f && before <= 0.6f && Time.time - tipsyTold > 60) { tipsyTold = Time.time; Toast("Whoa. That one hit. Take it easy for a bit."); }
            else if (Woozy > 0.8f && before <= 0.8f) Toast("The room is spinning. Maybe call a Hopp ride home.", true);
        }

        void TipsyTick()
        {
            if (Save.buzz > 0) Save.buzz = Mathf.Max(0, Save.buzz - Time.deltaTime / 100f);
            float w = Woozy;
            CameraRig.Woozy = Mathf.MoveTowards(CameraRig.Woozy, w, Time.unscaledDeltaTime * 0.5f);
            Lighting.SetWoozy(CameraRig.Woozy);
            if (InCar && MyCar != null && CameraRig.Woozy > 0.5f) DuiTick();
        }

        /// The walk wanders: the heading weaves, and when you lose your balance (Wobble.cs) you go a step or two with it, even
        /// standing still. High, you're simply in no hurry.
        Vector3 TipsyWalk(Vector3 dir)
        {
            float w = CameraRig.Woozy, h = CameraRig.High; if (w < 0.02f && h < 0.02f) return dir;
            bool still = dir.sqrMagnitude < 0.0004f; float trip = 0, side = 1; if (CanStagger) { var b = Wobble.On(You.Look); trip = b.Stumble; side = b.Side; }
            if (still) return trip > 0.25f ? (You.transform.right * side * 0.9f + You.transform.forward * 0.35f).normalized * 0.34f * trip : dir;
            float t = Time.time; if (Aloft) w *= 0.25f;         // nobody dances along the edge of a roof
            float weave = (Mathf.Sin(t * 1.3f) * 0.7f + Mathf.Sin(t * 2.9f + 1.7f) * 0.3f) * 36f * w + Mathf.Sin(t * 0.6f) * 7f * h;
            var d = Quaternion.Euler(0, weave, 0) * dir; if (trip > 0.02f) d += Quaternion.Euler(0, 90 * side, 0) * dir.normalized * trip * 0.7f * w;
            return Vector3.ClampMagnitude(d, dir.magnitude * (1 - 0.25f * w) * (1 - 0.30f * h) + trip * 0.3f * w);
        }

        /// Steering drifts like the wheel is loose.
        float TipsySteer(float steer)
        {
            float w = Mathf.Pow(CameraRig.Woozy, 1.5f) + 0.15f * CameraRig.High;
            if (w < 0.02f) return steer;
            float t = Time.time;
            return Mathf.Clamp(steer + (Mathf.Sin(t * 0.9f) * 0.6f + Mathf.Sin(t * 2.3f + 0.6f) * 0.4f) * 0.32f * w, -1, 1);
        }

        void DuiTick()
        {
            duiClock += Time.deltaTime;
            if (duiClock < 12f) return;
            duiClock = 0;
            if (Save.wanted > 0 || PartnerAround) return;
            bool near = false;
            foreach (var p in patrols) if (p.Car != null && (p.Car.transform.position - MyCar.transform.position).sqrMagnitude < 38f * 38f) near = true;
            if (!near || Random.value > 0.5f) return;
            Save.wanted = 1;
            lostFor = 0;
            copClock = 2.5f;
            Toast("A cruiser saw you swerving. Lights on! Lose them or pull over.", true);
        }
    }
}
