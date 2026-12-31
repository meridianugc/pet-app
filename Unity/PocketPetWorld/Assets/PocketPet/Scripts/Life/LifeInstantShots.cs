using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketPet
{
    /// Test tour "instant" (pictures 3900-3912): whatever you pick starts the moment you're close enough, the first time and
    /// every time, and no white card ever comes up at the bottom before, during or after it. Report: instant-report.txt.
    public partial class Life
    {
        IEnumerator InstantShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0; string white = "";
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "instant-report.txt"), log.ToString()); }
            void Check(string what, bool ok, string more = "") { if (!ok) bad++; Note((ok ? "PASS  " : "FAIL  ") + what + (more == "" ? "" : "  (" + more + ")")); }
            // Anything big and white in the lower half of the screen, outside the map and full pages.
            void LookForWhite()
            {
                var c = new Vector3[4];
                foreach (var g in Hud.Canvas.GetComponentsInChildren<Image>())
                {
                    if (g.GetComponentInParent<Mask>() != null || g.GetComponentInParent<RectMask2D>() != null) continue;      // the map
                    var k = g.color; if (k.a < 0.6f || k.r < 0.85f || k.g < 0.85f || k.b < 0.85f || g.canvasRenderer.GetAlpha() < 0.1f) continue;
                    g.rectTransform.GetWorldCorners(c); float w = (c[2].x - c[0].x) / Hud.Canvas.scaleFactor, h = (c[2].y - c[0].y) / Hud.Canvas.scaleFactor;
                    if (w > 120 && h > 34 && (c[0].y + c[2].y) / 2 < Screen.height * 0.5f && !white.Contains(g.name)) white += g.transform.parent.name + "/" + g.name + " " + w.ToString("0") + "x" + h.ToString("0") + "; ";
                }
            }
            IEnumerator Frames(int n) { for (int i = 0; i < n; i++) { yield return null; LookForWhite(); } }
            IEnumerator Still(string name) { Time.timeScale = 0; yield return snap(name, 0.3f); Time.timeScale = 1; }
            IEnumerator Stand(Vector3 at, float yaw)
            {
                Hud.Stick.ShotThumb = null; Hud.CloseModal(); Hud.CloseMenu(); You.ResetAll(); You.Place(at, yaw); crouched = gunOut = knifeOut = false;
                Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.ShoulderFrom(yaw); Rig.ShoulderPitch = 12; Rig.Snap(); yield return Frames(12); Rig.Yaw = yaw; Rig.ShoulderPitch = 12; Rig.Snap(); yield return Frames(10);
            }
            IEnumerator TapMain() { var e = new PointerEventData(EventSystem.current) { pointerId = -1, position = RectTransformUtility.WorldToScreenPoint(null, mainImg.rectTransform.TransformPoint(mainImg.rectTransform.rect.center)) }; mainPress.OnPointerDown(e); yield return null; mainPress.OnPointerUp(e); }
            static float YawTo(Vector3 from, Vector3 to) { var d = to - from; return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; }
            int took = 0;
            /// Frames (30 to a second) until it's true.
            IEnumerator Until(Func<bool> done, int most) { for (took = 0; took < most && !done(); took++) { yield return null; LookForWhite(); } }

            Time.captureDeltaTime = 1 / 30f; Save.minute = 10.5f * 60; Save.money = 500000; Save.wanted = 0; Save.dealOn = true; Save.hp = 100; for (int i = 0; i < 6; i++) Save.needs[i] = 60; SetSpeed(1);

            // ---------- Your car, the first time ----------
            if (!Save.carClaimed) { Save.carClaimed = true; if (bow != null) Destroy(bow); RefreshCarActs(); }
            var car = MyCar.transform; var beside = carThing.Stand + (carThing.Stand - car.position).normalized * 1.9f; beside.y = 0;
            for (int go = 1; go <= 2; go++)
            {
                yield return Stand(beside, YawTo(beside, car.position)); Note("INFO  by the car: " + offer?.Say + ", " + Flat(carThing.Stand - You.transform.position).magnitude.ToString("0.0") + " m from the door");
                if (go == 1) yield return Still("3900-by-the-car");
                Check("the button is about the car", reachNow == carThing, reachNow == null ? "nothing" : reachNow.Title); yield return TapMain(); yield return Until(() => InCar, 150); Check("driving, try " + go + ": straight in", InCar && took <= 10, took + " frames"); if (go == 1) yield return Still("3901-in-the-car");
                if (InCar) ExitCar(); yield return Frames(20);
            }
            // From further off: over to it, and in as soon as it's in reach.
            var off = carThing.Stand + (carThing.Stand - car.position).normalized * 7; off.y = 0; yield return Stand(off, YawTo(off, car.position)); You.Use(carThing, carThing.Get("Drive")); yield return Frames(12); yield return Still("3902-walking-over"); yield return Until(() => InCar, 300); Check("from 7 m off: walks over and gets in", InCar, took + 12 + " frames"); if (InCar) ExitCar(); yield return Frames(20);
            // Called off half way, and picked again.
            yield return Stand(off, YawTo(off, car.position)); You.Use(carThing, carThing.Get("Drive")); yield return Frames(6); You.CancelAll(); yield return Frames(4); Check("called off: you stay out", !InCar && You.Current == null); yield return Stand(beside, YawTo(beside, car.position)); yield return TapMain(); yield return Until(() => InCar, 150); Check("picked again: straight in", InCar && took <= 10, took + " frames"); if (InCar) ExitCar(); yield return Frames(20);

            // ---------- Everything in the house, from a couple of steps away ----------
            You.Grid = null; int tried = 0, late = 0; string slow = "";
            Vector3? Spot(Thing t)
            {
                for (float r = 2.1f; r > 0.9f; r -= 0.3f) for (int a = 0; a < 360; a += 20) { var p = Flat(t.Stand) + Quaternion.Euler(0, a, 0) * Vector3.forward * r; if (You.InTown(p) || !Home.IsInside(p) || !You.Grid.Walkable(HouseGrid.ToCell(p))) continue; You.transform.position = p; if (!You.WallTo(t.Stand) && You.SeesSpot(t.Stand)) return p; }
                return null;
            }
            foreach (var t in Home.Things.ToArray())
            {
                if (t == null || t.Dynamic || !t.gameObject.activeInHierarchy || t.Menu != null || !Home.IsInside(t.Stand)) continue;
                var a = t.Acts.Find(x => !x.Hidden && !x.Door && !x.Dial && x.Cost <= 30 && DoorBlock(t, x) == null); if (a == null) continue;
                Hud.CloseModal(); Hud.CloseMenu(); You.ResetAll(); var at = Spot(t); if (at == null) { Note("INFO  no free floor near " + t.Title); continue; }
                yield return Stand(at.Value, YawTo(at.Value, t.Stand)); bool done = false; Action<Sim.Job> end = j => { if (j.Thing == t) done = true; }; You.Finished += end; You.Use(t, a);
                yield return Until(() => done || You.Current != null && You.Current.Step == Sim.Job.Phase.Do, 120); You.Finished -= end; tried++; bool ok = took <= 20; if (!ok) { late++; slow += t.Title + " / " + a.Name + " " + took + "; "; }
                Note((ok ? "ok    " : "LATE  ") + t.Title + " / " + a.Name + ": " + took + " frames"); if (t.Id == "sofa" || t.Id == "computer" || t.Id == "stove") { yield return Frames(10); yield return Still("3903-" + t.Id); }
                if (ShopIn != null || InCar) { Note("INFO  that went somewhere else"); if (InCar) ExitCar(); ShopIn = null; You.Grid = null; }
            }
            Check("everything in the house starts within two thirds of a second", tried > 8 && late == 0, tried + " tried" + (late > 0 ? ", late: " + slow : "")); Hud.CloseModal(); Hud.CloseMenu(); You.ResetAll();

            // ---------- Out of something with the big button ----------
            var sofa = Home.Things.Find(x => x.Id == "sofa"); yield return Stand(sofa.Stand, sofa.Face); You.Use(sofa, sofa.Acts.Find(x => !x.Hidden)); yield return Until(() => You.Sitting || You.Lying, 60); yield return Frames(4); Check("the big button gets you up", mainImg.gameObject.activeSelf && offer != null && offer.Icon == "stop", offer?.Say); yield return TapMain(); yield return Until(() => You.Current == null, 90); Check("and up you are", You.Current == null, took + " frames");
            // One thing after another: the new one doesn't wait for the old one to finish.
            var fridge = Home.Things.Find(x => x.Id == "fridge"); yield return Stand(fridge.Stand, fridge.Face); var snack = fridge.Acts.FindAll(x => !x.Hidden && DoorBlock(fridge, x) == null); if (snack.Count > 1) { You.Use(fridge, snack[0]); yield return Frames(12); You.Use(fridge, snack[1]); yield return Until(() => You.Current == null || You.Current.Act == snack[1] && You.Current.Step == Sim.Job.Phase.Do, 60); Check("a second pick takes over", took <= 40, took + " frames"); }

            // ---------- Checking in at the airport ----------
            You.ResetAll(); EnterTerminal(airHome, airHome.Entry, 0); yield return Frames(30); Hall.FootY = ParkingGarage.FootY = airHome.CheckIn.Stand.y; var there = Abroad.Lands[0].Id; if (there == Save.abroad) there = Abroad.Lands[1].Id;
            for (int go = 1; go <= 4; go++)
            {
                var hall = airIn ?? airHome; var desk = hall.Desks.Count > 0 ? hall.Desks[0] : hall.CheckIn; Save.ticketFrom = Save.abroad; Save.ticketTo = there; Save.checkedIn = false;
                var back = Flat(desk.Stand) - Quaternion.Euler(0, desk.Face, 0) * Vector3.forward * 1.2f + Quaternion.Euler(0, desk.Face, 0) * Vector3.right * (go == 3 ? 5 : go == 4 ? -5 : 0); yield return Stand(back, desk.Face); Note("INFO  at the desk: " + offer?.Say + ", sees its spot " + You.SeesSpot(desk.Stand) + ", wall " + WallTo(desk.Stand) + ", can touch " + InMyReach(desk) + ", " + reach.Count + " in reach, busy " + Hud.Busy + ", at " + You.transform.position.ToString("0.0") + " spot " + desk.Stand.ToString("0.0")); if (go == 1) yield return Still("3904-at-the-desk");
                yield return TapMain(); yield return Until(() => Save.checkedIn, 150); Check("checking in, try " + go + ": right away", Save.checkedIn && took <= 12, took + " frames"); yield return Frames(4); if (go == 1) yield return Still("3905-checked-in"); Hud.CloseModal(); Hud.CloseMenu(); yield return Frames(6);
            }
            var counter = airHome.Desks.Count > 0 ? airHome.Desks[0] : airHome.CheckIn; yield return Stand(Flat(counter.Stand), counter.Face); You.Use(counter, counter.Get("Buy a ticket")); yield return Until(() => Hud.Busy, 60); Check("buying a ticket opens at once", took <= 6, took + " frames"); yield return Still("3906-tickets"); Hud.CloseModal(); Hud.CloseMenu();
            if (ShopIn != null) { ShopIn = null; airIn = null; You.Grid = null; Hall.In = null; Hall.FootY = ParkingGarage.FootY = 0; }

            // ---------- The mailbox and somebody to talk to ----------
            var box = Home.Mailbox; yield return Stand(box.Stand, box.Face); You.Use(box, box.Get("Check the mail")); yield return Until(() => Hud.Covered, 60); Check("the mail opens at once", took <= 6, took + " frames"); yield return Frames(3); yield return Still("3907-mail"); Hud.CloseModal();
            var who = townies.Find(x => x.Out && x.Spot != null && You.InTown(x.Spot.transform.position));
            if (who != null) { var p = Flat(who.Spot.transform.position); yield return Stand(p + new Vector3(0, 0, -1.6f), 0); p = Flat(who.Spot.transform.position); You.Place(p - Vector3.forward * 1.5f, 0); yield return Frames(4); Talk(who, "Chat", 15, "Hey! How's it going?", () => { }); yield return Until(() => You.Current == null || You.Current.Step == Sim.Job.Phase.Do, 60); Check("talking starts right there", took <= 12, took + " frames"); yield return Frames(8); yield return Still("3908-talking"); You.ResetAll(); }

            Check("no white card at the bottom at any time", white == "", white);
            Time.captureDeltaTime = 0; Note(bad == 0 ? "ALL PASS" : bad + " FAILED");
        }
    }
}
