using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The Fontana gala: seven paintings, a jeweled egg and one night a year when half of Aurelia dances ten meters from all of it.
    /// Whoever you love comes with you, on your arm. Masquerade: gold masks, and nobody moves. Lights out: one of you at the fuse
    /// box, the other in the gallery with a knife and forty-five seconds. The swap: waltz past the captain, lift his key, and leave
    /// four copies hanging where the real ones were.
    public partial class Life
    {
        Workplace galaRoom, galaSet; float galaLeft, galaSwing, galaDark, galaDarkAll, galaTalk, galaCheck, galaDraw, galaDance, galaTurn, galaSpin, galaStep; bool galaGate, galaKey, galaMasked, galaWarned, galaWithTownie, galaHeld; JewelPerson galaGuard; AudioSource galaMusic; Light galaTorch; readonly List<(Light l, float full)> galaLights = new List<(Light, float)>(); readonly List<Transform> galaMasks = new List<Transform>();
        internal bool GalaHours => Save.minute >= 19 * 60 || Save.minute < 60;
        Workplace GalaIn => galaRoom != null && ShopIn == galaRoom ? galaRoom : null;
        static Abroad.Land Italia => Abroad.Lands.Find(l => l.Id == "italy");
        static Vector3 GalaDoor => Aurelia.GalaStand(Italia);
        /// Who you'd take: your partner, or whoever you're seeing.
        Townie GalaDate => townies.Find(t => t.B.partner) ?? townies.Find(t => t.B.dating);
        bool InGallery(Vector3 p) => GalaIn != null && p.x > galaRoom.P0(Workplace.GalaWall, 0, 0).x;

        ScorePlan GalaPlan() => new ScorePlan
        {
            Land = "italy", Place = "The Fontana gala", Job = "the gala job", From = "The bartender",
            Tip = "You own a good suit? The Fontanas open their palazzo in Aurelia every winter evening, black tie, and hang La Sognatrice where everybody can see her. One gilded gate. One captain with one key. And take somebody you love. Nobody looks twice at two people in love.",
            CaseHint = "Case it first. Fly to Aurelia and go in after seven: the palazzo, La Sognatrice, Captain Moretti, the fuse box and the Contessa.", TalkTold = "a painting",
            Shots = new[] { "The palazzo", "La Sognatrice", "Captain Moretti", "The fuse box", "The Contessa" }, Gear = new[] { 12000, 16000, 24000 }, WayName = new[] { "Masquerade", "Lights out", "The swap" }, WayArt = new[] { "joker", "light-bulb", "artist-palette" },
            GearWhat = new[] { "two gold Venetian masks, a canvas knife and two poster tubes", "insulated gloves, a canvas knife and evening clothes for two", "evening clothes for two and four very good forgeries" },
            With = new[] { ScoreHand.Job.Muscle, ScoreHand.Job.Hacker, ScoreHand.Job.Face }, When = new[] { "after eight in the evening", "after eight in the evening", "after eight in the evening" },
            Opener = new[] { "Do I look all right? Good. Masks on inside, not before.", "I've never cut the lights at a party before. Show me which box.", "You'd better be able to waltz." },
            Time = way => Save.minute >= 20 * 60, Front = () => GalaDoor, Wait = GalaCurb, Start = _ => GalaDoor,
            Snoop = () => GalaIn != null, Around = () => GalaIn != null || Abroad.Here?.Id == "italy" && ShopIn == null && Flat(You.transform.position - GalaDoor).magnitude < 60, Spot = GalaShot, CanSee = (n, eye) => n == 0 == (GalaIn == null), Model = GalaModel,
        };

        Vector3? galaCurb; float galaYaw; Vector3 GalaCurb() { if (galaCurb == null) { if (LandHere?.Id != "italy") return GalaDoor; galaCurb = CurbBy(Italia.W(-214, 0, 436), out galaYaw); } BigScores[5].WaitYaw = galaYaw; return galaCurb.Value; }

        (Vector3 at, float reach) GalaShot(int n)
        {
            var w = GalaIn; if (n == 0) return (GalaDoor + new Vector3(0, 4.2f, 2), 40); if (w == null) return (Vector3.zero, 0); Vector3 Who(string id) => (w.People.TryGetValue(id, out var a) && a != null ? a.transform.position : w.Center) + Vector3.up * 1.45f;
            return n == 1 ? (w.DreamerAt, 11) : n == 2 ? (Who("captain"), 7) : n == 3 ? (w.FuseAt, 5) : (Who("contessa"), 6);
        }

        // ---------- Going in and coming out ----------

        internal void EnterGala()
        {
            galaRoom ??= NewGala(false); StepOver(galaRoom, 1.5f, 2.2f, 90); MochiAway = true; if (Save.First("gala")) Toast("The winter gala. Champagne on the right, dancing in the middle, and seven paintings behind the gate.");
        }

        Workplace NewGala(bool steps)
        {
            var w = Workplace.Build(transform, "gala", new Vector3(900, 0, 150), steps); return w;
        }

        internal void LeaveGala()
        {
            ShopIn = null; galaHeld = false; GalaLight(1); You.ResetAll(); You.Grid = null; var at = GalaDoor; You.Place(at + Vector3.back * 0.4f, 180); Rig.Mode = CameraRig.View.Overview; Rig.Bounds = Town.CamBounds; Rig.Focus = at; Rig.Yaw = 0; Rig.Pitch = 42; Rig.Distance = 22; Rig.FollowTarget = You.transform; Rig.Snap(); if (galaMusic != null) galaMusic.Pause(); Sfx("ui_close_002", 0.4f);
        }

        void GalaRoomTick()
        {
            var w = GalaIn; bool on = ScoreOn && sc == 5;
            if (w == null)
            {
                if (galaRoom != null) Stale(ref galaRoom, ref galaLeft); if (galaRoom == null) { galaLights.Clear(); galaSet = null; }
                // Put together as you walk up to it, a little each frame.
                if (Abroad.Here?.Id == "italy" && ShopIn == null && GalaHours && Flat(MePos - GalaDoor).magnitude < 26) { galaLeft = 0; galaRoom ??= NewGala(true); if (galaRoom.Unfinished) { var clock = System.Diagnostics.Stopwatch.StartNew(); do galaRoom.BuildSome(); while (galaRoom.Unfinished && clock.Elapsed.TotalMilliseconds < 3); } }
                return;
            }
            float dt = Time.deltaTime; if (galaSet != w) DressGala(w, on);
            // The paintings stay behind the gate. During the job it's up to you.
            bool open = on && galaGate && (galaDark > 0 && jobWay == 1 || Flat(You.transform.position - w.GalaGateAt).magnitude < 2.6f || galaSwing > 0.5f && InGallery(You.transform.position)); float was = galaSwing; galaSwing = Mathf.MoveTowards(galaSwing, open ? 1 : 0, dt * 1.6f); if (was == 0 && galaSwing > 0) Sfx("lock_open", 0.7f); if (was != galaSwing) w.SetGalaGate(galaSwing);
            bool calm = !(on && jobAlarm) && galaDark <= 0; if (galaMusic != null) { galaMusic.volume = Mathf.MoveTowards(galaMusic.volume, calm ? 0.34f : 0, dt * (calm ? 0.2f : 2)); if (!galaMusic.isPlaying && calm) galaMusic.Play(); }
            Waltzers(w, dt, calm); if (!on && galaGuard != null) GuardWalk(dt, GalaRound(w), 0.9f, galaGuard);
        }

        void DressGala(Workplace w, bool on)
        {
            galaSet = w; galaSwing = 0; w.SetGalaGate(0); if (!w.Exit.Acts.Exists(a => a.Name == "Leave")) w.Exit.Add(new Act { Name = "Leave", Minutes = 0, OnDone = l => l.LeaveGala() });
            bool full = Save.day - Score(5).doneDay >= 7 || Score(5).doneDay > Save.day; foreach (var l in w.Loots) { l.Gone = !full; if (l.Thing != null) l.Thing.SetActive(full); } galaLights.Clear(); foreach (var l in w.GetComponentsInChildren<Light>()) galaLights.Add((l, l.intensity));
            galaGuard = w.People.TryGetValue("gallery", out var g) ? new JewelPerson { Body = g, Role = "guard", Pause = 3, Leg = 1, Yaw = 90 } : null; if (g != null) g.AutoLook = false;
            if (galaMusic == null) { var clip = Resources.Load<AudioClip>("PocketPet/Radio/waltz"); if (clip != null) { galaMusic = new GameObject("Gala trio").AddComponent<AudioSource>(); galaMusic.transform.SetParent(transform, false); galaMusic.clip = clip; galaMusic.loop = true; galaMusic.spatialBlend = 0; galaMusic.volume = 0; } }
            if (galaMusic != null) galaMusic.Play(); if (w.People.TryGetValue("contessa", out var c)) NpcLine(c, on ? "What a beautiful couple. Enjoy the evening, both of you." : "Buonasera! Welcome to my little house.", 3.4f);
        }

        /// Three couples turning, and turning round the floor. When something happens, they stop and stare.
        void Waltzers(Workplace w, float dt, bool dancing)
        {
            if (dancing) { galaTurn += dt * 0.27f; galaSpin += dt * 1.5f; } var c = w.P0(Workplace.GalaFloor.x, 0, Workplace.GalaFloor.z);
            for (int i = 0; i < 3; i++)
            {
                if (!w.People.TryGetValue("danceA" + i, out var a) || !w.People.TryGetValue("danceB" + i, out var b) || a == null || b == null || !a.gameObject.activeSelf || Scared.On(a) || Scared.On(b)) continue; float o = galaTurn + i * Mathf.PI * 2 / 3; var mid = c + new Vector3(Mathf.Cos(o), 0, Mathf.Sin(o)) * 3.5f; Pair(a, b, mid, galaSpin * (1 + i * 0.04f) + i, dancing, galaSpin * 2 + i);
            }
        }

        /// Two people in a waltz hold, one of them leading.
        void Pair(Avatar lead, Avatar follow, Vector3 mid, float turn, bool dancing, float beat)
        {
            var f = new Vector3(Mathf.Sin(turn), 0, Mathf.Cos(turn)); var side = Vector3.Cross(f, Vector3.up); float rise = dancing ? Mathf.Abs(Mathf.Sin(beat)) * 0.018f : 0; lead.transform.SetPositionAndRotation(mid - f * 0.25f + side * 0.05f + Vector3.up * rise, Quaternion.LookRotation(f)); follow.transform.SetPositionAndRotation(mid + f * 0.25f - side * 0.05f + Vector3.up * rise, Quaternion.LookRotation(-f)); var hand = mid + side * 0.5f + Vector3.up * (1.33f + rise);
            foreach (var (who, kind) in new[] { (lead, PocketPet.Gesture.Kind.HoldLeft), (follow, PocketPet.Gesture.Kind.HoldRight) }) { var g = HandsOf(who); if (g.Now != kind) g.Set(kind, hand); g.At = hand; who.Play(dancing ? "walk" : "idle", false, true); who.LookAt = dancing ? (who == lead ? follow : lead).transform.position + Vector3.up * 1.6f : (Vector3?)null; }
        }

        // ---------- On your arm ----------

        /// The one you love, dressed for it. If there's nobody, the crew's second hand cleans up nicely.
        Avatar SpawnDate(Transform root)
        {
            var t = GalaDate; galaWithTownie = t != null; if (t != null) return Avatar.Spawn(root, t.P.Model.Contains("Female") ? "Suit_Female" : "Suit_Male", t.P.Skin, t.P.Hair, t.P.Model.Contains("Female") ? 9 : 1, t.P.Model.Contains("Female") ? 9 : 1, t.P.First);
            bool her = Hand1.Body.Contains("Female"); return Avatar.Spawn(root, her ? "Suit_Female" : "Suit_Male", Hand1.Skin, Hand1.Hair, her ? 9 : 1, her ? 9 : 1, Hand1.Name);
        }

        /// The crew's second hand, in your ear, when your date has your arm.
        void GalaEar(string line) { if (galaWithTownie) Hud.Say(Hand1.Name + ", in your ear: " + line, Hud.Gold, 3.4f); else NpcLine(crewPartner, line, 3.4f); }

        /// Beside you with a hand in yours, wherever there's room for two.
        bool ArmInArm(float dt, Vector3 me)
        {
            if (partnerAt != null || jobAlarm || crewPartner == null || galaDance > 0) { DropHand(); return galaDance > 0; }
            var y = You.transform; var spot = me + y.right * 0.56f - y.forward * 0.06f; var g = GalaIn; bool room = g == null || g.Grid.Walkable(HouseGrid.ToCell(spot)) && !g.Grid.HasWall(HouseGrid.ToCell(me), HouseGrid.ToCell(spot)); var t = crewPartner.transform; var to = Flat(spot - t.position); float d = to.magnitude; if (!room || d > 2.6f || g == null && !Town.Walkable(spot)) { DropHand(); return false; }
            var p = t.position + to / Mathf.Max(d, 1e-4f) * Mathf.Min(d, Mathf.Max(1.2f, d * 7) * dt); p.y = g != null ? me.y : Town.GroundY(p.x, p.z, me.y); float went = Flat(p - t.position).magnitude; t.position = p; bool going = went > 0.5f * dt; t.rotation = Quaternion.RotateTowards(t.rotation, d > 0.5f ? Quaternion.LookRotation(to) : y.rotation, 420 * dt); crewPartner.Play(going ? went > 2.6f * dt ? "run" : "walk" : "idle", false, true); jobTrail.Clear(); jobTrail.Add(Flat(me));
            if (d < 0.35f && !(scoreHeld || jobHeld)) { var hand = (t.position + me) / 2 + Vector3.up * 0.8f; var a = HandsOf(You.Look); var b = HandsOf(crewPartner); if (a.Now != PocketPet.Gesture.Kind.HoldRight) a.Set(PocketPet.Gesture.Kind.HoldRight, hand); if (b.Now != PocketPet.Gesture.Kind.HoldLeft) b.Set(PocketPet.Gesture.Kind.HoldLeft, hand); a.At = b.At = hand; galaHeld = true; } else DropHand(); return true;
        }
        void DropHand() { if (!galaHeld) return; galaHeld = false; if (HandsOf(You.Look).Now == PocketPet.Gesture.Kind.HoldRight) HandsOf(You.Look).Set(PocketPet.Gesture.Kind.None); if (crewPartner != null && HandsOf(crewPartner).Now == PocketPet.Gesture.Kind.HoldLeft) HandsOf(crewPartner).Set(PocketPet.Gesture.Kind.None); }

        // ---------- The job ----------

        void GalaJob(float dt, Vector3 me, bool inside)
        {
            var w = GalaIn; if (!inside || w == null) { DarkOver(false); return; }
            if (galaSet != w) DressGala(w, true); if (!galaWarned) { galaWarned = true; bankMay = jobWay == 2 ? Hand1.Skill > 0.8f ? 4 : 3 : 99; jobSeen = 0; if (jobWay == 0) GalaEar("Van's running. Whenever you two are ready."); else if (jobWay == 1) GalaEar("Fuse box is in the far corner by the service door. " + (HasShot(3) ? "Your picture's perfect. Third switch." : "I don't know which switch. Try them all.")); else GalaEar("The captain carries the key on his left hip. Dance by him. Slowly."); }
            if (galaDance > 0) { GalaWaltz(dt, w); return; } Avatar cap = w.People.TryGetValue("captain", out var cp) ? cp : null; bool gallery = InGallery(me);
            if (galaDark > 0) GalaDarkness(dt, w, cap);
            // The guard inside walks his round, and he does look at people who shouldn't be there.
            if (!jobAlarm && galaGuard?.Body != null) { GuardWalk(dt, GalaRound(w), galaDark > 0 ? 0.7f : 0.95f, galaGuard); if (gallery && Sees(galaGuard.Body, me, dt * (galaDark > 0 ? 0.8f : 1), true)) { NpcLine(galaGuard.Body, galaDark > 0 ? "Who's there? Ladro! LADRO!" : "Signore? The gallery is closed. Signore! Captain!", 3); Alarm(50); GalaPanic(w); } }
            if (galaDraw > 0 && jobAlarm && (galaDraw -= dt) <= 0 && cap != null && cap.gameObject.activeSelf) { var at = cap.transform.position; NpcLine(crewPartner, "The captain's got a gun!", 2.5f); w.People.Remove("captain"); w.Folk.Remove(cap); Destroy(cap.gameObject); SpawnFoe(0, at, 4, 60, true, 1, 1, "Moretti"); }
            if (galaTalk > 0) { galaTalk -= dt; BankNote("HE'S STILL TALKING  " + (int)galaTalk / 60 + ":" + ((int)galaTalk % 60).ToString("00"), galaTalk < 15 ? Hud.Coral : Hud.Gold); if (galaTalk <= 0) { BankNote("", Color.white); partnerAt = null; partnerThere = false; if (gallery && !jobAlarm) { if (cap != null) NpcLine(cap, "One moment, my dear. Why is my gate open?", 3); Alarm(45); GalaPanic(w); } else if (cap != null) { galaGate = false; cap.transform.rotation = Quaternion.Euler(0, 270, 0); HandsOf(cap).Set(PocketPet.Gesture.Kind.Attention); } } }
            if (galaCheck > 0 && !jobAlarm && (galaCheck -= dt) <= 0) { if (cap != null) NpcLine(cap, "The Dreamer. Where is the Dreamer?!", 3); Alarm(40); GalaPanic(w); }

            float Near(Vector3 p) => Flat(me - p).magnitude; var floor = w.P0(Workplace.GalaFloor.x, 0, Workplace.GalaFloor.z);
            if (jobWay == 0)
            {
                if (!jobAlarm) { JobButton("joker", () => { GalaMasksOn(); Alarm(105 + (HasShot(0) ? 10 : 0) - 5 * Mathf.Min(4, SC.times)); GalaPanic(w); galaDraw = HasShot(2) || Hand1.Skill > 0.8f ? 0 : 24; NpcLine(crewPartner, "Nobody move! It's a robbery. A very well dressed one.", 3); }, 0, Hud.Coral); return; }
                if (!galaKey && cap != null && Near(cap.transform.position) < 1.7f) { if (HoldFor(dt, 0.9f, "key", null)) { galaKey = galaGate = true; Sfx("lock_open", 0.5f); Hud.Say("The captain's key.", Hud.Gold, 2); } return; }
                if (!galaKey && Near(w.GalaGateAt) < 2.2f && jobMaskAt == 0) { jobMaskAt = Time.time; NpcLine(crewPartner, "Locked! The captain's got the key!", 2.5f); }
            }
            else if (jobWay == 1)
            {
                if (partnerAt == null && !galaGate) { if (Near(w.FuseAt) < 2.6f) JobButton("high-voltage", () => { partnerAt = w.P0(1.55f, 0, 16.5f); partnerYaw = 270; partnerThere = false; NpcLine(crewPartner, "I'll stay with the box. Get over by the gate and give me a look.", 3.4f); }, 0, Hud.Gold); }
                else if (partnerAt != null && partnerThere && galaDark <= 0 && !galaGate && !jobAlarm) JobButton("light-bulb", () => GalaLightsOut(w), 0, Hud.Gold);
            }
            else if (!jobAlarm)
            {
                if (!galaKey) { if (Near(floor) < 5.4f) JobButton("mirror-ball", () => { DropHand(); galaDance = 0.01f; galaStep = 0; NpcLine(crewPartner, "One two three, one two three. Left at the piano.", 3); }, 0, Hud.Gold); }
                else if (galaTalk <= 0 && !galaGate && cap != null && Near(cap.transform.position) < 3.2f) JobButton("speech-balloon", () => { galaTalk = 85 + 45 * Hand1.Skill + (HasShot(2) ? 20 : 0); galaGate = true; var side = cap.transform.position + new Vector3(-1.0f, 0, -1.3f); partnerAt = side; partnerYaw = Quaternion.LookRotation(Flat(cap.transform.position - side)).eulerAngles.y; partnerThere = false; cap.transform.rotation = Quaternion.LookRotation(Flat(side - cap.transform.position)); HandsOf(cap).Set(PocketPet.Gesture.Kind.Talk); HandsOf(crewPartner).Set(PocketPet.Gesture.Kind.Talk); NpcLine(crewPartner, "Captain! Is it true you were in the navy? You must tell me everything.", 3.6f); }, 0, Hud.Gold);
            }
            if (jobButtonUp || !gallery || galaSwing < 0.4f && !InGallery(me)) return;
            // The egg's case opens to her birthday. If you never looked at the Contessa's brooch, you don't know it.
            var egg = w.Loots[w.Loots.Count - 1]; bool barred = !egg.Gone && (!HasShot(4) || jobWay == 2); if (barred) { if (Near(egg.From) < 1.6f) { if (!galaHint) { galaHint = true; Hud.Say(jobWay == 2 ? "No copy of the egg. Leave it." : "Four numbers. You never got a look at her brooch.", Hud.Coral, 2.6f); } return; } }
            LootTick(dt, me, w, true, false);
            if (jobWay == 2) foreach (var l in w.Loots) if (l.Gone && l.Thing != null && !l.Thing.activeSelf && l != egg) { l.Thing.SetActive(true); Hud.Say(bankMay > 0 ? "Even the cracks match. " + bankMay + (bankMay == 1 ? " copy left." : " copies left.") : "That was the last copy. Walk.", Hud.Gold, 2.4f); }
        }
        bool galaHint;

        static Vector3[] GalaRound(Workplace w) => new[] { w.P0(20, 0, 12), w.P0(23.9f, 0, 12.6f), w.P0(23.9f, 0, 17.6f), w.P0(19.8f, 0, 17.6f), w.P0(19.8f, 0, 10), w.P0(19.8f, 0, 2.6f), w.P0(23.9f, 0, 2.6f), w.P0(23.9f, 0, 7.4f), w.P0(20, 0, 8) };

        /// Everybody who came to dance, all at once.
        void GalaPanic(Workplace w)
        {
            var me = You.transform.position; foreach (var a in w.Folk) { if (a == null || !a.gameObject.activeSelf || Scared.On(a)) continue; if (a.TryGetComponent<PocketPet.Gesture>(out var g)) g.Clear(); bool guard = a == galaGuard?.Body || w.People.TryGetValue("captain", out var c) && c == a; if (guard) { if (jobWay == 0) { WoundPose.On(a).Arms = WoundPose.Hands.Up; a.Play("idle", false, true); } continue; } if (w.People.TryGetValue("piano", out var pi) && pi == a || w.People.TryGetValue("cello", out var ce) && ce == a) continue; Scared.Start(a, UnityEngine.Random.value < 0.4f ? Scared.Doing.Hide : Scared.Doing.Freeze, me, a.transform.position, 400); }
            if (galaTalk > 0) { galaTalk = 0; BankNote("", Color.white); } partnerAt = null; partnerThere = false; galaGate = galaGate || jobWay != 0; NpcLine(crewPartner, jobWay == 0 ? "Get the captain's key!" : "Time to go. Time to GO!", 2.6f);
        }

        void GalaMasksOn()
        {
            galaMasked = true; foreach (var a in new[] { You.Look, crewPartner }) { if (a == null) continue; Transform head = null; foreach (var t in a.GetComponentsInChildren<Transform>()) if (t.name == "Head") { head = t; break; } if (head == null) continue; var m = Town.GalaMask(a.transform, a == You.Look ? "#1B2A5E" : "#8E1C3C"); m.SetPositionAndRotation(head.position + a.transform.rotation * new Vector3(0, 0.085f, 0.012f), a.transform.rotation); m.SetParent(head, true); galaMasks.Add(m); }
        }

        // ---------- The dark ----------

        void GalaLightsOut(Workplace w)
        {
            galaDark = galaDarkAll = 40 + 18 * Hand1.Skill + (HasShot(3) ? 14 : 0); galaGate = true; Sfx("ui_click_002", 1); Buzz(); if (w.People.TryGetValue("captain", out var cap)) { NpcLine(cap, "Nobody panic! I'll see to the fuses!", 3); HandsOf(cap).Set(PocketPet.Gesture.Kind.None); }
            var g = galaGuard?.Body; if (g != null) { galaTorch = new GameObject("Flashlight").AddComponent<Light>(); galaTorch.transform.SetParent(g.transform, false); galaTorch.transform.localPosition = new Vector3(0.24f, 1.15f, 0.35f); galaTorch.transform.localRotation = Quaternion.Euler(7, 0, 0); galaTorch.type = LightType.Spot; galaTorch.spotAngle = 46; galaTorch.range = 14; galaTorch.intensity = 6; galaTorch.color = Shapes.Hex("#FFF4DA"); galaTorch.shadows = LightShadows.None; HandsOf(g).Set(PocketPet.Gesture.Kind.HoldLeft); }
            GalaEar("Gate's on the same circuit. It's open. Stay out of his flashlight.");
        }

        void GalaDarkness(float dt, Workplace w, Avatar cap)
        {
            galaDark -= dt; if (!jobAlarm) BankNote("LIGHTS BACK IN  0:" + Mathf.CeilToInt(Mathf.Max(0, galaDark)).ToString("00"), galaDark < 12 ? Hud.Coral : Hud.Gold);
            // The captain feels his way across the ballroom, and gets there as the lights do.
            if (cap != null && !jobAlarm) { var to = Flat(w.P0(3.6f, 0, 15.2f) - cap.transform.position); float d = to.magnitude; if (d > 0.2f) { cap.transform.position += to / d * Mathf.Min(d, 14.6f / galaDarkAll * dt); cap.transform.rotation = Quaternion.RotateTowards(cap.transform.rotation, Quaternion.LookRotation(to), 200 * dt); cap.Play("walk", false, true); } else cap.Play("idle", false, true); }
            GalaLight(galaDark > galaDarkAll - 0.25f || galaDark < 0.5f && Mathf.Repeat(galaDark, 0.2f) < 0.1f ? 0.5f : 0.05f); if (galaDark > 0) return; DarkOver(true);
            if (jobAlarm) return; partnerAt = null; partnerThere = false; galaGate = false; if (InGallery(You.transform.position)) { if (galaGuard?.Body != null) NpcLine(galaGuard.Body, "You! Step away from the wall!", 3); galaGate = true; Alarm(45); GalaPanic(w); } else if (jobBag > 0) { galaCheck = 40; NpcLine(crewPartner, "Lights are back. Smile, take my arm, and walk.", 3.4f); } else { galaGate = false; NpcLine(crewPartner, "Did you get it? You didn't get it.", 3); if (cap != null) NpcLine(cap, "Only a fuse, ladies and gentlemen!", 3); }
        }

        void DarkOver(bool said) { if (galaTorch != null) { Destroy(galaTorch.gameObject); if (galaGuard?.Body != null) HandsOf(galaGuard.Body).Set(PocketPet.Gesture.Kind.None); } galaTorch = null; if (galaDark > 0 || said) { galaDark = 0; GalaLight(1); BankNote("", Color.white); } }

        void GalaLight(float k)
        {
            foreach (var (l, full) in galaLights) if (l != null) l.intensity = full * k; bool lit = k > 0.3f; if (galaRoom != null) foreach (var c in galaRoom.Chandeliers) if (c != null && c.activeSelf != lit) c.SetActive(lit); if (k >= 1) return;
            float a = Mathf.Max(0.07f, k); RenderSettings.ambientSkyColor *= a; RenderSettings.ambientEquatorColor *= a; RenderSettings.ambientGroundColor *= a; RenderSettings.reflectionIntensity = 0.12f; if (Lighting.Sun != null) Lighting.Sun.intensity *= a;
        }

        // ---------- The waltz ----------

        /// Once round the floor in each other's arms, and past the captain while nobody is counting keys.
        void GalaWaltz(float dt, Workplace w)
        {
            galaDance += dt; galaStep += dt; var c = w.P0(Workplace.GalaFloor.x, 0, Workplace.GalaFloor.z); const float All = 19; float t = galaDance / All, o = Mathf.PI * (1.25f + 2 * t); float r = 1.75f + 1.3f * Mathf.Exp(-Mathf.Pow((t - 0.62f) / 0.16f, 2)); var mid = c + new Vector3(Mathf.Cos(o) * (r + 0.6f), 0, Mathf.Sin(o) * r); if (galaDance < 0.1f) You.ResetAll();
            Pair(You.Look, crewPartner, mid, galaStep * 1.45f, true, galaStep * 3); if (Rig.Eyes) { Rig.Yaw = You.transform.eulerAngles.y; Rig.Focus = You.transform.position; }
            if (galaDance > All * 0.62f && !galaKey) { galaKey = true; Sfx("jingle_money", 0.25f); NpcLine(crewPartner, "Got it. Don't stop dancing.", 2.6f); }
            if (galaDance < All) return; galaDance = 0; HandsOf(You.Look).Set(PocketPet.Gesture.Kind.None); HandsOf(crewPartner).Set(PocketPet.Gesture.Kind.None); crewPartner.LookAt = null; You.Look.LookAt = null; You.ResetAll(); var end = w.P0(13.6f, 0, 10.2f); You.Place(end, 90); crewPartner.transform.position = end + Vector3.back * 0.6f; jobTrail.Clear(); jobTrail.Add(Flat(end)); NpcLine(crewPartner, "I'll keep the captain busy. Walk me over to him.", 3.4f); foreach (var a in w.Folk) if (a != null && UnityEngine.Random.value < 0.4f && a.TryGetComponent<PocketPet.Gesture>(out var g) && g.Now == PocketPet.Gesture.Kind.Talk) g.Set(PocketPet.Gesture.Kind.Clap);
        }

        void GalaReset()
        {
            galaSet = null; galaGate = galaKey = galaMasked = galaWarned = galaHeld = galaHint = false; galaDark = galaTalk = galaCheck = galaDraw = galaDance = 0; if (galaTorch != null) Destroy(galaTorch.gameObject); galaTorch = null; if (galaRoom != null && galaRoom != ShopIn) TakeDown(ref galaRoom);
        }

        void GalaOver(bool clean)
        {
            foreach (var m in galaMasks) if (m != null) Destroy(m.gameObject); galaMasks.Clear(); galaMasked = false; DropHand(); if (galaDark > 0) DarkOver(true); galaDance = galaTalk = galaCheck = 0; partnerAt = null; var t = galaWithTownie ? GalaDate : null; galaWithTownie = false; if (t == null || jobBag <= 0) return;
            t.B.friend = Mathf.Clamp(t.B.friend + 6, -100, 100); t.B.romance = Mathf.Clamp(t.B.romance + (clean ? 12 : 7), 0, 100); Notify("galadate", t.P.First, clean ? "Best night of my life. I still have the shoes on. We can never tell anybody." : "We ran out of a palace in evening clothes. My heart's still going. When are we doing it again?", null, null, 8);
        }

        // ---------- The model ----------

        void GalaModel(ScoreSave s, Transform root)
        {
            var k = new Kit { Chart = true }; Material C(string h, float g = 0.1f) => Shapes.Mat(Shapes.Hex(h), g); var card = C("#D9C7A2"); var cut = C("#BFA97F"); var gold = C("#C99B3F", 0.7f); var red = C("#8E1C28"); var dark = C("#241A14", 0.5f); const float q = 0.92f;
            Vector3 At(float x, float y, float z) => OnTable(x * q + 1.4f, y, z * 0.8f + 0.6f); void B(Material m, float x0, float x1, float y0, float y1, float z0, float z1) { var a = At(x0, y0, z0); var b = At(x1, y1, z1); k.Box(m, (a + b) / 2, b - a, 0, 0.5f, true, true); }
            const float H = 1.9f, T = 0.3f, W = Workplace.GalaW, D = Workplace.GalaD, G = Workplace.GalaWall; B(C("#E9E2D0"), -4, W + 4, -0.1f, 0, -3, D + 2.4f); B(card, 0, W, 0, H, 0, T); B(card, 0, W, 0, H, D - T, D); B(card, 0, T, 0, H, T, 1.5f); B(card, 0, T, 0, H, 3, D - T); B(card, W - T, W, 0, H, T, D - T); B(cut, G - 0.15f, G + 0.15f, 0, H, T, 8.9f); B(cut, G - 0.15f, G + 0.15f, 0, H, 11.1f, D - T); B(red, -3.5f, 4.4f, 0, 0.03f, 1.5f, 2.9f);
            // The floor, the couples, the piano, the bar, the gate.
            var c = Workplace.GalaFloor; k.Tube(gold, At(c.x, 0, c.z), At(c.x, 0.04f, c.z), 0.29f, 40); k.Tube(C("#A8713F", 0.4f), At(c.x, 0.03f, c.z), At(c.x, 0.06f, c.z), 0.275f, 40); B(cut, 5.4f, 12.6f, 0, 0.2f, 16.8f, 19.5f); B(dark, 6.6f, 8.8f, 0.2f, 1.0f, 17.5f, 19.1f); B(dark, 12.1f, 16.7f, 0, 1.05f, 0.95f, 1.7f); for (int i = 0; i < 9; i++) k.Tube(gold, At(G, 0, 9 + i * 0.25f), At(G, 1.7f, 9 + i * 0.25f), 0.0024f, 5); foreach (float x in new[] { 1.2f, 6.4f, 11.6f, 16.8f }) foreach (float z in new[] { 4f, 16.4f }) if (x > 2 || z > 5) k.Tube(card, At(x, 0, z), At(x, H, z), 0.016f, 12); B(C("#8C9298", 0.6f), T, 0.6f, 1.0f, 1.7f, 16.1f, 16.9f);
            // The paintings, the real thing in miniature.
            void Hang(int n, float x, float z, float yaw, float w, float h) { var turn = Quaternion.Euler(0, yaw, 0); var a = At(x, 1.1f, z); w *= Mini * 1.35f; h *= Mini * 1.05f; k.Box(gold, a, new Vector3(w + 0.012f, h + 0.012f, 0.006f), yaw); var pk = new Kit(); Vector3 V(float p, float r) => a + turn * new Vector3(p, r, 0.0045f); pk.Quad(OilPaint.Get(n), V(w / 2, -h / 2), V(w / 2, h / 2), V(-w / 2, h / 2), V(-w / 2, -h / 2), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); ModelOwns(pk.Build(root, "Painting", false)); }
            Hang(0, 25.55f, 10, 270, 1.36f, 1.7f); Hang(5, 25.55f, 5.2f, 270, 0.95f, 1.2f); Hang(2, 25.55f, 14.8f, 270, 0.95f, 1.2f); Hang(4, 18.3f, 4.6f, 90, 1.4f, 1.12f); Hang(6, 18.3f, 15.4f, 90, 1.2f, 0.96f); Hang(3, 22, 19.55f, 180, 1.5f, 1.2f); Hang(1, 22, 0.45f, 0, 1.5f, 1.2f);
            B(C("#5E7A68", 0.4f), 21.3f, 21.9f, 0, 0.9f, 5.1f, 5.7f); k.Dome(C("#1E4FA0", 0.9f), At(21.6f, 0.9f, 5.4f), 0.016f, 0.05f, 14, 6); B(card, 21.3f, 21.9f, 0, 0.9f, 14.5f, 15.1f);
            void Pawn(float x, float z, string hex) { var m = C(hex, 0.5f); k.Cyl(m, At(x, 0.05f, z), 0.02f, 0.01f, 16); k.Tube(m, At(x, 0.2f, z), At(x, 1.0f, z), 0.013f, 14, true, 0.008f); k.Dome(m, At(x, 0.95f, z), 0.013f, 0.024f, 12, 5); }
            Pawn(16.7f, 8.6f, "#22262E"); Pawn(23.5f, 12.6f, "#22262E"); Pawn(4.6f, 4.7f, "#C99B3F"); Pawn(-1.8f, 2.0f, "#B23A34"); Pawn(-1.8f, 2.9f, "#B23A34"); for (int i = 0; i < 3; i++) { float a = i * 2.1f; Pawn(c.x + Mathf.Cos(a) * 3, c.z + Mathf.Sin(a) * 3, "#E9E2D0"); Pawn(c.x + Mathf.Cos(a) * 3 + 0.55f, c.z + Mathf.Sin(a) * 3, "#E9E2D0"); }
            if (s.approach >= 0)
            {
                var glow = Shapes.Glow(Shapes.Hex(s.approach == 0 ? "#FF7A3C" : s.approach == 1 ? "#5AB8FF" : "#FFC94A")); var gk = new Kit(); var way = new List<(float x, float z)> { (-3.2f, 2.2f), (3.4f, 2.2f) }; if (s.approach == 1) { way.Add((4.2f, 12)); way.Add((1.6f, 16)); way.Add((5, 13.6f)); } if (s.approach == 2) for (int i = 0; i <= 14; i++) { float a = Mathf.PI * (1.25f + i / 7f); way.Add((c.x + Mathf.Cos(a) * 2.6f, c.z + Mathf.Sin(a) * 2.2f)); } way.Add((14.6f, 8.4f)); way.Add((17, 10)); way.Add((20, 10)); way.Add((24.4f, 10)); way.Add((24.4f, 5.2f)); way.Add((21.6f, 6.6f));
                for (int i = 0; i + 1 < way.Count; i++) { gk.Tube(glow, At(way[i].x, 0.25f, way[i].z), At(way[i + 1].x, 0.25f, way[i + 1].z), 0.005f, 6); gk.Dome(glow, At(way[i + 1].x, 0.2f, way[i + 1].z), 0.009f, 0.012f, 8, 3); } ModelOwns(gk.Build(root, "The way", false));
            }
            ModelOwns(k.Build(root, "Model")); (float, float, float) M(float x, float y, float z) => (x * q + 1.4f, y, z * 0.8f + 0.6f); PinShots(root, new[] { M(0, 1.7f, 2.2f), M(25.5f, 1.6f, 10), M(16.7f, 1.1f, 8.6f), M(0.6f, 1.5f, 16.5f), M(4.6f, 1.1f, 4.7f) });
        }
    }

    public partial class Town
    {
        /// A gold half mask from a shop by the canal: brows, cheekbones, a row of stones and a spray of dyed feathers.
        public static Transform GalaMask(Transform parent, string feather)
        {
            return Piece(parent, "Venetian mask", Vector3.zero, p =>
            {
                var gold = Pt("#D2A544", 0.85f); var deep = Pt("#8E6A26", 0.7f); var stone = Pt("#C01830", 0.98f); var plume = Pt(feather, 0.25f); var plume2 = Pt("#E9D9A6", 0.25f); const int round = 34, up = 12;
                Vector3 S(float a, float b, float o = 0) { a *= Mathf.Deg2Rad; b *= Mathf.Deg2Rad; return V(Mathf.Sin(a) * Mathf.Cos(b) * (0.092f + o), Mathf.Sin(b) * (0.128f + o) + 0.012f, Mathf.Cos(a) * Mathf.Cos(b) * (0.117f + o) + 0.004f); } float Low(float a) => -14 + 10 * Mathf.Cos(a * 0.06f) - (Mathf.Abs(a) < 12 ? 9 : 0); float High(float a) => 27 + 6 * Mathf.Cos(a * 0.05f) + Mathf.Abs(a) * 0.1f;
                for (int i = 0; i < round; i++) for (int j = 0; j < up; j++) { float a0 = -78 + 156f * i / round, a1 = -78 + 156f * (i + 1) / round, am = (a0 + a1) / 2; float B(float a, float t) => Mathf.Lerp(Low(a), High(a), t); float bm = B(am, (j + 0.5f) / up), ex = (Mathf.Abs(am) - 22) / 13, ey = (bm - 7 - (Mathf.Abs(am) - 22) * 0.12f) / 6.5f; if (ex * ex + ey * ey < 1) continue; bool rim = ex * ex + ey * ey < 1.9f || j == up - 1 || j == 0; BikeQuad(p, rim ? deep : gold, S(a0, B(a0, j / (float)up)), S(a1, B(a1, j / (float)up)), S(a1, B(a1, (j + 1f) / up)), S(a0, B(a0, (j + 1f) / up))); }
                for (int i = 0; i < 9; i++) { float a = -60 + i * 15; var s = S(a, High(a) - 4, 0.003f); p.Ball(i == 4 ? stone : gold, s.x, s.y, s.z, i == 4 ? 0.011f : 0.0045f, 8); }
                // Feathers up from the temples.
                foreach (int e in new[] { -1, 1 }) for (int f = 0; f < 6; f++) { float a = e * (62 + f * 4), len = 0.15f - f * 0.012f; var o = S(a, 24 + f * 2, 0.002f); var dir = V(e * (0.35f + f * 0.12f), 1, -0.25f - f * 0.1f).normalized; var side = Vector3.Cross(dir, V(0, 0, 1)).normalized; for (int j = 0; j < 6; j++) { float t0 = j / 6f, t1 = (j + 1) / 6f; Vector3 At(float t) => o + dir * len * t + V(e * t * t * 0.045f, -t * t * 0.02f, -t * t * 0.03f); float Wd(float t) => 0.013f * Mathf.Sin(Mathf.PI * (0.12f + t * 0.88f)) + 0.001f; BikeQuad(p, f % 2 == 0 ? plume : plume2, At(t0) - side * Wd(t0), At(t0) + side * Wd(t0), At(t1) + side * Wd(t1), At(t1) - side * Wd(t1)); } }
            });
        }
    }
}
