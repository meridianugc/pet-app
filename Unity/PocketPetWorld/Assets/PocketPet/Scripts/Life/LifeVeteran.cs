using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The top of the Army and the way out of it (Army part 6).
    /// Officers are made in the field: Lieutenant and up need missions behind them as well as
    /// good days. A General can command one operation a day from the briefing table.
    /// Ask Captain Brooks for a discharge and what you keep scales with the rank you reached:
    /// free college and better pay at every job for any veteran, zero-down loans from Sergeant,
    /// and from Colonel your own private security company, Ironwood Security, run from the
    /// Army Recruiting office on Main Street. Combat medals keep paying after you're out.
    public partial class Life
    {
        static readonly string[] TierMedal = { "", "Army Service Ribbon", "Good Conduct Medal", "Meritorious Service Medal", "Legion of Merit", "Distinguished Service Medal" };
        static readonly float[] VetBonus = { 0, 0.05f, 0.10f, 0.15f, 0.20f, 0.25f };

        static int TierFor(int level) => level >= 10 ? 5 : level >= 9 ? 4 : level >= 6 ? 3 : level >= 4 ? 2 : level >= 1 ? 1 : 0;

        /// What an act really costs you: school is free on veterans' college benefits.
        public int CostOf(Act a) => a == null ? 0 : a.School && Save.vetTier >= 1 ? 0 : a.Cost;

        /// Veterans earn more at every job, and combat medals keep counting.
        float VetPay
        {
            get
            {
                if (Save.vetTier <= 0) return 1;
                float k = 1 + VetBonus[Mathf.Clamp(Save.vetTier, 0, 5)];
                if (Save.armyMedals != null)
                {
                    if (Save.armyMedals.Contains("Combat Infantry Badge")) k += 0.02f;
                    if (Save.armyMedals.Contains("Bronze Star")) k += 0.03f;
                    if (Save.armyMedals.Contains("Silver Star")) k += 0.05f;
                }
                return k;
            }
        }

        /// Lieutenant and up: missions, not just good days. 2 for Lieutenant, up to 12 for General.
        bool OfficerReady()
        {
            if (!Soldier || Save.careerLevel < 5) return true;
            int need = (Save.careerLevel - 4) * 2;
            if (Save.armyMissions >= need) return true;
            Toast("Captain Brooks: \"Officers are made in the field. " + (need - Save.armyMissions) + " more mission" + (need - Save.armyMissions == 1 ? "" : "s") + " and you'll make " + RankName(Save.careerLevel + 1) + ".\"");
            return false;
        }

        List<string> BenefitLines(int tier)
        {
            var l = new List<string>();
            if (tier >= 1) { l.Add("Free college: tuition and exam fees paid by your veterans' benefits"); l.Add("+" + Mathf.RoundToInt(VetBonus[tier] * 100) + "% pay at every job, for good"); }
            if (tier >= 2) l.Add("Zero-down loans: buy a tower with nothing down, whatever your credit");
            if (tier >= 1) l.Add("The " + TierMedal[tier]);
            if (tier >= 4) l.Add("Found Ironwood Security, your own private security company");
            if (tier >= 5) l.Add("Ironwood starts with 4 guards, free, and the big clients take your calls");
            return l;
        }

        // ---------- Discharge ----------

        void OpenDischarge()
        {
            int tier = TierFor(Save.careerLevel);
            string now = tier == 0 ? "Recruits who leave get nothing but a handshake." : "Leave now as a " + JobTitle + " and you keep:\n· " + string.Join("\n· ", BenefitLines(tier));
            int next = tier >= 5 ? -1 : tier == 0 ? 1 : tier == 1 ? 4 : tier == 2 ? 6 : tier == 3 ? 9 : 10;
            string more = next < 0 ? "" : "\n\nStay in to " + RankName(next) + " and you'd also get: " + string.Join(", ", BenefitLines(TierFor(next)).FindAll(x => !BenefitLines(tier).Contains(x))).ToLower() + ".";
            Hud.OpenDial("Discharge", new List<RadialDial.Item>
            {
                new RadialDial.Item { Label = "Request discharge", Icon = "military-medal", Sub = "Hand in your gear and leave the Army as a veteran", Pick = Discharge },
                new RadialDial.Item { Label = "Stay in", Icon = "shield", Pick = () => { } },
            }, new RadialDial.Options { Icon = "military-medal", Confirm = true, Text = "Captain Brooks looks at you for a long moment. \"You want out?\"\n\n" + now + more });
        }

        void Discharge()
        {
            int level = Save.careerLevel, tier = TierFor(level);
            string rank = JobTitle;
            if (Deployed) FlyBackToCamp();
            if (AtWork) LeaveOffice();
            Save.career = ""; Save.careerLevel = 0; Save.daysAtLevel = 0;
            bool better = tier > Save.vetTier;
            Save.vetTier = Mathf.Max(Save.vetTier, tier);
            Save.vetRank = Mathf.Max(Save.vetRank, level);
            Save.vetDay = Save.day;
            if (tier > 0 && !Save.armyMedals.Contains(TierMedal[tier])) Save.armyMedals.Add(TierMedal[tier]);
            var items = new List<RadialDial.Item> { new RadialDial.Item { Label = "Thank you, ma'am", Icon = "military-medal", Pick = () => { } } };
            if (Save.vetTier >= 4 && !Save.ironwood) items.Add(new RadialDial.Item { Label = "Ironwood Security", Icon = "shield", Sub = "Found your security company at Army Recruiting on Main Street", Pick = OpenIronwood });
            int served = Mathf.Max(1, Save.day - Save.hiredDay);
            string text = tier == 0
                ? "Captain Brooks signs your papers. \"Not everyone's cut out for it. No shame in that.\"\n\nYou hand in your gear and walk out the gate a civilian."
                : "The company stands in formation. Captain Brooks pins the " + TierMedal[tier] + " on your chest and hands you your discharge papers.\n\n\"" + rank + ", " + served + " day" + (served == 1 ? "" : "s") + " and " + Save.armyMissions + " mission" + (Save.armyMissions == 1 ? "" : "s") + ". The Army thanks you. Go do something good with it.\"\n\nYou keep, for good:\n· " + string.Join("\n· ", BenefitLines(Save.vetTier)) + (better ? "" : "\n\n(You'd already earned these before.)");
            Hud.OpenDial("Honorable discharge", items, new RadialDial.Options { Icon = tier > 0 ? "military-medal" : "door", MustPick = true, Text = text });
            if (tier > 0) { Sfx("jingle_skill", 0.8f); Burst(You.Head, Hud.Gold); }
            if (!Shooting) Save.Write();
        }

        // ---------- The General's operations ----------

        static readonly (string id, string name, string icon, string blurb, string win, string lose)[] Operations =
        {
            ("irongate", "Operation Iron Gate", "crossed-swords", "Send two tank companies and the infantry into the Red Talon hills behind Saltwell.", "The armor rolls through the passes by noon. Red Talon pulls back thirty miles and Saltwell's road is open for good.", "The tanks bog down in the passes and the attack stalls. Everyone gets home, but the hills stay Red Talon's."),
            ("nighthawk", "Operation Night Hawk", "helicopter", "A night strike by Kites and Shrikes on Red Talon's radar and fuel dumps in the north valley.", "Fires burn across the valley till dawn. Red Talon's fighters won't fly for a month.", "Clouds roll in and half the targets are missed. The pilots come home angry and empty-handed."),
            ("deeptide", "Operation Deep Tide", "anchor", "The Stalwart and Ironwood Deep close the strait while marines take the Talon fort on the coast.", "The fort's flag comes down at sunset. The arms run by sea is finished.", "The fort is ready for them. The landing is called off at the beach."),
        };

        void OpenOperation()
        {
            var items = new List<RadialDial.Item>();
            foreach (var op in Operations)
            {
                var o = op;
                items.Add(new RadialDial.Item { Label = o.name, Icon = o.icon, Sub = o.blurb, Tag = "+$" + OpPay.ToString("N0"), Pick = () => RunOperation(o.name, o.win, o.lose) });
            }
            items.Add(new RadialDial.Item { Label = "Not today", Icon = "door", Pick = () => { } });
            Hud.OpenDial("Command", items, new RadialDial.Options { Icon = "military-medal", Confirm = true, Text = "The whole staff stands when you walk in. The map table is yours, General. Pick the day's operation and give the order. The better your record, the better it goes." });
        }

        int OpPay => 5000 + (Save.armyMedals?.Count ?? 0) * 400;

        void RunOperation(string name, string win, string lose)
        {
            Save.generalOpDay = Save.day;
            float chance = Mathf.Clamp(0.5f + (Save.armyMedals?.Count ?? 0) * 0.04f + Save.armyOrders * 0.01f - Save.armyReprimands * 0.02f, 0.35f, 0.92f);
            bool won = Random.value < chance;
            int pay = won ? OpPay : 1200;
            Save.perf = Mathf.Clamp(Save.perf + (won ? 4 : -2), 0, 100);
            Earn(pay, won ? name + ": success" : name);
            Hud.OpenDial(name, new List<RadialDial.Item> { new RadialDial.Item { Label = won ? "Well done, all" : "We go again", Icon = won ? "trophy" : "shield", Pick = () => { } } },
                new RadialDial.Options { Icon = won ? "trophy" : "shield", MustPick = true, Text = "You give the order. For the rest of the day the radios never stop.\n\n" + (won ? win : lose) + "\n\n" + (won ? "Command bonus $" + pay.ToString("N0") + ". Performance +4." : "Field pay $" + pay.ToString("N0") + ". Performance -2.") });
            if (won) Sfx("jingle_skill", 0.7f);
        }

        // ---------- Ironwood Security ----------

        static readonly (string id, string name, string icon, string client, int guards, int pay, int rep)[] Contracts =
        {
            ("bodyguard", "Bodyguard detail", "smiling-face-with-sunglasses", "A pop star on tour in Silver Bay. Two guards at her side, day and night.", 2, 900, 0),
            ("convoy", "Armored cash runs", "delivery-truck", "Maple City Bank's cash trucks, every run, every day.", 3, 1400, 0),
            ("site", "Port site security", "shield", "The container yard at the port: gates, cameras and patrols.", 4, 1700, 1),
            ("exec", "Executive protection", "briefcase", "A tech founder and her family: the house, the office, the school run.", 3, 2200, 2),
            ("embassy", "Consulate guard", "classical-building", "The Aurelian consulate downtown. Only the best get this one.", 6, 3600, 3),
        };
        const int GuardWage = 180, GuardHire = 2000, FoundPrice = 25000;

        int GuardsBusy => Sum(c => Save.ironwoodJobs.Contains(c.id) ? c.guards : 0);
        int Sum(System.Func<(string id, string name, string icon, string client, int guards, int pay, int rep), int> f) { int n = 0; foreach (var c in Contracts) n += f(c); return n; }

        public void OpenIronwood()
        {
            if (Save.vetTier < 4) { Toast("Only Colonels and Generals who've left the Army can found a security company.", true); return; }
            if (!Save.ironwood)
            {
                bool general = Save.vetTier >= 5;
                int price = general ? 0 : FoundPrice;
                Hud.OpenDial("Ironwood Security", new List<RadialDial.Item>
                {
                    new RadialDial.Item { Label = "Found the company", Icon = "shield", Tag = price == 0 ? "Free" : "$" + price.ToString("N0"), Enabled = CanBuy(Save, price), Sub = CanBuy(Save, price) ? "Sign the papers. Ironwood Security is yours" : "You need $" + price.ToString("N0"), Pick = () => FoundIronwood(price) },
                    new RadialDial.Item { Label = "Not yet", Icon = "door", Pick = () => { } },
                }, new RadialDial.Options { Icon = "shield", Confirm = true, Text = "Staff Sergeant Carter slides a folder across the desk. \"Word gets around, " + RankName(Save.vetRank) + ". Half the soldiers you served with want work, and half the city wants protecting. The back office here is empty. Put your name on the door.\"\n\n" + (general ? "A General's name opens doors: you start with 4 guards on the payroll and the big clients already calling." : "You start with 2 guards. Take contracts, hire more guards and the clients get bigger.") });
                return;
            }
            int free = Save.ironwoodGuards - GuardsBusy;
            string jobs = Save.ironwoodJobs.Count == 0 ? "No contracts yet." : string.Join(", ", System.Array.ConvertAll(System.Array.FindAll(Contracts, c => Save.ironwoodJobs.Contains(c.id)), c => c.name));
            int daily = Sum(c => Save.ironwoodJobs.Contains(c.id) ? c.pay : 0) - Save.ironwoodGuards * GuardWage;
            Hud.OpenDial("Ironwood Security", new List<RadialDial.Item>
            {
                new RadialDial.Item { Label = "Contracts", Icon = "handshake", Sub = jobs, Pick = OpenContracts },
                new RadialDial.Item { Label = "Hire a guard", Icon = "busts-in-silhouette", Tag = "$" + GuardHire.ToString("N0"), Sub = "A veteran you served with. $" + GuardWage + " a day in wages", Enabled = CanBuy(Save, GuardHire), Pick = () => { Spend(GuardHire, "Ironwood hire"); Save.ironwoodGuards++; Toast("A new guard joins Ironwood Security. " + Save.ironwoodGuards + " on the payroll."); Sfx("ui_confirmation_002", 0.5f); OpenIronwood(); } },
                new RadialDial.Item { Label = "Let one go", Icon = "door", Enabled = free > 0, Sub = free > 0 ? "A guard with no contract: saves $" + GuardWage + " a day" : "Every guard is on a contract", Pick = () => { Save.ironwoodGuards--; Toast("You let a guard go with a good reference."); OpenIronwood(); } },
                new RadialDial.Item { Label = "Close", Icon = "check-mark-button", Pick = () => { } },
            }, new RadialDial.Options { Icon = "shield", Text = "IRONWOOD SECURITY\n\n" + Save.ironwoodGuards + " guards, " + free + " free  ·  reputation " + new string('★', Save.ironwoodRep + 1) + new string('☆', 3 - Mathf.Min(3, Save.ironwoodRep)) + "\nAbout $" + daily.ToString("N0") + " a day after wages  ·  $" + Save.ironwoodEarned.ToString("N0") + " earned so far" });
        }

        void FoundIronwood(int price)
        {
            if (price > 0) Spend(price, "Ironwood Security");
            Save.ironwood = true;
            Save.ironwoodGuards = Save.vetTier >= 5 ? 4 : 2;
            Save.ironwoodRep = Save.vetTier >= 5 ? 2 : 0;
            Save.ironwoodDay = Save.day;
            Sfx("jingle_skill", 0.8f); Burst(You.Head, Hud.Gold);
            Toast("Ironwood Security is open for business. Take your first contract.");
            OpenContracts();
        }

        void OpenContracts()
        {
            var items = new List<RadialDial.Item>();
            int free = Save.ironwoodGuards - GuardsBusy;
            foreach (var c in Contracts)
            {
                var k = c;
                bool on = Save.ironwoodJobs.Contains(k.id);
                bool rep = Save.ironwoodRep >= k.rep;
                bool staff = on || free >= k.guards;
                items.Add(new RadialDial.Item
                {
                    Label = k.name, Icon = k.icon, Current = on, Tag = "+$" + k.pay.ToString("N0") + "/day",
                    Enabled = on || (rep && staff),
                    Sub = on ? "Running. Tap to end the contract and free " + k.guards + " guards" : !rep ? "Needs a " + (k.rep + 1) + "-star reputation" : !staff ? "Needs " + k.guards + " free guards (you have " + free + ")" : k.client + " " + k.guards + " guards.",
                    Pick = () =>
                    {
                        if (on) { Save.ironwoodJobs.Remove(k.id); Toast(k.name + " ended."); }
                        else { Save.ironwoodJobs.Add(k.id); Toast("Contract signed: " + k.name + ". Pay comes in every morning."); Sfx("ui_confirmation_002", 0.5f); }
                        OpenContracts();
                    }
                });
            }
            items.Add(new RadialDial.Item { Label = "Back", Icon = "left-arrow", Pick = OpenIronwood });
            Hud.OpenDial("Contracts", items, new RadialDial.Options { Icon = "handshake", Text = "Clients want trained people they can trust. Every contract needs guards on it. Good work builds your reputation, and the best clients only call companies they've heard of." });
        }

        /// Every morning: pay from the clients, wages out, and whatever happened overnight.
        void IronwoodNewDay()
        {
            if (!Save.ironwood) return;
            int income = Sum(c => Save.ironwoodJobs.Contains(c.id) ? c.pay : 0);
            int wages = Save.ironwoodGuards * GuardWage;
            int net = income - wages;
            string news = null;
            if (Save.ironwoodJobs.Count > 0)
            {
                var c = System.Array.Find(Contracts, x => x.id == Save.ironwoodJobs[Random.Range(0, Save.ironwoodJobs.Count)]);
                float r = Random.value;
                if (r < 0.18f)
                {
                    int tip = 400 + Random.Range(0, 12) * 100;
                    net += tip;
                    string[] good = { "stopped a break-in at", "caught a stalker following the client on", "talked down an angry crowd at", "spotted a tail and took a side road on" };
                    news = "Your guards " + good[Random.Range(0, good.Length)] + " the " + c.name.ToLower() + ". The client sent a $" + tip.ToString("N0") + " thank-you.";
                }
                else if (r < 0.22f)
                {
                    net -= 1500;
                    news = "A guard on the " + c.name.ToLower() + " got hurt on shift. Medical bills: $1,500.";
                }
                // Clean weeks build the name.
                if ((Save.day - Save.ironwoodDay) % 5 == 4 && Save.ironwoodRep < 3) { Save.ironwoodRep++; news = (news == null ? "" : news + " ") + "Word is getting around: Ironwood's reputation is now " + (Save.ironwoodRep + 1) + " stars."; }
            }
            Save.money += net;
            Save.ironwoodEarned += net;
            if (income > 0 || wages > 0) Toast("Ironwood Security: " + (net >= 0 ? "+$" : "-$") + Mathf.Abs(net).ToString("N0") + " overnight" + (news != null ? ". " + news : "."), net < 0);
        }
    }
}
