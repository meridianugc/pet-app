using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Act 3, "Bright Lights", in Los Angeles: Crane makes you famous with a double and a camera. A washed-up producer, a street
    /// racing crew, three keys, and one long night at the top of the Library Tower, planned your way.
    public partial class Life
    {
        static readonly Who
            Pell = new Who { Id = "pell", Name = "Arthur Pell", Model = "Suit_Male", Skin = 0, Hair = 5, Top = 5, Bottom = 3, Color = "#B08A2E", Voice = 3, Pitch = 0.96f, Rate = 0.94f },
            Roxy = new Who { Id = "roxy", Name = "Roxy Vega", Model = "Casual3_Female", Skin = 3, Hair = 2, Top = 7, Bottom = 1, Color = "#D83A6B", Voice = 2, Pitch = 1.02f, Rate = 1.05f },
            Vance = new Who { Id = "vance", Name = "Theo Vance", Model = "Casual_Male", Skin = 1, Hair = 2, Top = 4, Bottom = 1, Color = "#7B8794", Voice = 1, Pitch = 1.06f, Rate = 1.04f },
            Renn = new Who { Id = "renn", Name = "Captain Renn", Model = "Suit_Female", Skin = 0, Hair = 3, Top = 1, Bottom = 1, Color = "#3E4E5E", Voice = 3, Pitch = 0.86f, Rate = 0.98f },
            Marsh = new Who { Id = "marsh", Name = "Gideon Marsh", Model = "Suit_Male", Skin = 4, Hair = 1, Top = 8, Bottom = 1, Color = "#4C5B8A", Voice = 4, Pitch = 0.94f, Rate = 0.96f };

        /// Whoever reads things for you: Josie if she stayed, or Hale.
        Who Eyes => Picked("josie crew") ? Josie : Hale;
        /// Whoever drives with you tonight.
        Who AtWheel => Picked("drive dash") ? Merritt : Roxy;

        Mission[] LightsMissions() => new[]
        {
            new Mission { Name = "Famous", Art = "video-camera", Par = 600, MedalArt = "automobile", Medal = "Hardly a scratch", From = Kai, Call = FamousCall, Parts = new Func<IEnumerator>[] { FamousMeet, FamousTape, FamousRun, FamousAfter }, At = () => Known("Rodeo Drive"),
                Text = "Turn on a TV. Any TV. You robbed a jeweler on Rodeo Drive last night. Did you?" },
            new Mission { Name = "The Producer", Art = "clapper-board", Par = 660, MedalArt = "eyes", Medal = "Never noticed", From = Kai, Call = ProducerCall, Parts = new Func<IEnumerator>[] { ProducerMeet, ProducerReel, ProducerAfter }, At = () => Known("Summit Pictures"),
                Text = "That tape has film grain. Somebody lit you. Ask at Summit Pictures for Arthur Pell." },
            new Mission { Name = "Street Names", Art = "racing-car", Par = 540, MedalArt = "racing-car", Medal = "Never last", From = Pell, Call = StreetCall, Parts = new Func<IEnumerator>[] { StreetRace, StreetTalk }, At = () => Shore(-1050, 1400),
                Text = "The young woman who drives for my pictures would like to know if you're any good. Sunset. Be fast." },
            new Mission { Name = "The Understudy", Art = "busts-in-silhouette", Par = 600, MedalArt = "eyes", Medal = "Never noticed", From = Roxy, Call = StudyCall, Parts = new Func<IEnumerator>[] { StudyTail, StudyFight, StudyChoice }, At = () => Known("Chinese Theatre"),
                Text = "I'm looking at you. Except you're outside the Chinese Theatre signing autographs. Call me." },
            new Mission { Name = "Room at the Top", Art = "cityscape", Par = 420, MedalArt = "eyes", Medal = "Never noticed", From = Hale, Call = TopCall, Parts = new Func<IEnumerator>[] { TopHear, TopAfter }, At = () => Known("Pershing Square"),
                Text = "Hale. His lawyer eats lunch in Pershing Square at one, every day. Today he isn't eating alone." },
            new Mission { Name = "Three Keys", Art = "key", Par = 1080, MedalArt = "open-book", Medal = "Clean hands", From = Roxy, Call = KeysCall, Parts = new Func<IEnumerator>[] { KeysThree, KeysAfter }, At = () => Known("City Hall"),
                Text = "Drawings, codes, a badge. Three stops. Pick one, I've got the motor running." },
            new Mission { Name = "Wheels", Art = "motorway", Par = 600, MedalArt = "automobile", Medal = "Hardly a scratch", From = Roxy, Call = WheelsCall, Parts = new Func<IEnumerator>[] { WheelsClear, WheelsDecoy }, At = () => Known("Arts District"),
                Text = "Found our van. It belongs to the building. It's in the Arts District with six guys leaning on it." },
            new Mission { Name = "Dress Rehearsal", Art = "admission-tickets", Par = 540, MedalArt = "racing-car", Medal = "Never last", From = Roxy, Call = DressCall, Parts = new Func<IEnumerator>[] { DressPlan, DressRun }, At = () => Known("MacArthur Park"),
                Text = "Everybody's at the lake in MacArthur Park. Come tell us how we're doing this." },
            new Mission { Name = "The Tower", Art = "locked", Par = 900, MedalArt = "shield", Medal = "The way you planned it", From = Roxy, Call = TowerCall, Parts = new Func<IEnumerator>[] { TowerDoor, TowerTop }, At = () => Known("Library Tower"),
                Text = "I'm in the van. I've been in the van an hour. I ate all the snacks. Let's GO." },
            new Mission { Name = "Every Light Red", Art = "automobile", Par = 480, MedalArt = "automobile", Medal = "Hardly a scratch", From = Roxy, Call = RedCall, Parts = new Func<IEnumerator>[] { RedDrive, RedHide }, At = () => Known("Library Tower"),
                Text = "They've shut the freeway! Get in, get in, get in!" },
            new Mission { Name = "Cut", Art = "bomb", Par = 720, MedalArt = "shield", Medal = "Pell unhurt", From = Pell, Call = CutCall, Parts = new Func<IEnumerator>[] { CutStage, CutHold, CutAfter }, At = () => Known("Summit Pictures"),
                Text = "My dear friend. There are gentlemen on Stage Four and they've brought their own lights." },
            new Mission { Name = "Bright Lights", Art = "clapper-board", Par = 780, MedalArt = "crown", Medal = "Nobody looked twice", From = Eyes, Call = BrightCall, Parts = new Func<IEnumerator>[] { BrightReel, BrightCrane, BrightRun, BrightEnd }, At = () => Known("Chinese Theatre"),
                Text = "Tonight. The Chinese Theatre. The whole city's coming to watch you be guilty." },
        };

        // ---------- 1. Famous ----------

        IEnumerator FamousCall()
        {
            yield return Tell(Kai, "It's on every channel. You, a gun, a jeweler's on Rodeo Drive. You even wave at the camera."); yield return Tell(Me, "I was asleep on a beach."); yield return Tell(Kai, "I know. I stepped over you. Meet me there before somebody recognizes you.");
        }

        IEnumerator FamousMeet()
        {
            yield return Visit(Kai, Known("Rodeo Drive"), "person-surfing", "Meet Kai on Rodeo Drive", "Rodeo Drive");
            yield return Say((Kai, "Keep your chin down. Lady over there's already filming you."), (Me, "How good is it?"), (Kai, "It's you. Your walk. Your jacket. Your stupid wave."), (Me, "He said he'd make me famous."), (Kai, "The shop keeps its own tape. Not the one on the news. But it's got new security today, and I know those boots."));
            yield return Choose("Rodeo Drive", "A woman across the street lifts her phone.", ("Smile for her", "smiling-face-with-sunglasses", "Might as well look good"), ("Hide your face", "eyes", "Collar up, head down"), ("Blame your twin", "busts-in-silhouette", "Everybody has one"));
            if (chose == 0) { Pick_("fame smile", "fame hide", "fame twin"); yield return Tell(Kai, "Did you just wink at her? You did. Oh, man.", On(Kai)); } else if (chose == 1) { Pick_("fame hide", "fame smile", "fame twin"); yield return Tell(Kai, "Better. Now you look like somebody hiding.", On(Kai)); } else { Pick_("fame twin", "fame smile", "fame hide"); yield return Tell(Kai, "A twin. Actually... huh. Hold on to that.", On(Kai)); }
            CloseScene();
        }

        IEnumerator FamousTape() => TakeIt(Known("Rodeo Drive") + new Vector3(0, 0, 62), "video-camera", "Take the jeweler's own tape", "Rodeo Drive", 4, StoryCase, "Take the tape", "The one they didn't show.", false, true, 0);
        IEnumerator FamousRun() => Getaway(null, Known("Rodeo Drive"), Known("Hollywood Boulevard"), "Hollywood Boulevard", 3, "Lose them on the way to Hollywood", null, null);

        IEnumerator FamousAfter()
        {
            Goal("video-camera", "Look at the tape"); yield return Hold_(1.4f); while (InFight || Hud.Busy) yield return null;
            yield return Phone(Kai, (Kai, "I'm watching it now. He comes in, he does the wave, and then he stops. And he does the wave again."), (Me, "Why would he do it twice?"), (Kai, "Because somebody off to the side told him to."));
            yield return Phone(Crane, (Crane, "How does it feel? Everybody finally knows your face."), (Me, "That isn't my face."), (Crane, "It is now. That's what this town is for."));
        }

        // ---------- 2. The Producer ----------

        IEnumerator ProducerCall()
        {
            yield return Tell(Kai, "I showed the tape to a girl I surf with. She does lights for movies. She says that's not a robbery, that's a take."); yield return Tell(Kai, "And she knows whose lights. Arthur Pell. Summit Pictures. He made a hit once, before you or me were born.");
        }

        IEnumerator ProducerMeet()
        {
            yield return Visit(Pell, Known("Summit Pictures"), "clapper-board", "Find Arthur Pell at Summit Pictures", "Summit Pictures");
            yield return Say((Pell, "No, no. The gate's closed, we're not hir... Oh. Oh dear."), (Me, "You know who I am."), (Pell, "I should. I spent two days teaching a boy to walk like you."), (Pell, "I was told it was a television pilot. By the second day I knew. I'd already spent the check."), (Pell, "There's a reel. All of it. The takes, the voice telling him what to do. I hid it at the Dome, and now there are men sitting in my row."));
            yield return Choose("Arthur Pell", "\"What are you going to do to me?\"", ("Make your movie", "clapper-board", "When this is over. The real story"), ("Keep you safe", "shield", "Nobody touches you while I'm here"), ("Scare him", "bomb", "You'll do what I say now"));
            if (chose == 0) { Pick_("pell movie", "pell safe", "pell scared"); yield return Tell(Pell, "Don't. Don't say that to an old man unless you mean it.", On(Pell)); yield return Tell(Me, "I mean it.", You.Look); } else if (chose == 1) { Pick_("pell safe", "pell movie", "pell scared"); yield return Tell(Pell, "Nobody has offered me that in a very long time.", On(Pell)); } else { Pick_("pell scared", "pell movie", "pell safe"); yield return Tell(Pell, "I see. That's how he said it, too. Word for word.", On(Pell)); }
            CloseScene();
        }

        IEnumerator ProducerReel() => TakeIt(Known("The Dome Cinema"), "clapper-board", "Take the reel from the Dome", "The Dome Cinema", 5, p => StoryBag(p, "#8A8F96"), "Take the reel", "Eleven minutes of somebody being me.", false, true, 60);

        IEnumerator ProducerAfter()
        {
            Goal("clapper-board", "Eleven minutes of film"); yield return Hold_(1.4f); while (InFight || Hud.Busy) yield return null;
            yield return Phone(Pell, (Pell, "You have it! Then you've seen his face. The boy's name is Theo. He isn't wicked, he's an actor."), (Me, "And the voice behind the camera?"), (Pell, "Crane. He gave a note on every take. They were good notes, that's the awful part."), (Pell, "You'll need somebody who can drive. I know a girl. She'll want to beat you first."));
        }

        // ---------- 3. Street Names ----------

        IEnumerator StreetCall()
        {
            yield return Tell(Pell, "Roxana Vega. Roxy. She did the cars in my last three pictures. In two of them she wasn't supposed to."); yield return Tell(Pell, "She runs with a crew on Sunset. They'll give you a line on the road and a very rude name."); yield return Tell(Pell, "Win, and she'll listen. I've never seen what happens if you don't.");
        }

        IEnumerator StreetRace()
        {
            Vector3 S(float z) => Shore(-1050, z); Vector3 H(float z) => Shore(-1180, z);
            yield return RaceTo(new[] { S(1400), S(1640), S(1900), S(2160), S(2420), S(2680), H(2760), H(2480), H(2200) }, "Sunset Boulevard", new[] { ("Roxy", "bl-v8", "#D83A6B"), ("Fitz", "bl-sprint", "#E8C23A"), ("Sable", "bl-luxe", "#20242C") }, "Roxy blew you a kiss", 34);
        }

        IEnumerator StreetTalk()
        {
            yield return Visit(Roxy, Known("Hollywood Boulevard"), "handshake", "Talk to Roxy", "Hollywood Boulevard");
            yield return Say((Roxy, "Okay. OKAY. You took the Highland turn like you had a spare car."), (Me, "Pell says you drive."), (Roxy, "Pell says a lot. You're the one off the news. You wave weird."), (Me, "That wasn't me."), (Roxy, "I know it wasn't. That guy brakes on corners."));
            yield return Choose("Roxy Vega", "\"So what's in it for my crew?\"", ("A seat in mine", "handshake", "Drive with us. All the way"), ("A name", "crown", "They'll talk about you for years"), ("Him, on his knees", "bomb", "He's why your streets are full of his cars"));
            if (chose == 0) { Pick_("roxy crew", "roxy name", "roxy war"); yield return Tell(Roxy, "Nobody's ever just asked. Huh. Yeah. Yes.", On(Roxy)); } else if (chose == 1) { Pick_("roxy name", "roxy crew", "roxy war"); yield return Tell(Roxy, "I've got a name. I want it on a building.", On(Roxy)); } else { Pick_("roxy war", "roxy crew", "roxy name"); yield return Tell(Roxy, "He bought the garage I grew up in, so he could close it. When do we start?", On(Roxy)); }
            CloseScene(); Hud.Say("Roxy Vega is on your crew", Hud.Mint, 3.5f); Sfx("jingle_skill", 0.7f); yield return Hold_(2);
        }

        // ---------- 4. The Understudy ----------

        IEnumerator StudyCall()
        {
            yield return Tell(Roxy, "He's got your coat on. He's posing with a family from Ohio."); yield return Tell(Me, "Don't touch him. I want to see where he goes home to."); yield return Tell(Roxy, "He's getting in a gray car. He put his seat belt on. It's definitely not you.");
        }

        IEnumerator StudyTail() => TailCar("Theo", "bl-luxe", "#7B8794", Known("Chinese Theatre"), Known("Koreatown"), "Hollywood Boulevard", 13);
        IEnumerator StudyFight() => FistFight(Vance, Known("Koreatown"), "Catch your double in Koreatown", "Koreatown", "Oh no. Oh no, it's you. I did a stage fighting class! I'm warning you!", 84, 0.4f);

        IEnumerator StudyChoice()
        {
            yield return Visit(Vance, Known("Koreatown") + new Vector3(3, 0, 2), "busts-in-silhouette", "Talk to your double", "Koreatown");
            yield return Say((Vance, "It was a job! It was the best job I ever had! There was catering!"), (Me, "There's a jeweler with a broken jaw."), (Vance, "They said he was an actor, too."), (Vance, "He's got one more scene for me. A big one. At a premiere. I'm supposed to say I'm sorry, and then... he hasn't sent me the last page."));
            yield return Tell(Me, "There isn't a last page, Theo.", You.Look);
            yield return Choose("Theo Vance", "He looks exactly like you, if you were about to cry.", ("Play it for us", "clapper-board", "Say yes to him. Read it my way"), ("Give him to Hale", "police-officer", "He tells it to a judge"), ("Send him home", "waving-hand", "Ohio's nice. Go now"));
            if (chose == 0) { Pick_("theo ours", "theo hale", "theo gone"); yield return Tell(Vance, "A double agent. Playing a double. I've trained for this my whole life.", On(Vance)); } else if (chose == 1) { Pick_("theo hale", "theo ours", "theo gone"); yield return Tell(Vance, "Will there be a wire? I'm good with a wire.", On(Vance)); } else { Pick_("theo gone", "theo ours", "theo hale"); yield return Tell(Vance, "I left a cat at my apartment. Can I get the cat?", On(Vance)); yield return Tell(Me, "Get the cat.", You.Look); }
            CloseScene();
        }

        // ---------- 5. Room at the Top ----------

        IEnumerator TopCall()
        {
            yield return Tell(Hale, "Gideon Marsh. He's Crane's lawyer, he's careful, and he only talks outside because he thinks offices have ears."); yield return Tell(Hale, "He's right. I'm not allowed to put one in his office. But nobody said anything about you sitting on a bench.");
        }

        IEnumerator TopHear() => Overhear(Known("Pershing Square"), "Crane's lawyer", "Pershing Square", true, (Marsh, "He wants the tower emptied before the premiere. Everything in the vault goes out on the Friday plane."), (Renn, "Forty floors, one lift, my best people. Nobody's getting up there to begin with."), (Marsh, "Humor me. If somebody had the drawings, the code and your badge?"), (Renn, "Then I'd say they had a long day. Drawings are at City Hall. The code changes at the arena every night with the box office. And the badge never leaves my car."), (Marsh, "And what is in there, Captain? Between us?"), (Renn, "Names. Everybody he ever did a favor for. He calls it the library."));

        IEnumerator TopAfter()
        {
            Goal("cityscape", "Forty floors up"); yield return Hold_(1.4f); while (InFight || Hud.Busy) yield return null;
            yield return Phone(Hale, (Hale, "Every judge. Every captain. If that vault goes on a plane, I can't touch him in this life."), (Me, "And if somebody were to take it first?"), (Hale, "I'm going to hang up now, and get a coffee. It'll take me about a week."));
        }

        // ---------- 6. Three Keys ----------

        IEnumerator KeysCall()
        {
            yield return Tell(Roxy, "So we need the drawings from City Hall, the code from the arena, and that lady's badge."); yield return Tell(Me, "In any order."); yield return Tell(Roxy, "In any order! I love it. It's like groceries.");
        }

        IEnumerator KeysThree()
        {
            string[] name = { "The drawings", "The code", "The badge" }, art = { "open-book", "key", "racing-car" }, sub = { "City Hall. Nobody may see you", "Figueroa Arena, box office", "Captain Renn's car, on Grand Avenue" };
            while (Tale.bits != 7)
            {
                var ways = new List<(string, string, string)>(); var which = new List<int>(); for (int i = 0; i < 3; i++) if ((Tale.bits & 1 << i) == 0) { which.Add(i); ways.Add((name[i], art[i], sub[i])); }
                int go = which[0]; if (which.Count > 1) { while (Hud.Busy || InFight) yield return null; yield return Choose("Where first?", null, ways.ToArray()); go = which[chose]; }
                if (go == 0) yield return TakeIt(Known("City Hall"), "open-book", "Take the tower's drawings", "City Hall", 4, StoryCase, "Take the drawings", "One lift. One door. One very round vault.", true, true, 45);
                else if (go == 1) yield return TakeIt(Known("Figueroa Arena"), "key", "Take tonight's code", "Figueroa Arena", 5, StoryCase, "Copy the code", "It's the final score. Every night. That's almost sweet.");
                else
                {
                    yield return ChaseCar("Renn", "bl-suv", "#22262C", Known("Grand Avenue Concert Hall"), "Grand Avenue", new[] { Known("Union Station"), Known("Arts District"), Known("Pershing Square"), Known("MacArthur Park") }, 27, "She's seen you. She's moving!"); yield return Hold_(1);
                    yield return Phone(Renn, (Renn, "Take it. It's a piece of plastic. Do you know how many people I've got up there?"), (Me, "How many?"), (Renn, "Enough that I'm going home early."));
                }
                Tale.bits |= 1 << go; MarkHere(); if (!Shooting) Save.Write(); GoalBar(-1, default); Goal("key", name[go] + ", done"); storyOld.AddRange(storyThings); storyThings.Clear(); yield return Hold_(2.5f);
            }
        }

        IEnumerator KeysAfter()
        {
            Goal("key", "Three keys"); yield return Hold_(1.4f); while (InFight || Hud.Busy) yield return null; var e = Eyes;
            yield return Phone(e, (e, "I've got the drawings open. The vault's time lock listens for a drill. Go slowly."), (Me, "How long is slowly?"), (e, "About as long as it takes them to send the lift back down."));
        }

        // ---------- 7. Wheels ----------

        IEnumerator WheelsCall()
        {
            yield return Tell(Roxy, "The tower's got its own vans. Window cleaners. Nobody ever looks at a window cleaner."); yield return Tell(Roxy, "You move the six guys. I'll move the van. Then you go be loud somewhere else.");
        }

        IEnumerator WheelsClear() => ClearOut(Known("Arts District"), "Clear the men off the van", "Arts District", 6, 3, "Tower guard", 66, "van");
        IEnumerator WheelsDecoy() => Getaway(null, Known("Arts District"), Known("Sunset Strip"), "Sunset Strip", 4, "Lead them away from Roxy's van", null, null);

        // ---------- 8. Dress Rehearsal ----------

        IEnumerator DressCall()
        {
            yield return Tell(Roxy, "I drew the building on a pizza box. It's to scale. It's delicious."); yield return Tell(Roxy, "But somebody's got to say how. And it's your face on the news, so.");
        }

        IEnumerator DressPlan()
        {
            var rest = new List<Who> { Kai }; if (!Picked("dash gone")) rest.Add(Merritt); yield return Visit(Roxy, Known("MacArthur Park"), "busts-in-silhouette", "Meet your crew at the lake", "MacArthur Park", rest.ToArray());
            yield return Say((Roxy, "One lift. Forty floors. A round door as thick as my arm's long."), (Kai, "And no beach."));
            yield return Choose("The plan", "\"So. How do we do it?\"", ("Through the front", "crossed-swords", "Loud. They run or they don't"), ("Like we were never there", "eyes", "Quiet. The service key, soft shoes"), ("As window cleaners", "smiling-face-with-sunglasses", "Clever. Overalls and a clipboard"));
            if (chose == 0) { Pick_("plan loud", "plan quiet", "plan clever"); yield return Tell(Kai, "I'll bring the big bag.", On(Kai)); } else if (chose == 1) { Pick_("plan quiet", "plan loud", "plan clever"); yield return Tell(Roxy, "Quiet. I can do quiet. I CAN DO QUIET.", On(Roxy)); } else { Pick_("plan clever", "plan loud", "plan quiet"); yield return Tell(Kai, "Do we actually have to clean the windows?", On(Kai)); }
            if (Picked("dash gone")) { Pick_("drive roxy", "drive dash"); yield return Tell(Roxy, "And I drive. Obviously.", On(Roxy)); }
            else
            {
                yield return Choose("Who drives?", "Two hands go up at the same time.", ("Roxy", "racing-car", "She knows every alley downtown"), ("Dash", "motorway", "He's never been caught. He's been close"));
                if (chose == 0) { Pick_("drive roxy", "drive dash"); yield return Tell(Merritt, "No, it's fine. I'll watch the parking. I love parking.", On(Merritt)); } else { Pick_("drive dash", "drive roxy"); yield return Tell(Merritt, "YES. I mean. Sure. Whenever.", On(Merritt)); yield return Tell(Roxy, "If he scratches my van, I'm keeping his car.", On(Roxy)); }
            }
            CloseScene();
        }

        IEnumerator DressRun()
        {
            yield return Tell(Roxy, "We drive it once, for real. Tower to the studio. If you can't beat me there tonight, you won't beat them tomorrow.");
            yield return RaceTo(new[] { Known("Library Tower"), Known("MacArthur Park"), Known("Koreatown"), Shore(-660, 2640), Known("Summit Pictures") }, "Library Tower", new[] { ("Roxy", "bl-v8", "#D83A6B") }, "Again. From the top", 34);
        }

        // ---------- 9. The Tower ----------

        static readonly Vector3 SkyRoomAt = new Vector3(1500, 0, 600);
        Workplace skyRoom; float skyLeft; Vector3 skyFoot; Vector3? pilotSpot;
        /// Up in Crane's office. A gun works there, and the people in it can see you.
        bool SkyFight => skyRoom != null && ShopIn == skyRoom;

        void LeaveSky()
        {
            pilotSpot = null; if (!SkyFight) return; StepOutside(skyFoot, Yaw(skyFoot, Curb(skyFoot).at)); Sfx("ui_open_002", 0.5f);
        }

        IEnumerator TowerCall()
        {
            yield return Tell(Roxy, "Everybody's where they should be. The code's right till midnight."); yield return Tell(Me, Picked("plan loud") ? "Then we knock." : Picked("plan quiet") ? "Then nobody breathes." : "Then we've got some windows to clean."); yield return Tell(Roxy, "I'll be downstairs. Don't be long. I'm on a meter.");
        }

        IEnumerator TowerDoor()
        {
            var at = Known("Library Tower");
            if (Picked("plan loud")) yield return ClearOut(at, "Go in through the front", "Library Tower", 6, 4, "Tower guard", 70, "bl-suv");
            else if (Picked("plan quiet")) yield return TakeIt(at, "key", "Take the service key", "Library Tower", 5, StoryCase, "Take the key", "Goods lift. No music. Perfect.", true, true, 0);
            else yield return Overhear(at, "the front desk", "Library Tower", false, (Renn, "Window cleaners? Tonight?"), (Marsh, "Mr. Crane wants to see the hills properly. Sign them in."), (Renn, "That one looks like the one off the news."), (Marsh, "Captain, they all look like the one off the news."));
        }

        /// The lift, the fight or the walk through his office, the round door, the book, and down again. One go: the checkpoint is the lift.
        IEnumerator TowerTop()
        {
            bool loud = Picked("plan loud"), quiet = Picked("plan quiet"); var foot = Spot(Known("Library Tower") + new Vector3(2, 0, 3), 0.9f, false); skyFoot = foot;
            var lift = Prop("Service lift", foot + Toward(foot) * -1.2f, Yaw(foot + Toward(foot) * -1.2f, MePos)); { var t = lift.transform; var steel = Shapes.Mat(Shapes.Hex("#8A939C"), 0.6f); var dark = Shapes.Mat(Shapes.Hex("#23272C"), 0.5f); Shapes.RoundedBox(t, new Vector3(0, 0.62f, 0), new Vector3(0.42f, 1.24f, 0.24f), steel, "Post", false, 0.03f); Shapes.Box(t, new Vector3(0, 1.0f, 0.125f), new Vector3(0.28f, 0.34f, 0.01f), dark, "Panel"); Shapes.Box(t, new Vector3(0, 1.08f, 0.133f), new Vector3(0.18f, 0.1f, 0.006f), Shapes.Glow(Shapes.Hex("#FFB84A")), "Floor"); Shapes.Cylinder(t, new Vector3(0, 0.92f, 0.13f), new Vector3(0.05f, 0.012f, 0.05f), Shapes.Glow(Shapes.Hex("#6CFF9A")), "Button").transform.localRotation = Quaternion.Euler(90, 0, 0); }
            bool up = false; Goal("cityscape", "Take the lift to the fortieth floor", foot, "Library Tower"); StoryReachable(lift, "lift", "The lift", foot, Yaw(foot, lift.transform.position)).Add(new Act { Name = "Ride up", Minutes = 1, Anim = "pickup", Loop = false, Blocked = s => InFight ? "Not while they're shooting" : null, OnDone = l => up = true }); pilot = Pilot.Use; pilotUse = "lift";
            OnlySky("skyvault");
            while (!up || skyRoom.Unfinished) { if (skyRoom.Unfinished) { var clock = System.Diagnostics.Stopwatch.StartNew(); do skyRoom.BuildSome(); while (skyRoom.Unfinished && clock.Elapsed.TotalMilliseconds < (up ? 30 : 3)); } yield return null; }
            var w = skyRoom; while (Hud.Busy) yield return null; w.SetVault(0); w.Exit.Acts.Clear(); w.SkyDoor.Acts.Clear(); w.SkyFiles.Acts.Clear(); bool drilling = false, took = false, down = false; w.SkyFiles.gameObject.SetActive(true); w.TimeLock.sharedMaterial = Shapes.Glow(Shapes.Hex("#FF5A3C"));
            w.Exit.Add(new Act { Name = "Ride down", Door = true, Minutes = 0, Blocked = s => !took ? "Not without his files" : null, OnDone = l => down = true });
            w.SkyDoor.Add(new Act { Name = "Set the drill", Minutes = 1, Anim = "pickup", Loop = false, Blocked = s => drilling ? "It's running" : StoryLoud ? "Not while they're shooting" : null, OnDone = l => drilling = true });
            w.SkyFiles.Add(new Act { Name = "Take his files", Minutes = 2, Anim = "pickup", Loop = false, Line = "Everybody he owns. In alphabetical order.", Blocked = s => took ? "You have them" : null, OnDone = l => took = true });
            StepOver(w, 1.4f, 2.2f, 90); gunOut = false; yield return null;

            // The people who work late.
            (float x, float z)[] posts = { (7.2f, 6.2f), (15.5f, 7.6f), (21, 9), (24.6f, 4.5f), (17, 2.2f), (9.6f, 10.2f) }; int n = loud ? 6 : quiet ? 4 : 3; int[] guns = { 5, 6, 5, 4, 6, 5 };
            for (int i = 0; i < n; i++) Upstairs(w.P0(posts[i].x, 0, posts[i].z), guns[i], !loud);
            Goal(loud ? "crossed-swords" : "eyes", loud ? "They heard you coming. Clear the floor" : "Get to the vault. They haven't seen you"); bool told = loud; pilot = loud ? Pilot.Fight : Pilot.Room; pilotSpot = w.SkyDoor.Stand; if (!loud) pilotUse = "lock";
            while (!drilling)
            {
                if (!SkyFight) { StoryFail("You left without it"); yield return null; } if (!told && StoryLoud) { told = true; Tale.style = false; Goal("crossed-swords", "They know. Clear the floor"); }
                bool clear = !StoryLoud; if (told && clear) { told = false; Goal("locked", "Set the drill on the vault"); pilot = Pilot.Room; pilotUse = "lock"; } yield return null;
            }

            // The drill takes its time, and somebody downstairs is watching the lights on the lift.
            Goal("locked", "Stay by the drill"); float left = 1, next = Time.time + 5; int wave = 0, waves = loud ? 3 : 2; pilot = Pilot.Fight; pilotSpot = w.SkyDoor.Stand; Sfx("bang_flash", 0.2f); float grind = 0;
            while (left > 0 || BadLeft > 0 && StoryLoud)
            {
                if (!SkyFight) { StoryFail("You left without it"); yield return null; } float d = Flat(YouAt - w.VaultFront).magnitude; if (d < 9) left -= Time.deltaTime / 34;
                if (left > 0 && (grind -= Time.deltaTime) <= 0) { grind = 0.35f; Bullets.Burst(w.TimeLockAt, Vector3.back, Vector3.up, Bullets.Kind.Metal, 1); Sfx("impactPlate_light_000", 0.2f); }
                if (wave < waves && Time.time > next && BadLeft < 2) { wave++; next = Time.time + 11; Sfx("ui_confirmation_002", 0.6f); Hud.Say(wave == 1 ? "The lift. Somebody's coming up!" : "The lift again!", Hud.Coral, 2.2f); for (int i = 0; i < 2 + (loud ? 1 : 0); i++) Upstairs(w.P0(2.2f + i * 0.9f, 0, 1.5f + i * 0.9f), i == 0 ? 4 : 6, false); }
                GoalText(left > 0 ? d < 9 ? "Stay by the drill" : "Get back to the drill" : "Finish them"); GoalBar(1 - Mathf.Clamp01(left), Hud.Gold); yield return null;
            }
            GoalBar(-1, default); w.TimeLock.sharedMaterial = Shapes.Glow(Shapes.Hex("#6CFF9A")); Sfx("lock_open", 0.8f); Goal("locked", "It's opening"); pilot = Pilot.None; for (float t = 0; t < 1; t += Time.deltaTime / 3.2f) { w.SetVault(t); yield return null; } w.SetVault(1);
            Goal("open-book", "Take his files from the table inside"); pilot = Pilot.Room; pilotSpot = w.SkyFiles.Stand; pilotUse = "files"; while (!took) { if (!SkyFight) { StoryFail("You left without it"); yield return null; } yield return null; }
            w.SkyFiles.gameObject.SetActive(false); Sfx("lock_open", 0.6f); var e = Eyes; yield return Phone(e, (e, "Read me the first page."), (Me, "It's a flight book. Same plane, every Friday, out to somewhere called Dry Lake."), (e, "And the drawers?"), (Me, "There's one with my name on it. It's the fullest one."));
            Goal("running-shoe", "Back to the lift"); pilot = Pilot.Room; pilotSpot = w.Exit.Stand; pilotUse = "down"; Upstairs(w.P0(13, 0, 6.9f), 6, false); Upstairs(w.P0(16, 0, 9.6f), 5, false); while (!down) { if (!SkyFight) break; yield return null; }
            for (int i = foes.Count - 1; i >= 0; i--) if (foes[i].Story) { Remove(foes[i]); foes.RemoveAt(i); } pilot = Pilot.None; LeaveSky(); Pick_("the library"); yield return Hold_(1);
        }

        /// One of his people, up there.
        void Upstairs(Vector3 at, int gun, bool calm, Vector3? watch = null, string who = "Tower guard")
        {
            var f = SpawnFoe(0, at, gun, 62, true, 1, 1, who); f.Mission = f.Story = true; f.Body.transform.rotation = Quaternion.Euler(0, 180, 0); if (calm) MakeCalm(f, watch ?? skyRoom.P0(14, 0, 6));
        }

        void SkyRoomTick() => Stale(ref skyRoom, ref skyLeft);

        // ---------- 10. Every Light Red ----------

        IEnumerator RedCall()
        {
            yield return Tell(AtWheel, "Every siren in the building's going off and there's four cars coming round the block!"); yield return Tell(Me, "Studio. Like we drove it."); yield return Tell(AtWheel, "When we drove it nobody was SHOOTING at us!");
        }

        IEnumerator RedDrive()
        {
            var w = AtWheel; yield return Getaway(w, Known("Library Tower"), Known("Summit Pictures"), "Summit Pictures", 5, "Get the files to Summit Pictures", "You drive! I'll hold the bag! It's heavier than me!", new[] { "There's a senator in here. There's my DENTIST in here.", "Left! Your other left!", "That one's Renn. She said she was going home early!", "I can see the studio. Don't you dare slow down." });
        }

        IEnumerator RedHide()
        {
            yield return Visit(Pell, Known("Summit Pictures"), "clapper-board", "Hide the files with Pell", "Summit Pictures", AtWheel); yield return Say((Pell, "In the prop room. Behind the Egyptian things. Nobody has asked for the Egyptian things since 1988."), (AtWheel, "He's got a mummy. He's got an actual mummy."));
            yield return Tell(Pell, Picked("pell movie") ? "I've started writing it down, you know. Our picture. It opens on a beach." : Picked("pell safe") ? "I slept last night. All the way through. I wanted you to know." : "I'll do as I'm told. I'm very good at it, by now.", On(Pell)); CloseScene();
            yield return Phone(Crane, (Crane, "I've been standing in my office, looking at a hole."), (Me, "It's a nice view."), (Crane, "You have three hundred people's worst days in a bag. You think that makes you safe. It makes you me."));
        }

        // ---------- 11. Cut ----------

        IEnumerator CutCall()
        {
            if (Picked("pell scared")) { yield return Tell(Pell, "I told them. I'm so sorry. He said it the same way you did, and he said it second."); yield return Tell(Pell, "They're on Stage Four, waiting for you to come and be brave. Please don't come."); yield return Tell(Me, "I'm coming."); }
            else { yield return Tell(Pell, "They asked me where the files were. I said I was an old man and I forget things."); yield return Tell(Pell, "Then I went and locked them in with me. I've seen it done in pictures."); yield return Tell(Me, "Arthur. Get behind something heavy."); }
        }

        IEnumerator CutStage() => ClearOut(Known("Summit Pictures"), Picked("pell scared") ? "It's a trap. Go in anyway" : "Get to Pell on Stage Four", "Summit Pictures", Picked("pell scared") ? 8 : 6, 3, "Crane's man", 68);
        IEnumerator CutHold() => HoldOut(Pell, Known("Summit Pictures"), "Stay with Pell", "Summit Pictures", 3, 3, Picked("pell scared") ? "You came. After what I did. Why on earth would you come?" : "I hit one of them with an Oscar! It was a prop! He didn't know that!");

        IEnumerator CutAfter()
        {
            yield return Visit(Pell, Known("Summit Pictures"), "clapper-board", "See if Pell's all right", "Summit Pictures", Roxy);
            yield return Say((Pell, "It's tomorrow. The premiere. He's bought the Chinese Theatre and every reporter in the city."), (Pell, "He's cut it all together. The jeweler, the harbor, the bridge. Ninety minutes of you. It's quite well edited."), (Roxy, "So we burn the theater."), (Pell, "Heavens, no. We change the reel."));
            yield return Choose("The reel", "\"What do they see instead?\"", ("The takes", "clapper-board", "Crane, telling a boy how to be you"), ("The library", "open-book", "Every name he owns, in white on black"));
            if (chose == 0) { Pick_("reel takes", "reel names"); yield return Tell(Pell, "The blooper reel. Oh, that's cruel. I'll get my scissors.", On(Pell)); } else { Pick_("reel names", "reel takes"); yield return Tell(Pell, "Half the front row will be reading their own name. I'll get my scissors.", On(Pell)); }
            CloseScene();
        }

        // ---------- 12. Bright Lights ----------

        IEnumerator BrightCall()
        {
            var e = Eyes; yield return Tell(e, "The projection room's up the side stairs. They've got people on it."); yield return Tell(e, Picked("theo ours") ? "Theo's inside. He's in your coat, he's very nervous, and he's waiting for you." : "He's got a chair on the stage with your name on it. He really thinks you'll come."); yield return Tell(Me, "I am coming.");
        }

        IEnumerator BrightReel()
        {
            var at = Known("Chinese Theatre"); pilot = Pilot.None; Goal("clapper-board", "Go to the premiere", at, "Chinese Theatre"); while (FarFrom(at) > 110) yield return null; MarkNear(at, 70); while (Hud.Busy || InFight) yield return null;
            yield return Choose("The premiere", "Searchlights, a red carpet, and a thousand people who know your face.", ("Straight down the carpet", "crossed-swords", "They came for a show"), ("Up the side stairs", "eyes", "Nobody ever knows you were there"), (Picked("theo ours") ? "Send Theo first" : "Wave and walk in", "smiling-face-with-sunglasses", Picked("theo ours") ? "While they chase one of you, the other goes in" : "Everybody thinks you're the actor"));
            if (chose == 0) { Tale.style = false; yield return ClearOut(at, "Fight your way to the projector", "Chinese Theatre", 6, 4); yield return TakeIt(at, "clapper-board", "Change the reel", "Chinese Theatre", 0, StoryCase, "Change the reel", "Roll it.", false, false, 0); }
            else if (chose == 1) yield return TakeIt(at, "clapper-board", "Change the reel", "Chinese Theatre", 5, StoryCase, "Change the reel", "Roll it.", true, true, 0);
            else { if (Picked("theo ours")) { yield return Phone(Vance, (Vance, "I'm on the carpet. They're all looking. I'm going to do the wave."), (Me, "Do it twice.")); } yield return TakeIt(at, "clapper-board", "Change the reel while they look the other way", "Chinese Theatre", 2, StoryCase, "Change the reel", "Roll it.", false, true, 0); }
        }

        IEnumerator BrightCrane()
        {
            var at = Known("Chinese Theatre") + new Vector3(4, 0, 6); yield return Visit(Crane, at, "clapper-board", "Crane's outside, listening to them", "Chinese Theatre");
            yield return Say((Crane, "They're laughing. Do you hear that? I didn't put a laugh there."), (Me, Picked("reel takes") ? "It's your voice they like. You give good notes." : "They've got to the letter C."), (Crane, "I gave you the one thing everybody in this city would kill for. You handed it back."));
            yield return Choose("Silas Crane", "\"Tell me. What did it feel like? Being seen?\"", ("Like being hunted", "eyes", "The truth"), ("I got used to it", "crown", "Let him wonder"), ("Ask Theo", "busts-in-silhouette", "He did most of it"));
            if (chose == 0) { Pick_("seen hunted", "seen crown", "seen theo"); yield return Tell(Crane, "Yes. Now you know why I live up high.", On(Crane)); } else if (chose == 1) { Pick_("seen crown", "seen hunted", "seen theo"); yield return Tell(Crane, "Be careful with that. I got used to it, too.", On(Crane)); } else { Pick_("seen theo", "seen hunted", "seen crown"); yield return Tell(Crane, "Ha. He was better in the second take.", On(Crane)); }
            yield return Tell(Crane, "You read the flight book, of course. Then you know I'm not staying for the end.", On(Crane)); CloseScene(); var a = On(Crane); if (a != null) storyWalk.Add(Stroll(a, Spot(at + new Vector3(10, 0, 26), 0.5f), 1.6f)); yield return Hold_(3);
        }

        IEnumerator BrightRun() => Getaway(Roxy, Known("Chinese Theatre"), Known("Grand Avenue Concert Hall"), "Grand Avenue", 4, "Get away from the theater with Roxy", "They're cheering! They're actually cheering! DRIVE!", new[] { "They want your autograph. The real one's, this time.", "He took off from the roof. I saw the lights. North, over the hills.", "So what's at Dry Lake?" });

        IEnumerator BrightEnd()
        {
            Goal("cityscape", "Look at that"); yield return Hold_(1.5f); while (InFight || Hud.Busy) yield return null;
            yield return Phone(Hale, (Hale, "Two judges resigned before the credits. My captain's not answering his phone. I've never had such a nice evening."), (Me, "He's flying his money out of the desert."), (Hale, "I ran that plane. It doesn't exist. No number, no owner, no airfield. Whatever's at Dry Lake, somebody has gone to a lot of trouble to not draw it on a map."));
            Pick_("act three"); var c = Known("Library Tower"); yield return ActEnd("BRIGHT LIGHTS", "Act 3 complete   ·   Next, Dry Lake", c + new Vector3(-150, 95, -210), c + new Vector3(20, 60, 0));
        }
    }
}
