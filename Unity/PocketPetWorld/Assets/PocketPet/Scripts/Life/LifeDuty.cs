using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The people whose job is your street: whoever brings the mail, and three beat cops who are nothing alike. One
    /// writes everything down, one has a price, and one still thinks you're a good kid.
    public partial class Life
    {
        /// You walked up to somebody in uniform. True when that was the whole conversation.
        bool DutyTalk(Avatar who, Local l, bool first)
        {
            var m = l.Memo; bool friend = m.like > 25;
            if (l.On == Local.Duty.Mail)
            {
                // Now and then there's something for you.
                if (Save.day - Save.mailDay >= 3) { Save.mailDay = Save.day; MailFor(who); return true; }
                NpcLine(who, first ? "Morning! I'm " + l.First + ". If it's a bill, I'm sorry. If it's a gift, I picked it out." : OneOf("Nothing for you today. That's good news, usually.", "Forty houses, nine dogs. I know them all by name.", "The house on the corner gets a lot of packages. I don't ask.", "You wouldn't believe what people mail."), 3.6f);
                return true;
            }
            switch (l.On)
            {
                case Local.Duty.KindCop:
                    if (Save.heat > 25 && friend && m.deedDay != Save.day) { m.deedDay = Save.day; m.lastDeed = -1; Save.heat = Mathf.Max(0, Save.heat - 8); NpcLine(who, "Your name came up at roll call. I told them you help people with their groceries. Don't make me a liar.", 4.6f); return true; }
                    NpcLine(who, first ? "Hi there! Officer " + l.Last + ". You need anything, you holler." : Save.heat > 50 ? "I'm worried about you. I mean it. It's not too late." : OneOf("How's Mochi? Give that dog a scratch for me.", "Quiet day. I like quiet days.", "The hot dog cart. Trust me. Extra onions."), 3.8f); return true;
                case Local.Duty.ByTheBook:
                    if (Save.heat <= 30) { NpcLine(who, first ? "Officer " + l.Last + ". You crossed outside the lines back there. Consider that a warning." : OneOf("Keep it moving. Have a lawful day.", "That's a no parking zone. So is that. So is that.", "I've written eleven tickets today. It's not even lunch."), 3.8f); return true; }
                    Ask(who, l, "Where were you last night?", new[]
                    {
                        ("speech-balloon", "Answer nicely", (System.Action)(() => { bool smooth = Random.value < 0.4f + SkillLevel(Skill.Charisma) * 0.06f; Save.heat = Mathf.Clamp(Save.heat + (smooth ? -4 : 3), 0, 100); NpcLine(who, smooth ? "...Alright. That checks out. For now." : "Bowling. On a Tuesday. I'm writing that down.", 3.4f); })),
                        ("cookie", "Offer a donut", () => { Save.heat = Mathf.Clamp(Save.heat + 2, 0, 100); m.like -= 5; NpcLine(who, "Is that a bribe? It smells like a bribe.", 3.2f); }),
                        ("man-running", "Walk away", () => { Save.heat = Mathf.Clamp(Save.heat + 5, 0, 100); m.like -= 8; NpcLine(who, "That's fine. I've got all day. I've got a pension.", 3.2f); }),
                    }); return true;
                case Local.Duty.OnTheTake:
                    int price = 200 + Mathf.RoundToInt(Save.heat) * 8; bool hot = Save.heat > 5;
                    Ask(who, l, first ? "Officer " + l.Last + ". This is an expensive street to do business on." : "There's my favorite citizen. What do you need?", new[]
                    {
                        ("money-with-wings", hot ? "Slip them $" + price : "Say hello with $50", (System.Action)(() =>
                        {
                            int pay = hot ? price : 50; if (Save.money < pay) { NpcLine(who, "Come back when your pockets are heavier.", 3); return; }
                            Spend(pay, "Officer " + l.Last); m.like = Mathf.Min(100, m.like + (hot ? 12 : 4)); if (hot) Save.heat = Mathf.Max(0, Save.heat - 25); NpcLine(who, hot ? OneOf("What file? I don't see a file.", "Funny, that report just fell in the shredder.") : "Coffee money. I'll remember that.", 3.4f);
                        })),
                        ("eyes", "Ask what they know", () => NpcLine(who, m.like < 15 ? "I know you haven't bought me lunch yet." : Save.heat > 50 ? "They've got your car on a list. Drive something else tomorrow." : "Nobody's looking at you. Keep it that way and we both stay happy.", 3.8f)),
                        ("waving-hand", "Just saying hi", () => NpcLine(who, "Hi costs nothing. Everything else does.", 3)),
                    }); return true;
            }
            return false;
        }

        void Ask(Avatar who, Local l, string says, (string icon, string label, System.Action pick)[] picks)
        {
            NpcLine(who, says, 5); pitchWho = who; pitchUntil = Time.time + 20; var items = new List<RadialDial.Item>();
            foreach (var (icon, label, pick) in picks) items.Add(new RadialDial.Item { Label = label, Icon = icon, Pick = () => { pitchUntil = Time.time + 3.5f; pick(); } });
            Hud.OpenDial("Officer " + l.Last, items, new RadialDial.Options { Icon = "police-officer", Text = says, Closed = () => pitchUntil = Time.time + 1 });
        }

        void MailFor(Avatar who)
        {
            int cash = Random.Range(3, 9) * 5;
            switch (Random.Range(0, 4))
            {
                case 0: NpcLine(who, "Got a card for you! Smells like perfume. Not my business.", 3.6f); Save.needs[(int)Need.Social] = Mathf.Min(100, Save.needs[(int)Need.Social] + 20); Toast("A handwritten card: \"Thinking of you!\""); break;
                case 1: NpcLine(who, "Refund check. Don't spend it all at once.", 3.2f); Earn(cash, "A refund in the mail"); break;
                case 2: NpcLine(who, "Package for you. It's been barking. I'm kidding! Dog treats.", 3.8f); Save.needs[(int)Need.Fun] = Mathf.Min(100, Save.needs[(int)Need.Fun] + 15); Toast("A box of treats for Mochi"); break;
                default: NpcLine(who, "Birthday money from an aunt. You have an aunt? Now you do.", 3.8f); Earn(cash * 2, "Birthday money, a little late"); break;
            }
        }
    }
}
