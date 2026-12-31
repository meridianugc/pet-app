using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The after-dark arc, part 1: from a corner to a crew to running turf.
    /// Deal money is dirty cash. Runners sell for you around the clock, claimed blocks pay a nightly cut,
    /// the Vipers try to take blocks back, and your legit businesses clean the cash.
    /// Everything here is in-game fiction: made-up money, risk and story.
    public partial class Life
    {
        public static readonly string[] RankNames = { "Corner", "Crew", "Turf boss", "Kingpin" };
        const int CrewAt = 20;          // bags sold before Vic lets you hire runners and sells pills
        const int RunnerPrice = 600, ClaimPrice = 800, BlockCut = 150;
        static readonly string[] RunnerPool = { "Tiny", "Dre", "Lex", "Mo", "Jules", "Kai", "Benny", "Nova", "Ty", "Zee", "Ramon", "Cass" };
        /// The i-th runner on the crew (runners promoted to dealers leave the pool).
        string RunnerName(int i)
        {
            int n = -1;
            foreach (var name in RunnerPool) { if (Save.dealerNames.Contains(name) || Save.burnedNames.Contains(name)) continue; if (++n == i) return name; }
            return "Runner " + (i + 1);
        }
        static readonly int[] Blocks = { 0, 1, 2, 4, 6, 7 };   // RideSpots the crew can claim
        static readonly Color CrewColor = Shapes.Hex("#B98CFF"), RivalColor = Shapes.Hex("#FF6B6B");

        int TurfCount { get { int n = 0; foreach (var t in Save.turf) if (t > 0) n++; return n; } }
        int DealRank => TurfCount >= Blocks.Length ? 3 : TurfCount > 0 ? 2 : Save.dealSales >= CrewAt ? 1 : 0;
        int CleanPerNight => (OwnsBlock(4) ? BankCleans : 0) + (Save.lotOwned ? 600 : 0) + (Save.salonOwned ? 400 : 0) + (Save.standLevel >= 1 ? 150 : 0) + (Save.standLevel >= 3 ? 150 : 0) + (Save.shopLevel > 0 ? 250 : 0) + ClubCleanPerNight + (Save.dunesOwned ? DunesClean : 0) + RealtyCleanPerNight;

        readonly List<Avatar> runnerBodies = new List<Avatar>();
        readonly GameObject[] flags = new GameObject[6];
        Avatar rival;
        Thing rivalThing;
        readonly List<Avatar> rivalGang = new List<Avatar>();   // the rest of the Vipers standing with him
        bool rivalHinted;
        string lastCrewReport = "";

        void DirtyEarn(int amount)
        {
            if (Save.hustleDay != Save.day) { Save.hustleDay = Save.day; Save.hustleToday = 0; }
            Save.dirty += amount;
            Save.hustleToday += amount;
            Save.hustleTotal += amount;
        }

        /// Buying a business with dirty cash: the seller takes it under the table, but wants
        /// 25% on top for the risk. Dirty cash goes first, clean money covers the rest.
        public const float DirtyPremium = 1.25f;
        public bool CanBuy(LifeSave s, int price) => s.money + (s.dealOn ? Mathf.FloorToInt(s.dirty / DirtyPremium) : 0) >= price;

        /// Why you can't afford something yet, with what you're short. Dirty cash only counts at
        /// 80 cents on the dollar (the seller's 25% on top), so say that when it's in play.
        public string ShortBy(LifeSave s, int price)
        {
            int dirtyBuys = s.dealOn ? Mathf.FloorToInt(s.dirty / DirtyPremium) : 0;
            int shortBy = Mathf.Max(1, price - s.money - dirtyBuys);
            if (dirtyBuys <= 0) return "Needs $" + price.ToString("N0") + " · short $" + shortBy.ToString("N0");
            return "Short $" + shortBy.ToString("N0") + " · dirty cash pays 25% extra, so your $" + s.dirty.ToString("N0") + " dirty covers $" + dirtyBuys.ToString("N0");
        }

        void PayBusiness(int price, string what)
        {
            int dirtyCover = Save.dealOn ? Mathf.Min(price, Mathf.FloorToInt(Save.dirty / DirtyPremium)) : 0;
            int dirtyPaid = Mathf.CeilToInt(dirtyCover * DirtyPremium);
            Save.dirty = Mathf.Max(0, Save.dirty - dirtyPaid);
            if (price > dirtyCover) Spend(price - dirtyCover, what);
            else Sfx("impactTin_medium_001", 0.4f);
            if (dirtyPaid > 0) Save.heat = Mathf.Min(100, Save.heat + Mathf.Min(20, 4 + dirtyPaid / 6000f));   // big cash deals get noticed
            if (dirtyPaid > 0) Toast("Paid $" + dirtyPaid.ToString("N0") + " in dirty cash under the table (25% extra for the seller)" + (price > dirtyCover ? " and $" + (price - dirtyCover).ToString("N0") + " clean." : "."));
        }

        /// Pays with dirty cash first, then clean money.
        void PayMixed(int cost)
        {
            int fromDirty = Mathf.Min(Save.dirty, cost);
            Save.dirty -= fromDirty;
            if (cost > fromDirty) Spend(cost - fromDirty, "Crew");
            else Sfx("impactTin_medium_001", 0.4f);
        }

        Vector3 BlockAt(int b) => RideSpots[Blocks[b]].at;
        string BlockName(int b) => RideSpots[Blocks[b]].name;

        // ---------- Flags on each block ----------

        void SetUpCrew()
        {
            for (int b = 0; b < Blocks.Length; b++)
            {
                MakeFlag(b);
                if (Save.turf[b] > 0) Town.Pins.Add((new Vector2(BlockAt(b).x, BlockAt(b).z), CrewColor, "Your turf"));
            }
        }

        void MakeFlag(int b)
        {
            if (flags[b] != null) Destroy(flags[b]);
            var go = new GameObject("Crew flag " + BlockName(b));
            go.transform.SetParent(Town.transform, false);
            go.transform.position = BlockAt(b) + new Vector3(-1.3f, 0, 0);
            var dark = Shapes.Mat(Shapes.Hex("#2C2F36"), 0.4f);
            Shapes.Cylinder(go.transform, new Vector3(0, 1.1f, 0), new Vector3(0.07f, 1.1f, 0.07f), dark, "Pole");
            bool ours = Save.turf[b] > 0, hit = Save.turfHit == b;
            var c = hit ? RivalColor : ours ? CrewColor : Shapes.Hex("#8A94A6");
            var cloth = Shapes.RoundedBox(go.transform, new Vector3(0.32f, 1.85f, 0), new Vector3(0.6f, 0.4f, 0.03f), Shapes.Mat(c, 0.3f), "Bandana", false, 0.02f);
            cloth.transform.localRotation = Quaternion.Euler(0, 0, -6);
            if (ours) Shapes.Ball(go.transform, new Vector3(0, 2.3f, 0), 0.16f, Shapes.Glow(c), "Glow");
            if (ours) Tag(go.transform, c);
            var col = go.AddComponent<BoxCollider>(); col.center = new Vector3(0.2f, 1.2f, 0); col.size = new Vector3(0.9f, 2.4f, 0.6f);
            var t = go.AddComponent<Thing>();
            t.Id = "flag" + b; t.Title = BlockName(b) + (ours ? " (your turf)" : "");
            t.Stand = go.transform.position + new Vector3(0, 0, -1.0f); t.Face = 0;
            int k = b;
            t.Add(new Act
            {
                Name = "Spray your tag · claim it · $" + ClaimPrice, Minutes = 10, Anim = "pickup", Loop = true, Line = "This corner's ours now.", Sound = "impactTin_medium_001",
                Blocked = s => s.turf[k] > 0 ? "Already yours" : !s.dealOn ? "You're not in that game" : s.runners == 0 ? "Hire a runner first (Crew on your phone)" : s.money + s.dirty < ClaimPrice ? "Not enough cash" : null,
                OnDone = l => l.ClaimBlock(k)
            });
            if (hit) t.Add(new Act { Name = "Run the Vipers off", Minutes = 10, Anim = "punch", Loop = false, Line = "This is our block. Beat it.", Blocked = s => s.turfHit != k ? "They're gone" : null, OnDone = l => l.Standoff() });
            t.Add(new Act { Name = "Check on the corner", Minutes = 10, Main = Need.Social, Gain = 30, Line = "Everything good out here?", Blocked = s => s.turf[k] > 0 ? null : "Not your turf" });
            flags[b] = go;
            go.SetActive(Save.dealOn && (ours || Save.runners > 0));
        }

        void ClaimBlock(int b)
        {
            if (Save.turf[b] > 0 || Save.money + Save.dirty < ClaimPrice) return;
            PayMixed(ClaimPrice);
            Save.turf[b] = 1;
            MakeFlag(b);
            SprayTag(b);
            Town.Pins.Add((new Vector2(BlockAt(b).x, BlockAt(b).z), CrewColor, "Your turf"));
            Burst(BlockAt(b) + Vector3.up * 2.4f, CrewColor);
            Sfx("jingle_skill", 0.6f);
            Toast(TurfCount >= Blocks.Length ? "Every block is yours. They're calling you the kingpin now." : BlockName(b) + " is your turf. It pays $" + BlockCut + " a night.");
            if (!Shooting) Save.Write();
        }

        // ---------- Runners on the street (all day), the Vipers on a contested block (night) ----------

        void CrewTick(bool night)
        {
            bool show = night && Save.dealOn;
            for (int b = 0; b < flags.Length; b++)
                if (flags[b] != null) { bool want = Save.dealOn && (Save.turf[b] > 0 || Save.runners > 0); if (flags[b].activeSelf != want) flags[b].SetActive(want); }

            int want_ = Save.dealOn ? Save.runners : 0;   // runners work their corners day and night now
            while (runnerBodies.Count > want_) { var r = runnerBodies[runnerBodies.Count - 1]; runnerBodies.RemoveAt(runnerBodies.Count - 1); if (r != null) Destroy(r.gameObject); }
            while (runnerBodies.Count < want_)
            {
                int i = runnerBodies.Count;
                var r = Avatar.Spawn(Town.transform, Avatar.Bodies[(i * 3 + 1) % Avatar.Bodies.Length].model, (i + 2) % 6, (i * 2 + 1) % 8, 4, 1, RunnerName(i));
                var spot = RunnerSpot(i);
                r.transform.position = spot + new Vector3(-1.3f, 0, 0.9f);
                r.transform.rotation = Quaternion.Euler(0, 160, 0);
                r.Play("idle", false, true);
                runnerBodies.Add(r);
            }

            // The Vipers stand on your block from the moment they move in, day or night, until you
            // deal with them. (They used to come out only after 8 PM, so in daytime the waypoint led to nobody.)
            bool rivalOut = Save.dealOn && Save.turfHit >= 0 && fightBlock < 0;
            if (rivalOut && rival == null) SpawnRival();
            if (!rivalOut && rival != null && fightBlock < 0) ClearRival();
            if (rival != null && !rivalHinted && !Shooting && Flat(rival.transform.position - You.transform.position).magnitude < 25)
            {
                rivalHinted = true;
                Toast("The Vipers are on " + BlockName(Save.turfHit) + ". Tap one of them: run them off, pay them, or pull your gun.", true);
            }
        }

        Vector3 RunnerSpot(int i)
        {
            int seen = 0;
            for (int b = 0; b < Blocks.Length; b++) if (Save.turf[b] > 0) { if (seen == i) return BlockAt(b); seen++; }
            return VicAt + new Vector3(2.5f + i * 0.9f, 0, -1.5f);
        }

        void SpawnRival()
        {
            int b = Save.turfHit;
            rival = Avatar.Spawn(Town.transform, "Casual_Bald", 1, 0, 2, 1, "Viper");
            var at = BlockAt(b) + new Vector3(0.4f, 0, 1.0f);
            rival.transform.position = at;
            rival.transform.rotation = Quaternion.Euler(0, 200, 0);
            rival.Play("idle", false, true);
            var col = rival.gameObject.AddComponent<CapsuleCollider>(); col.center = new Vector3(0, 0.8f, 0); col.height = 1.6f; col.radius = 0.4f;
            rivalThing = rival.gameObject.AddComponent<Thing>();
            rivalThing.Id = "viper"; rivalThing.Title = "Viper crew";
            rivalThing.Stand = at + new Vector3(0, 0, -1.2f); rivalThing.Face = 0;
            rivalThing.Add(new Act { Name = "Pull your gun", Minutes = 1, Line = "Last chance. Walk away.", Blocked = s => !s.dealOn ? "Not now" : GunBlocked(s), OnDone = l => l.ViperShootout() });
            rivalThing.Add(new Act { Name = "Run them off", Minutes = 10, Anim = "punch", Loop = false, Line = "This is our block. Beat it.", OnDone = l => l.Standoff() });
            // Two more of them hanging around, so it reads as a crew from down the street.
            for (int i = 0; i < 2; i++)
            {
                var g = Avatar.Spawn(Town.transform, Avatar.Bodies[(i * 5 + 3) % Avatar.Bodies.Length].model, 1, i, 2 + i, 1, "Viper");
                g.transform.position = at + new Vector3(i == 0 ? -1.4f : 1.6f, 0, 0.8f + i * 0.5f);
                g.transform.rotation = Quaternion.Euler(0, 180 + (i == 0 ? 25 : -25), 0);
                g.Play("idle", false, true);
                rivalGang.Add(g);
            }
            rivalHinted = false;
            rivalThing.Add(new Act { Name = "Pay them to leave · $400", Minutes = 5, Line = "Take it and go.", Blocked = s => s.money + s.dirty < 400 ? "Not enough cash" : null, OnDone = l => { l.PayMixed(400); l.EndHit(true, "The Vipers took the money and left."); } });
        }

        void ClearRival()
        {
            if (rival != null) Destroy(rival.gameObject);
            rival = null; rivalThing = null;
            foreach (var g in rivalGang) if (g != null) Destroy(g.gameObject);
            rivalGang.Clear();
        }

        void Standoff()
        {
            float odds = 0.4f + SkillLevel(Skill.Fitness) * 0.05f + SkillLevel(Skill.Charisma) * 0.04f + Save.runners * 0.08f;
            bool won = UnityEngine.Random.value < Mathf.Clamp(odds, 0.2f, 0.92f);
            if (won) { Save.heat = Mathf.Min(100, Save.heat + 4); EndHit(true, "The Vipers backed off. " + BlockName(Save.turfHit) + " stays yours."); }
            else
            {
                int lost = Mathf.Min(Save.dirty, 250);
                Save.dirty -= lost;
                Save.needs[(int)Need.Energy] = Mathf.Max(0, Save.needs[(int)Need.Energy] - 20);
                Save.turf[Save.turfHit] = 0;
                EndHit(false, "The Vipers had more people. You lost " + BlockName(Save.turfHit) + (lost > 0 ? " and $" + lost + "." : "."));
            }
        }

        void EndHit(bool good, string text)
        {
            int b = Save.turfHit;
            Save.turfHit = -1;
            ClearRival();
            if (b >= 0) MakeFlag(b);
            Toast(text, !good);
            Sfx(good ? "jingle_skill" : "ui_error_004", 0.6f);
        }

        // ---------- Overnight: runners sell, turf pays, rivals move, businesses clean the cash ----------

        void CrewNewDay()
        {
            if (!Save.dealOn) return;
            var report = new List<string>();
            // Unanswered rival moves cost you the block.
            if (Save.turfHit >= 0 && Save.turfHitDay < Save.day - 1)
            {
                Save.turf[Save.turfHit] = 0;
                report.Add("You never showed, so the Vipers took " + BlockName(Save.turfHit) + ".");
                int b = Save.turfHit; Save.turfHit = -1; MakeFlag(b);
            }
            int blocks = TurfCount;
            if (blocks > 0)
            {
                int cut = blocks * BlockCut;
                DirtyEarn(cut);
                Save.heat = Mathf.Min(100, Save.heat + blocks * 1.5f);
                report.Add("Your " + blocks + (blocks == 1 ? " block" : " blocks") + " paid $" + cut.ToString("N0") + ".");
                if (Save.turfHit < 0 && Save.day >= Save.vipersQuiet && UnityEngine.Random.value < 0.22f)
                {
                    var ours = new List<int>();
                    for (int b = 0; b < Save.turf.Length; b++) if (Save.turf[b] > 0) ours.Add(b);
                    Save.turfHit = ours[UnityEngine.Random.Range(0, ours.Count)];
                    Save.turfHitDay = Save.day;
                    MakeFlag(Save.turfHit);
                    report.Add("The Vipers are moving in on " + BlockName(Save.turfHit) + ". Run them off tonight.");
                }
            }
            // Legit businesses clean some dirty cash every night (10% fee).
            int clean = Mathf.Min(Save.dirty, CleanPerNight);
            if (clean > 0)
            {
                Save.dirty -= clean;
                int back = Mathf.RoundToInt(clean * 0.9f);
                Save.money += back;
                Save.laundered += back;
                report.Add("Your businesses cleaned $" + back.ToString("N0") + ".");
            }
            if (report.Count == 0) return;
            lastCrewReport = string.Join("\n", report);
            // Into your Messages too, so you never miss it.
            Notify("crew" + Save.day, "Crew report", string.Join(" ", report), "Crew", OpenCrewApp, 6);
        }

        // ---------- Phone cards ----------

        void CrewCard(RectTransform body)
        {
            string lines;
            var buttons = new List<(string, bool, Action)>();
            if (!Save.dealOn) lines = "Get Vic's number first.";
            else if (Save.dealSales < CrewAt) lines = "Sell " + (CrewAt - Save.dealSales) + " more bags to earn a crew. Runners sell for you around the clock, even while you sleep or work.";
            else
            {
                lines = "Rank: " + RankNames[DealRank] + ". " + Save.runners + " of 3 runners" + (Save.runners > 0 ? ": " + RunnerList() : "") + ". Each sells " + Save.runnerPacks + " bags a day, day and night (keeps 25%), " + Mathf.RoundToInt(RunnerRisk(Save.runnerPacks) * 100) + "% pickup risk.\n" + (RunnerTonight != "" ? RunnerTonight + ".\n" : "")
                    + (CleanPerNight > 0 ? "Businesses clean $" + CleanPerNight.ToString("N0") + " a night." : "Own a business to clean dirty cash.")
                    + (lastCrewReport != "" ? "\nLast report: " + lastCrewReport.Split('\n')[0] : "");
                if (Save.runners < 3)
                {
                    bool ok = Save.money + Save.dirty >= RunnerPrice;
                    buttons.Add(("Hire " + RunnerName(Save.runners) + " · $" + RunnerPrice, ok, () =>
                    {
                        HireRunner();
                    }));
                }
            }
            if (Save.runners > 0 && buttons.Count < 2)
                buttons.Add(("Bags per runner: " + Save.runnerPacks + " · " + Mathf.RoundToInt(RunnerRisk(Save.runnerPacks) * 100) + "% risk", true, OpenRunnerPacks));
            if (Save.runners > 0 && Save.guns.Count > 0 && buttons.Count < 2)
                buttons.Add((jobKind >= 0 ? "Job: " + JobNames[jobKind] : "Ask the crew for a job", CanTakeJob, () => { Hud.CloseModal(); OfferJob(true); }));
            HustleCard(body, 1, "Crew", "run", "#3B4A63", lines, buttons);
        }

        void TurfCard(RectTransform body)
        {
            var buttons = new List<(string, bool, Action)>();
            string lines;
            if (Save.runners == 0 && TurfCount == 0) lines = "With a runner on your crew, you can claim blocks around town. Each block pays $" + BlockCut + " a night, but the Vipers will try to take them.";
            else
            {
                var have = new List<string>();
                for (int b = 0; b < Blocks.Length; b++) if (Save.turf[b] > 0) have.Add(BlockName(b));
                lines = TurfCount + " of " + Blocks.Length + " blocks" + (have.Count > 0 ? ": " + string.Join(", ", have) : "") + ".\nGo to a gray flag and spray your tag to claim it ($" + ClaimPrice + ")."
                    + (Save.turfHit >= 0 ? "\nVipers on " + BlockName(Save.turfHit) + "!" : "");
                if (Save.turfHit >= 0) buttons.Add(("Go deal with the Vipers", true, () => { Hud.CloseModal(); SetWaypoint(BlockAt(Save.turfHit), "Vipers"); }));
                int next = -1;
                for (int b = 0; b < Blocks.Length; b++) if (Save.turf[b] == 0) { next = b; break; }
                if (next >= 0) buttons.Add(("Go tag " + BlockName(next), true, () => { Hud.CloseModal(); int nb = next; SetWaypoint(BlockAt(nb), BlockName(nb), () => TagPrompt(nb)); }));
            }
            HustleCard(body, 2, "Turf", "map", "#B98CFF", lines, buttons);
        }

        // ---------- Runner orders ----------

        /// Chance each runner gets picked up today: heat makes it worse, and so does carrying more.
        float RunnerRisk(int packs) => Mathf.Clamp((0.01f + Mathf.Max(0, Save.heat - 15) / 260f + packs * 0.0026f) * CopRisk, 0.01f, 0.9f);

        /// Runners work around the clock now, a bag at a time, out of your stash: their "day"
        /// runs 6 AM to 6 AM. Each sells the number of bags you set per day, keeps 25%, and every
        /// bag is a small chance of getting picked up. They move faster after dark (the street is
        /// busier), slower in the morning. 6 AM brings the report.
        float runAcc;
        bool runEmptyTold;
        const int RunDayStart = 6 * 60;

        /// How busy the street is at this minute, relative to the day's average (averages ~1 over 24 h).
        static float RunPace(int m) => NightOut(m) ? 1.45f : (m < 11 * 60 ? 0.6f : 0.85f);

        void RunnerTick(float minutes)
        {
            if (!Save.dealOn) return;
            int m = (int)Save.minute;
            int nightKey = m >= RunDayStart ? Save.day : Save.day - 1;
            if (Save.runNight != nightKey)
            {
                if (Save.runNight >= 0 && !Save.runReported) RunnerReport();
                Save.runNight = nightKey; Save.runBags = 0; Save.runCash = 0; Save.runLost = 0; Save.runReported = false;
                Save.dlrBags = 0; Save.dlrCash = 0; Save.dlrLost = 0; dlrAcc = 0; dlrEmptyTold = false;
                runAcc = 0; runEmptyTold = false;
            }
            DealerNight(minutes);
            if (Save.runners <= 0 || minutes <= 0) return;
            int packs = Mathf.Clamp(Save.runnerPacks, 1, 300);
            // Every product has its own buyers: each one you hold moves at the full pace at the same time.
            int lanes = Mathf.Max(1, StreetLanes().Count);
            runAcc += minutes * RunPace(m) * Save.runners * packs * lanes / 1440f;   // spread over the whole day
            float perBagRisk = RunnerRisk(packs) / packs;
            while (runAcc >= 1 && Save.runners > 0)
            {
                runAcc -= 1;
                if (Save.runBags >= (Save.runners * packs + Save.runLost * packs) * lanes) break;
                int g = NextLane(ref runLane);
                if (g < 0)
                {
                    if (!runEmptyTold) { runEmptyTold = true; Notify("runempty" + Save.day, "Crew", "We're out of product. Hit up Vic so we can keep moving bags.", "Stash", OpenStash, 5); }
                    runAcc = 0;
                    break;
                }
                Save.dealStock[g]--;
                int take = Mathf.RoundToInt(Goods[g].sell * 0.75f * BrandMult);
                DirtyEarn(take);
                BrandSold(g, 1);
                Save.runBags++; Save.runCash += take;
                Save.crewSold++; Save.dealSales++;
                Save.heat = Mathf.Min(100, Save.heat + 0.08f);
                if (UnityEngine.Random.value < perBagRisk)
                {
                    Save.runners--;
                    Save.runLost++;
                    Notify("runpick" + Save.day + Save.runners, "Crew", RunnerName(Save.runners) + " got picked up by Maple Police. They're out of the crew. Hire someone new in Crew on your phone.", "Crew", OpenCrewApp, 6);
                }
            }
        }

        void RunnerReport()
        {
            Save.runReported = true;
            if (Save.runBags == 0 && Save.runLost == 0 && Save.dlrBags == 0 && Save.dlrLost == 0) return;
            string text = (Save.runBags > 0 || Save.runLost > 0 ? "Since yesterday morning your runners sold " + Save.runBags + " bags for +$" + Save.runCash.ToString("N0") + " dirty." + (Save.runLost > 0 ? " " + Save.runLost + " got picked up." : "") : "Since yesterday morning:")
                + (Save.dlrBags > 0 || Save.dlrLost > 0 ? " Your dealers bought " + Save.dlrBags + " bags wholesale for +$" + Save.dlrCash.ToString("N0") + "." + (Save.dlrLost > 0 ? " " + Save.dlrLost + " got raided." : "") : "")
                + " Stash left: " + Stock() + ".";
            lastCrewReport = text;
            Notify("runrep" + Save.runNight, "Crew report", text, "Crew", OpenCrewApp, 6);
        }

        string RunnerList() { var l = new List<string>(); for (int i = 0; i < Save.runners; i++) l.Add(RunnerName(i)); return string.Join(", ", l); }

        string RunnerTonight => !Save.dealOn || Save.runners == 0 && Save.runBags == 0 && Save.dealerNames.Count == 0 ? "" : "Runners today: " + Save.runBags + " bags, +$" + Save.runCash.ToString("N0") + (Save.dealerNames.Count > 0 || Save.dlrBags > 0 ? "  ·  dealers: " + Save.dlrBags + " bags, +$" + Save.dlrCash.ToString("N0") : "");

        int runLane, dlrLane;

        /// Street products you're holding (not bulk-only, unlocked): each has its own buyers.
        List<int> StreetLanes()
        {
            var l = new List<int>();
            for (int k = 0; k < Goods.Length; k++) if (Save.dealStock[k] > 0 && !BulkOnly(k) && !GoodLocked(k)) l.Add(k);
            return l;
        }

        /// The next product in the rotation, so every product sells side by side.
        int NextLane(ref int lane, List<int> l)
        {
            if (l.Count == 0) return -1;
            lane = (lane + 1) % 1000;
            return l[lane % l.Count];
        }

        int NextLane(ref int lane)
        {
            var l = StreetLanes();
            if (l.Count == 0) return -1;
            lane = (lane + 1) % 1000;
            return l[lane % l.Count];
        }

        int RunnerTake(int packs)
        {
            // Rough nightly take per runner, from what's in your stash right now.
            int sum = 0;
            foreach (var k in StreetLanes()) sum += Goods[k].sell;
            return Mathf.RoundToInt(sum * 0.75f * packs);
        }

        void OpenRunnerPacks()
        {
            Hud.CloseModal();
            var items = new List<(string, string, bool, Action)>();
            foreach (var n in new[] { 25, 50, 75, 100, 150, 200 })
            {
                int p = n;
                int risk = Mathf.RoundToInt(RunnerRisk(p) * 100);
                string sub = (Save.runnerPacks == p ? "Current  ·  " : "") + "~$" + (RunnerTake(p) * Save.runners).ToString("N0") + " a day  ·  " + risk + "% pickup risk each";
                items.Add((p + (p == 1 ? " bag" : " bags") + " each", sub, true, () =>
                {
                    Save.runnerPacks = p;
                    Hud.CloseModal();
                    Toast("Runners will carry " + p + (p == 1 ? " bag" : " bags") + " each a day. " + (risk >= 25 ? "That's risky with the heat this high." : risk <= 8 ? "Nice and quiet." : "Fair risk."), risk >= 25);
                    OpenCrewApp();
                }));
            }
            Tiles("How many bags does each runner sell a day?  ·  heat " + Mathf.RoundToInt(Save.heat), items, 3);
        }

        // ---------- Tagging a block ----------

        /// Arrived at a block you're heading to tag: say what to do and offer it right there.
        void TagPrompt(int b)
        {
            if (Save.turf[b] > 0) return;
            var t = flags[b] != null ? flags[b].GetComponent<Thing>() : null;
            if (t == null) return;
            var act = t.Acts[0];
            string why = act.Blocked?.Invoke(Save);
            Hud.OpenStory("triangular-flag", "Tag " + BlockName(b), new Vector2(820, 420), out var body);
            var text = Ui.Label("Text", body, "See the gray flag? Spray your crew's tag here and the block is yours. It pays $" + BlockCut + " a night, and your runners work it.\n\n" + (why != null ? "Can't yet: " + why + "." : "Costs $" + ClaimPrice + " (dirty cash first)."), 25, Color.white, false, TextAnchor.UpperLeft);
            Ui.Stretch(text.rectTransform, 0, 0, 0, 100);
            var go = Hud.Pill(body, why == null ? "Spray the tag" : "OK", why == null ? CrewColor : new Color(1, 1, 1, 0.14f), Color.white, 24, () =>
            {
                Hud.CloseModal();
                if (why != null) return;
                if (InCar) ExitCar();
                You.Use(t, act);
                Rig.FollowTarget = You.transform;
            });
            Ui.Place((RectTransform)go.transform, new Vector2(0, 0), new Vector2(0, 0), Vector2.zero, new Vector2(380, 74));
        }

        /// Paint on the sidewalk and a spray of color when you claim a block.
        void SprayTag(int b)
        {
            var at = BlockAt(b) + new Vector3(-1.3f, 1.2f, -0.4f);
            for (int i = 0; i < 3; i++) Burst(at + new Vector3(UnityEngine.Random.Range(-0.3f, 0.3f), UnityEngine.Random.Range(-0.4f, 0.3f), 0), CrewColor);
            Sfx("impactTin_medium_001", 0.5f);
        }

        /// The crew's tag: a paint splash and the crew mark under the flag.
        static void Tag(Transform flag, Color c)
        {
            var paint = Shapes.Mat(c, 0.2f);
            var white = Shapes.Mat(Color.white, 0.2f);
            var root = new GameObject("Tag").transform;
            root.SetParent(flag, false);
            root.localPosition = new Vector3(0.1f, 0.012f, 0.6f);
            var rng = new System.Random(flag.name.GetHashCode());
            for (int i = 0; i < 7; i++)
            {
                float x = (float)rng.NextDouble() * 1.6f - 0.8f, z = (float)rng.NextDouble() * 0.9f - 0.45f, s = 0.18f + (float)rng.NextDouble() * 0.35f;
                var d = Shapes.Cylinder(root, new Vector3(x, 0, z), new Vector3(s, 0.004f, s), paint, "Splash");
                d.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            // A big crown mark in white over the paint.
            var bar = Shapes.Box(root, new Vector3(0, 0.006f, -0.1f), new Vector3(1.1f, 0.004f, 0.12f), white, "Mark");
            bar.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            foreach (var x in new[] { -0.5f, 0f, 0.5f })
            {
                var p = Shapes.Box(root, new Vector3(x, 0.006f, 0.12f), new Vector3(0.12f, 0.004f, 0.36f), white, "Point");
                p.transform.localRotation = Quaternion.Euler(0, x * 30, 0);
                p.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        // ---------- Screenshot tour ----------

        IEnumerator TurfShots(Func<string, float, IEnumerator> snap)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; }
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            Save.day = 4; Save.minute = 21 * 60;
            Save.money = 20000; Save.dealOn = true; Save.heat = 35; Save.dealSales = 40; Save.dirty = 6000;
            Save.dealStock = new[] { 6, 5, 4, 6, 3, 2, 0, 0, 0 };
            Save.runners = 2;
            Save.turf = new int[6];
            for (int b = 0; b < flags.Length; b++) MakeFlag(b);
            CrewTick(true);
            var at = BlockAt(3);
            You.Place(at + new Vector3(-1.3f, 0, -1.6f), 0);
            Cam(at + new Vector3(-1.0f, 1, 0.2f), 200, 24, 8f);
            TagPrompt(3);
            yield return snap("218-tag-prompt", 1.4f);
            Hud.CloseModal();
            ClaimBlock(3);
            yield return snap("219-tagged", 1.6f);
            OpenRunnerPacks();
            yield return snap("220-runner-bags", 1.2f);
            Hud.CloseModal();
            Save.runnerPacks = 50;
            Save.minute = 21 * 60;
            for (int i = 0; i < 60; i++) RunnerTick(4);
            hustlePage = 2; OpenHustles();
            yield return snap("221-crew-tonight", 1.2f);
            Hud.CloseModal();
            Save.dealOn = false; Save.runners = 0; Save.turf = new int[6]; Save.dirty = 0; Save.heat = 0;
            for (int b = 0; b < flags.Length; b++) MakeFlag(b);
            CrewTick(false);
        }

        IEnumerator CrewShots(Func<string, float, IEnumerator> snap)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; }
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            Save.day = 4; Save.minute = 22 * 60;
            Save.money = 20000; Save.dealOn = true; Save.heat = 20; Save.dealSales = 30; Save.dirty = 1800;
            Save.dealStock = new[] { 4, 3, 2, 6, 2, 1, 0, 0, 0 };
            Save.runners = 2;
            Save.turf = new int[6];
            for (int b = 0; b < flags.Length; b++) MakeFlag(b);
            hustlePage = 2;
            OpenHustles();
            yield return snap("100-crew", 1.4f);
            Hud.CloseModal();
            OpenVic();
            yield return snap("101-vic-pills", 1.2f);
            Hud.CloseModal();
            ClaimBlock(5);
            ClaimBlock(1);
            CrewTick(true);
            var at = BlockAt(5);
            You.Place(at + new Vector3(-1.3f, 0, -1.0f), 0);
            Cam(at + new Vector3(-0.8f, 1, 0.4f), 200, 22, 7.5f);
            yield return snap("102-turf-flag", 3f);
            Save.turfHit = 1; Save.turfHitDay = Save.day;
            MakeFlag(1);
            CrewTick(true);
            You.Place(rivalThing.Stand, 0);
            Cam(BlockAt(1) + new Vector3(0, 1, 0.5f), 160, 22, 7.5f);
            yield return snap("103-vipers", 3f);
            EndHit(true, "The Vipers backed off.");
            Save.lotOwned = true;
            CrewNewDay();
            yield return snap("104-crew-report", 1.5f);
            hustlePage = 0;
            Save.dealOn = false; Save.runners = 0; Save.turf = new int[6]; Save.dirty = 0; Save.dealSales = 0; Save.heat = 0; Save.turfHit = -1; Save.lotOwned = false;
            for (int b = 0; b < flags.Length; b++) MakeFlag(b);
            CrewTick(false);
        }
    }
}
