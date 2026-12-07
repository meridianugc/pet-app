using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// The shopping cart for the store the pet is in.
    public static class Cart
    {
        public static Store Store;
        public static readonly Dictionary<string, int> Counts = new Dictionary<string, int>();

        public static int Count { get { int n = 0; foreach (var c in Counts.Values) n += c; return n; } }
        public static int Total
        {
            get
            {
                int sum = 0;
                if (Store == null) return 0;
                foreach (var kv in Counts) { var item = Store.Find(kv.Key); if (item != null) sum += item.Price * kv.Value; }
                return sum;
            }
        }
        public static int Of(string id) => Counts.TryGetValue(id, out var n) ? n : 0;
        public static void Add(string id, int delta)
        {
            int n = Mathf.Clamp(Of(id) + delta, 0, 9);
            if (n == 0) Counts.Remove(id); else Counts[id] = n;
            Changed?.Invoke();
        }
        public static void Clear() { Counts.Clear(); Changed?.Invoke(); }
        public static event Action Changed;
    }

    /// A shelf, the cafe menu or the checkout, as a sheet over the bottom of the screen.
    public class StoreSheet : MonoBehaviour
    {
        public enum Mode { Shelf, Menu, Checkout }

        Store store;
        Mode mode;
        string section;
        Pet pet;
        Action<bool> closed;      // true when the pet paid
        RectTransform list, tabs;
        Text cartText;
        Button payButton;
        Text payText;
        string tab;

        public static StoreSheet Open(RectTransform parent, Store store, Mode mode, string section, Pet pet, Action<bool> closed)
        {
            var bg = Ui.Panel("Store sheet", parent, Ui.Card);
            Ui.Shadow(bg, 0.22f, 8);
            var rect = bg.rectTransform;
            float room = parent.rect.height > 1 ? parent.rect.height - 16 : 360;
            Ui.Place(rect, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-12, 0), new Vector2(366, Mathf.Min(470, room)));
            var sheet = bg.gameObject.AddComponent<StoreSheet>();
            sheet.store = store; sheet.mode = mode; sheet.section = section; sheet.pet = pet; sheet.closed = closed;
            if (Cart.Store != store) { Cart.Clear(); Cart.Store = store; }
            sheet.Build();
            return sheet;
        }

        void Build()
        {
            var rect = (RectTransform)transform;
            var band = Ui.Panel("Brand", rect, store.BrandColor);
            Ui.Place(band.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, 0), new Vector2(366, 54));
            var brand = Ui.Label("Brand name", band.transform, store.Brand, 12, new Color(1, 1, 1, 0.85f), true, TextAnchor.MiddleLeft);
            Ui.Place(brand.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, -6), new Vector2(240, 16));
            string heading = mode == Mode.Menu ? "Menu" : mode == Mode.Checkout ? "Checkout" : section;
            var title = Ui.Label("Title", band.transform, heading, 19, Color.white, true, TextAnchor.MiddleLeft);
            Ui.Place(title.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, -22), new Vector2(240, 26));
            var close = Ui.Button("Close", band.transform, mode == Mode.Checkout ? "Back" : "Close", Color.white, Ui.Ink, 13, () => Close(false));
            Ui.Place((RectTransform)close.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-10, 0), new Vector2(72, 32));

            float top = -60;
            if (mode == Mode.Menu)
            {
                tabs = Ui.Rect("Tabs", rect);
                Ui.Place(tabs, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, top), new Vector2(340, 30));
                var names = new List<string>();
                foreach (var i in store.Items) if (!names.Contains(i.Section)) names.Add(i.Section);
                tab = names.Count > 0 ? names[0] : "";
                for (int i = 0; i < names.Count; i++)
                {
                    string n = names[i];
                    var b = Ui.Button(n, tabs, n, Color.white, Ui.Ink, 13, () => { tab = n; Fill(); });
                    Ui.Place((RectTransform)b.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(i * 112, 0), new Vector2(106, 28));
                }
                top -= 36;
            }

            var view = Ui.Rect("View", rect);
            view.anchorMin = new Vector2(0, 0); view.anchorMax = new Vector2(1, 1);
            view.offsetMin = new Vector2(10, 74); view.offsetMax = new Vector2(-10, top);
            view.gameObject.AddComponent<RectMask2D>();
            list = Ui.Rect("List", view);
            list.anchorMin = list.anchorMax = new Vector2(0, 1);
            list.pivot = new Vector2(0, 1);
            list.anchoredPosition = Vector2.zero;
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = list;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;

            // The cart bar.
            var bar = Ui.Panel("Cart bar", rect, Shapes.Hex("#F4EFFF"));
            Ui.Place(bar.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 10), new Vector2(346, 56));
            cartText = Ui.Label("Cart", bar.transform, "", 13, Ui.Ink, true, TextAnchor.MiddleLeft);
            Ui.Place(cartText.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(12, 0), new Vector2(180, 44));
            string payLabel = mode == Mode.Shelf ? "Done" : "Pay";
            payButton = Ui.Button("Pay", bar.transform, payLabel, store.BrandColor, Color.white, 15, Pay);
            Ui.Place((RectTransform)payButton.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-8, 0), new Vector2(140, 42));
            payText = payButton.GetComponentInChildren<Text>();

            Cart.Changed += OnCart;
            Fill();
        }

        void OnCart() { if (this == null) return; if (mode == Mode.Checkout) Fill(); else Refresh(); }
        void OnDestroy() => Cart.Changed -= OnCart;

        List<StoreItem> Shown()
        {
            var items = new List<StoreItem>();
            foreach (var i in store.Items)
            {
                if (!i.InSeason) continue;
                if (mode == Mode.Shelf && i.Section != section) continue;
                if (mode == Mode.Menu && i.Section != tab) continue;
                if (mode == Mode.Checkout && Cart.Of(i.Id) == 0) continue;
                items.Add(i);
            }
            return items;
        }

        void Fill()
        {
            foreach (Transform child in list) { child.gameObject.SetActive(false); Destroy(child.gameObject); }
            var items = Shown();
            float y = 0;
            if (items.Count == 0)
            {
                var empty = Ui.Label("Empty", list, "Your cart is empty. Grab things off the shelves first!", 14, Ui.InkSoft);
                Ui.Place(empty.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -10), new Vector2(340, 60));
            }
            foreach (var item in items)
            {
                var it = item;
                bool tooYoung = pet.Stage < it.Min;
                var row = Ui.Panel(it.Name, list, Color.white);
                Ui.Place(row.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, y), new Vector2(344, 58));
                var dot = Ui.Panel("Dot", row.transform, it.Color, true);
                Ui.Shadow(dot, 0.12f, 2);
                Ui.Place(dot.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(34, 34));
                var name = Ui.Label("Name", row.transform, it.Name + (it.Seasonal ? "  *" : ""), 14, tooYoung ? Ui.InkSoft : Ui.Ink, true, TextAnchor.MiddleLeft);
                Ui.Place(name.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(52, -6), new Vector2(170, 22));
                var about = Ui.Label("About", row.transform, tooYoung ? "When " + pet.Name + " is a " + Progress.StageName(it.Min).ToLowerInvariant() : it.About, 11, Ui.InkSoft, false, TextAnchor.MiddleLeft);
                Ui.Place(about.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(52, -28), new Vector2(170, 22));
                var price = Ui.Label("Price", row.transform, it.Price.ToString(), 14, Ui.Ink, true, TextAnchor.MiddleRight);
                Ui.Place(price.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-108, 0), new Vector2(34, 24));
                if (!tooYoung)
                {
                    var minus = Ui.Button("Minus", row.transform, "-", Shapes.Hex("#F4EFFF"), Ui.Accent, 18, () => Cart.Add(it.Id, -1));
                    Ui.Place((RectTransform)minus.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-70, 0), new Vector2(32, 32));
                    var qty = Ui.Label("Qty", row.transform, Cart.Of(it.Id).ToString(), 14, Ui.Ink, true);
                    Ui.Place(qty.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-44, 0), new Vector2(24, 24));
                    qty.name = "Qty " + it.Id;
                    var plus = Ui.Button("Plus", row.transform, "+", store.BrandColor, Color.white, 18, () => Cart.Add(it.Id, 1));
                    Ui.Place((RectTransform)plus.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-6, 0), new Vector2(32, 32));
                }
                y -= 64;
            }
            list.sizeDelta = new Vector2(344, Mathf.Max(60, -y));
            Refresh();
        }

        void Refresh()
        {
            if (this == null || cartText == null) return;
            foreach (var t in list.GetComponentsInChildren<Text>())
                if (t.name.StartsWith("Qty ")) t.text = Cart.Of(t.name.Substring(4)).ToString();
            int n = Cart.Count, total = Cart.Total;
            cartText.text = n == 0 ? "Cart is empty" : "Cart: " + n + (n == 1 ? " item" : " items") + "\n" + total + " bricks";
            if (mode != Mode.Shelf) payText.text = n == 0 ? "Pay" : "Pay " + total;
        }

        void Pay()
        {
            if (mode == Mode.Shelf) { Close(false); return; }
            if (Cart.Count == 0) { Close(false); return; }
            if (pet.Progress.bricks < Cart.Total) { cartText.text = "Not enough bricks.\nTake something out."; return; }
            Close(true);
        }

        public void Dismiss() => Close(false);

        void Close(bool paid)
        {
            Destroy(gameObject);
            closed?.Invoke(paid);
        }
    }
}
