using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// A drivable car: arcade-feel physics with weight (acceleration, braking, grip that
    /// eases off at speed), spinning and steering wheels, body roll, headlights, brake
    /// lights, a horn and a fuel tank. Also used, without a driver, for town traffic.
    public partial class Car : MonoBehaviour
    {
        public partial class Model
        {
            public string Brand, Name, Kit;
            public int Price;
            public float Grip = 1f;                // TopSpeed and Accel: see CarPower.cs
            public float Drag = 1f;               // what it's built for: how hard it pulls in a straight line at the strip...
            public float Drift = 1f;              // ...and how well it holds a slide (deeper angle, less speed scrubbed)
            public float Chassis = 1f;            // how much quicker gearing, tires and weight make it (not horsepower)
            public float BrakePower = 1f, Loud = 1f;   // performance parts: big brakes, a free-flowing exhaust
            public string Paint;
            public float Width;                   // total width in meters (0 = the usual 2.1)
            public string Engine;                 // which engine you hear (null = decided by the kit)
            public bool OffRoad;                  // keeps its speed and grip on sand
            public bool Boat;                     // floats: drives on open water only
            public bool Sled;                     // a snowmobile: full grip on snow, crawls on bare road
            public bool Bike;                     // two wheels: leans into turns, one headlight, the rider in plain sight (DirtBike)
            public bool Slides;                   // a supermoto: turning hard on the wheelie pedal steps the back out instead
            public float Balance;                 // degrees nose up where a wheelie balances (0 = it won't)
            public System.Action<Car> Build;      // a vehicle built from shapes instead of a kit model
            public string Full => Brand + " " + Name;
        }

        /// Made-up brands, plus a few real cars Trenton asked for (private TestFlight app).
        /// Real cars carry the factory's own figures; made-up ones borrow those of the car they look like.
        public static readonly Model[] Lineup = WithBrands(new[]
        {
            new Model { Brand = "Brook", Name = "Wagon", Kit = "bl-wagon", Width = 2.01f, Grip = 0.9f, Drag = 0.94f, Drift = 0.85f, Price = 2500, TopSpeed = 19, Accel = 5f, Paint = "#B8A88E", Hp = 130, Torque = 140, Weight = 3100, TopMph = 112, Sixty = 10.2f, Drive = "fwd" },
            new Model { Brand = "Vela", Name = "Hatch GT", Kit = "bl-hatch", Width = 1.95f, Grip = 1.04f, Drag = 0.96f, Drift = 0.95f, Price = 14000, TopSpeed = 27, Accel = 8.5f, Paint = "#D9443A", Hp = 228, Torque = 258, Weight = 3130, TopMph = 150, Sixty = 6.0f, Drive = "fwd" },
            new Model { Brand = "Kestrel", Name = "Ridge SUV", Kit = "bl-suv", Width = 2.06f, Grip = 0.88f, Drag = 0.94f, Drift = 0.75f, Price = 22000, TopSpeed = 24, Accel = 6.5f, Paint = "#2F4F6F", Hp = 295, Torque = 263, Weight = 4450, TopMph = 124, Sixty = 7.2f, Drive = "awd" },
            new Model { Brand = "Arden", Name = "Luxe", Kit = "bl-luxe", Width = 2.09f, Grip = 1.02f, Drag = 1f, Drift = 0.95f, Price = 41000, TopSpeed = 28, Accel = 8f, Paint = "#1E1E24", Hp = 335, Torque = 332, Weight = 4100, TopMph = 155, Sixty = 5.0f, Drive = "awd", CdA = 0.68f },
            new Model { Brand = "Torro", Name = "Hauler", Kit = "bl-hauler", Width = 2.37f, Grip = 0.84f, Drag = 1f, Drift = 0.8f, Price = 18000, TopSpeed = 21, Accel = 5.5f, Paint = "#E8E4DC", Hp = 325, Torque = 400, Weight = 4900, TopMph = 107, Sixty = 6.4f, Drive = "4wd", CdA = 1.25f },
            new Model { Brand = "Solis", Name = "Comet", Kit = "bl-comet", Width = 1.99f, Grip = 1.16f, Drag = 1.03f, Drift = 1.05f, Price = 68000, TopSpeed = 36, Accel = 12f, Paint = "#F2C14E", Hp = 394, Torque = 309, Weight = 3150, TopMph = 183, Sixty = 4.2f, Drive = "rwd" },
            // Added with the dunes: sports cars, muscle, a trail truck and a side-by-side.
            new Model { Brand = "Vela", Name = "Sprint", Kit = "bl-sprint", Width = 1.98f, Grip = 1.14f, Drag = 0.98f, Drift = 1.1f, Price = 52000, TopSpeed = 34, Accel = 11f, Paint = "#2D6CDF", Hp = 382, Torque = 368, Weight = 3400, TopMph = 155, Sixty = 4.1f, Drive = "rwd", CdA = 0.65f },
            new Model { Brand = "Corsa", Name = "Spyder", Kit = "bl-spyder", Width = 1.88f, Grip = 1.17f, Drag = 0.95f, Drift = 1.12f, Price = 38000, TopSpeed = 31, Accel = 9.5f, Paint = "#D9443A", Hp = 265, Torque = 229, Weight = 2950, TopMph = 164, Sixty = 5.4f, Drive = "rwd" },
            new Model { Brand = "Hammer", Name = "V8", Kit = "bl-v8", Width = 1.98f, Grip = 0.95f, Drag = 1.06f, Drift = 1f, Price = 29000, TopSpeed = 31, Accel = 10f, Paint = "#1E1E24", Hp = 435, Torque = 400, Weight = 3700, TopMph = 155, Sixty = 4.5f, Drive = "rwd", CdA = 0.78f },
            new Model { Brand = "Hammer", Name = "V8 GT", Kit = "bl-v8gt", Width = 1.99f, Grip = 0.98f, Drag = 1.07f, Drift = 1f, Price = 35000, TopSpeed = 32, Accel = 10.5f, Paint = "#F2C14E", Hp = 460, Torque = 420, Weight = 3705, TopMph = 163, Sixty = 4.3f, Drive = "rwd", CdA = 0.78f },
            new Model { Brand = "Torro", Name = "Trail", Kit = "bl-trail", Width = 2.14f, Grip = 0.88f, Drag = 0.92f, Drift = 0.75f, Price = 24000, TopSpeed = 25, Accel = 7f, Paint = "#3E9E5C", OffRoad = true, Hp = 285, Torque = 260, Weight = 4400, TopMph = 106, Sixty = 7.6f, Drive = "4wd", CdA = 1.3f },
            new Model { Brand = "Sandline", Name = "Rattler", Kit = "built", Price = 16000, TopSpeed = 25, Accel = 9f, Paint = "#E8913A", OffRoad = true, Build = Rides.Rattler, Hp = 181, Torque = 120, Weight = 2000, TopMph = 83, Sixty = 4.6f, Drive = "4wd", CdA = 1.3f },
            // Modeled in Blender: a late-90s twin-turbo coupe, silver with blue stripes.
            new Model { Brand = "Kaze", Name = "R-Spec GT", Kit = "bl-tuner-r", Width = 1.96f, Drag = 1f, Drift = 1.18f, Price = 58000, TopSpeed = 39, Accel = 13.5f, Grip = 1.15f, Paint = "#B9BEC6", Hp = 400, Torque = 360, Weight = 3400, TopMph = 168, Sixty = 4.6f, Drive = "awd" },
            // Real cars, modeled in Blender (Dec 21): they sit on the premium row by the showroom glass.
            new Model { Brand = "Ford", Name = "Mustang Dark Horse", Kit = "bl-mustang", Width = 2.01f, Drag = 1.12f, Drift = 0.85f, Price = 62000, TopSpeed = 38, Accel = 13f, Grip = 1.1f, Paint = "#0E0F12", Hp = 500, Torque = 418, Weight = 3949, TopMph = 166, Sixty = 4.1f, Drive = "rwd", CdA = 0.8f },
            new Model { Brand = "Subaru", Name = "WRX STI", Kit = "bl-sti", Width = 1.95f, Drag = 1f, Drift = 1.05f, Price = 38000, TopSpeed = 35, Accel = 12.5f, Grip = 1.22f, Paint = "#1F4FA8", Hp = 310, Torque = 290, Weight = 3450, TopMph = 159, Sixty = 5.0f, Drive = "awd" },
            new Model { Brand = "Nissan", Name = "370Z", Kit = "bl-370z", Width = 1.99f, Drag = 0.88f, Drift = 1.35f, Price = 31000, TopSpeed = 34, Accel = 11.5f, Grip = 1.08f, Paint = "#E9E7E1", Hp = 332, Torque = 270, Weight = 3333, TopMph = 155, Sixty = 4.9f, Drive = "rwd", CdA = 0.61f },
            new Model { Brand = "McLaren", Name = "720S", Kit = "bl-720s", Width = 2.04f, Drag = 1.06f, Drift = 0.95f, Price = 299000, TopSpeed = 43, Accel = 16f, Grip = 1.25f, Paint = "#F06A1A", Hp = 710, Torque = 568, Weight = 3130, TopMph = 212, Sixty = 2.7f, Drive = "rwd" },
            // The Legends showroom (Dec 22): 17 onward. Never reorder this list, saves and events use the numbers.
            new Model { Brand = "Toyota", Name = "Supra RZ", Kit = "bl-supra", Drag = 1.05f, Drift = 1.12f, Price = 128000, TopSpeed = 40f, Accel = 13.6f, Grip = 1.15f, Paint = "#E2571C", Width = 2.02f, Engine = "i6", Hp = 320, Torque = 315, Weight = 3400, TopMph = 155, Sixty = 4.8f, Drive = "rwd", CdA = 0.63f },
            new Model { Brand = "Nissan", Name = "Skyline GT-R R34", Kit = "bl-r34", Drag = 1.02f, Drift = 1.08f, Price = 245000, TopSpeed = 40f, Accel = 14.2f, Grip = 1.24f, Paint = "#1B4FC4", Width = 2.06f, Engine = "i6", Hp = 276, Torque = 289, Weight = 3439, TopMph = 156, Sixty = 4.9f, Drive = "awd" },
            new Model { Brand = "Mazda", Name = "RX-7 FD", Kit = "bl-rx7", Drag = 0.94f, Drift = 1.28f, Price = 74000, TopSpeed = 37f, Accel = 12.6f, Grip = 1.18f, Paint = "#C4171C", Width = 1.93f, Engine = "rotary", Hp = 255, Torque = 217, Weight = 2800, TopMph = 156, Sixty = 5.1f, Drive = "rwd" },
            new Model { Brand = "Honda", Name = "NSX", Kit = "bl-nsx", Drag = 0.95f, Drift = 1.05f, Price = 112000, TopSpeed = 38f, Accel = 12.4f, Grip = 1.22f, Paint = "#B9121B", Width = 2.02f, Engine = "v6", Hp = 290, Torque = 224, Weight = 3066, TopMph = 175, Sixty = 4.8f, Drive = "rwd" },
            new Model { Brand = "Nissan", Name = "Silvia S15", Kit = "bl-s15", Drag = 0.92f, Drift = 1.42f, Price = 46000, TopSpeed = 34f, Accel = 11.6f, Grip = 1.1f, Paint = "#E8E6E0", Width = 1.96f, Engine = "sr20", Hp = 247, Torque = 203, Weight = 2734, TopMph = 149, Sixty = 5.6f, Drive = "rwd" },
            new Model { Brand = "Mitsubishi", Name = "Lancer Evolution IX", Kit = "bl-evo9", Drag = 1f, Drift = 1.06f, Price = 52000, TopSpeed = 36f, Accel = 13.2f, Grip = 1.25f, Paint = "#C41A1E", Width = 2.02f, Engine = "4g63", Hp = 286, Torque = 289, Weight = 3285, TopMph = 157, Sixty = 4.6f, Drive = "awd" },
            new Model { Brand = "Honda", Name = "S2000", Kit = "bl-s2000", Drag = 0.9f, Drift = 1.24f, Price = 39000, TopSpeed = 34f, Accel = 11.2f, Grip = 1.17f, Paint = "#F2C21A", Width = 1.85f, Engine = "f20", Hp = 240, Torque = 162, Weight = 2855, TopMph = 149, Sixty = 5.5f, Drive = "rwd" },
            new Model { Brand = "Toyota", Name = "Sprinter Trueno AE86", Kit = "bl-ae86", Drag = 0.8f, Drift = 1.4f, Price = 28000, TopSpeed = 29f, Accel = 9.2f, Grip = 1.08f, Paint = "#ECEAE4", Width = 2.01f, Engine = "4age", Hp = 128, Torque = 110, Weight = 2100, TopMph = 124, Sixty = 8.2f, Drive = "rwd" },
            new Model { Brand = "Dodge", Name = "Charger R/T 1969", Kit = "bl-charger", Drag = 1.14f, Drift = 0.95f, Price = 118000, TopSpeed = 36f, Accel = 12.4f, Grip = 0.98f, Paint = "#1B1C20", Width = 2.06f, Engine = "v8", Hp = 375, Torque = 480, Weight = 3900, TopMph = 130, Sixty = 6.1f, Drive = "rwd" },
            new Model { Brand = "Shelby", Name = "GT500 1967", Kit = "bl-gt500", Drag = 1.12f, Drift = 1f, Price = 265000, TopSpeed = 37f, Accel = 12.8f, Grip = 1.02f, Paint = "#5C6166", Width = 2.02f, Engine = "v8", Hp = 355, Torque = 420, Weight = 3520, TopMph = 132, Sixty = 6.2f, Drive = "rwd" },
            new Model { Brand = "Chevrolet", Name = "Camaro Z/28 1969", Kit = "bl-camaro69", Drag = 1.1f, Drift = 1f, Price = 96000, TopSpeed = 35f, Accel = 12.2f, Grip = 1f, Paint = "#E0641A", Width = 2.05f, Engine = "v8", Hp = 290, Torque = 290, Weight = 3350, TopMph = 133, Sixty = 6.9f, Drive = "rwd" },
            new Model { Brand = "Dodge", Name = "Challenger SRT Demon 170", Kit = "bl-demon", Drag = 1.26f, Drift = 0.85f, Price = 195000, TopSpeed = 41f, Accel = 16.4f, Grip = 1.06f, Paint = "#6B2FA8", Width = 2.18f, Engine = "hellcat", Hp = 1025, Torque = 945, Weight = 4275, TopMph = 215, Sixty = 1.9f, Drive = "rwd" },
            new Model { Brand = "Dodge", Name = "Viper GTS", Kit = "bl-viper", Drag = 1.1f, Drift = 0.98f, Price = 105000, TopSpeed = 41f, Accel = 14.4f, Grip = 1.12f, Paint = "#12349C", Width = 2.09f, Engine = "v10", Hp = 450, Torque = 490, Weight = 3383, TopMph = 185, Sixty = 4.0f, Drive = "rwd" },
            new Model { Brand = "Chevrolet", Name = "Corvette Z06", Kit = "bl-c8", Drag = 1.08f, Drift = 0.96f, Price = 142000, TopSpeed = 42f, Accel = 15.4f, Grip = 1.26f, Paint = "#F2B705", Width = 2.13f, Engine = "flatv8", Hp = 670, Torque = 460, Weight = 3666, TopMph = 195, Sixty = 2.6f, Drive = "rwd" },
            new Model { Brand = "Ford", Name = "GT", Kit = "bl-fordgt", Drag = 1.1f, Drift = 0.92f, Price = 460000, TopSpeed = 43f, Accel = 15.2f, Grip = 1.2f, Paint = "#C9151B", Width = 2.08f, Engine = "coyote", Hp = 550, Torque = 500, Weight = 3485, TopMph = 205, Sixty = 3.5f, Drive = "rwd" },
            new Model { Brand = "Shelby", Name = "Cobra 427", Kit = "bl-cobra", Drag = 1.12f, Drift = 1.06f, Price = 1150000, TopSpeed = 38f, Accel = 14.6f, Grip = 1.02f, Paint = "#0F2A6B", Width = 1.94f, Engine = "v8", Hp = 425, Torque = 480, Weight = 2529, TopMph = 164, Sixty = 4.2f, Drive = "rwd" },
            new Model { Brand = "Porsche", Name = "911 GT3 RS", Kit = "bl-gt3rs", Drag = 1f, Drift = 1.08f, Price = 285000, TopSpeed = 41f, Accel = 15f, Grip = 1.34f, Paint = "#4FA83D", Width = 2.06f, Engine = "flat6", Hp = 518, Torque = 342, Weight = 3268, TopMph = 184, Sixty = 3.0f, Drive = "rwd" },
            new Model { Brand = "BMW", Name = "M3 GTR", Kit = "bl-m3", Drag = 1f, Drift = 1.2f, Price = 165000, TopSpeed = 39f, Accel = 13.6f, Grip = 1.24f, Paint = "#C3C7CD", Width = 2.04f, Engine = "flatv8", Hp = 375, Torque = 288, Weight = 2976, TopMph = 183, Sixty = 4.5f, Drive = "rwd" },
            new Model { Brand = "Mercedes-Benz", Name = "300 SL Gullwing", Kit = "bl-300sl", Drag = 0.95f, Drift = 1f, Price = 1450000, TopSpeed = 35f, Accel = 11f, Grip = 1.02f, Paint = "#BFC3C8", Width = 1.9f, Engine = "classic6", Hp = 215, Torque = 203, Weight = 2855, TopMph = 155, Sixty = 8.2f, Drive = "rwd" },
            new Model { Brand = "Audi", Name = "Sport quattro S1", Kit = "bl-quattro", Drag = 1.04f, Drift = 1.1f, Price = 520000, TopSpeed = 38f, Accel = 14.6f, Grip = 1.26f, Paint = "#ECEAE4", Width = 2.11f, Engine = "i5", Hp = 302, Torque = 258, Weight = 2866, TopMph = 155, Sixty = 4.7f, Drive = "awd" },
            new Model { Brand = "Ferrari", Name = "F40", Kit = "bl-f40", Drag = 1.06f, Drift = 0.98f, Price = 2400000, TopSpeed = 44f, Accel = 15.4f, Grip = 1.22f, Paint = "#C8101A", Width = 2.17f, Engine = "twinv8", Hp = 471, Torque = 426, Weight = 3018, TopMph = 201, Sixty = 4.0f, Drive = "rwd" },
            new Model { Brand = "Lamborghini", Name = "Countach LP5000 QV", Kit = "bl-countach", Drag = 1.02f, Drift = 0.92f, Price = 780000, TopSpeed = 41f, Accel = 13.8f, Grip = 1.12f, Paint = "#F1F0EC", Width = 2.15f, Engine = "v12", Hp = 449, Torque = 369, Weight = 3285, TopMph = 183, Sixty = 4.9f, Drive = "rwd" },
            new Model { Brand = "Lamborghini", Name = "Aventador SVJ", Kit = "bl-svj", Drag = 1.08f, Drift = 0.94f, Price = 620000, TopSpeed = 44f, Accel = 16.2f, Grip = 1.3f, Paint = "#7DBE1E", Width = 2.22f, Engine = "v12", Hp = 759, Torque = 531, Weight = 3860, TopMph = 217, Sixty = 2.6f, Drive = "awd" },
            new Model { Brand = "Bugatti", Name = "Chiron", Kit = "bl-chiron", Drag = 1.2f, Drift = 0.86f, Price = 3300000, TopSpeed = 47f, Accel = 17.6f, Grip = 1.26f, Paint = "#1E5FD0", Width = 2.16f, Engine = "w16", Hp = 1479, Torque = 1180, Weight = 4400, TopMph = 261, Sixty = 2.4f, Drive = "awd", CdA = 0.78f },
        });

        public Model Spec;
        public bool Player;
        public float Speed { get; private set; }       // m/s, negative in reverse
        public float Throttle, Brake, Steer;           // -1..1 inputs
        public bool Reverse;
        public float Fuel = 70;                         // percent
        public bool Lights;
        public bool Running = true;     // engine on
        public Transform Body { get; private set; }
        public Vector3 DriverDoor => transform.position + transform.right * (Spec != null && Spec.Bike ? -0.85f : -1.25f);
        public readonly List<Transform> Wheels = new List<Transform>();
        readonly List<Transform> frontWheels = new List<Transform>();
        readonly List<Light> heads = new List<Light>();
        readonly List<Renderer> brakeLights = new List<Renderer>();
        readonly List<Renderer> lamps = new List<Renderer>();
        readonly Dictionary<Transform, Quaternion> wheelBase = new Dictionary<Transform, Quaternion>();
        public bool Ai;                    // moved by a traffic driver, not by physics
        bool ownLamps;                     // the model has its own HeadLamps / BrakeLights
        float aiYaw;
        Material brakeOff, brakeOn;
        AudioSource horn;
        EngineAudio engine;
        float roll, pitch, wheelSpin;
        public float Length = 4.2f, Width = 1.9f;
        [System.NonSerialized] public bool InTheWay;      // standing in a lane the others are being led round (TrafficWorks.cs)
        public static readonly List<Car> All = new List<Car>();
        public static readonly List<Rect> Solids = new List<Rect>();   // building footprints to bump into

        /// Working vehicles are wider than a car, mirrors and all.
        static float Wide(string kit) => kit == "van" || kit == "bl-van" ? 2.45f : kit == "delivery" || kit == "bl-delivery" ? 2.6f : kit == "bl-tractor" ? 2.75f : Pickups.Wide(kit);

        public static Car Spawn(Transform parent, Model spec, Vector3 at, float yaw, string kit = null, float width = 2.1f)
        {
            if (spec.Width > 0 && kit == null && width == 2.1f) width = spec.Width;
            width = Mathf.Max(width, Wide(kit ?? spec.Kit));
            var go = new GameObject(spec.Full);
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            go.transform.rotation = Quaternion.Euler(0, yaw, 0);
            var c = go.AddComponent<Car>();
            c.Spec = spec;
            c.Body = new GameObject("Body").transform;
            c.Body.SetParent(go.transform, false);
            var prefab = spec.Build != null ? null : Catalog.Find(kit != null ? new[] { kit + "-lo", kit, "sedan", "suv" } : new[] { spec.Kit, "sedan", "suv" });   // traffic and parked cars use the lighter copy
            if (spec.Build != null) { MeshPack.Keep = true; try { spec.Build(c); } finally { MeshPack.Keep = false; } }
            else if (prefab != null)
            {
                var m = Instantiate(prefab, c.Body);
                m.name = prefab.name;
                // The Kenney cars face +Z already. Other packs may not: turn them so the
                // long side runs along Z and the wheels named "front" are up front.
                var pivot = m.transform;
                if ((kit ?? spec.Kit).StartsWith("rgs-"))
                {
                    pivot = new GameObject("Pivot").transform;
                    pivot.SetParent(c.Body, false);
                    m.transform.SetParent(pivot, true);
                    var lb = Catalog.LocalBounds(c.Body, m.transform);
                    if (lb.size.x > lb.size.z) m.transform.RotateAround(lb.center, Vector3.up, 90);
                    float fz = 0; int nf = 0;
                    foreach (var t in m.GetComponentsInChildren<Transform>())
                        if (t.name.ToLowerInvariant().Contains("front")) { fz += c.Body.InverseTransformPoint(t.position).z - Catalog.LocalBounds(c.Body, m.transform).center.z; nf++; }
                    if (nf > 0 && fz < 0) m.transform.RotateAround(Catalog.LocalBounds(c.Body, m.transform).center, Vector3.up, 180);
                }
                bool own = BlenderCar.Is(prefab.name);
                if (own)
                {
                    // Blender cars: real materials, bolt-on parts hidden until bought. They face +Z;
                    // if the front wheels ever land at the back, turn the model around.
                    BlenderCar.Dress(m, Shapes.Hex(spec.Paint));
                    var fl = BlenderCar.Part(m.transform, "Wheel_FL");
                    if (fl != null && m.transform.InverseTransformPoint(fl.position).z < 0)
                    {
                        pivot = new GameObject("Pivot").transform;
                        pivot.SetParent(c.Body, false);
                        m.transform.SetParent(pivot, false);
                        m.transform.localRotation = Quaternion.Euler(0, 180, 0);
                    }
                    c.ownLamps = true;
                }
                Catalog.Fit(c.Body, pivot, new Vector3(width, 0, 20f), true);
                var b = Catalog.LocalBounds(c.Body, pivot);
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
                // It was set down on its lowest part. If that's a bolt-on under the tires, the wheels hang in the air: lower it onto them.
                float gap = spec.Bike ? 0 : c.WheelsOver(); if (gap > 0.004f && gap < 0.4f) { pivot.position -= c.Body.up * gap; c.Raised = gap; }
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
            foreach (var side in spec.Bike ? new[] { 0f } : new[] { -0.6f, 0.6f })
            {
                var l = new GameObject("Headlight").AddComponent<Light>();
                l.transform.SetParent(go.transform, false);
                l.transform.localPosition = new Vector3(side, spec.Bike ? 1 : 0.7f, c.Length / 2);
                l.transform.localRotation = Quaternion.Euler(12, 0, 0);
                l.type = LightType.Spot; l.spotAngle = 55; l.range = 16; l.intensity = 2.2f;
                l.color = Shapes.Hex("#FFF1D6");
                l.enabled = false;
                c.heads.Add(l);
            }
            if (spec.Bike) c.ownLamps = BlenderCar.Is(spec.Kit);      // the dirt bike's lamps are part of its shape
            if (spec.Bike && !c.ownLamps) { }
            else if (c.ownLamps)
            {
                // The model brings its own lamp lenses.
                var hl = BlenderCar.Part(c.Body, "HeadLamps"); if (hl != null && hl.GetComponent<Renderer>() != null) c.lamps.Add(hl.GetComponent<Renderer>());
            }
            else foreach (var side in new[] { -0.62f, 0.62f })
            {
                var r = Shapes.RoundedBox(go.transform, new Vector3(side, 0.72f, c.Length / 2 - 0.02f), new Vector3(0.34f, 0.14f, 0.06f), Shapes.Mat(Shapes.Hex("#E8E6DA"), 0.9f), "Headlamp", false, 0.03f).GetComponent<Renderer>();
                c.lamps.Add(r);
            }
            c.brakeOff = Shapes.Mat(Shapes.Hex("#5A1414"), 0.6f);
            c.brakeOn = Shapes.Glow(Shapes.Hex("#FF2A2A"));
            if (spec.Bike && !c.ownLamps) { }
            else if (c.ownLamps)
            {
                var bl = BlenderCar.Part(c.Body, "BrakeLights"); if (bl != null && bl.GetComponent<Renderer>() != null) { c.brakeLights.Add(bl.GetComponent<Renderer>()); bl.GetComponent<Renderer>().sharedMaterial = c.brakeOff; }
            }
            else foreach (var side in new[] { -0.7f, 0.7f })
            {
                var r = Shapes.RoundedBox(go.transform, new Vector3(side, 0.78f, -c.Length / 2 + 0.02f), new Vector3(0.32f, 0.12f, 0.05f), c.brakeOff, "Brake light", false, 0.02f).GetComponent<Renderer>();
                c.brakeLights.Add(r);
            }
            All.Add(c);
            return c;
        }

        /// How high the lowest wheel is over the ground the car stands on (its own floor, so a slope counts as ground too).
        public float WheelsOver()
        {
            float low = float.MaxValue; foreach (var w in Wheels) if (w != null) low = Mathf.Min(low, Catalog.LocalBounds(transform, w).min.y);
            return low == float.MaxValue ? 0 : low;
        }
        /// How far the wheels hung in the air before Spawn lowered the car onto them.
        public float Raised { get; private set; }

        void OnDestroy() { All.Remove(this); }

        /// For vehicles built from shapes: register a wheel so it spins (and steers, up front).
        public void AddWheel(Transform t, bool front)
        {
            Wheels.Add(t);
            wheelBase[t] = t.localRotation;
            if (front) frontWheels.Add(t);
        }

        public void SetUpSound()
        {
            // Each car sounds like its own engine (turbo six, V12, V8, diesel...).
            engine = gameObject.AddComponent<EngineAudio>();
            engineId = Spec.Engine ?? Spec.Kit;
            engine.Init(engineId);
            horn = gameObject.AddComponent<AudioSource>();
            horn.playOnAwake = false;
            horn.clip = HornTone();
        }

        string engineId;

        /// An engine swap: the car sounds like the new one from here on.
        public void SetEngine(string id)
        {
            if (engine == null || string.IsNullOrEmpty(id) || id == engineId) return;
            foreach (var a in GetComponents<AudioSource>()) if (a != horn && a != skid) Destroy(a);
            Destroy(engine);
            engineId = id;
            engine = gameObject.AddComponent<EngineAudio>();
            engine.Init(id);
        }

        public void SetHorn(AudioClip clip) { if (horn != null) horn.clip = clip != null ? clip : HornTone(); }

        // ---------- Looks from the customize screen (LifeCustom) ----------

        public float Camber;                              // degrees the wheels lean in at the top
        public Color? SmokeTint;                          // colored tire smoke
        Color headTint = Shapes.Hex("#FFF4D2");

        public bool LampsStyled { get; private set; }

        /// Leans the wheels in at the top, and stands them straight ahead right now (a parked car isn't animating).
        public void SetCamber(float degrees)
        {
            Camber = degrees;
            foreach (var w in Wheels)
            {
                if (w == null || !wheelBase.TryGetValue(w, out var turn)) continue;
                var ahead = w.parent.InverseTransformDirection(Body.forward).normalized;
                w.localRotation = Quaternion.AngleAxis(Body.InverseTransformPoint(w.position).x > 0 ? degrees : -degrees, ahead) * turn;
            }
        }

        float revUntil, revFrom;
        /// Blips the throttle so you can hear the engine (showroom, engine swaps).
        public void RevUp(float seconds = 1.8f) { if (engine == null) SetUpSound(); revFrom = Time.time; revUntil = Time.time + seconds; }

        /// The engine on a display car: silent until you rev it.
        public void ShowroomSound(float dt)
        {
            if (engine == null) return;
            float t = Time.time - revFrom, on = Time.time < revUntil && t > 0.35f && (t < 0.7f || t > 0.95f) && t < 1.45f ? 1 : 0;
            engine.Tick(dt, on * 0.1f, on, Time.time < revUntil, 1.1f);
        }

        /// Takes the engine back off a display car.
        public void QuietDown()
        {
            if (engine == null) return;
            foreach (var a in GetComponents<AudioSource>()) Destroy(a);
            Destroy(engine); engine = null; horn = null; revUntil = 0;
        }

        /// Headlight color and how dark the tail lamps are when you're off the brakes.
        public void SetLampStyle(Color? head, float tailSmoke)
        {
            LampsStyled = head.HasValue || tailSmoke > 0;
            headTint = head ?? Shapes.Hex("#FFF4D2");
            foreach (var l in heads) l.color = head.HasValue ? Color.Lerp(Color.white, head.Value, 0.8f) : Shapes.Hex("#FFF1D6");
            brakeOff = Shapes.Mat(Color.Lerp(Shapes.Hex("#5A1414"), Shapes.Hex("#0C0606"), tailSmoke), 0.6f + tailSmoke * 0.3f);
            foreach (var r in brakeLights) r.sharedMaterial = brakeOff;
            bool on = Lights; lampsSet = false; SetLights(on);
        }

        public void Honk() { if (horn != null) horn.Play(); }

        static AudioClip engineClip, hornClip;

        /// The cam, exhaust, intake, turbo and supercharger from the auto shop, so you hear them.
        public void EngineMods(EngineParts fitted) { if (engine != null) engine.SetParts(fitted); }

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
            hornClip = CarSound.Clip("horn");      // a real horn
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
            var m = on ? Shapes.Glow(headTint) : Shapes.Mat(Color.Lerp(Shapes.Hex("#E8E6DA"), headTint, 0.35f), 0.9f);
            foreach (var r in lamps) r.sharedMaterial = m;
        }

        bool lampsSet;

        /// Traffic drivers place the car themselves and tell it how fast it goes.
        public void Drive(Vector3 position, Quaternion rotation, float speed, bool braking)
        {
            float dt = Mathf.Max(Time.deltaTime, 1e-4f);
            float turn = Mathf.DeltaAngle(transform.eulerAngles.y, rotation.eulerAngles.y) / dt;
            transform.SetPositionAndRotation(position, rotation);
            if (Shovable)
            {
                if (slopePitch != 0 || slopeRoll != 0) { slopePitch = Mathf.MoveTowards(slopePitch, 0, dt * 30); slopeRoll = Mathf.MoveTowards(slopeRoll, 0, dt * 30); }
                if (jolt.sqrMagnitude + joltV.sqrMagnitude > 0.001f) Settle(dt);
            }
            Speed = speed;
            Slip = AiSlip;
            Animate(dt, turn, AiGas, braking ? 1 : 0, 0);
            if (StripRun || AiSlip != 0 || smokeL != null || Studs && Norrland.SnowAt(transform.position)) { Smoke(dt); Rubber(); }
        }

        void Update()
        {
            using var part = FrameParts.In("your car");
            float frame = Time.deltaTime;
            if (frame <= 0) return;
            if (Riding != null) return;                 // strapped to a trailer, which carries it
            if (Ai) { if (Loose && Haul == null) Skate(frame); return; }
            float gas = 0, turnRate = 0, steerAngle = 0;
            // Small steps of a set size, so the car drives the same (and never skips through a wall)
            // when the phone drops frames.
            int steps = Mathf.Clamp(Mathf.CeilToInt(frame / StepSize - 0.01f), 1, 40);
            if (Player) { GatherNear(frame); GatherTow(frame); }
            float yawBefore = transform.eulerAngles.y; sliding = false;
            for (int i = 0; i < steps; i++) Step(frame / steps, out gas, out turnRate, out steerAngle);
            Lean(frame);
            if (Spec.Bike && Player) WheelieTick(frame, gas);
            Settle(frame);
            // Sideways at the drift park, the front wheels point where the car is going.
            if (sliding) { turnRate = Mathf.DeltaAngle(yawBefore, transform.eulerAngles.y) / frame; steerAngle = Mathf.Clamp(-Slip * 0.75f, -38, 38); }
            if (Player && !Spec.Boat) Springs(frame);
            Animate(frame, turnRate, gas, Brake, steerAngle);
            Smoke(frame);
            Rubber();
            if (Player) RubSound(frame);
            Flames();
        }

        const float StepSize = 1 / 120f;
        bool sliding;

        void Step(float dt, out float gas, out float turnRate, out float steerAngle)
        {
            bool real = Spec.Real && Player && !Park;
            var stoodAt = transform.position; var stoodTo = transform.rotation; float wentTo = moveYaw;
            Unkick();
            float top = real ? 999 : (Spec.Real ? Spec.StreetSpeed : Spec.TopSpeed) * (Player ? 1 : 0.55f);
            bool sand = !Spec.Boat && Dunes.OnSand(transform.position);
            if (sand && !Spec.OffRoad) top = real ? Spec.StreetSpeed * 0.4f : top * 0.4f;     // street cars bog down in the sand
            if (Spec.Sled && !Norrland.SnowAt(transform.position) && !Mtn.Snowy(transform.position) && !West.SnowAt(transform.position)) top *= 0.3f;   // skis and a track on bare pavement
            OpenRoad = Player && (StripRun || (Town.I != null && Town.I.OnHighway(transform.position)));
            if (OpenRoad && !real) top *= 1.25f;        // the highways let you open it up (a real car's own top speed is its top speed)
            if (Park) top = Mathf.Max(top, 26);
            bool empty = Player && Fuel <= 0;
            gas = empty ? 0 : Throttle;
            Boosting = Player && Nitro && NitroLeft > 0 && gas > 0.1f && !Reverse && !Airborne;
            if (Boosting) { top *= 1.3f; NitroLeft = Mathf.Max(0, NitroLeft - dt); }
            else if (NitroCap > 0) NitroLeft = Mathf.Min(NitroCap, NitroLeft + dt * NitroCap / 35f);
            // Engine force, braking and rolling drag.
            if (real && !Reverse) RealPull(gas, sand && !Spec.OffRoad ? top : 999, dt);
            else if (!Reverse) Speed += TowShare * gas * (Park ? SlickPull : Spec.Accel) * (Boosting ? 2.3f : 1f) * Mathf.Lerp(LaunchGrip, 1, (Speed - 12) / 8) * (StripRun ? Spec.Drag * StripPower : 1) * (1 - Mathf.Clamp01(Speed / top) * 0.85f) * dt;
            else Speed -= gas * Spec.Accel * 0.5f * (Tow != null ? 0.55f : 1) * dt;
            bool weighty = Weighty;
            float foot = weighty ? EaseBrake(dt) : Brake;
            if (foot > 0) Speed = Mathf.MoveTowards(Speed, 0, foot * Spec.Stopping * (weighty ? BrakeBite : 1) * TowBrake * dt);
            if (weighty) Hill(gas, dt);
            if (!real || Reverse) Speed = Mathf.MoveTowards(Speed, 0, (0.6f + Mathf.Abs(Speed) * 0.04f) * dt);
            Speed = Mathf.Clamp(Speed, Reverse ? Tow != null ? -3.2f : -7 : -0.5f, real && !Reverse ? 999 : top);
            if (Park && OffTrack && Mathf.Abs(Speed) > 9) Speed = Mathf.MoveTowards(Speed, 9 * Mathf.Sign(Speed), 11 * dt);   // grass
            if (Burning || Held) Speed = 0;                     // line lock on: only the back wheels turn

            // Steering: eased in (no twitchy thumb), tighter at low speed, gentler at high speed.
            steerSmooth = Player ? Mathf.MoveTowards(steerSmooth, Steer, dt * (Mathf.Abs(Steer) < Mathf.Abs(steerSmooth) ? 7f : 4.2f) * DriveHud.SteerPace) : Steer;
            FullLock = weighty ? 34 : Mathf.Lerp(34, 13, Mathf.Clamp01(Mathf.Abs(Speed) / 26)) * Spec.Grip;
            steerAngle = steerSmooth * FullLock;
            if (!Spec.OffRoad && !Spec.Boat && Mtn.Snowy(transform.position)) steerAngle *= 0.85f;
            // The ramps in a parking garage turn tightly: full lock goes further in there, so any car makes them in one go.
            if (Player && CarBays.At(transform.position) != null) steerAngle = Mathf.Clamp(steerAngle * 1.4f, -47, 47);
            if (weighty) steerAngle = TireSteer(steerAngle, Mathf.Max(Length * 0.62f, 1));
            turnRate = Speed / Mathf.Max(Length * 0.62f, 1) * Mathf.Tan(steerAngle * Mathf.Deg2Rad) * Mathf.Rad2Deg;

            if (Tow != null && Player && Speed < -0.05f && EasyBack) { turnRate = Tow.BackTurn(this, steerSmooth, dt); steerAngle = Mathf.Clamp(Mathf.Atan(turnRate * Mathf.Deg2Rad * Length * 0.62f / Speed) * Mathf.Rad2Deg, -38, 38); }

            // Two wheels can only lean so far, so the faster you go the wider you turn.
            if (Spec.Bike) { float most = 11.5f * Spec.Grip * (Player ? DriveHud.SteerBite : 1) / Mathf.Max(Mathf.Abs(Speed), 3.5f) * Mathf.Rad2Deg; turnRate = Mathf.Clamp(turnRate, -most, most) * (Wheelie > 4 ? Mathf.Lerp(1, 0.3f, Wheelie / 30) : 1); }

            // Drifting: pull the drift brake while turning at speed and the back end steps out.
            // Keep the gas on to hold the slide; let go of the drift button to grip up again.
            if (Player && Tow == null && !Reverse && Handbrake && Speed > 7 && Mathf.Abs(steerSmooth) > 0.2f && !Airborne && (!Spec.Bike || Spec.Slides && Wheelie < 3)) Drifting = true;
            if (Park && (Drifting || spinLeft > 0) && !Reverse && !Airborne) { Slide(dt, gas); sliding = true; return; }
            if (Drifting && (Speed < 4 || Reverse || (!Handbrake && Mathf.Abs(Slip) < 6))) Drifting = false;
            if (Drifting)
            {
                float hold = Player ? Spec.Drift : 1;            // a drift car swings wider and keeps its speed
                turnRate *= (Handbrake ? 1.85f : 1.45f) * Mathf.Lerp(1, hold, 0.5f);
                if (weighty) { turnRate *= 1.7f; yawLag = turnRate * 0.3f; }      // the tail comes round quicker than the path does
                if (Handbrake) Speed = Mathf.MoveTowards(Speed, 0, 2.2f / hold * dt);
                Speed += gas * Spec.SlideAccel * 0.18f * hold * dt;          // throttle keeps the slide alive
                // Way sideways the tires scrub off speed smoothly (no sudden stop).
                Speed = Mathf.MoveTowards(Speed, 0, Mathf.Clamp01((Mathf.Abs(Slip) - 45f) / 40f) * 3.2f / hold * dt);
            }
            else if (Player && Handbrake && !Spec.Bike) Speed = Mathf.MoveTowards(Speed, 0, 6f * dt);
            // Deep in a drift the tail can't swing past ~80 degrees: the rotation that would push the
            // slide further eases off instead of the car snapping straight (that was the jackknife glitch).
            if (Drifting && Player)
            {
                float slipNow = Mathf.DeltaAngle(moveYaw, transform.eulerAngles.y);
                if (Mathf.Sign(turnRate) == Mathf.Sign(slipNow)) turnRate *= Mathf.Clamp01((MaxSlip - Mathf.Abs(slipNow)) / 22f);
            }
            else if (weighty) turnRate = Bite(turnRate, dt);
            WheelSpin(gas, dt);
            if (Player) turnRate = AlongWall(turnRate);
            transform.Rotate(0, turnRate * dt, 0);
            // The car slides where it was heading and only slowly lines back up while drifting.
            float heading = transform.eulerAngles.y;
            float off = Mathf.DeltaAngle(moveYaw, heading);
            if (!Player) moveYaw = heading;
            else if (Drifting && Mathf.Abs(off) > MaxSlip) moveYaw = heading - Mathf.Sign(off) * MaxSlip;   // hold the slide at the limit
            else if (!Drifting && Mathf.Abs(off) > 100) moveYaw = heading;   // teleports, reversing
            float grip = Drifting ? (Handbrake ? 1.1f : 2.2f) / (Player ? Spec.Drift : 1) : Speed < 0 ? 40 : 16;
            // Snow and ice up in the mountains: the back end wanders unless you've got off-road tires.
            if (!Spec.Boat && !Spec.Sled && Mtn.Snowy(transform.position)) grip *= Spec.OffRoad ? 0.7f : 0.38f;
            else if (!Spec.Boat && !Spec.Sled && Norrland.SnowAt(transform.position)) grip *= Norrland.IceAt(transform.position) ? (Studs ? 0.3f : 0.18f) : Studs ? 0.5f : Spec.OffRoad ? 0.6f : 0.38f;
            if (touching > 0 && Player) grip = Mathf.Min(grip, 3);          // the wall decides which way you slide
            if (weighty && touching <= 0)
            {
                moveYaw += PathTurn(Mathf.DeltaAngle(moveYaw, heading) * (1 - Mathf.Exp(-grip * dt)), dt);
                // Coming out of a slide the nose swings back to where you're going, instead of the car snapping round.
                float left = Mathf.DeltaAngle(moveYaw, heading);
                if (!Drifting && Speed > 4 && Mathf.Abs(left) > 4) { heading -= left * (1 - Mathf.Exp(-3.5f * dt)); transform.rotation = Quaternion.Euler(0, heading, 0); }
            }
            else moveYaw = Mathf.LerpAngle(moveYaw, heading, 1 - Mathf.Exp(-grip * dt));
            if (kick != 0 || Spin > 0 || GripUse > 0.8f) { Kick(gas, turnRate, dt); heading += kick; steerAngle = Mathf.Clamp(steerAngle - kick * 0.9f, -38, 38); }
            Slip = Mathf.DeltaAngle(moveYaw, heading);
            var slide = Quaternion.Euler(0, moveYaw, 0) * Vector3.forward;
            var next = transform.position + (slide * Speed + recoil) * dt;
            if (Player) Travel(next, dt);
            else transform.position = next;
            Ramps(dt);
            Terrain(dt);
            Haulage(stoodAt, stoodTo, wentTo, dt);
            if (Player) Fuel = Mathf.Max(0, Fuel - Mathf.Abs(Speed) * dt * 0.012f);
        }

        /// Blue nitrous flames out of the exhaust while boosting.
        void Flames()
        {
            if (!Boosting && flameL == null) return;
            if (flameL == null)
            {
                var hot = Shapes.Glow(Shapes.Hex("#5AB8FF"));
                var core = Shapes.Glow(Shapes.Hex("#E8F6FF"));
                GameObject Make(float x)
                {
                    var f = new GameObject("Nitro flame");
                    f.transform.SetParent(transform, false);
                    f.transform.localPosition = new Vector3(x, 0.32f, -Length * 0.5f - 0.05f);
                    var o = Shapes.Ball(f.transform, new Vector3(0, 0, -0.35f), 0.34f, hot, "Flame");
                    o.transform.localScale = new Vector3(0.26f, 0.26f, 0.9f);
                    var c = Shapes.Ball(f.transform, new Vector3(0, 0, -0.22f), 0.2f, core, "Core");
                    c.transform.localScale = new Vector3(0.14f, 0.14f, 0.5f);
                    return f;
                }
                flameL = Make(-Width * 0.28f); flameR = Make(Width * 0.28f);
                if (TipL.HasValue) { flameL.transform.SetParent(Body, false); flameR.transform.SetParent(Body, false); flameL.transform.localPosition = TipL.Value; flameR.transform.localPosition = TipR; }
            }
            flameL.SetActive(Boosting); flameR.SetActive(Boosting);
            if (Boosting)
            {
                float k = 0.8f + Mathf.PerlinNoise(Time.time * 22f, 0.3f) * 0.6f;
                flameL.transform.localScale = new Vector3(1, 1, k);
                flameR.transform.localScale = new Vector3(1, 1, 1.6f - k * 0.6f);
            }
        }

        // ---------- Drifting ----------

        // Drag racing: on the strip, tires cold (less than 1) or hot at launch, a standing burnout, and for
        // the car in the other lane how hard it's on the gas and how loud you hear it.
        public bool StripRun, Burning, StripSpin, Held; public float LaunchGrip = 1, StripPower = 1, AiGas, Heard;   // StripPower: what your launch and shifts leave of the engine's pull
        float burnSpin;
        public bool Handbrake;
        // Nitrous: hold NOS for a burst (seconds in the bottle), refills slowly when you're off it.
        public bool Nitro; public float NitroCap, NitroLeft;
        public bool Boosting { get; private set; }
        GameObject flameL, flameR;
        public Vector3? TipL; public Vector3 TipR;      // where the flames come out, on a bike
        public bool Drifting { get; private set; }
        const float MaxSlip = 82f;   // the deepest a drift goes before the tail stops swinging out
        public float Slip { get; private set; }      // degrees between where the car points and where it goes
        float moveYaw, steerSmooth;
        ParticleSystem smokeL, smokeR;
        AudioSource skid;
        static AudioClip skidClip;

        void Smoke(float dt)
        {
            if (!Player && !StripRun && AiSlip == 0 && smokeL == null && !Studs) return;
            float amount = Mathf.Clamp01((Mathf.Abs(Slip) - 6) / 22f) * Mathf.Clamp01(Mathf.Abs(Speed) / 10f);
            if (Burning) amount = 1.7f;                 // a burnout in the water box
            else if (StripSpin) amount = 1.2f;
            else if (StripRun && (Player ? Throttle : AiGas) > 0.5f && Speed > 0.5f && Speed < 11) amount = Mathf.Max(amount, 0.8f * (1 - Speed / 11));
            if (Spin > 0.2f) amount = Mathf.Max(amount, 0.65f * Spin);
            if (HardBraking) amount = Mathf.Max(amount, 0.35f);
            bool powder = !Spec.Boat && Norrland.SnowAt(transform.position); if (powder && Mathf.Abs(Speed) > 5) amount = Mathf.Max(amount * 1.3f, 0.5f * Mathf.InverseLerp(5, 24, Mathf.Abs(Speed)));      // the plume it pulls along over the snow
            if (Airborne) amount = 0;
            if (smokeL == null && amount > 0.01f)
            {
                smokeL = MakeSmoke(new Vector3(-Width * 0.42f, 0.15f, -Length * 0.36f));
                smokeR = MakeSmoke(new Vector3(Width * 0.42f, 0.15f, -Length * 0.36f));
                skid = gameObject.AddComponent<AudioSource>();
                skid.loop = true; skid.playOnAwake = false; skid.volume = 0; skid.clip = SkidSound(); skid.Play();
            }
            if (smokeL == null) return;
            bool sand = Dunes.OnSand(transform.position);
            var tint = sand ? new Color(0.93f, 0.82f, 0.62f, 0.55f) : powder ? new Color(0.97f, 0.98f, 1, 0.6f) : (SmokeTint ?? new Color(0.92f, 0.92f, 0.94f, 0.5f));
            foreach (var ps in new[] { smokeL, smokeR })
            {
                var em = ps.emission; em.rateOverTime = amount * 46;
                var main = ps.main; main.startColor = tint;
            }
            skid.volume = Mathf.Lerp(skid.volume, (sand || powder ? amount * 0.06f : Mathf.Min(amount, 1) * 0.2f) * (Player ? 1 : Heard), dt * 10);
            skid.pitch = 0.94f + Mathf.Clamp01(Mathf.Abs(Speed) / 40f) * 0.1f;
        }

        ParticleSystem MakeSmoke(Vector3 local)
        {
            var go = new GameObject("Tire smoke");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = local;
            go.transform.localRotation = Quaternion.Euler(-90, 0, 0);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true; main.startLifetime = 1.4f; main.startSpeed = 0.6f; main.startSize = new ParticleSystem.MinMaxCurve(0.6f, 1.1f);
            main.maxParticles = 120; main.gravityModifier = -0.03f; main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 0;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 25; shape.radius = 0.25f;
            var size = ps.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 0.5f, 1, 2.6f));
            var col = ps.colorOverLifetime; col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(new Gradient { colorKeys = new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, alphaKeys = new[] { new GradientAlphaKey(0.7f, 0), new GradientAlphaKey(0.35f, 0.4f), new GradientAlphaKey(0, 1) } });
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = Resources.Load<Material>("PocketPet/Particle");
            ps.Play();
            return ps;
        }

        /// A tire squeal: noise shaped into a rough, wavering screech.
        static AudioClip SkidSound()
        {
            if (skidClip != null) return skidClip;
            skidClip = CarSound.Clip("skid");      // a real tire squeal
            if (skidClip != null) return skidClip;
            var data = EngineSynth.Squeal(9);   // rubber stick-slip, not a tone
            skidClip = AudioClip.Create("Skid", data.Length, 1, EngineSynth.Rate, false);
            skidClip.SetData(data, 0);
            return skidClip;
        }

        void Animate(float dt, float turnRate, float gas, float brake, float steerAngle)
        {
            // Body roll and pitch for weight.
            roll = Mathf.Lerp(roll, Mathf.Clamp(turnRate * Speed * 0.0016f, -2.6f, 2.6f), 1 - Mathf.Exp(-dt * 5));   // cars lean out of a turn
            float acc = (gas - brake) * 2.2f;
            pitch = Mathf.Lerp(pitch, -acc * 0.9f, 1 - Mathf.Exp(-dt * 4));
            bool sprung = Player && !Ai && !Spec.Boat;
            var slope = Quaternion.Euler(slopePitch, 0, slopeRoll);
            Body.localRotation = sprung ? slope * Quaternion.Euler(sway.x + jolt.x, 0, sway.y + jolt.y) : Quaternion.Euler(Mathf.Clamp(pitch, -3, 3) + slopePitch + jolt.x, 0, Mathf.Clamp(roll, -4, 4) + slopeRoll + jolt.y);
            if (sprung) Body.localPosition = Vector3.up * sway.z;
            else if (seats.Count > 0) Body.localPosition = Vector3.zero;
            wheelSpin += Speed * dt / 0.36f * Mathf.Rad2Deg;
            if (Burning) burnSpin += 2300 * dt;
            if (Spin > 0.05f) { if (Spec.Drive != "fwd") burnSpin += 1500 * Spin * dt; if (Spec.Drive != "rwd") frontSpin += 1500 * Spin * dt; }
            if (Ai) steerAngle = Mathf.Clamp(AiSlip != 0 ? -AiSlip * 0.75f : turnRate * 0.25f, -38, 38);   // sideways, the front wheels point where it's going
            foreach (var w in Wheels)
            {
                bool front = frontWheels.Contains(w);
                // Spin about the car's axle and steer about its up, whatever way the model's parts face.
                var axle = w.parent.InverseTransformDirection(Body.right).normalized;
                var up = w.parent.InverseTransformDirection(Body.up).normalized;
                var spin = Quaternion.AngleAxis(front ? wheelSpin + frontSpin : wheelSpin + burnSpin, axle) * wheelBase[w];
                if (Camber != 0)
                {
                    var ahead = w.parent.InverseTransformDirection(Body.forward).normalized;
                    spin = Quaternion.AngleAxis(Body.InverseTransformPoint(w.position).x > 0 ? Camber : -Camber, ahead) * spin;
                }
                w.localRotation = front ? Quaternion.AngleAxis(steerAngle, up) * spin : spin;
                if (sprung || seats.Count > 0) Plant(w, slope, Body.localRotation, Body.localPosition.y);
            }
            bool braking = brake > 0.05f || (Speed < -0.1f && Throttle > 0);
            foreach (var r in brakeLights) r.sharedMaterial = braking ? brakeOn : brakeOff;
            if (engine != null)
            {
                float top = Spec.TopSpeed;
                bool blip = Time.time < revUntil;            // two quick blips, then back to idle
                float t = Time.time - revFrom, on = blip && t > 0.35f && (t < 0.7f || t > 0.95f) && t < 1.45f ? 1 : 0;
                engine.Gears(Shifting && !Reverse && !blip ? Spec.Figures.Gears : 0, Gear, Spin);
                engine.Tick(dt, Mathf.Max(Mathf.Abs(Speed) / top, on * 0.1f), Mathf.Max(Mathf.Clamp01(gas), on), (Player && Running) || Heard > 0.02f || blip, blip ? 1.1f : Player ? Spec.Loud : Spec.Loud * Heard);
            }
        }

        // ---------- Hills and jumps (the dunes) ----------

        public float Vy { get; private set; }
        public bool Airborne { get; private set; }
        public float AirTime { get; private set; }
        public event System.Action<float> Landed;    // seconds in the air
        float slopePitch, slopeRoll;
        float groundWas, climbWas; bool rollingUp;      // on a step (a ramp's edge, a curb): rolling up it

        /// Follows the ground height. Crest a dune fast and the car leaves the ground,
        /// flies on gravity, and lands with a thump.
        void Terrain(float dt)
        {
            var p = transform.position;
            if (Spec.Boat)
            {
                // Ride the swell: bob, and pitch the nose up under power.
                float bob = Mathf.Sin(Time.time * 1.7f + p.x * 0.3f) * 0.08f + Mathf.Sin(Time.time * 2.9f + p.z * 0.2f) * 0.04f;
                transform.position = new Vector3(p.x, Town.OceanY + 0.05f + bob, p.z);
                slopePitch = Mathf.Lerp(slopePitch, -Mathf.Clamp01(Mathf.Abs(Speed) / Mathf.Max(1, Spec.TopSpeed)) * 5 + Mathf.Sin(Time.time * 1.3f) * 1.2f, dt * 3);
                slopeRoll = Mathf.Lerp(slopeRoll, Mathf.Sin(Time.time * 1.1f + p.x) * 1.5f, dt * 3);
                Airborne = false; Vy = 0;
                return;
            }
            float ground = Under(p);
            if (ground <= 0.001f && ground > -0.001f && p.y <= 0.001f && p.y > -0.001f && !Airborne) { Vy = 0; return; }
            Vy -= 24f * dt;
            float y = p.y + Vy * dt;
            if (y <= ground)
            {
                if (Airborne) { Landed?.Invoke(AirTime); if (Vy < -7) { Speed *= 0.9f; pitch += 4; } }
                // A small step in the road: the wheels roll up it over a car's width or so. Snapping up made the
                // picture jump, and counted as a launch that threw the car in the air.
                float gap = ground - p.y, run = Mathf.Abs(Speed) * dt, rise = Mathf.Max(0, ground - groundWas);
                // How fast the road really climbs: what it did in this step and the one before. A crossing or a joint a few centimetres
                // higher than the road before it is one sudden step, and never throws the car.
                float climb = Mathf.Min(rise / dt, climbWas), step = gap - climb * dt; climbWas = rise / dt;
                if (!rollingUp && !Airborne && step > 0.004f && step <= 0.05f + run * 0.8f && climb < 0.35f * Mathf.Abs(Speed)) { rollingUp = true; rise = Mathf.Min(rise, climb * dt); }
                if (!rollingUp) rollingUp = !Airborne && gap > 0.05f + run * 0.8f && gap < 0.6f;
                if (rollingUp && gap < 0.8f)
                {
                    if (rise > run * 0.8f + 0.02f) rise = 0;       // that's the step itself
                    y = Mathf.Min(ground, p.y + rise + Mathf.Max(run * 0.35f, 1.5f * dt));
                    Vy = Mathf.Clamp(Mathf.Min(rise / dt, climb), 0, 9);
                    rollingUp = y < ground - 0.002f;
                }
                else
                {
                    Vy = Mathf.Clamp(Airborne || gap < 0 ? gap / dt : Mathf.Min(gap / dt, climb), -12, 9);
                    y = ground; rollingUp = false;
                }
                Airborne = false; AirTime = 0;
            }
            else
            {
                Airborne = y > ground + 0.08f; rollingUp = false; climbWas = Mathf.Max(0, ground - groundWas) / dt;
                if (Airborne) AirTime += dt;
            }
            groundWas = ground;
            transform.position = new Vector3(p.x, y, p.z);
        }

        /// The same for a car that drives itself over to you.
        public void LeanNow(float dt) => Lean(dt);

        /// Lean with the slope under the wheels (once a frame; the height is followed every step).
        void Lean(float dt)
        {
            if (Spec.Boat) return;
            var p = transform.position; float y = p.y;
            if (Airborne) { slopePitch = Mathf.Lerp(slopePitch, Mathf.Clamp(-Vy * 2.2f, -18, 14), dt * 2); return; }
            float half = Mathf.Max(Length * 0.4f, 0.8f), side = Mathf.Max(Width * 0.4f, 0.4f);
            var f = transform.forward; var r = transform.right;
            float hf = Floor(p.x + f.x * half, p.z + f.z * half, y), hb = Floor(p.x - f.x * half, p.z - f.z * half, y);
            float hr = Floor(p.x + r.x * side, p.z + r.z * side, y), hl = Floor(p.x - r.x * side, p.z - r.z * side, y);
            slopeForce = Mathf.Clamp(-(hf - hb) / (half * 2), -0.6f, 0.6f) * 9.81f * 0.65f;
            float tp = -Mathf.Atan2(hf - hb, half * 2) * Mathf.Rad2Deg, tr = Mathf.Atan2(hr - hl, side * 2) * Mathf.Rad2Deg;
            float k = 1 - Mathf.Exp(-dt * 12);
            slopePitch = Mathf.Lerp(slopePitch, Mathf.Clamp(tp, -32, 32), k);
            slopeRoll = Mathf.Lerp(slopeRoll, Mathf.Clamp(tr, -25, 25), k);
        }

        /// On a highway (Loop 1, Route 9, the I-5): a higher top speed.
        public float SteerNow => steerSmooth;
        public bool OpenRoad { get; private set; }

        /// Screenshots: start the car already rolling at this speed.
        public void Launch(float speed) { Speed = speed; kick = 0; moveYaw = transform.eulerAngles.y; }

        public void Stop() { Speed = 0; Wheelie = wheelieV = 0; Throttle = Brake = 0; Drifting = false; Slip = 0; recoil = Vector3.zero; jolt = joltV = Vector2.zero; touching = 0; spinLeft = overHeat = 0; Unspring(); if (rubberL != null && rubberL.emitting) { rubberL.Clear(); rubberR.Clear(); } moveYaw = transform.eulerAngles.y; }

        public float Kmh => Mathf.Abs(Speed) * 3.6f;
    }
}
