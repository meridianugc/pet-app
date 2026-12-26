using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketPet
{
    /// The button panel in an elevator, drawn the way it looks on the wall: brushed steel, round buttons that
    /// light up and press in. Tap a lit one to go there. Any two held down together for a second are something else.
    public class LiftPanel : MonoBehaviour
    {
        public class Button
        {
            public string Mark, Sub, Why; public bool Lit, Here, Dead; public Action Pick;
        }

        class Key : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
        {
            public LiftPanel Panel; public Button It; public Image Ring, Face; public Text Mark; public bool Down; public float Sink;
            public void OnPointerDown(PointerEventData e) => Panel.Press(this);
            public void OnPointerUp(PointerEventData e) => Panel.Let(this);
        }

        static LiftPanel open;
        Life life; Action both; readonly List<Key> keys = new List<Key>(); Image display; Text shown; float held, flash; bool chord, done; RectTransform box; Text note;

        static readonly Color Amber = new Color(1, 0.72f, 0.28f), Cold = new Color(0.2f, 0.22f, 0.25f), Steel = new Color(0.72f, 0.74f, 0.77f);

        public static bool IsOpen => open != null;

        /// both: what two buttons held together do (null: nothing).
        public static LiftPanel Open(Life life, string title, bool old, List<Button> buttons, Action both = null)
        {
            var layer = life.Hud.OpenOverlay("Elevator buttons"); var shade = Ui.Panel("Shade", layer, new Color(0.02f, 0.02f, 0.03f, 0.45f)); shade.sprite = null; Ui.Stretch(shade.rectTransform);
            shade.gameObject.AddComponent<UnityEngine.UI.Button>().onClick.AddListener(life.Hud.CloseModal);
            var p = layer.gameObject.AddComponent<LiftPanel>(); open = p; p.life = life; p.both = both;
            int cols = buttons.Count > 4 ? 2 : 1, rows = Mathf.CeilToInt(buttons.Count / (float)cols); const float size = 122; float w = cols == 1 ? 330 : 420, h = 170 + rows * (size + 16) + (old ? 20 : 96);
            var plate = Ui.Panel("Plate", layer, old ? new Color(0.5f, 0.45f, 0.38f) : Steel); Ui.Place(plate.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(w, h)); Ui.Shadow(plate, 0.4f, 14); p.box = plate.rectTransform; float fit = Mathf.Min(1, 800 / h); plate.rectTransform.localScale = Vector3.one * fit;
            // Brushed lines, and a screw in each corner.
            for (int i = 0; i < 26; i++) { var l = Ui.Panel("Line", plate.transform, new Color(i % 3 == 0 ? 1 : 0, i % 3 == 0 ? 1 : 0, i % 3 == 0 ? 1 : 0, 0.035f)); l.sprite = null; l.raycastTarget = false; Ui.Place(l.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -22 - i * (h - 44) / 26), new Vector2(w - 36, 2 + i * 7 % 4)); }
            foreach (var (x, y) in new[] { (0, 0), (1, 0), (0, 1), (1, 1) }) { var s = Ui.Panel("Screw", plate.transform, new Color(0.36f, 0.38f, 0.41f), true); s.raycastTarget = false; Ui.Place(s.rectTransform, new Vector2(x, y), new Vector2(x, y), new Vector2(x == 0 ? 14 : -14, y == 0 ? 14 : -14), new Vector2(18, 18)); var c = Ui.Panel("Slot", s.transform, new Color(0.14f, 0.15f, 0.17f)); c.sprite = null; c.raycastTarget = false; Ui.Place(c.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(13, 3)); c.rectTransform.localRotation = Quaternion.Euler(0, 0, x * 50 + y * 25 + 12); }
            p.display = Ui.Panel("Display", plate.transform, new Color(0.07f, 0.05f, 0.04f)); Ui.Place(p.display.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -26), new Vector2(w - 90, 84)); p.display.raycastTarget = false;
            var here = buttons.Find(b => b.Here); p.shown = Ui.Label("Floor", p.display.transform, here != null ? here.Mark : "-", 58, Amber, true); Ui.Stretch(p.shown.rectTransform);
            var name = Ui.Label("Name", plate.transform, title, 20, new Color(0.18f, 0.19f, 0.22f, 0.8f), true); Ui.Place(name.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -114), new Vector2(w, 26));
            // From the bottom up, the way floors go; under the ground the deepest is lowest.
            for (int i = 0; i < buttons.Count; i++)
            {
                var b = buttons[i]; int row = i / cols, col = i % cols; var k = Ui.Panel("Button " + b.Mark, plate.transform, Color.white, true).gameObject.AddComponent<Key>(); k.Panel = p; k.It = b; k.Ring = k.GetComponent<Image>();
                float x = cols == 1 ? -44 : (col == 0 ? -88 : 88), y = old ? -150 - row * (size + 16) - size / 2 : -(h - 96) + row * (size + 16) + size / 2;
                Ui.Place(k.Ring.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(x, y), new Vector2(size, size)); Ui.Shadow(k.Ring, 0.35f, 5);
                k.Face = Ui.Panel("Face", k.transform, Color.white, true); k.Face.raycastTarget = false; Ui.Stretch(k.Face.rectTransform, 9, 9, 9, 9); k.Mark = Ui.Label("Mark", k.Face.transform, b.Mark, 50, Color.white, true); Ui.Stretch(k.Mark.rectTransform); k.Mark.raycastTarget = false;
                if (!string.IsNullOrEmpty(b.Sub)) { var t = Ui.Label("Sub", plate.transform, b.Sub, 24, new Color(0.13f, 0.14f, 0.17f), true, TextAnchor.MiddleLeft); t.raycastTarget = false; Ui.Place(t.rectTransform, new Vector2(0.5f, 1), new Vector2(0, 0.5f), new Vector2(x + size / 2 + 14, y), new Vector2(150, 40)); }
                p.keys.Add(k);
            }
            if (!old)
            {
                // Something scratched into the steel under the last button.
                Vector2[] bits = { new Vector2(0, 26), new Vector2(3, 12), new Vector2(0, -4), new Vector2(-8, -16), new Vector2(-20, -18), new Vector2(-24, -8) };
                void Scratch(Vector2 a, Vector2 b, float thick) { var s = Ui.Panel("Scratch", plate.transform, new Color(0.3f, 0.32f, 0.35f, 0.75f)); s.sprite = null; s.raycastTarget = false; Ui.Place(s.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), (a + b) / 2 + new Vector2(0, 52), new Vector2((b - a).magnitude + thick * 0.6f, thick)); s.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg); }
                for (int i = 1; i < bits.Length; i++) Scratch(bits[i - 1], bits[i], 7 - i); foreach (var (a, b) in new[] { (new Vector2(3, 14), new Vector2(17, 22)), (new Vector2(3, 14), new Vector2(-11, 19)), (new Vector2(1, -2), new Vector2(15, -7)), (new Vector2(1, -2), new Vector2(-12, 1)) }) Scratch(a, b, 2.5f);
                // Two dots pressed at once.
                foreach (var x in new[] { -46f, 46f }) { var d = Ui.Panel("Dot", plate.transform, new Color(0.3f, 0.32f, 0.35f, 0.75f), true); d.raycastTarget = false; Ui.Place(d.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(x, 52), new Vector2(16, 16)); }
            }
            p.Paint(); return p;
        }

        void Press(Key k)
        {
            if (done) return; k.Down = true; Life.Sfx("ui_click_002", 0.4f); if (k.It.Dead) flash = 0.4f;
            int n = 0; foreach (var q in keys) if (q.Down) n++; if (n >= 2) chord = true;
        }

        void Let(Key k)
        {
            if (!k.Down) return; k.Down = false; bool any = false; foreach (var q in keys) any |= q.Down;
            if (done) return; if (chord) { if (!any) chord = false; held = 0; return; }
            var b = k.It; if (b.Here) { life.Hud.CloseModal(); return; }
            if (b.Dead || !b.Lit) { flash = 0.5f; if (!string.IsNullOrEmpty(b.Why)) life.Toast(b.Why); return; }
            done = true; life.Hud.CloseModal(); b.Pick?.Invoke();
        }

        /// For the test tour: two thumbs.
        public static void HoldTwo() { if (open == null) return; open.Press(open.keys[0]); open.Press(open.keys[open.keys.Count - 1]); }
        public static void Tap(string mark) { if (open == null) return; var k = open.keys.Find(x => x.It.Mark == mark); if (k == null) return; open.Press(k); open.Let(k); }

        void Paint()
        {
            foreach (var k in keys)
            {
                bool lit = k.It.Lit && !k.It.Dead; float on = k.Down ? 1 : k.It.Here ? 0.85f : lit ? 0.42f : 0; if (flash > 0 && k.It.Dead && k.Down) on = Mathf.PerlinNoise(Time.unscaledTime * 40, 0) * 0.5f;
                k.Ring.color = Color.Lerp(new Color(0.42f, 0.44f, 0.47f), Amber, on); k.Face.color = Color.Lerp(Cold, new Color(0.5f, 0.33f, 0.12f), on * 0.8f); k.Mark.color = Color.Lerp(new Color(0.55f, 0.57f, 0.6f, lit || k.It.Here ? 1 : 0.45f), new Color(1, 0.93f, 0.78f), Mathf.Max(on, lit ? 0.7f : 0));
                k.Sink = Mathf.MoveTowards(k.Sink, k.Down ? 1 : 0, Time.unscaledDeltaTime * 14); k.transform.localScale = Vector3.one * (1 - k.Sink * 0.07f);
            }
        }

        void Update()
        {
            flash -= Time.unscaledDeltaTime; Paint(); if (done) return;
            int n = 0; foreach (var k in keys) if (k.Down) n++;
            if (n >= 2 && both != null)
            {
                // It thinks about it: the number rolls down past anything on the panel.
                held += Time.unscaledDeltaTime; shown.text = held < 0.35f ? shown.text : "-" + Mathf.FloorToInt((held - 0.35f) * 9); box.anchoredPosition = UnityEngine.Random.insideUnitCircle * held * 5;
                if (held > 1.15f) { done = true; life.Hud.CloseModal(); both(); }
            }
            else if (held > 0) { held = 0; box.anchoredPosition = Vector2.zero; var here = keys.Find(k => k.It.Here); shown.text = here != null ? here.It.Mark : "-"; }
        }

        void OnDestroy() { if (open == this) open = null; }
    }
}
