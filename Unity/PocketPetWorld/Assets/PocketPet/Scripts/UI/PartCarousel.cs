using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketPet
{
    /// Rendered part pictures (Resources/PocketPet/PartArt/*.png, made in Blender by Tools/blender/parts.py).
    public static class PartArt
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        public static Sprite Get(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (cache.TryGetValue(name, out var s)) return s;
            var tex = Resources.Load<Texture2D>("PocketPet/PartArt/" + name);
            s = tex != null ? Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100) : null;
            cache[name] = s;
            return s;
        }
    }

    /// Calls back when its object goes away (an overlay closed by anyone).
    public class UiGone : MonoBehaviour
    {
        public Action Gone;
        void OnDestroy() { var g = Gone; Gone = null; g?.Invoke(); }
    }

    /// A swipeable strip of big glass cards along the bottom of the screen, snapping to the one in the
    /// middle, with one big action button under it. Each card shows a picture (or a color swatch),
    /// a name, a sub line, stage pips and a price. Built for the auto shop; any shop can use it.
    public class PartCarousel : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        public class Card
        {
            public string Title = "", Sub = "", Price = "", Tag;   // Tag: a small badge such as "INSTALLED"
            public Sprite Art;
            public Color ArtTint = Color.white;
            public Color? Swatch;
            public int Pips = -1, MaxPips = 3;                    // -1: no pips
            public string Shot; public Func<Transform, GameObject> Model; public float Turn = 90, Tip = 8;   // a photo of the real thing instead of art
            public bool Dim;                                      // can't be picked right now
        }

        const float Step = 236, CardW = 214, CardH = 262;

        List<Card> cards = new List<Card>();
        readonly List<RectTransform> views = new List<RectTransform>();
        RectTransform strip;
        Text heading, actionLabel;
        Image actionBg;
        Button actionBtn;
        float offset, velocity;
        bool dragging;
        int focus = -1;
        Action<int> onFocus, onPress;
        Func<int, (string label, Color color, bool ok)> buttonFor;

        public int Focus => focus;

        public static PartCarousel Open(RectTransform parent, string title, List<Card> cards, int start,
            Action<int> onFocus, Func<int, (string label, Color color, bool ok)> buttonFor, Action<int> onPress)
        {
            var root = Ui.Rect("Carousel", parent);
            root.anchorMin = new Vector2(0, 0); root.anchorMax = new Vector2(1, 0); root.pivot = new Vector2(0.5f, 0);
            root.anchoredPosition = new Vector2(0, 18); root.sizeDelta = new Vector2(0, CardH + 140);
            var hit = root.gameObject.AddComponent<Image>(); hit.color = new Color(0, 0, 0, 0);   // catches swipes across the strip
            var c = root.gameObject.AddComponent<PartCarousel>();
            c.heading = Ui.Label("Heading", root, title, 30, Color.white, true, TextAnchor.LowerLeft);
            Ui.Place(c.heading.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(60, 0), new Vector2(900, 40));
            c.heading.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.6f);
            c.strip = Ui.Rect("Cards", root);
            Ui.Place(c.strip, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -50), new Vector2(0, CardH));
            // The action button, and arrows for anyone who'd rather tap than swipe.
            c.actionBg = Ui.Panel("Action", root, Hud.Mint, false, 1.4f);
            Ui.Shadow(c.actionBg, 0.35f, 5);
            Ui.Place(c.actionBg.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 6), new Vector2(400, 76));
            c.actionBtn = c.actionBg.gameObject.AddComponent<Button>();
            c.actionBtn.onClick.AddListener(() => c.Press());
            c.actionLabel = Ui.Label("Label", c.actionBg.transform, "", 30, Hud.Ink, true);
            Ui.Stretch(c.actionLabel.rectTransform);
            Hud.RoundButton(root, "swap", Hud.Glass, Color.white, 76, () => c.Nudge(-1), out var left);
            Ui.Place(left.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-300, 12), new Vector2(76, 76));
            left.transform.GetChild(0).localScale = new Vector3(-1, 1, 1);
            Hud.RoundButton(root, "swap", Hud.Glass, Color.white, 76, () => c.Nudge(1), out var right);
            Ui.Place(right.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(300, 12), new Vector2(76, 76));
            c.onFocus = onFocus; c.buttonFor = buttonFor; c.onPress = onPress;
            c.Show(cards, start, title);
            return c;
        }

        /// New cards (after a purchase, or a different part); keeps the strip where it is.
        public void Show(List<Card> list, int start, string title = null)
        {
            if (title != null) heading.text = title;
            foreach (var v in views) if (v != null) Destroy(v.gameObject);
            views.Clear();
            cards = list ?? new List<Card>();
            for (int i = 0; i < cards.Count; i++) views.Add(Build(cards[i]));
            start = Mathf.Clamp(start, 0, Mathf.Max(0, cards.Count - 1));
            offset = start; velocity = 0;
            focus = -1;
            SetFocus(start, false);
            Layout();
        }

        RectTransform Build(Card c)
        {
            var bg = Ui.Panel("Card", strip, new Color(0.08f, 0.1f, 0.17f, 0.9f), false, 1.6f);
            Ui.Shadow(bg, 0.35f, 6);
            var r = bg.rectTransform;
            Ui.Place(r, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(CardW, CardH));
            var glow = Ui.Panel("Glow", r, new Color(1, 1, 1, 0.06f), false, 1.6f);
            Ui.Place(glow.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(CardW - 16, 140));
            glow.raycastTarget = false;
            if (c.Swatch.HasValue)
            {
                var sw = Ui.Panel("Swatch", r, c.Swatch.Value, true);
                Ui.Shadow(sw, 0.4f, 4);
                Ui.Place(sw.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -78), new Vector2(108, 108));
                var shine = Ui.Panel("Shine", sw.transform, new Color(1, 1, 1, 0.22f), true);
                Ui.Place(shine.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-18, 22), new Vector2(46, 30));
                sw.raycastTarget = shine.raycastTarget = false;
            }
            if (c.Art != null)
            {
                var art = new GameObject("Art", typeof(RectTransform)).AddComponent<Image>();
                art.transform.SetParent(r, false);
                art.sprite = c.Art; art.preserveAspect = true; art.color = c.ArtTint; art.raycastTarget = false;
                Ui.Place(art.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -78), new Vector2(148, 148));
            }
            if (c.Model != null) Photo.Into(r, new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(CardW - 16, 140), c.Shot, new Color(0.17f, 0.19f, 0.25f), c.Model, c.Turn, c.Tip);
            var t = Ui.Label("Title", r, c.Title, 20, c.Dim ? Hud.Muted : Color.white, true, TextAnchor.UpperCenter);
            Ui.Place(t.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -154), new Vector2(CardW - 16, 52));
            var s = Ui.Label("Sub", r, c.Sub, 16, Hud.Muted, false, TextAnchor.UpperCenter);
            Ui.Place(s.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -204), new Vector2(CardW - 16, 22));
            if (c.Pips >= 0)
                for (int p = 0; p < c.MaxPips; p++)
                {
                    var pip = Ui.Panel("Pip", r, p < c.Pips ? Hud.Gold : new Color(1, 1, 1, 0.14f), false, 3f);
                    pip.raycastTarget = false;
                    Ui.Place(pip.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2((p - (c.MaxPips - 1) / 2f) * 34, -12), new Vector2(28, 8));
                }
            var price = Ui.Label("Price", r, c.Price, 21, c.Tag != null ? Hud.Mint : Hud.Gold, true, TextAnchor.LowerCenter);
            Ui.Place(price.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(CardW - 20, 30));
            if (c.Tag != null)
            {
                var tag = Ui.Panel("Tag", r, Hud.Mint, false, 3f);
                tag.raycastTarget = false;
                Ui.Place(tag.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-10, -24), new Vector2(118, 30));
                var tl = Ui.Label("T", tag.transform, c.Tag, 15, Hud.Ink, true);
                Ui.Stretch(tl.rectTransform);
            }
            r.gameObject.AddComponent<CanvasGroup>();
            var ring = r.gameObject.AddComponent<Outline>();
            ring.effectColor = new Color(Hud.Mint.r, Hud.Mint.g, Hud.Mint.b, 0); ring.effectDistance = new Vector2(4, -4);
            return r;
        }

        void Nudge(int d)
        {
            if (cards.Count == 0) return;
            int to = Mathf.Clamp(Mathf.RoundToInt(offset) + d, 0, cards.Count - 1);
            velocity = 0;
            SetFocus(to, true);
        }

        void SetFocus(int i, bool sound)
        {
            if (cards.Count == 0) { actionBg.gameObject.SetActive(false); return; }
            i = Mathf.Clamp(i, 0, cards.Count - 1);
            target = i;
            if (i == focus) return;
            focus = i;
            if (sound) Life.Sfx("ui_click_002", 0.35f);
            onFocus?.Invoke(i);
            RefreshButton();
        }
        int target;

        public void RefreshButton()
        {
            if (focus < 0 || buttonFor == null) return;
            var (label, color, ok) = buttonFor(focus);
            actionBg.gameObject.SetActive(!string.IsNullOrEmpty(label));
            actionLabel.text = label ?? "";
            actionBg.color = ok ? color : new Color(1, 1, 1, 0.16f);
            actionLabel.color = ok ? Hud.Ink : Hud.Muted;
            actionBtn.interactable = ok;
        }

        void Press()
        {
            if (focus < 0) return;
            var (_, _, ok) = buttonFor(focus);
            if (!ok) { Life.Sfx("ui_error_004", 0.4f); return; }
            onPress?.Invoke(focus);
        }

        void Update()
        {
            if (!dragging)
            {
                if (Mathf.Abs(velocity) > 0.05f)
                {
                    offset = Mathf.Clamp(offset + velocity * Time.unscaledDeltaTime, -0.3f, cards.Count - 0.7f);
                    velocity *= Mathf.Exp(-Time.unscaledDeltaTime * 6);
                    if (Mathf.Abs(velocity) < 1.2f) { velocity = 0; SetFocus(Mathf.RoundToInt(offset), true); }
                }
                else offset = Mathf.Lerp(offset, target, 1 - Mathf.Exp(-Time.unscaledDeltaTime * 12));
            }
            Layout();
        }

        void Layout()
        {
            for (int i = 0; i < views.Count; i++)
            {
                var v = views[i];
                if (v == null) continue;
                float d = i - offset;
                v.anchoredPosition = new Vector2(d * Step, 0);
                float near = Mathf.Clamp01(1 - Mathf.Abs(d));
                v.localScale = Vector3.one * (0.84f + 0.16f * near);
                var ring = v.GetComponent<Outline>();
                if (ring != null) { var c = ring.effectColor; c.a = i == focus ? 0.95f : 0; ring.effectColor = c; }
                var g = v.GetComponent<CanvasGroup>();
                if (g != null) g.alpha = Mathf.Lerp(0.55f, 1f, near) * (cards[i].Dim ? 0.75f : 1f);
            }
        }

        public void OnBeginDrag(PointerEventData e) { dragging = true; velocity = 0; }
        public void OnDrag(PointerEventData e)
        {
            float d = -e.delta.x / (Step * transform.lossyScale.x);
            offset = Mathf.Clamp(offset + d, -0.4f, cards.Count - 0.6f);
            velocity = d / Mathf.Max(0.001f, Time.unscaledDeltaTime);
        }
        public void OnEndDrag(PointerEventData e)
        {
            dragging = false;
            if (Mathf.Abs(velocity) < 2f) { velocity = 0; SetFocus(Mathf.RoundToInt(offset), true); }
            else velocity = Mathf.Clamp(velocity, -18, 18);
        }

        /// A tap on a side card brings it to the middle.
        public void OnPointerClick(PointerEventData e)
        {
            if (e.dragging) return;
            for (int i = 0; i < views.Count; i++)
                if (views[i] != null && RectTransformUtility.RectangleContainsScreenPoint(views[i], e.position, e.pressEventCamera))
                { velocity = 0; SetFocus(i, true); return; }
        }
    }
}
