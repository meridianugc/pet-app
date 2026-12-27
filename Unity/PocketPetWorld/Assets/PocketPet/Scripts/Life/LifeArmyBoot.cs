using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Boot camp at Camp Ironwood, three days in a row:
    ///   Day 1 · Receiving: the bus, Drill Sergeant Reyes, the head shave, the uniform, the
    ///     first formation and lights out at 2100.
    ///   Day 2 · Hell day: the 0500 bugle, PT with the whole platoon, the obstacle course,
    ///     five minutes for chow and rifle qualification.
    ///   Day 3 · Graduation: bunk inspection, the final drill test, the flag going up in
    ///     front of the families, and picking your route.
    /// Plus the orders drill (the sergeant shouts, you react before the bar runs out) and the
    /// bugle, which is made from scratch in code.
    public partial class Life
    {
        bool drillUp;    // the drill sergeant's order buttons are on screen
        bool armyAuto;   // screenshots: mini-games play themselves
        readonly List<GameObject> family = new List<GameObject>();

        IEnumerator BootCamp(Func<string, float, IEnumerator> snap)
        {
            var w = Camp;
            if (w == null) yield break;
            armyAuto = snap != null;
            IEnumerator Pic(string name, float wait = 1.2f) { if (snap != null) yield return snap(name, wait); }

            InBootCamp = true;
            Hud.CloseModal();
            if (InCar) ExitCar();
            if (AtWork) LeaveOffice();
            yield return Curtain(1, 0.5f);
            You.ResetAll();
            You.Grid = w.Grid;
            Hud.SetGameUi(true);
            workCard.gameObject.SetActive(false);
            Save.minute = 14 * 60;
            Save.lastWorkedDay = Save.day; Save.endedDay = Save.day;
            ResetCampCrew();
            foreach (var r in w.Recruits) r.GetComponent<Drill>().Set(Drill.Move.Attention);
            Speed1();

            // ---------- Day 1 · Receiving ----------
            You.Place(w.BusStop + new Vector3(1.2f, 0, 0.6f), 60);
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Bounds = w.Bounds;
            Rig.Focus = w.O + new Vector3(8, 1.2f, 7); Rig.Yaw = 300; Rig.Pitch = 18; Rig.Distance = 14;
            Rig.Snap();
            DayLight(); w.Daylight(darkness);
            w.Sergeant.transform.position = w.O + new Vector3(5.4f, 0, 4.0f);
            w.Sergeant.transform.rotation = Quaternion.LookRotation(You.transform.position - w.Sergeant.transform.position);
            w.Sergeant.GetComponent<PocketPet.Gesture>().Set(PocketPet.Gesture.Kind.Point, You.transform.position + Vector3.up * 1.2f);
            yield return Curtain(0, 0.5f);
            Shout("Move it, move it, move it!");
            yield return Story("Day 1 · Receiving", "The bus hisses to a stop at the Camp Ironwood gate. A drill sergeant in a wide-brimmed hat is already yelling.\n\nDrill Sergeant Reyes: \"Welcome to MY camp, recruit! For three days I am your alarm clock, your coach and your worst nightmare. When I give an order, you MOVE!\"", "Yes, Drill Sergeant!", Pic("army-03-arrival"));

            // The head shave.
            You.Place(w.BarberSeat + Vector3.up * (Sim.SitLift - 0.14f), 180);
            You.Look.Freeze("sitdown");
            w.Barber.gameObject.SetActive(true);
            w.Barber.GetComponent<PocketPet.Gesture>()?.Set(PocketPet.Gesture.Kind.Repair, You.transform.position + Vector3.up * 1.42f);
            if (w.Barber.GetComponent<PocketPet.Gesture>() == null) w.Barber.gameObject.AddComponent<PocketPet.Gesture>().Set(PocketPet.Gesture.Kind.Repair, You.transform.position + Vector3.up * 1.42f);
            Rig.Focus = You.transform.position + Vector3.up * 0.9f; Rig.Yaw = 340; Rig.Pitch = 18; Rig.Distance = 3.4f;
            Rig.Snap();
            Sfx("impactSoft_medium_000", 0.4f);
            yield return Story("The head shave", "Thirty seconds in the barber's chair. Then the uniform issue: olive fatigues, boots, a patrol cap and a duffel bag with your name stenciled on it.", "Suit up", Pic("army-04-haircut"));
            w.Barber.gameObject.SetActive(false);
            You.Look.Play("idle", true, true);
            You.Place(w.O + new Vector3(39.6f, 0, 21.6f), 200);
            ArmyDress(true);
            Rig.Focus = You.transform.position + Vector3.up * 1.0f; Rig.Yaw = 20; Rig.Pitch = 14; Rig.Distance = 3.8f;
            Rig.Snap();
            You.Hands.Set(PocketPet.Gesture.Kind.Salute);
            Sfx("ui_confirmation_002", 0.5f);
            yield return Pic("army-05-uniform", 1.6f);
            yield return Wait(armyAuto ? 0.2f : 1.4f);

            // The first formation.
            float drill1 = 0;
            You.Place(w.FormSlots[Workplace.MySlot], 0);
            You.Hands.Set(PocketPet.Gesture.Kind.Attention);
            ResetCampCrew();
            foreach (var r in w.Recruits) r.GetComponent<Drill>().Set(Drill.Move.Attention);
            FormationCamera(w, true);
            Rig.Snap();
            yield return Story("First formation", "Drill Sergeant Reyes climbs the reviewing stand.\n\n\"When I call it, you do it. Not after. Not almost. NOW. Watch the bar, recruit. When it runs out, you're too slow.\"", "Fall in", null);
            yield return OrdersDrill("First formation", false, 6, s => drill1 = s, "army-06-orders", snap);
            Save.armyDrill = Mathf.RoundToInt(drill1 * 100);

            // Lights out.
            yield return Curtain(1, 0.5f);
            Save.minute = 21 * 60;
            DayLight(); w.Daylight(darkness);
            LieInBunk(w);
            foreach (var r in w.Recruits) r.gameObject.SetActive(false);
            w.Sergeant.transform.position = w.MyBunk + new Vector3(-1.4f, 0, 2.4f);
            w.Sergeant.transform.rotation = Quaternion.Euler(0, 200, 0);
            w.Sergeant.GetComponent<Drill>().Set(Drill.Move.Rest);
            Rig.Focus = w.MyBunk + new Vector3(0, 0.8f, 0.6f); Rig.Yaw = 160; Rig.Pitch = 34; Rig.Distance = 6.5f;
            Rig.Snap();
            yield return Curtain(0, 0.5f);
            yield return Story("2100 · Lights out", "\"Lights out, recruits! Tomorrow starts at 0500. I suggest you sleep FAST.\"\n\nThe barracks go dark. Somebody's already snoring.", "Sleep", Pic("army-07-lights-out"));

            // ---------- Day 2 ----------
            yield return Curtain(1, 0.6f);
            ArmyNextDay(5 * 60);
            Save[Need.Energy] = 80; Save[Need.Hunger] = 55; Save[Need.Hygiene] = 70;
            DayLight(); w.Daylight(darkness);
            You.Lying = false; You.Look.Body.localRotation = Quaternion.identity; You.Look.Play("idle", true, true);
            You.Place(w.St["bunk"].Stand, 180);
            You.Hands.Set(PocketPet.Gesture.Kind.Attention);
            w.Sergeant.GetComponent<PocketPet.Gesture>().Set(PocketPet.Gesture.Kind.Point, You.transform.position + Vector3.up * 1.3f);
            yield return Curtain(0, 0.3f);
            PlayClip(BugleClip(), 0.8f);
            Shout("Drop your socks and grab your boots!");
            yield return Story("Day 2 · 0500", "A bugle blasts through the barracks. The lights snap on.\n\nDrill Sergeant Reyes: \"Up, up, UP! Drop your socks and grab your boots! PT on the parade ground in five!\"", "Move!", Pic("army-08-reveille"));

            // PT with the whole platoon.
            foreach (var r in w.Recruits) r.gameObject.SetActive(true);
            ResetCampCrew();
            Save.minute = 6 * 60 + 30;
            DayLight(); w.Daylight(darkness);
            You.Place(w.FormSlots[Workplace.MySlot], 0);
            w.Sergeant.transform.position = w.StandSpot; w.Sergeant.transform.rotation = Quaternion.Euler(0, 180, 0);
            w.Sergeant.GetComponent<Drill>().Set(Drill.Move.Pushups);
            foreach (var r in w.Recruits) r.GetComponent<Drill>().Set(Drill.Move.Pushups);
            var me = MyDrill();
            me.Set(Drill.Move.Pushups);
            FormationCamera(w, true);
            Rig.Snap();
            Shout("Down! Up! Down! Up!");
            float pt = 0, jacks = 0;
            if (armyAuto) StartCoroutine(AutoMash(26));
            if (snap != null) StartCoroutine(snap("army-09-pt", 1.4f));
            yield return MiniMash("PUSH-UPS!", "Tap fast. Every tap is a push-up.", 8, 30, s => pt = s);
            me.Set(Drill.Move.Jacks);
            foreach (var r in w.Recruits) r.GetComponent<Drill>().Set(Drill.Move.Jacks);
            w.Sergeant.GetComponent<Drill>().Set(Drill.Move.Jacks);
            if (armyAuto) StartCoroutine(AutoTap(1.2f));
            yield return MiniMeter("JUMPING JACKS", "Tap when the marker hits the beat", 1.6f, 0.3f, p => jacks = MeterScore(p, 0.3f));
            me.Set(Drill.Move.None);
            foreach (var r in w.Recruits) r.GetComponent<Drill>().Set(Drill.Move.Rest);
            w.Sergeant.GetComponent<Drill>().Set(Drill.Move.Rest);
            Save.armyPt = Mathf.RoundToInt((pt * 0.7f + jacks * 0.3f) * 100);
            GiveXp(Skill.Fitness, 60);

            // The obstacle course.
            Save.minute = 7 * 60;
            DayLight(); w.Daylight(darkness);
            yield return Story("The obstacle course", "\"Over the wall, through the tires, under the wire, across the beam, up the rope and across the bars. Anybody who quits runs it twice!\"", "Go!", null);
            float course = 0;
            yield return RunCourse(w, s => course = s, snap);
            Save.armyCourse = Mathf.RoundToInt(course * 100);
            GiveXp(Skill.Fitness, 60);

            // Chow.
            ArmyDress(true);
            Save.minute = 12 * 60;
            You.Place(w.MessSeat + Vector3.up * (Sim.SitLift - 0.44f + 0.48f - 0.04f), 0);
            You.Look.Freeze("sitdown");
            You.Hands.Set(PocketPet.Gesture.Kind.Pour, w.MessSeat + new Vector3(0, 0.36f, 0.55f));
            Rig.Focus = w.MessSeat + new Vector3(1.6f, 0.6f, 0.6f); Rig.Yaw = 200; Rig.Pitch = 22; Rig.Distance = 5.5f;
            Rig.Snap();
            Save[Need.Hunger] = 100;
            yield return Story("Chow", "\"You have FIVE minutes, recruits! Eat. Do not talk. Do not look at me.\"\n\nYou've never eaten mashed potatoes this fast.", "Done, Drill Sergeant!", null);
            You.Look.Play("idle", true, true);

            // Rifle qualification.
            Save.minute = 13 * 60 + 30;
            yield return Story("Rifle qualification", "Range 2. Five rounds at the bullseye. Hit 3 to qualify, 4 for Sharpshooter and all 5 for the Expert badge.\n\nBreathe in, breathe out, and squeeze when the marker is centered.", "Lock and load", null);
            int hits = 0;
            yield return Shoot(w, 5, h => hits = h, snap);
            Save.armyRange = hits;
            Save.armyBadge = Mathf.Max(Save.armyBadge, hits >= 5 ? 3 : hits >= 4 ? 2 : hits >= 3 ? 1 : 0);

            // Lights out again.
            yield return Curtain(1, 0.6f);
            Save.minute = 21 * 60;
            ArmyDress(true);
            LieInBunk(w);
            yield return Wait(armyAuto ? 0.2f : 0.8f);

            // ---------- Day 3 ----------
            ArmyNextDay(5 * 60);
            Save[Need.Energy] = 85; Save[Need.Hunger] = 60; Save[Need.Hygiene] = 80;
            DayLight(); w.Daylight(darkness);
            You.Lying = false; You.Look.Body.localRotation = Quaternion.identity; You.Look.Play("idle", true, true);
            yield return Curtain(0, 0.4f);
            PlayClip(BugleClip(), 0.8f);
            Toast("0500. Reveille. Graduation day!");
            float bunk = 0;
            Save.minute = 6 * 60;
            yield return Inspection(w, s => bunk = s, snap, true);
            Save.armyBunk = Mathf.RoundToInt(bunk * 100);

            // The final drill test.
            foreach (var r in w.Recruits) r.gameObject.SetActive(true);
            ResetCampCrew();
            foreach (var r in w.Recruits) r.GetComponent<Drill>().Set(Drill.Move.Attention);
            Save.minute = 9 * 60;
            DayLight(); w.Daylight(darkness);
            You.Place(w.FormSlots[Workplace.MySlot], 0);
            You.Hands.Set(PocketPet.Gesture.Kind.Attention);
            FormationCamera(w, true);
            Rig.Snap();
            yield return Story("The final drill test", "Ten commands. Faster than before. Captain Brooks is watching from the command post.", "Ready", null);
            float drill2 = 0;
            yield return OrdersDrill("Final drill test", true, 10, s => drill2 = s, "army-13-final-drill", snap);
            Save.armyDrill = Mathf.RoundToInt((drill1 * 0.4f + drill2 * 0.6f) * 100);

            // ---------- Graduation ----------
            yield return Graduation(w, snap);
            InBootCamp = false;
            armyAuto = false;
        }

        IEnumerator Graduation(Workplace w, Func<string, float, IEnumerator> snap)
        {
            Save.minute = 11 * 60;
            DayLight(); w.Daylight(darkness);
            ResetCampCrew();
            You.Place(w.FormSlots[Workplace.MySlot], 0);
            // Families in the bleachers.
            string[] models = { "OldClassy_Female", "Casual2_Male", "Casual3_Female", "Casual_Male", "Suit_Female" };
            for (int i = 0; i < w.Bleachers.Count; i++)
            {
                var a = Avatar.Spawn(w.transform, models[i % models.Length], (i * 2) % 6, i % 8, (i * 5) % 12, i % 8, "Family");
                a.transform.position = w.Bleachers[i] + Vector3.up * Sim.SitLift;
                a.transform.rotation = Quaternion.Euler(0, 90, 0);
                a.Freeze("sitdown");
                family.Add(a.gameObject);
            }
            // The flag goes up while everyone salutes.
            foreach (var r in w.Recruits) r.GetComponent<Drill>().Set(Drill.Move.Salute);
            w.Sergeant.GetComponent<Drill>().Set(Drill.Move.Salute);
            You.Hands.Set(PocketPet.Gesture.Kind.Salute);
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null;
            Rig.Focus = w.O + new Vector3(12.5f, 2.6f, 11.5f); Rig.Yaw = 205; Rig.Pitch = 14; Rig.Distance = 17;
            Rig.Snap();
            var top = w.FlagTop; var low = top - Vector3.up * 8.4f;
            w.Flag.position = low;
            yield return Curtain(0, 0.4f);
            PlayClip(BugleClip(), 0.7f);
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / (armyAuto ? 1.2f : 4f))
            {
                w.Flag.position = Vector3.Lerp(low, top, Mathf.SmoothStep(0, 1, t));
                w.Flag.localRotation = Quaternion.Euler(0, Mathf.Sin(Time.time * 2.3f) * 8, 0);
                yield return null;
            }
            w.Flag.position = top;
            foreach (var f in family) f.GetComponent<Avatar>()?.Play("victory", true);

            // The scores.
            float total = (Save.armyDrill + Save.armyPt + Save.armyCourse + Save.armyRange * 20 + Save.armyBunk) / 500f;
            Save.armyHonor = total >= 0.85f;
            Save.army = 2;
            Save.careerLevel = Save.armyHonor ? 2 : 1;
            Save.perf = 60; Save.daysAtLevel = 0;
            Save.armyGradDay = Save.day;
            Save.taskDay = -1; Save.lastWorkedDay = Save.day; Save.endedDay = Save.day;
            Sfx("jingle_skill", 0.8f);
            Burst(You.Head, Hud.Gold); Burst(You.Head + Vector3.up * 0.5f, Hud.Mint);
            string Line(string what, int pct) => what + "  ·  " + pct + "/100";
            var lines = new List<string>
            {
                Line("Drill and orders", Save.armyDrill),
                Line("PT", Save.armyPt),
                Line("Obstacle course", Save.armyCourse),
                "Rifle  ·  " + Save.armyRange + " of 5  ·  " + BadgeNames[Save.armyBadge] + " badge",
                Line("Bunk inspection", Save.armyBunk),
            };
            string head = Save.armyHonor ? "HONOR GRADUATE. You start as a Private First Class." : "You start as a Private. Follow orders and climb.";
            yield return Story("Graduation day", "The families cheer as the platoon salutes the flag. Drill Sergeant Reyes shakes your hand. \"You made it, soldier.\"\n\n" + string.Join("\n", lines) + "\n\n" + head, "Hooah!", snap == null ? null : snap("army-14-graduation", 1.6f));
            You.Hands.Clear();

            // Pick a route.
            int tries = 0;
            Save.armyRoute = "";
            while (Save.armyRoute == "")
            {
                OpenRoutes(true);
                if (snap != null && tries == 0) { yield return snap("army-15-routes", 1.4f); PickRoute(FindRoute("tankgunner"), true); }
                while (Hud.Busy) yield return null;
                tries++;
                if (tries > 6 && Save.armyRoute == "") Save.armyRoute = "rifleman";
            }
            yield return Wait(armyAuto ? 0.2f : 1.0f);

            // Home on the bus.
            yield return Curtain(1, 0.5f);
            foreach (var f in family) Destroy(f);
            family.Clear();
            ResetCampCrew();
            Save.minute = 13 * 60;
            ArmyDress(false);
            You.Grid = null;
            var door = new Vector3(MyCareer.DoorX, 0, MyCareer.DoorZ);
            You.Place(door, 180);
            Rig.Mode = CameraRig.View.Overview;
            Rig.Bounds = Town.CamBounds;
            Rig.Focus = door; Rig.Yaw = 0; Rig.Pitch = 42; Rig.Distance = 22;
            Rig.FollowTarget = You.transform;
            Rig.Snap();
            Hud.SetGameUi(false);
            InBootCamp = false;
            yield return Curtain(0, 0.5f);
            Toast("You're a soldier now. Report to Camp Ironwood on weekdays at 9 AM from Army Recruiting.");
        }

        void ArmyNextDay(float minute)
        {
            Save.day++;
            Save.minute = minute;
            Save.lastWorkedDay = Save.day; Save.endedDay = Save.day;
            NewDay();
        }

        void Speed1() { if (Speed != 1) SetSpeed(1); }

        void LieInBunk(Workplace w)
        {
            You.ResetAll();
            You.Hands.Clear();
            You.Place(w.MyBunk + new Vector3(0, 0.62f, 0.9f), 0);
            You.Lying = true;
            You.Look.Play("idle", true, true);
            You.Look.Body.localRotation = Quaternion.Euler(-90, 0, 0);
        }

        void Shout(string line)
        {
            Hud.Say("Sgt. Reyes: \"" + line + "\"", Hud.Gold, 2.4f);
            Voice.Say(line, false, 1, 0.8f, 1.1f, 1, true);
        }

        /// A story card; waits until it's closed (or, for screenshots, takes the shot and closes it).
        IEnumerator Story(string title, string text, string button, IEnumerator shot)
        {
            Hud.OpenStory("military-medal", title, new Vector2(1060, 560), out var body);
            var t = Ui.Label("Text", body, text, 25, Color.white, false, TextAnchor.UpperLeft);
            Ui.Place(t.rectTransform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(990, 330));
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 18; t.resizeTextMaxSize = 25;
            var b = Hud.Pill(body, button, Hud.Mint, Hud.Ink, 26, Hud.CloseModal);
            Ui.Place((RectTransform)b.transform, new Vector2(1, 0), new Vector2(1, 0), Vector2.zero, new Vector2(360, 78));
            if (armyAuto)
            {
                // Screenshots show the scene, not the card over it.
                Hud.CloseModal();
                if (shot != null) yield return shot;
                else yield return Wait(0.2f);
                Hud.CloseModal();
                yield break;
            }
            while (Hud.Busy) yield return null;
        }

        IEnumerator AutoTap(float after) { yield return Wait(after); miniTapped = true; }
        IEnumerator AutoMash(int taps)
        {
            yield return Wait(0.3f);
            for (int i = 0; i < taps; i++) { miniTaps++; yield return Wait(0.05f); }
        }

        // ---------- The orders drill ----------

        enum Order { Attention, Salute, Rest, LeftFace, RightFace, AboutFace, March, Pushups }
        static readonly (Order order, string shout, string label)[] Orders =
        {
            (Order.Attention, "PLATOON... ATTEN-TION!", "Attention"),
            (Order.Salute, "PRESENT... ARMS!", "Salute"),
            (Order.Rest, "PARADE... REST!", "Parade rest"),
            (Order.LeftFace, "LEFT... FACE!", "Left face"),
            (Order.RightFace, "RIGHT... FACE!", "Right face"),
            (Order.AboutFace, "ABOUT... FACE!", "About face"),
            (Order.March, "FORWARD... MARCH!", "March"),
            (Order.Pushups, "DROP AND GIVE ME TWENTY!", "Push-ups"),
        };

        IEnumerator OrdersDrill(string title, bool hard, int count, Action<float> done, string shotName = null, Func<string, float, IEnumerator> snap = null)
        {
            var w = Camp;
            drillUp = true;
            Hud.SetGameUi(true);
            var panel = Ui.Panel("Orders", Hud.Root, new Color(0.06f, 0.07f, 0.1f, 0.92f), false, 2.4f);
            var rt = panel.rectTransform;
            Ui.Place(rt, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(1240, 360));
            var who = Ui.Label("Who", rt, title.ToUpperInvariant() + "  ·  DRILL SERGEANT REYES", 20, Hud.Muted, true);
            Ui.Place(who.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(1200, 30));
            var shout = Ui.Label("Shout", rt, "", 56, Hud.Gold, true);
            Ui.Place(shout.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -48), new Vector2(1200, 74));
            var note = Ui.Label("Note", rt, "", 24, Color.white, false);
            Ui.Place(note.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -122), new Vector2(1200, 34));
            var track = Ui.Panel("Track", rt, new Color(1, 1, 1, 0.12f), false, 3f);
            Ui.Place(track.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -166), new Vector2(1100, 16));
            var fill = Ui.Panel("Fill", track.transform, Hud.Mint, false, 3f);
            fill.rectTransform.anchorMin = Vector2.zero; fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
            var count1 = Ui.Label("Count", rt, "", 20, Hud.Muted, true, TextAnchor.MiddleRight);
            Ui.Place(count1.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -14), new Vector2(200, 30));
            var buttons = new Button[4];
            var labels = new Text[4];
            int picked = -1;
            for (int i = 0; i < 4; i++)
            {
                int k = i;
                buttons[i] = Hud.Pill(rt, "", new Color(0.92f, 0.94f, 0.98f, 1), Hud.Ink, 28, () => { if (picked < 0) picked = k; });
                Ui.Place((RectTransform)buttons[i].transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-450 + i * 300, 28), new Vector2(280, 96));
                labels[i] = buttons[i].GetComponentInChildren<Text>();
            }

            int right = 0;
            Order last = Order.Rest;
            var choices = new int[4];
            for (int n = 0; n < count; n++)
            {
                // The order: never the same twice in a row; push-ups only now and then.
                int pick;
                do pick = UnityEngine.Random.Range(0, Orders.Length);
                while (Orders[pick].order == last || (Orders[pick].order == Order.Pushups && UnityEngine.Random.value < 0.6f));
                last = Orders[pick].order;
                var pool = new List<int>();
                for (int i = 0; i < Orders.Length; i++) if (i != pick) pool.Add(i);
                for (int i = pool.Count - 1; i > 0; i--) { int j = UnityEngine.Random.Range(0, i + 1); (pool[i], pool[j]) = (pool[j], pool[i]); }
                int slot = UnityEngine.Random.Range(0, 4);
                for (int i = 0, p = 0; i < 4; i++) choices[i] = i == slot ? pick : pool[p++];
                for (int i = 0; i < 4; i++) { labels[i].text = Orders[choices[i]].label; ((Image)buttons[i].targetGraphic).color = new Color(0.92f, 0.94f, 0.98f, 1); }
                shout.text = Orders[pick].shout;
                note.text = ""; note.color = Color.white;
                count1.text = (n + 1) + " of " + count;
                Voice.Say(Orders[pick].shout.Replace("...", ",").ToLowerInvariant(), false, 1, 0.8f, 1.15f, 1, true);
                w.Sergeant.GetComponent<PocketPet.Gesture>()?.Set(PocketPet.Gesture.Kind.Talk);
                picked = -1;
                if (shotName != null && snap != null && n == 1) yield return snap(shotName, 0.5f);
                float limit = hard ? 2.2f : 3.4f, left = limit;
                float autoAt = 0.6f + UnityEngine.Random.value * 0.5f;
                while (picked < 0 && left > 0)
                {
                    left -= Time.unscaledDeltaTime;
                    fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(left / limit), 1);
                    fill.color = Color.Lerp(Hud.Coral, Hud.Mint, left / limit);
                    if (armyAuto && limit - left > autoAt) picked = slot;
                    yield return null;
                }
                bool ok = picked == slot;
                // The platoon does it right; you do whatever you picked.
                foreach (var r in w.Recruits) StartCoroutine(DoOrder(r.GetComponent<Drill>(), Orders[pick].order, UnityEngine.Random.value * 0.25f));
                if (picked >= 0) ActOrder(Orders[choices[picked]].order);
                if (ok)
                {
                    right++;
                    note.text = left > limit * 0.5f ? "Sharp!" : "Good.";
                    note.color = Hud.Mint;
                    ((Image)buttons[slot].targetGraphic).color = Hud.Mint;
                    Sfx("ui_confirmation_002", 0.4f);
                }
                else
                {
                    note.text = picked < 0 ? "TOO SLOW, RECRUIT!" : "WRONG! That was " + Orders[pick].label.ToLowerInvariant() + "!";
                    note.color = Hud.Coral;
                    if (picked >= 0) ((Image)buttons[picked].targetGraphic).color = Hud.Coral;
                    ((Image)buttons[slot].targetGraphic).color = Hud.Mint;
                    Sfx("ui_error_004", 0.5f);
                    w.Sergeant.GetComponent<PocketPet.Gesture>()?.Set(PocketPet.Gesture.Kind.Point, You.Head);
                }
                yield return Wait(armyAuto ? 0.5f : 0.9f);
            }
            float score = right / (float)count;
            shout.text = right + " of " + count + (score >= 0.9f ? "  ·  OUTSTANDING!" : score >= 0.6f ? "  ·  Acceptable." : "  ·  DO IT AGAIN TOMORROW!");
            note.text = "";
            foreach (var b in buttons) b.gameObject.SetActive(false);
            yield return Wait(armyAuto ? 0.4f : 1.3f);
            Destroy(panel.gameObject);
            drillUp = false;
            if (!InBootCamp) Hud.SetGameUi(false);
            // Everyone back to facing the stand.
            You.transform.rotation = Quaternion.identity;
            You.Hands.Set(PocketPet.Gesture.Kind.Attention);
            MyDrill().Set(Drill.Move.None);
            You.Hands.Set(PocketPet.Gesture.Kind.Attention);
            ResetCampCrew();
            foreach (var r in w.Recruits) r.GetComponent<Drill>().Set(Drill.Move.Attention);
            w.Sergeant.GetComponent<PocketPet.Gesture>()?.Set(PocketPet.Gesture.Kind.Arms);
            done(score);
        }

        IEnumerator DoOrder(Drill d, Order o, float delay)
        {
            if (d == null) yield break;
            yield return Wait(delay);
            switch (o)
            {
                case Order.Attention: d.Set(Drill.Move.Attention); break;
                case Order.Salute: d.Set(Drill.Move.Salute); break;
                case Order.Rest: d.Set(Drill.Move.Rest); break;
                case Order.LeftFace: d.Set(Drill.Move.Attention); d.Turn(-90); break;
                case Order.RightFace: d.Set(Drill.Move.Attention); d.Turn(90); break;
                case Order.AboutFace: d.Set(Drill.Move.Attention); d.Turn(180); break;
                case Order.March: d.Set(Drill.Move.March); break;
                case Order.Pushups: d.Set(Drill.Move.Pushups); break;
            }
        }

        void ActOrder(Order o)
        {
            var d = MyDrill();
            d.Set(Drill.Move.None);
            switch (o)
            {
                case Order.Attention: You.Hands.Set(PocketPet.Gesture.Kind.Attention); break;
                case Order.Salute: You.Hands.Set(PocketPet.Gesture.Kind.Salute); break;
                case Order.Rest: You.Hands.Set(PocketPet.Gesture.Kind.Rest); break;
                case Order.LeftFace: You.Hands.Set(PocketPet.Gesture.Kind.Attention); d.Turn(-90); break;
                case Order.RightFace: You.Hands.Set(PocketPet.Gesture.Kind.Attention); d.Turn(90); break;
                case Order.AboutFace: You.Hands.Set(PocketPet.Gesture.Kind.Attention); d.Turn(180); break;
                case Order.March: d.Set(Drill.Move.March); You.Hands.Set(PocketPet.Gesture.Kind.Attention); break;
                case Order.Pushups: d.Set(Drill.Move.Pushups); You.Hands.Set(PocketPet.Gesture.Kind.Pushup); break;
            }
        }

        // ---------- The obstacle course ----------

        IEnumerator RunCourse(Workplace w, Action<float> done, Func<string, float, IEnumerator> snap)
        {
            You.ResetAll();
            ArmyDress(true, ArmyKit.Helmet);
            var path = w.CoursePath;
            You.Place(path[0], 90);
            Rig.Mode = CameraRig.View.Overview; Rig.Bounds = w.Bounds;
            Rig.FollowTarget = You.transform; Rig.Yaw = 330; Rig.Pitch = 30; Rig.Distance = 9;
            Rig.Snap();
            float total = 0; int parts = 0;
            float started = Time.unscaledTime;
            var body = You.Look.Body;
            for (int i = 1; i < path.Count; i++)
            {
                yield return Traverse(path[i - 1], path[i], 4.2f, 0, "run");
                string stop = null;
                foreach (var (at, kind) in w.CourseStops) if ((at - path[i]).sqrMagnitude < 0.3f) stop = kind;
                if (stop == null || i + 1 >= path.Count) continue;
                float s = 0;
                switch (stop)
                {
                    case "wall":
                        if (armyAuto) StartCoroutine(AutoMash(13));
                        You.Look.Play("jump", true);
                        yield return MiniMash("OVER THE WALL!", "Tap fast to haul yourself up", 4, 14, v => s = v);
                        yield return Traverse(path[i], path[i + 1], 2.2f, 1.6f, "jump");
                        break;
                    case "tires":
                        if (armyAuto) StartCoroutine(AutoTap(1.1f));
                        yield return MiniMeter("TIRE RUN", "High knees! Tap on the beat", 2.2f, 0.32f, p => s = MeterScore(p, 0.32f));
                        yield return Traverse(path[i], path[i + 1], 2.6f, -1, "run");
                        break;
                    case "crawl":
                        body.localRotation = Quaternion.Euler(84, 0, 0);
                        You.Look.Play("walk", true, true);
                        if (snap != null) StartCoroutine(snap("army-10-course", 1.2f));
                        if (armyAuto) StartCoroutine(AutoMash(16));
                        yield return MiniMash("LOW CRAWL!", "Tap to crawl. Stay under the wire!", 5, 18, v => s = v);
                        yield return Traverse(path[i], path[i + 1], 1.6f, 0, "walk");
                        body.localRotation = Quaternion.identity;
                        break;
                    case "beam":
                        You.transform.position = path[i] + Vector3.up * 0.6f;
                        if (armyAuto) StartCoroutine(AutoTap(1.0f));
                        yield return MiniMeter("BALANCE BEAM", "Stop the marker in the middle to stay on", 2.6f, 0.26f, p => s = MeterScore(p, 0.26f));
                        if (s < 0.4f) { You.Look.Play("defeat", true); yield return Wait(0.8f); Toast("You slipped off! Back up..."); }
                        yield return Traverse(path[i] + Vector3.up * 0.6f, path[i + 1] + Vector3.up * 0.6f, 1.6f, 0, "walk");
                        break;
                    case "climb":
                        if (armyAuto) StartCoroutine(AutoMash(15));
                        yield return MiniMash("ROPE CLIMB!", "Tap fast to climb", 4, 16, v => s = v);
                        yield return Traverse(path[i], path[i] + Vector3.up * 2.8f, 1.6f, 0, "idle");
                        yield return Traverse(path[i] + Vector3.up * 2.8f, path[i], 3.0f, 0, "idle");
                        break;
                    case "bars":
                        if (armyAuto) StartCoroutine(AutoTap(0.9f));
                        yield return MiniPower("MONKEY BARS", "Tap when your grip is at the top", 1.4f, p => s = p);
                        You.Hands.Set(PocketPet.Gesture.Kind.Jacks);
                        yield return Traverse(path[i] + Vector3.up * 0.55f, path[i + 1] + Vector3.up * 0.55f, 1.8f, 0, "idle");
                        You.Hands.Clear();
                        break;
                }
                total += s; parts++;
                i++;   // the obstacle took you to the next point
            }
            You.Look.Play("victory", true);
            float time = Time.unscaledTime - started;
            float score = parts > 0 ? total / parts : 0;
            Toast("Course time " + Mathf.RoundToInt(time) + "s  ·  " + Mathf.RoundToInt(score * 100) + "/100");
            yield return Wait(armyAuto ? 0.3f : 1.0f);
            ArmyDress(true);
            done(score);
        }

        /// Moves you from a to b; hop > 0 is an arc over something, hop < 0 is little bounces.
        IEnumerator Traverse(Vector3 a, Vector3 b, float speed, float hop, string anim)
        {
            var flat = b - a; flat.y = 0;
            if (flat.sqrMagnitude > 0.01f) You.transform.rotation = Quaternion.LookRotation(flat.normalized);
            You.Look.Play(anim, false, anim != "jump");
            float len = (b - a).magnitude, t = 0;
            while (t < 1)
            {
                t += Time.unscaledDeltaTime * speed / Mathf.Max(0.3f, len);
                var p = Vector3.Lerp(a, b, Mathf.Clamp01(t));
                if (hop > 0) p.y += Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * hop;
                if (hop < 0) p.y += Mathf.Abs(Mathf.Sin(t * len * 3.2f)) * 0.22f;
                You.transform.position = p;
                yield return null;
            }
            You.Look.Play("idle", false, true);
        }

        // ---------- The rifle range ----------

        IEnumerator Shoot(Workplace w, int shots, Action<int> done, Func<string, float, IEnumerator> snap)
        {
            You.ResetAll();
            ArmyDress(true, ArmyKit.Helmet);
            You.Place(w.RangeBench, 0);
            var rifle = ArmyKit.Rifle(You.Look);
            You.Hands.Set(PocketPet.Gesture.Kind.Aim);
            var target = w.RangeTargets[1];
            var bull = target.position + Vector3.up * 1.35f - Vector3.forward * 0.05f;
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null;
            Rig.Focus = w.RangeBench + new Vector3(0.55f, 1.55f, 0.9f); Rig.Yaw = 354; Rig.Pitch = 8; Rig.Distance = 1.3f;
            Rig.Snap();
            int hits = 0;
            for (int i = 0; i < shots; i++)
            {
                float score = 0;
                if (armyAuto) StartCoroutine(AutoTap(i == 3 ? 0.8f : 1.3f));
                if (snap != null && i == 1) StartCoroutine(snap("army-11-range", 1.0f));
                yield return MiniMeter("SHOT " + (i + 1) + " OF " + shots, "Breathe out... tap to squeeze when the marker is centered", 1.7f + i * 0.18f, 0.24f, p => score = MeterScore(p, 0.24f));
                bool hit = score > 0.72f;
                var miss = UnityEngine.Random.insideUnitCircle.normalized * (hit ? (1 - score) * 0.4f : 0.55f + (1 - score) * 0.8f);
                var impact = bull + new Vector3(miss.x, miss.y, 0);
                var muzzle = rifle.transform.position + rifle.transform.forward * 0.8f;
                Shot(muzzle, impact, Arms.Guns[4], true);
                Spark(impact, hit);
                if (hit) { hits++; Toast(score > 0.95f ? "Bullseye!" : "Hit!"); }
                else Toast("Miss.", true);
                You.Look.Body.localRotation = Quaternion.Euler(-4, 0, 0);
                yield return Wait(0.12f);
                You.Look.Body.localRotation = Quaternion.identity;
                TrainAim(10);
                yield return Wait(armyAuto ? 0.3f : 0.6f);
            }
            if (snap != null)
            {
                Rig.Focus = bull; Rig.Yaw = 180; Rig.Pitch = 6; Rig.Distance = 3.2f;
                Rig.Snap();
            }
            Toast(hits + " of " + shots + " hits  ·  " + BadgeNames[hits >= 5 ? 3 : hits >= 4 ? 2 : hits >= 3 ? 1 : 0]);
            yield return Wait(armyAuto ? 0.3f : 1.2f);
            Destroy(rifle);
            You.Hands.Clear();
            ArmyDress(true);
            done(hits);
        }

        // ---------- Bunk inspection ----------

        static readonly Careers.Choice[] Lockers =
        {
            C("Footlocker inspection", "Drill Sergeant Reyes opens your footlocker. There's a candy bar under your socks.", ("\"No excuse, Drill Sergeant!\"", 2), ("\"That's not mine!\"", -1), ("\"Want half?\"", -1)),
            C("Footlocker inspection", "Your boots are shined, but one lace is untied.", ("Fix it on the spot and stand tall", 2), ("Hope he doesn't look down", -1), ("Point out someone else's boots", -1)),
            C("Footlocker inspection", "He asks you to recite the first general order.", ("\"I will guard everything within the limits of my post!\"", 2), ("\"Um... always be on time?\"", 0), ("\"I forgot, Drill Sergeant.\"", -1)),
        };

        IEnumerator Inspection(Workplace w, Action<float> done, Func<string, float, IEnumerator> snap, bool boot)
        {
            You.ResetAll();
            You.Place(w.St["bunk"].Stand, 180);
            You.Hands.Set(PocketPet.Gesture.Kind.Attention);
            var sg = w.Sergeant;
            var spot = w.MyBunk + new Vector3(1.3f, 0, 1.9f);
            sg.transform.position = spot;
            sg.transform.rotation = Quaternion.LookRotation(You.transform.position - spot);
            sg.GetComponent<Drill>().Set(Drill.Move.None);
            sg.GetComponent<PocketPet.Gesture>().Set(PocketPet.Gesture.Kind.Clipboard);
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Bounds = w.Bounds;
            Rig.Focus = w.MyBunk + new Vector3(0.6f, 0.9f, 1.2f); Rig.Yaw = 140; Rig.Pitch = 22; Rig.Distance = 5.6f;
            Rig.Snap();
            float corners = 0;
            if (armyAuto) StartCoroutine(AutoTap(1.1f));
            if (snap != null) StartCoroutine(snap("army-12-inspection", 0.8f));
            yield return MiniMeter("HOSPITAL CORNERS", "Tap when the fold lines up. Tight enough to bounce a coin", 2.0f, 0.28f, p => corners = MeterScore(p, 0.28f));
            int answer = 0; bool answered = false;
            var choice = Lockers[UnityEngine.Random.Range(0, Lockers.Length)];
            Decide(choice, s => { answer = s; answered = true; });
            if (armyAuto) { yield return Wait(0.4f); Hud.CloseModal(); ResumeAfterDecision(); answer = 2; answered = true; }
            while (!answered) { if (!Hud.Busy) { answer = 0; break; } yield return null; }
            float score = corners * 0.5f + (answer >= 2 ? 0.5f : answer >= 0 ? 0.25f : 0);
            Shout(score >= 0.8f ? "Outstanding. Carry on." : score >= 0.5f ? "Acceptable. Barely." : "Do it AGAIN!");
            yield return Wait(armyAuto ? 0.3f : 1.2f);
            sg.GetComponent<PocketPet.Gesture>().Set(PocketPet.Gesture.Kind.Arms);
            sg.transform.position = w.StandSpot; sg.transform.rotation = Quaternion.Euler(0, 180, 0);
            done(score);
        }

        // ---------- The bugle ----------

        static AudioClip bugle;

        /// A short bugle call, synthesized: a brassy tone (stacked harmonics with a quick
        /// attack, a little vibrato and a soft release) playing a fanfare on the bugle's notes.
        static AudioClip BugleClip()
        {
            if (bugle != null) return bugle;
            const int rate = 44100;
            // Notes on the bugle's natural harmonics: G4, C5, E5, G5 (and C6 for the top).
            float G4 = 392f, C5 = 523.25f, E5 = 659.25f, G5 = 784f, C6 = 1046.5f;
            var notes = new (float f, float d)[]
            {
                (G4, 0.16f), (C5, 0.16f), (E5, 0.32f), (C5, 0.16f), (E5, 0.16f), (G5, 0.48f),
                (E5, 0.16f), (G5, 0.16f), (C6, 0.5f), (G5, 0.2f), (E5, 0.2f), (C5, 0.7f),
            };
            float total = 0; foreach (var n in notes) total += n.d + 0.03f;
            var data = new float[Mathf.CeilToInt((total + 0.3f) * rate)];
            float[] amps = { 1f, 0.62f, 0.48f, 0.34f, 0.22f, 0.14f, 0.08f };
            int at = 0;
            foreach (var (f, d) in notes)
            {
                int len = Mathf.RoundToInt(d * rate);
                for (int i = 0; i < len && at + i < data.Length; i++)
                {
                    float t = i / (float)rate;
                    float env = Mathf.Clamp01(t / 0.025f) * Mathf.Clamp01((d - t) / 0.05f);
                    float vib = 1 + Mathf.Sin(t * 2 * Mathf.PI * 5.5f) * 0.004f * Mathf.Clamp01((t - 0.12f) * 6);
                    float s = 0;
                    for (int h = 0; h < amps.Length; h++) s += amps[h] * Mathf.Sin(2 * Mathf.PI * f * (h + 1) * vib * t);
                    data[at + i] += s * env * 0.16f;
                }
                at += len + Mathf.RoundToInt(0.03f * rate);
            }
            bugle = AudioClip.Create("Bugle", data.Length, 1, rate, false);
            bugle.SetData(data, 0);
            return bugle;
        }
    }
}
