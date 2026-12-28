using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Doing time in Red Mesa. A bell runs the day: breakfast, work and yard, lunch, dinner, lock-up. Laundry shifts take
    /// hours off. Fighting where a guard can see puts hours on. There are people worth knowing: a man who can get things,
    /// a man who knows about a vent, and a man who runs the yard until somebody stops him. And there are ways out that
    /// don't involve waiting: a hole somebody started behind the dryers, and a truck that comes for the sheets.
    public partial class Life
    {
        enum Hour { Night, Breakfast, Work, Lunch, Yard, Dinner, Free }
        static Hour HourOf(float m) => m < 7 * 60 ? Hour.Night : m < 8 * 60 ? Hour.Breakfast : m < 12 * 60 ? Hour.Work : m < 13 * 60 ? Hour.Lunch : m < 18 * 60 ? Hour.Yard : m < 19 * 60 ? Hour.Dinner : m < 21 * 60 ? Hour.Free : Hour.Night;
        static bool Meal(Hour h) => h == Hour.Breakfast || h == Hour.Lunch || h == Hour.Dinner;
        static bool TruckIn(float m) => m >= 10 * 60 && m < 11 * 60 || m >= 16 * 60 && m < 17 * 60;
        const int LoadsPerShift = 3; const long ShiftOff = 240, FightCost = 720, CaughtCost = 1440;

        /// Somebody doing time, or somebody watching them do it.
        class Con
        {
            public enum Do { Stand, Sit, Lie, Walk, Laps, Lift, Box, Shoot, Talk }
            public Avatar Look; public string Name, Role; public int Cell, Stool = -1, Leg; public bool Guard; public Vector3 Goal; public float Yaw, NextAt, Speed = 1.3f, PathAt, SayAt, Stuck; public Do What, Doing; public List<Vector2Int> Path; public int Step; public Vector3[] Round; public bool There, Running; public Hour H; public int Early;
        }
        readonly List<Con> cons = new List<Con>(); Hour hourWas; bool truckWas, dukeTried, ventOpen, freeTold; float ventAt, digAt, breakAt = -1, exposed, countAt; Avatar breaker; Armful sheets; Con nearCon; string prisonNear;
        RectTransform prisonUi, sentenceCard; Image prisonImg, sentenceImg, hourImg; Image sentenceRing, digRing; Text sentenceText; string prisonPic = "", hourPic = "";

        static readonly (string name, string role, string body, int skin, int hair, int cell)[] Inmates =
        {
            ("Duke", "boss", "Casual_Bald", 3, 0, 0), ("Benny", "trader", "Casual2_Male", 1, 3, 1), ("Old Walt", "walt", "Casual3_Male", 0, 5, 2), ("Tiny", "duke", "Casual_Bald", 2, 0, 4), ("Marcus", "", "Casual3_Male", 4, 1, 5), ("Fitz", "", "Casual2_Male", 0, 4, 6), ("Ramos", "", "Casual3_Male", 2, 2, 7), ("Shades", "", "Casual2_Male", 3, 1, 7), ("Pike", "", "Casual_Bald", 1, 0, 6),
        };
        static readonly string[] ConLines = { "What are you in for? Actually, don't tell me.", "Don't eat the fish on Fridays. Or any day.", "Keep your head down and your shoes tied.", "Seven more months. Then I'm opening a bakery.", "That guard, Hollis? Sleeps standing up.", "You play chess? Nobody here plays chess.", "My lawyer said two days. That was in March.", "Laundry's the best job. Warm, and nobody bothers you." };
        static readonly string[] BeatenLines = { "All right. All right! You've got the bench.", "Okay. We're good. You and me, we're good." };
        static readonly string[] CaughtLines = { "Hey! Step away from the wall!", "What have you got there? Hands!", "Nice try. Real nice try." };

        void SetUpPrisonHud()
        {
            prisonUi = Ui.Rect("Prison", Hud.Safe); Ui.Stretch(prisonUi); Hud.RoundButton(prisonUi, "person", HudOn, Color.white, 128, PrisonPress, out prisonImg); AtCorner(prisonImg, 180, 300, 64); Hud.AddCaption(prisonImg.transform, "Talk"); digRing = RingPart("Dug", prisonImg.transform, Shapes.Hex("#FFC857"), 140, 0.06f); digRing.fillAmount = 0;
            sentenceCard = Ui.Rect("Time left", Hud.Root); Ui.Place(sentenceCard, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -24), new Vector2(220, 92)); sentenceImg = RoundPart("Days", sentenceCard, HudDark, 84, new Vector2(-48, 0)); sentenceRing = RingPart("Going", sentenceImg.transform, Shapes.Hex("#FFC857"), 92, 0.07f); sentenceText = Ui.Label("N", sentenceImg.transform, "", 34, Color.white, true); Ui.Stretch(sentenceText.rectTransform);
            var h = RoundPart("Hour", sentenceCard, HudDark, 84, new Vector2(48, 0)); hourImg = RoundPart("Icon", h.transform, Color.white, 50, Vector2.zero); sentenceCard.gameObject.SetActive(false); prisonUi.gameObject.SetActive(false);
        }

        // ---------- In and out ----------

        void InOrange(bool orange) { Save.inOrange = orange; if (orange) { You.Look.Rebuild(Save.body, Save.skin, Save.hair, 110, 110, 105, 1, 0); You.Hands?.Restart(); } else You.Restyle(Save); }

        /// Through the gate. fresh: the first time, off the bus; otherwise the game was closed while you were in here.
        void GoInside(bool fresh)
        {
            InOrange(true); selfFuse = -1; selfHole = false; ArmyKit.Clear(You.Look); hourWas = HourOf(Save.minute); truckWas = TruckIn(Save.minute); dukeTried = freeTold = ventOpen = false; breakAt = -1; exposed = 0; if (fresh) { Save.washLoads = 0; Save.holdTill = 0; }
            PenActs(); FillPrison(); bool night = hourWas == Hour.Night; var cell = pen.P0(Workplace.MyCell * 3 + 1.5f, 0, 39.4f); pen.Tunnel(Save.tunnel); Doors(true);
            if (fresh && !night) { StepInto(pen, pen.P0(47.4f, 0, 25.5f), 270); NpcLine(cons[Inmates.Length].Look, "Straight ahead. A4. Eyes front.", 3.5f); Toast("Block A, cell four. Work takes hours off your time"); } else { StepInto(pen, cell, 180); }
        }

        void PenActs()
        {
            var p = pen; if (p.Exit.Acts.Count > 0) return; p.Exit.Add(new Act { Name = "Walk out", Minutes = 0, Blocked = s => AbsMinute < s.jailUntil ? "Not yet" : null, OnDone = l => l.ServedTime() });
            p.HoldBunk.Add(new Act { Name = "Sleep", Minutes = 1440, Main = Need.Energy, Gain = 11, Pose = Pose.Lie, Asleep = true, Blocked = s => HourOf(s.minute) == Hour.Night || s.minute >= 17 * 60 || s.holdTill > (long)s.day * 1440 + (long)s.minute || s[Need.Energy] < 45 ? null : "Not with the lights on and everybody yelling. After dinner" });
            p.Toilet.Add(new Act { Name = "Use the toilet", Minutes = 5, Main = Need.Bladder, Gain = 1200, Pose = Pose.Stand }); p.Toilet.Add(new Act { Name = "Wash up", Minutes = 12, Main = Need.Hygiene, Gain = 240, Move = "Wipe" });
            p.WallPhone.Add(new Act { Name = "Call someone", Minutes = 15, Main = Need.Social, Gain = 180, Move = "Call", Line = "It's me. Yeah. From here." }); p.WallPhone.Add(new Act { Name = "Call the crew", Minutes = 5, Move = "Call", Line = "Tell them to bring the big one.", Blocked = s => CrewBlocked(), OnDone = l => l.CallCrew() });
            p.Counter.Add(new Act { Name = "Get a tray", Minutes = 18, Main = Need.Hunger, Gain = 230, Prop = "plate", Done = "It was beige. All of it", Blocked = s => Meal(HourOf(s.minute)) ? null : "Closed until the next bell" });
            p.YardBench.Add(new Act { Name = "Lift", Minutes = 30, Main = Need.Fun, Gain = 40, Trains = Skill.Fitness, Xp = 95, Move = "Lift" }); p.YardBag.Add(new Act { Name = "Work the bag", Minutes = 25, Main = Need.Fun, Gain = 50, Trains = Skill.Fighting, Xp = 85, Move = "Box" }); p.Hoop.Add(new Act { Name = "Shoot hoops", Minutes = 25, Main = Need.Fun, Gain = 150, Trains = Skill.Fitness, Xp = 45, Move = "Push" });
        }

        /// The gate, at eight in the morning, with your own clothes on.
        void ServedTime()
        {
            int days = Mathf.Max(1, Save.sentence); Save.prisonTerms++; Save.sentence = 0; Cleared(); Save.cellPhone = false; Save.noodles = 0; Save.spoon = false; OutThrough(Town.PrisonGate, Town.PrisonGateYaw); InOrange(false); Save.heat = Mathf.Min(Save.heat, 15); Sfx("gate_slide", 0.7f);
            Toast(days == 1 ? "One day. You're out, and your phone works again" : days + " days. You're out, and your phone works again"); if (Save.prisonPal && Save.First("prison-pal")) Notify("pal", "Duke", "Word's out that you're good people. The pawn shop pays you better from now on.", null, null, 6);
        }

        void OutThrough(Vector3 at, float yaw) { ClearBrawls(); PutSheets(); EmptyPrison(); var w = pen; pen = null; ShopIn = null; StepOutside(at, yaw); if (w != null) TakeDown(ref w); Rig.Bounds = Town.CamBounds; sentenceCard.gameObject.SetActive(false); prisonUi.gameObject.SetActive(false); }

        /// Out the other way.
        IEnumerator Escape(bool truck, bool wall = false)
        {
            cuffed = true; if (!wall) yield return Curtain(1, 0.4f); if (truck) { Sfx("gate_slide", 0.8f); yield return new WaitForSecondsRealtime(1.1f); }
            Save.owedDays = Mathf.Clamp(Mathf.CeilToInt((Save.jailUntil - AbsMinute) / 1440f), 1, 5); Save.jail = ""; Save.prisonTerms++; Save.sentence = 0; System.Array.Clear(Save.raps, 0, Save.raps.Length); Save.raps[(int)Crime.Running] = 2; Save.rapDay = Save.day; Save.cellPhone = false; Save.spoon = false; if (!truck && !wall) Save.tunnel = 0.2f;
            breakHoleIn = null; selfFuse = -1; OutThrough(wall ? BreakWall + Vector3.back * 1.9f : truck ? Town.PrisonRoad : Town.PrisonDitch, wall ? 180 : truck ? 0 : Town.PrisonDitchYaw); if (wall) { cuffed = false; SelfGetaway(); yield break; } yield return Curtain(0, 0.5f); cuffed = false; bool night = HourOf(Save.minute) == Hour.Night || Save.minute > 20 * 60; stickCallAt = -1; CallItIn(truck ? 45 : night ? 32 : 16, truck || night ? 2 : 3, "That's the siren. They've counted heads."); Toast(truck ? "You're out. They count at the next bell. Get out of the orange." : "Fresh air. Run."); Haptics.Hit(0.4f);
        }

        /// The game was closed while you were in a cell: straight back to it.
        IEnumerator BackInside()
        {
            string was = Save.jail; cuffed = true; yield return Curtain(1, 0.01f);
            if (was == "pen") { yield return GetRoom("prison", w => pen = w, 40); GoInside(false); yield return Curtain(0, 0.4f); cuffed = false; yield break; }
            yield return GetRoom("lockup", w => lockup = w, 40); SetUpLockup(); foreach (var g in lockup.Gates) lockup.SetGate(g, g != lockup.Gates[1], true);
            if (was == "booked") { StepInto(lockup, lockup.ChartAt, 270); yield return null; yield return Curtain(0, 0.3f); yield return Mugshot(); yield return Charged(); yield break; }
            StepInto(lockup, lockup.P0(5.5f, 0, 12.2f), 180); yield return Curtain(0, 0.3f); cuffed = false;
        }

        // ---------- Everybody else ----------

        void FillPrison()
        {
            EmptyPrison(); var root = pen.transform;
            foreach (var (name, role, body, skin, hair, cell) in Inmates) { var a = Avatar.Spawn(root, body, skin, hair, 110, 110, name); var c = new Con { Look = a, Name = name, Role = role, Cell = cell }; cons.Add(c); if (name == "Duke" || name == "Tiny") a.transform.localScale = Vector3.one * 1.07f; }
            Vector3 P(float x, float z) => pen.P0(x, 0, z);
            void Guard(string name, string body, int skin, int hair, params Vector3[] round) { var a = Avatar.Spawn(root, body, skin, hair, 102, 102, name); ArmyKit.Hat(a, ArmyKit.Police); cons.Add(new Con { Look = a, Name = name, Guard = true, Round = round, Goal = round[0], Cell = -1, Speed = 1.15f }); }
            Guard("Officer Hollis", "Casual3_Male", 1, 2, P(2.5f, 23.4f)); Guard("Officer Banks", "Casual3_Female", 3, 4, P(28, 25.5f), P(44.5f, 26.5f), P(44.5f, 33.0f), P(47.4f, 38.4f), P(44.5f, 30.0f), P(37.5f, 25.0f), P(30.5f, 29.5f), P(30.5f, 26.5f), P(22.5f, 25.5f), P(16, 30.5f)); Guard("Officer Dunn", "Casual2_Male", 4, 1, P(37.5f, 19.5f), P(18.5f, 19.8f), P(18.0f, 5.0f), P(30.5f, 5.5f), P(48.5f, 8.5f), P(48.0f, 18.5f));
            foreach (var c in cons) { Assign(c, true); c.Look.transform.SetPositionAndRotation(Spot0(c), Quaternion.Euler(0, c.Yaw, 0)); c.Look.Play("idle", false, true); }
        }
        /// They know the day by heart: most are on their way before the bell. Nobody leaves before the doors open.
        Hour TheirHour(Con c) { var h = HourOf(Save.minute); var next = HourOf(Save.minute + c.Early); return h == Hour.Night || h == Hour.Breakfast ? h : next; }
        Vector3 Spot0(Con c) => c.Guard ? c.Round[0] : c.Goal;
        void EmptyPrison() { foreach (var c in cons) if (c.Look != null) Destroy(c.Look.gameObject); cons.Clear(); nearCon = null; }

        int StoolIn(Con c, float x0, float z0, float x1, float z1)
        {
            int n = pen.Stools.Count, from = Random.Range(0, n); for (int k = 0; k < n; k++) { int i = (from + k) % n; var l = pen.Stools[i].at - pen.O; if (l.x < x0 || l.x > x1 || l.z < z0 || l.z > z1 || cons.Exists(o => o != c && o.Stool == i) || Flat(pen.Stools[i].at - You.transform.position).sqrMagnitude < 1) continue; return i; } return -1;
        }

        /// What this one does next, at this hour.
        void Assign(Con c, bool now = false)
        {
            c.Path = null; c.There = false; c.Stool = -1; c.Stuck = 0; float t = Time.time; if (now) { c.Early = 14 + cons.IndexOf(c) * 11 % 27; c.H = TheirHour(c); } var h = c.H; Vector3 P(float x, float z) => pen.P0(x, 0, z);
            if (c.Guard) { c.Leg = (c.Leg + (now ? 0 : 1)) % c.Round.Length; c.Goal = c.Round[c.Leg]; c.What = Con.Do.Stand; c.NextAt = t + Random.Range(3f, 7f); c.Yaw = c.Round.Length == 1 ? 20 : -1; return; }
            void At(float x, float z, float yaw, Con.Do what, float secs) { c.Goal = P(x, z); c.Yaw = yaw; c.What = what; c.NextAt = t + secs; }
            void Seat(float x0, float z0, float x1, float z1, float secs) { int i = StoolIn(c, x0, z0, x1, z1); if (i < 0) { At(Mathf.Lerp(x0, x1, Random.value * 0.6f + 0.2f), Mathf.Lerp(z0, z1, 0.15f), Random.value * 360, Con.Do.Stand, 12); return; } c.Stool = i; c.Goal = pen.Stools[i].at; c.Yaw = pen.Stools[i].yaw; c.What = Con.Do.Sit; c.NextAt = t + secs; }
            int k = cons.IndexOf(c); float r = Random.value;
            switch (h)
            {
                case Hour.Night: { float x = c.Cell * 3; bool second = k == 7 || k == 8; if (second) At(x + 1.6f, 39.6f, 200, Con.Do.Sit, 9999); else At(x + 0.55f, 40.75f, 180, Con.Do.Lie, 9999); if (second) c.What = Con.Do.Stand; return; }
                case Hour.Breakfast: case Hour.Lunch: case Hour.Dinner: Seat(24, 28, 38, 38.2f, 60); return;
                case Hour.Free: if (r < 0.6f) Seat(0, 24, 21, 36, Random.Range(25, 50)); else if (r < 0.8f) At(17.2f + k % 3 * 0.8f, 28.4f, 180, Con.Do.Stand, 25); else At(k % 2 == 0 ? 9.0f : 11.4f, 23.0f, 180, Con.Do.Talk, 22); return;
            }
            // Work and yard: two in the laundry in the morning, the rest outside.
            if (h == Hour.Work && (c.Name == "Fitz" || c.Name == "Old Walt")) { if (r < 0.5f) At(44.2f + Random.value * 1.6f, 34.0f, 0, Con.Do.Box, 16); else At(42.6f + 1.25f * Random.Range(0, 5), 40.3f, 0, Con.Do.Box, 12); return; }
            switch (c.Role)
            {
                case "boss": if (r < 0.7f) At(41.4f, 5.6f, 180, Con.Do.Lift, 26); else At(39.8f, 6.4f, 0, Con.Do.Stand, 14); return;
                case "duke": At(42.9f, 6.2f, 200, Con.Do.Stand, 24); return;
                case "trader": At(27.5f, 19.8f, 180, Con.Do.Stand, 40); return;
                case "walt": Seat(22, 11, 26, 15, 60); return;
            }
            if (r < 0.3f) At(Random.Range(5f, 9f), Random.Range(9f, 16f), 270, Con.Do.Shoot, 14); else if (r < 0.5f) { c.What = Con.Do.Laps; c.Goal = P(48.6f, 10.8f); c.Leg = 0; c.NextAt = t + 45; c.Yaw = -1; } else if (r < 0.64f) At(34, 5.0f, 180, Con.Do.Box, 18); else if (r < 0.8f) Seat(43, 12, 47, 16, 30); else At(Random.Range(19f, 32f), Random.Range(5f, 18f), Random.value * 360, Con.Do.Stand, 14);
        }

        static readonly Vector2[] Lap = { new Vector2(48.6f, 10.8f), new Vector2(32.0f, 10.8f), new Vector2(31.5f, 6.8f), new Vector2(48.6f, 7.4f) };

        void ConTick(Con c, float dt)
        {
            var a = c.Look; if (a == null || a.Limp || Taken.On(a) || Scared.On(a)) { c.Path = null; c.There = false; return; } float now = Time.time; var t = a.transform; a.TryGetComponent<PocketPet.Gesture>(out var hands);
            if (now > c.NextAt && (c.There || c.What == Con.Do.Laps) && c != nearTalk) { if (hands != null) hands.Clear(); Up(c); Assign(c); }
            var to = Flat(c.Goal - t.position); if (c.What == Con.Do.Laps && to.magnitude < 0.6f) { c.Leg = (c.Leg + 1) % Lap.Length; c.Goal = pen.P0(Lap[c.Leg].x, 0, Lap[c.Leg].y); c.Path = null; to = Flat(c.Goal - t.position); }
            if (!c.There)
            {
                if (to.magnitude < 0.12f || c.Stuck > 4 && to.magnitude < 1.4f) { Settle(c, hands); return; }
                if (c.Path == null || now > c.PathAt) { c.PathAt = now + 2.5f; var g = pen.Grid; var p0 = HouseGrid.ToCell(t.position); var p1 = HouseGrid.ToCell(c.Goal); if (!g.Walkable(p0)) p0 = g.NearestWalkable(p0, p1); if (!g.Walkable(p1)) p1 = g.NearestWalkable(p1, p0); c.Path = g.FindPath(p0, p1); c.Step = c.Path != null && c.Path.Count > 1 && Flat(HouseGrid.ToWorld(c.Path[0]) - t.position).magnitude < 0.75f ? 1 : 0; }
                var next = c.Path != null && c.Step < c.Path.Count - 1 ? HouseGrid.ToWorld(c.Path[c.Step]) : c.Path != null && c.Path.Count > 0 ? c.Goal : t.position; next.y = 0; var way = Flat(next - t.position); if (way.magnitude < 0.3f && c.Path != null && c.Step < c.Path.Count - 1) { c.Step++; return; }
                // Round you and round each other.
                Vector3 push = Vector3.zero; void Away(Vector3 p, float r) { var off = Flat(t.position - p); float m = off.magnitude; if (m < r && m > 0.01f) push += off / m * (r - m) + Vector3.Cross(Vector3.up, off / m) * (r - m) * 0.8f; } Away(You.transform.position, 0.9f); foreach (var o in cons) if (o != c && o.Look != null && !o.There) Away(o.Look.transform.position, 0.7f);
                if (way.sqrMagnitude < 0.0004f) { c.Stuck += dt; a.Play("idle", false, true); return; }
                float speed = c.Running ? 3.8f : c.Speed; var move = (way.normalized + push * 1.4f).normalized * speed * dt; var was = t.position; var want = t.position + Vector3.ClampMagnitude(move, way.magnitude); if (pen.Grid.Walkable(HouseGrid.ToCell(want)) || !pen.Grid.Walkable(HouseGrid.ToCell(was))) t.position = want; else t.position += way.normalized * speed * dt * 0.6f;
                if ((t.position - was).magnitude < speed * dt * 0.3f) c.Stuck += dt; else c.Stuck = Mathf.Max(0, c.Stuck - dt); t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(way), dt * 7); a.Play(c.Running ? "run" : "walk", false, true); return;
            }
            if (c.What == Con.Do.Sit || c.What == Con.Do.Lie) return; a.Play("idle", false, true); if (c.Yaw >= 0) t.rotation = Quaternion.Slerp(t.rotation, Quaternion.Euler(0, c.Yaw, 0), dt * 5);
        }

        void Settle(Con c, PocketPet.Gesture hands)
        {
            c.There = true; c.Stuck = 0; c.Running = false; c.NextAt = Mathf.Max(c.NextAt, Time.time + 6); var t = c.Look.transform; if (hands == null) hands = c.Look.gameObject.AddComponent<PocketPet.Gesture>();
            switch (c.What)
            {
                case Con.Do.Sit: t.SetPositionAndRotation(c.Goal + Vector3.up * (0.47f + Sim.SitLift), Quaternion.Euler(0, c.Yaw, 0)); c.Look.Freeze("sitdown"); if (Meal(c.H) || Random.value < 0.3f) hands.Set(Meal(c.H) ? PocketPet.Gesture.Kind.Sip : PocketPet.Gesture.Kind.Rest); break;
                case Con.Do.Lie: t.SetPositionAndRotation(c.Goal + Vector3.up * 0.58f, Quaternion.Euler(0, 180, 0)); c.Look.Play("idle", false, true); c.Look.Body.localRotation = Quaternion.Euler(-90, 0, 0); break;
                case Con.Do.Lift: hands.Set(PocketPet.Gesture.Kind.Lift); break; case Con.Do.Box: hands.Set(c.H == Hour.Work && c.Look.transform.position.z - pen.O.z > 28 ? PocketPet.Gesture.Kind.Wipe : PocketPet.Gesture.Kind.Box); break; case Con.Do.Shoot: hands.Set(PocketPet.Gesture.Kind.Push); break; case Con.Do.Talk: hands.Set(PocketPet.Gesture.Kind.Call); break;
                default: hands.Set(c.Guard || Random.value < 0.4f ? PocketPet.Gesture.Kind.Rest : PocketPet.Gesture.Kind.Arms); break;
            }
        }

        /// Off the stool, or off the bunk, and back on their feet beside it.
        void Up(Con c)
        {
            var t = c.Look.transform; if (c.Look.Body != null) c.Look.Body.localRotation = Quaternion.identity; var p = t.position; p.y = 0; if (c.There && (c.What == Con.Do.Sit || c.What == Con.Do.Lie)) { var cell = HouseGrid.ToCell(p); if (!pen.Grid.Walkable(cell)) p = HouseGrid.ToWorld(pen.Grid.NearestWalkable(cell, cell)); p.y = 0; } t.position = p; c.Look.Play("idle", true, true);
        }

        // ---------- The day ----------

        bool Held => Save.holdTill > AbsMinute; Con nearTalk;
        void Doors(bool now)
        {
            bool open = hourWas != Hour.Night; for (int i = 0; i < 8; i++) { bool o = open && !(i == Workplace.MyCell && Held); if (pen.Gates[i].Open != o) pen.SetGate(pen.Gates[i], o, now); }
            bool yard = Save.minute >= 8 * 60 && Save.minute < 18 * 60; if (pen.YardGate.Open != yard) pen.SetGate(pen.YardGate, yard, now); bool done = AbsMinute >= Save.jailUntil; if (pen.FreeGate.Open != done) pen.SetGate(pen.FreeGate, done, now);
        }
        bool InCell => pen != null && Mathf.Abs(You.transform.position.x - pen.O.x - (Workplace.MyCell * 3 + 1.5f)) < 1.5f && You.transform.position.z - pen.O.z > 38;

        /// The hour changed: everybody on to the next thing, in their own time.
        void PenHours()
        {
            foreach (var c in cons) if (!c.Guard && c.Look != null && !Taken.On(c.Look) && !c.Look.Limp) { var theirs = TheirHour(c); if (theirs == c.H) continue; c.H = theirs; if (c.Look.TryGetComponent<PocketPet.Gesture>(out var g)) g.Clear(); Up(c); Assign(c); c.NextAt += Random.value * 5; }
        }

        void PrisonTick(float dt)
        {
            var me = You.transform.position; float m = Save.minute; pen.GateTick(dt); var h = HourOf(m); bool asleep = You.Current != null && You.Current.Act.Asleep, truck = TruckIn(m);
            if (h != hourWas)
            {
                var was = hourWas; hourWas = h; Sfx("impactBell_heavy_000", 0.8f); Doors(false); if ((was == Hour.Night) != (h == Hour.Night)) Sfx("prison_door", 0.9f); if (was == Hour.Night && asleep) { You.ResetAll(); }
                Toast(h switch { Hour.Breakfast => "Doors. Breakfast.", Hour.Work => "Work detail. Laundry's open, so is the yard.", Hour.Lunch => "Lunch.", Hour.Yard => "Yard time.", Hour.Dinner => "Dinner.", Hour.Free => "Dayroom. Two hours till lock-up.", _ => "Lock-up. Back in your cells." }); countAt = Time.time + 26;
            }
            PenHours();
            Doors(false); if (truck != truckWas) { truckWas = truck; if (truck) { Sfx("gate_slide", 0.5f); Toast("A truck's backing up to the laundry."); } }
            // Time's up.
            if (AbsMinute >= Save.jailUntil && !freeTold) { freeTold = true; if (asleep) You.ResetAll(); Save.holdTill = 0; Doors(false); Sfx("prison_door", 0.9f); var g = NearestGuard(me); if (g != null) NpcLine(g.Look, "A4! You're done. Follow the yellow line and collect your things.", 5); Toast("You're free. Follow the yellow line"); }
            // Lock-up, and you're not where you should be.
            if (h == Hour.Night && !InCell && !cuffed && Time.time > countAt && AbsMinute < Save.jailUntil && !ventOpen) { countAt = Time.time + 9999; StartCoroutine(BackToCell(null, "You deaf? Lock-up means lock-up.", 0)); }
            for (int i = 0; i < cons.Count; i++) ConTick(cons[i], dt); FightWatch(dt); DukeTick(me); VentTick(me, dt); SelfBreakTick(me, dt); if (pen != null) PrisonHud(me, asleep);
            if (floored || dying) return; if (Save.hp <= 1) Save.hp = 20;
        }

        void PrisonHud(Vector3 me, bool asleep)
        {
            bool show = !Hud.Busy && !cuffed; if (sentenceCard.gameObject.activeSelf != show) sentenceCard.gameObject.SetActive(show); sentenceCard.anchoredPosition = new Vector2(0, hpBar.gameObject.activeInHierarchy ? -118 : -24); long left = Save.jailUntil - AbsMinute; int days = Mathf.Max(0, Mathf.CeilToInt(left / 1440f)); string s = left <= 0 ? "0" : left < 1440 ? Mathf.CeilToInt(left / 60f) + "h" : days + "d"; if (sentenceText.text != s) sentenceText.text = s; sentenceRing.fillAmount = Mathf.Clamp01(1 - left / (1440f * Mathf.Max(1, Save.sentence)));
            string pic = Held ? "locked" : hourWas switch { Hour.Night => "crescent-moon", Hour.Work => "shower", Hour.Yard => "person-lifting-weights", Hour.Free => "television", _ => "fork-and-knife-with-plate" }; if (hourWas == Hour.Work) pic = "t-shirt"; if (pic != hourPic) { hourPic = pic; hourImg.sprite = ActIcons.Art(pic); }

            // One button, for whatever is in front of you.
            nearCon = null; prisonNear = null; bool free = show && !asleep && You.Current == null && brawls.Count == 0 && !fistsOn && !floored && !dying && Hud.Walking; if (!free) { Show(prisonUi, false); return; } var way = Quaternion.Euler(0, Rig.Eyes ? Rig.Yaw : You.transform.eulerAngles.y, 0) * Vector3.forward; var l = me - pen.O;
            if (sheets != null) { foreach (var w in pen.Washers) if (Flat(w.Stand - me).sqrMagnitude < 1.7f) prisonNear = "load"; if (prisonNear == null) prisonNear = "drop"; }
            else if (Flat(pen.TunnelAt - me).sqrMagnitude < 2.6f && l.x > 38) prisonNear = !ventOpen ? "vent" : Save.tunnel >= 1 ? "crawl" : "dig";
            else if (Flat(pen.PileAt - me).sqrMagnitude < 2.2f && Save.minute >= 8 * 60 && Save.minute < 18 * 60) prisonNear = "wash";
            else if (TruckIn(Save.minute) && Flat(pen.CartSpot.Stand - me).sqrMagnitude < 2.4f) prisonNear = "cart";
            else { float best = 2.1f * 2.1f; foreach (var c in cons) { if (c.Look == null || c.Look.Limp || Taken.On(c.Look) || c.What == Con.Do.Lie) continue; var to = Flat(c.Look.transform.position - me); if (to.sqrMagnitude < best && Vector3.Dot(way, to.normalized) > 0.55f) { best = to.sqrMagnitude; nearCon = c; prisonNear = "talk"; } } }
            Show(prisonUi, prisonNear != null); if (prisonNear == null) return; var (icon, words) = prisonNear switch { "load" => ("roll", "Load"), "drop" => ("drop", "Put down"), "vent" => ("wrench", "Loose vent"), "dig" => (Save.spoon ? "drill" : "lock", Save.spoon ? "Dig" : "Need a tool"), "crawl" => ("run", "Crawl"), "wash" => ("shirt", "Laundry"), "cart" => ("duffel", "Climb in"), _ => ("person", "Talk") }; SetIcon(prisonImg, ref prisonPic, icon, words); BigSpot(prisonImg); prisonImg.color = prisonNear == "drop" ? HudDark : HudOn; digRing.fillAmount = prisonNear == "dig" || prisonNear == "crawl" ? Save.tunnel : prisonNear == "wash" || prisonNear == "load" ? Save.washLoads % LoadsPerShift / (float)LoadsPerShift : 0;
        }

        void PrisonPress()
        {
            if (Speed == 0) SetSpeed(1); switch (prisonNear)
            {
                case "talk": TalkTo(nearCon); return;
                case "wash": if (Save.washDay == Save.day && Save.washLoads >= LoadsPerShift * 2) { Toast("That's all the sheets for today"); return; } if (Save.washDay != Save.day) { Save.washDay = Save.day; Save.washLoads = 0; } TakeSheets(); return;
                case "drop": PutSheets(); Sfx("impactSoft_medium_000", 0.4f); return;
                case "load": PutSheets(); Sfx("impactPlate_heavy_001", 0.55f); You.Hands?.Press(You.transform.position + You.transform.forward * 0.6f + Vector3.up * 1.1f); if (++Save.washLoads % LoadsPerShift == 0) { Save.jailUntil -= ShiftOff; Save.money += 45; Sfx("jingle_money", 0.45f); Toast("Shift done: four hours off your time, and $45"); } return;
                case "vent": ventOpen = true; pen.Tunnel(Save.tunnel, true); Sfx("metal_hit", 0.5f); if (!Save.tunnelKnown) { Save.tunnelKnown = true; Toast("Somebody's been digging behind here."); } return;
                case "dig": Dig(); return; case "crawl": StartCoroutine(Escape(false)); return; case "cart": StartCoroutine(IntoCart()); return;
            }
        }

        // ---------- Work ----------

        void TakeSheets()
        {
            var g = new GameObject("Bundle of sheets"); var k = new Kit(); var white = PocketPet.Surf.Get("weave", "#E9E7DE") ?? Shapes.Mat(Shapes.Hex("#E9E7DE"), 0.1f); var orange = PocketPet.Surf.Get("weave", "#D0601E") ?? Shapes.Mat(Shapes.Hex("#D0601E"), 0.1f);
            for (int i = 0; i < 9; i++) k.Box(i % 3 == 1 ? orange : white, new Vector3((i % 3 - 1) * 0.13f, 0.06f + i / 3 * 0.085f, (i * 7 % 3 - 1) * 0.05f), new Vector3(0.36f, 0.1f, 0.4f), Quaternion.Euler(i * 11 % 14 - 7, i * 47 % 60 - 30, i * 17 % 20 - 10), Vector2.one, true, true); k.Build(g.transform, "Sheets", true); g.transform.SetParent(pen.transform, true); sheets = g.AddComponent<Armful>(); Sfx("wood_drop", 0.15f); fistsOn = false;
        }
        void PutSheets() { if (sheets != null) Destroy(sheets.gameObject); sheets = null; }

        // ---------- The hole, and the truck ----------

        void Dig()
        {
            if (!Save.spoon) { Toast("You'd need something to dig with. Benny can get things"); return; } if (Time.time < digAt + 0.42f) return; digAt = Time.time; Save.tunnel = Mathf.Min(1, Save.tunnel + 0.022f); pen.Tunnel(Save.tunnel, true); Sfx("impactGeneric_light_00" + (Random.value < 0.5f ? 0 : 2), 0.6f); Haptics.Hit(0.35f); Rig.KickBy(0.35f, Random.Range(-0.4f, 0.4f)); crouched = true; if (Save.tunnel >= 1) { Sfx("wood_break", 0.6f); Toast("There's air on the other side."); }
        }

        /// Can any guard see this spot right now? Only what's in front of them, and not through walls.
        Con Watching(Vector3 at, float far)
        {
            foreach (var c in cons) { if (!c.Guard || c.Look == null) continue; var to = Flat(at - c.Look.transform.position); float d = to.magnitude; if (d > far || d > 2.2f && Vector3.Angle(c.Look.transform.forward, to) > 62) continue; if (PenClear(c.Look.transform.position, at)) return c; } return null;
        }
        bool PenClear(Vector3 a, Vector3 b)
        {
            var g = pen.Grid; float len = Flat(b - a).magnitude; int n = Mathf.CeilToInt(len / 0.2f); var was = HouseGrid.ToCell(a);
            for (int i = 1; i <= n; i++) { var c = HouseGrid.ToCell(Vector3.Lerp(a, b, i / (float)n)); if (c == was) continue; if (c.x != was.x && c.y != was.y) { var q = new Vector2Int(c.x, was.y); if (g.HasWall(was, q) || g.HasWall(q, c)) return false; } else if (g.HasWall(was, c)) return false; was = c; } return true;
        }
        Con NearestGuard(Vector3 at) { Con best = null; float d = float.MaxValue; foreach (var c in cons) if (c.Guard && c.Look != null) { float q = Flat(c.Look.transform.position - at).sqrMagnitude; if (q < d) { d = q; best = c; } } return best; }

        void VentTick(Vector3 me, float dt)
        {
            if (!ventOpen || cuffed) return; if (Flat(pen.TunnelAt - me).sqrMagnitude > 9) { ventOpen = false; exposed = 0; pen.Tunnel(Save.tunnel); Sfx("metal_hit", 0.25f); return; }
            var g = Watching(pen.TunnelAt, 14); exposed = g != null ? exposed + dt : Mathf.Max(0, exposed - dt * 2); if (g == null || exposed < 0.9f) return; exposed = 0; ventOpen = false; Save.spoon = false; Save.tunnel = Mathf.Max(0.3f, Save.tunnel - 0.2f); pen.Tunnel(Save.tunnel); StartCoroutine(BackToCell(g, Pick(CaughtLines), CaughtCost));
        }

        IEnumerator IntoCart()
        {
            var g = Watching(You.transform.position, 14); if (g != null) { StartCoroutine(BackToCell(g, "Where do you think you're going?", FightCost)); yield break; }
            cuffed = true; yield return Curtain(1, 0.25f); You.Place(pen.CartSpot.transform.position, 270); crouched = true; Sfx("impactSoft_medium_001", 0.5f); yield return new WaitForSecondsRealtime(0.7f); Sfx("keys", 0.6f); yield return new WaitForSecondsRealtime(0.9f);
            bool found = cartLuck >= 0 ? cartLuck == 0 : Random.value < (Save.prisonPal ? 0.12f : 0.3f); cuffed = false; if (found) { You.Place(pen.CartSpot.Stand, 270); yield return BackToCell(NearestGuard(You.transform.position), "Morning, sunshine. Out.", CaughtCost); yield break; } yield return Escape(true);
        }
        int cartLuck = -1;      // a test decides; otherwise the guard does

        // ---------- Trouble ----------

        /// A guard sees two people swinging and comes to end it.
        void FightWatch(float dt)
        {
            bool fight = brawls.Exists(b => b.Up && b.Now != Scuffle.Do.Talk); if (!fight) { breakAt = -1; return; } if (breakAt < 0) { var g = Watching(You.transform.position, 24); if (g == null) return; breakAt = Time.time + 8.5f; breaker = g.Look; Sfx("whistle", 0.8f); NpcLine(g.Look, "Hey! Break it up!", 2); g.Goal = You.transform.position; g.Running = true; g.There = false; g.Path = null; g.NextAt = Time.time + 12; }
            var who = cons.Find(c => c.Look == breaker); if (who != null) { who.Goal = You.transform.position - Flat(You.transform.position - who.Look.transform.position).normalized; who.There = false; } if (Time.time > breakAt || breaker != null && Flat(breaker.transform.position - You.transform.position).magnitude < 1.4f && Time.time > breakAt - 3.5f) { breakAt = -1; StartCoroutine(BackToCell(who, "That's it. You're done for the day.", FightCost)); }
        }

        /// Walked back to A4, the door shut behind you, and time added on for it.
        IEnumerator BackToCell(Con by, string line, long cost)
        {
            if (cuffed) yield break; cuffed = true; by ??= NearestGuard(You.transform.position); if (by != null) NpcLine(by.Look, line, 2.4f); Sfx("whistle", 0.5f); yield return new WaitForSeconds(1.1f); yield return Curtain(1, 0.25f); ClearBrawls(); LowerFists(); PutSheets(); ventOpen = false; pen.Tunnel(Save.tunnel); You.ResetAll(); if (floored) { floored = dying = false; }
            if (cost > 0) { Save.jailUntil += cost; Save.sentence = Mathf.Max(Save.sentence, Mathf.CeilToInt((Save.jailUntil - AbsMinute) / 1440f)); Save.holdTill = NextMorning(7); } foreach (var c in cons) if (c.Look != null && !c.Guard && !Scared.On(c.Look) && !Taken.On(c.Look)) { c.Path = null; } Doors(true); StepInto(pen, pen.P0(Workplace.MyCell * 3 + 1.5f, 0, 39.4f), 180); yield return Curtain(0, 0.3f); Sfx("prison_door", 0.9f); cuffed = false; if (cost > 0) Toast(cost >= CaughtCost ? "One more day, and you're locked in till morning" : "Twelve more hours, and you're locked in till morning", true);
        }

        /// Duke runs the yard. The first time he sees you out there, he lets you know.
        void DukeTick(Vector3 me)
        {
            if (Save.prisonPal || cons.Count == 0) return; var duke = cons[0]; if (duke.Look == null) return; var b = BrawlOf(duke.Look); if (b != null && b.Beaten) { Save.prisonPal = true; Sfx("jingle_skill", 0.6f); NpcLine(duke.Look, Pick(BeatenLines), 3); Toast("Duke won't bother you again. Neither will anybody else"); return; }
            if (dukeTried || hourWas != Hour.Yard || b != null || You.Current != null || Hud.Busy) return; var to = Flat(me - duke.Look.transform.position); if (to.magnitude > 7 || me.z - pen.O.z > 21) return; dukeTried = true; NpcLine(duke.Look, "This side of the yard's mine. You lost?", 3); duke.Goal = me - to.normalized * 1.2f; duke.What = Con.Do.Stand; duke.There = false; duke.Path = null; duke.Yaw = -1; duke.NextAt = Time.time + 12;
        }

        // ---------- People worth knowing ----------

        void TalkTo(Con c)
        {
            if (c == null || c.Look == null) return; nearTalk = c; c.NextAt = Mathf.Max(c.NextAt, Time.time + 8); var who = c.Look; if (c.What != Con.Do.Sit) who.transform.rotation = Quaternion.LookRotation(Flat(You.transform.position - who.transform.position)); who.LookAt = You.Head;
            void Done() { nearTalk = null; if (who != null) who.LookAt = null; }
            if (c.Guard) { NpcLine(who, new[] { "Keep it moving.", "Two feet back.", "You need something? No? Then walk.", "Laundry's looking for hands. Four hours off a shift." }[Random.Range(0, 4)], 2.4f); Done(); return; }
            var items = new List<RadialDial.Item> { new RadialDial.Item { Label = "Talk", Icon = "speech-balloon", Pick = () => { NpcLine(who, Pick(ConLines), 3.2f); Save[Need.Social] += 12; Done(); } } };
            void Buy(string label, int price, string icon, string sub, bool has, System.Action got) => items.Add(new RadialDial.Item { Label = label, Tag = "$" + price, Icon = icon, Sub = has ? "You've got one" : Save.money < price ? "You don't have $" + price : sub, Enabled = !has && Save.money >= price, Pick = () => { Spend(price, label); got(); Sfx("cash_rustle", 0.5f); NpcLine(who, "You didn't get it from me.", 2.2f); Done(); } });
            if (c.Role == "trader") { Buy("Noodles", 6, "pot-of-food", "Worth more than money in here", false, () => Save.noodles++); Buy("Spoon", 40, "spoon", "Steel. The canteen only has plastic", Save.spoon, () => Save.spoon = true); Buy("Phone", 300, "mobile-phone", "Small enough to hide. Works till you leave", Save.cellPhone, () => Save.cellPhone = true); }
            else if (Save.noodles > 0) items.Add(new RadialDial.Item { Label = c.Role == "walt" ? "Give him noodles" : "Share noodles", Tag = "x" + Save.noodles, Icon = "pot-of-food", Sub = c.Role == "walt" ? "He looks like he knows things" : "Make a friend", Pick = () => { Save.noodles--; Save[Need.Social] += 25; if (c.Role == "walt") { Save.tunnelKnown = true; NpcLine(who, "Laundry. The vent behind the last dryer. I got more than halfway. My knees gave out before the wall did.", 6); Toast("The laundry, behind the last dryer. You'd need a spoon"); } else NpcLine(who, "You're all right, you know that?", 2.6f); Done(); } });
            else if (c.Role == "walt") items.Add(new RadialDial.Item { Label = "Any way out?", Icon = "door", Pick = () => { NpcLine(who, Save.tunnelKnown ? "You know where it is. Mind the guard." : "Memory's bad on an empty stomach. Benny sells noodles.", 3.6f); Done(); } });
            if (c.Role == "boss" && Save.prisonPal) items.Add(new RadialDial.Item { Label = "Shake hands", Icon = "handshake", Pick = () => { NpcLine(who, "When you're out, the pawn shop knows my name.", 3.2f); Done(); } }); else items.Add(new RadialDial.Item { Label = c.Role == "boss" ? "Stand up to him" : "Start something", Icon = "boxing-glove", Sub = "If a guard sees, it's twelve more hours", Pick = () => { Done(); Up(c); var b = StartBrawl(who, false); if (b != null) { fistsOn = true; fistUpUntil = Time.time + 9; if (c.Role == "boss") { b.Full = b.Hp = 96; b.Skill = Mathf.Max(b.Skill, 0.55f); b.Temper = 1; } } } });
            Hud.OpenDial(c.Name, items, new RadialDial.Options { Icon = c.Role == "trader" ? "coin" : c.Role == "walt" ? "key" : c.Role == "boss" ? "crown" : "man-standing", Closed = Done });
        }
    }
}
