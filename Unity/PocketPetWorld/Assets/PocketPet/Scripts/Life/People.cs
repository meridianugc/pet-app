using System;
using System.Linq;
using UnityEngine;

namespace PocketPet
{
    /// What you remember about one person and how close you are.
    [Serializable]
    public class Bond
    {
        public string id;
        public bool met, dating, partner;
        public float friend, romance;
        public int likes, dislikes, facts, said, deep, dates;
        public int talkDay = -1, talks, lastDay = -1;
    }

    /// The townsfolk you can get to know: who they are, what they love, and where they spend the day.
    public static partial class People
    {
        public static readonly string[] Topics = { "Cars", "Cooking", "Dogs", "Music", "Sports", "Art", "Business", "Fitness", "Books", "Movies" };

        /// What you say to bring a topic up.
        public static readonly string[] TopicLine =
        {
            "Have you seen the new Vela Sprint?", "I tried a new pasta recipe last night.", "Mochi learned a new trick!", "Heard any good songs lately?",
            "Did you catch the game?", "I've been sketching a little.", "I'm thinking about starting a business.", "I've been working out a lot.",
            "Read anything good lately?", "Seen any good movies?",
        };

        /// What they bring up later, because they remember you talked about it.
        public static readonly string[] Callback =
        {
            "How's the car hunt going?", "Did that pasta turn out?", "How's Mochi doing?", "Found any new songs?",
            "Did your team win?", "Still sketching?", "How's the business idea?", "Still hitting the gym?",
            "Finish that book yet?", "Seen anything good since?",
        };

        /// Date plans built around a topic.
        public static readonly string[] DatePlan =
        {
            "Go to a car show", "Cook a fancy dinner together", "Take Mochi to the dog park", "See a live band",
            "Catch a game", "Paint at the art studio", "Tour the startup fair", "Go for a sunrise run",
            "Browse the bookshop", "Have a movie marathon",
        };

        public static readonly string[] LoveLine =
        {
            "Cars? Oh, don't get me started!", "I love cooking! What did you put in it?", "Dogs are the best. Give Mochi a scratch for me!", "Music is my whole life, honestly.",
            "Yes! What a game that was.", "Art is how I make sense of things.", "Ooh, tell me everything about it.", "Same! Want to work out together some time?",
            "I'm always reading something. Let's swap books!", "I love movies! We should go some time.",
        };

        public enum Trait { Warm, Goofy, Dreamy, Upbeat, Shy, Confident, Cheerful, LaidBack }

        public class Person
        {
            public string Id, Name, Pronoun, Model, Color;
            public int Skin, Hair, Top, Bottom;
            public Trait Trait;
            public int[] Likes; public int Dislike;
            public (string fact, int like)[] Facts;
            public Careers.Choice[] Deep;
            public int[] Spots;           // morning, afternoon, evening
            public string Hello, Intro;
            public string First => Name.Split(' ')[0];
            public string Them => Pronoun == "she" ? "her" : Pronoun == "he" ? "him" : "them";
        }

        static Careers.Choice D(string title, string text, params (string, int)[] options) => new Careers.Choice { Title = title, Text = text, Options = options };

        // Topic indexes, for readability.
        const int Cars = 0, Cooking = 1, Dogs = 2, Music = 3, Sports = 4, Art = 5, Business = 6, Fitness = 7, Books = 8, Movies = 9;

        /// A corner in some city: the middle of town there, and which of its doors (counted outward) they hang around.
        internal static readonly (string city, Vector3 mid, int nth)[] Corners =
        {
            ("Maple City", new Vector3(430, 0, -254), 0), ("Maple City", new Vector3(430, 0, -254), 3), ("Maple City", new Vector3(430, 0, -254), 7), ("Maple City", new Vector3(430, 0, -254), 11),
            ("Silver Bay", new Vector3(1100, 0, -80), 0), ("Silver Bay", new Vector3(1100, 0, -80), 3), ("Silver Bay", new Vector3(1100, 0, -80), 7), ("Silver Bay", new Vector3(1100, 0, -80), 11),
            ("Palm Shores", new Vector3(200, 0, -470), 0), ("Palm Shores", new Vector3(200, 0, -470), 3), ("Palm Shores", new Vector3(200, 0, -470), 7), ("Palm Shores", new Vector3(200, 0, -470), 11),
            ("Main Street", new Vector3(60, 0, -62), 2), ("Summit Street", new Vector3(80, 0, -160), 1), ("the Flats", new Vector3(180, 0, -160), 2),
        };

