using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// The phone's older apps (its home screen is LifePhoneHome): Messages, which keeps every
    /// text (buyers with "Take me there"), the Bank, and short alerts that slide down,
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

        void Tile(RectTransform parent, Vector2 at, string label, string value, Color bg, Color valueColor)
        {
            var t = Ui.Panel("Tile", parent, bg, false, 2.5f);
            Ui.Place(t.rectTransform, new Vector2(0, 1), new Vector2(0, 1), at, new Vector2(238, 84));
            var l = Ui.Label("Label", t.transform, label, 16, new Color(1, 1, 1, 0.7f), true, TextAnchor.UpperLeft);
            Ui.Place(l.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -10), new Vector2(210, 22));
            var v = Ui.Label("Value", t.transform, value, 30, valueColor, true, TextAnchor.UpperLeft);
            Ui.Place(v.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -34), new Vector2(210, 40));
        }

        // ---------- Messages ----------

        void AddMessage(string key, string from, string text, string action, Action onAction, Func<bool> live, Action decline)
        {
            inbox.RemoveAll(x => x.Key == key && key != null);
            int h = (int)(Save.minute / 60) % 24, m = (int)Save.minute % 60;
            inbox.Insert(0, new Msg { Key = key, From = from, Text = text, Action = action, OnAction = onAction, Live = live, OnDecline = decline, Time = $"{(h % 12 == 0 ? 12 : h % 12)}:{m:00} {(h < 12 ? "AM" : "PM")}" });
            if (inbox.Count > 40) inbox.RemoveAt(inbox.Count - 1);
            PhoneBadge();
        }

        /// Adds a second choice (like "Come over") to the newest text with this key.
        void SetAlt(string key, string label, Action onAlt)
        {
            var m = inbox.Find(x => x.Key == key);
            if (m != null) { m.Alt = label; m.OnAlt = onAlt; }
        }

        public void OpenMessages()
        {
            var card = Hud.OpenModal("Messages", new Vector2(1400, 760), out var body);
            const float cw = 658;
            card.GetComponent<Image>().color = PhoneBg;
            foreach (var msg in inbox) msg.Read = true;
            PhoneBadge();
            if (inbox.Count == 0)
            {
                var none = Ui.Label("None", body, "No texts yet.", 22, Hud.Muted, false, TextAnchor.UpperLeft);
                Ui.Place(none.rectTransform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(480, 30));
            }
            // Two columns of texts, newest first. Swipe one left to delete it.
            var view = Ui.Rect("Viewport", body);
            Ui.Stretch(view, 0, 0, 0, 104);
            view.gameObject.AddComponent<RectMask2D>();
            var hit = view.gameObject.AddComponent<Image>(); hit.color = new Color(0, 0, 0, 0);
            var content = Ui.Rect("Content", view);
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false; scroll.vertical = true; scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.viewport = view; scroll.content = content; scroll.scrollSensitivity = 30;
            var down = new float[2]; int next = 0;
            foreach (var msg in inbox)
            {
                int col = next < 2 ? next : down[0] >= down[1] ? 0 : 1; next++; float x = col * (cw + 16), y = down[col];
                bool live = msg.Live == null || msg.Live();
                bool acts = live && msg.Action != null;
                float hh = acts ? 222 : 120;
                // Red "Delete" behind the row, revealed as you swipe.
                var del = Ui.Panel("Delete", content, Hud.Coral, false, 2.5f);
                Ui.Place(del.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, y), new Vector2(cw, hh));
                var dl = Ui.Label("Label", del.transform, "Delete", 21, Color.white, true, TextAnchor.MiddleRight);
                Ui.Stretch(dl.rectTransform, 0, 26, 0, 0);
                var c = Ui.Panel("Chat", content, Shapes.Hex("#2A3142"), false, 2.5f);
                Ui.Place(c.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, y), new Vector2(cw, hh));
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
                Ui.Place(text.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(76, -44), new Vector2(cw - 92, 66));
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
                            Ui.Place((RectTransform)pb.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(14 + b * 212, 14), new Vector2(204, 74));
                        }
                    }
                    else
                    {
                        var go = Hud.Pill(c.transform, m.Action, Hud.Mint, Hud.Ink, 21, () => { Sfx("ui_select_003", 0.5f); Hud.CloseModal(); m.OnAction?.Invoke(); });
                        Ui.Place((RectTransform)go.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(14, 14), new Vector2(m.OnDecline != null ? 400 : cw - 28, 74));
                        if (m.OnDecline != null)
                        {
                            var no = Hud.Pill(c.transform, "Not tonight", new Color(1, 1, 1, 0.12f), Color.white, 21, () => { Hud.CloseModal(); m.OnDecline(); });
                            Ui.Place((RectTransform)no.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-14, 14), new Vector2(220, 74));
                        }
                    }
                }
                down[col] -= hh + 14;
            }
            Ui.Place(content, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(1332, -Mathf.Min(down[0], down[1])));
            KeepScroll(scroll, "messages");
            if (inbox.Count > 0)
            {
                var hint = Ui.Label("Hint", body, "Swipe a text left to delete it", 16, Hud.Muted, false);
                Ui.Place(hint.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 22), new Vector2(480, 24));
            }
            var text2 = Hud.Pill(body, "Text a friend", new Color(1, 1, 1, 0.12f), Color.white, 22, () => PhoneDo("Text a friend"));
            Ui.Place((RectTransform)text2.transform, new Vector2(0, 0), new Vector2(0, 0), Vector2.zero, new Vector2(240, 66));
            var back = Hud.Pill(body, "Home screen", new Color(1, 1, 1, 0.12f), Color.white, 22, OpenPhone);
            Ui.Place((RectTransform)back.transform, new Vector2(1, 0), new Vector2(1, 0), Vector2.zero, new Vector2(240, 66));
        }

        // ---------- Bank ----------

        void OpenBank()
        {
            Hud.OpenModal("Bank", new Vector2(1400, 740), out var body);
            const float w = 434, h = 298, gap = 15; bool late = !Save.billsOff && (Overdue >= 7 || Save.powerOff), can = CanBuy(Save, Save.billsDue);
            RectTransform Block(int col, int row, int rows, Color color, string icon, string what, string value, Color ink, string more = null)
            {
                var c = Ui.Panel(what, body, color, false, 1.4f); Ui.Place(c.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(col * (w + gap), -row * (h + gap)), new Vector2(w, rows * h + (rows - 1) * gap));
                var pic = Hud.Art(c.transform, ActIcons.Art(icon), Vector2.zero, 84); Ui.Place(pic.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(26, -26), new Vector2(84, 84));
                var l = Ui.Label("What", c.transform, what, 26, new Color(ink.r, ink.g, ink.b, 0.8f), true, TextAnchor.UpperLeft); Ui.Place(l.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(26, -126), new Vector2(w - 50, 36));
                var v = Ui.Label("Value", c.transform, value, 46, ink, true, TextAnchor.UpperLeft); Hud.Fit(v, 24); Ui.Place(v.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(26, -160), new Vector2(w - 50, 60));
                if (more != null) { var m = Ui.Label("More", c.transform, more, 22, new Color(ink.r, ink.g, ink.b, 0.75f), false, TextAnchor.UpperLeft); Ui.Place(m.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(26, -226), new Vector2(w - 50, 60)); }
                return c.rectTransform;
            }
            var navy = Shapes.Hex("#26304F");
            Block(0, 0, 1, Hud.Gold, "bank", "Clean cash", "$" + Save.money.ToString("N0"), Hud.Ink);
            Block(0, 1, 1, Shapes.Hex("#5B38A6"), "money-with-wings", "Dirty cash", "$" + Save.dirty.ToString("N0"), Color.white);
            var bills = Block(1, 0, 2, late ? Shapes.Hex("#7A2B35") : navy, Save.powerOff ? "high-voltage" : late ? "warning" : "envelope", "Bills", Save.billsOff ? "Off" : Save.billsDue > 0 ? "$" + Save.billsDue.ToString("N0") : "All paid", Color.white, Save.powerOff ? "Your power is off!" : late ? Overdue + " days late" : null);
            var tog = Hud.Pill(bills, Save.billsOff ? "Turn bills on" : "Turn bills off", new Color(1, 1, 1, 0.14f), Color.white, 24, ToggleBills);
            Ui.Place((RectTransform)tog.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 24), new Vector2(w - 48, 76));
            if (Save.billsDue > 0)
            {
                var pay = Hud.Pill(bills, can ? "Pay them all" : "Not enough cash", can ? Hud.Mint : new Color(1, 1, 1, 0.08f), can ? Hud.Ink : Hud.Muted, 30, () => PhoneDo("Pay bills online"));
                Ui.Place((RectTransform)pay.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 114), new Vector2(w - 48, 96));
            }
            // The credit score on a half circle, 300 to 850.
            var credit = Block(2, 0, 1, navy, "credit-card", "Credit  ·  " + CreditName, Save.credit.ToString(), Save.credit >= 670 ? Hud.Mint : Save.credit >= 580 ? Hud.Gold : Hud.Coral, "Loans cost you " + Mathf.RoundToInt((LoanRate - 1) * 100) + "%");
            for (int i = 0; i < 2; i++)
            {
                var arc = Ui.Panel("Score", credit, i == 0 ? new Color(1, 1, 1, 0.14f) : Save.credit >= 670 ? Hud.Mint : Save.credit >= 580 ? Hud.Gold : Hud.Coral); arc.sprite = Icons.Ring(0.13f); arc.type = Image.Type.Filled; arc.fillMethod = Image.FillMethod.Radial360; arc.fillOrigin = (int)Image.Origin360.Bottom; arc.fillClockwise = true; arc.raycastTarget = false;
                arc.fillAmount = i == 0 ? 0.76f : 0.76f * Mathf.Clamp01((Save.credit - 300) / 550f); arc.rectTransform.localRotation = Quaternion.Euler(0, 0, -43); Ui.Place(arc.rectTransform, new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-96, -90), new Vector2(136, 136));
            }
            Block(2, 1, 1, navy, "automobile", "Car loan", Save.loanLeft > 0 ? "$" + Save.loanLeft.ToString("N0") : "Paid off", Color.white, Save.loanLeft > 0 ? "$" + Save.loanWeekly.ToString("N0") + " a week" : null);
        }

        // ---------- Screenshot tour ----------

        IEnumerator PhoneShots(Func<string, float, IEnumerator> snap)
        {
            Hud.CloseModal();
            if (ShopIn != null) { if (ShopIn == Vault) ExitVault(Home.GaragePanelStand); else if (InVilla) LeaveVilla(); }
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
            PhoneBadge();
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
