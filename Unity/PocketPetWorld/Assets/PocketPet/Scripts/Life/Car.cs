using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// A drivable car: arcade-feel physics with weight (acceleration, braking, grip that
    /// eases off at speed), spinning and steering wheels, body roll, headlights, brake
    /// lights, a horn and a fuel tank. Also used, without a driver, for town traffic.
    public class Car : MonoBehaviour
    {
        public class Model
        {
            public string Brand, Name, Kit;
            public int Price;
            public float TopSpeed = 22, Accel = 6.5f, Grip = 1f;
            public string Paint;
            public string Full => Brand + " " + Name;
        }

        /// Made-up brands only.
        public static readonly Model[] Lineup =
        {
            new Model { Brand = "Brook", Name = "Wagon", Kit = "sedan", Price = 2500, TopSpeed = 19, Accel = 5f, Paint = "#B8A88E" },
            new Model { Brand = "Vela", Name = "Hatch GT", Kit = "hatchback-sports", Price = 14000, TopSpeed = 27, Accel = 8.5f, Paint = "#D9443A" },
            new Model { Brand = "Kestrel", Name = "Ridge SUV", Kit = "suv", Price = 22000, TopSpeed = 24, Accel = 6.5f, Paint = "#2F4F6F" },
            new Model { Brand = "Arden", Name = "Luxe", Kit = "suv-luxury", Price = 41000, TopSpeed = 28, Accel = 8f, Paint = "#1E1E24" },
            new Model { Brand = "Torro", Name = "Hauler", Kit = "truck", Price = 18000, TopSpeed = 21, Accel = 5.5f, Paint = "#E8E4DC" },
            new Model { Brand = "Solis", Name = "Comet", Kit = "race", Price = 68000, TopSpeed = 36, Accel = 12f, Paint = "#F2C14E" },
        };

        public Model Spec;
        public bool Player;
        public float Speed { get; private set; }       // m/s, negative in reverse
        public float Throttle, Brake, Steer;           // -1..1 inputs
        public bool Reverse;
        public float Fuel = 70;                         // percent
        public bool Lights;
        public bool Running = true;     // engine on
        public Transform Body { get; private set; }
        public Vector3 DriverDoor => transform.position + transform.right * -1.25f;
        public readonly List<Transform> Wheels = new List<Transform>();
        readonly List<Transform> frontWheels = new List<Transform>();
        readonly List<Light> heads = new List<Light>();
        readonly List<Renderer> brakeLights = new List<Renderer>();
        readonly List<Renderer> lamps = new List<Renderer>();
        readonly Dictionary<Transform, Quaternion> wheelBase = new Dictionary<Transform, Quaternion>();
        public bool Ai;                    // moved by a traffic driver, not by physics
        float aiYaw;
        Material brakeOff, brakeOn;
        AudioSource engine, horn;
        float roll, pitch, wheelSpin;
        public float Length = 4.2f, Width = 1.9f;
        public static readonly List<Car> All = new List<Car>();
        public static readonly List<Rect> Solids = new List<Rect>();   // building footprints to bump into

        public static Car Spawn(Transform parent, Model spec, Vector3 at, float yaw, string kit = null, float width = 2.1f)
        {
            var go = new GameObject(spec.Full);
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            go.transform.rotation = Quaternion.Euler(0, yaw, 0);
            var c = go.AddComponent<Car>();
            c.Spec = spec;
            c.Body = new GameObject("Body").transform;
            c.Body.SetParent(go.transform, false);
            var prefab = Catalog.Find(kit ?? spec.Kit, "sedan", "suv");
            if (prefab != null)
            {
                var m = Instantiate(prefab, c.Body);
                m.name = prefab.name;
                // The kit's cars face +Z already.
                Catalog.Fit(c.Body, m.transform, new Vector3(width, 0, 20f), true);
                var b = Catalog.LocalBounds(c.Body, m.transform);
                c.Length = b.size.z; c.Width = b.size.x;
                foreach (var t in m.GetComponentsInChildren<Transform>())
                {
                    string n = t.name.ToLowerInvariant();
                    if (n.Contains("wheel") && t.GetComponent<Renderer>() != null)
                    {
                        c.Wheels.Add(t);
                        c.wheelBase[t] = t.localRotation;
                        var local = c.Body.InverseTransformPoint(t.position);
                        if (local.z > 0) c.frontWheels.Add(t);
                    }
                }
                foreach (var r in m.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }
            else
            {
                Shapes.RoundedBox(c.Body, new Vector3(0, 0.7f, 0), new Vector3(1.9f, 0.9f, 4.2f), Shapes.Mat(Shapes.Hex(spec.Paint), 0.7f), "Shell", false, 0.25f);
                Shapes.RoundedBox(c.Body, new Vector3(0, 1.3f, -0.3f), new Vector3(1.6f, 0.6f, 2.0f), Shapes.Mat(new Color(0.2f, 0.25f, 0.3f), 0.9f), "Cabin", false, 0.2f);
            }
            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0, 0.8f, 0);
            col.size = new Vector3(c.Width, 1.6f, c.Length);
            // Headlights.
            foreach (var side in new[] { -0.6f, 0.6f })
            {
                var l = new GameObject("Headlight").AddComponent<Light>();
                l.transform.SetParent(go.transform, false);
                l.transform.localPosition = new Vector3(side, 0.7f, c.Length / 2);
                l.transform.localRotation = Quaternion.Euler(12, 0, 0);
                l.type = LightType.Spot; l.spotAngle = 55; l.range = 16; l.intensity = 2.2f;
                l.color = Shapes.Hex("#FFF1D6");
                l.enabled = false;
                c.heads.Add(l);
            }
            foreach (var side in new[] { -0.62f, 0.62f })
            {
                var r = Shapes.RoundedBox(go.transform, new Vector3(side, 0.72f, c.Length / 2 - 0.02f), new Vector3(0.34f, 0.14f, 0.06f), Shapes.Mat(Shapes.Hex("#E8E6DA"), 0.9f), "Headlamp", false, 0.03f).GetComponent<Renderer>();
                c.lamps.Add(r);
            }
            c.brakeOff = Shapes.Mat(Shapes.Hex("#5A1414"), 0.6f);
            c.brakeOn = Shapes.Glow(Shapes.Hex("#FF2A2A"));
            foreach (var side in new[] { -0.7f, 0.7f })
            {
                var r = Shapes.RoundedBox(go.transform, new Vector3(side, 0.78f, -c.Length / 2 + 0.02f), new Vector3(0.32f, 0.12f, 0.05f), c.brakeOff, "Brake light", false, 0.02f).GetComponent<Renderer>();
                c.brakeLights.Add(r);
            }
            All.Add(c);
            return c;
        }

        void OnDestroy() { All.Remove(this); }

        public void SetUpSound()
        {
            engine = gameObject.AddComponent<AudioSource>();
            engine.loop = true;
            engine.playOnAwake = false;
            engine.volume = 0.0f;
            engine.clip = EngineHum();
            engine.Play();
            horn = gameObject.AddComponent<AudioSource>();
            horn.playOnAwake = false;
            horn.clip = HornTone();
        }

        public void Honk() { if (horn != null) horn.Play(); }

        static AudioClip engineClip, hornClip;

        /// A soft synthesized engine hum, pitched up with speed.
        static AudioClip EngineHum()
        {
            if (engineClip != null) return engineClip;
            int rate = 22050, n = rate;
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                data[i] = 0.35f * Mathf.Sin(2 * Mathf.PI * 55 * t) + 0.2f * Mathf.Sin(2 * Mathf.PI * 110 * t + 0.3f) + 0.1f * Mathf.Sin(2 * Mathf.PI * 165 * t) + 0.05f * (Mathf.PerlinNoise(t * 400, 0) - 0.5f);
            }
            engineClip = AudioClip.Create("Engine", n, 1, rate, false);
            engineClip.SetData(data, 0);
            return engineClip;
        }

        static AudioClip HornTone()
        {
            if (hornClip != null) return hornClip;
            int rate = 22050, n = rate / 2;
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                float env = Mathf.Clamp01(t * 30) * Mathf.Clamp01((0.5f - t) * 20);
                data[i] = env * 0.4f * (Mathf.Sign(Mathf.Sin(2 * Mathf.PI * 392 * t)) * 0.5f + Mathf.Sign(Mathf.Sin(2 * Mathf.PI * 494 * t)) * 0.5f);
            }
            hornClip = AudioClip.Create("Horn", n, 1, rate, false);
            hornClip.SetData(data, 0);
            return hornClip;
        }

        public void SetLights(bool on)
        {
            if (Lights == on && lampsSet) return;
            Lights = on; lampsSet = true;
            if (Player) foreach (var l in heads) l.enabled = on;
            var m = on ? Shapes.Glow(Shapes.Hex("#FFF4D2")) : Shapes.Mat(Shapes.Hex("#E8E6DA"), 0.9f);
            foreach (var r in lamps) r.sharedMaterial = m;
        }

        bool lampsSet;

        /// Traffic drivers place the car themselves and tell it how fast it goes.
        public void Drive(Vector3 position, Quaternion rotation, float speed, bool braking)
        {
            float dt = Mathf.Max(Time.deltaTime, 1e-4f);
            float turn = Mathf.DeltaAngle(transform.eulerAngles.y, rotation.eulerAngles.y) / dt;
            transform.SetPositionAndRotation(position, rotation);
            Speed = speed;
            Animate(dt, turn, 0, braking ? 1 : 0, 0);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0 || Ai) return;
            float top = Spec.TopSpeed * (Player ? 1 : 0.55f);
            bool empty = Player && Fuel <= 0;
            float gas = empty ? 0 : Throttle;
            // Engine force, braking and rolling drag.
            if (!Reverse) Speed += gas * Spec.Accel * (1 - Mathf.Clamp01(Speed / top) * 0.85f) * dt;
            else Speed -= gas * Spec.Accel * 0.5f * dt;
            if (Brake > 0) Speed = Mathf.MoveTowards(Speed, 0, Brake * 14f * dt);
            Speed = Mathf.MoveTowards(Speed, 0, (0.6f + Mathf.Abs(Speed) * 0.04f) * dt);
            Speed = Mathf.Clamp(Speed, Reverse ? -7 : -0.5f, top);

            // Steering: tighter at low speed, gentler at high speed.
            float steerAngle = Steer * Mathf.Lerp(34, 12, Mathf.Clamp01(Mathf.Abs(Speed) / 26)) * Spec.Grip;
            float turnRate = Speed / Mathf.Max(Length * 0.62f, 1) * Mathf.Tan(steerAngle * Mathf.Deg2Rad) * Mathf.Rad2Deg;
            transform.Rotate(0, turnRate * dt, 0);
            var next = transform.position + transform.forward * Speed * dt;
            if (Player && Blocked(next)) { if (Mathf.Abs(Speed) > 4) Bumped?.Invoke(Mathf.Abs(Speed)); Speed *= -0.25f; }
            else transform.position = next;
            if (Player) Fuel = Mathf.Max(0, Fuel - Mathf.Abs(Speed) * dt * 0.012f);

            Animate(dt, turnRate, gas, Brake, steerAngle);
        }

        void Animate(float dt, float turnRate, float gas, float brake, float steerAngle)
        {
            // Body roll and pitch for weight.
            roll = Mathf.Lerp(roll, -turnRate * Mathf.Abs(Speed) * 0.0035f, dt * 4);
            float acc = (gas - brake) * 2.2f;
            pitch = Mathf.Lerp(pitch, -acc * 0.9f, dt * 3);
            Body.localRotation = Quaternion.Euler(Mathf.Clamp(pitch, -3, 3), 0, Mathf.Clamp(roll, -4, 4));
            wheelSpin += Speed * dt / 0.36f * Mathf.Rad2Deg;
            if (Ai) steerAngle = Mathf.Clamp(turnRate * 0.25f, -30, 30);
            foreach (var w in Wheels)
            {
                bool front = frontWheels.Contains(w);
                var spin = Quaternion.Euler(wheelSpin, 0, 0) * wheelBase[w];
                w.localRotation = front ? Quaternion.Euler(0, steerAngle, 0) * spin : spin;
            }
            bool braking = brake > 0.05f || (Speed < -0.1f && Throttle > 0);
            foreach (var r in brakeLights) r.sharedMaterial = braking ? brakeOn : brakeOff;
            if (engine != null)
            {
                float top = Spec.TopSpeed;
                engine.volume = Mathf.Lerp(engine.volume, Player && Running ? 0.12f + Mathf.Abs(Speed) / top * 0.2f : 0, dt * 4);
                engine.pitch = 0.7f + Mathf.Abs(Speed) / top * 1.3f + gas * 0.15f;
            }
        }

        public event System.Action<float> Bumped;

        bool Blocked(Vector3 p)
        {
            var front = p + transform.forward * Mathf.Sign(Speed) * Length * 0.45f;
            foreach (var r in Solids) if (r.Contains(new Vector2(front.x, front.z))) return true;
            foreach (var other in All)
            {
                if (other == this) continue;
                if ((other.transform.position - front).sqrMagnitude < 1.6f * 1.6f) return true;
            }
            return false;
        }

        public void Stop() { Speed = 0; Throttle = Brake = 0; }

        public float Kmh => Mathf.Abs(Speed) * 3.6f;
    }
}
