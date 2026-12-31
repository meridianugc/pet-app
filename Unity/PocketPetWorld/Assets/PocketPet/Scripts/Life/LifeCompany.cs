using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Your own company. Harrow is tired and sells you the camp at Dry Lake; you give it a name and a badge. From then on the
    /// work comes to you: contracts all over, and for every one of them Corvus names a price too. You win them, and then
    /// you lead them yourself or send some of your people and wait. What Corvus loses you gain, until there's no Corvus left.
    /// The books are here; the camp itself is in LifeCompanyHq.cs, the table you bid at in OpsTable.cs, Sorvin in LifeFront.cs.
    public partial class Life
    {
        internal static readonly string[] CompanyNames = { "Blue Door", "Porch Light", "Long Walk", "Ninth Hour", "Second Breakfast", "Ironwood" };
        internal static readonly string[] CompanyCrests = { "shield", "compass", "evergreen-tree", "anchor", "glowing-star", "snow-capped-mountain", "dog-face", "lotus" };
        internal string CompanyTitle => CompanyNames[Mathf.Clamp(Save.companyName, 0, CompanyNames.Length - 1)];
        const int CompanyPrice = 120000, GunTruckPrice = 38000, HeliPrice = 140000, TrucksMost = 4, HelisMost = 2, HandWage = 220, SharePays = 70;
        internal bool CorvusGone => Save.corvusEnd > 0;
        internal string TheOther => CorvusGone ? "Redline" : "Corvus";
        /// The contract you're out on, while you're out on it.
        internal CompanyBid onBid;

        // ---------- How it starts ----------

        RadialDial.Item CompanyItem() => CompanyOpen
            ? new RadialDial.Item { Label = CompanyTitle, Icon = CompanyCrests[Save.companyCrest % CompanyCrests.Length], Tag = "Yours", Sub = "Dry Lake: the ops table, your people, your trucks" + (CorvusGone ? "" : ". Corvus still has " + Save.corvusShare + "% of the work"), Pick = GoToHq }
            : new RadialDial.Item { Label = "Your own company", Icon = "handshake", Tag = "$" + CompanyCost.ToString("N0"), Sub = "Harrow is getting out, and there's one person to sell it to", Pick = HarrowSells };
        int CompanyCost => Save.ironwood ? CompanyPrice * 3 / 4 : CompanyPrice;

        void HarrowSells() => Hud.OpenDial("Harrow's last offer", new List<RadialDial.Item>
        {
            new RadialDial.Item { Label = "Buy it", Icon = "handshake", Tag = "$" + CompanyCost.ToString("N0"), Enabled = CanBuy(Save, CompanyCost), Sub = CanBuy(Save, CompanyCost) ? "The camp, the bunks, the range, and everybody in them who wants to stay" : "You're $" + Mathf.Max(0, CompanyCost - Save.money).ToString("N0") + " short. It'll wait", Pick = () => PickName() },
            new RadialDial.Item { Label = "Not today", Icon = "waving-hand", Pick = OpenHarrow },
        }, new RadialDial.Options { Icon = "handshake", Text = "\"My daughter asked me what I do,\" Harrow says. \"I started explaining it, and I listened to myself.\"\n\nThe keys to Dry Lake are on the table. \"Corvus has offered me twice what I'm asking you for. I'd like it if you said yes before I need the money.\"" + (Save.ironwood ? "\n\nIronwood's good name takes a quarter off the price." : "") });

        void PickName()
        {
            var items = new List<RadialDial.Item>(); string[] icon = { "door", "light-bulb", "running-shoe", "candle", "pot-of-food", "evergreen-tree" }, why = { "Sami's family lived behind one", "It was on for all of it", "Two nights, and everybody got home", "Four o'clock in the morning, when it's quiet", "Boone picked this one", "The one you already had" };
            for (int i = 0; i < CompanyNames.Length; i++) { if (i == 5 && !Save.ironwood) continue; int k = i; items.Add(new RadialDial.Item { Label = CompanyNames[i], Icon = icon[i], Sub = why[i], Pick = () => { Save.companyName = k; PickCrest(); } }); }
            Hud.OpenDial("What's it called?", items, new RadialDial.Options { Icon = "pencil", MustPick = true });
        }
        void PickCrest()
        {
            var items = new List<RadialDial.Item>(); for (int i = 0; i < CompanyCrests.Length; i++) { int k = i; items.Add(new RadialDial.Item { Label = new[] { "The shield", "The compass", "The pine", "The anchor", "The star", "The mountain", "Mochi", "The lotus" }[i], Icon = CompanyCrests[i], Pick = () => Founded(k) }); }
            Hud.OpenDial(CompanyTitle, items, new RadialDial.Options { Icon = "paintbrush", MustPick = true, Text = "It goes on the gate, on the trucks and on everybody's sleeve." });
        }
        void Founded(int crest)
        {
            if (!CanBuy(Save, CompanyCost)) { Toast("You haven't got $" + CompanyCost.ToString("N0") + " any more.", true); return; }
            Spend(CompanyCost, "Dry Lake"); Save.companyCrest = crest; SquadMeets(); Save.company = Save.tourDay + 1; Save.companyDay = Save.tourDay; Save.companyRep = Save.ironwood ? 20 + Save.ironwoodRep * 5 : 12; if (Save.portEnd == 1) Save.companyRep += 8; if (Save.companyTrucks == 0) Save.companyTrucks = 1; FillBids(); Sfx("jingle_skill", 0.8f); Burst(You.Head, Hud.Gold); if (!Shooting) Save.Write(); GoToHq();
        }

        // ---------- What there is to do ----------

        internal class BidKind { public int Zone, Job, Days; public string Name, Icon, Says; }
        /// Everything that comes in besides Sorvin. Job: which one you'd be doing if you lead it (-1: your people only).
        internal static readonly BidKind[] BidKinds =
        {
            new BidKind { Zone = 0, Job = JobWater, Days = 2, Name = "Water for Karsa", Icon = "droplet", Says = "Two trucks, one hospital. The road list is ours now, and nobody signs it but you." },
            new BidKind { Zone = 0, Job = JobRoof, Days = 2, Name = "Rooftop watch", Icon = "eyes", Says = "They're putting the long street back together. They'd like somebody above it." },
            new BidKind { Zone = 0, Job = JobMarket, Days = 2, Name = "Market day again", Icon = "shopping-bags", Says = "It's open on Fridays now. Not everybody who goes in is shopping." },
            new BidKind { Zone = 0, Job = JobFort, Days = 3, Name = "Night at the fort", Icon = "tent", Says = "There are forty people asleep in it. It has to be quiet until six." },
            new BidKind { Zone = 1, Job = JobRoad, Days = 3, Name = "The valley road", Icon = "delivery-truck", Says = "Same road, same rocks, new trucks. The elder asked for you by name." },
            new BidKind { Zone = 1, Job = JobDrones, Days = 3, Name = "Things in the sky", Icon = "video-game", Says = "They're back over the village. The children have started waving at them." },
            new BidKind { Zone = 2, Job = JobValves, Days = 3, Name = "Three valves", Icon = "factory", Says = "It's on fire again. Osman says it's personal." },
            new BidKind { Zone = 2, Job = JobFuel, Days = 4, Name = "Fuel run", Icon = "fuel-pump", Says = "The hospital's generator has the same appetite it always had." },
            new BidKind { Zone = 4, Job = -1, Days = 5, Name = "Tanker escort", Icon = "ship", Says = "Four people on a deck for five days, looking at small boats until one of them isn't small." },
            new BidKind { Zone = 4, Job = -1, Days = 3, Name = "The pilot boat", Icon = "motor-boat", Says = "He takes ships through the narrow bit. Somebody would rather he didn't." },
            new BidKind { Zone = 5, Job = -1, Days = 6, Name = "The park", Icon = "national-park", Says = "Eleven rangers, four hundred elephants, and people with a list." },
            new BidKind { Zone = 5, Job = -1, Days = 4, Name = "The airstrip", Icon = "airplane", Says = "Doctors land there on Tuesdays. So, lately, does everybody else." },
        };
        internal static readonly string[] BidZones = { "Karsa", "The Narrows", "Port Selka", "Sorvin", "The strait", "Tamba" };
        /// Where that is on the model of the world.
        internal static readonly Vector2[] BidAt = { new Vector2(236, 172), new Vector2(272, 214), new Vector2(196, 146), new Vector2(238, 300), new Vector2(150, 96), new Vector2(214, 60) };
        static readonly int[] FrontWorth = { 16000, 18000, 21000, 22000, 30000, 48000 }, FrontRisk = { 1, 2, 2, 2, 3, 3 };

        internal string BidName(CompanyBid b) => b.zone == 3 ? TourJobs[b.job].Name : BidKinds[b.kind].Name;
        internal string BidIcon(CompanyBid b) => b.zone == 3 ? TourJobs[b.job].Icon : BidKinds[b.kind].Icon;
        internal string BidSays(CompanyBid b) => b.zone == 3 ? TourJobs[b.job].Says : BidKinds[b.kind].Says;
        internal string BidBrief(CompanyBid b) => b.zone == 3 ? TourJobs[b.job].Brief : b.job < 0 ? "Work for a team. You'd be in the way" : "Lead it yourself, or send a team";

        /// Sorvin comes one after the other with a second to pick from, and the guns when there's nothing else left.
        bool FrontOpen(int k)
        {
            if (!CompanyOpen) return false; if (TourDid(k)) return true; if (k == JobBigGuns) return FrontCount == JobBigGuns - JobBread; int open = 0; for (int i = JobBread; i < k; i++) if (!TourDid(i)) open++; return open <= 1 && (k == JobBread || FrontCount > 0);
        }

        /// Up to five at a time, and whatever is open in Sorvin is always one of them.
        void FillBids()
        {
            Save.companyBids.RemoveAll(b => !b.won && (b.until < Save.tourDay || b.zone == 3 && TourDid(b.job)));
            for (int k = JobBread; k <= JobBigGuns; k++) if (FrontOpen(k) && !TourDid(k) && !Save.companyBids.Exists(b => b.job == k && b.zone == 3)) AddBid(new CompanyBid { zone = 3, job = k, value = FrontWorth[k - JobBread], days = TourJobs[k].Days, risk = FrontRisk[k - JobBread], until = Save.tourDay + 9999 });
            for (int tries = 0; tries < 60 && Save.companyBids.Count < 5; tries++)
            {
                int i = Random.Range(0, BidKinds.Length); var d = BidKinds[i]; if (Save.companyBids.Exists(b => b.zone == d.Zone && b.zone != 3)) continue; int risk = Random.Range(1, 4);
                AddBid(new CompanyBid { zone = d.Zone, kind = i, job = d.Job, value = Mathf.RoundToInt((d.Days * 2300 + risk * 2400) * Random.Range(0.85f, 1.2f) * (1 + Save.companyRep * 0.004f) / 100) * 100, days = d.Days, risk = risk, trucks = d.Zone >= 4 ? 0 : Random.Range(0, risk + 1), until = Save.tourDay + Random.Range(4, 9) });
            }
        }
        /// What the others will ask is settled the day it comes in, and nobody tells you.
        void AddBid(CompanyBid b) { b.id = ++Save.companyNext; b.theirs = Mathf.RoundToInt(b.value * Random.Range(TheirLeast, TheirMost) / 100) * 100; Save.companyBids.Add(b); }
        const float TheirLeast = 0.62f, TheirMost = 1.02f;
        /// How likely this price is to win it, going by what's known: a good name is worth a little money.
        internal float BidChance(CompanyBid b, int price) => Mathf.Clamp01((TheirMost - price * NamePull / b.value) / (TheirMost - TheirLeast));
        float NamePull => 1 - Mathf.Min(Save.companyRep, 100) * 0.0015f;

        /// Both envelopes, open. True if it's yours.
        internal bool SealBid(CompanyBid b, int price)
        {
            bool won = price * NamePull <= b.theirs; b.price = price; if (won) { b.won = true; b.until = Save.tourDay + 12; } else { Save.companyBids.Remove(b); if (!CorvusGone) Save.corvusShare = Mathf.Min(80, Save.corvusShare + b.risk); } if (!Shooting) Save.Write(); return won;
        }

        void WonShare(CompanyBid b, bool good) { if (good) { Save.companyRep = Mathf.Min(100, Save.companyRep + 2 + b.risk * 2); if (!CorvusGone) Save.corvusShare = Mathf.Max(5, Save.corvusShare - 2 - b.risk * (b.zone == 3 ? 2 : 1)); } else { Save.companyRep = Mathf.Max(0, Save.companyRep - 4); if (!CorvusGone) Save.corvusShare = Mathf.Min(80, Save.corvusShare + 2); } }

        // ---------- Leading it yourself ----------

        internal void LeadBid(CompanyBid b)
        {
            if (contractBusy || !AtHq || b == null || b.job < 0) return; if (HandsOut.Count == 0) { Toast("Nobody's here to go with you. Wait for somebody to come back, or hire.", true); return; } StartCoroutine(LeadGoes(b));
        }
        IEnumerator LeadGoes(CompanyBid b)
        {
            contractBusy = true; Hud.CloseModal(); yield return Curtain(1, 0.5f); LakeGone(); EndMission(); ClearSquad(); ClearFoes(); gogglesOn = karsaNight = false; WarLight.End(); ZoneOut(); yield return null; yield return Resources.UnloadUnusedAssets();
            WarLight.Winter = b.zone == 3; WarLight.Begin(false); var zone = ZoneIn(b.zone); while (zone.MoveNext()) yield return zone.Current; if (Save.knives.Count == 0) { Save.knives.Add(0); Save.knife = 0; } SpawnSquad(); yield return null; onBid = b; yield return GoOut(b.job, TourJobs[b.job].Light == 1, false);
        }

        /// The books, once a job you led is over. What's added to what's said about it.
        string CompanyJobOver(bool won)
        {
            var b = onBid; WonShare(b, won); Save.companyBids.Remove(b); if (won) Save.companyEarned += b.price; string s = CompanyCatchUp(); FillBids(); return (won && !CorvusGone && Save.company > 0 ? "\n\nCorvus is down to " + Save.corvusShare + "% of the work." : "") + (s == "" ? "" : "\n\n" + s);
        }

        /// Gone down on one of your own: they carry you out, and the client calls somebody else.
        void CompanyDown()
        {
            SettleWounded(false); Gore.Clean(You.Look); Save.hp = 65; Save.tourDay++; WonShare(onBid, false); if (onBid.zone != 3) Save.companyBids.Remove(onBid); CompanyCatchUp(); FillBids(); Sfx("ui_error_004", 0.6f); StartCoroutine(BackToHq("Eleven stitches, and then two more. The client's called. They were very polite about it."));
        }

        // ---------- Sending somebody else ----------

        internal int TrucksIn { get { int n = Save.companyTrucks; foreach (var t in Save.companyTeams) n -= t.trucks; return n; } }
        internal int KitesIn => Save.companyKites - Save.companyTeams.FindAll(t => t.kite).Count;
        internal List<SquadHand> HandsIn => Save.hands.FindAll(FitToGo);

        /// How it'll probably go: who they are, how many, what they ride in, against how bad it is there.
        internal float TeamOdds(CompanyBid b, List<int> who, int trucks, bool kiteToo)
        {
            float k = 0.34f; foreach (int w in who) { var f = SquadFaces[w]; var h = HandOf(w); k += 0.11f + (f.Aim - 1) * 0.25f + Mathf.Min(h != null ? h.jobs : 0, 12) * 0.008f + (f.Is == Temper.Reckless || f.Is == Temper.Hothead ? -0.02f : 0.01f); }
            k += Mathf.Min(trucks, 2) * 0.06f - Mathf.Max(0, b.trucks - trucks) * 0.09f + (kiteToo ? 0.1f : 0) - b.risk * 0.13f; return Mathf.Clamp(k, 0.05f, 0.95f);
        }

        internal void SendTeam(CompanyBid b, List<int> who, int trucks, bool kiteToo)
        {
            if (who.Count == 0) return; Save.companyBids.Remove(b); Save.companyTeams.Add(new CompanyTeam { who = new List<int>(who), trucks = trucks, kite = kiteToo, back = Save.tourDay + b.days, bid = b }); foreach (int w in who) { var h = HandOf(w); if (h != null) h.away = Save.tourDay + b.days; } FillBids(); if (!Shooting) Save.Write();
        }

        static readonly string[] TeamGood = { "It was boring. They're very proud of how boring it was.", "The client sent a cake. It got here before they did.", "One bad hour in the middle, and nobody will say which hour.", "They were home a day early and nobody can explain the goat." };
        static readonly string[] TeamBad = { "They turned round at the second roadblock. They were right to.", "Somebody knew the road. Again.", "The client was gone when they got there. So was everything else.", "It went wrong slowly, and then it went wrong." };

        string TeamBack(CompanyTeam t)
        {
            var b = t.bid; bool won = Random.value < TeamOdds(b, t.who, t.trucks, t.kite); bool doc = t.who.Exists(w => SquadFaces[w].Does == Craft.Medic); string names = string.Join(", ", t.who.ConvertAll(w => SquadFaces[w].Name)), s = BidName(b) + ", " + BidZones[b.zone] + ". " + (won ? TeamGood : TeamBad)[Random.Range(0, 4)]; WonShare(b, won);
            foreach (int w in t.who)
            {
                var h = HandOf(w); if (h == null || h.lost) continue; h.away = 0; if (won) h.jobs++; Trusts(h, won ? 4 : -2); float hit = b.risk * (won ? 0.055f : 0.13f) * (doc ? 0.7f : 1) * (SquadFaces[w].Is == Temper.Careful ? 0.6f : SquadFaces[w].Is == Temper.Reckless ? 1.4f : 1); float r = Random.value;
                if (r < hit * 0.12f) { h.lost = true; h.back = Save.tourDay; foreach (var o in OnPayroll) Trusts(o, -5); s += " " + SquadFaces[w].Name + " didn't come back."; } else if (r < hit) { h.back = Save.tourDay + Random.Range(3, 8); s += " " + SquadFaces[w].Name + " is on a cot."; }
            }
            if (won) { Earn(b.price, CompanyTitle); Save.companyEarned += b.price; s += " $" + b.price.ToString("N0") + "."; } if (!won && b.risk == 3 && t.trucks > 0 && Random.value < 0.35f) { Save.companyTrucks--; s += " One truck is still out there, and it's staying."; } return s;
        }

        // ---------- Days ----------

        /// Every day since the last time anybody looked: wages, what your share of the work brings in, and whoever came back.
        string CompanyCatchUp()
        {
            if (!CompanyOpen) return ""; if (Save.companyDay <= 0) Save.companyDay = Save.tourDay; int days = Mathf.Clamp(Save.tourDay - Save.companyDay, 0, 30); Save.companyDay = Save.tourDay; int net = days * ((100 - Save.corvusShare) * SharePays - OnPayroll.Count * HandWage); if (net > 0) { Earn(net, CompanyTitle); Save.companyEarned += net; } else if (net < 0) { int pay = Mathf.Min(-net, Mathf.Max(0, (int)Save.money)); if (pay > 0) Spend(pay, CompanyTitle + ", wages"); }
            string s = ""; foreach (var t in Save.companyTeams.ToArray()) if (t.back <= Save.tourDay) { Save.companyTeams.Remove(t); s += (s == "" ? "" : "\n\n") + TeamBack(t); } FillBids(); return s;
        }

        /// A day at home is a day there too.
        void CompanyNewDay()
        {
            if (!CompanyOpen || OnContract) return; Save.tourDay++; HandsMorning(); string s = CompanyCatchUp(); if (s != "") Notify("company" + Save.day, CompanyTitle, s.Replace("\n\n", " "), "Good", () => { }, 9); else if (Save.companyBids.Exists(b => b.zone == 3 && !b.won) && Save.day % 4 == 0) Notify("company" + Save.day, CompanyTitle, "Somebody from Sorvin called again. It's snowing there. They asked for you.", "Later", () => { }, 6);
        }
    }
}
