using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Living Town 2: the street notices you. A loud car, a gun in your hand, blood on your shirt, Mochi: heads turn and
    /// somebody says something. Do something wild and phones come up; the clip lands on Glimmer. Stop for people at a
    /// crosswalk and they wave. And every few minutes something small happens near you that you can step into, or not.
    public partial class Life
    {
        float reactClock, sayAt, filmFor, filmedAt = -999, dramaAt = 150, wildAt = -99, stoppedAt, wavedAt, petAt; string wild; bool rolling;
        StreetCrowd.Moment drama; readonly List<StreetCrowd.Passer> filming = new List<StreetCrowd.Passer>();
        /// Something of somebody else's in your pocket, on its way back to them (or not).
        class Carried { public StreetCrowd.Passer Whose; public Local Who; public string What; public int Cash; public float Until; }
        Carried inPocket;
        /// For the test tour: start this one now.
        internal StreetCrowd.Drama? NextDrama;

        void SetUpReact()
        {
            StreetCrowd.YourCar = () => InCar ? MyCar : null;
            StreetCrowd.Dodged = (who, car) =>
            {
                var l = Locals.Of(who); if (l != null) Locals.Did(l, Deed.Threatened, 0.35f);
                Wild("almost ran somebody over");
                StartCoroutine(SayLater(who, 0.8f, OneOf("Watch where you're going!", "Are you out of your mind?!", "I'm walking here!", "Learn to drive!", "You almost killed me!")));
            };
        }

        System.Collections.IEnumerator SayLater(Avatar who, float wait, string line) { yield return new WaitForSeconds(wait); if (who != null && who.gameObject.activeInHierarchy) { NpcLine(who, line, 2.8f); sayAt = Time.time + 6; } }

        /// You did something people would film.
        void Wild(string what) { wild = what; wildAt = Time.time; RadioHears(what); }

        void ReactTick()
        {
            var crowd = Traffic != null ? Traffic.Crowd : null;
            if (crowd == null || !crowd.MovedIn || Town == null || AtWork || ShopIn != null || Underground || Deployed || Sniping || InTower) { filming.Clear(); return; }
            float dt = Time.deltaTime; if (dt <= 0) return;
            FolkTick(dt); WorksTick(dt); CarryTick(); DramaTick(crowd, dt); if (Save.wanted == 0 && !InFight) FameTick(crowd, dt); FilmTick(dt);
            if ((reactClock -= dt) > 0) return;
            reactClock = 0.3f;
            var me = InCar && MyCar != null ? MyCar.transform : You.transform; var at = me.position;
            bool calm = Save.wanted == 0 && !InFight && Time.time - alarmAt > 15;

            // Wild things in the car.
            if (InCar && MyCar != null)
            {
                float v = Mathf.Abs(MyCar.Speed);
                if (MyCar.Drifting && v > 7) Wild("drift");
                else if (Save.wanted > 0 && v > 13) Wild("police chase");
                if (v > 5) { rolling = true; stoppedAt = 0; }
                else if (v < 0.4f && rolling && (stoppedAt += 0.3f) > 0.5f && Time.time > wavedAt)
                    // You stopped and let somebody cross.
                    foreach (var p in crowd.Within(at + MyCar.transform.forward * (MyCar.Length / 2 + 3), 6))
                        if (p.OnRoad && p.Body.Hands.Now == PocketPet.Gesture.Kind.None && p.Pram == null)
                        {
                            wavedAt = Time.time + 25; rolling = false; crowd.Watch(p, MyCar.transform, 3, 1.2f); p.Body.Hands.Set(PocketPet.Gesture.Kind.Wave); p.HandsOff = 1.8f;
                            if (p.Who != null) Locals.Did(p.Who, Deed.Helped, 0.3f); if (Random.value < 0.5f) Remark(p, OneOf("Thank you!", "Thanks for stopping!", "You're a good one!")); break;
                        }
                if (calm && v > 19 && MyCar.transform.position.y < 3 && Time.time > sayAt) { var p = First(crowd.Within(at, 13), q => q.EyeFor <= 0); if (p != null) { crowd.Watch(p, MyCar.transform, 3, 0.8f); Remark(p, OneOf("Slow down!", "This is a neighborhood!", "Hey! Kids live here!")); } }
            }
            if (!calm) return;

            if (!InCar) GreetTick(crowd, at);
            // Eyes on what's worth looking at.
            var car = MyCar; bool nice = car != null && car.gameObject.activeInHierarchy && car.Spec != null && car.Spec.Price >= 90000 && (InCar || Flat(car.transform.position - at).magnitude < 9);
            bool gun = gunOut && !InCar, blood = Save.bloodOn > 0.3f && !InCar;
            bool dog = !InCar && Mochi != null && !MochiAway && !Mochi.Riding && Mochi.gameObject.activeInHierarchy && Flat(Mochi.transform.position - at).magnitude < 7;
            if (!nice && !gun && !blood && !dog) return;
            foreach (var p in crowd.Within(at, gun ? 16 : nice ? 14 : 9))
            {
                if (p.EyeFor > 0 || p.In != null || !Sees(p, at)) continue;
                float roll = Random.value;
                if (gun)
                {
                    crowd.Watch(p, You.transform, 5);
                    if (Time.time > sayAt) { Remark(p, OneOf("Whoa, whoa. Is that real?", "He's got a gun!", "Okay. I'm leaving. I'm leaving.", "Please put that away.")); if (p.Who != null) Locals.Did(p.Who, Deed.Threatened, 0.25f); }
                    if (crowd.Free(p) && p.Now == StreetCrowd.Doing.Walk) crowd.Bolt(p, at);
                    continue;
                }
                if (blood) { if (roll < 0.4f) { crowd.Watch(p, You.transform, 4); if (Flat(p.P - at).magnitude < 5 && Time.time > sayAt) Remark(p, OneOf("Oh my god. Are you okay?", "Is that... blood?", "You need a doctor. Or a lawyer.", "I didn't see anything.")); } continue; }
                if (nice && roll < 0.22f)
                {
                    crowd.Watch(p, car.transform, Random.Range(2.5f, 5), 0.7f);
                    if (Mathf.Abs(car.Speed) < 9 && Random.value < 0.35f) crowd.Stops(p, Random.value < 0.35f ? StreetCrowd.Why.Film : StreetCrowd.Why.Stare, Random.Range(2.5f, 5), car.transform, 0.7f);
                    if (Time.time > sayAt && Flat(p.P - at).magnitude < 9 && Mathf.Abs(car.Speed) < 7) Remark(p, OneOf("Nice ride!", "What does a car like that cost?", "That's a " + car.Spec.Name + "! In our street!", "Rev it! Come on, rev it!", "Must be nice.", "Can I get a picture?"));
                    continue;
                }
                if (dog && roll < 0.3f)
                {
                    crowd.Watch(p, Mochi.transform, 3.5f, 0.4f);
                    float d = Flat(p.P - Mochi.transform.position).magnitude;
                    if (d < 3.2f && Time.time > petAt && p.Sort != StreetCrowd.Sort.Commuter && p.Dog == null && crowd.Stops(p, StreetCrowd.Why.Pet, 4.6f, Mochi.transform, 0.4f)) { petAt = Time.time + 70; Remark(p, OneOf("Oh my gosh, hi! Hi, baby!", "Can I pet her? I'm petting her.", "Who's the best dog on this street?")); }
                    else if (Time.time > sayAt && d < 6) Remark(p, OneOf("Cute dog!", "Look at that face!", "What a good girl."));
                }
            }
        }

        static StreetCrowd.Passer First(List<StreetCrowd.Passer> l, System.Predicate<StreetCrowd.Passer> ok) { foreach (var p in l) if (ok(p)) return p; return null; }

        bool Sees(StreetCrowd.Passer p, Vector3 at) => Vector3.Angle(Quaternion.Euler(0, p.Yaw, 0) * Vector3.forward, Flat(at - p.P)) < 80;

        /// One person says one thing, and then the street is quiet for a bit.
        void Remark(StreetCrowd.Passer p, string line) { if (p?.Body == null) return; sayAt = Time.time + Random.Range(12f, 24f); NpcLine(p.Body.A, line, 2.8f); }

        // ---------- Filming ----------

        void FilmTick(float dt)
        {
            var crowd = Traffic.Crowd; var me = InCar && MyCar != null ? MyCar.transform : You.transform;
            if (wild != null && Time.time - wildAt < 0.5f && filming.Count == 0 && Time.time - filmedAt > 75)
            {
                foreach (var p in crowd.Within(me.position, 34)) { if (filming.Count >= 3) break; if (Sees(p, me.position) && Random.value < 0.6f && crowd.Stops(p, StreetCrowd.Why.Film, 6.5f, me, 0.8f)) filming.Add(p); }
                filmFor = 0; if (filming.Count == 0) filmedAt = Time.time - 70;       // nobody around: look again in a few seconds
            }
            if (filming.Count == 0) return;
            filmFor += dt; filming.RemoveAll(p => p.Body == null || p.Reason != StreetCrowd.Why.Film || p.Now != StreetCrowd.Doing.Stop);
            if (filmFor < 4.2f || filming.Count == 0) { if (filmFor > 7) filming.Clear(); return; }
            int phones = filming.Count; filming.Clear(); filmedAt = Time.time; Posted(wild, phones);
        }

        /// Somebody's clip of you is on Glimmer. Good for your following; less good if it was a crime.
        void Posted(string what, int phones)
        {
            bool stunt = what == "wheelie" || what == "knee down" || what == "lane split" || what == "crashed a motorcycle"; bool crime = what != "drift" && !stunt; bool big = Random.value < 0.08f;
            int gain = Save.glimOn ? Mathf.RoundToInt((12 + Save.glimFollowers * 0.012f) * phones * Random.Range(0.7f, 1.4f) * (big ? 6 : 1)) : 0;
            Save.glimFollowers += gain;
            if (crime) Save.heat = Mathf.Min(100, Save.heat + 1.5f * phones);
            string clip = what == "drift" ? "your drift" : what == "police chase" ? "you running from the police" : what == "wheelie" ? "your wheelie" : what == "knee down" ? "you dragging a knee" : what == "lane split" ? "you splitting lanes" : stunt ? "you coming off a motorcycle" : "your driving";
            Toast((big ? "A clip of " + clip + " is going viral" : "Somebody posted a clip of " + clip) + (gain > 0 ? "  ·  +" + Short(gain) + " followers" : crime ? "  ·  the police watch those too" : ""));
            if (gain > 0) Sfx("ui_pluck_001", 0.5f);
        }

        // ---------- Small dramas you can step into ----------

        void DramaTick(StreetCrowd crowd, float dt)
        {
            if (drama != null && drama.Over) { if (drama.Kind == StreetCrowd.Drama.Proposal && drama.Won) { Save.needs[(int)Need.Social] = Mathf.Min(100, Save.needs[(int)Need.Social] + 4); } drama = null; dramaAt = Random.Range(170f, 380f); }
            if (drama == null)
            {
                bool now = NextDrama != null; if (!now && (InCar || Save.wanted > 0 || InFight || gunOut || (dramaAt -= dt) > 0)) return;
                var kind = NextDrama ?? (StreetCrowd.Drama)Random.Range(0, 5); if (!now) dramaAt = 6;      // the right people may not be here yet
                if (!now && kind == StreetCrowd.Drama.Wallet && inPocket != null) return;
                drama = crowd.Begin(kind, SayDrama); if (drama != null) NextDrama = null; return;
            }
            var m = drama; var me = You.transform.position; bool foot = !InCar;
            switch (m.Kind)
            {
                case StreetCrowd.Drama.Fan: case StreetCrowd.Drama.Grudge: MetDrama(m); break;
                case StreetCrowd.Drama.Snatch:
                    if (m.Step == 1 && foot && m.A != null && Flat(m.A.P - me).magnitude < 1.45f)
                    {
                        var thief = m.A; m.Caught(); crowd.Watch(thief, You.transform, 6); Haptics.Hit(0.4f); Sfx("impactTin_medium_001", 0.3f);
                        NpcLine(thief.Body.A, OneOf("Okay, okay! Take it!", "Fine! It's just a bag!", "Get off me! Here!"), 2.6f);
                        inPocket = new Carried { Whose = m.B, What = "purse", Cash = Random.Range(60, 260), Until = Time.time + 80 };
                        Hud.Say("You've got the purse. She's waiting for it.", Hud.Gold, 3.5f);
                    }
                    break;
                case StreetCrowd.Drama.Wallet:
                    if (foot && Flat(m.At - me).magnitude < 0.9f)
                    {
                        inPocket = new Carried { Whose = m.A, Who = m.A.Who, What = "wallet", Cash = Random.Range(40, 190), Until = Time.time + 60 };
                        Sfx("ui_pluck_001", 0.5f); Hud.Say("A wallet with $" + inPocket.Cash + " in it. They can't be far.", Hud.Gold, 4); m.End();
                    }
                    break;
                case StreetCrowd.Drama.LostDog:
                    if (m.Dog.Owner == null)
                    {
                        if (m.T % 11 < dt && m.A.Body != null && Flat(m.A.P - me).magnitude < 40) NpcLine(m.A.Body.A, OneOf("Biscuit! Biscuuuit!", "Here, boy! Biscuit!", "Has anybody seen a dog?"), 2.8f);
                        if (foot && Flat(m.Dog.transform.position - me).magnitude < 1.7f) { m.Dog.Roam = null; m.Dog.Owner = You.transform; Hud.Say("Got him. Somebody is calling for this dog.", Hud.Gold, 3.5f); }
                    }
                    else if (Flat(m.A.P - me).magnitude < 3.2f)
                    {
                        m.Dog.Owner = m.A.Body.A.transform; m.A.Dog = m.Dog; m.A.Sort = StreetCrowd.Sort.DogWalker; int thanks = Random.Range(20, 70); var who = m.A;
                        m.End(); Thanked(who, OneOf("Biscuit! Oh, thank you, thank you!", "You found him! I was going out of my mind!"), thanks, "Lost dog found");
                    }
                    break;
            }
        }

        void CarryTick()
        {
            var c = inPocket; if (c == null) return;
            bool there = c.Whose != null && !c.Whose.Gone && c.Whose.Body != null;
            if (!InCar && there && Flat(c.Whose.P - You.transform.position).magnitude < 1.9f && c.Whose.Now != StreetCrowd.Doing.Inside)
            {
                inPocket = null; if (drama != null && drama.Kind == StreetCrowd.Drama.Snatch) drama.End();
                Traffic.Crowd.Stops(c.Whose, StreetCrowd.Why.Stare, 3.5f, You.transform);
                Thanked(c.Whose, c.What == "purse" ? OneOf("You got it back! I can't believe you did that!", "Oh, bless you. Everything's still here!") : OneOf("My wallet! I didn't even notice!", "You could've kept that. Thank you."), Mathf.RoundToInt(c.Cash * (c.What == "purse" ? 0.4f : 0.25f)), c.What == "purse" ? "She made you take a reward" : "For being honest");
            }
            else if (Time.time > c.Until || there && Flat(c.Whose.P - You.transform.position).magnitude > 90 || !there && Time.time > c.Until - 35)
            {
                inPocket = null; Earn(c.Cash, "Nobody came back for the " + c.What); if (c.Who != null) Locals.Did(c.Who, Deed.Robbed, 0.4f);
            }
        }

        void Thanked(StreetCrowd.Passer who, string line, int money, string why)
        {
            if (who.Body != null) { NpcLine(who.Body.A, line, 3.6f); Locals.Did(who.Body.A, Deed.Helped); }
            Earn(money, why); Save.needs[(int)Need.Social] = Mathf.Min(100, Save.needs[(int)Need.Social] + 10); GainXp(Skill.Charisma, 25);
            if (Save.glimOn && Random.value < 0.5f) { int gain = 15 + Mathf.RoundToInt(Save.glimFollowers * 0.01f); Save.glimFollowers += gain; Toast("Somebody posted what you did  ·  +" + Short(gain) + " followers"); }
        }
    }
}
