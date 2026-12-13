using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Guns, armor and ammo for the after-dark life: made-up models, stats, toy-like models
    /// built from shapes, and gunshot sounds made on the fly. Action-movie style: no blood.
    public static class Arms
    {
        public class Gun
        {
            public string Name, Kind, Blurb;
            public int Price, Damage, Mag, Ammo;      // Ammo: 0 pistol, 1 SMG, 2 shells, 3 rifle
            public float Rate, Range, Accuracy;       // seconds between shots, meters, 0..1
            public bool Auto, Street;
            public string Color;
        }

        public static readonly Gun[] Guns =
        {
            new Gun { Name = "Ranger 9", Kind = "Pistol", Blurb = "Light, reliable, holds 12.", Price = 450, Damage = 22, Mag = 12, Ammo = 0, Rate = 0.26f, Range = 16, Accuracy = 0.74f, Color = "#2B2D33" },
            new Gun { Name = "Brute .45", Kind = "Pistol", Blurb = "Heavy hitter. Kicks hard.", Price = 780, Damage = 34, Mag = 8, Ammo = 0, Rate = 0.38f, Range = 17, Accuracy = 0.7f, Color = "#5A5F68" },
            new Gun { Name = "Hornet SMG", Kind = "SMG", Blurb = "Sprays fast up close.", Price = 1850, Damage = 13, Mag = 30, Ammo = 1, Rate = 0.085f, Range = 14, Accuracy = 0.56f, Auto = true, Color = "#23262C" },
            new Gun { Name = "Thunder Pump", Kind = "Shotgun", Blurb = "Ends arguments at short range.", Price = 1250, Damage = 72, Mag = 6, Ammo = 2, Rate = 0.85f, Range = 9, Accuracy = 0.86f, Color = "#3A2E26" },
            new Gun { Name = "Longhaul Rifle", Kind = "Rifle", Blurb = "Reaches across the street.", Price = 2700, Damage = 38, Mag = 20, Ammo = 3, Rate = 0.15f, Range = 27, Accuracy = 0.8f, Auto = true, Color = "#3E4535" },
            new Gun { Name = "Alley Special", Kind = "Street pistol", Blurb = "No paperwork. No questions.", Price = 300, Damage = 20, Mag = 10, Ammo = 0, Rate = 0.3f, Range = 14, Accuracy = 0.62f, Street = true, Color = "#6B5444" },
            new Gun { Name = "Back-room SMG", Kind = "Street SMG", Blurb = "Taped grip, filed numbers.", Price = 1200, Damage = 12, Mag = 25, Ammo = 1, Rate = 0.095f, Range = 13, Accuracy = 0.5f, Auto = true, Street = true, Color = "#4A4038" },
        };

        public static readonly (string name, int box, int price, string color)[] Ammo =
        {
            ("Pistol rounds", 24, 40, "#F2C14E"),
            ("SMG rounds", 60, 70, "#4FA3FF"),
            ("Shotgun shells", 12, 45, "#E8574A"),
            ("Rifle rounds", 40, 85, "#5BAA6E"),
        };

        public static readonly (string name, int max, int price, string color, string blurb)[] Armor =
        {
            ("None", 0, 0, "#000000", ""),
            ("Street vest", 50, 600, "#8A7A5A", "Soft vest under a jacket. Stops a few rounds."),
            ("Tactical vest", 100, 1500, "#2A2D33", "Plates front and back. Shrugs off a firefight."),
        };

        public const int PermitPrice = 150, MedkitPrice = 120, RangePrice = 25;

        // ---------- Models ----------

        /// A toy-like gun built from rounded shapes, barrel along +Z, grip at the origin.
        /// Its "Muzzle" child marks where the flash comes out.
        public static GameObject Make(Transform parent, int gun, float scale = 1)
        {
            var g = Guns[Mathf.Clamp(gun, 0, Guns.Length - 1)];
            var go = new GameObject("Gun " + g.Name);
            go.transform.SetParent(parent, false);
            var t = go.transform;
            var metal = Shapes.Mat(Shapes.Hex(g.Color), 0.55f);
            var dark = Shapes.Mat(Shapes.Hex("#17181C"), 0.4f);
            var wood = Shapes.Mat(Shapes.Hex("#8A5A34"), 0.35f);
            var tape = Shapes.Mat(Shapes.Hex("#C9B27A"), 0.15f);
            Vector3 muzzle;
            switch (gun)
            {
                case 2: case 6:   // SMG
                    Shapes.RoundedBox(t, new Vector3(0, 0.05f, 0.09f), new Vector3(0.05f, 0.075f, 0.27f), metal, "Body", false, 0.012f);
                    Shapes.RoundedBox(t, new Vector3(0, -0.04f, 0.13f), new Vector3(0.032f, 0.15f, 0.045f), dark, "Mag", false, 0.008f);
                    Shapes.RoundedBox(t, new Vector3(0, -0.03f, 0.0f), new Vector3(0.035f, 0.1f, 0.045f), gun == 6 ? tape : dark, "Grip", false, 0.01f);
                    Bar(t, new Vector3(0, 0.06f, 0.27f), 0.018f, 0.1f, dark);
                    Shapes.RoundedBox(t, new Vector3(0, 0.05f, -0.1f), new Vector3(0.02f, 0.035f, 0.12f), dark, "Stock", false, 0.008f);
                    muzzle = new Vector3(0, 0.06f, 0.33f);
                    break;
                case 3:           // shotgun
                    Bar(t, new Vector3(0, 0.07f, 0.24f), 0.03f, 0.5f, metal);
                    Bar(t, new Vector3(0, 0.035f, 0.2f), 0.026f, 0.36f, dark);
                    Shapes.RoundedBox(t, new Vector3(0, 0.035f, 0.26f), new Vector3(0.05f, 0.05f, 0.14f), wood, "Pump", false, 0.015f);
                    Shapes.RoundedBox(t, new Vector3(0, 0.05f, 0.0f), new Vector3(0.05f, 0.07f, 0.12f), metal, "Receiver", false, 0.012f);
                    Shapes.RoundedBox(t, new Vector3(0, 0.0f, -0.17f), new Vector3(0.045f, 0.1f, 0.26f), wood, "Stock", false, 0.02f);
                    muzzle = new Vector3(0, 0.07f, 0.5f);
                    break;
                case 4:           // rifle
                    Shapes.RoundedBox(t, new Vector3(0, 0.05f, 0.08f), new Vector3(0.05f, 0.08f, 0.32f), metal, "Body", false, 0.012f);
                    Bar(t, new Vector3(0, 0.06f, 0.36f), 0.02f, 0.26f, dark);
                    Bar(t, new Vector3(0, 0.13f, 0.08f), 0.035f, 0.16f, dark);
                    Shapes.RoundedBox(t, new Vector3(0, -0.05f, 0.13f), new Vector3(0.032f, 0.14f, 0.05f), dark, "Mag", false, 0.008f);
                    Shapes.RoundedBox(t, new Vector3(0, -0.03f, 0.0f), new Vector3(0.035f, 0.1f, 0.045f), dark, "Grip", false, 0.01f);
                    Shapes.RoundedBox(t, new Vector3(0, 0.03f, -0.17f), new Vector3(0.045f, 0.09f, 0.2f), metal, "Stock", false, 0.015f);
                    muzzle = new Vector3(0, 0.06f, 0.5f);
                    break;
                default:          // pistols
                    bool heavy = gun == 1;
                    Shapes.RoundedBox(t, new Vector3(0, 0.055f, 0.07f), new Vector3(0.034f, heavy ? 0.048f : 0.042f, heavy ? 0.22f : 0.19f), metal, "Slide", false, 0.01f);
                    var grip = Shapes.RoundedBox(t, new Vector3(0, -0.01f, 0.0f), new Vector3(0.032f, 0.115f, 0.048f), gun == 5 ? tape : dark, "Grip", false, 0.01f);
                    grip.transform.localRotation = Quaternion.Euler(-14, 0, 0);
                    Shapes.RoundedBox(t, new Vector3(0, 0.01f, 0.055f), new Vector3(0.012f, 0.03f, 0.05f), dark, "Guard", false, 0.005f);
                    muzzle = new Vector3(0, 0.06f, heavy ? 0.19f : 0.17f);
                    break;
            }
            var m = new GameObject("Muzzle").transform;
            m.SetParent(t, false);
            m.localPosition = muzzle;
            t.localScale = Vector3.one * scale;
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            return go;
        }

        static void Bar(Transform t, Vector3 at, float thick, float length, Material m)
        {
            var c = Shapes.Cylinder(t, at, new Vector3(thick, length / 2, thick), m, "Barrel");
            c.transform.localRotation = Quaternion.Euler(90, 0, 0);
        }

        /// A vest worn over the chest: soft tan, or black with plate pouches.
        public static GameObject Vest(Transform parent, int kind)
        {
            var go = new GameObject("Vest");
            go.transform.SetParent(parent, false);
            var m = Shapes.Mat(Shapes.Hex(Armor[kind].color), 0.25f);
            Shapes.RoundedBox(go.transform, Vector3.zero, new Vector3(0.44f, 0.46f, 0.3f), m, "Vest", false, 0.08f);
            if (kind == 2)
            {
                var pouch = Shapes.Mat(Shapes.Hex("#3A3E46"), 0.2f);
                for (int i = 0; i < 3; i++) Shapes.RoundedBox(go.transform, new Vector3(-0.12f + i * 0.12f, -0.1f, 0.16f), new Vector3(0.1f, 0.12f, 0.05f), pouch, "Pouch", false, 0.02f);
                Shapes.RoundedBox(go.transform, new Vector3(0, 0.14f, 0.155f), new Vector3(0.26f, 0.06f, 0.02f), Shapes.Mat(Shapes.Hex("#E8E4DC"), 0.3f), "Tag", false, 0.01f);
            }
            return go;
        }

        // ---------- Sounds ----------

        static readonly Dictionary<string, AudioClip> sounds = new Dictionary<string, AudioClip>();

        /// Gunshots, shells and clicks made from noise and a low thump, so no sound files are needed.
        public static AudioClip Sound(string kind)
        {
            if (sounds.TryGetValue(kind, out var found)) return found;
            const int rate = 44100;
            float len = kind == "shotgun" ? 0.55f : kind == "rifle" ? 0.42f : kind == "reload" ? 0.32f : kind == "ricochet" ? 0.3f : kind == "empty" ? 0.08f : 0.34f;
            var data = new float[(int)(rate * len)];
            var rng = new System.Random(kind.GetHashCode());
            float lp = 0;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)rate;
                float noise = (float)(rng.NextDouble() * 2 - 1);
                float v;
                switch (kind)
                {
                    case "reload":
                        v = (Click(t, 0.02f) + Click(t, 0.2f) * 1.2f) * noise * 0.6f;
                        break;
                    case "empty":
                        v = Click(t, 0.005f) * noise * 0.5f;
                        break;
                    case "ricochet":
                        v = Mathf.Sin(2 * Mathf.PI * Mathf.Lerp(2600, 900, t / len) * t) * Mathf.Exp(-t * 9) * 0.35f + noise * Mathf.Exp(-t * 60) * 0.3f;
                        break;
                    default:
                        float body = kind == "shotgun" ? 9 : kind == "smg" ? 26 : kind == "rifle" ? 14 : 18;
                        float thumpHz = kind == "shotgun" ? 52 : kind == "rifle" ? 70 : 85;
                        lp += (noise - lp) * (kind == "rifle" ? 0.55f : 0.32f);     // soften the hiss
                        float crack = noise * Mathf.Exp(-t * 140) * 0.9f;
                        float boom = lp * Mathf.Exp(-t * body) * 0.85f;
                        float thump = Mathf.Sin(2 * Mathf.PI * thumpHz * t * (1 - t)) * Mathf.Exp(-t * (body * 0.7f)) * 0.8f;
                        v = crack + boom + thump;
                        break;
                }
                data[i] = Mathf.Clamp(v, -1, 1);
            }
            var clip = AudioClip.Create("arms_" + kind, data.Length, 1, rate, false);
            clip.SetData(data, 0);
            sounds[kind] = clip;
            return clip;
        }

        static float Click(float t, float at) => t >= at && t < at + 0.025f ? Mathf.Exp(-(t - at) * 220) : 0;

        public static string ShotSound(int gun) => gun == 3 ? "shotgun" : gun == 4 ? "rifle" : Guns[gun].Auto ? "smg" : "pistol";
    }

    /// Keeps a held gun in someone's hand, pointing the way they face, whatever the arm is doing.
    public class GunHold : MonoBehaviour
    {
        public Transform Hand, Owner;
        public float Pitch;
        public Vector3 Offset = new Vector3(0, -0.02f, 0.04f);

        void LateUpdate()
        {
            if (Hand == null || Owner == null) return;
            var yaw = Quaternion.Euler(Pitch, Owner.eulerAngles.y, 0);
            transform.SetPositionAndRotation(Hand.position + yaw * Offset, yaw);
        }
    }
}
