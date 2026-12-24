using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Walk-in doors. Every building you can go into works like a real door: walk into the
    /// doorway and you're through, inside or back out, with no menu. Tapping a door (or your
    /// car) does the obvious thing right away; press and hold for everything else.
    public partial class Life
    {
        /// The one obvious action of a door or a car. A tap does it straight away.
        static readonly HashSet<string> PrimaryActs = new HashSet<string>
        {
            "Go inside", "Go to work", "Go bowling", "Go up to your floor",
            "Go outside", "Leave the club", "Leave the shop", "Leave work", "Leave",
            "Go out to the street", "Go out to Summit Street", "Take the stairs up", "Go back to the house",
            "Drive", "Drive the Phantom", "Take the elevator", "Ride the bike", "Ride the dirt bike",
        };

        static bool IsDoorAct(Act a) => a != null && !a.Hidden && PrimaryActs.Contains(a.Name) && !a.Name.StartsWith("Drive") && !a.Name.StartsWith("Ride the ");

        readonly List<Thing> doors = new List<Thing>();
        readonly Dictionary<Thing, bool> doorArmed = new Dictionary<Thing, bool>();
        float doorScan;
        Vector3 doorLastPos;
        float doorToastAt;

        /// A tap on a door or your car: go through it or get in, no menu. False if it's locked
        /// (the menu then shows why, plus the other choices like a tour).
        bool TryPrimary(Thing t)
        {
            if (t == null || t.Menu != null) return false;
            var a = t.Acts.Find(x => !x.Hidden && PrimaryActs.Contains(x.Name));
            if (a == null) return false;
            if ((a.Blocked?.Invoke(Save) ?? PowerBlock(t)) != null || !CanBuy(Save, CostOf(a))) return false;
            You.Enqueue(t, a);
            if (Speed == 0) SetSpeed(1);
            Sfx("ui_pluck_001", 0.35f);
            return true;
        }

        void DoorsTick()
        {
            if (You == null || InCar || You.Bike != null || towerRide || Sniping || InBootCamp || armyScript || creator != null) { if (You != null) doorLastPos = You.transform.position; return; }
            var me = You.transform.position;

            doorScan -= Time.unscaledDeltaTime;
            bool jumped = (me - doorLastPos).sqrMagnitude > 64;   // just went through a door somewhere
            doorLastPos = me;
            if (doorScan <= 0 || jumped)
            {
                doorScan = 3;
                doors.Clear();
                foreach (var t in FindObjectsOfType<Thing>())
                    if (t.Acts.Exists(IsDoorAct)) doors.Add(t);
            }
            if (jumped) foreach (var d in doors) if (Flat(d.Stand - me).magnitude < 3f) doorArmed[d] = false;

            if (Hud.Busy || You.Current != null) return;
            bool pushing = Hud.Stick != null && Hud.Stick.Value.sqrMagnitude > 0.01f;
            foreach (var d in doors)
            {
                if (d == null || !d.gameObject.activeInHierarchy) continue;
                float dist = Flat(d.Stand - me).magnitude;
                if (dist > 2.2f) { doorArmed[d] = true; continue; }
                if (!pushing || dist > 0.9f || !doorArmed.TryGetValue(d, out bool armed) || !armed) continue;
                // Only when you're walking into it, not past it.
                if (Mathf.Abs(Mathf.DeltaAngle(You.transform.eulerAngles.y, d.Face)) > 65) continue;
                doorArmed[d] = false;
                WalkThrough(d);
                return;
            }
        }

        void WalkThrough(Thing d)
        {
            var a = d.Acts.Find(IsDoorAct);
            if (a == null) return;
            string why = a.Blocked?.Invoke(Save) ?? PowerBlock(d);
            if (why == null && !CanBuy(Save, CostOf(a))) why = "Not enough money (needs $" + CostOf(a) + ").";
            if (why != null)
            {
                if (Time.unscaledTime - doorToastAt > 2) { Toast(why, true); doorToastAt = Time.unscaledTime; }
                return;
            }
            if (CostOf(a) > 0) Spend(CostOf(a), a.Name);
            if (!string.IsNullOrEmpty(a.Line)) Say(a.Line);
            Sfx("ui_click_002", 0.45f);
            Complete(new Sim.Job { Thing = d, Act = a, Step = Sim.Job.Phase.Leave });
            if (a.Name != "Take the elevator") StepThrough();       // that one opens the floor dial; you walk in once you pick
        }

        /// After a door: take a step or two away from it, so you walk in (or out) instead of
        /// standing frozen on the mat.
        void StepThrough()
        {
            if (InCar || You == null || !You.gameObject.activeInHierarchy) return;
            var me = You.transform.position;
            Thing near = null; float best = 4;
            foreach (var t in FindObjectsOfType<Thing>())
            {
                if (!t.Acts.Exists(IsDoorAct)) continue;
                float dd = Flat(t.transform.position - me).magnitude;
                if (dd < best) { best = dd; near = t; }
            }
            Vector3 dir = near != null ? Flat(me - near.transform.position) : Vector3.zero;
            if (dir.magnitude < 0.2f) dir = Flat(You.transform.forward);
            if (dir.sqrMagnitude < 0.01f) return;
            var to = me + dir.normalized * 1.5f;
            if (near != null) doorArmed[near] = false;
            You.WalkTo(to);
        }

        void OnDoorFinished(Sim.Job j)
        {
            if (IsDoorAct(j.Act) && j.Act.Name != "Take the elevator") StepThrough();
        }

    }
}
