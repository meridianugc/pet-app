using UnityEngine;

namespace PocketPet
{
    /// How cars slide at Sidewinder Drift Park. The stick picks how sideways you want to be and the path
    /// follows the angle, so you steer the line with the slide itself. Spec.Drift decides how far over a car
    /// can hang and how easily it hangs there; big power tuned for straights makes the tail snap around.
    /// Street drifting elsewhere is untouched (see Car.Update).
    public partial class Car
    {
        public bool Park, OffTrack;        // on the park's slick surface, and off it on the grass
        public bool Ghost;                 // other cars pass through it (your rival, mid-battle)
        public float AiSlip;               // how sideways a computer-driven car is
        public int Spins { get; private set; }
        public bool Spinning => spinLeft > 0;

        float spinLeft, overHeat, spinFrom, straightFor;
        const float SpinTime = 1.3f;

        /// More engine than the tires can use: 0 for a stock car, 1 and up for a dragster on drift tires.
        public static float WildOf(Model m) => Mathf.Clamp01((m.SlideAccel / 13f - 1) / 2.2f) / (m.Drift * m.Drift);
        /// Past this many degrees the car starts to come around on you.
        public static float SpinAngle(Model m) => 30 + 27 * m.Drift;
        /// The slick surface only takes so much power, so a big build is a little quicker here, not a rocket.
        float SlickPull => Mathf.Min(Spec.SlideAccel, 10) + Mathf.Max(0, Spec.SlideAccel - 10) * 0.12f;

        /// Grip while sliding: gas breaks the back end loose, lifting lets it bite.
        public static float SlideGrip(Model m, float gas) => 0.95f / m.Drift * (1.3f - 0.42f * gas);
        public static float SlidePace(float speed) => Mathf.Min(1, 17.5f / Mathf.Max(speed, 8));

        /// One small step of a slide (Car.Update cuts the frame into them, so a slide feels the same
        /// and spins no easier when the phone drops frames).
        void Slide(float dt, float gas)
        {
            SlideStep(dt, gas);
            Terrain(dt);
            Fuel = Mathf.Max(0, Fuel - Mathf.Abs(Speed) * dt * 0.012f);
        }

        void SlideStep(float dt, float gas)
        {
            float yaw = transform.eulerAngles.y;
            if (spinLeft > 0)
            {
                // All the way round once, scrubbing speed, and you come out pointing down the road again.
                spinLeft -= dt;
                float done = Mathf.Pow(1 - Mathf.Max(spinLeft, 0) / SpinTime, 0.8f);
                Slip = Mathf.Lerp(spinFrom, 360 * Mathf.Sign(spinFrom), done);
                yaw = moveYaw + Slip;
                Speed = Mathf.MoveTowards(Speed, Mathf.Min(Speed, 4), 13 * dt);
                if (spinLeft <= 0) { yaw = moveYaw; Slip = 0; Drifting = false; }
            }
            else
            {
                float hold = Spec.Drift;
                float want = steerSmooth * 78 + (Mathf.PerlinNoise(Time.time * 1.4f, 7.3f) - 0.5f) * 28 * WildOf(Spec) * gas;
                float g = SlideGrip(Spec, gas) * (Handbrake ? 0.72f : 1);
                float turn = Mathf.Clamp(g * Slip + 3 * (1 + hold) / 2 * (Handbrake ? 1.2f : 1) * (want - Slip), -190, 190);
                yaw += turn * dt;
                moveYaw += g * Slip * SlidePace(Speed) * dt;
                Slip = Mathf.DeltaAngle(moveYaw, yaw);
                Speed -= 6.5f * Mathf.Sin(Mathf.Min(90, Mathf.Abs(Slip)) * Mathf.Deg2Rad) / (1 + (hold - 1) * 0.6f) * Mathf.Min(1, Mathf.Abs(Speed) / 8) * dt;
                if (Handbrake) Speed -= 2 * dt;
                Speed = Mathf.Max(0, Speed);
                float over = Mathf.Abs(Slip) - SpinAngle(Spec);
                overHeat = over > 0 ? overHeat + dt * (1 + over / 8) : Mathf.Max(0, overHeat - dt * 1.5f);
                if (overHeat > 0.7f) { overHeat = 0; spinLeft = SpinTime; spinFrom = Slip; Spins++; }
                // Straighten up and stay straight, and the tires hook up again.
                straightFor = !Handbrake && Mathf.Abs(Slip) < 6 && Mathf.Abs(steerSmooth) < 0.25f ? straightFor + dt : 0;
                if (straightFor > 0.9f || Speed < 4) { Drifting = false; straightFor = 0; }
            }
            transform.rotation = Quaternion.Euler(0, yaw, 0);
            var next = transform.position + Quaternion.Euler(0, moveYaw, 0) * Vector3.forward * Speed * dt;
            Travel(next, dt);
        }

        // ---------- Black lines on the asphalt ----------

        TrailRenderer rubberL, rubberR;

        void Rubber()
        {
            bool on = (AiSlip != 0 || Park && !OffTrack) && Mathf.Abs(Slip) > 12 && Mathf.Abs(Speed) > 4 && !Norrland.SnowAt(transform.position);
            // Out on the road: sliding, standing on the brakes, or knocked sideways. Not on sand, snow or soaked roads.
            if (!on && (Weighty || Loose))
                on = (Loose ? Mathf.Abs(Vector3.Dot(knock, transform.right)) > 2 : HardBraking || Spin > 0.45f || Mathf.Abs(Slip) > 10 && Mathf.Abs(Speed) > 5)
                    && !Airborne && Surf.Wet < 0.5f && !Dunes.OnSand(transform.position) && !Mtn.Snowy(transform.position) && !Norrland.SnowAt(transform.position) && Season.DeepAt(transform.position) < 0.15f;
            if (rubberL == null)
            {
                if (!on) return;
                TrailRenderer Make(float x)
                {
                    var go = new GameObject("Rubber");
                    go.transform.SetParent(transform, false);
                    go.transform.localPosition = new Vector3(x, 0.045f, -Length * 0.32f);
                    go.transform.localRotation = Quaternion.Euler(90, 0, 0);      // lies flat, seen from above
                    var t = go.AddComponent<TrailRenderer>();
                    t.alignment = LineAlignment.TransformZ; t.generateLightingData = true;
                    t.time = Player ? 25 : 14; t.minVertexDistance = 0.6f; t.startWidth = t.endWidth = 0.24f;
                    t.sharedMaterial = Shapes.Mat(new Color(0.05f, 0.05f, 0.055f), 0.05f);
                    t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    return t;
                }
                rubberL = Make(-Width * 0.4f); rubberR = Make(Width * 0.4f);
            }
            rubberL.emitting = rubberR.emitting = on;
        }
    }
}
