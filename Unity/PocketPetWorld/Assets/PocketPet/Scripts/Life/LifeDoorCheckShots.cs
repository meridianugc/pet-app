using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Does every door let you walk in? A pretend thumb pushes the stick and your sim walks at each
    /// door a bit off its middle, the way a player does, with no taps at all. Going in, keeping the
    /// stick held, coming back out, and still being outside after. OnlyShots "doorcheck" (990-999) does
    /// the airport, the workplaces and the vault; "doorcheck2" every other door in town.
    /// Writes doorcheck-report.txt.
    public partial class Life
    {
        IEnumerator DoorCheckShots(Func<string, float, IEnumerator> snap, string folder, bool town)
        {
            var log = new StringBuilder(); int bad = 0, good = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "doorcheck-report.txt"), log.ToString()); }
            void Check(string what, bool ok) { if (ok) good++; else bad++; Note((ok ? "ok    " : "FAILED ") + what); }
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar();
            SetSpeed(1); Save.money = Mathf.Max(Save.money, 500000); Save.wanted = 0; Save.dealOn = true;
            while (!Careers.IsWorkday(Save.day)) Save.day++;
            // The same step every frame however slow this machine draws, so nobody strides over a doorway.
            Time.captureDeltaTime = 1 / 15f;
            float unit = Hud.Canvas.scaleFactor; var thumb = new Vector2(150 * unit, 150 * unit);

            bool jumped = false, dial = false;
            /// Holds the stick up until you've gone somewhere else (or the time's up).
            IEnumerator Push(float seconds, bool untilThrough)
            {
                jumped = dial = false;
                var last = You.transform.position;
                Hud.Stick.ShotThumb = thumb; yield return null;
                Hud.Stick.ShotThumb = thumb + Vector2.up * (85 * unit);
                Rig.Cam.enabled = false;
                for (float t = 0; t < seconds; t += Time.deltaTime)
                {
                    yield return null;
                    if ((You.transform.position - last).sqrMagnitude > 64 || InCar) jumped = true;
                    last = You.transform.position;
                    if (Hud.Dial != null && !Hud.Dial.Closing) { dial = true; break; }
                    if (jumped && untilThrough) break;
                }
                Rig.Cam.enabled = true;
            }
            void LetGo() => Hud.Stick.ShotThumb = null;

            bool Free(Vector3 p) => You.Grid != null && !You.InTown(p) ? You.Grid.Walkable(HouseGrid.ToCell(p)) : Town.Walkable(p);
            /// A few steps back from the door, off to one side of its middle, looking at it.
            IEnumerator Before(Thing d, float aside)
            {
                LetGo(); Hud.CloseModal(); Hud.CloseMenu(); You.ResetAll();
                var turn = Quaternion.Euler(0, d.Face, 0); var at = d.Stand;
                foreach (var back in new[] { 3f, 2.4f, 1.8f, 1.2f })
                {
                    at = d.Stand + turn * new Vector3(aside, 0, -back);
                    if (Free(at)) break;
                    at = d.Stand + turn * new Vector3(0, 0, -back);
                    if (Free(at)) break;
                }
                You.Place(Flat(at), d.Face);
                Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Focus = at; Rig.Yaw = d.Face; Rig.Snap();
                for (int i = 0; i < 4; i++) yield return null;
                Rig.Yaw = d.Face;
            }
            bool Out(Act a) => IsDoorAct(a) && (a.Name.StartsWith("Go out") || a.Name.StartsWith("Leave") || a.Name.StartsWith("Step out") || a.Name.StartsWith("Up to") || a.Name.StartsWith("Back"));
            Thing WayOut()
            {
                Thing best = null; float d = 200;
                foreach (var t in FindObjectsOfType<Thing>())
                {
                    float away = (Flat(t.Stand) - Flat(You.transform.position)).magnitude;
                    if (away < d && t.Acts.Exists(Out)) { d = away; best = t; }
                }
                return best;
            }

            /// In, keep pushing, turn round, out, keep pushing.
            IEnumerator Both(Thing d, float aside, Vector3 back, string name)
            {
                yield return Before(d, aside);
                yield return Push(3.5f, true);
                if (dial) { LetGo(); Hud.CloseModal(); Check(name + ": walking up opens the floor wheel", true); yield break; }
                if (!jumped) { LetGo(); Check(name + ": walk in from " + aside.ToString("0.0") + " m off the middle, stopped at " + You.transform.position.ToString("0.0") + ", door at " + d.Stand.ToString("0.0"), false); yield break; }
                yield return Push(1.2f, false);
                Check(name + ": in, and still in with the stick held", !jumped && Inside);
                LetGo(); yield return null; Hud.CloseModal();
                if (!Inside) yield break;
                var exit = WayOut();
                if (exit == null) { Check(name + ": has a way out", false); yield break; }
                yield return Before(exit, 0.5f);
                yield return Push(3.5f, true);
                if (!jumped) { Check(name + ": walk back out, stopped at " + You.transform.position.ToString("0.0") + ", door at " + exit.Stand.ToString("0.0"), false); LetGo(); exit.Acts.Find(Out).OnDone(this); yield return null; yield break; }
                bool rightDoor = (Flat(You.transform.position) - Flat(back)).magnitude < 3;
                yield return Push(1.2f, false); LetGo();
                Check(name + ": out by the same door" + (rightDoor ? "" : " (came out at " + You.transform.position.ToString("0.0") + ")") + ", and still out with the stick held", rightDoor && !jumped && !Inside);
                Hud.CloseModal(); yield return null;
            }

            /// The way into a garage under a home: off the street, down the ramp, through the hall and into the elevator,
            /// all with the stick. Its elevator is under the ground, so nobody can walk up to it from above.
            IEnumerator DownRamp(Basement b)
            {
                LetGo(); Hud.CloseModal(); Hud.CloseMenu(); You.ResetAll(); You.Grid = null;
                You.Place(b.World(b.RampX, 0, b.RampA - 4), b.Yaw);
                Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Focus = You.transform.position; Rig.Yaw = b.Yaw; Rig.Snap();
                for (int i = 0; i < 4; i++) yield return null;
                bool above = Basement.Here == null;
                Hud.Stick.ShotThumb = thumb; yield return null; Hud.Stick.ShotThumb = thumb + Vector2.up * (85 * unit); Rig.Cam.enabled = false;
                var way = new List<Vector3> { b.World(b.RampX, 0, b.RampB + 1) }; bool hall = false; float deep = 0, t = 0;
                for (; t < 60 && !Hud.Busy && way.Count > 0; t += Time.deltaTime)
                {
                    var to = Flat(way[0] - You.transform.position);
                    if (to.magnitude < 0.5f)
                    {
                        way.RemoveAt(0);
                        if (way.Count == 0 && !hall) { hall = true; deep = b.Origin.y - ParkingGarage.FootY; way = Basement.Route(You.transform.position, b.LiftStand, ParkingGarage.FootY) ?? way; if (way.Count > 0) way.Add(b.LiftCab); }
                        continue;
                    }
                    Rig.Yaw = Quaternion.LookRotation(to).eulerAngles.y; yield return null;
                }
                Rig.Cam.enabled = true; LetGo(); for (int i = 0; i < 4 && !Hud.Busy; i++) yield return null;
                Check(b.Name + ": down the ramp on foot and into the elevator, " + t.ToString("0") + " s, started above " + above + ", " + deep.ToString("0.0") + " m down in the hall, at " + You.transform.position.ToString("0.0"), above && hall && Mathf.Abs(deep - b.Deep) < 0.1f && Basement.Here == b && Hud.Busy);
                if (b.Id < Basement.FirstId + 2) yield return snap("998-garage-" + b.Id, 1);
                Hud.CloseModal(); You.ResetAll(); You.Place(b.World(b.RampX, 0, b.RampA - 4), b.Yaw); yield return null; yield return null;
            }

            List<Thing> InTownDoors() { var l = new List<Thing>(); foreach (var t in FindObjectsOfType<Thing>()) if (t.Acts.Exists(IsDoorAct) && t.Stand.z < 2000 && You.InTown(t.Stand)) l.Add(t); l.Sort((a, b) => string.CompareOrdinal(a.Title + a.Stand, b.Title + b.Stand)); return l; }
            string Why(Thing d) { foreach (var a in d.Acts) if (IsDoorAct(a) && DoorBlock(d, a) == null) return null; return DoorBlock(d, d.Acts.Find(IsDoorAct)); }

            if (town)
            {
                int n = 0, shut = 0;
                foreach (var b in Basement.All) if (!b.Far) yield return DownRamp(b);
                if (OnlyShots == "rampwalk") { Check(good + " garages walked into, " + bad + " failed", bad == 0); Time.captureDeltaTime = 0; yield break; }
                foreach (var d in InTownDoors())
                {
                    if (d != null && Basement.In(d.transform.position)) continue;       // under the ground: DownRamp has been there
                    if (d == null || d.Id == "terminaldoor" || d.Id.StartsWith("door-")) continue;
                    Save.minute = 13 * 60; Save.wanted = 0; if (Why(d) != null) Save.minute = 22 * 60;
                    string why = Why(d), name = d.Title + " (" + d.Stand.x.ToString("0") + ", " + d.Stand.z.ToString("0") + ")";
                    if (why != null) { shut++; Note("closed " + name + ": " + why); continue; }
                    n++;
                    yield return Both(d, n % 2 == 0 ? 0.6f : -0.6f, d.Stand, name);
                }
                Check(n + " doors in town walked through, " + shut + " closed, " + bad + " failed", bad == 0);
                yield return snap("999-last-door", 1);
                Time.captureDeltaTime = 0; yield break;
            }

            // ----- The airport: every numbered door, and the three on the plaza.
            Save.minute = 13 * 60;
            var air = InTownDoors().FindAll(t => t.Id == "terminaldoor");
            Check("the terminal has 13 doors you can use, found " + air.Count, air.Count == 13);
            int k = 0;
            foreach (var d in air)
            {
                bool look = d.Title.EndsWith("404") || d.Title.EndsWith("406");
                if (look) { yield return Before(d, 1.4f); yield return snap("99" + k++ + "-at-door-" + d.Title.Substring(d.Title.Length - 3), 2); }
                yield return Both(d, look ? 1.4f : -1.5f, d.Stand, d.Title + (d.Face == 0 ? " x " + d.Stand.x : ""));
            }
            // The doors upstairs, from upstairs and from right underneath them.
            var first = air.Find(t => t.Title.EndsWith("404"));
            yield return Before(first, 0); yield return Push(3.5f, true); LetGo(); yield return null;
            var up = airHome.ValetDoors[0];
            yield return Before(up, 0); yield return Push(2.5f, true); LetGo();
            Check("walking under the upstairs doors does nothing", !jumped && Inside);
            Hud.CloseModal(); MyCar.Stop(); MyCar.transform.position = new Vector3(0, 0, -60);
            HallFloor(true); yield return Before(up, 0.8f); yield return Push(3.5f, true); LetGo();
            Check("the upstairs doors take you out to the curb when your car isn't here", jumped && !Inside && (Flat(You.transform.position) - first.Stand).magnitude < 3);
            Hud.CloseModal();
            // Over the bridge to Concourse A, and back.
            IEnumerator Step(string what, Func<Thing> door, Func<bool> there)
            {
                yield return Before(door(), 0.8f); yield return Push(3.5f, true);
                // An elevator takes its time: let the whole ride play, or it ends in the middle of the next check.
                bool ride = garageRide; if (ride) { LetGo(); for (float t = 0; t < 60 && garageRide; t += Time.deltaTime) yield return null; yield return null; }
                bool ok = ride ? !garageRide && there() : jumped && there(); if (ok && !ride) { yield return Push(1.2f, false); ok = !jumped && there(); }
                LetGo(); Check(what + ", at " + You.transform.position.ToString("0.0"), ok); Hud.CloseModal(); yield return null;
            }
            Save.cleared = true;       // past security, where the bridge is
            EnterTerminal(airHome, airHome.Entry, 0); yield return null;
            yield return Step("great hall to the footbridge", () => airHome.BridgeDoorA, () => ShopIn == airBridge);
            WalkInto(Footbridge, Footbridge.BridgeDoorA);
            yield return Step("footbridge to Concourse A", () => airBridge.BridgeDoorB, () => ShopIn == pier && pier != null);
            { var a = Concourse(0); WalkInto(a, a.BridgeDoorB); }
            yield return snap("99" + k++ + "-out-of-the-bridge-doors", 2);
            WalkInto(airHome, airHome.BridgeDoorA); yield return snap("99" + k++ + "-off-the-bridge-into-the-hall", 2);
            { var a = Concourse(0); WalkInto(a, a.BridgeDoorB); yield return null; }
            yield return Step("Concourse A to the footbridge", () => pier.BridgeDoorB, () => ShopIn == airBridge);
            WalkInto(Footbridge, Footbridge.BridgeDoorA);
            yield return Step("footbridge to the great hall", () => airBridge.BridgeDoorA, () => ShopIn == airHall);
            { var c = Concourse(2); NowIn(c); yield return null; }
            yield return Step("Concourse C to the tower", () => pier.TowerDoor, () => ShopIn == towerCab && towerCab != null);
            if (ShopIn == towerCab && towerCab != null) yield return Step("tower back to Concourse C", () => towerCab.CabLift, () => ShopIn == pier);
            LeaveTerminal(); yield return null;

            // ----- Workplaces: as a visitor, then as somebody who works there.
            Save.career = "";
            foreach (var c in Careers.All)
            {
                if (c.Id == "army" || c.Id == "business") continue;
                var d = InTownDoors().Find(t => t.Id == "door-" + c.Id);
                yield return Both(d, 0.7f, d.Stand, c.Short + " as a visitor");
            }
            {
                var d = InTownDoors().Find(t => t.Id == "door-chef");
                yield return Before(d, 0.5f); yield return Push(3.5f, true); LetGo(); yield return null;
                Check("visiting the kitchen: the stove is for staff, the boss will talk", visitJob == "chef" && PowerBlock(ShopIn.St["stove"]) != null && PowerBlock(ShopIn.Boss) == null);
                yield return snap("99" + k++ + "-visiting-the-kitchen", 1.5f);
                Save.career = "chef"; Save.minute = 10 * 60; Save.endedDay = -1; Save.hiredDay = Save.day; doorScan = 0; Hud.CloseModal(); You.ResetAll();
                for (int i = 0; i < 5; i++) yield return null;
                Check("hired while you're standing there: you're at work", AtWork && ShopIn == null && visitJob == null);
                LeaveOffice(); yield return null;
                yield return Before(d, -0.5f); yield return Push(3.5f, true); LetGo(); yield return null;
                Check("walking in to your own job starts work", AtWork); Hud.CloseModal(); LeaveOffice(); Save.career = "";
            }

            // ----- Vault doors stay shut until you open them yourself. Stairs down to a garage aren't a door.
            foreach (var t in FindObjectsOfType<Thing>())
                foreach (var a in t.Acts)
                    if (IsDoorAct(a) && !t.Title.StartsWith("Stairs") && (a.Name.ToLower().Contains("vault") || a.Name.ToLower().Contains("tunnel") || a.Name.ToLower().Contains("safe"))) Check("vault door " + t.Title + " must not be walk-in: " + a.Name, false);
            Save.garage = Mathf.Max(Save.garage, 2);
            if (garageDoorThing != null)
            {
                You.Grid = Home.Grid; yield return Before(garageDoorThing, 0); yield return Push(3, true); LetGo();
                Check("walking at the garage door doesn't take you down to the vault", !jumped);
            }
            if (Vault != null && Vault.TunnelDoor != null) Check("the vault's tunnel door waits for you", !Vault.TunnelDoor.Acts.Exists(IsDoorAct));
            Check(good + " checks passed, " + bad + " failed", bad == 0);
            Time.captureDeltaTime = 0;
        }
    }
}
