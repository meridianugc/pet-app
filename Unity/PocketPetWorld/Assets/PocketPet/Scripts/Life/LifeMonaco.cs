using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// The race through Monaco's streets. In the evening the grid fills up by the start line; walk or drive up, pay the
    /// entry and a team puts you in one of theirs: three laps, five others, through the hairpin, the tunnel and round the
    /// harbor. The streets are in CityMonaco.cs. The forest track in the Alps races the same way (LifeGarmisch.cs). The casino's tables are wired up here too.
    public partial class Life
    {
        enum LapPhase { Off, Line, Go, After }
        class LapRival { public string Name, Tint; public Car Car; public RaceDriver At; public int Slot; public bool Home; }
        LapPhase lapPhase; readonly List<LapRival> lapRivals = new List<LapRival>(); RaceLine lapLine; Car lapCar, lapOld; bool lapRent; float lapMine, lapT, lapAway, lapNext; int lapCount, lapPlace; Vector3 lapFrom; Quaternion lapTurn;
        RectTransform lapUi, lapMe; Text lapBig, lapMsg; readonly List<RectTransform> lapDots = new List<RectTransform>(); RaceDriver lapBot; internal bool LapBot;
        Transform monacoWheel, monacoBall;
        bool LapOn => lapPhase != LapPhase.Off; bool LapHeld => lapPhase == LapPhase.Line;

        const int LapMySlot = 3; const float LapRunIn = 44, LapRunOut = 150;       // meters before the line, and after the flag

        /// A race of laps from a grid: where, which way it heads, who's in it, what it pays.
        class LapPlace
        {
            public string Land, Title, Act, Shut, Won, Car, Paint, Where; public Vector3 Start, Desk; public float Yaw, DeskFace; public int Laps, Fee, From, To; public int[] Prize; public bool Ring, Solo, Open; public float Grip = 1; public string[] Says;       // Solo: only the clock. Open: ends somewhere else than it starts. Grip: what snow and ice leave you
             public Func<IEnumerable<Vector3>> Round;       // the corners of one lap, without the line itself
            public (string name, string tint, string car, string paint, float edge)[] Field; public Vector3 Way => Quaternion.Euler(0, Yaw, 0) * Vector3.forward;
        }
        static readonly LapPlace lapMonaco = new LapPlace
        {
            Land = "riviera", Title = "Monaco street race", Act = "Race tonight  ·  $1,000", Shut = "The streets close for the race at 5 in the evening", Won = "You won in Monaco!", Car = "720S", Paint = "#E8762C", Start = new Vector3(-6000 + Riviera.LineX, 0, -15400 + Riviera.LineZ), Desk = new Vector3(-1, 0, 7.6f), Yaw = 90, Laps = 3, Fee = 1000, From = 17, To = 25, Prize = new[] { 40000, 15000, 6000 }, Round = MonacoRound, Field = new[] { ("Laurent", "#4F8BFF", "911 GT3 RS", "#1F4E8C", 0.985f), ("Bianchi", "#FF4B3A", "F40", "#C8322E", 1f), ("Ines", "#F2C230", "Aventador SVJ", "#F2C230", 0.96f), ("Falk", "#8CF08C", "NSX", "#3FA34D", 0.93f), ("Whitcombe", "#FFFFFF", "GT", "#F2F4F6", 0.9f) }
        };
        static IEnumerable<Vector3> MonacoRound() { for (int i = 1; i < Riviera.Lap.Length - 1; i++) yield return Riviera.LapAt(i); }
        LapPlace lapOf = lapMonaco; LapPlace[] lapPlaces; int LapCount => lapOf.Laps; int LapFee => lapOf.Fee; int[] LapPrize => lapOf.Prize; (string name, string tint, string car, string paint, float edge)[] LapField => lapOf.Field; int LapDay { get => lapOf.Ring ? Save.ringDay : Save.lapDay; set { if (lapOf.Ring) Save.ringDay = value; else Save.lapDay = value; } }
        bool LapHere() { if (Abroad.Here == null) return false; if (lapKeep && lapOf.Land == Abroad.Here.Id) return true; foreach (var p in lapPlaces ??= new[] { lapMonaco, lapForest, lapDunes, lapModena, lapIce }) if (p.Land == Abroad.Here.Id) { lapOf = p; return true; } return false; }
        Vector3 LapStart => lapOf.Start;
        bool LapHours => Save.minute >= lapOf.From * 60 && Save.minute < lapOf.To * 60 || Save.minute < (lapOf.To - 24) * 60;
        string LapBlocked(LifeSave s) => LapOn ? "You're in it" : !LapHours ? lapOf.Shut : LapDay == s.day ? "One race a day. Come back tomorrow" : lapRivals.Count < LapField.Length ? "They're still rolling onto the grid" : null;

        void WireMonaco(Abroad.Land land)
        {
            WireLap(land, lapMonaco);
            foreach (var pair in Riviera.Tables)
            {
                var d = pair.Value; var thing = SpotThing(land.Root, "monaco" + pair.Key, pair.Key == "cards" ? "Blackjack" : pair.Key == "wheel" ? "Roulette" : "Slot machine", d, new Vector3(2, 1.6f, 1.4f));
                if (pair.Key == "cards") { thing.Add(new Act { Name = "Play blackjack", Minutes = 0, Line = "Bonsoir. Deal me in.", OnDone = l => l.OpenBlackjack(false) }); thing.Add(new Act { Name = "High stakes", Minutes = 0, Line = "The good chips, please.", OnDone = l => l.OpenBlackjack(true) }); }
                else if (pair.Key == "wheel") thing.Add(new Act { Name = "Play roulette", Minutes = 0, Line = "Faites vos jeux !", Blocked = s => rouletteSpinning ? "The wheel's spinning" : null, OnDone = l => l.RouletteDial() });
                else thing.Add(new Act { Name = "Play the slots", Minutes = 0, Line = "One pull. Maybe two.", OnDone = l => l.OpenSlots() });
            }
            (monacoWheel, monacoBall) = Riviera.SpinningWheel(land.Root);
        }

        void WireLap(Abroad.Land land, LapPlace p)
        {
            var at = p.Start + p.Desk; at.y = Abroad.H(at.x, at.z);
            var t = SpotThing(land.Root, land.Id == "riviera" ? "monacorace" : "race" + land.Id, "Race control", new Aurelia.DoorSpot { Door = at, Stand = at + Quaternion.Euler(0, p.DeskFace, 0) * Vector3.back * 1.2f, Face = p.DeskFace, Ok = true }, new Vector3(1.6f, 2, 0.6f)); t.Add(new Act { Name = p.Act.Replace("  ", " "), Minutes = 1, Cost = p.Fee, Line = "Which one's mine?", Blocked = s => LapHere() ? LapBlocked(s) : "Not here", OnDone = l => l.LapGo() });
        }

        /// The dash button when you roll up to the grid.
        bool LapAction(out string text, out Action act)
        {
            text = null; act = null; if (LapOn || !LapHere() || Mathf.Abs(MyCar.Speed) > 0.8f || Flat(MyCar.transform.position - LapStart).magnitude > 45) return false;
            var no = LapBlocked(Save); text = no ?? lapOf.Act; if (no == null) act = () => { if (!CanBuy(Save, LapFee)) { Toast(ShortBy(Save, LapFee), true); return; } Spend(LapFee, "Race entry"); LapGo(); }; return true;
        }

        Vector3 LapSlot(int slot, out float s, out float lat) { s = LapRunIn - 7 - slot * 7; lat = slot % 2 == 0 ? -2.6f : 2.6f; var p = LapStart - lapOf.Way * (7 + slot * 7) + RaceLine.Right(lapOf.Way) * lat; p.y = Town.GroundY(p.x, p.z, 0); return p; }

        Car LapSpawn(string model, string paint, int slot)
        {
            var like = Array.Find(Car.Lineup, m => m.Name == model) ?? Car.Lineup[6]; var at = LapSlot(slot, out _, out _); var spec = like.Copy(); spec.Paint = paint; spec.Loud = 1.1f; var c = Car.Spawn(transform, spec, at, lapOf.Yaw);
            if (BlenderCar.Is(like.Kit)) BlenderCar.ApplyKit(c, RaceKit, null); c.Player = false; c.Running = false; c.Stop(); c.SetUpSound(); if (lapOf.Grip < 1) RallyDress(c, slot + 1); return c;
        }

        /// Against a real car they pull the way it does, a little softer or sharper: always a race.
        static CarPower RacePull(Car.Model mine, float accel, ref float top) { if (!mine.Real) return null; var like = mine.Copy(); like.Pace *= Mathf.Sqrt(Mathf.Clamp(accel / Mathf.Max(mine.Accel, 0.1f), 0.2f, 4)); top = like.Power.Top; return like.Power; }

        void LapClear() { foreach (var r in lapRivals) if (r.Car != null) { Car.All.Remove(r.Car); Destroy(r.Car.gameObject); } lapRivals.Clear(); }

        void LapTick()
        {
            if (lapPhase != LapPhase.Off) { LapRun(); return; }
            if (Town == null || !LapHere()) { if (lapRivals.Count > 0) LapClear(); return; }
            var me = InCar && MyCar != null ? MyCar.transform.position : You.transform.position; float far = Flat(me - LapStart).magnitude; bool open = LapHours && LapDay != Save.day;
            if (lapRivals.Count > 0 && (far > 260 || !open && far > 60)) { LapClear(); return; }
            // The others roll up one at a time, so it never costs a frame anybody would notice.
            if (!open || far > 190 || lapRivals.Count >= LapField.Length || Time.time < lapNext) return;
            lapNext = Time.time + 0.6f; int i = lapRivals.Count, slot = i < LapMySlot ? i : i + 1; var f = LapField[i]; var r = new LapRival { Name = f.name, Tint = f.tint, Slot = slot, Car = LapSpawn(f.car, f.paint, slot) }; r.Car.Ai = true; r.Car.Drive(LapSlot(slot, out _, out _), Quaternion.Euler(0, lapOf.Yaw, 0), 0, false); lapRivals.Add(r);
        }

        void LapGo()
        {
            if (LapOn || !LapHere() || lapRivals.Count < LapField.Length) return;
            var corners = new List<Vector3> { LapStart - lapOf.Way * LapRunIn }; for (int n = 0; n < LapCount; n++) corners.AddRange(lapOf.Round()); if (!lapOf.Open) corners.Add(LapStart + lapOf.Way * LapRunOut); lapLine = RaceLine.Of(corners, 0);
            // A team car for the night. Yours waits where you left it.
            if (InCar) { MyCar.Stop(); lapFrom = MyCar.transform.position; lapTurn = MyCar.transform.rotation; ExitCar(); if (InCar) return; } else { lapFrom = Vector3.zero; }
            lapOld = MyCar; lapRent = renting; if (lapOld != null && lapFrom != Vector3.zero) lapOld.gameObject.SetActive(false);
            lapCar = LapSpawn(lapOf.Car, lapOf.Paint, LapMySlot); lapCar.Fuel = 100; lapCar.Bumped += v => { Sfx("ui_error_004", 0.4f); Buzz(); }; MyCar = lapCar; renting = true; EnterCar(); MyCar.Stop(); MyCar.NitroLeft = MyCar.NitroCap; reverseGear = false;
            LapSlot(LapMySlot, out lapMine, out _); lapPhase = LapPhase.Line; lapT = lapAway = 0; lapCount = 4; lapPlace = LapMySlot + 1; if (!LapSolo) LapDay = Save.day; var mine = MyCar.Spec;
            for (int i = 0; i < lapRivals.Count; i++) { var r = lapRivals[i]; float edge = LapField[i].edge; LapSlot(r.Slot, out float s, out float lat); r.Home = false; float accel = Mathf.Lerp(r.Car.Spec.Accel, mine.Accel * edge, 0.8f), fast = Mathf.Lerp(r.Car.Spec.TopSpeed, mine.TopSpeed * edge, 0.8f); var pull = RacePull(mine, accel, ref fast); r.Car.Running = true; r.At = new RaceDriver(r.Car, lapLine, accel, fast, Mathf.Lerp(0.7f, 1.05f, Mathf.InverseLerp(0.9f, 1, edge)) * lapOf.Grip, lat, pull) { S = s }; }
            lapBot = LapBot ? new RaceDriver(MyCar, lapLine, mine.Accel, mine.TopSpeed, 1.15f * lapOf.Grip, 2.6f, mine.Real ? mine.Power : null) { S = lapMine } : null; LapBar(); LapWay(); RallyWrite();
        }

        void LapBar()
        {
            if (lapUi != null) Destroy(lapUi.gameObject); lapUi = Ui.Rect("Street race", Hud.Safe); Ui.Stretch(lapUi); var top = new Vector2(0.5f, 1); lapMsg = Lit(lapUi, "", 34, Color.white, top, new Vector2(0, -142), new Vector2(900, 50)); lapBig = Lit(lapUi, "", 110, Color.white, top, new Vector2(0, -200), new Vector2(1200, 170)); lapBig.fontStyle = FontStyle.Italic;
            var track = Ui.Panel("Track", lapUi, new Color(0.05f, 0.06f, 0.1f, 0.6f), false, 5f); track.raycastTarget = false; Ui.Place(track.rectTransform, top, top, new Vector2(0, -92), new Vector2(560, 40)); for (int i = 1; i < LapCount; i++) { var bar = Ui.Panel("Lap", track.transform, new Color(1, 1, 1, 0.35f)); bar.sprite = null; bar.raycastTarget = false; Ui.Place(bar.rectTransform, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(18 + 524f * i / LapCount, 0), new Vector2(3, 28)); }
            RectTransform Dot(Color c, float size) { var h = Ui.Rect("Holder", track.transform); Ui.Place(h, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(18, 0), Vector2.zero); var d = Ui.Panel("Car", h, c, true); d.type = Image.Type.Simple; d.raycastTarget = false; Ui.Place(d.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size)); return h; }
            lapDots.Clear(); foreach (var r in lapRivals) lapDots.Add(Dot(Shapes.Hex(r.Tint), 14)); lapMe = Dot(Hud.Mint, 22);
        }

        void LapWay() { raceLine = lapLine; NightWay(lapMine); }
        static string LapNth(int n) => n == 1 ? "1st" : n == 2 ? "2nd" : n == 3 ? "3rd" : n + "th";

        void LapRun()
        {
            float dt = Time.deltaTime; if (dt <= 0) return; if (!InCar || MyCar != lapCar || lapCar == null || Abroad.Here?.Id != lapOf.Land) { LapEnd(); return; }
            lapT += dt;
            if (lapPhase == LapPhase.Line)
            {
                int count = lapT < 1.2f ? 4 : 3 - Mathf.FloorToInt(lapT - 1.2f); if (count != lapCount && count <= 3) { lapCount = count; lapBig.text = count > 0 ? count.ToString() : "GO!"; lapBig.color = count > 0 ? Color.white : Hud.Mint; Sfx(count > 0 ? "ui_click_002" : "ui_confirmation_002", 0.9f); if (count > 0) Haptics.Hit(0.25f); } if (count > 0) return; lapPhase = LapPhase.Go; lapT = 0; return;
            }
            float flag = lapLine.Length - LapRunOut;
            foreach (var r in lapRivals)
            {
                // Close races are the good ones: they lift a little far ahead and dig a little far behind.
                float gap = r.At.S - lapMine; r.At.Push = gap > 50 ? Mathf.Lerp(1, 0.9f, (gap - 50) / 100) : gap < -40 ? Mathf.Lerp(1, 1.06f, (-gap - 40) / 80) : 1; if (!r.Home && r.At.S >= flag) r.Home = true; if (r.Home) r.At.Top = Mathf.Max(0.01f, r.At.Top - 7 * dt); if (!r.At.Done) { RallySlide(r, dt); r.At.Step(dt, true); }
            }
            RallyPace(); if (lapPhase == LapPhase.After) { if (lapT > 6) LapEnd(); return; }
            if (lapBot != null && !lapBot.Done) lapBot.Step(dt, true); lapMine = Mathf.Max(lapMine, lapLine.Find(MyCar.transform.position, lapMine, out float off)); lapAway = off > 24 ? lapAway + dt : 0; int place = 1; foreach (var r in lapRivals) if (r.At.S > lapMine) place++; lapPlace = place; float whole = flag - LapRunIn; int lap = Mathf.Clamp(1 + Mathf.FloorToInt((lapMine - LapRunIn) / whole * LapCount), 1, LapCount);
            if (lapMsg != null)
            {
                string say = lapAway > 1.5f ? "Back to the track!  " + Mathf.CeilToInt(16 - lapAway) : LapSolo ? LapSoloText() : LapNth(place) + (LapCount > 1 ? "   ·   Lap " + lap + " of " + LapCount : "   ·   " + ((flag - lapMine) / 1000).ToString("0.0") + " km to go"); if (lapMsg.text != say) { lapMsg.text = say; lapMsg.color = lapAway > 1.5f ? Hud.Coral : place == 1 ? Hud.Mint : place < 4 ? Hud.Gold : Color.white; } if (lapT > 1 && lapBig.text != "") lapBig.text = "";
                float X(float s) => 18 + 524 * Mathf.Clamp01((s - LapRunIn) / whole); lapMe.anchoredPosition = new Vector2(X(lapMine), 0); for (int i = 0; i < lapDots.Count; i++) lapDots[i].anchoredPosition = new Vector2(X(lapRivals[i].At.S), i % 2 == 0 ? 11 : -11);
            }
            if (Time.time > nightWayAt) { nightWayAt = Time.time + 0.15f; LapWay(); }
            if (lapMine >= flag) LapDone(place, null); else if (lapAway > 16) LapDone(0, "You lost the track.");
        }

        void LapDone(int place, string why)
        {
            if (LapSolo) { LapSoloDone(why); return; }
            lapPhase = LapPhase.After; lapT = 0; if (nightWay != null) nightWay.enabled = false; bool paid = place > 0 && place <= LapPrize.Length; lapBig.text = place == 0 ? "OUT" : LapNth(place); lapBig.color = place == 1 ? Hud.Mint : paid ? Hud.Gold : Hud.Coral; lapMsg.text = why ?? (place == 1 ? lapOf.Won : paid ? "On the podium!" : "Faster tomorrow."); lapMsg.color = Color.white;
            Sfx(paid ? "jingle_skill" : "ui_error_004", 0.7f); Haptics.Hit(paid ? 0.6f : 0.3f); GainXp(Skill.Driving, place == 1 ? 80 : paid ? 45 : 18); Save[Need.Fun] += paid ? 25 : 10; if (paid) { Earn(LapPrize[place - 1], lapOf.Title); Burst(MyCar.transform.position + Vector3.up * 1.6f, Hud.Gold); } if (place == 1) { if (lapOf.Ring) Save.ringWins++; else Save.lapWins++; RadioHears("won a race", lapOf.Where ?? (lapOf.Ring ? "the Bavarian Alps" : "Monaco")); } if (!Shooting) Save.Write();
        }

        /// The team takes its car back, and you're where you were, with whatever you came in.
        void LapEnd()
        {
            if (lapPhase == LapPhase.Off) return; lapPhase = LapPhase.Off; lapBot = null; raceLine = null; if (nightWay != null) nightWay.enabled = false; if (lapUi != null) Destroy(lapUi.gameObject); if (lapCar != null) { lapCar.Stop(); if (InCar && MyCar == lapCar) ExitCar(); Car.All.Remove(lapCar); Destroy(lapCar.gameObject); }
            MyCar = lapOld; renting = lapRent; lapCar = null; if (MyCar != null && lapFrom != Vector3.zero) { MyCar.gameObject.SetActive(true); MyCar.transform.SetPositionAndRotation(lapFrom, lapTurn); MyCar.Stop(); } lapOld = null; if (lapOf.Open && Abroad.Here?.Id == lapOf.Land && rallyWalk != Vector3.zero) { You.Place(rallyWalk, 0); Abroad.Stream(rallyWalk, true); rallyWalk = Vector3.zero; Toast("The team drives you back to the lake."); }
        }
    }
}
