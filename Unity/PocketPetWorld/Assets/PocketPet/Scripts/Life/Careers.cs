using System.Collections.Generic;

namespace PocketPet
{
    /// The five careers, their ladders and pay, and the choices you face on the job.
    public static class Careers
    {
        public class Career
        {
            public string Id, Name, Place, Blurb, Icon, Color;
            public bool Open;
            public string[] Titles;
            public int[] Pay;          // dollars per game hour, by level
        }

        public static readonly Career[] All =
        {
            new Career
            {
                Id = "business", Name = "Business", Place = "Brightside Co., Downtown", Icon = "skills", Color = "#7C5CFF", Open = true,
                Blurb = "Emails, contracts and client deals. Climb from intern to CEO.",
                Titles = new[] { "Intern", "Assistant", "Associate", "Account Manager", "Team Lead", "Manager", "Senior Manager", "Director", "Vice President", "CEO" },
                Pay = new[] { 18, 22, 27, 33, 40, 48, 58, 70, 85, 110 },
            },
            new Career { Id = "chef", Name = "Chef", Place = "Hearth Kitchen, Main Street", Icon = "home", Color = "#E2463A", Blurb = "Cook at the stations, plate and serve, then write the menu.", Titles = new[] { "Dishwasher" }, Pay = new[] { 16 } },
            new Career { Id = "mechanic", Name = "Mechanic", Place = "Wrench & Co., Auto Row", Icon = "car", Color = "#3B4A63", Blurb = "Diagnose cars, swap parts and quote customers.", Titles = new[] { "Apprentice" }, Pay = new[] { 17 } },
            new Career { Id = "medical", Name = "Medical", Place = "Maple Clinic", Icon = "heart", Color = "#3FA8A0", Blurb = "Check patients, pick the right test, treat them.", Titles = new[] { "Orderly" }, Pay = new[] { 19 } },
            new Career { Id = "police", Name = "Police", Place = "Maple Police, Main Street", Icon = "find", Color = "#2D6CDF", Blurb = "Patrol in your cruiser, help people, solve small cases.", Titles = new[] { "Cadet" }, Pay = new[] { 18 } },
        };

        public static Career Find(string id) => System.Array.Find(All, c => c.Id == id);

        public static bool IsWorkday(int day) { int d = day % 7; return d >= 1 && d <= 5; }

        public const float Start = 9 * 60, End = 17 * 60;

        // ---------- Choices at work ----------

        public class Choice
        {
            public string Title, Text;
            public (string option, int score)[] Options;
        }

        static Choice C(string title, string text, params (string, int)[] options) => new Choice { Title = title, Text = text, Options = options };

        public static readonly Choice[] Emails =
        {
            C("Email: a late delivery", "A client writes: \"Our order is a week late and my boss is furious.\"",
                ("Apologize, give the new date and offer 10% off", 2), ("Forward it to Morgan", 0), ("Reply that delays happen", -1)),
            C("Email: can you cover for me?", "Leo asks if you can finish his slides because he's swamped.",
                ("Offer to help once your own work is done", 2), ("Drop everything and do all of it", 0), ("Ignore it", -1)),
            C("Email: a cheaper printer deal", "A vendor says they can cut our printer costs in half.",
                ("Ask for a written quote to compare", 2), ("Sign up right away", -1), ("Reply \"not interested\"", 0)),
            C("Email: numbers by noon", "Morgan needs this week's sales numbers by noon.",
                ("Send them now with a short summary", 2), ("Send the raw spreadsheet", 1), ("Ask for more time", -1)),
            C("Email: a refund request", "A customer wants a refund 3 months past the 30-day policy.",
                ("Explain the policy kindly and offer store credit", 2), ("Refund it anyway", 0), ("Just say no", -1)),
            C("Email: team lunch", "Everyone wants a team lunch Friday but can't pick a place.",
                ("Send a quick poll", 2), ("Pick your own favorite", 0), ("Cancel lunch", -1)),
            C("Email: a typo went out", "The newsletter you sent this morning spelled the client's name wrong.",
                ("Send a short correction and apologize", 2), ("Hope nobody notices", -1), ("Blame the spellchecker", 0)),
        };

        public static readonly (string doc, string details, bool approve)[] Papers =
        {
            ("Expense report", "$240 client lunch at Bean & Bloom. Receipt attached.", true),
            ("Expense report", "$1,900 for \"team pizza\". No receipt.", false),
            ("Catering contract", "Hearth Bakery, $600 a month, cancel any time with 30 days' notice.", true),
            ("Printer lease", "10 years, $900 a month, no way to cancel.", false),
            ("Budget request", "$3,000 for laptops for the 3 new hires.", true),
            ("Budget request", "$25,000 for a company yacht party.", false),
            ("Invoice", "Fresh Basket, $180. Matches order #2231.", true),
            ("Invoice", "$4,400 from a company nobody here has heard of.", false),
            ("Time-off request", "Priya asks for Friday off. Her work is done.", true),
        };

        public static readonly Choice[] Pitches =
        {
            C("Client: Pixel Toys", "They want more shoppers this holiday season.",
                ("A cozy holiday ad campaign", 2), ("Cut every price in half", 0), ("A long report on toy history", -1)),
            C("Client: Slice Pizza", "Their deliveries keep arriving cold.",
                ("Route-planning software for drivers", 2), ("More toppings", -1), ("A new logo", 0)),
            C("Client: Glow Salon", "Their chairs sit empty on weekday mornings.",
                ("Online booking with reminder texts", 2), ("A bigger sign", 0), ("Open at 5 AM", -1)),
            C("Client: Fresh Basket", "They throw away too much food.",
                ("Sell day-old food at a discount", 2), ("Order twice as much", -1), ("Stop selling fruit", 0)),
            C("Client: Hearth Bakery", "They want to grow without a second shop.",
                ("Sell wholesale to local cafes", 2), ("Raise prices 80%", -1), ("Close on weekends", 0)),
        };

        public static readonly Choice[] Standups =
        {
            C("Team stand-up", "Five sleepy faces look at you. How do you start?",
                ("Share yesterday's wins, then today's goals", 2), ("Read every email out loud", -1), ("Ask who's behind and why", 0)),
            C("Team stand-up", "Sam and Ava both want the same project.",
                ("Pair them up with clear roles", 2), ("Flip a coin", 0), ("Give it to whoever asked first", -1)),
        };

        public static readonly Choice[] Reviews =
        {
            C("Review Leo's work", "Leo's report is solid but the numbers on page 3 are off.",
                ("Praise what's good, point out the fix", 2), ("Fix it yourself quietly", 0), ("Tell him it's all wrong", -1)),
            C("Review Ava's pitch", "Ava's pitch is creative but runs 20 minutes long.",
                ("Help her cut it to the best 5 minutes", 2), ("Let it run long", 0), ("Scrap it", -1)),
        };
    }
}
