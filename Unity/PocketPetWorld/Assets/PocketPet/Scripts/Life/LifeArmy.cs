using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// The Army career. Talk to the recruiter at Army Recruiting on Main Street, sign the
    /// contract and ship out to 3 days of boot camp at Camp Ironwood. Graduate, pick your
    /// route (infantry, armor, aviation or navy), then report to base on weekdays: morning
    /// formation with the drill sergeant's orders, the day's orders from Captain Brooks, PT,
    /// the obstacle course, the rifle range, bunk inspection, guard duty and simulator
    /// training for your route. Following orders is what gets you promoted, Recruit to General.
    public partial class Life
    {
        Workplace Camp => JobRoom("army");
        bool Soldier => Save.career == "army";
        public bool InBootCamp { get; private set; }

        public class Route { public string Id, Name, Group, Blurb; }
        public static readonly (string id, string name, string color, string blurb)[] RouteGroups =
        {
            ("infantry", "Infantry", "#56663F", "Boots on the ground. Rifles, squads and missions on foot."),
            ("armor", "Armor", "#7A6A45", "Tanks and armored trucks. Drive them or run the big gun."),
            ("aviation", "Aviation", "#2D5C8F", "Helicopters and jets. Fly them or man the guns."),
            ("navy", "Navy", "#22304A", "Ships and submarines out of the Ironwood port."),
        };
        public static readonly Route[] Routes =
        {
            new Route { Id = "rifleman", Name = "Rifleman", Group = "infantry", Blurb = "The backbone of every squad." },
            new Route { Id = "gunner", Name = "Machine gunner", Group = "infantry", Blurb = "Heavy gun, covering fire." },
            new Route { Id = "sniper", Name = "Sniper", Group = "infantry", Blurb = "Scope, spotter, long shots." },
            new Route { Id = "medic", Name = "Combat medic", Group = "infantry", Blurb = "Gets the squad back up." },
            new Route { Id = "tankdriver", Name = "Tank driver", Group = "armor", Blurb = "Steers 60 tons of steel." },
            new Route { Id = "tankgunner", Name = "Tank gunner", Group = "armor", Blurb = "Turret, cannon, machine gun." },
            new Route { Id = "helipilot", Name = "Helicopter pilot", Group = "aviation", Blurb = "Attack runs and pickups." },
            new Route { Id = "doorgunner", Name = "Door gunner", Group = "aviation", Blurb = "Rides the open door." },
            new Route { Id = "jetpilot", Name = "Jet pilot", Group = "aviation", Blurb = "Dogfights and bombing runs." },
            new Route { Id = "deckgunner", Name = "Deck gunner", Group = "navy", Blurb = "Mans the destroyer's guns." },
            new Route { Id = "captain", Name = "Ship's captain", Group = "navy", Blurb = "Commands the destroyer." },
            new Route { Id = "subcrew", Name = "Submarine crew", Group = "navy", Blurb = "Periscope, dives, torpedoes." },
        };
        static Route FindRoute(string id) => Array.Find(Routes, r => r.Id == id);
        string RouteName => FindRoute(Save.armyRoute)?.Name ?? "No route yet";
        string RouteGroup => FindRoute(Save.armyRoute)?.Group ?? "";
        static readonly string[] BadgeNames = { "Unqualified", "Marksman", "Sharpshooter", "Expert" };

        // ---------- Setting up the base and the recruiter ----------

        void RecruiterDoor(Thing door)
        {
            door.Title = "Army Recruiting";
            door.Add(new Act { Name = "Talk to the recruiter", Door = true, Dial = true, Minutes = 0, Line = "I want to serve.", Blocked = s2 => s2.career == "army" && s2.army == 2 ? "You're already in. Report to Camp Ironwood" : null, OnDone = l => l.OpenEnlist() });
            door.Add(new Act { Name = "Ironwood Security", Minutes = 0, Line = "I'm here about the company.", Blocked = s2 => s2.vetTier >= 4 ? null : "For Colonels and Generals who've left the Army", OnDone = l => l.OpenIronwood() });
            door.Add(new Act { Name = "Ride to Camp Ironwood", Minutes = 1, Blocked = s2 => s2.career != "army" ? "Enlist first" : s2.army < 2 ? "Boot camp comes first" : null, OnDone = l => l.EnterOffice() });
        }

        void ArmyActs(Workplace w)
        {
            var s = w.St;
            s["formation"].Add(new Act { Name = "Fall in for formation", Minutes = 2, Blocked = s2 => Open("formation") ? null : "Formation's done for today", OnDone = l => l.StartCoroutine(l.FormationDuty(false)) });
            s["formation"].Add(new Act { Name = "Call the drill", Minutes = 2, Blocked = s2 => Open("lead") ? null : "Sergeants and up lead the drill", OnDone = l => l.StartCoroutine(l.FormationDuty(true)) });
            s["brief"].Add(new Act { Name = "Get today's orders", Minutes = 20, Trains = Skill.Charisma, Xp = 30, Blocked = s2 => Open("orders") ? null : "You have your orders", Ask = () => Pick(ArmyOrders), OnDone = l => l.OrdersDone(l.Asked) });
            s["brief"].Add(new Act { Name = "Ship out on a mission", Minutes = 0, Line = "Ready to ship out, ma'am.", Blocked = s2 => DeployBlocked(s2), OnDone = l => l.ShipOut() });
            s["brief"].Add(new Act { Name = "Command an operation", Minutes = 0, Line = "Gentlemen. Ladies. Let's begin.", Blocked = s2 => s2.careerLevel < 10 ? "Generals only" : s2.generalOpDay == s2.day ? "One operation a day" : null, OnDone = l => l.OpenOperation() });
            s["brief"].Add(new Act { Name = "Study the maps", Minutes = 30, Trains = Skill.Creativity, Xp = 25, Main = Need.Fun, Gain = 10 });
            s["pt"].Add(new Act { Name = "Do PT", Minutes = 2, Blocked = s2 => Open("pt") ? null : "You've done PT today", OnDone = l => l.StartCoroutine(l.PtDuty()) });
            s["pt"].Add(new Act { Name = "Extra push-ups", Minutes = 20, Anim = "idle", Trains = Skill.Fitness, Xp = 40, Also = new[] { (Need.Energy, -18f), (Need.Hygiene, -20f) } });
            s["course"].Add(new Act { Name = "Run the obstacle course", Minutes = 2, Blocked = s2 => Open("course") ? null : "You've run it today", OnDone = l => l.StartCoroutine(l.CourseDuty()) });
            s["range"].Add(new Act { Name = "Qualify on the range", Minutes = 2, Blocked = s2 => Open("range") ? null : "Range time is done today", OnDone = l => l.StartCoroutine(l.RangeDuty()) });
            s["bunk"].Add(new Act { Name = "Square away your bunk", Minutes = 2, Blocked = s2 => Open("bunk") ? null : "Your bunk is squared away", OnDone = l => l.StartCoroutine(l.BunkDuty()) });
            s["bunk"].Add(new Act { Name = "Grab some rack time", Minutes = 30, Main = Need.Energy, Gain = 60 });
            s["guard"].Add(new Act { Name = "Stand guard duty", Minutes = 60, Trains = Skill.Aim, Xp = 25, Blocked = s2 => Open("guard") ? null : "Someone else has the watch", Ask = () => Pick(GuardCalls), OnDone = l => l.OrdersDone(l.Asked, "guard") });
            s["train"].Add(new Act { Name = "Train for your route", Minutes = 45, Pose = Pose.Sit, Trains = Skill.Driving, Xp = 30, Blocked = s2 => Open("train") ? null : "You've trained today", Ask = () => Pick(RouteDrills()), OnDone = l => l.Finish("train", l.Asked, l.Says(l.Asked, "The instructor nods: \"That's how it's done.\"", "\"Not bad. Run it again tomorrow.\"", "\"You'd have lost the crew. Again!\"")) });
            s["train"].Add(new Act { Name = "Run a free sim", Minutes = 30, Pose = Pose.Sit, Main = Need.Fun, Gain = 40, Trains = Skill.Driving, Xp = 20 });
            w.Boss.Add(new Act { Name = "Ask to change routes", Minutes = 5, Line = "Ma'am, I'd like to retrain.", Blocked = s2 => s2.army == 2 ? null : "Finish boot camp first", OnDone = l => l.OpenRoutes(false) });
            w.Boss.Add(new Act { Name = "Request discharge", Minutes = 0, Line = "Ma'am, I'd like to talk about getting out.", Blocked = s2 => s2.army == 2 && s2.career == "army" ? null : "Finish boot camp first", OnDone = l => l.OpenDischarge() });
            w.Boss.Add(new Act { Name = "Salute the captain", Minutes = 1, Main = Need.Social, Gain = 30, Line = "Good morning, ma'am!", OnDone = l => l.You.Hands.Set(PocketPet.Gesture.Kind.Salute) });
            if (w.Sergeant != null)
            {
                var sgt = w.Sergeant.gameObject.AddComponent<Thing>();
                sgt.Id = "reyes"; sgt.Title = "Drill Sergeant Reyes";
                sgt.Stand = w.StandSpot + new Vector3(0, -0.5f, -2.2f); sgt.Face = 0;
                var col = w.Sergeant.GetComponent<CapsuleCollider>();
                sgt.Add(new Act { Name = "Report to the drill sergeant", Minutes = 3, Main = Need.Social, Gain = 20, Line = "Private reporting, Drill Sergeant!", OnDone = l => l.Toast("Sgt. Reyes: \"" + l.ReyesLine() + "\"") });
            }
        }

        string ReyesLine()
        {
            string[] lines =
            {
                "Did I say you could talk? Outstanding. Carry on.",
                "Boots shined, cover straight. That's what I like to see.",
                "Hydrate, Private. Then hydrate again.",
                "The Army runs on discipline and coffee. Mostly discipline.",
                "You made it through my boot camp. Don't make me regret it.",
            };
            return lines[UnityEngine.Random.Range(0, lines.Length)];
        }

        /// What the recruiter says, and the contract.
        public void OpenEnlist()
        {
            if (Soldier && Save.army < 2) { Toast("You've signed. Boot camp starts now."); StartCoroutine(BootCamp(null)); return; }
            Hud.OpenStory("military-medal", "Army Recruiting", new Vector2(1180, 690), out var body);
            bool vet = Save.army == 2;
            string text = vet
                ? "Staff Sergeant Nia Carter looks up from her desk.\n\n\"Welcome back, soldier. You've already earned your boots, so no boot camp this time. Sign here and you're back in as a Private at Camp Ironwood.\""
                : "Staff Sergeant Nia Carter shakes your hand.\n\n\"Here's the deal. You ship out today to Camp Ironwood for 3 days of boot camp: a drill sergeant, 0500 wake-ups, PT, the obstacle course and the rifle range. Make it to graduation and you pick your route: Infantry, Armor, Aviation or Navy.\n\nFollow orders and you'll climb from Recruit to General. Pay starts at $15 an hour and tops out at $125. And when you get out one day, veterans get benefits nobody else can.\"";
            var t = Ui.Label("Text", body, text, 25, Color.white, false, TextAnchor.UpperLeft);
            Ui.Place(t.rectTransform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(1110, 420));
            string blocked = Save.wanted > 0 ? "Not with the police after you" : AtWork && !Soldier ? "Leave work first" : null;
            var sign = Hud.Pill(body, blocked ?? (vet ? "Re-enlist" : "Sign the contract and ship out"), blocked == null ? Hud.Mint : new Color(1, 1, 1, 0.12f), blocked == null ? Hud.Ink : Hud.Muted, 25, () =>
            {
                if (blocked != null) { Toast(blocked, true); return; }
                Hud.CloseModal();
                Enlist();
            });
            Ui.Place((RectTransform)sign.transform, new Vector2(1, 0), new Vector2(1, 0), Vector2.zero, new Vector2(520, 78));
            var later = Hud.Pill(body, "Not yet", new Color(1, 1, 1, 0.1f), Color.white, 23, Hud.CloseModal);
            Ui.Place((RectTransform)later.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-540, 0), new Vector2(200, 78));
        }

        void Enlist()
        {
            if (AtWork) LeaveOffice();
            Save.career = "army";
            Save.daysAtLevel = 0; Save.perf = 55;
            Save.hiredDay = Save.day;
            Save.taskDay = -1; Save.endedDay = -1;
            if (Save.army == 2)
            {
                Save.careerLevel = 1;
                Sfx("jingle_skill", 0.7f);
                Burst(You.Head, Hud.Mint);
                Toast("Welcome back, Private. Report to Camp Ironwood on the next weekday at 9 AM.");
                return;
            }
            Save.army = 1;
            Save.careerLevel = 0;
            StartCoroutine(BootCamp(null));
        }

        // ---------- Uniform ----------

        void ArmyDress(bool on, int hat = ArmyKit.Cap)
        {
            if (on)
            {
                You.Look.Rebuild(Save.body, Save.skin, Save.hair, 100, 100, 100, 1, 0);
                You.Hands?.Restart();
                ArmyKit.Hat(You.Look, hat);
            }
            else
            {
                ArmyKit.Clear(You.Look);
                You.Restyle(Save);
            }
        }

        /// Called when you walk onto the base and when you leave it.
        void ArmyArrive()
        {
            ArmyDress(true);
            ResetCampCrew();
            Rig.FollowTarget = You.transform; Rig.Distance = 24; Rig.Pitch = 46;
            if (Save.armyRoute == "" && Save.army == 2) OpenRoutes(true);
        }
        bool armyScript;   // a scripted moment (a drill, the course): you're moved by the script, not the sim
        void ArmyDepart() { ArmyDress(false); }

        void ResetCampCrew()
        {
            var w = Camp;
            if (w == null) return;
            for (int i = 0, k = 0; i < w.FormSlots.Count; i++)
            {
                if (i == Workplace.MySlot) continue;
                var r = w.Recruits[k++];
                r.transform.position = w.FormSlots[i]; r.transform.rotation = Quaternion.identity;
                r.GetComponent<Drill>()?.Set(Drill.Move.Rest);
            }
            if (w.Sergeant != null) { w.Sergeant.transform.position = w.StandSpot; w.Sergeant.transform.rotation = Quaternion.Euler(0, 180, 0); w.Sergeant.GetComponent<Drill>()?.Set(Drill.Move.Rest); }
        }

        // ---------- Daily duties ----------

        void OrdersDone(int score, string type = "orders")
        {
            if (score >= 2) Save.armyOrders++;
            if (score < 0)
            {
                Save.armyReprimands++;
                Finish(type, score, "Written reprimand: you didn't follow orders. " + BossName + " is watching you now.");
                return;
            }
            Finish(type, score, Says(score, BossName + ": \"Exactly what I asked for. Good soldier.\"", BossName + ": \"It got done. Next time, by the book.\"", ""));
        }

        IEnumerator FormationDuty(bool lead)
        {
            var w = Camp;
            You.ResetAll();
            You.Place(w.FormSlots[Workplace.MySlot], 0);
            FormationCamera(w, true);
            armyScript = true;
            float score = 0;
            yield return OrdersDrill(lead ? "You call the drill" : "Morning formation", lead, lead ? 10 : 8, s => score = s);
            int sc = score >= 0.9f ? 2 : score >= 0.65f ? 1 : score >= 0.4f ? 0 : -1;
            if (sc >= 2) Save.armyOrders++;
            Finish(lead ? "lead" : "formation", sc, Says(sc, lead ? "The platoon moved like one machine. Captain Brooks noticed." : "Sgt. Reyes: \"Sharp! Now THAT is a platoon.\"", "Sgt. Reyes: \"Sloppy in spots. Tighten it up.\"", "Sgt. Reyes: \"My grandmother drills better than that!\""));
            ResetCampCrew();
            You.Hands.Clear();
            armyScript = false;
            CampCamera(w);
        }

        IEnumerator PtDuty()
        {
            var w = Camp;
            You.ResetAll();
            You.Place(w.St["pt"].Stand, 0);
            Rig.FollowTarget = null; Rig.Focus = w.St["pt"].Stand + Vector3.up * 0.5f; Rig.Yaw = 140; Rig.Pitch = 22; Rig.Distance = 5.5f;
            armyScript = true;
            var drill = MyDrill();
            drill.Set(Drill.Move.Pushups);
            float score = 0;
            yield return MiniMash("PUSH-UPS!", "Tap fast. Every tap is a push-up.", 8, 30, s => score = s);
            drill.Set(Drill.Move.Jacks);
            float jacks = 0;
            yield return MiniMeter("JUMPING JACKS", "Tap when the marker hits the beat", 1.6f, 0.3f, p => jacks = MeterScore(p, 0.3f));
            drill.Set(Drill.Move.None);
            You.Hands.Clear();
            GiveXp(Skill.Fitness, 45);
            Save[Need.Energy] -= 12; Save[Need.Hygiene] -= 18;
            float total = score * 0.7f + jacks * 0.3f;
            int sc = total >= 0.85f ? 2 : total >= 0.6f ? 1 : total >= 0.35f ? 0 : -1;
            armyScript = false;
            Finish("pt", sc, Says(sc, "Max push-ups! Sgt. Reyes almost smiled.", "Solid PT. Your arms are jelly.", "Sgt. Reyes: \"Is that all you've got?\""));
            CampCamera(w);
        }

        IEnumerator CourseDuty()
        {
            var w = Camp;
            float score = 0;
            armyScript = true;
            yield return RunCourse(w, s => score = s, null);
            armyScript = false;
            int sc = score >= 0.85f ? 2 : score >= 0.6f ? 1 : score >= 0.35f ? 0 : -1;
            GiveXp(Skill.Fitness, 50);
            Finish("course", sc, Says(sc, "New personal best on the course!", "Course done. Mud everywhere.", "You fell off the beam. Twice."));
            CampCamera(w);
        }

        IEnumerator RangeDuty()
        {
            var w = Camp;
            int hits = 0;
            armyScript = true;
            yield return Shoot(w, 5, h => hits = h, null);
            armyScript = false;
            int badge = hits >= 5 ? 3 : hits >= 4 ? 2 : hits >= 3 ? 1 : 0;
            if (badge > Save.armyBadge) { Save.armyBadge = badge; Toast("New badge: " + BadgeNames[badge] + "!"); }
            int sc = hits >= 5 ? 2 : hits >= 4 ? 1 : hits >= 3 ? 0 : -1;
            Finish("range", sc, hits + " of 5 on target.  " + Says(sc, "Range officer: \"Tight group!\"", "Range officer: \"Good shooting.\"", "Range officer: \"Breathe, then squeeze.\""));
            CampCamera(w);
        }

        IEnumerator BunkDuty()
        {
            var w = Camp;
            float a = 0, b = 0;
            armyScript = true;
            yield return Inspection(w, s => a = s, null, false);
            armyScript = false;
            b = a;
            int sc = b >= 0.85f ? 2 : b >= 0.6f ? 1 : b >= 0.35f ? 0 : -1;
            Finish("bunk", sc, Says(sc, "Sgt. Reyes bounces a coin off your blanket. \"Squared away.\"", "\"Passable. Barely.\"", "Sgt. Reyes flips your mattress. \"AGAIN!\""));
            CampCamera(w);
        }

        Drill MyDrill() => You.GetComponent<Drill>() ?? You.gameObject.AddComponent<Drill>();

        void GiveXp(Skill s, float xp)
        {
            int i = (int)s;
            int before = Skills.Level(Save.skills[i]);
            Save.skills[i] += xp;
            int after = Skills.Level(Save.skills[i]);
            if (after > before) { Toast(Skills.Names[i] + " skill is now level " + after + "!"); Sfx("jingle_skill", 0.6f); Burst(You.Head, Hud.Mint); }
        }

        void CampCamera(Workplace w)
        {
            if (w == null) return;
            Rig.Mode = CameraRig.View.Overview;
            Rig.Bounds = w.Bounds;
            Rig.FollowTarget = You.transform;
            Rig.Focus = You.transform.position; Rig.Yaw = 0; Rig.Pitch = 48; Rig.Distance = 20;
        }

        void FormationCamera(Workplace w, bool front)
        {
            Rig.Mode = CameraRig.View.Overview;
            Rig.FollowTarget = null;
            Rig.Bounds = w.Bounds;
            // Front: from beside the reviewing stand, low enough that the platoon sits above the
            // drill panel and the flagpole stays out of the shot.
            if (front) { Rig.Focus = w.O + new Vector3(12.8f, -1.0f, 8.9f); Rig.Yaw = 160; Rig.Pitch = 22; Rig.Distance = 9.5f; }
            else { Rig.Focus = w.O + new Vector3(13.4f, 1.2f, 10.6f); Rig.Yaw = 12; Rig.Pitch = 20; Rig.Distance = 11; }
        }

        // ---------- Routes ----------

        public void OpenRoutes(bool first)
        {
            Hud.OpenModal(first ? "Choose your route" : "Change your route", new Vector2(1500, 800), out var body);
            var intro = Ui.Label("Intro", body, first ? "You graduated! Pick where you want to serve. You can retrain later by asking Captain Brooks." : "Now: " + RouteName + ". Retraining resets nothing else.", 22, Hud.Muted, false, TextAnchor.UpperLeft);
            Ui.Place(intro.rectTransform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(1420, 34));
            float colW = (1432 - 3 * 16) / 4f;
            for (int g = 0; g < RouteGroups.Length; g++)
            {
                var (id, name, color, blurb) = RouteGroups[g];
                var card = Hud.Card(name, body, new Color(1, 1, 1, 0.07f));
                Ui.Place(card.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(g * (colW + 16), -48), new Vector2(colW, 600));
                var band = Ui.Panel("Band", card.transform, Shapes.Hex(color), false, 1.6f);
                Ui.Place(band.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, -14), new Vector2(colW - 28, 74));
                var nl = Ui.Label("Name", band.transform, name.ToUpperInvariant(), 30, Color.white, true);
                Ui.Stretch(nl.rectTransform);
                var bl = Ui.Label("Blurb", card.transform, blurb, 19, Hud.Muted, false, TextAnchor.UpperLeft);
                Ui.Place(bl.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -100), new Vector2(colW - 34, 70));
                int k = 0;
                foreach (var r in Routes)
                {
                    if (r.Group != id) continue;
                    var route = r;
                    bool mine = Save.armyRoute == r.Id;
                    var b = Hud.Pill(card.transform, r.Name, mine ? Hud.Gold : Hud.Mint, Hud.Ink, 23, () => PickRoute(route, first));
                    Ui.Place((RectTransform)b.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -184 - k * 102), new Vector2(colW - 32, 64));
                    var rb = Ui.Label("Role blurb", card.transform, r.Blurb, 16, Hud.Muted, false, TextAnchor.UpperCenter);
                    Ui.Place(rb.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -252 - k * 102), new Vector2(colW - 32, 26));
                    k++;
                }
            }
        }

        void PickRoute(Route r, bool first)
        {
            bool changed = Save.armyRoute != "" && Save.armyRoute != r.Id;
            Save.armyRoute = r.Id;
            Hud.CloseModal();
            Sfx("jingle_skill", 0.7f);
            Burst(You.Head, Hud.Gold);
            Toast(first ? "Route: " + r.Name + ". Your training starts at the Training Center." : changed ? "Retrained as " + r.Name + "." : "You're a " + r.Name + ".");
        }

        Careers.Choice[] RouteDrills()
        {
            switch (RouteGroup)
            {
                case "armor": return new[]
                {
                    C("Tank simulator", "Your tank is on a ridge and the enemy can see your whole hull.", ("Back down so only the turret shows", 2), ("Charge straight at them", -1), ("Stop and wait", 0)),
                    C("Tank simulator", "The gunner calls a target, but friendly trucks are right behind it.", ("Hold fire and call for a new angle", 2), ("Fire anyway", -1), ("Switch to the machine gun", 0)),
                    C("Tank simulator", "Mud ahead. The road around it is longer.", ("Take the road, keep the tracks", 2), ("Floor it through the mud", -1), ("Ask the commander", 1)),
                };
                case "aviation": return new[]
                {
                    C("Flight simulator", "Low on fuel, and the target is still 10 minutes out.", ("Report it and head back to refuel", 2), ("Push on and hope", -1), ("Circle and wait", 0)),
                    C("Flight simulator", "Strong crosswind on the landing pad.", ("Nose into the wind and come in slow", 2), ("Land fast to get it over with", -1), ("Go around once", 1)),
                    C("Flight simulator", "A warning light blinks during a hover.", ("Run the checklist and tell the crew", 2), ("Ignore it", -1), ("Tap the light", 0)),
                };
                case "navy": return new[]
                {
                    C("Bridge simulator", "A fishing boat drifts across your bow.", ("Sound the horn and slow to give it room", 2), ("Hold course, they'll move", -1), ("Turn hard at full speed", 0)),
                    C("Bridge simulator", "Sonar picks up something big below.", ("Slow, go quiet and report it", 2), ("Ping it as loud as you can", 0), ("Ignore it", -1)),
                    C("Bridge simulator", "A storm is building on the route home.", ("Plot a course around it", 2), ("Go straight through", -1), ("Drop anchor", 0)),
                };
                default: return new[]
                {
                    C("Squad simulator", "Your squad comes under fire crossing a road.", ("Get to cover, then return fire", 2), ("Run for it in the open", -1), ("Freeze", -1)),
                    C("Squad simulator", "A squadmate is down behind a wall.", ("Cover them while the medic moves", 2), ("Leave them", -1), ("Run over alone", 0)),
                    C("Squad simulator", "The radio says hold the building until relieved.", ("Hold and keep the radio on", 2), ("Leave to chase the enemy", -1), ("Hold, but go quiet on the radio", 0)),
                };
            }
        }

        // ---------- What a soldier decides ----------

        static readonly Careers.Choice[] ArmyOrders =
        {
            C("Today's orders", "Captain Brooks: \"Hold the front gate until 1400. Nobody in without a pass.\" At 1330 a friend shows up without one.", ("Turn them away kindly and call the duty desk", 2), ("Wave them in, it's just a friend", -1), ("Leave the gate to go ask", 0)),
            C("Today's orders", "\"Clean and inventory the armory.\" Two rifles aren't on the list.", ("Report it to the captain right away", 2), ("Add them to the list quietly", -1), ("Ignore it, not your problem", -1)),
            C("Today's orders", "\"Have the convoy trucks fueled by noon.\" The fuel pump breaks at 1100.", ("Call the motor pool and report the delay", 2), ("Skip two trucks and say they're done", -1), ("Wait for someone to notice", 0)),
            C("Today's orders", "\"Wait for my signal before moving.\" The squad next to you starts moving early.", ("Hold until the signal", 2), ("Move with them", -1), ("Radio to ask if the plan changed", 1)),
            C("Today's orders", "\"Escort the new recruits to the mess hall.\" One of them is homesick and slow.", ("Encourage them and keep the group together", 2), ("Leave them behind", -1), ("Yell at them", 0)),
            C("Today's orders", "\"Lights out at 2100 sharp.\" Your bunkmates want to play cards until midnight.", ("Lights out at 2100. Cards on the weekend", 2), ("One more hand won't hurt", -1), ("Play, but with a flashlight", -1)),
        };

        static readonly Careers.Choice[] GuardCalls =
        {
            C("Guard duty", "0200. A light flashes in the trees past the back fence.", ("Report it on the radio and keep eyes on it", 2), ("Fire a warning shot", -1), ("It's probably nothing", -1)),
            C("Guard duty", "Your relief is 20 minutes late and you're starving.", ("Stay at your post and radio the desk", 2), ("Leave, they'll show up", -1), ("Sit down and rest", 0)),
            C("Guard duty", "A truck at the gate says it has a delivery but no paperwork.", ("Hold it outside and call the duty officer", 2), ("Let it in", -1), ("Send it away", 0)),
            C("Guard duty", "Someone sneaks back from town after curfew.", ("Log it and report it, by the book", 2), ("Look the other way", -1), ("Make them do push-ups and forget it", 0)),
        };

        Careers.Choice[] ArmyBudget() => new[]
        {
            C("Training budget", "You have money for one upgrade this quarter.", ("New body armor for every soldier", 2), ("A fancier officers' lounge", -1), ("Split it, a little of everything", 1)),
            C("Fuel and ammo", "Fuel prices doubled this month.", ("Move some drills to the simulators", 2), ("Cancel all drills", -1), ("Ignore it and overspend", 0)),
        };

        Careers.Choice[] ArmyBigCall() => new[]
        {
            C("Joint exercise", "Command asks Camp Ironwood to host a week-long exercise with the Navy.", ("Yes, and plan every detail with the port", 2), ("Yes, figure it out as we go", 0), ("Decline", -1)),
            C("Disaster relief", "A flood hit Maple. The mayor asks for help.", ("Send trucks, medics and engineers", 2), ("Send a few volunteers", 1), ("Not the Army's job", -1)),
        };
    }
}
