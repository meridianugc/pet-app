using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Dealer game, part 3: big jobs. A tip comes in about a rival crew's armored van moving a
    /// load across town: chase it down, run it off the road, fight the guards and take the
    /// crates. And when the police finally raid your stash house, it's a 60-second scene you
    /// play: stuff product in the floor safe, flush it, grab the cash, and get out the back
    /// before SWAT breaches. All in-game fiction.
    public partial class Life
    {
        // ---------- Hijack a rival shipment ----------

        static readonly (string crew, string color, int guards, float hp)[] Convoys =
        {
            ("Vipers", "#7A2A2A", 2, 55),
            ("Night Owls", "#5A4A2A", 3, 65),
            ("Iron Jacks", "#2E3440", 4, 80),
        };

        Car van;
        int vanCrew = -1, vanGood, vanQty, vanFrom, vanTo;
        float vanS, vanLen, vanUntil, vanTipClock;
        bool vanStopped;
        Vector3 vanA, vanB;
        Thing vanCrates;
        readonly List<Foe> vanGuards = new List<Foe>();

        bool HeistOn => van != null;

        void HeistNewDay()
        {
            if (!Save.dealOn || DealRank < 2 || HeistOn || PartnerAround || Shooting) return;
            if (UnityEngine.Random.value < 0.45f) Save.heistTipDay = Save.day;
        }

        /// Runs every frame: a tip goes out some time on a tip day, and the van drives its route.
        void HeistTick()
        {
            if (!Save.dealOn) { if (HeistOn) EndHeist(null); return; }
            if (!HeistOn)
            {
                if (Save.heistTipDay != Save.day || Shooting || PartnerAround || InRaid) return;
                vanTipClock += Time.deltaTime;
                if (vanTipClock < 60) return;
                vanTipClock = 0;
                Save.heistTipDay = -1;
                StartHeist(UnityEngine.Random.Range(0, Convoys.Length), You.transform.position);
                return;
            }
            if (Time.time > vanUntil && !vanStopped) { EndHeist("The " + Convoys[vanCrew].crew + " van made its drop. The load is gone."); return; }
            if (!vanStopped) DriveVan(Time.deltaTime);
            Dash.SetTarget(van.transform.position, Shapes.Hex("#FF6B6B"));
            if (vanStopped && vanCrates != null)
            {
                bool guarded = vanGuards.Exists(g => g.Active);
                vanCrates.gameObject.SetActive(true);
                if (!guarded && Time.time > vanUntil + 240) EndHeist("You left the crates. Somebody else took them.");
            }
        }

        void StartHeist(int crew, Vector3 near)
        {
            // Start a few blocks from you so there's a chase, not a teleport.
            Town.Node start = null; float best = float.MaxValue;
            foreach (var n in Town.Nodes)
            {
                float d = Mathf.Abs((n.P - near).magnitude - 140);
                if (d < best && n.Links.Count > 0) { best = d; start = n; }
            }
            if (start == null) return;
            vanCrew = crew;
            vanGood = UnityEngine.Random.Range(3, Crystal + 1);
            vanQty = new[] { 40, 80, 150 }[crew] * (vanGood >= Crystal ? 1 : 2);
            var spec = new Car.Model { Brand = "", Name = "Armored van", Kit = "van", TopSpeed = 14, Paint = Convoys[crew].color };
            vanFrom = start.Index; vanTo = start.Links[UnityEngine.Random.Range(0, start.Links.Count)];
            StartLeg();
            van = Car.Spawn(Town.transform, spec, vanA, Quaternion.LookRotation(vanB - vanA + Vector3.forward * 1e-4f).eulerAngles.y, "van", 2.3f);
            van.Ai = true;
            // Steel plates on the sides so it reads as armored.
            foreach (var x in new[] { -0.96f, 0.96f })
                Shapes.Box(van.transform, new Vector3(x, 1.05f, -0.4f), new Vector3(0.05f, 0.9f, 2.6f), Shapes.Mat(Shapes.Hex("#5B6270"), 0.6f), "Armor plate");
            vanStopped = false;
            vanUntil = Time.time + 300;
            vanGuards.Clear();
            Buzz();
            Notify("heist" + Save.day, "Street tip", "\"The " + Convoys[crew].crew + " are moving " + vanQty + " " + Goods[vanGood].name.ToLower() + " in an armored van right now. " + Convoys[crew].guards + " guards. Run it off the road and the load is yours.\"", "Chase it", () => SetWaypoint(van.transform.position, "Armored van"), 8, () => HeistOn && !vanStopped);
        }

        void StartLeg()
        {
            var a = Town.Nodes[vanFrom].P; var b = Town.Nodes[vanTo].P;
            var dir = (b - a); dir.y = 0;
            var right = Vector3.Cross(Vector3.up, dir.normalized);
            vanA = a + right * 2.2f; vanB = b + right * 2.2f;
            vanA.y = 0; vanB.y = 0;
            vanLen = Mathf.Max(0.1f, (vanB - vanA).magnitude);
            vanS = 0;
        }

        void DriveVan(float dt)
        {
            // Speeds up when you're on its tail.
            bool chased = InCar && MyCar != null && (MyCar.transform.position - van.transform.position).magnitude < 40;
            vanS += (chased ? 13f : 9f) * dt;
            if (vanS >= vanLen)
            {
                var n = Town.Nodes[vanTo];
                var options = new List<int>(n.Links);
                if (options.Count > 1) options.Remove(vanFrom);
                vanFrom = vanTo; vanTo = options[UnityEngine.Random.Range(0, options.Count)];
                StartLeg();
            }
            var p = Vector3.Lerp(vanA, vanB, vanS / vanLen);
            var dir = vanB - vanA;
            van.transform.SetPositionAndRotation(p, Quaternion.Slerp(van.transform.rotation, Quaternion.LookRotation(dir + Vector3.forward * 1e-4f), dt * 6));
        }

        /// The dash button while you're on the van's tail.
        bool HeistAction(out string text, out Action act)
        {
            text = null; act = null;
            if (!HeistOn || vanStopped || MyCar == null) return false;
            float d = (MyCar.transform.position - van.transform.position).magnitude;
            if (d > 11) return false;
            text = "Run them off the road";
            act = RamVan;
            return true;
        }

        void RamVan()
        {
            if (!HeistOn || vanStopped) return;
            vanStopped = true;
            Sfx("ui_error_004", 0.6f);
            Buzz();
            // The van slews sideways and stops dead.
            var side = Vector3.Cross(Vector3.up, van.transform.forward);
            van.transform.position += side * 2.2f;
            van.transform.rotation *= Quaternion.Euler(0, 28, 0);
            Hud.Say("They're getting out. Guns up!", Hud.Coral, 3);
            var c = Convoys[vanCrew];
            for (int i = 0; i < c.guards; i++)
            {
                var spot = van.transform.position + van.transform.rotation * new Vector3(i % 2 == 0 ? -2.4f : 2.4f, 0, -1.5f + i * 1.1f);
                if (!Town.Walkable(spot)) spot = van.transform.position + van.transform.rotation * new Vector3(0, 0, -3.5f - i);
                var g = SpawnFoe(0, spot, vanCrew == 2 ? 6 : 5, c.hp, true);
                if (vanCrew == 2) g.Armor = 30;
                vanGuards.Add(g);
            }
            if (!CanFight) Toast("You don't have a gun. Get one at Maple Outfitters, or back off.", true);
            Save.wanted = Mathf.Max(Save.wanted, 0);
            // The crates on the back, once the guards are down.
            var crates = new GameObject("Van crates");
            crates.transform.SetParent(van.transform, false);
            crates.transform.localPosition = new Vector3(0, 0, -3.2f);
            var wood = Shapes.Mat(Shapes.Hex("#8A6A45"), 0.2f);
            foreach (var (x, y) in new[] { (-0.35f, 0.25f), (0.35f, 0.25f), (0, 0.75f) })
                Shapes.RoundedBox(crates.transform, new Vector3(x, y, 0), new Vector3(0.6f, 0.5f, 0.5f), wood, "Crate", false, 0.03f);
            var col = crates.AddComponent<BoxCollider>(); col.center = new Vector3(0, 0.6f, 0); col.size = new Vector3(1.6f, 1.2f, 1f);
            vanCrates = crates.AddComponent<Thing>();
            vanCrates.Id = "vancrates"; vanCrates.Title = Convoys[vanCrew].crew + " load";
            vanCrates.Stand = crates.transform.position + van.transform.rotation * new Vector3(0, 0, -1.1f); vanCrates.Face = van.transform.eulerAngles.y;
            vanCrates.Add(new Act { Name = "Grab the load · " + vanQty + " " + Goods[vanGood].name.ToLower(), Minutes = 8, Anim = "pickup", Loop = false, Line = "Into the trunk. Go, go.", Blocked = s => vanGuards.Exists(g => g.Active) ? "Deal with the guards first" : null, OnDone = l => l.TakeLoad() });
            vanUntil = Time.time;
        }

        void TakeLoad()
        {
            if (!HeistOn) return;
            Save.dealStock[vanGood] += vanQty;
            AddQuality(vanGood, vanQty, 3);
            Save.heat = Mathf.Min(100, Save.heat + 12);
            Save.heists++;
            Sfx("jingle_money", 0.7f);
            string crew = Convoys[vanCrew].crew;
            EndHeist(null);
            Toast("+" + vanQty + " " + Goods[vanGood].name.ToLower() + " from the " + crew + ". They'll know it was you.");
            if (!Shooting) Save.Write();
        }

        void EndHeist(string why)
        {
            if (why != null) Toast(why, true);
            if (van != null) Destroy(van.gameObject);
            van = null; vanCrates = null; vanStopped = false;
            foreach (var g in vanGuards) if (g.Active) g.Leaving = true;
            vanGuards.Clear();
            Dash.SetTarget(null, Color.white);
        }

        // ---------- The stash house raid, played ----------

        int raidSceneStage;              // 0 none, 1 warrant signed (SWAT on the way), 2 the 60 seconds, 3 breach
        float raidClock, raidClockMax = 60;
        long raidHitAt;
        int raidSavedBags, raidFlushed, raidCash;
        RectTransform raidTimer;
        Text raidTimerText;
        Image raidTimerBar;

        /// Called instead of the old instant raid: the warrant is signed and you have a little
        /// game time to get to the stash house, or lose everything there.
        void RaidWarning()
        {
            if (raidSceneStage > 0) return;
            raidSceneStage = 1;
            int ahead = VaultLevel(VaultUp.Security) >= 1 ? 150 : 90; raidHitAt = Now + ahead;   // an hour and a half of game time; cameras at home see it coming an hour sooner
            raidSavedBags = 0; raidFlushed = 0; raidCash = 0;
            Buzz();
            Sfx("ui_error_004", 0.8f);
            Notify("swat" + Save.day, "Police scanner", "\"Judge signed the warrant. Tactical team rolls on " + (Save.stashHome ? RaidHome.Name : "the stash house") + " in " + (ahead > 90 ? "two and a half hours" : "ninety minutes") + ".\" Get there first and save what you can.", "Take me there", () => SetWaypoint(RaidAt, Save.stashHome ? RaidHome.Name : "Stash house"), 10, () => raidSceneStage == 1);
        }

        void RaidSceneTick()
        {
            if (raidSceneStage == 0) return;
            if (raidSceneStage == 1)
            {
                bool there = AtTheStash;
                if (there) BeginRaidScene();
                else if (Now >= raidHitAt) { raidSceneStage = 0; Raid(); }
                return;
            }
            if (raidSceneStage == 2)
            {
                raidClock -= Time.deltaTime;
                if (raidTimerText != null) raidTimerText.text = "SWAT  " + Mathf.CeilToInt(Mathf.Max(0, raidClock)) + "s";
                if (raidTimerBar != null) raidTimerBar.rectTransform.sizeDelta = new Vector2(300 * Mathf.Clamp01(raidClock / raidClockMax), 10);
                if (raidClock <= 0) Breach();
            }
        }

        void BeginRaidScene()
        {
            raidSceneStage = 2;
            raidClock = raidClockMax = RaidSeconds;
            Sfx("ui_error_004", 0.9f);
            Hud.Say(raidClockMax > 61 ? "Sirens. Your vault holds them for " + Mathf.RoundToInt(raidClockMax) + " seconds. Move!" : "Sirens. Sixty seconds. Move!", Hud.Coral, 3);
            // A big countdown under the clock.
            raidTimer = Ui.Rect("Raid timer", Hud.Safe);
            Ui.Place(raidTimer, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -12), new Vector2(340, 74));
            var bg = Ui.Panel("Bg", raidTimer, new Color(0.55f, 0.08f, 0.1f, 0.9f), false, 2f);
            bg.raycastTarget = false;
            Ui.Stretch(bg.rectTransform, 0, 0, 0, 0);
            raidTimerText = Ui.Label("Time", raidTimer, "SWAT  " + Mathf.RoundToInt(raidClockMax) + "s", 34, Color.white, true);
            Ui.Place(raidTimerText.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -6), new Vector2(320, 44));
            raidTimerBar = Ui.Panel("Bar", raidTimer, Hud.Gold, false, 0f);
            raidTimerBar.raycastTarget = false;
            Ui.Place(raidTimerBar.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(20, 10), new Vector2(300, 10));
            raidTimerBar.rectTransform.pivot = new Vector2(0, 0);
            ShowRaidChoices();
        }

        /// Each choice costs seconds: what you save depends on how fast you pick.
        void ShowRaidChoices()
        {
            if (raidSceneStage != 2) return;
            int stock = Stock(), safeRoom = 400;
            var items = new List<RadialDial.Item>
            {
                new RadialDial.Item { Label = "Floor safe", Icon = "locked", Tag = "-15s", Sub = stock == 0 ? "Nothing left to hide" : "Hide up to " + safeRoom + " bags where they won't look", Enabled = stock > 0 && raidClock > 15, Pick = () => RaidDo(15, () => { int left = safeRoom; for (int g = Goods.Length - 1; g >= 0 && left > 0; g--) { int n = Mathf.Min(left, Save.dealStock[g]); Save.dealStock[g] -= n; Save.safeStock[g] += n; left -= n; raidSavedBags += n; } }) },
                new RadialDial.Item { Label = "Flush it", Icon = "toilet", Tag = "-10s", Sub = stock == 0 ? "Nothing left to flush" : "Lose the product, but no possession charge", Enabled = stock > 0 && raidClock > 10, Pick = () => RaidDo(10, () => { raidFlushed += Stock(); for (int g = 0; g < Goods.Length; g++) Save.dealStock[g] = 0; }) },
                new RadialDial.Item { Label = "Grab the cash", Icon = "money-bag", Tag = "-8s", Sub = Save.dirty == 0 ? "No dirty cash here" : "Stuff $" + Mathf.Min(Save.dirty, 250000).ToString("N0") + " of dirty cash in a bag", Enabled = Save.dirty > 0 && raidCash == 0 && raidClock > 8, Pick = () => RaidDo(8, () => { raidCash = Mathf.Min(Save.dirty, 250000); }) },
                new RadialDial.Item { Label = "Burn the books", Icon = "fire", Tag = "-6s", Sub = "Every piece of evidence on the board loses half its weight", Enabled = Save.evidence.Count > 0 && raidClock > 6, Pick = () => RaidDo(6, () => { foreach (var e in Save.evidence) { Save.probe -= e.weight / 2; e.weight /= 2; } }) },
                new RadialDial.Item { Label = "Out the back", Icon = "door", Sub = "Run now with what you've saved", Pick = () => { Hud.CloseModal(); Breach(); } },
            };
            Hud.OpenDial("SWAT in " + Mathf.CeilToInt(raidClock) + "s", items, new RadialDial.Options { Icon = "police-car-light", Text = (Save.stashHome ? "They're at the house, cutting their way down. " : "They're coming through the front door. ") + "Every choice costs seconds. Saved so far: " + raidSavedBags + " bags in the safe" + (raidCash > 0 ? ", $" + raidCash.ToString("N0") + " cash" : "") + "." });
        }

        void RaidDo(float seconds, Action what)
        {
            raidClock -= seconds;
            what();
            Sfx("ui_select_003", 0.5f);
            Hud.CloseModal();
            if (raidClock <= 1) Breach(); else ShowRaidChoices();
        }

        /// SWAT comes through the door: whatever's still out gets seized, and you run.
        void Breach()
        {
            if (raidSceneStage != 2) return;
            raidSceneStage = 0;
            Hud.CloseModal();
            if (raidTimer != null) Destroy(raidTimer.gameObject);
            var (seizedBags, seizedCash) = Seize(raidCash);
            if (!Save.stashHome) { Save.stash = false; if (stashLook != null) { Destroy(stashLook); stashLook = null; } }
            Save.probe = raidFlushed > 0 ? 15 : 30;
            Save.raids++;
            Save.billsDue += 5000;
            Save.wanted = Mathf.Max(Save.wanted, 3);
            lostFor = 0; copClock = 2f;
            if (Save.stashHome) { if (ShopIn != null) swatWaits = true; else { SwatAt(RaidAt); CallGuards(Flat(You.transform.position)); } }
            else for (int i = 0; i < 4; i++)
            {
                var spot = VicAt + Quaternion.Euler(0, i * 90, 0) * Vector3.forward * 9;
                if (!Town.Walkable(spot)) continue;
                var f = SpawnFoe(1, spot, 6, 90, false);
                f.Armor = 40;
            }
            Sfx("ui_error_004", 0.9f);
            Toast("BREACH! They seized " + seizedBags + " bags and $" + Mathf.Max(0, seizedCash).ToString("N0") + ". You saved " + raidSavedBags + " in the safe" + (raidCash > 0 ? " and $" + raidCash.ToString("N0") + " cash" : "") + (raidFlushed > 0 ? ", flushed " + raidFlushed : "") + "." + SavedLine + " Now RUN.", true);
        }

        // ---------- Screenshot tour ----------

        IEnumerator HeistShots(Func<string, float, IEnumerator> snap)
        {
            Hud.CloseModal();
            Save.day = 22; Save.minute = 21 * 60;
            Save.dealOn = true; Save.dealSales = 900; Save.stash = true; Save.dirty = 220000;
            Save.turf = new[] { 1, 1, 1, 1, 1, 1 };
            Save.dealStock = new[] { 30, 10, 40, 15, 40, 25, 60, 20, 5 };
            StartHeist(2, You.transform.position);
            if (van != null)
            {
                for (int i = 0; i < 40; i++) DriveVan(0.1f);
                Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = van.transform.position + Vector3.up; Rig.Yaw = van.transform.eulerAngles.y + 200; Rig.Pitch = 16; Rig.Distance = 11;
                yield return snap("720-armored-van", 2.5f);
                RamVan();
                You.Place(van.transform.position + van.transform.rotation * new Vector3(0, 0, -9), van.transform.eulerAngles.y);
                Rig.Focus = van.transform.position + Vector3.up; Rig.Yaw = van.transform.eulerAngles.y + 200; Rig.Pitch = 16; Rig.Distance = 11;
                yield return snap("721-van-guards", 2.5f);
                foreach (var g in vanGuards.ToArray()) if (g.Active) KnockDown(g);
                You.Place(vanCrates.Stand, vanCrates.Face);
                Rig.Focus = vanCrates.transform.position + Vector3.up * 0.5f; Rig.Yaw = van.transform.eulerAngles.y; Rig.Distance = 6; Rig.Pitch = 22;
                yield return snap("722-van-crates", 2.0f);
                EndHeist(null);
                ClearFoes();
            }
            // The raid scene at the stash house.
            You.Place(VicAt + new Vector3(2, 0, 2), 180);
            raidSceneStage = 1;
            BeginRaidScene();
            yield return snap("723-raid-dial", 1.5f);
            RaidDo(15, () => { raidSavedBags = 240; });
            yield return snap("724-raid-after-safe", 1.5f);
            Hud.CloseModal();
            Breach();
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = VicAt + Vector3.up; Rig.Yaw = 200; Rig.Pitch = 22; Rig.Distance = 16;
            yield return snap("725-breach", 2.5f);
            ClearFoes(); Save.wanted = 0;
            Save.dealOn = false; Save.stash = false; Save.dealStock = new int[9]; Save.safeStock = new int[9]; Save.dirty = 0; Save.turf = new int[6];
        }
    }
}
