using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The houses that hang off the slopes beside Mulholland Drive, Mulholland Highway and the canyon roads, where there's no level ground for a garden:
    /// on legs over the view on the low side, on top of their garage on the high side. Nobody gets past their gates; those on level ground are West.Homes.
    public static partial class West
    {
        public class HungHome { public Road R; public float S, Lift, Turn, Reach; public int E, Kind, N; public Vector3 At; public float Sin, Cos; public Vector2 In(float x, float z) { float dx = x - At.x, dz = z - At.z; return new Vector2(dx * Cos - dz * Sin, dx * Sin + dz * Cos); } public Vector2 Out(float x, float z) => new Vector2(At.x + x * Cos + z * Sin, At.z - x * Sin + z * Cos); }
        public static readonly List<HungHome> Hung = new List<HungHome>();
        public static Road[] HungRoads => new[] { Mulholland, Laurel, Coldwater, Glen, MulHwy };
        /// Found with the lay/Hang.cs tool: road, metres along it, which side, how high over the street the house stands, which house.
        static readonly (int road, float s, int e, float lift, int kind)[] hungAt =
        {
            (0, 22, -1, 0.0f, 0), (0, 62, -1, 0.0f, 3), (0, 110, -1, 0.0f, 1), (0, 274, -1, 0.0f, 4), (0, 342, -1, 0.0f, 1), (0, 374, -1, 0.0f, 0), (0, 414, -1, 0.0f, 3), (0, 538, -1, 0.0f, 1), (0, 574, -1, 0.0f, 4), (0, 624, -1, 0.0f, 2), (0, 658, -1, 0.0f, 0), (0, 720, -1, 0.0f, 4),
            (0, 874, -1, 0.0f, 1), (0, 916, -1, 0.0f, 4), (0, 960, -1, 0.0f, 0), (0, 1152, -1, 0.0f, 4), (0, 1364, -1, 0.0f, 3), (0, 1430, -1, 0.0f, 1), (0, 1466, -1, 0.0f, 4), (0, 1584, -1, 0.0f, 1), (0, 1652, -1, 0.0f, 0), (0, 1692, -1, 0.0f, 4), (0, 1750, -1, 0.0f, 1), (0, 1786, -1, 0.0f, 4),
            (0, 2056, -1, 0.0f, 2), (0, 37, 1, 0.0f, 0), (0, 77, 1, 0.0f, 4), (0, 125, 1, 0.0f, 1), (0, 261, 1, 0.0f, 4), (0, 333, 1, 0.0f, 0), (0, 365, 1, 0.0f, 4), (0, 455, 1, 0.0f, 3), (0, 519, 1, 0.0f, 1), (0, 561, 1, 0.0f, 4), (0, 611, 1, 0.0f, 1), (0, 645, 1, 0.0f, 0),
            (0, 709, 1, 0.0f, 3), (0, 883, 1, 0.0f, 1), (0, 925, 1, 0.0f, 4), (0, 969, 1, 0.0f, 0), (0, 1187, 1, 0.0f, 4), (0, 1417, 1, 0.0f, 3), (0, 1475, 1, 0.0f, 1), (0, 1593, 1, 0.0f, 4), (0, 1637, 1, 0.0f, 0), (0, 1677, 1, 0.0f, 4), (0, 1759, 1, 0.0f, 1), (1, 72, -1, 0.0f, 4),
            (1, 128, -1, 0.0f, 0), (1, 360, -1, 0.0f, 2), (1, 394, -1, 3.2f, 0), (1, 464, -1, 0.0f, 3), (1, 732, -1, 3.2f, 1), (1, 111, 1, 0.0f, 4), (1, 355, 1, 0.0f, 2), (1, 399, 1, 0.0f, 0), (1, 475, 1, 0.0f, 3), (1, 763, 1, 3.2f, 1), (2, 66, -1, 3.2f, 4), (2, 684, -1, 3.2f, 2),
            (2, 695, 1, 3.2f, 0), (3, 112, -1, 0.0f, 3), (3, 644, -1, 0.0f, 1), (3, 73, 1, 0.0f, 4), (3, 127, 1, 0.0f, 2), (3, 367, 1, 0.0f, 0), (3, 655, 1, 3.2f, 3), (4, 16, -1, 0.0f, 1), (4, 96, -1, 0.0f, 4), (4, 562, -1, 0.0f, 2), (4, 628, -1, 0.0f, 0), (4, 720, -1, 0.0f, 3),
            (4, 866, -1, 0.0f, 1), (4, 946, -1, 0.0f, 4), (4, 1052, -1, 0.0f, 2), (4, 1118, -1, 0.0f, 0), (4, 1210, -1, 0.0f, 3), (4, 1328, -1, 0.0f, 1), (4, 1408, -1, 0.0f, 4), (4, 1554, -1, 0.0f, 2), (4, 1620, -1, 0.0f, 0), (4, 1732, -1, 0.0f, 3), (4, 1850, -1, 0.0f, 1), (4, 1930, -1, 0.0f, 4),
            (4, 2036, -1, 0.0f, 2), (4, 2102, -1, 3.2f, 0), (4, 2194, -1, 0.0f, 3), (4, 2312, -1, 0.0f, 1), (4, 2420, -1, 3.2f, 4), (4, 2526, -1, 0.0f, 2), (4, 2592, -1, 0.0f, 0), (4, 2684, -1, 0.0f, 3), (4, 25, 1, 0.0f, 1), (4, 105, 1, 3.2f, 4), (4, 575, 1, 0.0f, 2), (4, 675, 1, 0.0f, 0),
            (4, 767, 1, 0.0f, 3), (4, 885, 1, 0.0f, 1), (4, 965, 1, 0.0f, 4), (4, 1071, 1, 0.0f, 2), (4, 1143, 1, 0.0f, 0), (4, 1235, 1, 0.0f, 3), (4, 1365, 1, 0.0f, 1), (4, 1445, 1, 0.0f, 4), (4, 1559, 1, 0.0f, 2), (4, 1627, 1, 0.0f, 0), (4, 1719, 1, 0.0f, 3), (4, 1839, 1, 0.0f, 1),
            (4, 1919, 1, 0.0f, 4), (4, 2073, 1, 0.0f, 2), (4, 2139, 1, 0.0f, 0), (4, 2251, 1, 3.2f, 3), (4, 2371, 1, 0.0f, 1), (4, 2451, 1, 0.0f, 4), (4, 2557, 1, 0.0f, 2), (4, 2633, 1, 0.0f, 0),
        };

        /// Where the fence beside a road stands, s metres along it.
        public static Vector2 FenceOf(Road r, float s, int e) { var p = r.At(Mathf.Clamp(s, 0, r.Len - 0.01f), out _); var d = r.Dir(s - 1.5f) + r.Dir(s + 1.5f); d.y = 0; d.Normalize(); return new Vector2(p.x + d.z * e * (r.Half + 4), p.z - d.x * e * (r.Half + 4)); }
        /// A house behind that fence, square to the road there; Reach is how far the fence bends away from it.
        public static HungHome Hang(Road r, float s, int e, float lift, int kind, int n)
        {
            var f = FenceOf(r, s, e); var p = r.At(s, out var d); d.y = 0; d.Normalize(); var o = new Vector2(d.z, -d.x) * e; var h = new HungHome { R = r, S = s, E = e, Lift = lift, Kind = kind, N = n, Turn = Mathf.Atan2(-o.x, -o.y) * Mathf.Rad2Deg, At = new Vector3(f.x, p.y, f.y) }; h.Sin = Mathf.Sin(h.Turn * Mathf.Deg2Rad); h.Cos = Mathf.Cos(h.Turn * Mathf.Deg2Rad);
            float lo = 0, hi = 0; for (float t = -14; t <= 14; t += 1) { var q = FenceOf(r, s + t, e); var l = h.In(q.x, q.y); if (Mathf.Abs(l.x) > 11) continue; lo = Mathf.Min(lo, l.y); hi = Mathf.Max(hi, l.y); } float back = 1.5f - lo; h.At += new Vector3(o.x, 0, o.y) * back; h.Reach = hi + back; return h;
        }
        static void PlanHung() { Hung.Clear(); var roads = HungRoads; for (int i = 0; i < hungAt.Length; i++) { var q = hungAt[i]; if (i != GettyGate) Hung.Add(Hang(roads[q.road], q.s, q.e, q.lift, q.kind, i)); } }
        /// The hill is dug away for a house that it would otherwise come into.
        static float UnderHung(float x, float z, float h)
        {
            foreach (var q in Hung)
            {
                float dx = x - q.At.x, dz = z - q.At.z; if (dx > 60 || dx < -60 || dz > 60 || dz < -60) continue; var l = q.In(x, z); float ox = Mathf.Max(0, Mathf.Abs(l.x) - 11.4f), oz = Mathf.Max(0, Mathf.Max(-20 - l.y, l.y + 1.2f)), e = Mathf.Sqrt(ox * ox + oz * oz); h = Mathf.Min(h, q.At.y + q.Lift - 0.45f + e * 1.25f);
            }
            return h;
        }
        /// Is this one of those lots, from the fence back?
        public static HungHome HungNear(float x, float z, float pad) { foreach (var q in Hung) { float dx = x - q.At.x, dz = z - q.At.z; if (dx > 36 || dx < -36 || dz > 36 || dz < -36) continue; var l = q.In(x, z); if (Mathf.Abs(l.x) < 11.4f + pad && l.y > -20 - pad && l.y < q.Reach + 0.4f + pad) return q; } return null; }
    }

    public partial class Town
    {
        static Material hillGlass; static Material HillGlass => hillGlass != null ? hillGlass : hillGlass = SeeThrough(new Color(0.26f, 0.36f, 0.43f, 0.45f));
        static void HillHousePaints() { HillHouses.Paint = (h, g) => Pt(h, g); HillHouses.Skin = (q, h) => Sf(q, h) ?? Pt(h, 0.15f); HillHouses.Clear = () => HillGlass; HillHouses.Pool = () => WestPool; HillHouses.Glow = () => Shapes.Glow(Shapes.Hex("#FFE0A0")); HillHouses.Warm = () => HillShine(new Color(0.5f, 0.33f, 0.13f, 1)); HillHouses.Tone = h => HillShine(Shapes.Hex(h) * 0.62f); HillHouses.Dusk = new Kit(); }
        /// Lamplight on a window after dark: it adds to what you see through the glass.
        static readonly Dictionary<Color, Material> hillShine = new Dictionary<Color, Material>(); static Material HillShine(Color c)
        {
            if (hillShine.TryGetValue(c, out var m) && m != null) return m; m = hillShine[c] = new Material(Shapes.Glow(Color.white)) { name = "Hill window light", renderQueue = 3001 }; Shapes.SetColor(m, c); m.SetOverrideTag("RenderType", "Transparent");
            foreach (var (key, v) in new[] { ("_Surface", 1f), ("_SrcBlend", 1), ("_DstBlend", 1), ("_ZWrite", 0) }) if (m.HasProperty(key)) m.SetFloat(key, v); return m;
        }
        /// A home on level ground in the hills: one of the five, unless it's one you can buy, which keeps the house it was sold with.
        static bool Hillside(West.Home h) => h.Hill && WestEstate.ForSale(h.At) == null && WestEstate.CourtAt(h.At) == null;
        public static int HillKindOf(West.Home h) => Hillside(h) ? HillKind(h.N) : -1;
        static int HillKind(int n) => n / 5 % HillHouses.Kinds; static float HillFlip(int n) => (n / 5 + n / 25) % 2 == 0 ? 1 : -1;
        /// Where its front door is, from the middle of its front.
        static Vector3 HillDoor(int n) { int q = HillKind(n); return V(HillFlip(n) * HillHouses.DoorX[q], 0, HillHouses.DoorZ[q]); }

        IEnumerator HillHouseSteps(West.Home h)
        {
            int n = h.N, kind = HillKind(n); float m = HillFlip(n); HillHousePaints(); var k = new Kit { Chart = true }; var lit = new Kit(); HillHouses.Build(k, lit, kind, n, m, (x, z) => 0, 0); var dusk = HillHouses.Dusk; HillHouses.Dusk = null; yield return null;
            void Stop(float x0, float x1, float z0, float z1, float top) { var r = Rect.MinMaxRect(Mathf.Min(m * x0, m * x1), z0, Mathf.Max(m * x0, m * x1), z1); Solids.Add(r); if (top > 2) { Roofs.Add((r, top)); Map.Add((r, Shapes.Hex("#EFE9DD"), 3)); } } void Thin(float x0, float z0, float x1, float z1) => Stop(Mathf.Min(x0, x1) - 0.05f, Mathf.Max(x0, x1) + 0.05f, Mathf.Min(z0, z1) - 0.05f, Mathf.Max(z0, z1) + 0.05f, 0);
            switch (kind)
            {
                case 0: Stop(-9.95f, 2.9f, -14.65f, -0.4f, 3.4f); Stop(2.9f, 10, -14.65f, -7.3f, 3.4f); foreach (float x in new[] { 9.9f, 6.4f }) Spot(V(m * x, 0, -0.03f), 0.08f); break;
                case 1: Stop(-8.6f, 8.6f, -12.65f, -0.55f, 5); foreach (int e in new[] { -1, 1 }) { Stop(e * 9.6f, e * 10.6f, -13.7f, 0.5f, 0.9f); Thin(e * 8.5f, -14, e * 8.5f, -12.6f); } Thin(-8.5f, -14, 8.5f, -14); break;
                case 2: Stop(-9.8f, 3.2f, -14, -0.4f, 8); Stop(3.2f, 10.2f, -12.5f, -1, 5); SolidRound(new Vector2(m * 2.8f, -1.4f), 2.1f, 2.1f); break;
                case 3: Stop(-9.5f, 9.5f, -12.5f, -0.6f, 6.6f); Thin(1.2f, -18.5f, 9.9f, -18.5f); Thin(9.9f, -18.5f, 9.9f, -12.6f); break;
                default: Stop(-10.1f, 10.1f, -14.65f, -0.4f, 4.5f); Thin(-9.9f, -17.3f, 9.9f, -17.3f); foreach (int e in new[] { -1, 1 }) Thin(e * 9.9f, -17.3f, e * 9.9f, -14.6f); break;
            }
            lit.Build(root, "House lights", false, true); LitAfterDark(dusk, root, "Windows after dark"); var up = Steps(k, root, "Hill house"); while (up.MoveNext()) yield return null;
        }

        /// What stands between such a house and the street: a garden wall of its own with a hedge behind, a steel gate slid open on the drive, a way in for people.
        static readonly string[] HillWall = { "ashlar", "timber", "stucco", "stucco", "brick" }, HillWallHex = { "#B9A78C", "#7E5A3A", "#EFE3CB", "#F4F2EC", "#A8654A" }; static readonly float[] HillWallTop = { 1.15f, 1.5f, 1.75f, 1.35f, 1.1f };
        static void HillWallBit(Kit k, int kind, Vector3 mid, float len, float yaw, float more)
        {
            var wall = Sf(HillWall[kind], HillWallHex[kind]); float top = HillWallTop[kind]; k.Block(wall, mid + Vector3.up * -0.5f, V(len + 0.02f, top + 0.5f + more, 0.28f), yaw); if (kind == 1) { for (float y = 0.25f; y < top; y += 0.28f) k.Block(Pt("#4A3424", 0.1f), mid + Vector3.up * (y + more), V(len + 0.02f, 0.025f, 0.3f), yaw); } else k.Block(kind == 2 ? Sf("rooftile", "#B8633F", 2) : Sf("concrete", "#DAD5C9"), mid + Vector3.up * (top + more), V(len + 0.04f, 0.09f, 0.42f), yaw);
        }
        static void HillGate(Kit k, Vector3 a, Vector3 b, float high)
        {
            var bar = Pt("#1E2124", 0.45f); var up = Vector3.up; foreach (float y in new[] { 0.12f, high * 0.55f, high }) k.Tube(bar, a + up * y, b + up * y, 0.035f, 5); int n = Mathf.Max(2, Mathf.RoundToInt((b - a).magnitude / 0.17f)); for (int i = 0; i <= n; i++) { var p = Vector3.Lerp(a, b, i / (float)n); k.Tube(bar, p + up * 0.1f, p + up * high, i % n == 0 ? 0.045f : 0.014f, i % n == 0 ? 6 : 4, false); }
        }

        IEnumerator HillGardenSteps(West.Home h)
        {
            int n = h.N, kind = HillKind(n); float m = HillFlip(n), gap = h.Gap, drive = HillHouses.DriveX[kind], door = HillHouses.DoorX[kind]; var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(Rect.MinMaxRect(-11.4f, -2, 11.4f, gap)); fronts.Pick = WestPick; string[] paves = { "#D8D2C6", "#C9B79C", "#CFC6B4", "#E4E1DA", "#C4B8A6" }; var pave = kind == 2 ? Sf("cobble", "#C9A98A") ?? Sf("slabs", "#C9A98A") : Sf("slabs", paves[kind]); var bed = Sf("gravel", n % 2 == 0 ? "#D9CBAE" : "#BFB7A6");
            k.Ground(pave, Rect.MinMaxRect(-10.9f, -2.2f, 10.9f, gap + 0.35f), 0.03f);
            // The wall, open where the drive and the front path go through.
            float d0 = drive - 3, d1 = drive + 3, p0 = door - 0.95f, p1 = door + 0.95f; float z = gap - 0.35f; var open = new List<(float a, float b)> { (d0, d1), (p0, p1) }; open.Sort((x, y) => x.a.CompareTo(y.a)); float at = -11.2f; open.Add((11.2f, 11.2f));
            foreach (var (a, b) in open) { if (a - at > 0.5f) { float mid = m * (at + a) / 2, len = a - at; HillWallBit(k, kind, V(mid, 0, z), len, 0, 0); Solids.Add(Rect.MinMaxRect(mid - len / 2, z - 0.17f, mid + len / 2, z + 0.17f)); if (len > 1.6f) { k.Ground(bed, Rect.MinMaxRect(mid - len / 2, z - 1.5f, mid + len / 2, z - 0.15f), 0.045f); k.Block(LeafMat(n % 2 == 0 ? "3F6E36" : "4F6E3C"), V(mid, 0, z - 0.62f), V(len - 0.1f, HillWallTop[kind] + 0.45f, 0.75f)); Solids.Add(Rect.MinMaxRect(mid - len / 2 + 0.05f, z - 1, mid + len / 2 - 0.05f, z - 0.17f)); } } at = Mathf.Max(at, b); }
            foreach (float x in new[] { d0, d1 }) if (Mathf.Abs(x) < 11.1f) { k.Block(Sf(HillWall[kind], HillWallHex[kind]), V(m * x, -0.3f, z), V(0.5f, 2.2f, 0.5f)); k.Block(Sf("concrete", "#DAD5C9"), V(m * x, 1.9f, z), V(0.62f, 0.1f, 0.62f)); lit.Box(Shapes.Glow(Shapes.Hex("#FFE0A8")), V(m * x, 2.12f, z), V(0.2f, 0.3f, 0.2f), 0, 0.5f, true, true); k.Box(Pt("#1E2124", 0.45f), V(m * x, 2.3f, z), V(0.28f, 0.04f, 0.28f), 0, 0.5f, true, true); Spot(V(m * x, 0, z), 0.26f); }
            yield return null;
            // A car on the drive, an olive or a palm, lamps along the path.
            if (n / 5 % 3 != 1) { string[] paint = { "#1F2226", "#E9E8E4", "#7A1B1F", "#23426B", "#8C8F92" }; float x = m * (drive + (kind == 0 ? -1.2f : 1.3f)), cz = kind == 0 ? -4.4f : 2.05f; ParkedCars.Put(ParkedCars.Any(n / 5), V(x, 0.04f, cz), n % 2 == 0 ? 180 : 0, paint[n / 5 % 5]); Solids.Add(new Rect(x - 0.95f, cz - 2.3f, 1.9f, 4.5f)); }
            { float x = m * (drive > 0 ? -8.6f : 8.6f); if (kind == 2 || n % 3 == 0) Palm(V(x, 0, 2.2f), 9 + n % 3); else StreetTree(V(x, 0, 2.2f), n); k.Disc(bed, V(x, 0.05f, 2.2f), 1.2f, 18); } for (int i = 0; i < 2; i++) foreach (int e in new[] { -1, 1 }) { var p = V(m * door + e * 0.95f, 0, 1.6f + i * 1.7f); k.Cyl(Pt("#2B2F33", 0.5f), p, 0.05f, 0.5f, 8); lit.Cyl(Shapes.Glow(Shapes.Hex("#FFE0A8")), p + Vector3.up * 0.42f, 0.055f, 0.07f, 8); }
            // Hedges down both sides, grass and a fire pit behind.
            foreach (int e in new[] { -1, 1 }) { for (float q = -26; q < gap - 1.6f; q += 2.4f) k.Block(LeafMat(n % 2 == 0 ? "3F6E36" : "4F6E3C"), V(e * 11.55f, -0.5f, q), V(0.6f, 2.5f + ((int)(q * 3) & 3) * 0.08f, 2.38f)); Solids.Add(Rect.MinMaxRect(e * 11.55f - 0.3f, -27.2f, e * 11.55f + 0.3f, gap - 1.6f + 0.9f)); }
            k.Ground(Sf("grass", "#86A350"), Rect.MinMaxRect(-11.2f, -27, 11.2f, -19), 0.03f); k.Ground(pave, Rect.MinMaxRect(-11.2f, -19, 11.2f, -2.2f), 0.02f); { var c = V(m * 4, 0, -22.6f); k.Cyl(Sf("ashlar", "#B9A78C"), c, 0.8f, 0.42f, 18); k.Cyl(Pt("#26292D", 0.2f), c + Vector3.up * 0.42f, 0.6f, 0.02f, 18); lit.Dome(Shapes.Glow(Shapes.Hex("#FF9A3C")), c + Vector3.up * 0.43f, 0.35f, 0.3f, 10, 4); SolidRound(new Vector2(c.x, c.z), 0.8f, 0.8f); } yield return null;
            fronts.Details.Add(d =>
            {
                var p = PenAt(d, Vector3.zero); Mailbox(p, m * (d0 - 0.75f), gap - 0.05f, new[] { "#2F6F86", "#C4562F", "#30343A", "#E8E2D2" }[n % 4]); string[] bloom = { "#C2347A", "#F0B03C", "#8E6CC8", "#F4F1E8", "#D9472F" };
                for (int i = 0; i < 6; i++) { float x = m * (drive > 0 ? -10.4f + i * 1.1f : 10.4f - i * 1.1f); if (Mathf.Abs(x - m * door) < 1.5f) continue; if (i % 2 == 0) Agave(p, x, 0.45f, 0.75f, n + i, 0.05f); else Shrub(p, x, 0.5f, 0.42f, "6F8F4A", bloom[(n / 5 + i) % 5], n + i, 0.05f); } for (int i = 0; i < 5; i++) Shrub(p, -9 + i * 4.4f, -26, 0.7f, i % 2 == 0 ? "4C7D3A" : "7E9A56", i % 2 == 0 ? bloom[(n + i) % 5] : null, n + i, 0.05f);
                foreach (int e in new[] { -1, 1 }) { d.Cyl(Sf("rooftile", "#B8633F"), V(m * door + e * 0.95f, 0.03f, HillHouses.DoorZ[kind] + 0.5f), 0.26f, 0.5f, 12, true, 0.5f, 0.34f); Shrub(p, m * door + e * 0.95f, HillHouses.DoorZ[kind] + 0.5f, 0.34f, "4C7D3A", n % 2 == 0 ? "#D9472F" : "#F4F1E8", n, 0.45f); }
            });
            var close = CloseFrontsSteps(fronts, k, lit, "Hill garden"); while (close.MoveNext()) yield return null;
        }

        /// One that hangs off the slope. Zero is the middle of its front at the street's height.
        IEnumerator HungHomeSteps(West.HungHome h)
        {
            HillHousePaints(); float m = (h.N + h.N / 3) % 2 == 0 ? 1 : -1; var k = new Kit { Chart = true }; var lit = new Kit(); int seed = h.N * 7 + h.Kind; float G(float x, float z) { var q = h.Out(x, z); return West.Ground(q.x, q.y) - h.At.y; }
            HillHouses.Build(k, lit, h.Kind, seed, m, G, h.Lift); var dusk = HillHouses.Dusk; HillHouses.Dusk = null; yield return null;
            // From the gate to the front: paving over the edge of the slope, as far out as the fence bends.
            var pave = Sf("slabs", seed % 2 == 0 ? "#D8D2C6" : "#CFC6B4"); var skirt = Sf("concrete", "#BDB7AB"); var line = new List<Vector2>(); for (float t = -15; t <= 15; t += 1) { var q = West.FenceOf(h.R, h.S + t, h.E); line.Add(h.In(q.x, q.y)); } if (line[0].x > line[line.Count - 1].x) line.Reverse();
            float F(float x) { for (int i = 0; i + 1 < line.Count; i++) if (line[i].x <= x && x <= line[i + 1].x) return Mathf.Lerp(line[i].y, line[i + 1].y, (x - line[i].x) / Mathf.Max(line[i + 1].x - line[i].x, 1e-3f)); return h.Reach; }
            for (int i = 0; i < 10; i++) { float a = -10.4f + i * 2.08f, b = a + 2.08f, fa = F(a), fb = F(b), ga = G(a, fa) + 0.03f, gb = G(b, fb) + 0.03f; k.Quad(pave, V(a, 0.03f, -0.5f), V(a, ga, fa), V(b, gb, fb), V(b, 0.03f, -0.5f), new Vector2(a, 0) / 2, new Vector2(a, fa) / 2, new Vector2(b, fb) / 2, new Vector2(b, 0) / 2); }
            foreach (float x in new[] { -10.4f, 10.4f }) { float f = F(x), low = Mathf.Min(G(x, -0.5f), G(x, f)) - 0.4f; k.Box(skirt, V(x, (low + 0.05f) / 2, (f - 0.5f) / 2), V(0.25f, Mathf.Max(0.2f, 0.05f - low), f + 0.5f)); k.Block(LeafMat("4C7D3A"), V(x + Mathf.Sign(x) * 0.5f, low, (f - 0.5f) / 2), V(0.8f, 1.5f - low, f + 0.3f)); }
            yield return null; lit.Build(root, "House lights", false, true); LitAfterDark(dusk, root, "Windows after dark"); var up = Steps(k, root, "Hung house"); while (up.MoveNext()) yield return null;
        }

        /// The stretch of fence in front of one of them is its own wall, with its gate: same line, same thing that stops you.
        static bool HungWall(Kit k, Vector2 p, Vector2 q, float y0, float y1, float yaw)
        {
            var c = (p + q) / 2; var h = West.HungNear(c.x, c.y, 0); if (h == null) return false; var l = h.In(c.x, c.y); if (l.y < 0.3f || Mathf.Abs(l.x) > 11.2f) return false; float m = (h.N + h.N / 3) % 2 == 0 ? 1 : -1, len = (q - p).magnitude, lo = Mathf.Min(y0, y1), hi = Mathf.Max(y0, y1); var mid = V(c.x, lo, c.y);
            float drive = m * HillHouses.DriveX[h.Kind]; if (h.Lift > 0.1f) drive = m * 5.6f; if (Mathf.Abs(l.x - drive) < 2.5f) { HillGate(k, V(p.x, y0, p.y), V(q.x, y1, q.y), 1.75f); foreach (var (e, y) in new[] { (p, y0), (q, y1) }) { var o = h.In(e.x, e.y); if (Mathf.Abs(o.x - drive) > 2.4f) { k.Block(Sf(HillWall[h.Kind], HillWallHex[h.Kind]), V(e.x, y - 0.4f, e.y), V(0.5f, 2.4f, 0.5f), yaw); k.Block(Sf("concrete", "#DAD5C9"), V(e.x, y + 2, e.y), V(0.62f, 0.1f, 0.62f), yaw); } } return true; }
            HillWallBit(k, h.Kind, mid, len, yaw, hi - lo); var back = h.Out(l.x, l.y - 0.65f); k.Block(LeafMat(h.N % 2 == 0 ? "3F6E36" : "5B8B45"), V(back.x, lo - 0.3f, back.y), V(len, HillWallTop[h.Kind] + hi - lo + 0.3f + (h.N % 3) * 0.25f, 0.8f), yaw); return true;
        }

        // ---------- From far away ----------

        readonly Dictionary<string, int> hillUp = new Dictionary<string, int>(), hillAll = new Dictionary<string, int>();
        static string HillRow(Vector3 at) => "hill homes " + Mathf.FloorToInt(at.x / 140) + "," + Mathf.FloorToInt(at.z / 140);
        void HillTwin(Parcel p, Vector3 at) { string row = HillRow(at); hillAll[row] = (hillAll.TryGetValue(row, out int had) ? had : 0) + 1; hillUp[row] = 0; bool was = false; p.Shown = (q, up) => { if (up == was) return; was = up; hillUp[row] += up ? 1 : -1; FarStands(row, hillUp[row] >= hillAll[row]); }; }
        IEnumerator HillFar(Transform holder)
        {
            WestStage = "far hills"; var kits = new Dictionary<string, Kit>(); void Far(Vector3 at, float turn, int kind, float m, float lift, float low)
            {
                string row = HillRow(at); if (!kits.TryGetValue(row, out var k)) kits[row] = k = new Kit { Chart = true }; var r = Quaternion.Euler(0, turn, 0); void B(string hex, float shine, float x0, float x1, float y0, float y1, float z0, float z1) => k.Block(Pt(hex, shine), at + r * V(m * (x0 + x1) / 2, y0 + lift, (z0 + z1) / 2), V(x1 - x0, y1 - y0, z1 - z0), turn);
                if (lift > 0.1f) B("#A89A86", 0.1f, -10.2f, 10.2f, -lift - 0.6f, -0.1f, -14.4f, -0.7f); string pane = "#3E5261";
                switch (kind)
                {
                    case 0: B("#CFCAC0", 0.1f, -10, 10, -0.3f, 0, -14.9f, -0.6f); B(pane, 0.85f, -9.7f, 9.7f, 0, 3, -14.4f, -1); B("#F3F1EA", 0.2f, -10.8f, 10.8f, 3.06f, 3.38f, -15.8f, 0.3f); break;
                    case 1: B(pane, 0.85f, -8.3f, 8.3f, 0, 4, -12.4f, -0.8f); B("#5A5048", 0.1f, -9.6f, 9.6f, 3.2f, 5, -13.4f, 0.3f); B("#5A5048", 0.1f, -6.5f, 6.5f, 5, 7.2f, -13.4f, 0.3f); break;
                    case 2: B("#EBD9B8", 0.1f, -9.6f, 9.8f, Mathf.Min(-0.3f, low), 6, -13.8f, -0.8f); B("#B8633F", 0.1f, -10, 3.4f, 6.1f, 7.6f, -11, -3.4f); B("#EBD9B8", 0.1f, 1.2f, 4.4f, 6, 8, -3, 0.2f); B("#B8633F", 0.1f, 1.6f, 4, 8, 9.2f, -2.6f, -0.2f); break;
                    case 3: B("#CFCAC0", 0.1f, -9.2f, 9.2f, Mathf.Min(-0.3f, low), 0, -12.3f, -0.9f); B(pane, 0.85f, -9.2f, 9.2f, 0, 3, -12.2f, -0.9f); B("#F3F1EA", 0.2f, -10.2f, 10.2f, 3.02f, 3.4f, -15.3f, 0.1f); B(pane, 0.85f, -9.2f, 3, 3.6f, 6.3f, -13.4f, -0.6f); B("#F3F1EA", 0.2f, -9.5f, 3.3f, 6.32f, 6.62f, -14.7f, 0.4f); break;
                    default: B(pane, 0.85f, -9.8f, 9.8f, 0, 2.9f, -14.2f, -0.7f); B("#8C877C", 0.1f, -11.2f, 11.2f, 3.05f, 3.6f, -16.2f, 0.8f); B("#8C877C", 0.1f, -6, 6, 3.6f, 4.5f, -16.2f, 0.8f); break;
                }
                if (low < -2.4f && kind != 2 && kind != 3) foreach (int e in new[] { -1, 1 }) B("#2B2E33", 0.3f, e * 8.5f - 0.2f, e * 8.5f + 0.2f, low, -0.3f, -14.2f, -13.8f);
            }
            foreach (var h in West.Homes) if (Hillside(h)) Far(h.At, h.Turn, HillKind(h.N), HillFlip(h.N), 0, -0.3f); foreach (var h in West.Hung) { var b = h.Out(0, -14); Far(h.At, h.Turn, h.Kind, (h.N + h.N / 3) % 2 == 0 ? 1 : -1, h.Lift, West.Ground(b.x, b.y) - h.At.y - h.Lift - 0.5f); }
            foreach (var kv in kits) { var steps = kv.Value.BuildSteps(holder, "Far hill homes", false, true); while (steps.MoveNext()) yield return null; westFar[kv.Key] = kv.Value.Built; }
        }
    }
}
