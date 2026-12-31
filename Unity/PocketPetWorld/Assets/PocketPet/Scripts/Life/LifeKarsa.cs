using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Contracts with the Harrow Group. The first one is a street in Karsa: you walk up it with three men and a woman from
    /// Harrow, it's quiet, and then it isn't. The army's machinery (squad, orders, objective, medevac) does the work; what's
    /// different is the ground, who's on it and how the fight comes: out of the alleys and houses, never the same way twice.
    public partial class Life
    {
        /// Overseas for a company, not for the Army.
        public bool OnContract { get; private set; }
        static readonly string[] HarrowNames = { "Dalton", "Vance", "Boone", "Imani" };
        const int KarsaPay = 2400;
        Workplace karsa;
        bool contractBusy;
        // Where you were when you left, to be put back there.
        Vector3 leftAt; float leftFace; HouseGrid leftGrid; CameraRig.View leftMode; Rect leftBounds;

        float karsaTalkAt, karsaRumble, karsaQuietUntil, karsaFightAt; int karsaLine, karsaSign, karsaFlank; bool karsaKite;
        Transform kite, kiteRotor, kiteTail; AudioSource kiteSound; float kiteAt = -1;
        ParticleSystem karsaDust, karsaSmoke;

        Vector3 K(float x, float z) => deployMap.O + new Vector3(x, 0, z);

        // ---------- There and back ----------

        const int NightPay = 900; bool karsaNight;

        void GoToKarsa(bool night = false)
        {
            if (contractBusy || Deployed) return;
            if (AtWork || ShopIn != null || InCar || InTower || InFight || Underground || Abroad.Here != null || Save.wanted > 0) { landAs = 0; Toast("Finish up here first. The plane leaves from outside.", true); return; }
            karsaNight = night; StartCoroutine(FlyToKarsa());
        }

        IEnumerator FlyToKarsa()
        {
            contractBusy = true; Hud.CloseModal();
            yield return Curtain(1, 0.35f);
            leftAt = You.transform.position; leftFace = You.transform.eulerAngles.y; leftGrid = You.Grid; leftMode = Rig.Mode; leftBounds = Rig.Bounds;
            OnContract = true; Deployed = true; You.ResetAll();
            armorHome = Save.armor; Save.armor = ArmorFull; Save.plates = PlatesMost; int going = landAs == 2 ? aloneZone : 0; aloneZone = 0; onBid = null; WarLight.Winter = going == 3; WarLight.Begin(karsaNight); gogglesOn = karsaNight;
            var zone = ZoneIn(going); while (zone.MoveNext()) yield return zone.Current;
            yield return null;
            You.Look.Rebuild(Save.body, Save.skin, Save.hair, 111, 111, 104, 1, 0); You.Hands?.Restart(); ArmyKit.Hat(You.Look, ArmyKit.Helmet);
            issuedGun = IssuedGun(); if (!Save.guns.Contains(issuedGun)) { Save.guns.Add(issuedGun); Save.armyIssued = issuedGun; }
            Save.gun = issuedGun; if (Save.knives.Count == 0) { Save.knives.Add(0); Save.knife = 0; } mag = -1; magGun = -1; yield return null;
            SpawnSquad(); DeployCamera(0); DressDeployVest(); yield return null;
            if (landAs == 1) AtPost("helipad"); else if (landAs == 2) AloneSetUp(); else StartMission(ContractMission);
            // The street is on the graphics chip and in the light before you see it.
            for (int i = 0; i < 4; i++) yield return null;
            Resources.UnloadUnusedAssets();
            yield return Curtain(0, 0.9f);
            contractBusy = false;
        }

        /// The place itself, the city or the pass, a little every frame and behind the black. You're standing in it already, so what's in
        /// front of you is drawn as it comes and nothing has to be got ready all at once at the end.
        IEnumerator ZoneIn(int to)
        {
            bool pass = to > 0; WarLight.Winter = to == 3; karsa = deployMap = Workplace.Build(transform, new[] { "karsa", "pass", "port", "front" }[to], new Vector3(4800, 0, 200)); You.Grid = deployMap.Grid; You.Place(deployMap.FobSpawn, 0); DeployCamera(0);
            yield return null; if (karsa.Pouring != null) while (karsa.Pouring.MoveNext()) yield return karsa.Pouring.Current;
            var rest = karsa.Varos.Build(); while (rest.MoveNext()) yield return rest.Current;
            CityLadders(); if (to == 3) FrontOpenings(); else if (to == 2) PortOpenings(); else if (pass) PassOpenings(); else KarsaOpenings(); if (karsaNight && !pass) KarsaFires(); KarsaAir(); yield return null;
            var c = karsa.Varos; var o = karsa.O; int yard = pass ? 0 : WarCity.Yard; Dash.WarMap(new Rect(o.x - WarCity.StreetX, o.z - yard, WarCity.Size, WarCity.Size + yard), c.Solids, c.Streets, c.Beds);
        }

        /// What belongs to the place and goes with it.
        void ZoneOut()
        {
            KiteGone(); RadioGone(); UpsGone(); NoOpenings(); plateUntil = 0; deaf = 0; if (karsaDust != null) Destroy(karsaDust.gameObject); if (karsaSmoke != null) Destroy(karsaSmoke.gameObject); karsaDust = karsaSmoke = null;
            Dash.NoWarMap(); NoCityLadders(); karsa?.Varos?.Gone(); FightMap.Beds.Clear(); TakeDown(ref karsa); deployMap = null;
        }

        /// From the city to the pass and back, with everybody who's with you. Behind the curtain only.
        IEnumerator ZoneTo(int to, bool again = false)
        {
            if (karsa == null || karsa.Varos == null || karsa.Varos.Zone == to && !again) yield break; TourGone(); EndMission(); ClearSquad(); ClearFoes(); You.ResetAll(); if (WarLight.Night) { WarLight.End(); WarLight.Begin(false); karsaNight = gogglesOn = false; }
            tourLoose = nightLoose = null; ZoneOut(); yield return null; yield return Resources.UnloadUnusedAssets(); var zone = ZoneIn(to); while (zone.MoveNext()) yield return zone.Current; SpawnSquad(); yield return null;
        }

        void LeaveKarsa() { if (!contractBusy) StartCoroutine(FlyFromKarsa()); }

        IEnumerator FlyFromKarsa()
        {
            contractBusy = true; Hud.CloseModal();
            yield return Curtain(1, 0.4f);
            bool ownWay = frontLand != null; HomeFromKarsa(); bool home = !ownWay && HomeDue && !Shooting || homeTest; if (home) { yield return null; HomeAtLast(); }
            yield return null; yield return null;
            yield return TownBack();
            yield return Curtain(0, 0.8f);
            contractBusy = false; if (home) StartCoroutine(HomeScene());
        }

        /// All of it goes: the street, the light, the squad, the kit.
        void HomeFromKarsa()
        {
            if (!OnContract) return; onBid = null; LakeGone(); TourGone();
            EndMission(); ClearSquad(); ClearFoes(); gogglesOn = false; Save.armor = Mathf.Min(Save.armor, armorHome);
            Deployed = false; OnContract = false; gunOut = false; firing = false; crouched = false; reloadUntil = 0;
            if (deployVest != null) { deployVest.GetComponent<Vests>().Off(); deployVest = null; }
            ReturnIssuedGun(); WarLight.End(); WarLight.Winter = false; ZoneOut();
            ArmyKit.Clear(You.Look); You.Restyle(Save); You.Hands?.Restart(); You.ResetAll();
            You.Grid = leftGrid; You.Place(leftAt, leftFace);
            Rig.Mode = leftMode; Rig.Bounds = leftBounds; Rig.FollowTarget = You.transform; Rig.Focus = leftAt; Rig.Yaw = leftFace; Rig.Snap();
            BackFromTheWar(); if (objChip != null) objChip.gameObject.SetActive(false);
            if (!Shooting) Save.Write();
        }

        /// Gone down on a contract: Harrow flies you home.
        void KarsaDown()
        {
            if (lakeOn) { Gore.Clean(You.Look); Save.hp = 100; LakeGo(lakeDay); return; }
            if (PulledUp()) return; if (missionStage == CellStage) { CellDown(); return; }
            if (missionStage == AloneStage) { AloneDown(); return; } if (missionStage == JobStage || missionStage == BaseStage || missionStage == AttackStage || missionStage == CityStage && Save.tourDay > 0) { TourDown(); return; }
            Gore.Clean(You.Look); Save.hp = 65; Save.armor = 0; HomeFromKarsa(); Sfx("ui_error_004", 0.6f);
            Hud.OpenDial("Medevac", new List<RadialDial.Item> { new RadialDial.Item { Label = "Back on my feet", Icon = "hospital", Pick = () => { } } },
                new RadialDial.Options { Icon = "hospital", MustPick = true, Text = "Vance has you by the vest and she's dragging you backwards, still shooting. Then rotor wash, and nothing.\n\nYou wake up at home. No pay for that one. The street is still there." });
        }

        /// The fires people left burning: the only light in the street at night, besides yours.
        void KarsaFires()
        {
            foreach (var (x, z, warm) in new[] { (35.2f, 22f, 1f), (45.4f, 52.6f, 1.15f), (34.6f, 82.4f, 1), (45.2f, 110f, 1.1f) })
            {
                FireDrum(K(x, z), warm);
            }
        }

        void FireDrum(Vector3 at0, float warm)
        {
            var d = WarProps.Put("firedrum", warLoose); d.position = at0; Flames.Burn(d.position + Vector3.up * 0.86f, 0.22f, 99999, false, d); var at = d.position + Vector3.up * 1.35f; WarLight.Lamp(at, 15, new Color(1, 0.48f, 0.16f) * 1.5f * warm);
            var l = new GameObject("Fire light").AddComponent<Light>(); l.transform.SetParent(d, false); l.transform.localPosition = Vector3.up * 1.35f; l.type = LightType.Point; l.range = 12; l.intensity = 2.6f * warm; l.color = new Color(1, 0.62f, 0.30f); l.shadows = LightShadows.None;
        }

        // ---------- The street before anything happens ----------

        void KarsaAir()
        {
            var mat = Resources.Load<Material>("PocketPet/Particle");
            ParticleSystem Make(string name, int most, float rate, float life, float size0, float size1, Color c, Vector3 box)
            {
                var go = new GameObject(name); var p = go.AddComponent<ParticleSystem>(); p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var m = p.main; m.loop = true; m.prewarm = true; m.startLifetime = life; m.startSpeed = 0; m.startSize = new ParticleSystem.MinMaxCurve(size0, size1); m.startColor = WarLight.Night ? new Color(c.r * 0.05f, c.g * 0.06f, c.b * 0.09f, c.a) : c; m.maxParticles = most; m.simulationSpace = ParticleSystemSimulationSpace.World; m.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f);
                var e = p.emission; e.rateOverTime = rate; var s = p.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = box;
                var f = p.colorOverLifetime; f.enabled = true; f.color = new ParticleSystem.MinMaxGradient(new Gradient { colorKeys = new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, alphaKeys = new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.25f), new GradientAlphaKey(0.7f, 0.6f), new GradientAlphaKey(0, 1) } });
                var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return p;
            }
            // Dust hanging in the light, always round you; and two fires somewhere behind the houses.
            karsaDust = OnFront ? Make("Snow in the air", 900, 210, 4.2f, 0.016f, 0.045f, new Color(1, 1, 1, 0.9f), new Vector3(24, 7, 24)) : Make("Dust in the air", 160, 22, 7, 0.012f, 0.035f, new Color(1, 0.9f, 0.7f, 0.5f), new Vector3(16, 5, 16));
            if (OnFront) { var fall = karsaDust.velocityOverLifetime; fall.enabled = true; fall.space = ParticleSystemSimulationSpace.World; fall.y = -1.15f; fall.x = 0.7f; fall.z = -0.25f; }
            var n = karsaDust.noise; n.enabled = true; n.strength = 0.25f; n.frequency = 0.4f;
            karsaSmoke = Make("Smoke over the roofs", 44, 3.2f, 13, 6, 11, new Color(0.16f, 0.14f, 0.13f, 0.5f), new Vector3(3, 1, 3));
            karsaSmoke.transform.position = (OnFront ? CT(268, 330) + Vector3.up * 3 : OnPort ? CT(284, 178) + Vector3.up * 14 : OnPass ? CT(296, 222) + Vector3.up * 2 : K(13, 96) + Vector3.up * 7); var v = karsaSmoke.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World; v.y = 3.1f; v.x = 1.3f; v.z = 0;
            karsaDust.transform.position = K(40, 14) + Vector3.up * 2; karsaDust.Play(); karsaSmoke.Play();
        }

        readonly List<(Vector3 at, Color color, bool far)> karsaMarks = new List<(Vector3, Color, bool)>();
        static readonly Color MarkSquad = Shapes.Hex("#3DDC97"), MarkFoe = Shapes.Hex("#FF4A3D"), MarkGoal = Shapes.Hex("#FFD257"), MarkHeld = Shapes.Hex("#C98A3A");

        /// The gold mark over where to go, as big in the picture from far off as from close by, and the dots on the corner map.
        void KarsaMark()
        {
            karsaMarks.Clear(); foreach (var a in squad) if (!a.Down) karsaMarks.Add((a.Body.transform.position, MarkSquad, false));
            foreach (var f in foes) if (f.Active && f.Team == 2 && (Time.time - f.LastShot < 1.6f || RoleIs(Pointman) && (f.Pos - You.transform.position).sqrMagnitude < 18 * 18)) karsaMarks.Add((f.Pos, MarkFoe, false));
            if (missionStage == CityStage) for (int k = 0; k < CityPlaces.Length; k++) if (CityHeld(k) && k != cityAt) karsaMarks.Add((new Vector3(CityPlace(k).R.center.x, 0, CityPlace(k).R.center.y), MarkHeld, false));
            if (objBeacon != null && objBeacon.activeSelf)
            {
                karsaMarks.Add((objBeacon.transform.position, MarkGoal, true)); var m = objBeacon.transform.Find("Mark");
                if (m != null) { float d = (m.position - Rig.Cam.transform.position).magnitude; m.localScale = Vector3.one * Mathf.Clamp(d * 0.016f, 0.07f, 1.1f); m.localPosition = Vector3.up * (2.3f + d * 0.012f + 0.06f * Mathf.Sin(Time.time * 2.4f)); }
            }
            Dash.WarMarks(You.transform.position, 1.5f, karsaMarks);
        }

        void StartKarsa()
        {
            cityTrail.Clear(); cityAt = -1; cityWoken = false; karsaTalkAt = Time.time + 7; karsaLine = 0; karsaSign = Random.Range(0, 3); karsaFlank = Random.Range(0, 3); karsaKite = false; karsaRumble = Time.time + 4; karsaQuietUntil = 0;
            order = CrewOrder.Cover; RadioGone(); RadioFresh(); ShutOpenings(); Save.plates = PlatesMost; karsaHid.Clear(); if (kite == null) MakeKite();
            SetObjective(K(40, 40), "Walk up the street");
            Radio("Dalton", "Harrow Two-One, moving. Spread out and watch the windows.");
        }

        static readonly (int who, string line)[][] KarsaQuiet =
        {
            new[] { (1, "Market day, and every shutter's down."), (2, "My cousin does weddings. He asked if I wanted in."), (3, "Two kids just got pulled inside. Left side.") },
            new[] { (2, "You smell that? Somebody's cooking. So where are they?"), (0, "Eyes up, Boone."), (3, "There's a phone ringing. Second floor.") },
            new[] { (3, "Washing's still wet. They left this morning."), (1, "Or they were told to."), (2, "I hate this street.") },
        };

        void KarsaTick(float dt)
        {
            if (lakeOn) { LakeTick(dt); return; }
            float since = Time.time - stageAt; var me = You.transform.position; float z = me.z - deployMap.O.z; int left = foes.FindAll(f => f.Team == 2 && f.Active && !(karsaHid.Contains(f) && (f.Pos - me).sqrMagnitude > 400)).Count;
            if (karsaDust != null) karsaDust.transform.position = me + Flat(Rig.Cam.transform.forward).normalized * 5 + Vector3.up * 2;
            if (OnFront && karsaDust != null) KeepSnowOut();
            KiteTick(dt); KarsaMark();
            // A war going on somewhere else.
            if (Time.time > karsaRumble)
            {
                karsaRumble = Time.time + Random.Range(5f, 16f);
                if (Random.value < 0.45f) PlayClip(Resources.Load<AudioClip>("PocketPet/Places/thunder_far"), 0.16f); else StartCoroutine(FarBurst(Random.Range(2, 6)));
            }
            if (InKarsaCity) CityTrail(me);
            if (missionStage == BaseStage) { BaseTick(dt, me); return; } if (missionStage == JobStage) { JobRun(dt, me, left); return; } if (missionStage == AloneStage) { AloneTick(dt, me, left); return; } if (missionStage == AttackStage) { AttackTick(dt, me, left); return; } if (missionStage == CellStage) { CellTick(dt, me, left); return; } WatcherTick(dt);
            switch (missionStage)
            {
                case CityStage: CityTick(me, left); break;
                case 1:
                    // The quiet. They talk while you walk, and nothing tells you when it ends.
                    if (karsaLine < 3 && Time.time > karsaTalkAt && z > 12 + karsaLine * 5) { var (who, line) = KarsaQuiet[karsaSign][karsaLine++]; Radio(HarrowNames[who], line, 3.2f); karsaTalkAt = Time.time + Random.Range(5.5f, 8f); }
                    if (z > 33 + karsaFlank * 2) { missionStage = 2; stageAt = Time.time; StartCoroutine(FirstShot()); }
                    break;
                case 2:
                    if (since > 9 && left == 0) { KarsaPause(3, K(40, 66), "Push up to the rubble", 3, "Two of them ran into that house, on the right. Door or window, your call."); KarsaHouse(); }
                    break;
                case 3:
                    if (z > 57 && Time.time > karsaQuietUntil) { missionStage = 4; stageAt = Time.time; KarsaSecond(); }
                    break;
                case 4:
                    if (!karsaKite && since > 16) { karsaKite = true; SendKite(); }
                    if (since > 9 && left == 0) KarsaPause(5, K(40, 98), "Keep going to the clock tower", 1, "Everyone still got ten fingers? Good. Keep moving.");
                    break;
                case 5:
                    if (z > 88 && Time.time > karsaQuietUntil) { missionStage = 6; stageAt = Time.time; KarsaLast(); }
                    break;
                case 6:
                    if (since > 9 && left == 0)
                    {
                        missionStage = 7; stageAt = Time.time; HaltFight(); SetObjective(K(40, 122), "Reach the clock tower");
                        Radio("Imani", "That's it. They're running. Listen to that. Nothing.", 3.6f);
                    }
                    break;
                case 7:
                    if (z > 117) { missionStage = 8; KarsaDone(); }
                    break;
            }
            KarsaStragglers(left);
        }

        /// Somebody who can't find you any more goes home. Nobody has to be hunted down behind a wall.
        void KarsaStragglers(int left)
        {
            if (left > 0 && left <= 2 && Time.time - karsaFightAt > 75) foreach (var f in foes) if (f.Team == 2 && f.Active && f.Fight && !f.Calm && Time.time - f.LastShot > 10 && !SeenByYou(f.Pos)) { f.Leaving = true; f.GaveUp = true; f.DownAt = Time.time - 1.2f; if (lockFoe == f) lockFoe = null; }
        }

        bool SeenByYou(Vector3 p) { var v = Rig.Cam.WorldToViewportPoint(p + Vector3.up); return v.z > 0 && v.x > -0.1f && v.x < 1.1f && Clear(You.transform.position, p); }

        void KarsaPause(int next, Vector3 at, string text, int who, string line)
        {
            missionStage = next; stageAt = Time.time; karsaQuietUntil = Time.time + Random.Range(2f, 7f); HaltFight();
            SetObjective(at, text); Radio(HarrowNames[who], line, 3.4f);
            foreach (var a in squad) if (!a.Down) a.Hp = 100;
        }

        void HaltFight() { foreach (var a in squad) a.HasHide = false; }

        IEnumerator FarBurst(int n)
        {
            for (int i = 0; i < n; i++) { PlayClip(Arms.Sound("rifle") ?? Arms.Sound("sniper"), Random.Range(0.025f, 0.05f)); yield return new WaitForSeconds(Random.Range(0.09f, 0.16f)); }
        }

        // ---------- And then it isn't ----------

        /// One round out of a high window, into the wall beside you. Then everybody.
        IEnumerator FirstShot()
        {
            karsaFightAt = Time.time + 4;
            var from = K(33.2f, 74) + Vector3.up * 7.2f; var me = You.transform.position; var gun = Arms.Guns[GunKey("m14")];
            float side = me.x - deployMap.O.x < 40 ? -1 : 1; var hit = K(40 + side * 7.3f, me.z - deployMap.O.z + 1.5f) + Vector3.up * 1.7f;
            Shot(from, hit, gun, false); Spark(hit, false); PlayClip(Arms.Sound("sniper"), 0.9f); WarLight.Flash(from + Vector3.back * 0.5f, 9, 9);
            if (objBeacon != null) objBeacon.SetActive(false);
            yield return new WaitForSeconds(0.55f);
            if (!OnContract || mission < 0) yield break;
            Radio("Vance", "CONTACT! Front! Get behind something!", 2.6f); objectiveText = "Fight through the ambush"; ShowObjective();
            Ash(new[] { K(25, 55.5f), K(33.6f, 55.3f), K(36, 58) }, false);
            Ash(new[] { K(52, 62), K(49, 60.2f), K(45.6f, 60) }, false);
            Ash(new[] { K(38, 84), K(37.5f, 72) }, false);
            yield return new WaitForSeconds(Random.Range(1.4f, 2.6f));
            if (!OnContract || mission < 0 || missionStage != 2) yield break;
            Ash(new[] { K(52, 67), K(49, 66.2f), K(45.5f, 66.2f) }, false);
            Ash(new[] { K(24, 57), K(33.6f, 56.5f) }, true);
        }

        /// Two who went to ground in the open house, listening for you behind the doors.
        readonly List<Foe> karsaHid = new List<Foe>();
        void KarsaHouse()
        {
            foreach (var at in new[] { K(52.6f, 65.4f), K(51.8f, 72.6f) }) { var f = Talon(at, true, 62); karsaHid.Add(f); f.NextShot = Time.time + 2; f.Body.transform.rotation = Quaternion.Euler(0, -90, 0); }
        }

        void KarsaSecond()
        {
            karsaFightAt = Time.time; if (objBeacon != null) objBeacon.SetActive(false);
            Radio("Imani", karsaFlank == 0 ? "Behind us! The alley, behind us!" : "Movement! Both sides!", 2.6f); objectiveText = "Hold the rubble"; ShowObjective();
            Ash(new[] { K(54, 80), K(46.6f, 80), K(44, 82) }, false);
            Ash(new[] { K(56, 81.2f), K(46.8f, 81), K(43.4f, 85) }, true);
            Ash(new[] { K(28, 92.4f), K(33.4f, 91.2f), K(36, 89.5f) }, false);
            Ash(new[] { K(39, 104), K(39, 90) }, false);
            if (karsaFlank == 0) { Ash(new[] { K(24, 55.5f), K(33.8f, 55.2f) }, false); Ash(new[] { K(23.5f, 57), K(33.8f, 56.6f) }, false); }
            else { Ash(new[] { K(28, 99), K(33.4f, 97.4f), K(35.5f, 95.5f) }, false); Ash(new[] { K(44, 105), K(43, 93) }, false); }
        }

        void KarsaLast()
        {
            karsaFightAt = Time.time; if (objBeacon != null) objBeacon.SetActive(false);
            Radio("Dalton", "Here they come! Everything they've got left!", 3); objectiveText = "Last stand"; ShowObjective();
            Ash(new[] { K(51, 105), K(46.4f, 106.2f), K(44, 108) }, false, true);
            Ash(new[] { K(51, 111), K(46.4f, 112.2f), K(43, 112) }, false);
            Ash(new[] { K(38, 123), K(38, 114) }, false); Ash(new[] { K(41, 123.5f), K(42, 116) }, false);
            Ash(new[] { K(36, 122), K(35, 113) }, true); Ash(new[] { K(44, 122), K(45, 116) }, false);
        }

        /// One of the Ash Column, already running: out of a house or an alley to the end of the way, and from there they fight
        /// for themselves.
        void Ash(Vector3[] way, bool tough, bool gunner = false)
        {
            var f = Talon(way[0], false, tough ? 85 : 62); if (gunner) { } f.Rush = f.March = true; f.HasHide = false; f.Phase = 0; f.WayAt = 0; f.Way.Clear(); for (int i = 1; i < way.Length; i++) f.Way.Add(Flat(way[i]));
            f.NextShot = Time.time + Random.Range(1.2f, 2.6f); f.Engaged = Time.time; f.Body.transform.rotation = Quaternion.LookRotation(Flat(way[1] - way[0]));
        }

        /// Running out to where the fight is, before there's any cover to think about. False once they're there (or stuck).
        bool FoeMarch(Foe f, float d, float dt, out Vector3 move, out float speed, ref Vector3 face, out bool mayFire)
        {
            move = Vector3.zero; speed = 0; mayFire = true;
            while (f.WayAt < f.Way.Count && Flat(f.Way[f.WayAt] - f.Pos).sqrMagnitude < 0.36f) f.WayAt++;
            if ((f.Pos - f.StuckAt).sqrMagnitude > 0.16f) { f.StuckAt = f.Pos; f.StuckFor = 0; } else f.StuckFor += dt;
            if (f.WayAt >= f.Way.Count || f.StuckFor > 1.3f) { f.March = f.Rush = false; f.StuckFor = 0; f.Think = Time.time; return false; }
            move = Flat(f.Way[f.WayAt] - f.Pos).normalized; speed = 4.2f; if (Time.time - f.LastShot > 0.4f) face = move; mayFire = d < 13; return true;
        }

        // ---------- Kite ----------

        /// Kite and its two door gunners, made while the squad is still on the base so nothing has to be made in the fight.
        void MakeKite()
        {
            kite = new GameObject("Kite").transform; kite.SetParent(transform, false); kiteAt = -1;
            var model = Skylark.Dress(kite, "bl-kite"); if (model != null) { model.localPosition = new Vector3(0, -1.5f, 0); foreach (var t in model.GetComponentsInChildren<Transform>(true)) if (t.name == "Rotor") kiteRotor = t; else if (t.name == "TailRotor") kiteTail = t; }
            for (int side = -1; side <= 1; side += 2)
            {
                var body = Avatar.Spawn(kite, SquadModels[side < 0 ? 0 : 1], side < 0 ? 2 : 4, 1, Camo, Camo, "Door gunner", -1, 1, 0); body.transform.localPosition = new Vector3(side * 0.92f, -0.81f, 1.25f); body.transform.localRotation = Quaternion.Euler(0, side * 24, 0);
                body.Play("idle", false, true); ArmyKit.Hat(body, ArmyKit.Helmet); Vests.Wear(body, 2, CamoHex);
            }
            kiteSound = kite.gameObject.AddComponent<AudioSource>(); kiteSound.clip = CarSound.Clip("rotor"); kiteSound.loop = true; kiteSound.playOnAwake = false; kiteSound.spatialBlend = 1; kiteSound.minDistance = 14; kiteSound.maxDistance = 160; kiteSound.volume = 0.9f;
            kite.gameObject.SetActive(false);
        }

        /// The company's helicopter comes low down the street, once, with its door gun going.
        void SendKite()
        {
            if (kite == null) MakeKite(); if (kiteAt >= 0) return;
            KiteWay(); kite.position = kiteFrom; kite.gameObject.SetActive(true); kiteSound.Play();
            kiteAt = 0; Radio("Boone", "That's Kite! Heads down!", 2.4f);
        }

        float kiteShot; Vector3 kiteFrom, kiteTo;
        /// Down the first street, as ever; anywhere else, over you, along the way you're looking (up the road in the mountains).
        void KiteWay()
        {
            if (lakeOn || !InKarsaCity || missionStage < CityStage) { kiteFrom = K(40, -70) + Vector3.up * 30; kiteTo = K(41, 210) + Vector3.up * 34; return; }
            var me = Flat(You.transform.position); var f = OnPass ? RoadAt(RoadFar(me)).way : Flat(You.transform.forward).normalized; if (f.sqrMagnitude < 0.1f) f = Vector3.forward; kiteFrom = me - f * 140 + Vector3.up * (OnPort ? 48 : OnPass ? 38 : 30); kiteTo = me + f * 140 + Vector3.up * (OnPort ? 52 : OnPass ? 42 : 34);
        }
        void KiteTick(float dt)
        {
            if (kite == null || kiteAt < 0) return;
            kiteAt += dt / 9.5f; float k = kiteAt; var from = kiteFrom; var to = kiteTo; var kiteOn = Quaternion.Euler(0, Quaternion.LookRotation(Flat(to - from)).eulerAngles.y, 0);
            var at = Vector3.Lerp(from, to, k); at.y -= Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI) * 9; at += kiteOn * Vector3.right * (Mathf.Sin(k * 5) * 1.6f);
            kite.SetPositionAndRotation(at, kiteOn * Quaternion.Euler(9, Mathf.Sin(k * 5 + 1) * 4, Mathf.Sin(k * 5) * -5)); if (kiteRotor != null) kiteRotor.Rotate(0, 1100 * dt, 0, Space.Self); if (kiteTail != null) kiteTail.Rotate(1500 * dt, 0, 0, Space.Self);
            if (k > 0.35f && k < 0.68f && Time.time > kiteShot)
            {
                kiteShot = Time.time + 0.11f; Foe t = null; float best = 40; foreach (var f in foes) if (f.Active && f.Team == 2) { float d = Flat(f.Pos - at).magnitude; if (d < best && Flat(f.Pos - You.transform.position).sqrMagnitude > 36) { best = d; t = f; } }
                var goal = (t != null ? t.Pos : Flat(at) + kiteOn * new Vector3(Random.Range(-4f, 4f), 0, 14)) + new Vector3(Random.Range(-1.6f, 1.6f), 0.05f, Random.Range(-1.6f, 1.6f)); var gun = Arms.Guns[GunKey("m60")];
                Shot(kite.position + kite.right * 1.4f + Vector3.down * 0.6f, goal, gun, false); Spark(goal, false); if (t != null && Random.value < 0.24f) HitFoe(t, gun.Damage, t.Pos + Vector3.up * 1.2f);
            }
            if (k > 1) { kiteAt = -1; kiteSound.Stop(); kite.gameObject.SetActive(false); }
        }

        void KiteGone() { if (kite != null) Destroy(kite.gameObject); kite = kiteRotor = kiteTail = null; kiteAt = -1; }

        // ---------- Paid ----------

        void KarsaDone()
        {
            int k = mission; EndMission(); ClearFoes(); Save.contracts++;
            int bonus = squad.Exists(a => a.Down) ? 0 : 600, pay = MissionPay(k) + bonus + (karsaNight ? NightPay : 0); Earn(pay, "Harrow Group"); Sfx("jingle_skill", 0.8f); Burst(You.Head, Hud.Gold);
            Hud.OpenDial("The clock tower", new List<RadialDial.Item>
            {
                new RadialDial.Item { Label = "Into the city", Icon = "cityscape", Tag = CityLeft == 0 ? null : CityLeft + " places left", Sub = "The rest of Karsa, in any order. $" + HeldPay + " for every place you take back", Pick = () => OpenCity(k) },
                new RadialDial.Item { Label = "Post Nine", Icon = "tent", Sub = "Your bunk, the map table, and a month of work", Pick = () => StartCoroutine(BackToPost("gate")) },
                new RadialDial.Item { Label = "Fly home", Icon = "airplane", Pick = LeaveKarsa },
                new RadialDial.Item { Label = "Walk it again", Icon = "refresh", Sub = "They come another way", Pick = () => StartMission(k) },
            }, new RadialDial.Options { Icon = "shield", MustPick = true, Text = "Dalton sits down on the rubble and unclips the helmet. \"Empty, they said.\"\n\nHarrow pays $" + (pay - bonus).ToString("N0") + (bonus > 0 ? ", and $" + bonus + " more because everybody walked out." : ". Not everybody walked out.") });
            if (!Shooting) Save.Write();
        }
    }
}
