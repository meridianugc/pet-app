using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace PocketPet
{
    public enum Need { Hunger, Energy, Hygiene, Bladder, Fun, Social }
    public enum Skill { Cooking, Charisma, Fitness, Business, Creativity, Mechanic, Driving, Aim, Fighting }

    /// A car you own that isn't the one you're using right now: its model and every mod on it.
    [Serializable]
    public class OwnedCar
    {
        public int model;
        public string paint = "", glow = "";
        public bool spoiler;
        public int stage, rim, caliper, tint, kitFinish, nitrous;
        public int[] parts = new int[12], kit = new int[10];
        public float fuel = 100;
        public CarLook look = new CarLook();   // finish, wrap, wheels, stance, cabin (LifeCustom)
        public int garage, bay;       // parked in a city garage (0 = no), and in which bay
        public int slot;              // where it stands underground: 0 = wherever there's room, 1.. = a spot in the car warehouse
    }

    /// How often a shortcut on the phone gets used.
    [Serializable]
    public class PhoneUse { public string key = ""; public float n; }

    /// A motorcycle you own: which one, its color, and what's bolted on (Motorcycles.Slot says which number is what).
    [Serializable]
    public class OwnedMoto
    {
        public int model;
        public string paint = "", glow = "";
        public int[] fit = new int[12];
        public OwnedMoto Copy() => new OwnedMoto { model = model, paint = paint, glow = glow, fit = (int[])fit.Clone() };
    }

    /// What Oakline has built at one of your other homes (LifeHomes). Maple Lane keeps its own fields.
    [Serializable]
    public class HomeUps { public string key = ""; public int bits; }

    /// Somebody who works with you overseas (Life.SquadFaces says who): what they think of you, the jobs they've been on, the day they're out of the hospital, whether they stay in, and how it ended.
    [Serializable]
    public class SquadHand { public int who, trust, jobs, back, told, away; public bool stays, lost, left; }

    /// A piece of work on the ops table: where, what the client can pay, what it takes. job: the mission you'd lead (-1: only for a team). theirs: what the other side asks for.
    [Serializable]
    public class CompanyBid { public int zone, kind, job = -1, value, days, risk, trucks, until, theirs, price, id; public bool won; }
    /// Some of your people, out on one.
    [Serializable]
    public class CompanyTeam { public List<int> who = new List<int>(); public int trucks, back; public bool kite; public CompanyBid bid; }

    /// Everything about your life that is kept between sessions.
    [Serializable]
    public class LifeSave
    {
        public int version = 1;
        // Travel: the country you're in ("" = home), your ticket, passport stamps, your parked car.
        public string abroad = "";
        public string ticketTo = "", ticketFrom = "";
        public List<PhoneUse> phoneUse = new List<PhoneUse>();   // what the phone's shortcuts fill with (LifePhoneNow.cs)
        public string trip = "", lastPlace = "";   // where "Take me there" is taking you, and the last place you bought (LifePlaces.cs)
        public int ticketClass = -1, ticketGate = -1, ticketFlight, flights, airParkDay = -1, rentDay = -1, summitDay = -9;
        public long ticketDep = -1;
        // Under the airport: the ways down you've found (1 the stone, 2 the bag belt, 4 the elevator, 8 the statue), the levels
        // you've stood on (bit n), the key and the power, what's been opened or swapped today, and what you wore before the vest.
        public int underWays, underLevels, underBags, underBagDay = -1, underSwaps, underSwapDay = -1, underRuns, underRunDay = -1, underTop = -1, underTalks;
        // Levels 3 and 4: photos (bit n), pages and offices found, calls heard, what you voted, what the weather lever says until midnight.
        public int underPhotos, underStory, underOffices, underCalls, underTapes, underRed, underVote, underVoteDay = -1, underSkyDay = -1, underLostDay = -1, underBottom = -1;
        public float underSky = -1; public bool underIronKey; public int[] underSafeDay = { -99, -99 };
        public bool underKey, underPower;
        // The Buried Block: which of the five are yours and which mistakes you've spotted (bit n), and what's been done today.
        public int blockOwned, blockWrong, blockWashDay = -1, sirtakiDay = -1, guardBest, evzoneDay = -1, marbleDay = -1, blockWashed, blockVaultDay = -99, blockPermitDay = -1, blockSoldDay = -1, blockSold, blockPapersDay = -1, blockTalks, blockStallDay = -1, blockStallToday;
        public bool blockStallOff, ironDoorOpen;
        // The Ark: the train pass, the door, your suite and what's in it, and which ends of the Deep Line you've been to (bit n).
        public bool deepPass, arkGate, arkSuite; public string arkStyle = "penthouse"; public List<string> arkItems = new List<string>(); public int arkView, deepStops, arkTalks, arkSingDay = -1, arkLocks;
        // Hangar Zero: whether the captain has told you where the line really ends, the jet's return from the shop, and the night runs.
        public bool zeroTold; public int jetBackDay = -1, jetFlights, nightRunDay = -1, nightRuns, nightLoads, zeroChair, zeroTalks;
        // The Nest: how it stands with the king, his crown (0 lost, 1 on you, 2 on him, 3 off again), the lettuce, the eggs, and the ending you picked with what you owned before it.
        public int kingState, kingCrown, lettuceDay = -9, nestEggs, eggDay = -1, nestAngryDay = -1, nestGoldDay = -99, nestFindDay = -1, nestTalks, underEnd, underEndDay = -99, underHad, underFavorDay = -99;
        public bool kingMet, lettuceHeld, goldEgg, favorRun;
        public bool checkedIn, cleared;
        public int midnight; /* the last trip: 1 the letter came, 2 you have the golden ticket */ public List<string> stamps = new List<string>(), knows = new List<string>(), forgets = new List<string>(); public List<int> heron = new List<int>(), trade = new List<int>(); public int tradeSold, tradeSoldDay = -1; public string tradeSoldIn = ""; public int trainJobDay = -1, heronDay = -1, heronTrips; public int railOdd = -1, railKind, railStop = -1;      // who you know abroad, and the last stranger on a train (LifeEuroStranger.cs)
        public int[] italyHomes = new int[11];       // 0 for sale, 1 yours, 2 rented to vacationers
        public int italyPaidDay = -1, italyTotal, gondolaTips, harvestDay = -1, guideDay = -1;
        public int[] swedenHomes = new int[9];      // 0 for sale, 1 yours, 2 rented to vacationers
        public int[] westHomes = new int[20];       // 0 the cliff house on Point Dume, won in the story, then WestEstate.Homes: 0 for sale, 1 yours, 2 rented to vacationers
        public int westPaidDay = -1, westTotal;
        public int swedenPaidDay = -1, swedenTotal, northDay = -1, auroraDay = -1, auroraPhotos;
        public float modenaBest, rallyBest; public int modenaDay = -1, modenaMedal, rallyDay = -1, rallyMedal; public bool northStuds; public float kollBest, fruitBest, tukBest, haulBest; public int bondiBest, bondiDay = -1, haulDay = -1, rooDay = -1, climbDay = -1; public List<HomeUps> farHomes = new List<HomeUps>(); public int farPaidDay = -1; public List<string> artGone = new List<string>(); public List<string> goldGone = new List<string>(); public int goldDay = -1, goldTaken, emil, emilDay = -1, mineRides, seppDay = -1, slideBest, karel, karelDay = -1, mazeBest, bela, belaDay = -1, escapeBest, neons, neonTalks, tramBest, tramDay = -1, chopin, hornDay = -1, hornBest, salts, saltTalks, saltDay = -1, bellDay = -1, pitDay = -1, leapBest, leapDay = -1, goldBars, goldPaid, speedDay = -1, bagDay = -1, bagWins, castellDay = -1, castellBest, mintDay = -1, mintRuns, mintBest, junkDay = -1, junkFinds, grapeDay = -1, rabeloDay = -1, rabeloBest, diveDay = -1, diveBest, kollDay = -1, plunges, wingBest, wingDay = -1, trolls, fishBest, fishDay = -1, lanternDay = -1,  grapeBest, palmasBest, palmasDay = -1, ringBellDay = -1, rowDay = -1, speedRuns, speedWins, monteDay = -1, monteWins, ballYear, subRides, torchUp, cabBest, valerie, operaDay = -1; public int artDay = -1, artTaken, lapDay = -1, lapWins, ringDay = -1, ringWins, trapTier, tougeDay = -1, tougeRuns, tougeWins; public float ringBest, trapBest, ringBellBest, rowBest, vedraBest, carryBest, phoneBest, brakeBest, toltBest, ashBest, sirtakiBest, lapBest; public List<string> cabKnown = new List<string>(); public int setBest, setDay = -1, drumBest, drumDay = -1, vedraDay = -1, tram28Best, tram28Day = -1, carryDay = -1, carryWins, phoneDay = -1, brakeDay = -1, pentti, penttiDay = -1, handBest, handDay = -1, toltDay = -1, ashDay = -1, waveBest, waveDay = -1, cliffBest, cliffDay = -1, donkeyDay = -1, donkeyRides, sunsetDay = -1, wellDay = -1, wallsDay = -1, wallLaps, zipDay = -1, sailDay = -1, sails, swordDay = -1, swordBest, sambaDay = -1, sambaBest, pigeonDay = -1, teslaDay = -1, teslaBest, bandDay = -1, hoopDay = -1, hoopBest, branDay = -1, tubeDay = -1, passDay = -1, hezDay = -1, hezBest, roofDay = -1, gullDay = -1, gullBest, fruitDay = -1, pyrDay = -1, tukDay = -1, wokPaid = -1, woks, wokBest, changDay = -1, semaDay = -1, medusaDay = -1; public float zipBest, branBest, tubeBest, passBest, roofBest; public int cabFares, albion, albionDay = -1, albionWon, albionPlayed, nessie, bizDay = -1, bizShift = -1; public float gunDay = -1;      // homes around Europe (EuroHome): 0 for sale, 1 yours, 2 rented out
        public bool created;
        public string name = "Alex";
        public string body = "Casual2_Female";
        public int skin = 1, hair = 1, top = 0, bottom = 3;
        public int[] ink = new int[3];                     // tattoos: forearm, hand, neck (0 none, else the design on the flash sheet)
        public int under = 0, socks = 0, shoes = 0;   // the shirt under your top, socks and shoes
        public string dream = "mogul";
        public int money = 600;
        public float[] needs = { 80, 85, 75, 70, 70, 65 };
        public float[] skills = new float[9];
        public int day = 1;
        public float minute = 8 * 60;
        public float dogFood = 70, dogFun = 70, dogLove = 70;
        public int tricks;
        public int billsDue = 0;
        public int billDay = 7;
        public int bestMood;
        public List<string> notesRead = new List<string>();
        public List<string> firsts = new List<string>();
        // Your car: which model, where it is parked, its tank, and parking trouble.
        public int car = 0;
        public bool carClaimed;
        public float carFuel = 64, carX = 16.6f, carZ = -3.5f, carYaw = 180;
        public long parkedOnStreetAt = -1;
        public bool billsOff, powerOff, repo; public int billsSince = -1, credit = 650;   // bills with teeth, and your credit score
        public int carHome;
        public int carGarage, carBay;   // the car you're using is parked in this city garage (0 = no) and bay
        public int[] kit = new int[10]; public int kitFinish;   // body kit styles per part, and the kit finish
        public float buzz;   // drinks in you; wears off
        public float high;   // the same for the bong
        public int nitrous;   // 0 none, 1 single bottle, 2 dual bottles   // where your car waits when you open the game: 0 your driveway, 1 the Willow villa
        public int tickets;
        // Your job.
        public string career = "";
        public int careerLevel, daysAtLevel, hiredDay = -1, lastWorkedDay = -1, endedDay = -1, taskDay = -1;
        public float perf = 50, workMinutes;
        public List<string> tasks = new List<string>();
        // Side hustles.
        public int standLevel, standCups, standSnacks, standSupplies, standSales, drinkPrice = 3, snackPrice = 2;
        public bool standOpen, standHelper;
        public float standRating = 70;
        public int walkLevel, walksDone;
        public bool walkHelper;
        public List<string> walkAsks = new List<string>();     // "house:dog" requests for today
        public int walkAskDay = -1;
        public int flipModel = -1, flipCondition, flipPaid, flipWork, flipsDone, flipKit = -1;
        public bool lotOwned, salonOwned;
        public int hustleToday, hustleDay = -1, hustleTotal, usedSeed = 1;
        public List<string> tasksDone = new List<string>();
        // People.
        public List<Bond> bonds = new List<Bond>();
        public int visitDay = -1, visitAt = -1;
        public string visitWho = "";
        // Car upgrades and loans.
        public string carPaint = "", carGlow = "";
        public bool carSpoiler;
        public int carStage, loanLeft, loanWeekly;
        public int carRim, carCaliper, carTint;   // auto shop looks: wheel finish, caliper color, window tint (0 = factory)
        public CarLook carLook = new CarLook();   // finish, wrap, wheels, stance, cabin (LifeCustom)
        public int[] carParts = new int[12];   // performance parts on your car, 0 stock to 3 race
        // Ride share, online shop, garden.
        public bool rideOnline, ridePlus;
        public int rides;
        public float rideStars;                                 // sum of stars
        public int shopLevel, shopSales, shopPacked;
        public float shopRating = 4.5f;
        public int[] shopStock = new int[4];
        public List<string> shopOrders = new List<string>();     // "item:day"
        public bool gardenOn;
        public int[] bedCrop = { -1, -1, -1, -1 };
        public float[] bedGrowth = new float[4];
        public int[] bedWatered = { -1, -1, -1, -1 };
        public int[] produce = new int[4];
        public int marketSales;
        // After dark.
        public bool dealOn;
        public float heat;
        public int duneRentDay = -1, duneJumps;   // Sandline Dunes: the day you rented, jumps over a second
        public float duneBestAir;
        public bool dunesOwned;
        // Palm Shores: surfing, the pier, fishing, the marina.
        public bool surfBoard, fishRod, boatOwned;
        public int surfBest, surfSessions, surfContestDay = -1, wheelRides, coasterRides, plush, fishCaught, fishCooler, boatRentDay = -1;
        public float fishBestKg;
        // Pinecrest: the ski hill, sleds, the trail, the campground, wildlife photos.
        public int skiDay = -1, skiGearDay = -1, skiRuns, skiTricks, skiGates, sledRentDay = -1, hikes, lookouts, smokeCalls, campDay = -1, campNights, wildPhotos, wildPhotoCount;
        public bool skiPass, ownSkis, ownBoard, boardOn, sledOwned, photoSetPaid;
        public float[] skiBest = new float[3], alpsBest = new float[2]; public int skiCourse; public float jumpBest; public bool studio; public List<StudioFilm> films = new List<StudioFilm>();   // the movie studio (LifeWestStudio.cs)
        public float sledBestLap;
        // Pinecrest part 3: cabins, jobs, events, and the after-dark side in the mountains.
        public int[] pineCabins = new int[6];      // 0 for sale, 1 yours, 2 rented to skiers
        public int pineCabinPaidDay = -1, pineCabinTotal, patrolDay = -1, patrolShifts, patrolCalls, rangerDay = -1, rangerShifts, rangerCalls;
        public int raceDay = -1, raceWins, jackDay = -1, jackWins, carveDay = -1, carveWins;
        public bool mesaOwned, growOwned, growHired, labOwned;
        public int mesaGood = -1, mesaQty, mesaNight = -1, mesaCrate = -1, mesaCrateQty, growLights, growWeed, growShrooms, growDay = -1, growBillDay = -1, labDay = -1, labBatches, skiCrowdBumped;
        public int[] beachHomes = new int[6];      // 0 for sale, 1 yours, 2 rented to vacationers
        public int beachPaidDay = -1, beachTotal, guardDay = -1, guardShifts, guardRescues, volleyDay = -1;
        public int dunesPaidDay = -1, dunesLast, dunesTotal;
        public int dealSales, busts;
        public int[] dealStock = new int[9];
        public float homeHeat;
        public bool openShop, reload243;
        public int graceNight = -1;
        // The crew: dirty cash waiting to be cleaned, runners, claimed blocks, and a rival move.
        public int stripWins, stripRuns, stripBeat, stripDay = -1, stripRaced;   // Redline Dragway (beat / raced: one bit per rival)
        public int stripBeatPro, stripBeatOutlaw;   // the harder ladders, for faster cars
        public float stripBest, stripBestMph; public bool stripReal;   // stripReal: the best was run with the cars' real power
        public int driftRuns, driftWins, driftBeat, driftDay = -1, driftRaced;   // Sidewinder Drift Park (beat / raced: one bit per rival)
        public float driftBest;
        public int f1Team, f1Podium, f1Won, f1Wins, f1Races, f1Day = -1, f1Raced;   // Silver Bay Circuit (podium / won / raced: one bit per event)
        public bool f1Licence, f1Champion;
        public float f1Best;
        public int dirty, runners, laundered, crewSold;
        public int runnerPacks = 50;  // bags each runner sells a night: more money, more risk
        public int runNight = -1, runBags, runCash, runLost; public bool runReported = true;   // the runners' night so far
        // The network: runners promoted to dealers, cartel plane drops, cops on the payroll, wholesale contracts.
        public int gigsDone, blogPosts, followers, sponsor;   // freelance client tier grows with gigs; blog followers bring brand sponsors
        public List<string> dealerNames = new List<string>();
        public int dealerPacks = 150, dlrBags, dlrCash, dlrLost;
        public int dropGood = -1, dropQty, dropNight = -1, dropCrate = -1, dropCrateQty; public bool cartel;
        public int cops, copsPaidDay = -1, copFavorDay = -1;
        public int contractGood = -1, contractQty, contractPay, contractNext = -1, contractStrikes;
        public int[] turf = new int[6];
        public int turfHit = -1, turfHitDay = -1;
        // Crew war: the day you last hit each rival crew, hits won, and the Vipers lying low after one.
        public int[] raidDay = { -1, -1, -1 };
        public int raidWins, vipersQuiet = -1;
        // Kingpin: Vic's stash, wholesale orders, the police probe and a lawyer on retainer.
        public bool stash, lawyer;
        public float probe;
        public int lastDealDay = -1, wholesaleGood = -1, wholesaleQty, wholesalePay, wholesaleDay = -1, raids;
        // Going legit: college, the license, and the pharmacy back door.
        public bool enrolled, license;
        public int classes, classDay = -1, examDay = -1, backDay = -1, skimDay = -1, backSold, inspectDay = -1;
        public float audit;
        public int[] wings = { -1, -1, -1, -1 };   // add-on room kind on each lot, -1 = empty lot
        public int villa;
        public bool voiceOff;                     // you switched co-op voice chat off
        public int bowlBest;                      // best bowling score
        // Co-op part 2: quick cash and pranks.
        public bool dashOn, petOn, nailsOn;
        public int dashRuns, dashTips, petGrooms, petSits, petGroomAsk = -1, petSitAsk = -1, nailKit, nailClients, nailStarSum;
        public List<int> thriftKind = new List<int>(), thriftPaid = new List<int>(), thriftWorth = new List<int>(), thriftListed = new List<int>();
        public List<string> thriftGone = new List<string>();
        public int thriftFlips, thriftProfit, barShifts, barTips, barNight = -1, pranks;
        public string tpAt = "", tpBy = "";
        // Glimmer (creator life): followers, posts, gear from Spark Lab, brand deals, the feed (id|place|likes|filter|reel).
        public bool glimOn;
        public int glimFollowers, glimPosts, glimReels, glimStreams, glimBest, glimEarned, glimDeal = -1, glimDealDue, glimLastDay;
        public List<int> glimGear = new List<int>(), glimDealsDone = new List<int>();
        public List<string> glimFeed = new List<string>();
        public string glimHandle = "", glimFit = "";
        public bool designOn;
        public int designJobs, designStarsX2, designEarned, designEvents, designEventEarned, designEvent = -1, designEventDay, designEventVenue, designEventTheme, designEventDecor, designEventFood, designEventMusic, designEventFee, designEventWish;
        public List<string> designBook = new List<string>();
        public List<int> yachtsOwned = new List<int>();
        public int yachtSlip = -1, yachtParties, yachtNights, yachtRentEarned, charterTrips, charterFish, charterEarned;
        public bool yachtRentOut, sportOwned;
        public int bowlUps, bowlUpEarned, cinemaFilm = -1, cinemaSince, cinemaWatched, truckEarned;
        public List<string> trucks = new List<string>();
        public int casinoWashDay = -1, casinoWashed, casinoWon, casinoLost, casinoHands, whaleDay = -1;
        public TowerJob tower = new TowerJob(); public int fieldTier, fieldFlights, fieldEarned, fieldJumps, fieldRuns, fieldLeaseDay = -1, planeBackDay, kestrelBackDay, linerBackDay, stripsSeen, bridgeDay = -1, bridgeCount; public List<int> bridges = new List<int>(); public float planeFuel = 1; public List<OwnedPlane> planes = new List<OwnedPlane>(); public AirlineSave airline = new AirlineSave(); public List<string> planesSeen = new List<string>(); public List<LostFound> lost = new List<LostFound>(); public List<LandBest> landBest = new List<LandBest>(); public int planeRatings, pilotMedals, rumorDay, landings, butters;   // planeBackDay: wrecked, and back from the shop on this day
        public int hounds;        // how many of Dray's walking machines you've put down
        public float suitBest;    // the quickest you have hit all nine practice targets in the suit, in seconds
        public int motelTier, motelNight = -1, repairJobs, repairEarned, chopCar = -1, chopPay, chopParts, boosts, chopEarned;   // "spot,menu,wrap" per food truck you own
        public int cottage, cottageUp;            // Cedar Cottage is yours; upgrades bits: 1 lights, 2 swing, 4 greenhouse
        public int[] crop = { -1, -1, -1, -1 }, cropDays = new int[4], cropWater = { -1, -1, -1, -1 };   // garden beds
        public int garage;        // 1 = garage over the driveway, 2 = plus the underground vault
        public List<OwnedMoto> motos = new List<OwnedMoto>();   // your motorcycles (LifeMoto.cs)
        public float bestWheelie;                               // meters, and how many times you split two cars in one go
        public int splits;
        public List<TrailerSave> trailers = new List<TrailerSave>();   // your trailers (LifeTow)
        public List<OwnedCar> fleet = new List<OwnedCar>();   // the other cars you own, waiting in your vault
        public OwnedCar phantom = new OwnedCar(), phantomStash = new OwnedCar();   // the vault Phantom's own mods; your car's while you drive it
        public bool phantomSwapped;
        public bool carsBack;     // the cars Trenton owned before the fleet existed have been put back
        public bool carBelow;     // your car is parked down in the vault                            // 1 = you own the Willow Circle villa
        public int estate;                           // 0 starter lot, 1 + east lot (pool), 2 + west lot (garage, pool house)
        // Guns and gear from Maple Outfitters (or Vic), health, armor and the wanted level.
        public List<int> guns = new List<int>();
        public int gun = -1;                         // the gun in your hand, -1 = none
        public List<int> knives = new List<int>();   // the ones you own (Knives.All)
        public int[] throwables = new int[3];       // grenades, Molotovs, flashbangs you carry
        public int knife = -1;                       // the one on your belt, -1 = none
        public List<int> silenced = new List<int>(); // guns with a silencer on the barrel
        public List<int> kitGuns = new List<int>(), kitParts = new List<int>();     // the parts on each gun you've built (GunKit.cs)
        public int kitOwned;                         // the parts you've bought
        public int plates = 3;                       // spare armor plates in your vest
        public float bloodOn;                        // 0..1, how much of somebody else's blood is on your clothes
        public int trunkBodies;
        public int[] ammo = new int[4];              // rounds by kind: pistol, SMG, shells, rifle
        public int armorKind, medkits, wanted, rangeBest, knockouts, clinicVisits, arrests, shootouts;
        public float armor, hp = 100;
        public bool permit;
        // Fist fights (LifeFists.cs): combinations the gym has taught you (bits), the record, and how black your eye is.
        public int stickups, muggings, picks; public List<string> robbed = new List<string>(); public List<int> robbedDay = new List<int>();    // hold-ups (LifeStickUp.cs), pockets (LifePockets.cs): where and when
        // On the sheet, in a cell, in court or away: LifeRap.cs, LifePrison.cs.
        public int[] raps = new int[7]; public int rapDay, fineDue, counsel, bailPaid, courtDay, owedDays, sentence, prisonTerms, washLoads, washDay, noodles; public string jail = ""; public long jailUntil, holdTill; public float tunnel = 0.55f; public bool wentLate, spoon, prisonPal, tunnelKnown, cellPhone, inOrange;
        public int breakins; public List<int> burgled = new List<int>(), burgledDay = new List<int>();
        public int[] loot = new int[12];                 // what you're carrying to the pawn shop, by Swag.All
        public int combos, fightsWon, fightsLost, knockedOut;
        public float eyeBruise;
        // Sniping: the best scope you own (0 none, 1 Scout, 2 Marksman, 3 Phantom), scopes owned
        // (bits), the suppressor, and your record from the rooftops.
        public int scope, scopesOwned, snipeHits, snipeHeads, contractsDone, contractDay = -1;
        public bool suppressor, bulletCamOff;
        // Your own buttons (Thumbs): left-handed, and each spot that was moved or resized.
        public float steerTune;         // how quick the steering is: -1 calm, 0 as it comes, 1 quick
        public int driveHelp = 1; public bool paddles;      // 0 easy, 1 normal, 2 real; shifting for yourself
        public bool lefty; public List<string> thumbs = new List<string>();
        public float snipeLongest;
        // The Army: 0 civilian, 1 signed up (boot camp next), 2 graduated boot camp. Your route
        // (rifleman, tankgunner, helipilot, subcrew...), boot camp scores, marksmanship badge
        // (0 none, 1 Marksman, 2 Sharpshooter, 3 Expert), orders followed and reprimands.
        public int army, armyDrill, armyPt, armyCourse, armyRange, armyBunk, armyBadge, armyOrders, armyReprimands, armyGradDay = -1;
        public bool armyHonor;
        public string armyRoute = "";
        public int contracts;                            // jobs done for the Harrow Group
        public int karsaTaken;                           // the places of Karsa that are ours, a bit each (LifeKarsaCity)
        // Post Nine: days there, the jobs done (a bit each), whether the first month is over, what you did for Sami (0 not asked) and with Reece (1 brought in, 2 his money, 3 let go), times in alone and the most you walked out with.
        public int tourDay, tourDone, tourSami, tourEnd, aloneTrips, aloneBest; public bool tourMonth;
        // Month two, in the mountains: the day it began (plus one; 0 not yet), what became of the man who buys roads (1 brought in, 2 Corvus's card, 3 the valley's), whether it's over; what you've built at the post (a bit each), nights the gate held, and what you said to Corvus (1 took it, 2 no, 3 asked).
        public int tourTwo, passEnd, baseUp, baseHeld, corvusSaid; public bool passMonth;
        // Month three, at the port: the day it began (plus one), the three parts of the battle you've been through (a bit each; the ones you won are in tourDone), how it ended (1 the port is ours, 2 it isn't), what became of Ms. Hale (1 brought in, 2 let go for what she knew, 3 let go for money), whether it's over, whether Karsa has fallen, and coming home: 1 on the way, 2 been met at the door.
        public int tourThree, portTried, portEnd, haleEnd, homeComing; public bool portMonth, cityFell;
        // Your own company: the day it began (plus one; 0 not yet), its name and badge, how well known it is, its trucks and helicopters, what it has earned, the last day that's been settled, how much of the work Corvus still has out of 100, and how Corvus ended (1 in court, 2 hired, 3 walked).
        public int company, companyName, companyCrest, companyRep, companyTrucks, companyKites, companyEarned, companyDay, companyNext, corvusShare = 55, corvusEnd; public bool companySold;
        public List<CompanyBid> companyBids = new List<CompanyBid>(); public List<CompanyTeam> companyTeams = new List<CompanyTeam>();
        // Your people out there, the two at the gate looking for work and the day they came, how often you asked each of your old squad and when, times taken prisoner, and the day you last bought a round.
        public List<SquadHand> hands = new List<SquadHand>(); public int[] asking = { -1, -1 }, oldAsked = new int[4], oldDay = new int[4]; public int askingDay = -1, captured, roundDay = -1;
        // Selection at Dry Lake: the next day to do (9 = all done), your best score for each, what you're paid a day, your roles, and whether their man at the range has found you.
        public int lakeDay, dayRate, role = -1, role2 = -1; public int[] lakeScores = new int[9]; public bool harrowCard;
        public int armyMissions, armyIssued = -1;        // deployments done; a rifle lent for one (taken back when you fly home)
        public List<string> armyMedals = new List<string>();
        // Veterans: the tier earned on discharge (0 none, 1 enlisted, 2 NCO, 3 officer, 4 Colonel, 5 General), the rank held, the day.
        public int vetTier, vetRank = -1, vetDay = -1, generalOpDay = -1;
        // Ironwood Security, the company a Colonel or General can found: guards on the payroll and the contracts running.
        public bool ironwood;
        public int ironwoodGuards, ironwoodEarned, ironwoodDay = -1, ironwoodRep;
        public List<string> ironwoodJobs = new List<string>();
        // The secret room behind the bookcase.
        public bool armory;          // this save has been looked at for guns an arrest took (Restock below)
        public bool gunsBack;        // got a pistol back after the police kept every gun (LifeCombat.cs)
        public bool gunRoom;
        // Every home (LifeHomes): what's built at each, which one you're underneath, the car warehouse
        // (bits: 1 the hall, 2 the platforms, 4 the double stacks), its light color, and the tunnel line.
        public List<HomeUps> homeUps = new List<HomeUps>();
        public string underHome = "";
        public int warehouse, hexLight;
        public bool tunnelLine;
        public int[] safeStock = new int[9];
        // Smuggling (Hustles > Smuggling): kingpin mode, bulk orders across the city and the runs in transit.
        public bool kingpinMode, compartment;
        public List<BulkOrder> bulk = new List<BulkOrder>();
        public int bulkDay = -1, bulkDone, bulkLost, bulkTotal, bulkSeq;
        // Dealer market (LifeMarket.cs): events, stash quality in stars, your brand, regulars + VIPs.
        public List<MktEvent> mktEvents = new List<MktEvent>();
        public float[] quality = new float[9];
        public string brandName = "";
        public int brandColor;
        public float brandRep;
        public List<Client> clients = new List<Client>();
        // The law fights back (LifeCase.cs): evidence board, the rat, stings.
        public List<Evidence> evidence = new List<Evidence>();
        public string ratName = "";
        public int ratDay = -1, burnerUntil = -1, stings, stingsDodged, ratsCaught;
        public List<string> ratClues = new List<string>();
        public List<string> burnedNames = new List<string>();
        public int heistTipDay = -1, heists;
        // True kingpin (LifeCartel.cs): Los Halcones trust and favors, wholesale to other cities.
        public float cartelTrust = -1;
        public int favorKind = -1, favorDay = -10, favorsDone;
        public List<SupplyDeal> supply = new List<SupplyDeal>();
        public List<string> shareCities = new List<string>();
        public List<int> shareValues = new List<int>();
        public List<CityCorner> corners = new List<CityCorner>();   // LifeCorners.cs
        public long lastSeen;                                         // real time of the last save (LifeAway.cs)
        // Where you were when you went to another app, and since when (LifeReturn.cs).
        public long leftAt; public string leftLand = ""; public bool leftCar, leftParked; public int leftModel; public float leftX, leftY, leftZ, leftYaw, leftFeet, leftCarX, leftCarY, leftCarZ, leftCarYaw;
        public int safeCash, disguiseDay = -1, armorDay = -1, scoutNight = -1, planDay = -1;
        public int safeStep = 1, safeCashStep = 1;   // the floor safe amount pickers
        // Club Nova: owned or not, tonight's setup, upgrades and the books.
        public bool club, clubSound, clubLights, clubVip, clubBar2;
        public int clubCover = 20, clubDjNight = -1, clubThemeNight = -1, clubThemeDay = -100, clubPaidDay = -1, clubBan = -1;
        public int clubNights, clubTotal, clubLast, clubLastGuests, clubSold, clubSoldNight = -1;
        public float clubHype;
        // The Gilded Lounge.
        public bool lounge, loungeStage, loungeChamp;
        public int loungePaidDay = -1, loungeFeatureNight = -1, loungeNights, loungeTotal, loungeLast, loungeLastGuests, loungeBan = -1;

        // Real estate: Halden Tower, The Vantage and the Service Row shops.
        public RealtySave realty = new RealtySave();
        // Silver Bay businesses run from the CEO Desk.
        public EmpireSave empire = new EmpireSave();
        // Living Town: what the neighbors remember about you.
        public List<LocalMemo> locals = new List<LocalMemo>();
        public List<Grudge> grudges = new List<Grudge>();
        public List<FaceSaved> faces = new List<FaceSaved>();      // strangers out West who remember you (LifeMinds.cs)
        public int nightBeat, nightWins, nightBusted = -1, nightTold = -9; public int[] nightGone = new int[14], nightRide = new int[14];   // street races (LifeNightRace.cs)
        public List<LostCar> nightLost = new List<LostCar>();
        public LoveSave love = new LoveSave();   // who you love, the wedding, living together and the kid (LifeLove.cs)
        public int scoreNow, heldHand = -1; public List<int> owesYou = new List<int>(); public List<ScoreSave> scores = new List<ScoreSave>(); public int[] evStock = new int[9]; public int evCash; public bool evSeen;  // the big jobs, one entry each (LifeScore.cs)
        public int radio;                                       // the station your car radio is on, -1 is off (LifeRadio.cs)
        public bool radioLow;
        public List<string> radioDid = new List<string>();      // "day|what|where", for the morning news
        public StorySave story = new StorySave(); public int[] oddDay = new int[8], oddBest = new int[8];   // jobs west of the tunnel: the day each last paid in full (LifeOddJobs.cs)
        public MineSave mine = new MineSave();
        public SuitSave suits = new SuitSave();
        public int mailDay = -99;      // the last time there was something in the mail for you
        public int birthday;           // month * 100 + day, by the real calendar
        public List<BuiltHome> builtHomes = new List<BuiltHome>();   // homes you built yourself (LifeBuildHome.cs)
        public bool strongroom, stashHome; public int vaultGold, vaultWashed; public string raidHome = ""; public int[] vaultUps = new int[VaultUp.All.Length];   // the inner vault, its upgrades, one kilo bars in it, and whether the stash lives there (LifeVaultUps.cs)
        public int presents;           // wrapped, waiting for somebody (LifeFair.cs)

        static string PathOf => System.IO.Path.Combine(Application.persistentDataPath, "life.json");

        public static LifeSave Load()
        {
            try
            {
                if (File.Exists(PathOf))
                {
                    var s = JsonUtility.FromJson<LifeSave>(File.ReadAllText(PathOf));
                    if (s != null && s.needs != null && s.needs.Length == 6)
                    {
                        if (s.skills == null || s.skills.Length < 9) { var k = new float[9]; if (s.skills != null) Array.Copy(s.skills, k, s.skills.Length); s.skills = k; }
                        if (s.ammo == null || s.ammo.Length < 4) s.ammo = new int[4];
                        if (s.guns == null) s.guns = new List<int>();
                        if (s.motos == null) s.motos = new List<OwnedMoto>();
                        s.motos.RemoveAll(m => m == null); foreach (var m in s.motos) if (m.fit == null || m.fit.Length != 12) m.fit = new int[12];
                        if (s.fleet == null) s.fleet = new List<OwnedCar>(); if (s.trailers == null) s.trailers = new List<TrailerSave>();
                        if (s.homeUps == null) s.homeUps = new List<HomeUps>();
                        if (s.underHome == null) s.underHome = ""; if (s.raidHome == null) s.raidHome = ""; if (s.vaultUps == null || s.vaultUps.Length < VaultUp.All.Length) { var q = new int[VaultUp.All.Length]; if (s.vaultUps != null) Array.Copy(s.vaultUps, q, s.vaultUps.Length); s.vaultUps = q; }
                        if (s.safeStock == null || s.safeStock.Length < 9) { var q = new int[9]; if (s.safeStock != null) Array.Copy(s.safeStock, q, s.safeStock.Length); s.safeStock = q; };
                        if (s.shopStock == null || s.shopStock.Length < 4) s.shopStock = new int[4];
                        if (s.produce == null || s.produce.Length < 4) s.produce = new int[4];
                        if (s.bedCrop == null || s.bedCrop.Length < 4) s.bedCrop = new[] { -1, -1, -1, -1 };
                        if (s.bedGrowth == null || s.bedGrowth.Length < 4) s.bedGrowth = new float[4];
                        if (s.bedWatered == null || s.bedWatered.Length < 4) s.bedWatered = new[] { -1, -1, -1, -1 };
                        if (s.dealStock == null || s.dealStock.Length < 9) { var d = new int[9]; if (s.dealStock != null) Array.Copy(s.dealStock, d, s.dealStock.Length); s.dealStock = d; }
                        if (s.turf == null || s.turf.Length < 6) s.turf = new int[6];
                        if (s.wings == null || s.wings.Length < 4) s.wings = new[] { -1, -1, -1, -1 };
                        if (s.shopOrders == null) s.shopOrders = new List<string>();
                        if (s.glimGear == null) s.glimGear = new List<int>();
                        if (s.glimDealsDone == null) s.glimDealsDone = new List<int>();
                        if (s.glimFeed == null) s.glimFeed = new List<string>();
                        if (s.glimHandle == null) s.glimHandle = "";
                        if (s.glimFit == null) s.glimFit = "";
                        if (s.designBook == null) s.designBook = new List<string>();
                        if (s.yachtsOwned == null) s.yachtsOwned = new List<int>();
                        if (s.trucks == null) s.trucks = new List<string>();
                        if (s.bulk == null) s.bulk = new List<BulkOrder>();
                        if (s.mktEvents == null) s.mktEvents = new List<MktEvent>();
                        if (s.clients == null) s.clients = new List<Client>();
                        if (s.evidence == null) s.evidence = new List<Evidence>();
                        if (s.ratClues == null) s.ratClues = new List<string>();
                        if (s.burnedNames == null) s.burnedNames = new List<string>();
                        if (s.ratName == null) s.ratName = "";
                        if (s.supply == null) s.supply = new List<SupplyDeal>();
                        if (s.corners == null) s.corners = new List<CityCorner>();
                        if (s.shareCities == null || s.shareValues == null || s.shareCities.Count != s.shareValues.Count) { s.shareCities = new List<string>(); s.shareValues = new List<int>(); }
                        s.favorKind = -1;
                        if (s.quality == null || s.quality.Length < 9) { var q = new float[9]; if (s.quality != null) Array.Copy(s.quality, q, s.quality.Length); s.quality = q; }
                        if (s.ink == null || s.ink.Length < 3) s.ink = new int[3];
                        if (s.realty == null) s.realty = new RealtySave();
                        if (s.realty.leases == null) s.realty.leases = new List<OfficeLease>();
                        if (s.realty.units == null) s.realty.units = new List<AptUnit>();
                        if (s.realty.biz == null) s.realty.biz = new List<string>();
                        if (s.italyHomes == null) s.italyHomes = new int[11]; else if (s.italyHomes.Length < 11) Array.Resize(ref s.italyHomes, 11);
                        if (s.swedenHomes == null) s.swedenHomes = new int[9]; else if (s.swedenHomes.Length < 9) Array.Resize(ref s.swedenHomes, 9);
                        if (s.westHomes == null || s.westHomes.Length < 20) { var wh = new int[20]; if (s.westHomes != null) Array.Copy(s.westHomes, wh, s.westHomes.Length); s.westHomes = wh; }
                        if (s.pineCabins == null || s.pineCabins.Length < 6) s.pineCabins = new int[6];
                        if (s.farHomes == null) s.farHomes = new List<HomeUps>(); if (s.artGone == null) s.artGone = new List<string>(); if (s.goldGone == null) s.goldGone = new List<string>();
                        if (s.stamps == null) s.stamps = new List<string>(); if (s.heron == null) s.heron = new List<int>(); if (s.trade == null) s.trade = new List<int>();
                        if (s.beachHomes == null || s.beachHomes.Length < 6) { var bh = new int[6]; if (s.beachHomes != null) Array.Copy(s.beachHomes, bh, s.beachHomes.Length); s.beachHomes = bh; }
                        if (s.empire == null) s.empire = new EmpireSave();
                        s.empire.Fix(); s.story ??= new StorySave(); s.story.Fix();
                        s.Restock();
                        return s;
                    }
                }
            }
            catch (Exception e) { Debug.LogWarning("[PocketLife] Could not read save: " + e.Message); }
            return new LifeSave { armory = true };   // a new life starts without guns
        }

        static readonly string[] Stock =
        {
            "glock17", "m1911", "deagle", "makarov", "python357", "model29", "mp5", "uzi", "p90", "mac10", "spas12", "benelli_m4", "doublebarrel",
            "m4a1", "ak47", "scarh", "awm", "barrett", "m249", "pkm",
        };

        /// Until TestFlight 392 an arrest took every street gun you owned. A save from before that was fixed gets a full
        /// set back, once: guns of every kind, rounds, knives, things to throw, a vest and med kits. True if it did.
        public bool Restock()
        {
            if (armory) return false;
            armory = true;
            if (arrests == 0 && !gunsBack) return false;
            foreach (var key in Stock) { int g = Array.FindIndex(Arms.Guns, x => x.Key == key); if (g >= 0 && !guns.Contains(g)) guns.Add(g); }
            gun = Array.FindIndex(Arms.Guns, x => x.Key == "m4a1");
            var full = new[] { 600, 1200, 240, 1500 };
            for (int i = 0; i < full.Length; i++) ammo[i] = Mathf.Max(ammo[i], full[i]);
            for (int i = 0; i < Knives.All.Length; i++) if (!knives.Contains(i)) knives.Add(i);
            if (knife < 0) knife = 1;
            if (throwables == null || throwables.Length < 3) throwables = new int[3];
            for (int i = 0; i < throwables.Length; i++) throwables[i] = Mathf.Max(throwables[i], 6);
            armorKind = 2; armor = Arms.Armor[2].max; medkits = Mathf.Max(medkits, 9);
            scope = 3; scopesOwned |= 2 | 4 | 8;
            gunsBack = armoryNews = true;
            return true;
        }

        [NonSerialized] public bool armoryNews;   // tell them once they're out on foot

        public void Write()
        {
            lastSeen = DateTimeOffset.UtcNow.ToUnixTimeSeconds();   // for the while-you-were-away recap
            try { File.WriteAllText(PathOf, JsonUtility.ToJson(this)); }
            catch (Exception e) { Debug.LogWarning("[PocketLife] Could not save: " + e.Message); }
        }

        public float this[Need n] { get => needs[(int)n]; set => needs[(int)n] = Mathf.Clamp(value, 0, 100); }

        public bool First(string id)
        {
            if (firsts.Contains(id)) return false;
            firsts.Add(id);
            return true;
        }
    }

    public static class Needs
    {
        public static readonly string[] Names = { "Hunger", "Energy", "Hygiene", "Bladder", "Fun", "Social" };
        // Points lost per game hour while awake.
        static readonly float[] Decay = { 1.2f, 0.9f, 0.8f, 1.6f, 1.0f, 0.7f };
        /// Time alone never drags a need below this, so your sim never ends up starving or exhausted.
        public const float Floor = 35;

        public static void Tick(LifeSave s, float hours, bool asleep)
        {
            for (int i = 0; i < 6; i++)
            {
                float rate = Decay[i];
                if (asleep) rate *= i == (int)Need.Energy ? 0 : 0.35f;
                float v = s.needs[i];
                s.needs[i] = Mathf.Clamp(Mathf.Max(Mathf.Min(v, Floor), v - rate * hours), 0, 100);
            }
        }

        /// -100..100: how your sim feels overall. Very low needs weigh more.
        public static float Mood(LifeSave s)
        {
            float sum = 0;
            for (int i = 0; i < 6; i++)
            {
                float v = s.needs[i];
                sum += v < 25 ? (v - 25) * 2.2f + 25 - 50 : v - 50;
            }
            return Mathf.Clamp(sum / 6 * 2, -100, 100);
        }

        public static string MoodName(float mood, LifeSave s)
        {
            if (s[Need.Energy] < 20) return "Exhausted";
            if (s[Need.Hunger] < 20) return "Starving";
            if (s[Need.Bladder] < 15) return "Desperate";
            if (s[Need.Hygiene] < 20) return "Grubby";
            if (s[Need.Fun] < 20) return "Bored";
            if (s[Need.Social] < 20) return "Lonely";
            if (mood > 60) return "Inspired";
            if (mood > 30) return "Happy";
            if (mood > 0) return "Fine";
            if (mood > -30) return "Uncomfortable";
            return "Miserable";
        }

        public static Color MoodColor(float mood) =>
            mood > 30 ? Shapes.Hex("#3DDC97") : mood > 0 ? Shapes.Hex("#A6E06B") : mood > -30 ? Shapes.Hex("#F5C04E") : Shapes.Hex("#F0605D");

        public static Color BarColor(float v) =>
            v > 60 ? Shapes.Hex("#3DDC97") : v > 35 ? Shapes.Hex("#C9E265") : v > 18 ? Shapes.Hex("#F5B84E") : Shapes.Hex("#F0605D");

        public static int Lowest(LifeSave s)
        {
            int best = 0;
            for (int i = 1; i < 6; i++) if (s.needs[i] < s.needs[best]) best = i;
            return best;
        }

        public static string Thought(Need n) => n switch
        {
            Need.Hunger => "I'm so hungry...",
            Need.Energy => "I need some sleep.",
            Need.Hygiene => "I could really use a shower.",
            Need.Bladder => "Bathroom. Now.",
            Need.Fun => "I'm bored out of my mind.",
            _ => "I wish I had someone to talk to."
        };
    }

    public static class Skills
    {
        public static readonly string[] Names = { "Cooking", "Charisma", "Fitness", "Business", "Creativity", "Mechanic", "Driving", "Aim", "Fighting" };
        public const int Max = 10;

        /// XP needed to go from level L to L+1 grows a little each level.
        public static float Need(int level) => 60 + level * 35;

        public static int Level(float xp)
        {
            int level = 0;
            while (level < Max && xp >= Need(level)) { xp -= Need(level); level++; }
            return level;
        }

        public static float Into(float xp)
        {
            int level = 0;
            while (level < Max && xp >= Need(level)) { xp -= Need(level); level++; }
            return level >= Max ? 1 : xp / Need(level);
        }
    }

    public static class Dreams
    {
        public static readonly (string id, string name, string line)[] All =
        {
            ("mogul", "Business mogul", "Run a business empire"),
            ("chef", "Master chef", "Cook like a legend"),
            ("cars", "Car collector", "Own a garage of dream cars"),
            ("hero", "Hometown hero", "Keep the town safe"),
            ("doctor", "Doctor", "Help people get better"),
        };

        public static string Name(string id) { foreach (var d in All) if (d.id == id) return d.name; return "Dreamer"; }
    }
}
