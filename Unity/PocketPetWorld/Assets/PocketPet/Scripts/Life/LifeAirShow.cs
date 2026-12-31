using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// What's remembered about the air shows: when the last one was, what's on today, what you've won.
    [Serializable]
    public class AirShowSave
    {
        public int last = -99, held, size, loops, raceWins, stuntWins, best, flew; public double until; public bool on, raced, danced, passed, dared; public float good; public float lap = 999;
    }

    /// The Eastgate Air Show. Peg Dolan rings when she feels like it, you say how big, and it goes up on the grass by the runway
    /// the same minute. All day long planes come over with smoke on; you can race the pylons, fly a routine for three judges, or
    /// send your own fleet over the crowd. The planes you win can't be bought anywhere.
    public partial class Life
    {
        AirShowSave AirDay { get { Save.airline.show ??= new AirShowSave(); return Save.airline.show; } }
        double NowMin => Save.day * 1440.0 + Save.minute; bool ShowOn => AirDay.on && FieldTier >= 2;
        static readonly (string name, string say, int cost, int people, string icon)[] ShowSizes =
        {
            ("A local afternoon", "One stand, four stalls, everybody's cousin.", 15000, 1800, "tent"), ("A big weekend", "Two stands, a balloon, planes from three states.", 60000, 7500, "ferris-wheel"), ("The whole state", "They'll be parking on the interstate.", 180000, 24000, "stadium"),
        };
        Transform showRoot; readonly List<Rect> showSolids = new List<Rect>(); FolkGroup showFolk; float showDue = 90, showAct = 6, showTalk = 12, showShell; int showBuilt = -1; readonly List<Transform> showPodium = new List<Transform>();

        // ---------- When it happens ----------

        /// Every frame, on the ground or in the air.
        void ShowTick(float dt)
        {
            if (Town == null || Abroad.Here != null) { if (showRoot != null) ShowDown(); return; } var me = InPlane && flyer != null ? flyer.Pos : MePos; bool racing = odd != null && (odd.Key == "race" || odd.Key == "stunt");
            if (ShowOn) { float d = Flat(me - PocketPet.Town.ShowIn).magnitude; if (d < 1500 || racing) { if (showRoot == null) ShowUp(); } else if (d > 1900 && showRoot != null) ShowDown(); if (NowMin > AirDay.until && !racing && passing == null) ShowOver(); }
            else if (showRoot != null && !racing) ShowDown();
            if (showRoot != null && showBuilt >= 0) { ActsTick(dt, me, racing); ShowSkyTick(dt, me); }
            if (Shooting || (showDue -= dt) > 0) return; showDue = UnityEngine.Random.Range(25f, 60f); if (InPlane || InCabin || fieldFlying || InCar || Inside || Save.wanted > 0 || Hud.Covered || Hud.Busy || trip != null || Sniping || !OwnField || FieldTier < 2) return;
            if (ShowOn) { if (!AirDay.dared && Luck() < 0.10f && Flat(me - PocketPet.Town.ShowIn).magnitude < 400) ShowDare(); return; }
            int since = Save.day - AirDay.last; if (since > 8 && Luck() < 0.012f * Mathf.Min(since - 8, 10)) { showDue = UnityEngine.Random.Range(400f, 1100f); ShowCall(); } else if (AirDay.raceWins > 0 && since > 1 && Luck() < 0.018f) { showDue = UnityEngine.Random.Range(500f, 1500f); GrudgeCall(); }
        }

        void ShowCall()
        {
            string text = AirDay.held == 0 ? "Hank says you've got the longest empty runway in three counties. I've got forty pilots with nowhere to show off. I'm Peg. Let's do something loud." : Pick("The weather's holding, the pilots are bored and I've got a trailer full of hay bales. Again?", "I just hung up on Silver Bay. I'd rather do it at your place. Today, if you're up for it.", "Somebody asked me when the next one is. I said I'd ask you. I'm asking you.", "I've got a man with a balloon and he's only free today. Say yes.");
            float until = Time.unscaledTime + 420; Notify("airshow" + Save.day, "Peg Dolan", text, "Answer", () => { if (Time.unscaledTime > until || InPlane || fieldFlying) { Toast("She found another field. This time."); return; } ShowAsk(text); }, 9, () => Time.unscaledTime < until);
        }

        void ShowAsk(string text)
        {
            var l = new List<RadialDial.Item>(); for (int i = 0; i < ShowSizes.Length; i++) { int size = i; var s = ShowSizes[i]; bool can = Funds >= s.cost; l.Add(new RadialDial.Item { Label = s.name, Sub = can ? s.say : "You can't cover that today.", Tag = "$" + s.cost.ToString("N0"), Icon = s.icon, Enabled = can, Pick = () => ShowStart(size) }); }
            l.Add(new RadialDial.Item { Label = "Not today", Sub = "She'll ask again. She always does.", Icon = "cross-mark", Pick = () => { AirDay.last = Save.day; Hud.Say("\"Your loss, honey.\" She doesn't sound sad about it.", Hud.Muted, 3); } });
            Hud.OpenDial("An air show at " + FieldTiers[FieldTier].name + "?", l, new RadialDial.Options { Icon = "party-popper", Text = "You put up the stands, she brings the pilots. The gate money's yours, and so is anything you win.", Confirm = true });
        }

        void ShowStart(int size)
        {
            var s = AirDay; Spend(ShowSizes[size].cost, "Air show"); s.on = true; s.last = Save.day; s.size = size; s.held++; s.until = NowMin + 14 * 60; s.raced = s.danced = s.passed = s.dared = false; s.good = 0; showAct = 4; showTalk = 8; ShowDown(); Sfx("jingle_skill", 0.6f); if (AirOn) Air.News("An air show at " + FieldTiers[FieldTier].name + ", today."); if (!Shooting) Save.Write();
            Notify("airshowgo" + Save.day, "Peg Dolan", "Gates are open. " + Pick("There's already a line at the ribs.", "Somebody's grandma beat everybody to the front row.", "I need a pilot for the race and I'm looking at you.") + " Come on over.", "Go to the show", ShowGo, 12, () => ShowOn);
        }

        /// A ride over: from anywhere in town to the arch.
        void ShowGo()
        {
            if (!ShowOn || InPlane || fieldFlying) return; if (InCabin) OffPlane(); You.ResetAll(); Hud.CloseModal(); Through(() => { if (bizIn != null) LeaveBiz(); if (InCar) ExitCar(); if (showRoot == null) ShowUp(); ShowStandAt(PocketPet.Town.ShowIn + new Vector3(0, 0, -5), 0); }, () => showRoot != null);
        }
        void ShowStandAt(Vector3 at, float yaw) { ParkingGarage.FootY = 0; You.gameObject.SetActive(true); You.Place(at, yaw); ParkingGarage.FootY = 0; Rig.Focus = You.transform.position; Rig.Yaw = yaw; Rig.Snap(); }

        /// Everybody goes home: what the day was worth.
        void ShowOver()
        {
            var s = AirDay; if (!s.on) return; s.on = false; var z = ShowSizes[s.size]; float fame = AirOn ? Air.A.fame : 0, draw = 0.72f + 0.10f * (s.raced ? 1 : 0) + 0.10f * (s.danced ? 1 : 0) + 0.10f * (s.passed ? 1 : 0) + 0.2f * s.good + 0.012f * fame; int people = Mathf.RoundToInt(z.people * draw * UnityEngine.Random.Range(0.92f, 1.08f)), pay = people * 10; Earn(pay, "Air show gate"); if (AirOn) { Air.A.fame = Mathf.Min(10, Air.A.fame + 0.15f + 0.2f * s.size * draw); Air.News(people.ToString("N0") + " people looked up at " + FieldTiers[FieldTier].name + "."); }
            Notify("airshowend" + Save.day, "Peg Dolan", people.ToString("N0") + " through the gate. $" + pay.ToString("N0") + ", less what the ribs man ate. " + (s.raced || s.danced ? "They're still talking about you in the parking lot." : "Next time, fly something. They came to see you."), null, null, 9); ShowDown(); if (!Shooting) Save.Write();
        }

        // ---------- The grounds ----------

        static readonly (string id, string name, string body, string fin, string stripe)[] Visitors = { ("p51", "OLD CROW", "#C9CED4", "#C8372D", "#1C2A44"), ("dc3", "", "#D7DBE1", "#1F4E8C", "#1F4E8C"), ("pitts", "", "#C8372D", "#F4F5F7", "#F4F5F7"), ("cub", "", "#F2C230", "#F2C230", "#15171A"), ("geebee", "", "#F4F5F7", "#C8372D", "#C8372D") };

        void ShowUp()
        {
            ShowDown(); var s = AirDay; showBuilt = ShowOn ? s.size : -1; showRoot = new GameObject("Air show").transform; showRoot.SetParent(transform, false); if (showBuilt < 0) { foreach (var p in PylonLine.Pylons) PocketPet.Town.ShowPylon(showRoot, p, showSolids); ShowBlock(); return; }
            showSolids.AddRange(Town.ShowGrounds(showRoot, s.size)); Meadow.Learn(showRoot);      // no grass through the paths and tents
            // Planes from out of town along the edge of the ramp, noses to the people.
            float x = 1590; for (int i = 0; i < 2 + s.size; i++) { var v = Visitors[i]; var spec = AirSpec.Of(v.id); float half = spec.Span; if (x + half * 2 > 1682) continue; x += half; var paint = new Jet.Livery { Name = v.name, Body = v.body, Tail = v.fin, Stripe = v.stripe, Engine = v.stripe, Text = v.fin }; float z = 1906 + spec.NoseD; Airframe.Parked(showRoot, spec.Name, new Vector3(x, 0, 1924), 0, spec, paint, false, true); float body = Mathf.Max(1.2f, spec.Half); showSolids.Add(Rect.MinMaxRect(x - body, 1924 - (spec.Length - spec.NoseD), x + body, 1924 + spec.NoseD)); x += half + 3.5f; }
            ShowBlock(); ShowPeople(); ShowSpots(); var lamp = FlyDark;
        }
        void ShowBlock() { foreach (var r in showSolids) { Town.Solids.Add(r); Car.Solids.Add(r); } }

        void ShowDown()
        {
            ActsDown(); if (showFolk != null) { DropFolk(showFolk); showFolk = null; } foreach (var r in showSolids) { Town.Solids.Remove(r); while (Car.Solids.Remove(r)) { } } showSolids.Clear(); showPodium.Clear(); if (showRoot != null) { FreePlane(showRoot); showRoot = null; } showBuilt = -1;
        }

        void ShowPeople()
        {
            var l = new List<AirYard.Person>(); void P(Vector3 at, float yaw, string model, Gesture.Kind? does = null) => l.Add(new AirYard.Person { At = at, Yaw = yaw, Model = model, Look = l.Count * 3 + 1, Does = does }); string M() => UnityEngine.Random.value < 0.5f ? "Casual_Male" : "Casual_Female";
            P(new Vector3(1650.5f, 0, 1984.9f), 180, "Casual_Female"); int stalls = AirDay.size == 0 ? 4 : 6; for (int i = 0; i < stalls; i++) { var q = Quaternion.Euler(0, PocketPet.Town.ShowStallYaw(i), 0); var at = PocketPet.Town.ShowStallAt(i); P(at + q * new Vector3(0.1f, 0, -0.95f), PocketPet.Town.ShowStallYaw(i), i % 2 == 0 ? "Worker_Male" : "Casual_Female"); for (int n = 0; n < 1 + (i + AirDay.held) % 3; n++) P(at + q * new Vector3(-1.3f, 0, 1.5f + n * 0.95f), PocketPet.Town.ShowStallYaw(i) + 180, M()); }
            showFolk = AddFolk(showRoot, l); showFolk.All[0].Name = "Peg Dolan"; for (int i = 0; i < 8 + AirDay.size * 3; i++) { float x = i % 3 == 0 ? 1641 : 1619 + i % 4 * 2.7f, z = 1988 + i * 9 % 78; Stroll(showFolk, new Vector3(x, 0, z), new Vector3(x + (i % 2 == 0 ? 1.5f : -1.5f), 0, z + 24), M(), i * 5 + 2); }
        }

        void ShowSpots()
        {
            Thing Spot(string id, string title, Vector3 stand, float face, Vector3 size) { var t = MtnSpot(id, title, stand, face, size); t.transform.SetParent(showRoot, true); return t; }
            var peg = Spot("showpeg", "Peg Dolan", PocketPet.Town.ShowPeg + new Vector3(0, 0, 0.6f), 0, V3(3.4f, 2.2f, 1.6f)); peg.Add(new Act { Name = "Sign in to fly", Minutes = 0, Dial = true, OnDone = l => l.PegDial() });
            int stalls = AirDay.size == 0 ? 4 : 6; for (int i = 0; i < stalls; i++) { var st = PocketPet.Town.ShowStalls[i]; float yaw = PocketPet.Town.ShowStallYaw(i); var stand = PocketPet.Town.ShowStallAt(i) + Quaternion.Euler(0, yaw, 0) * new Vector3(0.6f, 0, 1.35f); var t = Spot("showstall" + i, st.sign, stand, yaw + 180, V3(4.2f, 2.4f, 1.6f)); t.Add(new Act { Name = st.sign.Substring(0, 1) + st.sign.Substring(1).ToLower() + " · $" + st.cost, Minutes = 5, Cost = st.cost, Main = Need.Hunger, Gain = st.food, Anim = "idle", Line = st.line }); }
        }

        /// What you can put your name down for.
        void PegDial()
        {
            var s = AirDay; var l = new List<RadialDial.Item>();
            l.Add(new RadialDial.Item { Label = "Race the pylons", Sub = s.raced ? "Once more round, for the noise of it." : "Three laps, four of them, one of you.", Icon = "racing-car", Tag = s.lap < 900 ? "Best lap " + s.lap.ToString("0.0") : null, Pick = RaceDial });
            l.Add(new RadialDial.Item { Label = "Fly a routine", Sub = s.danced ? "Show them something they haven't seen." : "Eighty seconds, three judges, no rules.", Icon = "roller-coaster", Tag = s.best > 0 ? "Best " + (s.best / 10f).ToString("0.0") : null, Pick = StuntDial });
            int can = Parade().Count; l.Add(new RadialDial.Item { Label = "Send your fleet over", Sub = can == 0 ? "You'd need planes for that." : passing != null ? "They're up there now." : can == 1 ? "She goes over low and everybody waves." : can + " of yours, nose to tail, low.", Icon = "airplane", Enabled = can > 0 && passing == null, Pick = FlyPast });
            l.Add(new RadialDial.Item { Label = "Pack it up", Sub = "Send everybody home early.", Icon = "waving-hand", Pick = () => { AirDay.until = NowMin; } });
            Hud.OpenDial("Peg Dolan", l, new RadialDial.Options { Icon = "clipboard", Text = Pick("\"What'll it be? And don't say the ribs.\"", "\"You flying or you looking?\"", "\"Sign there. That's for the insurance. That's also for the insurance.\"") });
        }

        // ---------- The planes you win ----------

        OwnedPlane PrizeOf(string id) => Save.planes.Find(p => p.id == id);
        static Jet.Livery ShowPaint(string id, int look = 0) => id switch
        {
            "p51" => look switch { 1 => new Jet.Livery { Name = "STERLING", Body = "#1B1D22", Belly = "#1B1D22", Tail = "#D8A93A", Stripe = "#D8A93A", Engine = "#1B1D22", Text = "#D8A93A" }, 2 => new Jet.Livery { Name = "NORDVIND", Body = "#DDE6EE", Belly = "#DDE6EE", Tail = "#1F5E8C", Stripe = "#F2C230", Engine = "#1F5E8C", Text = "#1F5E8C" }, 3 => new Jet.Livery { Name = "GRITS", Body = "#C9CED4", Belly = "#C9CED4", Tail = "#2F7D4F", Stripe = "#2F7D4F", Engine = "#2F7D4F", Text = "#2F7D4F" }, _ => new Jet.Livery { Name = "MISS DOLAN", Body = "#CDD2D8", Belly = "#CDD2D8", Tail = "#C8372D", Stripe = "#1C2A44", Engine = "#C8372D", Text = "#C8372D" } },
            "geebee" => look == 0 ? new Jet.Livery { Name = "", Body = "#F4F5F7", Belly = "#F4F5F7", Tail = "#C8372D", Stripe = "#C8372D", Engine = "#C8372D", Text = "#1C2A44" } : new Jet.Livery { Name = "BUDDY", Body = "#F2C230", Belly = "#F2C230", Tail = "#E8742A", Stripe = "#E8742A", Engine = "#E8742A", Text = "#1C2A44" },
            "pitts" => new Jet.Livery { Name = "", Body = "#C8372D", Belly = "#C8372D", Tail = "#F4F5F7", Stripe = "#F4F5F7", Engine = "#C8372D", Text = "#F4F5F7" }, _ => new Jet.Livery { Name = "", Body = "#F4F5F7", Belly = "#F4F5F7", Tail = "#2D6CDF", Stripe = "#F2C230", Engine = "#2D6CDF", Text = "#2D6CDF" },
        };

        /// She's yours. The people who gave her to you put her on the field.
        void WinPlane(string id)
        {
            if (PrizeOf(id) != null) return; var s = AirSpec.Of(id); var c = ShowPaint(id); var p = new OwnedPlane { id = id, tail = TailNumber(s), body = c.Body, fin = c.Tail, stripe = c.Stripe, engine = c.Engine, name = c.Name, nick = id == "p51" ? "Miss Dolan" : "", since = Save.day, stand = FleetFree(s), fuel = 1, prize = true }; var home = FieldSpot(p) ?? HomeOf(p); p.At = home.at; p.yaw = home.yaw; Save.planes.Add(p); stoodFor = null; stoodDue = 0; bool here = Town.FieldArea.Contains(new Vector2(p.x, p.z));
            Notify("showprize" + id, "Peg Dolan", "The " + s.Name + " is yours. Papers are in the door pocket and there's half a sandwich in there too. She's " + (here ? "on your ramp." : "on Fleet Row, over at Maple."), null, null, 9); Burst(You.Head, Hud.Gold); if (!Shooting) Save.Write();
        }

        /// A plane to fly in: one you've won, or one they lend you until you do.
        void WhichPlane(string title, string text, string[] ids, string lent, string promise, Action<string, Jet.Livery> go)
        {
            var l = new List<RadialDial.Item>(); foreach (var id in ids) { var p = PrizeOf(id); if (p == null) continue; string pid = id; bool up = p.shopDay <= Save.day; l.Add(new RadialDial.Item { Label = p.nick != "" ? p.nick : p.Spec.Name, Sub = up ? p.Spec.Card.say : "In the shop.", Tag = "Yours", Icon = "airplane-departure", Tint = Hud.Gold, Enabled = up, Pick = () => go(pid, p.Paint) }); }
            if (lent != null && PrizeOf(lent) == null) l.Add(new RadialDial.Item { Label = AirSpec.Of(lent).Name, Sub = promise, Tag = "Borrowed", Icon = "airplane-departure", Pick = () => go(lent, ShowPaint(lent)) }); Hud.OpenDial(title, l, new RadialDial.Options { Icon = "pilot", Text = text, Confirm = true });
        }
        void RaceDial() => WhichPlane("Which one?", "Down low, turn left, don't cut the pylons. " + (PrizeOf("p51") == null ? "Win it and the Mustang stays with you." : PrizeOf("geebee") == null ? "First prize today is a Gee Bee. There are two left in the world." : "First prize is $" + RacePurse(0).ToString("N0") + "."), new[] { "p51", "geebee" }, "p51", "Peg's own. Win, and you keep her.", (id, paint) => RaceStart(id, paint, 0, -1));
        void StuntDial() => WhichPlane("Which one?", "Eighty seconds. Low, close, and never the same thing twice. " + (PrizeOf("pitts") == null ? "Best routine of the day takes the Pitts home." : PrizeOf("extra") == null ? "Best routine of the day takes an Extra home." : "Best routine of the day wins $" + RacePurse(0).ToString("N0") + "."), new[] { "pitts", "extra", "p51", "geebee" }, "pitts", "It'll do whatever you ask it, the moment you ask.", StuntStart);
        int RacePurse(int place) => new[] { 40000, 15000, 6000, 1000 }[Mathf.Clamp(place, 0, 3)] * (1 + (AirDay.on ? AirDay.size : 1));

        void GrudgeCall()
        {
            int w = UnityEngine.Random.Range(0, 3); string id = PrizeOf("geebee") != null && Luck() < 0.5f ? "geebee" : "p51"; if (PrizeOf(id) == null || PrizeOf(id).shopDay > Save.day) return; int bet = new[] { 50000, 100000, 250000 }[Mathf.Min(2, AirDay.raceWins / 2)]; if (Funds < bet) return; string who = Airline.Bosses[w].name, text = w switch { 0 => Pick("I bought a faster engine. I'd like you to look at the back of it. ", "No crowd. No Peg. Three laps. "), 1 => Pick("I have timed your laps. They are adequate. Mine are not adequate, they are better. ", "I have an hour free. You will need less. "), _ => Pick("Heyyy so I maybe told some people I could beat you. ", "I put a bigger shirt AND a bigger engine on. ") } + "$" + bet.ToString("N0") + " says so.";
            float until = Time.unscaledTime + 300; Notify("grudge" + Save.day + w, who, text, "Race", () => { if (Time.unscaledTime > until || InPlane || fieldFlying) { Toast("They got tired of waiting."); return; } Hud.OpenDial(who, new List<RadialDial.Item> { new RadialDial.Item { Label = "You're on", Sub = "Three laps, just the two of you.", Tag = "$" + bet.ToString("N0"), Icon = "racing-car", Pick = () => RaceStart(id, PrizeOf(id).Paint, bet, w) }, new RadialDial.Item { Label = "Some other day", Sub = "They'll tell everybody you said that.", Icon = "cross-mark", Pick = () => { } } }, new RadialDial.Options { Icon = "crossed-flags", Text = text, Confirm = true }); }, 9, () => Time.unscaledTime < until);
        }

        /// Somebody can't fly. You could.
        void ShowDare()
        {
            AirDay.dared = true; bool dance = Luck() < 0.5f; Notify("showdare" + Save.day, "Peg Dolan", dance ? Pick("The man in the Pitts had the shrimp. He's not flying. Eighty seconds. Please.", "I've got a hole in the program and a Pitts with the engine warm.") : Pick("Number four's got a flat tire and there's an empty place on the grid. It's got your name on it, I wrote it there.", "They're lining up. There's one plane with nobody in it."), "I'll do it", () => { if (!ShowOn || InPlane || fieldFlying) return; if (dance) StuntDial(); else RaceDial(); }, 9, () => ShowOn);
        }

        // ---------- The race ----------

        class ShowRace { public readonly List<PylonPilot> All = new List<PylonPilot>(); public PylonPilot Me; public readonly List<Transform> Planes = new List<Transform>(); public readonly List<Transform> Marks = new List<Transform>(); public float Clock = -4.2f, LapFrom, Flash, High, Best = 999; public int Lap, Bet, Foe = -1, Count = 4; public bool Over; public string Plane; }
        ShowRace airRace; RectTransform airRaceUi; Text racePlace, raceLapText, raceTime, raceNote; float noteUntil;

        void RaceStart(string id, Jet.Livery paint, int bet, int foe)
        {
            if (InPlane || fieldFlying) return; You.ResetAll(); Through(() =>
            {
                if (showRoot == null) ShowUp(); var o = new Odd { Key = "race", Land = Strips()[0], Pay = () => 0 }; odd = o; Airframe.Flown = false; PylonLine.At(130, out var at, out _); if (!Lend(AirSpec.Of(id), paint, new Vector3(at.x, 0, at.z), 90)) { OddClear(); return; }
                flyJob = new FlyJob { Kind = 10, Land = o.Land }; flyFuel = 1; stuntTint = Color.white; Fling(at + Vector3.up * 46, 90, 1.9f, 0.9f); FlyView1(false); var r = airRace = new ShowRace { Bet = bet, Foe = foe, Plane = id }; float harder = Mathf.Min(3.5f, AirDay.raceWins * 0.55f);
                r.Me = new PylonPilot { Name = "You", Me = true, Run = 130 }; r.All.Add(r.Me); void Add(string name, string plane, int look, float pace, float nerve, float lane, float high) { var c = ShowPaint(plane, look); r.All.Add(new PylonPilot { Name = name, Plane = plane, Hex = c.Tail, Pace = pace + harder, Nerve = nerve, Lane = lane, High = high, Seed = look * 1.7f + lane, Run = 130 + 14, V = 80 }); }
                if (foe >= 0) Add(Airline.Bosses[foe].name, foe == 2 ? "geebee" : "p51", foe == 2 ? 1 : foe + 1, 79.5f, 0.7f, 16, 40); else { Add("Rex Sterling", "p51", 1, 81.5f, 0.8f, 17, 38); Add("Astrid Holm", "p51", 2, 79.5f, 0.4f, -15, 54); Add("Buddy Tuttle", "geebee", 1, 76.5f, 1, 32, 60); Add("June Kettle", "p51", 3, 73.5f, 0.2f, -30, 44); }
                Airframe.Flown = true; for (int i = 1; i < r.All.Count; i++) { var p = r.All[i]; p.Run -= (i - 1) * 9; var t = Airframe.Parked(transform, p.Name, at, 90, AirSpec.Of(p.Plane), ShowPaint(p.Plane, p.Name == "June Kettle" ? 3 : p.Name == "Astrid Holm" ? 2 : 1)); r.Planes.Add(t); o.Things.Add(t.gameObject); SmokeOn(t, new Vector3(0, 0.6f, -4), Color.white, 260); } Airframe.Flown = false;
                foreach (var p in PylonLine.Pylons) o.Walls.Add((new Rect(p.x - 1.5f, p.y - 1.5f, 3, 3), 21.5f)); RaceMarks(o, r); RaceHud(true); o.Tick = PylonTick; RacePlace(r, 0); Hud.Say(Pick("\"Gentlemen, you have a race.\"", "\"Line it up. Line it up. Line it UP, Buddy.\"", "\"Turn left. Don't stop.\""), Hud.Gold, 3);
            }, () => flyAir == null || flyAir.Ready);
        }

        /// Arrows in the air along the way round, always a little ahead of you.
        void RaceMarks(Odd o, ShowRace r)
        {
            var glow = Shapes.Glow(Shapes.Hex("#FFC53D")); for (int i = 0; i < 9; i++) { var k = new Kit(); foreach (int e in new[] { -1, 1 }) { var a = V3(0, 0, 1.6f); var b = V3(e * 3.4f, 0, -1.4f); var c = V3(e * 3.4f, 0, -2.9f); var d = V3(0, 0, 0.1f); if (e < 0) (b, d) = (d, b); k.Quad(glow, a, b, c, d, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(glow, d, c, b, a, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); } var t = k.Build(transform, "This way", false, true).transform; r.Marks.Add(t); o.Things.Add(t.gameObject); }
        }

        void RacePlace(ShowRace r, float dt)
        {
            for (int i = 1; i < r.All.Count; i++) { var p = r.All[i]; var at = p.Spot(Mathf.Max(0, r.Clock), out var dir); var t = r.Planes[i - 1]; if (t != null) t.SetPositionAndRotation(at, Quaternion.LookRotation(dir) * Quaternion.Euler(-2, 0, -p.Bank)); }
            int first = Mathf.CeilToInt((r.Me.Run + 60) / 75); for (int i = 0; i < r.Marks.Count; i++) { int n = first + (i - first % r.Marks.Count + r.Marks.Count * 2) % r.Marks.Count; PylonLine.At(n * 75, out var at, out var dir); bool turn = PylonLine.Turning(n * 75); r.Marks[i].SetPositionAndRotation(at + Vector3.up * 34, Quaternion.LookRotation(dir) * Quaternion.Euler(0, 0, turn ? 62 : 0)); }
        }

        void PylonTick(float dt)
        {
            var r = airRace; var f = flyer; if (r == null || f == null) return; float was = r.Clock; r.Clock += dt;
            if (r.Clock < 0)
            {
                // Lined up behind the pace plane, everybody holding the same speed, until the word.
                r.Me.Run = 130 + (r.Clock + 4.2f) * 80; PylonLine.At(r.Me.Run, out var at, out _); f.Pos = at + Vector3.up * 46; f.V = 80; f.Yaw = 90; f.Pitch = 1; f.Gamma = 0; f.Bank = 0; f.OnGround = false; f.Climb = 0; for (int i = 1; i < r.All.Count; i++) { r.All[i].Run += 80 * dt; r.All[i].V = 80; } int n = Mathf.CeilToInt(-r.Clock); if (n < r.Count && n <= 3) { r.Count = n; RaceSay(n.ToString(), 0.9f); Sfx("ui_click_002", 0.8f); Haptics.Hit(0.3f); } RacePlace(r, dt); RaceShow(r); return;
            }
            if (was < 0) { RaceSay("Go!", 1.2f); Haptics.Hit(0.8f); Sfx("ui_confirmation_002", 0.9f); f.Lever = f.Power = 1; }
            if (!r.Over) { r.Me.Time = r.Clock; if (r.Me.Track(f.Pos)) { RaceSay("Cut it! +2 seconds", 1.6f); Haptics.Hit(0.7f); Sfx("ui_error_004", 0.6f); } }
            for (int i = 1; i < r.All.Count; i++) { var p = r.All[i]; p.Fly(dt, r.Clock, r.Over ? 0 : p.Run - r.Me.Run); if (!p.Done && p.Run >= PylonLine.End) { p.Done = true; p.Time = r.Clock; } } RacePlace(r, dt);
            if (r.Over) return; int lap = Mathf.FloorToInt((r.Me.Run - PylonLine.Line) / PylonLine.Lap) + 1; if (lap > r.Lap && lap >= 1) { if (lap > 1) { float t = r.Clock - r.LapFrom; r.Best = Mathf.Min(r.Best, t); if (t < AirDay.lap) AirDay.lap = t; if (lap <= PylonLine.Laps) RaceSay(t.ToString("0.0") + " seconds", 1.6f); } r.Lap = lap; r.LapFrom = r.Clock; ShowCheer(0.5f); if (lap == PylonLine.Laps) { RaceSay("Last lap!", 1.6f); } }
            // Too high is slow, and it isn't racing.
            if (f.Pos.y > PylonLine.High) { r.High += dt; if (r.High > 2.5f) { r.High = 0; r.Me.Late += 1; RaceSay("Get down here! +1 second", 1.4f); } else if (noteUntil < Time.time) RaceSay("Too high", 0.5f); } else r.High = 0; if (Mathf.Abs(r.Me.Out) > 330 && noteUntil < Time.time) RaceSay("Follow the arrows", 0.7f);
            if (f.OnGround && f.V < 40 || r.Clock > 260) { r.Over = true; RaceSay("Out of the race", 2); Then(2, () => { if (airRace == r && InPlane) RaceEnd(r, true); }); return; }
            RaceShow(r); if (r.Me.Run >= PylonLine.End) { r.Over = true; r.Me.Done = true; r.Me.Time = r.Clock; int place = PlaceOf(r); ShowCheer(1); RaceShow(r); RaceSay(place == 1 ? "You won!" : Ordinal(place), 3); if (place == 1) { Haptics.Hit(1); PaperRain(new Vector3(1690, 30, 2060), 60, 260).gameObject.AddComponent<GoneSoon>().After(12); } Then(2.6f, () => { if (airRace == r && InPlane) RaceEnd(r, false); }); }
        }

        /// By time with penalties once you're in; before that by how far everybody is.
        static int PlaceOf(ShowRace r) { int n = 1; foreach (var p in r.All) { if (p.Me) continue; if (r.Me.Done) { float t = p.Done ? p.Total : r.Clock + (PylonLine.End - p.Run) / p.Pace; if (t < r.Me.Total) n++; } else if (p.Run > r.Me.Run) n++; } return n; }

        void RaceEnd(ShowRace r, bool dropped)
        {
            int place = dropped ? r.All.Count : PlaceOf(r); var order = new List<PylonPilot>(r.All); if (!dropped) order.Sort((a, b) => (a.Me ? a.Total : a.Done ? a.Total : r.Clock + (PylonLine.End - a.Run) / a.Pace).CompareTo(b.Me ? b.Total : b.Done ? b.Total : r.Clock + (PylonLine.End - b.Run) / b.Pace)); bool show = ShowOn;
            ShowLand(() =>
            {
                AirDay.raced |= show; if (show) AirDay.good = Mathf.Max(AirDay.good, place == 1 ? 1 : place == 2 ? 0.5f : 0.2f); GainXp(Skill.Driving, 80); if (r.Bet > 0) { if (place == 1) { Earn(r.Bet, Airline.Bosses[r.Foe].name); AirDay.raceWins++; Hud.Say(r.Foe switch { 0 => "\"The engine wasn't run in.\" They pay you anyway.", 1 => "\"Hm.\" The money's there before you've got your helmet off.", _ => "\"Okay. OKAY. That was so good. How do you turn like that?\"" }, Hud.Mint, 5); } else { Spend(r.Bet, Airline.Bosses[r.Foe].name); Hud.Say(r.Foe switch { 0 => "\"I'll have it framed.\"", 1 => "\"As calculated.\"", _ => "\"I WON? I won! Somebody take a picture!\"" }, Hud.Coral, 5); } if (!Shooting) Save.Write(); return; }
                ShowOnPodium(order, place); int pay = dropped ? 0 : RacePurse(place - 1); if (pay > 0) Earn(pay, "Pylon race, " + Ordinal(place)); if (place == 1 && !dropped) { AirDay.raceWins++; if (AirOn) Air.A.fame = Mathf.Min(10, Air.A.fame + 0.2f); if (PrizeOf("p51") == null) WinPlane("p51"); else if (PrizeOf("geebee") == null) WinPlane("geebee"); }
                Hud.Say(dropped ? "\"You're in one piece and so is she. We'll call that a result.\"" : place == 1 ? Pick("\"Ladies and gentlemen, and Rex...\" The rest is lost in the noise.", "\"First! First by a mile! Somebody get that pilot a lemonade!\"") : place <= 3 ? "\"On the podium! Stand up straight, there's a photographer.\"" : "\"Fourth is the fastest you can go without getting a cup.\"", place == 1 ? Hud.Gold : Color.white, 5); if (!Shooting) Save.Write();
            }, r.Bet > 0 && !show);
        }

        /// Out of the air, out of the plane, and standing in front of the podium (or beside your runway when there's no show on).
        void ShowLand(Action then, bool plain = false)
        {
            Through(() =>
            {
                if (!InPlane) return; if (Stunting) flyer.Loosen(false); flyJob = null; OddClear(); LeavePlane(); TwinGone(); if (showRoot == null && !plain) ShowUp(); if (plain) ShowStandAt(new Vector3(1650, 0, 1880), 90); else ShowStandAt(PocketPet.Town.ShowPodium + new Vector3(-5.2f, 0, 0), 90); then();
            }, () => true);
        }

        void ShowOnPodium(List<PylonPilot> order, int mine)
        {
            foreach (var t in showPodium) if (t != null) Destroy(t.gameObject); showPodium.Clear(); if (showRoot == null || showBuilt < 0) return; float[] z = { 0, -1.7f, 1.7f }, h = { 0.9f, 0.6f, 0.4f };
            for (int i = 0; i < 3 && i < order.Count; i++) { var at = PocketPet.Town.ShowPodium + new Vector3(0, h[i], z[i]); var p = order[i]; if (p.Me) { var a = Avatar.Spawn(showRoot, Save.body, Save.skin, Save.hair, Save.top, Save.bottom, "You", Save.under, Save.socks, Save.shoes); a.transform.SetPositionAndRotation(at, Quaternion.Euler(0, 270, 0)); a.Play(i == 0 ? "cheer" : "idle", false, true); showPodium.Add(a.transform); continue; } int b = p.Name == "Rex Sterling" ? 0 : p.Name == "Astrid Holm" ? 1 : 2; var boss = Airline.Bosses[b]; bool june = p.Name == "June Kettle"; var who = Avatar.Spawn(showRoot, june ? "Casual_Female" : boss.model, june ? 3 : boss.look, june ? 3 : boss.hair, june ? 4 : 1, june ? 2 : 0, p.Name); who.transform.SetPositionAndRotation(at, Quaternion.Euler(0, 270, 0)); who.Play("idle", false, true); showPodium.Add(who.transform); }
        }

        // ---------- What you see while racing ----------

        void RaceHud(bool on)
        {
            if (airRaceUi != null) { Destroy(airRaceUi.gameObject); airRaceUi = null; } if (!on || flyUi == null) return; var top = new Vector2(0.5f, 1); var mid = new Vector2(0.5f, 0.5f); airRaceUi = Ui.Rect("Air race", flyUi); Ui.Stretch(airRaceUi); airRaceUi.SetAsFirstSibling();
            var pill = Ui.Panel("Place", airRaceUi, Hud.Glass, true); pill.raycastTarget = false; Ui.Shadow(pill, 0.25f, 5); Ui.Place(pill.rectTransform, top, new Vector2(0, 1), new Vector2(76, -30), new Vector2(420, 92)); racePlace = Ui.Label("Place", pill.transform, "", 54, Hud.Gold, true); Ui.Place(racePlace.rectTransform, new Vector2(0, 0.5f), mid, new Vector2(82, 0), new Vector2(150, 70)); raceLapText = Ui.Label("Lap", pill.transform, "", 28, Color.white, true); Ui.Place(raceLapText.rectTransform, new Vector2(0, 0.5f), mid, new Vector2(212, 0), new Vector2(110, 40)); raceTime = Ui.Label("Time", pill.transform, "", 34, Color.white, true); Ui.Place(raceTime.rectTransform, new Vector2(0, 0.5f), mid, new Vector2(334, 0), new Vector2(150, 50));
            raceNote = Ui.Label("Note", airRaceUi, "", 76, Color.white, true); Ui.Place(raceNote.rectTransform, mid, mid, new Vector2(0, 190), new Vector2(1100, 100)); var edge = raceNote.gameObject.AddComponent<Outline>(); edge.effectColor = new Color(0, 0, 0, 0.6f); edge.effectDistance = new Vector2(3, -3);
        }
        void RaceSay(string s, float secs) { if (raceNote == null) return; raceNote.text = s; noteUntil = Time.time + secs; }
        void RaceShow(ShowRace r) { if (racePlace == null) return; racePlace.text = Ordinal(PlaceOf(r)); raceLapText.text = r.Lap == 0 ? "To the line" : Mathf.Min(r.Lap, PylonLine.Laps) + " of " + PylonLine.Laps; float t = Mathf.Max(0, r.Me.Total); raceTime.text = (int)(t / 60) + ":" + (t % 60).ToString("00.0"); raceTime.color = r.Me.Late > 0 ? Hud.Coral : Color.white; }
        void NoteTick() { if (raceNote == null) return; float left = noteUntil - Time.time; var c = raceNote.color; c.a = Mathf.Clamp01(left * 4); raceNote.color = c; raceNote.transform.localScale = Vector3.one * (1 + 0.12f * Mathf.Clamp01(left - 0.8f)); }

        /// Whatever ended it: nothing of it stays behind.
        void ShowFlightGone() { airRace = null; routine = null; loose = null; RaceHud(false); }

        // ---------- The routine ----------

        class Routine { public StuntJudge Judge = new StuntJudge(); public float Left = 80; public string Plane; public bool Over; }
        Routine routine; StuntJudge loose;

        void StuntStart(string id, Jet.Livery paint)
        {
            if (InPlane || fieldFlying) return; You.ResetAll(); Through(() =>
            {
                if (showRoot == null) ShowUp(); var o = new Odd { Key = "stunt", Land = Strips()[0], Pay = () => 0 }; odd = o; if (!Lend(AirSpec.Of(id), paint, new Vector3(Town.FieldRunX, 0, 1300), 0)) { OddClear(); return; } flyJob = new FlyJob { Kind = 10, Land = o.Land }; flyFuel = 1; stuntTint = Shapes.Hex(Pick("#FFFFFF", "#FF7A6B", "#7FB8FF", "#FFE08A")); Fling(new Vector3(Town.FieldRunX + 10, 130, 1350), 0, 2.2f, 1); SetStunt(true); FlyView1(false); routine = new Routine { Plane = id }; routine.Judge.Seen = t => TrickSeen(t, true); RaceHud(true); o.Tick = RoutineTick; Hud.Say(Pick("\"Over your heads now, and hold on to your hats...\"", "\"All right. Everybody look up.\""), Hud.Gold, 3.5f);
            }, () => flyAir == null || flyAir.Ready);
        }

        void TrickSeen(StuntJudge.Trick t, bool points) { RaceSay(points ? t.Name + "  +" + t.Points : t.Name, 1.6f); if (points) { Haptics.Hit(0.35f); if (t.Points > 90) ShowCheer(0.35f + t.Points * 0.002f); } }

        void RoutineTick(float dt)
        {
            var r = routine; var f = flyer; if (r == null || f == null) return; NowJudge(r.Judge, dt); r.Left -= dt; if (racePlace != null) { racePlace.text = Mathf.RoundToInt(r.Judge.Score).ToString(); raceLapText.text = r.Judge.Kinds + (r.Judge.Kinds == 1 ? " trick" : " tricks"); raceTime.text = Mathf.Max(0, r.Left).ToString("0"); raceTime.color = r.Left < 10 ? Hud.Coral : Color.white; }
            if (r.Over) return; if (r.Left <= 0 || f.OnGround && f.V < 25) { r.Over = true; RaceSay("That's time!", 2.2f); ShowCheer(1); Then(2.2f, () => { if (routine == r && InPlane) RoutineEnd(r); }); }
        }
        void NowJudge(StuntJudge j, float dt) => j.Watch(flyer, flyGround, dt);

        void RoutineEnd(Routine r)
        {
            var j = r.Judge; float mark = j.Mark, tough = Mathf.Min(1.2f, AirDay.stuntWins * 0.25f), a = UnityEngine.Random.Range(6.2f, 7.3f) + tough, b = UnityEngine.Random.Range(5.0f, 6.4f) + tough; int place = mark >= a ? 1 : mark >= b ? 2 : 3; bool show = ShowOn;
            ShowLand(() =>
            {
                if (show) { AirDay.danced = true; AirDay.good = Mathf.Max(AirDay.good, mark / 10); } bool record = Mathf.RoundToInt(mark * 10) > AirDay.best; if (record) AirDay.best = Mathf.RoundToInt(mark * 10); GainXp(Skill.Driving, 60 + 8 * mark); int pay = RacePurse(place - 1); Earn(pay, "Flying display, " + Ordinal(place)); if (place == 1) { AirDay.stuntWins++; if (AirOn) Air.A.fame = Mathf.Min(10, Air.A.fame + 0.2f); }
                Judges(j, place, pay, () => { if (place == 1) { if (PrizeOf("pitts") == null) WinPlane("pitts"); else if (PrizeOf("extra") == null) WinPlane("extra"); } }); if (!Shooting) Save.Write();
            });
        }

        /// Three people holding up numbers.
        void Judges(StuntJudge j, int place, int pay, Action then)
        {
            var (a, b, c) = j.Marks(); Hud.OpenModal(place == 1 ? "Best of the day" : Ordinal(place) + " today", new Vector2(1240, 640), out var body); var top = new Vector2(0.5f, 1); var mid = new Vector2(0.5f, 0.5f);
            string[] who = { "Col. Abbott", "Miss Vela", "Old Tom Reddy" }, say = { a >= 8.5f ? "Low enough to read the plate." : a >= 6 ? "I'd have gone lower." : "I needed binoculars.", b >= 8.5f ? "I didn't know what came next. Not once." : b >= 6 ? "Some of it I'd seen." : "You did that one already.", c >= 8.5f ? "It all ran together like water." : c >= 6 ? "A pause here and there." : "Stop, start, stop, start." }; float[] mark = { a, b, c }; string[] model = { "Suit_Male", "Suit_Female", "Casual_Male" };
            for (int i = 0; i < 3; i++)
            {
                var tile = Ui.Panel(who[i], body, Hud.Ink, false, 30); Ui.Place(tile.rectTransform, top, top, new Vector2((i - 1) * 390, -6), new Vector2(368, 400)); var card = Ui.Panel("Card", tile.transform, Color.white, false, 14); Ui.Place(card.rectTransform, mid, mid, new Vector2(0, 46), new Vector2(230, 190)); card.rectTransform.localRotation = Quaternion.Euler(0, 0, (i - 1) * -4); var n = Ui.Label("Mark", card.transform, mark[i].ToString("0.0"), 104, mark[i] >= 8.5f ? Shapes.Hex("#1F8A5B") : mark[i] >= 6 ? Hud.Ink : Shapes.Hex("#B3261E"), true); Ui.Place(n.rectTransform, mid, mid, Vector2.zero, new Vector2(230, 130));
                var name = Ui.Label("Name", tile.transform, who[i], 30, Color.white, true); Ui.Place(name.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 76), new Vector2(340, 40)); var note = Ui.Label("Note", tile.transform, say[i], 23, Hud.Muted, false); Ui.Place(note.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(330, 60));
            }
            var all = Ui.Label("Average", body, j.Mark.ToString("0.0") + "   +$" + pay.ToString("N0"), 46, Hud.Ink, true, TextAnchor.MiddleLeft); Ui.Place(all.rectTransform, Vector2.zero, Vector2.zero, new Vector2(6, 6), new Vector2(700, 70)); bool said = false; void Go() { if (said) return; said = true; then(); } var ok = Hud.Pill(body, place == 1 ? "Take a bow" : "Thank you", Hud.Mint, Hud.Ink, 28, () => { Hud.CloseModal(); Go(); }); Ui.Place((RectTransform)ok.transform, new Vector2(1, 0), new Vector2(1, 0), Vector2.zero, new Vector2(260, 78)); if (place == 1) Then(20, Go);
        }

        /// Outside a show the names of things still come up when you do them.
        void LooseTick(float dt)
        {
            NoteTick(); if (routine != null || airRace != null) return; if (!Stunting) { if (loose != null && !InPlane) { loose = null; RaceHud(false); } return; }
            if (loose == null) { loose = new StuntJudge(); loose.Seen = t => TrickSeen(t, false); RaceHud(true); racePlace.transform.parent.gameObject.SetActive(false); } NowJudge(loose, dt);
        }

        void ShowCheer(float loud) { var c = Resources.Load<AudioClip>("PocketPet/Holiday/cheer"); if (c != null && showBuilt >= 0) PlayClip(c, Mathf.Clamp01(loud)); }
    }

    /// Cleans itself up.
    public class GoneSoon : MonoBehaviour { public void After(float s) => Destroy(gameObject, s); }
}
