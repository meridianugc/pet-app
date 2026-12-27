using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tours in first person: "eyes1" (1200-1239) is home, the street, doors, things you do and the view button;
    /// "eyescontrols" (1400-1440) is every button on foot (LifeControlShots.cs, controls-report.txt);
    /// "eyesguns" (1290-1296) is the Fire button on saves with no gun, after an arrest and without Vic;
    /// "eyes2" (1240-1279) is guns, knife, cover, shops, towers, the airport and hills. Report: eyes-report.txt.
    public partial class Life
    {
        IEnumerator EyesShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "eyes-report.txt"), log.ToString()); }
            void Check(string what, bool ok, string more = "") { if (!ok) bad++; Note((ok ? "PASS  " : "FAIL  ") + what + (more == "" ? "" : "  (" + more + ")")); }
            var errors = new List<string>();
            Application.LogCallback hook = (msg, stack, type) => { if ((type == LogType.Exception || type == LogType.Error) && errors.Count < 30) errors.Add(type + ": " + msg + "\n" + stack); };
            Application.logMessageReceived += hook;
            Time.captureDeltaTime = 1 / 15f;
            float unit = Hud.Canvas.scaleFactor; var thumb = new Vector2(150 * unit, 150 * unit);
            IEnumerator Play(float seconds) { for (float t = 0; t < seconds; t += Time.deltaTime) yield return null; }
            // Walking and waiting don't need drawing.
            IEnumerator Fast(float seconds) { Rig.Cam.enabled = false; yield return Play(seconds); Rig.Cam.enabled = true; }
            IEnumerator Still(string name) { yield return null; Time.timeScale = 0; yield return snap(name, 0.3f); Time.timeScale = 1; }
            IEnumerator Push(Vector2 way, float seconds) { Hud.Stick.ShotThumb = thumb; yield return null; Hud.Stick.ShotThumb = thumb + way * (85 * unit); yield return Fast(seconds); }
            void LetGo() => Hud.Stick.ShotThumb = null;
            void Look(float yaw, float pitch) { Rig.Yaw = yaw; Rig.ShoulderPitch = pitch; Rig.Snap(); }
            IEnumerator Stand(Vector3 at, float yaw, float pitch = 4)
            {
                LetGo(); Hud.CloseModal(); Hud.CloseMenu(); You.ResetAll(); You.Place(at, yaw); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.ShoulderFrom(yaw); Rig.ShoulderPitch = pitch; Rig.Snap();
                yield return Fast(0.6f); Look(yaw, pitch); yield return Fast(0.3f);
            }
            void Eyes(string where) => Check(where + ": through your eyes", Rig.Eyes && Mathf.Abs(Rig.Cam.transform.position.y - (You.transform.position.y + ParkingGarage.FootY) - 1.65f) < 0.6f, "eye " + (Rig.Cam.transform.position - You.transform.position).ToString("0.00"));
            IEnumerator Act(string thing, string act, float wait, string name)
            {
                var t = thing == "phone" ? phone : Home.Things.Find(x => x.Id == thing); var a = t?.Get(act);
                if (a == null) { Note("INFO  no " + thing + " / " + act); yield break; }
                You.ResetAll(); You.Enqueue(t, a); float end = Time.time + 14; Rig.Cam.enabled = false;
                while (Time.time < end && !(You.Current != null && You.Current.Step == Sim.Job.Phase.Do)) yield return null;
                Rig.Cam.enabled = true; yield return Play(wait);
                Note("INFO  " + name + ": doing " + (You.Current != null) + ", eyes " + Rig.Eyes + ", step back " + Rig.StepBack);
                yield return Still(name);
            }

            Hud.CloseModal(); if (InCar) ExitCar(); You.ResetAll(); SetSpeed(1); Save.day = 10; Save.minute = 10.5f * 60; Save.money = 900000; Save.wanted = 0; Save.dealOn = true; Save.permit = true;
            Check("first person is what you start with", CameraRig.FirstPerson);

            if (OnlyShots == "eyesguns")
            {
                var street = new Vector3(-26, 0, -60.2f); bool Up() => combatUi.gameObject.activeInHierarchy && (fireImg.gameObject.activeInHierarchy || gunImg.gameObject.activeInHierarchy);
                void Bare(bool deal, int arrests) { Save.guns.Clear(); Save.gun = -1; Save.knives.Clear(); Save.knife = -1; Save.ammo = new int[4]; Save.dealOn = deal; Save.arrests = arrests; Save.busts = Save.knockouts = Save.shootouts = 0; Save.gunsBack = false; gunOut = knifeOut = firing = false; mag = -1; }
                IEnumerator Shoot(string what)
                {
                    int had = Save.ammo[Arms.Guns[Mathf.Max(0, Save.gun)].Ammo]; Look(90, 2); PressFire(true); yield return Play(1.6f); PressFire(false);
                    int now = Save.ammo[Arms.Guns[Mathf.Max(0, Save.gun)].Ammo]; Check(what + ": the Fire button draws the gun and shoots", gunOut && now < had, "rounds " + had + " to " + now);
                }

                Bare(true, 0); yield return Stand(street, 90, 0); Eyes("street"); yield return Play(0.5f);
                Check("no weapon at all: the Fire button is there", Up()); PressFire(true); yield return Play(0.3f); PressFire(false);
                Check("no weapon at all: pressing it draws nothing", !gunOut && !firing); yield return Still("1290-no-weapon");

                Bare(true, 1); yield return Play(0.5f); Check("lost every gun to an arrest: one comes back", Save.guns.Count == 1 && Save.ammo[0] >= 90, Save.guns.Count + " guns, " + Save.ammo[0] + " rounds"); Check("and the Fire button is there", Up());
                yield return Still("1291-pistol-back"); yield return Shoot("pistol back"); yield return Still("1292-pistol-back-out");
                Save.guns.Clear(); Save.gun = -1; gunOut = false; yield return Play(0.5f); Check("only once", Save.guns.Count == 0);

                Bare(false, 0); Save.knockouts = 1; yield return Play(0.5f); Check("knocked out before, never arrested, no Vic: a pistol comes back too", Save.guns.Count == 1 && Up(), Save.guns.Count + " guns"); yield return Shoot("after the clinic");
                Bare(true, 0); Save.busts = 1; yield return Play(0.5f); Check("busted while dealing: a pistol comes back too", Save.guns.Count == 1 && Up(), Save.guns.Count + " guns");
                Bare(false, 0); Save.guns.Add(0); Save.gun = 0; Save.ammo[0] = 60; yield return Play(0.5f); Check("a gun without Vic's number: the Fire button is there", Up()); yield return Shoot("without Vic"); yield return Still("1293-without-vic");
                Bare(false, 0); yield return Play(0.5f); Check("never had a gun, no Vic: a clean screen", !Up());

                // A save that lost its guns to an arrest, read back the way the game does it.
                Bare(true, 1); Save.guns.Add(5); Save.gun = 5; Save.gunsBack = true; Save.armory = false;
                var old = JsonUtility.FromJson<LifeSave>(JsonUtility.ToJson(Save).Replace("\"armory\":false,", "")); Check("an old save doesn't know about it yet", !old.armory); Check("it loads up", old.Restock() && old.guns.Count >= 20 && old.guns.Contains(5), old.guns.Count + " guns, rounds " + string.Join("/", old.ammo));
                Check("only once", !JsonUtility.FromJson<LifeSave>(JsonUtility.ToJson(old)).Restock()); var clean = new LifeSave(); Check("nobody who was never arrested gets them", !clean.Restock() && clean.guns.Count == 0);
                Save.Restock(); yield return Play(0.6f); Check("the Fire button is there", Up()); yield return Still("1297-loaded-up"); yield return Shoot("loaded up");
                OpenWeaponWheel(); yield return Play(0.4f); yield return Still("1298-wheel"); Hud.CloseMenu(); OpenWeaponWheel(Arms.Pistol); yield return Play(0.4f); yield return Still("1299-pistols"); Hud.CloseMenu();
                foreach (var g in Save.guns.ToArray()) { Save.wanted = 0; Save.hp = 100; ClearFoes(); ClearCruisers(); gunOut = false; yield return null; CarryGun(g); yield return Shoot(Arms.Guns[g].Name); }
                Save.wanted = 0; ClearFoes(); ClearCruisers();
                Bare(true, 0); Save.guns.AddRange(new[] { 5, 6 }); Save.gun = 5; Save.ammo[0] = 60; Save.wanted = 0; Arrested(); yield return Play(0.5f); yield return Still("1294-busted"); yield return OutOfTheStation();
                Check("an arrest leaves your guns", Save.guns.Count == 2 && Save.gun == 5, Save.guns.Count + " guns");
                Hud.CloseModal(); Save.wanted = 0; Save.dealOn = true; yield return Stand(street, 90, 0); yield return Play(0.5f); Check("after the arrest the Fire button is there", Up()); yield return Shoot("after the arrest"); yield return Still("1295-after-arrest");
                SwitchView(); yield return Play(1.2f); Check("third person: the Fire button is there", Up()); yield return Still("1296-third-person"); SwitchView();
            }
            else if (OnlyShots == "eyesbuttons") yield return ButtonShots(snap, folder);
            else if (OnlyShots == "eyesmenus") yield return MenuShots(snap, folder);
            else if (OnlyShots == "eyescontrols") yield return ControlShots(snap, folder);
            else if (OnlyShots == "eyes1")
            {
                yield return Stand(new Vector3(3.5f, 0, 3.4f), 200); Eyes("living room"); yield return Still("1200-living-room");
                Look(60, 0); yield return Still("1201-to-the-kitchen"); Look(60, -40); yield return Still("1202-ceiling"); Look(200, 70); yield return Still("1203-looking-down");
                yield return Stand(new Vector3(9.5f, 0, 2.5f), 40); yield return Still("1204-kitchen");
                yield return Stand(new Vector3(3, 0, 8), 300); yield return Still("1205-bedroom");
                yield return Stand(new Vector3(7.5f, 0, 7.4f), 0, 14); yield return Still("1206-bathroom");
                yield return Stand(new Vector3(11, 0, 7), 45); yield return Still("1207-den");
                yield return Act("fridge", "Grab a snack", 0.5f, "1208-fridge");
                yield return Act("stove", "Practice a new recipe", 0.7f, "1209-stove");
                yield return Act("computer", "Do a freelance gig", 0.9f, "1210-computer");
                yield return Act("sofa", "Watch TV", 1, "1211-sofa"); Check("on the sofa you face the TV", Mathf.Abs(Mathf.DeltaAngle(Rig.Yaw, 0)) < 15, "yaw " + Rig.Yaw.ToString("0"));
                Save.needs[(int)Need.Energy] = 25; yield return Act("bed", "Sleep", 1, "1212-bed-from-behind"); Check("asleep in bed, seen from behind", You.Lying && Rig.StepBack);
                You.ResetAll();

                // Out of the front door on foot, and what the house looks like from the street.
                yield return Stand(new Vector3(5.5f, 0, 2.5f), 180); yield return Push(Vector2.up, 3.5f);
                Check("walked out of the front door", You.transform.position.z < -0.8f, You.transform.position.ToString("0.0"));
                Check("walking forward faces forward", Mathf.Abs(Mathf.DeltaAngle(You.transform.eulerAngles.y, Rig.Yaw)) < 25); LetGo();
                yield return Stand(new Vector3(5.5f, 0, -9), 0); yield return Still("1213-house-from-the-walk");
                yield return Stand(new Vector3(-3, 0, -13), 40, -2); yield return Still("1214-house-from-the-street");
                yield return Stand(new Vector3(12.5f, 0, 15), 200); yield return Still("1215-house-from-the-yard");
                Look(200, 72); yield return Still("1216-feet-and-shadow");

                // Sideways and backward without turning round; one thumb steers.
                yield return Stand(new Vector3(-26, 0, -60.2f), 90); var from = You.transform.position; yield return Still("1217-main-street");
                yield return Push(Vector2.up, 2); yield return Still("1218-walking"); Check("forward goes where you look", (You.transform.position - from).x > 1.5f, (You.transform.position - from).ToString("0.0"));
                LetGo(); yield return Fast(0.5f); from = You.transform.position; float yaw = Rig.Yaw; yield return Push(Vector2.down, 1.5f);
                Check("backward backs up without turning round", (You.transform.position - from).x < -0.7f && Mathf.Abs(Mathf.DeltaAngle(yaw, You.transform.eulerAngles.y)) < 20, (You.transform.position - from).ToString("0.0") + ", yaw " + You.transform.eulerAngles.y.ToString("0"));
                LetGo(); yield return Fast(0.5f); yaw = Rig.Yaw; yield return Push(new Vector2(0.6f, 0.8f), 1.5f); Check("one thumb turns you", Mathf.DeltaAngle(yaw, Rig.Yaw) > 25, Mathf.DeltaAngle(yaw, Rig.Yaw).ToString("0")); LetGo();
                You.Run = true; yield return Stand(new Vector3(-40, 0, -60.2f), 90); yield return Push(Vector2.up, 1.5f); yield return Still("1219-running"); You.Run = false; LetGo();
                yield return Stand(new Vector3(-26, 0, -60.2f), 0); yield return Still("1220-shop-fronts");

                // Into a shop and out again.
                yield return Stand(new Vector3(-35, 0, -57.5f), 0); yield return Still("1221-at-a-shop-door"); yield return Push(Vector2.up, 2.2f); LetGo(); yield return Still("1222-inside-the-shop");

                // Tap a place: the view turns with you as you walk there.
                yield return Stand(new Vector3(-26, 0, -60.2f), 270); You.WalkTo(new Vector3(-12, 0, -60.2f)); yield return Fast(2.2f);
                Check("walking to a tapped place looks where you walk", Mathf.Abs(Mathf.DeltaAngle(Rig.Yaw, 90)) < 40, "yaw " + Rig.Yaw.ToString("0")); You.ResetAll();

                // The view button.
                yield return Stand(new Vector3(-26, 0, -60.2f), 90); SwitchView(); yield return Play(1.2f); Check("the button goes to third person", !Rig.Eyes && Rig.Shoulder); yield return Still("1223-third-person");
                Save.minute = 21 * 60; SwitchView(); yield return Play(1.2f); Eyes("back to first person"); yield return Still("1224-first-person-at-night");
                yield return Stand(new Vector3(3.5f, 0, 3.4f), 60); yield return Still("1225-home-at-night"); Save.minute = 11 * 60;
            }
            else
            {
                Save.guns = new List<int> { 0, 2, 3, 4, 7, 17 }; Save.ammo = new[] { 900, 900, 300, 900 }; Save.armorKind = 2; Save.armor = Arms.Armor[2].max; Save.hp = 100; AimHelp = 0;
                void Out() { gunOut = true; knifeOut = false; lastShotAt = Time.time + 6; }
                IEnumerator Hold(int g, bool aim, string name) { Save.gun = g; mag = -1; Out(); aimOn = aim; yield return Play(1.1f); lastShotAt = Time.time + 6; yield return Still(name); aimOn = false; }
                var at = new Vector3(-26, 0, -60.2f);
                yield return Stand(at, 90, 0);
                yield return Hold(0, false, "1240-pistol"); yield return Hold(0, true, "1241-pistol-aimed");
                yield return Hold(4, false, "1242-rifle"); yield return Hold(4, true, "1243-rifle-aimed"); Eyes("aiming");
                yield return Hold(3, false, "1244-gun-3"); yield return Hold(7, true, "1245-gun-7-aimed"); yield return Hold(17, true, "1246-gun-17-aimed"); yield return Hold(2, false, "1247-gun-2");
                Save.gun = 4; Out(); yield return Play(0.4f); PressCrouch(); yield return Play(1); Check("crouching lowers the view", Rig.Cam.transform.position.y < 1.45f, Rig.Cam.transform.position.y.ToString("0.00")); lastShotAt = Time.time + 6; yield return Still("1248-crouched"); PressCrouch();
                Save.gun = 0; mag = 2; Out(); reloadUntil = Time.time + Arms.ReloadTime(0); yield return Play(Arms.ReloadTime(0) * 0.45f); yield return Still("1249-reloading"); reloadUntil = -1;
                Look(90, 55); Out(); yield return Play(0.5f); yield return Still("1250-gun-looking-down");
                firing = true; Look(90, 2); yield return Play(0.25f); yield return Still("1251-firing"); firing = false; gunOut = false; yield return Play(0.6f);
                Save.knives.Clear(); Save.knives.Add(1); Save.knife = 1; knifeOut = gunOut = true; lastShotAt = Time.time + 6; yield return Play(1); yield return Still("1252-knife"); firing = true; yield return Play(0.28f); yield return Still("1253-slash"); firing = false; knifeOut = gunOut = false; yield return Play(0.6f);

                // Rooms made for a high view, from inside.
                IEnumerator Room(Workplace w, string name)
                {
                    if (w == null) { Note("INFO  no room for " + name); yield break; }
                    ShopIn = w; You.ResetAll(); You.Grid = w.Grid; You.Place(w.Entry, w.EntryYaw); MochiAway = true; Rig.Mode = CameraRig.View.Overview; Rig.Bounds = w.Bounds; Rig.EnterRoom(w.EntryYaw); yield return Fast(0.6f); Eyes(name);
                    yield return Still(name); Look(w.EntryYaw + 50, 0); yield return Still(name + "-aside");
                }
                yield return Room(JobRoom("chef"), "1255-kitchen"); yield return Room(JobRoom("police"), "1256-police"); yield return Room(JobRoom("mechanic"), "1257-garage");
                Outfitters.StockGuns(); yield return Room(Outfitters, "1258-gun-shop"); ShopIn = null; You.Grid = null;

                BuyTower(0, true);
                foreach (int f in new[] { 1, 5, 25 })
                {
                    if (!InTower) EnterTower(0, f); else BuildFloor(0, f);
                    You.ResetAll(); You.Grid = Tower.Grid; You.Place(Tower.CabOutside, 180); TowerCamera(true); yield return Fast(0.6f); Eyes("tower floor " + f); yield return Still("126" + (f == 1 ? 0 : f == 5 ? 1 : 2) + "-tower-floor-" + f);
                }
                LeaveTower(); yield return Fast(0.5f);
                Eyes("back on the street"); yield return Still("1263-outside-the-tower");

                yield return Stand(new Vector3(200, 0, -650), 180); yield return Still("1264-palm-shores");
                yield return Stand(Town.PineDinerDoor, Town.PineDinerYaw + 150); yield return Still("1265-pinecrest"); Eyes("Pinecrest"); yield return Push(Vector2.up, 2); LetGo(); yield return Still("1266-pinecrest-walked");
                yield return Stand(Town.TerminalStand + new Vector3(0, 0, -12), 0); yield return Still("1267-airport-curb");
            }
            Application.logMessageReceived -= hook;
            Check("no errors in the log", errors.Count == 0, errors.Count + ""); foreach (var e in errors) Note(e);
            Note(bad == 0 ? "ALL GOOD" : bad + " FAILED"); Time.captureDeltaTime = 0;
        }
    }
}
