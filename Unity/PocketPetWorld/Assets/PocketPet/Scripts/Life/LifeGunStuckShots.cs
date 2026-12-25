using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "gunstuck" (pictures 970-979): the "stuck with the aim ring up" bug Trenton hit at
    /// home. It copies his setup (dealer side on, a big gun collection, a vest, product in the stash,
    /// at home before dawn), then draws guns, opens the weapon wheel, carries every gun, visits the
    /// gun wall, gets wanted at home and ambushed at home, and saves and reloads. After each step it
    /// checks that nothing errored, the aim ring is gone when there's nothing to aim at, the gun goes
    /// away on its own, and the joystick still walks you. Report: gunstuck-report.txt.
    public partial class Life
    {
        IEnumerator GunStuckShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder();
            int bad = 0;
            var errors = new List<string>();
            Application.LogCallback hook = (msg, stack, type) =>
            {
                if (type == LogType.Exception || (type == LogType.Error && !msg.Contains("Glitch in")))
                    if (errors.Count < 40) errors.Add(type + ": " + msg + "\n" + stack);
            };
            Application.logMessageReceived += hook;
            void Write() => File.WriteAllText(Path.Combine(folder, "gunstuck-report.txt"), log.ToString());
            void Check(string what, bool ok, string more) { if (!ok) bad++; log.AppendLine((ok ? "PASS  " : "FAIL  ") + what + "  (" + more + ")"); Write(); }
            int seen = 0, seenLog = 0;
            void Clean(string step)
            {
                bool ok = Glitches.Count == seen && errors.Count == seenLog;
                var more = new StringBuilder();
                for (int i = seen; i < Glitches.Count; i++) more.Append("\n      ").Append(Glitches[i].Replace("\n", "\n      "));
                for (int i = seenLog; i < errors.Count; i++) more.Append("\n      ").Append(errors[i].Replace("\n", "\n      "));
                Check("no errors: " + step, ok, ok ? "" : more.ToString());
                seen = Glitches.Count; seenLog = errors.Count;
            }
            IEnumerator Play(float seconds) { float end = Time.time + seconds; while (Time.time < end) yield return null; }
            bool ringUp() => reticle != null && reticle.gameObject.activeSelf;
            float walked = 0;
            IEnumerator Walk()
            {
                var stick = Hud.Stick;
                float unit = Hud.Canvas.scaleFactor;
                var thumb = new Vector2(150 * unit, 150 * unit);
                var at = You.transform.position;
                stick.ShotThumb = thumb; yield return null;
                for (int i = 1; i <= 4; i++) { stick.ShotThumb = thumb + new Vector2(10 * i * unit, 0); yield return null; }
                yield return Play(1.0f);
                walked = (You.transform.position - at).magnitude;
                stick.ShotThumb = null; yield return null; yield return null;
            }

            // Trenton's setup.
            Hud.CloseModal(); Hud.CloseMenu();
            if (InCar) ExitCar();
            You.ResetAll();
            SetSpeed(1);
            Save.day = 29; Save.minute = 5 * 60 + 12;
            Save.dealOn = true; Save.gunRoom = true; Save.permit = true;
            Save.guns = new List<int>();
            for (int g = 0; g < Arms.Guns.Length; g++) Save.guns.Add(g);
            Save.gun = Save.guns[Save.guns.Count / 2];
            Save.ammo = new[] { 400, 400, 120, 400 };
            Save.armorKind = 2; Save.armor = Arms.Armor[2].max; Save.hp = 100; Save.medkits = 3;
            Save.wanted = 0; Save.heat = 64; Save.dirty = 4329; Save.money = 55078;
            Save.dealStock[Crystal] = 1419;
            ApplyGunRoom();
            var spot = Home.FrontDoor + new Vector3(0, 0, 2.6f);
            You.Place(spot, 0);
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Snap();
            yield return Play(2f);
            yield return snap("970-at-home", 1f);
            Check("standing inside the house", Home.IsInside(You.transform.position), You.transform.position.ToString());
            Clean("just standing at home");
            Check("no aim ring at home", !ringUp(), "ring " + ringUp());
            yield return Walk();
            Check("the joystick walks you at home", walked > 0.4f, walked.ToString("0.00") + " m");

            // Trenton bought both lots next door. That tears down the neighbor houses, whose window
            // glows used to stay on the home's lamp list and broke the evening lights every frame.
            Save.estate = 2; Home.SetEstate(2);
            Save.minute = 5 * 60 + 12; yield return Play(1.5f);
            Save.minute = 20 * 60; yield return Play(1.5f);
            Save.minute = 12 * 60; yield return Play(1.5f);
            Save.minute = 5 * 60 + 12; yield return Play(1f);
            Check("no torn-down lights left on the lamp list", !Home.LampGlows.Exists(r => r == null) && !Home.Lamps.Exists(l => l == null), Home.LampGlows.Count + " glows");
            Clean("bought both lots, through a whole day");
            yield return snap("970b-estate", 0.5f);
            Check("no aim ring with the estate", !ringUp(), "ring " + ringUp());
            You.Place(spot, 0); Rig.Snap(); yield return null;      // the last walk can end facing the kitchen's half wall
            yield return Walk();
            Check("the joystick walks you with the estate", walked > 0.4f, walked.ToString("0.00") + " m");

            // Draw the gun with Fire, let go, and wait for it to go away on its own.
            You.Place(spot, 0); yield return null;
            PressFire(true); yield return Play(0.4f);
            Check("Fire draws the gun", gunOut, "gunOut " + gunOut);
            yield return snap("971-gun-out-at-home", 0.5f);
            PressFire(false);
            yield return Play(11f);
            Check("the gun goes away by itself", !gunOut, "gunOut " + gunOut);
            Check("no aim ring after", !ringUp(), "ring " + ringUp());
            Clean("draw and holster");
            yield return Walk();
            Check("the joystick walks you after holstering", walked > 0.4f, walked.ToString("0.00") + " m");

            // The Gun chip and the weapon wheel, every page.
            CycleGun(); yield return null; yield return null;
            yield return snap("972-weapon-wheel", 0.5f);
            Hud.CloseMenu();
            for (int t = 0; t < Arms.Types.Length; t++)
            {
                if (!Save.guns.Exists(g => Arms.Guns[g].Type == t)) continue;
                OpenWeaponWheel(t); yield return null; yield return null;
                Hud.CloseMenu();
                CarryGun(Save.guns.Find(g => Arms.Guns[g].Type == t)); yield return null;
            }
            Clean("weapon wheel");

            // Hold every gun once: each one's model has to build.
            gunOut = true;
            foreach (var g in new List<int>(Save.guns)) { Save.gun = g; lastShotAt = Time.time; yield return null; yield return null; }
            Clean("holding every gun");
            gunOut = false; yield return null; yield return null;
            Check("no aim ring after the guns", !ringUp(), "ring " + ringUp());

            // The gun wall in the secret room.
            yield return EnterSecretRoom();
            yield return Play(1f);
            OpenGunWall(); yield return null; yield return null;
            yield return snap("973-gun-wall", 0.5f);
            Hud.CloseModal();
            CarryGun(Save.guns[0]); yield return null;
            PressFire(true); yield return Play(0.3f); PressFire(false);
            yield return Play(1f);
            yield return LeaveSecretRoom();
            yield return Play(2f);
            Clean("gun wall and secret room");

            // Wanted at home, then it's over.
            You.ResetAll(); You.Place(spot, 0); Rig.FollowTarget = You.transform; Rig.Snap();
            Save.wanted = 5; lostFor = 0;
            yield return Play(6f);
            yield return snap("974-wanted-at-home", 0.5f);
            Save.wanted = 0;
            yield return Play(3f);
            Check("cops gone once the wanted level is cleared", !foes.Exists(f => f.Team == 1 && f.Active), foes.Count + " foes");
            Clean("wanted at home");

            // Vipers jump you in the yard, you run inside, they give up.
            You.Place(Home.FrontDoor + new Vector3(0, 0, -3f), 180); yield return null;
            for (int i = 0; i < 2; i++) SpawnFoe(0, You.transform.position + new Vector3(-6 + i * 12, 0, -8), 5, 55, false);
            gunOut = true;
            yield return Play(2f);
            You.Place(spot, 0); yield return null;
            yield return Play(10f);
            yield return snap("975-after-ambush", 0.5f);
            Check("the Vipers gave up", !foes.Exists(f => f.Active), foes.FindAll(f => f.Active).Count + " still after you");
            yield return Play(10f);
            Check("fight over: gun away", !gunOut, "gunOut " + gunOut);
            Check("fight over: no aim ring", !ringUp(), "ring " + ringUp());
            Clean("ambush at home");
            yield return Walk();
            Check("the joystick walks you after the fight", walked > 0.4f, walked.ToString("0.00") + " m");

            // Save and load it back (what reopening the app does).
            Save.Write();
            var back = LifeSave.Load();
            Check("the save loads back", back != null && back.guns.Count == Save.guns.Count, back == null ? "null" : back.guns.Count + " guns");
            Clean("save and load");

            Application.logMessageReceived -= hook;
            log.AppendLine(bad == 0 ? "ALL PASSED" : bad + " FAILED");
            Write();
        }
    }
}
