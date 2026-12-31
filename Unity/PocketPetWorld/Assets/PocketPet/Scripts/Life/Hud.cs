using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketPet
{
    /// The interface: one line with the time and your money, whichever needs are low, the
    /// phone at the right edge, the thumbstick, the action queue, the action dial,
    /// speech and thought bubbles, and panels for skills, phone, mail and wardrobe.
    public class Hud : MonoBehaviour
    {
        public static readonly Color Glass = new Color(0.09f, 0.11f, 0.18f, 0.82f);
        public static readonly Color GlassLight = new Color(1, 1, 1, 0.95f);
        public static readonly Color Text = Color.white;
        public static readonly Color Muted = Shapes.Hex("#AEB8CC");
        public static readonly Color Mint = Shapes.Hex("#3DDC97");
        public static readonly Color Gold = Shapes.Hex("#FFD166");
        public static readonly Color Coral = Shapes.Hex("#FF6B6B");
        public static readonly Color Ink = Shapes.Hex("#1B2133");

        public RectTransform Root { get; private set; }
        public Canvas Canvas { get; private set; }
        Life life;
        Camera cam;

        // Clock
        Text timeLabel; RectTransform timePill;
        Image phoneBadge;
        Text phoneBadgeText;

        public void SetPhoneBadge(int n)
        {
            if (phoneBadge == null) return;
            phoneBadge.gameObject.SetActive(n > 0);
            phoneBadgeText.text = n > 9 ? "9+" : n.ToString();
        }
        // Needs
        RectTransform needsPanel;
        readonly Image[] needFills = new Image[6];
        static readonly string[] NeedPicture = { "hamburger", "high-voltage", "shower", "toilet", "video-game", "speech-balloon" };
        readonly RectTransform[] needAt = new RectTransform[6];
        // Queue
        RectTransform queueRow;
        readonly List<(Image bg, Text label, Image bar, Image barBg)> chips = new List<(Image, Text, Image, Image)>();
        // Bubbles and toasts
        RectTransform bubble; Text bubbleText; float bubbleLeft; Image bubbleDot;
        RectTransform reply; Text replyText; float replyLeft; Image replyDot; Func<Vector3> replyAt;
        RectTransform toast; Text toastText; Image toastBg; float toastLeft;
        readonly Queue<(string, bool)> toasts = new Queue<(string, bool)>();
        // Panels
        RectTransform modal; public RectTransform PageUp => modal;
        public Joystick Stick { get; private set; }
        RectTransform walkUi;
        /// The thumbstick is always there on foot; it only hides while you drive.
        public bool Walking => !DrivingUi;

        public event Action<int> SpeedPicked;
        public event Action PhonePressed, PhoneHeld, TimePressed;
        /// Picks how fast time goes, as the old clock buttons did.
        public void PickSpeed(int speed) => SpeedPicked?.Invoke(speed);
        /// The stick is locked on running, or let go again.
        public event Action<bool> RunToggled;
        HudPress phonePress;
        public void SlideFromPhone() { if (dial != null) dial.TakeOver(phonePress.Finger); }
        public event Action BikePressed;
        /// Riding something: the big button gets you off.
        public bool OnBike { get; private set; }
        public void ShowBike(bool on) => OnBike = on;
        public void HopOff() => BikePressed?.Invoke();
        public event Action<int> CancelPressed;

        public static Hud Build(Transform parent, Life life, Camera cam)
        {
            if (FindFirstObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.transform.SetParent(parent, false);
                es.AddComponent<EventSystem>();
                es.AddComponent<TapWatch>();
            }
            var go = new GameObject("Hud");
            go.transform.SetParent(parent, false);
            var h = go.AddComponent<Hud>();
            h.life = life;
            h.cam = cam;
            h.Canvas = go.AddComponent<Canvas>();
            h.Canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            h.Canvas.sortingOrder = 10;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1800, 830);
            scaler.matchWidthOrHeight = 1f;
            go.AddComponent<GraphicRaycaster>();
            h.Root = (RectTransform)go.transform;
            h.BuildAll();
            return h;
        }

        // ---------- Small builders ----------

        public static RectTransform SafeArea(RectTransform root)
        {
            var r = Ui.Rect("Safe", root);
            Ui.Stretch(r);
            var safe = Screen.safeArea;
            if (Screen.width > 0 && Screen.height > 0)
            {
                r.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
                r.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
            }
            return r;
        }

        public static Image Card(string name, Transform parent, Color color)
        {
            var img = Ui.Panel(name, parent, color, false, 1.6f);
            Ui.Shadow(img, 0.25f, 6);
            return img;
        }

        public static Button RoundButton(Transform parent, string icon, Color bg, Color fg, float size, Action click, out Image image)
        {
            image = Ui.Panel(icon, parent, bg, true);
            Ui.Shadow(image, 0.25f, 5);
            var b = image.gameObject.AddComponent<Button>();
            var colors = b.colors; colors.pressedColor = new Color(0.8f, 0.8f, 0.85f); colors.fadeDuration = 0.05f; b.colors = colors;
            b.onClick.AddListener(() => { Life.Sfx("ui_click_002", 0.5f); click?.Invoke(); });
            var ic = new GameObject("Icon", typeof(RectTransform)).AddComponent<Image>();
            ic.transform.SetParent(image.transform, false);
            ic.sprite = Icons.Get(icon);
            ic.color = fg;
            ic.raycastTarget = false;
            Ui.Place(ic.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * size * 0.5f);
            return b;
        }

        /// A round button that does one thing on a tap and shows more when it's held.
        public static HudPress PressButton(Transform parent, string icon, Color bg, Color fg, float size, Action tap, Action hold, out Image image)
        {
            image = Ui.Panel(icon, parent, bg, true); image.type = Image.Type.Simple;
            Ui.Shadow(image, 0.25f, 5);
            var ic = Art(image.transform, Icons.Get(icon), Vector2.zero, size * 0.5f); ic.color = fg;
            var p = image.gameObject.AddComponent<HudPress>(); p.Tap = tap; p.Hold = hold;
            return p;
        }

        /// The picture at the top of a card: a colored panel with a big piece of art on it.
        public static Image ArtBand(Transform card, Vector2 pos, Vector2 size, Color color, Sprite art, float artSize)
        {
            var band = Ui.Panel("Band", card, color, false, 1.6f);
            Ui.Place(band.rectTransform, new Vector2(0, 1), new Vector2(0, 1), pos, size);
            var glow = Ui.Panel("Glow", band.transform, new Color(1, 1, 1, 0.14f), true); glow.type = Image.Type.Simple; glow.raycastTarget = false;
            Ui.Place(glow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * Mathf.Min(Mathf.Min(size.x, size.y) * 0.98f, artSize * 1.25f));
            Art(band.transform, art, Vector2.zero, artSize);
            return band;
        }

        /// A picture, centered at an offset from the middle of its parent.
        public static Image Art(Transform parent, Sprite art, Vector2 at, float size)
        {
            var ic = Ui.Rect("Icon", parent).gameObject.AddComponent<Image>();
            ic.sprite = art; ic.raycastTarget = false; ic.preserveAspect = true;
            Ui.Place(ic.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), at, Vector2.one * size);
            return ic;
        }

        /// Lets a label shrink to fit its box instead of spilling out.
        public static void Fit(Text t, int min) { t.resizeTextForBestFit = true; t.resizeTextMinSize = min; t.resizeTextMaxSize = t.fontSize; t.verticalOverflow = VerticalWrapMode.Truncate; }

        public static Button Pill(Transform parent, string text, Color bg, Color fg, int fontSize, Action click)
        {
            var b = Ui.Button(text, parent, text, bg, fg, fontSize, () => { Life.Sfx("ui_click_002", 0.5f); click?.Invoke(); });
            ((Image)b.targetGraphic).pixelsPerUnitMultiplier = 1.4f;
            return b;
        }

        Image Bar(Transform parent, Vector2 pos, Vector2 size, Color fill, out Image bg)
        {
            bg = Ui.Panel("Bar", parent, new Color(1, 1, 1, 0.12f), false, 4f);
            Ui.Place(bg.rectTransform, new Vector2(0, 1), new Vector2(0, 1), pos, size);
            var f = Ui.Panel("Fill", bg.transform, fill, false, 4f);
            f.rectTransform.anchorMin = Vector2.zero;
            f.rectTransform.anchorMax = new Vector2(1, 1);
            f.rectTransform.pivot = new Vector2(0, 0.5f);
            f.rectTransform.offsetMin = Vector2.zero;
            f.rectTransform.offsetMax = Vector2.zero;
            return f;
        }

        static void SetFill(Image fill, float t)
        {
            var r = fill.rectTransform;
            r.anchorMax = new Vector2(Mathf.Clamp(t, 0.06f, 1), 1);
        }

        // ---------- Layout ----------

        RectTransform safe;
        public RectTransform Safe => safe;
        readonly List<GameObject> homeUi = new List<GameObject>();
        public bool DrivingUi { get; private set; }

        /// Swaps the at-home controls out for the driving dashboard and back.
        public void SetDriving(bool on)
        {
            DrivingUi = on;
            foreach (var g in homeUi) g.SetActive(!on);
            walkUi.gameObject.SetActive(!on);
        }

        /// Clears the corner buttons (phone, map and so on) away while big steering arrows are up.
        public void ShowCorner(bool on)
        {
            if (DrivingUi) return;
            foreach (var g in homeUi) if (g != needsPanel.gameObject) g.SetActive(on);
        }

        CanvasGroup[] quiet;
        bool fighting;

        /// A gun is out: only what you need in a fight stays on screen.
        public void SetFight(bool on)
        {
            if (on == fighting) return;
            fighting = on;
            if (quiet == null)
            {
                var list = new List<CanvasGroup>();
                foreach (Transform t in safe) if (t.name == "Time" || t.name == "phone" || t.name == "Needs" || t.name == "Queue" || t.name == "Stash") list.Add(t.gameObject.AddComponent<CanvasGroup>());
                quiet = list.ToArray();
            }
            foreach (var g in quiet) { g.alpha = on ? 0 : 1; g.blocksRaycasts = g.interactable = !on; }
        }

        /// The thumbstick and run button are put away for a hands-on game or an elevator ride.
        public bool StickAway => !DrivingUi && !walkUi.gameObject.activeSelf;

        /// true HIDES the needs card and walking controls (a hands-on game or a ride has the screen),
        /// false brings them back.
        public void SetGameUi(bool on)
        {
            if (DrivingUi) return;
            needsPanel.gameObject.SetActive(!on);
            walkUi.gameObject.SetActive(!on);
        }

        void BuildAll()
        {
            safe = SafeArea(Root);

            // The time and your money, one line, top right. A tap picks how fast time goes.
            var clock = Card("Time", safe, Glass);
            timePill = clock.rectTransform;
            Ui.Place(timePill, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-22, -18), new Vector2(300, 54));
            var clockPress = clock.gameObject.AddComponent<HudPress>();
            clockPress.Tap = () => TimePressed?.Invoke();
            clockPress.Hold = () => { if (PerfLog.I != null) PerfLog.I.Showing = !PerfLog.I.Showing; };     // how smoothly the game runs
            timeLabel = Ui.Label("Line", clock.transform, "", 26, Text, true);
            timeLabel.raycastTarget = false; timeLabel.supportRichText = true; timeLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            Ui.Stretch(timeLabel.rectTransform);

            // Needs, beside the map: a round gauge with a picture for each need that is running low, and nothing at
            // all while you're fine.
            var needs = Ui.Panel("Needs", safe, new Color(0, 0, 0, 0.001f), false, 2f);
            needsPanel = needs.rectTransform; Ui.OwnSheet(needs);
            Ui.Place(needsPanel, new Vector2(0, 1), new Vector2(0, 1), new Vector2(232, -18), new Vector2(0, 96));
            needs.raycastTarget = false;
            for (int i = 0; i < 6; i++)
            {
                var back = Ui.Panel("Need " + Needs.Names[i], needs.transform, new Color(0.05f, 0.06f, 0.1f, 0.62f), true);
                back.type = Image.Type.Simple; back.raycastTarget = false;
                needAt[i] = back.rectTransform;
                Ui.Place(needAt[i], new Vector2(0, 0), new Vector2(0.5f, 0.5f), new Vector2(50 + i * 100, 62), new Vector2(66, 66));
                var fill = Ui.Panel("Fill", back.transform, Mint, true);
                fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Radial360; fill.fillOrigin = 2; fill.raycastTarget = false;
                Ui.Stretch(fill.rectTransform, 1, 1, 1, 1);
                needFills[i] = fill;
                var core = Ui.Panel("Core", back.transform, new Color(0.08f, 0.1f, 0.16f, 1), true);
                core.type = Image.Type.Simple; core.raycastTarget = false;
                Ui.Stretch(core.rectTransform, 5, 5, 5, 5);
                Art(core.transform, ActIcons.Art(NeedPicture[i]), Vector2.zero, 36);
                var name = Ui.Label("Name", back.transform, Needs.Names[i], 17, Text, true);
                name.raycastTarget = false;
                Ui.Place(name.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0, -3), new Vector2(110, 22));
                Ui.Shadow(name, 0.7f, 2);
                back.gameObject.SetActive(false);
            }

            // Action queue, bottom center.
            queueRow = Ui.Rect("Queue", safe);
            Ui.Place(queueRow, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-70, 22), new Vector2(760, 84));
            for (int i = 0; i < 4; i++)
            {
                int index = i;
                var bg = Card("Job", queueRow, i == 0 ? GlassLight : Glass);
                Ui.Place(bg.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(i == 0 ? 0 : 240 + (i - 1) * 176, 0), new Vector2(i == 0 ? 228 : 166, i == 0 ? 84 : 68));
                var btn = bg.gameObject.AddComponent<Button>();
                btn.onClick.AddListener(() => { Life.Sfx("ui_close_002", 0.5f); CancelPressed?.Invoke(index); });
                var label = Ui.Label("Name", bg.transform, "", i == 0 ? 22 : 19, i == 0 ? Ink : Text, true);
                Ui.Stretch(label.rectTransform, 14, 30, 6, i == 0 ? 22 : 6);
                var x = new GameObject("X", typeof(RectTransform)).AddComponent<Image>();
                x.transform.SetParent(bg.transform, false);
                x.sprite = Icons.Get("close");
                x.color = i == 0 ? new Color(0.1f, 0.12f, 0.2f, 0.45f) : new Color(1, 1, 1, 0.5f);
                x.raycastTarget = false;
                Ui.Place(x.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-8, -8), new Vector2(20, 20));
                Image barBg = null, bar = null;
                if (i == 0)
                {
                    barBg = Ui.Panel("BarBg", bg.transform, new Color(0, 0, 0, 0.1f), false, 4f);
                    Ui.Place(barBg.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(16, 12), new Vector2(196, 10));
                    bar = Ui.Panel("Bar", barBg.transform, Mint, false, 4f);
                    bar.rectTransform.anchorMin = Vector2.zero; bar.rectTransform.anchorMax = Vector2.one; bar.rectTransform.pivot = new Vector2(0, 0.5f);
                    bar.rectTransform.offsetMin = bar.rectTransform.offsetMax = Vector2.zero;
                }
                chips.Add((bg, label, bar, barBg));
                bg.gameObject.SetActive(false);
            }

            // The phone, at the right edge: a tap opens it, holding it goes straight to the things you need most.
            PressButton(safe, "phone", Glass, Color.white, 104, () => PhonePressed?.Invoke(), () => PhoneHeld?.Invoke(), out var phoneImg).name = "phone";
            phonePress = phoneImg.GetComponent<HudPress>();
            Thumbs.Put(phoneImg.rectTransform, new Vector2(66, 505), new Vector2(104, 104));
            homeUi.AddRange(new[] { phoneImg.gameObject, needsPanel.gameObject, queueRow.gameObject });
            phoneBadge = Ui.Panel("Badge", phoneImg.transform, Shapes.Hex("#E5484D"), true);
            phoneBadge.type = Image.Type.Simple; phoneBadge.raycastTarget = false;
            Ui.Place(phoneBadge.rectTransform, new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-12, -12), new Vector2(36, 36));
            phoneBadgeText = Ui.Label("N", phoneBadge.transform, "", 19, Color.white, true); phoneBadgeText.raycastTarget = false;
            Ui.Stretch(phoneBadgeText.rectTransform);
            phoneBadge.gameObject.SetActive(false);
            AddCaption(phoneImg.transform, "Phone");

            // Joystick mode.
            walkUi = Ui.Rect("Walk", safe);
            Ui.Stretch(walkUi);
            Stick = Joystick.Build(walkUi);
            Stick.Blocked = OverUi;
            Stick.Covered = () => Covered;
            Stick.CanLock = true;
            Stick.LockChanged += on => RunToggled?.Invoke(on);     // locked is always the fast run
            Ui.Place((RectTransform)Stick.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(26, 30), new Vector2(196, 196));

            // Bubble.
            var bub = Ui.Panel("Bubble", Root, GlassLight, false, 1.2f);
            Ui.Shadow(bub, 0.2f, 5);
            bubble = bub.rectTransform; Ui.OwnSheet(bub);
            bubble.pivot = new Vector2(0.5f, 0);
            bubble.sizeDelta = new Vector2(380, 70);
            bubbleDot = Ui.Panel("Dot", bubble, Coral, true);
            Ui.Place(bubbleDot.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(16, 0), new Vector2(18, 18));
            bubbleText = Ui.Label("Text", bubble, "", 22, Ink, true);
            Ui.Stretch(bubbleText.rectTransform, 40, 18, 8, 8);
            var tail = Ui.Panel("Tail", bubble, GlassLight, false);
            Ui.Place(tail.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 2), new Vector2(22, 22));
            tail.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            tail.sprite = null;
            tail.transform.SetAsFirstSibling();
            foreach (var g in bubble.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;      // words never catch a tap meant for what's under them
            bubble.gameObject.SetActive(false);

            // A second bubble for whoever you're talking to.
            var rep = Ui.Panel("Reply", Root, GlassLight, false, 1.2f);
            Ui.Shadow(rep, 0.2f, 5);
            reply = rep.rectTransform; Ui.OwnSheet(rep);
            reply.pivot = new Vector2(0.5f, 0);
            reply.sizeDelta = new Vector2(380, 70);
            replyDot = Ui.Panel("Dot", reply, Shapes.Hex("#FF7FB0"), true);
            Ui.Place(replyDot.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(16, 0), new Vector2(18, 18));
            replyText = Ui.Label("Text", reply, "", 22, Ink, true);
            Ui.Stretch(replyText.rectTransform, 40, 18, 8, 8);
            var rtail = Ui.Panel("Tail", reply, GlassLight, false);
            Ui.Place(rtail.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 2), new Vector2(22, 22));
            rtail.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            rtail.sprite = null;
            rtail.transform.SetAsFirstSibling();
            foreach (var g in reply.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;      // words never catch a tap meant for what's under them
            reply.gameObject.SetActive(false);

            // Toast.
            toastBg = Card("Toast", Root, Glass);
            toast = toastBg.rectTransform; Ui.OwnSheet(toastBg);
            Ui.Place(toast, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -160), new Vector2(640, 64));
            toastText = Ui.Label("Text", toast, "", 24, Text, true);
            Ui.Stretch(toastText.rectTransform, 22, 22, 6, 6);
            toast.gameObject.SetActive(false);
        }


        public float ToastTop = 160;
        /// Whatever stands at the top center ends here: messages come up below it.
        public void UnderTop(float y) => ToastTop = Mathf.Max(18, y);

        Image viewIcon; Text viewText;
        int viewShown = -1;
        /// The view button shows what a tap changes to: 0 back to you, 1 behind you, 2 through your eyes.
        public void ShowView(int next)
        {
            if (viewIcon == null || next == viewShown) return;
            viewShown = next;
            viewIcon.sprite = Icons.Get(next == 0 ? "find" : next == 1 ? "person" : "eye");
            viewText.text = next == 0 ? "Find me" : next == 1 ? "Third person" : "First person";
        }

        public static void AddCaption(Transform t, string text)
        {
            var l = Ui.Label("Caption", t, text, 17, Color.white, true);
            Ui.Place(l.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0, -2), new Vector2(130, 24));
            var sh = l.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0, 0, 0, 0.6f);
            sh.effectDistance = new Vector2(0, -2);
            ((RectTransform)t.Find("Icon")).anchoredPosition = new Vector2(0, 6);
        }

        public bool OverUi(Vector2 screen)
        {
            if (modal != null || MenuUp) return true;
            var es = EventSystem.current;
            if (es == null) return false;
            var data = new PointerEventData(es) { position = screen };
            var hits = new List<RaycastResult>();
            es.RaycastAll(data, hits);
            return hits.Count > 0;
        }

        bool MenuUp => dial != null && !dial.Closing;
        public bool Busy => modal != null || MenuUp;
        /// A card like the big map is up. Everything under it is out of reach.
        public bool Covered => modal != null;

        // ---------- Every frame ----------

        void Update()
        {
            if (Back != null && modal == null && !MenuUp) Back = null;
            using var part = FrameParts.In("screen");
            var s = life.Save;
            int h = (int)(s.minute / 60) % 24, m = (int)s.minute % 60;
            shownMoney = Mathf.MoveTowards(shownMoney, s.money, Mathf.Max(1, Mathf.Abs(s.money - shownMoney)) * Time.unscaledDeltaTime * 6);
            int cash = Mathf.RoundToInt(shownMoney);
            if (h * 60 + m != lineMinute || cash != lineCash || s.dirty != lineDirty || life.Speed != lineSpeed)
            {
                lineMinute = h * 60 + m; lineCash = cash; lineDirty = s.dirty; lineSpeed = life.Speed;
                string pace = life.Speed == 0 ? "<color=#FF8A5C>Paused</color>   " : life.Speed == 1 ? "" : "<color=#3DDC97>" + life.Speed + "x</color>   ";
                timeLabel.text = pace + $"{(h % 12 == 0 ? 12 : h % 12)}:{m:00} {(h < 12 ? "AM" : "PM")}   <color=#FFD166>{Cash(cash)}</color>" + (s.dirty > 0 ? $"   <color=#C9A6FF>{Cash(s.dirty)}</color>" : "");
                float wide = Mathf.Ceil(timeLabel.preferredWidth / 12) * 12 + 48;
                if (Mathf.Abs(timePill.sizeDelta.x - wide) > 1) timePill.sizeDelta = new Vector2(wide, 54);
            }
            float nx = 0;
            for (int i = 0; i < 6; i++)
            {
                // Shown from 30 down, gone again once it's past 40, so it doesn't blink on the line.
                bool on = s.needs[i] < (needAt[i].gameObject.activeSelf ? 40 : 30);
                if (needAt[i].gameObject.activeSelf != on) needAt[i].gameObject.SetActive(on);
                if (!on) continue;
                needFills[i].fillAmount = Mathf.Clamp(Mathf.Round(s.needs[i] * 2) / 200f, 0.04f, 1);   // in half percents: any change lays the whole screen out anew
                needFills[i].color = Ui.Ease(needFills[i].color, Needs.BarColor(Mathf.Round(s.needs[i])), Time.unscaledDeltaTime * 5);
                var at = new Vector2(nx + 50, 62);
                if (needAt[i].anchoredPosition != at) needAt[i].anchoredPosition = at;
                nx += 100;
            }

            var q = life.You.Queue;
            for (int i = 0; i < chips.Count; i++)
            {
                bool on = i < q.Count;
                chips[i].bg.gameObject.SetActive(on);
                if (!on) continue;
                chips[i].label.text = q[i].Act.Name;
                if (i == 0 && chips[i].bar != null)
                {
                    bool doing = q[0].Step == Sim.Job.Phase.Do;
                    chips[i].barBg.gameObject.SetActive(false);   // no progress bars: actions are instant or a quick few seconds
                    SetFill(chips[i].bar, q[0].Progress);
                }
            }

            // Bubble over your head.
            if (bubbleLeft > 0)
            {
                bubbleLeft -= Time.unscaledDeltaTime;
                var p = cam.WorldToScreenPoint(life.You.Head + Vector3.up * 0.15f);
                bool show = p.z > 0 && bubbleLeft > 0 && !MenuUp && modal == null;
                bubble.gameObject.SetActive(show);
                if (show)
                {
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(Root, p, null, out var local);
                    bubble.anchorMin = bubble.anchorMax = new Vector2(0.5f, 0.5f);
                    bubble.anchoredPosition = local + new Vector2(0, 22);
                    float a = Mathf.Clamp01(bubbleLeft * 3);
                    bubble.localScale = Vector3.one * Mathf.Lerp(0.9f, 1f, a);
                }
            }
            else if (bubble.gameObject.activeSelf) bubble.gameObject.SetActive(false);

            // Their reply, over their head.
            if (replyLeft > 0 && replyAt != null)
            {
                replyLeft -= Time.unscaledDeltaTime;
                var p = cam.WorldToScreenPoint(replyAt());
                bool show = p.z > 0 && replyLeft > 0 && !MenuUp && modal == null;
                reply.gameObject.SetActive(show);
                if (show)
                {
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(Root, p, null, out var local);
                    reply.anchorMin = reply.anchorMax = new Vector2(0.5f, 0.5f);
                    reply.anchoredPosition = local + new Vector2(0, 22);
                    reply.localScale = Vector3.one * Mathf.Lerp(0.9f, 1f, Mathf.Clamp01(replyLeft * 3));
                }
            }
            else if (reply.gameObject.activeSelf) reply.gameObject.SetActive(false);

            // Toasts.
            if (toastLeft > 0)
            {
                toastLeft -= Time.unscaledDeltaTime;
                float a = Mathf.Clamp01(toastLeft * 3) * Mathf.Clamp01((3.2f - toastLeft) * 5);
                toast.anchoredPosition = new Vector2(0, -ToastTop - (1 - a) * 20);
                toastBg.color = new Color(toastBg.color.r, toastBg.color.g, toastBg.color.b, 0.88f * a);
                toastText.color = new Color(1, 1, 1, a);
                if (toastLeft <= 0) toast.gameObject.SetActive(false);
            }
            else if (toasts.Count > 0)
            {
                var (text, bad) = toasts.Dequeue();
                toastText.text = text;
                toastBg.color = bad ? new Color(0.55f, 0.16f, 0.2f, 0.9f) : Glass;
                toast.sizeDelta = new Vector2(Mathf.Clamp(text.Length * 13 + 80, 300, 900), 64);
                toastLeft = 3.2f;
                toast.gameObject.SetActive(true);
            }

        }

        float shownMoney = -1; int lineMinute = -1, lineCash, lineDirty, lineSpeed;

        /// Money in as few letters as it takes: $640, $18,250, $4.63M.
        public static string Cash(long v)
        {
            long a = Math.Abs(v); string sign = v < 0 ? "-$" : "$"; var c = System.Globalization.CultureInfo.InvariantCulture;
            if (a >= 1000000000) return sign + (Math.Floor(a / 1e7) / 100).ToString("0.##", c) + "B";
            if (a >= 1000000) return sign + (Math.Floor(a / 1e4) / 100).ToString("0.##", c) + "M";
            return sign + a.ToString("N0", c);
        }

        public void Toast(string text, bool bad = false)
        {
            if (toasts.Count > 3) toasts.Dequeue();
            toasts.Enqueue((text, bad));
        }

        /// A bubble as tall as what's said in it, however many lines that takes.
        static void Fits(RectTransform box, Text said, float most)
        {
            box.sizeDelta = new Vector2(Mathf.Clamp(said.text.Length * 12.5f + 70, 180, most), 66);
            box.sizeDelta = new Vector2(box.sizeDelta.x, Mathf.Max(66, Mathf.Ceil(said.preferredHeight) + 24));
        }

        /// Someone else talking: a bubble that follows a point above their head.
        public void Reply(Func<Vector3> at, string text, float seconds = 4f)
        {
            replyAt = at;
            replyText.text = text;
            Fits(reply, replyText, 620);
            replyLeft = seconds;
            bubbleLeft = 0;   // they answer after you, so your line gives way
        }

        public void Say(string text, Color? dot = null, float seconds = 3.2f)
        {
            bubbleText.text = text;
            bubbleDot.gameObject.SetActive(dot.HasValue);
            if (dot.HasValue) bubbleDot.color = dot.Value;
            Fits(bubble, bubbleText, 560);
            bubbleLeft = seconds;
        }

        // ---------- Action menu ----------

        /// One thing on the action dial. Tag is a small price under the label; Icon is an
        /// ActIcons picture name (left empty, the title picks one).
        public class Choice { public string Title, Sub, Tag, Icon; public Sprite Art; public bool Enabled = true, Current; public Action Pick; public Color? Tint, Swatch; }

        RadialDial dial;

        /// Everything you can do with something, on the dial. No list menus anywhere: see RadialDial.
        public void OpenMenu(string title, Vector2 screen, List<Choice> choices, RadialDial.Options options = null)
        {
            var items = new List<RadialDial.Item>();
            foreach (var c in choices)
            {
                // "Buy hot cocoa · $4" reads as a picture, a name and a price.
                string label = c.Title, tag = c.Tag;
                if (tag == null) (label, tag) = SplitPrice(c.Title);
                items.Add(new RadialDial.Item
                {
                    Label = label, Sub = c.Sub, Tag = tag, Icon = c.Icon ?? (c.Art == null ? ActIcons.Name(c.Title) ?? ActIcons.Name(title) : null), Art = c.Art,
                    Enabled = c.Enabled, Current = c.Current, Tint = c.Tint, Swatch = c.Swatch, Pick = c.Pick,
                });
            }
            OpenDial(title, items, options);
        }

        public RadialDial OpenDial(string title, List<RadialDial.Item> items, RadialDial.Options options = null)
        {
            CloseModal();
            CloseMenu();
            Life.Sfx("ui_open_002", 0.45f);
            dial = RadialDial.Open(Root, title, items, options);
            return dial;
        }

        public RadialDial Dial => dial;

        static (string, string) SplitPrice(string title)
        {
            int at = title.LastIndexOf(" · ", StringComparison.Ordinal);
            if (at > 0)
            {
                string tail = title.Substring(at + 3).Trim();
                if (tail.Length <= 14 && (tail.StartsWith("$") || tail.StartsWith("+$"))) return (title.Substring(0, at).Trim(), tail);
            }
            if (title.EndsWith(")"))
            {
                int open = title.LastIndexOf(" ($", StringComparison.Ordinal);
                if (open > 0) return (title.Substring(0, open), title.Substring(open + 2, title.Length - open - 3));
            }
            return (title, null);
        }

        public void CloseMenu()
        {
            if (dial == null) return;
            dial.Close();
            dial = null;
        }

        // ---------- Modal panels ----------

        static readonly Color PageColor = new Color(0.07f, 0.095f, 0.17f, 1);

        /// Every menu is a page that fills the screen: what's on it is drawn as big as fits, X is always in the same top
        /// right corner and Back in the top left. Nothing outside it can be touched, so a thumb that misses never closes
        /// it. The world behind isn't drawn meanwhile. `see` keeps the world showing above a page at the bottom (clothes).
        public RectTransform OpenModal(string title, Vector2 size, out RectTransform body, bool dark = true, bool see = false)
        {
            CloseModal();
            CloseMenu();
            Life.Sfx("ui_maximize_003", 0.45f);
            var shade = Ui.Panel("Modal", Root, see ? new Color(0, 0, 0, 0.001f) : PageColor);
            shade.sprite = null;
            Ui.Stretch(shade.rectTransform);
            modal = shade.rectTransform;

            // As big as fits between the notch and the round corners, and never smaller than it was drawn.
            float w = Root.rect.width, h = Root.rect.height, unit = Canvas.scaleFactor > 0 ? Canvas.scaleFactor : 1; var safe = Screen.safeArea;
            float notch = Mathf.Max(safe.xMin, Screen.width - safe.xMax) / unit, edge = notch > 60 ? notch - 44 : 24;
            float scale = Mathf.Min(Mathf.Min((w - notch * 2) / (size.x - 60), (h - 8) / size.y), 1.4f);
            scale = Mathf.Max(scale, Mathf.Min(1, (w - 30) / size.x));
            if (see) scale = Mathf.Min(scale, 1.05f);

            var card = Card("Card", shade.transform, dark ? see ? new Color(PageColor.r, PageColor.g, PageColor.b, 0.95f) : PageColor : GlassLight);
            if (!see && dark) card.GetComponent<Shadow>().enabled = false;
            Ui.Place(card.rectTransform, new Vector2(0.5f, see ? 0 : 0.5f), new Vector2(0.5f, see ? 0 : 0.5f), new Vector2(0, see ? 10 : 0), size);
            card.rectTransform.localScale = new Vector3(scale, scale, 1);
            float left = (w - size.x * scale) / 2;
            float inset = Back != null ? Mathf.Max(34, (edge + 92 - left) / scale) : 34;
            var t = Ui.Label("Title", card.transform, title, 34, dark ? Text : Ink, true, TextAnchor.UpperLeft);
            Ui.Place(t.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(inset, -26), new Vector2(size.x - 86 - inset, 48));
            body = Ui.Rect("Body", card.transform);
            Ui.Stretch(body, 34, 34, 90, 30);

            RoundButton(shade.transform, "close", new Color(1, 1, 1, 0.16f), Color.white, 76, CloseModal, out var close);
            close.type = Image.Type.Simple; close.GetComponent<Shadow>().enabled = false;
            Ui.Place(close.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-edge, -14), new Vector2(76, 76));
            if (Back != null)
            {
                var to = Back;
                RoundButton(shade.transform, "arrow", new Color(1, 1, 1, 0.16f), Color.white, 76, () => { Back = null; to(); }, out var back);
                back.type = Image.Type.Simple; back.GetComponent<Shadow>().enabled = false;
                Ui.Place(back.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(edge, -14), new Vector2(76, 76));
                var arrow = back.transform.Find("Icon").GetComponent<Image>(); arrow.sprite = ActIcons.Art("left-arrow"); arrow.preserveAspect = true;
            }
            tint = dark; if (!see) HideWorld(true);
            return card.rectTransform;
        }

        /// Something happened: a big picture of it on the left, what it means and what you can do on the right.
        public RectTransform OpenStory(string icon, string title, Vector2 size, out RectTransform body)
        {
            const float side = 330; var card = OpenModal(title, new Vector2(size.x + side + 30, size.y), out var all);
            // Clear of the notch, even when that makes it a little smaller.
            var safe = Screen.safeArea; float notch = Mathf.Max(50, Mathf.Max(safe.xMin, Screen.width - safe.xMax) / Mathf.Max(0.01f, Canvas.scaleFactor)), fits = (Root.rect.width - notch * 2) / (size.x + side - 30);
            if (card.localScale.x > fits) card.localScale = new Vector3(fits, fits, 1);
            var frame = Ui.Panel("Picture", all, Shapes.Hex("#26304F"), false, 1.4f); frame.raycastTarget = false; Ui.Place(frame.rectTransform, new Vector2(0, 0), new Vector2(0, 0), Vector2.zero, new Vector2(side, size.y - 120));
            Art(frame.transform, ActIcons.Art(icon), Vector2.zero, Mathf.Min(side - 80, size.y - 170));
            body = Ui.Rect("Story", all); Ui.Stretch(body, side + 30, 0, 0, 0); return card;
        }

        /// See-through white cards turn muddy gray on a dark page: here they're navy instead.
        void TintPage()
        {
            tint = false; if (modal == null) return;
            foreach (var i in modal.GetComponentsInChildren<Image>(true)) { var c = i.color; if (c.r > 0.99f && c.g > 0.99f && c.b > 0.99f && c.a > 0.015f && c.a < 0.21f && i.type != Image.Type.Filled) i.color = new Color(0.33f, 0.47f, 1f, Mathf.Min(1, c.a * 1.5f)); }
        }
        bool tint;
        void LateUpdate() { if (tint) TintPage(); }

        // A page covers everything, so the world behind it costs nothing while it's up.
        int worldMask; bool worldHidden;
        void HideWorld(bool on)
        {
            var cam = life.Rig != null ? life.Rig.Cam : null; if (cam == null || on == worldHidden) return;
            worldHidden = on;
            if (on) { worldMask = cam.cullingMask; cam.cullingMask = 0; } else if (cam.cullingMask == 0) cam.cullingMask = worldMask;
        }

        /// A full-screen layer with no shade and no card, for screens drawn as graphics over the
        /// world (the auto shop). It counts as the open modal, so CloseModal closes it.
        public RectTransform OpenOverlay(string name)
        {
            CloseModal();
            CloseMenu();
            var r = Ui.Rect(name, Root);
            Ui.Stretch(r);
            modal = r;
            return r;
        }

        /// Set just before a screen opens: it gets an arrow that goes back there (the phone's pages).
        /// Forgotten as soon as nothing is open.
        public Action Back;

        public void CloseModal()
        {
            CloseMenu();   // pickers are dials now, and callers close them the same way
            if (modal == null) return;
            Life.Sfx("ui_close_002", 0.4f);
            Destroy(modal.gameObject);
            modal = null;
            HideWorld(false);
        }

        public void ShowSkills()
        {
            var s = life.Save;
            OpenModal("Skills", new Vector2(980, 700), out var body);
            var dream = Ui.Label("Dream", body, "Your dream: " + Dreams.Name(s.dream), 22, Gold, true, TextAnchor.UpperLeft);
            Ui.Place(dream.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 0), new Vector2(900, 30));
            for (int i = 0; i < Skills.Names.Length; i++)
            {
                int level = Skills.Level(s.skills[i]);
                float part = (level + (level < Skills.Max ? Skills.Into(s.skills[i]) : 0)) / Skills.Max;
                var cell = Ui.Rect("Skill", body);
                Ui.Place(cell, new Vector2(0, 1), new Vector2(0, 1), new Vector2(i % 5 * 184, -46 - i / 5 * 262), new Vector2(180, 256));
                Image Ring(Color c)
                {
                    var r = Ui.Rect("Ring", cell).gameObject.AddComponent<Image>();
                    r.sprite = Icons.Ring(0.12f); r.color = c; r.raycastTarget = false;
                    Ui.Place(r.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -4), new Vector2(166, 166));
                    return r;
                }
                Ring(new Color(1, 1, 1, 0.1f));
                var fill = Ring(level > 0 ? Mint : Gold);
                fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Radial360; fill.fillOrigin = (int)Image.Origin360.Top; fill.fillClockwise = true;
                fill.fillAmount = part;
                Art(cell, ActIcons.Card(Skills.Names[i], "skills"), new Vector2(0, 40), 92);
                var chip = Ui.Panel("Level", cell, level > 0 ? Mint : new Color(0.25f, 0.28f, 0.38f), true); chip.type = Image.Type.Simple;
                Ui.Place(chip.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(56, -150), new Vector2(50, 50));
                var lv = Ui.Label("N", chip.transform, level.ToString(), 26, level > 0 ? Ink : Color.white, true);
                Ui.Stretch(lv.rectTransform);
                var name = Ui.Label("Name", cell, Skills.Names[i], 23, Text, true);
                Ui.Place(name.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 38), new Vector2(180, 34));
            }
        }
    }
}
