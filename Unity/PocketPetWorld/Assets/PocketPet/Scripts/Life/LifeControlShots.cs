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
    /// Test tour "eyescontrols" (pictures 1400-1440): the buttons on foot, pressed the way a thumb presses them.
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
                foreach (var i in new[] { mainImg, jumpImg, gunImg, homeImg, proneImg, fireImg, aimImg, reloadImg, crouchImg, coverImg, knifeImg, chokeImg, bodyImg, dumpImg, medImg, shirtImg, throwImg, fireLeftImg, orderImg, fistImg, pickImg, punchImg, fistBlockImg, shoveImg, collarImg, dropArmImg, pocketImg, pickLockImg, kickImg, takeImg, treatImg, putDownImg, prisonImg }) if (i != null && i.gameObject.activeInHierarchy) up.Add(i);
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
            yield return Stand(new Vector3(-40, 0, -60.2f), 90); Hud.Stick.ShotThumb = thumb; yield return null; Hud.Stick.ShotThumb = thumb + Vector2.right * 62 * unit; yield return Play(0.8f); Check("most of the way walks", !You.Run, You.Pace.ToString("0.0") + " m/s");
            Hud.Stick.ShotThumb = thumb + Vector2.right * 130 * unit; yield return Real(0.5f); yield return Play(0.6f); Check("past the rim runs", You.Run, You.Pace.ToString("0.0") + " m/s"); yield return Still("1412-running"); Hud.Stick.ShotThumb = null; yield return Play(0.6f); Check("and letting go stops", !You.Run);
            // Held all the way up: runs while the thumb is down, out here, on the padlock and indoors.
            Hud.Stick.ShotRuns = true;
            IEnumerator Hold(float far, string name)
            {
                Hud.Stick.ShotThumb = thumb; yield return null; Hud.Stick.ShotThumb = thumb + Vector2.up * far * unit; yield return Real(0.5f); yield return Play(0.6f);
                float best = 0; for (int i = 0; i < 10; i++) { best = Mathf.Max(best, You.Pace); yield return null; }
                Check(name, You.Run && Hud.Stick.Finger != -99 && !Hud.Stick.Locked, best.ToString("0.0") + " m/s, inside " + Inside);
            }
            yield return Stand(new Vector3(-40, 0, -60.2f), 90); yield return Hold(84, "held all the way up runs"); Hud.Stick.ShotThumb = thumb + Vector2.up * 50 * unit; yield return Play(0.6f); Check("easing off walks again", !You.Run && You.Moving, You.Pace.ToString("0.0") + " m/s"); Hud.Stick.ShotThumb = null; yield return Play(0.4f);
            yield return Stand(new Vector3(-40, 0, -60.2f), 90); yield return Hold(150, "held up on the padlock runs before you let go"); Hud.Stick.ShotThumb = null; yield return null; yield return null; Check("and lets go locked", Hud.Stick.Locked && You.Run); Hud.Stick.Unlock(); yield return Play(0.5f);
            if (way.Count > 0)
            {
                yield return Stand(way[0].Stand - Quaternion.Euler(0, way[0].Face, 0) * Vector3.forward * 1.0f, way[0].Face); yield return Play(0.6f); yield return TapOn(mainImg); yield return Play(3); Check("back in the shop", ShopIn != null);
                yield return Hold(84, "held all the way up runs indoors"); yield return Still("1412-running-indoors"); Hud.Stick.ShotThumb = null; yield return Play(0.4f); Check("letting go stops indoors", !You.Run); ShopIn = null; You.Grid = null;
            }
            Hud.Stick.ShotRuns = false;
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
            // ---------- A gunfight ----------
            void Hot() { gunOut = true; lastShotAt = Time.time + 30; Save.hp = 100; Save.wanted = 0; }
            void Alone(float reach) { foreach (var a in UnityEngine.Object.FindObjectsByType<Avatar>(FindObjectsSortMode.None)) if (a != You.Look && !foes.Exists(f => f.Body == a) && !a.Limp && (a.transform.position - You.transform.position).sqrMagnitude < reach * reach) a.gameObject.SetActive(false); }
            Save.throwables[0] = 3; Save.throwables[1] = 2; Save.knives.Clear(); Save.knives.Add(0); Save.knives.Add(1); Save.knife = 1; Save.medkits = 2;
            var shield = Car.Spawn(Town.transform, Car.Lineup[0], street + new Vector3(4.6f, 0, 0), 0);
            yield return Stand(street, 90); Hot(); yield return Play(2.5f); Alone(30); for (int i = 0; i < 90 && FightMap.Measured == 0; i++) yield return null; yield return Play(1); Room("gunfight");
            foreach (var (b, say) in new[] { (fireImg, "Fire"), (fireLeftImg, "the second Fire"), (aimImg, "Aim"), (crouchImg, "Crouch"), (reloadImg, "Reload"), (throwImg, "Throw") })
            {
                var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(Press(b), hits);
                Check(say + " is up and nothing covers it", b.gameObject.activeInHierarchy && hits.Count > 0 && hits[0].gameObject.transform.IsChildOf(b.transform), hits.Count > 0 ? hits[0].gameObject.name : "nothing there");
            }
            yield return Still("1430-gunfight");
            IEnumerator Shoot(Image b, string say) { Hot(); int had = Save.ammo[Arms.Guns[Save.gun].Ammo]; var e = Press(b); ExecuteEvents.ExecuteHierarchy(b.gameObject, e, ExecuteEvents.pointerDownHandler); yield return Play(0.5f); ExecuteEvents.ExecuteHierarchy(b.gameObject, e, ExecuteEvents.pointerUpHandler); yield return Play(0.3f); Check(say + " shoots", Save.ammo[Arms.Guns[Save.gun].Ammo] < had, had + " to " + Save.ammo[Arms.Guns[Save.gun].Ammo]); int then = Save.ammo[Arms.Guns[Save.gun].Ammo]; yield return Play(0.6f); Check(say + " stops when you let go", !firing && Save.ammo[Arms.Guns[Save.gun].Ammo] == then); }
            yield return Shoot(fireImg, "Fire"); yield return Shoot(fireLeftImg, "The second Fire");
            Hot(); yield return HoldOn(throwImg); Check("holding Throw: pick what", Dialed() == "Throw", Dialed()); yield return Still("1431-throw-dial"); Hud.CloseMenu(); yield return Play(0.3f);
            Hot(); yield return TapOn(crouchImg); yield return Play(0.6f); Check("a tap crouches", crouched); yield return HoldOn(crouchImg); Check("holding Crouch: quiet things", Dialed() == "Sneaking", Dialed()); yield return Still("1432-crouch-dial"); Hud.CloseMenu(); yield return Play(0.3f); crouched = false;
            var cardImg = ammoCard; Hot(); yield return HoldOn(cardImg); Check("holding the rounds: how aiming works", Dialed() == "Aiming", Dialed()); yield return Still("1433-aim-dial"); Hud.CloseMenu(); yield return Play(0.3f);
            You.Place(street + new Vector3(1.6f, 0, 0), 90); Hot(); yield return Play(1); Check("Cover comes up beside a car", coverImg.gameObject.activeInHierarchy && coverNear); Room("near cover"); yield return Still("1434-cover-near"); PressCover(); yield return Play(1); Hot(); Check("and takes it", inCover); Room("in cover"); yield return Still("1435-in-cover"); LeaveCover(); Destroy(shield.gameObject);

            // Behind somebody with a knife: the big button is the takedown.
            var alley = new Vector3(14.4f, 0, -71.5f); yield return Stand(alley, 180); Hot(); knifeOut = true; crouched = true; yield return Play(0.8f); Alone(30);
            var guard = SpawnFoe(0, alley + new Vector3(0, 0, -1.2f), 5, 60, false); guard.Raid = false; guard.NextShot = Time.time + 9999; guard.Posted = true; guard.Post = guard.Pos; MakeCalm(guard, guard.Pos); guard.RoundAt = Time.time + 9999; guard.Body.transform.rotation = Quaternion.Euler(0, 180, 0); yield return Play(0.5f);
            Check("the takedown is offered", TakeReady, takeKind.ToString()); Room("behind them"); yield return Still("1436-takedown"); { var e = Press(fireImg); ExecuteEvents.ExecuteHierarchy(fireImg.gameObject, e, ExecuteEvents.pointerDownHandler); yield return null; ExecuteEvents.ExecuteHierarchy(fireImg.gameObject, e, ExecuteEvents.pointerUpHandler); yield return null; Check("and Fire does it", grab != null, grab == null ? "nothing" : grab.Kind.ToString()); }
            for (int i = 0; i < 200 && grab != null; i++) { Hot(); yield return null; } yield return Play(0.5f); LetGoOf(); ClearFoes(); callers.Clear(); firing = gunOut = knifeOut = crouched = false; Save.wanted = 0;

            // ---------- Driving ----------
            void Apart(string where)
            {
                var up = new List<RectTransform>(); foreach (var t in Hud.Canvas.GetComponentsInChildren<Transform>()) if (Array.IndexOf(new[] { "Gas", "Brake", "Drift", "Nitro", "horn", "door", "phone", "crosshair", "crouch" }, t.name) >= 0 && t.gameObject.activeInHierarchy && t.GetComponent<Image>() != null && t.GetComponent<Image>().raycastTarget) up.Add((RectTransform)t);
                string over = ""; Rect Box(RectTransform r) { var c = new Vector3[4]; r.GetWorldCorners(c); return new Rect(c[0].x + 2, c[0].y + 2, c[2].x - c[0].x - 4, c[2].y - c[0].y - 4); }
                for (int a = 0; a < up.Count; a++) { var ra = Box(up[a]); if (ra.xMin < -1 || ra.yMin < -1 || ra.xMax > Screen.width + 1 || ra.yMax > Screen.height + 1) over += up[a].name + " off the screen; "; for (int b = a + 1; b < up.Count; b++) if (ra.Overlaps(Box(up[b]))) over += up[a].name + " on " + up[b].name + "; "; }
                Check(where + ": nothing on top of anything", over == "" && up.Count >= 5, up.Count + " buttons. " + over);
            }
            yield return Stand(new Vector3(-26, 0, -60.2f), 90); MyCar.transform.SetPositionAndRotation(street, Quaternion.Euler(0, 90, 0)); MyCar.Stop(); EnterCar(); yield return Play(1.5f); Apart("driving"); yield return Still("1437-driving");
            var horn = Dash.HornImage; yield return HoldOn(horn); Check("holding the horn: the car's dial", Dialed() == "Your ride", Dialed()); yield return Still("1438-car-dial");
            var lamp = Hud.Dial?.Find("Lights"); bool lit = Dash.LightsOn; Hud.CloseMenu(); lamp?.Pick(); yield return Play(0.3f); Check("lights from the dial", Dash.LightsOn != lit); Dash.ToggleLights();
            yield return HoldOn(Dash.PhoneImage); Check("the phone works in the car", Dialed() == "Phone", Dialed()); Hud.CloseMenu(); yield return Play(0.3f);
            // Stars, the place name, the rear camera and the highway sign all want the top center.
            void Stacked(string where, int least)
            {
                var up = new List<RectTransform>(); foreach (var r in new[] { rearCard, statusCard, Dash.PlacePill, exitSign }) if (r != null && r.gameObject.activeInHierarchy && !(r == Dash.PlacePill && rearCard != null && rearCard.gameObject.activeInHierarchy)) up.Add(r);
                string over = ""; Rect Box(RectTransform r) { var c = new Vector3[4]; r.GetWorldCorners(c); return new Rect(c[0].x, c[0].y, c[2].x - c[0].x, c[2].y - c[0].y); }
                for (int a = 0; a < up.Count; a++) for (int b = a + 1; b < up.Count; b++) if (Box(up[a]).Overlaps(Box(up[b]))) over += up[a].name + " on " + up[b].name + "; ";
                Check(where + ": nothing covers anything at the top", over == "" && up.Count >= least, up.Count + " there. " + over);
            }
            Save.wanted = 2; exitClock = 9999; ShowExitSign("I-10 WEST  ·  SANTA MONICA", 530); yield return Play(1); exitSign.localScale = Vector3.one; yield return null; Stacked("driving with stars and a route", 3); yield return Still("1441-top-stack");
            reverseGear = true; yield return null; yield return null; yield return null; Stacked("and in reverse", 3); yield return Still("1442-top-reverse"); reverseGear = false; exitClock = 0;
            Save.wanted = 2; Save.gun = 0; yield return Play(1); if (windowFireImg.gameObject.activeInHierarchy) { Apart("driving in trouble"); yield return Still("1439-car-trouble"); { var e = Press(windowFireImg); ExecuteEvents.ExecuteHierarchy(windowFireImg.gameObject, e, ExecuteEvents.pointerDownHandler); yield return Play(0.6f); Check("Fire in the car leans you out", windowOut); yield return Still("1440-window-fire"); ExecuteEvents.ExecuteHierarchy(windowFireImg.gameObject, e, ExecuteEvents.pointerUpHandler); } } else Check("Fire shows in the car when there's trouble", false); Save.wanted = 0; windowFire = false; WindowIn(); if (InCar) ExitCar(); yield return Play(1);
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
