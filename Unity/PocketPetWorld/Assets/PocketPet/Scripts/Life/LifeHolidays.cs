using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Holidays by the real calendar. Main Street gets its lights and the shop doors get dressed; Maple Park gets a fair: huts with
    /// things to eat and give away round a lit tree at Christmas, a haunted house at Halloween, a cookout under the flag in July.
    /// All of it is built a piece at a time when you come near and thrown away when you leave.
    public partial class Life
    {
        static readonly Vector3 FairAt = new Vector3(-99.5f, 0, -19);
        Transform fair, dressed; Season.Day fairFor, dressedFor; IEnumerator fairMaking, dressMaking; readonly List<Rect> fairSolids = new List<Rect>(); readonly List<GameObject> fairHid = new List<GameObject>(), nightBulbs = new List<GameObject>(), dayBulbs = new List<GameObject>();
        readonly List<Fairgoer> fairgoers = new List<Fairgoer>(); readonly List<(Vector3 front, Vector3 hut)> huts = new List<(Vector3, Vector3)>(); float costumeClock, holidaySaid; bool bulbsOn;
        class Fairgoer { public Avatar A; public int At; public float Wait, Ang, Out; public bool Go; }

        static string HolidayName(Season.Day d) => d == Season.Day.Christmas ? "The Christmas market" : d == Season.Day.Halloween ? "The haunted house" : d == Season.Day.July4 ? "The July 4 cookout" : "";
        bool FairOpen(float hour) => fairFor == Season.Day.Halloween ? hour >= 11 && hour < 24 : hour >= 10 && hour < (Season.NewYearsEve ? 24 : 22);
        Vector3 F(float x, float z, float y = 0) => FairAt + new Vector3(x, y, z);

        void HolidayTick(float hour, Vector3 cam)
        {
            var day = Season.Dressed; float street = Flat(cam - new Vector3(30, 0, -62)).magnitude, park = Flat(cam - FairAt).magnitude; float lit = Season.Sun(hour);
            // Main Street.
            if (dressed != null && (dressedFor != day || street > 420)) { dressMaking = null; Destroy(dressed.gameObject); dressed = null; nightBulbs.Clear(); dayBulbs.Clear(); }
            if (dressed == null && day != Season.Day.None && street < 340) { dressedFor = day; dressed = new GameObject("Holiday street").transform; dressed.SetParent(Town.transform, false); dressMaking = DressStreet(day); }
            if (dressMaking != null && !dressMaking.MoveNext()) { dressMaking = null; bulbsOn = !bulbsOn; }
            bool on = !dimTown && (lit < 7.6f || lit > 17.4f || Weather.Mist > 0.4f || Weather.Snow > 0.4f); if (on != bulbsOn && dressMaking == null) { bulbsOn = on; foreach (var b in nightBulbs) if (b != null) b.SetActive(on); foreach (var b in dayBulbs) if (b != null) b.SetActive(!on); }
            // The park.
            bool wants = day == Season.Day.Christmas || day == Season.Day.Halloween || day == Season.Day.July4;
            if (fair != null && (fairFor != day || park > 330 && fairMaking == null)) ClearFair();
            if (fair == null && wants && park < 240) { fairFor = day; fair = new GameObject(HolidayName(day)).transform; fair.SetParent(Town.transform, false); fairMaking = MakeFair(day); }
            if (fairMaking != null) { if (!fairMaking.MoveNext()) fairMaking = null; } else if (fair != null) { FairTick(hour, park); if (haunt != null) HauntTick(); }
            if ((costumeClock -= Time.deltaTime) <= 0) { costumeClock = 1; DressPeople(hour); }
            NewYearTick(hour); BayShow(); TreatersTick(hour); BirthdayTick(hour);
            if (wants && !Shooting && holidaySaid != Season.Now.DayOfYear && hour > 9 && hour < 20 && !Hud.Busy && Save.First("holiday-" + day + Season.Now.Year)) { holidaySaid = Season.Now.DayOfYear; Notify("holiday", "Maple City", day == Season.Day.Christmas ? "The Christmas market is open in Maple Park. The tree's lit, the cocoa's hot." : day == Season.Day.Halloween ? "The haunted house is up in Maple Park. Enter if you dare. Exit if you can." : "The July 4 cookout is on in Maple Park. Fireworks over the bay at 9 PM.", "Show me", () => SetWaypoint(F(7, -7), HolidayName(day)), 7); }
        }

        void ClearFair()
        {
            fairMaking = null; foreach (var r in fairSolids) { Town.Solids.Remove(r); Car.Solids.Remove(r); } fairSolids.Clear(); foreach (var g in fairHid) if (g != null) g.SetActive(true); fairHid.Clear(); fairgoers.Clear(); huts.Clear(); haunt = null; nyBall = null; nyWords.Clear(); if (fair != null) Destroy(fair.gameObject); fair = null;
        }
        void FairSolid(Vector3 c, float w, float d) { var r = new Rect(c.x - w / 2, c.z - d / 2, w, d); fairSolids.Add(r); Town.Solids.Add(r); }

        // ---------- Main Street ----------

        static readonly float[] StreetSpans = { -38, -27.5f, -17, -6, 5, 16, 28, 47, 58, 69, 97, 104 };

        IEnumerator DressStreet(Season.Day day)
        {
            var wire = Mt("#1B1C1F", 0.2f); string[] tones = day == Season.Day.Christmas ? new[] { "#FFD48A", "#FFD48A", "#FFE3B0" } : day == Season.Day.Halloween ? new[] { "#FF8A1F", "#FF8A1F", "#9A4DFF" } : day == Season.Day.July4 ? new[] { "#FF4B4B", "#FFFFFF", "#5C8DFF" } : day == Season.Day.Valentine ? new[] { "#FF7DA6", "#FFC2D4", "#FF4F7B" } : new[] { "#FFE3B0" };
            for (int s = 0; s < StreetSpans.Length; s++)
            {
                // A line of bulbs from roof to roof, hanging a little, with something in the middle of it.
                float x = StreetSpans[s]; const int N = 26; Vector3 P(float t) => new Vector3(x + (t - 0.5f) * 1.6f * (s % 2 * 2 - 1), 6.75f - Mathf.Sin(t * Mathf.PI) * 0.95f, Mathf.Lerp(-55.35f, -68.65f, t));
                Kit k = new Kit { Chart = true }, a = new Kit { Chart = true }, b = new Kit { Chart = true };
                for (int i = 0; i < N; i++) { k.Tube(wire, P(i / (float)N), P((i + 1) / (float)N), 0.011f, 4, false); if (i == 0) continue; var p = P(i / (float)N); k.Tube(wire, p, p - Vector3.up * 0.06f, 0.016f, 5); string hex = tones[i % tones.Length]; Bulb(a, Shapes.Glow(Shapes.Hex(hex)), p - Vector3.up * 0.105f, 0.048f); Bulb(b, Mt(Pale(hex), 0.75f), p - Vector3.up * 0.105f, 0.048f); }
                Middle(day, k, a, b, P(0.5f) + Vector3.down * 0.12f, s); k.Build(dressed, "Line", false, true); nightBulbs.Add(a.Build(dressed, "Bulbs lit", false, true)); dayBulbs.Add(b.Build(dressed, "Bulbs", false, true)); nightBulbs[nightBulbs.Count - 1].SetActive(bulbsOn); dayBulbs[dayBulbs.Count - 1].SetActive(!bulbsOn); yield return null;
            }
            // Something on either side of every shop door.
            var doors = Town.MainDoorsAt(); for (int i = 0; i < doors.Count; i++) { var (at, north) = doors[i]; foreach (int e in new[] { -1, 1 }) DoorPiece(day, at + new Vector3(e * (i % 3 == 2 ? 2.2f : 1.62f), 0, north ? -0.42f : 0.42f), north ? 180 : 0, i * 2 + (e + 1) / 2); if (i % 2 == 1) yield return null; }
        }

        static string Pale(string hex) { var c = Color.Lerp(Shapes.Hex(hex), new Color(0.62f, 0.60f, 0.56f), 0.45f); return "#" + ColorUtility.ToHtmlStringRGB(c); }
        static void Bulb(Kit k, Material m, Vector3 c, float r) { k.Tube(m, c + Vector3.up * r, c, r * 0.45f, 7, false, r); k.Tube(m, c, c - Vector3.up * r * 0.95f, r, 7, true, r * 0.35f); }
        static void Orb(Kit k, Material m, Vector3 c, float r, int sides = 12, float tall = 1) { var g = new Vector3[7, sides + 1]; for (int i = 0; i < 7; i++) for (int j = 0; j <= sides; j++) { float a = (i / 6f - 0.5f) * Mathf.PI, o = j * Mathf.PI * 2 / sides; g[i, j] = c + new Vector3(Mathf.Cos(o) * Mathf.Cos(a) * r, Mathf.Sin(a) * r * tall, Mathf.Sin(o) * Mathf.Cos(a) * r); } Costume.Skin(k, g, (x, y) => m); }
        /// A flat shape with some thickness, standing in the plane that faces along the street.
        static void Cut(Kit k, Material m, Vector3 c, Vector2[] line, float thick, float yaw)
        {
            var q = Quaternion.Euler(0, yaw, 0); Vector3 W(Vector2 p, float z) => c + q * new Vector3(p.x, p.y, z); var mid = Vector2.zero; float turn = 0; for (int i = 0; i < line.Length; i++) { var p = line[i]; var n = line[(i + 1) % line.Length]; turn += p.x * n.y - n.x * p.y; mid += p; } mid /= line.Length; if (turn > 0) System.Array.Reverse(line);
            for (int i = 0; i < line.Length; i++) { var p = line[i]; var n = line[(i + 1) % line.Length]; k.Tri(m, W(mid, -thick), W(p, -thick), W(n, -thick), Vector2.zero, Vector2.zero, Vector2.zero); k.Tri(m, W(mid, thick), W(n, thick), W(p, thick), Vector2.zero, Vector2.zero, Vector2.zero); k.Quad(m, W(p, thick), W(n, thick), W(n, -thick), W(p, -thick), Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero); }
        }
        static Vector2[] StarLine(float r, float inner = 0.42f, int points = 5) { var l = new Vector2[points * 2]; for (int i = 0; i < l.Length; i++) { float a = i * Mathf.PI / points; l[i] = new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * (i % 2 == 0 ? r : r * inner); } return l; }
        static Vector2[] HeartLine(float r) { var l = new Vector2[28]; for (int i = 0; i < 28; i++) { float t = i * Mathf.PI * 2 / 28, s = Mathf.Sin(t); l[i] = new Vector2(16 * s * s * s, 13 * Mathf.Cos(t) - 5 * Mathf.Cos(2 * t) - 2 * Mathf.Cos(3 * t) - Mathf.Cos(4 * t)) * r / 17; } return l; }
        static Vector2[] BatLine(float r) { var p = new[] { (0f, 0.16f), (0.07f, 0.30f), (0.10f, 0.17f), (0.30f, 0.26f), (0.62f, 0.34f), (1f, 0.20f), (0.80f, 0.02f), (0.62f, 0.10f), (0.46f, -0.10f), (0.28f, 0.02f), (0.10f, -0.22f), (0f, -0.12f) }; var l = new List<Vector2>(); foreach (var (x, y) in p) l.Add(new Vector2(x, y) * r); for (int i = p.Length - 2; i > 0; i--) l.Add(new Vector2(-p[i].Item1, p[i].Item2) * r); return l.ToArray(); }

        void Middle(Season.Day day, Kit k, Kit lit, Kit dull, Vector3 at, int s)
        {
            var wire = Mt("#1B1C1F", 0.2f); k.Tube(wire, at, at - Vector3.up * 0.25f, 0.008f, 4); var c = at - Vector3.up * 0.85f;
            void Both(string hex, Vector2[] line, float thick) { Cut(lit, Shapes.Glow(Shapes.Hex(hex)), c, (Vector2[])line.Clone(), thick, 90); Cut(dull, Mt(Pale(hex), 0.6f), c, (Vector2[])line.Clone(), thick, 90); }
            switch (day)
            {
                case Season.Day.Christmas: Both("#FFE2A6", StarLine(0.62f, s % 2 == 0 ? 0.36f : 0.22f, s % 2 == 0 ? 5 : 8), 0.03f); for (int i = 0; i < 9; i++) { float a = i * Mathf.PI * 2 / 9; Orb(k, Mt(i % 2 == 0 ? "#B3202A" : "#C89B3C", 0.8f), c + new Vector3(0, Mathf.Cos(a) * 0.74f, Mathf.Sin(a) * 0.74f), 0.06f, 10); } break;
                case Season.Day.Halloween: if (s % 2 == 0) for (int i = 0; i < 3; i++) Cut(k, Mt("#121015", 0.2f), c + new Vector3(i * 0.3f - 0.3f, i * 0.42f - 0.35f, i * 0.9f - 0.9f), BatLine(0.62f), 0.012f, 90 + i * 24 - 24); else { Both("#FF9A2B", MoonLine(0.6f), 0.03f); Cut(k, Mt("#121015", 0.2f), c + new Vector3(0, 0, 0.55f), BatLine(0.42f), 0.012f, 90); } break;
                case Season.Day.July4: Both(s % 3 == 0 ? "#FF5A5A" : s % 3 == 1 ? "#FFFFFF" : "#6E97FF", StarLine(0.6f), 0.03f); break;
                case Season.Day.Valentine: Both(s % 2 == 0 ? "#FF5B86" : "#FF9DB8", HeartLine(0.58f), 0.03f); break;
            }
            static Vector2[] MoonLine(float r) { var l = new List<Vector2>(); for (int i = 0; i <= 14; i++) { float a = Mathf.Lerp(-2.0f, 2.0f, i / 14f); l.Add(new Vector2(-Mathf.Cos(a), Mathf.Sin(a)) * r); } for (int i = 13; i > 0; i--) { float a = Mathf.Lerp(-2.0f, 2.0f, i / 14f); l.Add(new Vector2(-Mathf.Cos(a) * 0.62f + 0.16f, Mathf.Sin(a) * 0.93f) * r); } return l.ToArray(); }
        }

        void DoorPiece(Season.Day day, Vector3 at, float yaw, int seed)
        {
            at.y = Town.GroundY(at.x, at.z, 0.3f); var root = new GameObject("By the door").transform; root.SetParent(dressed, false); root.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); var rng = new System.Random(seed * 71 + 5); float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            if (day == Season.Day.Christmas)
            {
                Kit lit = new Kit { Chart = true }, dull = new Kit { Chart = true };
                FolkKit(root, "Little tree", k => { k.Cyl(Mt("#7A2D22", 0.35f), Vector3.zero, 0.15f, 0.26f, 16, true, 0.5f, 0.19f); k.Disc(Mt("#3A2A1E", 0.1f), Vector3.up * 0.262f, 0.18f, 14); k.Tube(Mt("#5B4029", 0.15f), Vector3.up * 0.25f, Vector3.up * 0.42f, 0.03f, 8); Needles(k, Vector3.up * 0.36f, 0.40f, 1.05f, 6, rng); Orb(k, Mt("#E2B84A", 0.85f), Vector3.up * 1.45f, 0.045f); k.Box(Mt("#B3202A", 0.5f), new Vector3(0, 0.15f, 0.175f), new Vector3(0.13f, 0.06f, 0.02f), 0, 0.5f, true, true); });
                for (int i = 0; i < 34; i++) { float t = i / 34f, a = i * 2.399f, r = 0.40f * (1 - t) + 0.02f; var p = new Vector3(Mathf.Cos(a) * r, 0.42f + t * 0.98f, Mathf.Sin(a) * r); Orb(lit, Shapes.Glow(Shapes.Hex("#FFD48A")), p, 0.014f, 5); Orb(dull, Mt("#BDB29C", 0.7f), p, 0.014f, 5); }
                nightBulbs.Add(lit.Build(root, "Lit", false, true)); dayBulbs.Add(dull.Build(root, "Unlit", false, true)); nightBulbs[nightBulbs.Count - 1].SetActive(bulbsOn); dayBulbs[dayBulbs.Count - 1].SetActive(!bulbsOn);
            }
            else if (day == Season.Day.Halloween)
            {
                int n = 1 + seed % 3; FolkKit(root, "Pumpkins", k => { for (int i = 0; i < n; i++) Pumpkin(k, new Vector3(i == 0 ? 0 : i == 1 ? 0.30f : -0.24f, 0, i == 0 ? 0 : 0.12f), i == 0 ? R(0.19f, 0.24f) : R(0.10f, 0.15f), R(-20, 20), i == 0, i == 0 ? R(0.85f, 1.05f) : R(0.7f, 0.9f)); });
                if (seed % 4 == 1) FolkKit(root, "Corn", k => { for (int i = 0; i < 16; i++) { float a = R(0, 6.28f), r = R(0.02f, 0.12f); var p = new Vector3(Mathf.Cos(a) * r - 0.05f, 0, Mathf.Sin(a) * r - 0.22f); var q = p + new Vector3(Mathf.Cos(a) * R(0.05f, 0.25f), R(1.3f, 1.75f), Mathf.Sin(a) * 0.1f); k.Tube(Mt("#B59A56", 0.12f), p, q, 0.012f, 5, false, 0.005f); for (int l = 0; l < 3; l++) { var m = Vector3.Lerp(p, q, 0.35f + l * 0.2f); var o = m + new Vector3(R(-0.22f, 0.22f), R(-0.05f, 0.12f), R(-0.12f, 0.12f)); var side = Vector3.Cross(o - m, Vector3.up).normalized * 0.018f; k.Tri(Mt("#C7AD66", 0.1f), m - side, m + side, o, Vector2.zero, Vector2.zero, Vector2.zero); k.Tri(Mt("#C7AD66", 0.1f), m + side, m - side, o, Vector2.zero, Vector2.zero, Vector2.zero); } } });
            }
            else if (day == Season.Day.July4) FolkKit(root, "Planter flags", k => { Planter(k); for (int i = 0; i < 5; i++) { var p = new Vector3(R(-0.13f, 0.13f), 0.34f, R(-0.1f, 0.1f)); LittleFlag(k, p, p + new Vector3(p.x * 0.8f, 0.55f, p.z * 0.5f), 0.26f, R(-25, 25)); } });
            else FolkKit(root, "Roses", k => { Planter(k); string[] c = day == Season.Day.Valentine ? new[] { "#C21F3A", "#E0486A", "#F3A9BC" } : new[] { "#E8E2D2", "#C9B06B" }; for (int i = 0; i < 26; i++) { float a = i * 2.399f, r = 0.17f * Mathf.Sqrt(i / 26f); var p = new Vector3(Mathf.Cos(a) * r, 0.34f, Mathf.Sin(a) * r); var q = p + new Vector3(p.x * 0.7f, 0.30f - r * 0.6f, p.z * 0.7f); k.Tube(Mt("#3E6B3A", 0.2f), p, q, 0.005f, 4, false); Orb(k, Mt(c[i % c.Length], 0.3f), q, 0.034f, 7, 0.85f); } });
            void Planter(Kit k) { k.Cyl(Mt("#54585E", 0.3f), Vector3.zero, 0.17f, 0.33f, 18, true, 0.5f, 0.22f); k.Disc(Mt("#33261B", 0.1f), Vector3.up * 0.333f, 0.205f, 16); }
        }

        /// Needles in layers, drooping a little, no two layers alike.
        static void Needles(Kit k, Vector3 foot, float wide, float tall, int layers, System.Random rng)
        {
            string[] green = { "#24452F", "#2C5237", "#1E3B28" };
            for (int l = 0; l < layers; l++)
            {
                float t = l / (float)layers, y = tall * t, r = wide * (1 - t * 0.92f), h = tall / layers * 1.9f; int N = 26;
                for (int i = 0; i < N; i++) { float a = (i + (float)rng.NextDouble() * 0.6f) * Mathf.PI * 2 / N, w = Mathf.PI / N * 1.5f, reach = r * (0.82f + 0.3f * (float)rng.NextDouble()); var m = Mt(green[(i + l) % 3], 0.12f); var top = foot + Vector3.up * Mathf.Min(tall * 1.03f, y + h); var tip = foot + new Vector3(Mathf.Cos(a) * reach, y - 0.03f * wide, Mathf.Sin(a) * reach); var b0 = foot + new Vector3(Mathf.Cos(a - w) * reach * 0.72f, y + h * 0.22f, Mathf.Sin(a - w) * reach * 0.72f); var b1 = foot + new Vector3(Mathf.Cos(a + w) * reach * 0.72f, y + h * 0.22f, Mathf.Sin(a + w) * reach * 0.72f); void Two(Vector3 p, Vector3 q, Vector3 s) { k.Tri(m, p, q, s, Vector2.zero, Vector2.zero, Vector2.zero); k.Tri(m, p, s, q, Vector2.zero, Vector2.zero, Vector2.zero); } Two(top, b0, b1); Two(b0, tip, b1); }
            }
        }

        static void Pumpkin(Kit k, Vector3 foot, float r, float yaw, bool face, float flat = 0.9f)
        {
            var rind = Mt("#D4661B", 0.45f); var lit = Shapes.Glow(Shapes.Hex("#FFB638")); const int N = 40, U = 14; var g = new Vector3[U + 1, N + 1]; var q = Quaternion.Euler(0, yaw, 0);
            for (int i = 0; i <= U; i++) for (int j = 0; j <= N; j++) { float a = (i / (float)U - 0.5f) * Mathf.PI * 0.97f, o = j * Mathf.PI * 2 / N, rib = 1 - 0.07f * Mathf.Pow(Mathf.Abs(Mathf.Cos(o * 5)), 6), c = Mathf.Pow(Mathf.Cos(a), 0.7f); g[i, j] = foot + q * new Vector3(Mathf.Sin(o) * c * r * rib, (Mathf.Sin(a) + 0.97f) * r * 0.86f * flat, Mathf.Cos(o) * c * r * rib); }
            bool Hole(int i, int j) { if (!face) return false; int x = j > N / 2 ? N - j - 1 : j; return i == 9 && x >= 1 && x <= 3 || i == 10 && x == 2 || i == 7 && x == 0 || i == 5 && x <= 5 && x != 1 && x != 4 || i == 4 && x <= 4 && x != 2; } Costume.Skin(k, g, (i, j) => Hole(i, j) ? lit : rind);
            var top = foot + Vector3.up * r * 1.62f * flat; k.Tube(Mt("#5E6B2E", 0.2f), top - Vector3.up * r * 0.1f, top + q * new Vector3(r * 0.10f, r * 0.34f, 0), r * 0.13f, 7, true, r * 0.09f);
        }

        /// Stars and stripes on a stick, with a ripple in it. The pole runs from a to b and the cloth hangs off its top.
        static void LittleFlag(Kit k, Vector3 a, Vector3 b, float w, float yaw)
        {
            k.Tube(Mt("#C8A768", 0.35f), a, b, w * 0.02f, 6); Orb(k, Mt("#D9B03A", 0.8f), b, w * 0.045f, 7); float h = w * 0.62f; var q = Quaternion.Euler(0, yaw, 0); const int X = 14, Y = 13; Vector3 P(int x, int y, float s) { float u = x / (float)X; return b + q * new Vector3(u * w, -h * y / Y - 0.03f * w * u, Mathf.Sin(u * 7.5f) * w * 0.045f * u + s); }
            for (int x = 0; x < X; x++) for (int y = 0; y < Y; y++) { bool blue = x < 6 && y < 7; var m = Mt(blue ? ((x + y) % 2 == 0 && x > 0 && y > 0 && x < 6 && y < 7 ? "#5A6FA8" : "#22336B") : y % 2 == 0 ? "#B32232" : "#F4F2EC", 0.2f); float s = 0.0015f; k.Quad(m, P(x, y, -s), P(x + 1, y, -s), P(x + 1, y + 1, -s), P(x, y + 1, -s), Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero); k.Quad(m, P(x, y + 1, s), P(x + 1, y + 1, s), P(x + 1, y, s), P(x, y, s), Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero); }
        }

        // ---------- What people have on ----------

        void DressPeople(float hour)
        {
            if (Traffic?.Crowd == null) return; var day = Season.Dressed;
            foreach (var p in Traffic.Crowd.Within(You.transform.position, 60))
            {
                if (p.Body == null || p.Body.A == null) continue; int h = Mathf.Abs((p.Who != null ? p.Who.Index * 7919 : p.Body.A.name.GetHashCode()) + Season.Now.DayOfYear * 31) % 100; var k = Costume.Kind.None; bool duty = p.Who != null && p.Who.On != Local.Duty.None && p.Who.OnRounds(Save.day, Save.minute);
                if (duty) { }
                else if (Season.HalloweenNight && hour > 15) k = h < 9 ? Costume.Kind.Witch : h < 15 ? Costume.Kind.Pumpkin : h < 22 ? Costume.Kind.Horns : h < 29 ? Costume.Kind.Bunny : h < 35 ? Costume.Kind.TopHat : h < 41 ? Costume.Kind.Ghost : h < 47 ? Costume.Kind.Skull : Costume.Kind.None;
                else if (Season.NewYearsEve && (hour > 19 || hour < 2)) k = h < 38 ? Costume.Kind.Party : h < 46 ? Costume.Kind.TopHat : Costume.Kind.None;
                else if (day == Season.Day.Christmas) k = h < 13 ? Costume.Kind.Santa : h < 16 ? Costume.Kind.Elf : Costume.Kind.None;
                else if (Season.July4) k = h < 9 ? Costume.Kind.UncleSam : Costume.Kind.None;
                Costume.On(p.Body.A, k);
            }
        }
    }
}
