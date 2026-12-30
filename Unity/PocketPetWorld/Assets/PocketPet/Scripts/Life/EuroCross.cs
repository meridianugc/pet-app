using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The country between two cities, seen from the train. The train stands still at a place of its own far from
    /// every city, and the land comes by: pieces of 160 m, ten of them in a ring, each used again and again, with hills or
    /// mountains far behind them that hardly move. It begins in a tunnel and ends in one, and between two kinds of
    /// country there's another, so nothing ever changes in sight. The trip itself is LifeEuroTrip.cs.
    public class EuroCross
    {
        public const float Long = 160, MidZ = -6000; const int Ring = 10, Kinds = 3; const float Deep = 520, Reach = 800;

        /// The rails you're on here, and the ground they lie on as a country that's in no list.
        public readonly EuroRail Line; public readonly Abroad.Land Road;
        readonly Transform root; readonly List<Transform> far = new List<Transform>(); readonly string[] looks;
        readonly Dictionary<string, List<Transform>> made = new Dictionary<string, List<Transform>>(); readonly Dictionary<string, List<Transform>> spare = new Dictionary<string, List<Transform>>();
        readonly Transform[] ring = new Transform[Ring]; readonly string[] ringKind = new string[Ring]; readonly int[] ringAt = new int[Ring];
        readonly List<Mesh> meshes = new List<Mesh>(); IEnumerator steps; Transform shelf, ferry; System.Random dice;

        /// From which piece on each look begins; the pieces around a border are tunnel. End: the first piece of the last tunnel.
        int[] borders; public int End = int.MaxValue;

        /// looks: what goes by, in order (hills, plain, peaks, coast, woods, fells, sound). whole: how many meters it's meant to be.
        public EuroCross(Transform parent, string[] looks, string name, string to)
        {
            this.looks = looks; root = new GameObject("Between " + name + " and " + to).transform; root.SetParent(parent, false); root.position = new Vector3(0, 0, MidZ);
            shelf = new GameObject("Shelf").transform; shelf.SetParent(root, false); shelf.gameObject.SetActive(false);
            Line = new EuroRail(new List<Vector3> { new Vector3(-Reach, 0, MidZ), new Vector3(Reach, 0, MidZ) }, _ => 2.3f, _ => 64, Reach - 200, Reach + 200) { Open = true };
            Road = new Abroad.Land { Id = "rails", Name = "The line to " + to, Airport = "", Code = "", Language = "", Hello = "", Thanks = "", Currency = "euro", Origin = new Vector2(0, MidZ), Area = Rect.MinMaxRect(-900, MidZ - 700, 900, MidZ + 700), Root = root, Built = true, Line = Line };
            root.gameObject.SetActive(false); steps = Make();
        }

        /// A few milliseconds of building. False when it all stands.
        public bool Step(float ms) { var clock = System.Diagnostics.Stopwatch.StartNew(); while (steps != null && clock.Elapsed.TotalMilliseconds < ms) if (!steps.MoveNext()) steps = null; return steps != null; }

        IEnumerator Make()
        {
            var all = new List<string> { "tunnel" }; foreach (var l in looks) if (!all.Contains(l)) all.Add(l);
            foreach (var look in all)
            {
                var list = made[look] = new List<Transform>(); spare[look] = new List<Transform>();
                for (int i = 0; i < (look == "tunnel" || look == "undersea" ? 1 : Kinds); i++)
                {
                    dice = new System.Random(look.GetHashCode() % 1000 * 31 + i * 7 + 5); var holder = new GameObject(look + " " + i).transform; holder.SetParent(shelf, false); var k = new Kit { Chart = true };
                    var s = look == "tunnel" ? Tunnel(k) : look == "undersea" ? Undersea(k) : look == "sound" ? Sound(k, i) : look == "ferry" ? Swell(k, i) : Piece(k, holder, look, i); while (s.MoveNext()) yield return null;
                    k.Build(holder, look, true, true); yield return null; foreach (var f in holder.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null && f.sharedMesh.name == Kit.KitMesh) meshes.Add(f.sharedMesh);
                    list.Add(holder); yield return null;
                }
            }
            foreach (var look in looks) { var t = new GameObject("Far " + look).transform; t.SetParent(root, false); t.gameObject.SetActive(false); var k = new Kit { Chart = true }; if (look != "undersea") Distance(k, look); yield return null; k.Build(t, look, false, true); foreach (var f in t.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null) meshes.Add(f.sharedMesh); far.Add(t); yield return null; }
            if (Array.IndexOf(looks, "ferry") >= 0) { ferry = new GameObject("Ferry").transform; ferry.SetParent(root, false); ferry.gameObject.SetActive(false); var k = new Kit { Chart = true }; FerryDeck(k); yield return null; k.Build(ferry, "Ferry", true, true); foreach (var f in ferry.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null) meshes.Add(f.sharedMesh); yield return null; }
        }

        /// You're in: from here on it moves. whole: how far it goes, in meters.
        public void Begin(float whole)
        {
            while (steps != null) if (!steps.MoveNext()) steps = null;
            borders = new int[looks.Length]; for (int i = 0; i < looks.Length; i++) borders[i] = Mathf.RoundToInt(whole * i / looks.Length / Long);
            for (int i = 0; i < Ring; i++) { ringAt[i] = int.MinValue; ringKind[i] = null; } root.gameObject.SetActive(true); Move(0);
        }

        int Look(int n) { int at = 0; for (int i = 1; i < borders.Length; i++) if (n >= borders[i]) at = i; return at; }
        string Kind(int n) { if (n >= End && n < End + 3) return "tunnel"; foreach (int b in borders) if (Mathf.Abs(n - b) <= 1) return "tunnel"; return looks[Look(n)]; }

        /// `gone`: how many meters the train has come.
        public void Move(float gone)
        {
            int first = Mathf.CeilToInt((gone - Reach) / Long);
            for (int j = 0; j < Ring; j++)
            {
                int n = first + j, slot = ((n % Ring) + Ring) % Ring; string kind = Kind(n);
                if (ringAt[slot] != n || ringKind[slot] != kind)
                {
                    if (ring[slot] != null) { ring[slot].gameObject.SetActive(false); spare[ringKind[slot]].Add(ring[slot]); }
                    var free = spare[kind]; Transform t; if (free.Count > 0) { int pick = Mathf.Abs(n * 7) % free.Count; t = free[pick]; free.RemoveAt(pick); } else t = UnityEngine.Object.Instantiate(made[kind][Mathf.Abs(n * 5) % made[kind].Count], root);
                    t.gameObject.SetActive(true); t.localRotation = Quaternion.Euler(0, kind != "coast" && n % 2 != 0 ? 180 : 0, 0); ring[slot] = t; ringAt[slot] = n; ringKind[slot] = kind;
                }
                ring[slot].localPosition = new Vector3(n * Long - gone, 0, 0);
            }
            int on = Look(Mathf.RoundToInt(gone / Long)); if (ferry != null) { bool aboard = looks[on] == "ferry" && Mathf.RoundToInt(gone / Long) <= End + 1; if (ferry.gameObject.activeSelf != aboard) ferry.gameObject.SetActive(aboard); } for (int i = 0; i < far.Count; i++) { bool show = i == on; if (far[i].gameObject.activeSelf != show) far[i].gameObject.SetActive(show); if (show) far[i].localPosition = new Vector3(Mathf.Clamp((borders[i] * Long - gone) * 0.09f + 300, -900, 900), 0, 0); }
        }

        /// Is the middle of the train in a tunnel now?
        public bool Dark(float gone) => Kind(Mathf.RoundToInt(gone / Long)) == "tunnel";

        public void Gone() { foreach (var m in meshes) if (m != null) UnityEngine.Object.Destroy(m); meshes.Clear(); Road.Built = false; if (root != null) UnityEngine.Object.Destroy(root.gameObject); }

        // ---------- What it's made of ----------

        float R(float a, float b) => a + (float)dice.NextDouble() * (b - a);
        static Material M(string hex, float shine = 0.1f) => Shapes.Mat(Shapes.Hex(hex), shine);

        /// How the land lies `z` meters from the rails. The same at both ends of every piece, so they always fit.
        static float Rise(string look, float z)
        {
            float a = Mathf.Abs(z), t = Mathf.InverseLerp(12, Deep, a);
            switch (look)
            {
                case "plain": case "polder": return -0.5f * Mathf.InverseLerp(8, 20, a);
                case "peaks": return Mathf.SmoothStep(0, 1, t) * 120 + 6 * Mathf.InverseLerp(10, 40, a);
                case "coast": return z < 0 ? -16 * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(14, 60, a)) : 70 * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(16, 330, a));
                case "tunnel": case "undersea": return 0;
                case "woods": case "fells": return 1.2f * Mathf.InverseLerp(9, 24, a) + (look == "fells" ? 60 : 16) * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(170, Deep, a));
                case "sound": case "ferry": return a < 8 ? 0 : -22;
                default: return 34 * Mathf.SmoothStep(0, 1, t) + 2 * Mathf.InverseLerp(9, 24, a);
            }
        }
        static float Rough(string look) => look == "plain" || look == "polder" ? 0 : look == "peaks" ? 26 : look == "coast" ? 9 : look == "woods" ? 8 : look == "fells" ? 16 : 13;

        /// The double track with its ballast, masts and wires.
        static void Track(Kit k, float x0, float x1)
        {
            var gravel = Surf.Get("gravel", "#8A8078"); var steel = M("#A9AEB3", 0.8f); var wood = M("#6B5A4A"); var iron = M("#4E565C", 0.5f); var wire = M("#2A2D30", 0.4f); float mid = (x0 + x1) / 2, len = x1 - x0;
            k.Box(gravel, new Vector3(mid, 0.03f, 0), new Vector3(len, 0.14f, 9.4f));
            foreach (int e in new[] { -1, 1 })
            {
                foreach (int s in new[] { -1, 1 }) k.Box(steel, new Vector3(mid, 0.2f, e * 2.3f + s * 0.75f), new Vector3(len, 0.22f, 0.08f)); for (float x = x0 + 0.4f; x < x1; x += 0.8f) k.Box(wood, new Vector3(x, 0.12f, e * 2.3f), new Vector3(0.26f, 0.1f, 2.5f));
                k.Tube(wire, new Vector3(x0, 5.4f, e * 2.3f), new Vector3(x1, 5.4f, e * 2.3f), 0.018f, 3, false); k.Tube(wire, new Vector3(x0, 6.5f, e * 2.3f), new Vector3(x1, 6.5f, e * 2.3f), 0.018f, 3, false);
            }
            _ = iron;
        }

        /// 160 m of tunnel under a wooded ridge. It has a stone face at each end, so it can stand anywhere.
        IEnumerator Tunnel(Kit k)
        {
            const float h = Long / 2; Track(k, -h, h); for (float x = -h; x < h - 0.1f; x += 8) Town.EuroDark(k, new Vector3(x + 4, 0, 0), Quaternion.Euler(0, 90, 0), 5.2f, 6.6f, 8.02f, Mathf.RoundToInt((x + h) / 8) % 2 == 0); yield return null;
            var grass = Surf.Get("grass", "#6F7F45", 1, true); var wood = Surf.Get("grass", "#4E6236", 1, true);
            // The ridge: over the roof, and out to where the haze is. It meets the next piece of tunnel at the same height.
            float Top(float z) { float a = Mathf.Abs(z); return a < 7 ? 10 : 10 + 60 * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(7, 120, a)); }
            var rows = new List<float>(); foreach (float a in new[] { 6f, 14, 30, 60, 100, 160, 260, 380, Deep }) { rows.Add(a); rows.Add(-a); } rows.Sort();
            for (int j = 0; j + 1 < rows.Count; j++) { float z0 = rows[j], z1 = rows[j + 1]; var m = Mathf.Abs(z0 + z1) > 90 ? wood : grass; k.Hill(m, new Vector3(-h, Top(z0), z0), new Vector3(-h, Top(z1), z1), new Vector3(h, Top(z1), z1), new Vector3(h, Top(z0), z0), new Vector2(-h, z0) * 0.1f, new Vector2(-h, z1) * 0.1f, new Vector2(h, z1) * 0.1f, new Vector2(h, z0) * 0.1f); }
            // Its two ends: rock walls out to the sides and a stone portal. Between two pieces of tunnel nobody sees them.
            var rock = Surf.Get("rock", "#8C8474") ?? EuroTex.Stone("#8C8474"); var stone = EuroTex.Stone("#B5A88E"); var trim = EuroTex.Stone("#D2C7AF");
            foreach (int e in new[] { -1, 1 })
            {
                float x = e * h; for (int j = 0; j + 1 < rows.Count; j++)
                {
                    float z0 = rows[j], z1 = rows[j + 1]; float low0 = Mathf.Abs(z0) < 7 && Mathf.Abs(z1) < 7 ? 6.6f : -2; Vector3 a = new Vector3(x, low0, z0), b = new Vector3(x, low0, z1), c = new Vector3(x, Top(z1), z1), d = new Vector3(x, Top(z0), z0);
                    if (e < 0) k.Face(rock, b, c, d, a, Vector2.one * 0.1f); else k.Face(rock, a, d, c, b, Vector2.one * 0.1f);
                }
                foreach (int s in new[] { -1, 1 }) { k.Box(stone, new Vector3(x, 3.3f, s * 6), new Vector3(1, 7.4f, 1.8f)); k.Box(stone, new Vector3(x, 2.5f, s * 10), new Vector3(0.8f, 6, 6.4f)); k.Box(trim, new Vector3(x, 5.6f, s * 10), new Vector3(1, 0.3f, 6.5f)); }
                k.Box(stone, new Vector3(x, 8.2f, 0), new Vector3(1, 3.2f, 13.8f), 0, 0.5f, true, true); k.Box(trim, new Vector3(x, 9.9f, 0), new Vector3(1.3f, 0.36f, 14.4f), 0, 0.5f, true, true);
            }
            yield return null;
        }

        /// The tunnel under the sea: rings of pale concrete, a lit walkway on both sides, a green cross-passage door now and then.
        IEnumerator Undersea(Kit k)
        {
            var s = Tunnel(k); while (s.MoveNext()) yield return null; const float h = Long / 2; var con = M("#B9BDC2", 0.2f); var walk = M("#8E949A", 0.2f); var rail = M("#E8B93A", 0.4f); var lamp = Shapes.Glow(Shapes.Hex("#DCEBFF")); var door = M("#1F8A4E", 0.4f); var pipe = M("#3E6E9C", 0.4f);
            for (float x = -h + 2; x < h; x += 4) { foreach (int e in new[] { -1, 1 }) { k.Box(con, new Vector3(x, 3.2f, e * 4.98f), new Vector3(0.5f, 6.4f, 0.2f)); k.Box(con, new Vector3(x, 6.1f, e * 4.4f), new Vector3(0.5f, 0.8f, 1.2f), Quaternion.Euler(e * 45, 0, 0), Vector2.one, true, true); } k.Box(con, new Vector3(x, 6.44f, 0), new Vector3(0.5f, 0.2f, 10), 0, 0.5f, true, true); }
            foreach (int e in new[] { -1, 1 }) { k.Box(walk, new Vector3(0, 0.5f, e * 4.6f), new Vector3(Long, 1, 0.8f)); k.Tube(rail, new Vector3(-h, 1.9f, e * 4.85f), new Vector3(h, 1.9f, e * 4.85f), 0.03f, 5, false); foreach (float y in new[] { 4.3f, 4.7f }) k.Tube(pipe, new Vector3(-h, y, e * 4.8f), new Vector3(h, y, e * 4.8f), 0.13f, 7, false); for (float x = -h + 4; x < h; x += 8) k.Box(lamp, new Vector3(x, 3.1f, e * 4.84f), new Vector3(1.5f, 0.12f, 0.08f), 0, 1, true, true); for (float x = -40; x <= 40; x += 80) { k.Box(door, new Vector3(x, 2, e * 4.86f), new Vector3(1.5f, 2.1f, 0.08f)); k.Box(lamp, new Vector3(x, 3.4f, e * 4.84f), new Vector3(0.8f, 0.25f, 0.06f), 0, 1, true, true); } }
        }

        /// 160 m of country: the ground in fields, what grows there, a farm or a village, and the line through the middle.
        IEnumerator Piece(Kit k, Transform holder, string look, int which)
        {
            const float h = Long / 2; const int cut = 10; Track(k, -h, h); yield return null; var iron = M("#4E565C", 0.5f); var plants = new List<(Trees.Kind, int, Vector3, float, Vector3)>();
            float p1 = R(0, 6), p2 = R(0, 6), rough = Rough(look);
            float H(float x, float z)
            {
                float a = Mathf.Abs(z), t = 1 - x * x / (h * h); t *= t;       // 0 at both ends
                return Rise(look, z) + t * rough * (look == "woods" || look == "fells" ? Mathf.InverseLerp(165, 260, a) : Mathf.InverseLerp(22, 120, a)) * (look == "coast" && z < 0 ? 0 : 1) * (0.5f + 0.5f * Mathf.Sin(z * 0.021f + p1) * Mathf.Cos(x * 0.03f + p2 + (z > 0 ? 1.3f : 0)));
            }
            // ----- The ground: fields that run up to each other along hedges.
            string[] crops = look == "polder" ? new[] { "#6FA04A", "#7FAE52", "#649444", "#78A84E", "#8AB05A", "#6C9A48" } : look == "plain" ? new[] { "#C9B25E", "#7F9A4A", "#A9B45A", "#8F7A54", "#93A84E", "#D3BE72" } : look == "peaks" ? new[] { "#7C934E", "#6E8A48", "#87994F" } : look == "woods" ? new[] { "#7F8F52", "#6F8448", "#8C9A5A" } : look == "fells" ? new[] { "#EEF2F6", "#E6ECF2", "#F2F5F8" } : look == "coast" ? new[] { "#A39A5E", "#8F9156", "#B3A568" } : new[] { "#B7AC60", "#8C9A50", "#A39350", "#C7B46C", "#7D8F48" };
            var fields = new Material[crops.Length]; for (int i = 0; i < crops.Length; i++) fields[i] = Surf.Get("grass", crops[i], 1, true); var rock = Surf.Get("rock", "#9A9284") ?? EuroTex.Stone("#9A9284"); var forest = Surf.Get("grass", look == "fells" ? "#DDE5EC" : "#4C6338", 1, true); var bank = Surf.Get("grass", look == "fells" ? "#E9EEF3" : look == "woods" ? "#7C8A4E" : "#8E9454", 1, true);
            float[] rows = { 4.7f, 9, 14, 22, 34, 50, 70, 95, 125, 165, 215, 275, 345, 425, Deep }; float split = Mathf.Round(R(-3, 3)) * 16;
            foreach (int e in new[] { -1, 1 })
            {
                if (look == "coast" && e < 0) continue;
                for (int j = 0; j + 1 < rows.Length; j++)
                {
                    float a0 = rows[j], a1 = rows[j + 1]; int band = a0 < 14 ? -1 : (j - 1) / 2; for (int i = 0; i < cut; i++)
                    {
                        float x0 = -h + i * 16, x1 = x0 + 16, z0 = e > 0 ? a0 : -a1, z1 = e > 0 ? a1 : -a0; float steep = Mathf.Abs(H(x0, z0) - H(x0, z1)) / (z1 - z0);
                        var m = band < 0 ? bank : look == "peaks" && (a0 > 200 || steep > 0.6f) ? (a0 > 340 ? rock : forest) : look != "plain" && look != "polder" && a0 > 330 ? forest : fields[(band * 3 + (x0 < split ? 0 : 1) + which * 2 + (e > 0 ? 1 : 0)) % fields.Length];
                        k.Hill(m, new Vector3(x0, H(x0, z0), z0), new Vector3(x0, H(x0, z1), z1), new Vector3(x1, H(x1, z1), z1), new Vector3(x1, H(x1, z0), z0), new Vector2(x0, z0) * 0.12f, new Vector2(x0, z1) * 0.12f, new Vector2(x1, z1) * 0.12f, new Vector2(x1, z0) * 0.12f);
                    }
                }
                yield return null;
            }
            if (look == "coast") Sea(k, H, rock, bank); yield return null;
            // ----- Along the line: masts, a cable trough, a fence, signals now and then.
            for (float x = -h + 20; x < h; x += 40) foreach (int e in new[] { -1, 1 }) { k.Tube(iron, new Vector3(x, 0, e * 5.2f), new Vector3(x, 7.4f, e * 5.2f), 0.13f, 6, false, 0.09f); k.Tube(iron, new Vector3(x, 6.3f, e * 5.2f), new Vector3(x, 5.8f, e * 2.3f), 0.045f, 5, false); k.Tube(iron, new Vector3(x, 7.2f, e * 5.2f), new Vector3(x, 6.4f, e * 2.9f), 0.03f, 4, false); }
            var post = M("#8B7D68"); foreach (int e in new[] { -1, 1 }) { float z = e * 11; for (float x = -h; x < h; x += 8) k.Box(post, new Vector3(x, H(x, z) + 0.5f, z), new Vector3(0.12f, 1.2f, 0.12f)); foreach (float y in new[] { 0.5f, 0.95f }) for (float x = -h; x < h; x += 16) k.Tube(iron, new Vector3(x, H(x, z) + y, z), new Vector3(x + 16, H(x + 16, z) + y, z), 0.012f, 3, false); }
            if (which == 1) foreach (int e in new[] { -1, 1 }) { float x = e * 30; k.Tube(iron, new Vector3(x, 0, e * 4.9f), new Vector3(x, 4.4f, e * 4.9f), 0.07f, 6, false); k.Box(M("#17191C"), new Vector3(x, 4.2f, e * 4.9f), new Vector3(0.3f, 1.3f, 0.5f)); k.Box(Shapes.Glow(Shapes.Hex("#3DDC6A")), new Vector3(x + e * 0.16f, 4.5f, e * 4.9f), new Vector3(0.04f, 0.22f, 0.22f)); }
            yield return null;
            // ----- What stands and grows there.
            void Tree(Trees.Kind kind, float x, float z, float high, float wide = 0.7f) => plants.Add((kind, dice.Next(0, 1000), new Vector3(x, H(x, z) - 0.2f, z), R(0, 360), new Vector3(high * wide, high, high * wide)));
            void Cypress(float x, float z, float high) { var at = new Vector3(x, H(x, z), z); var g = M(dice.Next(2) == 0 ? "#33502E" : "#2B4629", 0.08f); k.Cyl(g, at + Vector3.up * 0.06f * high, 0.045f * high, 0.21f * high, 8, false, 0.5f, 0.1f * high); k.Cyl(g, at + Vector3.up * 0.27f * high, 0.1f * high, 0.35f * high, 8, false, 0.5f, 0.075f * high); k.Cyl(g, at + Vector3.up * 0.62f * high, 0.075f * high, 0.38f * high, 8, false, 0.5f, 0.004f * high); }
            void Umbrella(float x, float z, float high) { var at = new Vector3(x, H(x, z), z); k.Tube(M("#7A5A48"), at, at + Vector3.up * high * 0.68f, 0.03f * high, 6, false, 0.02f * high); plants.Add((Trees.Kind.Oak, dice.Next(0, 1000), at + Vector3.up * high * 0.58f, R(0, 360), new Vector3(high * 0.8f, high * 0.42f, high * 0.8f))); }
            float Out(float near, float farOff) { float t = (float)dice.NextDouble(); return Mathf.Lerp(near, farOff, t * t) * (dice.Next(2) == 0 ? -1 : 1); }
            switch (look)
            {
                case "plain":
                {
                    // Long rows of poplars along the ditches, brick farms, bales, a water channel.
                    float row = which == 0 ? 60 : which == 1 ? -110 : 165; for (float x = -h + 4; x < h; x += 9) Tree(Trees.Kind.Birch, x, row, R(15, 19), 0.32f); for (float x = -h + 6; x < h; x += 13) Tree(Trees.Kind.Linden, x, -row * 1.9f, R(8, 13));
                    for (int i = 0; i < 26; i++) Tree(i % 3 == 0 ? Trees.Kind.Shrub : Trees.Kind.Linden, R(-h, h), Out(40, 480), i % 3 == 0 ? 2.4f : R(7, 12)); if (which != 1) Farm(k, H, R(-40, 40), which == 0 ? -85 : 92, true); if (which == 1) Village(k, H, 0, 250, 7, true);
                    var bale = M("#D9C07A"); if (which == 2) for (int i = 0; i < 16; i++) { float x = -66 + i % 8 * 18, z = -34 - i / 8 * 15; k.Tube(bale, new Vector3(x - 0.7f, H(x, z) + 0.75f, z), new Vector3(x + 0.7f, H(x, z) + 0.75f, z), 0.75f, 12); }
                    if (which == 0) { k.Box(EuroTex.Water("#5F8274"), new Vector3(0, -0.36f, 29), new Vector3(Long, 0.1f, 6)); Rows(k, H, -h + 6, h - 6, 74, 118, 3, 0.9f, "#5E7A3A"); } break;
                }
                case "polder":
                {
                    // Below the sea and flat as a table: ditches, mills on the dike, tulips in stripes, cows, pollard willows, a brick farm under one great roof.
                    var wet = EuroTex.Water("#55786E"); foreach (float z in new[] { 24f, 58, 104, 160, -30, -76, -132, -190 }) k.Box(wet, new Vector3(0, -0.36f, z), new Vector3(Long, 0.1f, z == 58 || z == -76 ? 9 : 3)); string[] hue = { "#D9303A", "#F2C230", "#E86FA0", "#7A3F8E", "#F07A2E", "#F4F0E6" };
                    int side = which == 1 ? -1 : 1; if (which != 2) for (int r = 0; r < 24; r++) { float z = side * (30 + r * 1.05f) + (side < 0 ? -4 : 0); k.Box(M(hue[(r / 4 + which) % 6], 0.1f), new Vector3(0, H(0, z) + 0.2f, z), new Vector3(Long - 8, 0.4f, 0.8f)); }
                    void Mill(float x, float z, string body, float turn) { var at = new Vector3(x, H(x, z), z); var m = M(body, 0.15f); var sail = M("#EFE7D6", 0.1f); k.Cyl(m, at, 4.6f, 14, 8, true, 0.3f, 2.8f); k.Dome(M("#4A3A2C"), at + Vector3.up * 14, 3, 2.6f, 10, 3); k.Cyl(M("#6E4428"), at + Vector3.up * 5.4f, 5, 0.25f, 14); float e = z > 0 ? -1 : 1; var hub = at + new Vector3(0, 15.2f, e * 4); k.Tube(iron, at + Vector3.up * 15.2f, hub, 0.3f, 6); for (int i = 0; i < 4; i++) { var q = Quaternion.Euler(0, 0, turn + i * 90); k.Tube(M("#6E4428"), hub, hub + q * new Vector3(0, 11, 0), 0.16f, 5); k.Box(sail, hub + q * new Vector3(0.9f, 6.4f, 0), new Vector3(1.6f, 8.8f, 0.06f), q, Vector2.one, true, true); } }
                    for (int i = 0; i < (which == 0 ? 3 : which == 1 ? 1 : 2); i++) Mill(-56 + i * 52 + which * 14, (which == 1 ? 1 : -1) * (88 + i * 14), new[] { "#7A4A3A", "#3E6B4A", "#5E4632" }[(i + which) % 3], 14 + i * 31 + which * 20); Farm(k, H, which == 0 ? 30 : -34, which == 1 ? 84 : -52, true); if (which == 2) Village(k, H, 10, 210, 7, true);
                    for (float x = -h + 7; x < h; x += 12) Tree(Trees.Kind.Oak, x, which == 0 ? -66 : 98, R(4, 5.5f), 0.7f); for (int i = 0; i < 18; i++) Tree(Trees.Kind.Linden, R(-h, h), Out(170, 480), R(8, 13)); var hide = M("#F2F0EA", 0.1f); var spot = M("#23211F", 0.1f); for (int i = 0; i < 14; i++) { float x = R(-70, 70), z = -side * R(34, 72); var at = new Vector3(x, H(x, z), z); float g = R(0, 360); var q = Quaternion.Euler(0, g, 0); k.Box(i % 3 == 0 ? spot : hide, at + Vector3.up * 1.1f, new Vector3(0.75f, 0.8f, 1.9f), q, Vector2.one, true, true); k.Box(spot, at + q * new Vector3(0, 1.2f, 0.3f), new Vector3(0.79f, 0.5f, 0.6f), q, Vector2.one, true, true); k.Box(hide, at + q * new Vector3(0, 1.45f, 1.25f), new Vector3(0.35f, 0.4f, 0.65f), q, Vector2.one, true, true); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) k.Box(spot, at + q * new Vector3(a * 0.26f, 0.36f, b * 0.7f), new Vector3(0.14f, 0.74f, 0.14f), q, Vector2.one); }
                    break;
                }
                case "woods":
                {
                    // Spruce and pine in walls, clearings with a red farm, and a still lake with a jetty.
                    int lake = which == 0 ? -1 : which == 1 ? 1 : 0; bool Wet(float x, float z) => lake != 0 && z * lake > 36 && z * lake < 158 && Mathf.Abs(x) < 70; float fz = which == 0 ? 62 : which == 1 ? -70 : 84, fx = which == 1 ? -18 : 14;
                    for (int i = 0; i < 170; i++) { float x = R(-h, h), z = Out(17, 480); if (Wet(x, z) || Mathf.Abs(x - fx) < 34 && Mathf.Abs(z - fz) < 30) continue; Tree(i % 6 == 0 ? Trees.Kind.Birch : i % 3 == 0 ? Trees.Kind.Pine : Trees.Kind.Spruce, x, z, R(9, 18), i % 6 == 0 ? 0.5f : 0.42f); }
                    Red(k, H, fx, fz); if (lake != 0) Lake(k, 96 * lake); for (int i = 0; i < 12; i++) { float x = R(-70, 70), z = Out(16, 60), s = R(0.7f, 2.2f); if (!Wet(x, z)) k.Dome(rock, new Vector3(x, H(x, z) - s * 0.3f, z), s, s * R(0.6f, 0.9f), 7, 3); } break;
                }
                case "fells":
                {
                    // Snow, thin birches, spruces bent under it, a red line hut and the low fells.
                    for (int i = 0; i < 70; i++) Tree(i % 3 == 0 ? Trees.Kind.Spruce : Trees.Kind.Birch, R(-h, h), Out(17, 420), i % 3 == 0 ? R(6, 12) : R(4, 7), 0.42f); if (which != 1) Red(k, H, which == 0 ? 20 : -26, which == 0 ? 46 : -58); if (which == 1) { var ice = M("#CFE0EA", 0.7f); foreach (var (x, r) in new[] { (-30f, 34f), (0f, 40f), (30f, 33f) }) k.Disc(ice, new Vector3(x, 1.24f + x * 0.0002f, 96), r, 26, 0.05f); }
                    for (int i = 0; i < 8; i++) { float x = R(-70, 70), z = Out(20, 120), s = R(1, 3); k.Dome(M("#F2F5F8", 0.15f), new Vector3(x, H(x, z) - s * 0.3f, z), s, s * 0.7f, 8, 3); } break;
                }
                case "peaks":
                {
                    for (int i = 0; i < 110; i++) { float z = Out(26, 470); Tree(i % 5 == 0 ? Trees.Kind.Linden : i % 2 == 0 ? Trees.Kind.Spruce : Trees.Kind.Pine, R(-h, h), z, R(9, 17), 0.5f); } if (which == 0) Village(k, H, 10, -130, 5, false); if (which == 1) Farm(k, H, -20, 70, false);
                    // Bare rock that breaks through the slope.
                    for (int i = 0; i < 9; i++) { float x = R(-60, 60), z = Out(30, 260), s = R(3, 9); k.Dome(rock, new Vector3(x, H(x, z) - s * 0.4f, z), s, s * R(0.8f, 1.5f), 7, 3); } break;
                }
                case "coast":
                {
                    for (int i = 0; i < 26; i++) { float z = Mathf.Abs(Out(24, 420)); if (i % 3 == 0) Umbrella(R(-70, 70), z, R(9, 14)); else Tree(i % 3 == 1 ? Trees.Kind.Oak : Trees.Kind.Shrub, R(-h, h), z, i % 3 == 1 ? R(4, 7) : 2, 1); }
                    for (float x = -h + 8; x < h; x += 15) Tree(Trees.Kind.Bloom, x, 13, 1.7f, 1.2f); if (which == 0) Village(k, H, 0, 120, 8, false); if (which == 1) Rows(k, H, -60, 60, 40, 84, 4, 1.4f, "#5C7038"); if (which == 2) { Farm(k, H, 10, 66, false); for (int i = 0; i < 6; i++) Umbrella(-60 + i * 9, 34 + i % 2 * 6, 12); }
                    break;
                }
                default:
                {
                    // Wine, olives, a farm on its rise with a lane of cypresses up to it, a walled town on the skyline.
                    int side = which == 1 ? -1 : 1; float fz = side * (which == 2 ? 120 : 74), fx = which == 0 ? 20 : -24; Farm(k, H, fx, fz, false); for (int i = 0; i < 9; i++) { float z = Mathf.Lerp(side * 20, fz - side * 12, i / 8f), x = fx + 14 + Mathf.Sin(i * 0.7f) * 3; Cypress(x - 2.6f, z, R(9, 12)); Cypress(x + 2.6f, z, R(9, 12)); }
                    Rows(k, H, -h + 8, -4, -side * 26, -side * 66, 3, 1.3f, "#5F7A36"); for (int i = 0; i < 30; i++) { float x = 8 + i % 6 * 11, z = -side * (28 + i / 6 * 10); Tree(Trees.Kind.Oak, x + R(-1, 1), z, R(3.6f, 4.8f), 1); }
                    for (int i = 0; i < 40; i++) Tree(i % 4 == 0 ? Trees.Kind.Shrub : Trees.Kind.Oak, R(-h, h), Out(80, 500), i % 4 == 0 ? 2.5f : R(6, 11), 0.95f); for (int i = 0; i < 8; i++) Umbrella(R(-60, 60), Out(60, 300), R(9, 13)); if (which == 2) Village(k, H, -10, -290, 9, false); break;
                }
            }
            yield return null;
            if (Trees.Material != null && plants.Count > 0) { var go = new GameObject("Trees"); go.transform.SetParent(holder, false); float foot = 1e9f; foreach (var t in plants) foot = Mathf.Min(foot, t.Item3.y); for (int i = 0; i < plants.Count; i++) { var t = plants[i]; t.Item3.y -= foot; plants[i] = t; } go.transform.localPosition = Vector3.up * foot; var mesh = Trees.FromAfar("Trees by the line", plants); meshes.Add(mesh); go.AddComponent<MeshFilter>().sharedMesh = mesh; go.AddComponent<MeshRenderer>().sharedMaterial = Trees.Material; }
        }

        /// Vines or beans in rows along the slope, on their posts.
        void Rows(Kit k, Func<float, float, float> H, float x0, float x1, float z0, float z1, float apart, float high, string hex)
        {
            var leaf = M(hex, 0.05f); var post = M("#7A6650"); float a = Mathf.Min(z0, z1), b = Mathf.Max(z0, z1); for (float z = a; z <= b; z += apart) for (float x = x0; x < x1 - 1; x += 9)
            {
                float e = Mathf.Min(x1, x + 9); Vector3 p = new Vector3(x, H(x, z) + high * 0.62f, z), q = new Vector3(e, H(e, z) + high * 0.62f, z); var v = q - p; k.Box(leaf, (p + q) / 2, new Vector3(0.45f + R(0, 0.15f), high * 0.75f, v.magnitude), Quaternion.LookRotation(v), Vector2.one); k.Box(post, p, new Vector3(0.08f, high * 1.3f, 0.08f));
            }
        }

        static readonly string[] Plaster = { "#E3C9A0", "#D9A987", "#EADBBE", "#CDA06E", "#E6D3B8", "#D8B98C" };

        /// A house with a tiled roof, its windows and its door, standing on the slope.
        void House(Kit k, Vector3 at, float w, float d, float high, float yaw, Material wall, Material roof)
        {
            var turn = Quaternion.Euler(0, yaw, 0); k.Block(wall, at + Vector3.down * 3, new Vector3(w, high + 3, d), yaw, 0.5f); k.Gable(roof, wall, at + Vector3.up * high, w, d, d * 0.24f, yaw, 0.5f, 0.4f); var dark = M("#2E3338", 0.6f); var shutter = M(dice.Next(2) == 0 ? "#5B7050" : "#6E4A34"); int floors = Mathf.Max(1, Mathf.RoundToInt(high / 3.1f)), n = Mathf.Max(2, Mathf.RoundToInt(w / 3.2f));
            foreach (int e in new[] { -1, 1 }) for (int f = 0; f < floors; f++) for (int i = 0; i < n; i++) { float x = (i + 0.5f) / n * w - w / 2, y = f * 3.1f + 1.7f; if (f == 0 && i == n / 2) { k.Box(shutter, at + turn * new Vector3(x, 1.1f, e * (d / 2 + 0.03f)), new Vector3(1.1f, 2.2f, 0.08f), turn, Vector2.one); continue; } k.Box(dark, at + turn * new Vector3(x, y, e * (d / 2 + 0.02f)), new Vector3(0.9f, 1.3f, 0.06f), turn, Vector2.one); foreach (int s in new[] { -1, 1 }) k.Box(shutter, at + turn * new Vector3(x + s * 0.68f, y, e * (d / 2 + 0.05f)), new Vector3(0.44f, 1.36f, 0.06f), turn, Vector2.one); }
            k.Box(wall, at + turn * new Vector3(w * 0.28f, high + d * 0.2f, 0), new Vector3(0.8f, 1.8f, 0.8f), turn, Vector2.one);
        }

        /// A red cabin with white corners, its barn, a flagpole and a wood pile.
        void Red(Kit k, Func<float, float, float> H, float x, float z)
        {
            var red = Surf.Get("siding", "#8E2F22", 1) ?? M("#8E2F22"); var white = M("#F2F0EA", 0.2f); var tile = EuroTex.RoofTile(); var tin = M("#3A3D40", 0.4f); foreach (var (hx, hz, w, d, high, yaw, r) in new[] { (x, z, 12f, 8f, 4.6f, 0f, tile), (x - 17, z + 8, 14f, 8f, 4.4f, 90f, tin), (x + 13, z + 9, 5f, 4f, 2.6f, 0f, tin) }) { var at = new Vector3(hx, H(hx, hz), hz); House(k, at, w, d, high, yaw, red, r); var q = Quaternion.Euler(0, yaw, 0); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) k.Box(white, at + q * new Vector3(a * w / 2, high / 2, b * d / 2), new Vector3(0.3f, high, 0.3f), q, Vector2.one); }
            { var at = new Vector3(x + 8, H(x + 8, z - 7), z - 7); k.Tube(white, at, at + Vector3.up * 9, 0.06f, 6, true, 0.04f); k.Box(M("#1F5FA8"), at + new Vector3(0.9f, 8.2f, 0), new Vector3(1.7f, 1, 0.03f), 0, 0.5f, true, true); k.Box(M("#F0C020"), at + new Vector3(0.9f, 8.2f, 0), new Vector3(1.72f, 0.2f, 0.05f), 0, 0.5f, true, true); k.Box(M("#F0C020"), at + new Vector3(0.65f, 8.2f, 0), new Vector3(0.2f, 1.02f, 0.05f), 0, 0.5f, true, true); }
            var log = M("#B08A5E"); for (int i = 0; i < 12; i++) k.Tube(log, new Vector3(x - 7.6f, H(x, z) + 0.2f + i / 4 * 0.36f, z - 2 + i % 4 * 0.38f), new Vector3(x - 6.6f, H(x, z) + 0.2f + i / 4 * 0.36f, z - 2 + i % 4 * 0.38f), 0.18f, 7);
        }

        /// A lake in the forest `z` meters off, with stones on its shore, reeds, a jetty and a rowing boat.
        void Lake(Kit k, float z)
        {
            var water = EuroTex.Water("#4B6E7A"); var stone = Surf.Get("rock", "#9A9284") ?? EuroTex.Stone("#9A9284"); var reed = M("#8C9A50"); var wood = M("#9A7F60"); var hull = M("#C8322E", 0.3f); int e = z > 0 ? 1 : -1; foreach (var (x, r, up) in new[] { (-30f, 36f, 0f), (4f, 46f, 0.012f), (32f, 34f, 0.024f) }) k.Disc(water, new Vector3(x, 1.24f + up, z), r, 30, 0.05f);
            for (int i = 0; i < 26; i++) { float a = i * Mathf.PI / 13, s = R(0.5f, 1.8f); k.Dome(stone, new Vector3(Mathf.Cos(a) * 64, 0.9f, z + Mathf.Sin(a) * (40 - Mathf.Abs(Mathf.Cos(a)) * 14)), s, s * 0.8f, 7, 3); } for (int i = 0; i < 60; i++) { float x = R(-26, 0), q = z - e * R(38, 43); k.Tube(reed, new Vector3(x, 1.1f, q), new Vector3(x + R(-0.2f, 0.2f), R(2.2f, 3), q), 0.03f, 3, false); }
            k.Box(wood, new Vector3(12, 1.7f, z - e * 38), new Vector3(1.8f, 0.14f, 16)); foreach (float q in new[] { -32f, -38f, -44f }) foreach (int s in new[] { -1, 1 }) k.Tube(wood, new Vector3(12 + s * 0.8f, 0.8f, z + e * q), new Vector3(12 + s * 0.8f, 2.2f, z + e * q), 0.09f, 6); k.Box(hull, new Vector3(15, 1.5f, z - e * 33), new Vector3(1.4f, 0.5f, 4.4f), 8);
        }

        /// The Öresund Bridge from inside: the trains run between two great trusses with the road overhead and the sea below.
        IEnumerator Sound(Kit k, int which)
        {
            const float h = Long / 2; Track(k, -h, h); var steel = M("#4A5258", 0.4f); var con = EuroTex.Stone("#B9B7B0"); var iron = M("#4E565C", 0.5f); k.Box(con, new Vector3(0, -0.5f, 0), new Vector3(Long, 0.9f, 14), 0, 0.3f, true, true); k.Box(con, new Vector3(0, 10.2f, 0), new Vector3(Long, 1, 24), 0, 0.3f, true, true);
            foreach (int e in new[] { -1, 1 })
            {
                foreach (float y in new[] { 0.3f, 9.4f }) k.Box(steel, new Vector3(0, y, e * 7), new Vector3(Long, 0.8f, 0.8f), 0, 0.3f, true, true); for (float x = -h; x < h; x += 20) { k.Tube(steel, new Vector3(x, 0.4f, e * 7), new Vector3(x + 10, 9.3f, e * 7), 0.42f, 6, false); k.Tube(steel, new Vector3(x + 10, 9.3f, e * 7), new Vector3(x + 20, 0.4f, e * 7), 0.42f, 6, false); }
                for (float x = -h; x < h; x += 4) { k.Tube(iron, new Vector3(x, 10.7f, e * 11.8f), new Vector3(x, 11.8f, e * 11.8f), 0.05f, 4, false); k.Tube(iron, new Vector3(x, 0, e * 6), new Vector3(x, 1.1f, e * 6), 0.03f, 4, false); } foreach (var (y, z) in new[] { (11.8f, 11.8f), (1.1f, 6f) }) k.Tube(iron, new Vector3(-h, y, e * z), new Vector3(h, y, e * z), 0.04f, 4, false); k.Block(con, new Vector3(0, -24, e * 5), new Vector3(4, 23, 4), 0, 0.3f);
            }
            yield return null; k.Block(con, new Vector3(0, -24, 0), new Vector3(7, 4, 20), 0, 0.3f); var water = EuroTex.Water("#3F6F86"); k.Ground(water, Rect.MinMaxRect(-h, -Deep, h, Deep), -22, 0.05f);
            var white = M("#F2F0EA", 0.4f); foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 3; i++) { float x = R(-60, 60), z = e * R(70, 380); if (i == which) { k.Box(M(i == 0 ? "#1F4E8C" : "#8E2F22", 0.3f), new Vector3(x, -19.4f, z), new Vector3(46, 5, 9)); k.Box(white, new Vector3(x - 15, -14, z), new Vector3(8, 6, 8)); for (int c = 0; c < 6; c++) k.Box(M(c % 3 == 0 ? "#C8322E" : c % 3 == 1 ? "#E8B93A" : "#2F7A55"), new Vector3(x - 7 + c * 4.6f, -15.6f, z), new Vector3(4.2f, 2.6f, 7)); } else { k.Box(white, new Vector3(x, -21.4f, z), new Vector3(7, 1.2f, 2.2f)); foreach (int s in new[] { -1, 1 }) k.Tri(white, new Vector3(x, -20.4f, z), new Vector3(x, s > 0 ? -10 : -20.4f, z), s > 0 ? new Vector3(x + 3.4f, -20.4f, z) : new Vector3(x, -10, z), Vector2.zero, Vector2.up, Vector2.right); } }
            if (which == 2) foreach (int e in new[] { -1, 1 }) { k.Cyl(con, new Vector3(0, -24, e * 16), 3.8f, 70, 6, false, 0.3f, 2.6f); for (int i = 1; i <= 7; i++) foreach (int d in new[] { -1, 1 }) k.Tube(steel, new Vector3(0, 14 + i * 4.4f, e * 15), new Vector3(d * i * 11, 11, e * 12), 0.13f, 4, false); }
        }

        /// 160 m of open sea, for the boat: waves, a sail or a freighter, gulls.
        IEnumerator Swell(Kit k, int which)
        {
            const float h = Long / 2; k.Ground(EuroTex.Water("#3F6F86"), Rect.MinMaxRect(-h, -Deep, h, Deep), -22, 0.05f); var foam = M("#E6EEF0", 0.3f); var white = M("#F2F0EA", 0.4f); for (int i = 0; i < 46; i++) { float x = R(-74, 74), z = R(-300, 300), w = R(3, 9); if (Mathf.Abs(z) < 24) continue; k.Box(foam, new Vector3(x, -21.9f, z), new Vector3(w, 0.1f, 0.5f), Quaternion.Euler(0, R(-20, 20), 0), Vector2.one, false, true); } yield return null;
            // Our own wake.
            foreach (int e in new[] { -1, 1 }) for (float x = -h; x < h; x += 5) k.Box(foam, new Vector3(x + 2.5f, -21.86f, e * (17 + Mathf.Sin(x * Mathf.PI / 40) * 1.2f)), new Vector3(5.2f, 0.1f, 1.8f), 0, 1, false, true);
            foreach (int e in new[] { -1, 1 }) { float x = R(-50, 50), z = e * R(90, 360); if (which == 0) { k.Box(M(e > 0 ? "#1F4E8C" : "#8E2F22", 0.3f), new Vector3(x, -19.4f, z), new Vector3(50, 5, 9)); k.Box(white, new Vector3(x - 17, -14, z), new Vector3(8, 6, 8)); for (int c = 0; c < 6; c++) k.Box(M(c % 3 == 0 ? "#C8322E" : c % 3 == 1 ? "#E8B93A" : "#2F7A55"), new Vector3(x - 8 + c * 4.8f, -15.6f, z), new Vector3(4.4f, 2.6f, 7)); } else if (which == 1) { k.Box(white, new Vector3(x, -21.4f, z), new Vector3(7, 1.2f, 2.2f)); foreach (int s in new[] { 0, 1 }) { Vector3 a = new Vector3(x, -20.4f, z), b = new Vector3(x, -10, z), c = new Vector3(x + 3.4f, -20.4f, z); if (s == 0) k.Tri(white, a, b, c, Vector2.zero, Vector2.up, Vector2.right); else k.Tri(white, c, b, a, Vector2.right, Vector2.up, Vector2.zero); } } for (int g = 0; g < 4; g++) { var p = new Vector3(R(-70, 70), R(1, 12), e * R(16, 60)); k.Tube(white, p, p + new Vector3(0.5f, 0, 0), 0.08f, 6); foreach (int w in new[] { -1, 1 }) k.Tube(white, p + new Vector3(0.25f, 0.03f, 0), p + new Vector3(0.1f, 0.26f, w * 0.75f), 0.05f, 4, true, 0.015f); } }
        }

        /// The ferry's train deck: it stays where the train stands, open at both sides, with rails, lifeboats and the funnel behind.
        void FerryDeck(Kit k)
        {
            const float a = -120, b = 120; var steelA = M("#8E979C", 0.4f); var whiteA = M("#F2F4F3", 0.4f); var hull = M("#1F4A36", 0.4f); var orange = M("#E0702A", 0.4f); var wood = Surf.Get("timber", "#A98A62") ?? M("#A98A62"); void Bx(Material m, float x0, float x1, float y0, float y1, float z0, float z1) => k.Box(m, new Vector3((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), new Vector3(x1 - x0, y1 - y0, z1 - z0), 0, 0.3f, true, true);
            Bx(wood, a, b, -0.6f, 0.02f, -14, 14); foreach (int e in new[] { -1, 1 }) { foreach (int s in new[] { -1, 1 }) Bx(M("#A9AEB3", 0.8f), a, b, 0.02f, 0.2f, e * 2.3f + s * 0.75f - 0.05f, e * 2.3f + s * 0.75f + 0.05f); Bx(hull, a, b, -23, -0.6f, e > 0 ? 13.4f : -14, e > 0 ? 14 : -13.4f); Bx(whiteA, a, b, -1.6f, -0.8f, e > 0 ? 14 : -14.1f, e > 0 ? 14.1f : -14); foreach (float y in new[] { 0.45f, 0.8f, 1.15f }) k.Tube(whiteA, new Vector3(a, y, e * 13.7f), new Vector3(b, y, e * 13.7f), 0.035f, 5, false); for (float x = a; x <= b; x += 3) k.Tube(whiteA, new Vector3(x, 0, e * 13.7f), new Vector3(x, 1.15f, e * 13.7f), 0.04f, 5, false);
                for (float x = a + 12; x < b; x += 24) { Bx(steelA, x - 0.25f, x + 0.25f, 0, 8.2f, e * 11.2f - 0.25f, e * 11.2f + 0.25f); k.Tube(orange, new Vector3(x + 7, 6.2f, e * 12.4f), new Vector3(x + 12, 6.2f, e * 12.4f), 1, 12); k.Dome(whiteA, new Vector3(x + 9.5f, 6.8f, e * 12.4f), 1.2f, 0.8f, 12, 4); foreach (float u in new[] { 7.6f, 11.4f }) k.Tube(steelA, new Vector3(x + u, 8.2f, e * 12.4f), new Vector3(x + u, 7, e * 12.4f), 0.05f, 5); k.Ring(orange, new Vector3(x + 4, 0.95f, e * 13.5f), 0.36f, 0.09f, 16); Bx(wood, x + 2, x + 5, 0.4f, 0.5f, e * 10.4f - 0.3f, e * 10.4f + 0.3f); } }
            Bx(whiteA, a, b, 8.2f, 8.8f, -14, 14); for (float x = a + 6; x < b; x += 12) foreach (int e in new[] { -1, 1 }) Bx(Shapes.Glow(Shapes.Hex("#FFF1D8")), x - 0.6f, x + 0.6f, 8.08f, 8.2f, e * 6 - 0.15f, e * 6 + 0.15f); Bx(whiteA, 40, 100, 8.8f, 15, -10, 10); Bx(Town.Fit.HouseGlass, 39.8f, 100.2f, 11.4f, 13.4f, -10.1f, 10.1f); k.Cyl(hull, new Vector3(20, 8.8f, 0), 3.4f, 9, 18, true, 0.5f, 3); k.Cyl(whiteA, new Vector3(20, 14, 0), 3.4f, 1.4f, 18);
        }

        /// A farm: the house, a barn at a corner to it, a shed. brick: the way they build in the north.
        void Farm(Kit k, Func<float, float, float> H, float x, float z, bool north)
        {
            var wall = north ? EuroTex.Brick("#B0694A") : EuroTex.Stucco(Plaster[dice.Next(Plaster.Length)]); var stone = north ? wall : EuroTex.Stone("#C8B48E"); var roof = EuroTex.RoofTile(); float y = Mathf.Min(H(x - 12, z), H(x + 12, z)); House(k, new Vector3(x, y, z), 15, 9, 6.4f, 0, wall, roof); House(k, new Vector3(x - 15, H(x - 15, z + 9), z + 9), 13, 8, 4.4f, 90, stone, roof); House(k, new Vector3(x + 15, H(x + 15, z + 6), z + 6), 7, 6, 3.2f, 0, stone, roof);
            var hay = M("#D9C07A"); for (int i = 0; i < 4; i++) k.Tube(hay, new Vector3(x + 9 + i * 1.6f, H(x + 9, z - 9) + 0.7f, z - 9), new Vector3(x + 9 + i * 1.6f, H(x + 9, z - 9) + 0.7f, z - 7.6f), 0.7f, 10);
        }

        /// A village round its church.
        void Village(Kit k, Func<float, float, float> H, float x, float z, int houses, bool north)
        {
            var roof = EuroTex.RoofTile(); for (int i = 0; i < houses; i++) { float a = i * 2.4f, r = 13 + i * 3.2f, hx = Mathf.Clamp(x + Mathf.Cos(a) * r, -66, 66), hz = z + Mathf.Sin(a) * r * 0.8f; House(k, new Vector3(hx, H(hx, hz), hz), R(8, 12), R(7, 9), 3.1f * dice.Next(2, 4) + 0.4f, i % 3 * 30 - 30, EuroTex.Stucco(Plaster[(i + houses) % Plaster.Length]), roof); }
            var stone = north ? EuroTex.Brick("#B0694A") : EuroTex.Stone("#D2C4A4"); float y = H(x, z); k.Block(stone, new Vector3(x, y - 3, z), new Vector3(20, 13, 10), 0, 0.5f); k.Gable(roof, stone, new Vector3(x, y + 10, z), 20, 10, 3, 0, 0.4f, 0.4f); k.Block(stone, new Vector3(x - 13, y - 3, z), new Vector3(5, 27, 5), 0, 0.5f); k.Hip(roof, new Vector3(x - 13, y + 24, z), 5, 5, north ? 6 : 2.4f, 0, 0.4f, 0.4f); var dark = M("#2E3338"); foreach (int e in new[] { -1, 1 }) { k.Box(dark, new Vector3(x - 13, y + 20, z + e * 2.53f), new Vector3(1.5f, 3, 0.06f)); k.Box(dark, new Vector3(x - 13 + e * 2.53f, y + 20, z), new Vector3(0.06f, 3, 1.5f)); }
        }

        /// The sea side: a stone wall under the line, rocks at its foot, a beach, and the water out to the haze.
        void Sea(Kit k, Func<float, float, float> H, Material rock, Material bank)
        {
            const float h = Long / 2; var stone = EuroTex.Stone("#B5A88E"); var sand = Surf.Get("sand", "#DCC79A", 1, true) ?? PocketPet.Look.Dirt(1); var water = EuroTex.Water("#3C7F92"); k.Ground(bank, Rect.MinMaxRect(-h, -14, h, -4.7f), 0, 0.12f); k.Box(stone, new Vector3(0, -7, -14.4f), new Vector3(Long, 16, 0.9f)); k.Box(EuroTex.Stone("#D2C7AF"), new Vector3(0, 1.05f, -14.4f), new Vector3(Long, 0.24f, 1.2f));
            float[] rows = { 14.8f, 26, 40, 58 }; for (int j = 0; j + 1 < rows.Length; j++) k.Hill(sand, new Vector3(-h, Shore(rows[j + 1]), -rows[j + 1]), new Vector3(-h, Shore(rows[j]), -rows[j]), new Vector3(h, Shore(rows[j]), -rows[j]), new Vector3(h, Shore(rows[j + 1]), -rows[j + 1]), new Vector2(-h, -rows[j + 1]) * 0.2f, new Vector2(-h, -rows[j]) * 0.2f, new Vector2(h, -rows[j]) * 0.2f, new Vector2(h, -rows[j + 1]) * 0.2f);
            k.Ground(water, Rect.MinMaxRect(-h, -Deep, h, -46), -15.6f, 0.05f); var foam = M("#EEF4F4", 0.3f); k.Ground(foam, Rect.MinMaxRect(-h, -47.2f, h, -46.4f), -15.56f, 0.2f); k.Ground(foam, Rect.MinMaxRect(-h, -51.6f, h, -51.2f), -15.57f, 0.2f);
            for (int i = 0; i < 16; i++) { float x = R(-70, 70), z = -R(38, 74), s = R(1.2f, 4.4f); k.Dome(rock, new Vector3(x, -17, z), s, s * R(0.9f, 1.6f), 7, 3); } var hull = M("#F2F0EA", 0.4f); var blue = M("#2F6CA8", 0.4f); for (int i = 0; i < 4; i++) { float x = R(-66, 66), z = -R(90, 330); k.Box(i % 2 == 0 ? hull : blue, new Vector3(x, -15.2f, z), new Vector3(6, 1.1f, 2)); k.Box(hull, new Vector3(x - 1, -14, z), new Vector3(2, 1.4f, 1.5f)); if (i % 2 == 0) k.Tri(hull, new Vector3(x + 0.4f, -14.4f, z), new Vector3(x + 0.4f, -6.5f, z), new Vector3(x + 3, -14.4f, z), Vector2.zero, Vector2.up, Vector2.right); if (i % 2 == 0) k.Tri(hull, new Vector3(x + 3, -14.4f, z), new Vector3(x + 0.4f, -6.5f, z), new Vector3(x + 0.4f, -14.4f, z), Vector2.right, Vector2.up, Vector2.zero); }
        }
        static float Shore(float a) => Mathf.Lerp(-13.4f, -16.6f, Mathf.InverseLerp(14, 58, a));

        /// What stands on the horizon: ridge behind ridge, bluer the further off, or the sea with headlands.
        void Distance(Kit k, string look)
        {
            float Ridge(float x, float s, float high) => high * (0.55f + 0.25f * Mathf.Sin(x * 0.0021f + s) + 0.14f * Mathf.Sin(x * 0.0057f + s * 2.1f) + 0.07f * Mathf.Sin(x * 0.0143f + s * 3.7f) + (look == "peaks" ? 0.10f * Mathf.Abs(Mathf.Sin(x * 0.0091f + s)) + 0.06f * Mathf.Abs(Mathf.Sin(x * 0.023f + s * 5)) : 0));
            (float z, float high, string hex)[] lines = look == "peaks" ? new[] { (640f, 210f, "#5C7050"), (980f, 400f, "#6F7F7C"), (1450f, 660f, "#93A0AC") } : look == "plain" ? new[] { (620f, 9f, "#5F7846"), (1000f, 14f, "#738A66"), (1700f, 190f, "#A3B2BE") } : look == "woods" ? new[] { (620f, 40f, "#4C6440"), (980f, 70f, "#647A66"), (1600f, 120f, "#94A5AC") } : look == "fells" ? new[] { (640f, 60f, "#C9D3DC"), (1000f, 190f, "#C3CED8"), (1500f, 420f, "#B4C1CE") } : look == "sound" || look == "ferry" ? new[] { (1500f, 14f, "#8FA3AC") } : look == "coast" ? new[] { (640f, 170f, "#7A8456"), (1050f, 330f, "#7F8F84"), (1600f, 520f, "#9DABB4") } : new[] { (640f, 95f, "#7B8650"), (960f, 170f, "#7F8F70"), (1500f, 300f, "#9AA9AC") };
            foreach (int e in new[] { -1, 1 })
            {
                if (look == "sound" || look == "ferry") { k.Ground(EuroTex.Water("#3F6F86"), Rect.MinMaxRect(-3200, e > 0 ? Deep - 6 : -2300, 3200, e > 0 ? 2300 : -Deep + 6), -22.1f, 0.02f); var w = M("#F2F4F5", 0.3f); if (e < 0 && look == "sound") for (int i = 0; i < 14; i++) { float x = -900 + i * 130, z = -900 - Mathf.Sin(i * 0.24f) * 160; k.Tube(w, new Vector3(x, -22, z), new Vector3(x, 46, z), 1.7f, 7, false, 1); for (int b = 0; b < 3; b++) { float a = i * 0.8f + b * 2.094f; k.Tube(w, new Vector3(x, 46, z + 3), new Vector3(x + Mathf.Cos(a) * 34, 46 + Mathf.Sin(a) * 34, z + 3), 1, 4, false, 0.2f); } } }
                if (look == "coast" && e < 0) { k.Ground(EuroTex.Water("#3C7F92"), Rect.MinMaxRect(-3200, -2300, 3200, -Deep + 6), -15.9f, 0.02f); continue; }
                float foot = Rise(look, Deep) - 9; if (look != "sound" && look != "ferry") k.Ground(M(lines[0].hex, 0.05f), Rect.MinMaxRect(-3200, e > 0 ? Deep - 12 : -2000, 3200, e > 0 ? 2000 : -Deep + 12), foot, 0.02f);
                for (int l = 0; l < lines.Length; l++)
                {
                    var (z, high, hex) = lines[l]; var m = M(hex, 0.03f); var snow = M("#EEF2F6", 0.1f); float s = l * 1.9f + (e > 0 ? 0 : 2.6f); const float step = 60;
                    for (float x = -3200; x < 3200; x += step)
                    {
                        float a = foot + Ridge(x, s, high), b = foot + Ridge(x + step, s, high), back = high * 0.9f; Vector3 p = new Vector3(x, foot - 4, e * z), q = new Vector3(x + step, foot - 4, e * z), c = new Vector3(x + step, b, e * (z + back)), d = new Vector3(x, a, e * (z + back));
                        void Slope(Material w, Vector3 p0, Vector3 q0, Vector3 c0, Vector3 d0) { if (e > 0) k.Face(w, p0, d0, c0, q0, Vector2.one * 0.02f); else k.Face(w, q0, c0, d0, p0, Vector2.one * 0.02f); }
                        if ((look == "peaks" || look == "fells") && l == 2) { float t = 0.62f + 0.06f * Mathf.Sin(x * 0.02f), t2 = 0.62f + 0.06f * Mathf.Sin((x + step) * 0.02f); var pd = Vector3.Lerp(p, d, t); var qc = Vector3.Lerp(q, c, t2); Slope(m, p, q, qc, pd); Slope(snow, pd, qc, c, d); } else Slope(m, p, q, c, d);
                    }
                }
            }
        }
    }
}
