using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Act 1, "The Fall", in the cities you already know. Missions one to three: a man makes an offer, a tape that lies,
    /// and who it was that opened the door for him.
    public partial class Life
    {
        Mission[] FallMissions() => new[]
        {
            new Mission { Name = "The Offer", Art = "handshake", Par = 420, MedalArt = "smiling-face-with-sunglasses", Medal = "Nobody shot", From = Nico, Call = OfferCall, Parts = new Func<IEnumerator>[] { OfferMeet, OfferRun, OfferAfter }, At = () => Town.HaldenStand,
                Text = "Boss, pick up. There's a man at Halden Tower asking for you by name. He asked for the dog, too." },
            new Mission { Name = "Blood on Paper", Art = "video-camera", Par = 480, MedalArt = "eyes", Medal = "Never seen", From = Nico, Call = PaperCall, Parts = new Func<IEnumerator>[] { PaperYard, PaperTape }, At = () => PortYard,
                Text = "I found where the port keeps its camera footage. Call me before somebody else gets there." },
            new Mission { Name = "Right Hand", Art = "busts-in-silhouette", Par = 540, MedalArt = "detective", Medal = "Never noticed", From = OldVic, Call = HandCall, Parts = new Func<IEnumerator>[] { HandWait, HandTail, HandListen, HandCaught }, At = () => Town.ClubStand,
                Text = "It's Vic. Don't text me back, don't say my name. Call." },
            new Mission { Name = "Lights Out", Art = "light-bulb", Par = 420, MedalArt = "stethoscope", Medal = "Vic barely hurt", From = OldVic, Call = LightsCall, Parts = new Func<IEnumerator>[] { LightsHold, LightsAfter }, At = () => VicAt, When = () => NightOut((int)Save.minute),
                Text = "They cut the power to the shed. There's a van. There's another van. Where are you?" },
            new Mission { Name = "Block by Block", Art = "crossed-flags", Par = 900, MedalArt = "open-book", Medal = "Clean hands", From = OldVic, Call = BlockCall, Parts = new Func<IEnumerator>[] { BlockCorners, BlockAfter }, At = () => new Vector3(410, 0, -112),
                Text = "Three of our corners changed flags this morning. Nico walked them in. Call me." },
            new Mission { Name = "Hale's Wall", Art = "round-pushpin", Par = 600, MedalArt = "automobile", Medal = "Car in one piece", From = Hale, Call = WallCall, Parts = new Func<IEnumerator>[] { WallPark, WallAmbush, WallDrive, WallBoard }, At = () => HaleBench,
                Text = "This is Hale. I'm off duty for one hour. Maple Park. Come alone." },
            new Mission { Name = "Old Friends", Art = "racing-car", Par = 480, MedalArt = "saluting-face", Medal = "No shots fired", From = OldVic, Call = FriendsCall, Parts = new Func<IEnumerator>[] { FriendsChase, FriendsTalk }, At = () => new Vector3(590, 0, -206),
                Text = "Found him. Nico's sitting in that red car like nothing happened. Call me." },
            new Mission { Name = "Westbound", Art = "motorway", Par = 540, MedalArt = "stethoscope", Medal = "Above half health", From = Josie, Call = WestCall, Parts = new Func<IEnumerator>[] { WestChase, WestTunnel }, At = () => WestStart,
                Text = "You don't know me. I keep Silas Crane's books. He's taking me west tonight. Please pick up." },
        };

        // ---------- 1. The Offer ----------

        IEnumerator OfferCall()
        {
            yield return Tell(Nico, "Boss. You near a window? Whole town's talking about you.");
            yield return Tell(Nico, "There's a man at Halden Tower. Silas Crane. Flew in this morning just to shake your hand.");
            yield return Tell(Nico, "He says bring Mochi. Asked for the dog by name. Weird, right?");
        }

        IEnumerator OfferMeet()
        {
            var door = Town.HaldenStand; Goal("handshake", "Meet Silas Crane at Halden Tower", door, "Halden Tower"); int shots = Tale.fails;
            while (Flat(MePos - door).magnitude > 110) yield return null;
            var at = Spot(door + new Vector3(0, 0, -2.4f), 0.8f); var crane = Cast(Crane, at, 180); var a = Thug(Spot(at + new Vector3(-2.6f, 0, 1.0f)), 180, 0); var b = Thug(Spot(at + new Vector3(2.6f, 0, 1.0f)), 180, 1); var nico = Cast(Nico, Spot(at + new Vector3(1.9f, 0, -1.4f)), 270);
            var c = Curb(door + new Vector3(0, 0, -14)); var ride = StoryCar("bl-luxe", "#141519", c.at, c.yaw);
            Mark(Spot(at + new Vector3(-6, 0, -5), 0.8f), Yaw(at + new Vector3(-6, 0, -5), at)); yield return GetTo(at, 6, true);
            Mochi.GoOutside(Spot(You.transform.position + new Vector3(1.2f, 0, -0.6f), 0.3f)); yield return Meet(crane, nico, a, b);
            yield return Tell(Crane, "There you are. I told my driver you'd walk up like you own the place.", crane);
            yield return Tell(Crane, "And in most of this town, you do. Homes. Shops. A garage full of cars nobody else can afford.", crane);
            yield return Tell(Crane, "I'd like to buy it. All of it. Every door with your name on it.", crane);
            yield return Choose("Silas Crane", "\"Every door with your name on it. Name your price.\"", ("Not for sale", "locked", "None of it. Not for any number"), ("Name a number", "money-bag", "Let's hear how badly you want it"), ("Say nothing", "smiling-face-with-sunglasses", "Look at him until he blinks"));
            if (chose == 0) { Pick_("no sale", "number", "silence"); yield return Tell(Me, "I built this. It isn't for sale.", You.Look); yield return Tell(Crane, "Good. I'd have thought less of you.", crane); }
            else if (chose == 1) { Pick_("number", "no sale", "silence"); yield return Tell(Me, "Everything has a number. You couldn't pay mine.", You.Look); yield return Tell(Crane, "No. I couldn't. That's what makes you interesting.", crane); }
            else { Pick_("silence", "no sale", "number"); yield return Hold_(1.6f); yield return Tell(Crane, "Quiet. I like quiet. Quiet people have something to lose.", crane); }
            Sfx("dog_growl", 0.7f); var dog = Mochi.transform.position; EyeFrom(dog + Flat(crane.transform.position - dog).normalized * 1.5f + Vector3.up * 0.5f, dog + Vector3.up * 0.35f, 40); yield return Hold_(1.3f);
            yield return Tell(Crane, "Hello, Mochi. Smart dog.", crane);
            yield return Tell(Crane, "I learned something a long time ago. You can't hurt somebody like you with money. So I never touch the money.", crane);
            yield return Tell(Crane, "I touch everything else. Nico, see them out, would you?", crane);
            yield return Tell(Nico, "I never told him my name.", nico); CloseScene();
            // He goes to his car and leaves.
            Goal("eyes", "Watch him go"); var side = Spot(ride.transform.position + ride.transform.right * 1.8f, 0.3f); var w1 = Stroll(crane, side, 1.6f); float until = Time.time + 9; storyWalk.Add(w1); storyWalk.Add(Stroll(a, Spot(side + new Vector3(0.9f, 0, 0.6f), 0.2f), 1.6f)); storyWalk.Add(Stroll(b, Spot(side + new Vector3(-1.1f, 0, 0.7f), 0.2f), 1.6f));
            while (Time.time < until && (crane.transform.position - side).sqrMagnitude > 0.6f) yield return null; Sfx("car_door", 0.6f); crane.gameObject.SetActive(false); a.gameObject.SetActive(false); b.gameObject.SetActive(false);
            DriveTo(ride, new Vector3(410, 0, -200), 13); yield return Hold_(3.5f);
        }

        IEnumerator OfferRun()
        {
            yield return Phone(Hale, (Hale, "This is Detective Ruth Hale, Maple Police. No, not the Hale you pay."), (Hale, "There's a dead man at The Port. Your car is on the camera. So is your jacket."), (Me, "I've been standing in front of Halden Tower all day."), (Hale, "Then it'll be easy to explain. My cars are two blocks from you. Don't run."));
            int kills = foes.FindAll(f => f.Team == 1 && f.Down).Count; Save.wanted = Mathf.Max(Save.wanted, 2); lostFor = 0; copClock = 6; cruiserClock = 3; Goal("police-car-light", "Lose the police"); float at = Time.time;
            while (Save.wanted > 0 || Time.time - at < 4) { if (Save.wanted > 0) GoalBar(Mathf.Clamp01(lostFor / LoseTime), Hud.Mint); if (foes.Exists(f => f.Team == 1 && f.Down)) Tale.style = false; yield return null; }
            GoalBar(-1, default);
        }

        IEnumerator OfferAfter()
        {
            Goal("mobile-phone", "Catch your breath"); yield return Hold_(2);
            yield return Phone(Nico, (Nico, "Tell me you're clear. Good. Listen to me."), (Nico, "Somebody wore your jacket and drove your car, and the port's got it on tape."), (Me, "That tape is a lie."), (Nico, "Then we'd better get to it before Hale does. Give me a little while. I'll find it."));
            Notify("crane1", "Silas Crane", Picked("number") ? "You should have named one. S.C." : "I did ask nicely. S.C.", null, null, 6);
        }

        /// People walking off while something else goes on.
        readonly List<IEnumerator> storyWalk = new List<IEnumerator>();
        void WalkersTick() { for (int i = storyWalk.Count - 1; i >= 0; i--) if (!storyWalk[i].MoveNext()) storyWalk.RemoveAt(i); }

        // ---------- 2. Blood on Paper ----------

        Vector3? yard; Vector3 PortYard => yard ??= Spot(new Vector3(1060, 0, -296), 2.2f, false);

        IEnumerator PaperCall()
        {
            yield return Tell(Nico, "Found it. The port's cameras all write to one box, out in the yard. No copies.");
            yield return Tell(Nico, "Crane's people are already there. Five of them, waiting on somebody to wipe it.");
            yield return Tell(Nico, "There's a fuse box on the edge of the yard. Pull it and they'll go look. Or don't, and be loud. Your call.");
        }

        IEnumerator PaperYard()
        {
            var at = PortYard; Goal("video-camera", "Get the tape at The Port", at, "The Port"); while (Flat(MePos - at).magnitude > 95) yield return null;
            var box = Recorder(at); var fuseAt = Spot(at + new Vector3(17, 0, 7), 0.8f); var fuse = FuseBox(fuseAt, Yaw(fuseAt, at) + 180);
            var way = Flat(MePos - at).normalized; Mark(Spot(at + way * 46, 1), Yaw(at + way * 46, at)); int[] guns = { 5, 6, 5, 6, 5 };
            for (int i = 0; i < 5; i++) Bad(at + Quaternion.Euler(0, i * 72 + 20, 0) * Vector3.forward * (i < 2 ? 3.4f : 8.5f), guns[i], 62, true, "Crane's man", at);
            bool got = false, pulled = false, loud = false;
            var take = StoryReachable(box, "tape", "Port cameras", at + Quaternion.Euler(0, box.transform.eulerAngles.y, 0) * Vector3.forward * 0.95f, box.transform.eulerAngles.y + 180); take.Add(new Act { Name = "Take the tape", Minutes = 2, Anim = "pickup", Loop = false, Line = "Got you.", Blocked = s => foes.Exists(f => f.Story && f.Active && !f.Calm && Flat(f.Pos - at).magnitude < 34) ? "Not while they're shooting" : null, OnDone = l => got = true });
            StoryReachable(fuse, "fuse", "Fuse box", fuseAt + fuse.transform.forward * 0.85f, fuse.transform.eulerAngles.y + 180).Add(new Act { Name = "Pull the fuse", Minutes = 1, Anim = "pickup", Loop = false, Blocked = s => pulled ? "It's already out" : null, OnDone = l => { pulled = true; Sfx("bang_flash", 0.35f); Bullets.Burst(fuseAt + Vector3.up * 1.4f, fuse.transform.forward, Vector3.up, Bullets.Kind.Metal, 2); Noise(fuseAt, 70, 3); Hud.Say("There goes the light. Here they come.", Hud.Gold, 2.2f); } });
            Goal("video-camera", "Take the tape. They haven't seen you", at, "The camera box");
            while (!got) { if (!loud && StoryLoud) { loud = true; Tale.style = false; Goal("crossed-swords", "They know you're here. Get the tape", at, "The camera box"); } yield return null; }
            Sfx("lock_open", 0.6f); Goal("running-shoe", "Get clear of the yard");
            while (Flat(MePos - at).magnitude < 52) { GoalBar(Mathf.Clamp01(Flat(MePos - at).magnitude / 52), Hud.Mint); yield return null; }
        }

        IEnumerator PaperTape()
        {
            GoalBar(-1, default); Goal("television", "Play the tape"); yield return Hold_(1.2f); while (InFight || Hud.Busy) yield return null;
            // The yard as the camera saw it: somebody in your jacket, and a car you know.
            foreach (var g in storyOld) Drop(g); storyOld.Clear(); var at = Flat(MePos - PortYard).magnitude < 160 ? PortYard : Spot(MePos, 2.5f); var me = You.Look; OpenScene(); You.Look.gameObject.SetActive(false); TapeLook("PORT YARD 4");
            var car = StoryCar("bl-sprint", "#A3202B", Spot(at + new Vector3(5, 0, 2), 2.2f), 200); var fake = Mine_(Avatar.Spawn(Town.transform, me.Model, me.Skin, me.Hair, me.Top, me.Bottom, "Somebody in your jacket")); fake.transform.position = Spot(at + new Vector3(-6, 0, -1), 0.4f); fake.Play("idle", true, true);
            var body = Thug(Spot(at + new Vector3(-7.4f, 0, -0.4f), 0.3f), 40, 3); body.Freeze("death"); var eye = at + new Vector3(-1, 6.2f, -9.5f); EyeFrom(eye, at + new Vector3(-2.5f, 0.6f, 0), 46);
            storyWalk.Add(Stroll(fake, car.transform.position - car.transform.forward * 0.5f + car.transform.right * -1.7f, 1.35f));
            yield return Tell(Me, "That's my jacket. That's how I walk, almost."); yield return Tell(Me, "It isn't me.");
            var nico = Cast(Nico, car.transform.position + car.transform.right * 1.7f, car.transform.eulerAngles.y - 90); EyeFrom(eye + new Vector3(2.4f, -2.2f, 3), car.transform.position + Vector3.up, 24); yield return Hold_(1.4f);
            yield return Tell(Me, "Red Sprint. Dent in the door. I was there when that dent happened."); yield return Tell(Me, "Nico."); me.gameObject.SetActive(true); CloseScene();
            yield return Choose("The tape", "It shows a stranger in your jacket getting into Nico's car.", ("Send Hale a copy", "police-officer", "Let her see it for herself"), ("Keep it to yourself", "locked", "Find out what Nico's doing first"));
            if (chose == 0) { Pick_("sent tape", "kept tape"); Notify("hale1", "Det. Ruth Hale", "Got your tape. It clears nobody yet. But I'm looking at it.", null, null, 6); } else { Pick_("kept tape", "sent tape"); yield return Tell(Me, "Not a word to anybody. Not yet."); }
        }

        GameObject Prop(string name, Vector3 at, float yaw) { var g = new GameObject(name); g.transform.SetParent(Town.transform, false); g.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); storyThings.Add(g); return g; }

        /// The recorder: a steel cabinet with its door open, a screen, tapes and blinking lights.
        GameObject Recorder(Vector3 at)
        {
            var g = Prop("Camera recorder", at, 0); var t = g.transform; var steel = Shapes.Mat(Shapes.Hex("#59636B"), 0.55f); var dark = Shapes.Mat(Shapes.Hex("#17191D"), 0.4f);
            Shapes.RoundedBox(t, new Vector3(0, 0.78f, -0.02f), new Vector3(0.86f, 1.5f, 0.5f), steel, "Cabinet", false, 0.03f); Shapes.Box(t, new Vector3(0, 0.02f, 0), new Vector3(0.96f, 0.05f, 0.6f), dark, "Foot"); Shapes.Box(t, new Vector3(0, 1.17f, 0.24f), new Vector3(0.62f, 0.4f, 0.03f), Shapes.Glow(Shapes.Hex("#4C7F78")), "Screen"); Shapes.Box(t, new Vector3(0, 0.6f, 0.24f), new Vector3(0.7f, 0.5f, 0.02f), dark, "Rack");
            for (int i = 0; i < 5; i++) { Shapes.Box(t, new Vector3(0, 0.42f + i * 0.09f, 0.255f), new Vector3(0.62f, 0.012f, 0.012f), steel, "Slot"); Shapes.Ball(t, new Vector3(0.28f, 0.45f + i * 0.09f, 0.262f), 0.02f, Shapes.Glow(Shapes.Hex(i % 2 == 0 ? "#FF4B3A" : "#4BE38A")), "Light"); }
            var door = Shapes.Box(t, new Vector3(0.62f, 0.78f, 0.36f), new Vector3(0.5f, 1.4f, 0.03f), steel, "Door"); door.transform.localRotation = Quaternion.Euler(0, -68, 0); for (int i = 0; i < 4; i++) { var a = new Vector3(-0.3f + i * 0.2f, 1.53f, -0.1f); Shapes.Cylinder(t, a, new Vector3(0.03f, 0.05f, 0.03f), dark, "Cable"); }
            return g;
        }

        GameObject FuseBox(Vector3 at, float yaw)
        {
            var g = Prop("Fuse box", at, yaw); var t = g.transform; var steel = Shapes.Mat(Shapes.Hex("#7C8791"), 0.5f); var post = Shapes.Mat(Shapes.Hex("#33383E"), 0.4f);
            foreach (int e in new[] { -1, 1 }) Shapes.Box(t, new Vector3(e * 0.26f, 0.62f, 0), new Vector3(0.06f, 1.24f, 0.06f), post, "Post"); Shapes.RoundedBox(t, new Vector3(0, 1.25f, 0.03f), new Vector3(0.66f, 0.82f, 0.22f), steel, "Box", false, 0.02f); Shapes.Box(t, new Vector3(0, 1.32f, 0.146f), new Vector3(0.2f, 0.2f, 0.01f), Shapes.Mat(Shapes.Hex("#F2C230"), 0.3f), "Warning"); Shapes.Box(t, new Vector3(0.24f, 1.2f, 0.17f), new Vector3(0.05f, 0.22f, 0.06f), Shapes.Mat(Shapes.Hex("#C2362F"), 0.4f), "Handle"); Shapes.Cylinder(t, new Vector3(0.2f, 0.42f, 0.03f), new Vector3(0.05f, 0.42f, 0.05f), post, "Pipe");
            return g;
        }

        Thing StoryReachable(GameObject g, string id, string title, Vector3 stand, float face)
        {
            var t = g.AddComponent<Thing>(); t.Id = "story-" + id; t.Title = title; t.Stand = Footing(stand); t.Face = face; t.Touch = g.transform.position + Vector3.up * 1.1f; var b = g.AddComponent<BoxCollider>(); b.center = new Vector3(0, 0.85f, 0); b.size = new Vector3(1.1f, 1.7f, 0.9f); return t;
        }

        // ---------- 3. Right Hand ----------

        IEnumerator HandCall()
        {
            yield return Tell(OldVic, "It's Vic. Don't say my name out loud.");
            yield return Tell(OldVic, "Your boy Nico's been meeting somebody. Same time every night. Always after he leaves you.");
            yield return Tell(OldVic, "He's at Club Nova now. Red Sprint out front. Bring a car, stay back, and see where he goes.");
        }

        readonly Vector3 meetAt = new Vector3(262, 0, -132); Vector3? den; Vector3 Den => den ??= Spot(meetAt, 1.6f, false);

        Car NicoCar(Vector3 near, out float yaw) { var c = Curb(near); yaw = c.yaw; return StoryCar("bl-sprint", "#A3202B", c.at, c.yaw); }

        IEnumerator HandWait()
        {
            var door = Town.ClubStand; Goal("busts-in-silhouette", "Wait near Club Nova in a car", door, "Club Nova"); while (Flat(MePos - door).magnitude > 130) yield return null;
            var car = NicoCar(door, out _); float told = 0;
            while (!InCar || Flat(MePos - car.transform.position).magnitude > 75) { if (!InCar && Flat(MePos - door).magnitude < 60 && Time.time > told) { told = Time.time + 14; GoalText("Get in a car. He'll be driving"); } yield return null; }
            ClearWaypoint(false, true); Goal("eyes", "Wait for Nico"); yield return Hold_(2); var nico = Cast(Nico, Spot(door, 0.4f), Yaw(door, car.transform.position)); yield return Stroll(nico, car.transform.position - car.transform.right * 1.5f, 1.6f); Sfx("car_door", 0.4f); nico.gameObject.SetActive(false); yield return Hold_(0.8f);
            storyCarAt = car.transform.position; storyCarYaw = car.transform.eulerAngles.y;
        }

        Vector3 storyCarAt; float storyCarYaw;

        IEnumerator HandTail()
        {
            // Back at the checkpoint, or on from the wait: the car is where he got in.
            if (storyCarAt == default) { var c = Curb(Town.ClubStand); storyCarAt = c.at; storyCarYaw = c.yaw; }
            foreach (var g in storyOld) if (g != null && g.TryGetComponent<Car>(out _)) { Drop(g); break; }
            var car = StoryCar("bl-sprint", "#A3202B", storyCarAt, storyCarYaw); { var back = Curb(storyCarAt - car.transform.forward * 34); if (InCar) Mark(back.at, back.yaw, true); else Mark(back.at, back.yaw, true); }
            var w = DriveTo(car, Den, 12.5f); Goal("eyes", "Follow Nico. Not too close"); float seen = 0, lost = 0, far = 0; bool warned = false;
            while (!w.There)
            {
                float d = Flat(car.transform.position - MePos).magnitude, dt = Time.deltaTime; bool near = d < 15 && w.S > 40;
                seen = Mathf.Clamp01(seen + dt * (near ? Mathf.Lerp(0.42f, 0.12f, d / 15) : -0.07f)); lost = d > 125 ? lost + dt : Mathf.Max(0, lost - dt * 2); far = Mathf.InverseLerp(60, 125, d); w.Top = d > 85 ? 8.5f : 12.5f;
                if (seen > 0.45f) Tale.style = false; if (seen >= 1) { StoryFail("Nico saw you behind him"); yield return null; } if (lost > 7) { StoryFail("You lost him"); yield return null; }
                if (Save.wanted > 0 && d < 60) { StoryFail("The sirens gave you away"); yield return null; }
                if (near && !warned) { warned = true; GoalText("Too close. Drop back"); } else if (far > 0.35f && !warned) { warned = true; GoalText("He's getting away"); } else if (!near && far < 0.2f && warned) { warned = false; GoalText("Follow Nico. Not too close"); }
                GoalBar(seen > 0.02f ? seen : far, seen > 0.02f ? Hud.Coral : Hud.Gold); yield return null;
            }
            storyCarAt = car.transform.position; storyCarYaw = car.transform.eulerAngles.y; GoalBar(-1, default);
        }

        IEnumerator HandListen()
        {
            foreach (var g in storyOld.ToArray()) if (g != null && g.TryGetComponent<Car>(out _)) { Drop(g); storyOld.Remove(g); }
            if (Flat(storyCarAt - Den).magnitude > 60) { var c = Curb(Den); storyCarAt = c.at; storyCarYaw = c.yaw; } StoryCar("bl-sprint", "#A3202B", storyCarAt, storyCarYaw);
            var at = Den; var nico = Cast(Nico, Spot(at, 0.4f), 0); var dray = Cast(Dray, Spot(at + new Vector3(1.5f, 0, 0.3f), 0.3f), 0); Turn(nico, dray.transform.position); Turn(dray, nico.transform.position); var look = Thug(Spot(at + new Vector3(5.5f, 0, 5), 0.4f), 200, 1); var from = Flat(MePos - at); from = from.magnitude < 5 ? Vector3.back : from.normalized; Mark(Spot(at + from * 34, 0.8f), Yaw(at + from * 34, at));
            Goal("eyes", "Get close enough to hear them. Stay out of sight", at, "Nico");
            var lines = new (Who who, Avatar a, string line)[] { (Dray, dray, "The tape's gone. Mr. Crane wants to know who else knew about the box."), (Nico, nico, "I told you where it was. Not my fault your people are slow."), (Dray, dray, "And the jacket?"), (Nico, nico, "Took it right off the hook at the house. The dog watched me do it."), (Dray, dray, "He wants the corners next. All three."), (Nico, nico, "They trust me. I'll open the door myself.") };
            float seen = 0, faceAt = 0; int n = 0; float left = 0, heard = 0, all = 0; foreach (var l in lines) all += LineTime(l.line); bool speaking = false;
            while (n < lines.Length || left > 0)
            {
                float dt = Time.deltaTime, d = Flat(MePos - at).magnitude; bool ear = d < 17 && !InCar;
                if (left > 0) { if (ear) { left -= dt; heard += dt; } else if (d > 21) left = Mathf.Max(left, 0.4f); } else if (ear && n < lines.Length) { var l = lines[n++]; left = LineTime(l.line); speaking = true; Voice.Say(l.line, l.who.Her, l.who.Voice, l.who.Pitch, l.who.Rate, 0.85f, true); var t = l.a.transform; Hud.Reply(() => t != null ? t.position + Vector3.up * 2.1f : at, l.line, left); Gesturing(l.a, true); foreach (var o in new[] { nico, dray }) if (o != l.a) Gesturing(o, false); }
                float s = 0; foreach (var a in new[] { nico, dray, look }) { if (a.Limp || Scared.On(a)) { StoryFail("You were supposed to listen"); yield return null; } s = Mathf.Max(s, Notices(a.transform.position, a.transform.forward, MePos, a == look ? 20 : 14)); }
                if (d < 3.2f) s = Mathf.Max(s, 1.5f); seen = Mathf.Clamp01(seen + dt * (s > 0 ? s * 0.55f : -0.2f)); if (seen > 0.5f) Tale.style = false; if (seen >= 1) { StoryFail("They saw you"); yield return null; }
                if (Time.time > faceAt) { faceAt = Time.time + 4.5f; lookTurn = UnityEngine.Random.Range(0, 360f); } look.transform.rotation = Quaternion.RotateTowards(look.transform.rotation, Quaternion.Euler(0, lookTurn, 0), dt * 60);
                GoalBar(seen > 0.08f ? seen : heard / all, seen > 0.08f ? Hud.Coral : Hud.Mint); if (speaking) { speaking = false; GoalText("Listen. Stay out of sight"); } yield return null;
            }
            GoalBar(-1, default); Gesturing(nico, false); Gesturing(dray, false);
        }

        float lookTurn;

        IEnumerator HandCaught()
        {
            Goal("mobile-phone", "Your phone"); yield return Phone(Crane, (Crane, "You should have sold."), (Me, "You got to Nico."), (Crane, "I got to Nico a year ago. I only came to town when I had the rest."), (Crane, "You're a good listener. Turn around."));
            var me = MePos; float back = InCar ? MyCar.transform.eulerAngles.y : You.transform.eulerAngles.y; for (int i = 0; i < 3; i++) Bad(me + Quaternion.Euler(0, back + 150 + i * 30, 0) * Vector3.forward * (14 + i * 2), i == 1 ? 6 : 5, 66, false);
            Buzz(); yield return Clear_("crossed-swords", "Deal with Crane's men."); Goal("mobile-phone", "It was Nico all along"); yield return Tell(Me, "He took it off the hook in my own house. And Mochi knew."); storyCarAt = default;
        }
    }
}
