using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Getting round Maple International past security: down the escalator to the train, out at a
    /// concourse, or over the footbridge to A. The concourse you're heading for is put together while the
    /// train runs, and the last one you were in is taken down.
    public partial class Life
    {
        Workplace pier, airTrain, airBridge;

        /// What a gate is called: A1 to C8 at home, A1 to A6 everywhere else.
        static string GateName(string airport, int gate) => gate < 0 ? "A" : airport == "" ? "ABC"[gate / 8 % 3].ToString() + (gate % 8 + 1) : "A" + (gate + 1);
        string MyGate => GateName(Save.ticketFrom, Save.ticketGate);

        /// Start putting concourse n together (a piece every few frames, see ConcourseTick).
        void PlanConcourse(int n)
        {
            string wears = MapleGates.AllOf(n) ? MapleGates.Brand + MapleGates.Hex + MapleGates.Trim : ""; if (pier != null && pier.Letter == n && (pier.ConBrand == wears || ShopIn == pier || pier.Unfinished)) return;
            if (pier != null && (ShopIn == pier || towerCab != null && ShopIn == towerCab)) return;
            TakeDown(ref pier);
            pier = Workplace.Build(transform, "concourse" + n, new Vector3(5800, 0, 30));
        }

        /// Concourse n, finished, whatever it takes.
        Workplace Concourse(int n)
        {
            PlanConcourse(n);
            if (pier.Unfinished) { pier.FinishBuilding(); WireConcourse(pier); }
            return pier;
        }

        Workplace TrainStop
        {
            get
            {
                if (airTrain != null) return airTrain;
                airTrain = Workplace.Build(transform, "airtrain", new Vector3(6100, 0, 30));
                airTrain.FinishBuilding();
                airTrain.Train.Leaving = to => { if (to > 0) PlanConcourse(to - 1); };
                return airTrain;
            }
        }

        Workplace Footbridge
        {
            get
            {
                if (airBridge != null) return airBridge;
                airBridge = Workplace.Build(transform, "airbridge", new Vector3(6000, 0, 30));
                airBridge.FinishBuilding();
                airBridge.BridgeDoorA.Add(new Act { Name = "Into the terminal", Door = true, Minutes = 0, OnDone = l => l.WalkInto(l.airHome, l.airHome.BridgeDoorA) });
                airBridge.BridgeDoorB.Add(new Act { Name = "Into Concourse A", Door = true, Minutes = 0, OnDone = l => { var w = l.Concourse(0); l.WalkInto(w, w.BridgeDoorB); } });
                return airBridge;
            }
        }

        void TakeDown(ref Workplace w)
        {
            if (w == null || ShopIn == w) return;
            foreach (var f in w.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null && f.sharedMesh.name == Kit.KitMesh) Destroy(f.sharedMesh);
            PerfLog.Did("took down " + w.Id);
            Destroy(w.gameObject);
            w = null;
            if (!sweeping) { sweeping = true; StartCoroutine(SweepFittings()); }
        }

        /// The place around you changes; you, the camera and the ground under your feet carry on.
        void NowIn(Workplace w)
        {
            airIn = w; ShopIn = w; Hall.In = w;
            You.Grid = w.Grid;
            Rig.Bounds = w.AirBounds;
        }

        /// Through a door: you come out facing away from the one on the other side.
        void WalkInto(Workplace w, Thing door)
        {
            You.ResetAll();
            NowIn(w);
            Hall.FootY = ParkingGarage.FootY = 0;
            // A couple of steps into the room, so the camera behind you isn't inside the doorway.
            Vector3 at = Flat(door.Stand), on = at + Quaternion.Euler(0, door.Face + 180, 0) * Vector3.forward * 2;
            You.Place(w.Grid.Walkable(HouseGrid.ToCell(on)) ? on : at, door.Face + 180);
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Focus = You.transform.position; Rig.Yaw = door.Face + 180;
            Rig.Snap();
            Sfx("ui_open_002", 0.35f);
            if (w == airBridge) PlanConcourse(0);
        }

        void ConcourseTick()
        {
            // Flying home: the concourse you'll land at. Otherwise whichever was asked for.
            if (pier != null && pier.Unfinished && Time.frameCount % 10 == 0) { pier.BuildSome(); if (!pier.Unfinished) WireConcourse(pier); }
            if (Hall.In == null || garageRide) return;
            var w = Hall.In; var me = You.transform.position; var p = new Vector2(me.x, me.z);
            if (w.Stairs != null && Mathf.Abs(Hall.FootY) < 1)
            {
                if (w == airTrain) { if (!w.Train.Moving && w.Stairs.Up.Contains(p)) { StartCoroutine(RideWell(false)); return; } }
                else if (w.Stairs.Down.Contains(p)) { StartCoroutine(RideWell(true)); return; }
            }
            if (w == pier) { if (Time.frameCount % 9 == 0) pier.ConGatesTick(me); GateDoorTick(me); if (Hall.In != w || garageRide) return; }
            // A moving walkway carries you along, whether you walk on it or stand.
            foreach (var (r, dir) in w.Movers)
                if (r.Contains(p) && You.Current == null)
                {
                    var on = me + dir * Time.deltaTime * 1.1f;
                    if (w.Grid.Walkable(HouseGrid.ToCell(on))) You.transform.position = on;
                    break;
                }
        }

        /// The escalator between a station and the hall above it. Both have the same shaft, so halfway
        /// along you pass from one to the other.
        IEnumerator RideWell(bool down)
        {
            garageRide = true;
            You.ResetAll(); You.Drive(Vector3.zero);
            var from = Hall.In; Workplace to;
            if (down) { to = TrainStop; to.Train.At(from.Letter + 1); }
            else to = from.Train.Station == 0 ? airHome : Concourse(from.Train.Station - 1);
            float side = down ? 0.81f : -0.81f, len = Mathf.Sqrt(Workplace.WellRun * Workplace.WellRun + Workplace.WellDrop * Workplace.WellDrop);
            Vector3 On(Workplace w, float t) => Flat(w.Stairs.Top + w.Stairs.Side * side + w.Stairs.Dir * (Workplace.WellRun * t));
            float Facing(Workplace w) { var d = down ? w.Stairs.Dir : -w.Stairs.Dir; return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; }
            void Face(Workplace w) => You.transform.rotation = Quaternion.Slerp(You.transform.rotation, Quaternion.Euler(0, Facing(w), 0), Time.deltaTime * 8);
            IEnumerator Slide(Workplace w, Vector3 a, Vector3 b)
            {
                float far = Mathf.Max((b - a).magnitude, 0.01f);
                for (float d = 0; d < far; d += Time.deltaTime * 1.6f) { You.transform.position = Vector3.Lerp(a, b, d / far); Face(w); yield return null; }
                You.transform.position = b;
            }
            yield return Slide(from, Flat(You.transform.position), On(from, down ? 0 : 1));
            var here = from;
            for (float s = 0; s < 1; s += Time.deltaTime * 2.4f / len)
            {
                if (here == from && s > 0.55f)
                {
                    float turn = Mathf.DeltaAngle(Facing(from), Facing(to));
                    here = to; NowIn(to);
                    You.transform.rotation = Quaternion.Euler(0, Facing(to), 0);
                    Rig.Yaw += turn; You.transform.position = On(to, down ? s : 1 - s);
                    Hall.FootY = ParkingGarage.FootY = Mathf.Lerp(to.Stairs.High, to.Stairs.Low, down ? s : 1 - s);
                    Rig.Focus = You.transform.position; Rig.Snap();
                }
                float t = down ? s : 1 - s;
                You.transform.position = On(here, t); Face(here);
                Hall.FootY = ParkingGarage.FootY = Mathf.Lerp(here.Stairs.High, here.Stairs.Low, t);
                yield return null;
            }
            Hall.FootY = ParkingGarage.FootY = 0;
            var end = On(to, down ? 1 : 0);
            yield return Slide(to, end, end + (down ? to.Stairs.Dir : -to.Stairs.Dir) * 1.7f);
            garageRide = false;
        }

        // ---------- What you can do there ----------

        void WireGates(Workplace w, string where, int first)
        {
            for (int i = 0; i < w.GatePods.Count; i++)
            {
                int g = first + i;
                w.GatePods[i].Add(new Act { Name = "Board the flight", Minutes = 1, Line = "Boarding pass? Here.",
                    Blocked = s => arriving ? "You just landed. Passport control is " + (where == "" ? "back at the terminal: take the train" : "that way") : !s.checkedIn ? "Check in first" : !s.cleared ? "Go through security first" : s.ticketGate != g ? "Your flight boards at Gate " + MyGate : null,
                    OnDone = l => l.Board() });
                w.GatePods[i].Add(new Act { Name = "Ask about the flight", Minutes = 0, OnDone = l => l.Toast(!l.HasTicket ? "No ticket yet. Tap the flight board out front to pick one." : "Flight " + l.FlightCode + " to " + CityOf(l.Save.ticketTo) + " boards at Gate " + l.MyGate + ". Seat " + l.MySeat + ".") });
                if (where == "" && MapleGates.ForRent(g)) w.GatePods[i].Add(new Act { Name = "This gate for your airline", Minutes = 0, Dial = true, Blocked = s => !AirOn ? "You need an airline first. It starts at Eastgate Field" : FieldTier < 2 && !MapleGates.Mine[g] ? "Your field has to grow a size first" : null, OnDone = l => l.GateDial(g) });
            }
        }

        void WireConcourse(Workplace w)
        {
            WireGates(w, "", w.Letter * 8); w.Motion.Rows = BoardRows;
            WireShops(w);
            if (w.TowerDoor != null) w.TowerDoor.Add(new Act { Name = "Tower tour · $" + TowerFee, Door = true, Minutes = 0, Cost = TowerFee, OnDone = l => l.EnterCab() });
            if (w.BridgeDoorB != null) w.BridgeDoorB.Add(new Act { Name = "Walk over the bridge", Door = true, Minutes = 0, OnDone = l => l.WalkInto(l.Footbridge, l.Footbridge.BridgeDoorB) });
        }

        void WireShops(Workplace w)
        {
            Act Eat(string name, int cost, int gain, string line = null) => new Act { Name = name + " · $" + cost, Minutes = 12, Cost = cost, Main = Need.Hunger, Gain = gain, Prop = "plate", Line = line };
            Act Buy(string name, int cost, int gain, string done) => new Act { Name = name + " · $" + cost, Minutes = 4, Cost = cost, Main = Need.Fun, Gain = gain, Anim = "pickup", Loop = false, Done = done };
            // Abroad they cook and stock their own things.
            bool italy = w.Air != null && w.Air.Code == "FCO", sweden = w.Air != null && w.Air.Code == "ARN";
            foreach (var (kind, t) in w.Shops)
                switch (italy ? kind + "-italy" : sweden ? kind + "-sweden" : kind)
                {
                    case "coffee":
                        t.Add(new Act { Name = "Coffee · $6", Minutes = 8, Cost = 6, Main = Need.Energy, Gain = 120, Prop = "mug", Line = "Big one, please." });
                        t.Add(Eat("Croissant", 5, 110)); break;
                    case "coffee-italy": t.Add(new Act { Name = "Espresso · $3", Minutes = 4, Cost = 3, Main = Need.Energy, Gain = 120, Prop = "mug", Line = "Un caffè, per favore." }); t.Add(Eat("Cornetto with cream", 4, 110)); break;
                    case "coffee-sweden": t.Add(new Act { Name = "Kaffe · $4", Minutes = 8, Cost = 4, Main = Need.Energy, Gain = 120, Prop = "mug", Line = "En kopp kaffe, tack." }); t.Add(Eat("Warm cinnamon bun", 5, 120)); break;
                    case "burger-italy": t.Add(Eat("Pasta al pomodoro", 14, 180, "Even the airport pasta is good.")); t.Add(Eat("Focaccia sandwich", 11, 140)); break;
                    case "burger-sweden": t.Add(Eat("Shrimp sandwich", 17, 180, "More shrimp than bread.")); t.Add(Eat("Meatballs and mash", 15, 180)); break;
                    case "maple-italy": t.Add(Buy("Painted ceramic lemon", 22, 80, "It looks real from across the room.")); t.Add(Buy("Silk scarf", 60, 110, "So soft.")); break;
                    case "maple-sweden": t.Add(Buy("Painted wooden horse", 26, 90, "Red, with flowers on its saddle.")); t.Add(Buy("Wool mittens", 32, 90, "Warm already.")); break;
                    case "books-italy": case "books-sweden": t.Add(Buy("Picture postcards", 6, 60, "One for the fridge at home.")); t.Add(new Act { Name = "Flip through a magazine", Minutes = 12, Main = Need.Fun, Gain = 80 }); break;
                    case "burger": t.Add(Eat("Burger and fries", 16, 180, "Airport prices...")); t.Add(Eat("Milkshake", 8, 90)); break;
                    case "noodle": t.Add(Eat("Spicy noodles", 15, 180, "Extra spicy.")); t.Add(Eat("Dumplings", 11, 130)); break;
                    case "taco": t.Add(Eat("Three tacos", 13, 170, "All the salsa.")); t.Add(Eat("Chips and guacamole", 9, 110)); break;
                    case "donut": t.Add(Eat("Glazed donut", 4, 80, "Still warm.")); t.Add(Eat("A dozen to share", 24, 240)); break;
                    case "candy": t.Add(Buy("Bag of sour worms", 9, 70, "Half gone already.")); t.Add(Buy("Giant lollipop", 6, 50, "Bigger than your face.")); break;
                    case "books": t.Add(Buy("Mystery paperback", 14, 90, "Something for the flight.")); t.Add(new Act { Name = "Flip through a magazine", Minutes = 12, Main = Need.Fun, Gain = 80 }); break;
                    case "maple": t.Add(Buy("Maple City hoodie", 55, 110, "Soft. You'll live in it.")); t.Add(Buy("Snow globe", 18, 60, "Tiny tent roofs, tiny snow.")); break;
                    case "toys": t.Add(Buy("Model jet", 28, 110, "It really rolls.")); t.Add(Buy("Plush capybara", 24, 110, "Mochi will be jealous.")); break;
                    case "duty": case "duty-italy": case "duty-sweden": t.Add(Buy("Perfume as a gift", 85, 60, "Gift wrapped. Someone will love it.")); t.Add(Buy("Fancy chocolates", 32, 80, "They may not make it home.")); break;
                    case "spa": t.Add(new Act { Name = "Chair massage · $40", Minutes = 20, Cost = 40, Main = Need.Energy, Gain = 160, Also = new[] { (Need.Fun, 80f) }, Pose = Pose.Sit, Line = "Oh, that's the spot." }); break;
                    case "bar": case "bar-italy": case "bar-sweden": t.Add(new Act { Name = "Have a drink · $12", Minutes = 20, Cost = 12, Main = Need.Fun, Gain = 70, Also = new[] { (Need.Social, 40f) }, Prop = "mug", Line = "Cheers to the trip." }); t.Add(Eat("Bar nuts and olives", 8, 80)); break;
                    case "lounge": case "lounge-italy": case "lounge-sweden":
                        t.Add(new Act { Name = "Relax in the lounge", Minutes = 30, Main = Need.Energy, Gain = 90, Also = new[] { (Need.Hunger, 160f), (Need.Fun, 60f) }, Pose = Pose.Sit,
                            Blocked = s => s.ticketClass >= 1 && s.checkedIn ? null : "Business and First Class passengers only", Line = "Free snacks. Fancy." }); break;
                }
        }
    }
}
