using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Overpasses: stretches of the I-5 (south side) and Loop 1 (north side) lift up on
    /// concrete decks and fly over the city avenues, which pass underneath. Each deck has
    /// ramps at both ends, rails along the edges, a center barrier and pier columns. Cars
    /// (yours and traffic) drive up and over; avenue traffic keeps going straight under.
    public partial class Town
    {
        public const float DeckH = 6.2f;       // road surface height on top of an overpass
        public const float RampLen = 48f;      // ramp length at each end
        const float FillBelow = 3.6f;          // lower than this, the deck is a solid ramp (no headroom)

        /// A raised stretch of road: flat top from A to B along the road, ramps of length L each
        /// side, height H. Hill = a solid grassy hump (for air), otherwise a bridge on piers.
        public class Span { public Road R; public float A, B, H = DeckH, L = RampLen, E = 0.2f; public bool Hill; }
        public readonly List<Span> Spans = new List<Span>();
        /// Crossings the highway flies over (no exit there: both roads go straight).
        public readonly HashSet<int> Overpass = new HashSet<int>();
        readonly List<Vector2> piers = new List<Vector2>();

        static readonly Material DeckSide = Shapes.Mat(Shapes.Hex("#C9C4BA"), 0.18f);
        static readonly Material DeckUnder = Shapes.Mat(Shapes.Hex("#8E8A82"), 0.1f);

        /// Picks the overpasses. Called after the road graph is built and before roads are drawn.
        void PlanOverpasses()
        {
            foreach (var r in Roads)
            {
                if (!r.Highway || !r.Horizontal) continue;
                float[] over;
                if (r.Wide && Mathf.Abs(r.At - RingS) < 0.1f) over = new[] { 410f, 470f, 530f, 590f };          // I-5 south: one long viaduct
                else if (!r.Wide && Mathf.Abs(r.At - LoopN) < 0.1f) over = new[] { 410f, 470f, 590f };          // Loop 1 north: two
                else continue;
                Span cur = null; float last = -999;
                foreach (var x in over)
                {
                    var n = Nodes.Find(o => o.H == r && Mathf.Abs(o.P.x - x) < 0.2f);
                    if (n == null || n.V.Highway) continue;
                    // Only where the crossing road carries on both sides (it has to pass under).
                    if (!(n.P.z > n.V.From + 0.1f && n.P.z < n.V.To - 0.1f)) continue;
                    Overpass.Add(n.Index);
                    float half = n.V.Width / 2 + 2.5f;
                    if (cur != null && x - last < 70) cur.B = x + half;
                    else { cur = new Span { R = r, A = x - half, B = x + half }; Spans.Add(cur); }
                    last = x;
                }
            }
            PlanHills();
        }

        /// A hill on road r centred at c (top flat for 'top' metres), height h, ramps len each side.
        /// Shrinks the ramps (or skips the hill) so its feet stay clear of every crossing.
        void Hill(Road r, float c, float h, float len, float top = 0, float ease = 0.12f)
        {
            if (r == null) return;
            float a = c - top / 2, b = c + top / 2;
            float lo = r.From + 2, hi = r.To - 2;
            foreach (var n in Nodes)
            {
                if ((r.Horizontal ? n.H : n.V) != r) continue;
                float at = r.Horizontal ? n.P.x : n.P.z;
                float clear = (r.Horizontal ? n.V : n.H).Width / 2 + 4;
                if (at <= c) lo = Mathf.Max(lo, at + clear); else hi = Mathf.Min(hi, at - clear);
            }
            foreach (var o in Spans)
                if (o.R == r) { if (o.B < c) lo = Mathf.Max(lo, o.B + o.L + 2); else if (o.A > c) hi = Mathf.Min(hi, o.A - o.L - 2); }
            len = Mathf.Min(len, a - lo, hi - b);
            if (len < 9 || a < lo || b > hi) return;
            Spans.Add(new Span { R = r, A = a, B = b, H = h, L = len, E = ease, Hill = true });
        }

        public bool HasSpans(Road r) { foreach (var sp in Spans) if (sp.R == r) return true; return false; }

        /// Hills, humps and rollers on the outer highways, the I-5 ring and Route 9: crest one
        /// fast and the car flies.
        void PlanHills()
        {
            Road H(float at) => Roads.Find(o => o.Horizontal && o.Highway && Mathf.Abs(o.At - at) < 0.1f);
            Road Vt(float at) => Roads.Find(o => !o.Horizontal && o.Highway && Mathf.Abs(o.At - at) < 0.1f);
            // Loop 1 south: two big hills, a hump, and rollers between the avenues.
            var s = H(LoopS);
            Hill(s, -63, 7, 50, 40); Hill(s, 105, 4, 30, 10); Hill(s, 261, 6, 45, 20);
            foreach (var c in new[] { 380f, 440f, 500f, 560f, 620f, 680f }) Hill(s, c, 2.2f, 18);
            // Loop 1 north: hills on the west half (the east half has the overpasses).
            var n = H(LoopN);
            Hill(n, -105, 5, 35, 10); Hill(n, 66, 7, 50, 40); Hill(n, 210, 4, 22, 6); Hill(n, 310, 3, 22, 4);
            // Loop 1 west: a long climb and a big drop.
            var w = Vt(LoopW);
            Hill(w, -293, 6.5f, 45, 30); Hill(w, -67, 8, 55, 60);
            // Loop 1 east: whoops between every exit.
            var e = Vt(LoopE);
            foreach (var (c, h, l) in new[] { (27f, 2.6f, 22f), (-36f, 1.8f, 15f), (-86f, 2f, 16f), (-136f, 1.8f, 14f), (-183f, 1.8f, 14f), (-232f, 2f, 17f), (-295f, 2.6f, 22f), (-356f, 2f, 16f) })
                Hill(e, c, h, l);
            // The I-5: rollers along the north side and both sides, and a jump on each connector.
            var i5n = H(RingN);
            foreach (var c in new[] { 310f, 380f, 440f, 500f, 560f, 620f }) Hill(i5n, c, 2.4f, c == 310 ? 24 : 18);
            foreach (var x in new[] { RingW, RingE })
            {
                var r = Vt(x);
                Hill(r, 106, 3.5f, 20);
                foreach (var (c, l) in new[] { (190f, 18f), (255f, 22f), (325f, 22f), (390f, 18f) }) Hill(r, c, 2.4f, l);
            }
            // Route 9, down the middle: a big hill in the south and a jump near Maple Lane.
            var r9 = Roads.Find(o => o.Name == "Route 9");
            Hill(r9, -305, 6, 45, 20); Hill(r9, 36, 3, 18);
        }

        public bool IsOverpass(Node n) => Overpass.Contains(n.Index);

        /// 0..1 up a ramp: eased at both ends, straight in the middle.
        static float Ease(float t, float e = 0.2f)
        {
            t = Mathf.Clamp01(t);
            float v = 1 / (1 - e);
            if (t < e) return v * t * t / (2 * e);
            if (t > 1 - e) return 1 - v * (1 - t) * (1 - t) / (2 * e);
            return v * (t - e / 2);
        }

        /// The road surface height of highway r at distance s along it (0 where it's on the ground).
        public float DeckOn(Road r, float s)
        {
            float h = 0;
            foreach (var sp in Spans)
            {
                if (sp.R != r) continue;
                float d = s < sp.A ? sp.A - s : s > sp.B ? s - sp.B : 0;
                if (d < sp.L) h = Mathf.Max(h, sp.H * Ease(1 - d / sp.L, sp.E));
            }
            return h;
        }

        /// Deck height right above (x, z), whatever is there; 0 if not over a deck.
        public float RawDeck(float x, float z, float pad = 0.05f)
        {
            float h = 0;
            foreach (var sp in Spans)
            {
                var r = sp.R;
                float lat = r.Horizontal ? z - r.At : x - r.At, s = r.Horizontal ? x : z;
                if (Mathf.Abs(lat) > r.Width / 2 + pad) continue;
                if (s < sp.A - sp.L || s > sp.B + sp.L) continue;
                h = Mathf.Max(h, DeckOn(r, s));
            }
            return h;
        }

        /// The deck you'd be standing on at (x, z) coming from height fromY (or 0 if you're under it).
        public float DeckY(float x, float z, float fromY)
        {
            float h = RawDeck(x, z);
            return h > 0 && h <= fromY + 1.3f ? h : 0;
        }

        /// Ground height for cars: dunes and overpass decks.
        public static float GroundY(float x, float z, float fromY)
        {
            float g = Dunes.H(x, z);
            if (I != null && I.Spans.Count > 0) g = Mathf.Max(g, I.DeckY(x, z, fromY));
            return g;
        }

        bool OnDeck(Vector3 p, out Span on)
        {
            on = null;
            foreach (var sp in Spans)
            {
                var r = sp.R;
                float lat = r.Horizontal ? p.z - r.At : p.x - r.At, s = r.Horizontal ? p.x : p.z;
                if (Mathf.Abs(lat) > r.Width / 2 + 0.05f || s < sp.A - sp.L || s > sp.B + sp.L) continue;
                float h = DeckOn(r, s);
                if (h > 0.05f && p.y >= h - 0.6f) { on = sp; return true; }
            }
            return false;
        }

        /// For the car you drive: rails along the deck edges, the center barrier on top, the
        /// solid sides of the ramps and the pier columns underneath all stop you.
        public bool DeckWall(Vector3 from, Vector3 to)
        {
            if (Spans.Count == 0) return false;
            if (OnDeck(from, out var sp))
            {
                var r = sp.R;
                float lf = r.Horizontal ? from.z - r.At : from.x - r.At;
                float lt = r.Horizontal ? to.z - r.At : to.x - r.At;
                if (Mathf.Abs(lt) > r.Width / 2 - 0.5f && Mathf.Abs(lt) >= Mathf.Abs(lf) - 0.01f) return true;   // the rail
                if (Mathf.Abs(lf) >= 0.6f && (Mathf.Abs(lt) < 0.6f || Mathf.Sign(lt) != Mathf.Sign(lf))) return true;   // the center barrier
                return false;
            }
            foreach (var o in Spans)
            {
                var r = o.R;
                float lat = r.Horizontal ? to.z - r.At : to.x - r.At, s = r.Horizontal ? to.x : to.z;
                if (s < o.A - o.L || s > o.B + o.L) continue;
                float hh = DeckOn(r, s);
                if (hh <= 0 || Mathf.Abs(lat) > r.Width / 2 + (o.Hill ? hh * 0.9f : 0.05f)) continue;
                if (o.Hill ? hh > from.y + 0.6f : hh > from.y + 0.6f && hh < from.y + FillBelow) return true;   // a hillside / the solid end of a ramp
            }
            if (from.y < 2)
                foreach (var p in piers) if ((new Vector2(to.x, to.z) - p).sqrMagnitude < 1.0f) return true;
            return false;
        }

        /// The parts of [s0, s1] along road r that are on the ground (no overpass).
        List<(float a, float b)> FlatParts(Road r, float s0, float s1)
        {
            var parts = new List<(float, float)> { (s0, s1) };
            foreach (var sp in Spans)
            {
                if (sp.R != r) continue;
                float e0 = sp.A - sp.L, e1 = sp.B + sp.L;
                var next = new List<(float, float)>();
                foreach (var (a, b) in parts)
                {
                    if (b <= e0 || a >= e1) { next.Add((a, b)); continue; }
                    if (a < e0) next.Add((a, e0));
                    if (b > e1) next.Add((e1, b));
                }
                parts = next;
            }
            return parts;
        }

        bool Elevated(Road r, float s)
        {
            foreach (var sp in Spans) if (sp.R == r && s > sp.A - sp.L && s < sp.B + sp.L) return true;
            return false;
        }

        // ---------- Building the decks ----------

        /// Draws the ground under a highway that has overpasses: asphalt where it's on the ground,
        /// plain concrete under the decks.
        void DrawHighwayGround(Road r)
        {
            foreach (var (a, b) in FlatParts(r, r.From - r.Width / 2, r.To + r.Width / 2))
                Look.Ground(root, r.Horizontal ? new Rect(a, r.At - r.Width / 2, b - a, r.Width) : new Rect(r.At - r.Width / 2, a, r.Width, b - a), r.Horizontal ? 0.010f : 0.012f, Look.Asphalt(), r.Name);
            foreach (var sp in Spans)
            {
                if (sp.R != r || sp.Hill) continue;
                float a = sp.A - sp.L, b = sp.B + sp.L;
                Look.Ground(root, r.Horizontal ? new Rect(a, r.At - r.Width / 2 - 1, b - a, r.Width + 2) : new Rect(r.At - r.Width / 2 - 1, a, r.Width + 2, b - a), 0.006f, Look.Concrete(0.4f), "Under the overpass");
            }
        }

        void Overpasses()
        {
            foreach (var sp in Spans)
            {
                var r = sp.R;
                float e0 = sp.A - sp.L, e1 = sp.B + sp.L, w = r.Width / 2;
                var g = new GameObject((sp.Hill ? "Hill " : "Overpass ") + r.Name).transform;
                g.SetParent(root, false);
                System.Func<float, float> h = s => DeckOn(r, s);
                if (sp.Hill) { HillLook(g, sp, h); continue; }
                // Road surface, the deck body (solid low down, a slab with headroom higher up),
                // rails both sides and the center barrier.
                Extrude(g, r, e0, e1, -w, w, s => h(s) + 0.03f, s => h(s) + 0.03f, Look.Asphalt(), "Deck road", true);
                Extrude(g, r, e0, e1, -w - 0.05f, w + 0.05f, s => h(s) + 0.01f, s => h(s) < FillBelow ? -0.02f : h(s) - 1.1f, DeckSide, "Deck");
                Extrude(g, r, e0, e1, w - 0.45f, w + 0.15f, s => h(s) + 1.0f, s => h(s), DeckSide, "Rail");
                Extrude(g, r, e0, e1, -w - 0.15f, -w + 0.45f, s => h(s) + 1.0f, s => h(s), DeckSide, "Rail");
                Extrude(g, r, e0, e1, -0.35f, 0.35f, s => h(s) + 0.85f, s => h(s), Jersey, "Center barrier");
                // A thin dark band along the rail tops (reads crisp from a distance).
                Extrude(g, r, e0, e1, w - 0.45f, w + 0.15f, s => h(s) + 1.06f, s => h(s) + 1.0f, Pole, "Rail cap");
                Extrude(g, r, e0, e1, -w - 0.15f, -w + 0.45f, s => h(s) + 1.06f, s => h(s) + 1.0f, Pole, "Rail cap");

                // Pier bents: columns and a cap beam, every 15 m where there's headroom, and a pair
                // hugging both sides of each avenue that passes underneath.
                var crossings = Nodes.FindAll(n => n.H == r && IsOverpass(n));
                var at = new List<float>();
                foreach (var n in crossings) { float c = n.V.Width / 2 + Sidewalk + 1.6f; at.Add(n.P.x - c); at.Add(n.P.x + c); }
                for (float s = e0; s < e1; s += 15f)
                {
                    if (h(s) < FillBelow + 0.4f) continue;
                    if (crossings.Exists(n => Mathf.Abs(s - n.P.x) < n.V.Width / 2 + Sidewalk + 5f)) continue;
                    if (at.Exists(o => Mathf.Abs(o - s) < 6)) continue;
                    at.Add(s);
                }
                float[] cols = r.Wide ? new[] { -w * 0.62f, 0, w * 0.62f } : new[] { -w * 0.5f, w * 0.5f };
                foreach (var s in at)
                {
                    float top = h(s) - 1.1f;
                    if (top < 1.5f) continue;
                    foreach (var l in cols)
                    {
                        var p = P(r, s, l, 0);
                        Shapes.Cylinder(g, p + V(0, top / 2, 0), V(0.75f, top / 2, 0.75f), DeckSide, "Column");
                        piers.Add(new Vector2(p.x, p.z));
                    }
                    Shapes.Box(g, P(r, s, 0, top - 0.45f), Size(r, 1.6f, w * 2 - 1.2f, 0.9f), DeckUnder, "Cap beam");
                }
                // Tall lights on the barrier and a sign on each end.
                for (float s = sp.A + 12; s < sp.B - 6; s += 40) OverpassLight(g, r, s);
                Map.Add((r.Horizontal ? new Rect(e0, r.At - w, e1 - e0, w * 2) : new Rect(r.At - w, e0, w * 2, e1 - e0), Shapes.Hex("#D9DEE8"), 2));
            }
        }

        static readonly Material Rail = Shapes.Mat(Shapes.Hex("#AEB4BE"), 0.7f);

        /// A grassy hump with the road over the top, a steel guardrail each side and the center barrier.
        void HillLook(Transform g, Span sp, System.Func<float, float> h)
        {
            var r = sp.R;
            float e0 = sp.A - sp.L, e1 = sp.B + sp.L, w = r.Width / 2;
            Extrude(g, r, e0, e1, -w, w, s => h(s) + 0.03f, s => h(s) + 0.03f, Look.Asphalt(), "Hill road", true);
            Extrude(g, r, e0, e1, -w - 0.05f, w + 0.05f, s => h(s) + 0.01f, s => -0.02f, Look.Lawn(0.35f), "Hill", false, s => h(s) * 0.9f);
            Extrude(g, r, e0, e1, w - 0.3f, w - 0.1f, s => h(s) + 0.8f, s => h(s) + 0.45f, Rail, "Guardrail");
            Extrude(g, r, e0, e1, -w + 0.1f, -w + 0.3f, s => h(s) + 0.8f, s => h(s) + 0.45f, Rail, "Guardrail");
            if (r.Highway || r.Width >= 12) Extrude(g, r, e0, e1, -0.3f, 0.3f, s => h(s) + 0.8f, s => h(s), Jersey, "Center barrier");
            for (float s = e0 + 2; s < e1 - 1; s += 4)
                foreach (int side in new[] { -1, 1 })
                    Shapes.Box(g, P(r, s, side * (w - 0.2f), h(s) + 0.3f), V(0.14f, 0.6f, 0.14f), Pole, "Rail post");
            // Edge lines that ride the hump.
            var lines = new List<Rect>();
            foreach (int side in new[] { -1, 1 }) lines.Add(Strip(r, e0, e1, side * (w - 0.6f), 0.18f));
            Stripes(lines, 0.024f, White, "Hill lines");
        }

        void OverpassLight(Transform g, Road r, float s)
        {
            var at = P(r, s, 0, DeckOn(r, s) + 0.85f);
            Shapes.Cylinder(g, at + V(0, 4.2f, 0), V(0.2f, 4.2f, 0.2f), Pole, "Deck light");
            var arm = r.Horizontal ? V(0, 0, 1) : V(1, 0, 0);
            foreach (int side in new[] { -1, 1 })
            {
                Shapes.Box(g, at + V(0, 8.3f, 0) + arm * side * 1.5f, r.Horizontal ? V(0.16f, 0.16f, 3f) : V(3f, 0.16f, 0.16f), Pole, "Arm");
                var glow = Shapes.Box(g, at + V(0, 8.15f, 0) + arm * side * 2.9f, V(0.7f, 0.12f, 0.7f), Shapes.Glow(Shapes.Hex("#FFE2A8")), "Glow");
                LampGlows.Add(glow.GetComponent<Renderer>());
            }
        }

        /// A long box that follows the deck: lateral offsets l0..l1 from the road center, with its
        /// top and bottom heights changing along the road. Built as one mesh, sampled every 2 m.
        void Extrude(Transform parent, Road r, float s0, float s1, float l0, float l1, System.Func<float, float> top, System.Func<float, float> bottom, Material m, string name, bool topOnly = false, System.Func<float, float> spread = null)
        {
            System.Func<float, float> sp = spread ?? (s => 0f);
            var ss = new List<float>();
            for (float s = s0; s < s1; s += 2f) ss.Add(s);
            ss.Add(s1);
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
            {
                int i = v.Count;
                v.Add(a); v.Add(b); v.Add(c); v.Add(d);
                uv.Add(ua); uv.Add(ub); uv.Add(uc); uv.Add(ud);
                tri.Add(i); tri.Add(i + 1); tri.Add(i + 2); tri.Add(i); tri.Add(i + 2); tri.Add(i + 3);
            }
            // Winding so faces point outward for both road directions.
            bool flip = !r.Horizontal;
            void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
            {
                if (flip) Quad(a, d, c, b, ua, ud, uc, ub); else Quad(a, b, c, d, ua, ub, uc, ud);
            }
            for (int i = 0; i + 1 < ss.Count; i++)
            {
                float a = ss[i], b = ss[i + 1];
                float ta = top(a), tb = top(b), ba = bottom(a), bb = bottom(b);
                // Top (up).
                Face(P(r, a, l0, ta), P(r, a, l1, ta), P(r, b, l1, tb), P(r, b, l0, tb), new Vector2(a, l0) / 2, new Vector2(a, l1) / 2, new Vector2(b, l1) / 2, new Vector2(b, l0) / 2);
                if (topOnly) continue;
                // Sides (sloping out at the bottom when spread).
                float pa = sp(a), pb = sp(b);
                Face(P(r, a, l1 + pa, ba), P(r, b, l1 + pb, bb), P(r, b, l1, tb), P(r, a, l1, ta), new Vector2(a, ba) / 2, new Vector2(b, bb) / 2, new Vector2(b, tb) / 2, new Vector2(a, ta) / 2);
                Face(P(r, a, l0 - pa, ba), P(r, a, l0, ta), P(r, b, l0, tb), P(r, b, l0 - pb, bb), new Vector2(a, ba) / 2, new Vector2(a, ta) / 2, new Vector2(b, tb) / 2, new Vector2(b, bb) / 2);
                // Bottom (down).
                if (ba > 0.05f || bb > 0.05f)
                    Face(P(r, a, l0 - pa, ba), P(r, b, l0 - pb, bb), P(r, b, l1 + pb, bb), P(r, a, l1 + pa, ba), new Vector2(a, l0) / 2, new Vector2(b, l0) / 2, new Vector2(b, l1) / 2, new Vector2(a, l1) / 2);
            }
            if (!topOnly)
            {
                // End caps.
                foreach (var (s, sign) in new[] { (s0, -1), (s1, 1) })
                {
                    float t = top(s), bo = bottom(s), q = sp(s);
                    if (t - bo < 0.02f) continue;
                    var c0 = P(r, s, l0 - q, bo); var c1 = P(r, s, l1 + q, bo); var c2 = P(r, s, l1, t); var c3 = P(r, s, l0, t);
                    if ((sign > 0) == flip) Quad(c0, c1, c2, c3, new Vector2(l0, bo) / 2, new Vector2(l1, bo) / 2, new Vector2(l1, t) / 2, new Vector2(l0, t) / 2);
                    else Quad(c0, c3, c2, c1, new Vector2(l0, bo) / 2, new Vector2(l0, t) / 2, new Vector2(l1, t) / 2, new Vector2(l1, bo) / 2);
                }
            }
            var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = m;
        }
    }
}
