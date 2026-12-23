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

        /// Height of the sand under the water on Main Beach (0 on dry land).
        public static float SeaFloor(float x, float z)
        {
            if (!SwimArea.Contains(new Vector2(x, z))) return 0;
            float d = SandEdge - z;
            if (d <= -0.5f) return 0;
            if (d < 17) return Mathf.Lerp(0, OceanY - 0.6f, (d + 0.5f) / 17.5f);
            return OceanY - 3;
        }

        /// How deep the water is where you stand (0 on dry sand or anywhere but Main Beach).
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
            if (Mathf.Abs(p.x - PierX) < PierEndHalf + 2 && p.z > PierEnd - PierEndDepth - 2) return false;
            if (p.x > PierX - 64 && p.x < PierX && p.z > PierEnd - 39 && p.z < PierEnd - 1) return false;   // the coaster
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
            var swellM = Shapes.Mat(Shapes.Hex("#4FA9D6"), 0.9f);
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
            // The buoy line: as far out as the lifeguards let you swim.
            var buoy = Shapes.Mat(Shapes.Hex("#F2803A"), 0.5f);
            var rope = Shapes.Mat(Shapes.Hex("#F4F1EA"), 0.2f);
            for (float x = SwimArea.xMin + 2; x < SwimArea.xMax; x += 9)
            {
                if (Mathf.Abs(x - PierX) < PierHalf + 2) continue;
                Shapes.Ball(root, V(x, OceanY + 0.1f, SwimOut + 0.6f), 0.55f, buoy, "Buoy");
            }
            Shapes.Box(root, V((SwimArea.xMin + PierX - PierHalf) / 2, OceanY + 0.08f, SwimOut + 0.6f), V(PierX - PierHalf - SwimArea.xMin, 0.05f, 0.05f), rope, "Buoy rope");
            Shapes.Box(root, V((PierX + PierHalf + SwimArea.xMax) / 2, OceanY + 0.08f, SwimOut + 0.6f), V(SwimArea.xMax - PierX - PierHalf, 0.05f, 0.05f), rope, "Buoy rope");

            // Swell Surf: the board shack on the sand below Surf Town.
            var s = Shapes.Mat(Shapes.Hex("#2EC4B6"), 0.35f);
            var a = SurfShack;
            Shapes.Box(root, a + V(0, 1.4f, -1.6f), V(7, 2.8f, 3.2f), Plank, "Surf shack");
            Shapes.Box(root, a + V(0, 2.95f, -1.6f), V(7.8f, 0.3f, 4.2f), s, "Surf shack roof");
            Shapes.Box(root, a + V(0, 1.05f, 0.05f), V(6.2f, 0.12f, 0.6f), Stucco, "Counter");
            Sign(a + V(0, 3.6f, 0.2f), 180, "SWELL SURF", "#2EC4B6", 5, 0.9f);
            string[] boards = { "#FF6B6B", "#FFD166", "#3DDC97", "#4F7CC7", "#E86A9A", "#F4F1EA" };
            for (int i = 0; i < 6; i++)
            {
                var b = Shapes.Box(root, a + V(-4.6f + (i % 2) * 0.1f, 1.2f, -2.8f + i * 0.5f), V(0.5f, 2.3f, 0.08f), Shapes.Mat(Shapes.Hex(boards[i]), 0.6f), "Board rack");
                b.transform.localRotation = Quaternion.Euler(0, 90, 8);
            }
            Solids.Add(new Rect(a.x - 3.9f, a.z - 3.3f, 7.8f, 3.1f));
            Solids.Add(new Rect(a.x - 5f, a.z - 3.3f, 0.8f, 3.1f));

            // The marina dock: a kiosk at the head of the first dock, rentals tied up along it.
            var m = MarinaDesk;
            Shapes.Box(root, m + V(-3.2f, 1.3f, 0.2f), V(3, 2.6f, 2.4f), Stucco, "Marina kiosk");
            Shapes.Box(root, m + V(-3.2f, 2.75f, 0.2f), V(3.6f, 0.3f, 3), Shapes.Mat(Shapes.Hex("#1F6FB2"), 0.4f), "Kiosk roof");
            Sign(m + V(-3.2f, 3.4f, -1.1f), 180, "MARINA RENTALS", "#1F6FB2", 3.4f, 0.7f);
            Solids.Add(new Rect(m.x - 4.7f, m.z - 1, 3, 2.4f));
            foreach (var z in new[] { -700f, -720f, -740f })
                foreach (var side in new[] { -1f, 1f }) Shapes.Cylinder(root, V(MarinaDockX + side * 1.4f, 0.3f, z), V(0.2f, 0.3f, 0.2f), Pole, "Cleat post");
        }

        // ---------- The Pacific Plunge ----------

        public readonly List<Vector3> CoasterPath = new List<Vector3>();
        public const int CoasterStation = 6;

        static readonly (float t, float h)[] CoasterKeys =
        {
            (0, 1.2f), (0.06f, 1.2f), (0.30f, 18f), (0.335f, 18.4f), (0.42f, 2.4f), (0.52f, 11f), (0.60f, 3f),
            (0.68f, 8.5f), (0.76f, 2.2f), (0.86f, 5.2f), (0.94f, 1.2f), (1, 1.2f),
        };

        static Vector3 CoasterAt(float t)
        {
            float a = t * Mathf.PI * 2;
            float cx = PierX - 34, cz = PierEnd - 20;
            float h = 1.2f;
            for (int k = 0; k + 1 < CoasterKeys.Length; k++)
                if (t >= CoasterKeys[k].t && t <= CoasterKeys[k + 1].t)
                {
                    float u = Mathf.InverseLerp(CoasterKeys[k].t, CoasterKeys[k + 1].t, t);
                    h = Mathf.Lerp(CoasterKeys[k].h, CoasterKeys[k + 1].h, u * u * (3 - 2 * u));
                    break;
                }
            return new Vector3(cx + 24 * Mathf.Cos(a) + 3 * Mathf.Sin(2 * a), h, cz + 15 * Mathf.Sin(a));
        }

        void Coaster(Transform g)
        {
            var c = new GameObject("Pacific Plunge").transform; c.SetParent(g, false);
            var rail = Shapes.Mat(Shapes.Hex("#E2463F"), 0.45f);
            var post = Shapes.Mat(Shapes.Hex("#F4F1EA"), 0.3f);
            const int n = 200;
            CoasterPath.Clear();
            for (int i = 0; i < n; i++) CoasterPath.Add(CoasterAt(i / (float)n));
            for (int i = 0; i < n; i++)
            {
                var p = CoasterPath[i]; var q = CoasterPath[(i + 1) % n];
                var d = q - p; var right = Vector3.Cross(Vector3.up, d).normalized;
                Seg(c, p + right * 0.55f, q + right * 0.55f, 0.16f, rail, "Coaster rail");
                Seg(c, p - right * 0.55f, q - right * 0.55f, 0.16f, rail, "Coaster rail");
                if (i % 2 == 0) Seg(c, p - right * 0.6f - V(0, 0.12f, 0), p + right * 0.6f - V(0, 0.12f, 0), 0.1f, post, "Coaster tie");
                if (i % 5 == 0 && p.y > 1.6f)
                {
                    bool overDeck = p.x > PierX - PierEndHalf && p.z > PierEnd - PierEndDepth;
                    float baseY = overDeck ? 0.06f : OceanY - 1.2f;
                    Seg(c, V(p.x, baseY, p.z), p - V(0, 0.15f, 0), 0.32f, post, "Coaster post");
                }
            }
            // The station: a covered platform where the train waits.
            var st = CoasterPath[CoasterStation];
            Shapes.Box(c, V(st.x + 1.6f, 0.5f, st.z), V(1.6f, 1.0f, 9), Plank, "Station platform");
            foreach (var dz in new[] { -4f, 4f }) Shapes.Box(c, V(st.x + 2.2f, 2.0f, st.z + dz), V(0.18f, 4, 0.18f), post, "Station post");
            Shapes.Box(c, V(st.x + 0.8f, 4.1f, st.z), V(4, 0.25f, 10), rail, "Station roof");
            Sign(V(st.x + 2.4f, 4.9f, st.z), 90, "PACIFIC PLUNGE", "#E2463F", 6, 0.9f, c);
            Solids.Add(Rect.MinMaxRect(PierX - PierEndHalf, PierEnd - PierEndDepth + 2, st.x + 2.5f, PierEnd - 2));
            // Rails round the end of the pier.
            foreach (var side in new[] { -1, 1 })
                Shapes.Box(g, V(PierX + side * (PierEndHalf - 0.2f), 1.0f, PierEnd - PierEndDepth / 2), V(0.12f, 0.1f, PierEndDepth), Stucco, "Pier rail");
            Shapes.Box(g, V(PierX, 1.0f, PierEnd - PierEndDepth + 0.2f), V(PierEndHalf * 2, 0.1f, 0.12f), Stucco, "Pier rail");
            for (float x = PierX - PierEndHalf; x <= PierX + PierEndHalf; x += 4) Shapes.Box(g, V(x, 0.5f, PierEnd - PierEndDepth + 0.2f), V(0.1f, 1.0f, 0.1f), Stucco, "Rail post");
        }

        /// Where the coaster train is after s meters, and which way it points.
        public (Vector3 at, Vector3 fwd) CoasterPose(float s)
        {
            int n = CoasterPath.Count;
            float total = CoasterLength;
            s = Mathf.Repeat(s, total);
            for (int i = 0; i < n; i++)
            {
                var a = CoasterPath[i]; var b = CoasterPath[(i + 1) % n];
                float len = (b - a).magnitude;
                if (s <= len) return (Vector3.Lerp(a, b, len > 0 ? s / len : 0), (b - a).normalized);
                s -= len;
            }
            return (CoasterPath[0], (CoasterPath[1] - CoasterPath[0]).normalized);
        }

        float coasterLength = -1;
        public float CoasterLength
        {
            get
            {
                if (coasterLength < 0)
                {
                    coasterLength = 0;
                    for (int i = 0; i < CoasterPath.Count; i++) coasterLength += (CoasterPath[(i + 1) % CoasterPath.Count] - CoasterPath[i]).magnitude;
                }
                return coasterLength;
            }
        }

        public float CoasterStationS
        {
            get { float s = 0; for (int i = 0; i < CoasterStation; i++) s += (CoasterPath[i + 1] - CoasterPath[i]).magnitude; return s; }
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
            bool on = floor < -0.001f && p.y < 0.05f && (Pet == null || !Pet.Riding) && (Who == null || (!Who.Sitting && !Who.Lying));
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
