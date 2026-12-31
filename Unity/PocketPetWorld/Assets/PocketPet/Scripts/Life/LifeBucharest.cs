using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// What moves in and around Bucharest: the candle game in the count's castle, where he only comes closer while you're not looking; the mountain
    /// road against the clock, in your own car or a borrowed one; the tube down through the palms; the boat to the island of roses; and the fountains,
    /// which dance at nine.
    public partial class Life
    {
        BranRun branRun; TubeRide tubeRide; PassClimb passClimb; Shuttle roseBoat; Avatar branKeeper, passMan, tubeMan; Car passLoan; Transform[] fountainJets; AudioSource fountainSong; float passNext;

        // ---------- The candles ----------

        class BranRun { public Avatar Him; public Transform[] Flames = new Transform[7]; public Light Glow; public float T, Near = 99, Hush; public int Lit; public bool Seen; }
        static readonly Vector3 branYard = Bucharest.U3(501, Bucharest.Bran + 0.05f, -316);
        /// Which room of the castle a spot is in: 0 the yard, 1 the great hall, 2 his bedroom, 3 the library, -1 outside.
        static int BranRoom(Vector3 p) { float x = p.x - Bucharest.OX, z = p.z - Bucharest.OZ; if (x < 470 || x > 530 || z < -340 || z > -290) return -1; return z > -307.6f && x > 489 && x < 513 ? 1 : x < 489.8f ? 2 : x > 512.2f ? 3 : 0; }
        static Vector3 BranDoor(int room, bool inside) => Bucharest.U3(room == 2 ? inside ? 488 : 492 : room == 3 ? inside ? 514 : 510 : 501, Bucharest.Bran + 0.05f, room == 1 ? inside ? -306 : -310 : -316);
        bool BranNight => Save.minute >= 20 * 60 || Save.minute < 4 * 60;
        void BranGo()
        {
            if (branRun != null || Abroad.Here == null) return; if (Speed == 0) SetSpeed(1); gunOut = false; var b = branRun = new BranRun(); b.Him = Avatar.Spawn(Abroad.Here.Root, "Suit_Male", 1, 6, 7, 7, "The count"); b.Him.transform.SetPositionAndRotation(Bucharest.CountAt, Quaternion.Euler(0, 180, 0)); b.Him.Play("idle", false, true);
            var k = new Kit(); var black = Shapes.Mat(Shapes.Hex("#15110F"), 0.2f); var red = Shapes.Mat(Shapes.Hex("#8E1420"), 0.3f); for (int i = 0; i < 6; i++) { float a = Mathf.Lerp(-1.1f, 1.1f, i / 6f), c = Mathf.Lerp(-1.1f, 1.1f, (i + 1) / 6f); Vector3 Q(float t, float y) => new Vector3(Mathf.Sin(t) * Mathf.Lerp(0.42f, 0.2f, y / 1.5f), y, -Mathf.Cos(t) * Mathf.Lerp(0.4f, 0.13f, y / 1.5f)); k.Face(black, Q(a, 0.12f), Q(a, 1.5f), Q(c, 1.5f), Q(c, 0.12f), Vector2.one); k.Face(red, Q(c, 0.12f), Q(c, 1.5f), Q(a, 1.5f), Q(a, 0.12f), Vector2.one); }
            k.Build(b.Him.transform, "Cape", true, true); var glow = new GameObject("Candle light"); glow.transform.SetParent(Abroad.Here.Root, false); b.Glow = glow.AddComponent<Light>(); b.Glow.type = LightType.Point; b.Glow.color = Shapes.Hex("#FFB45A"); b.Glow.range = 9; b.Glow.intensity = 0; Sfx("lock_open", 0.7f); PlayClip(Resources.Load<AudioClip>("PocketPet/Places/thunder_far"), 0.7f);
            Hud.Say("Seven candles. Light them all. He only moves while you're not looking at him.", Hud.Gold, 6); if (branKeeper != null) NpcLine(branKeeper, "If you hear breathing, it's the wind. If the wind's polite, run.", 5);
        }
        void BranLight(int i)
        {
            var b = branRun; if (b == null || b.Flames[i] != null) return; var f = new GameObject("Flames").transform; f.SetParent(Abroad.Here.Root, false); f.position = Bucharest.CandleAt(i); var k = new Kit(); for (int j = 0; j < 3; j++) { float a = j * Mathf.PI * 2 / 3; k.Dome(Shapes.Glow(Shapes.Hex("#FFC05A")), new Vector3(Mathf.Cos(a) * 0.22f, 1.44f, Mathf.Sin(a) * 0.22f), 0.03f, 0.13f, 6, 3); } k.Build(f, "Flames", false, true);
            b.Flames[i] = f; b.Lit++; Sfx("ui_confirmation_002", 0.35f); Haptics.Hit(0.2f); if (b.Lit == 3) Hud.Say("Did he just change rooms?", Hud.Gold, 3); if (b.Lit == 6) Hud.Say("One more. Don't turn round. Do turn round.", Hud.Coral, 3); if (b.Lit >= 7) BranEnd(true, false);
        }
        void BranTick(Vector3 me, float dt)
        {
            var b = branRun; if (b == null) { if (branKeeper != null && BranNight && !InCar && !gunOut && !Hud.Busy && Flat(me - Bucharest.CastleGate).magnitude < 2.8f && Mathf.Abs(SandFeet.Feet - Bucharest.Bran) < 2) { if (Save.First("brancandles")) Hud.Say("The tour's over. There's another one. It isn't in the brochure.", Hud.Gold, 4); JobButton("fire", BranGo, 1, Hud.Gold); } return; }
            if (InCar || dying || b.Him == null || Flat(me - branYard).magnitude > 60) { BranEnd(false, false); return; } if (Speed == 0) return; b.T += dt; int mine = BranRoom(me), his = BranRoom(b.Him.transform.position); var to = Flat(me - b.Him.transform.position); b.Near = to.magnitude;
            // Do you see him? In front of you, and no wall in between.
            var eye = Rig.Cam.transform; var line = b.Him.transform.position + Vector3.up * 1.3f - eye.position; bool front = Vector3.Dot(eye.forward, line.normalized) > 0.74f, open = mine == his || (mine <= 0 || his <= 0) && Flat(me - BranDoor(Mathf.Max(mine, his), true)).magnitude + Flat(b.Him.transform.position - BranDoor(Mathf.Max(mine, his), true)).magnitude < b.Near * 1.12f + 0.4f; b.Seen = front && open;
            if (b.Seen) { b.Him.Play("idle", false, true); if (b.Near < 4 && b.Hush <= 0) { b.Hush = 6; NpcLine(b.Him, new[] { "Good evening. Do carry on.", "I was admiring the curtains.", "You have a very good neck for scarves.", "Don't mind me. I live here." }[b.Lit % 4], 3); } }
            else if (mine >= 0)
            {
                var goal = mine == his ? me : his > 0 ? BranDoor(his, false) : BranDoor(mine, true); if (his == 0 && mine > 0) { var door = BranDoor(mine, false); var d0 = Flat(b.Him.transform.position - door); bool through = mine == 1 ? Mathf.Abs(d0.x) < 0.8f : Mathf.Abs(d0.z) < 0.8f; if (!through) goal = door; } else if (his > 0 && mine != his) { var d0 = Flat(b.Him.transform.position - BranDoor(his, true)); bool through = his == 1 ? Mathf.Abs(d0.x) < 0.8f : Mathf.Abs(d0.z) < 0.8f; if (!through) goal = BranDoor(his, true); }
                var way = Flat(goal - b.Him.transform.position); float pace = 1.25f + b.Lit * 0.24f; if (way.magnitude > 0.05f) { b.Him.transform.position += way.normalized * Mathf.Min(way.magnitude, pace * dt); b.Him.transform.rotation = Quaternion.LookRotation(way); b.Him.Play("walk", false, true); }
            }
            b.Hush -= dt; if (b.Near < 1.05f && mine == his) { BranEnd(false, true); return; } if (b.Near < 5 && Time.frameCount % (b.Near < 2.5f ? 14 : 30) == 0) Haptics.Hit(0.35f);
            int best = -1; float bd = 2; for (int i = 0; i < 7; i++) if (b.Flames[i] == null) { float d = Flat(me - Bucharest.CandleAt(i)).magnitude; if (d < bd && BranRoom(Bucharest.CandleAt(i)) == mine) { bd = d; best = i; } } if (best >= 0) { int c = best; JobButton("fire", () => BranLight(c), 1, Hud.Gold); } else JobButton("light-bulb", null, b.Lit / 7f, b.Near < 5 ? Hud.Coral : Hud.Mint);
            int by = -1; bd = 12; for (int i = 0; i < 7; i++) if (b.Flames[i] != null) { b.Flames[i].localScale = new Vector3(1, 1 + 0.06f * Mathf.Sin(b.T * 17 + i * 2), 1); float d = Flat(me - Bucharest.CandleAt(i)).magnitude; if (d < bd) { bd = d; by = i; } } if (b.Glow != null) { if (by >= 0) b.Glow.transform.position = Bucharest.CandleAt(by) + Vector3.up * 1.7f; b.Glow.intensity = Mathf.MoveTowards(b.Glow.intensity, by >= 0 ? 1.9f + 0.25f * Mathf.Sin(b.T * 13) : 0, dt * 6); }
        }
        void BranEnd(bool won, bool caught)
        {
            var b = branRun; if (b == null) return; branRun = null; if (b.Him != null) { if (won || caught) NpcLine(b.Him, won ? "All seven. Nobody's done all seven since the lady from Cluj." : "Boo.", 4); Destroy(b.Him.gameObject, won || caught ? 4 : 0); if (won) b.Him.Play("victory", false, true); } foreach (var f in b.Flames) if (f != null) Destroy(f.gameObject, won ? 6 : 0); if (b.Glow != null) Destroy(b.Glow.gameObject);
            if (caught) { PlayClip(Resources.Load<AudioClip>("PocketPet/Places/thunder_near"), 0.9f); Haptics.Hit(1); Save[Need.Fun] += 10; Toast(b.Lit + " of 7 candles. He's an actor. Probably."); GainXp(Skill.Fitness, 4); }
            if (won) { bool first = Save.branDay != Save.day; Save.branDay = Save.day; bool best = Save.branBest <= 0 || b.T < Save.branBest; if (best) Save.branBest = b.T; int pay = first ? 900 : 150; Save.money += pay; Sfx("cash_rustle", 0.6f); Save[Need.Fun] += 30; GainXp(Skill.Charisma, 14); GainXp(Skill.Fitness, 10); PlayClip(Resources.Load<AudioClip>("PocketPet/Holiday/cheer"), 0.3f); Toast($"All seven lit in {b.T:0} s{(best ? ", your best" : "")}. The castle pays its debts: ${pay}."); } if ((won || caught) && !Shooting) Save.Write();
        }

        // ---------- The tube ----------

        class TubeRide { public float S, V = 2.5f, T, Lie, Roll, Top; public Vector3 Push; }
        static float[] tubeAlong; static float TubeLen { get { if (tubeAlong == null) { tubeAlong = new float[201]; for (int i = 1; i <= 200; i++) tubeAlong[i] = tubeAlong[i - 1] + (Bucharest.Tube(i / 200f) - Bucharest.Tube((i - 1) / 200f)).magnitude; } return tubeAlong[200]; } }
        static float TubeAt(float s) { float all = TubeLen; if (s >= all) return 1; int i = Array.BinarySearch(tubeAlong, Mathf.Max(0, s)); if (i < 0) i = ~i; i = Mathf.Clamp(i, 1, 200); return (i - 1 + Mathf.InverseLerp(tubeAlong[i - 1], tubeAlong[i], s)) / 200f; }
        bool TubeHold(Vector3 push, bool run, float dt) { if (tubeRide == null) return false; tubeRide.Push = push; return true; }
        void TubeGo() { if (tubeRide != null || Abroad.Here == null) return; if (Speed == 0) SetSpeed(1); You.ResetAll(); gunOut = false; Rooftops.On = null; tubeRide = new TubeRide(); You.Mover = TubeHold; You.Look.Freeze("sitdown"); TubeSeat(1); Rig.Snap(); AirSounds.Under("splash", 0.5f); Hud.Say("Push to lie back and go faster. Lean into the bends, or you'll go up the wall.", Hud.Gold, 4); }
        void TubeSeat(float dt)
        {
            var r = tubeRide; float t = TubeAt(r.S); var a = Bucharest.Tube(t); var d = (Bucharest.Tube(Mathf.Min(1, t + 0.012f)) - Bucharest.Tube(Mathf.Max(0, t - 0.004f))).normalized; var rot = Quaternion.LookRotation(d) * Quaternion.Euler(-r.Lie * 46, 0, r.Roll); var at = a + rot * new Vector3(0, Sim.SitLift - 0.12f, 0); You.transform.SetPositionAndRotation(at, rot); upLast = at; You.InAir = true; Rooftops.Aloft = true; Rooftops.On = null; Abroad.Feet = at.y; if (You.Look.Current != "sitdown") You.Look.Freeze("sitdown"); eyesBack = CameraRig.Clock + 0.2f; Rig.Yaw = Mathf.LerpAngle(Rig.Yaw, Quaternion.LookRotation(Flat(d)).eulerAngles.y, 1 - Mathf.Exp(-dt * 5));
        }
        void TubeTick(Vector3 me, float dt)
        {
            var r = tubeRide; if (r == null) { if (!InCar && !OnLadder && !gunOut && !Hud.Busy && Flat(me - Bucharest.SlideTop).magnitude < 6.5f && Mathf.Abs(SandFeet.Feet - Bucharest.SlideTop.y) < 1.5f) { if (Save.First("galaxytube")) Hud.Say("Fourteen meters up, and the water's thirty-three degrees at the bottom.", Hud.Gold, 4); JobButton("man-running", TubeGo, 1, Hud.Gold); } return; }
            if (InCar || dying || You.Mover != TubeHold) { TubeEnd(false); return; } if (Speed == 0) return; dt = Mathf.Min(dt, 0.1f); r.T += dt; float t = TubeAt(r.S); var d = (Bucharest.Tube(Mathf.Min(1, t + 0.01f)) - Bucharest.Tube(t)).normalized; var on = (Bucharest.Tube(Mathf.Min(1, t + 0.03f)) - Bucharest.Tube(Mathf.Min(1, t + 0.02f))).normalized; float bend = Vector3.Cross(Flat(d).normalized, Flat(on).normalized).y / Mathf.Max(0.4f, TubeLen * 0.02f), right = Vector3.Dot(r.Push, Vector3.Cross(Vector3.up, Flat(d).normalized)); r.Lie = Mathf.Lerp(r.Lie, Mathf.Clamp01(Vector3.Dot(r.Push, Flat(d).normalized)), dt * 4);
            float climb = bend * r.V * r.V * 4.2f, help = Mathf.Clamp(right * Mathf.Sign(bend), -1, 1) * Mathf.Clamp01(Mathf.Abs(bend) * 12); r.Roll = Mathf.Lerp(r.Roll, Mathf.Clamp(-climb, -52, 52) * (1 - 0.4f * Mathf.Max(0, help)), dt * 5); r.V = Mathf.Clamp(r.V + (9.8f * Mathf.Max(0.02f, -d.y) - r.V * r.V * Mathf.Lerp(0.017f, 0.009f, r.Lie) - Mathf.Abs(bend) * r.V * (2.2f - 1.8f * help)) * dt, 2.2f, 16); r.Top = Mathf.Max(r.Top, r.V); r.S += r.V * dt; TubeSeat(dt); NyHum("slide", Mathf.Clamp01(r.V * 0.05f)); JobButton("stopwatch", null, Mathf.Clamp01(r.S / TubeLen), r.V > 9 ? Hud.Gold : Hud.Mint); Save[Need.Fun] += dt * 0.8f; if (r.S >= TubeLen) TubeEnd(true);
        }
        void TubeEnd(bool done)
        {
            var r = tubeRide; if (r == null) return; tubeRide = null; NyHum("slide", 0); if (You.Mover == TubeHold) { You.Mover = null; You.InAir = false; Rooftops.Aloft = false; You.ResetAll(); You.Look.Play("idle"); if (!InCar && Abroad.Here != null && Abroad.Here.Id == "bucharest") SetLow(Bucharest.SlideFoot, 270); } if (!done) return; AirSounds.Under("splash", 0.9f); Haptics.Hit(0.7f); bool best = Save.tubeBest <= 0 || r.T < Save.tubeBest, first = Save.tubeDay != Save.day; if (best) Save.tubeBest = r.T; Save.tubeDay = Save.day; Save[Need.Fun] += first ? 22 : 8; Save[Need.Hygiene] += 12; GainXp(Skill.Fitness, first ? 8 : 3); Toast($"{r.T:0.0} s, {r.Top * 3.6f:0} km/h{(best ? ", your best" : "")}. A hundred people saw your landing."); if (!Shooting) Save.Write();
        }

        // ---------- The road over the mountains ----------

        class PassClimb { public RaceLine Line; public float From, S, T, Away, Done = -1; public RectTransform Ui; public Text Big, Msg; public float Best; }
        static RaceLine passLine; static float passFrom; static Vector3 PassGate => Bucharest.U3(412, 0, -8);
        static RaceLine PassWay() { if (passLine == null && Bucharest.PassLine != null) { var c = new List<Vector3>(); foreach (var p in Bucharest.PassLine) c.Add(new Vector3(p.x, 0, p.y)); passLine = RaceLine.Of(c, 0); passFrom = (Flat(PassGate - passLine.At(0))).magnitude; } return passLine; }
        void PassBegin()
        {
            var way = PassWay(); if (way == null || passClimb != null) return; var p = passClimb = new PassClimb { Line = way, S = passFrom, From = passFrom }; p.Ui = Ui.Rect("Mountain drive", Hud.Safe); Ui.Stretch(p.Ui); var top = new Vector2(0.5f, 1); p.Big = Lit(p.Ui, "", 74, Color.white, top, new Vector2(0, -96), new Vector2(900, 110)); p.Big.fontStyle = FontStyle.Italic; p.Msg = Lit(p.Ui, "", 32, Hud.Gold, top, new Vector2(0, -168), new Vector2(900, 50)); raceLine = way; NightWay(p.S); Sfx("ui_confirmation_002", 0.9f); Hud.Say(Save.passBest > 0 ? "The clock's running. " + PassTime(Save.passBest) + " to beat." : "The clock's running. Up to the lake. Bears have right of way.", Hud.Gold, 4);
        }
        static string PassTime(float t) => $"{(int)t / 60}:{t % 60:00.0}";
        void PassBorrow() { if (passLoan == null || InCar) return; var loan = passLoan; passLoan = null; if (renting) ReturnRental(); rentHome = MyCar; rental = loan; rental.Bumped += v => { Sfx("ui_error_004", 0.5f); Buzz(); }; MyCar = rental; renting = true; EnterCar(); if (passMan != null) NpcLine(passMan, "Third gear sticks. Fourth's a rumor. Go through the gate and don't look down till the lake.", 5); }
        void PassTick(Vector3 me, float dt, Abroad.Land land)
        {
            var p = passClimb; float far = Flat(me - PassGate).magnitude; if (p == null)
            {
                if (far > 260) { if (passLoan != null) TougeDrop(ref passLoan); return; } if (far > 200) return; if (passLoan == null && !(renting && rental != null) && Time.time > passNext) { passNext = Time.time + 2; var like = Array.Find(Car.Lineup, m => m.Name == "Sprinter Trueno AE86") ?? Car.Lineup[6]; var spec = like.Copy(); spec.Paint = "#B8322E"; passLoan = Car.Spawn(transform, spec, Bucharest.U3(400, 0, -1.2f), 90); if (BlenderCar.Is(like.Kit)) BlenderCar.ApplyKit(passLoan, RaceKit, null); passLoan.Player = false; passLoan.Running = false; passLoan.Stop(); passLoan.SetUpSound(); passLoan.Fuel = 100; }
                if (InCar && MyCar != null) { var c = MyCar.transform.position; if (!OnMoto && MyCar.Speed > 3 && Mathf.Abs(c.x - PassGate.x) < 3.5f && Mathf.Abs(c.z - PassGate.z) < 6 && Vector3.Dot(MyCar.transform.forward, Vector3.right) > 0.5f) PassBegin(); }
                else if (passLoan != null && !gunOut && !Hud.Busy && Flat(me - passLoan.transform.position).magnitude < 3.4f) { if (Save.First("passcar")) Hud.Say("The keys are in it. The keys are always in it.", Hud.Gold, 4); JobButton("key", PassBorrow, 1, Hud.Gold); } return;
            }
            if (p.Done >= 0) { p.Done += dt; if (p.Done > 6 || !InCar) PassEnd(); return; } if (!InCar || MyCar == null || land == null) { PassEnd(); return; } if (Speed == 0) return; p.T += dt; p.S = Mathf.Max(p.S, p.Line.Find(MyCar.transform.position, p.S, out float off)); p.Away = off > 14 ? p.Away + dt : 0; string clock = PassTime(p.T); if (p.Big.text != clock) p.Big.text = clock; float end = p.Line.Length - 14; string say = p.Away > 1.5f ? "Back to the road!  " + Mathf.CeilToInt(14 - p.Away) : Mathf.Max(0, Mathf.RoundToInt((end - p.S) / 50) * 50).ToString("N0") + " m to the lake"; if (p.Msg.text != say) { p.Msg.text = say; p.Msg.color = p.Away > 1.5f ? Hud.Coral : Hud.Gold; } if (Time.time > nightWayAt) { nightWayAt = Time.time + 0.15f; raceLine = p.Line; NightWay(p.S); }
            if (p.Away > 14 || Flat(MyCar.transform.position - PassGate).magnitude < 60 && p.T > 90) { Hud.Say("The mountain wins this one. It's had practice.", Hud.Coral, 4); PassEnd(); return; } if (p.S < end) return;
            float par = (p.Line.Length - p.From) / 19; bool best = Save.passBest <= 0 || p.T < Save.passBest, first = Save.passDay != Save.day; if (best) Save.passBest = p.T; Save.passDay = Save.day; int pay = !first ? 0 : p.T < par * 0.8f ? 4000 : p.T < par ? 2000 : 600; p.Done = 0; p.Big.color = p.T < par ? Hud.Mint : Color.white; p.Msg.text = p.T < par * 0.8f ? "Two thousand meters up. Nobody's done it faster." : p.T < par ? "The lake! That was quick." : "The lake. You looked at the view. Good."; if (nightWay != null) nightWay.enabled = false; Sfx("jingle_skill", 0.7f); Haptics.Hit(0.6f); if (pay > 0) Earn(pay, "Up the mountain road"); Save[Need.Fun] += first ? 28 : 12; GainXp(Skill.Driving, p.T < par ? 40 : 18); if (best) Toast(PassTime(p.T) + ", your best time to the top."); if (!Shooting) Save.Write();
        }
        void PassEnd() { var p = passClimb; if (p == null) return; passClimb = null; if (p.Ui != null) Destroy(p.Ui.gameObject); raceLine = null; if (nightWay != null) nightWay.enabled = false; }

        // ---------- The fountains ----------

        void FountainTick(Vector3 me, float dt, Abroad.Land land, float m)
        {
            float near = Flat(me - Bucharest.FountainsAt).magnitude; bool on = m >= 21 * 60 && m < 23 * 60 && near < 170 && !InCar || fountainJets != null && m >= 21 * 60 && m < 23 * 60 && near < 200; if (!on) { FountainEnd(); return; }
            if (fountainJets == null)
            {
                fountainJets = new Transform[26]; string[] c = { "#5AC8FF", "#FF6AB4", "#FFD25A", "#8AFFB4" }; for (int i = 0; i < 26; i++) { var go = new GameObject("Jet").transform; go.SetParent(land.Root, false); float a = i < 16 ? i * Mathf.PI / 8 + 0.2f : (i - 16) * Mathf.PI / 5, r = i < 16 ? 10.4f : 4.2f; go.position = Bucharest.FountainsAt + new Vector3(Mathf.Cos(a) * r, 0.7f, Mathf.Sin(a) * r); var k = new Kit(); var w = Shapes.Glow(Shapes.Hex(c[i % 4])); k.Cyl(w, Vector3.zero, 0.09f, 1, 7, true, 1, 0.03f); for (int j = 0; j < 5; j++) { float b = j * Mathf.PI * 0.4f; k.Tube(w, new Vector3(0, 0.97f, 0), new Vector3(Mathf.Cos(b) * 0.3f, 0.86f, Mathf.Sin(b) * 0.3f), 0.025f, 4, false); } k.Build(go, "Jet", false, true); fountainJets[i] = go; }
                var s = new GameObject("Fountain music"); s.transform.SetParent(land.Root, false); fountainSong = s.AddComponent<AudioSource>(); fountainSong.clip = Resources.Load<AudioClip>("PocketPet/Radio/waltz"); fountainSong.loop = true; fountainSong.spatialBlend = 0; fountainSong.volume = 0; fountainSong.Play(); if (Save.First("bucfountains")) Hud.Say("Nine o'clock. Everybody stops walking.", Hud.Gold, 3); Save[Need.Fun] += 10;
            }
            float t = Time.time; for (int i = 0; i < 26; i++) { if (fountainJets[i] == null) continue; float beat = t * Mathf.PI * 2 / 0.52f / 3, high = i < 16 ? 2 + 4 * Mathf.Pow(Mathf.Abs(Mathf.Sin(beat * 0.5f + i * Mathf.PI / 8)), 1.5f) : 6 + 6 * Mathf.Abs(Mathf.Sin(beat * 0.25f + i % 2)); var q = fountainJets[i].localScale; q.y = Mathf.Lerp(q.y, high, dt * 5); fountainJets[i].localScale = new Vector3(1, q.y, 1); fountainJets[i].rotation = Quaternion.Euler(Mathf.Sin(beat * 0.25f + i) * 9, 0, Mathf.Cos(beat * 0.25f + i) * 9); } if (fountainSong != null) fountainSong.volume = Mathf.MoveTowards(fountainSong.volume, Mathf.InverseLerp(110, 15, near) * (InCar ? 0.2f : 0.5f), dt * 0.4f);
        }
        void FountainEnd() { if (fountainJets == null) return; foreach (var j in fountainJets) if (j != null) Destroy(j.gameObject); fountainJets = null; if (fountainSong != null) Destroy(fountainSong.gameObject); fountainSong = null; }

        // ---------- Wiring ----------

        static Shuttle MakeRoses() => new Shuttle
        {
            W = Bucharest.U3(-179.1f, Bucharest.Low, 572), E = Bucharest.U3(-92.9f, Bucharest.Low, 572), HalfX = 5.6f, HalfZ = 1.5f, Deck = Bucharest.Low + 1.62f, Top = 7, First = "roseboat", Hello = "\"Island of Roses,\" says the captain. \"Forty kinds. My wife can name them. I just steer.\"", ArriveW = "The island. Smell that. That's all forty of them at once.", ArriveE = "Back on the big shore. The Press House is the tall one with the star missing.", Holes = new[] { new Rect(-0.6f, -0.5f, 1.2f, 1) }, Draw = root => WoodBoat(root, "#F4F1E8", "#C8486A", "Nea Costel")
        };
        void WireBucharest(Abroad.Land land)
        {
            Aurelia.DoorSpot At(Vector3 thing, Vector3 stand, float face) => new Aurelia.DoorSpot { Door = thing, Stand = stand, Face = face, Ok = true };
            var w = Bucharest.U3(506, Bucharest.Bran + 0.05f, -318.4f); var a = SpotThing(land.Root, "branwell", "The well with a secret", At(w + new Vector3(0, 0.9f, 2), w, 0), new Vector3(1.8f, 1.4f, 1.6f)); a.Add(new Act { Name = "Drop a coin in", Minutes = 5, Main = Need.Fun, Gain = 18, Cost = 1, Trains = Skill.Creativity, Xp = 5, Anim = "pickup", Line = "They say there's a tunnel down there, and a lift, and once a queen who used both.", Done = "You counted to six. Then something said thank you." });
            var l = Bucharest.LakeAt; var b = SpotThing(land.Root, "balealake", "The lake in the clouds", At(l + new Vector3(0, 0.6f, 2.6f), l, 0), new Vector3(2, 1.2f, 1)); b.Add(new Act { Name = "Put a hand in", Minutes = 5, Main = Need.Energy, Gain = 14, Also = new[] { (Need.Fun, 12f) }, Trains = Skill.Fitness, Xp = 6, Anim = "pickup", Line = "It was ice until June. It'll be ice again by October.", Done = "You can't feel your fingers. You've never been so awake." });
        }
        void BucharestTick()
        {
            var land = Abroad.Here; if (land == null || land.Id != "bucharest" || !land.Built || land.Root == null) { if (branRun != null || tubeRide != null || passClimb != null || roseBoat != null || branKeeper != null || passMan != null || tubeMan != null || passLoan != null || fountainJets != null) BucharestGone(); return; }
            float dt = Time.deltaTime, m = Save.minute; var me = InCar ? MePos : You.transform.position; bool day = m >= 8 * 60 && m < 21 * 60; ShuttleTick(ref roseBoat, MakeRoses, land, me, dt);
            void Stand(ref Avatar a, bool here, Vector3 at, float yaw, string model, int hair, int top, int bottom, string name) { float far = Flat(me - at).magnitude; if (a == null && here && far < 80) { a = Avatar.Spawn(land.Root, model, 1, hair, top, bottom, name); a.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); a.Play("idle", false, true); } else if (a != null && (!here || far > 130)) { Destroy(a.gameObject); a = null; } }
            Stand(ref branKeeper, BranNight || branRun != null, Bucharest.CastleGate + new Vector3(2.2f, 0, 0.6f), 200, "OldClassy_Male", 6, 7, 7, "The night porter"); Stand(ref passMan, day, Bucharest.U3(403.4f, 0.05f, 1.6f), 200, "Casual_Bald", 1, 4, 5, "Nea Gigi"); Stand(ref tubeMan, true, Bucharest.SlideTop + new Vector3(3, 0, 4), 250, "Casual3_Male", 2, 3, 3, "The lifeguard"); BranTick(me, dt); TubeTick(me, dt); PassTick(me, dt, land); FountainTick(me, dt, land, m); BaseTick(me, dt);
        }
        void BucharestGone()
        {
            BranEnd(false, false); TubeEnd(false); PassEnd(); BaseEnd(); ShuttleGone(ref roseBoat); FountainEnd(); if (passLoan != null) TougeDrop(ref passLoan); foreach (var a in new[] { branKeeper, passMan, tubeMan }) if (a != null) Destroy(a.gameObject); branKeeper = passMan = tubeMan = null;
        }

        // ---------- The tour's pictures ----------

        IEnumerator BucharestShots(Func<string, Vector3, Vector3, float, float, IEnumerator> look, Action<string, bool> test, Func<string, float, IEnumerator> snap)
        {
            Vector3 W(float x, float y, float z) => Bucharest.U3(x, y, z); yield return look("parliament", W(-290, 30, -146), W(-520, 40, -146), 62, 17.5f); yield return look("parliament-hall", W(-478, 13.7f, -146), W(-520, 18, -146), 74, 12); yield return look("lipscani-night", W(-55, 1.8f, 30), W(-55, 4, -60), 74, 21.5f); yield return look("beer-hall", W(-62, 1.8f, -76), W(-82, 3, -72), 78, 19); yield return look("manucs-inn", W(-64, 1.8f, 12), W(-90, 4, 14), 78, 18.5f); yield return look("athenaeum", W(42, 2, 92), W(42, 12, 180), 68, 10); yield return look("village", W(-300, 14, 400), W(-240, 0, 470), 65, 9); yield return look("therme", W(470, 2, 140), W(520, 5, 220), 80, 12); yield return look("bran", W(420, 34, -230), W(500, 58, -320), 44, 18); yield return look("bran-night", W(501, 52, -356), W(501, 60, -330), 74, 22); yield return look("the-pass", W(620, 110, -300), W(800, 70, -380), 64, 9);
            IEnumerator Play(float seconds) { for (float t = 0; t < seconds; t += Time.deltaTime) yield return null; } IEnumerator Until(Func<bool> done, float limit) { for (float t = 0; t < limit && !done(); t += Time.deltaTime) yield return null; }
            Hud.Root.gameObject.SetActive(true); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Cam.fieldOfView = 60; SetSpeed(1); int money = Save.money, minute = (int)Save.minute; Save.money = Mathf.Max(Save.money, 5000); IEnumerator Stand(Vector3 at, float yaw, Rooftops.Deck on = null) { if (on == null) SetLow(at, yaw); else { You.ResetAll(); at.y = on.Y; You.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); Rooftops.On = on; Rooftops.Aloft = true; upLast = at; Rig.Yaw = yaw; Rig.Snap(); } Abroad.Stream(You.transform.position, true); yield return Play(0.6f); }
            // Seven candles.
            Save.minute = 22 * 60; Save.branBest = 0; Save.branDay = -1; yield return Stand(Bucharest.CastleGate, 0); test($"at the gate ({SandFeet.Feet:0.0})", Town.Walkable(You.transform.position) && Mathf.Abs(SandFeet.Feet - Bucharest.Bran) < 0.6f); yield return Until(() => branKeeper != null, 6); test("the porter's awake", branKeeper != null); BranGo(); test("the door's shut behind you", branRun != null);
            if (branRun != null) { yield return Stand(Bucharest.CourtAt, 20); var was = branRun.Him.transform.position; Rig.Yaw = 180; yield return Play(4); test($"he comes while you look away ({(branRun != null ? Flat(branRun.Him.transform.position - was).magnitude : 0):0.0} m)", branRun != null && Flat(branRun.Him.transform.position - was).magnitude > 2); if (branRun != null) { var d = Flat(branRun.Him.transform.position - You.transform.position); Rig.Yaw = Quaternion.LookRotation(d).eulerAngles.y; Rig.Snap(); yield return Play(0.4f); if (branRun != null) { was = branRun.Him.transform.position; yield return Play(1.5f); test("and stops when you look", branRun != null && Flat(branRun.Him.transform.position - was).magnitude < 0.3f); yield return snap("2670-the-count", 0.05f); } } foreach (int i in new[] { 6, 1, 0, 2, 3, 4, 5 }) { if (branRun == null) break; var c = Bucharest.CandleAt(i); var by = c + (branYard - c).normalized * 1.1f; if (!Town.Walkable(new Vector3(by.x, 0, by.z))) by = c + Vector3.back * 1.1f; yield return Stand(by, 0); test("room by candle " + (i + 1), Town.Walkable(You.transform.position)); if (branRun != null) { branRun.Him.transform.position = Bucharest.CountAt; BranLight(i); } if (i == 0) yield return snap("2671-candles", 0.05f); } test("all seven lit", branRun == null && Save.branDay == Save.day); }
            // The tube.
            Save.minute = 14 * 60; Save.tubeBest = 0; var tower = Rooftops.Decks.Find(q => Mathf.Abs(q.Y - Bucharest.SlideH) < 0.5f && q.Area.Contains(new Vector2(Bucharest.SlideTop.x, Bucharest.SlideTop.z))); test("the slide tower has a deck", tower != null); if (tower != null) { yield return Stand(Bucharest.SlideTop, 270, tower); TubeGo(); test("off you go", tubeRide != null); yield return Until(() => tubeRide == null || tubeRide.S > TubeLen * 0.45f, 150); yield return snap("2672-the-tube", 0.02f); yield return Until(() => tubeRide == null, 300); test($"down in {Save.tubeBest:0.0} s", tubeRide == null && Save.tubeBest > 3 && Town.Walkable(You.transform.position)); }
            // The mountain road: the gate, the bends, the lake.
            Save.minute = 10 * 60; Save.passBest = 0; Save.passDay = -1; yield return Stand(W(397, 0, 2), 90); yield return Until(() => passLoan != null, 8); test("the red one's there", passLoan != null); PassBorrow(); test("you're in it", InCar && renting); if (InCar && PassWay() != null) { yield return Play(0.5f); MyCar.Drive(W(405, 0, -8), Quaternion.Euler(0, 90, 0), 8, false); PassBegin(); test("the clock runs", passClimb != null); var bot = new RaceDriver(MyCar, passLine, MyCar.Spec.Accel, MyCar.Spec.TopSpeed, 0.9f, 0, null) { S = passFrom }; bot.Facing(90); bool shot = false; float worst = 0; for (float t = 0; t < 420 && passClimb != null && passClimb.Done < 0; t += Time.deltaTime) { if (Time.deltaTime > 0) bot.Step(Mathf.Min(Time.deltaTime, 0.1f), true); worst = Mathf.Max(worst, MyCar.transform.position.y - Abroad.H(MyCar.transform.position.x, MyCar.transform.position.z)); if (!shot && passClimb != null && passClimb.S > passLine.Length * 0.55f) { shot = true; yield return snap("2673-up-the-pass", 0.02f); } yield return null; } test($"up at the lake in {PassTime(Save.passBest)}", Save.passBest > 0); yield return snap("2674-the-top", 0.05f); PassEnd(); if (InCar) ReturnRental(); }
            // The boat to the roses.
            yield return Stand(W(-83.6f, 0, 572), 270); yield return Until(() => roseBoat != null, 10); test("the boat's there", roseBoat != null && Town.Walkable(You.transform.position)); if (roseBoat != null) { roseBoat.S = 1; roseBoat.V = 0; roseBoat.Wait = 12; yield return null; if (roseBoat != null) ShuttleStep(roseBoat, You.transform.position, new Vector3(roseBoat.E.x + roseBoat.HalfX - 0.9f, roseBoat.Deck, roseBoat.E.z), false); yield return Until(() => roseBoat != null && roseBoat.Riding, 12); test("aboard", roseBoat != null && roseBoat.Riding); ShuttleSkip(roseBoat, 0.6f, 5, true); yield return Play(0.6f); yield return snap("2675-to-the-roses", 0.05f); yield return Until(() => roseBoat == null || roseBoat.S <= 0, 40); if (roseBoat != null) ShuttleStep(roseBoat, You.transform.position, new Vector3(roseBoat.W.x - roseBoat.HalfX - 1.6f, 0.05f, roseBoat.W.z), true); yield return Until(() => roseBoat == null || !roseBoat.Riding, 12); yield return Play(0.4f); test("ashore on the island", Town.Walkable(You.transform.position)); }
            // The fountains at nine.
            Save.minute = 21.2f * 60; yield return Stand(Bucharest.FountainsAt + new Vector3(0, 0, 22), 180); yield return Play(3); test("the fountains dance", fountainJets != null); yield return snap("2676-fountains", 0.05f);
            // Off the high things.
            Save.minute = 11 * 60; Save.leapBest = 0; Save.leapDay = -1; foreach (var (deck, way, name) in new[] { (Bucharest.ParlTop, Vector3.right, "2677-off-the-palace"), (Bucharest.HotelTop, Vector3.back, "2678-off-the-hotel"), (Bucharest.PressTop, Vector3.back, "2679-off-the-press-house") }) { test(name + " has a deck", deck != null); if (deck == null) continue; var r = deck.Area; var p = new Vector3(way.x > 0 ? r.xMax - 1 : r.center.x + 1.5f, 0, way.z < 0 ? r.yMin + 1 : r.center.y + 4); yield return Stand(p, Quaternion.LookRotation(way).eulerAngles.y, deck); test("there's room at the edge", deck.Open(You.transform.position)); BaseGo(way); test("you jumped", baseRun != null); yield return Play(1.6f); yield return snap(name, 0.05f); if (baseRun != null) BaseOpen(); yield return Until(() => baseRun == null, 400); test("you came down somewhere you can stand" + (baseRun != null ? " (still in the air)" : $" ({You.transform.position}, feet {Abroad.Feet:0.0})"), baseRun == null && (Rooftops.On != null || Town.Walkable(You.transform.position))); }
            Save.money = money; Save.minute = minute;
        }
    }
}
