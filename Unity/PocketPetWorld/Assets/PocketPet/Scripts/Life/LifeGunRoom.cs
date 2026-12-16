using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// The secret room behind the living room bookcase ($20k from Oakline Builders, only for
    /// the after-dark side hustle). Pull the red book and the bookcase slides aside. Inside:
    /// the gun wall (pick what you carry), the armor rack (free refit once a day, medkit),
    /// the ammo bench (cheap reloads), the floor safe (raids, knocks and arrests never find
    /// what's in it), the police scanner (lower bust risk and early warnings), the door
    /// camera, a scout drone (fly it over the Flats to lower tonight's risk there) and a
    /// disguise wardrobe (lose the wanted level and cool your heat, once a day).
    public partial class Life
    {
        public const int SecretRoomPrice = 20000;
        Workplace SecretRoom;
        Camera doorCam;
        RenderTexture doorTex;
        bool droneBusy, scannerWarned;

        void SetUpGunRoom()
        {
            SecretRoom = Workplace.Build(transform, "gunroom", new Vector3(640, 0, 30));
            var r = SecretRoom;
            r.Exit.Add(new Act { Name = "Go back to the house", Minutes = 0, OnDone = l => l.StartCoroutine(l.LeaveSecretRoom()) });

            r.GunWall.Add(new Act { Name = "Pick a gun", Minutes = 0, OnDone = l => l.OpenGunWall() });
            r.GunWall.Add(new Act { Name = "Clean and oil the guns", Minutes = 30, Main = Need.Fun, Gain = 14, Anim = "pickup", Line = "Keep them clean, they keep you safe.", Blocked = s => s.guns.Count == 0 ? "The wall is empty. Buy a gun first" : null, Done = "Every gun on the wall is spotless." });

            r.ArmorRack.Add(new Act
            {
                Name = "Gear up (free refit)", Minutes = 2, Anim = "pickup", Loop = false, Line = "Strapping in.",
                Blocked = s => s.armorKind == 0 ? "Buy a vest at Maple Outfitters first" : s.armor >= Arms.Armor[s.armorKind].max - 0.5f ? "Your vest is already full" : s.armorDay == s.day ? "Spare plates are used up for today" : null,
                OnDone = l => { l.Save.armor = Arms.Armor[l.Save.armorKind].max; l.Save.armorDay = l.Save.day; l.Toast("Fresh plates in. " + Arms.Armor[l.Save.armorKind].name + " is back to full."); },
            });
            r.ArmorRack.Add(new Act
            {
                Name = "Patch up at the medkit", Minutes = 5, Anim = "pickup", Loop = false, Line = "Ow. Okay.",
                Blocked = s => s.hp >= 99.5f ? "You're not hurt" : null,
                OnDone = l => { l.Save.hp = 100; l.Toast("Patched up. Health is full."); },
            });

            r.AmmoBench.Add(new Act
            {
                Name = "Reload at the bench", Minutes = 15, Anim = "pickup", Line = "Loading mags.",
                Blocked = s => s.guns.Count == 0 ? "No guns to load yet" : null,
                OnDone = l => l.BenchReload(),
            });

            r.Safe.Add(new Act { Name = "Open the safe", Minutes = 0, OnDone = l => l.OpenSafe() });
            r.Scanner.Add(new Act { Name = "Listen to the scanner", Minutes = 0, OnDone = l => l.OpenScanner() });
            r.Monitors.Add(new Act { Name = "Check the door camera", Minutes = 0, OnDone = l => l.OpenDoorCam() });
            r.DronePad.Add(new Act
            {
                Name = "Fly the scout drone", Minutes = 0,
                Blocked = s => droneBusy ? "It's already up" : s.scoutNight == NightId && NightOut((int)s.minute) ? "Already scouted tonight" : null,
                OnDone = l => l.StartCoroutine(l.FlyDrone()),
            });
            r.Wardrobe.Add(new Act
            {
                Name = "Put on a disguise", Minutes = 5, Anim = "pickup", Loop = false, Line = "New face, new me.",
                Blocked = s => s.disguiseDay == s.day ? "You already changed today" : s.wanted == 0 && s.heat < 5 ? "Nobody's looking for you right now" : null,
                OnDone = l => l.Disguise(),
            });
            if (Save.gunRoom) ApplyGunRoom();
        }

        void ApplyGunRoom()
        {
            var b = Home.Bookcase;
            if (b == null || b.Get("Pull the red book") != null) return;
            b.Add(new Act { Name = "Pull the red book", Minutes = 1, Line = "Let's see...", OnDone = l => l.StartCoroutine(l.EnterSecretRoom()) });
            b.Refresh();
        }

        void RefreshGunWall()
        {
            for (int g = 0; g < SecretRoom.GunShown.Count; g++)
            {
                bool own = Save.guns.Contains(g);
                SecretRoom.GunShown[g].SetActive(own);
                SecretRoom.GunEmpty[g].SetActive(!own);
            }
        }

        // ---------- In and out ----------

        IEnumerator EnterSecretRoom()
        {
            if (!Save.gunRoom) yield break;
            // The bookcase slides aside.
            var bc = Home.BookcaseModel;
            Vector3 home = bc != null ? bc.position : Vector3.zero;
            if (bc != null)
            {
                Sfx("ui_open_002", 0.5f);
                for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 0.8f)
                {
                    bc.position = home + Vector3.forward * Mathf.SmoothStep(0, 1.05f, t);
                    yield return null;
                }
            }
            yield return Curtain(1, 0.3f);
            if (bc != null) bc.position = home;
            ShopIn = SecretRoom;
            You.ResetAll();
            You.Grid = SecretRoom.Grid;
            You.Place(SecretRoom.Entry, 90);
            MochiAway = true;
            RefreshGunWall();
            ShopCamera();
            Rig.Pitch = 44; Rig.Distance = 15; Rig.Snap();
            yield return Curtain(0, 0.3f);
            if (Save.First("secretroom")) Toast("Your secret room. Guns on the back wall, armor right, the safe and the drone pad up front, scanner and cameras on the desk.");
        }

        IEnumerator LeaveSecretRoom()
        {
            yield return Curtain(1, 0.3f);
            var at = Home.Bookcase != null ? Home.Bookcase.Stand : new Vector3(1.2f, 0, 3.4f);
            ShopIn = null;
            You.ResetAll();
            You.Grid = null;
            You.Place(at, 90);
            Rig.Mode = CameraRig.View.Overview;
            Rig.Bounds = Town.CamBounds;
            Rig.Focus = at; Rig.Yaw = 0; Rig.Pitch = 42; Rig.Distance = 16;
            Rig.FollowTarget = You.transform;
            Rig.Snap();
            yield return Curtain(0, 0.3f);
        }

        // ---------- Buying ----------

        void OpenSecretRoomShop()
        {
            Hud.OpenModal("Secret room", new Vector2(1300, 690), out var body);
            var sum = Ui.Label("Sum", body, "Oakline Builders  ·  no questions asked", 22, Hud.Gold, true, TextAnchor.UpperLeft);
            Ui.Place(sum.rectTransform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(800, 30));
            var back = Hud.Pill(body, "‹  Back", new Color(1, 1, 1, 0.14f), Color.white, 20, () => { Hud.CloseModal(); OpenUpgrades(); });
            Ui.Place((RectTransform)back.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(0, 6), new Vector2(160, 46));
            var buttons = new List<(string, bool, Action)>();
            if (Save.gunRoom) buttons.Add(("Go to the room", true, () => { Hud.CloseModal(); StartCoroutine(EnterSecretRoom()); }));
            else buttons.Add((CanBuy(Save, SecretRoomPrice) ? "Build it · $" + SecretRoomPrice.ToString("N0") : "Needs $" + SecretRoomPrice.ToString("N0"), CanBuy(Save, SecretRoomPrice), () => { Hud.CloseModal(); BuySecretRoom(); }));
            RoomCard(body, 0, 1, Save.gunRoom ? "Secret room ✓" : "Secret room", "stash", "#8B2E2E",
                "A hidden room behind the living room bookcase. Gun wall, armor rack with a medkit, ammo bench, a floor safe the police never find, a police scanner, a door camera, a scout drone and a disguise wardrobe. Pull the red book to get in.", buttons);
        }

        void BuySecretRoom()
        {
            if (!CanBuy(Save, SecretRoomPrice)) { Toast("Not enough money.", true); return; }
            Spend(SecretRoomPrice, "Oakline Builders");
            Save.gunRoom = true;
            ApplyGunRoom();
            Sfx("jingle_skill", 0.7f);
            Toast("The secret room is done. Tap the living room bookcase and pull the red book.");
        }

        // ---------- The gear ----------

        void OpenGunWall()
        {
            Hud.OpenModal("Gun wall", new Vector2(1100, 640), out var body);
            if (Save.guns.Count == 0)
            {
                var t = Ui.Label("Text", body, "The wall is empty. Guns you buy at Maple Outfitters (or from Vic) hang here.", 25, Color.white, false, TextAnchor.UpperLeft);
                Ui.Stretch(t.rectTransform, 0, 0, 0, 90);
                return;
            }
            int row = 0;
            foreach (var g in Save.guns)
            {
                int gun = g;
                var a = Arms.Guns[gun];
                var card = Hud.Card("Gun", body, new Color(1, 1, 1, Save.gun == gun ? 0.16f : 0.07f));
                Ui.Place(card.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2((row % 2) * 540, -(row / 2) * 128), new Vector2(520, 116));
                var n = Ui.Label("Name", card.transform, a.Name + "  ·  " + a.Kind, 24, Color.white, true, TextAnchor.UpperLeft);
                Ui.Stretch(n.rectTransform, 18, 150, 12, 60);
                var s = Ui.Label("Stats", card.transform, "Damage " + a.Damage + "  ·  Mag " + a.Mag + "  ·  " + Save.ammo[a.Ammo] + " " + Arms.Ammo[a.Ammo].name.ToLower(), 19, Hud.Muted, false, TextAnchor.UpperLeft);
                Ui.Stretch(s.rectTransform, 18, 150, 56, 12);
                var pick = Hud.Pill(card.transform, Save.gun == gun ? "Carrying" : "Carry", Save.gun == gun ? new Color(1, 1, 1, 0.14f) : Hud.Mint, Save.gun == gun ? Color.white : Hud.Ink, 21, () =>
                {
                    Save.gun = gun;
                    Hud.CloseModal();
                    Toast("You're carrying the " + a.Name + ".");
                });
                Ui.Place((RectTransform)pick.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(130, 56));
                row++;
            }
        }

        void BenchReload()
        {
            var kinds = new HashSet<int>();
            foreach (var g in Save.guns) kinds.Add(Arms.Guns[g].Ammo);
            int cost = 0;
            foreach (var k in kinds) cost += Mathf.RoundToInt(Arms.Ammo[k].price * 0.6f);
            if (!CanBuy(Save, cost)) { Toast("Reloading costs $" + cost + ". Not enough money.", true); return; }
            Spend(cost, "Ammo bench");
            foreach (var k in kinds) Save.ammo[k] += Arms.Ammo[k].box;
            Toast("Loaded a box for every gun you own. $" + cost + " (40% off store price).");
        }

        void OpenSafe()
        {
            Hud.OpenModal("Floor safe", new Vector2(1000, 600), out var body);
            int pocket = Stock(), inSafe = 0;
            foreach (var s in Save.safeStock) inSafe += s;
            var lines = new System.Text.StringBuilder();
            lines.Append("Police raids, door knocks and arrests never find what's in the safe.\n\n");
            lines.Append("ON YOU:  " + pocket + " units  ·  $" + Save.dirty.ToString("N0") + " dirty cash\n");
            lines.Append("IN THE SAFE:  " + inSafe + " units  ·  $" + Save.safeCash.ToString("N0") + " dirty cash\n");
            for (int g = 0; g < Goods.Length; g++)
                if (Save.safeStock[g] > 0) lines.Append("    " + Goods[g].name + " " + Save.safeStock[g] + "\n");
            var t = Ui.Label("Text", body, lines.ToString(), 24, Color.white, false, TextAnchor.UpperLeft);
            Ui.Stretch(t.rectTransform, 0, 0, 0, 90);
            var put = Hud.Pill(body, "Lock it all up", Hud.Mint, Hud.Ink, 23, () =>
            {
                for (int g = 0; g < Save.safeStock.Length; g++) { Save.safeStock[g] += Save.dealStock[g]; Save.dealStock[g] = 0; }
                Save.safeCash += Save.dirty; Save.dirty = 0;
                Sfx("ui_close_002", 0.5f);
                OpenSafe();
            });
            Ui.Place((RectTransform)put.transform, new Vector2(0, 0), new Vector2(0, 0), Vector2.zero, new Vector2(300, 74));
            var take = Hud.Pill(body, "Take it all out", new Color(1, 1, 1, 0.14f), Color.white, 23, () =>
            {
                for (int g = 0; g < Save.safeStock.Length; g++) { Save.dealStock[g] += Save.safeStock[g]; Save.safeStock[g] = 0; }
                Save.dirty += Save.safeCash; Save.safeCash = 0;
                Sfx("ui_open_002", 0.5f);
                OpenSafe();
            });
            Ui.Place((RectTransform)take.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(320, 0), new Vector2(300, 74));
            var close = Hud.Pill(body, "Close", new Color(1, 1, 1, 0.14f), Color.white, 23, Hud.CloseModal);
            Ui.Place((RectTransform)close.transform, new Vector2(1, 0), new Vector2(1, 0), Vector2.zero, new Vector2(180, 74));
        }

        void OpenScanner()
        {
            Hud.OpenModal("Police scanner", new Vector2(1000, 620), out var body);
            int cops = 0;
            foreach (var f in foes) if (f.Team == 1 && f.Active) cops++;
            string chatter = Save.wanted > 0 ? "\"All units, suspect at large, " + Save.wanted + "-star.\""
                : Save.probe >= 80 ? "\"Judge signed off. Warrant's coming for that stash house.\""
                : Save.homeHeat >= 60 ? "\"Neighbors keep calling about a house on Maple Lane.\""
                : Save.heat >= 60 ? "\"Keep an eye out for a known dealer working the streets tonight.\""
                : "\"Quiet night. Units, grab a coffee.\"";
            string text = chatter + "\n\n"
                + "Heat  " + Mathf.RoundToInt(Save.heat) + "/100\n"
                + "Bust risk on a deal  " + Mathf.RoundToInt(BustRisk() * 100) + "%  (scanner cuts it by a fifth)\n"
                + "Home heat  " + Mathf.RoundToInt(Save.homeHeat) + "/100\n"
                + (Save.stash || Save.probe > 0 ? "Police case on you  " + Mathf.RoundToInt(Save.probe) + "/100\n" : "")
                + "Officers chasing you  " + cops + (Save.wanted > 0 ? "   ·   Wanted " + Save.wanted + "★" : "");
            var t = Ui.Label("Text", body, text, 24, Color.white, false, TextAnchor.UpperLeft);
            Ui.Stretch(t.rectTransform, 0, 0, 0, 90);
            var ok = Hud.Pill(body, "Got it", Hud.Mint, Hud.Ink, 24, Hud.CloseModal);
            Ui.Place((RectTransform)ok.transform, new Vector2(1, 0), new Vector2(1, 0), Vector2.zero, new Vector2(200, 74));
        }

        /// While you own the room, the scanner also tips you off before a raid.
        void ScannerTick()
        {
            if (!Save.gunRoom) return;
            if (Save.probe >= 90 && !scannerWarned)
            {
                scannerWarned = true;
                Toast("Scanner: \"Warrant's signed for that stash house.\" Lock your product in the safe!", true);
                Buzz();
            }
            if (Save.probe < 70) scannerWarned = false;
        }

        void OpenDoorCam()
        {
            if (doorCam == null)
            {
                doorTex = new RenderTexture(640, 360, 16) { name = "Door camera" };
                var go = new GameObject("Door camera");
                go.transform.SetParent(transform, false);
                doorCam = go.AddComponent<Camera>();
                doorCam.fieldOfView = 70; doorCam.nearClipPlane = 0.1f; doorCam.farClipPlane = 80;
                doorCam.targetTexture = doorTex; doorCam.depth = -6;
                go.transform.position = DoorStep + new Vector3(0.2f, 2.3f, -3.6f);
                go.transform.rotation = Quaternion.LookRotation(DoorStep + Vector3.up * 1.1f - go.transform.position);
            }
            doorCam.enabled = true;
            Hud.OpenModal("Door camera", new Vector2(1100, 680), out var body);
            var view = new GameObject("View", typeof(RectTransform)).AddComponent<RawImage>();
            view.transform.SetParent(body, false);
            view.texture = doorTex;
            view.raycastTarget = false;
            Ui.Place(view.rectTransform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(720, 405));
            var rec = Ui.Label("Rec", view.transform, "●  LIVE  FRONT DOOR", 18, Hud.Coral, true, TextAnchor.UpperLeft);
            Ui.Stretch(rec.rectTransform, 12, 12, 8, 8);
            string status = doorBuyer != null ? "Someone's at the door waiting to buy."
                : "Nobody at the door right now.";
            if (Save.homeHeat >= 50) status += "\n\nAn unmarked car has been parked across the street.";
            status += "\n\nHome heat " + Mathf.RoundToInt(Save.homeHeat) + "/100";
            var t = Ui.Label("Text", body, status, 22, Color.white, false, TextAnchor.UpperLeft);
            Ui.Place(t.rectTransform, new Vector2(1, 1), new Vector2(1, 1), Vector2.zero, new Vector2(330, 405));
            if (doorBuyer != null)
            {
                var away = Hud.Pill(body, "Send them away", new Color(1, 1, 1, 0.14f), Color.white, 22, () =>
                {
                    ClearDoorBuyer();
                    Toast("Through the speaker: \"Not tonight.\" They leave, and nobody saw a thing.");
                    Hud.CloseModal();
                });
                Ui.Place((RectTransform)away.transform, new Vector2(0, 0), new Vector2(0, 0), Vector2.zero, new Vector2(300, 74));
            }
            var close = Hud.Pill(body, "Close", Hud.Mint, Hud.Ink, 22, () => { Hud.CloseModal(); });
            Ui.Place((RectTransform)close.transform, new Vector2(1, 0), new Vector2(1, 0), Vector2.zero, new Vector2(200, 74));
        }

        void DoorCamTick()
        {
            // Only render the door while you're looking at it.
            if (doorCam != null && doorCam.enabled && !Hud.Busy) doorCam.enabled = false;
        }

        IEnumerator FlyDrone()
        {
            if (droneBusy) yield break;
            droneBusy = true;
            var d = SecretRoom.Drone;
            Vector3 target = waypoint ?? new Vector3(234, 0, -140);
            string where = waypoint != null ? waypointName : "the Flats";
            yield return Curtain(1, 0.3f);
            var start = DoorStep + new Vector3(0, 7, -2);
            d.position = start;
            Rig.Mode = CameraRig.View.Overview;
            Rig.Bounds = Town.CamBounds;
            Rig.FollowTarget = d; Rig.Focus = start; Rig.Pitch = 50; Rig.Distance = 16; Rig.Yaw = 0;
            Rig.Snap();
            yield return Curtain(0, 0.3f);
            Toast("Drone up. Heading to " + where + ".");
            var rotors = new List<Transform>();
            foreach (Transform c in d) if (c.name == "Rotor") rotors.Add(c);
            var end = target + Vector3.up * 22;
            float secs = Mathf.Clamp((end - start).magnitude / 45f, 3f, 7f);
            for (float t = 0; t < secs; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0, 1, t / secs);
                d.position = Vector3.Lerp(start, end, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 10;
                var dir = end - start; dir.y = 0;
                if (dir.sqrMagnitude > 0.01f) d.rotation = Quaternion.Slerp(d.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 4);
                foreach (var r in rotors) r.Rotate(0, 1800 * Time.deltaTime, 0, Space.Self);
                yield return null;
            }
            // Hover and look around.
            int people = 0, cops = 0;
            if (Traffic != null) foreach (var p in Traffic.People) if ((p.transform.position - target).magnitude < 45) people++;
            foreach (var g in flatsGuys) if (g.Body != null && (g.Body.transform.position - target).magnitude < 45) people++;
            foreach (var f in foes) if (f.Team == 1 && f.Active && (f.Pos - target).magnitude < 45) cops++;
            for (float t = 0; t < 2.5f; t += Time.deltaTime)
            {
                Rig.Yaw += 20 * Time.deltaTime;
                foreach (var r in rotors) r.Rotate(0, 1800 * Time.deltaTime, 0, Space.Self);
                yield return null;
            }
            Save.scoutNight = NightId;
            Toast("Drone sweep of " + where + ": " + people + " people out, " + (cops == 0 ? "no police in sight" : cops + " officers nearby") + ". Bust risk is 5% lower for the rest of the night.", cops > 0);
            yield return Curtain(1, 0.3f);
            d.position = SecretRoom.DroneHome;
            d.rotation = Quaternion.identity;
            if (ShopIn == SecretRoom) ShopCamera();
            yield return Curtain(0, 0.3f);
            droneBusy = false;
        }

        void Disguise()
        {
            Save.disguiseDay = Save.day;
            bool wanted = Save.wanted > 0;
            Save.wanted = 0;
            ClearFoes();
            Save.heat = Mathf.Max(0, Save.heat - 20);
            You.Look.Play("victory", true);
            Toast((wanted ? "New jacket, cap, glasses. The police lose track of you. " : "New look. ") + "Heat " + Mathf.RoundToInt(Save.heat) + "/100");
        }

        /// How much the room's gear cuts the bust risk.
        float GearRisk(float risk)
        {
            if (Save.gunRoom) risk *= 0.8f;
            risk *= CopRisk;
            if (Save.scoutNight == NightId) risk -= 0.05f;
            return Mathf.Clamp01(risk);
        }

        // ---------- Screenshot tour ----------

        IEnumerator SecretShots(Func<string, float, IEnumerator> snap)
        {
            Hud.CloseModal();
            if (ShopIn != null) yield break;
            if (InCar) ExitCar();
            You.ResetAll();
            Save.minute = 22 * 60;
            Save.dealOn = true; Save.gunRoom = true; ApplyGunRoom();
            Save.guns = new List<int> { 0, 2, 3, 4, 5 }; Save.gun = 2; Save.armorKind = 2; Save.armor = 60;
            Save.dealStock = new[] { 8, 4, 2, 3, 2, 1 }; Save.dirty = 2400;
            // The bookcase.
            You.Place(Home.Bookcase.Stand, 270);
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null;
            Rig.Focus = Home.Bookcase.Stand + Vector3.up; Rig.Yaw = 300; Rig.Pitch = 30; Rig.Distance = 6;
            yield return snap("172-bookcase", 1.5f);
            yield return EnterSecretRoom();
            yield return snap("173-secret-room", 2.0f);
            Rig.Focus = SecretRoom.GunWall.Stand + new Vector3(0, 1.6f, 1); Rig.Yaw = 0; Rig.Pitch = 14; Rig.Distance = 6;
            yield return snap("174-gun-wall", 1.5f);
            OpenSafe();
            yield return snap("175-safe", 1.0f);
            Hud.CloseModal();
            OpenDoorCam();
            yield return snap("176-door-cam", 1.5f);
            Hud.CloseModal();
            OpenScanner();
            yield return snap("177-scanner", 1.0f);
            Hud.CloseModal();
            yield return LeaveSecretRoom();
            Save.dealOn = false; Save.gunRoom = false; Save.guns = new List<int>(); Save.gun = -1; Save.armorKind = 0; Save.armor = 0;
            Save.dealStock = new int[6]; Save.dirty = 0;
        }
    }
}
