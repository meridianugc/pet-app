using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The cargo plane. Dolores comes in at seven and leaves at two with new money for the islands on a pallet in black wrap. Rob her on
    /// the ramp with a crowbar, talk the loadmaster out of it in a yellow vest, or climb into a crate, ride her up into the dark, open the
    /// ramp two thousand feet over the dunes and jump after half a million dollars.
    public partial class Life
    {
        enum CargoStage { Ground, Film, Aloft, Falling, Down }
        CargoStage cargoPhase; Transform cargoRoot, cargoPlane, cargoBox, cargoWing; System.Collections.IEnumerator cargoSteps; Workplace holdRoom, holdSet; readonly bool[] cargoFree = new bool[4]; readonly float[] cargoRoll = new float[4]; readonly List<Workplace.Loot> cargoBricks = new List<Workplace.Loot>();
        float holdLeft, cargoSpin, cargoFilm, cargoZone, cargoRamp = 1, cargoTalk, cargoDraw, cargoFall, cargoFled, cargoWalk; bool cargoArmed, cargoWarned, cargoCut, cargoWrong, cargoOpen, cargoOut, cargoAway, cargoRough, cargoFlown, cargoGo, cargoBoxCut, skyJump; int cargoFlownDay = -1; JewelPerson holdGuard; AudioSource cargoHum; Light cargoFlare; Vector3 cargoLand; Vector3? cargoCurb; float cargoCurbYaw;

        internal bool CargoHours => Save.minute >= 17 * 60 || Save.minute < 2 * 60;
        int CargoNight => Save.minute < 12 * 60 ? Save.day - 1 : Save.day;
        bool CargoHere => cargoFlownDay != CargoNight && (CargoHours || ScoreOn && sc == 6);
        Workplace HoldIn => holdRoom != null && ShopIn == holdRoom ? holdRoom : null;
        bool CargoRun => ScoreOn && sc == 6;
        /// The dunes, where Dune Road runs out into them.
        Vector3 CargoCurb() { if (!cargoAway) { BigScores[6].WaitYaw = 0; return new Vector3(543.4f, 0.07f, 1026); } if (cargoCurb == null) cargoCurb = CurbBy(new Vector3(-226, 0, -190), out cargoCurbYaw); BigScores[6].WaitYaw = cargoCurbYaw; return cargoCurb.Value; }

        ScorePlan CargoPlan() => new ScorePlan
        {
            Place = "Sky Cargo, Maple International", Job = "the Dolores job", From = "Badge with no name",
            Tip = "Sky Cargo has an old freighter called Dolores. In at five, out at two, every night. This week one of her pallets is new money for the islands, wrapped in black like everything else. One guard, one loadmaster, one big yellow handle. You could do it on the ground. Or you could do it over the dunes.",
            CaseHint = "Case it first. Go through the gate in the cargo yard fence after five and up her ramp: Dolores, the manifest, Gus the loadmaster, the ramp handle and the black pallets.", TalkTold = "an airplane",
            Shots = new[] { "Dolores", "The manifest", "Gus, the loadmaster", "The ramp handle", "The black pallets" }, Gear = new[] { 9000, 22000, 11000 }, WayName = new[] { "On the ramp", "Stowaway", "Ground crew" }, WayArt = new[] { "hammer", "parachute", "clipboard" },
            GearWhat = new[] { "two masks, two crowbars and a roll of duffel bags", "two parachutes, a freight crate that opens from the inside and a radio beacon", "two yellow vests, two pairs of ear defenders and a very good clipboard" },
            With = new[] { ScoreHand.Job.Muscle, ScoreHand.Job.Hacker, ScoreHand.Job.Face }, When = new[] { "after seven in the evening, before two", "after eleven at night, before two", "after seven in the evening, before two" },
            Opener = new[] { "Through the gap in the fence, over the taxi lane. Masks on inside.", "You ever been a package before? Me neither. Come on.", "Vest on. Walk like your back hurts and nobody pays you enough." },
            Time = way => CargoHere && (Save.minute < 2 * 60 || Save.minute >= (way == 1 ? 23 : 19) * 60), Front = () => Town.FreighterFoot, Wait = CargoCurb, Start = _ => Town.FreighterFoot,
            Snoop = () => HoldIn != null, Around = () => HoldIn != null || ShopIn == null && !InCar && cargoPlane != null && Flat(You.transform.position - Town.FreighterFoot).magnitude < 95, Spot = CargoShot, CanSee = (n, eye) => n == 0 == (HoldIn == null), Model = CargoModel,
        };

        (Vector3 at, float reach) CargoShot(int n)
        {
            var w = HoldIn; if (n == 0) return (Town.FreighterAt + new Vector3(6, 4.4f, 0), cargoPlane != null ? 90 : 0); if (w == null) return (Vector3.zero, 0);
            return n == 1 ? (w.ManifestAt, 4.5f) : n == 2 ? (w.People["loadmaster"].transform.position + Vector3.up * 1.4f, 6) : n == 3 ? (w.LeverAt, 4.5f) : (w.P0(4, 1.0f, (Workplace.HoldPallets[2] + Workplace.HoldPallets[3]) / 2), 9);
        }

        // ---------- She's in ----------

        void CargoTick()
        {
            float dt = Time.deltaTime; var me = InCar ? MePos : You.transform.position; bool home = Abroad.Here == null && (ShopIn == null || HoldIn != null), run = CargoRun; float far = home ? HoldIn != null ? 0 : Flat(me - Town.FreighterAt).magnitude : 9999;
            if (cargoRoot == null) { if (CargoHere && far < 330 || run && cargoPhase == CargoStage.Ground) CargoArrives(); }
            else if (!run && (far > 400 || !CargoHere && far > 60)) CargoGone();
            if (cargoSteps != null) { var clock = System.Diagnostics.Stopwatch.StartNew(); while (cargoSteps != null && clock.Elapsed.TotalMilliseconds < 3) if (!cargoSteps.MoveNext()) { cargoSteps = null; cargoPlane.gameObject.SetActive(true); } }
            if (cargoPlane != null && cargoPhase == CargoStage.Ground && far < 200) { cargoSpin = Mathf.MoveTowards(cargoSpin, 0, dt * 90); if (cargoSpin > 0) Town.FreighterProps(cargoPlane, cargoSpin * dt * 6); }
            HoldTick(dt, me, run);
        }

        void CargoArrives()
        {
            cargoRoot = new GameObject("Dolores and her corner").transform; cargoRoot.SetParent(Town.transform, false); cargoPlane = new GameObject("Dolores").transform; cargoPlane.SetParent(cargoRoot, false); cargoPlane.SetPositionAndRotation(Town.FreighterAt, Quaternion.Euler(0, Town.FreighterYaw, 0)); cargoPlane.gameObject.SetActive(false); cargoSteps = Steps();
            System.Collections.IEnumerator Steps() { var s = Town.FreighterSteps(cargoPlane); while (s.MoveNext()) yield return null; Town.FreighterApronThings(cargoRoot); yield return null; }
        }

        void CargoGone()
        {
            cargoSteps = null; if (cargoRoot != null) { foreach (var f in cargoRoot.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null && f.sharedMesh.name == Kit.KitMesh) Destroy(f.sharedMesh); Destroy(cargoRoot.gameObject); } cargoRoot = cargoPlane = null;
        }

        /// Up the ramp and down it again, on foot, with no door in the way.
        void HoldTick(float dt, Vector3 me, bool run)
        {
            var w = HoldIn; if (w == null)
            {
                if (cargoPhase == CargoStage.Falling || cargoPhase == CargoStage.Film) return; if (holdRoom != null) Stale(ref holdRoom, ref holdLeft); if (holdRoom == null) holdSet = null;
                if (ShopIn != null || InCar || cargoPlane == null || cargoSteps != null || cargoPhase != CargoStage.Ground || !CargoHere) return; float away = Flat(me - Town.FreighterFoot).magnitude; if (away > 34) return; holdLeft = 0;
                if (holdRoom == null) { Workplace.HoldStrong = CargoNight % 2 == 0 ? 2 : 3; holdRoom = Workplace.Build(transform, "hold", new Vector3(1160, 0, 180), true); } if (holdRoom.Unfinished) { var clock = System.Diagnostics.Stopwatch.StartNew(); do holdRoom.BuildSome(); while (holdRoom.Unfinished && clock.Elapsed.TotalMilliseconds < 3); }
                if (away > 1.8f) cargoArmed = true; if (away < 1.15f && cargoArmed && Save.wanted == 0) { cargoArmed = false; EnterHold(); }
                return;
            }
            holdLeft = 0; if (holdSet != w) DressHold(w); if (cargoPhase == CargoStage.Aloft) return;
            if (!(run && jobAlarm) && holdGuard != null) GuardWalk(dt, HoldRound(w), 0.8f, holdGuard);
            if (run || !w.People.TryGetValue("loadmaster", out var gus)) return; float was = cargoWalk; cargoWalk += dt; if (was < 2 && cargoWalk >= 2) NpcLine(gus, "Mind your toes on the rollers. You with the flower people?", 3.4f); if (was < 40 && cargoWalk >= 40) NpcLine(gus, "Well, look all you like. She's older than both of us.", 3.4f);
        }

        internal void EnterHold() { StepOver(holdRoom, 4, 1.7f, 0); MochiAway = true; if (Save.First("hold")) Toast("Dolores. Flowers, mattresses, and two pallets nobody wants to talk about."); }

        internal void LeaveHold()
        {
            if (cargoPhase != CargoStage.Ground) return; ShopIn = null; cargoArmed = false; HandsOf(You.Look).Set(PocketPet.Gesture.Kind.None); You.ResetAll(); You.Grid = null; var at = Town.FreighterFoot + new Vector3(1.9f, 0, 0); You.Place(at, 90); Rig.Mode = CameraRig.View.Overview; Rig.Bounds = Town.CamBounds; Rig.Focus = at; Rig.Yaw = 90; Rig.Pitch = 42; Rig.Distance = 22; Rig.FollowTarget = You.transform; Rig.Snap();
        }

        void DressHold(Workplace w)
        {
            holdSet = w; cargoWalk = 0; if (!w.Exit.Acts.Exists(a => a.Name == "Leave")) w.Exit.Add(new Act { Name = "Leave", Minutes = 0, OnDone = l => l.LeaveHold() });
            bool full = Save.day - Score(6).doneDay >= 7 || Score(6).doneDay > Save.day || CargoRun; foreach (var l in w.Loots) { l.Gone = !full; if (l.Thing != null) l.Thing.SetActive(full); } holdGuard = w.People.TryGetValue("guard", out var g) ? new JewelPerson { Body = g, Role = "guard", Pause = 3, Leg = 1, Yaw = 200 } : null; if (g != null) g.AutoLook = false; if (w.People.TryGetValue("loadmaster", out var gus)) HandsOf(gus).Set(PocketPet.Gesture.Kind.Clipboard);
        }

        static Vector3[] HoldRound(Workplace w) => new[] { w.P0(5.5f, 0, 6.2f), w.P0(5.5f, 0, 22.6f), w.P0(2.5f, 0, 22.6f), w.P0(2.5f, 0, 7.2f) };

        /// A pallet between you and him is as good as a wall.
        static bool HoldClear(Workplace w, Vector3 a, Vector3 b)
        {
            for (int n = 0; n < 4; n++) { if (w.Pallets[n] == null || !w.Pallets[n].gameObject.activeSelf) continue; var c = w.Pallets[n].position; for (int i = 1; i < 16; i++) { var p = Vector3.Lerp(a, b, i / 16f); if (Mathf.Abs(p.x - c.x) < 1 && Mathf.Abs(p.z - c.z) < 1.3f) return false; } }
            return true;
        }

        // ---------- The job ----------

        void CargoJob(float dt, Vector3 me, bool inside)
        {
            if (cargoPhase == CargoStage.Film) { TakeoffFilm(dt); return; } if (cargoPhase == CargoStage.Falling) return; if (cargoPhase == CargoStage.Down) { BoxTick(dt, me); return; }
            var w = HoldIn; if (w == null) return; if (cargoPhase == CargoStage.Aloft) { AloftTick(dt, me, w); return; }
            var gus = w.People["loadmaster"]; var g = holdGuard?.Body;
            if (!cargoWarned) { cargoWarned = true; bankMay = jobWay == 2 ? Hand1.Skill > 0.8f ? 6 : 5 : 99; jobSeen = 0; NpcLine(crewPartner, jobWay == 0 ? "Say when." : jobWay == 1 ? "Our crate's at the front, by the seats. Quick, while he's counting." : "He's the one with the clipboard. Let me start, you finish.", 3.2f); }
            float Near(Vector3 p) => Flat(me - p).magnitude;
            if (cargoDraw > 0 && jobAlarm && (cargoDraw -= dt) <= 0 && g != null && g.gameObject.activeSelf) { NpcLine(crewPartner, "He's got a gun!", 2.5f); HoldGuardDraws(w); }
            if (jobWay == 0 && !jobAlarm) { JobButton("detective", () => { Mask(true); Alarm(95 + (HasShot(0) ? 10 : 0) - 5 * Mathf.Min(4, SC.times)); HoldPanic(w); cargoDraw = HasShot(2) || Hand1.Skill > 0.8f ? 0 : 20; NpcLine(crewPartner, "Hands up, step back from the clipboard! This is a layover!", 3); }, 0, Hud.Coral); return; }
            if (jobWay == 1)
            {
                // Into the crate while nobody is looking, and up she goes.
                if (me.z > w.P0(0, 0, 21.8f).z) JobButton("package", () => { if (g != null && HoldClear(w, g.transform.position, You.transform.position) && Vector3.Angle(g.transform.forward, Flat(You.transform.position - g.transform.position)) < 50) { Hud.Say("Not while he's looking.", Hud.Coral, 2); return; } StartFilm(); }, 0, Hud.Gold); else if (jobT % 9 < dt) Hud.Say("Up front, by the seats.", Hud.Gold, 2.4f); return;
            }
            if (jobWay == 2 && !jobAlarm)
            {
                if (cargoTalk == 0) { if (!jobTalking && Near(gus.transform.position) < 3) JobButton("speech-balloon", () => { jobTalking = true; HandsOf(crewPartner).Set(PocketPet.Gesture.Kind.Clipboard); NpcLine(crewPartner, "Evening, Gus. Dispatch pulled one of your pallets. Weight's wrong.", 3.6f); StartCoroutine(Ask(0)); }, 0, Hud.Gold); return; }
                cargoTalk -= dt; BankNote("FUEL TRUCK'S DONE IN  " + (int)Mathf.Max(0, cargoTalk) / 60 + ":" + ((int)Mathf.Max(0, cargoTalk) % 60).ToString("00"), cargoTalk < 15 ? Hud.Coral : Hud.Gold); if (cargoTalk <= 0) { BankNote("", Color.white); NpcLine(gus, "Dispatch says they never heard of you two. HEY!", 3); Alarm(45); HoldPanic(w); }
            }
            // Which black pallet? The manifest says. Without it, you find out with a crowbar.
            for (int n = 2; n < 4; n++)
            {
                if (n == w.StrongIs ? cargoCut : cargoWrong) continue; var c = w.Pallets[n].position; if (Mathf.Abs(me.z - c.z) > 1.5f || Mathf.Abs(me.x - c.x) > 1.9f) continue; if (HasShot(1) && n != w.StrongIs) { if (jobT % 6 < dt) Hud.Say("Not this one. The manifest says position " + (w.StrongIs + 1) + ".", Hud.Gold, 2.2f); continue; }
                if (!HoldFor(dt, 2.2f, "hammer", null)) return; if (n == w.StrongIs) { cargoCut = true; w.Wrap.SetActive(false); Sfx("impactMetal_heavy_001", 0.6f); Hud.Say("New bills. Still smells like the printer.", Hud.Gold, 2.6f); } else { cargoWrong = true; Sfx("impactSoft_medium_000", 0.6f); Hud.Say("Water pumps. It's the other one.", Hud.Coral, 2.6f); } return;
            }
            if (!jobButtonUp) LootTick(dt, me, w, cargoCut, false);
        }

        /// Gus has read the paperwork, all of it, and he's in no hurry. Then he is.
        void GusSigns() { cargoTalk = 70 + 30 * Hand1.Skill + (HasShot(2) ? 15 : 0); HandsOf(crewPartner).Set(PocketPet.Gesture.Kind.None); NpcLine(crewPartner, "Black pallet, number " + (holdRoom.StrongIs + 1) + ". Cut it, load it, smile.", 3.2f); }

        (int photo, string ask, string right, string wrongA, string wrongB)[] CargoQuiz => new[]
        {
            (1, "\"Which one's heavy? I got four.\"", "The black one, position " + (holdRoom != null ? holdRoom.StrongIs + 1 : 3), "The flowers, position 1", "The mattresses, position 2"),
            (3, "\"You're gonna be running my ramp. How's she close?\"", "Yellow handle, left wall", "There's a button up front", "She shuts herself"),
            (0, "\"And who are we flying with tonight?\"", "Dolores", "Marlene", "Big Betty"),
        };

        void HoldPanic(Workplace w)
        {
            var me = You.transform.position; BankNote("", Color.white); partnerAt = null; var gus = w.People["loadmaster"]; HandsOf(gus).Set(PocketPet.Gesture.Kind.None); WoundPose.On(gus).Arms = WoundPose.Hands.Up; gus.Play("idle", false, true); var g = holdGuard?.Body; if (g == null) return; g.LookAt = me + Vector3.up * 1.5f; if (jobWay == 0) { WoundPose.On(g).Arms = WoundPose.Hands.Up; g.Play("idle", false, true); } else cargoDraw = 6;
        }

        void HoldGuardDraws(Workplace w) { var g = holdGuard?.Body; if (g == null) return; var at = g.transform.position; w.People.Remove("guard"); holdGuard = null; Destroy(g.gameObject); SpawnFoe(0, at, 4, 60, true, 1, 1, "Security"); }

        // ---------- Up ----------

        void StartFilm()
        {
            cargoPhase = CargoStage.Film; cargoFilm = 0; cargoFlownDay = CargoNight; Sfx("impactSoft_medium_001", 0.7f); HandsOf(You.Look).Set(PocketPet.Gesture.Kind.None); Beyond.Prepare(Town); PlayClip(CarSound.Clip("propstart"), 0.8f);
            cargoHum = new GameObject("Four engines").AddComponent<AudioSource>(); cargoHum.transform.SetParent(transform, false); cargoHum.clip = CarSound.Clip("propeller"); cargoHum.loop = true; cargoHum.spatialBlend = 0; cargoHum.volume = 0; cargoHum.pitch = 0.72f; if (cargoHum.clip != null) cargoHum.Play(); if (crewPartner != null) crewPartner.gameObject.SetActive(false);
        }

        /// The ramp comes up, four propellers catch, and she goes down the long runway with you in the freight.
        void TakeoffFilm(float dt)
        {
            const float Stand = 4.6f, All = 14.5f; float was = cargoFilm; cargoFilm += dt; float t = cargoFilm; You.ResetAll(); if (holdRoom != null) You.transform.position = holdRoom.P0(5.5f, 0, 24.4f); Hud.SetFight(true); if (cargoHum != null) cargoHum.volume = Mathf.MoveTowards(cargoHum.volume, 0.55f, dt * 0.25f); Vector3 eye, look; float fov;
            if (cargoPlane == null) { t = cargoFilm = All; eye = look = Vector3.zero; fov = 60; }
            else
            {
                cargoSpin = Mathf.MoveTowards(cargoSpin, 340, dt * 110); Town.FreighterProps(cargoPlane, cargoSpin * dt * 6);
                if (t < Stand) { Town.FreighterRamp(cargoPlane, Mathf.SmoothStep(1, 0, (t - 0.8f) / 3)); var a = Town.FreighterAt; eye = a + new Vector3(19.5f - t * 0.5f, 1.7f, -9.5f + t * 0.4f); look = a + new Vector3(4, 3.4f, 0); fov = 50; }
                else
                {
                    if (was < Stand) { var roar = AirSounds.Clip("takeoff"); if (roar != null) PlayClip(roar, 0.7f); Town.FreighterRamp(cargoPlane, 0); }
                    float s = t - Stand, x = 40 + 34 * s + 3.4f * s * s, up = Mathf.Max(0, s - 5.0f), y = 0.1f + up * up * 1.5f, nose = Mathf.Clamp(up * 9, 0, 11); cargoPlane.SetPositionAndRotation(new Vector3(x, y, Town.RunwayZ), Quaternion.Euler(-nose, 90, 0)); eye = new Vector3(258, 1.9f, Town.RunwayZ - 31); look = cargoPlane.position + new Vector3(3, 3, 0); fov = Mathf.Lerp(48, 40, s / 8);
                }
                Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Rig.Focus = look; Rig.Cam.fieldOfView = fov; Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye));
            }
            if (cargoFilm < All || holdRoom == null) return;
            // In the hold, in the dark, with the lid off.
            var w = holdRoom; if (cargoPlane != null) cargoPlane.gameObject.SetActive(false); cargoPhase = CargoStage.Aloft; cargoZone = 150; cargoRamp = 0; cargoOpen = false; w.HoldAloft(true); w.SetRamp(0); StepOver(w, 5.5f, 24.4f, 180); Hud.SetFight(false); if (crewPartner != null) { crewPartner.gameObject.SetActive(true); crewPartner.transform.position = w.P0(2.5f, 0, 24.8f); jobTrail.Clear(); jobTrail.Add(Flat(w.P0(4, 0, 24.6f))); NpcLine(crewPartner, "We're up. Stay behind the freight when he walks by. I'll call the drop.", 3.8f); }
            var gus = w.People["loadmaster"]; HandsOf(gus).Set(PocketPet.Gesture.Kind.None); gus.transform.SetPositionAndRotation(w.P0(1.95f, 0.48f + Sim.SitLift, 26.9f), Quaternion.Euler(0, 90, 0)); gus.Freeze("sitdown"); gus.LookAt = null; HandsOf(gus).Set(PocketPet.Gesture.Kind.Arms); if (holdGuard?.Body != null) { holdGuard.Body.transform.position = w.P0(5.5f, 0, 8); holdGuard.Leg = 0; holdGuard.Pause = 2; }
        }

        void AloftTick(float dt, Vector3 me, Workplace w)
        {
            // Red light, engines, and a floor that never quite holds still.
            w.HoldFlies(dt); const float dim = 0.42f; RenderSettings.ambientSkyColor *= new Color(dim * 1.15f, dim * 0.72f, dim * 0.66f); RenderSettings.ambientEquatorColor *= new Color(dim * 1.15f, dim * 0.72f, dim * 0.66f); RenderSettings.ambientGroundColor *= new Color(dim, dim * 0.6f, dim * 0.6f); RenderSettings.reflectionIntensity = 0.25f; if (cargoHum != null) cargoHum.volume = Mathf.MoveTowards(cargoHum.volume, Mathf.Lerp(0.26f, 0.5f, cargoRamp), dt * 0.3f);
            float Near(Vector3 p) => Flat(me - p).magnitude; var g = holdGuard?.Body; cargoZone -= dt; bool green = cargoZone <= 0;
            if (!cargoOpen)
            {
                if (cargoZone < -55) { cargoZone = 65; NpcLine(crewPartner, "We missed it. He's turning over the lake. One more pass.", 3.4f); } else if (green && cargoZone + dt > 0) { Sfx("ui_confirmation_002", 0.8f); Buzz(); NpcLine(crewPartner, "Green light! Those are the dunes!", 3); }
                int left = Mathf.CeilToInt(green ? 55 + cargoZone : cargoZone); BankNote((green ? "OVER THE DUNES  " : "THE DUNES IN  ") + left / 60 + ":" + (left % 60).ToString("00"), green ? Hud.Mint : Hud.Gold);
            }
            // The guard.
            if (g != null && !jobTied)
            {
                GuardWalk(dt, HoldRound(w), 0.85f, holdGuard); bool clear = HoldClear(w, g.transform.position, me); if (Sees(g, me, clear ? dt * (HasShot(0) ? 0.8f : 1) : dt, clear)) { cargoRough = true; NpcLine(g, "Hey! How did you get on my airplane?!", 2.6f); HoldGuardDraws(w); g = null; }
                else if (clear && Near(g.transform.position) < 1.5f && Vector3.Angle(g.transform.forward, Flat(me - g.transform.position)) > 95) { if (HoldFor(dt, 1.3f, "handshake", null)) { jobTied = true; HandsOf(g).Set(PocketPet.Gesture.Kind.None); WoundPose.On(g).Arms = WoundPose.Hands.Head; g.LookAt = null; g.Play("sitdown", false, true); Sfx("impactSoft_medium_000", 0.6f); Hud.Say("Buckled in.", Hud.Gold, 1.8f); } else holdGuard.Pause = Mathf.Max(holdGuard.Pause, 0.4f); return; }
            }
            // The handle by the ramp.
            if (!cargoOpen && Near(w.LeverAt) < 1.5f)
            {
                if (!green) { if (jobT % 5 < dt) Hud.Say("Not over the city. Wait for the green light.", Hud.Coral, 2.2f); }
                else { if (HoldFor(dt, 0.8f, "warning", null)) { cargoOpen = true; BankNote("", Color.white); Sfx("lock_open", 1); Buzz(); var gus = w.People["loadmaster"]; NpcLine(gus, "Wha... who's got my ramp?! WHO'S GOT MY RAMP?!", 3.4f); HandsOf(gus).Set(PocketPet.Gesture.Kind.None); WoundPose.On(gus).Arms = WoundPose.Hands.Up; } return; }
            }
            if (cargoOpen) { float was = cargoRamp; cargoRamp = Mathf.MoveTowards(cargoRamp, 1, dt * 0.3f); w.SetRamp(cargoRamp); if (was < 1 && cargoRamp >= 1) { PlayClip(CarSound.Any("thud"), 0.5f); NpcLine(crewPartner, "Let them roll!", 2.4f); } }
            // Four latches. The one nearest the ramp goes first, and what's behind it follows.
            for (int n = 0; n < 4 && !jobButtonUp; n++) if (!cargoFree[n] && Near(w.Latches[n].position) < 1.25f && HoldFor(dt, 0.9f, "locked", null)) { cargoFree[n] = true; w.Latches[n].localRotation = Quaternion.Euler(-72, 0, 0); Sfx("impactMetal_heavy_001", 0.6f); Buzz(); int still = 0; for (int i = 0; i <= w.StrongIs; i++) if (!cargoFree[i]) still++; Hud.Say(still == 0 ? "Nothing's holding it now but the ramp." : still + (still == 1 ? " more latch." : " more latches."), still == 0 ? Hud.Mint : Hud.Gold, 2); }
            if (cargoRamp >= 1) for (int n = 0; n < 4; n++)
                {
                    if (cargoRoll[n] < 0) continue; if (!cargoFree[n]) break; var p = w.Pallets[n]; bool ahead = false; for (int i = 0; i < n; i++) if (cargoRoll[i] >= 0) ahead = true; if (ahead && p.localPosition.z - w.Pallets[n - 1].localPosition.z < 3.4f) break;
                    if (cargoRoll[n] == 0) { PlayClip(CarSound.Any("rumble") ?? CarSound.Any("thud"), 0.4f); w.PalletGone(n); } cargoRoll[n] += dt * 3.6f; var at = p.localPosition; at.z -= cargoRoll[n] * dt; if (at.z < -0.6f) { at.y -= (0.4f - at.z) * dt * 4; p.localRotation = Quaternion.Euler(Mathf.Clamp((-0.6f - at.z) * -9, -70, 0), 0, 0); } p.localPosition = at;
                    // Out of its way.
                    if (Mathf.Abs(me.x - p.position.x) < 1.5f && me.z < p.position.z && p.position.z - me.z < 2.6f) { You.transform.position = w.P0(me.x < p.position.x ? 2.4f : 5.6f, 0, me.z - w.P0(0, 0, 0).z); Haptics.Hit(0.4f); }
                    if (at.z < -26) { cargoRoll[n] = -1; p.gameObject.SetActive(false); if (n == w.StrongIs) { cargoOut = true; cargoFall = Time.time; NpcLine(crewPartner, "That's our money leaving. After it!", 3); if (crewPartner != null) jobTrail.Clear(); } }
                }
            if (!cargoOut || jobButtonUp) return; float edge = me.z - w.P0(0, 0, 0).z; if (edge < 6) JobButton("parachute", SkyJump, 0, Hud.Mint); if (edge < 0.75f) SkyJump();
        }

        // ---------- Down ----------

        void SkyJump()
        {
            if (cargoPhase != CargoStage.Aloft) return; var w = holdRoom; cargoPhase = CargoStage.Falling; skyJump = true; BankNote("", Color.white); jobButtonUp = false; ShowScoreButton(null); ShopIn = null; ClearFoes(); gunOut = false; You.ResetAll(); You.Grid = null; You.gameObject.SetActive(false); HandsOf(You.Look).Set(PocketPet.Gesture.Kind.None); Rig.Bounds = Town.CamBounds;
            // The box is a few seconds ahead of you, over the sand.
            var from = new Vector3(-196, 720, -214); cargoLand = new Vector3(-326, 0, -226); cargoLand.y = Dunes.H(cargoLand.x, cargoLand.z); cargoBox = Instantiate(w.Pallets[w.StrongIs].gameObject, Town.transform).transform; cargoBox.name = "Strongbox"; cargoBox.gameObject.SetActive(true); cargoBox.SetPositionAndRotation(from + new Vector3(-46, -120, -4), Quaternion.Euler(0, 24, 0)); cargoFall = 0; MakeCanopy();
            cargoWing = new GameObject("Cargo parachute").transform; cargoWing.SetParent(cargoBox, false); cargoWing.localPosition = new Vector3(0, 1.4f, 0); cargoWing.localScale = new Vector3(0.1f, 0.9f, 0.3f); cargoWing.gameObject.AddComponent<MeshFilter>().sharedMesh = canopy; cargoWing.gameObject.AddComponent<MeshRenderer>().material = new Material(Shapes.Mat(Shapes.Hex("#EDE6D2"), 0.2f)); var lines = new GameObject("Lines"); lines.transform.SetParent(cargoWing, false); lines.AddComponent<MeshFilter>().sharedMesh = canopyLines; lines.AddComponent<MeshRenderer>().sharedMaterial = FM("#E9E6DC", 0.1f);
            cargoFlare = new GameObject("Beacon").AddComponent<Light>(); cargoFlare.transform.SetParent(cargoBox, false); cargoFlare.transform.localPosition = new Vector3(0, 2.1f, 0); cargoFlare.type = LightType.Point; cargoFlare.range = 26; cargoFlare.color = Shapes.Hex("#FF4A34"); cargoFlare.shadows = LightShadows.None; var k = new Kit(); k.Dome(Shapes.Glow(Shapes.Hex("#FF4A34")), new Vector3(0, 1.72f, 0), 0.12f, 0.2f, 14, 5); k.Build(cargoBox, "Lamp", false);
            cargoBricks.Clear(); cargoBoxCut = false; int at = 0; foreach (var l in w.Loots) if (l.Thing != null) cargoBricks.Add(new Workplace.Loot { Worth = l.Worth, Thing = FindBrick(at++) }); GameObject FindBrick(int n) { int seen = 0; foreach (Transform c in cargoBox) if (c.name.StartsWith("Bricks") && seen++ == n) return c.gameObject; return null; }
            // The driver has been sitting on Dune Road with the lights off since midnight.
            cargoAway = true; if (crewCar != null) { var spot = Plan.Wait(); crewCar.transform.SetPositionAndRotation(spot, Quaternion.Euler(0, Plan.WaitYaw, 0)); var turn = Quaternion.Euler(0, Plan.WaitYaw, 0); if (crewPartner != null) { var by = spot + turn * new Vector3(2.0f, 0, -0.6f); by.y = Town.GroundY(by.x, by.z, spot.y); crewPartner.transform.SetPositionAndRotation(by, turn); partnerAt = by; partnerYaw = Plan.WaitYaw + 90; partnerThere = true; jobTrail.Clear(); jobTrail.Add(Flat(by)); } }
            // You, falling.
            flyer = null; InPlane = true; flyCrashed = false; flyShake = 0; flyLook = flyLookUp = 0; flyWorst = 0; FlyViewOn(from, 270); FlySounds(true); if (flyEngine != null) flyEngine.volume = 0; if (flyIdle != null) flyIdle.volume = 0; flyBail = true; ghostDown = true; chuteOpen = false; chuteFull = chuteClock = chuteSwing = chuteLean = chuteArmed = 0; chutePos = from; chuteV = new Vector3(-42, -4, 0); chuteYaw = 266;
            chuteMan = Avatar.Spawn(transform, Save.body, Save.skin, Save.hair, Save.top, Save.bottom, "You", Save.under, Save.socks, Save.shoes); chuteMan.Play("jump"); chuteMan.Freeze("jump"); Shapes.RoundedBox(chuteMan.transform, new Vector3(0, 1.22f, -0.21f), new Vector3(0.34f, 0.46f, 0.16f), FM("#1F2A44", 0.2f), "Pack", false, 0.06f); foreach (int e in new[] { -1, 1 }) Shapes.RoundedBox(chuteMan.transform, new Vector3(e * 0.12f, 1.26f, 0), new Vector3(0.05f, 0.44f, 0.34f), FM("#15171C", 0.2f), "Harness", false, 0.02f); MakeChuteUi(); Haptics.Hit(0.6f);
            if (cargoPlane != null) { cargoPlane.gameObject.SetActive(true); Town.FreighterRamp(cargoPlane, 1); cargoPlane.SetPositionAndRotation(from + new Vector3(-9, 1.5f, 0), Quaternion.Euler(-2, 270, 0)); } Hud.Say("Steer for the red light.", Hud.Mint, 4);
        }

        /// While you're on your way down: Dolores goes on without her ramp shut, and the money drifts under a canopy of its own.
        void SkyTick(float dt)
        {
            if (cargoPlane != null && cargoPlane.gameObject.activeSelf) { cargoPlane.position += new Vector3(-74, 1.5f, 0) * dt; Town.FreighterProps(cargoPlane, 2000 * dt); float far = (cargoPlane.position - chutePos).magnitude; if (cargoHum != null) cargoHum.volume = 0.5f * Mathf.InverseLerp(900, 30, far); if (far > 1500) cargoPlane.gameObject.SetActive(false); }
            BoxFalls(dt);
        }

        void BoxFalls(float dt)
        {
            if (cargoBox == null || cargoWing == null) return; cargoFall += dt; var p = cargoBox.position; float high = p.y - cargoLand.y, full = Mathf.Clamp01((cargoFall - 3) / 2); cargoWing.localScale = new Vector3(Mathf.SmoothStep(0.1f, 1.15f, full), Mathf.Lerp(0.9f, 1.1f, full), Mathf.Lerp(0.3f, 1.15f, full)); float fall = Mathf.Lerp(Mathf.Min(48, 12 + cargoFall * 14), chuteOpen || high < 200 ? 8.5f : 15, full); if (skyJump == false) fall = Mathf.Max(fall, 14); var to = Flat(cargoLand - p); p += to * Mathf.Min(1, dt * fall / Mathf.Max(1, high)); p.y -= fall * dt;
            cargoFlare.intensity = Mathf.Repeat(Time.time, 1.1f) < 0.3f ? 9 : 2.5f; if (p.y > cargoLand.y) { cargoBox.SetPositionAndRotation(p, Quaternion.Euler(Mathf.Sin(cargoFall * 1.3f) * 7 * full, 24 + cargoFall * 4, Mathf.Cos(cargoFall * 1.1f) * 7 * full)); return; }
            cargoBox.SetPositionAndRotation(cargoLand + Vector3.up * 0.04f, Quaternion.Euler(0, 24 + cargoFall * 4, 0)); cargoWing.SetParent(transform, true); StartCoroutine(ClothDown(cargoWing, false)); cargoWing = null; PlayClip(CarSound.Any("thud"), 0.7f * Mathf.InverseLerp(260, 10, (cargoLand - chutePos).magnitude));
        }

        /// Feet on the sand.
        void SkyLanded(Vector3 at, float yaw, bool hard)
        {
            skyJump = false; InPlane = false; FlyViewOff(); FlySounds(false); if (cargoHum != null) Destroy(cargoHum.gameObject); cargoHum = null; You.gameObject.SetActive(true); if (hard) Save.hp = Mathf.Max(20, Save.hp - 30); var spot = Landing(at, false); You.ResetAll(); You.Place(spot, yaw); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Focus = spot; Rig.Yaw = yaw; Rig.Pitch = 22; Rig.Distance = 12; Rig.Snap();
            cargoPhase = CargoStage.Down; cargoFled = 0; GainXp(Skill.Fitness, 25); SetWaypoint(cargoLand, "The strongbox"); Hud.Say(hard ? "You came in hot, but you're walking." : "Down in one piece.", Hud.Gold, 2.6f); if (holdRoom != null) TakeDown(ref holdRoom); holdSet = null; holdGuard = null;
        }

        bool BoxLeft => cargoBricks.Exists(b => !b.Gone);
        bool AtBox(Vector3 me) => cargoBox != null && BoxLeft && Flat(me - cargoBox.position).magnitude < 9;

        /// The strongbox, open on the sand, with its red light going round.
        void BoxTick(float dt, Vector3 me)
        {
            BoxFalls(dt); if (cargoBox == null || cargoWing != null || InCar) return; cargoFlare.intensity = Mathf.Repeat(Time.time, 1.1f) < 0.3f ? 9 : 2.5f; if (!BoxLeft || Flat(me - cargoBox.position).magnitude > 2.6f) return;
            if (!cargoBoxCut) { if (!HoldFor(dt, 1.5f, "hammer", null)) return; cargoBoxCut = true; var wrap = cargoBox.Find("Black wrap"); if (wrap != null) wrap.gameObject.SetActive(false); Sfx("impactMetal_heavy_001", 0.6f); Hud.Say("New bills, and a little sand.", Hud.Gold, 2.4f); return; }
            if (!HoldFor(dt, 1.0f, "money-bag", null)) return; var b = cargoBricks.Find(q => !q.Gone); b.Gone = true; if (b.Thing != null) b.Thing.SetActive(false); jobBag += b.Worth; jobTaken++; Sfx("jingle_money", 0.5f); Hud.Say("+$" + b.Worth.ToString("N0"), Hud.Mint, 1.2f); if (BoxLeft) return; if (cargoRough) Save.wanted = Mathf.Max(Save.wanted, 1);
        }

        // ---------- Before and after ----------

        void CargoReset()
        {
            CargoOver(); cargoWarned = cargoCut = cargoWrong = cargoRough = cargoArmed = false; cargoTalk = cargoDraw = 0; for (int i = 0; i < 4; i++) { cargoFree[i] = false; cargoRoll[i] = 0; } if (holdRoom != null && holdRoom != ShopIn) { TakeDown(ref holdRoom); holdSet = null; }
        }

        void CargoOver()
        {
            cargoAway = cargoOpen = cargoOut = false; if (skyJump) { skyJump = false; InPlane = false; flyBail = false; FlyViewOff(); FlySounds(false); if (chuteMan != null) Destroy(chuteMan.gameObject); chuteMan = null; if (chuteUi != null) Destroy(chuteUi.gameObject); chuteUi = null; You.gameObject.SetActive(true); }
            if (cargoHum != null) Destroy(cargoHum.gameObject); cargoHum = null; if (cargoBox != null) Destroy(cargoBox.gameObject, 30); cargoBox = null; if (cargoWing != null) Destroy(cargoWing.gameObject); cargoWing = null; cargoFlare = null; cargoBricks.Clear(); if (cargoPhase != CargoStage.Ground) { cargoPhase = CargoStage.Ground; cargoRamp = 1; CargoGone(); if (holdRoom != null && holdRoom != ShopIn) { TakeDown(ref holdRoom); holdSet = null; } }
        }

        // ---------- The model ----------

        void CargoModel(ScoreSave s, Transform root)
        {
            var k = new Kit { Chart = true }; Material C(string h, float g = 0.1f) => Shapes.Mat(Shapes.Hex(h), g); var card = C("#D9C7A2"); var cut = C("#BFA97F"); var grey = C("#B7B4AE"); var tar = C("#5A5C60"); var white = C("#F2F0E8"); var yellow = C("#E9B92C", 0.3f); var black = C("#17191C", 0.7f); var sand = C("#E3C893"); Vector3 At(float x, float y, float z) => OnTable(x, y, z); void B(Material m, float x0, float x1, float y0, float y1, float z0, float z1) { var a = At(x0, y0, z0); var b = At(x1, y1, z1); k.Box(m, (a + b) / 2, b - a, 0, 0.5f, true, true); }
            // The apron, the taxi lane, the runway behind it, the yard with its fence, and the dunes in a tray of real sand.
            B(grey, -1, 19, 0, 0.12f, 0, 16.4f); B(tar, -1, 19, 0.12f, 0.16f, 13.6f, 16); for (int i = 0; i < 9; i++) B(white, i * 2.2f - 0.4f, i * 2.2f + 0.6f, 0.16f, 0.18f, 14.72f, 14.88f); B(tar, -1, 19, 0.12f, 0.15f, 3.4f, 4.8f); B(yellow, -1, 19, 0.15f, 0.17f, 4.06f, 4.14f); B(cut, 13, 19, 0.12f, 0.2f, 0, 3); B(card, 17.4f, 19, 0.2f, 1.7f, 0, 3); B(C("#5E3FA8", 0.3f), 17.35f, 17.42f, 1.1f, 1.45f, 0, 3); for (int i = 0; i < 13; i++) if (i < 3 || i > 4) k.Tube(black, At(13 + i * 0.35f, 0.2f, 3), At(13 + i * 0.35f, 0.75f, 3), 0.0016f, 4);
            for (float y = 0.35f; y < 0.8f; y += 0.18f) { k.Tube(black, At(13, y, 3), At(13.8f, y, 3), 0.001f, 4); k.Tube(black, At(14.7f, y, 3), At(17.3f, y, 3), 0.001f, 4); } B(card, 20.2f, 27, 0, 0.3f, 8.6f, 16.4f); B(sand, 20.35f, 26.85f, 0.3f, 0.36f, 8.75f, 16.25f); for (int i = 0; i < 7; i++) k.Dome(sand, At(21.2f + i * 13 % 7 * 0.78f, 0.34f, 9.7f + i * 0.93f), 0.055f, 0.022f + i % 3 * 0.008f, 18, 5); B(black, 23.4f, 23.9f, 0.5f, 0.85f, 12.6f, 13.2f); k.Dome(C("#C8322B", 0.4f), At(23.65f, 0.85f, 12.9f), 0.008f, 0.012f, 10, 4);
            // Dolores herself, one to a hundred and twenty.
            var toy = new GameObject("Dolores in miniature").transform; toy.SetParent(root, false); var steps = Town.FreighterSteps(toy); while (steps.MoveNext()) { } foreach (var l in toy.GetComponentsInChildren<Light>()) Destroy(l.gameObject); toy.localScale = Vector3.one * 0.0145f; toy.SetPositionAndRotation(At(7.4f, 0.13f, 8.6f), Quaternion.Euler(0, 270, 0)); ModelOwns(toy.gameObject);
            void Pawn(float x, float z, string hex) { var m = C(hex, 0.5f); k.Cyl(m, At(x, 0.14f, z), 0.017f, 0.009f, 16); k.Tube(m, At(x, 0.26f, z), At(x, 0.9f, z), 0.011f, 14, true, 0.007f); k.Dome(m, At(x, 0.86f, z), 0.0115f, 0.021f, 12, 5); } Pawn(10.8f, 9.4f, "#22262E"); Pawn(10.9f, 8.0f, "#E9B92C"); Pawn(14.5f, 1.5f, "#B23A34"); Pawn(14.0f, 1.2f, "#B23A34");
            if (s.approach >= 0)
            {
                var glow = Shapes.Glow(Shapes.Hex(s.approach == 0 ? "#FF7A3C" : s.approach == 1 ? "#5AB8FF" : "#FFC94A")); var gk = new Kit(); var way = new List<Vector3> { At(14.3f, 0.35f, 1.9f), At(14.3f, 0.35f, 6.6f), At(10.6f, 0.35f, 8.6f), At(9.2f, 0.75f, 8.6f) }; if (s.approach == 1) { way.Add(At(3.4f, 0.6f, 8.6f)); way.Add(At(1.6f, 0.4f, 11.6f)); way.Add(At(2.4f, 0.35f, 14.8f)); way.Add(At(12, 0.35f, 14.8f)); for (int i = 1; i <= 6; i++) way.Add(At(12 + i * 1.7f, 0.35f + Mathf.Sin(i / 6f * Mathf.PI * 0.62f) * 4.6f, 14.8f - i * 0.18f)); way.Add(At(23.65f, 1.0f, 12.9f)); }
                for (int i = 0; i + 1 < way.Count; i++) { gk.Tube(glow, way[i], way[i + 1], 0.0045f, 6); gk.Dome(glow, way[i + 1] - Vector3.up * 0.004f, 0.008f, 0.011f, 8, 3); } ModelOwns(gk.Build(root, "The way", false));
            }
            ModelOwns(k.Build(root, "Model")); PinShots(root, new[] { (3.4f, 1.6f, 8.6f), (11.2f, 0.9f, 7.4f), (10.9f, 1.0f, 8.0f), (9.6f, 0.9f, 9.2f), (7.4f, 1.0f, 8.6f) });
        }
    }
}
