using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketPet
{
    /// The old stone up close: the line cut in it, with the dots for every letter worn into the granite under
    /// it, and the five tiles. Press them in the order of the last word and something underneath lets go.
    public class StonePanel : MonoBehaviour
    {
        class Tile : MonoBehaviour, IPointerDownHandler { public StonePanel Panel; public int At; public Image Face; public bool In; public float Sink; public void OnPointerDown(PointerEventData e) => Panel.Press(this); }

        static StonePanel open;
        Life life; Action done; readonly List<Tile> tiles = new List<Tile>(); string typed = ""; float wrong, right = -1; RectTransform slab;
        static readonly Color Granite = new Color(0.40f, 0.385f, 0.37f), Brass = new Color(0.86f, 0.68f, 0.36f);

        public static void Open(Life life, Action done)
        {
            var layer = life.Hud.OpenOverlay("The old stone"); var shade = Ui.Panel("Shade", layer, new Color(0.02f, 0.02f, 0.02f, 0.5f)); shade.sprite = null; Ui.Stretch(shade.rectTransform); shade.gameObject.AddComponent<Button>().onClick.AddListener(life.Hud.CloseModal);
            var p = layer.gameObject.AddComponent<StonePanel>(); open = p; p.life = life; p.done = done;
            var s = Ui.Panel("Stone", layer, Granite); Ui.Place(s.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(980, 620)); Ui.Shadow(s, 0.5f, 18); p.slab = s.rectTransform;
            // Speckles in the granite, always the same ones.
            var rnd = new System.Random(7); for (int i = 0; i < 170; i++) { float g = (float)rnd.NextDouble(); var d = Ui.Panel("Fleck", s.transform, new Color(g, g, g, 0.10f), true); d.raycastTarget = false; float r = 3 + (float)rnd.NextDouble() * 9; Ui.Place(d.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(16 + (float)rnd.NextDouble() * 930, 16 + (float)rnd.NextDouble() * 570), new Vector2(r, r)); }
            const string line = "LOOK BELOW"; const float step = 88;
            for (int i = 0; i < line.Length; i++)
            {
                if (line[i] == ' ') continue; float x = (i - (line.Length - 1) / 2f) * step;
                foreach (var (off, c) in new[] { (new Vector2(2, -2.5f), new Color(1, 1, 1, 0.22f)), (Vector2.zero, new Color(0.13f, 0.12f, 0.11f)) }) { var t = Ui.Label("Letter", s.transform, line[i].ToString(), 88, c, true); t.raycastTarget = false; Ui.Place(t.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(x, -40) + off, new Vector2(90, 104)); }
                Dots(s.transform, Workplace.Braille(line[i]), new Vector2(0.5f, 1), new Vector2(x, -196), 9, 21, new Color(0.17f, 0.16f, 0.15f));
            }
            for (int i = 0; i < 5; i++)
            {
                var f = Ui.Panel("Tile", s.transform, new Color(0.27f, 0.26f, 0.25f)); var t = f.gameObject.AddComponent<Tile>(); t.Panel = p; t.At = i; t.Face = f; Ui.Place(f.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2((i - 2) * 178, 176), new Vector2(158, 226)); Ui.Shadow(f, 0.45f, 9);
                Dots(f.transform, Workplace.Braille(Workplace.StoneTiles[i]), new Vector2(0.5f, 0.5f), Vector2.zero, 30, 62, Brass); p.tiles.Add(t);
            }
        }

        static void Dots(Transform on, int dots, Vector2 anchor, Vector2 mid, float size, float gap, Color c)
        {
            for (int d = 0; d < 6; d++) if ((dots >> d & 1) != 0) { var b = Ui.Panel("Dot", on, c, true); b.raycastTarget = false; Ui.Place(b.rectTransform, anchor, new Vector2(0.5f, 0.5f), mid + new Vector2((d / 3 - 0.5f) * gap, (1 - d % 3) * gap), new Vector2(size, size)); }
        }

        void Press(Tile t)
        {
            if (right >= 0 || wrong > 0 || t.In) return;
            t.In = true; typed += Workplace.StoneTiles[t.At]; AirSounds.Under("stone_tap", 0.7f);
            if (typed.Length < 5) return;
            if (typed == Workplace.StoneWord) right = 0; else { wrong = 0.7f; Life.Sfx("ui_error_004", 0.4f); }
        }

        /// For the test tour.
        public static void Spell(string word) { if (open == null) return; foreach (var c in word) open.Press(open.tiles[Workplace.StoneTiles.IndexOf(c)]); }
        public static bool IsOpen => open != null;

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            foreach (var t in tiles) { t.Sink = Mathf.MoveTowards(t.Sink, t.In ? 1 : 0, dt * 9); t.transform.localScale = Vector3.one * (1 - t.Sink * 0.08f); t.Face.color = Color.Lerp(new Color(0.27f, 0.26f, 0.25f), right >= 0 ? new Color(0.45f, 0.36f, 0.2f) : new Color(0.17f, 0.165f, 0.16f), t.Sink); }
            if (wrong > 0) { wrong -= dt; slab.anchoredPosition = new Vector2(Mathf.Sin(wrong * 60) * 7 * wrong, 0); if (wrong <= 0) { typed = ""; foreach (var t in tiles) t.In = false; slab.anchoredPosition = Vector2.zero; } }
            if (right < 0) return;
            right += dt; slab.anchoredPosition = UnityEngine.Random.insideUnitCircle * 5; if (right > 0.8f) { var go = done; right = -100; life.Hud.CloseModal(); go(); }
        }

        void OnDestroy() { if (open == this) open = null; }
    }
}
