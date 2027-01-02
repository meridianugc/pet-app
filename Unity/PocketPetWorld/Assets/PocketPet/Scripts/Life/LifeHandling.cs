using UnityEngine;

namespace PocketPet
{
    /// How your own gun behaves in your hands. Every gun climbs and drifts in its own way, the same each time, so you can
    /// learn to hold it down. The first shot from a steady aim goes where you point. Let go and the view settles back.
    public partial class Life
    {
        int shotRun; float runAt = -9, owedUp, owedSide, pitchWas, yawWas;

        /// This shot's share of the kick: up, and to which side (-1..1). Only a little of it is luck.
        (float up, float side) Climb(int g, Arms.Gun gun)
        {
            if (Time.time - runAt > Mathf.Max(0.3f, gun.Rate * 2.2f)) shotRun = 0;
            runAt = Time.time; int n = shotRun++;
            return Pattern(g, n, Random.Range(-1f, 1f));
        }

        static (float up, float side) Pattern(int g, int n, float luck)
        {
            // Straight up at first, then it wanders, each gun to its own side first.
            float way = g * 7 % 2 == 0 ? 1 : -1, wide = Mathf.Clamp01((n - 2) / 5f), turn = 5 + g * 3 % 4;
            float up = n == 0 ? 0.85f : n < 7 ? 1.05f : 0.7f;
            return (up, Mathf.Clamp(way * wide * Mathf.Sin((n - 2) / turn * Mathf.PI * 0.8f) * 0.9f + luck * 0.25f, -1, 1));
        }

        /// The first shot after a pause, aimed and standing still.
        bool FirstShot(Arms.Gun gun) => Aiming && !You.Moving && bloom < 0.05f && Time.time - runAt > Mathf.Max(0.3f, gun.Rate * 2.2f);

        /// What the last burst pushed your view up and aside by, given back once you let go. Whatever you pulled down yourself is yours already.
        void Kicked(float up, float side) { owedUp += up * 0.35f; owedSide += side * 0.35f; pitchWas = Rig.ShoulderPitch; yawWas = Rig.Yaw; }

        void SettleTick(float dt)
        {
            if (owedUp <= 0.01f && Mathf.Abs(owedSide) <= 0.01f) { owedUp = owedSide = 0; return; }
            float pulled = Rig.ShoulderPitch - pitchWas, turned = Mathf.DeltaAngle(yawWas, Rig.Yaw);
            if (pulled > 0) owedUp = Mathf.Max(0, owedUp - pulled);
            if (Mathf.Abs(turned) > 1.5f || pulled < -1.5f) owedUp = owedSide = 0;        // you've turned to something else
            if (Time.time - runAt > 0.14f)
            {
                float k = 1 - Mathf.Exp(-dt * 7), a = owedUp * k, b = owedSide * k;
                Rig.ShoulderPitch += a; Rig.Yaw -= b; owedUp -= a; owedSide -= b;
            }
            pitchWas = Rig.ShoulderPitch; yawWas = Rig.Yaw;
        }
    }
}
