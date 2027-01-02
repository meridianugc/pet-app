using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PocketPet
{
    /// The Mule, modeled in Blender (Tools/blender/suit/mule.py): four hundred pounds of plate cut from dead tanks, a digger's claw
    /// for a right hand and a cutting torch for a left, and two tanks of melted salt on its back. It stands in the workshop while
    /// it's built, a piece at a time, and it's what you walk in afterwards. Nine of its plates come off in a fight and stay where
    /// they fall. The origin is on the ground between the feet, face +z.
    public class MuleSuit : MonoBehaviour
    {
        // What to show. Whoever wears it sets these. Slump: 0 up, 1 on its knees with nothing left.
        public float Pace, Turn, Look, LookUp, Heat, Slump; public bool Torch, Stuck; public Vector3 TorchWay = Vector3.forward;
        /// Counts up each time a foot comes down.
        public int Steps { get; private set; }

        class Part { public Transform T; public Vector3 Is; public GameObject Shape; }
        readonly Dictionary<string, Part> parts = new Dictionary<string, Part>(); readonly List<GameObject> dropped = new List<GameObject>(); Transform body; Material paint, metal, glow; readonly LineRenderer[] blade = new LineRenderer[2]; LineRenderer halo; Material haloPaint;
        float step, lean, sway, punchAt = -9, knockAt = -9, torch, shownHeat = -1; bool inside; Renderer[] skin; const float Hip = 1.02f;

        /// The order the plates come off in.
        public static readonly string[] Plates = { "PlateShinL", "PlateShoulderR", "PlateForeR", "PlateThighL", "PlateShoulderL", "PlateShinR", "PlateForeL", "PlateThighR", "PlateChest" };
        /// What each piece you carry to the stand is made of.
        static readonly Dictionary<string, string[]> Pieces = new Dictionary<string, string[]> { ["Legs"] = new[] { "ThighL", "ThighR", "ShinL", "ShinR", "FootL", "FootR", "PlateThighL", "PlateThighR", "PlateShinL", "PlateShinR" }, ["Chest"] = new[] { "Chest", "PlateChest" }, ["ArmL"] = new[] { "UpperL", "ForeL", "PlateShoulderL", "PlateForeL" }, ["ArmR"] = new[] { "UpperR", "ForeR", "PlateShoulderR", "PlateForeR" }, ["Head"] = new[] { "Head" }, ["Lamp"] = new[] { "Lamp" }, ["Back"] = new[] { "Back" } };
        static readonly string[,] Joints = { { "Chest", "" }, { "ThighL", "" }, { "ThighR", "" }, { "PlateChest", "Chest" }, { "Head", "Chest" }, { "UpperL", "Chest" }, { "UpperR", "Chest" }, { "Back", "Chest" }, { "Lamp", "Chest" }, { "ForeL", "UpperL" }, { "ForeR", "UpperR" }, { "PlateShoulderL", "UpperL" }, { "PlateShoulderR", "UpperR" }, { "PlateForeL", "ForeL" }, { "PlateForeR", "ForeR" }, { "ShinL", "ThighL" }, { "ShinR", "ThighR" }, { "PlateThighL", "ThighL" }, { "PlateThighR", "ThighR" }, { "PlateShinL", "ShinL" }, { "PlateShinR", "ShinR" }, { "FootL", "ShinL" }, { "FootR", "ShinR" } };

        public int Count => parts.Count; public static IEnumerable<string> PieceNames => Pieces.Keys;
        public Vector3 EyeAt => parts.TryGetValue("Head", out var h) ? h.T.TransformPoint(0, 0.17f, 0.12f) : transform.position + Vector3.up * 1.85f;
        public Vector3 ChestAt => body != null ? body.position + body.up * 0.4f : transform.position + Vector3.up * 1.4f;
        public Vector3 TipAt => parts.TryGetValue("ForeL", out var a) ? a.T.TransformPoint(-0.02f, -0.46f, 0.14f) : ChestAt;
        public Vector3 LampAt => parts.TryGetValue("Lamp", out var l) ? l.T.TransformPoint(0, 0.17f, 0.16f) : EyeAt; public bool LampOn => parts.TryGetValue("Lamp", out var l) && l.Shape.activeSelf;
        public Vector3 BackAt => parts.TryGetValue("Back", out var b) ? b.T.TransformPoint(0, 0.5f, -0.42f) : ChestAt;

        public static MuleSuit Build(Transform parent, Vector3 at, float yaw)
        {
            var go = new GameObject("The Mule"); go.transform.SetParent(parent, false); go.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); var m = go.AddComponent<MuleSuit>(); m.Make(); return m;
        }

        void Make()
        {
            body = new GameObject("Body").transform; body.SetParent(transform, false); body.localPosition = Vector3.up * Hip; var prefab = Catalog.Find("bl-mule"); if (prefab == null) { Debug.LogError("[PocketPet] The Mule's model is missing."); return; }
            var go = Instantiate(prefab, transform, false); go.name = "Model"; foreach (var a in go.GetComponentsInChildren<Animator>(true)) Destroy(a);
            var tex = Resources.Load<Texture2D>("PocketPet/Suit/mule"); Material Lit(float smooth, float metal_) { var m = new Material(Shapes.Mat(Color.white, smooth)); if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal_); if (tex != null) { if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex); m.mainTexture = tex; } return m; }
            paint = Lit(0.35f, 0.1f); metal = Lit(0.55f, 0.7f); glow = new Material(Shapes.Glow(Color.black)); var found = new Dictionary<string, Transform>();
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true)) { var list = r.sharedMaterials; for (int i = 0; i < list.Length; i++) { string n = list[i] == null ? "Paint" : list[i].name.Split(' ')[0].Split('.')[0]; list[i] = n == "Metal" ? metal : n == "Glow" || n == "Hot" ? glow : paint; } r.sharedMaterials = list; found[r.name] = r.transform; }
            // Each joint is a plain turning point with the shape hung under it, so every pose is a turn from how it stands.
            for (int i = 0; i < Joints.GetLength(0); i++)
            {
                string n = Joints[i, 0], on = Joints[i, 1]; if (!found.TryGetValue(n, out var shape)) { Debug.LogError("[PocketPet] The Mule has no " + n + "."); continue; }
                var j = new GameObject(n).transform; j.SetParent(on == "" ? body : parts[on].T, false); j.position = shape.position; j.rotation = transform.rotation; shape.SetParent(j, true); shape.name = n + " shape"; parts[n] = new Part { T = j, Shape = shape.gameObject };
            }
            DentSpots();
            for (int i = 0; i < 2; i++)
            {
                var l = blade[i] = new GameObject("Torch") { layer = 1 }.AddComponent<LineRenderer>(); l.transform.SetParent(transform, false); l.useWorldSpace = true; l.positionCount = 3; l.sharedMaterial = Suit.Soft(); l.shadowCastingMode = ShadowCastingMode.Off; l.enabled = false; l.widthCurve = new AnimationCurve(new Keyframe(0, 0.3f), new Keyframe(0.2f, 1), new Keyframe(0.7f, 0.9f), new Keyframe(1, 0.2f));
                var c = new Gradient(); var tint = i == 0 ? new Color(1, 0.42f, 0.10f) : new Color(1, 0.94f, 0.82f); c.SetKeys(new[] { new GradientColorKey(tint, 0), new GradientColorKey(tint, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0.9f, 0.6f), new GradientAlphaKey(0, 1) }); l.colorGradient = c;
            }
            // The glow in the air round the salt tanks.
            halo = new GameObject("Tank glow") { layer = 1 }.AddComponent<LineRenderer>(); halo.transform.SetParent(parts["Chest"].T, false); halo.useWorldSpace = false; halo.positionCount = 4; halo.shadowCastingMode = ShadowCastingMode.Off; for (int i = 0; i < 4; i++) halo.SetPosition(i, new Vector3(0, 0.1f + i * 0.27f, -0.52f)); halo.widthMultiplier = 0.9f;
            var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.4f), new GradientAlphaKey(1, 0.6f), new GradientAlphaKey(0, 1) }); halo.colorGradient = g; haloPaint = new Material(Suit.Soft()); halo.sharedMaterial = haloPaint; halo.enabled = false;
        }

        void OnDestroy() { foreach (var m in new[] { paint, metal, glow, haloPaint }) if (m != null) Destroy(m); }

        // ---------- What's on it ----------

        public Renderer[] Skin => skin ??= System.Array.FindAll(GetComponentsInChildren<Renderer>(true), r => r is MeshRenderer);
        public void ShowPiece(string piece, bool on) { foreach (string n in Pieces[piece]) if (parts.TryGetValue(n, out var p)) p.Shape.SetActive(on); }
        public bool Shows(string piece) => parts.TryGetValue(Pieces[piece][0], out var p) && p.Shape.activeSelf;
        public bool Has(string part) => parts.TryGetValue(part, out var p) && p.Shape.activeSelf;
        public Vector3 MiddleOf(string piece) { var b = new Bounds(); bool first = true; foreach (string n in Pieces[piece]) if (parts.TryGetValue(n, out var p)) { var r = p.Shape.GetComponent<Renderer>().bounds; if (first) b = r; else b.Encapsulate(r); first = false; } return b.center; }
        /// Whatever got the best steel is a size bigger.
        public void Grow(string part, Vector3 by) { if (parts.TryGetValue(part, out var p)) p.Shape.transform.parent.localScale = by; }

        /// A piece comes off and falls: over the floor given, thrown the way it was hit. Gone already: nothing happens.
        public bool Drop(string part, float floor, Vector3 way, Transform on, bool quiet = false)
        {
            if (!parts.TryGetValue(part, out var p) || !p.Shape.activeSelf) return false; p.Shape.SetActive(false); if (quiet) return true;
            var copy = Instantiate(p.Shape, p.Shape.transform.position, p.Shape.transform.rotation, on); copy.name = "Loose " + part; copy.transform.localScale = p.Shape.transform.lossyScale; copy.SetActive(true); var r = copy.GetComponent<MeshRenderer>(); var list = r.sharedMaterials; for (int i = 0; i < list.Length; i++) if (list[i] == glow) list[i] = metal; r.sharedMaterials = list; foreach (Transform c in copy.transform) Destroy(c.gameObject);
            copy.AddComponent<LoosePlate>().Go(floor, way * 1.6f + new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(1.2f, 2.2f), Random.Range(-0.6f, 0.6f))); dropped.Add(copy); return true;
        }
        /// Back to how it was with this many plates gone (they aren't on the floor any more either).
        public void Whole(int gone) { foreach (var d in dropped) if (d != null) Destroy(d); dropped.Clear(); for (int i = 0; i < Plates.Length; i++) if (parts.TryGetValue(Plates[i], out var p)) p.Shape.SetActive(i >= gone); }

        /// Nobody sees their own head from inside it.
        public void Inside(bool on) { inside = on; if (parts.TryGetValue("Head", out var h)) h.Shape.GetComponent<Renderer>().shadowCastingMode = on ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On; if (parts.TryGetValue("Lamp", out h)) h.Shape.GetComponent<Renderer>().shadowCastingMode = on ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On; }
        // Where a bullet can leave its mark on each piece (Tools/blender/suit/mule_dents.py), in its own meters while it stands up straight.
        readonly List<(Part on, Vector3 at, Vector3 n)> dents = new List<(Part, Vector3, Vector3)>();
        void DentSpots()
        {
            var t = Resources.Load<TextAsset>("PocketPet/Suit/mule_dents"); if (t == null) { Debug.LogError("[PocketPet] The Mule's dents are missing."); return; } var inv = System.Globalization.CultureInfo.InvariantCulture; float F(string s) => float.Parse(s, inv);
            foreach (string row in t.text.Split('\n')) { var w = row.Trim().Split(' '); if (w.Length == 7 && parts.TryGetValue(w[0], out var p)) dents.Add((p, p.T.InverseTransformPoint(transform.TransformPoint(F(w[1]), F(w[2]), F(w[3]))), p.T.InverseTransformDirection(transform.TransformDirection(F(w[4]), F(w[5]), F(w[6]))))); } Resources.UnloadAsset(t);
        }
        /// A mark on the plate nearest to where it was hit, on the side it came from.
        public void Dent(Vector3 at, Vector3 way)
        {
            float best = 0.5f; int which = -1; for (int k = 0; k < 120 && k < dents.Count; k++) { int i = Random.Range(0, dents.Count); var d = dents[i]; if (!d.on.Shape.activeInHierarchy || Vector3.Dot(d.on.T.TransformDirection(d.n), way) > -0.25f) continue; float far = (d.on.T.TransformPoint(d.at) - at).magnitude; if (far < best) { best = far; which = i; } }
            if (which >= 0) Bullets.MarkOn(dents[which].on.Shape.transform, dents[which].on.T, dents[which].at, dents[which].n, Random.Range(0.055f, 0.085f));
        }
        public void Punch() => punchAt = Time.time;
        public void Knock() => knockAt = Time.time;
        public bool Punching => Time.time - punchAt < 0.62f;
        /// How long after the start of a punch the claw is all the way out.
        public const float Lands = 0.24f;

        // ---------- How it moves ----------

        void To(string n, float x, float y, float z, float k) { if (!parts.TryGetValue(n, out var p)) return; p.Is = Vector3.Lerp(p.Is, new Vector3(x, y, z), k); p.T.localRotation = Quaternion.Euler(p.Is); }

        public void Tick(float dt)
        {
            if (parts.Count == 0 || dt <= 0) return; float k = 1 - Mathf.Exp(-dt * 8), t = Time.time, was = step, go = Mathf.Clamp01(Mathf.Max(Pace, Mathf.Abs(Turn) * 0.012f) / 1.2f), hurry = Mathf.InverseLerp(1.9f, 3.1f, Pace);
            // One leg after the other, the whole weight of it over the one that's down.
            step += Mathf.Max(Pace, Mathf.Abs(Turn) * 0.012f) * dt * Mathf.Lerp(2.5f, 2.15f, hurry); if (go > 0.1f && Mathf.FloorToInt(step / Mathf.PI + 0.5f) != Mathf.FloorToInt(was / Mathf.PI + 0.5f)) Steps++;
            float s1 = Mathf.Sin(step), hit = t - punchAt, wind = hit < 0.62f ? Mathf.Clamp01(hit / 0.12f) * Mathf.Clamp01((Lands - 0.02f - hit) / 0.08f) : 0, punch = hit < 0.62f ? Mathf.Clamp01((hit - 0.13f) / 0.09f) * Mathf.Clamp01((0.62f - hit) / 0.26f) : 0, knock = Mathf.Clamp01(1 - (t - knockAt) / 0.3f); if (hit < 0.62f) k = 1 - Mathf.Exp(-dt * 30);
            torch = Mathf.MoveTowards(torch, Torch ? 1 : 0, dt * 6); float sag = Mathf.SmoothStep(0, 1, Slump), tired = Stuck ? 0.35f : 0, kneel = sag;
            foreach (int s in new[] { -1, 1 })
            {
                string e = s < 0 ? "L" : "R"; float sw = Mathf.Sin(step + (s < 0 ? 0 : Mathf.PI)), up = Mathf.Max(0, Mathf.Cos(step + (s < 0 ? 0 : Mathf.PI)));
                float thigh = -sw * Mathf.Lerp(17, 26, hurry) * go - 3, shin = up * Mathf.Lerp(26, 44, hurry) * go + 6, foot = (-thigh - shin) * 0.7f, arm = sw * Mathf.Lerp(9, 17, hurry) * go + 2 + tired * 10, turn = 0, out_ = (s > 0 ? 4 : 2) + Mathf.Sin(t * 1.3f + s) * 0.5f, fore = -Mathf.Lerp(8, 20, hurry * go) - 4;
                // On one knee, then the other, and it stays there.
                if (kneel > 0) { thigh = Mathf.Lerp(thigh, s < 0 ? -84 : -10, kneel); shin = Mathf.Lerp(shin, s < 0 ? 88 : 98, kneel); foot = Mathf.Lerp(foot, s < 0 ? -4 : 42, kneel); arm = Mathf.Lerp(arm, s < 0 ? -14 : 6, kneel); out_ = Mathf.Lerp(out_, 5, kneel); fore = Mathf.Lerp(fore, -10, kneel); }
                if (s < 0 && torch > 0) { arm = Mathf.Lerp(arm, inside ? -58 : -48, torch); fore = Mathf.Lerp(fore, inside ? -38 : -44, torch); turn = 12 * torch; out_ = Mathf.Lerp(out_, inside ? -6 : -3, torch); }
                if (s > 0) { arm = Mathf.Lerp(arm, 34, wind); fore = Mathf.Lerp(fore, -92, wind); arm = Mathf.Lerp(arm, inside ? -88 : -82, punch); fore = Mathf.Lerp(fore, -6, punch); out_ = Mathf.Lerp(out_, -16, punch); }
                To("Thigh" + e, thigh, 0, s * 1.5f, k); To("Shin" + e, shin, 0, 0, k); To("Foot" + e, foot, 0, 0, k); To("Upper" + e, arm, turn, s * out_, k); To("Fore" + e, fore, 0, 0, k);
            }
            float shake = Stuck ? Mathf.Sin(t * 37) * 0.6f : 0; To("Chest", 3 + hurry * go * 5 + tired * 12 + punch * 12 - wind * 5 + sag * 30 - knock * 9 + shake, s1 * -6 * go + wind * 20 - punch * 26 + torch * 9, 0, k);
            To("Head", Mathf.Clamp(LookUp, -26, 26) - tired * 6 + sag * 24, Mathf.Clamp(Look, -45, 45) - s1 * -4 * go, 0, k);
            sway = Mathf.Lerp(sway, Mathf.Cos(step + Mathf.PI / 2) * 3.4f * go, 1 - Mathf.Exp(-dt * 12)); lean = Mathf.Lerp(lean, (hurry * 4 + punch * 6 - knock * 5) * (1 - sag), 1 - Mathf.Exp(-dt * 9)); float drop = Mathf.Abs(s1) * 0.045f * go;
            body.localPosition = new Vector3(sway * -0.009f, Hip - drop - sag * 0.50f, 0); body.localRotation = Quaternion.Euler(lean, 0, sway);

            bool burning = torch > 0.05f; foreach (var l in blade) if (l.enabled != burning) l.enabled = burning;
            if (burning) { var from = TipAt; float len = 1.9f * torch * (0.92f + 0.08f * Mathf.Sin(t * 79)); for (int i = 0; i < 2; i++) { blade[i].widthMultiplier = (i == 0 ? 0.42f : 0.12f) * (0.88f + 0.12f * Mathf.Sin(t * 67 + i)); blade[i].SetPosition(0, from); blade[i].SetPosition(1, from + TorchWay * len * 0.5f); blade[i].SetPosition(2, from + TorchWay * len * (i == 0 ? 1.1f : 0.9f)); } }
            Shine(Mathf.Max(0, Heat + (Heat > 0.8f ? 0.08f * Mathf.Sin(t * 13) : 0)));
        }

        /// The seams of it and the tanks: black when it's cold, orange when the salt runs, nearly white at the top.
        public void Shine(float heat)
        {
            heat = Mathf.Round(heat * 40) / 40; if (heat == shownHeat) return; shownHeat = heat; if (glow == null) return;
            Shapes.SetColor(glow, heat <= 0 ? new Color(0.03f, 0.025f, 0.02f) : Color.Lerp(new Color(0.45f, 0.12f, 0.03f), new Color(1, 0.72f, 0.42f), Mathf.Clamp01(heat * 1.15f)) * Mathf.Lerp(0.7f, 2.6f, heat)); bool on = heat > 0.05f && Has("Back"); if (halo.enabled != on) halo.enabled = on; if (on) Shapes.SetColor(haloPaint, new Color(1, Mathf.Lerp(0.42f, 0.66f, heat), Mathf.Lerp(0.10f, 0.34f, heat), Mathf.Lerp(0.10f, 0.6f, heat)));
        }
    }

    /// A plate that came off: it turns over in the air, bounces once and lies there.
    public class LoosePlate : MonoBehaviour
    {
        float floor; Vector3 v, spin, mid; bool still; int hits; Renderer r;
        public void Go(float y, Vector3 way) { floor = y; v = way; spin = new Vector3(Random.Range(-320, 320), Random.Range(-120, 120), Random.Range(-320, 320)); r = GetComponent<Renderer>(); }
        void Update()
        {
            if (still) return; float dt = Mathf.Min(Time.deltaTime, 0.05f); v += Vector3.down * 14 * dt; mid = r.bounds.center; transform.RotateAround(mid, Vector3.right, spin.x * dt); transform.RotateAround(mid, Vector3.up, spin.y * dt); transform.RotateAround(mid, Vector3.forward, spin.z * dt); transform.position += v * dt;
            float under = floor + 0.01f - r.bounds.min.y; if (under <= 0) return; transform.position += Vector3.up * under; if (v.y < 0) { hits++; Life.Clank(r.bounds.center, Mathf.Clamp01(-v.y / 6)); v = new Vector3(v.x * 0.45f, -v.y * 0.24f, v.z * 0.45f); spin *= 0.35f; } if (hits > 3 || v.magnitude < 0.35f) still = true;
        }
    }
}
