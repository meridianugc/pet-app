using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// The phone: a real home screen with app icons and a dock, a Messages app that keeps
    /// every text (buyers with "Take me there"), a Bank app, and short alerts that slide down,
    /// tuck away after a few seconds and leave a red badge until you read them.
    /// Simple things you do yourself (cheer, scroll, change your look) live on the menu you
    /// get by tapping your character.
    public partial class Life
    {
        class Msg
        {
            public string Key, From, Text, Time, Action;
            public Action OnAction, OnDecline, OnAlt;
            public string Alt;
            public Func<bool> Live;
            public bool Read;
        }

        readonly List<Msg> inbox = new List<Msg>();
        int Unread { get { int n = 0; foreach (var m in inbox) if (!m.Read) n++; return n; } }

        static readonly Color PhoneBg = new Color(0.09f, 0.11f, 0.17f, 0.98f);

        /// Called once everything has added its apps: tidy the tap-yourself menu.
        void SetUpPhoneApps()
        {
            foreach (var a in phone.Acts)
                if (a.App || a.Name == "Call a friend" || a.Name == "Text a friend" || a.Name == "Order pizza" || a.Name == "Pay bills online") a.Hidden = true;
            var look = phone.Get("Change my look");
            if (look != null) look.Hidden = false;
            phone.Add(new Act { App = true, Name = "Skills", Minutes = 1, OnDone = l => l.Hud.ShowSkills() });
            var cheer = phone.Get("Cheer");
            if (cheer != null) { phone.Acts.Remove(cheer); phone.Acts.Insert(0, cheer); }
        }

        void PhoneDo(string name)
        {
            Hud.CloseModal();
            var a = phone.Get(name);
            if (a == null) return;
            string why = a.Blocked?.Invoke(Save);
            if (why != null) { Toast(why, true); return; }
            if (!CanBuy(Save, CostOf(a))) { Toast(ShortBy(Save, CostOf(a)), true); return; }
            phone.Stand = You.transform.position; phone.Face = You.transform.eulerAngles.y;
            You.Enqueue(phone, a);
            if (Speed == 0) SetSpeed(1);
        }

        void OpenPhone()
        {
            var card = Hud.OpenModal("", new Vector2(700, 790), out var body);
            card.GetComponent<Image>().color = PhoneBg;
            int h = (int)(Save.minute / 60) % 24, m = (int)Save.minute % 60;
            var date = Ui.Label("Date", card, DayName(Save.day) + ", Day " + Save.day, 22, Hud.Muted, true, TextAnchor.UpperLeft);
            Ui.Place(date.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(36, -30), new Vector2(400, 30));
            var time = Ui.Label("Time", card, $"{(h % 12 == 0 ? 12 : h % 12)}:{m:00} {(h < 12 ? "AM" : "PM")}", 66, Color.white, true, TextAnchor.UpperLeft);
            Ui.Place(time.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(32, -58), new Vector2(460, 80));

            // Cash tiles.
            Tile(card, new Vector2(36, -150), "CASH", "$" + Save.money.ToString("N0"), new Color(1, 1, 1, 0.09f), Hud.Gold);
            Tile(card, new Vector2(286, -150), "DIRTY CASH", "$" + Save.dirty.ToString("N0"), new Color(0.56f, 0.42f, 0.87f, 0.28f), Color.white);

            // App grid.
            var apps = new (string icon, string label, string color, Action open, int badge)[]
            {
                ("mail", "Messages", "#3DDC97", OpenMessages, Unread),
                ("heart", "People", "#4F7CC7", () => { Hud.CloseModal(); OpenPeople(); }, 0),
                ("badge", "Jobs", "#8E6CDE", () => { Hud.CloseModal(); OpenJobs(); }, 0),
                ("swap", "Hustles", "#E0A32E", () => { Hud.CloseModal(); OpenHustles(); }, 0),
                ("home", "Home", "#D97757", () => { Hud.CloseModal(); OpenUpgrades(); }, 0),
                ("car", "Garage", "#5B6478", () => { Hud.CloseModal(); OpenGarageShop(); }, 0),
                ("map", "Map", "#3FA8A0", () => { Hud.CloseModal(); OpenMap(); }, 0),
                ("shield", "Bank", "#2E8C5A", OpenBank, Save.billsDue > 0 ? 1 : 0),
                ("up", "Glimmer", "#E05A8A", () => { Hud.CloseModal(); OpenGlimmer(); }, Save.glimDeal >= 0 ? 1 : 0),
                ("cup", "Food", "#E5484D", () => PhoneDo("Order pizza"), 0),
                ("shirt", "Style", "#B05CC8", () => { Hud.CloseModal(); EditCharacter(); }, 0),
                ("tower", "Realty", "#C9A227", () => OpenRealtyApp(0), R.missed > 0 ? 1 : 0),
                ("badge", "Empire", "#1F6FB2", () => OpenEmpire(), EmpireBadge()),
                ("plane", "Travel", "#2D6CDF", () => OpenTravel(), Save.ticketTo != "" ? 1 : 0),
                Save.dealOn ? ("stash", "Stash", "#5E4B8B", (Action)(() => OpenStash()), Stock() <= 3 ? 1 : 0) : ("skills", "Skills", "#4F7CC7", (Action)(() => { Hud.CloseModal(); Hud.ShowSkills(); }), 0),
            };
            // A dealer's phone swaps the grid's Bank (it's in the dock too) for the Market app.
            if (Save.dealOn) apps[7] = ("up", "Market", "#2FA36B", () => { Hud.CloseModal(); OpenMarket(0); }, Save.mktEvents.Exists(e => e.start == Save.day) ? 1 : 0);
            for (int i = 0; i < apps.Length; i++)
            {
                var a = apps[i];
                AppIcon(card, new Vector2(36 + (i % 5) * 128, -240 - (i / 5) * 118), a.icon, a.label, a.color, a.open, a.badge);
            }

            // Dock.
            var dock = Ui.Panel("Dock", card, new Color(1, 1, 1, 0.1f), false, 2.5f);
            Ui.Place(dock.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 16), new Vector2(636, 128));
            var docked = new (string icon, string label, string color, Action open, int badge)[]
            {
                ("phone", "Call", "#3DDC97", () => PhoneDo("Call a friend"), 0),
                ("mail", "Texts", "#4F7CC7", OpenMessages, Unread),
                ("heart", "Together", "#FF5C8A", OpenTogether, 0),
                ("shield", "Bank", "#2E8C5A", OpenBank, Save.dealOn && Save.billsDue > 0 ? 1 : 0),
                ("bicycle", "Rides", "#E8562A", OpenRides, 0),
            };
            for (int i = 0; i < docked.Length; i++)
                AppIcon(dock.rectTransform, new Vector2(10 + i * 125, -8), docked[i].icon, docked[i].label, docked[i].color, docked[i].open, docked[i].badge);
        }

        void Tile(RectTransform parent, Vector2 at, string label, string value, Color bg, Color valueColor)
        {
            var t = Ui.Panel("Tile", parent, bg, false, 2.5f);
            Ui.Place(t.rectTransform, new Vector2(0, 1), new Vector2(0, 1), at, new Vector2(238, 84));
            var l = Ui.Label("Label", t.transform, label, 16, new Color(1, 1, 1, 0.7f), true, TextAnchor.UpperLeft);
            Ui.Place(l.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -10), new Vector2(210, 22));
            var v = Ui.Label("Value", t.transform, value, 30, valueColor, true, TextAnchor.UpperLeft);
            Ui.Place(v.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -34), new Vector2(210, 40));
        }

        void AppIcon(RectTransform parent, Vector2 at, string icon, string label, string color, Action open, int badge)
        {
            var holder = Ui.Rect("App " + label, parent);
            Ui.Place(holder, new Vector2(0, 1), new Vector2(0, 1), at, new Vector2(116, 124));
            var bg = Ui.Panel("Icon bg", holder, Shapes.Hex(color), false, 3.2f);
            Ui.Place(bg.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(88, 88));
            var ic = new GameObject("Icon", typeof(RectTransform)).AddComponent<Image>();
            ic.transform.SetParent(bg.transform, false);
            ic.sprite = ActIcons.Card(label, icon); ic.color = Color.white; ic.raycastTarget = false; ic.preserveAspect = true;
            Ui.Place(ic.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * 62);
            var l = Ui.Label("Label", holder, label, 18, Color.white, true, TextAnchor.UpperCenter);
            Ui.Place(l.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -94), new Vector2(116, 26));
            if (badge > 0)
            {
                var b = Ui.Panel("Badge", bg.transform, Shapes.Hex("#E5484D"), true);
                b.type = Image.Type.Simple;
                Ui.Place(b.rectTransform, new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-6, -6), new Vector2(34, 34));
                var n = Ui.Label("N", b.transform, badge.ToString(), 18, Color.white, true);
                Ui.Stretch(n.rectTransform);
            }
            var btn = bg.gameObject.AddComponent<Button>();
            btn.onClick.AddListener(() => { Sfx("ui_select_003", 0.45f); open(); });
        }

        // ---------- Messages ----------

        void AddMessage(string key, string from, string text, string action, Action onAction, Func<bool> live, Action decline)
        {
            inbox.RemoveAll(x => x.Key == key && key != null);
            int h = (int)(Save.minute / 60) % 24, m = (int)Save.minute % 60;
            inbox.Insert(0, new Msg { Key = key, From = from, Text = text, Action = action, OnAction = onAction, Live = live, OnDecline = decline, Time = $"{(h % 12 == 0 ? 12 : h % 12)}:{m:00} {(h < 12 ? "AM" : "PM")}" });
            if (inbox.Count > 40) inbox.RemoveAt(inbox.Count - 1);
            Hud.SetPhoneBadge(Unread);
        }

        /// Adds a second choice (like "Come over") to the newest text with this key.
        void SetAlt(string key, string label, Action onAlt)
        {
            var m = inbox.Find(x => x.Key == key);
            if (m != null) { m.Alt = label; m.OnAlt = onAlt; }
        }

        public void OpenMessages()
        {
            var card = Hud.OpenModal("Messages", new Vector2(560, 790), out var body);
            card.GetComponent<Image>().color = PhoneBg;
            foreach (var msg in inbox) msg.Read = true;
            Hud.SetPhoneBadge(0);
            if (inbox.Count == 0)
            {
                var none = Ui.Label("None", body, "No texts yet.", 22, Hud.Muted, false, TextAnchor.UpperLeft);
                Ui.Place(none.rectTransform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(480, 30));
            }
            // A scrolling list. Swipe a text left to delete it.
            var view = Ui.Rect("Viewport", body);
            Ui.Stretch(view, 0, 0, 0, 104);
            view.gameObject.AddComponent<RectMask2D>();
            var hit = view.gameObject.AddComponent<Image>(); hit.color = new Color(0, 0, 0, 0);
            var content = Ui.Rect("Content", view);
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false; scroll.vertical = true; scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.viewport = view; scroll.content = content; scroll.scrollSensitivity = 30;
            float y = 0;
            foreach (var msg in inbox)
            {
                bool live = msg.Live == null || msg.Live();
                bool acts = live && msg.Action != null;
                float hh = acts ? 222 : 120;
                // Red "Delete" behind the row, revealed as you swipe.
                var del = Ui.Panel("Delete", content, Hud.Coral, false, 2.5f);
                Ui.Place(del.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, y), new Vector2(492, hh));
                var dl = Ui.Label("Label", del.transform, "Delete", 21, Color.white, true, TextAnchor.MiddleRight);
                Ui.Stretch(dl.rectTransform, 0, 26, 0, 0);
                var c = Ui.Panel("Chat", content, Shapes.Hex("#2A3142"), false, 2.5f);
                Ui.Place(c.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, y), new Vector2(492, hh));
                var m = msg;
                var swipe = c.gameObject.AddComponent<SwipeRow>();
                swipe.Scroll = scroll;
                swipe.OnDelete = () => { if (m.Live != null && m.Live()) m.OnDecline?.Invoke(); inbox.Remove(m); Sfx("ui_pluck_001", 0.4f); Hud.CloseModal(); OpenMessages(); };
                var av = Ui.Panel("Avatar", c.transform, Shapes.Hex(msg.Action != null ? "#E0A32E" : "#4F7CC7"), true);
                av.type = Image.Type.Simple;
                Ui.Place(av.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(10, -12), new Vector2(56, 56));
                var friend = townies.Find(x => x.P.Name == msg.From || x.P.First == msg.From);
                var pic = friend == null ? SenderArt(msg.From) : null;
                if (friend != null) FacePhoto(av, friend.P, 56);
                else if (pic != null) { av.color = new Color(1, 1, 1, 0.12f); Hud.Art(av.transform, pic, Vector2.zero, 42); }
                else { var ini = Ui.Label("I", av.transform, msg.From.Substring(0, 1).ToUpper(), 24, Hud.Ink, true); Ui.Stretch(ini.rectTransform); }
                var who = Ui.Label("From", c.transform, msg.From, 22, Color.white, true, TextAnchor.UpperLeft);
                Ui.Place(who.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(76, -12), new Vector2(300, 30));
                var when = Ui.Label("Time", c.transform, msg.Time + (msg.Action != null && !live ? " · gone" : ""), 16, Hud.Muted, false, TextAnchor.UpperRight);
                Ui.Place(when.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-16, -16), new Vector2(150, 24));
                var text = Ui.Label("Text", c.transform, msg.Text, 19, new Color(1, 1, 1, 0.86f), false, TextAnchor.UpperLeft);
                text.resizeTextForBestFit = true; text.resizeTextMinSize = 14; text.resizeTextMaxSize = 19;
                Ui.Place(text.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(76, -44), new Vector2(400, 66));
                if (acts)
                {
                    if (m.OnAlt != null)
                    {
                        // Three choices: go there, have them come to you, or pass.
                        var labels = new[] { m.Action, m.Alt, "Not tonight" };
                        var fills = new[] { Hud.Mint, Hud.Gold, new Color(1, 1, 1, 0.12f) };
                        var inks = new[] { Hud.Ink, Hud.Ink, Color.white };
                        var acts3 = new Action[] { () => { Sfx("ui_select_003", 0.5f); Hud.CloseModal(); m.OnAction?.Invoke(); }, () => { Sfx("ui_select_003", 0.5f); Hud.CloseModal(); m.OnAlt(); }, () => { Hud.CloseModal(); m.OnDecline?.Invoke(); } };
                        for (int b = 0; b < 3; b++)
                        {
                            var pb = Hud.Pill(c.transform, labels[b], fills[b], inks[b], 19, acts3[b]);
                            Ui.Place((RectTransform)pb.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(14 + b * 156, 14), new Vector2(150, 70));
                        }
                    }
                    else
                    {
                        var go = Hud.Pill(c.transform, m.Action, Hud.Mint, Hud.Ink, 21, () => { Sfx("ui_select_003", 0.5f); Hud.CloseModal(); m.OnAction?.Invoke(); });
                        Ui.Place((RectTransform)go.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(14, 14), new Vector2(m.OnDecline != null ? 268 : 464, 70));
                        if (m.OnDecline != null)
                        {
                            var no = Hud.Pill(c.transform, "Not tonight", new Color(1, 1, 1, 0.12f), Color.white, 21, () => { Hud.CloseModal(); m.OnDecline(); });
                            Ui.Place((RectTransform)no.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-14, 14), new Vector2(182, 70));
                        }
                    }
                }
                y -= hh + 12;
            }
            Ui.Place(content, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(492, -y));
            KeepScroll(scroll, "messages");
            if (inbox.Count > 0)
            {
                var hint = Ui.Label("Hint", body, "Swipe a text left to delete it", 16, Hud.Muted, false);
                Ui.Place(hint.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 74), new Vector2(480, 24));
            }
            var text2 = Hud.Pill(body, "Text a friend", new Color(1, 1, 1, 0.12f), Color.white, 22, () => PhoneDo("Text a friend"));
            Ui.Place((RectTransform)text2.transform, new Vector2(0, 0), new Vector2(0, 0), Vector2.zero, new Vector2(240, 66));
            var back = Hud.Pill(body, "Home screen", new Color(1, 1, 1, 0.12f), Color.white, 22, OpenPhone);
            Ui.Place((RectTransform)back.transform, new Vector2(1, 0), new Vector2(1, 0), Vector2.zero, new Vector2(240, 66));
        }

        // ---------- Bank ----------

        void OpenBank()
        {
            var card = Hud.OpenModal("Bank", new Vector2(560, 790), out var body);
            card.GetComponent<Image>().color = PhoneBg;
            Tile(body, new Vector2(0, 0), "CASH", "$" + Save.money.ToString("N0"), new Color(1, 1, 1, 0.09f), Hud.Gold);
            Tile(body, new Vector2(254, 0), "DIRTY CASH", "$" + Save.dirty.ToString("N0"), new Color(0.56f, 0.42f, 0.87f, 0.28f), Color.white);
            bool late = !Save.billsOff && (Overdue >= 7 || Save.powerOff);
            PicStat(body, new Vector2(0, -98), new Vector2(238, 180), Save.powerOff ? "high-voltage" : late ? "warning" : "envelope", Save.billsOff ? "Off" : Save.billsDue > 0 ? "$" + Save.billsDue.ToString("N0") : "All paid", Save.powerOff ? "Power is off!" : late ? "Bills " + Overdue + " days late" : "Bills", late ? Hud.Coral : (Color?)null);
            PicStat(body, new Vector2(254, -98), new Vector2(238, 180), "credit-card", Save.credit.ToString(), "Credit  ·  " + CreditName, Save.credit >= 670 ? Hud.Mint : Save.credit >= 580 ? Hud.Gold : Hud.Coral);
            PicStat(body, new Vector2(0, -290), new Vector2(238, 180), "automobile", Save.loanLeft > 0 ? "$" + Save.loanLeft.ToString("N0") : "Paid off", Save.loanLeft > 0 ? "Car loan, $" + Save.loanWeekly.ToString("N0") + " a week" : "No car loan");
            PicStat(body, new Vector2(254, -290), new Vector2(238, 180), "bank", Mathf.RoundToInt((LoanRate - 1) * 100) + "%", "Your loan rate");
            if (Save.billsDue > 0)
            {
                var pay = Hud.Pill(body, "Pay bills · $" + Save.billsDue.ToString("N0"), CanBuy(Save, Save.billsDue) ? Hud.Mint : new Color(1, 1, 1, 0.08f), CanBuy(Save, Save.billsDue) ? Hud.Ink : Hud.Muted, 22, () => PhoneDo("Pay bills online"));
                Ui.Place((RectTransform)pay.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 82), new Vector2(492, 70));
            }
            var back = Hud.Pill(body, "Home screen", new Color(1, 1, 1, 0.12f), Color.white, 22, OpenPhone);
            Ui.Place((RectTransform)back.transform, new Vector2(0, 0), new Vector2(0, 0), Vector2.zero, new Vector2(240, 66));
            var tog = Hud.Pill(body, Save.billsOff ? "Turn bills on" : "Turn bills off", new Color(1, 1, 1, 0.12f), Color.white, 22, ToggleBills);
            Ui.Place((RectTransform)tog.transform, new Vector2(1, 0), new Vector2(1, 0), Vector2.zero, new Vector2(240, 66));
        }

        // ---------- Screenshot tour ----------

        IEnumerator PhoneShots(Func<string, float, IEnumerator> snap)
        {
            Hud.CloseModal();
            if (ShopIn != null) { if (ShopIn == Vault) ExitVault(Home.GaragePanelStand); else if (ShopIn == Villa) LeaveVilla(); }
            if (InCar) ExitCar();
            Save.minute = 21 * 60 + 38;
            Notify("shot", "Jess", "\"2 molly? Meet me by the pond in Maple Park.\"  $208", "Take me there", () => { }, 6, () => true, () => { });
            yield return snap("155-phone-alert", 1.0f);
            OpenPhone();
            yield return snap("156-phone-home", 1.0f);
            OpenMessages();
            yield return snap("157-phone-messages", 1.0f);
            OpenBank();
            yield return snap("158-phone-bank", 1.0f);
            Hud.CloseModal();
            HideNotice(null);
            inbox.RemoveAll(x => x.Key == "shot");
            Hud.SetPhoneBadge(Unread);
            var cam = Rig.Cam;
            OpenThingMenu(phone, cam.WorldToScreenPoint(You.Head));
            yield return snap("159-tap-yourself", 1.0f);
            Hud.CloseMenu();
        }
    }

    /// Lets a row in a list be swiped left to delete, while up/down drags still scroll.
    public class SwipeRow : MonoBehaviour, UnityEngine.EventSystems.IBeginDragHandler, UnityEngine.EventSystems.IDragHandler, UnityEngine.EventSystems.IEndDragHandler
    {
        public Action OnDelete;
        public ScrollRect Scroll;
        RectTransform rt;
        bool sideways;
        float home, scale = 1;

        void Start()
        {
            rt = (RectTransform)transform;
            home = rt.anchoredPosition.x;
            var canvas = GetComponentInParent<Canvas>();
            if (canvas != null) scale = canvas.rootCanvas.scaleFactor;
        }

        public void OnBeginDrag(UnityEngine.EventSystems.PointerEventData e)
        {
            sideways = Mathf.Abs(e.delta.x) > Mathf.Abs(e.delta.y);
            if (!sideways && Scroll != null) Scroll.OnBeginDrag(e);
        }

        public void OnDrag(UnityEngine.EventSystems.PointerEventData e)
        {
            if (!sideways) { if (Scroll != null) Scroll.OnDrag(e); return; }
            var p = rt.anchoredPosition;
            p.x = Mathf.Min(home, p.x + e.delta.x / Mathf.Max(0.01f, scale));
            rt.anchoredPosition = p;
        }

        public void OnEndDrag(UnityEngine.EventSystems.PointerEventData e)
        {
            if (!sideways) { if (Scroll != null) Scroll.OnEndDrag(e); return; }
            if (rt.anchoredPosition.x < home - 160) OnDelete?.Invoke();
            else StartCoroutine(Back());
        }

        IEnumerator Back()
        {
            while (Mathf.Abs(rt.anchoredPosition.x - home) > 0.5f)
            {
                var p = rt.anchoredPosition; p.x = Mathf.Lerp(p.x, home, 1 - Mathf.Exp(-Time.unscaledDeltaTime * 16)); rt.anchoredPosition = p;
                yield return null;
            }
            var q = rt.anchoredPosition; q.x = home; rt.anchoredPosition = q;
        }
    }
}
