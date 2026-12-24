using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "theaters": the ship-out dial with three towns, then Kessel in the snow and Tamaru
    /// in the jungle: the base, the town from the air, the main street, a house close up, the
    /// compound, a patrol with the squad in theater camo, a tank, and the town at night.
    /// Writes theaters-report.txt.
    public partial class Life
    {
        IEnumerator TheaterShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder();
            void Note(string s) { log.AppendLine(s); Debug.Log("[theaters] " + s); }
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            Save.career = "army"; Save.army = 2; Save.armyRoute = "rifleman"; Save.careerLevel = 3; Save.perf = 70;
            Save.day = 8; Save.minute = 10 * 60; Save.endedDay = -1; Save.taskDay = -1; Save.lastWorkedDay = -1; Save.hiredDay = 1;
            You.Place(new Vector3(31, 0, -56.7f), 0);
            EnterOffice();
            Hud.CloseModal();
            ShipOut();
            yield return snap("theaters-01-ship-out", 2f);
            Hud.CloseModal();
            string[] tag = { "", "snow", "jungle" };
            for (int t = 1; t <= 2; t++)
            {
                string n = "theaters-" + tag[t] + "-";
                Save.minute = 10 * 60;
                theater = t;
                yield return FlyOut();
                yield return snap(n + "01-missions", 3f);
                Hud.CloseModal();
                var m = deployMap;
                Note(tag[t] + ": map " + m.Id + " theme " + m.Theme + " " + m.BaseName + "/" + m.TownName + " at " + m.O + ", squad " + squad.Count + ", walkable spawn " + m.Grid.Walkable(HouseGrid.ToCell(m.FobSpawn)) + ", camo " + Camo + ", sound " + theaterClip + ", snow " + (theaterSnow != null && theaterSnow.isPlaying));
                Rig.FollowTarget = null; Rig.Focus = m.O + new Vector3(60, 0, 13); Rig.Yaw = 20; Rig.Pitch = 42; Rig.Distance = 48; Rig.Snap();
                yield return snap(n + "02-base", 2.5f);
                Rig.Focus = m.O + new Vector3(60, 0, 70); Rig.Yaw = 0; Rig.Pitch = 38; Rig.Distance = 90; Rig.Snap();
                yield return snap(n + "03-town", 2.5f);
                Rig.Focus = m.O + new Vector3(50, 2, 69); Rig.Yaw = 300; Rig.Pitch = 18; Rig.Distance = 22; Rig.Snap();
                yield return snap(n + "04-main-street", 2f);
                Rig.Focus = m.O + new Vector3(30, 3, 62); Rig.Yaw = 200; Rig.Pitch = 12; Rig.Distance = 16; Rig.Snap();
                yield return snap(n + "05-house", 1.5f);
                Rig.Focus = m.O + new Vector3(96, 2, 92); Rig.Yaw = 200; Rig.Pitch = 30; Rig.Distance = 34; Rig.Snap();
                yield return snap(n + "06-compound", 1.5f);
                Rig.Focus = m.O + new Vector3(60, 0, 52); Rig.Yaw = 180; Rig.Pitch = 8; Rig.Distance = 30; Rig.Snap();
                yield return snap(n + "07-edge", 1.5f);
                StartMission(0);
                You.Place(m.Market + new Vector3(4, 0, 0), 270);
                for (int i = 0; i < squad.Count; i++) squad[i].Body.transform.position = m.Market + new Vector3(6.5f + (i / 2) * 2, 0, (i % 2 == 0 ? -1.4f : 1.4f));
                DeployCamera(270);
                yield return snap(n + "08-patrol", 3f);
                Note("  patrol stage " + missionStage + ", civilians " + civs.Count + ", objective '" + objectiveText + "'");
                EndMission();
                var tank = SpawnRig("tank", 0, m.O + new Vector3(60, 0, 40), 20);
                Rig.FollowTarget = null; Rig.Focus = tank.Pos + Vector3.up; Rig.Yaw = 220; Rig.Pitch = 14; Rig.Distance = 12; Rig.Snap();
                yield return snap(n + "09-tank", 1.5f);
                ClearArmor();
                Save.minute = 22 * 60;
                yield return new WaitForSeconds(0.6f);
                Rig.Focus = m.O + new Vector3(55, 2, 69); Rig.Yaw = 320; Rig.Pitch = 22; Rig.Distance = 40; Rig.Snap();
                yield return snap(n + "10-night", 2f);
                Note("  night sound " + theaterClip);
                FlyBackToCamp();
                Note("  back: deployed " + Deployed + ", sound " + theaterClip);
            }
            Save.minute = 10 * 60;
            File.WriteAllText(Path.Combine(folder, "theaters-report.txt"), log.ToString());
            LeaveOffice();
        }
    }
}
