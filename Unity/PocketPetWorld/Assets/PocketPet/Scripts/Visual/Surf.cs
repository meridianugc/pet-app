using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Real surfaces: each has a color map, bumps and shine drawn by Tools/surfaces/bake.py.
    /// Texture coordinates across the game run at half a repeat per meter, so a surface's tiling
    /// is 2 / its real size. Tints are the average color you want to see.
    public static class Surf
    {
        /// Real size in meters of one repeat, and the average (linear) color of the baked map.
        static readonly Dictionary<string, (float size, float r, float g, float b)> sets = new Dictionary<string, (float, float, float, float)>
        {
            ["asphalt"] = (4f, 0.051f, 0.051f, 0.052f),
            ["paving"] = (3f, 0.367f, 0.345f, 0.304f),
            ["concrete"] = (4f, 0.346f, 0.328f, 0.294f),
            ["brick"] = (2f, 0.336f, 0.172f, 0.131f),
            ["stucco"] = (3f, 0.583f, 0.553f, 0.502f),
            ["plaster"] = (2f, 0.680f, 0.660f, 0.625f),
            ["planks"] = (2f, 0.435f, 0.282f, 0.156f),
            ["siding"] = (2f, 0.602f, 0.590f, 0.560f),
            ["tile"] = (1.2f, 0.665f, 0.649f, 0.613f),
            ["mosaic"] = (0.5f, 0.469f, 0.449f, 0.408f),
            ["weave"] = (0.25f, 0.506f, 0.485f, 0.444f),
            ["carpet"] = (1f, 0.376f, 0.356f, 0.326f),
            ["brushed"] = (1f, 0.510f, 0.515f, 0.527f),
            ["corrugated"] = (2f, 0.438f, 0.448f, 0.455f),
            ["shingle"] = (2f, 0.177f, 0.166f, 0.153f),
            ["rooftile"] = (2f, 0.351f, 0.105f, 0.059f),
            ["cobble"] = (2f, 0.132f, 0.121f, 0.106f),
            ["slabs"] = (3f, 0.497f, 0.449f, 0.366f),
            ["ashlar"] = (3f, 0.353f, 0.310f, 0.241f),
            ["sand"] = (3f, 0.550f, 0.434f, 0.266f),
            ["snow"] = (3f, 0.746f, 0.783f, 0.828f),
            ["terrazzo"] = (1f, 0.586f, 0.548f, 0.490f),
            ["marble"] = (2f, 0.768f, 0.753f, 0.725f),
            ["gravel"] = (2f, 0.093f, 0.085f, 0.075f),
            ["leather"] = (0.25f, 0.445f, 0.421f, 0.390f),
            ["marks"] = (2f, 0.653f, 0.640f, 0.590f),
            ["grass"] = (3f, 0.192f, 0.296f, 0.045f),
            ["dirt"] = (3f, 0.186f, 0.124f, 0.073f),
            ["boards"] = (2f, 0.523f, 0.507f, 0.476f),
            ["timber"] = (1f, 0.396f, 0.266f, 0.152f),
            ["rock"] = (10f, 0.166f, 0.151f, 0.133f),
        };

        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();
        static readonly Dictionary<string, Texture2D> maps = new Dictionary<string, Texture2D>();
        static readonly Dictionary<Material, Material> onBoxes = new Dictionary<Material, Material>();
        static readonly List<(Material m, Color dry)> roads = new List<(Material, Color)>();
        static Material plain, patchy, painted;
        static bool looked;

        public static bool Ready
        {
            get
            {
                if (!looked)
                {
                    looked = true;
                    plain = Resources.Load<Material>("PocketPet/Surf");
                    patchy = Resources.Load<Material>("PocketPet/SurfMacro");
                    painted = Resources.Load<Material>("PocketPet/SurfMicro");
                }
                return plain != null;
            }
        }

        public static Texture2D Map(string file)
        {
            if (!maps.TryGetValue(file, out var t)) maps[file] = t = Resources.Load<Texture2D>("PocketPet/Surf/" + file);
            return t;
        }

        /// Reads these surfaces in on another core, so the first wall that wants one doesn't hold the picture up for it.
        public static void Warm(params string[] names)
        {
            if (!Ready) return;
            foreach (string set in names) foreach (string part in new[] { "_c", "_n", "_m" })
            {
                string file = set + part; if (maps.ContainsKey(file)) continue;
                var load = Resources.LoadAsync<Texture2D>("PocketPet/Surf/" + file); load.completed += _ => { if (!maps.TryGetValue(file, out var t) || t == null) maps[file] = load.asset as Texture2D; };
            }
        }

        /// A surface by name. tint null keeps its own color. zoom above 1 makes the pattern smaller.
        /// patches lays big soft light and dark areas over it, so wide ground doesn't look tiled.
        /// Null when the maps aren't there (then callers fall back to their plain look).
        public static Material Get(string set, Color? tint = null, float zoom = 1, bool patches = false, float bump = 1, float shine = 1)
        {
            if (!Ready || !sets.TryGetValue(set, out var s)) return null;
            string key = set + (tint.HasValue ? ColorUtility.ToHtmlStringRGB(tint.Value) : "") + zoom.ToString("0.000") + patches + bump.ToString("0.00") + shine.ToString("0.00");
            if (cache.TryGetValue(key, out var found) && found != null) return found;
            var color = Map(set + "_c"); var bumps = Map(set + "_n"); var mask = Map(set + "_m");
            if (color == null || bumps == null || mask == null) return null;
            var m = new Material(patches && patchy != null ? patchy : plain) { name = "Surf " + set };
            m.SetTexture("_BaseMap", color);
            m.SetTexture("_BumpMap", bumps); m.SetFloat("_BumpScale", bump);
            m.SetTexture("_MetallicGlossMap", mask); m.SetTexture("_OcclusionMap", mask); m.SetFloat("_OcclusionStrength", 1);
            m.SetFloat("_Smoothness", shine);
            m.SetTextureScale("_BaseMap", Vector2.one * (2f / s.size * zoom));
            if (patches) m.SetTextureScale("_DetailAlbedoMap", Vector2.one * (2f / 46f));
            var c = Color.white;
            if (tint.HasValue)
            {
                var l = tint.Value.linear;
                c = new Color(Mathf.Min(l.r / s.r, 2.2f), Mathf.Min(l.g / s.g, 2.2f), Mathf.Min(l.b / s.b, 2.2f), 1).gamma;
            }
            Shapes.SetColor(m, c); m.SetFloat("_Parallax", Snowy(set));
            cache[key] = m; if (!patches) setOf[m] = set;
            if (set == "asphalt" || set == "paving" || set == "cobble" || set == "marks") roads.Add((m, c));
            return m;
        }

        /// How well snow lies on it, plus 2 for grass that turns with the year, plus 4 for roads that shimmer (Surf.shader).
        static float Snowy(string set) => set switch
        {
            "grass" => 3, "asphalt" => 4.42f, "marks" => 4.30f, "paving" => 0.66f, "cobble" => 0.62f, "slabs" => 0.7f, "concrete" => 0.75f, "gravel" => 0.9f, "dirt" => 1,
            "shingle" => 1, "rooftile" => 1, "corrugated" => 0.95f, "ashlar" => 0.95f, "brick" => 0.9f, "stucco" => 0.9f, "timber" => 0.85f, "boards" => 0.8f, "siding" => 0.9f, "brushed" => 0.6f, _ => 0
        };

        static readonly Dictionary<Material, string> setOf = new Dictionary<Material, string>();
        static readonly Dictionary<Material, Material> flat = new Dictionary<Material, Material>();
        /// The same surface as you see it from hundreds of metres away: its average color, no pattern. Everything flat then shares
        /// one material (Kit's color chart). Anything that isn't one of these surfaces comes back as it is.
        public static Material Flat(Material m, bool ground = false)
        {
            if (m == null) return m; if (!setOf.TryGetValue(m, out var set)) { if (!ground || !m.name.StartsWith("Surf ") || !sets.ContainsKey(set = m.name.Substring(5))) return m; } if (flat.TryGetValue(m, out var f) && f != null) return f;
            var c = m.GetColor("_BaseColor").linear; var s = sets[set]; return flat[m] = Shapes.Mat(new Color(c.r * s.r, c.g * s.g, c.b * s.b, 1).gamma, 0.15f);
        }

        /// What a surface comes down to from half a kilometer off: its average color when it's dry, and how the weather lies on it (_Parallax).
        public static bool FromAfar(Material m, out Color color, out float weather)
        {
            color = default; weather = 0; if (m == null || !m.name.StartsWith("Surf ") || !m.HasProperty("_Parallax")) return false; string set = m.name.Substring(5); weather = m.GetFloat("_Parallax");
            if (set == "painted") { color = m.GetColor("_BaseColor"); return color.a > 0.99f; }
            if (!sets.TryGetValue(set, out var s)) return false; var c = m.GetColor("_BaseColor"); foreach (var (road, dry) in roads) if (road == m) { c = dry; break; }
            c = c.linear; color = new Color(c.r * s.r, c.g * s.g, c.b * s.b, 1).gamma; return true;
        }

        /// A surface of many colors, each a dot on a chart, that weather lies on as it does on the real thing (ShapeShelfInk.cs).
        public static Material Charted(Texture2D chart, float weather, float shine)
        {
            if (!Ready || painted == null) return null; var m = new Material(painted) { name = "Far paint " + weather + " " + shine }; m.SetTexture("_BaseMap", chart); m.SetTextureScale("_BaseMap", Vector2.one); m.SetTexture("_BumpMap", null); m.SetFloat("_BumpScale", 0);
            Shapes.SetColor(m, Color.white); m.SetFloat("_Parallax", weather); m.SetFloat("_Smoothness", shine); if (weather > 3.9f) wetFar.Add((m, shine)); wetNow = -1; return m;
        }
        static readonly List<(Material m, float shine)> wetFar = new List<(Material, float)>();

        /// The average (linear) color of ground made with the grass surface.
        public static Color GrassColor(Material m) { var c = m.GetColor("_BaseColor").linear; var s = sets["grass"]; return new Color(c.r * s.r, c.g * s.g, c.b * s.b, 1); }

        public static Material Get(string set, string hex, float zoom = 1, bool patches = false, float bump = 1, float shine = 1)
            => Get(set, Shapes.Hex(hex), zoom, patches, bump, shine) ?? Shapes.Mat(Shapes.Hex(hex), 0.2f);

        /// The up-close version of a plain color for solid boxes: browns get wood grain, everything
        /// matte gets the faint unevenness real paint and plastic have. Floors used on a box become
        /// solid wood or poured concrete instead of planks or paving.
        public static Material OnBox(Material m)
        {
            if (m == null || !Ready) return m;
            if (onBoxes.TryGetValue(m, out var done) && done != null) return done;
            var twin = m;
            if (m.name.StartsWith("Surf "))
            {
                var c = m.GetColor("_BaseColor").linear;
                if (m.name == "Surf planks") twin = Get("timber", Mean("planks", c)) ?? m;
                else if (m.name == "Surf paving") twin = Get("concrete", Mean("paving", c)) ?? m;
            }
            else if (Shapes.IsPlain(m, out var color, out float smooth))
            {
                Color.RGBToHSV(color, out float h, out float sat, out float v);
                bool wood = h > 0.03f && h < 0.115f && sat > 0.3f && sat < 0.78f && v > 0.16f && v < 0.82f && smooth > 0.04f && smooth < 0.62f;
                if (wood) twin = Get("timber", color, 1, false, 1, Mathf.Lerp(0.6f, 1.5f, smooth / 0.6f)) ?? m;
                else if (smooth < 0.7f && painted != null && color.a > 0.99f)
                {
                    twin = new Material(painted) { name = "Surf painted" };
                    twin.SetTexture("_BumpMap", Map("micro_n")); twin.SetFloat("_Parallax", 0.8f);
                    twin.SetFloat("_BumpScale", smooth < 0.3f ? 1.1f : 0.6f);
                    twin.SetTextureScale("_BaseMap", Vector2.one * 4);
                    Shapes.SetColor(twin, color);
                    twin.SetFloat("_Smoothness", smooth);
                }
            }
            onBoxes[m] = twin;
            return twin;
        }

        static Color Mean(string set, Color tint) { var s = sets[set]; return new Color(tint.r * s.r, tint.g * s.g, tint.b * s.b, 1).gamma; }

        static float wetNow = -1;

        /// 0 dry, 1 soaked: roads and sidewalks darken and turn shiny. One value for the whole
        /// game, so grip and looks always agree.
        public static float Wet
        {
            get => Mathf.Max(0, wetNow);
            set
            {
                value = Mathf.Clamp01(value);
                if (Mathf.Abs(value - wetNow) < 0.01f) return;
                wetNow = value;
                foreach (var (m, dry) in roads)
                {
                    if (m == null) continue;
                    Shapes.SetColor(m, Color.Lerp(dry, new Color(dry.r * 0.5f, dry.g * 0.5f, dry.b * 0.52f, 1), value));
                    m.SetFloat("_Smoothness", 1 + value * 3.2f);
                    m.SetFloat("_BumpScale", Mathf.Lerp(1, 0.35f, value));
                }
                foreach (var (m, shine) in wetFar) if (m != null) { Shapes.SetColor(m, Color.Lerp(Color.white, new Color(0.5f, 0.5f, 0.52f, 1), value)); m.SetFloat("_Smoothness", Mathf.Lerp(shine, 0.6f, value)); }
            }
        }

        static Material sea;

        /// Moving water. deep is its color out in the middle; calm 1 is a pool, 0 is the open sea; clear 1 shows the tiles at the bottom.
        /// bottom is the least depth to draw it as having, for water laid flat on the ground.
        public static Material Water(string deep, float calm = 0.5f, float bottom = -1, float clear = 0)
        {
            if (bottom < 0) bottom = calm > 0.2f ? 0.7f : 0;
            string key = "sea" + deep + calm + bottom + "/" + clear;
            if (cache.TryGetValue(key, out var m) && m != null) return m;
            if (sea == null) sea = Resources.Load<Material>("PocketPet/Sea");
            if (sea == null) return Shapes.Mat(Shapes.Hex(deep), 0.92f);
            m = new Material(sea) { name = "Surf sea" };
            m.SetTexture("_Waves", Map("water_n"));
            m.SetTexture("_Foam", Map("sky_l"));
            Shapes.SetColor(m, Shapes.Hex(deep));
            m.SetFloat("_Calm", calm); m.SetFloat("_Floor", bottom); m.SetFloat("_Clear", clear);
            cache[key] = m;
            return m;
        }
    }
}
