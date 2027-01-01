using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Makes the mountains: snow, rock and fir woods, the roads' plowed shoulders, the two rivers under their bridges, and the painted
    /// Victorian streets of Steamboat Springs and Breckenridge. Lodges, cabins, lifts and lamps come from Pinecrest's workshop.
    public partial class Town
    {
        static readonly Material MtRock = Surf.Get("rock", "#7C7A78", 0.5f, true, 1.5f) ?? Pt("#7C7A78", 0.1f), MtScree = Surf.Get("rock", "#A5A6A8", 0.6f, true, 1.5f) ?? Pt("#A5A6A8", 0.1f), MtSnowWide = Surf.Get("snow", "#EEF2F7", 0.35f, true) ?? PineSnow, MtRiver = Surf.Water("#35606E", 0.2f), MtIce = Shapes.Mat(Shapes.Hex("#D4E6EF"), 0.9f);

        /// Snow from the desert's last hills on up; bare rock where it's too steep to lie.
        static Material MtLand(Vector3 c, Vector3 n)
        {
            float ragged = Mathf.PerlinNoise(c.x * 0.006f + 11, c.z * 0.006f + 37) - 0.5f; if (c.x > (c.z > 5000 ? -2960 + ragged * 300 : -2560 + ragged * 500)) return null; float up = c.y - West.TownY; if (c.z < 5000 && up < 26 + ragged * 60 && c.z + ragged * 500 < 4640) return null;
            if (n.y < 0.7f) return MtRock; if (n.y < 0.77f && ragged > 0) return MtScree; if (up > 7 && up < 300 && West.Wooded(c.x, c.z) > 0.6f && !West.OnRun(c.x, c.z, -14)) return MtWoodFloor; return MtSnowWide;
        }

        // ---------- Using Pinecrest's workshop for a piece of the West ----------

        readonly List<PineBlock> westPines = new List<PineBlock>(); readonly List<(PineJob job, Transform at)> heldPines = new List<(PineJob, Transform)>();
        /// Whatever Pinecrest's makers put up in here goes into the piece being made, and comes and goes with it.
        void InPine(System.Action make)
        {
            var keep = pineRoot; pineRoot = root; int blocks = pineBlocks.Count, smokes = PineSmokes.Count, paths = pinePaths.Count, decks = PineDecks.Count; westPines.RemoveAll(b => b.G == null);
            try { make(); }
            finally { pineRoot = keep; for (int i = blocks; i < pineBlocks.Count; i++) westPines.Add(pineBlocks[i]); pineBlocks.RemoveRange(blocks, pineBlocks.Count - blocks); PineSmokes.RemoveRange(smokes, PineSmokes.Count - smokes); pinePaths.RemoveRange(paths, pinePaths.Count - paths); PineDecks.RemoveRange(decks, PineDecks.Count - decks); }
        }
        /// A home you can buy: its porch is open between the rails, so you can walk up to the door.
        bool porchWay;
        /// A building of Pinecrest's in a piece of the West: what's solid now (its porch too), its shape a little at a time (PinesUp).
        void HoldPine(PineJob j, float solid)
        {
            Rect On(float x0, float z0, float x1, float z1) { var c0 = j.G.TransformPoint(V(x0, 0, z0)); var c1 = j.G.TransformPoint(V(x1, 0, z1)); return Rect.MinMaxRect(Mathf.Min(c0.x, c1.x), Mathf.Min(c0.z, c1.z), Mathf.Max(c0.x, c1.x), Mathf.Max(c0.z, c1.z)); }
            // A great lodge has no porch rail: you walk right up to its wings, its hall stands out a little, and only the posts of the canopy are in the way.
            var r = On(-j.W / 2 - 0.2f, j.Hall > 0 ? -0.1f : -2.35f, j.W / 2 + 0.2f, j.D + 0.2f); if (j.Hall > 0) { float post = Mathf.Min(j.Hall * 0.62f, 8.5f) / 2 - 0.4f; Solids.Add(On(-j.Hall / 2 - 0.15f, -1.6f, j.Hall / 2 + 0.15f, 0)); foreach (int e in new[] { -1, 1 }) Solids.Add(On(e * post - 0.5f, -3.5f, e * post + 0.5f, -0.8f)); }
            j.B.Foot = r; if (porchWay && j.Hall <= 0) { Solids.Add(On(-j.W / 2 - 0.2f, 0, j.W / 2 + 0.2f, j.D + 0.2f)); foreach (int e in new[] { -1, 1 }) Solids.Add(On(e * 1.15f, -2.35f, e * (j.W / 2 + 0.2f), 0)); } else Solids.Add(r); Map.Add((r, MapBlock, 3)); heldPines.Add((j, root));
        }
        IEnumerator PinesUp()
        {
            var mine = heldPines.FindAll(h => h.at == root); heldPines.RemoveAll(h => h.at == root || h.at == null);
            foreach (var (j, _) in mine) { var steps = j.K.BuildSteps(j.G, "Building", true, true); while (steps.MoveNext()) yield return null; j.Glass.Build(j.G, "Glass", false, true); j.Snow.Build(j.G, PineSnow, "Snow"); yield return null; }
        }
        static IEnumerator Steps(Kit k, Transform to, string name, bool shadows = true) { var s = k.BuildSteps(to, name, shadows, true); while (s.MoveNext()) yield return null; }

        // ---------- Mountain houses on a street ----------

        /// The top of a Victorian: a false front with a bracketed cornice, or a steep gable, under half a metre of snow.
        void SnowCrown(Kit k, CityFronts fronts, TowerStyle s, Rect r, float y, int streets, int seed, bool gable)
        {
            var trim = s.Stone; for (int i = 0; i < 4; i++) { if ((streets & (1 << i)) == 0) continue; var e = new Side(r, i); foreach (float x in new[] { 0, e.Wide - 0.2f }) e.Box(k, trim, x, x + 0.2f, ShopTall, y, 0.05f, 0.02f, false); e.Box(k, trim, 0, e.Wide, y - 0.16f, y + 0.08f, 0.1f); }
            if (gable) { GableSnow(k, fronts, s, r, y, streets, seed); return; }
            k.Ground(PineSnow, Inset(r, 0.1f), y + 0.4f); var tin = Sf("corrugated", "#8E959B", 3); var c = r.center; var vent = V(c.x + (seed % 5 - 2) * 0.9f, y + 0.3f, c.y); k.Box(tin, vent + V(0, 0.6f, 0), V(1.7f, 1.2f, 1.2f)); k.Box(PineSnow, vent + V(0, 1.3f, 0), V(1.8f, 0.24f, 1.3f), 0, 0.5f, true, true);
            for (int i = 0; i < 4; i++)
            {
                var e = new Side(r, i); if ((streets & (1 << i)) == 0) { e.Box(k, s.Plain, 0, e.Wide, y, y + 0.55f, 0, 0.22f); e.Box(k, PineSnow, 0, e.Wide, y + 0.55f, y + 0.72f, 0.03f, 0.27f); continue; }
                float w = e.Wide, h = 1.45f, a = w * 0.27f, b = w * 0.73f; int way = (seed + i) % 3; e.Box(k, s.Plain, 0, w, y, y + h, 0, 0.3f); float mid = way == 2 ? h : h + 0.85f; if (way < 2) e.Box(k, s.Plain, a, b, y + h, y + mid, 0, 0.3f);
                foreach (var (x0, x1, t) in way == 2 ? new[] { (0f, w, h) } : new[] { (0f, a, h), (a, b, mid), (b, w, h) })
                {
                    for (float x = x0 + 0.2f; x < x1 - 0.1f; x += 0.7f) e.Box(k, trim, x, x + 0.16f, y + t - 0.42f, y + t - 0.12f, 0.3f); e.Box(k, trim, x0 - 0.06f, x1 + 0.06f, y + t - 0.12f, y + t + 0.02f, 0.42f, 0.32f); e.Box(k, trim, x0 - 0.1f, x1 + 0.1f, y + t + 0.02f, y + t + 0.12f, 0.5f, 0.34f);
                    e.Box(k, PineSnow, x0 - 0.08f, x1 + 0.08f, y + t + 0.12f, y + t + 0.3f, 0.46f, 0.32f); k.Tube(PineSnow, e.P(x0, y + t + 0.3f, 0.08f), e.P(x1, y + t + 0.3f, 0.08f), 0.24f, 8);
                }
                // A sunburst or a fan in the middle of the front, and the year it was built.
                if (way == 0) for (int n = 0; n < 7; n++) { float q = Mathf.PI * (n + 0.5f) / 7; var o = e.P(w / 2, y + h - 0.2f, 0.04f); k.Tube(trim, o, o + e.Right * Mathf.Cos(q) * 0.62f + Vector3.up * Mathf.Sin(q) * 0.62f, 0.035f, 5); }
                var side = e; float eave = y + h - 0.12f; fronts.Details.Add(d => Icicles(d, side.P(0.2f, eave, 0.4f), side.P(w - 0.2f, eave, 0.4f), seed + 3, 0.4f));
            }
        }

        void GableSnow(Kit k, CityFronts fronts, TowerStyle s, Rect r, float y, int streets, int seed)
        {
            bool alongZ = (streets & 3) != 0; float w = alongZ ? r.width : r.height, len = alongZ ? r.height : r.width, h = w / 2, rise = Mathf.Min(h, 7) * 0.84f; var c = r.center; Vector3 P(float a, float up, float b) => alongZ ? V(c.x + a, y + up, r.yMin + b) : V(r.xMin + b, y + up, c.y - a);
            var shake = Surf.Get("shingle", s.Hex, 1.2f) ?? s.Plain; var under = Pt("#4A4642", 0.1f); const float O = 0.55f, E = 0.12f, T = 0.34f; float Y(float a) => rise * (1 - Mathf.Abs(a) / h);
            foreach (int e in new[] { -1, 1 })
            {
                float a0 = e < 0 ? -h - E : 0, a1 = e < 0 ? 0 : h + E; void Plane(Material m, float lift, bool up) { var p = new[] { P(a0, Y(a0) + lift, -O), P(a0, Y(a0) + lift, len + O), P(a1, Y(a1) + lift, len + O), P(a1, Y(a1) + lift, -O) }; var u = new[] { new Vector2(0, 0), new Vector2(0, len / 2), new Vector2(w / 4, len / 2), new Vector2(w / 4, 0) }; if (up) k.Quad(m, p[0], p[1], p[2], p[3], u[0], u[1], u[2], u[3]); else k.Quad(m, p[3], p[2], p[1], p[0], u[3], u[2], u[1], u[0]); }
                Plane(PineSnow, T, true); Plane(under, 0, false); float out_ = e < 0 ? a0 : a1; Sheet(k, PineSnow, P(out_, Y(out_), -O), P(out_, Y(out_) + T, -O), P(out_, Y(out_) + T, len + O), P(out_, Y(out_), len + O));
                foreach (float b in new[] { -O, len + O }) { Sheet(k, PineSnow, P(a0, Y(a0) + 0.02f, b), P(a0, Y(a0) + T, b), P(a1, Y(a1) + T, b), P(a1, Y(a1) + 0.02f, b)); float z = b < 0 ? b - 0.03f : b + 0.03f; Sheet(k, s.Stone, P(a0, Y(a0) - 0.26f, z), P(a0, Y(a0) + 0.06f, z), P(a1, Y(a1) + 0.06f, z), P(a1, Y(a1) - 0.26f, z)); }
            }
            k.Tube(PineSnow, P(0, rise + T - 0.08f, -O), P(0, rise + T - 0.08f, len + O), 0.2f, 9);
            foreach (int f in new[] { 0, 1 })
            {
                float b = f == 0 ? 0 : len; Vector3 p0 = P(-h, 0, b), p1 = P(0, rise, b), p2 = P(h, 0, b); var u0 = new Vector2(-h, 0) / 2; var u1 = new Vector2(0, rise) / 2; var u2 = new Vector2(h, 0) / 2; if (f == 0) k.Tri(shake, p0, p1, p2, u0, u1, u2); else k.Tri(shake, p2, p1, p0, u2, u1, u0);
                // An attic window with a hood, and turned braces up in the peak.
                float o = f == 0 ? -0.05f : len + 0.05f, on = f == 0 ? -1 : 1; var yaw = alongZ ? 0 : 90; var m = P(0, rise * 0.36f, o); k.Box(s.Stone, m, V(1.35f, 1.7f, 0.1f), yaw, 0.5f, true, true); k.Box(LateRoom, P(0, rise * 0.36f, o + on * 0.06f), V(1.05f, 1.4f, 0.02f), yaw, 0.5f, true, true); k.Box(s.Stone, P(0, rise * 0.36f, o + on * 0.08f), V(1.05f, 0.05f, 0.03f), yaw); k.Box(s.Stone, P(0, rise * 0.36f, o + on * 0.08f), V(0.05f, 1.4f, 0.03f), yaw); k.Box(PineSnow, P(0, rise * 0.36f + 0.93f, o + on * 0.08f), V(1.5f, 0.14f, 0.26f), yaw, 0.5f, true, true);
                float far = o + on * 0.42f; k.Tube(s.Stone, P(-h * 0.26f, rise * 0.74f, far), P(h * 0.26f, rise * 0.74f, far), 0.05f, 6); k.Tube(s.Stone, P(0, rise * 0.74f, far), P(0, rise * 1.16f + T, far), 0.05f, 6); foreach (int e in new[] { -1, 1 }) k.Tube(s.Stone, P(0, rise * 0.76f, far), P(e * h * 0.13f, rise * 0.87f, far), 0.035f, 5);
                bool street = (streets & (alongZ ? f == 0 ? 1 : 2 : f == 0 ? 4 : 8)) != 0; if (street) fronts.Details.Add(d => { foreach (int e in new[] { -1, 1 }) Icicles(d, P(e * h, -0.24f, far), P(e * h * 0.1f, rise * 0.9f - 0.24f, far), seed + e, 0.4f); });
            }
            var stack = P((seed % 2 == 0 ? 1 : -1) * h * 0.45f, rise * 0.4f, len * 0.7f); k.Block(Sf("brick", "#7E4636"), stack, V(0.7f, rise * 0.8f + 0.9f, 0.7f)); k.Box(PineSnow, stack + Vector3.up * (rise * 0.8f + 0.96f), V(0.84f, 0.16f, 0.84f), 0, 0.5f, true, true);
        }

        /// The same roof from far off.
        static void FarSnowRoof(Kit k, TowerStyle s, Rect r, float y, bool gable)
        {
            if (!gable) { k.Block(s.Plain, V(r.center.x, y, r.center.y), V(r.width + 0.1f, 1.4f, r.height + 0.1f)); k.Block(PineSnow, V(r.center.x, y + 1.4f, r.center.y), V(r.width + 0.5f, 0.35f, r.height + 0.5f)); return; }
            FarGable(k, s.Plain, PineSnow, r, y, r.width < r.height, 0.42f);
        }
        static void FarGable(Kit k, Material wall, Material roof, Rect r, float y, bool alongZ, float pitch)
        {
            float h = (alongZ ? r.width : r.height) / 2, len = alongZ ? r.height : r.width, rise = Mathf.Min(h, 7) * pitch * 2; var c = r.center; Vector3 P(float a, float up, float b) => alongZ ? V(c.x + a, y + up, r.yMin + b) : V(r.xMin + b, y + up, c.y - a); const float O = 0.4f; var z = Vector2.zero; float lift = 0.3f;
            k.Tri(wall, P(-h, 0, 0), P(0, rise, 0), P(h, 0, 0), z, Vector2.up, Vector2.right); k.Tri(wall, P(h, 0, len), P(0, rise, len), P(-h, 0, len), z, Vector2.up, Vector2.right);
            k.Quad(roof, P(-h - O, lift - 0.3f, -O), P(-h - O, lift - 0.3f, len + O), P(0, rise + lift, len + O), P(0, rise + lift, -O), z, Vector2.up, Vector2.one, Vector2.right); k.Quad(roof, P(0, rise + lift, -O), P(0, rise + lift, len + O), P(h + O, lift - 0.3f, len + O), P(h + O, lift - 0.3f, -O), z, Vector2.up, Vector2.one, Vector2.right);
        }

        // ---------- A block in town ----------

        static readonly int[] SteamPick = { 882, 883, 884, 885, 886, 887, 888, 862, 830 }, BreckPick = { 889, 890, 891, 892, 893, 894, 895, 896, 884, 886 };

        /// A plowed lot behind the shops: tracks, painted bays, heaps the plow left in the corners.
        void SnowLot(Kit k, SnowPile snow, Rect r)
        {
            k.Ground(Sf("asphalt", "#6A6C70"), r, 0.035f); Map.Add((r, MapLot, 2)); Parking.Add(r); var line = Pt("#F1EFE8", 0.2f); bool alongX = r.width >= r.height; float len = alongX ? r.width : r.height, deep = alongX ? r.height : r.width; int bays = Mathf.FloorToInt((len - 3) / 2.8f); float a0 = -bays * 1.4f; Vector3 P(float a, float b) => alongX ? V(r.center.x + a, 0, r.center.y + b) : V(r.center.x + b, 0, r.center.y - a); void Line(float a, float b0, float b1) { var p = P(a, b0); var q = P(a, b1); k.Ground(line, Rect.MinMaxRect(Mathf.Min(p.x, q.x) - 0.05f, Mathf.Min(p.z, q.z) - 0.05f, Mathf.Max(p.x, q.x) + 0.05f, Mathf.Max(p.z, q.z) + 0.05f), 0.042f); }
            foreach (int e in deep > 15 ? new[] { -1, 1 } : new[] { 1 }) for (int i = 0; i <= bays; i++) if (!Ramped(P(a0 + i * 2.8f, e * (deep / 2 - 2.8f)), 0.4f)) Line(a0 + i * 2.8f, e * deep / 2 - e * 5.2f, e * deep / 2 - e * 0.4f);
            int n = 0; foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) { var p = P(e * (len / 2 - 0.9f), f * (deep / 2 - 0.9f)); float h = 1.1f + (n++ * 7 + (int)Mathf.Abs(r.x)) % 5 * 0.2f; snow.Heap(p, 1.9f, h, 0.8f, n * 50); snow.Heap(p + V(e * 0.4f, 0, -f * 1.5f), 1.2f, h * 0.6f, 1, n * 30); Solids.Add(new Rect(p.x - 0.9f, p.z - 0.9f, 1.8f, 1.8f)); }
        }

        /// The sidewalks of the mountain towns: iron lamps with fir round them, the bank the plow left along the curb, benches, tubs, bulbs over the busy streets.
        IEnumerator MountainSidewalks(Kit k, SnowPile snow, CityFronts fronts, West.Cell c)
        {
            var r = c.R; int step = c.N; var things = new List<(Vector3 at, float yaw, int kind)>(); var gaps = new List<(Vector3 at, float turn)>(); for (int side = 0; side < 4; side++)
            {
                float walk = side == 0 ? c.X0 : side == 1 ? c.X1 : side == 2 ? c.Z0 : c.Z1; if (walk < 2) continue; bool alongZ = side < 2; float curb = side == 0 ? r.xMin - walk : side == 1 ? r.xMax + walk : side == 2 ? r.yMin - walk : r.yMax + walk; var over = alongZ ? V(side == 0 ? -1 : 1, 0, 0) : V(0, 0, side == 2 ? -1 : 1); float a = alongZ ? r.yMin : r.xMin, b = alongZ ? r.yMax : r.xMax; Vector3 P(float q, float inn) => (alongZ ? V(curb, 0.1f, q) : V(q, 0.1f, curb)) - over * inn;
                var open = new List<(float, float)>(); for (float q = a + 9; q < b - 6; q += 13) { if (Pace.Long) yield return null; step++; { var g = P(q, 0.8f); if (West.AtGas(g.x, g.z, 0.5f)) { open.Add((q - 6.6f, q + 6.6f)); continue; } } bool lamp = step % 2 == 0; if (lamp && q + 4.4f < b - 6) { gaps.Add((P(q + 2.8f, 0.8f), alongZ ? side == 0 ? 90 : 270 : side == 2 ? 0 : 180)); open.Add((q + 1.2f, q + 4.7f)); } if (lamp) { InPine(() => PineLamp(k, P(q, 0.75f), over, c.Busy ? step % 6 : -1)); } else { things.Add((P(q, 0.8f), alongZ ? side == 0 ? 90 : 270 : side == 2 ? 0 : 180, step / 2 % 5)); open.Add((q - 1.6f, q + 1.6f)); } open.Add((q + 4.6f, q + 7.4f)); }
                // Down the busy streets bulbs hang from lamp to lamp.
                if (c.Busy) for (float q = a + 9 + (c.N % 2 == 0 ? 0 : 13); q + 26 < b - 6; q += 26) if (!West.AtGas(P(q, 0.75f).x, P(q, 0.75f).z, 0.6f) && !West.AtGas(P(q + 26, 0.75f).x, P(q + 26, 0.75f).z, 0.6f) && !West.AtGas(P(q + 13, 0.75f).x, P(q + 13, 0.75f).z, 0.6f)) LampString(k, P(q, 0.75f) + Vector3.up * 3.9f, P(q + 26, 0.75f) + Vector3.up * 3.9f, 0.7f, step + (int)q);
                if (Pace.Long) yield return null; Bank(snow, a + 2, b - 2, 0, open, q => P(q, 0.1f), -over, c.Busy ? 0.42f : 0.6f, 0.75f, c.N * 4 + side);
            }
            fronts.Details.Add(d => { foreach (var (at, yaw, kind) in things) StreetThing(d, at, yaw, kind); }); CurbLife(fronts, gaps, SnowCurb, c.N, c.Busy);
        }

        /// A gap between two shops: a snowy garden with a fir in it, lit.
        void SnowGap(Kit k, SnowPile snow, CityFronts fronts, Rect q, int n)
        {
            var c = V(q.center.x, 0, q.center.y); if (Ramped(c)) return; Fir(k, k, c, 6.5f + n % 3, 2.1f, n, 10, 0.7f); Solids.Add(new Rect(c.x - 0.4f, c.z - 0.4f, 0.8f, 0.8f)); for (int i = 0; i < 7; i++) { float a = i * 0.9f + n; snow.Heap(c + V(Mathf.Cos(a) * q.width * 0.36f, 0, Mathf.Sin(a) * q.height * 0.36f), 1.3f, 0.3f + i % 3 * 0.1f, 0.8f, i * 40); }
            fronts.Details.Add(d => { for (int i = 0; i < 44; i++) { float t = i / 44f, a = i * 2.4f; d.Dome(PineWarm, c + V(Mathf.Cos(a) * 1.95f * (1 - t), 0.9f + t * 5.4f, Mathf.Sin(a) * 1.95f * (1 - t)), 0.04f, 0.045f, 5, 2); } if (n % 2 == 0) SnowMan(d, c + V(q.width * 0.28f, 0.05f, q.height * 0.24f), n * 50, n); });
        }

        // ---------- Homes ----------

        static readonly string[] MtHomeWall = { "#8C5E3C", "#6F8F86", "#B5503C", "#D9C9A4", "#4F6472", "#7A5236" }, MtHomeRoof = { "#4A4E54", "#8B2E2A", "#2F4F3E", "#5A3A2A" };
        IEnumerator MountainHouseSteps(West.Home h)
        {
            int n = h.N; porchWay = WestEstate.ForSale(h.At) != null; try { InPine(() => { if (n % 7 == 3) AFrame(V(0, 0, -3.4f), 0, MtHomeWall[n % 6]); else Cabin(V(0, 0, -2.8f), 0, 12.4f + n % 3 * 1.3f, 8.6f + n % 2, 3.6f, MtHomeWall[n % 6], MtHomeRoof[n % 4], null, null); }); } finally { porchWay = false; } yield return null; var up = PinesUp(); while (up.MoveNext()) yield return null;
        }
        /// Round a mountain home: firs, a plowed drive with a car's worth of room, drifts, a stack of skis.
        IEnumerator MountainYardSteps(West.Home h)
        {
            int n = h.N; var k = new Kit { Chart = true }; var snow = new SnowPile(); int e = n % 2 == 0 ? -1 : 1; float front = h.Gap; void Tree(float x, float z, float tall) { Fir(k, k, V(x, 0, z), tall, tall * 0.26f, n * 3 + (int)x, 9, 0.7f, true); Solids.Add(new Rect(x - 0.35f, z - 0.35f, 0.7f, 0.7f)); }
            k.Ground(Sf("asphalt", "#74767A"), Rect.MinMaxRect(e > 0 ? 7.9f : -10.9f, -4, e > 0 ? 10.9f : -7.9f, front), 0.03f); Tree(-e * 9.6f, 0.5f, 7 + n % 4); Tree(-e * 9.2f, -14, 10 + n % 3); Tree(e * 8.6f, -17, 9 + n % 4); yield return null;
            foreach (int f in new[] { -1, 1 }) for (float z = -3; z < front - 1; z += 1.7f) snow.Heap(V(e * 9.4f + f * 1.9f, 0, z), 1, 0.4f + ((int)(z * 7) & 3) * 0.1f, 0.9f); for (int i = 0; i < 6; i++) snow.Heap(V(-10 + i * 4, 0, -13.5f - i % 2 * 3), 2, 0.5f, 0.7f, i * 33);
            yield return null; var lit = new Kit(); HomeWinter(k, lit, snow, h); yield return null; lit.Build(root, "Bulbs", false, true);
            snow.Build(root, PineSnow, "Drifts"); yield return null; var up = Steps(k, root, "Yard"); while (up.MoveNext()) yield return null;
        }
        /// What a mountain home looks like from far off, in its own colors.
        static void FarCabin(Kit k, West.Home h)
        {
            var turn = Quaternion.Euler(0, h.Turn, 0); var c = h.At + turn * V(0, 0, -7.2f); bool side = Mathf.Abs(Mathf.Sin(h.Turn * Mathf.Deg2Rad)) > 0.5f; float w = side ? 8.8f : 12.8f, d = side ? 12.8f : 8.8f; var wall = Pt(MtHomeWall[h.N % 6], 0.15f); k.Block(wall, V(c.x, -0.2f, c.z), V(w, 3.6f, d), 0, 0.5f, false); FarGable(k, wall, PineSnow, new Rect(c.x - w / 2, c.z - d / 2, w, d), 3.4f, side, 0.42f);
        }

        // ---------- Woods ----------

        static readonly Material FirFarA = Pt("#2F5239", 0.05f), FirFarB = Pt("#3A5E45", 0.05f), FirFarSnow = Pt("#E9EFF5", 0.08f), AspenBark = Pt("#DCD8CC", 0.15f), AspenMark = Pt("#3E3A34", 0.1f);
        /// Three ragged skirts with snow on their shoulders.
        static void FarPine(Kit k, Vector3 at, float h, int seed)
        {
            var m = seed % 3 == 0 ? FirFarB : FirFarA; float w = h * 0.23f; at.y -= 0.3f; for (int t = 0; t < 2; t++) { float y0 = h * (0.1f + t * 0.36f), y1 = h * (0.66f + t * 0.34f), r = w * (1 - t * 0.38f); for (int i = 0; i < 5; i++) { float a = seed + t + i * 1.2566f, b = a + 1.2566f; Vector3 p = at + V(Mathf.Cos(a) * r, y0, Mathf.Sin(a) * r), q = at + V(Mathf.Cos(b) * r, y0, Mathf.Sin(b) * r), tip = at + Vector3.up * y1; k.Tri(m, q, tip, p, Vector2.zero, Vector2.up, Vector2.right); if ((i + seed) % 2 == 0) { var up = Vector3.up * 0.1f + (p + q - at * 2) * 0.012f; k.Tri(FirFarSnow, Vector3.Lerp(q, tip, 0.35f) + up, tip + up, Vector3.Lerp(p, tip, 0.35f) + up, Vector2.zero, Vector2.up, Vector2.right); } } }
        }
        static void FarAspen(Kit k, Vector3 at, float h) => k.Tube(AspenBark, at - Vector3.up * 0.3f, at + Vector3.up * h, 0.13f, 4, false, 0.03f);
        /// A bare aspen: a white trunk with black eyes, branches that reach up.
        static void Aspen(Kit k, Vector3 at, float h, int seed)
        {
            var rng = new System.Random(seed); float R() => (float)rng.NextDouble(); var lean = V(R() - 0.5f, 0, R() - 0.5f) * h * 0.06f; var top = at + Vector3.up * h + lean; k.Tube(AspenBark, at - Vector3.up * 0.3f, Vector3.Lerp(at, top, 0.55f), 0.15f, 8, false, 0.1f); k.Tube(AspenBark, Vector3.Lerp(at, top, 0.55f), top, 0.1f, 6, false, 0.015f);
            for (int i = 0; i < 9; i++) { float t = 0.1f + R() * 0.45f, a = R() * 6.28f; var p = Vector3.Lerp(at, top, t); k.Box(AspenMark, p + V(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.125f, V(0.05f, 0.05f + R() * 0.05f, 0.12f), Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0), Vector2.one, true, true); }
            for (int i = 0; i < 11; i++) { float t = 0.42f + i * 0.05f, a = i * 2.4f + seed, l = h * 0.24f * (1.15f - t); var p = Vector3.Lerp(at, top, t); var o = V(Mathf.Cos(a), 1.1f, Mathf.Sin(a)).normalized; var q = p + o * l; k.Tube(AspenBark, p, q, 0.035f, 4, false, 0.012f); foreach (int e in new[] { -1, 1 }) k.Tube(AspenMark, Vector3.Lerp(p, q, 0.5f), Vector3.Lerp(p, q, 0.5f) + (o + V(-o.z, 0.2f, o.x) * e * 0.7f).normalized * l * 0.55f, 0.013f, 3, false, 0.004f); }
        }

        /// A square of valley: its firs and aspens with drifts at their feet, a few boulders.
        IEnumerator AlpineSteps(West.Cell c)
        {
            var k = new Kit { Chart = true }; var snow = new SnowPile(); var rocks = new SnowPile(); var rng = new System.Random(c.N * 31 + 7); float R() => (float)rng.NextDouble(); int n = 0;
            foreach (var o in West.FirsOf(c)) { if (o.Seed % 2 == 1) Aspen(k, o.At, o.High, o.Seed); else { Fir(k, k, o.At - Vector3.up * 0.2f, o.High, o.High * 0.24f, o.Seed, 9, 0.75f, true); } if (n % 3 == 0) snow.Heap(o.At - Vector3.up * 0.15f, 1.5f, 0.4f, 1, n * 40, 10, 4); if (Pace.Long) yield return null; Solids.Add(new Rect(o.At.x - 0.35f, o.At.z - 0.35f, 0.7f, 0.7f)); n++; if (Pace.Long) yield return null; }
            for (int i = 0; i < 7; i++) { if (Pace.Long) yield return null; float x = c.R.xMin + 8 + R() * (c.R.width - 16), z = c.R.yMin + 8 + R() * (c.R.height - 16), s = 0.7f + R() * 1.3f; if (!West.MtOpen(x, z, 3)) continue; var at = V(x, West.East(x, z) - West.TownY - 0.2f, z); Crag(rocks, at, s, s * 0.9f, c.N + i, 10, 5); if (Pace.Long) yield return null; snow.Heap(at + V(0, s * 0.72f, 0), s * 0.6f, 0.2f, 1, 0, 9, 4); Solids.Add(new Rect(x - s * 0.7f, z - s * 0.7f, s * 1.4f, s * 1.4f)); }
            // Out in the open: grass and willow through the snow, long drifts, more stone; in some squares elk, hay put up in rolls, a rail fence.
            for (int i = 0; i < 90; i++) { if (Pace.Long) yield return null; float x = c.R.xMin + R() * c.R.width, z = c.R.yMin + R() * c.R.height, h = 0.36f + R() * 0.5f; if (Pace.Long) yield return null; int seed = rng.Next(900); if (West.MtOpen(x, z, 0.6f)) SnowBrush(k, V(x, West.East(x, z) - West.TownY, z), h, seed); }
            for (int i = 0; i < 9; i++) { if (Pace.Long) yield return null; float x = c.R.xMin + R() * c.R.width, z = c.R.yMin + R() * c.R.height, r = 2.4f + R() * 3.4f, turn = 60 + R() * 30; if (West.MtOpen(x, z, r)) snow.Heap(V(x, West.East(x, z) - West.TownY - 0.1f, z), r, 0.2f + R() * 0.24f, 0.4f, turn, 12, 4); }
            float mx = c.R.center.x, mz = c.R.center.y; if (Pace.Long) yield return null; int what = (c.N * 7 + 1) % 6; if (West.MtOpen(mx, mz, 22))
            {
                float Y(float x, float z) => West.East(x, z) - West.TownY; if (what == 1) for (int i = 0; i < 8; i++) { float x = mx + (R() - 0.5f) * 34, z = mz + (R() - 0.5f) * 34; Elk(k, V(x, Y(x, z), z), R() * 360, i, i % 3 != 0); Solids.Add(new Rect(x - 0.5f, z - 0.5f, 1, 1)); if (Pace.Long) yield return null; }
                else if (what == 3) for (int i = 0; i < 8; i++) { float x = mx - 15 + i % 4 * 9 + R() * 3, z = mz - 6 + i / 4 * 11 + R() * 3; if (Pace.Long) yield return null; SnowHay(k, snow, V(x, Y(x, z), z), R() * 180); Solids.Add(new Rect(x - 0.8f, z - 0.8f, 1.6f, 1.6f)); if (Pace.Long) yield return null; }
                else if (what == 5) for (int i = 0; i < 6; i++) { float x = mx - 20 + i * 7; Vector3 a = V(x, Y(x, mz), mz), b = V(x + 7, Y(x + 7, mz), mz); BuckRail(k, snow, a, b); Solids.Add(new Rect(x, mz - 0.4f, 7, 1)); if (Pace.Long) yield return null; }
            }
            yield return null; rocks.Build(root, PineRock, "Boulders"); yield return null; snow.Build(root, PineSnow, "Drifts"); yield return null; var up = Steps(k, root, "Woods"); while (up.MoveNext()) yield return null;
        }

        const float WoodSize = 480;
        // ---------- The roads over the mountains ----------

        /// Beside a road that climbs: the shoulder down to the land (as West.Ground has it), the bank the plow threw up, orange stakes, firs close enough to brush.
        IEnumerator MtBankSteps(West.Road r, float s0, float s1)
        {
            var k = new Kit { Chart = true }; var snow = new SnowPile(); float H = r.Half + r.Walk; var stake = Pt("#F28C28", 0.4f); var glint = Shapes.Glow(Shapes.Hex("#FFE2A8")); float[] us = { 0, 1.2f, 3, 5.5f, West.MtBank, West.MtBank + 5 };
            Vector3 P(float s, float lat, out Vector3 right) { var p = r.At(Mathf.Clamp(s, 0, r.Len - 0.01f), out _); var d = r.Dir(s - 2) + r.Dir(s + 2); d.y = 0; d.Normalize(); right = V(d.z, 0, -d.x); return p + right * lat; } Vector3 Lie(float s, int e, float u) { var road = P(s, 0, out _); var q = P(s, e * (H + u), out _); float land = West.East(q.x, q.z); q.y = u > West.MtBank ? land - 0.9f : Mathf.Lerp(road.y - 0.12f, land, u / West.MtBank) + 0.01f; return q; }
            bool Clear(Vector3 q, float pad) { var o = West.RoadAt(q.x, q.z, pad); return o == null || o == r; }
            foreach (int e in new[] { -1, 1 })
            {
                for (float s = s0; s < s1 - 0.05f; s += 4) { if (Pace.Long) yield return null; float t = Mathf.Min(s + 4, s1); for (int i = 0; i + 1 < us.Length; i++) { Vector3 a = Lie(s, e, us[i]), b = Lie(t, e, us[i]), c = Lie(t, e, us[i + 1]), d = Lie(s, e, us[i + 1]); if (!Clear((a + c) / 2, 3.2f)) continue; Vector2 U(Vector3 v) => new Vector2(v.x, v.z) / 2; var lie = MtLand((a + c) / 2, Vector3.up) == null ? TxGrass : PineSnow; if (e > 0) k.Quad(lie, a, b, c, d, U(a), U(b), U(c), U(d)); else k.Quad(lie, d, c, b, a, U(d), U(c), U(b), U(a)); } }
                yield return null; int side = e; var open = new List<(float, float)>(); for (float s = s0; s < s1; s += 2) { if (!Clear(P(s, e * (H + 1), out _), 3) || MtLand(P(s, e * (H + 1), out _), Vector3.up) == null) open.Add((s - 2, s + 3)); if (Pace.Long) yield return null; }
                // The bank bends with the road, so it's laid in short runs, each straight across its own bit.
                for (float s = s0; s < s1 - 2; s += 20) { if (Pace.Long) yield return null; float a = s, b = Mathf.Min(s + 20.6f, s1); P((a + b) / 2, 0, out var right); Bank(snow, a, b, 0, open, u => Lie(u, side, 0.5f), right * e, 0.75f, 1.5f, (int)s + e); }
                for (float s = Mathf.Ceil(s0 / 24) * 24 + 6; s < s1; s += 24) { if (Pace.Long) yield return null; var q = Lie(s, e, 1.6f); if (!Clear(q, 3)) continue; k.Tube(stake, q - Vector3.up * 0.2f, q + Vector3.up * 2.3f, 0.028f, 6); k.Cyl(glint, q + Vector3.up * 2, 0.034f, 0.16f, 6); }
                { int b = 0; for (float s = s0 + 1; s < s1; s += 2.3f) { b++; var q = Lie(s, e, 3.4f + b * 7 % 9 * 1.2f); if (!Clear(q, 3)) continue; if (MtLand(q, Vector3.up) == null) RangeTuft(k, q, 0.4f + b % 4 * 0.1f, b + (int)s0); else SnowBrush(k, q, 0.34f + b % 5 * 0.09f, b + (int)s0); if (Pace.Long) yield return null; } }
                yield return null;
                var rng = new System.Random((int)s0 * 3 + e + 9); for (float s = s0 + 3; s < s1; s += 6.5f) { if (Pace.Long) yield return null; float u = 11 + (float)rng.NextDouble() * 26; var q = P(s, e * (H + u), out _); if (West.InValley(q.x, q.z, 2) || !Clear(q, 9) || West.RoadAt(q.x, q.z, 8) != null || West.AtStop(q.x, q.z, 1) || MtLand(q, Vector3.up) == null) continue; float h = 8 + (float)rng.NextDouble() * 9; q.y = West.East(q.x, q.z) - 0.3f; Fir(k, k, q, h, h * 0.24f, rng.Next(900), 7, 0.75f, true); if (((int)s & 3) == 0) yield return null; }
            }
            yield return null; snow.Build(root, PineSnow, "Plowed bank"); yield return null; var up = Steps(k, root, "Pass"); while (up.MoveNext()) yield return null;
        }

        // ---------- Rivers ----------

        void MtWaterOn(Kit k)
        {
            k.Ground(MtRiver, Rect.MinMaxRect(West.YampaX - 20, 5080, West.YampaX + 20, 6940), West.MtWater, 0.1f); k.Ground(MtRiver, Rect.MinMaxRect(-4960, West.BlueZ - 20, -3215, West.BlueZ + 20), West.MtWater, 0.1f);
        }
        /// A hundred metres of river: shelves of ice along both banks, round snowy stones, willows red with cold.
        IEnumerator MtRiverSteps(bool yampa, float a, float b, int seed)
        {
            var k = new Kit { Chart = true }; var snow = new SnowPile(); var rocks = new SnowPile(); var rng = new System.Random(seed * 13 + 1); float R() => (float)rng.NextDouble(); float W0 = West.MtWater - West.TownY; Vector3 P(float s, float lat) => yampa ? V(West.YampaX + lat, 0, s) : V(s, 0, West.BlueZ - lat);
            foreach (int e in new[] { -1, 1 })
            {
                // Ice out from the bank with a wandering edge.
                for (float s = a; s < b - 0.1f; s += 4) { float I(float q) => 11.5f + 4 * Mathf.PerlinNoise(q * 0.06f, e * 9 + 20); float t = Mathf.Min(s + 4, b); Vector3 p0 = P(s, e * I(s)), p1 = P(t, e * I(t)), q1 = P(t, e * 19.6f), q0 = P(s, e * 19.6f); p0.y = p1.y = q0.y = q1.y = W0 + 0.07f; Sheet(k, MtIce, p0, p1, q1, q0); }
                yield return null; for (int i = 0; i < 9; i++) { float s = a + R() * (b - a), lat = e * (3 + R() * 11), r = 0.5f + R() * 0.9f; var p = P(s, lat) + Vector3.up * (W0 - 0.35f); Crag(rocks, p, r, r * 1.1f, seed + i, 9, 5); snow.Heap(p + Vector3.up * r * 0.9f, r * 0.62f, 0.24f, 1, 0, 9, 4); }
                var red = Pt("#8C4A34", 0.1f); var gold = Pt("#B98A4A", 0.1f); for (int i = 0; i < 5; i++) { float s = a + R() * (b - a), lat = e * (21.5f + R() * 6); var p = P(s, lat); if (West.RoadAt(p.x, p.z, 3) != null) continue; p.y = West.Ground(p.x, p.z) - West.TownY - 0.1f; for (int j = 0; j < 15; j++) { float t = j * 2.4f; k.Tube(j % 3 == 0 ? gold : red, p, p + V(Mathf.Cos(t) * (0.3f + j % 4 * 0.16f), 1.2f + j % 5 * 0.22f, Mathf.Sin(t) * (0.3f + j % 4 * 0.16f)), 0.014f, 3, false, 0.004f); } snow.Heap(p, 0.9f, 0.28f); }
                yield return null;
            }
            rocks.Build(root, PineRock, "Stones"); snow.Build(root, PineSnow, "River snow"); yield return null; var up = Steps(k, root, "River", false); while (up.MoveNext()) yield return null;
        }

        /// A bridge over a river: a concrete deck on stone piers, timber rails with snow on them.
        IEnumerator MtBridgeSteps(float at, float half, bool alongX, float a, float b)
        {
            var k = new Kit { Chart = true }; var snow = new SnowPile(); var conc = Sf("concrete", "#BDB8AE"); var wood = Surf.Get("timber", "#6B4830", 0.8f); float mid = (a + b) / 2, len = b - a, yaw = alongX ? 90 : 0; Vector3 P(float across, float y, float s) => alongX ? V(s, y, at + across) : V(at + across, y, s); int n = Mathf.RoundToInt(len / 3.8f);
            k.Box(conc, P(0, -0.5f, mid), V(half * 2, 0.9f, len), yaw, 0.5f, true, true); foreach (float s in new[] { a + len * 0.27f, b - len * 0.27f }) k.Box(PineRubble, P(0, -2.6f, s), V(half * 1.8f, 3.6f, 1.7f), yaw, 0.5f, true, true);
            foreach (int e in new[] { -1, 1 })
            {
                foreach (float s in new[] { a, b }) { k.Box(PineRubble, P(e * half, 0.55f, s), V(0.95f, 1.9f, 0.95f), yaw, 0.5f, true, true); snow.Heap(P(e * half, 1.46f, s), 0.62f, 0.3f); } for (int i = 0; i <= n; i++) k.Box(wood, P(e * half, 0.55f, Mathf.Lerp(a, b, i / (float)n)), V(0.2f, 1.3f, 0.2f), yaw, 0.5f, true, true); foreach (float y in new[] { 0.45f, 0.8f, 1.15f }) k.Box(wood, P(e * half, y, mid), V(0.12f, 0.18f, len), yaw, 0.5f, true, true);
                k.Box(PineSnow, P(e * half, 1.29f, mid), V(0.2f, 0.1f, len - 1), yaw, 0.5f, true, true); foreach (float s in new[] { a + 1, b - 1 }) InPine(() => PineLamp(k, P(e * (half + 0.55f), 0, s), alongX ? V(0, 0, -e) : V(-e, 0, 0), 1));
            }
            snow.Build(root, PineSnow, "Bridge snow"); var up = Steps(k, root, "Bridge"); while (up.MoveNext()) yield return null;
        }
    }
}
