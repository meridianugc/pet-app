using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Cars modeled in Blender from scripts (kit names start with "bl-"). The FBX keeps one
    /// material per surface name (Paint, Stripe, Glass, Chrome...); here each one becomes a
    /// proper URP material, the bolt-on parts (Kit_*) start hidden, and the body kit shop
    /// turns them on. HeadLamps and BrakeLights are their own objects so the car can light them.
    public static class BlenderCar
    {
        public static bool Is(string kit) => !string.IsNullOrEmpty(kit) && kit.StartsWith("bl-");

        static Material glassTemplate;
        static readonly HashSet<Material> styled = new HashSet<Material>();
        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();

        static Material Lit(string key, Color color, float smooth, float metal = 0)
        {
            if (cache.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(Shapes.Mat(color, smooth));
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
            cache[key] = m;
            return m;
        }

        static Material Glass(int tint = 0)
        {
            string key = "glass" + tint;
            if (cache.TryGetValue(key, out var m) && m != null) return m;
            if (glassTemplate == null) glassTemplate = Resources.Load<Material>("PocketPet/Water");
            m = glassTemplate != null ? new Material(glassTemplate) : new Material(Shapes.Mat(new Color(0.05f, 0.07f, 0.1f), 0.95f));
            float[] alpha = { 0.62f, 0.78f, 0.88f, 0.96f };   // factory, 35%, 20%, limo
            Shapes.SetColor(m, new Color(0.05f, 0.07f, 0.10f, alpha[Mathf.Clamp(tint, 0, 3)]));
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.95f);
            cache[key] = m;
            return m;
        }

        /// The look of each named surface. Paint uses the car's color; everything else is fixed.
        static Material For(string name, Color paint, Color orig)
        {
            string n = name.Replace(" (Instance)", "").Split('.')[0].Split('#')[0];
            switch (n)
            {
                case "Paint": return Lit("paint" + ColorUtility.ToHtmlStringRGB(paint), paint, 0.82f, 0.55f);
                // Stripes, signs and accents keep the color each car was modeled with.
                case "Stripe": return Lit("stripe" + ColorUtility.ToHtmlStringRGB(orig), orig, 0.8f, 0.3f);
                case "StripeDark": return Lit("stripedark" + ColorUtility.ToHtmlStringRGB(orig), orig, 0.8f, 0.3f);
                case "Accent": return Lit("accent" + ColorUtility.ToHtmlStringRGB(orig), orig, 0.7f, 0.2f);
                case "Sign": return Shapes.Glow(orig);
                case "SirenRed": return Lit("sirenred", Shapes.Hex("#5A0E10"), 0.9f);
                case "SirenBlue": return Lit("sirenblue", Shapes.Hex("#0E1A5A"), 0.9f);
                case "Trim": return Lit("trim", Shapes.Hex("#101012"), 0.35f);
                case "Carbon": return Lit("carbon", Shapes.Hex("#17181C"), 0.75f, 0.2f);
                case "Slat": return Lit("slat", Shapes.Hex("#33353A"), 0.4f);
                case "Glass": return Glass();
                case "Chrome": return Lit("chrome", Shapes.Hex("#E4E6EA"), 0.92f, 1f);
                case "Rim": return Lit("rim" + ColorUtility.ToHtmlStringRGB(orig), orig, 0.78f, 0.75f);
                case "Tire": return Lit("tire", Shapes.Hex("#141415"), 0.2f);
                case "Caliper": return Lit("caliper" + ColorUtility.ToHtmlStringRGB(orig), orig, 0.6f);
                case "Disc": return Lit("disc", Shapes.Hex("#8A8B8E"), 0.5f, 0.8f);
                case "HeadLens": return Lit("headlens", Shapes.Hex("#E9EEF5"), 0.95f);
                case "HeadHousing": return Lit("headhousing", Shapes.Hex("#B5BCC6"), 0.9f, 0.6f);
                case "HeadBezel": return Lit("headbezel", Shapes.Hex("#08080A"), 0.5f);
                case "TailLens": return Lit("taillens", Shapes.Hex("#7A0A0A"), 0.85f);
                case "Indicator": return Shapes.Glow(Shapes.Hex("#FF9A2E"));
                case "Neon": return Shapes.Glow(Shapes.Hex("#2F7BFF"));
                case "Titanium": return Lit("titanium", Shapes.Hex("#8F88B0"), 0.85f, 1f);
                // Motorcycles (Tools/blender/bikes): each keeps the shade it was modeled with.
                case "Leather": return Lit("leather" + ColorUtility.ToHtmlStringRGB(orig), orig, 0.38f);
                case "Cast": return Lit("cast" + ColorUtility.ToHtmlStringRGB(orig), orig, 0.55f, 0.75f);
                case "CastDark": return Lit("castdark" + ColorUtility.ToHtmlStringRGB(orig), orig, 0.45f, 0.5f);
                case "Gold": return Lit("gold" + ColorUtility.ToHtmlStringRGB(orig), orig, 0.82f, 0.95f);
                case "Steel": return Lit("steel" + ColorUtility.ToHtmlStringRGB(orig), orig, 0.72f, 0.9f);
                case "Copper": return Lit("copper" + ColorUtility.ToHtmlStringRGB(orig), orig, 0.7f, 0.9f);
                case "Spring": return Lit("spring" + ColorUtility.ToHtmlStringRGB(orig), orig, 0.7f, 0.2f);
                case "Blue": return Lit("blue" + ColorUtility.ToHtmlStringRGB(orig), orig, 0.75f, 0.3f);
                case "Interior": return Lit("interior", Shapes.Hex("#17171A"), 0.25f);
                case "Seat": return Lit("seat" + ColorUtility.ToHtmlStringRGB(orig), orig, 0.15f);
                case "SeatAccent": return Lit("seataccent" + ColorUtility.ToHtmlStringRGB(orig), orig, 0.25f);
                case "Gauge": return Shapes.Glow(Shapes.Hex("#6FB6FF"));
                // Military: flat camo paint (the paint color, no gloss), canvas and wood stowage.
                case "Matte": return Lit("matte" + ColorUtility.ToHtmlStringRGB(paint), paint, 0.18f, 0.05f);
                case "Canvas": return Lit("canvas" + ColorUtility.ToHtmlStringRGB(orig), orig, 0.05f);
                case "Wood": return Lit("wood" + ColorUtility.ToHtmlStringRGB(orig), orig, 0.12f);
                // Ships: painted steel hulls, the red boot top, non-skid decks, cargo boxes.
                case "Hull": return Lit("hull" + ColorUtility.ToHtmlStringRGB(orig), orig, 0.3f, 0.05f);
                case "Boot": return Lit("boot" + ColorUtility.ToHtmlStringRGB(orig), orig, 0.25f);
                case "Deck": return Lit("deck" + ColorUtility.ToHtmlStringRGB(orig), orig, 0.08f);
            }
            if (n.StartsWith("Box")) return Lit("box" + ColorUtility.ToHtmlStringRGB(orig), orig, 0.2f, 0.1f);
            return null;
        }

        /// Swap in the real materials and hide the bolt-on parts. Returns the model's lamps.
        public static void Dress(GameObject model, Color? paint)
        {
            foreach (var t in model.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith("Kit_")) t.gameObject.SetActive(false);
            SetPaint(model, paint);
        }

        public static void SetPaint(GameObject model, Color? paint)
        {
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    // No paint given (parked cars, traffic): keep the color the model was made with.
                    Color orig = mats[i].HasProperty("_BaseColor") ? mats[i].GetColor("_BaseColor") : mats[i].color;
                    // Rim and caliper remember the color the model was made with ("Rim#C9A13B"), so a
                    // later restyle can go back to the factory look.
                    string nm = mats[i].name.Split(' ')[0];
                    if (nm.Contains("#")) orig = Shapes.Hex(nm.Substring(nm.IndexOf('#')));
                    var m = For(nm, paint ?? orig, orig);
                    if (m != null)
                    {
                        string bare = nm.Split('#')[0].Split('.')[0];
                        m.name = bare == "Rim" || bare == "Caliper" ? bare + "#" + ColorUtility.ToHtmlStringRGB(orig) : nm;
                        mats[i] = m;
                    }
                }
                r.sharedMaterials = mats;
                r.shadowCastingMode = r.name == "Glass" ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
            }
        }

        /// Auto shop looks: wheel finish, caliper color and window tint. Null colors mean factory.
        public static void SetStyle(GameObject model, Color? rim, Color? caliper, int tint)
        {
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string nm = mats[i].name.Split(' ')[0];
                    string bare = nm.Split('#')[0].Split('.')[0];
                    Color factory = nm.Contains("#") ? Shapes.Hex(nm.Substring(nm.IndexOf('#'))) : (mats[i].HasProperty("_BaseColor") ? mats[i].GetColor("_BaseColor") : Color.gray);
                    string tag = bare + "#" + ColorUtility.ToHtmlStringRGB(factory);
                    Material m = null;
                    if (bare == "Rim") { var c = rim ?? factory; m = Lit("rim" + ColorUtility.ToHtmlStringRGB(c), c, 0.78f, 0.75f); }
                    else if (bare == "Caliper") { var c = caliper ?? factory; m = Lit("caliper" + ColorUtility.ToHtmlStringRGB(c), c, 0.6f); }
                    else if (bare == "Glass") { m = Glass(tint); tag = "Glass"; }
                    if (m == null) continue;
                    if (styled.Remove(mats[i])) Object.Destroy(mats[i]);   // our own earlier copy
                    m = new Material(m) { name = tag };   // the player's own copy, so shared names never get mixed up
                    styled.Add(m);
                    mats[i] = m; changed = true;
                }
                if (changed) r.sharedMaterials = mats;
            }
        }

        public static Transform Part(Transform car, string name)
        {
            foreach (var t in car.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        /// Body kit for a Blender car: its own modeled parts instead of generic bolt-ons.
        /// kit[] uses LifeBodyKit's categories: 0 front, 1 skirts, 4 spoiler, 6 rear.
        public static void ApplyKit(Car c, int[] kit, string glowHex)
        {
            void Show(string n, bool on) { var p = Part(c.Body, n); if (p != null) p.gameObject.SetActive(on); }
            int K(int i) => kit != null && kit.Length > i ? kit[i] : 0;
            Show("Kit_FrontLip", false);             // the body kit builds a splitter that follows the nose
            Show("Kit_SideSkirts", K(1) == 1);
            Show("Kit_Spoiler_Ducktail", K(4) == 1);
            Show("Kit_Spoiler_GTWing", K(4) == 2);   // swan-neck and drag wings are built by the body kit
            Show("Kit_RearDiffuser", false);         // and a diffuser that follows the tail
            Show("StockWing", K(4) == 0);            // a new spoiler replaces the factory wing
            bool neon = !string.IsNullOrEmpty(glowHex);
            Show("Kit_Neon", neon);
            if (neon)
            {
                var n = Part(c.Body, "Kit_Neon");
                var r = n != null ? n.GetComponent<Renderer>() : null;
                if (r != null) r.sharedMaterial = Shapes.Glow(Shapes.Hex(glowHex));
            }
        }
    }
}
