using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace PocketPet
{
    /// Pocket Life: starts the game and runs a day in your life. Builds the home, you,
    /// Mochi, the camera, lights and interface; turns taps into orders; runs the clock,
    /// needs, skills, money, bills and mail.
    public partial class Life : MonoBehaviour
    {
        public LifeSave Save { get; private set; }
        public Sim You { get; private set; }
        public Dog Mochi { get; private set; }
        public Home Home { get; private set; }
        public Hud Hud { get; private set; }
        public CameraRig Rig { get; private set; }
        public int Speed { get; private set; } = 1;
        Creator creator;
        Thing phone;
        float saveClock, thoughtClock = 12, dogNag = 40;
        long pizzaAt = -1;
        static AudioSource sfx;
        static readonly Dictionary<string, AudioClip[]> takes = new Dictionary<string, AudioClip[]>();
        // Fast forward speeds up the clock and whatever you're doing, never your walking or driving
        // (a 6x world made people and cars zip around and the car physics jumpy).
        static readonly float[] TimeScales = { 0, 1, 1, 1 };
        static readonly float[] ClockRates = { 0, 1f / 30f, 0.6f, 3.6f };   // game minutes per real second
        static readonly float[] DoRates = { 0, 0.6f, 1.5f, 3.6f };          // task progress, game minutes per second
        public bool Shooting { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindFirstObjectByType<Life>() != null) return;
            var go = new GameObject("PocketPetWorld");
            go.AddComponent<NativeBridge>();
            go.AddComponent<Life>();
        }

        void Awake()
        {
            Launch.Begin();
            PerfLog.ShareSmallShapes();
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Input.multiTouchEnabled = true;
            DriveLog.Begin(gameObject);
            Screen.orientation = ScreenOrientation.AutoRotation;
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Shooting = File.Exists(Path.Combine(Application.persistentDataPath, "shots.flag"));
            // The flag file can name one tour, so a test build never has to be changed back before TestFlight.
            if (Shooting) { var tour = File.ReadAllText(Path.Combine(Application.persistentDataPath, "shots.flag")).Trim(); if (tour != "") OnlyShots = tour; }
            CameraRig.Touring = Shooting && !(OnlyShots ?? "").StartsWith("eyes") && !(OnlyShots ?? "").StartsWith("train");
            if (OnlyShots == "walls" || (OnlyShots ?? "").StartsWith("wallscan")) MeshDiet.Off = true;   // the wall audit reads meshes back
            sfx = gameObject.AddComponent<AudioSource>();
            sfx.playOnAwake = false;

            Save = Shooting ? new LifeSave() : LifeSave.Load();
            if (OnlyShots == "fieldmem") { var own = new BizState { id = "eastgate", bought = Save.day, visit = Save.day, week = Save.day, prices = new int[Ceo.Def("eastgate").Items.Length], stars = 3.2f }; for (int i = 0; i < own.prices.Length; i++) own.prices[i] = 100; Save.empire.owned.Add(own); Save.fieldTier = 3; }
            awayFrom = Save.lastSeen; if (!Shooting) AskComeBack();
            if (!Shooting) StartCoroutine(AwayCheck(4f));
            ShapeShelf.Off = MeshDiet.Off; ShapeShelf.Taking = true; KitLater.Check = OnlyShots == "kitsame";
            Town.GrowAhead();
            Launch.Did("your save");
            Basement.Yours = BuiltGarages; Home = Home.Build(transform);
            Rig = CameraRig.Build(transform, Home.Center);
            Rig.Bounds = new Rect(-8, -14, 30, 32);
            Rig.Yaw = 30; Rig.Pitch = 52; Rig.Distance = 20;
            Home.SetCamera(Rig.Cam);
            Lighting.Build(transform, Rig.Cam);
            Perf = PerfLog.Build(transform);
            Perf.Free = Shooting; Perf.Eye = Rig.Cam.transform;
            Perf.Covered = () => Frozen && MapUp && (!Shooting || OnlyShots == "freeze");
            Perf.Where = () => muleOn && mine != null ? $"in the Mule, {mine.Id} {muleAt - mine.O:0}, heat {muleHeat:0.0}, hull {muleHull:0}, {foes.Count} guards" : suitOn ? SuitWhere() : (Abroad.Here != null ? Abroad.Here.Id : "home") + (InCar ? " driving " : Inside ? " inside " : " on foot ") + You.transform.position.ToString("0");
            You = Sim.Spawn(transform, Home, Save, new Vector3(4.5f, 0, 1.8f)); RoomSkin.Player = You.transform;
            Avatar.Player = You.transform;
            Mochi = Dog.Spawn(transform, Home, You, new Vector3(5.5f, 0, 2.6f));
            Hud = Hud.Build(transform, this, Rig.Cam);
            Launch.Did("home, people and screens");
            Launch.Run(
                SetUpMochi, SetUpShower, SetUpOutside, SetUpPhone, SetUpTown, SetUpWork, SetUpHustles, SetUpPeople, SetUpCapybaras, SetUpCars, SetUpGigs, SetUpRooms,
                SetUpEstate, SetUpMap, SetUpCombat, SetUpMoves, SetUpControls, SetUpWillow, SetUpGarage, SetUpGunRoom, SetUpSuperCar, RestoreOldCars, RefreshFleet, SetUpLiftRide,
                SetUpStreetSales, SetUpFlats, SetUpPolice, SetUpClub, SetUpLounge, SetUpCeo, SetUpDunes, SetUpPalm, SetUpPalmLife, SetUpPinecrest, SetUpCoop,
                SetUpCottage, SetUpBowl, SetUpTowers, SetUpSniper, SetUpCooking, SetUpAirport, SetUpPhoneApps, SetUpStrip, SetUpSlide, SetUpCircuit, SetUpGarages, SetUpBasements,
                SetUpLegends, SetUpAutoWorld, SetUpWeather, SetUpQuickCash, SetUpGlimmer, SetUpDesign, SetUpHarbor2, SetUpFun, SetUpAuto, SetUpField, SetUpMotoShop, SetUpScores, SetUpCrowd, SetUpStory, SetUpHigh);
            KitLater.All(); Launch.Did("the last kits"); CleanUpWorld();     // last: more gas stations, then clear out invisible walls
            Launch.Did("CleanUpWorld");
            KitLater.All(); Town.Wild();        // trees and bushes on whatever land is still empty
            Launch.Did("Wild");
            KitLater.All(); Town.MountainPainted();
            Town.Bundle();
            Launch.Did("Bundle");
            Debug.Log("[PocketPet] Sorted by size: " + Reach.Sort(Town.transform) + " and " + Reach.Sort(transform, false));   // the town, then insides, cars and people
            Meadow.Learn(Home.transform);      // no grass through your floors, patio or driveway
            Launch.Did("Sort");
            var diet = MeshDiet.Release(transform);
            Debug.Log("[PocketPet] Spare mesh copies freed: " + diet.count + " meshes, " + diet.bytes / (1024 * 1024) + " MB");
            Launch.Did("MeshDiet");
            ShapeShelf.Open(Town.transform, Town.ShownWithin()); OutOfSight.Open(Town.transform, Rig.Cam); Kit.Slim(); if (!MeshDiet.Off) Town.ForgetFootprints();
            Launch.Did("ShapeShelf.Open");
            var keeper = gameObject.AddComponent<ShapeShelfKeeper>(); keeper.Rig = Rig; keeper.Game = this;
            StartCoroutine(ComeBackHome());      // before the loading screen goes
            StartCoroutine(TidyUp());
            StartCoroutine(TellLastFlightCrash());

            Hud.SpeedPicked += SetSpeed;
            Hud.PhonePressed += OpenPhone;
            Hud.RunToggled += on => You.Run = on;
            You.Driving = true;   // the thumbstick is always live on foot
            You.Started += OnStarted;
            You.Finished += j => { if (j.Thing == Mochi.Spot) Mochi.Release(); };
            You.Finished += OnDoorFinished;
            SetSpeed(1);

            if (CameraRig.FirstPerson) { Rig.FollowTarget = You.transform; Rig.Snap(); }
            if (!Save.created && !Shooting) OpenCreator();
            if (Shooting) StartCoroutine(Shots());
        }

        // ---------- Sound ----------

        public static void Sfx(string name, float volume = 1)
        {
            if (sfx == null) return;
            // Every sound is a real recording. Some have several takes (ui_click_002, _b, _c...), so taps never sound copied.
            if (!takes.TryGetValue(name, out var l))
            {
                var got = new List<AudioClip>();
                var first = Resources.Load<AudioClip>("PocketPet/Audio/" + name);
                if (first != null) got.Add(first);
                for (char c = 'b'; c <= 'f'; c++) { var more = Resources.Load<AudioClip>("PocketPet/Audio/" + name + "_" + c); if (more == null) break; got.Add(more); }
                takes[name] = l = got.ToArray();
            }
            if (l.Length > 0) sfx.PlayOneShot(l[UnityEngine.Random.Range(0, l.Length)], volume);
        }

        public static string DayName(int day) => ((DayOfWeek)(day % 7)).ToString();

        // ---------- Speed and clock ----------

        public void SetSpeed(int speed)
        {
            Speed = Mathf.Clamp(speed, 0, 3);
            Time.timeScale = Frozen ? 0 : TimeScales[Speed];
        }

        /// The big map stops the whole game while it's up: cars, people, police and the clock, with the
        /// sound off. It sits on top of the game speed instead of changing it, so closing the map goes
        /// back to exactly where you were, and in two-player it never pauses your partner's phone.
        public bool Frozen { get; private set; }

        void Freeze(bool on)
        {
            if (Frozen == on) return;
            Frozen = on;
            Time.timeScale = on ? 0 : TimeScales[Speed];
            if (sfx != null) sfx.ignoreListenerVolume = true;      // the map's own taps still click
            AudioListener.volume = on ? 0 : 1;
        }

        Vector3 lockAt; bool lockInside;

        /// Hands-free running stops when you go through a door, pick something to do or leave your feet.
        void RunLockTick()
        {
            if (!Hud.Stick.Locked) { lockAt = You.transform.position; lockInside = Inside; return; }
            var at = You.transform.position;
            if (InCar || Sniping || garageRide || onCoaster || towerRide || Hud.Busy || You.Current != null || Inside != lockInside || (at - lockAt).sqrMagnitude > 64) Hud.Stick.Unlock();
            lockAt = at; lockInside = Inside;
        }

        /// Once the world stands: throw out what was only needed to build it.
        IEnumerator TidyUp()
        {
            yield return null; for (int i = 0; i < 3 && opensAbroad; i++) yield return null;
            Launch.Did("rest"); yield return null; Launch.Did("first pictures");
            string launch = Launch.End(14); Perf.Write(launch); Debug.Log("[PocketPet] " + launch); if (Shooting) Debug.Log("[PocketPet] " + Launch.All);
            Trees.Forget();
            var op = Resources.UnloadUnusedAssets(); while (!op.isDone) yield return null;
            long clean = Launch.Now; GC.Collect(); double cleanMs = (Launch.Now - clean) * 1000.0 / System.Diagnostics.Stopwatch.Frequency; Perf.Write($"cleaning all script memory once: {cleanMs:0} ms, {GC.GetTotalMemory(false) >> 20} MB held"); if (Shooting) Debug.Log($"[PocketPet] cleaning all script memory once: {cleanMs:0} ms, {GC.GetTotalMemory(false) >> 20} MB held");
            yield return OnePass.Check(line => { Perf.Write(line); Debug.Log("[PocketPet] " + line); });
            Debug.Log("[PocketPet] World built, holding " + PerfLog.UsedGb.ToString("0.00") + " GB (" + PerfLog.Split() + ")");
        }

        long Now => (long)Save.day * 1440 + (long)Save.minute;

        void Update()
        {
            try { PerfLog.At("HandleInput"); HandleInput(); } catch (Exception e) { Broke("HandleInput", e); }
            if (creator != null) return;
            if (Frozen)
            {
                LatePhotosTick();
                if (PhotoUp) { PhotoTick(); CoopTick(); VoiceTick(); return; }
                if (MapUp) { CoopTick(); VoiceTick(); return; }      // your partner stays connected
                Freeze(false);
            }

            bool asleep = You.Current != null && You.Current.Act.Asleep && You.Current.Step == Sim.Job.Phase.Do;
            // The clock: at normal speed a game minute takes 30 real seconds, so the day barely moves
            // while you play. Fast forward runs it at 0.6 game minutes a second, double fast forward 6x that.
            // Whatever you're doing still moves along at the fast-forward pace, so tasks don't drag.
            float perSecond = asleep ? 100f : Speed == 1 && Locked ? 1.0f : ClockRates[Speed];   // a full night goes by in about five seconds
            float minutes = Time.deltaTime * perSecond;
            float doing = asleep ? minutes : Time.deltaTime * DoRates[Speed];
            if (Speed == 0 || InMine || OnConvoy) minutes = 0;      // while you're down there, everything at home waits
            int dayBefore = Save.day;
            float minuteBefore = Save.minute;
            Save.minute += minutes;
            while (Save.minute >= 1440) { Save.minute -= 1440; Save.day++; }
            if (Save.day != dayBefore) { try { NewDay(); } catch (Exception e) { Broke("NewDay", e); } }
            try { PerfLog.At("Needs"); Needs.Tick(Save, minutes / 60f, asleep); } catch (Exception e) { Broke("Needs", e); }
            Save.dogFood = Mathf.Clamp(Save.dogFood - minutes / 60f * 1.0f, 0, 100);
            Save.dogFun = Mathf.Clamp(Save.dogFun - minutes / 60f * 1.1f, 0, 100);
            Save.dogLove = Mathf.Clamp(Save.dogLove - minutes / 60f * 0.5f, 0, 100);
            EyesBefore();
            try { if (!InCar && !InBootCamp && !armyScript) You.Tick(doing, this); } catch (Exception e) { Broke("You.Tick", e); }
            EyesAfter();
            try { PerfLog.At("TownTick"); TownTick(); } catch (Exception e) { Broke("TownTick", e); }
            try { PerfLog.At("DoorsTick"); DoorsTick(); } catch (Exception e) { Broke("DoorsTick", e); }
            try { PerfLog.At("WorkTick"); WorkTick(minutes, minuteBefore); } catch (Exception e) { Broke("WorkTick", e); }
            // Stands, shops and gigs keep busy at the working pace.
            try { PerfLog.At("HustleTick"); HustleTick(doing); } catch (Exception e) { Broke("HustleTick", e); }
            try { PerfLog.At("AirlineTick"); AirlineTick(Mathf.Max(doing, minutes)); } catch (Exception e) { Broke("AirlineTick", e); }
            try { PerfLog.At("PeopleTick"); PeopleTick(minutes); } catch (Exception e) { Broke("PeopleTick", e); }
            try { PerfLog.At("ReactTick"); ReactTick(); } catch (Exception e) { Broke("ReactTick", e); }
            try { PerfLog.At("MindsTick"); MindsTick(); } catch (Exception e) { Broke("MindsTick", e); }
            try { PerfLog.At("RadioTick"); RadioTick(); } catch (Exception e) { Broke("RadioTick", e); }
            try { PerfLog.At("CarsTick"); CarsTick(); } catch (Exception e) { Broke("CarsTick", e); }
            try { PerfLog.At("DayLight"); DayLight(); } catch (Exception e) { Broke("DayLight", e); }
            try { PerfLog.At("Autonomy"); Autonomy(); } catch (Exception e) { Broke("Autonomy", e); }
            try { PerfLog.At("PizzaArrives"); if (pizzaAt > 0 && Now >= pizzaAt) PizzaArrives(); } catch (Exception e) { Broke("PizzaArrives", e); }
            try { PerfLog.At("MapTick"); MapTick(); } catch (Exception e) { Broke("MapTick", e); }
            try { PerfLog.At("TripTick"); TripTick(); } catch (Exception e) { Broke("TripTick", e); }
            try { PerfLog.At("CombatTick"); CombatTick(); } catch (Exception e) { Broke("CombatTick", e); CombatFailSafe(); }
            try { PerfLog.At("StoryTick"); StoryTick(); } catch (Exception e) { Broke("StoryTick", e); }
            try { PerfLog.At("MovesTick"); MovesTick(); } catch (Exception e) { Broke("MovesTick", e); }
            try { PerfLog.At("ControlsTick"); ControlsTick(); ToolTick(Time.deltaTime); ThumbTick(); } catch (Exception e) { Broke("ControlsTick", e); }
            try { PerfLog.At("WillowTick"); WillowTick(); } catch (Exception e) { Broke("WillowTick", e); }
            try { PerfLog.At("RoomsTick"); RoomsTick(); } catch (Exception e) { Broke("RoomsTick", e); }
            try { PerfLog.At("PlaceTick"); if (InPlane && !InMine) PocketPet.Place.InTheAir(); Town.PlaceTick(InCar && MyCar != null ? MyCar.transform.position : You.transform.position); } catch (Exception e) { Broke("PlaceTick", e); }
            try { PerfLog.At("WashTick"); WashTick(); } catch (Exception e) { Broke("WashTick", e); }
            try { PerfLog.At("WarmTick"); WarmTick(); } catch (Exception e) { Broke("WarmTick", e); }
            try { PerfLog.At("GarageTick"); GarageTick(); } catch (Exception e) { Broke("GarageTick", e); }
            try { PerfLog.At("BayTick"); BayTick(); } catch (Exception e) { Broke("BayTick", e); }
            try { PerfLog.At("CottageTick"); CottageTick(); } catch (Exception e) { Broke("CottageTick", e); }
            try { PerfLog.At("HomeLotTick"); HomeLotTick(); } catch (Exception e) { Broke("HomeLotTick", e); }
            try { PerfLog.At("HideoutTick"); HideoutTick(); } catch (Exception e) { Broke("HideoutTick", e); }
            try { PerfLog.At("HomesTick"); HomesTick(); } catch (Exception e) { Broke("HomesTick", e); }
            try { PerfLog.At("SuperTick"); SuperTick(); } catch (Exception e) { Broke("SuperTick", e); }
            try { PerfLog.At("HatchTick"); HatchTick(); } catch (Exception e) { Broke("HatchTick", e); }
            try { PerfLog.At("TowTick"); TowTick(); } catch (Exception e) { Broke("TowTick", e); }
            try { PerfLog.At("ParkTick"); ParkTick(); } catch (Exception e) { Broke("ParkTick", e); }
            try { PerfLog.At("ShowerTick"); ShowerTick(); } catch (Exception e) { Broke("ShowerTick", e); }
            try { PerfLog.At("ClubTick"); ClubTick(); PartyTick(); } catch (Exception e) { Broke("ClubTick", e); }
            try { PerfLog.At("DunesTick"); DunesTick(); } catch (Exception e) { Broke("DunesTick", e); }
            try { PerfLog.At("NightRaceTick"); NightRaceTick(); } catch (Exception e) { Broke("NightRaceTick", e); }
            try { PerfLog.At("StripTick"); StripTick(); } catch (Exception e) { Broke("StripTick", e); }
            try { PerfLog.At("LegendsTick"); LegendsTick(); } catch (Exception e) { Broke("LegendsTick", e); }
            try { PerfLog.At("AutoWorldTick"); AutoWorldTick(); } catch (Exception e) { Broke("AutoWorldTick", e); }
            try { PerfLog.At("MotoShopTick"); MotoShopTick(); } catch (Exception e) { Broke("MotoShopTick", e); }
            try { PerfLog.At("ScoreTick"); ScoreTick(); } catch (Exception e) { Broke("ScoreTick", e); }
            try { PerfLog.At("SlideTick"); SlideTick(); } catch (Exception e) { Broke("SlideTick", e); }
            try { PerfLog.At("CircuitTick"); CircuitTick(); } catch (Exception e) { Broke("CircuitTick", e); }
            try { PerfLog.At("PalmTick"); PalmTick(); } catch (Exception e) { Broke("PalmTick", e); }
            try { PerfLog.At("PalmLifeTick"); PalmLifeTick(); } catch (Exception e) { Broke("PalmLifeTick", e); }
            try { PerfLog.At("ManorTick"); ManorTick(); } catch (Exception e) { Broke("ManorTick", e); }
            try { PerfLog.At("PinecrestTick"); PinecrestTick(); } catch (Exception e) { Broke("PinecrestTick", e); }
            try { PerfLog.At("CoopTick"); CoopTick(); } catch (Exception e) { Broke("CoopTick", e); }
            try { PerfLog.At("VoiceTick"); VoiceTick(); } catch (Exception e) { Broke("VoiceTick", e); }
            try { PerfLog.At("RunnerTick"); RunnerTick(minutes); } catch (Exception e) { Broke("RunnerTick", e); }
            try { PerfLog.At("NetworkTick"); NetworkTick(minutes); } catch (Exception e) { Broke("NetworkTick", e); }
            try { PerfLog.At("LoungeTick"); LoungeTick(); } catch (Exception e) { Broke("LoungeTick", e); }
            try { PerfLog.At("TowerTick"); TowerTick(); } catch (Exception e) { Broke("TowerTick", e); }
            try { PerfLog.At("StayTick"); StayTick(); } catch (Exception e) { Broke("StayTick", e); }
            try { PerfLog.At("NoticeTick"); NoticeTick(); } catch (Exception e) { Broke("NoticeTick", e); }
            try { PerfLog.At("TipsyTick"); TipsyTick(); } catch (Exception e) { Broke("TipsyTick", e); }
            try { PerfLog.At("HighTick"); HighTick(); } catch (Exception e) { Broke("HighTick", e); }
            try { PerfLog.At("QuickTick"); QuickTick(minutes); } catch (Exception e) { Broke("QuickTick", e); }
            try { PerfLog.At("GlimTick"); GlimTick(); } catch (Exception e) { Broke("GlimTick", e); }
            try { PerfLog.At("DesignTick"); DesignTick(); } catch (Exception e) { Broke("DesignTick", e); }
            try { PerfLog.At("Harbor2Tick"); Harbor2Tick(); } catch (Exception e) { Broke("Harbor2Tick", e); }
            try { PerfLog.At("FunTick"); FunTick(); } catch (Exception e) { Broke("FunTick", e); }
            try { PerfLog.At("FieldTick"); FieldTick(); } catch (Exception e) { Broke("FieldTick", e); }
            try { PerfLog.At("FlyTick"); FlyTick(); } catch (Exception e) { Broke("FlyTick", e); }
            try { PerfLog.At("SniperTick"); SniperTick(); } catch (Exception e) { Broke("SniperTick", e); }
            try { PerfLog.At("AirportTick"); AirportTick(); } catch (Exception e) { Broke("AirportTick", e); }
            try { PerfLog.At("ResumeAfterDecision"); if (decisionSpeed >= 0 && !Hud.Busy) ResumeAfterDecision(); } catch (Exception e) { Broke("ResumeAfterDecision", e); }

            try { PerfLog.At("StickTick"); StickTick(); } catch (Exception e) { Broke("StickTick", e); }
            try { PerfLog.At("RunLockTick"); RunLockTick(); } catch (Exception e) { Broke("RunLockTick", e); }
            try
            {
                if (Hud.Walking && !InCar && !InTank && !InHeli && !InShip && !InJet && !InPlane && !bullOn && !Sniping && !garageRide && !onCoaster && !LabBusy)
                {
                    var v = Hud.Stick.Value;
                    if (v.sqrMagnitude > 0.0004f) Rig.FollowTarget = You.transform;   // the camera keeps up with you
                    v = EyesWalk(v);
                    var yaw = Quaternion.Euler(0, Rig.Yaw, 0);
                    You.Drive(TipsyWalk(yaw * new Vector3(v.x, 0, v.y)));
                    Rig.IgnoreFinger = Hud.Stick.Finger;
                }
            }
            catch (Exception e) { Broke("walk", e); }
            try { EyesTick(); } catch (Exception e) { Broke("EyesTick", e); }
            PerfLog.At("");      // the rest of the frame is drawing, loading and coroutines

            ReturnTick();
            saveClock += Time.unscaledDeltaTime;
            if (saveClock > 10 && !Shooting) { saveClock = 0; Save.Write(); }
        }

        float pausedAt = -1;
        void OnApplicationPause(bool paused)
        {
            if (paused) { pausedAt = Time.realtimeSinceStartup; awayFrom = UnixNow; if (!Shooting) { LeavingNow(); Save.Write(); } return; }
            Save.leftAt = 0;
            if (!Shooting && awayFrom > 0) StartCoroutine(AwayCheck(0.5f));
            if (pausedAt >= 0 && Time.realtimeSinceStartup - pausedAt > 4f) CoopResumed();
            pausedAt = -1;
        }
        void OnApplicationQuit() { link?.Dispose(); if (!Shooting) Save.Write(); }

        void NewDay()
        {
            if (Save.day % 7 == 0 && !Save.billsOff)
            {
                Save.billsDue += WeeklyBills;
                Toast("New bills arrived in the mailbox ($" + WeeklyBills + ").");
            }
            Toast("Good morning! It's " + DayName(Save.day) + ".");
            WorkNewDay();
            GossipNewDay();
            CottageNewDay();
            HustleNewDay();
            BlockNewDay(); UnderNewDay(); VaultNewDay();
            QuickNewDay();
            GlimNewDay();
            DesignNewDay();
            Harbor2NewDay();
            FunNewDay();
            FieldNewDay(); PlanesNewDay();
            PeopleNewDay();
            CarsNewDay();
            RealtyNewDay();
            CeoNewDay(); AgentsNewDay();
            IronwoodNewDay();
            CompanyNewDay();
            LoveNewDay(); StudioNewDay();
        }

        // ---------- Day and night ----------

        public PerfLog Perf { get; private set; }

        /// How far things of 5 to 11 m show once the suit is high up, against what they do on the ground.
        public static float HighSmall = 0.7f;

        void DayLight()
        {
            float hour = Save.minute / 60f;
            float sunHour = Season.Sun(hour), day = Mathf.Clamp01(Mathf.InverseLerp(5.5f, 7.5f, sunHour)) * Mathf.Clamp01(Mathf.InverseLerp(20.5f, 18.5f, sunHour));
            bool room = Inside || works != null || Home.IsInside(Rig.Focus);
            Sky.CityGlow = Mathf.MoveTowards(Sky.CityGlow, dimTown ? 0 : Rig.Focus.x < Mtn.East || Rig.Focus.z < -5000 ? 0.15f : 1, Time.unscaledDeltaTime * 0.3f);
            Sky.Tick(hour, Save.day, Lighting.Sun, room);
            WeatherTick(hour, room || WarLight.On);
            WarLight.Tick(Lighting.Sun); if (works != null) WorksLight(); LabLight();
            int tier = Perf != null && !Shooting ? Perf.Tier : OnlyShots == "viewsolder" ? 1 : 0;   // that tour shows what a 6 GB iPhone draws
            if (sharpPin > 0) Lighting.DrawAt(sharpPin); else if (Shooting) Lighting.DrawAt(1); else Lighting.Sharp(tier);
            // A slower look only means fewer dots to draw. Grass and small things stay as they are, except on a 6 GB phone; shadows get as many dots as the picture can show (SmallDots).
            if (!PerfLog.OlderPhone && OnlyShots != "viewsolder") tier = 0; else tier = Mathf.Min(tier, 1);
            bool west = Abroad.Here != null && Abroad.Here == Abroad.Coast; float high = suitOn && !InMine ? Mathf.InverseLerp(25, 50, Rig.Cam.transform.position.y) : 0; Reach.High = Mathf.Lerp(1, HighSmall, high); Lighting.SetReach(works != null ? 120 : WarLight.On ? 40 : room ? 24 : Mathf.Clamp(70 + (Rig.Cam.transform.position.y - (west ? West.TownY : 0)) * 2.2f, 80, 190) * (west ? Mathf.Lerp(0.6f, 1, day * 3) : 1), tier);   // the West's streets lie at TownY, home's at 0
            Lighting.SliceFor(FlyRoom(), suitOn ? 10 : 24);
            Reach.Cabin = Vessel.Here != null && !Vessel.Here.House && !CabinFull && Rig.Cam.fieldOfView > 30 && Vessel.Under(Rig.Cam.transform.position) ? 0.6f : 1;
            Reach.Apply(Rig.Cam, tier);
            var eye = Rig.Cam.transform; var grassAt = Rig.Focus;
            if (Rig.Mode == CameraRig.View.Scope) { grassAt = eye.position + Vector3.ProjectOnPlane(eye.forward, Vector3.up) * 5; grassAt.y = InPlane ? flyGround : You.transform.position.y; }
            // On foot in the hills and in the big lands only the body is lifted: the feet themselves stay at height 0, far below the grass.
            if (!InCar && !InPlane && grassAt.y < 0.05f && You != null) grassAt.y = CameraRig.Lifted(You.transform).y;
            Meadow.Tick(grassAt, room || InPlane && eye.position.y > flyGround + 32 ? 0 : tier == 0 ? 1 : 0.5f);
            float lamps = 1 - Mathf.Clamp01(Mathf.InverseLerp(6.5f, 8f, sunHour) * Mathf.InverseLerp(19.5f, 18f, sunHour)), house = dimTown ? 0 : lamps;
            // Anything destroyed since (a neighbor house torn down for a new lot) drops off the lists.
            for (int i = Home.Lamps.Count - 1; i >= 0; i--)
            {
                var l = Home.Lamps[i];
                if (l == null) { Home.Lamps.RemoveAt(i); continue; }
                l.enabled = house > 0.05f;
                l.intensity = Mathf.Lerp(0, l.range > 3.5f ? 1.1f : 0.8f, house);
            }
            for (int i = Home.LampGlows.Count - 1; i >= 0; i--)
            {
                var g = Home.LampGlows[i];
                if (g == null) { Home.LampGlows.RemoveAt(i); continue; }
                g.enabled = house > 0.3f;
            }
            TownLights(lamps);
            if (Lighting.Grade != null) Lighting.Grade.postExposure.value = WarLight.On ? 0.35f : Mathf.Lerp(0.95f, 0.35f, day);
        }

        // ---------- Input ----------

        Vector2 downAt;
        bool downOverUi;

        void HandleInput()
        {
            if (creator != null) { creator.Tick(); return; }
            if (PhotoUp) return;
            if (InBootCamp) return;
            if (Building) { if (!buildDriven) BuildInput(); return; }
            if (Sniping) { SniperInput(); return; }
            if (InPlane) return;
            bool overUi = false;
            Vector2 pos = Input.touchCount > 0 ? Input.GetTouch(0).position : (Vector2)Input.mousePosition;
            bool down = Input.touchCount > 0 ? Input.GetTouch(0).phase == TouchPhase.Began : Input.GetMouseButtonDown(0);
            bool up = Input.touchCount > 0 ? (Input.GetTouch(0).phase == TouchPhase.Ended) : Input.GetMouseButtonUp(0);
            if (down) { downAt = pos; downTime = Time.unscaledTime; holdFired = false; downOverUi = Hud.OverUi(pos) || (Hud.Walking && Input.touchCount > 0 && Input.GetTouch(0).fingerId == Hud.Stick.Finger); }
            overUi = downOverUi || Hud.Busy;
            if (!Hud.Busy) Rig.HandleGestures(overUi);
            bool held = Input.touchCount > 0 ? Input.GetTouch(0).phase != TouchPhase.Ended && Input.GetTouch(0).phase != TouchPhase.Canceled : Input.GetMouseButton(0);
            bool still = (pos - downAt).magnitude < Screen.dpi * 0.08f + 8;
            // Press and hold a door or your car for everything else you can do with it.
            if (held && !holdFired && !overUi && !InCar && Input.touchCount <= 1 && still && Time.unscaledTime - downTime > 0.45f) { holdFired = true; Tap(pos, true); }
            if (up && !holdFired && !overUi && !InCar && Input.touchCount <= 1 && still) Tap(pos);
        }

        float downTime;
        bool holdFired;

        void Tap(Vector2 screen, bool full = false)
        {
            if (!full && WorkTap(screen)) return;
            if (garageRide) { LetGoTap(); return; } if (LabBusy) return;
            var ray = Rig.Cam.ScreenPointToRay(screen);
            var hits = Physics.RaycastAll(ray, 400);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var h in hits)
            {
                if (h.collider.GetComponentInParent<Sim>() == You) { OpenSelfMenu(screen); return; }
                var t = h.collider.GetComponentInParent<Thing>();
                if (t != null && (!CanTouch(t) || BehindWall(t, h.point))) continue;
                if (t != null && !full && TryPrimary(t)) return;
                if (t != null && (t.Menu != null || t.Acts.Exists(a => !a.Hidden))) { OpenThingMenu(t, screen); return; }
            }
            if (full || You.Bike != null) return;      // riding: a stray tap doesn't throw you off
            TapFloor(ray, screen);
        }

        /// Bare floor does nothing: the stick is for walking, and a stray thumb never takes you anywhere.
        void TapFloor(Ray ray, Vector2 screen)
        {
            var ground = new Plane(Vector3.up, Vector3.up * (Rooftops.On != null ? Rooftops.On.Y : ParkingGarage.FootY));
            if (ground.Raycast(ray, out float d))
            {
                var p = ray.GetPoint(d);
                // Looking down at yourself: your own feet are you.
                if (Rig.Eyes && Rig.ShoulderPitch > 38 && Flat(p - You.transform.position).magnitude < 0.6f) { OpenSelfMenu(screen); return; }
                // Bare floor does nothing: the stick is for walking, and a stray thumb never takes you anywhere.
            }
        }

        public void OpenThingMenu(Thing t, Vector2 screen)
        {
            if (t.Menu != null) { var custom = t.Menu(); Hud.OpenMenu(t.Title, screen, custom); return; }
            var list = new List<Hud.Choice>();
            foreach (var a in t.Acts)
            {
                if (a.Hidden) continue;
                var act = a;
                string why = a.Blocked?.Invoke(Save) ?? PowerBlock(t);
                bool afford = CanBuy(Save, CostOf(a));
                list.Add(new Hud.Choice
                {
                    Title = a.Name,
                    Sub = why ?? Describe(a),
                    Enabled = why == null && afford,
                    Tint = a.Main.HasValue ? Needs.BarColor(Save[a.Main.Value]) : a.Trains.HasValue ? Hud.Gold : (Color?)null,
                    Pick = () => { You.Use(t, act); if (Speed == 0) SetSpeed(1); }
                });
            }
            Hud.OpenMenu(t.Title, screen, list);
        }

        string Describe(Act a)
        {
            if (a.App) return "Opens right away";
            var parts = new List<string>();
            if (CostOf(a) > 0) parts.Add("-$" + CostOf(a)); else if (a.Cost > 0) parts.Add("Free (veteran)");
            if (a.Pay > 0) parts.Add("+$" + ActPay(a).ToString("N0"));
            if (a.Main.HasValue) parts.Add(Needs.Names[(int)a.Main.Value]);
            if (a.Trains.HasValue) parts.Add(Skills.Names[(int)a.Trains.Value] + " skill");
            if (a.Minutes >= 60 && !a.UntilFull) parts.Add((a.Minutes / 60f).ToString("0.#") + " h");
            return string.Join("  ·  ", parts);
        }

        void OpenSelfMenu(Vector2 screen)
        {
            phone.Stand = You.transform.position; phone.Face = You.transform.eulerAngles.y;
            phone.Title = Save.name; OpenThingMenu(phone, screen);
        }

        // ---------- Doing things ----------

        public void Apply(Sim.Job job, float minutes)
        {
            var a = job.Act;
            float h = minutes / 60f;
            if (a.Main.HasValue) Save[a.Main.Value] += a.Gain * (a.Gain > 0 ? 2f : 1f) * h;   // refills count double
            foreach (var (need, rate) in a.Also) Save[need] += rate * h;
            if (a.Trains.HasValue)
            {
                int i = (int)a.Trains.Value;
                int before = Skills.Level(Save.skills[i]);
                float mood = Needs.Mood(Save);
                float k = mood > 30 ? 1.25f : mood < -30 ? 0.6f : 1f;
                Save.skills[i] += a.Xp * h * k;
                int after = Skills.Level(Save.skills[i]);
                if (after > before)
                {
                    Toast(Skills.Names[i] + " skill is now level " + after + "!");
                    Sfx("jingle_skill", 0.6f);
                    Burst(You.Head, Hud.Mint);
                }
            }
            if (job.Thing == Mochi.Spot)
            {
                if (a.Name == "Pet Mochi" || a.Name == "Cuddle") Save.dogLove = Mathf.Min(100, Save.dogLove + 140 * h);
                if (a.Name == "Play fetch" || a.Name == "Teach a trick") Save.dogFun = Mathf.Min(100, Save.dogFun + 120 * h);
                trickClock -= Time.deltaTime;
                if (trickClock <= 0)
                {
                    if (a.Name == "Play fetch") { Mochi.Fetch(You.transform.position); You.Look.Play("pickup", true); trickClock = 5.5f; }
                    else if (a.Name == "Teach a trick") { Mochi.Trick(); trickClock = 3.5f; }
                    else trickClock = 1;
                    Mochi.HoldStill(a.Name == "Play fetch" ? 0 : 3, You.transform.position);
                }
            }
        }

        float trickClock;

        void OnStarted(Sim.Job job)
        {
            if (job.Thing == Mochi.Spot) { Mochi.HoldStill(4, You.transform.position); trickClock = 0.5f; }
            if (job.Act.Ask != null) { Asked = 1; Decide(job.Act.Ask(), s => Asked = s); }
        }

        public void Complete(Sim.Job job)
        {
            var a = job.Act;
            if (a.Pay > 0)
            {
                int pay = ActPay(a);
                Earn(pay, a.Name);
                WorkDone(a);
            }
            if (!string.IsNullOrEmpty(a.Done)) Toast(a.Done);
            a.OnDone?.Invoke(this);
            if (Save.First("act:" + a.Name) && a.Trains.HasValue && !a.Hidden) { }
        }

        public void Chain(string thingId, string actName)
        {
            var t = (AtWork ? WorkThings : ShopIn != null ? ShopIn.Things : Home.Things).Find(x => x.Id == thingId);
            var a = t?.Get(actName);
            if (a != null) You.Enqueue(t, a, true);
        }

        /// Pays clean money first; anything you're short is covered with dirty cash under the
        /// table, with the seller's 25% on top (and a little heat on bigger buys).
        public void Spend(int amount, string why)
        {
            int shortBy = amount - Mathf.Max(0, Save.money);
            if (shortBy > 0 && Save.dealOn && Save.dirty > 0)
            {
                int cover = Mathf.Min(shortBy, Mathf.FloorToInt(Save.dirty / DirtyPremium));
                if (cover > 0)
                {
                    int paid = Mathf.CeilToInt(cover * DirtyPremium);
                    Save.dirty = Mathf.Max(0, Save.dirty - paid);
                    amount -= cover;
                    if (paid >= 500) Save.heat = Mathf.Min(100, Save.heat + Mathf.Min(12, 1 + paid / 8000f));
                    Toast("Paid $" + paid.ToString("N0") + " of that in dirty cash (25% extra)");
                }
            }
            Save.money -= amount;
            Sfx("impactTin_medium_001", 0.4f);
        }

        public void Earn(int amount, string why)
        {
            Save.money += amount;
            Toast("+$" + amount + "  " + why);
            Sfx("jingle_money", 0.55f);
            Burst(You.Head, Hud.Gold);
        }

        public void Toast(string text, bool bad = false) { if (hush != null) hush.Add(text); else Hud.Toast(text, bad); }
        public void Say(string text) { Hud.Say(text); Voice.Say(text, Save.body != null && Save.body.Contains("Female"), 0, 1.0f, 1f, 0.9f); }

        void Autonomy()
        {
            thoughtClock -= Time.unscaledDeltaTime;
            int low = Needs.Lowest(Save);
            if (thoughtClock <= 0 && Save.needs[low] < 28)
            {
                thoughtClock = 30;
                Hud.Say(Needs.Thought((Need)low), Needs.BarColor(Save.needs[low]), 4);
            }
            dogNag -= Time.unscaledDeltaTime;
            if (dogNag <= 0 && Save.dogFood < 25) { dogNag = 90; Toast("Mochi is hungry. Her bowl is out back."); }

            // Free will: when you leave your sim alone, they look after a low need on their own.
            if (gunOut || firing || InCar || towerRide || Sniping || InBootCamp || Deployed || fieldFlying || You.Current != null || You.Moving || You.IdleTime < 9 || Speed == 0) return;
            if (Hud.Stick.Value.sqrMagnitude > 0.01f) return;
            if (Save.needs[low] > 45) return;
            Thing best = null; Act bestAct = null; float bestScore = 0;
            if (!Inside && You.InTown(You.transform.position)) return;
            foreach (var t in AtWork ? WorkThings : ShopIn != null ? ShopIn.Things : Home.Things)
                foreach (var a in t.Acts)
                {
                    if (a.Hidden || a.Main != (Need)low || a.Cost > Save.money || a.Blocked?.Invoke(Save) != null) continue;
                    float score = a.Gain * Mathf.Min(a.Minutes, 60) / 60f - (t.Stand - You.transform.position).magnitude;
                    if (score > bestScore) { bestScore = score; best = t; bestAct = a; }
                }
            if (best != null) { You.Enqueue(best, bestAct); You.IdleTime = 0; }
        }

        // ---------- Mochi ----------

        void SetUpMochi()
        {
            var m = Mochi.Spot;
            m.Add(new Act { Name = "Pet Mochi", Minutes = 10, Main = Need.Social, Gain = 70, Also = new[] { (Need.Fun, 30f) }, Anim = "pickup", Line = "Who's a good girl?" });
            m.Add(new Act { Name = "Play fetch", Minutes = 25, Main = Need.Fun, Gain = 55, Also = new[] { (Need.Energy, -6f), (Need.Social, 20f) }, Trains = Skill.Fitness, Xp = 30, Anim = "idle", Prop = "ball", Line = "Go get it!" });
            m.Add(new Act { Name = "Teach a trick", Minutes = 30, Trains = Skill.Charisma, Xp = 35, Also = new[] { (Need.Fun, 15f) }, Anim = "idle", Line = "Mochi, sit!", OnDone = l => l.LearnTrick() });
            m.Add(new Act { Name = "Cuddle", Minutes = 15, Main = Need.Social, Gain = 50, Also = new[] { (Need.Energy, 6f) }, Anim = "pickup", Loop = false, Line = "Best dog ever." });
            Home.Things.Add(m);
            var bowl = Home.DogBowl;
            bowl.Add(new Act { Name = "Fill Mochi's bowl", Minutes = 5, Cost = 3, Anim = "pickup", Loop = false, Line = "Dinner time, Mochi!", OnDone = l => l.FeedMochi() });
        }

        static readonly string[] Tricks = { "Sit", "Paw", "Spin", "Play dead", "High five", "Roll over" };

        public void LearnTrick()
        {
            if (Save.tricks < Tricks.Length)
            {
                Toast("Mochi learned \"" + Tricks[Save.tricks] + "\"!");
                Save.tricks++;
                Sfx("jingle_skill", 0.5f);
            }
            else Toast("Mochi showed off all her tricks.");
            Mochi.Trick();
        }

        public void FeedMochi()
        {
            Save.dogFood = 100;
            Home.DogFood.SetActive(true);
            Mochi.EatFromBowl(Home.DogBowl.transform.position);
        }

        // ---------- Outside: mailbox ----------

        void SetUpOutside()
        {
            var mb = Home.Mailbox;
            mb.Add(new Act { Name = "Check the mail", Minutes = 0, Anim = "pickup", Loop = false, OnDone = l => l.OpenMail() });
            mb.Add(new Act { Name = "Pay bills", Minutes = 5, Anim = "pickup", Loop = false, Blocked = s => s.billsDue <= 0 ? "No bills right now" : !CanBuy(s, s.billsDue) ? "Not enough money" : null, OnDone = l => l.PayBills() });
        }

        public void PayBills()
        {
            if (Save.billsDue <= 0 || !CanBuy(Save, Save.billsDue)) return;
            Spend(Save.billsDue, "Bills");
            Toast("Paid $" + Save.billsDue + " in bills.");
            Save.billsDue = 0;
            BillsPaid();
        }

        public void OpenMail()
        {
            Hud.OpenModal("Mail", new Vector2(900, 560), out var body);
            var lines = new List<string>();
            if (Save.billsDue > 0) lines.Add("Maple Lane Utilities: you owe $" + Save.billsDue + " for power, water and internet.");
            else lines.Add("No bills. Everything is paid up.");
            var note = NextNote();
            if (note.text != null)
            {
                lines.Add("");
                lines.Add("A handwritten note:");
                lines.Add("\"" + note.text + "\"");
                if (!Save.notesRead.Contains(note.id)) Save.notesRead.Add(note.id);
            }
            else
            {
                lines.Add("");
                lines.Add("A flyer: \"Downtown is opening soon. New jobs, shops and a car dealership on Auto Row!\"");
            }
            var text = Ui.Label("Letter", body, string.Join("\n", lines), 26, Color.white, false, TextAnchor.UpperLeft);
            Ui.Stretch(text.rectTransform, 0, 0, 0, 90);
            if (Save.billsDue > 0)
            {
                var pay = Hud.Pill(body, "Pay $" + Save.billsDue, Hud.Mint, Hud.Ink, 26, () => { PayBills(); Hud.CloseModal(); });
                Ui.Place((RectTransform)pay.transform, new Vector2(0, 0), new Vector2(0, 0), Vector2.zero, new Vector2(260, 70));
            }
        }

        (string id, string text) NextNote()
        {
            var asset = Resources.Load<TextAsset>("Notes/notes");
            if (asset == null) return (null, null);
            string today = DateTime.Now.ToString("yyyy-MM-dd");
            int n = 0;
            foreach (var raw in asset.text.Split('\n'))
            {
                var line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                int bar = line.IndexOf('|');
                if (bar < 0) continue;
                var date = line.Substring(0, bar).Trim();
                string id = date + "#" + n++;
                if (string.CompareOrdinal(date, today) <= 0 && !Save.notesRead.Contains(id)) return (id, line.Substring(bar + 1).Trim().Replace("\\n", "\n"));
            }
            return (null, null);
        }

        // ---------- Phone ----------

        void SetUpPhone()
        {
            var go = new GameObject("Phone");
            go.transform.SetParent(transform, false);
            phone = go.AddComponent<Thing>();
            phone.Id = "phone";
            phone.Title = Save.name;
            phone.Add(new Act { Name = "Call a friend", Minutes = 30, Main = Need.Social, Gain = 110, Trains = Skill.Charisma, Xp = 25, Prop = "phone", Line = "Hey! It's me." });
            phone.Add(new Act { Name = "Text a friend", Minutes = 10, Main = Need.Social, Gain = 90, Prop = "phone" });
            phone.Add(new Act { Name = "Order pizza", Minutes = 5, Cost = 18, Prop = "phone", Line = "One large pepperoni, please.", OnDone = l => l.OrderPizza(), Blocked = s => pizzaAt > 0 ? "Pizza is on the way" : null });
            phone.Add(new Act { Name = "Scroll social media", Minutes = 30, Main = Need.Fun, Gain = 25, Also = new[] { (Need.Social, 15f) }, Prop = "phone" });
            phone.Add(new Act { Name = "Pay bills online", Minutes = 5, Prop = "phone", Blocked = s => s.billsDue <= 0 ? "No bills right now" : !CanBuy(s, s.billsDue) ? "Not enough money" : null, OnDone = l => l.PayBills() });
            phone.Add(new Act { App = true, Name = "Photo mode", Minutes = 1, OnDone = l => l.StartPhoto() });
            phone.Add(new Act { App = true, Name = "Change my look", Minutes = 1, Prop = "phone", OnDone = l => l.EditCharacter() });
            phone.Add(new Act { Name = "Cheer", Minutes = 3, Anim = "victory", Loop = false, Main = Need.Fun, Gain = 60, Line = "Woo!" });
        }

        public void OrderPizza()
        {
            pizzaAt = Now + 45;
            Toast("Pizza ordered. It'll be here in 45 minutes.");
        }

        void PizzaArrives()
        {
            pizzaAt = -1;
            Home.Pizza.gameObject.SetActive(true);
            Toast("Ding dong! Pizza's on the dining table.");
            Sfx("impactBell_heavy_000", 0.5f);
            var table = Home.Things.Find(t => t.Id == "table");
            var eat = table?.Get("Eat pizza");
            if (eat != null)
            {
                eat.OnDone = l => l.Home.Pizza.gameObject.SetActive(false);
                You.Enqueue(table, eat);
            }
        }

        // ---------- Wardrobe and creator ----------

        public void OpenWardrobe()
        {
            Hud.OpenModal("Wardrobe", new Vector2(1240, 750), out var body);
            // You on the left, changing as you pick.
            var frame = Ui.Panel("You", body, Shapes.Hex("#5A7098"), false, 1.4f); frame.raycastTarget = false; Ui.Place(frame.rectTransform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(430, 620)); frame.gameObject.AddComponent<UnityEngine.UI.Mask>();
            Transform shown = null;
            void Me()
            {
                if (shown != null) Destroy(shown.gameObject);
                shown = Photo.Into(frame.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(430, 620), "me" + Save.body + Save.skin + "." + Save.hair + "." + Save.top + "." + Save.bottom + "." + Save.under + "." + Save.shoes + "." + Save.socks, Shapes.Hex("#5A7098"), r => { var a = Avatar.Spawn(r, Save.body, Save.skin, Save.hair, Save.top, Save.bottom, "You", Save.under, Save.socks, Save.shoes); a.Play("idle", true, true); return a.gameObject; }, 165, 3).transform;
            }
            void Row(int i, string say, string[] colors, int now, Action<int> set) => Creator.Swatches(body, say, colors, now, -i * 103, v => { set(v); You.Restyle(Save); WashOff(); Me(); }, 470);
            Me();
            Row(0, "Top or sweater", Avatar.TopColors, Save.top, v => Save.top = v); Row(1, "Shirt underneath", Avatar.TopColors, Save.under, v => Save.under = v); Row(2, "Hair color", Avatar.HairColors, Save.hair, v => Save.hair = v);
            Row(3, "Pants", Avatar.BottomColors, Save.bottom, v => Save.bottom = v); Row(4, "Socks", Avatar.SockColors, Save.socks, v => Save.socks = v); Row(5, "Shoes", Avatar.ShoeColors, Save.shoes, v => Save.shoes = v);
        }

        void OpenCreator()
        {
            Hud.Root.gameObject.SetActive(false);
            SetSpeed(0);
            creator = Creator.Open(this);
        }

        /// Opens the character screen again so you can change how you look.
        public void EditCharacter()
        {
            if (creator != null) return;
            if (InCar) { Toast("Park and get out first."); return; }
            Hud.CloseModal();
            You.ResetAll();
            speedBeforeEdit = Speed;
            Hud.Root.gameObject.SetActive(false);
            SetSpeed(0);
            creator = Creator.Open(this, true);
        }

        int speedBeforeEdit = 1;

        public void EditDone()
        {
            creator = null;
            if (!Shooting) Save.Write();
            Hud.Root.gameObject.SetActive(true);
            SetSpeed(Mathf.Max(1, speedBeforeEdit));
            Rig.FollowTarget = You.transform;
            Toast("Looking good, " + Save.name + "!");
            Hud.Say("New me!");
        }

        public void CreatorDone()
        {
            creator = null;
            Save.created = true;
            Save.Write();
            Hud.Root.gameObject.SetActive(true);
            Rig.Yaw = 30; Rig.Pitch = 52; Rig.Distance = 14; Rig.Focus = You.transform.position;
            Rig.FollowTarget = CameraRig.FirstPerson ? You.transform : null;
            SetSpeed(1);
            Toast("Welcome home, " + Save.name + "! Tap anything to see what you can do.");
            Hud.Say("Home sweet home.");
        }

        // ---------- Sparkles ----------

        public static void Burst(Vector3 at, Color color)
        {
            var go = new GameObject("Burst");
            go.transform.position = at;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 0.4f; main.loop = false; main.startLifetime = 0.9f; main.startSpeed = 2.2f; main.startSize = 0.16f;
            main.startColor = color; main.gravityModifier = 0.4f; main.useUnscaledTime = true;
            var em = ps.emission; em.rateOverTime = 0; em.SetBursts(new[] { new ParticleSystem.Burst(0, 18) });
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = 0.2f;
            var col = ps.colorOverLifetime; col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(new Gradient { colorKeys = new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, alphaKeys = new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) } });
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = Resources.Load<Material>("PocketPet/Particle");
            ps.Play();
            Destroy(go, 2);
        }

        // ---------- Cloud screenshots ----------

        /// Set to a section name to take only those screenshots (quicker checks on a branch).
        static string OnlyShots = "";

        IEnumerator Shots()
        {
            string folder = Path.Combine(Application.persistentDataPath, "shots");
            Directory.CreateDirectory(folder);
            Save.name = "Jamie"; Save.body = "Casual2_Female"; Save.skin = 1; Save.hair = 2; Save.top = 6; Save.bottom = 0; Save.dream = "mogul";
            Save.created = true;
            You.Restyle(Save);
            yield return new WaitForSecondsRealtime(3f);

            IEnumerator Snap(string name, float wait = 2.5f)
            {
                yield return new WaitForSecondsRealtime(wait);
                // The Linux screenshot build draws without a graphics chip: give slow frames time to finish the scene.
                if (Application.platform == RuntimePlatform.LinuxPlayer) for (int i = 0; i < 14; i++) yield return null;
                ScreenCapture.CaptureScreenshot(Application.isMobilePlatform ? "shots/" + name + ".png" : Path.Combine(folder, name + ".png"));
                yield return new WaitForSecondsRealtime(0.7f);
            }
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; }
            void Do(string thing, string act) { var t = thing == "mochi" ? Mochi.Spot : thing == "phone" ? phone : Home.Things.Find(x => x.Id == thing); var a = t?.Get(act); if (a != null) { You.ResetAll(); You.Enqueue(t, a); } }
            void Put(Vector3 p, float yaw) { You.transform.position = p; You.transform.rotation = Quaternion.Euler(0, yaw, 0); }

            // 1 Creator.
            Hud.Root.gameObject.SetActive(false);
            Save.top = 4; Save.under = 3; Save.bottom = 0; Save.socks = 4; Save.shoes = 4;
            creator = Creator.Open(this);
            yield return Snap("01-create-look", 3f);
            creator.TryLook("Worker_Female");
            yield return Snap("01b-outfit-vest", 1.5f);
            creator.TryLook("Suit_Male");
            yield return Snap("01c-outfit-suit", 1.5f);
            creator.TryLook("Casual3_Male");
            yield return Snap("01d-outfit-sporty", 1.5f);
            creator.TryLook("Casual2_Female");
            creator.ShowPage(1);
            yield return Snap("02-create-dream", 1.5f);
            creator.Finish();
            Save.minute = 9 * 60;
            SetSpeed(1);
            if (OnlyShots == "eyes1" || OnlyShots == "eyes2" || OnlyShots == "eyescontrols" || OnlyShots == "eyesmenus" || OnlyShots == "eyesbuttons" || OnlyShots == "eyesguns") { yield return EyesShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "crouch" || OnlyShots == "eyescrouch") { yield return CrouchShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots.StartsWith("mem") && OnlyShots != "memory") { yield return MemWhatShots((n, w) => Snap(n, w), folder); yield break; }
            if (OnlyShots == "high") { yield return HighShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "instant") { yield return InstantShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "dial") { yield return DialShots((n, w) => Snap(n, w)); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots.StartsWith("pass")) { yield return PassShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "poles") { yield return PoleShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "anyshot" || OnlyShots == "runover") { yield return YourWayShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "minds" || OnlyShots == "cities") { yield return MindsShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "impact") { yield return ImpactShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "handling") { yield return HandlingShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "drift") { yield return SlideShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "f1") { yield return CircuitShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "ramps1" || OnlyShots == "ramps2") { yield return RampShots(OnlyShots == "ramps1" ? 1 : 2, folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "rampsites" || OnlyShots == "rampfar") { yield return RampSiteShots((n, w) => Snap(n, w), folder, OnlyShots == "rampfar"); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "bizsites") { yield return BizSiteShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots.StartsWith("westpark")) { yield return HomeParkShots((n, w) => Snap(n, w), folder, OnlyShots[8], false, true); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots.StartsWith("bizpark")) { yield return HomeParkShots((n, w) => Snap(n, w), folder, OnlyShots[7], true); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "homepark1" || OnlyShots == "homepark2" || OnlyShots == "homepark3" || OnlyShots == "homepark4") { yield return HomeParkShots((n, w) => Snap(n, w), folder, OnlyShots[8]); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "underpark") { yield return BasementShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "climb" || OnlyShots == "climbup" || OnlyShots == "eyesclimb" || OnlyShots == "eyesclimbup") { yield return ClimbShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "ladders" || OnlyShots == "eyesladders") { yield return LadderShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots.StartsWith("nests")) { yield return NestShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots.StartsWith("nestclimb")) { yield return NestClimbShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots.StartsWith("ladderplan")) { yield return LadderPlanShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "parkour" || OnlyShots == "eyesparkour" || OnlyShots == "wallspots") { yield return ParkourShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "jump") { yield return JumpShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "parking") { yield return ParkingShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots.StartsWith("autoworld")) { yield return AutoWorldShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots.StartsWith("dealers")) { int from = OnlyShots.Length == 8 ? OnlyShots[7] - 'a' : 0; yield return DealerShots((n, w) => Snap(n, w), folder, from * 8, 8, 2990 + from * 8); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "legends") { yield return LegendsShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "nightmeet" || OnlyShots == "nightrace" || OnlyShots == "westrace") { yield return NightShots((n, w) => Snap(n, w), folder, OnlyShots != "nightmeet"); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "radio") { yield return RadioShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "bikes" || OnlyShots == "bikeshop") { yield return BikeShots((n, w) => Snap(n, w), folder, OnlyShots == "bikeshop"); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "score") { yield return ScoreShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "bankjob") { yield return BankShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "yachtjob") { yield return YachtShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "acejob") { yield return AceShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "galajob") { yield return GalaShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "cargojob") { yield return DoloresShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "trainjob") { yield return MailTrainShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "vaultjob") { yield return VaultShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "breakoutjob") { yield return BreakoutShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "evidencejob") { yield return EvidenceShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots.StartsWith("season") && OnlyShots.Length == 7) { yield return SeasonShots((n, w) => Snap(n, w), folder, OnlyShots[6] - (char)48); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "love1" || OnlyShots == "love2" || OnlyShots == "love3") { yield return LoveShots((n, w) => Snap(n, w), folder, OnlyShots[4] - '0'); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "roadside" || OnlyShots == "roadside2") { yield return RoadsideShots((n, w) => Snap(n, w), folder, OnlyShots == "roadside2"); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "gas") { yield return GasShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "carpower") { yield return PowerShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "fastdrive") { yield return FastDriveShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "steer") { yield return SteerShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "realcars") { yield return RealCarShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "brakes") { yield return BrakeShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "tow") { yield return TowShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "strip") { yield return StripShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "field") { yield return FieldShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "suit") { yield return SuitShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "suitfight") { yield return SuitFightShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "road") { yield return RoadShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "escape") { yield return EscapeShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "mine") { yield return MineShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "sale") { yield return EquinoxShots((n, w) => Snap(n, w), folder, 29, 33); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "after" || OnlyShots == "skyrace") { yield return AfterShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "suitwest") { yield return SuitWestShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "suitjets") { yield return SuitJetShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "equinox") { yield return EquinoxShots((n, w) => Snap(n, w), folder, 34, 36); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "hollow") { yield return HollowShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "back") { yield return BackShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "farcost") { yield return FarCostShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "wingsfour" || OnlyShots == "wingsfour2") { OutOfSight.On = OnlyShots == "wingsfour2"; yield return WingsShots((n, w) => Snap(n, w), folder, WingFirst, 10); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "wingsfire") { yield return WingsShots((n, w) => Snap(n, w), folder, 10, 10); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "wingsend") { yield return WingsShots((n, w) => Snap(n, w), folder, 11, 14); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "loose") { yield return WingsShots((n, w) => Snap(n, w), folder, 15, 18); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "wings") { yield return WingsShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "lab") { yield return LabShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "flying") { yield return FlyingShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "runways") { yield return RunwayShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "eastgate") { yield return EastgateShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "airline") { yield return AirlineShots(Blind((n, w) => Snap(n, w)), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "atc") { yield return AtcShots(Blind((n, w) => Snap(n, w)), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "fieldmem") { yield return FieldMemShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "terminal" || OnlyShots == "war") { yield return TermShots(Blind((n, w) => Snap(n, w)), folder, OnlyShots == "war"); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "airshow") { yield return AirShowShots(Blind((n, w) => Snap(n, w)), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "trade") { yield return TradeShots(Blind((n, w) => Snap(n, w)), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "workshop") { yield return WorkShots(Blind((n, w) => Snap(n, w)), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots.StartsWith("trips") && OnlyShots.Length == 6) { yield return TripShots(Blind((n, w) => Snap(n, w)), folder, OnlyShots[5] - '0'); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "maple1" || OnlyShots == "maple2") { yield return MapleShots(Blind((n, w) => Snap(n, w)), folder, OnlyShots[5] - '0'); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "fieldin") { yield return FieldInShots(Blind((n, w) => Snap(n, w)), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "planes" || OnlyShots == "planes2" || OnlyShots == "planes3") { yield return PlaneShots((n, w) => Snap(n, w), folder, OnlyShots.Length > 6 ? OnlyShots[6] - '0' : 1); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots.StartsWith("planesfly") && OnlyShots.Length == 11) { yield return PlaneFlyShots(Blind((n, w) => Snap(n, w)), folder, OnlyShots[9] - '0'); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "lost") { yield return LostShots(Blind((n, w) => Snap(n, w)), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "flymem") { yield return FlyMemShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "awaymem") { yield return AwayMemShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "checkride") { yield return CheckShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "airliner") { yield return AirlinerShots(Blind((n, w) => Snap(n, w)), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "flyjobs" || OnlyShots == "flymesa") { yield return FlyJobShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "staff") { yield return StaffShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "flyrisky" || OnlyShots == "flybridges") { yield return FlyRiskyShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "casino") { yield return CasinoShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "auto2") { yield return AutoShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "fun2") { yield return FunShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "harbor2") { yield return Harbor2Shots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "design") { yield return DesignShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "glimmer") { yield return GlimmerShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "quick") { yield return QuickShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "eyeslifts") { yield return LiftLookShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "heat") { yield return HeatShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "sharp") { yield return SharpShots((n, w) => Snap(n, w)); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "closeshade") { yield return CloseShots((n, w) => Snap(n, w)); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "farshadows") { yield return FarShadowsShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "kitsame") { File.WriteAllText(Path.Combine(folder, "kitsame-report.txt"), KitLater.Report()); yield return Snap("2798-kits-made-both-ways", 1f); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "comeback") { yield return ComeBackShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "halfcorners" || OnlyShots == "smallshadows") { yield return HalfCornersShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "onepass") { yield return OnePassShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "loadart") { yield return LoadArtShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots.StartsWith("views")) { yield return ViewShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "homesites" || OnlyShots == "homerooms" || OnlyShots == "warehouse" || OnlyShots == "homeride" || OnlyShots == "homeabroad") { yield return HomesShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots.StartsWith("photos")) { yield return PlacePhotos((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "phone") { yield return PhoneShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "agents") { yield return AgentShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "yachts") { yield return OwnBoatShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "boss") { yield return BossShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "living") { yield return LivingShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "living2") { yield return Living2Shots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "living3") { yield return Living3Shots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "living4") { yield return Living4Shots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "whatcosts" || OnlyShots == "homecosts") { yield return WhatCostsShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "outofsight") { yield return OutOfSightShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "streetcost") { yield return StreetCostShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "citycost") { yield return StreetCostShots((n, w) => Snap(n, w), folder, true); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "citylit") { yield return StreetCostShots((n, w) => Snap(n, w), folder, true, true); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "memory") { yield return MemoryShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "camera") { yield return CameraShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "routeline") { yield return RouteLineShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "longdrive" || OnlyShots == "drive" || OnlyShots == "driveall" || OnlyShots == "circles") { yield return LongDriveShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots.StartsWith("west")) { yield return WestShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "clinic") { yield return ClinicShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "wounds" || OnlyShots == "carblood") { yield return WoundShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "stealth" || OnlyShots == "drag") { yield return StealthShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "moves") { yield return MovesShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "anyshot" || OnlyShots == "runover") { yield return YourWayShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "minds" || OnlyShots == "cities") { yield return MindsShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "impact") { yield return ImpactShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "smart") { yield return SmartShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "tactics") { yield return TacticsShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots.StartsWith("story")) { yield return OnlyShots.Length < 7 && OnlyShots[OnlyShots.Length - 1] < (char)52 ? StoryShots((n, w) => Snap(n, w), folder) : StoryWestShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "prison" || OnlyShots == "eyesprison") { yield return PrisonShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "breakin" || OnlyShots == "eyesbreakin") { yield return BreakInShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "robbery" || OnlyShots == "eyesrobbery") { yield return RobberyShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "fists" || OnlyShots == "eyesfists") { yield return FistShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "gunfight") { yield return GunfightShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "gunmem") { yield return GunMemShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "gunstuck") { yield return GunStuckShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "townmap") { yield return TownMapShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "i35") { yield return I35Shots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "diag") { yield return DiagShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "belt" || OnlyShots == "beltloop" || OnlyShots == "beltexits" || OnlyShots == "i10w" || OnlyShots == "us287") { yield return BeltShots((n, w) => Snap(n, w), folder, OnlyShots == "beltloop"); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "airwalk" || OnlyShots == "airin") { yield return AirWalkShots((n, w) => Snap(n, w), folder, OnlyShots == "airin"); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "doorcheck" || OnlyShots == "doorcheck2" || OnlyShots == "rampwalk") { yield return DoorCheckShots((n, w) => Snap(n, w), folder, OnlyShots != "doorcheck"); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "drivewash") { yield return DriveWashShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "rowshops") { yield return RowShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "taps" || OnlyShots == "tapsvault" || OnlyShots.StartsWith("wallscanrooms")) { yield return TapShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "deskcheck") { yield return DeskCheckShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots.StartsWith("wallscan")) { yield return WallScanShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "roadcheck") { yield return RoadCheckShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "cargo") { yield return CargoShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "i10") { yield return I10Shots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "airroads") { yield return AirRoadShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots.StartsWith("under") || OnlyShots.StartsWith("eyesunder")) { yield return UnderShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "hall") { yield return HallShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "concourse") { yield return ConcourseShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "airlife") { yield return AirLifeShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "fly") { yield return FlyShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "air") { yield return AirShots((n, w) => Snap(n, w)); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "walls") { yield return WallShots((n, w) => Snap(n, w)); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "malibu") { yield return MalibuShots((n, w) => Snap(n, w)); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "homes") { yield return PalmHomesShots((n, w) => Snap(n, w)); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "snow") { yield return SnowShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "pine3") { yield return PineLifeShots((n, w) => Snap(n, w)); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "pine2") { yield return PineSkiShots((n, w) => Snap(n, w)); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "pine") { yield return PineShots((n, w) => Snap(n, w)); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "palm3") { yield return PalmLifeShots((n, w) => Snap(n, w)); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "palm2") { yield return PalmFunShots((n, w) => Snap(n, w)); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "heights") { yield return HeightShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots.StartsWith("callrides")) { yield return CallAnywhereShots((n, w) => Snap(n, w), folder, OnlyShots.Substring(9)); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "rides") { yield return RideCallShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "pier") { yield return PierShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "palm") { yield return PalmShots((n, w) => Snap(n, w)); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "bay") { yield return BayShots((n, w) => Snap(n, w)); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "cottage") { yield return CottageShots((n, w) => Snap(n, w)); yield return BowlShots((n, w) => Snap(n, w)); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots.StartsWith("floorwalk")) { yield return FloorWalkShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots.StartsWith("insides")) { yield return InsideShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "vest") { yield return VestShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "real") { yield return RealShots((n, w) => Snap(n, w)); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "weather") { yield return WeatherShots((n, w) => Snap(n, w)); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "freeze") { yield return FreezeShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "map") { yield return MapShots((n, w) => Snap(n, w)); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "veteran") { yield return VeteranShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "theaters") { yield return TheaterShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "jets") { yield return JetShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "ships" || OnlyShots == "shipsnavy" || OnlyShots == "shipsaway" || OnlyShots == "shipscity" || OnlyShots == "buildhome" || OnlyShots == "buildbelow" || OnlyShots == "buildvault") { yield return ShipShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "navy") { yield return NavyShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "heli") { yield return HeliShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "armor") { yield return ArmorShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "gunfeel" || OnlyShots == "eyesgunfeel") { yield return GunFeelShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "shootview" || OnlyShots == "eyesshootview") { yield return ShootViewShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "selection" || OnlyShots == "eyesselection") { yield return SelectionShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "company" || OnlyShots == "eyescompany" || OnlyShots.StartsWith("front") || OnlyShots.StartsWith("eyesfront")) { yield return CompanyShots((n, w) => Snap(n, w), folder, OnlyShots.Contains("front")); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "port" || OnlyShots == "eyesport" || OnlyShots == "monththree" || OnlyShots.StartsWith("eyesmonththree")) { yield return PortShots((n, w) => Snap(n, w), folder, OnlyShots.Contains("monththree")); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "narrows" || OnlyShots == "eyesnarrows" || OnlyShots == "monthtwo" || OnlyShots == "eyesmonthtwo" || OnlyShots == "eyesmonthtwofew") { yield return NarrowsShots((n, w) => Snap(n, w), folder, OnlyShots.Contains("monthtwo")); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "squad" || OnlyShots == "eyessquad") { yield return SquadShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "postnine" || OnlyShots == "eyespostnine" || OnlyShots == "goalone" || OnlyShots == "eyesgoalone") { yield return PostNineShots((n, w) => Snap(n, w), folder, OnlyShots.EndsWith("goalone")); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "karsacity" || OnlyShots == "eyeskarsacity") { yield return KarsaCityShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "karsa" || OnlyShots == "eyeskarsa") { yield return KarsaShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "deploy") { yield return DeployShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "army") { yield return ArmyShots((n, w) => Snap(n, w)); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "sniper") { yield return SniperShots((n, w) => Snap(n, w)); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "gore") { yield return GoreShots((n, w) => Snap(n, w)); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "corners") { yield return CornerShots((n, w) => Snap(n, w)); yield return AwayShots((n, w) => Snap(n, w)); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "cartel") { yield return MarketShots((n, w) => Snap(n, w)); yield return CaseShots((n, w) => Snap(n, w)); yield return HeistShots((n, w) => Snap(n, w)); yield return CartelShots((n, w) => Snap(n, w)); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "heist") { yield return CaseShots((n, w) => Snap(n, w)); yield return HeistShots((n, w) => Snap(n, w)); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "market") { yield return StockShots((n, w) => Snap(n, w)); yield return MarketShots((n, w) => Snap(n, w)); yield return CaseShots((n, w) => Snap(n, w)); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "stock") { yield return StockShots((n, w) => Snap(n, w)); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "smuggle") { yield return SmuggleShots((n, w) => Snap(n, w)); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "raid") { yield return RaidShots((n, w) => Snap(n, w)); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "detail" || OnlyShots == "mainstreet" || OnlyShots == "city" || OnlyShots == "hoods" || OnlyShots.StartsWith("baycity") || OnlyShots == "nature" || PalmTour) { yield return DetailShots((n, w) => Snap(n, w), folder, OnlyShots == "detail"); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "awaysweden" || OnlyShots == "awayitaly") { yield return AwayTripShots((n, w) => Snap(n, w), folder, OnlyShots.Substring(4)); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "trainjobs") { yield return EuroJobShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "traindate") { yield return EuroDateShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "trainmidnight") { yield return MidnightShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "trainheron") { yield return EuroHeronShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "train") { yield return EuroTrainShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "euronorrland") { yield return RallyShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots.StartsWith("euro") && EuroCity.Of(OnlyShots.Substring(4)) is EuroCity city) { yield return EuroCityShots((n, w) => Snap(n, w), folder, city); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "trainjapan") { yield return EuroCrossShots((n, w) => Snap(n, w), folder, "Tokyo", "Hakone", "Tokyo"); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "trainwest") { yield return EuroCrossShots((n, w) => Snap(n, w), folder, "London", "Paris", "Nice", "Chamonix", "Paris", "London"); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "traincross" || OnlyShots == "trainnorth") { yield return OnlyShots == "traincross" ? EuroCrossShots((n, w) => Snap(n, w), folder, "Rome", "Florence", "Milan", "Naples", "Venice", "Naples", "Rome") : EuroCrossShots((n, w) => Snap(n, w), folder, "Stockholm", "Copenhagen", "Malmö", "Gothenburg", "Stockholm", "Kiruna", "Stockholm"); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots.StartsWith("parked")) { yield return ParkedShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots.StartsWith("italy") || OnlyShots.StartsWith("sweden")) { yield return AbroadShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "guns") { yield return GunShots((n, w) => Snap(n, w)); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "hitzone") { yield return HitZoneShots((n, w) => Snap(n, w)); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "prone") { yield return ProneShots((n, w) => Snap(n, w)); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "highrise2") { yield return HighriseShots2((n, w) => Snap(n, w)); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "highrise") { yield return HighriseShots((n, w) => Snap(n, w)); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "tower") { yield return TowerShots((n, w) => Snap(n, w)); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "ridetest") { yield return RideTestShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "fleet") { yield return FleetShots((n, w) => Snap(n, w)); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "lift") { yield return LiftShots((n, w) => Snap(n, w)); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "hideout") { yield return SecretShots((n, w) => Snap(n, w)); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "overpass") { yield return OverpassShots((n, w) => Snap(n, w)); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "downtown") { yield return DowntownShots((n, w) => Snap(n, w)); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "legendkit") { yield return LegendKitShots((n, w) => Snap(n, w)); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "autorow") { yield return AutoRowShots((n, w) => Snap(n, w), folder); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "kitall") { yield return KitAllShots((n, w) => Snap(n, w)); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "parts") { yield return VisibleModsShots((n, w) => Snap(n, w)); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "servicebay") { yield return ServiceBayShots((n, w) => Snap(n, w)); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "tuner") { yield return TunerShots((n, w) => Snap(n, w)); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "kit") { yield return KitShots((n, w) => Snap(n, w)); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "network") { yield return NetworkShots((n, w) => Snap(n, w)); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "turf") { yield return TurfShots((n, w) => Snap(n, w)); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "drive") { yield return DriveShots((n, w) => Snap(n, w)); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "coop") { yield return CoopShots((n, w) => Snap(n, w)); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "dunes") { yield return DuneShots((n, w) => Snap(n, w)); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }
            if (OnlyShots == "club") { yield return ClubShots((n, w) => Snap(n, w)); yield return LoungeShots((n, w) => Snap(n, w)); File.WriteAllText(Path.Combine(folder, "done.txt"), "ok"); yield break; }

            // 2 The whole house.
            Cam(Home.Center + new Vector3(0, 0, -0.5f), 28, 56, 21f);
            yield return Snap("03-house", 3f);
            // 3 Living room, watching TV.
            Put(new Vector3(3, 0, 1.5f), 0);
            Do("tv", "Watch TV");
            Cam(new Vector3(3, 0, 2.3f), 200, 38, 7.5f);
            yield return Snap("04-watch-tv", 5f);
            // 4 Menu on the fridge.
            You.ResetAll(); You.WalkTo(new Vector3(8.2f, 0, 3.2f));
            Cam(new Vector3(9.5f, 0, 3.2f), 15, 44, 8f);
            yield return new WaitForSecondsRealtime(2.5f);
            var fridge = Home.Things.Find(x => x.Id == "fridge");
            OpenThingMenu(fridge, Rig.Cam.WorldToScreenPoint(fridge.transform.position + Vector3.up * 1.2f));
            yield return Snap("05-fridge-menu", 1.2f);
            Hud.CloseMenu();
            // 5 Cooking.
            Put(new Vector3(9.5f, 0, 3.7f), 180);
            Do("stove", "Practice a new recipe");
            yield return Snap("06-cooking", 4f);
            // 6 Eating at the table.
            Do("table", "Eat dinner");
            Cam(new Vector3(10, 0, 1.4f), 340, 34, 6.5f);
            yield return Snap("07-dinner", 5f);
            // 7 Skills panel.
            Save.skills[0] = 260; Save.skills[3] = 120; Save.skills[2] = 70;
            Hud.ShowSkills();
            yield return Snap("08-skills", 1.2f);
            Hud.CloseModal();
            // 8 Phone.
            OpenPhone();
            yield return Snap("09-phone", 1.2f);
            Hud.CloseModal();
            // 9 Den: freelance gig.
            Put(new Vector3(10.6f, 0, 8.2f), 0);
            Do("computer", "Do a freelance gig");
            Cam(new Vector3(10.8f, 0, 8.4f), 200, 40, 7f);
            yield return Snap("10-freelance", 5f);
            // 10 Mochi fetch in the backyard.
            You.ResetAll();
            Put(new Vector3(7, 0, 12.5f), 0);
            Mochi.transform.position = new Vector3(7.5f, 0, 13.8f);
            Do("mochi", "Play fetch");
            Cam(new Vector3(7.5f, 0, 13.5f), 190, 36, 9f);
            yield return Snap("11-mochi-fetch", 6f);
            // 11 Front yard and street.
            You.ResetAll();
            Put(new Vector3(5.5f, 0, -6.4f), 90);
            Do("mailbox", "Check the mail");
            Cam(new Vector3(6, 0, -6), 20, 30, 14f);
            yield return Snap("12-street", 5f);
            Hud.CloseModal();
            // 12 Bedtime at night.
            Save.minute = 22 * 60 + 30;
            Put(new Vector3(3.8f, 0, 8.2f), 270);
            Do("bed", "Sleep");
            Cam(new Vector3(2.6f, 0, 8.0f), 150, 46, 7f);
            yield return Snap("13-sleep-night", 5f);
            // 13 Night overview.
            Cam(Home.Center, 28, 56, 21f);
            yield return Snap("14-night-house", 2f);
            // 14 Walking view.
            You.ResetAll();
            Save.minute = 16 * 60;
            Put(new Vector3(3, 0, 2), 30);
            Cam(new Vector3(3, 0, 2), 30, 50, 10f);
            yield return Snap("15-walk-view", 3f);
            // 15 Shower and a low-need thought.
            Save[Need.Hygiene] = 12;
            Put(new Vector3(7.6f, 0, 8.4f), 30);
            Hud.Say(Needs.Thought(Need.Hygiene), Needs.BarColor(12), 6);
            Cam(new Vector3(7.5f, 0, 7.8f), 200, 50, 7f);
            yield return Snap("16-thought", 1.5f);
            Do("shower", "Take a shower");
            yield return Snap("17-shower", 5f);
            yield return TownShots((n, w) => Snap(n, w));
            yield return WorkShots((n, w) => Snap(n, w));
            yield return HustleShots((n, w) => Snap(n, w));
            yield return PeopleShots((n, w) => Snap(n, w));
            yield return CarShots((n, w) => Snap(n, w));
            yield return JobShots((n, w) => Snap(n, w));
            yield return GigShots((n, w) => Snap(n, w));
            yield return RoomShots((n, w) => Snap(n, w));
            yield return MapShots((n, w) => Snap(n, w));
            yield return EstateShots((n, w) => Snap(n, w));
            yield return CrewShots((n, w) => Snap(n, w));
            yield return EmpireShots((n, w) => Snap(n, w));
            yield return CombatShots((n, w) => Snap(n, w));
            yield return WillowShots((n, w) => Snap(n, w));
            yield return ShowerShots((n, w) => Snap(n, w));
            yield return RankShots((n, w) => Snap(n, w));
            yield return GarageShots((n, w) => Snap(n, w));
            yield return PhoneShots((n, w) => Snap(n, w));
            yield return StashShots((n, w) => Snap(n, w));
            yield return StreetShots((n, w) => Snap(n, w));
            yield return FlatsShots((n, w) => Snap(n, w));
            yield return CityShots((n, w) => Snap(n, w));
            yield return PoliceShots((n, w) => Snap(n, w));
            yield return SecretShots((n, w) => Snap(n, w));
            yield return LiftShots((n, w) => Snap(n, w));
            yield return FleetShots((n, w) => Snap(n, w));
            yield return ClubShots((n, w) => Snap(n, w));
            yield return DuneShots((n, w) => Snap(n, w));
            yield return CoopShots((n, w) => Snap(n, w));
            yield return DriveShots((n, w) => Snap(n, w));
            yield return TurfShots((n, w) => Snap(n, w));
            yield return NetworkShots((n, w) => Snap(n, w));
            yield return KitShots((n, w) => Snap(n, w));
            yield return CottageShots((n, w) => Snap(n, w));
            yield return BowlShots((n, w) => Snap(n, w));
            yield return LoungeShots((n, w) => Snap(n, w));
            yield return TowerShots((n, w) => Snap(n, w));
            yield return SniperShots((n, w) => Snap(n, w));
            yield return BayShots((n, w) => Snap(n, w));
            yield return PalmShots((n, w) => Snap(n, w));
            yield return PalmFunShots((n, w) => Snap(n, w));
            yield return PalmLifeShots((n, w) => Snap(n, w));
            yield return PineShots((n, w) => Snap(n, w));
            yield return PineSkiShots((n, w) => Snap(n, w));
            yield return PineLifeShots((n, w) => Snap(n, w));
            yield return DialShots((n, w) => Snap(n, w));
            File.WriteAllText(Path.Combine(folder, "done.txt"), "ok");
        }
    }

    /// A little ring that pops on the floor where you tapped.
    public static class TapMarker
    {
        static GameObject marker;
        public static void Show(Vector3 at)
        {
            if (marker == null)
            {
                marker = Shapes.Cylinder(null, Vector3.zero, new Vector3(0.5f, 0.01f, 0.5f), Shapes.Glow(new Color(1f, 1f, 1f, 1f)), "TapMarker");
                marker.AddComponent<MarkerFade>();
            }
            marker.transform.position = at + Vector3.up * 0.04f;
            marker.GetComponent<MarkerFade>().Restart();
        }

        class MarkerFade : MonoBehaviour
        {
            float t;
            public void Restart() { t = 0; gameObject.SetActive(true); }
            void Update()
            {
                t += Time.unscaledDeltaTime * 2.5f;
                float s = Mathf.Lerp(0.2f, 0.7f, t);
                transform.localScale = new Vector3(s, 0.01f, s);
                if (t >= 1) gameObject.SetActive(false);
            }
        }
    }
}
