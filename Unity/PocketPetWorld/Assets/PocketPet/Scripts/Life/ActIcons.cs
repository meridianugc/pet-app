using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Picks the picture for anything you can do or buy, from its name. The pictures are
    /// Microsoft's Fluent Emoji (MIT), in Resources/Packs/Dial. The first rule whose word
    /// appears in the name wins, so put the specific words above the general ones.
    /// A rule word matches at the start of a word: "ski" also matches "skis", not "whisky".
    public static class ActIcons
    {
        static readonly (string icon, string words)[] Rules =
        {
            // Exact controls.
            ("right-arrow", "next page"),
            ("bowling", "bowl a"), ("dog-face", "mochi's bowl|teach a trick|pick up"), ("flag-in-hole", "round of golf"), ("droplet", "drink water|drink some water"), ("cup-with-straw", "energy drink"),
            ("world-map", "city map|study the maps|plan tonight's"), ("house-with-garden", "around the house"),
            // Drugs, guns and the night side.
            ("beer-mug", "crack open a beer"), ("tumbler-glass", "pour a whiskey"), ("herb", "weed|weeds|bong"), ("mushroom", "shroom"), ("candy", "molly"), ("pill", "pills|pill"), ("gem-stone", "crystal"), ("snowflake", "cocaine"),
            ("syringe", "heroin"), ("rose", "velvet"), ("ringed-planet", "halo"),
            ("test-tube", "lab in the mine|cook a batch"), ("detective", "scope out|disguise|coveralls|plant a bug|walk the tunnel|secret room"),
            ("bullseye", "range|sniper|qualify|climb to the sniper|roof edge|shoot a round|training session"),
            ("handgun", "gun|guns|reload|armor|ammo|medkit gun"),
            ("police-car-light", "police|patrol the|inspector|scanner"), ("video-camera", "camera|cams|footage|broadcast"),
            ("locked", "safe|vault|security|permit|cage|cages"), ("luggage", "stash|product|supplements|your bag|bags each|envelope|package|pack the"),
            ("parachute", "drop crate|mesa drop|unload the drop|los halcones|small plane"), ("smiling-face-with-sunglasses", "vic|deal|deals|marcus|business as usual"),
            ("money-with-wings", "dirty cash|laundry money|make it rain|cook the books|run cash|sure thing|pay them|bribe|tip the|low cash"),
            // People.
            ("waving-hand", "say hi|knock|goodbye|say goodbye|wave|walk away|break up|send them|no thanks|chat with the locals"),
            ("broken-heart", "broken heart"), ("kiss-mark", "kiss"), ("hugging-face", "hug|cuddle"), ("bouquet", "flowers|bouquet|herbs"),
            ("face-with-tears-of-joy", "joke|goofy"), ("winking-face", "flirt|compliment"), ("ring", "partners|partner"),
            ("red-heart", "romance|date|hold hands|let go of their hand|dating|love"), ("wrapped-gift", "gift|gifts|perfume|more..."), ("house", "invite over|invite"),
            ("thinking-face", "ask about their life|deep talk|sit and think|daydream|what are you"), ("microphone", "practice a speech|write a speech|sing|record a song|talk to kaia|stand-up"),
            ("glowing-star", "celebrity|gear up"),
            // Vehicles and travel. (Named cars show the car itself.)
            ("snowboarder", "snowboard"), ("bicycle", "ride the bike|rides"), ("racing-car", "ride the dirt bike"), ("roller-coaster", "pacific plunge"), ("skis", "ski|skis|giant slalom|widowmaker|timberline|cub run|season pass|lift ticket|day ticket|slalom|rent it to skiers"),
            ("aerial-tramway", "chairlift|chair lift"), ("ice-skate", "skate|skates|skating"), ("ice-hockey", "hockey"), ("sled", "sled|snowmobile"),
            ("motor-boat", "motorboat|speedboat|boat|boats|deckhand|sea run"), ("canoe", "gondola|gondolier|canoe|kayak"), ("ferry", "ferry"), ("person-surfing", "surf|surfing|paddle"),
            ("racing-car", "kart|race a|r-spec|race"), ("night-with-stars", "night train|stargaze|northern lights"), ("locomotive", "train north|train to|rail"),
            ("taxi", "taxi"), ("passport-control", "passport|check in|go through security"), ("airplane-departure", "board the flight|fly home|fly to|flight"),
            ("airplane", "plane|travel|fly|airstrip|economy|business class|scenic ride"), ("helicopter", "drone|helicopter"),
            ("fuel-pump", "gas|fuel|fill up"), ("wrench", "tinker|fix|tune|engine|shop work|under the hood|organize the tools|upgrades|mechanic|garage work|install"),
            ("paintbrush", "paint color"), ("sponge", "wash the car|detail|ceramic"), ("racing-car", "customize"),
            ("elevator", "elevator|up one floor|down one floor|bring a car up|send the car down|go up to your floor"), ("ladder", "stairs"),
            ("delivery-truck", "freight|truck|tail|ship the|ship product|supply|low and slow|highway"), ("automobile", "drive|car|test drive|swap"),
            // Food and drink.
            ("baby-bottle", "bottle"), ("pizza", "pizza"), ("hot-dog", "hot dog"), ("hamburger", "burger|combo"), ("spaghetti", "pasta|trattoria"), ("taco", "nachos"),
            ("green-salad", "salad"), ("ice-cream", "gelato|soft-serve|granita|ice cream"), ("shortcake", "cake|pie"), ("cookie", "cookies|snack|trail mix|cookie"),
            ("croissant", "cornetto|sourdough|bun|bakery"), ("shrimp", "shrimp|herring|seafood"), ("popcorn", "popcorn"), ("pot-of-food", "chili|dinner|staff meal|recipe|cook|cooking|cookbooks|lunch|supplì|ring dish"),
            ("cooking", "breakfast|eggs|fry"), ("fork-and-knife-with-plate", "eat|meal|dishes|table|booth|order a combo"),
            ("lemon", "lemon|lemons|lemonade|limoncello"), ("grapes", "grapes|vineyard"), ("blueberries", "berry|lingonberries|lingonberry"), ("cup-with-straw", "soda|smoothie|milkshake|iced|make drinks"),
            ("wine-glass", "wine|spritz|aperitivo"), ("bottle-with-popping-cork", "champagne|sponsor a toast"), ("beer-mug", "pint|beer|round"), ("tropical-drink", "mai tai|mocktail"),
            ("cocktail-glass", "drink at|have a drink|order a drink|pour a drink|drink"), ("teacup-without-handle", "tea"), ("hot-beverage", "coffee|latte|cappuccino|espresso|cocoa|fika|hot lingon|energy drink"),
            ("droplet", "water|drink water|drink some water"),
            // Body and home.
            ("sleeping-face", "sleep|nap|sleepover|rack time|asleep|lights out|under a blanket"), ("bed", "bed|bunk|barracks|villa stay"), ("toilet", "toilet|restroom"), ("toothbrush", "teeth"),
            ("bathtub", "bath|hot tub|tub"), ("hot-springs", "hot springs|sauna|soak"), ("shower", "shower|rinse"), ("soap", "wash|clean|mop"), ("nail-polish", "nails"),
            ("lotion-bottle", "skincare|face mask|massage"), ("scissors", "hair|haircut"), ("t-shirt", "outfit|my look|look at gear|clothes|laundry|style"), ("mirror", "smiling|mirror"),
            ("person-swimming", "swim|laps|cannonball|float|pool|lifeguard|lifeguarding"), ("beach-with-umbrella", "sunbathe|cabana|beach|ocean|shade"), ("sunset", "sunset|view"),
            ("fire", "fire|campfire|fireplace|bonfire"), ("candle", "candle|candlelit"), ("camping", "tent|camp|campground"), ("wood", "firewood|lumber|lumberjack"),
            ("person-lifting-weights", "work out|lift|weights|arm day|push-ups|fitness|gym|pt"), ("running-shoe", "treadmill|jog|walk|hike|obstacle|run on|practice drills|run them"),
            ("person-in-lotus-position", "yoga|stretch|pilates|relax"), ("boxing-glove", "bag|punch|boxing|spar"), ("moai", "sculpt|sculptures|sculpture"),
            // Fun.
            ("basketball", "practice shots|pickup game|sports|coach|teammate|ring toss|hoops|game ·"), ("volleyball", "volleyball|tournament"), ("flag-in-hole", "golf"), ("bowling", "bowling|lane"), ("ferris-wheel", "ferris"), ("roller-coaster", "plunge|coaster"),
            ("joker", "cards|card|solitaire|poker|high rollers"), ("joystick", "arcade|claw"), ("video-game", "video games|computer games|stream a game|game"),
            ("television", "tv|cooking show|cozy show|show|series"), ("clapper-board", "movie|movies|romcom"), ("guitar", "guitar|music|vinyl|song|rock"), ("mirror-ball", "dance|dancing|club|party crowd|vip"),
            ("headphone", "dj"), ("party-popper", "party|cheer|celebrate|host"), ("artist-palette", "paint|art|watercolors|creative"), ("pencil", "sketch|journal|blog|scrapbook"), ("yarn", "knit"),
            ("amphora", "clay|pottery"), ("bird", "birdhouse"), ("snowman", "snowman|snowball"), ("hammer", "workshop|build|craft|make:|turn into a"), ("ice", "ice|carve"), ("fishing-pole", "fishing|cast a line|catch"),
            // Animals and garden.
            ("dog-face", "mochi|dog|dogs|puppies|kennel|bring"), ("tennis", "fetch"), ("deer", "reindeer|herders|wildlife"), ("hamster", "capybara|grass"), ("fish", "koi|fish"), ("bird", "birds"),
            ("carrot", "carrot|carrots"), ("strawberry", "strawberry|strawberries"), ("ear-of-corn", "corn"), ("watermelon", "watermelon|watermelons"), ("tomato", "tomato|tomatoes"), ("sunflower", "sunflower|sunflowers"), ("jack-o-lantern", "pumpkin|pumpkins"),
            ("tulip", "orchid|orchids|tulip|tulips|lavender|rose|roses"), ("evergreen-tree", "spruce|tree|trees|park|woods"), ("seedling", "plant|garden|weeds|bed clear|grow|grower|harvest|rake"),
            // Work and money.
            ("graduation-cap", "study|course|class|exam|school|college|enroll|skills|train for"), ("stethoscope", "patient|clinic|medical|patch up|medkit"), ("saluting-face", "salute|drill|duty|formation|sergeant|army|route"), ("military-medal", "enlist|recruiter|rangering|ranger|patrol"),
            ("chart-increasing", "stocks|trade|raise|numbers|investors|empire"), ("money-bag", "money|cash|pay|sell|sales|bags|bank|banking|rent|rents|till|coin|collect|budget|price|prices|under the counter"),
            ("credit-card", "bills|bill"), ("key", "make it my home|lease|leasing|tenant|evict|renter|space|your key"), ("house-with-garden", "home|house|cabin|cottage|condo|villa|this place"), ("cityscape", "building|tower|floor|office|roof"),
            ("handshake", "hire|meet|client|talk business|partnership|negotiate|renegotiate"), ("clipboard", "job|jobs|report|paper|papers|review|books|count|orders|get today's|inspection|approve|directory|log"), ("envelope", "mail|email|letter"),
            ("telephone-receiver", "call|phones|caller"), ("mobile-phone", "text|scroll|social|phone|banking app"), ("laptop", "freelance|web|online|computer|stitchly"), ("briefcase", "work|business|shift|run the|hustles|company|boss"),
            ("open-book", "read|novel|library|magazine|reading|book|classic"), ("world-map", "map|maps|trail|tour|go there|show me|waypoint"), ("shopping-cart", "buy|shop|browse|stock|supplies|order|shelves"),
            ("door", "go inside|go in|leave|enter|door|go outside|go out|go back|exit|step out|inside|lobby|take it out|front"), ("beaming-face-with-smiling-eyes", "people|friend|friends|crew|team|guests|neighbors|who's|tenants"), ("speech-balloon", "chat|talk|ask|introduce|tell|reply|listen"),
            ("chair", "sit|lounge|wait|swing|hammock|chill|break"), ("sun", "weather|open|morning"), ("eyes", "look|watch|check|see|inspect|admire|scout|about"), ("camera", "photo|photograph"), ("dollar-banknote", "offer|tip"),
            ("postal-horn", "honk"), ("joystick", "free sim"), ("spiral-calendar", "plan something"), ("admission-tickets", "ticket"), ("broom", "turn over"), ("package", "hand over"),
            ("racing-car", "body kit|wheels|calipers|tint|underglow|headlights|nitrous"), ("pot-of-food", "batch"), ("fire", "roast|steam"), ("ladder", "climb"), ("clipboard", "sign in|sign up"), ("artist-palette", "tag"),
            ("speech-balloon", "breeze|say"), ("cross-mark", "shut it down|take it off"),
            ("check-mark-button", "yes|accept|ok|do it"), ("cross-mark", "no|reject|cancel|close|skip|ditch|quit|stop"),
        };

        /// Every picture the game asks for by name rather than through a rule.
        public static readonly string[] Extra = { "busts-in-silhouette", "round-pushpin", "motorway", "compass", "sparkles", "locked", "right-arrow", "left-arrow", "package", "star", "warning", "crown", "convenience-store", "trophy", "gem-stone", "crossed-swords", "syringe", "hospital", "man-cook", "mechanic", "police-officer", "pilot", "crescent-moon", "light-bulb", "crossed-flags", "shield", "bomb", "chart-decreasing", "money-with-wings", "lotus", "potted-plant", "sailboat", "horizontal-traffic-light", "microscope", "bell", "backpack", "gear", "headphone" };

        static readonly Dictionary<string, Sprite> art = new Dictionary<string, Sprite>();
        static readonly Dictionary<string, string> found = new Dictionary<string, string>();

        /// The picture file itself, or null when there isn't one by that name.
        public static Sprite Art(string icon)
        {
            if (string.IsNullOrEmpty(icon)) return null;
            if (art.TryGetValue(icon, out var s)) return s;
            var tex = Resources.Load<Texture2D>("Packs/Dial/" + icon);
            s = tex == null ? null : Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect);
            art[icon] = s;
            return s;
        }

        /// The icon name for a line of text, or null when no rule fits.
        public static string Name(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            if (found.TryGetValue(text, out var hit)) return hit;
            string padded = " " + text.ToLowerInvariant().Replace('\n', ' ') + " ";
            foreach (var (icon, words) in Rules)
                foreach (var w in words.Split('|'))
                    if (Has(padded, w)) { found[text] = icon; return icon; }
            found[text] = null;
            return null;
        }

        static bool Has(string padded, string word)
        {
            for (int at = padded.IndexOf(word, System.StringComparison.Ordinal); at >= 0; at = padded.IndexOf(word, at + 1, System.StringComparison.Ordinal))
            {
                if (char.IsLetterOrDigit(padded[at - 1])) continue;
                char after = padded[at + word.Length];
                if (!char.IsLetterOrDigit(after)) return true;
                if (after == 's' && !char.IsLetterOrDigit(padded[at + word.Length + 1])) return true;   // plurals
            }
            return false;
        }

        static readonly Dictionary<string, string> Cards = new Dictionary<string, string>
        {
            // Phone apps.
            { "Messages", "speech-balloon" }, { "Texts", "speech-balloon" }, { "People", "beaming-face-with-smiling-eyes" }, { "Jobs", "briefcase" }, { "Hustles", "money-bag" }, { "Home", "house-with-garden" }, { "Garage", "automobile" }, { "Map", "world-map" }, { "Bank", "credit-card" }, { "Social", "camera" }, { "Glimmer", "camera-with-flash" }, { "Creator studio", "video-camera" }, { "Design & events", "couch-and-lamp" }, { "Interior design", "couch-and-lamp" }, { "Event planning", "party-popper" }, { "Design shops", "dress" }, { "Harbor life", "anchor" }, { "Yachts", "ship" }, { "Fishing charters", "fishing-pole" }, { "Seafood shack", "fish" }, { "Fun you own", "bowling" }, { "Bowling and arcade", "bowling" }, { "Movie theater", "clapper-board" }, { "Food trucks", "delivery-truck" }, { "Cars & rooms", "mechanic" }, { "Casino", "joker" }, { "Play the tables", "joker" }, { "Wash at the cage", "money-with-wings" }, { "Own the casino", "crown" }, { "Airfield", "airplane" }, { "Your airfield", "airplane" }, { "Fly", "airplane-departure" }, { "Grow it", "building-construction" }, { "Your Skylark", "airplane" }, { "Grow the airfield", "building-construction" }, { "Scenic flight", "airplane" }, { "Skydive drop", "parachute" }, { "Sunset charter", "airplane-departure" }, { "Los Halcones run", "package" }, { "Auto and body", "mechanic" }, { "Chop shop", "key" }, { "The Starlite", "hotel" }, { "Food", "pizza" }, { "Style", "t-shirt" }, { "Realty", "cityscape" }, { "Empire", "crown" }, { "Travel", "airplane" }, { "Stash", "luggage" }, { "Skills", "graduation-cap" }, { "Call", "telephone-receiver" }, { "Together", "red-heart" },
            // Hustle pages and cards.
            { "Around town", "lemon" }, { "Gigs & online", "laptop" }, { "After dark", "night-with-stars" }, { "Nightlife", "mirror-ball" }, { "Network", "parachute" }, { "Hit jobs", "bullseye" }, { "Crew war", "crossed-swords" }, { "Smuggling", "delivery-truck" }, { "Quick cash", "money-with-wings" }, { "Flips & shifts", "shopping-bags" }, { "Porchlight deliveries", "delivery-truck" }, { "Pet care", "dog-face" }, { "Nails & lashes", "nail-polish" }, { "Bartending", "cocktail-glass" }, { "Pranks", "face-with-tears-of-joy" }, { "Thrift flips", "shopping-bags" },
            { "Lemon Drop", "lemon" }, { "Happy Paws", "dog-face" }, { "Car flips", "wrench" }, { "Hopp rides", "taxi" }, { "Stitchly shop", "yarn" }, { "Garden market", "carrot" }, { "Crew", "smiling-face-with-sunglasses" }, { "Turf", "world-map" }, { "Kingpin", "crown" }, { "Kingpin mode", "crown" }, { "College", "graduation-cap" }, { "Pharmacy", "pill" }, { "Pharmacist", "pill" }, { "Club Nova", "mirror-ball" }, { "Gilded Lounge", "cocktail-glass" },
            { "Dealers", "handshake" }, { "Cartel drops", "parachute" }, { "On the payroll", "police-officer" }, { "Vic's contracts", "bullseye" }, { "Where to shoot from", "cityscape" }, { "Your rifle", "handgun" }, { "Bulk orders", "package" }, { "On the road", "delivery-truck" },
            // Careers.
            { "Business", "briefcase" }, { "Chef", "man-cook" }, { "Mechanic", "mechanic" }, { "Medical", "stethoscope" }, { "Police", "police-officer" }, { "Army", "military-medal" },
            // Skills.
            { "Cooking", "cooking" }, { "Charisma", "microphone" }, { "Fitness", "person-lifting-weights" }, { "Creativity", "artist-palette" }, { "Driving", "racing-car" }, { "Aim", "bullseye" }, { "Fighting", "boxing-glove" },
            { "Off the kitchen", "cooking" }, { "Off the den", "television" }, { "Off the living room", "house" }, { "Off the bedroom", "bed" },
            { "Tonight", "party-popper" }, { "Upgrades", "wrench" }, { "The books", "money-bag" }, { "Underground vault", "elevator" }, { "The lot to the east", "person-swimming" }, { "Pool yard (yours)", "person-swimming" }, { "The lot to the west", "hammer" },
        };

        /// The big picture for a card, app or tab, by its title. Falls back to a rule, then to a plain shape.
        public static Sprite Card(string title, string shape)
        {
            string clean = title.Replace(" ✓", "").Trim();
            return Art(Cards.TryGetValue(clean, out var n) ? n : Name(clean)) ?? Icons.Get(shape);
        }

        /// The picture for a choice: its name first, then its detail line, then whatever you tapped.
        public static Sprite For(string text, string detail = null, string thing = null) =>
            Art(Name(text) ?? Name(detail) ?? Name(thing) ?? "sparkles") ?? Icons.Get("badge");
    }
}
