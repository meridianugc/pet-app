using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// The mountain pass at night. After eight the drift cars gather in the lot at the top of Hakone: pull up to the line,
    /// or walk over and borrow a Silvia, and race one of them down to the edge of town. First one down takes the stake,
    /// going sideways pays on top. Four of them, each faster than the last, and the last one bets her car. The road is in
    /// CityHakone.cs.
    public partial class Life
    {
        class TougeRival { public string Name, Tint, Model, Paint, Dare, Beaten; public int Stake, Bay; public float Edge; public Car Car; }
        readonly TougeRival[] tougeField =
        {
            new TougeRival { Name = "Haru", Tint = "#F2F4F6", Model = "Sprinter Trueno AE86", Paint = "#ECEAE4", Stake = 3000, Bay = 1, Edge = 0.86f, Dare = "I deliver tofu down this road every morning. Try to keep up.", Beaten = "Okay. Okay! Mei will want to meet you." },
            new TougeRival { Name = "Mei", Tint = "#FF7FB0", Model = "370Z", Paint = "#D8347A", Stake = 8000, Bay = 3, Edge = 0.92f, Dare = "Smoke first, questions later.", Beaten = "You brake later than I do. Nobody does that." },
            new TougeRival { Name = "Kenji", Tint = "#F2C230", Model = "RX-7 FD", Paint = "#F2C230", Stake = 20000, Bay = 5, Edge = 0.97f, Dare = "Eleven years, nobody has passed me on this mountain.", Beaten = "Eleven years. Go on up. She's waiting for you." },
            new TougeRival { Name = "Reiko", Tint = "#7FB4FF", Model = "Skyline GT-R R34", Paint = "#1B2A6B", Stake = 50000, Bay = 7, Edge = 1.01f, Dare = "Win, and my car is yours. Lose, and you owe me fifty.", Beaten = "A promise is a promise. Take care of her." },
        };
        const int TougeNightly = 4; const float TougeFrom = 12, TougeRunOut = 60; Car tougeLoan; float tougeNext;
        LapPhase touge; RaceLine tougeLine; RaceDriver tougeAt, tougeBot; TougeRival tougeVs; internal bool TougeBot; float tougeMine, tougeT, tougeAway, tougeSlide, tougeBest, tougeRun; int tougeCount; bool tougeWon;
        RectTransform tougeUi, tougeMe, tougeHim; Text tougeBig, tougeMsg, tougeSide;
        bool TougeOn => touge != LapPhase.Off; bool TougeHeld => touge == LapPhase.Line; bool TougeHours => Save.minute >= 20 * 60 || Save.minute < 5 * 60;

        /// Who's next: up the ladder, and once you've beaten them all somebody wants it back every night.
        TougeRival TougeNext() => tougeField[Save.tougeWins < tougeField.Length ? Save.tougeWins : (Save.day + TougeRuns) % tougeField.Length];
        int TougeRuns => Save.tougeDay == Save.day ? Save.tougeRuns : 0;
        string TougeNo() => TougeOn ? "You're in it" : !TougeHours ? "They come up here after 8 in the evening" : TougeRuns >= TougeNightly ? "Everybody's tires are gone. Tomorrow night" : TougeNext().Car == null || tougeLoan == null && !InCar ? "They're still pulling in" : null;

        static Vector3 TougeBay(int bay) { var p = Hakone.PassTop + new Vector3(-40.4f + bay * 3.2f, 0, 26.6f); p.y = Hakone.Top; return p; }

        void WireTouge(Abroad.Land land)
        {
            var at = Hakone.PassTop + new Vector3(-13, 0, 21); at.y = Hakone.Top; var t = SpotThing(land.Root, "touge", "The night drivers", new Aurelia.DoorSpot { Door = at, Stand = at + Vector3.back * 1.2f, Face = 0, Ok = true }, new Vector3(2.4f, 2, 0.8f));
            t.Add(new Act { Name = "Race down the mountain", Minutes = 0, Line = "Who's fast up here?", Blocked = s => TougeNo(), OnDone = l => l.TougeAsk() });
        }

        void TougeAsk() { var r = TougeNext(); if (TougeNo() != null) return; if (!CanBuy(Save, r.Stake)) { Toast(ShortBy(Save, r.Stake), true); return; } Spend(r.Stake, "Bet on the pass"); Toast(r.Name + ": " + r.Dare); TougeGo(r); }

        /// The dash button when you roll up to the lot.
        bool TougeAction(out string text, out Action act)
        {
            text = null; act = null; if (TougeOn || Abroad.Here?.Id != "hakone" || OnMoto || Mathf.Abs(MyCar.Speed) > 0.8f || Flat(MyCar.transform.position - Hakone.PassTop).magnitude > 48) return false;
            var no = TougeNo(); var r = TougeNext(); text = no ?? "Race " + r.Name + " down  ·  $" + r.Stake.ToString("N0"); if (no == null) act = TougeAsk; return true;
        }

        Car TougeSpawn(string model, string paint, int bay)
        {
            var like = Array.Find(Car.Lineup, m => m.Name == model) ?? Car.Lineup[6]; var c = Car.Spawn(transform, new Car.Model { Brand = like.Brand, Name = like.Name, Kit = like.Kit, Price = like.Price, TopSpeed = like.TopSpeed, Accel = like.Accel, Grip = like.Grip, Drag = like.Drag, Drift = like.Drift, Width = like.Width, Engine = like.Engine, Paint = paint, Loud = 1.15f }, TougeBay(bay), 180);
            if (BlenderCar.Is(like.Kit)) BlenderCar.ApplyKit(c, RaceKit, null); c.Player = false; c.Running = false; c.Stop(); c.SetUpSound(); return c;
        }
        void TougePark(TougeRival r) { if (r.Car == null) return; r.Car.AiSlip = 0; r.Car.AiGas = 0; r.Car.Ai = true; r.Car.Running = false; r.Car.Drive(TougeBay(r.Bay), Quaternion.Euler(0, 180, 0), 0, false); r.Car.SetLights(true); }
        static void TougeDrop(ref Car c) { if (c != null) { Car.All.Remove(c); Destroy(c.gameObject); } c = null; }
        void TougeClear() { foreach (var r in tougeField) TougeDrop(ref r.Car); TougeDrop(ref tougeLoan); }

        void TougeTick()
        {
            if (touge != LapPhase.Off) { TougeDrive(); return; }
            if (Abroad.Here?.Id != "hakone" || Town == null) { if (tougeLoan != null || Array.Exists(tougeField, r => r.Car != null)) TougeClear(); return; }
            float far = Flat((InCar && MyCar != null ? MyCar.transform.position : You.transform.position) - Hakone.PassTop).magnitude;
            if (far > 320 || !TougeHours && far > 70) { if (tougeLoan != null || Array.Exists(tougeField, r => r.Car != null)) TougeClear(); return; }
            // One at a time, so it never costs a frame anybody would notice.
            if (!TougeHours || far > 240 || Time.time < tougeNext) return; tougeNext = Time.time + 0.6f;
            foreach (var r in tougeField) if (r.Car == null) { r.Car = TougeSpawn(r.Model, r.Paint, r.Bay); TougePark(r); return; }
            if (tougeLoan == null) { tougeLoan = TougeSpawn("Silvia S15", "#E8E6E0", 10); tougeLoan.Fuel = 100; }
        }

        void TougeGo(TougeRival r)
        {
            if (TougeOn || r.Car == null || Abroad.Here?.Id != "hakone" || Hakone.Pass == null) return;
            if (tougeLine == null) { var way = Hakone.Pass.P; var corners = new List<Vector3>(); for (int i = way.Count - 1; i >= 0; i--) corners.Add(new Vector3(way[i].x, 0, way[i].y)); tougeLine = RaceLine.Of(corners, Hakone.Top); }
            // On foot you get the crew's Silvia. It's yours to drive until you leave.
            if (!InCar) { var loan = tougeLoan; if (loan == null) return; tougeLoan = null; if (renting) ReturnRental(); rentHome = MyCar; rental = loan; rental.Bumped += v => { Sfx("ui_error_004", 0.5f); Buzz(); }; MyCar = rental; renting = true; EnterCar(); }
            Vector3 Grid(float lat, out Quaternion turn) { var d = tougeLine.Way(TougeFrom); turn = Quaternion.LookRotation(d); return tougeLine.At(TougeFrom) + RaceLine.Right(d) * lat; }
            MyCar.Stop(); MyCar.transform.SetPositionAndRotation(Grid(-2.1f, out var mineTurn), mineTurn); MyCar.Fuel = Mathf.Max(MyCar.Fuel, 40); MyCar.NitroLeft = MyCar.NitroCap; reverseGear = false; Rig.Snap();
            if (Save.tougeDay != Save.day) { Save.tougeDay = Save.day; Save.tougeRuns = 0; } Save.tougeRuns++;
            tougeVs = r; touge = LapPhase.Line; tougeT = tougeAway = tougeSlide = tougeRun = tougeBest = 0; tougeCount = 4; tougeMine = TougeFrom; tougeWon = false; var mine = MyCar.Spec;
            r.Car.Running = true; r.Car.Ai = true; tougeAt = new RaceDriver(r.Car, tougeLine, Mathf.Lerp(r.Car.Spec.Accel, mine.Accel * r.Edge, 0.75f), Mathf.Lerp(r.Car.Spec.TopSpeed, mine.TopSpeed * r.Edge, 0.75f), Mathf.Lerp(0.62f, 0.98f, Mathf.InverseLerp(0.86f, 1.01f, r.Edge)), 2.1f) { S = TougeFrom }; tougeAt.Facing(mineTurn.eulerAngles.y); r.Car.Drive(Grid(2.1f, out var turn), turn, 0, false);
            tougeBot = TougeBot ? new RaceDriver(MyCar, tougeLine, mine.Accel, mine.TopSpeed, 1.1f, -2.1f) { S = TougeFrom } : null; tougeBot?.Facing(mineTurn.eulerAngles.y); TougeBar(); raceLine = tougeLine; NightWay(tougeMine);
        }

        void TougeBar()
        {
            if (tougeUi != null) Destroy(tougeUi.gameObject); tougeUi = Ui.Rect("Mountain race", Hud.Safe); Ui.Stretch(tougeUi); var top = new Vector2(0.5f, 1); tougeMsg = Lit(tougeUi, "", 34, Color.white, top, new Vector2(0, -142), new Vector2(900, 50)); tougeBig = Lit(tougeUi, "", 110, Color.white, top, new Vector2(0, -200), new Vector2(1200, 170)); tougeBig.fontStyle = FontStyle.Italic; tougeSide = Lit(tougeUi, "", 46, Hud.Gold, top, new Vector2(0, -196), new Vector2(900, 60)); tougeSide.fontStyle = FontStyle.Italic;
            var track = Ui.Panel("Track", tougeUi, new Color(0.05f, 0.06f, 0.1f, 0.6f), false, 5f); track.raycastTarget = false; Ui.Place(track.rectTransform, top, top, new Vector2(0, -92), new Vector2(560, 40));
            RectTransform Dot(Color c, float size) { var h = Ui.Rect("Holder", track.transform); Ui.Place(h, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(18, 0), Vector2.zero); var d = Ui.Panel("Car", h, c, true); d.type = Image.Type.Simple; d.raycastTarget = false; Ui.Place(d.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size)); return h; }
            tougeHim = Dot(Shapes.Hex(tougeVs.Tint), 18); tougeMe = Dot(Hud.Mint, 22);
        }

        void TougeDrive()
        {
            float dt = Time.deltaTime; if (dt <= 0) return; if (!InCar || MyCar == null || tougeVs.Car == null || Abroad.Here?.Id != "hakone") { TougeEnd(); return; }
            tougeT += dt;
            if (touge == LapPhase.Line)
            {
                int count = tougeT < 1.2f ? 4 : 3 - Mathf.FloorToInt(tougeT - 1.2f); if (count != tougeCount && count <= 3) { tougeCount = count; tougeBig.text = count > 0 ? count.ToString() : "GO!"; tougeBig.color = count > 0 ? Color.white : Hud.Mint; Sfx(count > 0 ? "ui_click_002" : "ui_confirmation_002", 0.9f); if (count > 0) Haptics.Hit(0.25f); } if (count > 0) return; touge = LapPhase.Go; tougeT = 0; return;
            }
            float flag = tougeLine.Length - TougeRunOut, gap = tougeAt.S - tougeMine; tougeAt.Push = gap > 40 ? Mathf.Lerp(1, 0.86f, (gap - 40) / 80) : gap < -30 ? Mathf.Lerp(1, 1.07f, (-gap - 30) / 70) : 1;
            if (tougeAt.S >= flag) tougeAt.Top = Mathf.Max(0.01f, tougeAt.Top - 9 * dt);
            // They come through the bends sideways, nose to the inside.
            var ahead = Vector3.Cross(tougeLine.Way(tougeAt.S), tougeLine.Way(tougeAt.S + 14)).y; float slide = tougeAt.V > 9 && Mathf.Abs(ahead) > 0.12f ? Mathf.Sign(ahead) * Mathf.Lerp(14, 34, Mathf.Abs(ahead) * 1.6f) : 0; tougeAt.Slide = Mathf.MoveTowards(tougeAt.Slide, slide, 70 * dt); tougeVs.Car.AiSlip = Mathf.Abs(tougeAt.Slide) < 1 ? 0 : tougeAt.Slide; if (!tougeAt.Done) tougeAt.Step(dt, true);
            if (touge == LapPhase.After) { if (tougeT > 6) TougeEnd(); return; }
            if (tougeBot != null && !tougeBot.Done) tougeBot.Step(dt, true);
            tougeMine = Mathf.Max(tougeMine, tougeLine.Find(MyCar.transform.position, tougeMine, out float off)); tougeAway = off > 16 ? tougeAway + dt : 0;
            // Style: how far over, how fast, for how long. Straightening up banks it.
            float over = Mathf.Abs(MyCar.Slip), v = Mathf.Abs(MyCar.Speed); if (over > 13 && over < 80 && v > 8 && off < 9) tougeRun += over * v * 0.05f * dt; else if (tougeRun > 0) { if (tougeRun > 25) { tougeSlide += tougeRun; tougeBest = Mathf.Max(tougeBest, tougeRun); if (tougeRun > 120) Sfx("ui_confirmation_002", 0.5f); } tougeRun = 0; }
            string say = tougeAway > 1.5f ? "Back to the road!  " + Mathf.CeilToInt(14 - tougeAway) : gap < 0 ? "Ahead of " + tougeVs.Name : "Behind " + tougeVs.Name; if (tougeMsg.text != say) { tougeMsg.text = say; tougeMsg.color = tougeAway > 1.5f ? Hud.Coral : gap < 0 ? Hud.Mint : Color.white; } if (tougeT > 1 && tougeBig.text != "") tougeBig.text = "";
            string side = tougeRun > 25 ? "DRIFT  $" + TougePay(tougeRun).ToString("N0") : ""; if (tougeSide.text != side) tougeSide.text = side;
            float X(float s) => 18 + 524 * Mathf.Clamp01((s - TougeFrom) / (flag - TougeFrom)); tougeMe.anchoredPosition = new Vector2(X(tougeMine), 0); tougeHim.anchoredPosition = new Vector2(X(tougeAt.S), 9);
            if (Time.time > nightWayAt) { nightWayAt = Time.time + 0.15f; raceLine = tougeLine; NightWay(tougeMine); }
            if (tougeMine >= flag) TougeDone(tougeAt.S < flag, null); else if (tougeAway > 14) TougeDone(false, "You left the road."); else if (tougeAt.S >= flag && tougeAt.S - tougeMine > 260) TougeDone(false, tougeVs.Name + " is long gone.");
        }

        static int TougePay(float style) => Mathf.RoundToInt(style * 4 / 50) * 50;

        void TougeDone(bool won, string why)
        {
            tougeSlide += tougeRun; tougeRun = 0; touge = LapPhase.After; tougeT = 0; tougeWon = won; tougeBot = null; if (nightWay != null) nightWay.enabled = false; int style = Mathf.Min(12000, TougePay(tougeSlide));
            tougeBig.text = won ? "YOURS!" : "LOST"; tougeBig.color = won ? Hud.Mint : Hud.Coral; tougeMsg.text = why ?? (won ? "First to the bottom!" : tougeVs.Name + " got there first."); tougeMsg.color = Color.white; tougeSide.text = style > 0 ? "Style  $" + style.ToString("N0") : ""; Sfx(won ? "jingle_skill" : "ui_error_004", 0.7f); Haptics.Hit(won ? 0.6f : 0.3f); GainXp(Skill.Driving, won ? 70 : 25); Save[Need.Fun] += won ? 25 : 12;
            if (style > 0) Earn(style, "Drifting on the pass");
            if (won)
            {
                Earn(tougeVs.Stake * 2, "Won against " + tougeVs.Name); Burst(MyCar.transform.position + Vector3.up * 1.6f, Hud.Gold); RadioHears("won a race", "Hakone");
                if (Save.tougeWins < tougeField.Length && tougeVs == tougeField[Save.tougeWins])
                {
                    Save.tougeWins++; Toast(tougeVs.Name + ": " + tougeVs.Beaten);
                    if (Save.tougeWins == tougeField.Length) { int m = Array.FindIndex(Car.Lineup, c => c.Name == tougeVs.Model); if (m >= 0) { Save.fleet.Add(new OwnedCar { model = m, paint = tougeVs.Paint, parts = new int[PerfParts.Length], kit = new int[10] }); Toast("Her Skyline is on a ship to your garage at home."); } }
                }
            }
            if (!Shooting) Save.Write();
        }

        /// The other car goes back up; you're at the bottom, by the edge of town, in whatever you drove.
        void TougeEnd()
        {
            if (touge == LapPhase.Off) return; touge = LapPhase.Off; tougeBot = null; tougeAt = null; raceLine = null; if (nightWay != null) nightWay.enabled = false; if (tougeUi != null) Destroy(tougeUi.gameObject); tougeUi = null; if (tougeVs != null) TougePark(tougeVs); tougeVs = null;
        }
    }
}
