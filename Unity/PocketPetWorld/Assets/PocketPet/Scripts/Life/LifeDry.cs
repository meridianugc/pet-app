using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Act 4, "Dry Lake", in the high desert: Crane's money leaves on a plane nobody will admit to. A test pilot who was told she
    /// never flew it, a hangar that isn't on the drawings, the friend who's been talking, and one way out: straight up.
    public partial class Life
    {
        static readonly Who
            Dot = new Who { Id = "dot", Name = "Dot Pruitt", Model = "OldClassy_Female", Skin = 1, Hair = 5, Top = 4, Bottom = 1, Color = "#C98A3A", Voice = 2, Pitch = 0.88f, Rate = 0.93f },
            Voss = new Who { Id = "voss", Name = "Colonel Voss", Model = "Suit_Male", Skin = 0, Hair = 1, Top = 2, Bottom = 1, Color = "#4E5B52", Voice = 4, Pitch = 0.86f, Rate = 0.92f },
            Tully = new Who { Id = "tully", Name = "Tully", Model = "Casual3_Male", Skin = 2, Hair = 1, Top = 3, Bottom = 1, Color = "#7C6A48", Voice = 1, Pitch = 1.02f, Rate = 1.02f };

        static Vector3 Lake => Known("Dry Lake Speedway");

        Mission[] DryMissions() => new[]
        {
            new Mission { Name = "Nothing Out Here", Art = "desert", Par = 540, MedalArt = "eyes", Medal = "Never noticed", From = Hale, Call = NothingCall, Parts = new Func<IEnumerator>[] { NothingMeet, NothingHear, NothingAfter }, At = () => Known("Joshua Tree Inn"),
                Text = "Hale. There's a retired test pilot at the Joshua Tree Inn who keeps reporting a plane. Nobody writes it down." },
            new Mission { Name = "The Friday Truck", Art = "motorway", Par = 540, MedalArt = "running-shoe", Medal = "Not a shot fired", From = Dot, Call = TruckCall, Parts = new Func<IEnumerator>[] { TruckChase, TruckPapers, TruckAfter }, At = () => Known("Palmdale"),
                Text = "A plane that isn't there still drinks fuel. The truck comes through Palmdale at two. Bring something fast." },
            new Mission { Name = "Boneyard", Art = "airplane", Par = 960, MedalArt = "shield", Medal = "Dot unhurt", From = Dot, Call = BoneCall, Parts = new Func<IEnumerator>[] { BoneThree, BoneHold, BoneAfter }, At = () => Known("Plane Graveyard"),
                Text = "I need three things off three dead airplanes. Bring a wrench. Bring the other thing, too." },
            new Mission { Name = "Site Ten", Art = "locked", Par = 900, MedalArt = "eyes", Medal = "In and out", From = Dot, Call = TenCall, Parts = new Func<IEnumerator>[] { TenDoor, TenInside, TenAfter }, At = () => Known("Blackbird Airpark"),
                Text = "There's a steam tunnel under the airpark. It comes up somewhere that doesn't exist. Wear soft shoes." },
            new Mission { Name = "Who Talks", Art = "busts-in-silhouette", Par = 600, MedalArt = "eyes", Medal = "Never noticed", From = Hale, Call = TalksCall, Parts = new Func<IEnumerator>[] { TalksTail, TalksHear, TalksFace }, At = () => Known("Palmdale"),
                Text = "I looked up the number in that pay book. You're not going to like it. Call me before you do anything." },
            new Mission { Name = "No Such Plane", Art = "airplane", Par = 840, MedalArt = "airplane", Medal = "Smooth landing", From = Dot, Call = PlaneCall, Parts = new Func<IEnumerator>[] { PlaneIn, PlaneOut, PlaneAfter }, At = () => Known("Blackbird Airpark"),
                Text = "They're moving her tonight. His whole bank is in her belly. I'm too old to fly her. You're not." },
            new Mission { Name = "Dry Lake", Art = "desert", Par = 960, MedalArt = "shield", Medal = "Dot unhurt", From = Dot, Call = LakeCall, Parts = new Func<IEnumerator>[] { LakeHold, LakeChase, LakeCrane, LakeEnd }, At = () => Lake,
                Text = "Dust on the lake road. Six cars, maybe seven. I'm sitting under your airplane with a shotgun. Hurry up." },
        };

        // ---------- 1. Nothing Out Here ----------

        IEnumerator NothingCall()
        {
            yield return Tell(Hale, "Forty-one reports in two years. Same woman, same plane, every Friday, eight minutes after midnight."); yield return Tell(Me, "What do your people say?"); yield return Tell(Hale, "They say she's old. I had a look at her file. Most of it's black ink. Go and be polite.");
        }

        IEnumerator NothingMeet()
        {
            yield return Visit(Dot, Known("Joshua Tree Inn"), "airplane", "Find Dot Pruitt at the Joshua Tree Inn", "Joshua Tree Inn");
            yield return Say((Dot, "If you're here about the ghosts, that's room six. If you're here about the plane, sit down."), (Me, "I'm here about the plane."), (Dot, "Then you're the first. Black. No lights, no number, and she makes no more noise than a cat on a rug."), (Dot, "I ought to know. I flew her sister, thirty years ago. They gave me a medal, and then they came round and took it back."), (Me, "It's carrying a man's money."), (Dot, "I don't care if it's carrying the Pope. I want one person to look up and say, Dot, you were right."));
            yield return Choose("Dot Pruitt", "She slides a cup of terrible coffee at you.", ("You were right", "handshake", "Say it now. You mean it"), ("Prove it to me", "eyes", "Show me on Friday"), ("Fly it for me", "airplane", "She's got the hands. You've got the reason"));
            if (chose == 0) { Pick_("dot right", "dot prove", "dot fly"); yield return Tell(Dot, "Well. Now I've got something in my eye. It's the desert.", On(Dot)); } else if (chose == 1) { Pick_("dot prove", "dot right", "dot fly"); yield return Tell(Dot, "Oh, I like you. You'll be trouble.", On(Dot)); } else { Pick_("dot fly", "dot right", "dot prove"); yield return Tell(Dot, "With these eyes? Honey, I can't find my glasses, and I'm wearing them.", On(Dot)); }
            CloseScene(); Hud.Say("Dot Pruitt is on your crew", Hud.Mint, 3.5f); Sfx("jingle_skill", 0.7f); yield return Hold_(2);
        }

        IEnumerator NothingHear() => Overhear(Known("Blackbird Airpark"), "the men from the plant", "Blackbird Airpark", true, (Tully, "I just put fuel in things, sir. I don't ask what things."), (Voss, "Good. Friday's the last ordinary run. After that she leaves for good, with everything aboard."), (Tully, "Where's she going?"), (Voss, "What did you just tell me about asking?"), (Tully, "Right. The truck will be through Palmdale at two, same as always."), (Voss, "And tell your men that if anybody mentions Site Ten again, there is no Site Ten."), (Tully, "There's a sign on it, sir."));

        IEnumerator NothingAfter()
        {
            Goal("desert", "Nothing out here"); yield return Hold_(1.4f); while (InFight || Hud.Busy) yield return null;
            yield return Phone(Dot, (Dot, "Well? What did they say?"), (Me, "There's no Site Ten."), (Dot, "Ha! That's just what they told ME. Come by when you've found out what she drinks."));
        }

        // ---------- 2. The Friday Truck ----------

        IEnumerator TruckCall()
        {
            yield return Tell(Dot, "She burns a fuel you can't buy. It smells like cough medicine. It comes on a truck, and the truck comes with papers."); yield return Tell(Me, "And the papers say where it goes."); yield return Tell(Dot, "Papers always say. That's the only reason anybody ever gets caught.");
        }

        IEnumerator TruckChase() => ChaseCar("the fuel truck", "bl-hauler", "#E9E8E4", Known("Palmdale"), "Palmdale", new[] { Known("The BLVD, Lancaster"), Known("Joshua Tree Inn"), Known("Blackbird Airpark"), Known("Palmdale") }, 24, "He's seen you. He's putting his foot down!");

        IEnumerator TruckPapers()
        {
            yield return Visit(Tully, storyCarAt, "open-book", "Talk to the driver", "The fuel truck"); yield return Say((Tully, "Don't light anything! Please don't light anything. That stuff burns if you look at it wrong."), (Me, "The papers."), (Tully, "Take them. Take the hat. I've got two kids and a boat I can't afford."));
            yield return Choose("Tully", "He's holding his hands so high he's on tiptoe.", ("Pay for his trouble", "handshake", "He'll remember you kindly"), ("Tell him to go home", "house", "And stay there Friday"), ("Take the hat", "smiling-face-with-sunglasses", "He did offer"));
            if (chose == 0) { Pick_("tully paid", "tully home", "tully hat"); yield return Tell(Tully, "Nobody's ever robbed me and tipped.", On(Tully)); yield return Tell(Tully, "There's a steam tunnel under the airpark. I never told you that.", On(Tully)); } else if (chose == 1) { Pick_("tully home", "tully paid", "tully hat"); yield return Tell(Tully, "I'm allergic to Fridays. Starting now.", On(Tully)); } else { Pick_("tully hat", "tully paid", "tully home"); yield return Tell(Tully, "It suits you. Oh, that's annoying. It really does.", On(Tully)); }
            CloseScene();
        }

        IEnumerator TruckAfter()
        {
            Goal("open-book", "Eleven thousand pounds of fuel, to nowhere"); yield return Hold_(1.4f); while (InFight || Hud.Busy) yield return null;
            yield return Phone(Dot, (Me, "It says Building Ten, Plant 42. There's a drawing of the tank."), (Dot, "Then it's the same bird, and I know every bolt on her. If I had the right three parts I could tell you what she's hearing before she hears it."), (Me, "Where would you get the parts?"), (Dot, "Where old airplanes go, honey. Same place I'm going. The boneyard."));
        }

        // ---------- 3. Boneyard ----------

        IEnumerator BoneCall()
        {
            yield return Tell(Dot, "A radio, a seat and an altimeter. The radio's so I can listen. The seat's so you can leave. The altimeter's because I just like them."); yield return Tell(Me, "Why do we need a seat?"); yield return Tell(Dot, "Everybody asks that BEFORE they need the seat.");
        }

        IEnumerator BoneThree()
        {
            string[] name = { "The radio", "The seat", "The altimeter" }, art = { "microphone", "airplane", "eyes" }, sub = { "Out of a cargo plane, by the gate", "Out of a fighter, deep in the rows", "Out of an airliner, at the far end" }; var at = new[] { Shore(-5868, 2420), Shore(-5868, 2700), Shore(-5868, 2960) };
            while (Tale.bits != 7)
            {
                var ways = new List<(string, string, string)>(); var which = new List<int>(); for (int i = 0; i < 3; i++) if ((Tale.bits & 1 << i) == 0) { which.Add(i); ways.Add((name[i], art[i], sub[i])); }
                int go = which[0]; if (which.Count > 1) { while (Hud.Busy || InFight) yield return null; yield return Choose("Which plane first?", null, ways.ToArray()); go = which[chose]; }
                yield return TakeIt(at[go], art[go], "Take " + name[go].ToLowerInvariant(), "Plane Graveyard", 2 + go, p => StoryBag(p, go == 0 ? "#4B5B4A" : go == 1 ? "#7A2A20" : "#2B2F36"), "Take " + name[go].ToLowerInvariant(), go == 0 ? "It still hums." : go == 1 ? "Heavier than it looks. There's a rocket in it." : "Forty thousand feet. It's stuck there.", false, true, 0, 58, "Yard guard");
                Tale.bits |= 1 << go; MarkHere(); if (!Shooting) Save.Write(); Goal(art[go], name[go] + ", done"); storyOld.AddRange(storyThings); storyThings.Clear(); yield return Hold_(2);
            }
        }

        IEnumerator BoneHold() => HoldOut(Dot, Known("Plane Graveyard"), "Stay with Dot while she wires it up", "Plane Graveyard", 3, 3, "Hold them off! Red to red, black to... oh, it's ALL red!", "Yard guard");

        IEnumerator BoneAfter()
        {
            yield return Visit(Dot, Known("Plane Graveyard"), "microphone", "Listen to the radio with Dot", "Plane Graveyard"); yield return Say((Dot, "Shh. There. Hear that click? That's her saying hello to the tower. They haven't changed the click in thirty years."), (Voss, "Ten to tower. Payroll goes in the front office tonight, usual hours. Mr. Crane wants the book kept off the computers."), (Dot, "Payroll! For a building that isn't there! Oh, that's the best thing I've ever heard."), (Me, "If there's a book, there are names in it."));
            yield return Tell(Dot, Picked("tully paid") ? "That nice driver of yours was right. There's a steam tunnel under the airpark. I used to smoke in it." : "There's a steam tunnel under the airpark. It goes all the way. I used to smoke in it.", On(Dot)); CloseScene();
        }

        // ---------- 4. Site Ten ----------

        IEnumerator TenCall()
        {
            yield return Tell(Dot, "Night shift's nine people and a dog, and the dog's retired."); yield return Tell(Me, "How do I get to the hatch?"); yield return Tell(Dot, "That's up to you. It's behind the second Blackbird, with a man sitting on it.");
        }

        IEnumerator TenDoor()
        {
            var at = Known("Blackbird Airpark"); pilot = Pilot.None; Goal("locked", "Go to the airpark", at, "Blackbird Airpark"); while (FarFrom(at) > 110) yield return null; MarkNear(at, 70); while (Hud.Busy || InFight) yield return null;
            yield return Choose("The hatch", "Four men, two old spy planes, and a lid in the ground.", ("Go through them", "crossed-swords", "Loud. They'll be waiting below"), ("Lift the key", "eyes", "Quiet. Nobody may see you"), (Picked("tully hat") ? "Wear Tully's hat" : "Deliver the fuel papers", "open-book", "Clever. You work here. You hate it here"));
            if (chose == 0) { Pick_("ten loud", "ten quiet", "ten clever"); yield return ClearOut(at, "Clear the hatch", "Blackbird Airpark", 5, 3, "Plant guard", 68, "bl-suv"); }
            else if (chose == 1) { Pick_("ten quiet", "ten loud", "ten clever"); yield return TakeIt(at, "key", "Take the hatch key", "Blackbird Airpark", 4, StoryCase, "Take the key", "It says SITE 10 on it. Honestly.", true, true, 0, 62, "Plant guard"); }
            else { Pick_("ten clever", "ten loud", "ten quiet"); yield return Overhear(at, "the men at the hatch", "Blackbird Airpark", false, (Voss, "Who's that with the clipboard?"), (Tully, "That's, uh. That's the new me, sir."), (Voss, "Does he know where he's going?"), (Tully, "None of us do, sir. That's the whole job."), (Voss, "Fine. Open it for him.")); }
        }

        /// One of the rooms the story keeps at SkyRoomAt. Only one stands at a time.
        void OnlySky(string id) { if (skyRoom != null && skyRoom.Id != id) { if (ShopIn == skyRoom) LeaveSky(); TakeDown(ref skyRoom); } if (skyRoom == null) skyRoom = Workplace.Build(transform, id, SkyRoomAt, true); }

        /// Down the hatch behind the planes, and up again inside.
        IEnumerator Down()
        {
            var foot = Spot(Known("Blackbird Airpark") + new Vector3(-3, 0, 4), 0.9f, false); skyFoot = foot; var lid = Prop("Hatch", foot + Toward(foot) * -1.4f, Yaw(foot + Toward(foot) * -1.4f, MePos)); { var t = lid.transform; var steel = Shapes.Mat(Shapes.Hex("#6E757A"), 0.55f); var dark = Shapes.Mat(Shapes.Hex("#0E1012"), 0.1f); Shapes.Cylinder(t, new Vector3(0, 0.1f, 0), new Vector3(1.5f, 0.1f, 1.5f), Shapes.Mat(Shapes.Hex("#9A9488"), 0.1f), "Collar"); Shapes.Cylinder(t, new Vector3(0, 0.202f, 0), new Vector3(1.2f, 0.004f, 1.2f), dark, "Shaft"); var lean = Shapes.Cylinder(t, new Vector3(0, 0.75f, -0.72f), new Vector3(1.24f, 0.035f, 1.24f), steel, "Lid"); lean.transform.localRotation = Quaternion.Euler(78, 0, 0); foreach (int e in new[] { -1, 1 }) Shapes.Cylinder(t, new Vector3(e * 0.22f, 0.45f, 0.42f), new Vector3(0.04f, 0.3f, 0.04f), Shapes.Mat(Shapes.Hex("#E3B32E"), 0.4f), "Rail"); }
            bool down = false; Goal("locked", "Down the hatch", foot, "Blackbird Airpark"); StoryReachable(lid, "hatch", "The steam tunnel", foot, Yaw(foot, lid.transform.position)).Add(new Act { Name = "Climb down", Minutes = 2, Anim = "pickup", Loop = false, Blocked = s => InFight ? "Not while they're shooting" : null, OnDone = l => down = true }); pilot = Pilot.Use; pilotUse = "hatch"; OnlySky("siteten");
            while (!down || skyRoom.Unfinished) { if (skyRoom.Unfinished) { var clock = System.Diagnostics.Stopwatch.StartNew(); do skyRoom.BuildSome(); while (skyRoom.Unfinished && clock.Elapsed.TotalMilliseconds < (down ? 30 : 3)); } yield return null; }
            var w = skyRoom; while (Hud.Busy) yield return null; foreach (var t in new[] { w.Exit, w.TenBook, w.TenLadder }) t.Acts.Clear(); StepOver(w, 1.4f, 2.2f, 90); gunOut = false; yield return null;
        }

        void SkyClear() { for (int i = foes.Count - 1; i >= 0; i--) if (foes[i].Story) { Remove(foes[i]); foes.RemoveAt(i); } }

        IEnumerator TenInside()
        {
            bool loud = Picked("ten loud"), clever = Picked("ten clever"); yield return Down(); var w = skyRoom; bool read = false, out_ = false; w.TenBook.gameObject.SetActive(true); var watch = w.P0(21, 0, 12);
            w.Exit.Add(new Act { Name = "Back down the tunnel", Door = true, Minutes = 0, Blocked = s => !read ? "Not without the pay book" : null, OnDone = l => out_ = true }); w.TenBook.Add(new Act { Name = "Read the pay book", Minutes = 2, Anim = "pickup", Loop = false, Line = "Names, amounts, and one phone number I know by heart.", Blocked = s => read ? "You have it" : StoryLoud ? "Not while they're shooting" : null, OnDone = l => read = true });
            (float x, float z)[] posts = { (12, 8), (27, 8.6f), (30, 13), (17, 27), (10, 17), (35.5f, 11.6f) }; int n = loud ? 6 : clever ? 3 : 5; int[] guns = { 5, 6, 5, 4, 6, 5 }; for (int i = 0; i < n; i++) Upstairs(w.P0(posts[i].x, 0, posts[i].z), guns[i], !loud, watch, "Plant guard");
            Goal(loud ? "crossed-swords" : "eyes", loud ? "They heard you. Clear the hangar" : "Get to the office in the far corner. They haven't seen you"); bool told = loud; pilot = loud ? Pilot.Fight : Pilot.Room; pilotSpot = w.TenBook.Stand; pilotUse = "book";
            while (!read) { if (!SkyFight) { StoryFail("You left without it"); yield return null; } if (!told && StoryLoud) { told = true; Tale.style = false; Goal("crossed-swords", "They know. Clear the hangar"); } if (told && !StoryLoud) { told = false; Goal("open-book", "Read the pay book in the office"); pilot = Pilot.Room; pilotUse = "book"; } yield return null; }
            w.TenBook.gameObject.SetActive(false); Sfx("lock_open", 0.6f); yield return Phone(Dot, (Dot, "I can hear you breathing. What's in there?"), (Me, "Her. She's right here, Dot. She's beautiful."), (Dot, "...Thirty years. Is there still a dent, left side, under the glass? That was me."), (Me, "It's still there. And there's a book. Somebody close to me is in it."), (Dot, "Then come home, honey. That kind of thing you read outdoors."));
            Hud.Say("The lights. Somebody's awake!", Hud.Coral, 2.2f); Sfx("ui_confirmation_002", 0.6f); for (int i = 0; i < (loud ? 4 : 2); i++) Upstairs(w.P0(8 + i * 2.4f, 0, 4 + i % 2 * 3), i % 2 == 0 ? 6 : 4, false, watch, "Plant guard"); Goal("running-shoe", "Back to the tunnel"); pilot = Pilot.Room; pilotSpot = w.Exit.Stand; pilotUse = "down"; while (!out_) { if (!SkyFight) break; yield return null; }
            SkyClear(); pilot = Pilot.None; LeaveSky(); yield return Hold_(1);
        }

        IEnumerator TenAfter()
        {
            Goal("open-book", "One number you know by heart"); yield return Hold_(1.4f); while (InFight || Hud.Busy) yield return null;
            yield return Phone(Hale, (Hale, "Read it to me."), (Me, "Three-one-oh, five-five-five, oh-one-seven-seven. Every week since Malibu."), (Hale, "I'll look it up. You already know, don't you."), (Me, "Look it up anyway."));
        }

        // ---------- 5. Who Talks ----------

        IEnumerator TalksCall()
        {
            yield return Tell(Hale, "It's Kai's. The money goes to a bank in Topanga, and it stops there."); yield return Tell(Hale, "It's how Crane knew about the tower. And Pell. And the kid. Every time."); yield return Tell(Me, "Where is he now?"); yield return Tell(Hale, "Palmdale. He drove up this morning. He's meeting somebody. Don't do it angry.");
        }

        IEnumerator TalksTail() => TailCar("Kai", "bl-sprint", "#1FA3A8", Known("Palmdale"), Known("The BLVD, Lancaster"), "Palmdale", 14);

        IEnumerator TalksHear() => Overhear(Known("The BLVD, Lancaster"), "Kai", "Lancaster", false, (Kai, "That's the last one. I'm not telling you anything else."), (Voss, "Mr. Crane says when it's the last one. He holds the paper on your mother's house."), (Kai, "I paid that. I paid that TWICE."), (Voss, "Then you'll be used to it. The jet leaves tomorrow at midnight. Keep your friend at the beach."), (Kai, "They're not going to stay at the beach, man. Have you MET them?"));

        IEnumerator TalksFace()
        {
            yield return Visit(Kai, Known("The BLVD, Lancaster"), "busts-in-silhouette", "Talk to Kai", "Lancaster"); yield return Say((Kai, "Oh. Hey. I was just..."), (Me, "I read the book, Kai."), (Kai, "...He bought the loan. My mom's place, in the canyon. He came by himself. He had tea with her. He fixed her gate."), (Kai, "He said, just tell me where they are. Nobody gets hurt. And then somebody did, and I was already in it."), (Me, "You were on that beach with me."), (Kai, "I know where I was."));
            yield return Choose("Kai Nakoa", Picked("kai friend") ? "The first friend you made out here can't look at you." : "He's waiting for you to hit him. He's hoping you will.", ("You're still with us", "handshake", "Somebody else will need to see you did that"), ("Go home to your mother", "waving-hand", "You're done. Both of you know it"), ("Tell him one more thing", "joker", "Send Crane's men the wrong way tomorrow"));
            if (chose == 0) { Pick_("kai kept", "kai gone", "kai feeds"); yield return Tell(Kai, "Why? No, don't tell me. I'll just, I'll carry things. I'll carry everything.", On(Kai)); } else if (chose == 1) { Pick_("kai gone", "kai kept", "kai feeds"); yield return Tell(Kai, "Yeah. The board's yours. The yellow one. I want you to have it.", On(Kai)); } else { Pick_("kai feeds", "kai kept", "kai gone"); yield return Tell(Kai, "He'll know after. He'll come for the house.", On(Kai)); yield return Tell(Me, "Then we'd better win.", You.Look); }
            CloseScene(); var a = On(Kai); if (a != null && chose == 1) storyWalk.Add(Stroll(a, Spot(a.transform.position + new Vector3(12, 0, 20), 0.5f), 1.3f)); yield return Hold_(2);
        }

        // ---------- 6. No Such Plane ----------

        IEnumerator PlaneCall()
        {
            yield return Tell(Dot, "They're warming her up. I can hear it on the radio. I can hear it in my teeth."); yield return Tell(Me, "So I go in through the tunnel, and I come out..."); yield return Tell(Dot, "Through the front door, honey. At a hundred and sixty miles an hour."); yield return Tell(Me, "I've never landed one of those."); yield return Tell(Dot, "Nobody has. She doesn't exist.");
        }

        IEnumerator PlaneIn()
        {
            yield return Down(); var w = skyRoom; bool aboard = false; w.TenBook.gameObject.SetActive(false); w.Exit.Add(new Act { Name = "Back down the tunnel", Door = true, Minutes = 0, Blocked = s => "Not without the jet" }); w.TenLadder.Add(new Act { Name = "Climb in", Minutes = 1, Anim = "pickup", Loop = false, Blocked = s => StoryLoud ? "Not while they're shooting" : null, OnDone = l => aboard = true });
            int n = Picked("kai feeds") ? 4 : 6; (float x, float z)[] posts = { (12, 8), (30, 13), (17, 27), (28, 25), (10, 17), (27, 8.6f) }; int[] guns = { 6, 5, 4, 6, 5, 6 }; for (int i = 0; i < n; i++) Upstairs(w.P0(posts[i].x, 0, posts[i].z), guns[i], true, w.P0(26, 0, 18), "Plant guard");
            Goal("airplane", "Get to the steps and climb in"); bool told = false; pilot = Pilot.Room; pilotSpot = w.TenLadder.Stand; pilotUse = "ladder"; while (!aboard) { if (!SkyFight) { StoryFail("You left her there"); yield return null; } if (!told && StoryLoud) { told = true; Goal("crossed-swords", "Clear the hangar, then climb in"); } if (told && !StoryLoud) { told = false; Goal("airplane", "Climb in"); pilot = Pilot.Room; pilotUse = "ladder"; } yield return null; }
            var dark = Dark("Somebody opens the big doors", false); for (float t = 0; t < 0.5f; t += Time.unscaledDeltaTime) { Shade(dark, t / 0.5f); yield return null; } Shade(dark, 1); SkyClear(); pilot = Pilot.None; LeaveSky(); yield return Hold_(1.2f); StartCoroutine(Lift(dark));
        }

        static Vector3 High(float x, float up, float z) => West.W(x, West.TownY + up, z);

        IEnumerator PlaneOut() => JetRun(Shore(-4314, 1905), 90, new[] { High(-4314, 95, 2900), High(-4850, 165, 3680), High(-5850, 205, 3300), High(-6000, 215, 2350), High(-5400, 175, 1420), High(-4480, 150, 1270), High(-3560, 195, 1800), High(-3480, 185, 2850), High(-4020, 105, 3640) }, Shore(-5050, 3700), "the dry lake", "Through the rings, so they can't get a lock on you", Dot,
            "You're on the runway! Lever forward, all of it. Don't be polite with her!", new[] { "Bank her. BANK her. She's not a bus!", "Ha! Look at the tower. They can't report you. What would they SAY?", "That's my boneyard under you. Give the old girls a wave.", "Now bring her round to the lake. Slow down before you land. Everybody forgets that part." });

        IEnumerator PlaneAfter()
        {
            yield return Visit(Dot, Spot(YouAt + new Vector3(9, 0, 5), 0.6f), "airplane", "Show Dot her airplane", "The dry lake"); yield return Say((Dot, "Well, hello, you. You got old, too."), (Me, "Dot. You were right."), (Dot, "...Say it again. Slower."), (Me, "You were right. About all of it."), (Dot, "Come on, let's see what she's got in her belly before I make a fool of myself."), (Me, "Bonds. Deeds. And a ledger. The same name on every page. Calloway, Fort Worth."), (Dot, "Oil people. They bank for him? Then you haven't hit his wallet, honey. You've hit his piggy bank.")); CloseScene();
            yield return Phone(Crane, (Crane, "Do you know, I heard you go over. I was having dinner. I thought, what a lovely sound."), (Me, "It's all here. Your whole Friday."), (Crane, "Stay with it. I'm coming to see you. I'd like to do that once, before one of us can't."));
        }

        // ---------- 7. Dry Lake ----------

        IEnumerator LakeCall()
        {
            yield return Tell(Dot, "There's dust on the lake road, and it's not the wind."); yield return Tell(Dot, Picked("kai feeds") ? "Your surfer did it, though. Half of them went to Rosamond. I can see their lights going the wrong way." : Picked("kai kept") ? "Your surfer's here already. He brought sandwiches. He's shaking like a leaf, but he's here." : "It's just me. I've got a shotgun older than you are."); yield return Tell(Me, "Stay under the wing. I'm nearly there.");
        }

        IEnumerator LakeHold() => HoldOut(Dot, Lake, "Hold the dry lake with Dot", "The dry lake", Picked("kai feeds") ? 2 : 3, Picked("kai kept") ? 3 : 4, "Seventy-one years old and I'm in a gunfight! Mother was right about aviation!");
        IEnumerator LakeChase() => ChaseCar("the Colonel", "bl-suv", "#3A4238", Known("Joshua Tree Inn"), "Joshua Tree Inn", new[] { Known("Palmdale"), Known("Blackbird Airpark"), Known("The BLVD, Lancaster"), Known("Joshua Tree Inn") }, 28, "Voss has the ledger! He's running for the highway!");

        IEnumerator LakeCrane()
        {
            var at = Known("Poppy Reserve"); yield return Visit(Crane, at, "desert", "Crane's waiting in the poppies", "Poppy Reserve");
            yield return Say((Crane, "They only do this for about three weeks. Then it's dirt again. I come every year."), (Me, "You came to talk about flowers?"), (Crane, "I came to look at you. Most people, when I take something, they get smaller. You keep arriving in larger vehicles."), (Crane, Picked("kai gone") ? "You sent the boy home. That was kinder than I'd have been." : Picked("kai kept") ? "You kept the boy. After everything. I'd never have thought of it. It's been bothering me." : "And you used the boy, just as I did. We're closer than you'd like."));
            yield return Choose("Silas Crane", "\"One question, and then I have a plane to catch. An ordinary one. What do you want?\"", ("You, gone", "bomb", "Off the map, for good"), ("What's yours", "crown", "All of it. The chair, too"), ("To be left alone", "house", "It's all you ever had to do"));
            if (chose == 0) { Pick_("want gone", "want crown", "want peace"); yield return Tell(Crane, "Good. Clean. I had hoped it wouldn't be something small.", On(Crane)); } else if (chose == 1) { Pick_("want crown", "want gone", "want peace"); yield return Tell(Crane, "There. I knew it was in there. It's a very cold chair, you know.", On(Crane)); } else { Pick_("want peace", "want gone", "want crown"); yield return Tell(Crane, "Oh. Well, that's the one thing I can't sell you.", On(Crane)); }
            yield return Tell(Crane, "The Calloways will be expecting you. They're old friends of mine. Do wipe your boots.", On(Crane)); CloseScene(); var a = On(Crane); if (a != null) storyWalk.Add(Stroll(a, Spot(at + new Vector3(18, 0, 22), 0.5f), 1.5f)); yield return Hold_(3);
        }

        IEnumerator LakeEnd()
        {
            westLook = High(-5300, 0, 3750); Goal("desert", "Three weeks, then it's dirt again"); yield return Hold_(1.5f); while (InFight || Hud.Busy) yield return null;
            yield return Phone(Dot, (Dot, "Some very serious young men came by for the airplane. I told them, what airplane?"), (Me, "Where is she?"), (Dot, "In a barn. With a cow. I'm not going to say whose."), (Dot, "I'm coming to Texas. Somebody's got to keep you off the hard ground."));
            Pick_("act four"); yield return ActEnd("DRY LAKE", "Act 4 complete   ·   Next, Longhorn", High(-4300, 90, 3300), High(-5300, 0, 3750));
        }
    }
}
