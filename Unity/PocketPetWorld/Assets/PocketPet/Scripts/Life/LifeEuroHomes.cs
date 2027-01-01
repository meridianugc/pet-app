using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// A home you can own in one of Europe's rail cities. A new one is a line here and a front door of the same key in
    /// its city's Spots(); buying, sleeping, renting out, the garage, vault, tunnel and the phone all follow from it.
    public class EuroHome
    {
        public string Key, Name, Land, Where, What, About;
        public int Price, No;           // No picks its colors within its style
        public string Style;            // how it's furnished inside, and how its garage looks (Workplace.StyleOf, HomeGarage.StyleOf)
        public string Buy, Night, Morning, Dish, DishLine, Party, PartyLine;

        public static readonly List<EuroHome> All = new List<EuroHome>
        {
            new EuroHome { Key = "parisflat", Name = "Appartement Haussmann", Land = "paris", Where = "Paris, by the Opéra", What = "Grand city apartment", Price = 1900000, Style = "paris",
                About = "High white rooms behind an iron balcony: herringbone floors, a marble fireplace in every room and zinc roofs as far as you can see.",
                Buy = "On le prend ! We'll take it.", Night = "Bonne nuit...", Morning = "Bonjour ! There's a warm baguette downstairs.", Dish = "Cook a French dinner", DishLine = "Butter, wine, a little more butter.", Party = "Have friends over for wine and cheese · $60", PartyLine = "Nobody leaves before midnight." },
            new EuroHome { Key = "parisatelier", Name = "Atelier de Montmartre", Land = "paris", Where = "Paris, Montmartre", What = "Painter's studio", Price = 690000, Style = "paris", No = 1,
                About = "A painter's studio up on the hill of Montmartre, with the white domes at the end of the street and the whole city below.",
                Buy = "On le prend ! We'll take it.", Night = "Bonne nuit...", Morning = "Bonjour ! The city's still asleep down there.", Dish = "Cook an omelette and salad", DishLine = "Three eggs, that's the whole secret.", Party = "Have the neighbors up for wine · $60", PartyLine = "Somebody brought an accordion." },
            new EuroHome { Key = "parisboat", Name = "Péniche Joséphine", Land = "paris", Where = "Paris, on the Seine", What = "Houseboat on the Seine", Price = 460000, Style = "paris", No = 2,
                About = "A long river barge made into a home, moored below the quays of the Seine with the tower at the end of the view.",
                Buy = "On le prend ! We'll take it.", Night = "The river rocks you to sleep...", Morning = "Bonjour ! Ducks at the window.", Dish = "Cook mussels on deck", DishLine = "White wine, garlic, lid on.", Party = "Have friends aboard for the evening · $60", PartyLine = "The bridges light up one by one." },
            new EuroHome { Key = "nicevilla", Name = "Villa Azur", Land = "riviera", Where = "Nice, on the promenade", What = "Belle époque villa by the sea", Price = 2400000, Style = "beach", No = 9,
                About = "White balconies over the Promenade des Anglais: cross the road and you're on the beach.",
                Buy = "On la prend ! We'll take it.", Night = "Waves on the pebbles...", Morning = "Bonjour ! The sea's already warm.", Dish = "Cook ratatouille", DishLine = "Every vegetable from the Cours Saleya.", Party = "Have friends up for rosé · $60", PartyLine = "The sun takes an hour to go down." },
            new EuroHome { Key = "monacopent", Name = "Résidence Mirabeau", Land = "riviera", Where = "Monaco, Monte-Carlo", What = "Penthouse over the race track", Price = 7800000, Style = "beach", No = 8,
                About = "The top of Monte-Carlo, over the hairpin and the harbor. On race nights the noise comes up to the terrace.",
                Buy = "We'll take it. All of it.", Night = "The harbor lights go out one by one...", Morning = "Bonjour ! Somebody's yacht is leaving.", Dish = "Cook lobster", DishLine = "Butter. A lot of butter.", Party = "Champagne on the terrace · $60", PartyLine = "Half the guest list came by boat." },
            new EuroHome { Key = "vineyard", Name = "Château de Bellet", Land = "riviera", Where = "In the hills behind Nice", What = "Wine château with its own vines", Price = 5600000, Style = "paris", No = 5,
                About = "Two round towers, a cellar full of barrels and rows of vines over the hills, with lavender down to the road.",
                Buy = "To the harvest!", Night = "Crickets, and nothing else...", Morning = "Bonjour ! There's mist in the vines.", Dish = "Cook lamb with rosemary", DishLine = "The rosemary grows by the door.", Party = "Open a barrel with the neighbors · $60", PartyLine = "That was the good barrel." },
            new EuroHome { Key = "alpschalet", Name = "Chalet Blanc", Land = "chamonix", Where = "Chamonix, Les Praz", What = "Timber chalet under Mont Blanc", Price = 1600000, Style = "cabin", No = 8,
                About = "Thick beams, a stove that never goes out, and the white mountain in every window. The cable car is five minutes down the road.",
                Buy = "Where do I hang my skis?", Night = "Snow, falling on snow...", Morning = "Salut ! Fresh powder up there.", Dish = "Melt a raclette", DishLine = "Half a wheel of cheese ought to do it.", Party = "Fondue for everyone · $60", PartyLine = "Whoever drops their bread does the dishes." },
            new EuroHome { Key = "londonmews", Name = "Grosvenor Mews", Land = "london", Where = "London, Mayfair", What = "Mews house on a cobbled lane", Price = 3200000, Style = "london",
                About = "Once it was stables; now it's the quietest front door in Mayfair, with leather chairs, a fire and a garage nobody would guess at.",
                Buy = "We'll take it. Shall we put the kettle on?", Night = "Rain on the skylight...", Morning = "Morning! Tea's on.", Dish = "Cook a Sunday roast", DishLine = "The potatoes are the important bit.", Party = "Have friends round for drinks · $60", PartyLine = "One for the road turned into four." },
            new EuroHome { Key = "londonpent", Name = "The Boiler House", Land = "london", Where = "London, Battersea Power Station", What = "Penthouse in the old power station", Price = 9400000, Style = "london", No = 1,
                About = "Brick walls, steel beams and four white chimneys over your head. The river's across the road.",
                Buy = "The whole top floor? Done.", Night = "The river goes by in the dark...", Morning = "Morning! There's fog round the chimneys.", Dish = "Cook beef Wellington", DishLine = "Pastry on, fingers crossed.", Party = "Champagne under the chimneys · $60", PartyLine = "Someone famous was here. Nobody's sure who." },
            new EuroHome { Key = "londonhouse", Name = "Cheyne House", Land = "london", Where = "London, Chelsea", What = "White townhouse by the river", Price = 5200000, Style = "london", No = 2,
                About = "A white Chelsea terrace with a black door, a brass knocker and four floors of creaking stairs.",
                Buy = "The door knocker sold me.", Night = "A black cab goes by, then nothing...", Morning = "Good morning! The milk's on the step.", Dish = "Cook a shepherd's pie", DishLine = "Fork the top so it goes crisp.", Party = "Host a dinner party · $60", PartyLine = "They stayed for the cheese. And the port." },
            new EuroHome { Key = "edinburghtown", Name = "Heriot House", Land = "edinburgh", Where = "Edinburgh, New Town", What = "Georgian townhouse", Price = 2700000, Style = "london", No = 3,
                About = "Grey stone, tall sash windows and a sweep of stairs under a glass dome. The castle's at the end of the street.",
                Buy = "Aye, go on then.", Night = "Bagpipes, a long way off...", Morning = "Morning! It's dreich out. Stay in bed.", Dish = "Cook mince and tatties", DishLine = "Your granny would approve.", Party = "Host a ceilidh in the drawing room · $60", PartyLine = "Nobody knew the steps. Nobody cared." },
            new EuroHome { Key = "edinburghclose", Name = "Mary's Close", Land = "edinburgh", Where = "Edinburgh, Royal Mile", What = "Flat up a turnpike stair", Price = 740000, Style = "london", No = 4,
                About = "Up a spiral stair older than most countries, with the whole Royal Mile under the window. The cellars go down further than anyone has checked.",
                Buy = "Sold. Is it haunted?", Night = "Was that a footstep?", Morning = "Morning! The kettle was already on. Odd.", Dish = "Cook porridge with salt", DishLine = "Sugar is for tourists.", Party = "Tell ghost stories with friends · $60", PartyLine = "Everybody walked home together." },
            new EuroHome { Key = "lochcastle", Name = "Dunmore Castle", Land = "inverness", Where = "On an island in Loch Ness", What = "Your own castle", Price = 12500000, Style = "london", No = 5,
                About = "Four towers, a wall all round and one bridge to the shore. A cannon in the yard, the loch on every side, and whatever lives in it.",
                Buy = "I'll take the castle.", Night = "The wind goes round the towers...", Morning = "Good morning, my laird.", Dish = "Cook venison and neeps", DishLine = "The kitchen's the size of a flat.", Party = "Give a banquet in the great hall · $60", PartyLine = "The candles burned down to nothing." },
            new EuroHome { Key = "lochcroft", Name = "Taigh na Mara", Land = "inverness", Where = "Loch Ness, on the north shore", What = "Croft cottage on the loch", Price = 380000, Style = "cabin", No = 10,
                About = "Thick white walls, a peat fire and a window right on the water. Keep your camera by the door.",
                Buy = "It's perfect. What's that in the water?", Night = "Rain on the slates...", Morning = "Madainn mhath! There are sheep in the garden.", Dish = "Cook cullen skink", DishLine = "It's soup. It's a very good soup.", Party = "Have the neighbors round the fire · $60", PartyLine = "Three of them have seen her. So they say." },
            new EuroHome { Key = "dublingeorgian", Name = "No. 14 Merrion Square", Land = "dublin", Where = "Dublin, Merrion Square", What = "Brick townhouse with a painted door", Price = 3100000, Style = "london", No = 6,
                About = "Four floors of red brick behind a bright door with a fanlight, on the square where all the poets lived.",
                Buy = "Ah go on, we'll take it.", Night = "Somebody's singing, three streets over...", Morning = "Good morning! It'll clear up later. It won't.", Dish = "Cook a coddle", DishLine = "Sausages, rashers, spuds. Trust it.", Party = "Have the whole street in · $60", PartyLine = "Somebody read a poem. Somebody cried." },
            new EuroHome { Key = "dublinlight", Name = "The Baily Light", Land = "dublin", Where = "Howth, on Dublin Bay", What = "Lighthouse and keeper's cottage", Price = 1450000, Style = "beach", No = 10,
                About = "A white and red lighthouse with the keeper's cottage at its foot, the fishing boats next door and the bay out front.",
                Buy = "Does the light come with it? Grand.", Night = "The light goes round, and round...", Morning = "Morning! Seals on the rocks.", Dish = "Cook fresh crab claws", DishLine = "Garlic butter and a lot of napkins.", Party = "Watch the ships come in with friends · $60", PartyLine = "The ferry blew its horn at you." },
            new EuroHome { Key = "tokyopent", Name = "Sky Mansion", Land = "tokyo", Where = "Tokyo, Shinjuku", What = "Penthouse over the neon", Price = 6800000, Style = "japan", No = 0,
                About = "Dark wood, gray stone and a wall of glass over Shinjuku. At night the whole city blinks at you.",
                Buy = "Kore ni shimasu. We'll take it.", Night = "A million windows go dark, one by one...", Morning = "Ohayō! You can see Mount Fuji today.", Dish = "Cook sukiyaki", DishLine = "Thin beef, sweet broth, a raw egg to dip it in.", Party = "Karaoke with friends · $60", PartyLine = "Nobody can sing. Nobody stopped." },
            new EuroHome { Key = "tokyomachiya", Name = "Yanaka Machiya", Land = "tokyo", Where = "Tokyo, Yanaka", What = "Old wooden townhouse", Price = 980000, Style = "japan", No = 1,
                About = "Paper screens, straw mats and a tiny garden behind, in the one quarter where old Tokyo is still standing.",
                Buy = "Shoes off, we're home.", Night = "Rain on the roof tiles...", Morning = "Ohayō! The neighbor's cat is in the garden again.", Dish = "Cook a hot pot", DishLine = "Everybody eats out of the same pot.", Party = "Have the neighbors in for sake · $60", PartyLine = "Somebody's grandmother won at cards. Every hand." },
            new EuroHome { Key = "fujihouse", Name = "Fujimi House", Land = "hakone", Where = "Hakone, on Lake Ashi", What = "Glass house on the lake", Price = 4600000, Style = "japan", No = 2,
                About = "Glass, dark stone and a deck over the water, with Mount Fuji in every window. Your own jetty, and the foot of the drift road ten minutes away.",
                Buy = "The mountain comes with it, right?", Night = "The lake's gone completely still...", Morning = "Ohayō! No clouds. You can see all of it.", Dish = "Grill trout from the lake", DishLine = "Salt, charcoal, nothing else.", Party = "Dinner on the deck with friends · $60", PartyLine = "Everybody stopped talking when the sun went behind Fuji." },
            new EuroHome { Key = "hakoneryokan", Name = "Cedar House", Land = "hakone", Where = "Hakone, on the old Tokaido", What = "Wooden inn under the cedars", Price = 1250000, Style = "japan", No = 3,
                About = "A farmhouse inn from the days when everybody walked to Kyoto. Paper screens, a sunken hearth and hot water straight out of the hill.",
                Buy = "We'll keep the old beams. All of them.", Night = "Wind in the cedars...", Morning = "Ohayō! The bath's already hot.", Dish = "Cook soba by the hearth", DishLine = "Forty seconds, then ice water.", Party = "Fill the big bath with friends · $60", PartyLine = "Pink faces, cold milk, nobody wanted to go home." },
            new EuroHome { Key = "goudenklok", Name = "Huis de Gouden Klok", Land = "amsterdam", Where = "Amsterdam, on the Herengracht", What = "Merchant's house on the canal", Price = 4300000, Style = "dutch",
                About = "Built by a man who sold pepper. Painted beams, black and white marble in the hall and tall windows over the water.",
                Buy = "Sold! Who's carrying the piano up?", Night = "A bicycle bell, a long way off...", Morning = "Goedemorgen! There's sun on the canal.", Dish = "Cook hutspot", DishLine = "Potatoes, carrots, onions, patience.", Party = "Have the neighbors in for borrel · $60", PartyLine = "They said one drink. It's one in the morning." },
            new EuroHome { Key = "amshouseboat", Name = "Ark Wilhelmina", Land = "amsterdam", Where = "Amsterdam, on the Prinsengracht", What = "Houseboat", Price = 720000, Style = "dutch", No = 1,
                About = "Seventeen meters of home on the Prinsengracht: ducks at the kitchen window and the bells of the Westerkerk every quarter of an hour.",
                Buy = "Permission to come aboard?", Night = "The boat rocks when a barge goes by...", Morning = "Goedemorgen! A swan wants breakfast.", Dish = "Cook pea soup", DishLine = "Done when the spoon stands up.", Party = "Dinner on the roof with friends · $60", PartyLine = "Every tour boat waved. You waved back." },
            new EuroHome { Key = "amsloft", Name = "Pakhuis Willem", Land = "amsterdam", Where = "Amsterdam, Plantage", What = "Warehouse loft", Price = 1650000, Style = "dutch", No = 2,
                About = "Spices and coffee used to be hoisted in where your sofa stands. Heavy beams, brick walls, the harbor at the end of the street.",
                Buy = "It still smells of cinnamon. I'll take it.", Night = "Ships' horns, out on the IJ...", Morning = "Goedemorgen! The ferry's already full of bikes.", Dish = "Cook satay", DishLine = "Peanut sauce goes on everything.", Party = "House party under the beams · $60", PartyLine = "Someone tried the hoist. Never again." },
            new EuroHome { Key = "horta", Name = "Maison Solveig", Land = "brussels", Where = "Brussels, near the Cinquantenaire", What = "Art nouveau townhouse", Price = 3900000, Style = "belgian", No = 0,
                About = "Not one straight line in the place. The banister grows up the stairs like a vine and the skylight turns the whole hall gold at noon.",
                Buy = "It's like moving into a flower. Yes!", Night = "Rain on the skylight...", Morning = "Bonjour! The whole hall is gold.", Dish = "Cook carbonade", DishLine = "Beef, brown beer, three hours, no peeking.", Party = "Give a dinner with friends · $60", PartyLine = "Two languages, one table, four desserts." },
            new EuroHome { Key = "brusloft", Name = "Loft Dansaert", Land = "brussels", Where = "Brussels, Dansaert", What = "Loft in an old print shop", Price = 1450000, Style = "belgian", No = 1,
                About = "Comic books were printed here for sixty years. Iron columns, brick walls, and somewhere behind the plaster a whole page of a story nobody finished.",
                Buy = "Bring in the drawing table.", Night = "Somebody's playing accordion downstairs...", Morning = "Bonjour! Waffles? It's practically the law.", Dish = "Bake waffles", DishLine = "The first one's for the cook.", Party = "House party in the print shop · $60", PartyLine = "Everybody drew on the wall. It stays." },
            new EuroHome { Key = "swancastle", Name = "Kasteel Minnewater", Land = "bruges", Where = "Bruges, on the Lake of Love", What = "Little castle on the lake", Price = 6800000, Style = "belgian", No = 2,
                About = "Three towers, a big fireplace and twenty-six swans who think the place is theirs. The town keeps the birds. The rest is yours.",
                Buy = "Do the swans know?", Night = "Something white drifts past the window...", Morning = "Goeiemorgen! The swans are on the doorstep. Again.", Dish = "Cook rabbit with prunes", DishLine = "Low heat, dark beer.", Party = "Have the whole town in the tower · $60", PartyLine = "They were still singing when the bells struck three." },
            new EuroHome { Key = "groenerei", Name = "Huis aan het Water", Land = "bruges", Where = "Bruges, on the Groenerei", What = "Stepped-gable house on the canal", Price = 1950000, Style = "belgian", No = 3,
                About = "Built in 1562, straight-ish ever since. The kitchen window opens right over the canal and every tour boat takes a picture of it.",
                Buy = "Wave at the boats. Got it.", Night = "Forty-seven bells, one after the other...", Morning = "Goeiemorgen! First boat's at ten. Get dressed.", Dish = "Steam mussels", DishLine = "White wine, celery, one big pot.", Party = "Dinner by the water with friends · $60", PartyLine = "Someone threw a chip. The swans told each other." },
            new EuroHome { Key = "quellin", Name = "Huis Quellin", Land = "antwerp", Where = "Antwerp, by the diamond streets", What = "Diamond merchant's house", Price = 5200000, Style = "belgian", No = 4,
                About = "Gilded leather, a walnut library and a very thick door in the cellar. The man who built it never told anyone what was behind it.",
                Buy = "And the key to the cellar?", Night = "The guards change over at two...", Morning = "Goeiemorgen! The safe's still shut.", Dish = "Cook beef stew with fries", DishLine = "The fries go in twice.", Party = "Have the dealers over for cards · $60", PartyLine = "One of them paid with a stone. A small one. Still." },
            new EuroHome { Key = "felixloft", Name = "Pakhuis Felix", Land = "antwerp", Where = "Antwerp, Eilandje", What = "Loft on the old docks", Price = 1850000, Style = "belgian", No = 5,
                About = "Coffee, tobacco and grain came off the ships and up into your living room. Now it's masts out of one window and the red museum out of the other.",
                Buy = "I can smell the sea. And coffee. Sold.", Night = "Halyards tapping on the masts...", Morning = "Goeiemorgen! A ship as big as a street just left.", Dish = "Fry sole in butter", DishLine = "That's it. That's the recipe.", Party = "Party on the dock with friends · $60", PartyLine = "The harbor police came by. They stayed." },
            new EuroHome { Key = "kreuzloft", Name = "Fabrik 36", Land = "berlin", Where = "Berlin, Kreuzberg", What = "Loft in an old button factory", Price = 2100000, Style = "german", No = 0,
                About = "Six hundred square meters where they used to make coat buttons. You still find them between the floorboards. The freight lift takes a car.",
                Buy = "The echo is included? Then yes.", Night = "Bass, somewhere under the river...", Morning = "Morgen! Found another button.", Dish = "Fry potato pancakes", DishLine = "Applesauce on half, salmon on the other half.", Party = "Throw a yard party · $60", PartyLine = "Somebody brought a sofa. Nobody took it home." },
            new EuroHome { Key = "berlinaltbau", Name = "Gräfenhof", Land = "berlin", Where = "Berlin, Mitte", What = "Grand flat with a stucco ceiling", Price = 3400000, Style = "german", No = 1,
                About = "Four meters to the ceiling, double doors all the way through, a tiled stove in the corner. In 1920 a countess lived here. In 1980, eleven students.",
                Buy = "Which student owned the piano?", Night = "The stove ticks as it cools...", Morning = "Morgen! Coffee's on, the lindens are out.", Dish = "Roll beef roulades", DishLine = "Mustard, bacon, a pickle. Tie it tight.", Party = "Have the whole house up · $60", PartyLine = "Eleven of them say they used to live here." },
            new EuroHome { Key = "speicherloft", Name = "Block W", Land = "hamburg", Where = "Hamburg, Speicherstadt", What = "Loft in a canal warehouse", Price = 4600000, Style = "german", No = 2,
                About = "Coffee came in by barge and went up on the hook outside your window for a hundred years. On damp days you can still smell it. The hook works.",
                Buy = "The hook works? Sold.", Night = "Water slapping on brick, a ship's horn far off...", Morning = "Moin! Tide's in, it's right under the window.", Dish = "Cook labskaus", DishLine = "Beef, beet, potato, a fried egg on top. Don't look. Eat.", Party = "Invite the whole canal · $60", PartyLine = "Half of them came by boat." },
            new EuroHome { Key = "alstervilla", Name = "Haus Alsterblick", Land = "hamburg", Where = "Hamburg, on the outer Alster", What = "White villa on the lake", Price = 9800000, Style = "german", No = 3,
                About = "A shipowner built it so he could watch his own sails from bed. The garden runs down to the water. In Hamburg nobody asks what it cost, which is how you know.",
                Buy = "I won't say what it cost either.", Night = "Halyards ticking out on the lake...", Morning = "Moin! The rowers are out already.", Dish = "Fry plaice with bacon", DishLine = "Butter first, then the bacon, then the fish. Patience.", Party = "Give a garden party · $60", PartyLine = "A swan came. It wasn't invited. It stayed." },
            new EuroHome { Key = "seefeldflat", Name = "Haus zum Napf", Land = "zurich", Where = "Zurich, on the Limmatquai", What = "Guild-house flat over the river", Price = 5800000, Style = "swiss", No = 0,
                About = "The bakers' guild kept its flour up here for three hundred years, and on warm days you'd swear you can still smell it. The river goes by under the windows, clean enough to drink.",
                Buy = "Do I have to join the guild?", Night = "The river, and two church clocks that don't agree...", Morning = "Grüezi! Seven o'clock. All the bells, at once.", Dish = "Fry a rösti", DishLine = "Don't touch it. Don't. Now turn it.", Party = "Give a fondue night · $60", PartyLine = "Three forks went missing in the pot. So did a watch." },
            new EuroHome { Key = "goldvilla", Name = "Villa Goldküste", Land = "zurich", Where = "Zurich, on the sunny side of the lake", What = "Villa with the evening sun", Price = 16500000, Style = "swiss", No = 1,
                About = "This shore gets the evening sun and the lowest taxes, and nobody can remember which came first. The last owner paid cash, which arrived in a cheese van.",
                Buy = "Do you take a cheese van?", Night = "Water against the landing...", Morning = "Grüezi! The first steamer's going by.", Dish = "Pan-fry perch from the lake", DishLine = "Flour, butter, almonds. It was swimming an hour ago.", Party = "Give a quiet reception · $60", PartyLine = "Nobody said what they do. Everybody understood." },
            new EuroHome { Key = "ringpalais", Name = "Palais Morgenstern", Land = "vienna", Where = "Vienna, on the Ringstrasse", What = "First floor of a palace on the Ring", Price = 11800000, Style = "austrian", No = 0,
                About = "The count lost it at cards, won it back, and lost it again in one night. The ballroom floor still has the marks of the piano they rolled out in a hurry.",
                Buy = "I don't play cards. Sold.", Night = "The last tram, and hooves on the cobbles...", Morning = "Servus! Somebody's practising scales across the yard.", Dish = "Cook goulash", DishLine = "As much onion as beef. Yes, really. Now wait three hours.", Party = "Give a house ball · $60", PartyLine = "They danced until the neighbors came. Then the neighbors danced." },
            new EuroHome { Key = "hietzingvilla", Name = "Villa Paradiesgasse", Land = "vienna", Where = "Vienna, by the palace wall", What = "Yellow villa next to Schönbrunn", Price = 7400000, Style = "austrian", No = 1,
                About = "The emperor's gardener lived here, and there's a small green door in the wall that he never told anybody about. You can hear the zoo at breakfast.",
                Buy = "Does the green door still open?", Night = "An owl, and very far away, a lion...", Morning = "Servus! That was the elephant. You get used to it.", Dish = "Bake a strudel", DishLine = "Pull the dough until you can read a love letter through it.", Party = "Give a garden party · $60", PartyLine = "One of the peacocks from next door gave a speech." },
            new EuroHome { Key = "weingut", Name = "Weinhof Prillinger", Land = "vienna", Where = "Vienna, in the wine village", What = "Vintner's house under the vineyards", Price = 3600000, Style = "austrian", No = 2,
                About = "Two hundred years of wine have soaked into the cellar walls, and the cellar goes a lot further into the hill than it says on the plan. The last tram stops at the gate.",
                Buy = "How far does the cellar go?", Night = "Crickets, and somebody singing down the lane...", Morning = "Servus! There's mist in the vines.", Dish = "Roast pork with dumplings", DishLine = "Score the skin, salt it, and don't open that oven.", Party = "Hang out the green branch · $60", PartyLine = "They sang about dying. Everybody was very happy." },
            new EuroHome { Key = "getreideflat", Name = "Haus zum Goldenen Horn", Land = "salzburg", Where = "Salzburg, under the iron signs", What = "Attic over the lane of iron signs", Price = 2900000, Style = "austrian", No = 3,
                About = "Six floors of crooked stairs, and a piano on the fourth that was too big to get out again in 1788. Three houses down, a small boy was already writing symphonies.",
                Buy = "The piano stays? Then I'll take it.", Night = "Eleven bells, none of them quite agreeing...", Morning = "Servus! It's raining. It's Salzburg. That's how it's done.", Dish = "Fry pancakes for the soup", DishLine = "Thin as paper, cut in ribbons, straight into the broth.", Party = "Give a house concert · $60", PartyLine = "The neighbor played the spoons. In four-part harmony." },
            new EuroHome { Key = "weiherschloss", Name = "Schloss Weiher", Land = "salzburg", Where = "Salzburg, on the pond below the mountain", What = "Rococo palace on its own lake", Price = 24500000, Style = "austrian", No = 4,
                About = "An archbishop built it and only his heart stayed here, in a silver box in the chapel. The stone sea horses have been about to jump in for three hundred years.",
                Buy = "Do the sea horses come with it?", Night = "Frogs, and the mountain upside down in the water...", Morning = "Good morning! The swans are waiting. They're not patient.", Dish = "Whip up three peaks of sweet soufflé", DishLine = "Egg white, sugar, and don't you dare open the oven.", Party = "Give a lakeside ball · $60", PartyLine = "Somebody sang on the terrace. Seven children joined in." },
            new EuroHome { Key = "gaisberghof", Name = "Gaisberghof", Land = "salzburg", Where = "Salzburg, on top of the Gaisberg", What = "Farmhouse above the clouds", Price = 4700000, Style = "austrian", No = 5,
                About = "In November the whole city drowns in fog and this place sits in the sun like an island. The farmer flew paragliders off the end of the meadow until his knees gave out.",
                Buy = "Who feeds the cows?", Night = "A whole city of lights, far down...", Morning = "Servus! There's a sea of clouds, and you live on the beach.", Dish = "Make cheese dumplings", DishLine = "Old cheese, older bread, and a very hot pan.", Party = "Light a midsummer fire · $60", PartyLine = "Fires on every mountain, one after the other. Ours was the biggest." },
            new EuroHome { Key = "quarry", Name = "La Pedrera, fourth floor", Land = "barcelona", Where = "Barcelona, on Passeig de Gràcia", What = "Apartment without a straight wall in it", Price = 9800000, Style = "spanish", No = 0,
                About = "The first owner asked the architect where to put the piano. He told her to learn the violin. Every wall leans, every door handle fits your hand, and there are warriors on the roof.",
                Buy = "I'll learn the violin.", Night = "The iron balconies cool down, tick by tick...", Morning = "Bon dia! The sun's coming round the wavy side.", Dish = "Cook fideuà", DishLine = "It's paella that never got over noodles.", Party = "Have the building up · $60", PartyLine = "The lady from the second floor danced with a chimney." },
            new EuroHome { Key = "drac", Name = "Vil·la del Drac", Land = "barcelona", Where = "Barcelona, below the mosaic park", What = "Tiled villa behind an iron dragon", Price = 14500000, Style = "spanish", No = 1,
                About = "Green and white tiles like a chessboard that got out of hand, marigolds on every one of them, and a gate with a real dragon on it. When it opens, it moves its foot. They took it out of the plans twice. He put it back.",
                Buy = "Does the dragon come with keys?", Night = "Crickets, and the whole city glittering down to the sea...", Morning = "Bon dia! Somebody's parrot is in your palm tree.", Dish = "Grill calçots over a fire", DishLine = "Long onions, black outside, sweet inside. Wear a bib.", Party = "Light the garden · $60", PartyLine = "They ate two hundred onions. Standing up, like you should." },
            new EuroHome { Key = "pescador", Name = "Àtic del Pescador", Land = "barcelona", Where = "Barcelona, La Barceloneta", What = "Fisherman's attic, one street from the beach", Price = 2900000, Style = "spanish", No = 2,
                About = "Thirty square meters for a family of nine, once. Now it's three of those knocked together with a roof on top, and you can still smell the nets when it rains.",
                Buy = "I like the smell.", Night = "Somebody downstairs is singing to a dog...", Morning = "Bon dia! The sheets are up across the street, like sails.", Dish = "Fry little fish in flour", DishLine = "Heads on. Eyes too. Don't be a baby.", Party = "Carry a table to the roof · $60", PartyLine = "The whole street brought its own chair." },
            new EuroHome { Key = "atico", Name = "El Ático", Land = "madrid", Where = "Madrid, where Gran Vía begins", What = "Penthouse under a gold-ribbed dome", Price = 18500000, Style = "spanish", No = 3,
                About = "The city's most photographed corner, and you're the one leaning on the rail in the photo. A bullfighter lost it at cards in 1932. The man who won it never told him he'd cheated.",
                Buy = "Shuffle the deck.", Night = "Taxis hum round the fountain like bees round a jar...", Morning = "¡Buenos días! The street sweepers are singing again.", Dish = "Flip a tortilla", DishLine = "Potatoes, eggs, and onion. If you say no onion, people move away from you.", Party = "Open the roof · $60", PartyLine = "Nobody ate till eleven. Nobody left till six." },
            new EuroHome { Key = "palacete", Name = "Palacete de Salamanca", Land = "madrid", Where = "Madrid, Barrio de Salamanca", What = "Townhouse with a carriage gate", Price = 26000000, Style = "spanish", No = 4,
                About = "Three floors, one marquesa, and a staircase she had moved half a meter to the left because of a dream. The carriage gate still opens. What's under it has four wheels now, and a lot more horses.",
                Buy = "Was she right about the stairs?", Night = "Somewhere a nightwatchman jingles his keys, for old times...", Morning = "¡Buenos días! The baker left three loaves and a bill.", Dish = "Simmer a cocido", DishLine = "Chickpeas, three meats, four hours. Then bed.", Party = "Light the ballroom · $60", PartyLine = "Two ministers and a goalkeeper did the limbo." },
            new EuroHome { Key = "corrala", Name = "La Corrala", Land = "madrid", Where = "Madrid, La Latina", What = "Gallery flat round a courtyard", Price = 1650000, Style = "spanish", No = 5,
                About = "Wooden galleries on four sides and one well in the middle. Everybody hears everything. Nobody's ever told the police one word of it.",
                Buy = "I'll keep my voice down.", Night = "Eleven radios, one football match...", Morning = "¡Buenos días! Somebody's hung your shirt out for you.", Dish = "Fry churros", DishLine = "Mind the oil. No, really mind the oil.", Party = "Fill the courtyard · $60", PartyLine = "The eighty-year-olds went last, as usual." },
            new EuroHome { Key = "azulejo", Name = "Casa del Azulejo", Land = "seville", Where = "Seville, Santa Cruz", What = "Tiled palace with an orange tree in the hall", Price = 12500000, Style = "spanish", No = 6,
                About = "Nine thousand tiles and no two the same, because the man who painted them drank. The orange tree came with the plot. They built the house round it and apologized.",
                Buy = "Does the tree get a vote?", Night = "The bells give up at midnight. The jasmine doesn't...", Morning = "¡Buenos días! Forty degrees by lunch. Shut the shutters.", Dish = "Blend a gazpacho", DishLine = "Tomato, bread, oil, vinegar. Cold enough to hurt.", Party = "Light the patio · $60", PartyLine = "Somebody's grandmother danced on the well." },
            new EuroHome { Key = "corral", Name = "El Corral", Land = "seville", Where = "Seville, Triana", What = "Potter's yard full of geraniums", Price = 1450000, Style = "spanish", No = 7,
                About = "Eleven families shared one kiln, one tap, and one guitar. The kiln's a wine cellar now. The guitar's still in tune, and nobody'll tell you who tunes it.",
                Buy = "I'd like to keep the guitar.", Night = "Two doors down, somebody's learning to clap...", Morning = "¡Buenos días! The geraniums have been watered. Not by you.", Dish = "Fry little fish in a paper cone", DishLine = "Hot oil, cold beer, fast fingers.", Party = "Fill the yard · $60", PartyLine = "The neighbors came down with their own chairs and stayed till Tuesday." },
            new EuroHome { Key = "cortijo", Name = "El Cortijo", Land = "seville", Where = "Seville, out among the olives", What = "White farmhouse on its own hill", Price = 9800000, Style = "spanish", No = 8,
                About = "Four white walls round a well, and olive trees to the horizon. They were planted by a man who knew he'd never taste the oil. He did it anyway.",
                Buy = "I'll keep planting them.", Night = "Crickets, a dog, another dog...", Morning = "¡Buenos días! The swallows are back in the arch.", Dish = "Press your own oil", DishLine = "Green, bitter, and it bites the back of your throat. That's how you know.", Party = "Fires in the courtyard · $60", PartyLine = "Three horses came. Nobody'd invited three horses." },
            new EuroHome { Key = "daltvila", Name = "Casa de la Lluna", Land = "ibiza", Where = "Ibiza, inside the walls of Dalt Vila", What = "White townhouse with a roof for watching boats", Price = 6400000, Style = "spanish", No = 9,
                About = "The walls are a meter thick, because in 1554 that was the alarm system. From the roof you can count every mast in the harbor. The last owner did, nightly, and wrote it down.",
                Buy = "I'll need his notebook.", Night = "The harbor, turning itself down slowly...", Morning = "Bon dia! There's a cat on the bed. It lives here. You're new.", Dish = "Bake flaó", DishLine = "Goat cheese and mint, in a cake. Trust somebody's grandmother.", Party = "Lanterns on the roof · $60", PartyLine = "Nobody had shoes on by the end, and nobody could say when that started." },
            new EuroHome { Key = "cantanit", Name = "Can Tanit", Land = "ibiza", Where = "Ibiza, among the almonds", What = "Farmhouse of white cubes with a pool", Price = 11800000, Style = "spanish", No = 10,
                About = "Three hundred years old and never once drawn on paper. Every time somebody got married, they added a cube. It faces south, the way the goddess likes it.",
                Buy = "Room for another cube?", Night = "Crickets, and a bass line eleven kilometers off...", Morning = "Bon dia! The almonds are out. Nobody's working today.", Dish = "Stew bullit de peix", DishLine = "First the fish. Then the rice in what the fish left behind.", Party = "Long table under the vines · $60", PartyLine = "Two people from it are getting married. They met at the olives." },
            new EuroHome { Key = "botafoc", Name = "Àtic Botafoc", Land = "ibiza", Where = "Ibiza, on the marina", What = "Penthouse over the yachts", Price = 15600000, Style = "spanish", No = 11,
                About = "Glass on three sides and Dalt Vila lit up on the fourth. The yachts below cost more than the building. The building doesn't mind. It isn't going anywhere.",
                Buy = "Does the view come furnished?", Night = "Rigging, tapping on forty masts...", Morning = "Bon dia! It's two in the afternoon. That's morning here.", Dish = "Grill red prawns", DishLine = "Coarse salt, two minutes, no talking.", Party = "One more record · $60", PartyLine = "It wasn't one more record." },
            new EuroHome { Key = "alfama", Name = "Casa da Saudade", Land = "lisbon", Where = "Lisbon, at the bottom of Alfama", What = "Crooked white house on the square with the garlands", Price = 1850000, Style = "portuguese", No = 0,
                About = "It leans a little to the left since 1755. The whole street does. The neighbor opposite can pass you the salt without getting up.",
                Buy = "I'll lean with it.", Night = "Somebody's singing about somebody who left...", Morning = "Bom dia! The fish lady's here. She's been here since six, loudly.", Dish = "Grill sardines out the window", DishLine = "Everyone's washing will smell of it. Theirs did too, last week.", Party = "Garlands out · $60", PartyLine = "The whole square brought chairs. Nobody'd been told there was a party." },
            new EuroHome { Key = "chiado", Name = "Rua Garrett 28", Land = "lisbon", Where = "Lisbon, Chiado", What = "Poet's floor with painted ceilings", Price = 6900000, Style = "portuguese", No = 1,
                About = "Two poets, a spy and an opera singer have lived here, once all at the same time. The ceilings have cherubs. One of them's winking.",
                Buy = "Which room was the spy's?", Night = "The last 28 goes by, all brakes...", Morning = "Bom dia! There's a queue under your window. It's for the coffee.", Dish = "Bake cod with cream", DishLine = "Soak it two days. You did soak it two days?", Party = "Readings, then dancing · $60", PartyLine = "Nobody read anything. A chair was eloquent for a while." },
            new EuroHome { Key = "ondas", Name = "Casa das Ondas", Land = "lisbon", Where = "Nazaré, on the beach road", What = "Surfer's house with a board rack in the hall", Price = 3200000, Style = "portuguese", No = 2,
                About = "In November the glasses walk across the shelf by themselves. That's a thirty-footer. When the whole shelf moves, wake up the tow crew.",
                Buy = "I'll put a lip on that shelf.", Night = "Boom... and a long hiss... and boom...", Morning = "Bom dia! It's glassy out there. Eat something first.", Dish = "Stir a pot of caldeirada", DishLine = "Whatever the boat had. In layers. Don't stir. All right, once.", Party = "Fire on the sand · $60", PartyLine = "Every story got two meters taller by midnight." },
            new EuroHome { Key = "ribeira", Name = "Casa da Ribeira", Land = "porto", Where = "Porto, on the riverside square", What = "Five floors, one room wide, washing included", Price = 2100000, Style = "portuguese", No = 3,
                About = "So narrow the wardrobe came in through the window in 1911 and has been there since. From the top you can hear three accordions at once.",
                Buy = "The wardrobe stays, then.", Night = "Somebody jumps off the bridge. Somebody claps...", Morning = "Bom dia, carago! The lady across the way has your shirt. It blew.", Dish = "Build a francesinha", DishLine = "Lay it down gently. You'll be doing the same yourself after.", Party = "Paper balloons out · $60", PartyLine = "One landed in Gaia. They sent it back with a bottle." },
            new EuroHome { Key = "quinta", Name = "Quinta do Rabelo", Land = "porto", Where = "The Douro valley, at the top of the terraces", What = "White manor with its own vineyard and chapel", Price = 14800000, Style = "portuguese", No = 4,
                About = "Nine months of winter and three of hell, they say up here. The vines like it. Every wall on the hill was stacked by hand, and one of them has a name scratched in it: Rosa, 1788.",
                Buy = "I'll look after Rosa's wall.", Night = "Crickets, and somewhere below, the river turning over...", Morning = "Bom dia! There's mist in the valley. Only the hilltops are up yet.", Dish = "Roast kid with potatoes", DishLine = "In the bread oven. Four hours. Go and look at something.", Party = "Lanterns in the vines · $60", PartyLine = "The whole valley walked up. It took them an hour and they were thirsty." },
            new EuroHome { Key = "foz", Name = "Vila do Molhe", Land = "porto", Where = "Foz, on the ocean road", What = "Tiled seaside villa facing the breakers", Price = 5400000, Style = "portuguese", No = 5,
                About = "Built by a man who made a fortune in Brazil and wanted the neighbors to know. The tiles are green. All of them. Inside as well.",
                Buy = "I've grown to like the green.", Night = "The foghorn, then the waves, then the foghorn...", Morning = "Bom dia! There's salt on the windows. There's always salt on the windows.", Dish = "Grill a robalo", DishLine = "The man on the mole caught it. He'd like you to know how big it was.", Party = "Records on the terrace · $60", PartyLine = "A wave joined in around one. Nobody minded." },
            new EuroHome { Key = "kollen", Name = "Fjelltun", Land = "oslo", Where = "Holmenkollen, next to the jump", What = "Log house on the hilltop with a grass roof", Price = 8600000, Style = "norwegian", No = 0,
                About = "Black logs, a white stove as tall as a man, and grass on the roof that a goat keeps short. The goat isn't yours. The goat isn't anybody's.",
                Buy = "The goat and I have an understanding.", Night = "Snow sliding off the spruces, one tree at a time...", Morning = "God morgen! The whole fjord's down there under a blanket.", Dish = "Boil a farikål", DishLine = "Three hours. Don't lift the lid. Don't.", Party = "Fire in the yard · $60", PartyLine = "Everyone skied over. Two of them are still looking for the road." },
            new EuroHome { Key = "tjuvholmen", Name = "Bryggekanten 7", Land = "oslo", Where = "Oslo, on the quay at Aker Brygge", What = "Glass penthouse with a ladder into the fjord", Price = 17500000, Style = "norwegian", No = 1,
                About = "This is where they used to hang thieves, and now it costs two hundred thousand a square meter, so opinions differ on whether anything's changed.",
                Buy = "I'll watch my pockets.", Night = "Masts clinking, and a sauna laughing somewhere on the water...", Morning = "God morgen! Somebody's swimming. It's January. They look happy.", Dish = "Peel shrimp for six", DishLine = "White bread, lemon, mayonnaise. There's no recipe. There's only patience.", Party = "Candles on the balcony · $60", PartyLine = "They all brought the same bottle. Somebody at the shop's having a good night." },
            new EuroHome { Key = "lokka", Name = "Thorvald Meyers gate 41", Land = "oslo", Where = "Oslo, Grünerløkka", What = "Factory girl's flat, now with better coffee", Price = 3900000, Style = "norwegian", No = 2,
                About = "In 1890 eleven people lived here and worked at the sail mill. There's a pencil line on the doorframe for each child. The shortest one says Alma.",
                Buy = "Alma's line stays.", Night = "The last tram, a bicycle bell, and then nothing at all...", Morning = "God morgen! The bakery downstairs says it's ready when you are.", Dish = "Bake skoleboller", DishLine = "A thumb in the middle, then the custard. Then eat the crooked ones.", Party = "Records and candles · $60", PartyLine = "Shoes in a pile by the door, up to the handle. That's a good one." },
            new EuroHome { Key = "hbryggen", Name = "Svensgården", Land = "bergen", Where = "Bergen, in the crooked row at Bryggen", What = "Merchant's loft of tarred timber over the harbor", Price = 7400000, Style = "norwegian", No = 3,
                About = "Nothing in it is level. Put a marble down by the door and it'll be under the bed by morning. It has smelled of dried fish since 1702 and at some point you stop minding.",
                Buy = "I'll nail the table down.", Night = "Rain on the boards, and the whole house creaking like a ship...", Morning = "God morgen! It's raining. It's Bergen. Those are the same sentence.", Dish = "Make Bergen fish soup", DishLine = "Coalfish, cream, a little vinegar, a little sugar. Someone's grandmother is watching. Do it properly.", Party = "Candles and a fiddle · $60", PartyLine = "Everybody danced downhill." },
            new EuroHome { Key = "nordnes", Name = "Nordnesgaten 38", Land = "bergen", Where = "Bergen, Nordnes, between the harbor and the sea", What = "White wooden sea captain's house", Price = 5600000, Style = "norwegian", No = 4,
                About = "Two china dogs in the window. When the captain was home they looked in. When he was away they looked out. The neighbors could read them perfectly well.",
                Buy = "Which way do they face now?", Night = "Fog out there, and one ship asking another where it is...", Morning = "God morgen! The penguins are up. You can hear them from the kitchen.", Dish = "Fry fishcakes", DishLine = "Haddock, milk, nutmeg. They should bounce. Not high.", Party = "Coffee and seven kinds of cake · $60", PartyLine = "Seven kinds. Someone counted. Someone always counts." },
            new EuroHome { Key = "undredal", Name = "Fjordbu", Land = "bergen", Where = "Undredal, under the Tongue", What = "Red farmhouse on the fjord with goats for neighbors", Price = 3100000, Style = "norwegian", No = 5,
                About = "In winter the mountain keeps the sun for itself until the ninth of February. On that day the whole village eats buns outside, in coats, looking up.",
                Buy = "I'll bring the buns.", Night = "A waterfall, and somewhere up the hill a bell on a goat...", Morning = "God morgen! There's a goat on the porch. She has a phone number. Nobody answers.", Dish = "Cook brown cheese stew", DishLine = "Reindeer, juniper, and a slice of the goat's own opinion.", Party = "Bonfire on the shore · $60", PartyLine = "Somebody came by parachute. They'd brought wine." },
            new EuroHome { Key = "hkruununhaka", Name = "Kruununhaka 4", Land = "helsinki", Where = "Helsinki, one street behind the cathedral", What = "Senator's flat with tiled stoves and high white doors", Price = 9200000, Style = "finnish", No = 0,
                About = "Six rooms in a row, so that from the front door you can see a person coming for a very long time. Finns consider this a luxury.",
                Buy = "I'll sit at the far end.", Night = "The cathedral's bell, and then a silence with good manners...", Morning = "Hyvää huomenta! The light's coming in through six rooms, one after the other.", Dish = "Bake an oven pancake", DishLine = "One tray, one hour, strawberry jam. It stands up in the oven like it has something to say.", Party = "A dinner where nobody interrupts · $60", PartyLine = "The best silence you've ever heard. Everyone stayed until three." },
            new EuroHome { Key = "heira", Name = "Eirankatu 7", Land = "helsinki", Where = "Helsinki, Eira, two streets from the sea", What = "Jugend tower flat with a round room", Price = 7800000, Style = "finnish", No = 1,
                About = "Built in 1908 by an architect who disliked corners. The round room fits one chair, one lamp and one person who's reading.",
                Buy = "I'll be that person.", Night = "Foghorn. The big ferry to Stockholm, turning round very slowly...", Morning = "Huomenta! Someone's already swum. You can tell by the wet footprints down the street.", Dish = "Make salmon soup", DishLine = "Don't boil it. Look at it warmly.", Party = "Crayfish and paper hats · $60", PartyLine = "There was singing. There was a song for each crayfish." },
            new EuroHome { Key = "hmokki", Name = "Nuuksion mökki", Land = "helsinki", Where = "Nuuksio, on the lake", What = "Red cottage with a sauna on the water", Price = 2400000, Style = "finnish", No = 2,
                About = "The nearest neighbor's eleven hundred meters away, and he's thinking of moving, because it's getting crowded.",
                Buy = "I'll wave from here.", Night = "A loon out on the lake. Or two loons. Or the same one, regretting it...", Morning = "Huomenta! Mist on the water, coffee on the step, nobody anywhere.", Dish = "Smoke a perch", DishLine = "Alder chips, a tin box, twenty minutes. Don't open it. Don't. You opened it.", Party = "Midsummer bonfire · $60", PartyLine = "The sun went down, thought about it, and came back up." },
            new EuroHome { Key = "hlaugavegur", Name = "Laugavegur 28", Land = "reykjavik", Where = "Reykjavik, on the shopping street", What = "Red iron house with the bedroom up in the gable", Price = 6400000, Style = "icelandic", No = 0,
                About = "Corrugated iron on the outside, wood and books on the inside. In a storm the whole house hums one note, and it's a good one.",
                Buy = "I'll learn the note.", Night = "Friday. The whole town's walking past, slowly, singing...", Morning = "Góðan daginn! It's still dark. It's ten thirty. Coffee.", Dish = "Make lamb soup", DishLine = "Turnip, lamb, patience. It's better tomorrow. It never gets to tomorrow.", Party = "A book launch for a friend's cousin · $60", PartyLine = "One in ten people here publishes a book. Nine of them came, and the tenth read." },
            new EuroHome { Key = "hgrotta", Name = "Grótta", Land = "reykjavik", Where = "Reykjavik, out by the lighthouse", What = "The keeper's house, with grass on the roof", Price = 7900000, Style = "icelandic", No = 1,
                About = "At high tide it used to be an island. The eider ducks were here first and they'd like you to remember it.",
                Buy = "I'll ask the ducks.", Night = "The light comes round. And round. You breathe along with it...", Morning = "Góðan daginn! There's a seal on the slipway, looking disappointed in you.", Dish = "Boil a haddock", DishLine = "Potatoes, butter, nothing else. It's Monday. Monday's haddock.", Party = "Northern lights on the roof · $60", PartyLine = "Everybody lay down in the grass up there and forgot to talk." },
            new EuroHome { Key = "hsveit", Name = "Sveitabær", Land = "reykjavik", Where = "Out of town, between the geysers and the sea", What = "Turf farm with three gables", Price = 3600000, Style = "icelandic", No = 2,
                About = "Three houses holding hands under one blanket of grass. A hot spring runs under the kitchen floor. The heating bill's a thank-you card.",
                Buy = "I'll cut the roof in July.", Night = "Wind in the roof. The roof's a meadow, so it sounds like one...", Morning = "Góðan daginn! A sheep's on the bedroom. Not in. On.", Dish = "Bake bread in the ground", DishLine = "Dig a hole, wait a day. The oven's been on for nine thousand years.", Party = "Þorrablót, with everything on the table · $60", PartyLine = "There was a face on a plate. By midnight everyone was friends with it." },
            new EuroHome { Key = "hplaka", Name = "Mnisikleous 9", Land = "athens", Where = "Athens, in Plaka", What = "Old townhouse with a courtyard and a lemon tree", Price = 5200000, Style = "greek", No = 0,
                About = "Painted ceilings, a well in the yard that nobody's found the bottom of, and the Acropolis in the bathroom window.",
                Buy = "I'll take the one with the view from the bath.", Night = "A bouzouki two streets off. They're lit up there. Everything's gold...", Morning = "Καλημέρα! The swallows have been at it since five. So has the baker.", Dish = "Make stuffed tomatoes", DishLine = "Rice, mint, patience and a lot of oil. Then more oil.", Party = "Name day, open door · $60", PartyLine = "Forty people came. You knew six. By the end you'd kissed all of them twice." },
            new EuroHome { Key = "hanafi", Name = "Anafiotika", Land = "athens", Where = "Athens, under the rock", What = "White island cube with a blue door", Price = 2900000, Style = "greek", No = 1,
                About = "Built in one night in 1847, because then nobody was allowed to knock it down. The cat isn't included. The cat includes you.",
                Buy = "I'll feed the cat.", Night = "It smells of jasmine and whitewash. The rock's still warm from the day...", Morning = "Καλημέρα! There's a tourist asleep on your step. And two cats on the tourist.", Dish = "Make Greek salad on the step", DishLine = "Knife, board, tomatoes off the wall. The bread does the washing up.", Party = "Guitars on the steps · $60", PartyLine = "The whole lane came out and sat down. Somebody's grandmother won the singing." },
            new EuroHome { Key = "hvoula", Name = "Villa Thetis", Land = "athens", Where = "Athens, on the Riviera", What = "White beach villa with a pool above the sea", Price = 14800000, Style = "greek", No = 2,
                About = "The last owner was in shipping. That's all anyone will say. He left the pool on and a boat key in the fridge.",
                Buy = "I'm in shipping now too.", Night = "The sea breathes in, the sea breathes out. A ferry goes by like a lit-up street...", Morning = "Καλημέρα! Swim first. Coffee second. The rest never.", Dish = "Grill a sea bream", DishLine = "Salt, lemon, oregano, and don't touch it. Do not touch it.", Party = "Pool party till the ferries come in · $60", PartyLine = "Somebody arrived by boat. Nobody knew them. They stayed till noon." },
            new EuroHome { Key = "hoiacave", Name = "Spiti Kapetaniou", Land = "santorini", Where = "Santorini, in Oia", What = "Captain's cave house in the cliff, with a pool", Price = 7800000, Style = "greek", No = 3,
                About = "Dug by hand into the edge of a volcano. Cool in August, warm in January, and the bath looks straight down fifty meters.",
                Buy = "I'll take the hole in the cliff.", Night = "The boats have their lights on, down there. It's like having sky on both sides...", Morning = "Καλημέρα! There's a cruise ship in your window. Wave. They're all photographing you.", Dish = "Make tomato fritters", DishLine = "Grate, squeeze, mint, flour. The oil tells you when.", Party = "Sunset party, bring nothing · $60", PartyLine = "Everyone stopped talking at the same second. Then it went under, and everyone cheered." },
            new EuroHome { Key = "hfira", Name = "Archontiko", Land = "santorini", Where = "Santorini, in Fira", What = "Neat white town house behind a blue door", Price = 3400000, Style = "greek", No = 4,
                About = "A ship owner's house: high ceilings, a walnut bed that came from Odessa, and a courtyard full of basil.",
                Buy = "Does the bed stay? The bed stays.", Night = "Somebody's grandmother is shelling peas on the step. She doesn't sleep, she says...", Morning = "Καλημέρα! Church bells. All of them. There are four hundred.", Dish = "Cook yellow fava", DishLine = "It isn't a bean, it's a pea. Say bean in here and see what happens.", Party = "Courtyard party · $60", PartyLine = "They came for one glass. Somebody had to go and get the priest's chairs." },
            new EuroHome { Key = "hcanava", Name = "The Canava", Land = "santorini", Where = "Santorini, on the wine road", What = "Old wine cellar turned into a house", Price = 4600000, Style = "greek", No = 5,
                About = "They used to tread the grapes in what is now your living room. On hot nights it still smells of it.",
                Buy = "It comes with a hundred vines? Then yes.", Night = "Wind over the vines. Every one of them's a basket somebody made by hand...", Morning = "Καλημέρα! It's harvest somewhere in there. You can hear them singing badly.", Dish = "Grill aubergine over vine cuttings", DishLine = "White ones. They only grow here, and they know it.", Party = "New wine party · $60", PartyLine = "Somebody trod the grapes in a dinner jacket. It was a good dinner jacket." },
            new EuroHome { Key = "hprijeko", Name = "Prijeko 14", Land = "dubrovnik", Where = "Dubrovnik, in the old town", What = "Stone house up the steps, inside the walls", Price = 4900000, Style = "croatian", No = 0,
                About = "Eight hundred years old, one earthquake, two sieges, and the front door still sticks in the rain.",
                Buy = "It comes with a wall two kilometers long? Fine.", Night = "Swifts, then bells, then somebody practising the cello three roofs down...", Morning = "Dobro jutro! The stone's still warm from yesterday. Someone's already washing the street.", Dish = "Make green stew", DishLine = "Zelena menestra. Cabbage, smoked meat, four hours. Your neighbor will check the pot.", Party = "Open house on the steps · $60", PartyLine = "They sat all the way down the lane, one step each. The wine went down by hand." },
            new EuroHome { Key = "hbanje", Name = "Vila Argentina", Land = "dubrovnik", Where = "Dubrovnik, above Banje", What = "White villa over the beach, facing the walls", Price = 13600000, Style = "croatian", No = 1,
                About = "Presidents, film stars and one deposed king slept here. The bathroom has the best view of the old town that money can buy, and it did.",
                Buy = "The king's room, please.", Night = "The walls are lit gold and the boats are all pointing the same way...", Morning = "Dobro jutro! It's flat calm. You could walk to Lokrum. Swim to Lokrum.", Dish = "Grill a dentex", DishLine = "Olive oil, garlic, parsley, a branch of rosemary for a brush.", Party = "Terrace party over the sea · $60", PartyLine = "Somebody jumped off the terrace with a glass in their hand. Not a drop went missing." },
            new EuroHome { Key = "hlapad", Name = "Vila Orsula", Land = "dubrovnik", Where = "Dubrovnik, on the Gruž waterfront", What = "Captain's summer house on the harbor", Price = 3700000, Style = "croatian", No = 2,
                About = "The old captains built out here to get away from the town. You can tie a boat up nearly at the front door.",
                Buy = "Where do I tie up the boat?", Night = "Ropes creaking. A ferry's in from the islands, all its lights on...", Morning = "Dobro jutro! The fish market's open. The good ones are gone by eight.", Dish = "Bake octopus under the bell", DishLine = "Iron lid, embers on top, two hours. Nobody lifts it early. Nobody.", Party = "Fish supper on the quay · $60", PartyLine = "A ferry captain blew his horn at you all night. He wanted to come." },
            new EuroHome { Key = "hkosan", Name = "Kosančićev venac 12", Land = "belgrade", Where = "Belgrade, by the cathedral", What = "Old town house over the river", Price = 1650000, Style = "serbian", No = 0,
                About = "Cobbles outside, a walnut tree in the yard, and a cellar the Romans started. The last owner left the piano because nobody could get it out.",
                Buy = "The piano stays? Then so do I.", Night = "A tram, a dog, a trumpet a long way off...", Morning = "Dobro jutro! The neighbor's left coffee on your windowsill. She'd like the cup back and all your news.", Dish = "Roll sarma", DishLine = "Sour cabbage, rice, meat, five hours. It's better tomorrow. It's best on the third day.", Party = "Slava: open house, everybody comes · $60", PartyLine = "Nobody was invited. That's how a slava works. Forty people came and one of them was the postman." },
            new EuroHome { Key = "hgenex", Name = "Genex, 30th floor", Land = "belgrade", Where = "New Belgrade, the two-headed tower", What = "Flat at the top of the western gate", Price = 940000, Style = "serbian", No = 1,
                About = "Raw concrete, orange doors, 1977. From the kitchen you can see planes land, both rivers and tomorrow's weather.",
                Buy = "The orange doors stay.", Night = "The whole of New Belgrade, lit up like a circuit board...", Morning = "Dobro jutro! There's fog on the Sava and you're standing on top of it.", Dish = "Bake gibanica", DishLine = "Crumple the pastry, don't fold it. Cheese, eggs, more cheese. It should look like an accident.", Party = "Roof party at a hundred meters · $60", PartyLine = "The lift broke at midnight. Nobody minded. Nobody was leaving." },
            new EuroHome { Key = "hdedinje", Name = "Vila Užička", Land = "belgrade", Where = "Belgrade, on Dedinje hill", What = "White villa with columns and a pool", Price = 7800000, Style = "serbian", No = 2,
                About = "Built for a banker, taken by a marshal, sold to a singer. The bunker under it isn't in the papers. It's in the garden plan, if you know where to look.",
                Buy = "Tell me more about the bunker.", Night = "Crickets, a guard's radio, somebody else's party two hedges over...", Morning = "Dobro jutro! The gardener says the roses are fine and the neighbors are under investigation.", Dish = "Roast a lamb outside", DishLine = "Six hours on the spit. Somebody has to turn it. Everybody has advice.", Party = "Pool party behind the hedge · $60", PartyLine = "A brass band climbed over the wall. Nobody had called them. They heard music." },
            new EuroHome { Key = "hlipscani", Name = "Strada Șelari 9", Land = "bucharest", Where = "Bucharest, in the old town", What = "Merchant's house over the noise", Price = 1180000, Style = "romanian", No = 0,
                About = "A saddler built it, a bank ruined it, a painter saved it. The wine cellar goes further than the plans say it does.",
                Buy = "Which way does the cellar go?", Night = "Four bars, two languages, one accordion...", Morning = "Bună dimineața! The street's being hosed down and somebody's already baking.", Dish = "Roll sarmale", DishLine = "Pork, rice, dill, cabbage. Small ones. Smaller. Your neighbor's checking from the window.", Party = "Party that spills into the street · $60", PartyLine = "By two the street was the party. By four the street had moved in." },
            new EuroHome { Key = "hprimav", Name = "Vila Primăverii", Land = "bucharest", Where = "Bucharest, in the leafy north", What = "The villa with the golden bathroom", Price = 8600000, Style = "romanian", No = 1,
                About = "Peacocks in the garden, mosaics round the pool, a bath with gold taps. The man who ordered it all never paid the plumber.",
                Buy = "I'll pay the plumber.", Night = "A peacock screaming at the moon...", Morning = "Bună dimineața! The peacock's on your car. He thinks he lives here. He does.", Dish = "Boil a proper mămăligă", DishLine = "Stir one way only. Cut it with a string. Cheese between every layer.", Party = "Garden party with a string quartet · $60", PartyLine = "The peacock danced. Nobody else dared go on after him." },
            new EuroHome { Key = "hbalea", Name = "Cabana Bâlea", Land = "bucharest", Where = "Carpathians, at the top of the pass", What = "Log cabin by a lake in the clouds", Price = 2350000, Style = "romanian", No = 2,
                About = "The road's open four months a year. The other eight, it's you, the stove and something large that goes through the bins.",
                Buy = "What goes through the bins?", Night = "Wind, stars, a bin falling over...", Morning = "Bună dimineața! The cloud's below you this morning and there's a paw print on the step.", Dish = "Bean stew in the iron pot", DishLine = "Smoked ribs, beans, tarragon. The whole pass can smell it. The whole pass has claws.", Party = "Bonfire at two thousand meters · $60", PartyLine = "Shepherds came down, bikers came up. Somebody brought a cheese the size of a wheel. It was used as one." },
            new EuroHome { Key = "hgalata", Name = "Kule Dibi 4", Land = "istanbul", Where = "Istanbul, at the foot of the Galata Tower", What = "Loft with a tower in the window", Price = 2450000, Style = "turkish", No = 0,
                About = "High ceilings, old tiles, a stone tower where other people have a view. The cat on the stairs isn't included. The cat includes you.",
                Buy = "Does the cat know?", Night = "Gulls, a clarinet, somebody arguing beautifully...", Morning = "Günaydın! Tea's boiling, gulls are screaming, the tower's still there.", Dish = "Breakfast for eleven", DishLine = "Olives, two cheeses, honey, eggs with sausage, five jams. You live alone. That's not the point.", Party = "Rooftop with a clarinet and a drum · $60", PartyLine = "The whole street was dancing. The tower looked like it wanted to." },
            new EuroHome { Key = "hyali", Name = "Kırmızı Yalı", Land = "istanbul", Where = "Istanbul, on the Asian shore", What = "Wooden mansion with its feet in the Bosphorus", Price = 28500000, Style = "turkish", No = 1,
                About = "A grand vizier's summer house. There's a boat under the living room and a tanker in front of it every nine minutes.",
                Buy = "What if a tanker turns?", Night = "Water under the floor, a foghorn, another one answering...", Morning = "Günaydın! A dolphin went past the breakfast table. So did sixty thousand tonnes of wheat.", Dish = "Grill bluefish on the landing", DishLine = "Lemon, rocket, a raw onion. Caught by the neighbor, from his sofa.", Party = "Summer ball on the landing · $60", PartyLine = "Half of them came by boat. Two of them left by swimming." },
            new EuroHome { Key = "hbalat", Name = "Merdivenli Yokuş 7", Land = "istanbul", Where = "Istanbul, in painted Balat", What = "Pink house on the street everybody photographs", Price = 640000, Style = "turkish", No = 2,
                About = "Four floors, one room each, washing across the street. You'll be in eleven strangers' holiday pictures before lunch.",
                Buy = "I'll wear something nice.", Night = "Televisions, tea spoons, a grandmother calling somebody's name...", Morning = "Günaydın! A basket's come down on a string from upstairs. She wants bread. You go.", Dish = "Stuff the vine leaves", DishLine = "Rice, currants, pine nuts, mint. Thin as a pencil, says the window across the street.", Party = "Everyone on the steps · $60", PartyLine = "Four generations, one tambourine, no neighbors to complain. They were all here." },
            new EuroHome { Key = "hsydney", Name = "Paddington Lane 9", Land = "sydney", Where = "Sydney, Paddington", What = "A terrace house in iron lace", Price = 1450000, Style = "capital", No = 27,
                About = "Four meters wide, three floors high, and an iron balcony like a wedding cake. The convict who dug the cellar kept digging. Nobody's ever said how far.",
                Buy = "How far DID he dig?", Night = "Fruit bats going over, a ferry horn, somebody's barbecue refusing to end. Window open. Sleep...", Morning = "Morning! A kookaburra's laughing on your balcony. Don't take it personally. Probably.", Dish = "Barbecue: snags, prawns, corn", DishLine = "You turned everything once. An uncle you've never met told you to leave it alone. He was right.", Party = "Backyard cricket till dark · $80", PartyLine = "Over the fence is six and out. The neighbor's dog fielded like a professional. Nobody knows the score." },
            new EuroHome { Key = "hbangkok", Name = "Baan Lotus", Land = "bangkok", Where = "Bangkok, off Sukhumvit", What = "Teak house behind a glass tower", Price = 720000, Style = "capital", No = 26,
                About = "Somebody refused to sell when the towers came. So it's still here: teak, steep roof, a pond, and under the pond a door nobody's put on the plans.",
                Buy = "They built forty floors around it?", Night = "Frogs in the pond, trains in the sky, somebody frying garlic at one in the morning. Shoes off. Sleep...", Morning = "Morning! The monk's been by, the mango man's been by, and it's already thirty-one degrees.", Dish = "Green curry, the real one", DishLine = "You pounded the paste yourself for forty minutes. Your arm's finished. The curry isn't, it's perfect.", Party = "Karaoke till the neighbors join · $90", PartyLine = "They joined at ten. By midnight the grandmother from number 4 had the microphone and wasn't giving it back." },
            new EuroHome { Key = "hcancun", Name = "Casa Ceiba 9", Land = "cancun", Where = "Cancún, off the Parque de las Palapas", What = "Town house with a jungle in the courtyard", Price = 680000, Style = "capital", No = 25,
                About = "White walls, a tree in the middle that the house was built around, hammock hooks in every room. Downstairs is older than downstairs should be.",
                Buy = "How much older?", Night = "Frogs, a trumpet two streets away, a gecko that laughs. Hammock or bed? Hammock...", Morning = "Morning! There's papaya on the table, an iguana on the wall, and the sea's doing that color again.", Dish = "Tacos for the whole street", DishLine = "You lit the grill and eleven people you've never met brought chairs.", Party = "Mariachi in the courtyard · $140", PartyLine = "Seven of them, one trumpet too many. The neighbors complained they weren't invited, then they were." },
            new EuroHome { Key = "hvegas", Name = "Skyline Lofts 2407", Land = "vegas", Where = "Las Vegas, two blocks off the Strip", What = "Loft with the whole Strip in the window", Price = 1450000, Style = "capital", No = 24,
                About = "Floor to ceiling glass, a poker table that came with the place, blackout curtains you'll need. The last owner lost it on red.",
                Buy = "And he took it well?", Night = "Eleven million bulbs and every one of them's pointed at your bedroom. Curtains...", Morning = "Morning! It's ninety-eight degrees, the fountains are testing, and somebody in a tuxedo's asleep by the elevator.", Dish = "Grill steaks on the balcony", DishLine = "You don't even need the grill. It's July on that rail.", Party = "Poker night · $80", PartyLine = "Six players, two of them magicians. Nobody could prove a thing." },
            new EuroHome { Key = "hrio", Name = "Laje da Rocinha 7", Land = "rio", Where = "Rio, up on the hillside", What = "Hillside house with the best view in the city", Price = 310000, Style = "capital", No = 23,
                About = "Three floors your neighbor built, a blue water tank, a grill, a roof. Hotels charge nine hundred a night for less than this. The moto-taxi takes you home for a dollar.",
                Buy = "And the water tank's full?", Night = "Somebody's playing pagode two roofs over. The whole city's lit up underneath like it's trying to get your attention...", Morning = "Bom dia! The sun's on the Sugarloaf, the bakery's sent bread up on the string, and there's a kite on your roof.", Dish = "Grill picanha on the roof", DishLine = "Salt, fire, patience. The smell went down the hill and people came up it.", Party = "Samba on the roof · $60", PartyLine = "Four drums, one tiny guitar, eleven neighbors, then thirty. The roof held. It always holds." },
            new EuroHome { Key = "hkyiv", Name = "Andriivskyi Uzviz 13", Land = "kyiv", Where = "Kyiv, on the hill street", What = "Crooked house with a blackout kit", Price = 240000, Style = "capital", No = 22,
                About = "Cobbles, artists, a church at the top like a teapot. In the hall there's a flashlight, a stove on gas, a cat, and a list of who on the stairs needs helping down.",
                Buy = "Whose cat is it?", Night = "Curtains drawn. Somebody two floors down is playing a piano, not loudly...", Morning = "Dobroho ranku! The power's on, the bakery's open, the street's being swept. In that order.", Dish = "Fold varenyky", DishLine = "A hundred and forty. Forty for the neighbors, a hundred for the boys at the station going east.", Party = "Courtyard concert · $45", PartyLine = "One violin, one bandura, a lamp off a car battery. Everybody knew the words." },
            new EuroHome { Key = "hmoscow", Name = "Pokrovka 22", Land = "moscow", Where = "Moscow, inside the boulevard ring", What = "High flat in an old merchant house", Price = 2600000, Style = "capital", No = 21,
                About = "Parquet that remembers balls, a kitchen where everyone will end up, and a dacha that a cousin of the last owner still thinks is his. You'll meet him in May.",
                Buy = "Which cousin?", Night = "Snow plows in a row, five of them, like geese...", Morning = "Dobroye utro! It's minus nine and somebody's selling ice cream outside. There's a queue.", Dish = "Fold four hundred pelmeni", DishLine = "A hundred and twelve, then tea, then an argument about edges. They're on the windowsill. They look like ears.", Party = "Kitchen party till dawn · $80", PartyLine = "There were four rooms. All thirty people were in the kitchen. A guitar was in there too." },
            new EuroHome { Key = "hminsk", Name = "Trajeckaje 11", Land = "minsk", Where = "Minsk, on the river", What = "Little colored house in the old quarter", Price = 290000, Style = "capital", No = 20,
                About = "Yellow walls, a tiled roof, the river at the end of the step. Everything behind you was built in 1953. This was built in 1853. It looks smug.",
                Buy = "How did this one survive?", Night = "The river. A tram. Someone being very quiet, politely...", Morning = "Dobraj ranicy! The street's been washed. It gets washed every night. Nobody's ever seen who.", Dish = "Grate potatoes for draniki", DishLine = "Two kilos, two knuckles, one onion so they don't go gray. Golden. Nobody spoke till they'd gone.", Party = "Kupala supper by the river · $40", PartyLine = "Wreaths on the water, a fire, a jump over the fire. Your trousers have a story now." },
            new EuroHome { Key = "hsanmarino", Name = "Contrada Omerelli 6", Land = "sanmarino", Where = "San Marino, on the ridge", What = "Stone house with half of Italy in the window", Price = 720000, Style = "capital", No = 19,
                About = "A house on a cliff in a country you can walk across before lunch. From the bathroom you can see the sea, and two countries, one of them yours.",
                Buy = "Do I get to be captain?", Night = "Wind in three towers. A flag, clapping...", Morning = "Buongiorno! They're electing the captains again. It's the first of April, or October. It's always one of them.", Dish = "Roll out piadine", DishLine = "Thin, round, off the iron, blistered. The second one was rounder. The first one's got character.", Party = "Medieval supper · $75", PartyLine = "Everybody had to come in tights. The postman came straight from work. Same tights." },
            new EuroHome { Key = "handorra", Name = "Carrer de la Vall 12", Land = "andorra", Where = "Andorra la Vella, in the old quarter", What = "Slate-roofed stone house, a ski rack each", Price = 690000, Style = "capital", No = 18,
                About = "Walls a meter thick, a slate roof, a fireplace you could stand in. No income tax worth mentioning. The neighbor's a retired smuggler, or as they say here, retired.",
                Buy = "What did he smuggle?", Night = "Snow sliding off slate. The river, going to Spain...", Morning = "Bon dia! Twenty centimeters fell. The street's gone quiet and the skis have gone out of the door by themselves.", Dish = "Fry a trinxat", DishLine = "Flipped it in one go, plate on top, a prayer. It landed whole. The smuggler clapped through the wall.", Party = "Fondue after skiing · $65", PartyLine = "Whoever loses their bread in the pot does the dishes. You've got eleven people doing dishes." },
            new EuroHome { Key = "hnicosia", Name = "Chrysaliniotissa 3", Land = "nicosia", Where = "Nicosia, a street from the line", What = "Courtyard house with a lemon tree", Price = 340000, Style = "capital", No = 17,
                About = "An arch, a yard, a lemon tree, a wall. On the other side of the wall is a house just like yours that nobody's opened since 1974. The lemon tree leans over it anyway.",
                Buy = "Who picks the lemons on that side?", Night = "A church, then a mosque, then a cat on the wall between...", Morning = "Kaliméra! Somebody's thrown three oranges over. You throw back lemons. It's been going on for years.", Dish = "Fold flaounes", DishLine = "Cheese, mint, raisins, egg on top. Easter only. It's not Easter. Nobody's told the oven.", Party = "Dinner in the courtyard · $60", PartyLine = "Meze: thirty plates. You planned six. People brought the other twenty-four." },
            new EuroHome { Key = "hvalletta", Name = "Old Bakery Street 40", Land = "valletta", Where = "Valletta, on the steep bit", What = "Townhouse with a painted balcony", Price = 780000, Style = "capital", No = 16,
                About = "Stone stairs, a roof you live on in summer, and a green wooden balcony that's really for watching the street without the street knowing. The street knows.",
                Buy = "Does the balcony come with binoculars?", Night = "Forty churches, four hundred bells, none of them agreeing on the hour...", Morning = "Bonġu! There's a basket on a rope outside. The bread man filled it. Pull.", Dish = "Fold pastizzi", DishLine = "Ricotta in, pinch the ends, forty layers thin. Your neighbor counted. Thirty-eight, she says.", Party = "Festa on the roof · $70", PartyLine = "Every roof on the street had one. By midnight it was one party, with gaps." },
            new EuroHome { Key = "hchisinau", Name = "Strada Columna 90", Land = "chisinau", Where = "Chișinău, in the old town", What = "One-story house with a wine cellar", Price = 260000, Style = "capital", No = 15,
                About = "One floor up, two floors down. Up is for guests. Down is six barrels, all from last autumn, all from your own yard. You've got a yard.",
                Buy = "Who makes the wine?", Night = "A trolleybus. A dog. Something in a barrel, thinking...", Morning = "Bună dimineața! There's a jug on your step. The neighbor's. He'd like an opinion. He'd like a good one.", Dish = "Turn out a mămăligă", DishLine = "Upside down on the board, one tap, up came the pot. A small yellow sun. Where's the string?", Party = "New wine, October · $25", PartyLine = "Every house tasted every other house's. By the ninth, everybody's was best." },
            new EuroHome { Key = "hsofia", Name = "Shipka 14", Land = "sofia", Where = "Sofia, behind the cathedral", What = "High-ceilinged flat over the yellow bricks", Price = 560000, Style = "capital", No = 14,
                About = "Four-meter ceilings, a tiled stove, a cellar shop at ankle height. To buy cigarettes you have to kneel. They planned that.",
                Buy = "Is that the mountain?", Night = "Twelve bells. The big one last, a bit late, on purpose...", Morning = "Dobro utro! There's snow on Vitosha and people in T-shirts under it. It's that sort of town.", Dish = "Fold a banitsa", DishLine = "Buttered every sheet, rolled it, coiled it. Your neighbor smelled it through a wall and brought yogurt.", Party = "Baba Marta, first of March · $30", PartyLine = "Everyone tied a red and white string on everyone. You can't take it off till you've seen a stork. So, June." },
            new EuroHome { Key = "hpristina", Name = "Rruga e Kafeve 3", Land = "pristina", Where = "Pristina, over the café street", What = "Top-floor flat, half finished, fully alive", Price = 310000, Style = "capital", No = 13,
                About = "The building went up in four months and the elevator's on its way. Everyone you'll ever need is in the café downstairs. They also hold your spare key.",
                Buy = "When's the elevator coming?", Night = "Thirty cafés, all full, all under thirty...", Morning = "Mirëmëngjes! Your cousin rang. You don't have a cousin here. You do now.", Dish = "Bake one layer of flija", DishLine = "One layer. Lift the lid, brush, lid down. Thirty-nine to go. The stool's yours.", Party = "A wedding with a cortege · $90", PartyLine = "Forty cars, forty horns, one drum. You were invited by the drum." },
            new EuroHome { Key = "hskopje", Name = "Debar Maalo 7", Land = "skopje", Where = "Skopje, in the bohemian quarter", What = "Old house between two taverns", Price = 410000, Style = "capital", No = 12,
                About = "One tavern on the left, one on the right. They compete with accordions. Your bedroom's the net.",
                Buy = "Who's winning?", Night = "Left accordion. Right accordion. A clarinet, undecided...", Morning = "Dobro utro! They made up at four. There's a table in your garden now. It was a compromise.", Dish = "Roast peppers for ajvar", DishLine = "Forty kilos of peppers, one bucket of ajvar. Nobody's done the sum out loud.", Party = "Name day, open house · $35", PartyLine = "You don't send invitations for a name day. They read the calendar. They all read the calendar." },
            new EuroHome { Key = "htirana", Name = "Blloku 21", Land = "tirana", Where = "Tirana, in the old forbidden quarter", What = "Orange apartment house with a bunker", Price = 480000, Style = "capital", No = 11,
                About = "Until '91 you'd have been arrested for standing here. Now you'd be overcharged for a mojito. The bunker's original. It fits four, or one and a freezer.",
                Buy = "Can I see the bunker?", Night = "Six bars, one generator, a rooster that never got the memo...", Morning = "Mirëmëngjes! Somebody painted the building again overnight. It suits you.", Dish = "Bake a tavë kosi", DishLine = "It rose like a balloon and sank like a government. That's correct.", Party = "A wedding, three days · $80", PartyLine = "Somebody's cousin's wedding. Not yours. Nobody could say whose. Everyone danced in a line anyway." },
            new EuroHome { Key = "hpodgorica", Name = "Stara Varoš 15", Land = "podgorica", Where = "Podgorica, by the clock tower", What = "Stone house with a vine for a roof", Price = 430000, Style = "capital", No = 10,
                About = "Two of these streets survived the war, and this is one. Walls a meter thick. In August that's not history, that's air conditioning.",
                Buy = "Does the vine come with it?", Night = "Forty degrees, down to thirty-nine. Crickets. The clock, a bit late...", Morning = "Dobro jutro! Nothing's urgent. That's commandment four here. Commandment one is that man is born tired.", Dish = "Stir a kačamak", DishLine = "An hour, one direction, no phone. Your arm's gone. The pan's perfect.", Party = "Slava, everybody comes · $40", PartyLine = "You don't invite people. They know. Sixty knew." },
            new EuroHome { Key = "hsarajevo", Name = "Logavina 8", Land = "sarajevo", Where = "Sarajevo, above Baščaršija", What = "Ottoman house with a walled courtyard", Price = 520000, Style = "capital", No = 9,
                About = "Two doors: one for guests, one for family. By the third visit nobody'll let you use the first one. Thick walls. They've been tested.",
                Buy = "What's behind the courtyard?", Night = "A call to prayer, a bell, another bell, and somebody's uncle on the clarinet...", Morning = "Dobro jutro! Your neighbor left a plate at the gate. You'll give the plate back full. That's how it starts. It never ends.", Dish = "Roll out a pita", DishLine = "Dough across the whole table, thin as breath. Rolled it, coiled it. Nobody said the word burek until you'd told them it was meat.", Party = "Coffee for the whole street · $30", PartyLine = "It was going to be half an hour. There were two rounds, then the 'get-out' coffee, then nobody got out." },
            new EuroHome { Key = "hzagreb", Name = "Tkalčićeva 22", Land = "zagreb", Where = "Zagreb, on the old stream", What = "Narrow house over the café street", Price = 890000, Style = "capital", No = 8,
                About = "There used to be a stream and nine mills here. Then nine brothels. Now it's forty cafés, and the stream's under the paving, still listening.",
                Buy = "Is the cellar damp?", Night = "Cups, cups, one guitar, cups...", Morning = "Dobro jutro! They set the tables out at seven. You've got a reserved sign. You didn't ask for it. You're a regular.", Dish = "Bake štrukli", DishLine = "You stretched the dough until you could read the paper through it. It said: more cream.", Party = "Pre-game for the derby · $50", PartyLine = "Half the guests wore blue, half wore white. You served the štrukli in two rooms." },
            new EuroHome { Key = "hljubljana", Name = "Trnovski pristan 6", Land = "ljubljana", Where = "Ljubljana, by the steps down to the river", What = "River house with a beehive on the roof", Price = 690000, Style = "capital", No = 7,
                About = "Stone steps to the water, willows, a painted beehive with a fox on it. Plečnik lived round the corner and disliked the previous balcony. It's gone now.",
                Buy = "Do the bees stay?", Night = "Oars, a trumpet practicing under a bridge...", Morning = "Dobro jutro! The fog's in. It'll lift at eleven. It always says eleven.", Dish = "Roll štruklji", DishLine = "Dough so thin you can read through it. You read through it. It said: thinner.", Party = "A raft and a brass band · $50", PartyLine = "Nine musicians on a boat for four. Everybody got off at the Triple Bridge, one at a time, through the water." },
            new EuroHome { Key = "hbratislava", Name = "Kapitulská 12", Land = "bratislava", Where = "Bratislava, the oldest street in town", What = "Canon's house with a hidden garden", Price = 780000, Style = "capital", No = 6,
                About = "Cobbles, a gate, and behind the gate an apricot tree nobody on the street knows about. The canons who lived here kept it quiet since 1500. Your turn.",
                Buy = "Who has the other key?", Night = "A tram on the bridge, an owl in the castle ditch...", Morning = "Dobré ráno! Vienna's an hour by train and twice the price. Stay in.", Dish = "Scrape halušky", DishLine = "Board, knife, boiling water. Quick little chops. Grandmothers do it without looking. You look.", Party = "Apricot brandy in the garden · $45", PartyLine = "Everybody swore not to tell about the tree. It was in the paper by Tuesday." },
            new EuroHome { Key = "hvaduz", Name = "Mitteldorf 5", Land = "vaduz", Where = "Vaduz, under the castle", What = "Village house beneath a prince", Price = 2700000, Style = "capital", No = 5,
                About = "Thick walls, geraniums, a goat next door with a view of three countries. The landlord upstairs is an actual prince. He waves first.",
                Buy = "Does he check the noise?", Night = "Cowbells. Then somebody asking the cows to keep it down...", Morning = "Guata Morga! The mountains are pink and the post is on time. It's always on time. It's half the economy.", Dish = "Scrape Knöpfle", DishLine = "Batter through the grater, into the pot, up they come. Applesauce. On the side.", Party = "Prince's birthday · $70", PartyLine = "He came down for the beer, like every year. Shook every hand. That's four hours of hands." },
            new EuroHome { Key = "hbern", Name = "Gerechtigkeitsgasse 9", Land = "bern", Where = "Bern, over the arcades", What = "Old-town house with a cellar door in the street", Price = 2400000, Style = "capital", No = 4,
                About = "Six kilometers of arcade out front, so you'll never own an umbrella again. The cellar opens onto the pavement like a hatch. Don't leave it open. They'll walk in and order.",
                Buy = "What's in the cellar?", Night = "A fountain, a tram, the clock tower rehearsing...", Morning = "Guete Morge! It's four minutes to the hour. Everyone's looking at the tower. Every hour. Since 1530.", Dish = "Turn a rösti", DishLine = "Plate on top, breathe, flip. The whole arcade heard you breathe.", Party = "Fondue for twelve · $90", PartyLine = "One pot, twelve forks, eleven pieces of lost bread. The kirsch ran out first." },
            new EuroHome { Key = "hluxembourg", Name = "Rue du Nord 7", Land = "luxembourg", Where = "Luxembourg, near the edge of the drop", What = "Town house over a seventy-meter cliff", Price = 2900000, Style = "capital", No = 3,
                About = "Front door on a quiet street, back window on nothing at all. The buses are free. All of them. For everybody. You'll check twice.",
                Buy = "How deep is the cellar?", Night = "A river a very long way down, a train on a very tall bridge...", Morning = "Gudde Moien! Three hundred bankers just walked past in step. The palace guard's jealous.", Dish = "Fry potato fritters", DishLine = "Grate, squeeze, fry. The smoke alarm speaks four languages here.", Party = "National day eve on the wall · $60", PartyLine = "Fireworks off the bridge. Half the country came. All of them fit." },
            new EuroHome { Key = "hvilnius", Name = "Užupio 3", Land = "vilnius", Where = "Vilnius, in the republic across the bridge", What = "Artist's house with a republic round it", Price = 610000, Style = "capital", No = 2,
                About = "Užupis has its own president, its own constitution and a mermaid. Article 12: a dog has the right to be a dog. Your key's under the mermaid.",
                Buy = "Do I need a visa?", Night = "Someone reading poems out of a window. Someone else asking them to stop...", Morning = "Labas rytas! The constitution says you've got the right to be idle. It also says the river's yours to live by.", Dish = "Fold cepelinai", DishLine = "Grate till your knuckles complain. Shape. Boil. Don't look away or they'll open.", Party = "Independence party · $40", PartyLine = "The president came. He brought his own chair." },
            new EuroHome { Key = "hriga", Name = "Alberta iela 4", Land = "riga", Where = "Riga, on the street with the faces", What = "Top-floor flat with a stone lion for a neighbor", Price = 890000, Style = "capital", No = 1,
                About = "Every house on the street has somebody screaming over the door in plaster. Yours is the calm one. She only looks disappointed.",
                Buy = "She'll get used to me.", Night = "A piano two floors down, the same eight bars...", Morning = "Labrīt! The faces have snow on their eyebrows. It suits them.", Dish = "Boil gray peas", DishLine = "Overnight in water, an hour on the stove, a kilo of bacon. Then you wait for Christmas. Or don't.", Party = "Balsam and a piano · $45", PartyLine = "The man with the eight bars came up. He knows eleven now." },
            new EuroHome { Key = "htallinn", Name = "Kalamaja 11", Land = "tallinn", Where = "Tallinn, among the wooden houses", What = "Wooden house with a tin roof and a stove", Price = 520000, Style = "capital", No = 0,
                About = "Blue boards, two floors, a staircase that complains. The neighbors built a sauna in a wheelie bin. It works.",
                Buy = "Is the sauna included?", Night = "Rain on tin, a tram bell, somebody practicing the kannel...", Morning = "Tere hommikust! The stove's lit and there's a jar of pickles on the step. From whom? Nobody'll say.", Dish = "Fry sprats in butter", DishLine = "Ninety seconds. Rye bread's the plate.", Party = "Sauna night · $40", PartyLine = "Eleven people, one bench, no talking. Best party in months, says everyone, by text." },
            new EuroHome { Key = "burj", Name = "Burj Khalifa, floor 108", Land = "dubai", Where = "Dubai, in the tallest building there is", What = "Corner residence above the clouds", Price = 62000000, Style = "dubai", No = 0,
                About = "In summer the sun sets twice: once for the street, and once for you, four minutes later. On foggy mornings only eleven roofs stick out, and they're all lower than your kitchen.",
                Buy = "I'll take the one above the weather.", Night = "The fountain, very small, very far down...", Morning = "Good morning! The clouds are doing the street today.", Dish = "Cook saffron rice with lamb", DishLine = "Seven spices. The eighth is patience.", Party = "Watch the second sunset · $60", PartyLine = "Everyone ran for the elevator to see it again. It worked." },
            new EuroHome { Key = "palm", Name = "Frond G, number 7", Land = "dubai", Where = "Dubai, on the Palm", What = "Villa with its own beach", Price = 21000000, Style = "dubai", No = 1,
                About = "The whole street was sea twenty-five years ago. The neighbor on the left was a singer, the one on the right was a goalkeeper, and the gardener knows both their secrets.",
                Buy = "Do I own the sand, or just the towel?", Night = "Little waves, and a yacht playing one song too many...", Morning = "Sabah al khair! There's a ray in your bit of the sea.", Dish = "Grill hammour with lemon", DishLine = "Caught this morning by somebody who wasn't you.", Party = "Throw a beach barbecue · $60", PartyLine = "The goalkeeper caught everything except the hint to go home." },
            new EuroHome { Key = "island", Name = "The Private Island", Land = "dubai", Where = "Off Dubai, twelve minutes by launch", What = "An island, with a house on it", Price = 88000000, Style = "dubai", No = 2,
                About = "Somebody drew it on a napkin, and somebody else had a very large pump. Eleven palms, one house, a landing pad. The mail comes by boat, if you're polite to the skipper.",
                Buy = "The napkin too, please.", Night = "Just the water, all the way round...", Morning = "Good morning! Population: you.", Dish = "Boil a lobster in sea water", DishLine = "There's plenty of it.", Party = "Fly everyone in · $60", PartyLine = "One helicopter, three launches, a man on a paddle board with the ice." },
            new EuroHome { Key = "windhouse", Name = "Beit Al Hawa", Land = "dubai", Where = "Dubai, on the creek", What = "Pearl trader's house with a wind tower", Price = 5400000, Style = "dubai", No = 3,
                About = "The walls are coral out of the sea, a meter thick. The tower catches every breath of wind and drops it into the bedroom, and it did that a hundred years before anyone plugged anything in.",
                Buy = "It comes with its own weather? Sold.", Night = "The tower breathes, and a dhow creaks on its ropes...", Morning = "Sabah al khair! The tea boat's just gone past.", Dish = "Fry sweet dumplings in date syrup", DishLine = "Little, hot, and gone.", Party = "Open the courtyard · $60", PartyLine = "An old man sang a pearl diver's song. Nobody breathed until he did." },
            new EuroHome { Key = "sliver", Name = "The Sliver, 70th floor", Land = "newyork", Where = "New York, on Billionaires' Row", What = "Whole-floor penthouse over Central Park", Price = 48000000, Style = "newyork", No = 0,
                About = "Fifteen meters wide and as tall as a mountain. It sways a little in the wind, and the bathwater knows it. All of Central Park is your front lawn, and you never have to mow it.",
                Buy = "I'll get used to the swaying.", Night = "The whole park goes dark, and the city lights up round it...", Morning = "Good morning. You're above the weather today.", Dish = "Cook a dry-aged steak", DishLine = "Butter, garlic, and the window open.", Party = "Invite the neighbors · $60", PartyLine = "None of them live here. The doorman came, and he was wonderful." },
            new EuroHome { Key = "brownstone", Name = "14 Willow Street", Land = "newyork", Where = "Brooklyn Heights", What = "Brownstone with a stoop", Price = 7400000, Style = "newyork", No = 1,
                About = "Four floors, a stoop made for sitting on, and a cellar the old owner dug a good deal deeper than the plans say. During Prohibition this was the quietest house on the street.",
                Buy = "I'll take it, stoop and all.", Night = "Somebody's radio, a ball game, a ship's horn...", Morning = "Good morning! The kids are drawing on your steps.", Dish = "Slow cook Sunday gravy", DishLine = "It isn't sauce. Don't call it sauce.", Party = "Throw a stoop party · $60", PartyLine = "Half the block came. The other half listened from the windows." },
            new EuroHome { Key = "loft", Name = "Greene Street Loft", Land = "newyork", Where = "New York, SoHo", What = "Cast-iron loft with a freight elevator", Price = 13900000, Style = "newyork", No = 2,
                About = "It made buttons, then it made nothing, then a painter broke in and made it famous. Columns down the middle, windows the size of garage doors, and still a button between every floorboard.",
                Buy = "I'm keeping the buttons.", Night = "The freight elevator sighs, somewhere below...", Morning = "Good morning! There's paint on your sock again.", Dish = "Make dumplings from Canal Street", DishLine = "Forty for the price of a coffee.", Party = "Hang a show · $60", PartyLine = "Somebody bought the fire extinguisher. For nine hundred dollars." },
            new EuroHome { Key = "trabka", Name = "Kamienica pod Trąbką", Land = "krakow", Where = "Kraków, on the Main Square", What = "Merchant's house under the trumpet", Price = 6200000, Style = "polish", No = 3,
                About = "Vaults below, painted beams above, and every hour a man in the tower across the way plays you half a tune. The last owner spent forty years humming the end of it.",
                Buy = "I can live with half a tune.", Night = "He plays to the four sides of the world, and stops...", Morning = "Dzień dobry! The flower ladies are arguing already.", Dish = "Bake a poppy seed roll", DishLine = "More poppy than roll. That's the rule.", Party = "Open the cellar · $60", PartyLine = "Two poets, one cabaret, no survivors." },
            new EuroHome { Key = "halny", Name = "Willa Halny", Land = "krakow", Where = "The hills west of Kraków", What = "Log villa with a hot pool", Price = 7900000, Style = "polish", No = 4,
                About = "Whole spruces, no nails, and a carved sun over every window. When the mountain wind blows, people here do things they can't explain. The house just creaks.",
                Buy = "Let it blow.", Night = "The logs tick as they cool...", Morning = "Dzień dobry! There's a sheep on the porch.", Dish = "Fry smoked cheese with cranberries", DishLine = "It squeaks. That's how you know.", Party = "Call the highland band · $60", PartyLine = "Three fiddles and an axe dance. Nobody lost anything important." },
            new EuroHome { Key = "skala", Name = "Zamek na Skale", Land = "krakow", Where = "Eagles' Nests, north-west of Kraków", What = "Renaissance castle on a white rock", Price = 21500000, Style = "polish", No = 5,
                About = "Kings kept their prisoners here, and later a countess kept bees. Two floors of arcades round a yard full of swallows, and a cliff on every side but one.",
                Buy = "I'll need a longer driveway.", Night = "Wind in the arcades, an owl in the tower...", Morning = "Dzień dobry! Fog in the valley, and you above it.", Dish = "Roast a duck with apples", DishLine = "The apples do most of the work.", Party = "Light the courtyard · $60", PartyLine = "A polonaise, two by two, all the way round the arcades." },
            new EuroHome { Key = "kamienica", Name = "Kamienica pod Bazyliszkiem", Land = "warsaw", Where = "Warsaw, on the Old Town Market", What = "Painted merchant's house with a deep cellar", Price = 5400000, Style = "polish", No = 0,
                About = "In 1945 this house was a heap of bricks with a number on it. People carried it back up from paintings, one window at a time. The basilisk over the door is supposed to live in your cellar. Nobody's checked.",
                Buy = "I'll check the cellar myself.", Night = "The trumpeter plays once, and the square goes quiet...", Morning = "Dzień dobry! A pigeon is eating your geraniums.", Dish = "Fold pierogi", DishLine = "Pinch them shut like you mean it.", Party = "Give a name day party · $60", PartyLine = "They sang 'a hundred years' eleven times." },
            new EuroHome { Key = "zagiel", Name = "Żagiel 52", Land = "warsaw", Where = "Warsaw, 52 floors over the station", What = "Glass penthouse in the sail", Price = 11200000, Style = "polish", No = 1,
                About = "A whole floor of glass shaped like a sail, across the street from the palace nobody asked for. At night its red light looks straight into your bathroom. You'll wave.",
                Buy = "Does the glass open?", Night = "Trams like little toys, all the way down...", Morning = "Dzień dobry! The clouds are under you today.", Dish = "Fry pancakes with sweet cheese", DishLine = "Thin enough to read the news through.", Party = "Open the top floor · $60", PartyLine = "Somebody asked who lives in the palace. You said: pigeons and a cinema." },
            new EuroHome { Key = "dworek", Name = "Dworek Wierzbowy", Land = "warsaw", Where = "Mazovia, west of Warsaw", What = "White country manor with storks", Price = 7600000, Style = "polish", No = 2,
                About = "A white porch on four columns, a linden alley, and storks on the chimney who come back every spring and complain about the renovation. A quiet boy once learned piano in a house just like it.",
                Buy = "The storks stay, right?", Night = "Frogs, and the willows creaking...", Morning = "Dzień dobry! The storks have been up since four.", Dish = "Slow cook a hunter's stew", DishLine = "Three days on the stove. Day one doesn't count.", Party = "Light a bonfire · $60", PartyLine = "Sausages on sticks, and a guitar with four strings." },
            new EuroHome { Key = "andrassylakas", Name = "Andrássy Palota", Land = "budapest", Where = "Budapest, on the avenue", What = "Palace flat with a corner tower", Price = 6900000, Style = "hungarian", No = 0,
                About = "Four meters of ceiling, a tiled stove like a church, and a corner tower a composer used to throw his bad pages out of. The neighbors kept them. They're worth more than the flat.",
                Buy = "Does the stove still work?", Night = "The little yellow metro rumbling under the street...", Morning = "Jó reggelt! The opera singer downstairs is warming up.", Dish = "Stuff cabbage rolls", DishLine = "Make a big pot. It's better tomorrow, and best the day after.", Party = "Give a salon · $60", PartyLine = "Somebody played a czardas until the chandelier joined in." },
            new EuroHome { Key = "varhaz", Name = "Ház a Várban", Land = "budapest", Where = "Budapest, on Castle Hill", What = "Painted house over a wine cellar", Price = 8200000, Style = "hungarian", No = 1,
                About = "Yellow walls, a gate for carriages, and under the kitchen a door to the old caves. The wine down there has survived three sieges, mostly because nobody told the soldiers.",
                Buy = "And the caves come with it?", Night = "Bells from the church with the painted roof...", Morning = "Jó reggelt! You can see all of Pest from the end of your street.", Dish = "Cook fish soup", DishLine = "Red as a fire engine. Mind the bones.", Party = "Open the cellar · $60", PartyLine = "They found a bottle older than the country." },
            new EuroHome { Key = "rozsadomb", Name = "Rózsadombi Villa", Land = "budapest", Where = "Budapest, on the Rose Hill", What = "White villa over the river", Price = 13500000, Style = "hungarian", No = 2,
                About = "Everybody who ever was somebody in Budapest lived on this hill, or said they did. White walls, a round window, and roses a Turkish poet planted, or said he did.",
                Buy = "Send the bill down the hill.", Night = "All the bridges lit up like necklaces...", Morning = "Jó reggelt! There's mist on the island.", Dish = "Roll cottage cheese dumplings", DishLine = "Breadcrumbs, sour cream, sugar. Dinner and dessert at once.", Party = "Throw a garden party · $60", PartyLine = "A water polo team jumped in the fountain. In suits." },
            new EuroHome { Key = "tancicibyt", Name = "Tančící dům", Land = "prague", Where = "Prague, on the river", What = "Penthouse in the dancing towers", Price = 9800000, Style = "czech", No = 0,
                About = "Two towers, one glass, one stone, caught halfway through a dance. The windows are all at different heights, so nobody has ever managed to hang a curtain rail straight.",
                Buy = "Which one's leading?", Night = "Trams singing round the bend by the bridge...", Morning = "Dobré ráno! The whole castle's in your window.", Dish = "Roll bread dumplings", DishLine = "Steam them in a cloth, cut them with a thread. Never a knife.", Party = "Dance on the roof · $60", PartyLine = "The glass one swayed. Everybody swears it." },
            new EuroHome { Key = "trihousle", Name = "U Tří houslí", Land = "prague", Where = "Prague, under the castle", What = "Baroque house with three violins over the door", Price = 5600000, Style = "czech", No = 1,
                About = "Before there were numbers, houses had signs. Three violin makers lived here one after the other, and on full moons the neighbors say you still hear one of them tuning.",
                Buy = "Do the violins stay up? Good.", Night = "Somebody tuning a string, very softly...", Morning = "Dobré ráno! Gas lamps out, sun on the roofs.", Dish = "Fill plum dumplings", DishLine = "Whole plum, a sugar lump where the stone was, butter over everything.", Party = "Have the quartet up · $60", PartyLine = "They played until the lamp lighter complained." },
            new EuroHome { Key = "krkavec", Name = "Hrad Krkavec", Land = "prague", Where = "Bohemia, on the raven rock", What = "Castle on a rock, one road up", Price = 31000000, Style = "czech", No = 2,
                About = "A king built it to hide his crown jewels, and nobody ever took it: not the Hussites, not the Swedes, not the tax office. The well is seventy-eight meters deep. Don't drop your phone.",
                Buy = "I've always wanted a drawbridge.", Night = "Ravens settling on the big tower...", Morning = "Dobré ráno, my lord. There's fog in the valley and none up here.", Dish = "Roast a boar shoulder", DishLine = "Juniper, thyme, six hours. A castle has time.", Party = "Throw a knights' feast · $60", PartyLine = "Somebody rode a horse into the great hall. Again." },
            new EuroHome { Key = "hornchalet", Name = "Chalet Hörnli", Land = "zermatt", Where = "Zermatt, above the roofs", What = "Chalet with the Matterhorn in the window", Price = 14800000, Style = "swiss", No = 2,
                About = "A climber built it so he could look at the mountain he never got up. He looked for forty years and said it was better that way. The hot tub is newer.",
                Buy = "I'll take the mountain too.", Night = "Snow sliding off the roof, very slowly...", Morning = "Grüezi! The top's gone pink. Quick, look.", Dish = "Melt half a raclette wheel", DishLine = "Scrape. Eat. Scrape. There's no other step.", Party = "Fondue and the hot tub · $60", PartyLine = "Nobody could find their socks. It was minus twelve." },
            new EuroHome { Key = "zermattloft", Name = "Haus zur Matte", Land = "zermatt", Where = "Zermatt, on the river", What = "Old larch house by the Vispa", Price = 3400000, Style = "swiss", No = 3,
                About = "The beams were cut when Napoleon was a boy. The floor leans a little toward the river, so anything you drop is always found in the same corner.",
                Buy = "Leaning floor and all.", Night = "The river talking under the ice...", Morning = "Grüezi! The sleigh's going by, listen.", Dish = "Make älplermagronen", DishLine = "Macaroni, potatoes, cream, cheese, and apple sauce. Trust it.", Party = "Invite the ski teachers · $60", PartyLine = "They know every song. All the verses." },
            new EuroHome { Key = "marienflat", Name = "Haus zum Löwen", Land = "munich", Where = "Munich, by the Viktualienmarkt", What = "Old-town flat over the market", Price = 4900000, Style = "german", No = 4,
                About = "Somebody has lived over this door since 1390. The beams are the first ones. The bells of old St. Peter's are free of charge, every quarter of an hour.",
                Buy = "Bells included? Deal.", Night = "The bells. Then the bells again...", Morning = "Servus! They're putting up the stalls downstairs.", Dish = "Warm the white sausages", DishLine = "Never boil them. Sweet mustard. Done before noon or it doesn't count.", Party = "Invite the whole market · $60", PartyLine = "The cheese lady brought a wheel. A whole one." },
            new EuroHome { Key = "bogenvilla", Name = "Villa Bogenhausen", Land = "munich", Where = "Munich, on the high bank of the Isar", What = "Villa above the river", Price = 11500000, Style = "german", No = 5,
                About = "A painter built it, a conductor ruined himself in it, and a goalkeeper sold it. From the top window the Alps look close enough to touch when the south wind blows.",
                Buy = "I can see the Alps from here.", Night = "The river going over its stones...", Morning = "Servus! South wind today: headache, and a view.", Dish = "Make cheese spaetzle", DishLine = "More cheese. No, more. Now the onions.", Party = "Give a summer party · $60", PartyLine = "Somebody brought a tuba. Nobody minded." },
            new EuroHome { Key = "seevilla", Name = "Haus Eibsee", Land = "garmisch", Where = "Bavarian Alps, on the Eibsee", What = "Lake house with its own pier", Price = 8600000, Style = "german", No = 6,
                About = "A brewer built it for his wife, who only ever wanted to swim. The boathouse is hers too. The water is green, clear to the bottom, and never once warm.",
                Buy = "I'll take the house. And the cold water.", Night = "Little waves under the boathouse...", Morning = "Servus! The whole mountain's lying in the lake, upside down.", Dish = "Smoke a trout", DishLine = "Caught at six, smoked by eight. Horseradish. Nothing else.", Party = "Give a lake party · $60", PartyLine = "Everybody jumped in. Everybody screamed." },
            new EuroHome { Key = "almhuette", Name = "Gschwandtner Hütte", Land = "garmisch", Where = "Bavarian Alps, up on the alp", What = "Mountain house among the cows", Price = 3900000, Style = "german", No = 7,
                About = "You drive up with your ears popping. The stove is older than the road. From the bench by the door you see the race track, the Autobahn and three church towers, and hear only cowbells.",
                Buy = "Does it come with the cows?", Night = "One bell, far off. Then another...", Morning = "Griass di! There's a cow at the window. She does that.", Dish = "Make Kaiserschmarrn", DishLine = "Tear it, don't cut it. Sugar, plum jam, one pan, two forks.", Party = "Invite the whole alp · $60", PartyLine = "The dairyman yodeled. The next alp answered." },
        };
        /// The style a home is furnished in, and its number within it.
        public static (string, int) StyleOf(HomePlace h) => h.Kind == "euro" ? (All[h.K].Style, All[h.K].No) : (h.Kind, h.K);
        public static EuroHome Of(string key) => All.Find(h => h.Key == key);
    }

    public partial class Life
    {
        /// 0 for sale, 1 yours, 2 rented to vacationers.
        int FarHome(string key) => Save.farHomes.Find(h => h.key == key)?.bits ?? 0;
        void SetFarHome(string key, int state) { var h = Save.farHomes.Find(x => x.key == key); if (h == null) Save.farHomes.Add(h = new HomeUps { key = key }); h.bits = state; }

        static int FarNightly(EuroHome h) => h.Price / 180;
        string FarHomeUse(EuroHome h) => FarHome(h.Key) == 0 ? "You don't own it" : FarHome(h.Key) == 2 ? "Vacationers are staying here (take it off the rental site first)" : null;

        string FarHomeAbout(EuroHome h)
        {
            int st = FarHome(h.Key); string night = "$" + FarNightly(h).ToString("N0") + " a night.";
            return h.Name + ": " + h.About + " " + (st == 0 ? "$" + h.Price.ToString("N0") + ". Live in it, or rent it out for about " + night : st == 1 ? "Yours. A hidden stair goes down to your vault." : "Yours, rented to vacationers: about " + night);
        }

        /// The front doors of the homes in a city, and its counters where the country has food of its own.
        void WireFarHomes(Abroad.Land land, EuroCity city)
        {
            foreach (var home in EuroHome.All)
            {
                if (home.Land != land.Id || !city.Doors.TryGetValue(home.Key, out var d) || !d.Ok) continue;
                var h = home; var t = SpotThing(land.Root, "door" + h.Key, h.Name, d, new Vector3(2.2f, 2.6f, 1.2f));
                t.Add(new Act { Name = "About this home", Minutes = 0, OnDone = l => l.Toast(l.FarHomeAbout(h)) });
                t.Add(new Act { Name = "Buy " + h.Name + " · $" + h.Price.ToString("N0"), Minutes = 5, Line = h.Buy, Blocked = s => FarHome(h.Key) > 0 ? "It's yours" : !CanBuy(s, h.Price) ? ShortBy(s, h.Price) : null, OnDone = l => l.BuyFarHome(h) });
                t.Add(new Act { Name = "Sleep here tonight", Minutes = 480, Main = Need.Energy, Gain = 14, UntilFull = true, Pose = Pose.Lie, Asleep = true, Line = h.Night, Done = h.Morning, Blocked = s => FarHomeUse(h) });
                t.Add(new Act { Name = h.Dish, Minutes = 60, Main = Need.Hunger, Gain = 60, Also = new[] { (Need.Fun, 15f) }, Trains = Skill.Cooking, Xp = 50, Anim = "pickup", Line = h.DishLine, Blocked = s => FarHomeUse(h) });
                t.Add(new Act { Name = h.Party, Minutes = 90, Cost = 60, Main = Need.Social, Gain = 75, Also = new[] { (Need.Fun, 40f), (Need.Hunger, 25f) }, Trains = Skill.Charisma, Xp = 40, Anim = "victory", Line = h.PartyLine, Blocked = s => FarHomeUse(h) });
                t.Add(new Act { Name = "Shower and freshen up", Minutes = 20, Main = Need.Hygiene, Gain = 70, Also = new[] { (Need.Bladder, 60f) }, Anim = "idle", Line = "Much better.", Blocked = s => FarHomeUse(h) });
                t.Add(new Act { Name = "Rent it to vacationers", Minutes = 1, Blocked = s => FarHome(h.Key) == 0 ? "You don't own it" : FarHome(h.Key) == 2 ? "Already rented out" : null, OnDone = l => l.LetFarHome(h) });
                t.Add(new Act { Name = "Take it off the rental site", Minutes = 1, Blocked = s => FarHome(h.Key) != 2 ? "It isn't rented out" : null, OnDone = l => l.LetFarHome(h) });
                HomeDoorActs(t, h.Key);
            }
            if (!EuroFood.TryGetValue(Nation(land.Id), out var menu)) return;
            foreach (var (kind, d, name) in city.Counters)
            {
                if (!d.Ok || !menu.TryGetValue(kind, out var dishes)) continue;
                var t = SpotThing(land.Root, "counter" + kind + d.Door.x, name, d, new Vector3(2.2f, 2.4f, 1.2f));
                foreach (var f in dishes) t.Add(new Act { Name = f.Name + " · $" + f.Cost, Minutes = f.Minutes, Cost = f.Cost, Main = f.Main, Gain = f.Gain, Also = new[] { (f.Also, f.Too) }, Pose = f.Sit ? Pose.Sit : Pose.Stand, Anim = f.Sit ? null : "idle", Line = f.Line, Done = f.Done });
            }
        }

        void BuyFarHome(EuroHome h)
        {
            if (FarHome(h.Key) > 0 || !CanBuy(Save, h.Price)) return;
            PayBusiness(h.Price, h.Name); SetFarHome(h.Key, 1); JustBought(h.Key); Dash.PinsChanged(); Sfx("jingle_skill", 0.7f);
            if (You != null) Burst(You.Head, Shapes.Hex("#E0B330"));
            Toast(h.Name + " is yours! Sleep, cook and have friends over, or rent it to vacationers. There's a hidden stair down to your vault.");
        }

        /// Lists it for vacationers, or takes it back.
        void LetFarHome(EuroHome h)
        {
            int st = FarHome(h.Key); if (st == 0) return; SetFarHome(h.Key, st == 1 ? 2 : 1);
            Toast(st == 1 ? h.Name + " is listed: about $" + FarNightly(h).ToString("N0") + " a night, paid every morning." : h.Name + " is all yours again.");
        }

        /// Every morning at 9: rent from the homes you've listed around Europe.
        void FarHomesTick()
        {
            if (Save.minute < 9 * 60 + 4 || Save.farPaidDay == Save.day) return; Save.farPaidDay = Save.day; int total = 0, nights = 0; bool weekend = Save.day % 7 == 0 || Save.day % 7 >= 5;
            foreach (var h in EuroHome.All) if (FarHome(h.Key) == 2 && UnityEngine.Random.value < (weekend ? 0.95f : 0.7f)) { total += Mathf.RoundToInt(FarNightly(h) * (weekend ? 1.3f : 1f)); nights++; }
            if (total <= 0) return; Save.money += total;
            Toast("European vacation rentals: " + nights + (nights == 1 ? " home" : " homes") + " booked last night, +$" + total.ToString("N0") + ".");
        }

        // ---------- What they eat there ----------

        class Dish { public string Name, Line, Done; public int Cost, Minutes; public Need Main = Need.Hunger, Also = Need.Fun; public float Gain, Too = 8; public bool Sit = true; }

        /// Country, then the kind of counter (EuroCity.Counter).
        static readonly Dictionary<string, Dictionary<string, Dish[]>> EuroFood = new Dictionary<string, Dictionary<string, Dish[]>>
        {
            ["uk"] = new Dictionary<string, Dish[]>
            {
                ["pub"] = new[]
                {
                    new Dish { Name = "Pint of bitter", Cost = 7, Minutes = 25, Main = Need.Fun, Gain = 20, Also = Need.Social, Too = 18, Line = "Cheers!", Done = "Somebody explained cricket. It didn't help." },
                    new Dish { Name = "Sunday roast", Cost = 22, Minutes = 40, Gain = 66, Too = 14, Line = "Gravy on everything, please.", Done = "You could sleep right here." },
                    new Dish { Name = "Ploughman's lunch", Cost = 14, Minutes = 20, Gain = 42, Line = "A lot of cheese for one ploughman." },
                },
                ["tea"] = new[]
                {
                    new Dish { Name = "Pot of tea", Cost = 5, Minutes = 15, Main = Need.Energy, Gain = 16, Also = Need.Fun, Line = "Milk in last. Or first. Never mind." },
                    new Dish { Name = "Cream tea with two scones", Cost = 13, Minutes = 25, Gain = 32, Too = 18, Line = "Jam, then cream. Don't tell Devon." },
                    new Dish { Name = "Full afternoon tea", Cost = 45, Minutes = 60, Gain = 58, Too = 30, Line = "Little sandwiches with the crusts off.", Done = "You held your little finger out the whole time." },
                },
                ["haggis"] = new[]
                {
                    new Dish { Name = "Haggis, neeps and tatties", Cost = 17, Minutes = 30, Gain = 62, Too = 16, Line = "Don't ask. Just eat.", Done = "All right, that was wonderful." },
                    new Dish { Name = "Cullen skink", Cost = 12, Minutes = 20, Gain = 42, Line = "Smoked fish, cream, potatoes." },
                    new Dish { Name = "Cranachan", Cost = 9, Minutes = 15, Main = Need.Fun, Gain = 20, Also = Need.Hunger, Too = 18, Line = "Raspberries, oats, cream and a drop of the good stuff." },
                },
                ["whisky"] = new[]
                {
                    new Dish { Name = "A dram of ten year old", Cost = 11, Minutes = 20, Main = Need.Fun, Gain = 22, Also = Need.Social, Too = 14, Line = "Slàinte!", Done = "Peat, smoke, and something like a wet dog. Lovely." },
                    new Dish { Name = "Tasting flight of five", Cost = 38, Minutes = 45, Main = Need.Fun, Gain = 42, Also = Need.Social, Too = 26, Line = "Start on the left.", Done = "By the fifth you could taste the glen." },
                },
                ["chips"] = new[]
                {
                    new Dish { Name = "Fish and chips", Cost = 13, Minutes = 15, Gain = 52, Too = 12, Sit = false, Line = "Salt and vinegar? Yes please.", Done = "The paper's gone see-through." },
                    new Dish { Name = "Chips with curry sauce", Cost = 6, Minutes = 10, Gain = 28, Sit = false, Line = "Extra sauce." },
                },
                ["curry"] = new[]
                {
                    new Dish { Name = "Chicken tikka masala", Cost = 16, Minutes = 35, Gain = 60, Too = 16, Line = "And a garlic naan. Make it two." },
                    new Dish { Name = "Vindaloo", Cost = 17, Minutes = 35, Gain = 58, Too = 22, Line = "How hot can it be?", Done = "That hot." },
                },
                ["pie"] = new[]
                {
                    new Dish { Name = "Steak and ale pie", Cost = 9, Minutes = 10, Gain = 44, Sit = false, Line = "Straight out of the oven." },
                    new Dish { Name = "Sausage roll", Cost = 4, Minutes = 5, Gain = 20, Sit = false, Line = "Still warm." },
                    new Dish { Name = "Scotch egg", Cost = 6, Minutes = 5, Gain = 24, Sit = false, Line = "An egg in a coat." },
                },
            },
            ["japan"] = new Dictionary<string, Dish[]>
            {
                ["ramen"] = new[]
                {
                    new Dish { Name = "Tonkotsu ramen", Cost = 9, Minutes = 20, Gain = 60, Too = 14, Line = "Slurp. It's polite.", Done = "You drank the bowl dry. The cook bowed." },
                    new Dish { Name = "Gyoza, six of them", Cost = 5, Minutes = 10, Gain = 28, Too = 10, Line = "Crisp on one side only. That's the trick." },
                },
                ["sushi"] = new[]
                {
                    new Dish { Name = "Ten pieces, the chef's choice", Cost = 42, Minutes = 35, Gain = 52, Too = 34, Line = "He puts them down one at a time.", Done = "You'll never eat supermarket sushi again." },
                    new Dish { Name = "Tuna bowl", Cost = 14, Minutes = 15, Gain = 48, Too = 14, Line = "It was swimming this week." },
                },
                ["izakaya"] = new[]
                {
                    new Dish { Name = "Highball and small plates", Cost = 18, Minutes = 45, Main = Need.Fun, Gain = 30, Also = Need.Social, Too = 28, Line = "Kanpai!", Done = "The whole counter knows your name now." },
                    new Dish { Name = "Karaage chicken", Cost = 8, Minutes = 15, Gain = 36, Too = 10, Line = "Squeeze the lemon first." },
                },
                ["eggs"] = new[]
                {
                    new Dish { Name = "Five black eggs", Cost = 5, Minutes = 10, Gain = 34, Too = 16, Sit = false, Line = "Boiled in the volcano. The shell's black, the inside isn't.", Done = "Every egg is seven more years, they say. That's thirty-five." },
                    new Dish { Name = "Black egg soft ice cream", Cost = 4, Minutes = 8, Gain = 16, Too = 20, Sit = false, Line = "It tastes better than it smells up here." },
                },
                ["matcha"] = new[]
                {
                    new Dish { Name = "A bowl of matcha and a sweet", Cost = 9, Minutes = 20, Main = Need.Energy, Gain = 24, Also = Need.Fun, Too = 14, Line = "Turn the bowl twice, then drink." },
                    new Dish { Name = "Matcha soft ice cream", Cost = 4, Minutes = 10, Gain = 16, Too = 20, Sit = false, Line = "Very, very green." },
                },
                ["konbini"] = new[]
                {
                    new Dish { Name = "Salmon rice ball", Cost = 2, Minutes = 5, Gain = 18, Sit = false, Line = "Pull tab one, then two, then three." },
                    new Dish { Name = "Egg sandwich", Cost = 3, Minutes = 5, Gain = 22, Sit = false, Line = "Why is it this good?" },
                    new Dish { Name = "Hot can of coffee", Cost = 2, Minutes = 3, Main = Need.Energy, Gain = 16, Sit = false, Line = "It warms both hands." },
                },
                ["yakitori"] = new[]
                {
                    new Dish { Name = "Five skewers off the coals", Cost = 11, Minutes = 20, Gain = 44, Too = 14, Line = "Salt or sauce? Salt.", Done = "You stood in the smoke and didn't mind a bit." },
                    new Dish { Name = "Cold draft beer", Cost = 5, Minutes = 15, Main = Need.Fun, Gain = 22, Also = Need.Social, Too = 14, Line = "The glass comes out of the freezer." },
                },
            },
            ["netherlands"] = new Dictionary<string, Dish[]>
            {
                ["frites"] = new[]
                {
                    new Dish { Name = "Cone of fries with mayo", Cost = 6, Minutes = 10, Gain = 34, Too = 12, Sit = false, Line = "Ketchup? They look at you with pity." },
                    new Dish { Name = "Patatje oorlog", Cost = 7, Minutes = 12, Gain = 42, Too = 14, Sit = false, Line = "Mayo, satay sauce, onions. It means war fries." },
                },
                ["stroopwafel"] = new[]
                {
                    new Dish { Name = "Warm stroopwafel", Cost = 5, Minutes = 8, Gain = 24, Too = 18, Sit = false, Line = "The caramel runs down your sleeve." },
                    new Dish { Name = "Koffie verkeerd", Cost = 4, Minutes = 12, Main = Need.Energy, Gain = 24, Line = "Mostly milk. It means coffee wrong." },
                },
                ["pancake"] = new[]
                {
                    new Dish { Name = "Pancake the size of a wheel", Cost = 14, Minutes = 30, Gain = 60, Too = 16, Line = "Bacon and syrup. Don't argue.", Done = "You rolled out of there." },
                    new Dish { Name = "Poffertjes", Cost = 9, Minutes = 15, Gain = 36, Too = 20, Line = "Fifteen tiny ones, buried in sugar." },
                },
                ["browncafe"] = new[]
                {
                    new Dish { Name = "Small beer, big head", Cost = 4, Minutes = 20, Main = Need.Fun, Gain = 20, Also = Need.Social, Too = 18, Line = "Two fingers of foam, that's how it's done." },
                    new Dish { Name = "Bitterballen", Cost = 9, Minutes = 15, Gain = 32, Also = Need.Social, Too = 12, Line = "Wait. WAIT. They're lava inside.", Done = "You didn't wait." },
                },
                ["herring"] = new[]
                {
                    new Dish { Name = "Raw herring with onions", Cost = 5, Minutes = 6, Gain = 28, Sit = false, Line = "Head back, hold it by the tail." },
                    new Dish { Name = "Kibbeling", Cost = 8, Minutes = 10, Gain = 40, Too = 10, Sit = false, Line = "Fried cod, garlic sauce, a gull watching." },
                },
            },
            ["germany"] = new Dictionary<string, Dish[]>
            {
                ["currywurst"] = new[]
                {
                    new Dish { Name = "Currywurst with fries", Cost = 6, Minutes = 10, Gain = 48, Too = 12, Sit = false, Line = "Cut up, sauce, powder. Red and white on the fries?" },
                    new Dish { Name = "Double, extra hot", Cost = 9, Minutes = 12, Gain = 62, Too = 8, Sit = false, Line = "Level five. You signed for it.", Done = "You can't feel your face. Good." },
                },
                ["doner"] = new[]
                {
                    new Dish { Name = "Döner in bread", Cost = 7, Minutes = 10, Gain = 58, Too = 12, Sit = false, Line = "Garlic, herb, hot? All three. Always all three." },
                    new Dish { Name = "Dürüm and an ayran", Cost = 9, Minutes = 12, Gain = 64, Too = 14, Sit = false, Line = "Rolled tight. Pull the foil down as you go.", Done = "Invented in this city. Ask anybody." },
                },
                ["beer"] = new[]
                {
                    new Dish { Name = "Half a liter of Helles", Cost = 5, Minutes = 25, Gain = 10, Too = 26, Sit = true, Line = "Look them in the eye when you clink." },
                    new Dish { Name = "Pork knuckle and dumplings", Cost = 19, Minutes = 45, Gain = 82, Too = 20, Sit = true, Line = "Crackling all round. Bring an appetite.", Done = "You'll need to lie down now." },
                },
                ["pretzel"] = new[]
                {
                    new Dish { Name = "Butter pretzel", Cost = 3, Minutes = 5, Gain = 26, Too = 10, Sit = false, Line = "Still warm. Salt on the outside, butter in the middle." },
                    new Dish { Name = "Coffee and cherry cake", Cost = 8, Minutes = 25, Gain = 42, Too = 22, Sit = true, Line = "Three in the afternoon is cake time. It's the law, nearly.", Done = "Another slice? It would be rude not to." },
                },
                ["fish"] = new[]
                {
                    new Dish { Name = "Fischbrötchen", Cost = 5, Minutes = 8, Gain = 36, Too = 14, Sit = false, Line = "Herring, onion, bun. Mind the seagulls." },
                    new Dish { Name = "Pannfisch with mustard sauce", Cost = 18, Minutes = 40, Gain = 74, Too = 22, Sit = true, Line = "This morning it was still swimming.", Done = "Moin. That's how it's done." },
                },
                ["roast"] = new[]
                {
                    new Dish { Name = "Roast chicken and a liter", Cost = 24, Minutes = 50, Gain = 80, Too = 34, Sit = true, Line = "Half a bird and one very large glass. O'zapft is!" },
                    new Dish { Name = "Cheese dumplings with onions", Cost = 14, Minutes = 35, Gain = 72, Too = 24, Sit = true, Line = "Mountain cheese. It pulls strings as long as your arm.", Done = "Now you could climb something." },
                },
            },
            ["switzerland"] = new Dictionary<string, Dish[]>
            {
                ["rosti"] = new[]
                {
                    new Dish { Name = "Rösti with a fried egg and bacon", Cost = 24, Minutes = 12, Gain = 66, Too = 24, Sit = true, Line = "Potatoes, grated yesterday, fried today, turned once. Turn it twice and they revoke your residency.", Done = "A golden disc, gone. So's your afternoon." },
                    new Dish { Name = "The Bernese plate", Cost = 38, Minutes = 18, Gain = 84, Too = 30, Sit = true, Line = "Ham, tongue, bacon, beef, two sausages, beans, kraut. Invented in 1798 to celebrate a victory. They lost the war.", Done = "The beans are for balance." },
                },
                ["zibele"] = new[]
                {
                    new Dish { Name = "A square of onion tart", Cost = 8, Minutes = 5, Gain = 36, Too = 18, Sit = false, Line = "Farmers bring the onions in at five in the morning, plaited like hair.", Done = "Your breath now has its own canton." },
                },
                ["fondue"] = new[]
                {
                    new Dish { Name = "Cheese fondue for one", Cost = 34, Minutes = 45, Gain = 84, Too = 26, Sit = true, Line = "Lose your bread in the pot and you pay for the next bottle.", Done = "You lost it twice." },
                    new Dish { Name = "Raclette, until you say stop", Cost = 38, Minutes = 60, Gain = 96, Too = 30, Sit = true, Line = "Half a wheel, a hot iron, potatoes. Nobody ever says stop.", Done = "You said stop." },
                },
                ["swisscafe"] = new[]
                {
                    new Dish { Name = "Coffee and a gipfeli", Cost = 9, Minutes = 15, Gain = 30, Too = 18, Sit = true, Line = "It's not a croissant. Don't call it a croissant." },
                    new Dish { Name = "Hot chocolate, the real one", Cost = 11, Minutes = 20, Main = Need.Fun, Gain = 24, Also = Need.Social, Too = 14, Sit = true, Line = "The spoon stands up by itself." },
                },
                ["bratwurst"] = new[]
                {
                    new Dish { Name = "St. Gallen bratwurst and a bürli", Cost = 9, Minutes = 8, Gain = 50, Too = 12, Sit = false, Line = "Mustard? No. No mustard. We don't talk about mustard." },
                    new Dish { Name = "Rösti with a fried egg", Cost = 19, Minutes = 25, Gain = 72, Too = 14, Sit = true, Line = "Potatoes, butter, more butter, patience.", Done = "Now you're ready for a mountain." },
                },
            },
            ["czechia"] = new Dictionary<string, Dish[]>
            {
                ["gulas"] = new[]
                {
                    new Dish { Name = "Goulash with six dumplings", Cost = 11, Minutes = 30, Gain = 66, Too = 20, Sit = true, Line = "Six slices, no more, no less. My grandmother would come back from the grave.", Done = "You could sleep in that sauce." },
                    new Dish { Name = "Roast duck, cabbage, dumplings", Cost = 16, Minutes = 40, Gain = 74, Too = 24, Also = Need.Fun, Sit = true, Line = "Red cabbage, white cabbage, we don't argue here. We bring both." },
                    new Dish { Name = "A half liter of the good one", Cost = 3, Minutes = 15, Gain = 14, Too = 34, Also = Need.Fun, Sit = true, Line = "Cheaper than water. We've checked." },
                },
                ["trdelnik"] = new[]
                {
                    new Dish { Name = "Chimney cake, hot off the coals", Cost = 6, Minutes = 6, Gain = 36, Too = 24, Also = Need.Fun, Sit = false, Line = "Old Bohemian recipe! From about 2005. Don't tell anybody." },
                    new Dish { Name = "Honey cake and coffee", Cost = 8, Minutes = 20, Gain = 34, Too = 28, Also = Need.Energy, Sit = true, Line = "Ten layers. I counted them while I made it. Twice." },
                },
                ["klobasa"] = new[]
                {
                    new Dish { Name = "Grilled sausage, mustard, bread", Cost = 5, Minutes = 8, Gain = 48, Too = 12, Sit = false, Line = "Mustard's free. Napkins too. Standing up is how it's done." },
                    new Dish { Name = "Fried cheese in a bun", Cost = 5, Minutes = 8, Gain = 52, Too = 16, Sit = false, Line = "It's cheese. It's fried. It's in bread. Tartar sauce on top. You're welcome.", Done = "Three in the morning just got better." },
                },
                ["kavarna"] = new[]
                {
                    new Dish { Name = "Coffee and a corner by the window", Cost = 5, Minutes = 45, Gain = 18, Too = 30, Also = Need.Fun, Sit = true, Line = "Kafka sat there. Well. Somebody sat there and looked sad." },
                    new Dish { Name = "Little open sandwiches, four kinds", Cost = 9, Minutes = 20, Gain = 46, Too = 18, Also = Need.Social, Sit = true, Line = "Ham and egg, herring, potato salad, and one nobody's sure about." },
                },
            },
            ["spain"] = new Dictionary<string, Dish[]>
            {
                ["tapes"] = new[]
                {
                    new Dish { Name = "Patatas bravas", Cost = 5, Minutes = 6, Gain = 36, Too = 14, Sit = false, Line = "Potatoes, a hot sauce, a white sauce, and nobody will say what is in the hot one.", Done = "You could eat that every day. People do." },
                    new Dish { Name = "Garlic shrimp, still spitting", Cost = 9, Minutes = 6, Gain = 44, Too = 14, Sit = false, Line = "The dish arrives sounding like rain." },
                    new Dish { Name = "Ham, cut so thin you can read through it", Cost = 14, Minutes = 6, Gain = 40, Too = 12, Sit = false, Line = "He sharpened the knife for longer than he cut." },
                },
                ["paella"] = new[]
                {
                    new Dish { Name = "Seafood paella", Cost = 16, Minutes = 14, Gain = 62, Too = 16, Sit = true, Line = "The crust at the bottom is the best part. Fight for it.", Done = "You got the crust." },
                    new Dish { Name = "Black rice with squid", Cost = 15, Minutes = 14, Gain = 60, Too = 16, Sit = true, Line = "Your teeth will be black for an hour. So will everybody's." },
                },
                ["xurros"] = new[]
                {
                    new Dish { Name = "Churros and thick chocolate", Cost = 5, Minutes = 6, Gain = 34, Too = 18, Sit = false, Line = "You do not drink the chocolate. You excavate it.", Done = "There is sugar on your sleeve." },
                    new Dish { Name = "Crema catalana", Cost = 5, Minutes = 6, Gain = 30, Too = 14, Sit = false, Line = "Crack the top with the back of the spoon. That is most of the point." },
                },
                ["cafe"] = new[]
                {
                    new Dish { Name = "A cortado at the bar", Cost = 2, Minutes = 6, Gain = 10, Too = 22, Sit = false, Line = "Standing up. Sitting costs extra and takes an hour." },
                    new Dish { Name = "Iced horchata", Cost = 3, Minutes = 6, Gain = 16, Too = 12, Sit = false, Line = "Tiger nuts, sugar, cold. Do not ask how you milk a nut." },
                },
                ["pa"] = new[]
                {
                    new Dish { Name = "Bread with tomato and anchovies", Cost = 5, Minutes = 6, Gain = 38, Too = 10, Sit = false, Line = "Rub the tomato till there is nothing left but skin." },
                    new Dish { Name = "Bocadillo with potato omelette", Cost = 6, Minutes = 6, Gain = 46, Too = 10, Sit = false, Line = "Half a meter of bread. It is a snack." },
                },
            },
            ["norway"] = new Dictionary<string, Dish[]>
            {
                ["vaffel"] = new[]
                {
                    new Dish { Name = "Heart waffle with brown cheese", Cost = 7, Minutes = 6, Gain = 30, Too = 20, Sit = false, Line = "Five hearts, one slice of cheese that tastes of caramel and goat. Fold it. Never cut it.", Done = "You have become a person with opinions about brown cheese." },
                    new Dish { Name = "Black coffee, refilled without asking", Cost = 5, Minutes = 6, Gain = 12, Too = 22, Sit = true, Line = "They drink nine kilos of it a year each. You can hear it." },
                },
                ["polse"] = new[]
                {
                    new Dish { Name = "Hot dog in a potato flatbread", Cost = 5, Minutes = 4, Gain = 30, Too = 14, Sit = false, Line = "Raw onion, fried onion, mustard, shrimp salad. Yes, shrimp salad." },
                    new Dish { Name = "The one wrapped in bacon", Cost = 7, Minutes = 4, Gain = 38, Too = 16, Sit = false, Line = "It is midnight food, and it is not midnight. Nobody is judging." },
                },
                ["reker"] = new[]
                {
                    new Dish { Name = "A bag of shrimp on the quay", Cost = 19, Minutes = 16, Gain = 40, Too = 24, Sit = true, Line = "You peel them yourself, one by one, and throw the shells to the gulls, and it takes the whole evening. That is the point.", Done = "Your fingers will smell of this until Thursday." },
                    new Dish { Name = "Fish soup with everything in it", Cost = 17, Minutes = 12, Gain = 48, Too = 16, Sit = true, Line = "Cream, dill, salmon, and a mussel that opened just for you." },
                },
                ["farikal"] = new[]
                {
                    new Dish { Name = "Mutton in cabbage", Cost = 21, Minutes = 14, Gain = 60, Too = 14, Sit = true, Line = "Mutton, cabbage, pepper, water. Four things and three hours. It is the national dish and they voted on it twice." },
                    new Dish { Name = "Meatballs in brown gravy", Cost = 18, Minutes = 12, Gain = 56, Too = 16, Sit = true, Line = "With lingonberries and a pile of potatoes you could ski off." },
                },
                ["skolebolle"] = new[]
                {
                    new Dish { Name = "School bun with custard and coconut", Cost = 4, Minutes = 4, Gain = 26, Too = 20, Sit = false, Line = "Named after what mothers put in lunch boxes. Lucky, lucky children." },
                    new Dish { Name = "Cinnamon knot, warm", Cost = 4, Minutes = 4, Gain = 24, Too = 18, Sit = false, Line = "It uncurls. You follow it round to the middle, where it is best." },
                },
                ["laks"] = new[]
                {
                    new Dish { Name = "Salmon on rye with egg", Cost = 15, Minutes = 8, Gain = 42, Too = 14, Sit = true, Line = "It was in the fjord on Tuesday." },
                    new Dish { Name = "Cured salmon with mustard sauce", Cost = 18, Minutes = 10, Gain = 46, Too = 18, Sit = true, Line = "Two days under dill, sugar and salt, with a brick on top. The brick matters." },
                },
            },
            ["finland"] = new Dictionary<string, Dish[]>
            {
                ["korvapuusti"] = new[]
                {
                    new Dish { Name = "Cinnamon bun called a slapped ear", Cost = 5, Minutes = 4, Gain = 28, Too = 20, Sit = false, Line = "Cardamom in the dough, sugar on top. It really does look like an ear that's been slapped.", Done = "The coffee refill was free. You nodded. Everyone understood." },
                    new Dish { Name = "Filter coffee, very light", Cost = 3, Minutes = 4, Gain = 10, Too = 20, Sit = false, Line = "They drink more of this than anyone alive. It tastes like it was shown the bean." },
                },
                ["lohikeitto"] = new[]
                {
                    new Dish { Name = "Salmon soup", Cost = 16, Minutes = 12, Gain = 50, Too = 18, Sit = true, Line = "Cream, dill, potatoes, and a piece of rye bread so dark it absorbs the light.", Done = "You scraped the bowl. The cook saw, and almost smiled." },
                    new Dish { Name = "Fried vendace, a whole paper cone", Cost = 12, Minutes = 8, Gain = 38, Too = 20, Sit = true, Line = "Tiny fish, rye flour, garlic sauce. You eat the heads. You do." },
                },
                ["makkara"] = new[]
                {
                    new Dish { Name = "Grilled sausage with strong mustard", Cost = 6, Minutes = 4, Gain = 32, Too = 18, Sit = false, Line = "It's a vegetable here. People say so with a straight face." },
                    new Dish { Name = "Meat pie with everything, at midnight", Cost = 8, Minutes = 5, Gain = 46, Too = 14, Sit = false, Line = "Two sausages in a doughnut with cucumber mayonnaise. There are no witnesses." },
                },
                ["poro"] = new[]
                {
                    new Dish { Name = "Sautéed reindeer with mashed potatoes", Cost = 26, Minutes = 14, Gain = 60, Too = 16, Sit = true, Line = "Lingonberries on the side, sour, the way the winter likes it." },
                    new Dish { Name = "Bear, in a very small tin", Cost = 38, Minutes = 6, Gain = 20, Too = 22, Sit = true, Line = "It costs more than the plate. It tastes like a decision." },
                },
                ["karjalanpiirakka"] = new[]
                {
                    new Dish { Name = "Karelian pasty with egg butter", Cost = 4, Minutes = 4, Gain = 28, Too = 18, Sit = false, Line = "Rye crust thin as a letter, rice inside, crimped by somebody's grandmother at five this morning." },
                    new Dish { Name = "Blueberry pie with vanilla sauce", Cost = 7, Minutes = 6, Gain = 30, Too = 22, Sit = true, Line = "Picked in the woods, by hand. Anyone may. It's the law." },
                },
                ["salmiakki"] = new[]
                {
                    new Dish { Name = "A bag of salty licorice", Cost = 3, Minutes = 2, Gain = 4, Too = 12, Sit = false, Line = "It tastes like a tire that's been crying. The seller is watching your face. It's why they do this job.", Done = "You took another one. It's happening." },
                    new Dish { Name = "Ice cream, salmiakki flavor", Cost = 5, Minutes = 4, Gain = 14, Too = 18, Sit = false, Line = "Grey. Honest about it." },
                },
            },
            ["greece"] = new Dictionary<string, Dish[]>
            {
                ["gyros"] = new[]
                {
                    new Dish { Name = "Pork gyros, everything in it", Cost = 5, Minutes = 4, Gain = 40, Too = 22, Sit = false, Line = "Pork, tomato, onion, tzatziki, and chips inside the bread, because somebody here once had a very good idea.", Done = "You wore some of it. So does everyone who does it right." },
                    new Dish { Name = "Two souvlaki and a lemon", Cost = 7, Minutes = 5, Gain = 42, Too = 20, Sit = false, Line = "No plate. The lemon is the plate." },
                },
                ["koulouri"] = new[]
                {
                    new Dish { Name = "Koulouri with sesame", Cost = 1, Minutes = 2, Gain = 16, Too = 8, Sit = false, Line = "A bread ring the size of your head. Athens has walked to work holding one of these since the Ottomans." },
                    new Dish { Name = "Spinach pie, still too hot", Cost = 4, Minutes = 4, Gain = 30, Too = 16, Sit = false, Line = "You were told to wait. You didn't wait. Nobody has ever waited.", Done = "The roof of your mouth will forgive you by Tuesday." },
                },
                ["loukoumades"] = new[]
                {
                    new Dish { Name = "Loukoumades with honey and cinnamon", Cost = 6, Minutes = 8, Gain = 28, Too = 30, Sit = true, Line = "They gave these to the winners at Olympia. You didn't win anything, and here they are anyway." },
                    new Dish { Name = "Baklava, a slice like a paving stone", Cost = 6, Minutes = 7, Gain = 30, Too = 28, Sit = true, Line = "Thirty-three layers, one for each year. You counted eight before you stopped counting." },
                },
                ["moussaka"] = new[]
                {
                    new Dish { Name = "Moussaka", Cost = 14, Minutes = 16, Gain = 60, Too = 24, Sit = true, Line = "It's been resting since eleven. It's had a better day than you have.", Done = "The man asks if you liked it. He asks as if his mother's behind the door. She is." },
                    new Dish { Name = "Greek salad, no lettuce", Cost = 9, Minutes = 10, Gain = 36, Too = 20, Sit = true, Line = "If there's lettuce in it, leave the country. There's a brick of feta on it like a lid." },
                },
                ["santo"] = new[]
                {
                    new Dish { Name = "Tomato fritters and fava", Cost = 11, Minutes = 12, Gain = 38, Too = 22, Sit = true, Line = "The tomatoes here never get watered. They drink fog. You can taste how annoyed they were.", Done = "You'd fight someone for the last one. There's nobody at the table but you." },
                    new Dish { Name = "White aubergine, one cold Assyrtiko", Cost = 19, Minutes = 16, Gain = 34, Too = 32, Sit = true, Line = "The wine tastes of lemon, salt and volcano. That isn't poetry, that's the soil report." },
                },
                ["psari"] = new[]
                {
                    new Dish { Name = "Whatever they caught this morning", Cost = 28, Minutes = 18, Gain = 56, Too = 30, Sit = true, Line = "He brought it to the table so you could look it in the eye. Then lemon, oil, and the grill.", Done = "You ate the cheeks. The owner saw, and nodded." },
                    new Dish { Name = "Grilled octopus and ouzo", Cost = 16, Minutes = 14, Gain = 34, Too = 34, Sit = true, Line = "It hung on the line in the sun all day. Pour water in the glass and watch it turn into a cloud." },
                },
                ["frappe"] = new[]
                {
                    new Dish { Name = "Freddo espresso, and three hours", Cost = 4, Minutes = 20, Gain = 6, Too = 26, Sit = true, Line = "You don't drink it, you own the table with it. One coffee is worth one chair until sunset.", Done = "It's still not finished. That's correct." },
                    new Dish { Name = "Greek coffee, read afterwards", Cost = 3, Minutes = 10, Gain = 4, Too = 22, Sit = true, Line = "Turn the cup over. She looks in it for a long time and says: a trip. You're on a trip. She's never wrong." },
                },
            },
            ["croatia"] = new Dictionary<string, Dish[]>
            {
                ["strukli"] = new[]
                {
                    new Dish { Name = "Baked cheese štrukli", Cost = 9, Minutes = 11, Gain = 64, Too = 26, Sit = true, Line = "Dough, cheese, cream, more cream, oven. They call it a starter.", Done = "You called it a day." },
                },
                ["mlinci"] = new[]
                {
                    new Dish { Name = "Turkey with mlinci", Cost = 16, Minutes = 13, Gain = 76, Too = 28, Sit = true, Line = "Flat bread, broken up, soaked in what came off the turkey. It's what lasagna wants to be on Sundays.", Done = "Every grandmother in Zagreb just nodded." },
                },
                ["kremsnita"] = new[]
                {
                    new Dish { Name = "A cream slice from Samobor", Cost = 4, Minutes = 5, Gain = 34, Too = 26, Sit = true, Line = "Seven centimeters of custard between two sheets of nothing. It wobbles when a tram goes by.", Done = "A tram went by." },
                },
                ["burek"] = new[]
                {
                    new Dish { Name = "Burek with cheese, off the tray", Cost = 3, Minutes = 5, Gain = 34, Too = 16, Sit = false, Line = "Cut with scissors, weighed, wrapped in paper that's see-through before you reach the door.", Done = "There's yogurt with it. There's always yogurt with it." },
                },
                ["cevapi"] = new[]
                {
                    new Dish { Name = "Ten ćevapi and too much onion", Cost = 9, Minutes = 8, Gain = 46, Too = 22, Sit = true, Line = "Little grilled sausages in warm bread. The red stuff is ajvar. Put the red stuff on everything.", Done = "You said ten was too many. There are none left." },
                    new Dish { Name = "Black risotto", Cost = 16, Minutes = 14, Gain = 44, Too = 26, Sit = true, Line = "Cuttlefish ink. Don't smile at anyone for an hour." },
                },
                ["skampi"] = new[]
                {
                    new Dish { Name = "Scampi alla buzara", Cost = 24, Minutes = 18, Gain = 48, Too = 32, Sit = true, Line = "Garlic, wine, breadcrumbs and your hands. The napkin's a bib. Everybody's wearing one.", Done = "The bread was for the sauce. You see that now." },
                    new Dish { Name = "Oysters from Ston, one lemon", Cost = 18, Minutes = 8, Gain = 26, Too = 30, Sit = true, Line = "They were in the sea at breakfast, thirty miles up the road. The Emperor used to have them sent." },
                },
                ["rozata"] = new[]
                {
                    new Dish { Name = "Rozata, the wobbly one", Cost = 6, Minutes = 6, Gain = 24, Too = 28, Sit = true, Line = "Custard, caramel, and a rose liqueur that only this town makes." },
                    new Dish { Name = "Candied orange peel, a paper cone", Cost = 4, Minutes = 3, Gain = 16, Too = 20, Sit = false, Line = "Arancini. They boil the peel for three days so that nothing gets thrown away." },
                },
                ["sladoled"] = new[]
                {
                    new Dish { Name = "Two scoops, bitter orange and fig", Cost = 4, Minutes = 4, Gain = 16, Too = 26, Sit = false, Line = "It's melting. Everything you own is about to smell of figs." },
                },
                ["kava"] = new[]
                {
                    new Dish { Name = "Kava s mlijekom, one hour", Cost = 3, Minutes = 20, Gain = 6, Too = 26, Sit = true, Line = "Coffee isn't a drink here, it's an appointment. Yours is with the street.", Done = "Two people you don't know sat down. Now you know them." },
                    new Dish { Name = "Bevanda, red wine and water", Cost = 4, Minutes = 10, Gain = 6, Too = 24, Sit = true, Line = "Half wine, half water. The old men will tell you which half goes in first. All of them, differently." },
                },
            },
            ["serbia"] = new Dictionary<string, Dish[]>
            {
                ["cevapi"] = new[]
                {
                    new Dish { Name = "Ten ćevapi, onion, warm somun", Cost = 7, Minutes = 8, Gain = 46, Too = 22, Sit = true, Line = "\"Everything on it?\" It isn't a question.", Done = "You'll taste the onion on Thursday. It's Monday." },
                    new Dish { Name = "Karađorđeva schnitzel", Cost = 12, Minutes = 14, Gain = 58, Too = 24, Sit = true, Line = "Rolled up, stuffed with cream, breaded and fried. It's as long as your arm.", Done = "Somebody at the next table clapped." },
                },
                ["burek"] = new[]
                {
                    new Dish { Name = "A quarter of burek and yogurt", Cost = 3, Minutes = 5, Gain = 40, Too = 18, Sit = false, Line = "Seven in the morning, meat or cheese, eaten standing up with everybody who hasn't been to bed.", Done = "The yogurt's to drink. All of it. In one go, if your grandmother's watching." },
                },
                ["pljeskavica"] = new[]
                {
                    new Dish { Name = "Pljeskavica with kajmak", Cost = 5, Minutes = 5, Gain = 52, Too = 22, Sit = false, Line = "A burger the size of a steering wheel. Point at the toppings. Point at all of them.", Done = "There's kajmak on your ear." },
                },
                ["riba"] = new[]
                {
                    new Dish { Name = "Fish soup by the river", Cost = 11, Minutes = 12, Gain = 44, Too = 26, Sit = true, Line = "Red, hot, made in a cauldron by a man who's been stirring since the eighties." },
                    new Dish { Name = "Smederevka with soda", Cost = 4, Minutes = 12, Gain = 6, Too = 26, Sit = true, Line = "White wine and fizzy water. It's called a špricer and it's how the afternoon disappears." },
                },
                ["palacinke"] = new[]
                {
                    new Dish { Name = "Pancake, chocolate and biscuits", Cost = 4, Minutes = 4, Gain = 34, Too = 28, Sit = false, Line = "Folded in four, thick as a book. \"Plazma?\" Yes. Always Plazma." },
                    new Dish { Name = "Krempita, a brick of cream", Cost = 5, Minutes = 6, Gain = 36, Too = 28, Sit = true, Line = "Eleven centimeters of custard. There's no elegant way in.", Done = "You went in from the side. It came out of the other one." },
                },
                ["kafa"] = new[]
                {
                    new Dish { Name = "Domestic coffee and a cube of lokum", Cost = 3, Minutes = 20, Gain = 4, Too = 28, Sit = true, Line = "You don't stir it. You wait. The fortune's in the bottom of the cup.", Done = "The waitress looks in your cup. \"Travel,\" she says. \"And money. And a tall man with a problem.\"" },
                },
                ["rakija"] = new[]
                {
                    new Dish { Name = "One plum brandy, for health", Cost = 3, Minutes = 5, Gain = 4, Too = 24, Sit = true, Line = "Look them in the eye. \"Živeli!\" If you don't look, it's seven years of something.", Done = "Your chest is a fireplace." },
                    new Dish { Name = "Quince, then honey, then plum", Cost = 9, Minutes = 14, Gain = 6, Too = 34, Sit = true, Line = "\"That's three.\" \"That's breakfast.\"" },
                },
            },
            ["romania"] = new Dictionary<string, Dish[]>
            {
                ["mici"] = new[]
                {
                    new Dish { Name = "Five mici, mustard and bread", Cost = 6, Minutes = 8, Gain = 48, Too = 24, Sit = false, Line = "No skin, no fork, no questions. You can smell the smoke from the tram.", Done = "There's mustard on your sleeve. There's mustard on everyone's sleeve." },
                },
                ["covrigi"] = new[]
                {
                    new Dish { Name = "A hot covrig with poppy seeds", Cost = 1, Minutes = 3, Gain = 22, Too = 16, Sit = false, Line = "Through a hole in the wall, straight out of the oven, for the price of nothing.", Done = "You bought one. You're going back for another. Everybody does." },
                },
                ["sarmale"] = new[]
                {
                    new Dish { Name = "Sarmale, polenta and sour cream", Cost = 10, Minutes = 16, Gain = 60, Too = 28, Sit = true, Line = "Cabbage rolls the size of a thumb. If they're bigger, somebody's grandmother is ashamed.", Done = "The hot pepper on the side wasn't decoration." },
                },
                ["papanasi"] = new[]
                {
                    new Dish { Name = "Papanași with cherries", Cost = 7, Minutes = 8, Gain = 44, Too = 34, Sit = true, Line = "A doughnut wearing a smaller doughnut for a hat, under a landslide of cream.", Done = "You said you'd share. You didn't." },
                    new Dish { Name = "Coffee and the paper", Cost = 3, Minutes = 14, Gain = 4, Too = 24, Sit = true, Line = "Strong, small and with an opinion about the government." },
                },
                ["ciorba"] = new[]
                {
                    new Dish { Name = "Tripe soup, garlic and vinegar", Cost = 6, Minutes = 10, Gain = 42, Too = 22, Sit = true, Line = "The cure. For what? For last night.", Done = "You feel brave. And you smell of it." },
                    new Dish { Name = "Bean soup in a loaf of bread", Cost = 6, Minutes = 11, Gain = 50, Too = 26, Sit = true, Line = "The bowl's edible. The lid's edible. Leave the spoon." },
                },
                ["tuica"] = new[]
                {
                    new Dish { Name = "One țuică, warm, with pepper", Cost = 3, Minutes = 5, Gain = 4, Too = 26, Sit = true, Line = "Plums, twice through the still. \"Noroc!\" That means luck. You'll want some.", Done = "Your ears are hot." },
                    new Dish { Name = "Pălincă from a plastic bottle", Cost = 5, Minutes = 8, Gain = 4, Too = 32, Sit = true, Line = "No label. That's how you know it's the good one.", Done = "The man who poured it just told you his life story. You told him yours." },
                },
            },
            ["turkey"] = new Dictionary<string, Dish[]>
            {
                ["simit"] = new[]
                {
                    new Dish { Name = "A simit, still warm", Cost = 1, Minutes = 3, Gain = 20, Too = 14, Sit = false, Line = "Bread, sesame, a hole. Five hundred years without an update.", Done = "A seagull's following you now." },
                },
                ["doner"] = new[]
                {
                    new Dish { Name = "Döner in half a loaf", Cost = 5, Minutes = 7, Gain = 50, Too = 22, Sit = false, Line = "He sharpens the knife while looking at you. It's a greeting.", Done = "The napkin was symbolic." },
                },
                ["baklava"] = new[]
                {
                    new Dish { Name = "Six pieces of pistachio baklava", Cost = 7, Minutes = 8, Gain = 36, Too = 34, Sit = true, Line = "Forty layers. Hold it to your ear when you bite. It should crunch.", Done = "You've got syrup on your phone." },
                },
                ["cay"] = new[]
                {
                    new Dish { Name = "Tea in a tulip glass", Cost = 1, Minutes = 8, Gain = 4, Too = 22, Sit = true, Line = "No milk. Never milk. Put the spoon across the top or he'll keep bringing it.", Done = "That was your fourth. You didn't order any of them." },
                    new Dish { Name = "Turkish coffee, and your future", Cost = 4, Minutes = 14, Gain = 4, Too = 28, Sit = true, Line = "Turn the cup over. The lady at the next table's already leaning in.", Done = "She sees a journey, a bird and somebody with a mustache. Could be anyone here." },
                },
                ["kebap"] = new[]
                {
                    new Dish { Name = "Adana kebab, properly hot", Cost = 11, Minutes = 16, Gain = 60, Too = 30, Sit = true, Line = "Eight inches of lamb on a sword, with a pepper that's been waiting for you.", Done = "You can't feel your lips. The waiter's proud of you." },
                    new Dish { Name = "Iskender, with the butter poured at the table", Cost = 13, Minutes = 16, Gain = 64, Too = 30, Sit = true, Line = "He says stop when it's enough. He doesn't stop." },
                },
            },
            ["estonia"] = new Dictionary<string, Dish[]>
            {
                ["kilu"] = new[]
                {
                    new Dish { Name = "A sprat sandwich with an egg on it", Cost = 5, Minutes = 4, Gain = 30, Too = 14, Sit = false, Line = "Black bread, butter, small fish, half an egg. Breakfast, lunch and a national symbol.", Done = "You smell faintly of sea. Nobody here minds." },
                    new Dish { Name = "The day's catch, whole, looking at you", Cost = 19, Minutes = 14, Gain = 60, Too = 28, Sit = true, Line = "Baltic flounder with dill. She's smoked it over alder since four this morning.", Done = "It was looking at you. It isn't now." },
                },
                ["leib"] = new[]
                {
                    new Dish { Name = "Black bread with garlic", Cost = 6, Minutes = 6, Gain = 28, Too = 16, Sit = true, Line = "Fried rye fingers and enough garlic to clear a tram.", Done = "You'll be sitting alone on the train. Bliss." },
                    new Dish { Name = "Elk soup from a clay bowl", Cost = 11, Minutes = 12, Gain = 56, Too = 26, Sit = true, Line = "No spoons. The waitress says the Middle Ages didn't have them either.", Done = "You drank an elk." },
                },
                ["kaneel"] = new[]
                {
                    new Dish { Name = "A cinnamon bun the size of a cat", Cost = 5, Minutes = 5, Gain = 34, Too = 20, Sit = true, Line = "Twisted, buttered, twisted again. Eat it from the outside in, like a coward, or from the middle.", Done = "You went for the middle." },
                },
            },
            ["latvia"] = new Dictionary<string, Dish[]>
            {
                ["pelmeni"] = new[]
                {
                    new Dish { Name = "A bowl of dumplings by weight", Cost = 6, Minutes = 7, Gain = 48, Too = 22, Sit = true, Line = "Take a scoop. Take another. The lady at the till's seen worse than you.", Done = "Four hundred and twelve grams. She nodded. That's respect." },
                },
                ["zirni"] = new[]
                {
                    new Dish { Name = "Gray peas with bacon", Cost = 8, Minutes = 9, Gain = 52, Too = 22, Sit = true, Line = "It's peas. It's gray. It's Christmas in a bowl and they eat it all year.", Done = "The bowl's empty. You've got to finish them or you'll cry all next year. You're safe." },
                    new Dish { Name = "A dance with your beer", Cost = 10, Minutes = 40, Gain = 20, Too = 46, Sit = true, Line = "Somebody's got a violin and there's a circle forming. It's formed. You're in it.", Done = "You know four steps now. There were five." },
                },
                ["balzams"] = new[]
                {
                    new Dish { Name = "Black balsam, neat", Cost = 6, Minutes = 5, Gain = 4, Too = 22, Sit = true, Line = "Twenty-four herbs, forty-five percent, one pharmacist in 1752 who meant well.", Done = "It tastes like a forest with a grudge." },
                    new Dish { Name = "Black balsam in hot blackcurrant", Cost = 8, Minutes = 8, Gain = 10, Too = 30, Sit = true, Line = "This is how you're meant to drink it. Nobody tells you till after the first one." },
                },
            },
            ["lithuania"] = new Dictionary<string, Dish[]>
            {
                ["cepelinai"] = new[]
                {
                    new Dish { Name = "Two zeppelins with sour cream", Cost = 9, Minutes = 12, Gain = 66, Too = 24, Sit = true, Line = "Potato on the outside, meat in the middle, cream and bacon all over. They're named after airships. They don't fly.", Done = "Neither do you, now." },
                },
                ["saltibar"] = new[]
                {
                    new Dish { Name = "Cold pink soup", Cost = 6, Minutes = 6, Gain = 40, Too = 26, Sit = true, Line = "Beetroot, kefir, dill. Yes, it's supposed to be that color. No, nothing's wrong with it.", Done = "Your mouth's pink. Everybody's mouth is pink. It's July somewhere." },
                },
                ["kibinai"] = new[]
                {
                    new Dish { Name = "A hot lamb pastry from Trakai", Cost = 5, Minutes = 4, Gain = 44, Too = 18, Sit = false, Line = "Folded by hand, like a letter. The people who brought it came as bodyguards six hundred years ago and stayed for lunch.", Done = "Crumbs. Evidence. Crumbs." },
                    new Dish { Name = "A pint of dark, and garlic bread with cheese", Cost = 9, Minutes = 20, Gain = 24, Too = 30, Sit = true, Line = "Order one plate for four people, they said. You're one people.", Done = "You're four people." },
                },
            },
            ["luxembourg"] = new Dictionary<string, Dish[]>
            {
                ["bouneschlupp"] = new[]
                {
                    new Dish { Name = "Green bean soup with a sausage in it", Cost = 12, Minutes = 10, Gain = 56, Too = 24, Sit = true, Line = "The national soup. You can say the name after two bowls. Not before.", Done = "Bouneschlupp. BOUNESCHLUPP. They're applauding." },
                },
                ["gromper"] = new[]
                {
                    new Dish { Name = "Three potato fritters off the iron", Cost = 6, Minutes = 5, Gain = 40, Too = 18, Sit = false, Line = "Hot, crisp, with apple sauce. There's a queue. It's worth the queue.", Done = "You joined the queue again." },
                },
                ["kachkeis"] = new[]
                {
                    new Dish { Name = "Runny cheese on dark bread", Cost = 7, Minutes = 7, Gain = 36, Too = 18, Sit = true, Line = "It's cheese that gave up being solid. With mustard. Trust them.", Done = "You licked the knife. The banker next to you did too." },
                    new Dish { Name = "Hot chocolate on a spoon", Cost = 9, Minutes = 8, Gain = 24, Too = 28, Sit = true, Line = "A wooden spoon with a cube on it, a cup of hot milk, a view of the Grand Duke's front door.", Done = "He came out. He waved. Your mustache is chocolate." },
                },
            },
            ["liechtenstein"] = new Dictionary<string, Dish[]>
            {
                ["knopfle"] = new[]
                {
                    new Dish { Name = "Cheese dumplings with applesauce", Cost = 23, Minutes = 12, Gain = 70, Too = 26, Sit = true, Line = "Three cheeses, fried onions, and applesauce on the side. On the SIDE. Though nobody's watching.", Done = "You mixed it in. The entire country knows." },
                },
                ["ribel"] = new[]
                {
                    new Dish { Name = "A pan of ribel with elderberry jam", Cost = 14, Minutes = 9, Gain = 46, Too = 20, Sit = true, Line = "Cornmeal, milk, patience. Farmers ate it from one pan with a line drawn down the middle.", Done = "You crossed the line. It's been a good line." },
                    new Dish { Name = "Coffee and a slice of nut tart", Cost = 11, Minutes = 8, Gain = 30, Too = 26, Sit = true, Line = "The man at the next table's either a banker, a farmer or the prince. Hard to tell. Same jacket.", Done = "It was the prince." },
                },
            },
            ["slovakia"] = new Dictionary<string, Dish[]>
            {
                ["halusky"] = new[]
                {
                    new Dish { Name = "Dumplings in sheep cheese, with bacon", Cost = 9, Minutes = 10, Gain = 64, Too = 26, Sit = true, Line = "Potato dumplings, bryndza, bacon fat over the top. There's a world championship. The women's team won it.", Done = "You'd have come ninth." },
                    new Dish { Name = "A jug of žinčica to go with it", Cost = 3, Minutes = 4, Gain = 12, Too = 12, Sit = true, Line = "It's what's left of the milk after the cheese. It's sour. It's good for you. It's looking at you.", Done = "Good for you. You've been told." },
                },
                ["lokse"] = new[]
                {
                    new Dish { Name = "A potato pancake with goose fat", Cost = 4, Minutes = 4, Gain = 38, Too = 16, Sit = false, Line = "Rolled like a cigar, eaten like a secret. St Martin's season, though nobody checks.", Done = "Goose fat to the elbow." },
                },
                ["rozky"] = new[]
                {
                    new Dish { Name = "Two crescents: one poppy, one walnut", Cost = 5, Minutes = 5, Gain = 32, Too = 22, Sit = true, Line = "A C is poppy, a horseshoe is walnut. Emperors had them sent by coach.", Done = "You had both. As did the emperors." },
                },
            },
            ["slovenia"] = new Dictionary<string, Dish[]>
            {
                ["struklji"] = new[]
                {
                    new Dish { Name = "Rolled dumplings with tarragon", Cost = 8, Minutes = 8, Gain = 48, Too = 22, Sit = true, Line = "There are seventy kinds. She makes six. The other sixty-four are other people's mistakes.", Done = "Tarragon. Who knew. She knew." },
                },
                ["klobasa"] = new[]
                {
                    new Dish { Name = "A sausage with mustard and a roll", Cost = 7, Minutes = 5, Gain = 50, Too = 18, Sit = false, Line = "Pork, garlic, a wooden stick through each end. It's got a protected name and an exact number of grams.", Done = "It went to space once. An astronaut took it. You're in good company." },
                },
                ["gibanica"] = new[]
                {
                    new Dish { Name = "A slice of layer cake, all eight layers", Cost = 6, Minutes = 7, Gain = 40, Too = 28, Sit = true, Line = "Poppy, cheese, walnut, apple, then the whole thing over again. It isn't a cake. It's a geology.", Done = "You reached the bottom layer. It's poppy." },
                    new Dish { Name = "Coffee at the bend in the river", Cost = 3, Minutes = 12, Gain = 10, Too = 24, Sit = true, Line = "Everyone in Ljubljana's sitting on this bank. It's Tuesday. They all have jobs.", Done = "Nobody went back to theirs. You didn't either." },
                },
            },
            ["bosnia"] = new Dictionary<string, Dish[]>
            {
                ["bcevapi"] = new[]
                {
                    new Dish { Name = "Ten in a bun, with onions and kaymak", Cost = 7, Minutes = 8, Gain = 66, Too = 28, Sit = true, Line = "Ten. Not five. Five's for children and people from elsewhere. Yogurt to drink. Don't ask for ketchup.", Done = "Somebody at the next table asked for ketchup. You both watched him leave." },
                },
                ["pita"] = new[]
                {
                    new Dish { Name = "A quarter wheel of burek from under the coals", Cost = 5, Minutes = 6, Gain = 56, Too = 24, Sit = true, Line = "Meat is burek. Everything else is pie. Say 'cheese burek' here and it goes quiet.", Done = "You said it right. You were given seconds." },
                },
                ["bkafa"] = new[]
                {
                    new Dish { Name = "Bosnian coffee, a copper pot and a cube of lokum", Cost = 3, Minutes = 10, Gain = 14, Too = 34, Sit = true, Line = "Pour the water, not the coffee. Dip the sugar, bite it, then sip. It isn't Turkish coffee. It's ten minutes longer.", Done = "That was coffee. Everything before was a hot drink." },
                },
            },
            ["montenegro"] = new Dictionary<string, Dish[]>
            {
                ["njprsut"] = new[]
                {
                    new Dish { Name = "Smoked ham and cheese from Njeguši", Cost = 12, Minutes = 9, Gain = 58, Too = 28, Sit = true, Line = "Sea air from one side, mountain air from the other, smoke in the middle. The ham's better traveled than you are.", Done = "The plate was for four. There was one of you." },
                },
                ["kacamak"] = new[]
                {
                    new Dish { Name = "Kačamak, stirred for an hour", Cost = 7, Minutes = 10, Gain = 70, Too = 24, Sit = true, Line = "Potato, cornmeal, cheese, cream, and a man with one very big arm.", Done = "You need to lie down. There's a proverb about that. Several." },
                },
                ["riba"] = new[]
                {
                    new Dish { Name = "Carp from Lake Skadar with prunes", Cost = 15, Minutes = 12, Gain = 66, Too = 28, Sit = true, Line = "Smoked on the lake, stewed with prunes and quince. Sounds wrong. Has sounded wrong for four hundred years.", Done = "It isn't wrong." },
                },
            },
            ["albania"] = new Dictionary<string, Dish[]>
            {
                ["byrek"] = new[]
                {
                    new Dish { Name = "Byrek with spinach and gjizë", Cost = 2, Minutes = 5, Gain = 48, Too = 22, Sit = false, Line = "Forty layers. She counted them once, out loud, to make a point to her daughter-in-law.", Done = "Flakes on your shirt, your shoes and a passing dog." },
                },
                ["tave"] = new[]
                {
                    new Dish { Name = "Tavë kosi: lamb baked in yogurt", Cost = 10, Minutes = 13, Gain = 76, Too = 30, Sit = true, Line = "Lamb, rice, a whole sea of yogurt, oven till it rises. It's the national dish, and it knows it.", Done = "You've been adopted. That's how it works." },
                },
                ["alkafe"] = new[]
                {
                    new Dish { Name = "A macchiato, very short, for one hour", Cost = 1, Minutes = 12, Gain = 8, Too = 30, Sit = true, Line = "Most cafés per head of any country on earth. You're supporting that.", Done = "The waiter nodded. In Albania that can mean no." },
                },
            },
            ["north macedonia"] = new Dictionary<string, Dish[]>
            {
                ["tavce"] = new[]
                {
                    new Dish { Name = "Beans baked in a clay dish", Cost = 5, Minutes = 9, Gain = 58, Too = 24, Sit = true, Line = "Tavče gravče. Friday food. The beans are from Tetovo, and nobody's allowed to say otherwise.", Done = "You could hear the dish ticking as it cooled. So could you." },
                },
                ["kebapi"] = new[]
                {
                    new Dish { Name = "Ten kebapi, two peppers, one bread", Cost = 6, Minutes = 8, Gain = 66, Too = 26, Sit = true, Line = "In the Old Bazaar they only ask how many. The menu is a number.", Done = "Ten was right. Twelve would've been righter." },
                },
                ["ajvar"] = new[]
                {
                    new Dish { Name = "Ajvar on warm bread", Cost = 3, Minutes = 5, Gain = 34, Too = 22, Sit = true, Line = "Red peppers, roasted, peeled, stirred for four hours by three generations in one yard.", Done = "Every balcony in the country smells of this in September." },
                },
            },
            ["kosovo"] = new Dictionary<string, Dish[]>
            {
                ["makiato"] = new[]
                {
                    new Dish { Name = "One macchiato, the best there is", Cost = 1, Minutes = 8, Gain = 8, Too = 32, Sit = true, Line = "Everyone who's been here says so, and then they go home and complain about coffee for ten years.", Done = "You've just ruined every other coffee for yourself." },
                },
                ["flija"] = new[]
                {
                    new Dish { Name = "A slice of flija with honey", Cost = 5, Minutes = 12, Gain = 58, Too = 26, Sit = true, Line = "Forty layers, baked one at a time under a hot iron lid, by somebody sitting on a very small stool.", Done = "Four hours to bake. Four minutes, you." },
                },
                ["qebapa"] = new[]
                {
                    new Dish { Name = "Qebapa in a warm bun", Cost = 4, Minutes = 6, Gain = 56, Too = 24, Sit = true, Line = "With onion, pepper and a yogurt. The bun was in the oven when you walked in.", Done = "The man nodded. High praise." },
                },
            },
            ["bulgaria"] = new Dictionary<string, Dish[]>
            {
                ["banitsa"] = new[]
                {
                    new Dish { Name = "Banitsa and a glass of boza", Cost = 2, Minutes = 5, Gain = 48, Too = 22, Sit = false, Line = "Cheese, eggs, pastry, butter. At New Year there's a fortune baked inside. It's March. Chew carefully anyway.", Done = "You found a slip of paper. It says 'travel'. It always says travel." },
                },
                ["shopska"] = new[]
                {
                    new Dish { Name = "Shopska salad and a small rakia", Cost = 6, Minutes = 9, Gain = 38, Too = 30, Sit = true, Line = "White, green and red: the flag, with onions. You drink the rakia with the salad. Not after. With.", Done = "You nodded for more. Here that means no. You shook your head. There it is." },
                },
                ["kebapche"] = new[]
                {
                    new Dish { Name = "Three kebapche with lyutenitsa", Cost = 5, Minutes = 8, Gain = 64, Too = 24, Sit = true, Line = "Cumin, smoke, a paper plate. The mustard's for looks.", Done = "Tripled your week's cumin." },
                },
            },
            ["moldova"] = new Dictionary<string, Dish[]>
            {
                ["placinta"] = new[]
                {
                    new Dish { Name = "A plăcintă with cheese and dill", Cost = 3, Minutes = 6, Gain = 50, Too = 24, Sit = false, Line = "Bigger than the plate, on purpose. If it fits the plate, somebody's grandmother has failed.", Done = "You folded it twice. Still bigger than the plate." },
                },
                ["mamaliga"] = new[]
                {
                    new Dish { Name = "Mămăligă with cheese, cream and pork", Cost = 8, Minutes = 11, Gain = 74, Too = 26, Sit = true, Line = "Cut it with a string, never a knife. Knives are for bread. This is family.", Done = "String marks on your heart." },
                },
                ["zeama"] = new[]
                {
                    new Dish { Name = "Zeamă: chicken soup, sour, with noodles", Cost = 5, Minutes = 8, Gain = 56, Too = 28, Sit = true, Line = "For colds, for grief, and for the morning after a wedding. It's always the morning after a wedding.", Done = "You were cured of something. You weren't told what." },
                },
            },
            ["malta"] = new Dictionary<string, Dish[]>
            {
                ["pastizz"] = new[]
                {
                    new Dish { Name = "Two pastizzi and a glass of tea", Cost = 2, Minutes = 5, Gain = 44, Too = 22, Sit = false, Line = "One ricotta, one pea. Forty cents each and the best thing on the island. The tea's got condensed milk in and comes in a glass, because it always has.", Done = "Flakes everywhere. That's how you know where locals have been." },
                },
                ["fenek"] = new[]
                {
                    new Dish { Name = "Rabbit stewed in red wine", Cost = 14, Minutes = 20, Gain = 84, Too = 30, Sit = true, Line = "The knights banned hunting rabbits. The Maltese have been eating rabbit ever since, on principle.", Done = "Principles taste of garlic and bay." },
                },
                ["lampuki"] = new[]
                {
                    new Dish { Name = "Lampuki pie", Cost = 10, Minutes = 15, Gain = 70, Too = 26, Sit = true, Line = "Dolphinfish, spinach, olives, a lid. Only in autumn, when they come past and hide under palm leaves the fishermen float out for them.", Done = "It never saw the leaf coming. Neither did you." },
                },
            },
            ["cyprus"] = new Dictionary<string, Dish[]>
            {
                ["halloumi"] = new[]
                {
                    new Dish { Name = "Grilled halloumi and watermelon", Cost = 6, Minutes = 7, Gain = 42, Too = 28, Sit = true, Line = "Hot, salty, squeaky. Cold, sweet, dripping. Whoever thought of it should run something bigger than a grill.", Done = "It squeaked. You squeaked back." },
                },
                ["sheftalia"] = new[]
                {
                    new Dish { Name = "Sheftalia in a pita", Cost = 7, Minutes = 10, Gain = 72, Too = 26, Sit = true, Line = "Small sausages with no skin worth mentioning, parsley, onion, lemon, a pita the size of a slipper.", Done = "Both halves of the city claim it. You had one from each. Diplomacy." },
                },
                ["cykafe"] = new[]
                {
                    new Dish { Name = "Coffee from hot sand", Cost = 2, Minutes = 6, Gain = 6, Too = 30, Sit = true, Line = "The pot's pushed round in the sand till it rises three times. Order it the way they call it on the side you're standing on.", Done = "A neighbor turned your cup over and read it. A journey, she says. By the look of it, by air." },
                },
            },
            ["andorra"] = new Dictionary<string, Dish[]>
            {
                ["trinxat"] = new[]
                {
                    new Dish { Name = "Trinxat with bacon and a herring", Cost = 10, Minutes = 13, Gain = 74, Too = 26, Sit = true, Line = "Cabbage and potato, mashed, then fried like it owed somebody money. Mountain food. There's a reason they're all still up here.", Done = "You could cross a pass on that." },
                },
                ["escudella"] = new[]
                {
                    new Dish { Name = "Escudella: soup, then what was in it", Cost = 12, Minutes = 16, Gain = 82, Too = 28, Sit = true, Line = "First the broth with pasta. Then a tray with everything that made the broth. They cook it in the square in January, in a pot you could park in.", Done = "Second course: the first course, explained." },
                },
                ["xocolata"] = new[]
                {
                    new Dish { Name = "Hot chocolate, spoon standing", Cost = 5, Minutes = 7, Gain = 32, Too = 34, Sit = true, Line = "Thick enough to ski on. A cloud of cream. Churros to shovel with.", Done = "The spoon's still standing." },
                },
            },
            ["san marino"] = new Dictionary<string, Dish[]>
            {
                ["piadina"] = new[]
                {
                    new Dish { Name = "Piadina with squacquerone and rocket", Cost = 6, Minutes = 7, Gain = 56, Too = 26, Sit = true, Line = "Flatbread off the iron, cheese that won't stand up, rocket that will. Fold. Lean forward.", Done = "You leaned forward. A tourist didn't. Look at his shirt." },
                },
                ["trecime"] = new[]
                {
                    new Dish { Name = "A slice of Tre Monti cake", Cost = 4, Minutes = 6, Gain = 30, Too = 32, Sit = true, Line = "Wafers and hazelnut chocolate, as many layers as the republic's got centuries. Nearly.", Done = "Seventeen centuries, four bites." },
                },
                ["nidi"] = new[]
                {
                    new Dish { Name = "Rondine nests, baked", Cost = 12, Minutes = 16, Gain = 78, Too = 28, Sit = true, Line = "Pasta rolled round ham and cheese, cut, stood up, baked under white sauce till they look like swallows' nests. The swallows aren't consulted.", Done = "The nest's empty. So's the next one." },
                },
            },
            ["belarus"] = new Dictionary<string, Dish[]>
            {
                ["draniki"] = new[]
                {
                    new Dish { Name = "Draniki with sour cream", Cost = 5, Minutes = 8, Gain = 64, Too = 26, Sit = true, Line = "Potato, grated by hand, fried. This country has three hundred potato dishes and this is why it stopped at three hundred.", Done = "A bit of knuckle in every batch. That's the secret." },
                },
                ["machanka"] = new[]
                {
                    new Dish { Name = "Machanka: pancakes to dip in pork gravy", Cost = 8, Minutes = 12, Gain = 82, Too = 28, Sit = true, Line = "A stack of pancakes, a pot of gravy with ribs in it. No cutlery. Cutlery would only slow you down.", Done = "Pot's clean. You could see your face in it." },
                },
                ["syrniki"] = new[]
                {
                    new Dish { Name = "Syrniki with bilberries", Cost = 5, Minutes = 7, Gain = 44, Too = 30, Sit = true, Line = "Curd cheese cakes, fried, still soft in the middle, berries from a forest a grandmother won't name.", Done = "You asked which forest. She changed the subject." },
                },
            },
            ["russia"] = new Dictionary<string, Dish[]>
            {
                ["pelmeni"] = new[]
                {
                    new Dish { Name = "Pelmeni with sour cream and vinegar", Cost = 6, Minutes = 9, Gain = 72, Too = 26, Sit = true, Line = "Folded by hand, frozen on a windowsill, boiled for eight minutes. A family makes four hundred on a Sunday and argues the whole time.", Done = "You found one without filling. That's the lucky one." },
                },
                ["borscht"] = new[]
                {
                    new Dish { Name = "Borscht, black bread, a spoon of smetana", Cost = 5, Minutes = 9, Gain = 60, Too = 28, Sit = true, Line = "Beetroot, and everything the beetroot met on the way. Ask six people whose dish it is and then leave quickly.", Done = "Your shirt's got a spot. Everyone's shirt has a spot." },
                },
                ["blini"] = new[]
                {
                    new Dish { Name = "Blini with salmon roe", Cost = 12, Minutes = 8, Gain = 50, Too = 34, Sit = true, Line = "Thin as a letter, a spoon of orange beads, butter. Roll it, don't cut it. They'd see you.", Done = "Pop, pop, pop." },
                },
            },
            ["ukraine"] = new Dictionary<string, Dish[]>
            {
                ["varenyky"] = new[]
                {
                    new Dish { Name = "Varenyky with potato and fried onion", Cost = 5, Minutes = 8, Gain = 64, Too = 28, Sit = true, Line = "Folded this morning by three women behind the glass, who are also deciding who you should marry.", Done = "They've decided." },
                },
                ["borshch"] = new[]
                {
                    new Dish { Name = "Borshch with garlic buns and salo", Cost = 6, Minutes = 9, Gain = 66, Too = 28, Sit = true, Line = "Every family's got a recipe and all the others are wrong. The power's flickering. The pot's on gas. The pot doesn't care.", Done = "Second bowl came without your asking." },
                },
                ["cutlet"] = new[]
                {
                    new Dish { Name = "Chicken Kyiv", Cost = 11, Minutes = 13, Gain = 80, Too = 30, Sit = true, Line = "Careful with the first cut. There's butter in there under pressure. Wear the napkin high.", Done = "It got the ceiling. There's a row of marks up there. You're in good company." },
                },
            },
            ["brazil"] = new Dictionary<string, Dish[]>
            {
                ["feijoada"] = new[]
                {
                    new Dish { Name = "Feijoada completa", Cost = 12, Minutes = 20, Gain = 86, Too = 30, Sit = true, Line = "Black beans, five kinds of pork, orange slices, kale, a small glass of something. It's Saturday. After this it's also Sunday.", Done = "You've been told to lie down. Everybody else is." },
                },
                ["acai"] = new[]
                {
                    new Dish { Name = "Açaí with banana and granola", Cost = 5, Minutes = 5, Gain = 42, Too = 26, Sit = true, Line = "Purple, frozen, and it comes in a bowl the size of a helmet. The guy next to you has two.", Done = "Your tongue will be purple until Thursday." },
                },
                ["pastel"] = new[]
                {
                    new Dish { Name = "Pastel and cold sugar cane juice", Cost = 4, Minutes = 5, Gain = 46, Too = 24, Sit = false, Line = "The pastel's all air on one side and lava on the other. Which side is a secret.", Done = "It was the lava side." },
                },
            },
            ["mexico"] = new Dictionary<string, Dish[]>
            {
                ["pastor"] = new[]
                {
                    new Dish { Name = "Three tacos al pastor", Cost = 4, Minutes = 8, Gain = 52, Too = 30, Sit = false, Line = "The pork spins, the knife flashes, and a piece of pineapple flies three meters and lands in your taco. He didn't look.", Done = "Three was wrong. The number is never three." },
                    new Dish { Name = "A plate of ten and an horchata", Cost = 11, Minutes = 16, Gain = 92, Too = 38, Sit = true, Line = "Ten small tacos on a plastic plate, four salsas in a row. The green one's a liar.", Done = "You trusted the green one. You know better now." },
                },
                ["cochinita"] = new[]
                {
                    new Dish { Name = "Cochinita pibil from the ground", Cost = 9, Minutes = 18, Gain = 80, Too = 30, Sit = true, Line = "Pork in orange and achiote, wrapped in a banana leaf, buried since last night. Pink onions on top.", Done = "Doña Mari watched until the plate was clean. That's the law." },
                },
                ["aguachile"] = new[]
                {
                    new Dish { Name = "Aguachile, properly hot", Cost = 14, Minutes = 14, Gain = 58, Too = 32, Sit = true, Line = "Shrimp, lime, cucumber, and a green that means it. You've ninety seconds before your ears notice.", Done = "You can't feel your lips. Best thing you've ever eaten." },
                    new Dish { Name = "A whole fish, tikin xic", Cost = 22, Minutes = 26, Gain = 88, Too = 26, Sit = true, Line = "Split open, painted red, grilled over coconut husks with your feet in the sand.", Done = "The cat got the head. That was the deal." },
                },
            },
            ["thailand"] = new Dictionary<string, Dish[]>
            {
                ["padthai"] = new[]
                {
                    new Dish { Name = "Pad thai from the big wok", Cost = 3, Minutes = 8, Gain = 58, Too = 28, Sit = true, Line = "Noodles, egg, tamarind, a squeeze of lime. She's made four hundred today. Yours took fifty seconds.", Done = "She looked at your plate, then at you, and gave you the thumbs-up of a lifetime." },
                    new Dish { Name = "Pad kra pao, \"Thai spicy\"", Cost = 4, Minutes = 9, Gain = 64, Too = 24, Sit = true, Line = "\"Spicy?\" she says. You say yes. She says it again, slower.", Done = "You cried. A child brought you a tissue. You went back for more." },
                },
                ["boatnoodle"] = new[]
                {
                    new Dish { Name = "Five bowls of boat noodles", Cost = 5, Minutes = 12, Gain = 76, Too = 28, Sit = true, Line = "Each one's three bites. You stack the bowls. The record on the wall is thirty-eight.", Done = "Your tower had a lean to it. Applause anyway." },
                },
                ["mangorice"] = new[]
                {
                    new Dish { Name = "Mango with sticky rice", Cost = 4, Minutes = 8, Gain = 44, Too = 36, Sit = false, Line = "Cold mango, warm rice, salty coconut cream. Somebody worked this out centuries ago and nobody's improved it.", Done = "You scraped the banana leaf. Everyone does. There's no shame here." },
                    new Dish { Name = "Cha yen in a bag", Cost = 2, Minutes = 3, Gain = 16, Too = 22, Sit = false, Line = "Orange tea, too much milk, a bag, a straw, a rubber band. It hangs from your finger like a goldfish." },
                },
            },
            ["australia"] = new Dictionary<string, Dish[]>
            {
                ["meatpie"] = new[]
                {
                    new Dish { Name = "Meat pie with sauce", Cost = 4, Minutes = 5, Gain = 48, Too = 24, Sit = false, Line = "Hot enough to be a weapon. You bite the lid, you burn your lip, you do it again.", Done = "Sauce on the shirt. You're a local now." },
                    new Dish { Name = "The Tiger: pie, mash, peas, gravy", Cost = 9, Minutes = 10, Gain = 72, Too = 30, Sit = true, Line = "There's a crater in the mash and the gravy's a lake. You eat round the shore first.", Done = "You didn't leave a pea. A sailor would've been proud." },
                },
                ["barra"] = new[]
                {
                    new Dish { Name = "Barramundi and chips", Cost = 14, Minutes = 18, Gain = 78, Too = 30, Sit = true, Line = "Crisp skin, lemon, chips in paper. Four gulls have formed a committee.", Done = "They got one chip. It was the best chip. They knew." },
                    new Dish { Name = "A bucket of prawns", Cost = 18, Minutes = 16, Gain = 60, Too = 34, Sit = true, Line = "You peel, you dip, you pile the heads. Nobody talks. Prawns are serious." },
                },
                ["lamington"] = new[]
                {
                    new Dish { Name = "Lamington", Cost = 3, Minutes = 4, Gain = 24, Too = 28, Sit = false, Line = "Sponge, chocolate, coconut on everything within a meter.", Done = "You found coconut in your pocket. It's not from today." },
                    new Dish { Name = "Flat white", Cost = 4, Minutes = 4, Gain = 14, Too = 22, Sit = false, Line = "It isn't a latte. Please don't say it's a latte." },
                },
            },
            ["iceland"] = new Dictionary<string, Dish[]>
            {
                ["pylsa"] = new[]
                {
                    new Dish { Name = "Hot dog with everything", Cost = 6, Minutes = 3, Gain = 34, Too = 24, Sit = false, Line = "Lamb, mostly. Raw onion, fried onion, sweet mustard, remoulade. Say eina með öllu and you're practically from here.", Done = "You're back in the queue. So is everyone." },
                    new Dish { Name = "Two hot dogs, no conversation", Cost = 11, Minutes = 4, Gain = 52, Too = 22, Sit = false, Line = "It's minus four and there's a wind off the harbor. This is the warmest thing in Iceland that isn't a hole in the ground." },
                },
                ["kjotsupa"] = new[]
                {
                    new Dish { Name = "Lamb soup", Cost = 22, Minutes = 14, Gain = 56, Too = 18, Sit = true, Line = "Lamb, turnip, one potato, and a second bowl for nothing, because sending you out hungry would be a crime.", Done = "You had the second bowl. They'd have been worried otherwise." },
                    new Dish { Name = "Rye bread baked in a hot spring", Cost = 9, Minutes = 6, Gain = 26, Too = 14, Sit = true, Line = "They bury the pot in the sand and dig it up tomorrow. It tastes like cake that's read a lot of books." },
                },
                ["skyr"] = new[]
                {
                    new Dish { Name = "Skyr with blueberries and cream", Cost = 9, Minutes = 5, Gain = 34, Too = 18, Sit = true, Line = "It isn't yogurt. Do not say yogurt. It's a cheese that's been to therapy." },
                    new Dish { Name = "Ice cream, in a snowstorm", Cost = 7, Minutes = 6, Gain = 24, Too = 24, Sit = false, Line = "Nobody here has ever seen the connection between ice cream and the weather." },
                },
                ["hakarl"] = new[]
                {
                    new Dish { Name = "Fermented shark, with a shot of brennivín", Cost = 14, Minutes = 3, Gain = 4, Too = 20, Sit = false, Line = "It was in the ground all summer. It smells like a cleaning cupboard, and tastes like the cupboard won.", Done = "You swallowed it. The old man in the corner raised his glass a centimeter." },
                    new Dish { Name = "Dried fish with butter", Cost = 12, Minutes = 6, Gain = 24, Too = 14, Sit = false, Line = "You hit it with a hammer first. Then it's a crisp. Then it's a fish again." },
                },
                ["snudur"] = new[]
                {
                    new Dish { Name = "Cinnamon bun the size of a steering wheel", Cost = 7, Minutes = 6, Gain = 38, Too = 22, Sit = false, Line = "Pink icing, chocolate icing, or an argument about it." },
                    new Dish { Name = "Sourdough and whipped butter", Cost = 6, Minutes = 4, Gain = 24, Too = 14, Sit = false, Line = "The oven's been on since four. So has the baker's playlist." },
                },
                ["plokkfiskur"] = new[]
                {
                    new Dish { Name = "Fish stew in the pan it was made in", Cost = 28, Minutes = 14, Gain = 58, Too = 20, Sit = true, Line = "Cod, potatoes, butter, more butter, and rye bread to go after what's left.", Done = "There's nothing left. You checked the pan twice." },
                    new Dish { Name = "Lobster soup from a plastic cup", Cost = 18, Minutes = 8, Gain = 42, Too = 22, Sit = false, Line = "The harbor's three meters away. So was the lobster, on Tuesday." },
                },
            },
            ["portugal"] = new Dictionary<string, Dish[]>
            {
                ["nata"] = new[]
                {
                    new Dish { Name = "Two custard tarts, still warm", Cost = 3, Minutes = 6, Gain = 30, Too = 20, Sit = false, Line = "Cinnamon first, then sugar. Then a second one, because the first was too fast.", Done = "There is pastry on your shirt. Everybody here has pastry on their shirt." },
                    new Dish { Name = "A bica and a tart at the counter", Cost = 3, Minutes = 6, Gain = 22, Too = 22, Sit = false, Line = "The coffee is the size of an eyelid and it works." },
                },
                ["ginja"] = new[]
                {
                    new Dish { Name = "Cherry liqueur in a chocolate cup", Cost = 2, Minutes = 4, Gain = 8, Too = 26, Sit = false, Line = "With the cherry or without? With. Then you eat the glass." },
                },
                ["bacalhau"] = new[]
                {
                    new Dish { Name = "Salt cod with eggs and straw potatoes", Cost = 14, Minutes = 14, Gain = 60, Too = 16, Sit = true, Line = "There are a thousand recipes for cod. This is the one people fight about.", Done = "That was number 412." },
                    new Dish { Name = "Octopus with smashed potatoes", Cost = 17, Minutes = 14, Gain = 62, Too = 16, Sit = true, Line = "They hit the potatoes once, hard, and then forgave them with olive oil." },
                },
                ["sardinha"] = new[]
                {
                    new Dish { Name = "Grilled sardines on bread", Cost = 7, Minutes = 8, Gain = 46, Too = 16, Sit = false, Line = "Eat the fish, then the bread that caught everything that fell off it." },
                    new Dish { Name = "Clams with garlic and coriander", Cost = 12, Minutes = 10, Gain = 44, Too = 18, Sit = true, Line = "The clams are an excuse. The sauce is the meal." },
                },
                ["bifana"] = new[]
                {
                    new Dish { Name = "A bifana, extra mustard", Cost = 4, Minutes = 5, Gain = 42, Too = 12, Sit = false, Line = "Pork, garlic, wine, a roll. The pan has not been empty since 1982.", Done = "It dripped. It always drips." },
                    new Dish { Name = "A prego with an egg on it", Cost = 7, Minutes = 6, Gain = 50, Too = 12, Sit = false, Line = "Steak in bread. Some people have it for dessert, after lobster." },
                },
                ["arroz"] = new[]
                {
                    new Dish { Name = "Seafood rice, loose like soup", Cost = 18, Minutes = 16, Gain = 64, Too = 18, Sit = true, Line = "It comes in the pot. You go back to the pot. That is the rule." },
                    new Dish { Name = "Garlic shrimp and buttered toast", Cost = 14, Minutes = 10, Gain = 48, Too = 18, Sit = true, Line = "The toast disappears first. Order more toast." },
                },
                ["francesinha"] = new[]
                {
                    new Dish { Name = "A francesinha", Cost = 12, Minutes = 14, Gain = 78, Too = 18, Sit = true, Line = "Steak, ham, two sausages, cheese, an egg, and a sauce nobody will explain.", Done = "You need to sit here for a while. That is normal." },
                },
                ["tripas"] = new[]
                {
                    new Dish { Name = "Tripe, the way they do it here", Cost = 11, Minutes = 14, Gain = 58, Too = 12, Sit = true, Line = "The city gave the good meat to the ships and ate this. It got a nickname and a recipe." },
                    new Dish { Name = "Caldo verde with corn bread", Cost = 5, Minutes = 8, Gain = 40, Too = 12, Sit = true, Line = "Potato, cabbage cut like hair, one slice of sausage. Only one. It is a matter of principle." },
                },
            },
            ["emirates"] = new Dictionary<string, Dish[]>
            {
                ["shawarma"] = new[]
                {
                    new Dish { Name = "Chicken shawarma, extra garlic", Cost = 4, Minutes = 5, Gain = 44, Too = 12, Sit = false, Line = "He shaves it off the spit so fast you can't see the knife.", Done = "You smell of garlic till Thursday. Worth it." },
                    new Dish { Name = "Falafel wrap and pickles", Cost = 3, Minutes = 5, Gain = 38, Too = 12, Sit = false, Line = "Crunch first. Then heat. Then pickle." },
                },
                ["karak"] = new[]
                {
                    new Dish { Name = "Karak tea in a paper cup", Cost = 1, Minutes = 10, Gain = 10, Too = 26, Also = Need.Social, Sit = false, Line = "Cardamom, milk, a frightening amount of sugar." },
                    new Dish { Name = "Karak and a hot paratha", Cost = 3, Minutes = 12, Gain = 34, Too = 24, Sit = false, Line = "They bring it to the car if you flash your lights.", Done = "One dirham of tea and the whole evening's better." },
                },
                ["mezze"] = new[]
                {
                    new Dish { Name = "Mezze for the table", Cost = 26, Minutes = 60, Gain = 72, Too = 24, Also = Need.Social, Sit = true, Line = "Hummus, moutabal, tabbouleh, and then the actual food comes." },
                    new Dish { Name = "Lamb ouzi on saffron rice", Cost = 38, Minutes = 75, Gain = 90, Too = 20, Also = Need.Fun, Sit = true, Line = "It arrives on a tray two people carry.", Done = "You can't get up. Nobody expects you to." },
                },
                ["dates"] = new[]
                {
                    new Dish { Name = "Dates filled with almonds", Cost = 9, Minutes = 5, Gain = 24, Too = 22, Sit = false, Line = "Twelve kinds. He makes you try nine." },
                    new Dish { Name = "Camel milk ice cream", Cost = 6, Minutes = 8, Gain = 22, Too = 20, Also = Need.Fun, Sit = false, Line = "Salted caramel. The camel had nothing to say about it." },
                },
            },
            ["usa"] = new Dictionary<string, Dish[]>
            {
                ["buffet"] = new[]
                {
                    new Dish { Name = "The all you can eat buffet", Cost = 29, Minutes = 30, Gain = 96, Too = 34, Sit = true, Line = "Crab legs, pancakes, prime rib, a chocolate fountain with a guard. There's a strategy and the man next to you has a diagram.", Done = "You've beaten the house. You can't stand up, but you've beaten it." },
                },
                ["diner"] = new[]
                {
                    new Dish { Name = "Steak and eggs at any hour", Cost = 9, Minutes = 14, Gain = 74, Too = 28, Sit = true, Line = "It's four in the afternoon or four in the morning. The booth's pink, the coffee's endless, the waitress calls you baby.", Done = "\"More coffee, baby?\" It was already poured." },
                },
                ["yardlong"] = new[]
                {
                    new Dish { Name = "A frozen drink a yard long", Cost = 18, Minutes = 6, Gain = 20, Too = 36, Sit = false, Line = "Three feet of slush in a plastic Eiffel tower with a strap, so you can wear it.", Done = "Your brain's frozen, and you're wearing a tower." },
                },
                ["slice"] = new[]
                {
                    new Dish { Name = "Plain slice, folded", Cost = 4, Minutes = 5, Gain = 42, Too = 14, Sit = false, Line = "Fold it. A fork is a confession.", Done = "The oil ran down your wrist. That's how you know." },
                    new Dish { Name = "Square slice, burnt corner", Cost = 6, Minutes = 8, Gain = 52, Too = 16, Sit = false, Line = "The corner. Always ask for the corner." },
                },
                ["hotdog"] = new[]
                {
                    new Dish { Name = "Two dogs, everything", Cost = 7, Minutes = 6, Gain = 48, Too = 14, Sit = false, Line = "Mustard, onions, a cart older than you are.", Done = "You ate both before the light changed." },
                    new Dish { Name = "Pretzel, too much salt", Cost = 4, Minutes = 5, Gain = 28, Too = 8, Sit = false, Line = "It's holding up the whole city, that salt." },
                },
                ["pastrami"] = new[]
                {
                    new Dish { Name = "Pastrami on rye", Cost = 24, Minutes = 25, Gain = 82, Too = 20, Sit = true, Line = "They cut it by hand and give you the first piece to argue about.", Done = "You need help standing up. Nobody here offers." },
                    new Dish { Name = "Matzo ball soup", Cost = 10, Minutes = 18, Gain = 52, Too = 22, Also = Need.Fun, Sit = true, Line = "Sinker or floater. Families have split over it." },
                },
                ["bagel"] = new[]
                {
                    new Dish { Name = "Everything bagel, schmear", Cost = 5, Minutes = 6, Gain = 46, Too = 18, Sit = false, Line = "It's the water. Everyone will tell you it's the water.", Done = "Seeds on your coat until March." },
                    new Dish { Name = "Coffee, regular", Cost = 3, Minutes = 4, Gain = 10, Too = 30, Sit = false, Line = "Regular means milk and two sugars. Nobody warned you." },
                },
            },
            ["poland"] = new Dictionary<string, Dish[]>
            {
                ["obwarzanek"] = new[]
                {
                    new Dish { Name = "Ring of bread, poppy seeds", Cost = 2, Minutes = 4, Gain = 26, Too = 8, Sit = false, Line = "Boiled, then baked, since 1394. From a blue cart, by law.", Done = "Poppy seeds in your teeth. You've joined the city." },
                    new Dish { Name = "Ring of bread with smoked cheese", Cost = 4, Minutes = 6, Gain = 40, Too = 12, Sit = false, Line = "The mountains, on a bagel that says it isn't one." },
                },
                ["pierogi"] = new[]
                {
                    new Dish { Name = "Pierogi, potato and cheese, fried onion", Cost = 7, Minutes = 20, Gain = 64, Too = 20, Sit = true, Line = "Nine to a plate. Somebody's grandmother counted.", Done = "You ate nine. She'd have given you twelve." },
                    new Dish { Name = "Sour rye soup in a bread bowl", Cost = 8, Minutes = 25, Gain = 66, Too = 18, Sit = true, Line = "Eat the soup, then eat the bowl." },
                    new Dish { Name = "Pork cutlet, mashed potatoes, dill", Cost = 10, Minutes = 30, Gain = 74, Too = 20, Also = Need.Fun, Sit = true, Line = "Sunday lunch, any day of the week." },
                },
                ["zapiekanka"] = new[]
                {
                    new Dish { Name = "Half a meter of toasted baguette", Cost = 5, Minutes = 10, Gain = 54, Too = 16, Sit = false, Line = "Mushrooms, cheese, ketchup in a zigzag. Hold it with both hands.", Done = "There's ketchup on your sleeve. In a zigzag." },
                    new Dish { Name = "Smoked sheep cheese, cranberry", Cost = 4, Minutes = 8, Gain = 36, Too = 14, Sit = false, Line = "From the mountains. It squeaks when you bite." },
                },
                ["kawa"] = new[]
                {
                    new Dish { Name = "Coffee and a poppy seed roll", Cost = 5, Minutes = 20, Gain = 34, Too = 30, Also = Need.Fun, Sit = true, Line = "The window table is where the poets owed money." },
                    new Dish { Name = "Cheesecake, no raisins", Cost = 5, Minutes = 18, Gain = 36, Too = 28, Also = Need.Fun, Sit = true, Line = "There's a war in this country about raisins. You picked a side." },
                },
                ["paczki"] = new[]
                {
                    new Dish { Name = "Doughnut with rose jam", Cost = 3, Minutes = 6, Gain = 34, Too = 26, Also = Need.Fun, Sit = false, Line = "Still warm. The line outside starts at six.", Done = "Sugar on your nose, jam on your chin." },
                    new Dish { Name = "Hot chocolate you can stand a spoon in", Cost = 5, Minutes = 12, Gain = 24, Too = 30, Also = Need.Fun, Sit = true, Line = "A recipe from 1851. They haven't thinned it since." },
                },
            },
            ["hungary"] = new Dictionary<string, Dish[]>
            {
                ["gulyas"] = new[]
                {
                    new Dish { Name = "Goulash soup, bread, hot paprika", Cost = 9, Minutes = 25, Gain = 64, Too = 18, Sit = true, Line = "It's a soup. Tell everybody back home it's a soup.", Done = "Your forehead is sweating. That's how you know." },
                    new Dish { Name = "Chicken paprikash with little dumplings", Cost = 13, Minutes = 35, Gain = 72, Too = 22, Also = Need.Fun, Sit = true, Line = "Sour cream on top, sour cream inside, sour cream next to it." },
                    new Dish { Name = "A wine spritzer, long step", Cost = 4, Minutes = 15, Gain = 12, Too = 30, Also = Need.Social, Sit = true, Line = "One part wine, one part soda, one part gossip." },
                },
                ["langos"] = new[]
                {
                    new Dish { Name = "Lángos, garlic, sour cream, cheese", Cost = 6, Minutes = 10, Gain = 58, Too = 16, Sit = false, Line = "Bigger than your face. Lean forward when you bite.", Done = "There's sour cream on your nose." },
                    new Dish { Name = "Sausage by the hundred grams, mustard", Cost = 7, Minutes = 10, Gain = 50, Too = 12, Sit = false, Line = "Point at the one you want. That one? Good eye." },
                },
                ["kave"] = new[]
                {
                    new Dish { Name = "Coffee with a glass of soda water", Cost = 4, Minutes = 20, Gain = 14, Too = 32, Also = Need.Fun, Sit = true, Line = "The poets wrote here because the heating was free." },
                    new Dish { Name = "Six-layer cake with a caramel lid", Cost = 7, Minutes = 20, Gain = 36, Too = 30, Also = Need.Fun, Sit = true, Line = "Dobos torte. Crack the top with your fork, everybody does." },
                },
                ["kurtos"] = new[]
                {
                    new Dish { Name = "Chimney cake, walnut", Cost = 6, Minutes = 6, Gain = 38, Too = 24, Also = Need.Fun, Sit = false, Line = "Ours is the real one. Don't mention Prague." },
                    new Dish { Name = "Poppy seed strudel", Cost = 5, Minutes = 8, Gain = 34, Too = 20, Sit = false, Line = "The dough's so thin you can read a love letter through it. My uncle checks." },
                },
            },
            ["austria"] = new Dictionary<string, Dish[]>
            {
                ["schnitzel"] = new[]
                {
                    new Dish { Name = "Wiener schnitzel, bigger than the plate", Cost = 24, Minutes = 40, Gain = 86, Too = 20, Sit = true, Line = "Veal, pounded thin, lemon. If it needs sauce, it's wrong." },
                    new Dish { Name = "Tafelspitz with horseradish", Cost = 29, Minutes = 50, Gain = 80, Too = 26, Sit = true, Line = "The old emperor had it every single day.", Done = "He lived to eighty-six." },
                },
                ["kaffeehaus"] = new[]
                {
                    new Dish { Name = "A melange and the newspaper", Cost = 7, Minutes = 60, Main = Need.Fun, Gain = 26, Also = Need.Energy, Too = 18, Sit = true, Line = "One coffee buys you the table until evening. Take your time." },
                    new Dish { Name = "Chocolate cake with cream", Cost = 9, Minutes = 25, Gain = 40, Too = 28, Sit = true, Line = "Two shops have been in court over who made it first. Ours is better.", Done = "The case continues." },
                },
                ["nockerl"] = new[]
                {
                    new Dish { Name = "Salzburger Nockerl, three peaks", Cost = 18, Minutes = 35, Gain = 62, Too = 34, Also = Need.Fun, Sit = true, Line = "One for each mountain, with snow on top. Eat fast, they sink.", Done = "The Gaisberg went first." },
                    new Dish { Name = "Marzipan, nougat and dark chocolate, a dozen", Cost = 14, Minutes = 6, Gain = 26, Too = 24, Also = Need.Fun, Sit = false, Line = "Rolled by hand on a little stick. The ones in gold foil are from the airport." },
                },
                ["bosna"] = new[]
                {
                    new Dish { Name = "Bosna with everything", Cost = 6, Minutes = 8, Gain = 52, Too = 14, Sit = false, Line = "Two sausages, onions, parsley, and a curry powder we don't talk about." },
                    new Dish { Name = "Small Bosna, extra onions", Cost = 5, Minutes = 6, Gain = 38, Too = 10, Sit = false, Line = "Invented in this passage in 1950. The queue's been here since.", Done = "You'll smell of it until Tuesday. Worth it." },
                },
                ["wurstel"] = new[]
                {
                    new Dish { Name = "Käsekrainer in a bun", Cost = 6, Minutes = 8, Gain = 48, Too = 14, Sit = false, Line = "Careful. The cheese inside is hotter than the sun." },
                    new Dish { Name = "Frankfurters with fresh horseradish", Cost = 6, Minutes = 10, Gain = 44, Too = 14, Sit = false, Line = "Opera on your left, a taxi driver on your right. All the same here.", Done = "Your eyes are watering. That's the horseradish. Of course it is." },
                },
            },
            ["belgium"] = new Dictionary<string, Dish[]>
            {
                ["frites"] = new[]
                {
                    new Dish { Name = "Big cone, andalouse sauce", Cost = 6, Minutes = 10, Gain = 38, Too = 14, Sit = false, Line = "Fried twice. That's the whole secret." },
                    new Dish { Name = "Mitraillette", Cost = 9, Minutes = 15, Gain = 56, Too = 10, Sit = false, Line = "A baguette with the fries inside it.", Done = "Whoever thought of this deserves a statue." },
                },
                ["waffle"] = new[]
                {
                    new Dish { Name = "Liège waffle", Cost = 5, Minutes = 8, Gain = 28, Too = 20, Sit = false, Line = "Crunchy sugar pearls all through it." },
                    new Dish { Name = "Brussels waffle, strawberries, cream", Cost = 9, Minutes = 15, Gain = 36, Too = 24, Line = "It's more of a building than a waffle." },
                },
                ["chocolate"] = new[]
                {
                    new Dish { Name = "Box of pralines", Cost = 16, Minutes = 8, Main = Need.Fun, Gain = 30, Also = Need.Hunger, Too = 16, Sit = false, Line = "One. Just one. Okay, one more." },
                    new Dish { Name = "Hot chocolate with a whole block in it", Cost = 7, Minutes = 15, Main = Need.Energy, Gain = 24, Also = Need.Fun, Too = 16, Line = "You stir until it gives up." },
                },
                ["beer"] = new[]
                {
                    new Dish { Name = "Abbey tripel", Cost = 6, Minutes = 25, Main = Need.Fun, Gain = 26, Also = Need.Social, Too = 18, Line = "Every beer has its own glass. Every single one." },
                    new Dish { Name = "Stoofvlees with fries", Cost = 19, Minutes = 35, Gain = 66, Too = 12, Line = "Beef in dark beer, four hours on the stove." },
                },
                ["mussels"] = new[]
                {
                    new Dish { Name = "Pot of mussels", Cost = 22, Minutes = 35, Gain = 62, Also = Need.Fun, Too = 14, Line = "Use an empty shell as tongs.", Done = "A kilo of them. Gone." },
                    new Dish { Name = "Shrimp croquettes", Cost = 14, Minutes = 20, Gain = 40, Line = "Gray shrimp off the North Sea coast." },
                },
            },
            ["ireland"] = new Dictionary<string, Dish[]>
            {
                ["pub"] = new[]
                {
                    new Dish { Name = "Pint of stout", Cost = 7, Minutes = 25, Main = Need.Fun, Gain = 22, Also = Need.Social, Too = 20, Line = "Let it settle first.", Done = "Good things take two minutes." },
                    new Dish { Name = "Toasted special", Cost = 9, Minutes = 15, Gain = 34, Line = "Ham, cheese, onion, tomato. That's the law." },
                },
                ["stew"] = new[]
                {
                    new Dish { Name = "Irish stew", Cost = 16, Minutes = 30, Gain = 62, Too = 14, Line = "Lamb, spuds, carrots and time.", Done = "You wiped the bowl with the bread." },
                    new Dish { Name = "Boxty with bacon", Cost = 13, Minutes = 25, Gain = 48, Line = "A potato pancake with opinions." },
                },
                ["tea"] = new[]
                {
                    new Dish { Name = "Strong tea and a scone", Cost = 7, Minutes = 20, Main = Need.Energy, Gain = 18, Also = Need.Hunger, Too = 20, Line = "You could stand a spoon in it." },
                    new Dish { Name = "Full Irish breakfast", Cost = 15, Minutes = 35, Gain = 66, Also = Need.Energy, Too = 14, Line = "Both puddings, please.", Done = "No need for lunch. Or dinner." },
                },
                ["chips"] = new[]
                {
                    new Dish { Name = "One and one", Cost = 12, Minutes = 15, Gain = 52, Too = 12, Sit = false, Line = "That's a cod and a chips." },
                    new Dish { Name = "Garlic cheese chips", Cost = 7, Minutes = 10, Gain = 34, Too = 14, Sit = false, Line = "No kissing after." },
                },
                ["oysters"] = new[]
                {
                    new Dish { Name = "Half a dozen oysters", Cost = 18, Minutes = 20, Gain = 28, Too = 20, Line = "Out of the bay this morning." },
                    new Dish { Name = "Seafood chowder", Cost = 13, Minutes = 25, Gain = 50, Line = "With brown bread. Always with brown bread." },
                },
                ["bakery"] = new[]
                {
                    new Dish { Name = "Soda bread and butter", Cost = 4, Minutes = 5, Gain = 22, Sit = false, Line = "Still warm in the middle." },
                    new Dish { Name = "Apple tart with cream", Cost = 6, Minutes = 10, Gain = 26, Too = 14, Line = "Just a small slice. No, bigger." },
                },
            },
            ["france"] = new Dictionary<string, Dish[]>
            {
                ["cafe"] = new[]
                {
                    new Dish { Name = "Café crème and a croissant", Cost = 6, Minutes = 20, Gain = 20, Also = Need.Energy, Too = 14, Line = "Un café crème, s'il vous plaît.", Done = "Flaky all the way down your shirt." },
                    new Dish { Name = "Espresso at the bar", Cost = 2, Minutes = 5, Main = Need.Energy, Gain = 14, Sit = false, Line = "Un express." },
                    new Dish { Name = "Croque-monsieur", Cost = 11, Minutes = 20, Gain = 40, Line = "Ham, cheese, and then more cheese on top." },
                },
                ["bakery"] = new[]
                {
                    new Dish { Name = "Warm baguette with butter", Cost = 3, Minutes = 5, Gain = 22, Sit = false, Line = "You can hear it crackle.", Done = "Half of it never made it home." },
                    new Dish { Name = "Pain au chocolat", Cost = 2, Minutes = 5, Gain = 16, Too = 12, Sit = false, Line = "Still warm." },
                    new Dish { Name = "Six macarons", Cost = 14, Minutes = 10, Main = Need.Fun, Gain = 22, Also = Need.Hunger, Sit = false, Line = "Pistachio first." },
                },
                ["bistro"] = new[]
                {
                    new Dish { Name = "Steak frites", Cost = 24, Minutes = 35, Gain = 62, Too = 14, Line = "Saignant, please.", Done = "The fries alone were worth the trip." },
                    new Dish { Name = "Onion soup", Cost = 11, Minutes = 20, Gain = 38, Line = "Break through the cheese." },
                    new Dish { Name = "Snails in garlic butter", Cost = 16, Minutes = 20, Gain = 30, Too = 18, Line = "When in Paris.", Done = "Mostly garlic butter. Mostly wonderful." },
                },
                ["crepe"] = new[]
                {
                    new Dish { Name = "Crêpe with sugar and lemon", Cost = 5, Minutes = 5, Gain = 18, Too = 12, Sit = false, Line = "Folded in four, hot off the plate." },
                    new Dish { Name = "Buckwheat galette with egg and ham", Cost = 9, Minutes = 10, Gain = 36, Sit = false, Line = "La complète, s'il vous plaît." },
                },
                ["wine"] = new[]
                {
                    new Dish { Name = "Glass of red and a cheese board", Cost = 18, Minutes = 40, Main = Need.Fun, Gain = 26, Also = Need.Social, Too = 18, Line = "Santé !", Done = "One of those cheeses is still talking to you." },
                },
                ["seafood"] = new[]
                {
                    new Dish { Name = "A dozen oysters", Cost = 28, Minutes = 25, Gain = 34, Too = 18, Line = "A squeeze of lemon and down it goes." },
                    new Dish { Name = "Bouillabaisse", Cost = 34, Minutes = 40, Gain = 64, Too = 14, Line = "Every fish in the harbor's in here." },
                },
                ["fondue"] = new[]
                {
                    new Dish { Name = "Cheese fondue by the fire", Cost = 26, Minutes = 45, Gain = 66, Also = Need.Social, Too = 18, Line = "Drop your bread, buy the next round." },
                    new Dish { Name = "Hot chocolate with cream", Cost = 6, Minutes = 10, Main = Need.Fun, Gain = 16, Also = Need.Energy, Line = "Thick enough to stand a spoon in." },
                },
            },
        };
    }
}