        static readonly Person[] First9 =
        {
            new Person { Id = "maya", Name = "Maya Chen", Pronoun = "she", Model = "Chef_Female", Skin = 1, Hair = 0, Top = 4, Bottom = 0, Color = "#E8835A", Trait = Trait.Warm,
                Likes = new[] { Cooking, Music }, Dislike = Cars, Spots = new[] { 0, 4, 1 },
                Hello = "Oh hi! Good to see you.", Intro = "Hi! I'm Maya. I bake way too much bread.",
                Facts = new[] { ("Grew up above her family's noodle shop", Cooking), ("Sings in a band on weekends", Music), ("Dreams of opening a bakery on Main Street", -1) },
                Deep = new[] {
                    D("Maya's big chance", "Maya: \"A shop on Main Street just opened up. Should I finally open my bakery?\"", ("Tell her she'd be amazing and offer to help", 2), ("Ask about the money side first", 1), ("Say it sounds too risky", -1)),
                    D("Maya's band", "Maya: \"My band wants to go on tour, but I'd be gone a whole month.\"", ("Ask what she really wants", 2), ("Tell her to stay here", 0), ("Joke that everyone would forget her", -1)) } },
            new Person { Id = "theo", Name = "Theo Brooks", Pronoun = "he", Model = "Casual3_Male", Skin = 3, Hair = 0, Top = 2, Bottom = 1, Color = "#4F7CC7", Trait = Trait.Goofy,
                Likes = new[] { Cars, Sports }, Dislike = Art, Spots = new[] { 6, 2, 7 },
                Hello = "Heyyy, look who it is!", Intro = "Theo. I fix cars and tell bad jokes.",
                Facts = new[] { ("Rebuilt a Torro Hauler with his dad at 16", Cars), ("Coaches a kids' soccer team", Sports), ("Is secretly scared of geese", -1) },
                Deep = new[] {
                    D("Theo's dad", "Theo: \"My dad's garage might close. He's had it for thirty years.\"", ("Offer to help spread the word", 2), ("Say things happen for a reason", 0), ("Change the subject to cars", -1)),
                    D("The goose incident", "Theo: \"Okay, real talk. A goose chased me across the whole park today.\"", ("Laugh with him and promise to keep it secret", 2), ("Say geese really are scary", 1), ("Tell everyone you know", -1)) } },
            new Person { Id = "rosa", Name = "Rosa Alvarez", Pronoun = "she", Model = "Casual2_Female", Skin = 2, Hair = 4, Top = 7, Bottom = 4, Color = "#E86A9A", Trait = Trait.Dreamy,
                Likes = new[] { Art, Dogs }, Dislike = Business, Spots = new[] { 3, 5, 0 },
                Hello = "Oh! Hello there.", Intro = "I'm Rosa. I paint the murals around town.",
                Facts = new[] { ("Paints the murals around town", Art), ("Has a three-legged dog named Taco", Dogs), ("Moved here from the coast last spring", -1) },
                Deep = new[] {
                    D("Rosa misses home", "Rosa: \"I miss the ocean. Some days this town doesn't feel like home yet.\"", ("Offer to show her your favorite spots", 2), ("Say she'll get used to it", 0), ("Tell her to move back", -1)),
                    D("Rosa's big wall", "Rosa: \"The town wants me to paint the whole library wall. What if I mess it up?\"", ("Remind her of her best mural", 2), ("Say it's only paint", 1), ("Say maybe she shouldn't", -1)) } },
            new Person { Id = "jordan", Name = "Jordan Reed", Pronoun = "they", Model = "Casual3_Female", Skin = 4, Hair = 1, Top = 8, Bottom = 1, Color = "#3FA8A0", Trait = Trait.Upbeat,
                Likes = new[] { Fitness, Sports }, Dislike = Books, Spots = new[] { 5, 1, 4 },
                Hello = "Hey! Perfect timing.", Intro = "Jordan! I'm the one always running laps around the pond.",
                Facts = new[] { ("Runs the Maple Park loop every morning", Fitness), ("Ran a marathon last year", Sports), ("Is learning to cook, badly", -1) },
                Deep = new[] {
                    D("Jordan's knee", "Jordan: \"I hurt my knee. No running for six weeks. I'm going a little crazy.\"", ("Suggest swimming together", 2), ("Tell them to rest up", 1), ("Say running is overrated anyway", -1)),
                    D("Toast trouble", "Jordan: \"I set off the smoke alarm making toast. Again.\"", ("Offer a cooking lesson", 2), ("Laugh about it together", 1), ("Say some people just can't cook", -1)) } },
            new Person { Id = "nina", Name = "Nina Patel", Pronoun = "she", Model = "Doctor_Female_Young", Skin = 3, Hair = 0, Top = 10, Bottom = 0, Color = "#8E6CDE", Trait = Trait.Shy,
                Likes = new[] { Books, Movies }, Dislike = Sports, Spots = new[] { 2, 3, 5 },
                Hello = "Oh, um, hi.", Intro = "I'm Nina. I work at the library.",
                Facts = new[] { ("Works nights at the town library", Books), ("Has seen every film at the Starlight cinema", Movies), ("Writes stories she's never shown anyone", -1) },
                Deep = new[] {
                    D("Nina's story", "Nina: \"I wrote a short story. Would you... want to read it?\"", ("Say you'd be honored", 2), ("Say maybe later", 0), ("Ask how long it is", -1)),
                    D("Too quiet", "Nina: \"People think I'm cold. I'm just really shy.\"", ("Tell her you like her quiet way", 2), ("Tell her to speak up more", 0), ("Agree she seems a bit cold", -1)) } },
            new Person { Id = "marcus", Name = "Marcus Hill", Pronoun = "he", Model = "Suit_Male", Skin = 5, Hair = 0, Top = 1, Bottom = 1, Color = "#2D3A52", Trait = Trait.Confident,
                Likes = new[] { Business, Cars }, Dislike = Movies, Spots = new[] { 7, 6, 2 },
                Hello = "Good to see you, friend.", Intro = "Marcus Hill. I start companies. Some of them even work.",
                Facts = new[] { ("Has started three companies, two flopped", Business), ("Keeps his Kestrel Ridge SUV spotless", Cars), ("Volunteers at the animal shelter on Sundays", -1) },
                Deep = new[] {
                    D("A tough pitch", "Marcus: \"Investors turned me down again today. Third time this month.\"", ("Ask what he learned from them", 2), ("Buy him a coffee", 1), ("Tell him to quit while he's ahead", -1)),
                    D("The shelter puppy", "Marcus: \"There's a puppy at the shelter nobody wants. I keep thinking about him.\"", ("Say maybe he's meant to adopt him", 2), ("Say he's too busy for a dog", 0), ("Shrug it off", -1)) } },
            new Person { Id = "ellie", Name = "Ellie Moss", Pronoun = "she", Model = "Worker_Female", Skin = 0, Hair = 3, Top = 5, Bottom = 3, Color = "#5BAA6E", Trait = Trait.Cheerful,
                Likes = new[] { Dogs, Fitness }, Dislike = Business, Spots = new[] { 4, 0, 3 },
                Hello = "Hiii! Is Mochi with you?", Intro = "I'm Ellie! I help out at the dog run.",
                Facts = new[] { ("Volunteers at the Maple Park dog run", Dogs), ("Bikes everywhere, rain or shine", Fitness), ("Grows tomatoes on her balcony", -1) },
                Deep = new[] {
                    D("Ellie's job offer", "Ellie: \"I got a job offer in the city. But I love it here.\"", ("Help her list what matters most", 2), ("Beg her to stay", 0), ("Say she should just go", 0)),
                    D("The tomato thief", "Ellie: \"Squirrels ate every tomato on my balcony. Every. Single. One.\"", ("Help her build a squirrel-proof planter", 2), ("Laugh", 0), ("Say tomatoes are overrated", -1)) } },
            new Person { Id = "ben", Name = "Ben Larsen", Pronoun = "he", Model = "Casual2_Male", Skin = 1, Hair = 2, Top = 9, Bottom = 2, Color = "#C98F5E", Trait = Trait.LaidBack,
                Likes = new[] { Music, Movies }, Dislike = Fitness, Spots = new[] { 1, 7, 0 },
                Hello = "Hey, what's up?", Intro = "I'm Ben. I play guitar at Bean & Bloom on Fridays.",
                Facts = new[] { ("Plays guitar at Bean & Bloom on Fridays", Music), ("Quotes old movies constantly", Movies), ("Used to cook on a cruise ship", -1) },
                Deep = new[] {
                    D("Stage fright", "Ben: \"I freeze up before every show. Even at the coffee shop.\"", ("Offer to sit in the front row", 2), ("Say everyone gets nervous", 1), ("Tell him to give up music", -1)),
                    D("Ben misses the sea", "Ben: \"Sometimes I miss cooking on that ship. Weird, right?\"", ("Suggest cooking dinner together", 2), ("Say it's not weird at all", 1), ("Say ships sound boring", -1)) } },
            new Person { Id = "june", Name = "June Harper", Pronoun = "she", Model = "OldClassy_Female", Skin = 0, Hair = 6, Top = 3, Bottom = 7, Color = "#B5523B", Trait = Trait.Warm,
                Likes = new[] { Cooking, Books }, Dislike = Cars, Spots = new[] { 6, 4, 6 },
                Hello = "Well hello, dear!", Intro = "I'm June. I've lived on Maple Lane for forty years.",
                Facts = new[] { ("Has lived on Maple Lane for forty years", -1), ("Bakes pies for the whole street", Cooking), ("Was the town librarian for decades", Books) },
                Deep = new[] {
                    D("Old photos", "June: \"I found photos of Maple Lane from long ago. Want to hear the stories?\"", ("Sit down and listen", 2), ("Ask for the short version", 0), ("Say you're busy", -1)),
                    D("June's steps", "June: \"I can't carry my groceries up the steps like I used to.\"", ("Offer to help her every week", 2), ("Suggest grocery delivery", 1), ("Say that's just getting older", -1)) } },
        };

