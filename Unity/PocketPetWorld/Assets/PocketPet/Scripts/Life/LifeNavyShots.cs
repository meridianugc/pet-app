using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "navy": Port Ironwood, the destroyer as captain and as deck gunner, a fast-boat
    /// fight, the freighter hunt, the submarine at each depth, the periscope view, a torpedo hit and
    /// depth charges, and the station at night. Writes navy-report.txt.
    public partial class Life
    {
        IEnumerator NavyShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder();
            void Note(string s) { log.AppendLine(s); Debug.Log("[navy] " + s); }
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            Save.career = "army"; Save.army = 2; Save.armyRoute = "captain"; Save.careerLevel = 3; Save.perf = 70;
            Save.day = 8; Save.minute = 10 * 60; Save.endedDay = -1; Save.taskDay = -1; Save.lastWorkedDay = -1; Save.hiredDay = 1;
            You.Place(new Vector3(31, 0, -56.7f), 0);
            EnterOffice();
            Hud.CloseModal();
            ShipOut();
            yield return snap("navy-01-ship-out", 2f);
            Hud.CloseModal();
            yield return FlyOut();
            yield return snap("navy-02-missions", 3f);
            Hud.CloseModal();
            var m = deployMap;
            Note("map " + m.Id + " at " + m.O + ", walkable at spawn " + m.Grid.Walkable(HouseGrid.ToCell(m.FleetSpawn)) + ", pier walkable " + m.Grid.Walkable(HouseGrid.ToCell(m.O + new Vector3(25, 0, 100))) + ", water walkable " + m.Grid.Walkable(HouseGrid.ToCell(m.O + new Vector3(50, 0, 100))));
            DeployCamera(180);
            yield return snap("navy-03-on-the-quay", 2f);
            Rig.FollowTarget = null; Rig.Focus = m.O + new Vector3(70, 0, 50); Rig.Yaw = 200; Rig.Pitch = 30; Rig.Distance = 120; Rig.Snap();
            yield return snap("navy-04-station", 2.5f);
            Rig.Focus = m.O + new Vector3(48, 1, 18); Rig.Yaw = 180; Rig.Pitch = 16; Rig.Distance = 30; Rig.Snap();
            yield return snap("navy-05-hq", 2f);

            // Guard the harbor as the captain.
            StartMission(10);
            Note("harbor: ship " + (myShip != null) + " " + (myShip != null ? myShip.Kind : "") + ", model " + (myShip != null && myShip.Model != null) + ", ships " + ships.Count + ", hold fire " + holdFire);
            if (myShip != null && myShip.Model != null) Note("destroyer size " + Catalog.LocalBounds(myShip.Root, myShip.Model).size + ", turret " + (myShip.Turret != null) + ", gun " + (myShip.Gun != null));
            foreach (var r in ships) Note("  " + r.Kind + " side " + r.Side + " at " + (r.Pos - m.O) + " fits " + ShipFits(r, r.Pos, r.Yaw));
            yield return snap("navy-06-stalwart-alongside", 2f);
            Rig.FollowTarget = null; Rig.Focus = m.DestroyerBerth + new Vector3(0, 6, 10); Rig.Yaw = 240; Rig.Pitch = 10; Rig.Distance = 70; Rig.Snap();
            yield return snap("navy-07-pier-1", 2f);
            Rig.FollowTarget = shipCam; Rig.Yaw = 0; Rig.Pitch = 13; Rig.Distance = 62; Rig.Snap();
            // Steam out under the captain's stick (the test drives it like a thumb would).
            myShip.Path = null;
            var start = myShip.Pos;
            for (int i = 0; i < 40; i++) { MoveShip(myShip, 1, 0, 0.25f); yield return null; }
            Note("under way: moved " + Flat(myShip.Pos - start).magnitude + " m, speed " + myShip.Speed);
            myShip.Root.position = SP(30, 320); myShip.Yaw = 300; myShip.Speed = 8;
            yield return new WaitForSeconds(1.5f);
            Note("on station: stage " + missionStage + ", skiffs " + ships.FindAll(r => r.Kind == "skiff" && !r.Dead).Count);
            Rig.Yaw = 300; Rig.Snap();
            yield return snap("navy-08-under-way", 1.5f);
            var sk = ships.Find(r => r.Kind == "skiff" && !r.Dead);
            if (sk != null)
            {
                sk.Root.position = myShip.Pos + Quaternion.Euler(0, myShip.Yaw + 40, 0) * Vector3.forward * 70;
                Rig.FollowTarget = null; Rig.Focus = sk.Pos + Vector3.up; Rig.Yaw = myShip.Yaw + 200; Rig.Pitch = 10; Rig.Distance = 18; Rig.Snap();
            }
            for (int i = 0; i < 10; i++) yield return new WaitForSeconds(0.2f);
            yield return snap("navy-09-fast-boat", 1f);
            Note("fight: hold fire " + holdFire + ", hull " + myShip.Hp);
            Rig.FollowTarget = shipCam; Rig.Yaw = myShip.Yaw + 40; Rig.Pitch = 10; Rig.Distance = 55; Rig.Snap();
            for (int i = 0; i < 10; i++) yield return new WaitForSeconds(0.2f);
            yield return snap("navy-10-gunfight", 0.5f);
            foreach (var r in ships.FindAll(r => r.Side == 1)) HurtRig(r, 99999, r.Pos);
            yield return new WaitForSeconds(5f);
            Note("wave 2: stage " + missionStage + ", talon " + ships.FindAll(r => r.Side == 1 && !r.Dead).Count);
            var gb = ships.Find(r => r.Kind == "gunboat" && !r.Dead);
            if (gb != null) { Rig.FollowTarget = null; Rig.Focus = gb.Pos + Vector3.up * 3; Rig.Yaw = 30; Rig.Pitch = 12; Rig.Distance = 40; Rig.Snap(); }
            yield return snap("navy-11-gunboat", 2f);
            foreach (var r in ships.FindAll(r => r.Side == 1)) HurtRig(r, 99999, r.Pos);
            if (gb != null) { Rig.FollowTarget = null; Rig.Focus = gb.Pos + Vector3.up * 3; Rig.Yaw = 30; Rig.Pitch = 14; Rig.Distance = 45; Rig.Snap(); }
            for (int i = 0; i < 20; i++) yield return new WaitForSeconds(0.2f);
            yield return snap("navy-12-sinking", 1f);
            yield return new WaitForSeconds(2f);
            Note("cleared: stage " + missionStage);
            myShip.Root.position = m.DestroyerBerth + new Vector3(0, 0, 40);
            yield return new WaitForSeconds(0.5f);
            Note("home: stage " + missionStage + ", missions " + Save.armyMissions);
            yield return snap("navy-13-debrief", 1.5f);
            Hud.CloseModal();

            // Deck gunner on the freighter hunt.
            Save.armyRoute = "deckgunner";
            StartMission(11);
            BuildShipUi();
            var fr = ships.Find(r => r.Kind == "freighter");
            myShip.Root.position = fr.Pos + new Vector3(160, 0, -120); myShip.Yaw = 300;
            Rig.FollowTarget = shipCam; Rig.Yaw = Quaternion.LookRotation(Flat(fr.Pos - myShip.Pos)).eulerAngles.y; Rig.Pitch = 9; Rig.Distance = 48; Rig.Snap();
            for (int i = 0; i < 16; i++) yield return new WaitForSeconds(0.2f);
            yield return snap("navy-14-deck-gun", 0.5f);
            deckFire = true; yield return null; yield return null;
            yield return snap("navy-15-deck-gun-fires", 0.2f);
            Note("freighter: hp " + fr.Hp + ", gunboats " + ships.FindAll(r => r.Kind == "gunboat" && !r.Dead).Count + ", turret yaw " + myShip.TurretYaw);
            Rig.FollowTarget = null; Rig.Focus = fr.Pos + Vector3.up * 6; Rig.Yaw = 140; Rig.Pitch = 14; Rig.Distance = 80; Rig.Snap();
            yield return snap("navy-16-freighter", 2f);
            HurtRig(fr, 99999, fr.Pos);
            for (int i = 0; i < 25; i++) yield return new WaitForSeconds(0.2f);
            yield return snap("navy-17-freighter-sinking", 1f);
            Note("after: stage " + missionStage);
            Hud.CloseModal();
            FlyBackToCamp();

            // The submarine.
            Save.armyRoute = "subcrew";
            yield return FlyOut();
            Hud.CloseModal();
            m = deployMap;
            StartMission(13);
            Note("recon: sub " + (myShip != null && myShip.Kind == "sub") + ", model " + (myShip != null && myShip.Model != null) + ", periscope " + (myShip != null && myShip.Model != null && myShip.Model.Find("Periscope") != null));
            if (myShip != null && myShip.Model != null) Note("sub size " + Catalog.LocalBounds(myShip.Root, myShip.Model).size);
            Rig.FollowTarget = null; Rig.Focus = m.SubBerth + new Vector3(0, 4, 0); Rig.Yaw = 200; Rig.Pitch = 22; Rig.Distance = 50; Rig.Snap();
            yield return snap("navy-18-sub-pen", 2f);
            Rig.FollowTarget = shipCam; Rig.Yaw = 0; Rig.Pitch = 16; Rig.Distance = 50; Rig.Snap();
            myShip.Root.position = new Vector3(SP(20, 320).x, SubY(0), SP(20, 320).z); myShip.Yaw = 20; myShip.Speed = 6;
            yield return snap("navy-19-surfaced", 2f);
            SetDepth(1);
            for (int i = 0; i < 25; i++) yield return new WaitForSeconds(0.2f);
            Note("periscope depth: y " + (myShip.Pos.y - Workplace.SeaY));
            yield return snap("navy-20-periscope-depth", 0.5f);
            myShip.Root.position = m.Anchorage + new Vector3(-60, myShip.Pos.y - m.Anchorage.y, -330); myShip.Yaw = 10;
            yield return new WaitForSeconds(0.5f);
            Note("recon stage " + missionStage);
            ScopeOn();
            var tgt = ships.Find(r => r.Kind == "freighter");
            scopeYaw = Quaternion.LookRotation(Flat(tgt.Pos - myShip.Pos)).eulerAngles.y;
            for (int i = 0; i < 6; i++) yield return new WaitForSeconds(0.2f);
            yield return snap("navy-21-periscope", 0.5f);
            photoTap = true; yield return null; yield return null;
            var g = ships.Find(r => r.Kind == "gunboat");
            scopeYaw = Quaternion.LookRotation(Flat(g.Pos - myShip.Pos)).eulerAngles.y;
            yield return null;
            photoTap = true; yield return null; yield return null;
            Note("photos " + photos + ", stage " + missionStage);
            ScopeOff();
            Hud.CloseModal();
            EndMission();

            // Torpedo the freighter, and the gunboat's answer.
            StartMission(14);
            var f2 = ships.Find(r => r.Kind == "freighter");
            subDepth = 1;
            myShip.Root.position = new Vector3(f2.Pos.x + 30, SubY(1), f2.Pos.z - 230); myShip.Yaw = 0;
            ScopeOn();
            scopeYaw = Quaternion.LookRotation(Flat(f2.Pos - myShip.Pos)).eulerAngles.y;
            yield return new WaitForSeconds(0.5f);
            torpFire = true; yield return null; yield return null;
            ScopeOff();
            Rig.FollowTarget = null; Rig.Focus = myShip.Pos + (f2.Pos - myShip.Pos) * 0.3f; Rig.Yaw = Quaternion.LookRotation(Flat(f2.Pos - myShip.Pos)).eulerAngles.y + 30; Rig.Pitch = 22; Rig.Distance = 60; Rig.Snap();
            for (int i = 0; i < 12; i++) yield return new WaitForSeconds(0.2f);
            yield return snap("navy-22-torpedo-running", 0.5f);
            Note("torpedoes " + torps.Count + ", tubes " + tubes);
            for (int i = 0; i < 50 && torps.Count > 0; i++) yield return new WaitForSeconds(0.2f);
            Note("after torpedo: freighter hp " + f2.Hp + " dead " + f2.Dead);
            Rig.FollowTarget = null; Rig.Focus = f2.Pos + Vector3.up * 4; Rig.Yaw = 200; Rig.Pitch = 14; Rig.Distance = 70; Rig.Snap();
            yield return snap("navy-23-torpedo-hit", 1.5f);
            var hunter = ships.Find(r => r.Kind == "gunboat" && !r.Dead);
            if (hunter != null)
            {
                hunter.Root.position = myShip.Pos + new Vector3(30, 0, 10); hunter.Root.position = new Vector3(hunter.Pos.x, Workplace.SeaY, hunter.Pos.z);
                subDepth = 0; myShip.Root.position = new Vector3(myShip.Pos.x, SubY(0), myShip.Pos.z);
                yield return new WaitForSeconds(0.6f);
                subDepth = 2;
                for (int i = 0; i < 25; i++) yield return new WaitForSeconds(0.2f);
                Note("hunted: gunboat alert " + hunter.Spot + ", charges " + charges.Count + ", sub hull " + myShip.Hp);
                Rig.FollowTarget = null; Rig.Focus = hunter.Pos; Rig.Yaw = 100; Rig.Pitch = 20; Rig.Distance = 45; Rig.Snap();
                for (int i = 0; i < 6; i++) yield return new WaitForSeconds(0.2f);
                yield return snap("navy-24-depth-charges", 0.4f);
                Rig.FollowTarget = shipCam; Rig.Yaw = myShip.Yaw; Rig.Pitch = 30; Rig.Distance = 40; Rig.Snap();
                yield return snap("navy-25-deep", 1f);
            }
            Hud.CloseModal();
            // The station at night.
            EndMission();
            Save.minute = 22 * 60;
            yield return new WaitForSeconds(0.5f);
            Rig.FollowTarget = null; Rig.Focus = m.O + new Vector3(60, 2, 40); Rig.Yaw = 200; Rig.Pitch = 22; Rig.Distance = 90; Rig.Snap();
            yield return snap("navy-26-night", 2.5f);
            Save.minute = 10 * 60;
            FlyBackToCamp();
            Note("back: in ship " + InShip + ", ships " + ships.Count + ", deployed " + Deployed);
            File.WriteAllText(Path.Combine(folder, "navy-report.txt"), log.ToString());
            LeaveOffice();
        }
    }
}
