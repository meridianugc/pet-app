using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The after-dark arc, part 3: the network. Runners move up to dealers who run a block with
    /// their own runners and buy from your stash around the clock, other crews sign weekly contracts,
    /// a cartel plane drops bulk product into your backyard at night, and cops go on your payroll.
    /// Everything here is in-game fiction: made-up money, risk and story.
    public partial class Life
    {
        const int PromotePrice = 15000, CartelPrice = 20000, MaxDealers = 3;
        const float DealerShare = 0.6f;     // dealers pay you 60% of street price and handle the street themselves
        const float CopCatchDaily = 0.015f; // internal affairs, per cop per day
        static readonly (string name, string role, int hire, int nightly, string perk)[] Cops =
        {
            ("Officer Hale", "Patrol officer", 2500, 200, "Street and runner pickups drop by a quarter."),
            ("Detective Moreno", "Narcotics detective", 8000, 500, "The police probe grows half as fast, dealers get raided less, and once a day he can call off a chase."),
            ("Captain Briggs", "Precinct captain", 25000, 1500, "Kills a raid on the stash house before it happens ($10k), and halves the odds a plane gets intercepted."),
        };
        static readonly int[] DropSizes = { 250, 500, 1000 };
        static readonly Vector3 DropAt = new Vector3(7.2f, 0, 14.2f);   // middle of the backyard

        float CopRisk => Save.cops <= 0 ? 1f : Save.cops == 1 ? 0.75f : Save.cops == 2 ? 0.7f : 0.6f;

        // ---------- Dealers ----------

        float dlrAcc;
        bool dlrEmptyTold;

        float DealerRisk(int packs) => Mathf.Clamp((0.004f + Mathf.Max(0, Save.heat - 25) / 500f + packs * 0.0006f) * CopRisk * (Save.cops >= 2 ? 0.6f : 1f), 0.003f, 0.6f);

        string DealerBlock(int i)
        {
            int n = -1;
            for (int b = 0; b < Blocks.Length; b++) if (Save.turf[b] > 0 && ++n == i) return BlockName(b);
            return "the Flats";
        }

        string PromoteWhy()
        {
            if (!Save.dealOn) return "Get Vic's number first";
            if (DealRank < 2) return "Own a block first (Crew, then Turf)";
            if (Save.dealerNames.Count >= MaxDealers) return "You have all three dealers";
            if (Save.dealerNames.Count >= TurfCount) return "Each dealer needs a block: claim another";
            if (Save.runners == 0) return "Hire a runner to promote";
            if (Save.money + Save.dirty < PromotePrice) return "Not enough cash";
            return null;
        }

        void Promote(int who_ = -1)
        {
            if (PromoteWhy() != null) return;
            string who = RunnerName(who_ < 0 ? Save.runners - 1 : who_);
            string block = DealerBlock(Save.dealerNames.Count);
            PayMixed(PromotePrice);
            Save.runners--;
            Save.dealerNames.Add(who);
            Burst(You.transform.position + Vector3.up * 2.2f, CrewColor);
            Sfx("jingle_skill", 0.7f);
            Hud.OpenStory("crown", who + " is a dealer now", new Vector2(920, 470), out var body);
            var text = Ui.Label("Text", body, "\"I won't let you down, boss.\"\n\n" + who + " runs " + block + " now with two runners of their own. Every day they buy up to " + Save.dealerPacks + " bags from your stash at " + Mathf.RoundToInt(DealerShare * 100) + "% of street price and move it themselves. You never touch the street.\n\nKeep the stash full. Bulk buys from Vic or a plane drop keep up best.", 24, Color.white, false, TextAnchor.UpperLeft);
            Ui.Stretch(text.rectTransform, 0, 0, 0, 90);
            var ok = Hud.Pill(body, "Let's go", Hud.Mint, Hud.Ink, 26, OpenCrewApp);
            Ui.Place((RectTransform)ok.transform, new Vector2(1, 0), new Vector2(1, 0), Vector2.zero, new Vector2(240, 74));
            if (!Shooting) Save.Write();
        }

        /// Dealers buy from your stash around the clock, a bag at a time, and pay you as they go.
        void DealerNight(float minutes)
        {
            int n = Save.dealerNames.Count;
            if (n == 0 || minutes <= 0) return;
            int packs = Mathf.Clamp(Save.dealerPacks, 50, 600);
            int lanes = Mathf.Max(1, StreetLanes().Count);   // each product has its own buyers
            dlrAcc += minutes * RunPace((int)Save.minute) * n * packs * lanes / 1440f;   // around the clock
            float perBag = DealerRisk(packs) / packs;
            while (dlrAcc >= 1 && Save.dealerNames.Count > 0)
            {
                dlrAcc -= 1;
                if (Save.dlrBags >= (Save.dealerNames.Count + Save.dlrLost) * packs * lanes) break;
                int g = NextLane(ref dlrLane);
                if (g < 0)
                {
                    if (!dlrEmptyTold) { dlrEmptyTold = true; Notify("dlrempty" + Save.day, "Dealers", "We're dry, boss. Get product in: Vic sells bulk at the stash house, or order a plane drop.", "Network", () => { hustlePage = 5; OpenHustles(); }, 5); }
                    dlrAcc = 0;
                    break;
                }
                Save.dealStock[g]--;
                int pay = Mathf.RoundToInt(Goods[g].sell * DealerShare * BrandMult);
                DirtyEarn(pay);
                BrandSold(g, 1);
                Save.dlrBags++; Save.dlrCash += pay;
                Save.dealSales++;
                Save.heat = Mathf.Min(100, Save.heat + 0.02f);
                if (UnityEngine.Random.value < perBag)
                {
                    int i = UnityEngine.Random.Range(0, Save.dealerNames.Count);
                    string who = Save.dealerNames[i];
                    Save.dealerNames.RemoveAt(i);
                    Save.dlrLost++;
                    Save.probe = Mathf.Min(100, Save.probe + 8);
                    Notify("dlrraid" + Save.day + who, "Dealers", "Maple Police raided " + who + "'s spot. " + who + " is locked up and kept your name out of it, but the probe went up. Promote someone new in Crew on your phone.", "Network", () => { hustlePage = 5; OpenHustles(); }, 6);
                }
            }
        }

        void OpenDealerPacks()
        {
            Hud.CloseModal();
            var items = new List<(string, string, bool, Action)>();
            foreach (var p_ in new[] { 100, 150, 200, 300, 400, 600 })
            {
                int p = p_;
                int best = 0;
                foreach (var k in StreetLanes()) best += Goods[k].sell;
                int risk = Mathf.RoundToInt(DealerRisk(p) * 100);
                string sub = (Save.dealerPacks == p ? "Current  ·  " : "") + "~$" + Mathf.RoundToInt(best * DealerShare * p * Save.dealerNames.Count).ToString("N0") + " a day  ·  " + risk + "% raid risk each";
                items.Add((p + " bags each", sub, true, () =>
                {
                    Save.dealerPacks = p;
                    Hud.CloseModal();
                    Toast("Dealers will move up to " + p + " bags each a day." + (risk >= 20 ? " That's a lot of attention." : ""), risk >= 20);
                    OpenCrewApp();
                }));
            }
            Tiles("How much does each dealer move a day?  ·  heat " + Mathf.RoundToInt(Save.heat), items, 3, OpenCrewApp);
        }

        // ---------- Weekly contracts ----------

        void OfferContract()
        {
            var have = new List<int>();
            for (int g = 0; g < Goods.Length; g++) if (!GoodLocked(g)) have.Add(g);
            Save.contractGood = have[UnityEngine.Random.Range(0, have.Count)];
            Save.contractQty = UnityEngine.Random.Range(15, 31) * 10;
            Save.contractPay = Mathf.RoundToInt(Save.contractQty * Goods[Save.contractGood].sell * 0.78f);
            Save.contractNext = -1;
            Save.contractStrikes = 0;
            Notify("contract" + Save.day, "Southside crew", "\"We want " + Save.contractQty + " " + Goods[Save.contractGood].name.ToLower() + " every week, $" + Save.contractPay.ToString("N0") + " a load. Your dealers drop it off. Deal?\"", "Take the deal", AcceptContract, 6, () => Save.contractGood >= 0 && Save.contractNext < 0, DeclineContract);
        }

        void AcceptContract()
        {
            if (Save.contractGood < 0) return;
            Save.contractNext = Save.day + 7;
            Toast("Contract on: " + Save.contractQty + " " + Goods[Save.contractGood].name.ToLower() + " ships every 7 days from your stash. Miss two and it's over.");
            if (Hud.Busy) { Hud.CloseModal(); hustlePage = 5; OpenHustles(); }
        }

        void DeclineContract() { Save.contractGood = -1; Save.contractNext = -1; }

        void ContractDay()
        {
            if (Save.contractGood < 0)
            {
                if (Save.stash && Save.dealerNames.Count > 0 && UnityEngine.Random.value < 0.3f) OfferContract();
                return;
            }
            if (Save.contractNext < 0)
            {
                if (UnityEngine.Random.value < 0.25f) DeclineContract();   // unanswered offers go away
                return;
            }
            if (Save.day < Save.contractNext) return;
            Save.contractNext = Save.day + 7;
            int g = Save.contractGood;
            string what = Save.contractQty + " " + Goods[g].name.ToLower();
            if (Save.dealStock[g] >= Save.contractQty && Save.dealerNames.Count > 0)
            {
                Save.dealStock[g] -= Save.contractQty;
                DirtyEarn(Save.contractPay);
                Save.dealSales += Save.contractQty;
                Save.probe = Mathf.Min(100, Save.probe + 2);
                Save.contractStrikes = 0;
                Notify("contract" + Save.day, "Southside crew", "Your dealers dropped off " + what + ". +$" + Save.contractPay.ToString("N0") + " dirty. Same time next week.", "Network", () => { hustlePage = 5; OpenHustles(); }, 5);
            }
            else
            {
                Save.contractStrikes++;
                if (Save.contractStrikes >= 2)
                {
                    Notify("contract" + Save.day, "Southside crew", "\"Short again. We're done.\" The contract is off.", "Network", () => { hustlePage = 5; OpenHustles(); }, 5);
                    DeclineContract();
                }
                else Notify("contract" + Save.day, "Southside crew", "\"Where's our " + what + "?\" You were short this week. Miss one more and they walk.", "Network", () => { hustlePage = 5; OpenHustles(); }, 5);
            }
        }

        // ---------- Cartel plane drops ----------

        GameObject crate, plane;
        bool planeFlying;

        float DropRisk => Mathf.Clamp((0.05f + Save.probe / 400f + Save.heat / 600f) * (Save.cops >= 3 ? 0.5f : 1f) * (Save.cartel && Trust >= 75 ? 0.5f : 1f), 0.02f, 0.6f);
        int DropCost(int g, int qty) => Mathf.RoundToInt(Goods[g].buy * 0.45f * TrustPrice * qty);
        bool DropDue => Save.dropGood >= 0 && (Save.day > Save.dropNight || Save.day == Save.dropNight && Save.minute >= 60);

        void MeetCartel()
        {
            if (Save.cartel || !Save.stash || Save.money + Save.dirty < CartelPrice) return;
            PayMixed(CartelPrice);
            Save.cartel = true;
            Sfx("jingle_skill", 0.7f);
            Hud.OpenStory("handshake", "Los Halcones", new Vector2(920, 480), out var body);
            var text = Ui.Label("Text", body, "A man in a linen suit counts your cash without looking up. \"You run this town. Good. We fly at night.\"\n\nOrder a drop from your phone. The next night at 1 AM a small plane comes in low over your house and drops the crate by parachute into the backyard (it's too small to land). Bags cost less than half of Vic's price. Patrols can spook the pilot, so check the odds first.", 24, Color.white, false, TextAnchor.UpperLeft);
            Ui.Stretch(text.rectTransform, 0, 0, 0, 90);
            var ok = Hud.Pill(body, "Order a drop", Hud.Mint, Hud.Ink, 26, OpenDrops);
            Ui.Place((RectTransform)ok.transform, new Vector2(1, 0), new Vector2(1, 0), Vector2.zero, new Vector2(260, 74));
            if (!Shooting) Save.Write();
        }

        void OpenDrops()
        {
            Hud.CloseModal();
            var items = new List<(string, string, bool, Action)>();
            for (int g = 0; g < Goods.Length; g++)
            {
                int k = g;
                bool locked = GoodLocked(g);
                items.Add((Goods[g].name, locked ? "Vic hasn't opened this up yet" : "$" + Mathf.RoundToInt(Goods[g].buy * 0.45f) + " a bag " + (PlaneOnly(g) ? "(plane only)" : "(Vic: $" + Mathf.RoundToInt(Goods[g].buy * (Save.stash ? 0.7f : 1f)) + ")") + "  ·  you have " + Save.dealStock[g], !locked, () => OpenDropSizes(k)));
            }
            Tiles("Order a plane drop  ·  " + Mathf.RoundToInt(DropRisk * 100) + "% chance a patrol spooks it", items, 3);
        }

        void OpenDropSizes(int g)
        {
            Hud.CloseModal();
            var items = new List<(string, string, bool, Action)>();
            foreach (var q_ in Save.kingpinMode ? new[] { 500, 1000, 2500, 5000 } : DropSizes)
            {
                int q = q_;
                int cost = DropCost(g, q);
                bool ok = Save.money + Save.dirty >= cost;
                items.Add((q + " " + Goods[g].name.ToLower(), "$" + cost.ToString("N0") + "  ·  lands 1 AM  ·  " + Mathf.RoundToInt(DropRisk * 100) + "% lost to a patrol", ok, () =>
                {
                    PayMixed(cost);
                    Save.dropGood = g; Save.dropQty = q;
                    Save.dropNight = Save.minute < 60 ? Save.day : Save.day + 1;
                    Hud.CloseModal();
                    Toast("Los Halcones: \"" + q + " " + Goods[g].name.ToLower() + ". 1 AM. Leave the yard lights on.\"");
                    if (!Shooting) Save.Write();
                }));
            }
            Tiles("How big a load?  ·  " + Goods[g].name, items, Save.kingpinMode ? 2 : 3);
        }

        /// Runs every frame: lands the drop when it's due, hides the crate when your partner's around.
        void NetworkTick(float minutes)
        {
            if (!Save.dealOn) return;
            if (Save.dropCrate >= 0 && crate == null && !planeFlying) MakeCrate(false);
            if (crate != null)
            {
                bool show = !PartnerAround;
                if (crate.activeSelf != show) crate.SetActive(show);
            }
            if (DropDue && !planeFlying && !PartnerAround && creator == null) LandDrop();
        }

        void LandDrop()
        {
            int g = Save.dropGood, q = Save.dropQty;
            Save.dropGood = -1;
            if (Save.dropCrate >= 0) { Save.dealStock[Save.dropCrate] += Save.dropCrateQty; Save.dropCrate = -1; if (crate != null) Destroy(crate); }   // never stack two crates
            if (!Shooting && UnityEngine.Random.value < DropRisk)
            {
                Save.probe = Mathf.Min(100, Save.probe + 12);
                Notify("drop" + Save.day, "Los Halcones", "\"Patrol on the approach. The pilot turned back and dumped the load.\" The " + q + " " + Goods[g].name.ToLower() + " is gone, and the police probe went up.", "Network", () => { hustlePage = 5; OpenHustles(); }, 6);
                return;
            }
            Save.dropCrate = g; Save.dropCrateQty = q;
            bool near = Flat(You.transform.position - DropAt).magnitude < 90;
            if (near) StartCoroutine(PlanePass());
            else MakeCrate(false);
            Notify("drop" + Save.day, "Los Halcones", "\"Package is down in your backyard.\" " + q + " " + Goods[g].name.ToLower() + ". Unload it before anyone sees it.", "Take me there", () => SetWaypoint(DropAt, "The drop"), 6);
            if (!Shooting) Save.Write();
        }

        void MakeCrate(bool falling)
        {
            if (crate != null) Destroy(crate);
            crate = new GameObject("Cartel drop");
            crate.transform.SetParent(transform, false);
            crate.transform.position = DropAt;
            crate.transform.rotation = Quaternion.Euler(0, 23, 0);
            var wood = Shapes.Mat(Shapes.Hex("#7A5A3A"), 0.2f);
            var strap = Shapes.Mat(Shapes.Hex("#26282E"), 0.4f);
            Shapes.RoundedBox(crate.transform, new Vector3(0, 0.5f, 0), new Vector3(1.3f, 1.0f, 1.1f), wood, "Crate", false, 0.04f);
            Shapes.RoundedBox(crate.transform, new Vector3(-0.35f, 0.5f, 0), new Vector3(0.08f, 1.04f, 1.14f), strap, "Strap", false, 0.01f);
            Shapes.RoundedBox(crate.transform, new Vector3(0.35f, 0.5f, 0), new Vector3(0.08f, 1.04f, 1.14f), strap, "Strap", false, 0.01f);
            Shapes.Ball(crate.transform, new Vector3(0.5f, 1.05f, 0.4f), 0.12f, Shapes.Glow(Shapes.Hex("#FF4A3A")), "Beacon");
            if (!falling)
            {
                // The chute lies crumpled on the grass next to it.
                var chute = Shapes.Ball(crate.transform, new Vector3(-1.4f, 0.08f, 0.5f), 1.6f, Shapes.Mat(Shapes.Hex("#E9E4DA"), 0.2f), "Chute");
                chute.transform.localScale = new Vector3(1.9f, 0.16f, 1.3f);
                var stripe = Shapes.Ball(crate.transform, new Vector3(-1.4f, 0.1f, 0.5f), 1.0f, Shapes.Mat(Shapes.Hex("#E2703A"), 0.2f), "Stripe");
                stripe.transform.localScale = new Vector3(1.0f, 0.17f, 1.32f);
            }
            var col = crate.AddComponent<BoxCollider>(); col.center = new Vector3(0, 0.5f, 0); col.size = new Vector3(1.4f, 1.1f, 1.2f);
            var t = crate.AddComponent<Thing>();
            t.Id = "drop"; t.Title = "Cartel drop";
            t.Stand = DropAt + new Vector3(0, 0, -1.3f); t.Face = 0;
            t.Add(new Act
            {
                Name = "Unload the drop into your stash", Minutes = 20, Anim = "pickup", Loop = true, Line = "Let's get this inside.", Sound = "impactTin_medium_001",
                Blocked = s => s.dropCrate < 0 ? "Nothing here" : null,
                OnDone = l => l.UnloadDrop()
            });
            if (!crateBlocked) { crateBlocked = true; Home.Grid.Block(HouseGrid.ToCell(DropAt)); }
        }

        bool crateBlocked;

        /// Plane loads: 3 stars, 3.5 once Los Halcones trust you, 4 when you're family.
        float PlaneStars => !Save.cartel ? 3 : Trust >= 95 ? 4 : Trust >= 50 ? 3.5f : 3;

        void UnloadDrop()
        {
            if (Save.dropCrate < 0) return;
            int g = Save.dropCrate, q = Save.dropCrateQty;
            Save.dealStock[g] += q;
            AddQuality(g, q, PlaneStars);   // straight off the plane: better than Vic's
            if (Save.cartel) ChangeTrust(1, null);   // steady business builds trust
            Save.dropCrate = -1;
            if (crateBlocked) { crateBlocked = false; Home.Grid.Block(HouseGrid.ToCell(DropAt), false); }
            if (crate != null) Destroy(crate);
            Burst(DropAt + Vector3.up, Shapes.Hex(Goods[g].color));
            Toast(q + " " + Goods[g].name.ToLower() + " in the stash. Stash: " + Stock() + " bags.");
            if (!Shooting) Save.Write();
        }

        GameObject BuildPlane()
        {
            var go = new GameObject("Cartel plane");
            go.transform.SetParent(transform, false);
            var white = Shapes.Mat(Shapes.Hex("#E8E9EC"), 0.55f);
            var blue = Shapes.Mat(Shapes.Hex("#24345C"), 0.5f);
            var glass = Shapes.Mat(Shapes.Hex("#1A2433"), 0.9f);
            Shapes.RoundedBox(go.transform, new Vector3(0, 0, 0), new Vector3(1.3f, 1.3f, 7.4f), white, "Body", false, 0.55f);
            Shapes.RoundedBox(go.transform, new Vector3(0, -0.1f, 0.2f), new Vector3(1.34f, 0.18f, 6.6f), blue, "Stripe", false, 0.08f);
            Shapes.RoundedBox(go.transform, new Vector3(0, 0.5f, 1.3f), new Vector3(1.0f, 0.55f, 1.6f), glass, "Cockpit", false, 0.25f);
            Shapes.RoundedBox(go.transform, new Vector3(0, 0.62f, 0.5f), new Vector3(11.6f, 0.16f, 1.5f), white, "Wing", false, 0.07f);
            Shapes.RoundedBox(go.transform, new Vector3(0, 0.2f, -3.3f), new Vector3(3.8f, 0.12f, 0.9f), white, "Tail", false, 0.05f);
            Shapes.RoundedBox(go.transform, new Vector3(0, 1.0f, -3.35f), new Vector3(0.14f, 1.6f, 1.0f), blue, "Fin", false, 0.05f);
            Shapes.RoundedBox(go.transform, new Vector3(0, 0, 3.75f), new Vector3(0.5f, 0.5f, 0.3f), blue, "Spinner", false, 0.2f);
            var prop = Shapes.RoundedBox(go.transform, new Vector3(0, 0, 3.95f), new Vector3(2.3f, 0.16f, 0.04f), Shapes.Mat(Shapes.Hex("#2A2A2A"), 0.3f), "Prop", false, 0.03f);
            Shapes.Ball(go.transform, new Vector3(-5.8f, 0.62f, 0.5f), 0.3f, Shapes.Glow(Shapes.Hex("#FF3B3B")), "Nav red");
            Shapes.Ball(go.transform, new Vector3(5.8f, 0.62f, 0.5f), 0.3f, Shapes.Glow(Shapes.Hex("#3BFF7A")), "Nav green");
            var strobe = Shapes.Ball(go.transform, new Vector3(0, 1.85f, -3.6f), 0.3f, Shapes.Glow(Color.white), "Strobe");
            var l = new GameObject("Belly light").AddComponent<Light>();
            l.transform.SetParent(go.transform, false);
            l.transform.localPosition = new Vector3(0, -1.2f, 1.0f);
            l.type = LightType.Point; l.range = 18; l.intensity = 1.4f; l.color = Shapes.Hex("#FFE7C2"); l.shadows = LightShadows.None;
            go.AddComponent<PlaneSpin>().Init(prop.transform, strobe);
            return go;
        }

        /// Comes in low from the west, kicks the crate out over the yard and climbs away.
        IEnumerator PlanePass()
        {
            planeFlying = true;
            if (plane != null) Destroy(plane);
            plane = BuildPlane();
            var start = DropAt + new Vector3(-260, 70, 26);
            var over = DropAt + new Vector3(-4, 24, 0);
            var end = DropAt + new Vector3(280, 90, -40);
            Sfx("jingle_skill", 0.15f);
            bool dropped = false;
            float t = 0, legA = 6.5f, legB = 7.5f;
            GameObject fall = null;
            float fallT = 0;
            Vector3 fallFrom = Vector3.zero;
            while (t < legA + legB)
            {
                t += Time.deltaTime;
                Vector3 p, next;
                if (t < legA) { float k = t / legA; p = Vector3.Lerp(start, over, Smooth(k)); next = Vector3.Lerp(start, over, Smooth(Mathf.Min(1, k + 0.02f))); }
                else { float k = (t - legA) / legB; p = Vector3.Lerp(over, end, k * k * 0.4f + k * 0.6f); next = Vector3.Lerp(over, end, Mathf.Min(1, (k + 0.02f) * (k + 0.02f) * 0.4f + (k + 0.02f) * 0.6f)); }
                if (plane != null)
                {
                    plane.transform.position = p;
                    var dir = next - p;
                    if (dir.sqrMagnitude > 0.0001f) plane.transform.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(0, 0, t < legA ? 0 : Mathf.Sin((t - legA) * 0.8f) * -10);
                }
                if (!dropped && t >= legA - 0.2f)
                {
                    dropped = true;
                    MakeCrate(true);
                    crate.GetComponent<Collider>().enabled = false;
                    fall = crate;
                    fallFrom = p + Vector3.down * 1.4f;
                    var chute = Shapes.Ball(fall.transform, new Vector3(0, 3.4f, 0), 3.4f, Shapes.Mat(Shapes.Hex("#E9E4DA"), 0.2f), "Chute");
                    chute.transform.localScale = new Vector3(3.6f, 1.6f, 3.6f);
                    var band = Shapes.Ball(fall.transform, new Vector3(0, 3.45f, 0), 3.0f, Shapes.Mat(Shapes.Hex("#E2703A"), 0.2f), "Stripe");
                    band.transform.localScale = new Vector3(3.62f, 1.2f, 1.2f);
                    foreach (var (x, z) in new[] { (-1.4f, -1.4f), (1.4f, -1.4f), (-1.4f, 1.4f), (1.4f, 1.4f) })
                    {
                        var line = Shapes.Cylinder(fall.transform, new Vector3(x * 0.5f, 2.2f, z * 0.5f), new Vector3(0.02f, 1.2f, 0.02f), Shapes.Mat(Color.white, 0.2f), "Line");
                        line.transform.localRotation = Quaternion.Euler(z * 18, 0, -x * 18);
                    }
                }
                if (fall != null && fallT < 1)
                {
                    fallT = Mathf.Min(1, fallT + Time.deltaTime / 6.5f);
                    var pos = Vector3.Lerp(fallFrom, DropAt, fallT);
                    pos.x = Mathf.Lerp(fallFrom.x, DropAt.x, 1 - (1 - fallT) * (1 - fallT));
                    fall.transform.position = pos;
                    fall.transform.rotation = Quaternion.Euler(Mathf.Sin(fallT * 14) * 6, 23, Mathf.Cos(fallT * 11) * 6);
                }
                yield return null;
            }
            while (fall != null && fallT < 1)
            {
                fallT = Mathf.Min(1, fallT + Time.deltaTime / 6.5f);
                fall.transform.position = Vector3.Lerp(fallFrom, DropAt, fallT);
                yield return null;
            }
            if (plane != null) Destroy(plane);
            planeFlying = false;
            if (Save.dropCrate >= 0) { MakeCrate(false); Sfx("impactTin_medium_001", 0.6f); }
            else if (crate != null) Destroy(crate);
        }

        static float Smooth(float k) => k * k * (3 - 2 * k) * 0.35f + k * 0.65f;

        // ---------- Cops on the payroll ----------

        string CopWhy(int i)
        {
            if (!Save.dealOn) return "Get Vic's number first";
            if (i == 0 && DealRank < 1) return "Earn a crew first";
            if (i == 1 && DealRank < 2) return "Own a block first";
            if (i == 2 && !Save.stash) return "Run your own stash house first";
            if (Save.money + Save.dirty < Cops[i].hire) return "Not enough cash";
            return null;
        }

        void HireCop()
        {
            int i = Save.cops;
            if (i >= Cops.Length || CopWhy(i) != null) return;
            PayMixed(Cops[i].hire);
            Save.cops++;
            Save.copsPaidDay = Save.day;
            Sfx("jingle_skill", 0.6f);
            Hud.OpenStory("police-officer", Cops[i].name + " is on the payroll", new Vector2(900, 430), out var body);
            string[] lines =
            {
                "\"I didn't see anything. I never do.\" Hale pockets the envelope behind the diner.",
                "\"You keep it quiet, I keep your file thin.\" Moreno slides the envelope into his coat.",
                "\"Nothing happens in my precinct without me knowing. Now that includes you.\" Briggs shakes your hand.",
            };
            var text = Ui.Label("Text", body, lines[i] + "\n\n" + Cops[i].perk + "\nPayroll: $" + Cops[i].nightly.ToString("N0") + " a night in dirty cash. Miss a payment and they flip.", 24, Color.white, false, TextAnchor.UpperLeft);
            Ui.Stretch(text.rectTransform, 0, 0, 0, 90);
            var ok = Hud.Pill(body, "Good", Hud.Mint, Hud.Ink, 26, () => { Hud.CloseModal(); hustlePage = 5; OpenHustles(); });
            Ui.Place((RectTransform)ok.transform, new Vector2(1, 0), new Vector2(1, 0), Vector2.zero, new Vector2(220, 74));
            if (!Shooting) Save.Write();
        }

        int Payroll { get { int n = 0; for (int i = 0; i < Save.cops && i < Cops.Length; i++) n += Cops[i].nightly; return n; } }

        void CallMoreno()
        {
            if (Save.cops < 2 || Save.copFavorDay == Save.day) return;
            Save.copFavorDay = Save.day;
            bool wanted = Save.wanted > 0;
            Save.wanted = 0;
            ClearFoes();
            ClearCruisers();
            Save.heat = Mathf.Max(0, Save.heat - 25);
            Hud.CloseModal();
            Toast(wanted ? "Moreno: \"Units, stand down. Wrong guy.\" The chase is off." : "Moreno makes a call. Heat " + Mathf.RoundToInt(Save.heat) + "/100.");
        }

        bool CaptainKillsRaid()
        {
            if (Save.cops < 3) return false;
            int fee = 10000;
            int fromDirty = Mathf.Min(Save.dirty, fee);
            Save.dirty -= fromDirty;
            Save.money = Mathf.Max(0, Save.money - (fee - fromDirty));
            Save.probe = 30;
            Notify("briggs" + Save.day, "Captain Briggs", "\"There was a warrant for your stash house this morning. There isn't anymore.\" $10,000 for the favor.", "Network", () => { hustlePage = 5; OpenHustles(); }, 6);
            return true;
        }

        void NetworkNewDay()
        {
            if (!Save.dealOn) return;
            ContractDay();
            if (Save.cops <= 0) return;
            // Payroll, every night.
            int due = Payroll;
            if (Save.dirty + Save.money >= due)
            {
                int fromDirty = Mathf.Min(Save.dirty, due);
                Save.dirty -= fromDirty;
                Save.money -= due - fromDirty;
                Save.copsPaidDay = Save.day;
            }
            else
            {
                Save.cops--;
                var c = Cops[Save.cops];
                Save.heat = Mathf.Min(100, Save.heat + 20);
                Save.probe = Mathf.Min(100, Save.probe + 15);
                Notify("copflip" + Save.day, c.name, "\"No envelope, no deal.\" " + c.name + " is off your payroll, and talking. Heat and the police probe went up.", "Network", () => { hustlePage = 5; OpenHustles(); }, 6);
                return;
            }
            // Internal affairs sometimes catches one.
            if (UnityEngine.Random.value < CopCatchDaily * Save.cops)
            {
                Save.cops--;
                Save.probe = Mathf.Min(100, Save.probe + 10);
                Notify("copia" + Save.day, "News", Cops[Save.cops].name + " was suspended by internal affairs. They're off your payroll, and the police probe went up.", "Network", () => { hustlePage = 5; OpenHustles(); }, 6);
            }
        }

        // ---------- Phone page ----------

        void NetworkPage(RectTransform body)
        {
            // Dealers.
            var dButtons = new List<(string, bool, Action)>();
            string dLines;
            if (!Save.dealOn) dLines = "Get Vic's number on the After dark page to start.";
            else if (DealRank < 2 && Save.dealerNames.Count == 0) dLines = "Own a block, then promote a runner to dealer. A dealer runs the block with two runners of their own and buys from your stash around the clock, about 3x what a runner moves.";
            else
            {
                var names = new List<string>();
                for (int i = 0; i < Save.dealerNames.Count; i++) names.Add(Save.dealerNames[i] + " (" + DealerBlock(i) + ")");
                dLines = Save.dealerNames.Count + " of " + MaxDealers + " dealers" + (names.Count > 0 ? ": " + string.Join(", ", names) : "") + ".\n"
                    + (Save.dealerNames.Count > 0 ? "Each moves up to " + Save.dealerPacks + " bags a day at " + Mathf.RoundToInt(DealerShare * 100) + "% of street, " + Mathf.RoundToInt(DealerRisk(Save.dealerPacks) * 100) + "% raid risk.\n" : "")
                    + (Save.dlrBags > 0 ? "Today: " + Save.dlrBags + " bags, +$" + Save.dlrCash.ToString("N0") + ".\n" : "")
                    + (Save.contractGood >= 0 ? (Save.contractNext >= 0 ? "Contract: " + Save.contractQty + " " + Goods[Save.contractGood].name.ToLower() + " in " + Mathf.Max(0, Save.contractNext - Save.day) + " days for $" + Save.contractPay.ToString("N0") + "." : "Offer: " + Save.contractQty + " " + Goods[Save.contractGood].name.ToLower() + " a week for $" + Save.contractPay.ToString("N0") + ".") : "");
                if (Save.contractGood >= 0 && Save.contractNext < 0) dButtons.Add(("Take the weekly contract", true, AcceptContract));
                if (Save.dealerNames.Count < MaxDealers)
                {
                    string why = PromoteWhy();
                    string who = Save.runners > 0 ? RunnerName(Save.runners - 1) : "a runner";
                    dButtons.Add((why == null ? "Promote " + who + " · $" + PromotePrice.ToString("N0") : why, why == null, () => Promote()));
                }
                if (Save.dealerNames.Count > 0) dButtons.Add(("Bags per dealer: " + Save.dealerPacks + " · " + Mathf.RoundToInt(DealerRisk(Save.dealerPacks) * 100) + "% risk", true, OpenDealerPacks));
            }
            if (dButtons.Count > 2) dButtons.RemoveRange(2, dButtons.Count - 2);
            HustleCard(body, 0, "Dealers", "run", "#3B4A63", dLines, dButtons);

            // Cartel drops.
            var cButtons = new List<(string, bool, Action)>();
            string cLines;
            if (!Save.stash) cLines = "Run your own stash house (Kingpin on your phone) and Los Halcones will deal with you: night planes drop 250 to 1,000 bags into your backyard for less than half of Vic's price.";
            else if (!Save.cartel)
            {
                cLines = "Los Halcones fly in at night. Bags cost less than half of Vic's price, dropped by parachute into your backyard at 1 AM.";
                cButtons.Add(("Make the connection · $" + CartelPrice.ToString("N0"), Save.money + Save.dirty >= CartelPrice, MeetCartel));
            }
            else
            {
                cLines = (Save.dropGood >= 0 ? "Plane due at 1 AM: " + Save.dropQty + " " + Goods[Save.dropGood].name.ToLower() + "." : Save.dropCrate >= 0 ? "A crate of " + Save.dropCrateQty + " " + Goods[Save.dropCrate].name.ToLower() + " is in your backyard. Unload it." : "No drop on the way.")
                    + "\n" + Mathf.RoundToInt(DropRisk * 100) + "% chance a patrol spooks the pilot (the police probe and heat raise it" + (Save.cops >= 3 ? ", Captain Briggs halves it" : "") + ").";
                if (Save.dropCrate >= 0) cButtons.Add(("Go to the drop", true, () => { Hud.CloseModal(); SetWaypoint(DropAt, "The drop"); }));
                cButtons.Add((Save.dropGood >= 0 ? "Plane's on the way" : Save.dropCrate >= 0 ? "Unload the last one first" : "Order a drop", Save.dropGood < 0 && Save.dropCrate < 0, OpenDrops));
            }
            HustleCard(body, 1, "Cartel drops", "map", "#C9822B", cLines, cButtons);

            // Cops.
            var pButtons = new List<(string, bool, Action)>();
            string pLines;
            if (!Save.dealOn) pLines = "Get Vic's number first.";
            else
            {
                var have = new List<string>();
                for (int i = 0; i < Save.cops; i++) have.Add(Cops[i].name);
                pLines = (Save.cops > 0 ? string.Join(", ", have) + ". Payroll $" + Payroll.ToString("N0") + " a night.\n" : "")
                    + (Save.cops < Cops.Length ? "Next: " + Cops[Save.cops].name + ", $" + Cops[Save.cops].hire.ToString("N0") + " + $" + Cops[Save.cops].nightly.ToString("N0") + "/night. " + Cops[Save.cops].perk : "The whole chain of command is yours.")
                    + "\n" + (Save.cops > 0 ? Mathf.RoundToInt(CopCatchDaily * Save.cops * 100 * 10) / 10f + "% a day one gets caught." : "Each cop has a small chance of getting caught.");
                if (Save.cops < Cops.Length)
                {
                    string why = CopWhy(Save.cops);
                    pButtons.Add((why == null ? "Pay off " + Cops[Save.cops].name : why, why == null, HireCop));
                }
                if (Save.cops >= 2) pButtons.Add((Save.copFavorDay == Save.day ? "Moreno already helped today" : "Call Moreno: call off the police", Save.copFavorDay != Save.day, CallMoreno));
            }
            HustleCard(body, 2, "On the payroll", "heart", "#2F5D8A", pLines, pButtons);
        }

        // ---------- Screenshot tour ----------

        IEnumerator NetworkShots(Func<string, float, IEnumerator> snap)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; }
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            Save.day = 6; Save.minute = 22 * 60;
            Save.money = 60000; Save.dealOn = true; Save.heat = 30; Save.dealSales = 400; Save.dirty = 40000;
            Save.dealStock = new[] { 60, 40, 80, 50, 30, 20, 0, 0, 0 };
            Save.runners = 3; Save.stash = true; Save.probe = 20;
            Save.turf = new[] { 1, 1, 1, 1, 1, 1 };
            for (int b = 0; b < flags.Length; b++) MakeFlag(b);
            Save.dealerNames.Clear();
            hustlePage = 5;
            OpenHustles();
            yield return snap("222-network", 1.2f);
            Promote();
            yield return snap("223-promoted", 1.2f);
            Hud.CloseModal();
            Save.cops = 1;
            Save.contractGood = 2; Save.contractQty = 200; Save.contractPay = Mathf.RoundToInt(200 * Goods[2].sell * 0.78f); Save.contractNext = Save.day + 4;
            Save.minute = 21 * 60;
            for (int i = 0; i < 60; i++) RunnerTick(4);
            MeetCartel();
            yield return snap("224-cartel", 1.2f);
            Hud.CloseModal();
            OpenDropSizes(2);
            yield return snap("225-drop-order", 1.2f);
            Hud.CloseModal();
            Save.dropGood = 2; Save.dropQty = 500; Save.dropNight = Save.day; Save.minute = 60;
            You.Place(DropAt + new Vector3(2.5f, 0, -4.5f), 330);
            LandDrop();
            Cam(DropAt + new Vector3(-14, 14, 0), 300, 10, 30f);
            yield return snap("226-plane", 6.0f);
            Cam(DropAt + new Vector3(0, 6, 0), 300, 14, 18f);
            yield return snap("227-chute", 3.5f);
            while (planeFlying) yield return null;
            Cam(DropAt + new Vector3(0, 0.8f, 0), 200, 26, 7.5f);
            yield return snap("228-crate", 1.2f);
            UnloadDrop();
            hustlePage = 5;
            Save.cops = 2;
            OpenHustles();
            yield return snap("229-network-full", 1.2f);
            Hud.CloseModal();
            hustlePage = 0;
            Save.dealOn = false; Save.runners = 0; Save.turf = new int[6]; Save.dirty = 0; Save.heat = 0; Save.stash = false; Save.cartel = false; Save.cops = 0;
            Save.dealerNames.Clear(); Save.contractGood = -1; Save.dropCrate = -1; Save.dropGood = -1;
            for (int b = 0; b < flags.Length; b++) MakeFlag(b);
            CrewTick(false);
        }
    }

    /// Spins the plane's propeller and blinks its strobe.
    public class PlaneSpin : MonoBehaviour
    {
        Transform prop; GameObject strobe;
        public void Init(Transform p, GameObject s) { prop = p; strobe = s; }
        void Update()
        {
            if (prop != null) prop.localRotation = Quaternion.Euler(0, 0, Time.time * 2200f);
            if (strobe != null) strobe.SetActive(Mathf.Repeat(Time.time, 1.1f) < 0.12f);
        }
    }
}
