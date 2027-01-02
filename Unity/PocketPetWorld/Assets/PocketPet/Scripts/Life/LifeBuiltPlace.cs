using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// A home you built is a home like the others: its elevator rides to every story, to the garage you dug under it, down to
    /// the vault everybody shares, the car warehouse and the tunnel, and the vault's stairs bring you back up into it.
    public partial class Life
    {
        /// The lot this home stands on. Null for homes you didn't build.
        HomeLot LotOf(HomePlace h) => h != null && h.Kind == "built" ? HomeLots[h.K] : null;
        static string BuiltKey(int k) => "built" + k;

        /// What you've paid for there is somewhere to live.
        bool BuiltStands(HomePlace h) { var lot = LotOf(h); if (lot == null) return false; var b = Save.builtHomes?.Find(x => x.lot == lot.Key); return b != null && b.owned && b.floors.Count > 0; }
        bool BuiltLiftAt(HomePlace h) { var lot = LotOf(h); return lot?.Plan != null && lot.Plan.Lift != null; }

        /// Outside its front door (or whichever door leads out), and the way in. Without one: the sign by the street.
        bool BuiltDoor(HomeLot lot, out Vector3 stand, out float face)
        {
            var p = lot.Plan; Vector3 W(float x, float z) { var v = lot.At + Quaternion.Euler(0, lot.Yaw, 0) * new Vector3(x, 0, z); v.y = 0; return v; } stand = W(lot.NX * 0.25f - 2, -0.6f); face = lot.Yaw; if (p == null) return true;
            int best = 99; foreach (var g in p.Gaps)
            {
                var kind = HomePlan.Kinds[g.k]; if (g.l != 0 || !kind.Door) continue; int u = Mathf.FloorToInt(g.m * 0.5f); var lo = p.Beside(g.z, g.at, u, 0); var hi = p.Beside(g.z, g.at, u, 1); bool a = p.Mass(0, lo.x, lo.z), b = p.Mass(0, hi.x, hi.z); if (a == b) continue;
                int rank = kind.Key == "front" ? 0 : kind.Key == "double" ? 1 : 2; if (!g.z && b) rank -= 3; if (rank >= best) continue; best = rank; float o = a ? 1 : -1, line = (g.z ? p.X(g.at) : p.Z(g.at)) + o * 1.15f, along = g.m * 0.25f - (g.z ? 0 : p.NX * 0.25f);
                stand = g.z ? W(line, along) : W(along, line); face = lot.Yaw + (g.z ? o > 0 ? 270 : 90 : o > 0 ? 180 : 0);
            }
            return true;
        }

        // ---------- Its garage ----------

        /// The garages in your save, for the plan of every garage there is.
        List<Basement> BuiltGarages()
        {
            var all = new List<Basement>(); if (Save.builtHomes == null) return all;
            foreach (var lot in HomeLots) { var h = Save.builtHomes.Find(b => b.lot == lot.Key); if (h == null || !h.owned || h.ramp == 0) continue; all.Add(GarageUnder(lot, h.ramp, h.lifts != null && h.lifts.Count > 0 ? h.lifts[0] : null, h.garage)); }
            return all;
        }
        Basement GarageUnder(HomeLot lot, int ramp, BuiltLift lift, int look)
        {
            float X(float g) => (g - lot.NX * 0.5f) * HomePlan.Cell; int n = HomeLots.IndexOf(lot); float under = lift == null ? 0 : X(HomePlan.Foot(lift).center.x);
            return Basement.UnderLot(n, BuiltKey(n), lot.Name, lot.At, lot.Yaw, lot.NX * HomePlan.Cell, X(ramp - 1), under, look);
        }

        /// Digs the garage this drawing asks for, fills in the one that was there, and lays the grass round it. Only when it changed.
        void DigHome(HomeLot lot, HomePlan plan)
        {
            string want = plan.Ramp == 0 ? "-" : plan.Ramp + "|" + (plan.Lift == null ? "" : HomePlan.Foot(plan.Lift).center.x.ToString()) + "|" + plan.Garage; if (lot.Dug == want) return; lot.Dug = want; int id = Basement.FirstBuilt + HomeLots.IndexOf(lot);
            if (Basement.Here != null && Basement.Here.Id == id) { Basement.Here = null; ParkingGarage.FootY = 0; } Basement.All.RemoveAll(b => b.Id == id);
            if (lot.Ground != null) PocketPet.Town.LetGo(lot.Ground.gameObject); lot.Ground = new GameObject(lot.Name + " ground").transform; lot.Ground.SetParent(Town.transform, false); Basement dug = null;
            if (plan.Ramp > 0) { dug = GarageUnder(lot, plan.Ramp, plan.Lift, plan.Garage); Basement.All.Add(dug); }
            Town.LotLawn(LotArea(lot), lot.Ground); if (dug != null) { Town.BuiltGarage(dug, lot.Ground); WireBasement(dug); } Reach.Sort(lot.Ground); Meadow.Learn(lot.Ground);
        }
        static Rect LotArea(HomeLot lot) { foreach (var p in PocketPet.Town.HomeLotPlots) if (p.Key == lot.Key) return p.Area; return default; }

        /// After building: a car whose bay moved goes along with it, and one whose garage is gone comes back up to the street.
        void SettleBuiltCars(HomeLot lot)
        {
            int id = Basement.FirstBuilt + HomeLots.IndexOf(lot); var g = Basement.ById(id); var taken = new HashSet<int>(); int next = 0; bool mine = Save.carGarage == id && MyCar != null && !InCar, moved = false;
            int Bay(int was) { if (g == null) return -1; if (g.Valid(was) && taken.Add(was)) return was; while (next < g.Bays.Length && !taken.Add(next)) next++; return next < g.Bays.Length ? next : -1; }
            if (mine) { int bay = Bay(Save.carBay); if (bay >= 0) { Save.carBay = bay; PutOwnCar(g.BaySpot(bay), g.BayYaw(bay)); Save.carGarage = id; } else { Save.carGarage = 0; var at = lot.At + Quaternion.Euler(0, lot.Yaw, 0) * new Vector3(-4, 0, -3.5f); PutOwnCar(at, lot.Yaw + 90); Toast("Your " + CarName(Save.car) + " stands at the curb."); } }
            foreach (var o in Save.fleet) if (o.garage == id) { int bay = Bay(o.bay); moved = true; if (bay >= 0) o.bay = bay; else o.garage = 0; } if (moved) RefreshFleet();
        }

        /// Up from the vault in a car: the lift comes up in the garage, nose to the ramp, and you have the wheel.
        bool OutInBuilt(Car ride)
        {
            var b = Basement.For(Under.Key); if (b == null) return false; int bay = 0; while (bay < b.Bays.Length - 1 && (BayTaken(b, bay) || Save.carGarage == b.Id && Save.carBay == bay && ride != MyCar)) bay++;
            if (Below) ExitVault(b.LiftStand); You.gameObject.SetActive(false); var at = b.BaySpot(bay); ride.transform.SetPositionAndRotation(at, Quaternion.Euler(0, b.BayYaw(bay) + 180, 0)); ride.Stop(); Basement.Here = b; Mochi.Ride(ride.transform); Rig.Snap(); return true;
        }

        // ---------- The elevator ----------

        /// The doors on this story, or the nearest one it stops at.
        HomeLift BuiltLiftOn(HomePlace h, ref int level) { var look = LotOf(h)?.Look; if (look == null) return null; level = Mathf.Clamp(level, 0, HomePlan.Levels - 1); while (level > 0 && look.Lifts[level] == null) level--; return look.Lifts[level]; }

        static readonly string[] StoryNames = { "Ground floor", "2nd story", "3rd story" };

        /// The picture buttons: every story, the garage, the vault, the warehouse, the tunnel.
        void OpenBuiltPad(HomePlace h, HomeStop at, int level)
        {
            if (garageRide || InCar || Building) return; var lot = LotOf(h); var b = Basement.For(h.Key); string police = Save.wanted > 0 ? "Lose the police first" : null, down = DownBlocked(h); var stops = new List<(HomeStop stop, int level, Sprite pic, string title, string sub, string no)>();
            if (lot.Plan.Lift == null) stops.Add((HomeStop.Home, 0, ActIcons.Art("house"), "Up to the house", "Out at the front door", police));
            else for (int l = 0; l < HomePlan.Levels; l++) if (lot.Plan.LiftAt[l]) stops.Add((HomeStop.Home, l, ActIcons.Art(l == 0 ? "house" : l == 1 ? "bed" : "cityscape"), StoryNames[l], l == 0 ? "The way in from the street" : "Up in your home", at == HomeStop.Home ? null : police));
            if (b != null) stops.Add((HomeStop.Garage, 0, ActIcons.Art("automobile"), "Garage", "Your cars and the ramp", null));
            stops.Add((HomeStop.Vault, 0, ActIcons.Art("locked"), "Vault", "Your stash and your safe", down)); if (Save.strongroom) stops.Add((HomeStop.Strong, 0, ActIcons.Art("gem-stone"), "Inner vault", "Cash, gold and everything you built", down)); stops.Add((HomeStop.Warehouse, 0, ActIcons.Art("racing-car"), "Car warehouse", "The whole collection", down ?? (HasWare(WareHall) ? null : "Add it in Home upgrades"))); stops.Add((HomeStop.Tunnel, 0, ActIcons.Art("locomotive"), "Tunnel", "Ride all over the map", down ?? (HasUp(h, UpTunnel) ? null : "Add a stop in Home upgrades")));
            const float w = 300, h0 = 300; int n = stops.Count + 1, row = n > 8 ? 5 : n > 4 && n < 7 ? 3 : Mathf.Min(4, n), rows = (n + row - 1) / row; Hud.OpenModal(h.Name + " · elevator", new Vector2(row * (w + 10) + 70, rows * (h0 + 10) + 120), out var body);
            for (int i = 0; i < n; i++)
            {
                float x = i % row * (w + 10), y = i / row * (h0 + 10); if (i == n - 1) { PicCard(body, x, y, w, h0, ActIcons.Art("building-construction"), "Home upgrades", "What's under this home", "Open", true, false, () => { Hud.CloseModal(); OpenHomeUps(h); }); break; }
                var s = stops[i]; bool here = s.stop == at && (at != HomeStop.Home || s.level == level);
                PicCard(body, x, y, w, h0, s.pic, s.title, s.sub, here ? "You're here" : s.no ?? "Go", !here && s.no == null, here, () => { if (here || garageRide) return; if (s.no != null) { Toast(s.no + ".", true); return; } Hud.CloseModal(); StartCoroutine(RideSafely(HomeRide(b, h, at, h, s.stop, null, level, s.level))); });
            }
        }

        void WireBuiltLifts(HomeLot lot)
        {
            var h = HomeOf(BuiltKey(HomeLots.IndexOf(lot))); for (int l = 0; l < HomePlan.Levels; l++) { var t = lot.Look.Calls[l]; if (t == null) continue; int level = l; Vessel.Things.Add(t); t.Add(new Act { Name = "Take the elevator", Minutes = 0, Door = true, Dial = true, Blocked = s => garageRide ? "Already moving" : null, OnDone = k => k.OpenBuiltPad(h, HomeStop.Home, level) }); }
        }

        /// Into the cab of this story's elevator, doors shut, looking out. Without an elevator: at the front door.
        HomeLift ArriveBuilt(HomePlace h, int level)
        {
            var lot = LotOf(h); var lift = BuiltLiftOn(h, ref level); if (lift == null) { BuiltDoor(lot, out var stand, out float face); ExitVault(stand); You.Place(stand, face + 180); Rig.ShoulderFrom(face + 180); Rig.Snap(); return null; }
            ExitVault(lift.Cab); HomeLift.Aboard = lift; Vessel.Here = lot.Look.V; ParkingGarage.FootY = HomePlan.FloorY(level); return lift;
        }
        void OffLift() { if (HomeLift.Aboard == null) return; HomeLift.Aboard.Hold = null; HomeLift.Aboard = null; }

        /// Up the vault's stairs: out of the elevator on the ground floor, or at the front door.
        void SurfaceBuilt(HomePlace h)
        {
            var lot = LotOf(h); int l = 0; var lift = BuiltLiftOn(h, ref l); Save.underHome = ""; if (lift == null) { ArriveBuilt(h, 0); return; }
            ExitVault(lift.Out); Vessel.Here = lot.Look.V; ParkingGarage.FootY = HomePlan.FloorY(l); You.Place(lift.Out, lift.OutYaw); Rig.ShoulderFrom(lift.OutYaw); Rig.Snap();
        }
    }
}
