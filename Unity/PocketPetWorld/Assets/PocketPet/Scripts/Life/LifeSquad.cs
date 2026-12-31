using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// The people who go out with you. Six on the payroll, four in the truck. Each has a trade, a temper and a story, and what
    /// they think of you. They can be hurt for days, they can walk out, and they can die, and then they stay dead.
    /// Who's who and what happens to them out there is here; talking, hiring and the empty bunk are in LifeSquadTalk.cs.
    public partial class Life
    {
        internal enum Craft { Rifle, Medic, Gunner, Marksman, Breacher }
        internal enum Temper { Calm, Careful, Hothead, Reckless, Joker, Quiet }
        internal class SquadFace
        {
            public string Name, Model, Was, Bad, Why; public int Skin, Hair, Fee; public float Aim = 1; public Craft Does; public Temper Is; public string[] Story;
            public bool Female => Model.Contains("Female");
        }
        internal const int ArmyFrom = 4, HiresFrom = 8, SquadOut = 4; internal int SquadMost => CompanyOpen ? 12 : 6;

        /// 0-3 came with the contract, 4-7 are the ones you served with, the rest turn up at the post looking for work.
        internal static readonly SquadFace[] SquadFaces =
        {
            new SquadFace { Name = "Dalton", Model = "Casual_Bald", Skin = 2, Hair = 1, Does = Craft.Rifle, Is = Temper.Calm, Aim = 1.15f, Story = new[] { "Nineteen years of this. My knees say thirty.", "I had a team before this one. I still count to the old number sometimes.", "I'm going to tell you their names once. Then we don't talk about it. Okay?" } },
            new SquadFace { Name = "Vance", Model = "Casual2_Female", Skin = 1, Hair = 1, Does = Craft.Medic, Is = Temper.Careful, Story = new[] { "I was an emergency nurse in a town you've never heard of. Saturdays were worse than this.", "Everybody I've lost, I could tell you what they had for breakfast.", "If it's ever me, don't let Boone hold the needle. Promise." } },
            new SquadFace { Name = "Boone", Model = "Casual3_Male", Skin = 0, Hair = 4, Does = Craft.Gunner, Is = Temper.Joker, Story = new[] { "I'm saving for a boat. I can't swim. It's a goal.", "My kid thinks I drive a truck. I do drive a truck. Sometimes.", "I talk so I don't hear it. You knew that, right? Everybody knows that." } },
            new SquadFace { Name = "Imani", Model = "Casual3_Female", Skin = 5, Hair = 0, Does = Craft.Marksman, Is = Temper.Quiet, Aim = 1.2f, Story = new[] { "...", "My grandmother hunted. She said: if you're proud of it, you did it wrong.", "I'm glad it's you walking in front. I don't say that." } },

            new SquadFace { Name = "Cole", Model = "Casual_Bald", Skin = 1, Hair = 0, Does = Craft.Rifle, Is = Temper.Calm, Aim = 1.2f, Story = new[] { "Feels wrong without a flag on the sleeve. Feels fine without the paperwork.", "I had a desk. It had a plant on it. I watched that plant for four months.", "I'd have come for nothing. Don't tell Harrow." } },
            new SquadFace { Name = "Okafor", Model = "Worker_Female", Skin = 3, Hair = 3, Does = Craft.Medic, Is = Temper.Calm, Story = new[] { "Stay with me. See? I still say it in my sleep.", "The clinic was good. Clean. Nobody ever ran in it.", "You were heavy, you know. In Saltwell. I never told you how heavy." } },
            new SquadFace { Name = "Ruiz", Model = "Casual3_Male", Skin = 5, Hair = 6, Does = Craft.Gunner, Is = Temper.Hothead, Story = new[] { "Cars don't shoot back. I got bored in a week.", "They put my picture up at the garage. Employee of the month. I was the only employee.", "You could've asked anybody. You asked me second. I checked." } },
            new SquadFace { Name = "Lindqvist", Model = "Casual2_Female", Skin = 1, Hair = 3, Does = Craft.Marksman, Is = Temper.Quiet, Aim = 1.15f, Story = new[] { "It smells like oranges here too. Under the other smells.", "I burned every single thing I cooked. They kept me because I was on time.", "I'll watch your back. I got used to what it looks like." } },

            new SquadFace { Name = "Kovac", Model = "Casual_Male", Skin = 1, Hair = 3, Fee = 2500, Does = Craft.Gunner, Is = Temper.Hothead, Aim = 0.95f, Was = "Two wars and one wedding. The wedding was louder.", Bad = "I go forward. People say that's bad. The ones behind me never say it.", Why = "I hit a man in the last company. He had it coming, and he had an uncle.", Story = new[] { "This gun and me, we've had disagreements. I won.", "The wedding was mine. It didn't take.", "First boss who ever asked what I think. I think: more bullets. But thank you." } },
            new SquadFace { Name = "Reed", Model = "Worker_Female", Skin = 0, Hair = 4, Fee = 3000, Does = Craft.Medic, Is = Temper.Joker, Was = "Ambulances. Nine years. I've delivered four babies and one goat.", Bad = "I make jokes. If I stop making jokes, that's when you worry.", Why = "The ambulance paid me eleven dollars an hour. Next question.", Story = new[] { "You've got good veins. That's a compliment where I come from.", "The goat's name was Kevin. We still write.", "I stopped joking today for a whole hour. You noticed. Nobody notices." } },
            new SquadFace { Name = "Obi", Model = "Casual2_Male", Skin = 5, Hair = 0, Fee = 3500, Does = Craft.Marksman, Is = Temper.Calm, Aim = 1.3f, Was = "I guarded elephants from people. Now I guard people from people.", Bad = "Nothing goes wrong with me. Things go wrong near me. I wait until they stop.", Why = "The park closed. The elephants went north. They didn't ask me along.", Story = new[] { "You breathe too much when you aim. Everybody does.", "One of them used to steal my hat. Every day. Eleven years.", "I'll go back when there's something to go back to. Until then this is a good place to sit." } },
            new SquadFace { Name = "Petra", Model = "Casual3_Female", Skin = 1, Hair = 3, Fee = 1800, Does = Craft.Breacher, Is = Temper.Reckless, Was = "I took buildings down for a living. With people out of them, usually.", Bad = "I open the door before you've finished saying which door.", Why = "Demolition got safe. It isn't the same.", Story = new[] { "Every wall has a place where it wants to fall over. People too.", "I've got nine fingers. Count them. Everybody thinks it's ten.", "I waited for you to say go today. On purpose. Did you see?" } },
            new SquadFace { Name = "Yusuf", Model = "Casual2_Male", Skin = 3, Hair = 0, Fee = 1500, Does = Craft.Rifle, Is = Temper.Careful, Was = "I grew up four streets from here. I know which stairs are missing.", Bad = "I look twice. Some people die of looking twice. More die of looking once.", Why = "They live in my house. I want it back.", Story = new[] { "That bakery had a line round the corner on Fridays. My father was always first in it.", "I saw my door today. They painted it. Who paints a door in a war?", "When it's over you'll eat at my table. There's no table. I'll build it." } },
            new SquadFace { Name = "Marlow", Model = "Casual_Male", Skin = 0, Hair = 5, Fee = 5000, Does = Craft.Rifle, Is = Temper.Calm, Aim = 1.3f, Was = "Everywhere. Twice. It was better the first time.", Bad = "My back. Everything else has already gone wrong and I was there.", Why = "I retired. I fished. I'm not a man who should be left alone with a fish.", Story = new[] { "You check your corners like somebody who's been told to, not somebody who's been shot. Keep it that way.", "I wrote it all down once. Four hundred pages. I used it to light the stove, a chapter at a time.", "I was going to make this the last one. Then you went and ran it properly." } },
            new SquadFace { Name = "Juno", Model = "Casual2_Female", Skin = 3, Hair = 7, Fee = 2200, Does = Craft.Breacher, Is = Temper.Quiet, Was = "Locks. Then doors. Then doors with somebody behind them.", Bad = "I don't say when I'm hurt. You'd have to look.", Why = "Somebody here's worth following. I heard that. I came to see.", Story = new[] { "Hm.", "I left a drawing on your bunk. It's you. The nose is wrong.", "I don't stay anywhere. I've been here a while now. That's strange." } },
            new SquadFace { Name = "Sato", Model = "Casual_Male", Skin = 1, Hair = 0, Fee = 4000, Does = Craft.Medic, Is = Temper.Careful, Was = "Surgeon. A real one, with a parking space.", Bad = "My hands are perfect. It's my sleep that isn't.", Why = "I made one mistake, on somebody important. Here nobody's important, so everybody is.", Story = new[] { "That stitch on your arm is a disgrace. Sit down.", "I still know the parking space number. Forty-one.", "You haven't asked what the mistake was. Everybody asks. Thank you." } },
        };

        SquadHand HandOf(int who) => Save.hands.Find(h => h.who == who);
        internal List<SquadHand> OnPayroll => Save.hands.FindAll(h => !h.lost && !h.left);
        bool FitToGo(SquadHand h) => !h.lost && !h.left && h.back <= Save.tourDay && h.away <= Save.tourDay;
        /// The four in the truck: whoever isn't dead, gone, in the hospital or told to stay.
        List<SquadHand> HandsOut { get { var l = Save.hands.FindAll(h => FitToGo(h) && !h.stays); if (l.Count > SquadOut) l.RemoveRange(SquadOut, l.Count - SquadOut); return l; } }

        /// The first time: the four who came with the contract.
        void SquadMeets() { if (Save.hands.Count > 0) return; for (int i = 0; i < 4; i++) Save.hands.Add(new SquadHand { who = i, trust = 35 }); }

        // Who's out with you at this moment, as numbers in SquadFaces.
        readonly List<int> squadWho = new List<int>();
        void PickSquad() { SquadMeets(); squadWho.Clear(); if (lakeOn && lakeDay != LakeHome) { for (int i = 0; i < 4; i++) squadWho.Add(i); return; } foreach (var h in HandsOut) squadWho.Add(h.who); }

        partial class Ally { public int Who = -1; public float Blood = 1, Patch, Aim = 1, Quick = 1, Tough = 1; public bool Bleeding, Dead, Hurt; public Ally Helping; public Escort Legs; public Transform Middle; public Image Heart, Ring; }

        /// What a temper does in a fight.
        void SuitsTemper(Ally a, SquadFace f)
        {
            a.Aim = f.Aim; a.Quick = a.Tough = 1;
            switch (f.Is) { case Temper.Calm: a.Aim *= 1.1f; break; case Temper.Careful: a.Quick = 1.15f; a.Tough = 0.75f; break; case Temper.Hothead: a.Quick = 0.7f; a.Aim *= 0.9f; a.Tough = 1.15f; break; case Temper.Reckless: a.Quick = 0.75f; a.Tough = 1.35f; break; case Temper.Quiet: a.Aim *= 1.05f; break; }
            var h = HandOf(f == null ? -1 : System.Array.IndexOf(SquadFaces, f)); if (h != null) a.Aim *= 1 + Mathf.Min(h.jobs, 10) * 0.015f;
        }
        static string TradeGun(Craft t) => t == Craft.Gunner ? "m60" : t == Craft.Marksman ? "m14" : t == Craft.Breacher ? "benelli_m4" : "m4a1";
        internal static string TradeName(Craft t) => t == Craft.Gunner ? "Machine gunner" : t.ToString();
        internal static string TemperSays(Temper t) => t switch { Temper.Calm => "Calm: shoots straight when it's loud", Temper.Careful => "Careful: hard to hit, slower to shoot", Temper.Hothead => "Hothead: shoots a lot, gets shot at a lot", Temper.Reckless => "Reckless: fast, and it shows", Temper.Joker => "Joker: everybody likes everybody a little more", _ => "Quiet: takes longer to know" };

        // ---------- Who says it ----------

        /// The four who came with you have most of the lines. When one of them isn't there, somebody who is says it instead: a
        /// woman for a woman and a man for a man where there's a choice, so the words still fit.
        string Stand(string who)
        {
            int k = System.Array.IndexOf(HarrowNames, who); if (k < 0 || lakeOn || squadWho.Contains(k) && !squad.Exists(a => a.Who == k && a.Dead) || Save.hands.Count == 0) return who; if (AtBase && HandOf(k) is SquadHand at && !at.lost && !at.left) return who;
            if (squadWho.Count == 0) return "Kite"; bool her = SquadFaces[k].Female; var up = squadWho.FindAll(w => !squad.Exists(a => a.Who == w && a.Dead)); if (up.Count == 0) return "Kite"; var like = up.FindAll(w => SquadFaces[w].Female == her); var from = like.Count > 0 ? like : up; return SquadFaces[from[k % from.Count]].Name;
        }
        string WithStands(string text) { if (!OnContract || text == null) return text; foreach (var n in HarrowNames) if (text.Contains(n)) { var s = Stand(n); if (s != n) text = text.Replace(n, s); } return text; }

        // ---------- Hit, and not getting up by themselves ----------

        /// Only where it counts: the first street and Dry Lake let everybody get up again.
        bool ForReal => InKarsaCity && !lakeOn && (missionStage == JobStage || missionStage == AttackStage || missionStage == CityStage && Save.tourDay > 0 || missionStage == CellStage) && (!Shooting || tourBlood);
        bool tourBlood;                 // the "squad" test tour bleeds; the others keep everybody on their feet
        const float BleedSeconds = 80; RectTransform heartsUi; bool handOnWound;

        static Vector3 MiddleOf(Ally a) { if (a.Middle == null && a.Body != null) foreach (var t in a.Body.GetComponentsInChildren<Transform>()) if (t.name == "Hips") { a.Middle = t; break; } return a.Middle != null ? a.Middle.position : a.Pos; }

        void WentDown(Ally a)
        {
            a.Helping = null; if (!ForReal || a.Who < 0) return; if (a.Hurt || Random.value < 0.45f + (a.Tough > 1.2f ? 0.15f : 0)) { a.Bleeding = true; a.Blood = 1; a.Patch = 0; Radio(a.Name, new[] { "I'm hit! I'm hit bad!", "Oh. Oh no. That's a lot of blood.", "Can't feel my leg. Somebody!" }[Random.Range(0, 3)], 2.6f); }
        }

        /// Down and bleeding. Someone has to get there: you, or whoever carries the bag.
        void BleedTick(Ally a, float dt)
        {
            var at = Flat(MiddleOf(a)); a.Blood -= dt / BleedSeconds; var doc = squad.Find(m => m.Helping == a);
            if (doc == null) { float near = 60; foreach (var m in squad) if (m.Active && m.Helping == null && m.Who >= 0 && SquadFaces[m.Who].Does == Craft.Medic) { float d = Flat(m.Pos - at).magnitude; if (d < near) { near = d; doc = m; } } if (doc != null) { doc.Helping = a; Radio(doc.Name, "I'm on " + a.Name + "! Cover me!", 2); } }
            HeartOver(a); if (a.Blood <= 0) SquadLost(a);
        }

        /// The one with the bag, on the way there and then on their knees beside them. True while that's what they're doing.
        bool HelpTick(Ally a, float dt)
        {
            var o = a.Helping; if (o == null) return false; if (o.Body == null || !o.Bleeding || o.Dead) { a.Helping = null; if (a.Body != null) WoundPose.Off(a.Body); return false; }
            a.Legs ??= new Escort { B = a.Body }; a.Legs.B = a.Body; var to = Flat(MiddleOf(o)); if (Flat(to - a.Pos).magnitude > 1.25f) { Lead(a.Legs, to, 4.6f, dt, 1.1f); return true; }
            var pose = WoundPose.On(a.Body); pose.Now = WoundPose.Shape.Knee; pose.Arms = WoundPose.Hands.Brace; a.Body.Play("idle", false, true); var look = Flat(to - a.Pos); if (look.sqrMagnitude > 0.02f) a.Body.transform.rotation = Quaternion.Slerp(a.Body.transform.rotation, Quaternion.LookRotation(look), dt * 6);
            o.Blood += dt / BleedSeconds; o.Patch += dt / 7; if (o.Patch >= 1) { Patched(o, false); a.Helping = null; WoundPose.Off(a.Body); } return true;
        }

        /// Your hands on it. True while the button is yours.
        bool Bandage(float dt, Vector3 me)
        {
            Ally best = null; float near = 2.2f; foreach (var a in squad) if (a.Bleeding && !a.Dead) { float d = Flat(MiddleOf(a) - me).magnitude; if (d < near) { near = d; best = a; } } if (best == null) return false;
            if (scoreHeld || jobHeld) best.Blood = Mathf.Min(1, best.Blood + dt / BleedSeconds); if (HoldFor(dt, RoleIs(FieldMedic) ? 1.6f : 3.4f, "red-heart", null)) Patched(best, true); return true;
        }

        void Patched(Ally a, bool you)
        {
            a.Bleeding = false; a.Hurt = true; a.Down = a.Frozen = false; a.Hp = 45; a.Aim *= 0.8f; HeartOff(a); Gore.GetUp(a.Body); a.Body.Play("standup", true); a.NextShot = Time.time + 2; WoundPose.On(a.Body).Limp = 0.7f; Sfx("ui_confirmation_002", 0.5f); Haptics.Hit(0.4f);
            var h = HandOf(a.Who); if (h != null) { h.back = Mathf.Max(h.back, Save.tourDay + Random.Range(3, 7)); if (you) Trusts(h, 12); } NpcLine(a.Body, you ? new[] { "You came back. Okay. Okay.", "I owe you. Write it down.", "Is it bad? Don't tell me." }[Random.Range(0, 3)] : "I can walk. I can walk.", 2.6f);
        }

        /// That's all there was.
        void SquadLost(Ally a)
        {
            a.Dead = true; a.Bleeding = false; a.Down = true; HeartOff(a); if (!a.Body.Limp) a.Body.Freeze("death"); if (a.Held != null) a.Held.SetActive(false); var h = HandOf(a.Who); if (h != null) { h.lost = true; h.back = Save.tourDay; } Haptics.Hit(1); PlayClip(Resources.Load<AudioClip>("PocketPet/Places/thunder_far"), 0.12f);
            foreach (var o in OnPayroll) Trusts(o, -5); var says = squad.Find(m => m.Active); Hud.Say(a.Name + " is gone.", Hud.Coral, 4); if (says != null) StartCoroutine(SaidAfter(says.Name, new[] { "No. No, no. Come on. Come on!", "Leave it. LEAVE it. We've got to move.", a.Name + "? ... " + a.Name + "?" }[Random.Range(0, 3)], 2.4f)); if (!Shooting) Save.Write();
        }
        System.Collections.IEnumerator SaidAfter(string who, string line, float wait) { yield return new WaitForSeconds(wait); if (OnContract) Radio(who, line, 3); }

        /// The day's over with somebody still on the ground: whoever's standing gets to them, or nobody does.
        void SettleWounded(bool won)
        {
            foreach (var a in squad.ToArray()) { if (!a.Bleeding || a.Dead) continue; bool doc = squad.Exists(m => m.Active && m.Who >= 0 && SquadFaces[m.Who].Does == Craft.Medic); if (Random.value < (doc ? 0.95f : won ? 0.4f + a.Blood * 0.5f : 0.25f + a.Blood * 0.45f)) { Patched(a, false); var h = HandOf(a.Who); if (h != null) h.back = Save.tourDay + Random.Range(5, 9); } else SquadLost(a); }
        }

        void Trusts(SquadHand h, int by) { if (h == null) return; if (by > 0 && SquadFaces[h.who].Is == Temper.Quiet) by = Mathf.Max(1, by * 2 / 3); h.trust = Mathf.Clamp(h.trust + by, 0, 100); }
        /// What they make of how that went.
        string SquadAfterJob(bool won, int days)
        {
            SettleWounded(won); string news = ""; foreach (var a in squad) { if (a.Dead) news += "\n\n" + a.Name + " didn't come back."; else if (a.Hurt && HandOf(a.Who) is SquadHand w) { w.back += days; int left = w.back - Save.tourDay; if (left > 0) news += "\n\n" + a.Name + " is in the tent with the red cross. " + (left == 1 ? "One more day." : left + " more days."); } } bool joker = squad.Exists(a => !a.Dead && a.Who >= 0 && SquadFaces[a.Who].Is == Temper.Joker); foreach (var a in squad) { if (a.Dead) continue; var h = HandOf(a.Who); if (h == null) continue; if (won) h.jobs++; Trusts(h, (won ? 6 : -3) + (won && joker ? 2 : 0) - Mathf.Min(civHits, 3) * 8); }
            return news;
        }

        /// Somebody who trusts you doesn't leave you lying there. Once a job.
        bool pulledUp;
        bool PulledUp()
        {
            if (pulledUp || !(missionStage == JobStage || missionStage == AttackStage || missionStage == CityStage) || tourSolo && missionStage == JobStage) return false; var me = You.transform.position; Ally by = null; float near = 45; foreach (var a in squad) { var h = HandOf(a.Who); if (!a.Active || h == null || h.trust < 60) continue; float d = Flat(a.Pos - me).magnitude; if (d < near) { near = d; by = a; } } if (by == null) return false;
            pulledUp = true; Gore.Clean(You.Look); Save.hp = 55; Save.armor = ArmorFull / 2; foreach (var f in foes) f.NextShot = Mathf.Max(f.NextShot, Time.time + 3.5f); var side = Flat(by.Pos - me).normalized; by.Body.transform.position = CityStand(new Vector2(me.x + side.x * 1.3f, me.z + side.z * 1.3f), 2); Radio(by.Name, new[] { "Not today. UP. Up!", "I've got you. You're fine. Stop looking at it.", "You don't get to do that. On your feet." }[Random.Range(0, 3)], 3); Trusts(HandOf(by.Who), 3); return true;
        }

        // ---------- The hearts ----------

        void HeartOver(Ally a)
        {
            if (heartsUi == null) { heartsUi = Ui.Rect("Bleeding", Hud.Root); Ui.Stretch(heartsUi); heartsUi.SetAsFirstSibling(); }
            if (a.Heart == null) { var back = RoundPart(a.Name, heartsUi, HudDark, 72, Vector2.zero); back.rectTransform.anchorMin = back.rectTransform.anchorMax = Vector2.one / 2; back.raycastTarget = false; a.Heart = back; Hud.Art(back.transform, ActIcons.Art("red-heart"), Vector2.zero, 38); a.Ring = RingPart("Blood", back.transform, Hud.Coral, 78, 0.1f); Hud.AddCaption(back.transform, a.Name); }
            var p = Rig.Cam.WorldToScreenPoint(MiddleOf(a) + Vector3.up * 0.9f); bool on = !Hud.Busy; if (p.z < 0) { p.x = Screen.width - p.x; p.y = 0; } RectTransformUtility.ScreenPointToLocalPointInRectangle(heartsUi, p, null, out var at); var half = heartsUi.rect.size / 2 - new Vector2(150, 130); a.Heart.rectTransform.anchoredPosition = new Vector2(Mathf.Clamp(at.x, -half.x, half.x), Mathf.Clamp(at.y, -half.y, half.y));
            if (a.Heart.gameObject.activeSelf != on) a.Heart.gameObject.SetActive(on); a.Ring.fillAmount = a.Blood; a.Ring.color = a.Blood < 0.35f ? Hud.Coral : Hud.Gold; float beat = Mathf.Lerp(2.6f, 1.3f, a.Blood); a.Heart.transform.localScale = Vector3.one * (1 + 0.07f * Mathf.Max(0, Mathf.Sin(Time.time * 6.28f * beat)));
        }
        void HeartOff(Ally a) { if (a.Heart != null) Destroy(a.Heart.gameObject); a.Heart = a.Ring = null; }
    }
}
