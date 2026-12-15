using UnityEngine;

namespace PocketPet
{
    /// Line pools for spoken chatter. Most lines are stitched from two or three parts,
    /// so the same exchange rarely comes out the same way twice.
    public static class Lines
    {
        static string Pick(string[] a) => a[Random.Range(0, a.Length)];
        static string Join(params string[] parts) => string.Join(" ", System.Array.FindAll(parts, p => !string.IsNullOrEmpty(p)));

        static readonly string[] HiA = { "Yo.", "Hey.", "Finally.", "There you are.", "Took you long enough.", "Sup.", "Oh, nice.", "Ayy.", "Look who it is.", "About time." };
        static readonly string[] HiB = { "You got it?", "Let's make this quick.", "Same as I said, right?", "Don't keep me waiting.", "I've been standing here forever.", "You alone?", "Keep it low-key.", "Cops been around?", "I brought cash.", "" };
        public static string BuyerHello() => Join(Pick(HiA), Pick(HiB));

        static readonly string[] ThxA = { "Appreciate it.", "Pleasure doing business.", "Good looking out.", "Bet.", "You're a lifesaver.", "Perfect.", "That's what I'm talking about.", "Solid.", "Nice doing business.", "Respect." };
        static readonly string[] ThxB = { "Same time next week?", "Don't tell anyone.", "Stay safe out here.", "My cousin might hit you up.", "I'll be back.", "Later.", "You didn't see me.", "", "", "" };
        public static string BuyerThanks() => Join(Pick(ThxA), Pick(ThxB));

        static readonly string[] NoA = { "No thanks.", "Not interested.", "Uh, no.", "Hard pass.", "Nah.", "Get away from me.", "Seriously?", "Not today.", "I'm good.", "Wow. No." };
        static readonly string[] NoB = { "I'm late for work.", "My mom lives on this street.", "Do I look like I want that?", "Good luck though.", "I'm calling it a night.", "Leave me alone.", "", "", "" };
        public static string StreetNo() => Join(Pick(NoA), Pick(NoB));

        static readonly string[] YesA = { "What have you got?", "Keep your voice down. How much?", "Funny you ask.", "Okay, okay.", "You read my mind.", "Wait, for real?", "Maybe. Show me." };
        static readonly string[] YesB = { "I was just looking.", "Quick, though.", "Don't rip me off.", "Cash only, right?", "" };
        public static string StreetYes() => Join(Pick(YesA), Pick(YesB));

        static readonly string[] CopA = { "Maple Police!", "Police!", "Hey, you!", "Freeze!", "Stop right there!" };
        static readonly string[] CopB = { "Don't move!", "Hands where I can see them!", "On the ground!", "You're not getting away!", "Stop running!" };
        public static string Cop() => Join(Pick(CopA), Pick(CopB));

        static readonly string[] Yells =
        {
            "The pigeons are filing a report on all of us!", "Who moved the moon? Put it back!", "I told you the buses can hear us!",
            "Spare a dollar for my spaceship?", "Don't look at that streetlight, it knows things.", "Tuesday owes me money!",
            "I used to be a dentist, you know!", "They took my shoes, and my other shoes!", "Hey! Hey! That's my sidewalk!",
            "The rain is just the sky being dramatic!", "I'm the mayor of this block!", "Everybody's sleeping wrong!",
            "My cat's a better driver than you!", "Who's got the time? Not me!", "The motel's haunted, I'm telling you!",
            "I had a dream about soup!", "Stop following me, shadow!", "This used to be a nice street!",
            "The ice cream truck never comes here!", "I'll fight the wind! Come on!", "They don't make sandwiches like they used to!",
            "You! You've got honest eyes!", "I invented the high five, look it up!", "Somebody stole the letter I from the motel!",
        };
        public static string Yell() => Pick(Yells);

        static readonly string[] Mumbles = { "Mm.", "Cold tonight.", "Leave me be.", "Got a dollar?", "Huh?", "Too bright.", "Just resting my eyes.", "Go on. Get." };
        public static string Mumble() => Pick(Mumbles);

        static readonly string[] RushA = { "Hey! Over here!", "Psst. You holding?", "You're the one, right?", "Yo, wait up!", "Hold up, hold up.", "Heard you're the one to see.", "Excuse me!" };
        static readonly string[] RushB = { "I need some.", "I got cash.", "Just a little.", "Real quick.", "Please, man.", "" };
        public static string RushAsk() => Join(Pick(RushA), Pick(RushB));
    }
}
