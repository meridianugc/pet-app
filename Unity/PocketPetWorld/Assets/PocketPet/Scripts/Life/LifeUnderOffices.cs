using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Levels 3 and 4: the ways between them, the yellow halls that move, and the people in robes. Put a robe on and
    /// nobody looks at you; without one the guards do. The five offices that aren't on any door each open their own way.
    public partial class Life
    {
        const int RobeTop = Workplace.RobeColor;
        bool InRobe => Dressed && Save.top == RobeTop;

        /// On the Commission's floor, where people shoot back. The police don't come down here.
        bool UnderFight => under != null && ShopIn == under && (under.UnderLevel == 4 || under.UnderLevel == 8) && !under.Unfinished;

        // ---------- The crawl ----------

        /// Your eyes in the vent: low, looking the way you crawl, rocking from hand to hand.
        void VentEyes(Vector3 at, float yaw, float gone, float pitch = 3)
        {
            Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Rig.Cam.nearClipPlane = 0.05f; Rig.Cam.fieldOfView = 68; Rig.Focus = at;
            float beat = gone * 5.2f; Rig.Cam.transform.SetPositionAndRotation(at + Quaternion.Euler(0, yaw, 0) * new Vector3(Mathf.Sin(beat) * 0.035f, Mathf.Abs(Mathf.Cos(beat)) * 0.03f, 0), Quaternion.Euler(pitch, yaw + Mathf.Sin(beat) * 1.6f, Mathf.Sin(beat) * 1.8f));
        }

        IEnumerator Crawl(int level)
        {
            if (garageRide) yield break;
            BeginUnderRide(); var from = under; var hole = from.St["vent"]; var mouth = new Vector3(from.O.x + 0.1f, 0.62f, hole.Stand.z); float face = hole.Face; StartCoroutine(BuildWay("undervent"));
            yield return Walk(hole.Stand); var eye = Rig.Cam.transform.position; if (!CameraRig.FirstPerson) eye = You.transform.position + Vector3.up * 1.6f;
            AirSounds.Under("vent", 0.8f); You.Look.gameObject.SetActive(false); float t0 = Time.time;
            yield return Over(0.9f, t => { float k = Mathf.SmoothStep(0, 1, t); VentEyes(Vector3.Lerp(eye, mouth, k), Mathf.LerpAngle(Rig.Yaw, face, Mathf.Min(1, t * 2)), 0, Mathf.Sin(k * Mathf.PI) * 24 + 3); });
            while (underWay == null || underWay.Unfinished) yield return null;
            NowIn(underWay); Underground = true; PlanUnder(level); var mid = underWay.O + new Vector3(4, 0.56f, 40); float gone = 0, v = 0; bool stop = false, said = false;
            while (!stop)
            {
                float dt = Mathf.Min(Time.deltaTime, 0.1f); gone += dt; stop = gone > UnderRideLeast && UnderReady; v = Mathf.MoveTowards(v, 1.5f, dt * 2);
                underWay.SlideShaft(v * dt); VentEyes(mid, 0, gone); AirSounds.Ride("crawl", 0.7f); if (!said && gone > 2) { said = true; Hud.Say(level == 3 ? "Something's humming up ahead." : "It smells like old suitcases.", Hud.Gold, 2.5f); }
                yield return null;
            }
            AirSounds.Ride("crawl", 0); var outAt = under.St["vent"]; NowIn(under); float back = outAt.Face + 180; mouth = new Vector3(under.O.x + 0.1f, 0.62f, outAt.Stand.z); var stand = outAt.Stand + Quaternion.Euler(0, back, 0) * Vector3.forward * 0.6f;
            AirSounds.Under("vent", 0.6f);
            yield return Over(1.0f, t => { float k = Mathf.SmoothStep(0, 1, t); VentEyes(Vector3.Lerp(mouth, stand + Vector3.up * 1.6f, k), back, 0, Mathf.Sin(k * Mathf.PI) * -8 + 3); });
            You.Look.gameObject.SetActive(true); UnderStand(under, stand, back); Arrived(level); garageRide = false; TakeDown(ref underWay); _ = t0;
        }

        // ---------- The flooded stairs ----------

        IEnumerator FloodDown() => WindDown("stairs", Vector3.back * 1.0f, "underflood", 4, "flood", "flood", "splash");
        IEnumerator FloodUp() { AirSounds.Under("splash", 0.6f); return WindUp("flood", Vector3.zero, "underflood", 3, "stairs", "flood", null); }

        /// Down a winding stair from one level to the next, round as many times as it takes. step is a pace through the door you leave by.
        IEnumerator WindDown(string door0, Vector3 step, string id, int level, string door1, string sound, string arrive)
        {
            if (garageRide) yield break;
            BeginUnderRide(); var door = under.St[door0]; StartCoroutine(BuildWay(id));
            yield return Walk(door.Stand); yield return Walk(door.Stand + step, 2); while (underWay == null || underWay.Unfinished) yield return null;
            var d = underWay.Corner(1) - underWay.Corner(0); float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            Hop(underWay, underWay.Corner(0), Mathf.DeltaAngle(You.transform.eulerAngles.y, yaw), 0); Rig.Yaw = yaw; Rig.Snap(); Underground = true; PlanUnder(level); AirSounds.Ride(sound, 0.8f);
            int last = -1; float gone = 0;
            for (int n = 0; ; n++)
            {
                if (n == 4) { n = 0; if (last > 0) last -= 4; OnFlight(underWay, 0); Rig.Snap(); }
                if (last < 0 && UnderReady && gone > 1.5f) { last = n + 2; underWay.DoorAt(last); }
                float t0 = Time.time; yield return Leg(underWay, n, n + 1, last == n + 1 ? 0 : 1); gone += Time.time - t0; if (last == n + 1) break;
            }
            WalkInto(under, under.St[door1]); Arrived(level); AirSounds.Ride(sound, 0); if (arrive != null) AirSounds.Under(arrive, 0.7f); garageRide = false; TakeDown(ref underWay);
        }

        IEnumerator WindUp(string door0, Vector3 step, string id, int level, string door1, string sound, string arrive)
        {
            if (garageRide) yield break;
            BeginUnderRide(); var door = under.St[door0]; StartCoroutine(BuildWay(id));
            yield return Walk(door.Stand); if (step != Vector3.zero) yield return Walk(door.Stand + step, 2); while (underWay == null || underWay.Unfinished) yield return null;
            LeaveOffices(); var d = underWay.Corner(2) - underWay.Corner(3); float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            Hop(underWay, underWay.Corner(3), Mathf.DeltaAngle(You.transform.eulerAngles.y, yaw), -Workplace.FlightDrop * 3); Rig.Yaw = yaw; Rig.Snap(); PlanUnder(level); AirSounds.Ride(sound, 0.8f);
            int last = -99; float gone = 0;
            for (int n = 3; ; n--)
            {
                if (n == 1) { n = 5; if (last > -99) last += 4; OnFlight(underWay, 5); Rig.Snap(); }
                if (last == -99 && UnderReady && gone > 1.5f) { last = n - 2; if (last < 1) last = 1; underWay.DoorUp(last); }
                float t0 = Time.time; yield return Leg(underWay, n, n - 1, last == n - 1 ? 0 : 1); gone += Time.time - t0; if (last == n - 1) break;
            }
            WalkInto(under, under.St[door1]); Arrived(level); AirSounds.Ride(sound, 0); if (arrive != null) AirSounds.Under(arrive, 0.7f); garageRide = false; TakeDown(ref underWay);
        }

        // ---------- The Back Rooms ----------

        Image blackout; bool lightsOut;

        void WireBackRooms(Workplace w)
        {
            w.St["vent"].Add(new Act { Name = "Crawl into the vent", Minutes = 0, OnDone = l => l.StartCoroutine(l.Crawl(2)) });
            w.St["stairs"].Add(new Act { Name = "Go down the stairs", Door = true, Dial = true, Minutes = 0, OnDone = l => l.StartCoroutine(l.FloodDown()) });
            w.Halls.SendAway(You.transform.position); lightsOut = false;
        }

        void BackRoomsTick()
        {
            var h = under.Halls; if (h == null) return;
            if (h.Hunting && Save.First("undertall")) Hud.Say("Don't let it reach you.", Hud.Coral, 3);
            if (h.Caught && !lightsOut) StartCoroutine(LightsOut(under));
        }

        /// It got to you. Every light goes out at once, and when they come back you're where you started.
        IEnumerator LightsOut(Workplace w)
        {
            lightsOut = true; AirSounds.Under("breaker", 1); Buzz(); You.ResetAll(); You.Drive(Vector3.zero);
            blackout = Ui.Panel("Lights out", Hud.Root, Color.black); blackout.sprite = null; blackout.raycastTarget = true; Ui.Stretch(blackout.rectTransform); blackout.transform.SetAsLastSibling();
            yield return new WaitForSeconds(0.9f);
            if (w != null && ShopIn == w)
            {
                var to = w.St["vent"].Stand + Vector3.right * 0.6f; You.Place(Flat(to), 90); w.Halls.SendAway(to); Rig.Yaw = 90; Rig.Focus = to; Rig.Snap(); AirSounds.Under("tubes", 0.8f);
            }
            for (int i = 0; i < 3; i++) { blackout.enabled = false; yield return new WaitForSeconds(0.07f); blackout.enabled = i < 2; yield return new WaitForSeconds(0.09f); }
            Destroy(blackout.gameObject); blackout = null; lightsOut = false; if (w != null && w.Halls != null) w.Halls.Caught = false;
            Hud.Say(Save.First("undertaken") ? "You were just here. Weren't you just here?" : "Back at the vent. Again.", Hud.Gold, 3);
        }

        // ---------- The robe ----------

        void PutOnRobe()
        {
            if (InRobe) return; HangUpVest();
            Save.underTop = Save.top; Save.underBottom = Save.bottom; Save.top = Save.bottom = RobeTop; You.Restyle(Save); Robe.On(You.Look, false, Member ? "#23325C" : null, Member ? "#B98E3E" : null); AirSounds.Under("cloth", 0.8f); Calmed();
            Hud.Say("Hood up. Walk slowly. Look like you know a secret.", Hud.Gold, 3.5f);
        }

        // ---------- The Commission ----------

        static readonly (string id, string act, string sound, string found)[] Hiding =
        {
            ("chairman", "Pull the red book", "stone", "The Chairman's office. Six portraits, and they all turned to look."),
            ("listening", "Pull the middle mop", "latch", "The Listening Room. Every phone in the city, on tape."),
            ("weather", "Press D7", "breaker", "The Weather Room. So that's who decides."),
            ("lost", "Open locker 13", "latch", "Lost and Found. Everything the airport ever \"lost\"."),
            ("yours", "Open the door", "door", "It's your office. Somebody has been dusting it."),
        };

        int FirstHidden { get { for (int i = 0; i < 4; i++) if ((Save.underOffices >> i & 1) == 0) return i; return 0; } }
        int OfficesFound { get { int n = 0; for (int i = 0; i < 4; i++) if ((Save.underOffices >> i & 1) != 0) n++; return n; } }

        void WireCommission(Workplace w)
        {
            w.St["flood"].Add(new Act { Name = "Go up the flooded stairs", Door = true, Dial = true, Minutes = 0, OnDone = l => l.StartCoroutine(l.FloodUp()) });
            w.St["robes"].Add(new Act { Name = "Put on a robe", Minutes = 1, Blocked = s => InRobe ? "You're wearing one" : null, OnDone = l => l.PutOnRobe() });
            w.St["robes"].Add(new Act { Name = "Hang the robe back up", Minutes = 1, Blocked = s => InRobe ? null : "You aren't wearing one", OnDone = l => { l.HangUpVest(); AirSounds.Under("cloth", 0.7f); } });
            w.St["book"].Add(new Act { Name = "Sign the guest book", Minutes = 1, OnDone = l => l.GuestBook() });
            w.St["map"].Add(new Act { Name = "Follow the red lines", Minutes = 1, OnDone = l => l.Toast("Tunnels. One goes to Pinecrest, one to Silver Bay, one all the way across the sea. And one stops right under your house.") });
            w.EmptyChair.Add(new Act { Name = "Take the empty chair", Minutes = 0, Blocked = s => !InRobe && !FreeBelow ? "Nine hoods turn around. You'd need a robe." : councilGone ? "The meeting's over." : s.underVoteDay == s.day ? "One vote a day. Even here." : null, OnDone = l => l.VoteDial(w) });
            if (Member) w.EmptyChair.Add(new Act { Name = "Ask for a favor", Minutes = 0, Blocked = s => councilGone ? "The meeting's over." : s.day - s.underFavorDay < EndWait ? "One a week. They do keep count of that." : null, OnDone = l => l.FavorDial(w) });
            w.St["story-lost"].Add(new Act { Name = "Take the crown", Minutes = 1, Anim = "pickup", Loop = false, Blocked = s => s.kingCrown > 0 ? "Just a warm cushion and a tag" : !s.kingMet ? "It's too warm to hold for long. Somebody must be missing it." : null, OnDone = l => l.TakeCrown(w) });
            for (int i = 0; i < Hiding.Length; i++)
            {
                int n = i; var h = Hiding[i]; var s = w.Secrets.Find(x => x.Id == h.id);
                w.St["hide-" + h.id].Add(new Act { Name = h.act, Minutes = 0, Blocked = _ => !s.Shut ? "It's open" : n == 4 && OfficesFound < 4 ? "Locked. The paint under your name is years old. Find the other four rooms first." : null, OnDone = l => l.StartCoroutine(l.OpenSecret(w, s, n)) });
                w.St["story-" + h.id].Add(new Act { Name = n switch { 0 => "Read the first page", 1 => "Pull the oldest tape", 2 => "Read the board", 3 => "Read the tag", _ => "Open your file" }, Minutes = 1, OnDone = l => l.ReadStory(n) });
            }
            w.St["file0"].Add(new Act { Name = "Read the ledger", Minutes = 1, OnDone = l => PaperPanel.Open(l, "THE TREASURER'S LEDGER", "", "One tunnel, flooded .......... $90 million\nFive buildings, buried ...... $140 million\nOne bag machine, haunted ... $230 million\nLettuce, forty years ........... $11 million\nOne jet. DO NOT WRITE DOWN.", "Balance: nobody has ever asked.", -1) });
            for (int i = 0; i < 2; i++) { int n = i; w.St["safe" + i].Add(new Act { Name = "Crack the safe", Minutes = 0, Blocked = s => s.day - s.underSafeDay[n] < 7 ? "Cleaned out. They fill it up again every week." : null, OnDone = l => SafePanel.Open(l, () => l.StartCoroutine(l.SafeOpens(w, n))) }); }
            w.St["calls"].Add(new Act { Name = "Plug in and listen", Minutes = 2, OnDone = l => l.StartCoroutine(l.PlayCall(Calls[l.Save.underCalls++ % Calls.Length], w.St["calls"].Touch ?? w.St["calls"].Stand)) });
            w.St["tapes"].Add(new Act { Name = "Put on the headphones", Minutes = 2, OnDone = l => l.StartCoroutine(l.PlayCall(Tapes[l.Save.underTapes++ % Tapes.Length], w.St["tapes"].Touch ?? w.St["tapes"].Stand)) });
            w.St["redphone"].Add(new Act { Name = "Answer the red phone", Minutes = 1, OnDone = l => l.StartCoroutine(l.PlayCall(RedCalls[l.Save.underRed++ % RedCalls.Length], w.St["redphone"].Stand)) });
            w.St["screens"].Add(new Act { Name = "Watch the cameras", Minutes = 1, OnDone = l => { l.seeGuards = Time.time + 45; Sfx("ui_select_003", 0.4f); Hud.Say("Now you know where they are.", Hud.Mint, 2.5f); } });
            w.St["weather"].Add(new Act { Name = "Pull a weather lever", Minutes = 0, OnDone = l => l.WeatherDial() });
            w.St["lostloot"].Add(new Act { Name = "Take something nobody's looking for", Minutes = 1, Anim = "pickup", Loop = false, Blocked = s => s.underLostDay == s.day ? "One a day. They do count, slowly." : null, OnDone = l => { l.Save.underLostDay = l.Save.day; l.FoundInBag(l.Save.day * 17 + 3, true); } });
            SetUpGuards(w); councilGone = false; councilLine = 0; councilAt = Time.time + 4; ringAt = Time.time + 25; intruder = false;
        }

        IEnumerator OpenSecret(Workplace w, Workplace.Secret s, int n)
        {
            AirSounds.Under(Hiding[n].sound, 0.8f); Buzz();
            if (n == 4) yield return Over(0.9f, t => { if (w == null) return; w.SwingYours(t); w.SlideSecret(s, t); });
            else yield return Over(1.7f, t => { if (w != null) w.SlideSecret(s, t); });
            if ((Save.underOffices >> n & 1) != 0) yield break;
            Save.underOffices |= 1 << n; Save[Need.Fun] += 20; Sfx("jingle_skill", 0.6f); Toast(Hiding[n].found + (n < 4 ? " " + OfficesFound + " of 5." : ""));
        }

        static readonly (string title, string text, string foot)[] Stories =
        {
            ("MINUTES, FIRST MEETING", "We did not dig the tunnels under the new airport. We found them. They were warm, they were lit, and somebody had left the kettle on.\n\nMotion to build an airport on top so that nobody looks down. Carried, nine to nothing. The tenth chair did not vote.", "Page 1 of 5"),
            ("TAPE 1, SIDE A", "\"...so I tell him, the baggage machine isn't broken. It keeps sending the bags DOWN. All of them. Every time.\"\n\n\"Down where?\"\n\n\"That's what I asked. He said, 'To whoever's hungry.' And hung up.\"", "Page 2 of 5"),
            ("DELAYS WE DECIDED ON", "Fog: when the big hangar door is open.\nSnow: when the long train runs.\nHail: birthdays.\nClear skies: never on the day the jet comes home.\n\nNobody upstairs has ever asked why the storms are always on time.", "Page 3 of 5"),
            ("PROPERTY TAG 0001", "One crown. Very old. Found in the deepest tunnel, on the first day, still warm.\n\nOwner: says he will come up and get it himself.\n\nDo not polish. He can tell.", "Page 4 of 5"),
        };

        void ReadStory(int n)
        {
            bool fresh = (Save.underStory >> n & 1) == 0; Save.underStory |= 1 << n; if (fresh) { Save[Need.Fun] += 15; Sfx("jingle_skill", 0.5f); }
            string you = DoorNameNow; if (n < 4) PaperPanel.Open(this, Stories[n].title, "", Stories[n].text, Stories[n].foot, 10 + n);
            else PaperPanel.Open(this, "PERSONNEL FILE: " + you.ToUpperInvariant(), "", "Walks everywhere they shouldn't. Asks good questions. Talks to the gargoyle, and the gargoyle talks back.\n\nHe has read this file twice. He would like to meet you. Four more floors. Bring the photos.\n\nThe tenth chair is yours if you want it. It always was.", "Page 5 of 5", 14);
        }

        string DoorNameNow => string.IsNullOrEmpty(Save.name) ? "You" : Save.name;

        void GuestBook()
        {
            bool first = Save.First("underbook");
            PaperPanel.Open(this, "GUESTS", "", "The Mayor, 1995\nA man in a grey suit, 1996, 1997, 1998\nThe other Mayor, 2003\nMarge (looking for a mop), 2011\nSomebody with a tail, no date\n" + DoorNameNow + ", 1995", first ? "That's your handwriting. You've never been here before." : "It's still your handwriting.", -1);
        }

        IEnumerator SafeOpens(Workplace w, int n)
        {
            Save.underSafeDay[n] = Save.day; AirSounds.Under("latch", 1); Buzz(); yield return Over(1.3f, t => { if (w != null) w.SwingSafe(n, t); });
            bool first = Save.First("undersafe" + n); int cash = n == 0 ? first ? 4000 : 900 : first ? 6500 : 1400; Earn(cash, "The Commission's safe"); Burst(You.Head, Hud.Gold); Sfx("jingle_skill", 0.6f);
            if (n == 1 && first) { Save.underIronKey = true; Toast("$" + cash.ToString("N0") + ", and a heavy iron key with a 5 on it. It doesn't fit anything. Yet."); } else Toast("$" + cash.ToString("N0") + " in old bills" + (first ? ", and a gold pin shaped like a lizard." : "."));
        }

        // ---------- The vote and the weather ----------

        static GameObject Prop(Transform p, Action<Kit> make) { var k = new Kit(); make(k); return k.Build(p, "Prop", false); }

        void VoteDial(Workplace w)
        {
            var seat = w.EmptyChair; var red = Shapes.Mat(Shapes.Hex("#C8322B"), 0.4f); var steel = Shapes.Mat(Shapes.Hex("#AEB6BF"), 0.7f); var white = Shapes.Mat(Shapes.Hex("#EEF1F4"), 0.2f); var blue = Shapes.Mat(Shapes.Hex("#3C7DD9"), 0.4f);
            var items = new List<RadialDial.Item>
            {
                new RadialDial.Item { Label = "Lose more bags", Sub = "Three swaps a day in Bag Works until tomorrow.", ModelKey = "votebag", Model = p => Prop(p, k => Luggage.Add(k, Luggage.Kind.Shell, 1, Vector3.zero, Quaternion.identity)), Pick = () => Voted(w, 0) },
                new RadialDial.Item { Label = "Raise parking", Sub = "Everyone at the table gets an envelope.", ModelKey = "votepark", Model = p => Prop(p, k => { k.Tube(steel, Vector3.zero, Vector3.up * 1.1f, 0.05f, 12); k.Box(steel, new Vector3(0, 1.28f, 0), new Vector3(0.34f, 0.4f, 0.2f), 0, 0.5f); k.Dome(steel, new Vector3(0, 1.48f, 0), 0.17f, 0.16f, 14, 5); k.Box(red, new Vector3(0, 1.34f, 0.105f), new Vector3(0.22f, 0.14f, 0.02f), 0, 0.5f, true, true); }), Pick = () => Voted(w, 1) },
                new RadialDial.Item { Label = "Blame the weather", Sub = "It rains until midnight. Every flight is late.", ModelKey = "votecloud", Model = p => Prop(p, k => { foreach (var (x, y, r) in new[] { (-0.3f, 0.6f, 0.26f), (0f, 0.66f, 0.36f), (0.32f, 0.6f, 0.24f) }) k.Dome(white, new Vector3(x, y, 0), r, r, 16, 6); k.Box(white, new Vector3(0, 0.57f, 0), new Vector3(0.95f, 0.08f, 0.4f), 0, 0.5f, true, true); for (int i = 0; i < 5; i++) k.Tube(blue, new Vector3(-0.32f + i * 0.16f, 0.46f, 0), new Vector3(-0.36f + i * 0.16f, 0.16f + i % 2 * 0.1f, 0), 0.022f, 6); }), Pick = () => Voted(w, 2) },
            };
            _ = seat; Hud.OpenDial("All in favor?", items, new RadialDial.Options { Icon = "crown", Text = "Nine hoods turn to the tenth chair." });
        }

        void Voted(Workplace w, int n)
        {
            Save.underVoteDay = Save.day; Save.underVote = n; Save[Need.Fun] += 15; AirSounds.Under("gavel", 0.9f); councilAt = Time.time + 6;
            if (n == 1) Earn(600, "The Commission's envelope"); if (n == 2) SetSky(0.75f);
            var says = w.Members.Count > 0 ? w.Members[0] : null; NpcLine(says, n == 0 ? "Carried. The bags go down." : n == 1 ? "Carried. Nobody reads the sign anyway." : "Carried. Tell the Weather Room.", 4);
        }

        void SetSky(float rain) { Save.underSky = rain; Save.underSkyDay = Save.day; }

        /// What the lever says holds until midnight, up there as well.
        void SkyTick() { if (Shooting && OnlyShots != null && !OnlyShots.Contains("under")) return; if (Save.underSkyDay == Save.day && Save.underSky >= 0) { Weather.Force = Save.underSky; skySet = true; } else if (skySet) { skySet = false; Weather.Force = -1; } }
        bool skySet;

        void WeatherDial()
        {
            var sun = Shapes.Glow(Shapes.Hex("#FFC93C")); var grey = Shapes.Mat(Shapes.Hex("#7D8894"), 0.2f); var white = Shapes.Mat(Shapes.Hex("#EEF1F4"), 0.2f); var blue = Shapes.Mat(Shapes.Hex("#3C7DD9"), 0.4f);
            void Cloud(Kit k, Material m) { foreach (var (x, y, r) in new[] { (-0.3f, 0.6f, 0.26f), (0f, 0.66f, 0.36f), (0.32f, 0.6f, 0.24f) }) k.Dome(m, new Vector3(x, y, 0), r, r, 16, 6); k.Box(m, new Vector3(0, 0.57f, 0), new Vector3(0.95f, 0.08f, 0.4f), 0, 0.5f, true, true); }
            RadialDial.Item It(string name, string sub, float rain, Action<Kit> make) => new RadialDial.Item { Label = name, Sub = sub, ModelKey = "sky" + name, Model = p => Prop(p, make), Pick = () => { SetSky(rain); AirSounds.Under("breaker", 0.9f); Buzz(); Toast(rain > 0.7f ? "A storm. Every flight just became tomorrow's problem." : rain > 0 ? "Drizzle. Every flight is forty minutes late, and it was you." : "Clear skies. A hundred gates just cheered."); } };
            Hud.OpenDial("Until midnight", new List<RadialDial.Item>
            {
                It("Clear skies", "Everything leaves on time. Suspicious.", 0, k => { k.Dome(sun, new Vector3(0, 0.6f, 0), 0.3f, 0.3f, 18, 8); k.Dome(sun, new Vector3(0, 0.6f, 0), 0.3f, -0.3f, 18, 8); for (int i = 0; i < 8; i++) { var d = Quaternion.Euler(0, 0, i * 45) * Vector3.up; k.Tube(sun, new Vector3(0, 0.6f, 0) + d * 0.38f, new Vector3(0, 0.6f, 0) + d * 0.55f, 0.03f, 6); } }),
                It("Drizzle", "Forty minutes late, all of them.", 0.45f, k => { Cloud(k, white); for (int i = 0; i < 4; i++) k.Tube(blue, new Vector3(-0.26f + i * 0.18f, 0.44f, 0), new Vector3(-0.29f + i * 0.18f, 0.26f, 0), 0.02f, 6); }),
                It("Storm", "Nobody's going anywhere.", 1, k => { Cloud(k, grey); foreach (var s in new[] { 1, -1 }) { var f = new Vector3(0, 0, 0.02f * s); k.Tube(sun, new Vector3(0.05f, 0.5f, 0) + f, new Vector3(-0.08f, 0.3f, 0) + f, 0.035f, 5); k.Tube(sun, new Vector3(-0.08f, 0.3f, 0) + f, new Vector3(0.06f, 0.28f, 0) + f, 0.03f, 5); k.Tube(sun, new Vector3(0.06f, 0.28f, 0) + f, new Vector3(-0.06f, 0.02f, 0) + f, 0.025f, 5); } }),
            }, new RadialDial.Options { Icon = "cloud" });
        }

        // ---------- Phone calls ----------

        static readonly string[][] Calls =
        {
            new[] { "Tower to Commission. We have a small problem.", "How small?", "It has scales, and it's in the gift shop.", "Close the gift shop." },
            new[] { "Hi, I lost a blue suitcase, in March.", "Yes, ma'am. We know exactly where it is.", "Oh! Wonderful. Where?", "We can't tell you that." },
            new[] { "Is the bookcase in the library still sticking?", "Only the red book. You have to pull it like you mean it.", "The Chairman says stop pulling it.", "The Chairman should fix his door." },
            new[] { "Break room. The machine ate my dollar again.", "Which button?", "D7.", "Nobody presses D7, Gary. That's not a snack." },
            new[] { "Who keeps leaving mops in the listening room?", "Other way round. The room's behind the mops.", "...Is this line recorded?", "They're all recorded, Carl." },
            new[] { "Locker thirteen won't shut.", "It isn't a locker.", "Then whose lunch is in it?" },
        };

        static readonly string[][] Tapes =
        {
            new[] { "Row Motors, how can I help?", "Is my car ready?", "It was ready. Then somebody drove it through the car wash. Sideways." },
            new[] { "Hello, one large pizza, please.", "Address?", "You'll see a door that isn't there. Knock on it.", "...Same as last week, then." },
            new[] { "I'm telling you, the blue capybara blinked.", "Go to bed.", "It's three in the morning and it BLINKED." },
            new[] { "This is a test of the recording system.", "Why is there breathing?", "That's not us." },
        };

        static readonly string[][] RedCalls =
        {
            new[] { "Wrong floor." }, new[] { "He says four more. He says take the cart." }, new[] { "Is this the pizza place?", "No.", "Then who has my pizza?" }, new[] { "We can see you. Nice robe." },
        };

        int callOn;

        /// One end says a line, then the other. Walk away and you've hung up.
        IEnumerator PlayCall(string[] lines, Vector3 at)
        {
            int mine = ++callOn; AirSounds.Under("phone_up", 0.7f); yield return new WaitForSeconds(0.5f);
            for (int i = 0; i < lines.Length; i++)
            {
                if (mine != callOn || (Flat(You.transform.position) - Flat(at)).sqrMagnitude > 16) yield break;
                float len = 1.4f + lines[i].Length * 0.052f; var over = new Vector3(at.x, 1.75f, at.z); Hud.Reply(() => over, lines[i], len); Voice.Say(lines[i], i % 2 == 0, i % 2 == 0 ? 1 : 3, i % 2 == 0 ? 1.1f : 0.8f, 1, 0.8f);
                yield return new WaitForSeconds(len + 0.2f);
            }
            if (mine == callOn) AirSounds.Under("phone_down", 0.7f);
        }

        // ---------- The meeting ----------

        static readonly string[] Meeting =
        {
            "Item one. The robot upstairs is asking questions again.", "It's a gargoyle.", "It's a gargoyle with questions.",
            "Item two. Somebody signed the guest book twice.", "I sign it every day. Nobody reads it.",
            "Item three. The hum in the yellow halls. Did we do that?", "I thought you did that.", "...Item four.",
            "The third bookshelf sticks when it rains.", "Then stop making it rain, Harold.",
            "The buried buildings want their mail.", "They're buried.", "They're very polite about it.",
            "Who's bringing lettuce on Thursday?", "He doesn't want lettuce. He wants his crown back.", "Do NOT bring up the crown.",
            "Motion to move the photos again.", "One per floor. Taped. As he asked.", "Why does he want them found?", "He gets lonely.",
        };

        bool councilGone, intruder; int councilLine; float councilAt, ringAt, seeGuards;

        bool InChamber(Vector3 p) { p -= under.O; return p.x > 24 && p.x < 44 && p.z > 8 && p.z < 28; }

        void CommissionTick(float dt)
        {
            var w = under; var me = You.transform.position; w.LampTick(me, dt); var room = w.SecretAt(me); if (room != null && room.Id == "chairman") w.EyesFollow(You.Head);
            foreach (var c in w.Clouds) if (c != null) { var p = c.localPosition; c.localPosition = new Vector3(p.x, p.y + Mathf.Sin(Time.time * 0.7f + p.x * 4) * 0.0006f, p.z); }
            GuardMarks();
            // The meeting goes on whether you're in the room or just outside the door.
            if (!councilGone && w.Members.Count > 0 && Time.time > councilAt && You.Current == null && !Hud.Busy)
            {
                float far = Flat(me - (w.O + Workplace.TableAt)).magnitude; if (far < 13.5f)
                {
                    string line = Meeting[councilLine % Meeting.Length]; var who = w.Members[councilLine * 4 % w.Members.Count]; councilLine++; councilAt = Time.time + 2.2f + line.Length * 0.06f + (councilLine % 3 == 0 ? 2.5f : 0);
                    foreach (var m in w.Members) if (m != null && m != who) m.LookAt = who.transform.position + Vector3.up * 1.3f; NpcLine(who, line, 1.8f + line.Length * 0.055f);
                }
            }
            if (!councilGone && !ScoreOn && InChamber(me) && !InRobe && !FreeBelow) { if (!intruder) { intruder = true; councilAt = Time.time + 5; if (w.Members.Count > 2) NpcLine(w.Members[2], "Who let that in here without a hood?", 3); RadioCall(me); } } else if (!InChamber(me)) intruder = false;
            if (Time.time > ringAt) { ringAt = Time.time + 38; if (Flat(me - w.St["redphone"].Stand).sqrMagnitude < 150 && You.Current == null) AirSounds.Under("phone_ring", 0.6f); }
            if (!councilGone && firedAt > councilStart && Time.time - firedAt < 1) StartCoroutine(CouncilRuns(w));
        }
        float councilStart;

        /// Somebody fired a gun at the meeting. Robes up, everybody out, the way they planned it for forty years.
        IEnumerator CouncilRuns(Workplace w, bool keepChair = false)
        {
            councilGone = true; var goal = HouseGrid.ToCell(w.St["flood"].Stand); var go = new List<(Avatar who, List<Vector2Int> way, int at, float wait)>();
            for (int i = keepChair ? 1 : 0; i < w.Members.Count; i++)
            {
                var m = w.Members[i]; if (m == null || m.Limp) continue; var p = m.transform.position; p.y = 0; var cell = w.Grid.NearestWalkable(HouseGrid.ToCell(p - m.transform.forward * 1.2f), HouseGrid.ToCell(p)); m.transform.position = HouseGrid.ToWorld(cell); m.LookAt = null; Robe.On(m);
                go.Add((m, w.Grid.FindPath(cell, goal), 0, i * 0.12f)); m.Play("run", false, true); if (i % 4 == 3) yield return null;
            }
            if (!keepChair) NpcLine(go.Count > 0 ? go[0].who : null, "Meeting adjourned! Meeting adjourned!", 2.5f); float t = 0;
            while (w != null && go.Count > 0 && t < 25)
            {
                t += Time.deltaTime;
                for (int i = go.Count - 1; i >= 0; i--)
                {
                    var (who, way, at, wait) = go[i]; if (who == null || who.Limp) { go.RemoveAt(i); continue; } if (t < wait) continue;
                    if (way == null || at >= way.Count) { who.gameObject.SetActive(false); go.RemoveAt(i); continue; }
                    var to = Flat(HouseGrid.ToWorld(way[at]) - who.transform.position); if (to.magnitude < 0.3f) { go[i] = (who, way, at + 1, 0); continue; }
                    who.transform.position += to.normalized * Mathf.Min(to.magnitude, 4.2f * Time.deltaTime); who.transform.rotation = Quaternion.Slerp(who.transform.rotation, Quaternion.LookRotation(to), Time.deltaTime * 9);
                }
                yield return null;
            }
        }

        // ---------- Guards ----------

        partial class Foe { public GuardMind Guard; }

        class GuardMind
        {
            public Vector3[] Beat; public int At, Looks; public List<Vector2Int> Path; public int Step; public Vector2Int Goal; public float Wary, PathAt, SeenAt = -99, Rest, SayAt, NodAt; public Vector3 Place;
            public bool Chasing, Searching, Escorting; public float Since; public Image Mark; public Transform Radio;
        }

        static readonly Vector3[] Beats = { new Vector3(21.5f, 0, 30.5f), new Vector3(46.5f, 0, 30.5f), new Vector3(46.5f, 0, 5.5f), new Vector3(21.5f, 0, 5.5f) };

        void SetUpGuards(Workplace w)
        {
            councilStart = Time.time; lightsOut = false; AddGuard(w, 0, 0, 1); AddGuard(w, 2, 2, 1); AddGuard(w, 1, 1, -1);
        }

        void AddGuard(Workplace w, int corner, int from, int way)
        {
            var beat = new Vector3[4]; for (int i = 0; i < 4; i++) beat[i] = w.O + Beats[((corner + i * way) % 4 + 4) % 4];
            var f = SpawnFoe(0, beat[0], Arms.OfType(Arms.Pistol, true)[0], 70, false, 106, 106, "Guard"); f.Body.transform.SetParent(w.transform, true); f.Held.SetActive(false); MakeCalm(f, w.O + Workplace.TableAt); f.Guard = new GuardMind { Beat = beat, At = 1 };
            // A radio clipped to the chest, with its light on, and a curly wire to the ear.
            Transform chest = null; foreach (var t in f.Body.GetComponentsInChildren<Transform>()) if (t.name == "Torso") chest = t; if (chest == null) return;
            var k = new Kit(); var black = Shapes.Mat(Shapes.Hex("#15171A"), 0.5f); k.Box(black, Vector3.zero, new Vector3(0.055f, 0.1f, 0.03f), 0, 0.5f, true, true); k.Tube(black, new Vector3(0.016f, 0.05f, 0), new Vector3(0.016f, 0.15f, 0), 0.005f, 6); k.Box(Shapes.Glow(Shapes.Hex("#FF4B3E")), new Vector3(-0.012f, 0.035f, 0.0165f), new Vector3(0.01f, 0.01f, 0.004f), 0, 0.5f, true, true); for (int i = 0; i < 4; i++) k.Box(Shapes.Mat(Shapes.Hex("#3A3F45"), 0.3f), new Vector3(0, 0.008f - i * 0.012f, 0.0165f), new Vector3(0.036f, 0.004f, 0.003f), 0, 0.5f, true, true);
            var g = k.Build(f.Body.transform, "Radio", false).transform; g.SetPositionAndRotation(f.Body.transform.position + f.Body.transform.rotation * new Vector3(0.1f, 1.34f, 0.135f), f.Body.transform.rotation); g.SetParent(chest, true); f.Guard.Radio = g;
        }

        /// Everybody back to their rounds.
        void Calmed() { foreach (var f in foes) if (f.Guard != null && f.Calm) { var g = f.Guard; g.Chasing = g.Searching = g.Escorting = false; g.Wary = 0; g.Path = null; f.Body.LookAt = null; } }

        static readonly string[] StopLines = { "Hey! You! Where's your robe?", "Stop right there!", "Intruder! East corridor!", "That's not one of ours!" };
        static readonly string[] LostLines = { "Lost them. Checking around.", "They were right here.", "Anybody got eyes on them?" };
        static readonly string[] BackLines = { "All clear. Back on my round.", "Must've been the hum.", "I'm too old for this corridor." };
        static readonly string[] NodLines = { "Evening, member.", "Hood looks good.", "They've started without you.", "Mind the carpet." };
        static readonly string[] BossNods = { "Evening, boss.", "All quiet, boss.", "We had the carpet cleaned, boss." };
        static readonly string[] TourNods = { "No flash photography, please.", "Tour's that way. Gift shop's that way too.", "Yes, it's a real robe." };
        static readonly string[] RadioLines = { "Copy. On my way.", "Coming round the other side.", "Copy that." };

        /// One of them has seen you: the rest hear it on the radio and come from the other side.
        void RadioCall(Vector3 at)
        {
            AirSounds.Under("radio", 0.8f); foreach (var o in foes) { var g = o.Guard; if (g == null || !o.Active || !o.Calm || g.Chasing) continue; g.Chasing = true; g.Searching = g.Escorting = false; g.Place = at; g.SeenAt = Time.time; g.Path = null; g.Since = Time.time; }
        }

        void GuardSays(Foe f, string[] lines, float secs = 2.4f) { if (Time.time < f.Guard.SayAt || Flat(f.Pos - You.transform.position).sqrMagnitude > 22 * 22) return; f.Guard.SayAt = Time.time + 4; NpcLine(f.Body, lines[UnityEngine.Random.Range(0, lines.Length)], secs); }

        /// Which way to walk to get there round the walls.
        Vector3 GuardWay(Foe f, Vector3 to)
        {
            var g = f.Guard; var grid = under.Grid; var p = f.Pos; var goal = HouseGrid.ToCell(to);
            if (g.Path == null || goal != g.Goal && Time.time > g.PathAt || Time.time > g.PathAt + 3) { g.Goal = goal; g.PathAt = Time.time + 0.45f; g.Path = grid.FindPath(HouseGrid.ToCell(p), goal); g.Step = 0; if (g.Path != null && g.Path.Count > 1 && Flat(HouseGrid.ToWorld(g.Path[1]) - p).magnitude < 1.45f) g.Step = 1; }
            if (g.Path == null) return Vector3.zero;
            while (g.Step < g.Path.Count && Flat(HouseGrid.ToWorld(g.Path[g.Step]) - p).magnitude < 0.35f) g.Step++;
            if (g.Step >= g.Path.Count) { var end = Flat(to - p); return end.magnitude > 0.25f && Clear(p, to) ? end : Vector3.zero; }
            return Flat(HouseGrid.ToWorld(g.Path[g.Step]) - p);
        }

        /// A guard's day: round the corridor, and after you if you don't belong. Runs while nobody has started shooting.
        void GuardTick(Foe f, float dt)
        {
            var g = f.Guard; float now = Time.time; var p = f.Pos; var me = You.transform.position; float d = Flat(me - p).magnitude; var t = f.Body.transform; if (f.Held != null && f.Held.activeSelf) f.Held.SetActive(false);
            bool cover = (InRobe && !NoMeeting || FreeBelow) && !(ScoreOn && jobAlarm) && !gunOut && !SafePanel.IsOpen; float see = garageRide ? 0 : Notices(p, t.forward, me, 20);
            if ((f.BodyClock -= dt) <= 0) { f.BodyClock = 0.5f; Corpse.Near(p, 13, bodiesSeen); foreach (var b in bodiesSeen) if (Clear(p, b + Flat(p - b).normalized * 0.5f)) { f.Place = b; f.Found = true; Rouse(f, 0.6f); break; } }
            if (cover && !g.Chasing && !g.Escorting) { g.Wary = Mathf.Max(0, g.Wary - dt); if (see > 0 && d < 3.2f && now > g.NodAt) { g.NodAt = now + 25; f.Body.LookAt = You.Head; GuardSays(f, Boss ? BossNods : Exposed ? TourNods : NodLines); } else if (d > 5) f.Body.LookAt = null; }
            else if (see > 0) { g.Wary += see * dt * (gunOut ? 2 : 1); g.Place = me; if (g.Chasing) g.SeenAt = now; }
            else g.Wary = Mathf.Max(0, g.Wary - dt * 0.12f);

            Vector3 way = Vector3.zero, face = Vector3.zero; float speed = 0;
            if (g.Escorting)
            {
                float left = Flat(me - under.LiftStand).magnitude; f.Body.LookAt = You.Head;
                if (left < 1.3f) { g.Escorting = false; Calmed(); StartCoroutine(CabRide(under, 0, 1)); return; }
                if (now - g.Since > 1.2f && !You.OnPath || d > 5) { g.Escorting = false; g.Chasing = true; g.SeenAt = now; g.Since = now + 0.8f; GuardSays(f, StopLines); }      // you made a run for it
                else { way = GuardWay(f, me - You.transform.forward * 1.1f); speed = d > 1.6f ? 2.6f : 1.5f; if (way.magnitude < 0.2f) speed = 0; face = me - p; }
            }
            else if (g.Chasing)
            {
                f.Body.LookAt = see > 0 ? You.Head : (Vector3?)null;
                if (see > 0) { g.SeenAt = now; g.Place = me; }
                else if (now - g.SeenAt < 1.6f) g.Place = me;      // they saw which way you went
                if (now - g.SeenAt > 5 || Flat(g.Place - p).magnitude < 1 && see <= 0) { g.Chasing = false; g.Searching = true; g.Looks = 0; g.Rest = now + 2.2f; g.Path = null; GuardSays(f, LostLines); }
                else if (now > g.Since) { way = GuardWay(f, g.Place); speed = 3.7f; }
                else face = me - p;
                if (d < 1.15f && see > 0 && !garageRide && You.Current == null) { Caught(f); return; }
            }
            else if (g.Searching)
            {
                if (g.Wary >= 0.8f && !cover) { g.Searching = false; Spotted(f); }
                else if (now < g.Rest) face = Quaternion.Euler(0, Mathf.Sin(now * 1.7f) * 80, 0) * t.forward;
                else
                {
                    way = GuardWay(f, g.Place); speed = 1.7f;
                    if (way == Vector3.zero || Flat(g.Place - p).magnitude < 0.8f)
                    {
                        if (++g.Looks > 3) { g.Searching = false; g.Path = null; g.Wary = 0; GuardSays(f, BackLines); }
                        else { g.Rest = now + 1.8f; for (int i = 0; i < 8; i++) { var q = p + Quaternion.Euler(0, UnityEngine.Random.Range(0, 360f), 0) * Vector3.forward * UnityEngine.Random.Range(3f, 8f); if (!WalkableHere(q)) continue; g.Place = q; break; } }
                    }
                }
            }
            else if (g.Wary >= 1) Spotted(f);
            else if (g.Wary > 0.35f) { face = g.Place - p; f.Body.LookAt = You.Head; }
            else if (now > g.Rest)
            {
                way = GuardWay(f, g.Beat[g.At]); speed = 1.25f; if (Flat(g.Beat[g.At] - p).magnitude < 0.9f) { g.At = (g.At + 1) % g.Beat.Length; g.Path = null; if (UnityEngine.Random.value < 0.45f) { g.Rest = now + UnityEngine.Random.Range(2f, 4.5f); if (Flat(p - me).sqrMagnitude < 300) AirSounds.Under("radio", 0.25f); } }
            }
            if (way.sqrMagnitude > 0.001f && speed > 0) { t.position = p + way.normalized * Mathf.Min(way.magnitude, speed * dt); if (face == Vector3.zero) face = way; } else speed = 0;
            face.y = 0; if (face.sqrMagnitude > 0.01f) t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(face), 1 - Mathf.Exp(-dt * (speed > 3 ? 9 : 5)));
            f.Body.Play(speed > 2.4f ? "run" : speed > 0 ? "walk" : "idle", false, true); f.Body.SetRate(speed > 2.4f ? speed / 3.7f : speed > 0 ? Mathf.Clamp(speed / 1.4f, 0.7f, 1.2f) : 1);
        }

        void Spotted(Foe f)
        {
            var g = f.Guard; g.Chasing = true; g.Searching = false; g.SeenAt = Time.time; g.Place = You.transform.position; g.Since = Time.time + 0.7f; g.Path = null; Sfx("ui_error_004", 0.4f); g.SayAt = 0; GuardSays(f, StopLines); RadioCall(g.Place);
            if (Save.First("underguard")) Toast("Run, or get out of sight until they give up. A robe from the first room would have helped.");
        }

        /// A hand on the shoulder: they walk you to the elevator. Pull away on the way there and it's a chase again.
        void Caught(Foe f)
        {
            bool bag = VaultCaught(f); foreach (var o in foes) if (o.Guard != null && o != f) { o.Guard.Chasing = o.Guard.Searching = false; o.Guard.Wary = 0; o.Guard.Path = null; }
            var g = f.Guard; g.Chasing = false; g.Escorting = true; g.Since = Time.time; g.SayAt = 0; g.Path = null; Buzz(); AirSounds.Under("cloth", 0.8f); if (!bag) GuardSays(f, new[] { "Elevator. Now. You were never here.", "Up you go. And you didn't see any robes." }, 3.5f); You.WalkTo(under.LiftStand);
        }

        RectTransform marks;

        /// After a look at the cameras you know where every guard is for a while, walls or not.
        void GuardMarks()
        {
            bool on = Time.time < seeGuards && !Hud.Busy;
            foreach (var f in foes)
            {
                var g = f.Guard; if (g == null) continue; bool show = on && f.Active;
                if (g.Mark == null) { if (!show) continue; if (marks == null) { marks = Ui.Rect("Guard marks", Hud.Root); marks.SetAsFirstSibling(); marks.anchorMin = marks.anchorMax = Vector2.zero; } g.Mark = Ui.Panel("Guard", marks, new Color(1, 0.35f, 0.28f, 0.9f), true); g.Mark.raycastTarget = false; var inner = Ui.Panel("Dot", g.Mark.transform, new Color(0.1f, 0.02f, 0.02f, 0.9f), true); inner.raycastTarget = false; Ui.Stretch(inner.rectTransform, 5, 5, 5, 5); }
                var v = Rig.Cam.WorldToScreenPoint(f.Pos + Vector3.up * 1.9f); show &= v.z > 0; if (g.Mark.gameObject.activeSelf != show) g.Mark.gameObject.SetActive(show); if (!show) continue;
                float k = Hud.Canvas.scaleFactor; float size = Mathf.Lerp(30, 14, v.z / 40); g.Mark.rectTransform.anchorMin = g.Mark.rectTransform.anchorMax = Vector2.zero; g.Mark.rectTransform.pivot = Vector2.one * 0.5f; g.Mark.rectTransform.sizeDelta = Vector2.one * size; g.Mark.rectTransform.position = Hud.Canvas.renderMode == RenderMode.ScreenSpaceOverlay ? new Vector3(v.x, v.y, 0) : g.Mark.rectTransform.position; _ = k;
            }
        }

        /// The gunfight's over for this one: nobody's seen you for a while.
        void GuardSettles(Foe f) { if (under != null && under.UnderLevel == 8) { f.Engaged = Time.time; return; } MakeCalm(f, f.Pos + Vector3.forward); var g = f.Guard; g.Chasing = false; g.Searching = true; g.Looks = 0; g.Rest = Time.time + 1; g.Place = You.transform.position; g.Path = null; g.Wary = 0; GuardSays(f, LostLines); }

        /// Off this level: the guards stay with it.
        void LeaveOffices()
        {
            NestLeft(); callOn++; if (marks != null) Destroy(marks.gameObject); marks = null; bool any = false; foreach (var f in foes) any |= f.Guard != null; if (!any) return;
            for (int i = foes.Count - 1; i >= 0; i--) if (foes[i].Guard != null) { if (lockFoe == foes[i]) lockFoe = null; Remove(foes[i]); foes.RemoveAt(i); }
            gunOut = false; firing = false;
        }

        /// Shot down here: nobody calls an ambulance. You wake up on the bench by the elevator.
        void KnockedOutBelow()
        {
            Gore.Clean(You.Look); yourLimp = 0; Save.bloodOn = 0; Save.knockouts++; int took = Mathf.Min(Save.money, 400); Save.money -= took; var w = under; AfterFight(); Save.hp = 70; Save.armor = 0; Save.minute += 180;
            NowIn(w); You.Place(w.LiftStand + Vector3.back * 1.4f, 180); Rig.Yaw = 180; Rig.Focus = You.transform.position; Rig.Snap();
            if (w.UnderLevel == 8) { KnockedOutInNest(w); Toast("You wake up by the elevator with a warm stone under your head, and $" + took + " lighter. Somebody has drawn a small lizard on your hand."); return; }
            SetUpGuards(w);
            Toast("You wake up by the elevator. Your head hurts, your robe is folded next to you, and $" + took + " is gone. \"For the carpet,\" says the note."); HangUpVest();
        }

        // ---------- The photos ----------

        static readonly string[] PhotoNotes = { "", "The bags, going down.", "The day they switched it off.", "It wasn't there when I took this.", "Nine chairs. Count again.", "Five buildings. They put the lid on and went home.", "It's 4:00. It's always 4:00.", "They told us it was weather. It has a parking space.", "He asked me if I'd eaten." };

        void WirePhoto(Workplace w)
        {
            if (!w.St.TryGetValue("photo", out var s)) return; int n = w.UnderLevel; bool Have() => (Save.underPhotos >> n & 1) != 0; if (Have()) { w.PhotoPrint.gameObject.SetActive(false); return; }
            s.Add(new Act { Name = "Take the photo", Minutes = 0, Blocked = _ => Have() ? "It's on your clue wall now" : null, OnDone = l =>
            {
                l.Save.underPhotos |= 1 << n; w.PhotoPrint.gameObject.SetActive(false); Sfx("jingle_skill", 0.6f); l.Save[Need.Fun] += 15; l.FillClueWall();
                PaperPanel.Open(l, "", "", "", "\"" + PhotoNotes[n] + "\"   " + l.PhotosFound + " of 8", n); if (l.Save.First("underphoto")) l.Toast("There's one on every floor. It goes up on the board in your bunker, behind the bookcase.");
            } });
        }

        int PhotosFound { get { int n = 0; for (int i = 1; i <= 8; i++) if ((Save.underPhotos >> i & 1) != 0) n++; return n; } }

        /// The board in the bunker: what you've brought back so far.
        void FillClueWall() { if (SecretRoom != null) SecretRoom.PinClues(Save.underPhotos, Save.underStory); }

        void ReadClueWall()
        {
            if (PhotosFound == 8) { EndingDial(); return; }
            int pages = 0; for (int i = 0; i < 5; i++) if ((Save.underStory >> i & 1) != 0) pages++;
            string next = PhotosFound == 0 ? "Eight empty frames. Somebody down there has been taking pictures." : PhotosFound < 4 ? "The strings point at the floors you haven't found one on yet: " + Missing() + "." : UnderDeepest < 8 ? "The strings point at the floors you haven't found one on yet: " + (PhotosFound >= UnderDeepest ? "the ones whose buttons are still dark" : Missing()) + "." : "You have them all.";
            Toast(PhotosFound + " of 8 photos, " + pages + " of 5 pages. " + next);
        }

        string Missing() { var l = new List<string>(); for (int i = 1; i <= UnderDeepest; i++) if ((Save.underPhotos >> i & 1) == 0) l.Add(UnderNames[i]); return string.Join(", ", l); }
    }
}
