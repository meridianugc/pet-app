using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// A business you can own in one of Europe's rail cities, with a job in it anybody can do. A new one is a line here and a
    /// door of the same key in its city's Spots(). It pays every morning, more the further you've built it up.
    public class EuroBiz
    {
        public string Key, Name, Land, What, About, Job, Go, Grow;
        public int Price, Daily, Pay; public Skill Learn = Skill.Charisma;
        public (float x, float z, string say)[] Round;      // the stops of the job, from the middle of the city, and what's said there
        public const int Top = 5;
        public int Morning(int level) => Mathf.RoundToInt(Daily * (0.6f + 0.4f * level));
        public int GrowPrice(int level) => Price * 2 / 5 * level;

        public static readonly List<EuroBiz> All = new List<EuroBiz>
        {
            new EuroBiz { Key = "biz-ghosts", Name = "Auld Reekie Ghost Tours", Land = "edinburgh", What = "Ghost tours", Price = 420000, Daily = 3400, Pay = 260, Job = "Lead a ghost tour", Go = "Stay close. Closer than that.", Grow = "Hire more ghosts",
                About = "A black door on the Royal Mile, a rack of lanterns and forty people a night who want to be frightened.",
                Round = new[] { (-103f, -180f, "\"On this very step, in 1637, a woman threw a stool at the bishop.\""), (-166f, -232f, "\"The little dog still sits here at night. Listen.\""), (40f, -228f, "\"They sold bodies to the college. Fresh ones. No questions.\""), (60f, -150f, "\"The street under this street was walled up. With people in it.\"") } },
            new EuroBiz { Key = "biz-distillery", Name = "Glen Morven Distillery", Land = "inverness", What = "Whisky distillery", Price = 3600000, Daily = 21000, Pay = 340, Learn = Skill.Cooking, Job = "Do the stillman's round", Go = "Check everything. Taste nothing. Well.", Grow = "Lay down more barrels",
                About = "Four copper stills, three warehouses and barrels older than the stillman. Every one you fill is worth more next year.",
                Round = new[] { (486f, -116f, "The malt's dry. The peat smoke stays in your coat."), (520f, -119f, "Still number three is running a bit hot. You turn it down a hair."), (498f, -162f, "Barrel 1184: another two years, the nose says."), (426f, -162f, "You roll six new barrels in and chalk the date on them.") } },
            new EuroBiz { Key = "biz-fiddler", Name = "The Fiddler's Elbow", Land = "dublin", What = "Pub in Temple Bar", Price = 1250000, Daily = 8600, Pay = 220, Job = "Collect glasses on a busy night", Go = "Mind your backs!", Grow = "Book a better band",
                About = "Red paint, low beams, a session every night and a line out the door by eight.",
                Round = new[] { (-110f, -87f, "\"Same again there when you're ready.\""), (-52f, -87f, "Eleven glasses in one hand. A new record."), (-96f, -100f, "\"D'you know any songs yourself?\" You do now."), (-84f, -87f, "The fiddler nods at you. That's as good as a wage.") } },
            new EuroBiz { Key = "biz-capsule", Name = "Hotel Cocoon", Land = "tokyo", What = "Capsule hotel", Price = 2900000, Daily = 17500, Pay = 260, Job = "Work the night desk", Go = "Slippers on. Voices down.", Grow = "Stack another floor of capsules",
                About = "Sixty beds the size of a car, each with its own light and its own little screen. Full every night the last train is missed.",
                Round = new[] { (-148f, 57f, "You hand out six pairs of slippers and six keys."), (-176f, 57f, "Capsule 41 is snoring. You slide its shutter down, very gently."), (-200f, 57f, "Fresh towels, folded in three. Always in three."), (-164f, 57f, "Five in the morning. Everybody bows, everybody's late.") } },
            new EuroBiz { Key = "biz-ramen", Name = "Ramen Yokai", Land = "tokyo", What = "Ramen bar in Kabukicho", Price = 860000, Daily = 6400, Pay = 230, Learn = Skill.Cooking, Job = "Run the noodle counter", Go = "Irasshaimase!", Grow = "Open longer, add more stools",
                About = "Nine stools, one pot that hasn't been off the fire since 1978, and a line round the corner at two in the morning.",
                Round = new[] { (-68f, 150f, "Noodles out at forty seconds. Not forty-one."), (-92f, 150f, "Two bowls for the taxi rank. They're waiting by the curb."), (-116f, 150f, "\"Extra garlic!\" You both regret it, happily."), (-76f, 150f, "The pot needs stirring. It always needs stirring.") } },
            new EuroBiz { Key = "biz-onsen", Name = "Ashinoyu Hot Spring Inn", Land = "hakone", What = "Hot spring inn on the lake road", Price = 3400000, Daily = 19000, Pay = 260, Job = "Look after the baths", Go = "Irasshaimase! Shoes off, please.", Grow = "Dig another pool",
                About = "Three pools in the rock, a curtain over the door and water that comes out of the mountain at sixty degrees, day and night, for free.",
                Round = new[] { (322f, -30f, "You bow twelve guests in and line up twelve pairs of shoes."), (347f, -20f, "Clean robes, folded left over right. Never the other way."), (308f, -30f, "The water's a touch too hot. You open the cold sluice one turn."), (332f, -36f, "You sweep the cherry petals off the path. More come down.") } },
            new EuroBiz { Key = "biz-coffeeshop", Name = "De Groene Tulp", Land = "amsterdam", What = "Coffeeshop on the old canal", Price = 1700000, Daily = 12500, Pay = 240, Job = "Work the counter for an evening", Go = "Passports, please. Everybody. Yes, you too, sir.", Grow = "Get a better menu",
                About = "All legal, all above the counter, never more than five grams each. Green neon, old sofas, a cat, and tourists from ten in the morning.",
                Round = new[] { (97.6f, 8f, "\"First time? Sit down first. Then half.\""), (97.6f, 34f, "The cat's asleep on the menu. You serve round it."), (97.6f, -8f, "\"Coffee? Yes. We also have coffee.\""), (97.6f, 22f, "Four people have been laughing at a lamp for an hour. Good night's work.") } },
            new EuroBiz { Key = "biz-chocolate", Name = "Pralines de la Reine", Land = "brussels", What = "Chocolate maker", Price = 1900000, Daily = 13000, Pay = 250, Learn = Skill.Cooking, Job = "Make the morning's pralines", Go = "Wash your hands. Then wash them again.", Grow = "Buy another tempering table",
                About = "Marble tables, copper pans and a recipe book in a locked drawer. The palace orders on Thursdays.",
                Round = new[] { (68f, 108f, "Thirty-one degrees. Not thirty-two. You wait."), (68f, 126f, "Ninety-six shells, filled and capped. Not one bubble."), (62f, 134f, "\"One of each, please.\" There are eighty-four kinds."), (68f, 116f, "The palace box: gold ribbon, no fingerprints.") } },
            new EuroBiz { Key = "biz-gueuze", Name = "Brasserie Le Cygne Noir", Land = "brussels", What = "Old gueuze brewery", Price = 2800000, Daily = 17500, Pay = 280, Learn = Skill.Cooking, Job = "Do the brewer's evening round", Go = "Open the roof. The air does the work.", Grow = "Lay down more barrels",
                About = "No yeast is ever added. They open the shutters at night and let Brussels do it. Two years in oak, then a cork that goes off like a gun.",
                Round = new[] { (-380f, -140f, "Shutters open. The night air rolls over the vat."), (-380f, -156f, "Barrel 212 is singing. That's good. That's the yeast."), (-380f, -172f, "You blend one year old with three years old, by nose."), (-380f, -148f, "Four hundred corks wired down. Your thumbs will remember.") } },
            new EuroBiz { Key = "biz-brewery", Name = "Brouwerij de Halve Zwaan", Land = "bruges", What = "Brewery with a beer pipeline", Price = 3200000, Daily = 19500, Pay = 290, Learn = Skill.Cooking, Job = "Walk the beer pipeline", Go = "Three kilometers of beer under the street. Don't tell the plumber.", Grow = "Run the pipeline further",
                About = "The trucks kept getting stuck in the little streets, so the brewery laid a pipe under the town instead. Four thousand liters an hour run beneath everybody's feet.",
                Round = new[] { (-148f, -318f, "Pressure's good. You can hear it gurgle under the cobbles."), (-148f, -226f, "A tourist has his ear on the drain cover. You nod at him."), (-68f, -200f, "Valve four, a quarter turn. The whole street smells of malt."), (-148f, -340f, "Back at the kettles. Somebody has to test it.") } },
            new EuroBiz { Key = "biz-diamond", Name = "De Facet", Land = "antwerp", What = "Diamond trading house", Price = 9500000, Daily = 52000, Pay = 420, Job = "Carry a parcel through the diamond streets", Go = "Folded paper, inside pocket. Walk like it's a sandwich.", Grow = "Take a bigger seat at the exchange",
                About = "Eight out of ten of the world's rough diamonds cross these four streets, mostly in somebody's inside pocket. Deals close on a handshake and the word mazal.",
                Round = new[] { (104f, -12f, "The guard looks at your pocket, not at your face."), (148f, 20f, "Twelve stones on white paper, north light. You both say nothing."), (108f, 40f, "\"Mazal.\" A handshake. That was two million dollars."), (112f, -12f, "Weighed again to the hundredth. All there.") } },
            new EuroBiz { Key = "biz-techno", Name = "Kraftwerk", Land = "berlin", What = "Techno club in a power station", Price = 8200000, Daily = 47000, Pay = 380, Learn = Skill.Charisma, Job = "Run the door for an hour", Go = "No list. No photos. Nobody in white sneakers. Kidding. Maybe.", Grow = "Hang another wall of speakers",
                About = "It made electricity for half the city until 1987. Now it makes something else, from Friday night to Monday morning, without stopping once.",
                Round = new[] { (712f, -238f, "You look at the line. The line looks at its shoes."), (704f, -262f, "The bar's fine. Somebody's asleep behind the generator. Leave them."), (720f, -276f, "You feel it in your ribs before you hear it. Good."), (716f, -246f, "The sun's coming up outside. Nobody in here knows.") } },
            new EuroBiz { Key = "biz-curry", Name = "Erikas Wurstküche", Land = "berlin", What = "Currywurst kitchen", Price = 950000, Daily = 7600, Pay = 200, Learn = Skill.Cooking, Job = "Work the lunch rush", Go = "Cut, sauce, powder, next.", Grow = "Open another window",
                About = "Three generations, one secret sauce, and a queue of builders, bankers and one very famous actor who always wants extra powder.",
                Round = new[] { (44f, 280f, "Forty sausages down, forty turned."), (44f, 262f, "\"Without skin or with?\" Never ask why. Just remember."), (52f, 250f, "The sauce is Grandma's. You stir. You don't taste. You taste."), (44f, 292f, "Last one's on the house. It's the actor.") } },
            new EuroBiz { Key = "biz-kiez", Name = "Sternenkeller", Land = "hamburg", What = "Music cellar on the Reeperbahn", Price = 6400000, Daily = 36000, Pay = 340, Learn = Skill.Charisma, Job = "Run the cellar for a night", Go = "Band's late, barrel's empty, the line's round the corner. Normal night.", Grow = "Book a bigger name",
                About = "Four boys from Liverpool slept behind the screen of a cinema near here and played eight hours a night. The stage is the same height. So are the wages.",
                Round = new[] { (-384f, -114f, "\"Is it always this long?\" \"No. Later it's longer.\""), (-362f, -131f, "You roll a new barrel in. The bar cheers."), (-378f, -137f, "\"One, two. One, two.\" The singer nods. It's loud enough."), (-374f, -122f, "Four in the morning. They want one more. You give them three.") } },
            new EuroBiz { Key = "biz-fisch", Name = "Bruns & Söhne", Land = "hamburg", What = "Fish trade since 1871", Price = 2300000, Daily = 15500, Pay = 240, Job = "Sell a crate at the fish market", Go = "Loud. Louder. They come for the shouting, not the eel.", Grow = "Buy another cutter",
                About = "Up at two, at the hall by four, sold out by nine. The founder's voice was said to carry to the other side of the river.",
                Round = new[] { (-535f, -426f, "Ice, scales, elbows. Your spot's by the door."), (-515f, -419f, "\"Five mackerel, and an eel, and ANOTHER eel, ten euros!\""), (-540f, -414f, "Sold to a man still in his dinner jacket. Long night."), (-489f, -432f, "Empty crate. You've no voice left. Good day.") } },
            new EuroBiz { Key = "biz-tent", Name = "Himmel der Bayern", Land = "munich", What = "The big tent at the beer festival", Price = 14500000, Daily = 82000, Pay = 420, Learn = Skill.Charisma, Job = "Run a shift in the tent", Go = "Eight thousand seats. Eight thousand and one people.", Grow = "Add a balcony",
                About = "A family gets a pitch on this meadow about once in a lifetime. Ten mugs in each hand is the house record. The sky on the ceiling is painted fresh every summer.",
                Round = new[] { (-712f, -406f, "You tap the first barrel. Two strokes. The tent roars."), (-706, -406, "Table forty wants chicken. Table forty always wants chicken."), (-745f, -406f, "\"Boss, we're out of radishes.\" You send a boy with a bicycle."), (-690f, -406f, "Last song. They all stand on the benches. You let them.") } },
            new EuroBiz { Key = "biz-braeu", Name = "Löwenherz Bräu", Land = "munich", What = "Brewery with its own spring", Price = 8800000, Daily = 48000, Pay = 330, Job = "Brew a batch", Go = "Water, malt, hops, yeast. Nothing else since 1516. Don't get ideas.", Grow = "Put in another copper kettle",
                About = "The spring under the yard is older than the city. Six weeks in the cellar, not a day less, and the brewmaster tastes every one himself. He doesn't have to. He insists.",
                Round = new[] { (40f, -552f, "Malt's in. The whole street smells of bread."), (0f, -566f, "You check the kettles. Sixty-four degrees, on the dot."), (98f, -550f, "Forty barrels for the festival, and one for the driver."), (62f, -545f, "The brewmaster holds a glass to the light. He nods. That's a speech.") } },
            new EuroBiz { Key = "biz-watch", Name = "Uhrenmanufaktur Frey", Land = "zurich", What = "Watchmakers on the Bahnhofstrasse", Price = 19500000, Daily = 108000, Pay = 460, Learn = Skill.Mechanic, Job = "Finish a movement by hand", Go = "Four hundred and twelve parts. Don't sneeze.", Grow = "Take on another watchmaker",
                About = "Eleven people, a north window, and a waiting list of nine years. They have never advertised. They have never needed to. If you have to ask what it costs, they'll tell you, very politely.",
                Round = new[] { (-184f, -64f, "You wind the clock in the window. All of Zurich sets itself by it."), (-184f, -92f, "A gentleman wants his grandfather's repaired. You don't ask about the bullet mark."), (-176f, -112f, "One screw, thinner than a hair. In. You breathe again."), (-184f, -40f, "Ticking. Listen to that. Nothing in the world is more honest.") } },
            new EuroBiz { Key = "biz-torte", Name = "Hofzuckerbäcker Demmel", Land = "vienna", What = "Confectioners to the court", Price = 9400000, Daily = 53000, Pay = 300, Learn = Skill.Cooking, Job = "Glaze the cakes", Go = "One pour. No second chances. Chocolate can smell fear.", Grow = "Open another counter",
                About = "They baked for four emperors and one very fussy empress. The window is changed every Monday, and people come just to argue about it.",
                Round = new[] { (104f, -222f, "Forty cakes in wooden boxes. One goes to Tokyo."), (74f, -222f, "A gentleman says the other shop's is better. You smile. You charge him double."), (130f, -222f, "Sugar violets, set one by one. The empress ate them by the pound."), (54f, -218f, "The window's done. There's already a crowd.") } },
            new EuroBiz { Key = "biz-fiaker", Name = "Fiakerei Bratfisch", Land = "vienna", What = "Carriages and forty horses", Price = 3900000, Daily = 24000, Pay = 210, Learn = Skill.Charisma, Job = "Take a fare round the old town", Go = "Bowler hat, blanket, and never tell the same story twice.", Grow = "Buy another pair of grays",
                About = "Every driver has a number, a bowler hat and a story about a prince. Most of the stories are the same story. The horses get Sundays off.",
                Round = new[] { (-70f, -40f, "A couple from Osaka. He's got a ring in his pocket, he's not subtle."), (-140f, -57f, "You tell the one about the prince. They love the one about the prince."), (-80f, -110f, "She said yes! The horses don't care."), (-70f, -60f, "Carrots all round, and one for the driver.") } },
            new EuroBiz { Key = "biz-kugel", Name = "Konditorei Fürstenau", Land = "salzburg", What = "The original chocolate balls, by hand", Price = 6100000, Daily = 36000, Pay = 270, Learn = Skill.Cooking, Job = "Roll a tray by hand", Go = "Pistachio marzipan, nougat, a stick, a dip. Perfectly round or it's not ours.", Grow = "Open another counter",
                About = "Everybody in town sells them, in gold, in red, with a composer on the wrapper. Only this shop has the silver ones, and it still sues somebody every ten years or so.",
                Round = new[] { (-30f, -72f, "Two hundred to the festival, on ice. Tenors get hungry."), (-60f, -74f, "A man with a cart full of the gold ones. You look at him. He looks away."), (-100f, -73f, "The bishop's housekeeper takes six. He thinks she buys two."), (-10f, -74f, "Tray's empty. Wash your hands, start again.") } },
            new EuroBiz { Key = "biz-bier", Name = "Rupertibräu", Land = "salzburg", What = "Monks' brewery and beer garden", Price = 8800000, Daily = 51000, Pay = 280, Learn = Skill.Business, Job = "Tap the evening barrel", Go = "One hit. Two and they laugh at you until Easter.", Grow = "Plant another chestnut, set another table",
                About = "Four hundred years of the same beer out of the same wooden barrels. You take a stone mug, you rinse it yourself, and nobody's ever been in a hurry here.",
                Round = new[] { (-384f, 36f, "Mugs rinsed. A thousand of them. A thousand and one."), (-368f, 60f, "Table by table: is it cold enough? It's always cold enough."), (-326f, 60f, "A brass band wants in for free. You let the tuba in."), (-388f, 64f, "The barrel's empty. So is the sky: not a cloud.") } },
            new EuroBiz { Key = "biz-platja", Name = "Platja Club", Land = "barcelona", What = "Beach club on Barceloneta", Price = 8600000, Daily = 64000, Pay = 290, Learn = Skill.Charisma, Job = "Run the afternoon", Go = "Beds, ice, music, in that order. Then ice again.", Grow = "Put out another row of beds",
                About = "From eleven it is families, from five it is people who used to be famous, and at eleven at night the mayor turns up and dances badly.",
                Round = new[] { (486f, -142f, "Bed four wants the umbrella to follow the sun. So does the sun."), (497f, -140f, "Sand in the ice bucket. New bucket."), (498f, -160f, "He says he knows the owner. You're the owner."), (486f, -158f, "The DJ is asleep. Wake him nicely.") } },
            new EuroBiz { Key = "biz-parada", Name = "Parada 22", Land = "barcelona", What = "Three stalls in the Boqueria", Price = 2400000, Daily = 17500, Pay = 240, Learn = Skill.Business, Job = "Work the stall", Go = "Smile, slice, weigh, smile. The ham does the rest.", Grow = "Take over the stall next door",
                About = "A corner stall since 1888. The grandmother still comes on Fridays to tell you the melons are in the wrong place.",
                Round = new[] { (-6f, -225f, "A tour group, forty cameras, no money. Give them one olive each."), (-30f, -225f, "The fish man owes you ice."), (-41.8f, -214f, "The chef from the big hotel. Hide the good mushrooms, then sell him the good mushrooms."), (-20f, -223.6f, "Grandmother's here. The melons move.") } },
            new EuroBiz { Key = "biz-tapes", Name = "El Racó del Born", Land = "barcelona", What = "Tapas bar with a cellar", Price = 3700000, Daily = 27000, Pay = 250, Learn = Skill.Cooking, Job = "Run the bar", Go = "Twelve plates, eleven tables, ten of them in a hurry.", Grow = "Knock through to the cellar",
                About = "Barrels for tables, bones on the ceiling, and a cellar that goes further under the church than the priest thinks.",
                Round = new[] { (212f, -270f, "Four for the corner. There's no corner. Make one."), (230f, -270f, "Shrimp up! Mind the oil."), (246f, -270f, "He wants ketchup. Be strong."), (222f, -271.4f, "Last round. Nobody moves.") } },
            new EuroBiz { Key = "biz-kapital", Name = "Siete Pisos", Land = "madrid", What = "Nightclub on seven floors", Price = 16500000, Daily = 109000, Pay = 330, Learn = Skill.Charisma, Job = "Work the door", Go = "If they say they're with the band, ask which one.", Grow = "Open another floor",
                About = "Seven floors, seven kinds of music, one coat check, and a queue that starts on Thursday. Nobody's seen the fifth floor sober.",
                Round = new[] { (234f, -181f, "Eleven people, one birthday, two IDs."), (246f, -181f, "Floor three's out of ice. Floor four has it, and floor four knows."), (252f, -181f, "She says she left her shoes on six."), (228f, -181f, "Sunrise in an hour. Turn it up, not down.") } },
            new EuroBiz { Key = "biz-gines", Name = "Churros desde 1894", Land = "madrid", What = "Chocolate house that never closes", Price = 3900000, Daily = 28500, Pay = 250, Learn = Skill.Cooking, Job = "Work the fryer", Go = "Pipe, fry, snip, sugar. The chocolate's thick enough to stand in.", Grow = "Put tables in the alley",
                About = "Green walls, marble tables, and the same two shifts since 1894: the people going to work, and the people coming home from the night before.",
                Round = new[] { (144f, -266f, "A wedding, the whole wedding, at five in the morning."), (156f, -266f, "Table nine wants it thinner. There's no thinner."), (160f, -266f, "Oil's up to heat. Go."), (140f, -266f, "The night shift police. On the house.") } },
            new EuroBiz { Key = "biz-ventas", Name = "Las Ventas Live", Land = "madrid", What = "Concerts in the old bullring", Price = 21000000, Daily = 134000, Pay = 340, Learn = Skill.Business, Job = "Run the sound check", Go = "One, two. One, two. It's a bullring, it says it back to you.", Grow = "Sign a bigger band",
                About = "Twenty-three thousand seats and not one bad one. You sell guitars here now. The bulls send their regards.",
                Round = new[] { (648f, 160f, "The singer wants the sand raked. For luck."), (672f, 160f, "That speaker's older than you are."), (672f, 178f, "Mic four's dead. Mic four's always dead."), (650f, 178f, "Doors in ten minutes!") } },
            new EuroBiz { Key = "biz-tablao", Name = "Tablao El Compás", Land = "seville", What = "Flamenco house in Triana", Price = 6200000, Daily = 43000, Pay = 270, Learn = Skill.Charisma, Job = "Seat the house", Go = "Regulars by the wall. Tourists in the front, where she can frighten them.", Grow = "Book a second dancer",
                About = "Sixty chairs, one stage, and boards so hollow they answer back. The good nights aren't on the poster.",
                Round = new[] { (-339f, -49f, "Two for the nine o'clock. They're early. Nobody's early."), (-346f, -57f, "He wants to film it. Tell him she'll take the phone."), (-345f, -49f, "Guitar's out of ice. Don't ask."), (-342f, -44f, "Lights down. Not that much.") } },
            new EuroBiz { Key = "biz-caseta", Name = "Caseta 47", Land = "seville", What = "Your own canvas house at the fair", Price = 2400000, Daily = 18500, Pay = 240, Learn = Skill.Cooking, Job = "Pour the rebujito", Go = "Half sherry, half lemon soda, all the ice there is.", Grow = "Hang more lanterns",
                About = "There's a thirty-year waiting list for one of these. The man ahead of you got married and moved to Norway.",
                Round = new[] { (-452f, -186f, "Cousins. They're all cousins. Let them in."), (-466f, -186f, "Two jugs and a plate of ham for the horse. For the man on the horse."), (-466f, -174f, "She's lost a shoe, and she's not stopping."), (-452f, -174f, "One more song. That's what they said at two.") } },
            new EuroBiz { Key = "biz-naranja", Name = "La Naranja Amarga", Land = "seville", What = "Bitter orange marmalade works", Price = 3600000, Daily = 26500, Pay = 250, Learn = Skill.Business, Job = "Run the kettles", Go = "Stir it, don't stare at it. It knows when you're staring.", Grow = "Buy another kettle",
                About = "The city has forty thousand orange trees and not one orange you'd want to eat. You boil them with sugar and sell them to the English.",
                Round = new[] { (-158f, -264.4f, "Three crates, off the trees outside city hall. Legal, mostly."), (-142f, -264.4f, "Lids are here. Wrong lids."), (-134f, -264.4f, "London wants it with whisky in."), (-166f, -264.4f, "It's setting! Jars! Jars!") } },
            new EuroBiz { Key = "biz-somni", Name = "Somni", Land = "ibiza", What = "The biggest dark room on the island", Price = 38000000, Daily = 240000, Pay = 420, Learn = Skill.Charisma, Job = "Run the floor", Go = "Five thousand people, one door, one you.", Grow = "Hang another truss",
                About = "In the day it's a warehouse with a sticky floor. Then somebody finds the right switch.",
                Round = new[] { (-64f, -380f, "He says he's on the list. He says he IS the list."), (-76f, -396f, "Out of ice. Out of ICE."), (-38f, -404f, "Two people asleep behind the speaker. Behind the SPEAKER."), (-57f, -416f, "Booth wants water, and a different crowd. Give him the water.") } },
            new EuroBiz { Key = "biz-llimona", Name = "Llimona", Land = "ibiza", What = "Farmhouse club with two lemons on the roof", Price = 26000000, Daily = 168000, Pay = 380, Learn = Skill.Business, Job = "Host the tables", Go = "Smile at the ones who are paying. Smile more at the ones who aren't. They're famous.", Grow = "Plant another lemon tree",
                About = "Opened in 1973 with one dance floor and a donkey. The donkey had a guest list too.",
                Round = new[] { (-20f, 748f, "Table four wants the table five."), (0f, 748f, "She'd like it louder over here and quieter over there."), (-18f, 762f, "Whose snake is this?"), (0f, 764f, "Last song. He's said that four times.") } },
            new EuroBiz { Key = "biz-sol", Name = "Cafè del Sol", Land = "ibiza", What = "Bar where they clap the sunset", Price = 9200000, Daily = 61000, Pay = 280, Learn = Skill.Charisma, Job = "Work the terrace", Go = "Everybody faces west. Walk in front of nobody at ten to nine.", Grow = "Add a row of cushions",
                About = "The product goes down every evening whether you've paid the staff or not. It's the best business on the island.",
                Round = new[] { (-342f, 90f, "Two sangrias and what time does it start? The sun. The sun starts."), (-342f, 110f, "They want to move the horizon for a photo."), (-356f, 96f, "He's proposing at the green flash. Don't drop anything."), (-356f, 104f, "And... clap.") } },
            new EuroBiz { Key = "biz-pasteis", Name = "Pastéis de Belém", Land = "lisbon", What = "Custard tart ovens behind the blue awnings", Price = 14500000, Daily = 98000, Pay = 290, Learn = Skill.Cooking, Job = "Run the ovens", Go = "Four hundred degrees, eighteen minutes, and not one word about the recipe.", Grow = "Fire up another oven",
                About = "Twenty thousand tarts on a slow day. Three people know what's in them, and the contract says you get to be the fourth.",
                Round = new[] { (-873f, -312.6f, "Six. No, twelve. No, what are you having?"), (-866f, -312.6f, "Tray's up! Mind your fingers! Mind everybody's fingers!"), (-859f, -313.4f, "She's allergic to egg. In here. She came in here."), (-865f, -318.4f, "The queue's gone round the monastery.") } },
            new EuroBiz { Key = "biz-fado", Name = "A Severa", Land = "lisbon", What = "Fado house in Alfama", Price = 4800000, Daily = 34000, Pay = 260, Learn = Skill.Charisma, Job = "Keep the room", Go = "When she starts, everything stops. Plates, forks, you.", Grow = "Hire a second guitar",
                About = "Twelve strings, one shawl, no microphone. Anybody who talks during a song gets looked at, and people have moved away over that look.",
                Round = new[] { (463f, -365f, "Table two's crying. That's good. Bring bread."), (478f, -361f, "He asked if she does anything cheerful."), (472f, -366f, "Candles. Quietly."), (481f, -365.6f, "Silence, please. The fado's going to be sung.") } },
            new EuroBiz { Key = "biz-conserva", Name = "Conservas A Vareira", Land = "lisbon", What = "Sardine cannery with the prettiest tins in Europe", Price = 3900000, Daily = 28500, Pay = 250, Learn = Skill.Business, Job = "Pack the tins", Go = "Heads that way, tails this way, one bay leaf, lid. Again.", Grow = "Print a new tin",
                About = "The fish cost nothing and the tins cost more than the fish. People don't open them. They put them on shelves and feel something.",
                Round = new[] { (-90f, -267.8f, "Forty crates, off the boat an hour ago."), (-72f, -267.8f, "The label says 1932. We opened in 1931. Do we tell anyone?"), (-64f, -267.8f, "A museum wants six thousand. A museum."), (-96f, -267.8f, "Cat's in the loading bay. The cat's always in the loading bay.") } },
            new EuroBiz { Key = "biz-gold", Name = "King of Gold", Land = "dubai", What = "Three windows in the Gold Souk", Price = 18500000, Daily = 118000, Pay = 340, Learn = Skill.Business, Job = "Work the counter", Go = "They'll ask for your best price. That was your best price.", Grow = "Rent another window",
                About = "Forty kilos of gold in the window and a wooden door from 1950. Nobody has ever tried it. Everybody knows everybody's grandmother here.",
                Round = new[] { (430f, 374f, "She wants it heavier. Show her the heavy one."), (444f, 375f, "Weigh it twice, in front of him. Smile the second time."), (438f, 372f, "A groom, sweating. Pour the tea before you say the number."), (424f, 373f, "He walked out. Count to ten. Here he comes.") } },
            new EuroBiz { Key = "biz-supercars", Name = "Desert Supercars", Land = "dubai", What = "Rental hall with eight very fast cars", Price = 27500000, Daily = 164000, Pay = 380, Learn = Skill.Charisma, Job = "Hand out keys", Go = "Check the license, check the tires, check whether they can drive.", Grow = "Buy two more cars",
                About = "By the hour, by the day, or for one photo with the door up. The orange one has been to Oman and back, and nobody will say how fast.",
                Round = new[] { (216f, -190f, "Walk him round it. He's already bought it in his head."), (222f, -178f, "Sand in the vents. Lots of sand in the vents."), (240f, -192f, "She drives better than you. Give her the yellow one."), (236f, -178f, "Deposit first. Then the engine noise.") } },
            new EuroBiz { Key = "biz-beachclub", Name = "Surf House", Land = "dubai", What = "Beach club on Kite Beach", Price = 9800000, Daily = 72000, Pay = 290, Learn = Skill.Fitness, Job = "Run the beach", Go = "Umbrellas up by eight, music by ten, sharks by never.", Grow = "Put out another row of beds",
                About = "Boards out front, smoothies inside, and a sunset that does the advertising for free. In August you open at five in the morning, or not at all.",
                Round = new[] { (-342f, 214f, "Front row's gone by nine. Tell them the second row has more character."), (-348f, 232f, "Board wax, sunscreen, sympathy. Hand out all three."), (-326f, 226f, "The blender's crying. Give it ice."), (-336f, 206f, "Lost child, found child, very proud child.") } },
            new EuroBiz { Key = "biz-exchange", Name = "The Trading Floor", Land = "newyork", What = "Your own seat on Wall Street", Price = 34000000, Daily = 210000, Pay = 420, Learn = Skill.Business, Job = "Work the bell", Go = "Buy before the crowd, sell before the crowd. You're never the crowd.", Grow = "Buy another seat",
                About = "Six columns, one flag, and a room where people shout numbers at each other until someone owns a railroad. A seat used to cost less than a cow.",
                Round = new[] { (-66f, -352f, "Up a quarter. Say it like you knew."), (-46f, -352f, "He's sweating. Sell him something."), (-46f, -338f, "Phone in each ear. Agree with both."), (-66f, -338f, "Ring the bell. Everyone claps, even the ones who lost.") } },
            new EuroBiz { Key = "biz-broadway", Name = "The Majestic Theatre", Land = "newyork", What = "Broadway house, 1,600 seats", Price = 22500000, Daily = 128000, Pay = 330, Learn = Skill.Charisma, Job = "Run the house", Go = "Curtain at eight. The lead is crying. Fix it by seven fifty-nine.", Grow = "Add a second company",
                About = "The same show has run here since before you were born. The chandelier falls eight times a week and has never once been late.",
                Round = new[] { (-120f, 236f, "Tickets, tickets. That one's fake. So is that smile."), (-120f, 252f, "Late seating at the first song. Not one bar sooner."), (-112f, 262f, "Autographs at the stage door. Give them your pen, keep theirs."), (-112f, 240f, "Count the house. If it isn't full, paper it.") } },
            new EuroBiz { Key = "biz-pizza", Name = "Sal & Daughters", Land = "newyork", What = "Coal-oven pizzeria under the bridge", Price = 6100000, Daily = 47000, Pay = 280, Learn = Skill.Cooking, Job = "Work the oven", Go = "Nine hundred degrees, ninety seconds. Turn it once.", Grow = "Light a second oven",
                About = "The oven was lit in 1933 and has not gone out since. Sal has. His daughters run it now, and the line got longer.",
                Round = new[] { (440f, -250f, "Stretch it. If you can read the paper through it, stop."), (450f, -250f, "Sauce from the middle out. Leave the edge alone."), (450f, -240f, "The line's round the block. Bring the front ten a taste."), (440f, -240f, "No slices. Read the sign. Nobody reads the sign.") } },
            new EuroBiz { Key = "biz-okraglak", Name = "Okrąglak", Land = "krakow", What = "Twelve hatches of toasted baguette", Price = 5900000, Daily = 38000, Pay = 260, Learn = Skill.Cooking, Job = "Work a hatch", Go = "Mushrooms, cheese, four minutes. The line is your clock.", Grow = "Open another hatch",
                About = "A round brick hall that used to sell chickens. Now it feeds everyone in Kazimierz who should have gone home two hours ago.",
                Round = new[] { (118f, -393f, "Half a meter of bread, cut long. Butter to the edges, they check."), (130f, -388f, "Mushrooms first. Cheese holds them down."), (131f, -374f, "Ketchup in a zigzag. A straight line is an insult."), (106f, -374f, "Somebody's crying at hatch nine. Give them extra cheese.") } },
            new EuroBiz { Key = "biz-forum", Name = "Forum Przestrzenie", Land = "krakow", What = "Bar in a sleeping hotel", Price = 11800000, Daily = 71000, Pay = 290, Learn = Skill.Charisma, Job = "Run the lawn", Go = "Four hundred deck chairs, one castle. Point them all at it.", Grow = "Wake up another floor",
                About = "Two hundred and seventy-eight rooms and not one guest since 2002. Downstairs, though, there's a bar thirty meters long and the best view of the castle anywhere.",
                Round = new[] { (-326f, -544f, "Lemonade, gallons of it. Nobody admits to the vodka."), (-307f, -563f, "Straighten the deck chairs. Castle, not car park."), (-336.6f, -520f, "The F in the sign flickers. Leave it. People photograph it."), (-341f, -551f, "Last orders. Nobody's ever obeyed one.") } },
            new EuroBiz { Key = "biz-koneser", Name = "Wytwórnia Koneser", Land = "warsaw", What = "Vodka distillery in Praga", Price = 12600000, Daily = 78000, Pay = 300, Learn = Skill.Business, Job = "Run the night shift", Go = "Rye, water, patience. Mostly patience.", Grow = "Add a copper still",
                About = "Red brick, a gate like a castle, and copper as tall as a house. It made vodka for the tsar, for the partisans and for export, not always in that order.",
                Round = new[] { (410f, -150f, "Seventy-eight degrees in the still. Not seventy-nine."), (420f, -134f, "Smell it. If your eyes water, it isn't ready. If they don't, you are."), (432f, -150f, "Labels on straight. The eagle hates leaning."), (420f, -166f, "One bottle in a thousand gets a gold cap. Don't tell anyone which.") } },
            new EuroBiz { Key = "biz-neon", Name = "Pracownia Neon", Land = "warsaw", What = "Neon sign workshop", Price = 8400000, Daily = 49000, Pay = 290, Learn = Skill.Creativity, Job = "Bend the glass", Go = "Six hundred degrees and a steady breath. Don't inhale.", Grow = "Light another street",
                About = "Once this city glowed more than any other behind the Curtain. Then the lights went out one by one. Here's where they come to be fixed.",
                Round = new[] { (400f, -280f, "Warm the tube till it sags like a noodle. Now bend."), (412f, -292f, "Red is neon. Blue is argon. Everything else is paint and lies."), (430f, -292f, "Hook it up. If the street goes dark, that was you."), (440f, -276f, "It hums in B flat. That's how you know it's happy.") } },
            new EuroBiz { Key = "biz-furdo", Name = "Rózsa Fürdő", Land = "budapest", What = "Turkish bath house", Price = 9800000, Daily = 56000, Pay = 280, Learn = Skill.Charisma, Job = "Look after the pools", Go = "Eight sides, one dome, four hundred and fifty years. Don't run.", Grow = "Open another spring",
                About = "A pasha built it over a hot spring in 1572 and it hasn't cooled down since. Light falls through colored glass stars in the dome, and more deals are made in the water than in the bank.",
                Round = new[] { (-441f, -142f, "Thirty-six degrees. The thermometer is older than you."), (-434f, -135f, "Two men are playing chess up to their necks. Neither has moved since ten."), (-427f, -142f, "Towels. There are never enough towels."), (-434f, -152f, "Someone lost a ring in the cold plunge. In you go.") } },
            new EuroBiz { Key = "biz-kocka", Name = "Kocka Játékgyár", Land = "budapest", What = "Puzzle cube factory", Price = 11800000, Daily = 71000, Pay = 300, Learn = Skill.Mechanic, Job = "Test the cubes", Go = "Every tenth one gets solved. By you. Go.", Grow = "Add a cube line",
                About = "A teacher here wanted to show his students how things turn in space. A month later he managed to solve it himself. Then the whole planet stopped sleeping.",
                Round = new[] { (372f, 132f, "Stickers straight, corners snug. This one squeaks."), (384f, 140f, "Solve it. Forty seconds. The foreman does nine."), (396f, 132f, "Grease. One drop, not two."), (384f, 124f, "Boxes of ninety-six. Scrambled first, please.") } },
            new EuroBiz { Key = "biz-film", Name = "Ateliéry Skalka", Land = "prague", What = "Film studio with a backlot", Price = 14500000, Daily = 82000, Pay = 320, Learn = Skill.Creativity, Job = "Run a shooting day", Go = "Quiet on set! That means the pigeons too.", Grow = "Build another stage",
                About = "Half the spy films you ever saw were shot here, playing Paris, Moscow, or Prague pretending to be itself. The dragon in the yard has an agent.",
                Round = new[] { (400f, -560f, "Western street, take nine. The sheriff's still got his phone in his hand."), (440f, -500f, "Green room. Today it's the North Pole."), (500f, -560f, "The dragon's jaw is stuck. Oil. More oil."), (420f, -470f, "That's a wrap! Everyone claps, mostly for the catering.") } },
            new EuroBiz { Key = "biz-sklo", Name = "Sklárna Rubín", Land = "prague", What = "Bohemian glassworks", Price = 7200000, Daily = 43000, Pay = 280, Learn = Skill.Creativity, Job = "Blow a chandelier arm", Go = "Twelve hundred degrees on that end. Blow on this one.", Grow = "Light another furnace",
                About = "Every palace that wanted to look like money ordered its chandeliers in Bohemia. They still blow them the same way: lungs, a wet newspaper and no second chances.",
                Round = new[] { (300f, -30f, "Orange, then red, then you've got eleven seconds."), (330f, -36f, "Forty arms for a hotel in Dubai. One's got a bubble. Forty-one."), (300f, -56f, "The cutter makes a star with one flick. He's done it for fifty years."), (270f, -36f, "Packed in straw. Nobody breathe.") } },
            new EuroBiz { Key = "biz-choco", Name = "Chocolade Camenzind", Land = "zurich", What = "Chocolate makers since 1845", Price = 5200000, Daily = 31000, Pay = 260, Learn = Skill.Cooking, Job = "Temper a batch", Go = "Thirty-one point five degrees. Not thirty-two.", Grow = "Open another counter",
                About = "The founder left the mixer running over a weekend by mistake and came back to the smoothest chocolate anyone had ever tasted. The family has been making the same mistake on purpose ever since.",
                Round = new[] { (-312f, -256f, "Milk from up the valley, still warm from the road."), (-312f, -236f, "You taste one. Quality control. You taste another."), (-320f, -280f, "A bride orders two thousand truffles. By Saturday."), (-312f, -300f, "Boxes tied, ribbons curled. The window smells of heaven.") } },
            new EuroBiz { Key = "biz-etaxi", Name = "Taugwalder E-Mobile", Land = "zermatt", What = "Builds every taxi in the village", Price = 2600000, Daily = 17500, Pay = 260, Learn = Skill.Mechanic, Job = "Build an electric box", Go = "No engine, no curves, no hurry. Bolt it square.", Grow = "Hire another welder",
                About = "Engines have been banned here since before there were any. So two brothers started bolting batteries under aluminum boxes in a cowshed. They still make about ten a year, and there's still a cow.",
                Round = new[] { (-277f, -243f, "Four sheets of aluminum, one door that sticks. They all stick."), (-250f, -248f, "You charge the batteries. The cow watches."), (-234f, -250f, "Test drive. Eighteen kilometers an hour. Hold on to your hat."), (-268f, -243f, "Delivered. The hotel wants two more by Christmas.") } },
            new EuroBiz { Key = "biz-kulm", Name = "Kulmhotel Gornergrat", Land = "zermatt", What = "The highest hotel in the Alps", Price = 17500000, Daily = 98000, Pay = 420, Learn = Skill.Charisma, Job = "Host an evening at the top", Go = "The last train's gone. Now it's only them, and the stars.", Grow = "Open another room with the view",
                About = "Two silver domes on the corners, real telescopes in them, and twenty-two rooms named after the peaks they look at. At five in the afternoon the day visitors ride down and it gets so quiet you can hear the glacier.",
                Round = new[] { (602f, -920f, "You carry skis, and then you carry whoever fell over them."), (560f, -920f, "\"Which one's the Matterhorn?\" You point. You don't sigh."), (532f, -930f, "Blankets on the terrace, tea with something in it."), (580f, -920f, "You open the dome. Saturn. Nobody says a word.") } },
            new EuroBiz { Key = "biz-ring", Name = "Wettersteinring", Land = "garmisch", What = "Race track in the forest", Price = 21000000, Daily = 118000, Pay = 480, Learn = Skill.Driving, Job = "Open the track for the day", Go = "Five point seven kilometers. Somebody has to look at every one.", Grow = "Add seats to the stand",
                About = "Miners dug it out of the woods by hand a hundred years ago, so they'd have work. Seventeen bends, no two alike. On quiet days anybody with a car and a ticket can find out what they're made of.",
                Round = new[] { (238f, 58f, "Tickets, helmets, waivers. \"Is it dangerous?\" \"Yes.\""), (200f, 24f, "You walk the pit lane. Somebody left a wheel out. You have a word."), (326f, 24f, "Tire marks where there shouldn't be any. You smile a little."), (238f, 58f, "The lights go green. You hear them all the way into the woods.") } },
            new EuroBiz { Key = "biz-alm", Name = "Gschwandtner Almkäse", Land = "garmisch", What = "Cheese dairy up on the alp", Price = 1900000, Daily = 12500, Pay = 230, Job = "Turn the cheeses", Go = "Four hundred wheels. Each one wants to be turned and told it's pretty.", Grow = "Buy ten more cows",
                About = "Forty cows, one copper kettle, and a cellar cut in the rock. In fall they walk the herd down to the valley with flowers on their horns, and the whole village comes out to clap.",
                Round = new[] { (466f, -866f, "The milk's in, still warm. The kettle's on."), (440f, -872f, "Berta won't come in. You bring salt. Berta comes in."), (480f, -870f, "You wash the rinds. Your hands will smell till Sunday."), (466f, -864f, "You cut the oldest wheel. Quiet in the room. Then everybody nods.") } },
        };
        public static EuroBiz Of(string key) => All.Find(b => b.Key == key);
    }

    public partial class Life
    {
        EuroBiz roundOf; int roundStop, roundDay; float roundWait;
        bool RoundOn => roundOf != null;

        /// The doors of the businesses in a city.
        void WireEuroBiz(Abroad.Land land, EuroCity city)
        {
            foreach (var biz in EuroBiz.All)
            {
                if (biz.Land != land.Id || !city.Doors.TryGetValue(biz.Key, out var d) || !d.Ok) continue; var b = biz; var t = SpotThing(land.Root, "door" + b.Key, b.Name, d, new Vector3(2.2f, 2.6f, 1.2f));
                t.Add(new Act { Name = "About this place", Minutes = 0, OnDone = l => l.Toast(l.EuroBizAbout(b)) });
                t.Add(new Act { Name = "Buy it · $" + b.Price.ToString("N0"), Minutes = 5, Line = "I'll take it, and everyone in it.", Blocked = s => FarHome(b.Key) > 0 ? "It's yours" : !CanBuy(s, b.Price) ? ShortBy(s, b.Price) : null, OnDone = l => l.BuyEuroBiz(b) });
                t.Add(new Act { Name = b.Grow, Minutes = 10, Blocked = s => { int n = FarHome(b.Key); return n == 0 ? "You don't own it" : n >= EuroBiz.Top ? "It can't get any better" : !CanBuy(s, b.GrowPrice(n)) ? ShortBy(s, b.GrowPrice(n)) : null; }, OnDone = l => l.GrowEuroBiz(b) });
                t.Add(new Act { Name = b.Job + " · $" + b.Pay, Minutes = 1, Line = b.Go, Blocked = s => RoundOn ? "You're on a round already" : null, OnDone = l => l.RoundGo(b) });
            }
        }

        string EuroBizAbout(EuroBiz b)
        {
            int n = FarHome(b.Key); if (n == 0) return b.Name + ": " + b.About + " $" + b.Price.ToString("N0") + ", and about $" + b.Morning(1).ToString("N0") + " every morning.";
            return b.Name + " is yours, level " + n + " of " + EuroBiz.Top + ": about $" + b.Morning(n).ToString("N0") + " every morning." + (n < EuroBiz.Top ? " " + b.Grow + " for $" + b.GrowPrice(n).ToString("N0") + "." : "");
        }

        void BuyEuroBiz(EuroBiz b)
        {
            if (FarHome(b.Key) > 0 || !CanBuy(Save, b.Price)) return; PayBusiness(b.Price, b.Name); SetFarHome(b.Key, 1); Dash.PinsChanged(); Sfx("jingle_skill", 0.7f); if (You != null) Burst(You.Head, Shapes.Hex("#E0B330")); Toast(b.Name + " is yours! It pays about $" + b.Morning(1).ToString("N0") + " every morning."); RadioHears("bought a business abroad", b.Name); if (!Shooting) Save.Write();
        }

        void GrowEuroBiz(EuroBiz b)
        {
            int n = FarHome(b.Key), price = b.GrowPrice(n); if (n < 1 || n >= EuroBiz.Top || !CanBuy(Save, price)) return; PayBusiness(price, b.Name); SetFarHome(b.Key, n + 1); Sfx("jingle_skill", 0.6f); Toast(b.Name + " is level " + (n + 1) + " now: about $" + b.Morning(n + 1).ToString("N0") + " every morning."); if (!Shooting) Save.Write();
        }

        void EuroBizTick()
        {
            if (RoundOn) RoundTick(); if (Save.minute < 9 * 60 + 6 || Save.bizDay == Save.day) return; Save.bizDay = Save.day; int total = 0, count = 0; bool weekend = Save.day % 7 >= 5;
            foreach (var b in EuroBiz.All) { int n = FarHome(b.Key); if (n < 1) continue; total += Mathf.RoundToInt(b.Morning(n) * UnityEngine.Random.Range(0.8f, 1.2f) * (weekend ? 1.25f : 1)); count++; }
            if (total <= 0) return; Save.money += total; Toast("Your " + (count == 1 ? "business" : count + " businesses") + " in Europe made $" + total.ToString("N0") + " yesterday.");
        }

        // ---------- The job: a round on foot ----------

        Vector3 RoundStop(int i) { var o = Abroad.Here.Origin; var r = roundOf.Round[i]; float x = o.x + r.x, z = o.y + r.z; return new Vector3(x, Abroad.H(x, z), z); }

        void RoundGo(EuroBiz b) { if (RoundOn || Abroad.Here?.Id != b.Land) return; roundOf = b; roundStop = 0; roundWait = 0; wayQuiet = true; SetWaypoint(RoundStop(0), b.Name); Toast("First stop's on your map."); }

        void RoundTick()
        {
            if (Abroad.Here == null || Abroad.Here.Id != roundOf.Land) { roundOf = null; if (waypoint != null) ClearWaypoint(false, true); return; }
            if (roundWait > 0) { roundWait -= Time.deltaTime; if (roundWait <= 0) { wayQuiet = true; SetWaypoint(RoundStop(roundStop), roundOf.Name); } return; }
            if (InCar || Flat(You.transform.position - RoundStop(roundStop)).magnitude > 4.5f) return;
            var b = roundOf; ClearWaypoint(false, true); Toast(b.Round[roundStop].say); Sfx("ui_confirmation_002", 0.4f); GainXp(b.Learn, 8); if (++roundStop < b.Round.Length) { roundWait = 3.2f; return; }
            roundOf = null; int pay = b.Pay + UnityEngine.Random.Range(20, 90) + (FarHome(b.Key) > 0 ? b.Pay : 0); Earn(pay, b.Name); Save[Need.Fun] += 8; Toast("That's the round done. +$" + pay.ToString("N0") + "."); if (!Shooting) Save.Write();
        }

        // ---------- The one o'clock gun ----------

        void ScotlandTick()
        {
            EuroBizTick(); var land = Abroad.Here; if (land == null || land.Id != "edinburgh" || !land.Built) return; if (Save.minute < 13 * 60 || Save.minute > 13 * 60 + 8 || Save.gunDay == Save.day) return; Save.gunDay = Save.day;
            float d = Flat(Edinburgh.Gun - You.transform.position).magnitude; PlayClip(Resources.Load<AudioClip>(d > 140 ? "PocketPet/Places/thunder_far" : "PocketPet/Places/thunder_near"), Mathf.Clamp01(1.2f - d / 1100f) * 0.8f); if (d < 260) SmokeAt(Edinburgh.Gun + Vector3.forward * 2.4f); if (Save.First("oneoclock")) Toast("That's the one o'clock gun, up at the castle. Every day, to the second.");
        }

        void SmokeAt(Vector3 at) { var white = Shapes.Mat(Shapes.Hex("#E6E7E6"), 0.02f); for (int i = 0; i < 5; i++) { var g = new GameObject("Gun smoke"); g.transform.position = at + new Vector3(UnityEngine.Random.Range(-0.4f, 0.4f), 0, i * 0.7f); var k = new Kit(); k.Dome(white, Vector3.down * 0.3f, 0.6f, 0.8f, 10, 4); k.Build(g.transform, "Smoke", false, true); StartCoroutine(SmokeRise(g.transform)); } }
        System.Collections.IEnumerator SmokeRise(Transform t) { for (float s = 0; s < 2.6f && t != null; s += Time.deltaTime) { t.localScale = Vector3.one * (0.5f + Mathf.Sqrt(s) * 1.6f) * Mathf.Clamp01((2.6f - s) * 1.4f); t.position += new Vector3(0.4f, 0.5f, 1.8f / (1 + s * 2)) * Time.deltaTime; yield return null; } if (t != null) { foreach (var f in t.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null && f.sharedMesh.name == Kit.KitMesh) Destroy(f.sharedMesh); Destroy(t.gameObject); } }
    }
}
