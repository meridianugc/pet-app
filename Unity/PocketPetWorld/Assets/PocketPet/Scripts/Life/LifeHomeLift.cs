using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    public enum HomeStop { Garage, Home, Vault, Warehouse, Tunnel }

    /// The elevator at a home with a garage under it: from beside your car up into the house, or down to the
    /// vault, the car warehouse and the tunnel. Big picture buttons, and you're in the cab for the whole ride.
    public partial class Life
    {
        /// The home this garage's elevator goes down from: one you own that's connected to the vault.
        HomePlace HomeWithVault(Basement b)
        {
            HomePlace any = null;
            foreach (var key in b.Homes) { var h = HomeOf(key); if (OwnsHome(h) != 1) continue; if (HasUp(h, UpVault)) return h; any = any ?? h; }
            return any ?? HomeOf(b.Homes[0]);
        }

        /// The floor buttons. 'at' is where you are now, 'home' which house you're in when that's a house.
        void OpenHomePad(Basement b, HomePlace home, HomeStop at)
        {
            if (garageRide || InCar) return;
            var stops = new List<(HomeStop stop, HomePlace h, string icon, string title, string sub, string no)>();
            foreach (var key in b.Homes)
            {
                var h = HomeOf(key); int own = OwnsHome(h);
                stops.Add((HomeStop.Home, h, HomeIcon(h), h.Name, "Up into the house", own == 0 ? "You don't own it" : own == 2 ? "Rented out" : Save.wanted > 0 ? "Lose the police first" : null));
            }
            var from = at == HomeStop.Home ? home : HomeWithVault(b); string down = DownBlocked(from);
            stops.Add((HomeStop.Garage, from, "automobile", "Garage", "Your cars and the ramp", null));
            stops.Add((HomeStop.Vault, from, "locked", "Vault", "Your stash and your safe", down));
            stops.Add((HomeStop.Warehouse, from, "racing-car", "Car warehouse", "The whole collection", down ?? (HasWare(WareHall) ? null : "Add it in Home upgrades")));
            stops.Add((HomeStop.Tunnel, from, "locomotive", "Tunnel", "Ride all over the map", down ?? (HasUp(from, UpTunnel) ? null : "Add a stop in Home upgrades")));
            const float w = 300, h0 = 300; int row = stops.Count > 4 ? 3 : 4, rows = (stops.Count + row - 1) / row;
            Hud.OpenModal(b.Name.Replace(" garage", "") + " · elevator", new Vector2(row * (w + 10) + 70, rows * (h0 + 10) + 120), out var body);
            for (int i = 0; i < stops.Count; i++)
            {
                var s = stops[i]; bool here = s.stop == at && (at != HomeStop.Home || s.h == home);
                PicCard(body, i % row * (w + 10), i / row * (h0 + 10), w, h0, ActIcons.Art(s.icon), s.title, s.sub, here ? "You're here" : s.no ?? "Go", !here && s.no == null, here, () =>
                {
                    if (here || garageRide) return;
                    if (s.no != null) { Toast(s.no + ".", true); return; }
                    Hud.CloseModal(); StartCoroutine(RideSafely(HomeRide(b, home, at, s.h, s.stop)));
                });
            }
        }

        IEnumerator LiftDoors(HomeLift lift, float to)
        {
            lift.Hold = to; float wait = 0;
            while (Mathf.Abs(lift.Open - to) > 0.02f && wait < 3) { wait += Time.deltaTime; yield return null; }
        }

        IEnumerator TurnTo(float yaw)
        {
            for (float t = 0; t < 1; t += Time.deltaTime / 0.4f) { You.transform.rotation = Quaternion.Slerp(You.transform.rotation, Quaternion.Euler(0, yaw, 0), Time.deltaTime * 9); yield return null; }
        }

        IEnumerator HomeRide(Basement b, HomePlace from, HomeStop at, HomePlace to, HomeStop stop)
        {
            var v = BasementView.Of(b); if (garageRide || towerRide || InCar || v == null) yield break;
            garageRide = true; You.ResetAll(); You.Drive(Vector3.zero);
            bool up = stop == HomeStop.Home || at > HomeStop.Home && stop == HomeStop.Garage; string label = stop == HomeStop.Home ? "HOME" : stop.ToString().ToUpperInvariant();

            // Into the cab, and the doors close.
            if (at == HomeStop.Garage)
            {
                yield return BasementDoors(v, 1); Basement.Riding = true;
                yield return WalkStraight(b.LiftCab); yield return TurnTo(b.LiftOut);
                Sfx("ui_click_002", 0.5f); yield return BasementDoors(v, 0);
                Hud.SetGameUi(true); RideLabel(true, label, up);
                yield return BasementCab(v, -b.Deep, up ? CabCut : -b.Deep - 1.8f, 2.4f, true);
                Basement.Riding = false; Basement.Here = null; ParkingGarage.FootY = 0; CabHome(v);
            }
            else if (at == HomeStop.Home && ShopIn != null && ShopIn.Elevator != null)
            {
                var lift = ShopIn.Elevator;
                yield return LiftDoors(lift, 1); yield return WalkStraight(lift.Cab); yield return TurnTo(270);
                Sfx("ui_click_002", 0.5f); yield return LiftDoors(lift, 0);
                Hud.SetGameUi(true); RideLabel(true, label, up);
                yield return new WaitForSeconds(1.8f);
                lift.Hold = null;
            }

            // Out where you asked for.
            if (stop == HomeStop.Garage)
            {
                Save.underHome = ""; ExitVault(b.LiftCab);
                Basement.Riding = true; Basement.Here = b; You.Place(b.LiftCab, b.LiftOut); v.Hold = 0;
                float y0 = up ? -b.Deep - 1.8f : CabCut; ParkingGarage.FootY = b.Origin.y + y0; var lp = v.Cab.localPosition; lp.y = y0; v.Cab.localPosition = lp;
                Rig.ShoulderFrom(b.LiftOut); Rig.Snap(); Hud.SetGameUi(true); RideLabel(true, label, up);
                yield return BasementCab(v, y0, -b.Deep, 2.2f, false);
                Sfx("ui_confirmation_002", 0.35f); RideLabel(false, 0, false); Hud.SetGameUi(false);
                yield return BasementDoors(v, 1); yield return WalkStraight(b.LiftStand);
                Basement.Riding = false; v.Hold = null; garageRide = false;
                if (Save.carGarage == b.Id) Toast("Your " + CarName(Save.car) + " is in " + b.BayName(Save.carBay) + ".");
                yield break;
            }
            if (stop == HomeStop.Home)
            {
                if (to.Kind == "maple") ExitVault(Home.GaragePanelStand);
                else if (to.Manor) ExitVault(ManorStairs);
                else if (to.Kind == "villa") EnterVilla(false);
                else if (to.Kind == "cottage") EnterCottage(false);
                else EnterResidence(to);
                var lift = ShopIn != null ? ShopIn.Elevator : null;
                if (lift != null)
                {
                    var door = ShopIn.Things.Find(t => t.Id == "basement");
                    lift.Hold = 0; lift.Slide(0); You.Place(lift.Cab, 270); Rig.ShoulderFrom(270); Rig.Snap(); Hud.SetGameUi(true);
                    yield return new WaitForSeconds(0.5f);
                    Sfx("ui_confirmation_002", 0.35f);
                    yield return LiftDoors(lift, 1); yield return WalkStraight(door.Stand + new Vector3(-0.9f, 0, 0));
                    lift.Hold = null;
                }
            }
            else
            {
                DownFrom(to);
                if (stop == HomeStop.Warehouse) { for (float w = 0; !warehouseUp && w < 20; w += Time.unscaledDeltaTime) yield return null; CrossIntoWarehouse(); }
                if (stop == HomeStop.Tunnel) CrossIntoStation();
                Sfx("ui_confirmation_002", 0.35f);
            }
            RideLabel(false, 0, false); Hud.SetGameUi(false); garageRide = false;
        }

        /// The cab waits at the garage again.
        void CabHome(BasementView v) { var lp = v.Cab.localPosition; lp.y = -v.B.Deep; v.Cab.localPosition = lp; v.Hold = null; }
    }
}
