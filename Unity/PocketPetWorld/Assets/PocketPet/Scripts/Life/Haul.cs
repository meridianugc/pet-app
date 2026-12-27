using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Other people's things: what comes out of a pocket, a till or somebody's living room, as a real object you can see
    /// and pick up. What it's worth is what the pawn shop gives you with no questions asked.
    public class Haul : MonoBehaviour
    {
        public class Sort { public string Key, Name, Icon; public int Worth; public float Big; public bool Two; }      // Big: how much of the bag it fills. Two: takes both arms

        public static readonly Sort[] All =
        {
            new Sort { Key = "phone", Name = "Phone", Icon = "phone", Worth = 140, Big = 0.3f },
            new Sort { Key = "watch", Name = "Watch", Icon = "watch", Worth = 260, Big = 0.1f },
            new Sort { Key = "necklace", Name = "Necklace", Icon = "necklace", Worth = 480, Big = 0.1f },
            new Sort { Key = "jewelry", Name = "Jewelry box", Icon = "gem", Worth = 1150, Big = 1 },
            new Sort { Key = "laptop", Name = "Laptop", Icon = "laptop", Worth = 520, Big = 1.2f },
            new Sort { Key = "console", Name = "Game console", Icon = "console", Worth = 240, Big = 1.4f },
            new Sort { Key = "silver", Name = "Silverware", Icon = "silver", Worth = 380, Big = 1 },
            new Sort { Key = "tv", Name = "Television", Icon = "tv", Worth = 620, Big = 9, Two = true },
            new Sort { Key = "painting", Name = "Painting", Icon = "painting", Worth = 1600, Big = 9, Two = true },
            new Sort { Key = "tools", Name = "Power tools", Icon = "drill", Worth = 210, Big = 2 },
            new Sort { Key = "cash", Name = "Cash", Icon = "wallet", Worth = 1, Big = 0.1f },
            new Sort { Key = "bag", Name = "Bag of cash", Icon = "moneybag", Worth = 1, Big = 0.1f },
        };
        public static int Index(string key) => System.Array.FindIndex(All, s => s.Key == key);

        public static readonly List<Haul> Live = new List<Haul>();
        public Sort Kind; public int Cash; public object House; public System.Action Lifted;
        void OnEnable() => Live.Add(this);
        void OnDisable() => Live.Remove(this);

        static readonly Dictionary<string, GameObject> moulds = new Dictionary<string, GameObject>();

        public static Haul Make(Transform parent, string key, Vector3 at, float yaw, int cash = 0)
        {
            if (!moulds.TryGetValue(key, out var mould) || mould == null) { mould = Shape(key); mould.SetActive(false); mould.hideFlags = HideFlags.HideInHierarchy; foreach (var f in mould.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null) f.sharedMesh.name = "Haul"; moulds[key] = mould;      // its own name: a room that's taken down frees the shapes named as the room's
                }
            var go = Instantiate(mould, parent, false); go.name = All[Index(key)].Name; go.hideFlags = HideFlags.None; go.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); go.SetActive(true);
            var s = go.AddComponent<Haul>(); s.Kind = All[Index(key)]; s.Cash = cash; return s;
        }

        // Standing on y = 0, front toward +z.
        static GameObject Shape(string key)
        {
            Vector3 V(float x, float y, float z) => new Vector3(x, y, z); Material Pt(string hex, float shine = 0.4f) => Shapes.Mat(Shapes.Hex(hex), shine);
            var k = new Kit(); var steel = Surf.Get("brushed", "#A9AFB5") ?? Pt("#A9AFB5", 0.75f); var gold = Pt("#D9AE4E", 0.9f); var black = Pt("#15171A", 0.75f); var leather = Surf.Get("leather", "#4A2E1E") ?? Pt("#4A2E1E"); var none = Quaternion.identity;
            void B(Material m, float x, float y, float z, float w, float h, float d, float turn = 0) => k.Box(m, V(x, y, z), V(w, h, d), Quaternion.Euler(0, turn, 0), Vector2.one, true, true);
            void Bent(Material m, float x, float y, float z, float w, float h, float d, Quaternion q) => k.Box(m, V(x, y, z), V(w, h, d), q, Vector2.one, true, true);
            switch (key)
            {
                case "phone": B(Pt("#2A2D33", 0.8f), 0, 0.0045f, 0, 0.074f, 0.009f, 0.152f); B(black, 0, 0.0095f, 0, 0.068f, 0.001f, 0.144f); B(Pt("#C5CBD2", 0.9f), 0.038f, 0.0045f, 0.03f, 0.0015f, 0.004f, 0.022f); break;
                case "watch":
                    for (int i = 0; i < 18; i++) { float a = i / 18f * Mathf.PI * 2; if (Mathf.Abs(a - Mathf.PI / 2) < 0.4f) continue; Bent(i % 2 == 0 ? steel : gold, Mathf.Cos(a) * 0.029f, 0.029f + Mathf.Sin(a) * 0.026f, 0, 0.0035f, 0.0098f, 0.019f, Quaternion.Euler(0, 0, a * Mathf.Rad2Deg)); }
                    k.Tube(gold, V(0, 0.051f, 0), V(0, 0.0595f, 0), 0.0198f, 28); k.Tube(Pt("#12305A", 0.8f), V(0, 0.0594f, 0), V(0, 0.0599f, 0), 0.0165f, 28); B(Pt("#F5F1E4", 0.6f), 0, 0.0602f, 0.0045f, 0.0014f, 0.0006f, 0.011f); B(Pt("#F5F1E4", 0.6f), 0.0035f, 0.0602f, 0, 0.008f, 0.0006f, 0.0013f); break;
                case "necklace":
                    for (int i = 0; i < 40; i++) { float a = i / 40f * Mathf.PI * 2; var p = V(Mathf.Cos(a) * 0.07f, 0.004f, Mathf.Sin(a) * 0.09f + (Mathf.Abs(a - Mathf.PI * 1.5f) < 0.5f ? -0.012f : 0)); k.Dome(gold, p - Vector3.up * 0.003f, 0.0042f, 0.0065f, 8, 3); }
                    k.Tube(gold, V(0, 0.002f, -0.112f), V(0, 0.007f, -0.112f), 0.013f, 20); k.Dome(Pt("#1F9D6B", 0.95f), V(0, 0.007f, -0.112f), 0.0095f, 0.006f, 12, 4); break;
                case "jewelry":
                    B(Surf.Get("timber", "#5B2F1E") ?? Pt("#5B2F1E"), 0, 0.055f, 0, 0.24f, 0.11f, 0.16f); B(Pt("#7A1E35", 0.2f), 0, 0.111f, 0, 0.215f, 0.004f, 0.135f); Bent(Surf.Get("timber", "#5B2F1E") ?? Pt("#5B2F1E"), 0, 0.185f, -0.103f, 0.24f, 0.022f, 0.16f, Quaternion.Euler(-70, 0, 0)); Bent(Pt("#C9D7E0", 0.97f), 0, 0.186f, -0.09f, 0.2f, 0.002f, 0.12f, Quaternion.Euler(-70, 0, 0));
                    B(gold, 0, 0.06f, 0.081f, 0.03f, 0.03f, 0.004f); for (int i = 0; i < 9; i++) k.Dome(i % 3 == 0 ? Pt("#D23B57", 0.95f) : i % 3 == 1 ? gold : Pt("#EDEFF3", 0.95f), V(-0.085f + i % 5 * 0.042f, 0.112f, -0.03f + i / 5 * 0.055f), 0.0105f, 0.015f, 10, 3); break;
                case "laptop": B(Pt("#B9BEC4", 0.7f), 0, 0.008f, 0, 0.33f, 0.016f, 0.23f); B(black, 0, 0.0165f, -0.018f, 0.28f, 0.001f, 0.11f); B(Pt("#A6ABB1", 0.7f), 0, 0.0165f, 0.075f, 0.1f, 0.001f, 0.06f); Bent(Pt("#B9BEC4", 0.7f), 0, 0.115f, -0.148f, 0.33f, 0.215f, 0.007f, Quaternion.Euler(-14, 0, 0)); Bent(Shapes.Glow(Shapes.Hex("#6FA6D6")), 0, 0.116f, -0.1435f, 0.31f, 0.19f, 0.001f, Quaternion.Euler(-14, 0, 0)); break;
                case "console": B(black, 0, 0.035f, 0, 0.3f, 0.07f, 0.24f); B(Pt("#2C3036", 0.5f), 0, 0.071f, 0, 0.29f, 0.002f, 0.23f); B(Shapes.Glow(Shapes.Hex("#4FD1FF")), 0, 0.05f, 0.1205f, 0.18f, 0.003f, 0.001f); B(Pt("#ECEEF0", 0.6f), 0.02f, 0.085f, 0.03f, 0.13f, 0.026f, 0.05f, 20); foreach (float s in new[] { -1f, 1f }) k.Dome(Pt("#ECEEF0", 0.6f), V(0.02f + s * 0.06f, 0.072f, 0.05f), 0.026f, 0.035f, 12, 4); break;
                case "silver":
                    B(Surf.Get("timber", "#3B2219") ?? Pt("#3B2219"), 0, 0.03f, 0, 0.36f, 0.06f, 0.24f); B(Pt("#28407A", 0.15f), 0, 0.0605f, 0, 0.34f, 0.002f, 0.22f); for (int i = 0; i < 12; i++) { float x = -0.145f + i * 0.0265f; B(steel, x, 0.064f, 0.02f, 0.006f, 0.003f, 0.13f); if (i % 3 == 2) k.Dome(steel, V(x, 0.062f, -0.06f), 0.012f, 0.006f, 12, 3); else B(steel, x, 0.064f, -0.06f, 0.0125f, 0.002f, 0.045f); } break;
                case "tv": B(black, 0, 0.42f, 0, 1.22f, 0.7f, 0.035f); B(Pt("#05070A", 0.96f), 0, 0.422f, 0.018f, 1.19f, 0.67f, 0.002f); foreach (float s in new[] { -1f, 1f }) { B(black, s * 0.4f, 0.04f, 0, 0.03f, 0.08f, 0.02f); B(black, s * 0.4f, 0.006f, 0, 0.03f, 0.012f, 0.24f); } break;
                case "painting":
                    B(gold, 0, 0.36f, 0, 0.92f, 0.72f, 0.035f); B(Surf.Get("timber", "#3A2416") ?? Pt("#3A2416"), 0, 0.36f, 0.012f, 0.84f, 0.64f, 0.02f); B(Pt("#8FB7C9", 0.25f), 0, 0.44f, 0.0225f, 0.78f, 0.42f, 0.002f); B(Pt("#3F6B4A", 0.25f), 0, 0.2f, 0.0228f, 0.78f, 0.24f, 0.002f); B(Pt("#E9D9A6", 0.25f), 0.16f, 0.52f, 0.0232f, 0.1f, 0.1f, 0.002f, 0);
                    for (int i = 0; i < 9; i++) B(Pt(i % 2 == 0 ? "#2E4F38" : "#547F52", 0.25f), -0.36f + i * 0.09f, 0.31f + i % 3 * 0.018f, 0.0236f, 0.075f, 0.09f + i % 4 * 0.02f, 0.002f); B(Pt("#B4482F", 0.25f), -0.14f, 0.26f, 0.0245f, 0.12f, 0.08f, 0.002f); break;
                case "tools": B(Pt("#E0A11E", 0.4f), 0, 0.12f, 0, 0.4f, 0.24f, 0.2f); B(black, 0, 0.19f, 0, 0.405f, 0.02f, 0.205f); B(black, 0, 0.29f, 0, 0.18f, 0.025f, 0.03f); foreach (float s in new[] { -1f, 1f }) { B(black, s * 0.085f, 0.265f, 0, 0.02f, 0.06f, 0.03f); B(steel, s * 0.12f, 0.19f, 0.104f, 0.04f, 0.05f, 0.008f); } break;
                case "cash":
                    B(leather, 0, 0.011f, 0, 0.115f, 0.022f, 0.09f); B(Pt("#8FA37E", 0.2f), 0.004f, 0.012f, 0.046f, 0.1f, 0.012f, 0.012f); break;
                default:
                    // A paper bag with bills sticking out of the top.
                    B(Surf.Get("weave", "#8A6A44") ?? Pt("#8A6A44"), 0, 0.12f, 0, 0.26f, 0.24f, 0.17f); for (int i = 0; i < 6; i++) Bent(Pt(i % 2 == 0 ? "#8FA37E" : "#A9B896", 0.2f), -0.09f + i * 0.035f, 0.245f, -0.03f + i % 3 * 0.03f, 0.07f, 0.075f, 0.013f, Quaternion.Euler(8 * (i % 3 - 1), i * 23, 10 * (i % 2 * 2 - 1))); break;
            }
            return k.Build(null, "Haul " + key, true);
        }
    }

    /// Somebody who stands behind a till.
    public class Keeper : MonoBehaviour
    {
        public static readonly List<Keeper> Live = new List<Keeper>();
        public bool Bank;
        void OnEnable() => Live.Add(this);
        void OnDisable() => Live.Remove(this);
        public static void On(Avatar a, bool bank = false) { if (a != null && !a.TryGetComponent<Keeper>(out _)) a.gameObject.AddComponent<Keeper>().Bank = bank; }
    }
}
