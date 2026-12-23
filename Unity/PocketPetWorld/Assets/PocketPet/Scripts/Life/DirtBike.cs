using UnityEngine;

namespace PocketPet
{
    /// The motocross bike you call from your phone. It drives as a Car (narrow, light, off-road), and this
    /// is everything you see: it leans into turns, lifts the front wheel off the line, turns its bars, spins
    /// its wheels, and carries its rider with hands on the grips, boots on the pegs and a helmet on.
    [DefaultExecutionOrder(70)]
    public class DirtBike : MonoBehaviour
    {
        public static readonly Car.Model Spec = new Car.Model
        {
            Brand = "Cobalt", Name = "MX 450", Kit = "moto", Engine = "moto", Bike = true, OffRoad = true, Width = 0.72f,
            TopSpeed = 30, Accel = 12.5f, Grip = 1.15f, Drift = 1.1f, Drag = 0.95f, Paint = "#1F6BFF",
            Build = c => c.gameObject.AddComponent<DirtBike>().Make(c),
        };

        /// Where Mochi sits, behind you.
        public Transform Perch { get; private set; }

        Car car;
        Transform fork, front, back, helmet;
        Avatar rider;
        readonly RiderRig bones = new RiderRig();
        Vector3 posWas;
        float yawWas, lean, steer, spin, wheelie, crouch, nose;
        Quaternion wrote;
        /// Whoever sits on the perch moves with the bike, after it has leaned.
        public Dog Passenger;
        public Vector2 Off;            // test report: how far each wrist is from its grip

        void Make(Car c)
        {
            car = c;
            Town.BuildDirtBike(c.Body, c.Spec.Paint, out fork, out front, out back);
            Perch = new GameObject("Perch").transform; Perch.SetParent(c.Body, false); Perch.localPosition = new Vector3(0, 0.965f, -0.52f);
            c.Length = 2.1f; c.Width = 0.72f;
            posWas = transform.position; yawWas = transform.eulerAngles.y;
        }

        /// Someone climbs on, dressed as they are.
        public void Seat(string model, int skin, int hair, int top, int bottom, int under, int socks, int shoes)
        {
            Empty();
            rider = Avatar.Spawn(car.Body, model, skin, hair, top, bottom, "Rider", under, socks, shoes);
            rider.AutoLook = false; rider.Fade = 1000;
            rider.Play("sitdown"); rider.Freeze("sitdown");
            bones.Find(rider);
            helmet = Town.MotoHelmet(car.Body, car.Spec.Paint);
            Settle(0);
        }

        public void Empty()
        {
            if (rider != null) Destroy(rider.gameObject);
            if (helmet != null) Destroy(helmet.gameObject);
            rider = null; helmet = null;
        }

        void LateUpdate() => Settle(Time.deltaTime);

        void Settle(float dt)
        {
            var p = transform.position; float yaw = transform.eulerAngles.y;
            if (dt > 0)
            {
                float turn = Mathf.DeltaAngle(yawWas, yaw) / dt, v = Vector3.Dot(p - posWas, transform.forward) / dt;
                if (Mathf.Abs(v) > 60) { v = 0; turn = 0; }                // it was put somewhere else
                bool ridden = rider != null || Mathf.Abs(v) > 0.5f;
                float want = ridden ? Mathf.Clamp(Mathf.Atan(v * turn * Mathf.Deg2Rad / 9.81f) * Mathf.Rad2Deg, -46, 46) : -9;    // left alone: over on its stand
                lean = Mathf.Lerp(lean, want, 1 - Mathf.Exp(-dt * 8));
                float bars = car.Player ? car.Steer * Mathf.Lerp(32, 5, Mathf.Abs(v) / 16) : ridden ? Mathf.Clamp(turn * 0.15f, -25, 25) : -18;
                steer = Mathf.Lerp(steer, bars, 1 - Mathf.Exp(-dt * 10));
                spin = Mathf.Repeat(spin + v * dt / Town.MotoBack * Mathf.Rad2Deg, 360);
                // Hard on the gas from low speed, the front comes up; on the brakes it dives.
                float lift = car.Player && !car.Reverse && !car.Airborne ? car.Throttle * Mathf.Clamp01(Mathf.InverseLerp(0.3f, 3, v)) * Mathf.Lerp(13, 0, v / 15) * (1 - Mathf.Abs(car.Steer)) - car.Brake * Mathf.Clamp01(v / 8) * 2.5f : 0;
                wheelie = Mathf.Lerp(wheelie, lift, 1 - Mathf.Exp(-dt * 5));
                crouch = Mathf.Lerp(crouch, Mathf.Clamp01(Mathf.Abs(v) / 24), 1 - Mathf.Exp(-dt * 3));
            }
            posWas = p; yawWas = yaw;
            // The slope of the ground comes from the car; the lean and the wheelie are the bike's own.
            var body = car.Body;
            if (!body.localRotation.Equals(wrote)) nose = Mathf.DeltaAngle(0, body.localEulerAngles.x);      // set by the car since last time
            float up = Mathf.Max(wheelie, 0);
            var pivot = new Vector3(0, 0, Town.MotoBackHub.z);             // it lifts about where the back tire touches down
            body.localRotation = Quaternion.Euler(nose - up, 0, -lean); wrote = body.localRotation;
            body.localPosition = Quaternion.Euler(nose, 0, 0) * pivot - Quaternion.Euler(nose - up, 0, 0) * pivot;
            fork.localRotation = Quaternion.Euler(-Town.MotoRake, 0, 0) * Quaternion.Euler(0, steer, 0);
            front.localRotation = Quaternion.Euler(spin, 0, 0); back.localRotation = Quaternion.Euler(spin, 0, 0);
            if (rider != null) Pose();
            if (Passenger != null) Passenger.HoldOn();
        }

        void Pose()
        {
            if (rider.Current != "sitdown") rider.Freeze("sitdown");
            if (!bones.Ready) bones.Find(rider);
            var b = rider.Body; var bike = car.Body;
            if (b == null) return;
            // Your weight goes forward as the front lifts and as you get going.
            b.localPosition = Town.MotoSeat + new Vector3(0, -0.02f, 0.03f * crouch);
            b.localRotation = Quaternion.identity;
            Vector3 Grip(int e) => fork.TransformPoint(new Vector3(e * Town.MotoGrip.x, Town.MotoGrip.y, Town.MotoGrip.z));
            bones.Lean(bike, 22 + crouch * 16, Grip(-1), Grip(1));
            foreach (int e in new[] { -1, 1 })
            {
                bones.Leg(e, bike, bike.TransformPoint(new Vector3(e * Town.MotoPeg.x, Town.MotoPeg.y + 0.1f, Town.MotoPeg.z - 0.09f)), 0.35f);
                float miss = bones.Hold(e, bike, fork, Grip(e), 0.9f, 0.25f);
                if (e < 0) Off.x = miss; else Off.y = miss;
            }
            if (helmet == null || bones.Head == null) return;
            var look = Quaternion.LookRotation(bike.forward, Vector3.Slerp(bike.up, Vector3.up, 0.45f)) * Quaternion.Euler(6, steer * 0.5f, 0);
            helmet.SetPositionAndRotation(bones.Head.position + look * new Vector3(0, 0.018f, 0.01f), look);
        }
    }
}
