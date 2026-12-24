using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "veteran": officer promotions held back without missions, a General's operation,
    /// the discharge dial and ceremony, the benefits (free college, zero down, veteran pay), and
    /// Ironwood Security: founding it, the contracts, a morning's pay. Writes veteran-report.txt.
    public partial class Life
    {
        IEnumerator VeteranShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder();
            void Note(string s) { log.AppendLine(s); Debug.Log("[veteran] " + s); }
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            Save.career = "army"; Save.army = 2; Save.armyRoute = "rifleman"; Save.perf = 90;
            Save.day = 8; Save.minute = 10 * 60; Save.endedDay = -1; Save.taskDay = -1; Save.lastWorkedDay = -1; Save.hiredDay = 1;
            Save.money = Mathf.Max(Save.money, 60000);
            Save.vetTier = 0; Save.vetRank = -1; Save.ironwood = false; Save.ironwoodJobs.Clear(); Save.ironwoodGuards = 0;
            Save.careerLevel = 6; Save.armyMissions = 1;
            Note("Lieutenant with 1 mission ready for Captain: " + OfficerReady());
            Save.armyMissions = 4;
            Note("Lieutenant with 4 missions ready for Captain: " + OfficerReady());
            Save.careerLevel = 10; Save.armyMissions = 14;
            foreach (var m in new[] { "Combat Infantry Badge", "Bronze Star", "Army Commendation Medal", "Silver Star" }) if (!Save.armyMedals.Contains(m)) Save.armyMedals.Add(m);
            You.Place(new Vector3(31, 0, -56.7f), 0);
            EnterOffice();
            Hud.CloseModal();
            var w = Camp;
            var brief = w.St["brief"];
            You.Place(brief.Stand, brief.Face);
            Rig.FollowTarget = null; Rig.Focus = brief.Stand + Vector3.up; Rig.Yaw = 10; Rig.Pitch = 30; Rig.Distance = 6f; Rig.Snap();
            var cmd = brief.Get("Command an operation");
            Note("General: command act " + (cmd != null) + ", blocked '" + (cmd?.Blocked?.Invoke(Save) ?? "") + "', pay rate " + PayRate);
            OpenOperation();
            yield return snap("veteran-01-command", 2f);
            Hud.CloseModal();
            int before = Save.money;
            RunOperation(Operations[0].name, Operations[0].win, Operations[0].lose);
            yield return snap("veteran-02-operation", 2f);
            Hud.CloseModal();
            Note("operation: +$" + (Save.money - before) + ", again blocked '" + (cmd?.Blocked?.Invoke(Save) ?? "") + "'");
            OpenDischarge();
            yield return snap("veteran-03-discharge-ask", 2f);
            Hud.CloseModal();
            Discharge();
            yield return snap("veteran-04-discharge", 2.5f);
            Hud.CloseModal();
            Note("discharged: career '" + Save.career + "', tier " + Save.vetTier + ", rank " + Save.vetRank + ", medals " + string.Join(", ", Save.armyMedals) + ", at work " + AtWork);
            Note("veteran pay x" + VetPay.ToString("0.00") + ", tower down payment " + Down(0) + " of " + Price(0));
            var school = new Act { Name = "Enroll", Cost = 2500, School = true };
            Note("tuition " + CostOf(school) + " (was " + school.Cost + ")");
            // Main Street: the Army Recruiting door and the company.
            You.Place(DoorStand + new Vector3(0, 0, -1.5f), 0);
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null;
            Rig.Focus = DoorStand + Vector3.up * 1.5f; Rig.Yaw = 0; Rig.Pitch = 16; Rig.Distance = 12; Rig.Snap();
            OpenIronwood();
            yield return snap("veteran-05-found-ironwood", 2f);
            Hud.CloseModal();
            FoundIronwood(0);
            yield return snap("veteran-06-contracts", 2f);
            Hud.CloseModal();
            Save.ironwoodJobs.Add("bodyguard"); Save.ironwoodJobs.Add("exec");
            OpenContracts();
            yield return snap("veteran-07-contracts-running", 2f);
            Hud.CloseModal();
            Note("ironwood: guards " + Save.ironwoodGuards + ", busy " + GuardsBusy + ", rep " + Save.ironwoodRep + ", jobs " + string.Join(",", Save.ironwoodJobs));
            before = Save.money;
            IronwoodNewDay();
            Note("morning pay " + (Save.money - before) + ", earned " + Save.ironwoodEarned);
            yield return snap("veteran-08-morning-pay", 1.5f);
            OpenIronwood();
            yield return snap("veteran-09-company", 2f);
            Hud.CloseModal();
            File.WriteAllText(Path.Combine(folder, "veteran-report.txt"), log.ToString());
        }
    }
}
