using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Maple Outfitters, the walk-in gun store on Main Street. Members only: the door opens
    /// once you're in the after-dark life. Guns need a carry permit (Vic sells street guns
    /// without one), plus body armor, ammo, med kits and a range out back to train your Aim.
    public partial class Life
    {
        static readonly Vector3 OutfittersDoor = new Vector3(84, 0, -68.38f);
        static readonly Vector3 OutfittersStand = new Vector3(84, 0, -67.3f);

        public Workplace ShopIn { get; private set; }
        bool Inside => AtWork || ShopIn != null;
        Workplace Outfitters;
        GameObject membersOnly;
        bool outfittersPinned;
        int shopTab;

        // The range.
        float[] targetUp, targetLeft;
        float rangeLeft, popClock;
        int rangeScore, rangeHits, rangeShots;

        void SetUpOutfitters()
        {
            Outfitters = Workplace.Build(transform, "guns", new Vector3(460, 0, 30));
            var w = Outfitters;
            targetUp = new float[w.Targets.Count];
            targetLeft = new float[w.Targets.Count];
            w.Exit.Add(new Act { Name = "Leave the shop", Minutes = 1, OnDone = l => l.LeaveShop() });
            for (int i = 0; i < 4; i++)
            {
                string kind = i == 0 ? "pistols" : i == 1 ? "SMGs" : i == 2 ? "shotguns" : "rifles";
                w.St["rack" + i].Add(new Act { Name = "Look at the " + kind, Minutes = 0, Line = "Let's see what they've got.", OnDone = l => l.OpenOutfitters(0) });
            }
            w.St["counter"].Add(new Act { Name = "Shop at the counter", Minutes = 0, OnDone = l => l.OpenOutfitters(0) });
            w.St["counter"].Add(new Act { Name = "Apply for a carry permit · $" + Arms.PermitPrice, Minutes = 15, Line = "I'd like a carry permit.", Blocked = s => s.permit ? "You already have one" : !CanBuy(s, Arms.PermitPrice) ? "Not enough money" : null, OnDone = l => l.ApplyPermit() });
            w.Boss.Add(new Act { Name = "Ask Dusty for tips", Minutes = 5, Main = Need.Social, Gain = 25, OnDone = l => l.Toast("Dusty: \"" + l.DustyTip() + "\"") });
            w.Boss.Add(new Act { Name = "Shoot the breeze", Minutes = 20, Main = Need.Social, Gain = 90, Trains = Skill.Charisma, Xp = 15, Line = "Slow day?" });
            w.St["armor"].Add(new Act { Name = "Try on body armor", Minutes = 0, OnDone = l => l.OpenOutfitters(1) });
            w.St["ammo"].Add(new Act { Name = "Stock up on ammo", Minutes = 0, OnDone = l => l.OpenOutfitters(2) });
            w.St["gear"].Add(new Act { Name = "Look at gear", Minutes = 0, OnDone = l => l.OpenOutfitters(3) });
            w.St["longguns"].Add(new Act { Name = "Look at the sniper rifles", Minutes = 0, Line = "Now that's a rifle.", OnDone = l => l.OpenOutfitters(4) });
            w.St["range"].Add(new Act { Name = "Shoot a round · $" + Arms.RangePrice, Minutes = 1, Cost = Arms.RangePrice, Line = "Eyes and ears on.", Blocked = s => rangeOn ? "You're already shooting" : null, OnDone = l => l.StartRange() });
            w.St["range"].Add(new Act { Name = "Run practice drills", Minutes = 45, Cost = 15, Trains = Skill.Aim, Xp = 60, Anim = "shoot_onehanded", Also = new[] { (Need.Fun, 20f), (Need.Energy, -6f) }, Line = "Breathe, aim, squeeze." });
            OutfittersDoorway();
            if (vicThing != null)
                vicThing.Add(new Act { Name = "Buy a street gun", Minutes = 0, Line = "I need something without paperwork.", OnDone = l => l.OpenVicArms() });
            if (shedThing != null)
                shedThing.Add(new Act { Name = "Buy a street gun", Minutes = 0, Line = "Something without paperwork.", Blocked = s => !s.dealOn ? "Get Vic's number in the Hustles app first" : null, OnDone = l => l.OpenVicArms() });
        }

        string DustyTip() =>
            !Save.permit ? "No permit, no sale. Fifteen minutes at the counter and a clean-ish record." :
            Save.armorKind == 0 ? "Wear a vest. The Vipers don't miss forever." :
            AimLevel < 3 ? "Spend time on the range. Your Aim skill makes every gun better." :
            Save.medkits == 0 ? "Carry a med kit or two. Patch up mid-fight with the plus button." :
            "Keep moving when they shoot back. Standing still makes you easy.";

        void OutfittersDoorway()
        {
            var door = new GameObject("Outfitters door");
            door.transform.SetParent(Town.transform, false);
            door.transform.position = OutfittersDoor;
            door.transform.rotation = Quaternion.Euler(0, 180, 0);
            var glass = Shapes.Mat(Shapes.Hex("#2E2A26"), 0.85f);
            var frame = Shapes.Mat(Shapes.Hex("#C2622D"), 0.5f);
            Shapes.Box(door.transform, new Vector3(-0.5f, 1.2f, 0), new Vector3(0.96f, 2.4f, 0.08f), glass, "Door");
            Shapes.Box(door.transform, new Vector3(0.5f, 1.2f, 0), new Vector3(0.96f, 2.4f, 0.08f), glass, "Door");
            Shapes.Box(door.transform, new Vector3(0, 2.46f, 0), new Vector3(2.2f, 0.14f, 0.14f), frame, "Frame");
            foreach (var x in new[] { -1.06f, 1.06f }) Shapes.Box(door.transform, new Vector3(x, 1.2f, 0), new Vector3(0.1f, 2.5f, 0.14f), frame, "Jamb");
            foreach (var x in new[] { -0.07f, 0.07f }) Shapes.Box(door.transform, new Vector3(x, 1.2f, -0.06f), new Vector3(0.04f, 0.45f, 0.04f), Shapes.Mat(Shapes.Hex("#C9CED8"), 0.9f), "Handle");
            Shapes.RoundedBox(door.transform, new Vector3(0, 0.01f, -0.6f), new Vector3(1.8f, 0.02f, 0.9f), Shapes.Mat(Shapes.Hex("#3A3F4C"), 0.1f), "Mat", false, 0.02f);
            // A target logo in the window, and a red plaque while you're not a member.
            int n = 0;
            foreach (var (r, c) in new[] { (0.5f, "#C2622D"), (0.34f, "#F4EFE4"), (0.18f, "#C2622D") })
            {
                var ring = Shapes.Cylinder(door.transform, new Vector3(-2.3f, 1.5f, -0.05f - 0.025f * n++), new Vector3(r, 0.01f, r), Shapes.Mat(Shapes.Hex(c), 0.3f), "Logo");
                ring.transform.localRotation = Quaternion.Euler(90, 0, 0);
            }
            membersOnly = new GameObject("Members only");
            membersOnly.transform.SetParent(door.transform, false);
            Town.Sign(door.transform.TransformPoint(new Vector3(0, 1.55f, -0.12f)), 0, "MEMBERS ONLY", "#E2463A", 1.1f, 0.3f, membersOnly.transform);
            var t = door.AddComponent<Thing>();
            t.Id = "outfitters"; t.Title = "Maple Outfitters";
            t.Stand = OutfittersStand; t.Face = 180;
            var box = door.AddComponent<BoxCollider>(); box.center = new Vector3(0, 1.3f, -0.3f); box.size = new Vector3(2.4f, 2.7f, 1.2f);
            t.Add(new Act { Name = "Go inside", Minutes = 1, Blocked = OutfittersBlocked, OnDone = l => l.EnterShop() });
            t.Add(new Act { Name = "Knock", Minutes = 1, Line = "Hello?", Blocked = s => s.dealOn ? "The door's open to you" : null, OnDone = l => l.Toast("A voice through the door: \"Members only. Somebody in the life has to vouch for you.\"") });
        }

        static string OutfittersBlocked(LifeSave s)
        {
            if (!s.dealOn) return "Members only. Someone in the life has to vouch for you";
            if (s.wanted > 0) return "Lose the police first";
            if (s.minute < 9 * 60 || s.minute >= 23 * 60) return "Open 9 AM to 11 PM";
            return null;
        }

        void OutfittersTick()
        {
            bool member = Save.dealOn;
            if (membersOnly != null && membersOnly.activeSelf == member) membersOnly.SetActive(!member);
            if (member != outfittersPinned)
            {
                outfittersPinned = member;
                var pin = (new Vector2(OutfittersDoor.x, -73.5f), Shapes.Hex("#C2622D"), "Maple Outfitters");
                if (member) Town.Pins.Add(pin); else Town.Pins.RemoveAll(p => p.label == "Maple Outfitters");
            }
            if (ShopIn == Outfitters && Save.minute >= 23 * 60 && !rangeOn && !Hud.Busy) { Toast("Dusty: \"Closing time. Out you go.\""); LeaveShop(); }
        }

        void EnterShop()
        {
            if (OutfittersBlocked(Save) != null) { Toast(OutfittersBlocked(Save), true); return; }
            ShopIn = Outfitters;
            You.ResetAll();
            You.Grid = ShopIn.Grid;
            You.Place(ShopIn.Entry, 90);
            ShopCamera();
            Sfx("ui_open_002", 0.5f);
            if (Save.First("outfitters")) Toast("Dusty: \"Welcome to Maple Outfitters. Guns on the back wall, armor on the left, range behind the glass.\"");
        }

        void ShopCamera()
        {
            Rig.Mode = CameraRig.View.Overview;
            Rig.FollowTarget = null;
            Rig.Bounds = ShopIn.Bounds;
            Rig.Focus = ShopIn.Center; Rig.Yaw = 0; Rig.Pitch = 48; Rig.Distance = 17;
            Rig.Snap();
        }

        void LeaveShop()
        {
            if (rangeOn) EndRange(false);
            ShopIn = null;
            You.ResetAll();
            You.Grid = null;
            You.Place(OutfittersStand, 0);
            Rig.Mode = CameraRig.View.Overview;
            Rig.Bounds = Town.CamBounds;
            Rig.Focus = OutfittersStand; Rig.Yaw = 0; Rig.Pitch = 42; Rig.Distance = 22;
            Rig.FollowTarget = You.transform;
            Rig.Snap();
        }

        void ApplyPermit()
        {
            if (Save.busts >= 3 || Save.arrests >= 3)
            {
                Sfx("ui_error_004", 0.6f);
                Toast("Dusty: \"Your record came back... long. No permit. Maybe ask around after dark.\"", true);
                Save.money += Arms.PermitPrice;   // refunded
                return;
            }
            Spend(Arms.PermitPrice, "Carry permit");
            Save.permit = true;
            Burst(You.Head, Shapes.Hex("#C2622D"));
            Sfx("jingle_skill", 0.6f);
            Toast("Carry permit approved! You can buy guns at the counter now.");
        }

        // ---------- The shop menu ----------

        void OpenOutfitters(int tab)
        {
            shopTab = tab;
            Hud.OpenModal("Maple Outfitters", new Vector2(1320, 720), out var body);
            string[] tabs = { "Guns", "Armor", "Ammo", "Gear", "Sniper" };
            for (int i = 0; i < tabs.Length; i++)
            {
                int k = i;
                var pill = Hud.Pill(body, tabs[i], i == tab ? Shapes.Hex("#C2622D") : new Color(1, 1, 1, 0.1f), Color.white, 23, () => OpenOutfitters(k));
                Ui.Place((RectTransform)pill.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(i * 156, 0), new Vector2(146, 54));
            }
            var cash = Ui.Label("Cash", body, "$" + Save.money.ToString("N0") + (Save.dirty > 0 ? "  ·  dirty $" + Save.dirty.ToString("N0") : "") + "\n" + (Save.permit ? "Carry permit on file" : "No carry permit yet"), 20, Save.permit ? Hud.Gold : Hud.Coral, true, TextAnchor.MiddleRight);
            Ui.Place(cash.rectTransform, new Vector2(1, 1), new Vector2(1, 1), Vector2.zero, new Vector2(430, 58));
            var area = Ui.Rect("Area", body);
            Ui.Stretch(area, 0, 0, 72, 0);
            switch (tab)
            {
                case 0: GunCards(area, new[] { 0, 1, 2, 3, 4 }, false); break;
                case 1: ArmorCards(area); break;
                case 2: AmmoCards(area, new[] { 0, 1, 2, 3 }, 1, false); break;
                case 4: SniperCards(area); break;
                default: GearCards(area); break;
            }
        }

        RectTransform ShopCard(RectTransform area, int i, int count, string band, string kind, string name, out float w)
        {
            w = (area.rect.width > 10 ? area.rect.width : 1252) ;
            w = (w - 14 * (count - 1)) / count;
            var card = Hud.Card(name, area, new Color(1, 1, 1, 0.07f));
            Ui.Place(card.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(i * (w + 14), 0), new Vector2(w, 520));
            var top = Ui.Panel("Band", card.transform, Shapes.Hex(band), false, 1.6f);
            Ui.Place(top.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(10, -10), new Vector2(w - 20, 62));
            var k = Ui.Label("Kind", top.transform, kind.ToUpperInvariant(), 14, new Color(1, 1, 1, 0.8f), true, TextAnchor.UpperLeft);
            Ui.Place(k.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, -6), new Vector2(w - 40, 20));
            var n = Ui.Label("Name", top.transform, name, 25, Color.white, true, TextAnchor.UpperLeft);
            Hud.Fit(n, 14);
            Ui.Place(n.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, -25), new Vector2(w - 40, 34));
            return card.rectTransform;
        }

        void Stat(RectTransform card, float w, int row, string label, float v)
        {
            float y = -196 - row * 46;
            var l = Ui.Label(label, card, label, 18, Hud.Muted, true, TextAnchor.MiddleLeft);
            Ui.Place(l.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, y), new Vector2(w - 36, 22));
            var bg = Ui.Panel("Bg", card, new Color(1, 1, 1, 0.1f), false, 4f);
            Ui.Place(bg.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, y - 24), new Vector2(w - 36, 10));
            var bar = Ui.Panel("Bar", bg.transform, Shapes.Hex("#F2A23A"), false, 4f);
            bar.rectTransform.anchorMin = Vector2.zero; bar.rectTransform.anchorMax = new Vector2(Mathf.Clamp(v, 0.06f, 1), 1);
            bar.rectTransform.offsetMin = bar.rectTransform.offsetMax = Vector2.zero;
        }

        static readonly Color ShelfBack = new Color(0.2f, 0.225f, 0.3f);

        /// The product itself, photographed, on the shelf part of the card.
        void Shelf(RectTransform card, float w, string key, Func<Transform, GameObject> build, float yaw = 62, float pitch = 10)
        {
            var back = Ui.Panel("Shelf", card, ShelfBack, false, 2f);
            Ui.Place(back.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(10, -78), new Vector2(w - 20, 112));
            Photo.Into(back.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(w - 36, 100), key, ShelfBack, build, yaw, pitch);
        }

        void Shelf(RectTransform card, float w, string icon)
        {
            var back = Ui.Panel("Shelf", card, ShelfBack, false, 2f);
            Ui.Place(back.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(10, -78), new Vector2(w - 20, 112));
            Hud.Art(back.transform, ActIcons.Art(icon), Vector2.zero, 100);
        }

        void Blurb(RectTransform card, float w, string text, float y = -114)
        {
            var b = Ui.Label("Blurb", card, text, 19, Color.white, false, TextAnchor.UpperLeft);
            Ui.Place(b.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, y), new Vector2(w - 36, 70));
        }

        void CardButton(RectTransform card, float w, string text, bool on, Action click, float y = 0)
        {
            var b = Hud.Pill(card, text, on ? Hud.Mint : new Color(1, 1, 1, 0.12f), on ? Hud.Ink : Hud.Muted, 21, () => { if (on) click(); });
            Ui.Place((RectTransform)b.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(14, 14 + y), new Vector2(w - 28, 60));
        }

        void GunCards(RectTransform area, int[] list, bool vic)
        {
            for (int i = 0; i < list.Length; i++)
            {
                int g = list[i];
                var gun = Arms.Guns[g];
                var card = ShopCard(area, i, list.Length, gun.Street ? "#6B5444" : "#C2622D", gun.Kind, gun.Name, out float w);
                Shelf(card, w, "gun" + g, p => Arms.Make(p, g));
                Stat(card, w, 0, "Damage", gun.Damage / 75f);
                Stat(card, w, 1, "Fire rate", 1 - (gun.Rate - 0.08f) / 0.85f);
                Stat(card, w, 2, "Range", gun.Range / 28f);
                Stat(card, w, 3, "Accuracy", gun.Accuracy);
                var holds = Ui.Label("Mag", card, "Holds " + gun.Mag + "  ·  " + Arms.Ammo[gun.Ammo].name.ToLower(), 17, Hud.Muted, false, TextAnchor.MiddleLeft);
                Ui.Place(holds.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(18, 84), new Vector2(w - 36, 24));
                bool owned = Save.guns.Contains(g);
                int price = gun.Price;
                if (owned) CardButton(card, w, Save.gun == g ? "In your hand" : "Carry this one", Save.gun != g, () => { Save.gun = g; mag = -1; Toast(gun.Name + " in hand."); Refresh(vic); });
                else if (!vic && !Save.permit) CardButton(card, w, "Needs a permit", false, null);
                else CardButton(card, w, "Buy · $" + price.ToString("N0"), vic ? Save.money + Save.dirty >= price : CanBuy(Save, price), () => BuyGun(g, vic));
            }
        }

        void Refresh(bool vic) { if (vic) OpenVicArms(); else OpenOutfitters(shopTab); }

        void BuyGun(int g, bool vic, bool dirty = false)
        {
            var gun = Arms.Guns[g];
            if (dirty) PayDirty(gun.Price);
            else if (vic) PayMixed(gun.Price); else Spend(gun.Price, gun.Name);
            Save.guns.Add(g);
            if (gun.Sniper && Save.scope <= 0) { Save.scope = 1; Save.scopesOwned |= 2; }
            Save.gun = g;
            mag = -1;
            // A gun comes with a box of rounds.
            Save.ammo[gun.Ammo] += Arms.Ammo[gun.Ammo].box;
            if (vic) Save.heat = Mathf.Min(100, Save.heat + 5);
            Sfx("jingle_money", 0.5f);
            PlayClip(Arms.Sound("reload"), 0.6f);
            Burst(You.Head, Shapes.Hex("#C2622D"));
            Toast((vic ? "Vic slides it over. " : "") + gun.Name + " is yours, with a box of " + Arms.Ammo[gun.Ammo].name.ToLower() + (gun.Sniper ? ". Climb to a sniper nest: Main Street, Maple City or Halden Tower (they're on your map)." : ". Hold the Fire button out on the street to use it.") + (vic ? "  Heat +5" : ""));
            if (!Shooting) Save.Write();
            if (!vic && gun.Sniper) OpenOutfitters(4); else Refresh(vic);
        }

        /// Straight from the dirty pile, with the 25% under-the-table premium.
        void PayDirty(int price)
        {
            int cost = Mathf.CeilToInt(price * DirtyPremium);
            Save.dirty = Mathf.Max(0, Save.dirty - cost);
            Save.heat = Mathf.Min(100, Save.heat + 2);
            Sfx("impactTin_medium_001", 0.4f);
            Toast("Paid $" + cost.ToString("N0") + " in dirty cash (25% extra). Dusty didn't count it twice.");
        }

        bool CanPayDirty(int price) => Save.dealOn && Save.dirty >= Mathf.CeilToInt(price * DirtyPremium);

        // ---------- Long guns ----------

        void SniperCards(RectTransform area)
        {
            // The rifle.
            var g = Arms.Guns[Arms.Hawkeye];
            var card = ShopCard(area, 0, 4, "#3B4034", g.Kind, g.Name, out float w);
            Shelf(card, w, "gun" + Arms.Hawkeye, p => Arms.Make(p, Arms.Hawkeye));
            Stat(card, w, 0, "Damage", 1);
            Stat(card, w, 1, "Range", 1);
            Stat(card, w, 2, "Accuracy", g.Accuracy);
            bool own = Save.guns.Contains(Arms.Hawkeye);
            if (own) CardButton(card, w, "Yours · " + Save.ammo[3] + " rounds", false, null);
            else if (!Save.permit) CardButton(card, w, "Needs a permit", false, null);
            else
            {
                CardButton(card, w, "Pay dirty · $" + Mathf.CeilToInt(g.Price * DirtyPremium).ToString("N0"), CanPayDirty(g.Price), () => BuyGun(Arms.Hawkeye, false, true), 72);
                CardButton(card, w, "Buy · $" + g.Price.ToString("N0"), CanBuy(Save, g.Price), () => BuyGun(Arms.Hawkeye, false));
            }
            // The scopes.
            for (int s = 2; s <= 3; s++)
            {
                int k = s;
                var sc = Arms.Scopes[s];
                var c = ShopCard(area, s - 1, 4, s == 3 ? "#1E2A50" : "#355C7D", "Scope", sc.Name, out float cw);
                Shelf(c, cw, "scope" + k, p => Arms.ScopeModel(p, k), 40, 14);
                Stat(c, cw, 0, "Zoom", sc.Zooms[sc.Zooms.Length - 1] / 25f);
                Stat(c, cw, 1, "Steadiness", 1 - sc.Sway / 0.5f);
                Stat(c, cw, 2, "Breath hold", sc.Breath / 7f);
                bool have = (Save.scopesOwned & (1 << s)) != 0;
                if (have) CardButton(c, cw, Save.scope == s ? "On your rifle" : "Put it on", Save.scope != s, () => { Save.scope = k; Sfx("ui_click_002", 0.5f); OpenOutfitters(4); });
                else
                {
                    CardButton(c, cw, "Pay dirty · $" + Mathf.CeilToInt(sc.Price * DirtyPremium).ToString("N0"), CanPayDirty(sc.Price), () => BuyScope(k, true), 72);
                    CardButton(c, cw, "Buy · $" + sc.Price.ToString("N0"), CanBuy(Save, sc.Price), () => BuyScope(k, false));
                }
            }
            // The suppressor.
            var sup = ShopCard(area, 3, 4, "#2F3542", "Muzzle", "Suppressor", out float sw);
            Shelf(sup, sw, "suppressor", p => Arms.SuppressorModel(p), 50, 14);
            Stat(sup, sw, 0, "Quiet", 0.8f);
            var tip = Ui.Label("Tip", sup, "Rifle rounds are on the Ammo tab.", 17, Hud.Muted, false, TextAnchor.MiddleLeft);
            Ui.Place(tip.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -290), new Vector2(sw - 36, 26));
            if (Save.suppressor) CardButton(sup, sw, "On your rifle", false, null);
            else
            {
                CardButton(sup, sw, "Pay dirty · $" + Mathf.CeilToInt(Arms.SuppressorPrice * DirtyPremium).ToString("N0"), CanPayDirty(Arms.SuppressorPrice), () => { PayDirty(Arms.SuppressorPrice); Save.suppressor = true; OpenOutfitters(4); }, 72);
                CardButton(sup, sw, "Buy · $" + Arms.SuppressorPrice.ToString("N0"), CanBuy(Save, Arms.SuppressorPrice), () => { Spend(Arms.SuppressorPrice, "Suppressor"); Save.suppressor = true; Sfx("jingle_money", 0.5f); OpenOutfitters(4); });
            }
        }

        void BuyScope(int s, bool dirty)
        {
            var sc = Arms.Scopes[s];
            if (dirty) PayDirty(sc.Price); else Spend(sc.Price, sc.Name);
            Save.scopesOwned |= 1 << s;
            if (s > Save.scope) Save.scope = s;
            Sfx("jingle_money", 0.5f);
            Burst(You.Head, Shapes.Hex("#4FA3FF"));
            Toast(sc.Name + " mounted." + (HasSniper ? "" : " Now you need the rifle to put it on."));
            if (!Shooting) Save.Write();
            OpenOutfitters(4);
        }

        void ArmorCards(RectTransform area)
        {
            for (int k = 1; k <= 2; k++)
            {
                int kind = k;
                var a = Arms.Armor[k];
                var card = ShopCard(area, k - 1, 3, a.color == "#2A2D33" ? "#3A3E46" : "#8A7A5A", "Body armor", a.name, out float w);
                Shelf(card, w, "vest" + k, p => Arms.Vest(p, kind), 200, 6);
                Stat(card, w, 0, "Protection", a.max / 100f);
                var note = Ui.Label("Note", card, "Soaks up most of each hit until it's shot through.", 18, Hud.Muted, false, TextAnchor.UpperLeft);
                Ui.Place(note.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -262), new Vector2(w - 36, 60));
                bool wearing = Save.armorKind == k;
                if (wearing && Save.armor >= a.max - 0.5f) CardButton(card, w, "Wearing it", false, null);
                else if (wearing) { int cost = RefillCost(); CardButton(card, w, "Repair · $" + cost, CanBuy(Save, cost), () => { Spend(cost, "Armor repair"); Save.armor = a.max; Sfx("jingle_money", 0.5f); OpenOutfitters(1); }); }
                else CardButton(card, w, "Buy · $" + a.price.ToString("N0"), CanBuy(Save, a.price), () => { Spend(a.price, a.name); Save.armorKind = kind; Save.armor = a.max; Sfx("jingle_money", 0.5f); Burst(You.Head, Shapes.Hex("#4FA3FF")); Toast(a.name + " on. Your armor shows next to your health when it matters."); OpenOutfitters(1); });
            }
            var status = ShopCard(area, 2, 3, "#2F3542", "What you're wearing", Save.armorKind == 0 ? "No armor" : Arms.Armor[Save.armorKind].name, out float sw);
            Shelf(status, sw, Save.armorKind == 0 ? "t-shirt" : "shield");
            Blurb(status, sw, Save.armorKind == 0 ? "Nothing between you and a bad night." : "Armor " + Mathf.RoundToInt(Save.armor) + " of " + Arms.Armor[Save.armorKind].max + ".\nHealth " + Mathf.RoundToInt(Save.hp) + " of 100.", -300);
            if (Save.armorKind > 0) Stat(status, sw, 0, "Armor left", Save.armor / Arms.Armor[Save.armorKind].max);
            Stat(status, sw, 1, "Health", Save.hp / 100f);
        }

        int RefillCost() => Save.armorKind == 0 ? 0 : Mathf.Max(20, Mathf.RoundToInt((1 - Save.armor / Arms.Armor[Save.armorKind].max) * Arms.Armor[Save.armorKind].price * 0.4f));

        void AmmoCards(RectTransform area, int[] kinds, float markup, bool vic)
        {
            for (int i = 0; i < kinds.Length; i++)
            {
                int k = kinds[i];
                var a = Arms.Ammo[k];
                int price = Mathf.RoundToInt(a.price * markup);
                var card = ShopCard(area, i, kinds.Length, a.color, "Ammo", a.name, out float w);
                var uses = new List<string>();
                foreach (var g in Arms.Guns) if (g.Ammo == k && !g.Street) uses.Add(g.Name);
                Shelf(card, w, "ammo" + k, p => Arms.AmmoModel(p, k), 24, 16);
                Blurb(card, w, "Box of " + a.box + ".\nFits " + (k == 3 ? "rifles and snipers" : string.Join(", ", uses) + (k <= 1 ? " and street guns" : "")) + ".", -340);
                var have = Ui.Label("Have", card, Save.ammo[k] + " rounds", 30, Color.white, true, TextAnchor.MiddleLeft);
                Ui.Place(have.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -230), new Vector2(w - 36, 44));
                bool fits = Save.guns.Exists(g => Arms.Guns[g].Ammo == k);
                var tip = Ui.Label("Tip", card, fits ? "Fits a gun you own." : "No gun of yours takes these.", 17, fits ? Hud.Mint : Hud.Muted, false, TextAnchor.MiddleLeft);
                Ui.Place(tip.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -274), new Vector2(w - 36, 26));
                int kk = k;
                bool can1 = vic ? Save.money + Save.dirty >= price : CanBuy(Save, price);
                bool can5 = vic ? Save.money + Save.dirty >= price * 5 : CanBuy(Save, price * 5);
                CardButton(card, w, "5 boxes · $" + (price * 5), can5, () => BuyAmmo(kk, 5, price, vic), 72);
                CardButton(card, w, "1 box · $" + price, can1, () => BuyAmmo(kk, 1, price, vic));
            }
        }

        void BuyAmmo(int k, int boxes, int price, bool vic)
        {
            if (vic) PayMixed(price * boxes); else Spend(price * boxes, "Ammo");
            Save.ammo[k] += Arms.Ammo[k].box * boxes;
            mag = -1;
            PlayClip(Arms.Sound("reload"), 0.5f);
            Refresh(vic);
        }

        void GearCards(RectTransform area)
        {
            var kit = ShopCard(area, 0, 3, "#3FA8A0", "Gear", "Med kit", out float w);
            Shelf(kit, w, "hospital");
            Blurb(kit, w, "Heals 60 health in a fight. Tap the plus button next to Fire.", -300);
            var have = Ui.Label("Have", kit, Save.medkits + " in your bag", 28, Color.white, true, TextAnchor.MiddleLeft);
            Ui.Place(have.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -230), new Vector2(w - 36, 44));
            CardButton(kit, w, "Buy · $" + Arms.MedkitPrice, CanBuy(Save, Arms.MedkitPrice) && Save.medkits < 9, () => { Spend(Arms.MedkitPrice, "Med kit"); Save.medkits++; OpenOutfitters(3); });

            var permit = ShopCard(area, 1, 3, "#5E4B8B", "Paperwork", "Carry permit", out float pw);
            Shelf(permit, pw, "clipboard");
            Blurb(permit, pw, Save.permit ? "On file. You can buy any gun on the wall." : "Needed to buy guns here. Takes 15 minutes at the counter. A long record gets you turned down.", -210);
            CardButton(permit, pw, Save.permit ? "Approved" : "Apply · $" + Arms.PermitPrice, !Save.permit && CanBuy(Save, Arms.PermitPrice), () => { Hud.CloseModal(); var c = Outfitters.St["counter"]; You.Enqueue(c, c.Acts[1]); });

            var range = ShopCard(area, 2, 3, "#E2463A", "Out back", "The range", out float rw);
            Shelf(range, rw, "bullseye");
            Blurb(range, rw, "Paper targets pop up for 40 seconds. Every hit trains your Aim skill, and Aim makes every gun hit more often.", -350);
            var best = Ui.Label("Best", range, "Your best: " + Save.rangeBest + " points", 24, Hud.Gold, true, TextAnchor.MiddleLeft);
            Ui.Place(best.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -230), new Vector2(rw - 36, 40));
            Stat(range, rw, 2, "Aim skill  ·  level " + AimLevel, AimLevel / 10f);
            CardButton(range, rw, "Shoot a round · $" + Arms.RangePrice, CanBuy(Save, Arms.RangePrice) && !rangeOn, () => { Hud.CloseModal(); var r = Outfitters.St["range"]; You.Enqueue(r, r.Acts[0]); });
        }

        // ---------- Vic's street guns ----------

        void OpenVicArms()
        {
            Hud.OpenModal("Vic's back room", new Vector2(1320, 720), out var body);
            var head = Ui.Label("Head", body, "\"No permit, no paperwork, no refunds.\"   ·   Cash $" + Save.money.ToString("N0") + "   ·   Dirty $" + Save.dirty.ToString("N0") + "   ·   Heat " + Mathf.RoundToInt(Save.heat) + "/100", 22, Hud.Gold, true, TextAnchor.MiddleLeft);
            Ui.Place(head.rectTransform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(1240, 54));
            var area = Ui.Rect("Area", body);
            Ui.Stretch(area, 0, 0, 72, 0);
            var left = Ui.Rect("Guns", area);
            Ui.Place(left, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(612, 560));
            GunCards(left, new[] { 5, 6, Arms.Ghost }, true);
            var right = Ui.Rect("Ammo", area);
            Ui.Place(right, new Vector2(1, 1), new Vector2(1, 1), Vector2.zero, new Vector2(612, 560));
            AmmoCards(right, new[] { 0, 1, 3 }, 1.3f, true);
        }

        // ---------- The range ----------

        void StartRange()
        {
            if (ShopIn == null) return;
            rangeGun = Save.gun >= 0 ? Save.gun : 0;
            rangeOn = true;
            rangeLeft = 40; popClock = 0.6f;
            rangeScore = rangeHits = rangeShots = 0;
            for (int i = 0; i < targetUp.Length; i++) { targetUp[i] = 0; targetLeft[i] = 0; }
            mag = -1; reloadUntil = 0;
            gunOut = true;
            You.ResetAll();
            You.Place(ShopIn.RangeSpot, 0);
            Rig.Mode = CameraRig.View.Overview;
            Rig.FollowTarget = null;
            Rig.Focus = ShopIn.RangeSpot + new Vector3(0, 1.1f, 3.4f); Rig.Yaw = 0; Rig.Pitch = 22; Rig.Distance = 7.6f;
            Rig.Snap();
            SetSpeed(1);
            Toast(Save.gun < 0 ? "Dusty lends you a Ranger 9. Hold Fire, targets pop up for 40 seconds!" : "Hold Fire. Targets pop up for 40 seconds!");
        }

        void RangeTick(float dt)
        {
            if (!rangeOn || ShopIn == null) return;
            var t = ShopIn.Targets;
            rangeLeft -= dt;
            popClock -= dt;
            int up = 0;
            for (int i = 0; i < t.Count; i++) if (targetLeft[i] > 0) up++;
            if (popClock <= 0 && rangeLeft > 1.5f && up < 3)
            {
                popClock = UnityEngine.Random.Range(0.45f, 1.1f);
                for (int tries = 0; tries < 8; tries++)
                {
                    int k = UnityEngine.Random.Range(0, t.Count);
                    if (targetLeft[k] > 0 || targetUp[k] > 0.05f) continue;
                    targetLeft[k] = UnityEngine.Random.Range(1.7f, 2.8f);
                    Sfx("impactWood_light_000", 0.35f);
                    break;
                }
            }
            for (int i = 0; i < t.Count; i++)
            {
                if (targetLeft[i] > 0) targetLeft[i] -= dt;
                targetUp[i] = Mathf.MoveTowards(targetUp[i], targetLeft[i] > 0 ? 1 : 0, dt * 6);
                t[i].localRotation = Quaternion.Euler(Mathf.Lerp(-88, 0, targetUp[i]), 0, 0);
            }
            rangeText.text = "RANGE   ·   " + Mathf.CeilToInt(Mathf.Max(0, rangeLeft)) + "s   ·   " + rangeScore + " points";
            if (rangeLeft <= 0) EndRange(true);
        }

        void HitTarget(int i, Vector3 at)
        {
            Spark(at, true);
            Sfx("impactPlate_light_000", 0.6f);
            bool far = ShopIn.Targets[i].position.z - ShopIn.O.z > 9.5f;
            rangeScore += far ? 15 : 10;
            rangeHits++;
            targetLeft[i] = 0;
            TrainAim(far ? 9 : 7);
        }

        void EndRange(bool show)
        {
            rangeOn = false;
            gunOut = false; firing = false; reloadUntil = 0; mag = -1;
            for (int i = 0; i < targetLeft.Length; i++) targetLeft[i] = 0;
            if (ShopIn != null) for (int i = 0; i < ShopIn.Targets.Count; i++) { targetUp[i] = 0; ShopIn.Targets[i].localRotation = Quaternion.Euler(-88, 0, 0); }
            if (!show) return;
            bool record = rangeScore > Save.rangeBest;
            if (record) Save.rangeBest = rangeScore;
            if (ShopIn != null) ShopCamera();
            int acc = rangeShots > 0 ? Mathf.RoundToInt(100f * rangeHits / rangeShots) : 0;
            Sfx(record ? "jingle_skill" : "ui_confirmation_002", 0.6f);
            Hud.OpenModal(record ? "New best!" : "Range results", new Vector2(860, 460), out var body);
            var text = Ui.Label("Text", body, rangeScore + " points\n\n" + rangeHits + " hits from " + rangeShots + " shots (" + acc + "% accuracy).\nYour best: " + Save.rangeBest + "   ·   Aim skill level " + AimLevel
                + "\n\nDusty: \"" + (acc >= 70 ? "Nice grouping. I'd hate to be a paper target around you." : acc >= 40 ? "Not bad. Slow down and let the lock settle." : "Plenty of room to grow. Keep coming back.") + "\"", 25, Color.white, false, TextAnchor.UpperLeft);
            Ui.Stretch(text.rectTransform, 0, 0, 0, 90);
            var again = Hud.Pill(body, "Go again · $" + Arms.RangePrice, CanBuy(Save, Arms.RangePrice) ? Hud.Mint : new Color(1, 1, 1, 0.12f), Hud.Ink, 24, () => { if (!CanBuy(Save, Arms.RangePrice)) return; Hud.CloseModal(); Spend(Arms.RangePrice, "Range"); StartRange(); });
            Ui.Place((RectTransform)again.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-240, 0), new Vector2(260, 74));
            var ok = Hud.Pill(body, "Done", new Color(1, 1, 1, 0.14f), Color.white, 24, Hud.CloseModal);
            Ui.Place((RectTransform)ok.transform, new Vector2(1, 0), new Vector2(1, 0), Vector2.zero, new Vector2(220, 74));
        }
    }
}
