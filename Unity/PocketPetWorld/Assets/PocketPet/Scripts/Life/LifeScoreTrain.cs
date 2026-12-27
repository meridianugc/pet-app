using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The mail train. Every night old bills go north in the registered mail car to be shredded: half a million dollars nobody has the
    /// numbers of. Match her speed from the bed of a pickup, jump across and walk the roofs; turn a signal red and pick the lock while
    /// the brakeman walks his train; or stand on the crossing in a yellow vest and wave her down.
    public partial class Life
    {
        enum TrainStage { Off, Coming, Truck, Riding, Halting, Standing }
        TrainStage trainStage; Avatar trainGuard, trainClerk, trainBoss; JewelPerson trainRound; readonly bool[] trainTook = new bool[8]; bool mailOpen, trainWarned, trainBox, trainGave, trainStopped, trainRough, trainAwake, trainPull; float trainDuck, trainClear, trainWoke, trainWhen, trainV, trainFuse, trainHint, trainEase, trainWait; float? trainPush; GameObject trainCharge;

        internal bool MailHours => Save.minute >= 20 * 60 || Save.minute < 4 * 60;
        bool TrainRun => ScoreOn && sc == 7;
        /// There's money aboard unless you were the one who took it.
        bool TrainFull => TrainRun || Save.day - Score(7).doneDay >= 7 || Score(7).doneDay > Save.day;
        bool CasingTrain => !ScoreOn && Score(7).told >= 0 && Bits(Score(7).photos) < 5 && !InCar && RailNear(45);
        bool RailNear(float reach) { var p = You.transform.position; return Abroad.Here == null && ShopIn == null && Mathf.Abs(p.z - Town.RailZ) < reach && p.x > Town.RailW && p.x < Town.RailE; }
        Vector3 TrainDoor => OnCar(Town.TrainMail, new Vector3(-1.5f, 0, Town.MailDoorZ));
        Vector3 TrainFoot { get { var d = TrainDoor; return new Vector3(d.x, 0, Town.RailZ - 2.45f); } }

        /// Where the crew waits: at the far end of Cargo Road facing the way she goes, or across the road from where she'll stop.
        Vector3 TrainCurb()
        {
            if (TrainRun && jobWay == 0 && trainStage >= TrainStage.Truck && crewCar != null) return crewCar.transform.position; int way = TrainRun ? jobWay : Mathf.Max(0, Score(7).approach); BigScores[7].WaitYaw = way == 0 ? 270 : 90; return way == 0 ? new Vector3(1514, 0.02f, 1293.2f) : new Vector3(way == 1 ? 1128 : 1022, 0.02f, 1287.0f);
        }

        ScorePlan TrainPlan() => new ScorePlan
        {
            Place = "The mail train, Cargo Road", Job = "the mail train", From = "Badge with no name",
            Tip = "Banks don't throw old money away. They bag it, put it in the registered mail and send it north on the Maple & Western to be shredded. Nobody writes the numbers down any more, because by Thursday it's confetti. She comes along Cargo Road, behind the airport, every night after eight. One man on the platform, one asleep inside.",
            CaseHint = "Case it first. Stand by the track on Cargo Road, north of the airport, and wait for her: the engine, the mail car, the man on its platform, the signal box and the crossing.", TalkTold = "a train",
            Shots = new[] { "The engine", "The registered mail car", "Dutch, on the platform", "The signal box", "The crossing at Exit 72" }, Gear = new[] { 14000, 9000, 7000 }, WayName = new[] { "Jump across", "Red signal", "Flagman" }, WayArt = new[] { "man-running", "horizontal-traffic-light", "triangular-flag" },
            GearWhat = new[] { "two masks, a pickup with new tires and a small charge for the door", "a switchman's key, a jumper cable and a set of picks", "two railroad vests, two hard hats and a red lantern" },
            With = new[] { ScoreHand.Job.Muscle, ScoreHand.Job.Hacker, ScoreHand.Job.Face }, When = new[] { "after eight at night, before four", "after eight at night, before four", "after eight at night, before four" },
            Opener = new[] { "Get in the back. When she comes out of the tunnel, we go.", "The box is by the bridge with the signals on it. I'll be right behind you.", "Vest on. Stand on the crossing and look bored." },
            Time = _ => MailHours, Front = () => TrainRun && railRuns && trainStage >= TrainStage.Riding ? TrainFoot : new Vector3(Town.RailCrossX, 0, Town.RailZ - 4), Wait = TrainCurb, Start = way => way == 0 ? TrainCurb() : way == 1 ? Town.RailSignalBox + new Vector3(0, 0, -1.2f) : new Vector3(Town.RailCrossX + 3, 0, Town.RailZ - 2),
            Snoop = () => RailNear(30) && RailReady, Around = () => RailNear(45) && RailReady, Spot = TrainShot, CanSee = (n, eye) => n > 2 || railRuns && railCars[n == 0 ? 0 : Town.TrainMail].gameObject.activeSelf && (n < 2 || trainGuard != null), Model = TrainModel,
        };

        (Vector3 at, float reach) TrainShot(int n) => n == 0 ? (OnCar(0, new Vector3(0, 2.6f, 5)), 75) : n == 1 ? (OnCar(Town.TrainMail, new Vector3(0, 2.4f, 1)), 34) : n == 2 ? (trainGuard != null ? trainGuard.transform.position + Vector3.up * 1.3f : Vector3.zero, 26) : n == 3 ? (Town.RailSignalBox + new Vector3(0, 1.1f, -0.4f), 9) : (new Vector3(Town.RailCrossX + 5.75f, 2.8f, Town.RailZ - 3.7f), 26);

        // ---------- Who's on it ----------

        /// Dutch on the rear platform, and Walter, who has slept through every town between here and Granite.
        void TrainFolk()
        {
            TrainFolkGone(); var car = railCars[Town.TrainMail]; trainGuard = Avatar.Spawn(car, "Worker_Male", 2, 3, 2, 1, "Dutch"); trainGuard.transform.localPosition = new Vector3(0.55f, Town.MailFloor, -7.95f); trainGuard.transform.localRotation = Quaternion.Euler(0, 200, 0); trainGuard.Play("idle", false, true); trainGuard.AutoLook = false; HandsOf(trainGuard).Set(PocketPet.Gesture.Kind.Arms);
            trainClerk = Avatar.Spawn(car, "Casual_Bald", 1, 0, 4, 1, "Walter"); trainClerk.transform.localPosition = new Vector3(0.75f, Town.MailFloor + 0.47f + Sim.SitLift, 6.5f); trainClerk.transform.localRotation = Quaternion.Euler(0, 200, 0); trainClerk.Freeze("sitdown"); trainClerk.AutoLook = false; HandsOf(trainClerk).Set(PocketPet.Gesture.Kind.Arms);
        }
        void TrainFolkGone() { if (trainGuard != null) Destroy(trainGuard.gameObject); if (trainClerk != null) Destroy(trainClerk.gameObject); if (trainBoss != null) Destroy(trainBoss.gameObject); trainGuard = trainClerk = trainBoss = null; trainRound = null; }

        // ---------- The job ----------

        /// While this is true you're still in the middle of it, wherever you stand.
        bool TrainInside(Vector3 me) => trainStage == TrainStage.Truck || trainStage == TrainStage.Riding || trainStage == TrainStage.Halting || trainFloor >= 0 || trainHop >= 0 || trainStage == TrainStage.Standing && jobBag == 0 && Flat(me - TrainFoot).magnitude < 30;

        void TrainJob(float dt, Vector3 me, bool inside)
        {
            if (!RailReady) { if (jobT % 6 < dt) Hud.Say("Wait for it.", Hud.Gold, 2); return; } if (trainHop >= 0) return; float Near(Vector3 p) => Flat(me - p).magnitude; if (trainFuse > 0) FuseBurns(dt);
            if (jobWay == 0) { if (trainStage <= TrainStage.Halting) { JumpAcross(dt, me); return; } } else if (trainStage < TrainStage.Standing) { if (jobWay == 1) RedSignal(dt, me); else Flagman(dt, me); return; }
            if (trainStage != TrainStage.Standing) return;
            // She's standing still. The door, and what's behind it.
            var foot = TrainFoot; if (jobWay == 1) Brakeman(dt, me); if (jobWay == 2 && !mailOpen && !jobAlarm) { if (!jobTalking && trainBoss != null && Near(trainBoss.transform.position) < 3) JobButton("speech-balloon", () => { jobTalking = true; HandsOf(crewPartner).Set(PocketPet.Gesture.Kind.Clipboard); NpcLine(crewPartner, "Evening. Track inspection. There's a broken rail a mile up. You'll be here a minute.", 3.8f); StartCoroutine(Ask(0)); }, 0, Hud.Gold); return; }
            if (trainClear > 0) { trainClear -= dt; int left = (int)Mathf.Max(0, trainClear); BankNote((jobWay == 1 ? "LINE CLEAR IN  " : "ROLLING IN  ") + left / 60 + ":" + (left % 60).ToString("00"), trainClear < 15 ? Hud.Coral : Hud.Gold); if (trainClear <= 0) { SheGoes(); return; } }
            if (trainFloor < 0)
            {
                if (Near(foot) > 1.9f) return;
                if (!mailOpen) { if (trainFuse > 0) return; if (jobWay == 0) { if (HoldFor(dt, 1.6f, "bomb", "lock_pick")) SetCharge(); } else if (jobWay == 1 && HoldFor(dt, HasShot(1) ? 3.4f : 6.5f, "key", "lock_pick")) { mailOpen = true; railDoorGoal = 1; Sfx("lock_open", 0.9f); Mask(true); NpcLine(crewPartner, "In. I'll pull it shut behind you.", 2.6f); } return; }
                bool left = Array.Exists(trainTook, b => !b); if (left && bankMay > 0 && railDoorAt > 0.6f) JobButton("ladder", () => HopTo(RailRoomFloor, new Vector3(-0.8f, Town.MailFloor, Town.MailDoorZ)), 0, Hud.Mint); else if (left && bankMay > 0) railDoorGoal = 1; return;
            }
            if (trainFloor != RailRoomFloor) { if (!Edges(me)) JobButton("ladder", () => HopTo(-1, new Vector3(me.x, 0, Town.RailZ - 2.45f)), 0, Hud.Mint); return; }
            MailRoom(dt, me);
        }

        // ---------- Loud: across from the truck ----------

        void JumpAcross(float dt, Vector3 me)
        {
            var bed = crewCar == null ? me : crewCar.transform.position; if (trainStage == TrainStage.Off)
            {
                if (railRuns) { if (jobT % 7 < dt) Hud.Say("Let this one go by. We take the next.", Hud.Gold, 3); return; } if (crewCar == null || Flat(me - bed).magnitude > 4.2f) return;
                JobButton("delivery-truck", () => { trainStage = TrainStage.Truck; trainV = 0; trainWarned = false; You.ResetAll(); You.Mover = RailHold; Town.RailStep = (a, b) => false; Town.RailAboard = true; WayTraffic.Hold = true; Mask(true); Sfx("impactMetal_heavy_001", 0.4f); You.transform.rotation = Quaternion.Euler(0, 270, 0); Rig.Yaw = 300; TrainComes(); NpcLine(crewPartner, "Push up and " + Hand0.Name + " goes faster. Pull back, slower. Jump on the empty flatcar.", 5); }, 0, Hud.Gold); return;
            }
            if (trainStage == TrainStage.Truck)
            {
                // The driver holds her speed; you tell him a little more or a little less.
                float flat = OnCar(Town.TrainFlat, new Vector3(0, 0, 3.9f)).x, off = me.x - flat; float push = trainPush ?? (Hud.Stick != null ? Mathf.Clamp(Hud.Stick.Value.y, -1, 1) : 0); bool go = trainV > 0 || railNose < bed.x + 26; float want = go ? RailCruise + push * 5 : 0; trainV = Mathf.MoveTowards(trainV, want, dt * (trainV < 8 ? 4.6f : 3.4f));
                bool close = Mathf.Abs(off) < 7 && (bed.x > Town.RailCrossX + 22 || bed.x < Town.RailCrossX - 14); trainEase = Mathf.MoveTowards(trainEase, close ? 1 : 0, dt * 0.6f); RideTruck(dt, bed.x - trainV * dt, Mathf.Lerp(1293.2f, 1294.75f, Mathf.SmoothStep(0, 1, trainEase)));
                var p = crewCar.transform.TransformPoint(new Vector3(0.28f, 0, -1.95f)); p.y = 0.88f; You.transform.position = p; if (crewPartner != null) { var q = crewCar.transform.TransformPoint(new Vector3(-0.42f, 0, -1.35f)); q.y = 0.88f; crewPartner.transform.SetPositionAndRotation(q, Quaternion.Euler(0, 285, 0)); crewPartner.Play("idle", false, true); }
                if (go && !trainWarned) { trainWarned = true; NpcLine(crewPartner, "Here she comes! Hold on!", 2.5f); }
                if (go && trainV > 6 && Mathf.Abs(off) < 90 && (trainHint -= dt) <= 0 && Mathf.Abs(off) > 2.8f) { trainHint = 3.2f; Hud.Say(Mathf.Abs(off) > 40 ? "Wait for the flatcar. It's near the back." : off > 0 ? "It's ahead of you. Faster!" : "It's behind you. Slower!", Hud.Gold, 1.6f); }
                if (Mathf.Abs(off) < 3 && trainEase > 0.7f) { JobButton("man-running", () => { trainStage = TrainStage.Riding; trainWarned = false; job = JobPhase.Inside; HopTo(0, new Vector3(-0.75f, 1.11f, Mathf.Clamp(InCarSpace(Town.TrainFlat, You.transform.position).z, 0.9f, 6.9f))); Haptics.Hit(0.5f); if (crewPartner != null) NpcLine(crewPartner, "Go go go! We'll keep up!", 2.4f); }, 0, Hud.Mint); }
                if (bed.x < Town.RailW + 60 || railNose + Town.TrainLength < bed.x - 90) { NpcLine(crewPartner, "She's gone. We'll get the next one.", 3); LeaveBed(); }
                return;
            }
            // The truck keeps beside the mail car, with your partner in the back.
            float beside = TrainDoor.x + (trainStage == TrainStage.Halting ? 9.5f : 11); trainV = Mathf.Clamp((bed.x - beside) * 0.9f + (trainStage == TrainStage.Halting ? railTailV : railV), 0, 17); trainEase = Mathf.MoveTowards(trainEase, 0, dt * 0.6f); RideTruck(dt, bed.x - trainV * dt, Mathf.Lerp(1293.2f, 1294.75f, trainEase)); if (crewPartner != null) { var q = crewCar.transform.TransformPoint(new Vector3(0.1f, 0, -1.7f)); q.y = 0.88f; crewPartner.transform.SetPositionAndRotation(q, Quaternion.Euler(0, 300, 0)); crewPartner.Play("idle", false, true); }
            if (trainStage == TrainStage.Halting) { if (railTailV <= 0.01f && trainV < 0.4f) { trainStage = TrainStage.Standing; trainWait = 0; SetWaypoint(TrainFoot, "The side door"); bankMay = 99; NpcLine(crewPartner, "That's it, she's stopped! Side door, facing the road!", 3.4f); if (crewPartner != null) crewPartner.transform.SetPositionAndRotation(TrainFoot + new Vector3(2.3f, 0, -0.7f), Quaternion.Euler(0, 330, 0)); jobTrail.Clear(); jobTrail.Add(Flat(crewPartner != null ? crewPartner.transform.position : me)); } else { Edges(me); return; } return; }
            RoofTick(dt, me);
        }

        void RideTruck(float dt, float x, float z) { if (crewCar == null) return; var was = crewCar.transform.position; float slide = dt > 0 ? (z - was.z) / dt : 0; crewCar.AiGas = trainV > 3 ? 0.6f : 0; crewCar.Drive(new Vector3(x, 0.02f, z), Quaternion.Euler(0, 270 + Mathf.Clamp(slide * 4, -7, 7), 0), trainV, false); }

        /// Out of the bed and onto the road, to try it again.
        void LeaveBed() { trainStage = TrainStage.Off; trainV = 0; You.Mover = null; Town.RailAboard = false; Town.RailStep = null; WayTraffic.Hold = false; Unmask(); var at = crewCar.transform.position; EndJobQuietly(); You.ResetAll(); You.Place(new Vector3(at.x + 3.6f, 0, 1292.4f), 270); }

        /// From car to car: a hop, or a ladder, when you get to the end of one.
        bool Edges(Vector3 me)
        {
            if (trainFloor < 0 || trainFloor >= RailRoomFloor) return false; var f = RailFloors[trainFloor]; var q = InCarSpace(f.Car, me); bool narrow = f.Z1 - f.Z0 < 2, face = Vector3.Dot(Quaternion.Euler(0, Rig.Yaw, 0) * Vector3.forward, Vector3.left) > 0; bool on = trainFloor < 4 && q.z > f.Z1 - 1.3f && (!narrow || face), back = trainFloor > 0 && q.z < f.Z0 + 1.3f && (!narrow || !face); if (!on && !back) return false; if (on && trainFloor == 1 && !jobAlarm) return false;
            int to = trainFloor + (on ? 1 : -1); var t = RailFloors[to]; var land = new Vector3(to == 2 ? -0.35f : to == 3 ? 0 : to == 4 ? 0.3f : Mathf.Clamp(q.x, -0.6f, 0.6f), t.Y, on ? t.Z0 + 0.45f : t.Z1 - 0.45f); JobButton(t.Y > f.Y + 0.6f ? "ladder" : "man-running", () => HopTo(to, land), 0, Hud.Mint); return true;
        }

        void RoofTick(float dt, Vector3 me)
        {
            // Dutch, on his platform, with his hands suddenly up.
            if (!jobAlarm)
            {
                if (jobT % 8 < dt) Hud.Say(trainFloor == 0 ? "Forward, over the coil car." : "He hasn't seen you. Yet.", Hud.Gold, 2.4f); if (trainFloor != 1) { Edges(me); return; } var q = InCarSpace(Town.TrainCoil, me); if (q.z < 0.5f) { Edges(me); return; }
                JobButton("detective", () => { TrainAlarm(); WoundPose.On(trainGuard).Arms = WoundPose.Hands.Up; HandsOf(trainGuard).Set(PocketPet.Gesture.Kind.None); trainGuard.LookAt = You.transform.position + Vector3.up * 1.5f; trainGuard.transform.localRotation = Quaternion.Euler(0, 180, 0); NpcLine(trainGuard, "Whoa! Whoa! It's just old money, pal! Nobody even wants it!", 3.2f); trainWhen = HasShot(2) || Hand1.Skill > 0.8f ? 999 : 9; }, 0, Hud.Coral); return;
            }
            // You never looked at him closely, so you didn't know about the radio.
            if (trainWhen < 900 && (trainWhen -= dt) <= 0) { trainWhen = 999; scoreClock -= 35; NpcLine(trainGuard, "Forty, forty, we got people on the roof!", 3); Hud.Say("He had a radio. Thirty-five seconds gone.", Hud.Coral, 3); }
            if (trainGuard != null && trainFloor == 2 && !jobTied) { jobTied = true; WoundPose.On(trainGuard).Arms = WoundPose.Hands.Head; trainGuard.LookAt = null; trainGuard.Play("sitdown", false, true); }
            // The signal bridges are lower than you are.
            if (trainFloor == 3)
            {
                float next = 1e9f; foreach (float g in Town.RailGantries) { float d = me.x - g; if (d > -0.6f && d < next) next = d; } trainDuck -= dt; if (trainDuck > 0) crouched = true;
                if (next < 42 && trainDuck <= 0) { if (next > 0.8f) { if (next + railV * dt >= 42 || next + railV * dt >= 18 && next < 18) { Hud.Say("Signal bridge! Get down!", Hud.Coral, 1.6f); Buzz(); } JobButton("warning", () => { trainDuck = Mathf.Max(1.2f, next / Mathf.Max(3, railV) + 0.7f); crouched = true; }, 0, Hud.Coral); } }
                if (next < 0.4f && crouchNow < 0.45f && trainPull) { trainPull = false; Hurt(28, me); Haptics.Hit(1); Sfx("impactMetal_heavy_001", 0.9f); You.transform.position += Vector3.right * 1.6f; Hud.Say("Should have ducked.", Hud.Coral, 2); } else if (next > 6) trainPull = true; if (jobButtonUp) return;
            }
            if (trainFloor == 4)
            {
                if (trainFace() && HoldFor(dt, 2.0f, "wrench", "lock_pick")) { railCut = Town.TrainMail; railTail = railNose; railTailV = railV; trainStage = TrainStage.Halting; crouched = false; Sfx("impactMetal_heavy_001", 1); PlayClip(CarSound.Any("thud"), 0.7f); Haptics.Hit(0.7f); NpcLine(crewPartner, "She's loose! Look at that! They don't even know!", 3.4f); return; } if (jobButtonUp) return; if (jobT % 7 < dt) Hud.Say("Pull the pin and the rest of the train goes on without us.", Hud.Gold, 3);
            }
            Edges(me);
            // Nearly at the tunnel: somebody pulls the cord.
            if (CarX(Town.TrainMail) < Town.RailW + 210 && railCut >= 99) { railCut = Town.TrainMail; railTail = railNose; railTailV = railV; trainStage = TrainStage.Halting; scoreClock -= 25; crouched = false; Hud.Say("Dutch pulled the pin himself. He wants off.", Hud.Coral, 3); }
            bool trainFace() => Vector3.Dot(Quaternion.Euler(0, Rig.Yaw, 0) * Vector3.forward, Vector3.left) > 0;
        }

        /// No shop bell out here. Just a man with a watch at the next station.
        void TrainAlarm() { if (jobAlarm) return; jobAlarm = true; scoreClock = 190 + (HasShot(0) ? 15 : 0) - 8 * Mathf.Min(4, SC.times); jobGuardAt = 999; Sfx("ui_error_004", 0.5f); Buzz(); }

        void SetCharge()
        {
            trainFuse = 3.4f; var k = new Kit(); k.Box(Shapes.Mat(Shapes.Hex("#D8CDB4"), 0.2f), Vector3.zero, new Vector3(0.2f, 0.14f, 0.07f), 0, 0.5f, true, true); k.Box(Shapes.Mat(Shapes.Hex("#17191C"), 0.4f), new Vector3(0, 0.02f, -0.045f), new Vector3(0.1f, 0.07f, 0.02f), 0, 0.5f, true, true); k.Tube(Shapes.Glow(Shapes.Hex("#FF2E20")), new Vector3(0.03f, 0.03f, -0.06f), new Vector3(0.03f, 0.03f, -0.05f), 0.009f, 8); trainCharge = k.Build(railRoot, "Charge", false, true); trainCharge.transform.position = OnCar(Town.TrainMail, new Vector3(-1.6f, 1.86f, Town.MailDoorZ + 0.82f)); NpcLine(crewPartner, "Fire in the hole! Back up!", 2);
        }

        void FuseBurns(float dt)
        {
            int was = (int)(trainFuse / 0.5f); trainFuse -= dt; if ((int)(trainFuse / 0.5f) != was) Sfx("ui_click_002", 0.6f); if (trainFuse > 0) return; var at = trainCharge != null ? trainCharge.transform.position : TrainDoor + Vector3.up * 1.9f; if (trainCharge != null) { var f = trainCharge.GetComponent<MeshFilter>(); Destroy(trainCharge); } trainCharge = null;
            Puff(at); mailOpen = true; railDoorGoal = 1; var lk = railDoor != null ? railDoor.Find("Strong lock") : null; if (lk != null) lk.gameObject.SetActive(false); if (Flat(You.transform.position - at).magnitude < 2.6f && trainFloor < 0) { Hurt(16, at); Haptics.Hit(1); } if (!trainAwake) { trainAwake = true; if (trainClerk != null) { NpcLine(trainClerk, "Granite already?", 3); HandsOf(trainClerk).Set(PocketPet.Gesture.Kind.None); WoundPose.On(trainClerk).Arms = WoundPose.Hands.Up; } }
        }

        /// A small charge: a flash, sparks off the steel and a ball of grey smoke. Not the big one from the army.
        void Puff(Vector3 at)
        {
            var l = new GameObject("Charge flash").AddComponent<Light>(); l.transform.position = at + Vector3.back * 0.5f; l.type = LightType.Point; l.range = 14; l.intensity = 9; l.color = Shapes.Hex("#FFC97A"); l.shadows = LightShadows.None; Destroy(l.gameObject, 0.12f); PlayClip(Arms.Sound("shotgun"), 1); PlayClip(CarSound.Any("thud"), 0.9f); Bullets.Burst(at, Vector3.back, Vector3.back, Bullets.Kind.Metal, 1, Color.white);
            var smoke = Cloud("Charge smoke", at, null, false, 24); var m = smoke.main; m.duration = 0.2f; m.loop = false; m.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 2.4f); m.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 2.6f); m.startSize = new ParticleSystem.MinMaxCurve(0.5f, 1.4f); m.gravityModifier = -0.04f; m.startColor = new ParticleSystem.MinMaxGradient(new Color(0.42f, 0.41f, 0.39f, 0.8f), new Color(0.7f, 0.68f, 0.64f, 0.55f)); var e = smoke.emission; e.rateOverTime = 0; e.SetBursts(new[] { new ParticleSystem.Burst(0, 20) }); var sh = smoke.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.25f; FadePuff(smoke, 0.5f, 1.8f, new[] { (Color.white, 0f), (Color.white, 1f) }, new[] { (0f, 0f), (0.9f, 0.05f), (0.5f, 0.5f), (0f, 1f) }); smoke.Play(); Destroy(smoke.gameObject, 4);
        }

        // ---------- Quiet: a red signal ----------

        void RedSignal(float dt, Vector3 me)
        {
            if (trainStage == TrainStage.Off)
            {
                if (Flat(me - Town.RailSignalBox).magnitude > 2.2f) { if (jobT % 12 < dt) Hud.Say("The grey box under the signal bridge, across the tracks.", Hud.Gold, 3); return; }
                if (!trainBox) { if (HoldFor(dt, HasShot(3) ? 2 : 4, "key", "lock_pick")) { trainBox = true; Sfx("lock_open", 0.9f); NpcLine(crewPartner, "Green wire to the red post. No, the other red post.", 3); } return; }
                if (HoldFor(dt, 1.5f, "horizontal-traffic-light", null)) { railRed = true; Buzz(); Sfx("ui_confirmation_002", 0.7f); trainStage = TrainStage.Coming; trainWait = railRuns ? 0 : 5; Hud.Say("Red.", Hud.Coral, 2); NpcLine(crewPartner, "Now we wait. Stay low until she stops.", 3.2f); } return;
            }
            StopAt(dt, 1163); if (!trainStopped) return; trainStage = TrainStage.Standing; bankMay = 99; trainClear = 130 + 40 * Hand1.Skill + (HasShot(0) ? 15 : 0); SetWaypoint(TrainFoot, "The mail car");
            if (trainGuard != null) { trainGuard.transform.SetParent(railRoot, true); trainGuard.transform.SetPositionAndRotation(new Vector3(TrainFoot.x + 11, 0, Town.RailZ - 2.9f), Quaternion.Euler(0, 270, 0)); HandsOf(trainGuard).Set(PocketPet.Gesture.Kind.None); trainRound = new JewelPerson { Body = trainGuard, Role = "guard", Pause = 2, Leg = 0, Yaw = 200 }; NpcLine(trainGuard, "Red board. At this hour. I'll walk her.", 3); }
        }

        /// Brings the next train out of the tunnel and lets it stop with the side door at x.
        void StopAt(float dt, float door)
        {
            float stop = door + Town.MailDoorZ - Town.TrainOff(Town.TrainMail); if (!railRuns) { if ((trainWait -= dt) > 0) return; TrainComes(); } if (railNose > stop + 90) railStop = stop; if (railStop == null) { trainStopped = false; return; } trainStopped = railNose <= stop + 0.05f && railV < 0.02f;
        }

        /// Dutch and his flashlight, down one side of the train and back again.
        void Brakeman(float dt, Vector3 me)
        {
            var g = trainRound?.Body; if (g == null || jobAlarm) return; float x = TrainFoot.x, z = Town.RailZ - 2.9f; GuardWalk(dt, new[] { new Vector3(x - 17, 0, z), new Vector3(x + 26, 0, z) }, 1.15f, trainRound); bool same = trainFloor < 0 ? me.z < Town.RailZ : railDoorAt > 0.5f && Mathf.Abs(g.transform.position.x - TrainFoot.x) < 3; if (trainFloor < 0 && Sees(g, me, dt, same) || trainFloor == RailRoomFloor && same && (trainWoke += dt) > 2.2f) { trainRough = true; TrainAlarm(); scoreClock = 60; NpcLine(g, "Hey! HEY! Get away from there!", 2.6f); DutchDraws(); }
        }

        void DutchDraws() { var g = trainGuard; if (g == null) return; var at = g.transform.position; trainGuard = null; trainRound = null; Destroy(g.gameObject); at.y = 0; SpawnFoe(0, at, 4, 60, true, 1, 1, "Dutch"); }

        // ---------- In a vest: the flagman ----------

        void Flagman(float dt, Vector3 me)
        {
            var spot = new Vector3(Town.RailCrossX, 0, Town.RailZ); bool there = Flat(me - spot).magnitude < 7;
            if (trainStage == TrainStage.Off) { if (!there) { if (jobT % 12 < dt) Hud.Say("On the crossing, where he can see you.", Hud.Gold, 3); return; } trainStage = TrainStage.Coming; trainWait = 4; HandsOf(You.Look).Set(PocketPet.Gesture.Kind.None); NpcLine(crewPartner, "Lantern low, side to side. That means stop in any language.", 3.6f); return; }
            if (!railRuns && (trainWait -= dt) <= 0) TrainComes(); if (!railRuns) return; float ahead = railNose - Town.RailCrossX;
            if (!trainGave && ahead < 330 && ahead > 70) { if (there && HoldFor(dt, 2.2f, "triangular-flag", null)) { trainGave = true; railStop = 988 + Town.MailDoorZ - Town.TrainOff(Town.TrainMail); RailBlow("train_toot"); Hud.Say("He's braking.", Hud.Mint, 2.2f); HandsOf(You.Look).Set(PocketPet.Gesture.Kind.None); } else if (!jobButtonUp && jobT % 5 < dt) Hud.Say("Wave him down!", Hud.Coral, 2); if (jobButtonUp && (scoreHeld || jobHeld)) HandsOf(You.Look).Set(PocketPet.Gesture.Kind.Wave); return; }
            if (!trainGave) { if (ahead <= 70 && !trainWarned) { trainWarned = true; NpcLine(crewPartner, "He never saw us. There's another one behind him.", 3.2f); } if (ahead < -Town.TrainLength) { trainWarned = false; if (!railRuns) trainWait = 12; } return; }
            if (railV > 0.02f || railNose > railStop + 0.05f) return; trainStage = TrainStage.Standing; bankMay = Hand1.Skill > 0.8f ? 6 : 5;
            // The conductor climbs down to see what all this is about.
            trainBoss = Avatar.Spawn(railRoot, "Suit_Male", 1, 2, 3, 1, "Mr. Abernathy"); trainBoss.transform.SetPositionAndRotation(TrainFoot + new Vector3(1.6f, 0, -0.7f), Quaternion.Euler(0, 140, 0)); trainBoss.Play("idle", false, true); HandsOf(trainBoss).Set(PocketPet.Gesture.Kind.Watch); SetWaypoint(trainBoss.transform.position, "The conductor"); NpcLine(trainBoss, "Eleven minutes late. Eleven! What is it now?", 3.4f);
        }

        (int photo, string ask, string right, string wrongA, string wrongB)[] TrainQuiz => new[]
        {
            (4, "\"You're from the Exit 72 gang? What happened to these gates?\"", "New arms, red and white", "There aren't any gates", "They're yellow, sir"),
            (2, "\"And which of my men did you clear this with?\"", "Dutch, on the platform", "Earl, in the caboose", "Gus, in the cab"),
            (3, "\"Then you'll have been in the signal box. Which bridge is it under?\"", "The one at Cargo Road", "The tunnel mouth", "There's no box out here"),
        };

        void TrainSigns() { mailOpen = true; railDoorGoal = 1; trainClear = 75 + 30 * Hand1.Skill + (HasShot(1) ? 15 : 0); HandsOf(crewPartner).Set(PocketPet.Gesture.Kind.None); NpcLine(crewPartner, "We need to look under the floor. Five sacks out of the way, that's all.", 3.4f); }

        /// It went wrong at the door.
        void TrainPanic() { trainRough = true; if (trainBoss != null) { HandsOf(trainBoss).Set(PocketPet.Gesture.Kind.None); Scared.Start(trainBoss, Scared.Doing.Run, You.transform.position, trainBoss.transform.position + Vector3.left * 60, 20); trainBoss = null; } if (trainGuard != null) { trainGuard.transform.SetParent(railRoot, true); trainGuard.transform.position = new Vector3(OnCar(Town.TrainMail, new Vector3(0, 0, -9.6f)).x, 0, Town.RailZ - 2.6f); DutchDraws(); } mailOpen = true; railDoorGoal = 1; bankMay = 99; }

        /// The line is clear, or the inspection is over. She pulls out, with or without you.
        void SheGoes()
        {
            BankNote("", Color.white); trainClear = 0; railRed = false; railStop = null; RailBlow("train_toot"); if (trainFloor >= 0) { HopTo(-1, TrainFoot); Hud.Say("She's moving! Out!", Hud.Coral, 2.4f); } railDoorGoal = 0; bankMay = 0; if (jobBag <= 0) { NpcLine(crewPartner, "And there goes half a million dollars.", 3); trainStage = TrainStage.Off; EndJobQuietly(); }
        }

        // ---------- Inside the mail car ----------

        void MailRoom(float dt, Vector3 me)
        {
            var q = InCarSpace(Town.TrainMail, me); if (jobWay == 1 && !jobAlarm) railDoorGoal = Mathf.Abs(q.z - Town.MailDoorZ) < 1.4f ? 1 : 0.12f;
            // Walter sleeps through nearly anything.
            if (trainClerk != null && !trainAwake && !jobAlarm)
            {
                float d = new Vector2(q.x - 0.75f, q.z - 6.5f).magnitude; if (You.Run && You.Moving && d < 6 || d < 1.5f) trainWoke += dt; if (jobT % 9 < dt && d < 8) NpcLine(trainClerk, "Zzz... two bags for... Granite... zzz", 2.6f);
                if (trainWoke > 1.6f) { trainAwake = true; NpcLine(trainClerk, "Who... that's registered mail! That's a federal matter!", 3); if (jobWay == 1) { trainRough = true; TrainAlarm(); scoreClock = 60; DutchDraws(); } }
            }
            int best = -1; float near = 1.35f; for (int i = trainTook.Length - 1; i >= 0; i--) { if (trainTook[i] || i < 4 && !trainTook[i + 4]) continue; float d = new Vector2(q.x - 0.2f, q.z - Town.MailBags[i].z).magnitude; if (d < near) { near = d; best = i; } }
            if (best >= 0 && bankMay > 0)
            {
                if (!HoldFor(dt, jobWay == 0 ? 0.9f : 1.2f, "money-bag", null)) return; trainTook[best] = true; bankMay--; var bag = railCars[Town.TrainMail].Find("Bag " + best); if (bag != null) bag.gameObject.SetActive(false); int worth = 61000 + (best * 2377 + Save.day * 911) % 9000; jobBag += worth; jobTaken++; Sfx("jingle_money", 0.5f); Hud.Say("+$" + worth.ToString("N0"), Hud.Mint, 1.2f);
                if (!Array.Exists(trainTook, b => !b)) Hud.Say("That's all of it. Out!", Hud.Gold, 2.4f); else if (bankMay <= 0) NpcLine(crewPartner, "Five sacks, I said. He can count.", 2.8f); return;
            }
            if (Mathf.Abs(q.z - Town.MailDoorZ) < 1.2f && q.x < -0.1f) { if (jobTaken > 0) JobButton("man-running", () => { railDoorGoal = 1; HopTo(-1, TrainFoot); }, 0, Hud.Mint); else JobButton("ladder", () => { railDoorGoal = 1; HopTo(-1, TrainFoot); }); } else if (jobTaken == 0 && jobT % 8 < dt) Hud.Say("The cage, at the back.", Hud.Gold, 2.2f);
        }

        // ---------- Your partner, and the way home ----------

        /// While you're up there, they're in the truck or on the ground by the door.
        bool TrainPartner() { if (trainStage == TrainStage.Truck || trainStage == TrainStage.Riding || trainStage == TrainStage.Halting) return true; if (trainFloor >= 0 || trainHop >= 0) { if (crewPartner != null) crewPartner.Play("idle", false, true); return true; } return false; }

        /// From the maintenance road there's only one way back to town: east, to where Cargo Road begins.
        bool OffTheRoad(Vector3 from) => sc == 7 && from.z > 1285 && from.z < 1300 && from.x < 764;

        void TrainReset() { TrainOver(); trainStage = TrainStage.Off; for (int i = 0; i < trainTook.Length; i++) trainTook[i] = false; mailOpen = trainWarned = trainBox = trainGave = trainStopped = trainRough = trainAwake = false; trainPull = true; trainDuck = trainClear = trainWoke = trainV = trainFuse = trainHint = trainEase = trainWait = 0; trainWhen = 999; }

        void TrainOver()
        {
            if (trainStage == TrainStage.Off && trainFloor < 0 && trainHop < 0) return; OffTrain(); WayTraffic.Hold = false; crouched = false; trainStage = TrainStage.Off; trainClear = 0; trainFuse = 0; if (trainCharge != null) Destroy(trainCharge); trainCharge = null; railRed = false; railStop = null;
        }

        // ---------- The model ----------

        void TrainModel(ScoreSave s, Transform root)
        {
            var k = new Kit { Chart = true }; Material C(string h, float g = 0.1f) => Shapes.Mat(Shapes.Hex(h), g); var card = C("#D9C7A2"); var cut = C("#BFA97F"); var grey = C("#8E8A84"); var tar = C("#5A5C60"); var white = C("#F2F0E8"); var green = C("#8FA06A"); var yellow = C("#E9B92C", 0.3f); var steel = C("#C9CDD0", 0.8f); var tie = C("#4A3B30"); Vector3 At(float x, float y, float z) => OnTable(x, y, z); void B(Material m, float x0, float x1, float y0, float y1, float z0, float z1) { var a = At(x0, y0, z0); var b = At(x1, y1, z1); k.Box(m, (a + b) / 2, b - a, 0, 0.5f, true, true); }
            // Cargo Road, the track beside it, the crossing, a signal bridge, and a hill at each end with a hole in it.
            B(green, -1, 27, 0, 0.12f, 0, 16.4f); B(tar, -1, 27, 0.12f, 0.16f, 5.4f, 8.2f); for (int i = 0; i < 14; i++) B(white, i * 2 - 0.6f, i * 2 + 0.3f, 0.16f, 0.18f, 6.74f, 6.86f); B(tar, 15.2f, 17.4f, 0.12f, 0.17f, 8.2f, 16.4f); B(grey, -1, 27, 0.12f, 0.2f, 9.2f, 11.4f); for (int i = 0; i < 56; i++) B(tie, i * 0.5f - 0.9f, i * 0.5f - 0.68f, 0.2f, 0.24f, 9.45f, 11.15f); foreach (float z in new[] { 9.85f, 10.7f }) B(steel, -1, 27, 0.24f, 0.32f, z, z + 0.07f);
            foreach (float x in new[] { 0.4f, 25.6f }) { k.Dome(green, At(x, 0.1f, 10.3f), 0.085f, 0.062f, 24, 6); B(cut, x + (x < 5 ? 1.3f : -1.6f), x + (x < 5 ? 1.6f : -1.3f), 0.12f, 3.1f, 8.2f, 12.4f); B(C("#0A0A0C"), x + (x < 5 ? 1.55f : -1.64f), x + (x < 5 ? 1.64f : -1.55f), 0.2f, 2.3f, 9.4f, 11.2f); }
            foreach (float z in new[] { 8.9f, 11.7f }) k.Tube(steel, At(21, 0.12f, z), At(21, 2.6f, z), 0.004f, 6); k.Tube(steel, At(21, 2.6f, 8.9f), At(21, 2.6f, 11.7f), 0.005f, 6); k.Dome(C("#C8322B", 0.5f), At(21, 2.65f, 10.3f), 0.007f, 0.01f, 10, 4); B(C("#9BA1A6"), 21.4f, 22, 0.12f, 0.7f, 12, 12.4f); foreach (int e in new[] { -1, 1 }) { k.Tube(white, At(16.3f - e * 1.3f, 0.12f, 10.3f + e * 1.7f), At(16.3f - e * 1.3f, 1.4f, 10.3f + e * 1.7f), 0.003f, 6); k.Tube(C("#C9252B"), At(16.3f - e * 1.3f, 0.55f, 10.3f + e * 1.7f), At(16.3f + e * 0.9f, 0.55f, 10.3f + e * 1.7f), 0.003f, 6); }
            // The train in miniature: the engine, a boxcar, the mail car and the flatcar.
            float nose = 6.2f; foreach (int car in new[] { 0, 1, Town.TrainMail, Town.TrainCoil, Town.TrainFlat }) { var toy = new GameObject("Toy car " + car).transform; toy.SetParent(root, false); var steps = Town.TrainCarSteps(toy, car); while (steps.MoveNext()) { } foreach (var l in toy.GetComponentsInChildren<Light>()) Destroy(l.gameObject); const float S = 0.0088f; toy.localScale = Vector3.one * S; float wide = Town.TrainLens[car] * S / (OnTable(1, 0, 0) - OnTable(0, 0, 0)).x; toy.SetPositionAndRotation(At(nose + wide / 2, 0.32f, 10.3f), Quaternion.Euler(0, 270, 0)); nose += wide; ModelOwns(toy.gameObject); }
            void Pawn(float x, float z, string hex) { var m = C(hex, 0.5f); k.Cyl(m, At(x, 0.14f, z), 0.017f, 0.009f, 16); k.Tube(m, At(x, 0.26f, z), At(x, 0.9f, z), 0.011f, 14, true, 0.007f); k.Dome(m, At(x, 0.86f, z), 0.0115f, 0.021f, 12, 5); } if (s.approach == 0) { B(C("#E8E4DC", 0.4f), 19.2f, 21, 0.2f, 0.75f, 7.0f, 7.9f); Pawn(20.4f, 7.45f, "#B23A34"); } else if (s.approach == 1) Pawn(21.7f, 13.0f, "#22262E"); else Pawn(16.3f, 10.3f, "#E9B92C");
            if (s.approach >= 0)
            {
                var glow = Shapes.Glow(Shapes.Hex(s.approach == 0 ? "#FF7A3C" : s.approach == 1 ? "#5AB8FF" : "#FFC94A")); var gk = new Kit(); var way = s.approach == 0 ? new List<Vector3> { At(24.6f, 0.4f, 7.2f), At(20.4f, 1.0f, 7.45f), At(18.6f, 1.6f, 9), At(17.4f, 1.0f, 10.3f), At(15, 1.7f, 10.3f), At(12.6f, 2.0f, 10.3f), At(11.0f, 1.9f, 10.3f) } : s.approach == 1 ? new List<Vector3> { At(24, 0.35f, 6), At(23.2f, 0.35f, 12.8f), At(21.7f, 0.6f, 12.8f), At(17.2f, 0.4f, 12.6f), At(17.2f, 0.4f, 8.8f), At(12.8f, 0.4f, 8.8f) } : new List<Vector3> { At(18.6f, 0.35f, 6), At(16.3f, 0.35f, 7), At(16.3f, 0.6f, 10.0f), At(14.6f, 0.4f, 8.8f), At(12.8f, 0.4f, 8.8f) };
                for (int i = 0; i + 1 < way.Count; i++) { gk.Tube(glow, way[i], way[i + 1], 0.0045f, 6); gk.Dome(glow, way[i + 1] - Vector3.up * 0.004f, 0.008f, 0.011f, 8, 3); } ModelOwns(gk.Build(root, "The way", false));
            }
            ModelOwns(k.Build(root, "Model")); PinShots(root, new[] { (6.8f, 1.6f, 10.3f), (12.4f, 1.6f, 10.3f), (13.8f, 1.2f, 10.3f), (21.7f, 1.0f, 12.2f), (15.0f, 1.6f, 8.6f) });
        }
    }
}
