using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Act 5, "Longhorn", in Texas: an oil family owes Crane everything. Learn the ranch, win the old man over the hard way, and
    /// break the bank that holds his paper.
    public partial class Life
    {
        static readonly Who
            June = new Who { Id = "june", Name = "June Calloway", Model = "Casual3_Female", Skin = 1, Hair = 2, Top = 3, Bottom = 1, Color = "#C4573A", Voice = 2, Pitch = 1.0f, Rate = 1.0f, Hat = "#C9AE82" },
            Royce = new Who { Id = "royce", Name = "Royce Calloway", Model = "Casual_Bald", Skin = 0, Hair = 5, Top = 4, Bottom = 1, Color = "#8C6A3F", Voice = 4, Pitch = 0.8f, Rate = 0.88f, Hat = "#E9E2D0" },
            Lyle = new Who { Id = "lyle", Name = "Lyle Tanner", Model = "Suit_Male", Skin = 1, Hair = 3, Top = 1, Bottom = 2, Color = "#4F5D73", Voice = 1, Pitch = 1.04f, Rate = 1.06f, Hat = "#22252B" },
            Boone = new Who { Id = "boone", Name = "Boone", Model = "Casual2_Male", Skin = 2, Hair = 1, Top = 2, Bottom = 1, Color = "#5E4A3A", Voice = 3, Pitch = 0.92f, Rate = 0.98f, Hat = "#22252B" };

        static Vector3 Ranch => Known("Lazy T Ranch");
        /// Where a horse waits for you at the ranch: just inside the gate.
        static Vector3 Hitch => Shore(-1258, 4771);

        Mission[] HornMissions() => new[]
        {
            new Mission { Name = "Wipe Your Boots", Art = "barn", Par = 540, MedalArt = "handshake", Medal = "Never fell behind", From = June, Call = BootsCall, Parts = new Func<IEnumerator>[] { BootsMeet, BootsRide, BootsDeal }, At = () => Ranch,
                Text = "This is June Calloway. You robbed an airplane with my family's name in it. Come to the Lazy T. Wear jeans." },
            new Mission { Name = "Loose Herd", Art = "barn", Par = 720, MedalArt = "eyes", Medal = "Not one wandered off", From = June, Call = HerdCall, Parts = new Func<IEnumerator>[] { HerdIn, HerdThieves, HerdAfter }, At = () => Known("Longhorn Drive"),
                Text = "Somebody cut our fence. I've got ten longhorns headed for the interstate and one of me." },
            new Mission { Name = "Black Gold", Art = "racing-car", Par = 780, MedalArt = "crown", Medal = "Led from halfway", From = June, Call = GoldCall, Parts = new Func<IEnumerator>[] { GoldHear, GoldRace, GoldAfter }, At = () => Known("Oil Field"),
                Text = "Daddy says the wells are drying up. I've seen the trucks leave full. Somebody's reading the meter wrong on purpose." },
            new Mission { Name = "Neon Boots", Art = "boxing-glove", Par = 660, MedalArt = "boxing-glove", Medal = "Hands only", From = Royce, Call = NeonCall, Parts = new Func<IEnumerator>[] { NeonFight, NeonTalk, NeonRun }, At = () => Known("Big Buck's Honky-Tonk"),
                Text = "Crane's banker drinks at Big Buck's on Thursdays. I'm too old to hit him. Are you busy?" },
            new Mission { Name = "Eight Seconds", Art = "crown", Par = 600, MedalArt = "crown", Medal = "First try", From = June, Call = EightCall, Parts = new Func<IEnumerator>[] { EightDare, EightRide, EightAfter }, At = () => Known("Cowtown Coliseum"),
                Text = "Daddy only trusts people he's seen in the dirt. There's a bull at the coliseum tonight. I'm so sorry." },
            new Mission { Name = "Exchange Avenue", Art = "motorway", Par = 840, MedalArt = "eyes", Medal = "Not one wandered off", From = Royce, Call = DriveCall, Parts = new Func<IEnumerator>[] { DriveUp, DriveFight, DriveSold }, At = () => Known("Fort Worth Stockyards"),
                Text = "We're taking the herd down Exchange Avenue, like my granddaddy did. Crane can watch from the sidewalk." },
            new Mission { Name = "Paper on the Ranch", Art = "bank", Par = 780, MedalArt = "eyes", Medal = "Never noticed", From = June, Call = DeedCall, Parts = new Func<IEnumerator>[] { DeedPlan, DeedTake, DeedAfter }, At = () => Known("Emerald Tower"),
                Text = "Every deed Crane holds in Texas is in one green building. Bring a big coat." },
            new Mission { Name = "High Five", Art = "motorway", Par = 840, MedalArt = "racing-car", Medal = "Car in one piece", From = June, Call = FiveCall, Parts = new Func<IEnumerator>[] { FiveChase, FiveBag, FiveRun }, At = () => Known("Reunion Tower"),
                Text = "Lyle's moving the money tonight, all of it, by road. Bring the fastest thing you've got." },
            new Mission { Name = "The Lazy T", Art = "shield", Par = 900, MedalArt = "shield", Medal = "June unhurt", From = Royce, Call = LazyCall, Parts = new Func<IEnumerator>[] { LazyHold, LazyFight, LazyAfter }, At = () => Ranch,
                Text = "Headlights on the farm road. A lot of them. I've sent the hands home. You don't have to come." },
            new Mission { Name = "Longhorn", Art = "crown", Par = 720, MedalArt = "eyes", Medal = "Walked away clean", From = Crane, Call = LongCall, Parts = new Func<IEnumerator>[] { LongFair, LongOut, LongEnd }, At = () => Known("State Fair of Texas"),
                Text = "I've never been to a fair. Meet me under the cowboy. I'll buy you something fried." },
        };

        // ---------- 1. Wipe Your Boots ----------

        IEnumerator BootsCall()
        {
            yield return Tell(June, "You've got a ledger with my name on every page, and I've got a daddy who's cleaning his shotgun."); yield return Tell(Me, "Is that a threat?"); yield return Tell(June, "It's Tuesday. He always cleans it on Tuesday. Come to the ranch.");
        }

        IEnumerator BootsMeet()
        {
            yield return Visit(June, Shore(-1266, 4764), "barn", "Meet June Calloway at the ranch gate", "Lazy T Ranch"); yield return Say((June, "You're shorter than the news makes you."), (Me, "Crane said to wipe my boots."), (June, "He would. He's wiped his on us for nine years."), (June, "He bought the note on the ranch the winter the wells froze. He was so nice about it. He brought a pie."), (Me, "And the airplane?"), (June, "Our oil goes out, his money comes back clean, and Daddy signs where he's told. Can you ride?"), (Me, "Ride what?"), (June, "Oh, this is going to be fun.")); CloseScene();
        }

        IEnumerator BootsRide()
        {
            yield return SaddleUp(Hitch, 90, "Get on the horse", "Lazy T Ranch");
            yield return RideTo(new[] { Shore(-1172, 4771), Shore(-1066, 4771), Shore(-1064, 4900), Shore(-1066, 4774), Shore(-1190, 4771), Shore(-1262, 4771) }, "Lazy T Ranch", "Ride the ranch with June", June, 1, "That's Biscuit. Push the stick up and she'll go. Don't tell her you're new. She knows.", new[] { "My great-granddaddy won this place in a card game. We don't talk about how.", "House, barn, stable. Four generations, and one signature could take all of it.", "Those are the good horses. No, you can't have one. Well. Ask me later.", "Lean back when she stops. ...There you go. You looked almost like a person." });
        }

        IEnumerator BootsDeal()
        {
            yield return Visit(Royce, Shore(-1250, 4764), "barn", "Meet Royce Calloway", "Lazy T Ranch", June); yield return Say((Royce, "So you're the one who stole my airplane."), (Me, "It was Crane's airplane."), (Royce, "It was my oil in it."), (June, "Daddy."), (Royce, "I shook that man's hand. A Calloway shakes hands, that's the end of it. That's how I got here."));
            yield return Choose("Royce Calloway", "He's looking at your shoes.", ("I'll get your ranch back", "barn", "No price. You need friends out here"), ("I want his bank", "bank", "You get the land. I break the man"), ("What's it worth to you?", "money-bag", "Business first. He'll respect it, and hate it"));
            if (chose == 0) { Pick_("royce friend", "royce bank", "royce price"); yield return Tell(Royce, "Nobody does a thing for nothing. ...But I'll let you try.", On(Royce)); } else if (chose == 1) { Pick_("royce bank", "royce friend", "royce price"); yield return Tell(Royce, "Break him, then. I'd like to hear the noise it makes.", On(Royce)); } else { Pick_("royce price", "royce friend", "royce bank"); yield return Tell(Royce, "Least you say it out loud. Crane sent a pie.", On(Royce)); }
            CloseScene(); Hud.Say("June Calloway is on your crew", Hud.Mint, 3.5f); Sfx("jingle_skill", 0.7f); yield return Hold_(2);
        }

        // ---------- 2. Loose Herd ----------

        IEnumerator HerdCall()
        {
            yield return Tell(June, "They didn't take a one. They just cut the wire and drove off laughing. It's a message."); yield return Tell(Me, "What does it say?"); yield return Tell(June, "It says moo. Get on a horse.");
        }

        IEnumerator HerdIn()
        {
            yield return SaddleUp(Shore(-214, 5694), 90, "Get on your horse", "Longhorn Drive");
            yield return Herd(new[] { Shore(-104, 5655), Shore(-165, 5690), Shore(-226, 5715), Shore(-248, 5715), Shore(-284, 5715) }, 8, 16, "Bring the longhorns home", "The pasture gate", June, 1, "Get round behind them, and just be there. They'll go the other way. They don't like anybody.", new[] { "Don't run at them! They weigh more than your car.", "See the one with the crooked horn? That's Senator. Let him think it's his idea.", "The gate's by the sign. Push them at the sign.", "You're a natural! At walking very slowly behind things!" });
        }

        IEnumerator HerdThieves() => ClearOut(Shore(-216, 5745), "They've come back to finish it. Run them off", "Longhorn Drive", 4, 3, "Fence cutter", 60, null);

        IEnumerator HerdAfter()
        {
            yield return Visit(June, Shore(-222, 5706), "barn", "Talk to June", "Longhorn Drive"); yield return Say((June, "Wire cutters. Brand new. They've still got the price on."), (Me, "Lone Star Farm and Oil."), (June, "That's Boone. He runs our wells for the bank. For CRANE. He sat at our table at Christmas."), (Me, "Then he won't mind if we drop in.")); CloseScene();
        }

        // ---------- 3. Black Gold ----------

        IEnumerator GoldCall()
        {
            yield return Tell(June, "Boone writes two meter books. One's for Daddy, and one's true."); yield return Tell(Me, "Where's the true one?"); yield return Tell(June, "In his saddlebag. He doesn't trust computers, or anybody with a car.");
        }

        IEnumerator GoldHear() => Overhear(Shore(-1345, 4900), "Boone and his hands", "Oil Field", false, (Boone, "Old man's number is two hundred barrels a day. You write two hundred."), (Lyle, "And what is it really?"), (Boone, "Eleven hundred, Mr. Tanner. She's never pumped better."), (Lyle, "Mr. Crane will call the loan on the first. Broke people don't argue."), (Boone, "June argues."), (Lyle, "Then put the book somewhere June isn't."), (Boone, "Nobody's ever caught this horse, sir. Nobody's ever come close."));

        IEnumerator GoldRace()
        {
            yield return Visit(Boone, Shore(-1346, 4790), "racing-car", "Face Boone", "Oil Field"); yield return Say((Boone, "You're the airplane fella. You ride?"), (Me, "Since Tuesday."), (Boone, "Ha! Tell you what. Once round the field. You beat me, you can have what's in the bag."), (Me, "And if you beat me?"), (Boone, "I keep the bag, and that hat you're about to buy.")); CloseScene(); if (OldCast(Boone) is Avatar a) Drop(a.gameObject);
            yield return HorseRace(new[] { Shore(-1346, 4776), Shore(-1476, 4772), Shore(-1606, 4776), Shore(-1738, 4776), Shore(-1850, 4860), Shore(-1862, 5040), Shore(-1850, 5220), Shore(-1735, 5330), Shore(-1660, 5160), Shore(-1540, 5130), Shore(-1476, 4950), Shore(-1352, 4945), Shore(-1346, 4800) }, "Oil Field", new[] { Boone, Lyle, Tully }, "He tips his hat at you.");
        }

        IEnumerator GoldAfter()
        {
            yield return Visit(Boone, Spot(YouAt + Toward(YouAt) * 6 + new Vector3(4, 0, 2), 0.5f), "open-book", "Collect the book", "Oil Field"); yield return Say((Boone, "That's... that's a bank horse. She's never lost."), (Me, "The bag."), (Boone, "He'll have my hide. You know that? He'll be real polite, and he'll have my hide."));
            yield return Choose("Boone", "He sat at their table at Christmas.", ("Tell Royce yourself", "handshake", "Look him in the eye. That's the price"), ("Start running", "running-shoe", "You've got a fast horse"), ("Keep writing both books", "joker", "Only now, send me the real one"));
            if (chose == 0) { Pick_("boone tells", "boone runs", "boone writes"); yield return Tell(Boone, "I'd rather you shot me. ...All right. All right.", On(Boone)); } else if (chose == 1) { Pick_("boone runs", "boone tells", "boone writes"); yield return Tell(Boone, "Second fastest.", On(Boone)); } else { Pick_("boone writes", "boone tells", "boone runs"); yield return Tell(Boone, "Three books. I can barely spell ONE.", On(Boone)); } CloseScene();
            yield return Phone(June, (Me, "Eleven hundred barrels a day."), (June, "...Nine years. We sold Mama's piano."), (Me, "Who's Mr. Tanner?"), (June, "Lyle Tanner. He's the bank. He wears a hat, and he's never once been outdoors in it."));
        }

        // ---------- 4. Neon Boots ----------

        IEnumerator NeonCall()
        {
            yield return Tell(Royce, "He'll have two men and a fancy drink. The men are for show. So's the drink."); yield return Tell(Me, "You want me to hurt him?"); yield return Tell(Royce, "I want him to tell you where he keeps our paper. How you ask is between you and him.");
        }

        IEnumerator NeonFight()
        {
            var at = Known("Big Buck's Honky-Tonk"); yield return FistFight(Boone_, at, "Get past Lyle's man", "Big Buck's Honky-Tonk", "Mr. Tanner's having his supper. You can have yours through a straw.", 110, 0.6f);
        }
        static readonly Who Boone_ = new Who { Id = "tiny", Name = "Tiny", Model = "Casual_Bald", Skin = 1, Hair = 0, Top = 2, Bottom = 1, Color = "#6E4A3A", Voice = 3, Pitch = 0.78f, Rate = 0.9f, Hat = "#22252B" };

        IEnumerator NeonTalk()
        {
            yield return Visit(Lyle, Known("Big Buck's Honky-Tonk") + new Vector3(5, 0, 3), "bank", "Talk to Lyle Tanner", "Big Buck's Honky-Tonk"); yield return Say((Lyle, "That was Tiny! Nobody's ever put Tiny down! He has a little plaque!"), (Me, "Where's the Calloway note?"), (Lyle, "You can't just walk in and... it's in the Emerald Tower. Everybody's is. Half of Texas is in that room."), (Me, "How many ranches?"), (Lyle, "Forty-one. He doesn't even want them. He just likes it when people have to ask."));
            yield return Choose("Lyle Tanner", "There's a tiny umbrella in his drink. It's shaking.", ("Go and tell Crane", "telephone-receiver", "Let him know I'm coming"), ("You never saw me", "eyes", "Finish your drink. Keep your mouth shut"), ("Work for me", "handshake", "He's going to blame you either way"));
            if (chose == 0) { Pick_("lyle tells", "lyle quiet", "lyle ours"); yield return Tell(Lyle, "He'll be so disappointed in me. That's worse. You don't KNOW how that's worse.", On(Lyle)); } else if (chose == 1) { Pick_("lyle quiet", "lyle tells", "lyle ours"); yield return Tell(Lyle, "Saw who?", On(Lyle)); } else { Pick_("lyle ours", "lyle tells", "lyle quiet"); yield return Tell(Lyle, "Do I get dental?", On(Lyle)); } CloseScene();
        }

        IEnumerator NeonRun() => Getaway(June, Known("Big Buck's Honky-Tonk"), Ranch, "Lazy T Ranch", 3, "Get June home to the ranch", "Trucks! Those are Lyle's trucks! Go, go, go!", new[] { "Did you really put TINY down?", "Take the farm road. They've never driven on dirt in their lives.", "Forty-one ranches. I know every one of those families.", "Daddy's going to act like he doesn't like you. Bring him a coffee. Black." });

        // ---------- 5. Eight Seconds ----------

        IEnumerator EightCall()
        {
            yield return Tell(June, "His name's Tax Season."); yield return Tell(Me, "Whose name?"); yield return Tell(June, "The bull's.");
        }

        IEnumerator EightDare()
        {
            yield return Visit(Royce, Shore(-646, 6771), "crown", "Meet Royce outside the coliseum", "Cowtown Coliseum", June); yield return Say((Royce, "Forty-one families. They'll stand up to Crane if I ask them. And they'll ask me who you are."), (Me, "What will you tell them?"), (Royce, "Nothing. They'll be sitting right there. You stay on eight seconds, you can talk to anybody in this county."), (June, "You can hold on with one hand. You're not ALLOWED to hold on with two."), (Me, "Any advice?"), (Royce, "Don't let go."), (June, "Lean against him. Whichever way you're sliding, lean the other. And fall well.")); CloseScene();
        }

        /// In through the coliseum's doors, just by walking up to them.
        IEnumerator IntoRodeo()
        {
            var door = Footing(Shore(-651.0f, 6765)); skyFoot = Spot(Shore(-648.6f, 6765), 0.5f, false); Goal("crown", "Go in through the big doors", skyFoot, "Cowtown Coliseum"); goalAt = skyFoot; pilot = Pilot.None; OnlySky("rodeo"); bool near = false;
            while (true) { near = !InCar && FarFrom(door) < 2.6f; if (skyRoom.Unfinished) { var clock = System.Diagnostics.Stopwatch.StartNew(); do skyRoom.BuildSome(); while (skyRoom.Unfinished && clock.Elapsed.TotalMilliseconds < (near ? 30 : 3)); } if (near && !skyRoom.Unfinished && !Hud.Busy) break; yield return null; } skyRoom.Exit.Acts.Clear(); ClearWaypoint(false, true); StepOver(skyRoom, 1.4f, 2.2f, 90); gunOut = false; yield return null;
        }

        IEnumerator EightRide()
        {
            yield return IntoRodeo(); var w = skyRoom; bool out_ = false, rode = false; w.Exit.Add(new Act { Name = "Back out to the street", Door = true, Minutes = 0, Blocked = s => !rode ? "They're all looking at you" : null, OnDone = l => out_ = true });
            var b = Mine_(Beast.Spawn(w.transform, Beast.Kind.Bull, w.RodeoChute, 180, 4)); yield return BullRide(b, w.RodeoChute, 180, w.RodeoMiddle, 9.2f, 8, w.RodeoRail, w.SetChute); rode = true;
            Goal("crown", "Take a bow, then walk out"); pilot = Pilot.Room; pilotSpot = w.Exit.Stand; pilotUse = "down"; while (!out_) { if (!SkyFight) break; yield return null; } pilot = Pilot.None; LeaveSky(); yield return Hold_(1);
        }

        IEnumerator EightAfter()
        {
            yield return Visit(Royce, Shore(-645, 6758), "handshake", "Talk to Royce", "Cowtown Coliseum", June); yield return Say((June, "You STAYED on! On Tax Season!"), (Royce, "Hm."), (June, "That's him crying."), (Royce, "I rode that bull's granddaddy in seventy-four. He gave me this."));
            yield return Choose("The buckle", "It's silver, it's the size of a plate, and it's older than you.", ("Wear it", "crown", "Tonight you earned it"), ("Give it to June", "handshake", "It belongs to the next Calloway"), ("Win your own", "racing-car", "You'll be back for one"));
            if (chose == 0) { Pick_("buckle worn", "buckle june", "buckle later"); yield return Tell(Royce, "It's too big for you. It was too big for me.", On(Royce)); } else if (chose == 1) { Pick_("buckle june", "buckle worn", "buckle later"); yield return Tell(June, "Daddy, I can't even... you never once said I could.", On(June)); yield return Tell(Royce, "I'm saying it now.", On(Royce)); } else { Pick_("buckle later", "buckle worn", "buckle june"); yield return Tell(Royce, "Now THAT'S the right answer.", On(Royce)); }
            yield return Tell(Royce, "Saturday we drive the herd through town. All forty-one brands. You'll ride up front.", On(Royce)); CloseScene();
        }

        // ---------- 6. Exchange Avenue ----------

        IEnumerator DriveCall()
        {
            yield return Tell(Royce, "They used to bring four million head down this street. Folks shut their windows for the dust."); yield return Tell(Me, "And today?"); yield return Tell(Royce, "Today they'll get their phones out. That's fine. Let him see it on every one of them.");
        }

        IEnumerator DriveUp()
        {
            yield return SaddleUp(Shore(-640, 6446), 180, "Get on your horse", "Exchange Avenue");
            yield return Herd(new[] { Shore(-640, 6474), Shore(-640, 6560), Shore(-640, 6660), Shore(-640, 6770), Shore(-640, 6848) }, 10, 15, "Take the herd up Exchange Avenue", "The stock pens", June, 1, "Nice and slow. Stay behind them, stay wide, and SMILE. People are filming!", new[] { "Look at them all! There's the Abbotts. There's old Mrs. Reyes. They came!", "Keep them out of the saloon. It's happened before.", "Under the sign now. Daddy's got his hat off. He never takes his hat off.", "Pens are just past the coliseum. Easy, Senator. EASY." });
        }

        IEnumerator DriveFight() => HoldOut(Royce, Shore(-646, 6826), "Get to Royce, they're coming down the alley", "The stock pens", 2, 4, "Not in front of my cattle, you don't!");

        IEnumerator DriveSold()
        {
            yield return Visit(Royce, Shore(-646, 6826), "handshake", "See if Royce is all right", "The stock pens", June); yield return Say((Royce, "He shot at me on Exchange Avenue. In front of God and the Channel 5 truck."), (June, "Forty-one families saw it, Daddy."), (Royce, "They just told me. Every one. They'll stop paying him, the day their paper's in their own hands."), (Me, "It's all in one room."), (Royce, "Then what are you standing here for?")); CloseScene();
        }

        // ---------- 7. Paper on the Ranch ----------

        IEnumerator DeedCall()
        {
            yield return Tell(June, "Seventy-two floors of glass, and it glows green all night. It looks like a lizard's idea of a bank."); yield return Tell(Me, "Where do they take the papers in?"); yield return Tell(June, Picked("lyle ours") ? "Lyle drew us a map. He drew himself on it. With a cape." : "Out front, by the van. Every Friday, one case.");
        }

        IEnumerator DeedPlan()
        {
            var at = Known("Emerald Tower"); pilot = Pilot.None; Goal("bank", "Go to the Emerald Tower", at, "Emerald Tower"); while (FarFrom(at) > 120) yield return null; MarkNear(at, 78); while (Hud.Busy || InFight) yield return null;
            yield return Choose("The Emerald Tower", "One case, forty-one ranches, and a lot of men in matching jackets.", ("Ask for it loudly", "crossed-swords", "Loud. Everybody goes home sore"), ("Lift it", "eyes", "Quiet. Nobody may see you"), (Picked("lyle ours") ? "Let Lyle sign it out" : "Follow the van", "joker", Picked("lyle ours") ? "Clever. He's got the pen" : "Clever. They'll lead you to it"));
            if (chose == 0) Pick_("paper loud", "paper quiet", "paper clever"); else if (chose == 1) Pick_("paper quiet", "paper loud", "paper clever"); else Pick_("paper clever", "paper loud", "paper quiet");
        }

        IEnumerator DeedTake()
        {
            var at = Known("Emerald Tower"); if (Picked("paper loud")) { yield return ClearOut(at, "Clear the front of the bank", "Emerald Tower", 6, 4, "Bank guard", 70); yield return TakeIt(at, "bank", "Take the case", "Emerald Tower", 0, StoryCase, "Take the case", "Half of Texas. It's heavier than it looks.", false, false, 40); }
            else if (Picked("paper quiet")) yield return TakeIt(at, "bank", "Take the case", "Emerald Tower", 5, StoryCase, "Take the case", "Half of Texas. It's heavier than it looks.", true, true, 55, 62, "Bank guard");
            else if (Picked("lyle ours")) { yield return Overhear(at, "Lyle and the guards", "Emerald Tower", false, (Lyle, "Friday case. I'm signing it out. For... audit."), (Voss, "It's Saturday, Mr. Tanner."), (Lyle, "That's what makes it a surprise audit."), (Voss, "Does Mr. Crane know?"), (Lyle, "Would you like to be the one who rings him at supper?"), (Voss, "...Sign here.")); }
            else { yield return ChaseCar("the bank van", "van", "#1F5A3E", at, "Emerald Tower", new[] { Known("Woodall Park"), Known("Deep Ellum"), Known("Reunion Tower"), Known("Emerald Tower") }, 24, "They've seen you! Stay on that van!"); yield return TakeIt(storyCarAt, "bank", "Take the case out of the van", "The bank van", 0, StoryCase, "Take the case", "Half of Texas. It's heavier than it looks.", false, false, 0); }
        }

        IEnumerator DeedAfter()
        {
            yield return Phone(June, (June, "Read me ours. Just the top line."), (Me, "Calloway, Royce. Four thousand acres, one house, one barn, \"and all cattle, including Senator.\""), (June, "He put SENATOR in it?"), (Me, "They're copies, June. All of them. Lyle's got the real ones."), (June, "Then we go and get Lyle."));
        }

        // ---------- 8. High Five ----------

        IEnumerator FiveCall()
        {
            yield return Tell(June, Picked("lyle ours") ? "Crane found out about Lyle. He's not driving that car, he's IN it. Go!" : "The real deeds and nine years of cash, in the back of one car. He's running for Oklahoma."); yield return Tell(Me, "Which way?"); yield return Tell(June, "Every way out of Dallas goes through the High Five. Five roads on top of each other, ninety feet up. Don't look down.");
        }

        IEnumerator FiveChase() => ChaseCar("the banker", "bl-luxe", "#1F2A24", Known("Reunion Tower"), "Reunion Tower", new[] { Known("Woodall Park"), Shore(-752, 8826), Shore(West.BushX + 4, 8833) }, 31, "He's seen you! Whoever's driving that thing can DRIVE!", new[] { null, West.Through(West.Central.Up, FiveRight(), West.Lbj.Up), West.Through(West.Central.Down, FiveLeft(), West.Lbj.Up) });
        // Up the 75 and round to the 635; then round the Bush, back down the 75 and over the top of all five.
        static West.Road FiveRight() => FiveRamp(West.Central.Up, West.Lbj.Up); static West.Road FiveLeft() => FiveRamp(West.Central.Down, West.Lbj.Up);
        static West.Road FiveRamp(West.Road from, West.Road to) => West.Ramps.Find(r => from.Off(r.P[0].x, r.P[0].z, out _, out _) < 5 && to.Off(r.P[r.P.Count - 1].x, r.P[r.P.Count - 1].z, out _, out _) < 5);

        IEnumerator FiveBag()
        {
            yield return Visit(Lyle, storyCarAt, "bank", "Get Lyle out of the car", "The banker's car"); yield return Say((Lyle, "I want it known that I was sick in a two-hundred-thousand-dollar car."), (Me, "The deeds, Lyle."), (Lyle, "Under the seat. All forty-one. Real ink. He makes them use a fountain pen."), (Me, "And the cash?"), (Lyle, "The trunk. Please, take it. Every time I look at it I get a rash.")); CloseScene();
        }

        IEnumerator FiveRun() => Getaway(June, storyCarAt, Known("Fort Worth Stockyards"), "Fort Worth Stockyards", 5, "Get the deeds to Fort Worth", "I've got the deeds! I'm sitting on them! DRIVE!", new[] { "The Abbotts. The Reyeses. The Hoffs. I'm going to read them all out loud.", "There's a helicopter. No, it's a billboard. Sorry. Keep going!", "He'll come to the ranch now. You know that. It's the only thing left to come for.", "There's the river! Nearly home!" });

        // ---------- 9. The Lazy T ----------

        IEnumerator LazyCall()
        {
            yield return Tell(Royce, "I count nine trucks. He's not sending lawyers this time."); yield return Tell(Me, "Where's June?"); yield return Tell(Royce, "In the yard, with a rifle, telling me to go inside. She gets that from her mother."); yield return Tell(Me, "Put the coffee on.");
        }

        IEnumerator LazyHold() => HoldOut(June, Shore(-1178, 4800), "Hold the ranch with June", "Lazy T Ranch", 3, 4, "They're through the gate! Stay off the porch, I just PAINTED it!");

        IEnumerator LazyFight() => FistFight(Boone_, Shore(-1262, 4771), "Tiny wants another go", "Lazy T Ranch", "They took my plaque down because of you.", 150, 0.7f);

        IEnumerator LazyAfter()
        {
            yield return Visit(Royce, Shore(-1172, 4776), "barn", "Find Royce", "Lazy T Ranch", June); yield return Say((Royce, "Sun's coming up. I always liked it best with nobody shooting."), (June, Picked("boone tells") ? "Boone came, Daddy. He stood right there by the barn with you. All night." : Picked("boone writes") ? "Boone rang ahead. That's how we knew it was nine." : "You could've gone inside."), (Royce, "Hm."), (Royce, Picked("royce friend") ? "You said no price. I didn't believe it. I'd like to say I'm sorry, and I'd like to only say it once." : Picked("royce bank") ? "You said you'd break his bank. I heard it go from here." : "You named a price, first day. I've been trying to think what's fair. I don't believe there's a number."), (Me, "He'll want to see me now."), (Royce, "Then see him. And look at his hands when he talks. That's where he keeps it.")); CloseScene();
        }

        // ---------- 10. Longhorn ----------

        IEnumerator LongCall()
        {
            yield return Tell(Crane, "Forty-one ranches. Do you know what they were worth to me? Nothing at all. I just liked having them."); yield return Tell(Me, "I heard."); yield return Tell(Crane, "Come and eat something terrible with me. No guns. There are children here.");
        }

        IEnumerator LongFair()
        {
            yield return Visit(Crane, Shore(4, 9340), "crown", "Meet Crane at the State Fair", "State Fair of Texas"); yield return Say((Crane, "They fry the butter. The BUTTER. I've had two."), (Me, "You sent nine trucks to an old man's house."), (Crane, "I did. And you sat up all night with him. I keep trying to find the thing you'll put down, and you keep picking things up."), (Crane, "My bank's gone. My plane's in a barn, I'm told, with a cow. I have one house left, and it's a long way up."), (Crane, "But those deeds. They're yours tonight. Forty-one families. So tell me, now that you're holding it. How does it feel?"));
            yield return Choose("The deeds", "He's watching your hands.", ("Burn them", "bomb", "Nobody owes anybody. It ends here"), ("Keep them", "locked", "They owe you now, and they'd thank you for it"), ("Give Royce the box", "handshake", "Let a Calloway shake on it"));
            if (chose == 0) { Pick_("deeds burned", "deeds kept", "deeds royce"); yield return Tell(Crane, "Hm. I'd have bet the mountain on you keeping them.", On(Crane)); } else if (chose == 1) { Pick_("deeds kept", "deeds burned", "deeds royce"); yield return Tell(Crane, "There it is. It's warm, isn't it? It's warm for years.", On(Crane)); } else { Pick_("deeds royce", "deeds burned", "deeds kept"); yield return Tell(Crane, "You'd trust him? With everything? How do you people SLEEP?", On(Crane)); }
            yield return Tell(Crane, "It's snowing at my place. Bring a coat. I don't think there'll be another conversation after that one.", On(Crane)); CloseScene(); var a = On(Crane); if (a != null) storyWalk.Add(Stroll(a, Spot(a.transform.position + new Vector3(-16, 0, 10), 0.5f), 1.4f)); yield return Hold_(3);
        }

        IEnumerator LongOut() => ClearOut(Shore(0, 9266), "He said no guns. He didn't say whose. Get out of the gate", "The fair gate", 5, 3, "Crane's man", 68);

        IEnumerator LongEnd()
        {
            westLook = High(-1080, 0, 4900); Goal("barn", "It's a long way up"); yield return Hold_(1.5f); while (InFight || Hud.Busy) yield return null;
            yield return Phone(June, (June, Picked("deeds burned") ? "Daddy lit his cigar off ours. He doesn't even smoke." : Picked("deeds kept") ? "The families say thank you. They said it kind of quiet. They know who's got the box." : "He read every name out loud and handed them back, one by one. It took three hours. Nobody left."), (Me, "Crane's gone north."), (June, "Steamboat. It's twelve below up there."), (June, "Dot's flying us. She says she's found her glasses. I'm bringing Biscuit. Don't argue."));
            Pick_("act five"); yield return ActEnd("LONGHORN", "Act 5 complete   ·   Next, Whiteout", High(-1330, 26, 4720), High(-1080, 0, 4900));
        }
    }
}
