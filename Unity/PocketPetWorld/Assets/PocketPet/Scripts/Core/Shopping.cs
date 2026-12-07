using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Everything about going shopping: the cart that follows the pet down the aisles,
    /// the shelf and checkout sheets, paying, carrying bags and cups, enjoying a cafe
    /// order at a seat, and unpacking groceries and toys at home.
    public class Shopping : MonoBehaviour
    {
        Pet pet;
        GameHud hud;
        House house;
        GameObject cart, cup, bag;
        Store cartStore;
        string carried = "";
        int cartShown = -1;
        readonly List<GameObject> cartGoods = new List<GameObject>();
        public bool SheetOpen { get; private set; }
        readonly List<GameObject> taken = new List<GameObject>();
        Store wasIn;

        public static Shopping Build(Transform parent, Pet pet, GameHud hud, House house)
        {
            var go = new GameObject("Shopping");
            go.transform.SetParent(parent, false);
            var s = go.AddComponent<Shopping>();
            s.pet = pet; s.hud = hud; s.house = house;
            foreach (var store in Store.All) store.Watch(pet.transform);
            return s;
        }

        void Update()
        {
            var here = Store.At(pet.transform.position);
            // Inside a store you walk with the joystick, like pushing a real cart.
            if (here != null && here != wasIn && !hud.Walking)
            {
                hud.SetWalking(true);
                if (!here.IsWork) hud.ShowToast(here.UsesCart ? "Use the joystick to push your cart down the aisles. Tap anything on a shelf to grab it." : "Use the joystick to walk up to the counter.");
            }
            if (here != null && !hud.Walking) hud.SetWalking(true);
            if (here == null && wasIn != null) Restock();
            wasIn = here;
            // A cart while shopping in the grocery store or toy shop.
            if (here != null && here.UsesCart)
            {
                if (cart == null || cartStore != here)
                {
                    if (cart != null) Destroy(cart);
                    cart = Store.MakeCart(transform, pet.transform.position, pet.transform.eulerAngles.y);
                    cartStore = here;
                    cartShown = -1;
                    if (Cart.Store != here) { Cart.Clear(); Cart.Store = here; }
                }
                float scale = Mathf.Clamp(pet.Body.Height / 0.8f, 0.7f, 1.2f);
                var target = pet.transform.position + pet.transform.forward * (0.45f + 0.35f * scale);
                cart.transform.position = Vector3.Lerp(cart.transform.position, target, Time.deltaTime * 12f);
                cart.transform.rotation = Quaternion.Slerp(cart.transform.rotation, pet.transform.rotation, Time.deltaTime * 12f);
                cart.transform.localScale = Vector3.one * scale;
                if (cartShown != Cart.Count) FillCart();
            }
            else if (cart != null)
            {
                Destroy(cart);
                cart = null;
                if (Cart.Store == cartStore && Cart.Count > 0)
                {
                    Cart.Clear();
                    hud.ShowToast(pet.Name + " put the cart back. Pay at the register to take things home.");
                }
                cartStore = null;
            }


            // The cup and bag the pet carries.
            string now = string.Join(",", pet.Progress.bag);
            if (now != carried) { carried = now; RefreshProps(); }
        }

        void FillCart()
        {
            foreach (var g in cartGoods) if (g != null) Destroy(g);
            cartGoods.Clear();
            cartShown = Cart.Count;
            int i = 0;
            foreach (var kv in Cart.Counts)
            {
                var item = Cart.Store?.Find(kv.Key);
                if (item == null) continue;
                for (int k = 0; k < kv.Value && i < 10; k++, i++)
                {
                    var p = new Vector3(-0.13f + (i % 3) * 0.13f, 0.62f + (i / 6) * 0.1f, -0.2f + ((i / 3) % 2) * 0.22f);
                    cartGoods.Add(Shapes.RoundedBox(cart.transform, p, new Vector3(0.11f, 0.12f, 0.11f), Shapes.Mat(item.Color, 0.3f), "Goods", false, 0.02f));
                }
            }
        }

        void RefreshProps()
        {
            if (cup != null) Destroy(cup);
            if (bag != null) Destroy(bag);
            cup = bag = null;
            StoreItem drink = null; Store bagStore = null;
            foreach (var id in pet.Progress.bag)
            {
                var item = Store.FindAny(id);
                if (item == null) continue;
                if (item.Drink && drink == null) drink = item;
                else if (!item.Drink && bagStore == null) bagStore = Store.Of(id);
            }
            float h = pet.Body.Height;
            float s = h / 0.8f;
            if (drink != null)
            {
                cup = Store.MakeCup(pet.Body.transform, drink.Color, Store.Of(drink.Id)?.BrandColor ?? Color.green);
                cup.transform.localPosition = new Vector3(0.22f * s, 0.32f * s, 0.32f * s);
                cup.transform.localScale = Vector3.one * s * 1.1f;
            }
            if (bagStore != null)
            {
                bag = Store.MakeBag(pet.Body.transform, bagStore.BrandColor, bagStore.Title == "Market" ? 1.4f : 1.1f);
                bag.transform.localPosition = new Vector3(-0.28f * s, 0.15f * s, 0.05f * s);
                bag.transform.localScale *= s;
            }
        }

        void Restock()
        {
            foreach (var g in taken) if (g != null) g.SetActive(true);
            taken.Clear();
        }

        /// Tapping a product on a shelf: grab it if Mochi is standing close enough.
        public void Grab(ShelfProduct product)
        {
            var store = product.Store;
            var item = product.Item;
            var a = pet.transform.position; var b = product.transform.position; a.y = b.y = 0;
            if (Store.At(pet.transform.position) != store || Vector3.Distance(a, b) > 2.0f)
            {
                hud.ShowToast("Walk up to the shelf with the joystick, then tap it to grab it.");
                return;
            }
            if (pet.Stage < item.Min)
            {
                hud.ShowToast(item.Name + " is for when " + pet.Name + " is a " + Progress.StageName(item.Min).ToLowerInvariant() + ".");
                return;
            }
            if (Cart.Store != store) { Cart.Clear(); Cart.Store = store; }
            Cart.Add(item.Id, 1);
            product.gameObject.SetActive(false);
            taken.Add(product.gameObject);
            var look = b - a;
            if (look.sqrMagnitude > 0.01f) pet.transform.rotation = Quaternion.LookRotation(look);
            pet.Body.Bounce();
            hud.ShowToast("+1 " + item.Name.ToLowerInvariant() + "  (cart: " + Cart.Count + " items, " + Cart.Total + " bricks). Pay at the register when you're done.");
        }

        List<string> Of(string use) => pet.Progress.bag.FindAll(id => Store.FindAny(id)?.Use == use);

        static bool IsToySpot(Interactable item)
        {
            string t = item.Title.ToLowerInvariant();
            return t.Contains("toy") || t.Contains("chest") || t.Contains("basket");
        }

        // ---------- Actions on things ----------

        bool IsSeat(Interactable item)
        {
            var placed = house.Placed.Find(p => p.Use == item);
            if (placed != null && placed.Item.SitHeight > 0) return true;
            string t = item.Title.ToLowerInvariant();
            return t.Contains("table") || t.Contains("bench") || t.Contains("sofa") || t.Contains("chair") || t.Contains("stool") || t.Contains("blanket");
        }

        bool CarryingOrder => pet.Progress.bag.Exists(id => Store.FindAny(id)?.Use == "carry");

        /// Adds "Enjoy my order" to seats while carrying a cafe order, and "Eat the ..." to fridges.
        public void Prepare(Interactable item)
        {
            item.Actions.RemoveAll(a => a.Label == "Enjoy my order" || a.Label.StartsWith("Eat the ") || a.Label.StartsWith("Put "));
            bool atHome = house.IsInside(item.UsePoint);
            if (atHome && item.Title.ToLowerInvariant().Contains("fridge") && Of("pantry").Count > 0)
                item.Actions.Insert(0, new PetAction { Label = "Put groceries in the fridge", Need = NeedKind.Comfort, Gain = 0.05f, Seconds = 4, Pose = PetPose.Stand, Line = "Milk goes here...", Xp = 4 });
            if (atHome && IsToySpot(item) && Of("toy").Count > 0)
                item.Actions.Insert(0, new PetAction { Label = "Put new toys away", Need = NeedKind.Fun, Gain = 0.05f, Seconds = 3, Pose = PetPose.Play, Line = "A home for my new toys!", Xp = 4 });
            if (CarryingOrder && IsSeat(item))
                item.Actions.Insert(0, new PetAction { Label = "Enjoy my order", Need = NeedKind.Hunger, Gain = 0.05f, Seconds = 8, Pose = PetPose.Eat, Line = "Mmm, so good!", Xp = 6 });
            if (item.Title.ToLowerInvariant().Contains("fridge"))
            {
                var seen = new List<string>();
                foreach (var id in pet.Progress.pantry)
                {
                    if (seen.Contains(id) || seen.Count >= 4) continue;
                    seen.Add(id);
                    var food = Store.FindAny(id);
                    if (food != null)
                        item.Actions.Insert(0, new PetAction { Label = "Eat the " + food.Name.ToLowerInvariant(), Need = NeedKind.Hunger, Gain = 0.05f, Seconds = 6, Pose = PetPose.Eat, Line = "Yum!", Xp = 4 });
                }
            }
        }

        /// Handles shelves, registers, enjoying an order and eating groceries. Returns true if it did.
        public bool Finish(Interactable item, PetAction action)
        {
            if (item == null) return false;
            foreach (var store in Store.All)
            {
                if (store.SectionOf.TryGetValue(item, out var section))
                {
                    OpenSheet(store, StoreSheet.Mode.Shelf, section);
                    return true;
                }
                if (item == store.Register && (action.Label == "Order at the counter" || action.Label == "Check out"))
                {
                    if (store.UsesCart && Cart.Count == 0 && Cart.Store == store)
                    {
                        hud.ShowToast("The cart is empty. Grab things off the shelves first!");
                        return true;
                    }
                    OpenSheet(store, store.UsesCart ? StoreSheet.Mode.Checkout : StoreSheet.Mode.Menu, null);
                    return true;
                }
            }
            if (action.Label == "Put groceries in the fridge")
            {
                var food = Of("pantry");
                foreach (var id in food) { pet.Progress.bag.Remove(id); pet.Progress.pantry.Add(id); }
                pet.First("groceries-away", "Put away the first groceries");
                hud.ShowToast("All " + food.Count + " groceries are in the fridge. Tap the fridge any time to eat them.");
                pet.Save();
                return true;
            }
            if (action.Label == "Put new toys away")
            {
                var toys = Of("toy");
                var names = new List<string>();
                foreach (var id in toys) { pet.Progress.bag.Remove(id); if (!pet.Progress.toys.Contains(id)) pet.Progress.toys.Add(id); names.Add(Store.FindAny(id).Name.ToLowerInvariant()); }
                hud.ShowToast("Put away: " + string.Join(", ", names) + ". Tap " + pet.Name + " to play with them!");
                pet.Save();
                return true;
            }
            if (action.Label == "Enjoy my order")
            {
                var enjoyed = new List<string>();
                float hunger = 0, fun = 0, comfort = 0;
                pet.Progress.bag.RemoveAll(id =>
                {
                    var food = Store.FindAny(id);
                    if (food == null || food.Use != "carry") return false;
                    hunger += food.Hunger; fun += food.Fun; comfort += food.Comfort;
                    enjoyed.Add(food.Name.ToLowerInvariant());
                    return true;
                });
                pet.Needs.Add(NeedKind.Hunger, hunger);
                pet.Needs.Add(NeedKind.Fun, fun);
                pet.Needs.Add(NeedKind.Comfort, comfort);
                string where = item.Title == "Cafe table" ? "at the cafe" : item.Title == "Park bench" ? "on a park bench" : "at home";
                pet.First("cafe-" + where, "First " + (enjoyed.Count > 0 ? enjoyed[0] : "treat") + " " + where);
                hud.ShowToast(pet.Name + " loved the " + string.Join(" and ", enjoyed) + "!");
                pet.Save();
                return true;
            }
            if (action.Label.StartsWith("Eat the "))
            {
                string name = action.Label.Substring(8);
                var id = pet.Progress.pantry.Find(x => Store.FindAny(x)?.Name.ToLowerInvariant() == name);
                var food = id != null ? Store.FindAny(id) : null;
                if (food != null)
                {
                    pet.Progress.pantry.Remove(id);
                    pet.Needs.Add(NeedKind.Hunger, food.Hunger);
                    pet.Needs.Add(NeedKind.Fun, food.Fun);
                    hud.ShowToast(pet.Progress.pantry.Count == 0 ? "That was the last of the groceries. Time for a market trip!" : "Yum! " + food.Name + ".");
                    pet.Save();
                }
                return true;
            }
            return false;
        }

        public StoreSheet Sheet { get; private set; }

        public void OpenSheet(Store store, StoreSheet.Mode mode, string section)
        {
            if (SheetOpen) return;
            SheetOpen = true;
            hud.CloseRing();
            hud.SetPlayVisible(false);
            Sheet = StoreSheet.Open(hud.Safe, store, mode, section, pet, paid =>
            {
                SheetOpen = false;
                Sheet = null;
                hud.SetPlayVisible(true);
                if (paid) Pay(store);
            });
        }

        public void Pay(Store store)
        {
            int total = Cart.Total;
            if (Cart.Count == 0) return;
            if (!pet.Spend(total)) { hud.ShowToast("Not enough bricks."); return; }
            var names = new List<string>();
            foreach (var kv in Cart.Counts)
            {
                var item = store.Find(kv.Key);
                if (item == null) continue;
                for (int i = 0; i < kv.Value; i++) pet.Progress.bag.Add(kv.Key);
                names.Add(kv.Value > 1 ? kv.Value + " " + item.Name.ToLowerInvariant() : item.Name.ToLowerInvariant());
            }
            Cart.Clear();
            if (cart != null) FillCart();
            string did = store.Title == "Cafe" ? "Have a treat" : store.Title == "Toy shop" ? "Buy a toy" : "Get groceries";
            pet.Report(did);
            pet.First("shop-" + store.Title, "First trip to " + store.Brand);
            pet.Grow(4);
            string next = store.Title == "Cafe"
                ? "Take it to a table, a park bench, or home to enjoy."
                : store.Title == "Market" ? "Walk the bags home and put them in the fridge." : "Walk it home and put it on the toy shelf.";
            hud.ShowToast("Paid " + total + " bricks for " + string.Join(", ", names) + ". " + next);
            hud.Say(Voice.Speak(pet.Stage, store.Title == "Cafe" ? "Thank you!" : "Bag please!"));
            pet.Save();
        }

        // ---------- Toys ----------

        public List<(string, Color, System.Action)> ToyOptions()
        {
            var options = new List<(string, Color, System.Action)>();
            for (int i = pet.Progress.toys.Count - 1; i >= 0 && options.Count < 3; i--)
            {
                var toy = Store.FindAny(pet.Progress.toys[i]);
                if (toy == null) continue;
                var t = toy;
                options.Add(("Play: " + t.Name.ToLowerInvariant(), Needs.Tint(NeedKind.Fun), () => PlayWith(t)));
            }
            return options;
        }

        void PlayWith(StoreItem toy)
        {
            pet.Needs.Add(NeedKind.Fun, toy.Fun);
            pet.Needs.Add(NeedKind.Comfort, toy.Comfort);
            pet.Body.Bounce();
            pet.Grow(2);
            hud.Say(Voice.Speak(pet.Stage, "I love my " + toy.Name.ToLowerInvariant() + "!"));
            pet.First("toy-" + toy.Id, "First time playing with the " + toy.Name.ToLowerInvariant());
            pet.Report("toy");
        }
    }
}
