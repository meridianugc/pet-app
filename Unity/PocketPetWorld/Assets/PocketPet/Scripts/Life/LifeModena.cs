using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    public partial class Modena
    {
        /// What rides the line: 0 the tub, 1 with its engine in, 2 bare metal on, 3 red, 4 red and finished, 5 yellow, 6 yellow and finished. 7 and 8: a robot's two arm pieces, each standing on its joint.
        public static Transform[] Pieces;
        void LineParts()
        {
            var hold = new GameObject("Line parts").transform; hold.SetParent(L.Root, false); hold.gameObject.SetActive(false); Pieces = new Transform[9]; int[] parts = { 1, 3, 7, 7, 31, 7, 31 }; var bare = M("#AEB4BA", 0.6f);
            for (int i = 0; i < 7; i++) { var k = new Kit(); Berlinetta(k, Vector3.zero, 0, parts[i], i < 3 ? bare : i < 5 ? redV : yellowV, glass, dark, steel, warm, redV); foreach (float z in new[] { -1.5f, 1.5f }) k.Box(yellowV, new Vector3(0, 0.02f, z), new Vector3(1.5f, 0.3f, 0.3f), 0, 1, true, true); Pieces[i] = k.Build(hold, "Stage " + i).transform; }
            { var k = new Kit(); k.Tube(yellowV, Vector3.zero, new Vector3(0, 1.5f, 0), 0.24f, 10, true, 0.17f); k.Tube(dark, new Vector3(-0.3f, 0, 0), new Vector3(0.3f, 0, 0), 0.3f, 12); k.Tube(dark, new Vector3(-0.26f, 1.5f, 0), new Vector3(0.26f, 1.5f, 0), 0.22f, 12); Pieces[7] = k.Build(hold, "Arm").transform; }
            { var k = new Kit(); k.Tube(yellowV, Vector3.zero, new Vector3(0, 0, 1.3f), 0.17f, 10, true, 0.1f); k.Tube(dark, new Vector3(0, 0, 1.3f), new Vector3(0, 0, 1.62f), 0.07f, 8); k.Tube(dark, new Vector3(0, 0.22f, -0.2f), new Vector3(0, 0.16f, 1.1f), 0.035f, 6); Pieces[8] = k.Build(hold, "Hand").transform; }
        }
    }

    /// Officine Valente at work: the line creeps, the robots weld, the finished ones stand in the glass hall with the keys in them. Drive one round the
    /// test track first, against the factory's own clock, or race the people who already have one.
    public partial class Life
    {
        static readonly LapPlace lapModena = new LapPlace
        {
            Land = "modena", Title = "Trofeo Valente", Act = "Race today  ·  $2,500", Shut = "They race here from 3 in the afternoon till 10", Won = "You won in front of the factory!", Car = "F40", Paint = "#C8101A", Where = "Modena", Start = new Vector3(Modena.OX + Modena.LineX, 0, Modena.OZ + Modena.LineZ), Desk = new Vector3(14, 0, 17), Yaw = -90, DeskFace = 0, Laps = 2, Fee = 2500, From = 15, To = 22, Prize = new[] { 60000, 24000, 9000 }, Round = ModenaRound,
            Field = new[] { ("Ginevra", "#FFD23F", "Huracan EVO", "#8CC63F", 1f), ("Il Dottore", "#FF4B3A", "F40", "#F2C41E", 0.985f), ("Tazio", "#4F8BFF", "Countach LP5000 QV", "#F1F0EC", 0.965f), ("Ermes", "#8CF08C", "Testarossa", "#C4101A", 0.94f), ("Nonna Pina", "#FFFFFF", "300 SL Gullwing", "#B9BEC4", 0.91f) }
        };
        /// The same lap alone: no fee, no others, only the clock (gold, silver, bronze).
        static readonly LapPlace lapCollaudo = new LapPlace
        {
            Land = "modena", Title = "Test drive", Act = "", Shut = "", Won = "", Car = "F40", Paint = "#C8101A", Where = "Modena", Start = lapModena.Start, Desk = lapModena.Desk, Yaw = -90, Laps = 1, Fee = 0, From = 0, To = 24, Prize = new int[0], Round = ModenaRound, Solo = true, Says = new[] { "Gold. The stopwatch man takes off his hat.", "Silver. He nods, once.", "Bronze. He shrugs in a friendly way.", "He's seen faster. Go again." }, Field = new (string, string, string, string, float)[0]
        };
        static IEnumerable<Vector3> ModenaRound() { var p = Modena.Ring.P; for (int i = 1; i < p.Count - 1; i++) yield return new Vector3(p[i].x, 0, p[i].y); }
        static readonly (string model, string paint, string say)[] valenteCars = { ("F40", "#C8101A", "No carpet, no radio, a string to open the door. It's perfect."), ("Testarossa", "#C4101A", "Wide as a bed, loud as a wedding."), ("Countach LP5000 QV", "#F1F0EC", "You don't get in. You lower yourself, like into a bath."), ("Huracan EVO", "#8CC63F", "It starts like somebody's been insulted."), ("LaFerrari", "#C4101A", "They only let you buy one if they like you. They like you."), ("Huayra", "#8A9099", "Every screw has a name on it. There are fourteen hundred screws.") };

        bool lapKeep; float lapPar; readonly Car[] valente = new Car[6]; float valenteNext; Transform lineRoot; readonly List<(Transform root, GameObject[] stage)> lineCars = new List<(Transform, GameObject[])>(); readonly List<(Transform turn, Transform low, Transform hand, GameObject spark)> lineArms = new List<(Transform, Transform, Transform, GameObject)>();
        bool LapSolo => lapOf.Solo; float LapRecord { get => lapOf.Open ? Save.rallyBest : Save.modenaBest; set { if (lapOf.Open) Save.rallyBest = value; else Save.modenaBest = value; } } int LapSoloDay { get => lapOf.Open ? Save.rallyDay : Save.modenaDay; set { if (lapOf.Open) Save.rallyDay = value; else Save.modenaDay = value; } } int LapTook { get => lapOf.Open ? Save.rallyMedal : Save.modenaMedal; set { if (lapOf.Open) Save.rallyMedal = value; else Save.modenaMedal = value; } } int ValentePrice(int i) { int m = ValenteModel(i); return m < 0 ? 0 : Mathf.RoundToInt(Car.Lineup[m].Price * (FarHome("biz-valente") > 0 ? 0.7f : 1)); } static int ValenteModel(int i) => Array.FindIndex(Car.Lineup, c => c.Name == valenteCars[i].model);

        void ModenaTick()
        {
            var land = Abroad.Here; bool here = land != null && land.Id == "modena" && land.Built && land.Root != null && Modena.Pieces != null; var me = InCar ? MePos : You.transform.position; if (!LapOn) lapKeep = false;
            float line = here ? Flat(me - Modena.V3(Mathf.Clamp(me.x - Modena.OX, Modena.LineX0, Modena.LineX1), 0, Modena.LineZ0)).magnitude : 9999; if (line > 190) { if (lineRoot != null) { Destroy(lineRoot.gameObject); lineRoot = null; } lineCars.Clear(); lineArms.Clear(); } else ModenaLine(land, line);
            float hall = here ? Flat(me - Modena.V3(86, 0, -172)).magnitude : 9999; if (hall > 170) { for (int i = 0; i < 6; i++) ValenteGone(i); return; }
            if (hall > 130 || Time.time < valenteNext || LapOn) return; valenteNext = Time.time + 0.5f; for (int i = 0; i < 6; i++) if (valente[i] == null) { ValenteShow(land, i); return; }
        }
        void ValenteGone(int i) { var c = valente[i]; if (ReferenceEquals(c, null)) return; valente[i] = null; Car.All.Remove(c); if (c != null) Destroy(c.gameObject); }

        void ValenteShow(Abroad.Land land, int i)
        {
            int m = ValenteModel(i); if (m < 0) { valenteNext = Time.time + 1e6f; return; } var (x, z) = Modena.Ready[i]; var spec = Car.Lineup[m].Copy(); spec.Paint = valenteCars[i].paint; var c = Car.Spawn(transform, spec, Modena.V3(x, 0.07f, z), i < 3 ? 20 : -20); if (BlenderCar.Is(spec.Kit)) BlenderCar.ApplyKit(c, new int[10], null); c.Player = false; c.Running = false; c.Stop(); valente[i] = c;
            var t = c.gameObject.AddComponent<Thing>(); t.Id = "valente" + i; t.Title = CarName(m); t.Stand = c.DriverDoor; t.Face = c.transform.eulerAngles.y + 90; int price = ValentePrice(i);
            t.Add(new Act { Name = "Take it round the track", Minutes = 0, Line = valenteCars[i].say, Blocked = s => LapOn ? "You're in one" : null, OnDone = l => l.ValenteTest(i) });
            t.Add(new Act { Name = "Take it home · $" + price.ToString("N0"), Minutes = 5, Line = "They hand you the key with both hands.", Blocked = s => CanBuy(s, ValentePrice(i)) ? null : ShortBy(s, ValentePrice(i)), OnDone = l => l.ValenteBuy(i) });
            t.Add(new Act { Name = "Walk round it slowly", Minutes = 10, Main = Need.Fun, Gain = 30, Anim = "idle", Line = valenteCars[i].say });
        }
        void ValenteBuy(int i)
        {
            int m = ValenteModel(i), price = ValentePrice(i); if (m < 0 || !CanBuy(Save, price)) return; Spend(price, Car.Lineup[m].Name + " from the factory"); Save.fleet.Add(new OwnedCar { model = m, paint = valenteCars[i].paint, parts = new int[PerfParts.Length], kit = new int[10] }); RefreshFleet(); Sfx("jingle_skill", 0.8f); Burst(Modena.V3(Modena.Ready[i].x, 1.4f, Modena.Ready[i].z), Hud.Gold); Haptics.Hit(0.5f); Toast("Yours. It's on a transporter to your garage at home, under a cover. They all came out to wave."); Save[Need.Fun] += 30; if (!Shooting) Save.Write();
        }
        void ValenteTest(int i) { if (LapOn || ValenteModel(i) < 0) return; LapClear(); lapCollaudo.Car = valenteCars[i].model; lapCollaudo.Paint = valenteCars[i].paint; lapOf = lapCollaudo; lapKeep = true; LapGo(); if (!LapOn) { lapKeep = false; return; } lapPar = LapPar(lapLine, MyCar.Spec); Toast("Gold is " + LapText(lapPar * 1.06f) + ". The man with the stopwatch has never given one to a tourist."); }

        /// What a good driver would need for the lap in that car: as fast as each bend allows, braking in time, pulling as hard as it can.
        static float LapPar(RaceLine line, Car.Model car, float grip = 1)
        {
            int n = line.Bend.Count; var v = new float[n]; float top = car.TopSpeed, pull = car.Accel; for (int i = n - 1; i >= 0; i--) { v[i] = Mathf.Min(top, Mathf.Sqrt(9.5f * grip * line.Bend[i])); if (i < n - 1) v[i] = Mathf.Min(v[i], Mathf.Sqrt(v[i + 1] * v[i + 1] + 18 * (0.5f + grip / 2) * RaceLine.Gap)); }
            float now = 0, t = 0; for (int i = 0; i < n && i * RaceLine.Gap < line.Length - LapRunOut; i++) { float a = pull * Mathf.Clamp01(1 - now / (top * 1.02f)); now = Mathf.Min(v[i], Mathf.Sqrt(now * now + 2 * Mathf.Max(a, 0.2f) * RaceLine.Gap)); t += RaceLine.Gap / Mathf.Max(now, 2); } return t;
        }
        /// 3 gold, 2 silver, 1 bronze, 0 nothing.
        int LapMedal(float t) => t <= lapPar * 1.06f ? 3 : t <= lapPar * 1.16f ? 2 : t <= lapPar * 1.3f ? 1 : 0;
        string LapSoloText() { int m = LapMedal(lapT); float next = lapPar * (m == 3 ? 1.06f : m == 2 ? 1.16f : 1.3f); return LapText(lapT) + "   ·   " + (m == 3 ? "gold till " : m == 2 ? "silver till " : m == 1 ? "bronze till " : "over ") + LapText(next); }
        void LapSoloDone(string why)
        {
            lapPhase = LapPhase.After; float t = lapT; lapT = 0; if (nightWay != null) nightWay.enabled = false; int m = why == null ? LapMedal(t) : 0; bool best = why == null && (LapRecord <= 0 || t < LapRecord); if (best) LapRecord = t; if (LapSoloDay != Save.day) { LapSoloDay = Save.day; LapTook = 0; }
            lapBig.text = why != null ? "OUT" : LapText(t); lapBig.color = m == 3 ? Hud.Gold : m == 2 ? new Color(0.82f, 0.86f, 0.9f) : m == 1 ? new Color(0.85f, 0.55f, 0.3f) : why != null ? Hud.Coral : Color.white; lapMsg.color = Color.white; lapMsg.text = why ?? (m > 0 ? lapOf.Says[3 - m] : best ? "Your best so far." : lapOf.Says[3]);
            Sfx(m > 0 ? "jingle_skill" : "ui_error_004", 0.7f); Haptics.Hit(m > 0 ? 0.6f : 0.3f); GainXp(Skill.Driving, 12 + m * 14); Save[Need.Fun] += 8 + m * 6; var pay = new[] { 0, 800, 2500, 6000 }; if (m > LapTook) { Earn(pay[m] - pay[LapTook], lapOf.Open ? "Rally stage" : "Test driver's bonus"); LapTook = m; Burst(MyCar.transform.position + Vector3.up * 1.6f, Hud.Gold); } if (!Shooting) Save.Write();
        }

        void ModenaLine(Abroad.Land land, float far)
        {
            const float gap = 18.4f; const int cars = 10; const float length = Modena.LineX1 - Modena.LineX0;
            if (lineRoot == null)
            {
                lineRoot = new GameObject("Assembly line").transform; lineRoot.SetParent(land.Root, false); lineCars.Clear(); lineArms.Clear(); return;
            }
            // One car or robot a frame, so walking up to the hall never costs a stutter.
            if (lineCars.Count < cars) { int n = lineCars.Count; var r = new GameObject("On the line").transform; r.SetParent(lineRoot, false); r.rotation = Quaternion.Euler(0, 90, 0); var s = new GameObject[5]; for (int i = 0; i < 5; i++) { s[i] = Instantiate(Modena.Pieces[i < 3 || n % 3 > 0 ? i : i + 2].gameObject, r); s[i].transform.localPosition = Vector3.zero; s[i].SetActive(false); } lineCars.Add((r, s)); }
            else if (lineArms.Count < Modena.Robots.Length)
            {
                var q = Modena.Robots[lineArms.Count]; var turn = new GameObject("Robot").transform; turn.SetParent(lineRoot, false); turn.position = Modena.V3(q.x, 0.8f, Modena.LineZ0 + q.y * 3.3f); var low = Instantiate(Modena.Pieces[7].gameObject, turn).transform; low.localPosition = Vector3.zero; var hand = Instantiate(Modena.Pieces[8].gameObject, low).transform; hand.localPosition = Vector3.up * 1.5f;
                var spark = Shapes.Box(hand, Vector3.forward * 1.66f, Vector3.one * 0.13f, Shapes.Glow(new Color(0.75f, 0.9f, 1)), "Spark"); spark.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; spark.SetActive(false); lineArms.Add((turn, low, hand, spark));
            }
            float now = Time.time; for (int i = 0; i < lineCars.Count; i++)
            {
                float x = Modena.LineX0 + 2.6f + Mathf.Repeat(now * 0.35f + i * gap, length - 5.2f); var (r, s) = lineCars[i]; r.position = Modena.V3(x, Modena.Deck2 + 0.16f, Modena.LineZ0); int st = x < -168 ? 0 : x < -140 ? 1 : x < -96 ? 2 : x < -52 ? 3 : 4; if (!s[st].activeSelf) for (int j = 0; j < 5; j++) s[j].SetActive(j == st);
            }
            for (int i = 0; i < lineArms.Count; i++)
            {
                var (turn, low, hand, spark) = lineArms[i]; var q = Modena.Robots[i]; float near = 99; foreach (var c in lineCars) near = Mathf.Min(near, Mathf.Abs(c.root.position.x - Modena.OX - q.x)); float work = Mathf.Clamp01((3.4f - near) / 0.8f), a = now * 0.9f + i * 1.7f, step = Mathf.Floor(a) + Mathf.SmoothStep(0, 1, Mathf.Repeat(a, 1) * 1.8f); float w1 = Mathf.PerlinNoise(step * 0.61f, i), w2 = Mathf.PerlinNoise(i + 7, step * 0.47f);
                turn.rotation = Quaternion.Euler(0, (q.y > 0 ? 180 : 0) + Mathf.Lerp(0, (w1 - 0.5f) * 70, work), 0); low.localRotation = Quaternion.Euler(Mathf.Lerp(-14, 12 + w2 * 16, work), 0, 0); hand.localRotation = Quaternion.Euler(Mathf.Lerp(54, 4 + w1 * 26, work), 0, 0);
                bool still = Mathf.Repeat(a, 1) > 0.62f, lit = work > 0.9f && still && Mathf.Repeat(now * 17 + i * 0.37f, 1) > 0.45f; if (spark.activeSelf != lit) { spark.SetActive(lit); if (lit) { spark.transform.localScale = Vector3.one * UnityEngine.Random.Range(0.08f, 0.24f); if (far < 26 && UnityEngine.Random.value < 0.16f) Bullets.Burst(spark.transform.position, Vector3.up, Vector3.down, Bullets.Kind.Metal, 0.5f); } }
            }
        }

        void WireModena(Abroad.Land land)
        {
            WireLap(land, lapModena); Vector3 R(float x, float y, float z) => Modena.V3(x, y, z); Aurelia.DoorSpot At(Vector3 thing, Vector3 stand, float face) => new Aurelia.DoorSpot { Door = thing, Stand = stand, Face = face, Ok = true };
            var w = SpotThing(land.Root, "windtunnel", "The wind tunnel", At(R(-345, 1.5f, -196.9f), R(-345, 0.04f, -195.2f), 180), new Vector3(7, 2, 1)); w.Add(new Act { Name = "Turn up the wind", Minutes = 10, Main = Need.Fun, Gain = 26, Also = new[] { (Need.Energy, 6f) }, Trains = Skill.Mechanic, Xp = 10, Anim = "talk", Line = "The fan takes a while to believe you. Then everybody's tie points at the door.", Done = "Two hundred and ninety an hour and the car hasn't moved. Your hat has." });
            var e = SpotThing(land.Root, "enginebench", "An engine on the bench", At(R(-189, 1.3f, -264.4f), R(-189, 0.04f, -263.6f), 180), new Vector3(3, 2, 1)); e.Add(new Act { Name = "Push it to the red line", Minutes = 10, Main = Need.Fun, Gain = 30, Trains = Skill.Mechanic, Xp = 14, Anim = "talk", Line = "Nine thousand turns. The pipes go from gray to cherry to orange. Somebody in the next room says: 'C sharp.'", Done = "You can't hear the man congratulating you. He can't either." });
            var l = SpotThing(land.Root, "assembly", "The assembly line", At(R(-60, 1.2f, -208.4f), R(-60, 0.04f, -207.6f), 180), new Vector3(6, 2, 1)); l.Add(new Act { Name = "Tighten one bolt", Minutes = 10, Main = Need.Fun, Gain = 22, Trains = Skill.Mechanic, Xp = 16, Anim = "pickup", Line = "He gives you the wrench like it's a baby. Click. 'Now that one's yours forever.'", Done = "Somewhere out there, a very rich person is sitting on your bolt." });
            var d = SpotThing(land.Root, "ghirlandina", "Kilometer zero of the lion", At(R(-109.1f, 0.9f, 176.8f), R(-109.1f, 0.05f, 174.8f), 0), new Vector3(1.4f, 1.6f, 2)); d.Add(new Act { Name = "Sit on the lion", Minutes = 5, Main = Need.Fun, Gain = 18, Also = new[] { (Need.Social, 6f) }, Anim = "idle", Line = "Eight hundred years of children have polished his back smooth. He's still holding up the porch.", Done = "You're not too old for the lion. Nobody is." });
            var k = SpotThing(land.Root, "parmigiano", "A wall of cheese", At(R(-520, 1.4f, 60.3f), R(-520, 0.04f, 62.4f), 180), new Vector3(6, 2, 1)); k.Add(new Act { Name = "Knock on a wheel", Minutes = 10, Main = Need.Hunger, Gain = 40, Also = new[] { (Need.Fun, 14f) }, Trains = Skill.Cooking, Xp = 12, Anim = "pickup", Line = "You tap it with the little hammer and listen. It sounds like a door with somebody nice behind it.", Done = "Thirty months old, and the crystals crunch. He wraps you a piece the size of a brick." });
        }

        /// For the "euromodena" tour: the halls, the line moving, a test drive that beats the clock, buying one, and the race.
        IEnumerator ModenaShots(Func<string, Vector3, Vector3, float, float, IEnumerator> look, Action<string, bool> test, Func<string, float, IEnumerator> snap)
        {
            Vector3 R(float x, float y, float z) { var p = Modena.V3(x, 0, z); return new Vector3(p.x, Abroad.H(p.x, p.z) + y, p.z); } IEnumerator Play(float s) { for (float t = 0; t < s; t += Time.deltaTime) yield return null; }
            foreach (var (name, l) in new[] { ("gate", new[] { -140f, 1.7f, -98, -140, 5, -132, 80, 11 }), ("line-west", new[] { -184f, 1.7f, -203, -150, 1.6f, -211, 82, 11 }), ("line-east", new[] { -50f, 1.7f, -202, -24, 1.4f, -211, 82, 11 }), ("wind", new[] { -332f, 1.7f, -202, -380, 5, -214, 84, 12 }), ("engines", new[] { -159f, 1.7f, -256, -182, 1.4f, -268, 82, 12 }), ("fresh", new[] { 86f, 1.7f, -156, 84, 1.6f, -182, 84, 14 }), ("museum", new[] { 245f, 1.7f, -150, 240, 2, -200, 84, 15 }), ("pits", new[] { -90f, 1.7f, -404, -130, 2.4f, -390, 82, 15 }), ("grid", new[] { -20f, 1.7f, -416, -90, 4, -424, 80, 16 }), ("market", new[] { -180f, 1.7f, 76, -196, 2, 110, 84, 10 }), ("cheese", new[] { -506f, 1.7f, 66, -540, 2, 58, 84, 10 }) }) yield return look(name, R(l[0], l[1], l[2]), R(l[3], l[4], l[5]), l[6], l[7]);
            Hud.Root.gameObject.SetActive(true); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Cam.fieldOfView = 60; Save.minute = 14 * 60; You.ResetAll(); var foot = R(86, 0.05f, -160); You.Place(foot, 180); Abroad.Stream(foot, true); float w = 0; while (Array.Exists(valente, c => c == null) && w < 30) { w += Time.deltaTime; yield return null; } test($"six cars with the keys in after {w:0} s", !Array.Exists(valente, c => c == null)); yield return snap("2762-keys", 0.4f);
            int cash = Save.money = 9000000, had = Save.fleet.Count, price = ValentePrice(1); ValenteBuy(1); test($"bought a {valenteCars[1].model} for ${price:N0}", Save.fleet.Count == had + 1 && Save.money == cash - price); var mine = MyCar; cash = Save.money; Save.modenaDay = -1; LapBot = true; ValenteTest(0); test("in the test car, alone", LapOn && LapSolo && InCar && MyCar == lapCar && lapRivals.Count == 0); if (!LapOn) yield break; yield return snap("2763-test-line", 0.8f); w = 0; bool half = false;
            while ((lapPhase == LapPhase.Line || lapPhase == LapPhase.Go) && w < 420) { w += Time.deltaTime; if (!half && lapMine > 1500) { half = true; yield return snap("2764-test-lap", 0.1f); } yield return null; } test($"a lap in {LapText(Save.modenaBest)}, gold at {LapText(lapPar * 1.06f)}, medal {Save.modenaMedal}, paid ${Save.money - cash}", lapPhase == LapPhase.After && Save.modenaBest > 0 && Save.modenaMedal > 0 && Save.money > cash); yield return snap("2765-test-done", 0.6f); w = 0; while (LapOn && w < 20) { w += Time.deltaTime; yield return null; } yield return null; test("back on foot", !LapOn && !InCar && MyCar == mine && Town.Walkable(You.transform.position));
            Save.minute = 16 * 60; LapDay = -1; yield return null; LapHere(); foot = LapStart + new Vector3(4, 0, 6.4f); foot.y = Abroad.H(foot.x, foot.z); You.Place(foot, 0); Abroad.Stream(foot, true); w = 0; while (lapRivals.Count < LapField.Length && w < 30) { w += Time.deltaTime; yield return null; } test($"{lapRivals.Count} on the grid after {w:0} s", lapOf == lapModena && lapRivals.Count == LapField.Length); LapGo(); w = 0; float slow = 0; half = false; while ((lapPhase == LapPhase.Line || lapPhase == LapPhase.Go) && w < 600) { w += Time.deltaTime; if (!half && lapMine > 700) { half = true; yield return snap("2766-race", 0.1f); } if (lapPhase == LapPhase.Go && lapT > 6 && (lapBot?.V ?? 0) < 2) slow += Time.deltaTime; yield return null; } test($"the race: {w:0} s, {slow:0} s stuck, place {lapPlace}", lapPhase == LapPhase.After && slow < 3); w = 0; while (LapOn && w < 20) { w += Time.deltaTime; yield return null; } LapBot = false; Save.minute = 13 * 60;
        }
    }
}
