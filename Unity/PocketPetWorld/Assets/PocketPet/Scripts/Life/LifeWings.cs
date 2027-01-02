using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// The armored suit story once you're out of the mine. Act 2, "Wings": Ines is in the lab under the cliff, and the suit is learning to fly. Eight
    /// missions, 7 to 14. She starts them, from the lab or over the phone, so they work from any home. Leave one halfway
    /// and it waits at its beginning.
    public partial class Life
    {
        class Wing { public string Name, Icon, Sub, End; }
        const int WingFirst = 7, WingLast = 36;
        static readonly Wing[] Wings =
        {
            new Wing { Name = "Something lighter", Icon = "wrench", Sub = "Ines has cleared the bench under the cliff", End = "Sixty pounds instead of four hundred" },
            new Wing { Name = "Off the cliff", Icon = "airplane-departure", Sub = "It has never been outside", End = "It flies. Mostly down" },
            new Wing { Name = "Rings over the water", Icon = "bullseye", Sub = "Twelve lamps, one line, and a clock", End = "Now it goes where you look" },
            new Wing { Name = "Twenty-five floors", Icon = "fire", Sub = "The Kestrel Building is on fire", End = "Everybody got out" },
            new Wing { Name = "The name", Icon = "locomotive", Sub = "A freight with no brakes, and a crossing that isn't clear", End = "They have a name for you now" },
            new Wing { Name = "The bridge", Icon = "bridge-at-night", Sub = "A bus is halfway over the edge", End = "Twenty-three people walked home" },
            new Wing { Name = "Sunchaser", Icon = "sun", Sub = "Ines has drawn one that only does speed", End = "Two suits now" },
            new Wing { Name = "Something with four legs", Icon = "desert", Sub = "Your salt cell is moving, out in the dunes. You're not", End = "He's been building them the whole time" },
            new Wing { Name = "Loose in the city", Icon = "warning", Sub = "There's one in Maple City, and it's eating a taxi", End = "Box one of four" },
            new Wing { Name = "Lights out", Icon = "crescent-moon", Sub = "Ines has made one that nobody can see", End = "They never knew you were there" },
            new Wing { Name = "Three boxes", Icon = "delivery-truck", Sub = "A black truck leaves Maple City tonight", End = "Three boxes, by the water" },
            new Wing { Name = "Berth four", Icon = "ship", Sub = "Dray is showing off at the Port of Silver Bay", End = "Number thirty-nine is still down there" },
            new Wing { Name = "The cold pass", Icon = "snowflake", Sub = "One of Dray's planes is lying in the snow above Pinecrest", End = "It says: better" },
            new Wing { Name = "Heavy lifting", Icon = "delivery-truck", Sub = "Something that doesn't fly, and a door that weighs eleven tons", End = "Now somebody can hold the gate" },
            new Wing { Name = "Nine levels down", Icon = "elevator", Sub = "We said we'd go back", End = "Teo is gone. They aren't" },
            new Wing { Name = "Everybody out", Icon = "busts-in-silhouette", Sub = "Two hundred and six people, and one door", End = "The number on the wall is nothing now" },
            new Wing { Name = "Hollow", Icon = "crossed-swords", Sub = "There's a suit over Maple City, and it isn't yours", End = "It knew about the quarter second" },
            new Wing { Name = "Eleven mistakes", Icon = "wrench", Sub = "Ines wants to see where the jet broke", End = "He took the cells" },
            new Wing { Name = "By hand", Icon = "boxing-glove", Sub = "No suits. One glove, one wrench, and a quay full of them", End = "Three cells, and the name of a ship" },
            new Wing { Name = "Undertow", Icon = "person-swimming", Sub = "Something round, for a ship under the ice", End = "There's a light on" },
            new Wing { Name = "The Halvard", Icon = "ship", Sub = "One hundred units, lost with everything", End = "You've been invited" },
            new Wing { Name = "Teo", Icon = "handshake", Sub = "He's out over the water, and he can see the light on", End = "He's nineteen" },
            new Wing { Name = "An invitation", Icon = "envelope", Sub = "The card hums when it thunders", End = "There's a ship up there" },
            new Wing { Name = "Six of them", Icon = "crossed-swords", Sub = "Six gray suits over Maple City, and nobody in any of them", End = "Number four of a hundred and one" },
            new Wing { Name = "The buyers", Icon = "credit-card", Sub = "Three rich people, three cars, three cards", End = "Three cards make a key" },
            new Wing { Name = "The depot", Icon = "fire", Sub = "Thirty suits, packed and ready to go", End = "Twenty-four fewer" },
            new Wing { Name = "Daybreak", Icon = "sun", Sub = "One thing from each of them", End = "That's the one" },
            new Wing { Name = "Above the weather", Icon = "airplane-departure", Sub = "Tonight there's a storm", End = "You're on board" },
            new Wing { Name = "The sale", Icon = "hammer", Sub = "Lot one hundred and one", End = "Sold to nobody" },
            new Wing { Name = "Morning", Icon = "sunset", Sub = "Four engines out, and a city underneath", End = "Keep flying" },
        };
        static Wing WingOf(int m) => m >= AfterFirst ? AfterOf(m) : Wings[m - WingFirst];
        static readonly Who CasimirDray = new Who { Id = "casimir", Name = "Casimir Dray", Model = "Suit_Male", Skin = 0, Hair = 6, Top = 1, Bottom = 1, Color = "#8E9AA6", Voice = 3, Pitch = 0.9f, Rate = 0.86f },
            Engine9 = new Who { Id = "engine9", Name = "Engine 9", Model = "Casual_Male", Skin = 3, Hair = 0, Top = 1, Bottom = 1, Color = "#D9534F", Voice = 2, Pitch = 0.92f, Rate = 1.08f },
            Dispatch = new Who { Id = "dispatch", Name = "Dispatch", Model = "Suit_Female", Skin = 2, Hair = 1, Top = 1, Bottom = 1, Color = "#4F7CC7", Voice = 1, Pitch = 1, Rate = 1.08f };

        readonly Stack<IEnumerator> wingRun = new Stack<IEnumerator>(); int wingOn; string wingLost; Transform wingRoot; float wingCallAt = 45; bool wingChip; Image wingMark; Avatar wingHeld; bool wingBelow, suitUpNow, suitLean, suitPush, suitPinned, suitLifts;
        public bool WingsOn => wingOn > 0;
        /// She got out with you, so there's somebody to build it.
        bool WingsOpen => MineOpen && (Pit.next >= PitMissions || Save.suits.next > WingFirst);
        bool WingLost => wingLost != null;

        // ---------- Running one ----------

        void StartWing(int m)
        {
            suitSpared = 1;
            Hud.CloseModal(); if (StoryOn || ScoreOn || Deployed || InMine && !wingBelow || Abroad.Here != null || Save.wanted > 0 || InPrison) { Toast("Finish up here first.", true); return; }
            StopWing(); wingOn = m >= AfterFirst ? m : Mathf.Clamp(m, WingFirst, WingLast); wingLost = null; mineCaught = cuffed = false; wingRun.Push(m >= AfterFirst ? PlayAfter(m) : PlayWing(wingOn));
        }

        void StopWing()
        {
            if (wingOn >= AfterFirst) AfterOver(); wingRun.Clear(); wingOn = 0; wingLost = null; WingTidy(); if (wingBelow) { wingBelow = false; mineBusy = false; if (InMine) CloseMine(); StartCoroutine(Curtain(0, 0.7f)); } workOn = false; if (mineUi != null) Show(mineUi, false); StoryChip(false); HangUp(); if (wingMark != null) On(wingMark.gameObject, false); if (wingChip && chip != null) { wingChip = false; At(chip, 22, 150, 430, 96); }
        }

        /// Everything a mission put in the world goes away.
        void WingTidy()
        {
            if (Weather.Want == Weather.Kind.Shower) Weather.Want = null; souls.Clear(); MatesAway(); SkyRaceAway(); LooseAway(); RacksAway(); if (!(OverStorm && suitOn && wingLost == null && wingOn > 34)) BelowAway(); if (wingHeld != null) Destroy(wingHeld.gameObject); wingHeld = null; if (wingRoot != null) { foreach (var f in wingRoot.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null && f.sharedMesh.name == Kit.KitMesh) Destroy(f.sharedMesh); Destroy(wingRoot.gameObject); }
            wingRoot = null; railRush = 0; railStop = null; railWait = Mathf.Min(railWait, 60); suitPinned = false; if (suit != null) { suit.Carry = 0; } suitLifts = false; GoalBar(-1, default);
        }
        Transform WingRoot { get { if (wingRoot == null) { wingRoot = new GameObject("Mission").transform; wingRoot.SetParent(transform, false); } return wingRoot; } }

        void WingsTick()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.1f); if (!WingsOn) { WingCalls(); return; }
            if (InMine && !wingBelow || Deployed || InPrison || Abroad.Here != null || dying) { StopWing(); return; } storyWait = Mathf.Max(storyWait, 30);
            for (int guard = 0; guard < 40 && wingRun.Count > 0; guard++)
            {
                var top = wingRun.Peek(); bool more; try { more = top.MoveNext(); } catch (Exception e) { Debug.LogException(e); StopWing(); return; }
                if (wingRun.Count == 0 || wingRun.Peek() != top) continue; if (!more) { wingRun.Pop(); continue; } if (top.Current is IEnumerator inner) { wingRun.Push(inner); continue; } break;
            }
            if (!WingsOn) return; if (wingRun.Count == 0) { StopWing(); return; }
            MatesTick(dt); BackIn(); MineButton(); if (suit != null) suit.Carry = Mathf.MoveTowards(suit.Carry, wingHeld != null || railRush == 2 || hollow != null && hollow.Held ? 1 : 0, dt * 5);
            // In the suit the goal card sits beside the dial instead of under it.
            if (chip != null && wingChip != suitOn) { wingChip = suitOn; if (suitOn) At(chip, 238, 22, 430, 96); else At(chip, 22, 150, 430, 96); }
            WingMark();
        }

        /// Out of the suit in the middle of something only the suit can do: the card says so and shows the way back to it.
        string backIn; static readonly string[] SuitOnly = { "Hold the arrow", "Climb", "Push the stick", "Tap the moon", "Up again", "Dive", "Ring ", "Down to the street" };
        void BackIn()
        {
            if (chip == null || !chip.gameObject.activeSelf) { backIn = null; return; } const string Say = "Get back into the suit. You can call it from your phone";
            if (backIn != null) { if (chipText.text != Say) { backIn = null; return; } if (suitOn) { GoalText(backIn); backIn = null; goalAt = null; } else goalAt = suit != null ? suit.transform.position : Lab.Down && Lab.Yours ? LabCase(SuitIs, out _) : Manor.Rotunda; return; }
            if (suitOn || LabBusy || sceneOn || workOn || suitComing >= 0) return; foreach (var s in SuitOnly) if (chipText.text.StartsWith(s)) { backIn = chipText.text; GoalText(Say); return; }
        }

        /// A ring on the place itself, or at the edge of the screen on the side it's on.
        void WingMark()
        {
            bool on = suitOn && goalAt != null && suitUi != null && !LabBusy && !sceneOn; if (wingMark == null) { if (!on) return; wingMark = RingPart("Goal", suitUi, Hud.Mint, 64, 0.1f); RoundPart("Dot", wingMark.transform, Hud.Mint, 10, Vector2.zero); wingMark.transform.SetAsFirstSibling(); }
            if (on)
            {
                var sp = Rig.Cam.WorldToScreenPoint(goalAt.Value); if (sp.z < 0) sp = new Vector3(Screen.width - sp.x, -Screen.height, 1); on = RectTransformUtility.ScreenPointToLocalPointInRectangle(suitUi, sp, null, out var p);
                var r = suitUi.rect; wingMark.rectTransform.anchoredPosition = new Vector2(Mathf.Clamp(p.x, r.xMin + 60, r.xMax - 60), Mathf.Clamp(p.y, r.yMin + 60, r.yMax - 60)); wingMark.rectTransform.localScale = Vector3.one * (1 + 0.08f * Mathf.Sin(Time.time * 5));
            }
            On(wingMark.gameObject, on);
        }

        /// She calls when there's something new to do: once, and then she waits for you.
        void WingCalls()
        {
            if (AfterOpen) { AfterCalls(); return; }
            if (!WingsOpen || Save.suits.next > WingLast || Shooting || !StoryFree || Speed == 0 || (wingCallAt -= Time.unscaledDeltaTime) > 0) return; wingCallAt = 900; int m = Save.suits.next;
            Notify("wing" + m, Ines.Name, m == WingFirst ? "The bench is clear. Come down to the lab under the cliff house." : WingOf(m).Sub + ". Are you coming?", "Go", () => { if (!WingsOn && Save.suits.next == m) StartWing(m); }, 8, () => !WingsOn && Save.suits.next == m);
        }

        IEnumerator PlayWing(int m)
        {
            float from = Time.time;
            while (true)
            {
                wingLost = null; WingTidy(); yield return m == 7 ? Lighter() : m == 8 ? OffTheCliff() : m == 9 ? FlyTheRings() : m == 10 ? TheFire() : m == 11 ? TheName() : m == 12 ? TheBridge() : m == 13 ? TheSunchaser() : m == 14 ? FourLegs() : m == 15 ? LooseInTown() : m == 16 ? LightsOut() : m == 17 ? ThreeBoxes() : m == 18 ? BerthFour() : m == 19 ? ColdPass() : m == 20 ? HeavyLifting() : m == 21 ? NineDown() : m == 22 ? EverybodyOut() : m == 23 ? HollowComes() : m == 24 ? ElevenMistakes() : m == 25 ? ByHand() : m == 26 ? Undertow() : m == 27 ? TheHalvard() : m == 28 ? TeoAgain() : m == 29 ? AnInvitation() : m == 30 ? SixOfThem() : m == 31 ? TheBuyers() : m == 32 ? TheDepot() : m == 33 ? TheDaybreak() : m == 34 ? AboveTheWeather() : m == 35 ? TheSale() : TheMorning(); if (!WingLost) break;
                string why = wingLost; wingLost = null; workOn = false; goalAt = null; Goal("clapper-board", "Once more, from the start"); yield return Tell(Ines, why); yield return PitWait(1);
            }
            // From the bottom of the mine there's nowhere to go but on.
            if (m == 21) { if (Save.suits.next == 21) Save.suits.next = 22; if (!Shooting) Save.Write(); Hud.Say(WingOf(21).Name + ". " + WingOf(21).End, Hud.Gold, 4.2f); wingOn = 22; yield return PlayWing(22); yield break; }
            // And on the airship it's all one night.
            if (m == 34 || m == 35) { if (Save.suits.next == m) Save.suits.next = m + 1; if (!Shooting) Save.Write(); Hud.Say(WingOf(m).Name + ". " + WingOf(m).End, Hud.Gold, 4.2f); wingOn = m + 1; yield return PlayWing(m + 1); yield break; }
            WingTidy(); if (Save.suits.next == m) Save.suits.next = m + 1; if (!Shooting) Save.Write(); goalAt = null; StoryChip(false); Sfx("jingle_skill", 0.6f); Hud.Say(WingOf(m).Name + ". " + WingOf(m).End, Hud.Gold, 4.2f); yield return PitWait(3); wingCallAt = 40; StopWing();
        }

        /// Called when the chip is tapped.
        void WingDial() => Hud.OpenDial(WingOf(wingOn).Name, new List<RadialDial.Item>
        {
            new RadialDial.Item { Label = "Keep going", Icon = "check-mark-button", Pick = () => { } },
            new RadialDial.Item { Label = "From the top", Sub = "Start this one again", Icon = "clapper-board", Pick = () => { if (wingOn >= AfterFirst) StartAfter(wingOn, afterSeed, afterJoined); else StartWing(wingOn); } },
            new RadialDial.Item { Label = "Not now", Sub = "Ines waits. Nothing is lost", Icon = "crescent-moon", Pick = StopWing },
        }, new RadialDial.Options { Icon = WingOf(wingOn).Icon });

        /// What Ines has for you: the next one, or an old one again.
        void InesDial()
        {
            var items = new List<RadialDial.Item>(); int next = Save.suits.next; if (WingsOn) { WingDial(); return; }
            if (next <= WingLast) items.Add(new RadialDial.Item { Label = WingOf(next).Name, Sub = WingOf(next).Sub, Icon = WingOf(next).Icon, Tag = "Next", Tint = Hud.Gold, Pick = () => StartWing(next) });
            if (next > WingFirst) items.Add(new RadialDial.Item { Label = "One more time", Sub = "Fly one of the old ones again", Icon = "clapper-board", Pick = () => { var old = new List<RadialDial.Item>(); for (int m = WingFirst; m < Mathf.Min(next, WingLast + 1); m++) { int k = m; old.Add(new RadialDial.Item { Label = WingOf(k).Name, Sub = WingOf(k).End, Icon = WingOf(k).Icon, Pick = () => StartWing(k) }); } Hud.OpenDial("Which one?", old); } });
            if (AfterOpen && !Save.suits.mochi) items.Add(new RadialDial.Item { Label = "Something small", Sub = "There was a bit of plate left over", Icon = "dog-face", Tag = "New", Tint = Hud.Gold, Pick = GiveMochi });
            if (AfterOpen) items.Add(new RadialDial.Item { Label = "The radio", Sub = "Who needs somebody tonight?", Icon = "telephone-receiver", Pick = CallsDial });
            if (next > 9) items.Add(new RadialDial.Item { Label = "Sky race", Sub = "Rings, a clock, and whoever's faster", Icon = "stopwatch", Pick = OpenRaces });
            if (Lab.Down && !suitOn) items.Add(new RadialDial.Item { Label = "The paint", Sub = "Any color, any part of it", Icon = "artist-palette", Pick = OpenSpray });
            items.Add(new RadialDial.Item { Label = "Teo", Sub = "Ask if there's any word", Icon = "speech-balloon", Pick = () => LabSays(Ines, Save.suits.next > 36 ? (Recalls("teohome") ? "He's asked for his own bench. I've given him the good one. Don't tell him it's the good one." : Recalls("teodone") ? "He's drawing a boat. No wings on it. I asked, and he said, not everything has to go up." : "A postcard. A lighthouse, and on the back: the hinge is still a quarter second late.") : Save.suits.next > 28 ? (Recalls("teohome") ? "He ate four bowls. Then he told me my welds were pretty. I nearly hit him with the ladle." : Recalls("teodone") ? "He's still cross. He eats, though. Cross people who eat are going to be all right." : "He sent a drawing. No letter. Just a drawing. It's very good.") : Save.suits.next > 24 ? "I keep thinking about how he said hello. He said hello to me first." : Save.suits.next > 21 ? "He asked for a pencil. That's what they said. He was down there in the dark and he asked for a pencil." : Pick(Recalls("goback") ? "Not yet. You said we'd go back. I'm holding you to it." : "Nothing. No news is him being stubborn.", "A trucker saw lights at the mine. Lots of them. They're building something.", "He's alive. They'd have stopped looking for us if he wasn't."), LabInes) });
            Hud.OpenDial("Ines", items, new RadialDial.Options { Icon = "speech-balloon" });
        }

        /// The suit on your phone: have it come to you, or ask Ines what's next.
        void SuitDial()
        {
            if (!WingsOpen) { CallSuit(); return; } var items = new List<RadialDial.Item> { new RadialDial.Item { Label = "Call it here", Sub = SuitKind.Of(SuitIs).Name + " flies to you", Icon = "airplane-arrival", Pick = CallSuit } };
            foreach (int i in Save.suits.built) { int k = i; if (k != SuitIs && Built(k)) items.Add(new RadialDial.Item { Label = "Send " + SuitKind.Of(k).Name, Sub = "That one instead", Icon = "airplane-arrival", Pick = () => { if (suitOn || Lab.Down) { Toast("Not from here.", true); return; } SuitAway(); SuitIs = Save.suits.worn = k; suitMade = false; CallSuit(); } }); }
            items.Add(new RadialDial.Item { Label = "Ines", Sub = WingsOn ? WingOf(wingOn).Name : Save.suits.next <= WingLast ? "Next: " + WingOf(Save.suits.next).Name : "Down in the lab", Icon = "telephone-receiver", Pick = InesDial }); Hud.OpenDial("The suit", items);
        }

        // ---------- Steps they share ----------

        IEnumerator WSay(Who w, string line) { if (!WingLost) yield return Tell(w, line, w == Ines && !suitOn && Lab.Down ? LabInes?.Look : null); }

        /// Into the suit, wherever it is: in the lab, on the drive, or called to where you are.
        IEnumerator Suited(int which = 0)
        {
            if (suitOn && (which == 0 || SuitIs == which)) yield break; Goal("shield", which >= 2 ? "Take " + SuitKind.Of(which).Name + " out of its case, or call it" : "Get into the suit. You can call it from your phone");
            while (!(suitOn && !LabBusy && (which == 0 || SuitIs == which)) && !WingLost) { if (suitOn) goalAt = null; else goalAt = which >= 2 && Lab.Yours ? LabCase(which, out _) : suit != null ? suit.transform.position : Manor.Rotunda; yield return null; }
        }

        IEnumerator FlyTo(string icon, string text, Vector3 at, float near, Func<bool> also = null) { Goal(icon, text); goalAt = at; bool looked = also == null || InMine || at.z < -5000 || at.y > 1.5f; while (!WingLost && !(suitOn && (suitFly.Pos - at).magnitude < near && (also == null || also()))) { if (!suitOn) goalAt = suit != null ? suit.transform.position : at; else goalAt = at; if (!looked && suitOn && flyAir != null && flyAir.Ready && Flat(suitFly.Pos - at).magnitude < 150) { looked = true; at = LandingNear(at); } yield return null; } }
        /// Down on both feet close to there.
        IEnumerator LandAt(string icon, string text, Vector3 at, float near = 9) => FlyTo(icon, text, at, near, () => suitFly.Now == SuitFlight.Way.Stand);

        /// Room to come straight down here in the suit: nothing in the air over it, a treetop or a wire either.
        bool ClearAbove(Vector3 at) { foreach (var o in new[] { Vector3.zero, Vector3.right, Vector3.left, Vector3.forward, Vector3.back }) for (float y = 2.2f; y < 30; y += 1.5f) if (flyAir.Hit(at + o * 1.5f + Vector3.up * y)) return false; return true; }

        /// The nearest spot to this one you can come down on, once what stands there is known; the same one if it's fine or there is none.
        Vector3 LandingNear(Vector3 at)
        {
            if (ClearAbove(at)) return at; for (float r = 2; r <= 30; r += 2) for (int i = 0; i < 16; i++)
            {
                var p = at + Quaternion.Euler(0, i * 22.5f, 0) * Vector3.forward * r; if (!Town.Walkable(p)) continue; p = OnGround(p); if (Mathf.Abs(p.y - at.y) < 1.5f && PocketPet.Town.GroundY(p.x, p.z, 400) < p.y + 1.5f && ClearAbove(p)) return p;
            }
            return at;
        }

        /// Out through the tunnel, if you're in the lab.
        IEnumerator Outside()
        {
            if (!Lab.Down && !LabBusy) yield break; string Says_() => Lab.Down || LabBusy ? "Hold the arrow. The suit knows the tunnel" : "Hold the arrow to lift off"; Goal("airplane-departure", Says_()); goalAt = null;
            while (!WingLost && !(suitOn && !Lab.Down && !LabBusy && suitFly.Aloft)) { if (!suitOn && !LabBusy) { yield return Suited(); if (!WingLost) Goal("airplane-departure", Says_()); goalAt = null; } else if (chipText.text != Says_()) GoalText(Says_()); yield return null; }
        }

        /// Someone in your arms, against the chest plate.
        void Take(Avatar a)
        {
            wingHeld = a; a.transform.SetParent(suit.Grip, false); a.transform.localPosition = new Vector3(0, -0.92f, 0.47f); a.transform.localRotation = Quaternion.Euler(0, 180, 0); a.Play("idle", true, true); Sfx("cloth", 0.6f); Haptics.Hit(0.5f);
        }
        void PutPerson(Vector3 at) { var a = wingHeld; wingHeld = null; if (a == null) return; a.transform.SetParent(WingRoot, true); a.transform.SetPositionAndRotation(OnGround(at), Quaternion.Euler(0, suitYaw + 180, 0)); a.Play("victory", true, true); Haptics.Hit(0.4f); }

        Avatar Passerby(int look, Vector3 at, float yaw)
        {
            string[] who = { "Suit_Female", "Casual2_Male", "Casual3_Female", "Suit_Male", "Worker_Female", "Casual_Male", "OldClassy_Female", "Casual_Bald" }; var a = Avatar.Spawn(WingRoot, who[look % who.Length], look * 5 % 6, look * 3 % 7, 1 + look % 9, look % 5, "Somebody"); a.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); a.Play("idle", true, true); return a;
        }

        // ---------- Ines, down in the lab ----------

        class LabFriend { public Avatar Look; public Vector3 At; public float Yaw; }
        LabFriend LabInes; static Who InesHome;
        static readonly Vector3 InesSpot = Manor.At(1.2f, -95.4f, Lab.Deck);

        void LabPeople()
        {
            LabTeoThere(); LabFolk(); bool there = WingsOpen && labRoom != null && labRoom.Ready && Lab.Yours; if (there == (LabInes != null && LabInes.Look != null)) { if (!there) return; var i = LabInes; var a = i.Look; bool near = !suitOn && Lab.Down && Flat(You.transform.position - i.At).magnitude < 5; a.LookAt = near ? (Vector3?)You.Head : null; float yaw = near ? Yaw(i.At, You.transform.position) : i.Yaw; a.transform.rotation = Quaternion.Euler(0, Mathf.MoveTowardsAngle(a.transform.eulerAngles.y, yaw, Time.deltaTime * 160), 0); labRoom.Under(i.At, 0.34f); return; }
            if (!there) { if (LabInes != null && LabInes.Look != null) Destroy(LabInes.Look.gameObject); LabInes = null; return; }
            var at = LabNear(InesSpot); at.y = Lab.Floor(at); if (float.IsNaN(at.y)) at.y = Lab.Deck; float to = Yaw(at, Manor.At(3.5f, -97.6f)); var w = Ines; var look = Avatar.Spawn(transform, w.Model, w.Skin, w.Hair, 9, 0, w.Name); look.transform.SetPositionAndRotation(at, Quaternion.Euler(0, to, 0)); look.Play("idle", false, true); LabInes = new LabFriend { Look = look, At = at, Yaw = to };
        }
        void LabSays(Who w, string line, LabFriend f) => StartCoroutine(Tell(w, line, f != null && Lab.Down && !suitOn ? f.Look : null));

        // ---------- 7. Something lighter ----------

        IEnumerator Lighter()
        {
            Goal("house", "Meet Ines in the lab under the cliff house"); while (!(Lab.At == Lab.Level.Below && LabInes != null)) { goalAt = Lab.Down ? InesSpot : Manor.Rotunda; yield return null; }
            if (suitOn) { Goal("door", "Step out of the suit"); goalAt = Lab.Platform; while (suitOn || LabBusy) yield return null; }
            Goal("speech-balloon", "Talk to Ines"); goalAt = LabInes.At; while (Flat(You.transform.position - LabInes.At).magnitude > 3) yield return null;
            yield return WSay(Ines, "Look at this place. In the mine I had a furnace and a bucket."); yield return WSay(Me, "The Mule got us out."); yield return WSay(Ines, "The Mule weighed four hundred pounds and fell apart behind us the whole way. I want sixty. And four good jets.");
            yield return Choose("The new suit", "She turns the drawing round so it faces you.", ("Keep it light", "sparkles", "If it's going to be hit, let it be missed"), ("Keep it tough", "shield", "I know what it's like when plates fall off"), ("Keep it simple", "wrench", "We fix it ourselves, so we have to understand it")); Remember(new[] { "light", "tough", "simple" }[Mathf.Clamp(chose, 0, 2)]);
            yield return WSay(Ines, chose == 0 ? "Light. Good. The fastest plate is the one that isn't there." : chose == 1 ? "Tough and light. You always want two things. Hold this." : "You're learning. Everything I can't fix with one hand is coming off."); Vector3 bench = LabNear(Manor.At(3.5f, -95.6f, Lab.Deck)), hot = Manor.At(3.5f, -97.4f, Lab.Deck + 1.05f);
            yield return PitWork("wrench", "Fold the first plate at the drawing table", bench, 2.4f, "drill", "Bend", 8, n => LabSparks(hot)); yield return WSay(Ines, "Salt between two skins of steel. It drinks the heat, so you don't.");
            yield return PitWork("gear", "Set the nozzles", bench, 2.4f, "wrench", "Turn", 8, n => { Sfx("shop_wrench", 0.6f); Haptics.Hit(0.2f); }); yield return WSay(Me, "They're smaller than my fist."); yield return WSay(Ines, "They'd take it off. Don't put your hand in one.");
            yield return PitWork("high-voltage", "Pour the cell", bench, 2.4f, "drop", "Pour", 6, n => { AirSounds.Under("hiss", 0.5f); LabSparks(hot); }); AirSounds.Under("breaker", 0.6f); yield return WSay(Ines, "And that's the sun in a can. Go and stand on the platform. The arms are for people who don't have me.");
            yield return Suited(); yield return PitWait(0.6f); yield return WSay(Ines, "How does it feel?"); yield return WSay(Me, "Like it's leaning on me instead of the other way round."); yield return WSay(Ines, "Don't take it outside. Not until I've checked the left side.");
        }
        void LabSparks(Vector3 at) { Bullets.Burst(at + UnityEngine.Random.insideUnitSphere * 0.2f, Vector3.up, Vector3.down, Bullets.Kind.Metal, 1.4f); Sfx(Random_(0.5f) ? "metal_hit" : "shop_wrench", 0.4f); }

        // ---------- 8. Off the cliff ----------

        IEnumerator OffTheCliff()
        {
            yield return Suited(1); if (!Lab.Down) yield return WSay(Ines, "You were going to go without telling me."); else yield return WSay(Ines, "I checked the left side. It's fine. Probably."); yield return Outside();
            float t = 0; Goal("airplane-departure", "Push the stick past its edge and go"); goalAt = Lab.Mouth + new Vector3(-190, 60, -120); while (!WingLost && t < 1.6f) { if (suitOn && suitFly.Now == SuitFlight.Way.Cruise && suitFly.Pos.y > flyGround + 14) t += Time.deltaTime; yield return null; }
            Aside(Ines, "The left side is cutting out. Get your nose up. Up!"); yield return PitWait(0.7f); if (suitOn) { suitFly.Stagger = 1.4f; suitFly.Heat = 1; flyShake = 1; PlayClip(CarSound.Any("thud"), 0.8f); SuitSmoke(suit.Wound); Haptics.Hit(1); } Goal("warning", "No jets. Glide, and look at the water"); goalAt = null;
            float wait = 0; while (!WingLost && suitOn && wait < 14 && !(suitFly.Pos.y < flyGround + 4)) { wait += Time.deltaTime; if (suitFly.Heat < 0.75f && suitFly.Pos.y > flyGround + 5) suitFly.Heat = 0.98f; if (Random_(0.2f) && suit != null) SuitSmoke(suit.Wound); yield return null; }
            suitCrack = 0.4f; yield return WSay(Me, "I'm in the sea."); yield return WSay(Ines, "Then it's cooling. Eleven seconds. That's eleven more than I expected. Wait for the jets, and go again.");
            Goal("airplane-departure", "Climb to a thousand feet"); goalAt = null; while (!WingLost && !(suitOn && suitFly.Pos.y > 300)) { GoalBar(suitOn ? suitFly.Pos.y / 300 : 0, Hud.Mint); yield return null; } GoalBar(-1, default);
            yield return WSay(Me, "Ines. You can see the whole coast. You can see everything."); yield return WSay(Ines, "Tell me about it at breakfast. Your cell is hot. Dive, and it'll cool on the way.");
            yield return FlyTo("house", "Dive for home", Lab.Mouth + new Vector3(-20, 6, 0), 60, null); Goal("house", "Fly into the tunnel, or set down on the drive"); goalAt = Lab.Mouth; while (!WingLost && suitOn && !(suitFly.Now == SuitFlight.Way.Stand && Flat(suitFly.Pos - Manor.Court).magnitude < 60 || Lab.Down)) yield return null;
            yield return WSay(Ines, "You're late, you're wet, and you're smiling. I can hear it.");
        }

        // ---------- 9. Rings over the water ----------

        static readonly Vector3[] RingWay = { new Vector3(-250, 22, -760), new Vector3(-330, 40, -850), new Vector3(-370, 70, -960), new Vector3(-330, 46, -1070), new Vector3(-240, 16, -1130), new Vector3(-140, 12, -1150), new Vector3(-50, 34, -1120), new Vector3(0, 80, -1050), new Vector3(-60, 120, -970), new Vector3(-150, 84, -930), new Vector3(-215, 36, -870), new Vector3(-235, 14, -790) };
        const float RingWide = 8.5f, WingRingTime = 62;

        IEnumerator FlyTheRings()
        {
            yield return Suited(); yield return Outside(); yield return WSay(Ines, "I've hung twelve salt lamps over the water. Fly through them. In order, please, I'm not a monster."); var rings = new List<Transform>(); GameObject made = null; var glow = new Material(Shapes.Glow(Shapes.Hex("#FF9A3C"))); var next = new Material(Shapes.Glow(Shapes.Hex("#FFF1C9"))); var done = new Material(Shapes.Glow(Shapes.Hex("#3C6B5A")));
            for (int i = 0; i < RingWay.Length; i++)
            {
                if (made == null)
                {
                    var k = new Kit(); var dark = Shapes.Mat(Shapes.Hex("#2A2D33"), 0.5f); const int S = 36; Vector3 P(int j, float r) { float a = j * Mathf.PI * 2 / S; return new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0); }
                    for (int j = 0; j < S; j++) { k.Tube(glow, P(j, RingWide), P(j + 1, RingWide), 0.2f, 6, false); k.Tube(dark, P(j, RingWide + 0.42f), P(j + 1, RingWide + 0.42f), 0.12f, 5, false); if (j % 6 == 0) { k.Tube(dark, P(j, RingWide - 0.1f), P(j, RingWide + 1), 0.16f, 6); k.Box(dark, P(j, RingWide + 1.1f), new Vector3(0.7f, 0.7f, 0.9f)); } }
                    made = k.Build(WingRoot, "Ring");
                }
                else made = Instantiate(rings[0].gameObject, WingRoot, false);
                var at = RingWay[i]; at.y = Mathf.Max(at.y, FlyFloor(at) + RingWide + 3); var to = RingWay[(i + 1) % RingWay.Length] - RingWay[Mathf.Max(0, i - 1)]; made.transform.SetPositionAndRotation(at, Quaternion.LookRotation(to)); rings.Add(made.transform);
            }
            void Light_(int i, Material m) { foreach (var r in rings[i].GetComponentsInChildren<MeshRenderer>()) { var l = r.sharedMaterials; for (int j = 0; j < l.Length; j++) if (l[j] == glow || l[j] == next || l[j] == done) l[j] = m; r.sharedMaterials = l; } }
            float left = WingRingTime; bool going = false; Vector3 was = suitFly.Pos;
            for (int i = 0; i < rings.Count && !WingLost;)
            {
                Goal("bullseye", "Ring " + (i + 1) + " of " + rings.Count); goalAt = rings[i].position; Light_(i, next); bool through = false;
                while (!through && !WingLost)
                {
                    if (suitOn)
                    {
                        // Which side of it you were on, which side you're on now, and how far from the middle you crossed.
                        Vector3 a = rings[i].InverseTransformPoint(was), b = rings[i].InverseTransformPoint(suitFly.Pos + Vector3.up); if (a.z * b.z <= 0 && (a - b).sqrMagnitude > 0.0001f) { var c = Vector3.Lerp(a, b, Mathf.Abs(a.z) / Mathf.Max(0.001f, Mathf.Abs(a.z) + Mathf.Abs(b.z))); through = new Vector2(c.x, c.y).magnitude < RingWide + 0.8f; } was = suitFly.Pos + Vector3.up;
                    }
                    if (going) { left -= Time.deltaTime; GoalBar(left / WingRingTime, left < 12 ? Hud.Coral : Hud.Mint); if (left <= 0) wingLost = "Clock's out. The third one is where you lose it, go lower before it."; } yield return null;
                }
                if (WingLost) break; going = true; Light_(i, done); Sfx("jingle_skill", 0.15f); PlayClip(AirSounds.Clip("suit_light"), 0.4f); Haptics.Hit(0.4f); if (i == 4) Aside(Ines, "Lower. You're allowed to get your boots wet."); if (i == 8) Aside(Ines, "And over the top. Don't look at the view."); i++;
            }
            GoalBar(-1, default); goalAt = null; if (!WingLost) { yield return WSay(Ines, left > 22 ? "That was... all right, that was good. Don't let it go to your head, there's no room in the helmet." : "That'll do. A month ago you couldn't walk in one."); }
            Destroy(glow, 5); Destroy(next, 5); Destroy(done, 5);
        }
    }
}
