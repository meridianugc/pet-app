using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// The inner vault: a door in the front wall of the vault every home shares, and behind it rooms you lay out yourself the way you
    /// build a house. Each home keeps its own layout and colors (Save.builtHomes, "vault@" and the home); what you bought for it stands in
    /// every one of them. The rules are in VaultUps.cs, the looks in TownVaultFixtures.cs, what the upgrades do in LifeVaultUps.cs.
    public partial class Life
    {
        HomeLot strong; string strongFor; Transform strongRoot; float strongLeft; string strongFull;
        /// You're standing in it (or the building screen let you walk round in it).
        public bool InStrong => strong?.Look != null && Vessel.Here != null && Vessel.Here == strong.Look.V;
        static string StrongKey(HomePlace h) => "vault@" + h.Key;

        /// An empty drawing for this lot: a house, or a vault with everything you own for it.
        HomePlan NewPlan(HomeLot lot)
        {
            if (!lot.Deep) return new HomePlan(lot.NX, lot.NZ); var p = HomePlan.Strong(); Array.Copy(Save.vaultUps, p.Ups, p.Ups.Length); p.Full[VaultUp.Cash] = CashFull; p.Full[VaultUp.Gold] = GoldFull; p.Full[VaultUp.Stock] = StockFull; return p;
        }

        /// This home's vault as it was left, or the ready-made one the first time you come down from here. New equipment finds itself a spot.
        HomePlan ReadStrong(HomeLot lot)
        {
            var h = HomeOn(lot); var p = NewPlan(lot); if (h.floors.Count == 0) { p.StrongStarter(); Settle(p); p.Write(h); h.owned = true; return p; }
            p.Read(h); if (Settle(p)) p.Write(h); return p;
        }
        /// Puts down whatever you own that has never stood here.
        bool Settle(HomePlan p) { bool any = false; for (int k = 0; k < VaultUp.All.Length; k++) if (VaultUp.All[k].Stands && p.Ups[k] > 0 && p.Fixes.Find(f => f.k == k) == null) { p.PlaceFix(k); any = true; } return any; }

        void StrongTick()
        {
            if (Vault == null) return; var me = You.transform.position; bool down = Below || buildLot != null && buildLot.Deep;
            if (!Save.strongroom) { if (Vault.StrongDoor != null && Vault.StrongDoor.Acts.Count == 0) WireStrongDoor(); return; }
            if (!down) { if (strong?.Look != null && !garageRide && (strongLeft += Time.unscaledDeltaTime) > 20) StrongGone(); return; }
            strongLeft = 0; if (Vault.StrongDoor != null && Vault.StrongDoor.Acts.Count == 0) WireStrongDoor(); if (buildLot != null && buildLot.Deep) { if (strong.Look != null) { HomeDoorsTick(strong); HomeLampsTick(strong); } return; }
            StandStrong(Under); if (strong?.Look == null) return; HomeDoorsTick(strong); if (InStrong || Flat(StrongDoorWorld - me).magnitude < 9) HomeLampsTick(strong); else foreach (var l in strong.Look.Lamps) if (l != null && l.enabled) l.enabled = false;

            // The door slides open as you walk up, and on through: the same walk, the same picture.
            bool near = (ShopIn == Vault) && Flat(StrongDoorWorld - me).magnitude < 3.2f; float a = Mathf.MoveTowards(Vault.StrongDoorOpen, near ? 1 : 0, Time.unscaledDeltaTime / 0.6f); if (a != Vault.StrongDoorOpen) { if (Vault.StrongDoorOpen == 0 || Vault.StrongDoorOpen == 1) Sfx("ui_open_002", 0.35f); Vault.SetStrongDoor(a); }
            if (garageRide || liftBusy || tunnelBusy || ShopIn != Vault) return;
            if (!InStrong && a > 0.6f && me.z < Vault.O.z + 0.75f && Mathf.Abs(me.x - StrongDoorWorld.x) < 0.75f) StepIntoStrong();
            else if (InStrong && me.z > Vault.O.z + 1.05f) LeaveStrong();
        }
        Vector3 StrongDoorWorld => Vault.O + new Vector3(Workplace.StrongDoorAt, 0, 0);

        void StepIntoStrong()
        {
            Vessel.Here = strong.Look.V; ParkingGarage.FootY = 0; var b = Vault.Bounds; var r = strong.Look.V.Bounds; Rig.Bounds = Rect.MinMaxRect(Mathf.Min(b.xMin, StrongDoorWorld.x - r.xMax), StrongDoorWorld.z - r.yMax - 1, Mathf.Max(b.xMax, StrongDoorWorld.x - r.xMin), b.yMax); Rig.FollowTarget = You.transform;
            if (Save.First("strongroom")) Toast("Your inner vault. The lit board on the right changes the rooms and adds upgrades.");
        }
        void LeaveStrong() { if (InStrong) { Vessel.Here = null; ParkingGarage.FootY = 0; } if (ShopIn == Vault) Rig.Bounds = Vault.Bounds; }

        /// Puts the inner vault of this home up, or this home's in the place of another's.
        void StandStrong(HomePlace h)
        {
            string key = StrongKey(h), full = FullNow; if (strong != null && strongFor == key && strong.Look != null) { if (strongFull != full && !InStrong && !Hud.Busy) { strong.Plan = ReadStrong(strong); StandHome(strong, strong.Plan); } return; }
            if (InStrong) LeaveStrong(); StrongGone(); var clock = System.Diagnostics.Stopwatch.StartNew(); strongRoot = new GameObject("Inner vault").transform; strongRoot.SetParent(transform, false); var at = StrongDoorWorld + new Vector3(0, -HomePlan.Ground, -0.15f); strongRoot.SetPositionAndRotation(at, Quaternion.Euler(0, 180, 0));
            strong = new HomeLot { Deep = true, Key = key, Name = "Inner vault", At = at, Yaw = 180, NX = HomePlan.DeepNX, NZ = HomePlan.DeepNZ, Price = VaultUp.RoomPrice, Root = strongRoot, Stood = true }; strongFor = key; strong.Plan = ReadStrong(strong); StandHome(strong, strong.Plan); foreach (var g in Vault.EarthFront) if (g != null) g.SetActive(false); Debug.Log("[vault] up in " + clock.ElapsedMilliseconds + " ms");
        }
        void StrongGone()
        {
            strongLeft = 0; if (strong?.Look != null) { var was = strong.Look; ForgetStrong(was); Vessel.Clear(v => v == was.V); } if (strongRoot != null) PocketPet.Town.LetGo(strongRoot.gameObject); strongRoot = null; strong = null; strongFor = null; if (Vault != null) { Vault.SetStrongDoor(0); foreach (var g in Vault.EarthFront) if (g != null) g.SetActive(true); }
        }
        void ForgetStrong(Town.BuiltLook was) { foreach (var t in was.Fixes) if (t != null) Vessel.Things.Remove(t); if (was.Board != null) Vessel.Things.Remove(was.Board); foreach (var t in was.Calls) if (t != null) Vessel.Things.Remove(t); }

        /// What you can do in there. After every time it goes up.
        void WireStrong(HomeLot lot)
        {
            strongFull = FullNow; var look = lot.Look; var t = look.Calls[0]; if (t != null) { Vessel.Things.Add(t); t.Add(new Act { Name = "Take the elevator", Minutes = 0, Door = true, Dial = true, Blocked = s => garageRide ? "Already moving" : null, OnDone = l => l.OpenStrongPad() }); }
            if (look.Board != null) { Vessel.Things.Add(look.Board); look.Board.Add(new Act { Name = "Upgrades", Minutes = 0, OnDone = l => l.OpenVaultUps() }); look.Board.Add(new Act { Name = "Change the rooms", Minutes = 0, OnDone = l => l.StartBuild(l.strong) }); }
            for (int k = 0; k < look.Fixes.Length; k++) if (look.Fixes[k] != null) { Vessel.Things.Add(look.Fixes[k]); WireVaultUp(k, look.Fixes[k]); }
        }
        void WireStrongDoor()
        {
            Vault.StrongDoor.Add(new Act { Name = "Dig out an inner vault · $" + VaultUp.RoomPrice.ToString("N0"), Minutes = 0, Blocked = s => s.strongroom ? "It's open, walk right in" : null, OnDone = l => l.OpenVaultUps() });
        }

        // ---------- Building in it ----------

        /// Where you wait while the building screen has the picture: by the sign out front, or in the vault by the door.
        void WaitForBuild(HomeLot lot)
        {
            You.ResetAll(); Vessel.Here = null; ParkingGarage.FootY = 0; if (lot.Deep) { var at = StrongDoorWorld + new Vector3(0, 0, 1.6f); You.Place(at, 180); return; }
            var stand = lot.Root.TransformPoint(new Vector3(lot.NX * 0.25f - 2, 0, -0.8f)); stand.y = 0; You.Place(stand, lot.Yaw);
        }

        // ---------- The elevator in its hall ----------

        void OpenStrongPad()
        {
            if (garageRide || InCar || Building) return; var h = Under; var b = Basement.For(h.Key); if (h.Kind == "built") { OpenBuiltPad(h, HomeStop.Strong, 0); return; }
            string police = Save.wanted > 0 ? "Lose the police first" : null; var stops = new List<(HomeStop stop, string icon, string title, string sub, string no)> { (HomeStop.Home, HomeIcon(h), h.Name, "Up into the house", police) };
            if (b != null && h.Kind != "tower") stops.Add((HomeStop.Garage, "automobile", "Garage", "Your cars and the ramp", null)); stops.Add((HomeStop.Strong, "gem-stone", "Inner vault", "Where you are", null)); stops.Add((HomeStop.Vault, "locked", "Vault", "Your stash and your safe", null));
            stops.Add((HomeStop.Warehouse, "racing-car", "Car warehouse", "The whole collection", HasWare(WareHall) ? null : "Add it in Home upgrades")); stops.Add((HomeStop.Tunnel, "locomotive", "Tunnel", "Ride all over the map", HasUp(h, UpTunnel) ? null : "Add a stop in Home upgrades"));
            const float w = 300, h0 = 300; int row = stops.Count > 4 ? 3 : stops.Count, rows = (stops.Count + row - 1) / row; Hud.OpenModal("Elevator", new Vector2(row * (w + 10) + 70, rows * (h0 + 10) + 120), out var body);
            for (int i = 0; i < stops.Count; i++) { var s = stops[i]; bool here = s.stop == HomeStop.Strong; PicCard(body, i % row * (w + 10), i / row * (h0 + 10), w, h0, ActIcons.Art(s.icon), s.title, s.sub, here ? "You're here" : s.no ?? "Go", !here && s.no == null, here, () => { if (here || garageRide) return; Hud.CloseModal(); StartCoroutine(RideSafely(HomeRide(b, h, HomeStop.Strong, h, s.stop))); }); }
        }

        /// Into the cab of its elevator, doors shut. The ride opens them.
        HomeLift ArriveStrong(HomePlace h)
        {
            StandStrong(h); var lift = strong?.Look?.Lifts[0]; if (lift == null) return null; StepIntoStrong(); HomeLift.Aboard = lift; lift.Hold = 0; lift.Slide(0); You.Place(lift.Cab, lift.OutYaw); Rig.ShoulderFrom(lift.OutYaw); Rig.Snap(); return lift;
        }
    }
}
