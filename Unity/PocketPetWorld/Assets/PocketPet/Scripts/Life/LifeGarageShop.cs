using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Row Motors' customize screen, drawn as graphics over the garage instead of a menu: pick a
    /// group on the left, a part along the top, and swipe the big part cards at the bottom. The
    /// camera swings to that part of your car, looks (paint, wheels, kit...) preview on the car as
    /// you swipe, and the Stock card on every part lets you take it back off for some money back.
    public partial class Life
    {
        enum ShopView { Whole, Front, Side, Rear, Top, Wheel, Engine }

        class ShopSlot
        {
            public string Name, Art;
            public ShopView View;
            public Func<List<PartCarousel.Card>> Cards;
            public Func<int> Current;
            public Func<int, (string label, Color color, bool ok)> Button;
            public Action<int> Press;
            public Action<int> Preview;     // null: nothing to see on the car (engine parts)
        }

        RectTransform shopRoot;
        PartCarousel shopCards;
        RectTransform shopChips;
        Text shopStats;
        readonly List<Image> shopGroupBtns = new List<Image>();
        List<ShopSlot>[] shopGroups;
        int shopGroup, shopSlot;
        OwnedCar shopKept;                  // the look you own, so a preview can be undone
        readonly List<Renderer> bayWalls = new List<Renderer>();
        static readonly string[] ShopGroupNames = { "Paint & lights", "Wheels & brakes", "Body kit", "Performance", "Stance & cabin" };
        static readonly string[] ShopGroupArt = { "paint", "w_bbs", "k_spoiler2", "turbo", "seat" };
        static readonly string[] PerfArt = { "turbo", "supercharger", "cam", "intake", "exhaust", "internals", "ecu", "transmission", "suspension", "tires", "brakes", "lightweight" };
        static readonly string[] KitArt = { "k_front", "k_skirts", "k_fenders", "k_hood", "k_spoiler", "k_exhaust", "k_rear", "k_lights", "k_stripes", "k_roof" };
        static readonly ShopView[] KitView = { ShopView.Front, ShopView.Side, ShopView.Side, ShopView.Top, ShopView.Rear, ShopView.Rear, ShopView.Rear, ShopView.Front, ShopView.Top, ShopView.Top };
        static readonly string[] WheelArt = { "w_factory", "w_bbs", "w_te37", "w_hre", "w_vossen", "w_work", "w_enkei", "w_forgeline", "w_rays", "w_ce28", "w_torq", "w_turbine", "w_wire", "w_centerlock", "w_phonedial", "w_blade" };

        bool ShopOpen => shopRoot != null;
        static string Cash(int v) => "$" + v.ToString("N0");

        /// The customize screen for the car you're in (or parked here).
        void OpenGarage()
        {
            if (MyCar == null) return;
            if (!CarAtBay) { Toast("Drive your car into Row Motors Service first.", true); return; }
            EnsurePerf(); EnsureKit();
            if (InCar) MyCar.Stop();
            shopKept = PackCurrent();
            shopGroups = BuildShopGroups();
            shopRoot = Hud.OpenOverlay("Garage");
            shopRoot.gameObject.AddComponent<UiGone>().Gone = ShopClosed;
            Dash.Show(false);
            Sfx("ui_maximize_003", 0.45f);

            // Drag anywhere off the cards to spin around the car (and tilt up or down) to see the parts.
            var spin = Ui.Panel("Spin", shopRoot, new Color(0, 0, 0, 0), true);
            Ui.Stretch(spin.rectTransform);
            spin.raycastTarget = true;
            spin.transform.SetAsFirstSibling();
            spin.gameObject.AddComponent<ShopSpin>().Drag = d =>
            {
                if (Rig == null) return;
                Rig.Yaw += d.x * 0.25f;
                Rig.Pitch = Mathf.Clamp(Rig.Pitch - d.y * 0.15f, 2, 70);
            };
            var hint = Ui.Label("Hint", shopRoot, "Drag to spin around the car", 18, new Color(1, 1, 1, 0.7f), true);
            Ui.Place(hint.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(500, 26));
            hint.raycastTarget = false;

            // Car name and numbers, top left.
            var head = Hud.Card("Head", shopRoot, Hud.Glass);
            Ui.Place(head.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -150), new Vector2(600, 100));
            var name = Ui.Label("Car", head.transform, MyCar.Spec.Full, 30, Color.white, true, TextAnchor.UpperLeft);
            Ui.Place(name.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -14), new Vector2(580, 40));
            shopStats = Ui.Label("Stats", head.transform, "", 20, Hud.Gold, true, TextAnchor.UpperLeft);
            Ui.Place(shopStats.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -58), new Vector2(580, 30));
            Hud.RoundButton(shopRoot, "close", Hud.Glass, Color.white, 84, () => Hud.CloseModal(), out var close);
            Ui.Place(close.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-40, -36), new Vector2(84, 84));

            // The groups, down the left side, as pictures.
            shopGroupBtns.Clear();
            for (int g = 0; g < ShopGroupNames.Length; g++)
            {
                int gg = g;
                var b = Ui.Panel("Group", shopRoot, Hud.Glass, true);
                Ui.Shadow(b, 0.35f, 5);
                Ui.Place(b.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-40 - (ShopGroupNames.Length - 1 - g) * 118, -150), new Vector2(100, 100));
                b.gameObject.AddComponent<Button>().onClick.AddListener(() => { Sfx("ui_click_002", 0.5f); ShopPickGroup(gg); });
                var art = new GameObject("Icon", typeof(RectTransform)).AddComponent<Image>();
                art.transform.SetParent(b.transform, false);
                art.sprite = PartArt.Get(ShopGroupArt[g]); art.preserveAspect = true; art.raycastTarget = false;
                Ui.Place(art.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(78, 78));
                Hud.AddCaption(b.transform, ShopGroupNames[g]);
                shopGroupBtns.Add(b);
            }
            shopChips = Ui.Rect("Parts", shopRoot);
            Ui.Place(shopChips, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -292), new Vector2(1300, 96));

            shopCards = PartCarousel.Open(shopRoot, "", new List<PartCarousel.Card>(), 0, ShopFocus, i => Owned(() => CurSlot.Button(i)), ShopPress);
            HideBayWalls(true);
            ShopPickGroup(0);
        }

        ShopSlot CurSlot => shopGroups[shopGroup][Mathf.Clamp(shopSlot, 0, shopGroups[shopGroup].Count - 1)];

        void ShopPickGroup(int g)
        {
            ShopUndoPreview();
            shopGroup = g;
            for (int i = 0; i < shopGroupBtns.Count; i++)
                shopGroupBtns[i].color = i == g ? new Color(Hud.Mint.r, Hud.Mint.g, Hud.Mint.b, 0.55f) : Hud.Glass;
            // Part chips: small picture cards along the top.
            foreach (Transform c in shopChips) Destroy(c.gameObject);
            var slots = shopGroups[g];
            float w = 96, gap = 8, x0 = -(slots.Count * (w + gap) - gap) / 2 + w / 2;
            for (int i = 0; i < slots.Count; i++)
            {
                int ii = i;
                var chip = Ui.Panel("Chip", shopChips, Hud.Glass, false, 1.6f);
                Ui.Place(chip.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(x0 + i * (w + gap), 0), new Vector2(w, 96));
                chip.gameObject.AddComponent<Button>().onClick.AddListener(() => { Sfx("ui_click_002", 0.45f); ShopPickSlot(ii); });
                var art = new GameObject("Art", typeof(RectTransform)).AddComponent<Image>();
                art.transform.SetParent(chip.transform, false);
                art.sprite = PartArt.Get(slots[i].Art); art.preserveAspect = true; art.raycastTarget = false;
                Ui.Place(art.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -2), new Vector2(62, 62));
                var l = Ui.Label("Name", chip.transform, slots[i].Name, 13, Color.white, true, TextAnchor.LowerCenter);
                Ui.Place(l.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 4), new Vector2(w - 4, 30));
            }
            ShopPickSlot(0);
        }

        void ShopPickSlot(int s)
        {
            ShopUndoPreview();
            if (!InCar) MyCar.SetLights(false);
            shopSlot = s;
            int i = 0;
            foreach (Transform c in shopChips)
            {
                var img = c.GetComponent<Image>();
                if (img != null) img.color = i == s ? new Color(Hud.Mint.r, Hud.Mint.g, Hud.Mint.b, 0.55f) : Hud.Glass;
                i++;
            }
            ShopCam(CurSlot.View);
            ShopRefresh(CurSlot.Current());
        }

        void ShopRefresh(int focus)
        {
            var now = MySpec();
            shopStats.text = PowerLine(now) + "   ·   " + Sixty(now) + "   ·   top " + Mathf.RoundToInt(now.TopSpeed * 2.237f) + " mph   ·   grip " + now.Grip.ToString("0.00");
            shopCards.Show(Owned(() => CurSlot.Cards()), focus, CurSlot.Name);
        }

        void ShopFocus(int i)
        {
            if (shopGroups == null || CurSlot.Preview == null) return;
            ShopUndoPreview();
            if (i != CurSlot.Current()) { CurSlot.Preview(i); ShopApplyLook(); }
            ShopRev();
        }

        /// Swipe to a cam, exhaust, turbo, blower or intake and the car revs with it on, then settles into its idle.
        void ShopRev()
        {
            string n = CurSlot.Name;
            if (MyCar == null || Shooting || (n != "Turbo" && n != "Supercharger" && n != "Camshaft" && n != "Cold air intake" && n != "Exhaust")) return;
            MyCar.RevUp(n == "Camshaft" ? 5f : 3.2f);
        }

        /// Runs f against what you OWN, not what's being previewed on the car.
        T Owned<T>(Func<T> f)
        {
            if (shopKept == null) return f();
            var shown = PackCurrent();
            Unpack(shopKept);
            try { return f(); }
            finally { Unpack(shown); }
        }

        void ShopPress(int i)
        {
            if (shopKept != null) Unpack(shopKept);   // pay from what's really fitted, not the preview
            CurSlot.Press(i);
            shopKept = PackCurrent();
            MyCar.Spec = MySpec();
            ApplyEngineMods(MyCar);
            ShopApplyLook();
            ShopRev();
            Burst(MyCar.transform.position + Vector3.up * 1.4f, Hud.Gold);
            ShopRefresh(i);
        }

        void ShopUndoPreview()
        {
            if (shopKept == null || MyCar == null) return;
            var now = PackCurrent();
            bool same = now.paint == shopKept.paint && now.glow == shopKept.glow && now.rim == shopKept.rim && now.caliper == shopKept.caliper
                && now.tint == shopKept.tint && now.kitFinish == shopKept.kitFinish && SameInts(now.kit, shopKept.kit) && SameInts(now.parts, shopKept.parts) && now.nitrous == shopKept.nitrous && now.look.Key == shopKept.look.Key;
            if (same) return;
            Unpack(shopKept);
            ShopApplyLook();
        }
        static bool SameInts(int[] a, int[] b) { if (a == null || b == null || a.Length != b.Length) return a == b; for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false; return true; }

        /// Puts the Save look on the car without respawning it (you may be sitting in it).
        void ShopApplyLook()
        {
            var c = MyCar;
            if (c == null) return;
            if (BlenderCar.Is(c.Spec.Kit))
            {
                string paint = !string.IsNullOrEmpty(Save.carPaint) ? Save.carPaint : superOut ? SuperSpec.Paint : Car.Lineup[Mathf.Clamp(Save.car, 0, Car.Lineup.Length - 1)].Paint;
                if (!string.IsNullOrEmpty(paint)) Repaint(c.Body.gameObject, c.Spec.Kit, Shapes.Hex(paint));
            }
            ApplyMods(c);
        }

        void ShopClosed()
        {
            if (this == null || Rig == null) return;
            if (shopKept != null && MyCar != null) { ShopUndoPreview(); }
            shopKept = null; shopRoot = null; shopCards = null; shopGroups = null;
            Livery.Forget(); Livery.Forget(finishArt);
            HideBayWalls(false);
            if (MyCar != null) SaveCar();
            if (InCar)
            {
                Dash.Show(true);
                Rig.FollowTarget = null; Rig.Walker = MyCar.transform; Rig.Mode = CameraRig.View.Chase;
                Rig.Yaw = 0; Rig.LookPitch = 14; Rig.Snap();
            }
            else
            {
                Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Pitch = 46; Rig.Distance = 13;
            }
        }

        // ---------- The camera on the part ----------

        void ShopCam(ShopView v)
        {
            var t = MyCar.transform;
            Vector3 c = t.position, f = t.forward, r = t.right, up = Vector3.up;
            float cy = t.eulerAngles.y;
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null;
            // The cards fill the bottom of the screen, so aim below the part: it sits up in the clear area.
            void Set(Vector3 focus, float yaw, float pitch, float dist) { Rig.Focus = focus - up * (0.32f * dist / 5f + 0.25f); Rig.Yaw = yaw; Rig.Pitch = pitch + 6; Rig.Distance = dist * 1.12f; }
            switch (v)
            {
                case ShopView.Front: Set(c + f * 1.6f + up * 0.4f, cy + 150, 12, 5.0f); break;
                case ShopView.Side: Set(c + up * 0.4f, cy + 90, 10, 6.4f); break;
                case ShopView.Rear: Set(c - f * 1.6f + up * 0.5f, cy + 30, 14, 5.0f); break;
                case ShopView.Top: Set(c + up * 0.8f, cy + 140, 44, 6.6f); break;
                case ShopView.Wheel: Set(c + f * 1.35f - r * 0.9f + up * 0.1f, cy + 105, 6, 3.4f); break;
                case ShopView.Engine:
                    if (MidEngine(MyCar)) Set(c - f * 1.1f + up * 0.6f, cy + 35, 32, 4.4f);   // engine behind the cabin
                    else Set(c + f * 1.2f + up * 0.6f, cy + 145, 30, 4.4f);
                    break;
                default: Set(c + up * 0.5f, cy + 140, 16, 7.6f); break;
            }
        }

        /// The garage walls and roof between the camera and the car vanish while you shop.
        void HideBayWalls(bool on)
        {
            if (bayWalls.Count == 0)
            {
                var g = Town != null ? Town.transform.Find("Row Motors Service") : null;
                if (g != null)
                    foreach (var rr in g.GetComponentsInChildren<Renderer>(true))
                    {
                        string n = rr.gameObject.name;
                        if (n.Contains("wall") || n.Contains("Roof") || n.StartsWith("Door") || n == "Slat" || n == "Handle" || n == "Light" || n == "Cabinet" || n == "Tire" || n.Contains("Sign")) bayWalls.Add(rr);
                    }
            }
            foreach (var rr in bayWalls)
                if (rr != null) rr.shadowCastingMode = on ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : UnityEngine.Rendering.ShadowCastingMode.On;
        }

        // ---------- What's in each group ----------

        List<ShopSlot>[] BuildShopGroups()
        {
            var look = new List<ShopSlot>
            {
                PaintSlot(),
                new ShopSlot
                {
                    Name = "Underglow", Art = "underglow", View = ShopView.Side,
                    Current = () => { int i = Array.FindIndex(Glows, x => x.hex == Save.carGlow); return i + 1; },
                    Cards = () =>
                    {
                        var l = new List<PartCarousel.Card>();
                        int cur = Array.FindIndex(Glows, x => x.hex == Save.carGlow) + 1, cost = Shop(450);
                        l.Add(Card("None", "Stock", null, null, 0 == cur, "Free"));
                        for (int i = 0; i < Glows.Length; i++) l.Add(Card(Glows[i].name, "LED underglow", null, Shapes.Hex(Glows[i].hex), i + 1 == cur, Cash(cost)));
                        return l;
                    },
                    Button = i => Btn(i, (Array.FindIndex(Glows, x => x.hex == Save.carGlow) + 1), i == 0 ? 0 : Shop(450), "Underglow"),
                    Press = i => { if (i > 0) PayBusiness(Shop(450), "Underglow"); Save.carGlow = i == 0 ? "" : Glows[i - 1].hex; Sfx("ui_open_002", 0.5f); },
                    Preview = i => Save.carGlow = i == 0 ? "" : Glows[i - 1].hex,
                },
                new ShopSlot
                {
                    Name = "Window tint", Art = "tint", View = ShopView.Side,
                    Current = () => Mathf.Clamp(Save.carTint, 0, 3),
                    Cards = () =>
                    {
                        var l = new List<PartCarousel.Card>();
                        int[] cost = { 0, Shop(250), Shop(300), Shop(350) };
                        for (int i = 0; i < TintNames.Length; i++)
                            l.Add(Card(TintNames[i], i == 0 ? "Stock" : "Ceramic film", PartArt.Get("tint"), new Color(0.05f, 0.06f, 0.08f, 0.25f + i * 0.25f), i == Save.carTint, i == 0 ? "Free" : Cash(cost[i]), true));
                        return l;
                    },
                    Button = i => Btn(i, Save.carTint, new[] { 0, Shop(250), Shop(300), Shop(350) }[i], "Tint"),
                    Press = i => { int c = new[] { 0, Shop(250), Shop(300), Shop(350) }[i]; if (c > 0) PayBusiness(c, "Tint"); Save.carTint = i; },
                    Preview = i => Save.carTint = i,
                },
            };
            var wheels = new List<ShopSlot>
            {
                new ShopSlot
                {
                    Name = "Wheels", Art = "w_bbs", View = ShopView.Wheel,
                    Current = () => Mathf.Clamp(Save.carRim, 0, WheelSets.Length - 1),
                    Cards = () =>
                    {
                        var l = new List<PartCarousel.Card>();
                        for (int i = 0; i < WheelSets.Length; i++)
                        {
                            var parts = WheelSets[i].name.Split('·');
                            l.Add(Card(parts[0].Trim(), parts.Length > 1 ? parts[1].Trim() : "Stock", PartArt.Get(WheelArt[i]), null, i == Save.carRim, i == 0 ? "Free" : Cash(Shop(WheelSets[i].cost))));
                        }
                        return l;
                    },
                    Button = i => SwapBtn(i, Save.carRim, Shop(WheelSets[i].cost), Shop(WheelSets[Mathf.Clamp(Save.carRim, 0, WheelSets.Length - 1)].cost)),
                    Press = i => { SwapPay(Shop(WheelSets[i].cost), Shop(WheelSets[Mathf.Clamp(Save.carRim, 0, WheelSets.Length - 1)].cost), "Wheels"); Save.carRim = i; Sfx("impactTin_medium_001", 0.5f); },
                    Preview = i => Save.carRim = i,
                },
                new ShopSlot
                {
                    Name = "Calipers", Art = "caliper", View = ShopView.Wheel,
                    Current = () => Mathf.Clamp(Save.carCaliper, 0, CaliperColors.Length - 1),
                    Cards = () =>
                    {
                        var l = new List<PartCarousel.Card>();
                        for (int i = 0; i < CaliperColors.Length; i++)
                        {
                            var c = Card(CaliperColors[i].name, i == 0 ? "Stock" : "Powder coat", PartArt.Get("caliper"), null, i == Save.carCaliper, i == 0 ? "Free" : Cash(Shop(650)));
                            c.ArtTint = i == 0 ? new Color(0.55f, 0.56f, 0.6f) : Shapes.Hex(CaliperColors[i].hex);
                            l.Add(c);
                        }
                        return l;
                    },
                    Button = i => Btn(i, Save.carCaliper, i == 0 ? 0 : Shop(650), "Calipers"),
                    Press = i => { if (i > 0) PayBusiness(Shop(650), "Calipers"); Save.carCaliper = i; },
                    Preview = i => Save.carCaliper = i,
                },
                PerfSlot(10, ShopView.Wheel),
                PerfSlot(9, ShopView.Wheel),
            };
            var kit = new List<ShopSlot>();
            for (int k = 0; k < KitParts.Length; k++) if (k != 5 || MyCar == null || !MyCar.Spec.Electric) kit.Add(KitSlot(k));     // no exhaust on an electric
            kit.Add(new ShopSlot
            {
                Name = "Kit finish", Art = "k_spoiler2", View = ShopView.Rear,
                Current = () => Mathf.Clamp(Save.kitFinish, 0, KitFinishes.Length - 1),
                Cards = () =>
                {
                    var l = new List<PartCarousel.Card>();
                    for (int i = 0; i < KitFinishes.Length; i++)
                    {
                        string hex = KitFinishes[i].hex;
                        Color sw = string.IsNullOrEmpty(hex) ? Shapes.Hex(string.IsNullOrEmpty(Save.carPaint) ? (string.IsNullOrEmpty(MySpec().Paint) ? "#888888" : MySpec().Paint) : Save.carPaint) : Shapes.Hex(hex);
                        l.Add(Card(KitFinishes[i].name, "Kit color", null, sw, i == Save.kitFinish, Cash(Shop(300))));
                    }
                    return l;
                },
                Button = i => Btn(i, Save.kitFinish, Shop(300), "Finish"),
                Press = i => { PayBusiness(Shop(300), "Kit paint"); Save.kitFinish = i; },
                Preview = i => Save.kitFinish = i,
            });
            var perf = new List<ShopSlot>();
            // Each part opens on the view where you can see it: tips from the back, carbon from above, coilovers at the wheel.
            ShopView PerfView(int p) => p == 4 ? ShopView.Rear : p == 7 ? ShopView.Side : p == 8 ? ShopView.Wheel : p == 11 ? ShopView.Top : ShopView.Engine;
            // An electric car has no engine to bolt things to: software, driveline, suspension and weight only
            // (unless an engine has been swapped in, and then it's all there).
            bool electric = MyCar != null && MyCar.Spec.Electric;
            foreach (int p in new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 11 }) if (!electric || p > 5) perf.Add(PerfSlot(p, PerfView(p)));
            perf.Add(TuneSlot());
            if (!electric) perf.Add(NitrousSlot());
            AddPaintSlots(look); AddWheelSlots(wheels);
            return new[] { look, wheels, kit, perf, StanceSlots() };
        }

        static PartCarousel.Card Card(string title, string sub, Sprite art, Color? swatch, bool installed, string price, bool tintArt = false)
        {
            var c = new PartCarousel.Card { Title = title, Sub = sub, Art = art, Swatch = swatch, Price = installed ? "" : price, Tag = installed ? "INSTALLED" : null };
            if (tintArt && swatch.HasValue) { c.Art = null; }
            return c;
        }

        (string, Color, bool) Btn(int i, int cur, int cost, string what)
        {
            if (i == cur) return ("Installed", Hud.Mint, false);
            if (cost <= 0) return (i == 0 ? "Back to stock" : "Install  ·  free", Hud.Gold, true);
            return ("Install  ·  " + Cash(cost), Hud.Mint, CanBuy(Save, cost));
        }

        /// Trading one part for another: you pay for the new one and get half the old one back.
        (string, Color, bool) SwapBtn(int i, int cur, int cost, int oldCost)
        {
            if (i == cur) return ("Installed", Hud.Mint, false);
            int net = cost - oldCost / 2;
            if (net <= 0) return ((i == 0 ? "Back to stock" : "Swap") + "  ·  +" + Cash(-net), Hud.Gold, true);
            return ((cur == 0 ? "Install" : "Swap") + "  ·  " + Cash(net), Hud.Mint, CanBuy(Save, net));
        }

        void SwapPay(int cost, int oldCost, string what)
        {
            int net = cost - oldCost / 2;
            if (net > 0) PayBusiness(net, what);
            else if (net < 0) Earn(-net, "for your old " + what.ToLower());
        }

        ShopSlot PaintSlot() => new ShopSlot
        {
            Name = "Paint", Art = "paint", View = ShopView.Whole,
            Current = () => Array.FindIndex(Paints, x => x.hex == Save.carPaint) + 1,
            Cards = () =>
            {
                var l = new List<PartCarousel.Card>();
                int cur = Array.FindIndex(Paints, x => x.hex == Save.carPaint) + 1;
                string factory = superOut ? SuperSpec.Paint : Car.Lineup[Mathf.Clamp(Save.car, 0, Car.Lineup.Length - 1)].Paint;
                l.Add(Card("Factory", "Stock", null, Shapes.Hex(string.IsNullOrEmpty(factory) ? "#888888" : factory), cur == 0, "Free"));
                for (int i = 0; i < Paints.Length; i++) l.Add(Card(Paints[i].name, "Gloss", null, Shapes.Hex(Paints[i].hex), i + 1 == cur, Cash(Shop(600))));
                return l;
            },
            Button = i => Btn(i, Array.FindIndex(Paints, x => x.hex == Save.carPaint) + 1, i == 0 ? 0 : Shop(600), "Paint"),
            Press = i => { if (i > 0) PayBusiness(Shop(600), "Paint"); Save.carPaint = i == 0 ? "" : Paints[i - 1].hex; Sfx("jingle_money", 0.4f); },
            Preview = i => Save.carPaint = i == 0 ? "" : Paints[i - 1].hex,
        };

        ShopSlot KitSlot(int k)
        {
            var p = KitParts[k];
            return new ShopSlot
            {
                Name = p.name, Art = KitArt[k] + Mathf.Min(1, p.styles.Length - 1), View = KitView[k],
                Current = () => Save.kit[k],
                Cards = () =>
                {
                    var l = new List<PartCarousel.Card>();
                    for (int s = 0; s < p.styles.Length; s++)
                    {
                        string full = KitStyleName(k, s);
                        var bits = full.Split('·');
                        l.Add(Card(bits[bits.Length - 1].Trim(), bits.Length > 1 ? bits[0].Trim() : "Stock", PartArt.Get(KitArt[k] + s), null, s == Save.kit[k], s == 0 ? "Free" : Cash(Shop(p.cost[s]))));
                    }
                    return l;
                },
                Button = i => SwapBtn(i, Save.kit[k], Shop(p.cost[i]), Shop(p.cost[Save.kit[k]])),
                Press = i => { SwapPay(Shop(p.cost[i]), Shop(p.cost[Save.kit[k]]), p.name); Save.kit[k] = i; Sfx("shop_wrench", 0.5f); },
                Preview = i => Save.kit[k] = i,
            };
        }

        /// One performance part, Stock through Race. Going up you pay for each stage; going back
        /// down you get half of what those stages cost.
        ShopSlot PerfSlot(int p, ShopView view)
        {
            var part = PerfParts[p];
            int StepCost(int from, int to) { int c = 0; for (int s = Mathf.Min(from, to); s < Mathf.Max(from, to); s++) c += Shop(part.cost[s]); return c; }
            return new ShopSlot
            {
                Name = p == 6 ? "ECU tune" : part.name, Art = PerfArt[p], View = view,
                Current = () => PerfLevel(p),
                Preview = i => { EnsurePerf(); Save.carParts[p] = i; },   // swipe to see the turbos, blower, tips or bottles on the car
                Cards = () =>
                {
                    var l = new List<PartCarousel.Card>();
                    int cur = PerfLevel(p);
                    var now = MySpec();
                    for (int s = 0; s <= 3; s++)
                    {
                        int keep = Save.carParts[p]; Save.carParts[p] = s; var m = MySpec(); Save.carParts[p] = keep;
                        int dhp = Horsepower(m) - Horsepower(now);
                        string gain = AddsHp(p) ? (dhp >= 0 ? "+" : "") + dhp + " hp" : p == 7 || p == 11 ? "0-60 " + Sixty(m) : part.grip > 0 ? Mathf.RoundToInt(m.Grip * 100) / 100f + " grip" : Mathf.RoundToInt((m.BrakePower - 1) * 100) + "% braking";
                        string art = p == 0 && s >= 2 ? "twin" : PerfArt[p];
                        var c = Card(s == 0 ? "Stock" : PerfProduct(p, s), s == 0 ? "Factory part" : PerfStage[s] + "  ·  " + (s == cur ? "" : gain), PartArt.Get(art), null, s == cur,
                            s > cur ? Cash(StepCost(cur, s)) : s < cur ? "+" + Cash(StepCost(s, cur) / 2) + " back" : "");
                        c.Pips = s;
                        if (s == 0) c.ArtTint = new Color(0.6f, 0.62f, 0.68f, 0.8f);
                        l.Add(c);
                    }
                    return l;
                },
                Button = i =>
                {
                    int cur = PerfLevel(p);
                    if (i == cur) return ("Installed", Hud.Mint, false);
                    if (i < cur) return ((i == 0 ? "Back to stock" : "Downgrade") + "  ·  +" + Cash(StepCost(i, cur) / 2), Hud.Gold, true);
                    int c = StepCost(cur, i);
                    return ((cur == 0 ? "Install" : "Upgrade") + "  ·  " + Cash(c), Hud.Mint, CanBuy(Save, c));
                },
                Press = i =>
                {
                    int cur = PerfLevel(p);
                    var before = MySpec();
                    if (i > cur) PayBusiness(StepCost(cur, i), part.name);
                    else Earn(StepCost(i, cur) / 2, "for the " + PerfProduct(p, cur));
                    Save.carParts[p] = i;
                    var after = MySpec();
                    Sfx("shop_wrench", 0.55f);
                    Toast((i == 0 ? "Back to stock " + part.name.ToLower() : PerfProduct(p, i) + " installed") + ". " + Horsepower(before) + " → " + Horsepower(after) + " hp, " + Sixty(after) + ".");
                },
            };
        }

        ShopSlot TuneSlot()
        {
            int StepCost(int from, int to) { int c = 0; for (int s = Mathf.Min(from, to); s < Mathf.Max(from, to); s++) c += Shop(StageCost[s]); return c; }
            return new ShopSlot
            {
                Name = "Engine tune", Art = "engine", View = ShopView.Engine,
                Current = () => Mathf.Clamp(Save.carStage, 0, 3),
                Cards = () =>
                {
                    var l = new List<PartCarousel.Card>();
                    int cur = Mathf.Clamp(Save.carStage, 0, 3);
                    for (int s = 0; s <= 3; s++)
                    {
                        var c = Card(s == 0 ? "Stock" : StageName[s - 1], s == 0 ? "Factory map" : "Dyno tuned", PartArt.Get("engine"), null, s == cur,
                            s > cur ? Cash(StepCost(cur, s)) : s < cur ? "+" + Cash(StepCost(s, cur) / 2) + " back" : "");
                        c.Pips = s;
                        l.Add(c);
                    }
                    return l;
                },
                Button = i =>
                {
                    int cur = Mathf.Clamp(Save.carStage, 0, 3);
                    if (i == cur) return ("Installed", Hud.Mint, false);
                    if (i < cur) return ((i == 0 ? "Back to stock" : "Downgrade") + "  ·  +" + Cash(StepCost(i, cur) / 2), Hud.Gold, true);
                    return ("Tune  ·  " + Cash(StepCost(cur, i)), Hud.Mint, CanBuy(Save, StepCost(cur, i)));
                },
                Press = i =>
                {
                    int cur = Mathf.Clamp(Save.carStage, 0, 3);
                    if (i > cur) PayBusiness(StepCost(cur, i), "Engine");
                    else Earn(StepCost(i, cur) / 2, "for the old tune");
                    Save.carStage = i;
                    Sfx("shop_wrench", 0.55f);
                },
            };
        }

        ShopSlot NitrousSlot()
        {
            int[] costs = { 4500, 7500 };
            int StepCost(int from, int to) { int c = 0; for (int s = Mathf.Min(from, to); s < Mathf.Max(from, to); s++) c += Shop(costs[s]); return c; }
            string[] names = { "No nitrous", "Single bottle", "Dual bottles" };
            string[] subs = { "Stock", "NOS · 4 s boost", "NOS · 7 s boost" };
            return new ShopSlot
            {
                Name = "Nitrous", Art = "nitrous", View = ShopView.Rear,
                Current = () => Mathf.Clamp(Save.nitrous, 0, 2),
                Preview = i => Save.nitrous = i,
                Cards = () =>
                {
                    var l = new List<PartCarousel.Card>();
                    int cur = Mathf.Clamp(Save.nitrous, 0, 2);
                    for (int s = 0; s <= 2; s++)
                    {
                        var c = Card(names[s], subs[s], PartArt.Get("nitrous"), null, s == cur, s > cur ? Cash(StepCost(cur, s)) : s < cur ? "+" + Cash(StepCost(s, cur) / 2) + " back" : "");
                        c.Pips = s; c.MaxPips = 2;
                        if (s == 0) c.ArtTint = new Color(0.6f, 0.62f, 0.68f, 0.6f);
                        l.Add(c);
                    }
                    return l;
                },
                Button = i =>
                {
                    int cur = Mathf.Clamp(Save.nitrous, 0, 2);
                    if (i == cur) return ("Installed", Hud.Mint, false);
                    if (i < cur) return ((i == 0 ? "Remove" : "Downgrade") + "  ·  +" + Cash(StepCost(i, cur) / 2), Hud.Gold, true);
                    return ("Install  ·  " + Cash(StepCost(cur, i)), Hud.Mint, CanBuy(Save, StepCost(cur, i)));
                },
                Press = i =>
                {
                    int cur = Mathf.Clamp(Save.nitrous, 0, 2);
                    if (i > cur) PayBusiness(StepCost(cur, i), "Nitrous");
                    else Earn(StepCost(i, cur) / 2, "for the nitrous");
                    Save.nitrous = i;
                    MyCar.NitroLeft = i == 2 ? 7f : i == 1 ? 4f : 0;
                    Sfx("shop_wrench", 0.55f);
                },
            };
        }
    }

    /// Turns drags on the empty part of the shop screen into camera spins.
    public class ShopSpin : MonoBehaviour, UnityEngine.EventSystems.IDragHandler
    {
        public System.Action<Vector2> Drag;
        public void OnDrag(UnityEngine.EventSystems.PointerEventData e) => Drag?.Invoke(e.delta);
    }
}
