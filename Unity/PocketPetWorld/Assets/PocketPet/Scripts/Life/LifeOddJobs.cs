using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Work you can do again and again west of the tunnel, whether or not you follow the story: a longhorn drive up Exchange Avenue,
    /// a horse race round the oil field, eight seconds on a bull, a race over the Palisades, crates off the coast after dark, a truck
    /// race through the Antelope Valley, a test flight, and digging people out of the snow. Somebody stands at each place and pays
    /// you when it's done: all of it the first time each day, a quarter after that. They run on the story's own machinery.
    public partial class Life
    {
        const int StoryCount = 56;      // the story's missions; what comes after them in Tales is this

        static readonly Who
            Wade = new Who { Id = "wade", Name = "Wade Colter", Model = "Casual_Bald", Skin = 2, Hair = 0, Top = 3, Bottom = 1, Color = "#A8552F", Voice = 3, Pitch = 0.82f, Rate = 0.92f, Hat = "#6B4A30" },
            Birdie = new Who { Id = "birdie", Name = "Birdie Lark", Model = "Casual2_Female", Skin = 1, Hair = 2, Top = 9, Bottom = 1, Color = "#C2872B", Voice = 1, Pitch = 1.08f, Rate = 1.02f, Hat = "#E9E2D0" },
            Marco = new Who { Id = "marco", Name = "Marco Bell", Model = "Casual3_Male", Skin = 3, Hair = 1, Top = 7, Bottom = 0, Color = "#2F7F86", Voice = 1, Pitch = 1, Rate = 1.06f },
            Skip = new Who { Id = "skip", Name = "Skip", Model = "Casual2_Male", Skin = 1, Hair = 4, Top = 1, Bottom = 2, Color = "#3B5B7A", Voice = 4, Pitch = 0.92f, Rate = 0.96f },
            Rowdy = new Who { Id = "rowdy", Name = "Rowdy Pike", Model = "Casual3_Male", Skin = 1, Hair = 5, Top = 3, Bottom = 1, Color = "#D98E4A", Voice = 3, Pitch = 0.96f, Rate = 1 },
            Iris = new Who { Id = "iris", Name = "Major Iris Tate", Model = "Suit_Female", Skin = 4, Hair = 0, Top = 10, Bottom = 1, Color = "#5B6B8C", Voice = 2, Pitch = 0.96f, Rate = 1 },
            Tess = new Who { Id = "tess", Name = "Tess Holm", Model = "Casual3_Female", Skin = 1, Hair = 3, Top = 6, Bottom = 0, Color = "#E2463F", Voice = 1, Pitch = 1.04f, Rate = 1.04f },
            Buck_ = new Who { Id = "buck", Name = "Buck Tully", Model = "Casual2_Male", Skin = 2, Hair = 1, Top = 9, Bottom = 1, Color = "#7A6A4A", Voice = 3 }, Hattie = new Who { Id = "hattie", Name = "Hattie", Model = "Casual2_Female", Skin = 4, Hair = 1, Top = 3, Bottom = 1, Color = "#8C4A5A", Voice = 1 }, Dub = new Who { Id = "dub", Name = "Dub", Model = "Casual_Bald", Skin = 3, Hair = 0, Top = 7, Bottom = 1, Color = "#4A5A6A", Voice = 4 };

        Mission[] OddJobs()
        {
            Mission Job(string name, string art, int pay, float par, string medalArt, string medal, Who from, Func<Vector3> at, string text, params Func<IEnumerator>[] parts) => new Mission { Name = name, Art = art, Pay = pay, Par = par, MedalArt = medalArt, Medal = medal, From = from, At = at, Text = text, Parts = parts, Side = true, Act = -1 };
            Vector3 Bluff(float x, float z) => Shore(x, West.C(x) + z); Vector3 Sea(float x, float off) => Shore(x, West.C(x) - off);
            // Asked for only when the race starts: before the land is laid out nothing has a height.
            Vector3[] Palisades() => new[] { Shore(-790, West.C(-790)), Shore(-897, 110), Shore(-1010, 142), Bluff(-1300, 84), Bluff(-1570, 92), Bluff(-1716, 110), Bluff(-1560, 0), Bluff(-1240, 0), Bluff(-960, 0), Shore(-897, 110), Shore(-1010, 142), Bluff(-1300, 84), Bluff(-1570, 92), Bluff(-1716, 110), Bluff(-1560, 0), Bluff(-1100, 0) };
            var night = Job("Night Boat", "motor-boat", 40000, 420, "eyes", "They never saw your wake", Skip, () => Sea(-250, 66), "Three crates in the water, one boat that isn't on any list.", () => BoatRun(Sea(-250, 110), new[] { Sea(-470, 320), Sea(-930, 420), Sea(-1380, 350) }, "Pick up the crates", Sea(-1700, 70), "Will Rogers Beach", 3, "Take the night boat out")); night.When = () => Save.minute >= 20 * 60 || Save.minute < 5 * 60; night.Dirty = true;
            return new[]
            {
                Job("Longhorn Drive", "barn", 15000, 480, "eyes", "Not one wandered off", Wade, () => Shore(-646, 6438), "Fourteen head up Exchange Avenue, with everybody watching.",
                    () => SaddleUp(Shore(-640, 6446), 180, "Get on your horse", "Exchange Avenue"),
                    () => Herd(new[] { Shore(-640, 6474), Shore(-640, 6560), Shore(-640, 6660), Shore(-640, 6770), Shore(-640, 6848) }, 14, 16, "Take the herd up Exchange Avenue", "The stock pens", Wade, 2, "Stay behind them and stay wide. They walk away from you. That's the whole trick.", new[] { "My granddad did this for four million head. He said it never got quiet.", "Watch the brindle one. He wants a doughnut.", "Under the sign, and on up to the pens.", "You could do this for a living. It'd be a bad living." })),
                Job("Oil Field Derby", "horse", 12000, 300, "trophy", "First from flag to flag", Birdie, () => Shore(-1340, 4790), "Twice a day we find out whose horse is lying.",
                    () => HorseRace(new[] { Shore(-1346, 4776), Shore(-1476, 4772), Shore(-1606, 4776), Shore(-1738, 4776), Shore(-1850, 4860), Shore(-1862, 5040), Shore(-1850, 5220), Shore(-1735, 5330), Shore(-1660, 5160), Shore(-1540, 5130), Shore(-1476, 4950), Shore(-1352, 4945), Shore(-1346, 4800) }, "Oil Field", new[] { Buck_, Hattie, Dub }, "There's always another race.")),
                Job("Eight Seconds", "stadium", 10000, 300, "crown", "Never touched the rail", Rowdy, () => Shore(-646, 6771), "The bull's rested. The doctor's here. We're nearly ready.", EightRide),
                Job("Palisades Loop", "racing-car", 20000, 300, "trophy", "Led from the second gate", Marco, () => Bluff(-800, 14), "Up the canyon, over the bluffs, down Sunset, home along the water. Twice.",
                    () => RaceTo(Palisades(), "Pacific Coast Highway", new[] { ("Marco", "bl-supra", "#F07F13"), ("Gwen", "bl-s2000", "#F4F6F8"), ("Otis", "bl-m3", "#2D4F8E") }, "The canyon's still there tomorrow", 34)),
                night,
                Job("Antelope Valley Run", "desert", 18000, 480, "trophy", "Ate nobody's dust", Rowdy, () => Known("Joshua Tree Inn"), "Trucks only, if you're proud. Anything, if you aren't.",
                    () => RaceTo(new[] { Known("Joshua Tree Inn"), Known("Palmdale"), Known("Blackbird Airpark"), Known("The BLVD, Lancaster"), Known("Joshua Tree Inn") }, "Joshua Tree Inn", new[] { ("Rowdy", "bl-trail", "#D98E4A"), ("June bug", "bl-suv", "#3F6B58"), ("Tank", "bl-hauler", "#8A2F2A") }, "Shake the sand out and go again", 34)),
                Job("Test Flight", "airplane", 50000, 480, "running-shoe", "Every ring, no wobble", Iris, () => Known("Blackbird Airpark"), "She flies. Probably. That's what the test is for.", TestFlight),
                Job("Avalanche Rescue", "snow-capped-mountain", 25000, 360, "red-heart", "Everybody home before dark", Tess, () => Shore(-3712, 7704), "Slide on Peak 9. Three beepers under the snow, and the clock's running.",
                    () => SledUp(LiftFoot, 270, "Get on the patrol's snowmobile", "Peak 9"), SnowSearch, () => SledTo(LodgeDownShort, "Peak 9", "Back down to the patrol", null)),
            };
        }
        static Vector3[] LodgeDownShort => new[] { SkiLane(2, 7664), Shore(-3958, 7694), Shore(-3842, 7696), LiftFoot };

        IEnumerator TestFlight()
        {
            var dark = Dark("They walk you out to the runway", false); for (float t = 0; t < 0.5f; t += Time.unscaledDeltaTime) { Shade(dark, t / 0.5f); yield return null; } Shade(dark, 1); if (InCar) { MyCar.Stop(); ExitCar(); } StartCoroutine(Lift(dark));
            yield return JetRun(Shore(-4314, 1905), 90, new[] { High(-4314, 95, 2900), High(-4850, 165, 3680), High(-5850, 205, 3300), High(-6000, 90, 2350), High(-5400, 175, 1420), High(-4480, 240, 1270), High(-3560, 195, 1800), High(-3600, 135, 2750), High(-4150, 105, 3300) }, Shore(-5050, 3700), "the dry lake", "Through the rings", Iris,
                "Tower's clear. Lever forward, all the way, and keep her straight.", new[] { "Good climb. The numbers down here agree with you.", "Now low over the boneyard. Lower. That's it.", "Up again, hard. I want to see what the wings say.", "Last one, then the lake. It's five miles long. Try to use the middle." });
        }

        /// Three beepers under the snow. The bar and the beeps say how close; then you get off and dig.
        IEnumerator SnowSearch()
        {
            var lanes = new List<Vector3> { SkiLane(2, 7560), SkiLane(3, 7500), SkiLane(1, 7430), SkiLane(3, 7330), SkiLane(2, 7290) }; int skip = (Save.day * 3 + 1) % 5; lanes.RemoveAt(skip); lanes.RemoveAt((skip + 2) % 4); Clock(storyTest ? 900 : 300, "They ran out of air. Go again"); var snow = Shapes.Mat(Shapes.Hex("#F4F8FC"), 0.1f); string[] thanks = { "I could hear you! The whole time I could HEAR you!", "Is my other ski up there? No? Fine. That's fine.", "I'm never skiing again. Until Saturday." };
            for (int n = 0; n < 3; n++)
            {
                var at = Spot(lanes[n], 1.2f, false); var mound = Prop("Buried", at, n * 70); var m = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(m.GetComponent<Collider>()); m.transform.SetParent(mound.transform, false); m.transform.localScale = new Vector3(2.6f, 0.9f, 2); m.GetComponent<Renderer>().sharedMaterial = snow; var ski = Shapes.Box(mound.transform, new Vector3(0.5f, 0.7f, 0.2f), new Vector3(0.09f, 1.5f, 0.03f), Shapes.Mat(Shapes.Hex(n == 0 ? "#2D6CDF" : n == 1 ? "#F2C230" : "#E2463F"), 0.5f), "Ski"); ski.transform.localRotation = Quaternion.Euler(14, 0, -18);
                bool dug = false; float beep = 0; string text = "Follow the beeper  " + n + " of 3"; Goal("bell", text); goalAt = storyTest ? at : (Vector3?)null; pilot = Pilot.Horse;
                while (FarFrom(at) > 10 || OnHorse && Mathf.Abs(MyCar.Speed) > 1.5f)
                {
                    float d = FarFrom(at), near = Mathf.Clamp01(1 - d / 320); GoalBar(near, Color.Lerp(Hud.Coral, Hud.Mint, near * near)); beep -= Time.deltaTime; if (beep <= 0) { beep = Mathf.Lerp(1.5f, 0.12f, near * near); Sfx("ui_click_002", 0.35f + near * 0.4f); }
                    if (d < 14 && chipText.text == text) GoalText("Right here. Stop and dig"); if (storyTest && d < 10 && OnHorse) MyCar.Stop(); if (!OnHorse && !dying && d > 14) { yield return MountUp("Back on the snowmobile"); Goal("bell", text); goalAt = storyTest ? at : (Vector3?)null; pilot = Pilot.Horse; } yield return null;
                }
                pilot = Pilot.None; OffHorse(); var side = Spot(at + Toward(at) * 1.7f, 0.4f, false); StoryReachable(mound, "dig", "Under the snow", side, Yaw(side, at)).Add(new Act { Name = "Dig", Minutes = 2, Anim = "pickup", Loop = true, OnDone = l => dug = true }); GoalBar(-1, default); Goal("snowflake", "Dig", at, "Under the snow"); goalAt = at; pilot = Pilot.Use; pilotUse = "dig"; while (!dug) yield return null; pilot = Pilot.None; ClearWaypoint(false, true);
                Drop(mound); storyThings.Remove(mound); Burst(at + Vector3.up * 0.6f, Color.white); var body = Avatar.Bodies[(Save.day + n * 3) % Avatar.Bodies.Length]; var a = Mine_(Avatar.Spawn(Town.transform, body.model, (n * 2 + Save.day) % 6, n + 1, 4 + n, 0, "Skier")); a.transform.SetPositionAndRotation(Footing(at), Quaternion.Euler(0, Yaw(at, MePos), 0)); a.Play("idle", false, true); HandsOf(a).Set(PocketPet.Gesture.Kind.Clap); NpcLine(a, thanks[n], 3); Sfx("jingle_skill", 0.6f); GoalBar((n + 1) / 3f, Hud.Mint); yield return Hold_(1.6f); if (n < 2 || !OnHorse) yield return MountUp("Back on the snowmobile");
            }
            NoClock(); GoalBar(-1, default);
        }

        // ---------- Who's hiring ----------

        class Hirer { public Avatar Body; public Thing Sign; } readonly Dictionary<int, Hirer> hirers = new Dictionary<int, Hirer>(); float jobLook, jobWord = 90; int jobDayTold = -1;
        int PayFor(int m) { var def = Tales[m]; return Save.oddDay.Length > m - StoryCount && Save.oddDay[m - StoryCount] == Save.day ? def.Pay / 4 : def.Pay; }

        /// They stand where the job starts; you can see them from down the street.
        void OddJobsTick(bool there, Vector3 me)
        {
            if (!there || StoryOn) { if (hirers.Count > 0) { foreach (var h in hirers.Values) if (h.Body != null) Destroy(h.Body.gameObject); hirers.Clear(); } return; }
            if (jobDayTold != Save.day && StoryFree && !Shooting && (jobWord -= Time.unscaledDeltaTime) <= 0) TellJob(me);
            if (Time.time < jobLook) return; jobLook = Time.time + 1.1f; if (Tales.Length <= StoryCount || Abroad.Coast.Spots.Count == 0) return;
            for (int m = StoryCount; m < Tales.Length; m++)
            {
                var def = Tales[m]; hirers.TryGetValue(m, out var h); var at = def.At(); bool near = Flat(at - me).magnitude < (h == null ? 85 : 105) && (def.When == null || def.When()); if (near == (h != null)) continue; if (!near) { if (h.Body != null) Destroy(h.Body.gameObject); hirers.Remove(m); continue; }
                float feet = Abroad.Feet; Abroad.Feet = at.y; at = Spot(at, 0.7f, false); Abroad.Feet = feet; var w = def.From; h = hirers[m] = new Hirer { Body = Avatar.Spawn(transform, w.Model, w.Skin, w.Hair, w.Top, w.Bottom, w.Name) }; if (w.Hat != null) HatOn.Put(h.Body, w.Hat); h.Body.transform.SetPositionAndRotation(at, Quaternion.Euler(0, Yaw(at, me), 0)); h.Body.Play("idle", false, true); HandsOf(h.Body).Set(PocketPet.Gesture.Kind.Clipboard);
                int job = m; MeetThing(h.Body, w.Name, new Act { Name = def.Name + " · $" + PayFor(m).ToString("N0"), Minutes = 0, Anim = "idle", Blocked = s => StoryOn ? "One thing at a time" : null, OnDone = l => l.OfferOdd(job, h.Body) });
            }
        }

        void OfferOdd(int m, Avatar who)
        {
            var def = Tales[m]; if (who != null) NpcLine(who, def.Text, 3.5f);
            Hud.OpenDial(def.Name, new List<RadialDial.Item>
            {
                new RadialDial.Item { Label = "I'm in", Tag = "$" + PayFor(m).ToString("N0"), Sub = PayFor(m) < def.Pay ? "The big money's once a day" : def.Dirty ? "Cash, and nobody writes it down" : "Paid when it's done", Icon = def.Art, Tint = Hud.Mint, Pick = () => StartCoroutine(TakeOdd(m)) },
                new RadialDial.Item { Label = "Not now", Sub = "They'll be here", Icon = "crescent-moon", Pick = () => { } },
            }, new RadialDial.Options { Icon = def.Art, Text = def.Text });
        }

        IEnumerator TakeOdd(int m) { for (int i = 0; i < 40 && !StoryFree; i++) yield return null; if (StoryOn || !StoryFree) { Toast("Not right now.", true); yield break; } StartMission(m, true); }

        /// Once a day somebody not too far away texts you.
        void TellJob(Vector3 me)
        {
            jobWord = 60; int best = -1; float far = 3200; for (int m = StoryCount; m < Tales.Length; m++) { if (Tales[m].When != null && !Tales[m].When()) continue; float d = Flat(Tales[m].At() - me).magnitude + (m * 37 + Save.day * 101) % 900; if (d < far && Flat(Tales[m].At() - me).magnitude > 120) { far = d; best = m; } } if (best < 0) return;
            jobDayTold = Save.day; var def = Tales[best]; var at = def.At(); Notify("odd" + Save.day, def.From.Name, def.Text + " $" + PayFor(best).ToString("N0") + ".", "Take me there", () => SetWaypoint(at, def.Name), 6);
        }

        IEnumerator OddDone(int m)
        {
            var def = Tales[m]; var s = Tale; int won = (s.fails == 0 ? 1 : 0) | (s.time < def.Par ? 2 : 0) | (s.style ? 4 : 0), k = m - StoryCount, pay = PayFor(m); float time = s.time; if (Save.oddDay.Length < Tales.Length - StoryCount) { Array.Resize(ref Save.oddDay, Tales.Length - StoryCount); Array.Resize(ref Save.oddBest, Tales.Length - StoryCount); }
            Save.oddDay[k] = Save.day; Save.oddBest[k] |= won | 8; partWest = false; s.playing = -1; s.step = s.bits = 0; s.again = false; storyWait = Mathf.Max(storyWait, 90); storyRun.Clear(); if (def.Dirty) Save.dirty += pay; else Earn(pay, def.Name); Sfx("jingle_money", 0.6f); Save[Need.Fun] += 20;
            StoryChip(false); ClearWaypoint(false, true); if (!Shooting) Save.Write(); storyRun.Push(PassCard(m, won, pay, time)); yield break;
        }
    }
}
