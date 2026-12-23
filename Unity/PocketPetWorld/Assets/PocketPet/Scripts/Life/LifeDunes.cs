using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Sandline Dunes: rent a side-by-side, a four-wheeler or the monster truck at
    /// Sandline Rentals ($60 for the day), ride the dunes, catch air. Your own car waits
    /// in the lot. Off-road cars from Row Motors (the Rattler, the Trail pickup) handle
    /// the sand too; street cars bog down.
    public partial class Life
    {
        static readonly Car.Model[] DuneRides =
        {
            new Car.Model { Brand = "Sandline", Name = "Rattler", Kit = "built", Price = 60, TopSpeed = 25, Accel = 9f, Paint = "#E8913A", OffRoad = true, Build = Rides.Rattler },
            new Car.Model { Brand = "Sandline", Name = "Hornet", Kit = "built", Price = 60, TopSpeed = 22, Accel = 10f, Grip = 1.15f, Paint = "#2D6CDF", OffRoad = true, Build = Rides.Hornet },
            new Car.Model { Brand = "Sandline", Name = "Hornet", Kit = "built", Price = 60, TopSpeed = 22, Accel = 10f, Grip = 1.15f, Paint = "#3E9E5C", OffRoad = true, Build = Rides.Hornet },
            new Car.Model { Brand = "Brute", Name = "Monster Truck", Kit = "rgs-monster-truck", Price = 90, TopSpeed = 21, Accel = 7f, Paint = "#D9443A", OffRoad = true },
        };
        public const int RentPrice = 60, DunesPrice = 85000, DunesClean = 1500;

        readonly List<Car> rentals = new List<Car>();
        readonly List<(Vector3 at, float yaw)> rentalHome = new List<(Vector3, float)>();
        Car rentOld;           // your own car while you ride a rental
        bool riding;
        float bestAir;

        void SetUpDunes()
        {
            You.gameObject.AddComponent<SandFeet>();
            Mochi.gameObject.AddComponent<SandFeet>().Pet = Mochi;
            for (int i = 0; i < DuneRides.Length; i++)
            {
                var spec = DuneRides[i];
                if (spec.Build == null && Catalog.Find(spec.Kit) == null) continue;   // its model isn't in the build
                var at = Town.RentalLot + new Vector3(-12 + i * 7.5f, 0, 0);
                var car = Car.Spawn(transform, spec, at, 0, null, spec.Kit == "rgs-monster-truck" ? 2.8f : 2.1f);
                car.Fuel = 100;
                car.SetUpSound();
                car.Running = false;
                car.Bumped += v => { Sfx("ui_error_004", 0.4f); Buzz(); };
                car.Landed += Landed;
                int index = rentals.Count;
                rentals.Add(car);
                rentalHome.Add((at, 0));
                var t = car.gameObject.AddComponent<Thing>();
                t.Id = "rental" + index;
                t.Title = spec.Full + "  ·  Sandline Rentals";
                int price = spec.Price;
                t.Add(new Act
                {
                    Name = "Ride it",
                    Minutes = 0.5f,
                    Anim = "idle",
                    Blocked = s => InCar ? "Get out of your car first" : !s.dunesOwned && s.duneRentDay != s.day && !CanBuy(s, price) ? "Needs $" + price + " for the day" : null,
                    OnDone = l => l.StartRide(index),
                });
                t.Add(new Act { Name = "Check it out", Minutes = 2, Anim = "idle", Line = "Look at this thing.", OnDone = l => l.Toast(spec.Full + ": off-road, tops out near " + Mathf.RoundToInt(spec.TopSpeed * 2.237f) + " mph. $" + price + " for the whole day. Crest a dune fast to catch air!") });
                PlaceRentalThing(index);
            }
            // The counter: buy the whole park.
            var counter = new GameObject("Rental counter");
            counter.transform.SetParent(transform, false);
            counter.transform.position = Town.RentalDoor + new Vector3(0, 0, 1.2f);
            var box = counter.AddComponent<BoxCollider>(); box.center = new Vector3(0, 0.6f, 0); box.size = new Vector3(4.6f, 1.2f, 0.8f);
            var desk = counter.AddComponent<Thing>();
            desk.Id = "dunesdesk"; desk.Title = "Sandline Rentals";
            desk.Stand = Town.RentalDoor; desk.Face = 0;
            desk.Add(new Act { Name = "Ask about the park", Minutes = 3, Anim = "idle", Line = "How's business out here?", OnDone = l => l.Toast(l.Save.dunesOwned ? "Your park. Ride free anytime. The day's take lands at 6 PM: $" + l.Save.dunesLast.ToString("N0") + " last time, $" + l.Save.dunesTotal.ToString("N0") + " all time." : "\"Rides are $60 for the day. The owner wants out, honestly. $85,000 and the whole park is yours: rentals, the lot, the dunes.\"") });
            desk.Add(new Act
            {
                Name = "Buy Sandline Dunes · $85,000",
                Minutes = 20,
                Anim = "pickup",
                Loop = false,
                Blocked = s => s.dunesOwned ? "You own it" : !CanBuy(s, DunesPrice) ? ShortBy(s, DunesPrice) : null,
                OnDone = l => l.BuyDunes(),
            });
        }

        void BuyDunes()
        {
            if (Save.dunesOwned || !CanBuy(Save, DunesPrice)) return;
            PayBusiness(DunesPrice, "Sandline Dunes");
            Save.dunesOwned = true;
            Save.dunesPaidDay = Save.minute >= 18 * 60 ? Save.day : Save.day - 1;
            Sfx("jingle_skill", 0.7f);
            Burst(You.Head, Shapes.Hex("#E8913A"));
            Toast("You own Sandline Dunes! You ride free, the rentals pay out at 6 PM every day" + (Save.dealOn ? ", and it cleans up to $" + DunesClean.ToString("N0") + " of dirty cash a night." : "."));
            for (int i = 0; i < rentals.Count; i++) PlaceRentalThing(i);
        }

        void DunesPayout()
        {
            string dn = DayName(Save.day);
            float weekend = dn == "Saturday" || dn == "Sunday" ? 1.8f : dn == "Friday" ? 1.3f : 1f;
            int riders = Mathf.RoundToInt(UnityEngine.Random.Range(14, 22) * weekend);
            int take = riders * RentPrice - 350;   // staff and fuel
            Save.dunesPaidDay = Save.day;
            Save.dunesLast = take; Save.dunesTotal += take;
            Save.money += take;
            Toast("Sandline Dunes today: " + riders + " riders, +$" + take.ToString("N0") + ".");
        }

        void PlaceRentalThing(int i)
        {
            var car = rentals[i];
            var t = car.GetComponent<Thing>();
            t.Stand = car.DriverDoor;
            t.Face = car.transform.eulerAngles.y + 90;
            var rideAct = t.Get("Ride it");
            if (rideAct != null) rideAct.Name = "Ride it";
            t.Title = car.Spec.Full + (Save.dunesOwned ? "  ·  yours" : Save.duneRentDay == Save.day ? "  ·  rented today" : "  ·  $" + car.Spec.Price + " a day");
        }

        void StartRide(int i)
        {
            if (InCar || riding) return;
            var car = rentals[i];
            if (Save.duneRentDay != Save.day && !Save.dunesOwned)
            {
                Spend(car.Spec.Price, "Sandline Rentals");
                Save.duneRentDay = Save.day;
                Toast("Rented for the day! Ride anything on the lot until midnight. Crest the dunes fast to catch air.");
            }
            rentOld = MyCar;
            MyCar = car;
            riding = true;
            car.Fuel = 100;
            EnterCar();
            if (Save.First("dunes")) Hud.Say("Let's see what this thing can do!", Hud.Gold, 3);
        }

        /// Called from ExitCar when you step off a rental.
        void EndRide()
        {
            var car = MyCar;
            MyCar = rentOld; rentOld = null;
            riding = false;
            int i = rentals.IndexOf(car);
            if (i >= 0) PlaceRentalThing(i);
            SledEnded(car);
            MotoEnded(car);
            JoyrideEnded(car);
            PlaceCarThing();
        }

        void Landed(float air)
        {
            if (!riding && (MyCar == null || !MyCar.Spec.OffRoad)) return;
            if (air < 0.45f) return;
            Sfx("ui_close_002", 0.6f);
            Buzz();
            Save[Need.Fun] += air * 6;
            if (air >= 1.0f)
            {
                bool best = air > Save.duneBestAir;
                if (best) Save.duneBestAir = air;
                Save.duneJumps++;
                string say = air >= 2.2f ? "HUGE air! " : air >= 1.5f ? "Big air! " : "Nice jump! ";
                Hud.Say(say + air.ToString("0.0") + " s" + (best ? "  ·  new best!" : ""), Hud.Gold, 2.5f);
            }
        }

        void DunesTick()
        {
            if (Save.dunesOwned && Save.minute >= 18 * 60 && Save.dunesPaidDay != Save.day) DunesPayout();
            if (MyCar != null && InCar && MyCar.Airborne == false && Dunes.OnSand(MyCar.transform.position) && !MyCar.Spec.OffRoad && Mathf.Abs(MyCar.Speed) > 3 && Save.First("sandcar"))
                Toast("Street cars bog down in sand. Rent a ride at Sandline Rentals, or buy an off-road ride at Row Motors.");
            // Rentals go back on the lot overnight, or when you've left them out there.
            if (riding || rentals.Count == 0) return;
            bool far = (You.transform.position - Dunes.Rentals).sqrMagnitude > 260 * 260;
            bool reset = Save.minute < 2 || far;
            if (!reset) return;
            for (int i = 0; i < rentals.Count; i++)
            {
                var c = rentals[i];
                if ((c.transform.position - rentalHome[i].at).sqrMagnitude < 1) continue;
                c.transform.SetPositionAndRotation(rentalHome[i].at, Quaternion.Euler(0, rentalHome[i].yaw, 0));
                c.Stop();
                PlaceRentalThing(i);
            }
        }

        // ---------- Screenshots ----------

        IEnumerator DuneShots(Func<string, float, IEnumerator> snap)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; }
            Hud.CloseModal();
            if (InCar) ExitCar();
            if (ShopIn != null) ShopIn = null;
            You.ResetAll(); You.Grid = null;
            Save.wanted = 0; Save.day = 6; Save.minute = 15 * 60; Save.money = 80000;
            Rig.Bounds = Town.CamBounds;
            // The rental shack and lot.
            You.Place(Town.RentalDoor + new Vector3(-2, 0, -1), 200);
            Cam(Dunes.Rentals + new Vector3(0, 0, -16), 20, 26, 26);
            yield return snap("203-dunes-rentals", 3.0f);
            // Over the dunes.
            Cam(new Vector3(-330, 4, -200), 250, 20, 42);
            yield return snap("204-dunes-wide", 2.5f);
            // Riding the side-by-side over the sand.
            if (rentals.Count > 0)
            {
                StartRide(0);
                var c = MyCar;
                c.transform.SetPositionAndRotation(new Vector3(-300, Dunes.H(-300, -240), -240), Quaternion.Euler(0, 300, 0));
                Rig.Snap();
                Dash.ShotGas = 1; Dash.ShotSteer = 0;
                for (float t = 0; t < 2.5f; t += Time.deltaTime) yield return null;
                yield return snap("205-dunes-ride", 0.3f);
                Dash.ShotSteer = 0.15f;
                for (float t = 0; t < 4f; t += Time.deltaTime) { if (c.Airborne && c.AirTime > 0.15f) break; yield return null; }
                yield return snap("206-dunes-air", 0.1f);
                Dash.ShotGas = 0; Dash.ShotSteer = 0;
                for (float t = 0; t < 3f && Mathf.Abs(c.Speed) > 1; t += Time.deltaTime) yield return null;
                c.Stop(); Dash.ShotGas = -1;
                ExitCar();
                yield return snap("207-dunes-on-foot", 2.0f);
            }
            // The new cars at Row Motors.
            You.Place(new Vector3(116, 0, -40), 90);
            Cam(new Vector3(124, 0, -41), 90, 28, 22);
            yield return snap("208-row-motors-new", 2.5f);
        }
    }
}
