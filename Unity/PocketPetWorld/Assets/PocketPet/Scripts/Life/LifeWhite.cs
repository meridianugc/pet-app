using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Act 6, "Whiteout": Steamboat Springs and Breckenridge, missions 46 to 56. Crane has one house left and it stands above the trees.
    /// A patrolman who built his road, everybody who came for you, a mountain that comes down, a night you can't see through, and four
    /// ways it can end. Whichever you pick, the world is still yours afterwards. Sleds and the avalanche: LifeSled.cs.
    public partial class Life
    {
        static readonly Who
            Bear = new Who { Id = "bear", Name = "Bear Lindqvist", Model = "Casual2_Male", Skin = 0, Hair = 5, Top = 6, Bottom = 1, Color = "#4F7F9E", Voice = 4, Pitch = 0.76f, Rate = 0.9f };

        /// The middle of one of Breckenridge's ski runs (2 leads up to Crane's gate, 5 comes down to Peak 9).
        static Vector3 SkiLane(int n, float z) => Shore(-4320 + 124 * n - 14 * Mathf.Sin(z * 0.012f), z);
        static Vector3 LiftFoot => Shore(-3722, 7698);
        static Vector3 Lodge => Known("High Lonesome");
        static Vector3[] LodgeTrail => new[] { Shore(-3842, 7696), Shore(-3958, 7694), SkiLane(2, 7664), SkiLane(2, 7500), SkiLane(2, 7330), SkiLane(2, 7180), Shore(-4071, 7098) };
        static Vector3[] LodgeDown => new[] { SkiLane(2, 7180), SkiLane(2, 7330), SkiLane(2, 7500), SkiLane(2, 7664), Shore(-3958, 7694), Shore(-3842, 7696), LiftFoot };

        Mission[] WhiteMissions() => new[]
        {
            new Mission { Name = "Bring a Coat", Art = "coat", Par = 540, MedalArt = "snowflake", Medal = "Kept it upright", From = June, Call = CoatCall, Parts = new Func<IEnumerator>[] { CoatMeet, CoatBear, CoatRide }, At = () => Known("Steamboat Springs"),
                Text = "We're in Steamboat. Dot landed on a highway. Biscuit is fine. I am not fine. Bring a coat." },
            new Mission { Name = "Twelve Below", Art = "hot-springs", Par = 720, MedalArt = "shield", Medal = "The car came through clean", From = Hale, Call = TwelveCall, Parts = new Func<IEnumerator>[] { TwelveMeet, TwelveFight, TwelveRun, TwelveAfter }, At = () => Known("Hot Springs"),
                Text = "I'm off duty. I'm in a bathing suit. If you tell anyone either of those things I'll arrest you. Strawberry Park." },
            new Mission { Name = "Ski Patrol", Art = "bomb", Par = 720, MedalArt = "eyes", Medal = "Nobody saw you", From = Bear, Call = PatrolCall, Parts = new Func<IEnumerator>[] { PatrolTake, PatrolRun, PatrolAfter }, At = () => Known("Howelsen Hill"),
                Text = "The patrol shack at Howelsen. They took it off me with four men and a padlock. There's something in there we need." },
            new Mission { Name = "Rabbit Ears", Art = "racing-car", Par = 720, MedalArt = "racing-car", Medal = "Never fired at the car", From = Dot, Call = EarsCall, Parts = new Func<IEnumerator>[] { EarsChase, EarsRenn }, At = () => Known("Steamboat Springs"),
                Text = "Black car leaving the courthouse with a month's pay for everybody he's got left. It's going over the pass. So are you." },
            new Mission { Name = "Counting Chairs", Art = "aerial-tramway", Par = 660, MedalArt = "eyes", Medal = "Never noticed", From = Bear, Call = ChairsCall, Parts = new Func<IEnumerator>[] { ChairsTail, ChairsHear, ChairsAfter }, At = () => Known("Peak 9"),
                Text = "Lawyer from Los Angeles just bought every hot chocolate at Peak 9. Tips like a guilty man. Come and look." },
            new Mission { Name = "No Engines", Art = "horse", Par = 780, MedalArt = "horse", Medal = "Nobody saw you", From = June, Call = EngineCall, Parts = new Func<IEnumerator>[] { EngineUp, EngineTake, EngineDown }, At = () => Shore(-3560, 8420),
                Text = "He's got men on Boreas Pass who listen for engines. So I had a thought. The thought is Biscuit." },
            new Mission { Name = "Last Crew, Last Plan", Art = "busts-in-silhouette", Par = 780, MedalArt = "shield", Medal = "Bear unhurt", From = Bear, Call = PlanCall_, Parts = new Func<IEnumerator>[] { CrewCome, CrewPlan, CrewHold }, At = () => Known("The Old Barn"),
                Text = "There are people in my barn. They all say they're with you. One of them is wearing a wetsuit." },
            new Mission { Name = "The Mountain Moves", Art = "snow-capped-mountain", Par = 780, MedalArt = "running-shoe", Medal = "Never let it get close", From = Bear, Call = MoveCall, Parts = new Func<IEnumerator>[] { MoveUp, MovePlant, MoveRun, MoveAfter }, At = () => LiftFoot,
                Text = "One road up to him. By tonight, no road. Meet me at the bottom of Peak 9 and don't be late, I only have one speech." },
            new Mission { Name = "Whiteout", Art = "snowflake", Par = 900, MedalArt = "snowflake", Medal = "Never hit on the way up", From = Bear, Call = StormCall, Parts = new Func<IEnumerator>[] { StormUp, StormGate, StormYard }, At = () => LiftFoot,
                Text = "It's here. You can't see your own hands. It's perfect. Bottom of Peak 9." },
            new Mission { Name = "High Lonesome", Art = "crown", Par = 1080, MedalArt = "boxing-glove", Medal = "Beat him with your hands", From = Crane, Call = LoneCall, Parts = new Func<IEnumerator>[] { LoneBack, LoneHall, LoneCrane, LoneChoice }, At = () => Lodge,
                Text = "The door isn't locked. It never was. That's the part nobody ever understood." },
            new Mission { Name = "Untouchable", Art = "glowing-star", Par = 1080, MedalArt = "red-heart", Medal = "The way you wanted it", From = Bear, Call = LastCall, Parts = new Func<IEnumerator>[] { LastDown, LastRoad, LastMeet, LastWord }, At = () => LiftFoot,
                Text = "Storm's blown out. You should see it up here. Come down when you're ready. Everybody's waiting." },
        };

        // ---------- 1. Bring a Coat ----------

        IEnumerator CoatCall()
        {
            yield return Tell(June, "Dot landed a cargo plane on a highway, in the snow, with a horse in it."); yield return Tell(Me, "How's the horse?"); yield return Tell(June, "Better than me. We're on Lincoln Avenue. Bring a coat. Bring ALL your coats.");
        }

        IEnumerator CoatMeet()
        {
            yield return Visit(June, Known("Steamboat Springs"), "coat", "Meet June and Dot on Lincoln Avenue", "Steamboat Springs", Dot); yield return Say((June, "I can't feel my face. Is it still on?"), (Dot, "It's there. It's complaining."), (Me, "Where's his place?"), (Dot, "Over the pass. Breckenridge. Up between two mountains, where the trees quit. I flew by it. It's got a gate, a pad, and nothing else for a mile."), (Me, "How do we get up?"), (June, "That's the trouble. Everybody in town says ask Bear. And then they won't say anything else."), (Dot, "I thought it was an actual bear.")); CloseScene();
        }

        IEnumerator CoatBear()
        {
            yield return Visit(Bear, Known("Gondola Square"), "sled", "Find somebody called Bear", "Gondola Square", June); yield return Say((Bear, "You're the one off the news."), (Me, "You're Bear."), (Bear, "Thirty-one years on ski patrol. I cut the trail to that lodge. He told me it was a rescue hut."), (June, "And it isn't."), (Bear, "First winter, a kid went missing on that slope. I went to the gate for help. They told me it was private property."), (Bear, "I found him. I found him in time. No thanks to them."));
            yield return Choose("Bear Lindqvist", "He's holding out a very large mitten.", ("I need you", "handshake", "Straight. He'd know if it wasn't"), ("What do you want for it?", "money-bag", "Everybody has a price"), ("Show me what you've got", "sled", "Never mind the talking"));
            if (chose == 0) { Pick_("bear asked", "bear paid", "bear raced"); yield return Tell(Bear, "Hm. Nobody's asked me for anything but directions since nineteen ninety-four.", On(Bear)); } else if (chose == 1) { Pick_("bear paid", "bear asked", "bear raced"); yield return Tell(Bear, "I want the gate off its hinges. And a new radio. The radio's not a joke.", On(Bear)); } else { Pick_("bear raced", "bear asked", "bear paid"); yield return Tell(Bear, "Good. I don't like talking. I've said more today than in March.", On(Bear)); }
            CloseScene();
        }

        IEnumerator CoatRide()
        {
            Vector3 Up(float x, float off = 0) => Shore(x, 6480 - 16 * Mathf.Sin(x * 0.013f) + off); yield return SledUp(Up(-4766), 90, "Get on the red snowmobile", "Gondola Square");
            yield return SledTo(new[] { Up(-4700), Up(-4600), Up(-4480), Up(-4370), Up(-4300, 10), Up(-4460, -8), Up(-4620), Up(-4750) }, "Mount Werner", "Follow Bear up the mountain", Bear, "Thumb's the throttle. Lean uphill. If you fall off, fall off the high side.", new[] { "This is the easy one. His has trees.", "You brake too much. The snow does that for you.", "See the pass? His road's behind that. Twelve miles, one way in.", "Not bad. You ride like somebody's chasing you. Good. Somebody will be." });
            Pick_("met bear");
        }

        // ---------- 2. Twelve Below ----------

        IEnumerator TwelveCall()
        {
            yield return Tell(Hale, "I handed in my badge on Friday."); yield return Tell(Me, "Why?"); yield return Tell(Hale, "Because every file I had on Silas Crane went missing on Thursday. Come to the hot springs. It's the only place in Colorado you can't hide a wire.");
        }

        IEnumerator TwelveMeet()
        {
            yield return Visit(Hale, Known("Hot Springs"), "hot-springs", "Meet Hale at the hot springs", "Hot Springs"); yield return Say((Hale, "Nine years. I had a room of paper. I came in and it was just a room."), (Me, "I've got paper. His flight book. His bank. Forty-one deeds."), (Hale, "I know. It's the best case anybody ever made against him. And it was made by the last person a jury should believe."), (Hale, "I'm not here to arrest you. I don't have anything to arrest you with. I'm here to ask what happens after."));
            yield return Choose("Ruth Hale", "It's twelve below. She's steaming slightly.", ("You get all of it", "open-book", "Everything I have, when it's done"), ("I'll think about it", "thinking-face", "You'd have it already if I trusted you"), ("There's no after", "crown", "When he's gone, it's mine"));
            if (chose == 0) { Pick_("hale files", "hale maybe", "hale no"); yield return Tell(Hale, "Then I'll need a car. And a towel.", On(Hale)); } else if (chose == 1) { Pick_("hale maybe", "hale files", "hale no"); yield return Tell(Hale, "That's fair. I wouldn't trust me either. I'm the one who keeps catching you.", On(Hale)); } else { Pick_("hale no", "hale files", "hale maybe"); yield return Tell(Hale, "That's what he said, you know. In my first interview. Word for word.", On(Hale)); }
            yield return Tell(Hale, "Don't look round. There are men in suits in the snow. Nobody wears a suit in the snow.", On(Hale)); CloseScene();
        }

        IEnumerator TwelveFight() => ClearOut(Known("Hot Springs"), "They followed her here. Deal with them", "Hot Springs", 5, 3, "Crane's man", 68);
        IEnumerator TwelveRun() => Getaway(Hale, Known("Hot Springs"), Known("Routt County Courthouse"), "the courthouse", 4, "Get Hale to the courthouse", "I left my shoes. I left my SHOES. Drive!", new[] { "I've chased you down so many roads. You're a terrible driver. How did I never catch you?", "There's a judge in that courthouse who doesn't owe him anything. There's one. I checked.", "Left at the bottom! Mind the elk!", "If you tell anyone I screamed, I'll deny it under oath." });

        IEnumerator TwelveAfter()
        {
            yield return Visit(Hale, Known("Routt County Courthouse"), "classical-building", "See Hale to the door", "Routt County Courthouse"); yield return Say((Hale, "Judge Marrow. She's eighty. She's been waiting for somebody to bring her Crane since she was sixty."), (Me, "And if I bring her me as well?"), (Hale, "Then she'd have a very busy week."), (Hale, "He'll run. When it goes wrong, he runs, and he burns what he can't carry. There's one more book. His own. It never leaves that lodge.")); CloseScene();
            Pick_("last book");
        }

        // ---------- 3. Ski Patrol ----------

        IEnumerator PatrolCall()
        {
            yield return Tell(Bear, "You know how we make a slope safe?"); yield return Tell(Me, "Signs?"); yield return Tell(Bear, "Dynamite. Come to Howelsen Hill. Walk softly. I mean around the box.");
        }

        IEnumerator PatrolTake() => TakeIt(Known("Howelsen Hill"), "bomb", "Take Bear's box from the patrol shack", "Howelsen Hill", 5, PatrolBox, "Lift the box, slowly", "It's heavier than it looks. It's humming.", false, true, 50, 66);
        GameObject PatrolBox(Vector3 at) { var g = Prop("Patrol box", at, Yaw(at, MePos)); var t = g.transform; var wood = Shapes.Mat(Shapes.Hex("#B8863E"), 0.2f); var red = Shapes.Mat(Shapes.Hex("#B3202A"), 0.4f); Shapes.RoundedBox(t, new Vector3(0, 0.3f, 0), new Vector3(0.9f, 0.6f, 0.6f), wood, "Box", false, 0.02f); foreach (float y in new[] { 0.12f, 0.48f }) Shapes.Box(t, new Vector3(0, y, 0), new Vector3(0.94f, 0.06f, 0.64f), Shapes.Mat(Shapes.Hex("#6B4A2A"), 0.2f), "Band"); for (int i = 0; i < 5; i++) Shapes.Cylinder(t, new Vector3(-0.28f + i * 0.14f, 0.66f, 0), new Vector3(0.1f, 0.12f, 0.1f), red, "Stick"); Shapes.Box(t, new Vector3(0, 0.3f, 0.305f), new Vector3(0.4f, 0.22f, 0.01f), Shapes.Mat(Shapes.Hex("#F1ECE0"), 0.1f), "Label"); return g; }

        IEnumerator PatrolRun() => Getaway(Bear, Known("Howelsen Hill"), Known("The Old Barn"), "the old barn", 4, "Get the box to the barn. Gently", "It doesn't like bumps. It doesn't like corners either.", new[] { "I used to throw these off a ridge at five in the morning. Best job in the world.", "That was a bump.", "They're shooting at us. We are sitting on forty pounds of dynamite. I want you to think about that.", "There's the barn. My grandfather built it. He'd have liked you. He was a crook too." });

        IEnumerator PatrolAfter()
        {
            yield return Visit(Bear, Known("The Old Barn"), "handshake", "Put the box down with Bear", "The Old Barn", June); yield return Say((June, "Is that DYNAMITE? Next to my HORSE?"), (Bear, "It's asleep."), (Me, "What's it for?"), (Bear, "His road goes under a slope. I've kept that slope quiet for thirty years. I'd like to stop."), (June, Picked("bear paid") ? "You said you only wanted a radio." : "You're enjoying this."), (Bear, "I've been polite for a very long time.")); CloseScene();
        }

        // ---------- 4. Rabbit Ears ----------

        IEnumerator EarsCall()
        {
            yield return Tell(Dot, "I can see it from up here. Black car, snow chains, going like it's late for its own funeral."); yield return Tell(Me, "What's in it?"); yield return Tell(Dot, "Money for his men. No money, no men. Rabbit Ears Pass, hon. Nine thousand four hundred feet. Don't touch the brakes.");
        }

        IEnumerator EarsChase() => ChaseCar("the pay car", "bl-suv", "#15171B", Known("Steamboat Springs"), "Steamboat Springs", new[] { Shore(-5338, 7480), Known("Breckenridge"), Known("Blue River Plaza"), Shore(-5338, 7480), Known("Steamboat Springs") }, 30, "There! And it's seen you! Up the pass!");

        IEnumerator EarsRenn()
        {
            yield return Visit(Renn, storyCarAt, "briefcase", "See who's driving", "The pay car"); yield return Say((Renn, "Don't. My arm's broken. Let me just sit in the snow a minute."), (Me, "Captain. You used to have a tower."), (Renn, "I used to have a pension. There's four hundred thousand in the back. It's for forty men. He pays them on the first. He's never missed a first."), (Me, "What happens if he does?"), (Renn, "Honestly? I'd quite like to find out."));
            yield return Choose("Captain Renn", "She's got snow in her hair and nobody on her radio.", ("Walk away from this", "running-shoe", "Go home. Leave the car"), ("Tell Hale what you know", "detective", "Nine years of it, starting today"), ("Pay them, from me", "crown", "Same men. Same first. My name on it"));
            if (chose == 0) { Pick_("renn gone", "renn tells", "renn ours"); yield return Tell(Renn, "Home. I'd have to look up where that is.", On(Renn)); } else if (chose == 1) { Pick_("renn tells", "renn gone", "renn ours"); yield return Tell(Renn, "She'll want to do it in alphabetical order. I know her type. Fine.", On(Renn)); } else { Pick_("renn ours", "renn gone", "renn tells"); yield return Tell(Renn, "Half of them would take it. The other half are Dutch's cousins.", On(Renn)); }
            CloseScene(); yield return Phone(Crane, (Crane, "It's the first of the month."), (Me, "Is it?"), (Crane, "I've stood in front of forty men in my own hall and told them tomorrow. I've never in my life said tomorrow."));
        }

        // ---------- 5. Counting Chairs ----------

        IEnumerator ChairsCall()
        {
            yield return Tell(Bear, "There's a man here in a cashmere coat asking a ski lift how much it costs."); yield return Tell(Me, "The lift operator?"); yield return Tell(Bear, "No. The lift. Peak 9. He's getting in his car.");
        }

        IEnumerator ChairsTail() => TailCar("Marsh", "bl-luxe", "#1F2A3A", Known("Peak 9"), Known("Peak 8"), "Peak 9", 12);

        IEnumerator ChairsHear() => Overhear(Known("Peak 8"), "Gideon Marsh", "Peak 8", true, (Marsh, "He wants it all sold by Friday. The lifts, the lots, the chairs. He had me COUNT the chairs."), (Dutch, "And us?"), (Marsh, "There's a helicopter on Saturday. It has six seats."), (Dutch, "There's thirty of us up there, Gideon."), (Marsh, "Yes. I noticed that too. He takes the book, he burns the rest, and by Sunday there was never a Silas Crane."), (Dutch, "Which six?"), (Marsh, "He said he'd tell us on the pad."));

        IEnumerator ChairsAfter()
        {
            yield return Phone(Bear, (Me, "Saturday. A helicopter. He's burning everything but the book."), (Bear, "Saturday there's weather coming. The big one. I feel it in my knee."), (Me, "Can he fly in it?"), (Bear, "Nobody can fly in it. Nobody can drive in it. Nobody can see in it."), (Me, "Can you ride in it?"), (Bear, "...I was hoping you'd ask me that.")); yield return Hold_(1);
        }

        // ---------- 6. No Engines ----------

        IEnumerator EngineCall()
        {
            yield return Tell(June, "There's a hut at the top of Boreas Pass. They sit up there and listen. Any engine on this side of the valley, he knows in a minute."); yield return Tell(Me, "So we walk."); yield return Tell(June, "It's a two-thousand-foot climb in the snow. We do NOT walk. Say hello to Biscuit.");
        }

        IEnumerator EngineUp()
        {
            var a = Shore(-3556, 8428); yield return SaddleUp(a, 20, "Get on Biscuit", "Boreas Pass Road"); yield return RideTo(new[] { Shore(-3520, 8490), Shore(-3480, 8560), Shore(-3452, 8628), Shore(-3431, 8690), Shore(-3441, 8745) }, "Boreas Pass Road", "Ride up to the pass with June", June, 1, "Quiet now. If she snorts, that's just her opinion.", new[] { "There used to be a train up here. In winter it got stuck for eleven weeks.", "You can see his lights from here. Across the valley. See? All on their own.", "He could've had all this and just LIVED here. That's what I don't get.", "Get off before the corner. They'll be cold and bored. That's the best kind." });
        }

        IEnumerator EngineTake() => TakeIt(Known("Boreas Pass"), "key", "Take the gate key from the lookout", "Boreas Pass", 4, KeyBoard, "Take the key off its hook", "One key, one gate. He labels everything.", true, true, 46, 64);
        GameObject KeyBoard(Vector3 at) { var g = Prop("Key board", at, Yaw(at, MePos)); var t = g.transform; var wood = Shapes.Mat(Shapes.Hex("#6B4A2A"), 0.2f); var brass = Shapes.Mat(Shapes.Hex("#C9A24E"), 0.7f); foreach (float x in new[] { -0.4f, 0.4f }) Shapes.Box(t, new Vector3(x, 0.6f, 0), new Vector3(0.08f, 1.2f, 0.08f), wood, "Post"); Shapes.RoundedBox(t, new Vector3(0, 1.15f, 0.02f), new Vector3(1.0f, 0.5f, 0.05f), wood, "Board", false, 0.02f); for (int i = 0; i < 4; i++) { Shapes.Cylinder(t, new Vector3(-0.33f + i * 0.22f, 1.26f, 0.06f), new Vector3(0.05f, 0.01f, 0.05f), brass, "Ring").transform.localRotation = Quaternion.Euler(90, 0, 0); Shapes.Box(t, new Vector3(-0.33f + i * 0.22f, 1.14f, 0.06f), new Vector3(0.02f, 0.18f, 0.015f), brass, "Key"); } return g; }

        IEnumerator EngineDown()
        {
            yield return Phone(June, (June, "Did you get it?"), (Me, "It says GATE on it. In gold."), (June, "Course it does."), (June, Picked("crown") || Picked("hale no") ? "Can I ask you something? When you've got his gate, and his key. What are you going to write on it?" : "I'm going to miss this, you know. Not the cold. I'm not going to miss the cold.")); Pick_("gate key"); yield return Hold_(0.6f);
        }

        // ---------- 7. Last Crew, Last Plan ----------

        IEnumerator PlanCall_()
        {
            yield return Tell(Bear, "Did you invite people?"); yield return Tell(Me, "No."); yield return Tell(Bear, "There's a woman under a car. There's a man in a wetsuit. There's somebody's grandmother flying in circles. They all said your name.");
        }

        /// Whoever is still with you, after everything.
        List<Who> Came()
        {
            var l = new List<Who> { Bear, June }; if (!Picked("kai war") && !Picked("kai gone")) l.Add(Kai); if (!Picked("josie hale")) l.Add(Josie); if (Picked("roxy crew") || Picked("roxy name")) l.Add(Roxy); if (Picked("theo ours")) l.Add(Vance); if (Picked("lyle ours")) l.Add(Lyle); if (Picked("tully hat") || Picked("tully paid")) l.Add(Tully); return l;
        }

        IEnumerator CrewCome()
        {
            var l = Came(); Who with(int i) => i < l.Count ? l[i] : null; var near = new List<Who>(); for (int i = 1; i < 5; i++) if (with(i) != null) near.Add(l[i]);
            yield return Visit(Bear, Known("The Old Barn"), "busts-in-silhouette", "Go and see who's in the barn", "The Old Barn", near.ToArray()); yield return Tell(Bear, "They won't leave. I made soup. They ate the soup.", On(Bear));
            foreach (var w in near)
            {
                if (w == Kai) yield return Say((Kai, "I've never seen snow. It's just... beach that hates you.")); else if (w == Josie) yield return Say((Josie, "Your snowmobile was running on two cylinders. TWO. Who does that? It's got both now. It's got opinions."));
                else if (w == Roxy) yield return Say((Roxy, "I've driven off a tower for you. What's a mountain?")); else if (w == Vance) yield return Say((Vance, "I hacked his heating. He thinks it's the wind. It's been sixty-one degrees in there since Tuesday. I'm a monster."));
                else if (w == Lyle) yield return Say((Lyle, "I'm here as a financial adviser. My advice is please don't.")); else if (w == Tully) yield return Say((Tully, "They said there'd be soup.")); else if (w == June) yield return Say((June, "Daddy sent his rifle. And a pie. He says the pie's for after."));
            }
            yield return Say((Me, "I didn't ask any of you to come."), (June, "That's sort of the point, honey."), (Bear, near.Count > 3 ? "He's got thirty men who were paid to stay. You've got a barn full who came for nothing." : "It's not a big crew. But I counted, and none of them were paid.")); CloseScene();
        }

        IEnumerator CrewPlan()
        {
            yield return Phone(Dot, (Dot, "Now you listen, because I'm nearly out of gas. The gate, the yard, the house. Three ways to do a gate."), (Me, "Go on.")); yield return Hold_(0.4f); OpenScene(); EyeFrom(Known("The Old Barn") + new Vector3(16, 7, -18), Known("The Old Barn") + Vector3.up * 3, 46, new Vector3(-0.3f, 0, 0.2f));
            yield return Choose("The last plan", "The road goes first. Then the storm comes in. Then the gate.", ("Straight in", "crossed-swords", "Everybody, all at once, and let him hear it"), ("Without a sound", "eyes", "In with the snow. They'll never know what the wind was"), ("Turn them round", "speech-balloon", "Tell his men about the six seats"));
            string[] all = { "end loud", "end quiet", "end clever" }; Pick_(all[chose], all); CloseScene(); yield return Phone(Dot, (Dot, chose == 0 ? "Ha! Well, I've got a flare gun and no better use for it." : chose == 1 ? "Quiet as snow. I'll keep my engine off. ...I'm kidding, hon, I'm FLYING." : "Thirty men, six chairs. My mother ran a dance hall on that idea."));
        }

        IEnumerator CrewHold() => HoldOut(Bear, Known("The Old Barn"), "They've found the barn. Stay with Bear", "The Old Barn", 3, 4, "Off my grandfather's LAND!");

        // ---------- 8. The Mountain Moves ----------

        IEnumerator MoveCall()
        {
            yield return Tell(Bear, "I'm going to tell you what I tell the new ones."); yield return Tell(Me, "Go on."); yield return Tell(Bear, "You put the thing where I say. You walk away. You do not look at it. Then you go downhill, and you don't stop for your hat.");
        }

        IEnumerator MoveUp()
        {
            yield return SledUp(LiftFoot, 270, "Get on the snowmobile", "Peak 9"); yield return SledTo(new[] { Shore(-3842, 7696), SkiLane(3, 7664), SkiLane(3, 7540), SkiLane(3, 7400), SkiLane(3, 7270) }, "Above the road", "Up to the slope with Bear", Bear, "Stay in my track. The rest of it's thinking about falling.", new[] { "Thirty-one years, I've asked this slope to stay put. Every morning. Out loud.", "His road's down there. That line. One good push.", "Slow now. Don't cough." });
        }

        IEnumerator MovePlant()
        {
            var at = new[] { Shore(-3961, 7238), Shore(-3947, 7234), Shore(-3933, 7238) }; Goal("bomb", "Set Bear's charges", at[0], "Above the road"); MarkNear(at[0], 12); int set = 0;
            foreach (var p in at)
            {
                var spot = Spot(p, 0.6f); var flag = Prop("Charge", spot + Toward(spot) * -0.9f, Yaw(spot, MePos)); { var t = flag.transform; Shapes.Cylinder(t, new Vector3(0, 0.8f, 0), new Vector3(0.05f, 0.8f, 0.05f), Shapes.Mat(Shapes.Hex("#E07B2A"), 0.3f), "Wand"); Shapes.Box(t, new Vector3(0.22f, 1.45f, 0), new Vector3(0.42f, 0.26f, 0.02f), Shapes.Glow(Shapes.Hex("#FF8A3C")), "Flag"); }
                bool done = false; Goal("bomb", "Set Bear's charges.  " + set + " of 3", spot, "The orange flag"); StoryReachable(flag, "charge", "The orange flag", spot, Yaw(spot, flag.transform.position)).Add(new Act { Name = "Set the charge", Minutes = 1, Anim = "pickup", Loop = false, OnDone = l => done = true }); pilot = Pilot.Use; pilotUse = "charge"; while (!done) yield return null;
                set++; Sfx("ui_confirmation_002", 0.6f); var stick = Prop("Sticks", spot + Toward(spot) * -0.5f, 0); for (int i = 0; i < 3; i++) Shapes.Cylinder(stick.transform, new Vector3(i * 0.09f - 0.09f, 0.16f, 0), new Vector3(0.08f, 0.16f, 0.08f), Shapes.Mat(Shapes.Hex("#B3202A"), 0.4f), "Stick"); Shapes.Box(stick.transform, new Vector3(0, 0.36f, 0), new Vector3(0.06f, 0.05f, 0.05f), Shapes.Glow(Shapes.Hex("#FF3B30")), "Light"); Drop(flag); storyThings.Remove(flag);
            }
            pilot = Pilot.None; StoryLine(Bear, "That's three. Now walk back to your sled like a normal person."); yield return Hold_(2);
        }

        IEnumerator MoveRun()
        {
            yield return SledUp(SkiLane(3, 7270), 0, "Get on, and get ready", "Above the road"); Goal("bomb", "Wait for it"); for (int n = 3; n > 0; n--) { Hud.Say(n.ToString(), Hud.Gold, 0.9f); for (float t = 0; t < 1; t += Time.deltaTime) { if (OnHorse) MyCar.Stop(); yield return null; } } ambience?.Thunder(0); Sfx("bang_flash", 0.9f); Buzz();
            yield return Slide(new[] { SkiLane(3, 7380), SkiLane(3, 7500), SkiLane(3, 7620), Shore(-3946, 7694), Shore(-3842, 7698), LiftFoot }, "The bottom", "DOWNHILL");
        }

        IEnumerator MoveAfter()
        {
            yield return Visit(Bear, LiftFoot, "snow-capped-mountain", "Find Bear", "Peak 9"); yield return Say((Bear, "Sorry about that. I said sorry to the slope as well."), (Me, "Is the road gone?"), (Bear, "What road?"), (Bear, "He's up there with whoever he's got, and what's in his kitchen. And tomorrow the weather comes. You know what they called that shelf, before he bought it?"), (Me, "What?"), (Bear, "High Lonesome. He thought it was a compliment.")); CloseScene();
        }

        // ---------- 9. Whiteout ----------

        IEnumerator StormCall()
        {
            yield return Tell(Bear, "Hold your hand out. Can you see it?"); yield return Tell(Me, "No."); yield return Tell(Bear, "Neither can they.");
        }

        IEnumerator StormUp()
        {
            Storm(1); yield return SledUp(LiftFoot, 270, "Get on the snowmobile", "Peak 9"); yield return SledTo(LodgeTrail, "High Lonesome", "Up through the storm to Crane's gate", Bear, "Stay on my light! If you lose my light, go UP!", new[] { "Trees on the left! Trees on the right too!", "I can hear them! They can't tell where we are any more than we can!", "Halfway! I think! It's steep, so probably!", "There! That glow! That's his gate!" }, Picked("end quiet") ? 2 : 4);
        }

        IEnumerator StormGate()
        {
            Storm(0.92f); var gate = Shore(-4072, 7094);
            if (Picked("end quiet")) yield return TakeIt(Shore(-4080, 7074), "high-voltage", "Cut the lodge's lights", "High Lonesome", 5, FuseCase, "Pull the main switch", "Now nobody can see anything.", true, true, 0, 66);
            else if (Picked("end clever"))
            {
                yield return Visit(Dutch, gate, "speech-balloon", "Talk to the man on the gate", "High Lonesome"); yield return Say((Dutch, "Who's that? Stand still! I can't... is that YOU?"), (Me, "Six seats, Dutch."), (Dutch, "What?"), (Me, "On the helicopter. How many of you are up here?"), (Dutch, "...Marsh said that was..."), (Me, "Did Crane tell you which six?"), (Dutch, "My cousins are in that yard. BOYS! Boys, put your coats on!")); CloseScene(); var a = On(Dutch); if (a != null) storyWalk.Add(Stroll(a, Spot(a.transform.position + new Vector3(26, 0, 14), 0.5f), 2.8f)); yield return Hold_(1.5f);
            }
            else yield return ClearOut(gate, "Take the gate. Let him hear it", "High Lonesome", 5, 3, "Crane's man", 68, null);
        }
        GameObject FuseCase(Vector3 at) { var g = Prop("Main switch", at, Yaw(at, MePos)); var t = g.transform; var steel = Shapes.Mat(Shapes.Hex("#5B646B"), 0.5f); Shapes.RoundedBox(t, new Vector3(0, 0.85f, 0), new Vector3(0.8f, 1.7f, 0.36f), steel, "Cabinet", false, 0.03f); Shapes.Box(t, new Vector3(0, 1.2f, 0.19f), new Vector3(0.5f, 0.5f, 0.02f), Shapes.Mat(Shapes.Hex("#E3B32E"), 0.3f), "Plate"); Shapes.Box(t, new Vector3(0, 1.25f, 0.24f), new Vector3(0.08f, 0.3f, 0.08f), Shapes.Mat(Shapes.Hex("#B3202A"), 0.5f), "Lever"); return g; }

        IEnumerator StormYard()
        {
            Storm(0.85f); yield return ClearOut(Shore(-4062, 7078), Picked("end clever") ? "The ones who stayed. Clear the yard" : "Clear the yard", "High Lonesome", Picked("end clever") ? 3 : Picked("end quiet") ? 4 : 6, Picked("end clever") ? 2 : 4, "Crane's man", 72, null); StoryLine(Bear, "Yard's yours! We'll hold the gate. The rest of it's between you and him."); yield return Hold_(3);
        }

        // ---------- 10. High Lonesome ----------

        IEnumerator LoneCall()
        {
            yield return Tell(Crane, "I can see your friends from the window. They're making a snowman. In my yard. In a blizzard."); yield return Tell(Me, "It's over, Silas."); yield return Tell(Crane, "Oh, very nearly. Come in and get warm. Wipe your boots.");
        }

        /// However you left the mountain, you go back up it the same way.
        IEnumerator LoneBack()
        {
            if (FarFrom(Lodge) < 170) { MarkHere(); yield break; } Storm(0.7f); yield return SledUp(LiftFoot, 270, "Get on the snowmobile", "Peak 9"); yield return SledTo(LodgeTrail, "High Lonesome", "Back up to the lodge");
        }

        /// In through the front door, just by walking up to it.
        IEnumerator IntoLodge()
        {
            var door = Shore(-4072, 7060.6f); skyFoot = Spot(Shore(-4072, 7062.4f), 0.5f, false); Goal("door", "Go in through the front door", skyFoot, "High Lonesome"); goalAt = skyFoot; pilot = Pilot.None; OnlySky("lodge"); bool near = false;
            while (true) { near = !InCar && FarFrom(door) < 3.2f; if (skyRoom.Unfinished) { var clock = System.Diagnostics.Stopwatch.StartNew(); do skyRoom.BuildSome(); while (skyRoom.Unfinished && clock.Elapsed.TotalMilliseconds < (near ? 30 : 3)); } if (near && !skyRoom.Unfinished && !Hud.Busy) break; yield return null; } skyRoom.Exit.Acts.Clear(); skyRoom.LodgeMap.Acts.Clear(); ClearWaypoint(false, true); StepOver(skyRoom, 1.4f, 2.2f, 90); gunOut = false; yield return null;
        }

        IEnumerator LoneHall()
        {
            Storm(0.7f); yield return IntoLodge(); var w = skyRoom; bool took = false, out_ = false; w.Exit.Add(new Act { Name = "Back out into the snow", Door = true, Minutes = 0, Blocked = s => !took ? "Not yet" : null, OnDone = l => out_ = true });
            w.LodgeMap.Add(new Act { Name = "Take the book off the map", Minutes = 2, Anim = "pickup", Loop = false, Line = "Handwritten. All of it.", Blocked = s => took ? "You have it" : StoryLoud ? "Not while they're shooting" : null, OnDone = l => took = true });
            (float x, float z)[] posts = { (10, 14), (14, 4.6f), (25, 14.6f), (30, 9), (22, 18), (8, 20) }; int[] guns = { 5, 6, 5, 4, 6, 5 }; int n = Picked("end clever") ? 4 : 6; for (int i = 0; i < n; i++) Upstairs(w.P0(posts[i].x, 0, posts[i].z), guns[i], false, null, "Crane's last man");
            Goal("crossed-swords", "The ones who are still being paid. Clear the hall"); pilot = Pilot.Fight; pilotSpot = w.P0(6, 0, 4); int wave = 0; while (BadLeft > 0 || wave == 0) { if (!SkyFight) { StoryFail("You left without finishing it"); yield return null; } if (wave == 0 && BadLeft < 2) { wave = 1; Hud.Say("On the stairs!", Hud.Coral, 2); for (int i = 0; i < 3; i++) Upstairs(w.P0(31.5f - i * 1.4f, 0, 19.5f), i == 0 ? 4 : 6, false, null, "Crane's last man"); } yield return null; }
            Goal("world-map", "Look at his map"); pilot = Pilot.Room; pilotSpot = w.LodgeMap.Stand; pilotUse = "map"; while (!took) { if (!SkyFight) { StoryFail("You left without the book"); yield return null; } yield return null; } Sfx("lock_open", 0.5f);
            yield return Phone(Crane, (Me, "You're not here."), (Crane, "I'm outside, by the fire. The one place in the house I ever liked was the yard. You found the book?"), (Me, "It starts with a name I don't know."), (Crane, "That's mine. The first one. Before I bought this one. Come outside.")); Goal("running-shoe", "Go outside. He's by the fire"); pilot = Pilot.Room; pilotSpot = w.Exit.Stand; pilotUse = "down"; while (!out_) { if (!SkyFight) break; yield return null; } pilot = Pilot.None; Pick_("his book"); LeaveSky(); yield return Hold_(1);
        }

        IEnumerator LoneCrane()
        {
            Storm(0.45f); yield return Hold_(0.5f); yield return FistFight(Crane, Shore(-4061, 7075.4f), "Crane is by the fire", "High Lonesome", Picked("dray spared") ? "I haven't hit anybody myself in thirty years. I had Dray for that. Hold my glasses. ...No. I suppose not." : "I haven't hit anybody myself in thirty years. I had people for that. Look what became of them. Hold my glasses. ...No. I suppose not.", 165, 0.72f);
        }

        IEnumerator LoneChoice()
        {
            Storm(0.15f); yield return Visit(Crane, Shore(-4061, 7075.4f), "crown", "Finish it", "High Lonesome"); yield return Say((Crane, "Ow. That was... Do you know, that was rather good."), (Me, "Why me, Silas?"), (Crane, "Because you were happy. Lawn, dog, little shop. You had the money and you were still HAPPY. I had to know how it was done."), (Me, "And?"), (Crane, "I took your name, your friends, your house, your street. You went and made more. I still don't know how it's done."), (Crane, "The storm's breaking. Your detective's at the bottom of the hill. There's a helicopter under that tarpaulin. And you've got my book. So. What did all this buy you?"));
            yield return Choose("How it ends", "The snow has nearly stopped. Everybody's waiting to hear.", ("Go legit", "balance-scale", "Give Hale the book and stand up in court. Walk out clean"), ("Rule everything", "crown", "Keep the book. Take his chair. All of it's yours"), ("Vanish to Italy", "airplane-departure", "Leave it all in the snow. Dot's got the engine running"), ("Take the blame", "handshake", "Hold your hands out. It stops with you"));
            End_(chose); string line = chose == 0 ? "A witness. Good God. They'll make you wear a tie." : chose == 1 ? "There it is. Sit in the chair by the fire. It's very comfortable. You'll never get out of it." : chose == 2 ? "Just... go? You can do that? I never once thought you could just GO." : "For them? You'd do that for THEM? ...Oh. Oh, I see. That's how it's done."; yield return Tell(Crane, line, On(Crane)); CloseScene(); yield return Hold_(1.5f);
        }

        static readonly string[] Endings = { "end legit", "end rule", "end italy", "end caught" };
        /// Your ending. Play the last talk again and you can pick another.
        void End_(int n) { foreach (var e in Endings) Tale.picks.Remove(e); Tale.picks.Add(Endings[n]); }
        int Finale => Mathf.Max(0, Array.FindIndex(Endings, Picked));

        // ---------- 11. Untouchable ----------

        IEnumerator LastCall()
        {
            yield return Tell(Bear, "You can see all the way to Kansas."); yield return Tell(Me, "How is everybody?"); yield return Tell(Bear, Finale == 0 ? "Cold. Hale's got a car running. She says bring the book." : Finale == 1 ? "They want to know what they call you now." : Finale == 2 ? "Dot's on the highway with the props turning. June won't stop hugging people." : "Quiet. Hale told them. June's not speaking to her. Come down."); yield return Tell(Me, "I'm coming down.");
        }

        IEnumerator LastDown()
        {
            if (FarFrom(LiftFoot) < 150 || FarFrom(Lodge) > 420) { MarkHere(); yield break; } yield return SledUp(Shore(-4071, 7100), 0, "One more ride", "High Lonesome"); yield return SledTo(LodgeDown, "Peak 9", "Down the mountain", Bear, "No hurry this time.", new[] { "First clear morning in a week. Look at that.", "I'm keeping the gate, by the way. I'm going to make a table.", "Thirty-one years. I never saw anybody ride DOWN from there smiling." });
        }

        IEnumerator LastRoad()
        {
            var base_ = Known("Peak 9"); int e = Finale;
            if (e == 0) yield return Getaway(Hale, base_, Known("Routt County Courthouse"), "the courthouse", 5, "Get Hale and the book over the pass", "Every man he still owns wants what's on your lap. Over the pass. GO!", new[] { "Page one! He wrote down PAGE ONE! Who writes it DOWN?", "You know you'll have to say it all out loud. Your own part too.", "Marrow's opening the court herself. She's brought sandwiches.", "I was wrong about you. Twice a week, for a year. I'd like that struck from the record." });
            else if (e == 1) yield return ClearOut(Known("Blue River Plaza"), "Marsh's people think the chair's empty. Show them", "Blue River Plaza", 7, 4, "Marsh's man", 74);
            else if (e == 2) yield return Getaway(June, base_, Shore(LincolnRun, 6640), "the highway", 5, "Get to Dot's plane, over the pass", "Dot says ten minutes! She said that ten minutes ago!", new[] { "Italy. You don't even speak Italian.", "Nobody'll know your name. Isn't that sad? Is that sad?", "I packed you a sandwich. I packed you FOUR sandwiches.", "There she is! There's the plane! Oh, I hate this. Drive slower. No, don't." });
            else yield return Getaway(June, base_, Known("Routt County Courthouse"), "the courthouse", 0, "Drive yourself in", "You don't have to do this. I'm just saying it once. ...You don't have to do this.", new[] { "What did you tell Hale?", "All of it? Everybody's part? You said it was YOU?", "Daddy says there's a horse here when you get back. He said it to the wall, but he said it.", "You could go slower. Nobody'd mind." });
        }
        const float LincolnRun = West.LincolnX + 9.5f;

        IEnumerator LastMeet()
        {
            int e = Finale; if (e == 0 || e == 3)
            {
                yield return Visit(Hale, Known("Routt County Courthouse"), e == 0 ? "balance-scale" : "handshake", e == 0 ? "Take the book up the steps" : "Give yourself up", "Routt County Courthouse", June);
                if (e == 0) yield return Say((Hale, "That's it. That's nine years, that is. It's so small."), (Me, "What happens now?"), (Hale, "You talk for eleven days. Then he goes away for good, and you go home. With what's yours. The honest half's yours. I counted. It's more than half."), (Me, "And the other half?"), (Hale, "I'm retired. I didn't see it."), (June, "Was that a JOKE? Did she just make a JOKE?"));
                else yield return Say((Hale, "Kai Nakoa. Josie Bell. A Miss Calloway. You're telling me none of them were there."), (Me, "It was me. All of it. I'm very hard-working."), (June, "That's a LIE, that is a LIE, tell her..."), (Hale, "I know it is. I've got a photograph of you on a horse, Miss Calloway."), (Hale, "Turn round. Hands. ...I'll do them loose."));
            }
            else if (e == 1)
            {
                yield return Visit(Marsh, Known("Blue River Plaza"), "crown", "Have a word with Marsh", "Blue River Plaza"); yield return Say((Marsh, "I should say at once that I admire you enormously."), (Me, "Sell the helicopter."), (Marsh, "Sold."), (Me, "The people in that book. Send every one of them their page."), (Marsh, "Their... But then you'd have nothing on them."), (Me, "That's right."), (Marsh, "Then why would they do what you say?"), (Me, "Because I'll ask."), (Marsh, "...That's the most frightening thing anybody's ever said to me.")); CloseScene(); yield return Phone(June, (June, "They're all looking at me like I know what to call you."), (Me, "What do you want to call me?"), (June, "Careful. I'm going to call you careful. Somebody should."));
            }
            else
            {
                yield return Visit(Dot, Shore(LincolnRun, 6640), "airplane-departure", "Say goodbye", "US 40", June); yield return Say((Dot, "Rome in the morning, hon. I know a man with a field. I know a man with a field everywhere."), (Me, "Look after them, June."), (June, "I'm not crying. It's twelve below. It's just water coming out."), (June, "What do I tell them?"), (Me, "Tell them I got away with it."), (Dot, "Nobody gets away with it. Some folks just get away.")); 
            }
            CloseScene(); yield return Hold_(1);
        }

        /// What became of everybody, and the last word.
        IEnumerator LastWord()
        {
            int e = Finale; westLook = High(-4072, 208, 7050); while (InFight || Hud.Busy) yield return null; OpenScene(); Sfx("jingle_skill", 0.6f); EyeFrom(High(-3560, 120, 8010), High(-4072, 190, 7070), 40, new Vector3(-1.1f, 0.35f, -0.2f));
            yield return Page(Crane, e == 1 ? "He asked if he could keep the snowmobile. You let him." : e == 2 ? "They found him by the fire, asking a policeman how to be happy." : "Eleven counts, one page each. He corrected the spelling.");
            yield return Page(Hale, e == 0 ? "Retired. Fishes badly. Sends you the clippings." : e == 1 ? "Still has a room. It has one name on the wall. She waters the plant." : e == 2 ? "Got a postcard from Rome with nothing written on it. Framed it." : "Read his book for eleven days, then drove to the jail herself to let you out.");
            if (!Picked("kai war")) yield return Page(Kai, Picked("kai gone") ? "Came back for his board. Stayed for dinner." : "Teaches snowboarding now. Calls it frozen surfing. Everybody lets him.");
            yield return Page(Josie, Picked("josie hale") ? "Out in the spring. There was a car waiting. It needed work, so she smiled." : "Rebuilt Bear's snowmobile. It does a hundred and ten. He has asked her to stop.");
            if (Picked("roxy crew") || Picked("roxy name")) yield return Page(Roxy, "Drove off a real cliff in a real movie. One take."); if (Picked("theo ours")) yield return Page(Vance, "Turned the lodge's heating back on. Felt it was the decent thing.");
            yield return Page(Dot, "Still says she's retiring. Still can't find her glasses. Still flying."); yield return Page(June, Picked("deeds kept") ? "Asked you for the box of deeds. You'd already mailed it." : "Runs the Lazy T. Boone works for HER now."); yield return Page(Bear, "Took the gate off its hinges. It's a very good table.");
            yield return Page(Me, e == 0 ? "Every door with your name on it, and nothing behind any of them you'd have to hide." : e == 1 ? "Four cities, two mountains, one chair by a fire. You never sit in it." : e == 2 ? "Three weeks in Rome. Nobody looked at you twice. Then Mochi looked at the door, and you knew." : "Eleven days. The bed was hard, the soup was good, and everybody came on Sunday."); CloseScene();
            Pick_("act six"); yield return ActEnd("UNTOUCHABLE", (e == 0 ? "You went legit" : e == 1 ? "You rule everything" : e == 2 ? "You vanished. For a while" : "You took the blame") + "   ·   The world is still yours", High(-4072, 236, 7170), High(-4072, 208, 7050));
        }

        /// One face, one line, over the mountains.
        IEnumerator Page(Who w, string line)
        {
            var card = Hud.Card("Page", scene_, new Color(0.05f, 0.07f, 0.11f, 0.82f)); var r = card.rectTransform; Ui.Place(r, Center, Center, new Vector2(0, 40), new Vector2(980, 210)); var dot = Ui.Panel("Face", card.transform, Color.white, true); dot.raycastTarget = false; Ui.Place(dot.rectTransform, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(106, 0), new Vector2(150, 150)); Face(dot, w, 150);
            Words(card.transform, w == me_ ? Save.name : w.Name, 206, 40, 740, 52, 38, w == me_ ? Hud.Mint : Hud.Gold); var t = Words(card.transform, line, 206, 96, 740, 90, 27, Color.white); t.horizontalOverflow = HorizontalWrapMode.Wrap; foreach (var g in card.GetComponentsInChildren<UnityEngine.UI.Graphic>()) g.raycastTarget = false;
            var fade = card.gameObject.AddComponent<CanvasGroup>(); skip = false; float stay = LineTime(line) + 0.9f; for (float s = 0; s < stay && !skip; s += Time.deltaTime) { fade.alpha = Mathf.Clamp01(Mathf.Min(s / 0.4f, (stay - s) / 0.4f)); yield return null; } skip = false; Destroy(card.gameObject); yield return Hold_(0.15f);
        }
    }
}
