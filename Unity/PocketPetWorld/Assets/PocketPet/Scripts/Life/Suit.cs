using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PocketPet
{
    /// A suit, modeled in Blender (Tools/blender/suit). They all share the Saltfire's bones and moves; SuitKind says which is which.
    /// The Saltfire: bone white and charcoal plates over a black under-suit,
    /// copper joints, and a cell of melted salt on its back that shines brighter the hotter it
    /// gets. It flies on jets alone: in the boots, on the back and at the wrists. Every piece turns about its own joint. The origin is on the ground between the feet, face +z.
    public class Suit : MonoBehaviour
    {
        public enum Pose { Stand, Hover, Cruise, Fall, Slam }
        // What to show. Whoever wears it sets these.
        public Pose Now; public float Carry, Heat, Thrust, Pace, Lean, Side, Climb, /* how far the arms are held out to steer */ Open, Aim, Look, LookUp, Dark, Lance = 1; public bool Torch, Hold, Guard, Swim; public Vector3 TorchWay = Vector3.forward;
        /// 0 whole, 1 dented and scorched, 2 a shoulder plate gone, 3 the left jets dead, 4 nearly done for.
        public int Damage { get => damage; set { if (damage != value) { damage = value; Wear(value); } } }
        int damage;

        class Part { public Transform T; public Quaternion Rest; public Vector3 At, Is, Root; }
        readonly Dictionary<string, Part> parts = new Dictionary<string, Part>(); readonly List<Renderer> headLook = new List<Renderer>();
        Transform body; Material glow, hot; readonly List<LineRenderer> jets = new List<LineRenderer>(); readonly List<Transform> nozzles = new List<Transform>(); readonly List<float> jetSize = new List<float>(); readonly List<Burns> jetKind = new List<Burns>(); enum Burns { Wrist, Boot, Back, Burner }
        readonly TrailRenderer[] tips = new TrailRenderer[2]; float step, open, slamAt = -9, shownHeat = -1, tilt, roll; Light warm; LineRenderer halo; Material haloPaint; bool worn = true, inside; float punchAt = -9, clangAt = -9, fan, tube = 1, torch; readonly LineRenderer[] blade = new LineRenderer[2]; Light torchLight; readonly List<Renderer> all = new List<Renderer>();
        const float Hip = 0.98f; const int Layer = 2;       // left out of the pictures that measure what's under it

        public Vector3 HeadAt => parts.TryGetValue("Head", out var h) ? h.T.TransformPoint(0, 0.2f, 0.13f) : transform.position + Vector3.up * 1.8f * kind.Big;
        public Vector3 Rack(int side) => parts.TryGetValue(side < 0 ? "ShoulderL" : "ShoulderR", out var s) ? s.T.position + body.up * 0.16f * kind.Big + (kind.Heavy ? body.forward * 0.4f : Vector3.zero) : transform.position + Vector3.up * 1.6f;
        /// What the arms hold somebody against.
        public Transform Grip => parts.TryGetValue("Chest", out var c) ? c.T : transform;
        public Vector3 Middle => body != null ? body.position : transform.position + Vector3.up;

        public Vector3 FistAt => parts.TryGetValue("ForeArmR", out var a) ? a.T.TransformPoint(0.02f, -0.36f, 0) : Middle;
        public Vector3 ShieldAt => parts.TryGetValue("Fan0", out var f) ? f.T.position : Middle;
        public Vector3 LanceTop => parts.TryGetValue("Lance", out var l) ? l.T.TransformPoint(0, 0.7f, 0) : Middle + Vector3.up * 0.7f;
        /// Where it smokes from.
        public Vector3 Wound => parts.TryGetValue(damage >= 3 && Time.frameCount % 2 == 0 ? "ForeArmL" : "UpperArmR", out var w) ? w.T.position : Middle;

        static readonly Dictionary<string, Material> paints = new Dictionary<string, Material>();

        SuitKind kind; int number = 1;
        /// What's been sprayed on it: the plates, the dark parts and the metal, white meaning as it was made.
        public static readonly string[] Zones = { "Plate", "Trim", "Metal" };
        public static System.Func<int, string, Color> Sprayed;
        /// Every suit of a kind shares its paint, so this repaints them all.
        public static void Spray(int suit, string zone) { foreach (string w in new[] { "", "Worn" }) foreach (string x in new[] { "", Extra }) if (paints.TryGetValue(SuitKind.Of(suit).Id + x + zone + w, out var m) && m != null) Shapes.SetColor(m, Sprayed != null ? Sprayed(suit, zone) : Color.white); }

        Material Paint(string name)
        {
            return Paint(kind.Id, name, number);
        }
        /// The parts you bolt on have a sheet of their own, and take the paint of the suit they're on. On their stands they're as they were made.
        const string Extra = "Extra";
        static Material Paint(string id, string name, int number)
        {
            string key = id + name; if (paints.TryGetValue(key, out var m) && m != null) return m;
            Material Lit(Color c, float smooth, float metal) { var x = new Material(Shapes.Mat(c, smooth)); if (x.HasProperty("_Metallic")) x.SetFloat("_Metallic", metal); return x; }
            string sheet = "PocketPet/Suit/" + id; if (name.StartsWith(Extra)) { name = name.Substring(Extra.Length); sheet = "PocketPet/Suit/suitparts"; }
            bool old = name.EndsWith("Worn"); if (name == "Visor") m = Lit(Shapes.Hex("#050608"), 0.95f, 0.1f);
            else
            {
                m = name.StartsWith("Metal") ? Lit(Color.white, old ? 0.5f : 0.72f, 0.85f) : Lit(Color.white, old ? 0.34f : 0.56f, 0.08f); var tex = Resources.Load<Texture2D>(old ? sheet + "-worn" : sheet);
                // A suit with its bolts and seams pressed in has two sheets more: bumps, and where it's bare metal and how much it shines.
                var bumps = sheet.EndsWith("/suitparts") ? null : Resources.Load<Texture2D>(sheet + "-n"); var plated = bumps != null ? Resources.Load<Material>("PocketPet/Plated") : null;
                if (plated != null) { m = new Material(plated); m.SetTexture("_BumpMap", bumps); m.SetTexture("_MetallicGlossMap", Resources.Load<Texture2D>(sheet + "-m")); m.SetFloat("_Smoothness", old ? 0.74f : 1); }
                if (tex != null) { if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex); m.mainTexture = tex; }
                if (Sprayed != null && number > 0) Shapes.SetColor(m, Sprayed(number, old ? name.Substring(0, name.Length - 4) : name));
            }
            m.name = "Suit " + name; return paints[key] = m;
        }

        static readonly HashSet<string> seen = new HashSet<string>();
        public static bool Known(int which) => seen.Contains(SuitKind.Of(which).Id);
        /// Its sheets and shape read in the background, then each kind of paint drawn once as a speck before your eyes. The
        /// first time anything is drawn costs the most, so that's had before the suit itself is in sight.
        public static System.Collections.IEnumerator Ready(int which, Camera cam)
        {
            var kind = SuitKind.Of(which); if (!seen.Add(kind.Id)) yield break; string sheet = "PocketPet/Suit/" + kind.Id; var keep = new List<Object>(); var model = Catalog.Ask(kind.Model); if (model == null) yield break; while (!model.isDone) yield return null;
            foreach (string end in new[] { "", "-n", "-m" }) { var ask = Resources.LoadAsync<Texture2D>(sheet + end); while (!ask.isDone) yield return null; if (ask.asset != null) keep.Add(ask.asset); } yield return null;
            var prefab = model.asset as GameObject; if (prefab == null || cam == null) yield break; var done = new HashSet<string>(); GameObject speck = null; var glows = Shapes.Glow(Shapes.Hex("#FF8A2B"));
            foreach (var r in prefab.GetComponentsInChildren<MeshRenderer>(true))
            {
                var list = r.sharedMaterials; bool fresh = false; var f = r.GetComponent<MeshFilter>(); if (f == null || f.sharedMesh == null || r.name.StartsWith("Wing") || r.name.StartsWith("Blade")) continue;
                for (int i = 0; i < list.Length; i++) { if (list[i] == null) continue; string n = list[i].name.Split(' ')[0].Split('.')[0]; if (done.Add(n)) fresh = true; list[i] = n == "Glow" || n == "Hot" ? glows : Paint(kind.Id, n, which); } if (!fresh) continue;
                if (cam == null) break; speck = new GameObject("Speck") { layer = Layer }; speck.transform.SetParent(cam.transform, false); speck.transform.localPosition = new Vector3(0, 0, cam.nearClipPlane + 1); speck.transform.localScale = Vector3.one * 0.0004f; speck.AddComponent<MeshFilter>().sharedMesh = f.sharedMesh; speck.AddComponent<MeshRenderer>().sharedMaterials = list; yield return null; yield return null; Destroy(speck);
            }
        }

        public static Suit Build(Transform parent, Vector3 at, float yaw, int which = 1)
        {
            var go = new GameObject(SuitKind.Of(which).Name); go.transform.SetParent(parent, false); go.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
            var s = go.AddComponent<Suit>(); s.kind = SuitKind.Of(which); s.number = which; go.transform.localScale = Vector3.one * s.kind.Big; s.Make(); if (Fitted != null) s.Fit(Fitted(which)); return s;
        }

        static readonly string[,] Joints = { { "Chest", "Hips" }, { "ThighL", "Hips" }, { "ThighR", "Hips" }, { "Head", "Chest" }, { "UpperArmL", "Chest" }, { "UpperArmR", "Chest" }, { "ShoulderL", "Chest" }, { "ShoulderR", "Chest" }, { "ForeArmL", "UpperArmL" }, { "ForeArmR", "UpperArmR" }, { "ShinL", "ThighL" }, { "ShinR", "ThighR" }, { "FootL", "ShinL" }, { "FootR", "ShinR" }, { "Lance", "Chest" }, { "Fan0", "ForeArmL" }, { "Fan1", "ForeArmL" }, { "Fan2", "ForeArmL" }, { "Fan3", "ForeArmL" }, { "Fan4", "ForeArmL" } };

        void Make()
        {
            body = new GameObject("Body").transform; body.SetParent(transform, false); body.localPosition = Vector3.up * Hip;
            glow = new Material(Shapes.Glow(Shapes.Hex(kind.Cold ? "#7FC8FF" : "#FF8A2B"))); hot = new Material(Shapes.Glow(Shapes.Hex(kind.Cold ? "#CFEAFF" : "#FFC27A")));
            var prefab = Catalog.Find(kind.Model); if (prefab == null) { Debug.LogError("[PocketPet] The suit's model is missing."); return; }
            var go = Instantiate(prefab, transform, false); go.name = "Model"; foreach (var a in go.GetComponentsInChildren<Animator>(true)) Destroy(a);
            var found = new Dictionary<string, Transform>();
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.name.StartsWith("Wing") || r.name.StartsWith("Blade")) { r.gameObject.SetActive(false); Destroy(r.gameObject); continue; }      // drawn with wings once; none of them wears any
                var list = r.sharedMaterials; for (int i = 0; i < list.Length; i++) if (list[i] != null) { string n = list[i].name.Split(' ')[0].Split('.')[0]; list[i] = n == "Glow" ? glow : n == "Hot" ? hot : Paint(n); }
                r.sharedMaterials = list; r.gameObject.layer = Layer; found[r.name] = r.transform; all.Add(r); if (r.name == "Head") headLook.Add(r);
            }
            if (!found.ContainsKey("Hips")) { Debug.LogError("[PocketPet] The suit's model has no hips."); return; }
            // Each joint is a plain turning point with the shape hung under it, so every pose is a turn from standing straight.
            Transform Joint(string n, Transform on)
            {
                var j = new GameObject(n).transform; j.SetParent(on, false); j.position = found[n].position; j.rotation = transform.rotation; found[n].SetParent(j, true); found[n].name = n + " shape";
                parts[n] = new Part { T = j, At = j.localPosition, Root = transform.InverseTransformPoint(j.position) }; return j;
            }
            Joint("Hips", body);
            for (int i = 0; i < Joints.GetLength(0); i++) if (found.ContainsKey(Joints[i, 0])) Joint(Joints[i, 0], parts[Joints[i, 1]].T);
            foreach (string e in new[] { "L", "R" })
            {
                float s = e == "L" ? -1 : 1;
                bool slant = kind.Id == "daybreak"; foreach (int f in new[] { -1, 1 }) Jet(parts["ForeArm" + e].T, new Vector3(s * 0.025f, -0.25f, f * 0.055f), 0.5f, Burns.Wrist);
                Jet(parts["Shin" + e].T, new Vector3(0, -0.40f, -0.13f), 1, Burns.Boot); Jet(parts["Chest"].T, new Vector3(s * (slant ? 0.21f : 0.14f), 0.10f, slant ? -0.24f : -0.20f), 1.2f, Burns.Back);
                var tip = new GameObject("Vapor").AddComponent<TrailRenderer>(); tip.gameObject.layer = 1; tip.transform.SetParent(parts["ForeArm" + e].T, false); tip.transform.localPosition = new Vector3(s * 0.04f, -0.36f, 0);
                tip.time = 0.55f; tip.minVertexDistance = 0.6f; tip.widthMultiplier = 0.09f; tip.widthCurve = AnimationCurve.Linear(0, 1, 1, 0.3f); tip.sharedMaterial = Soft(); tip.shadowCastingMode = ShadowCastingMode.Off; tip.emitting = false;
                tip.startColor = new Color(0.9f, 0.95f, 1, 0.34f); tip.endColor = new Color(0.9f, 0.95f, 1, 0); tips[e == "L" ? 0 : 1] = tip;
            }
            // Two more, for the burners you can bolt on.
            foreach (string e in new[] { "L", "R" }) Jet(parts["Shin" + e].T, new Vector3((e == "L" ? -1 : 1) * 0.10f, -0.31f, -0.03f), 0.9f, Burns.Burner);
            for (int i = 0; i < 2; i++)
            {
                var l = blade[i] = new GameObject("Torch") { layer = 1 }.AddComponent<LineRenderer>(); l.transform.SetParent(transform, false); l.useWorldSpace = true; l.positionCount = 3; l.sharedMaterial = Soft(); l.shadowCastingMode = ShadowCastingMode.Off; l.enabled = false; l.widthCurve = new AnimationCurve(new Keyframe(0, 0.5f), new Keyframe(0.15f, 1), new Keyframe(0.8f, 0.8f), new Keyframe(1, 0.1f));
                var c = new Gradient(); var tint = i == 0 ? new Color(1, 0.5f, 0.14f) : new Color(1, 0.97f, 0.9f); c.SetKeys(new[] { new GradientColorKey(tint, 0), new GradientColorKey(tint, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 0.7f), new GradientAlphaKey(0, 1) }); l.colorGradient = c;
            }
            torchLight = new GameObject("Torch light").AddComponent<Light>(); torchLight.transform.SetParent(transform, false); torchLight.type = LightType.Point; torchLight.range = 8; torchLight.color = Shapes.Hex("#FFB066"); torchLight.shadows = LightShadows.None; torchLight.enabled = false;
            // The glow in the air round the cell: a short soft line, always turned to you.
            halo = new GameObject("Cell glow") { layer = 1 }.AddComponent<LineRenderer>(); halo.transform.SetParent(parts["Chest"].T, false); halo.useWorldSpace = false; halo.positionCount = 4; halo.sharedMaterial = Soft(); halo.shadowCastingMode = ShadowCastingMode.Off; for (int i = 0; i < 4; i++) halo.SetPosition(i, new Vector3(0, -0.02f + i * 0.17f, -0.27f)); halo.widthMultiplier = 0.62f; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.4f), new GradientAlphaKey(1, 0.6f), new GradientAlphaKey(0, 1) }); halo.colorGradient = g;
            haloPaint = new Material(Soft()); halo.sharedMaterial = haloPaint;
            warm = new GameObject("Cell light").AddComponent<Light>(); warm.transform.SetParent(body, false); warm.transform.localPosition = new Vector3(0, 0.3f, -0.8f); warm.type = LightType.Point; warm.range = 9; warm.color = Shapes.Hex(kind.Cold ? "#8FD0FF" : "#FF9A3C"); warm.shadows = LightShadows.None; warm.enabled = false;
        }

        // ---------- What you bolt onto it ----------

        /// Which of the parts a suit has on it.
        public static System.Func<int, List<string>> Fitted;
        readonly Dictionary<string, List<MeshRenderer>> extras = new Dictionary<string, List<MeshRenderer>>();
        public bool Has(string part) => extras.ContainsKey(part);

        /// The shapes of one part, loose, standing where they'd be on a suit with its feet at zero.
        static List<MeshRenderer> Shapes_(SuitPart p, Transform on, System.Func<string, Material> paint)
        {
            var got = new List<MeshRenderer>(); var prefab = Catalog.Find("bl-suitparts"); if (prefab == null) { Debug.LogError("[PocketPet] The suit's parts are missing."); return got; }
            var go = Instantiate(prefab, on, false); go.transform.localPosition = Vector3.zero; go.transform.localRotation = Quaternion.identity; foreach (var a in go.GetComponentsInChildren<Animator>(true)) Destroy(a);
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!System.Array.Exists(p.Shapes, s => s.StartsWith(r.name + ">"))) { r.gameObject.SetActive(false); continue; }
                var list = r.sharedMaterials; for (int i = 0; i < list.Length; i++) if (list[i] != null) list[i] = paint(list[i].name.Split(' ')[0].Split('.')[0]); r.sharedMaterials = list; r.gameObject.layer = Layer; got.Add(r); r.transform.SetParent(on, true);
            }
            go.SetActive(false); Destroy(go); return got;
        }

        /// Bolt on what it should have, and take off what it shouldn't.
        public void Fit(List<string> want)
        {
            foreach (var id in new List<string>(extras.Keys)) if (!want.Contains(id)) { foreach (var r in extras[id]) if (r != null) { all.Remove(r); r.gameObject.SetActive(false); Destroy(r.gameObject); } extras.Remove(id); }
            foreach (var id in want)
            {
                var p = SuitPart.Of(id); if (p == null || extras.ContainsKey(id) || parts.Count == 0) continue; var stand = new GameObject("Fitting").transform; stand.SetParent(transform, false);
                var got = Shapes_(p, stand, n => n == "Glow" ? glow : n == "Hot" ? hot : Paint(Extra + n));
                foreach (var r in got)
                {
                    // Where it belongs beside its joint, whatever pose the suit is in now. It moves with the plate it's bolted to.
                    string on = System.Array.Find(p.Shapes, s => s.StartsWith(r.name + ">")).Substring(r.name.Length + 1); var j = parts[on]; var at = r.transform.localPosition - j.Root; var turn = r.transform.localRotation; var size = r.transform.localScale;
                    r.transform.SetParent(j.T, false); r.transform.localPosition = at; r.transform.localRotation = turn; r.transform.localScale = size; var shape = j.T.Find(on + " shape"); if (shape != null) r.transform.SetParent(shape, true); r.name = "Extra " + r.name; all.Add(r);
                }
                Destroy(stand.gameObject); extras[id] = got;
            }
            int was = damage; if (was > 0) Wear(was);
        }

        /// One part on its own, on its stand in the lab.
        public static Transform Loose(SuitPart p, Transform on, Material lit)
        {
            var t = new GameObject(p.Name).transform; t.SetParent(on, false); t.localPosition = p.Lift; Shapes_(p, t, n => n == "Glow" || n == "Hot" ? lit : Paint("stand", Extra + n, 0)); return t;
        }

        /// A single piece of a suit by itself, the way it's made: its joint at zero, and hanging down from there.
        public static Transform Piece(int which, string part, Transform on, Material lit)
        {
            var kind = SuitKind.Of(which); var prefab = Catalog.Find(kind.Model); if (prefab == null) return null; var t = new GameObject(part).transform; t.SetParent(on, false); var go = Instantiate(prefab); go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); MeshRenderer got = null; foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true)) if (r.name == part) got = r;
            if (got != null) { var list = got.sharedMaterials; for (int i = 0; i < list.Length; i++) if (list[i] != null) { string n = list[i].name.Split(' ')[0].Split('.')[0]; list[i] = n == "Glow" || n == "Hot" ? lit : Paint(kind.Id, n, which); } got.sharedMaterials = list; var turn = got.transform.rotation; var size = got.transform.lossyScale; got.transform.SetParent(t, false); got.transform.localPosition = Vector3.zero; got.transform.localRotation = turn; got.transform.localScale = size; } Destroy(go); return t;
        }

        static Material soft, haze;
        /// Light that's thick in the middle and gone at the edges: jets, vapor and the Splinters' tails.
        public static Material Soft(bool adds = true)
        {
            if (adds ? soft != null : haze != null) return adds ? soft : haze;
            const int S = 32; var tex = new Texture2D(4, S, TextureFormat.RGBA32, true) { name = "Soft line", wrapMode = TextureWrapMode.Clamp }; var px = new Color[4 * S];
            for (int y = 0; y < S; y++) for (int x = 0; x < 4; x++) { float v = (y + 0.5f) / S * 2 - 1; px[y * 4 + x] = new Color(1, 1, 1, Mathf.Exp(-v * v * 5) * Mathf.InverseLerp(1, 0.8f, Mathf.Abs(v))); }
            tex.SetPixels(px); tex.Apply(true, true);
            var m = new Material(Resources.Load<Material>("PocketPet/Particle")) { name = "Soft line", mainTexture = tex }; if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)(adds ? BlendMode.One : BlendMode.OneMinusSrcAlpha)); m.SetFloat("_ZWrite", 0); if (adds) soft = m; else haze = m; return m;
        }

        void Jet(Transform on, Vector3 at, float size, Burns what)
        {
            var g = new GameObject("Jet") { layer = 1 }; g.transform.SetParent(on, false); g.transform.localPosition = at; var l = g.AddComponent<LineRenderer>();
            l.useWorldSpace = false; l.positionCount = 3; l.sharedMaterial = Soft(); l.shadowCastingMode = ShadowCastingMode.Off; l.receiveShadows = false; l.numCapVertices = 2; l.enabled = false;
            l.widthCurve = new AnimationCurve(new Keyframe(0, 0.75f), new Keyframe(0.25f, 1), new Keyframe(1, 0.35f));
            var c = new Gradient(); c.SetKeys(new[] { new GradientColorKey(kind.Cold ? new Color(0.94f, 0.98f, 1) : new Color(1, 0.95f, 0.82f), 0), new GradientColorKey(kind.Cold ? new Color(0.45f, 0.78f, 1) : new Color(1, 0.62f, 0.2f), 0.35f), new GradientColorKey(kind.Cold ? new Color(0.12f, 0.38f, 1) : new Color(1, 0.3f, 0.06f), 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0.75f, 0.4f), new GradientAlphaKey(0, 1) }); l.colorGradient = c;
            jets.Add(l); nozzles.Add(g.transform); jetSize.Add(size); jetKind.Add(what);
        }

        /// One piece of it, for the arms in the lab to hold: a plate. The shield and the lance come with what they're fixed to.
        public Transform Piece(string name, List<Renderer> shapes)
        {
            if (!parts.TryGetValue(name, out var p)) return null; var t = p.T.Find(name + " shape");
            if (t != null) shapes.AddRange(t.GetComponentsInChildren<MeshRenderer>(true));
            foreach (var (part, on) in new[] { ("Lance", "Chest"), ("Fan0", "ForeArmL"), ("Fan1", "ForeArmL"), ("Fan2", "ForeArmL"), ("Fan3", "ForeArmL"), ("Fan4", "ForeArmL") }) if (on == name && parts.TryGetValue(part, out var q)) shapes.AddRange(q.T.GetComponentsInChildren<MeshRenderer>(true));
            return t;
        }

        /// Nobody sees their own head from inside it.
        public void Inside(bool on) { inside = on; foreach (var r in headLook) r.shadowCastingMode = on ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On; }
        public void Slam() => slamAt = Time.time;
        /// The right fist goes out and comes back. In the shield: it takes a hit.
        public void Punch() => punchAt = Time.time;
        public void Clang() => clangAt = Time.time;

        static readonly string[] Coats = { "Paint", "Plate", "Trim", "Metal" }, ExtraCoats = { "Paint", "Plate", "Trim", "Metal", Extra + "Paint", Extra + "Plate", Extra + "Trim", Extra + "Metal" };
        /// What's broken shows: scorched plates, then pieces missing.
        void Wear(int stage)
        {
            foreach (var r in all)
            {
                if (r == null) continue; var list = r.sharedMaterials; bool changed = false;
                for (int i = 0; i < list.Length; i++) foreach (string n in extras.Count > 0 ? ExtraCoats : Coats) { var fresh = Paint(n); var old = Paint(n + "Worn"); if (stage > 0 && list[i] == fresh) { list[i] = old; changed = true; } else if (stage == 0 && list[i] == old) { list[i] = fresh; changed = true; } }
                if (changed) r.sharedMaterials = list;
            }
            void Gone(string part, int from) { if (parts.TryGetValue(part, out var p)) foreach (var r in p.T.GetComponentsInChildren<MeshRenderer>(true)) if (r.transform.parent == p.T || r.name == part + " shape" || r.transform.parent.name == part + " shape") r.enabled = stage < from; }
            Gone("ShoulderR", 2); Gone("ShoulderL", 4);
        }

        public void CutTrails() { foreach (var t in tips) if (t != null) t.Clear(); }

        /// Turn a joint toward this pose, from standing straight. e: -1 is the left.
        void To(string n, float x, float y, float z, float k) { if (!parts.TryGetValue(n, out var p)) return; p.Is = Vector3.Lerp(p.Is, new Vector3(x, y, z), k); p.T.localRotation = Quaternion.Euler(p.Is); }

        public void Tick(float dt)
        {
            if (parts.Count == 0 || dt <= 0) return;
            float k = 1 - Mathf.Exp(-dt * 9), t = Time.time, slam = Mathf.Clamp01(1 - (t - slamAt) / 1.1f); slam = Mathf.SmoothStep(0, 1, Mathf.Min(1, slam * 1.6f)); if (Time.time - slamAt < 0.3f) k = 1 - Mathf.Exp(-dt * 30);
            step += Pace * dt * 2.1f / kind.Big; float run = Mathf.InverseLerp(2.5f, 7, Pace), go = Mathf.Clamp01(Pace / 1.6f), wave = Mathf.Sin(t * 1.6f);
            bool air = Now == Pose.Hover || Now == Pose.Fall, flat = Now == Pose.Cruise; float drop = 0;
            float lean = flat ? 80 - Climb : air ? Lean : Lean * 0.4f + run * go * 13 + slam * 28; tilt = Mathf.LerpAngle(tilt, lean, 1 - Mathf.Exp(-dt * (flat ? 5 : 7))); roll = Mathf.Lerp(roll, Side, 1 - Mathf.Exp(-dt * 7));
            float hit = t - punchAt, punch = hit < 0.42f ? Mathf.Clamp01(hit / 0.07f) * Mathf.Clamp01((0.42f - hit) / 0.2f) : 0; if (hit < 0.42f) k = 1 - Mathf.Exp(-dt * 34); float clang = Mathf.Clamp01(1 - (t - clangAt) / 0.25f);
            fan = Mathf.MoveTowards(fan, Guard && !flat ? 1 : 0, dt * 7); tube = Mathf.MoveTowards(tube, Lance, dt * (Lance > tube ? 1.6f : 20)); torch = Mathf.MoveTowards(torch, Torch ? 1 : 0, dt * 9);
            foreach (int s in new[] { -1, 1 })
            {
                string e = s < 0 ? "L" : "R"; float foreTurn = 0, ph = step + (s < 0 ? 0 : Mathf.PI), sw = Mathf.Sin(ph), up = Mathf.Max(0, Mathf.Cos(ph));
                float thigh, shin, foot, arm, out_, fore, turn = 0;
                if (Swim)
                {
                    // Under water: a slow kick from the hips, arms back along the body when it's fast, treading when it isn't.
                    float beat = Mathf.Sin(t * (flat ? 7.5f : 2.6f) + (s < 0 ? 0 : Mathf.PI)); if (flat) { thigh = 2 + beat * 13; shin = 9 + 10 * Mathf.Sin(t * 7.5f + (s < 0 ? 0 : Mathf.PI) - 1.1f); foot = 58; arm = 12; out_ = 14; fore = -10; } else { thigh = -16 + beat * 16; shin = 26 - beat * 12; foot = 40; arm = -8 + wave * 5; out_ = 38 + Mathf.Sin(t * 2.1f + s) * 9; fore = -36; }
                }
                else if (flat) { thigh = 3 + s * roll * 0.03f; shin = 5 + 2 * Mathf.Sin(t * 5 + s); foot = 52; arm = 11; out_ = Mathf.Lerp(11, 20, open) + Mathf.Clamp(s * roll, 0, 60) * 0.5f; fore = -6; }      // arms back along the body, and the outer one swings out to turn it
                else if (air) { bool fall = Now == Pose.Fall; thigh = (s < 0 ? -24 : -7) + wave * 2 + (fall ? -14 : 0); shin = (s < 0 ? 42 : 20) + wave * 3 + (fall ? 26 : 0); foot = 34; float brake = fall ? 0 : Mathf.Clamp01(-Lean / 18); arm = 12 + wave * 2 - (fall ? 38 : 0) - brake * 46; out_ = (fall ? 66 : 34) + wave * 2 + s * roll * 0.5f; fore = fall ? -46 : -12 - brake * 14; }      // held up on its hands, and they go out in front to stop
                else { thigh = -sw * Mathf.Lerp(24, 42, run) * go - 1; shin = up * Mathf.Lerp(38, 82, run) * go + 3; foot = (-thigh - shin) * 0.55f * go; arm = sw * Mathf.Lerp(20, 46, run) * go; out_ = 9 + wave * 0.6f; fore = -Mathf.Lerp(12, 78, run * go) - 2; }
                // Down on one knee and a fist, the other arm thrown out behind.
                if (slam > 0) { float q = slam; thigh = Mathf.Lerp(thigh, s < 0 ? -128 : -28, q); shin = Mathf.Lerp(shin, s < 0 ? 100 : 88, q); foot = Mathf.Lerp(foot, s < 0 ? 0 : 78, q); arm = Mathf.Lerp(arm, s < 0 ? 40 : -50, q); out_ = Mathf.Lerp(out_, s < 0 ? 44 : 8, q); fore = Mathf.Lerp(fore, s < 0 ? -18 : -4, q); }
                if (Aim > 0 && !flat) { arm = Mathf.Lerp(arm, 26, Aim); out_ = Mathf.Lerp(out_, 34, Aim); fore = Mathf.Lerp(fore, -34, Aim); }
                if (Carry > 0) { arm = Mathf.Lerp(arm, -36, Carry); out_ = Mathf.Lerp(out_, 5, Carry); fore = Mathf.Lerp(fore, -58, Carry); turn = -s * 14 * Carry; }
                if (Hold && !flat) { arm = -166; out_ = 16; fore = -10; }
                else if (s < 0 && fan > 0.05f) { arm = (inside ? -54 : -52) + clang * 16; turn = inside ? -8 : 26; out_ = inside ? 8 : 6; fore = inside ? -34 : -24; foreTurn = inside ? 12 : 30; }
                else if (s > 0 && torch > 0) { arm = inside ? -76 : -34; out_ = inside ? 12 : 26; fore = inside ? -26 : -48; }
                if (s > 0 && punch > 0) { arm = Mathf.Lerp(arm, inside ? -103 : -84, punch); turn = 8 * punch; out_ = Mathf.Lerp(out_, -4, punch); fore = Mathf.Lerp(fore, -6, punch); }
                To("Thigh" + e, thigh, 0, s * (flat ? 2.5f : 3), k); To("Shin" + e, shin, 0, 0, k); To("Foot" + e, foot, 0, 0, k); To("UpperArm" + e, arm, turn, s * out_, k); To("ForeArm" + e, fore, foreTurn, 0, k); To("Shoulder" + e, arm * 0.25f - Aim * 14, 0, s * (out_ * 0.32f + Aim * 9), k);
            }
            if (!flat && !air) drop = Mathf.Abs(Mathf.Sin(step)) * 0.035f * go + run * go * 0.03f;
            float chest = flat ? -7 : air ? 4 : 1 + slam * 22; To("Chest", chest + punch * 5, (Now == Pose.Stand ? Mathf.Sin(step) * -7 * go : 0) - punch * 24 - torch * (inside ? 3 : 12) + fan * (inside ? 2 : 6), 0, k);
            To("Head", flat ? -Mathf.Clamp(58 + LookUp * 0.3f, 20, 72) : Mathf.Clamp(LookUp, -35, 35) - tilt * 0.6f - slam * 14, Mathf.Clamp(Look, -60, 60), 0, k);
            body.localPosition = Vector3.up * (Hip - drop - slam * 0.50f + (air ? wave * 0.03f : 0)); body.localRotation = Quaternion.AngleAxis(-roll, Vector3.forward) * Quaternion.Euler(tilt, 0, 0);

            open = Mathf.MoveTowards(open, Open, dt * (Open > open ? 4.2f : 2.2f));
            bool fast = flat && !Swim && Pace > 38; foreach (var v in tips) if (v != null && v.emitting != fast) v.emitting = fast;

            // The shield opens like a hand of cards, the Lance slides up out of the back, and the Torch burns.
            for (int i = 0; i < 5; i++) if (parts.TryGetValue("Fan" + i, out var b)) { float q = fan * fan * (3 - 2 * fan); b.T.localRotation = Quaternion.Euler((1 - q) * 72 * i, 0, 0); b.T.localScale = Vector3.one * Mathf.Lerp(0.42f, 1, q); }
            if (parts.TryGetValue("Lance", out var lan)) { bool there = tube > 0.03f; if (lan.T.gameObject.activeSelf != there) lan.T.gameObject.SetActive(there); if (there) lan.T.localPosition = lan.At + Vector3.down * (1 - tube) * 0.5f; }
            bool burning = torch > 0.02f && worn; foreach (var l in blade) if (l != null && l.enabled != burning) l.enabled = burning; if (torchLight != null) torchLight.enabled = burning;
            if (burning)
            {
                var from = FistAt; float len = 2.3f * torch * (0.94f + 0.06f * Mathf.Sin(t * 83)); for (int i = 0; i < 2; i++) { blade[i].widthMultiplier = (i == 0 ? 0.34f : 0.11f) * (0.9f + 0.1f * Mathf.Sin(t * 71 + i)); blade[i].SetPosition(0, from); blade[i].SetPosition(1, from + TorchWay * len * 0.5f); blade[i].SetPosition(2, from + TorchWay * len * (i == 0 ? 1.06f : 1)); }
                torchLight.transform.position = from + TorchWay * 1.2f; torchLight.intensity = 3 + Mathf.Sin(t * 57);
            }

            // Fire, and the glow of the cell.
            for (int i = 0; i < jets.Count; i++)
            {
                var l = jets[i]; var what = jetKind[i]; bool more = what == Burns.Burner, arm = what == Burns.Wrist, left = i < 4; float p = Thrust * (arm && flat ? 0.6f : 1); bool on = p > 0.03f && worn && !Swim && (!more || Has("burners")) && !(damage >= 3 && left && (arm || what == Burns.Back) && Mathf.Sin(t * 23 + i) < 0.4f); if (l.enabled != on) l.enabled = on; if (!on) continue;
                float flick = 0.88f + 0.12f * Mathf.Sin(t * 61 + i * 2.1f) + 0.06f * Mathf.Sin(t * 97 + i), z = jetSize[i]; var dir = what == Burns.Back ? new Vector3(0, -1, -0.12f) : Vector3.down;
                l.widthMultiplier = 0.15f * z * kind.Big * (0.6f + 0.4f * p); float len = (0.25f + p * (flat ? 1.7f : 0.95f)) * z * flick; l.SetPosition(0, Vector3.zero); l.SetPosition(1, dir * len * 0.3f); l.SetPosition(2, dir * len);
            }
            float heat = Mathf.Round((Heat + (Heat > 0.8f ? 0.08f * Mathf.Sin(t * 14) : 0)) * 40) / 40; if (!worn) heat = 0.02f;
            if (kind.Cold && heat != shownHeat)
            {
                shownHeat = heat; if (halo != null) { halo.enabled = worn; Shapes.SetColor(haloPaint, new Color(0.5f, 0.8f, 1, Mathf.Lerp(0.3f, 0.95f, heat))); } Shapes.SetColor(glow, Color.Lerp(Shapes.Hex("#3E7FC0"), Shapes.Hex("#D8EEFF"), heat) * Mathf.Lerp(1, 3.4f, heat)); Shapes.SetColor(hot, Color.Lerp(Shapes.Hex("#8CC8F0"), Color.white, heat) * Mathf.Lerp(1.4f, 4, Mathf.Max(heat, Thrust)));
            }
            else if (heat != shownHeat)
            {
                shownHeat = heat; if (halo != null) { halo.enabled = worn; Shapes.SetColor(haloPaint, new Color(1, Mathf.Lerp(0.5f, 0.72f, heat), Mathf.Lerp(0.14f, 0.42f, heat), Mathf.Lerp(0.22f, 0.95f, heat))); } var c = Color.Lerp(Shapes.Hex("#C8560F"), Shapes.Hex("#FFD9A6"), Mathf.Clamp01(heat * 1.1f)); Shapes.SetColor(glow, c * Mathf.Lerp(0.9f, 3.4f, heat)); Shapes.SetColor(hot, Color.Lerp(Shapes.Hex("#FF9A3C"), Color.white, heat) * Mathf.Lerp(1.4f, 4, Mathf.Max(heat, Thrust)));
            }
            bool lit = worn && Dark > 0.25f; if (warm.enabled != lit) warm.enabled = lit; if (lit) warm.intensity = (1.2f + Thrust * 2.5f + Heat * 2) * Dark;
        }

        /// Standing empty, waiting for you: one pose, no fire, only a faint warmth in the seams.
        public void Rest()
        {
            worn = false; Torch = Hold = Guard = false; punchAt = clangAt = -9; Lance = 1; Now = Pose.Stand; Carry = Pace = Lean = Side = Climb = Open = Aim = Look = LookUp = Thrust = 0; slamAt = -9; for (int i = 0; i < 30; i++) Tick(0.1f); foreach (var t in tips) if (t != null) t.emitting = false;
            enabled = false;
        }
        public void Wear() { worn = true; enabled = true; }
        void OnDestroy() { Destroy(glow); Destroy(hot); Destroy(haloPaint); }
    }
}
