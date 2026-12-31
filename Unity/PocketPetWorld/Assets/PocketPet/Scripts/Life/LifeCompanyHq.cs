using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Dry Lake, and it's yours. Your badge on the gate, the world on the table in the briefing tent, your trucks in a row and a
    /// place for the next one, your helicopters behind them, people on the range, people on cots, people at the gate who want a job.
    /// Everything is where you'd look for it, and you walk up to it.
    public partial class Life
    {
        internal bool AtHq => lakeOn && lakeDay == LakeHome;
        Transform opsSet; internal OpsTable Ops; string hqSpot = ""; float hqShotAt; int hqPop; string hqNews;
        internal const float OpsScale = 0.5f;
        internal Vector3 OpsAt => K(34, 14) + Vector3.up * 0.88f;
        internal Vector3 OnOps(Vector2 at) => OpsAt + new Vector3((at.x - 180) / 150, 0.05f, (at.y - 180) / 150) * OpsScale;

        void GoToHq()
        {
            if (contractBusy || Deployed) return; if (AtWork || ShopIn != null || InCar || InTower || InFight || Underground || Abroad.Here != null || Save.wanted > 0) { Toast("Finish up here first. The plane leaves from outside.", true); return; }
            hqNews = CompanyCatchUp(); StartCoroutine(FlyToLake(LakeHome));
        }
        /// From wherever you've been working, behind the curtain.
        IEnumerator BackToHq(string says = null) { if (!CompanyOpen) { yield return BackToPost("gate"); yield break; } onBid = null; hqNews = says; yield return FlyToLake(LakeHome, true); }

        void HqDay()
        {
            lakeNoGun = true; gunOut = firing = false; Save.hp = Mathf.Max(Save.hp, 65); LakeStand(60, 20, 0); hqSpot = "?"; hqShotAt = Time.time + 3; hqPop = 0; HqPeople(); HqThings(); objectiveText = CompanyTitle; ShowObjective(); if (objBeacon != null) objBeacon.SetActive(false);
            foreach (var (x, z, host, slide) in RangePops) if (!host) AddPop(x, z, false, 0, slide); if (!string.IsNullOrEmpty(hqNews)) { var s = hqNews; hqNews = null; StartCoroutine(HqTells(s)); }
        }
        IEnumerator HqTells(string s) { yield return new WaitForSeconds(1.6f); if (AtHq && !Hud.Busy) Hud.OpenDial("Since you were gone", new List<RadialDial.Item> { new RadialDial.Item { Label = "All right", Icon = "check-mark-button", Pick = () => { } } }, new RadialDial.Options { Icon = "clipboard", MustPick = true, Text = s }); }

        // ---------- What stands there ----------

        void HqThings()
        {
            if (opsSet != null) Destroy(opsSet.gameObject); opsSet = new GameObject("Yours").transform; opsSet.SetParent(lakeLoose, false); opsSet.position = Vector3.zero;
            Town.Sign(K(68, 0.35f) + Vector3.up * 4.7f, 0, CompanyTitle, "#1F2A24", 7.4f, 1.3f, opsSet); Crest(K(73.1f, 0.3f) + Vector3.up * 4.7f, 0, 1.5f); Town.Sign(K(34, 18.3f) + Vector3.up * 3.2f, 0, "Operations", "#1F2A24", 2.6f, 0.5f, opsSet);
            var m = WarProps.Put("worldmodel", opsSet); m.position = OpsAt; m.localScale = Vector3.one * OpsScale; HqPins();
            for (int i = 0; i < TrucksIn; i++) { var t = new GameObject("Truck").transform; t.SetParent(opsSet, false); t.SetPositionAndRotation(TruckBay(i), Quaternion.identity); WarProps.Put("guntruck", t); for (int k = 0; k < 4; k++) { var w = WarProps.Put("truckwheel", t); w.localPosition = new Vector3(k % 2 == 0 ? 1.12f : -1.12f, 0.57f, k < 2 ? 1.9f : -1.85f); w.localRotation = Quaternion.Euler(0, k % 2 == 1 ? 180 : 0, 0); } HqBlock(TruckBay(i), 1.3f, 2.9f); Crest(TruckBay(i) + new Vector3(0, 1.42f, 2.86f), 0, 0.42f, t); }
            for (int i = 0; i < KitesIn; i++) { var t = new GameObject("Helicopter").transform; t.SetParent(opsSet, false); t.position = HeliBay(i) + Vector3.up * 1.52f; var h = Skylark.Dress(t, "bl-kite"); if (h != null) h.localPosition = new Vector3(0, -1.5f, 0); HqBlock(HeliBay(i), 1.5f, 5); }
        }
        Vector3 TruckBay(int i) => K(88 + i * 5.4f, 13);
        Vector3 HeliBay(int i) => K(114 + i * 13, 14);
        void HqBlock(Vector3 at, float w, float l) { for (float x = -w; x <= w; x += 0.5f) for (float z = -l; z <= l; z += 0.5f) { var c = HouseGrid.ToCell(at + new Vector3(x, 0, z)); if (hqCells.Add(c)) karsa.Grid.Block(c); } }
        readonly HashSet<Vector2Int> hqCells = new HashSet<Vector2Int>();
        void Crest(Vector3 at, float yaw, float size, Transform on = null)
        {
            var art = ActIcons.Art(CompanyCrests[Save.companyCrest % CompanyCrests.Length]); if (art == null) return; var r = new GameObject("Crest").AddComponent<SpriteRenderer>(); r.sprite = art; r.transform.SetParent(on != null ? on : opsSet, false); r.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw + 180, 0)); r.transform.localScale = Vector3.one * (size / Mathf.Max(0.01f, art.bounds.size.x));
        }
        /// A flag for everything there's to win, a green one for what you've won.
        internal void HqPins()
        {
            foreach (Transform t in opsSet) if (t.name == "Pin") Destroy(t.gameObject); foreach (var b in Save.companyBids) { var t = WarProps.Put(b.won ? "flagours" : "flagjob", opsSet); t.name = "Pin"; t.position = OnOps(BidSpot(b)); t.localScale = Vector3.one * 0.8f; t.rotation = Quaternion.Euler(0, 20, 0); }
            foreach (var c in Save.companyTeams) { var t = WarProps.Put("flagours", opsSet); t.name = "Pin"; t.position = OnOps(BidAt[c.bid.zone] + new Vector2(-9, -9)); t.localScale = Vector3.one * 0.6f; }
        }
        /// Two in one place stand next to each other.
        internal Vector2 BidSpot(CompanyBid b) { int n = 0; foreach (var o in Save.companyBids) { if (o == b) break; if (o.zone == b.zone) n++; } return BidAt[b.zone] + new Vector2(n * 34, n * -14); }

        void OpsGone() { hqCells.Clear(); opsSet = null; }

        // ---------- Who's there ----------

        static readonly (float x, float z, float yaw)[] HqSpots = { (42, 23, 200), (45.4f, 24.6f, 230), (85, 20, 90), (52, 23.4f, 170), (30, 24, 150), (76, 24, 250), (86, 25, 200), (39, 27, 190) };
        void HqPeople()
        {
            SquadBackHq(); FolkGone(); Post4(0, 40.6f, 20.6f, 250); Post4(1, 29.2f, 32.6f, 0); Post4(2, 84.6f, 17, 80); Post4(3, 20.6f, 31.6f, 0); int spot = 0; for (int i = 4; i < squad.Count && i < lakePosts.Length; i++) { var s = HqSpots[spot++]; Post(i, s.x, s.z, s.yaw); } int cot = 0, stone = 0;
            foreach (var h in Save.hands)
            {
                var f = SquadFaces[h.who]; int who = h.who; if (h.lost) { var t = WarProps.Put("fallen", lakeLoose); var at = K(77 + stone % 4 * 1.3f, 9 - stone / 4 * 1.4f); stone++; t.SetPositionAndRotation(at, Quaternion.identity); atPost.Add(new PostBody { Who = who, Icon = "candle", Says = () => f.Name, Do = () => Remember(who) }); stones.Add((at, who)); continue; }
                if (h.left || h.away > Save.tourDay || squadWho.Contains(who)) continue;
                if (h.back > Save.tourDay) { if (cot > 7) continue; var b = HqOne(who, K(22 + (cot % 2 == 0 ? -2.45f : 2.45f), 8.9f + cot / 2 * 2.6f - 0.92f) + Vector3.up * 0.62f, 180); cot++; b.Body.localRotation = Quaternion.Euler(-90, 0, 0); b.AutoLook = false; atPost.Add(new PostBody { B = b, Who = who, Lies = true, Icon = "red-heart", Says = () => "Sit with " + f.Name, Do = () => Visit(who, b) }); continue; }
                if (spot < HqSpots.Length) { var s = HqSpots[spot++]; var b = HqOne(who, K(s.x, s.z), s.yaw); atPost.Add(new PostBody { B = b, Who = who, Icon = "speech-balloon", Says = () => "Talk to " + f.Name, Do = () => TalkTo(who, b) }); }
            }
            Askers(); for (int i = 0; i < 2; i++) { int who = Save.asking[i]; if (who < 0) continue; var f = SquadFaces[who]; var b = HqOne(who, K(65.6f + i * 5, 10.5f - i), i == 0 ? 60 : 300); atPost.Add(new PostBody { B = b, Who = who, Icon = "handshake", Says = () => f.Name + " wants a job", Do = () => Interview(who, b) }); }
        }
        Avatar HqOne(int who, Vector3 at, float yaw) { var f = SquadFaces[who]; var b = Avatar.Spawn(karsa.transform, f.Model, f.Skin, f.Hair, ContractTop[who % lakePosts.Length], ContractPants[who % lakePosts.Length], f.Name, -1, 1, 2); b.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); b.Play("idle", true, true); tourFolk.Add(b); return b; }
        void Post4(int i, float x, float z, float yaw) { if (i < squad.Count) Post(i, x, z, yaw); }
        void SquadBackHq() { var go = HandsOut; bool same = squad.Count == go.Count; for (int i = 0; same && i < go.Count; i++) same = squadWho.Count > i && go[i].who == squadWho[i]; if (!same) SpawnSquad(); foreach (var a in squad) { a.Hp = 100; a.Aboard = false; } }

        // ---------- What you can do ----------

        void HqTick(float dt)
        {
            HqRange(); if (tourBusy || Hud.Busy) { jobButtonUp = false; ShowScoreButton(null); return; } var me = You.transform.position; string spot = "", says = CompanyTitle + (CorvusGone ? "" : "   Corvus " + Save.corvusShare + "%"), icon = null; float near = 99; System.Action act = null; float hold = 0;
            void At(Vector3 p, float reach, string key, string text, string art, System.Action does, float held, ref float n) { float r = Flat(p - me).magnitude; if (r > reach || r >= n) return; n = r; spot = key; says = text; icon = art; act = does; hold = held; }
            At(K(34, 14), 2.9f, "table", "The ops table", "world-map", OpenOps, 0, ref near); At(K(12, 12.5f), 3.4f, "bunk", "Sleep until morning", "bed", () => StartCoroutine(HqSleep()), 0, ref near); At(K(46, 21), 1.9f, "bench", "The gun bench", "wrench", () => OpenGunBench(new List<int> { issuedGun }, issuedGun), 0, ref near); At(K(68, 5), 3.2f, "home", "The plane home", "airplane", LeaveKarsa, 0, ref near);
            int n1 = TrucksIn, n2 = KitesIn; if (Save.companyTrucks < TrucksMost) At(TruckBay(n1) + Vector3.forward * 1.5f, 3, "truck", CanBuy(Save, GunTruckPrice) ? "Hold to buy a gun truck   $" + GunTruckPrice.ToString("N0") : "A gun truck   $" + GunTruckPrice.ToString("N0"), "delivery-truck", BuyTruck, 1.4f, ref near); if (Save.companyKites < HelisMost) At(HeliBay(n2), 4.5f, "heli", CanBuy(Save, HeliPrice) ? "Hold to buy a helicopter   $" + HeliPrice.ToString("N0") : "A helicopter   $" + HeliPrice.ToString("N0"), "helicopter", BuyHeli, 1.8f, ref near);
            var was = act; PostPeople(dt, me, ref near, ref spot, ref says, ref icon, ref act); if (act != was) hold = 0; jobButtonUp = false; if (act == null) ShowScoreButton(null); else if (hold > 0) { if (HoldFor(dt, hold, icon, null)) act(); } else JobButton(icon, act); if (spot != hqSpot) { hqSpot = spot; objectiveText = says; ShowObjective(); }
            foreach (var a in squad) if (a.Active && Flat(a.Pos - me).magnitude < 4) { var face = Flat(me - a.Pos); if (face.sqrMagnitude > 0.2f && lakePosts[squad.IndexOf(a) % lakePosts.Length] is (Vector3 at, float _) p && Flat(p.at - a.Pos).magnitude < 0.4f && squad.IndexOf(a) % 2 == 0) lakePosts[squad.IndexOf(a) % lakePosts.Length] = (p.at, Quaternion.LookRotation(face).eulerAngles.y); }
        }

        void BuyTruck() { if (!CanBuy(Save, GunTruckPrice)) { Toast("A gun truck is $" + GunTruckPrice.ToString("N0") + ".", true); return; } Spend(GunTruckPrice, "A gun truck"); Save.companyTrucks++; Bought("Dalton", "It's got four wheels and somebody else's gum in it. Perfect."); }
        void BuyHeli() { if (!CanBuy(Save, HeliPrice)) { Toast("A helicopter is $" + HeliPrice.ToString("N0") + ".", true); return; } Spend(HeliPrice, "A helicopter"); Save.companyKites++; Bought("Boone", "We have a HELICOPTER. We. Have. A helicopter."); }
        void Bought(string who, string line) { Sfx("jingle_skill", 0.7f); Haptics.Hit(0.5f); HqThings(); hqSpot = "?"; var a = squad.Find(s => s.Name == who) ?? (squad.Count > 0 ? squad[0] : null); if (a != null) Radio(a.Name, line, 3.4f); if (!Shooting) Save.Write(); You.transform.position = Flat(You.transform.position); if (!karsa.Grid.Stand(You.transform.position, 0.3f)) You.Place(You.transform.position + Vector3.forward * 4.5f, 180); }

        /// Whoever's on the range is practising.
        void HqRange()
        {
            if (Time.time < hqShotAt) return; hqShotAt = Time.time + Random.Range(1.4f, 3.4f); if (contractBusy || pops.Count == 0) return;
            if (hqPop++ % 3 == 0) { var p = pops[Random.Range(0, pops.Count)]; if (!p.Want) Raise(p, 5); return; } int i = Random.value < 0.5f ? 1 : 3; if (i >= squad.Count || squad[i].Body == null || Flat(squad[i].Pos - K(i == 1 ? 29.2f : 20.6f, 32)).magnitude > 2) return; var up = pops.FindAll(q => q.Want && q.Up > 0.8f); if (up.Count == 0) return;
            var t = up[Random.Range(0, up.Count)]; var a = squad[i]; bool hit = Random.value < 0.55f * a.Aim; var end = t.At + Vector3.up * 1.2f + (hit ? Vector3.zero : new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(-0.6f, 0.7f), 0)); a.Body.transform.rotation = Quaternion.LookRotation(Flat(t.At - a.Pos)); lakePosts[i] = (lakePosts[i]?.at ?? a.Pos, a.Body.transform.eulerAngles.y); Shot(a.Pos + Vector3.up * 1.45f + a.Body.transform.forward * 0.6f, end, Arms.Guns[a.Gun], false); if (hit) { t.Want = false; t.Done = true; Sfx("impactPlate_light_000", 0.2f); }
        }

        IEnumerator HqSleep()
        {
            if (contractBusy) yield break; tourBusy = contractBusy = true; ShowScoreButton(null); You.ResetAll(); yield return Curtain(1, 0.7f); Save.tourDay++; string back = HandsMorning(), s = CompanyCatchUp(); if (back != null) s = back + (s == "" ? "" : "\n\n" + s); Save.hp = 100; Save.needs[(int)Need.Energy] = 100; HqPeople(); HqThings(); You.Place(K(12, 20.5f), 0); DeployCamera(0); Rig.ShoulderFrom(0); if (!Shooting) Save.Write(); yield return null; yield return null; yield return Curtain(0, 0.8f); tourBusy = contractBusy = false; hqSpot = "?"; if (s != "") StartCoroutine(HqTells(s)); else Hud.Say("Day " + (Save.tourDay - Save.company + 2) + " of " + CompanyTitle, Hud.Gold, 2.4f);
        }

        // ---------- The table ----------

        void OpenOps() { if (Ops != null || !AtHq) return; var root = Hud.OpenOverlay("Operations"); Ops = root.gameObject.AddComponent<OpsTable>(); Ops.Open(this); }
        internal void OpsCamera(bool on)
        {
            if (on) { armyScript = true; You.ResetAll(); ShowPlayer(false); Rig.Mode = CameraRig.View.Scope; return; } armyScript = false; ShowPlayer(true); if (!AtHq) return; float yaw = Quaternion.LookRotation(Flat(OpsAt - You.transform.position) + Vector3.forward * 1e-3f).eulerAngles.y; DeployCamera(yaw); Rig.ShoulderFrom(yaw);
        }
        /// People and trucks left with it: behind a blink, they aren't there.
        internal void TeamLeaves() { StartCoroutine(TeamDrives()); }
        IEnumerator TeamDrives() { tourBusy = true; yield return Curtain(1, 0.4f); HqPeople(); HqThings(); yield return null; yield return null; yield return Curtain(0, 0.5f); tourBusy = false; hqSpot = "?"; Hud.Say("They're on their way", Hud.Mint, 2); }
    }
}
