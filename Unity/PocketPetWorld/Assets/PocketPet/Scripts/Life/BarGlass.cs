using UnityEngine;

namespace PocketPet
{
    /// What you drink out of: a beer bottle, a pint, a whiskey tumbler with a big ice cube, a martini. Each stands on its
    /// own bottom (the origin), and what's in it goes down as you drink.
    public static class BarGlass
    {
        static Vector2 P(float r, float y) => new Vector2(r, y);
        static Material glass, brown, beer, foam, whiskey, gin, ice;

        static void Ready()
        {
            if (glass != null) return;
            glass = BongArt.Clear("Bar glass", new Color(0.90f, 0.95f, 0.97f, 0.20f), 3040); brown = BongArt.Clear("Brown bottle", new Color(0.30f, 0.13f, 0.03f, 0.86f), 3040);
            beer = Shapes.Mat(Shapes.Hex("#D98E1F"), 0.85f); foam = Shapes.Mat(Shapes.Hex("#FBF3DF"), 0.15f); whiskey = BongArt.Clear("Whiskey", new Color(0.66f, 0.30f, 0.05f, 0.80f), 3012); gin = BongArt.Clear("Gin", new Color(0.86f, 0.92f, 0.88f, 0.42f), 3012); ice = BongArt.Clear("Ice", new Color(0.93f, 0.97f, 1, 0.48f), 3016);
        }

        static Transform Drink(Transform t) { var l = new GameObject("Drink").transform; l.SetParent(t, false); return l; }

        public static void Bottle(Transform t)
        {
            Ready(); t.localPosition = Vector3.zero;
            BongArt.Turned(t, "Beer bottle", brown, 26, P(0, 0), P(0.029f, 0), P(0.0305f, 0.003f), P(0.0305f, 0.118f), P(0.0285f, 0.136f), P(0.0200f, 0.158f), P(0.0145f, 0.176f), P(0.0130f, 0.205f), P(0.0130f, 0.216f), P(0.0148f, 0.219f), P(0.0148f, 0.226f), P(0.0115f, 0.228f), P(0.0100f, 0.226f));
            BongArt.Turned(t, "Beer label", Shapes.Mat(Shapes.Hex("#F3E9CF"), 0.25f), 26, P(0.0306f, 0.030f), P(0.0310f, 0.031f), P(0.0310f, 0.104f), P(0.0306f, 0.105f));
            BongArt.Turned(t, "Beer stripe", Shapes.Mat(Shapes.Hex("#1F5B4A"), 0.35f), 26, P(0.0311f, 0.050f), P(0.0313f, 0.051f), P(0.0313f, 0.084f), P(0.0311f, 0.085f));
            BongArt.Turned(t, "Beer neck label", Shapes.Mat(Shapes.Hex("#C9A227"), 0.6f), 22, P(0.0160f, 0.172f), P(0.0149f, 0.178f), P(0.0136f, 0.200f), P(0.0131f, 0.201f));
        }

        public static void Pint(Transform t)
        {
            Ready(); t.localPosition = Vector3.zero;
            BongArt.Turned(t, "Pint", glass, 30, P(0, 0), P(0.030f, 0), P(0.0315f, 0.003f), P(0.0385f, 0.100f), P(0.0415f, 0.112f), P(0.0425f, 0.150f), P(0.0405f, 0.150f));
            var l = Drink(t); BongArt.Turned(l, "Beer", beer, 26, P(0, 0.008f), P(0.0290f, 0.008f), P(0.0360f, 0.100f), P(0.0385f, 0.112f), P(0.0390f, 0.124f), P(0, 0.124f)); BongArt.Turned(l, "Foam", foam, 26, P(0.0391f, 0.120f), P(0.0397f, 0.126f), P(0.0395f, 0.140f), P(0.030f, 0.146f), P(0, 0.147f));
        }

        public static void Tumbler(Transform t)
        {
            Ready(); t.localPosition = Vector3.zero;
            BongArt.Turned(t, "Tumbler", glass, 30, P(0, 0), P(0.0355f, 0), P(0.0375f, 0.003f), P(0.0395f, 0.086f), P(0.0385f, 0.088f), P(0.0375f, 0.086f), P(0.0352f, 0.014f), P(0, 0.012f));
            BongArt.Turned(Drink(t), "Whiskey", whiskey, 26, P(0, 0.0125f), P(0.0345f, 0.0145f), P(0.0358f, 0.044f), P(0, 0.044f)); var c = Shapes.RoundedBox(t, new Vector3(0.004f, 0.034f, -0.003f), new Vector3(0.034f, 0.034f, 0.034f), ice, "Ice", false, 0.004f); c.GetComponent<MeshRenderer>().sharedMaterial = ice; c.transform.localRotation = Quaternion.Euler(8, 24, 5);
        }

        public static void Martini(Transform t)
        {
            Ready(); t.localPosition = Vector3.zero;
            BongArt.Turned(t, "Martini glass", glass, 30, P(0, 0), P(0.034f, 0), P(0.035f, 0.002f), P(0.010f, 0.006f), P(0.0035f, 0.014f), P(0.0032f, 0.098f), P(0.0060f, 0.104f), P(0.0530f, 0.160f), P(0.0515f, 0.160f));
            BongArt.Turned(Drink(t), "Gin", gin, 26, P(0.004f, 0.105f), P(0.0430f, 0.151f), P(0, 0.151f)); Shapes.Ball(t, new Vector3(0.012f, 0.146f, 0.005f), 0.016f, Shapes.Mat(Shapes.Hex("#7F8C32"), 0.7f), "Olive"); var pick = Shapes.Cylinder(t, new Vector3(0.022f, 0.153f, 0.006f), new Vector3(0.002f, 0.036f, 0.002f), Shapes.Mat(Shapes.Hex("#C9A06A"), 0.2f), "Pick"); pick.transform.localRotation = Quaternion.Euler(0, 0, -62);
        }

        /// From the bottom to the rim.
        public static float Tall(Transform prop) => prop.name switch { "Prop beer" => 0.228f, "Prop pint" => 0.15f, "Prop whiskey" => 0.088f, "Prop martini" => 0.16f, "Prop cup" => 0.13f, _ => 0.1f };
        /// Where its bottom is from the prop's own middle (the older mug and cup hang a little off it).
        public static Vector3 Foot(Transform prop) { var inner = prop.childCount > 0 ? prop.GetChild(0).localPosition : Vector3.zero; return inner == Vector3.zero ? inner : inner - Vector3.up * Tall(prop) * 0.5f; }
        /// How much is left in it, 0..1.
        public static void Level(Transform prop, float full) { var l = prop.childCount > 0 ? prop.GetChild(0).Find("Drink") : null; if (l == null) return; l.gameObject.SetActive(full > 0.04f); if (prop.name != "Prop martini") l.localScale = new Vector3(1, Mathf.Max(0.05f, full), 1); }
    }
}
