using UnityEngine;

namespace PocketPet
{
    /// Performance parts you can SEE: turbos poking through an opened hood (two for a twin kit,
    /// their compressor wheels spooling with the throttle), a blower and spinning pulley for a
    /// supercharger, an intercooler in the grille, big tips for the exhaust, carbon panels for
    /// lightweight, big rotors for brakes and blue bottles for nitrous. Built from the car's real
    /// shape (ReadShape), so it fits every car; mid-engine cars get it on the rear deck.
    public partial class Life
    {
        /// Spins a part with the engine: idle when parked, fast on the gas.
        public class Spinner : MonoBehaviour
        {
            public Car Car; public Vector3 Axis = Vector3.right; public float Idle = 240, Max = 2600;
            float speed;
            void Update()
            {
                float want = Car == null || !Car.Running ? 0 : Idle + Max * Mathf.Clamp01(Mathf.Abs(Car.Throttle) + Mathf.Abs(Car.Speed) * 0.02f);
                speed = Mathf.Lerp(speed, want, 1 - Mathf.Exp(-Time.deltaTime * (want > speed ? 2.5f : 1.2f)));
                transform.Rotate(Axis, speed * Time.deltaTime, Space.Self);
            }
        }

        static readonly string[] MidKits = { "bl-720s", "bl-phantom" };
        static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform k in t) { var f = FindDeep(k, name); if (f != null) return f; }
            return null;
        }
        /// Engine behind the cabin: the kit is in MidKits, or the model carries an empty named "Anchor_MidEngine".
        static bool MidEngine(Car c) => System.Array.IndexOf(MidKits, c.Spec.Kit) >= 0 || FindDeep(c.Body, "Anchor_MidEngine") != null;

        void BuildVisibleMods(Car c)
        {
            if (c == null) return;
            var old = c.transform.Find("Engine mods"); if (old != null) Destroy(old.gameObject);
            EnsurePerf();
            int turbo = PerfLevel(0), sc = PerfLevel(1), intake = PerfLevel(3), exh = PerfLevel(4), brakes = PerfLevel(10), light = PerfLevel(11), nos = Mathf.Clamp(Save.nitrous, 0, 2);
            if (turbo + sc + intake + exh + brakes + light + nos == 0) return;
            var sh = ReadShape(c);
            if (!sh.ok) return;
            var root = new GameObject("Engine mods").transform;
            root.SetParent(c.transform, false);
            float L = sh.maxZ - sh.minZ, front = sh.maxZ, back = sh.minZ, w = sh.halfW * 2, y0 = sh.minY;
            bool mid = MidEngine(c);
            float bayZ = mid ? back + L * 0.2f : front - L * 0.2f;
            // Optional: an empty named "Anchor_EngineBay" in the model sets the bay center along the car.
            var anchor = FindDeep(c.Body, "Anchor_EngineBay");
            if (anchor != null) bayZ = c.transform.InverseTransformPoint(anchor.position).z;
            float bayY = sh.Top(bayZ), tilt = -sh.Slope(bayZ);
            float dir = mid ? -1 : 1;   // toward the car's nose end of the bay

            var alu = Shapes.Mat(Shapes.Hex("#C9CDD4"), 0.85f);
            var chrome = Shapes.Mat(Shapes.Hex("#E8EBF0"), 0.97f);
            var hot = Shapes.Mat(Shapes.Hex("#5A4638"), 0.45f);
            var black = Shapes.Mat(Shapes.Hex("#0B0B0E"), 0.25f);
            var carbon = CarbonWeave(true);
            var blue = Shapes.Mat(Shapes.Hex("#2B5BD7"), 0.8f);
            var red = Shapes.Mat(Shapes.Hex("#C41E1A"), 0.7f);
            var ti = Shapes.Mat(Shapes.Hex("#5B5C8C"), 0.92f);
            GameObject Part(GameObject g) { var r = g.GetComponent<Renderer>(); if (r != null) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; var col = g.GetComponent<Collider>(); if (col != null) Destroy(col); return g; }
            Transform Holder(string n, Vector3 at, Quaternion rot) { var t = new GameObject(n).transform; t.SetParent(root, false); t.localPosition = at; t.localRotation = rot; return t; }

            // The bay: an open section of hood (or deck) the parts come up through.
            var bay = Holder("Bay", new Vector3(0, bayY, bayZ), Quaternion.Euler(tilt, 0, 0));
            if (turbo > 0 || sc > 0)
                Part(Shapes.RoundedBox(bay, new Vector3(0, 0.012f, 0), new Vector3(w * (turbo > 0 && sc > 0 ? 0.74f : 0.56f), 0.02f, L * 0.17f), black, "Hood opening", false, 0.05f));

            // Turbos: one, or a twin kit (bigger twins at Race). Each has a hot side and a spinning compressor.
            if (turbo > 0)
            {
                int n = turbo >= 2 ? 2 : 1;
                float s = turbo == 3 ? 1.55f : 1.3f;   // big enough to read from the chase camera
                for (int i = 0; i < n; i++)
                {
                    float sx = n == 1 ? (sc > 0 ? 1 : 0) : (i == 0 ? -1 : 1);
                    float x = sx * w * (sc > 0 ? 0.27f : 0.15f);
                    var t = Holder("Turbo", new Vector3(x, 0.1f * s, 0), Quaternion.identity);
                    t.SetParent(bay, false);
                    float side = sx == 0 ? 1 : sx;
                    // Compressor housing (axis across the car), its snail scroll and inlet bell.
                    Part(Shapes.Cylinder(t, Vector3.zero, new Vector3(0.2f * s, 0.05f * s, 0.2f * s), alu, "Compressor")).transform.localRotation = Quaternion.Euler(0, 0, 90);
                    Part(Shapes.Ball(t, new Vector3(0, -0.01f, 0.03f * dir), 0.2f * s, alu, "Scroll")).transform.localScale = new Vector3(0.1f * s, 0.2f * s, 0.24f * s);
                    var inlet = Part(Shapes.Cylinder(t, new Vector3(side * 0.075f * s, 0, 0), new Vector3(0.13f * s, 0.035f * s, 0.13f * s), chrome, "Inlet"));
                    inlet.transform.localRotation = Quaternion.Euler(0, 0, 90);
                    Part(Shapes.Cylinder(t, new Vector3(side * 0.112f * s, 0, 0), new Vector3(0.1f * s, 0.004f * s, 0.1f * s), black, "Inlet hole")).transform.localRotation = Quaternion.Euler(0, 0, 90);
                    // The compressor wheel you can watch spool.
                    var wheel = new GameObject("Compressor wheel").transform;
                    wheel.SetParent(t, false); wheel.localPosition = new Vector3(side * 0.116f * s, 0, 0);
                    Part(Shapes.Cylinder(wheel, Vector3.zero, new Vector3(0.025f * s, 0.006f * s, 0.025f * s), chrome, "Nut")).transform.localRotation = Quaternion.Euler(0, 0, 90);
                    for (int b = 0; b < 7; b++)
                    {
                        var blade = Part(Shapes.Box(wheel, Vector3.zero, new Vector3(0.006f * s, 0.085f * s, 0.012f * s), alu, "Blade"));
                        blade.transform.localRotation = Quaternion.Euler(b * 360f / 7, 0, 0) * Quaternion.Euler(0, 25, 0);
                        blade.transform.localPosition = blade.transform.localRotation * new Vector3(0, 0.03f * s, 0);
                    }
                    var spin = wheel.gameObject.AddComponent<Spinner>(); spin.Car = c; spin.Axis = Vector3.right * side; spin.Max = 3200 + turbo * 400;
                    // Hot side and its manifold.
                    Part(Shapes.Cylinder(t, new Vector3(-side * 0.08f * s, -0.01f, 0), new Vector3(0.18f * s, 0.05f * s, 0.18f * s), hot, "Turbine")).transform.localRotation = Quaternion.Euler(0, 0, 90);
                    Part(Shapes.Pill(t, new Vector3(-side * 0.08f * s, -0.07f * s, -0.08f * dir), new Vector3(0.05f, 0.09f, 0.05f), hot, "Downpipe")).transform.localRotation = Quaternion.Euler(60 * dir, 0, 0);
                    // Blue charge pipe toward the intercooler.
                    var pipe = Part(Shapes.Pill(t, new Vector3(0, 0.03f, 0.13f * dir), new Vector3(0.06f, 0.12f, 0.06f), blue, "Charge pipe"));
                    pipe.transform.localRotation = Quaternion.Euler(90, 0, 0);
                }
            }

            // Supercharger: a blower on the intake with a spinning pulley; Sport adds a scoop, Race a tall chrome hat.
            if (sc > 0)
            {
                var b = Holder("Blower", new Vector3(0, 0.07f, -0.02f * dir), Quaternion.identity);
                b.SetParent(bay, false);
                Part(Shapes.RoundedBox(b, new Vector3(0, 0.03f, 0), new Vector3(w * 0.3f, 0.12f, L * 0.13f), sc == 3 ? chrome : alu, "Blower case", false, 0.035f));
                for (int i = 0; i < 6; i++) Part(Shapes.Box(b, new Vector3(-w * 0.12f + i * w * 0.048f, 0.095f, 0), new Vector3(0.012f, 0.018f, L * 0.12f), alu, "Rib"));
                var pulley = new GameObject("Pulley").transform;
                pulley.SetParent(b, false); pulley.localPosition = new Vector3(0, 0.02f, dir * (L * 0.065f + 0.02f));
                Part(Shapes.Cylinder(pulley, Vector3.zero, new Vector3(0.12f, 0.02f, 0.12f), black, "Belt")).transform.localRotation = Quaternion.Euler(90, 0, 0);
                for (int i = 0; i < 3; i++) Part(Shapes.Box(pulley, Vector3.zero, new Vector3(0.1f, 0.012f, 0.046f), chrome, "Spoke")).transform.localRotation = Quaternion.Euler(0, 0, i * 60);
                var ps = pulley.gameObject.AddComponent<Spinner>(); ps.Car = c; ps.Axis = Vector3.forward; ps.Idle = 420; ps.Max = 2400;
                if (sc >= 2) Part(Shapes.RoundedBox(b, new Vector3(0, 0.15f, 0.01f * dir), new Vector3(w * 0.2f, 0.1f, L * 0.08f), sc == 3 ? chrome : black, "Scoop", false, 0.03f));
                if (sc >= 2) Part(Shapes.Box(b, new Vector3(0, 0.15f, (L * 0.04f + 0.002f) * dir), new Vector3(w * 0.17f, 0.065f, 0.006f), black, "Scoop mouth"));
                if (sc == 3) for (int i = -1; i <= 1; i += 2) Part(Shapes.Box(b, new Vector3(i * w * 0.05f, 0.21f, 0.01f * dir), new Vector3(w * 0.07f, 0.008f, L * 0.06f), black, "Butterfly"));
            }

            // Intercooler in the grille (any boost at Sport or up).
            if (!mid && (turbo >= 2 || sc >= 2))
            {
                // It follows the curve of the nose, standing just proud of the bumper.
                float fy = Mathf.Max(y0, sh.Under(true) - 0.03f);
                var nose = sh.End(true, fy + 0.1f, fy + 0.36f);
                float half = nose.Reach(w * 0.31f), proud = Save.kit != null && Save.kit.Length > 0 && Save.kit[0] == 2 ? 0.045f : 0.02f;
                Part(Bent(root, nose, half, fy + 0.155f, fy + 0.325f, proud, 0.05f, alu, "Intercooler"));
                for (int i = 0; i < 7; i++) Part(Bent(root, nose, half * 0.97f, fy + 0.167f + i * 0.022f, fy + 0.173f + i * 0.022f, proud + 0.004f, 0.01f, black, "Fin"));
            }

            // Intake: a carbon ram-air scoop (or, with an open bay, a red pod filter inside it).
            if (intake > 0)
            {
                if (turbo > 0 || sc > 0) Part(Shapes.Ball(bay, new Vector3(-w * 0.2f, 0.06f, 0.05f * dir), 0.1f, red, "Pod filter")).transform.localScale = new Vector3(0.12f, 0.1f, 0.16f);
                else
                {
                    var s = Part(Shapes.RoundedBox(bay, new Vector3(0, 0.045f, 0.04f * dir), new Vector3(w * 0.22f, 0.07f, L * 0.12f), carbon, "Ram air", false, 0.03f));
                    Part(Shapes.Box(bay, new Vector3(0, 0.05f, (L * 0.06f + 0.045f) * dir), new Vector3(w * 0.18f, 0.045f, 0.008f), black, "Ram mouth"));
                }
            }

            // Exhaust: big titanium tips out the back (dual, quad at Race).
            if (exh > 0 && (Save.kit == null || Save.kit.Length < 6 || Save.kit[5] == 0))   // a body-kit exhaust already brings its own tips
            {
                var tail = sh.End(false, y0 + 0.08f, y0 + 0.36f);
                float ty = Mathf.Max(y0 + 0.2f, sh.Under(false) + 0.05f);
                float r = 0.032f + exh * 0.008f;
                float[] xs = exh == 3 ? new[] { -0.38f, -0.26f, 0.26f, 0.38f } : new[] { -0.32f, 0.32f };
                foreach (var fx in xs)
                {
                    var tip = Part(Shapes.Cylinder(root, new Vector3(fx * w, ty, tail.At(fx * w) - 0.01f), new Vector3(r * 2, 0.06f, r * 2), chrome, "Tip"));
                    tip.transform.localRotation = Quaternion.Euler(90, 0, 0);
                    var hole = Part(Shapes.Cylinder(root, new Vector3(fx * w, ty, tail.At(fx * w) - 0.071f), new Vector3(r * 1.6f, 0.004f, r * 1.6f), black, "Tip hole"));
                    hole.transform.localRotation = Quaternion.Euler(90, 0, 0);
                }
            }

            // Big brakes: cross-drilled rotors and calipers behind every wheel.
            if (brakes > 0)
                foreach (var wh in sh.wheels)
                {
                    float sx = Mathf.Sign(wh.x), rr = sh.wheelR * (0.5f + brakes * 0.06f);
                    // Just behind the spokes: swapped rims and the Legends cars have a closed barrel further in.
                    float deep = c.Spec.Width > 0 || Pick(RimDesigns, Save.carRim) != null ? CarDress.On(c).RimFace(wh) - 0.098f : -0.07f;
                    var rot = Part(Shapes.Cylinder(root, new Vector3(wh.x + sx * deep, wh.y, wh.z), new Vector3(rr * 2, 0.012f, rr * 2), Shapes.Mat(Shapes.Hex("#8C8F96"), 0.7f), "Rotor"));
                    rot.transform.localRotation = Quaternion.Euler(0, 0, 90);
                    var cal = Part(Shapes.RoundedBox(root, new Vector3(wh.x + sx * (deep + 0.01f), wh.y + rr * 0.62f, wh.z - rr * 0.3f), new Vector3(0.034f, rr * 0.45f, rr * 0.75f), red, "Big caliper", false, 0.015f));
                    cal.transform.localRotation = Quaternion.Euler(30, 0, 0);
                }

            // Lightweight: carbon hood, then roof, then trunk.
            if (light > 0)
            {
                float hz = front - L * 0.17f;
                if (!mid || light >= 2)
                {
                    var hood = Part(Shapes.RoundedBox(root, new Vector3(0, sh.Top(hz) + 0.006f, hz), new Vector3(w * 0.62f, 0.008f, L * 0.2f), carbon, "Carbon hood", false, 0.04f));
                    hood.transform.localRotation = Quaternion.Euler(-sh.Slope(hz), 0, 0);
                }
                float cz = (front + back) / 2 - L * 0.04f;
                if (light >= 2) Part(Shapes.RoundedBox(root, new Vector3(0, sh.Top(cz) + 0.006f, cz), new Vector3(w * 0.55f, 0.008f, L * 0.14f), carbon, "Carbon roof", false, 0.05f));
                float tz = back + L * 0.09f;
                if (light >= 3) { var tr = Part(Shapes.RoundedBox(root, new Vector3(0, sh.Top(tz) + 0.006f, tz), new Vector3(w * 0.6f, 0.008f, L * 0.1f), carbon, "Carbon trunk", false, 0.04f)); tr.transform.localRotation = Quaternion.Euler(-sh.Slope(tz), 0, 0); }
            }

            // Nitrous: blue bottles behind the seats, seen through the glass.
            if (nos > 0)
            {
                float nz = (front + back) / 2 - L * 0.12f, ny = Mathf.Lerp(y0, sh.Top(nz), 0.55f);
                for (int i = 0; i < nos; i++)
                {
                    var bottle = Part(Shapes.Pill(root, new Vector3((nos == 1 ? 0 : (i == 0 ? -0.16f : 0.16f)), ny, nz), new Vector3(0.13f, 0.24f, 0.13f), blue, "NOS bottle"));
                    bottle.transform.localRotation = Quaternion.Euler(0, 0, 90);
                }
            }
        }

        /// Cloud shots (OnlyShots "parts"): the visible parts on several cars, front-engine and mid-engine.
        System.Collections.IEnumerator VisibleModsShots(System.Func<string, float, System.Collections.IEnumerator> snap)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; Rig.Snap(); }
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            Save.minute = 13 * 60;
            Save.money = 120000;
            You.transform.position = BayAt + new Vector3(-30, 0, 12);   // out of the pictures
            int n = 720;
            foreach (var kit in new[] { "bl-mustang", "bl-370z", "bl-sti", "bl-720s" })
            {
                int idx = System.Array.FindIndex(Car.Lineup, m => m.Kit == kit);
                if (idx < 0) continue;
                Save.car = idx; Save.carClaimed = true;
                Save.carPaint = ""; Save.carGlow = ""; Save.kit = new int[KitParts.Length];
                Save.carParts = new int[PerfParts.Length];
                Save.carParts[0] = 2; Save.carParts[3] = 1; Save.carParts[4] = 3; Save.carParts[10] = 2; Save.carParts[11] = 1; Save.nitrous = 2;
                RebuildCar();
                if (MyCar == null) continue;
                MyCar.transform.SetPositionAndRotation(new Vector3(BayAt.x, 0, BayAt.z), Quaternion.Euler(0, 90, 0));   // in the Row Motors bay, walls hidden
                HideBayWalls(true);
                MyCar.Stop(); MyCar.Running = true;
                MyCar.Spec = MySpec(); ApplyMods(MyCar);
                var t = MyCar.transform;
                bool mid = MidEngine(MyCar);
                float L = MyCar.Length;
                var bay = t.position + t.forward * (mid ? -L * 0.3f : L * 0.3f) + Vector3.up * 1.0f;
                string name = kit.Substring(3);
                Cam(bay, t.eulerAngles.y + (mid ? 0 : 180) + 25, 42, 3.2f);
                yield return snap(n++ + "-parts-" + name + "-twin-turbo", 1.6f);
                Cam(t.position - t.forward * L * 0.45f + Vector3.up * 0.5f, t.eulerAngles.y + 25, 12, 4f);
                yield return snap(n++ + "-parts-" + name + "-rear", 0.8f);
                Save.carParts[0] = 0; Save.carParts[1] = 3;
                MyCar.Spec = MySpec(); ApplyMods(MyCar);
                Cam(bay, t.eulerAngles.y + (mid ? 0 : 180) - 25, 42, 3.2f);
                yield return snap(n++ + "-parts-" + name + "-supercharger", 1.2f);
            }
        }

        /// Cloud shots (tour "kitall"): every body kit category at its top style, on the shop camera, on four kinds of car.
        System.Collections.IEnumerator KitAllShots(System.Func<string, float, System.Collections.IEnumerator> snap)
        {
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            Save.minute = 13 * 60;
            You.transform.position = BayAt + new Vector3(-30, 0, 12);
            HideBayWalls(true);
            int n = 740;
            foreach (var kit in new[] { "bl-mustang", "bl-supra", "bl-c8" })
            {
                int idx = System.Array.FindIndex(Car.Lineup, m => m.Kit == kit);
                if (idx < 0) continue;
                Save.car = idx; Save.carClaimed = true; Save.carPaint = ""; Save.carGlow = ""; Save.kitFinish = 0; Save.nitrous = 0;
                Save.carParts = new int[PerfParts.Length];
                Save.kit = new int[KitParts.Length];
                RebuildCar();
                if (MyCar == null) continue;
                MyCar.transform.SetPositionAndRotation(new Vector3(BayAt.x, 0, BayAt.z), Quaternion.Euler(0, 90, 0));
                MyCar.Stop();
                string name = kit.Substring(3);
                for (int cat = 0; cat < KitParts.Length; cat++)
                {
                    Save.kit = new int[KitParts.Length];
                    Save.kit[cat] = KitParts[cat].styles.Length - 1;
                    ApplyMods(MyCar);
                    ShopCam(KitView[cat]); Rig.Snap();
                    yield return snap(n++ + "-kit-" + name + "-" + KitParts[cat].name.ToLower().Replace(' ', '-'), 0.8f);
                }
                // A middle style too, where the modeled part and the built part meet: GT wing vs swan-neck.
                Save.kit = new int[KitParts.Length]; Save.kit[4] = 3; Save.kit[0] = 1; Save.kit[1] = 2; Save.kit[6] = 1;
                ApplyMods(MyCar); ShopCam(ShopView.Whole); Rig.Snap();
                yield return snap(n++ + "-kit-" + name + "-mix", 0.8f);
                // The performance exhaust on the shop's rear view.
                Save.kit = new int[KitParts.Length]; EnsurePerf(); Save.carParts[4] = 3; MyCar.Spec = MySpec();
                ApplyMods(MyCar); ShopCam(ShopView.Rear); Rig.Snap();
                yield return snap(n++ + "-kit-" + name + "-perf-exhaust", 0.8f);
                n = (n / 20 + 1) * 20;
            }
            HideBayWalls(false);
        }
    }
}
