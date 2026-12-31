using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Guns, armor and ammo for the after-dark life: real guns by type with their stats,
    /// models (Resources/Packs/Guns), and gunshot recordings (Resources/PocketPet/Audio/guns).
    public static class Arms
    {
        public class Gun
        {
            public string Key, Name, Kind, Caliber, From, Blurb;   // Key names the model, the photos and the render
            public int Type;                          // index into Types
            public int Price, Damage, Mag, Ammo;      // Ammo: 0 pistol, 1 SMG, 2 shells, 3 rifle
            public float Rate, Range, Accuracy;       // seconds between shots, meters, 0..1
            public bool Auto, Street, Sniper;
            public bool Long => Type >= Smg;          // held in two hands
            // What the parts on it do (GunKit.cs): 1 is as it came.
            public float KickBy = 1, Hip = 1, Aimed = 1, Hands = 1;
            public bool Legs;                         // hardly kicks rested on its legs
            public Gun Copy() => (Gun)MemberwiseClone();
        }

        public const int Pistol = 0, Revolver = 1, Smg = 2, Shotgun = 3, Rifle = 4, SniperRifle = 5, Lmg = 6;
        /// The kinds of guns, each with the gun whose picture stands for it.
        public static readonly (string name, string one, string face)[] Types =
        {
            ("Pistols", "Pistol", "glock17"), ("Revolvers", "Revolver", "python357"), ("SMGs", "SMG", "mp5"), ("Shotguns", "Shotgun", "rem870"),
            ("Rifles", "Rifle", "ak47"), ("Snipers", "Sniper rifle", "awm"), ("Machine guns", "Machine gun", "m249"),
        };

        static Gun G(string key, string name, int type, string caliber, string from, int price, int damage, int mag, float rate, float range, float accuracy, string blurb, bool auto = false, bool street = false) => new Gun
        {
            Key = key, Name = name, Type = type, Kind = (street ? "Street " + Types[type].one.ToLowerInvariant() : Types[type].one), Caliber = caliber, From = from, Price = price, Damage = damage, Mag = mag,
            Rate = rate, Range = range, Accuracy = accuracy, Blurb = blurb, Auto = auto, Street = street, Sniper = type == SniperRifle, Ammo = type <= Revolver ? 0 : type == Smg ? 1 : type == Shotgun ? 2 : 3,
        };

        /// Saves remember guns by their place in this list, so only ever add to the end.
        public static readonly Gun[] Guns =
        {
            G("glock17", "Glock 17", Pistol, "9x19mm", "Austria", 450, 22, 17, 0.26f, 16, 0.74f, "Light, reliable, holds 17."),
            G("m1911", "Colt M1911A1", Pistol, ".45 ACP", "USA", 780, 34, 7, 0.38f, 17, 0.7f, "The old .45. Hits heavy, kicks hard."),
            G("mp5", "H&K MP5", Smg, "9x19mm", "Germany", 1850, 14, 30, 0.085f, 15, 0.6f, "Smooth, quick and easy to keep on target.", true),
            G("rem870", "Remington 870", Shotgun, "12 gauge", "USA", 1250, 72, 6, 0.85f, 9, 0.86f, "Pump action. Ends arguments at short range."),
            G("m4a1", "Colt M4A1", Rifle, "5.56x45mm", "USA", 2700, 38, 30, 0.15f, 27, 0.8f, "Red dot, rails and a foregrip. Reaches across the street.", true),
            G("makarov", "Makarov PM", Pistol, "9x18mm", "Soviet Union", 300, 20, 8, 0.3f, 14, 0.64f, "Small, old and everywhere. No paperwork.", false, true),
            G("mac10", "MAC-10", Smg, ".45 ACP", "USA", 1200, 12, 32, 0.07f, 12, 0.46f, "Empties itself in a blink. Filed numbers.", true, true),
            G("rem700", "Remington 700", SniperRifle, ".308 Win", "USA", 4200, 95, 5, 1.25f, 40, 0.9f, "Bolt action, five rounds, a Scout 3-8x scope in the box."),
            G("mosin", "Mosin-Nagant 91/30", SniperRifle, "7.62x54mmR", "Soviet Union", 3400, 92, 5, 1.35f, 38, 0.86f, "Wartime sniper with a Scout 3-8x scope and no paperwork.", false, true),

            G("m9", "Beretta 92FS", Pistol, "9x19mm", "Italy", 650, 23, 15, 0.25f, 17, 0.77f, "Open slide, soft recoil, movie star."),
            G("p226", "SIG Sauer P226", Pistol, "9x19mm", "Switzerland / Germany", 950, 24, 15, 0.25f, 18, 0.81f, "The accurate one. Built like a safe."),
            G("usp45", "H&K USP .45", Pistol, ".45 ACP", "Germany", 1000, 33, 12, 0.33f, 17, 0.76f, "Twelve rounds of .45 in a tough frame."),
            G("cz75", "CZ 75", Pistol, "9x19mm", "Czechoslovakia", 700, 23, 15, 0.24f, 17, 0.79f, "Sits low in the hand and points itself."),
            G("deagle", "Desert Eagle .50", Pistol, ".50 AE", "USA / Israel", 2100, 58, 7, 0.52f, 19, 0.66f, "Huge, chrome and very loud."),
            G("hipower", "Browning Hi-Power", Pistol, "9x19mm", "Belgium", 800, 22, 13, 0.26f, 16, 0.76f, "A 1930s classic that still works."),
            G("ppk", "Walther PPK", Pistol, ".380 ACP", "Germany", 620, 18, 6, 0.24f, 13, 0.75f, "Slips under a dinner jacket."),
            G("fiveseven", "FN Five-seveN", Pistol, "5.7x28mm", "Belgium", 1350, 25, 20, 0.22f, 20, 0.82f, "Twenty small, very fast rounds."),
            G("mp9", "S&W M&P9", Pistol, "9x19mm", "USA", 560, 22, 17, 0.25f, 16, 0.77f, "Everyday carry with a good trigger."),
            G("luger", "Luger P08", Pistol, "9x19mm", "Germany", 1900, 22, 8, 0.28f, 16, 0.78f, "Toggle action. A collector's piece that shoots."),

            G("python357", "Colt Python", Revolver, ".357 Magnum", "USA", 1700, 46, 6, 0.46f, 19, 0.82f, "Royal blue steel and the smoothest trigger made."),
            G("model29", "S&W Model 29", Revolver, ".44 Magnum", "USA", 1500, 56, 6, 0.55f, 20, 0.77f, "Do you feel lucky?"),
            G("saa", "Colt Single Action Army", Revolver, ".45 Colt", "USA", 1650, 40, 6, 0.6f, 17, 0.75f, "The cowboy gun. Cock it, fire it, spin it."),
            G("model10", "S&W Model 10", Revolver, ".38 Special", "USA", 420, 26, 6, 0.4f, 15, 0.77f, "The old police revolver. Never jams."),

            G("uzi", "Uzi", Smg, "9x19mm", "Israel", 1500, 14, 32, 0.1f, 14, 0.58f, "Heavy, steady and simple.", true),
            G("p90", "FN P90", Smg, "5.7x28mm", "Belgium", 3300, 15, 50, 0.067f, 18, 0.66f, "Fifty rounds lying on top. Barely moves.", true),
            G("ump45", "H&K UMP45", Smg, ".45 ACP", "Germany", 2100, 20, 25, 0.105f, 16, 0.63f, "Slow and hard-hitting.", true),
            G("thompson", "Thompson M1928", Smg, ".45 ACP", "USA", 3800, 18, 50, 0.086f, 15, 0.57f, "The drum. The violin case. The Chicago typewriter.", true),
            G("mp7", "H&K MP7", Smg, "4.6x30mm", "Germany", 2900, 14, 40, 0.063f, 17, 0.67f, "Tiny, fast, forty rounds.", true),
            G("scorpion", "Skorpion vz. 61", Smg, ".32 ACP", "Czechoslovakia", 950, 11, 20, 0.07f, 12, 0.55f, "Fits under a coat. Vic knows a guy.", true, true),

            G("moss500", "Mossberg 500", Shotgun, "12 gauge", "USA", 1050, 70, 6, 0.8f, 9, 0.85f, "All black, no nonsense pump."),
            G("benelli_m4", "Benelli M4", Shotgun, "12 gauge", "Italy", 2600, 70, 7, 0.36f, 11, 0.86f, "Semi-auto. As fast as you can pull."),
            G("spas12", "Franchi SPAS-12", Shotgun, "12 gauge", "Italy", 2900, 74, 8, 0.42f, 10, 0.84f, "The scary one from every action movie."),
            G("doublebarrel", "Sawn-off double barrel", Shotgun, "12 gauge", "Belgium", 700, 92, 2, 0.35f, 6, 0.88f, "Two shots, very close, no questions.", false, true),
            G("saiga12", "Saiga-12", Shotgun, "12 gauge", "Russia", 2300, 66, 8, 0.3f, 10, 0.8f, "An AK that eats shotgun shells."),

            G("m16a2", "Colt M16A2", Rifle, "5.56x45mm", "USA", 2500, 39, 30, 0.16f, 30, 0.84f, "Long barrel, carry handle, very accurate.", true),
            G("scarh", "FN SCAR-H", Rifle, "7.62x51mm", "Belgium / USA", 4600, 50, 20, 0.17f, 31, 0.82f, "Desert tan and full power.", true),
            G("ak47", "AK-47", Rifle, "7.62x39mm", "Soviet Union", 1900, 43, 30, 0.16f, 25, 0.7f, "Wood, steel and it never stops.", true, true),
            G("galil", "IMI Galil", Rifle, "5.56x45mm", "Israel", 2400, 38, 35, 0.15f, 26, 0.77f, "AK insides, folding stock, bottle opener.", true),
            G("g36", "H&K G36", Rifle, "5.56x45mm", "Germany", 3100, 38, 30, 0.14f, 28, 0.82f, "Light, with an optic in the carry handle.", true),
            G("aug", "Steyr AUG", Rifle, "5.56x45mm", "Austria", 3200, 38, 30, 0.145f, 29, 0.84f, "Green bullpup with its own scope.", true),
            G("famas", "FAMAS F1", Rifle, "5.56x45mm", "France", 2800, 36, 25, 0.11f, 26, 0.77f, "The French bugle. Fires very fast.", true),
            G("fal", "FN FAL", Rifle, "7.62x51mm", "Belgium", 3000, 52, 20, 0.2f, 31, 0.8f, "The right arm of the free world.", true),
            G("g3", "H&K G3", Rifle, "7.62x51mm", "Germany", 2900, 50, 20, 0.19f, 30, 0.79f, "Big rounds, big kick.", true),
            G("m14", "M14", Rifle, "7.62x51mm", "USA", 2700, 52, 20, 0.22f, 32, 0.83f, "Walnut stock, full-size rounds.", true),
            G("garand", "M1 Garand", Rifle, ".30-06", "USA", 2200, 56, 8, 0.32f, 32, 0.85f, "Eight rounds, then the ping."),
            G("sks", "SKS", Rifle, "7.62x39mm", "Soviet Union", 900, 42, 10, 0.3f, 26, 0.78f, "Cheap, wooden and dependable."),
            G("win94", "Winchester 1894", Rifle, ".30-30 Win", "USA", 1200, 58, 7, 0.75f, 25, 0.8f, "Lever action, straight out of a western."),

            G("barrett", "Barrett M82", SniperRifle, ".50 BMG", "USA", 14500, 160, 10, 1.0f, 60, 0.88f, "Semi-auto fifty. Nothing hits harder."),
            G("awm", "Accuracy International AWM", SniperRifle, ".338 Lapua", "UK", 9800, 130, 5, 1.3f, 55, 0.95f, "Record-setting long shots. The finest bolt gun here."),
            G("svd", "Dragunov SVD", SniperRifle, "7.62x54mmR", "Soviet Union", 5600, 88, 10, 0.7f, 44, 0.87f, "Semi-auto, ten rounds, skeleton stock."),

            G("m249", "FN M249 SAW", Lmg, "5.56x45mm", "Belgium / USA", 7800, 36, 200, 0.085f, 30, 0.62f, "Two hundred rounds in the box.", true),
            G("m60", "M60", Lmg, "7.62x51mm", "USA", 8600, 48, 100, 0.11f, 32, 0.6f, "Belt over the arm, no shirt required.", true),
            G("pkm", "PKM", Lmg, "7.62x54mmR", "Soviet Union", 7200, 47, 100, 0.095f, 31, 0.6f, "A hundred-round box and no paperwork.", true, true),
            G("rpk", "RPK", Lmg, "7.62x39mm", "Soviet Union", 3900, 43, 40, 0.1f, 29, 0.68f, "A longer, heavier AK on legs.", true, true),
        };

        public const int Hawkeye = 7, Ghost = 8;

        public static List<int> OfType(int type, bool street)
        {
            var list = new List<int>();
            for (int i = 0; i < Guns.Length; i++) if (Guns[i].Type == type && Guns[i].Street == street) list.Add(i);
            list.Sort((x, y) => Guns[x].Price.CompareTo(Guns[y].Price));
            return list;
        }

        public static float ReloadTime(int gun)
        {
            switch (Guns[gun].Type) { case Shotgun: return 1.6f; case Rifle: return 1.4f; case SniperRifle: return 1.8f; case Lmg: return 2.6f; case Revolver: return 1.5f; default: return 1.1f; }
        }

        /// Scopes for the sniper rifles. Zoom steps, how much the view sways, how long you can
        /// hold your breath, and what the glass shows you.
        public class Scope
        {
            public string Name, Blurb;
            public int Price;
            public float[] Zooms;
            public float Sway, Breath;
            public bool MilDots, Rangefinder, Wind, NightVision, Ballistic;
        }

        public static readonly Scope[] Scopes =
        {
            null,
            new Scope { Name = "Scout 3-8x", Blurb = "Three zoom steps and a plain crosshair. Sways a lot. Comes with the rifle.", Price = 600, Zooms = new[] { 3f, 5f, 8f }, Sway = 0.36f, Breath = 3.5f },
            new Scope { Name = "Marksman 3-14x", Blurb = "Four zoom steps, mil-dots for leading, a wind gauge.", Price = 1800, Zooms = new[] { 3f, 6f, 10f, 14f }, Sway = 0.27f, Breath = 4.5f, MilDots = true, Wind = true },
            new Scope { Name = "Phantom 5-25x", Blurb = "The nice one: rangefinder, drop dot, night vision, steadiest glass.", Price = 4800, Zooms = new[] { 5f, 10f, 16f, 25f }, Sway = 0.16f, Breath = 6.5f, MilDots = true, Rangefinder = true, Wind = true, NightVision = true, Ballistic = true },
        };

        public const int SuppressorPrice = 950;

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

        static readonly Dictionary<string, Material> skins = new Dictionary<string, Material>();

        /// The real surface for each material name in the gun models (Tools/blender/guns/gunlib.py has the same list).
        internal static Material Skin(string name)
        {
            name = name.Replace(" (Instance)", "").Split('.')[0];
            if (skins.TryGetValue(name, out var m) && m != null) return m;
            string color = "#3A3B3E", map = "metal"; float metal = 0.55f, smooth = 0.5f;
            void Set(string c, float mt, float sm, string mp) { color = c; metal = mt; smooth = sm; map = mp; }
            switch (name)
            {
                case "Blued": Set("#2F3238", 0.8f, 0.7f, "metal"); break;
                case "Stainless": Set("#B9BBBE", 0.9f, 0.72f, "metal"); break;
                case "Nickel": Set("#D5D3CC", 0.9f, 0.86f, null); break;
                case "Worn": Set("#5E5F64", 0.75f, 0.58f, "metal"); break;
                case "Polymer": Set("#232427", 0, 0.4f, "polymer"); break;
                case "Olive": Set("#4A4F38", 0, 0.38f, "polymer"); break;
                case "Tan": Set("#9A8260", 0, 0.38f, "polymer"); break;
                case "TanMetal": Set("#8F7A5B", 0.3f, 0.48f, "metal"); break;
                case "Wood": Set("#5C361E", 0, 0.58f, "wood"); break;
                case "WoodRed": Set("#64301A", 0, 0.64f, "wood"); break;
                case "WoodPale": Set("#A9713E", 0, 0.55f, "wood"); break;
                case "Bakelite": Set("#47200F", 0, 0.7f, null); break;
                case "Smoke": Set("#33302C", 0, 0.82f, null); break;
                case "Rubber": Set("#121213", 0, 0.18f, "polymer"); break;
                case "Dark": Set("#050506", 0, 0.1f, null); break;
                case "Brass": Set("#C79A45", 0.9f, 0.75f, null); break;
                case "Lens": Set("#22406A", 0.5f, 0.95f, null); break;
                case "White": Set("#E9E9E4", 0, 0.5f, null); break;
                case "RedDot": Set("#C4261D", 0, 0.6f, null); break;
                // The knives.
                case "Steel": Set("#A9ACB1", 0.9f, 0.66f, "metal"); break;
                case "Edge": Set("#DADCDF", 0.95f, 0.88f, null); break;
                case "Black": Set("#17181A", 0.35f, 0.45f, "metal"); break;
                case "G10": Set("#26282B", 0, 0.3f, "polymer"); break;
                // Police caps and helmets.
                case "Navy": Set("#1B2338", 0, 0.12f, "polymer"); break;
                case "Patent": Set("#0B0C0E", 0, 0.86f, null); break;
                case "Shell": Set("#1D1F21", 0, 0.26f, "polymer"); break;
                case "ShellGreen": Set("#4A533A", 0, 0.2f, "polymer"); break;
                case "Web": Set("#17181A", 0, 0.08f, "polymer"); break;
                // The militia's head scarves (Tools/blender/military/scarf.py).
                case "ScarfSand": Set("#B5A98F", 0, 0.08f, "scarf"); break;
                case "ScarfBlack": Set("#5A574F", 0, 0.08f, "scarf"); break;
                case "ScarfRed": Set("#A83A32", 0, 0.08f, "scarf"); break;
                case "Bone": Set("#B9A583", 0, 0.52f, null); break;
            }
            m = new Material(Shapes.Mat(Shapes.Hex(color), smooth)) { name = name };
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
            var tex = map != null ? Resources.Load<Texture2D>("Packs/Guns/tex/" + map) : null;
            if (tex != null && m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            skins[name] = m;
            return m;
        }

        /// The real gun, modeled in Blender (Tools/blender/guns): barrel along +Z, the grip at the origin,
        /// true to size in meters. Its "Muzzle" child marks where the flash comes out.
        public static GameObject Make(Transform parent, int gun, float scale = 1)
        {
            gun = Mathf.Clamp(gun, 0, Guns.Length - 1);
            var g = Guns[gun];
            var go = new GameObject("Gun " + g.Name);
            go.transform.SetParent(parent, false);
            go.AddComponent<GunTag>().Gun = gun;
            var muzzle = new GameObject("Muzzle").transform;
            muzzle.SetParent(go.transform, false);
            muzzle.localPosition = new Vector3(0, 0.07f, g.Long ? 0.4f : 0.16f);
            var prefab = Resources.Load<GameObject>("Packs/Guns/" + g.Key);
            if (prefab != null)
            {
                var model = Object.Instantiate(prefab, go.transform, false);
                model.name = "Model";
                foreach (var r in model.GetComponentsInChildren<Renderer>())
                {
                    var mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++) if (mats[i] != null) mats[i] = Skin(mats[i].name);
                    r.sharedMaterials = mats;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                }
                foreach (var t in model.GetComponentsInChildren<Transform>())
                    if (t.name == "Muzzle") { muzzle.localPosition = go.transform.InverseTransformPoint(t.position); break; }
            }
            else Debug.LogWarning("PocketPet: no model for " + g.Key);
            go.transform.localScale = Vector3.one * scale;
            return go;
        }

        /// A box of rounds with a few stood up in front, for the shop shelf.
        public static GameObject AmmoModel(Transform parent, int kind)
        {
            var go = new GameObject("Ammo"); go.transform.SetParent(parent, false);
            var t = go.transform;
            var card = Shapes.Mat(Shapes.Hex(Ammo[kind].color), 0.3f);
            var brass = Shapes.Mat(Shapes.Hex("#D9A441"), 0.75f);
            var tip = Shapes.Mat(Shapes.Hex(kind == 2 ? "#C23B2E" : "#B4693A"), 0.6f);
            Shapes.RoundedBox(t, new Vector3(-0.05f, 0.06f, 0.09f), new Vector3(0.22f, 0.12f, 0.1f), card, "Box", false, 0.01f);
            Shapes.RoundedBox(t, new Vector3(-0.05f, 0.075f, 0.036f), new Vector3(0.14f, 0.04f, 0.006f), Shapes.Mat(Color.white, 0.2f), "Label", false, 0.003f);
            float r = kind == 2 ? 0.02f : kind == 3 ? 0.013f : 0.012f, h = kind == 3 ? 0.085f : kind == 2 ? 0.07f : 0.042f;
            for (int i = 0; i < 5; i++)
            {
                var at = new Vector3(-0.11f + i * 0.058f, 0, i % 2 * 0.018f - 0.02f);
                Shapes.Cylinder(t, at + Vector3.up * h * 0.5f, new Vector3(r * 2, h * 0.5f, r * 2), kind == 2 ? tip : brass, "Case");
                if (kind == 2) Shapes.Cylinder(t, at + Vector3.up * 0.008f, new Vector3(r * 2.2f, 0.008f, r * 2.2f), brass, "Base");
                else Shapes.Ball(t, at + Vector3.up * h, r * 1.8f, tip, "Tip").transform.localScale = new Vector3(r * 1.8f, r * (kind == 3 ? 5 : 3), r * 1.8f);
            }
            return go;
        }

        public static GameObject ScopeModel(Transform parent, int kind)
        {
            var go = new GameObject("Scope"); go.transform.SetParent(parent, false);
            var t = go.transform;
            var body = Shapes.Mat(Shapes.Hex(kind == 3 ? "#26304F" : "#22252B"), 0.55f);
            var glass = Shapes.Mat(Shapes.Hex("#6FB7FF"), 0.95f);
            float len = kind == 3 ? 0.34f : 0.26f;
            Bar(t, Vector3.zero, 0.034f, len, body);
            Bar(t, new Vector3(0, 0, len * 0.5f), 0.056f, 0.09f, body);
            Bar(t, new Vector3(0, 0, -len * 0.5f), 0.048f, 0.07f, body);
            Bar(t, new Vector3(0, 0, len * 0.5f + 0.045f), 0.048f, 0.004f, glass);
            Bar(t, new Vector3(0, 0, -len * 0.5f - 0.036f), 0.04f, 0.004f, glass);
            Shapes.Cylinder(t, new Vector3(0, 0.03f, 0), new Vector3(0.03f, 0.014f, 0.03f), body, "Dial");
            Shapes.Box(t, new Vector3(0, -0.03f, 0.05f), new Vector3(0.03f, 0.03f, 0.02f), body, "Mount");
            Shapes.Box(t, new Vector3(0, -0.03f, -0.05f), new Vector3(0.03f, 0.03f, 0.02f), body, "Mount");
            return go;
        }

        public static GameObject SuppressorModel(Transform parent)
        {
            var go = new GameObject("Suppressor"); go.transform.SetParent(parent, false);
            var dark = Shapes.Mat(Shapes.Hex("#2A2D33"), 0.6f);
            Bar(go.transform, Vector3.zero, 0.044f, 0.24f, dark);
            for (int i = 0; i < 5; i++) Bar(go.transform, new Vector3(0, 0, -0.08f + i * 0.03f), 0.047f, 0.006f, Shapes.Mat(Shapes.Hex("#4A4F58"), 0.6f));
            Bar(go.transform, new Vector3(0, 0, -0.13f), 0.026f, 0.03f, Shapes.Mat(Shapes.Hex("#8C929C"), 0.7f));
            return go;
        }

        static void Bar(Transform t, Vector3 at, float thick, float length, Material m)
        {
            var c = Shapes.Cylinder(t, at, new Vector3(thick, length / 2, thick), m, "Barrel");
            c.transform.localRotation = Quaternion.Euler(90, 0, 0);
        }

        /// A vest on its own, for shelves and mannequins. People wear theirs with Vests.Wear.
        public static GameObject Vest(Transform parent, int kind) => Vests.Show(parent, kind);

        // ---------- Sounds ----------

        static readonly Dictionary<string, List<AudioClip>> takes = new Dictionary<string, List<AudioClip>>();
        static readonly Dictionary<string, AudioClip> sounds = new Dictionary<string, AudioClip>();

        /// Gunshots, shells and clicks made from noise and a low thump, so no sound files are needed.
        public static AudioClip Sound(string kind)
        {
            // Real recordings, a few takes of each so repeats never sound identical.
            if (!takes.TryGetValue(kind, out var set))
            {
                set = new List<AudioClip>();
                for (int i = 1; i <= 6; i++) { var c = Resources.Load<AudioClip>("PocketPet/Audio/guns/" + kind + "_" + i); if (c == null) break; set.Add(c); }
                takes[kind] = set;
            }
            if (set.Count > 0) return set[Random.Range(0, set.Count)];
            if (sounds.TryGetValue(kind, out var found)) return found;
            const int rate = 44100;
            float len = kind == "sniper" ? 1.6f : kind == "suppressed" ? 0.3f : kind == "shotgun" ? 0.55f : kind == "rifle" ? 0.42f : kind == "reload" ? 0.32f : kind == "ricochet" ? 0.3f : kind == "empty" ? 0.08f : 0.34f;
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
                    case "sniper":
                        {
                            // A hard crack, a deep boom, then the echo rolling off the buildings.
                            lp += (noise - lp) * 0.4f;
                            float snap = noise * Mathf.Exp(-t * 90) * 1.0f;
                            float roar = lp * Mathf.Exp(-t * 7) * 0.9f + Mathf.Sin(2 * Mathf.PI * 48 * t * (1 - t * 0.3f)) * Mathf.Exp(-t * 6) * 0.7f;
                            float echo = t > 0.28f ? lp * Mathf.Exp(-(t - 0.28f) * 4.5f) * 0.32f : 0;
                            float echo2 = t > 0.62f ? lp * Mathf.Exp(-(t - 0.62f) * 4f) * 0.16f : 0;
                            v = snap + roar + echo + echo2;
                            break;
                        }
                    case "suppressed":
                        lp += (noise - lp) * 0.18f;
                        v = lp * Mathf.Exp(-t * 26) * 0.9f + Click(t, 0.0f) * noise * 0.4f + Click(t, 0.12f) * noise * 0.3f;
                        break;
                    case "ricochet":
                        v = Mathf.Sin(2 * Mathf.PI * Mathf.Lerp(2600, 900, t / len) * t) * Mathf.Exp(-t * 9) * 0.35f + noise * Mathf.Exp(-t * 60) * 0.3f;
                        break;
                    default:
                        if (kind == "lmg") kind = "rifle";
                        float body = kind == "shotgun" || kind == "magnum" ? 9 : kind == "smg" ? 26 : kind == "rifle" ? 14 : 18;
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

        /// Which recording a gun fires with: a real gun of the same round, or the closest one there is
        /// (Tools/audio/gun_sounds.py says what each one was recorded from).
        public static string ShotSound(int gun)
        {
            var g = Guns[gun];
            if (g.Type == Shotgun) return "shotgun";
            if (g.Type == Revolver) return "magnum";
            switch (g.Caliber)
            {
                case ".50 AE": return "magnum";
                case ".45 ACP": return "p45";
                case ".380 ACP": case ".32 ACP": case "9x18mm": return "p380";
                case "5.7x28mm": case "4.6x30mm": return "pdw";
                case "7.62x39mm": return g.Key == "sks" ? "sks" : "ak";
                case "7.62x54mmR": return "russian";
                case ".30-30 Win": return "lever";
                case "7.62x51mm": case ".30-06": return "bigrifle";
                case ".50 BMG": case ".338 Lapua": return "fifty";
                case "5.56x45mm": return "rifle";
            }
            return g.Type == SniperRifle ? "sniper" : g.Type == Smg ? "smg" : "pistol";
        }

        /// Magazine, long magazine and bolt, or the pump.
        public static string ReloadSound(int gun)
        {
            switch (Guns[gun].Type)
            {
                case Shotgun: return "rack";
                case Rifle: case SniperRifle: case Lmg: return "riflereload";
                default: return "reload";
            }
        }
    }

    /// Which gun a model is.
    public class GunTag : MonoBehaviour { public int Gun; }

    /// Keeps a held gun in someone's hand, pointing the way they face, whatever the arm is doing.
    /// Long guns are shouldered: the stock at the right shoulder, right hand on the grip and
    /// left hand out on the fore-end.
    [DefaultExecutionOrder(55)]
    public class GunHold : MonoBehaviour
    {
        public Transform Hand, Owner;
        public float Pitch;
        public Vector3 Offset = new Vector3(0, -0.02f, 0.04f);
        /// 1 up at the shoulder and aimed, 0 down (a long gun held low across the body, a pistol at your side).
        /// Left alone, long guns are up and pistols hang from the hand.
        public float Raise = -1;
        public bool Blind;                    // held up over the top of cover, without looking
        public float Reload;                  // 0..1 through a reload, 0 when not
        public bool Solo;                     // one hand only: the other one is hurt or busy
        public float SightLine = -1;          // the middle of a sight fitted on top, over the grip
        public Vector3? Front;                // where the other hand holds it, with a grip fitted there
        Vector3 Fore => Front ?? new Vector3(-0.02f, 0.01f, fore);
        float side = 1;                       // -1: in the left hand
        float up = -1, over, jump;

        bool looked, longGun;
        Avatar body;
        Transform leftHand;
        float fore;

        /// The kick, seen on the gun itself.
        public void Fired(float power) => jump = Mathf.Min(1.4f, jump + power);
        /// Which way the ejection port faces and where it is.
        public Vector3 Port => transform.position + transform.rotation * new Vector3(0.02f, 0.075f, longGun ? 0.06f : 0.02f);
        public Vector3 Well => transform.position + transform.rotation * (longGun ? new Vector3(0, -0.02f, 0.13f) : new Vector3(0, -0.08f, -0.01f));

        void Look()
        {
            looked = true;
            var tag = GetComponent<GunTag>();
            if (tag == null) return;
            longGun = Arms.Guns[tag.Gun].Long;
            body = Hand.GetComponentInParent<Avatar>();
            if (body == null || Hand == body.Body || Hand.parent == null || Hand.parent.parent == null) { body = null; return; }
            // The same bone on the other side.
            side = Hand.name.EndsWith(".L") ? -1 : 1;
            string left = side < 0 ? Hand.name.Substring(0, Hand.name.Length - 2) + ".R" : Hand.name.EndsWith(".R") ? Hand.name.Substring(0, Hand.name.Length - 2) + ".L" : Hand.name.EndsWith("_r") ? Hand.name.Substring(0, Hand.name.Length - 2) + "_l"
                : Hand.name.EndsWith("_R") ? Hand.name.Substring(0, Hand.name.Length - 2) + "_L" : Hand.name.Replace("Right", "Left").Replace("right", "left");
            foreach (var t in body.Body.GetComponentsInChildren<Transform>()) if (t.name == left && t != Hand) { leftHand = t; break; }
            if (leftHand == null || leftHand.parent == null || leftHand.parent.parent == null) { body = null; return; }
            int type = Arms.Guns[tag.Gun].Type;
            fore = type == Arms.Smg ? 0.17f : 0.27f;
        }

        /// Put away or dropped: the hands open again.
        void OnDestroy() { if (body != null) { body.Grip(0, 0); body.Grip(1, 0); } }

        static float Ease(float a, float b, float t) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));

        void LateUpdate()
        {
            if (Hand == null || Owner == null) return;
            if (!looked) Look();
            float dt = Time.deltaTime, want = Raise >= 0 ? Raise : longGun ? 1 : 0;
            up = up < 0 ? want : Mathf.MoveTowards(up, want, dt * 6);
            over = Mathf.MoveTowards(over, Blind ? 1 : 0, dt * 6);
            jump *= Mathf.Exp(-dt * 13);
            var level = Quaternion.Euler(0, Owner.eulerAngles.y, 0);
            var yaw = Quaternion.Euler(Pitch, Owner.eulerAngles.y, 0);
            for (int i = 0; i < 2; i++) if (moved[i] != null) { moved[i].localPosition = movedFrom[i]; moved[i] = null; }
            if (InView(level, dt)) return;
            bool busy = body != null && (body.Current == "roll" || body.Current == "victory" || body.Current == "punch");
            if (body != null && body.Real && !body.Limp && !busy && body.Body.localRotation == Quaternion.identity && (longGun || up > 0.02f || Reload > 0))
            {
                var upper = Hand.parent.parent; var other = leftHand.parent.parent;
                float r = Mathf.SmoothStep(0, 1, up), work = Reload > 0 ? Mathf.Min(Ease(0, 0.14f, Reload), 1 - Ease(0.86f, 1, Reload)) : 0;
                Vector3 grip; Quaternion turn;
                if (longGun)
                {
                    grip = upper.position + Vector3.Lerp(level * new Vector3(-0.13f, -0.36f, 0.2f), yaw * new Vector3(-0.05f, -0.09f, 0.3f), r);
                    turn = Quaternion.Slerp(level * Quaternion.Euler(34, -32, 0), yaw, r);
                }
                else
                {
                    var mid = (upper.position + other.position) / 2 + yaw * new Vector3(Solo ? 0.10f * side : 0.03f, -0.02f, 0.46f);
                    grip = Vector3.Lerp(Hand.position + yaw * Offset, mid, Mathf.Max(r, work));
                    turn = Quaternion.Slerp(level * Quaternion.Euler(50, 0, 0), yaw, Mathf.Max(r, work * 0.8f));
                }
                if (over > 0) { grip = Vector3.Lerp(grip, (upper.position + other.position) / 2 + level * new Vector3(0.05f, 0.5f, 0.28f), over); turn = Quaternion.Slerp(turn, yaw, over); }
                // Working on it: the gun comes in and tips over so you can see what you're doing.
                grip += level * new Vector3(-0.03f, -0.05f, -0.07f) * work; turn *= Quaternion.Euler(-14 * work, 0, 32 * work);
            grip -= turn * Vector3.forward * 0.045f * jump; turn *= Quaternion.Euler((longGun ? -2.6f : -9) * jump, 0, 0);
                transform.SetPositionAndRotation(grip, turn);
                Reach(upper, Hand.parent, Hand, grip + turn * (longGun ? new Vector3(0.028f, -0.012f, -0.08f) : new Vector3(0.028f * side, -0.004f, -0.075f)), yaw * new Vector3(0.7f * side, -1, -0.2f));
                body.TurnHand(Hand, turn * new Vector3(-side, 0.1f, 0), turn * new Vector3(0, -0.35f, 1), Mathf.Max(longGun ? 1 : r, work)); body.Grip(side > 0 ? 1 : 0, 1);
                if (Solo) return;
                // The other hand: on the gun, or down to the belt for a fresh magazine and back up into the well.
                var rest = grip + turn * (longGun ? Fore : new Vector3(-0.034f, -0.018f, -0.022f));
                float free = longGun ? 1 : Mathf.Max(r, work);
                if (work > 0)
                {
                    var well = grip + turn * (longGun ? new Vector3(-0.02f, -0.09f, 0.13f) : new Vector3(-0.01f, -0.12f, -0.02f));
                    var belt = other.position + level * new Vector3(-0.04f, -0.55f, 0.12f);
                    rest = Vector3.Lerp(rest, well, Ease(0.05f, 0.2f, Reload)); rest = Vector3.Lerp(rest, belt, Ease(0.22f, 0.42f, Reload));
                    rest = Vector3.Lerp(rest, well, Ease(0.46f, 0.7f, Reload)); rest = Vector3.Lerp(rest, grip + turn * (longGun ? Fore : new Vector3(-0.034f, -0.018f, -0.022f)), Ease(0.8f, 0.96f, Reload));
                }
                Reach(other, leftHand.parent, leftHand, Vector3.Lerp(leftHand.position, rest, free), yaw * new Vector3(-0.5f, -1, 0));
                // Under the fore-end with the fingers up round it, or wrapped over the other hand on a pistol.
                float on = free * (1 - over);
                if (longGun) body.TurnHand(leftHand, turn * new Vector3(0.25f, 1, 0), turn * new Vector3(0.55f, 0.1f, 0.8f), on);
                else body.TurnHand(leftHand, turn * new Vector3(1, 0.1f, 0.1f), turn * new Vector3(0.25f, -0.3f, 1), on);
                body.Grip(0, on);
                return;
            }
            if (body != null) { body.Grip(side > 0 ? 1 : 0, body.Limp ? 0.4f : 1); body.Grip(side > 0 ? 0 : 1, 0); }
            // Down at your side, the barrel points at the ground.
            transform.SetPositionAndRotation(Hand.position + yaw * Offset, Raise >= 0 && !longGun ? level * Quaternion.Euler(58, -8, 0) : yaw);
        }

        // ---------- First person ----------

        readonly Transform[] moved = new Transform[2]; readonly Vector3[] movedFrom = new Vector3[2];      // the shoulders that leaned after the hands
        float sights = -1;                       // how high the sights sit over the grip
        Vector3 swing; Quaternion lastEye = Quaternion.identity;

        // ---------- A scope on top ----------

        const float OpticUp = 0.034f;            // the middle of the glass, over the top of the gun
        GameObject optic; float opticFor = 1;

        /// Puts a scope on the gun, or takes it off (1). The stronger one is longer.
        public void Mount(float zoom)
        {
            if (zoom == opticFor) return;
            opticFor = zoom;
            if (optic != null) { Destroy(optic); optic = null; }
            // A sight from the bench comes off while there's a scope in its place.
            foreach (Transform c in transform) if (c.name == "Part reflex" || c.name == "Part holo") c.gameObject.SetActive(zoom <= 1);
            if (zoom <= 1) return;
            if (!looked) Look();
            float top = SightLine > 0 ? SightLine - 0.032f : Sights(), k = zoom >= 3 ? 1.3f : 1;
            optic = new GameObject("Scope"); optic.transform.SetParent(transform, false); optic.transform.localPosition = new Vector3(0, top + OpticUp, longGun ? 0.07f : 0.03f);
            Material dark = Shapes.Mat(Shapes.Hex("#17181B"), 0.45f), steel = Shapes.Mat(Shapes.Hex("#2B2D31"), 0.6f), glass = Shapes.Mat(Shapes.Hex("#1B3A5C"), 0.97f);
            void Tube(float z, float wide, float len, Material m, string name) => Shapes.Cylinder(optic.transform, new Vector3(0, 0, z * k), new Vector3(wide, len * k / 2, wide), m, name).transform.localRotation = Quaternion.Euler(90, 0, 0);
            Tube(0, 0.027f, 0.15f, dark, "Tube"); Tube(0.075f, 0.041f, 0.05f, dark, "Front bell"); Tube(0.1003f, 0.036f, 0.0012f, glass, "Front glass");
            Tube(-0.07f, 0.036f, 0.04f, dark, "Eyepiece"); Tube(-0.0903f, 0.030f, 0.0012f, glass, "Back glass"); Tube(-0.043f, 0.034f, 0.012f, steel, "Power ring");
            Shapes.Cylinder(optic.transform, new Vector3(0, 0.02f, 0), new Vector3(0.018f, 0.007f, 0.018f), steel, "Height knob");
            Shapes.Cylinder(optic.transform, new Vector3(0.02f, 0, 0), new Vector3(0.018f, 0.007f, 0.018f), steel, "Wind knob").transform.localRotation = Quaternion.Euler(0, 0, 90);
            foreach (float z in new[] { -0.03f, 0.035f }) Shapes.Box(optic.transform, new Vector3(0, -0.02f, z * k), new Vector3(0.02f, 0.03f, 0.016f), steel, "Mount");
        }

        /// How high the top of the gun is, which is where you look along.
        float Sights()
        {
            if (sights >= 0) return sights;
            if (SightLine > 0) return sights = SightLine - 0.014f;      // straight through the window
            float top = 0.05f;
            foreach (var r in GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer) continue;
                var b = r.localBounds;
                for (int i = 0; i < 8; i++)
                {
                    var c = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1));
                    top = Mathf.Max(top, (Quaternion.Inverse(transform.rotation) * (r.transform.TransformPoint(c) - transform.position)).y);
                }
            }
            return sights = Mathf.Min(top, 0.24f);
        }

        /// Your own gun while you look through your own eyes: held in front of the view, and up to the eye to aim.
        /// 1 right after the first person you ever shot, down to 0 over forty seconds. Only the hands show it; the shot goes where you aim.
        public static float Shakes;
        bool InView(Quaternion level, float dt)
        {
            var eye = CameraRig.EyeCam;
            if (eye == null || Owner != Avatar.Player || body == null || GetComponent<GunTag>() == null || !body.Real || body.Limp || Blind || over > 0.01f || body.Current == "roll" || body.Body.localRotation != Quaternion.identity) return false;
            if (!longGun && up <= 0.02f && Reload <= 0) return false;
            float r = Mathf.SmoothStep(0, 1, up), a = CameraRig.EyeAim * r, work = Reload > 0 ? Mathf.Min(Ease(0, 0.14f, Reload), 1 - Ease(0.86f, 1, Reload)) : 0;
            a *= 1 - work;
            var look = eye.rotation;
            // The gun trails a little behind a quick turn.
            var d = Quaternion.Inverse(lastEye) * look; lastEye = look;
            float dy = Mathf.DeltaAngle(0, d.eulerAngles.y), dx = Mathf.DeltaAngle(0, d.eulerAngles.x);
            if (Mathf.Abs(dy) > 40) dy = 0;
            swing = Vector3.Lerp(Vector3.ClampMagnitude(swing + new Vector3(-dx, -dy, 0) * 0.35f, 5), Vector3.zero, 1 - Mathf.Exp(-dt * 10));
            float s = longGun ? 1 : side;
            var low = longGun ? new Vector3(0.12f, -0.27f, 0.3f) : new Vector3(0.15f * s, -0.32f, 0.3f);
            var hip = longGun ? new Vector3(0.105f, -0.165f, 0.25f) : new Vector3(0.085f * s, -0.135f, 0.4f);
            var up1 = new Vector3(0, -Sights() - (optic != null ? OpticUp : 0.014f), longGun ? 0.2f : 0.42f);
            if (CameraRig.Through > 0) up1.y -= 0.4f * CameraRig.Through;       // your eye is at the glass now: the scope's own picture takes over
            var at = Vector3.Lerp(Vector3.Lerp(low, hip, Mathf.Max(r, work)), up1, a);
            var grip = eye.position + look * at;
            var ahead = Quaternion.LookRotation(eye.position + look * Vector3.forward * 30 - grip, look * Vector3.up);
            var turn = Quaternion.Slerp(look * Quaternion.Euler(24, longGun ? -26 : 0, 0), ahead, Mathf.Max(r, work * 0.8f)) * Quaternion.Euler(swing * (1 - a * 0.7f));
            grip += look * new Vector3(-0.03f * s, 0.02f, -0.02f) * work; turn *= Quaternion.Euler(-14 * work, 0, 32 * work);
                // The first time somebody goes down, your hands take a while to believe it.
            if (Shakes > 0) { Shakes = Mathf.Max(0, Shakes - dt / 40); float n = Time.time * 7, k = Mathf.Sqrt(Shakes) * (1 - work); turn *= Quaternion.Euler((Mathf.PerlinNoise(n, 0.3f) - 0.5f) * 4.5f * k, (Mathf.PerlinNoise(1.7f, n) - 0.5f) * 4.5f * k, (Mathf.PerlinNoise(n, n) - 0.5f) * 5 * k); grip += look * new Vector3(Mathf.PerlinNoise(n * 1.3f, 5) - 0.5f, Mathf.PerlinNoise(9, n * 1.3f) - 0.5f, 0) * 0.012f * k; }
            grip -= turn * Vector3.forward * 0.045f * jump; turn *= Quaternion.Euler((longGun ? -2.6f : -9) * jump * (1 - a * 0.5f), 0, 0);
            transform.SetPositionAndRotation(grip, turn);

            var upper = Hand.parent.parent; var other = leftHand.parent.parent;
            Reach2(upper, Hand.parent, Hand, grip + turn * (longGun ? new Vector3(0.028f, -0.012f, -0.08f) : new Vector3(0.028f * side, -0.004f, -0.075f)), look * new Vector3(0.7f * side, -1, -0.2f));
            body.TurnHand(Hand, turn * new Vector3(-side, 0.1f, 0), turn * new Vector3(0, -0.35f, 1), Mathf.Max(longGun ? 1 : r, work)); body.Grip(side > 0 ? 1 : 0, 1);
            if (Solo) return true;
            var hold = longGun ? Fore : new Vector3(-0.034f, -0.018f, -0.022f);
            var rest = grip + turn * hold; float free = longGun ? 1 : Mathf.Max(r, work);
            if (work > 0)
            {
                var well = grip + turn * (longGun ? new Vector3(-0.02f, -0.09f, 0.13f) : new Vector3(-0.01f, -0.12f, -0.02f));
                var belt = eye.position + look * new Vector3(-0.2f, -0.5f, 0.2f);
                rest = Vector3.Lerp(rest, well, Ease(0.05f, 0.2f, Reload)); rest = Vector3.Lerp(rest, belt, Ease(0.22f, 0.42f, Reload));
                rest = Vector3.Lerp(rest, well, Ease(0.46f, 0.7f, Reload)); rest = Vector3.Lerp(rest, grip + turn * hold, Ease(0.8f, 0.96f, Reload));
            }
            Reach2(other, leftHand.parent, leftHand, Vector3.Lerp(leftHand.position, rest, free), look * new Vector3(-0.5f, -1, 0));
            if (longGun) body.TurnHand(leftHand, turn * new Vector3(0.25f, 1, 0), turn * new Vector3(0.55f, 0.1f, 0.8f), free);
            else body.TurnHand(leftHand, turn * new Vector3(1, 0.1f, 0.1f), turn * new Vector3(0.25f, -0.3f, 1), free);
            body.Grip(0, free);
            return true;
        }

        /// The hand stays on the grip even when the view leaves the shoulder a little behind.
        void Reach2(Transform upper, Transform lower, Transform hand, Vector3 to, Vector3 hint)
        {
            float arm = (lower.position - upper.position).magnitude + (hand.position - lower.position).magnitude - 0.01f;
            var d = to - upper.position;
            if (d.magnitude > arm) { int i = moved[0] == null ? 0 : 1; moved[i] = upper; movedFrom[i] = upper.localPosition; upper.position += d.normalized * Mathf.Min(d.magnitude - arm, 0.25f); }
            Reach(upper, lower, hand, to, hint);
        }

        /// Bends an arm so the hand lands on a point, elbow toward the hint.
        internal static void Reach(Transform upper, Transform lower, Transform hand, Vector3 to, Vector3 hint)
        {
            float a = (lower.position - upper.position).magnitude, b = (hand.position - lower.position).magnitude;
            var d = to - upper.position;
            float len = Mathf.Clamp(d.magnitude, Mathf.Abs(a - b) + 0.01f, a + b - 0.005f);
            if (a < 0.01f || b < 0.01f || d.sqrMagnitude < 1e-5f) return;
            var dir = d.normalized;
            var side = Vector3.ProjectOnPlane(hint, dir).normalized;
            float along = (a * a - b * b + len * len) / (2 * len);
            var elbow = upper.position + dir * along + side * Mathf.Sqrt(Mathf.Max(0, a * a - along * along));
            upper.rotation = Quaternion.FromToRotation(lower.position - upper.position, elbow - upper.position) * upper.rotation;
            lower.rotation = Quaternion.FromToRotation(hand.position - lower.position, upper.position + dir * len - lower.position) * lower.rotation;
        }
    }
}
