using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Month two, in the Narrows: the front has moved up into the mountains and so have you. A convoy that doesn't get there, tea
    /// with a man who decides who may live in his valley, people in a cave, drones, a bridge, a helicopter down in a bowl, two
    /// nights' walk with somebody hanging off your shoulder, and the man who buys roads.
    public partial class Life
    {
        const int JobRoad = 8, JobElder = 9, JobCaves = 10, JobDrones = 11, JobBridge = 12, JobKite = 13, JobWalk = 14, JobVarga = 15; internal const int MonthOneJobs = 8;
        internal const int MonthTwoJobs = 16; internal int MonthNow => Save.tourThree > 0 ? 3 : Save.tourTwo > 0 ? 2 : 1;
        /// The day of this month, from 1.
        internal int TourToday => Save.tourThree > 0 ? Save.tourDay - Save.tourThree + 2 : Save.tourTwo > 0 ? Save.tourDay - Save.tourTwo + 2 : Save.tourDay + 1;
        bool OnPayDays => TourToday <= TourDays;
        internal int PassCount { get { int n = 0; for (int k = MonthOneJobs; k < MonthTwoJobs; k++) if (TourDid(k)) n++; return n; } }
        void MonthTwo() { if (Save.tourTwo > 0 || !Save.tourMonth) return; Save.tourTwo = Save.tourDay + 1; if (!Shooting) Save.Write(); }

        /// Who knows the road: Sami, if he's still there to ask.
        string Guide => Save.tourSami > 0 ? "Sami" : "Nadir";
        Escort GuideComes(float x, float z) { var e = Save.tourSami > 0 ? NewEscort("Sami", "Casual3_Male", 3, 2, 9, 2, x, z) : NewEscort("Nadir", "Casual2_Male", 4, 1, 5, 4, x, z); sami = e.B; escorts.Add(e); Vests.Wear(e.B, 1, CamoHex); return e; }

        static Vector2[] PassFires(int k) => k == JobCaves ? new[] { new Vector2(104, 250), new Vector2(92, 272), new Vector2(124, 258), new Vector2(156, 150) } : k == JobVarga ? new[] { new Vector2(224, 70), new Vector2(214, 52), new Vector2(160, 142), new Vector2(236, 84) } : new[] { new Vector2(222, 66), new Vector2(158, 146), new Vector2(104, 248), new Vector2(68, 18) };

        class PassTruck { public Transform T; public readonly Transform[] W = new Transform[4]; public float S, V; public bool Dead, Stopped; }
        readonly List<PassTruck> passTrucks = new List<PassTruck>(); PassTruck lead; float passAt, passClock, blowS, s0Road; int passSaid, hurtLost;
        PassTruck NewPassTruck(string name, float s, bool north)
        {
            var t = new PassTruck { T = new GameObject(name).transform, S = s }; t.T.SetParent(tourLoose, false); WarProps.Put("guntruck", t.T); for (int i = 0; i < 4; i++) { t.W[i] = WarProps.Put("truckwheel", t.T); t.W[i].localPosition = new Vector3(i % 2 == 0 ? 1.12f : -1.12f, 0.57f, i < 2 ? 1.9f : -1.85f); t.W[i].localRotation = Quaternion.Euler(0, i % 2 == 1 ? 180 : 0, 0); }
            PassDrive(t, 0, north); var (_, way) = RoadAt(s); t.T.rotation = Quaternion.LookRotation(north ? way : -way); passTrucks.Add(t); return t;
        }
        void PassDrive(PassTruck t, float dt, bool north)
        {
            t.S += t.V * dt * (north ? 1 : -1); var (at, way) = RoadAt(t.S); if (!north) way = -way; t.T.position = at; t.T.rotation = Quaternion.Slerp(t.T.rotation, Quaternion.LookRotation(way), dt * 4); foreach (var w in t.W) if (w != null) w.Rotate(t.V * dt / 0.57f * Mathf.Rad2Deg * (w.localPosition.x < 0 ? -1 : 1), 0, 0, Space.Self);
        }
        /// Something that stops people and bullets, put down for this job only.
        void PassBlock(Vector3 at, float yaw, float wide, float along, float top)
        {
            var q = Quaternion.Euler(0, yaw, 0); for (float a = -along / 2 + wide / 2; a <= along / 2 - wide / 2 + 0.01f; a += wide * 0.8f) { var p = at + q * Vector3.forward * a; var box = new FightMap.Box { R = new Rect(p.x - wide / 2, p.z - wide / 2, wide, wide), Top = top }; FightMap.Sills.Add(box); var cells = new List<Vector2Int>(); for (float x = -wide / 2 + 0.3f; x <= wide / 2; x += 0.7f) for (float z = -wide / 2 + 0.3f; z <= wide / 2; z += 0.7f) { var c = HouseGrid.ToCell(p + new Vector3(x, 0, z)); if (karsa.Grid.IsBlocked(c) || cells.Contains(c)) continue; cells.Add(c); karsa.Grid.Block(c); karsa.Dry?.Block(c); } bags.Add((box, cells.ToArray())); }
        }

        int OnTheGround => foes.FindAll(f => f.Team == 2 && f.Active && f.Fight && !f.Calm).Count;
        void Wave(int n, float near = 36, float far = 88) => StartCoroutine(OffTheMountain(You.transform.position, n, near, far));
        void PassStart(float s, bool north = true) { var (at, way) = RoadAt(s); JobStart(at.x - CT(0, 0).x, at.z - CT(0, 0).z, Quaternion.LookRotation(north ? way : -way).eulerAngles.y); }
        Vector2 PassXZ(string spot) { var a = PassAt(spot); var o = CT(0, 0); return new Vector2(a.x - o.x, a.z - o.z); }
        Rect About(Vector2 at, float r) => new Rect(at.x - r, at.y - r, r * 2, r * 2);

        void PassSetUp(int k)
        {
            passSaid = hurtLost = 0; passClock = 0; passAt = Time.time; lead = null; ridgeSaid = 0;
            switch (k)
            {
                case JobRoad: RoadSetUp(); break;
                case JobElder:
                    PassStart(RoadFar(PassAt("town")) - 34); { var t = PassXZ("well"); var e = NewEscort("Haji Karim", "Casual_Bald", 4, 1, 8, 4, t.x + 3, t.y + 2.4f); e.B.transform.rotation = Quaternion.LookRotation(Flat(You.transform.position - e.B.transform.position)); escorts.Add(e); GuideComes(t.x + 5, t.y); var g = WarProps.Put("crate", tourLoose); g.position = PassAt("well") + new Vector3(5.5f, 0, 5); }
                    SetObjective(escorts[0].B.transform.position, "Drink tea with the elder"); Side("Dalton", "He decides who sleeps in this valley. Take your helmet off if he looks at it.", 3.8f); break;
                case JobCaves:
                {
                    int c = Random.Range(0, 2); var deep = PassXZ("cave" + c); PassStart(RoadFar(PassAt("bend")) + 26); for (int i = 0; i < 3; i++) { var e = NewEscort(new[] { "Dr. Lund", "Samira", "Old Yusuf" }[i], new[] { "Casual2_Female", "Casual3_Female", "Casual_Bald" }[i], i == 0 ? 0 : 4, 1 + i * 2, 0, 1 + i, deep.x - 1.2f + i * 1.3f, deep.y + (i % 2) * 0.9f); var w = WoundPose.On(e.B); w.Now = WoundPose.Shape.Kneel; w.Arms = WoundPose.Hands.Head; escorts.Add(e); }
                    Guards(About(PassXZ("camp"), 17), 4); Guards(About(PassXZ("mouth" + c), 9), 2); Guards(About(deep, 7), 2); SetObjective(PassAt("camp"), "Find which cave they're in"); HoldBack(PassXZ("town").x, PassXZ("town").y + 8); Side("Imani", "Eight outside the rock, maybe more in it. Three people of ours. I don't know which hole.", 4); break;
                }
                case JobDrones: PassStart(RoadFar(PassAt("town")) - 12); Families(About(PassXZ("town"), 14), 5); GuideComes(PassXZ("town").x, PassXZ("town").y); SetObjective(PassAt("bend"), "Walk the road and listen"); passClock = Random.Range(14f, 26f); Side("Boone", "They say it's a mosquito. The size of a dog. That drops things.", 3.4f); break;
                case JobBridge: PassStart(RoadFar(PassAt("bridge")) - 78); Guards(About(PassXZ("bridge"), 15), 5); SetObjective(PassAt("bridge"), "Put three charges on the bridge"); Side("Dalton", "Three trucks of ours are coming home without us in them. They cross that bridge or they don't.", 4.2f); break;
                case JobKite: KiteSetUp(); break;
                case JobWalk: WalkSetUp(); break;
                case JobVarga:
                {
                    PassStart(RoadFar(PassAt("farm")) - 30); var f = PassXZ("farm"); var e = NewEscort("Varga", "Casual_Bald", 1, 0, 103, 1, f.x, f.y + 2); e.B.transform.rotation = Quaternion.LookRotation(Flat(You.transform.position - e.B.transform.position)); escorts.Add(e); Guards(About(f, 16), 6); foreach (var g in foes) if (g.Calm) { g.Story = true; g.RoundAt = Time.time + 9999; }
                    lakeNoGun = true; HoldBack(PassXZ("bend").x, PassXZ("bend").y); SetObjective(e.B.transform.position, "Go and sit down with him"); Side("Dalton", "He asked for you. By name. Guns down, we're a minute behind you.", 3.8f); break;
                }
            }
        }

        void PassRun(float dt, Vector3 me, int left)
        {
            RidgeTick(dt); LeanOnTick(dt); int ground = OnTheGround; KarsaStragglers(ground);
            switch (tourJob)
            {
                case JobRoad: RoadTick(dt, me, ground); break;
                case JobElder: ElderTick(dt, me, ground); break;
                case JobCaves: CavesTick(dt, me, ground); break;
                case JobDrones: DronesTick(dt, me, ground); break;
                case JobBridge: BridgeJobTick(dt, me, ground); break;
                case JobKite: KiteDownTick(dt, me, ground); break;
                case JobWalk: WalkTick(dt, me, ground); break;
                case JobVarga: VargaTick(dt, me, ground); break;
            }
        }

        // ---------- One: the road up ----------

        void RoadSetUp()
        {
            float s0 = RoadFar(PassAt("south")); s0Road = s0; PassStart(s0 - 4); GuideComes(PassXZ("south").x, PassXZ("south").y); escorts[0].B.gameObject.SetActive(false); var (at, way) = RoadAt(s0 - 2); truck = SpawnRig("ram", 0, at, Quaternion.LookRotation(way).eulerAngles.y); armor.Remove(truck); DressTruck(); truckFlat = false; truckJolt = 0; looseCars.Clear(); truckHp = 420; truckGunAt = truckGunRest = 0; truckTwo = null; NewTruckSound();
            lead = NewPassTruck("Boone's truck", s0 + 16, true); float town = RoadFar(PassAt("town")); blowS = Mathf.Lerp(s0, town, Random.Range(0.5f, 0.7f)); SquadAway(); GetInTruck(); SetObjective(PassAt("town"), "Follow Boone up to the village"); Radio("Dalton", "Boone's in front, we're behind. Twenty meters. If he stops, you don't sit there and look at him.", 4.4f);
        }

        void RoadTick(float dt, Vector3 me, int ground)
        {
            if (truck == null || lead == null) return; LooseCarsTick(dt); if (lakeRide) { RideTruck(dt); GunOnTheRoof(dt); } float mine = RoadFar(truck.Pos);
            switch (jobStep)
            {
                case 0:
                    float gap = lead.S - mine; lead.V = Mathf.MoveTowards(lead.V, gap > 30 ? 0 : Mathf.Lerp(9.5f, 3, (gap - 15) / 15), dt * 5); PassDrive(lead, dt, true); JobText("Follow Boone up to the village");
                    var says = new[] { ("Boone", "Look at that. If nobody was trying to kill us it'd be a postcard."), (Guide, "There are always goats here. Always. On both sides."), ("Vance", "Anybody see a goat?") }; if (passSaid < 3 && lead.S > Mathf.Lerp(s0Road, blowS, 0.25f + passSaid * 0.26f)) { Radio(says[passSaid].Item1, says[passSaid].Item2, 3); passSaid++; }
                    if (lead.S >= blowS) RoadBlows(); break;
                case 1:
                    if (JobSince > 5 && waveJob < 1) { waveJob = 1; Radio("Dalton", "They're on the RIDGE! Both sides! Get people out of that truck!", 3); } if (JobSince > 16 && waveJob < 2) { waveJob = 2; Wave(5); Radio("Imani", "More of them. On foot. Coming down behind us!", 2.6f); } if (JobSince > 52 && waveJob < 3) { waveJob = 3; Wave(5); } if (JobSince > 95 && waveJob < 4) { waveJob = 4; Wave(6); RidgeUp(truck.Pos, 2); }
                    int alive = 0, inside = 0; Escort at = null; float near = 2.4f; foreach (var e in escorts) { if (e.B == null || e.B == sami) continue; if (e.Down) { inside++; continue; } if (e.Hp <= 0) continue; alive++; if (e != leaner) e.Hp -= dt * 0.62f; if (e.Hp <= 0) { hurtLost++; Radio("Vance", "He's gone. He's gone, leave him. The other one!", 2.6f); WoundPose.Off(e.B); e.B.Play("death", true); if (leaner == e) SetDown(); continue; } float d = Flat(me - e.B.transform.position).magnitude; if (leaner == null && !lakeRide && d < near) { near = d; at = e; } }
                    if (leaner != null) { JobText("Get him to your truck"); if (objBeacon != null) objBeacon.transform.position = objective = truck.Pos; if (Flat(me - truck.Pos).magnitude < 4.6f && HoldFor(dt, 0.7f, "delivery-truck", null)) { var e = leaner; SetDown(); e.Down = true; e.B.gameObject.SetActive(false); inside++; alive--; Radio("Vance", "Got him. Got him! Next one!", 1.8f); } }
                    else if (at != null) { if (HoldFor(dt, 1.1f, "handshake", null)) LeanOn(at); }
                    else if (lakeRide) { JobText("Stop and get them out"); if (Mathf.Abs(truck.Speed) < 1.4f) JobButton("door", OutOfTheTruck); } else JobText("Pull them out of Boone's truck");
                    if (alive == 0 && leaner == null) { if (inside == 0) { JobOver(false, "You drive back down with nobody in the back. At the roadblock they've already put the kettle on for six."); return; } JobTo(2); SetObjective(truck.Pos, "Back in the truck"); Radio("Dalton", "That's everybody! IN! Get in and GO!", 2.4f); }
                    break;
                case 2:
                    if (!lakeRide) { JobText("Back in the truck"); if (Flat(me - truck.Pos).magnitude < 4.6f) JobButton("delivery-truck", () => { BackInTheTruck(); SetObjective(PassAt("town"), "Get them to the village"); }); break; }
                    JobText("Get them to the village   truck " + Mathf.CeilToInt(Mathf.Max(0, truckHp) / 4.2f) + "%"); if (Flat(truck.Pos - PassAt("town")).magnitude < 14) { truck.Speed = Mathf.MoveTowards(truck.Speed, 0, dt * 14); if (Mathf.Abs(truck.Speed) < 1) JobOver(true, hurtLost > 0 ? "One stretcher, and one blanket with boots sticking out of it. Boone sits on the step of the truck and doesn't make a joke. He doesn't make one all day." : "They lay them both on a carpet in somebody's front room. The old woman there won't let anyone help her. Boone kisses the wheel of your truck.", hurtLost > 0 ? -900 : 700); }
                    break;
            }
        }

        void RoadBlows()
        {
            JobTo(1); lead.V = 0; lead.Dead = true; karsaFightAt = Time.time; var (at, way) = RoadAt(lead.S); var right = new Vector3(way.z, 0, -way.x); Blow(at, 6, 0, false, 2.1f); WarLight.Flash(at + Vector3.up * 2, 40, 34, 0.28f); truckJolt = 1; truck.Speed *= 0.5f; float side = karsa.Grid.Stand(at + right * 4.6f, 1.2f) ? 1 : -1; var p = at + right * side * 3.9f;
            lead.T.SetPositionAndRotation(p + Vector3.up * 0.25f, Quaternion.LookRotation(way) * Quaternion.Euler(-4, 22 * side, -19 * side)); PassBlock(p, lead.T.eulerAngles.y, 2.4f, 5, 2.1f); Flames.Burn(p + Vector3.up * 1.5f + way * 1.6f, 1.1f, 9999, false, lead.T); PassSmoke(p + Vector3.up * 2);
            for (int i = 0; i < 2; i++) { var o = CT(0, 0); var q = p - right * side * 2.6f + way * (i == 0 ? -1.4f : 1.8f); var e = NewEscort(i == 0 ? "Harlan" : "Pike", i == 0 ? "Casual2_Male" : "Casual_Male", i, 2 + i * 3, 111, 111, q.x - o.x, q.z - o.z); ArmyKit.Hat(e.B, ArmyKit.Helmet); Vests.Wear(e.B, 2, CamoHex); var w = WoundPose.On(e.B); w.Now = WoundPose.Shape.Sit; w.Arms = WoundPose.Hands.Clutch; e.Hp = i == 0 ? 78 : 100; escorts.Add(e); }
            RidgeUp(truck.Pos, 6); SetObjective(p, "Stop and get them out"); Radio("Boone", "WE'RE HIT! WE'RE HIT! I can't feel the... get us OUT!", 3);
        }

        // ---------- Two: tea ----------

        static readonly (int who, string line)[] ElderTalk =
        {
            (0, "Sit. It is not good tea. It is the tea we have."), (1, "He says his valley has been bought. All of it. By a man who has never drunk from the well."), (0, "My father threw your kind of soldier out of here. Before that, his father, another kind. You all bring the same boots."), (1, "He says... he says the man's people come tonight, for the road. He wants to know if you'll be gone by then, like the others."),
        };

        void ElderTick(float dt, Vector3 me, int ground)
        {
            var el = escorts[0]; bool hot = jobStep == 3 || jobStep == 4; var mark = CT(186, 146);
            switch (jobStep)
            {
                case 0: JobText("Drink tea with the elder"); if (Flat(me - el.B.transform.position).magnitude < 2.8f) JobButton("teacup-without-handle", () => { JobTo(1); passSaid = 0; if (objBeacon != null) objBeacon.SetActive(false); }); break;
                case 1:
                    JobText("Listen to him"); if (passSaid < ElderTalk.Length && JobSince > 0.4f + passSaid * 4.4f) { var (who, line) = ElderTalk[passSaid++]; NpcLine(who == 0 ? el.B : sami, line, 4.2f); }
                    if (JobSince > 1 + ElderTalk.Length * 4.4f) { JobTo(2); passClock = Random.Range(10f, 24f); Side("Vance", "The kids have gone in. Did anyone see the kids go in?", 3); Omen(me, 0, 2); } break;
                case 2: JobText("Wait"); if (JobSince > passClock) { JobTo(3); passClock = 165; karsaFightAt = Time.time; for (int i = 0; i < callsLeft.Length; i++) if (i != 1 && i != 4) callsLeft[i] = 0; StartCoroutine(TubeRound(PassAt("well") + new Vector3(30, 14, -36), PassAt("well") + new Vector3(-3, 0.4f, 3), 40)); RidgeUp(PassAt("well"), 6); Side("Dalton", "CONTACT! ON THE ROCKS! Get into the houses!", 2.8f); } break;
                case 3:
                    passClock -= dt; int min = Mathf.CeilToInt(passClock / 165 * 20); JobText("Hold the village   Kite is " + (min > 1 ? min + " minutes out" : "nearly here")); float t = 165 - passClock; float[] at = { 7, 40, 78, 118 }; if (waveJob < at.Length && t > at[waveJob]) { Wave(3 + waveJob + (tourSolo ? 0 : 1)); if (waveJob > 0) RidgeUp(PassAt("well"), 2); Side(new[] { "Imani", "Boone", "Vance", "Dalton" }[waveJob], new[] { "They're coming down out of the rocks. A lot of them.", "Here they come again! Is there a door on this house? Why isn't there a door?", "I'm on my last bandage! Nobody else get hit!", "Kite, Kite, this is Two-One... say again? He's breaking up. HOLD!" }[waveJob], 3); waveJob++; }
                    if (el.Hp > 0) { if (ground > 0 && foes.Exists(f => f.Team == 2 && f.Active && Flat(f.Pos - el.B.transform.position).magnitude < 5)) el.Hp -= dt * 14; if (el.Hp <= 0) { WoundPose.Off(el.B); el.B.Play("death", true); Gore.Pool(el.B, 0.8f); Radio(Guide, "They got to him. They walked past us and they got to him.", 3); } }
                    if (passClock <= 0) { JobTo(4); StartCoroutine(KiteLands(mark, 60)); RidgeGo(); SetObjective(mark, "Get to Kite"); Radio("Kite", "Two-One, Kite. I see your smoke. I see EVERYBODY's smoke. Forty seconds, and I'm not turning it off.", 3.4f); } break;
                case 4:
                    JobText(kiteIn ? "Get to Kite" : "Kite is coming down"); if (JobSince > 14 && waveJob < 5) { waveJob = 5; Wave(5); } if (kiteIn && Flat(me - Flat(kite.position)).magnitude < 5.5f) JobButton("helicopter", () => { RidgeClear(); JobOver(true, (el.Hp > 0 ? "The old man stands in his door with his hand up while you lift. It might be a wave. It might be to keep the dust out of his eyes." : "They put the old man on his own carpet. His grandson takes the teapot in with him, and shuts the door.") + "\n\nIn Kite nobody talks. Boone is looking at his hands. Somebody's helmet rolls from one side to the other and back.", el.Hp > 0 ? 900 : 0); }); break;
            }
            for (int i = 0; i < escorts.Count; i++) { var e = escorts[i]; if (e.B == null || e.Hp <= 0) continue; if (hot) { var w = WoundPose.On(e.B); w.Now = WoundPose.Shape.Kneel; w.Arms = WoundPose.Hands.Head; } }
        }

        // ---------- Three: the caves ----------

        void CavesTick(float dt, Vector3 me, int ground)
        {
            if (!jobLoud && ground > 0) { jobLoud = true; karsaFightAt = Time.time; AllIn(); if (jobStep == 0) passClock = 80; Side("Imani", jobStep == 0 ? "They're awake! They'll go for the people. Find them. FIND them!" : "They've seen you! Keep moving, we're coming up!", 3); StartCoroutine(OffTheMountain(me, 4)); }
            var h = escorts[0].B.transform.position;
            if (jobStep == 0)
            {
                if (jobLoud) { passClock -= dt; if (passClock <= 0) { JobOver(false, "Three shots, close together, a long way inside the rock. Then somebody turns a lamp off."); return; } } JobText(jobLoud ? "Get to them   0:" + Mathf.CeilToInt(passClock).ToString("00") : "Find which cave they're in"); if (Flat(me - h).magnitude < 26 && passSaid == 0) { passSaid = 1; NpcLine(escorts[1].B, "...", 2); SetObjective(h, "Somebody's crying in there"); }
                if (Flat(me - h).magnitude < 2.6f && HoldFor(dt, 1.6f, "scissors", null)) { foreach (var e in escorts) { WoundPose.On(e.B).Now = WoundPose.Shape.None; WoundPose.On(e.B).Arms = WoundPose.Hands.Free; } JobTo(1); var (at, _) = RoadAt(RoadFar(PassAt("bend")) + 22); SetObjective(at, "Bring them down to the road"); NpcLine(escorts[0].B, jobLoud ? "I'm a doctor. Give me a bag, give me anything." : "Shh. Shh. There's one asleep behind that rock.", 2.8f); if (jobLoud) StartCoroutine(OffTheMountain(me, 4)); }
                return;
            }
            JobText("Bring them down to the road"); for (int i = 0; i < escorts.Count; i++) Follow(escorts[i], i, dt); if (jobLoud && JobSince > 24 && waveJob < 1) { waveJob = 1; RidgeUp(objective, 4); }
            if (Flat(me - objective).magnitude < 9 && escorts.TrueForAll(e => Flat(e.B.transform.position - objective).magnitude < 16)) JobOver(true, jobLoud ? "The doctor counts them, and counts you, and starts on the first arm before the truck has moved." : "Halfway down to the road the old man starts to laugh, without any sound, and can't stop. Nobody up there has noticed yet.", jobLoud ? 0 : 1500);
        }

        // ---------- Four: something buzzing ----------

        class WarDrone { public Transform T; public float Angle, Far, High, Next, Hp = 2; public AudioSource Hum; public Vector3 V; public bool Falling; }
        readonly List<WarDrone> drones = new List<WarDrone>();
        void DroneUp(int n)
        {
            for (int i = 0; i < n; i++)
            {
                var d = new WarDrone { T = new GameObject("Their drone").transform, Angle = Random.value * 6.28f, Far = Random.Range(9f, 17f), High = Random.Range(8.5f, 15f), Next = Time.time + Random.Range(3.5f, 9f) }; d.T.SetParent(tourLoose, false); d.T.position = You.transform.position + new Vector3(Mathf.Cos(d.Angle) * 70, 34, Mathf.Sin(d.Angle) * 70); var m = WarProps.Put("drone", d.T); m.localScale = Vector3.one * 1.8f;
                for (int b = 0; b < 4; b++) { var q = WarProps.Put("blade", m); q.localPosition = new Vector3(b % 2 == 0 ? -0.21f : 0.21f, 0.05f, b < 2 ? -0.2f : 0.2f); } var eye = Shapes.Box(d.T, new Vector3(0, -0.12f, 0.2f), Vector3.one * 0.07f, Shapes.Glow(new Color(1, 0.2f, 0.12f)), "Eye"); eye.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                d.Hum = d.T.gameObject.AddComponent<AudioSource>(); d.Hum.clip = CarSound.Clip("rotor"); d.Hum.loop = true; d.Hum.pitch = Random.Range(2.5f, 2.9f); d.Hum.spatialBlend = 1; d.Hum.minDistance = 4; d.Hum.maxDistance = 70; d.Hum.volume = 0.4f; if (d.Hum.clip != null) d.Hum.Play(); drones.Add(d);
            }
        }
        void DronesGone() { foreach (var d in drones) if (d.T != null) Destroy(d.T.gameObject); drones.Clear(); }
        void DronesMove(float dt)
        {
            var me = Flat(You.transform.position); for (int i = drones.Count - 1; i >= 0; i--)
            {
                var d = drones[i]; if (d.T == null) { drones.RemoveAt(i); continue; } if (d.T.childCount > 0) foreach (Transform b in d.T.GetChild(0)) if (b.name == "blade") b.Rotate(0, 2600 * dt, 0, Space.Self);
                if (d.Falling) { d.V += Vector3.down * 11 * dt; d.T.position += d.V * dt; d.T.Rotate(260 * dt, 340 * dt, 90 * dt); if (d.T.position.y < 0.3f) { Bullets.Burst(d.T.position, Vector3.up, Vector3.down, Bullets.Kind.Metal, 3); Blow(d.T.position, 3.4f, 24, false, 0.6f); Destroy(d.T.gameObject); drones.RemoveAt(i); } continue; }
                d.Angle += dt * (0.42f + i % 3 * 0.09f); bool over = Time.time > d.Next - 1.6f; var goal = me + (over ? Vector3.zero : new Vector3(Mathf.Cos(d.Angle), 0, Mathf.Sin(d.Angle)) * d.Far) + Vector3.up * (d.High + Mathf.Sin(Time.time * 1.7f + i) * 0.5f); var was = d.T.position; d.T.position = Vector3.MoveTowards(was, goal, dt * (over ? 9.5f : 12)); var v = (d.T.position - was) / Mathf.Max(dt, 1e-3f); d.T.rotation = Quaternion.Slerp(d.T.rotation, Quaternion.Euler(v.z * 1.8f, Quaternion.LookRotation(Flat(me - was) + Vector3.forward * 1e-3f).eulerAngles.y, -v.x * 1.8f), dt * 4);
                if (Time.time > d.Next) { d.Next = Time.time + Random.Range(6.5f, 11f); if (Flat(d.T.position - me).magnitude < 12) StartCoroutine(DroneDrops(d.T.position)); }
            }
        }
        /// It lets go. You can hear the click, and you've got about as long as it takes to fall.
        IEnumerator DroneDrops(Vector3 at)
        {
            Sfx("impactPlate_light_000", 0.6f); var t = Shapes.Box(tourLoose, at, new Vector3(0.1f, 0.22f, 0.1f), Shapes.Glow(new Color(0.16f, 0.17f, 0.15f)), "It fell").transform; float v = 1; while (t != null && t.position.y > 0.2f) { v += Time.deltaTime * 9.8f; t.position += Vector3.down * v * Time.deltaTime; yield return null; }
            if (t == null) yield break; var p = t.position; Destroy(t.gameObject); if (OnJob) Blow(p, 5.2f, 48, false, 0.9f);
        }
        void DroneShot(Vector3 from, Vector3 end)
        {
            if (drones.Count == 0) return; var way = (end - from).normalized; float most = Mathf.Max((end - from).magnitude, 60); foreach (var d in drones) { if (d.Falling || d.T == null) continue; float t = Vector3.Dot(d.T.position - from, way); if (t < 0 || t > most) continue; if ((from + way * t - d.T.position).magnitude > 0.62f + t * 0.012f) continue; Bullets.Burst(d.T.position, -way, way, Bullets.Kind.Metal, 2); if (--d.Hp > 0) return; d.Falling = true; d.V = way * 3 + Random.insideUnitSphere * 2; d.Hum.pitch = 1.5f; Sfx("impactTin_medium_001", 0.8f); Haptics.Hit(0.5f); return; }
        }
        int DronesLeft => drones.FindAll(d => !d.Falling).Count;

        void DronesTick(float dt, Vector3 me, int ground)
        {
            DronesMove(dt); foreach (var e in escorts) if (jobStep < 3) { if (jobStep == 0) Follow(e, 0, dt); else { var w = WoundPose.On(e.B); w.Now = WoundPose.Shape.Kneel; w.Arms = WoundPose.Hands.Head; } }
            switch (jobStep)
            {
                case 0: JobText("Walk the road and listen"); if (JobSince > passClock && passSaid == 0) { passSaid = 1; OmenDogSoon(me); NpcLine(sami, "There. No. Yes. Do you hear it?", 3); } if (JobSince > passClock + 5) { JobTo(1); DroneUp(2); if (objBeacon != null) objBeacon.SetActive(false); karsaFightAt = Time.time; Side("Boone", "UP! Look UP! Shoot it!", 2.4f); } break;
                case 1: JobText("Shoot them down   " + DronesLeft + " left"); foreach (var a in squad) if (a.Active && Time.time > a.NextShot + 1.2f && DronesLeft > 0 && Random.value < dt * 0.8f) { var d = drones.Find(q => !q.Falling); var end = d.T.position + Random.insideUnitSphere * 1.6f; Shot(a.Pos + Vector3.up * 1.4f, end, Arms.Guns[GunKey("m4a1")], false); } if (DronesLeft == 0) { if (waveJob == 0 && JobSince > 2) { waveJob = 1; JobTo(1); DroneUp(4); Side("Imani", "More. Four. They come from over the farm. Every one of them comes from over the farm.", 3.2f); } else if (waveJob == 1 && JobSince > 2) { JobTo(2); foreach (var e in escorts) WoundPose.Off(e.B); Holders(About(PassXZ("farm"), 15), 6); jobThing = WarProps.Put("crate", tourLoose); jobThing.position = CityStand(new Vector2(PassAt("farm").x, PassAt("farm").z), 5); SetObjective(jobThing.position, "Find who's flying them"); Side("Dalton", "Somebody's holding a stick at the other end of that. The farm. Let's go and meet him.", 3.4f); } } break;
                case 2:
                    if (waveJob < 2 && Flat(me - jobThing.position).magnitude < 60) { waveJob = 2; DroneUp(2); } bool clear = ground == 0; JobText(clear ? "Break what they fly them with" : "Find who's flying them   " + ground + " left"); if (clear && Flat(me - jobThing.position).magnitude < 2.2f && HoldFor(dt, 1.8f, "hammer", null)) { foreach (var d in drones) { d.Falling = true; } Bullets.Burst(jobThing.position + Vector3.up * 0.4f, Vector3.up, Vector3.up, Bullets.Kind.Metal, 3); JobTo(3); JobOver(true, "Two headsets, a car battery, and a school notebook with every one of your walks drawn in it. The boxes have a shipping label. Somebody's peeled off half of it. The other half says CORV."); } break;
            }
        }
        void OmenDogSoon(Vector3 me) => StartCoroutine(OmenDog(me + Flat(You.transform.forward) * 14));

        // ---------- Five: the bridge ----------

        readonly List<Vector3> bridgeSpots = new List<Vector3>();
        void BridgeJobTick(float dt, Vector3 me, int ground)
        {
            var b = PassAt("bridge"); float far = RoadFar(b); var way = RoadAt(far).way; if (!jobLoud && ground > 0) { jobLoud = true; karsaFightAt = Time.time; Side("Boone", "Well, they know now.", 2); if (jobStep == 0) Wave(3); }
            switch (jobStep)
            {
                case 0:
                    if (bridgeSpots.Count == 0) for (int i = -1; i <= 1; i++) bridgeSpots.Add(b + way * i * 4.2f + new Vector3(way.z, 0, -way.x) * (i % 2 == 0 ? 1.5f : -1.5f)); JobText("Put three charges on the bridge   " + (3 - passSaid) + " left"); if (passSaid < 3) { var at = bridgeSpots[passSaid]; if (objBeacon != null && Flat(me - b).magnitude < 20) objBeacon.transform.position = objective = at; if (Flat(me - at).magnitude < 1.9f && HoldFor(dt, 1.7f, "bomb", null)) { var c = WarProps.Put("charge", tourLoose); c.SetPositionAndRotation(at + Vector3.up * 0.12f, Quaternion.Euler(-90, passSaid * 40, 0)); Sfx("impactPlate_light_000", 0.6f); passSaid++; } }
                    if (passSaid >= 3) { JobTo(1); passClock = Random.Range(9f, 16f); var back = RoadAt(far - 34).at; SetObjective(back, "Get back, and wait for them"); for (int i = 0; i < 3; i++) { var t = NewPassTruck("Stolen truck", far + 58 + i * 9f, false); t.V = 0; } Side("Imani", "I see dust. North road. Get off the bridge.", 2.8f); } break;
                case 1:
                    bool going = JobSince > passClock; int on = 0; foreach (var t in passTrucks) { if (t.Dead || t.Stopped) continue; t.V = Mathf.MoveTowards(t.V, going ? 8.4f : 0, dt * 4); PassDrive(t, dt, false); if (Mathf.Abs(t.S - far) < 9.5f) on++; if (t.S < far - 26 && !t.Stopped) { t.Stopped = true; PassUnload(t); } }
                    float away = Flat(me - b).magnitude; JobText(!going ? "Get back, and wait for them" : on > 0 ? "NOW   " + on + (on == 1 ? " truck" : " trucks") + " on the bridge" : "Wait until they're on it"); if (away > 13 && going) JobButton("bomb", BridgeGoes); else if (away <= 13 && going && passSaid < 4) { passSaid = 4; Side("Dalton", "You're too close! Get BACK from it!", 2); } if (passTrucks.TrueForAll(t => t.Stopped) && !jobEnding) { JobTo(2); Side("Dalton", "They're across! All of them! Fight!", 2.4f); } break;
                case 2: JobText(ground > 0 ? "Finish it   " + ground + " left" : "Listen"); if (ground == 0 && wavesComing == 0 && JobSince > 8) { int dead = passTrucks.FindAll(t => t.Dead).Count; if (dead == 0) JobOver(false, "Three trucks in the valley, on your side of the river. Dalton looks at the bridge, which is a perfectly good bridge."); else JobOver(true, dead == 3 ? "It goes down slowly, one end and then the other, with the headlights still on. For a while after that you can hear water." : dead + (dead == 1 ? " truck" : " trucks") + " in the river, and the rest shot to pieces on the road. " + Guide + " looks at the gap for a long time. \"My cousin built that,\" he says. \"He'll build it again.\"", dead * 700); } break;
            }
        }
        void PassUnload(PassTruck t) { t.V = 0; for (int i = 0; i < 3; i++) { var side = t.T.right * (i % 2 == 0 ? 2.4f : -2.4f) - t.T.forward * i; var f = Talon(CityStand(new Vector2(t.T.position.x + side.x, t.T.position.z + side.z), 3), i == 0, 65); f.NextShot = Time.time + Random.Range(1f, 2.4f); } karsaFightAt = Time.time; }
        void BridgeGoes()
        {
            if (jobStep != 1) return; JobTo(2); var b = PassAt("bridge"); float far = RoadFar(b); foreach (var at in bridgeSpots) Blow(at, 8, 260, false, 2); WarLight.Flash(b + Vector3.up * 3, 60, 40, 0.35f); foreach (var f in foes) if (f.Active && Flat(f.Pos - b).magnitude < 9) HitFoe(f, 500, f.Pos + Vector3.up);
            foreach (var t in passTrucks) { if (Mathf.Abs(t.S - far) < 9.5f && !t.Stopped) { t.Dead = true; StartCoroutine(TruckFalls(t)); } else if (!t.Stopped) { t.Stopped = true; PassUnload(t); } } PutBridge(true); PassSmoke(b + Vector3.up); int dead = passTrucks.FindAll(t => t.Dead).Count; Side("Boone", dead >= 2 ? "OHHH! Did you SEE that?" : dead == 1 ? "Got one! Two more on the road!" : "Too early! They stopped!", 2.6f); Haptics.Hit(1);
        }
        IEnumerator TruckFalls(PassTruck t)
        {
            float v = 4, y = t.T.position.y, low = -1.5f, side = Random.value < 0.5f ? 1 : -1; var from = t.T.rotation; Flames.Burn(t.T.position + Vector3.up * 1.4f, 1.2f, 60, false, t.T); for (float s = 0; t.T != null && s < 3; s += Time.deltaTime) { v -= 13 * Time.deltaTime; y = Mathf.Max(low, y + v * Time.deltaTime); var p = t.T.position; p.y = y; t.T.position = p; t.T.rotation = from * Quaternion.Euler(Mathf.Min(s * 24, 21), 0, side * Mathf.Min(s * 60, 48)); yield return null; }
        }

        // ---------- Six: Kite is down ----------

        void KiteSetUp()
        {
            PutWreck(true); PassStart(RoadFar(PassAt("north")) - 6, false); var c = PassAt("crash"); var o = CT(0, 0); for (int i = 0; i < 2; i++) { var e = NewEscort(i == 0 ? "Marlow" : "Tess", i == 0 ? "Casual2_Male" : "Casual3_Female", i * 2, 1 + i * 3, 111, 111, c.x - o.x - 5.4f + i * 2.2f, c.z - o.z - 5.2f); ArmyKit.Hat(e.B, ArmyKit.Helmet); Vests.Wear(e.B, 2, CamoHex); var w = WoundPose.On(e.B); w.Now = i == 0 ? WoundPose.Shape.Sit : WoundPose.Shape.Knee; w.Arms = i == 0 ? WoundPose.Hands.Clutch : WoundPose.Hands.Brace; e.B.transform.rotation = Quaternion.Euler(0, 200, 0); escorts.Add(e); }
            passClock = 115; SetObjective(escorts[0].B.transform.position, "Get to the helicopter first"); Side("Dalton", "Kite Two went in behind that ridge. Two alive on the radio. Everybody in this valley saw the smoke. RUN.", 4);
        }

        void KiteDownTick(float dt, Vector3 me, int ground)
        {
            var p = escorts[0]; var at = p.B.transform.position; if (jobStep > 0 && jobStep < 3 && p != leaner) p.Hp -= dt * 0.42f; if (p.Hp <= 0) { WoundPose.Off(p.B); p.B.Play("death", true); JobOver(false, "Tess is still holding his hand when Kite lands. She holds it all the way back. Nobody tells her she can let go."); return; }
            switch (jobStep)
            {
                case 0:
                    passClock -= dt; JobText("Get to the helicopter first   " + Mathf.FloorToInt(passClock / 60) + ":" + (Mathf.FloorToInt(passClock) % 60).ToString("00")); if (passClock < 0) { JobOver(false, "You hear them before you see them, laughing, taking pictures of each other with the tail. There's nobody else there any more."); return; }
                    if (passClock < 70 && waveJob == 0) { waveJob = 1; StartCoroutine(OffTheMountain(PassAt("crash"), 3, 26, 60)); } if (Flat(me - at).magnitude < 7) { JobTo(1); passClock = 140; waveJob = 0; NpcLine(escorts[1].B, "Took you long enough! He's bad. He's really bad.", 3); RidgeUp(PassAt("crash"), 4); SetObjective(at, "Hold until Kite gets here"); } break;
                case 1:
                    passClock -= dt; JobText("Hold on   " + Mathf.CeilToInt(passClock) + " s   the pilot " + Mathf.CeilToInt(p.Hp) + "%"); float t = 140 - passClock; float[] when = { 4, 34, 70, 104 }; if (waveJob < when.Length && t > when[waveJob]) { StartCoroutine(OffTheMountain(PassAt("crash"), 4 + waveJob, 30, 80)); if (waveJob == 2) RidgeUp(PassAt("crash"), 3); Side(new[] { "Imani", "Boone", "Dalton", "Vance" }[waveJob], new[] { "They're coming over the lip of the bowl!", "I've got half a belt left! HALF!", "Use their gun! It's still on the door!", "Come ON, Kite. Come on, come on, come on." }[waveJob], 2.8f); waveJob++; }
                    if (Flat(me - at).magnitude < 2.2f && p.Hp < 97) { if (scoreHeld || jobHeld) p.Hp = Mathf.Min(100, p.Hp + dt * 1.2f); if (HoldFor(dt, 2.6f, "red-heart", null)) p.Hp = Mathf.Min(100, p.Hp + 14); }
                    if (passClock <= 0) { JobTo(2); StartCoroutine(KiteLands(PassAt("bowl"), 30)); RidgeGo(); Radio("Kite", "I see my sister down there. Coming in next to her. Bring me my people.", 3.4f); } break;
                case 2:
                    if (leaner == null) { JobText("Get the pilot on his feet   " + Mathf.CeilToInt(p.Hp) + "%"); if (Flat(me - at).magnitude < 2.4f && HoldFor(dt, 1.1f, "handshake", null)) { LeanOn(p); SetObjective(PassAt("bowl"), "Carry him to Kite"); StartCoroutine(OffTheMountain(me, 4, 34, 80)); } }
                    else { JobText(kiteIn ? "Carry him to Kite" : "Kite is coming down"); if (kiteIn && Flat(me - PassAt("bowl")).magnitude < 5.5f) JobButton("helicopter", () => { SetDown(); JobTo(3); JobOver(true, "Marlow lies on the floor with his head on somebody's boot. He's looking out of the door at the other one, on her side, smoking, getting smaller.\n\n\"She was a good ship,\" he says. Nobody says anything all the way back." + (squad.Exists(a => a.Dead) ? "\n\nThere's an empty bunk in the tent tonight. Somebody has folded the blanket." : ""), Mathf.RoundToInt(p.Hp) * 12); }); } Follow(escorts[1], 1, dt, false); break;
            }
        }

        // ---------- Seven: the long walk ----------

        int walkWho = -1; bool walkDay; Vector3 walkHide; float walkFar; static readonly string[] WalkStops = { "cave3", "well", "cave4", "south" };
        void WalkSetUp()
        {
            var go = HandsOut; string name = Guide, model = "Casual2_Male"; int skin = 3, hair = 2; walkWho = -1; if (go.Count > 0) { var h = go[Random.Range(0, go.Count)]; walkWho = h.who; var f = SquadFaces[h.who]; name = f.Name; model = f.Model; skin = f.Skin; hair = f.Hair; } var b = PassXZ("bowl"); JobStart(b.x, b.y, 230); PutWreck(false); var e = NewEscort(name, model, skin, hair, 111, 111, b.x + 1.4f, b.y - 1.2f); Vests.Wear(e.B, 2, CamoHex); escorts.Add(e); leanBlood = 0.8f; leanSaid = Time.time + 14; leanName = name; walkDay = false; walkFar = 0; LeanOn(e);
            for (int i = 0; i < callsLeft.Length; i++) callsLeft[i] = 0; WalkPatrol(0); SetObjective(PassAt("mouth3"), "Get " + name + " under cover before it's light"); Hud.Say("No radio. No Kite. Nobody knows you're alive.", Hud.Gold, 4);
        }
        /// Two or three pairs with nothing better to do, between here and the next place.
        void WalkPatrol(int leg)
        {
            foreach (var f in foes.ToArray()) if (f.Active && f.Calm && !SeenByYou(f.Pos)) { Remove(f); foes.Remove(f); } var to = PassAt(leg == 0 ? "mouth3" : leg == 1 ? "well" : leg == 2 ? "mouth4" : "south"); var from = Flat(You.transform.position); for (int i = 0; i < 3; i++) { var p = Vector3.Lerp(from, to, 0.38f + i * 0.22f); var o = CT(0, 0); Guards(About(new Vector2(p.x - o.x, p.z - o.z), 13), 2); }
        }

        void WalkTick(float dt, Vector3 me, int ground)
        {
            var e = escorts[0]; if (ground > 0 && !jobLoud) { jobLoud = true; karsaFightAt = Time.time; NpcLine(e.B, "They've seen us. Put me down. Put me DOWN and shoot!", 2.6f); if (leaner != null) SetDown(); StartCoroutine(OffTheMountain(me, 3, 40, 88)); } if (jobLoud && ground == 0 && wavesComing == 0) jobLoud = false;
            if (!walkDay && jobStep < 9) leanBlood -= dt / (leaner == null ? 420 : You.Moving && You.Run ? 210 : 330); if (leanBlood <= 0) { WalkLoses(e); return; }
            if (Time.time > leanSaid && !jobLoud && leaner != null) { leanSaid = Time.time + Random.Range(17f, 30f); NpcLine(e.B, leanBlood < 0.35f ? new[] { "Leave me by that rock. I mean it.", "Is it morning? It feels like morning.", "I can't... give me a second. One second." }[Random.Range(0, 3)] : new[] { "Left foot. Right foot. Who invented this?", "Talk to me about something. Anything. Not this.", "You smell terrible. I'm just telling you.", "If we get home I'm never walking anywhere again.", "Lights. Over there. Down, down." }[Random.Range(0, 5)], 3); }
            if (walkDay) { WalkHides(dt, me, e, ground); return; } string next = WalkStops[Mathf.Min(jobStep, 3)]; var goal = PassAt(next); float d = Flat(me - goal).magnitude; JobText((jobLoud ? "Fight, then get " + leanName + " up" : new[] { "Under cover before it's light", "Down to the village well", "The cave at the bend", "The roadblock" }[Mathf.Min(jobStep, 3)]) + "   " + leanName + " " + Mathf.CeilToInt(leanBlood * 100) + "%");
            float away = Flat(me - e.B.transform.position).magnitude; if (leaner == null) { if (away < 2.4f) { if (leanBlood < 0.6f && passSaid < jobStep + 1) { if (HoldFor(dt, 2.4f, "red-heart", null)) { passSaid = jobStep + 1; leanBlood = Mathf.Min(1, leanBlood + 0.3f); NpcLine(e.B, "Ow. OW. Okay. That's better. That's worse. That's better.", 2.6f); } } else if (HoldFor(dt, 0.8f, "handshake", null)) LeanOn(e); } return; }
            if (jobLoud) JobButton("handgun", SetDown); if (d > (jobStep == 3 ? 9 : 3.2f)) return;
            switch (jobStep)
            {
                case 0: StartCoroutine(WalkDayBreaks()); jobStep = 1; break;
                case 1: if (HoldFor(dt, 2, "droplet", null)) { leanBlood = Mathf.Min(1, leanBlood + 0.28f); NpcLine(e.B, "Best thing I ever drank. Don't tell the coffee.", 2.6f); jobStep = 2; WalkPatrol(2); SetObjective(PassAt("mouth4"), "The cave at the bend"); } break;
                case 2: if (HoldFor(dt, 2, "red-heart", null)) { leanBlood = Mathf.Min(1, leanBlood + 0.3f); NpcLine(e.B, "If I don't get there. My sister. Tell her something nice. Make it up.", 3.4f); jobStep = 3; WalkPatrol(3); SetObjective(PassAt("south"), "The roadblock"); } break;
                case 3: if (JobSince > 5) { SetDown(); if (walkWho >= 0 && HandOf(walkWho) is SquadHand h) { Trusts(h, 25); h.back = Save.tourDay + TourJobs[JobWalk].Days + Random.Range(4, 8); } JobTo(9); JobOver(true, "\"HALT! Who's there?\" You haven't got a word for it. You just stand in the light with " + leanName + " hanging off you until somebody drops a cup.\n\nTwo nights. They'd taken your names off the board already. Someone's writing them back on.", Mathf.RoundToInt(leanBlood * 10) * 100); } break;
            }
        }

        IEnumerator WalkDayBreaks()
        {
            contractBusy = true; yield return Curtain(1, 1); if (!OnJob || tourJob != JobWalk) { contractBusy = false; yield break; } SetDown(); foreach (var f in foes.ToArray()) if (f.Active) { Remove(f); foes.Remove(f); } TourLight(false); var at = PassAt("cave3"); var o = CT(0, 0); You.Place(CityStandAt(at.x - o.x, at.z - o.z, 3), 0); var look = Quaternion.LookRotation(Flat(PassAt("mouth3") - at)).eulerAngles.y; DeployCamera(look); Rig.ShoulderFrom(look); walkHide = You.transform.position; var e = escorts[0]; e.B.transform.position = CityStandAt(at.x - o.x + 1.6f, at.z - o.z - 0.6f, 2); WoundPose.On(e.B).Now = WoundPose.Shape.Sit;
            // Men looking for you, going past the mouth from one side to the other.
            var mouth = PassAt("mouth3"); var out_ = Flat(mouth - at).normalized; var across = new Vector3(out_.z, 0, -out_.x); for (int i = 0; i < 4; i++) { var p = CityStand(new Vector2(mouth.x, mouth.z) + new Vector2(out_.x, out_.z) * (11 + i % 2 * 3) + new Vector2(across.x, across.z) * (13 + i * 2.6f), 6); var f = Talon(p, true, 65); MakeCalm(f, mouth); f.Story = true; f.Round = CityStand(new Vector2(mouth.x, mouth.z) + new Vector2(out_.x, out_.z) * (11 + i % 2 * 3) - new Vector2(across.x, across.z) * (15 - i * 2), 6); f.RoundAt = Time.time + 9999; }
            passClock = 34; walkDay = true; crouched = true; if (objBeacon != null) objBeacon.SetActive(false); JobText("Don't move until dark"); yield return null; yield return null; yield return Curtain(0, 1.2f); contractBusy = false; NpcLine(e.B, "Boots. Outside. Don't breathe.", 2.8f);
        }

        void WalkHides(float dt, Vector3 me, Escort e, int ground)
        {
            JobText(jobLoud ? "They've found you" : "Don't move until dark"); if (!jobLoud) passClock -= dt; if (Flat(me - walkHide).magnitude > 7 && !jobLoud) foreach (var f in foes.ToArray()) if (f.Active && f.Calm && Flat(f.Pos - me).magnitude < 30) { Alert(f); break; }
            if (passClock > 0 || jobLoud || contractBusy) return; walkDay = false; StartCoroutine(WalkNightFalls());
        }
        IEnumerator WalkNightFalls() { contractBusy = true; yield return Curtain(1, 1); if (!OnJob || tourJob != JobWalk) { contractBusy = false; yield break; } foreach (var f in foes.ToArray()) if (f.Active) { Remove(f); foes.Remove(f); } TourLight(true, PassFires(JobWalk)); leanBlood = Mathf.Min(1, leanBlood + 0.1f); WalkPatrol(1); SetObjective(PassAt("well"), "Down to the village well"); yield return null; yield return null; yield return Curtain(0, 1.2f); contractBusy = false; NpcLine(escorts[0].B, "Dark. Okay. Help me up. There's water in the village.", 3); }

        void WalkLoses(Escort e)
        {
            if (leaner != null) SetDown(); WoundPose.Off(e.B); e.B.Play("death", true); jobStep = 9; if (walkWho >= 0 && HandOf(walkWho) is SquadHand h) { h.lost = true; h.back = Save.tourDay; foreach (var o in OnPayroll) Trusts(o, -5); }
            JobOver(false, leanName + " stopped talking a while ago. You keep telling the story anyway, the one about the dog, right to the end.\n\nThen you pile stones, with your hands, until it's light. You come down to the roadblock by yourself.");
        }

        // ---------- Eight: the man who buys roads ----------

        static readonly string[] VargaTalk = { "Varga: You came up my road. I bought it in the spring. I'd like you to say it's a nice road.", "Varga: Everybody thinks I'm the Column. I pay the Column. I pay the ones who shoot at the Column. It's a business.", "Varga: You want to know who I sell to. You've been wearing their boots. Harrow buys them from Corvus. Everything's from Corvus.", "Varga: They want this whole pass empty by summer. They'll do it with bombs or with you. You're cheaper." };
        void VargaTick(float dt, Vector3 me, int ground)
        {
            var v = escorts[0]; var p = v.B.transform.position; if (ground > 0 && !jobLoud) { jobLoud = true; lakeNoGun = false; AllIn(); karsaFightAt = Time.time; if (jobStep < 3) JobTo(3); foreach (var f in foes.ToArray()) if (f.Active && f.Calm) Alert(f); Side("Dalton", "That's shooting! We're coming in!", 2.4f); }
            switch (jobStep)
            {
                case 0: JobText("Go and sit down with him"); if (Flat(me - p).magnitude < 3) { JobTo(1); passSaid = 0; if (objBeacon != null) objBeacon.SetActive(false); } break;
                case 1: JobText("Listen"); if (JobSince > 0.5f + passSaid * 5.2f && passSaid < VargaTalk.Length) { string s = VargaTalk[passSaid++]; Hud.Say(s, Hud.Gold, 5); Voice.Say(s.Substring(7), false, 2, 0.85f); } if (JobSince > 1 + VargaTalk.Length * 5.2f) { JobTo(2); VargaAsks(); } break;
                case 3:
                    if (waveJob < 1 && JobSince > 8) { waveJob = 1; RidgeUp(PassAt("farm"), 4); Wave(4); } if (saidJob < 100) { WoundPose.On(v.B).Now = WoundPose.Shape.Kneel; WoundPose.On(v.B).Arms = WoundPose.Hands.Head; JobText("Tie his hands"); if (Flat(me - p).magnitude < 2.4f && HoldFor(dt, 1.4f, "handshake", null)) { saidJob = 100; WoundPose.On(v.B).Now = WoundPose.Shape.None; WoundPose.On(v.B).Arms = WoundPose.Hands.Free; Save.passEnd = 1; NpcLine(v.B, "You're making a mistake. I'll sell it back to you later.", 3); SetObjective(RoadAt(RoadFar(PassAt("farm")) - 32).at, "Walk him down to the truck"); Wave(5); } break; }
                    JobText("Walk him down to the truck"); Follow(v, 0, dt, false); if (Flat(me - objective).magnitude < 8 && Flat(p - objective).magnitude < 14) JobOver(true, "He sits very straight in the back of the truck, like somebody waiting for a better one. He's still smiling when the door closes."); break;
            }
        }

        void VargaAsks() => Hud.OpenDial("The man who buys roads", new List<RadialDial.Item>
        {
            new RadialDial.Item { Label = "Bring him in", Icon = "shield", Tag = "+$15,000", Sub = "Six men, a hillside full of others, and he walks slowly", Pick = () => { JobTo(3); saidJob = 0; jobLoud = true; lakeNoGun = false; AllIn(); karsaFightAt = Time.time; foreach (var f in foes.ToArray()) if (f.Active && f.Calm) Alert(f); Side("Dalton", "Two-One, all of you, UP. Go, go, go!", 2.4f); } },
            new RadialDial.Item { Label = "Take the card", Icon = "credit-card", Tag = "$40,000", Sub = "Corvus pays now, and you never came up here. Your people will hear about it", Pick = () => { Save.passEnd = 2; Earn(40000, "Corvus Holdings"); foreach (var h in OnPayroll) Trusts(h, -15); JobOver(true, "It's a plain gray card with a bird on it and no name. The bank says yes to it before you've finished the number. On the way down " + Guide + " walks ahead of you, and doesn't look round.", -TourJobs[JobVarga].Bonus); } },
            new RadialDial.Item { Label = "Let the valley decide", Icon = "balance-scale", Enabled = Save.tourSami > 0 || TourDid(JobElder), Sub = "It's their road. " + Guide + " knows who to ask", Pick = () => { Save.passEnd = 3; JobOver(true, Guide + " says six words in the doorway. Varga's own men look at each other, and then, one at a time, they put their rifles down against the wall and go home. They're from here.\n\nOld men come up from the village with a rope and a teapot. \"You can go now,\" " + Guide + " says. \"Thank you. Now you can go.\""); } },
        }, new RadialDial.Options { Icon = "world-map", MustPick = true, Text = "He pushes a card across the table with one finger. There's a bird on it.\n\n\"They know your name. They like you. They're going to need somebody who knows this pass.\"" });

        void MonthTwoOver()
        {
            bool first = !Save.passMonth; Save.passMonth = true; int bonus = Save.passEnd == 1 ? 15000 : Save.passEnd == 3 ? 9000 : 0; if (first && bonus > 0) Earn(bonus, "Harrow Group, end of month"); if (!Shooting) Save.Write();
            string end = Save.passEnd == 1 ? "Varga lands in a country with lawyers. By the end of the week the papers have a different name in them, and the name isn't Corvus." : Save.passEnd == 2 ? "The money's real. You've checked it twice. Gray trucks with a bird on the door have started using the pass at night, and Dalton has started counting them out loud when you're in the room." : "They've put a gate on the road, with a boy on it. He's about nine. He lets you through for free. He writes down the gray trucks.";
            Hud.OpenDial("Month two", new List<RadialDial.Item> { new RadialDial.Item { Label = "Fly home", Icon = "airplane", Pick = LeaveKarsa }, new RadialDial.Item { Label = "Stay on", Icon = "tent", Sub = "Month three. Double again, and the sea", Pick = () => { MonthThree(); StartCoroutine(BackToPost("fire")); } } }, new RadialDial.Options { Icon = "snow-capped-mountain", MustPick = true, Text = end + "\n\nSomebody at Harrow has pinned a picture of a harbor next to the map. Cranes, tanks, a refinery burning at one end. Nobody will say who put it there." + (first && bonus > 0 ? "\n\nHarrow adds $" + bonus.ToString("N0") + " for the month." : "") });
        }
    }
}
