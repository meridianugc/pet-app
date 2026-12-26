using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The Golden Ace count room. As a high roller: lose money loudly while your partner lifts a key card. As the cleaner: the
    /// badge works, the cameras loop, and the guard in the corridor had better not see what's in the bucket. Through the roof:
    /// down a rope after two in the morning, between the red beams, and back up before anybody looks.
    public partial class Life
    {
        Workplace aceSet; bool aceDoor, aceLift, aceDown, aceCard; float aceSwing, aceClimb, aceFrom, aceBeam; int aceHands; bool aceRang; JewelPerson aceGuard;
        Workplace AceIn => bizIn == "casino" && ShopIn != null && bizRooms.TryGetValue("casino", out var w) && w == ShopIn ? w : null;
        Workplace aceRoom;
        /// Behind the staff door.
        bool AceBack(Workplace w, Vector3 p) => p.z > w.P0(0, 0, Workplace.AceWall).z;

        ScorePlan AcePlan() => new ScorePlan
        {
            Place = "The Golden Ace", Job = "the count room job", From = "The bartender",
            Tip = "Friday night the Golden Ace counts two hundred thousand in a back room with a glass table. One staff door, one guard in the corridor, and a skylight somebody forgot about. That's all I know, and I don't know it.",
            CaseHint = "Case it first: the front, the staff door by the bar, the card reader next to it, the pit boss who carries the card, and the high-limit table.", TalkTold = "a casino's back room",
            Shots = new[] { "The front", "The staff door", "The card reader", "The pit boss", "The high-limit table" }, Gear = new[] { 12000, 7500, 11000 }, WayName = new[] { "High roller", "Cleaner", "The roof" }, WayArt = new[] { "crown", "broom", "parachute" },
            GearWhat = new[] { "a tuxedo, a watch and a fake name with good credit", "two coveralls, a bucket with a false bottom and a badge that beeps", "sixty feet of rope, two harnesses and a glass cutter" },
            With = new[] { ScoreHand.Job.Face, ScoreHand.Job.Hacker, ScoreHand.Job.Muscle }, When = new[] { "any evening after six", "any time before six in the evening", "between two and five in the morning" },
            Opener = new[] { "Lose big, lose loud. I only need three hands.", "Nobody looks at a mop. Head for the staff door by the bar.", "Meet me at the wall. I'll hold the rope." },
            Time = way => way == 0 ? Save.minute >= 18 * 60 : way == 1 ? Save.minute >= 6 * 60 && Save.minute < 18 * 60 : Save.minute >= 2 * 60 && Save.minute < 5 * 60, Front = () => Town.Site("casino").Stand, Wait = AceCurb, Start = _ => Town.Site("casino").Stand,
            Snoop = () => AceIn != null, Around = () => AceIn != null || Flat(You.transform.position - Town.Site("casino").Stand).magnitude < 50, Spot = AceShot, CanSee = (n, eye) => n == 0 == (AceIn == null), Model = AceModel,
        };

        Vector3? aceCurb; float aceYaw; Vector3 AceCurb() { if (aceCurb == null) aceCurb = CurbBy(Town.Site("casino").Stand, out aceYaw); BigScores[2].WaitYaw = aceYaw; return aceCurb.Value; }

        (Vector3 at, float reach) AceShot(int n)
        {
            var w = AceIn; if (n == 0) return (Town.Site("casino").Door + Vector3.up * 4, 40); if (w == null) return (Vector3.zero, 0);
            return n == 1 ? (w.P0(Workplace.AceDoorX, 1.4f, Workplace.AceWall), 10) : n == 2 ? (w.CardAt, 3.4f) : n == 3 ? ((w.People.TryGetValue("boss", out var b) ? b.transform.position : w.P0(4, 0, 4)) + Vector3.up * 1.4f, 7) : (w.P0(24.8f, 1.0f, 16.4f), 9);
        }

        void AceRoomTick()
        {
            var w = AceIn; if (w == null) { aceRoom = null; aceGuard = null; if (!ScoreOn) aceSwing = 0; return; }
            if (aceRoom != w)
            {
                aceRoom = w; bool full = Save.day - Score(2).doneDay >= 7 || Score(2).doneDay > Save.day; foreach (var l in w.Loots) { l.Gone = !full; if (l.Thing != null) l.Thing.SetActive(full); } aceSwing = 0; aceGuard = w.People.TryGetValue("backguard", out var g) ? new JewelPerson { Body = g, Role = "guard", Pause = 2, Leg = 1, Yaw = 90 } : null;
            }
            // It's your casino, or you're holding the card. Everybody else stays on the carpet.
            var me = You.transform.position; bool mine = OwnCasino && !ScoreOn || ScoreOn && sc == 2 && aceDoor; bool open = mine && Flat(me - w.P0(Workplace.AceDoorX, 0, Workplace.AceWall)).magnitude < 1.9f; float was = aceSwing; aceSwing = Mathf.MoveTowards(aceSwing, open ? 1 : 0, Time.deltaTime * 3); if (was == 0 && aceSwing > 0) Sfx("ui_confirmation_002", 0.3f); if (was != aceSwing) w.SetStaffDoor(aceSwing);
            if (aceGuard?.Body != null && aceGuard.Body.gameObject.activeSelf && !jobAlarm) GuardWalk(Time.deltaTime, AceRound(w), 1.1f, aceGuard);
        }
        Vector3[] aceRound; Workplace aceRoundOf;
        Vector3[] AceRound(Workplace w) { if (aceRoundOf != w) { aceRoundOf = w; aceRound = new[] { w.P0(8.6f, 0, 21.4f), w.P0(16.5f, 0, 21.4f), w.P0(16.5f, 0, 24.0f), w.P0(10.4f, 0, 24.0f), w.P0(10.4f, 0, 26.9f), w.P0(10.4f, 0, 24.0f), w.P0(16.5f, 0, 24.0f), w.P0(16.5f, 0, 21.4f), w.P0(19.0f, 0, 21.4f) }; } return aceRound; }

        void AceTick(float dt, Vector3 me, bool inside)
        {
            var w = AceIn;
            if (!inside)
            {
                if (job != JobPhase.Out && jobBag == 0) aceSet = null; if (jobWay != 2 || job == JobPhase.Out || aceSet != null) return; if (Flat(me - Town.Site("casino").Stand).magnitude > 3.2f) return;
                // Up the wall, over the roof and down through the glass.
                JobButton("parachute", () => { if (AceIn != null) return; Mask(true); aceDown = true; Sfx("glass_break", 0.35f); EnterBiz("casino"); }, 0, Hud.Gold); return;
            }
            if (aceSet != w) SetTheAce(w); if (aceDown) { RopeDown(dt, w); return; } if (aceLift) { RopeUp(dt, w); return; }
            bool back = AceBack(w, me); if (jobAlarm && !aceRang) AceRings(me, w);
            if (jobWay == 0) HighRoller(me, w); else if (jobWay == 1) Cleaner(dt, me, w); else Beams(dt, me, w);
            // The guard and the cameras.
            if (!jobAlarm && back && jobWay != 2 && aceGuard?.Body != null && Sees(aceGuard.Body, me, dt * (jobWay == 1 && !(scoreHeld || jobHeld) ? 0 : 1), me.z > w.P0(0, 0, Workplace.AceCount).z == aceGuard.Body.transform.position.z > w.P0(0, 0, Workplace.AceCount).z)) { NpcLine(aceGuard.Body, "Hey. Hey! Put that down!", 2.5f); Alarm(55); }
            if (jobBlind > 0 && !jobAlarm) { jobBlind -= dt; BankNote((jobWay == 0 ? "CARD MISSED IN  " : "CAMERAS LOOPED  ") + (int)jobBlind / 60 + ":" + ((int)jobBlind % 60).ToString("00"), jobBlind < 15 ? Hud.Coral : Hud.Gold); if (jobBlind <= 0) { BankNote("", Color.white); if (back) { NpcLine(crewPartner, jobWay == 0 ? "She's looking for her card. Move!" : "Loop's over. They can see you!", 3); Alarm(55); } } }
            if (!jobButtonUp && back) LootTick(dt, me, w, true, false);
            if (jobWay == 2 && !jobButtonUp && Flat(me - w.RopeAt).magnitude < 1.3f && jobBag > 0) JobButton("parachute", () => { aceLift = true; aceClimb = 0; }, 0, Hud.Mint);
        }

        void SetTheAce(Workplace w)
        {
            aceRang = false; aceSet = w; aceDoor = aceLift = aceCard = false; aceHands = 0; jobBlind = 0; jobSeen = 0; jobHold = 0; bankMay = 99; aceBeam = 0; aceClimb = 0;
            if (jobWay == 1) { aceDoor = true; if (crewPartner != null && crewPartner.transform.Find("Cleaning cart") == null) CleaningCart(crewPartner.transform); HandsOf(crewPartner).Set(PocketPet.Gesture.Kind.Push); }
            if (jobWay == 2) { foreach (var id in new[] { "counter1", "counter2", "backguard" }) if (w.People.TryGetValue(id, out var p)) p.gameObject.SetActive(false); if (aceGuard != null) aceGuard = null; w.Skylight.gameObject.SetActive(true); foreach (var b in w.Beams) b.gameObject.SetActive(true); if (crewPartner != null) crewPartner.gameObject.SetActive(false); }
        }

        /// The bell goes: the counters put their hands up, the floor ducks or runs, and whoever has a radio comes looking.
        void AceRings(Vector3 me, Workplace w)
        {
            aceRang = true; BankNote("", Color.white); jobBlind = 0; Mask(true); if (crewPartner != null) { var cart = crewPartner.transform.Find("Cleaning cart"); if (cart != null) cart.SetParent(w.StaffDoor.parent, true); HandsOf(crewPartner).Set(PocketPet.Gesture.Kind.None); NpcLine(crewPartner, "That's the bell! One more armful and we're gone!", 3); }
            foreach (var kv in w.People)
            {
                var p = kv.Value; if (p == null || !p.gameObject.activeSelf) continue; HandsOf(p).Set(PocketPet.Gesture.Kind.None); p.LookAt = null;
                if (kv.Key.StartsWith("counter") || kv.Key == "backguard") { WoundPose.On(p).Arms = WoundPose.Hands.Up; p.Play("idle", false, true); } else Scared.Start(p, kv.Key.Length % 3 == 0 ? Scared.Doing.Freeze : Scared.Doing.Hide, me, p.transform.position, 400);
            }
        }

        /// A real one: yellow wringer bucket, a mop standing in it, a bag of rubbish, bottles and a stack of towels.
        static void CleaningCart(Transform who)
        {
            Material C(string h, float g = 0.2f) => Shapes.Mat(Shapes.Hex(h), g); var grey = C("#5A6068", 0.35f); var yellow = C("#E9B824", 0.4f); var black = C("#1B1D21", 0.4f); var white = C("#ECE9E0"); var blue = C("#2F6FB0", 0.6f); var steel = C("#B4BAC0", 0.7f); var k = new Kit { Chart = true };
            k.Box(grey, new Vector3(0, 0.2f, 0), new Vector3(0.5f, 0.05f, 0.95f)); k.Box(grey, new Vector3(0, 0.62f, -0.12f), new Vector3(0.48f, 0.03f, 0.46f)); foreach (float x in new[] { -0.23f, 0.23f }) { foreach (float z in new[] { -0.34f, 0.1f }) k.Tube(steel, new Vector3(x, 0.2f, z), new Vector3(x, 0.98f, z), 0.013f, 10); foreach (float z in new[] { -0.4f, 0.4f }) { k.Tube(black, new Vector3(x - 0.018f, 0.075f, z), new Vector3(x + 0.018f, 0.075f, z), 0.075f, 18); k.Tube(steel, new Vector3(x, 0.09f, z), new Vector3(x, 0.19f, z), 0.012f, 8); } }
            k.Tube(steel, new Vector3(-0.23f, 0.98f, -0.34f), new Vector3(0.23f, 0.98f, -0.34f), 0.016f, 12); foreach (float x in new[] { -0.23f, 0.23f }) k.Tube(steel, new Vector3(x, 0.98f, -0.34f), new Vector3(x, 0.98f, 0.1f), 0.013f, 10);
            // The bucket, the wringer and the mop.
            k.Tube(yellow, new Vector3(0, 0.23f, 0.3f), new Vector3(0, 0.55f, 0.3f), 0.15f, 28, false, 0.185f); k.Tube(C("#6C7F86", 0.9f), new Vector3(0, 0.44f, 0.3f), new Vector3(0, 0.45f, 0.3f), 0.168f, 24); k.Box(yellow, new Vector3(0, 0.6f, 0.2f), new Vector3(0.24f, 0.14f, 0.1f)); k.Tube(steel, new Vector3(0.13f, 0.62f, 0.2f), new Vector3(0.2f, 0.86f, 0.12f), 0.01f, 8); k.Tube(C("#C79A5B"), new Vector3(0.02f, 0.5f, 0.32f), new Vector3(0.12f, 1.62f, 0.2f), 0.012f, 10); for (int i = 0; i < 14; i++) { float a = i * Mathf.PI / 7; k.Tube(white, new Vector3(0.02f, 0.6f, 0.32f), new Vector3(0.02f + Mathf.Cos(a) * 0.1f, 0.44f, 0.32f + Mathf.Sin(a) * 0.1f), 0.012f, 6); }
            // Rubbish bag on its ring, bottles, towels, a wet-floor sign.
            k.Dome(black, new Vector3(0, 0.23f, -0.12f), 0.2f, 0.36f, 18, 6); for (int i = 0; i < 4; i++) { float x = -0.17f + i * 0.085f; var m = i % 2 == 0 ? blue : C("#4CB48C", 0.6f); k.Tube(m, new Vector3(x, 0.635f, 0.04f), new Vector3(x, 0.78f, 0.04f), 0.032f, 16); k.Tube(white, new Vector3(x, 0.78f, 0.04f), new Vector3(x, 0.83f, 0.04f), 0.013f, 10); k.Box(white, new Vector3(x, 0.84f, 0.055f), new Vector3(0.022f, 0.03f, 0.06f)); }
            for (int i = 0; i < 6; i++) k.Box(i % 2 == 0 ? white : C("#D8E3EA"), new Vector3(-0.03f, 0.65f + i * 0.028f, -0.2f), new Vector3(0.34f, 0.026f, 0.22f), 0, 0.01f); k.Box(yellow, new Vector3(0.262f, 0.55f, -0.1f), new Vector3(0.02f, 0.6f, 0.3f)); k.Box(black, new Vector3(0.274f, 0.62f, -0.1f), new Vector3(0.004f, 0.16f, 0.12f));
            var cart = k.Build(who, "Cleaning cart").transform; cart.localPosition = new Vector3(0, 0, 0.78f); cart.localRotation = Quaternion.identity;
        }

        /// In somebody's eyes, with nothing in between. It takes them a moment to believe it.
        bool Sees(Avatar who, Vector3 me, float dt, bool sameRoom, float reach = 9)
        {
            var t = who.transform; var to = Flat(me - t.position); float d = to.magnitude; bool sees = sameRoom && (d < reach && Vector3.Angle(t.forward, to) < 34 || d < 1); jobSeen = Mathf.Max(0, jobSeen + (sees ? dt * (d < 4 ? 2 : 1) : -Time.deltaTime * 0.6f)); if (sees && dt > 0 && jobSeen < dt * 3) Hud.Say("He's looking your way.", Hud.Coral, 1); return jobSeen > 1.2f;
        }

        // ---------- The high roller ----------

        void HighRoller(Vector3 me, Workplace w)
        {
            if (aceCard || jobAlarm) return; var table = w.P0(24.8f, 0, 14.2f); if (Flat(me - table).magnitude > 1.9f) return;
            JobButton("money-with-wings", () =>
            {
                if (jobTalking) return; int bet = 5000; if (!CanBuy(Save, bet)) { Toast("You need $5,000 a hand to look the part.", true); return; }
                jobTalking = true; aceHands++; bool win = UnityEngine.Random.value < 0.42f; You.Look.Play("pickup", true); Sfx("jingle_money", 0.4f); if (win) Won(bet, "High limit"); else { Spend(bet, "High limit"); Save.casinoLost += bet; } Hud.Say(win ? "+$5,000" : "-$5,000", win ? Hud.Mint : Hud.Coral, 1.6f); StartCoroutine(Next());
                System.Collections.IEnumerator Next()
                {
                    yield return new WaitForSeconds(2.2f); jobTalking = false; if (!ScoreOn || AceIn == null) yield break; if (aceHands < 3) { NpcLine(crewPartner, Pick3("Everyone's looking at you. Perfect.", "Louder. Groan a little.", "She's coming over. Again."), 2.4f); yield break; }
                    aceCard = aceDoor = true; jobBlind = (HasShot(3) ? 110 : 75) + 30 * Hand1.Skill; NpcLine(crewPartner, "Got the card. Staff door, by the bar. She'll miss it soon.", 4);
                }
            }, aceHands / 3f, Hud.Gold);
        }

        // ---------- The cleaner ----------

        void Cleaner(float dt, Vector3 me, Workplace w)
        {
            if (!aceCard && AceBack(w, me)) { aceCard = true; jobBlind = (HasShot(2) ? 90 : 55) + 80 * Hand1.Skill; NpcLine(crewPartner, "Cameras are watching last night. Only fill the bucket when he isn't looking.", 4.5f); }
        }

        // ---------- The roof ----------

        void RopeDown(float dt, Workplace w)
        {
            aceClimb += dt / 3.6f; float h = Mathf.Lerp(w.Skin.H - 0.6f, 0, Mathf.SmoothStep(0, 1, aceClimb)); if (aceClimb < 0.05f) { You.ResetAll(); You.Place(w.RopeAt, 180); if (crewPartner != null) crewPartner.gameObject.SetActive(false); } OnRope(w, h);
            if (aceClimb >= 1) { aceDown = false; aceClimb = 0; You.transform.position = w.RopeAt; WoundPose.Off(You.Look); NpcLineHidden("Beams are on a sweep. Step through behind them."); }
        }
        void OnRope(Workplace w, float h) { You.transform.position = w.RopeAt + new Vector3(0, h, -0.12f); You.transform.rotation = Quaternion.Euler(0, 180 + Mathf.Sin(Time.time * 1.3f) * 14, 0); WoundPose.On(You.Look).Arms = WoundPose.Hands.Up; You.Look.Play("idle", false, true); }
        void NpcLineHidden(string s) => Hud.Say(Hand1.Name + ": " + s, Hud.Gold, 3.5f);

        void RopeUp(float dt, Workplace w)
        {
            aceClimb += dt / 4.2f; OnRope(w, Mathf.Lerp(0, w.Skin.H - 0.6f, aceClimb)); if (aceClimb < 1) return; aceLift = false; WoundPose.Off(You.Look); w.Skylight.gameObject.SetActive(false); You.ResetAll(); LeaveBiz(); You.Place(AceCurb() + Quaternion.Euler(0, aceYaw, 0) * new Vector3(4.5f, 0, -3), aceYaw); if (crewPartner != null) crewPartner.gameObject.SetActive(true);
        }

        /// Three red curtains sweep the room. Knowing the room from the pictures makes them slower to surprise you.
        void Beams(float dt, Vector3 me, Workplace w)
        {
            if (jobAlarm) { foreach (var b in w.Beams) if (b.gameObject.activeSelf) b.gameObject.SetActive(false); return; }
            aceBeam += dt * (0.42f + 0.1f * (5 - Bits(SC.photos))); float z0 = w.P0(0, 0, 0).z, z = me.z - z0;
            for (int i = 0; i < 3; i++) { float at = 25.6f + Mathf.Sin(aceBeam + i * 2.09f) * 2.35f; bool on = Mathf.Repeat(aceBeam * 0.5f + i / 3f, 1) < 0.72f; var b = w.Beams[i]; if (b.gameObject.activeSelf != on) b.gameObject.SetActive(on); var p = b.position; p.z = z0 + at; b.position = p; if (on && Mathf.Abs(z - at) < 0.17f && z < 26.6f) { Hud.Say("You broke a beam.", Hud.Coral, 2); Alarm(40); return; } }
        }

        // ---------- The model ----------

        void AceModel(ScoreSave s, Transform root)
        {
            var k = new Kit { Chart = true }; Material C(string h, float g = 0.1f) => Shapes.Mat(Shapes.Hex(h), g); var card = C("#D9C7A2"); var cut = C("#BFA97F"); var glass = C("#9FD3E0", 0.6f); var felt = C("#2F7A50"); var gold = C("#E2BE68", 0.6f); var carpet = C("#7A2A34"); const float q = 0.72f;
            Vector3 At(float x, float y, float z) => OnTable(x * q + 3, y, z * q - 1); void B(Material m, float x0, float x1, float y0, float y1, float z0, float z1) { var a = At(x0, y0, z0); var b = At(x1, y1, z1); k.Box(m, (a + b) / 2, b - a, 0, 0.5f, true, true); }
            B(C("#E9E2D0"), -13, 36, -0.1f, 0, -3, 30); B(carpet, 0, 28, 0, 0.05f, 0, 20); const float H = 1.7f, T = 0.35f; B(card, 0, 26, 0, H, 0, T); B(card, 0, T, 0, H, T, 29); B(card, 27.65f, 28, 0, H, T, 29); B(card, 0, 28, 0, H, 28.65f, 29); B(cut, 0, 11.7f, 0, H, 20, 20.4f); B(cut, 13.3f, 28, 0, H, 20, 20.4f); B(cut, 7, 15.7f, 0, H, 22.7f, 23); B(cut, 17.3f, 20, 0, H, 22.7f, 23); B(cut, 0, 7, 0, H, 20.4f, 28.7f); B(cut, 20, 27.7f, 0, H, 20.4f, 28.7f);
            for (int b = 0; b < 2; b++) for (int i = 0; i < 6; i++) B(i % 2 == 0 ? gold : cut, 5.6f + i * 1.15f, 6.5f + i * 1.15f, 0, 1.4f, 5.2f + b * 3, 6 + b * 3); k.Cyl(felt, At(20, 0, 5.6f), 1.2f * q * Mini, 0.8f * Mini, 18); B(felt, 18.1f, 21.9f, 0, 0.8f, 11.9f, 13.3f); k.Cyl(felt, At(9.5f, 0, 15), 1.2f * q * Mini, 0.8f * Mini, 18); k.Cyl(felt, At(24.8f, 0, 16.4f), 1.1f * q * Mini, 0.8f * Mini, 18); B(cut, 14, 20, 0, 1, 18, 18.8f); B(glass, 11.7f, 15.3f, 0, 0.8f, 25, 26.2f); for (int i = 0; i < 3; i++) B(cut, 9.5f + i * 2.8f, 11.7f + i * 2.8f, 0, 1.6f, 28.1f, 28.6f); B(glass, 8.9f, 10.3f, 2.0f, 2.06f, 26.5f, 27.9f);
            void Pawn(float x, float z, string hex) { var m = C(hex, 0.5f); k.Cyl(m, At(x, 0.05f, z), 0.021f, 0.011f, 16); k.Tube(m, At(x, 0.2f, z), At(x, 1.1f, z), 0.014f, 14, true, 0.008f); k.Dome(m, At(x, 1.0f, z), 0.014f, 0.026f, 12, 5); } Pawn(4, 4, "#22262E"); if (s.approach != 2) { Pawn(16.5f, 21.4f, "#22262E"); Pawn(12.4f, 26.9f, "#E9E2D0"); Pawn(14.7f, 26.9f, "#E9E2D0"); } Pawn(1.5f, -1.6f, "#B23A34"); Pawn(3.2f, -1.8f, "#B23A34");
            if (s.approach >= 0)
            {
                var glow = Shapes.Glow(Shapes.Hex(s.approach == 0 ? "#FFC94A" : s.approach == 1 ? "#5AB8FF" : "#FF5A4A")); var gk = new Kit(); var way = s.approach == 0 ? new[] { (2.2f, -1f), (2.2f, 2.5f), (15, 3), (23, 13.5f), (12.5f, 17), (12.5f, 21.4f), (16.5f, 21.4f), (16.5f, 24.2f) } : s.approach == 1 ? new[] { (2.2f, -1f), (2.2f, 11), (12.5f, 17), (12.5f, 21.4f), (16.5f, 21.4f), (16.5f, 24.2f), (11, 24.2f) } : new[] { (9.6f, 27.2f), (11, 26.8f), (16, 27.4f) };
                if (s.approach == 2) gk.Tube(glow, At(9.6f, 4.5f, 27.2f), At(9.6f, 0.3f, 27.2f), 0.005f, 6); for (int i = 0; i + 1 < way.Length; i++) { gk.Tube(glow, At(way[i].Item1, 0.25f, way[i].Item2), At(way[i + 1].Item1, 0.25f, way[i + 1].Item2), 0.006f, 6); gk.Dome(glow, At(way[i + 1].Item1, 0.2f, way[i + 1].Item2), 0.011f, 0.014f, 8, 3); } ModelOwns(gk.Build(root, "The way", false));
            }
            ModelOwns(k.Build(root, "Model")); (float, float, float) M(float x, float y, float z) => (x * q + 3, y, z * q - 1); PinShots(root, new[] { M(14, 1.7f, 0.2f), M(12.5f, 1.2f, 20), M(13.4f, 1.6f, 20), M(4, 1.5f, 4), M(24.8f, 0.9f, 16.4f) });
        }
    }
}
