namespace PocketPet
{
    /// What people keep about you. Everything on the street that somebody would remember goes through here, so there is
    /// one place that hands it to the people who do the remembering.
    public partial class Life
    {
        /// Deeds: hit, beat, shoved, bumped, robbed, picked, threatened, broke-in, helped. Weight 0..1, how much it matters.
        void Remember(Avatar who, string deed, float weight) { }
    }
}
