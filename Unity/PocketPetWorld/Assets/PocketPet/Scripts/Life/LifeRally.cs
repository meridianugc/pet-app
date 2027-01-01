using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Driving sideways in the snow: three laps of the ice track against five locals, or the stage round the lake and over the fells to Kiruna
    /// against the clock, with somebody next to you who has written down every bend. The place is in NorrlandRally.cs.
    public partial class Life
    {
        static readonly Vector3 norr = new Vector3(0, 0, -27000);
        static readonly LapPlace lapIce = new LapPlace
        {
            Land = "norrland", Title = "Isbanan ice race", Act = "Race on the ice  ·  $800", Shut = "They race on the ice from 11 in the morning till 9", Won = "You won on the ice!", Car = "Lancer Evolution IX", Paint = "#F2F4F6", Where = "Kiruna", Start = norr + new Vector3(Norrland.LineAtX, 0, Norrland.LineAtZ), Desk = new Vector3(6.4f, 0, 46), Yaw = -90, DeskFace = 0, Laps = 3, Fee = 800, From = 11, To = 21, Prize = new[] { 32000, 12000, 5000 }, Round = IceRound, Grip = 0.62f,
            Field = new[] { ("Nils", "#4F8BFF", "Sport quattro S1", "#ECEAE4", 1f), ("Majken", "#FF4B3A", "WRX STI", "#1F4E9C", 0.985f), ("Ailo", "#8CF08C", "Lancer Evolution IX", "#C8322E", 0.965f), ("Tuula", "#F2C230", "Sport quattro S1", "#F2C41E", 0.94f), ("Old Börje", "#FFFFFF", "WRX STI", "#2E7D5B", 0.91f) }
        };
        static readonly LapPlace lapStage = new LapPlace
        {
            Land = "norrland", Title = "Norrlandsrallyt", Act = "", Shut = "", Won = "", Car = "Sport quattro S1", Paint = "#ECEAE4", Where = "Kiruna", Start = norr + new Vector3(Norrland.StageX, 0, Norrland.ShoreZ), Desk = Vector3.zero, Yaw = -90, Laps = 1, Fee = 0, From = 0, To = 24, Prize = new int[0], Round = StageRound, Grip = 0.72f, Solo = true, Open = true, Field = new (string, string, string, string, float)[0],
            Says = new[] { "Gold. Linnéa closes her notebook and says nothing for a whole minute.", "Silver. 'We can find three more seconds,' says Linnéa. 'I know where.'", "Bronze. 'You lifted over the crest,' says Linnéa. 'I felt it.'", "'It was very scenic,' says Linnéa." }
        };
        static IEnumerable<Vector3> IceRound() { var p = Norrland.IceRing.P; for (int i = 1; i < p.Count - 1; i++) yield return new Vector3(p[i].x, 0, p[i].y); }
        static IEnumerable<Vector3> StageRound() { foreach (var q in Norrland.Stage.P) yield return new Vector3(q.x, 0, q.y); }
        static readonly (string model, string paint, string say)[] rallyCars = { ("Sport quattro S1", "#ECEAE4", "Five cylinders, no patience. It wants to be sideways, so let it."), ("WRX STI", "#1F4E9C", "You steer it with your right foot. Mostly."), ("Lancer Evolution IX", "#C8322E", "Point it at the trees. Somehow it always goes round them.") };

        readonly Car[] rallyWait = new Car[3]; float rallyNext, rallyPaceAt; readonly List<(float s, int hard, bool left, bool far, bool jump)> rallyNotes = new List<(float, int, bool, bool, bool)>(); int rallyNote; RectTransform rallyUi; Image rallyArrow; Text rallyNum; Vector3 rallyWalk;
        static int RallyModel(int i) => Array.FindIndex(Car.Lineup, c => c.Name == rallyCars[i].model);

        /// Every frame: the three cars in front of the tents, and the spikes on your own tires once you've bought them.
        void RallyTick()
        {
            var land = Abroad.Here; bool here = land != null && land.Id == "norrland" && land.Built && land.Root != null; if (here && InCar && MyCar != null && !MyCar.Spec.Boat && !MyCar.Spec.Sled) MyCar.Studs = MyCar == lapCar || Save.northStuds; if (!here && !LapOn && rallyWait[0] == null && rallyWait[1] == null && rallyWait[2] == null) return;
            var me = InCar ? MePos : You.transform.position; float far = here ? Flat(me - norr - new Vector3(-630, 0, -145)).magnitude : 9999; if (far > 190) { for (int i = 0; i < 3; i++) RallyGone(i); return; }
            if (far > 150 || Time.time < rallyNext || LapOn) return; rallyNext = Time.time + 0.5f; for (int i = 0; i < 3; i++) if (rallyWait[i] == null) { RallyShow(i); return; }
        }
        void RallyGone(int i) { var c = rallyWait[i]; if (ReferenceEquals(c, null)) return; rallyWait[i] = null; Car.All.Remove(c); if (c != null) Destroy(c.gameObject); }

        void RallyShow(int i)
        {
            int m = RallyModel(i); if (m < 0) { rallyNext = Time.time + 1e6f; return; } var (x, z) = Norrland.Bays[i]; var spec = Car.Lineup[m].Copy(); spec.Paint = rallyCars[i].paint; var c = Car.Spawn(transform, spec, norr + new Vector3(x, 0.08f, z), 180); if (BlenderCar.Is(spec.Kit)) BlenderCar.ApplyKit(c, RaceKit, null); c.Player = false; c.Running = false; c.Stop(); RallyDress(c, i + 3); rallyWait[i] = c;
            var t = c.gameObject.AddComponent<Thing>(); t.Id = "rallycar" + i; t.Title = CarName(m); t.Stand = c.DriverDoor; t.Face = c.transform.eulerAngles.y + 90;
            t.Add(new Act { Name = "Drive the rally stage", Minutes = 0, Line = rallyCars[i].say, Blocked = s => LapOn ? "You're in one" : null, OnDone = l => l.RallyGo(i) });
            t.Add(new Act { Name = "Take it home · $" + Car.Lineup[m].Price.ToString("N0"), Minutes = 5, Line = "'Wash it in the spring,' they say. 'Not before.'", Blocked = s => CanBuy(s, Car.Lineup[m].Price) ? null : ShortBy(s, Car.Lineup[m].Price), OnDone = l => l.RallyBuy(i) });
        }
        void RallyBuy(int i)
        {
            int m = RallyModel(i); if (m < 0 || !CanBuy(Save, Car.Lineup[m].Price)) return; Spend(Car.Lineup[m].Price, Car.Lineup[m].Name + " from a rally team"); Save.fleet.Add(new OwnedCar { model = m, paint = rallyCars[i].paint, parts = new int[PerfParts.Length], kit = (int[])RaceKit.Clone() }); RefreshFleet(); Sfx("jingle_skill", 0.8f); Burst(norr + new Vector3(Norrland.Bays[i].x, 1.4f, Norrland.Bays[i].z), Hud.Gold); Haptics.Hit(0.5f); Toast("It goes south on the ore train tonight. It'll be in your garage at home, with snow still in the wheels."); Save[Need.Fun] += 30; if (!Shooting) Save.Write();
        }

        /// Lamps on the nose, a number on the doors and the roof, mud flaps: what turns a fast car into a rally car.
        static void RallyDress(Car c, int number)
        {
            c.Studs = true; float w = c.Width, l = c.Length; var dark = Shapes.Mat(new Color(0.07f, 0.07f, 0.08f), 0.3f); var white = Shapes.Mat(new Color(0.95f, 0.95f, 0.94f), 0.35f); var glow = Shapes.Glow(new Color(1, 0.96f, 0.82f)); var red = Shapes.Mat(Shapes.Hex("#C8322E"), 0.2f); var k = new Kit(); float nose = l / 2 - 0.06f;
            k.Tube(dark, new Vector3(-w * 0.3f, 0.56f, nose), new Vector3(w * 0.3f, 0.56f, nose), 0.022f, 6); for (int i = 0; i < 4; i++) { var p = new Vector3((i - 1.5f) * w * 0.19f, 0.68f, nose + 0.02f); k.Tube(dark, p - Vector3.forward * 0.07f, p + Vector3.forward * 0.05f, 0.105f, 14); k.Tube(glow, p + Vector3.forward * 0.045f, p + Vector3.forward * 0.062f, 0.088f, 14); }
            foreach (int e in new[] { -1, 1 }) { k.Box(red, new Vector3(e * w * 0.39f, 0.2f, -l * 0.43f), new Vector3(0.3f, 0.3f, 0.02f), 0, 1, true, true); k.Box(red, new Vector3(e * w * 0.39f, 0.2f, l * 0.2f), new Vector3(0.3f, 0.26f, 0.02f), 0, 1, true, true); } var g = k.Build(c.transform, "Rally lamps"); g.transform.localPosition = Vector3.zero; g.transform.localRotation = Quaternion.identity;
        }

        void RallyGo(int i) { if (LapOn || RallyModel(i) < 0) return; LapClear(); lapStage.Car = rallyCars[i].model; lapStage.Paint = rallyCars[i].paint; rallyWalk = You.transform.position; lapOf = lapStage; lapKeep = true; LapGo(); if (!LapOn) { lapKeep = false; return; } lapPar = LapPar(lapLine, MyCar.Spec, lapOf.Grip) * 1.04f; Toast("Linnéa reads the notes. Gold is " + LapText(lapPar * 1.06f) + "."); }

        /// Reads the road the way a co-driver writes it down: where each bend begins, which way, how hard (1 a hairpin, 6 flat out), whether it goes on, and the crests.
        void RallyWrite()
        {
            rallyNotes.Clear(); rallyNote = 0; rallyPaceAt = 0; if (!lapOf.Open) return; var line = lapLine; int n = line.P.Count;
            for (int i = 2; i < n - 3; i++)
            {
                if (line.Bend[i] > 140) continue; float sign = Mathf.Sign(Vector3.Cross(line.P[i] - line.P[i - 2], line.P[i + 2] - line.P[i]).y); int j = i, quiet = 0; float tight = line.Bend[i], turned = 0;
                while (j < n - 3 && quiet < 5) { float cross = Vector3.Cross(line.P[j] - line.P[j - 2], line.P[j + 2] - line.P[j]).y; bool on = line.Bend[j] <= 140; if (on && Mathf.Sign(cross) != sign) break; quiet = on ? 0 : quiet + 1; if (on) { tight = Mathf.Min(tight, line.Bend[j]); turned += RaceLine.Gap / line.Bend[j]; } j++; }
                if (turned > 0.14f) rallyNotes.Add((i * RaceLine.Gap, tight < 15 ? 1 : tight < 24 ? 2 : tight < 38 ? 3 : tight < 58 ? 4 : tight < 90 ? 5 : 6, sign < 0, turned * tight > 46, false)); i = j;
            }
            foreach (var c in Norrland.Crests) { float best = 1e9f; int at = 0; for (int i = 0; i < n; i++) { float d = (new Vector2(line.P[i].x - norr.x, line.P[i].z - norr.z) - c).sqrMagnitude; if (d < best) { best = d; at = i; } } rallyNotes.Add((at * RaceLine.Gap - 12, 0, false, false, true)); }
            rallyNotes.Sort((a, b) => a.s.CompareTo(b.s));
        }

        /// She reads each one out a few seconds before you're there; the arrow and the number come up with it.
        void RallyPace()
        {
            if (!lapOf.Open || lapPhase != LapPhase.Go) { if (rallyUi != null) Destroy(rallyUi.gameObject); return; }
            if (rallyUi == null) { rallyUi = Ui.Rect("Pace note", lapUi); var top = new Vector2(0.5f, 1); Ui.Place(rallyUi, top, top, new Vector2(0, -210), new Vector2(260, 130)); rallyArrow = new GameObject("Arrow", typeof(RectTransform)).AddComponent<Image>(); rallyArrow.raycastTarget = false; rallyArrow.preserveAspect = true; Ui.Place((RectTransform)rallyArrow.transform.SetInto(rallyUi), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-58, 0), new Vector2(112, 112)); rallyNum = Lit(rallyUi, "", 104, Color.white, new Vector2(0.5f, 0.5f), new Vector2(62, 0), new Vector2(130, 130)); rallyUi.gameObject.SetActive(false); }
            while (rallyNote < rallyNotes.Count && rallyNotes[rallyNote].s < lapMine - 6) rallyNote++; if (rallyNote >= rallyNotes.Count) { if (rallyUi.gameObject.activeSelf) rallyUi.gameObject.SetActive(false); return; }
            var c = rallyNotes[rallyNote]; float ahead = c.s - lapMine; bool show = ahead < 26 + Mathf.Abs(MyCar.Speed) * 2.6f; if (rallyUi.gameObject.activeSelf != show) rallyUi.gameObject.SetActive(show); if (!show || rallyPaceAt == c.s + 1) return; rallyPaceAt = c.s + 1;
            rallyArrow.sprite = ActIcons.Art(c.jump ? "warning" : c.left ? "left-arrow" : "right-arrow"); rallyNum.text = c.jump ? "!" : c.hard.ToString(); rallyNum.color = c.jump || c.hard < 3 ? Hud.Coral : c.hard < 5 ? Hud.Gold : Hud.Mint; string[] how = { "", "hairpin", "two", "three", "four", "five", "six" }; string say = c.jump ? "Crest! Keep it straight." : (c.hard == 1 ? "Hairpin " + (c.left ? "left" : "right") : (c.left ? "Left " : "Right ") + how[c.hard]) + (c.far ? ", long" : "");
            if (rallyNote + 1 < rallyNotes.Count && !c.jump) { var d = rallyNotes[rallyNote + 1]; if (d.s - c.s < 55) say += d.jump ? ", into crest" : d.hard == 1 ? ", into hairpin" : ", into " + (d.left ? "left " : "right ") + how[d.hard]; } Voice.Say(say, true, 4, 1.02f, 1.25f, 1, true);
        }

        /// The others hang their tails out through the bends too.
        void RallySlide(LapRival r, float dt)
        {
            if (lapOf.Grip >= 1) return; var ahead = Vector3.SignedAngle(lapLine.Way(r.At.S), lapLine.Way(r.At.S + 16), Vector3.up); float want = r.At.V > 7 ? Mathf.Clamp(ahead * 0.85f, -34, 34) : 0; r.At.Slide = Mathf.Lerp(r.At.Slide, want, 1 - Mathf.Exp(-3.2f * dt)); r.Car.AiSlip = Mathf.Abs(r.At.Slide) < 1 ? 0 : r.At.Slide;
        }

        void WireRally(Abroad.Land land)
        {
            WireLap(land, lapIce); Vector3 R(float x, float y, float z) => norr + new Vector3(x, y, z); Aurelia.DoorSpot At(Vector3 thing, Vector3 stand, float face) => new Aurelia.DoorSpot { Door = thing, Stand = stand, Face = face, Ok = true };
            var f = SpotThing(land.Root, "lavvu", "The fire in the lavvu", At(R(-500, 0.9f, -134.9f), R(-500, 0.06f, -135.9f), 0), new Vector3(1.4f, 1.6f, 1.4f)); f.Add(new Act { Name = "Warm your hands by the fire", Minutes = 15, Main = Need.Energy, Gain = 24, Also = new[] { (Need.Social, 20f), (Need.Fun, 14f) }, Anim = "idle", Line = "Nobody asks your name. Somebody hands you a wooden cup. It's coffee, with cheese in it. On purpose.", Done = "You can feel your toes again. All of them, he counted with you." });
            f.Add(new Act { Name = "Reindeer stew from the pot · $12", Minutes = 15, Cost = 12, Main = Need.Hunger, Gain = 55, Also = new[] { (Need.Fun, 8f) }, Anim = "pickup", Line = "Smoke, salt, juniper. The pot is older than the road." });
            var w = SpotThing(land.Root, "waffles", "Våfflor", At(R(-470.4f, 1.5f, -133.3f), R(-470.4f, 0.04f, -134.4f), 0), new Vector3(3.6f, 1.8f, 0.8f)); w.Add(new Act { Name = "Waffle with cloudberry jam · $9", Minutes = 10, Cost = 9, Main = Need.Hunger, Gain = 34, Also = new[] { (Need.Fun, 16f) }, Anim = "pickup", Line = "Heart-shaped, hot, and the jam is the color of the sun they haven't seen since November." });
            w.Add(new Act { Name = "Black coffee · $3", Minutes = 5, Cost = 3, Main = Need.Energy, Gain = 20, Anim = "pickup", Line = "It could hold up a spoon." });
            var s = SpotThing(land.Root, "studrack", "Spiked tires", At(R(-646.5f, 1.2f, -129f), R(-646.5f, 0.08f, -130f), 0), new Vector3(4.6f, 2, 0.8f)); s.Add(new Act { Name = "Spikes for your own car · $900", Minutes = 20, Cost = 900, Trains = Skill.Mechanic, Xp = 12, Anim = "pickup", Line = "Three hundred and eighty-four spikes a wheel. He's counted.", Blocked = x => x.northStuds ? "Your tires have them already" : null, OnDone = l => { l.Save.northStuds = true; l.Toast("From now on you've got spikes on up here, whatever you drive."); if (!l.Shooting) l.Save.Write(); } });
            s.Add(new Act { Name = "Change a wheel against the clock", Minutes = 5, Main = Need.Fun, Gain = 22, Trains = Skill.Mechanic, Xp = 18, Anim = "pickup", Line = "Five nuts, one gun, no gloves. 'Forty seconds,' he says. 'My grandmother does it in thirty.'", Done = "Forty-four. He shows you a photo of his grandmother. She looks strong." });
            var h = SpotThing(land.Root, "icefishing", "A hole in the ice", At(R(-548, 0.5f, -462), R(-548, 0.05f, -463.4f), 0), new Vector3(1.4f, 1.4f, 1.4f)); h.Add(new Act { Name = "Go ice fishing", Minutes = 60, Main = Need.Fun, Gain = 34, Also = new[] { (Need.Social, 12f), (Need.Hunger, 10f) }, Pose = Pose.Sit, Line = "You sit. They sit. A rally car goes by, far off, sideways. Nobody looks up.", Done = "One char, as long as your hand. They nod at it. It's the friendliest thing that's happened all day." });
            var p = SpotThing(land.Root, "icepodium", "The ice podium", At(R(-514, 1, -164.9f), R(-514, 0.05f, -166.4f), 0), new Vector3(5.4f, 2, 1)); p.Add(new Act { Name = "Practise your winner's face", Minutes = 5, Main = Need.Fun, Gain = 14, Anim = "victory", Line = "It's very slippery up there. That's the real test." });
        }

        /// For the "euronorrland" tour: the paddock, the cars, a race on the ice and the stage with every note read out.
        IEnumerator RallyShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new System.Text.StringBuilder(); void Note(string t) { log.AppendLine(t); System.IO.File.WriteAllText(System.IO.Path.Combine(folder, "city-report.txt"), log.ToString()); } int bad = 0; void Test(string what, bool ok) { if (!ok) bad++; Note((ok ? "ok    " : "FAIL  ") + what); }
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); SetSpeed(1); Save.day = 8; Save.minute = 13 * 60; Save.wanted = 0; var land = LandOf("norrland"); yield return BuildLand(land, null); Abroad.Here = land; Save.abroad = "norrland"; land.Root.gameObject.SetActive(true); Note($"{land.Name} built, {PerfLog.UsedGb:0.00} GB used"); DoorChecks(land, log); System.IO.File.WriteAllText(System.IO.Path.Combine(folder, "map.txt"), JsonUtility.ToJson(ReadLand(land, Norrland.Doors)));
            Vector3 R(float x, float y, float z) { var q = norr + new Vector3(x, 0, z); q.y = Abroad.H(q.x, q.z) + y; return q; }
            IEnumerator Look(string name, Vector3 eye, Vector3 target, float fov, float hour) { Save.minute = hour * 60; You.ResetAll(); You.Grid = null; You.Place(new Vector3(eye.x, Abroad.H(eye.x, eye.z), eye.z), 0); You.Look.gameObject.SetActive(false); Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Rig.Focus = target; Rig.Cam.fieldOfView = fov; Rig.Cam.nearClipPlane = 0.3f; Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye)); yield return null; Abroad.Stream(eye, true); PocketPet.Town.EuroRush = true; for (int i = 0; i < 400; i++) { PocketPet.Town.EuroTick(land, eye, false); if (!PocketPet.Town.EuroBusy) break; if (i % 4 == 3) yield return null; } PocketPet.Town.EuroRush = false; yield return snap(name, 1.2f); You.Look.gameObject.SetActive(true); }
            foreach (var (name, l) in new[] { ("2767-air", new[] { -760f, 90, -60, -560, 0, -220, 62, 12 }), ("2768-paddock", new[] { -668f, 1.7f, -166, -600, 2, -138, 80, 12 }), ("2769-tent", new[] { -630f, 1.7f, -147, -630, 1.4f, -126, 86, 12 }), ("2770-cabin", new[] { -532.5f, 1.7f, -138.5f, -528, 1.4f, -141, 88, 15 }), ("2771-lavvu", new[] { -500f, 1.6f, -138, -500, 1.2f, -131, 90, 17 }), ("2772-night", new[] { -500f, 2.2f, -196, -600, 5, -186, 80, 20 }), ("2773-stand", new[] { -444f, 2, -196, -444, 2, -172, 84, 13 }), ("2774-start", new[] { -576f, 1.7f, -84, -612, 3, -84, 74, 13 }), ("2775-finish", new[] { 604f, 1.7f, 410, 604, 3, 440, 74, 13 }) }) yield return Look(name, R(l[0], l[1], l[2]), R(l[3], l[4], l[5]), l[6], l[7]);
            Time.captureDeltaTime = 0.1f; Hud.Root.gameObject.SetActive(true); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Cam.fieldOfView = 60; Save.minute = 13 * 60; Save.money = 2000000; You.ResetAll(); var foot = R(-614, 0.05f, -152); You.Place(foot, 0); Abroad.Stream(foot, true); float w = 0; while (Array.Exists(rallyWait, c => c == null) && w < 30) { w += Time.deltaTime; yield return null; } Test($"three cars in front of the tents after {w:0} s", !Array.Exists(rallyWait, c => c == null)); yield return snap("2776-cars", 0.4f);
            foreach (var t in FindObjectsOfType<Thing>()) if (t.Id == "lavvu" || t.Id == "waffles" || t.Id == "studrack" || t.Id == "icefishing" || t.Id == "icepodium" || t.Id == "racenorrland") Test(t.Title + " can be reached", Town.Walkable(t.Stand));
            var mine = MyCar; Save.rallyDay = -1; int cash = Save.money; LapBot = true; RallyGo(0); Test($"on the start line, {rallyNotes.Count} notes", LapOn && LapSolo && InCar && MyCar == lapCar && rallyNotes.Count > 6 && rallyNotes.FindAll(c => c.jump).Count == 2); if (!LapOn) yield break; foreach (var c in rallyNotes) Note($"    {c.s:0} m: {(c.jump ? "crest" : (c.left ? "left " : "right ") + c.hard + (c.far ? " long" : ""))}"); yield return snap("2777-start-line", 0.8f); w = 0; int shots = 0; bool noted = false;
            while ((lapPhase == LapPhase.Line || lapPhase == LapPhase.Go) && w < 500) { w += Time.deltaTime; noted |= rallyUi != null && rallyUi.gameObject.activeSelf; if (shots == 0 && noted) { shots++; yield return snap("2778-pace-note", 0.1f); } if (shots == 1 && lapMine > 1500) { shots++; yield return snap("2779-fells", 0.1f); } yield return null; }
            Test($"the stage in {LapText(Save.rallyBest)}, gold at {LapText(lapPar * 1.06f)}, medal {Save.rallyMedal}, paid ${Save.money - cash}", lapPhase == LapPhase.After && Save.rallyBest > 0 && Save.rallyMedal > 0 && Save.money > cash); Test("the notes came up", noted); yield return snap("2780-stage-done", 0.6f); w = 0; while (LapOn && w < 20) { w += Time.deltaTime; yield return null; } yield return null; Test("driven back to the tents", !LapOn && !InCar && MyCar == mine && Flat(You.transform.position - foot).magnitude < 12 && Town.Walkable(You.transform.position));
            LapDay = -1; Save.lapDay = -1; lapKeep = false; Save.minute = 13 * 60; LapHere(); foot = LapStart + new Vector3(4, 0, 9); foot.y = Abroad.H(foot.x, foot.z); You.Place(foot, 180); Abroad.Stream(foot, true); w = 0; while (lapRivals.Count < LapField.Length && w < 30) { w += Time.deltaTime; yield return null; } Test($"{lapRivals.Count} on the ice after {w:0} s", lapOf == lapIce && lapRivals.Count == LapField.Length); LapGo(); w = 0; float slow = 0, side = 0; shots = 0;
            while ((lapPhase == LapPhase.Line || lapPhase == LapPhase.Go) && w < 700) { w += Time.deltaTime; foreach (var r in lapRivals) side = Mathf.Max(side, Mathf.Abs(r.At?.Slide ?? 0)); if (shots == 0 && lapMine > 380) { shots++; yield return snap("2781-ice-race", 0.1f); } if (lapPhase == LapPhase.Go && lapT > 6 && (lapBot?.V ?? 0) < 2) slow += Time.deltaTime; yield return null; } Test($"the race: {w:0} s, {slow:0} s stuck, place {lapPlace}, {side:0} degrees sideways", lapPhase == LapPhase.After && slow < 3 && side > 12); w = 0; while (LapOn && w < 20) { w += Time.deltaTime; yield return null; } LapBot = false;
            // Your own two hands: the same bend on summer tires and on spikes.
            { Car.Model like = Car.Lineup[RallyModel(1)]; var c = Car.Spawn(transform, like.Copy(), R(-500, 0.1f, -190), -90); c.Studs = false; float bare = c.TireGrip, ice; c.Studs = true; ice = c.TireGrip; Test($"grip on the lake {bare:0.00} bare, {ice:0.00} with spikes", bare < 0.5f && ice > 0.55f); Car.All.Remove(c); Destroy(c.gameObject); }
            Time.captureDeltaTime = 0; Note(bad == 0 ? "ALL PASS" : "FAILED: " + bad);
        }
    }

    static class RallySmall { public static Transform SetInto(this Transform t, Transform parent) { t.SetParent(parent, false); return t; } }
}
