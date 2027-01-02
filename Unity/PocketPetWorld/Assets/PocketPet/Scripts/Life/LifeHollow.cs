using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace PocketPet
{
    /// Act 4 of the armored suit story, "Hollow". 23: a second suit over Maple City, made from the drawings you left in the mine, and it beats you.
    /// 24: it comes into the lab with you and Ines in it, and it's Teo. 28: Teo again, over the water by the cliff house, and what you do about him.
    /// By hand (25) is in LifeByHand, the wreck (26, 27) in LifeUnderIce, and how it flies in LifeRival.
    public partial class Life
    {
        static readonly Who Stranger = new Who { Id = "stranger", Name = "Somebody", Model = "Casual2_Male", Skin = 3, Hair = 2, Top = 104, Bottom = 103, Color = "#7FB8E6", Voice = 1, Pitch = 0.72f, Rate = 0.86f }, TeoIn = new Who { Id = "teo", Name = "Teo Lark", Model = "Casual2_Male", Skin = 3, Hair = 2, Top = 104, Bottom = 103, Color = "#7FB8E6", Voice = 1, Pitch = 0.94f, Rate = 0.98f };

        // ---------- 23. Hollow ----------

        IEnumerator HollowComes()
        {
            yield return Dark(); if (WingLost) yield break; yield return WSay(Dispatch, "Maple City to anyone. The suit is over the Aurora tower and it isn't answering. Tell it to answer."); yield return WSay(Me, "I'm not over the Aurora tower."); yield return WSay(Ines, "Then who is?"); yield return Suited(); if (WingLost) yield break; if (suitFly.Heavy || SuitIs == 6) { yield return WSay(Ines, "Not in that. Whatever it is, it flies. Take one that flies."); yield return Suited(1); } yield return Outside(); if (WingLost) yield break;
            var tower = Town.HighRises[DrayTower]; if (tower == null) yield break; var over = Town.OnTower(DrayTower, 25, 14, 9) + Vector3.up * 7; RivalComes(over, 200, RivalDoes.Watch); hollow.To = over; hollow.Hot = 0.7f; float t = 0; bool said = false; Goal("eyes", "Something is standing over the Aurora tower"); goalAt = over;
            while (!WingLost && !(suitOn && (suitFly.Pos - over).magnitude < 42)) { goalAt = suitOn ? RivalChest : suit != null ? suit.transform.position : over; if (!suitOn) RivalTick(Mathf.Min(Time.deltaTime, 0.1f)); if (!said && suitOn && (suitFly.Pos - over).magnitude < 190) { said = true; Aside(Ines, "It's blue. Ours aren't blue. What burns blue?"); } yield return null; } if (WingLost) yield break;
            Goal("eyes", "It's looking at you"); yield return WSay(Me, "Hey. Who are you?"); yield return WSay(Stranger, "Your left jet lights a quarter second late. It always did."); yield return WSay(Ines, "How does it know that?"); if (WingLost) yield break; RivalGo(RivalDoes.Rush); Goal("crossed-swords", "Fight it off"); bool hint = false, half = false; float from = Time.time;
            // It's better than you are tonight. How long that takes is up to you.
            while (!WingLost && hollow != null && suitHull > 33 && hollow.Hp > RivalWhole * 0.36f && Time.time - from < 110)
            {
                goalAt = suitOn ? RivalChest : suit != null ? suit.transform.position : (Vector3?)null; GoalBar(hollow.Hp / RivalWhole, new Color(0.5f, 0.8f, 1)); t += Time.deltaTime; if (t > 13 && !hint) { hint = true; Aside(Ines, "It slides away from what it sees coming. Hit it while it's hitting you!"); }
                if (!half && (hollow.Hp < RivalWhole * 0.62f || suitHull < 60)) { half = true; Aside(Stranger, "Better. You were never better than the thing you were wearing."); } if (!suitOn) { from += Time.deltaTime; if (hollow.Now != RivalDoes.Watch) { RivalGo(RivalDoes.Watch); hollow.To = over; } RivalTick(Mathf.Min(Time.deltaTime, 0.1f)); } else if (hollow.Now == RivalDoes.Watch) RivalGo(RivalDoes.Ride); yield return null;
            }
            GoalBar(-1, default); if (WingLost || hollow == null || !suitOn) { if (!WingLost) wingLost = "It's gone. It'll be back. Things like that come back."; yield break; }
            // Then it stops playing.
            goalAt = null; Goal("warning", "It has you"); suitAiming = false; suitPinned = true; foreach (var s in houndShots) if (s.On) HoundShotOff(s); float take = 0; var way = Quaternion.Euler(0, suitYaw, 0) * Vector3.forward; hollow.S.Damage = Mathf.Min(hollow.S.Damage, 1); RivalGo(RivalDoes.Hold); var start = hollow.Pos; PlayClip(AirSounds.Clip("suit_light"), 1);
            while (take < 0.5f && hollow != null) { take += Time.deltaTime; suitFly.Vel = Vector3.zero; hollow.Pos = Vector3.Lerp(start, suitFly.Pos + way * 1.25f, Mathf.SmoothStep(0, 1, take / 0.5f)); hollow.Yaw = suitYaw + 180; hollow.S.Now = Suit.Pose.Hover; yield return null; } PlayClip(CarSound.Any("crash"), 1); Haptics.Hit(1); flyShake = 0.8f; if (hollow == null) yield break; hollow.S.Hold = true;
            float held = Time.time; StartCoroutine(HeldThere(way, () => hollow != null && suitPinned && Time.time - held < 14)); yield return Tell(Stranger, "There are eleven mistakes in your jets. This is number one."); suitHull = Mathf.Min(suitHull, 45); SuitBreak((suitHull - 27) / Mathf.Max(0.1f, SuitNow.Thin)); PlayClip(CarSound.Any("crash"), 1); Sfx("metal_hit", 1); for (int i = 0; i < 3; i++) Bullets.Burst(suit.Wound, Vector3.up, Vector3.down, Bullets.Kind.Metal, 4); suitPinned = false; if (hollow != null) hollow.S.Hold = false;
            SuitThrow(-way * 6 + Vector3.down * 16, 1.3f); if (hollow != null) { hollow.To = hollow.Pos + new Vector3(260, 160, -420); RivalGo(RivalDoes.Leave); } yield return PitWait(1.2f); Goal("warning", "Your left jets are gone. Get down in one piece"); float fell = 0; while (!WingLost && !(suitOn && suitFly.Now == SuitFlight.Way.Stand) && fell < 60) { fell += Time.deltaTime; yield return null; } if (WingLost) yield break;
            yield return WSay(Ines, "Are you there? Say something. Say anything."); yield return WSay(Me, "It beat me."); yield return WSay(Ines, "Say what it said. The first thing. Say it exactly."); yield return WSay(Me, "It said my left jet lights a quarter second late.");
            yield return Choose("The line is quiet", "She's stopped breathing into it.", ("\"You know who it is\"", "ear", "She does"), ("\"Dray built one\"", "factory", "From our drawings"), ("\"I'm coming home\"", "house", "Slowly, on one side")); Remember(new[] { "asked_ines", "blamed_dray", "limped_home" }[Mathf.Clamp(chose, 0, 2)]);
            yield return WSay(Ines, chose == 0 ? "There were three people in the world who knew about the quarter second. I'm talking to one of them." : chose == 1 ? "Dray can't build a chair. Somebody built it for him. Come home." : "Come home. Don't fly high. I'll leave the light on in the tunnel.");
        }
        /// While it has you: you both hang there.
        IEnumerator HeldThere(Vector3 way, Func<bool> on) { var at = suitFly.Pos; while (on() && suitOn) { suitFly.Vel = Vector3.zero; suitFly.Pos = at + Random.insideUnitSphere * 0.012f; if (hollow != null) { hollow.Pos = at + way * 1.25f; hollow.V = Vector3.zero; } if (Random_(Time.deltaTime * 5)) Bullets.Burst(suit.Wound, Vector3.up, Vector3.down, Bullets.Kind.Metal, 1.4f); yield return null; } }

        // ---------- 24. Eleven mistakes ----------

        IEnumerator ElevenMistakes()
        {
            Goal("house", "Ines is down in the lab"); while (!WingLost && !(Lab.At == Lab.Level.Below && LabInes != null && !suitOn && !LabBusy)) { goalAt = Lab.Down ? (suitOn ? Lab.Platform : InesSpot) : Manor.Rotunda; if (suitOn && Lab.Down && chipText.text != "Step out of the suit") GoalText("Step out of the suit"); yield return null; } if (WingLost) yield break;
            Goal("speech-balloon", "Talk to Ines"); goalAt = LabInes.At; while (Flat(You.transform.position - LabInes.At).magnitude > 3) yield return null; yield return WSay(Ines, "Hold the lamp. I want to see where it broke."); yield return WSay(Me, "You haven't said his name."); yield return WSay(Ines, "I haven't said it because then it's him.");
            Vector3 bench = LabNear(Manor.At(3.5f, -95.6f, Lab.Deck)), hot = Manor.At(3.5f, -97.4f, Lab.Deck + 1.05f); yield return PitWork("wrench", "Straighten the left nozzle", bench, 2.4f, "wrench", "Bend", 7, n => { Sfx("shop_wrench", 0.6f); Haptics.Hit(0.2f); }); yield return WSay(Ines, "Look. It wasn't torn. It was undone. Somebody took out the one bolt that matters. You'd have to have put it in.");
            yield return PitWork("fire", "Weld it back", bench, 2.4f, "fire", "Weld", 4, n => LabSparks(hot)); AirSounds.Under("breaker", 1); AirSounds.Under("alarm", 0.6f); flyShake = 1; Haptics.Hit(1); Sfx("blast", 0.7f); var door = Lab.Platform + Vector3.up * 0.8f; RivalComes(Manor.At(-24, -69, Lab.Hall) + Vector3.up * 1.2f, 90, RivalDoes.Watch); hollow.To = door; hollow.Slow = 5; hollow.Hot = 0.8f; float t = 0; Goal("warning", "Something is in the tunnel"); goalAt = null;
            while (t < 4.5f) { t += Time.deltaTime; RivalStep(); yield return null; }
            IEnumerator Say(Who w, string line) { var it = Tell(w, line, w == Ines ? LabInes?.Look : null); var run = new Stack<IEnumerator>(); run.Push(it); while (run.Count > 0) { var top = run.Peek(); RivalStep(); if (!top.MoveNext()) { run.Pop(); continue; } if (top.Current is IEnumerator inner) { run.Push(inner); continue; } yield return null; } }
            yield return Say(Stranger, "Nice place. Better than nine levels down."); yield return Say(Ines, "Teo. Take that off."); yield return Say(TeoIn, "Hello, Ines. Hello, forty-one."); yield return Say(Me, "You're alive."); yield return Say(TeoIn, Recalls("teo") ? "I held a gate for you. Nine tons. Do you know how long that took to come down?" : "You went up in the lift of my gate and you didn't look back. I watched to see if you would.");
            yield return Say(Me, Recalls("everybody") ? "We came back. We got nearly all of them out." : Recalls("blown") ? "We came back. We blew the mine." : "We came back for you."); yield return Say(TeoIn, "I'd gone by then. Mr. Dray gave me a room with a window and real steel, and he asked me what I thought. Nobody ever asked me what I thought."); yield return Say(TeoIn, "You left the drawings on the floor. So I finished them.");

            // He goes along the cases. There are three levers, and he turns his head.
            yield return Say(Ines, "The arms still have power. Three levers. Don't let him see you."); var levers = new[] { LabNear(Lab.Stand4(0)), LabNear(Lab.Stand4(3)), LabNear(Lab.StairTop) }; var stops = new List<Vector3>(); for (int i = 1; i <= 5; i++) { var c = LabCase(i, out _); stops.Add(Vector3.Lerp(c, Lab.Platform, 0.42f) + Vector3.up * 0.9f); } int stop = 0; float dwell = 0, seen = 0; Vector3 safe = MePos;
            void Prowl(float dt)
            {
                if (hollow == null) return; var s = stops[stop % stops.Count]; hollow.To = s; if ((hollow.Pos - s).magnitude < 1.2f) { hollow.Turn = Yaw(LabCase(stop % stops.Count + 1, out _) - hollow.Pos) + 78 * Mathf.Sin(dwell * 1.15f); if (dwell < 0.6f && dwell + dt >= 0.6f) { var at = LabCase(stop % stops.Count + 1, out _) + Vector3.up * 1.4f; hollow.S.Punch(); PlayClip(CarSound.Any("crash"), 0.8f); Sfx("metal_hit", 1); for (int k = 0; k < 3; k++) Bullets.Burst(at + Random.insideUnitSphere * 0.5f, Vector3.up, Vector3.down, k == 0 ? Bullets.Kind.Glass : Bullets.Kind.Metal, 3); flyShake = 0.5f; } dwell += dt; if (dwell > 5.5f) { dwell = 0; stop++; hollow.Turn = null; } } else hollow.Turn = null; RivalStep();
                var to = MePos + Vector3.up * (crouched ? 0.8f : 1.4f) - hollow.S.HeadAt; float far = to.magnitude; bool sees = far < 11 && Vector3.Angle(Flat(to), Quaternion.Euler(0, hollow.Yaw, 0) * Vector3.forward) < (crouched ? 26 : 38); for (float q = 1; q < far - 0.6f && sees; q += 0.5f) if (!Lab.Open(hollow.Pos + Flat(to).normalized * q)) sees = false; seen = Mathf.Clamp01(seen + (sees ? dt * Mathf.Lerp(1.5f, 0.6f, far / 11) : -dt * 0.35f)); if (sees && (alarmBeep -= dt) < 0) { alarmBeep = 0.25f; Sfx("ui_click_005", 0.5f); Haptics.Hit(0.3f); }
            }
            for (int i = 0; i < 3 && !WingLost; i++)
            {
                Goal("ladder", i == 0 ? "Pull the first lever, behind his back" : i == 1 ? "The second lever" : "The last one"); workAt = goalAt_(levers[i]); workReach = 2.2f; workIcon = "wrench"; workWord = "Pull"; workHits = 1; workDone = 0; workEach = null; workOn = true;
                while (workDone < 1 && !WingLost)
                {
                    goalAt = levers[i] + Vector3.up; Prowl(Mathf.Min(Time.deltaTime, 0.1f)); GoalBar(seen > 0.02f ? seen : -1, Hud.Coral); if (!Lab.Down || suitOn) { wingLost = "You can't leave him alone in here with me. Come back down."; break; }
                    if (seen >= 1) { workOn = false; GoalBar(-1, default); hollow.S.Punch(); PlayClip(CarSound.Any("thud"), 1); Haptics.Hit(1); yield return Curtain(1, 0.35f); You.ResetAll(); You.Place(safe, Yaw(Flat(hollow.Pos - safe))); seen = 0; dwell = 0; stop++; hollow.Pos = hollow.To = stops[stop % stops.Count]; yield return PitWait(0.6f); yield return Curtain(0, 0.7f); Aside(TeoIn, Pick("Stay down. I'm not here for you.", "I built you better than that. No, wait. You built you.", "Forty-one. Sit.")); workOn = true; } yield return null;
                }
                workOn = false; GoalBar(-1, default); if (WingLost) yield break; safe = MePos; AirSounds.Under("breaker", 0.8f); Haptics.Hit(0.6f); if (i < 2) Aside(Ines, i == 0 ? "One. Keep low, he's slow when he turns." : "Two. One more and it's my turn.");
            }
            // Her turn.
            hollow.Turn = null; goalAt = null; Goal("high-voltage", "The arms have him"); hollow.To = door; t = 0; while (t < 2.2f) { t += Time.deltaTime; RivalStep(); yield return null; } for (int i = 0; i < 5; i++) { AirSounds.Under("hiss", 0.6f); PlayClip(CarSound.Any("crash"), 0.7f); for (int k = 0; k < 3; k++) Bullets.Burst(RivalChest + Random.insideUnitSphere * 0.6f, Vector3.up, Vector3.down, Bullets.Kind.Metal, 3); hollow.S.Damage = Mathf.Min(2, i); hollow.V = Random.insideUnitSphere * 5; flyShake = 0.5f; Haptics.Hit(0.7f); t = 0; while (t < 0.35f) { t += Time.deltaTime; RivalStep(); yield return null; } }
            yield return Say(TeoIn, "The arms. I'd forgotten the arms. That's good, Ines. That's number twelve."); yield return Say(Ines, "Come home, Teo."); yield return Say(TeoIn, "I am home. He's holding a sale. A hundred suits like mine, and one that isn't. And you've got nothing to fly in."); Sfx("cloth", 0.6f); AirSounds.Under("hiss", 0.8f); foreach (int k in Save.suits.built) if (k < suitHulls.Length) suitHulls[k] = Mathf.Min(suitHulls[k], 22);
            hollow.Slow = 26; hollow.To = Lab.Mouth + Vector3.up * 1.2f; PlayClip(AirSounds.Clip("suit_light"), 1); flyShake = 1; t = 0; while (t < 3) { t += Time.deltaTime; if (hollow != null) RivalStep(); yield return null; } RivalAway(); AirSounds.Under("breaker", 0.6f); yield return WSay(Me, "He took the cells."); yield return WSay(Ines, "He took the cells and he looked thin.");
            yield return Choose("The lab", "Glass everywhere. She's picking it up with her fingers, piece by piece.", ("\"We'll get him back\"", "handshake", "She wants it to be true"), ("\"He chose\"", "broken-heart", "She doesn't answer"), ("\"This is on Dray\"", "bullseye", "All of it")); Remember(new[] { "getteo", "hechose", "ondray" }[Mathf.Clamp(chose, 0, 2)]);
            yield return WSay(Ines, chose == 0 ? "Then don't hit him so hard next time. He's nineteen." : chose == 1 ? "He was nineteen and it was dark and somebody opened a window. That isn't choosing." : "Yes. I'd like to see Mr. Dray hold a gate."); yield return WSay(Ines, "The cells still talk to my bench. Give me an hour, and I'll tell you where they are.");
        }
        static Vector3 goalAt_(Vector3 p) => p;
        void RivalStep() { if (hollow != null && !suitOn) RivalTick(Mathf.Min(Time.deltaTime, 0.1f)); }

        // ---------- 28. Teo ----------

        IEnumerator TeoAgain()
        {
            yield return WSay(TeoIn, "Forty-one. You found the ship. He's very upset about the ship."); yield return WSay(Me, "Teo, listen to me."); yield return WSay(TeoIn, "I'm over the water, by your house. I can see Ines's light. Come out, or I come in again."); yield return Suited(); if (WingLost) yield break; if (suitFly.Heavy || SuitIs == 6) { yield return WSay(Ines, "Not in that. He'd fly circles round you. Take one that flies."); yield return Suited(1); } yield return Outside(); if (WingLost) yield break;
            var over = new Vector3(Manor.Court.x - 60, 130, Manor.Court.z - 230); RivalComes(over, 0, RivalDoes.Watch); hollow.To = over; hollow.Hot = 0.6f; Goal("eyes", "He's out over the water"); while (!WingLost && !(suitOn && (suitFly.Pos - hollow.Pos).magnitude < 40)) { goalAt = suitOn ? RivalChest : suit != null ? suit.transform.position : over; RivalStep(); yield return null; } if (WingLost) yield break;
            yield return WSay(TeoIn, "You've fixed the left side."); yield return WSay(Me, "Ines fixed it. She cried on it a bit."); yield return WSay(Ines, "I did not."); yield return WSay(TeoIn, "Don't. Don't do that, don't be nice. He said you'd be nice."); if (WingLost) yield break; RivalGo(RivalDoes.Ride); Goal("shield", "Stop him. Don't kill him"); int told = 0;
            while (!WingLost && hollow != null && hollow.Hp > RivalWhole * 0.12f)
            {
                if (!suitOn) { if (hollow.Now != RivalDoes.Watch) { RivalGo(RivalDoes.Watch); hollow.To = over; } RivalStep(); goalAt = suit != null ? suit.transform.position : over; yield return null; continue; } if (hollow.Now == RivalDoes.Watch) RivalGo(RivalDoes.Ride);
                goalAt = RivalChest; float hp = hollow.Hp / RivalWhole; GoalBar(hp, new Color(0.5f, 0.8f, 1)); if (told == 0 && hp < 0.8f) { told = 1; Aside(TeoIn, "You taught me to weld! You said, slow hands!"); } if (told == 1 && hp < 0.55f) { told = 2; Aside(CasimirDray, "Finish it, please, Mr. Lark. People are waiting to see it finished."); } if (told == 2 && hp < 0.32f) { told = 3; Aside(TeoIn, "He's in my ear. He's always in my ear."); } yield return null;
            }
            GoalBar(-1, default); if (WingLost || hollow == null) yield break;
            // Dray would rather have the suit than the boy.
            foreach (var s in houndShots) if (s.On) HoundShotOff(s); RivalGo(RivalDoes.Watch); hollow.Slow = 58; hollow.To = new Vector3(Manor.Court.x - 40, 330, Manor.Court.z - 170); hollow.S.Damage = 2; Goal("warning", "Something's wrong with his suit"); goalAt = null; Aside(CasimirDray, "That's enough. The suit is mine, Mr. Lark. I'm taking it home, and I don't need you in it."); float t = 0; while (t < 5.2f && hollow != null) { t += Time.deltaTime; goalAt = RivalChest; RivalStep(); yield return null; }
            Aside(TeoIn, "It won't... the jets are... forty-one? Forty-one!"); RivalGo(RivalDoes.Fall); hollow.V = Vector3.up * 4; AirSounds.Under("breaker", 0.8f); Goal("warning", "Catch him"); t = 0; while (!WingLost && hollow != null)
            {
                goalAt = RivalChest; RivalStep(); t += Time.deltaTime; if (suitOn && (SuitChest - RivalChest).magnitude < 5.5f) { hollow.Held = true; RivalGo(RivalDoes.Hold); break; }
                // In the sea it floats, and you fish him out.
                if (hollow.Pos.y < FlyFloor(hollow.Pos) + 0.3f && t > 2) { SuitSplash(hollow.Pos, 4); RivalGo(RivalDoes.Hold); hollow.S.Now = Suit.Pose.Fall; Goal("person-swimming", "He's in the water. Get him out"); Remember("teowet"); while (!WingLost && !(suitOn && (SuitChest - RivalChest).magnitude < 5.5f)) { goalAt = suitOn ? RivalChest : suit != null ? suit.transform.position : RivalChest; RivalStep(); yield return null; } if (hollow != null) hollow.Held = true; break; } yield return null;
            } if (WingLost || hollow == null) yield break;
            PlayClip(CarSound.Any("thud"), 0.8f); Haptics.Hit(1); suitFly.Vel *= 0.4f; Aside(Me, "I've got you."); yield return LandAt("house", "Bring him home", Manor.Court, 14); if (WingLost || hollow == null) yield break; goalAt = null;

            // On the drive, out of it.
            var by = suitFly.Pos + Quaternion.Euler(0, suitYaw, 0) * Vector3.forward * 2.6f; by.y = FlyFloor(by); hollow.Held = false; hollow.Pos = by; hollow.Yaw = suitYaw + 180; hollow.S.Now = Suit.Pose.Stand; hollow.V = Vector3.zero; Sfx("shop_wrench", 0.6f); AirSounds.Under("hiss", 0.7f); yield return PitWait(1); if (hollow == null) yield break; var shell = hollow.S; hollow.S.Rest(); var look = Avatar.Spawn(WingRoot, Teo.Model, Teo.Skin, Teo.Hair, 9, 1, Teo.Name); var stand = by + Quaternion.Euler(0, suitYaw, 0) * new Vector3(0.9f, 0, -0.9f); stand.y = FlyFloor(stand); look.transform.SetPositionAndRotation(stand, Quaternion.Euler(0, suitYaw + 180, 0)); look.Play("idle", false, true); look.LookAt = suit.HeadAt;
            yield return Tell(Teo, "He turned it off. I was in it, and he turned it off.", look); yield return Tell(Me, Recalls("goback") ? "I said we'd come back. We were late." : "We were late."); yield return Tell(Teo, "You were eight weeks late.", look);
            yield return Choose("Teo", "He's nineteen. He's standing on your drive in his socks, and behind him is the best machine anybody has ever built.", ("\"Come inside. She's made soup\"", "handshake", "Talk him down, and hold on"), ("\"You're done. No more suits\"", "locked", "Take it from him. All of it"), ("\"Go. I won't follow you\"", "dove", "Let him walk")); int way = Mathf.Clamp(chose, 0, 2); foreach (var old in new[] { "teohome", "teodone", "teogone" }) Pit.picks.Remove(old); Remember(new[] { "teohome", "teodone", "teogone" }[way]);
            if (way == 0) { yield return Tell(Teo, "What kind of soup?", look); yield return WSay(Ines, "The kind you eat. Get in here."); yield return Tell(Teo, "I know where he's selling them. I know all of it. I drew the ceiling.", look); var a = look.transform.position; var b = OnGround(Manor.At(4, -80)); for (float s = 0; s < 4 && look != null; s += Time.deltaTime) { look.transform.SetPositionAndRotation(OnGround(Vector3.Lerp(a, b, s / 4 * 0.45f)), Quaternion.Euler(0, Yaw(Flat(b - a)), 0)); look.Play("walk", false, true); yield return null; } }
            else if (way == 1) { yield return Tell(Teo, "That's what he said, too.", look); Sfx("metal_hit", 0.9f); if (shell != null) shell.Damage = 4; yield return WSay(Ines, "Send him in. He can be angry at my table. He's still not getting it back."); yield return Tell(Teo, "It's above the clouds. The sale. I'm only telling you because I want to see his face.", look); }
            else { yield return Tell(Teo, "Just like that?", look); yield return Tell(Me, "You held a gate once. We're even."); yield return Tell(Teo, "It's above the clouds. The sale. Look up, when there's thunder.", look); var a = look.transform.position; for (float s = 0; s < 4 && look != null; s += Time.deltaTime) { var p = a + Vector3.right * s * 1.3f; look.transform.SetPositionAndRotation(OnGround(p), Quaternion.Euler(0, 90, 0)); look.Play("walk", false, true); yield return null; } }
            yield return WSay(Ines, way == 0 ? "He's asleep on the bench. With his boots on. He drew something first. You should look at it." : way == 1 ? "He's sitting there drawing. He won't look at me. He's drawing, though." : "You let him go. Good. No, I don't know if it's good. It's what I'd have done.");
        }

        LabFriend LabTeo;
        /// He's down in the lab, once he's come home.
        void LabTeoThere()
        {
            bool there = WingsOpen && labRoom != null && labRoom.Ready && Lab.Yours && Save.suits.next > 28 && (Recalls("teohome") || Recalls("teodone")); if (there == (LabTeo != null && LabTeo.Look != null)) { if (!there) return; var i = LabTeo; bool near = !suitOn && Lab.Down && Flat(You.transform.position - i.At).magnitude < 5; i.Look.LookAt = near ? (Vector3?)You.Head : null; i.Look.transform.rotation = Quaternion.Euler(0, Mathf.MoveTowardsAngle(i.Look.transform.eulerAngles.y, near ? Yaw(You.transform.position - i.At) : i.Yaw, Time.deltaTime * 160), 0); labRoom.Under(i.At, 0.34f); return; }
            if (!there) { if (LabTeo != null && LabTeo.Look != null) Destroy(LabTeo.Look.gameObject); LabTeo = null; return; } var at = LabNear(Manor.At(6.2f, -95.2f, Lab.Deck)); at.y = Lab.Floor(at); if (float.IsNaN(at.y)) at.y = Lab.Deck; float to = Yaw(Manor.At(3.5f, -97.6f) - at); var a = Avatar.Spawn(transform, Teo.Model, Teo.Skin, Teo.Hair, 9, 1, Teo.Name); a.transform.SetPositionAndRotation(at, Quaternion.Euler(0, to, 0)); a.Play("idle", false, true); LabTeo = new LabFriend { Look = a, At = at, Yaw = to };
        }
    }
}
