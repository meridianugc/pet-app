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
            SecretRoom = Workplace.Build(transform, "gunroom", new Vector3(VaultX + 19, 0, 30));   // the tunnel starts at the vault's east wall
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
            r.VaultDoor.Add(new Act
            {
                Name = "Go through to the car vault", Minutes = 0,
                Blocked = s => s.garage < 2 ? "The tunnel's sealed at the far end. Build the underground vault (Upgrades) to open it" : liftBusy ? "The car elevator is moving" : null,
                OnDone = l => l.StartCoroutine(l.ThroughVaultDoor()),
            });
            r.VaultDoor.Add(new Act { Name = "Open the vault door", Minutes = 0, Blocked = s => SecretRoom.RoundDoorOpen > 0.5f ? "It's already open" : null, OnDone = l => l.StartCoroutine(l.SwingVaultDoor(1)) });
            r.VaultDoor.Add(new Act { Name = "Close the vault door", Minutes = 0, Blocked = s => SecretRoom.RoundDoorOpen < 0.5f ? "It's already shut" : null, OnDone = l => l.StartCoroutine(l.SwingVaultDoor(0)) });
            r.PlanTable.Add(new Act { Name = "Look at the city map", Minutes = 0, OnDone = l => l.OpenMap() });
            r.PlanTable.Add(new Act
            {
                Name = "Plan tonight's moves", Minutes = 30, Main = Need.Fun, Gain = 16, Trains = Skill.Business, Xp = 30, Anim = "pickup", Line = "Routes, spots, who owes what.",
                Blocked = s => s.planDay == s.day ? "Already planned today" : null,
                OnDone = l => { l.Save.planDay = l.Save.day; l.Save.heat = Mathf.Max(0, l.Save.heat - 6); l.Toast("Planned it out. Smarter routes tonight: heat " + Mathf.RoundToInt(l.Save.heat) + "/100"); },
            });
            r.Cot.Add(new Act { Name = "Lay low and sleep", Minutes = 480, Main = Need.Energy, Gain = 15, UntilFull = true, Pose = Pose.Lie, Asleep = true, Line = "Nobody knows I'm down here.", Done = "Slept like a ghost.", OnDone = l => { l.Save.homeHeat = Mathf.Max(0, l.Save.homeHeat - 10); } });
            r.Cot.Add(new Act { Name = "Nap", Minutes = 90, Main = Need.Energy, Gain = 14, Pose = Pose.Lie, Asleep = true });
            Vault.TunnelDoor.Add(new Act
            {
                Name = "Walk the tunnel to the secret room", Minutes = 0,
                Blocked = s => !s.gunRoom ? "It's sealed. Oakline Builders can build a secret room on the other side" : null,
                OnDone = l => l.StartCoroutine(l.TunnelToHideout()),
            });
            if (Save.gunRoom) ApplyGunRoom();
            VaultWithHideout();
            ApplyTunnel();
        }

        /// The hideout's tunnel needs the car vault at the far end, so owning the hideout
        /// comes with the vault (and the garage over it): no sealed shutter at the end.
        void VaultWithHideout()
        {
            if (!Save.gunRoom || Save.garage >= 2) return;
            Save.garage = 2;
            ApplyGarage();
            if (Save.First("vaultfree")) Toast("Oakline finished the car vault under your garage with the hideout. The tunnel goes straight through to it.");
        }

        /// The tunnel opens when you own both the secret room and the car vault.
        void ApplyTunnel()
        {
            if (SecretRoom != null && SecretRoom.TunnelShutter != null) SecretRoom.TunnelShutter.SetActive(Save.garage < 2);
            if (Vault != null && Vault.TunnelDoorShut != null) Vault.TunnelDoorShut.SetActive(!Save.gunRoom);
        }

        // ---------- The tunnel ----------

        /// The big round door swings on its hinge with a heavy clunk.
        IEnumerator SwingVaultDoor(float to)
        {
            float from = Mathf.Max(0, SecretRoom.RoundDoorOpen);
            if (Mathf.Approximately(from, to)) yield break;
            Sfx("ui_open_002", 0.6f);
            Buzz();
            for (float t = 0; t < 1; t += Time.deltaTime / 1.2f)
            {
                SecretRoom.SetRoundDoor(Mathf.Lerp(from, to, t));
                yield return null;
            }
            SecretRoom.SetRoundDoor(to);
            Sfx("ui_close_002", 0.5f);
        }

        IEnumerator ThroughVaultDoor()
        {
            if (SecretRoom.RoundDoorOpen < 0.5f) yield return SwingVaultDoor(1);
            yield return TunnelToVault();
        }

        bool tunnelBusy;

        /// From the hideout down the tunnel and into the vault, no cuts: the two rooms sit
        /// end to end, so the camera just follows you through.
        IEnumerator TunnelToVault()
        {
            if (tunnelBusy || Save.garage < 2) yield break;
            tunnelBusy = true;
            Sfx("ui_open_002", 0.5f);
            Rig.FollowTarget = You.transform;
            You.ResetAll();
            You.Run = true;
            You.WalkTo(SecretRoom.TunnelVaultEnd);
            float wait = 0;
            while (You.Moving && wait < 15) { wait += Time.deltaTime; yield return null; }
            You.Run = false;
            CrossIntoVault();
            tunnelBusy = false;
        }

        IEnumerator TunnelToHideout()
        {
            if (tunnelBusy || !Save.gunRoom) yield break;
            tunnelBusy = true;
            Sfx("ui_open_002", 0.5f);
            CrossIntoHideout();
            You.Run = true;
            You.WalkTo(SecretRoom.TunnelRoomEnd + new Vector3(1.4f, 0, 0.6f));
            float wait = 0;
            while (You.Moving && wait < 15) { wait += Time.deltaTime; yield return null; }
            You.Run = false;
            if (Save.First("tunnel")) Toast("The tunnel links your secret room and the car vault. Walk through any time, or drive out from the vault.");
            tunnelBusy = false;
        }

        /// If you ever end up standing in the vault or the hideout while the game thinks you're
        /// somewhere else (the bug where you got stuck by the tunnel door), fix it up so you
        /// can walk again.
        float offFloorFor;

        /// Anywhere: if you end up off every floor (out in the empty space around the rooms),
        /// put you back where you belong after a moment instead of leaving you floating.
        void LostRescue()
        {
            if (InCar || liftBusy || tunnelBusy || towerRide || Hud.Busy || Shooting) { offFloorFor = 0; return; }
            var p = You.transform.position;
            bool lost = ShopIn != null ? !ShopIn.Grid.InBounds(HouseGrid.ToCell(p))
                : !AtWork && You.Grid == Home.Grid && !Town.World.Contains(new Vector2(p.x, p.z)) && Abroad.At(p) == null;
            if (!lost) { offFloorFor = 0; return; }
            offFloorFor += Time.unscaledDeltaTime;
            if (offFloorFor < 1.2f) return;
            offFloorFor = 0;
            if (ShopIn == Vault || ShopIn == SecretRoom)
            {
                if (Vault.Grid.InBounds(HouseGrid.ToCell(p)) || SecretRoom.Grid.InBounds(HouseGrid.ToCell(p))) return;   // HideoutRescue handles it
                if (Mathf.Abs(p.x - Vault.O.x - Vault.W / 2) < Mathf.Abs(p.x - SecretRoom.O.x - 20)) CrossIntoVault(); else CrossIntoHideout();
                return;
            }
            if (ShopIn != null)
            {
                You.ResetAll();
                You.Place(ShopIn.Entry, 90);
                Rig.FollowTarget = You.transform;
                return;
            }
            You.ResetAll();
            You.Grid = null;
            You.Place(DoorStep, 180);
            Rig.Mode = CameraRig.View.Overview; Rig.Bounds = Town.CamBounds;
            Rig.Focus = DoorStep; Rig.FollowTarget = You.transform; Rig.Snap();
            Toast("You got lost in the void, so you're back home.");
        }

        void HideoutRescue()
        {
            LostRescue();
            if (InCar || tunnelBusy || liftBusy || SecretRoom == null || Vault == null || AtWork) return;
            var p = You.transform.position;
            var c = HouseGrid.ToCell(p);
            bool inV = Vault.Grid.InBounds(c), inH = SecretRoom.Grid.InBounds(c);
            if (inV && (ShopIn != Vault || You.Grid != Vault.Grid))
            {
                ShopIn = Vault; You.ResetAll(); You.Grid = Vault.Grid;
                Rig.Mode = CameraRig.View.Overview; Rig.Bounds = Vault.Bounds; Rig.FollowTarget = You.transform;
            }
            else if (inH && (ShopIn != SecretRoom || You.Grid != SecretRoom.Grid))
            {
                ShopIn = SecretRoom; You.ResetAll(); You.Grid = SecretRoom.Grid;
                Rig.Mode = CameraRig.View.Overview; Rig.Bounds = SecretRoom.Bounds; Rig.FollowTarget = You.transform;
            }
            else if (!inV && !inH && (ShopIn == Vault || ShopIn == SecretRoom))
            {
                // In the wall between the two: step to whichever side you're nearer.
                if (p.x < SecretRoom.O.x - 0.5f) CrossIntoVault(); else CrossIntoHideout();
                return;
            }
            else if (!inV && !inH) return;
            // Standing on a blocked spot: step to the nearest open one.
            if (!You.Moving && You.Current == null && !You.Grid.Walkable(c))
            {
                for (int r = 1; r <= 3; r++)
                    for (int dx = -r; dx <= r; dx++)
                        for (int dz = -r; dz <= r; dz++)
                        {
                            var n = new Vector2Int(c.x + dx, c.y + dz);
                            if (!You.Grid.Walkable(n)) continue;
                            You.Place(HouseGrid.ToWorld(n), You.transform.eulerAngles.y);
                            return;
                        }
            }
        }

        void CrossIntoVault()
        {
            ShopIn = Vault;
            You.ResetAll();
            You.Grid = Vault.Grid;
            var at = Vault.TunnelDoor.Stand + new Vector3(-0.4f, 0, 0);
            You.Place(at, 270);
            if (Mochi.Indoors) Mochi.GoInside(Vault.Grid, at + new Vector3(0.6f, 0, -0.8f));
            Rig.Mode = CameraRig.View.Overview;
            Rig.Bounds = Vault.Bounds;
            Rig.FollowTarget = You.transform;
            Sfx("ui_close_002", 0.4f);
        }

        void CrossIntoHideout()
        {
            ShopIn = SecretRoom;
            You.ResetAll();
            You.Grid = SecretRoom.Grid;
            var at = SecretRoom.TunnelVaultEnd + new Vector3(1.4f, 0, 0);
            You.Place(at, 90);
            if (Mochi.Indoors) Mochi.GoInside(SecretRoom.Grid, at + new Vector3(-0.4f, 0, -0.5f));
            MochiAway = !Mochi.Indoors;
            SecretRoom.SetRoundDoor(1);   // you came through it
            RefreshGunWall();
            RefreshSafeLook();
            Rig.Mode = CameraRig.View.Overview;
            Rig.Bounds = SecretRoom.Bounds;
            Rig.FollowTarget = You.transform;
        }

        /// Walking into either end of the tunnel with the joystick carries you through too.
        void HideoutTick()
        {
            HideoutRescue();
            if (tunnelBusy || Hud.Busy || You.Current != null || SecretRoom == null || Vault == null) return;
            var p = You.transform.position;
            if (ShopIn == SecretRoom && Save.garage >= 2 && p.x < SecretRoom.O.x + 1.6f && Mathf.Abs(p.z - SecretRoom.TunnelVaultEnd.z) < 1.4f)
                CrossIntoVault();
            else if (ShopIn == Vault && Save.gunRoom && p.x > Vault.O.x + Vault.W - 1.0f && Mathf.Abs(p.z - (Vault.O.z + Workplace.TunnelZ)) < 1.4f)
                CrossIntoHideout();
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
            You.Place(SecretRoom.Entry, 180);
            MochiAway = true;
            RefreshGunWall();
            RefreshSafeLook();
            ShopCamera();
            Rig.Focus = SecretRoom.Center; Rig.Pitch = 46; Rig.Distance = 17; Rig.Snap();
            Rig.FollowTarget = You.transform;
            yield return Curtain(0, 0.3f);
            if (Save.First("secretroom2")) Toast("Your hideout. Armory on the back wall, the floor safe and cash pallet on the right, command desk and planning table in the middle." + (Save.garage >= 2 ? " The round door on the left opens onto the tunnel to your car vault." : ""));
        }

        IEnumerator LeaveSecretRoom()
        {
            yield return Curtain(1, 0.3f);
            var at = Home.Bookcase != null ? Home.Bookcase.Stand : new Vector3(1.2f, 0, 3.4f);
            if (Mochi.Indoors) Mochi.GoOutside(at + new Vector3(-0.8f, 0, -0.6f));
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
                "A bunker under the house, down the stairs behind the living room bookcase. Armory wall, armor rack with a medkit, ammo bench, a floor safe the police never find, a command desk with the door camera and police scanner, a planning table, a cot to lay low, a scout drone and a disguise wardrobe. A tunnel runs from it to the underground car vault. Pull the red book to get in.", buttons);
        }

        void BuySecretRoom()
        {
            if (!CanBuy(Save, SecretRoomPrice)) { Toast(ShortBy(Save, SecretRoomPrice), true); return; }
            Spend(SecretRoomPrice, "Oakline Builders");
            Save.gunRoom = true;
            ApplyGunRoom();
            VaultWithHideout();
            ApplyTunnel();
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
            // The guns themselves on the pegboard: tap one to carry it.
            const float w = 246, h = 246;
            var wall = ScrollArea(body, 0, 0, (Save.guns.Count + 3) / 4 * (h + 14));
            for (int i = 0; i < Save.guns.Count; i++)
            {
                int gun = Save.guns[i];
                var a = Arms.Guns[gun];
                bool mine = Save.gun == gun;
                var peg = Hud.Card("Gun", wall, mine ? new Color(Hud.Gold.r, Hud.Gold.g, Hud.Gold.b, 0.3f) : new Color(1, 1, 1, 0.07f));
                Ui.Place(peg.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(i % 4 * (w + 14), -(i / 4) * (h + 14)), new Vector2(w, h));
                var back = Ui.Panel("Board", peg.transform, ShelfBack, false, 2f);
                back.raycastTarget = false;
                Ui.Place(back.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(10, -10), new Vector2(w - 20, 146));
                Photo.Into(back.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(w - 36, 134), "wall" + gun, ShelfBack, p => Arms.Make(p, gun), 62, 10);
                var n = Ui.Label("Name", peg.transform, a.Name, 23, Color.white, true);
                Hud.Fit(n, 14);
                Ui.Place(n.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 48), new Vector2(w - 20, 32));
                var s = Ui.Label("Ammo", peg.transform, mine ? "Carrying  ·  " + Save.ammo[a.Ammo] + " rounds" : Save.ammo[a.Ammo] + " rounds", 18, mine ? Hud.Gold : Hud.Muted, true);
                Ui.Place(s.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 16), new Vector2(w - 20, 26));
                var pick = peg.gameObject.AddComponent<Button>();
                pick.onClick.AddListener(() =>
                {
                    Sfx("ui_select_003", 0.5f);
                    Save.gun = gun;
                    Hud.CloseModal();
                    Toast("You're carrying the " + a.Name + ".");
                });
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

        static readonly int[] SafeSteps = { 1, 10, 50, 100, -1 };
        static readonly int[] SafeCashSteps = { 100, 1000, 10000, 50000, -1 };

        /// The floor safe: pick how much goes in or comes out, product by product and the
        /// dirty cash, or lock everything up in one tap.
        void OpenSafe()
        {
            Hud.OpenModal("Floor safe", new Vector2(1340, 720), out var body);
            int cell = 0;
            var head = Ui.Label("Text", body, "Raids, door knocks and arrests never find what's in here.", 23, Hud.Muted, false, TextAnchor.MiddleLeft);
            Ui.Place(head.rectTransform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(760, 52));
            var all = Hud.Pill(body, "Lock it all up", Hud.Mint, Hud.Ink, 21, () =>
            {
                for (int g = 0; g < Save.safeStock.Length; g++) { Save.safeStock[g] += Save.dealStock[g]; Save.dealStock[g] = 0; }
                Save.safeCash += Save.dirty; Save.dirty = 0;
                SafeChanged(true);
            });
            Ui.Place((RectTransform)all.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-250, 0), new Vector2(240, 52));
            var none = Hud.Pill(body, "Take it all out", new Color(1, 1, 1, 0.14f), Color.white, 21, () =>
            {
                for (int g = 0; g < Save.safeStock.Length; g++) { Save.dealStock[g] += Save.safeStock[g]; Save.safeStock[g] = 0; }
                Save.dirty += Save.safeCash; Save.safeCash = 0;
                SafeChanged(false);
            });
            Ui.Place((RectTransform)none.transform, new Vector2(1, 1), new Vector2(1, 1), Vector2.zero, new Vector2(240, 52));

            // How much each tap moves.
            SafeChips(body, 0, "Product", SafeSteps, Save.safeStep, i => { Save.safeStep = i; OpenSafe(); }, n => n < 0 ? "All" : n.ToString());
            SafeChips(body, 650, "Cash", SafeCashSteps, Save.safeCashStep, i => { Save.safeCashStep = i; OpenSafe(); }, n => n < 0 ? "All" : n >= 1000 ? "$" + (n / 1000) + "k" : "$" + n);

            int unitStep = SafeSteps[Mathf.Clamp(Save.safeStep, 0, SafeSteps.Length - 1)];
            int cashStep = SafeCashSteps[Mathf.Clamp(Save.safeCashStep, 0, SafeCashSteps.Length - 1)];
            // Dirty cash first.
            SafeTile(body, cell++, "Dirty cash", "#3DDC97", ActIcons.Art("money-with-wings"), "$" + Save.dirty.ToString("N0"), "$" + Save.safeCash.ToString("N0"),
                cashStep < 0 ? "All" : "$" + cashStep.ToString("N0"), Save.dirty > 0, Save.safeCash > 0,
                () => { int n = cashStep < 0 ? Save.dirty : Mathf.Min(cashStep, Save.dirty); Save.dirty -= n; Save.safeCash += n; SafeChanged(true); },
                () => { int n = cashStep < 0 ? Save.safeCash : Mathf.Min(cashStep, Save.safeCash); Save.safeCash -= n; Save.dirty += n; SafeChanged(false); });
            for (int g = 0; g < Goods.Length; g++)
            {
                if (Save.dealStock[g] == 0 && Save.safeStock[g] == 0) continue;
                int k = g;
                SafeTile(body, cell++, Goods[g].name, Goods[g].color, ActIcons.Card(Goods[g].name, "stash"), Save.dealStock[g].ToString("N0"), Save.safeStock[g].ToString("N0"),
                    unitStep < 0 ? "All" : unitStep.ToString(), Save.dealStock[g] > 0, Save.safeStock[g] > 0,
                    () => { int n = unitStep < 0 ? Save.dealStock[k] : Mathf.Min(unitStep, Save.dealStock[k]); Save.dealStock[k] -= n; Save.safeStock[k] += n; SafeChanged(true); },
                    () => { int n = unitStep < 0 ? Save.safeStock[k] : Mathf.Min(unitStep, Save.safeStock[k]); Save.safeStock[k] -= n; Save.dealStock[k] += n; SafeChanged(false); });
            }
            if (cell == 1)
            {
                var t = Ui.Label("Empty", body, "No product on you or in the safe.", 22, Hud.Muted, false, TextAnchor.MiddleLeft);
                Ui.Place(t.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(280, -210), new Vector2(800, 56));
            }
        }

        void SafeChips(RectTransform body, float x, string label, int[] steps, int picked, Action<int> pick, Func<int, string> name)
        {
            var l = Ui.Label(label, body, label, 21, Hud.Gold, true, TextAnchor.MiddleLeft);
            Ui.Place(l.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -62), new Vector2(110, 50));
            for (int i = 0; i < steps.Length; i++)
            {
                int k = i;
                bool on = i == picked;
                var chip = Hud.Pill(body, name(steps[i]), on ? Hud.Gold : new Color(1, 1, 1, 0.1f), on ? Hud.Ink : Color.white, 20, () => pick(k));
                Ui.Place((RectTransform)chip.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x + 110 + i * 100, -62), new Vector2(92, 48));
            }
        }

        /// One shelf of the safe: the thing itself, how much is on you and in the safe, and a button each way.
        void SafeTile(RectTransform body, int cell, string name, string color, Sprite art, string onYou, string inSafe, string step, bool canIn, bool canOut, Action putIn, Action takeOut)
        {
            const float w = 245, h = 232;
            var c = Shapes.Hex(color);
            var card = Hud.Card(name, body, new Color(c.r, c.g, c.b, 0.24f));
            Ui.Place(card.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(cell % 5 * (w + 11), -124 - cell / 5 * (h + 10)), new Vector2(w, h));
            Hud.Art(card.transform, art, new Vector2(-w / 2 + 62, h / 2 - 58), 92);
            var n = Ui.Label("Name", card.transform, name, 21, Color.white, true, TextAnchor.MiddleLeft);
            Hud.Fit(n, 13);
            Ui.Place(n.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(118, -14), new Vector2(w - 126, 28));
            PicLine(card.transform, new Vector2(116, -44), w - 122, "backpack", onYou);
            PicLine(card.transform, new Vector2(116, -78), w - 122, "locked", inSafe, 18, Hud.Gold);
            var put = Hud.Pill(card.transform, "In  " + step, canIn ? Hud.Mint : new Color(1, 1, 1, 0.06f), canIn ? Hud.Ink : Hud.Muted, 20, () => { if (canIn) putIn(); else Sfx("ui_error_004", 0.4f); });
            Ui.Place((RectTransform)put.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(10, 62), new Vector2(w - 20, 46));
            var take = Hud.Pill(card.transform, "Out  " + step, canOut ? new Color(1, 1, 1, 0.18f) : new Color(1, 1, 1, 0.06f), canOut ? Color.white : Hud.Muted, 20, () => { if (canOut) takeOut(); else Sfx("ui_error_004", 0.4f); });
            Ui.Place((RectTransform)take.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(10, 10), new Vector2(w - 20, 46));
        }

        void SafeChanged(bool lockedIn)
        {
            Sfx(lockedIn ? "ui_close_002" : "ui_open_002", 0.5f);
            RefreshSafeLook();
            OpenSafe();
        }

        /// Bricks on the pallet: one cash brick per $5,000 and one product brick per 25 units.
        void RefreshSafeLook()
        {
            if (SecretRoom == null) return;
            int units = 0;
            foreach (var u in Save.safeStock) units += u;
            int cash = Save.safeCash <= 0 ? 0 : Mathf.Clamp(Mathf.CeilToInt(Save.safeCash / 5000f), 1, SecretRoom.CashBricks.Count);
            int prod = units <= 0 ? 0 : Mathf.Clamp(Mathf.CeilToInt(units / 25f), 1, SecretRoom.ProductBricks.Count);
            for (int i = 0; i < SecretRoom.CashBricks.Count; i++) SecretRoom.CashBricks[i].SetActive(i < cash);
            for (int i = 0; i < SecretRoom.ProductBricks.Count; i++) SecretRoom.ProductBricks[i].SetActive(i < prod);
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
            int garageWas = Save.garage;
            Save.minute = 22 * 60;
            Save.dealOn = true; Save.gunRoom = true; ApplyGunRoom();
            Save.garage = 2; ApplyGarage();
            Save.guns = new List<int> { 0, 2, 3, 4, 5 }; Save.gun = 2; Save.armorKind = 2; Save.armor = 60;
            Save.dealStock = new[] { 80, 40, 20, 30, 12, 6, 0, 0, 0 }; Save.dirty = 24000;
            Save.safeStock = new[] { 120, 0, 60, 0, 40, 0, 0, 0, 0 }; Save.safeCash = 42000;
            // The bookcase.
            You.Place(Home.Bookcase.Stand, 270);
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null;
            Rig.Focus = Home.Bookcase.Stand + Vector3.up; Rig.Yaw = 300; Rig.Pitch = 30; Rig.Distance = 6;
            yield return snap("172-bookcase", 1.5f);
            yield return EnterSecretRoom();
            Rig.FollowTarget = null;
            Rig.Focus = SecretRoom.Center; Rig.Yaw = 0; Rig.Pitch = 50; Rig.Distance = 19; Rig.Snap();
            yield return snap("173-secret-room", 2.0f);
            Rig.Focus = SecretRoom.GunWall.Stand + new Vector3(0, 1.6f, 1); Rig.Yaw = 0; Rig.Pitch = 14; Rig.Distance = 6; Rig.Snap();
            yield return snap("174-gun-wall", 1.5f);
            Rig.Focus = SecretRoom.Safe.Stand + new Vector3(1.2f, 0.4f, 1.2f); Rig.Yaw = 330; Rig.Pitch = 34; Rig.Distance = 6; Rig.Snap();
            yield return snap("175-floor-safe", 1.5f);
            OpenSafe();
            yield return snap("175b-safe-amounts", 1.0f);
            Hud.CloseModal();
            Rig.Focus = SecretRoom.PlanTable.Stand + new Vector3(-2.5f, 0.6f, 1.5f); Rig.Yaw = 20; Rig.Pitch = 30; Rig.Distance = 8; Rig.Snap();
            yield return snap("175c-command-desk", 1.2f);
            OpenDoorCam();
            yield return snap("176-door-cam", 1.5f);
            Hud.CloseModal();
            OpenScanner();
            yield return snap("177-scanner", 1.0f);
            Hud.CloseModal();
            // The tunnel, walking through to the vault.
            You.Place(SecretRoom.TunnelRoomEnd + new Vector3(-9, 0, 0), 270);
            Rig.Focus = SecretRoom.TunnelRoomEnd + new Vector3(-8, 0.5f, 0); Rig.Yaw = 0; Rig.Pitch = 42; Rig.Distance = 14; Rig.Snap();
            yield return snap("178-tunnel", 1.5f);
            Rig.Focus = SecretRoom.TunnelRoomEnd + new Vector3(-1, 0.8f, 0.8f); Rig.Yaw = 35; Rig.Pitch = 26; Rig.Distance = 8; Rig.Snap();
            yield return snap("178b-round-door", 1.2f);
            CrossIntoVault();
            Rig.FollowTarget = null;
            Rig.Focus = Vault.TunnelDoor.Stand + new Vector3(-1.5f, 0.8f, 0.5f); Rig.Yaw = 340; Rig.Pitch = 28; Rig.Distance = 9; Rig.Snap();
            yield return snap("179-vault-tunnel-door", 1.5f);
            // The Phantom on Bay 2.
            Rig.Focus = SuperBay + new Vector3(0, 0.6f, 0); Rig.Yaw = 300; Rig.Pitch = 24; Rig.Distance = 8; Rig.Snap();
            yield return snap("179b-phantom", 1.5f);
            // The stuck-by-the-door bug: stand in the vault while the game thinks you're in the
            // hideout, then walk. The rescue should hand you to the vault and let you move.
            ShopIn = SecretRoom; You.Grid = SecretRoom.Grid;
            You.Place(Vault.TunnelDoor.Stand, 270);
            yield return null; yield return null;
            You.WalkTo(Vault.Center);
            Rig.FollowTarget = null; Rig.Focus = Vault.Center + new Vector3(2, 0.5f, -1); Rig.Yaw = 0; Rig.Pitch = 45; Rig.Distance = 15; Rig.Snap();
            yield return snap("179c-unstuck-walks", 3.5f);
            Toast(ShopIn == Vault ? "Rescue check: back in the vault and walking." : "Rescue check FAILED", ShopIn != Vault);
            yield return snap("179d-unstuck-check", 0.6f);
            // Take the Phantom up and out.
            You.Place(superThing.Stand, 90);
            yield return SuperUp();
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null;
            Rig.Focus = superCar.transform.position + Vector3.up * 0.6f; Rig.Yaw = 200; Rig.Pitch = 22; Rig.Distance = 9; Rig.Snap();
            yield return snap("179e-phantom-garage", 1.5f);
            ExitCar();
            You.Place(Home.Bookcase.Stand, 90);
            SuperTick();
            Rig.Focus = SuperBay + new Vector3(0, 0.6f, 0); Rig.Yaw = 300; Rig.Pitch = 24; Rig.Distance = 8; Rig.Snap();
            yield return snap("179f-phantom-home-again", 1.5f);
            ExitVault(Home.GaragePanelStand);
            // The old shed in daylight: tap it to buy stock, no Vic needed.
            Save.minute = 10 * 60;
            You.Place(shedThing.Stand, 180);
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null;
            Rig.Focus = VicAt + new Vector3(0, 1, -1); Rig.Yaw = 0; Rig.Pitch = 34; Rig.Distance = 11; Rig.Snap();
            yield return snap("180-shed-day", 1.5f);
            OpenThingMenu(shedThing, new Vector2(Screen.width * 0.5f, Screen.height * 0.55f));
            yield return snap("181-shed-menu", 1.0f);
            Hud.CloseMenu();
            Save.dealOn = false; Save.gunRoom = false; Save.guns = new List<int>(); Save.gun = -1; Save.armorKind = 0; Save.armor = 0;
            Save.dealStock = new int[9]; Save.dirty = 0; Save.safeStock = new int[9]; Save.safeCash = 0;
            Save.garage = garageWas; ApplyTunnel();
        }
    }
}
