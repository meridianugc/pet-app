using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "jets": the strip, takeoff, the three planes up close, a missile lock and kill on a
    /// bomber, the landing and debrief, a gun fight and flares against a fighter, the strike on the
    /// SAM sites and depot, the range from high up, and a crash with the ejection. Writes jets-report.txt.
    public partial class Life
    {
        IEnumerator JetShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder();
            void Note(string s) { log.AppendLine(s); Debug.Log("[jets] " + s); }
            void Look(Vector3 from, Vector3 at) { jetCamHold = true; Rig.Cam.transform.position = from; Rig.Cam.transform.rotation = Quaternion.LookRotation(at - from); Rig.Cam.fieldOfView = 50; }
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            Save.career = "army"; Save.army = 2; Save.armyRoute = "jetpilot"; Save.careerLevel = 3; Save.perf = 70;
            Save.day = 8; Save.minute = 10 * 60; Save.endedDay = -1; Save.taskDay = -1; Save.lastWorkedDay = -1; Save.hiredDay = 1;
            You.Place(new Vector3(31, 0, -56.7f), 0);
            EnterOffice();
            Hud.CloseModal();
            ShipOut();
            yield return snap("jets-01-ship-out", 2f);
            Hud.CloseModal();
            yield return FlyOut();
            yield return snap("jets-02-missions", 3f);
            Hud.CloseModal();

            // Intercept: on the strip, the roll, the climb.
            StartMission(16);
            var j = myJet;
            Note("intercept: jet " + (j != null) + ", model " + (j != null && j.Model != null) + ", gear " + (j != null && j.Model != null && j.Model.Find("Gear") != null) + ", planes " + planes.Count + ", mesas " + mesas.Count);
            if (j != null && j.Model != null) Note("jet size " + Catalog.LocalBounds(j.Root, j.Model).size);
            foreach (var p in planes) Note("  " + p.Kind + " side " + p.Side + " at " + (p.Pos - JetO) + " model " + (p.Model != null) + (p.Model != null ? " size " + Catalog.LocalBounds(p.Root, p.Model).size : ""));
            yield return snap("jets-03-on-the-strip", 1.5f);
            Look(j.Pos + new Vector3(-26, 6, -30), j.Pos);
            yield return snap("jets-04-strip-side", 1f);
            jetCamHold = false;
            yield return new WaitForSeconds(2.5f);
            yield return snap("jets-05-takeoff-roll", 0.3f);
            yield return new WaitForSeconds(3.5f);
            Note("airborne: alt " + (j.Pos.y - JetO.y) + ", speed " + j.Speed + ", gear up " + (j.Model == null || j.Model.Find("Gear") == null || !j.Model.Find("Gear").gameObject.activeSelf));
            yield return snap("jets-06-climb-out", 0.5f);

            // The planes up close.
            var bomber = planes.Find(p => p.Kind == "bomber");
            var esc = planes.Find(p => p.Kind == "talonjet");
            if (bomber != null) { Look(bomber.Pos + bomber.Root.TransformDirection(new Vector3(22, 6, 26)), bomber.Pos); yield return snap("jets-07-bomber", 1f); }
            if (esc != null) { Look(esc.Pos + esc.Root.TransformDirection(new Vector3(-12, 4, 16)), esc.Pos); yield return snap("jets-08-talon-fighter", 1f); }
            Look(j.Pos + j.Root.TransformDirection(new Vector3(10, 3, 14)), j.Pos);
            yield return snap("jets-09-shrike", 1f);
            jetCamHold = false;

            // Behind the bomber, lock and fire.
            if (bomber != null)
            {
                j.Root.position = bomber.Pos - bomber.Fwd * 700 + Vector3.up * 30; j.Yaw = bomber.Yaw; j.Pitch = 0; j.Speed = 150;
                jetCam = j.Pos - j.Fwd * 24;
                for (int i = 0; i < 8; i++) yield return new WaitForSeconds(0.2f);
                Note("lock: on " + (lockOn != null) + " for " + lockFor + " ground " + lockGround);
                yield return snap("jets-10-lock", 0.2f);
                jetMissileTap = true;
                yield return new WaitForSeconds(1.2f);
                yield return snap("jets-11-missile-away", 0.2f);
                for (int i = 0; i < 20 && !bomber.Dead; i++) yield return new WaitForSeconds(0.2f);
                Note("bomber after missile: hp " + bomber.Hp + " dead " + bomber.Dead + ", missiles left " + jetMissiles);
                yield return snap("jets-12-bomber-down", 1f);
            }
            foreach (var p in planes.FindAll(p => p.Side == 1 && !p.Dead)) PlaneDown(p, p.Pos);
            yield return new WaitForSeconds(3f);
            Note("after kills: stage " + missionStage + ", bombers home " + bombersHome);
            j.Root.position = RunwayStart + new Vector3(300, 300, 1500); j.Yaw = 190; j.Pitch = 0;
            jetCam = j.Pos - j.Fwd * 24;
            yield return new WaitForSeconds(0.5f);
            Note("land button " + (landBtn != null && landBtn.gameObject.activeSelf));
            yield return snap("jets-13-land-button", 0.2f);
            jetLandTap = true;
            yield return new WaitForSeconds(8f);
            yield return snap("jets-14-final-approach", 0.2f);
            yield return new WaitForSeconds(9f);
            Note("landed: in jet " + InJet + ", mission " + mission + ", missions done " + Save.armyMissions);
            yield return snap("jets-15-debrief", 1.5f);
            Hud.CloseModal();

            // Dogfight: guns and flares.
            StartMission(17);
            j = myJet;
            jetTakeoff = 6; SetGear(j, false);
            var f = planes.Find(p => p.Kind == "talonjet");
            j.Root.position = RangeCenter + new Vector3(0, 700, 600); j.Yaw = 0; j.Pitch = 0; j.Speed = 160;
            if (f != null) { f.Root.position = j.Pos + Vector3.forward * 380; f.Root.rotation = Quaternion.Euler(0, 0, 0); f.Jink = Time.time + 99; f.Goal = f.Pos + Vector3.forward * 3000; }
            jetCam = j.Pos - j.Fwd * 24;
            jetGun = true;
            for (int i = 0; i < 8; i++) yield return new WaitForSeconds(0.2f);
            yield return snap("jets-16-guns", 0.1f);
            for (int i = 0; i < 10; i++) yield return new WaitForSeconds(0.2f);
            jetGun = false;
            Note("guns: fighter hp " + (f != null ? f.Hp : -1) + " dead " + (f != null && f.Dead));
            var shooter = planes.Find(p => p.Kind == "talonjet" && !p.Dead);
            if (shooter != null)
            {
                shooter.Root.position = j.Pos - j.Fwd * 900; shooter.Root.rotation = j.Root.rotation;
                LaunchMissile(shooter.Pos, shooter.Fwd, 220, j, 1);
                yield return new WaitForSeconds(0.6f);
                yield return snap("jets-17-missile-warning", 0.1f);
                jetFlareTap = true;
                yield return new WaitForSeconds(0.4f);
                Look(j.Pos + j.Root.TransformDirection(new Vector3(-30, 8, -40)), j.Pos - j.Fwd * 20);
                yield return snap("jets-18-flares", 0.1f);
                jetCamHold = false;
                yield return new WaitForSeconds(4f);
                Note("flares: hull " + j.Hp + "/" + j.MaxHp + ", flares left " + jetFlares + ", missiles in air " + shots3.Count);
            }
            Hud.CloseModal();

            // Strike: SAMs and the depot.
            StartMission(18);
            j = myJet;
            jetTakeoff = 6; SetGear(j, false);
            var sam = grounds.Find(g => g.Kind == "sam");
            var depot = grounds.Find(g => g.Kind == "depot");
            Note("strike: grounds " + grounds.Count + ", bombs " + jetBombs);
            if (depot != null)
            {
                Look(depot.Pos + new Vector3(60, 30, -70), depot.Pos);
                yield return snap("jets-19-depot", 1f);
            }
            if (sam != null)
            {
                Look(sam.Pos + new Vector3(18, 9, -22), sam.Pos + Vector3.up * 2);
                yield return snap("jets-20-sam-site", 1f);
                jetCamHold = false;
                var dir = Flat(sam.Pos - RangeCenter).normalized;
                j.Root.position = sam.Pos - dir * 1500 + Vector3.up * 600; j.Yaw = Quaternion.LookRotation(dir).eulerAngles.y; j.Pitch = 0; j.Speed = 150;
                jetCam = j.Pos - j.Fwd * 24;
                for (int i = 0; i < 8; i++) yield return new WaitForSeconds(0.2f);
                Note("ground lock: on " + (lockOn != null) + " ground " + lockGround + " for " + lockFor);
                yield return snap("jets-21-bomb-lock", 0.1f);
                jetBombTap = true;
                for (int i = 0; i < 40 && !sam.Dead; i++) yield return new WaitForSeconds(0.2f);
                Note("sam after bomb: dead " + sam.Dead + ", bombs left " + jetBombs);
                Look(sam.Pos + new Vector3(60, 40, -80), sam.Pos);
                yield return snap("jets-22-sam-hit", 0.5f);
                jetCamHold = false;
            }
            foreach (var g in grounds) HurtGround(g, 9999, g.Pos);
            yield return new WaitForSeconds(1f);
            Note("strike done: stage " + missionStage);

            // The range from high up.
            Look(RunwayStart + new Vector3(-600, 450, -500), RunwayStart + new Vector3(200, 0, 600));
            yield return snap("jets-23-range", 1.5f);
            Look(RunwayStart + new Vector3(90, 40, 60), RunwayStart + new Vector3(60, 0, -120));
            yield return snap("jets-24-strip-shelters", 1f);
            jetCamHold = false;

            // Into the ground: eject and wake up at camp.
            if (myJet != null) myJet.Root.position = RangeCenter + new Vector3(0, 30, 0); j.Pitch = 60; j.Speed = 200;
            yield return new WaitForSeconds(3.5f);
            Note("crash: deployed " + Deployed + ", in jet " + InJet + ", hp " + Save.hp);
            yield return snap("jets-25-ejected", 1f);
            Hud.CloseModal();
            if (Deployed) FlyBackToCamp();
            Note("back: in jet " + InJet + ", planes " + planes.Count + ", deployed " + Deployed + ", cam mode " + Rig.Mode + ", far " + Rig.Cam.farClipPlane);
            File.WriteAllText(Path.Combine(folder, "jets-report.txt"), log.ToString());
            LeaveOffice();
        }
    }
}
