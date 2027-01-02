using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// What the inner vault's upgrades do. Bought once, in three steps, and every home you own has them: cash and stock that survive a raid,
    /// dirty cash that washes itself, gold the police can't take, a fence of your own, a door and lasers that buy you time when the stash
    /// lives down here, a case that shrinks at night, and the police on your map.
    public partial class Life
    {
        public int VaultLevel(int k) => Save.strongroom ? Mathf.Clamp(Save.vaultUps[k], 0, 3) : 0;
        int BagsHere => Stock(); float CashFull => Mathf.Clamp01(Save.dirty / new[] { 1f, 500000f, 2000000f, 5000000f }[VaultLevel(VaultUp.Cash)]); float GoldFull => Save.vaultGold / (float)Mathf.Max(1, VaultUp.GoldRoom[VaultLevel(VaultUp.Gold)]); float StockFull => Mathf.Clamp01(Stock() / new[] { 1f, 1000f, 5000f, 10000f }[VaultLevel(VaultUp.Stock)]);
        /// How full the shelves look, in steps: when it changes the room is made again the next time you come in.
        string FullNow { get { string s = ""; foreach (float f in new[] { CashFull, GoldFull, StockFull }) s += Mathf.CeilToInt(f * 6) + "."; foreach (int l in Save.vaultUps) s += l; return s; } }
        static string Usd(long n) => "$" + n.ToString("N0");

        // ---------- Buying ----------

        GameObject VaultUpModel(Transform on, int k, int level)
        {
            var g = new GameObject("Upgrade"); g.transform.SetParent(on, false); g.transform.localRotation = Quaternion.Euler(0, 180, 0); var glow = PocketPet.Town.VaultGlow(0);
            if (k == VaultUp.Door) PocketPet.Town.VaultDoorModel(g.transform, level); else PocketPet.Town.VaultFix(g.transform, k, level, 1, glow); return g;
        }
        static GameObject StrongModel(Transform on) { var p = HomePlan.Strong(); for (int i = 0; i < p.Ups.Length; i++) p.Ups[i] = 2; p.StrongStarter(); for (int i = 0; i < p.Ups.Length; i++) if (VaultUp.All[i].Stands) p.PlaceFix(i); return PocketPet.Town.HomeModel(on, p, false); }

        /// A card with a photo of the real thing on it.
        void ModelCard(Transform parent, float x, float y, float w, float h, string key, Func<Transform, GameObject> model, string title, string sub, string tag, bool on, bool picked, Action click, int level = -1, float pitch = 12)
        {
            var card = Hud.Card(title, parent, picked ? new Color(Hud.Mint.r, Hud.Mint.g, Hud.Mint.b, 0.3f) : new Color(1, 1, 1, on ? 0.1f : 0.05f)); Ui.Place(card.rectTransform, TopLeft, TopLeft, new Vector2(x, -y), new Vector2(w, h)); float ph = h - 126; Photo.Into(card.transform, new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(w - 16, ph), key, new Color(0.1f, 0.12f, 0.17f), model, 205, pitch);
            if (level >= 0) for (int i = 0; i < 3; i++) { var dot = Ui.Panel("Step", card.transform, i < level ? Hud.Gold : new Color(1, 1, 1, 0.22f), false, 2f); dot.raycastTarget = false; Ui.Place(dot.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18 + i * 30, -18), new Vector2(24, 9)); }
            var t = Ui.Label("Title", card.transform, title, 21, Color.white, true); Hud.Fit(t, 12); Ui.Place(t.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 86), new Vector2(w - 14, 28)); var s = Ui.Label("Sub", card.transform, sub, 16, Hud.Muted, false); Hud.Fit(s, 11); Ui.Place(s.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(w - 18, 44));
            var g = Ui.Label("Tag", card.transform, tag, 21, picked ? Hud.Mint : on ? Hud.Gold : Hud.Muted, true); Hud.Fit(g, 12); Ui.Place(g.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 8), new Vector2(w - 14, 28)); card.gameObject.AddComponent<Button>().onClick.AddListener(() => { if (on) { Sfx("ui_click_002", 0.5f); click(); } else if (!picked) Sfx("ui_error_004", 0.4f); });
        }

        /// Every upgrade with a photo of its next step, what that does, and what it costs.
        public void OpenVaultUps()
        {
            if (!Save.strongroom)
            {
                string no = Save.garage < 2 ? "Build the underground vault first" : CanBuy(Save, VaultUp.RoomPrice) ? null : ShortBy(Save, VaultUp.RoomPrice); Hud.OpenModal("Inner vault", new Vector2(900, 640), out var one);
                ModelCard(one, 0, 0, 830, 520, "strongroom", StrongModel, "Your own inner vault", "Dug out behind your vault, under every home you own. Build its rooms yourself, and add cash, gold, a wash room, guards and more", no ?? Usd(VaultUp.RoomPrice), no == null, false, BuyStrongroom, -1, 42); return;
            }
            const float w = 292, h = 318; int n = VaultUp.All.Length; Hud.OpenModal("Inner vault upgrades", new Vector2(4 * (w + 10) + 70, 690), out var body); var page = ScrollArea(body, 0, 0, Mathf.Ceil(n / 4f) * (h + 10));
            for (int i = 0; i < n; i++)
            {
                int k = i, lv = VaultLevel(i); var u = VaultUp.All[i]; bool all = lv >= 3; int next = Mathf.Min(lv + 1, 3), price = all ? 0 : u.Price[lv]; bool can = !all && CanBuy(Save, price);
                ModelCard(page, i % 4 * (w + 10), i / 4 * (h + 10), w, h, "vaultup-" + i + "-" + next, g => VaultUpModel(g, k, next), u.Name + " · " + u.Levels[next - 1], u.Does[next - 1], all ? "All yours ✓" : can ? Usd(price) : ShortBy(Save, price), can, all, () => { Hud.CloseModal(); BuyVaultUp(k); OpenVaultUps(); }, lv);
            }
        }
        public void BuyStrongroom()
        {
            if (Save.strongroom || Save.garage < 2 || !CanBuy(Save, VaultUp.RoomPrice)) return; PayBusiness(VaultUp.RoomPrice, "Inner vault"); Save.strongroom = true; Hud.CloseModal(); Sfx("jingle_skill", 0.7f); Toast("Your inner vault is dug out. The steel door at the front of your vault leads into it, under every home you own."); if (!Shooting) Save.Write();
        }
        public bool BuyVaultUp(int k)
        {
            int lv = VaultLevel(k); if (!Save.strongroom || lv >= 3) return false; var u = VaultUp.All[k]; if (!CanBuy(Save, u.Price[lv])) { Toast(ShortBy(Save, u.Price[lv]), true); return false; }
            PayBusiness(u.Price[lv], u.Name); Save.vaultUps[k] = lv + 1; Sfx("jingle_skill", 0.6f); string where = "";
            if (buildLot != null && buildLot.Deep) { buildPlan.Ups[k] = lv + 1; if (u.Stands && !buildPlan.PlaceFix(k)) where = " There's no free wall for it yet: make room, then put it down from Pieces."; BuildChanged(false); }
            else if (strong?.Look != null) { strong.Plan = ReadStrong(strong); bool on = InStrong; StandHome(strong, strong.Plan); if (u.Stands && !strong.Plan.Fixes.Exists(f => f.k == k && !f.off)) where = " There's no free wall for it here: change the rooms on the board."; if (on && strong.Plan.Fixes.Find(f => f.k == k && !f.off) is BuiltFix f0) StepClear(strong.Plan, f0); }
            Toast(u.Levels[lv] + ": " + u.Does[lv].Substring(0, 1).ToLower() + u.Does[lv].Substring(1) + "." + where); if (!Shooting) Save.Write(); return true;
        }
        /// Something new stands where you stood: a step out in front of it.
        void StepClear(HomePlan p, BuiltFix f) { var r = HomePlan.Foot(f); var q = strong.Look.V.Local(You.transform.position); if (q.x < p.X(r.xMin) - 0.2f || q.x > p.X(r.xMax) + 0.2f || q.y < p.Z(r.yMin) - 0.2f || q.y > p.Z(r.yMax) + 0.2f) return; var c = HomePlan.Before(f).center; You.Place(strong.Look.V.Board(new Vector2(p.X(c.x), p.Z(c.y)), 1), You.transform.eulerAngles.y); }

        // ---------- Using them ----------

        void WireVaultUp(int k, Thing t)
        {
            void Do(string name, Action<Life> what, Func<LifeSave, string> no = null) => t.Add(new Act { Name = name, Minutes = 0, Blocked = no, OnDone = what });
            switch (k)
            {
                case VaultUp.Cash: Do("Count the cash", l => { Sfx("cash_rustle", 0.6f); int keep = VaultUp.KeepCash[l.VaultLevel(k)]; l.Toast(Usd(l.Save.dirty) + " in dirty cash. In a raid " + (l.Save.dirty <= keep ? "all of it is safe." : Usd(keep) + " of it is safe.")); }); break;
                case VaultUp.Wash: Do("Check the machines", l => l.Toast("They wash up to " + Usd(VaultUp.WashDay[l.VaultLevel(k)]) + " every night." + (l.Save.vaultWashed > 0 ? " Last night: " + Usd(l.Save.vaultWashed) + "." : " They start tonight."))); break;
                case VaultUp.Gold: Do("Buy or sell gold", l => l.GoldDial()); break;
                case VaultUp.Fence: Do("Sell from the stash", l => l.FenceDial(), s => s.dealOn ? null : "You have nothing going on the side"); Do("What he pays", l => l.Toast("Stolen things bring " + VaultUp.FencePart[l.VaultLevel(k)] + "% more, wherever you sell them. He takes " + l.FenceLeft + " more bags today.")); break;
                case VaultUp.Stock:
                    Do("Move the stash in here", l => l.MoveStash(true), s => s.stashHome ? "It's already here" : !s.stash ? "Run your own stash house first" : raidSceneStage > 0 ? "Not with SWAT on the way" : null); Do("Move it back to the shed", l => l.MoveStash(false), s => !s.stashHome ? "It's at the shed" : raidSceneStage > 0 ? "Not with SWAT on the way" : null);
                    Do("Count the stock", l => { int keep = VaultUp.KeepBags[l.VaultLevel(k)], n = l.Stock(); l.Toast(n.ToString("N0") + " bags. In a raid " + (n <= keep ? "every one of them is safe." : keep.ToString("N0") + " of them are safe.")); }); break;
                case VaultUp.Security: Do("Look at the cameras", l => l.Toast(l.raidSceneStage == 1 ? "A warrant is signed. SWAT rolls in about " + Mathf.Max(1, (int)(l.raidHitAt - l.Now)) + " minutes." : "All quiet on every camera." + (l.VaultLevel(k) >= 3 ? " Your guards are at their posts." : ""))); break;
                case VaultUp.Records: Do("Feed the fire", l => { Sfx("ui_drop_002", 0.5f); l.Toast("The police case stands at " + Mathf.RoundToInt(l.Save.probe) + " out of 100. It loses " + VaultUp.CaseNight[l.VaultLevel(k)] + " every night."); }); break;
                case VaultUp.Radio: Do("Listen in", l => { int cars = l.patrols.FindAll(p => p.Out).Count + l.cruisers.Count; l.Toast((cars == 0 ? "Nobody's out right now." : cars + (cars == 1 ? " police car is" : " police cars are") + " out right now.") + " They're on your map."); }); Do("Show me on the map", l => l.OpenMap()); break;
            }
            Do("Upgrade", l => l.OpenVaultUps(), s => s.vaultUps[k] >= 3 ? "It's the best there is" : null);
        }

        /// One kilo bars: dirty cash in, dirty cash out, and nobody can seize them.
        static GameObject GoldBars(Transform p, int n) => Prop(p, k => { var gold = Shapes.Mat(Shapes.Hex("#E3A72B"), 0.85f); for (int i = 0; i < n; i++) { int row = i / 5; k.Box(gold, new Vector3((i % 5 - 2) * 0.1f + (row % 2) * 0.03f, 0.025f + row * 0.05f, 0), new Vector3(0.08f, 0.046f, 0.24f), 0, 0.5f, true, true); } });
        void GoldDial()
        {
            int room = VaultUp.GoldRoom[VaultLevel(VaultUp.Gold)], price = VaultUp.GoldPrice(Save.day), back = VaultUp.GoldBack(Save.day), was = VaultUp.GoldPrice(Save.day - 1); var items = new List<RadialDial.Item>();
            foreach (int n0 in new[] { 1, 5, 25 }) { int n = n0; bool fits = Save.vaultGold + n <= room, rich = Save.dirty >= (long)n * price; items.Add(new RadialDial.Item { Label = n == 1 ? "Buy a bar" : "Buy " + n, Tag = Usd((long)n * price), Enabled = fits && rich, Sub = !fits ? "Room for " + (room - Save.vaultGold) + " more. A bigger gold room holds more" : rich ? "Paid in dirty cash. Police can't take gold" : "Needs " + Usd((long)n * price) + " in dirty cash", ModelKey = "goldbars" + n, Model = g => GoldBars(g, n), Pick = () => TradeGold(n) }); }
            foreach (int n0 in new[] { 1, 5, 0 }) { int n = n0 == 0 ? Save.vaultGold : n0; bool have = n > 0 && Save.vaultGold >= n; items.Add(new RadialDial.Item { Label = n0 == 0 ? "Sell it all" : n == 1 ? "Sell a bar" : "Sell " + n, Tag = "+" + Usd((long)n * back), Enabled = have, Sub = have ? "You get dirty cash back" : "You don't have that many", Icon = "money-bag", Tint = Hud.Mint, Pick = () => TradeGold(-n) }); }
            Hud.OpenDial("Gold", items, new RadialDial.Options { Icon = "coin", Text = Save.vaultGold + " of " + room + " bars. Today a kilo costs " + Usd(price) + (price > was ? ", up from " : price < was ? ", down from " : ", the same as ") + Usd(was) + " yesterday.", Confirm = true });
        }
        public bool TradeGold(int n)
        {
            long cost = n > 0 ? (long)n * VaultUp.GoldPrice(Save.day) : (long)n * VaultUp.GoldBack(Save.day); if (n > 0 && (Save.dirty < cost || Save.vaultGold + n > VaultUp.GoldRoom[VaultLevel(VaultUp.Gold)]) || n < 0 && Save.vaultGold < -n || n == 0) return false;
            Save.vaultGold += n; Save.dirty = (int)Math.Min(int.MaxValue, Save.dirty - cost); Sfx(n > 0 ? "metal_hit" : "jingle_money", 0.5f); Toast(n > 0 ? n + (n == 1 ? " bar" : " bars") + " in the gold room for " + Usd(cost) + " in dirty cash." : "+" + Usd(-cost) + " dirty for " + -n + (n == -1 ? " bar." : " bars.")); return true;
        }

        // ---------- The stash at home ----------

        void MoveStash(bool home)
        {
            if (home && (!Save.stash || VaultLevel(VaultUp.Stock) == 0)) return; Save.stashHome = home; Save.raidHome = home ? Under.Key : ""; Sfx("wood_drop", 0.5f); Toast(home ? "Your stash lives down here now. If SWAT comes they come to " + Under.Name + ", and your door, lasers and guards count." : "Your stash is back at the old shed."); if (!Shooting) Save.Write();
        }
        HomePlace RaidHome => HomeOf(Save.raidHome) is HomePlace h && OwnsHome(h) == 1 ? h : Homes[0];
        /// Where SWAT comes: the old shed, or the home your stash moved to.
        Vector3 RaidAt => Save.stashHome && HomeDoor(RaidHome, out var stand, out _) ? stand : VicAt;
        bool AtTheStash => Save.stashHome && (Below || ShopIn != null && ShopIn == homeRoom && homeRoomOf == RaidHome) || ShopIn == null && (You.transform.position - RaidAt).magnitude < 25;
        float RaidSeconds => 60 + (Save.stashHome ? VaultUp.DoorTime[VaultLevel(VaultUp.Door)] + (VaultLevel(VaultUp.Security) >= 2 ? 20 : 0) : 0);

        /// What a raid takes: everything past what your cash room and stock room hide. The dearest bags are hidden first.
        (int bags, int cash) Seize(int carried)
        {
            int lv = VaultLevel(VaultUp.Stock), left = lv > 0 ? VaultUp.KeepBags[lv] : 0, took = 0; for (int g = Save.dealStock.Length - 1; g >= 0; g--) { int keep = Mathf.Min(left, Save.dealStock[g]); left -= keep; took += Save.dealStock[g] - keep; Save.dealStock[g] = keep; }
            int safe = Mathf.Max(carried, Mathf.Min(Save.dirty, VaultUp.KeepCash[VaultLevel(VaultUp.Cash)])), cash = Mathf.Max(0, Save.dirty - safe); Save.dirty = safe; return (took, cash);
        }
        string SavedLine => (VaultLevel(VaultUp.Stock) > 0 && Stock() > 0 ? " " + Stock().ToString("N0") + " bags stayed hidden in your stock room." : "") + (VaultLevel(VaultUp.Cash) > 0 && Save.dirty > 0 ? " " + Usd(Save.dirty) + " stayed safe in your cash room." : "");

        // SWAT at your own front door: they wait outside until you come up.
        bool swatWaits; class StashGuard { public Avatar Body; public GameObject Held; public float Next; public int Side; } readonly List<StashGuard> vaultGuards = new List<StashGuard>(); float guardsUntil;
        void SwatAt(Vector3 at)
        {
            for (int i = 0; i < 4; i++) { var spot = at + Quaternion.Euler(0, i * 90 + 30, 0) * Vector3.forward * 11; for (int s = 0; s < 8 && !Town.Walkable(spot); s++) spot = at + Quaternion.Euler(0, i * 90 + s * 40, 0) * Vector3.forward * (9 + s); if (!Town.Walkable(spot)) continue; var f = SpawnFoe(1, spot, 6, 90, false); f.Armor = 40; }
        }
        void CallGuards(Vector3 at)
        {
            SendGuardsHome(); if (VaultLevel(VaultUp.Security) < 3) return; guardsUntil = Time.time + 150;
            for (int i = 0; i < 2; i++)
            {
                var b = Avatar.Spawn(Town.transform, i == 0 ? "Casual_Male" : "Casual3_Female", 2 + i * 2, 1 + i * 2, 111, 111, i == 0 ? "Marcus" : "Dana", -1, 1, 1); var p = at + Quaternion.Euler(0, i * 180 + 90, 0) * Vector3.forward * 1.8f; if (!Town.Walkable(p)) p = at; b.transform.position = Flat(p); Vests.Wear(b, 2); b.Play("idle", false, true);
                var g = new StashGuard { Body = b, Side = i == 0 ? 1 : -1, Next = Time.time + 1 + i * 0.4f, Held = Arms.Make(Town.transform, i == 0 ? 6 : 5) }; var h = g.Held.AddComponent<GunHold>(); h.Hand = b.Hand; h.Owner = b.transform; vaultGuards.Add(g);
            }
            NpcLine(vaultGuards[0].Body, "We're right behind you.", 2.5f);
        }
        void SendGuardsHome() { foreach (var g in vaultGuards) { if (g.Held != null) Destroy(g.Held); if (g.Body != null) Destroy(g.Body.gameObject); } vaultGuards.Clear(); }
        void VaultUpsTick(float dt)
        {
            if (swatWaits) { if (Save.wanted == 0) swatWaits = false; else if (ShopIn == null && !Below && !garageRide && !InTower && Town != null) { swatWaits = false; var me = Flat(You.transform.position); if (Flat(RaidAt - me).magnitude < 70) { SwatAt(me); CallGuards(me); Toast("SWAT has the house surrounded. Get out of there.", true); } } }
            if (vaultGuards.Count == 0) return; var you = Flat(MePos); if (ShopIn != null || Save.wanted == 0 || Time.time > guardsUntil || vaultGuards.Exists(g => g.Body == null) || Flat(vaultGuards[0].Body.transform.position - you).magnitude > 80) { SendGuardsHome(); return; }
            foreach (var g in vaultGuards)
            {
                var p = g.Body.transform.position; Foe aim = null; float near = 32; foreach (var f in foes) { if (!f.Active || f.Team != 1) continue; float d = Flat(f.Pos - p).magnitude; if (d < near && Clear(p, f.Pos)) { near = d; aim = f; } }
                var post = you + Quaternion.Euler(0, You.transform.eulerAngles.y + g.Side * 110, 0) * Vector3.forward * 2.6f; var to = Flat(post - p); bool walk = to.magnitude > (aim != null ? 5 : 1.2f);
                if (walk) { var step = to.normalized * Mathf.Min(to.magnitude, 4.6f * dt); if (Town.StepOk(p, p + step)) g.Body.transform.position = p + step; else if (Town.StepOk(p, p + new Vector3(step.x, 0, 0))) g.Body.transform.position = p + new Vector3(step.x, 0, 0); else if (Town.StepOk(p, p + new Vector3(0, 0, step.z))) g.Body.transform.position = p + new Vector3(0, 0, step.z); }
                var face = aim != null ? Flat(aim.Pos - p) : walk ? to : You.transform.forward; g.Body.transform.rotation = Quaternion.Slerp(g.Body.transform.rotation, Quaternion.LookRotation(face + Vector3.forward * 1e-4f), dt * 9); g.Body.Play(walk ? "run" : "idle", false, true);
                if (aim == null || Time.time < g.Next) continue; g.Next = Time.time + UnityEngine.Random.Range(0.45f, 0.95f); var gun = Arms.Guns[g.Side > 0 ? 6 : 5]; Vector3 from = p + Vector3.up * 1.4f + face.normalized * 0.5f, end = aim.Pos + Vector3.up * 1.1f; bool hit = UnityEngine.Random.value < Mathf.Clamp(0.6f - near / 70f, 0.15f, 0.55f); if (!hit) end += UnityEngine.Random.insideUnitSphere * 0.9f; Shot(from, end, gun, true); if (hit) HitFoe(aim, gun.Damage * 0.8f, end); else Spark(end, false);
            }
        }

        // ---------- Every night ----------

        void VaultNewDay()
        {
            int w = Mathf.Min(Save.dirty, VaultUp.WashDay[VaultLevel(VaultUp.Wash)]); Save.vaultWashed = w; if (w <= 0) return; Save.dirty -= w; Save.money += w; Save.laundered += w; Toast("Your wash room cleaned " + Usd(w) + " overnight.");
        }

        /// The radio: who's out there, on your map.
        void PoliceOnMap(List<MapPlace> list)
        {
            int lv = VaultLevel(VaultUp.Radio); if (lv == 0) return; void Dot(Vector3 p, string name) => list.Add(new MapPlace { At = new Vector2(p.x, p.z), Go = p, Color = new Color(0.35f, 0.6f, 1), Name = name, Cat = "Now" });
            foreach (var p in patrols) if (p.Out && p.Car != null) Dot(p.Car.transform.position, "Patrol car"); foreach (var c in cruisers) if (c.Car != null) Dot(c.Car.transform.position, c.Swat ? "SWAT van" : "Police car"); if (lv >= 2 && roadblock != null && roadblock.Root != null) Dot(roadblock.Solid.center is Vector2 q ? new Vector3(q.x, 0, q.y) : default, "Roadblock"); if (lv >= 3 && heli != null) Dot(heli.position, "Police helicopter");
        }
    }
}
