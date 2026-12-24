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

        /// Test tour "armor": the tank, the Ram trucks and both Red Talon vehicles up close, then
        /// each armor mission with a shot or two of the fighting. Writes armor-report.txt.
        IEnumerator ArmorShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder();
            void Note(string s) { log.AppendLine(s); Debug.Log("[armor] " + s); }
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            Save.career = "army"; Save.army = 2; Save.armyRoute = "tankdriver"; Save.careerLevel = 3; Save.perf = 70;
            Save.day = 8; Save.minute = 10 * 60; Save.endedDay = -1; Save.taskDay = -1; Save.lastWorkedDay = -1; Save.hiredDay = 1;
            You.Place(new Vector3(31, 0, -56.7f), 0);
            EnterOffice();
            Hud.CloseModal();
            yield return FlyOut();
            yield return snap("armor-01-missions", 2.5f);
            Hud.CloseModal();
            var m = deployMap;

            // Convoy: the tank and both Rams at the gate.
            StartMission(4);
            Note("convoy: rigs " + armor.Count + ", tank " + (myTank != null) + ", model " + (myTank != null && myTank.Model != null) + ", turret " + (myTank != null && myTank.Turret != null) + ", gun " + (myTank != null && myTank.Gun != null));
            if (myTank != null && myTank.Model != null) { var b = Catalog.LocalBounds(myTank.Root, myTank.Model); Note("tank size " + b.size); }
            yield return snap("armor-02-tank-chase", 2.5f);
            Rig.FollowTarget = null; Rig.Focus = myTank.Pos + Vector3.up * 1.5f; Rig.Yaw = 220; Rig.Pitch = 14; Rig.Distance = 13; Rig.Snap();
            yield return snap("armor-03-tank-front", 1.5f);
            var ram = armor.Find(r => r.Kind == "ram");
            Rig.Focus = ram.Pos + Vector3.up * 1.4f; Rig.Yaw = 140; Rig.Pitch = 12; Rig.Distance = 10; Rig.Snap();
            yield return snap("armor-04-ram", 1.5f);
            // Drive the route a while (the tank follows its path for the shot).
            Save.armyRoute = "tankgunner";
            Rig.FollowTarget = myTank.Root; Rig.Yaw = 0; Rig.Pitch = 26; Rig.Distance = 13;
            for (int i = 0; i < 40; i++) yield return new WaitForSeconds(0.25f);
            Note("convoy after drive: stage " + missionStage + ", tank at " + (myTank.Pos - m.O) + ", rams at " + string.Join(" ", armor.FindAll(r => r.Kind == "ram").ConvertAll(r => (r.Pos - m.O).ToString())));
            yield return snap("armor-05-convoy-road", 2f);
            // Ambush: move everyone to the market and start it.
            myTank.Root.position = MP(61, 58); myTank.PathAt = 3;
            foreach (var r in armor.FindAll(r => r.Kind == "ram")) { r.Root.position = MP(60, 48 - armor.IndexOf(r) * 3); r.PathAt = 2; }
            yield return new WaitForSeconds(1f);
            Note("ambush: stage " + missionStage + ", technicals " + armor.FindAll(r => r.Kind == "technical").Count + ", foes " + foes.FindAll(f => f.Team == 2 && f.Active).Count);
            var tech = armor.Find(r => r.Kind == "technical");
            if (tech != null) { tech.Root.position = MP(76, 63); Rig.FollowTarget = null; Rig.Focus = tech.Pos + Vector3.up * 1.2f; Rig.Yaw = 300; Rig.Pitch = 12; Rig.Distance = 9; Rig.Snap(); }
            yield return snap("armor-06-technical", 2f);
            Rig.FollowTarget = myTank.Root; Rig.Yaw = 80; Rig.Pitch = 26; Rig.Distance = 13; Rig.Snap();
            for (int i = 0; i < 12; i++) yield return null;
            playerCannon = true;
            yield return null;
            yield return snap("armor-07-main-gun", 0.2f);
            foreach (var r in armor.FindAll(r => r.Side == 1)) HurtRig(r, 9999, r.Pos + Vector3.up);
            foreach (var f in foes.FindAll(f => f.Team == 2 && f.Active)) HitFoe(f, 500, f.Pos + Vector3.up);
            yield return new WaitForSeconds(1.5f);
            if (tech != null) { Rig.FollowTarget = null; Rig.Focus = tech.Pos + Vector3.up; Rig.Yaw = 300; Rig.Pitch = 18; Rig.Distance = 11; Rig.Snap(); }
            yield return snap("armor-08-wreck", 2f);
            Hud.CloseModal();

            // Roadblock.
            StartMission(5);
            myTank.Root.position = MP(76, 69); myTank.Yaw = 90; Rig.FollowTarget = myTank.Root; Rig.Yaw = 90; Rig.Pitch = 26; Rig.Distance = 13; Rig.Snap();
            yield return new WaitForSeconds(1f);
            Note("roadblock: stage " + missionStage + ", rigs " + armor.Count + ", foes " + foes.FindAll(f => f.Team == 2 && f.Active).Count + ", hull " + myTank.Hp);
            yield return snap("armor-09-roadblock", 2.5f);
            Hud.CloseModal();

            // Tank duel.
            StartMission(6);
            yield return new WaitForSeconds(0.5f);
            var enemy = armor.Find(r => r.Kind == "talontank");
            if (enemy != null) { enemy.Root.position = MP(86, 36); Rig.FollowTarget = null; Rig.Focus = enemy.Pos + Vector3.up * 1.5f; Rig.Yaw = 300; Rig.Pitch = 12; Rig.Distance = 13; Rig.Snap(); }
            yield return snap("armor-10-talon-tank", 2f);
            myTank.Root.position = MP(66, 32); myTank.Yaw = 80;
            Rig.FollowTarget = myTank.Root; Rig.Yaw = 80; Rig.Pitch = 26; Rig.Distance = 13; Rig.Snap();
            for (int i = 0; i < 16; i++) yield return new WaitForSeconds(0.2f);
            Note("duel: stage " + missionStage + ", hull " + myTank.Hp + ", talon tanks " + armor.FindAll(r => r.Kind == "talontank" && !r.Dead).Count);
            yield return snap("armor-11-duel", 2f);
            foreach (var r in armor.FindAll(r => r.Side == 1)) HurtRig(r, 9999, r.Pos + Vector3.up);
            yield return new WaitForSeconds(1.5f);
            if (enemy != null && enemy.Root != null) { Rig.FollowTarget = null; Rig.Focus = enemy.Pos + Vector3.up; Rig.Yaw = 250; Rig.Pitch = 16; Rig.Distance = 14; Rig.Snap(); }
            yield return snap("armor-12-burning", 2f);
            if (myTank != null && myTank.Root != null) myTank.Root.position = m.FobGate + new Vector3(4, 0, 8);
            yield return new WaitForSeconds(0.5f);
            Note("duel end: stage " + missionStage + ", missions " + Save.armyMissions);
            yield return snap("armor-13-debrief", 1.5f);
            Hud.CloseModal();
            FlyBackToCamp();
            Note("home: in tank " + InTank + ", rigs " + armor.Count);
            File.WriteAllText(Path.Combine(folder, "armor-report.txt"), log.ToString());
            LeaveOffice();
        }

        /// Test tour "heli": the Kite on the pad, flying as pilot, landing at the LZ, the drop, the
        /// door gunner's view, the medevac and the gun run. Writes air-report.txt.
        IEnumerator HeliShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder();
            void Note(string s) { log.AppendLine(s); Debug.Log("[air] " + s); }
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            Save.career = "army"; Save.army = 2; Save.armyRoute = "helipilot"; Save.careerLevel = 3; Save.perf = 70;
            Save.day = 8; Save.minute = 10 * 60; Save.endedDay = -1; Save.taskDay = -1; Save.lastWorkedDay = -1; Save.hiredDay = 1;
            You.Place(new Vector3(31, 0, -56.7f), 0);
            EnterOffice();
            Hud.CloseModal();
            yield return FlyOut();
            yield return snap("air-01-missions", 2.5f);
            Hud.CloseModal();
            var m = deployMap;
            StartMission(7);
            Note("insert: heli " + (myHeli != null) + ", model " + (myHeli != null && myHeli.Model != null) + ", rotor " + (myHeli != null && myHeli.Model != null && myHeli.Model.Find("Rotor") != null) + ", squad aboard " + squad.FindAll(a => a.Aboard).Count);
            if (myHeli != null && myHeli.Model != null) Note("heli size " + Catalog.LocalBounds(myHeli.Root, myHeli.Model).size);
            yield return snap("air-02-on-the-pad", 2f);
            // Take off and fly north (as the pilot would, by holding Up and pushing the stick).
            upDown = true;
            for (int i = 0; i < 12; i++) yield return new WaitForSeconds(0.2f);
            upDown = false;
            Note("after climb: alt " + heliAlt);
            myHeli.Root.position = MP(64, 60) + Vector3.up * heliAlt; heliVel = new Vector3(0, 0, 14);
            Rig.Yaw = 0; Rig.Pitch = 14; Rig.Distance = 22; Rig.Snap();
            yield return snap("air-03-flying", 1.5f);
            Rig.FollowTarget = null; Rig.Focus = myHeli.Pos; Rig.Yaw = 120; Rig.Pitch = 8; Rig.Distance = 16; Rig.Snap();
            yield return snap("air-04-kite-close", 1f);
            Rig.FollowTarget = myHeli.Root; Rig.Yaw = 0; Rig.Pitch = 16; Rig.Distance = 20;
            // Land at the LZ.
            heliVel = Vector3.zero; heliAlt = 0.5f; myHeli.Root.position = lz + Vector3.up * 0.5f;
            downDown = true;
            for (int i = 0; i < 12; i++) yield return new WaitForSeconds(0.2f);
            downDown = false;
            Note("landed: stage " + missionStage + ", landedFor " + landedFor + ", squad out " + squad.FindAll(a => !a.Aboard && a.Body != null && a.Body.gameObject.activeSelf).Count + ", foes " + foes.FindAll(f => f.Team == 2 && f.Active).Count);
            yield return snap("air-05-drop", 2f);
            // Climb back up to cover them.
            heliAlt = 20; myHeli.Root.position = MP(82, 78) + Vector3.up * 20;
            Rig.Yaw = 40; Rig.Pitch = 22; Rig.Distance = 22; Rig.Snap();
            for (int i = 0; i < 10; i++) yield return new WaitForSeconds(0.2f);
            yield return snap("air-06-cover", 1.5f);
            playerRockets = true; yield return null; yield return null;
            yield return snap("air-07-rockets", 0.3f);
            foreach (var f in foes.FindAll(f => f.Team == 2 && f.Active)) HitFoe(f, 500, f.Pos + Vector3.up);
            yield return new WaitForSeconds(3.5f);
            Note("cleared: stage " + missionStage);
            heliAlt = 0; myHeli.Root.position = Helipad; heliVel = Vector3.zero;
            for (int i = 0; i < 8; i++) yield return new WaitForSeconds(0.2f);
            Note("home: stage " + missionStage + ", mission " + mission);
            yield return snap("air-08-debrief", 1.5f);
            Hud.CloseModal();

            // Door gunner on the gun run.
            Save.armyRoute = "doorgunner";
            StartMission(9);
            RefreshHeliButtons();
            heliAlt = 20; myHeli.Root.position = MP(40, 40) + Vector3.up * 20;
            for (int i = 0; i < 15; i++) yield return new WaitForSeconds(0.2f);
            Note("gunrun: heli at " + (myHeli.Pos - m.O) + ", path " + myHeli.PathAt + ", technicals " + armor.FindAll(r => r.Kind == "technical" && !r.Dead).Count);
            var tech = armor.Find(r => r.Kind == "technical");
            Rig.FollowTarget = myHeli.Root; if (tech != null) Rig.Yaw = Quaternion.LookRotation(Flat(tech.Pos - myHeli.Pos)).eulerAngles.y; Rig.Pitch = 24; Rig.Distance = 12; Rig.Snap();
            gunDown = true;
            for (int i = 0; i < 6; i++) yield return null;
            yield return snap("air-09-door-gun", 0.3f);
            gunDown = false;
            foreach (var r in armor.FindAll(r => r.Side == 1)) HurtRig(r, 9999, r.Pos + Vector3.up);
            yield return new WaitForSeconds(1.5f);
            if (tech != null) { Rig.FollowTarget = null; Rig.Focus = tech.Pos; Rig.Yaw = 200; Rig.Pitch = 30; Rig.Distance = 18; Rig.Snap(); }
            yield return snap("air-10-gun-trucks-burning", 2f);
            Hud.CloseModal();

            // Medevac as the pilot: the wounded man at the market.
            Save.armyRoute = "helipilot";
            StartMission(8);
            RefreshHeliButtons();
            if (wounded != null) { Rig.FollowTarget = null; Rig.Focus = wounded.transform.position + Vector3.up; Rig.Yaw = 160; Rig.Pitch = 20; Rig.Distance = 6; Rig.Snap(); }
            yield return snap("air-11-wounded", 2f);
            heliAlt = 0.4f; myHeli.Root.position = lz + Vector3.up * 0.4f; heliVel = Vector3.zero;
            Rig.FollowTarget = myHeli.Root; Rig.Yaw = 300; Rig.Pitch = 18; Rig.Distance = 22; Rig.Snap();
            for (int i = 0; i < 25; i++) yield return new WaitForSeconds(0.2f);
            Note("medevac: stage " + missionStage + ", landedFor " + landedFor);
            yield return snap("air-12-market-lz", 1f);
            Hud.CloseModal();
            FlyBackToCamp();
            Note("back: in heli " + InHeli + ", rigs " + armor.Count);
            File.WriteAllText(Path.Combine(folder, "air-report.txt"), log.ToString());
            LeaveOffice();
        }
    }
}
