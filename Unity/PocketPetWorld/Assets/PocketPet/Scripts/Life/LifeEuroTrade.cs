using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PocketPet
{
    /// Prices differ by country. Somebody with a handcart stands by the shops in every city abroad: what's made there is
    /// cheap, and somewhere else they'll pay two or three times as much. Some of it has no papers, and then it matters
    /// how you travel: the airport looks in every bag, border police walk some of the trains, and nobody at all looks
    /// into your own plane. Your own night train carries more, and her steward knows where to put things.
    public partial class Life
    {
        class Good { public string Name, Icon, Say; public int Price; public bool Hot; public string[] Cheap, Dear; }

        static readonly Good[] Wares =
        {
            new Good { Name = "Olive oil", Icon = "amphora", Price = 400, Say = "First pressing. It bites back.", Cheap = new[] { "greece", "spain", "italy", "portugal" }, Dear = new[] { "norway", "iceland", "sweden", "finland", "uk", "japan", "denmark" } },
            new Good { Name = "Coffee", Icon = "hot-beverage", Price = 350, Say = "Roasted this morning. Smell the sack.", Cheap = new[] { "brazil", "turkey", "mexico", "thailand" }, Dear = new[] { "finland", "norway", "denmark", "iceland", "czechia", "estonia" } },
            new Good { Name = "Wine", Icon = "wine-glass", Price = 900, Say = "A good year. There are no bad years when you're selling.", Cheap = new[] { "france", "moldova", "portugal", "hungary", "north macedonia", "australia" }, Dear = new[] { "usa", "japan", "norway", "thailand", "ireland", "poland" } },
            new Good { Name = "Silk", Icon = "dress", Price = 1500, Say = "Pull it through a ring. Go on.", Cheap = new[] { "turkey", "thailand", "bulgaria" }, Dear = new[] { "uk", "germany", "usa", "switzerland", "austria", "netherlands" } },
            new Good { Name = "Amber", Icon = "droplet", Price = 1800, Say = "There's a fly in this one. It's forty million years late for lunch.", Cheap = new[] { "lithuania", "latvia", "estonia", "poland" }, Dear = new[] { "japan", "emirates", "italy", "uk", "croatia", "malta" } },
            new Good { Name = "Perfume", Icon = "lotion-bottle", Price = 1200, Say = "Real roses. Three tons of them in a suitcase.", Cheap = new[] { "france", "bulgaria" }, Dear = new[] { "russia", "emirates", "brazil", "thailand", "albania", "kosovo", "slovakia" } },
            new Good { Name = "Cameras", Icon = "camera", Price = 2600, Say = "Not in the shops over there till spring.", Cheap = new[] { "japan", "emirates" }, Dear = new[] { "brazil", "turkey", "moldova", "serbia", "belarus", "romania", "australia", "bosnia" } },
            new Good { Name = "Watches", Icon = "stopwatch", Price = 14000, Say = "Swiss. It'll be right long after we're both wrong.", Cheap = new[] { "switzerland", "liechtenstein", "andorra" }, Dear = new[] { "emirates", "usa", "russia", "japan", "brazil", "mexico", "spain" } },
            new Good { Name = "Caviar", Icon = "fish", Price = 4200, Hot = true, Say = "No papers. The fish didn't have any either.", Cheap = new[] { "russia", "ukraine", "romania" }, Dear = new[] { "france", "uk", "emirates", "switzerland", "usa", "luxembourg", "belgium" } },
            new Good { Name = "Cigarettes", Icon = "package", Price = 1600, Hot = true, Say = "No stamps on the packs. I never noticed. Did you notice?", Cheap = new[] { "belarus", "moldova", "montenegro", "ukraine", "albania" }, Dear = new[] { "uk", "ireland", "norway", "france", "australia", "sweden" } },
            new Good { Name = "Old icons", Icon = "classical-building", Price = 9000, Hot = true, Say = "From a church nobody goes to. Ask me nothing.", Cheap = new[] { "greece", "serbia", "bulgaria", "cyprus", "north macedonia" }, Dear = new[] { "switzerland", "germany", "usa", "uk", "netherlands", "austria" } },
        };

        static readonly string[] TraderNames = { "Milo", "Petra", "Big Anton", "Sefa", "Little Joao", "Ruta", "Old Bram", "Nadia" };

        Avatar trader; Transform traderRoot; string traderLand = ""; Vector3 traderAt; float traderLook, copZ; Avatar borderCop; EuroTrip copTrip; int copHide = -1; bool copDone; int copForce = -1;

        static int TradeDice(int a, int b, int c) { uint h = (uint)(a * 73856093 ^ b * 19349663 ^ c * 83492791); h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15; return (int)(h % 1000); }
        static int NationNo(string nation) => Mathf.Max(0, Nations.All.FindIndex(n => n.Id == nation));

        /// What one costs in a country today.
        int GoodPrice(int good, string nation)
        {
            var g = Wares[good]; float m = Array.IndexOf(g.Cheap, nation) >= 0 ? 0.6f : Array.IndexOf(g.Dear, nation) >= 0 ? 1.55f : 1; m *= 0.9f + 0.2f * TradeDice(good + 1, NationNo(nation) + 1, Save.day) / 1000f; int p = Mathf.RoundToInt(g.Price * m); return p > 2000 ? p / 50 * 50 : p / 5 * 5;
        }

        /// What they pay you: a little less, and less with every one you've already unloaded here today.
        int GoodPays(int good, string nation, int more = 0) => Mathf.RoundToInt(GoodPrice(good, nation) * 0.95f * Mathf.Pow(0.98f, (TradeSoldHere(nation) ? Save.tradeSold : 0) + more));
        bool TradeSoldHere(string nation) => Save.tradeSoldDay == Save.day && Save.tradeSoldIn == nation;

        List<int> TradeBag { get { if (Save.trade == null) Save.trade = new List<int>(); while (Save.trade.Count < Wares.Length) Save.trade.Add(0); return Save.trade; } }
        int TradeCount => TradeBag.Sum();
        int TradeHot { get { int n = 0; for (int i = 0; i < Wares.Length; i++) if (Wares[i].Hot) n += TradeBag[i]; return n; } }
        /// Twelve in your bags; forty once the Night Heron has a car fit for it.
        int TradeRoom => HeronMine && HeronDone > 0 ? 40 : 12;

        // ---------- Who sells it ----------

        void TraderGone() { if (traderRoot != null) { foreach (var f in traderRoot.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null && f.sharedMesh.name == Kit.KitMesh) Destroy(f.sharedMesh); Destroy(traderRoot.gameObject); } traderRoot = null; trader = null; }

        void EuroTradeTick(float dt)
        {
            BorderCopTick(dt); var land = Abroad.Here; string id = land != null && land.Built && euroTrip == null ? land.Id : ""; if (id != traderLand) { TraderGone(); traderLand = id; traderAt = default; if (id != "" && Town.TraderSpot(land, out var spot, out _)) traderAt = spot; } if (traderAt == default) return;
            var me = InCar ? MePos : You.transform.position; float far = Flat(me - traderAt).sqrMagnitude; if (far > 90 * 90) { if (traderRoot != null && far > 110 * 110) TraderGone(); return; }
            if (traderRoot == null)
            {
                if (!Town.TraderSpot(land, out _, out float yaw)) { traderAt = default; return; } int n = NationNo(Nation(id)); traderRoot = new GameObject("Trader").transform; traderRoot.SetParent(land.Root, false); traderRoot.SetPositionAndRotation(new Vector3(traderAt.x, Abroad.H(traderAt.x, traderAt.z), traderAt.z), Quaternion.Euler(0, yaw, 0)); Town.TradeCart(traderRoot);
                trader = Avatar.Spawn(traderRoot, new[] { "OldClassy_Male", "Casual3_Female", "Casual_Bald", "Casual2_Female" }[n % 4], 1 + n % 4, n % 6, n % 8, n % 5, TraderNames[n % TraderNames.Length]); trader.transform.localPosition = new Vector3(-1.3f, 0, 0.05f); trader.transform.localRotation = Quaternion.Euler(0, 15, 0); trader.Play("idle", false, true); return;
            }
            if (InCar || Inside || flying) return; trader.LookAt = far < 36 ? You.Head : (Vector3?)null;
            // The cart's as solid as it looks.
            var q = traderRoot.InverseTransformPoint(You.transform.position); q.y = 0; if (Mathf.Abs(You.transform.position.y) < 1 && Mathf.Abs(q.x + 0.1f) < 1.5f && Mathf.Abs(q.z) < 0.85f) { float outX = 1.5f - Mathf.Abs(q.x + 0.1f), outZ = 0.85f - Mathf.Abs(q.z); if (outX < outZ) q.x = (q.x + 0.1f < 0 ? -1.5f : 1.5f) - 0.1f; else q.z = q.z < 0 ? -0.85f : 0.85f; var w = traderRoot.TransformPoint(q); w.y = You.transform.position.y; if (Abroad.Walkable(new Vector2(w.x, w.z))) You.transform.position = w; }
            if (far < 2.9f * 2.9f && !ScoreOn && !Hud.Busy) JobButton("balance-scale", () => TradeDial(Nation(traderLand)), 0, Hud.Gold);
        }

        // ---------- Buying and selling ----------

        static string TradeDearIn(Good g, string nation, int pick) { var l = g.Dear.Where(d => d != nation && Nations.Of(d) != null).ToList(); return l.Count == 0 ? "" : Nations.Of(l[pick % l.Count]).Name; }

        void TradeDial(string nation)
        {
            var items = new List<RadialDial.Item>(); foreach (int i in Enumerable.Range(0, Wares.Length).OrderByDescending(i => TradeBag[i] > 0).ThenBy(i => Array.IndexOf(Wares[i].Cheap, nation) < 0))
            {
                int good = i, have = TradeBag[i], price = GoodPrice(i, nation); var g = Wares[i]; bool cheap = Array.IndexOf(g.Cheap, nation) >= 0, dear = Array.IndexOf(g.Dear, nation) >= 0; string hint = dear ? "They pay well for it here." : cheap ? "Cheap here. Dear in " + TradeDearIn(g, nation, Save.day + i) + "." : "Nothing special here.";
                items.Add(new RadialDial.Item { Label = g.Name + (have > 0 ? " ×" + have : ""), Icon = g.Icon, Tag = "$" + price.ToString("N0"), Sub = hint + (g.Hot ? " No papers." : ""), Tint = dear ? Hud.Mint : cheap ? Hud.Gold : (Color?)null, Current = have > 0, Pick = () => GoodDial(good, nation) });
            }
            Hud.OpenDial(TradeCount + " of " + TradeRoom + " in your bags", items, new RadialDial.Options { Icon = "balance-scale" });
        }

        void GoodDial(int good, string nation)
        {
            var g = Wares[good]; int price = GoodPrice(good, nation), have = TradeBag[good], room = TradeRoom - TradeCount, can = Mathf.Min(room, Save.money / Mathf.Max(1, price)); var items = new List<RadialDial.Item>(); foreach (int n in new[] { 1, 5, can }.Distinct().OrderBy(n => n)) { int many = n; if (n > 0 && (n == can || n < can)) items.Add(OddItem("Buy " + many, "$" + price.ToString("N0") + " each", g.Icon, () => TradeBuy(good, many, nation), "-$" + (price * many).ToString("N0"))); }
            if (items.Count == 0) items.Add(OddItem("Buy", room <= 0 ? "Your bags are full" : ShortBy(Save, price), g.Icon, null, null, false)); foreach (int n in new[] { 1, have }.Distinct()) { int many = n; if (n > 0 && n <= have) items.Add(OddItem(many == have && have > 1 ? "Sell all " + have : "Sell 1", "They pay a little less for each one", "money-bag", () => TradeSell(good, many, nation), "+$" + TradeWorth(good, many, nation).ToString("N0"))); }
            items.Add(OddItem("Something else", "Back to the cart", "left-arrow", () => TradeDial(nation))); Hud.OpenDial(g.Name, items, new RadialDial.Options { Icon = g.Icon, Back = () => TradeDial(nation) }); if (trader != null) NpcLine(trader, g.Say, 3.4f);
        }

        int TradeWorth(int good, int many, string nation) { int sum = 0; for (int i = 0; i < many; i++) sum += GoodPays(good, nation, i); return sum; }

        void TradeBuy(int good, int many, string nation)
        {
            int cost = GoodPrice(good, nation) * many; if (many <= 0 || TradeCount + many > TradeRoom || Save.money < cost) return; Spend(cost, Wares[good].Name); TradeBag[good] += many; Sfx("cloth1", 0.5f); Haptics.Hit(0.2f); Hud.Say(many + " × " + Wares[good].Name + (Wares[good].Hot ? ". Keep it away from airports." : ""), Hud.Mint, 2.6f); if (!Shooting) Save.Write();
        }

        void TradeSell(int good, int many, string nation)
        {
            many = Mathf.Min(many, TradeBag[good]); if (many <= 0) return; int pay = TradeWorth(good, many, nation); if (!TradeSoldHere(nation)) { Save.tradeSold = 0; Save.tradeSoldDay = Save.day; Save.tradeSoldIn = nation; } Save.tradeSold += many; TradeBag[good] -= many; Earn(pay, Wares[good].Name + " in " + (Nations.Of(nation)?.Name ?? "town")); Sfx("jingle_skill", 0.5f); if (trader != null) NpcLine(trader, Pick("Pleasure. Count it if you like.", "You should come more often.", "Where did you get these? No, don't."), 3); if (!Shooting) Save.Write();
        }

        /// They found it: everything without papers is gone, and it costs you.
        void TradeTaken(string who)
        {
            int n = TradeHot; if (n == 0) return; int worth = 0; for (int i = 0; i < Wares.Length; i++) if (Wares[i].Hot) { worth += Wares[i].Price * TradeBag[i]; TradeBag[i] = 0; } int fine = Mathf.Min(Save.money, Mathf.Clamp(worth / 4, 500, 25000)); if (fine > 0) Spend(fine, "Customs fine"); Save.heat = Mathf.Min(100, Save.heat + 12); Toast(who + " took everything without papers, all " + n + ", and fined you $" + fine.ToString("N0") + ".", true); Buzz(); if (!Shooting) Save.Write();
        }

        /// The airport's x-ray, every time you fly with somebody else's plane.
        void TradeXray() { if (TradeHot == 0) return; if (Knows(Save.abroad) || UnityEngine.Random.value > 0.45f) Hud.Say("They look at your bag. They look at you. They wave.", Hud.Mint, 3); else TradeTaken("Customs"); }

        // ---------- Border police on the train ----------

        void BorderCopGone() { if (borderCop != null) Destroy(borderCop.gameObject); borderCop = null; }

        void BorderCopTick(float dt)
        {
            var p = euroTrip; if (p == null || !EuroAboard) { BorderCopGone(); copTrip = null; return; }
            if (copTrip != p) { copTrip = p; copHide = -1; copDone = copForce == 0 || copForce < 0 && UnityEngine.Random.value > (TradeHot > 0 ? IsHeron(euroTrain) ? 0.15f : 0.4f : 0.15f); if (p.Skip && !copDone) { copDone = true; if (TradeHot > 0 && !Knows(p.Land?.Id ?? "") && UnityEngine.Random.value < 0.4f) TradeTaken("Border police walked the train while you dozed. They"); } }
            if (copDone || p.Clock < 12 || euroCab != null) return; var t = euroCars[euroTrain, euroCar].T; if (p.Skip) { copDone = true; BorderCopGone(); if (TradeHot > 0 && copHide < 0) TradeTaken("Border police"); return; }
            if (borderCop == null) { if (Hud.Busy || euroOdd != null && euroOdd.Coat != null) return; borderCop = Avatar.Spawn(t, "Suit_Male", 2, 3, 1, 1, "Border police"); copZ = euroLocal.z > 0 ? -9.8f : 9.8f; borderCop.Play("walk"); NpcLine(borderCop, "Border police. Passports and bags, please.", 3.6f); }
            if (borderCop.transform.parent != t) { borderCop.transform.SetParent(t, false); copZ = euroLocal.z > 0 ? -9.8f : 9.8f; }       // you went to the next car; so does he
            float stop = euroLocal.z + Mathf.Sign(copZ - euroLocal.z) * 0.9f; copZ = Mathf.MoveTowards(copZ, stop, dt * (Hud.Busy ? 0.35f : 0.85f)); borderCop.transform.localPosition = new Vector3(Town.TrainAisle, EuroRail.FloorY, copZ); borderCop.transform.localRotation = Quaternion.Euler(0, copZ > euroLocal.z ? 180 : 0, 0);
            if (Mathf.Abs(copZ - stop) > 0.05f) { if (TradeHot > 0 && copHide < 0 && !Hud.Busy) JobButton("luggage", HideDial, 0, Hud.Coral); return; }
            // He's here.
            copDone = true; borderCop.Play("idle"); borderCop.LookAt = You.Head; var was = borderCop; borderCop = null; Destroy(was.gameObject, 5); bool known = Knows(p.Land?.Id ?? ""); if (TradeHot == 0) { NpcLine(was, Pick("Thank you. Pleasant trip.", "That photo. Was it a hard year?", "All in order. You'd be surprised how rare that is."), 4); return; }
            if (known) { NpcLine(was, "Oh, it's you. Give my best to everybody. Carry on.", 4); return; } float caught = copHide switch { 0 => 0.3f, 1 => 0.2f, 2 => 0.42f, 3 => 0.05f, _ => 0.8f }; if (UnityEngine.Random.value < caught) { NpcLine(was, "And what do we have here?", 4); TradeTaken("Border police"); } else NpcLine(was, copHide < 0 ? "Just a sandwich? Enjoy your sandwich." : "Nothing? Hm. Nothing.", 4);
        }

        /// Where does it go, in the half minute before he gets to you?
        void HideDial()
        {
            var l = new List<RadialDial.Item> { OddItem("Under the seat", "First place some of them look. Not all.", "chair", () => HideIn(0)), OddItem("Bar car fridge", "Behind the milk. The barista wants $200 for not seeing it.", "ice", () => { Spend(200, "The barista"); HideIn(1); }, "$200", Save.money >= 200), OddItem("Somebody's suitcase", "They're asleep. It's that or yours.", "luggage", () => HideIn(2)) }; if (IsHeron(euroTrain)) l.Insert(0, OddItem("The steward's drawer", "He's been doing this since before you were born.", "bell", () => HideIn(3)));
            Hud.OpenDial("He's coming this way", l, new RadialDial.Options { Icon = "police-officer" });
        }

        void HideIn(int where) { copHide = where; Sfx("cloth1", 0.6f); Haptics.Hit(0.3f); Hud.Say("Now look bored.", Hud.Gold, 2.4f); }
    }

    public partial class Town
    {
        /// Beside the first shop in town that leaves room on the pavement for a cart.
        public static bool TraderSpot(Abroad.Land l, out Vector3 at, out float yaw)
        {
            at = default; yaw = 0; if (l == null || !l.Built) return false; var spots = l.Id == "italy" ? Aurelia.Counters.Select(c => c.at) : l.Id == "sweden" ? Norrhamn.Counters.Select(c => c.at) : EuroCity.Of(l.Id) is EuroCity city ? city.Counters.Select(c => c.at) : null; if (spots == null) return false; if (EuroCity.Of(l.Id) is EuroCity town) spots = spots.Concat(town.Doors.Values);
            foreach (var d in spots)
            {
                if (!d.Ok) continue; var turn = Quaternion.Euler(0, d.Face, 0); foreach (float side in new[] { 3.6f, -3.6f, 5, -5, 6.5f, -6.5f })
                {
                    var p = d.Stand + turn * new Vector3(side, 0, -1); bool free = true; /* a step out from the wall: cafés keep their tables there */ for (int i = 0; i < 8 && free; i++) { float a = i * Mathf.PI / 4; var o = turn * new Vector3(Mathf.Cos(a) * 1.6f, 0, Mathf.Sin(a) * 0.8f); free = Abroad.Walkable(new Vector2(p.x + o.x, p.z + o.z)); } if (!free || !Abroad.Walkable(new Vector2(p.x, p.z))) continue;
                    at = p; yaw = d.Face + 180; return true;
                }
            }
            return false;
        }

        public static void TradeCart(Transform on)
        {
            var k = new Kit { Chart = true }; var wood = Look.Wood("#8A5A34", 1); var dark = Look.Wood("#5A3820", 1); var iron = Shapes.Mat(Shapes.Hex("#2B2E33"), 0.6f); var cloth = Shapes.Mat(Shapes.Hex("#B5402F"), 0.1f); var cream = Shapes.Mat(Shapes.Hex("#EFE3C8"), 0.1f); var brass = Shapes.Mat(Shapes.Hex("#C99A45"), 0.85f);
            Vector3 P(float x, float y, float z) => new Vector3(x, y, z); void B(Material m, float x0, float x1, float y0, float y1, float z0, float z1) => k.Box(m, P((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), P(x1 - x0, y1 - y0, z1 - z0), Quaternion.identity, Vector2.one, true, true);
            // The bed, the sides, two spoked wheels and the shafts he pulls it by.
            B(wood, -0.8f, 0.8f, 0.62f, 0.68f, -0.42f, 0.42f); foreach (int e in new[] { -1, 1 }) { B(dark, -0.8f, 0.8f, 0.68f, 0.86f, e * 0.42f - 0.02f, e * 0.42f + 0.02f); k.Ring(iron, P(0, 0.42f, e * 0.52f), 0.01f, 0.01f, 6); for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8, b = a + Mathf.PI / 8; k.Tube(iron, P(Mathf.Cos(a) * 0.42f, 0.42f + Mathf.Sin(a) * 0.42f, e * 0.52f), P(Mathf.Cos(b) * 0.42f, 0.42f + Mathf.Sin(b) * 0.42f, e * 0.52f), 0.025f, 5, false); if (i % 2 == 0) k.Tube(dark, P(0, 0.42f, e * 0.52f), P(Mathf.Cos(a) * 0.4f, 0.42f + Mathf.Sin(a) * 0.4f, e * 0.52f), 0.016f, 5, false); } k.Tube(iron, P(0, 0.42f, e * 0.44f), P(0, 0.42f, e * 0.58f), 0.05f, 8); k.Tube(dark, P(0.8f, 0.65f, e * 0.34f), P(1.35f, 0.5f, e * 0.28f), 0.025f, 6); B(dark, 0.74f, 0.8f, 0, 0.62f, e * 0.34f - 0.03f, e * 0.34f + 0.03f); }
            // A striped awning on four poles, with a scalloped edge.
            foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) k.Tube(dark, P(e * 0.76f, 0.68f, f * 0.4f), P(e * 0.76f, 2.05f + (f < 0 ? 0 : 0.12f), f * 0.4f), 0.02f, 6, false);
            for (int i = 0; i < 9; i++) { var m = i % 2 == 0 ? cloth : cream; float x0 = -0.9f + i * 0.2f, x1 = x0 + 0.2f; foreach (int s in new[] { -1, 1 }) { var a = P(x0, 2.06f, s * 0.58f); var b = P(x1, 2.06f, s * 0.58f); var c = P(x1, 2.32f, 0); var d = P(x0, 2.32f, 0); if (s < 0) { k.Quad(m, a, d, c, b, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(m, a, b, c, d, Vector2.zero, Vector2.right, Vector2.one, Vector2.up); } else { k.Quad(m, a, b, c, d, Vector2.zero, Vector2.right, Vector2.one, Vector2.up); k.Quad(m, a, d, c, b, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); } k.Cyl(m, P((x0 + x1) / 2, 1.96f, s * 0.58f), 0.02f, 0.1f, 8, true, 0.5f, 0.1f); } }
            // What's on it: bottles, sacks, a tray of watches, a camera, a rolled carpet of silk, a scale.
            string[] glass = { "#3E5A1E", "#5E1526", "#C9A24A" }; for (int i = 0; i < 6; i++) { var m = Shapes.Mat(Shapes.Hex(glass[i % 3]), 0.9f); var at = P(-0.68f + i % 3 * 0.12f, 0.68f, 0.18f + i / 3 * 0.12f); k.Cyl(m, at, 0.04f, 0.2f, 10); k.Cyl(m, at + P(0, 0.2f, 0), 0.04f, 0.1f, 10, true, 0.5f, 0.014f); }
            for (int i = 0; i < 3; i++) { k.Dome(Shapes.Mat(Shapes.Hex("#B79A6A"), 0.05f), P(-0.18f + i * 0.24f, 0.68f, 0.24f), 0.13f, 0.24f, 10, 4); k.Dome(Shapes.Mat(Shapes.Hex(i == 1 ? "#4A2A16" : i == 0 ? "#D98A24" : "#8E3A1E"), 0.1f), P(-0.18f + i * 0.24f, 0.88f, 0.24f), 0.09f, 0.06f, 10, 3); }
            B(Shapes.Mat(Shapes.Hex("#1F2A44"), 0.2f), -0.6f, -0.1f, 0.69f, 0.73f, -0.36f, -0.08f); for (int i = 0; i < 6; i++) { var at = P(-0.53f + i % 3 * 0.18f, 0.735f, -0.29f + i / 3 * 0.14f); k.Cyl(brass, at, 0.032f, 0.012f, 12); k.Cyl(cream, at + P(0, 0.012f, 0), 0.026f, 0.002f, 12); B(dark, at.x - 0.012f, at.x + 0.012f, 0.732f, 0.738f, at.z - 0.065f, at.z + 0.065f); }
            for (int i = 0; i < 3; i++) k.Tube(Shapes.Mat(Shapes.Hex(new[] { "#7A2E8A", "#1F7A78", "#D0A030" }[i]), 0.6f), P(0.02f, 0.73f + (i == 2 ? 0.085f : 0), -0.3f + (i == 2 ? 0.055f : i * 0.11f)), P(0.42f, 0.73f + (i == 2 ? 0.085f : 0), -0.3f + (i == 2 ? 0.055f : i * 0.11f)), 0.052f, 10);
            k.Cyl(brass, P(0.62f, 0.68f, -0.16f), 0.07f, 0.02f, 12); k.Cyl(brass, P(0.62f, 0.7f, -0.16f), 0.01f, 0.34f, 6); k.Tube(brass, P(0.46f, 1.02f, -0.16f), P(0.78f, 1.06f, -0.16f), 0.008f, 5); foreach (int e in new[] { -1, 1 }) { k.Tube(brass, P(0.62f + e * 0.16f, 1.04f + e * 0.02f, -0.16f), P(0.62f + e * 0.16f, 0.86f + e * 0.02f, -0.16f), 0.003f, 4); k.Cyl(brass, P(0.62f + e * 0.16f, 0.85f + e * 0.02f, -0.16f), 0.05f, 0.015f, 12, true, 0.5f, 0.065f); }
            B(dark, 0.88f, 1.24f, 0, 0.3f, -0.2f, 0.18f); B(wood, 0.9f, 1.22f, 0.3f, 0.32f, -0.18f, 0.16f); k.Build(on, "Trade cart", true, true);
        }
    }
}
