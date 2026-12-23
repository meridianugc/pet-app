using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "deploy": shipping out from Camp Ironwood, FOB Anvil, the town of Saltwell,
    /// each of the four missions in play, a debrief and the FOB at night. Writes
    /// deploy-report.txt with what was on the map at each step.
    public partial class Life
    {
        IEnumerator DeployShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder();
            void Note(string s) { log.AppendLine(s); Debug.Log("[deploy] " + s); }
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            Save.career = "army"; Save.army = 2; Save.armyRoute = "rifleman"; Save.careerLevel = 3; Save.perf = 70;
            Save.day = 8; Save.minute = 9 * 60 + 5; Save.endedDay = -1; Save.taskDay = -1; Save.lastWorkedDay = -1; Save.hiredDay = 1;
            Save.money = Mathf.Max(Save.money, 2000);
            You.Place(new Vector3(31, 0, -56.7f), 0);
            EnterOffice();
            Hud.CloseModal();
            var w = Camp;
            var brief = w.St["brief"];
            You.Place(brief.Stand, brief.Face);
            Rig.FollowTarget = null; Rig.Focus = brief.Stand + Vector3.up; Rig.Yaw = 10; Rig.Pitch = 30; Rig.Distance = 6f; Rig.Snap();
            ShipOut();
            yield return snap("deploy-01-ship-out", 2f);
            Hud.CloseModal();

            yield return FlyOut();
            yield return snap("deploy-02-missions", 3f);
            Hud.CloseModal();
            var m = deployMap;
            Note("map at " + m.O + ", squad " + squad.Count + ", grid walkable at spawn " + m.Grid.Walkable(HouseGrid.ToCell(m.FobSpawn)));

            // The base and the town from the air.
            Rig.FollowTarget = null; Rig.Focus = m.O + new Vector3(60, 0, 13); Rig.Yaw = 20; Rig.Pitch = 42; Rig.Distance = 48; Rig.Snap();
            yield return snap("deploy-03-fob", 2.5f);
            Rig.Focus = m.O + new Vector3(60, 0, 70); Rig.Yaw = 0; Rig.Pitch = 38; Rig.Distance = 90; Rig.Snap();
            yield return snap("deploy-04-saltwell", 2.5f);
            Rig.Focus = m.O + new Vector3(50, 2, 69); Rig.Yaw = 300; Rig.Pitch = 18; Rig.Distance = 22; Rig.Snap();
            yield return snap("deploy-05-main-street", 2f);

            // Patrol: walk the market with the squad, then the ambush.
            StartMission(0);
            yield return snap("deploy-06-gate", 2f);
            You.Place(m.Market + new Vector3(4, 0, 0), 270);
            for (int i = 0; i < squad.Count; i++) squad[i].Body.transform.position = m.Market + new Vector3(6.5f + (i / 2) * 2, 0, (i % 2 == 0 ? -1.4f : 1.4f));
            DeployCamera(270);
            yield return snap("deploy-07-market-patrol", 3f);
            Note("patrol stage " + missionStage + ", civilians " + civs.Count + ", hold fire " + holdFire);
            stageAt -= 20;   // skip the wait: the ambush starts now
            yield return new WaitForSeconds(0.5f);
            Note("after ambush: stage " + missionStage + ", Red Talon " + foes.FindAll(f => f.Team == 2 && f.Active).Count);
            gunOut = true;
            yield return snap("deploy-08-ambush", 3f);
            // Two of them go down, so the blood and the fallen show.
            var first = foes.Find(f => f.Team == 2 && f.Active);
            if (first != null) { lastShotFrom = You.transform.position + Vector3.up * 1.3f; lastShotPower = 1.6f; HitFoe(first, 500, first.Pos + Vector3.up * 1.2f); }
            Rig.FollowTarget = null; if (first != null) { Rig.Focus = first.Pos + Vector3.up * 0.5f; Rig.Yaw = 200; Rig.Pitch = 24; Rig.Distance = 7; Rig.Snap(); }
            yield return snap("deploy-09-talon-down", 2.5f);
            foreach (var f in foes.FindAll(f => f.Team == 2 && f.Active)) { lastShotPower = 1.2f; HitFoe(f, 500, f.Pos + Vector3.up * 1.2f); }
            yield return new WaitForSeconds(3f);
            Note("cleared: stage " + missionStage);
            You.Place(m.Briefing, 0);
            yield return new WaitForSeconds(0.5f);
            yield return snap("deploy-10-debrief", 2f);
            Hud.CloseModal();

            // Clear the compound.
            StartMission(1);
            You.Place(m.CompoundGate + new Vector3(0, 0, -20), 0);
            yield return new WaitForSeconds(0.5f);
            DeployCamera(10);
            Note("compound stage " + missionStage + ", Red Talon " + foes.FindAll(f => f.Team == 2 && f.Active).Count);
            yield return snap("deploy-11-compound", 3f);
            Rig.FollowTarget = null; Rig.Focus = m.O + new Vector3(93, 0, 86); Rig.Yaw = 200; Rig.Pitch = 40; Rig.Distance = 30; Rig.Snap();
            yield return snap("deploy-12-compound-air", 2f);
            foreach (var f in foes.FindAll(f => f.Team == 2 && f.Active)) HitFoe(f, 500, f.Pos + Vector3.up * 1.2f);
            yield return new WaitForSeconds(3f);
            You.Place(m.CacheSpot, 0);
            yield return new WaitForSeconds(0.5f);
            Rig.Focus = m.CacheSpot + Vector3.up; Rig.Yaw = 180; Rig.Pitch = 22; Rig.Distance = 8; Rig.Snap();
            yield return snap("deploy-13-cache", 1.5f);
            You.Place(m.CompoundGate + new Vector3(0, 0, -30), 0);
            chargeAt = Time.time;
            yield return new WaitForSeconds(0.2f);
            Rig.Focus = m.CacheSpot + Vector3.up * 3; Rig.Yaw = 190; Rig.Pitch = 20; Rig.Distance = 34; Rig.Snap();
            yield return snap("deploy-14-blast", 0.3f);
            Note("compound after blast: stage " + missionStage);
            Hud.CloseModal();

            // Rescue the aid worker.
            StartMission(2);
            You.Place(m.HostageRoom + new Vector3(4, 0, 14), 180);
            yield return new WaitForSeconds(0.5f);
            foreach (var f in foes.FindAll(f => f.Team == 2 && f.Active)) HitFoe(f, 500, f.Pos + Vector3.up * 1.2f);
            yield return new WaitForSeconds(3f);
            You.Place(m.HostageRoom + new Vector3(0, 0, 3.2f), 180);
            yield return new WaitForSeconds(0.5f);
            Note("rescue stage " + missionStage + ", hostage " + (hostage != null));
            Rig.FollowTarget = null; Rig.Focus = m.HostageRoom + new Vector3(0, 1.2f, 1.6f); Rig.Yaw = 20; Rig.Pitch = 26; Rig.Distance = 5; Rig.Snap();
            yield return snap("deploy-15-aid-worker", 2f);

            // Hold the line.
            StartMission(3);
            You.Place(m.RidgeTop, 0);
            yield return new WaitForSeconds(0.5f);
            stageAt -= 10; nextWaveAt = Time.time;
            yield return new WaitForSeconds(1f);
            Note("hold stage " + missionStage + ", wave " + waveNo + ", Red Talon " + foes.FindAll(f => f.Team == 2 && f.Active).Count);
            DeployCamera(0);
            gunOut = true;
            yield return snap("deploy-16-hold-the-line", 3f);
            Rig.FollowTarget = null; Rig.Focus = m.O + new Vector3(60, 0, 30); Rig.Yaw = 180; Rig.Pitch = 35; Rig.Distance = 40; Rig.Snap();
            yield return snap("deploy-17-hold-air", 2f);

            // The FOB at night.
            EndMission(); ClearFoes();
            Save.minute = 22 * 60; DayLight();
            m.Daylight(darkness);
            Rig.Focus = m.O + new Vector3(60, 0, 14); Rig.Yaw = 30; Rig.Pitch = 30; Rig.Distance = 40; Rig.Snap();
            yield return snap("deploy-18-fob-night", 2.5f);
            Save.minute = 10 * 60; DayLight();

            FlyBackToCamp();
            Note("home: deployed " + Deployed + ", issued gun back " + (Save.armyIssued < 0) + ", missions " + Save.armyMissions + ", medals " + string.Join("/", Save.armyMedals));
            yield return snap("deploy-19-back-at-camp", 2f);
            File.WriteAllText(Path.Combine(folder, "deploy-report.txt"), log.ToString());
            LeaveOffice();
        }
    }
}
