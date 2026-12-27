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

        /// Test tour "eyesbuttons" (pictures buttons-*): the page that sets up your own buttons, then left-handed for real
        /// on foot and in a car. Report: buttons-report.txt.
        IEnumerator ButtonShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0; float unit = Hud.Canvas.scaleFactor;
            void Check(string what, bool ok, string more = "") { if (!ok) bad++; log.AppendLine((ok ? "PASS  " : "FAIL  ") + what + (more == "" ? "" : "  (" + more + ")")); File.WriteAllText(Path.Combine(folder, "buttons-report.txt"), log.ToString()); }
            IEnumerator Play(float seconds) { for (float t = 0; t < seconds; t += Time.deltaTime) yield return null; }
            Vector2 At(Component c) { var r = (RectTransform)c.transform; return r.TransformPoint(r.rect.center); }
            Hud.CloseModal(); Hud.CloseMenu(); You.ResetAll(); if (InCar) ExitCar(); Thumbs.StartOver(); var street = new Vector3(-26, 0, -60.2f);
            You.Place(street, 90); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.ShoulderFrom(90); Rig.Snap(); yield return Play(1);
            var was = At(mainImg);
            string[] sets = { "foot", "fight", "car" };
            for (int i = 0; i < 3; i++)
            {
                thumbSet = i; OpenButtons(); yield return null; yield return null; var touching = thumbDrags.FindAll(d => thumbDrags.Exists(o => o != d && o.Touches(d))).ConvertAll(d => d.Name);
                Check(sets[i] + ": nothing touches as it comes", touching.Count == 0, string.Join(", ", touching)); yield return snap("buttons-" + sets[i], 0.4f);
            }
            // Drag the big one up and make it bigger.
            thumbSet = 0; OpenButtons(); yield return null; var big = thumbDrags.Find(d => d.Spot.Key == "main"); var es = UnityEngine.EventSystems.EventSystem.current; var e = new UnityEngine.EventSystems.PointerEventData(es) { position = At(big) };
            big.OnPointerDown(e); for (int i = 0; i < 10; i++) { e.delta = new Vector2(-3, 9) * unit; big.OnDrag(e); yield return null; } SizeThumb(0.2f); yield return snap("buttons-moved", 0.4f); Hud.CloseModal(); yield return null; yield return null;
            var now = At(mainImg); Check("the real button moved with it", Mathf.Abs((now - was).y / unit - 90) < 3 && Mathf.Abs((now - was).x / unit + 30) < 3, ((now - was) / unit).ToString("0")); Check("and grew", Mathf.Abs(mainImg.rectTransform.localScale.x - 1.2f) < 0.02f, mainImg.rectTransform.localScale.x.ToString("0.00"));
            Check("it's in the save", Save.thumbs.Count == 1, string.Join(" / ", Save.thumbs)); var kept = new List<string>(Save.thumbs); Thumbs.StartOver(); Thumbs.Read(kept, false); yield return null; Check("and comes back from it", (At(mainImg) - now).magnitude < 2 * unit); yield return snap("buttons-street-moved", 0.4f);
            OpenButtons(); for (int i = 0; i < 40; i++) { e.delta = new Vector2(200, -200) * unit; thumbDrags[1].OnDrag(e); } var c = new Vector3[4]; ((RectTransform)thumbDrags[1].transform).GetWorldCorners(c); Check("it can't leave the screen", c[0].x > -1 && c[0].y > -1 && c[2].x < Screen.width + 1 && c[2].y < Screen.height + 1); Hud.CloseModal(); Thumbs.StartOver(); yield return null;
            // Left-handed.
            Thumbs.Flip(true); yield return null; yield return null; Check("the big button is on the left", At(mainImg).x < Screen.width / 2f); Check("the stick is on the right", At(Hud.Stick).x > Screen.width / 2f); yield return snap("buttons-left-handed", 0.4f);
            var from = You.transform.position; var thumb = At(Hud.Stick); Hud.Stick.ShotThumb = thumb; yield return null; Hud.Stick.ShotThumb = thumb + Vector2.up * 78 * unit; yield return Play(1); Hud.Stick.ShotThumb = null; Check("and it walks you", (You.transform.position - from).magnitude > 0.8f, (You.transform.position - from).magnitude.ToString("0.0") + " m"); yield return Play(0.6f); Check("the stick goes home to the right", (At(Hud.Stick) - thumb).magnitude < 12 * unit);
            Save.guns = new List<int> { 0, 4 }; Save.gun = 4; Save.ammo = new[] { 200, 200, 100, 200 }; gunOut = true; lastShotAt = Time.time + 30; yield return Play(1); yield return snap("buttons-left-gun", 0.4f); gunOut = false; You.ResetAll(); You.Place(street, 90); MyCar.transform.SetPositionAndRotation(street, Quaternion.Euler(0, 90, 0)); EnterCar(); yield return Play(1.5f); yield return snap("buttons-left-car", 0.4f);
            Dash.ShotPress = At(Hud.Canvas.transform.GetComponentsInChildren<RectTransform>().FirstNamed("Gas")); float start = MyCar.Speed; yield return Play(1.5f); Dash.ShotPress = null; Check("the gas works on the left", MyCar.Speed > start + 1, MyCar.Speed.ToString("0.0")); Check("and is on the left", At(Hud.Canvas.transform.GetComponentsInChildren<RectTransform>().FirstNamed("Gas")).x < Screen.width / 2f);
            MyCar.Stop(); ExitCar(); Thumbs.StartOver(); SaveButtons(); yield return Play(0.6f); Check("and back to how it was", (At(mainImg) - was).magnitude < 2 * unit); Check("buttons", bad == 0); log.AppendLine(bad == 0 ? "ALL GOOD" : bad + " FAILED"); File.WriteAllText(Path.Combine(folder, "buttons-report.txt"), log.ToString());
        }
    }

    static class ShotFind { public static RectTransform FirstNamed(this RectTransform[] all, string name) => Array.Find(all, r => r.name == name && r.gameObject.activeInHierarchy); }
}
