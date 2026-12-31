using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Selection: ten days at Dry Lake, Harrow's camp, before they let you on a contract. A shooting test, a march in the
    /// dark, a house full of targets, a truck, three people bleeding, two jumps, a role to pick and a raid at night. What
    /// you score sets what you're paid a day. The targets, the march and the raid are here; the truck and the medic field are in
    /// LifeSelectionField.cs, the jumps in LifeDropIn.cs, the roles in LifeRoles.cs.
    public partial class Life
    {
        static readonly (string name, string icon, bool night, string day, string brief)[] LakeDays =
        {
            ("Shooting test", "bullseye", false, "Day 1", "Black ones shoot back. Blue ones go home to their kids. Twenty-four targets"),
            ("Night march", "backpack", true, "Day 2", "Once round the camp in the dark with the pack on. Finish ahead of Dalton"),
            ("Shoot house", "door", false, "Day 3", "Six rooms, never the same twice. Hit a hostage and you start over"),
            ("Driving", "delivery-truck", false, "Day 4", "Ram the roadblock, back out of the ambush, change a wheel, bring it home"),
            ("Medic field", "hospital", false, "Day 5", "Three down, all of them bleeding. Then the helicopter"),
            ("Day jump", "parachute", false, "Day 6", "Three thousand feet. Put it on the roof of the big house"),
            ("Night jump", "crescent-moon", true, "Day 7", "The same roof. You just can't see it"),
            ("Your role", "busts-in-silhouette", false, "Day 8", "What you're going to be when it goes wrong"),
            ("Final raid", "crossed-swords", true, "Day 9 and 10", "Paint rounds, real people, one man to bring out. This is the one they remember"),
        };
        const int LakeRole = 7, LakeRaid = 8, LakeHome = 9;      // 9: it's yours now, and nobody's testing anybody
        static readonly int[] LakeScored = { 0, 1, 2, 3, 4, 5, 6, 8 };

        bool lakeOn, lakeRide, lakeNoGun, lakeBusy; int lakeDay, lakeStep; float lakeAt, lakeCap = 99, lakeClock, lakePenalty, lakeFar = 900; int lakeShots, lakeHits, lakeHosts, lakeTook;
        Transform lakeLoose;
        // Where each of the four stands (nobody: they follow you as on a contract), and how quickly they get there.
        readonly (Vector3 at, float yaw)?[] lakePosts = new (Vector3, float)?[12]; float lakePace = 1.9f;

        bool Selected => Save.lakeDay > LakeRaid;
        bool Veteran => Save.vetTier > 0;

        /// What a day costs them: 450 to 700 for how you did, and a hundred more if you've worn the uniform.
        int DayRateNow() { float sum = 0; foreach (int k in LakeScored) sum += k == 0 && Veteran ? Mathf.Max(90, Save.lakeScores[0]) : Save.lakeScores[k]; return Mathf.RoundToInt((450 + sum / LakeScored.Length * 2.5f + (Veteran ? 100 : 0)) / 10) * 10; }
        int ContractPay => Save.dayRate > 0 ? Save.dayRate * 4 : KarsaPay;

        // ---------- There ----------

        void GoToLake(int day = -1)
        {
            if (contractBusy || Deployed) return;
            if (AtWork || ShopIn != null || InCar || InTower || InFight || Underground || Abroad.Here != null || Save.wanted > 0) { Toast("Finish up here first. The plane leaves from outside.", true); return; }
            if (day < 0) day = Save.lakeDay > LakeRaid ? 0 : Save.lakeDay; if (day == 0 && Save.lakeDay == 0 && Veteran) { Save.lakeScores[0] = Mathf.Max(Save.lakeScores[0], 90); Save.lakeDay = day = 1; }
            StartCoroutine(FlyToLake(day));
        }

        IEnumerator FlyToLake(int day, bool back = false)
        {
            contractBusy = true; Hud.CloseModal();
            yield return Curtain(1, 0.35f);
            // Back from a job: where you left from at home is still where you'll be put.
            if (back) { TourGone(); EndMission(); ClearSquad(); ClearFoes(); gogglesOn = false; WarLight.End(); ZoneOut(); yield return null; yield return Resources.UnloadUnusedAssets(); }
            else { leftAt = You.transform.position; leftFace = You.transform.eulerAngles.y; leftGrid = You.Grid; leftMode = Rig.Mode; leftBounds = Rig.Bounds; armorHome = Save.armor; }
            WarLight.Winter = false; OnContract = true; Deployed = true; lakeOn = true; You.ResetAll();
            karsa = deployMap = Workplace.Build(transform, "drylake", new Vector3(4800, 0, 200));
            { var o = karsa.O; Dash.WarMap(new Rect(o.x, o.z, Workplace.LakeW, Workplace.LakeD), karsa.War.Solids.ConvertAll(r => new Rect(r.x + o.x, r.y + o.z, r.width, r.height)), new List<Rect> { new Rect(o.x + 93, o.z + 32, 6, 108) }); }
            You.Look.Rebuild(Save.body, Save.skin, Save.hair, 111, 111, 104, 1, 0); You.Hands?.Restart(); ArmyKit.Hat(You.Look, ArmyKit.Helmet);
            issuedGun = IssuedGun(); if (!Save.guns.Contains(issuedGun)) { Save.guns.Add(issuedGun); Save.armyIssued = issuedGun; }
            Save.gun = issuedGun; You.Grid = deployMap.Grid; You.Place(deployMap.FobSpawn, 0); DressDeployVest();
            lakeFar = Rig.Cam.farClipPlane; Rig.Cam.farClipPlane = 1700; HideHome(true);      // the hills are a long way out
            LakeSetUp(day);
            for (int i = 0; i < 4; i++) yield return null;
            Resources.UnloadUnusedAssets();
            yield return Curtain(0, 0.9f);
            contractBusy = false;
        }

        /// The next day (or the same one again), with the curtain down in between.
        void LakeGo(int day) { if (!contractBusy && lakeOn) StartCoroutine(LakeNext(day)); }
        IEnumerator LakeNext(int day)
        {
            contractBusy = true; Hud.CloseModal(); yield return Curtain(1, 0.4f);
            LakeSetUp(day); yield return null; yield return null; yield return null;
            yield return Curtain(0, 0.7f); contractBusy = false;
        }

        void LakeClear()
        {
            if (dragging != null) DropBody(false); LakeLeaveTruck(); DropEnd(); PopsGone(); LakeHurtGone(); KiteGone(); foreach (var f in foes) { if (f.Held != null) Destroy(f.Held); if (f.Body != null) Destroy(f.Body.gameObject); } foes.Clear(); lockFoe = null; ShowScoreButton(null); lakeRide = lakeNoGun = false; armyScript = false; lakeCap = 99; lakePace = 1.9f; FolkGone(); OpsGone(); paintOn = false; paintHits = 0; TakeRuck();
            if (lakeLoose != null) Destroy(lakeLoose.gameObject); lakeLoose = null; warLoose = null; for (int i = 0; i < lakePosts.Length; i++) lakePosts[i] = null;
            if (karsaDust != null) Destroy(karsaDust.gameObject); if (karsaSmoke != null) Destroy(karsaSmoke.gameObject); karsaDust = karsaSmoke = null;
        }

        /// Everything the camp put up, before you go home.
        void LakeGone() { if (!lakeOn) return; LakeClear(); lakeOn = false; Rig.Cam.farClipPlane = lakeFar; HideHome(false); WarProps.Free(); }

        void LakeSetUp(int day)
        {
            LakeClear(); lakeDay = day; lakeStep = 0; lakeAt = Time.time; lakeClock = lakePenalty = 0; lakeShots = lakeHits = lakeHosts = lakeTook = 0; bool night = day != LakeHome && LakeDays[day].night;
            if (WarLight.On && WarLight.Night != night) WarLight.End(); if (!WarLight.On) WarLight.Begin(night); gogglesOn = night && day != 1;
            lakeLoose = new GameObject("Out at the camp").transform; lakeLoose.SetParent(karsa.transform, false); lakeLoose.position = Vector3.zero; warLoose = lakeLoose; KarsaAir(); karsaSmoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (night) LakeFires(day);
            EndMission(); mission = System.Array.FindIndex(Missions, m => m.group == "contract"); missionStage = 1; stageAt = Time.time; order = CrewOrder.Cover; RadioGone(); RadioFresh();
            Save.hp = 100; Save.armor = ArmorFull; Save.plates = PlatesMost; mag = -1; magGun = -1; reloadUntil = 0; You.ResetAll(); LeaveCover(); crouched = false; Gore.Clean(You.Look);
            SpawnSquad(); lakeBusy = false;
            switch (day)
            {
                case 0: RangeDay(); break;
                case 1: MarchDay(); break;
                case 2: HouseDay(); break;
                case 3: DriveDay(); break;
                case 4: MedicDay(); break;
                case 5: case 6: JumpDay(); break;
                case LakeRole: RoleDay(); break;
                case LakeHome: HqDay(); break;
                default: RaidDay(); break;
            }
        }

        readonly List<Renderer> homeHid = new List<Renderer>();
        /// From the plane you'd see the fields of home at the edge of the desert: the big pieces of ground over there aren't drawn meanwhile.
        void HideHome(bool hide)
        {
            foreach (var r in homeHid) if (r != null) r.forceRenderingOff = false; homeHid.Clear(); if (!hide) return;
            foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) { if (r.forceRenderingOff || r.transform.IsChildOf(karsa.transform)) continue; var b = r.bounds; if (Mathf.Max(b.size.x, b.size.z) < 60 || b.max.x < 1200 || b.SqrDistance(karsa.O + new Vector3(68, 0, 84)) < 100) continue; r.forceRenderingOff = true; homeHid.Add(r); }
        }

        void LakeStand(float x, float z, float yaw) { You.Place(K(x, z), yaw); DeployCamera(0); Rig.ShoulderFrom(yaw); Rig.ShoulderPitch = 2; Rig.Snap(); }
        void Post(int who, float x, float z, float yaw) { lakePosts[who] = (K(x, z), yaw); var a = squad[who]; if (a.Body != null) { a.Body.transform.position = K(x, z); a.Body.transform.rotation = Quaternion.Euler(0, yaw, 0); } }

        void LakeFires(int day)
        {
            var spots = day == LakeRaid ? new[] { (52f, 105f), (60f, 118f), (43f, 128f), (71f, 134f) } : new[] { (57f, 25f), (9.5f, 92f), (62f, 158f), (126f, 90f) };
            foreach (var (x, z) in spots)
            {
                var d = WarProps.Put("firedrum", lakeLoose); d.position = K(x, z); Flames.Burn(d.position + Vector3.up * 0.86f, 0.22f, 99999, false, d); WarLight.Lamp(d.position + Vector3.up * 1.35f, 16, new Color(1, 0.48f, 0.16f) * 1.6f);
                var l = new GameObject("Fire light").AddComponent<Light>(); l.transform.SetParent(d, false); l.transform.localPosition = Vector3.up * 1.35f; l.type = LightType.Point; l.range = 12; l.intensity = 2.6f; l.color = new Color(1, 0.62f, 0.30f); l.shadows = LightShadows.None;
            }
        }

        // ---------- Every frame ----------

        void LakeTick(float dt)
        {
            if (karsaDust != null) karsaDust.transform.position = You.transform.position + Flat(Rig.Cam.transform.forward).normalized * 5 + Vector3.up * 2;
            KarsaMark(); PopsTick(dt);
            // The plane flies while the curtain goes up, and what's still in the air when the day is over comes down.
            if (drop == Dive.Aboard && contractBusy || drop == Dive.Landed && lakeBusy) DropTick(dt); else if (lakeDay == 4 && lakeStep == 2 && lakeBusy) KiteLands(1 - Mathf.Clamp01((LakeSince - 0.8f) / 9));
            if (contractBusy || lakeBusy) return;
            switch (lakeDay)
            {
                case 0: RangeDayTick(dt); break;
                case 1: MarchTick(dt); break;
                case 2: ShootHouseTick(dt); break;
                case 3: DriveTick(dt); break;
                case 4: MedicTick(dt); break;
                case 5: case 6: JumpDayTick(dt); break;
                case LakeRaid: RaidDayTick(dt); break;
                case LakeHome: HqTick(dt); break;
            }
        }

        void LakeStepTo(int step) { lakeStep = step; lakeAt = Time.time; }
        float LakeSince => Time.time - lakeAt;

        /// Somebody from Harrow with a place to be: they walk there and stand. False: they follow you.
        bool LakeMate(int i, Ally a, float dt)
        {
            if (i >= lakePosts.Length || lakePosts[i] == null) return false; var (at, yaw) = lakePosts[i].Value; var to = Flat(at - a.Pos); float d = to.magnitude; bool go = d > 0.3f;
            if (go) { float quick = d > 7 ? Mathf.Max(4.4f, lakePace) : lakePace; var step = to / d * Mathf.Min(d, quick * dt); if (WalkableHere(a.Pos + step)) a.Body.transform.position += step; else a.Body.transform.position += Quaternion.Euler(0, 90 * a.Strafe, 0) * step; a.Body.transform.rotation = Quaternion.Slerp(a.Body.transform.rotation, Quaternion.LookRotation(to), dt * 7); a.Body.Play(quick > 2.6f ? "run" : "walk", false, true); }
            else { a.Body.transform.rotation = Quaternion.Slerp(a.Body.transform.rotation, Quaternion.Euler(0, yaw, 0), dt * 5); a.Body.Play("idle", false, true); }
            return true;
        }

        /// The end of a day: the score, and what's next.
        void LakeDone(float points, string said)
        {
            if (lakeBusy) return; lakeBusy = true; int day = lakeDay, score = Mathf.Clamp(Mathf.RoundToInt(points), 0, 100), best = Save.lakeScores[day]; bool first = Save.lakeDay <= day, better = score > best; Save.lakeScores[day] = Mathf.Max(best, score); if (first) Save.lakeDay = day + 1;
            firing = false; You.ResetAll(); if (objBeacon != null) objBeacon.SetActive(false); ShowScoreButton(null); Sfx(better ? "jingle_skill" : "ui_confirmation_002", 0.7f); if (score >= 90) Burst(You.Head, Hud.Gold); if (Selected && Save.dayRate > 0) Save.dayRate = Mathf.Max(Save.dayRate, DayRateNow()); if (!Shooting) Save.Write();
            StartCoroutine(LakeSays(day, score, best, said));
        }

        IEnumerator LakeSays(int day, int score, int best, string said)
        {
            yield return new WaitForSeconds(0.9f); if (!lakeOn) yield break;
            if (day == LakeRaid) { LakeOffer(score, said); yield break; }
            var next = LakeDays[day + 1]; string stars = score >= 90 ? "Top of the class. " : score >= 70 ? "" : score >= 45 ? "It counts. Barely. " : "They wrote that one down. ";
            Hud.OpenDial(LakeDays[day].name + "   " + score, new List<RadialDial.Item>
            {
                new RadialDial.Item { Label = next.name, Icon = next.icon, Tag = next.day, Sub = next.brief, Pick = () => LakeGo(day + 1) },
                new RadialDial.Item { Label = "Do it again", Icon = "running-shoe", Tag = "Best " + Mathf.Max(best, score), Sub = "Only your best one counts", Pick = () => LakeGo(day) },
                new RadialDial.Item { Label = "Go home", Icon = "house", Sub = "Dry Lake keeps your place. Come back any day", Pick = LeaveKarsa },
            }, new RadialDial.Options { Icon = LakeDays[day].icon, MustPick = true, Text = said + "\n\n" + stars + "Your day rate so far comes to $" + DayRateNow() + "." });
        }

        void LakeOffer(int score, string said)
        {
            int was = Save.dayRate; Save.dayRate = Mathf.Max(was, DayRateNow()); if (!Shooting) Save.Write();
            Hud.OpenDial("$" + Save.dayRate + " a day", new List<RadialDial.Item>
            {
                new RadialDial.Item { Label = was > 0 ? "Fly home" : "Shake on it", Icon = was > 0 ? "airplane" : "handshake", Tag = "$" + Save.dayRate + " a day", Sub = "Karsa comes to four days: $" + ContractPay.ToString("N0"), Pick = LeaveKarsa },
                new RadialDial.Item { Label = "Raid it again", Icon = "crossed-swords", Tag = "Best " + Save.lakeScores[LakeRaid], Sub = "They'll be somewhere else this time", Pick = () => LakeGo(LakeRaid) },
                new RadialDial.Item { Label = "Better a score", Icon = "bullseye", Sub = "Any day over again. Only your best ones count", Pick = OpenLakeDays },
            }, new RadialDial.Options { Icon = "handshake", MustPick = true, Text = said + "\n\nDalton slides a sheet of paper over the hood of the truck. There's a number on it, and your name is already typed at the bottom." });
        }

        /// The days as pictures, each with your best.
        void OpenLakeDays()
        {
            var items = new List<RadialDial.Item>();
            for (int i = 0; i < LakeDays.Length; i++) { int k = i; var d = LakeDays[i]; bool open = Save.lakeDay >= i; items.Add(new RadialDial.Item { Label = d.name, Icon = d.icon, Tag = i == LakeRole ? RoleName(Save.role) : Save.lakeDay > i ? Save.lakeScores[i] + "" : d.day, Enabled = open, Current = Save.lakeDay == i, Sub = open ? d.brief : "The days go in order", Pick = () => { if (lakeOn) LakeGo(k); else GoToLake(k); } }); }
            Hud.OpenDial("Dry Lake", items, new RadialDial.Options { Icon = "tent", MustPick = lakeOn, Scale = 1.08f });
        }

        // ---------- Pop-up targets ----------

        class Pop { public Transform Root, Board; public bool Host, Want, Done; public float Up, Since, Stay, Next, Slide, From; public Vector3 At; public int Room; }
        readonly List<Pop> pops = new List<Pop>(); readonly List<(Pop p, Vector3 at, bool head)> popStruck = new List<(Pop, Vector3, bool)>();

        Pop AddPop(float x, float z, bool host, float yaw = 0, float slide = 0, int room = 0)
        {
            var root = new GameObject("Target").transform; root.SetParent(lakeLoose, false); root.SetPositionAndRotation(K(x, z), Quaternion.Euler(0, yaw, 0)); WarProps.Put("popfoot", root);
            var p = new Pop { Root = root, Board = WarProps.Put(host ? "pophost" : "popfoe", root), Host = host, At = K(x, z), Slide = slide, Room = room, From = Random.value * 6 }; p.Board.localRotation = Quaternion.Euler(88, 0, 0); pops.Add(p); return p;
        }

        void PopsGone() { foreach (var p in pops) if (p.Root != null) Destroy(p.Root.gameObject); pops.Clear(); popStruck.Clear(); }

        void Raise(Pop p, float stay) { if (p.Want) return; p.Want = true; p.Since = Time.time; p.Stay = stay; p.Next = Time.time + 1.9f; Sfx("impactTin_medium_001", 0.22f * Mathf.Clamp01(1.2f - Flat(p.At - You.transform.position).magnitude / 60)); }

        void PopsTick(float dt)
        {
            foreach (var p in pops)
            {
                if (p.Want && p.Stay > 0 && Time.time - p.Since > p.Stay) { p.Want = false; p.Done = true; }
                p.Up = Mathf.MoveTowards(p.Up, p.Want ? 1 : 0, dt * (p.Want ? 5 : 7)); float over = p.Want && p.Up < 1 ? 0 : p.Want ? Mathf.Sin((Time.time - p.Since) * 22) * 2.2f * Mathf.Exp(-(Time.time - p.Since - 0.2f) * 5) : 0;
                p.Board.localRotation = Quaternion.Euler(88 * (1 - Mathf.SmoothStep(0, 1, p.Up)) + over, 0, 0); if (p.Slide > 0) p.Root.position = p.At + p.Root.right * (Mathf.Sin(Time.time * 0.9f + p.From) * p.Slide);
            }
        }

        /// A bullet (or your aim) against the boards that are up.
        bool PopRay(Vector3 from, Vector3 d, float max, out float at, out Pop who, out bool head)
        {
            at = max; who = null; head = false;
            foreach (var p in pops)
            {
                if (p.Up < 0.75f || !p.Want) continue; var t = p.Board; var n = t.forward; float down = Vector3.Dot(n, d); if (Mathf.Abs(down) < 1e-3f) continue;
                float k = Vector3.Dot(t.TransformPoint(new Vector3(0, 0, -0.02f)) - from, n) / down; if (k < 0 || k > at) continue; var q = t.InverseTransformPoint(from + d * k);
                bool h = new Vector2(q.x, q.y - 1.74f).sqrMagnitude < 0.165f * 0.165f; if (!h && !(Mathf.Abs(q.x) < 0.3f && q.y > 0.72f && q.y < 1.55f)) continue; at = k; who = p; head = h;
            }
            return who != null;
        }

        /// After the trigger: what your bullets did to the boards.
        bool PopsHit()
        {
            if (popStruck.Count == 0) return false; bool any = false;
            foreach (var (p, at, head) in popStruck)
            {
                Bullets.Burst(at, -p.Board.forward, p.Board.forward, Bullets.Kind.Wood, 0.8f); if (!p.Want) continue; any = true; p.Want = false; p.Done = true;
                Sfx("impactWood_light_000", 0.6f); Sfx("impactPlate_light_000", 0.35f);
                if (p.Host) { lakeHosts++; LakeHostHit(); } else { lakeHits++; if (head) { lakePenalty -= 0.5f; Sfx("ui_confirmation_002", 0.35f); } TrainAim(3); }
            }
            popStruck.Clear(); return any;
        }

        void LakeHostHit()
        {
            Sfx("ui_error_004", 0.7f); Haptics.Hit(0.9f);
            if (lakeDay == 2) { lakeBusy = true; Radio("Dalton", "Stop. Stop. That was the hostage. Go back out and think about it.", 3.2f); StartCoroutine(HouseOver()); }
            else Radio("Dalton", "That one was on our side.", 2);
        }

        // ---------- Day 1: the shooting test ----------

        static readonly (float x, float z, bool host, float slide)[] RangePops =
        {
            (18, 47, false, 0), (22, 48, false, 0), (26, 47, false, 0), (16, 56, false, 0), (24, 57, false, 0), (30, 56, false, 0), (14, 66, false, 0), (22, 67, false, 0), (32, 66, false, 0), (20, 78, false, 0), (29, 79, false, 0),
            (20.2f, 56.2f, true, 0), (27.2f, 57, true, 0), (23.2f, 66.8f, true, 0), (19, 61.5f, false, 2.2f), (28, 62, false, 2.2f), (24, 71, false, 3),
        };
        /// Which come up together, and for how long.
        static readonly (int[] up, float stay)[] RangeWaves =
        {
            (new[] { 1 }, 4), (new[] { 0 }, 3.4f), (new[] { 2 }, 3), (new[] { 4 }, 3), (new[] { 3 }, 3), (new[] { 5, 11 }, 3.4f), (new[] { 0, 2 }, 3.4f), (new[] { 7 }, 3.4f), (new[] { 6, 8 }, 4.4f), (new[] { 4, 12, 3 }, 4.2f), (new[] { 14 }, 4),
            (new[] { 1, 7, 13 }, 4), (new[] { 9 }, 4), (new[] { 15, 11 }, 4), (new[] { 10, 8 }, 4.6f), (new[] { 16 }, 4.6f), (new[] { 0, 5, 9, 12 }, 5.4f),
        };
        int rangeWave; float rangeNext;

        void RangeDay()
        {
            LakeStand(24.5f, 33.6f, 0); foreach (var (x, z, host, slide) in RangePops) AddPop(x, z, host, 0, slide); rangeWave = -1; rangeNext = 0;
            Post(0, 29.2f, 32.6f, -25); Post(1, 20.6f, 31.6f, 0); Post(2, 17.4f, 31.4f, 15); Post(3, 31.6f, 31.2f, -10); objectiveText = "Shooting test"; ShowObjective();
            Radio("Dalton", "Black boards shoot back. Blue ones don't. Breathe out, then press.", 4.4f);
        }

        void RangeDayTick(float dt)
        {
            if (LakeSince < 5) return; int foesIn = 0; foreach (var w in RangeWaves) foreach (int k in w.up) if (!RangePops[k].host) foesIn++;
            if (rangeWave >= RangeWaves.Length) { float acc = lakeShots > 0 ? Mathf.Clamp01((float)lakeHits / lakeShots) : 0, hit = (float)lakeHits / foesIn; LakeDone(hit * 80 + acc * 20 - lakeHosts * 10 - lakePenalty, "Dalton walks down and counts holes. " + lakeHits + " of " + foesIn + ", " + Mathf.RoundToInt(acc * 100) + "% of what you fired" + (lakeHosts > 0 ? ", and " + lakeHosts + " in the blue." : ".") + (hit > 0.8f ? "\n\n\"Where did you say you learned this?\"" : "\n\n\"We can work with that.\"")); return; }
            bool up = false; if (rangeWave >= 0) foreach (int k in RangeWaves[rangeWave].up) { var p = pops[k]; if (p.Want && !p.Host) up = true; }
            if (up) { rangeNext = Time.time + Random.Range(0.7f, 1.3f); objectiveText = "Shooting test   " + lakeHits + " of " + foesIn; ShowObjective(); return; }
            if (rangeWave >= 0) foreach (int k in RangeWaves[rangeWave].up) if (pops[k].Host) pops[k].Want = false;
            if (Time.time < rangeNext) return; rangeWave++; if (rangeWave < RangeWaves.Length) foreach (int k in RangeWaves[rangeWave].up) { pops[k].Done = false; Raise(pops[k], RangeWaves[rangeWave].stay); }
            if (rangeWave == 6) Radio("Dalton", "Two at a time now.", 2); else if (rangeWave == 10) Radio("Vance", "Watch the runner.", 2); rangeNext = Time.time + 1;
        }

        // ---------- Day 2: the march ----------

        Transform ruckOn; float marchBreath, marchMe, marchDalton, marchLong; int marchSaid, marchNode; bool marchTired;
        static readonly string[] MarchTalk = { "Sixty pounds. You'll stop feeling it about when you start liking it.", "Boone cried on this one. Ask him.", "Halfway. Don't look at the lights, they don't get closer.", "I did this with a broken toe. I don't recommend it.", "There's the gate. Anything you've got left, now." };

        void PutOnRuck() { TakeRuck(); ruckOn = WarProps.Put("ruck", You.Look.transform); ruckOn.localPosition = new Vector3(0, 1.22f, -0.30f); ruckOn.localRotation = Quaternion.Euler(-4, 0, 0); }
        void TakeRuck() { if (ruckOn != null) Destroy(ruckOn.gameObject); ruckOn = null; }

        Vector3 TrailAt(float d, out Vector3 way) { var t = Workplace.LakeTrail; for (int i = 0; i + 1 < t.Length; i++) { var s = t[i + 1] - t[i]; float l = s.magnitude; if (d <= l || i + 2 == t.Length) { var q = t[i] + s.normalized * Mathf.Min(d, l); way = new Vector3(s.x, 0, s.y).normalized; return K(q.x, q.y); } d -= l; } way = Vector3.forward; return K(t[0].x, t[0].y); }
        /// How far round somebody is, looking only near where they were.
        float TrailOf(Vector3 p, float was) { float best = was, bd = 1e9f; for (float d = Mathf.Max(0, was - 6); d < Mathf.Min(marchLong, was + 14); d += 1) { float q = Flat(TrailAt(d, out _) - p).sqrMagnitude; if (q < bd) { bd = q; best = d; } } return best; }

        void MarchDay()
        {
            lakeNoGun = true; LakeStand(59, 17.5f, -70); PutOnRuck(); marchBreath = 1; marchMe = marchDalton = 0; marchSaid = 0; marchNode = -1; marchTired = false; marchLong = 0; var t = Workplace.LakeTrail; for (int i = 0; i + 1 < t.Length; i++) marchLong += (t[i + 1] - t[i]).magnitude;
            Post(0, 57.5f, 19.2f, -70); Post(1, 61, 20.5f, 200); Post(2, 63, 19.5f, 220); Post(3, 65, 21, 230);
            Radio("Dalton", "Once round. Run when you can, walk before you have to. I'll set the pace.", 4);
        }

        void MarchTick(float dt)
        {
            if (LakeSince < 3.5f) { SetObjective(TrailAt(20, out _), "Follow the trail"); return; } lakeClock += dt; float was = marchMe; marchMe = TrailOf(You.transform.position, marchMe);
            // He never runs and he never stops.
            float pace = 3.05f + 0.25f * Mathf.Sin(lakeClock * 0.05f) + (marchDalton - marchMe > 22 ? -0.5f : marchDalton - marchMe < -26 ? 0.35f : 0); marchDalton = Mathf.Min(marchLong, marchDalton + pace * dt); var at = TrailAt(marchDalton, out var way); lakePace = pace; lakePosts[0] = (at + Vector3.Cross(Vector3.up, way) * 0.9f + way * 0.5f, Quaternion.LookRotation(way).eulerAngles.y);
            // Your breath: running takes it, walking gives it back. Empty, and all you can do is walk.
            bool runs = You.Moving && You.Pace > 3.3f; marchBreath = Mathf.Clamp01(marchBreath + (runs ? -0.043f : You.Moving ? 0.075f : 0.12f) * dt); if (marchBreath <= 0) { if (!marchTired) { Sfx("impactSoft_medium_000", 0.4f); Haptics.Hit(0.5f); } marchTired = true; } if (marchBreath > 0.35f) marchTired = false; lakeCap = marchTired ? 1.7f : 4.7f;
            jobButtonUp = false; ShowScoreButton("running-shoe", null, marchBreath, marchTired ? Hud.Coral : marchBreath < 0.35f ? Hud.Gold : Hud.Mint);
            SetObjective(TrailAt(Mathf.Min(marchLong, marchMe + 16), out _), marchMe >= marchDalton ? "Ahead of Dalton by " + Mathf.RoundToInt(marchMe - marchDalton) + " m" : "Behind Dalton by " + Mathf.RoundToInt(marchDalton - marchMe) + " m");
            if (marchSaid < MarchTalk.Length && marchMe > marchLong * (0.08f + marchSaid * 0.215f)) Radio("Dalton", MarchTalk[marchSaid++], 3.6f);
            if (marchDalton - marchMe > 75) { lakeBusy = true; Radio("Dalton", "I can't see you any more. Turn round. We go again.", 3); StartCoroutine(LakeOver(1)); return; }
            if (marchMe > marchLong - 3) { TakeRuck(); float lead = marchMe - marchDalton; LakeDone(82 + lead * 0.9f, (lead >= 0 ? "You're sitting on the pack when Dalton walks in. He looks at his watch and doesn't say anything, which from him is a lot." : "Dalton has his boots off already. \"Water's over there. You finished. That's the part people forget to do.\"") + " " + Mathf.FloorToInt(lakeClock / 60) + ":" + Mathf.FloorToInt(lakeClock % 60).ToString("00") + "."); }
        }

        IEnumerator LakeOver(int day) { yield return new WaitForSeconds(2.6f); if (lakeOn && !contractBusy) LakeGo(day); }

        // ---------- Day 3: the shoot house ----------

        static readonly Rect[] HouseRooms = { new Rect(44, 40, 14, 10), new Rect(58, 40, 14, 10), new Rect(44, 50, 10, 9), new Rect(54, 50, 18, 9), new Rect(44, 59, 20, 9), new Rect(64, 59, 8, 9) };
        static readonly Vector2[][] HouseSpots =
        {
            new[] { new Vector2(47, 46), new Vector2(52.4f, 47.6f), new Vector2(55.4f, 48.4f) }, new[] { new Vector2(70, 43.6f), new Vector2(66, 48.4f), new Vector2(62.4f, 47) }, new[] { new Vector2(45.6f, 55), new Vector2(51.8f, 52.2f), new Vector2(46.4f, 51.8f) },
            new[] { new Vector2(56.6f, 57), new Vector2(67, 57.6f), new Vector2(64.6f, 52) }, new[] { new Vector2(47.6f, 65.6f), new Vector2(56.4f, 66), new Vector2(61.8f, 61.6f) }, new[] { new Vector2(70.2f, 61.6f), new Vector2(66.6f, 65), new Vector2(66.4f, 61) },
        };
        int houseFoes;

        void HouseDay()
        {
            LakeStand(50.5f, 35.5f, 0); houseFoes = 0; int hosts = 0;
            for (int r = 0; r < 6; r++)
            {
                var s = HouseSpots[r]; int a = Random.Range(0, 3), n = r == 0 ? 1 : Random.Range(1, 3); for (int i = 0; i < n; i++) { AddPop(s[(a + i) % 3].x, s[(a + i) % 3].y, false, 0, 0, r); houseFoes++; }
                if (hosts < 3 && (r >= 3 && hosts < r - 2 || Random.value < 0.4f)) { var q = s[(a + 2) % 3]; AddPop(q.x, q.y, true, 0, 0, r); hosts++; }
            }
            Post(0, 47.4f, 36.8f, 20); Post(1, 54, 37.2f, -20); Post(2, 56.4f, 36.4f, -30); Post(3, 44.6f, 36.2f, 40); SetObjective(K(50.5f, 41.5f), "Clear all six rooms");
            Radio("Dalton", "Six rooms, way out is the far side. Clock starts when you cross the door. Don't shoot the blue ones.", 4.6f);
        }

        void ShootHouseTick(float dt)
        {
            var me = You.transform.position; float x = me.x - karsa.O.x, z = me.z - karsa.O.z; if (lakeStep == 0) { if (z > 40.1f && x > 44 && x < 72) { LakeStepTo(1); Sfx("ui_confirmation_002", 0.5f); } return; } lakeClock += dt; int left = 0, room = System.Array.FindIndex(HouseRooms, r => r.Contains(new Vector2(x, z)));
            Pop near = null; float nd = 1e9f;
            foreach (var p in pops)
            {
                float d = Flat(p.At - me).magnitude; bool sees = p.Room == room || d < 8 && Clear(me, p.At); if (!p.Want && !p.Done && sees && d < 15) { p.Root.rotation = Quaternion.LookRotation(Flat(p.At - me) + Vector3.forward * 1e-3f); Raise(p, 0); }
                if (p.Host) continue; if (!p.Done) { left++; if (d < nd) { nd = d; near = p; } }
                // Take too long and it would have been you.
                if (p.Want && Time.time > p.Next && Clear(me, p.At)) { p.Next = Time.time + 2.2f; lakeTook++; Sfx("impactSoft_medium_000", 0.7f); PlayClip(Arms.Sound("rifle"), 0.3f); WarLight.Flash(p.At + Vector3.up * 1.3f, 6, 6); Haptics.Hit(0.8f); Rig.KickBy(2.2f, Random.Range(-1f, 1f)); var c = hurt.color; c.a = 0.3f; hurt.color = c; if (lakeTook == 1) Radio("Vance", "It got you first. Faster on the corner.", 2.2f); }
            }
            if (left > 0) SetObjective(z > 67.5f || nd < 1e8f && lakeClock > 45 ? near.At : K(x < 58 ? 48.5f : 66, 62), "Rooms   " + lakeClock.ToString("0.0") + " s   " + (houseFoes - left) + " of " + houseFoes); else SetObjective(K(48.5f, 70), "Out the far side   " + lakeClock.ToString("0.0") + " s");
            if (left == 0 && (z > 68.6f || x < 43.6f || x > 72.4f || z < 39.4f)) LakeDone(104 - Mathf.Max(0, lakeClock - 24) * 1.1f - lakeTook * 9 - lakePenalty, "Out, and it's quiet. " + lakeClock.ToString("0.0") + " seconds, " + houseFoes + " down, nobody in blue" + (lakeTook > 0 ? ". They'd have shot you " + (lakeTook == 1 ? "once." : lakeTook + " times.") : ", and nothing got near you."));
        }

        IEnumerator HouseOver() { yield return new WaitForSeconds(2.4f); if (lakeOn && !contractBusy) LakeGo(2); }

        // ---------- Day 9 and 10: the raid ----------

        /// Paint rounds: they sting, they mark you, and whoever is hit clean is out.
        bool paintOn; int paintHits; Avatar raidMan;
        static readonly Color[] Paint = { new Color(0.10f, 0.55f, 1), new Color(1, 0.42f, 0.08f) };
        static readonly Vector2[] RaidSpots = { new Vector2(50, 118), new Vector2(64, 116), new Vector2(42, 118), new Vector2(71, 118), new Vector2(49, 135), new Vector2(58, 134.5f), new Vector2(61, 141.5f), new Vector2(55, 142), new Vector2(49, 142.5f), new Vector2(42, 126), new Vector2(72, 128), new Vector2(60, 124) };

        void RaidDay()
        {
            paintOn = true; LakeStand(56, 100, 0); for (int i = 0; i < 4; i++) { squad[i].Body.transform.position = K(new[] { 52.6f, 59.6f, 50.4f, 61.8f }[i], 100.6f); }
            var spots = new List<Vector2>(RaidSpots); for (int i = 0; i < 8; i++) { int k = Random.Range(0, spots.Count); var s = spots[k]; spots.RemoveAt(k); var f = Talon(K(s.x, s.y), true, 60); f.Body.transform.rotation = Quaternion.Euler(0, Random.Range(120, 240), 0); f.NextShot = Time.time + 3; }
            raidMan = Avatar.Spawn(lakeLoose, "Casual_Male", 3, 5, 0, 2, "The man in the back room"); raidMan.transform.SetPositionAndRotation(K(63.6f, 143.4f), Quaternion.Euler(0, 215, 0)); raidMan.Play("idle", true, true); var pose = WoundPose.On(raidMan); pose.Now = WoundPose.Shape.Kneel; pose.Arms = WoundPose.Hands.Head;
            SetObjective(K(56.5f, 111), "In through the gate"); Radio("Dalton", "Paint in the magazines, so nobody dies of it. One man in the big house, back room. Bring him out.", 4.8f);
        }

        void RaidDayTick(float dt)
        {
            lakeClock += dt; var me = You.transform.position; float z = me.z - karsa.O.z; int left = foes.FindAll(f => f.Team == 2 && f.Active).Count;
            if (paintHits >= 5) { lakeBusy = true; Radio("Dalton", "You're more paint than man. Everybody back to the start.", 3); StartCoroutine(LakeOver(LakeRaid)); return; }
            switch (lakeStep)
            {
                case 0: if (z > 109.5f) { LakeStepTo(1); SetObjective(K(56.5f, 131), "Get to the big house"); Radio("Boone", "They heard that. Everybody heard that.", 2.4f); } break;
                case 1: if (z > 129.5f) { LakeStepTo(2); SetObjective(raidMan.transform.position, "Find the man in the back room"); } break;
                case 2: if (Near(raidMan.transform.position, 1.9f)) { jobButtonUp = false; if (HoldFor(dt, 1.4f, "scissors", null)) { WoundPose.Off(raidMan); ShowScoreButton(null); LakeStepTo(3); SetObjective(K(56.5f, 107), "Bring him out"); NpcLine(raidMan, "I was only paid for two hours of this.", 2.8f); RaidBack(); } else jobButtonUp = false; } else { jobButtonUp = false; ShowScoreButton(null); } break;
                case 3:
                    var to = Flat(me - raidMan.transform.position); float d = to.magnitude; if (d > 1.7f) { var step = to / d * Mathf.Min(d > 5 ? 4.6f : 3, (d - 1.5f) / Mathf.Max(dt, 1e-3f)) * dt; if (WalkableHere(raidMan.transform.position + step)) raidMan.transform.position += step; else { var side = Quaternion.Euler(0, 70, 0) * step; if (WalkableHere(raidMan.transform.position + side)) raidMan.transform.position += side; else if (d > 9) raidMan.transform.position = me - You.transform.forward; } raidMan.transform.rotation = Quaternion.Slerp(raidMan.transform.rotation, Quaternion.LookRotation(to), dt * 8); raidMan.Play(d > 4 ? "run" : "walk", false, true); } else raidMan.Play("idle", false, true);
                    if (z < 108.5f && raidMan.transform.position.z - karsa.O.z < 112) { int out_ = squad.FindAll(a => a.Down).Count; LakeDone(106 - paintHits * 10 - out_ * 4 - Mathf.Max(0, lakeClock - 110) * 0.25f, "Somebody turns the big lights on, and the men who were trying to kill you get up, blue to the ears, and ask who's cooking. " + (paintHits == 0 ? "There isn't a mark on you." : paintHits == 1 ? "There's one spot of orange on your vest." : "There are " + paintHits + " spots of orange on you.")); }
                    break;
            }
        }

        /// And then the ones from outside come over to see.
        void RaidBack()
        {
            Radio("Imani", "More of them! South gate, coming in!", 2.4f); Ash(new[] { K(50, 104), K(56, 109), K(56.5f, 116), K(53, 120) }, false); Ash(new[] { K(62, 104), K(57, 109), K(57, 117), K(62, 121) }, false); Ash(new[] { K(82, 124.5f), K(76, 124.5f), K(70, 126) }, false);
        }

        /// Clean hit with paint: gun down, hands up, out of it.
        void PaintOut(Foe f, Vector3 at, float dmg)
        {
            PaintSplash(at, 0); f.Hp -= dmg; if (f.Hp > 0) { f.NextShot = Mathf.Max(f.NextShot, Time.time + 0.5f); return; }
            f.Last = Ending.GiveUp; f.Down = true; f.DownAt = Time.time + 9999; if (lockFoe == f) lockFoe = null; if (f.Held != null) { DropGun(f.Held, f.Pos); f.Held = null; } var g = GunPose.On(f.Body); g.Crouch = 0; g.Lean = 0; g.Strafe = false; var pose = WoundPose.On(f.Body); pose.Now = WoundPose.Shape.Kneel; pose.Arms = WoundPose.Hands.Up; f.Body.Play("idle", true, true);
            Sfx("ui_confirmation_002", 0.3f); if (Random.value < 0.5f) NpcLine(f.Body, new[] { "I'm out! I'm out!", "Ow. In the neck. Nice.", "That's my good jacket.", "Dead. Very dead. Carry on." }[Random.Range(0, 4)], 2);
        }

        void PaintSplash(Vector3 at, int whose) { Bullets.Burst(at, Vector3.up, Vector3.down, Bullets.Kind.Soft, 1.4f, Paint[whose]); Sfx("impactSoft_medium_000", 0.45f); }

        /// And when it's you.
        void PaintYou(Vector3 at) { if (Time.time - lastHurtAt < 1.1f) return; lastHurtAt = Time.time; paintHits++; PaintSplash(at, 1); Haptics.Hit(0.8f); Rig.KickBy(1.8f, Random.Range(-1f, 1f)); PaintSpot(); Hud.Say(paintHits >= 5 ? "You're out." : 5 - paintHits + " more and you're out", Paint[1], 1.4f); }

        /// A splash of it on your visor, running down.
        void PaintSpot() => StartCoroutine(PaintRuns());
        IEnumerator PaintRuns()
        {
            var sheet = Ui.Rect("Paint", Hud.Root); Ui.Stretch(sheet); sheet.SetAsFirstSibling(); var spots = new List<(UnityEngine.UI.Image i, float drip)>(); var mid = new Vector2(Random.Range(-380, 380), Random.Range(-60, 260));
            for (int k = 0; k < 15; k++) { float r = k == 0 ? 120 : Random.Range(10, 58) * (k < 6 ? 1.2f : 0.6f); var p = Ui.Panel("Drop", sheet, new Color(Paint[1].r, Paint[1].g, Paint[1].b, 0.86f), true); p.type = UnityEngine.UI.Image.Type.Simple; p.raycastTarget = false; var at = mid + (k == 0 ? Vector2.zero : Random.insideUnitCircle.normalized * Random.Range(60, 60 + k * 14)); Ui.Place(p.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), at, new Vector2(r, r * Random.Range(0.85f, 1.3f))); spots.Add((p, Random.Range(6f, 46f))); }
            for (float t = 0; t < 2.6f && sheet != null; t += Time.deltaTime) { foreach (var (i, drip) in spots) { i.rectTransform.anchoredPosition += Vector2.down * drip * Time.deltaTime; var c = i.color; c.a = 0.86f * Mathf.Clamp01((2.6f - t) / 1.4f); i.color = c; } yield return null; }
            if (sheet != null) Destroy(sheet.gameObject);
        }
    }
}
