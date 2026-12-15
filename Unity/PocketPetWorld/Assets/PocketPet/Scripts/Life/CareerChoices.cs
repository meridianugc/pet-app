namespace PocketPet
{
    /// The calls you make on the job at Hearth Kitchen, Wrench & Co., Maple Clinic and
    /// Maple Police. Each has one best answer (2), an okay one (0 or 1) and a poor one (-1).
    public static partial class Careers
    {
        // ---------- Hearth Kitchen ----------

        public static readonly Choice[] Orders =
        {
            C("Order: two burgers, medium", "Ticket says medium. The patties are thick and the grill is ripping hot.",
                ("Sear both sides, then finish on the cooler side", 2), ("Cook them fast on full heat", -1), ("Microwave them first", -1)),
            C("Order: mushroom risotto", "The rice is almost done but looks a little dry.",
                ("Add warm stock a ladle at a time and stir", 2), ("Pour in cold water", 0), ("Serve it as it is", -1)),
            C("Order: salmon, no butter", "Table 6 says no butter, they're dairy-free.",
                ("Use olive oil and a clean pan", 2), ("Use a tiny bit of butter", -1), ("Ask the server to double-check", 1)),
            C("Order: pancakes for a kid", "A little one wants pancakes shaped like a dog.",
                ("Make a pup face with blueberry eyes", 2), ("Plain round ones", 0), ("Say it's not on the menu", -1)),
            C("Order: rush hour", "Six tickets just printed at once.",
                ("Start the slowest dishes first", 2), ("Do them in the order they came", 0), ("Panic and start all six", -1)),
        };

        public static readonly Choice[] Tastings =
        {
            C("Taste the soup", "Tomato soup tastes flat.",
                ("A pinch of salt and a splash of vinegar", 2), ("A cup of sugar", -1), ("More water", -1)),
            C("Taste the sauce", "The pasta sauce is a bit too salty.",
                ("Add a peeled potato and some cream", 2), ("Add more salt to balance it", -1), ("Serve it anyway", 0)),
            C("Taste the chili", "It's so spicy your eyes water.",
                ("Stir in beans and a spoon of sour cream", 2), ("Add more chili flakes", -1), ("Warn the servers", 1)),
        };

        public static readonly Choice[] Preps =
        {
            C("Prep: onions", "You need a big tray of diced onions.",
                ("Use a sharp knife, curl your fingers", 2), ("Smash them with a pan", -1), ("Use yesterday's onions", 0)),
            C("Prep: chicken", "Raw chicken, and the salad station is right next to you.",
                ("Use the red board and wash up after", 2), ("Same board as the lettuce", -1), ("Wipe the board with a towel", 0)),
            C("Prep: the walk-in fridge", "The milk's date was two days ago.",
                ("Toss it and note it on the order sheet", 2), ("Smell it and use it", -1), ("Leave it for someone else", 0)),
        };

        public static readonly Choice[] Specials =
        {
            C("Plan tomorrow's special", "Fresh Basket has a deal on peaches and corn.",
                ("Grilled peach and corn salad", 2), ("Peach pizza with corn", 0), ("Skip the special", -1)),
            C("Plan tomorrow's special", "It's going to rain all day tomorrow.",
                ("A cozy beef stew with fresh bread", 2), ("Ice cream sundaes", -1), ("Cold gazpacho", 0)),
        };

        public static readonly Choice[] Trainees =
        {
            C("Train Kai", "Kai, the new prep cook, is cutting carrots way too slowly.",
                ("Show the claw grip, then let him try", 2), ("Do it for him", 0), ("Tell him to hurry up", -1)),
            C("Train Kai", "Kai burned a whole pan of garlic.",
                ("Show the right heat and have him redo it", 2), ("Yell \"Again!\"", -1), ("Ignore it", 0)),
        };

        // ---------- Wrench & Co. ----------

        public static readonly Choice[] Diagnoses =
        {
            C("Diagnose: a squeal", "The car squeals loudly every time it brakes.",
                ("Check the brake pads", 2), ("Turn up the radio", -1), ("Replace the engine", -1)),
            C("Diagnose: won't start", "The engine clicks but won't start. The lights are dim.",
                ("Test the battery", 2), ("Change the tires", -1), ("Add more gas", 0)),
            C("Diagnose: smoke", "White smoke and a sweet smell from the hood.",
                ("Check the coolant for a leak", 2), ("Spray air freshener", -1), ("Top up the oil", 0)),
            C("Diagnose: pulls left", "The car drifts left on a straight road.",
                ("Check the tire pressure and alignment", 2), ("Steer a bit right", -1), ("New headlights", -1)),
            C("Diagnose: warning light", "The check engine light is on, nothing else seems wrong.",
                ("Plug in the code reader", 2), ("Put tape over the light", -1), ("Tell them to wait and see", 0)),
        };

        public static readonly Choice[] Quotes =
        {
            C("Quote a customer", "Mrs. Lee's brakes need new pads ($180). The rotors are fine.",
                ("Quote the pads and show her the old ones", 2), ("Quote pads and rotors, $520", -1), ("Say it's all fine", -1)),
            C("Quote a customer", "A student's car needs a $900 repair. The car is worth $1,200.",
                ("Explain both and let them decide", 2), ("Do the repair without asking", -1), ("Tell them to buy a new car", 0)),
            C("Quote a customer", "The part is on backorder for a week.",
                ("Give an honest date and offer a used part", 2), ("Promise it tomorrow", -1), ("Say nothing", 0)),
        };

        public static readonly Choice[] Mentors =
        {
            C("Help Rae", "Rae the apprentice stripped a bolt and looks worried.",
                ("Show her how to use an extractor", 2), ("Fix it yourself without a word", 0), ("Tell Gus on her", -1)),
            C("Help Rae", "Rae wants to learn engine work but only gets oil changes.",
                ("Let her assist on the next engine job", 2), ("Say she's not ready", -1), ("Give her a manual to read", 1)),
        };

        // ---------- Maple Clinic ----------

        public static readonly Choice[] Patients =
        {
            C("Patient: a sore throat", "Fever, sore throat, white spots on the tonsils.",
                ("Do a quick strep test", 2), ("Send them home with candy", -1), ("Order an X-ray", 0)),
            C("Patient: a twisted ankle", "A runner's ankle is swollen and bruised. They can walk, barely.",
                ("Ice, raise it, and X-ray to rule out a break", 2), ("Tell them to run it off", -1), ("Wrap it and send them off", 0)),
            C("Patient: always tired", "They feel tired every day and look pale.",
                ("Ask about sleep and run a blood test", 2), ("Tell them to drink coffee", -1), ("Prescribe vacation", 0)),
            C("Patient: a nervous kid", "A six-year-old is scared of the shot.",
                ("Explain it gently and give a sticker after", 2), ("Do it fast while they're not looking", 0), ("Skip the shot", -1)),
            C("Patient: a bee sting", "Their lips are swelling and they feel dizzy.",
                ("Get the doctor and the EpiPen right now", 2), ("Put ice on it", -1), ("Wait and see", -1)),
        };

        public static readonly (string doc, string details, bool approve)[] Labs =
        {
            ("Blood test", "Iron is low. Everything else is normal. Matches the tiredness.", true),
            ("Blood test", "Labeled for Ben Larsen, but the chart is for Ben Larson.", false),
            ("Strep test", "Positive. Patient name and date match.", true),
            ("Urine test", "Sample is from last Tuesday. Too old to use.", false),
            ("X-ray", "Clear image of the right ankle, no break. Signed by the tech.", true),
            ("X-ray", "Image is of the left ankle. The patient hurt their right.", false),
        };

        public static readonly Choice[] Charts =
        {
            C("Update a chart", "You gave Mr. Hill his medicine at 2:10 PM.",
                ("Write the exact time and dose", 2), ("Write \"afternoon\"", 0), ("Skip it, you'll remember", -1)),
            C("Update a chart", "The patient told you about an allergy to penicillin.",
                ("Add it in red to the allergy list", 2), ("Mention it to someone later", 0), ("Forget it", -1)),
        };

        public static readonly Choice[] Rounds =
        {
            C("Rounds: room 2", "Mrs. Moss had surgery yesterday and says the pain is getting worse.",
                ("Check the wound and call Dr. Shah", 2), ("Give double medicine", -1), ("Tell her it's normal", 0)),
            C("Rounds: room 3", "A patient wants to go home but still has a fever.",
                ("Explain why one more night is safer", 2), ("Let them go", -1), ("Tell them they can't", 0)),
        };

        // ---------- Maple Police ----------

        public static readonly Choice[] Calls =
        {
            C("Call: a lost dog", "A girl says her beagle ran off near Maple Park.",
                ("Get a description and check the park", 2), ("Tell her dogs come back", 0), ("Hang up, it's not police work", -1)),
            C("Call: loud music", "Neighbors on Maple Lane say a party is too loud at 11 PM.",
                ("Ask the host kindly to turn it down", 2), ("Arrest everyone", -1), ("Ignore the call", -1)),
            C("Call: a fender bender", "Two cars bumped at the Main Street light. Nobody's hurt.",
                ("Make sure they're safe, swap info, write it up", 2), ("Decide who's right on the spot", 0), ("Ticket both", -1)),
            C("Call: a cat in a tree", "A cat has been in the oak by the school for two hours.",
                ("Call the fire department's ladder truck", 2), ("Climb up yourself in uniform", 0), ("Shake the tree", -1)),
            C("Call: a stolen bike", "A teen says his red bike was taken from outside Pixel Toys.",
                ("Take a report and check the store's camera", 2), ("Tell him to buy a lock", 0), ("Lend him your bike", -1)),
        };

        public static readonly (string doc, string details, bool approve)[] Reports =
        {
            ("Incident report", "Fender bender, both drivers' info, photos and time. Complete.", true),
            ("Incident report", "Says the theft was at 3 PM, but the store camera shows 1 PM.", false),
            ("Lost and found", "Wallet turned in with $40 and an ID. Owner called.", true),
            ("Ticket", "Parking ticket for a car that was parked legally in a marked spot.", false),
            ("Witness statement", "Signed and dated. Matches what the camera shows.", true),
        };

        public static readonly Choice[] Patrols =
        {
            C("On patrol", "A driver is going 15 over near the school at pickup time.",
                ("Pull them over and give a warning or ticket", 2), ("Follow them for a while", 0), ("Wave and drive on", -1)),
            C("On patrol", "An older man looks lost on Downtown Avenue.",
                ("Stop, ask if he's okay, help him home", 2), ("Give him directions from the car", 1), ("Keep driving", -1)),
            C("On patrol", "A shop alarm is ringing at Corner Deli. The door is open.",
                ("Call it in and check it carefully with backup", 2), ("Run in alone", 0), ("Assume it's a false alarm", -1)),
        };

        public static readonly Choice[] Visitors =
        {
            C("Front desk", "A tourist asks where to find good pizza.",
                ("Point them to Slice Pizza on Main Street", 2), ("Say you're busy", -1), ("Shrug", 0)),
            C("Front desk", "Someone wants to report a scam phone call.",
                ("Take notes and give them tips to stay safe", 2), ("Say that happens to everyone", 0), ("Send them away", -1)),
            C("Front desk", "A kid found a wallet and wants to turn it in.",
                ("Thank them, log it, give them a junior badge", 2), ("Just take it", 0), ("Say finders keepers", -1)),
        };

        public static readonly Choice[] Cases =
        {
            C("The case board", "Garden gnomes keep vanishing from Maple Lane yards.",
                ("Check where the neighbors' cameras point", 2), ("Blame the raccoons", 0), ("Close the case", -1)),
            C("The case board", "Three bikes stolen, all on Tuesday mornings, all near the park.",
                ("Stake out the park next Tuesday", 2), ("Put up a sign", 0), ("Guess it's the mail carrier", -1)),
        };
    }
}
