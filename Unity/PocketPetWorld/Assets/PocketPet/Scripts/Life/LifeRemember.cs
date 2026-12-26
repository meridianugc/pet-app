namespace PocketPet
{
    /// What people keep about you. Everything on the street that somebody would remember goes through here, so there is
    /// one place that hands it to the people who do the remembering.
    public partial class Life
    {
        /// Deeds: hit, beat, shoved, bumped, robbed, picked, threatened, broke-in, helped. Weight 0..1, how much it matters.
        void Remember(Avatar who, string deed, float weight)
        {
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
    }
}
