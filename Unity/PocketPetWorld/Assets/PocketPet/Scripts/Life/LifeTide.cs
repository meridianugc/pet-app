using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Act 2, "High Tide", on the coast: nobody out west knows your name. A surfer with a fast boat, a boy racer who works for
    /// Crane, the parties, the people he pays, and the cliff house on Point Dume that ends up yours.
    public partial class Life
    {
        static readonly Who
            Kai = new Who { Id = "kai", Name = "Kai Nakoa", Model = "Casual_Male", Skin = 3, Hair = 0, Top = 6, Bottom = 2, Color = "#1FA3A8", Voice = 1, Pitch = 0.96f, Rate = 0.96f },
            Merritt = new Who { Id = "dash", Name = "Dash Merritt", Model = "Casual2_Male", Skin = 0, Hair = 3, Top = 8, Bottom = 0, Color = "#D9572F", Voice = 2, Pitch = 1.08f, Rate = 1.08f },
            Bruno = new Who { Id = "bruno", Name = "Bruno Salt", Model = "Casual_Bald", Skin = 2, Hair = 0, Top = 4, Bottom = 1, Color = "#5A6B3A", Voice = 4, Pitch = 0.8f, Rate = 0.95f },
            Whit = new Who { Id = "whit", Name = "Whit Langley", Model = "Suit_Male", Skin = 0, Hair = 2, Top = 3, Bottom = 1, Color = "#6A5ACD", Voice = 2, Pitch = 0.98f, Rate = 1.02f },
            Deputy = new Who { Id = "cole", Name = "Deputy Cole", Model = "Casual3_Male", Skin = 1, Hair = 1, Top = 2, Bottom = 1, Color = "#8A6B3C", Voice = 3, Pitch = 0.9f, Rate = 0.98f };

        static Vector3 PierDeck => West.W(0, West.PierY, -118); static Vector3 PierGate => West.W(-14, West.TownY, 57);
        static Vector3 CliffHouse => Shore(-5244.6f, West.C(-5244.6f) - 158.5f); static Vector3 Carbon => Shore(-3580, West.C(-3580) + 17);

        Mission[] TideMissions() => new[]
        {
            new Mission { Name = "Salt Air", Art = "person-surfing", Par = 420, MedalArt = "eyes", Medal = "Never seen", From = Josie, Call = SaltCall, Parts = new Func<IEnumerator>[] { SaltPier, SaltLocker, SaltBag }, At = () => PierGate,
                Text = "It's Josie. I got to a phone. Santa Monica Pier. Ask for a man called Kai. Please hurry." },
            new Mission { Name = "Locals Only", Art = "boxing-glove", Par = 540, MedalArt = "eyes", Medal = "Never noticed", From = Kai, Call = LocalsCall, Parts = new Func<IEnumerator>[] { LocalsFight, LocalsTail, LocalsAfter }, At = () => Known("Venice Boardwalk"),
                Text = "Crane's got a guy running Venice. Big. Bald. He took my brother's board. Call me." },
            new Mission { Name = "Night Boats", Art = "motor-boat", Par = 600, MedalArt = "anchor", Medal = "Patrol never close", From = Kai, Call = BoatsCall, Parts = new Func<IEnumerator>[] { BoatsRun, BoatsAfter }, At = () => Shore(-160, West.C(-160) - 60), When = () => NightOut((int)Save.minute),
                Text = "Tide's right tonight. Three crates in the water, and they're all his. Bring a jacket." },
            new Mission { Name = "The Guest List", Art = "admission-tickets", Par = 540, MedalArt = "smiling-face-with-sunglasses", Medal = "Nobody looked twice", From = Josie, Call = GuestCall, Parts = new Func<IEnumerator>[] { GuestIn, GuestCrane }, At = () => Known("Paradise Cove"),
                Text = "He's throwing a party at Paradise Cove. Everyone he pays will be there, on one list." },
            new Mission { Name = "Who He Pays", Art = "envelope", Par = 900, MedalArt = "open-book", Medal = "Clean hands", From = Hale, Call = PaysCall, Parts = new Func<IEnumerator>[] { PaysThree, PaysAfter }, At = () => Known("Palisades Village"),
                Text = "Hale. I'm two hundred miles outside my badge. Send me the first three names." },
            new Mission { Name = "Point Dume", Art = "racing-car", Par = 480, MedalArt = "racing-car", Medal = "Never last", From = Merritt, Call = DumeCall, Parts = new Func<IEnumerator>[] { DumeRace, DumeTalk }, At = () => Known("Malibu Pier"),
                Text = "You've been following me since Venice. Badly. Malibu Pier. Bring something fast." },
            new Mission { Name = "Undertow", Art = "key", Par = 720, MedalArt = "shield", Medal = "Josie unhurt", From = Josie, Call = UnderCall, Parts = new Func<IEnumerator>[] { UnderDoor, UnderHold, UnderDrive, UnderChoice }, At = () => Carbon,
                Text = "He knows I called you. The house on Carbon Beach. There are boots on the stairs" },
            new Mission { Name = "High Tide", Art = "house", Par = 780, MedalArt = "crown", Medal = "Dray never got away", From = Kai, Call = HighCall, Parts = new Func<IEnumerator>[] { HighGate, HighHouse, HighBoat, HighEnd }, At = () => Known("Point Dume"),
                Text = "I'm looking at his house from the water. He's packing. If you want it, it's now." },
        };

        // ---------- 1. Salt Air ----------

        IEnumerator SaltCall()
        {
            yield return Tell(Josie, "You came. I saw your headlights in the tunnel. I didn't think anybody would."); yield return Tell(Josie, "I can't talk long. He lets me out for coffee and somebody counts the minutes.");
            yield return Tell(Josie, "There's a man on the pier, Kai Nakoa. He runs a boat and he owes nobody. Tell him the red book sent you.");
        }

        IEnumerator SaltPier()
        {
            yield return Visit(Kai, PierDeck, "person-surfing", "Find Kai on the Santa Monica Pier", "Santa Monica Pier");
            yield return Tell(Kai, "Lineup's back that way, if you want the wheel.", On(Kai)); yield return Tell(Me, "The red book sent me.", You.Look); yield return Tell(Kai, "Huh. She said you'd be taller.", On(Kai));
            yield return Tell(Kai, "Nobody out here knows your name. Back home that's a problem. Here it's the only good thing you've got.", On(Kai)); yield return Tell(Kai, "Crane came three summers ago. First he bought the bar. Then the harbor master. Then the beach went quiet.", On(Kai));
            yield return Choose("Kai Nakoa", "\"So what are you? Really.\"", ("A friend of hers", "handshake", "She's the reason I'm here"), ("His problem", "bomb", "I'm going to take it all off him"), ("Just visiting", "tropical-drink", "Nice pier. Nice hat"));
            if (chose == 0) { Pick_("kai friend", "kai war", "kai joke"); yield return Tell(Kai, "Then you're one ahead of most people she knows.", On(Kai)); } else if (chose == 1) { Pick_("kai war", "kai friend", "kai joke"); yield return Tell(Kai, "Big words. I've buried a couple of guys with big words.", On(Kai)); } else { Pick_("kai joke", "kai friend", "kai war"); yield return Tell(Kai, "I'm not wearing a hat.", On(Kai)); yield return Tell(Kai, "Okay. I like you.", On(Kai)); }
            yield return Tell(Kai, "She left a bag for you. It's under the pier by the lockers, and Crane's people are sitting on it. They think somebody's coming.", On(Kai)); yield return Tell(Kai, "Somebody is, right?", On(Kai)); CloseScene();
        }

        IEnumerator SaltLocker() => TakeIt(Shore(74, West.C(74) - 84), "key", "Get Josie's bag from the sand by the pier", "Muscle Beach", 3, p => StoryBag(p, "#C9762E"), "Take the bag", "Heavier than it looks.");

        IEnumerator SaltBag()
        {
            Goal("open-book", "Josie packed light"); yield return Hold_(1.4f); while (InFight || Hud.Busy) yield return null;
            yield return Phone(Josie, (Josie, "You have it? The blue folder. It's every boat that lands at night, and who looks the other way."), (Me, "Where are you?"), (Josie, "In a house with a view. He wasn't lying about that."), (Josie, "Don't come for me yet. If you come now, he burns all of it, and me with it."));
            yield return Phone(Crane, (Crane, "I hear you've been down to the beach. Did Mochi like the sand?"), (Crane, "Enjoy it. Everybody out here gets one nice day.")); Pick_("met kai");
        }

        /// A sports bag, or anything soft with two handles.
        GameObject StoryBag(Vector3 at, string hex) { var g = Prop("Bag", at, Yaw(at, MePos)); var t = g.transform; var m = Shapes.Mat(Shapes.Hex(hex), 0.2f); var dark = Shapes.Mat(Shapes.Hex("#2A2320"), 0.4f); Shapes.RoundedBox(t, new Vector3(0, 0.2f, 0), new Vector3(0.78f, 0.38f, 0.36f), m, "Bag", false, 0.12f); foreach (float z in new[] { -0.13f, 0.13f }) { Shapes.Box(t, new Vector3(0, 0.44f, z), new Vector3(0.3f, 0.03f, 0.03f), dark, "Handle"); foreach (int e in new[] { -1, 1 }) Shapes.Box(t, new Vector3(e * 0.15f, 0.3f, z), new Vector3(0.03f, 0.3f, 0.03f), dark, "Strap"); } Shapes.Box(t, new Vector3(0, 0.395f, 0), new Vector3(0.6f, 0.012f, 0.03f), Shapes.Mat(Shapes.Hex("#D9B24A"), 0.8f), "Zip"); return g; }
        GameObject StoryCase(Vector3 at) { var g = Prop("Case", at, Yaw(at, MePos)); var t = g.transform; Shapes.RoundedBox(t, new Vector3(0, 0.62f, 0), new Vector3(1.1f, 0.06f, 0.7f), Shapes.Mat(Shapes.Hex("#EDE6D6"), 0.4f), "Table", false, 0.02f); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) Shapes.Cylinder(t, new Vector3(a * 0.46f, 0.3f, b * 0.27f), new Vector3(0.05f, 0.3f, 0.05f), Shapes.Mat(Shapes.Hex("#C9A46A"), 0.4f), "Leg"); Shapes.RoundedBox(t, new Vector3(0, 0.67f, 0), new Vector3(0.34f, 0.04f, 0.46f), Shapes.Mat(Shapes.Hex("#7A1F2B"), 0.4f), "List", false, 0.01f); Shapes.Box(t, new Vector3(0, 0.695f, 0), new Vector3(0.28f, 0.006f, 0.4f), Shapes.Mat(Shapes.Hex("#FBF8F0"), 0.2f), "Page"); return g; }

        // ---------- 2. Locals Only ----------

        IEnumerator LocalsCall()
        {
            yield return Tell(Kai, "I read the folder. The boats come in off Venice, and there's a guy who makes sure nobody's looking."); yield return Tell(Kai, "Bruno Salt. He runs the boardwalk. He's got a rule: you want to stand on his sand, you go through him."); yield return Tell(Kai, "Leave the gun in your belt. He'll respect it, and everybody there has a phone.");
        }

        IEnumerator LocalsFight()
        {
            yield return FistFight(Bruno, Known("Venice Boardwalk"), "Find Bruno Salt on the Venice boardwalk", "Venice Boardwalk", "You lost, tourist? This sand's got an owner. Hands up, let's see them.", 128, 0.66f);
            yield return Hold_(1.4f); yield return Phone(Kai, (Kai, "Whole boardwalk just went quiet. You did that?"), (Kai, "Bruno's got a runner. Blond kid, orange car, thinks he's a movie. Dash Merritt. He'll go tell somebody. Go see who."));
        }

        IEnumerator LocalsTail() => TailCar("Dash", "bl-sprint", "#D9572F", Shore(560, West.C(560) + 190, 0), Shore(-3600, West.C(-3600)), "Pacific Ave, Venice", 20);

        IEnumerator LocalsAfter()
        {
            Goal("eyes", "Carbon Beach. A house with a view"); yield return Hold_(2);
            yield return Phone(Kai, (Me, "He stopped at a house on Carbon Beach. Gate, cameras, two men on the step."), (Kai, "Billionaires' Beach. Course he did."), (Kai, "That's where she is, then."), (Me, "Not yet. She said not yet."), (Kai, "Then we hit him where it's wet. Get some sleep. I'll call when the tide's right."));
        }

        // ---------- 3. Night Boats ----------

        IEnumerator BoatsCall()
        {
            yield return Tell(Kai, "He drops crates off a freighter and picks them up before sunrise. Tonight we pick them up first."); yield return Tell(Kai, "My boat's on the sand north of the pier. Green lights mark the crates."); yield return Tell(Kai, "Coast Guard's real, by the way. He doesn't pay them. Nobody can.");
        }

        IEnumerator BoatsRun()
        {
            Vector3 Out(float x, float d) => West.W(x, 0, West.C(x) - d);
            yield return BoatRun(Shore(-170, West.C(-170) - 110), new[] { Out(-420, 300), Out(-860, 380), Out(-1420, 330) }, "Pick up the crates", Shore(-1700, West.C(-1700) - 70), "Will Rogers Beach", 2, "Take Kai's boat out");
        }

        IEnumerator BoatsAfter()
        {
            var at = Spot(MePos + Toward(MePos) * 0.1f + new Vector3(7, 0, 2), 0.8f); yield return Visit(Kai, at, "handshake", "Kai's waiting on the sand", "Will Rogers Beach"); yield return Tell(Kai, "You drive like you stole it.", On(Kai)); yield return Tell(Me, "I did steal it.", You.Look);
            yield return Tell(Kai, "Watches. Passports. Four of them with your face, and none of them with your name.", On(Kai)); yield return Tell(Me, "He's building somebody. Somebody who does what I'm supposed to have done.", You.Look);
            yield return Choose("The crates", "\"So what do we do with them?\"", ("Sink them", "anchor", "Nobody gets them"), ("Send them to Hale", "police-officer", "Let her see your face on somebody else"), ("Give them to Kai", "person-surfing", "He took the risk. They're his"));
            if (chose == 0) { Pick_("crates sunk", "crates hale", "crates kai"); yield return Tell(Kai, "Clean. My grandmother would like you.", On(Kai)); } else if (chose == 1) { Pick_("crates hale", "crates sunk", "crates kai"); yield return Tell(Kai, "A cop. You're full of surprises.", On(Kai)); } else { Pick_("crates kai", "crates sunk", "crates hale"); yield return Tell(Kai, "That buys the whole crew new boards. And it buys you me.", On(Kai)); }
            yield return Tell(Kai, "Whatever you're doing next, I'm in the boat.", On(Kai)); Pick_("crew kai"); CloseScene(); Hud.Say("Kai Nakoa is on your crew", Hud.Mint, 3.5f); Sfx("jingle_skill", 0.7f); yield return Hold_(2);
        }

        // ---------- 4. The Guest List ----------

        IEnumerator GuestCall()
        {
            yield return Tell(Josie, "Saturday. Paradise Cove. White clothes, no phones, and everyone on his payroll in one place."); yield return Tell(Josie, "There's a list by the door with every name. It's the only copy that isn't in my head."); yield return Tell(Josie, "He'll be there. He wants you to come. That's what scares me.");
        }

        IEnumerator GuestIn()
        {
            var cove = Known("Paradise Cove"); pilot = Pilot.None; Goal("admission-tickets", "Go to Crane's party at Paradise Cove", cove, "Paradise Cove"); while (FarFrom(cove) > 110) yield return null; var tent = PartySand(); CraneParty(tent, Yaw(tent, cove)); cove = tent; MarkNear(cove, 75); while (Hud.Busy || InFight) yield return null;
            yield return Choose("The Guest List", "A white tent on the sand, champagne, everybody in white.", ("Kick it over", "crossed-swords", "Everybody out. Loud"), ("Round the back", "eyes", "Nobody ever knows you came"), ("Walk in smiling", "smiling-face-with-sunglasses", "Take a tray. Listen to them talk"));
            if (chose == 0) { Tale.style = false; PartyRuns(cove); yield return ClearOut(cove, "Clear out Crane's party", "Paradise Cove", 5, 4); yield return TakeIt(cove, "admission-tickets", "Take the guest list", "Paradise Cove", 0, StoryCase, "Take the list", "Everybody's in here.", false, false, 0); }
            else if (chose == 1) yield return TakeIt(cove, "admission-tickets", "Take the guest list from the tent", "Paradise Cove", 4, StoryCase, "Take the list", "Everybody's in here.", true, true, 45);
            else
            {
                yield return Overhear(cove, "his guests", "Paradise Cove", false, (Whit, "Lovely evening. Do you know, my paper hasn't printed his name in three years?"), (Deputy, "Mine hasn't written it down either. Bruno counts the boats, you lose the stories, I lose the paperwork."), (Whit, "And the man from back east? The one with the dog?"), (Deputy, "By the end of the month he'll be wanted in five states. Smile. That's him behind you."));
                Hud.Say("Three names. You don't need the list.", Hud.Gold, 3); yield return Hold_(2);
            }
        }

        IEnumerator GuestCrane()
        {
            var tent = PartySand(); var at = Spot(tent + Toward(tent) * 11, 0.8f); yield return Visit(Crane, at, "tropical-drink", "Crane wants a word", "Paradise Cove");
            yield return Tell(Crane, "You didn't bring the dog. I had them put out a bowl.", On(Crane)); yield return Tell(Me, "I came for the guest list.", You.Look); yield return Tell(Crane, "I know. Do you know what's on it? People. Not one of them did it for the money. They did it because I asked what they were afraid of.", On(Crane));
            yield return Tell(Crane, Picked("crates sunk") ? "You sank three of my crates. Expensive. I thought you'd at least open them." : Picked("crates hale") ? "You sent my crates to a detective who can't arrest a parking meter out here." : "You gave my crates to a surfer. That was almost charming.", On(Crane));
            yield return Choose("Silas Crane", "\"So. What are you afraid of?\"", ("Not you", "shield", "Say it to his face"), ("Losing them", "busts-in-silhouette", "The truth. He knows it anyway"), ("Running out of road", "motorway", "Make him laugh"));
            if (chose == 0) { Pick_("fear none", "fear loss", "fear road"); yield return Tell(Crane, "No. It isn't me. That's the wrong answer, and the interesting one.", On(Crane)); } else if (chose == 1) { Pick_("fear loss", "fear none", "fear road"); yield return Tell(Crane, "Honest. I'll remember that when it matters.", On(Crane)); } else { Pick_("fear road", "fear none", "fear loss"); yield return Tell(Crane, "Ha. There's always more road. It just stops going anywhere.", On(Crane)); }
            yield return Tell(Crane, "Stay for a drink. Or don't. The tide goes out at ten.", On(Crane)); var w = On(Crane); CloseScene(); if (w != null) storyWalk.Add(Stroll(w, Spot(at + new Vector3(14, 0, 20), 0.5f), 1.4f)); yield return Hold_(3);
        }

        // ---------- 5. Who He Pays ----------

        IEnumerator PaysCall()
        {
            yield return Tell(Hale, "I took a week of vacation. First one in eleven years. I'm in a motel with a broken ice machine."); yield return Tell(Hale, "Three names off that list and I can make a judge listen. The deputy, the publisher and whoever counts the boats now Bruno can't."); yield return Tell(Hale, "Any order. I need them talking, not bleeding.");
        }

        IEnumerator PaysThree()
        {
            string[] name = { "Deputy Cole", "Whit Langley", "The harbor book" }, art = { "racing-car", "eyes", "anchor" }, sub = { "He runs the moment he sees you", "Lunch in the village. He talks too much", "Malibu Pier. Kept under guard" };
            while (Tale.bits != 7)
            {
                var ways = new List<(string, string, string)>(); var which = new List<int>(); for (int i = 0; i < 3; i++) if ((Tale.bits & 1 << i) == 0) { which.Add(i); ways.Add((name[i], art[i], sub[i])); }
                int go = which[0]; if (which.Count > 1) { while (Hud.Busy || InFight) yield return null; yield return Choose("Who first?", null, ways.ToArray()); go = which[chose]; }
                if (go == 0)
                {
                    yield return ChaseCar("Cole", "bl-suv", "#8A6B3C", Shore(-4540, West.C(-4540) + 208), "Civic Center Way", new[] { Shore(-4640, West.C(-4640)), Shore(-5000, West.C(-5000)), Shore(-4256, West.C(-4256) + 100), Shore(-3700, West.C(-3700)) }, 25, "He's running!"); yield return Hold_(1);
                    yield return Phone(Deputy, (Deputy, "Okay! Okay. My truck's on fire. What do you want?"), (Me, "Every report you lost. Send it to a detective called Hale."), (Deputy, "He's going to kill me."), (Me, "Then type fast."));
                }
                else if (go == 1)
                {
                    yield return Overhear(Known("Palisades Village"), "Whit Langley", "Palisades Village", true, (Whit, "He sends the story, I run the story. The dead man at The Port? Written two days before it happened."), (Josie, "Two days before. Can you say that again? My pen stopped."), (Whit, "Two days, darling. I've still got the email."), (Josie, "Thank you, Mr. Langley. That's all I needed."));
                    yield return Phone(Josie, (Josie, "Did you get that? I had eleven minutes and he spent nine on his boat."), (Me, "That was you."), (Josie, "That was me. I have to go back in. Don't look at the car."));
                }
                else yield return TakeIt(Shore(-3992, West.C(-3992) - 60), "anchor", "Take the harbor book", "Malibu Pier", 4, StoryCase, "Take the book", "Dates, boats, hands. All of it.");
                Tale.bits |= 1 << go; MarkHere(); if (!Shooting) Save.Write(); GoalBar(-1, default); Goal("open-book", name[go] + ", done"); storyOld.AddRange(storyThings); storyThings.Clear(); yield return Hold_(2.5f);
            }
        }

        IEnumerator PaysAfter()
        {
            Goal("envelope", "Hale has all three"); yield return Hold_(1.5f); while (InFight || Hud.Busy) yield return null;
            yield return Phone(Hale, (Hale, "\"Written two days before it happened.\" I've read that line nine times."), (Hale, "It clears you of the port. It doesn't clear you of everything else you've done since."), (Me, "Is that a threat?"), (Hale, "It's me being honest. One of us should be.")); Pick_("port cleared");
        }

        // ---------- 6. Point Dume ----------

        IEnumerator DumeCall()
        {
            yield return Tell(Merritt, "Hi. Orange car. You followed me for four miles with your lights on."); yield return Tell(Merritt, "I drive for Crane. I also don't get paid on time, so let's have fun. You and me and two friends of mine, Malibu Pier to Zuma."); yield return Tell(Merritt, "You win, I tell you something he doesn't want told. You lose, you stop following me. It's embarrassing for both of us.");
        }

        IEnumerator DumeRace()
        {
            Vector3 P(float x) => Shore(x, West.C(x)); yield return RaceTo(new[] { P(-3950), P(-4180), P(-4450), P(-4740), P(-4990), P(-5290), P(-5590), P(-5900) }, "Malibu Pier", new[] { ("Dash", "bl-sprint", "#D9572F"), ("Lola", "bl-v8", "#2F7F86"), ("Ty", "bl-luxe", "#5B5FC7") }, "Dash is never going to let you forget it", 34);
        }

        IEnumerator DumeTalk()
        {
            yield return Visit(Merritt, Known("Zuma Beach"), "handshake", "Hear what Dash has to say", "Zuma Beach"); yield return Tell(Merritt, "Nobody passes me at the lagoon. Nobody. What do you even put in that thing?", On(Merritt)); yield return Tell(Me, "You owe me something he doesn't want told.", You.Look);
            yield return Tell(Merritt, "He doesn't sleep on Carbon Beach. That's where he keeps things. He sleeps on Point Dume, last house, out on the edge.", On(Merritt)); yield return Tell(Merritt, "And the bookkeeper? Somebody told him about her phone. They're moving her tonight. Dray's doing it.", On(Merritt));
            yield return Choose("Dash Merritt", "\"I didn't sign up for that part.\"", ("Then quit", "key", "Come drive for me"), ("Stay close to him", "eyes", "Be my ears in his garage"), ("Get out of here", "waving-hand", "You're a kid. Go home"));
            if (chose == 0) { Pick_("dash crew", "dash inside", "dash gone"); yield return Tell(Merritt, "Do you pay on time?", On(Merritt)); yield return Tell(Me, "Early.", You.Look); yield return Tell(Merritt, "Oh, I hate him so much right now. Yes.", On(Merritt)); } else if (chose == 1) { Pick_("dash inside", "dash crew", "dash gone"); yield return Tell(Merritt, "A spy. A spy with a great car. Okay. Okay!", On(Merritt)); } else { Pick_("dash gone", "dash crew", "dash inside"); yield return Tell(Merritt, "I'm twenty-six. But yeah. Maybe.", On(Merritt)); }
            CloseScene();
        }

        // ---------- 7. Undertow ----------

        IEnumerator UnderCall()
        {
            yield return Tell(Josie, "They're here. Dray's in the kitchen. He's being polite, and that's worse."); yield return Tell(Josie, "The blue door on Carbon Beach. I put a chair under the handle."); yield return Tell(Me, "I'm coming. Get in the bathtub and stay in it.");
        }

        IEnumerator UnderDoor() => ClearOut(Carbon, "Get to Josie on Carbon Beach", "Carbon Beach", 5, 3, "Dray's man");
        IEnumerator UnderHold() => HoldOut(Josie, Carbon, "Stay with Josie", "Carbon Beach", 3, 3, "You're really here. There's more of them, both ways on the highway!", "Dray's man");
        IEnumerator UnderDrive() => Getaway(Josie, Carbon, Known("Palisades Village"), "Palisades Village", 3, "Get Josie to Hale in the Palisades", "Drive. Please just drive.", new[] { "I counted. Eleven weeks. I had a view of the ocean and I never once went in.", "He never shouted. I kept waiting for him to shout.", "I have all of it. Every account. I didn't write it down. I just remember numbers.", "Is it much further? Don't tell me. Drive." });

        IEnumerator UnderChoice()
        {
            var at = Spot(Known("Palisades Village") + new Vector3(3, 0, 2), 0.7f); yield return Visit(Hale, at, "busts-in-silhouette", "Hale's waiting in the village", "Palisades Village", Josie); yield return Tell(Hale, "Miss Bell. I'm the one with the broken ice machine.", On(Hale)); yield return Tell(Josie, "I thought you'd be taller, too.", On(Josie));
            yield return Tell(Hale, "She testifies, he goes away for thirty years. I put her somewhere he can't find. No phone. No name.", On(Hale)); yield return Tell(Josie, "Or I stay, and I take his money apart from the inside. I know where every door is.", On(Josie)); yield return Tell(Josie, "I'll do either. But you came for me. So you say it.", On(Josie));
            yield return Choose("Josie Bell", "They're both looking at you.", ("Go with Hale", "police-officer", "Safe, and she testifies"), ("Stay with us", "busts-in-silhouette", "Josie joins your crew"));
            if (chose == 0) { Pick_("josie hale", "josie crew"); yield return Tell(Josie, "Okay. Okay. Tell Mochi I would have liked to meet him.", On(Josie)); yield return Tell(Hale, "You just did something decent. I'm writing down the date.", On(Hale)); }
            else { Pick_("josie crew", "josie hale"); yield return Tell(Josie, "Then I need a laptop, a window that opens, and nobody counting my minutes.", On(Josie)); yield return Tell(Hale, "If she gets hurt, I won't be on vacation anymore.", On(Hale)); }
            CloseScene(); if (Picked("josie crew")) { Hud.Say("Josie Bell is on your crew", Hud.Mint, 3.5f); Sfx("jingle_skill", 0.7f); yield return Hold_(2); }
        }

        // ---------- 8. High Tide ----------

        IEnumerator HighCall()
        {
            yield return Tell(Kai, "Last house on the point. All the lights are on and there's a boat tied up underneath."); yield return Tell(Kai, "Crane left an hour ago in something with rotors. Dray's still here. He's carrying boxes."); yield return Tell(Me, "How many with him?"); yield return Tell(Kai, "Enough. I'll be on the water. If he runs, he runs my way.");
        }

        IEnumerator HighGate()
        {
            var road = Shore(-5380, West.C(-5380) - 149); Goal("house", "Go to the last house on Point Dume", road, "Birdview Avenue"); pilot = Pilot.None; while (FarFrom(road) > 85) yield return null; MarkNear(road, 40); while (Hud.Busy) yield return null;
            yield return Choose("Point Dume", "One street, one gate, and the ocean on three sides.", ("Straight up the street", "crossed-swords", "All of them, all at once"), ("Cut the power first", "light-bulb", "Quietly, along the hedges"), ("Call Dash", "racing-car", Picked("dash gone") ? "He said he was going home" : "He knows the gate code"));
            if (chose == 0) yield return ClearOut(road, "Fight your way up Birdview", "Birdview Avenue", 5, 3, "Dray's man", 68);
            else if (chose == 1) yield return TakeIt(road, "key", "Take the gate key", "Birdview Avenue", 4, p => StoryCase(p), "Take the key", "That opens the gate.", false, true, 0);
            else if (Picked("dash gone")) { yield return Phone(Merritt, (Merritt, "I'm in my mom's driveway. Four, four, one, nine. Don't tell anyone I cried.")); yield return Hold_(1); }
            else { yield return Phone(Merritt, (Merritt, "Four, four, one, nine. Also I may have parked a truck across the other end so nobody else can come up."), (Me, "You're worth every cent."), (Merritt, "Say that again when I'm recording.")); yield return Hold_(1); }
        }

        IEnumerator HighHouse()
        {
            yield return ClearOut(CliffHouse, "Take the cliff house", "Point Dume", 6, 4, "Dray's man", 72); Goal("motor-boat", "Dray's gone down the cliff to his boat"); yield return Hold_(1.5f);
            yield return Phone(Dray, (Dray, "Keep the house. He told me to burn it, and I ran out of time."), (Dray, "I broke your friend's fingers, back home. Vic. He never said a word. Thought you should know that about him.")); 
        }

        /// He runs along the coast in a boat; stay on his stern until his engine gives up.
        IEnumerator HighBoat()
        {
            Vector3 Out(float x, float d) => West.W(x, 0, West.C(x) - d); var sea = SeaFrom(Shore(-5060, West.C(-5060) - 100)); var beach = ShoreNear(sea); pilot = Pilot.None; Goal("motor-boat", "Kai's boat is at Paradise Cove. Go!", beach, "Paradise Cove"); while (FarFrom(beach) > 120) yield return null; storyBoat = Afloat(StoryBoatModel, sea, 270); storyBoat.SetUpSound(); MarkNear(beach, 6); while (FarFrom(beach) > 4 || InCar) yield return null;
            BoardBoat(); var at = Out(-4990, 330); var his = Afloat(PatrolModel, at, 0); his.Ai = true; his.Running = true; his.SetLights(true); var h = new SeaHound { Car = his, Run = new[] { Out(-4560, 340), Out(-4050, 460), Out(-3500, 330), Out(-3000, 420), Out(-3500, 470), Out(-4300, 360), Out(-4900, 420) } }; seaHounds.Add(h); float left = 1, lost = 0, began = Time.time; ClearWaypoint(false, true); Goal("motor-boat", "Stay on Dray's stern"); pilot = Pilot.Boat; bool said = false;
            while (left > 0)
            {
                if (!InCar) { StoryFail("You left the boat"); yield return null; } float d = FarFrom(his.transform.position); goalAt = his.transform.position; h.Top = Mathf.Lerp(20, 15, Mathf.InverseLerp(30, 110, d)); left -= Time.deltaTime * (d < 12 ? 0.075f : d < 26 ? 0.038f : 0); lost = d > 210 ? lost + Time.deltaTime : 0; if (lost > 12) { StoryFail("Dray got away"); yield return null; } if (d > 130 && Time.time - began > 20) Tale.style = false;
                if (!said && left < 0.5f) { said = true; StoryLine(Kai, "He's smoking! Stay on him, don't let him breathe!"); } GoalBar(left, d < 26 ? Hud.Mint : Hud.Coral); yield return null;
            }
            h.Top = 0; h.V = 0; GoalBar(-1, default); Flames.Burn(his.transform.position + Vector3.up * 1.1f, 0.6f, 60, true, his.transform); Goal("motor-boat", "His engine's dead"); yield return Hold_(2); pilot = Pilot.None; seaHounds.Clear(); MyCar.Stop(); ExitCar(); You.ResetAll(); var p = Known("Paradise Cove"); You.Place(Spot(p, 0.6f), 90); Rig.ShoulderFrom(90); Rig.Snap();
        }

        IEnumerator HighEnd()
        {
            var at = Spot(Known("Paradise Cove") + new Vector3(3, 0, 4), 0.8f); yield return Visit(Dray, at, "handshake", "Dray's on the sand. So is Kai", "Paradise Cove", Kai); yield return Tell(Dray, "Nineteen years I carried his bags. He got in the helicopter and said there wasn't room.", On(Dray)); yield return Tell(Kai, "He hurt your guy. Say the word and we go for a long swim.", On(Kai));
            yield return Choose("Dray", "He's sitting in the wet sand with his hands open.", ("Let him walk", "waving-hand", "You're done working for him"), ("Finish it", "crossed-swords", "For Vic"));
            if (chose == 0) { Pick_("dray spared", "dray dead"); yield return Tell(Me, "Go. If I see you next to him again, I won't ask.", You.Look); yield return Tell(Dray, "You won't see me next to him. You might see me behind him.", On(Dray)); CloseScene(); var a = On(Dray); if (a != null) storyWalk.Add(Stroll(a, Spot(at + new Vector3(4, 0, 40), 0.5f), 1.5f)); yield return Hold_(3); }
            else { Pick_("dray dead", "dray spared"); yield return Tell(Me, "This is for Vic.", You.Look); yield return Tell(Dray, "Yeah. That's fair.", On(Dray)); CloseScene(); yield return Hold_(0.4f); PlayClip(Arms.Sound(Arms.ShotSound(4)), 0.8f); var a = On(Dray); if (a != null) Gore.Ragdoll(a, a.transform.position + Vector3.up * 1.2f, a.transform.forward * -1); if (a != null) Gore.Pool(a); yield return Hold_(2.5f); }
            yield return Phone(Crane, (Crane, "I liked that house. I really did. The light in the mornings."), (Me, "I'll send you a picture."), (Crane, "You see? You came west with nothing but a dog, and look at you. A house. Friends. Things to be afraid for."), (Crane, "I'm going to make you famous, my friend. Come to Los Angeles."));
            GiveCliffHouse(); var home = CliffHouse; yield return ActEnd("HIGH TIDE", "Act 2 complete   ·   Next, Bright Lights", home + new Vector3(34, 13, 26), home + new Vector3(-8, 4, 0));
        }


        /// The end of an act: its name over a last look at where it happened.
        IEnumerator ActEnd(string name, string next, Vector3 eye, Vector3 at)
        {
            if (Abroad.Here == Abroad.Coast) { westLook = at; foreach (var p in Town.WestParcels) if (!p.Ready && p.Far(at) < Mathf.Min(p.Up, 170)) { while (!Town.ParcelStep(p)) { } Settle(p); } }
            OpenScene(); EyeFrom(eye, at, 46, new Vector3(-1.4f, 0.1f, -0.3f)); Sfx("jingle_skill", 0.8f); var t = Ui.Label("Act", scene_, name, 96, Color.white, true); t.raycastTarget = false; Ui.Shadow(t, 0.7f, 5); Ui.Place(t.rectTransform, Center, Center, new Vector2(0, 60), new Vector2(1500, 130)); var u = Ui.Label("Next", scene_, next, 34, Hud.Gold, true); u.raycastTarget = false; Ui.Shadow(u, 0.7f, 3); Ui.Place(u.rectTransform, Center, Center, new Vector2(0, -30), new Vector2(1500, 56)); skip = false; for (float s = 0; s < 6 && !skip; s += Time.deltaTime) yield return null; CloseScene(); westLook = null;
        }
    }
}
