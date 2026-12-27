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
    /// Test tour "eyescontrols" (pictures 1400-1429): the buttons on foot, pressed the way a thumb presses them.
    /// Report: controls-report.txt.
    public partial class Life
    {
        IEnumerator ControlShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "controls-report.txt"), log.ToString()); }
            void Check(string what, bool ok, string more = "") { if (!ok) bad++; Note((ok ? "PASS  " : "FAIL  ") + what + (more == "" ? "" : "  (" + more + ")")); }
            float unit = Hud.Canvas.scaleFactor; var thumb = new Vector2(150 * unit, 150 * unit);
            IEnumerator Play(float seconds) { for (float t = 0; t < seconds; t += Time.deltaTime) yield return null; }
            // Holding is counted in real seconds, and the tour's own clock isn't: wait for both.
            IEnumerator Real(float seconds) { float end = Time.unscaledTime + seconds; while (Time.unscaledTime < end) yield return null; }
            IEnumerator Still(string name) { yield return Play(0.3f); Time.timeScale = 0; yield return snap(name, 0.3f); Time.timeScale = 1; }
            IEnumerator Stand(Vector3 at, float yaw, float pitch = 8)
            {
                Hud.Stick.ShotThumb = null; Hud.CloseModal(); Hud.CloseMenu(); You.ResetAll(); You.Place(at, yaw); crouched = gunOut = knifeOut = false;
                Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.ShoulderFrom(yaw); Rig.ShoulderPitch = pitch; Rig.Snap(); yield return Play(0.7f); Rig.Yaw = yaw; Rig.ShoulderPitch = pitch; Rig.Snap(); yield return Play(0.5f);
            }
            PointerEventData Press(Image b) => new PointerEventData(EventSystem.current) { pointerId = -1, position = RectTransformUtility.WorldToScreenPoint(null, b.rectTransform.TransformPoint(b.rectTransform.rect.center)) };
            // What a thumb would really hit there, in case something lies on top of the button.
            bool Reaches(Image b) { var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(Press(b), hits); return hits.Count > 0 && hits[0].gameObject.GetComponentInParent<HudPress>() == b.GetComponent<HudPress>(); }
            IEnumerator TapOn(Image b) { Check(b.name + " can be pressed", b.gameObject.activeInHierarchy && Reaches(b)); var e = Press(b); var p = b.GetComponent<HudPress>(); p.OnPointerDown(e); yield return null; p.OnPointerUp(e); yield return null; }
            IEnumerator HoldOn(Image b) { var e = Press(b); var p = b.GetComponent<HudPress>(); p.OnPointerDown(e); for (int i = 0; i < 12; i++) yield return null; yield return Real(0.4f); p.OnPointerUp(e); yield return Real(0.5f); }
            string Dialed() => Hud.Dial != null && !Hud.Dial.Closing ? Hud.Dial.Title : "none";
            // No two buttons on top of each other.
            void Room(string where)
            {
                var up = new List<Image>();
                foreach (var i in new[] { mainImg, jumpImg, gunImg, homeImg, proneImg, fireImg, aimImg, reloadImg, crouchImg, coverImg, knifeImg, chokeImg, bodyImg, dumpImg, medImg, shirtImg, fragImg, molotovImg, fistImg, pickImg, punchImg, fistBlockImg, shoveImg, collarImg, dropArmImg, pocketImg, pickLockImg, kickImg, takeImg, treatImg, putDownImg, prisonImg }) if (i != null && i.gameObject.activeInHierarchy) up.Add(i);
                var phoneBtn = Hud.Safe.Find("phone").GetComponent<Image>(); if (phoneBtn.gameObject.activeInHierarchy && !gunOut) up.Add(phoneBtn);
                string over = "";
                for (int a = 0; a < up.Count; a++)
                    for (int b = a + 1; b < up.Count; b++)
                    {
                        var pa = Hud.Safe.InverseTransformPoint(up[a].rectTransform.TransformPoint(up[a].rectTransform.rect.center)); var pb = Hud.Safe.InverseTransformPoint(up[b].rectTransform.TransformPoint(up[b].rectTransform.rect.center));
                        if ((pa - pb).magnitude < up[a].rectTransform.rect.width * up[a].rectTransform.localScale.x / 2 + up[b].rectTransform.rect.width * up[b].rectTransform.localScale.x / 2) over += up[a].name + " on " + up[b].name + "; ";
                    }
                Check(where + ": no buttons on top of each other", over == "", over);
            }

            Save.day = 12; Save.minute = 10.5f * 60; Save.money = 4632000; Save.dirty = 18250; Save.dealOn = true; Save.hp = 100; Save.wanted = 0;
            for (int i = 0; i < 6; i++) Save.needs[i] = 80;
            Save.guns = new List<int> { 0, 4 }; Save.gun = 4; Save.ammo = new[] { 200, 200, 100, 200 }; Save.armorKind = 2; Save.armor = Arms.Armor[2].max * 0.7f; Save.medkits = 2;

            // ---------- At home ----------
            yield return Stand(new Vector3(4.5f, 0, 4.5f), 20); Room("home");
            Check("the map is in the corner indoors", Dash.MapShown); Check("needs stay away while you're fine", !Hud.Safe.Find("Needs").GetChild(0).gameObject.activeSelf); yield return Still("1400-home");
            foreach (var id in new[] { "fridge", "stove", "sofa", "bed", "computer" })
            {
                var t = Home.Things.Find(x => x.Id == id); if (t == null) { Note("INFO  no " + id); continue; }
                yield return Stand(t.Stand, t.Face); yield return Play(0.6f);
                Check("the button finds the " + id, reachNow == t, (reachNow == null ? "nothing" : reachNow.Title) + ", says " + offer?.Say); Note("INFO  " + id + " spot " + t.Stand.ToString("0.0") + ", " + reach.Count + " in reach");
                yield return Still("1401-" + id);
            }
            var fridge = Home.Things.Find(x => x.Id == "fridge"); yield return Stand(fridge.Stand, fridge.Face); yield return Play(0.6f);
            yield return HoldOn(mainImg); Check("holding it opens everything else", Dialed() == fridge.Title, Dialed()); yield return Still("1402-hold-fridge"); Hud.CloseMenu(); yield return Play(0.4f);
            yield return TapOn(mainImg); yield return Play(0.4f); Check("a tap does the first thing", You.Current != null, You.Current?.Act.Name ?? "nothing"); yield return Play(0.6f); Check("then it says Stop or Get up", offer != null && offer.Icon == "stop", offer?.Say); yield return Still("1403-busy");
            yield return TapOn(mainImg); yield return Play(0.8f); Check("and stops it", You.Current == null);
            yield return HoldOn(homeImg); Check("the home button", Dialed() == "Home", Dialed()); yield return Still("1404-home-dial"); Hud.CloseMenu(); yield return Play(0.3f);
            // The floor does nothing.
            yield return Stand(new Vector3(4.5f, 0, 4.5f), 20, 30); var was = You.transform.position;
            for (int i = 0; i < 40; i++) { Tap(new Vector2(Screen.width * (0.3f + 0.01f * i), Screen.height * (0.12f + 0.02f * (i % 10)))); if (Hud.Busy) { Hud.CloseMenu(); Hud.CloseModal(); } You.ResetAll(); }
            yield return Play(1); Check("tapping the floor never moves you", (You.transform.position - was).magnitude < 0.05f, (You.transform.position - was).magnitude.ToString("0.00"));

            // ---------- The phone and the clock ----------
            var phoneImg = Hud.Safe.Find("phone").GetComponent<Image>(); var time = Hud.Safe.Find("Time").GetComponent<Image>();
            yield return HoldOn(phoneImg); Check("holding the phone", Dialed() == "Phone", Dialed()); yield return Still("1405-quick-dial");
            foreach (var pick in new[] { "My Places", "Runners", "Crew", "Kingpin", "Stash", "My cars", "Call" })
            {
                if (Dialed() != "Phone") { yield return HoldOn(phoneImg); }
                var it = Hud.Dial.Find(pick); if (it == null) { Check("on the dial: " + pick, false); continue; }
                Hud.CloseMenu(); it.Pick(); yield return Real(0.4f); Check(pick + " opens", Hud.Covered); Hud.CloseModal(); yield return Play(0.3f);
            }
            yield return TapOn(phoneImg); yield return Play(0.3f); Check("a tap opens the phone", Hud.Covered); Hud.CloseModal(); yield return Play(0.3f);
            yield return TapOn(time); yield return Real(0.3f); Check("tapping the time", Dialed().Contains("day"), Dialed()); yield return Still("1406-time-dial"); Hud.CloseMenu();

            // ---------- Out on the street ----------
            var street = new Vector3(-26, 0, -60.2f); Save.needs[(int)Need.Energy] = 12; Save.needs[1] = 24;
            yield return Stand(street, 90); yield return Play(0.5f); Room("street"); yield return Still("1407-street-low-needs"); for (int i = 0; i < 6; i++) Save.needs[i] = 80;
            var way = doors.FindAll(d => d != null && You.InTown(d.Stand) && d.Acts.Exists(a => IsDoorAct(a) && a.Name == "Go inside" && DoorBlock(d, a) == null)); way.Sort((a, b) => Flat(a.Stand - street).sqrMagnitude.CompareTo(Flat(b.Stand - street).sqrMagnitude));
            yield return Stand(way.Count > 0 ? way[0].Stand - Quaternion.Euler(0, way[0].Face, 0) * Vector3.forward * 1.0f : new Vector3(-35, 0, -57.5f), way.Count > 0 ? way[0].Face : 0); yield return Play(0.6f); Note("INFO  at a shop door: " + offer?.Say + " / " + (reachNow == null ? "nothing" : reachNow.Title)); Check("at a door it says Go in", offer != null && offer.Say == "Go in"); yield return Still("1408-shop-door");
            yield return TapOn(mainImg); yield return Play(3); Check("and takes you in", ShopIn != null); yield return Still("1409-in-the-shop"); Note("INFO  inside: " + offer?.Say); if (ShopIn != null) { ShopIn = null; You.Grid = null; }
            var who = townies.Find(x => x.Out && x.Spot != null && You.InTown(x.Spot.transform.position));
            if (who != null)
            {
                var p = who.Spot.transform.position; yield return Stand(p + new Vector3(0, 0, -1.4f), 0); p = who.Spot.transform.position; You.Place(p - Vector3.forward * 1.3f, 0); yield return Play(0.6f);
                Check("somebody in front of you", reachNow == who.Spot, (reachNow == null ? "nothing" : reachNow.Title) + ", says " + offer?.Say); yield return Still("1410-person"); yield return HoldOn(mainImg); yield return Still("1411-person-dial"); Hud.CloseMenu();
            }
            else Note("INFO  nobody out");

            // ---------- Running, jumping, sneaking ----------
            yield return Stand(new Vector3(-40, 0, -60.2f), 90); Hud.Stick.ShotThumb = thumb; yield return null; Hud.Stick.ShotThumb = thumb + Vector2.right * 78 * unit; yield return Play(0.8f); Check("a full push walks", !You.Run, You.Pace.ToString("0.0") + " m/s");
            Hud.Stick.ShotThumb = thumb + Vector2.right * 130 * unit; yield return Real(0.5f); yield return Play(0.6f); Check("past the rim runs", You.Run, You.Pace.ToString("0.0") + " m/s"); yield return Still("1412-running"); Hud.Stick.ShotThumb = null; yield return Play(0.6f); Check("and letting go stops", !You.Run);
            yield return Stand(street, 90); yield return TapOn(jumpImg); bool up = false; for (int i = 0; i < 8; i++) { up |= Leaping; yield return null; } Check("a tap jumps", up); yield return Play(1.5f);
            float eye = Rig.Cam.transform.position.y; yield return HoldOn(jumpImg); yield return Play(1); Check("holding it crouches", crouched && crouchNow > 0.8f, crouchNow.ToString("0.00")); Check("the view comes down", eye - Rig.Cam.transform.position.y > 0.3f, (eye - Rig.Cam.transform.position.y).ToString("0.00")); yield return Still("1413-sneaking");
            Hud.Stick.ShotThumb = thumb; yield return null; Hud.Stick.ShotThumb = thumb + Vector2.up * 78 * unit; yield return Play(1); Check("sneaking is slow", You.Pace > 0.3f && You.Pace < 2.1f && crouched, You.Pace.ToString("0.0") + " m/s"); Hud.Stick.ShotThumb = null; yield return Play(0.3f);
            yield return HoldOn(jumpImg); Check("holding it again: quiet things", Dialed() == "Sneaking", Dialed()); yield return Still("1414-sneak-dial"); Check("still down with the dial up", crouched); Hud.CloseMenu(); yield return Play(0.3f);
            yield return TapOn(jumpImg); yield return Play(0.6f); Check("a tap stands you up", !crouched && !Leaping);

            // ---------- Weapons ----------
            yield return Stand(street, 90); Check("the gun button shows your gun", gunImg.gameObject.activeInHierarchy && gunShown == 4); yield return HoldOn(gunImg); Check("holding it: the weapon wheel", Dialed() != "none", Dialed()); yield return Still("1415-gun-wheel"); Hud.CloseMenu(); yield return Play(0.3f);
            yield return TapOn(gunImg); yield return Play(0.6f); Check("a tap draws", gunOut && !firing); lastShotAt = Time.time + 30; Room("gun out"); Check("the big button makes room", !mainImg.gameObject.activeSelf); Save.hp = 46; Save.wanted = 2; yield return Play(0.4f); yield return Still("1416-gun-out"); Save.wanted = 0; ClearFoes(); ClearCruisers();
            gunOut = false; yield return Play(0.6f); Room("hurt"); yield return Still("1417-hurt"); Save.hp = 100;

            // ---------- In a car ----------
            yield return Stand(new Vector3(-26, 0, -60.2f), 90); You.ResetAll(); EnterCar(); yield return Play(1.5f); Check("the same map in the car", InCar && Dash.MapShown); yield return Still("1418-car"); if (InCar) ExitCar(); yield return Play(1); Check("and after it", Dash.MapShown && mainImg.gameObject.activeSelf); yield return Still("1419-by-the-car");
            SwitchView(); yield return Play(1); yield return Still("1420-third-person"); SwitchView();
            // ---------- On a bike with a gun ----------
            if (bikes.Count > 0)
            {
                Save.guns = new List<int> { 0, 4 }; Save.gun = 4; Save.wanted = 0; var b = bikes[0]; BikeStandSpot(b); yield return Stand(b.transform.position + b.transform.right, 0); gunOut = true; lastShotAt = Time.time + 30; HopOn(b); yield return Play(1.5f);
                Check("on the bike the gun goes away", You.Bike != null && !gunOut); Check("and the big button hops off", mainImg.gameObject.activeInHierarchy && offer != null && offer.Say == "Hop off", offer == null ? "nothing" : offer.Say); Room("on a bike"); Toast("Mochi is hungry. Her bowl is out back."); yield return Play(1); yield return Still("1443-on-a-bike");
                yield return TapOn(gunImg); yield return Play(0.6f); Check("tapping the gun gets you off with it out", You.Bike == null && gunOut); gunOut = false; HopOn(b); yield return Play(1); yield return TapOn(mainImg); yield return Play(0.4f); Check("Hop off hops off", You.Bike == null);
            }
            else Check("a bike to try", false);
            Note(bad == 0 ? "ALL GOOD" : bad + " FAILED");
            Check("controls", bad == 0);
        }
    }
}
