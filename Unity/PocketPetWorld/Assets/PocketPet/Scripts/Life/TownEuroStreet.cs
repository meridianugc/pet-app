using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What stands in the streets, gardens and fields abroad: trees, lamps, parked cars and scooters,
    /// sidewalks with their curbs, benches and drains. Each has a light shape for far off and a real
    /// one that takes its place as you come near (TownEuro.cs puts them up and takes them down).
    public partial class Town
    {
        public enum EuroPlant { Plane, Linden, Birch, Umbrella, Cypress, Spruce, Pine, Olive, Lemon, Bush, Flowers, Oleander, SnowSpruce, BareBirch, Cherry, Date }

        class EuroTreeSpot { public Vector3 At; public EuroPlant Kind; public float High; public int Seed; public bool Real; }
        const int RealTrees = 40;      // in one block; past that they keep their light shapes (forests are in EuroForest.cs)

        /// The block a loose thing belongs to: the one being filled when it stands in or round it, else its patch of country.
        static EuroBlock Nearby(Abroad.Land l, Vector3 at)
        {
            if (euroOpen != null && euroLand == (l.Base ?? l) && euroOpen.Land.width > 0)
            {
                var a = euroOpen.Land; float x = at.x - euroOpen.At.x, z = at.z - euroOpen.At.z; const float e = 9;
                if (x > a.xMin - e && x < a.xMax + e && z > a.yMin - e && z < a.yMax + e) return euroOpen;
            }
            return Loose(l, at);
        }

        public static void EuroTree(Abroad.Land l, Vector3 at, EuroPlant kind, float high)
        {
            if (Basement.Driveway(at.x, at.z)) return;      // nothing grows on the way down to a garage
            var b = Nearby(l, at); int seed = Mathf.Abs(Mathf.RoundToInt(at.x * 13 + at.z * 29));
            int real = 0; foreach (var t in b.Trees) if (t.Real) real++;
            b.Trees.Add(new EuroTreeSpot { At = at, Kind = kind, High = high, Seed = seed, Real = real < RealTrees });
            Grow(b, at - new Vector3(2, 0, 2)); Grow(b, at + new Vector3(2, high, 2));
        }

        /// A thing with two shapes: `far` until you're close, then `near`. Both are handed the point to build at.
        public static void EuroSwap(Abroad.Land l, Vector3 at, float reach, float high, System.Action<Kit, Vector3> far, System.Action<Kit, Vector3> near)
        {
            var b = Nearby(l, at); var from = at - b.At;
            if (far != null) b.Far.Add(k => far(k, from));
            if (near != null) b.Props.Add(k => near(k, at));
            Grow(b, at - new Vector3(reach, 0, reach)); Grow(b, at + new Vector3(reach, high, reach));
        }

        // ---------- Trees ----------

        /// The light shape of a tree: a trunk and a few clumps of leaves.
        static void FarTree(Kit k, Vector3 at, EuroTreeSpot t)
        {
            float h = t.High; int s = t.Seed; var up = Vector3.up;
            if (Trees.Material != null && t.Kind != EuroPlant.BareBirch && t.Kind != EuroPlant.Cypress && t.Kind != EuroPlant.Date)
            {
                // Its leaves are in FarTrees; an umbrella pine still needs its bare trunk.
                if (t.Kind == EuroPlant.Umbrella) k.Tube(Pt("#7A5A48", 0.1f), at, at + up * 0.66f * h, 0.03f * h, 6, false, 0.02f * h);
                return;
            }
            var bark = Pt(t.Kind == EuroPlant.Birch ? "#E6E1D6" : "#6A5444", 0.12f);
            Material G(string a, string b2) => Pt(s % 2 == 0 ? a : b2, 0.08f);
            void Clump(Material m, Vector3 c, float r, float high, int sides = 7) { k.Dome(m, c, r, high * 0.62f, sides, 2); k.Dome(m, c, r, -high * 0.38f, sides, 1); }
            switch (t.Kind)
            {
                case EuroPlant.Cypress:
                {
                    var g = G("#33502E", "#2B4629"); k.Cyl(bark, at, 0.02f * h, 0.12f * h, 5, false);
                    k.Cyl(g, at + up * 0.07f * h, 0.045f * h, 0.2f * h, 8, false, 0.5f, 0.1f * h); k.Cyl(g, at + up * 0.27f * h, 0.1f * h, 0.35f * h, 8, false, 0.5f, 0.075f * h); k.Cyl(g, at + up * 0.62f * h, 0.075f * h, 0.38f * h, 8, false, 0.5f, 0.004f * h);
                    break;
                }
                case EuroPlant.Spruce: case EuroPlant.Pine:
                {
                    var g = G("#2F4B34", "#38563A"); var g2 = G("#3B5C3E", "#2F4B34"); k.Cyl(bark, at, 0.018f * h, 0.3f * h, 5, false); const int tiers = 5; int sides = 9;
                    for (int i = 0; i < tiers; i++) { float f = i / (float)tiers, r = (1 - f * 0.82f) * 0.2f * h; k.Cyl(i % 2 == 0 ? g : g2, at + up * (0.12f + f * 0.72f) * h, r, 0.3f * h * (1 - f * 0.4f), sides, false, 0.5f, 0.012f * h); }
                    break;
                }
                case EuroPlant.SnowSpruce:
                {
                    var g = G("#2C4431", "#34503A"); var w = Pt("#EDF3F8", 0.2f); k.Cyl(bark, at, 0.018f * h, 0.2f * h, 5, false); const int tiers = 5;
                    for (int i = 0; i < tiers; i++) { float f = i / (float)tiers, r = (1 - f * 0.82f) * 0.2f * h, y = (0.1f + f * 0.74f) * h, high = 0.28f * h * (1 - f * 0.4f); k.Cyl(g, at + up * y, r, high, 8, false, 0.5f, 0.012f * h); k.Cyl(w, at + up * (y + high * 0.2f), r * 0.86f, high * 0.7f, 8, false, 0.5f, r * 0.14f); }
                    break;
                }
                case EuroPlant.Date: DatePalm(k, at, h, s, false); break;
                case EuroPlant.BareBirch:
                {
                    k.Tube(Pt("#E6E1D6", 0.12f), at, at + up * h, 0.02f * h, 6, false, 0.006f * h); for (int i = 0; i < 6; i++) { float a = i * 2.4f + s, y = (0.4f + i * 0.09f) * h; k.Tube(Pt("#5E4F44", 0.1f), at + up * y, at + V(Mathf.Cos(a) * 0.17f * h, y + 0.2f * h, Mathf.Sin(a) * 0.17f * h), 0.008f * h, 4, false, 0.003f * h); }
                    break;
                }
                case EuroPlant.Umbrella:
                {
                    var g = G("#4C6A38", "#425F35"); k.Tube(bark, at, at + up * 0.72f * h + V(0.02f * h, 0, 0), 0.028f * h, 6, false, 0.018f * h);
                    for (int i = 0; i < 4; i++) { float a = i * 1.571f + s; k.Tube(bark, at + up * 0.62f * h, at + V(Mathf.Cos(a) * 0.2f * h, 0.82f * h, Mathf.Sin(a) * 0.2f * h), 0.012f * h, 4, false); }
                    k.Dome(g, at + up * 0.8f * h, 0.38f * h, 0.17f * h, 11, 3); k.Dome(g, at + up * 0.8f * h, 0.38f * h, -0.05f * h, 11, 1); for (int i = 0; i < 5; i++) { float a = i * 1.257f + s; Clump(g, at + V(Mathf.Cos(a) * 0.24f * h, 0.84f * h, Mathf.Sin(a) * 0.24f * h), 0.15f * h, 0.16f * h); }
                    break;
                }
                case EuroPlant.Bush: case EuroPlant.Flowers: case EuroPlant.Oleander:
                    Clump(G("#4B7238", "#58803F"), at + up * h * 0.35f, h * 0.55f, h); break;
                default:
                {
                    var (a1, a2) = t.Kind == EuroPlant.Olive ? ("#7F8F66", "#8A9A72") : t.Kind == EuroPlant.Lemon ? ("#3F6E34", "#4A7A3A") : t.Kind == EuroPlant.Birch ? ("#7FA04C", "#8CAA55") : ("#5B7F3C", "#668A42");
                    var g = G(a1, a2); var g2 = G(a2, a1); float w = t.Kind == EuroPlant.Birch ? 0.2f : t.Kind == EuroPlant.Olive || t.Kind == EuroPlant.Lemon ? 0.4f : 0.3f, low = t.Kind == EuroPlant.Olive || t.Kind == EuroPlant.Lemon ? 0.55f : 0.6f;
                    k.Cyl(bark, at, 0.03f * h, low * h, 6, false, 0.5f, 0.018f * h); Clump(g, at + up * (low + 0.08f) * h, w * h * 0.85f, (1 - low) * h);
                    for (int i = 0; i < 4; i++) { float a = i * 1.571f + s; Clump(i % 2 == 0 ? g : g2, at + V(Mathf.Cos(a) * w * 0.55f * h, (low + (i % 2 == 0 ? 0 : 0.09f)) * h, Mathf.Sin(a) * w * 0.55f * h), w * 0.6f * h, 0.28f * h); }
                    if (t.Kind == EuroPlant.Lemon) for (int i = 0; i < 7; i++) { float a = i * 0.9f + s; k.Dome(Pt("#F2D43A", 0.3f), at + V(Mathf.Cos(a) * w * 0.98f * h, (low + 0.02f + i % 3 * 0.06f) * h, Mathf.Sin(a) * w * 0.98f * h), 0.07f, 0.12f, 5, 2); }
                    break;
                }
            }
        }

        /// Which grown tree a spot gets, how big, and how far up its crown starts. False for the ones drawn in NearTreeParts.
        static bool Grown(EuroTreeSpot t, out Trees.Kind kind, out Vector3 size, out float lift)
        {
            float h = t.High; int s = t.Seed; size = new Vector3(h * 0.7f, h, h * 0.7f); lift = 0; kind = Trees.Kind.Linden;
            switch (t.Kind)
            {
                case EuroPlant.BareBirch: case EuroPlant.Cypress: case EuroPlant.Date: return false;
                case EuroPlant.SnowSpruce: kind = Trees.Kind.Spruce; size = new Vector3(h * 0.5f, h, h * 0.5f); break;
                case EuroPlant.Cherry: kind = Trees.Kind.Linden; size = new Vector3(h * 1.1f, h, h * 1.1f); break;
                case EuroPlant.Spruce: kind = Trees.Kind.Spruce; break;
                case EuroPlant.Pine: kind = Trees.Kind.Pine; break;
                case EuroPlant.Umbrella: kind = Trees.Kind.Oak; size = new Vector3(h * 0.8f, h * 0.42f, h * 0.8f); lift = h * 0.58f; break;
                case EuroPlant.Olive: kind = Trees.Kind.Oak; size = new Vector3(h, h, h); break;
                case EuroPlant.Lemon: kind = s % 2 == 0 ? Trees.Kind.Linden : Trees.Kind.Oak; size = new Vector3(h * 0.95f, h, h * 0.95f); break;
                case EuroPlant.Birch: kind = Trees.Kind.Birch; size = new Vector3(h * 0.45f, h, h * 0.45f); break;
                case EuroPlant.Bush: kind = Trees.Kind.Shrub; size = new Vector3(h * 1.2f, h, h * 1.2f); break;
                case EuroPlant.Flowers: case EuroPlant.Oleander: kind = Trees.Kind.Bloom; size = new Vector3(h * 1.2f, h, h * 1.2f); break;
                default: kind = s % 2 == 0 ? Trees.Kind.Linden : Trees.Kind.Oak; break;
            }
            return true;
        }

        /// The real one: a tree with leaves, cut and stretched to its kind.
        static void NearTree(Transform holder, EuroTreeSpot t)
        {
            if (!Grown(t, out var kind, out var size, out float lift)) return;
            var at = t.At + Vector3.up * lift;
            if (Trees.Material == null) { Catalog.Spawn(holder, new[] { "tree-large" }, at, t.Seed % 360, size, false, "Tree"); return; }
            var go = new GameObject("Tree").transform; go.SetParent(holder, false); go.localPosition = at; go.localRotation = Quaternion.Euler(0, t.Seed % 360, 0);
            Trees.Grow(go, kind, size, t.Seed, Coat(t.Kind));
        }

        /// What its leaves carry: snow, blossom, or nothing.
        static Material Coat(EuroPlant kind) => kind == EuroPlant.SnowSpruce ? Trees.Snowy : kind == EuroPlant.Cherry ? Trees.Blossom : Trees.Material;

        /// The same trees from afar, in one shape for each coat. Those with a far shape of their own go into the kit.
        static void FarTrees(Transform holder, EuroBlock b, bool real)
        {
            if (Trees.Material == null) return;
            foreach (var coat in new[] { Trees.Material, Trees.Snowy, Trees.Blossom }) FarTrees(holder, b, real, coat);
        }

        static void FarTrees(Transform holder, EuroBlock b, bool real, Material coat)
        {
            var list = new List<(Trees.Kind, int, Vector3, float, Vector3)>();
            foreach (var t in b.Trees) if (t.Real == real && Coat(t.Kind) == coat && Grown(t, out var kind, out var size, out float lift)) list.Add((kind, t.Seed, t.At - b.At + Vector3.up * lift, t.Seed % 360, size));
            if (list.Count == 0) return;
            // It stands at the foot of the lowest one: the wind moves things by how far up they are.
            float foot = 1e9f; foreach (var t in list) foot = Mathf.Min(foot, t.Item3.y); for (int i = 0; i < list.Count; i++) { var t = list[i]; t.Item3.y -= foot; list[i] = t; }
            var go = new GameObject(real ? "Trees from afar" : "Light trees"); go.transform.SetParent(holder, false); go.transform.localPosition = Vector3.up * foot;
            var mesh = Trees.FromAfar("Trees from afar", list); b.Own.Add(mesh); go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = coat;
        }

        /// What a real tree adds that a model can't: the tall bare trunk of an umbrella pine, lemons.
        static void NearTreeParts(Kit k, EuroTreeSpot t)
        {
            float h = t.High; int s = t.Seed; var at = t.At; var up = Vector3.up;
            if (t.Kind == EuroPlant.Umbrella)
            {
                var bark = Pt("#7A5A48", 0.1f); var a0 = at; for (int i = 1; i <= 5; i++) { var a1 = at + V(Mathf.Sin(s + i * 0.7f) * 0.012f * h, 0.13f * h * i, Mathf.Cos(s + i * 0.9f) * 0.012f * h); k.Tube(bark, a0, a1, (0.032f - i * 0.0022f) * h, 9, false, (0.032f - (i + 1) * 0.0022f) * h); a0 = a1; }
            }
            else if (t.Kind == EuroPlant.Lemon) for (int i = 0; i < 12; i++) { float a = i * 2.4f + s, r = h * (0.24f + i % 3 * 0.05f); var c = at + V(Mathf.Cos(a) * r, h * (0.5f + i % 5 * 0.07f), Mathf.Sin(a) * r); var m = Pt("#F2D13A", 0.35f); k.Dome(m, c, 0.05f, 0.07f, 7, 3); k.Dome(m, c, 0.05f, -0.07f, 7, 3); }
            else if (t.Kind == EuroPlant.Cypress)
            {
                // A tight dark flame: a solid heart, and sprays of needles pressed upward all round it.
                var heart = Pt("#22381F", 0.05f); var greens = new[] { Pt("#2F4B2A", 0.08f), Pt("#3A5932", 0.08f), Pt("#29422A", 0.08f) }; k.Tube(Pt("#6A5444", 0.12f), at, at + up * 0.12f * h, 0.018f * h, 8, false);
                float Wide(float f) => (f < 0.22f ? Mathf.Lerp(0.05f, 0.092f, f / 0.22f) : 0.092f * Mathf.Sqrt(Mathf.Max(0, 1 - Mathf.Pow((f - 0.22f) / 0.78f, 1.7f)))) * h;
                for (int i = 0; i < 9; i++) { float f0 = i / 9f, f1 = (i + 1) / 9f; k.Cyl(heart, at + up * (0.06f + f0 * 0.92f) * h, Wide(f0) * 0.86f, 0.92f / 9 * h, 10, false, 0.5f, Mathf.Max(0.004f * h, Wide(f1) * 0.86f)); }
                for (int i = 0; i < 170; i++)
                {
                    float f = i / 170f, a = i * 2.4f + s, w = Wide(f), tall = (0.075f + (i * 7 + s) % 5 * 0.008f) * h; var o = V(Mathf.Cos(a), 0, Mathf.Sin(a)); var z = V(-o.z, 0, o.x) * h * 0.021f;
                    var b0 = at + up * (0.05f + f * 0.9f) * h + o * w * 0.8f; var mid = b0 + up * tall * 0.45f + o * h * 0.012f; var tip = b0 + up * tall + o * (Wide(Mathf.Min(1, f + 0.07f)) - w * 0.86f); var m = greens[(i * 5 + s) % 3];
                    k.Quad(m, b0, mid - z, tip, mid + z, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(m, b0, mid + z, tip, mid - z, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                }
            }
            else if (t.Kind == EuroPlant.Date) DatePalm(k, at, h, s, true);
            else if (t.Kind == EuroPlant.BareBirch)
            {
                var pale = Pt("#E9E5DB", 0.15f); var mark = Pt("#3A3430", 0.1f); var twig = Pt("#54443A", 0.1f); var top = at + V(0.03f * h, h, 0.02f * h); k.Tube(pale, at, top, 0.019f * h, 8, false, 0.004f * h);
                for (int i = 0; i < 10; i++) { float a = i * 1.9f + s, y = 0.06f + i * 0.07f; k.Box(mark, Vector3.Lerp(at, top, y) + V(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.016f * h * (1 - y * 0.7f), V(0.02f, 0.03f, 0.09f), -a * Mathf.Rad2Deg); }
                for (int i = 0; i < 12; i++)
                {
                    float a = i * 2.4f + s, y = 0.34f + i * 0.052f, r = (1.1f - y) * 0.26f * h; var b0 = Vector3.Lerp(at, top, y); var o = V(Mathf.Cos(a), 0, Mathf.Sin(a)); var b1 = b0 + o * r + up * r * 0.9f; k.Tube(twig, b0, b1, 0.0065f * h, 5, false, 0.003f * h);
                    for (int j = 0; j < 4; j++) { var c = Vector3.Lerp(b0, b1, 0.4f + j * 0.19f); float g = a + (j % 2 == 0 ? 0.9f : -0.9f); k.Tube(twig, c, c + V(Mathf.Cos(g), 0.45f - j * 0.16f, Mathf.Sin(g)) * r * 0.45f, 0.0025f * h, 3, false, 0.001f * h); }
                }
            }
        }

        // ---------- Lamps ----------

        /// kind 0: an iron post with one lantern. 1: a tall one with two arms, for the avenues. 2: the north's, with milk-glass globes.
        public static void EuroLamp(Abroad.Land l, Vector3 at, int kind, float yaw = 0) { if (Basement.Driveway(at.x, at.z)) return; if (Nations.Id(l.Id) == "japan") kind = 3; var b = Nearby(l, at); b.Posts.Add((at - b.At, kind, yaw)); Grow(b, at); }

        static void LampPost(Kit k, List<Renderer> glows, Vector3 at, int kind, float yaw) =>
            k.Beside(t => PocketPet.Pole.Stand(t, "euro" + kind, at, Quaternion.Euler(0, yaw, 0), kind == 3 ? 6.6f : kind == 1 ? 5.9f : 4.4f, kind == 0 ? Vector3.zero : Vector3.right, glows, (post, bulb, glare) => LampPost(post, bulb, glare, kind)));

        static void LampPost(Kit k, Kit lit, Kit glare, int kind)
        {
            if (kind == 3)
            {
                // A plain steel mast with one flat lamp on an arm.
                var mast = Pt("#8E969C", 0.55f); var led = Shapes.Glow(Shapes.Hex("#F4F6FF")); k.Cyl(mast, Vector3.zero, 0.16f, 0.5f, 10, true, 0.5f, 0.12f); k.Cyl(mast, V(0, 0.5f, 0), 0.085f, 5.9f, 10, false, 0.5f, 0.055f); k.Tube(mast, V(0, 6.3f, 0), V(0.5f, 6.52f, 0), 0.045f, 7); k.Box(mast, V(0.95f, 6.55f, 0), V(1, 0.09f, 0.3f), 0, 1, true, true); k.Box(Pt("#EDEFF2", 0.6f), V(1, 6.5f, 0), V(0.74f, 0.03f, 0.24f), 0, 1, true, true); lit.Box(led, V(1, 6.49f, 0), V(0.75f, 0.035f, 0.25f), 0, 1, true, true); k.Box(Pt("#2E5E3E", 0.4f), V(0, 1.6f, 0.1f), V(0.16f, 0.3f, 0.02f));
                const float r = 6; var m = V(0.9f, 0.09f, 0); glare.Quad(LampPool, m + V(-r, 0, -r), m + V(-r, 0, r), m + V(r, 0, r), m + V(r, 0, -r), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); return;
            }
            var iron = Pt(kind == 2 ? "#1E2A26" : "#23262A", 0.5f); var up = Vector3.up; var glass = Shapes.Glow(Shapes.Hex(kind == 2 ? "#FFEBC4" : "#FFDCA0")); var dim = Pt("#EDE4CC", 0.6f); var c = Vector3.zero; float high = kind == 1 ? 5.6f : 3.9f;
            k.Cyl(iron, c, 0.21f, 0.14f, 8); k.Cyl(iron, c + up * 0.14f, 0.15f, 0.55f, 8, true, 0.5f, 0.1f); k.Cyl(iron, c + up * 0.69f, 0.125f, 0.07f, 8); k.Cyl(iron, c + up * 0.76f, 0.075f, high - 0.76f, 7, false, 0.5f, 0.05f); k.Cyl(iron, c + up * high * 0.62f, 0.09f, 0.06f, 8);
            void Lantern(Vector3 at)
            {
                if (kind == 2)
                {
                    k.Cyl(iron, at - up * 0.06f, 0.09f, 0.08f, 8); k.Dome(dim, at + up * 0.2f, 0.19f, 0.19f, 9, 3); k.Dome(dim, at + up * 0.2f, 0.19f, -0.17f, 9, 3); k.Cyl(iron, at + up * 0.37f, 0.06f, 0.07f, 6, true, 0.5f, 0.02f);
                    lit.Dome(glass, at + up * 0.2f, 0.196f, 0.196f, 9, 3); lit.Dome(glass, at + up * 0.2f, 0.196f, -0.176f, 9, 3); return;
                }
                k.Cyl(iron, at, 0.1f, 0.05f, 6); k.Cyl(dim, at + up * 0.05f, 0.11f, 0.4f, 6, false, 0.5f, 0.19f); lit.Cyl(glass, at + up * 0.05f, 0.115f, 0.4f, 6, false, 0.5f, 0.195f);
                k.Cyl(iron, at + up * 0.45f, 0.23f, 0.17f, 6, true, 0.5f, 0.07f); k.Cyl(iron, at + up * 0.62f, 0.05f, 0.14f, 6, true, 0.5f, 0.015f);
                for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3; k.Tube(iron, at + V(Mathf.Cos(a) * 0.115f, 0.05f, Mathf.Sin(a) * 0.115f), at + V(Mathf.Cos(a) * 0.198f, 0.45f, Mathf.Sin(a) * 0.198f), 0.009f, 3, false); }
            }
            if (kind == 0) Lantern(c + up * high);
            else
            {
                float reach = kind == 1 ? 0.75f : 0.42f; foreach (int q in new[] { -1, 1 })
                {
                    Vector3 A(float t) => c + up * (high - 0.65f + 0.6f * Mathf.Sin(t * Mathf.PI * 0.5f)) + V(q * reach * t, 0, 0);
                    for (int i = 0; i < 4; i++) k.Tube(iron, A(i / 4f), A((i + 1) / 4f), 0.03f, 5, false); Lantern(A(1));
                }
                k.Cyl(iron, c + up * high, 0.05f, 0.35f, 6, true, 0.5f, 0.01f);
            }
            float w = kind == 1 ? 5.5f : 4.2f; glare.Quad(LampPool, c + V(-w, 0.09f, -w), c + V(-w, 0.09f, w), c + V(w, 0.09f, w), c + V(w, 0.09f, -w), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
        }

        // ---------- Cars and scooters ----------

        static readonly string[] EuroPaints = { "#E8E4DC", "#B8342B", "#2C3E5C", "#6E7B5A", "#D9A441", "#1E1E24", "#8FA3B3", "#F0EEE6", "#7FB2B8", "#5A2F36" };

        /// kind 0: a little round city car. 1: a square estate car.
        public static void EuroCar(Abroad.Land l, Vector3 at, float yaw, int kind)
        {
            int h = Mathf.Abs(Mathf.RoundToInt(at.x * 7 + at.z * 17)); var hex = EuroPaints[h % EuroPaints.Length];
            EuroSwap(l, at, 2.4f, 1.6f, (k, p) => CarShape(k, p, yaw, hex, kind, false), (k, p) => CarShape(k, p, yaw, hex, kind, true));
        }

        static void CarShape(Kit k, Vector3 at, float yaw, string hex, int kind, bool near)
        {
            var q = Quaternion.Euler(0, yaw, 0); float sz = kind == 1 ? 1.25f : 1, sx = kind == 1 ? 1.06f : 1, belt = kind == 1 ? 0.92f : 0.95f, roof = kind == 1 ? 1.44f : 1.47f;
            Vector3 A(float x, float y, float z) => at + q * V(x * sx, y, z * sz);
            var paint = Pt(hex, 0.6f); var glass = Pt("#1F2C33", 0.85f); var black = Pt("#1A1B1D", 0.3f); var chrome = Pt("#C9CDD1", 0.8f); var tire = Pt("#18191A", 0.15f);
            // From tail to nose: how far along, how wide, how low, how high.
            var ring = kind == 1
                ? new[] { (-1.84f, 0.72f, 0.36f, 0.88f), (-1.78f, 0.8f, 0.26f, 0.92f), (-1.1f, 0.82f, 0.22f, 0.92f), (0f, 0.82f, 0.2f, 0.92f), (0.72f, 0.82f, 0.2f, 0.92f), (1.4f, 0.81f, 0.24f, 0.88f), (1.74f, 0.78f, 0.28f, 0.82f), (1.82f, 0.7f, 0.36f, 0.76f) }
                : new[] { (-1.8f, 0.62f, 0.42f, 0.74f), (-1.68f, 0.75f, 0.28f, 0.9f), (-1.1f, 0.81f, 0.22f, 0.97f), (0f, 0.82f, 0.2f, 0.95f), (0.75f, 0.82f, 0.2f, 0.93f), (1.35f, 0.79f, 0.24f, 0.86f), (1.68f, 0.71f, 0.3f, 0.75f), (1.8f, 0.58f, 0.42f, 0.62f) };
            Vector3 Pp((float z, float w, float lo, float hi) r, int i, int side) => i == 0 ? A(side * r.w * 0.93f, r.lo, r.z) : i == 1 ? A(side * r.w, Mathf.Lerp(r.lo, r.hi, 0.4f), r.z) : i == 2 ? A(side * r.w * 0.985f, Mathf.Lerp(r.lo, r.hi, 0.78f), r.z) : i == 3 ? A(side * r.w * 0.88f, r.hi, r.z) : A(0, r.hi + 0.035f, r.z);
            void Q(Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d) => k.Quad(m, a, b, c, d, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
            int step = near ? 1 : 2;
            for (int s = 0; s + step < ring.Length + (near ? 0 : 1); s += step)
            {
                var r0 = ring[s]; var r1 = ring[Mathf.Min(ring.Length - 1, s + step)];
                for (int i = 0; i < 4; i += near ? 1 : i == 0 ? 3 : 1) { int j = near ? i + 1 : i == 0 ? 3 : 4; Q(paint, Pp(r1, i, 1), Pp(r1, j, 1), Pp(r0, j, 1), Pp(r0, i, 1)); Q(paint, Pp(r0, i, -1), Pp(r0, j, -1), Pp(r1, j, -1), Pp(r1, i, -1)); }
            }
            var n0 = ring[0]; var n1 = ring[ring.Length - 1]; Q(paint, Pp(n0, 0, -1), Pp(n0, 0, 1), Pp(n0, 3, 1), Pp(n0, 3, -1)); Q(paint, Pp(n1, 0, 1), Pp(n1, 0, -1), Pp(n1, 3, -1), Pp(n1, 3, 1));
            Q(paint, Pp(n0, 0, 1), Pp(n0, 0, -1), Pp(n0, 3, -1), Pp(n0, 3, 1));
            // The cabin: glass all round, the roof on its pillars.
            float b0 = kind == 1 ? -1.74f : -1.42f, b1 = kind == 1 ? 0.62f : 0.88f, t0 = kind == 1 ? -1.6f : -1.0f, t1 = kind == 1 ? 0.12f : 0.18f; const float wb = 0.72f, wt = 0.57f;
            Vector3 B(int side, bool front, float up, float out_ = 0) => A(side * (Mathf.Lerp(wb, wt, up) + out_), Mathf.Lerp(belt, roof, up), Mathf.Lerp(front ? b1 : b0, front ? t1 : t0, up));
            Q(glass, B(1, true, 0), B(-1, true, 0), B(-1, true, 1), B(1, true, 1)); Q(glass, B(1, true, 0), B(1, true, 1), B(-1, true, 1), B(-1, true, 0)); Q(glass, B(-1, false, 0), B(-1, false, 1), B(1, false, 1), B(1, false, 0));
            Q(glass, B(1, true, 0), B(1, true, 1), B(1, false, 1), B(1, false, 0)); Q(glass, B(1, false, 0), B(1, false, 1), B(1, true, 1), B(1, true, 0)); Q(glass, B(-1, false, 0), B(-1, false, 1), B(-1, true, 1), B(-1, true, 0)); Q(glass, B(-1, true, 0), B(-1, true, 1), B(-1, false, 1), B(-1, false, 0));
            Vector3 mid0 = A(0, roof + 0.05f, t0 + 0.08f), mid1 = A(0, roof + 0.05f, t1 - 0.08f); Q(paint, B(-1, false, 1), B(-1, true, 1), mid1, mid0); Q(paint, mid0, mid1, B(1, true, 1), B(1, false, 1)); k.Tri(paint, B(-1, true, 1), B(1, true, 1), mid1, Vector2.zero, Vector2.up, Vector2.right); k.Tri(paint, B(1, false, 1), B(-1, false, 1), mid0, Vector2.zero, Vector2.up, Vector2.right);
            foreach (float z in new[] { -1.12f, 1.16f }) foreach (int e in new[] { -1, 1 })
                {
                    k.Tube(black, A(e * 0.62f, 0.33f, z), A(e * 0.826f, 0.33f, z), 0.345f, near ? 16 : 8); k.Tube(tire, A(e * 0.64f, 0.29f, z), A(e * 0.84f, 0.29f, z), 0.29f, near ? 16 : 8);
                    if (near) { k.Tube(chrome, A(e * 0.8f, 0.29f, z), A(e * 0.85f, 0.29f, z), 0.17f, 12); k.Tube(black, A(e * 0.83f, 0.29f, z), A(e * 0.853f, 0.29f, z), 0.1f, 8); }
                }
            if (!near) return;
            foreach (int e in new[] { -1, 1 })
            {
                foreach (bool f in new[] { true, false }) k.Tube(paint, B(e, f, 0, 0.004f), B(e, f, 1, 0.004f), 0.028f, 5, false); k.Tube(paint, B(e, true, 1), B(e, false, 1), 0.026f, 5, false);
                float pz = kind == 1 ? -0.55f : -0.35f; k.Tube(kind == 1 ? black : paint, A(e * (wb + 0.004f), belt, pz), A(e * (wt + 0.004f), roof, pz + 0.05f), 0.026f, 5, false); if (kind == 1) k.Tube(black, A(e * (wb + 0.004f), belt, -1.15f), A(e * (wt + 0.004f), roof, -1.12f), 0.03f, 5, false);
                // Lamps, handles, mirrors, door lines.
                if (kind == 0) { k.Tube(chrome, A(e * 0.5f, 0.66f, 1.6f), A(e * 0.5f, 0.66f, 1.765f), 0.115f, 12); k.Tube(Pt("#F4F0E2", 0.85f), A(e * 0.5f, 0.66f, 1.7f), A(e * 0.5f, 0.66f, 1.785f), 0.095f, 12); }
                else k.Box(Pt("#F4F0E2", 0.85f), A(e * 0.56f, 0.64f, 1.79f), V(0.3f, 0.15f, 0.12f), q, Vector2.one * 0.5f, true, true);
                k.Box(Pt("#B8261E", 0.7f), A(e * (kind == 1 ? 0.68f : 0.6f), kind == 1 ? 0.68f : 0.63f, kind == 1 ? -1.82f : -1.74f), V(0.12f, kind == 1 ? 0.34f : 0.18f, 0.12f), q, Vector2.one * 0.5f, true, true);
                k.Box(chrome, A(e * 0.815f, 0.78f, kind == 1 ? -0.42f : -0.22f), V(0.025f, 0.025f, 0.15f), q, Vector2.one * 0.5f, true, true); k.Box(paint, A(e * 0.88f, 0.98f, 0.55f), V(0.16f, 0.11f, 0.09f), q, Vector2.one * 0.5f, true, true);
                foreach (float z in kind == 1 ? new[] { 0.5f, -0.55f } : new[] { 0.62f, -0.42f }) k.Box(black, A(e * 0.818f, 0.6f, z), V(0.012f, 0.5f, 0.012f), q, Vector2.one * 0.5f); k.Box(black, A(e * 0.8f, 0.24f, 0), V(0.05f, 0.08f, 1.7f), q, Vector2.one * 0.5f, true, true);
            }
            foreach (int e in new[] { -1, 1 }) { float z = e * 1.8f; k.Tube(kind == 1 ? black : chrome, A(-0.66f, 0.42f, z), A(0.66f, 0.42f, z), 0.045f, 7); k.Box(Pt("#EDEDE6", 0.4f), A(0, 0.47f, z + e * 0.05f), V(0.5f, 0.11f, 0.02f), q, Vector2.one * 0.5f, true, true); k.Box(Pt("#2D5DA8", 0.4f), A(-0.225f, 0.47f, z + e * 0.056f), V(0.05f, 0.11f, 0.02f), q, Vector2.one * 0.5f); }
            k.Box(black, A(0, 0.55f, kind == 1 ? 1.81f : 1.77f), V(0.5f, 0.1f, 0.04f), q, Vector2.one * 0.5f, true, true); k.Tube(chrome, A(-0.4f, belt + 0.03f, b1 + 0.03f), A(0.1f, belt + 0.16f, b1 - 0.12f), 0.01f, 4); k.Tube(black, A(0.45f, 0.25f, -1.7f), A(0.45f, 0.25f, -1.88f), 0.03f, 7);
            if (kind == 1) foreach (int e in new[] { -1, 1 }) k.Tube(black, A(e * 0.5f, roof + 0.07f, -1.45f), A(e * 0.5f, roof + 0.07f, 0), 0.016f, 5);
        }

        /// A little step-through scooter on its stand.
        static void Scooter(Kit k, Vector3 at, float yaw, int h)
        {
            string[] c = { "#7FB2A0", "#C9402F", "#EFE8D8", "#3E5F8A", "#E3B24A" }; var p = new Pen(k, at.x, at.z, yaw, at.y); var paint = Pt(c[h % 5], 0.65f); var black = Pt("#1B1C1E", 0.25f); var seat = Pt("#5A3A26", 0.35f);
            foreach (float z in new[] { -0.55f, 0.58f }) { p.Tube(black, V(-0.05f, 0.21f, z), V(0.05f, 0.21f, z), 0.21f, 14); p.Tube(Nickel, V(-0.055f, 0.21f, z), V(0.055f, 0.21f, z), 0.11f, 10); }
            p.Box(paint, 0, 0.27f, 0.05f, 0.3f, 0.06f, 0.62f); p.Box(paint, 0, 0.5f, -0.45f, 0.34f, 0.4f, 0.62f); p.Box(paint, 0, 0.42f, -0.62f, 0.42f, 0.24f, 0.4f); p.Box(seat, 0, 0.75f, -0.42f, 0.27f, 0.09f, 0.62f);
            p.Tube(paint, V(0, 0.3f, 0.36f), V(0, 0.92f, 0.3f), 0.055f, 8); p.Box(paint, 0, 0.6f, 0.38f, 0.44f, 0.55f, 0.05f); p.Box(paint, 0, 0.45f, 0.58f, 0.14f, 0.08f, 0.44f); p.Box(paint, 0, 1.0f, 0.32f, 0.22f, 0.15f, 0.16f);
            p.Tube(Nickel, V(-0.32f, 1.02f, 0.26f), V(0.32f, 1.02f, 0.26f), 0.014f, 6); foreach (int e in new[] { -1, 1 }) { p.Tube(black, V(e * 0.25f, 1.02f, 0.26f), V(e * 0.35f, 1.02f, 0.26f), 0.02f, 7); p.Tube(Nickel, V(e * 0.24f, 1.02f, 0.26f), V(e * 0.3f, 1.2f, 0.24f), 0.006f, 4); p.Tube(Nickel, V(e * 0.3f, 1.2f, 0.23f), V(e * 0.3f, 1.2f, 0.245f), 0.05f, 9); }
            p.Tube(Pt("#F4F0E2", 0.85f), V(0, 1.0f, 0.38f), V(0, 1.0f, 0.42f), 0.06f, 10); p.Box(Pt("#B8261E", 0.7f), 0, 0.5f, -0.83f, 0.1f, 0.06f, 0.03f); p.Tube(Nickel, V(0.16f, 0.2f, -0.4f), V(0.18f, 0.24f, -0.85f), 0.03f, 7);
        }

        // ---------- Sidewalks ----------

        /// The sidewalk round a block (outer: the whole block from curb to curb, measured from the country's middle),
        /// with granite curbs and a gutter, and close up the drains, bollards, benches, bins, planters, bikes and scooters.
        public static void EuroWalk(Abroad.Land l, Rect outer, float walk, float y, bool north, int seed)
        {
            var b = euroOpen; if (b == null) return;
            var world = l.R(outer.xMin, outer.yMin, outer.xMax, outer.yMax); var r = new Rect(world.x - b.At.x, world.y - b.At.z, world.width, world.height); float y0 = y - b.At.y;
            var slab = Surf.Get("slabs", north ? "#B9B4AA" : "#C4B79E", 1); var curb = Surf.Get("concrete", north ? "#A39E98" : "#CFC6B4", 1.4f); bool japan = Nations.Id(l.Id) == "japan"; if (japan) { slab = Surf.Get("paving", "#B4B2AC", 1) ?? slab; curb = Surf.Get("concrete", "#A9ABAA", 1.4f); } var gutter = japan ? Surf.Get("concrete", "#8E9090", 1.4f) : Surf.Get("cobble", north ? "#6E6A66" : "#6B625A", 1.3f);
            b.Body.Add(k =>
            {
                const float up = 0.09f;
                for (int i = 0; i < 4; i++)
                {
                    var e = new Side(r, i); float cut = i < 2 ? 0 : walk;
                    // Paving, curb and gutter; the long sides take the corners.
                    k.Quad(slab, e.P(cut, y0 + up, -0.3f), e.P(cut, y0 + up, -walk - 0.1f), e.P(e.Wide - cut, y0 + up, -walk - 0.1f), e.P(e.Wide - cut, y0 + up, -0.3f), new Vector2(cut, 0) / 2, new Vector2(cut, walk) / 2, new Vector2(e.Wide - cut, walk) / 2, new Vector2(e.Wide - cut, 0) / 2);
                    e.Box(k, curb, 0, e.Wide, y0 - 0.02f, y0 + up + 0.02f, 0, 0.3f, false);
                    k.Quad(gutter, e.P(-0.4f, y0 + 0.018f, 0.45f), e.P(-0.4f, y0 + 0.018f, 0), e.P(e.Wide + 0.4f, y0 + 0.018f, 0), e.P(e.Wide + 0.4f, y0 + 0.018f, 0.45f), Vector2.zero, new Vector2(0, 0.22f), new Vector2(e.Wide / 2, 0.22f), new Vector2(e.Wide / 2, 0));
                }
            });
            var wr = world;
            b.Props.Add(k =>
            {
                var iron = Pt("#202326", 0.45f); var dark = Pt("#0E0F10", 0.1f); var wood = Sf("timber", north ? "#6E8A6A" : "#7A5238");
                for (int i = 0; i < 4; i++)
                {
                    var e = new Side(wr, i); float top = y + 0.09f; int h = Mathf.Abs(seed * 31 + i * 17); float yaw = Mathf.Atan2(e.Out.x, e.Out.z) * Mathf.Rad2Deg;
                    // Joints in the curb.
                    for (float x = 1; x < e.Wide; x += 1.2f) k.Box(dark, e.P(x, y + 0.06f, -0.15f), V(0.012f, 0.105f, 0.302f), e.Turn, Vector2.one * 0.5f);
                    for (float x = 8 + h % 5; x < e.Wide - 5; x += 26)
                    {
                        k.Box(iron, e.P(x, y + 0.022f, 0.24f), V(0.7f, 0.012f, 0.4f), e.Turn, Vector2.one * 0.5f); for (int j = 0; j < 7; j++) k.Box(dark, e.P(x - 0.27f + j * 0.09f, y + 0.03f, 0.24f), V(0.035f, 0.004f, 0.32f), e.Turn, Vector2.one * 0.5f);
                        k.Disc(iron, e.P(x + 9, y + 0.024f, 2.4f), 0.36f, 18); k.Disc(dark, e.P(x + 9, y + 0.026f, 2.4f), 0.3f, 18); k.Disc(iron, e.P(x + 9, y + 0.028f, 2.4f), 0.28f, 18);
                    }
                    // Bollards guard the corners.
                    foreach (float x in new[] { 1.1f, 2.5f, 3.9f, e.Wide - 3.9f, e.Wide - 2.5f, e.Wide - 1.1f }) { var c = e.P(x, top, -0.45f); k.Cyl(iron, c, 0.09f, 0.08f, 9); k.Cyl(iron, c + V(0, 0.08f, 0), 0.055f, 0.66f, 9, true, 0.5f, 0.045f); k.Cyl(iron, c + V(0, 0.74f, 0), 0.07f, 0.03f, 9); k.Dome(iron, c + V(0, 0.77f, 0), 0.058f, 0.1f, 9, 3); }
                    int slot = 0;
                    for (float x = 9.5f; x < e.Wide - 9; x += 9.3f, slot++)
                    {
                        int what = (h + slot * 5) % 7; var c = e.P(x, top, -0.62f); if (Basement.Driveway(c.x, c.z)) continue;
                        if (what == 0) EuroBench(k, c, yaw, wood, iron);
                        else if (what == 1) TrashCan(k, c);
                        else if (what == 2) { k.Box(Sf("concrete", north ? "#8E8A84" : "#C9A07A"), c + V(0, 0.24f, 0), V(1.5f, 0.48f, 0.55f), e.Turn, Vector2.one * 0.5f); for (int j = 0; j < 7; j++) Blooms(k, c + e.Turn * V(-0.6f + j * 0.2f, 0.5f, j % 2 * 0.16f - 0.08f), h + j); }
                        else if (what == 3 || what == 4)
                        {
                            for (int j = 0; j < (north ? 4 : 3); j++) { var at = c + e.Turn * V(-1.2f + j * 0.85f, 0, 0); if (north || what == 4) { k.Tube(Nickel, at + e.Turn * V(0.12f, 0, -0.3f), at + e.Turn * V(0.12f, 0.75f, -0.3f), 0.018f, 6); k.Tube(Nickel, at + e.Turn * V(0.12f, 0.75f, -0.3f), at + e.Turn * V(0.12f, 0.75f, 0.3f), 0.018f, 6); k.Tube(Nickel, at + e.Turn * V(0.12f, 0.75f, 0.3f), at + e.Turn * V(0.12f, 0, 0.3f), 0.018f, 6); Bike(k, at, yaw + 6, EuroPaints[(h + j * 3) % EuroPaints.Length]); } else Scooter(k, at + e.Out * 0.05f, yaw + 168 + j * 5, h + j); }
                        }
                        else if (what == 5 && !north) { k.Cyl(Pt("#6B7466", 0.4f), c, 0.17f, 0.95f, 10, true, 0.5f, 0.14f); k.Dome(Pt("#6B7466", 0.4f), c + V(0, 0.95f, 0), 0.15f, 0.14f, 10, 3); k.Tube(Pt("#8E9688", 0.5f), c + V(0, 0.72f, 0) + e.Out * 0.12f, c + V(0, 0.62f, 0) + e.Out * 0.32f, 0.022f, 7); k.Box(Pt("#4C5448", 0.3f), c + e.Out * 0.3f + V(0, 0.03f, 0), V(0.3f, 0.06f, 0.3f), e.Turn, Vector2.one * 0.5f); }
                        else if (what == 5) { k.Box(Pt("#E0B330", 0.45f), c + V(0, 1.05f, 0), V(0.42f, 0.62f, 0.3f), e.Turn, Vector2.one * 0.5f, true, true); k.Cyl(iron, c, 0.035f, 0.75f, 8); k.Box(Pt("#1E3A6F", 0.4f), c + V(0, 1.22f, 0) + e.Out * 0.153f, V(0.28f, 0.03f, 0.01f), e.Turn, Vector2.one * 0.5f); }
                    }
                }
            });
            Grow(b, new Vector3(world.xMin, y, world.yMin)); Grow(b, new Vector3(world.xMax, y, world.yMax));
        }

        static void EuroBench(Kit k, Vector3 at, float yaw, Material wood, Material iron)
        {
            var p = new Pen(k, at.x, at.z, yaw, at.y);
            for (int i = 0; i < 4; i++) p.Box(wood, 0, 0.45f, 0.18f - i * 0.115f, 1.6f, 0.03f, 0.09f); for (int i = 0; i < 3; i++) p.Box(wood, 0, 0.6f + i * 0.13f, -0.26f - i * 0.03f, 1.6f, 0.09f, 0.03f);
            foreach (int e in new[] { -1, 1 }) { p.Tube(iron, V(e * 0.66f, 0, 0.2f), V(e * 0.66f, 0.43f, 0.16f), 0.02f, 6); p.Tube(iron, V(e * 0.66f, 0, -0.3f), V(e * 0.66f, 0.43f, -0.2f), 0.02f, 6); p.Tube(iron, V(e * 0.66f, 0.43f, 0.2f), V(e * 0.66f, 0.43f, -0.22f), 0.018f, 6); p.Tube(iron, V(e * 0.66f, 0.43f, -0.22f), V(e * 0.66f, 0.95f, -0.34f), 0.018f, 6); p.Tube(iron, V(e * 0.72f, 0.66f, -0.26f), V(e * 0.72f, 0.64f, 0.18f), 0.018f, 6); p.Tube(iron, V(e * 0.72f, 0.64f, 0.18f), V(e * 0.68f, 0.43f, 0.18f), 0.016f, 6); }
        }
        public static void EuroBenchAt(Abroad.Land l, Vector3 at, float yaw, bool north) { if (Basement.Driveway(at.x, at.z)) return; EuroSwap(l, at, 1.2f, 1, (k, p) => { var q = Quaternion.Euler(0, yaw, 0); var m = Pt(north ? "#6E8A6A" : "#7A5238"); k.Box(m, p + V(0, 0.45f, 0), V(1.6f, 0.05f, 0.46f), q, Vector2.one * 0.5f); k.Box(m, p + q * V(0, 0.75f, -0.3f), V(1.6f, 0.36f, 0.05f), q, Vector2.one * 0.5f); },
                (k, p) => EuroBench(k, p, yaw, Sf("timber", north ? "#6E8A6A" : "#7A5238"), Pt("#202326", 0.45f))); }
    }
}
