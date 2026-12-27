using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Test tour "eyesmenus" (pictures menu-*): every page in the game, one after the other. Each one has to fill the
    /// screen, stay on it, keep its X clear, and have buttons a thumb can hit. Report: menus-report.txt.
    public partial class Life
    {
        IEnumerator MenuShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "menus-report.txt"), log.ToString()); }
            var thrown = new List<string>();
            Application.LogCallback hook = (msg, stack, type) => { if (type == LogType.Exception) thrown.Add(msg + " " + stack.Split('\n')[0]); };
            Application.logMessageReceived += hook;
            float unit = Hud.Canvas.scaleFactor;
            Rect On(RectTransform r) { var c = new Vector3[4]; r.GetWorldCorners(c); return new Rect(c[0].x / unit, c[0].y / unit, (c[2].x - c[0].x) / unit, (c[2].y - c[0].y) / unit); }

            Save.day = 12; Save.minute = 14 * 60; Save.money = 4632000; Save.dirty = 1218250; Save.dealOn = true; Save.permit = true; Save.hp = 100; Save.wanted = 0; Save.heat = 34; Save.homeHeat = 62; Save.dealSales = 900; Save.stash = true; Save.cartel = true; Save.runners = 3;
            Save.dealStock = new[] { 30, 10, 20, 15, 40, 25, 60, 20, 5 }; Save.guns = new List<int> { 0, 2, 4, 7, 17 }; Save.gun = 0; Save.ammo = new[] { 300, 300, 100, 300 }; Save.billsDue = 640; Save.billsOff = false; Save.credit = 688; Save.loanLeft = 8200; Save.loanWeekly = 240;
            Save.turf = new[] { 1, 1, 1, 1, 1, 1 }; Save.realty.office = true; Save.realty.apts = true;
            You.ResetAll(); if (InCar) ExitCar(); You.Place(new Vector3(-26, 0, -60.2f), 90); yield return null;
            Notify("m1", "Jess", "\"2 molly? Meet me by the pond in Maple Park.\"  $208", "Take me there", () => { }, 6, () => true, () => { });
            Notify("m2", "Vic", "New crates came in. Come by the shed before they're gone.", null, null); Notify("m3", "City Bank", "Your bills are due in two days.", "Pay now", () => { }, 6, () => true, null); HideNotice(null);

            var pages = new List<(string name, Action open)>
            {
                ("phone", OpenPhone), ("messages", OpenMessages), ("bank", OpenBank), ("my-places", OpenMyPlaces), ("businesses", () => OpenBusinesses()), ("runners", () => OpenRunners()), ("crew", OpenCrewApp), ("kingpin", OpenKingpin), ("street", OpenStreetApp), ("rides", OpenRidesApp),
                ("stash", OpenStash), ("market-prices", () => OpenMarket(0)), ("market-clients", () => OpenMarket(1)), ("market-brand", () => OpenMarket(2)), ("market-case", () => OpenMarket(3)), ("brand-name", OpenBrandName), ("together", OpenTogether), ("people", OpenPeople), ("map", () => OpenMap()),
                ("mail", OpenMail), ("wardrobe", OpenWardrobe), ("skills", Hud.ShowSkills), ("hustles", OpenHustles), ("jobs", OpenJobs), ("enlist", OpenEnlist), ("routes", () => OpenRoutes(true)), ("car-deal", () => OpenDeal(2)), ("first-car", ClaimCar),
                ("upgrades", OpenUpgrades), ("room-picker", () => OpenRoomPicker(0)), ("home-ups", () => OpenHomeUps(Homes[1])), ("garage-shop", OpenGarageShop), ("cottage-ups", OpenCottageUps), ("secret-room", OpenSecretRoomShop), ("gun-wall", OpenGunWall), ("floor-safe", OpenSafe), ("scanner", OpenScanner), ("door-cam", OpenDoorCam),
                ("realty-homes", OpenRealty), ("realty-0", () => OpenRealtyApp(0)), ("realty-1", () => OpenRealtyApp(1)), ("realty-2", () => OpenRealtyApp(2)), ("office-books", OpenOfficeBooks), ("apt-books", OpenAptBooks), ("prospects", () => OpenProspects()), ("directory", ShowDirectory), ("floors", OpenFloorPicker), ("stairs", OpenStairPicker), ("highrise", () => HighriseDirectory(0)),
                ("vic", OpenVic), ("vic-guns", OpenVicArms), ("vic-knives", OpenKnives), ("gun-page", () => OpenGunPage(2, false)), ("outfitters", () => OpenOutfitters(0)), ("shop-orders", OpenShop), ("stand-prices", OpenPrices), ("portfolio", OpenPortfolio), ("design-client", () => OfferGig(false)), ("event-client", OfferEvent), ("glimmer", OpenGlimmer),
                ("club-office", OpenClubOffice), ("club-sales", () => OpenClubSales()), ("lounge-office", OpenLoungeOffice), ("slots", OpenSlots), ("raid-plan", () => OpenRaidPlan(0)), ("cartel", CartelMeet), ("chat", OpenChat), ("tag", () => TagPrompt(0)), ("knocked-out", KnockedOut), ("exam", () => ExamResult(8, 10)), ("crash", PlaneCrashOver),
            };
            foreach (var (name, open) in pages)
            {
                Hud.CloseModal(); Hud.CloseMenu(); Hud.Back = null; thrown.Clear(); yield return null;
                try { open(); } catch (Exception e) { thrown.Add(e.GetType().Name + ": " + e.Message + " " + (e.StackTrace ?? "").Split('\n')[0]); }
                yield return null; yield return null; yield return null;
                if (thrown.Count > 0) { bad++; Note("FAIL  " + name + " broke: " + thrown[0]); }
                if (Hud.Dial != null && !Hud.Dial.Closing) { Note("INFO  " + name + " is a dial"); yield return snap("menu-" + name, 0.4f); continue; }
                if (!Hud.Covered) { Note("INFO  " + name + " didn't open anything here"); continue; }
                var page = Hud.PageUp; var close = page.Find("close") as RectTransform; string wrong = ""; int small = 0; string smallest = ""; float least = 999;
                var x = close != null ? On(close) : new Rect(-99, -99, 0, 0); float wide = Screen.width / unit, high = Screen.height / unit;
                foreach (var b in page.GetComponentsInChildren<Button>())
                {
                    if (b.transform == close || b.targetGraphic == null && b.GetComponent<Graphic>() == null) continue; var r = On((RectTransform)b.transform); if (r.width > wide * 0.8f && r.height > high * 0.8f || r.width < 1) continue;
                    if (b.GetComponentInParent<ScrollRect>() == null)
                    {
                        if (r.xMin < -2 || r.yMin < -2 || r.xMax > wide + 2 || r.yMax > high + 2) wrong += b.name + " runs off the screen; ";
                        if (r.Overlaps(x)) wrong += b.name + " sits on the X; ";
                    }
                    float size = Mathf.Min(r.width, r.height); if (size < 60) small++; if (size < least) { least = size; smallest = b.name; }
                }
                foreach (var t in page.GetComponentsInChildren<Text>())
                {
                    if (t.text == "" || t.GetComponentInParent<ScrollRect>() != null || close != null && t.transform.IsChildOf(close)) continue; var r = On(t.rectTransform); float w = Mathf.Min(r.width, t.preferredWidth * r.width / Mathf.Max(1, t.rectTransform.rect.width)); bool rightward = t.alignment == TextAnchor.UpperRight || t.alignment == TextAnchor.MiddleRight || t.alignment == TextAnchor.LowerRight;
                    if (rightward && r.xMax > x.xMin + 4 && r.xMax - w < x.xMax && r.yMax > x.yMin + 4 && r.yMin < x.yMax) wrong += "\"" + t.text + "\" runs under the X; ";
                    if (!rightward && r.xMin + w > x.xMin + 4 && r.xMin < x.xMax && r.yMax - t.fontSize > x.yMin && r.yMin < x.yMax && t.alignment == TextAnchor.UpperLeft) wrong += "\"" + t.text + "\" runs under the X; ";
                }
                if (close == null) Note("INFO  " + name + " has no X of its own"); if (wrong != "") bad++;
                Note((wrong == "" ? "PASS  " : "FAIL  ") + name + (small > 0 ? "  (" + small + " small buttons, least " + smallest + " " + least.ToString("0") + ")" : "") + (wrong == "" ? "" : "  " + wrong));
                yield return snap("menu-" + name, 0.4f);
            }
            Hud.CloseModal(); Hud.CloseMenu(); yield return null; bool drawn = Rig.Cam.cullingMask != 0; if (!drawn) bad++; Note((drawn ? "PASS  " : "FAIL  ") + "the world is back once a page closes");
            Application.logMessageReceived -= hook; Note(bad == 0 ? "ALL GOOD" : bad + " FAILED");
        }
    }
}
