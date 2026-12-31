using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Maple International up close: down any jet bridge and into the plane that's standing there, down the steps to the ramp and
    /// up again, the real planes for the stands you're near, and the gates you rent for your own airline.
    public partial class Life
    {
        // ---------- Which gates are yours ----------

        float mapleDue; readonly List<NearStand> nearStands = new List<NearStand>(); const int MostNear = 3; const float StandIn = 125, StandOut = 165;
        class NearStand { public MapleGates.Stand St; public readonly List<Rect> Solids = new List<Rect>(); public Thing Up; public FolkGroup Folk; }

        /// The stand she's parked at, if it's one of the gates you rent.
        static MapleGates.Stand DockOf(OwnedPlane p)
        {
            if (p == null || p.gate <= 0 || !string.IsNullOrEmpty(p.land)) return null; var s = MapleGates.Of(p.gate - 1); return s != null && Flat(s.Spot(p.Spec) - p.At).magnitude < 3 ? s : null;
        }

        void GatesFromSave()
        {
            var a = Save.airline; for (int g = 0; g < MapleGates.Count; g++) { MapleGates.Mine[g] = false; MapleGates.Home[g] = null; } if (a == null) return;
            foreach (int g in a.gates) if (g >= 0 && g < MapleGates.Count) MapleGates.Mine[g] = true; MapleGates.Brand = AirName; MapleGates.Hex = a.hex; MapleGates.Trim = a.trim;
            // She's at the gate, or the stand's empty until she's back.
            foreach (var p in Save.planes) if (p.gate > 0 && MapleGates.Mine[p.gate - 1] && p.shopDay <= Save.day && !AirAway(p) && (flight == null || flight.Own != p) && DockOf(p) != null) MapleGates.Home[p.gate - 1] = p;
            // Nobody's flight leaves from a gate that's yours or stands empty.
            if (Save.checkedIn && Save.abroad == "" && Save.ticketGate >= 0 && !boarded && !flying && !LineGate(Save.ticketGate)) { Save.ticketGate = SomeGate(); if (HasTicket) Toast("Gate change: your flight now boards at Gate " + MyGate + "."); }
        }
        static bool LineGate(int g) => g < MapleGates.Count && !MapleGates.Mine[g] && MapleGates.Spec(g) != null;
        static int SomeGate() { for (int i = 0; i < 200; i++) { int g = UnityEngine.Random.Range(0, MapleGates.Count); if (LineGate(g)) return g; } return 0; }

        void MapleTick()
        {
            if (Town == null || Time.unscaledTime < mapleDue) return; mapleDue = Time.unscaledTime + 0.4f; GatesFromSave(); if (Abroad.Here != null || MapleGates.Stands.Count == 0 || shift != null) { while (nearStands.Count > 0) FarAgain(nearStands[0]); return; }
            foreach (var st in MapleGates.Stands) if (st.Shown != PocketPet.Town.GateKey(st)) { var was = nearStands.Find(n => n.St == st); if (was != null) FarAgain(was); Town.DressGate(st); return; }
            bool air = InPlane && flyer != null, out1 = !Inside && !InCabin || InCabin && ShopIn == null; var me = air ? flyer.Pos : InCar && MyCar != null ? MyCar.transform.position : You.transform.position; if (air && me.y > 90) out1 = false;
            for (int i = nearStands.Count - 1; i >= 0; i--) if (!out1 || nearStands[i].St.Root == null || !nearStands[i].St.Root.gameObject.activeSelf || Flat(Middle(nearStands[i].St) - me).magnitude > StandOut) { FarAgain(nearStands[i]); return; }
            if (!out1) return; MapleGates.Stand best = null; float low = StandIn; foreach (var st in MapleGates.Stands) { if (st.Root == null || !st.Root.gameObject.activeSelf || nearStands.Exists(n => n.St == st)) continue; float d = Flat(Middle(st) - me).magnitude; if (d < low) { low = d; best = st; } }
            if (best == null) return; if (nearStands.Count >= MostNear) { NearStand last = null; float far = low + 14; foreach (var n in nearStands) { float d = Flat(Middle(n.St) - me).magnitude; if (d > far) { far = d; last = n; } } if (last != null) FarAgain(last); return; }
            CloseUp(best);
        }
        static Vector3 Middle(MapleGates.Stand st) => st.Wall + Quaternion.Euler(0, st.Yaw, 0) * new Vector3(0, 0, -22);

        void CloseUp(MapleGates.Stand st)
        {
            var n = new NearStand { St = st }; nearStands.Add(n); Town.NearGate(st, r => { Town.Solids.Add(r); Car.Solids.Add(r); n.Solids.Add(r); }, fieldClear != null ? fieldClear : fieldClear = PocketPet.Town.SeeThrough(new Color(0.72f, 0.84f, 0.90f, 0.13f)), true); if (st.Far != null) st.Far.gameObject.SetActive(false); n.Folk = AddFolk(st.Near, PocketPet.Town.GateCrew(st));
            if (st.Gate < 0 || st.S == null) return; int g = st.Gate; var (foot, up) = st.Steps; bool mine = MapleGates.Home[g] != null; n.Up = MtnSpot("gateup" + g, "Gate " + st.Label, foot - up * 0.4f, Quaternion.LookRotation(up).eulerAngles.y, V3(1.4f, 2.2f, 1.2f)); n.Up.Add(new Act { Name = "Up to Gate " + st.Label, Minutes = 0, Door = !mine, Dial = true, OnDone = l => l.UpTheBridge(g) });
        }

        void FarAgain(NearStand n)
        {
            nearStands.Remove(n); foreach (var r in n.Solids) { Town.Solids.Remove(r); while (Car.Solids.Remove(r)) { } } DropFolk(n.Folk); if (n.Up != null) Destroy(n.Up.gameObject); if (n.St.Near != null) FreePlane(n.St.Near); n.St.Near = null; if (n.St.Far != null) n.St.Far.gameObject.SetActive(true);
        }

        // ---------- Down the bridge ----------

        Stood gateStood;
        /// The plane behind the gate you're walking up to, so its insides are ready when you get there.
        Stood GateReady(Vector3 me)
        {
            if (pier == null || ShopIn != pier || pier.Unfinished) { gateStood = null; return null; } Workplace.ConGate best = null; float low = 15; foreach (var c in pier.ConGatesOf) { if (c.Shut || c.Plane == null) continue; float d = Flat(c.Door - me).magnitude; if (d < low) { low = d; best = c; } }
            if (best == null) { gateStood = null; return null; } if (gateStood != null && gateStood.Con == best && gateStood.S == best.S && gateStood.T == best.Plane) return gateStood; return gateStood = AtTheGate(best);
        }
        static Stood AtTheGate(Workplace.ConGate c) => new Stood { S = c.S, Own = MapleGates.Mine[c.G] ? MapleGates.Home[c.G] : null, Wear = MapleGates.Paint(c.G), Con = c, At = c.At, Yaw = c.Yaw, T = c.Plane };

        /// Walking into an open gate takes you down its bridge; at your own flight's gate they scan your pass first.
        void GateDoorTick(Vector3 me)
        {
            if (pier == null || Hall.In != pier || pier.Unfinished || inCabin != null || veil > 0 || Hud.Busy || You.Current != null || Hud.Stick == null || Hud.Stick.Value.sqrMagnitude < 0.01f) return; float heading = Rig.Yaw + Mathf.Atan2(Hud.Stick.Value.x, Hud.Stick.Value.y) * Mathf.Rad2Deg;
            foreach (var c in pier.ConGatesOf)
            {
                if (c.Shut || Mathf.Abs(me.x - c.Door.x) > 0.95f) continue; float to = (c.Door.z - me.z) * c.Dir; if (to > 0.75f || to < -1 || Mathf.Abs(Mathf.DeltaAngle(heading, c.Dir > 0 ? 0 : 180)) > 55) continue;
                if (Save.checkedIn && Save.cleared && !arriving && Save.ticketGate == c.G && LineGate(c.G)) { Hud.Say("Boarding pass? Here.", Hud.Mint, 2.5f); Board(); return; }
                DownTheBridge(c, false); return;
            }
        }

        /// low: from the foot of the steps instead of from the hall.
        void DownTheBridge(Workplace.ConGate c, bool low)
        {
            float look = Rig.Yaw, pitch = Rig.Eyes ? Rig.Pitch : 0; var me = You.transform.position; var st = GateReady(c.Door); if (st == null || st.Con != c) st = gateStood = AtTheGate(c); StepAboard(st); var o = inCabin; if (o == null || o.St != st) return;
            c.Way.Strips(o.C); var way = c.Way; if (low) { o.Me = way.Foot; o.Yaw = 180; } else { var at = o.Ship.transform.InverseTransformPoint(me); o.Me = new Vector3(Mathf.Clamp(at.x, way.X - 0.6f, way.X + 0.6f), way.Top, Mathf.Clamp(at.z, way.Wall + 0.05f, way.Wall + 0.8f)); o.Yaw = Mathf.DeltaAngle(st.Yaw, look); o.Pitch = Mathf.Clamp(pitch, -30, 30); }
            o.Eye = o.Me.y + o.C.Tall; o.Way = way; AirSounds.Cabin(false);
        }

        /// In the bridge or in the plane: the air sounds different past her door, and somebody says hello.
        void BridgeTick(CabinVisit o)
        {
            if (o.Way == null) return; bool aboard = o.Way.Aboard(o.Me); if (aboard == o.Aboard) return; o.Aboard = aboard; AirSounds.Cabin(aboard); if (!aboard || o.Met) return; o.Met = true; var st = o.St; Hud.Say(st.Own != null ? "\"Morning, boss. She's all yours.\"" : Pick("\"Welcome aboard. Have a look around.\"", "\"Come in, come in. We don't leave for a while.\"", "\"Hi there. Mind the step.\"", "\"Cockpit's open if you want to see it.\""), Hud.Mint, 3.2f);
        }

        /// The visit is over: the plane behind the glass is just a plane again.
        Stood OffTheBridge() { var o = inCabin; var st = o.St; TripLeft(st); DropSeats(); CabinOver(); FreePlane(o.Ship.transform); if (st.T != null) st.T.gameObject.SetActive(true); gateStood = null; return st; }

        void BackToTheHall()
        {
            var o = inCabin; if (o == null || o.Way == null || pier == null) return; float x = o.Ship.transform.TransformPoint(o.Me).x, look = o.St.Yaw + o.Yaw; var c = o.St.Con; OffTheBridge(); var foot = new Vector3(Mathf.Clamp(x, c.Door.x - 0.7f, c.Door.x + 0.7f), 0, c.Door.z - c.Dir * 0.75f); if (!pier.Grid.Walkable(HouseGrid.ToCell(foot))) foot = new Vector3(c.Door.x, 0, c.Door.z - c.Dir * 0.75f);
            You.gameObject.SetActive(true); You.Grid = pier.Grid; You.Place(foot, look); doorLastPos = foot; Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Bounds = pier.AirBounds; Rig.Focus = foot; Rig.Yaw = look; Rig.Pitch = 8; Rig.Distance = 8; Rig.ShoulderFrom(look); Rig.Snap();
        }

        /// Down the steps and out under the wings, where it's loud.
        void ToTheRamp()
        {
            var o = inCabin; if (o == null || o.Way == null || veilTo > 0) return; int g = o.St.Con.G; var s = MapleGates.Of(g); if (s == null) return; Through(() =>
            {
                if (inCabin != o) return; OffTheBridge(); OutOnTheRamp(s);
            }, () => s.Near != null || !s.Root.gameObject.activeSelf);
        }
        void OutOnTheRamp(MapleGates.Stand s)
        {
            LeaveTheHalls(); var (foot, up) = s.Steps; var at = foot - up * 1.4f; float yaw = Quaternion.LookRotation(-up).eulerAngles.y; You.gameObject.SetActive(true); You.Place(at, yaw); doorLastPos = at; Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Focus = at; Rig.Yaw = yaw; Rig.Pitch = 10; Rig.Distance = 8; Rig.ShoulderFrom(yaw); Rig.Snap(); mapleDue = 0; stoodDue = 0;
        }
        void LeaveTheHalls() { ShopIn = airIn = null; Hall.In = null; Hall.FootY = ParkingGarage.FootY = 0; You.ResetAll(); You.Grid = null; MochiAway = false; Rig.Bounds = Town.CamBounds; }

        /// From the ramp, up the steps and into the bridge.
        void UpTheBridge(int g)
        {
            if (inCabin != null || veilTo > 0 || InCar) return; bool there = false; You.ResetAll(); garageRide = true; Through(() => PlanConcourse(g / 8), () =>
            {
                if (there) return true; if (pier == null || pier.Letter != g / 8) PlanConcourse(g / 8); if (pier.Unfinished) { pier.BuildSome(); if (pier.Unfinished) return false; WireConcourse(pier); } there = true; garageRide = false; var c = pier.ConGatesOf[g % 8]; NowIn(pier); Hall.FootY = ParkingGarage.FootY = 0; MochiAway = true;
                if (c.Shut) { var (at, yaw) = pier.GateStand(g % 8); EnterTerminal(pier, at, yaw); } else { You.Place(new Vector3(c.Door.x, 0, c.Door.z - c.Dir * 0.75f), c.Dir > 0 ? 0 : 180); DownTheBridge(c, true); } return true;
            });
        }

        /// The key's in your hand and she's yours: from here on it's the real one, out on the field.
        void OutToFly()
        {
            var o = inCabin; if (o == null || o.St.Con == null || veilTo > 0) return; var p = o.St.Own; bool there = false; Through(() =>
            {
                if (inCabin != o) return; OffTheBridge(); var s = MapleGates.Of(p.gate - 1); LeaveTheHalls(); var (foot, up) = s.Steps; You.gameObject.SetActive(true); You.Place(foot - up, 0); PlanStood(); var st = stood.Find(x => x.Own == p); if (st == null) return; StepAboard(st); Buckle();
            }, () => { if (there) return true; there = true; if (inCabin != null && inCabin.Pit && inCabin.St.Own == p) StartUp(); return true; });
        }

        // ---------- Off the gate and back on it ----------

        bool pushedBack;
        /// Before she can go anywhere a tug has to push her out: to the taxiway, or have it take you all the way.
        bool FromTheGate(Stood st)
        {
            if (pushedBack || trip != null && trip.Crew) return false; var s = DockOf(st.Own); if (s == null || Flat(st.At - s.Spot(st.S)).magnitude > 3) return false;
            void Go(bool all) => Through(() => { var o = inCabin; if (o == null || o.St != st) return; if (!all) { var (at, yaw) = OnTheLane(s); Unstand(st); st.At = at; st.Yaw = yaw; o.Ship.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); } pushedBack = true; TakeControls(); pushedBack = false; if (all && InPlane) ToTheRunway(); if (InPlane && !all) Hud.Say("Pushed back. Right along the lane and north for runway 9.", Hud.Mint, 5); }, () => !InPlane || flyAir == null || flyAir.Ready);
            Hud.OpenDial("Gate " + s.Label, new List<RadialDial.Item>
            {
                new RadialDial.Item { Label = "Push back", Sub = "The tug lets go of you on the lane. You taxi out yourself.", Icon = "delivery-truck", Pick = () => Go(false) },
                new RadialDial.Item { Label = "To the runway", Sub = "Straight to the numbers, lined up and ready.", Icon = "airplane-departure", Pick = () => Go(true) },
            }, new RadialDial.Options { Icon = "airplane", Confirm = false }); return true;
        }

        /// The taxi lane behind a stand, facing west.
        static (Vector3 at, float yaw) OnTheLane(MapleGates.Stand s)
        {
            if (s.Yaw == 90) return (new Vector3(LaneWest, 0, s.Wall.z), 0); if (s.Yaw == 270) return (new Vector3(LaneEast, 0, s.Wall.z), 0); return (new Vector3(s.Wall.x, 0, s.Wall.z < 1000 ? 937 : 1083), 270);
        }
        const float LaneWest = -48, LaneEast = 648, LaneNorth = 1170;

        /// Shut down close to a gate of yours: the tug puts her nose to the glass.
        void ToTheGate(Stood st)
        {
            var p = st?.Own; if (p == null || p.gate <= 0 || inCabin == null || Abroad.Here != null || DockOf(p) != null) return; var s = MapleGates.Of(p.gate - 1); if (s == null || Flat(Middle(s) - st.At).magnitude > 75) return; Through(() =>
            {
                var o = inCabin; if (o == null || o.St != st || InPlane) return; Unstand(st); p.At = st.At = s.Spot(st.S); p.yaw = st.Yaw = s.Yaw; o.Ship.transform.SetPositionAndRotation(st.At, Quaternion.Euler(0, st.Yaw, 0)); stoodFor = null; Stand(st); if (st.T != null) st.T.gameObject.SetActive(false); mapleDue = 0;
            }); Hud.Say("Welcome to Gate " + s.Label + ".", Hud.Mint, 3);
        }

        // ---------- Renting ----------

        void GateDial(int g)
        {
            var a = Save.airline; string name = MapleGates.Name(g); int rent = Airline.GateRent(g); var items = new List<RadialDial.Item>(); bool mine = MapleGates.Mine[g];
            if (!mine)
            {
                items.Add(new RadialDial.Item { Label = "Rent Gate " + name, Icon = "key", Tag = "$" + rent.ToString("N0") + " a day", Sub = "Your colors on the walls, two more routes on the map, and more people on every flight from here.", Enabled = Funds >= rent, Pick = () =>
                {
                    if (Funds < rent || MapleGates.Mine[g]) return; Spend(rent, "Gate " + name); a.gates.Add(g); GatesFromSave(); mapleDue = 0; Sfx("ui_confirmation_002", 0.5f); Hud.Say("Gate " + name + " is " + AirName + "'s now.", Hud.Gold, 4); if (MapleGates.AllOf(g / 8)) Notify("concourse" + g / 8, "Maple International", "Every gate on Concourse " + "ABC"[g / 8] + " is yours. Next time you walk in, the whole hall wears your colors.", null, null, 6); if (!Shooting) Save.Write();
                } });
                Hud.OpenDial("Gate " + name, items, new RadialDial.Options { Icon = "airplane", Text = "The first day comes out of your pocket. After that the airline pays.", Confirm = true }); return;
            }
            foreach (var plane in Save.planes)
            {
                var p = plane; if (p.find > 0 && !Airframe_Flies(p) || items.Count >= 6) continue; bool here = p.gate == g + 1; string no = MapleGates.NoFit(p.Spec, g) ?? (BaseOf(p) != "MPL" ? "She isn't at Maple right now." : AirAway(p) ? "She's out on a trip." : null);
                items.Add(new RadialDial.Item { Label = here ? p.Spec.Name + " lives here" : p.Spec.Name, Icon = "airplane", Tag = p.tail, Swatch = Shapes.Hex(p.fin), Current = here, Enabled = here || no == null, Sub = here ? "Send her back to her old stand." : no ?? (p.gate > 0 ? "Move her over from Gate " + MapleGates.Name(p.gate - 1) + "." : "She parks here from now on, nose to the glass."), Pick = () => { if (here) SendOff(p); else GiveGate(p, g); } });
            }
            items.Add(new RadialDial.Item { Label = "Give it up", Icon = "door", Sub = "The airport takes it back. No more rent.", Pick = () => { DropGateOf(g); Hud.Say("Gate " + name + " goes back to the airport.", Hud.Mint, 3); } });
            Hud.OpenDial("Gate " + name, items, new RadialDial.Options { Icon = "airplane", Text = "$" + rent.ToString("N0") + " a day, from the airline.", Confirm = true });
        }
        static bool Airframe_Flies(OwnedPlane p) => p.find == 0 || p.Spec != null;

        void GiveGate(OwnedPlane p, int g)
        {
            if (MapleGates.NoFit(p.Spec, g) != null || BaseOf(p) != "MPL" || AirAway(p)) return; foreach (var o in Save.planes) if (o != p && o.gate == g + 1) SendOff(o); p.gate = g + 1; Rehome(p); Sfx("ui_confirmation_002", 0.4f); Hud.Say("The " + p.Spec.Name + " lives at Gate " + MapleGates.Name(g) + " now.", Hud.Mint, 3.5f); if (!Shooting) Save.Write();
        }
        /// Back to the stand she had before.
        void SendOff(OwnedPlane p) { bool at = DockOf(p) != null; p.gate = 0; if (at) Rehome(p); if (!Shooting) Save.Write(); }
        void Rehome(OwnedPlane p)
        {
            if (flight != null && flight.Own == p || inCabin != null && inCabin.St.Own == p) return; var st = stood.Find(s => s.Own == p); if (st != null) Unstand(st); var to = HomeOf(p); p.At = to.at; p.yaw = to.yaw; if (st != null) { st.At = p.At; st.Yaw = p.yaw; } stoodFor = null; GatesFromSave(); mapleDue = 0; stoodDue = 0;
        }
        void DropGateOf(int g) { Save.airline.gates.Remove(g); foreach (var p in Save.planes) if (p.gate == g + 1) SendOff(p); GatesFromSave(); mapleDue = 0; if (!Shooting) Save.Write(); }
    }
}
