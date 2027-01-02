using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// How far you are in the story. It never holds money or anything you own: the story can't touch those.
    [Serializable]
    public class StorySave
    {
        public int next;                 // the mission you're up to
        public int playing = -1, step;   // the one you're in the middle of, and the last checkpoint you reached in it
        public bool again;               // playing a finished one for a better score
        public int bits;                 // what's done in a part you can do in any order
        public List<string> picks = new List<string>();   // what you chose, for people to bring up later
        public int[] medals = new int[56];                // the best of each: 1 no restarts, 2 quick, 4 the mission's own
        public int fails; public float time; public bool style = true;     // this time through
        public int respect;              // in Maple City
        public int[] west = new int[5];  // and west of the tunnel: the coast, Los Angeles, the desert, Texas, the mountains
        public bool copied;              // the save was put aside before the story began

        public void Fix()
        {
            picks ??= new List<string>();
            if (medals == null || medals.Length < 56) { var m = new int[56]; if (medals != null) Array.Copy(medals, m, medals.Length); medals = m; }
            if (west == null || west.Length < 5) west = new int[5];
        }
    }

    /// "Untouchable", the story. A mission is a list of parts, and every part is a checkpoint: go down or get caught and
    /// you're back at the start of the part, with nothing taken from you. Missions start with a phone call. The parts are
    /// ordinary coroutines, but this runs them itself (see StepStory), so failing one stops it on the spot.
    /// The missions: LifeFall1-3.cs. Calls, scenes and the goal card: LifeStoryStage.cs. Cars: LifeStoryCars.cs.
    public partial class Life
    {
        class Mission
        {
            public string Name, Art, Medal, MedalArt; public float Par = 480;
            public Who From; public Func<IEnumerator> Call; public Func<IEnumerator>[] Parts;
            public Func<bool> When;                 // only calls when this is true (after dark)
            public Func<Vector3> At;                // where it starts, for the map
            public string Text;                     // what they write if you don't pick up
            public int Act;                         // 0 at home, 1 to 5 west of the tunnel
            public bool Side, Dirty; public int Pay;   // not the story: work somebody pays for (LifeOddJobs.cs)
        }

        /// All of them, act after act.
        Mission[] tales; Mission[] Tales
        {
            get
            {
                if (tales != null) return tales; var all = new List<Mission>(); int act = 0;
                foreach (var set in new[] { FallMissions(), TideMissions(), LightsMissions(), DryMissions(), HornMissions(), WhiteMissions() }) { foreach (var m in set) { m.Act = act; all.Add(m); } act++; }
                all.AddRange(OddJobs()); return tales = all.ToArray();
            }
        }
        static readonly (string name, string art, string where)[] ActNames = { ("The Fall", "cityscape", "Maple City"), ("High Tide", "person-surfing", "Malibu and Santa Monica"), ("Bright Lights", "clapper-board", "Los Angeles"), ("Dry Lake", "desert", "Palmdale and Lancaster"), ("Longhorn", "barn", "Dallas and ranch country"), ("Whiteout", "snow-capped-mountain", "Steamboat and Breckenridge") };
        StorySave Tale => Save.story;

        readonly Stack<IEnumerator> storyRun = new Stack<IEnumerator>();
        string storyFail; float storyWait = 45; int storyBroke;
        bool storyTest;                             // the test tour runs it by hand
        bool StoryOn => Tale.playing >= 0;
        bool Playing(int m) => Tale.playing == m;
        bool Picked(string what) => Tale.picks.Contains(what);
        void Pick_(string what, params string[] others) { if (Tale.again) return; foreach (var o in others) Tale.picks.Remove(o); if (!Tale.picks.Contains(what)) Tale.picks.Add(what); }

        // Where a restart puts you.
        Vector3 backAt; float backYaw; bool backCar;
        void Mark(Vector3 at, float yaw, bool car = false) { backAt = at; backYaw = yaw; backCar = car; }
        void MarkHere() { bool car = InCar && MyCar != null; Mark(MePos, car ? MyCar.transform.eulerAngles.y : You.transform.eulerAngles.y, car); }

        /// You've made it: that's when somebody wants it.
        bool StoryReady => Save.created && Save.carClaimed && Tale.next < StoryCount && (Save.day >= 6 || Save.day >= 2 && Save.money + Save.dirty >= 20000);

        /// A good moment for a call: nothing else has hold of you.
        bool StoryFree => !InFight && !Hud.Busy && !AtWork && !InTower && raidStage == 0 && jobKind < 0 && creator == null && !Locked && !InPrison && !Deployed && !InPlane && !InHeli && !InTank && !InShip && !InJet
            && !Sniping && !dying && !InBootCamp && !armyScript && !testing && !garageRide && !onCoaster && (string.IsNullOrEmpty(Save.abroad) && You.transform.position.z > -5000 || Tale.next >= 8 && Abroad.Here != null && Abroad.Here == Abroad.Coast) && !boating && !You.Lying && Save.jail == "" && brawls.Count == 0
            && !ScoreOn && !wedOn && !kidScene && !nightOn && race == RacePhase.Off;      // nor a big job, a wedding, a night out or a street race

        void StoryTick()
        {
            if (Town == null || (Shooting && !storyTest)) return;
            StageTick(); StoryCarsTick(Time.deltaTime); SeaTick(Time.deltaTime); SteedTick(); if (clockEnd > 0 && Time.time > clockEnd) { clockEnd = 0; StoryFail(clockWhy); } WalkersTick(); LeftoversTick();
            // Out of the West in the middle of a part there: it waits for you at its last checkpoint, and shows you the way back.
            if (StoryOn && partWest && Abroad.Here != Abroad.Coast && storyFail == null && !sceneOn) { partWest = false; storyRun.Clear(); HangUp(); TidyPart(); storyRun.Push(Play(Tale.playing)); }
            if (storyRun.Count > 0 || storyFail != null) { if (StoryOn) Tale.time += Time.deltaTime; StepStory(); return; }
            if (StoryOn) { TidyPart(); MarkHere(); storyRun.Push(Play(Tale.playing)); return; }      // back in the game: on from the last checkpoint
            if (!StoryReady || storyTest) return;
            if (StoryFree) storyWait -= Time.unscaledDeltaTime;
            if (storyWait > 0 || !StoryFree || Speed == 0) return;
            var m = Tales[Tale.next]; if (m.When != null && !m.When()) { storyWait = 20; return; }
            storyRun.Push(Ring(Tale.next));
        }

        /// One frame of the story: the innermost coroutine runs until it wants to wait.
        void StepStory()
        {
            if (storyFail != null) { string why = storyFail; storyFail = null; if (StoryOn) { storyRun.Clear(); storyRun.Push(Failed(why)); } }
            for (int guard = 0; guard < 60 && storyRun.Count > 0; guard++)
            {
                var top = storyRun.Peek(); bool more;
                try { more = top.MoveNext(); }
                catch (Exception e)
                {
                    // A broken part never leaves you stuck: try it again once, then go on to the next.
                    Broke("Story " + Tale.playing + "." + Tale.step, e); storyRun.Clear(); CloseScene(); TidyPart();
                    if (StoryOn && ++storyBroke > 1) { storyBroke = 0; Tale.step++; Tale.bits = 0; }
                    return;
                }
                if (storyRun.Count == 0 || storyRun.Peek() != top) continue;      // it stopped the story, or started something else
                if (!more) { storyRun.Pop(); continue; }
                if (top.Current is IEnumerator inner) { storyRun.Push(inner); continue; }
                return;
            }
        }

        void StoryFail(string why) { if (StoryOn && storyFail == null) { storyFail = why; failWhy = why + ", at " + MePos.x.ToString("0") + "," + MePos.z.ToString("0"); } }
        string failWhy = "";      // for the tests

        /// Down, or in cuffs. True when it happened in the story: you're back at the checkpoint, no bill, no fine, nothing taken.
        bool StoryCaught(string why)
        {
            if (!StoryOn || Deployed || UnderFight || InPrison) return false;
            Gore.Clean(You.Look); yourLimp = 0; Save.bloodOn = 0; Save.hp = 100; StoryFail(why); return true;
        }

        bool partWest;

        /// Everything after act 1 happens west of the tunnel.
        IEnumerator GoWest()
        {
            while (Abroad.Here != Abroad.Coast || Abroad.Coast.Spots.Count == 0)
            {
                if (Abroad.Here == null) { var way = WestDive.Mouth + new Vector3(-6, 0, 0); way.y = 0; if (goalAt == null || Flat(goalAt.Value - way).magnitude > 1) Goal("motorway", "Take I-10 west, through the tunnel to Santa Monica", way, "I-10 West"); }
                else if (chipText.text != "Fly home first, then take I-10 west") Goal("airplane", "Fly home first, then take I-10 west");
                yield return null;
            }
            if (Hud.Dial == null && goalAt != null) ClearWaypoint(false, true); goalAt = null;
        }

        IEnumerator Play(int m)
        {
            var def = Tales[m]; StoryChip(true); partWest = false;
            while (Tale.step < def.Parts.Length)
            {
                if (def.Act != 0) { yield return GoWest(); partWest = true; }
                MarkHere(); yield return def.Parts[Mathf.Max(0, Tale.step)](); storyBroke = 0;
                partWest = false; LeavePart(); Tale.step++; Tale.bits = 0; if (!Shooting) Save.Write();
            }
            yield return Passed(m);
        }

        void StartMission(int m, bool again)
        {
            CopySave(); GiveGun();
            var s = Tale; s.playing = m; s.step = s.bits = s.fails = 0; s.time = 0; s.style = true; s.again = again; storyBroke = 0;
            storyRun.Clear(); storyRun.Push(Play(m)); if (!Shooting) Save.Write();
        }

        /// Not now. The mission waits, and they call again.
        void StopStory()
        {
            partWest = false; storyRun.Clear(); storyFail = null; CloseScene(); TidyPart(); StoryChip(false); HangUp(); bool again = Tale.again; Tale.playing = -1; Tale.step = Tale.bits = 0; Tale.again = false; storyWait = again ? 240 : 420;
            if (Save.wanted > 0) { Save.wanted = 0; ClearCruisers(); } if (!Shooting) Save.Write();
        }

        /// The whole life is put aside once before the story begins.
        void CopySave()
        {
            if (Tale.copied || Shooting) return; Tale.copied = true;
            try { Save.Write(); string from = System.IO.Path.Combine(Application.persistentDataPath, "life.json"); System.IO.File.Copy(from, System.IO.Path.Combine(Application.persistentDataPath, "life-before-story.json"), true); }
            catch (Exception e) { Debug.LogWarning("[PocketLife] Could not copy the save: " + e.Message); }
        }

        void GiveGun()
        {
            if (Save.guns.Count == 0) { int g = Arms.OfType(Arms.Pistol, true)[0]; Save.guns.Add(g); Save.gun = g; }
            if (Save.gun >= 0) { int a = Arms.Guns[Save.gun].Ammo; Save.ammo[a] = Mathf.Max(Save.ammo[a], 90); }
        }

        IEnumerator Failed(string why)
        {
            Tale.fails++; CloseScene(); HangUp(); StoryChip(false);
            var dark = Dark(why, true); for (float t = 0; t < 0.5f; t += Time.unscaledDeltaTime) { Shade(dark, t / 0.5f); yield return null; }
            Shade(dark, 1); TidyPart(); ClearFoes(); ClearBrawls(); ClearCruisers(); Save.wanted = 0; lostFor = 0; gunOut = firing = false; reloadUntil = 0; Save.hp = 100; fistsOn = false; Hud.CloseModal();
            if (InCar && MyCar != null)
            {
                MyCar.Stop();
                if (backCar) { MyCar.transform.SetPositionAndRotation(Footing(backAt), Quaternion.Euler(0, backYaw, 0)); }
                else { var c = Curb(backAt); MyCar.transform.SetPositionAndRotation(c.at, Quaternion.Euler(0, c.yaw, 0)); ExitCar(); You.ResetAll(); You.Place(backAt, backYaw); }
                MendMine(); Rig.Snap();
            }
            else
            {
                if (You.Look.Limp) Gore.GetUp(You.Look, false);
                You.ResetAll();
                if (backCar) { var c = Curb(backAt); if (MyCar != null && Save.carClaimed && !boating && !superOut) { CutArrival(MyCar); MyCar.Stop(); MyCar.transform.SetPositionAndRotation(c.at, Quaternion.Euler(0, c.yaw, 0)); SaveCar(); PlaceCarThing(); } You.Place(Footing(Spot(c.at + Quaternion.Euler(0, c.yaw, 0) * Vector3.right * 3, 0.5f)), c.yaw); }
                else You.Place(backAt, backYaw);
                Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.ShoulderFrom(You.transform.eulerAngles.y); Rig.Snap();
            }
            for (float t = 0; t < 1.7f; t += Time.unscaledDeltaTime) yield return null;
            storyRun.Clear(); storyRun.Push(Play(Tale.playing)); StartCoroutine(Lift(dark));
        }

        IEnumerator Passed(int m)
        {
            if (Tales[m].Side) { yield return OddDone(m); yield break; }
            var def = Tales[m]; var s = Tale; int won = (s.fails == 0 ? 1 : 0) | (s.time < def.Par ? 2 : 0) | (s.style ? 4 : 0); bool first = !s.again; int before = s.medals[m]; s.medals[m] |= won | 8;
            int more = 0; for (int i = 0; i < 3; i++) if ((won & 1 << i) != 0 && (before & 1 << i) == 0) more++; int respect = (first ? 40 : 0) + more * 10; if (def.Act == 0) s.respect += respect; else s.west[def.Act - 1] += respect;
            partWest = false; float time = s.time; s.playing = -1; s.step = s.bits = 0; s.again = false; if (first) s.next = Mathf.Max(s.next, m + 1); storyWait = 150; storyRun.Clear();
            StoryChip(false); ClearWaypoint(false, true); if (!Shooting) Save.Write();
            storyRun.Push(PassCard(m, won, respect, time)); yield break;
        }

        // ---------- Things a part puts in the world ----------

        readonly List<GameObject> storyThings = new List<GameObject>(), storyOld = new List<GameObject>(); float oldClock;
        T Mine_<T>(T c) where T : Component { storyThings.Add(c.gameObject); return c; }

        /// The end of a part: whoever and whatever it brought is let go, and goes away once you aren't looking.
        void LeavePart()
        {
            NoClock(); pilot = Pilot.None; seaHounds.Clear(); storyOld.AddRange(storyThings); storyThings.Clear(); wheels.Clear(); hounds.Clear(); GoalBar(-1, default); ClearWaypoint(false, true);
            foreach (var f in foes) f.Story = false;
        }

        /// Everything it brought, gone now (behind a black screen).
        void TidyPart()
        {
            westLook = null; Unwatch();
            NoClock(); pilot = Pilot.None; seaHounds.Clear(); if (boating && InCar && MyCar == storyBoat) { MyCar.Stop(); ExitCar(); }
            if (jetOut) JetOver(); if (InCar && steed != null && MyCar == steed) { MyCar.Stop(); ExitCar(); } if (bullOn) BullOver(); herd.Clear(); sledders.Clear(); Storm(0); steed = null; LeaveSky(); storyWalk.Clear(); foreach (var g in storyThings) Drop(g); storyThings.Clear(); foreach (var g in storyOld) Drop(g); storyOld.Clear(); wheels.Clear(); hounds.Clear();
            for (int i = foes.Count - 1; i >= 0; i--) if (foes[i].Story) { Remove(foes[i]); foes.RemoveAt(i); }
            GoalBar(-1, default); if (Town != null && waypoint != null && wayQuiet) ClearWaypoint(false, true);
        }

        void Drop(GameObject g)
        {
            if (g == null) return; if (g.TryGetComponent<Car>(out var c)) { Car.All.Remove(c); hurtCars.Remove(c); }
            if (g.TryGetComponent<Avatar>(out var a)) { var b = brawls.Find(x => x.Who == a); if (b != null) { b.Hold.Gone = null; Loose(b); brawls.Remove(b); } }
            Destroy(g);
        }

        void LeftoversTick()
        {
            if (storyOld.Count == 0 || (oldClock -= Time.deltaTime) > 0) return; oldClock = 0.7f;
            for (int i = storyOld.Count - 1; i >= 0; i--)
            {
                var g = storyOld[i]; if (g != null) { float d = Flat(g.transform.position - MePos).magnitude; if (d < 25 || d < 120 && InView(g.transform.position)) continue; if (g.TryGetComponent<Avatar>(out var a) && Taken.On(a) && d < 60) continue; }
                Drop(g); storyOld.RemoveAt(i);
            }
        }

        // ---------- Places ----------

        static Vector3 Footing(Vector3 p) { p.y = PocketPet.Town.GroundY(p.x, p.z, p.z < -5000 ? p.y : Mathf.Max(0, p.y)); return p; }

        /// The nearest open ground to there: room all round, outside, not in the road unless asked for.
        Vector3 Spot(Vector3 near, float room = 0.7f, bool road = true)
        {
            bool away = near.z < -5000; float level = near.y, feet = Abroad.Feet; near.y = 0; if (away) Abroad.Feet = level;
            for (int ring = 0; ring < 34; ring++)
            {
                int n = ring == 0 ? 1 : 6 + ring * 3;
                for (int i = 0; i < n; i++)
                {
                    var p = near + Quaternion.Euler(0, i * 360f / n + ring * 17, 0) * Vector3.forward * ring * 0.8f; bool ok = Town.Walkable(p) && !Town.RoomAt(p, out _, out _) && (road || !Town.OnRoad(p));
                    for (int k = 0; ok && k < 8; k++) ok = Town.Walkable(p + Quaternion.Euler(0, k * 45, 0) * Vector3.forward * room);
                    if (ok) { Abroad.Feet = feet; if (away) p.y = PocketPet.Town.GroundY(p.x, p.z, level); return p; }
                }
            }
            Abroad.Feet = feet; if (away) near.y = PocketPet.Town.GroundY(near.x, near.z, level); return near;
        }

        /// A spot at the side of the nearest street, and which way a car there faces.
        (Vector3 at, float yaw) Curb(Vector3 near)
        {
            EnsureRoadGraph(); int e = CurbNear(near, out var stop, out _); if (e < 0) return (Spot(near, 2.5f), 0);
            Vector3 a = rNodes[rEdges[e].A].P, b = rNodes[rEdges[e].B].P, dir = Flat(b - a).normalized; if (Vector3.Dot(Right(dir), Flat(near) - stop) < 0) { dir = -dir; (a, b) = (b, a); }
            float len = Flat(b - a).magnitude, t = Mathf.Clamp(Vector3.Dot(stop - a, dir), Mathf.Min(9, len * 0.4f), len - Mathf.Min(9, len * 0.4f)), side = Mathf.Max(0, rEdges[e].Road.Width / 2 - 1.35f);
            for (int k = 0; k < 8; k++)
            {
                float s = Mathf.Clamp(t + (k % 2 == 0 ? 1 : -1) * (k + 1) / 2 * 6, 6, Mathf.Max(6, len - 6)); var p = a + dir * s + Right(dir) * side; p.y = near.y; p = Footing(p);
                if (!Car.All.Exists(c => c != null && (c.transform.position - p).sqrMagnitude < 28)) return (p, Quaternion.LookRotation(dir).eulerAngles.y);
            }
            { var p = a + dir * t + Right(dir) * side; p.y = near.y; a = Footing(p); } return (a, Quaternion.LookRotation(dir).eulerAngles.y);
        }

        static float Yaw(Vector3 from, Vector3 to) { var d = Flat(to - from); return d.sqrMagnitude < 1e-4f ? 0 : Quaternion.LookRotation(d).eulerAngles.y; }

        // ---------- Little pieces parts are made of ----------

        static IEnumerator Hold_(float seconds) { while ((seconds -= Time.deltaTime) > 0) yield return null; }

        /// Go there. On foot when it matters.
        IEnumerator GetTo(Vector3 at, float near, bool foot = false)
        {
            bool told = false;
            while (true)
            {
                float d = Flat(MePos - at).magnitude; if (d < near && !(foot && InCar) && !Inside) break;
                if (foot && InCar && d < near + 26 && !told) { told = true; GoalText("Get out and walk over"); }
                yield return null;
            }
            ClearWaypoint(false, true);
        }

        Foe Bad(Vector3 at, int gun, float hp, bool calm, string name = "Crane's man", Vector3? around = null)
        {
            var f = SpawnFoe(0, Spot(at), gun, hp, true, 1, 1, name); f.Mission = f.Story = true; if (calm) MakeCalm(f, around ?? at); return f;
        }

        int BadLeft => foes.FindAll(f => f.Story && f.Active).Count;
        bool StoryLoud => foes.Exists(f => f.Story && f.Active && !f.Calm);

        /// Until they're all down or gone.
        IEnumerator Clear_(string icon, string text)
        {
            int shown = -1;
            while (true) { int n = BadLeft; if (n == 0) break; if (n != shown) { shown = n; Goal(icon, text + "  " + n + " left"); } yield return null; }
        }

        // ---------- What the rest of the game asks ----------

        /// The mission waiting for you, for the map.
        bool StoryPin(out Vector3 at, out string name)
        {
            at = default; name = null; if (Town == null || StoryOn || !StoryReady) return false; var m = Tales[Tale.next]; if (m.At == null || Tale.next == 0 && storyWait > 0) return false;
            at = m.Act > 0 && Abroad.Here != Abroad.Coast ? WestDive.Mouth : m.At(); name = m.Name; return Abroad.Here == null || m.Act > 0 && Abroad.Here == Abroad.Coast;
        }
    }
}
