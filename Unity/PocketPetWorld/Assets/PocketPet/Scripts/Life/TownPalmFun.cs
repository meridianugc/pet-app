using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Palm Shores part 2, the world side: rolling waves, the swim area and its buoy line,
    /// the Pacific Plunge coaster out over the water, the surf shack, the marina dock, and
    /// where boats can go.
    public partial class Town
    {
        public const float SwimOut = SandEdge - 70;            // the buoy line
        public const float PierEndHalf = 24, PierEndDepth = 40;
        public const float MarinaDockX = HarborWest + 14, MarinaDockEnd = -760;
        public static readonly Rect SwimArea = Rect.MinMaxRect(CliffEast + 1, SwimOut, HarborWest - 1, SandEdge + 0.5f);
        /// Every beach you can swim off: Main Beach, the Malibu sand and the coves under the Silver Bay cliffs. Each has its
        /// buoy line, so the sea never just stops you.
        static readonly Rect MalibuSwim = Rect.MinMaxRect(PalmWest + 1, SwimOut, -199, SandEdge + 0.5f), CliffSwim = Rect.MinMaxRect(RiverE + 1.5f, SwimOut, 1898, SandEdge + 0.5f);
        static readonly Rect[] Swims = { SwimArea, MalibuSwim, CliffSwim };
        static bool Swim(float x, float z) { if (z > SandEdge + 0.5f || z < SwimOut) return false; foreach (var r in Swims) if (r.Contains(new Vector2(x, z))) return true; return false; }
        const float WheelsWet = SandEdge - 12.5f;      // cars go down the wet sand as far as the first wave
        /// The ground under a car's wheels: the beach slopes down to the water.
        public static float WheelY(float x, float z, float fromY) { float g = GroundY(x, z, fromY); return z < SandEdge + 0.5f && z > SwimOut && g < 0.01f ? g + SeaFloor(x, z) : g; }
        public static readonly Vector3 SurfShack = new Vector3(-10, 0, -661);
        public static readonly Vector3 SurfBreak = new Vector3(-10, 0, SandEdge - 52);
        public static readonly Vector3 FishSpot = new Vector3(PierX + 2, 0, PierEnd - PierEndDepth + 1.4f);
        public static readonly Vector3 WheelStand = new Vector3(PierX + 12, 0, PierEnd - 22 + 4.2f);
        public static readonly Vector3 MarinaDesk = new Vector3(MarinaDockX, 0, -677.5f);

        /// Rects that block cars but not people (the swim area).
        public readonly List<Rect> CarOnly = new List<Rect>();
        /// Moored boats in the harbor (boats you drive steer around them).
        public readonly List<Rect> Moored = new List<Rect>();
        readonly List<Transform> gondolas = new List<Transform>();
        public IReadOnlyList<Transform> Gondolas => gondolas;
        public Transform Wheel => wheel;
        /// Degrees a second; the ride speeds it up while you're aboard.
        public float WheelSpeed = 4;

        // ---------- The sea floor and the swim area ----------

        /// Height of the sand under the water off a beach (0 on dry land).
        public static float SeaFloor(float x, float z)
        {
            if (!Swim(x, z) || Afloat || OnPier(x, z)) return 0;
            if (OnVesper(x, z)) return VesperFloor(x);
            float d = SandEdge - z;
            if (d <= -0.5f) return 0;
            if (d < 17) return Mathf.Lerp(0, OceanY - 0.6f, (d + 0.5f) / 17.5f);
            return OceanY - 3;
        }

        /// Up on Sunset Pier: planks underfoot, whatever the sea does below. (The swim area runs right
        /// across under the pier, and without this you sank through the deck and swam to the rides.)
        public static bool OnPier(float x, float z) => z > PierEnd - PierEndDepth - 0.5f && z < -654
            && Mathf.Abs(x - PierX) < (z < PierEnd ? PierEndHalf : PierHalf) + 0.1f;

        /// How deep the water is where you stand (0 on dry sand).
        public static float SwimDepth(Vector3 p) => Mathf.Max(0, OceanY - SeaFloor(p.x, p.z));
        public const float SwimDeep = 0.75f;       // deeper than this you're swimming, not wading

        /// Open water a boat can drive on: the Pacific past the buoys, the harbor between the
        /// docks, and the river mouth up to the Coast Highway bridge.
        public bool BoatWater(Vector3 p)
        {
            var q = new Vector2(p.x, p.z);
            if (p.x > -214 && p.x < -96 && p.z > -778) return false;      // the rocks round Cliffside Manor
            if (p.x < World.xMin + 6 || p.x > World.xMax - 6 || p.z < World.yMin + 6) return false;
            if (p.x > RiverW + 1 && p.x < RiverE - 1 && p.z < CoastZ - 12 && p.z >= SandEdge - 12) return true;
            if (p.z > SandEdge - 12) return p.x > HarborWest + 0.8f && p.x < RiverW && p.z < -681.5f && HarborFree(q);
            if (p.x > SwimArea.xMin - 3 && p.x < HarborWest + 0.8f && p.z > SwimOut - 3) return false;   // swimmers
            if (p.z > SwimOut - 3 && (p.x < MalibuSwim.xMax && p.x > MalibuSwim.xMin - 3 || p.x > CliffSwim.xMin - 3)) return false;
            if (Mathf.Abs(p.x - PierX) < PierEndHalf + 2 && p.z > PierEnd - PierEndDepth - 2) return false;
            if (CoasterTrack.Area.Contains(q)) return false;
            if (p.x >= HarborWest && p.x < RiverW && p.z > -681.5f) return false;
            if (p.x >= HarborWest - 1 && p.x < RiverW) return HarborFree(q);
            return true;
        }

        bool HarborFree(Vector2 q)
        {
            for (float x = HarborWest + 14; x < RiverW - 8; x += 26)
                if (Mathf.Abs(q.x - x) < 2.4f && q.y > -762) return false;
            foreach (var r in Moored) if (r.Contains(q)) return false;
            return true;
        }

        // ---------- Waves ----------

        class Swell { public Transform body, foam; public float x0, x1; }
        readonly List<Swell> swells = new List<Swell>();
        public const float WavePeriod = 9f;
        public const int WaveCount = 5;

        /// Where a rolling wave is (0 far out, 1 breaking on the sand) at time t.
        public static float WaveU(int i, float t) => Mathf.Repeat(t / WavePeriod + i / (float)WaveCount, 1);
        public static float WaveZ(float u) => Mathf.Lerp(SwimOut - 26, SandEdge - 11.5f, u);

        void Waves()
        {
            var g = new GameObject("Waves").transform; g.SetParent(root, false);
            var swellM = Surf.Water("#1D7C98", 0f, 1.2f);
            var foamM = HouseMat.For("Foam#FFFFFF");
            // Each wave runs in two pieces, either side of Sunset Pier.
            foreach (var (x0, x1) in new[] { (PalmWest + 6, -216f), (CliffEast + 4, PierX - PierHalf - 0.4f), (PierX + PierHalf + 0.4f, HarborWest - 1) })
                for (int i = 0; i < WaveCount; i++)
                {
                    var b = Strip(g, "Swell", x0, x1, i * 31 + x0, true, swellM);
                    var f = Strip(g, "Whitewater", x0, x1, i * 31 + x0, false, foamM);
                    swells.Add(new Swell { body = b, foam = f, x0 = x0, x1 = x1 });
                }
        }

        /// Lacy foam where the water meets the sand.
        void ShoreFoam(float x0, float x1)
        {
            var m = HouseMat.For("Foam#FFFFFF");
            foreach (var (dz, w) in new[] { (3.2f, 4.2f), (10.5f, 3f) })
            {
                var t = Strip(root, "Surf foam", x0, x1, x0 + dz * 9, false, m);
                t.position = V((x0 + x1) / 2, OceanY + 0.03f, SandEdge - dz); t.localScale = V(1, 1, w);
            }
        }

        /// A long strip along the shore that wanders in and out, so no wave is a ruler-straight line.
        /// raised: a rounded swell one unit high whose height comes and goes; otherwise a flat ribbon of foam.
        static Transform Strip(Transform parent, string name, float x0, float x1, float seed, bool raised, Material mat)
        {
            int nx = Mathf.Max(2, Mathf.RoundToInt((x1 - x0) / 3)), nz = raised ? 8 : 1;
            float mid = (x0 + x1) / 2;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            for (int i = 0; i <= nx; i++)
            {
                float x = Mathf.Lerp(x0, x1, i / (float)nx), s = x + seed;
                float bend = (Mathf.PerlinNoise(s * 0.035f + 200, 3.7f) - 0.5f) * 1.1f + (Mathf.PerlinNoise(s * 0.16f + 200, 9.1f) - 0.5f) * 0.3f;
                float tall = Mathf.Clamp01(0.2f + 1.3f * Mathf.PerlinNoise(s * 0.028f + 200, 5.3f));
                for (int j = 0; j <= nz; j++)
                {
                    float w = j / (float)nz, c = Mathf.Sin(w * Mathf.PI);
                    // The face toward the shore (w near 1) is the steeper one.
                    v.Add(new Vector3(x - mid, raised ? c * c * tall : 0, (raised ? Mathf.Pow(w, 0.75f) : w) - 0.5f + bend));
                    uv.Add(new Vector2(s / 9f, Mathf.Lerp(0.02f, 0.98f, w)));
                    if (i == nx || j == nz) continue;
                    int a = i * (nz + 1) + j, b = a + nz + 1;
                    tri.Add(a); tri.Add(a + 1); tri.Add(b); tri.Add(b); tri.Add(a + 1); tri.Add(b + 1);
                }
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0);
            mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(mid, 0, 0);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        void TickWaves()
        {
            float t = Time.time;
            for (int k = 0; k < swells.Count; k++)
            {
                var w = swells[k];
                float u = WaveU(k % WaveCount, t), z = WaveZ(u);
                // Builds as it comes in, stands up, then breaks into whitewater and runs up the sand.
                float h = u < 0.72f ? Mathf.Lerp(0.15f, 1.0f, u / 0.72f) : Mathf.Lerp(1.0f, 0.04f, (u - 0.72f) / 0.28f);
                w.body.position = V(w.body.position.x, OceanY - 0.04f, z);
                w.body.localScale = V(1, h * 0.95f, 5f + u * 3);
                bool breaking = u > 0.62f;
                w.foam.gameObject.SetActive(breaking);
                if (breaking)
                {
                    float b = (u - 0.62f) / 0.38f;
                    w.foam.position = V(w.foam.position.x, OceanY + 0.06f + h * 0.62f, z + 0.6f + b * 1.5f);
                    w.foam.localScale = V(1, 1, Mathf.Lerp(1.6f, 6.5f, b));
                }
            }
        }

        // ---------- The beach and the marina ----------

        void BeachFun()
        {
            Waves();
            // The buoy lines: as far out as the lifeguards let you swim, and across the ends of a beach where nothing else closes it.
            var lines = new SortedDictionary<int, Kit>(); Kit Near(float x) { int at = Mathf.FloorToInt(x / 200); if (!lines.TryGetValue(at, out var had)) lines[at] = had = new Kit { Chart = true }; return had; } var orange = Pt("#F2803A", 0.5f); var white = Pt("#F4F1EA", 0.5f); var rope = Pt("#E8DDB8", 0.2f);
            void Buoys(Vector3 a, Vector3 b)
            {
                float len = (b - a).magnitude; var d = (b - a) / len; var turn = Quaternion.LookRotation(d); int n = Mathf.Max(1, Mathf.RoundToInt(len / 9)); float gap = len / n; a.y = 0;
                bool Pier(float s) => Mathf.Abs(a.x + d.x * s - PierX) < PierHalf + 2 && Mathf.Abs(d.x) > 0.5f;
                for (int j = 0; j <= n; j++)
                {
                    if (Pier(j * gap)) continue;
                    var c = a + d * (j * gap) + Vector3.up * (OceanY - 0.1f); var k = Near(c.x); k.Cyl(orange, c, 0.34f, 0.42f, 12, false, 0.5f, 0.3f); k.Cyl(white, c + Vector3.up * 0.42f, 0.305f, 0.13f, 12, false, 0.5f, 0.27f); k.Dome(orange, c + Vector3.up * 0.55f, 0.27f, 0.24f, 12, 4); k.Tube(white, c + Vector3.up * 0.75f, c + Vector3.up * 1.0f, 0.03f, 6);
                    if (j == n || Pier((j + 1) * gap)) continue;
                    for (int i = 1; i < 6; i++) { var p = a + d * (j * gap + i * gap / 5) + Vector3.up * (OceanY + 0.05f); k.Tube(rope, p - d * (gap / 5), p, 0.03f, 4, false); if (i < 5) k.Tube(i % 2 == 0 ? orange : white, p - d * 0.13f, p + d * 0.13f, 0.09f, 7); }
                }
            }
            float z = SwimOut + 0.6f, wet = SandEdge - 11.5f; Buoys(V(SwimArea.xMin + 2, 0, z), V(SwimArea.xMax - 2, 0, z));
            Buoys(V(MalibuSwim.xMin + 0.6f, 0, wet), V(MalibuSwim.xMin + 0.6f, 0, z)); Buoys(V(MalibuSwim.xMin + 0.6f, 0, z), V(MalibuSwim.xMax, 0, z));
            Buoys(V(CliffSwim.xMin + 0.6f, 0, wet), V(CliffSwim.xMin + 0.6f, 0, z)); Buoys(V(CliffSwim.xMin + 0.6f, 0, z), V(CliffSwim.xMax - 0.6f, 0, z)); Buoys(V(CliffSwim.xMax - 0.6f, 0, z), V(CliffSwim.xMax - 0.6f, 0, wet));
            foreach (var l in lines.Values) l.Build(root, "Buoy line", false, true);
            MarinaHut();
        }

        // ---------- The Pacific Plunge ----------

        /// Where the front car waits, on the rails beside the platform.
        public static Vector3 CoasterStop => CoasterTrack.At(0);

        void Coaster(Transform g) { var steps = CoasterSteps(g, false); while (steps.MoveNext()) { } }

        /// `release` frees the shapes' second copy as they're made, for a coaster that is built while you play.
        System.Collections.IEnumerator CoasterSteps(Transform g, bool release)
        {
            var c = new GameObject("Pacific Plunge").transform; c.SetParent(g, false);
            var rail = Shapes.Mat(Shapes.Hex("#E2463F"), 0.45f);
            var post = Shapes.Mat(Shapes.Hex("#F4F1EA"), 0.3f);
            var dark = Shapes.Mat(Shapes.Hex("#2A2D35"), 0.5f);
            var bulb = Shapes.Glow(Shapes.Hex("#FFD98A"));
            // Steel track: two running rails, a fat spine below them and ties between, all in a few big meshes.
            var k = new Kit();
            var spots = new List<(float s, Vector3 p, Vector3 f, Vector3 u)>(CoasterTrack.Every(1f));
            Vector3 Off((float s, Vector3 p, Vector3 f, Vector3 u) q, float side, float up) => q.p + Vector3.Cross(q.u, q.f) * side + q.u * up;
            yield return null;
            for (int i = 0; i < spots.Count; i++)
            {
                if (i % 60 == 59) yield return null;
                var a = spots[i]; var b = spots[(i + 1) % spots.Count];
                foreach (int e in new[] { -1, 1 }) k.Tube(rail, Off(a, e * 0.5f, 0), Off(b, e * 0.5f, 0), 0.055f, 6, false);
                k.Tube(rail, Off(a, 0, -0.42f), Off(b, 0, -0.42f), 0.15f, 8, false);
                foreach (int e in new[] { -1, 1 }) k.Tube(rail, Off(a, e * 0.5f, -0.02f), Off(a, 0, -0.4f), 0.035f, 4, false);
                k.Tube(rail, Off(a, -0.5f, -0.03f), Off(a, 0.5f, -0.03f), 0.03f, 4, false);
                if (a.s < CoasterTrack.Lift + 3) k.Tube(dark, Off(a, 0, 0.03f), Off(b, 0, 0.03f), 0.04f, 4, false);     // the chain
                if (i % 4 == 0 && a.p.y > 2.2f) foreach (int e in new[] { -1, 1 }) k.Box(bulb, Off(a, e * 0.62f, -0.06f), V(0.09f, 0.09f, 0.09f));
            }
            // Columns down to the deck or the sea bed, never through a stretch of track below.
            for (int i = 0; i < spots.Count; i += 9)
            {
                if (i % 90 == 81) yield return null;
                var a = spots[i];
                var top = Off(a, 0, -0.5f);
                if (CoasterTrack.TrackBelow(a.p, a.s, 1.7f)) continue;
                bool Deck(float x, float z) => OnPier(x, z);
                float Foot(float x, float z) => Deck(x, z) ? 0.02f : OceanY - 1.6f;
                k.Tube(post, V(top.x, Foot(top.x, top.z), top.z), top, a.p.y > 12 ? 0.24f : 0.17f, 10, false);
                if (a.p.y < 7) continue;
                // The tall ones get a brace leaning in from the side.
                var side = Vector3.Cross(Vector3.up, a.f).normalized;
                foreach (int e in new[] { 1, -1 })
                {
                    var foot = top + side * e * a.p.y * 0.26f;
                    if (foot.x > PierX - PierHalf - 0.6f || Deck(foot.x, foot.z) || CoasterTrack.TrackBelow(foot, a.s, 1.8f) || CoasterTrack.TrackBelow((foot + top) / 2, a.s, 1.8f)) continue;
                    k.Tube(post, V(foot.x, Foot(foot.x, foot.z), foot.z), top - V(0, 0.8f, 0), 0.13f, 8, false);
                    break;
                }
            }
            if (release) { yield return null; var steps = k.BuildSteps(c, "Coaster track", true, true); while (steps.MoveNext()) yield return null; } else k.Build(c, "Coaster track");
            // The station: a covered platform where the train waits.
            var st = CoasterStop;
            Shapes.Box(c, V(st.x + 1.65f, 0.5f, st.z - 2), V(1.6f, 1.0f, 9), Plank, "Station platform");
            foreach (var dz in new[] { -6f, 2f }) Shapes.Box(c, V(st.x + 2.2f, 2.0f, st.z + dz), V(0.18f, 4, 0.18f), post, "Station post");
            Shapes.Box(c, V(st.x + 0.8f, 4.45f, st.z - 2), V(4, 0.25f, 10), rail, "Station roof");
            foreach (var dz in new[] { -6f, 2f }) Shapes.Box(c, V(st.x + 2.2f, 4.2f, st.z + dz), V(0.18f, 0.5f, 0.18f), post, "Station post");
            Sign(V(st.x + 2.4f, 5.2f, st.z - 2), 90, "PACIFIC PLUNGE", "#E2463F", 6, 0.9f, c);
            Solids.Add(Rect.MinMaxRect(st.x - 0.9f, PierEnd - PierEndDepth + 3, st.x + 1.2f, PierEnd - 1)); Solids.Add(new Rect(st.x + 0.8f, st.z - 6.6f, 1.8f, 9.2f));      // the rails and the platform; behind them the deck is open
            // Rails round the end of the pier.
            foreach (var side in new[] { -1, 1 })
                Shapes.Box(g, V(PierX + side * (PierEndHalf - 0.2f), 1.0f, PierEnd - PierEndDepth / 2), V(0.12f, 0.1f, PierEndDepth), Stucco, "Pier rail");
            Shapes.Box(g, V(PierX, 1.0f, PierEnd - PierEndDepth + 0.2f), V(PierEndHalf * 2, 0.1f, 0.12f), Stucco, "Pier rail");
            for (float x = PierX - PierEndHalf; x <= PierX + PierEndHalf; x += 4) Shapes.Box(g, V(x, 0.5f, PierEnd - PierEndDepth + 0.2f), V(0.1f, 1.0f, 0.1f), Stucco, "Rail post");
        }
    }

    /// Sinks you into the water on Main Beach: wading up to the waist, then swimming flat
    /// at the surface. Mochi paddles with his head up.
    public class SwimFeet : MonoBehaviour
    {
        public Dog Pet;
        public Sim Who;
        bool was;
        Transform ring;

        public bool Swimming { get; private set; }
        public float Depth { get; private set; }

        void LateUpdate()
        {
            var p = transform.position;
            float floor = Town.SeaFloor(p.x, p.z);
            bool on = floor < -0.001f && p.y < 0.05f && (Pet == null || !Pet.Riding) && (Who == null || (!Who.Sitting && !Who.Lying)) && !(Rooftops.Aloft && Who != null);
            Depth = on ? Town.SwimDepth(p) : 0;
            Swimming = on && Depth > Town.SwimDeep && Pet == null;
            if (ring == null)
            {
                ring = Shapes.Cylinder(transform, Vector3.zero, new Vector3(Pet != null ? 0.9f : 1.4f, 0.01f, Pet != null ? 0.9f : 1.4f), Shapes.Mat(new Color(1, 1, 1, 0.55f), 0.3f), "Splash ring").transform;
                ring.gameObject.SetActive(false);
            }
            ring.gameObject.SetActive(Depth > 0.05f);
            if (Depth > 0.05f)
            {
                ring.position = new Vector3(p.x, Town.OceanY + 0.03f, p.z);
                float k = 1 + Mathf.Sin(Time.time * 3.1f) * 0.08f;
                ring.localScale = new Vector3((Pet != null ? 0.9f : 1.4f) * k, 0.01f, (Pet != null ? 0.9f : 1.4f) * k);
            }
            if (!on && !was) return;
            float y = 0;
            if (on) y = Pet != null ? Mathf.Max(floor, Town.OceanY - 0.34f) : Swimming ? Town.OceanY - 0.22f + Mathf.Sin(Time.time * 2.4f) * 0.04f : floor;
            Transform body = Who != null && Who.Look != null ? Who.Look.Body : null;
            for (int i = 0; i < transform.childCount; i++)
            {
                var c = transform.GetChild(i);
                if (c == ring) continue;
                var l = c.localPosition;
                l.y = y;
                if (c == body) l.z = Swimming ? -0.85f : 0;
                c.localPosition = l;
            }
            if (body != null && Who != null && !Who.Lying)
                body.localRotation = Swimming ? Quaternion.Euler(78, 0, Mathf.Sin(Time.time * 3.4f) * 6) : Quaternion.identity;
            was = on;
        }
    }
}
