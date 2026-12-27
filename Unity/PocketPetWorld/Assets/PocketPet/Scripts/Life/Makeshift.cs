using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Whatever is lying around that you'd swing at somebody: a bottle, a bat, a crowbar, a wrench, a pool cue, a length
    /// of pipe, a folding chair, a plank off a pallet. They hit harder than a fist and they don't last.
    public class Makeshift : MonoBehaviour
    {
        public class Sort
        {
            public string Key, Name, Icon, Hit, Snap; public float Damage, Rate, Reach, Long; public int Lasts; public bool Glass, Steel;
        }

        public static readonly Sort[] All =
        {
            new Sort { Key = "bottle", Name = "Bottle", Icon = "bottle", Hit = "glass_break", Snap = "glass_break", Damage = 24, Rate = 0.52f, Reach = 1.35f, Long = 0.17f, Lasts = 1, Glass = true },
            new Sort { Key = "bat", Name = "Baseball bat", Icon = "bat", Hit = "wood_hit", Snap = "wood_break", Damage = 30, Rate = 0.7f, Reach = 1.75f, Long = 0.55f, Lasts = 14 },
            new Sort { Key = "crowbar", Name = "Crowbar", Icon = "crowbar", Hit = "metal_hit", Snap = "metal_hit", Damage = 33, Rate = 0.72f, Reach = 1.6f, Long = 0.42f, Lasts = 30, Steel = true },
            new Sort { Key = "wrench", Name = "Pipe wrench", Icon = "wrench", Hit = "metal_hit", Snap = "metal_hit", Damage = 28, Rate = 0.58f, Reach = 1.42f, Long = 0.27f, Lasts = 26, Steel = true },
            new Sort { Key = "cue", Name = "Pool cue", Icon = "cue", Hit = "wood_hit", Snap = "wood_break", Damage = 21, Rate = 0.56f, Reach = 1.85f, Long = 0.7f, Lasts = 4 },
            new Sort { Key = "pipe", Name = "Steel pipe", Icon = "pipe", Hit = "metal_hit", Snap = "metal_hit", Damage = 30, Rate = 0.68f, Reach = 1.65f, Long = 0.48f, Lasts = 24, Steel = true },
            new Sort { Key = "chair", Name = "Folding chair", Icon = "chair", Hit = "metal_hit", Snap = "wood_break", Damage = 36, Rate = 0.86f, Reach = 1.6f, Long = 0.5f, Lasts = 5 },
            new Sort { Key = "plank", Name = "Pallet board", Icon = "plank", Hit = "wood_hit", Snap = "wood_break", Damage = 25, Rate = 0.7f, Reach = 1.75f, Long = 0.6f, Lasts = 3 },
        };

        public Sort Kind; public int Left;
        public bool Lying { get; private set; }
        Renderer[] skins; Vector3 speed, spin; float floor; bool falling, shown = true; float age;
        System.Func<Vector3, Vector3, bool> hits;

        /// Every one that's lying somewhere.
        public static readonly List<Makeshift> Down = new List<Makeshift>();
        void OnDestroy() => Down.Remove(this);

        static readonly Dictionary<string, GameObject> moulds = new Dictionary<string, GameObject>();
        public static int Index(string key) => System.Array.FindIndex(All, k => k.Key == key);

        public static Makeshift Make(Transform parent, int kind)
        {
            var k = All[kind];
            if (!moulds.TryGetValue(k.Key, out var mould) || mould == null)
            {
                mould = Shape(k.Key); mould.SetActive(false); mould.hideFlags = HideFlags.HideInHierarchy; moulds[k.Key] = mould;
            }
            var go = Instantiate(mould, parent, false); go.name = k.Name; go.hideFlags = HideFlags.None; go.SetActive(true);
            var s = go.AddComponent<Makeshift>(); s.Kind = k; s.Left = k.Lasts; s.skins = go.GetComponentsInChildren<Renderer>(true); return s;
        }

        public void Taken(Transform by) { Lying = falling = false; Down.Remove(this); CancelInvoke(); hits = null; enabled = false; transform.SetParent(by, true); }
        public void Show(bool on) { if (shown == on || skins == null) return; shown = on; foreach (var r in skins) if (r != null) r.enabled = on; }

        /// Lying flat on the ground where it's put.
        public void Lay(Vector3 at, float yaw)
        {
            Lying = true; falling = false; enabled = false; Show(true); if (!Down.Contains(this)) Down.Add(this);
            transform.SetPositionAndRotation(at + Vector3.up * (Kind.Key == "chair" ? 0.045f : 0.04f), Quaternion.Euler(0, yaw, Kind.Key == "chair" ? 90 : 0));
        }

        /// Out of the hand: it drops and stays where it falls.
        public void Loose(float ground) => Fly(ground, new Vector3(Random.Range(-0.8f, 0.8f), 0.6f, Random.Range(-0.8f, 0.8f)), null);

        /// Thrown, or dropped with nobody in the way. The function says whether it hit something at a spot.
        public void Fly(float ground, Vector3 v, System.Func<Vector3, Vector3, bool> strike)
        {
            transform.SetParent(null, true); Show(true); Lying = false; falling = true; enabled = true; age = 0; speed = v; spin = new Vector3(Random.Range(380, 640), Random.Range(-90, 90), Random.Range(-60, 60)); floor = ground + 0.04f; hits = strike;
        }

        void Update()
        {
            if (!falling) { enabled = false; return; }
            float dt = Time.deltaTime; if (dt <= 0) return; age += dt;
            speed += Physics.gravity * dt; var p = transform.position + speed * dt; transform.rotation = Quaternion.Euler(spin * dt) * transform.rotation;
            if (hits != null && hits(p, speed)) { hits = null; if (this == null) return; speed = -speed * 0.16f + Vector3.up; }
            if (p.y <= floor || age > 4)
            {
                p.y = floor; float near = Avatar.Player == null ? 0 : Mathf.Clamp01(1 - (Avatar.Player.position - p).magnitude / 22);
                if (Kind.Glass && speed.sqrMagnitude > 20) { Break(p, near); return; }
                Life.Sfx(Kind.Steel ? "metal_hit" : Kind.Glass ? "impactGlass_light_001" : "wood_drop", 0.4f * near);
                Lay(new Vector3(p.x, floor - 0.04f, p.z), transform.eulerAngles.y); Invoke(nameof(Rot), 240); return;
            }
            transform.position = p;
        }

        void Rot() => Destroy(gameObject);

        /// In pieces.
        public void Break(Vector3 at, float loud = 1)
        {
            Life.Sfx(Kind.Snap, 0.85f * loud);
            if (Kind.Glass) Bullets.Burst(at, Vector3.up, Vector3.down, Bullets.Kind.Glass, 1.3f, Shapes.Hex("#4F7A4A"));
            else
            {
                for (int i = 0; i < 3; i++)
                {
                    var bit = Make(null, Index(Kind.Key)); bit.transform.SetPositionAndRotation(at + Random.insideUnitSphere * 0.1f, Random.rotation); bit.transform.localScale = Vector3.one * Random.Range(0.3f, 0.5f);
                    bit.Fly(Avatar.Player != null ? Avatar.Player.position.y : 0, new Vector3(Random.Range(-1.8f, 1.8f), Random.Range(1f, 2.4f), Random.Range(-1.8f, 1.8f)), null); bit.Spent = true; Destroy(bit.gameObject, 25);
                }
            }
            Destroy(gameObject);
        }
        /// A broken end: not worth picking up.
        public bool Spent;

        // The grip is at the middle, and it points forward.
        static GameObject Shape(string key)
        {
            Vector3 V(float x, float y, float z) => new Vector3(x, y, z); Material Pt(string hex, float shine = 0.4f) => Shapes.Mat(Shapes.Hex(hex), shine);
            var k = new Kit(); var tape = Surf.Get("weave", "#23252A") ?? Pt("#23252A"); var steel = Surf.Get("brushed", "#8E949B") ?? Pt("#8E949B", 0.75f);
            switch (key)
            {
                case "bottle":
                {
                    var glass = Pt("#2F5B33", 0.93f); var label = Pt("#D9C79A", 0.3f);
                    k.Tube(glass, V(0, 0, -0.06f), V(0, 0, 0.05f), 0.0145f, 18); k.Tube(glass, V(0, 0, -0.075f), V(0, 0, -0.058f), 0.0175f, 18); k.Tube(glass, V(0, 0, 0.05f), V(0, 0, 0.095f), 0.0145f, 20, true, 0.033f);
                    k.Tube(glass, V(0, 0, 0.095f), V(0, 0, 0.225f), 0.034f, 24); k.Tube(label, V(0, 0, 0.115f), V(0, 0, 0.195f), 0.0346f, 24, false); k.Tube(Pt("#A8321F", 0.3f), V(0, 0, 0.145f), V(0, 0, 0.165f), 0.0349f, 24, false); break;
                }
                case "bat":
                {
                    var ash = Surf.Get("timber", "#C99B5E") ?? Pt("#C99B5E"); var ink = Pt("#5A2A1C", 0.4f);
                    k.Tube(ash, V(0, 0, -0.17f), V(0, 0, -0.145f), 0.024f, 20, true, 0.021f); k.Tube(tape, V(0, 0, -0.145f), V(0, 0, 0.14f), 0.0155f, 18, true, 0.0165f); k.Tube(ash, V(0, 0, 0.14f), V(0, 0, 0.36f), 0.0155f, 20, true, 0.027f);
                    k.Tube(ash, V(0, 0, 0.36f), V(0, 0, 0.5f), 0.027f, 22, true, 0.0335f); k.Tube(ash, V(0, 0, 0.5f), V(0, 0, 0.66f), 0.0335f, 22, true, 0.034f); k.Tube(ash, V(0, 0, 0.66f), V(0, 0, 0.682f), 0.034f, 22, true, 0.022f);
                    k.Tube(ink, V(0, 0, 0.5f), V(0, 0, 0.503f), 0.0341f, 22, false); k.Tube(ink, V(0, 0, 0.58f), V(0, 0, 0.583f), 0.0345f, 22, false); k.Box(ink, V(0, 0.0335f, 0.542f), V(0.03f, 0.002f, 0.05f), Quaternion.identity, Vector2.one); break;
                }
                case "crowbar":
                {
                    var red = Pt("#9C2A22", 0.55f);
                    k.Tube(red, V(0, 0, -0.14f), V(0, 0, 0.42f), 0.0105f, 6); var last = V(0, 0, 0.42f);
                    for (int i = 1; i <= 7; i++) { float a = i / 7f * Mathf.PI * 0.92f; var q = V(0, -0.045f + Mathf.Cos(a) * 0.045f, 0.42f + Mathf.Sin(a) * 0.045f); k.Tube(i < 6 ? red : steel, last, q, 0.0105f, 6); last = q; }
                    foreach (float s in new[] { -1f, 1f }) k.Box(steel, last + V(s * 0.006f, 0.002f, -0.024f), V(0.007f, 0.006f, 0.05f), Quaternion.Euler(12, s * 7, 0), Vector2.one, true, true);
                    k.Box(steel, V(0, -0.004f, -0.165f), V(0.026f, 0.007f, 0.06f), Quaternion.Euler(-14, 0, 0), Vector2.one, true, true); break;
                }
                case "wrench":
                {
                    var red = Pt("#B5321F", 0.5f);
                    k.Box(red, V(0, 0, 0.03f), V(0.014f, 0.032f, 0.26f), Quaternion.identity, Vector2.one, true, true); k.Tube(red, V(0, 0, -0.1f), V(0, 0, -0.085f), 0.019f, 14); k.Box(red, V(0, -0.004f, 0.185f), V(0.024f, 0.05f, 0.08f), Quaternion.identity, Vector2.one, true, true);
                    k.Tube(steel, V(0, 0.024f, 0.15f), V(0, 0.024f, 0.18f), 0.017f, 18); k.Box(steel, V(0, 0.034f, 0.225f), V(0.02f, 0.014f, 0.1f), Quaternion.identity, Vector2.one, true, true); k.Box(steel, V(0, 0.012f, 0.27f), V(0.022f, 0.056f, 0.022f), Quaternion.identity, Vector2.one, true, true);
                    k.Box(steel, V(0, -0.026f, 0.238f), V(0.022f, 0.02f, 0.05f), Quaternion.identity, Vector2.one, true, true); for (int i = 0; i < 6; i++) k.Box(Pt("#3A3D42", 0.6f), V(0, -0.0145f, 0.218f + i * 0.0075f), V(0.022f, 0.004f, 0.003f), Quaternion.identity, Vector2.one, true, true); break;
                }
                case "cue":
                {
                    var maple = Surf.Get("timber", "#D8B27A") ?? Pt("#D8B27A"); var dark = Surf.Get("timber", "#3B2219") ?? Pt("#3B2219");
                    k.Tube(Pt("#1A1B1E", 0.3f), V(0, 0, -0.34f), V(0, 0, -0.32f), 0.0155f, 16); k.Tube(dark, V(0, 0, -0.32f), V(0, 0, -0.1f), 0.0152f, 18, true, 0.0142f); k.Tube(tape, V(0, 0, -0.1f), V(0, 0, 0.12f), 0.0142f, 18, true, 0.0132f); k.Tube(dark, V(0, 0, 0.12f), V(0, 0, 0.36f), 0.0132f, 18, true, 0.0112f);
                    k.Tube(Pt("#C7A34A", 0.85f), V(0, 0, 0.36f), V(0, 0, 0.378f), 0.0116f, 16); k.Tube(maple, V(0, 0, 0.378f), V(0, 0, 1.03f), 0.0108f, 16, true, 0.0066f); k.Tube(Pt("#F2EEE2", 0.6f), V(0, 0, 1.03f), V(0, 0, 1.052f), 0.0067f, 14); k.Tube(Pt("#3E6FA8", 0.2f), V(0, 0, 1.052f), V(0, 0, 1.06f), 0.0066f, 14, true, 0.004f); break;
                }
                case "pipe":
                {
                    var rust = Surf.Get("brushed", "#7C6A5C") ?? Pt("#7C6A5C", 0.5f);
                    k.Tube(rust, V(0, 0, -0.13f), V(0, 0, 0.5f), 0.0165f, 18, true); k.Tube(steel, V(0, 0, 0.46f), V(0, 0, 0.53f), 0.0225f, 8); k.Tube(rust, V(0, 0.035f, 0.505f), V(0, -0.035f, 0.505f), 0.0215f, 14); k.Tube(Pt("#1B1613", 0.1f), V(0, 0.0355f, 0.505f), V(0, 0.034f, 0.505f), 0.0165f, 14); k.Tube(Pt("#1B1613", 0.1f), V(0, 0, -0.1305f), V(0, 0, -0.129f), 0.013f, 14); break;
                }
                case "chair":
                {
                    // Folded flat, held by the back rail.
                    var frame = Pt("#5B6068", 0.6f); var pad = Surf.Get("leather", "#3A3F47") ?? Pt("#3A3F47");
                    foreach (float s in new[] { -1f, 1f }) { k.Tube(frame, V(s * 0.21f, 0, -0.05f), V(s * 0.21f, 0, 0.78f), 0.011f, 12); k.Tube(frame, V(s * 0.185f, 0.022f, 0.12f), V(s * 0.185f, 0.022f, 0.76f), 0.011f, 12); k.Tube(Pt("#1C1E22", 0.3f), V(s * 0.21f, 0, 0.76f), V(s * 0.21f, 0, 0.8f), 0.014f, 12); k.Tube(steel, V(s * 0.225f, 0.011f, 0.4f), V(s * 0.17f, 0.011f, 0.4f), 0.007f, 10); }
                    k.Tube(frame, V(-0.21f, 0, -0.05f), V(0.21f, 0, -0.05f), 0.011f, 12); k.Tube(frame, V(-0.21f, 0, 0.66f), V(0.21f, 0, 0.66f), 0.008f, 12); k.Tube(frame, V(-0.185f, 0.022f, 0.6f), V(0.185f, 0.022f, 0.6f), 0.008f, 12);
                    k.Box(frame, V(0, 0, 0.055f), V(0.4f, 0.008f, 0.14f), Quaternion.identity, Vector2.one, true, true); k.Box(pad, V(0, 0.026f, 0.36f), V(0.36f, 0.026f, 0.36f), Quaternion.identity, Vector2.one, true, true); break;
                }
                default:
                {
                    var pine = Surf.Get("planks", "#B08B5C") ?? Pt("#B08B5C"); var nail = Pt("#7D8086", 0.7f);
                    k.Box(pine, V(0, 0, 0.28f), V(0.09f, 0.018f, 0.92f), Quaternion.identity, Vector2.one, true, true); k.Box(pine, V(0.018f, 0, 0.755f), V(0.05f, 0.017f, 0.05f), Quaternion.Euler(0, 24, 0), Vector2.one, true, true);
                    foreach (var (x, z) in new[] { (-0.025f, 0.6f), (0.028f, 0.63f), (-0.02f, -0.12f) }) { k.Tube(nail, V(x, -0.032f, z), V(x, 0.011f, z), 0.0018f, 6); k.Tube(nail, V(x, 0.0095f, z), V(x, 0.0115f, z), 0.005f, 8); }
                    break;
                }
            }
            return k.Build(null, key);
        }
    }
}
