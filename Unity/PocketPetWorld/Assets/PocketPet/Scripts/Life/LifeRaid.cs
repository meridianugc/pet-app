using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Crew war: text your crew, pick them up in a car with enough seats, roll up on a rival
    /// crew's spot and take it. The crew rides along (more seats = more shooters), leans out
    /// the windows for a drive-by, then piles out and fights beside you. Win and you grab the
    /// rival's stash. Action-movie style like the rest of the combat: sparks, knockouts, no blood.
    public partial class Life
    {
        class Rival
        {
            public string Name, Place, Blurb, Color;
            public Vector3 Rough;     // snapped to the nearest road when the raid starts
            public int Guards, Pay, Product;
            public float Hp;
        }

        static readonly Rival[] Rivals =
        {
            new Rival { Name = "Vipers", Place = "the Flats", Blurb = "The crew that keeps moving on your blocks. They hang out on the Flats' north street.", Color = "#FF6B6B", Rough = new Vector3(262, 0, -112), Guards = 5, Pay = 3000, Product = 6, Hp = 60 },
            new Rival { Name = "Night Owls", Place = "the Route 9 motel", Blurb = "They run product out of the motel on the Flats' south side, mostly after dark.", Color = "#E6A43A", Rough = new Vector3(252, 0, -206), Guards = 7, Pay = 4500, Product = 10, Hp = 70 },
            new Rival { Name = "Iron Jacks", Place = "Maple City south", Blurb = "Big-city crew, vests on, rifles out. The hardest hit in town, and the biggest stash.", Color = "#6FA8FF", Rough = new Vector3(600, 0, -330), Guards = 9, Pay = 7000, Product = 14, Hp = 80 },
        };

        partial class Ally
        {
            public Avatar Body;
            public string Name;
            public int Gun;
            public float Hp = 100, NextShot, DownAt = -1, Strafe = 1, StrafeFlip, BoardAt = -1; public bool Dash;
            public bool Down, Aboard, Hired, Frozen;
            public GameObject Held, Stars;
            public Vector3 Pos => Body.transform.position;
            public bool Active => Body != null && !Down && !Aboard;
        }

        const int MuscleFee = 400;
        readonly List<Ally> allies = new List<Ally>();
        int raidStage;            // 0 none, 1 crew waiting at the corner, 2 rolling to the target, 3 fighting, 4 stash to grab, 5 taking the crew home
        int raidTarget = -1, raidMuscle;
        Vector3 raidAt, raidMeet;
        long raidUntil;
        readonly List<Rect> campSolids = new List<Rect>(); GameObject raidCamp;
        float raidChatter, raidStageAt;
        bool raidSpawned;

        bool InRaid => raidStage > 0;
        int AlliesAboard => allies.FindAll(a => a.Aboard && a.Body != null).Count;

        /// Everyone on your crew who can ride with you: runners and dealers.
        List<string> CrewRoster()
        {
            var names = new List<string>();
            for (int i = 0; i < Save.runners; i++) names.Add(RunnerName(i));
            foreach (var d in Save.dealerNames) if (!names.Contains(d)) names.Add(d);
            if (names.Count > 6) names.RemoveRange(6, names.Count - 6);
            return names;
        }

        /// Seats besides the driver in the car you're using now.
        static int CrewSeats(Car.Model m)
        {
            if (m == null) return 1;
            switch (m.Kit)
            {
                case "bl-suv": return 6;
                case "bl-wagon": case "bl-luxe": case "bl-trail": case "bl-hauler": return 4;
                case "bl-hatch": case "bl-tuner-r": case "bl-v8": return 3;
                case "van": return 7;
                default: return Mathf.Max(1, m.Seats - 1);
            }
        }

        static string RaidBlocked(LifeSave s) => !s.dealOn ? "Meet Vic first" : s.guns.Count == 0 ? "You need a gun first" : null;

        // ---------- The Crew war tab in Side hustles ----------

        void CrewWarPage(RectTransform body)
        {
            var crew = CrewRoster();
            string ride = MyCar != null ? MyCar.Spec.Full + " seats " + CrewSeats(MyCar.Spec) + " crew" : "No car";
            for (int r = 0; r < Rivals.Length; r++)
            {
                var rv = Rivals[r];
                bool cooling = Save.raidDay != null && r < Save.raidDay.Length && Save.raidDay[r] == Save.day;
                string lines = rv.Blurb + "\n\n" + rv.Guards + " shooters at " + rv.Place + ".\nTake: $" + rv.Pay.ToString("N0") + " dirty + " + rv.Product + " bags."
                    + (raidStage > 0 && raidTarget == r ? "\n\nRolling on them now." : cooling ? "\n\nYou already hit them today." : "")
                    + "\n\nYour crew: " + (crew.Count == 0 ? "nobody yet" : string.Join(", ", crew)) + ".\n" + ride + ".";
                var buttons = new List<(string, bool, Action)>();
                string why = RaidBlocked(Save) ?? (raidStage > 0 ? (raidTarget == r ? null : "Finish this hit first") : cooling ? "Back tomorrow" : null);
                if (raidStage > 0 && raidTarget == r) buttons.Add(("Call it off", true, () => { Hud.CloseModal(); EndRaid("You called it off. The crew heads home."); }));
                else
                {
                    int k = r;
                    buttons.Add((why ?? "Roll out on the " + rv.Name, why == null, () => { Hud.CloseModal(); OpenRaidPlan(k); }));
                }
                HustleCard(body, r, rv.Name, "run", rv.Color, lines, buttons);
            }
        }

        /// Pick who's coming: your crew, plus up to three hired shooters from Vic.
        void OpenRaidPlan(int r)
        {
            var rv = Rivals[r];
            var crew = CrewRoster();
            int seats = MyCar != null ? CrewSeats(MyCar.Spec) : 1;
            Hud.OpenStory("crossed-swords", "Hit the " + rv.Name, new Vector2(980, 600), out var body);
            int muscle = raidMuscle = Mathf.Clamp(raidMuscle, 0, 3);
            string Text() => (crew.Count == 0 ? "You have no runners or dealers yet, so hire some shooters from Vic." : "Your crew: " + string.Join(", ", crew) + ".")
                + "\nHired shooters: " + muscle + " ($" + MuscleFee + " each, paid now)" + (HomeCrew.Count > 0 ? ". " + string.Join(", ", HomeCrew.ConvertAll(h => SquadFaces[h.who].Name)) + " come first, for nothing" : "") + ".\n\n"
                + "They'll meet you at the corner. Pick them up in a car with enough seats: your " + (MyCar != null ? MyCar.Spec.Full : "car") + " fits " + seats + (seats < crew.Count + muscle ? ", so " + (crew.Count + muscle - seats) + " stay behind. A Kestrel Ridge SUV fits 6." : ".")
                + "\n\nDrive past slow and the crew shoots out the windows. Stop and everyone piles out.";
            var text = Ui.Label("Text", body, Text(), 25, Color.white, false, TextAnchor.UpperLeft);
            Ui.Stretch(text.rectTransform, 0, 0, 0, 100);
            var minus = Hud.Pill(body, "- shooter", new Color(1, 1, 1, 0.14f), Color.white, 24, () => { muscle = Mathf.Max(0, muscle - 1); text.text = Text(); });
            Ui.Place((RectTransform)minus.transform, new Vector2(0, 0), new Vector2(0, 0), Vector2.zero, new Vector2(190, 74));
            var plus = Hud.Pill(body, "+ shooter", new Color(1, 1, 1, 0.14f), Color.white, 24, () => { muscle = Mathf.Min(3, muscle + 1); text.text = Text(); });
            Ui.Place((RectTransform)plus.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(204, 0), new Vector2(190, 74));
            var go = Hud.Pill(body, "Text the crew", Hud.Mint, Hud.Ink, 26, () =>
            {
                if (crew.Count + muscle == 0) { Toast("Bring at least one shooter.", true); return; }
                if (!CanBuy(Save, Mathf.Max(0, muscle - HomeCrew.Count) * MuscleFee)) { Toast("Not enough cash for the shooters.", true); return; }
                Hud.CloseModal();
                StartRaid(r, muscle);
            });
            Ui.Place((RectTransform)go.transform, new Vector2(1, 0), new Vector2(1, 0), Vector2.zero, new Vector2(300, 74));
        }

        // ---------- Start: the crew waits at the corner ----------

        void StartRaid(int r, int muscle)
        {
            if (raidStage > 0) EndRaid(null);
            var mates = HomeCrew; if (muscle > mates.Count) PayMixed((muscle - mates.Count) * MuscleFee);
            raidTarget = r; raidMuscle = muscle;
            var rv = Rivals[r];
            var node = Town.NearestNode(rv.Rough);
            raidAt = node != null ? node.P : rv.Rough;
            raidAt.y = 0;
            raidMeet = RunnerSpot(0);
            raidSpawned = false;
            raidStage = 1; raidStageAt = Time.time;
            raidUntil = Now + 600;
            var names = CrewRoster();
            for (int i = 0; i < muscle; i++) names.Add(i < mates.Count ? SquadFaces[mates[i].who].Name : new[] { "Brick", "Smoke", "Duke" }[i]);
            for (int i = 0; i < names.Count; i++)
            {
                int look = i * 5 + 2, m = i - (names.Count - muscle); var f = m >= 0 && m < mates.Count ? SquadFaces[mates[m].who] : null;
                var body = f != null ? Avatar.Spawn(Town.transform, f.Model, f.Skin, f.Hair, 4, 1, names[i]) : Avatar.Spawn(Town.transform, Avatar.Bodies[look % Avatar.Bodies.Length].model, (i + 1) % 6, (i * 3) % 8, 4, 1, names[i]);
                var spot = raidMeet + Quaternion.Euler(0, i * 47, 0) * Vector3.forward * (1.2f + (i % 3) * 0.7f);
                if (!Town.Walkable(spot)) spot = raidMeet + new Vector3(i * 0.8f, 0, 0);
                body.transform.position = spot;
                body.transform.rotation = Quaternion.Euler(0, 160 + i * 30, 0);
                body.Play("idle", false, true);
                var a = new Ally { Body = body, Name = names[i], Gun = i % 3 == 2 ? 4 : i % 2 == 0 ? 6 : 5, Hired = i >= names.Count - muscle, Strafe = i % 2 == 0 ? 1 : -1 };
                a.Held = Arms.Make(Town.transform, a.Gun);
                var h = a.Held.AddComponent<GunHold>(); h.Hand = body.Hand; h.Owner = body.transform;
                allies.Add(a);
            }
            Buzz();
            Sfx("ui_confirmation_002", 0.5f);
            Toast("Crew: \"We're at the corner, strapped. Come get us.\"  Pick them up, then roll on the " + rv.Name + ".");
            SetWaypoint(raidMeet, "Pick up the crew");
        }

        // ---------- The dash button while you drive ----------

        bool RaidAction(out string text, out Action act)
        {
            text = null; act = null;
            if (raidStage == 0 || MyCar == null) return false;
            var p = MyCar.transform.position;
            bool slow = Mathf.Abs(MyCar.Speed) < 1.8f;
            int seats = CrewSeats(MyCar.Spec);
            if (raidStage == 1 || (raidStage == 5 && allies.Exists(a => a.Active)))
            {
                var waiting = allies.FindAll(a => a.Active && (a.Pos - p).magnitude < 20);
                if (waiting.Count > 0 && slow)
                {
                    int fit = Mathf.Min(waiting.Count, Mathf.Max(0, seats - AlliesAboard));
                    text = fit <= 0 ? "No seats left in the " + MyCar.Spec.Name : "Pick up the crew  ·  " + fit + (fit < waiting.Count ? " of " + waiting.Count + " fit" : " getting in");
                    if (fit > 0) act = BoardCrew;
                    return true;
                }
            }
            if (raidStage == 2 && (raidAt - p).magnitude < 28 && slow)
            {
                text = "Roll up on the " + Rivals[raidTarget].Name + "  ·  everyone out";
                act = () => { ExitCar(); };
                return true;
            }
            if (raidStage == 5 && (raidMeet - p).magnitude < 12 && slow && AlliesAboard > 0)
            {
                text = "Drop off the crew  ·  " + AlliesAboard + " aboard";
                act = DropCrew;
                return true;
            }
            return false;
        }

        void BoardCrew()
        {
            if (MyCar == null) return;
            int room = CrewSeats(MyCar.Spec) - AlliesAboard;
            var p = MyCar.transform.position;
            var waiting = allies.FindAll(a => a.Active && (a.Pos - p).magnitude < 20);
            waiting.Sort((x, y) => (x.Pos - p).sqrMagnitude.CompareTo((y.Pos - p).sqrMagnitude));
            int boarded = 0;
            foreach (var a in waiting)
            {
                if (boarded >= room) break;
                a.BoardAt = Time.time + 0.25f * boarded;
                boarded++;
            }
            var left = waiting.Count - boarded;
            Sfx("ui_open_002", 0.5f);
            if (raidStage == 1)
            {
                // Anyone who didn't fit heads home.
                if (left > 0)
                {
                    var names = new List<string>();
                    for (int i = boarded; i < waiting.Count; i++) { names.Add(waiting[i].Name); RemoveAlly(waiting[i]); }
                    Toast("The " + MyCar.Spec.Name + " only fits " + room + ". " + string.Join(" and ", names) + (left == 1 ? " stays" : " stay") + " behind. A Kestrel Ridge SUV fits 6.", true);
                }
                raidStage = 2; raidStageAt = Time.time;
                SetWaypoint(raidAt, Rivals[raidTarget].Name);
                Toast(boarded + (boarded == 1 ? " shooter" : " shooters") + " in the car. Roll up on the " + Rivals[raidTarget].Name + " at " + Rivals[raidTarget].Place + ". Slow down near them and the crew shoots out the windows.");
                raidChatter = Time.time + 3;
            }
        }

        void DropCrew()
        {
            var p = MyCar != null ? MyCar.transform.position : MePos;
            int n = 0;
            foreach (var a in allies)
            {
                if (!a.Aboard || a.Body == null) continue;
                a.Aboard = false;
                a.Body.gameObject.SetActive(true);
                if (a.Held != null) a.Held.SetActive(true);
                a.Body.transform.position = p + (MyCar != null ? MyCar.transform.right * 1.3f : Vector3.right) + Vector3.right * (n++ * 0.7f);
            }
            Sfx("jingle_money", 0.5f);
            EndRaid("The crew piles out at the corner. \"Same time next week?\"");
            Save.needs[(int)Need.Social] = Mathf.Min(100, Save.needs[(int)Need.Social] + 20);
        }

        // ---------- Every frame ----------

        void RaidTick(float dt)
        {
            if (raidStage == 0) return;
            if (Town == null) return;
            var me = MePos;

            // Crew climbing in: a quick walk to the passenger side, then they're in.
            foreach (var a in allies)
            {
                if (a.Body == null || a.Aboard || a.BoardAt < 0 || a.Down) continue;
                if (Time.time < a.BoardAt) continue;
                if (MyCar == null || !InCar) { a.BoardAt = -1; continue; }
                var door = MyCar.transform.position + MyCar.transform.right * 1.25f;
                var to = Flat(door - a.Pos);
                if (to.magnitude > 0.5f && Time.time - a.BoardAt < 2.2f)
                {
                    a.Body.transform.position += to.normalized * Mathf.Min(to.magnitude, 4.5f * dt);
                    a.Body.transform.rotation = Quaternion.LookRotation(to + Vector3.forward * 1e-4f);
                    a.Body.Play("run", false, true);
                    continue;
                }
                a.Aboard = true; a.BoardAt = -1;
                a.Body.gameObject.SetActive(false);
                if (a.Held != null) a.Held.SetActive(false);
                Sfx("impactSoft_medium_000", 0.25f);
            }

            if (raidStage == 1 && Now > raidUntil) { EndRaid("The crew got tired of waiting and went home."); return; }

            // Close enough: the rival crew is out front and they've seen you coming.
            if (raidStage >= 2 && raidStage <= 3 && !raidSpawned && (raidAt - me).magnitude < 48) SpawnRivals();

            if (raidStage == 2)
            {
                // Banter on the way.
                if (InCar && AlliesAboard > 0 && Time.time > raidChatter)
                {
                    raidChatter = Time.time + UnityEngine.Random.Range(9f, 15f);
                    var who = allies.Find(a => a.Aboard);
                    string[] lines = { "Turn the music up.", "They don't know we're coming.", "Slow down when we're close. I got the window.", "Everybody strapped?", "This is for the corner.", "Don't stop till I say." };
                    string line = lines[UnityEngine.Random.Range(0, lines.Length)];
                    if (who != null) { Hud.Say(who.Name + ": " + line, CrewColor, 2.6f); Voice.Say(line, false, allies.IndexOf(who), 0.95f); }
                }
                if (InCar && raidSpawned) DriveBy(dt);
                if (!InCar && (raidAt - me).magnitude < 40) CrewOut();
            }
            else if (raidStage == 3)
            {
                if (InCar) DriveBy(dt);
                if (raidSpawned && !foes.Exists(f => f.Raid && f.Active))
                {
                    if (foes.Exists(f => f.Raid && f.GaveUp)) { EndRaid("You drove off and the " + Rivals[raidTarget].Name + " got away."); return; }
                    RaidCleared();
                }
                else if ((raidAt - me).magnitude > 90) { EndRaid("You left the hit. The crew scattered and the " + Rivals[raidTarget].Name + " hold their spot."); return; }
            }
            else if (raidStage == 5)
            {
                // Driving off without them, or taking too long: they find their own way home.
                bool leftThem = InCar && allies.Exists(a => a.Active) && !allies.Exists(a => a.Active && (a.Pos - me).magnitude < 70);
                if (leftThem || Time.time - raidStageAt > 360) { EndRaid(AlliesAboard > 0 ? null : "The crew caught their own ride home."); return; }
            }

            AlliesTick(dt);
        }

        void SpawnRivals()
        {
            raidSpawned = true;
            var rv = Rivals[raidTarget];
            var c = Shapes.Hex(rv.Color);
            raidCamp = new GameObject("Rival camp " + rv.Name);
            raidCamp.transform.SetParent(Town.transform, false);
            raidCamp.transform.position = raidAt;
            var crate = Shapes.Mat(Shapes.Hex("#8A6A45"), 0.2f);
            var barrel = Shapes.Mat(Shapes.Hex("#3E4A5A"), 0.4f);
            for (int i = 0; i < 4; i++)
            {
                var off = Quaternion.Euler(0, i * 90 + 45, 0) * Vector3.forward * 5.5f;
                if (!Town.Walkable(raidAt + off)) continue;
                var b = Shapes.RoundedBox(raidCamp.transform, off + new Vector3(0, 0.45f, 0), new Vector3(1.3f, 0.9f, 0.9f), crate, "Crate", false, 0.04f);
                b.transform.localRotation = Quaternion.Euler(0, i * 23, 0); campSolids.Add(new Rect(raidAt.x + off.x - 0.6f, raidAt.z + off.z - 0.5f, 1.2f, 1.0f)); campSolids.Add(new Rect(raidAt.x + off.x + 0.95f, raidAt.z + off.z + 0.25f, 0.3f, 0.3f));
                Shapes.Cylinder(raidCamp.transform, off + new Vector3(1.1f, 0.5f, 0.4f), new Vector3(0.34f, 0.5f, 0.34f), barrel, "Barrel");
            }
            // Their flag and the stash table. All of it stops bullets, and people.
            campSolids.Add(new Rect(raidAt.x + 0.55f, raidAt.z - 0.35f, 1.3f, 0.7f)); Town.Solids.AddRange(campSolids); FightMap.Stale();
            Shapes.Cylinder(raidCamp.transform, new Vector3(-1.2f, 1.1f, 0), new Vector3(0.07f, 1.1f, 0.07f), Shapes.Mat(Shapes.Hex("#2C2F36"), 0.4f), "Pole");
            Shapes.RoundedBox(raidCamp.transform, new Vector3(-0.88f, 1.85f, 0), new Vector3(0.6f, 0.4f, 0.03f), Shapes.Mat(c, 0.3f), "Bandana", false, 0.02f);
            Shapes.Ball(raidCamp.transform, new Vector3(-1.2f, 2.3f, 0), 0.16f, Shapes.Glow(c), "Glow");
            Shapes.RoundedBox(raidCamp.transform, new Vector3(1.2f, 0.4f, 0), new Vector3(1.4f, 0.8f, 0.8f), crate, "Table", false, 0.04f);
            Shapes.RoundedBox(raidCamp.transform, new Vector3(1.2f, 0.95f, 0), new Vector3(0.7f, 0.32f, 0.4f), Shapes.Mat(Shapes.Hex("#2E7D4F"), 0.3f), "Bag", false, 0.1f);
            Town.Pins.Add((new Vector2(raidAt.x, raidAt.z), c, rv.Name));

            for (int i = 0; i < rv.Guards; i++)
            {
                Vector3 spot = raidAt;
                for (int tries = 0; tries < 10; tries++)
                {
                    var q = raidAt + Quaternion.Euler(0, i * (360f / rv.Guards) + tries * 17, 0) * Vector3.forward * UnityEngine.Random.Range(3f, 9f);
                    if (Town.Walkable(q)) { spot = q; break; }
                }
                bool boss = i == 0;
                var f = SpawnFoe(0, spot, raidTarget == 2 ? (i % 3 == 0 ? 4 : 6) : (i % 2 == 0 ? 5 : 6), rv.Hp + (boss ? 40 : 0), false);
                f.Raid = true; f.Style = raidTarget == 2 ? Manner.Jacks : raidTarget == 1 ? Manner.Owls : Manner.Street;
                if (raidTarget == 2 || boss) f.Armor = boss ? 50 : 25;
                f.NextShot = Time.time + UnityEngine.Random.Range(1.2f, 2.6f);
                MakeCalm(f, raidAt);
            }
            Hud.Say("There they are! They haven't seen us.", CrewColor, 2.2f);
        }

        /// Everyone out: the crew hops out beside the car and gets to work.
        void CrewOut()
        {
            if (raidStage != 2) return;
            raidStage = 3; raidStageAt = Time.time;
            if (!raidSpawned) SpawnRivals();
            UnloadCrew();
            gunOut = Save.gun >= 0;
            SetSpeed(1);
            if (foes.Exists(f => f.Raid && f.Active && f.Calm))
            {
                Hud.Say("Quiet or loud? You start it.", CrewColor, 2.6f);
                Toast("They don't know you're here. Crouch and take the " + Rivals[raidTarget].Name + " one by one, or just start shooting. The crew holds at the car until you do.", true);
                return;
            }
            Hud.Say("Go, go, go!", CrewColor, 2.2f);
            Toast("Take down the " + Rivals[raidTarget].Name + ". Your crew has your back. Hold Fire and use the car for cover.", true);
        }

        /// The crew climbs out beside the car.
        void UnloadCrew()
        {
            var car = MyCar != null ? MyCar.transform : null;
            int n = 0;
            foreach (var a in allies)
            {
                if (!a.Aboard || a.Body == null) continue;
                a.Aboard = false;
                a.Body.gameObject.SetActive(true);
                if (a.Held != null) a.Held.SetActive(true);
                var at = car != null ? car.position + car.right * (n % 2 == 0 ? 1.3f : -1.3f) - car.forward * (0.6f + (n / 2) * 1.1f) : You.transform.position + Vector3.right * n;
                at.y = 0;
                if (!Town.Walkable(at)) at = You.transform.position + Quaternion.Euler(0, n * 60, 0) * Vector3.forward * 1.4f;
                a.Body.transform.position = at;
                a.NextShot = Time.time + 0.6f + n * 0.25f;
                n++;
            }
        }

        /// Crew shooting out the windows while you roll past.
        float driveByClock;
        void DriveBy(float dt)
        {
            if (MyCar == null || AlliesAboard == 0) return;
            if (Mathf.Abs(MyCar.Speed) > 14) return;     // too fast to aim
            if ((driveByClock -= dt) > 0) return;
            driveByClock = Mathf.Lerp(0.5f, 0.22f, AlliesAboard / 6f);
            var car = MyCar.transform;
            Foe best = null; float bd = 26;
            foreach (var f in foes)
            {
                if (!f.Active || !f.Raid) continue;
                float d = Flat(f.Pos - car.position).magnitude;
                if (d < bd && Clear(car.position, f.Pos)) { bd = d; best = f; }
            }
            if (best == null) return;
            if (raidStage == 2) { raidStage = 3; raidStageAt = Time.time; Hud.Say("Light 'em up!", CrewColor, 1.8f); }
            float side = Vector3.Dot(best.Pos - car.position, car.right) >= 0 ? 1 : -1;
            var from = car.position + car.right * 0.95f * side + Vector3.up * 1.25f + car.forward * UnityEngine.Random.Range(-0.6f, 0.4f);
            var gun = Arms.Guns[UnityEngine.Random.value < 0.5f ? 6 : 5];
            var aim = best.Pos + Vector3.up * 1.1f;
            float chance = 0.42f - bd / 60f - Mathf.Abs(MyCar.Speed) / 40f;
            bool hit = UnityEngine.Random.value < Mathf.Clamp(chance, 0.12f, 0.5f);
            var end = hit ? aim : aim + new Vector3(UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(-0.5f, 0.8f), UnityEngine.Random.Range(-1f, 1f));
            Shot(from, end, gun, true);
            if (hit) HitFoe(best, gun.Damage * 0.9f, end); else Spark(end, false);
            if (Save.wanted == 0 && UnityEngine.Random.value < 0.08f) ShotsFired();
        }

        void AlliesTick(float dt)
        {
            bool fight = foes.Exists(f => f.Raid && f.Active && !f.Calm), waiting = !fight && raidStage == 3 && foes.Exists(f => f.Raid && f.Active);
            var me = You.transform.position;
            foreach (var a in allies)
            {
                if (a.Body == null || a.Aboard || a.BoardAt >= 0) continue;
                var p = a.Pos;
                if (a.Down)
                {
                    if (!a.Frozen && Time.time - a.DownAt > 1.3f) { a.Frozen = true; if (!a.Body.Limp) a.Body.Freeze("death"); }
                    if ((!fight && Time.time - a.DownAt > 4) || Time.time - a.DownAt > 16)
                    {
                        // Bleeding but alive: they drag themselves back up and keep going.
                        a.Down = false; a.Frozen = false; a.Hp = 55;
                        Gore.GetUp(a.Body);
                        a.Body.Play("standup", true);
                        a.NextShot = Time.time + 1.4f;
                        NpcLine(a.Body, "I'm good. I'm good.", 2f);
                    }
                    continue;
                }
                if (raidStage == 1) continue;   // waiting at the corner

                Foe target = null; float td = 30;
                if (fight)
                    foreach (var f in foes)
                    {
                        if (!f.Active || f.Calm || f.Held_ || f.Team != 0) continue;
                        float d = Flat(f.Pos - p).magnitude;
                        if (d < td && Clear(p, f.Pos)) { td = d; target = f; }
                    }
                // Down behind something, or told to push: they still know where the nearest one was.
                bool sees = target != null;
                if (fight && !sees && (a.HasHide || order == CrewOrder.Push))
                    foreach (var f in foes)
                    {
                        if (!f.Active || f.Calm || f.Held_ || f.Team != 0) continue;
                        float d = Flat(f.Pos - p).magnitude; if (d < td) { td = d; target = f; }
                    }
                if (!waiting && !a.HasHide && a.Body.TryGetComponent<GunPose>(out var low) && low.Crouch > 0) low.Crouch = Mathf.MoveTowards(low.Crouch, 0, dt * 3);
                var gun = Arms.Guns[a.Gun];
                Vector3 move = Vector3.zero; float speed = 0;
                Vector3 face;
                if (target != null)
                {
                    var to = Flat(target.Pos - p);
                    face = to;
                    bool behind = AllyCover(a, target, td, gun, dt, out move, out speed, out bool fires);
                    if (Time.time > a.StrafeFlip) { a.Dash = !a.Dash; if (a.Dash) a.Strafe = -a.Strafe; a.StrafeFlip = Time.time + (a.Dash ? UnityEngine.Random.Range(0.6f, 1.1f) : UnityEngine.Random.Range(1.6f, 3.2f)); }
                    if (behind) { if (speed > 0 && !fires) face = move; }
                    else if (order == CrewOrder.Back && td < 20) { move = -to.normalized; speed = 3; }
                    else if (order == CrewOrder.Push && td > 7 && Vector3.Dot(to.normalized, pushWay) > -0.2f) { move = to.normalized; speed = 3.2f; }
                    else if (td > gun.Range * 0.8f) { move = to.normalized; speed = 3f; }
                    else if (td < 4) { move = -to.normalized; speed = 1.8f; }
                    else if (a.Dash) { move = Vector3.Cross(Vector3.up, to.normalized) * a.Strafe; speed = 2.9f; }
                    if (fires && sees && Time.time >= a.NextShot && td <= gun.Range)
                    {
                        a.NextShot = Time.time + UnityEngine.Random.Range(0.6f, 1.2f) * (gun.Auto ? 0.7f : 1);
                        var from = Muzzle(a.Held, p + Vector3.up * 1.3f);
                        var aim = target.Pos + Vector3.up * 1.1f;
                        bool hit = UnityEngine.Random.value < Mathf.Clamp(0.5f - td / gun.Range * 0.25f, 0.15f, 0.55f);
                        var end = hit ? aim : aim + new Vector3(UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(-0.5f, 0.8f), UnityEngine.Random.Range(-1f, 1f));
                        Shot(from, end, gun, false);
                        if (hit) HitFoe(target, gun.Damage * 0.7f, end); else Spark(end, false);
                    }
                }
                else
                {
                    // Stick with you: a couple of steps behind, spread out. Told to hold, they stay put.
                    a.HasHide = false; if (order == CrewOrder.Hold && raidStage == 3) me = orderSpot; else me = You.transform.position;
                    int idx = allies.IndexOf(a);
                    var goal = me + Quaternion.Euler(0, 150 + idx * 28, 0) * (You.transform.forward * (2.2f + (idx % 3) * 0.8f));
                    var to = Flat(goal - p);
                    face = to.sqrMagnitude > 0.3f ? to : Flat(me - p);
                    if (waiting) { face = Flat(raidAt - p); GunPose.On(a.Body).Crouch = Mathf.MoveTowards(GunPose.On(a.Body).Crouch, 0.9f, dt * 2); }
                    else if (to.magnitude > 1.2f) { move = to.normalized; speed = to.magnitude > 6 ? 4.2f : 2.2f; }
                }
                if (speed > 0)
                {
                    var step = move * speed * dt;
                    if (WalkableHere(p + step + move * 0.3f)) a.Body.transform.position = p + step;
                    else
                    {
                        var side = Vector3.Cross(Vector3.up, move) * a.Strafe;
                        if (WalkableHere(p + side * speed * dt + side * 0.3f)) a.Body.transform.position = p + side * speed * dt;
                        else { a.Strafe = -a.Strafe; speed = 0; }
                    }
                }
                if (face.sqrMagnitude > 0.01f) a.Body.transform.rotation = Quaternion.Slerp(a.Body.transform.rotation, Quaternion.LookRotation(face), dt * 8);
                GunPose.On(a.Body).Strafe = target != null;
                a.Body.Play(speed > 2.5f ? "run" : speed > 0 ? "walk" : target != null ? "shoot_onehanded" : "idle", false, true);
            }
        }

        /// Foes pick on whoever's closest: you or a crew member they can see. While you're in the
        /// car at a hit, they shoot at the car.
        void RaidAim(Foe f, ref Vector3 me, ref bool hidden, out Ally ally)
        {
            ally = null;
            if (raidStage == 0) return;
            var p = f.Pos;
            if (f.Raid && InCar && MyCar != null && (MyCar.transform.position - raidAt).magnitude < 50) { me = MyCar.transform.position; hidden = false; }
            float best = hidden ? 32 : Flat(me - p).magnitude;
            foreach (var a in allies)
            {
                if (!a.Active || a.BoardAt >= 0) continue;
                float d = Flat(a.Pos - p).magnitude;
                if (d < best && Clear(p, a.Pos)) { best = d; ally = a; }
            }
            if (ally != null) { me = ally.Pos; hidden = false; }
        }

        void HurtAlly(Ally a, float dmg, Vector3 at)
        {
            if (paintOn) { PaintSplash(at, 1); a.Hp -= dmg; if (a.Hp <= 0 && !a.Down) { a.Down = true; a.DownAt = Time.time; a.Frozen = false; NpcLine(a.Body, "I'm hit! Orange everywhere!", 2); a.Body.Play("death"); } return; }
            var dir = ShotDir(at);
            Gore.Hit(at, dir, a.Pos.y, lastShotPower);
            Gore.Wound(a.Body, at);
            a.Hp -= dmg * a.Tough;
            if (a.Hp > 0) { Stagger(a.Body, dir, lastShotPower); Struck(a.Body, BodyParts.Part.Chest, at); return; }
            a.Down = true; a.DownAt = Time.time;
            a.Body.Play("death", true);
            Gore.Ragdoll(a.Body, at, dir, lastShotPower);
            Gore.Pool(a.Body, 0.7f);
            Hud.Say(a.Name + " is down!", Hud.Coral, 1.8f); WentDown(a);
        }

        /// Shots that hit the car while you sit in it: the doors take most of it.
        void HurtInCar(float dmg, Vector3 at)
        {
            Spark(at, false);
            PlayClip(Arms.Sound("ricochet"), 0.3f);
            Hurt(dmg * 0.3f, at);
        }

        void RaidCleared()
        {
            raidStage = 4; raidStageAt = Time.time;
            var rv = Rivals[raidTarget];
            Hud.Say("Clear! Grab the bag!", CrewColor, 2.4f);
            if (raidCamp == null) { GrabRivalStash(); return; }
            var t = raidCamp.AddComponent<Thing>();
            t.Id = "rivalstash"; t.Title = rv.Name + " stash";
            t.Stand = raidAt + new Vector3(1.2f, 0, -1.1f); t.Face = 0;
            var box = raidCamp.AddComponent<BoxCollider>(); box.center = new Vector3(1.2f, 0.6f, 0); box.size = new Vector3(1.6f, 1.3f, 1.0f);
            t.Add(new Act { Name = "Grab their stash", Minutes = 2, Anim = "pickup", Loop = false, Line = "This is ours now.", OnDone = l => l.GrabRivalStash() });
            Toast("The " + rv.Name + " are down. Grab their stash before they wake up!");
        }

        void GrabRivalStash()
        {
            if (raidStage != 4) return;
            var rv = Rivals[raidTarget];
            int crew = allies.Count;
            int pay = rv.Pay + crew * 250;
            DirtyEarn(pay);
            int good = UnityEngine.Random.Range(0, Crystal);
            if (GoodLocked(good)) good = 0;
            Save.dealStock[good] += rv.Product;
            Save.heat = Mathf.Min(100, Save.heat + 10);
            Save.raidWins++;
            if (Save.raidDay == null || Save.raidDay.Length < Rivals.Length) Save.raidDay = new[] { -1, -1, -1 };
            Save.raidDay[raidTarget] = Save.day;
            if (raidTarget == 0)
            {
                // Hitting the Vipers' spot calls off their move on your block.
                if (Save.turfHit >= 0) EndHit(true, "With their spot hit, the Vipers pulled off " + BlockName(Save.turfHit) + ".");
                Save.vipersQuiet = Save.day + 3;
            }
            if (raidCamp != null) { var bag = raidCamp.transform.Find("Bag"); if (bag != null) bag.gameObject.SetActive(false); var th = raidCamp.GetComponent<Thing>(); if (th != null) Destroy(th); }
            Burst(You.Head, CrewColor);
            Sfx("jingle_money", 0.7f);
            Toast("You took the " + rv.Name + "' stash: $" + pay.ToString("N0") + " dirty and " + rv.Product + " " + Goods[good].name.ToLower() + ". Get the crew in the car and drop them at the corner.");
            raidStage = 5; raidStageAt = Time.time;
            SetWaypoint(raidMeet, "Drop off the crew");
            if (!Shooting) Save.Write();
        }

        /// Climb back in: anyone close hops in with you.
        void CrewBoardOnEnter()
        {
            if (raidStage < 3 || MyCar == null) return;
            int room = CrewSeats(MyCar.Spec) - AlliesAboard;
            var p = MyCar.transform.position;
            int k = 0;
            foreach (var a in allies)
            {
                if (k >= room) break;
                if (!a.Active || (a.Pos - p).magnitude > 18) continue;
                a.BoardAt = Time.time + 0.2f * k++;
            }
        }

        void RemoveAlly(Ally a)
        {
            if (a.Held != null) Destroy(a.Held);
            if (a.Stars != null) Destroy(a.Stars);
            if (a.Body != null) Destroy(a.Body.gameObject);
            allies.Remove(a);
        }

        void EndRaid(string text)
        {
            foreach (var a in allies.ToArray()) RemoveAlly(a);
            allies.Clear();
            if (raidCamp != null) Destroy(raidCamp);
            raidCamp = null; foreach (var r in campSolids) Town.Solids.Remove(r); campSolids.Clear(); FightMap.Stale();
            if (raidTarget >= 0 && raidSpawned) Town.Pins.RemoveAll(pin => pin.label == Rivals[raidTarget].Name);
            foreach (var f in foes) if (f.Raid && f.Active) GiveUp(f);
            gaveUpToast = false;
            raidStage = 0; raidTarget = -1; raidSpawned = false;
            ClearWaypoint(false);
            if (!string.IsNullOrEmpty(text)) Toast(text);
        }
    }
}
