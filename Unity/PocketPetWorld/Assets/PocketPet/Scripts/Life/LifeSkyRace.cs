using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Races in the air: rings of salt lamps over the coast, between the towers, round the mountains and all the way across the
    /// map. You race the clock for a medal, the light of your own best round, whoever flies with you, and a friend in the same town.
    public partial class Life
    {
        class SkyCourse { public string Name, Icon, Sub; public float Wide, Pace; public Func<List<Vector3>> Way; public List<Vector3> Made; }
        static List<Vector3> P3(params float[] f) { var l = new List<Vector3>(); for (int i = 0; i + 2 < f.Length; i += 3) l.Add(new Vector3(f[i], f[i + 1], f[i + 2])); return l; }

        static readonly SkyCourse[] Courses =
        {
            new SkyCourse { Name = "Boots wet", Icon = "beach-with-umbrella", Sub = "Along the coast, under the gulls", Wide = 8.5f, Pace = 1, Way = () => P3(-240, 22, -780, -150, 14, -850, -40, 10, -900, 80, 22, -935, 200, 44, -915, 318, 24, -910, 430, 12, -885, 530, 46, -930, 480, 104, -1030, 350, 70, -1090, 190, 26, -1065, 30, 10, -1010, -110, 30, -950, -220, 34, -850) },
            new SkyCourse { Name = "Between the towers", Icon = "cityscape", Sub = "Up one avenue and down the next", Wide = 5.5f, Pace = 0.74f, Way = () => P3(410, 74, -440, 410, 36, -350, 410, 26, -255, 410, 26, -150, 410, 34, -60, 500, 38, -60, 590, 34, -60, 590, 24, -160, 590, 30, -260, 530, 32, -260, 470, 34, -260, 470, 30, -150, 470, 54, -40, 440, 120, 70) },
            new SkyCourse { Name = "Thin air", Icon = "snow-capped-mountain", Sub = "Round Pinecrest, along the ridges", Wide = 9.5f, Pace = 0.94f, Way = () => { var l = new List<Vector3>(); for (int i = 0; i < 14; i++) { float a = (-90 + i * 360f / 14) * Mathf.Deg2Rad; l.Add(new Vector3(-1290 + Mathf.Cos(a) * 330, 26 + i % 3 * 16, 120 + Mathf.Sin(a) * 400)); } return l; } },
            new SkyCourse { Name = "The long way round", Icon = "world-map", Sub = "The whole map in one go", Wide = 14, Pace = 1.14f, Way = () => P3(-280, 60, -760, 60, 80, -800, 380, 110, -620, 660, 130, -400, 819, 60, -180, 819, 50, 160, 1080, 120, 520, 1500, 90, 900, 1728, 40, 1300, 1500, 130, 1700, 900, 150, 1500, 380, 120, 1000, -100, 120, 620, -330, 100, 160, -420, 90, -320, -330, 60, -680) },
        };
        static readonly (string name, Color c, float mph)[] SkyMedals = { ("Gold", new Color(1, 0.78f, 0.25f), 160), ("Silver", new Color(0.82f, 0.86f, 0.9f), 128), ("Bronze", new Color(0.8f, 0.5f, 0.28f), 96) };
        static Wing RaceWing(int i) { var c = Courses[Mathf.Clamp(i, 0, Courses.Length - 1)]; return new Wing { Name = c.Name, Icon = c.Icon, Sub = c.Sub, End = "" }; }

        /// Where the rings hang: over the ground, over the roofs unless it's meant to go between them, and never a climb nobody could make.
        List<Vector3> CourseWay(int i)
        {
            var c = Courses[i]; if (c.Made != null) return c.Made; var l = c.Way(); for (int j = 0; j < l.Count; j++) { var p = l[j]; float low = FlyFloor(p); foreach (var (x, z) in new[] { (14f, 0f), (-14f, 0f), (0f, 14f), (0f, -14f) }) low = Mathf.Max(low, FlyFloor(p + new Vector3(x, 0, z))); p.y = Mathf.Max(i == 2 ? low + p.y : p.y, low + c.Wide + 3); l[j] = p; }
            for (int pass = 0; pass < 2 * l.Count; pass++) for (int j = 0; j < l.Count; j++) { var p = l[j]; foreach (var q in new[] { l[(j + 1) % l.Count], l[(j + l.Count - 1) % l.Count] }) p.y = Mathf.Max(p.y, q.y - Flat(q - p).magnitude * 0.62f); l[j] = p; }
            for (int j = 0; j < l.Count; j++) l[j] = OpenAir(l[j], c.Wide + 0.5f, j > 0 ? l[j - 1] : (Vector3?)null); return c.Made = l;
        }

        /// The nearest place where the whole ring hangs in the open and the way to it from the last one is wide enough to fly.
        Vector3 OpenAir(Vector3 p, float wide, Vector3? from)
        {
            var near = new List<(Rect r, float up)>(); foreach (var (r, up) in Town.Roofs) { var b = r; b.xMin -= 50; b.xMax += 50; b.yMin -= 50; b.yMax += 50; if (b.Contains(new Vector2(p.x, p.z)) || from is Vector3 a && b.Overlaps(Rect.MinMaxRect(Mathf.Min(a.x, p.x), Mathf.Min(a.z, p.z), Mathf.Max(a.x, p.x), Mathf.Max(a.z, p.z)))) near.Add((r, up)); }
            bool Free(Vector3 q, float w) { foreach (var (r, up) in near) if (q.y - w < up + 1 && q.x > r.xMin - w && q.x < r.xMax + w && q.z > r.yMin - w && q.z < r.yMax + w) return false; return true; }
            bool Good(Vector3 q) { if (!Free(q, wide)) return false; if (from is Vector3 a) { int n = Mathf.CeilToInt((q - a).magnitude / 3); for (int i = 1; i < n; i++) if (!Free(Vector3.Lerp(a, q, i / (float)n), 2.5f)) return false; } return true; }
            if (Good(p)) return p; for (int up = 0; up < 5; up++) for (int r = up == 0 ? 2 : 0; r <= 30; r += 2) for (int k = 0; k < (r == 0 ? 1 : 16); k++) { var q = p + Quaternion.Euler(0, k * 22.5f, 0) * Vector3.forward * r + Vector3.up * up * 9; if (Good(q)) return q; }
            return p;
        }
        static float WayLong(List<Vector3> l) { float s = 0; for (int i = 1; i < l.Count; i++) s += (l[i] - l[i - 1]).magnitude; return s; }
        float MedalTime(int course, int medal) => WayLong(CourseWay(course)) / (SkyMedals[medal].mph / SuitFlight.ToMph * Courses[course].Pace);
        int MedalFor(int course, float time) { for (int i = 0; i < 3; i++) if (time > 0 && time <= MedalTime(course, i)) return i; return -1; }
        float LapOf(int course) { foreach (var s in Save.suits.laps) if (s.StartsWith(course + "|")) return Pf(s.Substring(s.IndexOf('|') + 1)); return 0; }
        static string Clock_(float t) => Mathf.FloorToInt(t / 60) + ":" + (t % 60).ToString("00.0", CultureInfo.InvariantCulture);

        // ---------- Choosing one ----------

        PartCarousel races; static readonly Sprite[] courseArt = new Sprite[4];

        /// The shape of it from above: a glowing line, a dot for every ring, a big one where it begins.
        Sprite CourseArt(int i)
        {
            if (courseArt[i] != null) return courseArt[i]; const int N = 256; var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { name = "Course", wrapMode = TextureWrapMode.Clamp }; var px = new Color[N * N]; var l = CourseWay(i); float x0 = 1e9f, x1 = -1e9f, z0 = 1e9f, z1 = -1e9f; foreach (var p in l) { x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x); z0 = Mathf.Min(z0, p.z); z1 = Mathf.Max(z1, p.z); } float big = Mathf.Max(x1 - x0, z1 - z0) / (N - 60);
            Vector2 At_(Vector3 p) => new Vector2(N / 2 + (p.x - (x0 + x1) / 2) / big, N / 2 + (p.z - (z0 + z1) / 2) / big); void Dot(Vector2 c, float r, Color col) { for (int y = Mathf.Max(0, (int)(c.y - r - 1)); y <= Mathf.Min(N - 1, c.y + r + 1); y++) for (int x = Mathf.Max(0, (int)(c.x - r - 1)); x <= Mathf.Min(N - 1, c.x + r + 1); x++) { float a = Mathf.Clamp01(r - (new Vector2(x, y) - c).magnitude + 0.5f) * col.a; ref var q = ref px[y * N + x]; float o = a + q.a * (1 - a); if (o > 0) q = new Color((col.r * a + q.r * q.a * (1 - a)) / o, (col.g * a + q.g * q.a * (1 - a)) / o, (col.b * a + q.b * q.a * (1 - a)) / o, o); } }
            for (int j = 0; j < l.Count - 1; j++) for (float s = 0; s < 1; s += 0.012f) Dot(At_(Spline(l, j + s)), 6.5f, new Color(1, 0.55f, 0.2f, 0.16f)); for (int j = 0; j < l.Count - 1; j++) for (float s = 0; s < 1; s += 0.012f) Dot(At_(Spline(l, j + s)), 2.4f, new Color(1, 0.72f, 0.4f, 1)); for (int j = 0; j < l.Count; j++) Dot(At_(l[j]), j == 0 ? 11 : 6, j == 0 ? new Color(0.45f, 0.95f, 0.75f) : Color.white);
            t.SetPixels(px); t.Apply(false, true); return courseArt[i] = Sprite.Create(t, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100);
        }

        static Vector3 Spline(List<Vector3> l, float at)
        {
            int i = Mathf.Clamp(Mathf.FloorToInt(at), 0, l.Count - 2); float t = Mathf.Clamp01(at - i); Vector3 a = l[Mathf.Max(0, i - 1)], b = l[i], c = l[i + 1], d = l[Mathf.Min(l.Count - 1, i + 2)]; return 0.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t);
        }

        void OpenRaces()
        {
            Hud.CloseModal(); if (WingsOn) return; if (races != null) Destroy(races.gameObject); var cards = new List<PartCarousel.Card>(); You.ResetAll();
            for (int i = 0; i < Courses.Length; i++) { float best = LapOf(i); int m = MedalFor(i, best); cards.Add(new PartCarousel.Card { Title = Courses[i].Name, Sub = best > 0 ? "Best " + Clock_(best) : Courses[i].Sub, Price = m == 0 ? "" : (m < 0 ? "Bronze " : m == 2 ? "Silver " : "Gold ") + Clock_(MedalTime(i, m < 0 ? 2 : m - 1)), Art = CourseArt(i), Pips = m < 0 ? 0 : 3 - m, MaxPips = 3, Tag = m >= 0 ? SkyMedals[m].name.ToUpperInvariant() : null }); }
            races = PartCarousel.Open(Hud.Safe, "Sky races", cards, 0, i => { }, i => ("Fly it", Hud.Mint, true), i => { RacesDone(); StartAfter(RaceFirst + i); });
            Hud.RoundButton(races.transform, "cross", Hud.Glass, Color.white, 76, RacesDone, out var x); Ui.Place(x.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-40, 12), new Vector2(76, 76));
        }
        void RacesDone() { if (races != null) Destroy(races.gameObject); races = null; }

        // ---------- Flying one ----------

        class SkyRival { public string Name; public float At, Pace, Time_, Wave; public SkyMate M; public Vector3 Off; }
        readonly List<SkyRival> skyRivals = new List<SkyRival>(); Transform raceLight; List<Vector3> raceBest; int raceMate = -1; float raceMateTime, raceGo; Material[] raceMats;
        void SkyRaceAway() { skyRivals.Clear(); raceMate = -1; raceMateTime = 0; raceLight = null; raceBest = null; raceGo = 0; if (raceMats != null) foreach (var m in raceMats) Destroy(m); raceMats = null; }

        IEnumerator SkyRace(int which)
        {
            which = Mathf.Clamp(which, 0, Courses.Length - 1); var c = Courses[which]; yield return Suited(); yield return Outside(); if (WingLost) yield break; if (SuitNow.Heavy || SuitNow.Swims) { yield return WSay(Ines, SuitNow.Swims ? "That one swims. Bring something that flies." : "In that? It would be a very short race. Bring something that flies."); wingLost = "Any of the others. Really, any of them."; yield break; }
            var way = CourseWay(which); var rings = PutRings(way, c.Wide); float gold = MedalTime(which, 0), slow = Mathf.Max(150, MedalTime(which, 2) * 2.6f), len = WayLong(way); Material glow = raceMats[0], next = raceMats[1], done = raceMats[2]; void Light_(int i, Material m) { foreach (var r in rings[i].GetComponentsInChildren<MeshRenderer>()) { var l = r.sharedMaterials; for (int j = 0; j < l.Length; j++) if (l[j] == glow || l[j] == next || l[j] == done) l[j] = m; r.sharedMaterials = l; } }
            // Who's in it: whoever flies with you, one lap each at their own pace, and a light that flies the way you flew your best.
            raceBest = null; foreach (var s in Save.suits.lines) if (s.StartsWith(which + "|")) { raceBest = new List<Vector3>(); var f = s.Substring(s.IndexOf('|') + 1).Split(','); for (int i = 0; i + 2 < f.Length; i += 3) raceBest.Add(new Vector3(Pf(f[i]), Pf(f[i + 1]), Pf(f[i + 2]))); }
            if (raceBest != null && raceBest.Count > 3) { var g = Shapes.Ball(WingRoot, raceBest[0], 0.9f, Shapes.Glow(Shapes.Hex("#8FE8FF")), "Your best round"); raceLight = g.transform; var t = g.AddComponent<TrailRenderer>(); t.time = 1.6f; t.minVertexDistance = 1; t.sharedMaterial = Suit.Soft(false); t.widthMultiplier = 1.3f; t.widthCurve = new AnimationCurve(new Keyframe(0, 0.6f), new Keyframe(1, 0)); t.colorGradient = Trail_((new Color(0.7f, 0.95f, 1), 0.8f, 0), (new Color(0.4f, 0.8f, 1), 0, 1)); }
            Vector3 start = way[0], first = (way[1] - way[0]).normalized; int k = 0; foreach (var m in skyMates) { skyRivals.Add(new SkyRival { Name = m.Name, M = m, Pace = len / (gold * (1.02f + 0.09f * k)), Wave = k * 2.1f, Off = Right(first) * (k % 2 == 0 ? -4.2f : 4.2f) + Vector3.up * (k > 1 ? 3 : 0) }); m.To = start - first * 16 + skyRivals[k].Off; k++; }
            for (int i = 0; i < rings.Count; i++) Light_(i, i == 0 ? next : glow); yield return FlyTo("stopwatch", "Ring 1 of " + rings.Count, start - first * 14, 45); if (WingLost) yield break; bool two = raceMate >= 0 || afterJoined; raceUnder = !two;
            if (two && Linked) { link.Send("J|here|" + which, true); GoalOnce("handshake", "Waiting for your friend at the first ring"); float w = 0; while (!WingLost && raceGo == 0 && w < 60) { w += Time.unscaledDeltaTime; goalAt = start; yield return null; } if (raceGo > 0) for (int i = 3; i > 0 && !WingLost; i--) { Hud.Say(i.ToString(), Hud.Gold, 0.9f); Sfx("ui_click_002", 0.8f); Haptics.Hit(0.3f); yield return PitWait(1); } raceGo = 0; if (!WingLost) Hud.Say("Go!", Hud.Mint, 1); }
            else if (Save.suits.laps.Count == 0) Aside(Ines, "Through the first one and the clock starts. In order, please.");

            float time = 0, noteAt = 0; bool going = false; Vector3 was = suitFly.Pos + Vector3.up; var line = new StringBuilder(); int place = 1;
            for (int i = 0; i < rings.Count && !WingLost;)
            {
                bool through = false; Light_(i, next); if (i + 1 < rings.Count) Light_(i + 1, glow);
                while (!through && !WingLost)
                {
                    float dt = Mathf.Min(Time.deltaTime, 0.1f); goalAt = suitOn ? rings[i].position : suit != null ? suit.transform.position : rings[i].position; var me = suitFly.Pos + Vector3.up;
                    if (suitOn) { Vector3 a = rings[i].InverseTransformPoint(was), b = rings[i].InverseTransformPoint(me); if (a.z * b.z <= 0 && (a - b).sqrMagnitude > 0.0001f) { var x = Vector3.Lerp(a, b, Mathf.Abs(a.z) / Mathf.Max(0.001f, Mathf.Abs(a.z) + Mathf.Abs(b.z))); through = new Vector2(x.x, x.y).magnitude < c.Wide + 0.8f; } was = me; }
                    if (going)
                    {
                        time += dt; if (time > noteAt) { noteAt += 0.5f; line.Append(Mathf.RoundToInt(me.x)).Append(',').Append(Mathf.RoundToInt(me.y)).Append(',').Append(Mathf.RoundToInt(me.z)).Append(','); } float mine = i - 1 + Mathf.Clamp01(1 - (rings[i].position - me).magnitude / Mathf.Max(1, (way[i] - way[Mathf.Max(0, i - 1)]).magnitude)); RivalsFly(dt, way, mine, time); place = 1; foreach (var r in skyRivals) if (r.At > mine) place++;
                        if (raceLight != null) { float q = time * 2; int j = Mathf.FloorToInt(q); bool on = j < raceBest.Count - 1; if (raceLight.gameObject.activeSelf != on) raceLight.gameObject.SetActive(on); if (on) raceLight.position = Spline(raceBest, q); }
                        int medal = MedalFor(which, time); GoalBar(medal < 0 ? 1 - time / slow : 1 - time / MedalTime(which, medal), medal < 0 ? Hud.Coral : SkyMedals[medal].c); if (time > slow) wingLost = "I'm taking the lamps down before the salt sets. Again tomorrow.";
                    }
                    string say = "Ring " + (i + 1) + " of " + rings.Count + (going ? "   " + Clock_(time) + (skyRivals.Count > 0 ? "   " + Place(place) : "") : ""); if (chipText != null && chip.gameObject.activeSelf && chipText.text.StartsWith("Ring ")) chipText.text = say; else Goal("stopwatch", say); yield return null;
                }
                if (WingLost) break; going = true; Light_(i, done); Sfx("jingle_skill", 0.15f); PlayClip(AirSounds.Clip("suit_light"), 0.4f); Haptics.Hit(0.4f); if (raceMate >= 0 && Linked) link.Send("J|ring|" + i, true); i++;
            }
            GoalBar(-1, default); goalAt = null; foreach (var m in skyMates) m.To = null; if (WingLost) yield break;

            // The clock stops, and the lamps go green behind you.
            if (Linked && two) link.Send("J|time|" + F(time), true); int won = MedalFor(which, time); float best = LapOf(which); bool record = best <= 0 || time < best; if (record) { Save.suits.laps.RemoveAll(s => s.StartsWith(which + "|")); Save.suits.laps.Add(which + "|" + F(time)); Save.suits.lines.RemoveAll(s => s.StartsWith(which + "|")); Save.suits.lines.Add(which + "|" + line.ToString().TrimEnd(',')); if (!Shooting) Save.Write(); }
            Sfx("jingle_skill", 0.7f); Haptics.Hit(0.8f); MedalUp(won, time, record, place); yield return PitWait(3.2f); if (medalUi != null) Destroy(medalUi.gameObject); medalUi = null;
            if (raceMateTime > 0) { yield return Tell(Ines, time < raceMateTime ? "You beat them by " + (raceMateTime - time).ToString("0.0", CultureInfo.InvariantCulture) + " seconds. Be nice about it." : "They had you by " + (time - raceMateTime).ToString("0.0", CultureInfo.InvariantCulture) + " seconds. I'm telling everybody."); }
            else yield return Tell(Ines, skyRivals.Count > 0 && place > 1 ? skyRivals[0].Name + " wants it written down that you came " + Place(place) + "." : won == 0 ? "Gold. I'm out of things to teach you, and I'm furious about it." : won == 1 ? "Silver. You brake in the corners. Fall into them instead." : won == 2 ? "Bronze. That's the colour of the joints, so it suits you." : "You got round. Next time, dive before the turns, not after them."); raceMate = -1; raceMateTime = 0;
        }
        static string Place(int p) => p + (p == 1 ? "st" : p == 2 ? "nd" : p == 3 ? "rd" : "th");

        List<Transform> PutRings(List<Vector3> way, float wide)
        {
            Material glow = new Material(Shapes.Glow(Shapes.Hex("#FF9A3C"))), next = new Material(Shapes.Glow(Shapes.Hex("#FFF1C9"))), done = new Material(Shapes.Glow(Shapes.Hex("#3C6B5A"))), dark = Shapes.Mat(Shapes.Hex("#2A2D33"), 0.5f); raceMats = new[] { glow, next, done }; var rings = new List<Transform>(); const int S = 40; Vector3 P(int j, float r) { float a = j * Mathf.PI * 2 / S; return new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0); }
            var k = new Kit(); for (int j = 0; j < S; j++) { k.Tube(glow, P(j, wide), P(j + 1, wide), 0.2f, 6, false); k.Tube(dark, P(j, wide + 0.42f), P(j + 1, wide + 0.42f), 0.12f, 5, false); if (j % 5 == 0) { k.Tube(dark, P(j, wide - 0.1f), P(j, wide + 1), 0.16f, 6); k.Box(dark, P(j, wide + 1.1f), new Vector3(0.7f, 0.7f, 0.9f)); k.Tube(glow, P(j, wide + 1.1f) + Vector3.back * 0.5f, P(j, wide + 1.1f) + Vector3.back * 0.62f, 0.22f, 8); } }
            for (int i = 0; i < way.Count; i++) { var g = i == 0 ? k.Build(WingRoot, "Ring") : Instantiate(rings[0].gameObject, WingRoot, false); var to = way[Mathf.Min(way.Count - 1, i + 1)] - way[Mathf.Max(0, i - 1)]; g.transform.SetPositionAndRotation(way[i], Quaternion.LookRotation(to)); rings.Add(g.transform); } return rings;
        }

        /// They fly the same way you do, a little wide of it, and nobody gets out of sight of anybody.
        void RivalsFly(float dt, List<Vector3> way, float mine, float time)
        {
            foreach (var r in skyRivals)
            {
                if (r.At < way.Count - 1) { float gap = r.At - mine, step = (way[Mathf.Min(way.Count - 1, Mathf.FloorToInt(r.At) + 1)] - way[Mathf.FloorToInt(r.At)]).magnitude; r.At = Mathf.Min(way.Count - 1, r.At + dt * r.Pace * (1 - Mathf.Clamp(gap * 0.07f, -0.14f, 0.14f)) * Mathf.Clamp01(0.4f + time * 0.3f) / Mathf.Max(1, step)); if (r.At >= way.Count - 1) r.Time_ = time; }
                var ahead = (Spline(way, r.At + 0.05f) - Spline(way, r.At)).normalized; if (ahead.sqrMagnitude < 0.1f) ahead = (way[way.Count - 1] - way[way.Count - 2]).normalized; r.M.To = Spline(way, r.At) + Vector3.down + Right(ahead) * (r.Off.x >= 0 ? 1 : -1) * (3 + 1.2f * Mathf.Sin(time * 0.8f + r.Wave)) + Vector3.up * 1.2f * Mathf.Sin(time * 1.1f + r.Wave) + ahead * (r.At >= way.Count - 1 ? 60 : r.Pace * 0.55f);
            }
        }

        // ---------- What you won ----------

        RectTransform medalUi;
        /// A medal on a ribbon, drawn, with your time on it.
        void MedalUp(int medal, float time, bool record, int place)
        {
            if (medalUi != null) Destroy(medalUi.gameObject); medalUi = Ui.Rect("Medal", Hud.Safe); medalUi.anchorMin = medalUi.anchorMax = new Vector2(0.5f, 0.62f); medalUi.sizeDelta = new Vector2(420, 360); var c = medal < 0 ? new Color(0.5f, 0.55f, 0.6f) : SkyMedals[medal].c;
            if (medal >= 0) foreach (int e in new[] { -1, 1 }) { var r = Ui.Rect("Ribbon", medalUi); r.sizeDelta = new Vector2(44, 150); r.anchoredPosition = new Vector2(e * 34, 118); r.localRotation = Quaternion.Euler(0, 0, e * -20); r.gameObject.AddComponent<UnityEngine.UI.Image>().color = e < 0 ? Shapes.Hex("#C8743A") : Shapes.Hex("#E9E4D8"); }
            RoundPart("Edge", medalUi, Color.Lerp(c, Color.black, 0.35f), 200, Vector2.zero); RoundPart("Face", medalUi, c, 180, Vector2.zero); RoundPart("Rim", medalUi, Color.Lerp(c, Color.black, 0.2f), 150, Vector2.zero); RoundPart("Middle", medalUi, Color.Lerp(c, Color.white, 0.18f), 142, Vector2.zero); Hud.Art(medalUi, ActIcons.Art(medal < 0 ? "stopwatch" : "trophy"), new Vector2(0, 4), 92);
            var t = Ui.Label("Time", medalUi, Clock_(time) + (record ? "   Your best" : ""), 46, Color.white, true, TextAnchor.MiddleCenter); t.rectTransform.sizeDelta = new Vector2(600, 60); t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(0.5f, 0.5f); t.rectTransform.anchoredPosition = new Vector2(0, -140); Hud.Say(medal < 0 ? "Finished" : SkyMedals[medal].name, c, 3);
        }
    }
}
