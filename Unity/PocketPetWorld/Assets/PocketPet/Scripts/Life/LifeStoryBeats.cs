using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The pieces the missions west of the tunnel are made of: meeting somebody, taking something from under a guard's nose,
    /// holding a place, tails, chases, races, getaway drives, listening in, a fist fight and a run by boat. Each says in `pilot`
    /// what it wants from you, so the test tours can play any mission without knowing it.
    public partial class Life
    {
        enum Pilot { None, Use, Away, Wheel, Chase, Fight, Brawl, Listen, Race, Escort, Boat, Room, Fly, Horse, Bull }
        Pilot pilot; string pilotUse; float pilotFar;

        // ---------- Places in the West ----------

        /// One of the West's known places, by its name on the map.
        static Vector3 Known(string name) { var l = Abroad.Coast; int i = l.Spots.FindIndex(s => s.name == name); return i < 0 ? West.W(14, West.TownY, 57) : l.Spots[i].at; }
        /// By shore metres (West.cs). Without a height: on the ground there.
        static Vector3 Shore(float x, float z, float y = -999) { var p = West.W(x, 0, z); p.y = y > -900 ? y : Abroad.H(p.x, p.z); return p; }
        /// From there towards you, flat.
        Vector3 Toward(Vector3 at) { var d = Flat(MePos - at); return d.magnitude < 1 ? Vector3.back : d.normalized; }
        float FarFrom(Vector3 at) => Flat(MePos - at).magnitude;
        void MarkNear(Vector3 at, float off) { var p = Spot(at + Toward(at) * off, 0.7f); Mark(p, Yaw(p, at)); }

        // ---------- People ----------

        readonly Dictionary<string, Avatar> acting = new Dictionary<string, Avatar>();
        Avatar On(Who w) => w == me_ ? You.Look : acting.TryGetValue(w.Id, out var a) && a != null && a.gameObject.activeSelf ? a : null;

        /// A conversation, line after line, by whoever is there.
        IEnumerator Say(params (Who who, string line)[] lines) { foreach (var (who, line) in lines) yield return Tell(who, line, On(who)); }

        Avatar Here(Who w, Vector3 at, float yaw) { var a = OldCast(w); if (a != null && Flat(a.transform.position - at).magnitude < 14) return a; if (a != null) Drop(a.gameObject); return Cast(w, at, yaw); }

        /// Go and see somebody. Ends face to face in a scene: Say what there is to say, then CloseScene.
        IEnumerator Visit(Who w, Vector3 at, string icon, string text, string place, params Who[] others)
        {
            pilot = Pilot.None; Goal(icon, text, at, place); while (FarFrom(at) > 100) yield return null;
            at = Spot(at, 0.8f, false); var a = Here(w, at, Yaw(at, MePos)); if (a.Limp) { Drop(a.gameObject); a = Cast(w, at, Yaw(at, MePos)); }      // beaten a moment ago: on their feet again to talk
            var rest = new List<Avatar>(); for (int i = 0; i < others.Length; i++) rest.Add(Here(others[i], Spot(at + Quaternion.Euler(0, 100 + i * 70, 0) * Toward(at) * 1.9f, 0.3f), Yaw(at, MePos)));
            MarkNear(at, 12); if (Save.wanted > 0) { GoalText("Lose the police first"); while (Save.wanted > 0) yield return null; GoalText(text); }
            goalAt = at; ShowWay(); yield return GetTo(at, 4.5f, true); yield return Meet(a, rest.ToArray());
        }

        // ---------- Against the clock ----------

        float clockEnd; string clockWhy;
        void Clock(float seconds, string why) { clockEnd = Time.time + seconds; clockWhy = why; }
        void NoClock() => clockEnd = 0;

        // ---------- Take something ----------

        /// Something small stands in the middle of people who'd rather keep it. Sneak in, draw them off with the fuse box, or be loud.
        IEnumerator TakeIt(Vector3 at, string icon, string goal, string place, int guards, Func<Vector3, GameObject> make, string act, string line = "Got it.", bool quiet = false, bool lure = true, float clear = 50, float hp = 62, string who = "Crane's man")
        {
            pilot = Pilot.None; Goal(icon, goal, at, place); while (FarFrom(at) > 95) yield return null;
            at = Spot(at, 1.6f, false); var prize = make(at); float face = prize.transform.eulerAngles.y; MarkNear(at, 44); int[] guns = { 5, 6, 5, 4, 6, 5, 6, 4 }; bool got = false, pulled = false, loud = false;
            for (int i = 0; i < guards; i++) Bad(at + Quaternion.Euler(0, i * 360f / guards + 20, 0) * Vector3.forward * (i < 2 ? 3.4f : 8.5f), guns[i % 8], hp, true, who, at);
            var take = StoryReachable(prize, "prize", place, at + prize.transform.forward * 0.95f, face + 180);
            take.Add(new Act { Name = act, Minutes = 2, Anim = "pickup", Loop = false, Line = line, Blocked = s => foes.Exists(f => f.Story && f.Active && !f.Calm && Flat(f.Pos - at).magnitude < 34) ? "Not while they're shooting" : null, OnDone = l => got = true });
            if (lure)
            {
                var by = Spot(at + Quaternion.Euler(0, 65, 0) * Toward(at) * 19, 0.8f); var fuse = FuseBox(by, Yaw(by, at) + 180);
                StoryReachable(fuse, "fuse", "Fuse box", by + fuse.transform.forward * 0.85f, fuse.transform.eulerAngles.y + 180).Add(new Act { Name = "Pull the fuse", Minutes = 1, Anim = "pickup", Loop = false, Blocked = s => pulled ? "It's already out" : null, OnDone = l => { pulled = true; Sfx("bang_flash", 0.35f); Bullets.Burst(by + Vector3.up * 1.4f, fuse.transform.forward, Vector3.up, Bullets.Kind.Metal, 2); Noise(by, 70, 3); Hud.Say("There goes the light. Here they come.", Hud.Gold, 2.2f); } });
            }
            Goal(icon, goal + (quiet ? ". Nobody may see you" : ". They haven't seen you"), at, place); pilot = Pilot.Use; pilotUse = "prize";
            while (!got)
            {
                if (!loud && StoryLoud) { loud = true; Tale.style = false; if (quiet) { StoryFail("They saw you"); yield return null; } Goal(icon, "They know you're here. " + goal, at, place); }
                yield return null;
            }
            Sfx("lock_open", 0.6f); Drop(prize); storyThings.Remove(prize); if (clear <= 0) { pilot = Pilot.None; yield break; }
            Goal("running-shoe", "Get clear"); pilot = Pilot.Away; pilotFar = clear; backAt = at; pilotUse = null;
            while (FarFrom(at) < clear) { GoalBar(Mathf.Clamp01(FarFrom(at) / clear), Hud.Mint); yield return null; } GoalBar(-1, default); pilot = Pilot.None;
        }

        // ---------- Fights ----------

        /// People stand between you and a place. All of them, then a few more that come in from the street.
        IEnumerator ClearOut(Vector3 at, string text, string place, int first, int more, string who = "Crane's man", float hp = 64, string kit = "bl-suv")
        {
            pilot = Pilot.None; Goal("crossed-swords", text, at, place); while (FarFrom(at) > 85) yield return null;
            at = Spot(at, 1.6f, false); if (kit != null) { var c = Curb(at); if (Flat(c.at - at).magnitude < 45) StoryCar(kit, "#1B1D22", c.at, c.yaw); } var way = Toward(at); MarkNear(at, 36);
            for (int i = 0; i < first; i++) Bad(at + Quaternion.Euler(0, i * 360f / first, 0) * Vector3.forward * (4 + i % 3 * 2.5f), i % 4 == 0 ? 4 : i % 2 == 0 ? 5 : 6, hp, true, who, at); pilot = Pilot.Fight;
            if (more > 0) { while (BadLeft > 1) yield return null; Hud.Say("More of them, coming in from the street!", Hud.Coral, 2.2f); var from = Quaternion.Euler(0, 70, 0) * way; for (int i = 0; i < more; i++) Bad(at + from * (19 + i * 2.5f), i % 2 == 0 ? 6 : 4, hp + 6, false, who); }
            ClearWaypoint(false, true); yield return Clear_("crossed-swords", text + "."); pilot = Pilot.None;
        }

        /// Stay with somebody while they come in waves from every side.
        IEnumerator HoldOut(Who keep, Vector3 at, string text, string place, int waves, int per, string hurry = "Get down, they're coming!", string who = "Crane's man")
        {
            pilot = Pilot.None; Goal("shield", text, at, place); while (FarFrom(at) > 85) yield return null;
            at = Spot(at, 1.2f, false); var a = Here(keep, at, 0); GunPose.On(a).Crouch = 1; MarkNear(at, 14); var c = Curb(at); if (Flat(c.at - at).magnitude < 50) StoryCar("van", "#23262B", c.at, c.yaw); yield return GetTo(at, 9, true); yield return Tell(keep, hurry, a);
            float hp = 1, next = Time.time + 1.5f; int wave = 0; string first = keep.Name.Split(' ')[0]; pilot = Pilot.Fight;
            while (true)
            {
                if (Time.time > next && BadLeft == 0)
                {
                    if (wave == waves) break; wave++; int n = per + wave - 1; next = Time.time + 1.5f; float turn = wave * 130;
                    for (int i = 0; i < n; i++) Bad(at + Quaternion.Euler(0, turn + (wave == waves ? i * 360f / n : i * 34), 0) * Vector3.forward * (20 + i * 1.5f), wave == waves && i == 0 ? 4 : i % 2 == 0 ? 5 : 6, 56 + wave * 4, false, who);
                    Hud.Say(wave == waves ? "All of them! All sides!" : wave == 1 ? "Here they come!" : "Other side!", Hud.Coral, 2.2f);
                }
                if (BadLeft > 0) { next = Time.time + 2.5f; foreach (var f in foes) if (f.Story && f.Active) { float d = Flat(f.Pos - at).magnitude; if (d < 13 && Clear(f.Pos, a.transform.position)) hp -= Time.deltaTime * 0.01f; if (d < 4) hp -= Time.deltaTime * 0.045f; } }
                if (a.Limp || hp <= 0) { StoryFail(first + " didn't make it"); yield return null; } if (hp < 0.65f) Tale.style = false; if (FarFrom(at) > 60) { StoryFail("You left " + first + " behind"); yield return null; }
                Goal("shield", "Keep them off " + first + ".  Wave " + Mathf.Max(1, wave) + " of " + waves); GoalBar(hp, hp > 0.5f ? Hud.Mint : Hud.Coral); chip.localScale = Vector3.one; yield return null;
            }
            GoalBar(-1, default); GunPose.On(a).Crouch = 0; pilot = Pilot.None;
        }

        /// Hands only.
        IEnumerator FistFight(Who w, Vector3 at, string text, string place, string taunt, float hp = 118, float skill = 0.62f)
        {
            while (true)
            {
                pilot = Pilot.None; Goal("boxing-glove", text, at, place); while (FarFrom(at) > 90) yield return null;
                at = Spot(at, 1.2f, false); var a = Here(w, at, Yaw(at, MePos)); MarkNear(at, 9); while (FarFrom(at) > 3.6f || InCar) { if (a == null || a.Limp) break; yield return null; }
                if (a == null || a.Limp) { Tale.style = false; yield break; }
                ClearWaypoint(false, true); Turn(a, MePos); yield return Tell(w, taunt, a); gunOut = false; var b = StartBrawl(a, true); if (b == null) yield break;
                b.Hp = b.Full = hp; b.Skill = skill; b.Temper = 1; pilot = Pilot.Brawl; Goal("boxing-glove", "Put " + w.Name.Split(' ')[0] + " down");
                while (!b.Beaten && b.Now != Scuffle.Do.Quit && a != null && !a.Limp && brawls.Contains(b)) { GoalBar(b.Hp / b.Full, Hud.Coral); yield return null; }
                GoalBar(-1, default); pilot = Pilot.None; if (foes.Exists(f => f.Down && f.Story)) Tale.style = false; if (b.Beaten || b.Now == Scuffle.Do.Quit || a == null || a.Limp) yield break; yield return Hold_(1);      // you ran: he's still there
            }
        }

        // ---------- Cars ----------

        IEnumerator InACar(string text)
        {
            if (InCar && !boating) yield break; Goal("automobile", text, MyCar != null && !boating && Flat(MyCar.transform.position - YouAt).magnitude < 400 ? MyCar.DriverDoor : (Vector3?)null, "Your car"); float ask = Time.time + 5; bool sent = false;
            while (!InCar) { if (!sent && Time.time > ask && MyCar != null && Flat(MyCar.transform.position - YouAt).magnitude > 60 && CarCallBlocked() == null) { sent = true; CallCar(-1); GoalText("Your car's coming"); goalAt = null; } yield return null; }
        }

        /// Follow somebody without being seen, from where the car stands to where they're going.
        IEnumerator TailCar(string name, string kit, string paint, Vector3 from, Vector3 to, string place, float top = 13)
        {
            pilot = Pilot.None; Goal("eyes", "Find " + name + "'s car. Bring one of yours", from, place); while (FarFrom(from) > 130) yield return null;
            var c = Curb(from); var car = StoryCar(kit, paint, c.at, c.yaw); goalAt = c.at; float told = 0; while (!InCar || FarFrom(c.at) > 75) { if (!InCar && FarFrom(c.at) < 60 && Time.time > told) { told = Time.time + 14; GoalText("Get in a car. " + name + " will be driving"); } yield return null; }
            { var back = Curb(c.at - car.transform.forward * 34); Mark(back.at, back.yaw, true); } ClearWaypoint(false, true); yield return Hold_(1.2f);
            var w = DriveTo(car, to, top); Goal("eyes", "Follow " + name + ". Not too close"); float seen = 0, lost = 0; bool warned = false; pilot = Pilot.Wheel; pilotFar = 32;
            while (!w.There)
            {
                float d = FarFrom(car.transform.position), dt = Time.deltaTime, far = Mathf.InverseLerp(60, 125, d); bool near = d < 15 && w.S > 40;
                seen = Mathf.Clamp01(seen + dt * (near ? Mathf.Lerp(0.42f, 0.12f, d / 15) : -0.07f)); lost = d > 125 ? lost + dt : Mathf.Max(0, lost - dt * 2); w.Top = d > 85 ? top * 0.68f : top;
                if (seen > 0.45f) Tale.style = false; if (seen >= 1) { StoryFail(name + " saw you"); yield return null; } if (lost > 7) { StoryFail("You lost " + name); yield return null; } if (Save.wanted > 0 && d < 60) { StoryFail("The sirens gave you away"); yield return null; }
                if (near && !warned) { warned = true; GoalText("Too close. Drop back"); } else if (far > 0.35f && !warned) { warned = true; GoalText(name + " is getting away"); } else if (!near && far < 0.2f && warned) { warned = false; GoalText("Follow " + name + ". Not too close"); }
                GoalBar(seen > 0.02f ? seen : far, seen > 0.02f ? Hud.Coral : Hud.Gold); yield return null;
            }
            GoalBar(-1, default); pilot = Pilot.None;
        }

        /// Run somebody down who's driving for their life. Ram it, or shoot the tires.
        IEnumerator ChaseCar(string name, string kit, string paint, Vector3 from, string place, Vector3[] run, float top = 27, string shout = null, List<Vector3>[] ways = null)
        {
            // ways: from each place in run, a line of its own to drive (over a freeway) before it heads for the next.
            pilot = Pilot.None; Goal("racing-car", "Find " + name + ". Take a car", from, place); while (FarFrom(from) > 150) yield return null;
            var c = Curb(from); var car = StoryCar(kit, paint, c.at, c.yaw); goalAt = c.at; ShowWay(); float told = 0; while (!InCar || FarFrom(c.at) > 42) { if (!InCar && FarFrom(c.at) < 30 && Time.time > told) { told = Time.time + 12; GoalText("Get in a car. " + name + " is about to run"); } yield return null; }
            { var back = Curb(c.at - car.transform.forward * 30); Mark(back.at, back.yaw, true); } ClearWaypoint(false, true); if (shout != null) Hud.Say(shout, Hud.Coral, 2.4f); Sfx("skid", 0.4f);
            int leg = 0; bool high = false; void Next() { if (ways != null && !high && ways[leg] != null) { high = true; return; } high = false; leg++; if (leg >= run.Length) leg = ways != null ? 1 : 0; } var w = DriveTo(car, run[0], top - 3, true); float lost = 0; bool shot = false; Goal("racing-car", "Stop " + name + ". Ram the car, or shoot the tires"); pilot = Pilot.Chase; pilotFar = 18;
            while (w.Health > 0)
            {
                if (w.There || w.Left < 14) { Next(); w = high ? DriveAlong(car, ways[leg], top - 3, true) : DriveTo(car, run[leg], top - 3, true); } w.Top = ChaseSpeed(w, top); float d = FarFrom(car.transform.position); lost = d > 170 ? lost + Time.deltaTime : Mathf.Max(0, lost - Time.deltaTime); if (lost > 9) { StoryFail(name + " got away"); yield return null; }
                if (!shot && hurtCars.TryGetValue(car, out var h) && h.Mine) { shot = true; Tale.style = false; } GoalBar(w.Health / 100, Hud.Coral); yield return null;
            }
            GoalBar(-1, default); if (high) { Goal("racing-car", "It's rolling down off the freeway. Stay with it"); w.Top = 17; while (!w.There && w.Left > 3) { w.Top = 17; yield return null; } }
            w.Go = false; pilot = Pilot.None; Goal("racing-car", name + " is done running"); Flames.Burn(car.transform.TransformPoint(new Vector3(0, 0.8f, 1.6f)), 0.5f, 60, true, car.transform); while (w.V > 0.2f) yield return null; storyCarAt = car.transform.position; storyCarYaw = car.transform.eulerAngles.y;
        }

        /// Somebody in the seat next to you, people behind you who want them, and somewhere to be.
        IEnumerator Getaway(Who with, Vector3 from, Vector3 to, string place, int chasers, string text, string start, string[] talk, float limit = 0, float reach = 24)
        {
            pilot = Pilot.None; var a = with != null ? OldCast(with) : null;
            if (!InCar)
            {
                if (with != null && a == null) a = Cast(with, Spot(FarFrom(from) < 60 ? from : YouAt + Vector3.right * 2, 0.5f), 0); var get = InACar(with != null ? "Get " + with.Name.Split(' ')[0] + " to a car" : "Get in a car");
                while (get.MoveNext()) { if (a != null) { Follow(a); if (a.Limp) { StoryFail(with.Name.Split(' ')[0] + " went down"); yield return null; } } yield return null; }
            }
            if (a != null) Drop(a.gameObject); Sfx("car_door", 0.6f); MarkHere(); Goal("motorway", text, to, place); if (start != null && with != null) yield return Tell(with, start); pilot = Pilot.Escort; if (limit > 0) Clock(limit, "Too late");
            string[] kits = { "bl-suv", "bl-v8", "bl-sprint" }, paints = { "#1B1D22", "#2A2D33", "#3A1F22" }; int sent = 0, said = 0; float next = Time.time + 1, chat = Time.time + 13; bool out_ = false;
            while (true)
            {
                if (sent < chasers && Time.time > next) { next = Time.time + 9; Chaser(kits[sent % 3], paints[sent % 3], 46 + sent * 3); if (sent++ > 0) Hud.Say("Another one behind you!", Hud.Coral, 1.8f); }
                if (talk != null && with != null && Time.time > chat && said < talk.Length) { var l = talk[said++]; chat = Time.time + LineTime(l) + 8; StoryLine(with, l); }
                if (!InCar) { if (!out_) { out_ = true; GoalText("Back in the car"); } } else if (out_) { out_ = false; GoalText(text); } if (MyCar != null && hurtCars.TryGetValue(MyCar, out var h) && h.Hp < 50) Tale.style = false; if (InCar && FarFrom(to) < reach) break; yield return null;
            }
            NoClock(); ClearWaypoint(false, true); foreach (var h in hounds) h.Out = true; pilot = Pilot.None; GoalText("Stop the car"); while (InCar && Mathf.Abs(MyCar.Speed) > 1) yield return null; yield return Hold_(0.5f);
        }

        /// Stays with you on foot.
        void Follow(Avatar a)
        {
            var to = Flat(YouAt - a.transform.position); if (to.magnitude <= 2.4f || InCar) { a.Play("idle", false, true); return; }
            bool run = to.magnitude > 7; var p = a.transform.position + to.normalized * Time.deltaTime * (run ? 4.6f : 2.2f); a.transform.position = Footing(p); a.transform.rotation = Quaternion.LookRotation(to); a.Play(run ? "run" : "walk", false, true);
        }

        // ---------- A race ----------

        /// Over the finish first, through every gate. The others keep near you, a little better or worse than you by turns.
        IEnumerator RaceTo(Vector3[] gates, string start, (string name, string kit, string paint)[] rivals, string lost = "You lost the race", float top = 30)
        {
            // Every gate stands over the road, also when the place it's named after lies back from it.
            EnsureRoadGraph(); gates = Array.ConvertAll(gates, g => { if (CurbNear(g, out var mid, out _) < 0) return g; mid.y = g.y; return Footing(mid); });
            pilot = Pilot.None; var line = Curb(gates[0]); Goal("racing-car", "Drive to the start", line.at, start); while (!InCar || FarFrom(line.at) > 11 || Mathf.Abs(MyCar.Speed) > 14) { if (!InCar && FarFrom(line.at) < 30) GoalText("Bring a car to the line"); yield return null; }
            float yaw = line.yaw; { var way = RoadRoute(line.at, gates[1], null, Quaternion.Euler(0, yaw, 0) * Vector3.forward); if (way.Count > 1 && Vector3.Dot(Flat(way[Mathf.Min(2, way.Count - 1)] - line.at), Quaternion.Euler(0, yaw, 0) * Vector3.forward) < 0) { yaw += 180; if (CurbNear(line.at, out var mid, out _) >= 0) { mid.y = line.at.y; line.at = Footing(line.at + Flat(mid - line.at) * 2); } } }      // the other way: you line up on that side of the road
            var f = Quaternion.Euler(0, yaw, 0) * Vector3.forward; Mark(line.at, yaw, true); MyCar.Stop(); MyCar.transform.SetPositionAndRotation(line.at, Quaternion.Euler(0, yaw, 0)); var run = new List<(Wheel w, int gate, string name)>();
            for (int i = 0; i < rivals.Length; i++) { var at = Footing(line.at - Right(f) * (3.1f * (i % 2 == 0 ? 1 : 0)) - f * (i / 2 * 7 + (i % 2 == 1 ? 7 : 0))); var car = StoryCar(rivals[i].kit, rivals[i].paint, at, yaw); car.Running = true; car.SetLights(true); run.Add((null, 1, rivals[i].name)); wheels.Add(new Wheel { Car = car }); }
            var cars = wheels.ConvertAll(x => x.Car); wheels.Clear(); ClearWaypoint(false, true); Goal("racing-car", "Wait for it");
            for (int n = 3; n > 0; n--) { Hud.Say(n.ToString(), Hud.Gold, 0.9f); Sfx("ui_select_003", 0.7f); for (float t = 0; t < 1; t += Time.deltaTime) { if (InCar) MyCar.Stop(); yield return null; } } Hud.Say("GO!", Hud.Mint, 1); Sfx("jingle_skill", 0.5f);
            for (int i = 0; i < run.Count; i++) run[i] = (DriveTo(cars[i], gates[1], top, true), 1, run[i].name); int mine = 1, last = gates.Length - 1; GameObject arch = Gate(gates[1], gates.Length == 2); Goal("racing-car", "Through the gates", gates[1], "Gate 1"); pilot = Pilot.Race; int place = 1; float began = Time.time;
            while (true)
            {
                float left = FarFrom(gates[mine]);
                if (InCar && left < 15)
                {
                    Sfx("ui_open_002", 0.7f); Drop(arch); storyThings.Remove(arch); if (mine == last) break; mine++; arch = Gate(gates[mine], mine == last); goalAt = gates[mine]; goalName = mine == last ? "The finish" : "Gate " + mine; ShowWay(); left = FarFrom(gates[mine]);
                }
                int now = 1;
                for (int i = 0; i < run.Count; i++)
                {
                    var (w, gate, name) = run[i]; float their = Flat(w.Pos - gates[gate]).magnitude; if (their < 14 || w.There) { if (gate == last) { StoryFail(name + " won. " + lost); yield return null; continue; } gate++; w = DriveTo(w.Car, gates[gate], top, true); run[i] = (w, gate, name); their = Flat(w.Pos - gates[gate]).magnitude; }
                    bool ahead = gate > mine || gate == mine && their < left; if (ahead) now++; float gap = gate == mine ? left - their : ahead ? 80 : -80, own = MyCar != null ? Mathf.Clamp(MyCar.Spec.TopSpeed, 20, 40) : 26; w.Top = Mathf.Clamp(own * (0.86f - Mathf.Clamp(gap / 80, -1, 1) * 0.16f + 0.05f * Mathf.Sin(Time.time * 0.21f + i * 2)), 12, top);
                }
                if (now != place || Time.frameCount % 20 == 0) { place = now; chipText.text = (mine == last ? "To the finish" : "Gate " + mine + " of " + last) + "   " + (place == 1 ? "1st" : place == 2 ? "2nd" : place == 3 ? "3rd" : place + "th"); } if (place > 1 && Time.time - began > 25) Tale.style = Tale.style && place < 3; yield return null;
            }
            pilot = Pilot.None; ClearWaypoint(false, true); foreach (var r in run) r.w.Top = 8; Hud.Say("You won!", Hud.Mint, 2.5f); Sfx("jingle_skill", 0.8f); yield return Hold_(2);
        }

        /// Two lit posts and a banner over the road.
        GameObject Gate(Vector3 at, bool finish)
        {
            EnsureRoadGraph(); float yaw = 0; int e = CurbNear(at, out var on, out _); float wide = 6; if (e >= 0) { yaw = Yaw(rNodes[rEdges[e].A].P, rNodes[rEdges[e].B].P); wide = rEdges[e].Road.Width / 2 + 0.6f; on.y = at.y; at = Footing(on); }
            var g = Prop("Race gate", at, yaw); var t = g.transform; var glow = Shapes.Glow(Shapes.Hex(finish ? "#FFFFFF" : "#FFB02E")); var dark = Shapes.Mat(Shapes.Hex("#1B1D22"), 0.5f);
            foreach (int s in new[] { -1, 1 }) { Shapes.Cylinder(t, new Vector3(s * wide, 3, 0), new Vector3(0.22f, 3, 0.22f), dark, "Post"); for (int i = 0; i < 5; i++) Shapes.Cylinder(t, new Vector3(s * wide, 0.8f + i * 1.15f, 0), new Vector3(0.27f, 0.16f, 0.27f), glow, "Light"); }
            Shapes.Box(t, new Vector3(0, 5.7f, 0), new Vector3(wide * 2, 0.7f, 0.14f), dark, "Banner"); int n = Mathf.RoundToInt(wide * 2); for (int i = 0; i < n; i++) if (!finish || i % 2 == 0) Shapes.Box(t, new Vector3(-wide + (i + 0.5f) * wide * 2 / n, finish ? 5.86f : 5.7f, 0), new Vector3(finish ? 0.9f : 0.5f, finish ? 0.33f : 0.1f, 0.17f), glow, "Mark"); if (finish) for (int i = 1; i < n; i += 2) Shapes.Box(t, new Vector3(-wide + (i + 0.5f) * wide * 2 / n, 5.53f, 0), new Vector3(0.9f, 0.33f, 0.17f), glow, "Mark"); return g;
        }

        // ---------- Listening in ----------

        IEnumerator Overhear(Vector3 at, string name, string place, bool guard, params (Who who, string line)[] lines)
        {
            pilot = Pilot.None; Goal("eyes", "Get close enough to hear " + name, at, place); while (FarFrom(at) > 95) yield return null;
            at = Spot(at, 1.4f, false); var cast = new List<Avatar>(); foreach (var (who, _) in lines) if (!cast.Exists(x => x.name == who.Name)) cast.Add(Here(who, Spot(at + Quaternion.Euler(0, cast.Count * 140, 0) * Vector3.forward * 0.9f, 0.3f), 0)); for (int i = 0; i < cast.Count; i++) Turn(cast[i], cast[(i + 1) % cast.Count].transform.position);
            var watch = new List<Avatar>(cast); Avatar look = null; if (guard) { look = Thug(Spot(at + new Vector3(5.5f, 0, 5), 0.4f), 200, 1); watch.Add(look); } MarkNear(at, 34); Goal("eyes", "Get close enough to hear them. Stay out of sight", at, name); pilot = Pilot.Listen;
            float seen = 0, faceAt = 0, left = 0, heard = 0, all = 0; int n = 0; foreach (var l in lines) all += LineTime(l.line);
            while (n < lines.Length || left > 0)
            {
                float dt = Time.deltaTime, d = FarFrom(at); bool ear = d < 17 && !InCar;
                if (left > 0) { if (ear) { left -= dt; heard += dt; } else if (d > 21) left = Mathf.Max(left, 0.4f); }
                else if (ear && n < lines.Length) { var (who, line) = lines[n++]; left = LineTime(line); GoalText("Listen. Stay out of sight"); Voice.Say(line, who.Her, who.Voice, who.Pitch, who.Rate, 0.85f, true); var a = On(who); foreach (var o in cast) Gesturing(o, o == a); if (a != null) { var t = a.transform; Hud.Reply(() => t != null ? t.position + Vector3.up * 2.1f : at, line, left); } }
                float s = 0; foreach (var a in watch) { if (a == null || a.Limp || Scared.On(a)) { StoryFail("You were supposed to listen"); yield return null; break; } s = Mathf.Max(s, Notices(a.transform.position, a.transform.forward, MePos, a == look ? 20 : 14)); }
                if (d < 3.2f) s = Mathf.Max(s, 1.5f); seen = Mathf.Clamp01(seen + dt * (s > 0 ? s * 0.55f : -0.2f)); if (seen > 0.5f) Tale.style = false; if (seen >= 1) { StoryFail("They saw you"); yield return null; }
                if (look != null) { if (Time.time > faceAt) { faceAt = Time.time + 4.5f; lookTurn = UnityEngine.Random.Range(0, 360f); } look.transform.rotation = Quaternion.RotateTowards(look.transform.rotation, Quaternion.Euler(0, lookTurn, 0), dt * 60); }
                GoalBar(seen > 0.08f ? seen : heard / all, seen > 0.08f ? Hud.Coral : Hud.Mint); yield return null;
            }
            GoalBar(-1, default); foreach (var a in cast) Gesturing(a, false); pilot = Pilot.None;
        }

        // ---------- By boat ----------

        Car storyBoat; class SeaHound { public Car Car; public float V, On, ShotAt, Top; public Vector3[] Run; public int Leg; } readonly List<SeaHound> seaHounds = new List<SeaHound>();
        static readonly Car.Model StoryBoatModel = new Car.Model { Brand = "Nakoa", Name = "Night boat", Kit = "built", TopSpeed = 21, Accel = 6f, Grip = 1f, Paint = "#1D2B3A", Boat = true, Build = c => BuildSpeedboat(c) };
        static readonly Car.Model PatrolModel = new Car.Model { Brand = "Coast Guard", Name = "Patrol boat", Kit = "built", TopSpeed = 21, Accel = 6f, Grip = 1f, Paint = "#D9561E", Boat = true, Build = c => BuildSpeedboat(c) };

        Car Afloat(Car.Model m, Vector3 at, float yaw) { at.y = PocketPet.Town.OceanY; var c = Mine_(Car.Spawn(Town.transform, m, at, yaw)); return c; }

        /// Into a boat at the edge of the water, round what floats out there, and ashore again somewhere else.
        IEnumerator BoatRun(Vector3 from, Vector3[] stops, string what, Vector3 ashore, string place, int patrols, string text)
        {
            pilot = Pilot.None; var sea = SeaFrom(from); var beach = ShoreNear(sea); Goal("motor-boat", text, beach, "The boat"); while (FarFrom(beach) > 120) yield return null;
            storyBoat = Afloat(StoryBoatModel, sea, 270); storyBoat.SetUpSound(); bool aboard = false; var step = Prop("Boat line", beach, Yaw(beach, sea)); Shapes.Cylinder(step.transform, new Vector3(0, 0.45f, 0), new Vector3(0.16f, 0.45f, 0.16f), Shapes.Mat(Shapes.Hex("#6B4A2F"), 0.3f), "Post"); Shapes.Cylinder(step.transform, new Vector3(0, 0.78f, 0), new Vector3(0.24f, 0.05f, 0.24f), Shapes.Mat(Shapes.Hex("#E8DFC8"), 0.2f), "Rope");
            StoryReachable(step, "boat", "The boat", beach + step.transform.forward * -0.9f, step.transform.eulerAngles.y).Add(new Act { Name = "Take the boat out", Minutes = 0, OnDone = l => aboard = true }); MarkNear(beach, 6); goalAt = beach; ShowWay(); pilot = Pilot.Use; pilotUse = "boat"; while (!aboard) yield return null;
            BoardBoat(); int next = 0; float hunted = 0; var marks = new List<GameObject>(); foreach (var s in stops) marks.Add(Floating(s)); pilot = Pilot.Boat;
            while (next < stops.Length)
            {
                Goal("motor-boat", what + "  " + next + " of " + stops.Length, stops[next], "Out at sea"); while (!(boating && InCar && FarFrom(stops[next]) < 11)) { if (!InCar && !dying) { StoryFail("You left the boat"); yield return null; } yield return null; }
                Sfx("ui_open_002", 0.8f); Drop(marks[next]); storyThings.Remove(marks[next]); next++;
                if (next == Mathf.Max(1, stops.Length - 1)) for (int i = 0; i < patrols; i++) { var at = MePos + Quaternion.Euler(0, 140 + i * 70, 0) * MyCar.transform.forward * 130; if (!SeaAt(at)) at = MePos + Vector3.left * 130; var c = Afloat(PatrolModel, at, Yaw(at, MePos)); c.Ai = true; c.Running = true; c.SetLights(true); seaHounds.Add(new SeaHound { Car = c, ShotAt = Time.time + 6 }); if (i == 0) Hud.Say("Coast Guard!", Hud.Coral, 2.4f); }
            }
            var land = SeaFrom(ashore); Goal("anchor", "Bring it ashore", land, place);
            while (FarFrom(land) > 16)
            {
                if (!InCar) { StoryFail("You left the boat"); yield return null; } float near = 999; foreach (var h in seaHounds) near = Mathf.Min(near, Flat(h.Car.transform.position - MePos).magnitude); hunted = near < 9 ? hunted + Time.deltaTime : Mathf.Max(0, hunted - Time.deltaTime * 0.6f); if (hunted > 5) { StoryFail("The Coast Guard has you"); yield return null; } if (hunted > 2.5f) Tale.style = false;
                GoalBar(hunted > 0.1f ? hunted / 5 : -1, Hud.Coral); yield return null;
            }
            GoalBar(-1, default); pilot = Pilot.None; foreach (var h in seaHounds) h.On = -1; MyCar.Stop(); ExitCar(); You.ResetAll(); You.Place(ShoreNear(land), 90); Rig.ShoulderFrom(90); Rig.Snap(); ClearWaypoint(false, true); yield return Hold_(0.5f);
        }

        void BoardBoat() { if (InCar || boating || storyBoat == null) return; boatOld = MyCar; MyCar = storyBoat; boating = true; storyBoat.Fuel = 100; EnterCar(); }

        static bool SeaAt(Vector3 p) => !Abroad.CarBlocked(new Vector2(p.x, p.z), true);
        /// The first open water straight out from the shore there.
        static Vector3 SeaFrom(Vector3 at) { for (float d = 0; d < 400; d += 2) { var p = at + Vector3.left * d; if (SeaAt(p) && SeaAt(p + Vector3.left * 7) && SeaAt(p + Vector3.forward * 4) && SeaAt(p + Vector3.back * 4)) { p += Vector3.left * 5; p.y = PocketPet.Town.OceanY; return p; } } return at; }

        /// A crate with a light on it, bobbing.
        GameObject Floating(Vector3 at)
        {
            at.y = PocketPet.Town.OceanY; var g = Prop("Floating crate", at, at.x * 7 % 360); var t = g.transform; var wood = Shapes.Mat(Shapes.Hex("#7A5A3E"), 0.3f); Shapes.RoundedBox(t, new Vector3(0, 0.25f, 0), new Vector3(1.5f, 0.9f, 1.1f), wood, "Crate", false, 0.03f); foreach (float x in new[] { -0.55f, 0.55f }) Shapes.Box(t, new Vector3(x, 0.25f, 0), new Vector3(0.12f, 0.94f, 1.14f), Shapes.Mat(Shapes.Hex("#2A2D31"), 0.5f), "Strap");
            Shapes.Cylinder(t, new Vector3(0, 1.3f, 0), new Vector3(0.05f, 0.6f, 0.05f), Shapes.Mat(Shapes.Hex("#DADDE0"), 0.6f), "Pole"); Shapes.Ball(t, new Vector3(0, 2, 0), 0.3f, Shapes.Glow(Shapes.Hex("#6CFF9A")), "Light"); return g;
        }

        void SeaTick(float dt)
        {
            if (dt <= 0) return; for (int i = seaHounds.Count - 1; i >= 0; i--)
            {
                var h = seaHounds[i]; if (h.Car == null) { seaHounds.RemoveAt(i); continue; } var p = h.Car.transform.position; var to = Flat(MePos - p); float d = to.magnitude, mine = InCar ? Mathf.Abs(MyCar.Speed) : 0; if (h.On < 0) to = Flat(p - MePos);
                if (h.Run != null) { if (Flat(h.Run[h.Leg] - p).magnitude < 22) h.Leg = (h.Leg + 1) % h.Run.Length; to = Flat(h.Run[h.Leg] - p); }      // runs its own way
                float top = h.Run != null ? h.Top : h.On < 0 ? 12 : Mathf.Min(24, d > 40 ? mine + 5 : d < 7 ? mine : mine + 1.4f); h.V = Mathf.MoveTowards(h.V, top, 6 * dt); float yaw = Mathf.MoveTowardsAngle(h.Car.transform.eulerAngles.y, Quaternion.LookRotation(to + Vector3.forward * 1e-4f).eulerAngles.y, 62 * dt); var f = Quaternion.Euler(0, yaw, 0) * Vector3.forward; var q = p + f * h.V * dt;
                if (!SeaAt(q + f * 4)) { h.V *= 0.9f; q = SeaAt(q) ? q : p; } q.y = PocketPet.Town.OceanY + 0.05f + Mathf.Sin(Time.time * 1.7f + i) * 0.08f; h.Car.AiGas = 0.6f; h.Car.Heard = Mathf.Clamp01(1.1f - d / 80) * 0.7f; h.Car.Drive(q, Quaternion.Euler(-Mathf.Clamp01(h.V / 20) * 4, yaw, 0), h.V, false);
            }
        }
    }
}
