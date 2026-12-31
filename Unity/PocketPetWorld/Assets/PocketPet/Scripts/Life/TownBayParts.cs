using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The parts Silver Bay's own places are put together from: a lot that can face either way,
    /// walk-up shopfronts with rooms behind them, parked cars, trucks, tables, fences, lot lamps.
    public partial class Town
    {
        /// The shops of Silver Bay's ordinary blocks (unit numbers 300 and up).
        static readonly MainShop[] BayUnits =
        {
            new MainShop { Name = "Harbor Light Cafe", Color = "#2F6F8F", Kind = "bakery", Frame = "#EEE8DA", Awning = "#3E86A8" },
            new MainShop { Name = "Tidewater Books", Color = "#7A4E33", Kind = "books", Frame = "#3B2718" },
            new MainShop { Name = "Pier 9 Oysters", Color = "#244B66", Kind = "diner", Frame = "#1B2E3E", Awning = "#F1EADB" },
            new MainShop { Name = "Salt & Iron", Color = "#33363D", Kind = "clothes", Frame = "#15171A" },
            new MainShop { Name = "Bayside Deli", Color = "#B5523B", Kind = "deli", Frame = "#3A2018", Awning = "#C8573E" },
            new MainShop { Name = "Copper Fox", Color = "#A8551F", Kind = "diner", Frame = "#2B1A10" },
            new MainShop { Name = "Lantern Thai", Color = "#A62A58", Kind = "diner", Frame = "#241019", Awning = "#C2366B" },
            new MainShop { Name = "Gull Street Goods", Color = "#4F7F4E", Kind = "toys", Frame = "#EFE9DA", Awning = "#6FA36C" },
            new MainShop { Name = "Wharfside Tailor", Color = "#3B4A63", Kind = "clothes", Frame = "#1E2735" },
            new MainShop { Name = "Ferry Bagels", Color = "#B47A45", Kind = "bakery", Frame = "#5A3A1D", Awning = "#EAD9B4" },
            new MainShop { Name = "Anchor Barbers", Color = "#1F3A5F", Kind = "salon", Frame = "#E9E4D8", Awning = "#B23A3A" },
            new MainShop { Name = "Driftwood Home", Color = "#7A5A40", Kind = "clothes", Frame = "#DDD2BE" },
            new MainShop { Name = "Silver Bay Post", Color = "#23507F", Kind = "desk", Frame = "#1A2F47" },
            new MainShop { Name = "Compass Travel", Color = "#1F7F86", Kind = "desk", Frame = "#E3ECEA" },
            new MainShop { Name = "Lighthouse Pharmacy", Color = "#2A8C6A", Kind = "pharmacy", Frame = "#E3ECE7" },
            new MainShop { Name = "Mainsail Marine", Color = "#C9502A", Kind = "parts", Frame = "#26282B" },
            new MainShop { Name = "Soap & Sail", Color = "#3F7FB0", Kind = "laundry", Frame = "#E0E8EE" },
            new MainShop { Name = "Bay Electric", Color = "#2447A0", Kind = "tech", Frame = "#15181D" },
            new MainShop { Name = "Petal & Tide", Color = "#5B7F5A", Kind = "flowers", Frame = "#F1ECDF", Awning = "#E08FA8" },
            new MainShop { Name = "Seaglass Optical", Color = "#1F6E73", Kind = "clinic", Frame = "#DCE8E6" },
            new MainShop { Name = "Old Town Bakery", Color = "#8E5B2E", Kind = "bakery", Frame = "#3F2814", Awning = "#C8452F" },
            new MainShop { Name = "Captain's Toys", Color = "#C4761A", Kind = "toys", Frame = "#23425A", Awning = "#E3A13C" },
        };
        static readonly int[] BayPick = MakeBayPick();
        static int[] MakeBayPick() { var p = new int[BayUnits.Length]; for (int i = 0; i < p.Length; i++) p[i] = 300 + i; return p; }

        CityFronts OpenBay(Rect area) { var f = OpenFronts(area); f.Pick = BayPick; return f; }

        /// A place of its own on a block, drawn as if you stood in front of it: x runs to your right,
        /// z runs away from you into the building, whichever street it really faces.
        class BayLot
        {
            public Rect Inner; public bool North; public float Yaw; public Vector3 At;
            public Kit K = new Kit { Chart = true }; public CityFronts F;
            public Transform Near;
            /// How far the lot runs to your left and right, and back.
            public float X0, X1, Deep;
            public BayLot(Rect inner, bool north, float setBack, float shift = 0)
            {
                Inner = inner; North = north; Yaw = north ? 180 : 0;
                At = V(inner.center.x + (north ? -shift : shift), 0, north ? inner.yMax - setBack : inner.yMin + setBack);
                X0 = -inner.width / 2 - shift; X1 = inner.width / 2 - shift; Deep = inner.height - setBack;
            }
            /// A lot facing any way: yaw is the way you look when you stand in front of it.
            public BayLot(Vector3 at, float yaw, float x0, float x1, float deep) { At = at; Yaw = yaw; X0 = x0; X1 = x1; Deep = deep; }
            public Quaternion Turn => Quaternion.Euler(0, Yaw, 0);
            public Vector3 W(float x, float y, float z) => At + Turn * new Vector3(x, y, z);
            public Rect R(float x0, float x1, float z0, float z1)
            {
                var a = W(x0, 0, z0); var b = W(x1, 0, z1);
                return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.z, b.z), Mathf.Max(a.x, b.x), Mathf.Max(a.z, b.z));
            }
            /// A side of a footprint counted from where you stand: 0 front, 1 back, 2 left, 3 right.
            public Side Side(Rect r, int i)
            {
                int turn = Mathf.RoundToInt(Mathf.Repeat(Yaw, 360) / 90) % 4;
                return new Side(r, turn == 0 ? i : turn == 2 ? i ^ 1 : turn == 1 ? new[] { 2, 3, 1, 0 }[i] : new[] { 3, 2, 0, 1 }[i]);
            }
            public Pen Pen(Kit k, float x = 0, float z = 0, float yaw = 0, float y = 0) { var p = W(x, y, z); return new Pen(k, p.x, p.z, Yaw + yaw, y); }
        }

        /// A shop with its own name and room, only there while you're near; from farther off its
        /// windows are painted on.
        void BayShop(BayLot b, MainShop s, float x, float half, float door, int seed, float z = 0, System.Action<Pen, Kit, Transform, float> fit = null) => BayShop(b.F, s, b.W(x, 0, z), b.Turn, half, door, seed, fit);
        void BayShop(CityFronts f, MainShop s, Vector3 at, Quaternion turn, float half, float door, int seed, System.Action<Pen, Kit, Transform, float> fit = null)
        {
            Vector3 P(float x, float y) => at + turn * V(x, y, 0.12f);
            float u = seed % 9 * 9;
            f.FarKit.Quad(ShopWall, P(-half, 0), P(-half, 3.2f), P(half, 3.2f), P(half, 0), new Vector2(u, 0) / 2, new Vector2(u, 3.2f) / 2, new Vector2(u + half * 2, 3.2f) / 2, new Vector2(u + half * 2, 0) / 2);
            var c0 = at + turn * V(-half, 0.145f, -0.05f); var c1 = at + turn * V(half, 0.145f, -0.05f); var o = turn * V(0, 0, -4.2f);
            f.Glow.Quad(PoolSoft, c0 + o, c0, c1, c1 + o, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
            f.Details.Add(_ =>
            {
                var g = new GameObject(s.Name).transform; g.SetParent(f.Near.transform, false); g.SetPositionAndRotation(at, turn);
                var inside = new GameObject("Inside").transform; inside.SetParent(g, false);
                var k = new Kit { Chart = true }; var glass = new Kit(); var ik = new Kit { Chart = true }; var cases = new Kit(); var room = new MainRoom();
                StoreFront(s, k, glass, Pt(s.Frame, 0.55f), Surf.Get("brushed", "#B8925A"), -half, half, door, seed, g);
                FitOut(s, ik, cases, inside, room, half - 0.12f, 4.4f, door, seed);
                fit?.Invoke(new Pen(ik, 0, 0), cases, inside, half - 0.12f);
                k.Build(g, "Front", true, true); glass.Build(g, "Glass", false, true); ik.Build(inside, "Room", false, true); cases.Build(inside, "Cases", false, true);
                BayKeep(f, g, inside, room.Lamps);
            });
        }

        /// Hands a hand-made room to the block, which shows it up close and throws it away behind you.
        static void BayKeep(CityFronts f, Transform g, Transform inside, List<Light> lamps)
        {
            foreach (var m in g.GetComponentsInChildren<MeshFilter>(true)) f.Own.Add(m.sharedMesh);
            if (inside != null) { f.Insides.Add(inside.gameObject); inside.gameObject.SetActive(false); }
            if (lamps != null) f.Lamps.AddRange(lamps);
            Reach.Sort(g);
        }

        /// Raised letters on a wall, there while you're near. h is the height of the line.
        static void BayName(CityFronts f, Vector3 at, float yaw, string text, string hex, float w, float h)
            => f.Details.Add(_ => { var t = new GameObject("Name").transform; t.SetParent(f.Near.transform, false); t.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); Letters(t, Vector3.zero, text, Shapes.Hex(hex), w, h); });
        void BayName(BayLot b, float x, float y, float z, string text, string hex, float w, float h) => BayName(b.F, b.W(x, y, z), b.Yaw, text, hex, w, h);

        /// Files a place as solid, on the map, and as a roof.
        void BayFile(Rect r, float top) => Solid(r, top, MapBlock);

        /// Tells the game where the door of a business is.
        void BayDoor(BizSite s, BayLot b, float x, float z, Rect foot)
        {
            s.Door = b.W(x, 0, z); s.Stand = b.W(x, 0, z - 1.4f); s.Face = b.Yaw; s.Foot = foot;
            Pins.Add((foot.center, Shapes.Hex(s.Color), s.Name));
        }

        /// The wall round a row of openings at street level, up to y = ShopTall: piers with a foot and
        /// a cap, a sign board over every opening, a ledge on top.
        static void BayGround(BayLot b, TowerStyle s, Rect foot, float w, (float x, float half)[] gaps, string board)
        {
            var e = b.Side(foot, 0); var k = b.K; float at = 0;
            for (int i = 0; i <= gaps.Length; i++)
            {
                float to = i < gaps.Length ? gaps[i].x - gaps[i].half + w / 2 : e.Wide;
                if (to - at > 0.02f)
                {
                    e.Box(k, s.Plain, at, to, 0, 4.2f, 0.07f, 0.25f);
                    if (to - at > 0.4f) { e.Box(k, s.Stone, at - 0.03f, to + 0.03f, 0, 0.55f, 0.14f); e.Box(k, s.Stone, at - 0.03f, to + 0.03f, 2.98f, 3.2f, 0.13f); }
                }
                if (i == gaps.Length) break;
                float a = to, c = to + gaps[i].half * 2; at = c;
                e.Box(k, Pt(board, 0.45f), a, c, 3.2f, 4.05f, 0.07f, 0.25f); e.Box(k, s.Stone, a, c, 4.05f, 4.2f, 0.13f);
            }
            e.Box(k, s.Stone, -0.1f, e.Wide + 0.1f, 4.2f, 4.34f, 0.24f); e.Box(k, s.Plain, 0, e.Wide, 4.34f, ShopTall, 0.05f, 0.25f);
        }

        /// The other three sides at street level: windows on the sides, a working back.
        static void BayBack(BayLot b, TowerStyle s, Rect foot, int seed, bool windows = true)
        {
            for (int i = 1; i < 4; i++)
            {
                var e = b.Side(foot, i); var k = b.K; int sd = seed + i;
                e.Wall(k, s.Plain, 0, e.Wide, 0, ShopTall); e.Box(k, s.Stone, 0, e.Wide, 0, 0.5f, 0.07f); e.Box(k, s.Stone, -0.05f, e.Wide + 0.05f, 4.2f, 4.34f, 0.18f);
                if (i > 1 && windows)
                {
                    int n = Mathf.Max(1, Mathf.FloorToInt((e.Wide - 6) / 3.6f));
                    for (int q = 0; q < n; q++)
                    {
                        float x = (i == 2 ? 1.2f : 6.0f - 1.2f) + q * 3.4f;
                        e.Box(k, s.Stone, x - 0.12f, x + 2.52f, 0.85f, 1.0f, 0.14f); e.Box(k, s.Stone, x - 0.12f, x + 2.52f, 3.0f, 3.22f, 0.1f);
                        k.Quad(ShopWall, e.P(x, 1.0f, 0.02f), e.P(x, 3.0f, 0.02f), e.P(x + 2.4f, 3.0f, 0.02f), e.P(x + 2.4f, 1.0f, 0.02f), new Vector2(sd * 9 + 0.3f, 0.8f) / 2, new Vector2(sd * 9 + 0.3f, 2.9f) / 2, new Vector2(sd * 9 + 2.7f, 2.9f) / 2, new Vector2(sd * 9 + 2.7f, 0.8f) / 2);
                    }
                }
                if (i == 1) b.F.Details.Add(d => AlleyParts(d, e, sd));
            }
        }

        /// A crown for a low building: a belt, brackets on the front, a cap, and the roof behind it.
        static void BayCornice(BayLot b, TowerStyle s, Rect foot, float top, int seed, bool brackets = true, float parapet = 0.95f)
        {
            var k = b.K; Belt(k, s.Stone, foot, top - 0.1f, top + 0.12f, 0.12f);
            var e = b.Side(foot, 0);
            if (brackets)
            {
                for (float x = 0.3f; x < e.Wide - 0.2f; x += 0.7f) e.Box(k, s.Stone, x, x + 0.26f, top + 0.12f, top + 0.44f, 0.4f);
                e.Box(k, s.Stone, -0.3f, e.Wide + 0.3f, top + 0.44f, top + 0.62f, 0.6f); e.Box(k, s.Stone, -0.36f, e.Wide + 0.36f, top + 0.62f, top + 0.78f, 0.74f);
            }
            RoofTop(k, s, foot, top + 0.08f, parapet, seed, true);
        }

        // ---------- Things that stand about ----------

        static readonly string[] CarPaints = { "#B9BEC4", "#1F2226", "#E9E8E4", "#8E1F24", "#23426B", "#5C6369", "#2F4A3C", "#C9A45C", "#7A2E1C", "#3B6E8F" };

        /// A parked car: shaped body, glass, wheels, lights. type 0 sedan, 1 hatch, 2 suv, 3 pickup.
        static void BayCar(Kit k, Vector3 at, float yaw, int seed, int type = -1)
        {
            if (type < 0) type = seed % 7 == 5 ? 3 : seed % 3;
            var body = Pt(CarPaints[(seed * 7 + 3) % CarPaints.Length], 0.7f); var dark = Pt("#14161A", 0.4f); var glass = Pt("#20292F", 0.85f); var tire = Pt("#17181A", 0.15f); var rim = Pt("#AEB4BA", 0.6f); var trim = Pt("#2A2D31", 0.3f);
            var turn = Quaternion.Euler(0, yaw, 0); Vector3 P(float x, float y, float z) => at + turn * V(x, y, z);
            float up = type >= 2 ? 0.16f : 0, len = type == 1 ? 2.0f : type == 3 ? 2.6f : 2.25f, wide = type >= 2 ? 0.95f : 0.89f;
            // Cross sections from the nose back: place, half width, underside, waist, top.
            (float z, float w, float lo, float mid, float top)[] c =
            {
                (len, 0.62f, 0.36f, 0.5f, 0.6f), (len - 0.12f, 0.82f, 0.26f, 0.54f, 0.7f), (len - 0.55f, 0.95f, 0.22f, 0.6f, 0.8f), (len * 0.42f, 1, 0.22f, 0.64f, 0.93f),
                (0, 1, 0.22f, 0.66f, 0.95f), (-len * 0.5f, 1, 0.22f, 0.68f, 0.97f), (-len + 0.35f, 0.97f, 0.24f, 0.68f, 0.98f), (-len + 0.06f, 0.88f, 0.3f, 0.66f, 0.93f), (-len, 0.8f, 0.4f, 0.62f, 0.84f),
            };
            Vector3[] Ring((float z, float w, float lo, float mid, float top) s)
            {
                float w = s.w * wide; return new[] { P(-w * 0.86f, s.lo + up, s.z), P(-w, s.mid + up * 0.8f, s.z), P(-w * 0.95f, s.top - 0.05f + up, s.z), P(-w * 0.84f, s.top + up, s.z), P(w * 0.84f, s.top + up, s.z), P(w * 0.95f, s.top - 0.05f + up, s.z), P(w, s.mid + up * 0.8f, s.z), P(w * 0.86f, s.lo + up, s.z) };
            }
            void Q(Material m, Vector3 a, Vector3 b, Vector3 d, Vector3 e) => k.Quad(m, a, b, d, e, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
            for (int i = 0; i + 1 < c.Length; i++)
            {
                var a = Ring(c[i]); var b = Ring(c[i + 1]);
                for (int j = 0; j < 7; j++) Q(body, b[j], a[j], a[j + 1], b[j + 1]);
            }
            var n0 = Ring(c[0]); var n1 = Ring(c[c.Length - 1]);
            for (int j = 0; j < 3; j++) { Q(j == 0 ? trim : body, n0[7 - j], n0[6 - j], n0[j + 1], n0[j]); Q(j == 0 ? trim : body, n1[j], n1[j + 1], n1[6 - j], n1[7 - j]); }
            // The cabin: raked glass all round under a painted roof.
            float y0 = 0.94f + up, y1 = (type == 2 ? 1.62f : 1.42f) + up * 0.6f, f0 = len * 0.42f, r0 = type == 0 ? -len * 0.62f : type == 3 ? -0.55f : -len + 0.12f, f1 = f0 - 0.75f, r1 = type == 0 ? r0 + 0.6f : type == 3 ? r0 + 0.12f : r0 + 0.28f, wb = wide * 0.86f, wt = wide * 0.68f;
            Vector3 A(int s, float x, float y, float z) => P(s * x, y, z);
            Q(glass, A(1, wb, y0, f0), A(1, wt, y1, f1), A(-1, wt, y1, f1), A(-1, wb, y0, f0)); Q(glass, A(-1, wb, y0, r0), A(-1, wt, y1, r1), A(1, wt, y1, r1), A(1, wb, y0, r0));
            Q(glass, A(-1, wb, y0, f0), A(-1, wt, y1, f1), A(-1, wt, y1, r1), A(-1, wb, y0, r0)); Q(glass, A(1, wb, y0, r0), A(1, wt, y1, r1), A(1, wt, y1, f1), A(1, wb, y0, f0));
            Q(body, A(-1, wt, y1, r1), A(-1, wt, y1, f1), A(-1, wt * 0.8f, y1 + 0.05f, f1 - 0.1f), A(-1, wt * 0.8f, y1 + 0.05f, r1 + 0.1f)); Q(body, A(1, wt, y1, f1), A(1, wt, y1, r1), A(1, wt * 0.8f, y1 + 0.05f, r1 + 0.1f), A(1, wt * 0.8f, y1 + 0.05f, f1 - 0.1f));
            Q(body, A(-1, wt * 0.8f, y1 + 0.05f, r1 + 0.1f), A(-1, wt * 0.8f, y1 + 0.05f, f1 - 0.1f), A(1, wt * 0.8f, y1 + 0.05f, f1 - 0.1f), A(1, wt * 0.8f, y1 + 0.05f, r1 + 0.1f));
            // A round face across the car, seen from side s.
            void Face(Material m, float x, float y, float z, float r, int sides, int s)
            {
                for (int i = 0; i < sides; i++)
                {
                    float a = i * Mathf.PI * 2 / sides, b = (i + 1) * Mathf.PI * 2 / sides; Vector2 ua = V2(a), ub = V2(b); var p0 = P(x, y + ua.y * r, z + ua.x * r); var p1 = P(x, y + ub.y * r, z + ub.x * r);
                    if (s > 0) k.Tri(m, P(x, y, z), p1, p0, Vector2.zero, ub, ua); else k.Tri(m, P(x, y, z), p0, p1, Vector2.zero, ua, ub);
                }
                static Vector2 V2(float a) => new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            }
            foreach (int s in new[] { -1, 1 })
            {
                foreach (var (za, ya, zb, yb) in new[] { (f0, y0, f1, y1), (r0, y0, r1, y1), ((f0 + r0) / 2 - 0.1f, y0, (f1 + r1) / 2, y1) }) k.Tube(body, A(s, wb, ya, za), A(s, wt, yb, zb), 0.035f, 5, false);
                k.Box(body, P(s * (wb + 0.14f), y0 + 0.08f, f0 - 0.42f), V(0.2f, 0.13f, 0.1f), turn, Vector2.one, true, true);
                foreach (float z in new[] { len * 0.62f, -len * 0.6f })
                {
                    float x = s * (wide - 0.02f), r = 0.33f + up * 0.35f; Face(dark, x + s * 0.012f, r, z, r + 0.07f, 16, s);
                    // Only what shows: the tread, and the outer face of everything on the wheel.
                    k.Tube(tire, P(x - s * 0.2f, r, z), P(x + s * 0.03f, r, z), r, 16, false); Face(tire, x + s * 0.03f, r, z, r, 16, s); k.Tube(rim, P(x + s * 0.03f, r, z), P(x + s * 0.045f, r, z), r * 0.66f, 12, false); Face(rim, x + s * 0.045f, r, z, r * 0.66f, 12, s); Face(dark, x + s * 0.05f, r, z, r * 0.2f, 8, s);
                    for (int q = 0; q < 5; q++) { float an = q * Mathf.PI * 0.4f; float sn = Mathf.Sin(an), cs = Mathf.Cos(an), h = 0.022f, a = r * 0.3f, b = r * 0.6f, o = x + s * 0.054f; Vector3 S(float d, float e) => P(o, r + sn * d + cs * e, z + cs * d - sn * e); if (s > 0) Q(dark, S(a, h), S(b, h), S(b, -h), S(a, -h)); else Q(dark, S(a, -h), S(b, -h), S(b, h), S(a, h)); }
                }
                k.Box(Pt("#EDF2F5", 0.8f), P(s * wide * 0.66f, 0.62f + up, len - 0.1f), V(0.34f, 0.12f, 0.14f), turn * Quaternion.Euler(0, s * 14, 0), Vector2.one, true, true); k.Box(Pt("#A81D1D", 0.7f), P(s * wide * 0.7f, 0.74f + up, -len + 0.02f), V(0.32f, 0.13f, 0.08f), turn, Vector2.one, true, true);
                k.Box(dark, P(s * wide * 0.985f, 0.80f + up, 0.05f), V(0.03f, 0.03f, 0.18f), turn, Vector2.one);
            }
            k.Box(dark, P(0, 0.46f + up, len - 0.015f), V(0.9f, 0.14f, 0.05f), turn, Vector2.one, true, true); k.Box(Pt("#E9E9E2"), P(0, 0.56f + up, -len - 0.01f), V(0.36f, 0.12f, 0.02f), turn, Vector2.one, true, true);
            if (type == 3) { k.Box(dark, P(0, 0.99f + up, -len * 0.62f), V(wide * 1.5f, 0.02f, len * 0.66f), turn, Vector2.one); foreach (int s in new[] { -1, 1 }) k.Box(body, P(s * wide * 0.82f, 1.05f + up, -len * 0.62f), V(0.1f, 0.16f, len * 0.7f), turn, Vector2.one); k.Box(body, P(0, 1.05f + up, -len + 0.08f), V(wide * 1.7f, 0.16f, 0.08f), turn, Vector2.one); }
        }

        static void BayWheel(Kit k, Vector3 at, Vector3 axle, float r, float thick, string rim = "#C6CACD")
        {
            var a = axle.normalized * thick / 2; k.Tube(Pt("#17181A", 0.15f), at - a, at + a, r, 16); k.Tube(Pt(rim, 0.6f), at - a * 1.04f, at + a * 1.04f, r * 0.55f, 12); k.Tube(Pt("#2A2D31", 0.4f), at - a * 1.12f, at + a * 1.12f, r * 0.2f, 8);
        }

        /// A lorry backed in: box trailer with a tractor on the end that points along yaw.
        static void BaySemi(Kit k, Vector3 at, float yaw, string paint, bool cab = true)
        {
            var t = Quaternion.Euler(0, yaw, 0); Vector3 P(float x, float y, float z) => at + t * V(x, y, z); var white = Surf.Get("corrugated", "#DDE0E2", 1.5f); var col = Pt(paint, 0.65f); var dark = Pt("#1C1E21", 0.4f); var steel = Pt("#8D9399", 0.6f);
            void B(Material m, float x, float y, float z, float sx, float sy, float sz) => k.Box(m, P(x, y, z), V(sx, sy, sz), t, Vector2.one * 0.5f, true, true);
            B(white, 0, 2.55f, 4.6f, 2.5f, 2.7f, 9.0f); B(col, 0, 2.55f, 4.6f, 2.53f, 0.7f, 9.02f); B(steel, 0, 1.12f, 4.6f, 2.4f, 0.18f, 9.0f);
            foreach (int s in new[] { -1, 1 }) { B(steel, s * 1.2f, 3.88f, 4.6f, 0.12f, 0.08f, 9.04f); B(steel, s * 0.6f, 2.5f, 0.08f, 0.05f, 2.5f, 0.05f); B(dark, s * 1.0f, 0.62f, 7.4f, 0.1f, 0.9f, 0.1f); for (int i = 0; i < 6; i++) B(Pt("#E2581E", 0.5f), s * 1.262f, 1.28f, 0.8f + i * 1.5f, 0.01f, 0.06f, 0.5f); }
            B(dark, 0, 0.6f, 0.2f, 2.2f, 0.12f, 0.1f);
            foreach (float z in new[] { 1.5f, 2.6f }) foreach (int s in new[] { -1, 1 }) BayWheel(k, P(s * 1.0f, 0.5f, z), t * Vector3.right, 0.5f, 0.45f);
            if (!cab) return;
            B(dark, 0, 0.75f, 10.4f, 1.0f, 0.25f, 5.4f); B(col, 0, 1.95f, 11.0f, 2.3f, 2.3f, 1.7f); B(col, 0, 1.35f, 12.6f, 1.9f, 1.15f, 1.7f); B(Pt("#1E272D", 0.85f), 0, 2.45f, 11.87f, 2.1f, 0.85f, 0.04f);
            k.Quad(col, P(-1.15f, 3.1f, 11.85f), P(-1.1f, 3.8f, 10.3f), P(1.1f, 3.8f, 10.3f), P(1.15f, 3.1f, 11.85f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
            B(col, 0, 3.4f, 10.25f, 2.2f, 0.8f, 0.1f); B(steel, 0, 1.3f, 13.46f, 1.1f, 0.95f, 0.06f); for (int i = 0; i < 6; i++) B(dark, 0, 0.95f + i * 0.14f, 13.5f, 1.0f, 0.05f, 0.03f); B(steel, 0, 0.62f, 13.5f, 2.3f, 0.36f, 0.24f);
            foreach (int s in new[] { -1, 1 })
            {
                B(Pt("#1E272D", 0.85f), s * 1.16f, 2.45f, 11.15f, 0.03f, 0.75f, 1.0f); B(Pt("#EDF2F5", 0.8f), s * 0.8f, 1.2f, 13.47f, 0.32f, 0.26f, 0.08f); k.Cyl(steel, P(s * 1.22f, 0.9f, 10.2f), 0.09f, 3.3f, 8); k.Tube(steel, P(s * 1.05f, 0.75f, 10.6f), P(s * 1.05f, 0.75f, 11.8f), 0.33f, 12);
                B(dark, s * 1.42f, 2.4f, 11.9f, 0.2f, 0.6f, 0.1f); foreach (float z in new[] { 8.3f, 9.4f, 12.7f }) BayWheel(k, P(s * 1.0f, 0.5f, z), t * Vector3.right, 0.5f, z > 12 ? 0.3f : 0.45f);
            }
        }

        static void BayForklift(Kit k, Vector3 at, float yaw, string load = null)
        {
            var t = Quaternion.Euler(0, yaw, 0); Vector3 P(float x, float y, float z) => at + t * V(x, y, z); var y0 = Pt("#E8A51E", 0.55f); var dark = Pt("#1F2124", 0.4f);
            void B(Material m, float x, float y, float z, float sx, float sy, float sz) => k.Box(m, P(x, y, z), V(sx, sy, sz), t, Vector2.one * 0.5f, true, true);
            B(y0, 0, 0.62f, -0.3f, 1.05f, 0.6f, 1.6f); B(dark, 0, 0.9f, -0.95f, 1.0f, 0.75f, 0.45f); B(dark, 0, 1.02f, -0.25f, 0.5f, 0.12f, 0.5f); B(dark, 0, 1.3f, -0.5f, 0.5f, 0.5f, 0.1f);
            foreach (int s in new[] { -1, 1 }) { k.Tube(dark, P(s * 0.48f, 0.9f, 0.4f), P(s * 0.45f, 2.1f, 0.15f), 0.035f, 5); k.Tube(dark, P(s * 0.48f, 1.2f, -0.95f), P(s * 0.45f, 2.1f, -0.7f), 0.035f, 5); B(dark, s * 0.32f, 1.3f, 0.7f, 0.1f, 2.4f, 0.12f); B(Pt("#7C8288", 0.6f), s * 0.25f, 0.14f, 1.25f, 0.12f, 0.05f, 1.1f); BayWheel(k, P(s * 0.48f, 0.3f, 0.35f), t * Vector3.right, 0.3f, 0.2f, "#E8A51E"); BayWheel(k, P(s * 0.48f, 0.24f, -0.85f), t * Vector3.right, 0.24f, 0.18f, "#E8A51E"); }
            B(dark, 0, 2.12f, -0.28f, 1.0f, 0.05f, 1.0f); B(dark, 0, 0.6f, 0.76f, 0.9f, 0.5f, 0.05f);
            if (load != null) BayPallet(k, P(0, 0.17f, 1.3f), yaw, load, 2);
        }

        static void BayPallet(Kit k, Vector3 at, float yaw, string hex, int high)
        {
            var t = Quaternion.Euler(0, yaw, 0); var wood = Sf("timber", "#A98458"); var box = Sf("concrete", hex, 2);
            foreach (int s in new[] { -1, 0, 1 }) k.Box(wood, at + t * V(s * 0.5f, 0.06f, 0), V(0.1f, 0.1f, 1.1f), t, Vector2.one * 0.5f, true, true); for (int i = 0; i < 6; i++) k.Box(wood, at + t * V(0, 0.13f, -0.48f + i * 0.19f), V(1.15f, 0.025f, 0.12f), t, Vector2.one * 0.5f, true, true);
            for (int y = 0; y < high; y++) for (int i = 0; i < 4; i++) k.Box(box, at + t * V((i % 2 - 0.5f) * 0.54f, 0.36f + y * 0.44f, (i / 2 - 0.5f) * 0.54f), V(0.51f, 0.42f, 0.51f), t * Quaternion.Euler(0, (i + y) % 3 - 1, 0), Vector2.one * 0.5f);
        }

        /// A table with four chairs, under an umbrella if it has a color.
        static void BayTable(Kit k, Vector3 at, float yaw, string umbrella, string chair = "#2B2E33", bool round = true)
        {
            var t = Quaternion.Euler(0, yaw, 0); var iron = Pt("#2A2D31", 0.5f); var seat = Pt(chair, 0.4f); var top = Sf("timber", "#A67A4E"); Vector3 P(float x, float y, float z) => at + t * V(x, y, z);
            k.Cyl(iron, P(0, 0, 0), 0.26f, 0.03f, 12); k.Cyl(iron, P(0, 0.03f, 0), 0.03f, 0.7f, 6); if (round) k.Cyl(top, P(0, 0.72f, 0), 0.46f, 0.035f, 18); else k.Box(top, P(0, 0.74f, 0), V(0.86f, 0.04f, 0.86f), t, Vector2.one * 0.5f, true, true);
            for (int i = 0; i < 4; i++)
            {
                var c = t * Quaternion.Euler(0, i * 90 + 8, 0); Vector3 C(float x, float y, float z) => at + c * V(x, y, z + 0.82f);
                if (i % 2 == 0) SeatAt(C(0, 0.45f, 0), c.eulerAngles.y + 180, Rest.Chair);
                k.Box(seat, C(0, 0.45f, 0), V(0.42f, 0.035f, 0.42f), c, Vector2.one * 0.5f, true, true); foreach (int s in new[] { -1, 1 }) { k.Tube(iron, C(s * 0.19f, 0, 0.19f), C(s * 0.18f, 0.88f, 0.24f), 0.014f, 4, false); k.Tube(iron, C(s * 0.19f, 0, -0.18f), C(s * 0.18f, 0.45f, -0.18f), 0.014f, 4, false); }
                k.Box(seat, C(0, 0.76f, 0.23f), V(0.4f, 0.22f, 0.025f), c, Vector2.one * 0.5f, true, true);
            }
            k.Cyl(Pt("#EFEDE6", 0.6f), P(0.14f, 0.755f, 0.1f), 0.04f, 0.09f, 8); k.Cyl(Pt("#EFEDE6", 0.6f), P(-0.16f, 0.755f, -0.05f), 0.11f, 0.015f, 12);
            if (umbrella == null) return;
            k.Cyl(iron, P(0, 0.75f, 0), 0.02f, 1.75f, 6); var a = Sf("weave", umbrella); var b = Sf("weave", "#F1EADB");
            for (int i = 0; i < 8; i++)
            {
                float a0 = i * Mathf.PI / 4, a1 = a0 + Mathf.PI / 4; var o0 = P(Mathf.Cos(a0) * 1.3f, 2.12f, Mathf.Sin(a0) * 1.3f); var o1 = P(Mathf.Cos(a1) * 1.3f, 2.12f, Mathf.Sin(a1) * 1.3f); var tip = P(0, 2.55f, 0); var m = i % 2 == 0 ? a : b;
                k.Tri(m, tip, o1, o0, Vector2.up, Vector2.right, Vector2.zero); k.Tri(m, tip - Vector3.up * 0.02f, o0 - Vector3.up * 0.02f, o1 - Vector3.up * 0.02f, Vector2.up, Vector2.right, Vector2.zero);
                var dn = Vector3.down * 0.16f; k.Quad(m, o1 + dn, o1, o0, o0 + dn, Vector2.zero, Vector2.up * 0.1f, new Vector2(0.5f, 0.1f), Vector2.right * 0.5f); k.Quad(m, o0 + dn, o0, o1, o1 + dn, Vector2.zero, Vector2.up * 0.1f, new Vector2(0.5f, 0.1f), Vector2.right * 0.5f);
            }
        }

        /// The stretches of a fence or a row of posts from a to b that leave the way down to a garage open.
        static List<(Vector3 a, Vector3 b)> PastDriveways(Vector3 a, Vector3 b)
        {
            var l = new List<(Vector3, Vector3)>(); int n = Mathf.Max(1, Mathf.CeilToInt((b - a).magnitude / 0.25f)); int from = -1;
            for (int i = 0; i <= n; i++)
            {
                var p = Vector3.Lerp(a, b, i / (float)n); bool free = !Basement.Driveway(p.x, p.z, 1.8f); if (free && from < 0) from = i;
                if (from >= 0 && (!free || i == n)) { l.Add((Vector3.Lerp(a, b, from / (float)n), Vector3.Lerp(a, b, (free ? i : i - 1) / (float)n))); from = -1; }
            }
            return l;
        }

        /// Upright steel bars between posts.
        static void BayFence(Kit k, Vector3 a, Vector3 b, float high, string hex = "#2A2E33", float step = 0.16f)
        { foreach (var s in PastDriveways(a, b)) BayBars(k, s.a, s.b, high, hex, step); }
        static void BayBars(Kit k, Vector3 a, Vector3 b, float high, string hex, float step)
        {
            var m = Pt(hex, 0.45f); var d = b - a; float len = d.magnitude; if (len < 0.3f) return; d /= len; var turn = Quaternion.LookRotation(d);
            int posts = Mathf.Max(1, Mathf.RoundToInt(len / 2.6f)); for (int i = 0; i <= posts; i++) { var p = a + d * (len * i / posts); k.Box(m, p + Vector3.up * (high / 2 + 0.05f), V(0.08f, high + 0.1f, 0.08f), turn, Vector2.one); k.Dome(m, p + Vector3.up * (high + 0.1f), 0.06f, 0.08f, 6, 2); }
            foreach (float y in new[] { 0.15f, high - 0.12f }) k.Box(m, (a + b) / 2 + Vector3.up * y, V(0.04f, 0.05f, len), turn, Vector2.one, true, true);
            for (float s = step; s < len; s += step) k.Box(m, a + d * s + Vector3.up * high / 2, V(0.02f, high, 0.02f), turn, Vector2.one, false);
        }

        /// Wire mesh between steel posts, the way yards are closed in.
        static void BayWire(Kit k, Vector3 a, Vector3 b, float high)
        { foreach (var s in PastDriveways(a, b)) BayMesh(k, s.a, s.b, high); }
        static void BayMesh(Kit k, Vector3 a, Vector3 b, float high)
        {
            var m = Pt("#9BA1A6", 0.55f); var d = b - a; float len = d.magnitude; if (len < 0.3f) return; d /= len;
            int posts = Mathf.Max(1, Mathf.RoundToInt(len / 3)); for (int i = 0; i <= posts; i++) { var p = a + d * (len * i / posts); k.Cyl(m, p, 0.035f, high + 0.05f, 6); }
            foreach (float y in new[] { 0.08f, high }) k.Tube(m, a + Vector3.up * y, b + Vector3.up * y, 0.02f, 4, false);
            for (float s = -high; s < len; s += 0.42f)
            {
                float s0 = Mathf.Max(s, 0), s1 = Mathf.Min(s + high, len); if (s1 <= s0) continue;
                k.Tube(m, a + d * s0 + Vector3.up * (s0 - s), a + d * s1 + Vector3.up * (s1 - s), 0.007f, 3, false); k.Tube(m, a + d * s0 + Vector3.up * (high - (s0 - s)), a + d * s1 + Vector3.up * (high - (s1 - s)), 0.007f, 3, false);
            }
        }

        static void BayLamp(Kit k, Vector3 at, float yaw, bool two, Material flag = null)
        {
            k.Beside(t => PocketPet.Pole.Stand(t, "bay" + (two ? 2 : 1) + (flag != null ? flag.name + flag.GetInstanceID() : ""), at, Quaternion.Euler(0, yaw, 0), 6.4f, Vector3.forward, null, (post, bulb, glare) =>
            {
                var iron = Pt("#2B3036", 0.5f); post.Cyl(Sf("concrete", "#A9A49A"), Vector3.zero, 0.28f, 0.75f, 12); post.Cyl(iron, V(0, 0.75f, 0), 0.075f, 5.6f, 8, true, 0.5f, 0.055f);
                foreach (int s in two ? new[] { -1, 1 } : new[] { 1 }) { post.Tube(iron, V(0, 6.3f, 0), V(0, 6.45f, s * 1.1f), 0.035f, 5, false); post.Box(iron, V(0, 6.45f, s * 1.4f), V(0.34f, 0.1f, 0.7f), 0, 1, true, true); bulb.Box(Shapes.Glow(Shapes.Hex("#FFF1D0")), V(0, 6.395f, s * 1.4f), V(0.26f, 0.012f, 0.6f), 0, 1, true, true); }
                if (flag != null) post.Box(flag, V(0, 4.6f, 0.5f), V(0.03f, 1.8f, 0.8f), 0, 0.5f, true, true);
            }));
        }

        /// A clipped hedge: a box of leaves with an uneven top.
        static void BayHedge(Kit k, Vector3 a, Vector3 b, float high, float wide, int seed)
        {
            var d = b - a; float len = d.magnitude; if (len < 0.2f) return; d /= len; var turn = Quaternion.LookRotation(d); int n = Mathf.Max(1, Mathf.RoundToInt(len / 0.8f)); string[] g = { "#3E6A34", "#457239", "#386030" };
            var leaf = Surf.Get("grass", "#3F6B33", 2.2f); k.Box(leaf, (a + b) / 2 + Vector3.up * (high * 0.46f), V(wide, high * 0.92f, len), turn, Vector2.one * 0.5f);
            for (int i = 0; i < n; i++) k.Dome(Pt(g[(i + seed) % 3], 0.1f), a + d * (len * (i + 0.5f) / n) + Vector3.up * high * 0.84f, wide * 0.52f, high * 0.2f + (i * 7 + seed) % 3 * 0.02f, 7, 2);
        }

        static void BayShrub(Kit k, Vector3 at, float r, int seed)
        { seed = Mathf.Abs(seed);
            string[] g = { "#3E6A34", "#4B7A3C", "#355C2D", "#5A7F45" }; string[] f = { "#D9455F", "#F2C14E", "#E9E4F0", "#B07CD8" };
            for (int i = 0; i < 4; i++) { float a = i * 1.7f + seed; k.Dome(Pt(g[(i + seed) % 4], 0.1f), at + V(Mathf.Cos(a) * r * 0.45f, 0, Mathf.Sin(a) * r * 0.45f), r * (0.6f + i % 2 * 0.15f), r * (0.9f + i % 3 * 0.15f), 8, 3); }
            if (seed % 3 == 0) for (int i = 0; i < 6; i++) { float a = i * 1.05f; k.Dome(Pt(f[seed / 3 % 4], 0.15f), at + V(Mathf.Cos(a) * r * 0.7f, r * 0.72f, Mathf.Sin(a) * r * 0.7f), r * 0.13f, r * 0.13f, 5, 2); }
        }

        /// A parking lot: marked bays with wheel stops, cars in some, planted islands, lamps, an arrow lane.
        void BayParking(CityFronts f, Rect r, int seed, float full = 0.55f)
        {
            if (r.width < 8 || r.height < 8) return;
            Map.Add((r, MapLot, 2)); Parking.Add(r);
            var g = new Kit(); g.Ground(Look.Asphalt(), r, 0.03f); g.Build(root, "Bay lot", false, true);
            // Rows of bays along the two long edges (and a double row in the middle of deep lots).
            var rows = new List<(float z, float yaw)> { (r.yMin + 2.7f, 180), (r.yMax - 2.7f, 0) };
            if (r.height > 30) { rows.Add((r.center.y - 2.6f, 0)); rows.Add((r.center.y + 2.6f, 180)); }
            var lamps = new List<Vector3>();
            for (float x = r.xMin + 11; x < r.xMax - 8; x += 22) lamps.Add(V(x, 0, r.height > 30 ? r.center.y : r.yMax - 0.5f));
            foreach (var at in lamps) Solids.Add(new Rect(at.x - 0.3f, at.z - 0.3f, 0.6f, 0.6f));
            f.Details.Add(k =>
            {
                var line = White; var stop = Sf("concrete", "#C9C4B8", 2); var curb = Sf("concrete", "#CFC9BF", 2);
                foreach (var (z, yaw) in rows)
                {
                    int n = 0; float sz = yaw < 90 ? 1 : -1;
                    for (float x = r.xMin + 2.2f; x < r.xMax - 1.6f; x += 2.8f, n++)
                    {
                        k.Box(line, V(x, 0.036f, z), V(0.11f, 0.008f, 5)); if (x + 2.8f > r.xMax - 1.6f) break;
                        k.Box(stop, V(x + 1.4f, 0.09f, z + sz * 2.1f), V(1.8f, 0.12f, 0.16f));
                    }
                }
                for (float x = r.xMin + 8; x < r.xMax - 6; x += 16)
                    foreach (int s in new[] { -1, 1 })
                    {
                        var p = V(x, 0.036f, r.center.y + (r.height > 30 ? s * (r.height / 4 + 1.2f) : s * 1.5f)); k.Box(line, p, V(1.8f, 0.008f, 0.16f)); foreach (int e in new[] { -1, 1 }) k.Box(line, p + V(s * 0.7f, 0, e * 0.24f), V(0.7f, 0.008f, 0.14f), s * e * 40);
                    }
                foreach (var at in lamps) BayLamp(k, at, 0, r.height > 30);
                // Islands at the ends of the rows.
                foreach (int s in new[] { -1, 1 })
                {
                    var c = V(s < 0 ? r.xMin + 0.9f : r.xMax - 0.9f, 0, r.yMin + 2.6f); k.Box(curb, c + V(0, 0.1f, 0), V(1.5f, 0.2f, 4.4f)); k.Box(Pt("#4A3A2C"), c + V(0, 0.2f, 0), V(1.2f, 0.04f, 4.1f)); for (int i = 0; i < 3; i++) BayShrub(k, c + V(0, 0.2f, -1.4f + i * 1.4f), 0.5f, seed + i + s);
                }
            });
            // The cars are spread over a few turns so no frame has to make them all.
            for (int q = 0; q < rows.Count; q++)
            {
                var (z, yaw) = rows[q]; int sd = seed * 13 + q * 7;
                { int n = 0; for (float x = r.xMin + 3.6f; x < r.xMax - 3; x += 2.8f, n++) if ((sd + n * 29) % 100 < full * 100) Solids.Add(new Rect(x - 0.85f, z - 2.1f, 1.7f, 4.2f)); }
                f.Details.Add(k => { int n = 0; for (float x = r.xMin + 3.6f; x < r.xMax - 3; x += 2.8f, n++) { int h = (sd + n * 29) % 100; if (h < full * 100) BayCar(k, V(x, 0.03f, z), yaw + (h % 4 == 0 ? 180 : 0) + (h % 5 - 2) * 0.6f, sd + n); } });
            }
        }
    }
}
