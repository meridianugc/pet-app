using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "gunfeel" (2340-2379) and "eyesgunfeel": the gun bench, doors, windows, leaning, plates, the radio, and Karsa
    /// at night with and without goggles. Report: gunfeel-report.txt.
    public partial class Life
    {
        IEnumerator GunFeelShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "gunfeel-report.txt"), log.ToString()); }
            void Check(string what, bool ok, string more = "") { if (!ok) bad++; Note((ok ? "PASS  " : "FAIL  ") + what + (more == "" ? "" : "  (" + more + ")")); }
            var errors = new List<string>();
            Application.LogCallback hook = (msg, stack, type) => { if ((type == LogType.Exception || type == LogType.Error) && errors.Count < 30) errors.Add(type + ": " + msg + "\n" + stack); };
            Application.logMessageReceived += hook; Time.captureDeltaTime = 1 / 15f;
            float unit = Hud.Canvas.scaleFactor; var thumb = new Vector2(150 * unit, 150 * unit); bool eyes = OnlyShots.StartsWith("eyes"); string pre = eyes ? "e" : "";
            IEnumerator Play(float seconds) { for (float t = 0; t < seconds; t += Time.deltaTime) yield return null; }
            IEnumerator Still(string name) { yield return null; Time.timeScale = 0; yield return snap(pre + name, 0.3f); Time.timeScale = 1; }
            IEnumerator Go() { Hud.Stick.ShotThumb = null; yield return null; for (int i = 0; i < 3; i++) { Hud.Stick.ShotThumb = i == 0 ? thumb : thumb + Vector2.up * (85 * unit); yield return null; } }
            void LetGo() { Hud.Stick.ShotThumb = null; You.Run = false; }
            IEnumerator Stand(float x, float z, float yaw, float pitch = 2)
            {
                LetGo(); You.ResetAll(); You.Place(K(x, z), yaw); Rig.FollowTarget = You.transform; foreach (var a in squad) a.Body.transform.position = K(40 + squad.IndexOf(a) * 0.9f, 5);
                yield return Play(0.3f); Rig.Yaw = yaw; Rig.ShoulderPitch = pitch; Rig.Snap(); yield return Play(0.4f);
            }
            float X() => You.transform.position.x - deployMap.O.x;

            Hud.CloseModal(); if (InCar) ExitCar(); You.ResetAll(); SetSpeed(1); Save.day = 10; Save.minute = 13 * 60; Save.money = 900000; Save.wanted = 0; if (CameraRig.FirstPerson != eyes) SwitchView();

            // ---------- The bench ----------
            foreach (var key in new[] { "m4a1", "m14" }) if (!Save.guns.Contains(GunKey(key))) Save.guns.Add(GunKey(key)); int m4 = GunKey("m4a1"); Save.gun = m4;
            You.Place(new Vector3(-26, 0, -60.2f), 90); yield return Play(0.6f); OpenGunBench(); yield return Play(0.8f); Check("the bench opens", Bench != null);
            if (Bench != null)
            {
                yield return snap(pre + "2340-bench", 0.3f); Bench.OpenSpot(GunKit.Sight); yield return Play(0.3f); yield return snap(pre + "2341-bench-sights", 0.3f);
                float cash = Save.money; Bench.Choose(3, false); yield return Play(0.3f); yield return snap(pre + "2342-bench-look", 0.3f); Check("looking is free", Save.money == cash);
                int cost = PartPrice(m4, GunKit.Sight, 3); bool had = PartOwned(m4, GunKit.Sight, 3); Bench.Choose(3, true); Check("buying takes the price", had || Mathf.Abs(cash - Save.money - cost) < 1, cash + " to " + Save.money + ", price " + cost); Check("and it's on the gun", GunKit.Get(GunKit.Of(Save, m4), GunKit.Sight) == 3);
                foreach (var (place, part) in new[] { (GunKit.Barrel, 1), (GunKit.Grip, 1), (GunKit.Side, 1), (GunKit.Mag, 1) }) { Bench.OpenSpot(place); Bench.Choose(part, true); yield return Play(0.2f); Check("part " + place + " goes on", GunKit.Get(GunKit.Of(Save, m4), place) == part); }
                Bench.Turn(24, 12); yield return Play(0.3f); yield return snap(pre + "2343-bench-built", 0.3f); Hud.CloseModal(); yield return Play(0.5f); Check("the bench is gone", Bench == null);
            }

            // ---------- By day: doors, windows, leaning, plates, radio ----------
            GoToKarsa(); for (float t = 0; t < 30 && (contractBusy || !OnContract); t += Time.deltaTime) yield return null; if (!OnContract) { Check("landed", false); Finish2(); yield break; }
            missionStage = 99; karsaTalkAt = Time.time + 9999; gunOut = true; yield return Play(0.5f); Check("eight doors, all shut", warDoors.Count == 8 && warDoors.TrueForAll(d => !d.Open)); Check("plates and a whole vest", Save.plates == PlatesMost && Save.armor >= ArmorFull - 1, Save.plates + ", " + Save.armor);
            yield return Stand(45.6f, 59.95f, 90); yield return Play(0.3f); Check("the kick button shows", breachKickImg != null && breachKickImg.gameObject.activeSelf); yield return Still("2344-door-shut");
            KickWarDoor(); yield return Play(0.34f); yield return Still("2345-kick"); yield return Play(0.6f); Check("kicked open", warDoors[0].Open); yield return Still("2346-door-open");
            yield return Go(); yield return Play(2.4f); LetGo(); Check("and you walk in", X() > 48.3f, "x " + X().ToString("0.0"));
            yield return Stand(45, 66.15f, 90); yield return Go(); yield return Play(2.6f); LetGo(); Check("a door you just walk at opens", warDoors[1].Open && X() > 48.3f, "x " + X().ToString("0.0")); yield return Still("2347-walked-in");
            yield return Stand(45.4f, 106.35f, 90); PlaceCharge(); Check("the charge is on", warDoors[2].Fuse > 0); yield return Play(0.4f); yield return Still("2348-charge"); yield return Stand(42, 104, 60); for (float t = 0; t < 4 && !warDoors[2].Gone; t += Time.deltaTime) yield return null; yield return null; yield return Still("2349-blown"); Check("the door is gone", warDoors[2].Gone); Check("your ears ring", deaf > 0, deaf.ToString("0.00")); yield return Play(1.5f); yield return Still("2350-after-the-blast"); Save.hp = 100; Save.armor = ArmorFull;
            yield return Stand(46.2f, 63.05f, 90); yield return Play(0.3f); Check("the climb button shows", climbImg != null && climbImg.gameObject.activeSelf); yield return Still("2351-window"); ClimbWindow(); yield return Play(0.3f); yield return Still("2352-climbing"); yield return Play(1.4f); Check("through the window", X() > 48.1f, "x " + X().ToString("0.0")); yield return Still("2353-inside");
            // A front wall's end: the wall is ahead of you, the street just past it.
            string lean = ""; bool leaned = false;
            foreach (var (x, z, yaw) in new[] { (46.4f, 58.3f, 90f), (46.4f, 61.4f, 90f), (46.4f, 64.6f, 90f), (33.6f, 39.6f, 270f), (33.6f, 43.0f, 270f) })
                for (int i = -4; i <= 4 && !leaned; i++) { yield return Stand(x, z + i * 0.15f, yaw); aimHeld = true; yield return Play(0.7f); if (Mathf.Abs(leanNow) > 0.9f) { leaned = true; lean = "at " + x + ", " + (z + i * 0.15f).ToString("0.00") + ", " + (LeanOff.magnitude * 100).ToString("0") + " cm"; yield return Still("2354-lean"); } aimHeld = false; yield return Play(0.1f); }
            Check("you lean round an edge", leaned, lean); aimHeld = aimOn = false; yield return Play(0.6f); Check("and back", Mathf.Abs(leanNow) < 0.05f);
            Save.armor = 10; yield return Stand(40, 30, 0); PressPlate(); yield return Play(0.8f); yield return Still("2355-plate"); yield return Play(1.4f); Check("a plate goes in", Save.plates == 2 && Save.armor > 45, Save.plates + ", " + Save.armor);

            // The radio.
            yield return Stand(40, 40, 0, 3); var seen = Talon(K(43, 62), true); seen.Fight = false; var far = Talon(K(38, 74), true); far.Fight = false; PressRadio(); yield return Play(0.4f); yield return snap(pre + "2356-radio", 0.3f); Hud.CloseModal(); yield return Play(0.3f);
            RadioOrder(Call.Drone); yield return Play(3); yield return Still("2357-drone"); Check("the drone is up", scout != null);
            RadioOrder(Call.Smoke); yield return Play(0.4f); yield return Still("2358-marking"); Vector3 mark = MarkSpot(); PressRadio(); yield return Play(5); yield return Still("2359-smoke"); Check("smoke hides you", Smoked(mark + Vector3.back * 6, mark + Vector3.forward * 6)); 
            yield return Stand(40, 78, 0, 3); RadioOrder(Call.Mortars); yield return Play(0.3f); mark = K(40, 108); marking = -1; Answer(Call.Mortars, mark); yield return Play(4.6f); yield return Still("2360-mortars"); yield return Play(6);
            Answer(Call.Supplies, K(41, 86)); yield return Play(4.5f); Rig.ShoulderPitch = -14; Rig.Snap(); yield return Still("2361-crate-coming"); yield return Play(3.6f); Rig.ShoulderPitch = 6; Rig.Snap(); yield return Still("2362-crate"); Save.plates = 0; You.Place(K(41, 85), 0); yield return Play(0.5f); Check("the crate fills you up", Save.plates == PlatesMost);
            Answer(Call.Kite, You.transform.position); yield return Play(0.6f); Check("Kite comes", kiteAt >= 0); yield return Play(11); Check("and goes", kiteAt < 0); for (int i = 0; i < 5; i++) if (i != 1) Check(FieldCalls[i].name + " counted", callsLeft[i] == FieldCalls[i].most - 1, callsLeft[i] + "");
            missionStage = 99; LeaveKarsa(); for (float t = 0; t < 20 && (contractBusy || OnContract); t += Time.deltaTime) yield return null; yield return Play(1); Check("home, nothing left behind", !OnContract && warDoors.Count == 0 && supplyCrate == null && FightMap.Exact == null); You.Place(new Vector3(-26, 0, -60.2f), 90); yield return Play(0.5f);

            // ---------- By night ----------
            GoToKarsa(true); for (float t = 0; t < 30 && (contractBusy || !OnContract); t += Time.deltaTime) yield return null; Check("landed at night", OnContract && WarLight.Night); if (!OnContract) { Finish2(); yield break; }
            missionStage = 99; karsaTalkAt = Time.time + 9999; gunOut = true;
            GunKit.Put(Save, m4, GunKit.Side, 2); if (heldGun != null) { Destroy(heldGun); heldGun = null; heldKind = -1; }
            foreach (var (n, x, z, yaw, pitch) in new[] { ("gate", 40f, 9f, 0f, -2f), ("fire", 43f, 45f, 20f, 2f), ("middle", 38f, 70f, 5f, -3f) })
            {
                gogglesOn = false; yield return Stand(x, z, yaw, pitch); yield return Play(0.6f); yield return Still("2363-night-" + n); PressGoggles(); yield return Play(0.6f); yield return Still("2366-goggles-" + n);
            }
            gogglesOn = false; yield return Stand(39, 20, 0, 1); yield return Go(); yield return Play(0.4f); LetGo(); aimHeld = true; yield return Play(0.5f); Check("the gun light is on", torchLit); yield return Still("2369-gun-light");
            GunKit.Put(Save, m4, GunKit.Side, 1); if (heldGun != null) { Destroy(heldGun); heldGun = null; heldKind = -1; } PressGoggles(); yield return Play(0.8f); yield return Still("2370-laser-goggles"); aimHeld = false;
            for (int i = 0; i < 3; i++) { var f = Talon(K(38 + i * 2, 33), true); f.Fight = false; f.Body.transform.rotation = Quaternion.Euler(0, 180, 0); } yield return Play(0.3f); yield return Still("2371-column-goggles"); gogglesOn = false; yield return Play(0.6f); yield return Still("2372-column-dark");
            LeaveKarsa(); for (float t = 0; t < 20 && (contractBusy || OnContract); t += Time.deltaTime) yield return null; yield return Play(1.2f); Check("day again at home", !WarLight.On && !gogglesOn && !gradeKept); yield return Still("2373-home");
            Finish2();

            void Finish2() { foreach (var e in errors) Note("ERROR " + e); Check("no errors", errors.Count == 0, errors.Count + ""); Note(bad == 0 ? "ALL PASS" : bad + " FAILED"); Application.logMessageReceived -= hook; Time.captureDeltaTime = 0; aimHeld = false; LetGo(); }
        }
    }
}
