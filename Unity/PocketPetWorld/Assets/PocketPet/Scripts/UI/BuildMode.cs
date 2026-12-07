using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Build mode: a catalog of furniture by room, paid for with bricks. Pick something,
    /// tap the floor where it should go, turn it, and place it. Tap furniture that's
    /// already there to move it, turn it or sell it. The Rooms tab adds rooms to the house.
    public class BuildMode : MonoBehaviour
    {
        public bool Active { get; private set; }
        public event Action<string> Toast;
        public event Action<bool> ActiveChanged;

        House house;
        Pet pet;
        CameraRig rig;
        GameHud hud;
        RectTransform panel, grid, placeBar, tabsRow;
        Text bricksText, placeTitle, cozyText;
        bool cozyHooked;
        void ShowCozy() { if (Cozy.Instance != null && cozyText != null) cozyText.text = "Cozy home  " + Cozy.Line(Cozy.Instance.Score); }
        readonly List<Image> tabs = new List<Image>();
        ScrollRect itemScroll;

        static List<string> TabNames() => new List<string>(BuildItems.Categories) { "Rooms" };

        /// Holiday pieces only show up around the holidays.
        static bool InSeason(BuildItem item)
        {
            if (!item.Seasonal) return true;
            int m = DateTime.Now.Month;
            return m == 11 || m == 12 || m == 1;
        }

        public void PickTab(string name)
        {
            category = name;
            if (name == "Yard") rig.LookAt(new Vector3(House.Yard.center.x, 0, House.Yard.center.y), 15f);
            else if (Active) rig.LookAt(house.Center + new Vector3(0.5f, 0, -1.5f), 18f);
            Refresh();
            if (itemScroll != null) itemScroll.verticalNormalizedPosition = 1;
        }
        string category = "Living";

        // The piece being placed.
        BuildItem placing;
        int placingRot;
        Vector2Int placingAnchor;
        GameObject ghost;
        readonly List<GameObject> tiles = new List<GameObject>();
        PlacedItem moving;           // set when moving a piece that was already in the house
        Vector2Int movingFrom;
        int movingRot;
        Material okMat, badMat;

        public static BuildMode Build(Transform parent, House house, Pet pet, CameraRig rig, GameHud hud)
        {
            var go = new GameObject("BuildMode");
            go.transform.SetParent(parent, false);
            var b = go.AddComponent<BuildMode>();
            b.house = house; b.pet = pet; b.rig = rig; b.hud = hud;
            b.okMat = Shapes.Glow(new Color(0.45f, 0.95f, 0.55f, 1f));
            b.badMat = Shapes.Glow(new Color(1f, 0.45f, 0.45f, 1f));
            b.Construct();
            return b;
        }

        void Construct()
        {
            var image = Ui.Panel("BuildPanel", hud.Safe, Ui.Card);
            Ui.Shadow(image, 0.2f, 8);
            panel = image.rectTransform;
            Ui.Place(panel, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(370, 236));

            var title = Ui.Label("Title", panel, "Build", 18, Ui.Ink, true, TextAnchor.MiddleLeft);
            Ui.Place(title.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, -8), new Vector2(80, 30));
            var chip = Ui.Panel("Bricks", panel, Shapes.Hex("#FFF1E0"));
            Ui.Place(chip.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(86, -9), new Vector2(110, 28));
            var brick = Ui.Panel("Icon", chip.transform, Shapes.Hex("#E46F5B"));
            Ui.Place(brick.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(8, 0), new Vector2(20, 13));
            bricksText = Ui.Label("Count", chip.transform, "0", 14, Ui.Ink, true, TextAnchor.MiddleLeft);
            Ui.Place(bricksText.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(34, 0), new Vector2(74, 26));
            var cozyChip = Ui.Panel("Cozy", panel, Shapes.Hex("#FFF6EC"));
            Ui.Place(cozyChip.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, 30), new Vector2(330, 26));
            cozyText = Ui.Label("Text", cozyChip.transform, "", 13, Ui.Ink, true);
            Ui.Place(cozyText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(330, 26));
            var done = Ui.Button("Done", panel, "Done", Ui.Accent, Color.white, 15, () => SetActive(false));
            Ui.Place((RectTransform)done.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-12, -6), new Vector2(84, 34));

            // Tabs scroll sideways; the items below scroll up and down.
            var tabView = Ui.Rect("TabView", panel);
            Ui.Place(tabView, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -44), new Vector2(350, 32));
            tabView.gameObject.AddComponent<RectMask2D>();
            tabsRow = Ui.Rect("Tabs", tabView);
            var names = TabNames();
            tabsRow.anchorMin = tabsRow.anchorMax = new Vector2(0, 0.5f);
            tabsRow.pivot = new Vector2(0, 0.5f);
            tabsRow.anchoredPosition = Vector2.zero;
            tabsRow.sizeDelta = new Vector2(names.Count * 66 + 4, 30);
            var tabScroll = tabView.gameObject.AddComponent<ScrollRect>();
            tabScroll.content = tabsRow;
            tabScroll.horizontal = true;
            tabScroll.vertical = false;
            tabScroll.movementType = ScrollRect.MovementType.Clamped;
            for (int i = 0; i < names.Count; i++)
            {
                string name = names[i];
                var tab = Ui.Button(name, tabsRow, name, Color.white, Ui.Ink, 12, () => PickTab(name));
                var tabLabel = tab.GetComponentInChildren<Text>();
                Ui.Stretch(tabLabel.rectTransform, 1, 1, 2, 2);
                tabLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
                Ui.Place((RectTransform)tab.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(2 + i * 66, 0), new Vector2(62, 28));
                tabs.Add(tab.GetComponent<Image>());
            }

            var view = Ui.Rect("ItemView", panel);
            Ui.Place(view, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 8), new Vector2(354, 150));
            view.gameObject.AddComponent<RectMask2D>();
            grid = Ui.Rect("Items", view);
            grid.anchorMin = grid.anchorMax = new Vector2(0, 1);
            grid.pivot = new Vector2(0, 1);
            grid.anchoredPosition = Vector2.zero;
            grid.sizeDelta = new Vector2(354, 150);
            itemScroll = view.gameObject.AddComponent<ScrollRect>();
            itemScroll.content = grid;
            itemScroll.horizontal = false;
            itemScroll.vertical = true;
            itemScroll.movementType = ScrollRect.MovementType.Clamped;

            // The bar shown while placing a piece.
            var bar = Ui.Panel("PlaceBar", hud.Safe, Ui.Card);
            Ui.Shadow(bar, 0.2f, 8);
            placeBar = bar.rectTransform;
            Ui.Place(placeBar, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(370, 108));
            placeTitle = Ui.Label("Title", placeBar, "", 15, Ui.Ink, true);
            Ui.Place(placeTitle.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(350, 26));
            var hint = Ui.Label("Hint", placeBar, "Tap the floor to move it", 12, Ui.InkSoft);
            Ui.Place(hint.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(350, 18));
            var cancel = Ui.Button("Cancel", placeBar, "Cancel", Color.white, Ui.Ink, 14, CancelPlacing);
            Ui.Place((RectTransform)cancel.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(12, 12), new Vector2(104, 44));
            var turn = Ui.Button("Turn", placeBar, "Turn", Color.white, Ui.Ink, 14, () => { placingRot = (placingRot + 1) % 4; UpdateGhost(); });
            Ui.Place((RectTransform)turn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(104, 44));
            var place = Ui.Button("Place", placeBar, "Place it", Ui.Accent, Color.white, 14, Confirm);
            Ui.Place((RectTransform)place.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-12, 12), new Vector2(104, 44));

            panel.gameObject.SetActive(false);
            placeBar.gameObject.SetActive(false);
            pet.BricksChanged += () => { if (Active) bricksText.text = pet.Progress.bricks.ToString(); };
        }

        public void SetActive(bool on)
        {
            if (Active == on) return;
            Active = on;
            if (!on) CancelPlacing();
            house.ShowAllCut = on;
            panel.gameObject.SetActive(on);
            placeBar.gameObject.SetActive(false);
            hud.SetPlayVisible(!on);
            hud.CloseRing();
            if (on)
            {
                rig.FollowTarget = null;
                rig.LookAt(house.Center + new Vector3(0.5f, 0, -1.5f), 18f);
                rig.Pitch = 62;
                Refresh();
            }
            else
            {
                rig.Pitch = 55;
            }
            ActiveChanged?.Invoke(on);
        }

        void Refresh()
        {
            bricksText.text = pet.Progress.bricks.ToString();
            ShowCozy();
            if (Cozy.Instance != null && !cozyHooked) { cozyHooked = true; Cozy.Instance.Changed += ShowCozy; }
            var names = TabNames();
            for (int i = 0; i < tabs.Count; i++)
            {
                bool selected = names[i] == category;
                tabs[i].color = selected ? Ui.Accent : Color.white;
                tabs[i].GetComponentInChildren<Text>().color = selected ? Color.white : Ui.Ink;
            }
            foreach (Transform child in grid) Destroy(child.gameObject);
            grid.sizeDelta = new Vector2(354, 150);

            if (category == "Rooms")
            {
                grid.sizeDelta = new Vector2(354, 244);
                int i = 0;
                foreach (var exp in house.Expansions)
                {
                    var e = exp;
                    string label = e.Owned ? e.Name + "\nBuilt" : pet.Progress.level < Unlocks.RoomLevel(e.Id) ? e.Name + "\nLevel " + Unlocks.RoomLevel(e.Id) : e.Name + "\n" + e.Cost + " bricks";
                    var button = Ui.Button(e.Name, grid, label, e.Owned ? new Color(0.93f, 0.93f, 0.96f) : Color.white, Ui.Ink, 13, () => BuyRoom(e));
                    Ui.Place((RectTransform)button.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(i * 176, 0), new Vector2(170, 66));
                    i++;
                }
                var bots = Builders.Instance;
                if (bots != null)
                {
                    string botLabel = bots.CanBuyBot
                        ? "Builder bot: " + Builders.BotNames[bots.BotCount] + "\n" + bots.NextBotCost + " bricks"
                        : "All 3 builder bots\nare hard at work";
                    var botButton = Ui.Button("Bot", grid, botLabel, bots.CanBuyBot ? Shapes.Hex("#FFF4D6") : new Color(0.93f, 0.93f, 0.96f), Ui.Ink, 13, () =>
                    {
                        if (!bots.CanBuyBot) return;
                        int cost = bots.NextBotCost;
                        if (bots.BuyBot()) Toast?.Invoke(Builders.BotNames[bots.BotCount - 1] + " joined the crew! Now " + bots.BotCount + " things can be built at once.");
                        else Toast?.Invoke("You need " + (cost - pet.Progress.bricks) + " more bricks for a new bot.");
                        Refresh();
                    });
                    Ui.Place((RectTransform)botButton.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -72), new Vector2(170, 66));
                    var crew = Ui.Label("Crew", grid, "Bots: " + bots.BotCount + "  (" + bots.Busy + " building)\nBig things take a little while to build.", 11, Ui.InkSoft, false, TextAnchor.MiddleLeft);
                    Ui.Place(crew.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(178, -72), new Vector2(176, 66));
                }
                if (Themes.Instance != null)
                {
                    var world = Ui.Button("World", grid, "World: " + Themes.Current.Name + "\nTap to change", Shapes.Hex("#EFE8FF"), Ui.Ink, 13, () => { SetActive(false); Themes.Instance.ShowPicker(false, null); });
                    Ui.Place((RectTransform)world.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -144), new Vector2(346, 66));
                }
                var note = Ui.Label("Note", grid, "New rooms open off the kitchen and the playroom.", 12, Ui.InkSoft);
                Ui.Place(note.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 4), new Vector2(340, 22));
                return;
            }

            var items = BuildItems.All.FindAll(x => x.Category == category && InSeason(x));
            // Things you can get now first, then the ones still locked.
            items.Sort((a, b) =>
            {
                bool la = BuildItems.LockReason(a, pet.Progress) != null, lb = BuildItems.LockReason(b, pet.Progress) != null;
                return la != lb ? (la ? 1 : -1) : 0;
            });
            int rows = (items.Count + 3) / 4;
            grid.sizeDelta = new Vector2(354, Mathf.Max(150, rows * 80 + 4));
            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                int col = i % 4, row = i / 4;
                string locked = BuildItems.LockReason(item, pet.Progress);
                bool afford = pet.Progress.bricks >= item.Cost;
                var button = Ui.Button(item.Name, grid, "", locked != null ? new Color(0.94f, 0.93f, 0.96f) : Color.white, Ui.Ink, 11, () =>
                {
                    if (locked != null) { Toast?.Invoke(item.Name + " unlocks " + UnlockText(item)); return; }
                    StartPlacing(item);
                });
                var rect = (RectTransform)button.transform;
                Ui.Place(rect, new Vector2(0, 1), new Vector2(0, 1), new Vector2(2 + col * 88, -2 - row * 80), new Vector2(84, 76));
                var swatch = Ui.Panel("Swatch", rect, locked != null ? new Color(0.75f, 0.73f, 0.8f) : item.Tint, true);
                Ui.Place(swatch.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -6), new Vector2(18, 18));
                if (item.Seasonal || !string.IsNullOrEmpty(item.Career))
                {
                    var star = Ui.Panel("Star", rect, item.Seasonal ? Shapes.Hex("#E46F5B") : Shapes.Hex("#FFD45C"), true);
                    Ui.Place(star.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-6, -6), new Vector2(10, 10));
                }
                var name = Ui.Label("Name", rect, item.Name, 10, locked != null ? Ui.InkSoft : Ui.Ink, true);
                Ui.Place(name.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -26), new Vector2(80, 28));
                var cost = Ui.Label("Cost", rect, locked != null ? "Locked: " + locked : item.Cost + " bricks", 10, locked != null ? Ui.Accent : afford ? Ui.InkSoft : Shapes.Hex("#E05A5A"), locked != null);
                Ui.Place(cost.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 4), new Vector2(82, 14));
            }
        }

        string UnlockText(BuildItem item)
        {
            if (item.MinLevel > 0 && pet.Progress.level < item.MinLevel) return "when " + pet.Name + " reaches level " + item.MinLevel + ".";
            var job = Careers.Get(item.Career);
            return job != null ? "after " + pet.Name + "'s first promotion as a " + job.Name.ToLowerInvariant() + "." : "later.";
        }

        void BuyRoom(House.Expansion exp)
        {
            if (exp.Owned) { Toast?.Invoke(exp.Name + " is already built."); return; }
            if (pet.Progress.level < Unlocks.RoomLevel(exp.Id)) { Toast?.Invoke("The " + exp.Name.ToLowerInvariant() + " unlocks at level " + Unlocks.RoomLevel(exp.Id) + "."); return; }
            if (!pet.Spend(exp.Cost)) { Toast?.Invoke("You need " + (exp.Cost - pet.Progress.bricks) + " more bricks."); return; }
            house.BuyExpansion(exp);
            pet.First("room", "First new room: the " + exp.Name.ToLowerInvariant());
            Toast?.Invoke("The " + exp.Name.ToLowerInvariant() + " is built!");
            rig.LookAt(new Vector3(exp.Area.center.x, 0, exp.Area.center.y), 14f);
            Refresh();
        }

        // ---------- Placing ----------

        public void StartPlacing(BuildItem item)
        {
            if (pet.Progress.bricks < item.Cost) { Toast?.Invoke("You need " + (item.Cost - pet.Progress.bricks) + " more bricks. Care for " + pet.Name + " to earn more."); return; }
            placing = item;
            placingRot = 0;
            placingAnchor = FindSpot(item, HouseGrid.ToCell(rig.Focus));
            panel.gameObject.SetActive(false);
            placeBar.gameObject.SetActive(true);
            placeTitle.text = item.Name + (moving != null ? "" : "  ·  " + item.Cost + " bricks");
            UpdateGhost();
        }

        Vector2Int FindSpot(BuildItem item, Vector2Int near)
        {
            for (int r = 0; r < 12; r++)
                for (int dx = -r; dx <= r; dx++)
                    for (int dz = -r; dz <= r; dz++)
                    {
                        if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dz)) != r) continue;
                        var c = near + new Vector2Int(dx, dz);
                        if (house.CanPlace(item, c, placingRot)) return c;
                    }
            return near;
        }

        /// A tap while in build mode: move the piece being placed, or pick up a piece in the house.
        public void Tap(RaycastHit hit)
        {
            if (placing != null)
            {
                var d = House.Dims(placing, placingRot);
                var c = HouseGrid.ToCell(hit.point - new Vector3((d.x - 1) * 0.5f, 0, (d.y - 1) * 0.5f));
                placingAnchor = c;
                UpdateGhost();
                return;
            }
            var placed = hit.collider.GetComponentInParent<PlacedItem>();
            if (placed == null) return;
            int refund = placed.Item.Cost / 2;
            hud.OpenRing(placed.transform.position + Vector3.up * 0.8f, placed.Item.Name, new List<(string, Color, Action)>
            {
                ("Move", Shapes.Hex("#7FA8FF"), () => PickUp(placed)),
                ("Turn", Shapes.Hex("#FFC93C"), () => Turn(placed)),
                ("Sell +" + refund, Shapes.Hex("#FF7FA6"), () => { house.RemoveItem(placed); pet.AddBricks(refund); Toast?.Invoke("Sold for " + refund + " bricks."); }),
            });
        }

        void PickUp(PlacedItem placed)
        {
            moving = placed;
            movingFrom = placed.Anchor;
            movingRot = placed.Rot;
            var item = placed.Item;
            house.RemoveItem(placed, false);
            placing = item;
            placingRot = movingRot;
            placingAnchor = movingFrom;
            panel.gameObject.SetActive(false);
            placeBar.gameObject.SetActive(true);
            placeTitle.text = "Moving the " + item.Name.ToLowerInvariant();
            UpdateGhost();
        }

        void Turn(PlacedItem placed)
        {
            var item = placed.Item;
            var anchor = placed.Anchor;
            int rot = placed.Rot;
            house.RemoveItem(placed, false);
            for (int step = 1; step <= 3; step++)
            {
                if (house.CanPlace(item, anchor, (rot + step) % 4))
                {
                    house.PlaceItem(item, anchor, (rot + step) % 4);
                    return;
                }
            }
            house.PlaceItem(item, anchor, rot);
            Toast?.Invoke("There's no room to turn it here.");
        }

        void UpdateGhost()
        {
            if (ghost != null) Destroy(ghost);
            foreach (var t in tiles) Destroy(t);
            tiles.Clear();
            if (placing == null) return;
            ghost = House.CreateVisual(null, placing, House.ModelPosition(placing, placingAnchor, placingRot) + Vector3.up * 0.04f, placingRot * 90);
            foreach (var r in ghost.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ghost.AddComponent<GhostBob>();
            bool ok = house.CanPlace(placing, placingAnchor, placingRot);
            foreach (var c in House.Footprint(placing, placingAnchor, placingRot))
            {
                var tile = Shapes.RoundedBox(null, HouseGrid.ToWorld(c) + Vector3.up * 0.012f, new Vector3(0.92f, 0.01f, 0.92f), ok ? okMat : badMat, "Tile", false, 0.05f);
                tiles.Add(tile);
            }
            // An arrow showing which way the front faces.
            var front = Quaternion.Euler(0, placingRot * 90, 0) * Vector3.forward;
            var center = House.FootprintCenter(placing, placingAnchor, placingRot);
            var d = House.Dims(placing, placingRot);
            float half = (placingRot % 2 == 0 ? d.y : d.x) * 0.5f;
            tiles.Add(Shapes.Ball(null, center + front * (half + 0.25f) + Vector3.up * 0.05f, 0.22f, ok ? okMat : badMat, "Front"));
        }

        void Confirm()
        {
            if (placing == null) return;
            if (!house.CanPlace(placing, placingAnchor, placingRot)) { Toast?.Invoke("It doesn't fit there. Try another spot."); return; }
            if (moving == null)
            {
                if (!pet.Spend(placing.Cost)) { Toast?.Invoke("Not enough bricks."); return; }
                pet.First("build", "First thing built");
            }
            var placedNow = house.PlaceItem(placing, placingAnchor, placingRot);
            if (moving == null) { Builders.Instance?.Begin(placedNow); pet.Report("built"); }
            if (placedNow != null) { Juice.Burst(placedNow.transform.position + Vector3.up * 0.5f, Shapes.Hex("#FFE39A"), 22); Juice.Play("build"); }
            moving = null;
            EndPlacing();
            if (Active) panel.gameObject.SetActive(true);
            Refresh();
        }

        void CancelPlacing()
        {
            if (placing != null && moving != null)
                house.PlaceItem(placing, movingFrom, movingRot);
            moving = null;
            EndPlacing();
            if (Active) { panel.gameObject.SetActive(true); Refresh(); }
        }

        void EndPlacing()
        {
            placing = null;
            if (ghost != null) Destroy(ghost);
            foreach (var t in tiles) Destroy(t);
            tiles.Clear();
            if (placeBar != null) placeBar.gameObject.SetActive(false);
        }

        class GhostBob : MonoBehaviour
        {
            Vector3 home;
            void Start() => home = transform.position;
            void Update() => transform.position = home + Vector3.up * (0.05f + Mathf.Sin(Time.time * 4) * 0.04f);
        }
    }
}
