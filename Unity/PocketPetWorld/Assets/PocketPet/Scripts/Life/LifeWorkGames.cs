using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// The jobs you do with your own hands: tighten a ring of bolts until each one bites, wipe a cabin down, and copy what the
    /// lamps on a panel just did. Each says how well it went, 0 to 1, and is gone.
    public abstract class WorkGame : MonoBehaviour
    {
        /// Test tours play them: how well, 0 to 1.
        public static float Auto = -1; protected Action<float> done; protected RectTransform on; protected Text word; protected static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);
        protected static T Open<T>(Transform parent, string say, Action<float> done) where T : WorkGame
        {
            var back = Ui.Panel("By hand", parent, new Color(0.03f, 0.05f, 0.09f, 0.45f), false); back.sprite = null; Ui.Stretch(back.rectTransform); var g = back.gameObject.AddComponent<T>(); g.on = back.rectTransform; g.done = done; g.word = Ui.Label("Word", back.transform, say, 34, Color.white, true, TextAnchor.MiddleCenter); Ui.Place(g.word.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -54), new Vector2(1200, 56)); return g;
        }
        protected void Over(float k) { var d = done; done = null; Destroy(gameObject); d?.Invoke(Mathf.Clamp01(k)); }
        /// Drags anywhere on the page, from its middle.
        protected void Fingers(Action<Vector2> down, Action<Vector2> move, Action<Vector2> up)
        {
            var grab = gameObject.AddComponent<AirGrab>(); grab.On = on; grab.Down = down; grab.Move = move; grab.Up = up;
        }
    }

    /// Put a finger beside the bolt and go round it. It gets stiff, the ring turns green, and that's when you let go.
    public class BoltGame : WorkGame
    {
        class Bolt { public RectTransform R; public Image Ring; public RectTransform Spin; public float Turn, Score; public bool Done; } readonly List<Bolt> bolts = new List<Bolt>(); int now; float had; bool held; const float Good = 640, Late = 800; float clicked, auto;
        public static BoltGame Open(Transform parent, int n, string say, Action<float> done)
        {
            var g = Open<BoltGame>(parent, say, done); var plate = Ui.Panel("Flange", g.on, Shapes.Hex("#5B646E"), true); plate.type = Image.Type.Simple; plate.raycastTarget = false; Ui.Shadow(plate, 0.5f, 10); Ui.Place(plate.rectTransform, Mid, Mid, new Vector2(0, -30), Vector2.one * 610); var mid = Ui.Panel("Shaft", plate.transform, Shapes.Hex("#2A3038"), true); mid.type = Image.Type.Simple; mid.raycastTarget = false; Ui.Place(mid.rectTransform, Mid, Mid, Vector2.zero, Vector2.one * 230); var hub = Ui.Panel("Hub", mid.transform, Shapes.Hex("#8C97A3"), true); hub.type = Image.Type.Simple; hub.raycastTarget = false; Ui.Place(hub.rectTransform, Mid, Mid, Vector2.zero, Vector2.one * 120);
            // Across and across, the way you do a wheel, so it pulls up square.
            int step = n / 2; for (int i = 0; i < n; i++) { int k = i % 2 == 0 ? i / 2 : i / 2 + step; float a = k * 360f / n * Mathf.Deg2Rad; var r = Ui.Rect("Bolt", plate.transform); Ui.Place(r, Mid, Mid, new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * 214, Vector2.one * 96); var ring = r.gameObject.AddComponent<Image>(); ring.sprite = Icons.Ring(0.13f); ring.raycastTarget = false; ring.type = Image.Type.Filled; ring.fillMethod = Image.FillMethod.Radial360; ring.fillOrigin = 2; ring.fillAmount = 0; var head = AirSheet.Make("Head", r, x => { var c = new Vector2(48, 48); x.Disc(c, 34, Shapes.Hex("#AEB8C2"), Shapes.Hex("#7E8893")); for (int j = 0; j < 6; j++) { float p = j * 60 * Mathf.Deg2Rad, q = (j + 1) * 60 * Mathf.Deg2Rad; var hi = Color.Lerp(Shapes.Hex("#E9EEF2"), Shapes.Hex("#98A3AE"), j / 5f); x.Quad(c, c + new Vector2(Mathf.Sin(p), Mathf.Cos(p)) * 26, c + new Vector2(Mathf.Sin(q), Mathf.Cos(q)) * 26, c, hi, hi, hi, hi); } }); head.rectTransform.pivot = Mid; Ui.Place(head.rectTransform, Mid, Mid, Vector2.zero, Vector2.one * 96); g.bolts.Add(new Bolt { R = r, Ring = ring, Spin = head.rectTransform }); }
            g.Fingers(g.Down, g.Move, _ => g.Let()); return g;
        }
        Vector2 From(Vector2 v) { var b = bolts[now].R; var plate = (RectTransform)b.parent; return v - (Vector2)on.InverseTransformPoint(plate.TransformPoint(b.anchoredPosition)); }
        void Down(Vector2 v) { if (now >= bolts.Count) return; var d = From(v); held = d.magnitude < 330 && d.magnitude > 8; had = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg; }
        void Move(Vector2 v) { if (!held || now >= bolts.Count) return; var d = From(v); if (d.magnitude < 14) return; float a = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg, by = Mathf.DeltaAngle(had, a); had = a; Twist(Mathf.Clamp(by, -50, 50)); }
        void Twist(float by)
        {
            var b = bolts[now]; b.Turn = Mathf.Max(0, b.Turn + by); clicked += Mathf.Max(0, by); if (clicked > 34) { clicked = 0; Life.Sfx("ui_click_002", 0.35f); Haptics.Hit(Mathf.Lerp(0.15f, 0.6f, b.Turn / Good)); } if (b.Turn > Late) { Life.Sfx("impactSoft_medium_000", 0.7f); Haptics.Hit(1); b.Score = 0.25f; Next(); }
        }
        void Let() { held = false; if (now >= bolts.Count) return; var b = bolts[now]; if (b.Turn < Good * 0.9f) return; b.Score = 1; Life.Sfx("ui_pluck_001", 0.5f); Next(); }
        void Next() { bolts[now].Done = true; held = false; now++; if (now < bolts.Count) return; float sum = 0; foreach (var b in bolts) sum += b.Score; Invoke(nameof(End), 0.35f); score = sum / bolts.Count; }
        float score; void End() => Over(score);
        void Update()
        {
            if (Auto >= 0 && now < bolts.Count) { auto += Time.unscaledDeltaTime; if (auto > 0.02f) { auto = 0; Twist(48); if (now < bolts.Count && bolts[now].Turn >= Mathf.Lerp(Late + 60, Good * 0.95f, Auto)) Let(); } }
            for (int i = 0; i < bolts.Count; i++) { var b = bolts[i]; bool mine = i == now; b.R.localScale = Vector3.one * (mine ? 1.18f + 0.04f * Mathf.Sin(Time.unscaledTime * 6) : 1); b.Ring.fillAmount = b.Done ? 1 : mine ? Mathf.Clamp01(b.Turn / Good) : 0; b.Ring.color = b.Done ? b.Score > 0.5f ? Hud.Mint : Hud.Coral : b.Turn > Good * 0.9f ? b.Turn > Good * 1.12f ? Hud.Coral : Hud.Mint : Color.white; if (b.Spin != null) b.Spin.localRotation = Quaternion.Euler(0, 0, -b.Turn); }
        }
    }

    /// Crumbs, coffee, gum, fingerprints. Rub until it shines.
    public class WipeGame : WorkGame
    {
        class Spot { public CanvasGroup G; public float Left; public Vector2 At; } readonly List<Spot> spots = new List<Spot>(); RectTransform cloth; Vector2 last; float clock, squeak; Image bar; int auto; const float Long = 13;
        public static WipeGame Open(Transform parent, string say, Action<float> done)
        {
            var g = Open<WipeGame>(parent, say, done); string[] hex = { "#5A3D24", "#3E2E20", "#6E5A3A", "#46505A", "#7A4A3A" }; for (int i = 0; i < 24; i++) { Vector2 at = default; for (int t = 0; t < 30; t++) { at = new Vector2(UnityEngine.Random.Range(-690f, 690f), UnityEngine.Random.Range(-310f, 230f)); if (!g.spots.Exists(s => (s.At - at).magnitude < 120)) break; } var c = Shapes.Hex(hex[i % 5]); int seed = i * 71; float r = UnityEngine.Random.Range(34f, 62f); var sheet = AirSheet.Make("Mess", g.on, x => { var m = new Vector2(80, 80); var rnd = new System.Random(seed); for (int j = 0; j < 9; j++) { float a = (float)rnd.NextDouble() * 6.28f, q = (float)rnd.NextDouble() * r * 0.75f; x.Disc(m + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * q, r * (0.18f + (float)rnd.NextDouble() * 0.42f), new Color(c.r, c.g, c.b, 0.62f)); } }); sheet.rectTransform.pivot = Mid; Ui.Place(sheet.rectTransform, Mid, Mid, at, Vector2.one * 160); var group = sheet.gameObject.AddComponent<CanvasGroup>(); group.blocksRaycasts = false; g.spots.Add(new Spot { G = group, Left = 1, At = at }); }
            g.cloth = Ui.Rect("Sponge", g.on); Ui.Place(g.cloth, Mid, Mid, new Vector2(0, -330), Vector2.one * 150); Hud.Art(g.cloth, ActIcons.Art("sponge"), Vector2.zero, 140); var back = Ui.Panel("Time", g.on, new Color(1, 1, 1, 0.15f), true); back.raycastTarget = false; Ui.Place(back.rectTransform, new Vector2(0.5f, 1), Mid, new Vector2(0, -104), new Vector2(520, 14)); g.bar = Ui.Panel("Left", back.transform, Hud.Mint, true); g.bar.raycastTarget = false; g.bar.rectTransform.anchorMin = Vector2.zero; g.bar.rectTransform.anchorMax = Vector2.one; g.bar.rectTransform.offsetMin = g.bar.rectTransform.offsetMax = Vector2.zero;
            g.Fingers(v => { g.last = v; g.cloth.anchoredPosition = v; }, v => { g.Rub(v, (v - g.last).magnitude); g.last = v; g.cloth.anchoredPosition = v; }, _ => { }); return g;
        }
        void Rub(Vector2 at, float far)
        {
            squeak += far; if (squeak > 420) { squeak = 0; AirSounds.Under("cloth", 0.4f); Haptics.Hit(0.15f); } foreach (var s in spots) { if (s.Left <= 0 || (s.At - at).magnitude > 105) continue; s.Left -= far / 520; s.G.alpha = Mathf.Clamp01(s.Left); if (s.Left <= 0) Life.Sfx("ui_pluck_001", 0.3f); }
        }
        void Update()
        {
            clock += Time.unscaledDeltaTime; bar.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(1 - clock / Long), 1); int clean = spots.FindAll(s => s.Left <= 0).Count; if (Auto >= 0 && auto < spots.Count * Auto) { var s = spots[auto]; cloth.anchoredPosition = s.At + UnityEngine.Random.insideUnitCircle * 40; Rub(s.At, 260); if (s.Left <= 0) auto++; }
            if (clean == spots.Count) { Over(1); return; } if (clock > Long || Auto >= 0 && auto >= spots.Count * Auto) Over(clean / (float)spots.Count);
        }
    }

    /// The panel shows you a run of lamps. Show it back.
    public class LampGame : WorkGame
    {
        readonly Image[] lamps = new Image[6]; readonly float[] lit = new float[6]; readonly List<int> run = new List<int>(); int shown = -1, at, round, right, asked; float next; bool yours; static readonly string[] Hues = { "#FF5A4E", "#FFB02E", "#3DE08A", "#4FD2FF", "#E05CFF", "#F4F6F8" };
        public static LampGame Open(Transform parent, string say, Action<float> done)
        {
            var g = Open<LampGame>(parent, say, done); var plate = Ui.Panel("Panel", g.on, Shapes.Hex("#2B323B"), false, 1.4f); plate.raycastTarget = false; Ui.Shadow(plate, 0.5f, 10); Ui.Place(plate.rectTransform, Mid, Mid, new Vector2(0, -30), new Vector2(980, 560)); for (int i = 0; i < 6; i++) { int n = i; var rim = Ui.Panel("Rim", plate.transform, Shapes.Hex("#11151A"), true); rim.type = Image.Type.Simple; rim.raycastTarget = false; Ui.Place(rim.rectTransform, Mid, Mid, new Vector2((i % 3 - 1) * 300, i < 3 ? 130 : -130), Vector2.one * 220); var l = g.lamps[i] = Ui.Panel("Lamp", rim.transform, Color.black, true); l.type = Image.Type.Simple; Ui.Place(l.rectTransform, Mid, Mid, Vector2.zero, Vector2.one * 186); var b = l.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.onClick.AddListener(() => g.Tap(n)); }
            g.Round(); return g;
        }
        void Round() { run.Clear(); int n = 3 + round; for (int i = 0; i < n; i++) { int k; do k = UnityEngine.Random.Range(0, 6); while (i > 0 && k == run[i - 1]); run.Add(k); } shown = -1; at = 0; yours = false; next = Time.unscaledTime + 0.6f; }
        void Tap(int i)
        {
            if (!yours || done == null) return; asked++; lit[i] = 1; bool ok = run[at] == i; if (ok) { right++; Life.Sfx("ui_pluck_001", 0.5f); Haptics.Hit(0.25f); } else { Life.Sfx("impactSoft_medium_000", 0.6f); Haptics.Hit(0.8f); } if (ok && ++at < run.Count) return; if (!ok) asked += run.Count - at - 1; if (++round >= 3) { yours = false; Invoke(nameof(End), 0.4f); return; } Round();
        }
        void End() => Over(right / (float)Mathf.Max(1, asked));
        void Update()
        {
            float now = Time.unscaledTime; if (!yours && round < 3 && now >= next) { shown++; if (shown >= run.Count) { yours = true; word.text = "Your turn"; } else { word.text = "Watch"; lit[run[shown]] = 1; next = now + 0.52f; Life.Sfx("ui_click_002", 0.4f); } } else if (yours && Auto >= 0 && now > next + 0.12f) { next = now; Tap(UnityEngine.Random.value <= Auto ? run[at] : (run[at] + 1) % 6); }
            for (int i = 0; i < 6; i++) { lit[i] = Mathf.MoveTowards(lit[i], 0, Time.unscaledDeltaTime * 2.6f); var c = Shapes.Hex(Hues[i]); lamps[i].color = Color.Lerp(new Color(c.r * 0.28f, c.g * 0.28f, c.b * 0.28f), c, Mathf.Clamp01(lit[i] * 1.6f)); }
        }
    }
}
