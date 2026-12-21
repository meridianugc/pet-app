using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// The walk-in skyscrapers: anyone can walk into Aurora Financial Center, the Kestrel Building
    /// and Northgate Tower, ride the elevator or climb the fire stairs to any floor, wander the
    /// offices, closets, restrooms and break rooms, and set up the rifle at any window (or on the
    /// roof) to watch the street. Halden and The Vantage work the same way for their owner.
    public partial class Life
    {
        static string TowerName(int kind) => Town.TowerStyles[Mathf.Clamp(kind, 0, 4)].name;

        /// Public towers let anyone go to any floor; Halden and The Vantage need you to own them.
        bool TowerOpen(int kind) => kind >= 2 || (kind == 0 ? R.office : R.apts);

        bool climbing;
        float raidNext = -1; int raidSpawn;

        /// Wanted (two badges or more) inside a tower: police come up the elevator and the stairs
        /// to whatever floor you're on. Change floors and they follow a few seconds later.
        bool RaidHere => InTower && Save.wanted >= 2 && !climbing;

        void RaidTick()
        {
            if (!RaidHere || towerRide || Sniping) { if (!InTower || Save.wanted < 2) raidNext = -1; return; }
            if (raidNext < 0)
            {
                raidNext = Time.time + 6;
                lostFor = 0;
                Toast("Police are coming into " + TowerName(towerIn) + "! Fight, keep moving between floors, or get into the janitor's coveralls.", true);
                return;
            }
            if (Time.time < raidNext) return;
            var me = You.transform.position;
            int cops = foes.FindAll(f => f.Team == 1 && f.Active && Flat(f.Pos - me).magnitude < 40).Count;
            if (cops >= Mathf.Min(Save.wanted + 1, 5)) { raidNext = Time.time + 2; return; }
            var stairs = TT("stairs");
            bool lift = raidSpawn++ % 2 == 0 || stairs == null;
            var at = (lift ? Tower.CabOutside : stairs.Stand) + new Vector3(Random.Range(-0.6f, 0.6f), 0, Random.Range(-0.8f, 0f));
            if (!WalkableHere(at)) at = lift ? Tower.CabOutside : stairs.Stand;
            SpawnFoe(1, at, Save.wanted >= 4 ? 4 : Save.wanted >= 3 ? 2 : 0, 55 + Save.wanted * 10, false);
            if (cops == 0) { Sfx("ui_error_004", 0.4f); Hud.Say(lift ? "Police off the elevator!" : "Police out of the stairwell!", Hud.Coral, 1.4f); }
            raidNext = Time.time + 3.2f;
        }

        /// A new floor: the officers on the old one are left behind, and the next ones follow you up.
        void RaidNewFloor()
        {
            if (Save.wanted < 2) return;
            ClearFoes();
            raidNext = Time.time + 8;
            Toast("You lost them for a moment. They're coming up after you.");
        }
        int climbFloor;

        // ---------- What every floor of a public tower does ----------

        void HighriseActs(int kind, int f)
        {
            Thing t;
            string name = TowerName(kind);
            if ((t = TT("receptionist")) != null)
            {
                t.Add(new Act { Name = "Sign in as a visitor", Minutes = 2, Move = "Write", Line = "Hi, I'm here for a meeting upstairs.", Done = "Visitor badge on. Elevators and stairs are behind the turnstiles." });
                t.Add(new Act { Name = "Ask who's in the building", Minutes = 1, OnDone = l => l.HighriseDirectory(kind) });
            }
            if ((t = TT("guard")) != null)
            {
                t.Add(new Act { Name = "Chat with security", Minutes = 5, Main = Need.Social, Gain = 40, Move = "Talk", Line = "Quiet day?", OnDone = l => l.Toast(l.GuardLine(kind)) });
            }
            if ((t = TT("directory")) != null)
                t.Add(new Act { Name = "Read the directory", Minutes = 1, OnDone = l => l.HighriseDirectory(kind) });
            if ((t = TT("coffee")) != null)
                t.Add(new Act { Name = f == 1 ? "Buy a coffee · $5" : "Pour a coffee", Minutes = 6, Cost = f == 1 ? 5 : 0, Main = Need.Energy, Gain = 55, Also = new[] { (Need.Bladder, -20f) }, Prop = "mug", Line = f == 1 ? "Medium drip, please." : "Nobody will miss one cup.", Done = "That hit the spot." });
            if ((t = TT("restroom")) != null)
            {
                t.Add(new Act { Name = "Use the restroom", Minutes = 6, Main = Need.Bladder, Gain = 600, Sound = "impactSoft_medium_000" });
                t.Add(new Act { Name = "Wash up", Minutes = 5, Main = Need.Hygiene, Gain = 160, Move = "Wipe" });
            }
            if ((t = TT("closet")) != null)
            {
                t.Add(new Act
                {
                    Name = "Put on janitor coveralls", Minutes = 4, Anim = "pickup", Loop = false, Line = "Nobody looks twice at the janitor.",
                    Blocked = s => s.wanted == 0 && s.heat < 5 ? "Nobody's looking for you right now" : s.disguiseDay == s.day ? "You already changed once today" : null,
                    OnDone = l => l.JanitorDisguise(),
                });
                t.Add(new Act { Name = "Take a cart and mop the hall", Minutes = 30, Pay = 18, Move = "Wipe", Prop = "brush", Line = "Might as well look busy.", Done = "Floor's spotless. A manager slipped you $18." });
            }
            if (f == 1) { var exit = TT("exit"); if (exit != null) exit.Title = "Front doors · " + name; }
        }

        string GuardLine(int kind)
        {
            string[] lines =
            {
                "\"Elevators run all night. Stairs are behind the red door if you like the exercise.\"",
                "\"Twenty-four floors and a roof. Don't go up there without a reason.\"",
                "\"Floor five is a construction site this month. Hard hats only.\"",
                "\"I've seen it all from this desk. Mostly people losing their badges.\"",
            };
            return "Security: " + lines[(Save.day + kind) % lines.Length];
        }

        void HighriseDirectory(int kind)
        {
            var lines = new List<string>();
            for (int f = 25; f >= 1; f--) lines.Add((f == 1 ? "L" : f.ToString()) + "  " + Workplace.HighriseTenant(kind, f));
            Hud.OpenModal(TowerName(kind) + " directory", new Vector2(1100, 700), out var body);
            var a = Ui.Label("A", body, string.Join("\n", lines.GetRange(0, 13)), 19, Color.white, false, TextAnchor.UpperLeft);
            Ui.Place(a.rectTransform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(500, 580));
            var b = Ui.Label("B", body, string.Join("\n", lines.GetRange(13, 12)), 19, Color.white, false, TextAnchor.UpperLeft);
            Ui.Place(b.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(520, 0), new Vector2(500, 580));
        }

        void JanitorDisguise()
        {
            Save.disguiseDay = Save.day;
            bool wanted = Save.wanted > 0;
            Save.wanted = 0;
            ClearFoes();
            Save.heat = Mathf.Max(0, Save.heat - 12);
            Toast((wanted ? "Grey coveralls, a cap and a mop bucket. The police walk right past you. " : "Grey coveralls and a cap. ") + "Heat " + Mathf.RoundToInt(Save.heat) + "/100");
        }

        // ---------- Every tower: the stairs and the windows ----------

        void StairAndWindowActs(int kind, int f)
        {
            var stairs = TT("stairs");
            if (stairs != null)
            {
                stairs.Title = "Fire stairs · floor " + (f == 1 ? "L" : f.ToString());
                stairs.Add(new Act
                {
                    Name = "Take the stairs", Minutes = 0,
                    Blocked = s => !TowerOpen(kind) ? "The stairwell door is badge-locked above the lobby" : null,
                    OnDone = l => l.OpenStairPicker(),
                });
                if (f < 25) stairs.Add(new Act { Name = "Up one floor", Minutes = 0, Blocked = s => !TowerOpen(kind) ? "Badge-locked" : null, OnDone = l => l.StartCoroutine(l.ClimbTo(f + 1)) });
                if (f > 1) stairs.Add(new Act { Name = "Down one floor", Minutes = 0, OnDone = l => l.StartCoroutine(l.ClimbTo(f - 1)) });
            }
            foreach (var w in Tower.Things.FindAll(x => x.Id.StartsWith("window_")))
            {
                var me = w; string wid = w.Id;
                w.Title = f >= 25 ? "Roof edge" : "Window · floor " + f;
                w.Add(new Act { Name = f >= 25 ? "Set up on the roof edge" : "Scope out this window", Minutes = 1, Line = "Nice sightline.", Blocked = s => NestBlocked(s), OnDone = l => l.WindowNest(kind, f, wid, me) });
                w.Add(new Act { Name = "Look outside", Minutes = 2, Main = Need.Fun, Gain = 30, Line = f > 15 ? "Long way down." : "Busy street.", Done = f > 15 ? "The whole city from up here." : "People everywhere down there." });
            }
        }

        /// Lie the rifle on the sill (or the parapet) and look out at the real street below.
        void WindowNest(int kind, int f, string id, Thing w) => WindowNest(kind, f, id, w.Stand, w.Face);

        void WindowNest(int kind, int f, string id, Vector3 stand, float yaw)
        {
            var hr = Town.HighRises[kind];
            if (hr == null) { Toast("Can't see the street from here.", true); return; }
            var fwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            // Where this window sits on the real building, then just outside its glass.
            var local = stand - Tower.O;
            var on = Town.OnTower(kind, f, local.x, local.z);
            Vector3 edge;
            if (yaw == 180) edge = new Vector3(on.x, on.y, hr.Foot.yMin);
            else if (yaw == 270) edge = new Vector3(hr.Foot.xMin, on.y, on.z);
            else if (yaw == 90) edge = new Vector3(hr.Foot.xMax, on.y, on.z);
            else edge = new Vector3(on.x, on.y, hr.Foot.yMax);
            bool roof = f >= 25;
            var perchAt = edge + fwd * (roof ? -1.4f : -0.7f) + Vector3.up * (roof ? 0.4f : 0.65f);
            var p = new Perch
            {
                Id = "tower" + kind + "_" + f + "_" + id, Name = TowerName(kind) + (roof ? " · roof" : " · floor " + f),
                Roof = perchAt, Door = hr.Door, Stand = hr.Stand, Face = 0,
                Yaw = yaw, Pitch = Mathf.Clamp(6 + f * 0.7f, 6, 28), Own = hr.Foot, Far = 320,
                Window = true, WindowStand = stand, WindowFace = yaw,
            };
            EnterNest(p);
        }

        // ---------- The fire stairs ----------

        void OpenStairPicker()
        {
            int kind = towerIn;
            Hud.OpenModal(TowerName(kind) + " · fire stairs", new Vector2(1300, 720), out var body);
            for (int i = 0; i < 25; i++)
            {
                int f = 25 - i;
                int col = i % 5, row = i / 5;
                bool here = f == Tower.OnFloor;
                string label = (f == 1 ? "L" : f.ToString()) + "  " + FloorLabelAny(kind, f);
                var b = Hud.Pill(body, label, here ? Hud.Gold : new Color(1, 1, 1, 0.1f), here ? Hud.Ink : Color.white, 18, () => { if (f != Tower.OnFloor) { Hud.CloseModal(); StartCoroutine(ClimbTo(f)); } });
                var txt = b.GetComponentInChildren<Text>();
                if (txt != null) { txt.resizeTextForBestFit = true; txt.resizeTextMinSize = 11; txt.resizeTextMaxSize = 18; txt.horizontalOverflow = HorizontalWrapMode.Wrap; }
                Ui.Place((RectTransform)b.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(col * 246, -row * 112), new Vector2(236, 100));
            }
        }

        string FloorLabelAny(int kind, int f) => kind >= 2 ? Workplace.HighriseTenant(kind, f) : FloorLabel(kind, f);

        /// Walk the switchback flights, landing by landing. The first couple of floors play out
        /// step by step, then the climb speeds up so floor 25 doesn't take five minutes.
        IEnumerator ClimbTo(int target)
        {
            if (climbing || towerRide || !InTower) yield break;
            int kind = towerIn;
            var T = Tower;
            int from = T.OnFloor;
            if (target == from) yield break;
            climbing = true; towerRide = true;
            Hud.CloseMenu(); Hud.CloseModal();
            You.ResetAll();
            T.EnsureStairs();
            Sfx("impactSoft_medium_000", 0.4f);
            Hud.SetGameUi(false);
            int dir = target > from ? 1 : -1;
            int storeys = Mathf.Abs(target - from);
            Rig.Mode = CameraRig.View.Overview;
            Rig.FollowTarget = null;
            var b = T.StairBase;
            Rig.Bounds = new Rect(b.x - 14, b.z - 10, 28, 26);
            // From the open west side of the shaft, a little above, so both flights show.
            Rig.Yaw = 90; Rig.Pitch = 34; Rig.Distance = 7.5f;   // steep enough that the camera's low-angle ground clamp never kicks in
            Rig.Focus = b + new Vector3(1.6f, 2, 3.2f);
            Rig.Snap();
            RideLabel(true, from, dir > 0);
            You.Look.Play("walk", false, true);
            float level = from;
            for (int s = 0; s < storeys; s++)
            {
                climbFloor = from + s * dir;
                T.StairNumber(climbFloor);
                float dur = s == 0 ? 4.2f : s == 1 ? 3.0f : Mathf.Max(0.9f, 2.2f - s * 0.25f);
                for (float t = 0; t < 1; t += Time.unscaledDeltaTime / dur)
                {
                    // Going down, walk the same path backwards.
                    float k = dir > 0 ? t : 1 - t;
                    var at = T.StairPoint(k, out var face);
                    if (dir < 0) face = -face;
                    if (dir < 0) at += Vector3.down * Facade.Storey;   // down from this floor to the one below
                    You.transform.position = at;
                    if (face.sqrMagnitude > 0.01f) You.transform.rotation = Quaternion.Slerp(You.transform.rotation, Quaternion.LookRotation(face), Time.unscaledDeltaTime * 10);
                    Rig.Focus = Vector3.Lerp(Rig.Focus, at + new Vector3(0, 0.9f, 0), Time.unscaledDeltaTime * 4);
                    Rig.Yaw = 90 + Mathf.Sin((s + t) * 1.3f) * 18;
                    level = climbFloor + dir * t;
                    RideLabel(true, Mathf.RoundToInt(level), dir > 0);
                    yield return null;
                }
                if (dir > 0) Save.needs[(int)Need.Energy] = Mathf.Max(Needs.Floor, Save.needs[(int)Need.Energy] - 0.4f);
            }
            You.Look.Play("idle");
            Sfx("jingle_skill", 0.3f);
            BuildFloor(kind, target);
            You.Grid = T.Grid;
            var door = TT("stairs");
            var stand = door != null ? door.Stand : T.CabOutside;
            You.Place(stand, 180);
            RideLabel(false, target, true);
            Hud.SetGameUi(true);
            TowerCamera(true);
            climbing = false; towerRide = false;
            Toast((target == 1 ? "Lobby" : target >= 25 ? "Roof" : "Floor " + target) + " · " + FloorLabelAny(kind, target) + (storeys > 6 && dir > 0 ? ". Your legs are burning." : ""));
        }
    }
}
