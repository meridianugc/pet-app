using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// What goes wrong up there, and what you do about it. Most flights nothing does. When something does, what's really the
    /// matter is decided then and there and nobody tells you: you get what people say and what you can see. Turn back, push on,
    /// or leave the seat and handle it. Then you live with it.
    public partial class Life
    {
        class Mishap { public string Key, Icon = "warning"; public bool Dead; public float T; public Vector3? At; public Avatar Who; public Sitter Seat; public string Say; public Action Do; public Action<float> Tick; public readonly List<GameObject> Things = new List<GameObject>(); }
        Mishap Trouble; readonly List<string> hadLately = new List<string>(); int calmTrips = 1;
        /// Test tours name what happens next, and what's really the matter.
        string troubleSet; int troubleTruth = -1;
        static float Luck() => UnityEngine.Random.value;
        int Truth(int n) => troubleTruth >= 0 ? troubleTruth % n : UnityEngine.Random.Range(0, n);

        /// When on this stretch something comes up, or -1. The longer it's been quiet the likelier, but it's never due.
        float TroubleDue()
        {
            if (troubleSet != null) return 3; if (Shooting) return -1; if (Luck() > Mathf.Min(0.55f, 0.2f + calmTrips * 0.07f) + (FitNow?.Risk ?? 0) * 0.8f) { calmTrips++; return -1; } calmTrips = 0; return UnityEngine.Random.Range(6f, 34f);
        }

        void TroubleNow()
        {
            var t = trip; if (t == null || flight == null || aloft == null) return; bool cabin = !flight.S.SitOnly && flightCabin != null && flightCabin.CanWalk, big = Airline.Seats(flight.S) >= 20, many = t.People > 3; var all = new List<(string key, float often, Action go)>(); void Can(string key, bool ok, float often, Action go) { if (ok && !hadLately.Contains(key) || troubleSet == key) all.Add((key, often, go)); }
            Can("collapse", cabin && many, 1, Collapse); Can("engine", true, 1, EngineQuits); Can("gun", cabin && big, 0.55f, Gunman); Can("smoke", cabin, 0.8f, Smoke); Can("pressure", flight.S.Power != AirSpec.Drive.Nose, 0.7f, Pressure); Can("storm", true, 1.1f, StormAhead); Can("baby", cabin && big, 0.6f, Baby); Can("fight", cabin && big, 0.9f, Fight); Can("fuel", true, 0.8f, FuelGoes); Can("dog", cabin && many, 0.6f, DogLoose); Can("stowaway", cabin && big, 0.5f, Stowaway); Can("fish", big, 0.6f, BadFish); Can("note", cabin && big, 0.5f, Note); Can("ice", true, Air.Month() >= 11 || Air.Month() <= 3 ? 1.2f : 0.3f, Ice); Can("jets", big, 0.45f, Jets); Can("lamp", FitNow != null && FitNow.Risk > 0.01f && FitNow.light < 0, (FitNow?.Risk ?? 0) * 22, Lamp); Can("nice", many, 1.6f, SomethingNice);
            if (all.Count == 0) { hadLately.Clear(); return; } float sum = 0; foreach (var a in all) sum += a.often; float r = Luck() * sum; var pick = all[all.Count - 1]; foreach (var a in all) { r -= a.often; if (r <= 0) { pick = a; break; } } if (troubleSet != null) { var set = all.Find(a => a.key == troubleSet); if (set.key != null) pick = set; troubleSet = null; }
            hadLately.Add(pick.key); if (hadLately.Count > 7) hadLately.RemoveAt(0); Trouble = new Mishap { Key = pick.key }; tripSkip?.gameObject.SetActive(false); pick.go();
        }

        /// A question with no way out of it but an answer.
        void Choice(string from, string icon, string text, params (string label, string sub, string icon, Action pick)[] ways)
        {
            var items = new List<RadialDial.Item>(); foreach (var w in ways) { var way = w; if (w.label != null) items.Add(new RadialDial.Item { Label = w.label, Sub = w.sub, Icon = w.icon, Pick = () => way.pick() }); } Haptics.Hit(0.4f); Hud.OpenDial(from, items, new RadialDial.Options { Icon = icon, Text = text, MustPick = true, Confirm = true });
        }

        /// Over, one way or the other. rate: what they'll say about it.
        void Settled(string say, float rate, Color? color = null, float fame = 0)
        {
            var m = Trouble; Trouble = null; airRough = 0; if (m != null) { foreach (var g in m.Things) if (g != null) Destroy(g); if (m.Who != null) Destroy(m.Who.gameObject); if (m.Seat != null) m.Seat.Hidden = false; } CabinPin(null); if (trip != null) { trip.T.rate += rate; trip.Mood = Mathf.Clamp01(trip.Mood + rate * 0.5f); } if (fame != 0) Air.A.fame = Mathf.Clamp(Air.A.fame + fame, 0, 10); if (!string.IsNullOrEmpty(say)) { Hud.Say(say, color ?? (rate >= 0 ? Hud.Mint : Hud.Gold), 5.5f); if (Mathf.Abs(rate) >= 0.25f) Air.News(say); } offerScan = 0;
        }

        /// Home again, now. good: nobody will hold it against you.
        void TurnBack(bool good)
        {
            var c = aloft; var t = trip; if (c == null || t == null) return; if (!t.Back) { t.Free = good; c.Over = () => ComeDown(t.R.from); } if (t.Crew) { t.Crew = false; Hud.Say("You've got the best hands on board. They want you up front.", Hud.Gold, 4); } c.T = Mathf.Max(c.T, c.Long - 5); c.Built = true;
        }

        void Late(int minutes) { if (trip != null) { trip.T.late += minutes; trip.T.rate -= minutes * 0.005f; } if (aloft != null) aloft.Long += Mathf.Min(14, minutes * 0.3f); }

        /// Leave the seat to whoever sits beside you and go back there.
        void GoBack(string say) { if (inCabin == null) WalkCabin(); else if (inCabin.Pit || inCabin.Seat != null) GetUp(); if (say != null) Hud.Say(say, Hud.Mint, 4); }

        /// Something to do at a spot in the cabin: walk up to it and the big button does it.
        void DoAt(Vector3 at, string say, string icon, Action act) { var m = Trouble; if (m == null) return; m.At = at; m.Say = say; m.Icon = icon; m.Do = act; offerScan = 0; CabinPin(icon); }

        /// Nobody walks through somebody standing in the aisle: you stop an arm's length off, and can always back away.
        Vector3 RoundThem(Vector3 was, Vector3 to)
        {
            var m = Trouble; if (m == null) return to; if (m.Who != null && InTheWay(m.Who.transform, was, to)) return was; foreach (var g in m.Things) if (g != null && g.TryGetComponent<Avatar>(out _) && InTheWay(g.transform, was, to)) return was; return to;
        }
        static bool InTheWay(Transform who, Vector3 was, Vector3 to)
        {
            if (!who.gameObject.activeSelf || (who.localRotation * Vector3.up).y < 0.5f) return false; var a = who.localPosition - was; var b = who.localPosition - to; if (Mathf.Abs(b.y) > 1.2f) return false; a.y = b.y = 0; return b.sqrMagnitude < 0.64f && b.sqrMagnitude < a.sqrMagnitude;
        }

        MainAct TroubleAct(CabinVisit o)
        {
            var m = Trouble; if (m == null || m.At == null || o.Pit || o.Seat != null) return null; var d = m.At.Value - o.Me; if (Mathf.Abs(d.y) > 1.2f || new Vector2(d.x, d.z).magnitude > 1.7f) return null; return new MainAct { Say = m.Say, Icon = m.Icon, Tap = () => { var act = m.Do; m.At = null; m.Do = null; CabinPin(null); act?.Invoke(); } };
        }

        void TroubleTick(float dt)
        {
            FlyButtonsTick(); var m = Trouble; if (m == null) { Birds(dt); return; } m.T += dt; m.Tick?.Invoke(dt); if (cabinPin != null) { bool show = inCabin != null && m.At != null && !Hud.Busy; On(cabinPin.gameObject, show); if (show) { var c = inCabin.C.T; var v = Rig.Cam.WorldToViewportPoint(inCabin.Ship.transform.TransformPoint(m.At.Value + Vector3.up * 1.25f)); var root = (RectTransform)cabinPin.parent; float w = root.rect.width, h = root.rect.height; var p = new Vector2((v.x - 0.5f) * w, (v.y - 0.5f) * h); if (v.z < 0) p = -p * 9; float k = PocketPet.Num.Max(Mathf.Abs(p.x) / (w * 0.5f - 90), Mathf.Abs(p.y) / (h * 0.5f - 120), 1); cabinPin.anchoredPosition = p / k; } }
        }
        RectTransform cabinPin; void CabinPin(string icon) { if (cabinPin != null) Destroy(cabinPin.gameObject); cabinPin = null; if (icon == null) return; var p = Ui.Panel("There", Hud.Safe, Color.white, true); p.type = Image.Type.Simple; p.raycastTarget = false; Ui.Shadow(p, 0.35f, 6); cabinPin = p.rectTransform; var mid = new Vector2(0.5f, 0.5f); Ui.Place(cabinPin, mid, mid, Vector2.zero, new Vector2(74, 74)); Hud.Art(cabinPin, ActIcons.Art(icon), Vector2.zero, 48); }

        /// Somebody in one of the seats, and if nobody's near one of them, somebody anyway.
        Sitter Someone() { if (sitters.Count == 0) FolkSeats(); var can = sitters.FindAll(s => s.Guest == null); return can.Count > 0 ? can[UnityEngine.Random.Range(0, can.Count)] : sitters.Count > 0 ? sitters[0] : null; }
        AirCabin CabinNow => inCabin != null ? inCabin.C : flightCabin;
        /// Out of their seat and into the aisle, standing or on the floor.
        Vector3 InTheAisle(Sitter s, bool down, int turn = 0)
        {
            var c = CabinNow; var at = OnTheAisle(c, s.At.At); if (s.Who != null) { Destroy(s.Who.gameObject); s.Who = null; sitUp--; } s.Hidden = true; Trouble.Seat = s; var a = Trouble.Who = SomeBody(c.T, s.Look); a.transform.localPosition = at + (down ? new Vector3(0, 0.12f, -0.8f) : Vector3.zero); a.transform.localRotation = down ? Quaternion.Euler(-90, 0, 0) : Quaternion.Euler(0, turn, 0); if (down) a.Freeze("idle"); else a.Play("idle", false, true); return at;
        }

        // ---------- Somebody's down ----------

        void Collapse()
        {
            var s = Someone(); if (s == null) { Trouble = null; return; } int what = Truth(4); string how = what switch { 0 => Pick("They grabbed their arm and went down. They're gray.", "No pulse that I can find, captain.", "They're not breathing right. They're not breathing."), 1 => Pick("They stood up too fast and folded.", "Down like a towel. Breathing fine, white as paper."), 2 => Pick("They're shaking and sweating, and there's a kit with needles in the bag.", "They were talking nonsense, and then they slid off the seat."), _ => Pick("They can't catch their breath. Keep saying they're dying.", "Hands curled up, crying, says the walls are moving.") }; AirSounds.Chime(); PlayClip(CarSound.Any("thud"), 0.3f); var at = InTheAisle(s, true); int row = s.Look % 24 + 3;
            Choice("Cabin crew", "warning", "\"Captain, somebody's collapsed, row " + row + ". " + how + "\"",
                ("Go back there", "Your co-pilot has the airplane. You've got two hands.", "man-running", () => { GoBack("Row " + row + ". Hurry."); DoAt(at, "Kneel down", "stethoscope", () => Kneel(what)); }),
                ("Ask for a doctor", "Somebody on board might be one. Or might not.", "megaphone", () => { float l = Luck(); if (l < 0.5f) Settled(Pick("A vet in 14C got there first. \"Same parts, less fur.\" They're sitting up.", "An off-duty nurse had them awake in two minutes flat.", "A heart surgeon, of all things. She didn't even put her glass down."), 0.35f, null, 0.05f); else if (l < 0.75f && what != 0) Settled("Nobody answered. The crew did what they could, and it was enough. Just.", -0.05f); else { Hud.Say("Nobody's a doctor. They're looking at the cockpit door.", Hud.Coral, 4); Then(2.5f, () => Choice("Cabin crew", "warning", "\"Captain, I don't think they've got long.\"", ("Go back there", "Now, then.", "man-running", () => { GoBack(null); DoAt(at, "Kneel down", "stethoscope", () => Kneel(what)); }), ("Turn back", "Nearest hospital, as fast as she goes.", "hospital", () => Rushed(what)))); } }),
                ("Turn back", "Nearest hospital. Everybody else is going to be late.", "hospital", () => Rushed(what)),
                ("Keep going", "It's probably nothing.", "right-arrow", () => { if (what == 0) { Settled("They didn't make it. Someone put a blanket over them, and the whole cabin went quiet.", -1.6f, Hud.Coral, -0.3f); } else if (what == 2) Settled("They were in a bad way by the time somebody found the sugar. The papers have it.", -0.9f, Hud.Coral, -0.15f); else Settled(Pick("It passed. The crew sat on the floor with them the whole way.", "They're all right. They're also writing a letter."), -0.2f); }));
        }

        void Rushed(int what) { bool lived = what != 0 || Luck() < 0.6f; TurnBack(true); Settled(lived ? Pick("The ambulance is already at the runway. They'll make it if you don't dawdle.", "They're holding on. Fly it fast and land it soft.") : "They slipped away over the clouds. You did what you could.", lived ? 0.3f : -0.3f, null, lived ? 0.08f : 0); }

        void Kneel(int what)
        {
            string see = what switch { 0 => Pick("No pulse. Their lips are going blue.", "Nothing. Cold hands, no breath."), 1 => Pick("Slow, steady pulse. Eyelids moving.", "They're breathing. Pale, and cold sweat."), 2 => Pick("Shaky, soaked, mumbling. A bracelet with a small blue drop on it.", "A pump on their hip, and it's beeping."), _ => Pick("Fast pulse, fast breath, eyes wide open. They're looking right at you.", "They've got your sleeve and they won't let go.") };
            void Try(int did)
            {
                if (did == 0) { Rhythm(what == 0 ? 14 : 5, 0.56f, 0, "red-heart", "Push on the beat", k => { if (what != 0) { Settled("They woke up while you were breaking their ribs. They were not grateful.", -0.5f); return; } if (k > 0.55f) Settled(Pick("A cough. A breath. Then the whole cabin started breathing again too.", "There it is. There's a pulse. Somebody behind you is crying."), 1.1f, null, 0.35f); else if (k > 0.35f) { TurnBack(true); Settled("Weak, but it's there. Get them on the ground.", 0.4f, Hud.Gold, 0.15f); } else Settled("You kept going until somebody put a hand on your shoulder.", -0.5f, Hud.Coral); }); return; }
                if (did == what) Settled(what == 1 ? Pick("Feet up on a suitcase, a bit of water. \"Did I miss the peanuts?\"", "Color's back. They're embarrassed, and fine.") : what == 2 ? Pick("Two juice boxes from a kid in row 9. Ten minutes later they were telling jokes.", "Sugar did it. They want to know your name.") : Pick("You counted with them. In, four. Out, six. Somewhere around forty they let go of your sleeve.", "You told them what every noise was. All of them. It helped."), 0.75f, null, 0.18f);
                else if (what == 0) Settled("That wasn't it, and by the time you knew, it was too late.", -1.3f, Hud.Coral, -0.2f); else { Late(10); Settled("That didn't help. The crew worked it out in the end.", -0.15f); }
            }
            Choice("Row " + (Trouble?.Seat != null ? Trouble.Seat.Look % 24 + 3 : 9), "stethoscope", see, ("Push on the chest", "Hard, fast, and don't stop.", "red-heart", () => Try(0)), ("Feet up", "Lay them flat and put their legs on a bag.", "bed", () => Try(1)), ("Something sweet", "Juice, sugar, anything.", "cup-with-straw", () => Try(2)), ("Talk to them", "Slow. Get them breathing with you.", "speech-balloon", () => Try(3)));
        }

        // ---------- The engine ----------

        void EngineQuits()
        {
            bool one = flight.S.Power == AirSpec.Drive.Nose; int what = Truth(3); string side = Luck() < 0.5f ? "Left" : "Right", e = one ? "The engine" : side + " engine"; Trouble.Dead = true; airRough = 0.5f; PlayClip(CarSound.Any("thud"), 0.9f); if (what == 1) PlayClip(Resources.Load<AudioClip>("PocketPet/Audio/blast"), 0.35f); Haptics.Hit(1);
            string how = what == 0 ? Pick(e + " just wound down. No bang. Fuel's still flowing.", e + " coughed twice and quit. Everything else looks normal.") : what == 1 ? Pick(e + " went with a bang. There's a red light, and I can smell it.", "Bang, and a bell. " + e + ". The temperature's off the top of the dial.") : Pick(e + " is shaking itself to pieces. Something came off.", "Grinding, then nothing. I think " + e.ToLower() + " ate itself."); Trouble.Tick = dt => airRough = Mathf.MoveTowards(airRough, 0.14f, dt * 0.1f); int turn = side == "Left" ? -1 : 1;
            void Down(string say, float rate) { wound.Engine = turn; if (one) wound.Glide = true; TurnBack(true); Settled(say, rate, Hud.Gold); }
            Choice("Up front", "warning", how, ("Start it again", "Fuel, spark, and a hope.", "key", () => { if (what == 0 && Luck() < 0.8f) Settled(Pick("It caught. Ice in a fuel line, most likely. Nobody in the back even looked up.", "There it goes. You both pretend you weren't worried."), 0.2f); else if (what == 1) { PlayClip(Resources.Load<AudioClip>("PocketPet/Audio/blast_b"), 0.5f); flyShake = 1; wound.Smoke = true; Down("That fed the fire. It's out now, and so is the engine. Get her down.", -0.5f); } else Down("Nothing. It's not coming back.", 0); }),
                ("Pull the fire handle", "Cuts the fuel and empties the bottle. That engine's done after this.", "fire", () => { if (one) { Down(what == 1 ? "Fire's out. It's very quiet up here now." : "There was no fire. It's very quiet up here now.", what == 1 ? 0.3f : -0.2f); return; } if (what == 1) { wound.Engine = turn; Settled("Fire's out, bell's stopped. You've got one good engine and a choice.", 0.35f); OnOne(); } else { wound.Engine = turn; Settled("No fire in there, but that settles it. One engine it is.", -0.05f); OnOne(); } }),
                (one ? null : "Shut it down", "Leave it alone and fly on the other one.", "cross-mark", () => { if (what == 1) { wound.Smoke = true; Down("It wasn't done burning. Smoke down the whole left side. Home, now.", -0.6f); } else { wound.Engine = turn; Settled("Quiet on that side. She'll fly on one.", 0.05f); OnOne(); } }),
                ("Turn back", "Whatever it is, the ground's the place for it.", "airplane-arrival", () => Down(one ? "You've got height, and that's all you've got. Make it count." : "Home on one engine. She'll pull to the " + side.ToLower() + ".", 0.15f)));
            void OnOne() { if (aloft == null) return; Then(3.5f, () => { if (aloft == null) return; Trouble = new Mishap { Key = "one" }; Choice("Up front", "airplane", "\"One engine, " + (trip.Back ? "and home's still ahead" : trip.Goal.Name + " or home") + ". Your call, captain.\"", ("Push on", trip.Back ? "It gets you home either way." : "They paid for " + trip.Goal.Name + ".", "right-arrow", () => { if (Luck() < 0.78f) Settled("She held. Slower, lower, and nobody spilled a thing.", trip.Back ? 0.1f : 0.25f, null, 0.1f); else { flyShake = 0.8f; TurnBack(true); Settled("The good one's running hot now. That's enough brave for one day.", -0.25f, Hud.Gold); } Late(20); }), ("Turn back", "Nobody ever got fired for landing.", "airplane-arrival", () => { TurnBack(true); Settled("Back we go. They'll grumble until they hear why.", 0.05f); })); }); }
        }

        /// What's still wrong with her when you're out of the clouds.
        struct Hurt1 { public int Engine; public bool Smoke, Glide, Alone; public float Ice, Leak; } Hurt1 wound; float woundTurn;
        void Wound()
        {
            var f = flyer; if (f == null) return; woundTurn = 0; if (wound.Glide) { flyFuel = 0; f.Pos += Vector3.up * 90; f.FlapSetting = 0; f.V = f.StallSpeed * 1.7f; } else if (wound.Engine != 0) { f.Pull *= 0.52f; f.Watts *= 0.52f; woundTurn = wound.Engine * 0.17f; } if (wound.Ice > 0) { f.Mass *= 1 + 0.16f * wound.Ice; f.Quick *= 0.8f; f.V = f.StallSpeed * 1.45f; } if (wound.Leak > 0) flyFuel = Mathf.Min(flyFuel, 0.16f * (1 - wound.Leak * 0.6f)); if (wound.Smoke) { flyHurt = Mathf.Max(flyHurt, 0.6f); if (hurtSmoke == null) HurtSmoke(); flyShake = 0.6f; }
            if (wound.Alone) Hud.Say("Your co-pilot's asleep against the window. This one's all you.", Hud.Gold, 4); wound = default;
        }

        /// Birds don't wait for the aloft. Rarely, low and just after takeoff.
        float birdAt = -1; void Birds(float dt)
        {
            var t = trip; if (t == null || t.Crew || flyer == null || aloft != null || Shooting && birdAt < 0) return; if (flyer.OnGround) { if (!t.Up) birdAt = Luck() < 0.035f ? UnityEngine.Random.Range(35f, 130f) : -1; return; } if (birdAt < 0 || flyer.Pos.y - flyGround < birdAt || flight == null || flight.S.Power == AirSpec.Drive.Nose) return; birdAt = -1;
            wound.Engine = Luck() < 0.5f ? -1 : 1; float pull = wound.Engine; flyer.Pull *= 0.55f; flyer.Watts *= 0.55f; woundTurn = pull * 0.17f; wound = default; flyShake = 1; Haptics.Hit(1); PlayClip(CarSound.Any("thud"), 1); Bullets.Burst(flyer.Pos + Quaternion.Euler(0, flyer.Yaw, 0) * new Vector3(pull * flySky.Air.S.EngineX, flySky.Air.S.EngineY, 0), Vector3.up, -flyer.Forward, Bullets.Kind.Soft, 2.6f); t.Free = false; Hud.Say("Birds! " + (pull < 0 ? "Left" : "Right") + " engine's gone. She'll still climb on one. Go round and land, or hold her nose and carry on.", Hud.Coral, 7); t.Mood -= 0.2f;
        }

        // ---------- A gun ----------

        void Gunman()
        {
            var s = Someone(); if (s == null) { Trouble = null; return; } int what = Truth(4); var at = InTheAisle(s, false, 0); var c = CabinNow; var near = OnTheAisle(c, new Vector3(0, at.y, Mathf.Lerp(at.z, c.Start.z, 0.7f))); Trouble.Who.transform.localPosition = near; ActGun(Trouble.Who); trip.Mood *= 0.5f; PlayClip(Resources.Load<AudioClip>("PocketPet/Audio/scream_f_c"), 0.3f);
            // 0 lost everything, 1 a toy, 2 only wants to go somewhere, 3 means it
            string how = what switch { 0 => Pick("They're crying. They keep saying a name.", "Hands shaking so hard I can hear it rattle."), 1 => Pick("Won't let anyone near enough to look at it. It looks light.", "Something's off about that gun. No weight in it."), 2 => Pick("Very polite about it. Says nobody has to get hurt if we turn left.", "They brought a map."), _ => Pick("Calm. Too calm. They've picked who goes first.", "They haven't raised their voice once.") };
            Choice("Cabin crew", "warning", "\"Captain, somebody's standing up with a gun. " + how + "\"",
                ("Go out and talk", "Through that door with your hands where they can see them.", "speech-balloon", () => { GoBack("Slowly."); DoAt(near, "Talk", "speech-balloon", () => TalkDown(what, 0, 0)); }),
                ("Rush them", "You, a coffee pot, and about ten feet.", "boxing-glove", () => { GoBack(null); DoAt(near, "Now!", "boxing-glove", () => Rush(what)); }),
                ("Drop the nose", "Everybody's on the ceiling for a second. Everybody.", "chart-decreasing", () => { airRough = 1; flyShake = 1.4f; Haptics.Hit(1); Then(1.6f, () => { if (Luck() < (what == 3 ? 0.5f : 0.75f)) Settled(Pick("They hit the ceiling, the gun hit row 6, and row 6 sat on both of them.", "The cart got them. Nobody planned the cart."), -0.1f + (what == 3 ? 0.6f : 0.1f), null, 0.2f); else { airRough = 0.2f; GoBack("They're still up, and now they're angry."); DoAt(near, "Now!", "boxing-glove", () => Rush(what)); } }); }),
                ("Do as they say", "Nobody's a hero today. Police will be waiting.", "white-flag", () => { TurnBack(true); if (what == 3 && Luck() < 0.5f) { Save.hp = Mathf.Max(20, Save.hp - 25); Settled("They hit you to make a point. You're flying with one eye.", -0.4f, Hud.Coral); } else Settled(what == 1 ? "It was plastic. They'd painted it on the kitchen table. Everybody's alive to laugh about it." : "They sat down behind you and cried most of the way back.", 0.05f); }));
        }

        static void ActGun(Avatar a) { a.Play("idle", false, true); }

        void TalkDown(int what, int round, int well)
        {
            if (round >= 2) { if (well >= 2 || well == 1 && what != 3 && Luck() < 0.6f) { float fame = 0.4f; Settled(what switch { 0 => "They put it down on the carpet and sat beside it. You sat too, for a while.", 1 => "They turned it over in their hand and it was a toy. \"I just wanted somebody to listen.\"", 2 => "\"All right,\" they said, like you'd refused them a second coffee. They're back in their seat.", _ => "They looked at you a long time. Then they handed it over, grip first." }, 1.3f, null, fame); } else Rush(what); return; }
            var lines = new (string say, string sub, string icon, int[] good)[] { ("What's the name?", "The one they keep saying.", "red-heart", new[] { 0, 1 }), ("Where do you want to go?", "Give them something to want.", "world-map", new[] { 2, 1 }), ("Look at me", "Not at them. At you.", "eyes", new[] { 0, 3 }), ("Let them sit down", "Everybody else, seats. It's just us.", "chair", new[] { 2, 3 }), ("That's a toy", "Say it quietly.", "teddy-bear", new[] { 1 }), ("You'll go to prison", "It's true.", "locked", new int[0]) };
            var use = new List<int>(); while (use.Count < 3) { int k = UnityEngine.Random.Range(0, lines.Length); if (!use.Contains(k)) use.Add(k); } if (!use.Exists(k => Array.IndexOf(lines[k].good, what) >= 0)) use[0] = what == 0 ? 0 : what == 1 ? 4 : what == 2 ? 1 : 2;
            string at = round == 0 ? Pick("It's pointed at your chest. Close up, they're younger than you thought.", "\"Stay there. Stay right there.\"") : well > 0 ? Pick("The gun's lower than it was.", "They're listening. You can tell.") : Pick("Wrong thing. You can see it land.", "Their finger's moved."); var w = new List<(string, string, string, Action)>(); foreach (int k in use) { var l = lines[k]; w.Add((l.say, l.sub, l.icon, () => TalkDown(what, round + 1, well + (Array.IndexOf(l.good, what) >= 0 ? 1 : 0)))); } w.Add(("Grab it", "Now, while they're thinking.", "boxing-glove", () => Rush(what))); Choice("Face to face", "handgun", at, w.ToArray());
        }

        void Rush(int what)
        {
            PlayClip(CarSound.Any("thud"), 0.5f); Rhythm(what == 1 ? 4 : 8, 0.62f, 0.26f, "boxing-glove", "Hold on to that wrist", k =>
            {
                bool shot = what != 1 && Luck() < (k > 0.6f ? 0.08f : 0.55f); if (shot) { PlayClip(Resources.Load<AudioClip>("PocketPet/Audio/guns/p45_1") ?? CarSound.Any("thud"), 0.8f); Haptics.Hit(1); if (Luck() < 0.5f) { Save.hp = Mathf.Max(12, Save.hp - 40); if (k > 0.4f) { TurnBack(true); Settled("It went off, and it went through your arm. But it's over, and you've still got one good one to land with.", 0.6f, Hud.Gold, 0.4f); } else { TurnBack(true); Settled("You went down. Three people from row 4 finished it for you. Land her with what you've got left.", 0.1f, Hud.Coral, 0.1f); } } else { wound.Smoke = false; airRough = 0.9f; Settled("Through a window. It's screaming in here. They've got them pinned.", 0.2f, Hud.Gold, 0.2f); Then(1.5f, () => { if (aloft != null) { Trouble = new Mishap { Key = "pressure" }; Pressure(); } }); } return; }
                if (k > 0.35f) Settled(what == 1 ? "It snapped in half in your hand. Plastic. The whole cabin's laughing and crying." : Pick("It's yours. A rugby team in the back did the sitting-on.", "Two seat belts and somebody's tie. They're not going anywhere."), 1.0f, null, 0.45f); else { TurnBack(true); Settled("You both ended up on the floor and they ended up with the gun. Take them where they want, and take your time.", -0.4f, Hud.Coral); }
            });
        }

        // ---------- Smoke, air, weather ----------

        void Smoke()
        {
            int what = Truth(3); var c = CabinNow; var g = c.Spots.Find(s => s.Kind == "galley") ?? c.Spots.Find(s => s.Kind == "bath") ?? c.Spots.Find(s => s.Kind == "seat"); var seat = what == 1 ? Someone() : null; var spot = seat != null ? seat.At.At : g.At; var at = OnTheAisle(c, spot); var puff = Mist(c.T, 0.5f, 2.6f, 0.35f, -0.12f, 40, 0.35f); puff.transform.localPosition = spot + Vector3.up * 0.9f; puff.transform.localRotation = Quaternion.Euler(-90, 0, 0); var pm = puff.main; pm.startColor = what == 1 ? new Color(0.35f, 0.35f, 0.38f, 0.5f) : new Color(0.62f, 0.62f, 0.64f, 0.4f); puff.Play(); Trouble.Things.Add(puff.gameObject); AirSounds.Chime();
            Choice("Cabin crew", "fire", what switch { 0 => Pick("\"There's smoke in the galley. It smells like cheese.\"", "\"The oven's smoking and nobody put anything in it. They say.\""), 1 => Pick("\"There's smoke coming out of somebody's bag. It's hissing.\"", "\"Somebody's phone's gone down between the seats and it's on fire.\""), _ => Pick("\"Smoke, from behind the wall. I can't see where. The lights keep dipping.\"", "\"It smells like hot plastic and the panel's warm.\"") },
                ("Go and look", "There's an extinguisher on the back of your seat.", "man-running", () => { GoBack("Follow the smoke."); DoAt(at, what == 0 ? "Open the oven" : "Get in there", "fire", () => Beat1(what)); }),
                ("Tell them what to do", "Bottle, wet towels, gloves. In that order.", "megaphone", () => { if (what == 0) Settled(Pick("A cheese sandwich. Somebody's private cheese sandwich.", "Toast. It was toast. It's not toast now."), 0.1f); else if (Luck() < (what == 1 ? 0.65f : 0.35f)) Settled("They got it. The carpet's done for, and so are a pair of oven gloves.", 0.15f); else { wound.Smoke = true; TurnBack(true); Settled("It's still going. Masks on, everybody low, and get her down.", -0.2f, Hud.Coral); } }),
                ("Turn back", "Smoke and airplanes don't mix.", "airplane-arrival", () => { TurnBack(true); Settled(what == 0 ? "They landed in a hurry for a sandwich. You'll hear about this one for years." : "Right call. It was in the walls.", what == 0 ? -0.35f : 0.35f); }));
            void Beat1(int w) { if (w == 0) { Settled(Pick("A cheese sandwich, black as a boot. You ate half of it on principle.", "Somebody's popcorn. The whole plane smells like the movies."), 0.4f); return; } Rhythm(w == 1 ? 7 : 10, 0.6f, 0.12f, "fire", "Short bursts, low down", k => { if (k > 0.45f) Settled(w == 1 ? "Out. It's a black brick in a pitcher of ice, and its owner's saying sorry to everyone." : "You had the panel off with a butter knife. Out, and staying out.", 0.75f, null, 0.2f); else { wound.Smoke = true; TurnBack(true); Settled("It keeps coming back. Shut the door on it and get on the ground.", -0.1f, Hud.Coral); } }); }
        }

        void Pressure()
        {
            int what = Truth(2); airRough = 0.8f; PlayClip(CarSound.Any("thud"), 0.7f); AirSounds.Under("hiss", 0.8f); Haptics.Hit(1); Trouble.Tick = dt => airRough = Mathf.MoveTowards(airRough, 0.35f, dt * 0.06f);
            Choice("Up front", "warning", what == 0 ? Pick("A bang behind you, and your ears are full of cotton. The masks are down.", "Fog, all at once, inside the plane. The masks are down.") : Pick("A whistle you didn't have a minute ago. The cabin height's creeping up.", "Your ears keep popping. Something's letting go, slowly."),
                ("Masks on, dive", "Ten thousand feet, where people can breathe.", "chart-decreasing", () => { airRough = 1; flyShake = 1.2f; Then(2.2f, () => { Settled(what == 0 ? "Down where the air is. A bit of the door seal was gone, and a man's hat." : "Down low, everybody breathing. Turned out it was slow, but you didn't know that.", what == 0 ? 0.6f : 0.05f, null, what == 0 ? 0.2f : 0); if (aloft != null) Then(3.2f, Low); }); }),
                ("Look at the gauges", "It might just be the gauge.", "compass", () => { if (what == 0) { TurnBack(true); Settled("You nearly went to sleep reading a dial. Your co-pilot took her down. Half the cabin needs a doctor.", -1.1f, Hud.Coral, -0.2f); } else { Settled("A slow leak round the door. You packed it with wet blankets and it held.", 0.35f); } }),
                ("Find the hole", "Somebody has to put a hand on it.", "man-running", () => { if (what == 0 && Luck() < 0.6f) { TurnBack(true); Save.hp = Mathf.Max(30, Save.hp - 15); Settled("You blacked out in the aisle. Somebody's grandmother put a mask on you.", -0.5f, Hud.Coral); return; } var c = CabinNow; var s = Someone(); var at = OnTheAisle(c, s != null ? s.At.At : c.Start); GoBack("Listen for it."); DoAt(at, "Block it", "bed", () => Settled("A lunch tray, sucked flat against the frame. It'll hold till the ground.", 0.7f, null, 0.2f)); }));
            void Low() { if (aloft == null || trip == null) return; Trouble = new Mishap { Key = "low" }; Choice("Up front", "airplane", "\"We can't go back up like this. Down here she drinks twice the fuel.\"", ("Push on", "Low, slow and thirsty.", "right-arrow", () => { Late(25); wound.Leak = 0.4f; Settled("You flew the rest of it looking up at the weather.", 0.1f); }), ("Turn back", "Home's closer than anywhere.", "airplane-arrival", () => { TurnBack(true); Settled("Home, low over the hills. They had a wonderful view, anyway.", 0.1f); })); }
        }

        void StormAhead()
        {
            int bad = Truth(3); float seen = bad + UnityEngine.Random.Range(-0.8f, 0.8f); string radar = seen < 0.6f ? Pick("Green, mostly. Some yellow.", "It doesn't look like much on the screen.") : seen < 1.5f ? Pick("Yellow, with red in the middle.", "It's as wide as the screen.") : Pick("It's purple. I didn't know it went to purple.", "Red all the way across, and it's growing."); PlayClip(Resources.Load<AudioClip>("PocketPet/Places/thunder_far"), 0.6f);
            Choice("Up front", "high-voltage", "A wall of cloud, right across the way. " + radar,
                ("Straight through", "Seat belts. Everybody. Now.", "high-voltage", () => { float rough = bad == 0 ? 0.35f : bad == 1 ? 0.75f : 1; float t = 0, flash = 1.5f; bool hit = bad > 0 && Luck() < 0.3f * bad; Hud.Say("Here we go.", Hud.Gold, 2); Trouble.Tick = dt => { t += dt; airRough = Mathf.MoveTowards(airRough, t < 9 ? rough : 0, dt * 0.5f); if (t > flash && t < 9) { flash = t + UnityEngine.Random.Range(1.2f, 3.4f); Lightning(hit && t > 5); if (hit && t > 5) { hit = false; wound.Engine = Luck() < 0.35f ? 1 : 0; Hud.Say("That one was us.", Hud.Coral, 2.5f); } } if (t > 11) Settled(bad == 0 ? "A few bumps. Somebody asked for more." : bad == 1 ? "Out the other side. Blue sky, wet carpets, and one round of applause." : "Out the other side. Nobody's speaking. The wings are both still there, you counted.", bad == 0 ? 0.1f : bad == 1 ? -0.1f : -0.5f); }; }),
                ("Go around", "It'll cost half an hour. Maybe more.", "compass", () => { Late(20 + bad * 12); Settled(bad == 0 ? "Forty miles out of your way for a rain shower." : bad == 1 ? "You went round it with the lightning on your left the whole way. They took pictures." : "You watched it from the side. It was taller than you could see.", bad == 0 ? -0.05f : 0.2f); }),
                ("Climb over it", "If she'll go that high.", "chart-increasing", () => { bool can = flight.S.Card.knots >= 300; if (can && (bad < 2 || Luck() < 0.4f)) Settled("Right over the top, with stars out at noon. Now that's a view.", 0.45f); else { flyShake = 1.3f; airRough = 1; Then(3, () => { airRough = 0; Settled(can ? "It grew faster than you climbed. You came out the top of it sideways." : "She hung there on her propellers and thought better of it. You went through the worst part, slowly.", -0.4f); }); } }),
                ("Turn back", "It isn't going anywhere, and neither are you.", "airplane-arrival", () => { TurnBack(bad == 2); Settled(bad == 2 ? "It took the roof off a barn an hour later. Good call." : "Two others flew through it behind you. They landed on time.", bad == 2 ? 0.2f : -0.4f); }));
        }
        void Lightning(bool near) { flyShake = near ? 1.6f : 0.6f; PlayClip(Resources.Load<AudioClip>("PocketPet/Places/" + (near ? "thunder_near" : "thunder_far")), near ? 0.9f : 0.6f); Haptics.Hit(near ? 1 : 0.4f); var l = new GameObject("Lightning").AddComponent<Light>(); l.type = LightType.Directional; l.color = new Color(0.8f, 0.86f, 1); l.intensity = near ? 5 : 2.6f; l.shadows = LightShadows.None; l.transform.rotation = Quaternion.Euler(40, UnityEngine.Random.Range(0, 360), 0); Destroy(l.gameObject, near ? 0.16f : 0.09f); }

        void Ice()
        {
            int what = Truth(3); string how = what == 0 ? Pick("There's a white line growing along the wing. Slowly.", "The wipers have beards.") : what == 1 ? Pick("It's coming on fast, clear as glass.", "The nose is heavy, and it was fine a minute ago.") : Pick("One wing's white. The other one isn't.", "The heat on the left wing isn't doing anything."); airRough = 0.25f;
            Choice("Up front", "ice", how, ("Heat on, wait", "That's what it's for.", "hot-beverage", () => { if (what == 0) Settled("It let go in one long sheet. Very pretty.", 0.1f); else { wound.Ice = what == 1 ? 0.8f : 0.6f; Settled("Some of it came off. Not enough. She'll be heavy on the way in.", -0.1f); } }), ("Get lower", "Down to where it's warm.", "chart-decreasing", () => { Late(12); if (what == 1) { Settled("Rain. Lovely, warm, ordinary rain.", 0.25f); } else if (what == 0) Settled("It was gone before you'd leveled off.", 0.05f); else { wound.Ice = 0.3f; Settled("Most of it's off. Keep some speed on when you land.", 0.1f); } }), ("Get higher", "Above the cloud there's nothing to freeze.", "chart-increasing", () => { if (what == 1 && Luck() < 0.6f) { flyShake = 1.4f; wound.Ice = 1; Settled("Too heavy to climb. She shook, dropped, and you caught her. She's carrying all of it.", -0.5f, Hud.Coral); } else Settled("Out into the sun, and it smoked right off the wings.", 0.25f); }), (what == 2 && Luck() < 0.7f ? "Shake it off" : null, "A good hard rock of the wings. They'll love it back there.", "person-lifting-weights", () => { flyShake = 1; airRough = 0.9f; Then(1.8f, () => { airRough = 0; Settled("A lump the size of a door went past the tail. That was it.", 0.15f); }); }));
        }

        void FuelGoes()
        {
            int what = Truth(3); var c = CabinNow; string how = Pick("The left tank's lower than the right. Quite a lot lower.", "We've used more than we should have. I did the sum twice.");
            void Say1(bool looked) => Choice("Up front", "fuel-pump", looked ? what == 0 ? "There's a long white ribbon coming off the back of the wing." : what == 1 ? "Dry as a bone out there. Whatever it is, it isn't leaking." : "Nothing coming off the wing, but the cap's sitting up. It's been siphoning." : "\"" + how + "\"",
                (looked || flight.S.SitOnly || c == null || !c.CanWalk ? null : "Look at the wing", "Your own eyes, out of a window in the back.", "eyes", () => { var s = c.Spots.FindAll(x => x.Kind == "seat"); var w = s.Count > 0 ? s[s.Count / 2] : c.Spots[0]; GoBack("Over the left wing."); DoAt(OnTheAisle(c, w.At), "Look out", "eyes", () => Say1(true)); }),
                ("Close the valve", "Shut the two sides off from each other.", "wrench", () => { if (what == 0) Settled("The ribbon got thinner, and stopped. You've got one tank, and it's enough.", 0.4f, null, 0.08f); else if (what == 1) Settled("It made no difference. The needle was stuck. You tapped it.", 0.05f); else { wound.Leak = 0.35f; Settled("It helped a bit. Don't go round twice when you get there.", 0.05f); } }),
                ("Push on", "There's always some in the bottom.", "right-arrow", () => { if (what == 1) Settled("It was the gauge. You knew it was the gauge.", 0.1f); else { wound.Leak = what == 0 ? 1 : 0.6f; Settled("The low light's on. Whatever's left, that's the landing you get.", -0.2f, Hud.Gold); } }),
                ("Turn back", "You can't pull over up here.", "airplane-arrival", () => { TurnBack(what != 1); if (what == 0) wound.Leak = 0.4f; Settled(what == 1 ? "A mechanic tapped the glass and the needle jumped back up. He didn't say anything." : "The puddle under her was the size of a pool.", what == 1 ? -0.35f : 0.25f); })); Say1(false);
        }

        // ---------- People ----------

        void Baby()
        {
            var s = Someone(); if (s == null) { Trouble = null; return; } int what = Truth(3); var at = InTheAisle(s, true); int gap = what == 0 ? 11 : what == 1 ? 5 : 2;
            void Born(float k) { string name = trip.P.nick != "" ? trip.P.nick : Pick("Skye", "Amelia", "Wilbur", "Ozzie", flight.S.Name.Split(' ')[0]); if (k > 0.4f) Settled(Pick("Seven pounds and furious. They're calling the baby " + name + ".", "Two hundred people went quiet, and then one very small one didn't. The name's " + name + "."), 1.4f, null, 0.6f); else { TurnBack(true); Settled("The baby's here and breathing, and everybody needs a hospital, you included.", 0.6f, null, 0.3f); } }
            Choice("Cabin crew", "baby-bottle", "\"Captain. We've got a passenger having a baby. " + (Luck() < 0.5f ? "Every " + gap + " minutes" : gap <= 2 ? "I don't think we've got long" : "There's a bit of time, I think") + ".\"",
                ("Help out", "Hot water, towels, and somebody calm. That's you.", "man-running", () => { GoBack("They're asking for the captain."); DoAt(at, "Hold their hand", "baby-bottle", () => { if (what == 0) { Settled("False alarm, or a slow one. You held a hand for an hour and were told about every aunt.", 0.5f); return; } Rhythm(12, 0.9f, 0.08f, "red-heart", "Breathe. And push", Born); }); }),
                ("Find a midwife", "Three hundred people. Surely.", "megaphone", () => { float l = Luck(); if (l < 0.45f) Born(1); else if (l < 0.6f) Settled("A taxi driver who's done it twice. \"Never at this height.\" Both fine.", 1.0f, null, 0.35f); else { Hud.Say("Nobody. There's a man who saw it on television.", Hud.Gold, 3); Then(3, () => { if (Trouble == null) return; GoBack("It's you, then."); DoAt(at, "Hold their hand", "baby-bottle", () => Rhythm(12, 0.9f, 0.08f, "red-heart", "Breathe. And push", Born)); }); } }),
                ("Turn back", "Babies don't wait, but neither do ambulances.", "hospital", () => { TurnBack(true); if (what == 2) Settled("Born over the river, four minutes from the runway. Everybody fine. The seat isn't.", 0.6f, null, 0.2f); else Settled("Down in plenty of time. They sent a photo later. It looks like every baby.", 0.3f); }),
                ("Keep going", "First ones take all day.", "right-arrow", () => { if (what == 2) Settled("It took nine minutes. The crew did it all without you, and they'd like you to know that.", -0.3f); else Settled("It took all day. You were right, and they'll never forgive you.", 0); }));
        }

        void Fight()
        {
            var s = Someone(); if (s == null) { Trouble = null; return; } int what = Truth(4); var at = InTheAisle(s, false, 200); string over = what switch { 0 => Pick("Somebody put their seat back.", "It's about the armrest. It's been about the armrest since we left."), 1 => Pick("They've had six of the little bottles, and that was the first hour.", "They're singing, and then they're not singing, they're swinging."), 2 => Pick("They used to be married. We put them in the same row.", "They know each other. That's all either of them will say."), _ => Pick("One of them says the other one's been filming a kid in row 12.", "The big one says the little one took his wallet. The little one's very quiet.") }; PlayClip(Resources.Load<AudioClip>("PocketPet/Audio/scream_m_b"), 0.2f);
            Choice("Cabin crew", "boxing-glove", "\"We've got two of them out of their seats. " + over + "\"",
                ("Go and sort it out", "Hat on. The hat helps.", "man-running", () => { GoBack("You can hear it from here."); DoAt(at, "Step in", "boxing-glove", () => Choice("Eye to eye", "speech-balloon", what == 1 ? "\"Who're you, the ice cream man?\"" : what == 3 ? "They both start talking at once. One of them stops too soon." : "\"Ask them who started it.\"", ("Make a joke", "It's a long way down for an armrest.", "face-with-tears-of-joy", () => { if (what == 0 || what == 2 && Luck() < 0.5f) Settled(Pick("They laughed. Then they were embarrassed. Then they shared a bag of nuts.", "Somebody in row 20 laughed first, and that did it."), 0.6f); else Scrap(what); }), ("Move one of them", "There's always one seat left in the back.", "chair", () => { if (what == 2) Settled("Row 3 and row 31. By the end of the flight they were both in row 31.", 0.7f, null, 0.1f); else if (what == 1) Scrap(what); else Settled("Peace, and a hundred people pretending to read.", 0.3f); }), ("Look in the bag", "The quiet one's bag.", "handbag", () => { if (what == 3) Settled("Four wallets, two phones and a camera you'd rather not have seen. Police at the gate.", 0.9f, null, 0.25f); else Settled("Socks. Just socks. Now they're both angry at you.", -0.3f); }), ("Cuff them", "Plastic ones, from the drawer.", "locked", () => { if (what == 1 || what == 3) Settled("Strapped in, mouth and all, and asleep in ten minutes.", 0.4f); else Settled("Over an armrest? Somebody filmed that, and it has a tune on it now.", -0.6f, null, -0.1f); }))); }),
                ("Say it on the speaker", "\"This is your captain.\" In the voice.", "megaphone", () => { if (what == 0 || Luck() < 0.35f) Settled("Everybody sat down, including three people who were just stretching.", 0.3f); else { Hud.Say("It made it worse.", Hud.Coral, 2.5f); Then(2, () => { if (Trouble == null) return; GoBack(null); DoAt(at, "Step in", "boxing-glove", () => Scrap(what)); }); } }),
                ("Bank her hard", "Nobody can box at forty degrees.", "chart-decreasing", () => { airRough = 1; flyShake = 1.2f; Then(1.6f, () => { airRough = 0; Settled("They're in each other's laps, and so is everyone else's coffee.", Luck() < 0.5f ? 0.05f : -0.35f); }); }),
                ("Leave it", "They're grown-ups.", "right-arrow", () => Settled(what == 0 ? "They tired themselves out and fell asleep on each other." : what == 1 ? "They put an elbow through a screen and slept on the broken glass." : what == 2 ? "They sorted it out. Loudly. Then very quietly." : "They got off with everybody's wallets.", what == 0 ? 0 : what == 2 ? 0.1f : -0.6f)));
            void Scrap(int w) => Rhythm(7, 0.6f, 0.2f, "boxing-glove", "Duck. Grab. Turn", k => { if (k > 0.45f) Settled(Pick("Arm up the back, face in a pillow. The cabin gave you a hand.", "You've done this before, and they can tell."), 0.55f, null, 0.12f); else { Save.hp = Mathf.Max(25, Save.hp - 12); Settled("You caught one on the ear before a wrestling coach stood up in row 7.", 0.05f, Hud.Gold); } });
        }

        void DogLoose()
        {
            int what = Truth(3); PlayClip(Resources.Load<AudioClip>("PocketPet/Places/bark_" + "abcdef"[UnityEngine.Random.Range(0, 6)]), 0.6f); var c = CabinNow; var s = Someone(); var at = OnTheAisle(c, s != null ? s.At.At : c.Start);
            Choice("Cabin crew", "dog-face", what switch { 0 => "\"There's a dog in the aisle. A big one. It's eaten somebody's dinner and it's starting on the next row.\"", 1 => "\"Something's loose in the hold, captain. We can hear it running.\"", _ => "\"A ferret. I think it's a ferret. It went into the ceiling.\"" },
                ("Go and catch it", "You like animals. Animals like you. Probably.", "man-running", () => { GoBack("Bring something that smells good."); DoAt(at, "Kneel and wait", "dog-face", () => { PlayClip(Resources.Load<AudioClip>("PocketPet/Places/bark_c"), 0.5f); Settled(what == 0 ? "It put its whole head in your lap. It flew the rest of the way in the cockpit." : what == 1 ? "You opened the floor hatch and it came up like a cork. Its owner cried on both of you." : "It came down your sleeve. There are pictures. There are so many pictures.", 0.8f, null, 0.15f); }); }),
                ("Bribe it", "There's a chicken dinner with nobody's name on it.", "poultry-leg", () => Settled(what == 1 ? "You can't throw a chicken into a hold. You tried." : "It'll do anything you say now. It's yours, basically.", what == 1 ? 0 : 0.4f)),
                ("Let it be", "It paid for a ticket too.", "right-arrow", () => { if (what == 2) { wound.Engine = 0; Late(15); Settled("It chewed through the movie. Three hundred people had to talk to each other.", -0.35f); } else Settled(what == 0 ? "It did two laps, picked row 11, and went to sleep on a banker." : "It slept in the end. So did you, nearly.", 0.2f); }));
        }

        void Stowaway()
        {
            var s = Someone(); if (s == null) { Trouble = null; return; } int what = Truth(3); var at = InTheAisle(s, false, 180);
            Choice("Cabin crew", "eyes", what switch { 0 => "\"There's a kid in the coat closet. Eleven, maybe. No ticket, won't say a word.\"", 1 => "\"We've counted twice. There's one too many of us, and that one's wearing a mechanic's jacket.\"", _ => "\"There's somebody living in the crew bunk. There's a toothbrush.\"" },
                ("Go and meet them", "Everybody's got a reason.", "speech-balloon", () => { GoBack(null); DoAt(at, "Sit down with them", "speech-balloon", () => { if (what == 0) Choice("The kid", "speech-balloon", "\"My dad's there. He doesn't know I'm coming.\"", ("Call him", "There's a radio, and there's a phone book.", "telephone-receiver", () => Settled(trip.Back ? "He'd been driving since he saw the empty bed. He was at the fence before you'd stopped." : "He was at the gate. He'd run the whole way through the terminal in socks.", 1.1f, null, 0.35f)), ("Give them a job", "Peanuts don't hand themselves out.", "saluting-face", () => Settled("Best cabin crew you've ever had. They want to be paid in peanuts.", 0.8f, null, 0.15f))); else if (what == 1) Choice("The jacket", "wrench", "\"Third flap track, left side. I told them. Nobody listened, so I got on.\"", ("Believe them", "Nobody hides in a closet over nothing.", "handshake", () => { trip.P.dents = Mathf.Max(0, trip.P.dents - 1); Settled("You looked. Hairline, right where they said. They're a better mechanic than you've got, and they're looking for work.", 0.5f, null, 0.2f); if (!Air.A.asking.Exists(h => h.role == 2 && h.skill > 7)) { Air.Applicants(true); var h = Air.A.asking.FindLast(x => x.role == 2); if (h != null) h.skill = 8.6f; } }), ("Belt them in", "Tell it to the police.", "locked", () => Settled("They told the police. The police told the papers. The papers were right.", -0.7f, null, -0.2f))); else Settled("A retired pilot. The bunk's quieter than home, they said, since she died. You let them sit up front for the landing.", 0.9f, null, 0.25f); }); }),
                ("Have them held", "Police at the other end.", "police-officer", () => Settled(what == 0 ? "They put a kid in the back of a police car on the evening news." : "Handled by the book. It was a cold sort of book.", what == 0 ? -0.8f : -0.1f)),
                ("Count it as a no-show", "You didn't see anybody.", "winking-face", () => Settled(Pick("Nobody ever found out who it was. There's a thank-you note in the closet.", "They walked off with everybody else and waved."), 0.25f)));
        }

        void BadFish()
        {
            int sick = Mathf.Max(2, trip.People * UnityEngine.Random.Range(8, 45) / 100), what = Truth(2);
            Choice("Up front", "shrimp", what == 0 ? "Your co-pilot's gone green. \"Did you have the fish?\" " + sick + " people in the back did." : "Your co-pilot's asleep. Really asleep. You've said their name four times.",
                ("Fly it alone", "There are two seats. It only takes one.", "pilot", () => { wound.Alone = true; Settled(what == 0 ? "The bathrooms have a line down to row 30. You keep her as level as a table." : "Double shift, it turns out, then a newborn. You let them sleep.", what == 0 ? -0.15f : 0.2f); }),
                ("Anybody fly?", "Ask the cabin. Nicely.", "megaphone", () => { if (Luck() < 0.6f) Settled(Pick("A crop duster from Nebraska. \"Bit bigger than mine.\" Didn't touch a thing they weren't told to.", "A sixteen-year-old with nine hundred hours on a computer. Knew every switch.", "She flew these for thirty years, and she's eighty-one. You learned something."), 0.6f, null, 0.2f); else { wound.Alone = true; Settled("You shouldn't have asked it like that. Now they all know.", -0.45f); } }),
                ("Turn back", "Hospital, and a word with the kitchen.", "hospital", () => { TurnBack(what == 0); wound.Alone = true; Settled(what == 0 ? "Nine ambulances. Nobody's dead, though a few of them would like to be." : "They woke up on the runway and asked if it was Tuesday.", what == 0 ? 0.1f : -0.3f); }));
        }

        void Note()
        {
            int what = Truth(4); var c = CabinNow; var g = c.Spots.Find(s => s.Kind == "bath") ?? c.Spots.Find(s => s.Kind == "galley") ?? c.Spots[0]; var at = OnTheAisle(c, g.At); string note = what == 3 ? Pick("\"LEFT SIDE. YOU HAVE UNTIL YOU GO LOW.\" Printed. Very neat.", "\"It knows how high you are. Don't land.\" Typed, folded twice.") : what == 2 ? "\"theres a BOM on the plan\". In purple crayon." : what == 1 ? Pick("\"There's one of these on every flight and nobody reads them.\"", "\"Somebody will be sorry.\" On the back it's a shopping list.") : Pick("\"Boom.\" With a heart over the o's.", "\"BOMB\", and under it a phone number.");
            Choice("Cabin crew", "envelope", "\"This was in the washroom, captain.\" It says: " + note,
                ("Search her yourself", "Every panel, every bin.", "man-running", () => { GoBack("Start where they found it."); DoAt(at, "Open the panel", "wrench", () => { if (what != 3) { Settled(what == 2 ? "Row 14 has a purple crayon, no front teeth, and a very red mother." : "Paper towels, and a book somebody's been missing since March.", what == 2 ? 0.5f : 0.2f); return; } Choice("Behind the panel", "bomb", "A lunch box. A dial like an altimeter, turning as you watch. Two wires, and a third that goes nowhere you can see.", ("Stay up high", "It only cares about height. Think.", "chart-increasing", () => Cut(true)), ("Pull the red", "It's always the red.", "scissors", () => { if (Luck() < 0.5f) Settled("It stopped. You don't remember breathing for a while after that.", 1.2f, null, 0.7f); else Bang(); }), ("Out the back door", "Get low enough to open it, and throw.", "door", () => { if (Luck() < 0.55f) Settled("It went off half a mile behind you. All they saw in the back was a flash.", 0.9f, null, 0.6f); else Bang(); }), ("Wrap it", "Every bag and blanket on board, against the right door.", "luggage", () => { TurnBack(true); if (Luck() < 0.75f) { wound.Smoke = true; Settled("It took the door and eleven suitcases. Everybody's here. Get her down.", 0.6f, Hud.Gold, 0.5f); } else Bang(); })); }); }),
                ("Tell nobody, land", "Straight down, smiling.", "airplane-arrival", () => { TurnBack(what >= 2); if (what == 3) { Trouble.Tick = null; Bang(); } else Settled("Four hundred police and one paper towel. You'd do it again.", what == 2 ? -0.1f : -0.2f); }),
                ("Bin it", "There's always one.", "right-arrow", () => { if (what == 3) Bang(); else Settled("Nothing happened. It took you the whole flight to stop listening for it.", 0.1f); }));
            void Cut(bool high) => Rhythm(5, 0.95f, 0.1f, "scissors", "Steady. Steady", k => { if (k > 0.5f) Settled("The dial stopped dead. You put it in the ice drawer and sat down on the floor.", 1.6f, null, 0.9f); else Bang(); });
            void Bang() { PlayClip(Resources.Load<AudioClip>("PocketPet/Audio/blast"), 0.9f); flyShake = 1.8f; Haptics.Hit(1); airRough = 1; wound.Smoke = true; wound.Engine = Luck() < 0.5f ? 1 : -1; Save.hp = Mathf.Max(18, Save.hp - 25); TurnBack(true); Settled("There's a hole you can see the sky through, and she's still flying. Somehow she's still flying.", 0.2f, Hud.Coral, 0.5f); }
        }

        // ---------- Off your wing ----------

        void Jets()
        {
            int what = Truth(3); float side = flight.S.Span + 13; var prefab = Catalog.Find("bl-jet"); for (int i = 0; i < 2 && prefab != null; i++) { var g = new GameObject("Escort"); g.transform.SetParent(transform, false); var m = Instantiate(prefab, g.transform, false); BlenderCar.Dress(m, null); m.transform.localPosition = Vector3.down * 1.7f; Trouble.Things.Add(g); }
            float gone = 0; var list = Trouble.Things; Trouble.Tick = dt => { gone += dt; for (int i = 0; i < list.Count; i++) { if (list[i] == null) continue; float e = i == 0 ? -1 : 1, k = Mathf.SmoothStep(0, 1, Mathf.Clamp01(gone / 4 - i * 0.2f)); var p = flyer.Pos + Quaternion.Euler(0, 90, 0) * new Vector3(e * Mathf.Lerp(side + 60, side, k), 2.5f + Mathf.Sin(Time.time * 0.9f + i) * 0.6f, Mathf.Lerp(-90, 6 + i * 5, k)); list[i].transform.SetPositionAndRotation(p, Quaternion.Euler(-1, 90, Mathf.Sin(Time.time * 0.7f + i * 2) * 4)); } }; PlayClip(AirSounds.Clip("takeoff_far"), 0.5f);
            Then(4.2f, () => Choice("Off both wings", "warning", what switch { 0 => "Two fighters, close enough to read the names on the helmets. One of them's tapping the side of theirs. Your radio's been dead for an hour.", 1 => "Two fighters. One rocks its wings, waits, and rocks them again.", _ => "Two fighters, sitting right there. One of them holds up a sign. It says HI MOM." },
                ("Rock your wings", "It means: I see you, I'll do as you say.", "waving-hand", () => { airRough = 0.7f; Then(1.5f, () => { airRough = 0; if (what == 1) { Late(18); Settled("They walked you round a piece of sky you weren't supposed to be in. Nobody'll ever tell you why.", 0.25f, null, 0.1f); } else Settled(what == 0 ? "They rocked back, and stayed until you'd found the right switch." : "He's in the back, she's in row 22, and the whole left side's waving.", what == 0 ? 0.15f : 0.8f, null, 0.15f); }); }),
                ("Try the radio", "All of it. Every channel.", "microphone", () => Settled(what == 0 ? "It was the volume. It was the volume the whole time." : what == 1 ? "\"Turn right now, or we'll have to help you.\" You turned right now." : "\"Tell her the garage key's under the pot.\" You told her. On the speaker.", what == 2 ? 0.7f : -0.05f)),
                ("Fly on", "You've got a flight plan and a clean conscience.", "right-arrow", () => { if (what == 1) { flyShake = 1.3f; PlayClip(Resources.Load<AudioClip>("PocketPet/Audio/guns/fifty_1"), 0.4f); TurnBack(false); Settled("They put a line of tracer across your nose. You're going home, and you're going to have a talk with somebody.", -0.8f, Hud.Coral, -0.2f); } else Settled(what == 0 ? "They followed you all the way down and wrote you up." : "The sign drooped a bit. Row 22 cried a bit.", what == 0 ? -0.3f : -0.2f); })));
        }

        /// It isn't always trouble.
        void SomethingNice()
        {
            int what = Truth(7); switch (what)
            {
                case 0: Choice("Cabin crew", "ring", "\"There's somebody in 18A with a ring in their sock. They want to borrow your speaker.\"", ("Give it to them", "All yours, son. Or daughter. Whoever you are.", "megaphone", () => { bool yes = Luck() < 0.82f; if (yes) PlayClip(Resources.Load<AudioClip>("PocketPet/Holiday/cheer"), 0.35f); Settled(yes ? "Yes! They heard the yes in the cockpit without the speaker." : "A long silence. Then: \"Can we talk about this on the ground?\"", yes ? 0.8f : -0.05f, null, yes ? 0.1f : 0); }), ("Do it yourself", "You've got the voice for it.", "pilot", () => { PlayClip(Resources.Load<AudioClip>("PocketPet/Holiday/cheer"), 0.3f); Settled("You got the name wrong. They said yes anyway.", 0.6f); }), ("Not today", "It's a speaker, not a stage.", "cross-mark", () => Settled("They did it in the aisle, on one knee, during the drinks. You missed it.", -0.05f))); break;
                case 1: Choice("Cabin crew", "pilot", "\"A gentleman back here flew these in the sixties. He's ninety. He's only asking to look.\"", ("Bring him up", "The jump seat's free.", "chair", () => Settled(Pick("He put one hand on the lever and didn't say anything for ten minutes. Then he fixed your trim.", "He called every checkpoint before the screen did."), 0.5f, null, 0.08f)), ("Send him a hat", "Yours. You've got another one.", "saluting-face", () => Settled("He wore it off the plane. He wore it through the whole airport.", 0.35f)), ("Rules are rules", "The door stays shut.", "locked", () => Settled("\"Quite right,\" he said. He'd have said the same.", -0.05f))); break;
                case 2: Choice("Out the window", "sparkles", FlyDark > 0.4f ? "Green light, all the way up the sky, like somebody shaking out a sheet." : "Your own shadow on the clouds, with a whole round rainbow around it.", ("Wake them up", "They'll thank you.", "megaphone", () => Settled(Luck() < 0.8f ? "Everybody on one side of the plane. You had to trim for it." : "Half of them thanked you.", 0.45f)), ("Dim the lights", "Let whoever's awake have it.", "crescent-moon", () => Settled("Eleven people saw it. They'll know each other by it forever.", 0.35f)), ("Keep it", "This one's yours.", "eyes", () => { Save.needs[(int)Need.Fun] = Mathf.Min(100, Save.needs[(int)Need.Fun] + 40); Settled("You didn't tell anybody. You'll tell somebody one day.", 0); })); break;
                case 3: Choice("Cabin crew", "microphone", "\"There's a band in the back. They want to play.\"", ("Let them", "One song.", "guitar", () => Settled("It was eleven songs. Somebody danced with the drinks cart.", Luck() < 0.75f ? 0.6f : 0.1f)), ("Turn up the engines", "Nobody'll hear them back there.", "chart-increasing", () => Settled("They played along with the engines. It was better that way, honestly.", 0.25f)), ("Not on my plane", "People are sleeping.", "sleeping-face", () => Settled("They hummed. The whole flight. In harmony.", -0.1f))); break;
                case 4: Choice("Cabin crew", "shortcake", "\"It's somebody's hundredth birthday in row 2. She says she'd like to go faster.\"", ("Go faster", "Happy birthday.", "chart-increasing", () => { if (aloft != null) aloft.Long = Mathf.Max(aloft.T + 2, aloft.Long - 8); Settled("She clapped at every bump and asked for another. You're early.", 0.5f); }), ("Get them singing", "All of them. In time, if possible.", "megaphone", () => Settled("Not in time. She conducted.", 0.55f)), ("Send her champagne", "On the captain.", "bottle-with-popping-cork", () => Settled("She had two. She's telling row 3 about 1951.", 0.35f))); break;
                case 5: Choice("Cabin crew", "teddy-bear", "\"A little one's lost a bear. It was with them at the gate.\"", ("Radio back", "Somebody on the ground's got it.", "microphone", () => Settled("It's flying out on the next one. First class, seat belt on.", 0.6f, null, 0.08f)), ("Look for it", "Under every seat, if you have to.", "eyes", () => Settled(Luck() < 0.6f ? "Row 27, sitting up, looking out of the window." : "Not here. But they've got a captain on their hands and knees, and it helped.", 0.45f)), ("Give them your wings", "The little gold ones.", "military-medal", () => Settled("They're a pilot now. They've told everyone.", 0.5f))); break;
                default: Choice("Up front", "airplane", "Another plane's coming the other way, level with you, silver in the sun. It flashes its lights, twice.", ("Flash back", "Twice.", "light-bulb", () => Settled("Six hundred people went past each other at a thousand miles an hour, and somebody waved.", 0.15f)), ("Race it", "It's going the other way. You'll win.", "racing-car", () => Settled("You won.", 0.1f)), ("Say hello", "They're on the radio.", "microphone", () => Settled(Pick("\"Nice paint.\" You didn't stop smiling until the coast.", "\"It's bumpy behind us, friend.\" You went a bit lower, and it was smooth all the way."), 0.3f))); break;
            }
        }

        // ---------- In time ----------

        readonly List<(float at, Action go)> later = new List<(float, Action)>();
        /// In a little while, as long as you're still up here.
        void Then(float seconds, Action go) => later.Add((Time.unscaledTime + seconds, go));
        void LaterTick() { for (int i = later.Count - 1; i >= 0; i--) { if (!InPlane && !InCabin) { later.RemoveAt(i); continue; } if (Time.unscaledTime < later[i].at || Hud.Busy) continue; var go = later[i].go; later.RemoveAt(i); go(); } }

        /// A ring closes on a circle, again and again: tap when they meet. done gets how well it went, 0 to 1.
        void Rhythm(int n, float every, float wild, string icon, string word, Action<float> done) { if (beatRing != null) Destroy(beatRing.gameObject); beatRing = BeatRing.Open(Hud.Safe, n, every, wild, icon, word, k => { beatRing = null; done(k); }); if (beatsAuto >= 0) beatRing.Auto = beatsAuto; }
        BeatRing beatRing; float beatsAuto = -1;
    }

    public class BeatRing : MonoBehaviour
    {
        RectTransform ring, core; Image ringArt, coreArt; Text left; int beats, at; float every, wild, clock, gap, good; Action<float> done; bool hit; public float Auto = -1;
        public static BeatRing Open(Transform on, int beats, float every, float wild, string icon, string word, Action<float> done)
        {
            var back = Ui.Panel("Beat", on, new Color(0.03f, 0.05f, 0.09f, 0.35f), false); back.sprite = null; Ui.Stretch(back.rectTransform); var b = back.gameObject.AddComponent<BeatRing>(); b.beats = beats; b.every = every; b.wild = wild; b.done = done; var mid = new Vector2(0.5f, 0.5f); var press = back.gameObject.AddComponent<Button>(); press.transition = Selectable.Transition.None; press.onClick.AddListener(b.Tap);
            b.coreArt = Ui.Panel("Core", back.transform, Color.white, true); b.coreArt.type = Image.Type.Simple; b.coreArt.raycastTarget = false; b.core = b.coreArt.rectTransform; Ui.Place(b.core, mid, mid, new Vector2(0, -20), new Vector2(200, 200)); Hud.Art(b.core, ActIcons.Art(icon), Vector2.zero, 120);
            b.ringArt = Ui.Rect("Ring", back.transform).gameObject.AddComponent<Image>(); b.ringArt.sprite = Icons.Ring(0.07f); b.ringArt.raycastTarget = false; b.ring = b.ringArt.rectTransform; Ui.Place(b.ring, mid, mid, new Vector2(0, -20), new Vector2(210, 210));
            var t = Ui.Label("Word", back.transform, word, 38, Color.white, true, TextAnchor.MiddleCenter); Ui.Place(t.rectTransform, mid, mid, new Vector2(0, 170), new Vector2(900, 60)); b.left = Ui.Label("Left", back.transform, beats.ToString(), 30, Hud.Muted, true, TextAnchor.MiddleCenter); Ui.Place(b.left.rectTransform, mid, mid, new Vector2(0, -180), new Vector2(200, 50)); b.Next(0.7f); return b;
        }
        void Next(float extra) { clock = 0; hit = false; gap = every * (1 + UnityEngine.Random.Range(-wild, wild) * 1.6f) + extra; }
        void Tap()
        {
            if (hit || at >= beats) return; hit = true; float off = Mathf.Abs(clock - gap) / Mathf.Max(0.25f, every); float k = Mathf.Clamp01(1.25f - off * 2.6f); good += k; core.localScale = Vector3.one * (k > 0.5f ? 0.86f : 0.95f); coreArt.color = k > 0.5f ? Hud.Mint : k > 0.15f ? Hud.Gold : Hud.Coral; Haptics.Hit(0.3f + k * 0.5f); Life.Sfx(k > 0.5f ? "ui_pluck_001" : "impactSoft_medium_000", 0.5f);
        }
        void Update()
        {
            clock += Mathf.Min(Time.unscaledDeltaTime, 0.1f); float u = clock / gap; ring.localScale = Vector3.one * Mathf.LerpUnclamped(2.6f, 1, Mathf.Min(u, 1.25f)); ringArt.color = hit ? new Color(1, 1, 1, 0.15f) : new Color(1, 1, 1, Mathf.Clamp01(u * 1.6f)); core.localScale = Vector3.Lerp(core.localScale, Vector3.one, Time.unscaledDeltaTime * 9); if (!hit) coreArt.color = Color.Lerp(coreArt.color, Color.white, Time.unscaledDeltaTime * 8);
            if (Auto >= 0 && !hit && clock >= gap * Mathf.Lerp(0.55f, 1, Auto)) Tap(); if (clock < gap + every * 0.34f) return; if (++at >= beats) { float k = good / beats; Destroy(gameObject); done(k); return; } left.text = (beats - at).ToString(); Next(0);
        }
    }
}
