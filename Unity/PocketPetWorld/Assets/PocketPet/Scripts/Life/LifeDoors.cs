using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Walk-in doors. Every building you can go into works like a real door: walk into the
    /// doorway, anywhere across its width, and you're through, inside or back out, with no menu
    /// and no tap. Tapping a door (or your car) does the obvious thing right away; press and hold
    /// for everything else. Vault doors are the exception: those you open yourself.
    /// A new door needs a Thing with a Stand, a Face and a BoxCollider as wide as the doorway, and
    /// an act named like the ones below or with Door = true. It's found by itself.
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

        static bool IsPrimary(Act a) => !a.Hidden && (a.Door || PrimaryActs.Contains(a.Name));
        static bool IsDoorAct(Act a) => a != null && IsPrimary(a) && !a.Name.StartsWith("Drive") && !a.Name.StartsWith("Ride the ");

        const float DoorArm = 2.2f, DoorAngle = 65;

        readonly List<Thing> doors = new List<Thing>();
        /// Doors you've stepped away from (or let go of the stick near): walking into one takes you through.
        readonly HashSet<Thing> doorArmed = new HashSet<Thing>();
        float doorScan;
        Vector3 doorLastPos;
        float doorToastAt;

        /// Not a door up on the street while you're in the garage under it, or the other way round.
        bool SameSideOfGround(Thing t) => Inside || Vessel.Reaches(t) && (Manor.In(t.transform.position) && !Basement.In(t.transform.position) && Basement.Here == null ? Inside || Lab.Down == t.transform.position.y < Lab.Deck + 2.5f : (Basement.Here != null) == Basement.In(t.transform.position));

        string DoorBlock(Thing t, Act a) => a.Blocked?.Invoke(Save) ?? PowerBlock(t) ?? (CanBuy(Save, CostOf(a)) ? null : "Not enough money (needs $" + CostOf(a) + ")");

        /// A tap on a door or your car: go through it or get in, no menu. False if it's locked
        /// (the menu then shows why, plus the other choices like buying the place).
        bool TryPrimary(Thing t)
        {
            if (t == null || t.Menu != null) return false;
            var a = t.Acts.Find(x => IsPrimary(x) && x.Name != "Take a tour" && DoorBlock(t, x) == null);
            if (a == null) return false;
            You.Use(t, a);
            if (Speed == 0) SetSpeed(1);
            Sfx("ui_pluck_001", 0.35f);
            return true;
        }

        /// Where you are in a doorway: how far to the side of its opening (0 = in front of it), and how
        /// far past the spot in front of it you've come (negative = still walking up).
        static (float beside, float past) InDoorway(Thing d, Vector3 me)
        {
            var turn = Quaternion.Euler(0, d.Face, 0);
            Vector3 ahead = turn * Vector3.forward, across = turn * Vector3.right;
            var to = Flat(me - d.Stand);
            const float least = 1.1f, shoulder = 0.35f;        // half a narrow doorway, and brushing past the frame
            float lo = -least, hi = least, side = Vector3.Dot(to, across);
            var box = d.GetComponent<Collider>();
            if (box != null)
            {
                var b = box.bounds;
                float mid = Vector3.Dot(Flat(b.center - d.Stand), across), half = Mathf.Abs(across.x) * b.extents.x + Mathf.Abs(across.z) * b.extents.z;
                // A tap area much bigger than a doorway, or off to one side, doesn't say where the opening is.
                if (half < 3.3f && Mathf.Abs(mid) < 2.5f) { lo = Mathf.Min(lo, mid - half - shoulder); hi = Mathf.Max(hi, mid + half + shoulder); }
            }
            return (PocketPet.Num.Max(lo - side, side - hi, 0), Vector3.Dot(to, ahead));
        }

        void DoorsTick()
        {
            if (You == null || InCar || Aloft || You.Bike != null || towerRide || garageRide || Sniping || InBootCamp || armyScript || creator != null) { if (You != null) doorLastPos = You.transform.position; return; }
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
                doorArmed.RemoveWhere(t => t == null);
                VisitTick();
            }
            if (jumped) foreach (var d in doors) if (Flat(d.Stand - me).magnitude < 4) doorArmed.Remove(d);

            if (Hud.Busy || You.Current != null) return;
            bool pushing = Hud.Stick != null && Hud.Stick.Value.sqrMagnitude > 0.01f;
            // The way you're walking, which in first person isn't always the way you face.
            float heading = pushing ? Rig.Yaw + Mathf.Atan2(Hud.Stick.Value.x, Hud.Stick.Value.y) * Mathf.Rad2Deg : You.transform.eulerAngles.y;
            Thing into = null; float nearest = float.MaxValue;
            foreach (var d in doors)
            {
                if (d == null || !d.gameObject.activeInHierarchy) continue;
                var off = Flat(d.Stand - me);
                if (off.sqrMagnitude > 36) { doorArmed.Add(d); continue; }
                if (Hall.In != null && Mathf.Abs(d.Stand.y - Hall.FootY) > 2) continue;      // on the other floor
                if (!SameSideOfGround(d)) continue;
                var (beside, past) = InDoorway(d, me);
                bool at = beside <= 0 && past > -0.7f && past < 1.6f;
                // Ready again once you've stepped back from it, or let go of the stick beside it.
                if (!at && (!pushing || off.magnitude > DoorArm)) { doorArmed.Add(d); continue; }
                if (!at || !pushing || !doorArmed.Contains(d)) continue;
                // Only when you're walking into it, not past it.
                if (Mathf.Abs(Mathf.DeltaAngle(Rig.Eyes ? heading : You.transform.eulerAngles.y, d.Face)) > DoorAngle) continue;
                // Two side by side (a shop's front door and its elevator): the one you're more in front of.
                if (off.sqrMagnitude < nearest) { nearest = off.sqrMagnitude; into = d; }
            }
            if (into == null) return;
            doorArmed.Remove(into); WalkThrough(into);
        }

        void WalkThrough(Thing d)
        {
            // The first way in that's open: a home that isn't yours yet lets you look round it instead.
            var a = d.Acts.Find(x => IsDoorAct(x) && DoorBlock(d, x) == null);
            if (a == null)
            {
                a = d.Acts.Find(IsDoorAct);
                if (a != null && Time.unscaledTime - doorToastAt > 2) { Toast(DoorBlock(d, a), true); doorToastAt = Time.unscaledTime; }
                return;
            }
            if (CostOf(a) > 0) Spend(CostOf(a), a.Name);
            if (!string.IsNullOrEmpty(a.Line)) Say(a.Line);
            Sfx("ui_click_002", 0.45f);
            var from = You.transform.position;
            Complete(new Sim.Job { Thing = d, Act = a, Step = Sim.Job.Phase.Leave });
            Through(a, from);
        }

        void OnDoorFinished(Sim.Job j)
        {
            if (IsDoorAct(j.Act)) Through(j.Act, doorLastPos);
        }

        void Through(Act a, Vector3 from)
        {
            if (a.Dial || You == null || InCar) return;       // you walk in once you've picked a floor
            // Behind your shoulder, look the way you came out, so holding the stick up keeps you
            // walking instead of turning you back into the door.
            float yaw = You.transform.eulerAngles.y;
            if ((You.transform.position - from).sqrMagnitude > 64 && Rig.Shoulder && Mathf.Abs(Mathf.DeltaAngle(Rig.Yaw, yaw)) > 60) { Rig.ShoulderFrom(yaw); Rig.Snap(); }
            StepThrough();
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
                if (!t.Acts.Exists(IsDoorAct) || !SameSideOfGround(t) || Hall.In != null && Mathf.Abs(t.Stand.y - Hall.FootY) > 2) continue;
                float dd = Flat(t.transform.position - me).magnitude;
                if (dd < best) { best = dd; near = t; }
            }
            Vector3 dir = near != null ? Flat(me - near.transform.position) : Vector3.zero;
            if (dir.magnitude < 0.2f) dir = Flat(You.transform.forward);
            if (dir.sqrMagnitude < 0.01f) return;
            var to = me + dir.normalized * 1.5f;
            if (near != null) doorArmed.Remove(near);
            You.WalkTo(to);
        }

        // ---------- Looking round a place you don't work ----------

        /// The job whose workplace you've walked into as a visitor, or null.
        string visitJob;

        /// In off the street, to look round, chat, or ask the boss for a job.
        void VisitWork(string id)
        {
            var room = JobRoom(id);
            if (room == null) return;
            if (id == "police" && GoToCourt()) return;
            visitJob = id; ShopIn = room;
            You.ResetAll();
            You.Grid = room.Grid;
            You.Place(room.Entry, 90);
            MochiAway = true;
            Rig.Mode = CameraRig.View.Overview;
            Rig.FollowTarget = null;
            Rig.Bounds = room.Bounds;
            Rig.Focus = room.Center; Rig.Yaw = 0; Rig.Pitch = 50; Rig.Distance = 17;
            Rig.Snap();
            Rig.EnterRoom(60);
            Sfx("ui_open_002", 0.5f);
            var c = Careers.Find(id);
            if (Save.career == id) Toast(WorkBlocked(Save) ?? c.Short);
            else if (Save.First("visit-" + id)) Toast(c.Short + ". Look around, or talk to " + c.BossFirst + " about a job.");
        }

        void LeaveVisit()
        {
            var c = Careers.Find(visitJob);
            visitJob = null; ShopIn = null;
            var at = new Vector3(c.DoorX, 0, c.DoorZ);
            You.ResetAll();
            You.Grid = null;
            You.Place(at, c.DoorFace + 180);
            Rig.Mode = CameraRig.View.Overview;
            Rig.Bounds = Town.CamBounds;
            Rig.Focus = at; Rig.Yaw = 0; Rig.Pitch = 42; Rig.Distance = 22;
            Rig.FollowTarget = You.transform;
            Rig.Snap();
        }

        /// Visitors can talk to people and use the restroom. The rest is for the staff.
        string VisitorBlock(Thing t)
        {
            if (visitJob == null || ShopIn == null || t == null || !ShopIn.Things.Contains(t)) return null;
            return t == ShopIn.Exit || t == ShopIn.Boss || t == ShopIn.Restroom || ShopIn.Crew.Contains(t) ? null : "Staff only";
        }

        /// You were early (or just got hired here): once the place opens, you're at work.
        void VisitTick()
        {
            if (visitJob == null) return;
            if (ShopIn == null) { visitJob = null; return; }
            if (EvIn != null) return;
            if (visitJob != Save.career || WorkBlocked(Save) != null || Hud.Busy || You.Current != null) return;
            var p = You.transform.position; float yaw = You.transform.eulerAngles.y;
            visitJob = null; ShopIn = null;
            EnterOffice();
            You.Place(p, yaw);
        }
    }
}
