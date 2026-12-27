using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What you do on the first two levels: pass for one of the crew, haul bags with a tug, swap somebody's
    /// suitcase, get the key to the floor below, wake the Lost Machine up and ride it. And the gargoyle upstairs.
    public partial class Life
    {
        const int VestTop = 107, TugRuns = 4, TugPay = 90; int SwapsADay => Save.underVote == 0 && (Save.underVoteDay == Save.day || Save.underVoteDay == Save.day - 1) ? 3 : 1;

        bool Dressed => Save.underTop >= 0;
        bool InVest => Dressed && Save.top == VestTop;
        float wakeNow; bool waking, cartRiding;

        void WireUnder(Workplace w)
        {
            w.St["lift"].Add(new Act { Name = "Take the elevator", Door = true, Dial = true, Minutes = 0, OnDone = l => l.UnderPanel(w) });
            if (w.UnderLevel == 1) WireBagWorks(w); else if (w.UnderLevel == 2) WireLostMachine(w); else if (w.UnderLevel == 3) WireBackRooms(w); else if (w.UnderLevel == 4) { WireCommission(w); WireIronDoor(w); } else if (w.UnderLevel == 5) WireBlock(w); else if (w.UnderLevel == 6) WireArk(w); else if (w.UnderLevel == 7) WireHangar(w); else if (w.UnderLevel == 8) WireNest(w);
            WirePhoto(w); LetThemIn(w);
        }

        // ---------- Bag Works ----------

        class TugRun { public int Next; public GameObject Mark; }
        TugRun tugRun; float calledOutAt; int calledOut, margeSaid;

        bool OnTug => under != null && under.PlayerTug != null && under.PlayerTug.Rider != null;

        void WireBagWorks(Workplace w)
        {
            wakeNow = 0; calledOut = 0;
            string Crew(LifeSave s) => InVest ? null : "Crew only. You'd need one of those yellow vests.";
            w.St["stairs"].Add(new Act { Name = "Go up the stairs", Door = true, Dial = true, Minutes = 0, OnDone = l => l.StartCoroutine(l.StairsUp()) });
            w.St["beltup"].Add(new Act { Name = "Ride the belt up", Minutes = 0, OnDone = l => l.StartCoroutine(l.BeltUp()) });
            w.St["vests"].Add(new Act { Name = "Put on a crew vest", Minutes = 1, Blocked = s => InVest ? "You're wearing one" : null, OnDone = l => l.PutOnVest() });
            w.St["vests"].Add(new Act { Name = "Hang the vest back up", Minutes = 1, Blocked = s => InVest ? null : "You aren't wearing one", OnDone = l => { l.HangUpVest(); l.Sfx2("ui_close_002"); } });
            w.St["tug"].Add(new Act { Name = "Drive the tug", Minutes = 0, Blocked = Crew, OnDone = l => l.StartTug(w) });
            w.St["dispatch"].Add(new Act { Name = "Read the run board", Minutes = 0, OnDone = l => l.Toast(l.RunsLeft > 0 ? "Gates A, then B, then C. $" + TugPay + " a run, " + l.RunsLeft + " left today. The tug's in the bay behind you." : "Every run is done for today.") });
            w.St["swap"].Add(new Act { Name = "Swap a suitcase", Minutes = 0, Blocked = s => Crew(s) ?? (s.underSwapDay == s.day && s.underSwaps >= SwapsADay ? "One a day. Any more and somebody counts." : null), OnDone = l => l.SwapDial() });
            w.St["coffee"].Add(new Act { Name = "Break room coffee", Minutes = 8, Main = Need.Energy, Gain = 110, Prop = "mug", Line = "Tastes like a tire." });
            w.St["keys"].Add(new Act { Name = "Take the key with the green tag", Minutes = 1, Anim = "pickup", Loop = false, Blocked = s => s.underKey ? "You already have it" : Crew(s),
                OnDone = l => { l.Save.underKey = true; Sfx("jingle_skill", 0.5f); l.Toast("A small brass key. The tag says 2, and somebody drew a lizard on the back. It'll fit the elevator."); } });
            w.Boss.Add(new Act { Name = "Talk to Marge", Minutes = 2, Main = Need.Social, Gain = 120, OnDone = l => l.TalkToMarge(w) });
        }

        void Sfx2(string name) => Sfx(name, 0.4f);

        int RunsLeft => Save.underRunDay == Save.day ? Mathf.Max(0, TugRuns - Save.underRuns) : TugRuns;

        void PutOnVest()
        {
            if (InVest) return; HangUpVest();
            Save.underTop = Save.top; Save.top = VestTop; You.Restyle(Save); Sfx("ui_pluck_001", 0.4f); calledOut = 0;
            Hud.Say("Nobody looks twice at a yellow vest.", Hud.Gold, 3);
        }

        void HangUpVest()
        {
            if (!Dressed) return;
            Save.top = Save.underTop; Save.underTop = -1; if (Save.underBottom >= 0) { Save.bottom = Save.underBottom; Save.underBottom = -1; } if (You != null) Robe.Off(You.Look); if (You != null && You.Look != null) You.Restyle(Save);
        }

        static readonly string[] CallOuts = { "Hey! You can't be down here.", "Passengers are upstairs. Go on.", "Where's your vest?", "I'm calling Marge.", "Are you lost? You look lost." };
        static readonly string[] MargeTips =
        {
            "New, huh? Tug's in the bay. Bags for A, B and C, in that order. Don't race it.",
            "The stairs by the lockers? Go up to the great hall. Nobody remembers who built them.",
            "Green tag key? That's for the old floor. Nobody's asked for it since I started.",
            "They spent years on a robot to do all this. It ate suitcases. They locked the door and hired us.",
            "At night you hear carts moving under the floor. Pipes, they said. Pipes don't have wheels.",
            "If a man in a grey suit asks, you never saw a door without a sign.",
        };

        void TalkToMarge(Workplace w)
        {
            string line = !InVest ? "Where's your vest? Lockers. Other end of the hall. Now." : MargeTips[margeSaid++ % MargeTips.Length];
            Hud.Reply(() => w.Boss.transform.position + Vector3.up * 2.1f, line, 5); Voice.Say(line, true, 2, 0.9f);
        }

        void UnderPlayTick(float dt)
        {
            if (under == null || under.Unfinished || ShopIn != under) return;
            if (under.UnderLevel == 1) { TugTick(dt); CrewTick(); } else if (under.UnderLevel == 3) BackRoomsTick(); else if (under.UnderLevel == 4) CommissionTick(dt); else if (under.UnderLevel == 5) BlockPlayTick(dt); else if (under.UnderLevel == 6) ArkPlayTick(dt); else if (under.UnderLevel == 7) HangarPlayTick(dt); else if (under.UnderLevel == 8) NestPlayTick(dt);
            CrowdTick();
        }

        /// The crew leave you alone in a vest. Without one they say so, and the third time somebody walks you to the elevator.
        void CrewTick()
        {
            if (InVest || FreeBelow || You.Current != null || Hud.Busy || Time.time < calledOutAt) return;
            var me = You.transform.position; Avatar near = null; float best = 6.5f;
            foreach (var who in under.Crowd) { if (who == null) continue; float d = (Flat(who.transform.position) - Flat(me)).magnitude; if (d < best) { best = d; near = who; } }
            if (near == null) return;
            calledOutAt = Time.time + 13; calledOut++; near.LookAt = You.Head;
            string line = calledOut >= 3 ? "Okay, that's it. Elevator. Come on." : CallOuts[(calledOut + Save.day + Mathf.FloorToInt(best * 3)) % CallOuts.Length];
            Hud.Reply(() => near != null ? near.transform.position + Vector3.up * 2.1f : me, line, 3.5f); Voice.Say(line, near.name.Contains("Female"), 1, 1);
            if (calledOut < 3) return;
            calledOut = 0; You.WalkTo(under.LiftStand);
            Toast("There are yellow crew vests in the locker room, right by the elevator.");
        }

        // ---------- The tug ----------

        float tugShoulder = -1, tugPitch;

        void StartTug(Workplace w)
        {
            if (OnTug) return;
            w.PlayerTug.Mount(You); if (!OnTug) return;
            Rig.FollowTarget = You.transform; Rig.Yaw = You.transform.eulerAngles.y;
            if (CameraRig.ThirdPerson || CameraRig.FirstPerson) { tugShoulder = Rig.ShoulderDistance; tugPitch = Rig.ShoulderPitch; Rig.ShoulderDistance = CameraRig.FirstPerson ? 5 : 5.7f; Rig.ShoulderPitch = CameraRig.FirstPerson ? 6 : 24; }
            tugRun = RunsLeft > 0 ? new TugRun() : null; MarkDock(w);
            if (Save.First("undertug")) Toast("Push the stick to drive. Stop on the green ring at each gate. Tap the bike picture to hop off.");
            else Toast(tugRun != null ? "First stop: " + Workplace.Docks[0].name + "." : "No runs left today, but the tug's yours.");
        }

        void StopTug()
        {
            if (under != null && under.PlayerTug != null) under.PlayerTug.Dismount();
            tugRun = null; ClearDockMark(); AirSounds.Ride("tug", 0); if (tugShoulder > 0) { Rig.ShoulderDistance = tugShoulder; Rig.ShoulderPitch = tugPitch; tugShoulder = -1; }
        }

        GameObject dockMark;
        void ClearDockMark() { if (dockMark != null) Destroy(dockMark); dockMark = null; }

        void MarkDock(Workplace w)
        {
            ClearDockMark(); if (tugRun == null) return;
            var at = w.O + Workplace.Docks[tugRun.Next].at; var glow = Shapes.Glow(Shapes.Hex("#4FE08A"));
            dockMark = new GameObject("Dock ring"); dockMark.transform.SetParent(w.transform, false); dockMark.transform.position = new Vector3(at.x, 0.03f, at.z);
            var k = new Kit(); for (int i = 0; i < 3; i++) { k.Ring(glow, Vector3.zero, 1.9f - i * 0.5f, 0.05f, 32); k.Ring(glow, Vector3.zero, 1.9f - i * 0.5f, 0.05f, 32, 0, 360, true); }
            // An arrow over it that you can see from across the hall.
            foreach (var turn in new[] { 0, 90 }) { var r = Quaternion.Euler(0, turn, 0); foreach (var s in new[] { 1, -1 }) k.Tri(glow, r * new Vector3(-0.5f * s, 3.7f, 0), r * new Vector3(0.5f * s, 3.7f, 0), new Vector3(0, 2.8f, 0), Vector2.zero, Vector2.right, Vector2.up); }
            k.Build(dockMark.transform, "Ring", false).transform.localPosition = Vector3.zero;
        }

        void TugTick(float dt)
        {
            var tug = under.PlayerTug; if (tug == null || tug.Rider == null) { if (tugRun != null) StopTug(); return; }
            AirSounds.Ride("tug", 0.25f + Mathf.Abs(tug.Speed) / 9); Save[Need.Fun] += dt * 0.15f * Mathf.Abs(tug.Speed);
            if (tug.Bumped > 0) { Sfx("ui_error_004", Mathf.Clamp01(tug.Bumped / 7)); Buzz(); tug.Bumped = 0; }
            if (dockMark != null) { dockMark.transform.rotation = Quaternion.Euler(0, Time.time * 50, 0); dockMark.transform.localScale = new Vector3(1, 1 + Mathf.Sin(Time.time * 3) * 0.06f, 1); }
            if (tugRun == null) return;
            var at = under.O + Workplace.Docks[tugRun.Next].at;
            if ((Flat(tug.transform.position) - Flat(at)).magnitude > 2.6f || Mathf.Abs(tug.Speed) > 1.2f) return;
            Sfx("ui_select_003", 0.6f); Burst(at + Vector3.up * 1.2f, Hud.Mint); AirSounds.Under("bags", 0.7f);
            string done = Workplace.Docks[tugRun.Next].name; tugRun.Next++;
            if (tugRun.Next < Workplace.Docks.Length) { Hud.Say(done + " done. Next: " + Workplace.Docks[tugRun.Next].name + ".", Hud.Mint, 2.5f); MarkDock(under); return; }
            if (Save.underRunDay != Save.day) { Save.underRunDay = Save.day; Save.underRuns = 0; }
            Save.underRuns++; Earn(TugPay, "Bag run"); Sfx("jingle_skill", 0.5f); Save.skills[(int)Skill.Driving] += 0.4f;
            tugRun = RunsLeft > 0 ? new TugRun() : null; MarkDock(under); Toast("Run done, $" + TugPay + ". " + (tugRun != null ? RunsLeft + " left today. Back to " + Workplace.Docks[0].name + "." : "That's the last one today."));
        }

        // ---------- Somebody's suitcase ----------

        static readonly (string name, Luggage.Kind kind, int look)[] SwapBags = { ("Hard shell", Luggage.Kind.Shell, 1), ("Old roller", Luggage.Kind.Soft, 4), ("Duffel", Luggage.Kind.Duffel, 2), ("Taped box", Luggage.Kind.Box, 0), ("Backpack", Luggage.Kind.Backpack, 3), ("Ski bag", Luggage.Kind.Skis, 5) };

        void SwapDial()
        {
            var items = new List<RadialDial.Item>();
            for (int i = 0; i < SwapBags.Length; i++)
            {
                var b = SwapBags[i]; int n = i;
                items.Add(new RadialDial.Item { Label = b.name, Sub = "Yours goes on the belt, this one comes off.", ModelKey = "underbag" + i, Model = p => { var k = new Kit(); Luggage.Add(k, b.kind, b.look, Vector3.zero, Quaternion.identity); return k.Build(p, "Bag", false); }, Pick = () => SwapFor(n) });
            }
            Hud.OpenDial("Which one?", items, new RadialDial.Options { Icon = "bag" });
        }

        void SwapFor(int n)
        {
            if (Save.underSwapDay != Save.day) { Save.underSwapDay = Save.day; Save.underSwaps = 0; }
            Save.underSwaps++; You.Look.Play("pickup", true, false); AirSounds.Under("bags", 0.7f);
            FoundInBag(Save.day * 7 + n * 13 + 5, false);
        }

        static readonly (string what, int cash)[] Loot =
        {
            ("Eleven snow globes, all of the same airport.", 60), ("An envelope of cash, and a thank you card.", 260), ("Somebody's whole sock collection. One hides a watch.", 140), ("A gold pen from a hotel that doesn't exist.", 110),
            ("Forty tiny shampoos.", 25), ("A camera with one picture on it: this belt, from above.", 170), ("A very nice coat. It sells itself.", 190), ("A brass lizard, heavy for its size.", 310),
        };

        void FoundInBag(int seed, bool old)
        {
            var (what, cash) = Loot[Mathf.Abs(seed * 31 + 7) % Loot.Length]; if (old) cash = cash * 3 / 2;
            Earn(cash, old ? "Lost suitcase" : "Swapped suitcase"); Save[Need.Fun] += 8; Sfx("ui_confirmation_002", 0.5f); Burst(You.Head, Hud.Gold); Toast(what + " Worth $" + cash + ".");
        }

        // ---------- The Lost Machine ----------

        void WireLostMachine(Workplace w)
        {
            wakeNow = Save.underPower ? 1 : 0; w.Wake(wakeNow);
            w.St["breaker"].Add(new Act { Name = "Throw the main switch", Minutes = 1, Anim = "pickup", Loop = false, Blocked = s => waking ? "Give it a second" : null, OnDone = l => l.StartCoroutine(l.WakeUp(w)) });
            w.St["ride"].Add(new Act { Name = "Ride the bag cart", Minutes = 0, Blocked = s => wakeNow < 1 ? "It's dead. The main switch is over by the desk." : null, OnDone = l => l.StartCoroutine(l.CartRide(w)) });
            w.St["plate"].Add(new Act { Name = "Step onto the stone lift", Door = true, Dial = true, Minutes = 0, OnDone = l => l.StartCoroutine(l.StatueUp()) });
            w.St["vent"].Add(new Act { Name = "Crawl into the vent", Minutes = 0, OnDone = l => l.StartCoroutine(l.Crawl(3)) });
            for (int i = 0; i < w.Lids.Count; i++)
            {
                int n = i; if (BagOpened(n)) w.Lids[n].localRotation = LidOpen;
                w.St["lost" + n].Add(new Act { Name = "Open the suitcase", Minutes = 1, Anim = "pickup", Loop = false, Blocked = s => BagOpened(n) ? "Empty. More turn up overnight, somehow." : null, OnDone = l => l.StartCoroutine(l.OpenLost(w, n)) });
            }
        }

        static readonly Quaternion LidOpen = Quaternion.Euler(108, 0, 0);
        bool BagOpened(int n) => Save.underBagDay == Save.day && (Save.underBags >> n & 1) != 0;

        IEnumerator OpenLost(Workplace w, int n)
        {
            if (BagOpened(n)) yield break;
            if (Save.underBagDay != Save.day) { Save.underBagDay = Save.day; Save.underBags = 0; }
            Save.underBags |= 1 << n; AirSounds.Under("latch", 0.8f);
            yield return Over(0.55f, t => { if (w != null) w.Lids[n].localRotation = Quaternion.Slerp(Quaternion.identity, LidOpen, Mathf.SmoothStep(0, 1, t)); });
            FoundInBag(Save.day * 11 + n * 5, true);
        }

        /// The switch goes over, and it comes on one piece after another, all the way to the back of the hall.
        IEnumerator WakeUp(Workplace w)
        {
            if (waking) yield break;
            waking = true; bool on = wakeNow < 0.5f; AirSounds.Under("breaker", 1); Buzz(); float from = wakeNow;
            if (on) Hud.Say("Come on, come on...", Hud.Gold, 2);
            yield return Over(on ? 6.5f : 1.2f, t => { if (w == null) return; wakeNow = Mathf.Lerp(from, on ? 1 : 0, t); w.Wake(wakeNow); });
            Save.underPower = on; waking = false;
            if (on) { Save[Need.Fun] += 15; Toast(Save.First("underwake") ? "It works. After all this time, it works. And there's an empty cart on the track." : "The machine hums."); }
        }

        IEnumerator CartRide(Workplace w)
        {
            if (garageRide || waking) yield break;
            BeginUnderRide(); BeltSeat(true); cartRiding = true; var cart = w.RideCarts[0]; float run = 0; bool yelled = false; CanLetGo("Get off");
            Hud.Say("Keep your arms inside the suitcase.", Hud.Gold, 2.5f); if (You.Hands != null) You.Hands.Set(PocketPet.Gesture.Kind.Rail, cart.position + Vector3.up, false);
            while (run < w.Rails.Length - 0.1f && !LetMeGo)
            {
                run = w.Rails.Advance(run, Mathf.Min(Time.deltaTime, Shooting ? 0.3f : 0.07f)); CartFrame(w, run);
                float v = w.Rails.Speed(run); AirSounds.Ride("cart", Mathf.InverseLerp(0, 20, v));
                if (!yelled && run > w.Rails.Lift + 10) { yelled = true; Hud.Say("WHOOOA!", Hud.Coral, 2); Buzz(); }
                yield return null;
            }
            AirSounds.Ride("cart", 0); w.PlaceCarts(0); cartRiding = false;
            UnderStand(w, w.RideGate, 0); bool whole = !LetMeGo; garageRide = false; if (!whole) { Hud.Say("Off. Off, off, off.", Hud.Gold, 2); yield break; } Save[Need.Fun] += 45;
            Hud.Say(Save.First("undercart") ? "That was never meant for people. Again!" : "Best way to lose a suitcase.", Hud.Gold, 2.5f);
        }

        void CartFrame(Workplace w, float run)
        {
            w.PlaceCarts(run); var cart = w.RideCarts[0]; float v = w.Rails.Speed(run);
            SitHere(cart.position + cart.up * 0.42f - cart.forward * 0.15f, cart.rotation);
            if (You.Hands != null) You.Hands.At = cart.position + cart.up * 0.75f + cart.forward * 0.4f;
            w.Rails.Eye(run, out var eye, out var look, out var upright, 2.6f, 1.95f);
            Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye, upright)); Rig.Cam.fieldOfView = 60 + Mathf.InverseLerp(5, 20, v) * 14; Rig.Focus = cart.position;
        }

        // ---------- The gargoyle ----------

        float stonyUntil; int stonySaid;

        void WireStony(Workplace w)
        {
            w.Stony.Add(new Act { Name = "Listen to it", Minutes = 1, Main = Need.Fun, Gain = 60, OnDone = l => l.StonySpeaks(w) });
        }

        void StonySpeaks(Workplace w)
        {
            var tips = new List<string>();
            if (Save.First("stony")) tips.Add("Psst. Don't scream. Everybody screams. You want to know what's under your feet?");
            else
            {
                if (!FoundWay(1)) tips.Add("The old stone at the end of the hall. Five little tiles with bumps on them. Spell what it tells you: where should you look?");
                if (!FoundWay(2)) tips.Add("The belt by carousel four goes through the wall. Bags don't mind it. Neither would you.");
                if (!FoundWay(4)) tips.Add("The hotel's elevator has three buttons and nine floors it won't admit to. Hold two at once. Don't let go.");
                if (!FoundWay(8)) tips.Add("Big blue friend out on the road? Red eyes? It wakes up at three in the morning. Bring a jacket.");
                if (tips.Count == 0 && !Save.underKey) tips.Add("There's a key with a green tag, down in Bag Works. The supervisor never looks at the vest twice.");
                if (tips.Count == 0 && !Save.underPower) tips.Add("The big machine isn't broken. Somebody just turned it off, and then everybody was too embarrassed to turn it on.");
                if (tips.Count == 0 && !BeenTo(3)) tips.Add("There's a loose vent in the west wall of the old bag floor. It hums. I don't like things that hum.");
                if (tips.Count == 0 && !BeenTo(4)) tips.Add("Lost in the yellow halls? Little lizards on the walls. Follow the noses. And don't run at the tall one.");
                if (tips.Count == 0 && OfficesFound < 4) tips.Add(new[] { "A red book, in the library. Pull it.", "Count the mops in the closet. The middle one isn't holding anything up.", "Nobody has ever wanted a D7 from that vending machine. Try it.", "Locker thirteen. It isn't a locker." }[FirstHidden]);
                if (tips.Count == 0 && (Save.underOffices & 16) == 0) tips.Add("There's a door down there with a name on it. I'd tell you whose, but I like you.");
                if (tips.Count == 0 && !BeenTo(5)) tips.Add("One of those offices has a safe, and one of those safes has a key with a five on it. There's a door it fits. It's made of iron.");
                if (tips.Count == 0 && !BeenTo(6)) tips.Add("There's a street with no sky, and at the end of it there's a subway with no city. Buy a ticket.");
                if (tips.Count == 0 && !BeenTo(7)) tips.Add("The man in the captain's hat, down by the train. He knows where the line really ends. He's bad at secrets.");
                if (tips.Count == 0 && !BeenTo(8)) tips.Add("Behind the cold tanks in the hangar the wall is cracked, and the crack breathes. Follow the lizard. Nose down.");
                if (tips.Count == 0 && Save.kingCrown == 0 && Save.kingState < 3) tips.Add("He wants his crown. It's in the Lost and Found with a tag on it. Don't polish it. He can tell.");
                if (tips.Count == 0 && PhotosFound < 8) tips.Add("There's a photo taped up on every floor. You're missing " + (8 - PhotosFound) + ". He took them himself, you know. He gets lonely.");
                if (tips.Count == 0 && Save.underEnd == 0) tips.Add("Eight photos. Go home, stand in front of your wall, and decide what sort of person you are.");
                if (tips.Count == 0) { tips.Add(Exposed ? "Forty people an hour. FORTY. They want me to do a voice." : Member ? "Nice robe. Is it itchy? It looks itchy." : "I hear you run the place now. About my window seat."); tips.Add("I used to have a rooftop. Now I have a zipper. Buckles, technically."); }
            }
            string line = tips[stonySaid++ % tips.Count]; float len = 1.5f + line.Length * 0.055f; stonyUntil = Time.time + len;
            Hud.Reply(() => w != null && w.Stony != null ? w.Stony.transform.position + Vector3.up * 1.75f : You.Head, line, len + 1); Voice.Say(line, false, 3, 0.55f, 0.9f); Save.underTalks++;
        }

        void StonyTick()
        {
            if (Hall.In == null || Hall.In != airHall || airHall.Stony == null) return;
            float talk = Time.time < stonyUntil ? Mathf.Abs(Mathf.Sin(Time.time * 11)) * Mathf.PerlinNoise(Time.time * 4, 2) * 1.3f : 0; airHall.StonyLook(You.Head, Mathf.Clamp01(talk), Time.deltaTime);
        }
    }
}
