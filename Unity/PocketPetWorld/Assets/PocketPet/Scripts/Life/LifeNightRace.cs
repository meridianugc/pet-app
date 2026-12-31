using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Night street races. After ten the regulars park up in a different empty lot every night: neon under the cars, music out
    /// of a trunk, somebody holding the money. Pull in and race one of them through the city, for fun, for cash or for the keys.
    /// They race each other too, and you can bet on it. And sooner or later the police come and everybody runs.
    public partial class Life
    {
        class MeetRacer { public int Who; public NightRacer R; public Car Ride; public Avatar Body; public Vector3 At; public float Yaw; public OwnedCar Yours; public int Model; public bool Out; }
        class MeetFan { public Avatar Body; public Vector3 Run; public bool Bookie, Starter; }

        /// Where they meet. The exact spot is the first clear piece of ground in each area.
        static readonly (string name, Rect area)[] MeetPlaces =
        {
            ("the cell phone lot by the airport", Rect.MinMaxRect(500, 574, 590, 622)),
            ("the paddock at the Silver Bay circuit", Rect.MinMaxRect(1086, 512, 1398, 582)),
            ("the lot in front of the dragway", Rect.MinMaxRect(-400, 414, -236, 486)),
            ("the economy lot by the airport", Rect.MinMaxRect(10, 600, 112, 740)),
            // Los Angeles meets under its freeways (WestRaceCrew: its own people, its own ladder).
            ("the lot under the 10, on the Westside", UnderFreeway(184, 2149)),
            ("the lot under the 110, downtown", UnderFreeway(-69.5f, 3101)),
            ("the lot under the 101, by the concert hall", UnderFreeway(-595, 3101)),
        };
        const int HomeMeets = 4; static Rect UnderFreeway(float x, float z) { var p = West.W(x, 0, z); return new Rect(p.x - MeetW / 2, p.z - MeetD / 2, MeetW, MeetD); }
        bool MeetWest => Abroad.Here != null && Abroad.Here == Abroad.Coast;
        readonly Vector3?[] meetFloor = new Vector3?[MeetPlaces.Length]; readonly bool[] meetLooked = new bool[MeetPlaces.Length];
        const float MeetW = 30, MeetD = 26;

        Transform meetRoot; Vector3 raceMeetAt; int meetNight = -1, meetBuilt; float meetClock, meetRaid = -1, meetGrace, meetNext; bool meetScatter; AudioSource meetMusic;
        readonly List<MeetRacer> meetCars = new List<MeetRacer>(); readonly List<MeetFan> meetFans = new List<MeetFan>(); readonly List<RaceDriver> meetRuns = new List<RaceDriver>();
        internal int ForceMeet = -1;       // for the test tour

        /// Tonight's number: after midnight it's still the same night.
        int NightNo => Save.minute < 4 * 60 ? Save.day - 1 : Save.day;
        bool RaceHours => Save.minute >= 22 * 60 || Save.minute < 4 * 60;
        int MeetPlace => ForceMeet >= 0 ? ForceMeet : MeetWest ? HomeMeets + (NightNo % 3 + 3) % 3 : (NightNo % HomeMeets + HomeMeets) % HomeMeets;
        bool RaceBeat(int i) => (Save.nightBeat & (1 << i)) != 0;
        bool RaceOpen(int i) => i == 0 || i == NightRacer.West || RaceBeat(i - 1);

        /// A clear 30 by 26 metres in the area, nearest its middle.
        Vector3? MeetFloor(int i)
        {
            if (!meetLooked[i]) { var look = MeetLook(i); while (look.MoveNext()) { } }
            return meetFloor[i];
        }

        /// Looking a whole lot over for room held a phone for most of a second, so while you play it's done a bit each frame.
        IEnumerator meetLook; int meetLooking = -1;
        bool MeetLooked(int i)
        {
            if (meetLooked[i]) return true;
            if (meetLook == null || meetLooking != i) { meetLook = MeetLook(i); meetLooking = i; }
            var clock = System.Diagnostics.Stopwatch.StartNew(); while (meetLook.MoveNext()) if (clock.Elapsed.TotalMilliseconds > 1.5) return false;
            meetLook = null; return true;
        }

        IEnumerator MeetLook(int i)
        {
            if (i >= HomeMeets) { var a = MeetPlaces[i].area; meetFloor[i] = new Vector3(a.center.x, 0, a.center.y); meetLooked[i] = true; yield break; }      // measured; the blocks round it may not stand yet
            var r = MeetPlaces[i].area; float best = float.MaxValue;
            for (float x = r.xMin + MeetW / 2; x <= r.xMax - MeetW / 2; x += 3)
                for (float z = r.yMin + MeetD / 2; z <= r.yMax - MeetD / 2; z += 3)
                {
                    float d = (new Vector2(x, z) - r.center).sqrMagnitude; if (d >= best) continue;
                    yield return null; bool ok = true;
                    for (float a = -MeetW / 2; a <= MeetW / 2 && ok; a += 1.5f) for (float b = -MeetD / 2; b <= MeetD / 2 && ok; b += 1.5f) { var p = new Vector3(x + a, 0, z + b); ok = Town.Walkable(p) && !Town.OnRoad(p); }
                    if (ok) foreach (var c in Car.Solids) if (c.Overlaps(new Rect(x - MeetW / 2, z - MeetD / 2, MeetW, MeetD))) { ok = false; break; }
                    if (ok) { best = d; meetFloor[i] = new Vector3(x, 0, z); }
                }
            meetLooked[i] = true;
        }

        void NightRaceTick()
        {
            if (Town == null || !Save.carClaimed) return;
            if (race != RacePhase.Off) { RaceTick(); return; }
            bool on = (RaceHours || ForceMeet >= 0) && (Abroad.Here == null || MeetWest) && !Underground && !Deployed && Save.nightBusted != NightNo;
            if (!on) { if (meetRoot != null && !meetScatter) DropMeet(); else if (meetScatter) ScatterTick(); return; }
            int place = MeetPlace; if (!MeetLooked(place)) return;
            // Word gets around.
            if (Save.nightTold != NightNo && !Shooting && Save.wanted == 0 && !InFight && (Save.nightTold < 0 || NightNo - Save.nightTold >= 3 || Save.nightWins > 0 && NightNo - Save.nightTold >= 2) && MeetFloor(place) is Vector3 told)
            {
                Save.nightTold = NightNo;
                Notify("meet" + NightNo, MeetWest ? "Pollo" : "Nickel", "Cars are out tonight. " + char.ToUpper(MeetPlaces[place].name[0]) + MeetPlaces[place].name.Substring(1) + ". Bring money. Don't bring cops.", "Take me there", () => SetWaypoint(told, "The meet"), 6);
            }
            var me = MePos;
            if (meetRoot != null && (meetNight != place || (raceMeetAt - me).magnitude > 330)) { DropMeet(); return; }
            if (meetScatter) { ScatterTick(); return; }
            if (meetRoot == null)
            {
                if ((new Vector2(me.x, me.z) - MeetPlaces[place].area.center).magnitude > 330 || !(MeetFloor(place) is Vector3 at) || (at - me).magnitude > 260) return;
                meetRoot = new GameObject("Street race meet").transform; meetRoot.SetParent(transform, false); raceMeetAt = at; meetNight = place; meetBuilt = 0; nightLines.Clear(); nightWarm = null; meetClock = 0; meetGrace = 0; meetNext = 40; meetBet = 0;
                meetRaid = UnityEngine.Random.Range(260f, 620f); return;
            }
            if (meetBuilt < 6 + 8) { BuildMeet(meetBuilt++); return; }
            if ((raceMeetAt - me).magnitude > 130) return;
            float dt = Time.deltaTime; meetClock += dt;
            if (Save.wanted > 0 && (raceMeetAt - me).magnitude < 60) { Scatter("You brought cops! Everybody out!"); return; }
            if (!Shooting && meetClock > meetRaid) { Scatter("COPS! Go, go, go!"); return; }
            if (Save.First("street race meet")) Toast("Street racers. Stop your car in the middle and tap Race, or walk up to the one holding the money and bet.");
            SideRaceTick(dt);
            foreach (var f in meetFans) if (f.Body != null && !f.Starter && UnityEngine.Random.value < dt * 0.06f) HandsOf(f.Body).Set(UnityEngine.Random.value < 0.5f ? PocketPet.Gesture.Kind.Film : UnityEngine.Random.value < 0.5f ? PocketPet.Gesture.Kind.Clap : PocketPet.Gesture.Kind.None);
        }

        // ---------- Who's there ----------

        void BuildMeet(int step)
        {
            if (step < 6)
            {
                // Six of the eight show up; the ones you can race next are always there.
                if (Save.nightGone.Length < NightRacer.All.Length) { Array.Resize(ref Save.nightGone, NightRacer.All.Length); Array.Resize(ref Save.nightRide, NightRacer.All.Length); }
                int next = 0; while (next < 7 && RaceBeat(next)) next++;
                int who = meetNight >= HomeMeets ? NightRacer.West + step : next >= 5 ? (step + 2) : step; if (who >= NightRacer.All.Length) return;
                var r = NightRacer.All[who]; var spot = new Vector3((step % 3 - 1) * 8.5f, 0, step < 3 ? 8 : -8);
                var m = new MeetRacer { Who = who, R = r, At = raceMeetAt + spot, Yaw = step < 3 ? 180 + (step - 1) * 9 : (step - 4) * -9 }; m.At.y = Town.GroundY(m.At.x, m.At.z, 0);
                var lost = Save.nightLost.Find(l => l.who == who);
                if (lost != null) { m.Yours = lost.car; m.Model = lost.car.model; } else m.Model = r.Rides[Save.nightGone[who] > Save.day ? 1 - Save.nightRide[who] : Save.nightRide[who]];
                m.Ride = SpawnNightCar(m); meetCars.Add(m);
                m.Body = Avatar.Spawn(meetRoot, r.Body, r.Skin, r.Hair, r.Top, r.Bottom, r.Name); var by = m.At + Quaternion.Euler(0, m.Yaw, 0) * new Vector3(1.9f, 0, 1.2f);
                m.Body.transform.SetPositionAndRotation(by, Quaternion.Euler(0, m.Yaw + 25, 0)); m.Body.Play("idle", false, true); HandsOf(m.Body).Set(step % 2 == 0 ? PocketPet.Gesture.Kind.Arms : PocketPet.Gesture.Kind.None);
                MeetThing(m.Body, r.Name, new Act { Name = "Talk", Minutes = 1, Anim = "idle", OnDone = l => l.NpcLine(m.Body, m.R.Line, 3) });
                if (step == 4)
                {
                    meetMusic = m.Ride.gameObject.AddComponent<AudioSource>(); meetMusic.spatialBlend = 1; meetMusic.minDistance = 6; meetMusic.maxDistance = 70; meetMusic.rolloffMode = AudioRolloffMode.Linear; meetMusic.volume = 0.6f; meetMusic.loop = true;
                    meetMusic.clip = Resources.Load<AudioClip>("PocketPet/Radio/" + (NightNo % 2 == 0 ? "low1" : "neon3")); if (meetMusic.clip != null) meetMusic.Play();
                }
                return;
            }
            int i = step - 6; var kind = Avatar.Bodies[(i * 5 + NightNo) % Avatar.Bodies.Length];
            var at = i == 0 ? new Vector3(-12.6f, 0, 0) : i == 1 ? new Vector3(12.6f, 0, 1.4f) : new Vector3((i % 3 - 1) * 8.5f + 4.1f, 0, (i % 2 == 0 ? 1 : -1) * (5.4f + i * 0.35f));
            var f = new MeetFan { Bookie = i == 0, Starter = i == 1, Body = Avatar.Spawn(meetRoot, kind.model, (i * 7 + 2) % 6, (i * 3 + NightNo) % 6, (i * 5 + 1) % 9, i % 4, i == 0 ? "Penny Books" : i == 1 ? "Flagger" : "Fan") };
            at += raceMeetAt; at.y = Town.GroundY(at.x, at.z, 0); var look = Flat(raceMeetAt + new Vector3(at.x > raceMeetAt.x ? 3 : -3, 0, 0) - at);
            f.Body.transform.SetPositionAndRotation(at, Quaternion.LookRotation(look.sqrMagnitude > 0.1f ? look : Vector3.forward)); f.Body.Play("idle", false, true); f.Run = Flat(at - raceMeetAt).normalized; meetFans.Add(f);
            if (i == 0) { HandsOf(f.Body).Set(PocketPet.Gesture.Kind.Clipboard); MeetThing(f.Body, "Penny Books", new Act { Name = "Side bet", Minutes = 0, Anim = "idle", Blocked = s => meetBet == 1 ? null : "Bets open when two of them line up", OnDone = l => l.OpenSideBet() }); }
        }

        void MeetThing(Avatar a, string title, Act act)
        {
            var col = a.gameObject.AddComponent<CapsuleCollider>(); col.center = new Vector3(0, 0.8f, 0); col.height = 1.6f; col.radius = 0.4f;
            var t = a.gameObject.AddComponent<Thing>(); t.Id = "racer"; t.Title = title; t.Dynamic = true; t.Follow = a.transform; t.Add(act);
        }

        Car SpawnNightCar(MeetRacer m)
        {
            Car c;
            if (m.Yours != null) { c = Car.Spawn(meetRoot, Car.Lineup[Mathf.Clamp(m.Yours.model, 0, Car.Lineup.Length - 1)], m.At, m.Yaw); var mine = PackCurrent(); Unpack(m.Yours); ApplyMods(c); Unpack(mine); }
            else
            {
                var like = Car.Lineup[m.Model];
                var look = like.Copy(); look.Paint = m.R.Paint; look.Loud = 1.15f;
                c = Car.Spawn(meetRoot, look, m.At, m.Yaw);
                if (BlenderCar.Is(like.Kit)) BlenderCar.ApplyKit(c, m.Who > 1 ? RaceKit : null, m.R.Glow);
            }
            c.Ai = true; c.Player = false; c.Running = false; c.Stop(); c.SetUpSound(); if (m.Yours == null) c.EngineMods(new EngineParts { Cam = 1 + m.Who % 3, Exhaust = 3, ExhaustName = m.Who % 2 == 0 ? "Kooks" : "Borla ATAK", Intake = 2 });
            c.Drive(m.At, Quaternion.Euler(0, m.Yaw, 0), 0, false); return c;
        }

        void DropMeet()
        {
            if (meetMusic != null && meetMusic.clip != null) { var clip = meetMusic.clip; meetMusic.Stop(); meetMusic.clip = null; Resources.UnloadAsset(clip); }
            foreach (var m in meetCars) if (m.Ride != null) Car.All.Remove(m.Ride);
            meetCars.Clear(); meetFans.Clear(); meetRuns.Clear(); meetScatter = false; meetBet = 0; meetMusic = null; if (meetRoot != null) Destroy(meetRoot.gameObject); meetRoot = null; meetBuilt = 0;
        }

        // ---------- When the police show up ----------

        void Scatter(string shout)
        {
            meetScatter = true; meetGrace = 0; meetBet = 0; Save.nightBusted = NightNo; if (sideStake > 0) { Earn(sideStake, "Bet returned"); sideStake = 0; }
            foreach (var f in meetFans) if (f.Starter && f.Body != null) NpcLine(f.Body, shout, 3);
            Hud.Say(shout, Hud.Coral, 2.6f); if (meetMusic != null) meetMusic.Stop();
            var nodes = new List<Vector3>(StreetNodes());
            foreach (var m in meetCars)
            {
                if (m.Body != null) m.Body.gameObject.SetActive(false);        // in the car and gone
                if (m.Ride == null || m.Out) continue;
                m.Ride.Running = true; var to = nodes[(m.Who * 13 + NightNo * 7) % nodes.Count];
                for (int k = 0; k < 12 && ((to - raceMeetAt).magnitude > 700 || (to - raceMeetAt).magnitude < 200); k++) to = nodes[UnityEngine.Random.Range(0, nodes.Count)];
                var line = RaceLine.Of(RoadRoute(m.At, to, null, Quaternion.Euler(0, m.Yaw, 0) * Vector3.forward), m.At.y);
                if (line.P.Count > 4) meetRuns.Add(new RaceDriver(m.Ride, line, 7 + m.Who * 0.4f, 24, 0.8f, 0));
            }
            foreach (var f in meetFans) if (f.Body != null) { HandsOf(f.Body).Set(PocketPet.Gesture.Kind.None); f.Body.Play("run", true, true); }
            // Two cruisers come up the nearest streets.
            int sent = 0;
            foreach (var n in nodes) if (sent < 2 && (n - raceMeetAt).magnitude is > 50 and < 220) { var from = n; from.y = Town.GroundY(n.x, n.z, 0); SpawnCruiser(from, Quaternion.LookRotation(Flat(raceMeetAt - n)).eulerAngles.y); sent++; }
        }

        void ScatterTick()
        {
            float dt = Time.deltaTime; meetGrace += dt; bool any = false; var me = MePos;
            foreach (var r in meetRuns) if (r.Car != null && !r.Done) { r.Step(dt, true); if ((r.Car.transform.position - me).magnitude > 170 || r.Done) { Car.All.Remove(r.Car); Destroy(r.Car.gameObject); r.Done = true; } else any = true; }
            foreach (var f in meetFans)
            {
                if (f.Body == null) continue; var t = f.Body.transform; var next = t.position + f.Run * 4.8f * dt;
                if (!Town.Walkable(next + f.Run * 0.5f)) { f.Run = Quaternion.Euler(0, 50, 0) * f.Run; next = t.position; }
                next.y = Town.GroundY(next.x, next.z, next.y); t.SetPositionAndRotation(next, Quaternion.RotateTowards(t.rotation, Quaternion.LookRotation(f.Run), 400 * dt));
                if ((next - raceMeetAt).magnitude > 75) { Destroy(f.Body.gameObject); f.Body = null; } else any = true;
            }
            // Still standing there when they pull in: that's on you.
            if (meetGrace > 9 && Save.wanted == 0 && (me - raceMeetAt).magnitude < 32) { Save.wanted = 1; Hud.Say("Police! Nobody move!", Hud.Coral, 2); }
            if (!any || meetGrace > 45) DropMeet();
        }

        // ---------- They race each other, and you bet ----------

        int meetBet; float sideClock; MeetRacer sideA, sideB, sidePick; int sideStake; float sideOdds; RaceDriver runA, runB; bool sideCalled;       // meetBet: 0 waiting, 1 bets open, 2 racing

        static float SideChance(NightRacer a, NightRacer b) => 1 / (1 + Mathf.Exp((b.Edge - a.Edge) / 0.045f));

        void SideRaceTick(float dt)
        {
            WarmRoutes();
            if (meetBet == 0)
            {
                if ((meetNext -= dt) > 0 || meetCars.Count < 2) return;
                int a = UnityEngine.Random.Range(0, meetCars.Count), b = (a + UnityEngine.Random.Range(1, meetCars.Count)) % meetCars.Count; sideA = meetCars[a]; sideB = meetCars[b];
                meetBet = 1; sideClock = 26; sideCalled = false; Hud.Say(sideA.R.Name + " against " + sideB.R.Name + ". Bets are open!", Hud.Gold, 3); return;
            }
            sideClock -= dt;
            if (meetBet == 1)
            {
                if (sideClock > 0 || Hud.Busy) return;
                var line = NightRoute(SideSeed, 900, 2200); sideNo++; if (line == null) { meetBet = 0; meetNext = 60; Refund(); return; }
                bool aWins = UnityEngine.Random.value < SideChance(sideA.R, sideB.R);
                foreach (var m in new[] { sideA, sideB }) { m.Out = true; m.Ride.Running = true; if (m.Body != null) m.Body.gameObject.SetActive(false); }
                runA = new RaceDriver(sideA.Ride, line, 11, 32, 1, RaceLine.Side) { Push = aWins ? 1.03f : 0.98f }; runB = new RaceDriver(sideB.Ride, line, 11, 32, 1, -RaceLine.Side) { Push = aWins ? 0.98f : 1.03f };
                foreach (var f in meetFans) if (f.Starter && f.Body != null) HandsOf(f.Body).Set(PocketPet.Gesture.Kind.Wave);
                meetBet = 2; Hud.Say("They're off!", Hud.Mint, 1.6f); return;
            }
            if (!runA.Done) runA.Step(dt, true); if (!runB.Done) runB.Step(dt, true);
            if (!sideCalled && (runA.Done || runB.Done))
            {
                sideCalled = true; var won = runA.Done && (!runB.Done || runA.V >= runB.V) ? sideA : sideB; bool yours = sidePick == won; Hud.Say(won.R.Name + " takes it!", yours && sideStake > 0 ? Hud.Mint : Hud.Gold, 2.6f);
                if (sideStake > 0) { if (yours) { int pay = Mathf.RoundToInt(sideStake * sideOdds); Earn(pay, "Side bet"); Toast(won.R.Name + " came in. $" + pay.ToString("N0") + " for you."); } else Toast("There goes your $" + sideStake.ToString("N0") + ".", true); sideStake = 0; }
                foreach (var f in meetFans) if (f.Body != null && !f.Bookie) HandsOf(f.Body).Set(PocketPet.Gesture.Kind.Clap);
            }
            if (runA.Done && runB.Done)
            {
                foreach (var m in new[] { sideA, sideB }) Home2(m);
                meetBet = 0; sidePick = null; meetNext = UnityEngine.Random.Range(50f, 90f);
            }
        }

        void Refund() { if (sideStake > 0) { Earn(sideStake, "Bet returned"); sideStake = 0; } }

        /// Back in their own spot, leaning on the car again.
        void Home2(MeetRacer m) { m.Out = false; if (m.Ride != null) { m.Ride.Drive(m.At, Quaternion.Euler(0, m.Yaw, 0), 0, false); m.Ride.AiGas = 0; m.Ride.Running = false; } if (m.Body != null) { m.Body.gameObject.SetActive(true); m.Body.Play("idle", true, true); } }

        void OpenSideBet()
        {
            if (meetBet != 1 || sideStake > 0) { Toast(sideStake > 0 ? "Your money's down already." : "Too late. They're gone.", true); return; }
            var items = new List<RadialDial.Item>();
            foreach (var m in new[] { sideA, sideB })
            {
                var pick = m; var other = m == sideA ? sideB : sideA; float odds = Mathf.Clamp(0.92f / SideChance(m.R, other.R), 1.1f, 8);
                foreach (int bet in new[] { 100, 500, 2500, 10000 })
                    items.Add(new RadialDial.Item { Label = m.R.Name, Tag = "$" + bet.ToString("N0"), Sub = "Pays $" + Mathf.RoundToInt(bet * odds).ToString("N0"), Tint = Shapes.Hex(m.R.Tint), Enabled = Save.money >= bet, Icon = bet < 500 ? "coin" : bet < 2500 ? "dollar-banknote" : bet < 10000 ? "money-bag" : "gem-stone",
                        Pick = () => { if (meetBet != 1 || Save.money < bet) { Toast("Too late. They're gone.", true); return; } Spend(bet, "Side bet"); sideStake = bet; sideOdds = odds; sidePick = pick; sideClock = Mathf.Min(sideClock, 4); Toast("$" + bet.ToString("N0") + " on " + pick.R.Name + "."); } });
            }
            Hud.OpenDial("Who wins?", items, new RadialDial.Options { Icon = "racing-car", Confirm = true });
        }

        // ---------- The way round ----------

        /// Ways round that are already worked out, by seed. Finding one takes a few hundred searches of the map, so the next ones are
        /// found a street at a time while everybody stands around talking.
        readonly Dictionary<int, RaceLine> nightLines = new Dictionary<int, RaceLine>(); IEnumerator nightWarm; int nightWarming; int sideNo;
        int SideSeed => NightNo * 31 + 100000 + sideNo;

        void WarmRoutes()
        {
            if (nightWarm != null) { if (!nightWarm.MoveNext()) nightWarm = null; return; }
            int want = -1; bool side = false; if (!nightLines.ContainsKey(SideSeed)) { want = SideSeed; side = true; } else foreach (var m in meetCars) if (!nightLines.ContainsKey(Save.day * 8 + m.Who)) { want = Save.day * 8 + m.Who; break; }
            if (want < 0) return; nightWarming = want; nightWarm = side ? RouteSteps(want, 900, 2200) : RouteSteps(want, 1300, 3200);
        }

        /// Out through the city and back to the lot, by real streets. The same seed is always the same race.
        RaceLine NightRoute(int seed, float least, float most)
        {
            if (nightLines.TryGetValue(seed, out var known)) return known;
            var steps = nightWarm != null && nightWarming == seed ? nightWarm : RouteSteps(seed, least, most); while (steps.MoveNext()) { } nightWarm = null; return nightLines[seed];
        }

        IEnumerator RouteSteps(int seed, float least, float most)
        {
            var rng = new System.Random(seed * 7919 + 17); SnapToRoad(raceMeetAt, true, out var start); start.y = Town.GroundY(start.x, start.z, 0); nightLines.Remove(seed);
            var all = new List<Vector3>(StreetNodes()); var near = all.FindAll(n => { float d = Flat(n - start).magnitude; return d > 160 && d < most * 0.42f; }); if (near.Count < 2) near = all.FindAll(n => Flat(n - start).magnitude < most);
            if (near.Count < 2) { nightLines[seed] = null; yield break; }
            List<Vector3> best = null; float bestOff = float.MaxValue;
            for (int k = 0; k < 24; k++)
            {
                Vector3 a = near[rng.Next(near.Count)], b = near[rng.Next(near.Count)]; if ((a - b).magnitude < 120) continue;
                var pts = RoadRoute(start, a, null, null); void On(Vector3 to) { var h = pts[pts.Count - 1] - pts[pts.Count - 2]; var more = RoadRoute(pts[pts.Count - 1], to, null, h); more.RemoveAt(0); pts.AddRange(more); }
                yield return null; if (pts.Count < 2) continue; On(b); yield return null; On(start);
                float len = PathLength(pts), off = len < least ? least - len : len > most ? len - most : 0;
                // No turning round in the road.
                for (int i = 1; i < pts.Count - 1; i++) if (Vector3.Dot((pts[i] - pts[i - 1]).normalized, (pts[i + 1] - pts[i]).normalized) < -0.6f) off += 1200;
                if (off < bestOff) { bestOff = off; best = pts; if (off <= 0) break; } yield return null;
            }
            nightLines[seed] = best == null ? null : RaceLine.Of(best, start.y);
        }
    }
}
