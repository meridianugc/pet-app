using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Twenty-one more people to get to know, spread over the other cities, each with things they love and two small
    /// stories you only hear once they trust you. They live around real corners: the spots are looked up in the town.
    public static partial class People
    {
        public const int FirstCorner = 8;

        const int MC = FirstCorner, SB = FirstCorner + 4, PS = FirstCorner + 8, Near = FirstCorner + 12;

        static Person New(string id, string name, string pronoun, string model, int skin, int hair, int top, int bottom, string color, Trait trait, int like1, int like2, int dislike, int[] spots, string hello, string intro, (string, int)[] facts, params Careers.Choice[] deep) =>
            new Person { Id = id, Name = name, Pronoun = pronoun, Model = model, Skin = skin, Hair = hair, Top = top, Bottom = bottom, Color = color, Trait = trait, Likes = new[] { like1, like2 }, Dislike = dislike, Spots = spots, Hello = hello, Intro = intro, Facts = facts, Deep = deep };

        static IEnumerable<Person> More()
        {
            // ---- Maple City
            yield return New("devon", "Devon Price", "he", "Suit_Male", 4, 1, 0, 1, "#3C6EB4", Trait.Confident, Business, Music, Dogs, new[] { MC, MC + 1, MC + 2 }, "Talk fast, I've got a two o'clock.", "Devon. I sell office space nobody needs to people who can't afford it.",
                new[] { ("Sells offices on Fifth", Business), ("Played trombone in a wedding band", Music), ("Still lives with his grandma", -1) },
                D("Grandma's couch", "Devon: \"Everybody thinks I've got a penthouse. I sleep on my grandma's couch.\"", ("Tell him she's lucky to have him", 2), ("Ask why he lies about it", 0), ("Laugh", -1)),
                D("The trombone", "Devon: \"The band wants me back for one night. I'd have to call in sick to a closing.\"", ("Tell him to play", 2), ("Tell him to do both, somehow", 1), ("Closings pay. Trombones don't", -1)));
            yield return New("amara", "Amara Cole", "she", "Casual3_Female", 5, 2, 6, 1, "#C2487A", Trait.Upbeat, Art, Fitness, Books, new[] { MC + 1, MC, MC + 3 }, "Hey you! Hold this ladder?", "I'm Amara! I paint signs. Real ones. With a brush.",
                new[] { ("Paints shop signs by hand", Art), ("Climbs everything she can", Fitness), ("Fell off a billboard once and finished it anyway", -1) },
                D("The printer", "Amara: \"My biggest client bought a sticker printer. Eleven years, and a sticker printer.\"", ("Offer her a wall of your own", 2), ("Say stickers peel", 1), ("Say that's progress", -1)),
                D("High up", "Amara: \"Since the fall, my hands shake above the second floor. Nobody knows.\"", ("Offer to stand at the bottom", 2), ("Tell her to stick to low ones", 0), ("Tell her to get over it", -1)));
            yield return New("sal", "Sal Moretti", "he", "Casual_Bald", 1, 0, 9, 4, "#8C5A33", Trait.LaidBack, Cooking, Sports, Fitness, new[] { MC + 2, MC + 2, MC }, "Eat something. You look thin.", "Sal. Forty years of sandwiches. Ask me anything about bread.",
                new[] { ("Makes the biggest sandwich in Maple City", Cooking), ("Hasn't missed a home game since he was nine", Sports), ("Can't eat gluten, and tells no one", -1) },
                D("Sal's secret", "Sal: \"Forty years I sell bread. The doctor says bread is killing me.\"", ("Offer to test new recipes with him", 2), ("Swear you won't tell", 1), ("Tell the whole deli", -1)),
                D("Seat 14", "Sal: \"My brother's seat at the stadium's been empty two years. I still buy it.\"", ("Offer to sit there one night", 2), ("Say he'd be proud", 1), ("Say sell it", -1)));
            yield return New("wren", "Wren Castillo", "they", "Casual2_Female", 2, 5, 11, 6, "#5A8F7B", Trait.Shy, Books, Music, Sports, new[] { MC + 3, MC + 1, MC + 1 }, "Oh. You remembered me.", "I'm Wren. I fix typewriters. There are more of them than you'd think.",
                new[] { ("Fixes old typewriters", Books), ("Collects records nobody's heard of", Music), ("Answers letters people leave in returned machines", -1) },
                D("The letter", "Wren: \"I found a love letter inside a typewriter. Never sent. The name's still in the phone book.\"", ("Help Wren deliver it", 2), ("Read it out loud together", 0), ("Throw it out", -1)),
                D("The quiet shop", "Wren: \"Nobody came in this week. Not one person.\"", ("Bring them something to fix", 2), ("Suggest a sale", 1), ("Say typewriters are dead", -1)));
            // ---- Silver Bay
            yield return New("captain", "Lou Halvorsen", "she", "OldClassy_Female", 0, 6, 1, 3, "#2F5D7C", Trait.Confident, Cooking, Dogs, Art, new[] { SB, SB + 1, SB }, "Permission to come aboard.", "Captain Lou. Retired. That's what the coast guard thinks, anyway.",
                new[] { ("Ran a fishing boat for thirty years", Cooking), ("Her dog Bosun outranks everybody", Dogs), ("Once towed a yacht home with a rowboat", -1) },
                D("The last boat", "Lou: \"They want to scrap the Marigold. She's older than you. She's never let me down.\"", ("Help her save it", 2), ("Suggest a museum", 1), ("Say it's only a boat", -1)),
                D("Night water", "Lou: \"I hear the engine at night. The boat's been sold six years.\"", ("Sit on the pier with her a while", 2), ("Say it's the wind", 0), ("Suggest earplugs", -1)));
            yield return New("ty", "Ty Nakagawa", "he", "Casual_Male", 1, 1, 2, 2, "#D9893B", Trait.Goofy, Cars, Movies, Cooking, new[] { SB + 1, SB + 2, SB + 3 }, "Is that YOUR car?", "Ty! I detail cars. I also cry at car commercials.",
                new[] { ("Details supercars by the harbor", Cars), ("Cries at car commercials", Movies), ("Doesn't have a driver's license", -1) },
                D("The test", "Ty: \"I've failed the driving test five times. It's the parallel parking. It's always the parallel parking.\"", ("Offer to practice in your car", 2), ("Say sixth time's the charm", 1), ("Laugh for a full minute", -1)),
                D("Someone else's keys", "Ty: \"A guy left me his keys for the weekend. A million-dollar car. He'd never know.\"", ("Talk him out of it", 2), ("Say one lap wouldn't hurt", 0), ("Ask to drive it yourself", -1)));
            yield return New("bianca", "Bianca Rossi", "she", "Suit_Female", 1, 3, 9, 0, "#A33C4C", Trait.Confident, Business, Art, Dogs, new[] { SB + 2, SB + 3, SB + 1 }, "You're late. I'm joking. Mostly.", "Bianca. I run the gallery. Don't touch anything.",
                new[] { ("Runs a gallery by the bay", Business), ("Can spot a fake across a room", Art), ("Sold a fake once, on purpose", -1) },
                D("The fake", "Bianca: \"The painting in my window? I know who painted it. It wasn't who the tag says.\"", ("Tell her to come clean before somebody else does", 2), ("Say it's a very good fake", 1), ("Ask for a cut", -1)),
                D("Her own work", "Bianca: \"I used to paint. I hung one in the back room. Nobody's asked about it.\"", ("Ask about it", 2), ("Offer to buy it", 1), ("Say stick to selling", -1)));
            yield return New("omar", "Omar Farouk", "he", "Casual3_Male", 3, 4, 4, 1, "#4E8E5A", Trait.Warm, Music, Books, Cars, new[] { SB + 3, SB, SB + 2 }, "My friend! Sit, sit.", "Omar. I drive the night bus. I've heard every story in this city.",
                new[] { ("Drives the night bus", -1), ("Writes down the best stories he hears", Books), ("Sings to the last passenger of the night", Music) },
                D("The notebook", "Omar: \"Eleven years of stories from the back of a bus. My daughter says it's a book.\"", ("Say she's right", 2), ("Ask if you're in it", 1), ("Say nobody reads", -1)),
                D("The sleeper", "Omar: \"There's a boy who rides all night. Every night. He's not going anywhere.\"", ("Help him find the kid a bed", 2), ("Bring the kid a meal", 1), ("Say it's not his job", -1)));
            yield return New("piper", "Piper Lang", "she", "Worker_Female", 0, 7, 3, 2, "#6D7FB8", Trait.Cheerful, Fitness, Movies, Business, new[] { SB, SB + 3, SB + 1 }, "Race you to the corner!", "Piper! Bike courier. I've been hit by nine doors.",
                new[] { ("Delivers anything by bike", Fitness), ("Has a ranking of every car chase ever filmed", Movies), ("Has never once opened a package, though she's wanted to", -1) },
                D("The heavy one", "Piper: \"Somebody pays me triple to take the same box to the same pier every Friday. It ticks.\"", ("Tell her to stop, and mean it", 2), ("Offer to come along", 1), ("Ask who's paying", -1)),
                D("Door number ten", "Piper: \"The doctor says one more fall and I'm done riding.\"", ("Help her think about what's next", 2), ("Get her a better helmet", 1), ("Say doctors exaggerate", -1)));
            // ---- Palm Shores
            yield return New("kai", "Kai Akana", "he", "Casual2_Male", 3, 2, 5, 5, "#2FA3B5", Trait.LaidBack, Fitness, Music, Business, new[] { PS, PS + 1, PS + 2 }, "Water's perfect. You coming?", "Kai. I teach people to fall off surfboards.",
                new[] { ("Teaches surfing at dawn", Fitness), ("Plays ukulele, only sad songs", Music), ("Was a stockbroker for one very bad year", -1) },
                D("The big one", "Kai: \"There's a swell coming, biggest in ten years. My brother didn't come back from the last one.\"", ("Ask him to stay on the beach with you", 2), ("Say you'll watch from the sand", 1), ("Dare him", -1)),
                D("The old suit", "Kai: \"My old boss called. Six figures. I looked at the ocean for an hour.\"", ("Tell him he already knows", 2), ("Ask how many figures", 0), ("Tell him to take it", -1)));
            yield return New("stella", "Stella Vance", "she", "Suit_Female", 1, 4, 4, 1, "#D16BA5", Trait.Dreamy, Movies, Art, Sports, new[] { PS + 1, PS + 2, PS + 3 }, "Darling! You came.", "Stella Vance. You've seen me. Third nurse in Harbor Hospital, season two.",
                new[] { ("Acted in eleven shows, always as a nurse", Movies), ("Sews her own red carpet dresses", Art), ("Her real name is Doris", -1) },
                D("One line", "Stella: \"They offered me a part with a name. A real name. I'm terrified.\"", ("Run lines with her all night", 2), ("Say break a leg", 1), ("Ask if it's another nurse", -1)),
                D("Doris", "Stella: \"My mother came to visit. She called me Doris in front of everyone.\"", ("Say Doris sounds like a star", 2), ("Promise to forget it", 1), ("Call her Doris", -1)));
            yield return New("hector", "Hector Ruiz", "he", "OldClassy_Male", 2, 6, 8, 3, "#B8763A", Trait.Warm, Dogs, Cooking, Movies, new[] { PS + 2, PS, PS }, "Buenos dias! Hungry?", "Hector. Best fish tacos on the coast. The sign says so. I made the sign.",
                new[] { ("Runs a taco stand on the boardwalk", Cooking), ("Feeds eleven stray dogs, each with a name", Dogs), ("Won a dance contest in 1978", -1) },
                D("The permit", "Hector: \"The new hotel says my stand ruins their view. I was the view.\"", ("Get people to sign for him", 2), ("Suggest he moves down the beach", 0), ("Say hotels always win", -1)),
                D("Tuesday", "Hector: \"My wife and I danced here every Tuesday. I still close early on Tuesdays.\"", ("Ask him to teach you the steps", 2), ("Bring flowers", 1), ("Complain about the hours", -1)));
            yield return New("skye", "Skye Donovan", "they", "Casual3_Female", 0, 0, 10, 4, "#7C6BD6", Trait.Upbeat, Sports, Dogs, Books, new[] { PS + 3, PS + 1, PS + 1 }, "Hat! Sunscreen! Okay, hi!", "Skye, lifeguard. You run, I whistle. That's the relationship.",
                new[] { ("Has pulled 63 people out of the ocean", Sports), ("Trains rescue dogs", Dogs), ("Is afraid of jellyfish", -1) },
                D("Number 64", "Skye: \"Sixty-three. Everybody asks about the sixty-three. Nobody asks about the other one.\"", ("Ask, and listen", 2), ("Say they did everything they could", 1), ("Say sixty-three is a lot", 0)),
                D("The washout", "Skye: \"My best dog failed the test. She stops to lick people. They want to send her away.\"", ("Say that's a therapy dog", 2), ("Offer to take her in", 1), ("Say rules are rules", -1)));
            yield return New("dante", "Dante Bell", "he", "Suit_Male", 5, 0, 7, 0, "#38304E", Trait.Confident, Music, Cars, Fitness, new[] { PS, PS + 3, PS + 2 }, "You're on the list. I'm the list.", "Dante. I work doors. Every door on this strip.",
                new[] { ("Has worked every club door on the coast", Music), ("Restores lowriders on Sundays", Cars), ("Knits. Ask him about the hat.", -1) },
                D("The knitting", "Dante: \"Somebody posted a picture of me knitting. Two hundred thousand views.\"", ("Ask him for a scarf", 2), ("Say it's a good hat", 1), ("Say you liked and shared it", -1)),
                D("The kid at the door", "Dante: \"My little cousin wants to work doors too. I see things at that door.\"", ("Tell him to say it out loud to the kid", 2), ("Offer the kid a job", 1), ("Say he'll learn", -1)));
            // ---- Closer to home
            yield return New("grace", "Grace Okafor", "she", "Casual2_Female", 5, 3, 8, 0, "#C98A2B", Trait.Warm, Books, Fitness, Cars, new[] { Near, Near + 1, Near }, "There you are! I was about to worry.", "Grace. I teach third grade. I can hear you chewing gum.",
                new[] { ("Teaches third grade", Books), ("Boxes on Saturday mornings", Fitness), ("Has a jar of confiscated toys going back to 2009", -1) },
                D("The jar", "Grace: \"One of my old students came by. He's thirty. He wanted his yo-yo back.\"", ("Ask if she gave it to him", 2), ("Say finders keepers", 0), ("Say that's sad", -1)),
                D("Thirty coats", "Grace: \"It's getting cold, and I've got four kids in class with no coat.\"", ("Buy the coats", 2), ("Help her ask around", 2), ("Say somebody should do something", -1)));
            yield return New("mick", "Mick Doyle", "he", "Casual_Bald", 0, 0, 3, 4, "#6C7A3E", Trait.Goofy, Sports, Cars, Art, new[] { Near + 1, Near + 2, Near + 1 }, "Did I tell you about the time with the goat?", "Mick. I tow cars. Yours next, if you park like that.",
                new[] { ("Drives the tow truck", Cars), ("Bets on everything and wins nothing", Sports), ("Owns a goat that isn't legally a goat", -1) },
                D("The goat papers", "Mick: \"City says I can't keep a goat. So on paper he's a very ugly dog. The inspector's coming.\"", ("Swear he's a dog", 2), ("Hide the goat for a day", 1), ("Call the inspector", -1)),
                D("Double or nothing", "Mick: \"I owe a guy. It was twenty bucks. Then I doubled it. A lot.\"", ("Help him make a plan to pay it", 2), ("Lend him the money", 1), ("Bet he can't pay it", -1)));
            yield return New("lena", "Lena Fischer", "she", "Doctor_Female_Young", 1, 2, 5, 1, "#4AA39B", Trait.Shy, Dogs, Movies, Music, new[] { Near + 1, Near, Near + 2 }, "Hi. Sorry. Long shift.", "I'm Lena. Night nurse. If I look asleep, I might be.",
                new[] { ("Works nights at the hospital", -1), ("Fosters old dogs nobody picks", Dogs), ("Watches the same three movies on her days off", Movies) },
                D("Room nine", "Lena: \"The man in room nine never has visitors. He asked me to stay after my shift. I did.\"", ("Offer to visit him with her", 2), ("Tell her she's a good person", 1), ("Tell her to go home and sleep", 0)),
                D("Old Biscuit", "Lena: \"He's fourteen. They said a week. It's been two years.\"", ("Ask to meet Biscuit", 2), ("Say he's waiting for somebody", 1), ("Say don't get attached", -1)));
            yield return New("jax", "Jax Monroe", "he", "Casual_Male", 4, 5, 1, 2, "#9A3324", Trait.LaidBack, Cars, Music, Books, new[] { Near + 2, Near + 2, Near }, "Hear that? That's a V8 with a bad lifter.", "Jax. I build engines in a shed. Loud ones.",
                new[] { ("Builds engines in a shed in the Flats", Cars), ("Drums on anything that holds still", Music), ("Lost his license for a year and says it was worth it", -1) },
                D("The offer", "Jax: \"A race team called. A real one. They want me to move by Friday.\"", ("Help him pack", 2), ("Ask who'll fix your car", 0), ("Tell him it's a scam", -1)),
                D("Dad's Mustang", "Jax: \"I've been building my dad's car for six years. I'm scared to finish it.\"", ("Offer to be there when it starts", 2), ("Say take your time", 1), ("Say it's just a car", -1)));
            yield return New("ivy", "Ivy Tran", "she", "Chef_Female", 1, 5, 7, 6, "#7FB04A", Trait.Cheerful, Cooking, Art, Sports, new[] { Near, MC, Near }, "Taste this. Don't ask what it is.", "Ivy! I'm opening a restaurant. In my head it's already very busy.",
                new[] { ("Is saving for her own restaurant", Cooking), ("Draws every dish before she cooks it", Art), ("Was fired for salting the owner's coffee", -1) },
                D("The first night", "Ivy: \"I found a place. Six tables. I can afford it if nothing goes wrong. Ever.\"", ("Book the first table", 2), ("Go over the numbers with her", 2), ("Say six tables is tiny", -1)),
                D("The critic", "Ivy: \"He wrote one word about my soup. 'Wet.'\"", ("Order another bowl", 2), ("Say it IS wet", 1), ("Send him a letter", 0)));
            yield return New("quinn", "Quinn Abbott", "they", "Casual2_Male", 0, 3, 6, 3, "#5C6C8A", Trait.Dreamy, Movies, Books, Fitness, new[] { MC + 1, Near, MC }, "Shh. The light's perfect.", "Quinn. I'm making a movie. It's been four years. It's about a door.",
                new[] { ("Has been filming one movie for four years", Movies), ("Reads the ending first", Books), ("The movie is about a door", -1) },
                D("The ending", "Quinn: \"I don't know how it ends. Does the door open or not?\"", ("Say it was never locked", 2), ("Say leave it closed", 1), ("Say nobody will watch it", -1)),
                D("The premiere", "Quinn: \"I rented the Starlight for one night. What if it's just me?\"", ("Promise to fill a row", 2), ("Say you'll try to make it", 0), ("Say it probably will be", -1)));
            yield return New("rae", "Rae Sullivan", "she", "Casual3_Female", 2, 6, 2, 5, "#C4562F", Trait.Upbeat, Sports, Business, Movies, new[] { SB + 2, SB, SB + 3 }, "Coach is in. What do you need?", "Rae. I coach the worst softball team in the league. I love them.",
                new[] { ("Coaches the Bay Pelicans, 0 and 31", Sports), ("Sells team shirts, and the shirts do great", Business), ("Has never told the team they're bad", -1) },
                D("Thirty-two", "Rae: \"If we lose Saturday, that's the league record. They made a banner for it. They're excited.\"", ("Come to the game", 2), ("Say records are records", 1), ("Bet against them", -1)),
                D("The other offer", "Rae: \"The winning team wants me. Real salary. Real uniforms. Real shortstop.\"", ("Ask who'd coach the Pelicans", 2), ("Say she's earned it", 1), ("Say finally", -1)));
        }
    }
}
