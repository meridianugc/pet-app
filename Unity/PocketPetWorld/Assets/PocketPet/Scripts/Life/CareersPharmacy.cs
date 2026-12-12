namespace PocketPet
{
    /// Willow Pharmacy: the choices you face filling scripts and helping customers,
    /// and the questions on the Maple Community College licensing exam.
    public static partial class Careers
    {
        public static readonly Choice[] Fills =
        {
            C("Script: amoxicillin", "The label says 10 days, but the bottle you counted holds 7 days' worth.",
                ("Recount and fill the full 10 days", 2), ("Fill 7 and say \"come back later\"", -1), ("Send it out anyway", -1)),
            C("Script: a kid's dose", "The child's dose looks like an adult dose. The doctor's office is open.",
                ("Call the doctor to double-check", 2), ("Fill it as written", -1), ("Cut the dose in half yourself", -1)),
            C("Script: two refills left", "The customer asks for all the refills at once before a long trip.",
                ("Check their plan's vacation rule, then fill what's allowed", 2), ("Fill them all, no questions", 0), ("Refuse outright", -1)),
            C("Script: a new allergy", "Their profile says penicillin allergy. The script is for penicillin.",
                ("Hold it and call the doctor for another option", 2), ("Fill it, the doctor knows best", -1), ("Ask the customer if it's a big deal", 0)),
        };

        public static readonly Choice[] Counsels =
        {
            C("Customer: a new blood pressure pill", "\"Do I take this with food? And what if I miss one?\"",
                ("Explain timing, missed doses and side effects to watch for", 2), ("\"Just read the leaflet\"", -1), ("\"Take two if you miss one\"", -1)),
            C("Customer: a bad cold", "\"What's the strongest thing you've got? I have a big meeting.\"",
                ("Ask about their other meds, then suggest something safe", 2), ("Hand them the biggest box", 0), ("Tell them to call in sick", 0)),
            C("Customer: grandma's pill box", "She mixes up her morning and evening pills.",
                ("Set up a labeled weekly organizer with her", 2), ("Tell her to try harder", -1), ("Write it on a sticky note", 0)),
            C("Customer: price shock", "\"This costs HOW much?\"",
                ("Check for a generic and a discount card", 2), ("\"That's the price, sorry\"", 0), ("Give them half the bottle", -1)),
        };

        public static readonly (string doc, string details, bool approve)[] Scripts =
        {
            ("Prescription", "Signed by Dr. Shah at Maple Clinic, dated today, dose looks normal.", true),
            ("Prescription", "The doctor's signature is printed in the same ink as the rest. No clinic phone number.", false),
            ("Prescription", "Refill from last month, same patient, same dose. Insurance approved.", true),
            ("Prescription", "Quantity says 30, but someone added a zero to make it 300.", false),
            ("Prescription", "From an out-of-town clinic. You called and they confirmed it.", true),
            ("Prescription", "Written for a patient who passed away last year, per your records.", false),
        };

        /// The licensing exam: pick the safe, professional answer.
        public static readonly Choice[] Exam =
        {
            C("Exam question 1", "A patient takes two medicines that can interact badly. What comes first?",
                ("Contact the prescriber before filling", 2), ("Fill both and add a warning sticker", -1), ("Let the patient decide", -1)),
            C("Exam question 2", "How should most liquid antibiotics for kids be stored?",
                ("Follow the label, often in the fridge", 2), ("Always in a warm cupboard", -1), ("It never matters", -1)),
            C("Exam question 3", "A customer can't read the small print on their label. You...",
                ("Print a large-type label and go over it out loud", 2), ("Tell them to ask a relative", -1), ("Skip it, they'll be fine", -1)),
            C("Exam question 4", "Which records must a pharmacy keep accurate at all times?",
                ("Counts of controlled medicines", 2), ("Only the cash register", -1), ("None, it's honor system", -1)),
            C("Exam question 5", "A script looks altered. What's the right move?",
                ("Hold it and verify with the prescriber", 2), ("Fill half of it", -1), ("Fill it if they seem nice", -1)),
            C("Exam question 6", "Expired medicine on the shelf should be...",
                ("Pulled and set aside for proper disposal", 2), ("Sold at a discount", -1), ("Left until someone notices", -1)),
            C("Exam question 7", "A patient asks for advice on a symptom that sounds serious. You...",
                ("Send them to a doctor or urgent care right away", 2), ("Sell them something for it", -1), ("Tell them to sleep it off", -1)),
        };
    }
}
