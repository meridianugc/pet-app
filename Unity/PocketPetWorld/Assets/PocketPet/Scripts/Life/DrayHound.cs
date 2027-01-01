using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// One of Dray's walking machines, modeled in Blender (Tools/blender/suit/hound.py): four legs, no driver, welded
    /// together from dead tanks. The feet really stand on the ground: each one stays where it is until the body has
    /// moved on, then it's lifted and set down ahead, and the knees follow. This is only the body. What it wants is in
    /// LifeHound. The origin is on the ground under its middle, face +z.
    public class DrayHound : MonoBehaviour
    {
        // What to show. Whoever runs it sets these.
        public Func<Vector3, float> Floor = p => 0;
        public Vector3 Vel, Eye, Gun;       // how it's moving; what it looks at and what the turret points at
        public float Heat, Low, Rest, Jaw, Dead;  // the furnace; crouching 0 to 1; lying on its belly 0 to 1; mouth open 0 to 1; 1 = lying on its side
        public bool Air, Dark, Paddle;              // off the ground in a leap; switched off, lamps out

        class Leg { public Transform Up, Lo, Ft; public Vector3 Hip, Ankle, UpDir, LoDir, Foot, From, To; public float L1, L2, Swing = -1; public bool Front; public int Pair; }
        readonly List<Leg> legs = new List<Leg>(); readonly Dictionary<string, Transform> parts = new Dictionary<string, Transform>(); readonly Dictionary<string, Vector3> spots = new Dictionary<string, Vector3>();
        Transform frame; Material glow, lamps; float phase, kick, shownHeat = -1, shake, neckYaw, neckUp, gunYaw, gunUp; Vector2 slope; float high; bool shownDark;
        readonly List<(Transform t, Vector3 v, Vector3 turn, float until)> loose = new List<(Transform, Vector3, Vector3, float)>();
        public Action Step;

        const float Ankle = 0.22f, Belly = 2.15f;

        static Material paint, metal;
        static Material Sheet(bool shiny)
        {
            ref var m = ref (shiny ? ref metal : ref paint); if (m != null) return m;
            m = new Material(Shapes.Mat(Color.white, shiny ? 0.62f : 0.34f)) { name = shiny ? "Hound metal" : "Hound paint" }; if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", shiny ? 0.85f : 0.12f);
            var tex = Resources.Load<Texture2D>("PocketPet/Suit/hound"); if (tex != null) { if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex); m.mainTexture = tex; } return m;
        }

        public static DrayHound Build(Transform parent, Vector3 at, float yaw, Func<Vector3, float> floor)
        {
            var go = new GameObject("Hound"); go.transform.SetParent(parent, false); go.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); var h = go.AddComponent<DrayHound>(); h.Floor = floor; h.Make(); return h;
        }

        public bool Ready => legs.Count == 4;
        public Vector3 Middle => frame != null ? frame.TransformPoint(0, Belly, 0) : transform.position + Vector3.up * Belly;
        public Vector3 HeadAt => parts.TryGetValue("Head", out var t) ? t.TransformPoint(0, 0, 0.55f) : Middle;
        public Vector3 Teeth => parts.TryGetValue("Head", out var t) ? t.TransformPoint(0, -0.15f, 1.1f) : Middle;
        public Vector3 Muzzle(int side) => parts.TryGetValue("Barrels", out var t) ? t.TransformPoint(side * 0.115f, 0, 1.6f) : Middle;
        public Vector3 Tube(int i) => parts.TryGetValue("Rack", out var t) ? t.TransformPoint((i % 3 - 1) * 0.2f, 0.16f + (i / 3 % 2 - 0.5f) * 0.145f, 0.35f) : Middle;
        public Vector3 GunWay => parts.TryGetValue("Barrels", out var t) ? t.forward : transform.forward;
        /// The middle of a side plate, or of the furnace behind it. side: -1 is its left.
        public Vector3 Side(int side) => frame != null ? frame.TransformPoint(side * 0.72f, Belly - 0.05f, 0.05f) : Middle;
        public Vector3 ToBody(Vector3 p) => frame != null ? frame.InverseTransformPoint(p) : transform.InverseTransformPoint(p);
        public bool HasPlate(int side) => parts.ContainsKey(side < 0 ? "PlateL" : "PlateR");

        /// How far a point is from its skin: a long body, a head and the legs under it.
        public float Away(Vector3 p)
        {
            var q = ToBody(p); float z = Mathf.Clamp(q.z, -1.3f, 1.3f); float body = (q - new Vector3(0, Belly, z)).magnitude - 0.95f, head = (p - HeadAt).magnitude - 0.55f; float d = Mathf.Min(body, head);
            foreach (var l in legs) { var k = l.Lo.position; d = Mathf.Min(d, Mathf.Min((p - (l.Up.position + k) / 2).magnitude - 0.5f, (p - (k + l.Ft.position) / 2).magnitude - 0.4f)); }
            return d;
        }

        void Make()
        {
            frame = new GameObject("Frame").transform; frame.SetParent(transform, false); glow = new Material(Shapes.Glow(Shapes.Hex("#FF5A14"))); lamps = new Material(Shapes.Glow(Shapes.Hex("#FFB070")));
            var prefab = Catalog.Find("bl-hound"); if (prefab == null) { Debug.LogError("[PocketPet] The Hound's model is missing."); return; }
            var go = Instantiate(prefab, frame, false); go.name = "Model"; foreach (var a in go.GetComponentsInChildren<Animator>(true)) Destroy(a); var found = new Dictionary<string, Transform>();
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                var list = r.sharedMaterials; for (int i = 0; i < list.Length; i++) if (list[i] != null) { string n = list[i].name.Split(' ')[0].Split('.')[0]; list[i] = n == "Glow" ? glow : n == "Hot" ? lamps : Sheet(n == "Metal"); }
                r.sharedMaterials = list; found[r.name] = r.transform;
            }
            Transform Joint(string n, string on)
            {
                if (!found.TryGetValue(n, out var shape)) { Debug.LogError("[PocketPet] The Hound has no " + n); return null; }
                var j = new GameObject(n).transform; j.SetParent(on == null ? frame : parts[on], false); j.position = shape.position; j.rotation = frame.rotation; shape.SetParent(j, true); shape.name = n + " shape"; parts[n] = j; spots[n] = frame.InverseTransformPoint(j.position); return j;
            }
            if (Joint("Hull", null) == null) return; foreach (var (n, on) in new[] { ("Neck", "Hull"), ("Head", "Neck"), ("Jaw", "Head"), ("Turret", "Hull"), ("Rack", "Turret"), ("Barrels", "Turret"), ("PlateL", "Hull"), ("PlateR", "Hull") }) if (Joint(n, on) == null) return;
            foreach (var (n, pair) in new[] { ("FL", 0), ("FR", 1), ("BL", 1), ("BR", 0) })
            {
                var l = new Leg { Up = Joint("Up" + n, "Hull"), Lo = Joint("Lo" + n, "Up" + n), Ft = Joint("Ft" + n, "Lo" + n), Front = n[0] == 'F', Pair = pair }; if (l.Ft == null) return;
                l.Hip = spots["Up" + n]; var knee = spots["Lo" + n]; l.Ankle = spots["Ft" + n]; l.UpDir = knee - l.Hip; l.LoDir = l.Ankle - knee; l.L1 = l.UpDir.magnitude; l.L2 = l.LoDir.magnitude; legs.Add(l);
            }
            Plant();
        }

        Vector3 Home(Leg l) { var p = transform.TransformPoint(new Vector3(l.Ankle.x * 1.06f, 0, l.Ankle.z)); p.y = Floor(p); return p; }

        /// All four feet under it, at once.
        public void Plant() { foreach (var l in legs) { l.Foot = Home(l); l.Swing = -1; } high = transform.position.y; slope = Vector2.zero; Pose(0); }

        /// It takes the recoil, or a hit: the whole body jolts.
        public void Jolt(float hard) => shake = Mathf.Max(shake, hard);
        public void Fire() { kick = 1; }

        public void Tick(float dt)
        {
            if (!Ready || dt <= 0) return; float v = new Vector2(Vel.x, Vel.z).magnitude; float round = Mathf.Lerp(1.05f, 0.40f, Mathf.InverseLerp(1, 14, v)), lift = Mathf.Lerp(0.42f, 0.46f, Mathf.InverseLerp(2, 14, v)), up = round * lift;
            // Two feet at a time, crosswise.
            bool far = false; foreach (var l in legs) far |= l.Swing < 0 && Flat(Home(l) - l.Foot).sqrMagnitude > 0.35f * 0.35f; if (v > 0.5f || far) phase += dt / round; 
            foreach (var l in legs)
            {
                if (Air || Dead > 0) { l.Swing = -1; continue; }
                float mine = Mathf.Repeat(phase + l.Pair * 0.5f, 1);
                if (l.Swing < 0 && mine < 0.12f && Flat(Home(l) - l.Foot).sqrMagnitude > 0.12f * 0.12f) { l.Swing = 0; l.From = l.Foot; }
                if (l.Swing < 0) continue;
                l.Swing += dt / up; var to = Home(l) + Flat(Vel) * (up * Mathf.Max(0, 1 - l.Swing) + round * (1 - lift) * 0.5f); to.y = Floor(to); l.To = to;
                float k = Mathf.Clamp01(l.Swing), e = k * k * (3 - 2 * k); l.Foot = Vector3.Lerp(l.From, l.To, e) + Vector3.up * Mathf.Sin(k * Mathf.PI) * Mathf.Lerp(0.34f, 0.7f, v / 14);
                if (l.Swing >= 1) { l.Swing = -1; l.Foot = l.To; Step?.Invoke(); }
            }
            Pose(dt); Shed(dt);
        }

        static Vector3 Flat(Vector3 p) { p.y = 0; return p; }

        void Pose(float dt)
        {
            float t = Time.time, ease = dt <= 0 ? 1 : 1 - Mathf.Exp(-dt * 9), v = new Vector2(Vel.x, Vel.z).magnitude; shake = Mathf.MoveTowards(shake, 0, dt * 2.2f); kick = Mathf.MoveTowards(kick, 0, dt * 9);
            // The body rides at the middle of its four feet, and leans the way they stand.
            float mid = 0, front = 0, left = 0; foreach (var l in legs) { float y = l.Swing < 0 ? l.Foot.y : Mathf.Lerp(l.From.y, l.To.y, l.Swing); mid += y / 4; front += (l.Front ? y : -y) / 2; left += (l.Ankle.x < 0 ? y : -y) / 2; }
            if (Air) { mid = transform.position.y; front = left = 0; }
            high = Air ? mid : Mathf.Lerp(high, mid, ease); slope = Vector2.Lerp(slope, new Vector2(-Mathf.Atan2(front, 2.8f), -Mathf.Atan2(left, 2.1f)) * Mathf.Rad2Deg, ease);
            float idle = Dark ? 0 : Mathf.Sin(t * 1.3f) * 0.025f, bob = Mathf.Sin(phase * Mathf.PI * 4) * Mathf.Lerp(0.02f, 0.13f, v / 14) * Mathf.Clamp01(v), buzz = Dark ? 0 : Mathf.Sin(t * 47) * 0.004f, fall = Dead * Dead * (3 - 2 * Dead);
            frame.position = new Vector3(transform.position.x, high + idle + bob + buzz - Low * 0.72f - Rest * 0.72f - fall * 1.12f, transform.position.z) + transform.rotation * new Vector3(Mathf.Sin(t * 53) * shake * 0.12f, Mathf.Sin(t * 41) * shake * 0.08f, 0);
            float gallop = Mathf.InverseLerp(7, 14, v) * Mathf.Sin(phase * Mathf.PI * 2) * 5; frame.rotation = transform.rotation * Quaternion.Euler(slope.x + gallop + Low * 5 - Rest * 3 + Mathf.Sin(t * 37) * shake * 3, 0, slope.y + Mathf.Sin(t * 31) * shake * 5 + fall * 74);
            // Neck and head after what it looks at, then the turret.
            float Turn(Vector3 at, Vector3 from, out float rise) { var d = frame.InverseTransformPoint(at) - from; rise = Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg; return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; }
            float yaw = Turn(Eye, spots["Head"], out float rise); if (Dark || Dead > 0) { yaw = 0; rise = Dark ? -34 : -20; } neckYaw = Mathf.Lerp(neckYaw, Mathf.Clamp(yaw, -84, 84), ease * 0.6f); neckUp = Mathf.Lerp(neckUp, Mathf.Clamp(rise, -36, 46), ease * 0.6f);
            parts["Neck"].localRotation = Quaternion.Euler(-neckUp * 0.4f + Low * 8, neckYaw * 0.45f, 0); parts["Head"].localRotation = Quaternion.Euler(-neckUp * 0.6f, neckYaw * 0.55f, Mathf.Sin(t * 0.7f) * (Dark ? 0 : 3)); parts["Jaw"].localRotation = Quaternion.Euler(Jaw * 34, 0, 0);
            float gy = Turn(Gun, spots["Barrels"], out float gr); if (Dark || Dead > 0) { gy = 0; gr = -8; } gunYaw = Mathf.MoveTowardsAngle(gunYaw, gy, dt * 170); gunUp = Mathf.MoveTowards(gunUp, Mathf.Clamp(gr, -9, 80), dt * 130);
            parts["Turret"].localRotation = Quaternion.Euler(0, gunYaw, 0); parts["Barrels"].localRotation = Quaternion.Euler(-gunUp, 0, 0); parts["Barrels"].localPosition = spots["Barrels"] - spots["Turret"] + Quaternion.Euler(-gunUp, 0, 0) * Vector3.back * kick * 0.2f; parts["Rack"].localRotation = Quaternion.Euler(-Mathf.Clamp(gunUp, 0, 55), 0, 0);
            foreach (var l in legs) Reach(l, fall);

            float heat = Mathf.Round((Dark ? 0 : Heat * (0.92f + 0.08f * Mathf.Sin(t * 9))) * 30) / 30; if (heat == shownHeat && shownDark == Dark) return; shownHeat = heat; shownDark = Dark;
            Shapes.SetColor(glow, Dark ? Shapes.Hex("#1A0F0A") : Color.Lerp(Shapes.Hex("#C23A08"), Shapes.Hex("#FFD29A"), heat) * Mathf.Lerp(1.1f, 4.2f, heat)); Shapes.SetColor(lamps, Dark ? Shapes.Hex("#15110E") : Color.Lerp(Shapes.Hex("#FF8A3C"), Color.white, heat) * Mathf.Lerp(1.8f, 4, heat));
        }

        /// Hip to foot with one knee between: front knees point back, hind knees forward.
        void Reach(Leg l, float fall)
        {
            var hip = frame.TransformPoint(l.Hip); var foot = l.Foot + Vector3.up * Ankle;
            if (Air || fall > 0) { var tuck = frame.TransformPoint(l.Hip + new Vector3(l.Hip.x * 0.15f, Air ? -1.25f : -1.55f, Air ? (l.Front ? 0.75f : -0.95f) : (l.Front ? 0.5f : -0.55f))); foot = Vector3.Lerp(foot, tuck, Air ? 1 : fall); if (Air) l.Foot = foot - Vector3.up * Ankle; }
            if (Paddle && Air) { float w = Time.time * (3.2f + Vel.magnitude * 0.35f) + (l.Pair * Mathf.PI) + (l.Front ? 0 : 0.7f); foot += frame.TransformVector(new Vector3(0, Mathf.Max(0, Mathf.Sin(w)) * 0.35f, Mathf.Cos(w) * 0.6f)); l.Foot = foot - Vector3.up * Ankle; }
            var d = foot - hip; float far = Mathf.Clamp(d.magnitude, 0.6f, (l.L1 + l.L2) * 0.992f); var way = d.sqrMagnitude > 1e-5f ? d.normalized : Vector3.down; var bend = Vector3.ProjectOnPlane(frame.forward * (l.Front ? -1 : 1), way).normalized;
            float cos = Mathf.Clamp((l.L1 * l.L1 + far * far - l.L2 * l.L2) / (2 * l.L1 * far), -1, 1), sin = Mathf.Sqrt(1 - cos * cos); var knee = hip + (way * cos + bend * sin) * l.L1; var hint = frame.right;
            l.Up.rotation = Quaternion.LookRotation(knee - hip, Vector3.Cross(knee - hip, hint)) * Quaternion.Inverse(Quaternion.LookRotation(l.UpDir, Vector3.Cross(l.UpDir, Vector3.right)));
            var low = hip + way * far - knee; l.Lo.rotation = Quaternion.LookRotation(low, Vector3.Cross(low, hint)) * Quaternion.Inverse(Quaternion.LookRotation(l.LoDir, Vector3.Cross(l.LoDir, Vector3.right)));
            float toe = l.Swing >= 0 ? Mathf.Sin(l.Swing * Mathf.PI) * 32 : Air ? 40 : 0; l.Ft.rotation = Quaternion.Slerp(transform.rotation, frame.rotation, fall) * Quaternion.Euler(toe, 0, 0);
        }

        // ---------- Coming apart ----------

        /// A side plate tears loose and flies off.
        public bool Tear(string part, Vector3 push)
        {
            if (!parts.TryGetValue(part, out var t) || !part.StartsWith("Plate")) return false; parts.Remove(part);
            t.SetParent(transform.parent, true); loose.Add((t, push + Vector3.up * 5, UnityEngine.Random.insideUnitSphere * 320, Time.time + 40)); return true;
        }

        void Shed(float dt)
        {
            for (int i = loose.Count - 1; i >= 0; i--)
            {
                var (t, v, turn, until) = loose[i]; if (t == null || Time.time > until) { if (t != null) Destroy(t.gameObject); loose.RemoveAt(i); continue; } if (v == Vector3.zero) continue;
                v += Vector3.down * 14 * dt; var p = t.position + v * dt; float g = Floor(p) + 0.16f; if (p.y < g) { p.y = g; v = new Vector3(v.x * 0.45f, -v.y * 0.25f, v.z * 0.45f); turn *= 0.4f; if (v.magnitude < 1.4f) { v = Vector3.zero; t.rotation = Quaternion.Euler(0, t.eulerAngles.y, 86); } }
                t.position = p; if (v != Vector3.zero) t.Rotate(turn * dt, Space.World); loose[i] = (t, v, turn, until);
            }
        }

        void OnDestroy() { Destroy(glow); Destroy(lamps); foreach (var (t, _, _, _) in loose) if (t != null) Destroy(t.gameObject); }
    }
}
