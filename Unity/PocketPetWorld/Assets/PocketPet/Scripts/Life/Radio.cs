using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The six stations on the car radio: who's on the air, what they play and how they talk.
    /// The songs are free to use (Resources/PocketPet/Radio/CREDITS.txt); the DJs are the iPhone's own voices.
    public class Station
    {
        public string Id, Name, Freq, Dj; public Color Color; public string[] Songs; public string[] Titles;
        public bool Female; public int Voice; public float Pitch = 1, Rate = 1;
        /// Openers, sign-offs before a song ({0} is the song), and what this DJ says when nothing's going on.
        public string[] Hello, Next, Chat;
        // Where the broadcast is: it keeps running while you listen to something else.
        public int Song; public float At, LeftAt = -1;
        Sprite badge;
        public Sprite Badge
        {
            get
            {
                if (badge != null) return badge;
                var t = Resources.Load<Texture2D>("PocketPet/Radio/" + Id);
                return badge = t != null ? Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100) : null;
            }
        }

        public static readonly Station[] All =
        {
            new Station { Id = "low", Name = "Low End", Freq = "97.3", Dj = "Big Reggie", Color = Shapes.Hex("#C77DFF"), Voice = 2, Pitch = 0.78f, Rate = 0.96f,
                Songs = new[] { "Radio/low1", "Radio/low2", "Radio/low3" }, Titles = new[] { "Funky Jam", "Slow Pour", "Corner Piano" },
                Hello = new[] { "Yeah, it's Big Reggie, Low End ninety-seven three.", "Big Reggie on your dial. Turn it up, let the neighbors know.", "Low End ninety-seven three. If your mirrors aren't shaking, it's not loud enough." },
                Next = new[] { "Here's {0}. Windows down.", "This one's {0}. Drive slow, homie.", "Let it ride. {0}." },
                Chat = new[] { "Somebody asked me what bass is for. Bass is so you can feel the rent is paid.", "Shout out to everybody on the late shift. Reggie sees you. Reggie is you.", "I got a parking ticket outside my own station today. I'm not mad. I'm just going to play this louder.", "My mother listens to this show. So everything I say is true, and I am in bed by ten." } },
            new Station { Id = "anvil", Name = "The Anvil", Freq = "101.5", Dj = "Roxy Steele", Color = Shapes.Hex("#FF5A3C"), Female = true, Voice = 1, Pitch = 0.92f, Rate = 1.08f,
                Songs = new[] { "Radio/anvil1", "Radio/anvil2", "Radio/anvil3" }, Titles = new[] { "Unchained Destiny", "Fight for a Better Future", "Redline Heart" },
                Hello = new[] { "Roxy Steele, The Anvil, one oh one five. Wake up!", "You found The Anvil. Everything else is elevator music.", "One oh one five, The Anvil. I'm Roxy, and I have had four coffees." },
                Next = new[] { "Hit it. {0}!", "This is {0}. Try to stay under the limit. Kidding.", "{0}. Louder. No, louder than that." },
                Chat = new[] { "A listener wrote in to say we're too loud. Sir, I can't hear you.", "I keep a drum kit in the kitchen. My landlord keeps a lawyer.", "If your car has a warning light on, congratulations, it has a disco now.", "Today's Anvil safety tip: two hands on the wheel, unless it's the solo." } },
            new Station { Id = "neon", Name = "Neon", Freq = "94.1", Dj = "Vance Carter", Color = Shapes.Hex("#3CE6FF"), Voice = 0, Pitch = 0.9f, Rate = 0.88f,
                Songs = new[] { "Radio/neon1", "Radio/neon2", "Radio/neon3" }, Titles = new[] { "Synth Wave", "Midnight Drive", "Slampe" },
                Hello = new[] { "Good evening. It's always evening here. Vance Carter, Neon ninety-four one.", "You're gliding with Vance Carter on Neon.", "Neon ninety-four one. The city looks better with a soundtrack." },
                Next = new[] { "Close your eyes. Not if you're driving. {0}.", "This is {0}. Let the lights go by.", "{0}. For everybody with nowhere to be." },
                Chat = new[] { "I once drove all night to forget someone. I forgot to buy gas.", "My sunglasses are on. It's dark. I regret nothing.", "They say nobody remembers the eighties. I remember. I remember the shoulder pads.", "A palm tree, a fast car, a red light nobody else is waiting at. That's a whole movie." } },
            new Station { Id = "palm", Name = "Palm FM", Freq = "99.9", Dj = "Marisol", Color = Shapes.Hex("#33D69F"), Female = true, Voice = 3, Pitch = 1.1f, Rate = 1.02f,
                Songs = new[] { "Radio/palm1", "Radio/palm2", "Radio/palm3" }, Titles = new[] { "Slow Tide", "Island Surfing", "The Time at the Disco" },
                Hello = new[] { "Hola, sunshine! Marisol here, Palm FM ninety-nine nine.", "It's Marisol on Palm FM, coming to you with sand in the microphone.", "Palm FM! Shoes are optional, sunscreen is not." },
                Next = new[] { "Here comes {0}. Sway a little.", "{0}, for everybody stuck in an office. Sorry!", "This is {0}. Smile at the next person you see." },
                Chat = new[] { "The surf report: there is surf. That's the report.", "A pelican stole my lunch this morning and honestly he looked like he needed it.", "I tried to be on time today. The ocean said no.", "Somebody left one flip-flop at the studio door. If you're hopping around Palm Shores, it's here." } },
            new Station { Id = "dusty", Name = "Dusty", Freq = "103", Dj = "Hank Dooley", Color = Shapes.Hex("#E8A24A"), Voice = 4, Pitch = 0.84f, Rate = 0.86f,
                Songs = new[] { "Radio/dusty1", "Radio/dusty2", "Radio/dusty3" }, Titles = new[] { "Country Mile", "Gone Fishin'", "Down the River" },
                Hello = new[] { "Howdy. Hank Dooley, Dusty one oh three.", "This here's Dusty one oh three, and I'm Hank. My dog's here too.", "Hank Dooley with you. Coffee's hot, truck's not running. Same as yesterday." },
                Next = new[] { "Here's {0}. Mind the potholes.", "This one's {0}. Reminds me of a girl. And a tractor.", "{0}. Go on now." },
                Chat = new[] { "My truck has three hundred thousand miles on it. Two hundred of them were on purpose.", "The wife says I don't listen. At least I think that's what she said.", "Saw a fella up in Pinecrest wave at a deer. Deer waved back, he says. That's a strong coffee.", "Folks ask me for advice. Here it is: don't buy a boat." } },
            new Station { Id = "blue", Name = "Blue Note", Freq = "88.9", Dj = "Miss Odette", Color = Shapes.Hex("#7FA8FF"), Female = true, Voice = 2, Pitch = 0.82f, Rate = 0.85f,
                Songs = new[] { "Jukebox/jazzy", "Jukebox/swing", "Jukebox/ragtime", "Jukebox/blues" }, Titles = new[] { "Jazzy Blues", "Catchy Swing", "Ragtime", "Blues for Nobody" },
                Hello = new[] { "Miss Odette, darling. Blue Note, eighty-eight nine.", "You're on Blue Note, and you're in good company. Mine.", "This is Miss Odette. I've been doing this since before your car was born." },
                Next = new[] { "{0}. Don't talk over it.", "Here is {0}. Take the long way home.", "{0}. Written by a man who never paid a bar tab." },
                Chat = new[] { "I sang in a club once where the piano had more teeth than the audience.", "A gentleman sent flowers to the station today. No name. He knows I know.", "Never trust a man who claps on one and three.", "The night has a sound, baby. Turn the engine off sometime and hear it." } },
        };

        /// What people did, told on the air: right after it happens, and in the morning news. {0} is a detail (a car, a place).
        public static readonly Dictionary<string, (string[] now, string[] news)> Did = new Dictionary<string, (string[], string[])>
        {
            ["drift"] = (new[] { "Somebody just went sideways through {0}. I can smell it from here.", "To whoever's sliding around {0}: your tire guy just bought a boat.", "Caller on line two says a car went past the window sideways. In {0}. Beautiful." }, new[] { "Fresh tire marks were found all over {0}. Police are calling it vandalism. Fans are calling it art." }),
            ["police chase"] = (new[] { "Police chase in {0}, folks. If you see it, wave. Then get off the road.", "I'm hearing sirens in {0}. If that's you, I'm not judging. I'm turning you up.", "Traffic update for {0}: there's a lot of it, and it's mostly police." }, new[] { "A police chase tore through {0} last night. Officers describe the driver as, quote, annoyingly good." }),
            ["haunted"] = (new[] { "Somebody just walked out of the haunted house in {0} the color of printer paper. Go see for yourself.", "The haunted house in {0} is claiming victims, folks. I went in. I'm not discussing it." }, new[] { "The haunted house in {0} had screams going until midnight. Three people asked for refunds. Nobody got one." }),
            ["new year"] = (new[] { "Happy New Year, everybody! Welcome to {0}. It already looks better on you.", "And that's it, it's {0}! Kiss somebody. Ask first." }, new[] { "Maple City rang in {0} with the whole park singing. Somebody lost a shoe on the lawn. It's at the front desk here." }),
            ["halloween"] = (new[] { "The word on the street, and the street is seven years old, is that {0} gives out full-size candy bars." }, new[] { "Kids are calling {0} the best stop in town. Full-size bars. Full. Size." }),
            ["engaged"] = (new[] { "Somebody in this town just got down on one knee, and {0} said yes. This next one's for the two of you.", "Caller says there's a new ring on {0}'s hand. Congratulations! Start saving." }, new[] { "In happier news: {0} is engaged. The family is thrilled and already arguing about the cake.", }),
            ["wedding"] = (new[] { "They did it! {0} are married. If you hear cans dragging down the road, that's them.", "To {0}: we'd have played your song, but nobody told us what it is." }, new[] { "{0} were married yesterday. There was cake, there was dancing, and at least one guest cried before it started.", }),
            ["score"] = (new[] { "Something loud just happened at a jewelry store in Silver Bay. If you bought a ring there this morning, hold on to it.", "Masks, hammers, Old Town Row. That's all I've got, and it's plenty." }, new[] { "Police are looking for a crew that cleaned out Halcyon and Sons in under two minutes. Mr. Halcyon says it's the first time since 1921.", "The front of Halcyon and Sons is shuttered this week after a daylight robbery." }),
            ["clean score"] = (new[] { "Quiet night in Silver Bay. Almost too quiet, if you ask me.", }, new[] { "Halcyon and Sons opened this morning to empty cases and not one alarm. The police have no idea, and they said so.", }),
            ["bank score"] = (new[] { "Every siren in the city is headed for Maple Trust Bank. If you've got money in there, so did somebody else, for about two minutes.", "Bank robbery in Silver Bay. A real one. With masks. I thought those were over." }, new[] { "Maple Trust Bank is closed this morning after a robbery. Nobody was hurt, and the tellers would like a week off.", }),
            ["clean bank score"] = (new[] { "Nothing to report from Silver Bay tonight, which is what everybody will be saying tomorrow." }, new[] { "Maple Trust opened its vault this morning and found it had already been opened. There was no alarm and there are no suspects.", }),
            ["evidence score"] = (new[] { "Somebody just robbed the police. The police! They've asked us to ask you if you saw anything. I said I'd ask.", "There's a line of officers on Main Street looking at an empty shelf. If you're listening: wow." }, new[] { "Maple Police are investigating a burglary at Maple Police. The chief says they have every confidence in Maple Police.", }),
            ["clean evidence score"] = (new[] { "All quiet at the station on Main Street. Officer Pruitt says the crossword is going well." }, new[] { "Maple Police did inventory this morning. They're doing it again now. They'd like everybody to stop asking.", }),
            ["cargo score"] = (new[] { "If you saw a pair of masks running across a taxiway with duffel bags tonight, you're not dreaming, and neither is Sky Cargo.", "Somebody held up an airplane. On the ground! They didn't even wait for the peanuts." }, new[] { "Police are looking for two people who robbed a Sky Cargo freighter at Maple International. The loadmaster says they were polite about it.", }),
            ["clean cargo score"] = (new[] { "Sky Cargo has lost a pallet. Not misplaced. Lost. At two thousand feet. If you find some roses and a mattress in the dunes, that's the rest of it." }, new[] { "Sky Cargo says one of its freighters landed last night four pallets lighter than it took off. The airline is checking the ramp. The loadmaster is checking his blood pressure.", }),
            ["train score"] = (new[] { "If your registered mail is late, it's because somebody unhooked it. Unhooked it! From a moving train!", "The mail train came in tonight four cars short. The engineer says he thought she was pulling light." }, new[] { "Police are looking for two masked people who robbed the Maple and Western mail train near Cargo Road. The railroad says the bags held worn-out bank notes on their way to be destroyed.", "A robbery on the Maple and Western tonight. Nobody was badly hurt. The guard, who gave only the name Dutch, says he is thinking about a job in an office." }),
            ["clean train score"] = (new[] { "The Maple and Western says it has lost some mail. In other news, the sun came up." }, new[] { "Several bags of worn-out bank notes did not arrive at the shredder in Granite this morning. The railroad says the car was locked, the seal was good, and the clerk slept very well." }),
            ["break score"] = (new[] { "There's a hole in Red Mesa Correctional. In the prison! I'm told that's the one kind of building that isn't supposed to have one.", "Sirens all the way out SR 6. If somebody in orange asks you for a ride, folks, use your judgment." }, new[] { "Red Mesa Correctional is one prisoner short this morning. The warden says the count was done twice, and it was wrong both times." }),
            ["clean break score"] = (new[] { "Quiet night out at Red Mesa. The night shift says you could hear a pin drop. Or a spoon." }, new[] { "Red Mesa Correctional has lost a prisoner and can't say how. The paperwork is in order, and the warden says that's the worst part." }),
            ["vault score"] = (new[] { "I'm holding a note that says I did not see any men in robes running through a hotel lobby tonight. I didn't write it. It's in my handwriting.", "Every delayed flight at Maple International left on time tonight. All of them. The airport says it's looking into it, and it sounds frightened." }, new[] { "Guests at the Summit Hotel say several people in hooded robes ran out of an elevator last night and asked for a taxi. The hotel says there is no such elevator.", "The airport has denied, before anybody asked, that anything is missing from underneath it." }),
            ["clean vault score"] = (new[] { "Forty-one people got a phone call from lost luggage today. Their bags have been found. Some of those bags have been missing since 1962." }, new[] { "The airport's weather delays have stopped, all at once, and nobody at the airport will say why. The clerk we spoke to said only that somebody had counted the money." }),
            ["gala score"] = (new[] { "News from Aurelia: somebody robbed the Fontana gala tonight. In evening clothes! I've never been robbed by anybody that well dressed.", "La Sognatrice is off her wall and half of Aurelia is standing in the street in ball gowns. Buonasera, everybody." }, new[] { "Police in Aurelia are looking for two very elegant people after the robbery at the Palazzo Fontana. The Contessa says they danced beautifully.", }),
            ["clean gala score"] = (new[] { "A lovely evening at the Fontana gala in Aurelia, I'm told. The Contessa says one couple stole the show." }, new[] { "An art student in Aurelia says La Sognatrice looks different this morning. The Palazzo Fontana says she looks exactly the same, and has asked the student to leave.", }),
            ["yacht score"] = (new[] { "Somebody boarded the Lady Vesper off Main Beach tonight and left by jet ski. A jet ski, folks.", "Conrad Vale's party ended early. So did his evening. The Coast Guard would love to hear from you." }, new[] { "Masked guests, a very empty safe and a jet ski. Conrad Vale says he is fine, thank you.", }),
            ["clean yacht score"] = (new[] { "Beautiful night out by Main Beach. The Lady Vesper's still lit up. Nobody aboard's noticed a thing." }, new[] { "Conrad Vale opened his safe this morning and closed it again. Then opened it again. It was still empty.", }),
            ["ace score"] = (new[] { "Alarm at the Golden Ace. Somebody finally beat the house, and it wasn't at a table.", "Police are all over the Golden Ace. The slots are still going. Of course they are." }, new[] { "The Golden Ace says somebody walked into its count room and out again with a very good night's work.", }),
            ["clean ace score"] = (new[] { "Slow night at the Golden Ace, I'm told. Real slow. They keep counting it again." }, new[] { "The Golden Ace came up short this morning and nobody can say how. Management has asked everybody to stop laughing.", }),
            ["wheelie"] = (new[] { "Somebody's on one wheel in {0}. Half the bike, half the gas. Smart.", "A motorcycle in {0} has lost its front wheel. No wait. It's just up in the air." }, new[] { "Drivers in {0} reported a motorcycle going by on one wheel. The second wheel is said to be fine." }),
            ["lane split"] = (new[] { "To the bike that just went between two cars: I saw my life go by, and I'm in a studio.", "Somebody's threading the needle in {0}. Mirrors in, people." }, new[] { "Two drivers in {0} are looking for their mirrors, after a motorcycle went between them." }),
            ["knee down"] = (new[] { "A rider just dragged a knee through {0}. Somebody check the pavement.", }, new[] { "A rider was seen dragging a knee through a corner in {0}. The corner is doing well." }),
            ["crashed a motorcycle"] = (new[] { "Ooh. Bike down in {0}. Walk it off, champ. Wear a helmet, everybody.", "Somebody just got off their motorcycle in {0}. Before it stopped." }, new[] { "A motorcycle went down in {0}. The rider got up, bowed, and left." }),
            ["almost ran somebody over"] = (new[] { "Hey! People are walking in {0}! They were there first!", "Somebody in {0} just jumped out of the way of a car. Ten out of ten for the jump." }, new[] { "People in {0} say a driver nearly ran them over. They'd like a word, and an apology, and maybe lunch." }),
            ["shootout"] = (new[] { "Shots fired in {0}. Stay inside, stay low, stay on this station.", "Reports of a gunfight in {0}. That's not a drum solo, people." }, new[] { "Shots were fired in {0}. Neighbors say they saw nothing, heard nothing, and would like to stay out of it." }),
            ["arrest"] = (new[] { "Welcome back to the outside. You didn't miss much. Same songs." }, new[] { "An arrest was made in {0}. The suspect was described as well dressed, and out by breakfast." }),
            ["knockout"] = (new[] { "Somebody in {0} just got put to sleep, and it wasn't my show.", }, new[] { "A fight broke out in {0}. It was short. The winner did not leave a name." }),
            ["new car"] = (new[] { "Somebody just picked up a {0}. New car smell, new car payment. Congratulations!", "There's a {0} fresh on the road today. Give it some room. Then race it." }, new[] { "A {0} found a new owner. The old owner was seen waving, for some time." }),
            ["new bike"] = (new[] { "Fresh motorcycle on the road: a {0}. Look twice, save a life.", }, new[] { "Iron Horse Cycles sold a {0}. Somebody's mother has been informed." }),
            ["new business"] = (new[] { "Big news. {0} has a new owner. Be nice, they might be listening.", }, new[] { "In business: {0} was sold. The new owner is said to be young, rich, and never at the office." }),
            ["promotion"] = (new[] { "Somebody got promoted today. Drinks are on them. I don't make the rules.", }, new[] { "Good news for one worker in town, who moved up a step. Everybody else is happy for them. Officially." }),
            ["won a race"] = (new[] { "Word is somebody just won a street race against {0}. I know nothing. I hear everything.", "{0} lost tonight. {0} is saying the sun was in their eyes. It's night." }, new[] { "Street racers were out last night. Police found tire smoke, a folding chair, and one very sad driver named {0}." }),
            ["lost a race"] = (new[] { "Somebody lost to {0} tonight. It's fine. It's about the journey. The slow, slow journey.", }, new[] { "Street racers were out last night. {0} is said to be impossible to be around this morning." }),
            ["pink slip"] = (new[] { "They raced for the keys tonight, and somebody's walking home.", }, new[] { "A driver came home without a car last night. Asked where it was, the driver said, quote, ask me tomorrow." }),
        };

        /// What a business you own says on the air. The rest of the catalog talks about what it sells.
        public static readonly Dictionary<string, string> Ads = new Dictionary<string, string>
        {
            ["bank"] = "Maple Trust Bank. Your money sleeps here. We stay up.",
            ["logistics"] = "Brightline Logistics. If it fits on a truck, it's already on the truck. If it doesn't, we have a bigger truck.",
            ["lumen"] = "Lumen Labs. We make an app. We'll find out what it does together.",
            ["hawks"] = "The Maple City Hawks are at home this week. Last season we lost with style. This season, we're cutting back on the style.",
            ["bolt"] = "Bolt Burger. Two patties, one regret, no regrets. Bolt Burger. Eat it before it gets away.",
            ["keystone"] = "Keystone Construction. We'll be done in two weeks. We said that in March. Keystone. Built to last, because it takes so long.",
            ["records"] = "Neon Records is looking for new talent. If your shower says you can sing, call us. If your neighbors say stop, call us twice.",
            ["greenleaf"] = "Greenleaf Dispensary. Legal, local, and very, very relaxed. We open at ten. ish.",
            ["brewery"] = "Two Barrels. One for beer, one for whiskey. Please don't mix them up. We did.",
            ["pawn"] = "Gold Coast Pawn. We buy watches, guitars, and wedding rings. No questions. All right, one question. Is it stolen?",
            ["gym"] = "Ironworks Gym. You paid for January. Come back. The treadmill asks about you.",
            ["pizza"] = "Slice Society Pizza. Thirty minutes or it's cold. That's not a promise, that's physics.",
            ["news"] = "Channel 9 News. If it happened, we have a helicopter over it.",
            ["storage"] = "Lockbox Self-Storage. For everything you can't throw away and can't explain. First month free, and we never look inside.",
            ["flowers"] = "Bloom and Co. Whatever you did, we have a bouquet for it. Small, medium, and I crashed your car.",
            ["spa"] = "Serenity Spa. Breathe in. Breathe out. Tip your therapist.",
            ["pets"] = "Paws and Claws. We wash the dog. We don't judge the dog. The dog judges you.",
            ["coffee"] = "Daily Grind Coffee. Roasted here, spilled everywhere.",
            ["golf"] = "Fairway Country Club. Eighteen holes, one sandwich, forty dollars. The sandwich is extra.",
            ["karts"] = "Thunder Alley. Go-karts and mini-golf. You must be this tall to ride, and this patient to putt.",
            ["pier"] = "Sunset Pier. The coaster is safe. We changed the sign. We changed the coaster too.",
            ["resort"] = "Shoreline Resort. Wake up to the ocean. If the ocean's too loud, call the front desk. We can't help, but call.",
            ["surf"] = "Swell Surf. Learn to stand up on a wave in one hour. Learn to fall off in one second, free.",
            ["tiki"] = "Tiki Tide. It has an umbrella in it, so it's a vacation.",
            ["air"] = "Coastal Air Tours. See your house from the sky. See your neighbor's pool. See who's in it.",
            ["rideroll"] = "Ride and Roll. Bikes, scooters, wind in your hair, bugs in your teeth.",
            ["trattoria"] = "Trattoria da Nonna Rosa. You look thin. Come and eat. That's not an ad. That's Nonna.",
            ["gelato"] = "Gelateria del Ponte. Two scoops is breakfast. We checked.",
            ["cantina"] = "Cantina Val d'Oro. A wine with notes of cherry, oak, and a very expensive flight.",
            ["gondole"] = "Gondole Serena. Romance by the hour. The singing is included. You cannot turn it off.",
            ["hotelf"] = "Hotel Fontana. Fluffy robes, a view of the fountain, and a pigeon named Marco.",
            ["moda"] = "Moda Aurelia. If you have to ask the price, sit down first.",
            ["fika"] = "Fikabaren Kanel. Cinnamon buns and long silences. It's a Swedish thing. You'll love it.",
            ["krogen"] = "Gamla Krogen. Meatballs since sixteen twenty-two. Not the same meatballs.",
            ["skargard"] = "Archipelago boats. Thirty thousand islands, and we know the one with the good sauna.",
            ["nordstjarna"] = "Hotell Nordstjärnan. So quiet you can hear your own invoice.",
            ["norrsken"] = "Norrsken Design. It's a chair. It costs that much. You'll understand when you sit.",
            ["bryggeri"] = "Bryggeri Söder. A small beer with a big beard.",
            ["skiresort"] = "Summit Ski Resort. Go up slow, come down fast, have a hot chocolate about it.",
            ["timber"] = "Timber Lodge. A fireplace in every room, and a moose in the parking lot. The moose is not staff.",
            ["outfit"] = "Pinecrest Outfitters. Tents, boots, bear spray. Read the label on the bear spray. It is not for you.",
            ["blackbear"] = "Black Bear Brewing. One bear, one kettle, no complaints.",
            ["ridgeline"] = "Ridgeline Lumber. It grows on trees.",
            ["glamp"] = "Glamp Hollow. Camping, for people who said they'd never go camping.",
            ["nestnook"] = "Nest and Nook Interiors. You don't need another lamp. That's quitter talk.",
            ["threadhem"] = "Thread and Hem. You'll look so good your ex will call. Don't pick up.",
            ["casino"] = "The Golden Ace. Somebody wins every night. Statistically it's us.",
            ["eastgate"] = "Eastgate Field. Skydiving, scenic flights, and a windsock with a great attitude.",
            ["autobody"] = "Ironside Auto and Body. You bent it, we'll mend it. We won't ask what you hit.",
            ["starlite"] = "The Starlite Motel. Clean sheets, working ice machine, and we never saw you.",
            ["pinline"] = "Pinline Lanes. Rent our shoes. Everybody has.",
            ["cinema"] = "Silver Screen Cinema. The popcorn costs more than the movie, and it's better written.",
            ["yachts"] = "Bayside Yachts. The two best days are when you buy it, and when you tell people you bought it.",
            ["harborfish"] = "Harbor Fish Company. Caught this morning. It was surprised too.",
            ["reeldeal"] = "Reel Deal Charters. We can't promise fish. We can promise a story about a fish.",
        };

        /// Everybody else's money keeps the stations on the air until yours does.
        public static readonly string[] OtherAds =
        {
            "Mattress Barn. It's a barn. It's full of mattresses. We don't know what else to tell you.",
            "Did somebody trip in your store? Did you trip in somebody's store? Dunley and Dunley, lawyers. We were just walking by.",
            "Uncle Ernie's Used Furniture. Every couch has a history. Don't ask.",
            "Zap Cola. Now with less of what the doctors were upset about.",
            "Tired of paying rent? So is everybody. This message was brought to you by nobody. We just felt it.",
        };
    }
}
