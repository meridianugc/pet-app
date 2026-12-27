using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The Nest (level 8). A crack behind the cold tanks in Hangar Zero, a slide in the dark, and a hot pool at the end of it.
    /// The king wants two things: something green every day, and the crown they put in the Lost and Found four floors up.
    /// Bring them and he's the best friend you have down here. Go for his gold and you fight your way out past his guard.
    public partial class Life
    {
        const int KingGuards = 5, KingLoot = 40000, EggWorth = 25000;
        /// 0 you've only talked, 1 a deal, 2 he has his crown back, 3 you beat him.
        bool KingFriend => Save.kingState == 2;
        bool KingBeaten => Save.kingState == 3;
        int EggsHatched => Save.nestEggs / 3;
        int LettucePay => Save.kingCrown == 2 ? 4000 : 2500;
        bool nestFight, eggHeld; readonly List<Foe> nestFoes = new List<Foe>(); float nestChatAt, nestWired, slideDrip;

        /// What the level has to know before it's put together.
        void NestNow()
        {
            Workplace.KingCrowned = Save.kingCrown == 2 && !KingBeaten; Workplace.KingLettuce = Save.lettuceDay >= Save.day - 1; Workplace.GoldEggGone = Save.goldEgg; Workplace.Hatched = EggsHatched;
        }

        // ---------- The crack and the slide ----------

        /// Sideways through the wall of the hangar, down a wet pipe of rock in the dark, and out of a hole over warm water.
        IEnumerator CrackDown()
        {
            if (garageRide) yield break;
            BeginUnderRide(); var from = under; var gap = from.St["crack"]; StartCoroutine(BuildWay("underslide"));
            yield return Walk(gap.Stand); var eye = Rig.Cam.transform.position; if (!CameraRig.FirstPerson) eye = You.transform.position + Vector3.up * 1.6f; float yaw0 = Rig.Yaw; var deep = from.CrackDeep;
            AirSounds.Under("cloth", 0.9f); Hud.Say("Breathe in. All the way in.", Hud.Gold, 2.2f); You.Look.gameObject.SetActive(false);
            yield return Over(2.1f, t => { float k = Mathf.SmoothStep(0, 1, t); VentEyes(Vector3.Lerp(eye, deep, k) + Vector3.down * Mathf.Sin(k * Mathf.PI) * 0.12f, Mathf.LerpAngle(yaw0, 90, Mathf.Min(1, t * 2)), t * 1.6f, 2); });
            while (underWay == null || underWay.Unfinished) yield return null;
            You.Look.gameObject.SetActive(true); BeltSeat(true); NowIn(underWay); Underground = true; PlanUnder(8); AirSounds.Under("splash", 0.35f); Hud.Say("It's wet. It's wet and it goes DOWN.", Hud.Coral, 2.6f);
            yield return Tunnel(true, () => UnderReady, "slide");
            AirSounds.Ride("slide", 0); NowIn(under); var w = under; Vector3 hole = w.O + w.HoleAt + new Vector3(0.1f, -0.55f, 0), pool = w.O + Workplace.SplashAt; var cam = Rig.Cam.transform;
            // Out of the wall with your arms in the air.
            if (You.Hands != null) You.Hands.Clear();
            yield return Over(1.15f, t =>
            {
                var at = Vector3.Lerp(hole, pool, t); at.y = Mathf.Lerp(hole.y, pool.y - 0.6f, t * t) + Mathf.Sin(t * Mathf.PI) * 0.7f; SitHere(at, Quaternion.Euler(Mathf.Lerp(-6, 24, t), 90, 0));
                var see = Vector3.Lerp(hole + new Vector3(0.6f, 1.1f, 0), pool + new Vector3(-1.2f, 2.0f, -2.6f), t); cam.SetPositionAndRotation(see, Quaternion.LookRotation(at + new Vector3(1.4f * (1 - t) + 0.1f, 0.4f, 0) - see)); Rig.Cam.fieldOfView = Mathf.Lerp(74, 60, t); Rig.Focus = at;
            });
            AirSounds.Under("splash", 1); Buzz(); Burst(pool + Vector3.up * 0.4f, Shapes.Hex("#7FE8DA")); Burst(pool + Vector3.up * 0.9f, Shapes.Hex("#CFFFF6"));
            // Under, up again, and across to where it's shallow.
            var stand = Flat(w.St["soak8"].Stand); var see0 = cam.position; yield return Over(2.4f, t =>
            {
                var at = Vector3.Lerp(pool, stand, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.25f, 1, t))); float dip = t < 0.4f ? Mathf.Lerp(-0.6f, -1.15f, Mathf.Sin(t / 0.4f * Mathf.PI)) : Mathf.Lerp(-0.6f, -0.35f, Mathf.InverseLerp(0.4f, 1, t)); at.y = dip + Mathf.Sin(t * 14) * 0.03f; SitHere(at, Quaternion.Euler(0, Mathf.Lerp(90, 60, t), 0));
                var to = at + new Vector3(-2.2f, 2.2f + dip * 0.2f, -2.2f); var see = Vector3.Lerp(see0, to, Mathf.SmoothStep(0, 1, t)); cam.SetPositionAndRotation(see, Quaternion.LookRotation(at + Vector3.up * 0.7f - see)); Rig.Focus = at;
            });
            AirSounds.Under("splash", 0.4f); UnderStand(w, stand, 60); Save[Need.Fun] += 25; Save[Need.Hygiene] = Mathf.Min(100, Save[Need.Hygiene] + 20); Arrived(8); garageRide = false; TakeDown(ref underWay);
        }

        // ---------- The floor ----------

        void WireNest(Workplace w)
        {
            nestChatAt = Time.time + 5; nestWired = Time.time; nestFight = eggHeld = false; nestFoes.Clear();
            foreach (var (at, size) in w.Fires8) Flames.Burn(at, 0.2f * size, 1e6f, false, w.transform);
            string Cross(LifeSave s) => nestFight ? "Not now!" : s.nestAngryDay >= s.day ? "Every head in the room turns away. Try again tomorrow." : null;
            w.St["king"].Add(new Act { Name = "Talk to the king", Minutes = 0, Blocked = Cross, OnDone = l => l.KingDial(w) });
            w.St["goldegg"].Add(new Act { Name = "Take the golden egg", Minutes = 0, Blocked = s => s.goldEgg || eggHeld ? "There's only a warm dent in the cushion" : KingFriend || KingBeaten ? "It hummed when you leaned in. You can't. Not any more." : Cross(s) ?? Unarmed, OnDone = l => l.TakeEgg(w) });
            w.St["eggs"].Add(new Act { Name = "Warm the eggs", Minutes = 6, Anim = "pickup", Loop = false, Main = Need.Fun, Gain = 200, Blocked = s => s.eggDay == s.day ? "They're warm enough. Come back tomorrow." : Cross(s), OnDone = l => l.WarmEggs(w) });
            w.St["stew8"].Add(new Act { Name = "A bowl from the pot", Minutes = 12, Main = Need.Hunger, Gain = 380, Prop = "plate", Blocked = Cross, Line = Workplace.KingLettuce ? "Is that... my lettuce?" : "What's in it? No. Don't tell me.", Done = Workplace.KingLettuce ? "Green, for once. The cook looks proud." : "Hot, brown, and somehow good." });
            w.St["well8"].Add(new Act { Name = "Look down the well", Minutes = 1, Main = Need.Fun, Gain = 90, OnDone = l => l.Toast(new[] { "It goes down. There isn't supposed to be any more down.", "Something at the bottom looked up, waved, and went back to what it was doing.", "Coins from forty countries, and one casino chip from Silver Bay." }[l.Save.nestTalks++ % 3]) });
            w.St["hoard8"].Add(new Act { Name = "Fill your pockets", Minutes = 2, Anim = "pickup", Loop = false, Blocked = s => nestFight ? "Not now!" : Save.kingState < 2 ? "The finder is counting out loud, and looking at you between numbers. Be the king's friend first." : s.day - s.nestGoldDay < 7 ? "One handful a week. That's the rule, even for you." : null, OnDone = l => l.Handful() });
            w.St["tags8"].Add(new Act { Name = "Ask what turned up", Minutes = 1, Anim = "pickup", Loop = false, Blocked = s => s.nestFindDay == s.day ? "\"One a day. Everybody gets one a day.\"" : Cross(s), OnDone = l => { l.Save.nestFindDay = l.Save.day; l.NestSays("tags8", "Row nine. Nobody's come for it. Nobody ever comes."); l.FoundInBag(l.Save.day * 19 + 4, true); } });
            w.St["soak8"].Add(new Act { Name = "Soak in the hot pool", Minutes = 0, Blocked = Cross, OnDone = l => l.StartCoroutine(l.Soak(w)) });
            w.St["rockbed8"].Add(new Act { Name = "Lie on the warm stone", Minutes = 60, Main = Need.Energy, Gain = 34, Pose = Pose.Lie, Line = "Oh. Oh, I get it now.", Done = "Every bone in you has been ironed flat." });
        }

        string Unarmed => Save.guns.Count == 0 ? "There are five guards between here and the elevator, with pistols out of lost bags, and you didn't bring anything." : null;
        void NestSays(string id, string line, float secs = 4) { if (under == null || !under.People.TryGetValue(id, out var a) || a == null || !a.gameObject.activeInHierarchy) return; a.LookAt = You.Head; nestChatAt = Time.time + secs + 4; NpcLine(a, line, secs); }

        static readonly Dictionary<string, string[]> NestChat = new Dictionary<string, string[]>
        {
            ["guard8a"] = new[] { "Hands out of your pockets. We like hands.", "It's a real gun. It was in a golf bag." },
            ["guard8b"] = new[] { "No sudden sunlight.", "Shoes are fine. We just like looking at them." },
            ["guard8c"] = new[] { "The pools are for everybody. The gold is not.", "You came down the slide? Nobody has come down the slide since Harold." },
            ["broody8"] = new[] { "Shhh. They're listening.", "This one kicks. That one sings. The gold one hums.", "Warm hands? You may stay." },
            ["cook8"] = new[] { "It's stew. It has always been stew. It's the same stew.", "A little green would fix it. Do you know anybody with a farm?" },
            ["tags8"] = new[] { "Blue case, March, gate twelve. She did ask, you know. Every week.", "We never steal. It falls. We catch." },
            ["home8"] = new[] { "Wipe your feet. Then wipe mine.", "We used to live higher up. Then they built an airport." },
            ["bather8a"] = new[] { "The one with the duck is mine.", "Get in. Your skin will thank you. You do have just the one skin?" },
            ["bather8b"] = new[] { "In winter the snow comes down the pipes. It doesn't last long.", "Upstairs they pay for this." },
        };
        static readonly string[] BossChat = { "Evening, boss.", "The takings are in the blue suitcase, boss.", "He says you can keep the chair warm, boss." };
        static readonly string[] TourChat = { "They clapped when I blinked.", "Forty dollars a photo. I'm putting the eggs through school.", "One of them asked if I was \"animatronic\"." };

        void NestPlayTick(float dt)
        {
            var w = under; var me = You.transform.position; w.NestTick(me, dt);
            if (nestFight) { NestFightTick(w); return; }
            if (!KingBeaten && firedAt > nestWired && Time.time - firedAt < 1) { StartNestFight(w, "Who brought THUNDER into my house?"); return; }
            if (You.Current != null || Hud.Busy || garageRide) return;
            if (!Save.kingMet && Flat(me - (w.O + Workplace.ThroneAt)).magnitude < 13) { Save.kingMet = true; Sfx("jingle_skill", 0.5f); NestSays("king8", "Closer. I don't bite. I bit one, once, and he sent a card.", 5); return; }
            if (Time.time < nestChatAt) return;
            Avatar near = null; float best = 4.6f; string key = null; foreach (var id in NestChat.Keys) { if (!w.People.TryGetValue(id, out var a) || a == null || !a.gameObject.activeInHierarchy) continue; float d = Flat(a.transform.position - me).magnitude; if (d < best) { best = d; near = a; key = id; } }
            foreach (var a in w.People.Values) if (a != null && a != near && a.LookAt != null) a.LookAt = null;
            if (near == null) { nestChatAt = Time.time + 0.5f; return; }
            var lines = key.StartsWith("guard") && Save.underEnd == 3 ? BossChat : key.StartsWith("guard") && Save.underEnd == 1 ? TourChat : NestChat[key]; nestChatAt = Time.time + 13; near.LookAt = You.Head; NpcLine(near, lines[Save.nestTalks++ % lines.Length], 3.8f);
        }

        // ---------- The king ----------

        static readonly string[] KingSmall =
        {
            "They say we run the world. We run a pool. It's enough work.", "The jet was my idea. The saucer was somebody's cousin.", "I took the photographs. One on every floor, so that somebody would come all the way down.",
            "The council? Nine men in curtains. They bring me salad on Thursdays and think it's a secret.", "I've been up twice. Too bright, and everybody was running with a small box on wheels.", "You'd make a good lizard. You have the patience, and terrible hair.",
        };

        static GameObject CoinHeap(Transform p) => Prop(p, k => { var gold = Shapes.Mat(Shapes.Hex("#E0B040"), 0.86f); var pale = Shapes.Mat(Shapes.Hex("#F0D07A"), 0.86f); for (int i = 0; i < 40; i++) { float a = i * 2.399f, r = 0.42f * Mathf.Sqrt(i / 40f); float h = 0.36f * (1 - r / 0.46f); k.Cyl(i % 3 == 0 ? pale : gold, new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r), 0.09f, 0.03f + h, 14); } });

        /// Whatever you were looking at on the way in, you look at him now.
        void FaceKing() { if (!CameraRig.FirstPerson) return; float from = Rig.Yaw; StartCoroutine(Over(0.35f, t => { if (CameraRig.FirstPerson && !garageRide) Rig.ShoulderFrom(Mathf.LerpAngle(from, 0, Mathf.SmoothStep(0, 1, t))); })); }

        void KingDial(Workplace w)
        {
            if (Hud.Dial != null) return; FaceKing(); bool carrying = Save.lettuceHeld; var items = new List<RadialDial.Item>();
            if (KingBeaten)
            {
                bool due = Save.day - Save.nestGoldDay >= 7; items.Add(new RadialDial.Item { Label = "His tribute", Tag = "+$10,000", ModelKey = "kinggold", Model = CoinHeap, Enabled = due, Sub = due ? "Once a week, counted out loud, with a lot of sighing." : "Once a week. The next one's in " + (7 - (Save.day - Save.nestGoldDay)) + " days.", Pick = () => { Save.nestGoldDay = Save.day; Earn(10000, "The king's tribute"); NestSays("king8", "...nine thousand nine hundred, ten thousand. I hope it's heavy."); } });
            }
            else
            {
                if (Save.kingCrown == 1) items.Add(new RadialDial.Item { Label = "His crown", Tag = "+$15,000", ModelKey = "kingcrown", Model = p => Prop(p, k => Scales.CrownShape(k, Vector3.zero)), Tint = Shapes.Hex("#D9A93A"), Sub = "It's still warm. Give it back, and you'll never have a better friend down here.", Pick = () => GiveCrown(w) });
                if (Save.kingState == 0) items.Add(new RadialDial.Item { Label = "Make a deal", Tag = "$" + LettucePay.ToString("N0") + " a day", ModelKey = "kinglettuce", Model = p => Prop(p, k => Workplace.LettuceBox(k, Vector3.zero, 20, true)), Tint = Shapes.Hex("#6FA83C"), Sub = "One crate of lettuce a day, from the farm on level 6. He pays in cash and doesn't haggle.", Pick = () => { Save.kingState = 1; Sfx("jingle_skill", 0.6f); NestSays("king8", "Green. Crisp. Every day. We have an understanding.", 4.5f); Toast("Pick a crate at the Ark's farm, on level 6, and bring it to him. $" + LettucePay.ToString("N0") + " for each one, one a day."); } });
                else items.Add(new RadialDial.Item { Label = "Hand over the crate", Tag = "+$" + LettucePay.ToString("N0"), ModelKey = "kinglettuce", Model = p => Prop(p, k => Workplace.LettuceBox(k, Vector3.zero, 20, true)), Enabled = carrying && Save.lettuceDay != Save.day, Sub = Save.lettuceDay == Save.day ? "He's had today's. He's still chewing." : carrying ? "He can smell it from here." : "You haven't got one. They grow it at the Ark's farm, on level 6.", Pick = () => { Save.lettuceHeld = false; Save.lettuceDay = Save.day; Earn(LettucePay, "Lettuce for the king"); NestSays("king8", new[] { "Listen to that. That's a crunch.", "Forty years of stew. You're a hero.", "The hatchlings get the hearts. I get the rest. That's kinging." }[Save.nestTalks++ % 3]); } });
            }
            items.Add(new RadialDial.Item { Label = "Just talk", Icon = "speech-balloon", Sub = "He has all the time in the world, and he's kept some of it in jars.", Pick = () => { Save[Need.Social] += 10; NestSays("king8", KingBeaten ? "You've made your point. It's in my wall." : Save.kingCrown == 0 && Save.nestTalks++ % 2 == 0 ? "They have my crown up there. In a cupboard, with the umbrellas. Lost and Found, they call it. It wasn't lost. I was asleep." : KingSmall[Save.nestTalks++ % KingSmall.Length], 6); if (Save.kingCrown == 0 && !KingBeaten && Save.First("kingcrownask")) StartCoroutine(After(6.5f, () => Toast("His crown is in the Lost and Found, behind locker 13 on level 4."))); } });
            if (!KingBeaten) items.Add(new RadialDial.Item { Label = "Take his gold", Tag = "$" + KingLoot.ToString("N0"), ModelKey = "kinggold", Model = CoinHeap, Tint = Shapes.Hex("#B3332E"), Enabled = Unarmed == null, Sub = Unarmed ?? (KingFriend ? "He'd call you a friend while you did it. Five guards, and no more favors." : "Five guards with pistols out of lost bags. Win, and he pays you every week. Lose, and you wake up by the elevator."), Pick = () => StartNestFight(w, "And I was going to offer you soup.") });
            Hud.OpenDial("The king", items, new RadialDial.Options { Icon = "crown", Text = KingBeaten ? "He sits up very straight without it." : KingFriend ? "\"Sit! Not there. That's somebody's suitcase.\"" : Save.kingState == 1 ? "\"Did you bring it? I've been smelling every elevator since breakfast.\"" : "\"You're the one who's been collecting my photographs.\"", Confirm = true });
        }

        void GiveCrown(Workplace w)
        {
            Save.kingCrown = 2; Save.kingState = 2; if (w.People.TryGetValue("king8", out var king) && king.TryGetComponent<Scales>(out var s)) s.Crown(true); Earn(15000, "The king's thanks"); Sfx("jingle_skill", 0.8f); Save[Need.Fun] = Mathf.Min(100, Save[Need.Fun] + 30);
            Burst(You.Head, Hud.Gold); NestSays("king8", "Oh. Oh, it still fits. Nobody has ever brought me anything back.", 6); StartCoroutine(After(6.5f, () => Toast("The king is your friend. Lettuce pays $4,000 now, and once a week you may take a handful from the hoard.")));
        }

        /// The crown, off its cushion in the Lost and Found.
        void TakeCrown(Workplace w)
        {
            Save.kingCrown = 1; if (w.LostCrown != null) w.LostCrown.SetActive(false); Workplace.CrownGone = true; Sfx("jingle_skill", 0.6f); AirSounds.Under("latch", 0.4f); Toast("Heavier than it looks, and warm. He'll want it on level 8.");
        }

        void PickLettuce() { Save.lettuceHeld = true; Sfx("ui_confirmation_002", 0.5f); Toast("One crate of lettuce, still cold. The king's on level 8."); }

        void Handful()
        {
            Save.nestGoldDay = Save.day; Earn(KingBeaten ? 8000 : 6000, "A handful from the hoard"); NestSays("tags8", KingBeaten ? "I'm writing it down. I'm writing it down in red." : "One handful, the king's friend, no tag. There.");
        }

        // ---------- The eggs ----------

        void WarmEggs(Workplace w)
        {
            Save.eggDay = Save.day; Save.nestEggs++; int left = 3 - Save.nestEggs % 3;
            if (left < 3) { NestSays("broody8", new[] { "Gently. Like bread.", "That one moved! Did you feel it?" }[Save.nestEggs % 2]); Toast(left + (left == 1 ? " more visit" : " more visits") + " and something in there will want to meet you."); return; }
            Workplace.Hatched = EggsHatched; w.Hatch(); AirSounds.Under("hatch", 0.9f); Sfx("jingle_skill", 0.6f); Save[Need.Fun] = Mathf.Min(100, Save[Need.Fun] + 30); Burst(w.O + new Vector3(70, 0.9f, 49.5f), Hud.Mint); NestSays("broody8", "Look at that. It thinks you're the sun.", 5);
            Toast(EggsHatched == 1 ? "It hatched! It looked at you, sneezed, and ran off to tell everyone." : EggsHatched + " little ones are running around down here because of you."); if (EggsHatched == 1) StartCoroutine(After(5, () => Earn(2000, "From a grateful mother")));
        }

        // ---------- The pool ----------

        IEnumerator Soak(Workplace w)
        {
            if (garageRide) yield break;
            BeginUnderRide(); var edge = Flat(w.St["soak8"].Stand); yield return WalkRound(edge, 5); var cam = Rig.Cam.transform; Vector3 c0 = cam.position; var r0 = cam.rotation; BeltSeat(true); AirSounds.Under("splash", 0.45f); Vector3 seat = w.O + new Vector3(20.4f, -0.42f, 23.4f), from = edge + new Vector3(-0.4f, 0.1f, 0); float gone = 0, gone0 = 0; const float In = 1.8f, Stay = 11, Out = 1.6f; var worn = Undress(); CanLetGo("Get out");
            Hud.Say("Hot. Hot hot hot. ...Oh, that's nice.", Hud.Gold, 3.2f);
            while (gone < In + Stay + Out && ShopIn == w)
            {
                float dt = Mathf.Min(Time.deltaTime, 0.1f); gone += dt; gone0 += dt; if (LetMeGo && gone < In + Stay) gone = gone < In ? In + Stay + Out * (1 - gone / In) : In + Stay; float k = gone < In ? Mathf.SmoothStep(0, 1, gone / In) : gone > In + Stay ? Mathf.SmoothStep(1, 0, (gone - In - Stay) / Out) : 1; var at = Vector3.Lerp(from, seat, k); at.y = Mathf.Lerp(from.y, seat.y, k) + Mathf.Sin(gone * 1.5f) * 0.018f * k; SitHere(at, Quaternion.Euler(0, Mathf.Lerp(250, 285, k), 0));
                float turn = Mathf.Lerp(20, 62, Mathf.InverseLerp(0, In + Stay, gone)); var to = at + Quaternion.Euler(0, 285 - turn, 0) * new Vector3(0, 1.25f, 3.1f); float e = Mathf.SmoothStep(0, 1, gone / 1.6f); var look = Quaternion.LookRotation(at + Vector3.up * 0.62f - to); cam.SetPositionAndRotation(Vector3.Lerp(c0, to, e), Quaternion.Slerp(r0, look, e)); Rig.Cam.fieldOfView = Mathf.Lerp(62, 52, e); Rig.Focus = at;
                Save[Need.Hygiene] += dt * 4; Save[Need.Energy] += dt * 2; Save[Need.Fun] += dt * 2; w.NestTick(You.transform.position, 0); yield return null;
            }
            Dress(worn); Save.minute += gone0 > 6 ? 40 : 5; if (ShopIn == w) UnderStand(w, edge, 60); garageRide = false; if (gone0 < 6) yield break; Toast(new[] { "You're the pinkest thing in the cave, and nobody said a word.", "The bather next to you says you're doing it right.", "The duck came over. It stayed a while." }[Save.nestTalks++ % 3]);
        }

        // ---------- The fight ----------

        void TakeEgg(Workplace w) { eggHeld = true; if (w.GoldEgg != null) w.GoldEgg.gameObject.SetActive(false); AirSounds.Under("hiss", 0.9f); StartNestFight(w, "THE EGG! They've got THE EGG!"); }

        static readonly Vector3[] GuardPosts = { new Vector3(40.5f, 0, 51.5f), new Vector3(47.5f, 0, 51.5f), new Vector3(30.5f, 0, 44.5f), new Vector3(56.5f, 0, 42.5f), new Vector3(44.5f, 0, 29.5f) };

        void StartNestFight(Workplace w, string shout)
        {
            if (nestFight || w == null || w.UnderLevel != 8) return;
            nestFight = true; nestFoes.Clear(); Save.kingState = Mathf.Min(Save.kingState, 1); NestSays("king8", shout, 4); AirSounds.Under("hiss", 1); Buzz(); foreach (var id in new[] { "guard8a", "guard8b", "guard8c" }) if (w.People.TryGetValue(id, out var a) && a != null) a.gameObject.SetActive(false);
            int gun = Arms.OfType(Arms.Pistol, true)[0]; for (int i = 0; i < KingGuards; i++)
            {
                var at = HouseGrid.ToWorld(w.Grid.NearestWalkable(HouseGrid.ToCell(w.O + GuardPosts[i]), HouseGrid.ToCell(w.O + GuardPosts[i]))); at.y = 0; if (Flat(at - You.transform.position).magnitude < 4) at = HouseGrid.ToWorld(w.Grid.NearestWalkable(HouseGrid.ToCell(at + Flat(at - You.transform.position + Vector3.forward * 0.01f).normalized * 6), HouseGrid.ToCell(at))); at.y = 0;
                var f = SpawnFoe(0, at, gun, 60, false, 106, 106, "Nest guard"); f.Body.transform.SetParent(w.transform, true); Scales.On(f.Body, i, 1.04f); f.Guard = new GuardMind { Beat = new[] { at, at, at, at }, Place = You.transform.position, SayAt = Time.time + 2 + i }; f.NextShot = Time.time + 2.2f + i * 0.5f; f.Engaged = Time.time; nestFoes.Add(f);
            }
            StartCoroutine(NestHides(w)); if (Save.gun >= 0 || Save.knife >= 0) Hud.Say("The elevator, or all five of them.", Hud.Coral, 3.5f);
        }

        /// Everybody who isn't paid to stay goes home and shuts the door.
        IEnumerator NestHides(Workplace w)
        {
            var goal = HouseGrid.ToCell(w.O + new Vector3(50.5f, 0, 8.5f)); var go = new List<(Avatar who, List<Vector2Int> way, int at)>(); foreach (var a in w.Scaly)
            {
                if (a == null || a.Limp || !a.gameObject.activeInHierarchy || a.name.Contains("king") || a == Who8(w, "king8") || a == Who8(w, "sun8") || a == Who8(w, "bather8a") || a == Who8(w, "bather8b") || a == Who8(w, "home8")) continue;
                if (w.Motion != null) w.Motion.Release(a); var p = a.transform.position; p.y = 0; var way = w.Grid.FindPath(w.Grid.NearestWalkable(HouseGrid.ToCell(p), HouseGrid.ToCell(p)), goal); if (way == null) continue; a.LookAt = null; a.Play("run", false, true); go.Add((a, way, 0)); if (go.Count % 3 == 0) yield return null;
            }
            float t = 0; while (w != null && go.Count > 0 && t < 40)
            {
                t += Time.deltaTime; for (int i = go.Count - 1; i >= 0; i--)
                {
                    var (who, way, at) = go[i]; if (who == null || who.Limp) { go.RemoveAt(i); continue; } if (at >= way.Count) { who.gameObject.SetActive(false); go.RemoveAt(i); continue; }
                    var to = Flat(HouseGrid.ToWorld(way[at]) - who.transform.position); if (to.magnitude < 0.3f) { go[i] = (who, way, at + 1); continue; } who.transform.position += to.normalized * Mathf.Min(to.magnitude, 4 * Time.deltaTime); who.transform.rotation = Quaternion.Slerp(who.transform.rotation, Quaternion.LookRotation(to), Time.deltaTime * 9);
                }
                yield return null;
            }
        }
        static Avatar Who8(Workplace w, string id) => w.People.TryGetValue(id, out var a) ? a : null;

        static readonly string[] GuardCries = { "Not the cushions! Aim at THEM!", "Which end does it come out of?", "For the king! For lunch!", "They're by the fire!", "I'm out! Who has the golf bag?" };

        void NestFightTick(Workplace w)
        {
            int up = 0; Foe near = null; foreach (var f in nestFoes) if (f.Active) { up++; if (near == null || Flat(f.Pos - You.transform.position).sqrMagnitude < Flat(near.Pos - You.transform.position).sqrMagnitude) near = f; }
            if (up > 0) { if (near != null && Time.time > nestChatAt) { nestChatAt = Time.time + 6; NpcLine(near.Body, GuardCries[Save.nestTalks++ % GuardCries.Length], 2.4f); } return; }
            nestFight = false; nestWired = Time.time; Save.kingState = 3; Save.nestGoldDay = Save.day; if (eggHeld) { eggHeld = false; Save.goldEgg = true; } int loot = KingLoot + (Save.goldEgg && Save.First("goldegg") ? EggWorth : 0); if (Who8(w, "king8") is Avatar k && k != null && k.TryGetComponent<Scales>(out var s)) s.Crown(false); if (Save.kingCrown == 2) Save.kingCrown = 3;
            NestSays("king8", "Enough! Enough. Take it. It never kept me warm anyway.", 6); Sfx("jingle_skill", 0.8f); StartCoroutine(After(3, () => { Earn(loot, "The king's gold"); Toast("The Nest is beaten. Every week the king pays you $10,000 to keep it that way."); }));
        }

        /// Off this level, however it went.
        void NestLeft()
        {
            nestFoes.Clear(); if (!nestFight && !eggHeld) return; bool egg = eggHeld; nestFight = eggHeld = false; Save.nestAngryDay = Save.day; if (!egg) { Toast("You got out. He won't want to see you today."); return; }
            Save.goldEgg = true; Save.First("goldegg"); Save.nestAngryDay = Save.day + 2; StartCoroutine(After(2, () => { Earn(EggWorth, "One golden egg"); Toast("You got out with the egg. The buyer didn't ask. The king won't see you for three days."); }));
        }

        /// They put you by the elevator with a warm stone under your head.
        void KnockedOutInNest(Workplace w)
        {
            nestFight = eggHeld = false; nestFoes.Clear(); nestWired = Time.time; Save.nestAngryDay = Save.day; if (w.GoldEgg != null) w.GoldEgg.gameObject.SetActive(!Save.goldEgg); foreach (var id in new[] { "guard8a", "guard8b", "guard8c" }) if (Who8(w, id) is Avatar a && a != null) a.gameObject.SetActive(true);
        }
    }
}
