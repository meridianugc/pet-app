using System;
using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// Screenshot tour of the Army career: the recruiting office, the contract, all of boot
    /// camp (played by itself), the route picker, then a normal day on base.
    public partial class Life
    {
        IEnumerator ArmyShots(Func<string, float, IEnumerator> snap)
        {
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            if (AtWork) LeaveOffice();
            Save.career = ""; Save.army = 0;
            Save.day = 1; Save.minute = 10 * 60;
            Save.money = Mathf.Max(Save.money, 2000);

            // The recruiting office on Main Street.
            var door = new Vector3(31, 0, -56.7f);
            You.Place(door + new Vector3(-1.2f, 0, -2.6f), 20);
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Bounds = Town.CamBounds;
            Rig.Focus = new Vector3(31, 2.2f, -55); Rig.Yaw = 350; Rig.Pitch = 16; Rig.Distance = 15;
            Rig.Snap();
            yield return snap("army-01-recruiting", 3f);
            OpenEnlist();
            yield return snap("army-02-enlist", 1.2f);
            Hud.CloseModal();

            // Boot camp, start to finish.
            Save.career = "army"; Save.army = 1; Save.careerLevel = 0; Save.perf = 55; Save.hiredDay = Save.day; Save.taskDay = -1; Save.endedDay = -1;
            yield return BootCamp(snap);
            Hud.CloseModal();

            // The Jobs app now shows your rank and route.
            OpenJobs();
            yield return snap("army-16-jobs", 1.2f);
            Hud.CloseModal();

            // A regular weekday on base.
            Save.day = 8; Save.minute = 9 * 60 + 5; Save.endedDay = -1; Save.taskDay = -1; Save.lastWorkedDay = -1; Save.careerLevel = 4; Save.perf = 78;
            You.Place(door, 0);
            EnterOffice();
            var w = Camp;
            Rig.FollowTarget = null;
            Rig.Focus = w.O + new Vector3(27, 0, 16); Rig.Yaw = 8; Rig.Pitch = 46; Rig.Distance = 46;
            Rig.Snap();
            yield return snap("army-17-base", 3.5f);
            Rig.Focus = w.O + new Vector3(30, 1, 26); Rig.Yaw = 340; Rig.Pitch = 34; Rig.Distance = 15;
            yield return snap("army-18-barracks", 1.5f);
            // The buildings from outside, on foot, and the way in.
            Rig.FollowTarget = null;
            foreach (var (at, to, shot) in new[] { (new Vector3(24, 0, 1), new Vector3(33, 2, 6), "front"), (new Vector3(24.6f, 0, 18.4f), new Vector3(32, 2, 13), "side"), (new Vector3(23.5f, 0, 17.6f), new Vector3(33, 2, 24), "barracks"), (new Vector3(30, 0, 1.6f), new Vector3(30, 1.5f, 8), "door"), (new Vector3(31, 0, 8.6f), new Vector3(28, 1.4f, 3), "inside") })
            {
                You.Place(w.O + at, 0); var eye = w.O + at + Vector3.up * 1.7f; var way = w.O + to - eye; Rig.Mode = CameraRig.View.Overview; Rig.Distance = 0.01f; Rig.Focus = eye; Rig.Yaw = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg; Rig.Pitch = -Mathf.Asin(way.normalized.y) * Mathf.Rad2Deg; Rig.Snap();
                yield return snap("army-18-outside-" + shot, 1.5f);
            }
            var brief = w.St["brief"];
            You.Place(brief.Stand, brief.Face);
            Rig.Focus = brief.Stand + Vector3.up; Rig.Yaw = 10; Rig.Pitch = 40; Rig.Distance = 8f;
            Rig.Snap();
            yield return snap("army-19-command-post", 1.5f);
            Decide(ArmyOrders[0], _ => { });
            yield return snap("army-20-orders", 1.2f);
            Hud.CloseModal(); ResumeAfterDecision();
            var sim = w.St["train"];
            You.Place(sim.Stand, sim.Face);
            Rig.Focus = sim.Stand + new Vector3(0.6f, 1, 1); Rig.Yaw = 10; Rig.Pitch = 40; Rig.Distance = 7;
            Rig.Snap();
            yield return snap("army-21-simulators", 1.5f);
            Save.endedDay = Save.day;   // no end-of-day card over the night shot
            Save.minute = 21 * 60;
            DayLight(); w.Daylight(darkness);
            Rig.Focus = w.O + new Vector3(20, 0, 16); Rig.Yaw = 20; Rig.Pitch = 38; Rig.Distance = 36;
            Rig.Snap();
            yield return snap("army-22-base-night", 2f);
            Save.minute = 10 * 60;
            DayLight();
            LeaveOffice();
            Save.career = ""; Save.army = 0;
        }
    }
}
