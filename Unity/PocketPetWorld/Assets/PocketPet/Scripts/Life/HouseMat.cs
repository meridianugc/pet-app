using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Real surfaces for the Blender-built houses. The models name their materials "Kind#RRGGBB"
    /// (Stucco#F7F6F2, Shingle#8E8F8A); each kind is a photo-like detail texture with a normal map,
    /// tinted by the color. "Flat" and "Shine" read their colors from one shared palette.
    public static class HouseMat
    {
        static readonly Dictionary<string, (string tex, float smooth, float bump)> Kinds = new Dictionary<string, (string, float, float)>
        {
            { "Stucco", ("stucco", 0.12f, 0.7f) }, { "Concrete", ("boardcrete", 0.22f, 1f) }, { "Wood", ("wood", 0.3f, 0.8f) }, { "WoodV", ("wood", 0.3f, 0.8f) },
            { "Deck", ("deck", 0.22f, 1f) }, { "Siding", ("siding", 0.2f, 1f) }, { "SidingV", ("siding", 0.2f, 1f) }, { "Shingle", ("shingle", 0.08f, 1f) },
            { "Stone", ("stone", 0.15f, 1f) }, { "Tile", ("tile", 0.2f, 1f) }, { "Rock", ("rock", 0.06f, 1f) }, { "Marble", ("marble", 0.75f, 0.3f) },
            { "Paver", ("paver", 0.2f, 0.8f) }, { "Leaf", ("leaf", 0.12f, 1f) }, { "Sand", ("sand", 0.05f, 0.7f) },
        };
        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();
        static Material glass, lamp;
        static float night = -1;

        static Texture2D Tex(string n) => Resources.Load<Texture2D>("PocketPet/Tex/House/" + n);
        static Material From(string template, Color fallback, float smooth)
        {
            var t = Resources.Load<Material>("PocketPet/" + template);
            return t != null ? new Material(t) : new Material(Shapes.Mat(fallback, smooth));
        }
        static void Map(Material m, string slot, Texture t) { if (t != null && m.HasProperty(slot)) m.SetTexture(slot, t); }

        /// metersPerTile only matters for ground made in code (the models carry it in their UVs).
        public static Material For(string name)
        {
            name = name.Replace(" (Instance)", "").Trim();
            if (cache.TryGetValue(name, out var m) && m != null) return m;
            int h = name.IndexOf('#');
            string kind = h < 0 ? name : name.Substring(0, h);
            var tint = h < 0 || name.Length < h + 7 ? Color.white : Shapes.Hex(name.Substring(h, 7));
            if (Kinds.TryGetValue(kind, out var k))
            {
                m = From("Bump", tint, k.smooth);
                Map(m, "_BaseMap", Tex(k.tex)); Map(m, "_BumpMap", Tex(k.tex + "_n"));
                if (m.HasProperty("_BumpScale")) m.SetFloat("_BumpScale", k.bump);
                if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", k.smooth);
                // The game's sun is warm: white walls lean a little blue so they still read as white.
                if (kind == "Stucco" && PocketPet.Num.Min(tint.r, tint.g, tint.b) > 0.86f) tint = new Color(tint.r * 1.02f, tint.g * 1.06f, tint.b * 1.17f, 1);
                Shapes.SetColor(m, tint);
            }
            else if (kind == "Flat" || kind == "Shine")
            {
                m = new Material(Shapes.Mat(Color.white, kind == "Flat" ? 0.15f : 0.7f));
                Map(m, "_BaseMap", Tex("palette")); m.mainTexture = Tex("palette");
            }
            else if (kind == "GlowP" || kind == "LampP")
            {
                m = new Material(Shapes.Glow(Color.white));
                Map(m, "_BaseMap", Tex("palette")); m.mainTexture = Tex("palette");
                if (kind == "LampP") lamp = m;
            }
            else if (kind == "Glass")
            {
                m = glass = From("HouseGlass", tint, 0.95f);
                tint.a = 0.36f; Shapes.SetColor(m, tint);
            }
            else if (kind == "Rail" || kind == "Water")
            {
                m = From("Water", tint, 0.95f);
                tint.a = kind == "Rail" ? 0.2f : 0.82f; Shapes.SetColor(m, tint);
            }
            else if (kind == "Foam")
            {
                m = From("Water", tint, 0.1f);
                Map(m, "_BaseMap", Tex("foam")); m.mainTexture = Tex("foam");
                if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.1f);
                Shapes.SetColor(m, tint);
            }
            else m = Shapes.Mat(tint);
            m.name = name;
            cache[name] = m;
            if (m == glass || m == lamp) { float n = night; night = -1; Night(Mathf.Max(0, n)); }
            return m;
        }

        /// The same surface at its own scale, for ground laid out in code (UVs there are meters / 2).
        public static Material Ground(string name, float metersPerTile)
        {
            string key = name + "@" + metersPerTile;
            if (cache.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(For(name)) { name = key };
            m.mainTextureScale = Vector2.one * (2 / metersPerTile);
            if (m.HasProperty("_BaseMap")) m.SetTextureScale("_BaseMap", Vector2.one * (2 / metersPerTile));
            cache[key] = m;
            return m;
        }

        /// After dark the windows glow warm and the lamps come up to full.
        public static void Night(float darkness)
        {
            if (Mathf.Abs(darkness - night) < 0.02f) return;
            night = darkness;
            float on = Mathf.InverseLerp(0.15f, 0.6f, darkness);
            if (glass != null && glass.HasProperty("_EmissionColor")) glass.SetColor("_EmissionColor", new Color(1f, 0.66f, 0.32f) * (0.3f * on));
            if (lamp != null) Shapes.SetColor(lamp, Color.Lerp(new Color(0.86f, 0.86f, 0.86f), Color.white, on));
        }

        /// Swap the imported stand-ins for the real materials. recolor changes one surface
        /// ("Siding#A9CBD1" to another tint), so the same model reads as a different house.
        public static void Dress(GameObject model, Dictionary<string, string> recolor = null)
        {
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                bool shade = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string n = mats[i].name.Replace(" (Instance)", "").Trim();
                    if (recolor != null && recolor.TryGetValue(n, out var to)) n = to;
                    mats[i] = For(n);
                    shade |= !(n.StartsWith("Glass") || n.StartsWith("Rail") || n.StartsWith("Water"));
                }
                r.sharedMaterials = mats;
                r.shadowCastingMode = shade ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
    }
}
