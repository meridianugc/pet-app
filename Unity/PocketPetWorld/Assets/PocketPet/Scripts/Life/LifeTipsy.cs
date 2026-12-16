using UnityEngine;

namespace PocketPet
{
    /// Drinks at the bar leave you tipsy for a few minutes: the view sways and smears, edges blur,
    /// your walk wanders and lurches, and the car drifts in its lane. A cop who sees you swerving pulls you over.
    public partial class Life
    {
        float tipsyTold, duiClock;

        /// How woozy you are right now, 0..1. One drink is a light buzz; four is a mess.
        float Woozy => Mathf.Clamp01((Save.buzz - 0.4f) / 3.2f);

        void Sip(float drinks)
        {
            float before = Woozy;
            Save.buzz = Mathf.Min(5f, Save.buzz + drinks);
            if (Woozy > 0.25f && before <= 0.25f && Time.time - tipsyTold > 60) { tipsyTold = Time.time; Toast("Whoa. That one hit. Take it easy for a bit."); }
            else if (Woozy > 0.7f && before <= 0.7f) Toast("The room is spinning. Maybe call a Hopp ride home.", true);
        }

        void TipsyTick()
        {
            if (Save.buzz > 0) Save.buzz = Mathf.Max(0, Save.buzz - Time.deltaTime / 55f);
            float w = Woozy;
            CameraRig.Woozy = Mathf.MoveTowards(CameraRig.Woozy, w, Time.unscaledDeltaTime * 0.5f);
            Lighting.SetWoozy(CameraRig.Woozy);
            if (InCar && MyCar != null && CameraRig.Woozy > 0.35f) DuiTick();
        }

        /// The walk wanders: the heading weaves, and now and then you lurch a step sideways.
        Vector3 TipsyWalk(Vector3 dir)
        {
            float w = CameraRig.Woozy;
            if (w < 0.02f || dir.sqrMagnitude < 0.0004f) return dir;
            float t = Time.time;
            float weave = (Mathf.Sin(t * 1.3f) * 0.7f + Mathf.Sin(t * 2.9f + 1.7f) * 0.3f) * 38f * w;
            var d = Quaternion.Euler(0, weave, 0) * dir;
            float lurch = Mathf.Pow(Mathf.Max(0, Mathf.Sin(t * 0.83f)), 14f);   // a quick stumble every ~7 s
            if (lurch > 0.01f) d += Quaternion.Euler(0, 90, 0) * dir.normalized * lurch * 0.9f * w * Mathf.Sign(Mathf.Sin(t * 0.21f));
            return Vector3.ClampMagnitude(d, dir.magnitude * (1 - 0.25f * w) + lurch * 0.4f * w);
        }

        /// Steering drifts like the wheel is loose.
        float TipsySteer(float steer)
        {
            float w = CameraRig.Woozy;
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
