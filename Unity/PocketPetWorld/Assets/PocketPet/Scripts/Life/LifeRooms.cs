using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Bigger house, part 1: Oakline Builders adds rooms to your home from the Home upgrades app.
    public partial class Life
    {
        static readonly int[] LotPrice = { 3000, 5000, 8000, 12000 };
        const int RemodelPrice = 1500;

        int RoomsBuilt { get { int n = 0; foreach (var k in Save.wings) if (k >= 0) n++; return n; } }
        int NextRoomPrice => LotPrice[Mathf.Min(RoomsBuilt, LotPrice.Length - 1)];

        void SetUpRooms()
        {
            bool any = false;
            for (int i = 0; i < Save.wings.Length && i < Home.Lots.Length; i++)
                if (Save.wings[i] >= 0 && Save.wings[i] < Home.Kinds.Length) { Home.SetWing(i, Save.wings[i]); any = true; }
            if (any) Home.RebuildWalls();
            phone.Add(new Act { App = true, Name = "Home upgrades", Minutes = 2, Prop = "phone", OnDone = l => l.OpenUpgrades() });
        }

        // ---------- The Home upgrades app ----------

        public void OpenUpgrades()
        {
            Hud.OpenModal("Oakline Builders", new Vector2(1300, 690), out var body);
            int built = RoomsBuilt;
            var sum = Ui.Label("Sum", body, built == 0 ? "Add a room to your home. Each new room costs more than the last." : built + " of 4 rooms added  ·  next room $" + NextRoomPrice.ToString("N0"), 22, Hud.Gold, true, TextAnchor.UpperLeft);
            Ui.Place(sum.rectTransform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(680, 30));
            var realty = Hud.Pill(body, "Bigger house  ›", Hud.Gold, Hud.Ink, 20, () => { Hud.CloseModal(); OpenRealty(); });
            Ui.Place((RectTransform)realty.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(0, 6), new Vector2(220, 46));
            var garage = Hud.Pill(body, "Garage  ›", new Color(1, 1, 1, 0.14f), Color.white, 20, () => { Hud.CloseModal(); OpenGarageShop(); });
            Ui.Place((RectTransform)garage.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-232, 6), new Vector2(170, 46));
            if (Save.dealOn)
            {
                var secret = Hud.Pill(body, "Secret room  ›", Shapes.Hex("#8B2E2E"), Color.white, 20, () => { Hud.CloseModal(); OpenSecretRoomShop(); });
                Ui.Place((RectTransform)secret.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-414, 6), new Vector2(200, 46));
            }
            for (int i = 0; i < Home.Lots.Length; i++)
            {
                int lot = i;
                int kind = Save.wings[lot];
                var buttons = new List<(string, bool, Action)>();
                string text;
                if (kind < 0)
                {
                    text = "Empty lot " + Home.Lots[lot].Name.ToLower() + ". Room for a 5 × 5 m room with a doorway into the house.";
                    int price = NextRoomPrice;
                    buttons.Add((Save.money >= price ? "Pick a room · $" + price.ToString("N0") : "Needs $" + price.ToString("N0"), Save.money >= price, () => { Hud.CloseModal(); OpenRoomPicker(lot); }));
                    RoomCard(body, i, 4, Home.Lots[lot].Name, "home", "#8A94A6", text, buttons);
                }
                else
                {
                    var k = Home.Kinds[kind];
                    text = Home.Lots[lot].Name + ".\n" + k.Blurb;
                    buttons.Add(("Go there", true, () => { Hud.CloseModal(); ShowRoom(lot); }));
                    buttons.Add(("Remodel · $" + RemodelPrice.ToString("N0"), Save.money >= RemodelPrice, () => { Hud.CloseModal(); OpenRoomPicker(lot); }));
                    RoomCard(body, i, 4, k.Name, k.Icon, k.Color, text, buttons);
                }
            }
        }

        void OpenRoomPicker(int lot)
        {
            bool remodel = Save.wings[lot] >= 0;
            int price = remodel ? RemodelPrice : NextRoomPrice;
            Hud.OpenModal(remodel ? "Remodel the " + Home.Kinds[Save.wings[lot]].Name.ToLower() : "Pick a room", new Vector2(1300, 690), out var body);
            var sum = Ui.Label("Sum", body, Home.Lots[lot].Name + "  ·  $" + price.ToString("N0") + "  ·  Oakline Builders finish it today", 22, Hud.Gold, true, TextAnchor.UpperLeft);
            Ui.Place(sum.rectTransform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(1000, 30));
            var back = Hud.Pill(body, "‹  Back", new Color(1, 1, 1, 0.14f), Color.white, 20, () => { Hud.CloseModal(); OpenUpgrades(); });
            Ui.Place((RectTransform)back.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(0, 6), new Vector2(160, 46));
            for (int i = 0; i < Home.Kinds.Length; i++)
            {
                int kind = i;
                var k = Home.Kinds[kind];
                int where = Array.IndexOf(Save.wings, kind);
                var buttons = new List<(string, bool, Action)>();
                if (where == lot) buttons.Add(("You have this", false, () => { }));
                else if (where >= 0) buttons.Add(("Already built", false, () => { }));
                else buttons.Add(("Build · $" + price.ToString("N0"), Save.money >= price, () => { Hud.CloseModal(); BuildRoom(lot, kind, price); }));
                RoomCard(body, i, 5, k.Name, k.Icon, k.Color, k.Blurb, buttons);
            }
        }

        void BuildRoom(int lot, int kind, int price)
        {
            bool remodel = Save.wings[lot] >= 0;
            Spend(price, remodel ? "Remodel" : "New room");
            Save.wings[lot] = kind;
            Home.SetWing(lot, kind);
            Home.RebuildWalls();
            You.ResetAll();
            var at = Home.WingCenter(lot);
            Burst(at + Vector3.up * 2.4f, Hud.Gold);
            Sfx("jingle_skill", 0.6f);
            ShowRoom(lot);
            Toast(remodel ? "All done! Your new " + Home.Kinds[kind].Name.ToLower() + " is ready." : "Oakline Builders finished your new " + Home.Kinds[kind].Name.ToLower() + "! Tap things inside to use them.");
            if (!Shooting) Save.Write();
        }

        void ShowRoom(int lot)
        {
            if (InCar) return;
            Rig.Mode = CameraRig.View.Overview;
            Rig.FollowTarget = null;
            Rig.Focus = Home.WingCenter(lot);
            Rig.Distance = 13;
        }

        void RoomCard(RectTransform body, int col, int cols, string name, string icon, string color, string text, List<(string label, bool enabled, Action click)> buttons)
        {
            float gap = 14, total = 1240;
            float w = (total - gap * (cols - 1)) / cols, h = 560;
            var card = Hud.Card(name, body, new Color(1, 1, 1, 0.07f));
            Ui.Place(card.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(col * (w + gap), -44), new Vector2(w, h));
            var band = Ui.Panel("Band", card.transform, Shapes.Hex(color), false, 1.6f);
            Ui.Place(band.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(12, -12), new Vector2(w - 24, 92));
            var ic = new GameObject("Icon", typeof(RectTransform)).AddComponent<Image>();
            ic.transform.SetParent(band.transform, false);
            ic.sprite = Icons.Get(icon); ic.raycastTarget = false;
            Ui.Place(ic.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * 52);
            var title = Ui.Label("Name", card.transform, name, 28, Color.white, true, TextAnchor.UpperLeft);
            Ui.Place(title.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -116), new Vector2(w - 30, 40));
            var t = Ui.Label("Text", card.transform, text, 20, Hud.Muted, false, TextAnchor.UpperLeft);
            Ui.Place(t.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -160), new Vector2(w - 34, 230));
            for (int i = 0; i < buttons.Count; i++)
            {
                var (label, enabled, click) = buttons[i];
                bool primary = i == 0 && enabled;
                var b = Hud.Pill(card.transform, label, primary ? Hud.Mint : enabled ? new Color(1, 1, 1, 0.14f) : new Color(1, 1, 1, 0.06f), primary ? Hud.Ink : enabled ? Color.white : Hud.Muted, 20, () => { if (enabled) click(); else Sfx("ui_error_004", 0.4f); });
                Ui.Place((RectTransform)b.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 14 + (buttons.Count - 1 - i) * 70), new Vector2(w - 28, 60));
            }
        }

        // ---------- Screenshot tour ----------

        IEnumerator RoomShots(Func<string, float, IEnumerator> snap)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; }
            void Use(string id, string act)
            {
                var t = Home.Things.Find(x => x.Id == id);
                var a = t?.Get(act);
                if (a == null) return;
                You.ResetAll();
                You.Place(t.Stand, t.Face);
                You.Enqueue(t, a);
            }
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            Save.day = 2; Save.minute = 11 * 60;
            Save.money = 40000;
            Save.wings = new[] { -1, -1, -1, -1 };
            OpenUpgrades();
            yield return snap("80-upgrades", 1.2f);
            Hud.CloseModal();
            OpenRoomPicker(0);
            yield return snap("81-room-picker", 1.2f);
            Hud.CloseModal();
            BuildRoom(0, 0, LotPrice[0]);
            BuildRoom(1, 1, LotPrice[1]);
            BuildRoom(2, 2, LotPrice[2]);
            BuildRoom(3, 4, LotPrice[3]);
            Hud.CloseModal();
            Home.AllWallsDown = true;
            You.Place(new Vector3(5, 0, 2), 0);
            Cam(new Vector3(7, 0, 5), 0, 62, 26f);
            yield return snap("82-house-rooms", 3f);
            Home.AllWallsDown = false;
            Use("lot0-treadmill", "Run on the treadmill");
            Cam(Home.WingCenter(0) + new Vector3(0, 0.5f, 0), 230, 46, 9f);
            yield return snap("83-gym", 3f);
            Use("lot1-couch", "Play video games");
            Cam(Home.WingCenter(1) + new Vector3(0, 0.5f, 0), 200, 46, 9f);
            yield return snap("84-game-room", 3f);
            Use("lot2-easel", "Paint a picture");
            Cam(Home.WingCenter(2) + new Vector3(0, 0.5f, 0), 130, 46, 9f);
            yield return snap("85-studio", 3f);
            Use("lot3-desk", "Write a novel");
            Cam(Home.WingCenter(3) + new Vector3(0, 0.5f, 0), 150, 46, 9f);
            yield return snap("86-library", 3f);
            BuildRoom(3, 3, RemodelPrice);
            Hud.CloseModal();
            Use("lot3-chair", "Read a novel");
            Cam(Home.WingCenter(3) + new Vector3(0, 0.5f, 0), 150, 46, 9f);
            yield return snap("87-guest-room", 3f);
            You.ResetAll();
            // Changing your look later, from the phone or the dresser.
            Save.name = "Jamie"; Save.body = Avatar.Bodies[3].model; Save.hair = 4; Save.top = 6;
            EditCharacter();
            yield return snap("88-change-look", 2.5f);
            creator.Finish();
        }
    }
}
