using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketPet
{
    /// A patch of screen that tells you where a finger is on it, in its own units, measured from its middle.
    public class TouchPad : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IInitializePotentialDragHandler, IDragHandler
    {
        public Action<Vector2> Down, Slid; public Action Up; bool on;
        Vector2 Here(PointerEventData e) { RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, e.position, e.pressEventCamera, out var p); return p; }
        public void OnInitializePotentialDrag(PointerEventData e) => e.useDragThreshold = false;
        public void OnPointerDown(PointerEventData e) { on = true; Down?.Invoke(Here(e)); }
        public void OnDrag(PointerEventData e) { if (on) Slid?.Invoke(Here(e)); }
        public void OnPointerUp(PointerEventData e) { if (on) { on = false; Up?.Invoke(); } }
        void OnDisable() { if (on) { on = false; Up?.Invoke(); } }
    }

    /// A pin lock, cut open so you can see into it. Put your finger under a pin and push it up until the gap between
    /// its two halves lines up with the edge of the cylinder, then let go. Too far and it jams, and whatever you had
    /// already set may drop. A better lock has more pins and finer gaps.
    public class PinLock : MonoBehaviour
    {
        public Action Opened, Slipped; public float Sly; public bool Done { get; private set; } public int Set { get; private set; } public int Count => n;
        const float Bed = -88, Shear = 4, Top = 118, Wide = 30, Driver = 40;
        int n, at = -1; float lift, shown, fromY, fromLift, jamUntil, turn; float[] key; bool[] set; float gap; bool clicked;
        RectTransform[] keys, drivers, springs; Image[] glints; RectTransform pick, plug, wrench;

        static Image Part(string name, Transform parent, string hex, float w, float h, float x, float y, bool round = false)
        {
            var p = Ui.Panel(name, parent, Shapes.Hex(hex), false, 4); p.raycastTarget = false; if (!round) { p.sprite = null; p.type = Image.Type.Simple; }
            Ui.Place(p.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, y), new Vector2(w, h)); return p;
        }

        float X(int i) => (i - (n - 1) / 2f) * Mathf.Min(86, 430f / n) - 14;

        public static PinLock Make(Transform parent, int pins, int seed, float sly)
        {
            var plate = Ui.Panel("Lock", parent, Shapes.Hex("#1B1E23"), false, 1.4f); Ui.Place(plate.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 26), new Vector2(620, 316)); var l = plate.gameObject.AddComponent<PinLock>();
            l.n = pins; l.Sly = sly; l.key = new float[pins]; l.set = new bool[pins]; l.keys = new RectTransform[pins]; l.drivers = new RectTransform[pins]; l.springs = new RectTransform[pins]; l.glints = new Image[pins]; l.gap = Mathf.Lerp(9.5f, 6, Mathf.InverseLerp(3, 6, pins)) + sly * 5;
            Part("Shell", plate.transform, "#8C6F3E", 560, 262, 0, 0, true); Part("Shine", plate.transform, "#A8874F", 552, 10, 0, 120, true);
            var plug = Part("Plug", plate.transform, "#C9A45E", 560, 128, 0, Shear - 64 - 3); l.plug = plug.rectTransform; Part("Edge", plate.transform, "#5E4926", 560, 3, 0, Shear); Part("Keyway", plate.transform, "#2A2118", 560, 26, 0, Bed - 14);
            var rand = new System.Random(seed);
            for (int i = 0; i < pins; i++)
            {
                float x = l.X(i); l.key[i] = 34 + rand.Next(0, 5) * 8.5f; Part("Bore", plate.transform, "#33291B", Wide + 6, Top - Bed, x, (Top + Bed) / 2);
                var spring = Ui.Rect("Spring", plate.transform); Ui.Place(spring, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1), new Vector2(x, Top), new Vector2(Wide, 100)); l.springs[i] = spring; for (int c = 0; c < 7; c++) { var coil = Part("Coil", spring, c % 2 == 0 ? "#C9CED4" : "#8D949C", Wide - 6, 4, 0, 0, true); var r = coil.rectTransform; r.anchorMin = r.anchorMax = new Vector2(0.5f, 1 - (c + 0.5f) / 7); r.localRotation = Quaternion.Euler(0, 0, c % 2 == 0 ? 9 : -9); }
                var d = Part("Driver", plate.transform, "#AEB6BF", Wide, Driver, x, 0, true); Part("Shine", d.transform, "#E3E8ED", 5, Driver - 8, -7, 0, true); l.drivers[i] = d.rectTransform;
                var kp = Part("Key pin", plate.transform, "#D9793A", Wide, l.key[i], x, 0, true); Part("Shine", kp.transform, "#F4B07E", 5, l.key[i] - 8, -7, 0, true); l.keys[i] = kp.rectTransform;
                l.glints[i] = Part("Glint", plate.transform, "#7CFFB2", Wide + 12, 4, x, Shear); l.glints[i].color = Color.clear;
            }
            var w = Part("Wrench", plate.transform, "#7E868F", 150, 11, -226, Bed - 20, true); w.rectTransform.pivot = new Vector2(1, 0.5f); l.wrench = w.rectTransform; l.wrench.anchoredPosition = new Vector2(-170, Bed - 22);
            var pk = Part("Pick", plate.transform, "#D5DBE1", 620, 9, 0, 0, true); pk.rectTransform.pivot = new Vector2(0, 0.5f); l.pick = pk.rectTransform; var tip = Part("Tip", pk.transform, "#D5DBE1", 14, 20, 0, 6, true); tip.rectTransform.anchorMin = tip.rectTransform.anchorMax = new Vector2(0, 0.5f);
            var pad = Ui.Panel("Touch", plate.transform, new Color(0, 0, 0, 0.002f)); Ui.Stretch(pad.rectTransform, -60, -60, -70, -10); pad.raycastTarget = true; var t = pad.gameObject.AddComponent<TouchPad>(); t.Down = l.Down; t.Slid = l.Slid; t.Up = l.LetGo; l.Lay(); return l;
        }

        /// How far up this pin has to go.
        public float Right(int i) => Shear - Bed - key[i]; public bool IsSet(int i) => set[i];

        public void Down(Vector2 p)
        {
            if (Done || Time.time < jamUntil) return; float best = 1e9f; at = -1; for (int i = 0; i < n; i++) if (!set[i] && Mathf.Abs(X(i) - p.x) < best) { best = Mathf.Abs(X(i) - p.x); at = i; }
            lift = 0; clicked = false; fromY = p.y; fromLift = 0; Life.Sfx("lock_pick", 0.3f);
        }

        public void Slid(Vector2 p)
        {
            if (at < 0) return; float was = lift; lift = Mathf.Clamp(fromLift + (p.y - fromY) * 0.62f, 0, 96); float want = Right(at);
            if (Mathf.Floor(was / 9) != Mathf.Floor(lift / 9)) Life.Sfx("ui_click_002", 0.05f);
            bool good = Mathf.Abs(lift - want) < gap; if (good && !clicked) { Haptics.Hit(0.45f); Life.Sfx("lock_pick_b", 0.35f); } clicked = good;
            if (lift > want + gap + 17) Jam();
        }

        public void LetGo()
        {
            if (at < 0) return; int i = at; at = -1; if (Mathf.Abs(lift - Right(i)) < gap) { set[i] = true; Set++; Haptics.Hit(0.8f); Life.Sfx("lock_pick_b", 0.7f); if (Set == n) { Done = true; Life.Sfx("lock_open", 0.8f); Opened?.Invoke(); } } lift = 0;
        }

        void Jam()
        {
            at = -1; lift = 0; jamUntil = Time.time + 0.45f; Haptics.Hit(1); Life.Sfx("metal_hit", 0.35f); Slipped?.Invoke();
            for (int i = n - 1; i >= 0; i--) if (set[i]) { if (Mathf.PerlinNoise(Time.time * 3, i) > 0.3f + Sly * 0.5f) { set[i] = false; Set--; } break; }
        }

        void Update() => Lay();

        void Lay()
        {
            float dt = Time.unscaledDeltaTime; shown = Mathf.Lerp(shown, lift, 1 - Mathf.Exp(-dt * 40)); if (Done) turn = Mathf.MoveTowards(turn, 1, dt * 4);
            for (int i = 0; i < n; i++)
            {
                float up = i == at ? shown : 0, foot = Bed + up, top = foot + key[i], drive = set[i] ? Mathf.Max(Shear + 1, top) : top; if (set[i]) foot = Bed;
                keys[i].anchoredPosition = new Vector2(X(i), foot + key[i] / 2 - turn * 26); drivers[i].anchoredPosition = new Vector2(X(i), drive + Driver / 2); springs[i].sizeDelta = new Vector2(Wide, Mathf.Max(10, Top - drive - Driver));
                glints[i].color = Color.Lerp(glints[i].color, set[i] ? new Color(0.49f, 1, 0.7f, 0.55f) : i == at && clicked ? new Color(0.6f, 1, 0.75f, 1) : Color.clear, dt * 18);
            }
            plug.localScale = new Vector3(1, 1 - turn * 0.16f, 1); wrench.localRotation = Quaternion.Euler(0, 0, -4 - Set * 2 - turn * 16);
            float px = at >= 0 ? X(at) : X(n - 1) + 30, py = Bed - 12 + (at >= 0 ? shown : -4); var shake = Time.time < jamUntil ? UnityEngine.Random.insideUnitCircle * 7 : Vector2.zero; pick.anchoredPosition = Vector2.Lerp(pick.anchoredPosition, new Vector2(px - 6, py) + shake, 1 - Mathf.Exp(-dt * 30)); pick.localRotation = Quaternion.Euler(0, 0, -shown * 0.07f);
        }
    }

    /// The dial on a wall safe. Turn it with a finger: the wheel inside gives a heavier knock when it's on the number.
    /// Let go there, then find the next one.
    public class SafeDial : MonoBehaviour
    {
        public Action Opened; public bool Done { get; private set; } public int Set { get; private set; }
        public readonly int[] Numbers = new int[3]; float at, last; float ease; RectTransform wheel; Image[] lamps = new Image[3]; Image glow; bool near;

        public static SafeDial Make(Transform parent, int seed, float sly)
        {
            var plate = Ui.Panel("Safe", parent, Shapes.Hex("#2B3036"), false, 1.4f); Ui.Place(plate.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 26), new Vector2(400, 380)); var s = plate.gameObject.AddComponent<SafeDial>(); s.ease = 2.2f + sly * 1.6f;
            var rand = new System.Random(seed); int was = 0; for (int i = 0; i < 3; i++) { int v; do v = rand.Next(0, 100); while (Mathf.Abs(Mathf.DeltaAngle(v * 3.6f, was * 3.6f)) < 50); s.Numbers[i] = was = v; }
            Image Disc(string name, Transform p, string hex, float size, Vector2 at) { var d = Ui.Panel(name, p, Shapes.Hex(hex), true); d.type = Image.Type.Simple; d.raycastTarget = false; Ui.Place(d.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), at, Vector2.one * size); return d; }
            Disc("Ring", plate.transform, "#70777F", 312, new Vector2(0, -18)); s.glow = Disc("Glow", plate.transform, "#7CFFB2", 306, new Vector2(0, -18)); s.glow.color = Color.clear; var wheel = Disc("Wheel", plate.transform, "#14161A", 292, new Vector2(0, -18)); s.wheel = wheel.rectTransform;
            for (int i = 0; i < 100; i++)
            {
                bool ten = i % 10 == 0, five = i % 5 == 0; var arm = Ui.Rect("Mark", wheel.transform); Ui.Place(arm, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one); arm.localRotation = Quaternion.Euler(0, 0, -i * 3.6f);
                var m = Ui.Panel("Line", arm, Shapes.Hex("#E9EDF1")); m.sprite = null; m.raycastTarget = false; Ui.Place(m.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1), new Vector2(0, 142), new Vector2(ten ? 4 : 2, ten ? 20 : five ? 15 : 9));
                if (ten) { var t = Ui.Label("N", arm, i.ToString(), 21, Shapes.Hex("#E9EDF1"), true); Ui.Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 104), new Vector2(50, 30)); }
            }
            Disc("Knob", wheel.transform, "#8D949C", 128, Vector2.zero); Disc("Cap", wheel.transform, "#C3C9CF", 96, Vector2.zero); var grip = Ui.Panel("Grip", wheel.transform, Shapes.Hex("#6B7279"), false, 4); grip.raycastTarget = false; Ui.Place(grip.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(20, 108));
            var mark = Ui.Panel("Pointer", plate.transform, Shapes.Hex("#FF5A4E"), false, 4); mark.raycastTarget = false; Ui.Place(mark.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0), new Vector2(0, 128), new Vector2(8, 24));
            for (int i = 0; i < 3; i++) s.lamps[i] = Disc("Lamp", plate.transform, "#4A5057", 18, new Vector2(150, 160 - i * 26));
            var pad = Ui.Panel("Touch", plate.transform, new Color(0, 0, 0, 0.002f)); Ui.Stretch(pad.rectTransform, -40, -40, -40, -10); pad.raycastTarget = true; var tp = pad.gameObject.AddComponent<TouchPad>(); tp.Down = p => s.last = Angle(p); tp.Slid = p => { float a = Angle(p); s.Turn(Mathf.DeltaAngle(s.last, a)); s.last = a; }; tp.Up = s.Stop; return s;
        }

        static float Angle(Vector2 p) { p.y += 18; return Mathf.Atan2(p.x, p.y) * Mathf.Rad2Deg; }

        /// Clockwise, in degrees.
        public void Turn(float by)
        {
            if (Done) return; float was = at; at -= by; if (Mathf.Floor(was / 3.6f) != Mathf.Floor(at / 3.6f)) { Life.Sfx("ui_click_002", 0.07f); Haptics.Hit(0.06f); }
            bool on = Mathf.Abs(Mathf.DeltaAngle(at, Numbers[Set] * 3.6f)) < 3.6f * ease; if (on && !near) { Haptics.Hit(0.7f); Life.Sfx("lock_pick_b", 0.45f); } near = on;
        }

        public void Stop()
        {
            if (Done || !near) return; near = false; at = Numbers[Set] * 3.6f; Set++; Haptics.Hit(0.9f); Life.Sfx("lock_open", 0.5f); for (int i = 0; i < Set; i++) lamps[i].color = Shapes.Hex("#3DDC97"); if (Set == 3) { Done = true; Opened?.Invoke(); }
        }

        void Update() { wheel.localRotation = Quaternion.Slerp(wheel.localRotation, Quaternion.Euler(0, 0, at), 1 - Mathf.Exp(-Time.unscaledDeltaTime * 30)); glow.color = Color.Lerp(glow.color, near ? new Color(0.49f, 1, 0.7f, 0.9f) : Color.clear, Time.unscaledDeltaTime * 14); }
    }

    /// The alarm box with its lid off: four wires and a light. Cut the one that's lit, three times.
    public class AlarmBox : MonoBehaviour
    {
        public Action Dead, Wrong; public bool Done { get; private set; } public int Lit { get; private set; } int cuts; readonly bool[] cut = new bool[4]; Image lamp; readonly Image[] top = new Image[4], low = new Image[4];
        static readonly string[] Colors = { "#E2463A", "#3E8BE8", "#F2C230", "#3DBB6A" };
        public static AlarmBox Make(Transform parent)
        {
            var plate = Ui.Panel("Alarm box", parent, Shapes.Hex("#E9E6DE"), false, 1.4f); Ui.Place(plate.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 26), new Vector2(420, 330)); var b = plate.gameObject.AddComponent<AlarmBox>();
            var board = Ui.Panel("Board", plate.transform, Shapes.Hex("#1F4A35"), false, 3); board.raycastTarget = false; Ui.Place(board.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(384, 294)); var rand = new System.Random(5);
            for (int i = 0; i < 26; i++) { var c = Ui.Panel("Chip", board.transform, Shapes.Hex(i % 4 == 0 ? "#C9A45E" : i % 4 == 1 ? "#101214" : "#2E6B4E")); c.sprite = null; c.raycastTarget = false; Ui.Place(c.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(rand.Next(-180, 180), rand.Next(-136, 136)), new Vector2(rand.Next(6, 40), rand.Next(4, 14))); }
            var ring = Ui.Panel("Bezel", plate.transform, Shapes.Hex("#101214"), true); ring.type = Image.Type.Simple; ring.raycastTarget = false; Ui.Place(ring.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 104), Vector2.one * 66); b.lamp = Ui.Panel("Lamp", plate.transform, Color.white, true); b.lamp.type = Image.Type.Simple; b.lamp.raycastTarget = false; Ui.Place(b.lamp.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 104), Vector2.one * 52);
            for (int i = 0; i < 4; i++)
            {
                int k = i; float x = (i - 1.5f) * 88; Image Wire(float y, float h) { var w = Ui.Panel("Wire", plate.transform, Shapes.Hex(Colors[k]), false, 3); w.raycastTarget = false; Ui.Place(w.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, y), new Vector2(17, h)); var s = Ui.Panel("Shine", w.transform, new Color(1, 1, 1, 0.35f), false, 3); s.raycastTarget = false; Ui.Place(s.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-4, 0), new Vector2(4, h - 8)); return w; }
                b.top[i] = Wire(8, 104); b.low[i] = Wire(-88, 104); var pad = Ui.Panel("Touch", plate.transform, new Color(0, 0, 0, 0.002f)); pad.raycastTarget = true; Ui.Place(pad.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, -40), new Vector2(84, 220)); pad.gameObject.AddComponent<TouchPad>().Down = _ => b.Cut(k);
            }
            b.Next(); return b;
        }
        void Next() { int v; do v = UnityEngine.Random.Range(0, 4); while (cut[v]); Lit = v; }
        public void Cut(int i)
        {
            if (Done || cut[i]) return; bool right = i == Lit; cut[i] = true; top[i].rectTransform.sizeDelta = new Vector2(17, 78); top[i].rectTransform.localRotation = Quaternion.Euler(0, 0, 9); low[i].rectTransform.sizeDelta = new Vector2(17, 74); low[i].rectTransform.localRotation = Quaternion.Euler(0, 0, -12); Life.Sfx("knife_block", 0.5f); Haptics.Hit(0.5f);
            if (!right) { Done = true; Wrong?.Invoke(); return; } if (++cuts == 3) { Done = true; Dead?.Invoke(); return; } Next();
        }
        void Update() { lamp.color = Done ? Shapes.Hex("#30353B") : Color.Lerp(Shapes.Hex(Colors[Lit]), Color.white, 0.12f + 0.12f * Mathf.Sin(Time.unscaledTime * 9)); }
    }
}