        /// Everybody you can get to know: the nine around Maple, then the ones in the other cities (PeopleMore.cs).
        public static readonly Person[] All = First9.Concat(More()).ToArray();

        /// Places people hang out. Benches are seats; the rest are spots to stand and stroll.
        public static readonly (Vector3 at, float yaw, bool sit, string place)[] Spots = new (Vector3, float, bool, string)[]
        {
            (new Vector3(-33.5f, 0, -56.9f), 0, false, "Bean & Bloom"),               // 0
            (new Vector3(22f, 0, -56.9f), 0, false, "Main Street"),                   // 1
            (new Vector3(-12f, 0, -67.2f), 180, false, "Main Street"),                // 2
            (Vector3.zero, 0, true, "Maple Park"),                                    // 3 bench (set at start)
            (Vector3.zero, 0, true, "Maple Park"),                                    // 4 bench
            (new Vector3(-70.5f, 0, -46.5f), 200, false, "Maple Park"),               // 5 by the coffee cart
            (new Vector3(-6f, 0, -16.6f), 180, false, "Maple Lane"),                  // 6
            (new Vector3(9f, 0, -106.9f), 180, false, "Downtown"),                    // 7
        }.Concat(Corners.Select(c => (Vector3.zero, 0f, false, c.city))).ToArray();

        public static Person Get(string id) => Array.Find(All, p => p.Id == id);

        public static string Tier(Bond b)
        {
            if (!b.met) return "Not met yet";
            if (b.partner) return "Partner";
            if (b.dating) return "Dating";
            if (b.friend < 0) return "Not a fan";
            if (b.friend < 15) return "Acquaintance";
            if (b.friend < 40) return "Friendly";
            if (b.friend < 70) return "Friend";
            return "Best friend";
        }

        public static int JokeTaste(Trait t) => t switch { Trait.Goofy => 2, Trait.Upbeat => 1, Trait.LaidBack => 1, Trait.Cheerful => 1, Trait.Shy => -1, _ => 0 };
    }
}
