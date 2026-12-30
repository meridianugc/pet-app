using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PocketPet
{
    /// The Skylark, a high-wing four-seater modeled in Blender (Tools/blender/plane/skylark.py). Everything a
    /// pilot moves really moves: flaps, ailerons, elevator, rudder, nose wheel, both yokes, the throttle. The six
    /// round gauges read what the plane is doing, the horizon rolls and pitches, and the screen shows the town.
    /// The origin is on the ground between the main wheels, nose +z.
    public class Skylark : MonoBehaviour
    {
        // What to show. Whoever flies it sets these; parked, they stay as they are.
        public float Knots, Feet, Heading, Pitch, Bank, Rpm = 0, Fuel = 0.8f, Oil = 0;
        public float FlapDegrees, Aileron, Elevator, Rudder, NoseTurn, Throttle, RollSpeed;
        public bool Lamps = true;

        /// The Kestrel: the same cockpit in a longer body, with six seats behind it and an engine on each wing.
        public bool Twin { get; private set; }
        /// The Nightjar out of Hangar Zero (BlackJet.cs): black plates, two jets, a glass sight, and no lamps that blink.
        public bool Dark { get; private set; }
        Transform sight; Material mapLook; readonly Dictionary<string, Transform> darkParts = new Dictionary<string, Transform>(); float legs = 1;
        /// Wheels up once you're away, down again when you come in low.
        public bool Legs = true;
        static readonly Vector3[] TwinEdges =
        {
            new Vector3(0, 1.27f, 3.7f), new Vector3(0, 0.95f, 1.8f), new Vector3(0, 1.1f, -3.6f), new Vector3(0, 1.6f, -7.0f), new Vector3(0, 3.0f, -6.6f), new Vector3(-6.8f, 1.42f, 0.3f), new Vector3(6.8f, 1.42f, 0.3f),
            new Vector3(-4.4f, 1.24f, 0.4f), new Vector3(4.4f, 1.24f, 0.4f), new Vector3(-2.2f, 1.24f, 2.4f), new Vector3(2.2f, 1.24f, 2.4f), new Vector3(-1.7f, 3.05f, -6.8f), new Vector3(1.7f, 3.05f, -6.8f),
        };
        /// An airliner (Airframe.cs), real size.
        public Airframe Air { get; private set; }
        public bool Big => Air != null;
        /// Wheels on the ground: the spoilers stand up when you brake.
        public bool Down = true; Vector3[] bigEdges; Texture2D townMap;
        /// What touches the world on this one.
        public Vector3[] Reach => Big ? bigEdges : Dark ? BlackJet.Edges : Twin ? TwinEdges : Edges;
        /// Where the pilot looks from, and how much farther back the camera stands than behind the little one.
        public Vector3 Eyes => Big ? Air.Eye : Dark ? BlackJet.Eye : Eye;
        public float Size => Big ? Mathf.Max(1, 0.083f * Mathf.Max(Air.S.Length, Air.S.Span * 2)) : Dark ? 1.75f : Twin ? 1.42f : 1;
        public float Middle => Big ? Air.S.Belly + Air.S.Tall * 0.82f : Twin || Dark ? 2.4f : 1.9f;
        /// The lamp in the nose, for night landings.
        public void Beam(bool on)
        {
            if (beam == null)
            {
                if (!on) return;
                beam = new GameObject("Landing light").AddComponent<Light>(); beam.transform.SetParent(transform, false); beam.transform.localPosition = Big ? new Vector3(0, Air.S.Belly * 0.85f, Air.S.NoseD * 0.82f) : Dark ? new Vector3(0, 1.0f, 5.5f) : Twin ? new Vector3(0, 0.9f, 2.8f) : new Vector3(0, 1.1f, 3.0f); beam.transform.localRotation = Quaternion.Euler(7, 0, 0);
                beam.type = LightType.Spot; beam.spotAngle = 34; beam.innerSpotAngle = 12; beam.range = Big && Air.S.L > 0.6f ? 260 : 170; beam.intensity = 26; beam.color = Shapes.Hex("#FFF3DC"); beam.shadows = LightShadows.None;
                lamp = Shapes.Ball(transform, beam.transform.localPosition + Vector3.forward * (Twin ? -0.1f : -0.12f), Twin ? 0.16f : 0.13f, Shapes.Glow(new Color(3, 2.9f, 2.6f)), "Landing lamp");
            }
            if (beam.enabled != on) { beam.enabled = on; lamp.SetActive(on); }
        }
        Light beam; GameObject lamp;

        /// The pilot's eyes, in the plane's own space.
        public static readonly Vector3 Eye = new Vector3(-0.25f, 1.985f, -0.05f);
        /// What touches the world: nose, tail, wing tips, belly, fin top. Wheels are apart.
        public static readonly Vector3[] Edges =
        {
            new Vector3(0, 1.3f, 3.0f), new Vector3(0, 1.1f, 1.4f), new Vector3(0, 1.2f, -2.2f), new Vector3(0, 1.7f, -4.6f), new Vector3(0, 2.9f, -4.3f),
            new Vector3(-5.4f, 2.5f, 0.3f), new Vector3(5.4f, 2.5f, 0.3f), new Vector3(-2.8f, 2.4f, 0.4f), new Vector3(2.8f, 2.4f, 0.4f), new Vector3(-1.7f, 1.7f, -4.4f), new Vector3(1.7f, 1.7f, -4.4f),
        };
        public Transform Model { get; private set; }
        public GameObject Cabin { get; private set; }

        class Part { public Transform T; public Vector3 At; public Quaternion Rest; }
        readonly Dictionary<string, Part> parts = new Dictionary<string, Part>();
        readonly Transform[] needles = new Transform[8];
        static readonly Quaternion Lean = Quaternion.Euler(9, 0, 0);     // the panel leans away at the top
        static readonly Vector3[] Dials =
        {
            new Vector3(-0.425f, 1.618f, 0.9542f), new Vector3(-0.263f, 1.618f, 0.9542f), new Vector3(-0.101f, 1.618f, 0.9542f),
            new Vector3(-0.425f, 1.454f, 0.9282f), new Vector3(-0.263f, 1.454f, 0.9282f), new Vector3(-0.101f, 1.454f, 0.9282f),
        };
        const float DialR = 0.066f;
        Mesh horizon; readonly Vector2[] horizonAt = new Vector2[33], horizonUv = new Vector2[33];
        float shownKnots, shownFeet, shownRpm, shownOil, shownFuel, spin, wheel, blink;
        GameObject strobe, beacon; readonly List<(Renderer disc, Renderer blades, Transform blur, string tag)> props = new List<(Renderer, Renderer, Transform, string)>(); float blurTurn; Material screen; Transform mapArrow;
        bool close;

        // ---------- Building one ----------

        /// livery: "" is the white and blue it comes with; a hex tints the white.
        public static Skylark Build(Transform parent, Vector3 at, float yaw, string tint = null, bool twin = false, bool dark = false)
        {
            var go = new GameObject(dark ? "Nightjar" : twin ? "Kestrel" : "Skylark");
            go.transform.SetParent(parent, false); go.transform.position = at; go.transform.rotation = Quaternion.Euler(0, yaw, 0);
            var s = go.AddComponent<Skylark>(); s.Twin = twin; s.Dark = dark; if (dark) s.MakeDark(); else s.Make(tint);
            return s;
        }

        /// An airliner in an airline's colors.
        public static Skylark Build(Transform parent, Vector3 at, float yaw, AirSpec spec, Jet.Livery livery)
        {
            var go = new GameObject(spec.Name); go.transform.SetParent(parent, false); go.transform.position = at; go.transform.rotation = Quaternion.Euler(-spec.Sit, yaw, 0);
            var s = go.AddComponent<Skylark>(); s.MakeBig(spec, livery); return s;
        }

        void MakeBig(AirSpec spec, Jet.Livery livery)
        {
            Air = Airframe.Make(transform, spec, livery); Model = Air.Root; bigEdges = Air.Edges(); foreach (var (n, t) in Air.Pieces()) parts[n] = new Part { T = t, At = t.localPosition, Rest = t.localRotation };
            strobe = new GameObject("Strobes"); strobe.transform.SetParent(transform, false); foreach (int e in new[] { -1, 1 }) Shapes.Ball(strobe.transform, Vector3.Scale(bigEdges[6], new Vector3(e, 1, 1)) + new Vector3(0, -0.35f, 0.1f), 0.2f, Shapes.Glow(new Color(2.2f, 2.2f, 2.4f)), "Strobe");
            beacon = new GameObject("Beacons"); beacon.transform.SetParent(transform, false); foreach (float y in new[] { spec.Belly + spec.Tall + 0.05f, spec.Belly - 0.16f }) Shapes.Ball(beacon.transform, new Vector3(0, y, 2.5f), 0.22f, Shapes.Glow(new Color(2.4f, 0.25f, 0.18f)), "Beacon"); strobe.SetActive(false); beacon.SetActive(false);
        }

        void BigTick(float dt)
        {
            float power = Rpm < 300 ? 0 : 0.18f + 0.82f * Mathf.InverseLerp(720, 2520, Rpm); Air.Tick(dt, FlapDegrees, Aileron, Elevator, Rudder, power, RollSpeed, NoseTurn, Legs, Down && RollSpeed > 6 && Throttle < 0.03f);
            blink += dt; bool run = Rpm > 300 && Lamps, a = run && (Mathf.Repeat(blink, 1.2f) < 0.07f || Mathf.Repeat(blink - 0.16f, 1.2f) < 0.07f), b = run && Mathf.Repeat(blink, 1.0f) < 0.16f; if (strobe.activeSelf != a) strobe.SetActive(a); if (beacon.activeSelf != b) beacon.SetActive(b);
            if (close) Air.CockpitTick(dt, Aileron, Elevator, Throttle, FlapDegrees, Pitch, Bank, Knots, Feet, Mathf.InverseLerp(720, 2520, Rpm));
        }

        void BigCabin()
        {
            var (cabin, map) = Air.Cockpit(transform, Surface("Horizon", null)); Cabin = cabin.gameObject; screen = new Material(map.sharedMaterial); map.sharedMaterial = screen; SetMap(townMap); foreach (var r in cabin.GetComponentsInChildren<MeshRenderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;
        }

        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

        static Material Surface(string name, string tint, bool twin = false)
        {
            string key = name + (name == "Livery" ? tint + twin : "");
            if (mats.TryGetValue(key, out var m) && m != null) return m;
            Material Lit(string hex, float smooth, float metal = 0) { var x = new Material(Shapes.Mat(Shapes.Hex(hex), smooth)); if (x.HasProperty("_Metallic")) x.SetFloat("_Metallic", metal); return x; }
            Material Pic(string file, string hex, float smooth, bool lit = true)
            {
                var x = lit ? Lit(hex, smooth) : new Material(Shapes.Glow(Shapes.Hex(hex))); var tex = Resources.Load<Texture2D>("PocketPet/Plane/" + file);
                if (tex != null) { if (x.HasProperty("_BaseMap")) x.SetTexture("_BaseMap", tex); x.mainTexture = tex; }
                return x;
            }
            Material Clear(Color c, float smooth) { var t = Resources.Load<Material>("PocketPet/Water"); var x = t != null ? new Material(t) : new Material(Shapes.Mat(c, smooth)); Shapes.SetColor(x, c); if (x.HasProperty("_Smoothness")) x.SetFloat("_Smoothness", smooth); return x; }
            switch (name)
            {
                case "Livery": m = Pic(twin ? "paint-twin" : "paint", string.IsNullOrEmpty(tint) ? "#FFFFFF" : tint, 0.78f); if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0.05f); break;
                case "Glass": m = Clear(new Color(0.10f, 0.15f, 0.19f, 0.26f), 0.96f); break;
                case "Disc": m = Clear(new Color(0.16f, 0.17f, 0.19f, 0.10f), 0.3f); break;
                case "Dials": m = Pic("dials", "#E4E4E0", 0.2f, false); break;
                case "Horizon": m = Pic("horizon", "#DDDDD8", 0.2f, false); break;
                case "Liner": m = Lit("#C9C3B6", 0.12f); break;
                case "Panel": m = Lit("#4A4E55", 0.22f); break;
                case "Leather": m = Lit("#6A4A33", 0.38f); break;
                case "Seat": m = Lit("#8A6444", 0.32f); break;
                case "Carpet": m = Lit("#3E4249", 0.03f); break;
                case "Navy": m = Lit("#1B2750", 0.72f); break;
                case "White": m = Lit("#E9ECEF", 0.7f); break;
                case "KitePaint": m = Pic("kite", "#FFFFFF", 0.3f); break;
                case "KiteGlass": m = Lit("#0B0F12", 0.94f); break;
                case "KiteSeat": m = Lit("#6A2A22", 0.1f); break;
                case "KiteFloor": m = Lit("#3C3D31", 0.12f); break;
                case "Hull": m = Lit("#2B2E33", 0.8f); break;
                case "Deck": m = Lit("#8E8B84", 0.2f); break;
                case "Stripe": m = Lit("#B3261E", 0.7f); break;
                case "Cushion": m = Lit("#D8CFBC", 0.35f); break;
                case "Skin": m = Lit("#B98566", 0.3f); break;
                case "Beam": m = new Material(Shapes.Glow(new Color(2.2f, 2.0f, 1.6f))); break;
                case "Red": m = new Material(Shapes.Glow(Shapes.Hex("#FF3B30"))); break;
                case "Blue": m = new Material(Shapes.Glow(Shapes.Hex("#3B6BFF"))); break;
                case "Chrome": m = Lit("#E4E6EA", 0.92f, 1); break;
                case "Alloy": m = Lit("#AEB3BA", 0.6f, 0.7f); break;
                case "Tire": m = Lit("#19191B", 0.18f); break;
                case "Dark": m = Lit("#1E2024", 0.35f); break;
                case "Gold": m = Lit("#E0A92E", 0.5f, 0.1f); break;
                case "RedKnob": m = Lit("#C4291F", 0.6f); break;
                case "LensRed": m = new Material(Shapes.Glow(Shapes.Hex("#FF3B30"))); break;
                case "LensGreen": m = new Material(Shapes.Glow(Shapes.Hex("#35E07C"))); break;
                case "LensWhite": m = Lit("#F4F6F8", 0.95f); break;
                case "Screen": m = new Material(Shapes.Glow(Color.white)); break;
                default: m = Lit("#8A8F96", 0.4f); break;
            }
            m.name = "Skylark " + name; mats[key] = m;
            return m;
        }

        /// Another model from the same workshop (Tools/blender/plane/chase.py), in the same paints.
        public static Transform Dress(Transform on, string model)
        {
            var prefab = Catalog.Find(model); if (prefab == null) { Debug.LogError("[PocketPet] " + model + " is missing."); return null; }
            var go = Instantiate(prefab, on, false); go.name = "Model"; foreach (var a in go.GetComponentsInChildren<Animator>(true)) Destroy(a);
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                bool disc = r.name.EndsWith("Disc"); var list = r.sharedMaterials; for (int i = 0; i < list.Length; i++) if (list[i] != null) list[i] = Surface(disc ? "Disc" : list[i].name.Split(' ')[0].Split('.')[0], null);
                r.sharedMaterials = list; r.shadowCastingMode = disc || r.name == "Glass" ? ShadowCastingMode.Off : ShadowCastingMode.On;
            }
            return go.transform;
        }

        void MakeDark()
        {
            Model = BlackJet.Make(transform, darkParts); foreach (var p in darkParts) parts[p.Key] = new Part { T = p.Value, At = p.Value.localPosition, Rest = p.Value.localRotation };
            Burn(0);
        }

        /// The cockpit is only there for whoever sits in it.
        void DarkCabin()
        {
            var (cabin, map, glass) = BlackJet.Cockpit(transform); Cabin = cabin.gameObject; sight = glass; mapLook = new Material(map.sharedMaterial); map.sharedMaterial = mapLook; screen = mapLook; SetMap(townMap);
            foreach (var r in cabin.GetComponentsInChildren<MeshRenderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;
        }

        void Burn(float power) { foreach (var n in new[] { "BurnL", "BurnR" }) if (parts.TryGetValue(n, out var p)) { bool on = power > 0.04f; if (p.T.gameObject.activeSelf != on) p.T.gameObject.SetActive(on); p.T.localScale = new Vector3(1, 0.35f + 0.65f * power, 1 + power * 5); } }

        void DarkTick(float dt)
        {
            Turn("AileronL", Vector3.right, Aileron * -16 + Elevator * -9); Turn("AileronR", Vector3.right, Aileron * 16 + Elevator * -9); Turn("FinL", Vector3.up, -Rudder * 16); Turn("FinR", Vector3.up, -Rudder * 16);
            wheel = Mathf.Repeat(wheel + RollSpeed / 0.34f * Mathf.Rad2Deg * dt, 360); Turn("WheelL", Vector3.right, wheel); Turn("WheelR", Vector3.right, wheel);
            if (parts.TryGetValue("WheelN", out var wn)) wn.T.localRotation = Quaternion.Euler(0, NoseTurn, 0) * Quaternion.AngleAxis(wheel, Vector3.right) * wn.Rest;
            Burn(Rpm < 300 ? 0 : Mathf.InverseLerp(720, 2520, Rpm) * (0.9f + 0.1f * Mathf.Sin(Time.time * 53)));
            legs = Mathf.MoveTowards(legs, Legs ? 1 : 0, dt * 0.7f); float up = (1 - Mathf.SmoothStep(0, 1, legs)) * 1.15f;
            foreach (var n in new[] { "Legs", "WheelL", "WheelR", "WheelN" }) if (parts.TryGetValue(n, out var p)) { bool on = legs > 0.02f; if (p.T.gameObject.activeSelf != on) p.T.gameObject.SetActive(on); p.T.localPosition = p.At + Vector3.up * up; }
            // The sight keeps to the horizon while the jet rolls round it.
            if (close && sight != null) sight.localRotation = Quaternion.Euler(0, 0, Bank);
        }

        void Make(string tint)
        {
            var prefab = Catalog.Find(Twin ? "bl-kestrel" : "bl-skylark");
            if (prefab == null) { Debug.LogError("[PocketPet] The plane's model is missing."); return; }
            var go = Instantiate(prefab, transform, false); go.name = "Model"; Model = go.transform;
            foreach (var a in go.GetComponentsInChildren<Animator>(true)) Destroy(a);
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                var list = r.sharedMaterials;
                for (int i = 0; i < list.Length; i++) if (list[i] != null) list[i] = Surface(r.name.StartsWith("Disc") ? "Disc" : list[i].name.Split(' ')[0].Split('.')[0], tint, Twin);
                r.sharedMaterials = list;
                bool clear = r.name == "Glass" || r.name.StartsWith("Disc") || r.name == "Screen" || r.name == "Lamps";
                r.shadowCastingMode = clear ? ShadowCastingMode.Off : ShadowCastingMode.On;
                parts[r.name] = new Part { T = r.transform, At = r.transform.localPosition, Rest = r.transform.localRotation };
            }
            var inside = new GameObject("Cockpit").transform; inside.SetParent(transform, false); Cabin = inside.gameObject;
            foreach (var n in new[] { "Horizon" }) if (parts.TryGetValue(n, out var p)) p.T.gameObject.SetActive(false);
            foreach (var tag in Twin ? new[] { "L", "R" } : new[] { "" })
            {
                if (!parts.TryGetValue("Disc" + tag, out var d)) continue;
                // The still ring from the model gives the place; what you see is a drawn blur of the blades going round.
                d.T.gameObject.SetActive(false); var blur = GameObject.CreatePrimitive(PrimitiveType.Quad).transform; Destroy(blur.GetComponent<Collider>()); blur.name = "Propeller blur"; blur.SetParent(transform, false);
                blur.localPosition = transform.InverseTransformPoint(d.T.position); blur.localScale = Vector3.one * 1.96f; var disc = blur.GetComponent<Renderer>(); disc.sharedMaterial = Blur(); disc.shadowCastingMode = ShadowCastingMode.Off; disc.enabled = false;
                props.Add((disc, parts.TryGetValue("Blades" + tag, out var bl) ? bl.T.GetComponent<Renderer>() : null, blur, tag));
            }

            // Needles: airspeed, altitude (long and short), engine, fuel, oil.
            var white = new Material(Shapes.Glow(Shapes.Hex("#F2F2EC"))); var gold = Shapes.Glow(Shapes.Hex("#FFB02E"));
            needles[0] = Needle(inside, Dials[0], white, 0.052f, 0.0042f); needles[1] = Needle(inside, Dials[2], white, 0.054f, 0.0036f); needles[2] = Needle(inside, Dials[2], white, 0.034f, 0.006f);
            needles[3] = Needle(inside, Dials[4], white, 0.052f, 0.0042f); needles[4] = Needle(inside, Dials[5] - Vector3.right * 0.02f, white, 0.036f, 0.0036f); needles[5] = Needle(inside, Dials[5] + Vector3.right * 0.02f, white, 0.036f, 0.0036f);
            MakeHorizon(inside, gold);
            // The screen shows the town from above, you in the middle.
            if (parts.TryGetValue("Screen", out var sc)) { screen = new Material(Surface("Screen", null)); sc.T.GetComponent<Renderer>().sharedMaterial = screen; }
            // The red beacon on the fin and the white strobes at the tips.
            strobe = new GameObject("Strobes"); strobe.transform.SetParent(transform, false);
            foreach (int e in new[] { -1, 1 }) Shapes.Ball(strobe.transform, Twin ? new Vector3(e * 6.98f, 1.46f, 0.1f) : new Vector3(e * 5.46f, 2.52f, 0.1f), 0.16f, Shapes.Glow(new Color(2.2f, 2.2f, 2.4f)), "Strobe");
            beacon = Shapes.Ball(transform, Twin ? new Vector3(0, 2.36f, -1.6f) : new Vector3(0, 3.02f, -4.3f), 0.17f, Shapes.Glow(new Color(2.4f, 0.25f, 0.18f)), "Beacon");
            strobe.SetActive(false); beacon.SetActive(false);
            foreach (var r in inside.GetComponentsInChildren<MeshRenderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;
            Close(false);
        }

        static Material blurLook;

        /// A propeller at speed: a thin smoky disc, darker where the blades keep coming round, with a faint yellow edge.
        static Material Blur()
        {
            if (blurLook != null) return blurLook;
            const int S = 256; var tex = new Texture2D(S, S, TextureFormat.RGBA32, true) { name = "Propeller blur", wrapMode = TextureWrapMode.Clamp }; var px = new Color32[S * S];
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                float u = (x + 0.5f) / S * 2 - 1, v = (y + 0.5f) / S * 2 - 1, r = Mathf.Sqrt(u * u + v * v), c = r > 0 ? Mathf.Abs(v / r) : 0;
                float a = (0.17f + 0.34f * Mathf.Pow(c, 14) + 0.14f * Mathf.Pow(c, 3)) * Mathf.InverseLerp(1, 0.965f, r) * Mathf.InverseLerp(0.08f, 0.2f, r), tip = Mathf.InverseLerp(0.9f, 0.915f, r) * Mathf.InverseLerp(0.975f, 0.96f, r);
                var k = Color.Lerp(new Color(0.13f, 0.135f, 0.15f), new Color(0.62f, 0.47f, 0.18f), tip * 0.8f); k.a = a + tip * 0.02f * Mathf.InverseLerp(1, 0.965f, r); px[y * S + x] = k;
            }
            tex.SetPixels32(px); tex.Apply(true, true);
            blurLook = new Material(Resources.Load<Material>("PocketPet/Blood")) { name = "Propeller blur", mainTexture = tex }; if (blurLook.HasProperty("_BaseMap")) blurLook.SetTexture("_BaseMap", tex); if (blurLook.HasProperty("_Cull")) blurLook.SetFloat("_Cull", 0);
            return blurLook;
        }

        static Transform Needle(Transform parent, Vector3 dial, Material m, float reach, float wide)
        {
            var hub = new GameObject("Needle").transform; hub.SetParent(parent, false); hub.localPosition = dial + Lean * new Vector3(0, 0, -0.004f); hub.localRotation = Lean;
            float back = reach * 0.24f;
            var mesh = new Mesh { name = "Needle" };
            mesh.vertices = new[] { new Vector3(-wide / 2, -back), new Vector3(-wide / 2, reach * 0.82f), new Vector3(0, reach), new Vector3(wide / 2, reach * 0.82f), new Vector3(wide / 2, -back) };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3, 0, 3, 4 }; mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var go = new GameObject("Hand"); go.transform.SetParent(hub, false); go.AddComponent<MeshFilter>().sharedMesh = mesh; go.AddComponent<MeshRenderer>().sharedMaterial = m;
            Shapes.Cylinder(hub, new Vector3(0, 0, -0.001f), new Vector3(0.013f, 0.0015f, 0.013f), Shapes.Mat(Shapes.Hex("#15161A"), 0.4f), "Hub").transform.localRotation = Quaternion.Euler(90, 0, 0);
            return hub;
        }

        void MakeHorizon(Transform parent, Material gold)
        {
            horizon = new Mesh { name = "Horizon" }; horizon.MarkDynamic();
            var v = new Vector3[33]; var t = new int[32 * 3];
            for (int i = 0; i < 32; i++)
            {
                float a = i * Mathf.PI / 16; horizonAt[i + 1] = new Vector2(Mathf.Sin(a), Mathf.Cos(a)); v[i + 1] = horizonAt[i + 1] * 0.058f;
                t[i * 3] = 0; t[i * 3 + 1] = i + 1; t[i * 3 + 2] = (i + 1) % 32 + 1;
            }
            horizon.vertices = v; horizon.triangles = t; horizon.uv = horizonUv; horizon.RecalculateNormals(); horizon.RecalculateBounds();
            var hub = new GameObject("Horizon").transform; hub.SetParent(parent, false); hub.localPosition = Dials[1] + Lean * new Vector3(0, 0, -0.003f); hub.localRotation = Lean;
            hub.gameObject.AddComponent<MeshFilter>().sharedMesh = horizon; hub.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Surface("Horizon", null);
            // The little plane that stays put.
            foreach (int e in new[] { -1, 1 }) Shapes.Box(hub, new Vector3(e * 0.024f, 0, -0.002f), new Vector3(0.024f, 0.003f, 0.001f), gold, "Wing");
            Shapes.Box(hub, new Vector3(0, 0, -0.002f), new Vector3(0.005f, 0.005f, 0.001f), gold, "Dot");
        }

        /// Flying from the seat: the propeller nearly vanishes and small parts are worth drawing.
        public void Close(bool on)
        {
            close = on; if (Big) { if (on && Cabin == null) BigCabin(); if (Cabin != null) Cabin.SetActive(on); return; } if (Dark) { if (on && Cabin == null) DarkCabin(); if (Cabin != null) Cabin.SetActive(on); foreach (var n in new[] { "Glass" }) if (parts.TryGetValue(n, out var g)) g.T.gameObject.SetActive(!on); return; }
            if (Cabin != null) Cabin.SetActive(on);
            foreach (var n in new[] { "Panel", "Cabin", "YokeL", "YokeR", "Throttle", "FlapLever", "Card", "Screen" }) if (parts.TryGetValue(n, out var p)) p.T.GetComponent<Renderer>().enabled = true;
        }

        /// Takes a piece off (it broke).
        public Transform Take(string name) { if (!parts.TryGetValue(name, out var p) || p.T == null) return null; parts.Remove(name); foreach (var q in props) q.disc.enabled = false; p.T.gameObject.SetActive(true); if (p.T.TryGetComponent<Renderer>(out var look)) look.enabled = true; return p.T; }

        public void SetMap(Texture2D town) { townMap = town; if (screen != null && town != null) { if (screen.HasProperty("_BaseMap")) screen.SetTexture("_BaseMap", town); screen.mainTexture = town; } }
        /// Which piece of the town picture the screen shows.
        public void MapWindow(Vector2 mid, Vector2 size)
        {
            if (screen == null) return;
            if (screen.HasProperty("_BaseMap")) { screen.SetTextureScale("_BaseMap", size); screen.SetTextureOffset("_BaseMap", mid - size / 2); }
            screen.mainTextureScale = size; screen.mainTextureOffset = mid - size / 2;
        }

        // ---------- Every frame ----------

        void Turn(string name, Vector3 axis, float degrees)
        {
            if (parts.TryGetValue(name, out var p)) p.T.localRotation = Quaternion.AngleAxis(degrees, axis) * p.Rest;
        }

        void Update()
        {
            if (Model == null) return;
            float dt = Time.deltaTime; if (Big) { BigTick(dt); return; } if (Dark) { DarkTick(dt); return; }
            // The propeller: blades you can count at idle, a shimmer above that.
            spin = Mathf.Repeat(spin + Rpm * 6 * dt, 360); bool fast = Rpm > 560;
            if (fast && props.Count > 0) { blurTurn = Mathf.Repeat(blurTurn + Rpm * 0.22f * dt, 360); var l = RenderSettings.ambientSkyColor; float g = Mathf.Clamp(0.12f + l.grayscale * 1.3f, 0.12f, 1); Shapes.SetColor(blurLook, new Color(g, g, g, 1)); }
            foreach (var (disc, blades, blur, tag) in props)
            {
                Turn("Prop" + tag, Vector3.forward, -spin); Turn("Blades" + tag, Vector3.forward, -spin);
                if (disc.enabled != fast) disc.enabled = fast;
                if (fast) blur.localRotation = Quaternion.Euler(0, 0, -blurTurn);
                if (blades != null && blades.enabled == fast) blades.enabled = !fast;
            }
            Turn("FlapL", Vector3.right, FlapDegrees); Turn("FlapR", Vector3.right, FlapDegrees);
            Turn("AileronL", Vector3.right, Aileron * -16); Turn("AileronR", Vector3.right, Aileron * 16);
            Turn("Elevator", Vector3.right, -Elevator * 20); Turn("Rudder", Vector3.up, -Rudder * 20);
            wheel = Mathf.Repeat(wheel + RollSpeed / (Twin ? 0.27f : 0.2f) * Mathf.Rad2Deg * dt, 360);
            Turn("WheelL", Vector3.right, wheel); Turn("WheelR", Vector3.right, wheel);
            if (parts.TryGetValue("WheelN", out var wn)) wn.T.localRotation = Quaternion.Euler(0, NoseTurn, 0) * Quaternion.AngleAxis(wheel, Vector3.right) * wn.Rest;
            blink += dt; bool run = Rpm > 300 && Lamps;
            bool a = run && Mathf.Repeat(blink, 1.2f) < 0.07f || run && Mathf.Repeat(blink - 0.16f, 1.2f) < 0.07f, b = run && Mathf.Repeat(blink, 1.0f) < 0.16f;
            if (strobe != null && strobe.activeSelf != a) strobe.SetActive(a);
            if (beacon != null && beacon.activeSelf != b) beacon.SetActive(b);
            if (!close) return;

            // The controls in your hands.
            foreach (var y in new[] { "YokeL", "YokeR" })
                if (parts.TryGetValue(y, out var p)) { p.T.localRotation = Quaternion.AngleAxis(-Aileron * 48, Vector3.forward) * p.Rest; p.T.localPosition = p.At - Vector3.forward * (Elevator * 0.055f); }
            if (parts.TryGetValue("Throttle", out var th)) th.T.localPosition = th.At + Lean * new Vector3(0, 0, Mathf.Lerp(-0.075f, 0, Throttle));
            if (parts.TryGetValue("FlapLever", out var fl)) fl.T.localPosition = fl.At + Vector3.down * (FlapDegrees / 30 * 0.05f);
            // The gauges, with a little lag like real ones.
            float k = 1 - Mathf.Exp(-dt * 7);
            shownKnots = Mathf.Lerp(shownKnots, Knots, k); shownFeet = Mathf.Lerp(shownFeet, Feet, k); shownRpm = Mathf.Lerp(shownRpm, Rpm, k * 0.6f); shownOil = Mathf.Lerp(shownOil, Oil, k * 0.2f); shownFuel = Mathf.Lerp(shownFuel, Fuel, k * 0.2f);
            Point(0, Mathf.Clamp(shownKnots, 0, 164) * 2); Point(1, shownFeet / 100 * 36); Point(2, shownFeet / 1000 * 36);
            Point(3, -120 + shownRpm / 100 * 8); Point(4, 230 + 80 * shownFuel); Point(5, 130 - 80 * shownOil);
            Turn("Card", Lean * Vector3.forward, Heading);
            float sn = Mathf.Sin(Bank * Mathf.Deg2Rad), cs = Mathf.Cos(Bank * Mathf.Deg2Rad), mid = 0.5f + Mathf.Clamp(Pitch, -60, 60) / 180;
            for (int i = 0; i < 33; i++)
            {
                var q = i == 0 ? Vector2.zero : horizonAt[i];
                horizonUv[i] = new Vector2(0.5f + (q.x * cs + q.y * sn) * 0.45f, mid + (-q.x * sn + q.y * cs) * 27 / 180);
            }
            horizon.uv = horizonUv;
        }

        void Point(int i, float degrees) { if (needles[i] != null) needles[i].localRotation = Lean * Quaternion.Euler(0, 0, -degrees); }

        void OnDestroy() { Air?.Drop(); if (horizon != null) Destroy(horizon); if (screen != null) Destroy(screen); }
    }
}
