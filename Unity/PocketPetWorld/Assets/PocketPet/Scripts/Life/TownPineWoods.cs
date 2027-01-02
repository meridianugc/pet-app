using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Pinecrest's trees. Far off, each is a few ragged tiers with snow on them, thousands to a mesh.
    /// The ones around you get a full model with every bough drooping under its own snow.
    public partial class Town
    {
        /// Every tree close enough to walk among: foot, height, spread, turn.
        readonly List<(Vector3 at, float tall, float wide, float turn)> firs = new List<(Vector3, float, float, float)>();
        readonly Dictionary<Vector2Int, List<int>> firGrid = new Dictionary<Vector2Int, List<int>>();
        /// Trees planted in the town by hand, drawn along with the forest.
        readonly List<(Vector3 at, float tall)> pineTown = new List<(Vector3, float)>();
        const float FirCell = 24, FirNear = 52;
        const int FirPool = 56;

        /// A pine in the town: kept off the streets.
        void TownFir(Vector3 at, float tall)
        {
            if (OnRoad(at.x, at.z, 3) || AtTownLot(at.x, at.z, 2.6f) || Basement.Near(at.x, at.z, 7.5f)) return;      // its branches would hang in the way down
            foreach (var r in Solids) { var q = r; q.xMin -= 1.6f; q.yMin -= 1.6f; q.xMax += 1.6f; q.yMax += 1.6f; if (q.Contains(new Vector2(at.x, at.z))) return; }
            pineTown.Add((at, tall)); Solids.Add(new Rect(at.x - 0.4f, at.z - 0.4f, 0.8f, 0.8f));
        }

        /// The far trees of one patch of forest, kept so a tree can step aside for its full model.
        /// G and S are what a patch is built from; once it's drawn they go, and its corners are read back from the shape to move a tree.
        class FirPatch
        {
            public MB G = new MB(), S = new MB(); public Mesh Green, Snow;
            public List<Vector3> GreenAt, SnowAt;
            static readonly Stack<List<Vector3>> spare = new Stack<List<Vector3>>();

            public void Open()
            {
                if (GreenAt != null) return;
                GreenAt = spare.Count > 0 ? spare.Pop() : new List<Vector3>(); SnowAt = spare.Count > 0 ? spare.Pop() : new List<Vector3>();
                GreenAt.Clear(); SnowAt.Clear();
                if (Green != null) Green.GetVertices(GreenAt);
                if (Snow != null) Snow.GetVertices(SnowAt);
            }

            public void Close()
            {
                const UnityEngine.Rendering.MeshUpdateFlags Quick = UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds | UnityEngine.Rendering.MeshUpdateFlags.DontValidateIndices;
                if (GreenAt == null) return;
                if (Green != null) Green.SetVertices(GreenAt, 0, GreenAt.Count, Quick);
                if (Snow != null) Snow.SetVertices(SnowAt, 0, SnowAt.Count, Quick);
                spare.Push(GreenAt); spare.Push(SnowAt); GreenAt = SnowAt = null;
            }
        }
        readonly List<(FirPatch p, int g0, int g1, int s0, int s1)> firFar = new List<(FirPatch, int, int, int, int)>();

        void PlantFir(FirPatch p, Vector3 at, float tall, float wide, float turn)
        {
            int g = p.G.V.Count, s = p.S.V.Count; FarFir(p.G, p.S, at, tall, wide, turn);
            firFar.Add((p, g, p.G.V.Count, s, p.S.V.Count)); KnowFir(at, tall, wide, turn);
        }

        /// Sinks a far tree out of sight, or brings it back.
        void FarFirShown(int tree, bool shown, HashSet<FirPatch> changed)
        {
            var (p, g0, g1, s0, s1) = firFar[tree]; float by = shown ? 1024 : -1024; changed.Add(p); p.Open(); var g = p.GreenAt; var s = p.SnowAt;
            for (int i = g0; i < g1 && i < g.Count; i++) { var v = g[i]; v.y += by; g[i] = v; }
            for (int i = s0; i < s1 && i < s.Count; i++) { var v = s[i]; v.y += by; s[i] = v; }
        }

        static void Redraw(HashSet<FirPatch> changed)
        {
            foreach (var p in changed) p.Close();
        }

        void KnowFir(Vector3 at, float tall, float wide, float turn)
        {
            var c = new Vector2Int(Mathf.FloorToInt(at.x / FirCell), Mathf.FloorToInt(at.z / FirCell));
            if (!firGrid.TryGetValue(c, out var l)) firGrid[c] = l = new List<int>();
            l.Add(firs.Count); firs.Add((at, tall, wide, turn));
        }

        /// The far tree: ragged skirts, each dusted from the tip down.
        static void FarFir(MB green, MB snow, Vector3 at, float tall, float wide, float turn)
        {
            const int Sides = 5; float[] r = { 1, 0.74f, 0.46f }, y0 = { 0.13f, 0.38f, 0.63f }, y1 = { 0.58f, 0.8f, 1 };
            for (int t = 0; t < 3; t++)
            {
                var tip = at + Vector3.up * (tall * y1[t]); int n = Sides * 2;
                Vector3 Rim(int i) { float a = turn + t * 0.9f + i * Mathf.PI * 2 / n, k = i % 2 == 0 ? 1 : 0.68f; return at + new Vector3(Mathf.Cos(a) * wide * r[t] * k, tall * y0[t] + (i % 2 == 0 ? 0 : tall * 0.045f), Mathf.Sin(a) * wide * r[t] * k); }
                for (int i = 0; i < n; i++)
                {
                    var a = Rim(i); var b = Rim(i + 1); FirFace(green, a, tip, b);
                    if (i % 2 == 0) { var up = Vector3.up * 0.07f; FirFace(snow, Vector3.Lerp(tip, Rim(i - 1), 0.62f) + up, tip + up, Vector3.Lerp(tip, a, 0.86f) + up); FirFace(snow, Vector3.Lerp(tip, a, 0.86f) + up, tip + up, Vector3.Lerp(tip, b, 0.62f) + up); }
                }
            }
        }

        static void FirFace(MB m, Vector3 a, Vector3 tip, Vector3 b)
        {
            int i = m.V.Count; var n = Vector3.Cross(tip - a, b - a).normalized; if (n.y < 0) n = -n; n = (n + Vector3.up * 0.35f).normalized;
            m.V.Add(a); m.V.Add(tip); m.V.Add(b); m.U.Add(Vector2.zero); m.U.Add(Vector2.up); m.U.Add(Vector2.right); m.N.Add(n); m.N.Add(n); m.N.Add(n);
            bool flip = Vector3.Dot(Vector3.Cross(tip - a, b - a), n) < 0; m.T.Add(i); m.T.Add(flip ? i + 2 : i + 1); m.T.Add(flip ? i + 1 : i + 2);
        }

        // ---------- The trees around you ----------

        readonly List<Transform> firPool = new List<Transform>();
        readonly Dictionary<int, int> firOut = new Dictionary<int, int>();   // tree -> its model
        readonly List<int> firFree = new List<int>();
        static GameObject[] firModels;
        float firClock;

        void FirModels()
        {
            firModels = new GameObject[5];
            for (int i = 0; i < firModels.Length; i++)
            {
                // Two meters across and ten tall; each tree stretches it to its own size.
                var k = new Kit { Chart = true }; Fir(k, k, Vector3.zero, 10, 2, i * 7 + 1, 11 + i % 3, 0.55f + i * 0.09f, true);
                firModels[i] = k.Build(pineRoot, "Fir", true, true); firModels[i].SetActive(false);
            }
            for (int i = 0; i < FirPool; i++) { var t = Instantiate(firModels[i % 5], pineRoot).transform; t.name = "Fir near"; firPool.Add(t); firFree.Add(i); }
        }

        /// Hands the full models to the nearest trees, a few at a time.
        void FirLod(Vector3 cam)
        {
            if ((firClock -= Time.unscaledDeltaTime) > 0) return;
            firClock = 0.15f;
            if (cam.x > Mtn.East + 60 || cam.z < -5000) { if (firOut.Count > 0) { var all = new HashSet<FirPatch>(); foreach (var p in firOut) { firPool[p.Value].gameObject.SetActive(false); firFree.Add(p.Value); FarFirShown(p.Key, true, all); } firOut.Clear(); Redraw(all); } return; }
            if (firModels == null || firPool.Count == 0) FirModels();
            var drop = new List<int>(); var changed = new HashSet<FirPatch>();
            foreach (var p in firOut) { var q = firs[p.Key].at; if (new Vector2(q.x - cam.x, q.z - cam.z).sqrMagnitude > (FirNear + 8) * (FirNear + 8) || cam.y > q.y + 70) drop.Add(p.Key); }
            foreach (int i in drop) { int m = firOut[i]; firPool[m].gameObject.SetActive(false); firFree.Add(m); firOut.Remove(i); FarFirShown(i, true, changed); }
            var c = new Vector2Int(Mathf.FloorToInt(cam.x / FirCell), Mathf.FloorToInt(cam.z / FirCell)); var want = new List<(float d, int i)>();
            for (int x = -3; x <= 3; x++)
                for (int z = -3; z <= 3; z++)
                    if (firGrid.TryGetValue(new Vector2Int(c.x + x, c.y + z), out var l))
                        foreach (int i in l)
                        {
                            if (firOut.ContainsKey(i)) continue;
                            var q = firs[i].at; float d = new Vector2(q.x - cam.x, q.z - cam.z).magnitude; if (d < FirNear && cam.y < q.y + 60) want.Add((d, i));
                        }
            want.Sort((a, b) => a.d.CompareTo(b.d)); int put = 0;
            foreach (var (_, i) in want)
            {
                if (firFree.Count == 0 || ++put > 8) break;
                int m = firFree[firFree.Count - 1]; firFree.RemoveAt(firFree.Count - 1); firOut[i] = m; FarFirShown(i, false, changed); var t = firPool[m]; var (at, tall, wide, turn) = firs[i];
                t.SetPositionAndRotation(at, Quaternion.Euler(0, turn * Mathf.Rad2Deg, 0)); t.localScale = new Vector3(wide * 0.6f, tall * 0.106f, wide * 0.6f); t.gameObject.SetActive(true); Reach.Sort(t);
            }
            Redraw(changed);
        }

        // ---------- Chimney smoke ----------

        readonly List<(Transform t, int at)> smokes = new List<(Transform, int)>();
        float smokeClock;

        /// Ten threads of smoke that move to whichever chimneys are nearest.
        public IEnumerable<Transform> PineSmoke()
        {
            for (int i = 0; i < 10 && i < PineSmokes.Count; i++) { var t = new GameObject("Chimney smoke").transform; t.SetParent(pineRoot, false); t.position = PineSmokes[i]; smokes.Add((t, i)); yield return t; }
        }

        void SmokeLod(Vector3 cam)
        {
            if ((smokeClock -= Time.unscaledDeltaTime) > 0 || smokes.Count == 0) return;
            smokeClock = 1;
            var near = new List<int>(); for (int i = 0; i < PineSmokes.Count; i++) near.Add(i);
            near.Sort((a, b) => (PineSmokes[a] - cam).sqrMagnitude.CompareTo((PineSmokes[b] - cam).sqrMagnitude)); near.RemoveRange(smokes.Count, near.Count - smokes.Count);
            foreach (var s in smokes) near.Remove(s.at);
            for (int i = 0; i < smokes.Count && near.Count > 0; i++)
            {
                float d = (PineSmokes[smokes[i].at] - cam).sqrMagnitude; if ((PineSmokes[near[0]] - cam).sqrMagnitude > d * 0.8f) continue;
                smokes[i].t.position = PineSmokes[near[0]]; smokes[i] = (smokes[i].t, near[0]); near.RemoveAt(0);
            }
        }

        // ---------- The snow underfoot ----------

        /// The mountains' colors (drawn once over the whole range) laid over close-up snow, so the
        /// ground has grain and little drifts by your feet and rock and woods from far away.
        static Material SnowGround(Texture2D over, Rect field)
        {
            var from = Surf.Get("snow", (Color?)null, 1, true);
            if (from == null || !from.HasProperty("_DetailAlbedoMap")) return null;
            var m = new Material(from) { name = "Mountain snow" }; Shapes.SetColor(m, Color.white);
            m.SetTexture("_DetailAlbedoMap", over); m.SetFloat("_BumpScale", 0.9f); m.SetFloat("_Smoothness", 0.75f);
            // The second map is placed on top of the first one's tiling, so undo that. Mesh coordinates are meters / 2.
            float tile = m.GetTextureScale("_BaseMap").x * 0.5f;
            m.SetTextureScale("_DetailAlbedoMap", new Vector2(1 / (tile * field.width), 1 / (tile * field.height)));
            m.SetTextureOffset("_DetailAlbedoMap", new Vector2(-field.xMin / field.width, -field.yMin / field.height));
            return m;
        }
        const float SnowDay = 0.76f;   // keeps sunlit snow below pure white, so its drifts and footprints show
        const float SnowR = 0.746f, SnowG = 0.783f, SnowB = 0.828f;   // the snow map's own average (linear)
    }
}
