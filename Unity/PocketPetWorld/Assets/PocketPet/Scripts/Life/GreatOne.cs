using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The hundred and first (Tools/blender/suit/midnight.py): nine meters of black plate with Casimir Dray inside it. Four arms, a
    /// skirt of long blades, a blank face with eight lamps down the middle, and two shutters on its chest with the cell behind them.
    /// This is only the body, hung by its middle. What it wants is in LifeGreatOne.
    public class GreatOne : MonoBehaviour
    {
        // What to show. Whoever runs it sets these.
        public float Open, Hot = 0.5f, Limp, Lamps; public Vector3 Vel, Eye; public Vector3? Aim; public readonly float[] Wind = new float[2], Swipe = new float[2]; public bool Dark;
        public int Lit = 8;             // how many of the lamps on its face are on

        readonly Dictionary<string, Transform> parts = new Dictionary<string, Transform>(); readonly Dictionary<string, Vector3> rest = new Dictionary<string, Vector3>(); readonly List<(Transform t, Vector3 v, Vector3 turn, float until)> loose = new List<(Transform, Vector3, Vector3, float)>();
        Transform frame; Material glow, hot, plain, shine; float shake, headYaw, headUp, breath; Vector3 lean; const float Middle0 = 6; static readonly Color Blue = new Color(0.30f, 0.62f, 1);

        public static GreatOne Build(Transform parent, Vector3 at, float yaw)
        {
            var go = new GameObject("The hundred and first"); go.transform.SetParent(parent, false); go.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); var g = go.AddComponent<GreatOne>(); g.Make(); return g;
        }
        public bool Ready { get; private set; }
        public Vector3 Cell => parts.TryGetValue("Cell", out var t) ? t.position : transform.position;
        public Vector3 HeadAt => parts.TryGetValue("Head", out var t) ? t.TransformPoint(0, 0.8f, 0.2f) : transform.position;
        /// The lamp in one of its lower hands, or the claw on one of the upper ones. which: 1 to 4.
        public Vector3 Hand(int which) => parts.TryGetValue("Hand" + which, out var t) ? t.TransformPoint(spin["Hand" + which] * 0.7f) : transform.position;
        public bool Has(string part) => parts.ContainsKey(part);
        readonly Dictionary<string, Vector3> spin = new Dictionary<string, Vector3>();

        Material Sheet(bool metal) { var m = new Material(Shapes.Mat(Color.white, metal ? 0.66f : 0.46f)); if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal ? 0.9f : 0.55f); var t = Resources.Load<Texture2D>("PocketPet/Suit/midnight"); if (t != null) { if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", t); m.mainTexture = t; } return m; }

        void Make()
        {
            frame = new GameObject("Frame").transform; frame.SetParent(transform, false); glow = new Material(Shapes.Glow(Blue)); hot = new Material(Shapes.Glow(Blue)); plain = Sheet(false); shine = Sheet(true); var prefab = Catalog.Find("bl-midnight"); if (prefab == null) { Debug.LogError("[PocketPet] Dray's own machine is missing."); return; }
            var go = Instantiate(prefab, frame, false); go.name = "Model"; go.transform.localPosition += Vector3.down * Middle0; foreach (var a in go.GetComponentsInChildren<Animator>(true)) Destroy(a); var found = new Dictionary<string, Transform>();
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true)) { var list = r.sharedMaterials; for (int i = 0; i < list.Length; i++) if (list[i] != null) { string n = list[i].name.Split(' ')[0].Split('.')[0]; list[i] = n == "Glow" ? glow : n == "Hot" ? hot : n == "Metal" ? shine : plain; } r.sharedMaterials = list; found[r.name] = r.transform; }
            bool Joint(string n, string on)
            {
                if (!found.TryGetValue(n, out var shape)) { Debug.LogError("[PocketPet] Dray's machine has no " + n); return false; } var j = new GameObject(n).transform; j.SetParent(on == null ? frame : parts[on], false); j.position = shape.position; j.rotation = frame.rotation; shape.SetParent(j, true); parts[n] = j; rest[n] = j.localPosition; return true;
            }
            if (!Joint("Core", null)) return; foreach (var n in new[] { "Cell", "DoorL", "DoorR", "Head" }) if (!Joint(n, "Core")) return; for (int i = 1; i <= 4; i++) if (!Joint("Upper" + i, "Core") || !Joint("Fore" + i, "Upper" + i) || !Joint("Hand" + i, "Fore" + i)) return; for (int i = 0; i < 10; i++) if (!Joint("Veil" + i, "Core")) return;
            for (int i = 1; i <= 4; i++) { spin["Fore" + i] = rest["Hand" + i].normalized; spin["Hand" + i] = rest["Hand" + i].normalized; } Ready = true;
        }

        /// How far a point is from its skin.
        public float Away(Vector3 p)
        {
            if (!Ready) return 999; var q = frame.InverseTransformPoint(p); float y = Mathf.Clamp(q.y, -2, 2.1f), body = (q - new Vector3(0, y, 0)).magnitude - Mathf.Lerp(0.6f, 1.5f, Mathf.InverseLerp(-1.4f, 1.4f, y)), d = Mathf.Min(body, (p - HeadAt).magnitude - 0.75f);
            for (int i = 1; i <= 4; i++) if (parts.TryGetValue("Fore" + i, out var f) && parts.TryGetValue("Upper" + i, out var u)) { d = Mathf.Min(d, Line(p, u.position, f.position) - 0.4f); if (parts.TryGetValue("Hand" + i, out var h)) d = Mathf.Min(d, Line(p, f.position, h.position) - 0.4f); } return d;
        }
        static float Line(Vector3 p, Vector3 a, Vector3 b) { var ab = b - a; return (p - a - ab * Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(0.01f, ab.sqrMagnitude))).magnitude; }

        public void Jolt(float hard) => shake = Mathf.Max(shake, hard);

        /// A piece of it comes off and falls away into the storm.
        public bool Lose(string n, Vector3 v)
        {
            if (!parts.TryGetValue(n, out var t)) return false; foreach (var c in t.GetComponentsInChildren<Transform>()) if (c != t && parts.TryGetValue(c.name, out var k) && k == c) parts.Remove(c.name); parts.Remove(n); t.SetParent(transform.parent, true); loose.Add((t, v, Random.onUnitSphere * 160, Time.time + 8)); return true;
        }

        public void Tick(float dt)
        {
            if (!Ready) return; float now = Time.time; breath += dt * (1 - 0.8f * Limp); shake = Mathf.MoveTowards(shake, 0, dt * 2.4f);
            for (int i = loose.Count - 1; i >= 0; i--) { var (t, v, turn, until) = loose[i]; if (t == null || now > until) { if (t != null) Destroy(t.gameObject); loose.RemoveAt(i); continue; } v += Vector3.down * 9.8f * dt; t.position += v * dt; t.Rotate(turn * dt, Space.World); loose[i] = (t, v, turn, until); }
            // It leans the way it's going, and hangs crooked when there's nobody holding it up.
            var local = transform.InverseTransformDirection(Vel); lean = Vector3.Lerp(lean, new Vector3(Mathf.Clamp(local.z * 0.9f, -22, 38), 0, Mathf.Clamp(-local.x * 0.9f, -24, 24)), 1 - Mathf.Exp(-dt * 4)); frame.localRotation = Quaternion.Euler(lean.x + Limp * 34, 0, lean.z + Limp * 16) * Quaternion.Euler((Mathf.PerlinNoise(now * 31, 0) - 0.5f) * shake * 16, (Mathf.PerlinNoise(0, now * 29) - 0.5f) * shake * 16, 0); frame.localPosition = Vector3.up * Mathf.Sin(breath * 1.3f) * 0.18f;
            var to = Eye - HeadAt; var face = transform.InverseTransformDirection(to); headYaw = Mathf.LerpAngle(headYaw, Mathf.Clamp(Mathf.Atan2(face.x, face.z) * Mathf.Rad2Deg, -62, 62), 1 - Mathf.Exp(-dt * 5)); headUp = Mathf.Lerp(headUp, Mathf.Clamp(-Mathf.Atan2(face.y, new Vector2(face.x, face.z).magnitude) * Mathf.Rad2Deg, -45, 40), 1 - Mathf.Exp(-dt * 5)); Turn("Head", Quaternion.Euler(headUp * (1 - Limp) + 38 * Limp, headYaw * (1 - Limp), 0));
            Turn("DoorL", Quaternion.Euler(0, Side("DoorL") * -108 * Open, 0)); Turn("DoorR", Quaternion.Euler(0, Side("DoorR") * -108 * Open, 0));
            // The claws: up and back, and then through you.
            for (int i = 0; i < 2; i++)
            {
                string n = (i + 1).ToString(); float s = Side("Upper" + n), w = Wind[i], x = Swipe[i], idle = Mathf.Sin(breath * 1.1f + i * 2) * 5; var up = Quaternion.Euler(-34 * w + 26 * x, s * (26 * w - 58 * x), s * (22 * w - 14 * x + idle) - s * 34 * Limp); Turn("Upper" + n, up); Turn("Fore" + n, Quaternion.Euler(-30 * w + 24 * x, s * (18 * w - 46 * x), 0)); Turn("Hand" + n, Quaternion.Euler(-26 * w + 34 * x + idle, 0, 0));
            }
            // The lamps look for you by themselves.
            for (int i = 3; i <= 4; i++)
            {
                string n = i.ToString(); float s = Side("Upper" + n); Turn("Upper" + n, Quaternion.Euler(0, 0, s * (Mathf.Sin(breath + i) * 6 - 18 * Limp))); if (!parts.TryGetValue("Fore" + n, out var fore)) continue; var goal = Quaternion.identity; if (Aim is Vector3 at && Limp < 0.5f) { var want = fore.parent.InverseTransformDirection((at - fore.position).normalized); goal = Quaternion.FromToRotation(spin["Fore" + n], want); float off = Quaternion.Angle(Quaternion.identity, goal); if (off > 100) goal = Quaternion.Slerp(Quaternion.identity, goal, 100 / off); } fore.localRotation = Quaternion.Slerp(fore.localRotation, goal, 1 - Mathf.Exp(-dt * 7));
            }
            var trail = transform.InverseTransformDirection(-Vel) * 1.1f; for (int i = 0; i < 10; i++) { string n = "Veil" + i; if (!parts.TryGetValue(n, out var v)) continue; float a = (36 * i + 18) * Mathf.Deg2Rad, wave = Mathf.Sin(breath * 2.1f + i * 1.7f) * 6; v.localRotation = Quaternion.Euler(Mathf.Clamp(-trail.z, -50, 50) + wave, 0, Mathf.Clamp(trail.x, -50, 50) + Mathf.Cos(breath * 1.7f + i) * 5); }
            float flick = Limp > 0 ? Mathf.PerlinNoise(now * 13, 5) * (1 - 0.8f * Limp) : 1; Shapes.SetColor(glow, Blue * (0.6f + 1.6f * Hot) * flick); Shapes.SetColor(hot, Color.Lerp(Blue * 1.6f, new Color(0.9f, 1.2f, 1.7f) * 4.2f, Mathf.Max(Lamps, Hot * 0.6f)) * flick);
        }
        /// 1 if a joint is on its own +x side, -1 on the other.
        float Side(string n) => rest.TryGetValue(n, out var p) && p.x < 0 ? -1 : 1;
        void Turn(string n, Quaternion q) { if (parts.TryGetValue(n, out var t)) t.localRotation = q; }

        void OnDestroy() { foreach (var (t, _, _, _) in loose) if (t != null) Destroy(t.gameObject); foreach (var m in new[] { glow, hot, plain, shine }) if (m != null) Destroy(m); }
    }
}
