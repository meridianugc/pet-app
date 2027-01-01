using UnityEngine;

namespace PocketPet
{
    /// What people keep about you. Everything on the street that somebody would remember goes through here, so there is
    /// one place that hands it to the people who do the remembering.
    public partial class Life
    {
        /// Deeds: hit, beat, shoved, bumped, robbed, picked, threatened, broke-in, helped. Weight 0..1, how much it matters.
        void Remember(Avatar who, string deed, float weight)
        {
            if (deed != "helped" && deed != "bumped") CopSaw(who, deed); MindDid(who, deed, weight);
            switch (deed)
            {
                case "hit": case "beat": Locals.Did(who, Deed.Hit, weight); break;
                case "shoved": case "bumped": Locals.Did(who, Deed.Hit, weight * 0.4f); break;
                case "robbed": case "picked": Locals.Did(who, Deed.Robbed, weight); break;
                case "threatened": Locals.Did(who, Deed.Threatened, weight); break;
                case "broke-in": Locals.Did(who, Deed.BrokeIn, weight); break;
                case "helped": Locals.Did(who, Deed.Helped, weight); break;
            }
        }

        // ---------- The three who walk the beat ----------

        int warnedDay = -1; float copShoutAt;
        static readonly string[] CopStops = { "Hey! Police! Stay right there!", "I saw that! Hands where I can see them!", "Dispatch, send a car. I'm looking right at them." };

        /// A beat cop saw it happen. The kind one lets the first shove of the day go, the one on the take is easily distracted,
        /// and the one who goes by the book is already on the radio.
        void CopSaw(Avatar victim, string deed)
        {
            if (InPrison || InLockup || ShopIn != null || Time.time < copShoutAt) return; var me = You.transform.position; var cop = StreetCrowd.CopNear(me, 24, out var l); if (cop == null) return; bool self = cop == victim; var to = Flat(me - cop.transform.position);
            if (!self && (to.magnitude > 5 && Vector3.Angle(cop.transform.forward, to) > 80 || !Clear(cop.transform.position, me))) return; copShoutAt = Time.time + 6; bool small = deed == "hit" || deed == "shoved" || deed == "threatened";
            if (!self && small && l.On == Local.Duty.KindCop && warnedDay != Save.day) { warnedDay = Save.day; NpcLine(cop, "Hey! Knock it off. I'm only saying it once.", 3); return; }
            if (!self && l.On == Local.Duty.OnTheTake && (small || Random.value < 0.6f)) { NpcLine(cop, small ? "I'm on my break." : "Funny. I didn't see a thing.", 2.6f); return; }
            NpcLine(cop, Pick(CopStops), 2.6f); Sfx("whistle", 0.6f); CallItIn(self ? 0.5f : 2.5f, self || !small ? 2 : 1, self ? "You hit an officer. Every car in town heard it." : "A cop on the corner saw that."); if (self) Rap(Crime.Officer);
        }
    }
}
