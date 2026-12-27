using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// The Maple Trust job. Loud: everybody on the floor while the time lock runs down, and somebody always reaches for a phone.
    /// Quiet: your safecracker's drill, kept cool, with a patrol car's flashlight in the window. Disguise: the armored-car pickup.
    public partial class Life
    {
        Workplace bankSet; bool bankOpen, bankWait; float bankLock, bankSwing, bankDrill, bankHeat, bankJam, bankPatrol, bankLook, bankReach, bankLimit; Avatar bankReacher; Text bankText; int bankMay; readonly List<Avatar> bankFolk = new List<Avatar>();

        /// The bank's inside, when you're in it.
        Workplace BankIn => bizIn == "bank" && ShopIn != null && bizRooms.TryGetValue("bank", out var w) && w == ShopIn ? w : null;
        /// On the night of the job the front door stays shut until you've picked it.
        bool BankLocked => ScoreOn && sc == 1 && jobWay == 1 && !bankOpen;
        Avatar BankPerson(string id) => BankIn != null && BankIn.People.TryGetValue(id, out var a) ? a : null;

        static readonly (int photo, string ask, string right, string wrongA, string wrongB)[] BankQuiz =
        {
            (1, "\"Pickup's early today. What are we opening?\"", "The round door with the wheel", "The cage downstairs", "The night drop"),
            (2, "\"And who told you the time lock would let you in?\"", "The panel by the door shows it", "There's no time lock here", "Head office turned it off"),
            (4, "\"Then you'll know who signs for it.\"", "Eleanor Vance", "Martin Vance", "Whoever's at window two"),
        };

        Vector3? bankCurb; float bankYaw;
        Vector3 BankCurb() { if (bankCurb == null) bankCurb = CurbBy(Town.Site("bank").Stand, out bankYaw); BigScores[1].WaitYaw = bankYaw; return bankCurb.Value; }
        /// At the curb nearest a door, with the car's right side toward it.
        Vector3 CurbBy(Vector3 stand, out float yaw)
        {
            SnapToRoad(stand, true, out var road); var to = Flat(stand - road); float d = to.magnitude; to /= Mathf.Max(d, 0.1f); float edge = 0; while (edge < d && Town.OnRoad(road + to * edge)) edge += 0.25f;
            var p = road + to * Mathf.Max(0, edge - 1.35f); p.y = Town.GroundY(p.x, p.z, stand.y); yaw = Quaternion.LookRotation(Vector3.Cross(to, Vector3.up)).eulerAngles.y; return p;
        }

        (Vector3 at, float reach) BankShot(int n)
        {
            var w = BankIn; if (n == 0) return (Town.Site("bank").Door + Vector3.up * 3.5f, 34); if (w == null) return (Vector3.zero, 0);
            return n == 1 ? (w.P0(Workplace.VaultX, 1.4f, 11.6f), 9) : n == 2 ? (w.TimeLockAt, 5) : n == 3 ? (w.ButtonAt, 3.2f) : (BankPerson("boss") != null ? BankPerson("boss").transform.position + Vector3.up * 1.4f : w.P0(14.6f, 1.4f, 6.6f), 6);
        }

        /// What was taken stays gone for a week. If the bank is yours, the vault opens for you.
        void BankRoomTick()
        {
            var w = BankIn; if (w == null) { bankRoom = null; if (!ScoreOn) bankSwing = 0; return; }
            if (bankRoom != w)
            {
                bankRoom = w; bool full = Save.day - Score(1).doneDay >= 7 || Score(1).doneDay > Save.day; foreach (var l in w.Loots) { l.Gone = !full; if (l.Thing != null) l.Thing.SetActive(full); } if (!ScoreOn) bankSwing = 0;
            }
            bool open = ScoreOn && sc == 1 ? bankWait : E.Get("bank") != null && Flat(You.transform.position - w.P0(Workplace.VaultX, 0, 12)).magnitude < (bankSwing > 0.5f ? 7 : 1.9f);
            float was = bankSwing; bankSwing = Mathf.MoveTowards(bankSwing, open ? 1 : 0, Time.deltaTime / 2.6f); if (was == 0 && bankSwing > 0) Sfx("impactPlate_heavy_001", 0.8f); if (was != bankSwing) w.SetVault(bankSwing);
        }
        Workplace bankRoom;

        void BankNote(string s, Color c) { if (bankText == null) { NeedScoreUi(); bankText = Lit(scoreUi, "", 34, Color.white, new Vector2(0.5f, 1), new Vector2(0, -228), new Vector2(760, 46)); bankText.raycastTarget = false; } if (bankText.text != s) bankText.text = s; bankText.color = c; }

        void BankTick(float dt, Vector3 me, bool inside)
        {
            var w = BankIn; if (!inside)
            {
                if (jobWay != 1 || bankOpen || job == JobPhase.Out || Flat(me - Town.Site("bank").Stand).magnitude > 2.4f) { jobHold = 0; return; }
                float need = HasShot(0) ? 4 : 8; JobButton("key", null, jobHold / need); if (!(scoreHeld || jobHeld)) { HandsOf(You.Look).Set(PocketPet.Gesture.Kind.None); return; }
                if (jobHold == 0 || (int)(jobHold / 1.3f) != (int)((jobHold + dt) / 1.3f)) Sfx(UnityEngine.Random.value < 0.5f ? "lock_pick" : "lock_pick_b", 0.7f); jobHold += dt; HandsOf(You.Look).Set(PocketPet.Gesture.Kind.Repair); if (jobHold < need) return;
                jobHold = 0; HandsOf(You.Look).Set(PocketPet.Gesture.Kind.None); bankOpen = true; Sfx("lock_open", 0.9f); Mask(true); EnterBiz("bank"); return;
            }
            if (bankSet != w) SetTheBank(w);
            if (jobWay == 1 && !jobAlarm) DrillTick(dt, me, w);
            else if (jobWay == 2 && !jobAlarm) { if (!jobTalking && !bankWait && BankPerson("boss") is { } b && Flat(me - b.transform.position).magnitude < 3.2f) JobButton("speech-balloon", () => { jobTalking = true; NpcLine(crewPartner, "Ironclad Armored. Afternoon pickup, ma'am.", 3.5f); StartCoroutine(Ask(0)); }, 0, Hud.Gold); }
            else if (!jobAlarm) { JobButton("detective", () => { Mask(true); BankLoud(true); }, 0, Hud.Coral); if (jobMaskAt == 0) { jobMaskAt = Time.time; NpcLine(crewPartner, "Say when.", 2.5f); } return; }
            if (jobAlarm && jobWay != 1) FloorTick(dt, me, w);
            if (bankLimit > 0 && bankWait && !jobAlarm) { bankLimit -= dt; BankNote(bankMay > 0 ? bankMay + " bags on the order" : "That's the order. Walk out.", Hud.Gold); if (bankLimit <= 0) { NpcLine(BankPerson("boss"), "You're still here? Let me see that order again.", 3); BankLoud(false); } }
            if (!jobButtonUp) LootTick(dt, me, w, bankSwing > 0.7f, jobWay != 2 || jobAlarm);
        }

        void SetTheBank(Workplace w)
        {
            bankSet = w; bankSwing = 0; w.SetVault(0); bankWait = false; bankDrill = bankHeat = bankJam = bankLook = 0; bankPatrol = UnityEngine.Random.Range(24f, 34f); bankReach = 14; bankReacher = null; bankLimit = 0; bankMay = 99; bankFolk.Clear(); jobHold = 0;
            foreach (var kv in w.People) if (kv.Value != null) { kv.Value.gameObject.SetActive(jobWay != 1); if (kv.Key.StartsWith("teller") || kv.Key.StartsWith("customer") || kv.Key == "loanofficer") bankFolk.Add(kv.Value); }
        }

        // ---------- Loud ----------

        /// Masked, or found out. The police are on their way from the moment somebody finds the button.
        void BankLoud(bool planned)
        {
            if (jobAlarm) return; jobAlarm = true; bankMay = 99; bankLimit = 0; scoreClock = (planned ? 150 : 95) + (HasShot(3) ? 25 : 0) + (HasShot(0) ? 10 : 0) - 8 * Mathf.Min(4, SC.times); bankLock = bankWait ? 0 : HasShot(2) ? 50 : 85; jobGuardAt = 999; Buzz();
            NpcLine(crewPartner, planned ? "On the floor! Hands off the counter! This is quick if you let it be!" : "So much for that. Down! Everybody down!", 3.5f); var me = You.transform.position;
            foreach (var p in bankFolk) { if (p == null) continue; HandsOf(p).Set(PocketPet.Gesture.Kind.None); bool teller = p.transform.position.z > bankSet.P0(0, 0, 7.4f).z; if (teller) { WoundPose.On(p).Arms = WoundPose.Hands.Up; p.Play("idle", false, true); } else Scared.Start(p, Scared.Doing.Freeze, me, p.transform.position, 600); }
            if (BankPerson("boss") is { } b) { HandsOf(b).Set(PocketPet.Gesture.Kind.None); WoundPose.On(b).Arms = WoundPose.Hands.Up; }
            if (Hand1.Bad == ScoreHand.Flaw.Trigger && planned) { scoreClock -= 15; PlayClip(Arms.Sound(Arms.ShotSound(4)), 0.8f); Hud.Say("One in the ceiling. Somebody outside heard that.", Hud.Coral, 2.5f); }
        }

        void FloorTick(float dt, Vector3 me, Workplace w)
        {
            if (!bankWait) { bankLock -= dt * (HasShot(4) ? 1.15f : 1); BankNote("TIME LOCK  " + Mathf.Max(0, (int)bankLock / 60) + ":" + Mathf.Max(0, Mathf.CeilToInt(bankLock) % 60).ToString("00"), Hud.Gold); if (bankLock <= 0) { bankWait = true; bankText.text = ""; Sfx("lock_open", 1); NpcLine(crewPartner, "She's open! Fill the bags!", 2.5f); } }
            // Somebody always reaches for a phone.
            bankReach -= dt; if (bankReacher == null)
            {
                if (bankReach > 0 || bankFolk.Count == 0 || scoreClock < 12) return; bankReacher = bankFolk[UnityEngine.Random.Range(0, bankFolk.Count)]; if (bankReacher == null) return; bankReach = 8; WoundPose.Off(bankReacher); HandsOf(bankReacher).Set(PocketPet.Gesture.Kind.Text); Hud.Say("Somebody's on their phone.", Hud.Coral, 2.2f); return;
            }
            var to = Flat(bankReacher.transform.position - me); bool face = Vector3.Angle(CameraRig.FirstPerson && Rig.Mode == CameraRig.View.Overview ? Flat(Rig.Cam.transform.forward) : You.transform.forward, to) < 40;
            if (to.magnitude < 9 && face) JobButton("warning", () => { if (bankReacher == null) return; You.Look.Play("pickup", true); HandsOf(bankReacher).Set(PocketPet.Gesture.Kind.None); WoundPose.On(bankReacher).Arms = WoundPose.Hands.Head; NpcLine(crewPartner, Pick3("Put it down! Slide it over!", "Phones on the floor! All of them!", "Don't be a hero."), 2); bankReacher = null; bankReach = UnityEngine.Random.Range(14f, 24f); }, Mathf.Clamp01(bankReach / 8), Hud.Coral);
            if (bankReach <= 0) { scoreClock -= 25; Hud.Say("The call went out. Twenty-five seconds gone.", Hud.Coral, 2.6f); HandsOf(bankReacher).Set(PocketPet.Gesture.Kind.None); WoundPose.On(bankReacher).Arms = WoundPose.Hands.Head; bankReacher = null; bankReach = 20; }
        }

        // ---------- Quiet ----------

        void DrillTick(float dt, Vector3 me, Workplace w)
        {
            if (bankWait) { BankNote("", Color.white); if (partnerAt != null) { partnerAt = null; partnerThere = false; HandsOf(crewPartner).Set(PocketPet.Gesture.Kind.None); } PatrolTick(dt, me, w); return; }
            partnerAt = w.P0(Workplace.VaultX + 0.7f, 0, 10.95f); partnerYaw = 345; if (!partnerThere) { BankNote("Take " + Hand1.Name + " to the vault", Hud.Gold); return; }
            float need = 95 * (1 - 0.35f * Hand1.Skill) * (HasShot(1) ? 0.8f : 1.1f) * (Hand1.Bad == ScoreHand.Flaw.Slow ? 1.15f : 1); bool still = bankLook > 0; HandsOf(crewPartner).Set(still ? PocketPet.Gesture.Kind.None : PocketPet.Gesture.Kind.Repair);
            if (bankJam > 0) { bankJam -= dt; BankNote("BIT'S JAMMED", Hud.Coral); }
            else if (!still)
            {
                bankDrill += dt / need; bankHeat += dt / 13; if ((bankSpark -= dt) < 0) { bankSpark = 0.22f; Bullets.Burst(w.P0(Workplace.VaultX + 0.35f, 1.2f, 11.4f), new Vector3(0.3f, 0.5f, -1), Vector3.down, Bullets.Kind.Metal, 0.35f + bankHeat * 0.5f, Color.Lerp(Hud.Gold, Hud.Coral, bankHeat)); if (bankHeat > 0.75f) Sfx("impactPlate_light_000", 0.25f); }
                BankNote("DRILL  " + Mathf.Min(99, (int)(bankDrill * 100)) + "%" + (bankHeat > 0.7f ? "   ·   RUNNING HOT" : ""), Color.Lerp(Color.white, Hud.Coral, Mathf.InverseLerp(0.5f, 1, bankHeat)));
                if (bankHeat >= 1) { bankHeat = 0.45f; bankJam = 9; bankDrill = Mathf.Max(0, bankDrill - 0.08f); Sfx("impactPlate_heavy_001", 0.8f); NpcLine(crewPartner, "Bit's cooked. Watch the heat, would you?", 3); bankPatrol = Mathf.Min(bankPatrol, 6); }
            }
            if (Flat(me - w.P0(Workplace.VaultX, 0, 11.2f)).magnitude < 3.2f) { JobButton("snowflake", null, bankHeat, bankHeat > 0.7f ? Hud.Coral : Hud.Mint); if (scoreHeld || jobHeld) bankHeat = Mathf.Max(0, bankHeat - dt / 2.2f); }
            if (bankDrill >= 1) { bankWait = true; Sfx("lock_open", 1); NpcLine(crewPartner, "There she goes. Told you.", 3); }
            PatrolTick(dt, me, w);
        }
        float bankSpark;

        /// A patrol car slows down outside and somebody shines a light in. Be behind the counter.
        void PatrolTick(float dt, Vector3 me, Workplace w)
        {
            if (bankLook > 0)
            {
                bankLook -= dt; NeedBankBeam(w); float k = 1 - Mathf.Clamp01(bankLook / 6); bankBeam.enabled = bankLook < 6 && bankLook > 0; bankBeam.transform.rotation = Quaternion.LookRotation(new Vector3(Mathf.Lerp(-0.7f, 0.7f, k), -0.16f, 1)); float z = me.z - w.P0(0, 0, 0).z;
                if (bankLook < 5.2f && z < 7.6f) { bankBeam.enabled = false; bankLook = 0; Hud.Say("They saw you.", Hud.Coral, 2); Alarm(60); } else if (bankLook <= 0) { bankBeam.enabled = false; bankPatrol = UnityEngine.Random.Range(28f, 46f); NpcLine(crewPartner, "They're moving on.", 2); }
                return;
            }
            if ((bankPatrol -= dt) > 0) return; bankLook = 9.5f; NpcLine(crewPartner, "Car outside. Get behind the counter!", 3); Hud.Say("Behind the counter.", Hud.Coral, 2);
        }
        Light bankBeam;
        void NeedBankBeam(Workplace w) { if (bankBeam != null) return; bankBeam = new GameObject("Patrol flashlight").AddComponent<Light>(); bankBeam.transform.SetParent(w.transform, false); bankBeam.transform.position = w.P0(9, 1.7f, 0.2f); bankBeam.type = LightType.Spot; bankBeam.spotAngle = 38; bankBeam.range = 16; bankBeam.intensity = 9; bankBeam.color = Shapes.Hex("#F4F8FF"); bankBeam.shadows = LightShadows.None; bankBeam.enabled = false; }

        // ---------- Disguise ----------

        void BankTrusts() { bankWait = true; bankMay = 5; bankLimit = 75; Sfx("lock_open", 0.8f); NpcLine(crewPartner, "Five bags. Like the order says.", 3); }

        // ---------- The bags ----------

        void LootTick(float dt, Vector3 me, Workplace w, bool open, bool drawers)
        {
            Workplace.Loot best = null; float near = 1.55f; foreach (var l in w.Loots) { if (l.Gone || !(l.Drawer ? drawers : open)) continue; float d = Mathf.Min(Flat(l.From - me).magnitude, l.Drawer ? Flat(l.At - me).magnitude : 99); if (d < near) { near = d; best = l; } }
            if (best == null || bankMay <= 0) { jobHold = 0; return; } if (best != bankTaking) { bankTaking = best; jobHold = 0; }
            float need = best.Drawer ? 0.9f : 1.7f; JobButton("money-bag", null, jobHold / need, Hud.Mint); if (!(scoreHeld || jobHeld)) { jobHold = 0; HandsOf(You.Look).Set(PocketPet.Gesture.Kind.None); return; }
            jobHold += dt; HandsOf(You.Look).Set(PocketPet.Gesture.Kind.Box); if (jobHold < need) return; jobHold = 0; HandsOf(You.Look).Set(PocketPet.Gesture.Kind.None); best.Gone = true; if (best.Thing != null) best.Thing.SetActive(false); bankMay--; jobBag += best.Worth; jobTaken++; Sfx("jingle_money", 0.5f); Hud.Say("+$" + best.Worth.ToString("N0"), Hud.Mint, 1.2f);
        }
        Workplace.Loot bankTaking;

        /// Robbing your own bank: the insurance pays, unless it looks too clean to be true.
        void BankInsured(bool clean)
        {
            if (E.Get("bank") == null || jobBag <= 0) return; int pays = Mathf.RoundToInt(jobBag * 0.6f); Save.money += pays; Save.heat = Mathf.Min(100, Save.heat + (clean ? 30 : 12));
            Notify("bankins", "Harbor Mutual Insurance", "We're sorry about the robbery at your bank. $" + pays.ToString("N0") + " is on its way." + (clean ? " An investigator would like to know why nothing was broken." : ""), null, null, 9);
        }

        // ---------- The model on the table ----------

        void BankModel(ScoreSave s, Transform root)
        {
            var k = new Kit { Chart = true }; Material C(string h, float g = 0.1f) => Shapes.Mat(Shapes.Hex(h), g); var card = C("#D9C7A2"); var cut = C("#BFA97F"); var steel = C("#9AA3AC", 0.6f); var glass = C("#9FD3E0", 0.6f); var brass = C("#C9A24E", 0.6f);
            // The room is 18 by 19 with six steps and a row of columns in front, moved over to sit in the middle of the table.
            void B(Material m, float x0, float x1, float y0, float y1, float z0, float z1) { var a = OnTable(x0 + 4, y0, z0 * 0.86f); var b = OnTable(x1 + 4, y1, z1 * 0.86f); k.Box(m, (a + b) / 2, b - a, 0, 0.5f, true, true); } Vector3 At(float x, float y, float z) => OnTable(x + 4, y, z * 0.86f);
            B(C("#E9E2D0"), -10.6f, 28.6f, -0.1f, 0, -4, 22.5f); B(C("#5A5E66"), -10.6f, 28.6f, 0, 0.04f, -4, -2.6f); for (int i = 0; i < 3; i++) B(C("#D5CCB9"), 1 + i * 0.4f, 17 - i * 0.4f, 0, 0.12f * (i + 1), -2.4f + i * 0.6f, -0.1f); for (int i = 0; i < 6; i++) k.Cyl(card, At(2.6f + i * 2.56f, 0.3f, -0.9f), 0.42f * Mini, 2.4f * Mini, 14);
            const float H = 1.9f, T = 0.3f; B(card, 0, 8, 0, H, 0, T); B(card, 10, 18, 0, H, 0, T); B(card, 0, T, 0, H, T, 19); B(card, 17.7f, 18, 0, H, T, 19); B(card, 0, 18, 0, H, 18.7f, 19); B(cut, T, 8.2f, 0, H, 11.7f, 12.3f); B(cut, 10.8f, 17.7f, 0, H, 11.7f, 12.3f); B(cut, T, 4.1f, 0, H, 12.3f, 18.7f); B(cut, 14.6f, 17.7f, 0, H, 12.3f, 18.7f);
            B(cut, 5, 14, 0, 1.05f, 7.05f, 7.75f); B(glass, 5.1f, 13.9f, 1.05f, 1.7f, 7.1f, 7.18f); for (int i = 0; i < 4; i++) B(steel, 5 + i * 2.1f, 6.8f + i * 2.1f, 0, 1.9f, 18, 18.6f); B(steel, 8.2f, 10.8f, 0, 0.8f, 14.9f, 15.9f); B(brass, 8.9f, 10.1f, 0.8f, 1.1f, 15.1f, 15.7f); B(cut, 2.6f, 3.4f, 0, 0.8f, 8.8f, 10.4f); B(cut, 14.7f, 16.5f, 0, 0.8f, 9.4f, 10.2f);
            k.Tube(steel, At(9.5f, 1.2f, 11.55f), At(9.5f, 1.2f, 12.2f), 1.25f * Mini, 28); k.Tube(brass, At(9.5f, 1.2f, 11.4f), At(9.5f, 1.2f, 11.56f), 0.45f * Mini, 18);
            void Pawn(float x, float z, string hex) { var m = C(hex, 0.5f); k.Cyl(m, At(x, 0.05f, z), 0.024f, 0.012f, 16); k.Tube(m, At(x, 0.2f, z), At(x, 1.1f, z), 0.016f, 14, true, 0.009f); k.Dome(m, At(x, 1.0f, z), 0.016f, 0.03f, 12, 5); }
            Pawn(14.6f, 6.6f, "#22262E"); Pawn(8, -3, "#B23A34"); Pawn(9.6f, -3.2f, "#B23A34"); if (s.approach != 1) for (int i = 0; i < 4; i++) Pawn(6 + i * 2.3f, 8.4f, "#E9E2D0");
            if (s.approach >= 0)
            {
                var glow = Shapes.Glow(Shapes.Hex(s.approach == 0 ? "#FF5A4A" : s.approach == 1 ? "#5AB8FF" : "#FFC94A")); var gk = new Kit(); var way = new[] { (9f, -3f), (9f, 3.4f), (4.5f, 5.8f), (4.5f, 9.6f), (9.5f, 10.6f), (9.5f, 13.8f), (7f, 14.6f), (7f, 17.2f) }; for (int i = 0; i + 1 < way.Length; i++) { gk.Tube(glow, At(way[i].Item1, 0.25f, way[i].Item2), At(way[i + 1].Item1, 0.25f, way[i + 1].Item2), 0.006f, 6); gk.Dome(glow, At(way[i + 1].Item1, 0.2f, way[i + 1].Item2), 0.011f, 0.014f, 8, 3); } ModelOwns(gk.Build(root, "The way", false));
            }
            ModelOwns(k.Build(root, "Model")); (float, float, float) M(float x, float y, float z) => (x + 4, y, z * 0.86f); PinShots(root, new[] { M(9, 1.2f, -1), M(9.5f, 1.8f, 11.4f), M(12.1f, 1.9f, 11.7f), M(8.35f, 1.1f, 7.7f), M(14.6f, 1.5f, 6.6f) });
        }
    }
}
