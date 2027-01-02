using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    public enum HomeStop { Garage, Home, Shop, Vault, Warehouse, Tunnel, Strong }

    /// The elevator at a home or a business with a garage under it: from beside your car up into the house or the shop,
    /// or down to the vault, the car warehouse and the tunnel. Big picture buttons, and you're in the cab for the whole ride.
    public partial class Life
    {
        /// The home this garage's elevator goes down from: one you own that's connected to the vault. Null under businesses only.
        HomePlace HomeWithVault(Basement b)
        {
            HomePlace any = null;
            foreach (var key in b.Homes) { var h = HomeOf(key); if (OwnsHome(h) != 1) continue; if (HasUp(h, UpVault)) return h; any = any ?? h; }
            return any ?? (b.Homes.Length > 0 ? HomeOf(b.Homes[0]) : null);
        }

        /// One button: which kind of stop, which house, or which business ("biz:" or "shop:" and its id).
        struct LiftStop { public HomeStop Stop; public HomePlace Home; public string Shop; public Sprite Pic; public string Title, Sub, No; }

        static string PlaceKey(string shop) => shop.Substring(shop.IndexOf(':') + 1);

        /// The floor buttons. 'at' is where you are now, 'home' which house you're in when that's a house, 'shop' which business.
        void OpenHomePad(Basement b, HomePlace home, HomeStop at, string shop = null)
        {
            if (garageRide || InCar) return;
            if (home != null && home.Kind == "built" || b != null && b.Built) { OpenBuiltPad(home ?? HomeOf(b.Homes[0]), at, 0); return; }
            var stops = new List<LiftStop>(); string police = Save.wanted > 0 ? "Lose the police first" : null;
            foreach (var key in b.Homes)
            {
                var h = HomeOf(key); int own = OwnsHome(h);
                stops.Add(new LiftStop { Stop = HomeStop.Home, Home = h, Pic = ActIcons.Art(HomeIcon(h)), Title = h.Name, Sub = "Up into the house", No = own == 0 ? "You don't own it" : own == 2 ? "Rented out" : police });
            }
            foreach (var key in b.Shops)
            {
                if (key == WorldKey) { stops.Add(new LiftStop { Stop = HomeStop.Shop, Shop = key, Pic = CarTiles.Get("bl-raptorr"), Title = "Auto World", Sub = "Straight up to the turntable", No = police }); continue; }
                var p = PlaceOf(PlaceKey(key)); if (p == null) continue;
                stops.Add(new LiftStop { Stop = HomeStop.Shop, Shop = key, Pic = ArtOf(p), Title = p.Name, Sub = Owns(p) ? "Yours, straight up" : "Straight up inside", No = police ?? (p.Key == "bank" && BankLocked ? "Locked up for the night" : null) });
            }
            var from = at == HomeStop.Home ? home : HomeWithVault(b);
            stops.Add(new LiftStop { Stop = HomeStop.Garage, Home = from, Pic = ActIcons.Art("automobile"), Title = "Garage", Sub = "Your cars and the ramp" });
            if (from != null)
            {
                string down = DownBlocked(from);
                stops.Add(new LiftStop { Stop = HomeStop.Vault, Home = from, Pic = ActIcons.Art("locked"), Title = "Vault", Sub = "Your stash and your safe", No = down }); if (Save.strongroom) stops.Add(new LiftStop { Stop = HomeStop.Strong, Home = from, Pic = ActIcons.Art("gem-stone"), Title = "Inner vault", Sub = "Cash, gold and everything you built", No = down });
                stops.Add(new LiftStop { Stop = HomeStop.Warehouse, Home = from, Pic = ActIcons.Art("racing-car"), Title = "Car warehouse", Sub = "The whole collection", No = down ?? (HasWare(WareHall) ? null : "Add it in Home upgrades") });
                stops.Add(new LiftStop { Stop = HomeStop.Tunnel, Home = from, Pic = ActIcons.Art("locomotive"), Title = "Tunnel", Sub = "Ride all over the map", No = down ?? (HasUp(from, UpTunnel) ? null : "Add a stop in Home upgrades") });
            }
            const float w = 300, h0 = 300; int row = stops.Count > 8 ? 5 : stops.Count > 4 && stops.Count < 7 ? 3 : Mathf.Min(4, stops.Count), rows = (stops.Count + row - 1) / row;
            Hud.OpenModal(b.Name.Replace(" garage", "") + " · elevator", new Vector2(Mathf.Max(row, 2) * (w + 10) + 70, rows * (h0 + 10) + 120), out var body);
            for (int i = 0; i < stops.Count; i++)
            {
                var s = stops[i]; bool here = s.Stop == at && (at != HomeStop.Home || s.Home == home) && (at != HomeStop.Shop || s.Shop == shop);
                PicCard(body, i % row * (w + 10), i / row * (h0 + 10), w, h0, s.Pic, s.Title, s.Sub, here ? "You're here" : s.No ?? "Go", !here && s.No == null, here, () =>
                {
                    if (here || garageRide) return;
                    if (s.No != null) { Toast(s.No + ".", true); return; }
                    Hud.CloseModal(); StartCoroutine(RideSafely(HomeRide(b, home, at, s.Home, s.Stop, s.Shop)));
                });
            }
        }

        /// The elevator beside a business's front door.
        void WireShopLift(Workplace room, string shop)
        {
            var garage = room.Elevator != null ? Basement.For(shop) : null; var t = room.Things.Find(x => x.Id == "lift"); if (garage == null || t == null) return;
            t.Add(new Act { Name = "Take the elevator", Minutes = 0, Door = true, Dial = true, Blocked = s => garageRide ? "Already moving" : null, OnDone = l => l.OpenHomePad(garage, null, HomeStop.Shop, shop) });
        }

        const string WorldKey = "show:autoworld";
        /// The elevator where you are: the one of the room you're in, or the one in Auto World's lobby.
        HomeLift LiftHere(string shop) => ShopIn != null ? ShopIn.Elevator : shop == WorldKey ? Town.WorldLift : null;

        /// Out of a business without walking out of its front door.
        void LeaveShopFor(Vector3 at)
        {
            if (ShopIn == Bowl && Bowl != null) LeaveBowl(); else if (bizIn != null) LeaveBiz();
            ExitVault(at);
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

        IEnumerator HomeRide(Basement b, HomePlace from, HomeStop at, HomePlace to, HomeStop stop, string shop = null, int fromLevel = 0, int toLevel = 0)
        {
            if (garageRide || towerRide || InCar) yield break; westRide = b != null && b.West && stop == HomeStop.Garage ? b.LiftCab : (Vector3?)null; if (westRide != null) WestRush(b.LiftCab, 60);
            var v = b == null ? null : BasementView.Of(b); if (v == null && b != null) yield break; bool built = to != null && to.Kind == "built"; HomeLift mine = at == HomeStop.Strong ? strong?.Look?.Lifts[0] : built && at == HomeStop.Home ? BuiltLiftOn(to, ref fromLevel) : null;
            garageRide = true; You.ResetAll(); You.Drive(Vector3.zero);
            bool room = at == HomeStop.Home || at == HomeStop.Shop || at == HomeStop.Strong, toRoom = stop == HomeStop.Home || stop == HomeStop.Shop;
            bool up = stop == HomeStop.Home && at == HomeStop.Home ? toLevel > fromLevel : toRoom || (!room || at == HomeStop.Strong) && at != HomeStop.Garage && stop == HomeStop.Garage; string label = stop == HomeStop.Strong ? "INNER VAULT" : stop == HomeStop.Home ? built && mine != null && at == HomeStop.Home ? StoryNames[toLevel].ToUpperInvariant() : "HOME" : stop == HomeStop.Shop ? shop == WorldKey ? "AUTO WORLD" : PlaceOf(PlaceKey(shop)).Name.ToUpperInvariant() : stop.ToString().ToUpperInvariant();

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
            else if (room && (mine ?? LiftHere(shop)) != null)
            {
                var lift = mine ?? LiftHere(shop); if (mine != null) HomeLift.Aboard = mine;
                yield return LiftDoors(lift, 1); yield return WalkStraight(lift.Cab); yield return TurnTo(lift.OutYaw);
                Sfx("ui_click_002", 0.5f); yield return LiftDoors(lift, 0);
                Hud.SetGameUi(true); RideLabel(true, label, up);
                yield return new WaitForSeconds(1.8f);
                lift.Hold = null; if (mine != null) { HomeLift.Aboard = null; Vessel.Here = null; ParkingGarage.FootY = 0; }
            }

            // Out where you asked for.
            if (stop == HomeStop.Garage)
            {
                Save.underHome = ""; LeaveShopFor(b.LiftCab);
                // Out west the garage may have been put away and back up while you were upstairs: it's the one standing now that counts.
                if (v == null) { WestRush(b.LiftCab, 60); v = BasementView.Of(b); }
                Basement.Riding = true; Basement.Here = b; v.Wake(true); You.Place(b.LiftCab, b.LiftOut); v.Hold = 0;
                float y0 = up ? -b.Deep - 1.8f : CabCut; ParkingGarage.FootY = b.Origin.y + y0; v.CabTo(y0);
                Rig.ShoulderFrom(b.LiftOut); Rig.Snap(); Hud.SetGameUi(true); RideLabel(true, label, up);
                yield return BasementCab(v, y0, -b.Deep, 2.2f, false);
                Sfx("ui_confirmation_002", 0.35f); RideLabel(false, 0, false); Hud.SetGameUi(false);
                yield return BasementDoors(v, 1); yield return WalkStraight(b.LiftStand);
                Basement.Riding = false; v.Hold = null; garageRide = false;
                if (Save.carGarage == b.Id) Toast("Your " + CarName(Save.car) + " is in " + b.BayName(Save.carBay) + ".");
                yield break;
            }
            if (at == HomeStop.Shop) LeaveShopFor(b.LiftCab);
            if (toRoom)
            {
                HomeLift there = built ? ArriveBuilt(to, toLevel) : null;
                string id = shop == null ? null : PlaceKey(shop);
                if (stop == HomeStop.Shop) { if (shop == WorldKey) { You.Place(b.LiftCab, 0); if (Town.WorldLift != null) ExitVault(Town.WorldLift.Out); else ExitVault(Town.WorldExit); } else if (id == "pinline") EnterBowl(); else if (shop.StartsWith("shop:")) EnterRow(id); else EnterBiz(id); }
                else if (built) { }
                else if (at == HomeStop.Strong && (b == null || to.Kind == "tower")) SurfaceHome(false);
                else if (to.Kind == "maple") ExitVault(Home.GaragePanelStand);
                else if (to.Manor) ExitVault(ManorStairs);
                else if (to.Kind == "villa") EnterVilla(false);
                else if (to.Kind == "cottage") EnterCottage(false);
                else EnterResidence(to);
                var lift = built ? there : LiftHere(shop);
                if (lift != null)
                {
                    lift.Hold = 0; lift.Slide(0); You.Place(lift.Cab, lift.OutYaw); Rig.ShoulderFrom(lift.OutYaw); Rig.Snap(); Hud.SetGameUi(true);
                    yield return new WaitForSeconds(0.5f);
                    Sfx("ui_confirmation_002", 0.35f);
                    yield return LiftDoors(lift, 1); yield return WalkStraight(lift.Out);
                    lift.Hold = null; OffLift();
                }
            }
            else
            {
                DownFrom(to); var inner = stop == HomeStop.Strong ? ArriveStrong(to) : null;
                if (inner != null) { Hud.SetGameUi(true); yield return new WaitForSeconds(0.5f); Sfx("ui_confirmation_002", 0.35f); yield return LiftDoors(inner, 1); yield return WalkStraight(inner.Out); inner.Hold = null; OffLift(); }
                if (stop == HomeStop.Warehouse) { for (float w = 0; !warehouseUp && w < 20; w += Time.unscaledDeltaTime) yield return null; CrossIntoWarehouse(); }
                if (stop == HomeStop.Tunnel) CrossIntoStation();
                Sfx("ui_confirmation_002", 0.35f);
            }
            RideLabel(false, 0, false); Hud.SetGameUi(false); garageRide = false;
        }

        /// The cab waits at the garage again.
        void CabHome(BasementView v) { v.CabTo(-v.B.Deep); v.Hold = null; }
    }
}
