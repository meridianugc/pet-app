using System;
using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// Act 1 of the armored suit story, in the mine: you wake up with a number, find out what melted salt can do, and build a
    /// suit out of dead tanks while the guards search. Each mission starts from its own beginning if you leave it halfway.
    public partial class Life
    {
        const int PitMissions = 6;          // 0 the road, 1 Number 41, 2 White fire, 3 Piece by piece, 4 The Mule, 5 Nine levels up
        Transform mineCell; float mineNight;    // 0 the lamps are up, 1 the night shift

        Vector3 Dig(float x, float z) => mine.MineNear(x, z);

        void StartPit() { mineRun.Clear(); mineCaught = false; if (Pit.next < 1) Pit.next = 1; mineRun.Push(PlayPit(Pit.next >= PitMissions ? 4 : Pit.next)); }

        void PitTick()
        {
            WarLight.Lamps = Mathf.MoveTowards(WarLight.Lamps, Mathf.Lerp(1, 0.62f, mineNight) * (1 - 0.72f * muleDark * (Mathf.PerlinNoise(Time.time * 7, 1) > 0.66f ? 0.45f : 1)), Time.deltaTime * (muleDark > 0 ? 3.5f : 0.6f));
            for (int guard = 0; guard < 40 && mineRun.Count > 0; guard++)
            {
                var top = mineRun.Peek(); bool more; try { more = top.MoveNext(); } catch (Exception e) { Debug.LogException(e); mineRun.Clear(); LeaveMine(); return; }
                if (mineRun.Count == 0 || mineRun.Peek() != top) continue; if (!more) { mineRun.Pop(); continue; } if (top.Current is IEnumerator inner) { mineRun.Push(inner); continue; } return;
            }
        }

        IEnumerator PlayPit(int m)
        {
            if (m == 1) yield return Number41(); if (Pit.next == 1) Pit.next = 2; if (!Shooting) Save.Write(); if (m <= 1) yield return PitCard("Number 41", "You have a number, a bunk and three people worth knowing");
            if (m <= 2) yield return WhiteFire(); if (Pit.next == 2) Pit.next = 3; if (!Shooting) Save.Write(); if (m <= 2) yield return PitCard("White fire", "Melted salt holds heat like a battery. Nobody else knows");
            if (m <= 3) yield return PieceByPiece(); if (Pit.next == 3) Pit.next = 4; if (!Shooting) Save.Write(); if (m <= 3) yield return PitCard("Piece by piece", "It's standing. Now somebody has to get inside it");
            if (m <= 4) yield return TheMule(); if (Pit.next == 4) Pit.next = 5; if (!Shooting) Save.Write(); if (m <= 4) yield return PitCard("The Mule", "It walks. Now it has to climb");
            if (m <= 5) yield return NineLevelsUp(); if (Pit.next == 5) Pit.next = 6; Pit.level = Pit.lost = 0; if (!Shooting) Save.Write(); yield return PitCard("Nine levels up", "You're out. Teo isn't"); LeaveMine(); while (true) yield return null;
        }

        /// The end of a mission: dark for a moment, what you've got now, and on.
        IEnumerator PitCard(string name, string line)
        {
            StoryChip(false); workOn = false; mineWatch = false; cuffed = true; yield return Curtain(1, 0.6f); Sfx("jingle_skill", 0.5f); Hud.Say(name + ". " + line, Hud.Gold, 4.2f); yield return PitWait(3.2f); cuffed = false;
        }

        static IEnumerator PitWait(float secs) { while ((secs -= Time.deltaTime) > 0) yield return null; }
        IEnumerator Says(Digger d, Who w, string line) { if (d == null || d.Look == null) yield break; d.Look.LookAt = You.Head; if (!d.Sit && d.There) d.Yaw = Quaternion.LookRotation(Flat(You.transform.position - d.Look.transform.position) + Vector3.forward * 0.001f).eulerAngles.y; yield return Tell(w, line, d.Look); if (d.Look != null) d.Look.LookAt = null; }
        IEnumerator ISay(string line) { yield return Tell(Me, line, muleOn ? null : You.Look); }

        /// Walk to a place.
        IEnumerator PitReach(string icon, string text, Vector3 at, float near = 1.6f) { Goal(icon, text); goalAt = at; while (Flat(You.transform.position - at).magnitude > near && !mineCaught) yield return null; }

        /// Stand somewhere and do something with the button, so many times.
        IEnumerator PitWork(string goalIcon, string goal, Vector3 at, float reach, string icon, string word, int hits, Action<int> each = null)
        {
            Goal(goalIcon, goal); goalAt = at; workAt = at; workReach = InMine || Lab.At != Lab.Level.Below ? reach : Mathf.Min(reach, 1.5f); workIcon = icon; workWord = word; workHits = hits; workDone = 0; workEach = each; workOn = true; while (workDone < hits && !mineCaught) yield return null; workOn = false; workSee = null;
        }

        void CutSparks(Vector3 at) { Bullets.Burst(at, Flat(You.transform.position - at).normalized + Vector3.up * 0.4f, Vector3.down, Bullets.Kind.Metal, 1.9f); WarLight.Flash(at, 6, 5, 0.12f); Sfx(Random_(0.5f) ? "metal_hit" : "shop_wrench", 0.4f); AirSounds.Under("hiss", 0.25f); }
        static bool Random_(float p) => UnityEngine.Random.value < p;

        IEnumerator PitLights(bool night) { mineNight = night ? 1 : 0; AirSounds.Under("breaker", 0.6f); yield return PitWait(0.8f); }

        /// Black to the bunk, and morning (or night) again.
        IEnumerator AtBunk(bool night)
        {
            mineNight = night ? 1 : 0; WarLight.Lamps = night ? 0.62f : 1; PutMineLoad(); You.ResetAll(); StepInto(mine, Dig(28.4f, 34), 0); Rig.Bounds = new Rect(mine.O.x - 60, mine.O.z - 60, mine.W + 120, mine.D + 120); mine.MineGate(night, true); mineCaught = false; mineSeen = 0; yield return null; yield return null;
        }

        // ---------- 2. Number 41 ----------

        IEnumerator Number41()
        {
            yield return AtBunk(false); SendTo(teo, Dig(29.6f, 35.4f), 200); teo.Look.transform.position = teo.Goal; AirSounds.Under("drip", 0.4f); yield return PitWait(0.6f); yield return Curtain(0, 1.6f);
            yield return Says(teo, Teo, "Easy. Slow. They hit you hard, back on the road."); yield return ISay("Where is this?");
            yield return Says(teo, Teo, "Nine levels down. It was a salt mine once. Now they bring dead tanks here, and we cut them up."); yield return Says(teo, Teo, "Nobody uses names. You're forty-one. I'm Teo. That part's a secret.");
            Sfx("under_alarm", 0.1f); AirSounds.Under("alarm", 0.35f); yield return PitWait(0.8f); mine.MineGate(true); Sfx("prison_door", 0.7f); yield return Says(teo, Teo, "That's the shift. Stay close and don't look at Rusk.");

            // Out to the hall, behind him.
            HangTorch(); SendTo(teo, Dig(34, 48.6f), 90); Goal("man-standing", "Follow Teo to the hall"); goalAt = null; yield return FollowTeo(2.4f); SendTo(teo, Dig(43.4f, 54.8f), 60); yield return FollowTeo(2.4f);
            yield return Says(teo, Teo, "Take the torch. Cut along the weld, not across it. Then the plate goes in the cart by the tunnel."); SendTo(teo, Dig(49.5f, 62), 180, false, PocketPet.Gesture.Kind.Lift);
            workSee = torchHung.transform.position; yield return PitWork("wrench", "Take the torch off the gas bottles", Dig(55.2f, 54.3f), 1.9f, "grab", "Take", 1); TakeTorch();
            for (int i = 0; i < 2; i++)
            {
                var at = i == 0 ? ByHulk(0, 0.45f, -2.75f) : ByHulk(0, -4.2f, 0.45f); HangPlate(0, i == 0 ? 0.9f : -3.42f, i == 0 ? -1.83f : 0); workSee = cutting.T.position;
                yield return PitWork("wrench", i == 0 ? "Hold Cut and burn along the chalk line" : "One more, off the back of the wreck", at, 2.0f, "fire", "Cut", 12, n => CutBite(n, 12)); yield return PitWait(0.35f); TakeMineLoad("plate");
                yield return PitWork("shopping-cart", "Drop it in the cart by the tunnel", Dig(20.6f, 48.9f), 2.0f, "drop", "Drop", 1); PutMineLoad(); Sfx("impactPlate_heavy_001", 0.9f); Haptics.Hit(0.6f);
                if (i == 0) { var rusk = diggers.Find(d => d.Name == Rusk.Name); if (rusk != null && Flat(rusk.Look.transform.position - You.transform.position).magnitude < 14) NpcLine(rusk.Look, "Faster, forty-one."); else Toast("That's how the plates leave: nobody counts what's under the salt"); }
            }
            AirSounds.Under("alarm", 0.3f); yield return PitWait(0.6f);

            // The mess: who to trust.
            SitDown(ines, mine.O + new Vector3(12.0f, 0, 22.48f), 0); SitDown(pike, mine.O + new Vector3(13.4f, 0, 27.12f), 180); SendTo(teo, Dig(15.8f, 22.2f), 270);
            yield return PitWork("fork-and-knife-with-plate", "Eat with the others", Dig(11.0f, 21.9f), 1.9f, "cup", "Sit", 1); Turn(You.Look, ines.Look.transform.position);
            yield return Says(ines, Ines, "You cut along the weld. Everybody else in here cuts across."); yield return Choose("Number twelve", "She doesn't look up from her bowl. \"So what were you, before?\"", ("I build things", "hammer", "The truth, and she'll like it"), ("I fix things", "wrench", "Close enough to the truth"), ("Nobody", "eyes", "Say nothing. She'll like that too"));
            Remember(new[] { "builder", "fixer", "quiet" }[Mathf.Clamp(chose, 0, 2)]); yield return Says(ines, Ines, chose == 0 ? "Good. So do I. Ines. They let me run the furnace, because the last three people blew it up." : chose == 1 ? "Then fix this: the furnace holds its heat all night with no fire under it. Tell me why. I'm Ines." : "Smart. I'm Ines. I run the furnace. Nobody listens over the noise in there.");
            yield return Says(ines, Ines, "The old man behind you is Pike. He can get things. The boy trusts everyone. Don't be the boy.");

            // Learning the guards: one round watched from the dark.
            yield return PitReach("eyes", "Find a dark spot by the hall and watch the guards", Dig(41.5f, 44.6f), 1.8f); SendTo(teo, Dig(40.2f, 45.6f), 80); yield return PitWait(1.2f);
            yield return Says(teo, Teo, "Four of them. Rusk goes round the pillars. He always turns the same way."); yield return Says(teo, Teo, "Bend low and they only see you up close. And they never look at somebody with empty hands.");
            yield return PitReach("bed", "Back to the bunks before they count", Dig(28.4f, 36), 2.4f); yield return PitLights(true); mine.MineGate(false); Sfx("prison_door", 0.7f); SendTo(teo, Dig(29.6f, 35.4f), 200); yield return PitWait(1.4f); yield return Says(teo, Teo, "One day done. How many have you got in you, forty-one?");
        }

        IEnumerator FollowTeo(float near) { while (!teo.There || Flat(You.transform.position - teo.Look.transform.position).magnitude > near + 1.4f) { goalAt = teo.Look.transform.position; if (Flat(You.transform.position - teo.Look.transform.position).magnitude > 11 && !teo.There) teo.Look.Play("idle", false, true); yield return null; } goalAt = null; }
        void Remember(string what) { if (!Pit.picks.Contains(what)) Pit.picks.Add(what); }
        bool Recalls(string what) => Pit.picks.Contains(what);

        // ---------- 3. White fire ----------

        IEnumerator WhiteFire()
        {
            yield return AtBunk(false); mine.MineGate(true, true); GetUp(ines); GetUp(pike); SendTo(ines, Dig(53.6f, 82.2f), 270); ines.Look.transform.position = ines.Goal; SendTo(pike, Dig(14.4f, 26.6f), 90); SendTo(teo, Dig(56.6f, 72.4f), 180); teo.Look.transform.position = teo.Goal; yield return Curtain(0, 0.9f);
            yield return PitReach("fire", "Find Ines at the furnace", Dig(54.4f, 80.8f), 2.4f); yield return Says(ines, Ines, "Forty-one. Good. I told Rusk I need somebody who can lift."); yield return Says(ines, Ines, "Put your hand near that pot. The fire went out six hours ago.");
            yield return ISay("It should be cold."); yield return Says(ines, Ines, "It should. Salt drinks heat when it melts, and it keeps it. Bring me two clean blocks and I'll show you.");
            for (int i = 0; i < 2; i++)
            {
                yield return PitWork("ice", i == 0 ? "Take a clean block of salt" : "And one more", Dig(62.4f, 80.6f), 2.0f, "grab", "Lift", 1); TakeMineLoad("salt");
                yield return PitWork("fire", "Drop it in the pot", Dig(52.9f, 81.0f), 2.0f, "drop", "Drop", 1); PutMineLoad(); var pot = mine.O + new Vector3(50.6f, 2.4f, 81.6f); Bullets.Burst(pot, Vector3.up, Vector3.down, Bullets.Kind.Metal, 1.8f); WarLight.Flash(pot, 9, 7, 0.35f); AirSounds.Under("hiss", 0.6f);
            }
            var stir = mine.O + new Vector3(50.6f, 2.5f, 81.6f); yield return PitWork("fire", "Stir it until it runs like water", Dig(52.9f, 81.0f), 2.0f, "redo", "Stir", 9, n => { WarLight.Flash(stir, 6 + n, 2 + n * 0.8f, 0.3f); AirSounds.Under("works", 0.12f); if (n % 3 == 0) Bullets.Burst(stir, Vector3.up, Vector3.down, Bullets.Kind.Metal, 1.2f); });
            yield return Says(ines, Ines, "Now pour it in here. It's a shell case off one of their tanks. Don't breathe."); yield return PitWork("test-tube", "Pour the melt into the case", Dig(52.9f, 81.0f), 2.2f, "bottle", "Pour", 1); TakeMineLoad("cell"); WarLight.Flash(You.transform.position + Vector3.up, 8, 9, 0.4f); AirSounds.Under("hiss", 0.7f);
            yield return ISay("It weighs as much as a dog, and I can feel it through the gloves."); yield return Says(ines, Ines, "That's a day of furnace in a can. A battery you could melt a truck with. If somebody was brave, or stupid.");
            yield return Says(ines, Ines, "There's a steel door past the salt racks. Sixty years shut. Nobody has the key. Go and be stupid. Teo will keep the guard busy.");
            var guard = diggers.Find(d => d.Guard && d.Name == "Guard"); SendTo(teo, Dig(57.4f, 66), 180); if (guard != null) { guard.Round = new[] { Dig(56.8f, 64.4f), Dig(57.6f, 63.4f) }; guard.Leg = 0; SendTo(guard, guard.Round[0]); }

            // The door.
            var door = Dig(65.2f, 79); float round = 0; yield return PitWork("locked", "Take the can to the steel door", door, 1.7f, "charge", "Pour", 1); cuffed = true; Turn(You.Look, mine.MineDoorAt); PutMineLoad(); Sfx("suit_light", 0.5f); AirSounds.Under("hiss", 0.8f);
            while (round < 1) { round += Time.deltaTime / 5.2f; mine.MineBurn(round, 1); var p = mine.MineBurnAt(round); if (Random_(Time.deltaTime * 26)) Bullets.Burst(p, Vector3.left, Vector3.right, Bullets.Kind.Metal, 1.6f); WarLight.Flash(p, 9, 8, 0.12f); if (Random_(Time.deltaTime * 1.6f)) AirSounds.Under("hiss", 0.5f); yield return null; }
            yield return PitWait(0.7f); Sfx("metal_hit", 0.8f); for (float t = 0; t < 1; t += Time.deltaTime / 0.75f) { mine.MineBurn(1, 1 - t * 0.2f); mine.MineDoorFalls(t * t * 0.999f); yield return null; }
            mine.MineDoorFalls(1); Sfx("blast", 0.25f); Sfx("impactPlate_heavy_001", 1); Haptics.Hit(1); Rig.KickBy(1.6f, 0.6f); Bullets.Burst(mine.MineDoorAt + new Vector3(1.4f, -0.9f, 0), Vector3.up, Vector3.down, Bullets.Kind.Stone, 2); cuffed = false; StartCoroutine(CoolDoor()); Pit.door = true;
            yield return ISay("It went through three inches of steel. Like butter."); yield return PitReach("light-bulb", "See what's behind it", Dig(79.5f, 79), 3); yield return PitWait(0.6f); yield return ISay("A workshop. Benches, chains, a hoist. And nobody's been in here since before I was born.");
            SendTo(ines, Dig(77.5f, 79.6f), 90, true); while (!ines.There && Flat(ines.Look.transform.position - You.transform.position).magnitude > 4) yield return null; yield return Says(ines, Ines, "They don't know it's here. Do you understand what that means?");
            yield return Choose("The room nobody knows about", "Ines looks at the hoist, then at the can, then at you.", ("Armor", "shield", "Tank plate, piston arms, and that thing on the back"), ("A way out", "door", "Straight through their front gate"), ("Both", "fire", "One is the other")); Remember(new[] { "armor", "out", "both" }[Mathf.Clamp(chose, 0, 2)]);
            yield return Says(ines, Ines, chose == 0 ? "Armor. Out of dead tanks. You're either the smartest person in this hole or the worst." : chose == 1 ? "Nine levels, forty guards. You'd have to be wearing a tank." : "Then we need plate, pistons, and a great many quiet nights."); yield return Says(ines, Ines, "I'll hang a blanket over the hole. Tonight we start.");
        }

        IEnumerator CoolDoor() { for (float t = 0; t < 1 && mine != null; t += Time.deltaTime / 9) { mine.MineBurn(1, 0.8f * (1 - t)); yield return null; } if (mine != null) mine.MineBurn(1, 0); }

        // ---------- 4. Piece by piece ----------

        IEnumerator PieceByPiece()
        {
            yield return AtBunk(true); if (!Pit.door) Pit.door = true; if (!mine.MineDoorOpen) mine.MineDoorFalls(1); GetUp(ines); SendTo(ines, Dig(81.0f, 77.2f), 60, false, PocketPet.Gesture.Kind.Repair); ines.Look.transform.position = ines.Goal; GetUp(pike); SendTo(pike, Dig(30.2f, 40.4f), 250); pike.Look.transform.position = pike.Goal; SendTo(teo, Dig(29.6f, 35.4f), 200); teo.Look.transform.position = teo.Goal;
            var night = diggers.Find(d => d.Guard && d.Name == "Guard"); if (night != null) { night.Round = new[] { Dig(50.5f, 75.5f), Dig(57.4f, 66), Dig(46, 60), Dig(41, 53), Dig(57.4f, 66) }; night.Leg = 0; SendTo(night, night.Round[0]); }
            yield return Curtain(0, 0.9f); yield return Says(teo, Teo, "The lock on the gate's been broken since spring. They think it's fixed, because I told them I fixed it."); yield return Says(teo, Teo, "They search at night. If they see you carrying anything, drop your eyes and pray.");

            // Pike wants something before he gives something.
            if (!Pit.built.Contains("Tips"))
            {
                yield return PitReach("handshake", "Talk to Old Pike by the gate", Dig(29.0f, 40.6f), 1.8f); yield return Says(pike, Pike, "Torch tips? I know where. The guards' room, on the shelf, past the short tunnel. You bring me their tobacco, you keep the tips.");
                yield return PitCarry("tips", "The torch tips, on the guards' table", Dig(51.6f, 28.4f), "Take", "Back to Pike with it", Dig(29.0f, 40.6f), "smoke", "Trade"); Pit.built.Add("Tips"); yield return Says(pike, Pike, "Ha. Rusk's own tobacco. Cut whatever you like, forty-one. I'm deaf as well as old.");
            }
            var stand = Dig(83.5f, 76.6f);
            if (!Pit.built.Contains("Legs")) { yield return PitCarry("legs", "Track guards for the legs, off the wreck in the hall", ByHulk(1, -4.2f, 0.45f), "Cut", "Carry them through the hole in the door", stand, "wrench", "Fit", 10, 1, -3.42f, 0); PutOn("Legs"); yield return Says(ines, Ines, "It can stand. That's more than most of us."); }
            if (!Pit.built.Contains("Chest")) { yield return PitCarry("plate", "Front plate, off the cut tank", ByHulk(0, -1.25f, -2.75f), "Cut", "Back to the workshop", stand, "wrench", "Fit", 11, 0, -0.8f, -1.83f); PutOn("Chest"); yield return Says(ines, Ines, "Hold it there. Higher. Now it has a heart to protect."); }
            if (!Pit.built.Contains("ArmR"))
            {
                yield return PitCarry("arm", "A piston, hidden in the scrap cart on the far loop", Dig(92.6f, 31), "Take", "Back to the workshop", stand, "wrench", "Fit"); PutOn("ArmL"); PutOn("ArmR");
                yield return Choose("One thing more than the others", "There's enough good steel for one part to be better than it has to be.", ("Thicker plates", "shield", "Takes more hits on the way up"), ("A stronger arm", "boxing-glove", "Goes through gates faster"), ("A longer cell", "fire", "Runs hot for longer before it dies")); foreach (var w in new[] { "plates", "arm", "cell" }) Pit.picks.Remove(w); Remember(new[] { "plates", "arm", "cell" }[Mathf.Clamp(chose, 0, 2)]); MuleShape(); Sfx("metal_hit", 0.6f);
            }
            if (!Pit.built.Contains("Head")) { yield return PitWork("hammer", "Hammer the helmet shut on the anvil", Dig(86.4f, 75.9f), 1.8f, "wrench", "Hit", 8, n => { var a = mine.O + new Vector3(86.6f, 0.75f, 77); Bullets.Burst(a, Vector3.up, Vector3.down, Bullets.Kind.Metal, 1.2f); Sfx("anvil" + (n % 3 + 1), 0.4f); Sfx("metal_hit", 0.5f); }); PutOn("Head"); PutOn("Lamp"); }
            yield return PitCarry("cell", "The can, from the furnace", Dig(52.9f, 81.0f), "Take", "Carry the fire home", stand, "bolt", "Fit"); PutOn("Back"); cuffed = true; Turn(You.Look, mule != null ? mule.transform.position : stand); for (float t = 0; t < 1; t += Time.deltaTime / 3.4f) { MuleHeat(t * t); if (Random_(Time.deltaTime * 5)) AirSounds.Under("hiss", 0.3f); yield return null; } cuffed = false; Sfx("suit_light", 0.6f);
            SendTo(teo, Dig(80.6f, 79.6f), 100, true); yield return PitWait(1.5f); yield return Says(ines, Ines, "It's breathing."); while (!teo.There && Flat(teo.Look.transform.position - You.transform.position).magnitude > 6) yield return null;
            yield return Says(teo, Teo, "It looks like a mule."); yield return ISay("Then that's what it's called."); yield return Says(ines, Ines, "Four hundred pounds. It'll barely walk. And you want to climb nine levels in it.");
        }

        /// Fetch something and get it home. Seen with it, you lose it and it starts again from your bunk.
        IEnumerator PitCarry(string what, string find, Vector3 from, string take, string bring, Vector3 to, string putIcon, string put, int cuts = 1, int hulk = 0, float along = 0, float across = 0)
        {
            // Whoever went to look at a noise last time is back on his usual round.
            foreach (var d in diggers) if (d.Usual != null) { d.Round = d.Usual; d.Usual = null; d.Hold = 4; d.Leg = 0; SendTo(d, d.Round[0]); }
            for (int tries = 0; ; tries++)
            {
                mineCaught = false; if (tries == 2) yield return TeoHelps(); if (cuts > 1) { hasTorch = true; HangPlate(hulk, along, across); workSee = cutting.T.position; } yield return PitWork(what == "cell" ? "fire" : "puzzle-piece", find, from, 1.9f, cuts > 1 ? "fire" : "grab", take, cuts, n => { if (cuts > 1) CutBite(n, cuts); }); if (cuts > 1 && !mineCaught) yield return PitWait(0.35f); TakeMineLoad(what); mineWatch = true;
                yield return PitWork("man-standing", bring, to, 2.0f, putIcon, put, 1); mineWatch = false; if (!mineCaught) { PutMineLoad(); yield break; }
                yield return PitCaught();
            }
        }

        /// Caught twice with the same piece: Teo makes a noise somewhere else, and most of them go and look.
        IEnumerator TeoHelps()
        {
            yield return Says(teo, Teo, "This time I'll drop something loud by the bunk tunnel. When they come running, you go."); SendTo(teo, Dig(16, 49.6f), 270, true); yield return PitWait(3); AirSounds.Under("breaker", 0.6f); Sfx("impactPlate_heavy_001", 0.8f);
            int i = 0; foreach (var d in diggers) if (d.Guard && i < 3) { d.Usual ??= d.Round; d.Round = new[] { Dig(12 + i * 2.5f, 50.6f), Dig(9 + i * 2, 53) }; d.Leg = 0; d.Hold = 12; SendTo(d, d.Round[0], -1, true); if (i++ == 0) NpcLine(d.Look, "What was that?", 2); }
        }

        IEnumerator PitCaught()
        {
            workOn = false; mineWatch = false; cuffed = true; var s = mineSeer ?? diggers.Find(d => d.Guard); mineSeer = null; if (s != null) NpcLine(s.Look, "On the ground, forty-one!", 2); Sfx("whistle", 0.7f); Haptics.Hit(0.9f); yield return PitWait(1.2f); yield return Curtain(1, 0.35f); PutMineLoad(); Sfx("punch_big", 0.6f); yield return PitWait(0.9f); Sfx("prison_door", 0.7f); yield return AtBunk(true); foreach (var d in diggers) if (d.Guard) { d.Look.transform.position = d.Round[0]; d.Leg = 0; d.There = true; d.NextAt = Time.time + 3; }
            yield return Curtain(0, 0.6f); cuffed = false; yield return Says(teo, Teo, Random_(0.5f) ? "They only took the part. We've got a whole tank of parts." : "Wait till Rusk turns his back at the second pillar. Then go.");
        }

        /// Whatever got the best steel shows on it.
        void MuleShape()
        {
            if (mule == null) return; void Size(string p, Vector3 s) => mule.Grow(p, s); Size("PlateChest", Recalls("plates") ? new Vector3(1.07f, 1.0f, 1.12f) : Vector3.one); Size("UpperR", Recalls("arm") ? Vector3.one * 1.12f : Vector3.one); Size("Back", Recalls("cell") ? new Vector3(1.06f, 1.12f, 1.1f) : Vector3.one);
        }

        void PitDial()
        {
            Hud.OpenDial(mine.Id == "climb" ? "Level " + MuleLevel : mine.Id == "saltflat" ? "The salt flat" : "Level nine", new System.Collections.Generic.List<RadialDial.Item>
            {
                new RadialDial.Item { Label = "Go home for now", Sub = "It all waits for you exactly like this", Icon = "house", Pick = LeaveMine },
                new RadialDial.Item { Label = "From the top", Sub = "Start this part again", Icon = "clapper-board", Pick = () => { StopAllMine(); StartPit(); } },
                new RadialDial.Item { Label = "Keep going", Icon = "check-mark-button", Pick = () => { } },
            }, new RadialDial.Options { Icon = "hammer" });
        }
        void StopAllMine() { if (muleOn) mulePinned = false; Pit.level = Pit.lost = 0; FoesGone(); workOn = false; mineWatch = false; cuffed = false; mineCaught = false; PutMineLoad(); foreach (var d in diggers) if (d.Sit) GetUp(d); }
    }
}
