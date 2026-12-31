using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// The game's one action menu: a dark glass wheel of pictures, like the dial in an
    /// open-world game. Tap a wedge to do it, or press, slide to a wedge and let go.
    /// Let go in the middle (or tap outside) to change your mind. More than eight choices
    /// spill onto further pages behind an arrow wedge.
    ///
    ///   RadialDial.Open(hud.Root, "Customize", items);
    public class RadialDial : MonoBehaviour
    {
        public class Item
        {
            public string Label;            // one to three words under the picture
            public string Sub;              // detail line, shown in the middle when the wedge is lit
            public string Tag;              // small gold line under the label (a price)
            public string Icon;             // ActIcons picture name; null picks one from the label
            public Sprite Art;              // your own picture instead of an icon
            public Func<Transform, GameObject> Model;   // or a photo of the real 3D thing: what to build...
            public string ModelKey;         // ...and a name for exactly that look (see Photo)
            public bool Face;               // the model is a person: shoot the face
            public Color? Swatch;           // a color chip instead of a picture (paint)
            public Color? Tint;             // the thin colored edge of the wedge
            public bool Enabled = true;     // false dims it; tapping shows Sub as the reason
            public bool Current;            // the one you already have: gold edge
            public Action Pick;
        }

        public class Options
        {
            public string Icon;             // picture in the middle before anything is lit
            public string Text;             // a situation to read, in a glass card beside the wheel
            public bool MustPick;           // no backing out
            public bool Confirm;            // first tap reads the detail in the middle, second tap does it
            public Vector2 Offset;          // wheel center, from the middle of the screen
            public float Scale = 1;
            public Action Closed;           // backed out without picking
            public Action Back;             // the page this wheel came from: shows an arrow, and any way out of the wheel goes there
        }

        const int PerPage = 8;
        const float Outer = 352, Inner = 158;
        static readonly Color Wedge = new Color(0.07f, 0.085f, 0.14f, 0.95f);
        static readonly Color WedgeOff = new Color(0.07f, 0.085f, 0.14f, 0.8f);

        class Slot { public Item Item; public DialWedge Shape, Edge; public RectTransform Face; public Text Label, Tag; public Image Lock; public float Lit; }

        RectTransform root, wheel;
        CanvasGroup group;
        List<Item> items;
        Options opt;
        readonly List<Slot> slots = new List<Slot>();
        string title;
        Text head, detail;
        Image middleArt;
        GameObject middlePhoto;
        Sprite middleDefault;
        int page, hot = -1, armed = -1, finger = -1;
        bool pressed, slid, closing, handed;
        Vector2 pressAt;
        float pop, turn;

        public bool Closing => closing;

        static (string title, int page) keep;

        public static RadialDial Open(RectTransform canvas, string title, List<Item> items, Options options = null)
        {
            var shade = Ui.Panel("Dial", canvas, new Color(0.02f, 0.03f, 0.06f, 0.62f));
            shade.sprite = null;
            Ui.Stretch(shade.rectTransform);
            var d = shade.gameObject.AddComponent<RadialDial>();
            d.root = shade.rectTransform;
            d.title = title;
            d.items = items;
            d.opt = options ?? new Options();
            if (keep.title == title && keep.page < d.Pages) d.page = keep.page;
            d.Build();
            return d;
        }

        /// Opened by holding a button: that same finger can slide onto a wedge and let go. Lifting it without sliding
        /// leaves the wheel up to be tapped.
        public void TakeOver(int byFinger)
        {
            if (byFinger < 0)
            {
                if (Input.touchCount > 0 || !Input.GetMouseButton(0)) return;
                pressAt = Input.mousePosition; pressed = handed = true; slid = false;
                return;
            }
            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i);
                if (t.fingerId != byFinger) continue;
                finger = byFinger; pressAt = t.position; pressed = handed = true; slid = false;
            }
        }

        /// For the test tours: the choice whose label starts like this, or null.
        public Item Find(string label) => items.Find(i => i.Label != null && i.Label.StartsWith(label));
        public string Title => title;
        public int Count => items.Count;
        public Item Nth(int i) => items[i];

        /// Takes the wheel away without picking anything.
        public void Close()
        {
            if (closing) return;
            closing = true;
            Destroy(gameObject);
        }

        void Build()
        {
            group = gameObject.AddComponent<CanvasGroup>();
            wheel = Ui.Rect("Wheel", root);
            var at = opt.Offset;
            if (!string.IsNullOrEmpty(opt.Text))
            {
                at += new Vector2(330, 0);
                var card = Ui.Panel("Story", root, new Color(0.07f, 0.085f, 0.14f, 0.9f), false, 1.4f);
                Ui.Place(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(1, 0.5f), new Vector2(at.x - Outer - 42, 0), new Vector2(560, 400));
                var bar = Ui.Panel("Bar", card.transform, Hud.Mint, false, 5f);
                Ui.Place(bar.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -30), new Vector2(54, 8));
                var h = Ui.Label("Title", card.transform, title, 32, Color.white, true, TextAnchor.UpperLeft);
                Fit(h, 20, 32);
                Ui.Place(h.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -52), new Vector2(500, 84));
                var t = Ui.Label("Text", card.transform, opt.Text, 27, new Color(0.88f, 0.91f, 0.97f), false, TextAnchor.UpperLeft);
                Fit(t, 17, 27);
                Ui.Place(t.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -148), new Vector2(500, 226));
            }
            Ui.Place(wheel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), at, new Vector2(Outer * 2, Outer * 2));

            var hub = Ui.Rect("Hub", wheel).gameObject.AddComponent<DialWedge>();
            hub.Set(0, Inner - 12, 0, 360, 0);
            hub.color = new Color(0.05f, 0.06f, 0.1f, 0.94f);
            hub.raycastTarget = false;
            Ui.Place(hub.rectTransform, Mid, Mid, Vector2.zero, Vector2.one * 10);

            middleArt = Picture(wheel, null, new Vector2(0, 62), 88);
            head = Ui.Label("Head", wheel, "", 28, Color.white, true);
            Fit(head, 16, 28);
            Ui.Place(head.rectTransform, Mid, Mid, new Vector2(0, -8), new Vector2(236, 66));
            detail = Ui.Label("Detail", wheel, "", 20, Hud.Gold, false);
            Fit(detail, 13, 20);
            Ui.Place(detail.rectTransform, Mid, Mid, new Vector2(0, -74), new Vector2(214, 68));
            if (opt.Back != null) BackArrow();
            middleDefault = string.IsNullOrEmpty(opt.Icon) ? ActIcons.Art(ActIcons.Name(title)) : ActIcons.Art(opt.Icon);
            FillPage();
        }

        /// The same arrow a page has, in the same corner. It's only a picture: a touch anywhere off the wheel goes back.
        void BackArrow()
        {
            float unit = Mathf.Max(0.01f, root.GetComponentInParent<Canvas>().scaleFactor); var safe = Screen.safeArea; float notch = Mathf.Max(safe.xMin, Screen.width - safe.xMax) / unit;
            var b = Ui.Panel("Back", root, new Color(0.18f, 0.23f, 0.37f, 0.97f), true); b.type = Image.Type.Simple; b.raycastTarget = false;
            Ui.Place(b.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(notch > 60 ? notch - 44 : 24, -14), new Vector2(76, 76)); Picture(b.transform, ActIcons.Art("left-arrow"), Vector2.zero, 44);
        }

        void BackOut() { Life.Sfx("ui_close_002", 0.4f); var c = opt.Back ?? opt.Closed; Close(); c?.Invoke(); }

        /// For the test tours: what a finger does. Presses the wedge whose label starts like this, or a spot off the wheel.
        public bool Press(string label)
        {
            int i = slots.FindIndex(s => s.Item.Label != null && s.Item.Label.StartsWith(label)); if (i < 0) return false;
            if (At(RectTransformUtility.WorldToScreenPoint(null, slots[i].Face.position)) != i) return false;
            Choose(i, true); return true;
        }
        public bool PressBack()
        {
            var b = root.Find("Back") as RectTransform; if (b == null || opt.MustPick || At(RectTransformUtility.WorldToScreenPoint(null, b.TransformPoint(b.rect.center))) != -2) return false;
            BackOut(); return true;
        }

        static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);

        static void Fit(Text t, int min, int max) { t.resizeTextForBestFit = true; t.resizeTextMinSize = min; t.resizeTextMaxSize = max; t.verticalOverflow = VerticalWrapMode.Truncate; }

        static Image Picture(Transform parent, Sprite s, Vector2 at, float size)
        {
            var img = Ui.Rect("Art", parent).gameObject.AddComponent<Image>();
            img.sprite = s;
            img.preserveAspect = true;
            img.raycastTarget = false;
            Ui.Place(img.rectTransform, Mid, Mid, at, new Vector2(size, size));
            return img;
        }

        int Pages => items.Count <= PerPage ? 1 : (items.Count + PerPage - 2) / (PerPage - 1);

        void FillPage()
        {
            foreach (var s in slots) { Destroy(s.Shape.gameObject); Destroy(s.Edge.gameObject); Destroy(s.Face.gameObject); }
            slots.Clear();
            hot = armed = -1;
            var show = new List<Item>();
            if (Pages == 1) show.AddRange(items);
            else
            {
                int each = PerPage - 1;
                for (int i = page * each; i < Mathf.Min(items.Count, (page + 1) * each); i++) show.Add(items[i]);
                show.Add(new Item { Label = "More", Tag = (page + 1) + " / " + Pages, Icon = "right-arrow", Pick = null });
            }
            int n = show.Count;
            float span = 360f / Mathf.Max(n, 1);
            for (int i = 0; i < n; i++) slots.Add(MakeSlot(show[i], n, i * span, span));
            Describe();
        }

        /// Middle angle is measured clockwise from the top.
        Slot MakeSlot(Item it, int n, float mid, float span)
        {
            var s = new Slot { Item = it };
            float gap = n == 1 ? 0 : 7;
            s.Shape = Ui.Rect("Wedge", wheel).gameObject.AddComponent<DialWedge>();
            s.Shape.Set(Inner, Outer, mid - span / 2, span, gap);
            s.Shape.color = it.Enabled ? Wedge : WedgeOff;
            s.Shape.raycastTarget = false;
            Ui.Place(s.Shape.rectTransform, Mid, Mid, Vector2.zero, Vector2.one * 10);
            s.Edge = Ui.Rect("Edge", wheel).gameObject.AddComponent<DialWedge>();
            s.Edge.Set(Outer - 9, Outer, mid - span / 2, span, gap);
            s.Edge.color = it.Current ? Hud.Gold : it.Tint ?? new Color(1, 1, 1, it.Enabled ? 0.22f : 0.08f);
            s.Edge.raycastTarget = false;
            Ui.Place(s.Edge.rectTransform, Mid, Mid, Vector2.zero, Vector2.one * 10);

            float a = mid * Mathf.Deg2Rad, r = (Inner + Outer) / 2 - 2;
            var dir = new Vector2(Mathf.Sin(a), Mathf.Cos(a));
            s.Face = Ui.Rect("Face", wheel);
            Ui.Place(s.Face, Mid, Mid, dir * r, new Vector2(10, 10));
            // Fewer wedges have more room, so long answers can be read right on the wheel.
            bool wordy = it.Label != null && it.Label.Length > 24;
            float width = n <= 4 ? 164 : n <= 6 ? 172 : 146;
            float art = wordy ? 58 : n <= 6 ? 92 : 80;
            float labelH = wordy ? 104 : 46;
            bool tag = !string.IsNullOrEmpty(it.Tag);
            // The price sits right under the last line of the label.
            s.Label = Ui.Label("Label", s.Face, it.Label, 21, new Color(1, 1, 1, it.Enabled || it.Current ? 1 : 0.5f), true, TextAnchor.UpperCenter);
            var lay = s.Label.GetGenerationSettings(new Vector2(width, 0));
            labelH = Mathf.Min(labelH, s.Label.cachedTextGeneratorForLayout.GetPreferredHeight(it.Label ?? "", lay) / s.Label.pixelsPerUnit + 3);
            float total = art + 4 + labelH + (tag ? 24 : 0), y = total / 2;
            float dim = it.Enabled || it.Current ? 1 : 0.35f;
            if (it.Model != null)
            {
                art = it.Face ? 96 : n <= 6 ? 124 : 104;
                var frame = Ui.Panel("Frame", s.Face, new Color(0.17f, 0.2f, 0.28f, 1), true); frame.type = Image.Type.Simple; frame.raycastTarget = false;
                Ui.Place(frame.rectTransform, Mid, Mid, new Vector2(0, y - 92 / 2 + 6), Vector2.one * art);
                frame.gameObject.AddComponent<Mask>();
                Photo.Into(frame.transform, Mid, Vector2.zero, new Vector2(art, art), it.ModelKey, new Color(0.17f, 0.2f, 0.28f), it.Model, it.Face ? 170 : 215, it.Face ? 2 : 14, it.Face);
                art = 92;
            }
            else if (it.Swatch.HasValue)
            {
                var ring = Ui.Panel("Chip", s.Face, new Color(1, 1, 1, 0.9f * dim), true); ring.type = Image.Type.Simple; ring.raycastTarget = false;
                Ui.Place(ring.rectTransform, Mid, Mid, new Vector2(0, y - art / 2), Vector2.one * art * 0.9f);
                var chip = Ui.Panel("Color", ring.transform, new Color(it.Swatch.Value.r, it.Swatch.Value.g, it.Swatch.Value.b, 1), true); chip.type = Image.Type.Simple; chip.raycastTarget = false;
                Ui.Stretch(chip.rectTransform, 5, 5, 5, 5);
            }
            else Picture(s.Face, it.Art != null ? it.Art : ArtOf(it), new Vector2(0, y - art / 2), art).color = new Color(1, 1, 1, dim);
            y -= art + 4;
            Fit(s.Label, 13, 21);
            Ui.Place(s.Label.rectTransform, Mid, new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(width, labelH));
            y -= labelH;
            if (tag)
            {
                s.Tag = Ui.Label("Tag", s.Face, it.Tag, 20, new Color(Hud.Gold.r, Hud.Gold.g, Hud.Gold.b, it.Enabled ? 1 : 0.5f), true);
                Fit(s.Tag, 12, 20);
                Ui.Place(s.Tag.rectTransform, Mid, new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(width, 24));
            }
            if (!it.Enabled && !it.Current) s.Lock = Picture(s.Face, ActIcons.Art("locked"), new Vector2(art * 0.42f, total / 2 - art * 0.78f), 34);
            return s;
        }

        static Sprite ArtOf(Item it) => ActIcons.Art(it.Icon) ?? ActIcons.For(it.Label, it.Sub);

        void Describe()
        {
            var it = hot >= 0 ? slots[hot].Item : null;
            bool story = !string.IsNullOrEmpty(opt.Text);
            head.text = it != null ? it.Label : story ? "What do you do?" : title;
            string sub = it != null ? it.Sub ?? it.Tag ?? "" : "";
            if (it != null && armed == hot && it.Enabled) sub += (sub == "" ? "" : "\n") + "Tap again to confirm";
            detail.text = sub;
            detail.color = it != null && !it.Enabled ? Hud.Coral : Hud.Gold;
            var s = it == null ? middleDefault : it.Swatch.HasValue ? null : it.Art != null ? it.Art : ArtOf(it);
            if (middlePhoto != null) Destroy(middlePhoto);
            if (it != null && it.Model != null)
            {
                s = null;
                var hold = Ui.Rect("Photo", wheel);
                Ui.Place(hold, Mid, Mid, new Vector2(0, 62), new Vector2(104, 104));
                Photo.Into(hold, Mid, Vector2.zero, new Vector2(104, 104), it.ModelKey, new Color(0.17f, 0.2f, 0.28f), it.Model, it.Face ? 170 : 215, it.Face ? 2 : 14, it.Face);
                var round = hold.gameObject.AddComponent<Image>(); round.sprite = Ui.Circle; round.raycastTarget = false;
                hold.gameObject.AddComponent<Mask>().showMaskGraphic = false;
                middlePhoto = hold.gameObject;
            }
            middleArt.enabled = s != null;
            middleArt.sprite = s;
            middleArt.color = new Color(1, 1, 1, it != null && !it.Enabled ? 0.4f : 1);
        }

        void Light(int i)
        {
            if (hot == i) return;
            hot = i;
            if (i >= 0) Life.Sfx("ui_click_002", 0.25f);
            Describe();
        }

        /// The wedge under a screen point: -1 for the middle, -2 for off the wheel.
        int At(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(wheel, screen, null, out var p);
            float r = p.magnitude;
            if (r < Inner - 8) return -1;
            if (r > Outer + 26 || slots.Count == 0) return -2;
            float deg = Mathf.Repeat(Mathf.Atan2(p.x, p.y) * Mathf.Rad2Deg, 360), span = 360f / slots.Count;
            return Mathf.FloorToInt(Mathf.Repeat(deg + span / 2, 360) / span) % slots.Count;
        }

        bool Pointer(out Vector2 at, out bool down, out bool up)
        {
            at = Input.mousePosition; down = up = false;
            if (Input.touchCount == 0 && finger < 0)
            {
                down = Input.GetMouseButtonDown(0); up = Input.GetMouseButtonUp(0);
                return down || up || Input.GetMouseButton(0);
            }
            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i);
                if (finger < 0 && t.phase == TouchPhase.Began) finger = t.fingerId;
                if (t.fingerId != finger) continue;
                at = t.position;
                down = t.phase == TouchPhase.Began;
                up = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled;
                if (up) finger = -1;
                return true;
            }
            finger = -1;
            return false;
        }

        void Update()
        {
            if (closing) return;
            float dt = Time.unscaledDeltaTime;
            pop = Mathf.MoveTowards(pop, 1, dt * 7);
            float k = 1 - Mathf.Pow(1 - pop, 3);
            group.alpha = k;
            turn = Mathf.Lerp(-14, 0, k);
            wheel.localScale = Vector3.one * opt.Scale * Mathf.Lerp(0.72f, 1, k);
            wheel.localRotation = Quaternion.Euler(0, 0, turn);
            for (int i = 0; i < slots.Count; i++)
            {
                var s = slots[i];
                float want = i == hot ? 1 : 0;
                if (Mathf.Approximately(s.Lit, want)) continue;
                s.Lit = Mathf.MoveTowards(s.Lit, want, dt * 9);
                var on = s.Item.Enabled ? Hud.Mint : new Color(0.42f, 0.18f, 0.22f, 0.92f);
                s.Shape.color = Color.Lerp(s.Item.Enabled ? Wedge : WedgeOff, on, s.Lit);
                s.Shape.rectTransform.localScale = s.Edge.rectTransform.localScale = Vector3.one * Mathf.Lerp(1, 1.045f, s.Lit);
                s.Face.localScale = Vector3.one * Mathf.Lerp(1, 1.1f, s.Lit);
                if (s.Item.Enabled) { s.Label.color = Color.Lerp(Color.white, Hud.Ink, s.Lit); if (s.Tag != null) s.Tag.color = Color.Lerp(Hud.Gold, Hud.Ink, s.Lit); }
            }

            if (!Pointer(out var at, out bool down, out bool up)) { pressed = false; return; }
            if (down) { pressed = true; slid = handed = false; pressAt = at; }
            if (!pressed) return;   // the touch that opened the wheel doesn't count
            if ((at - pressAt).magnitude > Mathf.Max(24, Screen.height * 0.04f)) slid = true;
            int over = At(at);
            if (handed && !slid) { if (up) pressed = handed = false; return; }      // the finger that opened it, not going anywhere yet
            if (!up) { if (over >= 0 || slid) Light(Mathf.Max(-1, over)); return; }
            pressed = handed = false;
            if (over >= 0) Choose(over, slid);
            else if (over == -1 && !slid && armed >= 0) Choose(armed, true);
            else if (over == -2 && !slid && !opt.MustPick) BackOut();
            else if (slid) { armed = -1; Light(-1); }
        }

        void Choose(int i, bool sure)
        {
            var it = slots[i].Item;
            Light(i);
            if (it.Pick == null && it.Icon == "right-arrow" && Pages > 1)
            {
                Life.Sfx("ui_open_002", 0.4f);
                page = (page + 1) % Pages;
                FillPage();
                return;
            }
            if (!it.Enabled) { armed = -1; Describe(); Life.Sfx("ui_error_004", 0.4f); return; }
            if (opt.Confirm && !sure && armed != i) { armed = i; Describe(); Life.Sfx("ui_click_002", 0.4f); return; }
            Life.Sfx("ui_select_003", 0.5f);
            Close();
            // If the pick opens this same dial again, it comes back on the page you were on.
            keep = (title, page);
            it.Pick?.Invoke();
            keep = (null, 0);
        }

        /// Lights a wedge for a screenshot.
        public void Preview(int i) { if (i < slots.Count) Light(i); }
    }

    /// A smooth-edged slice of a ring, drawn as its own mesh so it's crisp at any size.
    /// Angles are degrees clockwise from the top.
    [RequireComponent(typeof(CanvasRenderer))]
    public class DialWedge : MaskableGraphic
    {
        float r0, r1, start, span, gap;

        public void Set(float inner, float outer, float startDeg, float spanDeg, float gapPx) { r0 = inner; r1 = outer; start = startDeg; span = spanDeg; gap = gapPx; SetVerticesDirty(); }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (r1 <= 0) return;
            const float soft = 1.6f;
            int steps = Mathf.Max(4, Mathf.CeilToInt(span / 3));
            float[] radii = r0 > 0 ? new[] { r0 - soft, r0, r1, r1 + soft } : new[] { 0f, 0f, r1, r1 + soft };
            float[] fade = r0 > 0 ? new[] { 0f, 1f, 1f, 0f } : new[] { 1f, 1f, 1f, 0f };
            bool whole = span >= 359.9f;
            int cols = whole ? steps + 1 : steps + 3;
            for (int c = 0; c < cols; c++)
            {
                for (int k = 0; k < 4; k++)
                {
                    float r = Mathf.Max(radii[k], 0.01f), deg, side = 1;
                    if (whole) deg = start + span * c / steps;
                    else
                    {
                        // The gap is the same number of pixels all the way out, so the sides stay parallel.
                        float cut = gap / 2 / r * Mathf.Rad2Deg, feather = soft / r * Mathf.Rad2Deg;
                        if (c == 0) { deg = start + cut - feather; side = 0; }
                        else if (c == cols - 1) { deg = start + span - cut + feather; side = 0; }
                        else deg = Mathf.Lerp(start + cut, start + span - cut, (c - 1) / (float)steps);
                    }
                    float a = deg * Mathf.Deg2Rad;
                    Color col = color; col.a *= fade[k] * side;
                    vh.AddVert(new Vector3(Mathf.Sin(a) * r, Mathf.Cos(a) * r), col, Vector2.zero);
                }
                if (c == 0) continue;
                int b = c * 4, p = b - 4;
                for (int k = 0; k < 3; k++) { vh.AddTriangle(p + k, p + k + 1, b + k + 1); vh.AddTriangle(p + k, b + k + 1, b + k); }
            }
        }
    }
}
