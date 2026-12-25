using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// A corner you hold at one of the city spots, maybe with a dealer working it.
    [Serializable]
    public class CityCorner
    {
        public string crew;             // the Markets entry it sits on
        public string dealer = "";      // "" = nobody working it
        public int day, sold, pay;      // last day's numbers
        public int runners;             // runners you sent here on top of the dealer
        public int today, todayPay;     // what's been sold here since this morning
    }

    /// Corners in every city. Every buyer spot (the same ones the Market app and bulk orders
    /// point to, in Maple City, Silver Bay, Palm Shores and Pinecrest) has people standing
    /// around who'll buy, at that spot's street price. Claim the corner and put a dealer on it,
    /// and it sells from your stash every day: more money in, and stock draining faster, so
    /// the daily corner report is something to watch. All in-game fiction.
    public partial class Life
    {
        const int CornerClaim = 6000, CornerDealerFee = 1500, CornerDaily = 30, CornerMaxRunners = 4;
        static readonly string[] CornerDealerPool = { "Rico", "Shay", "Bones", "Vee", "Mookie", "Tasha", "Junior", "Pacho", "Lil Ray", "Keisha", "Smalls", "Dutch" };
        static readonly string[] CornerHeads = { "Ayo, you holding?", "What you got?", "Been waiting on somebody like you.", "Quick, before security comes back." };

        class CornerCrowd
        {
            public Market M;
            public GameObject Flag;
            public readonly List<Avatar> People = new List<Avatar>();
        }
        readonly Dictionary<string, CornerCrowd> crowds = new Dictionary<string, CornerCrowd>();
        readonly HashSet<Avatar> cornerSoldTo = new HashSet<Avatar>();
        float cornerClock;
        int cornerSoldDay = -1, cornerLane;
        readonly Dictionary<string, float> cornerAcc = new Dictionary<string, float>();
        readonly HashSet<string> cornerHinted = new HashSet<string>();

        /// Everyone working a corner: its dealer plus the runners you sent.
        static int CornerWorkers(CityCorner c) => c.runners + (c.dealer != "" ? 1 : 0);

        CityCorner CornerOf(Market m) => Save.corners.Find(c => c.crew == m.Crew);

        /// Twice a second: buyers show up at spots near you and leave the ones you're far from.
        void CornersTick()
        {
            cornerClock += Time.deltaTime;
            if (cornerClock < 0.5f) return;
            cornerClock = 0;
            if (cornerSoldDay != Save.day) { cornerSoldDay = Save.day; cornerSoldTo.Clear(); }
            var me = You.transform.position;
            foreach (var m in Markets)
            {
                float d = Flat(m.At - me).magnitude;
                bool want = Save.dealOn && d < 60;
                crowds.TryGetValue(m.Crew, out var c);
                if (want && c == null)
                {
                    crowds[m.Crew] = BuildCrowd(m);
                    // Say so on screen, so arriving at a spot never looks like nothing happened.
                    if (!Shooting && cornerHinted.Add(m.Crew + Save.day))
                    {
                        var k = CornerOf(m);
                        Toast(k != null && CornerWorkers(k) > 0
                            ? m.Place + ": " + CornerWorkers(k) + " of yours working here, " + k.today + " bags sold today. Tap a buyer to sell yourself."
                            : Save.kingpinMode ? m.Place + ": buyers here take packs of 10 to 25. Tap one to sell, or the flag to send runners."
                            : m.Place + ": tap a buyer to sell, or the flag to claim the corner and send runners.");
                    }
                }
                else if (!want && c != null && d > 90) { ClearCrowd(c); crowds.Remove(m.Crew); }
            }
        }

        CornerCrowd BuildCrowd(Market m)
        {
            var c = new CornerCrowd { M = m };
            c.Flag = MakeCornerFlag(m);
            var corner = CornerOf(m);
            int n = 3 + (int)((m.Premium - 0.8f) * 10);
            for (int i = 0; i < n; i++)
            {
                var spot = m.At + Quaternion.Euler(0, i * (360f / n) + 20, 0) * Vector3.forward * (2.2f + i % 2 * 1.3f);
                if (!Town.Walkable(spot)) spot = m.At + new Vector3(i * 1.2f - 2, 0, 1.5f);
                var look = Avatar.Bodies[(m.Crew.Length * 7 + i * 3) % Avatar.Bodies.Length].model;
                var a = Avatar.Spawn(Town.transform, look, (i * 2 + m.Crew.Length) % 6, (i * 3) % 8, (i * 5 + 1) % 12, i % 8, "Buyer");
                a.transform.position = spot;
                a.transform.rotation = Quaternion.LookRotation(Flat(m.At - spot) + Vector3.forward * 1e-4f);
                a.Play("idle", false, true);
                var col = a.gameObject.AddComponent<CapsuleCollider>(); col.center = new Vector3(0, 0.8f, 0); col.height = 1.6f; col.radius = 0.4f;
                var t = a.gameObject.AddComponent<Thing>();
                t.Id = "cornerbuyer"; t.Title = m.Crew;
                t.Stand = spot + (m.At - spot).normalized * 1.0f; t.Face = Quaternion.LookRotation(Flat(spot - m.At) + Vector3.forward * 1e-4f).eulerAngles.y;
                var who = a; var mm = m;
                t.Add(new Act
                {
                    Name = "Sell to them", Minutes = 3, Anim = "pickup", Loop = false, Line = CornerHeads[i % CornerHeads.Length],
                    Blocked = s => !s.dealOn ? "Only with the after-dark side hustle" : s.wanted > 0 ? "Not with the police after you" : cornerSoldTo.Contains(who) ? "They already bought today" : CornerLanes().Count == 0 ? "Nothing in your stash to sell" : null,
                    OnDone = l => l.CornerSale(who, mm),
                });
                c.People.Add(a);
            }
            int crew = corner == null ? 0 : Mathf.Min(CornerWorkers(corner), CornerMaxRunners);
            for (int i = 0; i < crew; i++)
            {
                // Your people, leaning on the pole.
                string nm = i == 0 && corner.dealer != "" ? corner.dealer : CornerDealerPool[(m.Crew.Length + i) % CornerDealerPool.Length];
                var dl = Avatar.Spawn(Town.transform, Avatar.Bodies[(nm.Length * 5 + i) % Avatar.Bodies.Length].model, 2 + i, 4, 4 + i, 1, nm);
                dl.transform.position = m.At + new Vector3(-1.6f - i * 0.9f, 0, 0.6f + (i % 2) * 0.8f);
                dl.transform.rotation = Quaternion.Euler(0, 90, 0);
                dl.Play("idle", false, true);
                c.People.Add(dl);
            }
            return c;
        }

        GameObject MakeCornerFlag(Market m)
        {
            var corner = CornerOf(m);
            var go = new GameObject("Corner " + m.Place);
            go.transform.SetParent(Town.transform, false);
            go.transform.position = m.At + new Vector3(-1.2f, 0, 0);
            var dark = Shapes.Mat(Shapes.Hex("#2C2F36"), 0.4f);
            Shapes.Cylinder(go.transform, new Vector3(0, 1.1f, 0), new Vector3(0.07f, 1.1f, 0.07f), dark, "Pole");
            var color = corner != null ? CrewColor : Shapes.Hex("#8A94A6");
            var cloth = Shapes.RoundedBox(go.transform, new Vector3(0.32f, 1.85f, 0), new Vector3(0.6f, 0.4f, 0.03f), Shapes.Mat(color, 0.3f), "Bandana", false, 0.02f);
            cloth.transform.localRotation = Quaternion.Euler(0, 0, -6);
            if (corner != null) Shapes.Ball(go.transform, new Vector3(0, 2.3f, 0), 0.16f, Shapes.Glow(color), "Glow");
            var col = go.AddComponent<CapsuleCollider>(); col.center = new Vector3(0, 1.1f, 0); col.height = 2.4f; col.radius = 0.4f;
            var t = go.AddComponent<Thing>();
            t.Id = "corner"; t.Title = m.Place + (corner != null ? " (your corner)" : "");
            t.Stand = go.transform.position + new Vector3(1.0f, 0, 0); t.Face = 270;
            var mm = m;
            t.Add(new Act { Name = "Corner options", Minutes = 0, OnDone = l => l.CornerDial(mm) });
            return go;
        }

        void ClearCrowd(CornerCrowd c)
        {
            foreach (var a in c.People) if (a != null) Destroy(a.gameObject);
            if (c.Flag != null) Destroy(c.Flag);
        }

        void RebuildCrowd(Market m)
        {
            if (crowds.TryGetValue(m.Crew, out var c)) { ClearCrowd(c); crowds[m.Crew] = BuildCrowd(m); }
        }

        /// What a corner buys: what this crowd likes if you have it, otherwise the best street
        /// product you're holding. Velvet and Halo are bulk only, so never on a corner.
        int CornerGood(Market m)
        {
            if (Save.dealStock[m.Likes] > 0 && !GoodLocked(m.Likes)) return m.Likes;
            for (int g = Goods.Length - 1; g >= 0; g--) if (Save.dealStock[g] > 0 && !GoodLocked(g)) return g;
            return -1;
        }

        /// What sells at a corner: every product you hold. Velvet and Halo move there too,
        /// because corners in other cities are your crew's turf, not hand-to-hand bags.
        List<int> CornerLanes()
        {
            var l = new List<int>();
            for (int k = 0; k < Goods.Length; k++) if (Save.dealStock[k] > 0 && !GoodLocked(k)) l.Add(k);
            return l;
        }

        void CornerSale(Avatar who, Market m)
        {
            var lanes = CornerLanes();
            int g = lanes.Count == 0 ? -1 : lanes.Contains(m.Likes) && UnityEngine.Random.value < 0.4f ? m.Likes : lanes[UnityEngine.Random.Range(0, lanes.Count)];
            if (g < 0) { Toast("You're out of anything they buy.", true); return; }
            int qty = Mathf.Min(Save.dealStock[g], Save.kingpinMode ? UnityEngine.Random.Range(10, 26) : UnityEngine.Random.Range(1, 4) + (m.Premium >= 0.95f ? 2 : 0));
            if (UnityEngine.Random.value < BustRisk() * 0.8f) { Busted(); return; }
            int pay = qty * StreetPrice(g, m.At);
            Save.dealStock[g] -= qty;
            Save.heat = Mathf.Min(100, Save.heat + 4 + g * 2);
            Save.dealSales += qty;
            Save.lastDealDay = Save.day;
            DirtyEarn(pay);
            BrandSold(g, qty, 4f);
            cornerSoldTo.Add(who);
            if (who != null) NpcLine(who, Lines.BuyerThanks());
            Sfx("jingle_money", 0.4f);
            Toast(qty + " " + Goods[g].name.ToLower() + " at " + m.Place + ". +$" + pay.ToString("N0") + " dirty   Heat " + Mathf.RoundToInt(Save.heat) + "/100", Save.heat >= 60);
        }

        void CornerDial(Market m)
        {
            var corner = CornerOf(m);
            var items = new List<RadialDial.Item>();
            bool near = Flat(m.At - You.transform.position).magnitude < 60;
            int workers = corner == null ? 0 : CornerWorkers(corner);
            // Sending a runner claims the corner too when it isn't yours yet, so it all works from the phone.
            int fee = CornerDealerFee + (corner == null ? CornerClaim : 0);
            string lockWhy = DealRank < 1 ? "Sell more first: corners open at the next dealer rank" : Save.money + Save.dirty < fee ? "Short $" + (fee - Save.money - Save.dirty).ToString("N0") : workers >= CornerMaxRunners ? "This corner is full" : null;
            items.Add(new RadialDial.Item
            {
                Label = corner == null ? "Claim it and send a runner" : "Send a runner",
                Icon = "man-running", Tag = "$" + fee.ToString("N0"),
                Sub = lockWhy ?? "Each one sells about " + CornerQty(m) + " bags of every product a day from your stash, all day. You keep 60%",
                Enabled = lockWhy == null,
                Current = true,
                Pick = () =>
                {
                    var k = CornerOf(m);
                    if (k == null) { k = new CityCorner { crew = m.Crew, day = Save.day }; Save.corners.Add(k); }
                    PayMixed(fee);
                    k.runners++;
                    Sfx("jingle_skill", 0.5f);
                    Toast(NewRunnerLine(k, m));
                    RebuildCrowd(m);
                    if (!Shooting) Save.Write();
                    CornerDial(m);
                }
            });
            if (corner != null)
            {
                items.Add(new RadialDial.Item { Label = workers + " working here", Icon = "busts-in-silhouette", Tag = corner.todayPay > 0 ? "+$" + corner.todayPay.ToString("N0") : null, Sub = corner.today > 0 ? corner.today + " bags sold since this morning" : workers > 0 ? "Selling as soon as buyers show" : "Nobody here yet", Pick = () => CornerDial(m) });
                if (workers > 0)
                    items.Add(new RadialDial.Item { Label = "Pull a runner", Icon = "cross-mark", Sub = "Bring one home. The fee isn't refunded", Pick = () => { var k = CornerOf(m); if (k.runners > 0) k.runners--; else k.dealer = ""; RebuildCrowd(m); if (!Shooting) Save.Write(); CornerDial(m); } });
                items.Add(new RadialDial.Item { Label = "Give up the corner", Icon = "white-flag", Sub = "Everyone here goes home", Pick = () => { Save.corners.Remove(CornerOf(m)); RebuildCrowd(m); Hud.CloseModal(); } });
            }
            if (!near) items.Add(new RadialDial.Item { Label = "Go there", Icon = "world-map", Sub = "Set a waypoint and sell to the buyers yourself", Pick = () => { Hud.CloseModal(); SetWaypoint(m.At, m.Place); } });
            items.Add(new RadialDial.Item { Label = "Back to " + m.City, Icon = "left-arrow", Sub = "Every spot in " + m.City, Pick = () => CitySpotsDial(m.City) });
            int g = Mathf.Max(0, CornerGood(m));
            Hud.OpenDial(m.Place, items, new RadialDial.Options { Icon = "triangular-flag", Text = m.City + ". Buyers here: " + m.Crew.ToLower() + ". " + Goods[g].name + " goes for $" + StreetPrice(g, m.At) + " a bag here." });
        }

        string NewRunnerLine(CityCorner k, Market m) => CornerWorkers(k) == 1
            ? "A runner is on the way to " + m.Place + ". Sales start right away and show up on the Kingpin map."
            : CornerWorkers(k) + " runners at " + m.Place + " now. Stock moves " + CornerWorkers(k) + "x as fast there.";

        /// Every spot in a city, as cards: who you have there and what they sold today.
        void CitySpotsDial(string city)
        {
            var items = new List<RadialDial.Item>();
            foreach (var m in Markets)
            {
                if (m.City != city) continue;
                var k = CornerOf(m);
                int w = k == null ? 0 : CornerWorkers(k);
                var mm = m;
                items.Add(new RadialDial.Item
                {
                    Label = m.Place.StartsWith("the ") ? char.ToUpper(m.Place[4]) + m.Place.Substring(5) : m.Place,
                    Icon = w > 0 ? "man-running" : "triangular-flag",
                    Tag = w > 0 ? w + " runner" + (w == 1 ? "" : "s") : "Open",
                    Sub = w > 0 ? (k.today > 0 ? k.today + " bags today, +$" + k.todayPay.ToString("N0") : "Working, no sales yet today") : m.Crew + " buy here",
                    Current = w > 0,
                    Pick = () => CornerDial(mm),
                });
            }
            Hud.OpenDial("Runners in " + city, items, new RadialDial.Options { Icon = "man-running", Text = "Pick a spot to send runners there. They sell from your stash all day, on top of your crew in Maple." });
        }

        string NewCornerDealer()
        {
            foreach (var n in CornerDealerPool) if (!Save.corners.Exists(c => c.dealer == n)) return n;
            return "Dealer " + (Save.corners.Count + 1);
        }

        int CornerQty(Market m) => Mathf.RoundToInt(CornerDaily * (0.6f + m.Premium) * (m.City == "Maple" ? 1f : 1.3f));

        /// Every game minute: runners at every corner sell from your stash, a bag at a time,
        /// rotating through all your products so everything moves together.
        void CornerRunnersTick(float minutes)
        {
            if (!Save.dealOn || minutes <= 0 || Save.corners.Count == 0) return;
            foreach (var c in Save.corners)
            {
                int w = CornerWorkers(c);
                if (w == 0) continue;
                var m = Markets.Find(x => x.Crew == c.crew);
                if (m == null) continue;
                var lanes = CornerLanes();
                if (lanes.Count == 0) { cornerAcc[c.crew] = 0; continue; }
                cornerAcc.TryGetValue(c.crew, out float acc);
                acc += minutes * CornerQty(m) * w * lanes.Count / 1440f;
                int bags = 0, cash = 0;
                while (acc >= 1)
                {
                    acc -= 1;
                    // The crowd's favorite gets an extra turn now and then.
                    int g = lanes.Contains(m.Likes) && UnityEngine.Random.value < 0.33f ? m.Likes : NextLane(ref cornerLane, lanes);
                    if (g < 0 || Save.dealStock[g] <= 0) { lanes = CornerLanes(); if (lanes.Count == 0) { acc = 0; break; } continue; }
                    Save.dealStock[g]--;
                    bags++; cash += Mathf.RoundToInt(StreetPrice(g, m.At) * DealerShare);
                    BrandSold(g, 1);
                }
                cornerAcc[c.crew] = acc;
                if (bags == 0) continue;
                c.today += bags; c.todayPay += cash;
                DirtyEarn(cash);
                Save.dealSales += bags;
                Save.heat = Mathf.Min(100, Save.heat + bags * 0.01f);
                // A small chance per bag that a runner gets picked up.
                if (UnityEngine.Random.value < bags * 0.0008f)
                {
                    if (c.runners > 0) c.runners--; else c.dealer = "";
                    Save.probe = Mathf.Min(100, Save.probe + 3);
                    Notify("cornerpick" + Save.day + c.crew, m.City, "A runner at " + m.Place + " got picked up by police. Send another from the Kingpin map.", "Kingpin", () => OpenMarket(4), 6);
                }
            }
        }

        /// Once a day: a short report of what every corner sold, and how long the stock lasts.
        void CornersNewDay()
        {
            if (!Save.dealOn || Save.corners.Count == 0) return;
            int bags = 0, cash = 0, robbed = 0, staffed = 0;
            foreach (var c in Save.corners)
            {
                c.sold = c.today; c.pay = c.todayPay; c.today = 0; c.todayPay = 0;
                bags += c.sold; cash += c.pay;
                if (CornerWorkers(c) == 0) continue;
                staffed++;
                if (UnityEngine.Random.value < 0.03f) { robbed++; if (c.runners > 0) c.runners--; else c.dealer = ""; }
            }
            if (staffed == 0 && bags == 0) return;
            Save.probe = Mathf.Min(100, Save.probe + staffed * 0.4f);
            int stock = 0; foreach (int g in CornerLanes()) stock += Save.dealStock[g];
            int left = bags > 0 ? stock / bags : -1;
            string last = bags == 0 ? "" : left == 0 ? " Your corners are running dry: restock now." : " Stock lasts about " + left + " more day" + (left == 1 ? "" : "s") + " at this pace.";
            Notify("corners" + Save.day, "Your corners", bags + " bags moved on " + staffed + " corner" + (staffed == 1 ? "" : "s") + ". +$" + cash.ToString("N0") + " dirty." + last + (robbed > 0 ? " " + robbed + " runner" + (robbed == 1 ? " got" : "s got") + " robbed and quit." : ""), "Kingpin", () => OpenMarket(4), 7);
        }

        // ---------- Screenshot tour ----------

        IEnumerator CornerShots(Func<string, float, IEnumerator> snap)
        {
            Hud.CloseModal();
            Save.day = 31; Save.minute = 19 * 60;
            Save.money = 60000; Save.dirty = 200000; Save.dealOn = true; Save.dealSales = 2000; Save.stash = true; Save.cartel = true;
            Save.turf = new[] { 1, 1, 1, 1, 1, 1 };
            Save.dealStock = new[] { 80, 40, 120, 60, 200, 150, 400, 100, 50 };
            var lodge = Markets.Find(m => m.City == "Pinecrest") ?? Markets[0];
            Save.corners.Clear();
            Save.corners.Add(new CityCorner { crew = lodge.Crew, dealer = "Rico", day = 29 });
            var bay = Markets.Find(m => m.City == "Silver Bay");
            if (bay != null) Save.corners.Add(new CityCorner { crew = bay.Crew, dealer = "Shay", day = 29 });
            You.Place(lodge.At + new Vector3(5, 0, -4), 300);
            for (int i = 0; i < 6; i++) { cornerClock = 1; CornersTick(); yield return null; }
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = lodge.At + Vector3.up; Rig.Yaw = 300; Rig.Pitch = 18; Rig.Distance = 11;
            yield return snap("740-corner-crowd", 3.0f);
            CornerDial(lodge);
            yield return snap("741-corner-dial", 1.2f);
            Hud.CloseModal();
            CornersNewDay();
            yield return snap("742-corner-report", 1.5f);
            OpenMarket(4);
            yield return snap("743-kingpin-corners", 1.5f);
            Hud.CloseModal();
            foreach (var c in crowds.Values) ClearCrowd(c);
            crowds.Clear();
            Save.corners.Clear();
            Save.dealOn = false; Save.stash = false; Save.cartel = false; Save.dealStock = new int[9]; Save.dirty = 0; Save.turf = new int[6];
        }
    }
}
