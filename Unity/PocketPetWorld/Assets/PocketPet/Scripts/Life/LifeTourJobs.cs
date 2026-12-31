using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Month one: guard the embassy road, run the convoys, and find out who's selling the routes. Eight jobs, picked off the map
    /// table, each one different: a drive, a walk with somebody worth killing, a school at night, people tied up in a hospital,
    /// your squad seen from a roof, a market full of families, a night in the fort, and the cinema.
    public partial class Life
    {
        internal class TourJob { public string Name, Icon, Says, Brief; public int Days, Bonus, Light; public Vector2 Flag; public bool Solo, Only; public int Zone; }   // Light: 0 day, 1 night, -1 you pick
        internal static readonly TourJob[] TourJobs =
        {
            new TourJob { Name = "Water run", Icon = "delivery-truck", Days = 2, Bonus = 1200, Light = 0, Flag = new Vector2(262, 90), Says = "Two trucks of water to the hospital. Drive ours. Look at the road, not at the houses.", Brief = "Drive the convoy from the embassy to the hospital. Go round what doesn't belong on the road, or stop and shoot it" },
            new TourJob { Name = "The judge", Icon = "balance-scale", Days = 2, Bonus = 1500, Light = -1, Flag = new Vector2(232, 24), Says = "Judge Rashad is meeting the elders at the clock tower. She walks. She always walks.", Brief = "Walk her from the embassy to the clock tower alive. She gets down when it's loud. Stand between" },
            new TourJob { Name = "The school", Icon = "open-book", Days = 3, Bonus = 1800, Light = 1, Solo = true, Flag = new Vector2(44, 203), Says = "They keep a book in there with every truck of ours in it. I want to read it.", Brief = "Get in at night, take the ledger, get out. $1,200 more if nobody knew you were there" },
            new TourJob { Name = "Two nurses", Icon = "hospital", Days = 2, Bonus = 2400, Light = -1, Solo = true, Flag = new Vector2(117, 197), Says = "Two nurses, second hour. They've been told what happens at four o'clock.", Brief = "Find them in the hospital, cut them loose and bring them to the truck. You have four minutes" },
            new TourJob { Name = "From the roof", Icon = "eyes", Days = 2, Bonus = 1600, Light = 0, Flag = new Vector2(262, 150), Says = "We walk down the long street, slow. You sit up there and keep us walking.", Brief = "Climb up, and clear the way for the four of them. If they're all down at once, it's over" },
            new TourJob { Name = "Market day", Icon = "shopping-bags", Days = 2, Bonus = 2000, Light = 0, Solo = true, Flag = new Vector2(98, 335), Says = "It's full of families and five of the Column. Know which is which before you do anything.", Brief = "Clear the covered market with the families still in it. Hit one of them and there's no bonus, and worse" },
            new TourJob { Name = "The fort", Icon = "tent", Days = 3, Bonus = 3000, Light = 1, Flag = new Vector2(202, 337), Says = "They want it back tonight. We've got sandbags and mines, and eight hours of dark.", Brief = "Put down sandbags and mines, then hold the old fort until it's light" },
            new TourJob { Name = "The cinema", Icon = "clapper-board", Days = 3, Bonus = 5000, Light = 1, Flag = new Vector2(116, 77), Says = "Somebody's selling our roads. Tonight he gets paid. Go and see who comes.", Brief = "Get close enough to hear them. What you do then is up to you" },
            new TourJob { Name = "The road up", Icon = "delivery-truck", Days = 3, Bonus = 3000, Light = 0, Zone = 1, Flag = new Vector2(126, 128), Says = "Two trucks, one road, rock on both sides. If I was them I'd do it there. So would you.", Brief = "Follow Boone up to the village. If his truck stops, get them out of it and into yours" },
            new TourJob { Name = "Tea with the elder", Icon = "teacup-without-handle", Days = 4, Bonus = 3400, Light = 0, Zone = 1, Flag = new Vector2(160, 146), Says = "Haji Karim decides who sleeps in that valley. Drink what he gives you. All of it.", Brief = "Sit with him, listen, and be ready for it to stop being quiet. Kite is twenty minutes away" },
            new TourJob { Name = "The caves", Icon = "hot-springs", Days = 4, Bonus = 3600, Light = 1, Solo = true, Zone = 1, Flag = new Vector2(104, 262), Says = "A doctor and two people who had the bad luck to be standing next to her.", Brief = "Find the cave at night, cut them loose, bring them down to the road. $1,500 more if nobody wakes up" },
            new TourJob { Name = "Something buzzing", Icon = "high-voltage", Days = 3, Bonus = 3000, Light = 0, Zone = 1, Flag = new Vector2(220, 60), Says = "Every morning something the size of a dog drops something on somebody. Find out whose dog.", Brief = "Shoot down their drones, then go and find who's holding the stick" },
            new TourJob { Name = "The bridge", Icon = "bridge-at-night", Days = 4, Bonus = 4000, Light = -1, Solo = true, Zone = 1, Flag = new Vector2(252, 291), Says = "Three of our own trucks are coming down that road, and none of us are in them.", Brief = "Three charges on the bridge, then wait until they're on it. $700 for every truck that goes down with it" },
            new TourJob { Name = "Kite is down", Icon = "helicopter", Days = 4, Bonus = 4600, Light = 0, Zone = 1, Flag = new Vector2(294, 218), Says = "Kite Two went in behind the ridge. Everybody saw the smoke. EVERYBODY.", Brief = "Get to the crew before anybody else does, hold on until help lands, and carry the pilot out" },
            new TourJob { Name = "The long walk", Icon = "snow-capped-mountain", Days = 5, Bonus = 5200, Light = 1, Only = true, Zone = 1, Flag = new Vector2(42, 98), Says = "If it ever goes wrong up there: walk at night, sleep in the day, and don't leave anybody.", Brief = "Cut off, no radio, one of yours bleeding on your shoulder. Two nights to the roadblock. Get them both home" },
            new TourJob { Name = "The man who buys roads", Icon = "handshake", Days = 5, Bonus = 8000, Light = 1, Zone = 1, Flag = new Vector2(230, 72), Says = "He sent you a card. An actual card. Dinner, tonight, at the farm. Come unarmed.", Brief = "Go and sit down with him. What you do about what he says is up to you" },
            new TourJob { Name = "Three pictures", Icon = "camera", Days = 3, Bonus = 4200, Light = 1, Solo = true, Zone = 2, Flag = new Vector2(206, 30), Says = "Nobody will believe us about the port. So bring me something they can hold in their hand.", Brief = "Get close at night and photograph the black boxes, what's under the tarp, and who she's meeting. $1,500 more if nobody saw you" },
            new TourJob { Name = "The Halcyon", Icon = "ship", Days = 3, Bonus = 4600, Light = 1, Zone = 2, Flag = new Vector2(88, 150), Says = "She's sailing at four with a full deck, and she came in empty of everything on her papers.", Brief = "Up the ladder, open three boxes on her deck, then a charge under the stern. She sails when the clock runs out" },
            new TourJob { Name = "The valves", Icon = "factory", Days = 3, Bonus = 4800, Light = 0, Zone = 2, Flag = new Vector2(290, 184), Says = "They lit the refinery. There are three valves, and all three of them are inside the fire.", Brief = "Shut three valves before it reaches the tanks. Every one of them buys you a little time" },
            new TourJob { Name = "Fuel run", Icon = "fuel-pump", Days = 4, Bonus = 5200, Light = 0, Zone = 2, Flag = new Vector2(114, 330), Says = "Six thousand liters, for a hospital with a generator and no patience. Don't let anybody smoke.", Brief = "Drive the tanker the whole length of the port and out of the gate. What's left in it is what you're paid for" },
            new TourJob { Name = "Side by side", Icon = "handshake", Days = 4, Bonus = 5600, Light = 0, Zone = 2, Flag = new Vector2(164, 70), Says = "Harrow signed something. Today we walk with Corvus. Their captain's called Stroud. He smiles a lot.", Brief = "Walk through the yard with Captain Stroud's people, and keep an eye on the ones behind you" },
            new TourJob { Name = "The last helicopter", Icon = "helicopter", Days = 4, Bonus = 6400, Light = 0, Flag = new Vector2(262, 30), Says = "Karsa's going. The embassy has six people left in it and a phone nobody answers.", Brief = "Walk them to the square and hold it while Kite takes them out, two at a time" },
            new TourJob { Name = "The gate", Icon = "shield", Days = 2, Bonus = 8000, Light = 0, Zone = 2, Flag = new Vector2(200, 58), Says = "Part one of three. We've got a tank. One. Stay next to it, and keep people off it.", Brief = "Clear the road for the tank, and when it meets the other one, go and do something about that by hand" },
            new TourJob { Name = "The refinery", Icon = "gear", Days = 2, Bonus = 9000, Light = 0, Zone = 2, Flag = new Vector2(310, 148), Says = "Part two. Osman ran that place for thirty years. Give him two minutes at his own desk.", Brief = "Walk the engineer to the control room and hold it until the pumps are ours" },
            new TourJob { Name = "The last pier", Icon = "anchor", Days = 2, Bonus = 12000, Light = 1, Zone = 2, Flag = new Vector2(50, 311), Says = "Part three. She's leaving by water. There's a light at the end of that wall and she'll be standing under it.", Brief = "The quay, the ship, and then as fast as you can run to the light" },
            new TourJob { Name = "The bread line", Icon = "locomotive", Days = 2, Bonus = 0, Light = 0, Zone = 3, Flag = new Vector2(182, 100), Says = "There's a last train out of Sorvin, and there are people who won't leave the bread queue to get on it.", Brief = "Five people, a town being shelled, and three and a half minutes to the platform" },
            new TourJob { Name = "The man with the rifle", Icon = "bullseye", Days = 3, Bonus = 0, Light = 0, Zone = 3, Flag = new Vector2(64, 140), Says = "Nobody in that trench has stood up straight since October.", Brief = "Climb the grain elevator, find the glass before it finds you, and don't shoot twice from the same place" },
            new TourJob { Name = "Their trench", Icon = "bomb", Days = 3, Bonus = 0, Light = 1, Solo = true, Zone = 3, Flag = new Vector2(190, 280), Says = "Three hundred feet between their line and ours. At night you can hear them cough.", Brief = "Crawl across in the dark, three charges in their trench, and home before it goes. When a light goes up, don't move" },
            new TourJob { Name = "The hum", Icon = "video-game", Days = 3, Bonus = 0, Light = 0, Zone = 3, Flag = new Vector2(268, 309), Says = "They sit in a cellar with goggles on and fly them into people. Somebody has to go and knock.", Brief = "Cross the open field under their drones, take the farm, and pull it all out of the wall" },
            new TourJob { Name = "The crossing", Icon = "shield", Days = 4, Bonus = 0, Light = 0, Zone = 3, Flag = new Vector2(180, 212), Says = "They want the road, and the road goes through that trench. So do we.", Brief = "Sandbags, mines, and four times they come over the top. The last time, they bring a tank" },
            new TourJob { Name = "The guns", Icon = "crossed-flags", Days = 5, Bonus = 0, Light = 1, Zone = 3, Flag = new Vector2(308, 306), Says = "Three guns, one of every four shells since autumn, and Corvus's own people round them. This is all they've got left.", Brief = "Round their line through the west wood, and put all three of them out. Then somebody will want to talk" },
        };
        const int JobWater = 0, JobJudge = 1, JobSchool = 2, JobNurses = 3, JobRoof = 4, JobMarket = 5, JobFort = 6, JobCinema = 7;

        int tourJob = -1, jobStep; bool tourSolo, jobNight, jobLoud, jobEnding; float jobAt, clockJob, saidJob; readonly List<Escort> escorts = new List<Escort>(); Transform jobThing; int waveJob;
        class RoadBomb { public Transform T; public bool Real, Said, Gone; }
        readonly List<RoadBomb> bombs = new List<RoadBomb>(); readonly List<Transform> mines = new List<Transform>(); readonly List<(FightMap.Box box, Vector2Int[] cells)> bags = new List<(FightMap.Box, Vector2Int[])>(); int bagsLeft, minesLeft;
        float truckHp, truckGunAt, truckGunRest, truckSpark; readonly List<Vector3> truckTrail = new List<Vector3>(); Transform truckTwo; readonly Transform[] truckTwoWheels = new Transform[4]; float truckTwoAt;

        internal bool TourDid(int k) => (Save.tourDone & 1 << k) != 0;
        internal int TourCount { get { int n = 0; for (int k = 0; k < MonthOneJobs; k++) if (TourDid(k)) n++; return n; } }
        /// They come one after the other, with a second one to pick from; the last waits for all the rest.
        internal bool TourOpen(int k) { if (k >= JobBread) return FrontOpen(k); if (k >= MonthTwoJobs) return PortOpen(k); if (k >= MonthOneJobs && Save.tourTwo == 0) return false; if (TourDid(k)) return true; if (k >= MonthOneJobs) { if (k == JobVarga) return PassCount == MonthTwoJobs - 1 - MonthOneJobs; int open = 0; for (int i = MonthOneJobs; i < k; i++) if (!TourDid(i)) open++; return open <= 1 && (k == JobRoad || PassCount > 0); } if (k == JobCinema) return TourCount == MonthOneJobs - 1; int before = 0; for (int i = 0; i < k; i++) if (!TourDid(i)) before++; return before <= 1 && (k == 0 || TourCount > 0); }
        internal int PayFor(int k, bool night, bool solo) { if (onBid != null) return onBid.price; int p = TourRate * TourJobs[k].Days + TourJobs[k].Bonus; if (TourDid(k)) p /= 2; if (night && TourJobs[k].Light < 0) p += NightPay; return solo ? p * 3 / 2 : p; }
        float JobSince => Time.time - jobAt;
        void JobTo(int step) { jobStep = step; jobAt = Time.time; }

        // ---------- Out and back ----------

        internal void GoOnTour(int k, bool night, bool solo) { if (contractBusy || !AtBase) return; solo |= TourJobs[k].Only; if (!solo && HandsOut.Count == 0) { Toast("Nobody is fit to go with you. Sleep on it, or hire somebody by the helipad.", true); return; } StartCoroutine(GoOut(k, night, solo)); }
        IEnumerator GoOut(int k, bool night, bool solo)
        {
            contractBusy = true; Hud.CloseModal(); yield return Curtain(1, 0.5f);
            if (TourJobs[k].Zone != karsa.Varos.Zone || k == JobBridge && bridgeGone) { bridgeStands = k == JobBridge; yield return ZoneTo(TourJobs[k].Zone, true); bridgeStands = false; } TourClear(); EndMission(); ClearFoes(); TourLight(night, JobFires(k)); mission = ContractMission; missionStage = JobStage; stageAt = karsaFightAt = Time.time; order = CrewOrder.Cover; RadioFresh(); pulledUp = false;
            tourJob = k; tourSolo = solo; jobNight = night; jobLoud = jobEnding = false; jobStep = waveJob = 0; jobAt = Time.time; clockJob = saidJob = 0; omenAt = Time.time + 25; civHits = 0; Save.hp = 100; Save.armor = ArmorFull; Save.plates = PlatesMost; mag = -1; magGun = -1; reloadUntil = 0; cityTrail.Clear(); crouched = false; You.ResetAll();
            SquadBack(); JobSetUp(k); if (solo) SquadAway(); yield return null; yield return null; yield return null; yield return Curtain(0, 0.8f); contractBusy = false;
        }

        /// Where something's burning on that one at night.
        static Vector2[] JobFires(int k) => k >= JobBread ? FrontFires(k) : k >= MonthTwoJobs ? PortFires(k) : k >= MonthOneJobs ? PassFires(k) : k == JobJudge ? new[] { new Vector2(267, 60), new Vector2(257, 118), new Vector2(230, 168), new Vector2(188, 166) } : k == JobSchool ? new[] { new Vector2(60, 172), new Vector2(38, 190), new Vector2(50, 215), new Vector2(92, 160) } : k == JobNurses ? new[] { new Vector2(100, 150), new Vector2(101, 186), new Vector2(118, 178), new Vector2(120, 204) } : k == JobFort ? new[] { new Vector2(202, 345), new Vector2(184, 330), new Vector2(202, 318), new Vector2(216, 338) } : new[] { new Vector2(100, 84), new Vector2(116, 72), new Vector2(122, 88), new Vector2(98, 118) };

        void JobStart(float x, float z, float yaw) { You.Place(CityStandAt(x, z), yaw); DeployCamera(yaw); Rig.ShoulderFrom(yaw); SquadRound(You.transform.position - Quaternion.Euler(0, yaw, 0) * Vector3.forward * 3.5f); }
        void Side(string who, string line, float secs = 3) { if (!tourSolo || who == "Kite") Radio(who, line, secs); else Radio("Imani", line, secs); }

        void JobClear()
        {
            PassClear(); PortClear(); FrontClear(); tourJob = -1; foreach (var e in escorts) if (e.B != null) Destroy(e.B.gameObject); escorts.Clear(); jobThing = null; bombs.Clear(); mines.Clear(); foreach (var (box, cells) in bags) { FightMap.Sills.Remove(box); foreach (var c in cells) { karsa.Grid.Block(c, false); karsa.Dry?.Block(c, false); } } bags.Clear(); truckTwo = null; truckTrail.Clear(); if (watcher != null) Destroy(watcher.gameObject); watcher = null;
        }

        void JobSetUp(int k)
        {
            switch (k)
            {
                default: if (k >= JobBread) FrontSetUp(k); else if (k >= MonthTwoJobs) PortSetUp(k); else PassSetUp(k); break;
                case JobWater: WaterRun(); break;
                case JobJudge: JobStart(262, 30, 0); escorts.Add(NewEscort("Judge Rashad", "Suit_Female", 3, 5, 1, 1, 263.5f, 27)); SamiComes(260, 27); SetObjective(CityStandAt(180, 160), "Walk the judge to the clock tower"); Side("Dalton", "Slow and boring. If it's boring, we did it right.", 3.4f); break;
                case JobSchool:
                    JobStart(97, 168, -75); jobThing = WarProps.Put("crate", tourLoose); jobThing.position = CityStandAt(44, 203, 9); jobThing.localScale = Vector3.one * 0.6f; Guards(new Rect(34, 180, 20, 46), 6); SetObjective(jobThing.position, "Find the ledger in the school"); HoldBack(97, 165);
                    Side("Imani", "Six that I can see. Stay out of their light. If you haven't got a silencer, use the knife.", 4.4f); break;
                case JobNurses:
                    JobStart(97, 146, 0); for (int i = 0; i < 2; i++) { var e = NewEscort(i == 0 ? "Nurse Amina" : "Nurse Tarek", i == 0 ? "Casual2_Female" : "Casual_Male", 3 + i, 2 + i * 3, 0, 0, 117 + i * 1.6f, 197); var w = WoundPose.On(e.B); w.Now = WoundPose.Shape.Kneel; w.Arms = WoundPose.Hands.Head; escorts.Add(e); }
                    Holders(new Rect(104, 180, 26, 34), 6); clockJob = 240; ParkTruck(95.4f, 141, 4); SetObjective(escorts[0].B.transform.position, "Get to the nurses"); Side("Vance", "Four minutes. I know both of them. Go.", 3); break;
                case JobRoof: RoofJob(); break;
                case JobMarket:
                    JobStart(97, 304, 0); Families(new Rect(70, 323, 56, 24), 8); Holders(new Rect(68, 322, 60, 26), 5); SetObjective(CityStandAt(98, 335, 8), "Clear the covered market"); Side("Boone", "Hands. Look at the hands. If there's a melon in them, leave it.", 3.6f); break;
                case JobFort:
                    JobStart(202, 336, 180); bagsLeft = 6; minesLeft = 5; SetObjective(You.transform.position, "Make it ready"); if (objBeacon != null) objBeacon.SetActive(false); HoldFort(); Side("Dalton", "Bags where you want to stand, mines where you don't. Tell me when you're done.", 4); break;
                case JobCinema:
                    JobStart(97, 112, 90); { var at = CityStandAt(116, 77, 9); var e = NewEscort("Reece", "Casual2_Male", 0, 5, 103, 4, 0, 0); e.B.transform.position = at; escorts.Add(e); reece = e.B; for (int i = 0; i < 3; i++) { var o = Quaternion.Euler(0, 60 + i * 60, 0) * Vector3.forward * 2.6f; var f = Talon(CityStand(new Vector2(at.x + o.x, at.z + o.z), 3), true, 70); MakeCalm(f, at); f.Story = true; f.Round = f.Pos; f.RoundAt = Time.time + 9999; f.Body.transform.rotation = Quaternion.LookRotation(Flat(at - f.Pos)); } Guards(new Rect(106, 62, 20, 30), 2); }
                    HoldBack(97, 114); SetObjective(reece.transform.position, "Get close enough to hear them"); Side("Dalton", "We're staying back. Whoever it is, he knows our faces.", 3.6f); break;
            }
        }

        Escort NewEscort(string name, string model, int skin, int hair, int top, int bottom, float x, float z) { var b = Avatar.Spawn(tourLoose, model, skin, hair, top, bottom, name, -1, 1, 1); b.transform.position = CityStandAt(x, z, 8); b.Play("idle", true, true); if (OnFront) b.gameObject.AddComponent<SandFeet>(); return new Escort { B = b }; }
        void SamiComes(float x, float z) { var e = NewEscort("Sami", "Casual3_Male", 3, 2, 9, 2, x, z); sami = e.B; escorts.Add(e); Vests.Wear(e.B, 1, CamoHex); }
        void HoldBack(float x, float z) { postsOn = true; lakePace = 2; for (int i = 0; i < 4; i++) lakePosts[i] = (CityStandAt(x + (i % 2) * 2.2f, z - i * 1.7f, 3), i * 95); }
        void AllIn() { postsOn = false; for (int i = 0; i < 4; i++) lakePosts[i] = null; }

        /// People who don't know you're there, about this place.
        void Guards(Rect r, int n) { foreach (var f in PutFoes(r, n, 62)) { MakeCalm(f, new Vector3(CT(r.center.x, 0).x, 0, CT(0, r.center.y).z)); f.Story = true; } }
        /// People who do, or will soon.
        void Holders(Rect r, int n) { foreach (var f in PutFoes(r, n, 65)) f.NextShot = Time.time + Random.Range(2f, 4f); }
        List<Foe> PutFoes(Rect r, int n, float hp)
        {
            var l = new List<Foe>(); var me = You.transform.position;
            for (int tries = 0; tries < 160 && l.Count < n; tries++)
            {
                var at = CT(Random.Range(r.xMin, r.xMax), Random.Range(r.yMin, r.yMax)); if ((at - me).sqrMagnitude < 256 || !karsa.Grid.Stand(at, 0.4f) || WarCity.Wet(at) || l.Exists(o => (o.Pos - at).sqrMagnitude < 12)) continue;
                if (civs.Exists(c => (c.Home - at).sqrMagnitude < 2) || escorts.Exists(e => (e.B.transform.position - at).sqrMagnitude < 3)) continue; var f = Talon(at, true, hp); f.Body.transform.rotation = Quaternion.Euler(0, Random.value * 360, 0); l.Add(f);
            }
            return l;
        }

        // ---------- Every frame of a job ----------

        void JobRun(float dt, Vector3 me, int left)
        {
            WatcherTick(dt); if (jobEnding) { jobButtonUp = false; ShowScoreButton(null); return; } jobButtonUp = false;
            if (!jobLoud && (tourJob == JobSchool || tourJob == JobCinema) && foes.Exists(f => f.Team == 2 && f.Active && !f.Calm)) { jobLoud = true; karsaFightAt = Time.time; JobHeard(me); }
            switch (tourJob)
            {
                default: if (tourJob >= JobBread) FrontRun(dt, me, left); else if (tourJob >= MonthTwoJobs) PortRun(dt, me, left); else PassRun(dt, me, left); break;
                case JobWater: WaterTick(dt, me, left); break;
                case JobJudge: JudgeTick(dt, me, left); break;
                case JobSchool: SchoolTick(dt, me); break;
                case JobNurses: NursesTick(dt, me); break;
                case JobRoof: RoofTick(dt, me, left); break;
                case JobMarket: MarketTick(dt, me, left); break;
                case JobFort: FortTick(dt, me, left); break;
                case JobCinema: CinemaTick(dt, me, left); break;
            }
            if (!jobButtonUp && !Bandage(dt, me)) ShowScoreButton(null);
        }

        void JobText(string s) { if (objectiveText == s) return; objectiveText = s; ShowObjective(); }

        /// Paid, or not. A second time round pays half.
        void JobOver(bool won, string said, int extra = 0)
        {
            if (jobEnding) return; jobEnding = true; int k = tourJob; var j = TourJobs[k]; int pay = won ? Mathf.Max(0, PayFor(k, jobNight, tourSolo) + extra) : 0; bool first = won && !TourDid(k); firing = false; You.ResetAll(); if (objBeacon != null) objBeacon.SetActive(false); ShowScoreButton(null);
            Save.tourDay += j.Days; string news = tourSolo ? "" : SquadAfterJob(won, j.Days); if (won) { Save.tourDone |= 1 << k; Save.contracts++; if (pay > 0) Earn(pay, onBid != null ? CompanyTitle : "Harrow Group"); Sfx("jingle_skill", 0.8f); Burst(You.Head, Hud.Gold); } else Sfx("ui_error_004", 0.6f); if (k >= JobGate && k <= JobMole) Save.portTried |= 1 << k - JobGate; if (onBid != null) news += CompanyJobOver(won); if (!Shooting) Save.Write();
            string clue = first ? TourClues[k] : ""; StartCoroutine(JobSays(k, won, pay, WithStands(said) + news + (clue == "" ? "" : "\n\n" + clue))); 
        }

        /// What doesn't add up, one piece a job.
        static readonly string[] TourClues =
        {
            "The road was changed at five this morning. The bombs were in it by six. Dalton looks at that for a long time.",
            "One of the men in the street had a slip of paper on him: her name, the hour, and the door she'd come out of.",
            "The ledger has every truck you've sent for a month, to the minute. There's a coffee ring on the last page, from a cup like the ones at Post Nine.",
            "\"There was one who didn't cover his face,\" the nurse says. \"He asked for the money in English.\"",
            "They were waiting at five corners. You only told one person which street.",
            "One of them had new dollars in his boot, still in the bank's paper band. Harrow pays its suppliers in those.",
            "Seven people knew there'd be nobody at the gate. Six of them were in here with you.",
            "",
            "The mine in the road was new. It had a sticker on it. Somebody had scratched the sticker off, but not well: half a bird.",
            "\"He pays both sides,\" the elder said. \"He pays them to shoot at you, and he pays you to be here. Who pays him?\"",
            "The doctor says they weren't asked for money. They were asked how many people live in the valley, and how many of them could walk.",
            "CORV. Dalton writes it on the back of his hand, so he won't have to say it out loud.",
            "One of the three trucks had papers in it. Harrow's stamp, Harrow's paper, and a signature nobody at Harrow has ever heard of.",
            "Kite Two was hit by something that costs more than Kite Two. The Column doesn't own anything that costs more than a goat.",
            "From the second cave you could see the farm, all lit up, with a clean car in the yard. Men with rifles were washing it.",
            "",
            "On the back of the third picture you can read the side of the box. Harrow bought what's in it. In April. For you.",
            "The Halcyon is owned by a company that's owned by a company. Imani follows it down with her finger until it says Corvus.",
            "The man who lit it had a pay slip in his pocket. Hazard money, forty percent. He was going to be paid on Friday.",
            "The hose at the refinery had two locks on it. One was the Column's. The other had a bird.",
            "Stroud's radio was still on when you picked it up. Somebody on the other end was counting, slowly, in English, and the numbers were your people.",
            "",
            "",
            "",
            "",
            "", "", "", "", "", "",
        };

        IEnumerator JobSays(int k, bool won, int pay, string said)
        {
            yield return new WaitForSeconds(1.1f); if (!OnJob) yield break;
            if (onBid != null) { Hud.OpenDial(TourJobs[k].Name, new List<RadialDial.Item> { new RadialDial.Item { Label = "Back to Dry Lake", Icon = "tent", Pick = () => StartCoroutine(BackToHq()) }, new RadialDial.Item { Label = "Fly home", Icon = "airplane", Sub = "The camp looks after itself for a while", Pick = () => { onBid = null; LeaveKarsa(); } } }, new RadialDial.Options { Icon = TourJobs[k].Icon, MustPick = true, Text = said + (won ? "\n\nThe client pays $" + pay.ToString("N0") + "." : "\n\nThe client doesn't pay for that. Corvus gets the next call.") }); yield break; }
            bool month = won && (k == JobCinema || k == JobVarga) || k == JobMole;
            var items = new List<RadialDial.Item> { new RadialDial.Item { Label = "Back to Post Nine", Icon = "tent", Pick = () => { if (month) { if (k == JobMole) PortOver(); else if (k == JobVarga) MonthTwoOver(); else MonthOver(); } else StartCoroutine(BackToPost("gate")); } } };
            if (!won && k < JobGate) { bool n = jobNight, s = tourSolo; items.Add(new RadialDial.Item { Label = "Go again", Icon = "running-shoe", Sub = "They'll be somewhere else this time", Pick = () => StartCoroutine(GoOut(k, n, s)) }); }
            Hud.OpenDial(TourJobs[k].Name, items, new RadialDial.Options { Icon = TourJobs[k].Icon, MustPick = true, Text = said + (won ? "\n\nHarrow pays $" + pay.ToString("N0") + "." : "\n\nNobody gets paid for that one.") });
        }

        void MonthOver()
        {
            int bonus = Save.tourEnd == 1 ? 12000 : Save.tourEnd == 3 ? 6000 : 0; bool first = !Save.tourMonth; Save.tourMonth = true; if (first && bonus > 0) Earn(bonus, "Harrow Group, end of month"); if (!Shooting) Save.Write();
            string end = Save.tourEnd == 1 ? "They fly Reece out with a bag on his head. Dalton drinks his coffee cold and doesn't say anything until it's gone." : Save.tourEnd == 2 ? "Nobody asks where you got the bag. The trucks still get hit, just less. Dalton has started writing the road list himself, and he doesn't show it to anybody. Not even you." : "Reece is gone before it's light. The name he gave you is real: a man in the mountains who's been buying roads since before the war. Sami reads it twice.";
            Hud.OpenDial("Month one", new List<RadialDial.Item> { new RadialDial.Item { Label = "Fly home", Icon = "airplane", Pick = LeaveKarsa }, new RadialDial.Item { Label = "Stay on", Icon = "tent", Sub = "Month two. Double the day rate, and the mountains", Pick = () => { MonthTwo(); StartCoroutine(BackToPost("fire")); } } },
                new RadialDial.Options { Icon = "spiral-calendar", MustPick = true, Text = end + "\n\n" + (Save.tourSami > 0 ? "Sami comes to the gate with his daughter. She shakes your hand very seriously. \"There is a road over the mountains,\" he says. \"I can show you.\"" : "Sami isn't at the gate. His phone rings and rings. The mountains will have to wait until you find somebody who knows the road.") + (first && bonus > 0 ? "\n\nHarrow adds $" + bonus.ToString("N0") + " for the month." : "") });
        }

        // ---------- One: the water run ----------

        static readonly Vector2[] WaterWay = { new Vector2(262, 26), new Vector2(262, 143), new Vector2(259, 152), new Vector2(256, 164), new Vector2(246, 171), new Vector2(190, 171), new Vector2(156, 169), new Vector2(106, 171), new Vector2(98, 180), new Vector2(97, 197) };
        void WaterRun()
        {
            JobStart(259, 20, 0); SamiComes(258, 18); escorts[0].B.gameObject.SetActive(false); truck = SpawnRig("ram", 0, CT(262, 26), 0); armor.Remove(truck); DressTruck(); truckFlat = false; truckJolt = 0; looseCars.Clear(); truckHp = 300; truckGunAt = truckGunRest = 0; NewTruckSound(); truckTrail.Clear(); truckTrail.Add(CT(262, 14)); truckTrail.Add(truck.Pos);
            truckTwo = new GameObject("Boone's truck").transform; truckTwo.SetParent(tourLoose, false); WarProps.Put("guntruck", truckTwo); for (int i = 0; i < 4; i++) { truckTwoWheels[i] = WarProps.Put("truckwheel", truckTwo); truckTwoWheels[i].localPosition = new Vector3(i % 2 == 0 ? 1.12f : -1.12f, 0.57f, i < 2 ? 1.9f : -1.85f); truckTwoWheels[i].localRotation = Quaternion.Euler(0, i % 2 == 1 ? 180 : 0, 0); } truckTwo.position = CT(262, 14);
            // Three that go off and one that doesn't, never in the same places.
            var at = new[] { new Vector2(262, Random.Range(62f, 76f)), new Vector2(262, Random.Range(108f, 124f)), new Vector2(Random.Range(214f, 226f), 172), new Vector2(Random.Range(128f, 138f), 172) }; int dud = Random.Range(0, 4);
            for (int i = 0; i < 4; i++) { bool across = i > 1; float off = (Random.value < 0.5f ? -1 : 1) * Random.Range(2.2f, 3.2f); var b = WarProps.Put("roadbomb", tourLoose); b.SetPositionAndRotation(CT(at[i].x + (across ? 0 : off), at[i].y + (across ? off : 0)), Quaternion.Euler(0, Random.value * 360, 0)); bombs.Add(new RoadBomb { T = b, Real = i != dud }); }
            SquadAway(); GetInTruck(); SetObjective(CT(97, 197), "Take the water to the hospital"); Radio("Dalton", "I'm on the roof gun. Sami's beside you. When he goes quiet, you slow down.", 4.4f);
        }

        void NewTruckSound() { truckSound = new GameObject("Truck engine").AddComponent<AudioSource>(); truckSound.transform.SetParent(truck.Root, false); truckSound.clip = CarSound.Clip("propidle"); truckSound.loop = true; truckSound.volume = 0.3f; truckSound.spatialBlend = 0; if (truckSound.clip != null) truckSound.Play(); }
        bool InTourTruck => lakeRide && truck != null && OnJob && drop == Dive.None;

        void WaterTick(float dt, Vector3 me, int left)
        {
            if (truck == null) return; LooseCarsTick(dt); var pos = truck.Pos;
            if (lakeRide)
            {
                RideTruck(dt); pos = truck.Pos; if (Flat(truckTrail[truckTrail.Count - 1] - pos).sqrMagnitude > 1) truckTrail.Add(pos); GunOnTheRoof(dt); JobText(left > 0 ? "Keep driving. Truck " + Mathf.CeilToInt(truckHp / 3) + "%" : "Take the water to the hospital");
                if (Mathf.Abs(truck.Speed) < 1.2f && JobSince > 3) JobButton("door", OutOfTheTruck);
            }
            else if (Flat(me - pos).magnitude < 4) JobButton("delivery-truck", BackInTheTruck);
            TruckTwoTick(dt);
            foreach (var b in bombs)
            {
                if (b.Gone) continue; float d = Flat(b.T.position - pos).magnitude;
                if (!b.Said && d < 44 && lakeRide) { b.Said = true; if (Save.tourSami >= 0) { Radio("Sami", b.Real || Random.value < 0.5f ? new[] { "Stop. Please. That was not there yesterday.", "The children don't walk on that side. Why don't they walk on that side?", "Slow. There. The earth is a different color." }[Random.Range(0, 3)] : "I think... no. I think it is only a pipe.", 3.6f); } }
                if (b.Real && lakeRide && d < 4.1f) { BombGoes(b); HurtTruck(120); truck.Speed *= 0.2f; truckJolt = 1; }
                else if (b.Real && !lakeRide && Flat(b.T.position - me).magnitude < 1.7f) BombGoes(b);
            }
            float x = pos.x - CT(0, 0).x, z = pos.z - karsa.O.z;
            if (jobStep == 0 && z > 160 && x < 200) { JobTo(1); karsaFightAt = Time.time; Blow(pos + Quaternion.Euler(0, truck.Yaw, 0) * new Vector3(-6.5f, 0, 11), 4, 0, false, 1.5f); truckJolt = 1; CityPatrol(pos); CityPatrol(pos); CityPatrol(pos); Radio("Dalton", "CONTACT! Both sides! Keep it moving, I've got the gun!", 3); }
            if (lakeRide && Flat(pos - CT(97, 197)).magnitude < 10) { truck.Speed = Mathf.MoveTowards(truck.Speed, 0, dt * 14); if (Mathf.Abs(truck.Speed) < 1) JobOver(true, "Women with buckets are standing in line before the engine is off. Vance counts the holes in the door. " + (truckHp > 250 ? "She can't find any." : "She stops at twenty.")); }
        }

        void OutOfTheTruck() { if (truck == null || !lakeRide) return; truck.Speed = 0; var side = Quaternion.Euler(0, truck.Yaw, 0); GetOutOfTruck(CityStand(new Vector2(truck.Pos.x, truck.Pos.z) + new Vector2((side * Vector3.left).x, (side * Vector3.left).z) * 2.6f, 4), truck.Yaw); SquadBack(false); SquadRound(You.transform.position); JobAtNow(); }
        void BackInTheTruck() { if (truck == null || lakeRide) return; SquadAway(); GetInTruck(); JobAtNow(); }
        void JobAtNow() => jobAt = Time.time;

        void BombGoes(RoadBomb b) { b.Gone = true; Blow(b.T.position, 7, 150, false, 1.7f); WarLight.Flash(b.T.position + Vector3.up * 2, 34, 30, 0.25f); Destroy(b.T.gameObject); }
        void HurtTruck(float dmg) { truckHp -= dmg; if (truckHp > 0 || jobEnding) return; Flames.Burn(truck.Pos + Vector3.up * 1.4f, 1.3f, 30, false, tourLoose); Blow(truck.Pos + Vector3.up, 3, 0, false, 1.6f); OutOfTheTruck(); Save.hp = Mathf.Min(Save.hp, 30); JobOver(false, tourJob == JobFuel ? "It doesn't blow up like in the movies. It just burns, all afternoon, and everybody for ten miles knows whose it was. The hospital in Karsa turns its lights off at nine." : tourJob == JobRoad ? "The second truck burns next to the first one. You walk down in the ditch, all of you, holding on to each other's belts." : "You get everybody out before it burns. The water runs down the street, and people come out with pans to catch it."); }

        /// The one behind you keeps to your tracks, a truck and a half back.
        void TruckTwoTick(float dt)
        {
            if (truckTwo == null || truckTrail.Count < 2) return; int goal = Mathf.Max(0, truckTrail.Count - 14); var p = truckTwo.position; float was = truckTwoAt; if (truckTwoAt >= goal) return; truckTwoAt = Mathf.MoveTowards(truckTwoAt, goal, dt * Mathf.Clamp(goal - truckTwoAt, 2, 11)); int i = Mathf.Min((int)truckTwoAt, truckTrail.Count - 2);
            truckTwo.position = Vector3.Lerp(truckTrail[i], truckTrail[i + 1], truckTwoAt - i); var way = Flat(truckTwo.position - p); if (way.sqrMagnitude > 1e-5f) truckTwo.rotation = Quaternion.Slerp(truckTwo.rotation, Quaternion.LookRotation(way), dt * 5); foreach (var w in truckTwoWheels) if (w != null) w.Rotate((truckTwoAt - was) / 0.57f * Mathf.Rad2Deg * (w.localPosition.x < 0 ? -1 : 1), 0, 0, Space.Self);
        }

        /// Dalton, in bursts, at whoever's closest.
        void GunOnTheRoof(float dt)
        {
            if (Time.time < truckGunAt) return; Foe t = null; float best = 46; foreach (var f in foes) if (f.Active && f.Team == 2) { float d = Flat(f.Pos - truck.Pos).magnitude; if (d < best && Clear(truck.Pos, f.Pos)) { best = d; t = f; } } if (t == null) return;
            truckGunRest += 0.1f; truckGunAt = Time.time + 0.1f; if (truckGunRest > 1.3f) { truckGunRest = 0; truckGunAt = Time.time + 0.9f; } var gun = Arms.Guns[GunKey("m60")]; bool hit = Random.value < 0.3f; var to = t.Pos + new Vector3(Random.Range(-0.8f, 0.8f), hit ? 1.1f : Random.Range(0.1f, 2), Random.Range(-0.8f, 0.8f)); Shot(truck.Pos + Vector3.up * 3.2f, to, gun, false); if (hit) HitFoe(t, gun.Damage, t.Pos + Vector3.up * 1.1f); else Spark(to, false);
        }

        // ---------- Two: the judge ----------

        void JudgeTick(float dt, Vector3 me, int left)
        {
            var j = escorts[0]; for (int i = 0; i < escorts.Count; i++) Follow(escorts[i], i, dt); if (left == 0 && Time.time > omenAt) Omen(me, waveJob < 3 ? 0.65f : 0.3f); if (left > 0 && Time.time - karsaFightAt < 1) waveJob++;
            // Whoever can see her shoots at her.
            foreach (var f in foes) if (f.Team == 2 && f.Active && Time.time - f.LastShot < 1 && (f.Pos - j.B.transform.position).sqrMagnitude < 42 * 42 && Clear(f.Pos, j.B.transform.position) && Flat(me - f.Pos).magnitude > Flat(j.B.transform.position - f.Pos).magnitude - 1) j.Hp -= dt * 3.2f;
            JobText(j.Hp < 99 ? "The judge   " + Mathf.CeilToInt(j.Hp) + "%" : "Walk the judge to the clock tower"); KarsaStragglers(left);
            if (j.Hp <= 0) { j.Down = true; WoundPose.Off(j.B); j.B.Play("death", true); Gore.Ragdoll(j.B, j.B.transform.position + Vector3.up, Vector3.forward, 0.4f, 0); Gore.Pool(j.B, 1); JobOver(false, "Vance works on her for eleven minutes in the road. Then she stops, and closes the judge's folder, and puts it in her own vest."); return; }
            var goal = CT(180, 160); if (left == 0 && Flat(me - goal).magnitude < 11 && Flat(j.B.transform.position - goal).magnitude < 17) JobOver(true, "Four old men stand up from four plastic chairs. The judge shakes the dust out of her coat and sits down in the fifth. " + (j.Hp > 85 ? "\"That was a nice walk,\" she says." : "There's a hole in the coat. She puts her finger through it and doesn't say anything."));
        }

        // ---------- Three: the school ----------

        void JobHeard(Vector3 me)
        {
            if (tourJob == JobSchool) { AllIn(); Side("Imani", "They know. They KNOW. We're coming to you.", 2.6f); StartCoroutine(MoreOfThem(9)); }
            else if (jobStep < 2) { AllIn(); JobTo(4); Side("Dalton", "That's blown it. Reece. It's REECE. Don't let him out of the street!", 3); JobText("Catch him"); }
        }
        IEnumerator MoreOfThem(float wait) { int k = tourJob; yield return new WaitForSeconds(wait); if (OnJob && tourJob == k && !jobEnding) CityPatrol(You.transform.position); }

        void SchoolTick(float dt, Vector3 me)
        {
            if (jobStep == 0) { if (jobThing != null && Flat(me - jobThing.position).magnitude < 1.9f && HoldFor(dt, 1.6f, "open-book", null)) { JobTo(1); Sfx("ui_confirmation_002", 0.5f); SetObjective(CityStandAt(97, 150), "Get out of there"); Side("Dalton", jobLoud ? "You've got it? Then run." : "You've got it. Same way out. Slowly.", 2.4f); } return; }
            if (Flat(me - objective).magnitude < 6) JobOver(true, jobLoud ? "Imani reads by flashlight, on the floor of the truck, while somebody's still shooting at the last corner." : "Imani reads by flashlight in the truck. Behind you the school is still dark, and nobody in it knows anything's missing.", jobLoud ? 0 : 1200);
        }

        // ---------- Four: the nurses ----------

        void NursesTick(float dt, Vector3 me)
        {
            if (clockJob > 0 && jobStep < 2) { clockJob -= dt; if (clockJob <= 0) { JobOver(false, "Four o'clock. You hear it from two rooms away. Vance walks past you, and in, and it's a long time before she comes out."); return; } }
            if (jobStep == 0)
            {
                string t = Mathf.FloorToInt(clockJob / 60) + ":" + (Mathf.FloorToInt(clockJob) % 60).ToString("00"); JobText("Get to the nurses   " + t); if (clockJob < 60 && saidJob < 1) { saidJob = 1; Side("Vance", "One minute. Where are you?", 2.4f); }
                if (Flat(me - escorts[0].B.transform.position).magnitude < 2.4f && HoldFor(dt, 1.6f, "scissors", null)) { foreach (var e in escorts) { WoundPose.On(e.B).Now = WoundPose.Shape.None; WoundPose.On(e.B).Arms = WoundPose.Hands.Free; } NpcLine(escorts[0].B, "There are more of them outside. They changed over an hour ago.", 3); JobTo(1); SetObjective(CT(97, 146), "Bring them to the truck"); StartCoroutine(MoreOfThem(4)); }
                return;
            }
            for (int i = 0; i < escorts.Count; i++) Follow(escorts[i], i, dt); if (Flat(me - CT(97, 146)).magnitude < 9 && escorts.TrueForAll(e => Flat(e.B.transform.position - CT(97, 146)).magnitude < 14)) JobOver(true, "They sit in the back of the truck with one blanket round both of them. The older one is already telling Vance what the hospital needs.", Mathf.RoundToInt(clockJob) * 5);
        }

        /// One of ours, standing there with nobody in it.
        void ParkTruck(float x, float z, float yaw) { var t = new GameObject("Harrow truck").transform; t.SetParent(tourLoose, false); t.SetPositionAndRotation(CT(x, z), Quaternion.Euler(0, yaw, 0)); WarProps.Put("guntruck", t); for (int i = 0; i < 4; i++) { var w = WarProps.Put("truckwheel", t); w.localPosition = new Vector3(i % 2 == 0 ? 1.12f : -1.12f, 0.57f, i < 2 ? 1.9f : -1.85f); w.localRotation = Quaternion.Euler(0, i % 2 == 1 ? 180 : 0, 0); } }

        // ---------- Five: from the roof ----------

        float walkZ, walkHeld; (Rect foot, Vector3 at, float yaw, float top) roofUp;
        void RoofJob()
        {
            float best = 1e9f; var want = CT(262, 74); foreach (var l in karsa.Varos.Ladders) { if (l.top < 6 || l.top > 13) continue; float d = Flat(new Vector3(l.foot.center.x, 0, l.foot.center.y) - want).magnitude - l.top; if (d < best) { best = d; roofUp = l; } }
            var back = roofUp.at + Quaternion.Euler(0, roofUp.yaw, 0) * Vector3.back * 2; You.Place(CityStand(new Vector2(back.x, back.z), 3), roofUp.yaw); DeployCamera(roofUp.yaw); Rig.ShoulderFrom(roofUp.yaw); walkZ = 178; walkHeld = 0; HoldBack(262, 180); for (int i = 0; i < 4 && i < squad.Count; i++) squad[i].Body.transform.position = lakePosts[i].Value.at;
            SetObjective(roofUp.at, "Up the ladder"); Radio("Dalton", "We're at the far end of the long street. Tell me when you can see us.", 3.4f);
        }

        void RoofTick(float dt, Vector3 me, int left)
        {
            if (jobStep == 0) { if (Rooftops.On != null && me.y > 3) { JobTo(1); AllIn(); squadGoal = CT(262, walkZ); SetObjective(CT(262, 74), "Keep them walking"); Radio("Dalton", "There you are. Moving.", 2); } return; }
            int down = squad.FindAll(a => a.Down).Count; bool near = foes.Exists(f => f.Team == 2 && f.Active && !f.Leaving); walkHeld = near ? 0 : walkHeld + dt; if (!near && walkHeld > 2.5f) walkZ = Mathf.MoveTowards(walkZ, 74, dt * 1.7f); squadGoal = CT(262, walkZ); if (objBeacon != null) { objBeacon.transform.position = objective = CT(262, walkZ); }
            JobText("Keep them walking" + (down > 0 ? "   " + (squad.Count - down) + " on their feet" : "")); KarsaStragglers(left);
            if (down >= squad.Count) { squadGoal = null; JobOver(false, "All of them, in the open, in the middle of the road. Kite gets there first. You're still on the roof when it lands."); return; }
            float[] at = { 160, 142, 124, 106, 90 }; if (waveJob < at.Length && walkZ < at[waveJob]) { waveJob++; karsaFightAt = Time.time; var sq = CT(262, walkZ); CityPatrol(sq); if (waveJob > 2) CityPatrol(sq); Radio(new[] { "Dalton", "Vance", "Imani", "Boone", "Dalton" }[waveJob - 1], new[] { "Contact! Where? WHERE?", "Left side, second alley!", "They're waiting at every corner!", "Somebody up there like me?", "Last block! Last block!" }[waveJob - 1], 2.4f); }
            if (waveJob >= at.Length && left == 0 && walkZ < 80) { squadGoal = null; JobOver(true, "Dalton stops under your house and looks up, one hand over his eyes. He doesn't wave. He takes off his helmet, and puts it back on, and walks.", down == 0 ? 600 : 0); }
        }

        // ---------- Six: market day ----------

        void Families(Rect r, int n)
        {
            for (int tries = 0; tries < 120 && civs.Count < n; tries++)
            {
                var at = CT(Random.Range(r.xMin, r.xMax), Random.Range(r.yMin, r.yMax)); if (!karsa.Grid.Stand(at, 0.4f) || civs.Exists(c => (c.Home - at).sqrMagnitude < 4)) continue; int i = civs.Count;
                var b = Avatar.Spawn(karsa.transform, new[] { "Casual2_Female", "Casual_Male", "Casual3_Female", "Casual2_Male" }[i % 4], 3 + i % 2, (i * 3) % 8, new[] { 0, 9, 5, 11 }[i % 4], new[] { 2, 4, 1 }[i % 3], "Somebody shopping"); b.transform.SetPositionAndRotation(at, Quaternion.Euler(0, i * 67, 0)); b.Play("idle", false, true); civs.Add(new Civ { Body = b, Home = at, Goal = at, NextWander = Time.time + 9999 }); var w = WoundPose.On(b); w.Now = WoundPose.Shape.Kneel; w.Arms = WoundPose.Hands.Head;
            }
        }

        void MarketTick(float dt, Vector3 me, int left)
        {
            KarsaStragglers(left); if (jobStep == 0) { JobText("Clear the covered market   " + left + " left"); if (left == 0 && JobSince > 6) { JobTo(1); SetObjective(CT(97, 304), "Walk them out"); Side("Sami", "It is finished! You can stand up! It is finished!", 3); foreach (var c in civs) if (!c.Down && c.Body != null) WoundPose.Off(c.Body); } return; }
            foreach (var c in civs) if (!c.Down && !c.Fleeing && JobSince > 1.4f) { c.Fleeing = true; c.Goal = CityStand(new Vector2(CT(97, 0).x + Random.Range(-3f, 3f), CT(0, 306).z + Random.Range(-3f, 3f)), 4); }
            if (Flat(me - CT(97, 304)).magnitude < 7) JobOver(true, civHits == 0 ? "The melon man insists. You leave with two melons and a bag of something Sami won't name." : "Nobody in the market looks at you on the way out. Somebody has already covered him with a tablecloth.", civHits == 0 ? 0 : -TourJobs[JobMarket].Bonus - 2000 * civHits);
        }

        // ---------- Seven: the fort ----------

        void HoldFort() { postsOn = true; lakePace = 2; var c = new Vector2(202, 337); for (int i = 0; i < 4; i++) { float a = i * 90 + 45; lakePosts[i] = (CityStandAt(c.x + Mathf.Sin(a * Mathf.Deg2Rad) * 7, c.y + Mathf.Cos(a * Mathf.Deg2Rad) * 7), a); } }

        void FortTick(float dt, Vector3 me, int left)
        {
            for (int i = mines.Count - 1; i >= 0; i--) { var m = mines[i]; foreach (var f in foes) if (f.Active && f.Team == 2 && Flat(f.Pos - m.position).sqrMagnitude < 2.2f) { Blow(m.position, 5.5f, 160, true, 1.15f); Destroy(m.gameObject); mines.RemoveAt(i); break; } }
            if (jobStep == 0)
            {
                gunOut = false; lakeNoGun = true; if (bagsLeft > 0) { JobText("Sandbags   " + bagsLeft + " left"); JobButton("shield", PlaceBags); } else if (minesLeft > 0) { JobText("Mines   " + minesLeft + " left"); JobButton("bomb", PlaceMine); } else { JobText("That's everything"); JobButton("check-mark-button", FortReady); } if (JobSince > 90) FortReady(); return;
            }
            KarsaStragglers(left);
            if (jobStep == 1) { if (JobSince > clockJob) { waveJob++; JobTo(2); karsaFightAt = Time.time; int n = 1 + waveJob / 2; for (int i = 0; i < n; i++) CityPatrol(me); Side(new[] { "Imani", "Boone", "Vance", "Dalton" }[waveJob - 1], new[] { "Movement. South side. Wait... wait...", "Here come the rest of them!", "I'm down to four plates! Make them count!", "This is the last of it! It has to be!" }[waveJob - 1], 3); JobText("Hold the fort"); } else if (Time.time > omenAt && clockJob - JobSince > 9) Omen(me, 0); return; }
            if (left == 0 && JobSince > 7) { if (waveJob >= 4) { JobTo(3); StartCoroutine(Dawn()); jobEnding = true; } else { JobTo(1); clockJob = Random.Range(11f, 34f); JobText("Quiet   " + new[] { "ten past one", "a quarter to three", "half past four" }[waveJob - 1]); foreach (var a in squad) if (!a.Down) a.Hp = 100; Save.plates = PlatesMost; Side("Dalton", new[] { "Drink. Reload. Don't sit down.", "Two hours. That's all it is.", "You can smell the morning. Almost." }[waveJob - 1], 2.8f); } }
        }

        void FortReady() { lakeNoGun = false; AllIn(); JobTo(1); clockJob = 14; JobText("Quiet"); Side("Dalton", "Lights out. Now we wait.", 2.6f); }
        IEnumerator Dawn() { contractBusy = true; yield return new WaitForSeconds(2); yield return Curtain(1, 1.4f); if (!OnJob) { contractBusy = false; yield break; } TourLight(false); ClearFoes(); yield return null; yield return null; yield return new WaitForSeconds(0.8f); yield return Curtain(0, 1.8f); contractBusy = false; Radio("Boone", "Is that the sun? I never liked it before.", 3); yield return new WaitForSeconds(2.4f); jobEnding = false; JobOver(true, "It comes up over the river, orange, as if nothing happened. " + squad.FindAll(a => !a.Down).Count + " of " + squad.Count + " are on their feet to see it. Somebody makes coffee in a helmet."); }

        void PlaceBags()
        {
            var fwd = Flat(Rig.Cam.transform.forward).normalized; var at = You.transform.position + fwd * 1.5f; if (bagsLeft <= 0 || !WalkableHere(at)) { Toast("Not there.", true); return; } bagsLeft--; var t = WarProps.Put("bagwall", tourLoose); float yaw = Mathf.Round(Quaternion.LookRotation(fwd).eulerAngles.y / 90) * 90; t.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); bool along = Mathf.RoundToInt(yaw / 90) % 2 == 0;
            var box = new FightMap.Box { R = along ? new Rect(at.x - 1.1f, at.z - 0.35f, 2.2f, 0.7f) : new Rect(at.x - 0.35f, at.z - 1.1f, 0.7f, 2.2f), Top = 1.0f }; FightMap.Sills.Add(box); var cells = new List<Vector2Int>(); for (int i = -1; i <= 1; i++) { var c = HouseGrid.ToCell(at + (along ? Vector3.right : Vector3.forward) * i * 0.8f); if (!cells.Contains(c) && c != HouseGrid.ToCell(You.transform.position)) { cells.Add(c); karsa.Grid.Block(c); } } bags.Add((box, cells.ToArray())); Sfx("impactSoft_medium_000", 0.7f); Haptics.Hit(0.4f);
        }
        void PlaceMine() { var at = You.transform.position + Flat(Rig.Cam.transform.forward).normalized * 1.1f; if (minesLeft <= 0 || !WalkableHere(at)) { Toast("Not there.", true); return; } minesLeft--; var t = WarProps.Put("mine", tourLoose); t.SetPositionAndRotation(at, Quaternion.Euler(0, Rig.Yaw, 0)); mines.Add(t); Sfx("impactPlate_light_000", 0.5f); }

        // ---------- Eight: the cinema ----------

        void CinemaTick(float dt, Vector3 me, int left)
        {
            var r = escorts[0]; var p = r.B.transform.position; float d = Flat(me - p).magnitude;
            switch (jobStep)
            {
                case 0: JobText("Get close enough to hear them"); if (d < 17) { JobTo(1); saidJob = 0; if (objBeacon != null) objBeacon.SetActive(false); } break;
                case 1:
                    JobText("Listen"); if (d > 24) { JobTo(0); SetObjective(p, "Get close enough to hear them"); break; }
                    var say = new[] { "Reece: Thursday. Two trucks. The river road, not the long one.", "The other: You said that last time, and they had a man on the roof.", "Reece: So it costs more this time. New bills. I don't take old ones.", "The other: And the teacher? The one who talks for them?", "Reece: Blue door. You didn't get that from me." }; if (JobSince > 1 + saidJob * 3.4f && saidJob < say.Length) { Hud.Say(say[(int)saidJob], Hud.Gold, 3.3f); int c = say[(int)saidJob].IndexOf(':'); Voice.Say(say[(int)saidJob].Substring(c + 1), false, saidJob % 2 == 0 ? 4 : 2, 0.95f); saidJob++; }
                    if (JobSince > 1 + say.Length * 3.4f) { JobTo(2); CinemaAsks(); } break;
                case 3: // he's yours, and they're not happy about it
                case 4:
                    bool runs = jobStep == 4; if (runs && left > 0 && JobSince < 2) { Lead(r, CityStandAt(116, 77, 9), 1, dt); break; } var out_ = CityStandAt(170, 104, 8);
                    if (runs) { bool gone = Lead(r, out_, 4.1f, dt, 1.5f); SetObjective(p, "Catch him"); if (gone && d > 14 || d > 75) { JobOver(false, "A car door, somewhere behind the cinema. By the time you get to the corner there's only the dust. On the table at Post Nine his cup is still warm."); return; } if (d < 2.6f) { JobTo(3); AllIn(); Side("Dalton", "Got him? On his knees. ON HIS KNEES.", 2.4f); } break; }
                    if (saidJob < 100) { WoundPose.On(r.B).Now = WoundPose.Shape.Kneel; WoundPose.On(r.B).Arms = WoundPose.Hands.Head; r.B.Play("idle", false, true); if (left == 0) SetObjective(p, "Tie his hands"); else JobText("Get to Reece"); if (d < 2.3f && HoldFor(dt, 1.5f, "handshake", null)) { saidJob = 100; WoundPose.On(r.B).Now = WoundPose.Shape.None; WoundPose.On(r.B).Arms = WoundPose.Hands.Free; Save.tourEnd = 1; NpcLine(r.B, "You've no idea what they paid me. You've no idea.", 3); SetObjective(CT(97, 116), "Walk him to the truck"); StartCoroutine(MoreOfThem(3)); } break; }
                    Follow(r, 0, dt, false); if (Flat(me - CT(97, 116)).magnitude < 8 && Flat(p - CT(97, 116)).magnitude < 14) JobOver(true, "He asks for a coffee. Nobody answers him.");
                    break;
            }
        }

        void CinemaAsks() => Hud.OpenDial("It's Reece", new List<RadialDial.Item>
        {
            new RadialDial.Item { Label = "Bring him in", Icon = "shield", Tag = "+$12,000", Sub = "There are men with guns between you and him", Pick = () => { AllIn(); JobTo(3); saidJob = 0; jobLoud = true; karsaFightAt = Time.time; foreach (var f in foes.ToArray()) if (f.Active && f.Calm) Alert(f); Side("Dalton", "Reece. All right. ALL RIGHT. We're coming in!", 2.6f); } },
            new RadialDial.Item { Label = "Take his money", Icon = "money-bag", Tag = "$25,000", Sub = "You step out, he counts it, and nobody was ever here", Pick = () => { Save.tourEnd = 2; Earn(25000, "A bag from Reece"); Save.dayRate = Mathf.Max(400, Save.dayRate - 50); JobOver(true, "He counts it out on the hood of a dead car, fast, like somebody who's done it before. \"I knew you were the smart one,\" he says. You walk back and tell Dalton nobody came.", -TourJobs[JobCinema].Bonus); } },
            new RadialDial.Item { Label = "Let him run, for a name", Icon = "man-running", Sub = "He's nobody. You want the one who's buying", Pick = () => { Save.tourEnd = 3; JobOver(true, "You wait until he's alone, and put your hand on his shoulder. He gives you the name before you've asked twice. Then he goes, without his bag, without his jacket."); } },
        }, new RadialDial.Options { Icon = "clapper-board", MustPick = true, Text = "Reece, from the trucks. Reece, who makes the coffee. He's telling them which road you'll be on, and he's told them where Sami lives.\n\nNobody has seen you yet." });
    }
}