using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Your terminal from above. The day runs past while you look: people come in on the left, stand in line, wander down the pier
    /// and go to their planes. Drag a shop onto another to swap them, tap anything to make it something else. And the page where
    /// you pick your two colors: planes, signs, desks and uniforms all follow.
    public partial class Life
    {
        // ---------- What the building looks like ----------

        /// White lettering has to stay readable on it: very light colors go a little darker.
        static string SignSafe(string hex) { var c = Shapes.Hex(hex); float l = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f; if (l <= 0.5f) return hex; float k = 0.5f / l; return "#" + ColorUtility.ToHtmlStringRGB(new Color(c.r * k, c.g * k, c.b * k)); }

        Airline.TermDay termDay; int termHour = -1; bool termDirty, termOpen;
        /// Who's standing in line right now, for whichever part of the terminal goes up next. One of them stands for three.
        void TermNow()
        {
            var p = fieldPlan; if (p == null || p.Rooms == null) return; int h = Mathf.Clamp((int)(Save.minute / 60), 0, 23); if (h == termHour && termDay != null && p.Wait != null) return; termHour = h; termDay = Air.Terminal(); p.Wait = new int[12]; for (int r = 0; r < 12; r++) p.Wait[r] = Mathf.RoundToInt(termDay.Queue[h, r] / 3); p.WaitGuard = Mathf.RoundToInt(termDay.GuardH[h] / 3); p.WaitHall = Mathf.RoundToInt(termDay.HallH[h] / 4);
        }

        /// Whoever works for the airline wears its colors: suits in the first, work clothes in the second. Shopkeepers wear their own.
        int FolkTop(AirYard.Person p, int n)
        {
            int own = 100 + n / 3 % 8; if (FieldTier < 3 || p.Seat > 0 || p.Model == null || p.At.x < 1500 || p.At.x > 1720 || p.At.z < 600 || p.At.z > 1260 || p.At.z > 712 && p.At.z < 1006 && p.At.x < 1592.5f) return own;
            return p.Model.StartsWith("Suit_") ? Avatar.Dyed(Save.airline.hex) : p.Model.StartsWith("Worker_") ? Avatar.Dyed(Save.airline.trim) : own;
        }

        /// The building changes once the page is shut.
        void TermTick() { if (!termDirty || termOpen || fieldFlying) return; termDirty = false; termDay = null; termHour = -1; if (FieldTier >= 3) ApplyField(); if (!Shooting) Save.Write(); }

        // ---------- The floor plan ----------

        const float PlanX = 384, PlanStep = 101.5f, RoomLow = 452, RoomHigh = 570, HallLow = 352, GateLow = 300; static readonly Color Floor1 = Shapes.Hex("#1B2C44"), Floor2 = Shapes.Hex("#24395A"), WallC = Shapes.Hex("#7F9CBC");
        static Vector2 RoomAt(int r) => new Vector2(PlanX + 52 + r * PlanStep, (RoomLow + RoomHigh) / 2); static Vector2 GateAt(int g) => new Vector2(PlanX + 118 + g * 169.2f, GateLow - 34); static Vector2 LaneAt(int l) => new Vector2(306, 520 - l * 82); static Vector2 IsleAt(int i) => new Vector2(92, 512 - i * 164);
        static readonly Color CalmC = Shapes.Hex("#DDE8F5"), CrossC = Shapes.Hex("#FF5A4D");
        int termPick = -1; float termClock = 7;

        void OpenTerminal()
        {
            if (FieldTier < 3) { Toast("This opens once Eastgate is an international airport", true); return; }
            var t = Save.airline.term; Hud.Back = OpenAirMap; var card = Hud.OpenModal("", AirPage2, out var body); AirTop(card, body); termOpen = true; body.gameObject.AddComponent<AirGone>().Then = () => termOpen = false; var day = Air.Terminal(); termPick = -1; Vector2 finger = default; bool pulled = false; float worstLine = 0;
            // The building, drawn once per change.
            var floor = AirSheet.Make("Floor", body, s =>
            {
                Color32 a = Floor1, b = Floor2; void R(float x0, float y0, float x1, float y1, Color32 low, Color32 high) => s.Quad(new Vector2(x0, y0), new Vector2(x0, y1), new Vector2(x1, y1), new Vector2(x1, y0), low, high, high, low); void Wall(float x0, float y0, float x1, float y1) => s.Line(new Vector2(x0, y0), new Vector2(x1, y1), 2.4f, WallC);
                R(8, 268, PlanX, 590, a, b); R(PlanX, HallLow, PlanX + 12 * PlanStep + 12, RoomHigh + 20, a, b); R(PlanX, GateLow, PlanX + 12 * PlanStep + 12, HallLow, Shapes.Hex("#2A4468"), Shapes.Hex("#2A4468")); float end = PlanX + 12 * PlanStep + 12;
                Wall(8, 590, end, 590); Wall(end, 590, end, GateLow); Wall(PlanX, GateLow, end, GateLow); Wall(PlanX, GateLow, PlanX, 268); Wall(PlanX, 268, 8, 268); Wall(8, 268, 8, 390); Wall(8, 468, 8, 590); Wall(186, 268, 186, 380); Wall(186, 478, 186, 590); Wall(PlanX, 450, PlanX, 590);
                // The walkway down the pier.
                for (float x = PlanX + 30; x < end - 40; x += 26) { s.Line(new Vector2(x, 372), new Vector2(x + 9, 380), 1.6f, new Color(1, 1, 1, 0.10f)); s.Line(new Vector2(x + 9, 380), new Vector2(x, 388), 1.6f, new Color(1, 1, 1, 0.10f)); }
                for (int r = 0; r < 12; r++) { var k = Airline.Rooms[t.rooms[r]]; var c = Shapes.Hex(k.Hex); bool none = t.rooms[r] == Airline.Empty; var p = RoomAt(r); var low = Color.Lerp(c, Color.black, 0.25f); if (none) low.a = c.a = 0.35f; s.Quad(p + new Vector2(-47, -59), p + new Vector2(-47, 59), p + new Vector2(47, 59), p + new Vector2(47, -59), low, c, c, low); s.Line(p + new Vector2(-47, -59), p + new Vector2(-16, -59), 2, WallC); s.Line(p + new Vector2(16, -59), p + new Vector2(47, -59), 2, WallC); foreach (int e in new[] { -1, 1 }) s.Line(p + new Vector2(e * 47, -59), p + new Vector2(e * 47, 59), 1.6f, WallC); if (r == termPick && pulled) s.Box(p, new Vector2(94, 118), 0, new Color(0, 0, 0, 0.55f)); }
                for (int g = 0; g < 7; g++) { int k = t.gates[g]; var p = GateAt(g); var c = GateColor(k, g); if (k == 5) { s.Disc(p + new Vector2(0, 6), 30, new Color(1, 0.85f, 0.4f, 0.22f)); for (int n = -1; n <= 1; n++) s.Disc(p + new Vector2(n * 20, 44), 6, CalmC); continue; } s.Box(p + new Vector2(0, 26), new Vector2(12, 26), 0, WallC); s.Plane(p - new Vector2(0, 14), Vector2.up, 64, Color.white, c); s.Box(p + new Vector2(0, 45), new Vector2(54, 8), 0, c); }
                for (int l = 0; l < 3; l++) { var p = LaneAt(l); int k = t.lanes[l]; var c = k == 0 ? new Color(1, 1, 1, 0.12f) : k == 2 ? Hud.Gold : Shapes.Hex("#5BC8FF"); s.Box(p, new Vector2(104, 20), 0, new Color(c.r, c.g, c.b, k == 0 ? 0.2f : 0.9f)); s.Box(p + new Vector2(0, -24), new Vector2(18, 22), 0, new Color(1, 1, 1, k == 0 ? 0.15f : 0.75f)); if (k == 0) s.Line(p + new Vector2(-14, -34), p + new Vector2(14, -14), 3, CrossC); }
                for (int i = 0; i < 2; i++) s.Disc(IsleAt(i), 40, new Color(1, 1, 1, 0.10f), new Color(1, 1, 1, 0.18f));
            });
            // Everybody in it. Each dot is about three people, and goes red when it has stood too long.
            AirSheet crowd = null; crowd = AirSheet.Make("People", body, s =>
            {
                float at = termClock; int h = Mathf.Clamp((int)at, 5, 22); float f = at - (int)at; int n2 = Mathf.Min(h + 1, 22); float L(Func<int, float> q) => Mathf.Lerp(q(h), q(n2), f); worstLine = 0;
                void Queue(float people, Vector2 head, Vector2 back, Vector2 side, int row, int most, float bad) { int n = Mathf.Min(Mathf.CeilToInt(people / 3), most); float hot = Mathf.Clamp01(people / bad); worstLine = Mathf.Max(worstLine, hot); var c = Color.Lerp(CalmC, CrossC, hot * hot); for (int i = 0; i < n; i++) { int r = i / row, k = i % row; if (r % 2 == 1) k = row - 1 - k; var j = new Vector2(Mathf.Sin(i * 7.7f + Time.unscaledTime * 0.7f), Mathf.Cos(i * 5.3f + Time.unscaledTime * 0.6f)) * 1.4f; s.Disc(head + back * (k * 12) + side * (r * 13) + j, 4.6f, c); } }
                Queue(L(x => day.HallH[x]), new Vector2(172, 420), Vector2.left, Vector2.down, 12, 72, 120); Queue(L(x => day.GuardH[x]), new Vector2(246, 560), Vector2.down, Vector2.left, 21, 84, 160); for (int r = 0; r < 12; r++) { int q = r; Queue(L(x => day.Queue[x, q]), RoomAt(r) + new Vector2(0, -68), Vector2.right, Vector2.down, 4, 16, 45); }
                // And those on their way: in at the doors, through a lane, along the pier, perhaps into a shop, down to a gate.
                int walk = Mathf.Min(Mathf.CeilToInt(L(x => day.Walk[x]) / 3), 150); for (int i = 0; i < walk; i++)
                {
                    float a = Frac(i * 0.61803f), b = Frac(i * 0.7548f), c = Frac(i * 0.5698f); float u = Frac(Time.unscaledTime * (0.035f + 0.02f * c) + a); int lane = i % 3; for (int n = 0; n < 3 && t.lanes[lane] == 0; n++) lane = (lane + 1) % 3; int g = i % 7; var gate = GateAt(g) + new Vector2((b - 0.5f) * 40, 52); int shop = (int)(b * 12); while (shop > 0 && !Airline.Passes(shop, g)) shop--; float along = 362 + c * 60;
                    Vector2 p; if (u < 0.16f) p = Vector2.Lerp(new Vector2(12, 428 + (c - 0.5f) * 60), new Vector2(190, 430), u / 0.16f); else if (u < 0.26f) p = Vector2.Lerp(new Vector2(190, 430), LaneAt(lane) + new Vector2(-60, -24), (u - 0.16f) / 0.1f); else if (u < 0.34f) p = Vector2.Lerp(LaneAt(lane) + new Vector2(-60, -24), new Vector2(PlanX - 4, 420 - lane * 14), (u - 0.26f) / 0.08f);
                    else { bool stops = c < 0.62f; float sx = RoomAt(shop).x, end = gate.x, w = (u - 0.34f) / 0.66f; if (!stops) { float x = Mathf.Lerp(PlanX - 4, end, Mathf.Min(w / 0.86f, 1)); p = new Vector2(x, w < 0.1f ? Mathf.Lerp(420 - lane * 14, along, w / 0.1f) : w < 0.86f ? along : Mathf.Lerp(along, gate.y, (w - 0.86f) / 0.14f)); } else if (w < 0.4f) p = new Vector2(Mathf.Lerp(PlanX - 4, sx, w / 0.4f), Mathf.Lerp(420 - lane * 14, along, Mathf.Min(w * 6, 1))); else if (w < 0.62f) p = new Vector2(sx + (a - 0.5f) * 60 * Mathf.Sin((w - 0.4f) / 0.22f * Mathf.PI), along + Mathf.Sin((w - 0.4f) / 0.22f * Mathf.PI) * (RoomLow + 26 + b * 40 - along)); else p = new Vector2(Mathf.Lerp(sx, end, Mathf.Min((w - 0.62f) / 0.28f, 1)), w < 0.9f ? along : Mathf.Lerp(along, gate.y, (w - 0.9f) / 0.1f)); }
                    s.Disc(p, 3.6f, new Color(1, 1, 1, 0.62f));
                }
            });
            // Pictures and what each one takes in a day.
            var on = Ui.Rect("Things", body); on.pivot = Vector2.zero; Ui.Stretch(on); Image[] roomPics = null;
            void Things()
            {
                foreach (Transform c in on) Destroy(c.gameObject); roomPics = new Image[12]; for (int r = 0; r < 12; r++) { var k = Airline.Rooms[t.rooms[r]]; roomPics[r] = AirIcon(on, k.Icon, RoomAt(r) + new Vector2(0, 14), 56); if (t.rooms[r] == Airline.Empty) roomPics[r].color = new Color(1, 1, 1, 0.45f); var w = AirText(on, k.Spend > 0 ? "$" + Short(day.Money[r] * 0.26f) : k.Short, 19, k.Spend > 0 ? Color.white : new Color(1, 1, 1, 0.7f), RoomAt(r) + new Vector2(0, -34), new Vector2(90, 26)); Hud.Fit(w, 13); }
                for (int g = 0; g < 7; g++) { if (t.gates[g] == 5) AirIcon(on, "eyes", GateAt(g), 46); AirText(on, t.gates[g] == 5 ? "View" : "" + (g + 1), 20, Color.white, GateAt(g) + new Vector2(46, 18), new Vector2(60, 26)); }
                for (int l = 0; l < 3; l++) AirIcon(on, Airline.LaneKinds[t.lanes[l]].icon, LaneAt(l) + new Vector2(0, 2), 40); for (int i = 0; i < 2; i++) AirIcon(on, Airline.HallKinds[t.halls[i]].icon, IsleAt(i), 58);
                Low();
            }
            // Along the bottom: how it feels, what it brings in, what's wrong, what's owed to you.
            RectTransform low = null; Text clock = null; AirSheet hand = null;
            void Low()
            {
                if (low != null) Destroy(low.gameObject); low = Ui.Rect("Low", body); low.pivot = Vector2.zero; Ui.Stretch(low); var mood = Color.Lerp(CrossC, Hud.Mint, Mathf.InverseLerp(0.25f, 0.75f, day.Mood)); AirSheet.Make("Mood", low, s => { var c = new Vector2(86, 92); s.Slice(c, 52, 68, -120, 240, new Color(1, 1, 1, 0.14f)); s.Slice(c, 52, 68, -120, 240 * day.Mood, mood); }); AirIcon(low, day.Mood > 0.6f ? "beaming-face-with-smiling-eyes" : day.Mood > 0.4f ? "thinking-face" : "sleeping-face", new Vector2(86, 96), 66); AirText(low, "How it feels", 18, Hud.Muted, new Vector2(86, 22), new Vector2(150, 26), TextAnchor.MiddleCenter, false);
                AirIcon(low, "coin", new Vector2(200, 116), 44); AirText(low, Dollars(day.Rent) + " a day", 26, day.Rent >= 0 ? Color.white : CrossC, new Vector2(334, 116), new Vector2(210, 36), TextAnchor.MiddleLeft); AirIcon(low, "man-standing", new Vector2(200, 66), 40); AirText(low, day.People.ToString("N0") + " people", 22, Hud.Muted, new Vector2(334, 66), new Vector2(210, 32), TextAnchor.MiddleLeft, false);
                var seen = 0; foreach (var (say, good, room) in day.Notes) { if (seen >= 3) break; int at = room; var p = Hud.Pill(low, "", new Color(good ? 0.12f : 0.32f, good ? 0.30f : 0.13f, good ? 0.24f : 0.15f, 0.95f), Color.white, 20, () => Point(at)); Ui.Place(((Image)p.targetGraphic).rectTransform, Vector2.zero, Mid, new Vector2(800, 132 - seen * 50), new Vector2(680, 46)); AirIcon(p.transform, good ? "check-mark-button" : "warning", new Vector2(28, 23), 32); var w = AirText(p.transform, say, 20, Color.white, new Vector2(362, 23), new Vector2(620, 40), TextAnchor.MiddleLeft, false); Hud.Fit(w, 14); seen++; }
                var paint = Hud.Pill(low, "", new Color(1, 1, 1, 0.14f), Color.white, 22, () => { Hud.Back = OpenTerminal; OpenBrand(); }); Ui.Place(((Image)paint.targetGraphic).rectTransform, Vector2.zero, Mid, new Vector2(1252, 82), new Vector2(170, 116)); AirIcon(paint.transform, "artist-palette", new Vector2(85, 72), 62); AirText(paint.transform, "Your colors", 20, Color.white, new Vector2(85, 22), new Vector2(160, 28));
                int due = t.due; var take = Hud.Pill(low, due > 0 ? "Collect\n" + Dollars(due) : "Rent comes\nin at night", due > 0 ? Hud.Gold : new Color(1, 1, 1, 0.12f), due > 0 ? Hud.Ink : Hud.Muted, 24, TermCollect); Ui.Place(((Image)take.targetGraphic).rectTransform, Vector2.zero, Mid, new Vector2(1490, 82), new Vector2(260, 116));
            }
            void TermCollect() { int n = t.due; if (n <= 0) return; t.due = 0; Earn(n, "Terminal rent"); Sfx("jingle_money", 0.6f); Burst(You.Head, Hud.Gold); if (!Shooting) Save.Write(); Low(); }
            void Point(int room) { if (room >= 0) Pulse(roomPics[room]); else if (room == -2) termClock = day.GuardAt; else if (room == -3) termClock = day.HallAt; if (room >= 0 && day.Line[room] > 5) termClock = day.When[room]; }
            void Redo() { termDirty = true; day = Air.Terminal(); floor.SetVerticesDirty(); Things(); }
            void Pay(int cost, string what, Action then) { if (cost > 0 && Funds < cost) { Toast(ShortBy(Save, cost), true); return; } if (cost > 0) Spend(cost, what); then(); Sfx("confirmation_002", 0.5f); Redo(); }
            clock = AirText(body, "", 26, Color.white, new Vector2(98, 624), new Vector2(180, 40)); Things();
            // The clock is a slider too: hold it anywhere between five in the morning and eleven at night.
            var bar = AirSheet.Make("Clock", body, s => { s.Line(new Vector2(200, 624), new Vector2(1600, 624), 3, new Color(1, 1, 1, 0.16f)); for (int h = 5; h < 23; h++) { float x = 200 + (h - 5) / 18f * 1400, load = Mathf.Clamp01(Mathf.Max(day.GuardH[h] / 160, day.HallH[h] / 120)); for (int r = 0; r < 12; r++) load = Mathf.Max(load, day.Queue[h, r] / 45); s.Box(new Vector2(x + 39, 624), new Vector2(76, 8 + 14 * Mathf.Clamp01(day.Walk[h] / 700)), 0, Color.Lerp(new Color(0.36f, 0.62f, 0.86f, 0.55f), CrossC, Mathf.Clamp01(load))); } s.Disc(new Vector2(200 + (termClock - 5) / 18 * 1400, 624), 13, Color.white, Hud.Gold); }, true); Ui.Place(bar.rectTransform, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(AirW, AirH));
            hand = AirSheet.Make("Hand", body, s => { if (!pulled || termPick < 0) return; var c = Shapes.Hex(Airline.Rooms[t.rooms[termPick]].Hex); s.Box(finger + new Vector2(4, -6), new Vector2(98, 122), 4, new Color(0, 0, 0, 0.4f)); s.Box(finger, new Vector2(94, 118), 4, c); int over = RoomNear(finger); if (over >= 0 && over != termPick) { var p = RoomAt(over); foreach (int e in new[] { -1, 1 }) { s.Line(p + new Vector2(e * 47, -59), p + new Vector2(e * 47, 59), 4, Hud.Gold); s.Line(p + new Vector2(-47, e * 59), p + new Vector2(47, e * 59), 4, Hud.Gold); } } });
            bool dragClock = false; float held = 0; Vector2 from = default; Image ghost = null; var grab = bar.gameObject.AddComponent<AirGrab>(); grab.On = body;
            void SetClock(Vector2 p) { termClock = Mathf.Clamp(5 + (p.x - 200) / 1400 * 18, 5, 22.99f); held = Time.unscaledTime + 4; }
            grab.Down = p => { from = finger = p; pulled = false; dragClock = p.y > 600; termPick = dragClock ? -1 : RoomNear(p); if (dragClock) SetClock(p); };
            grab.Move = p => { finger = p; if (dragClock) { SetClock(p); return; } if (termPick >= 0 && !pulled && (p - from).magnitude > 24) { pulled = true; ghost = AirIcon(body, Airline.Rooms[t.rooms[termPick]].Icon, p, 64); roomPics[termPick].enabled = false; floor.SetVerticesDirty(); Sfx("pick_1", 0.4f); } if (pulled) { if (ghost != null) ghost.rectTransform.anchoredPosition = p + new Vector2(0, 14); hand.SetVerticesDirty(); } };
            grab.Up = p =>
            {
                if (dragClock) { dragClock = false; return; } int a = termPick; termPick = -1; if (ghost != null) Destroy(ghost.gameObject); if (pulled) { pulled = false; hand.SetVerticesDirty(); int b = RoomNear(p); if (b >= 0 && b != a) { (t.rooms[a], t.rooms[b]) = (t.rooms[b], t.rooms[a]); t.moved++; Sfx("confirmation_002", 0.5f); } Redo(); return; }
                if ((p - from).magnitude > 30) return; if (a >= 0) { RoomDial(a, Pay); return; } for (int g = 0; g < 7; g++) if (Mathf.Abs(p.x - GateAt(g).x) < 78 && p.y > 200 && p.y < HallLow) { GateDial(g, Pay); return; } for (int l = 0; l < 3; l++) if ((p - LaneAt(l) - new Vector2(0, -8)).magnitude < 58) { LaneDial(l, Pay); return; } for (int i = 0; i < 2; i++) if ((p - IsleAt(i)).magnitude < 62) { IsleDial(i, Pay); return; }
            };
            low.SetAsLastSibling(); body.gameObject.AddComponent<AirEach>().Tick = () => { if (Time.unscaledTime > held && !dragClock && Hud.Dial == null) { termClock += Time.unscaledDeltaTime * 0.5f; if (termClock >= 23) termClock = 5; } clock.text = Clock((int)termClock * 60); crowd.SetVerticesDirty(); bar.SetVerticesDirty(); };
        }
        static float Frac(float v) => v - Mathf.Floor(v);
        static string Short(float n) => n >= 1000 ? (n / 1000).ToString(n >= 9950 ? "0" : "0.0") + "K" : Mathf.RoundToInt(n).ToString();
        static int RoomNear(Vector2 p) { if (p.y < RoomLow - 6 || p.y > RoomHigh + 16) return -1; int r = Mathf.FloorToInt((p.x - PlanX - 2) / PlanStep); return r >= 0 && r < 12 ? r : -1; }
        Color GateColor(int kind, int gate) => kind switch { 0 => Shapes.Hex(Save.airline.hex), 1 => Shapes.Hex(new[] { "#8FA3B8", "#C8372D", "#1D3F8A", "#2E7D5B" }[gate % 4]), 2 => Shapes.Hex(AirYard.RivalHex[0]), 3 => Shapes.Hex(AirYard.RivalHex[1]), 4 => Shapes.Hex(AirYard.RivalHex[2]), _ => Hud.Gold };
        /// Swells once, so your eye finds it.
        void Pulse(Image i) { if (i == null) return; float t = 0; var e = i.gameObject.GetComponent<AirEach>() ?? i.gameObject.AddComponent<AirEach>(); e.Tick = () => { t += Time.unscaledDeltaTime * 1.4f; i.transform.localScale = Vector3.one * (1 + 0.5f * Mathf.Max(0, Mathf.Sin(Mathf.Min(t, 2) * Mathf.PI)) * (t < 2 ? 1 : 0)); }; }

        void RoomDial(int slot, Action<int, string, Action> pay)
        {
            var t = Save.airline.term; int now = t.rooms[slot]; var list = new List<RadialDial.Item>(); string[] groups = { "Food and drink", "Shops", "Comfort", "For fun" }; int[][] of = { new[] { 0, 3, 12, 8 }, new[] { 1, 2, 5, 9, 15 }, new[] { 4, 7, 11, 13, 14 }, new[] { 6, 10, 16, 17 } }; string[] icons = { "fork-and-knife-with-plate", "shopping-bags", "couch-and-lamp", "joystick" };
            for (int g = 0; g < 4; g++) { int at = g; list.Add(new RadialDial.Item { Label = groups[g], Icon = icons[g], Current = Array.IndexOf(of[g], now) >= 0, Pick = () => { var l = new List<RadialDial.Item>(); foreach (int k in of[at]) { int kind = k; var r = Airline.Rooms[k]; string takes = r.Spend > 0 ? " About $" + r.Spend + " a visit." : r.Keep > 0 ? " Costs you $" + r.Keep + " a day." : ""; l.Add(new RadialDial.Item { Label = r.Name, Sub = r.Say + takes, Tag = k == now ? "Here now" : r.Cost > 0 ? "$" + r.Cost.ToString("N0") : "Free", Icon = r.Icon, Tint = Shapes.Hex(r.Hex), Current = k == now, Enabled = k != now, Pick = () => pay(r.Cost, r.Name + " moves in", () => { t.rooms[slot] = kind; t.moved++; }) }); } Hud.OpenDial(groups[at], l, new RadialDial.Options { Confirm = true, Icon = icons[at] }); } }); }
            Hud.OpenDial(Airline.Rooms[now].Name, list, new RadialDial.Options { Icon = Airline.Rooms[now].Icon });
        }
        void GateDial(int gate, Action<int, string, Action> pay)
        {
            var t = Save.airline.term; var l = new List<RadialDial.Item>(); for (int k = 0; k < Airline.GateKinds.Length; k++) { int kind = k; var g = Airline.GateKinds[k]; l.Add(new RadialDial.Item { Label = g.name, Sub = g.say, Tag = t.gates[gate] == k ? "Now" : g.rent > 0 ? "$" + g.rent.ToString("N0") + " a day" : "", Icon = k == 5 ? "eyes" : g.icon, Tint = GateColor(k, gate), Current = t.gates[gate] == k, Enabled = t.gates[gate] != k, Pick = () => pay(0, "", () => t.gates[gate] = kind) }); }
            Hud.OpenDial("Gate " + (gate + 1), l, new RadialDial.Options { Confirm = true, Icon = "airplane-departure" });
        }
        void LaneDial(int lane, Action<int, string, Action> pay)
        {
            var t = Save.airline.term; var l = new List<RadialDial.Item>(); for (int k = 0; k < 3; k++) { int kind = k; var g = Airline.LaneKinds[k]; l.Add(new RadialDial.Item { Label = g.name, Sub = g.say, Tag = t.lanes[lane] == k ? "Now" : g.keep > 0 ? "$" + g.keep + " a day" : "", Icon = g.icon, Current = t.lanes[lane] == k, Enabled = t.lanes[lane] != k, Pick = () => pay(0, "", () => t.lanes[lane] = kind) }); } Hud.OpenDial("Security, lane " + (lane + 1), l, new RadialDial.Options { Confirm = true, Icon = "police-officer" });
        }
        void IsleDial(int isle, Action<int, string, Action> pay)
        {
            var t = Save.airline.term; var l = new List<RadialDial.Item>(); for (int k = 0; k < 4; k++) { int kind = k; var g = Airline.HallKinds[k]; l.Add(new RadialDial.Item { Label = g.name, Sub = g.say, Tag = t.halls[isle] == k ? "Now" : "$" + g.cost.ToString("N0"), Icon = g.icon, Current = t.halls[isle] == k, Enabled = t.halls[isle] != k, Pick = () => pay(g.cost, g.name, () => t.halls[isle] = kind) }); } Hud.OpenDial("In the check-in hall", l, new RadialDial.Options { Confirm = true, Icon = "luggage" });
        }

        // ---------- Your colors ----------

        const float WheelR = 190; static readonly Vector2 TermWheelAt = new Vector2(250, 390);
        void OpenBrand()
        {
            var a = Save.airline; var card = Hud.OpenModal("", AirPage2, out var body); AirTop(card, body); termOpen = true; body.gameObject.AddComponent<AirGone>().Then = () => termOpen = false; int which = 0; string was = a.hex + a.trim; float hue, sat, val; void Read() => Color.RGBToHSV(Shapes.Hex(which == 0 ? a.hex : a.trim), out hue, out sat, out val); Read(); Vector2 grabbedOn = default;
            Color At(Vector2 d) { float h = Mathf.Repeat(Mathf.Atan2(d.y, d.x) / (2 * Mathf.PI), 1); return Color.HSVToRGB(h, Mathf.Clamp01(d.magnitude / WheelR), val); }
            // The wheel: which color goes round it, how strong toward the edge. The bar under it is how light.
            var wheel = AirSheet.Make("Wheel", body, s =>
            {
                for (int ring = 0; ring < 6; ring++) { float r0 = ring / 6f * WheelR, r1 = (ring + 1) / 6f * WheelR; for (int i = 0; i < 60; i++) { Vector2 D(float k, float r) { float g = k / 60 * 2 * Mathf.PI; return new Vector2(Mathf.Cos(g), Mathf.Sin(g)) * r; } Vector2 p = D(i, r0), q = D(i, r1), u = D(i + 1, r1), w = D(i + 1, r0); s.Quad(TermWheelAt + p, TermWheelAt + q, TermWheelAt + u, TermWheelAt + w, At(p), At(q), At(u), At(w)); } }
                var ringed = new List<Vector2>(); for (int i = 0; i < 90; i++) { float g = i / 90f * 2 * Mathf.PI; ringed.Add(TermWheelAt + new Vector2(Mathf.Cos(g), Mathf.Sin(g)) * (WheelR + 3)); } s.Line(ringed, 3.5f, new Color(1, 1, 1, 0.85f), true); float ha = hue * 2 * Mathf.PI; var knob = TermWheelAt + new Vector2(Mathf.Cos(ha), Mathf.Sin(ha)) * sat * WheelR; s.Disc(knob, 19, Color.white); s.Disc(knob, 14, Color.HSVToRGB(hue, sat, val));
                s.Quad(new Vector2(60, 132), new Vector2(60, 164), new Vector2(440, 164), new Vector2(440, 132), Color.black, Color.black, Color.HSVToRGB(hue, sat, 1), Color.HSVToRGB(hue, sat, 1)); var vk = new Vector2(60 + 380 * val, 148); s.Disc(vk, 23, Color.white); s.Disc(vk, 18, Color.HSVToRGB(hue, sat, val));
            }, true); Ui.Place(wheel.rectTransform, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(500, AirH));
            // What it does: the front of the terminal, a gate, two uniforms, drawn as you move.
            var show = AirSheet.Make("Show", body, s => DrawBrand(s, Shapes.Hex(SignSafe(a.hex)), Shapes.Hex(SignSafe(a.trim)), Shapes.Hex(a.hex), Shapes.Hex(a.trim)));
            string name = a.name.Length > 0 ? a.name.ToUpperInvariant() : "EASTGATE AIR"; Hud.Fit(AirText(body, "EASTGATE INTERNATIONAL", 24, Color.white, new Vector2(1364, 316), new Vector2(330, 34)), 12); AirText(body, "GATE 1", 17, Color.white, new Vector2(1006, 186), new Vector2(110, 24));
            // The plane is a real photograph of one of yours, taken again each time you let go.
            RawImage photo = null; void Plane() { if (photo != null) Destroy(photo.gameObject); var spec = Save.planes.Count > 0 ? Save.planes[0].Spec : AirSpec.Of("a320"); var coat = new Jet.Livery { Name = name, Tail = a.hex, Stripe = a.trim, Engine = a.hex, Text = SignSafe(a.hex) }; photo = Photo.Into(body, Vector2.zero, new Vector2(860, 372), new Vector2(720, 260), "brand" + spec.Id + a.hex + a.trim + name, Shapes.Hex("#BFD9EC"), r => Airframe.Parked(r, "Plane", Vector3.zero, 0, spec, coat).gameObject, 62, 7); Ui.Place(photo.rectTransform, Vector2.zero, Mid, new Vector2(1236, 474), new Vector2(712, 236)); }
            // Two pots of paint: the one you're mixing is bigger.
            Image[] pots = new Image[2]; void Pots() { for (int i = 0; i < 2; i++) { pots[i].color = Shapes.Hex(i == 0 ? a.hex : a.trim); pots[i].transform.localScale = Vector3.one * (i == which ? 1.14f : 0.92f); } }
            for (int i = 0; i < 2; i++) { int k = i; var b = Hud.Pill(body, "", Color.white, Color.white, 20, () => { which = k; Read(); Pots(); wheel.SetVerticesDirty(); }); pots[i] = (Image)b.targetGraphic; Ui.Place(pots[i].rectTransform, Vector2.zero, Mid, new Vector2(620, 520 - i * 190), new Vector2(150, 150)); AirIcon(b.transform, i == 0 ? "paintbrush" : "sparkles", new Vector2(75, 86), 62); AirText(b.transform, i == 0 ? "Main" : "Second", 21, Color.white, new Vector2(75, 26), new Vector2(140, 28)); }
            // Pairs that go together, if you'd rather start from one.
            (string, string)[] sets = { ("#12315E", "#2D6CDF"), ("#0F5C4A", "#F2C230"), ("#7A1F2B", "#E8B48A"), ("#1B1D22", "#E8742A"), ("#5B2A86", "#29B6C9"), ("#C8452F", "#1E2A3A"), ("#0E7C86", "#FF7FA8"), ("#3A4A2A", "#D9A441") }; for (int i = 0; i < sets.Length; i++) { var (m, t2) = sets[i]; var b = Hud.Pill(body, "", Shapes.Hex(m), Color.white, 20, () => { a.hex = m; a.trim = t2; Read(); Changed(); Plane(); }); Ui.Place(((Image)b.targetGraphic).rectTransform, Vector2.zero, Mid, new Vector2(58 + i * 56, 66), new Vector2(50, 50)); var dot = AirPanel(b.transform, Shapes.Hex(t2), new Vector2(34, 16), new Vector2(24, 24), 8); dot.raycastTarget = false; }
            void Changed() { termDirty = true; Pots(); wheel.SetVerticesDirty(); show.SetVerticesDirty(); }
            var grab = wheel.gameObject.AddComponent<AirGrab>(); grab.On = body; int part = 0; void Mix(Vector2 p) { if (part == 1) { var d = p - TermWheelAt; hue = Mathf.Repeat(Mathf.Atan2(d.y, d.x) / (2 * Mathf.PI), 1); sat = Mathf.Clamp01(d.magnitude / WheelR); if (val < 0.12f) val = 0.6f; } else if (part == 2) val = Mathf.Clamp((p.x - 60) / 380, 0.06f, 1); else return; string hex = "#" + ColorUtility.ToHtmlStringRGB(Color.HSVToRGB(hue, sat, val)); if (which == 0) a.hex = hex; else a.trim = hex; Changed(); }
            grab.Down = p => { part = (p - TermWheelAt).magnitude < WheelR + 24 ? 1 : p.y > 112 && p.y < 186 && p.x < 480 ? 2 : 0; grabbedOn = p; Mix(p); }; grab.Move = Mix; grab.Up = p => { if (part != 0) Plane(); part = 0; };
            // The fleet: all of them at once, or only the ones you buy from now on.
            int cost = 0, n = Save.planes.Count;
            if (n > 0) { var all = Hud.Pill(body, "Paint the whole fleet", Hud.Mint, Hud.Ink, 24, () => FleetPaint()); Ui.Place(((Image)all.targetGraphic).rectTransform, Vector2.zero, Mid, new Vector2(1048, 66), new Vector2(330, 84)); }
            var next = Hud.Pill(body, "", new Color(1, 1, 1, 0.14f), Color.white, 22, null); Ui.Place(((Image)next.targetGraphic).rectTransform, Vector2.zero, Mid, new Vector2(1410, 66), new Vector2(350, 84)); var tick = AirIcon(next.transform, a.term.dress ? "check-mark-button" : "cross-mark", new Vector2(44, 42), 46); AirText(next.transform, "New planes come\nin these colors", 21, Color.white, new Vector2(206, 42), new Vector2(260, 60), TextAnchor.MiddleLeft); next.onClick.AddListener(() => { a.term.dress = !a.term.dress; tick.sprite = ActIcons.Art(a.term.dress ? "check-mark-button" : "cross-mark"); Sfx("click_002", 0.4f); });
            void FleetPaint() { cost = 0; int left = 0; foreach (var p in Save.planes) if (p.fin != a.hex || p.stripe != a.trim || p.engine != a.hex) { cost += 1500 + AirSeats(p) * 60; left++; } if (left == 0) { Toast("They're all wearing it already"); return; } Hud.OpenDial("Paint " + (left == 1 ? "one plane" : left + " planes"), new List<RadialDial.Item> { new RadialDial.Item { Label = "Paint them", Sub = "Tails, stripes and engines. Bodies stay as they are.", Tag = Dollars(cost), Icon = "paintbrush", Tint = Shapes.Hex(a.hex), Enabled = Funds >= cost, Pick = () => { Spend(cost, "Fleet paint"); foreach (var p in Save.planes) { p.fin = p.engine = a.hex; p.stripe = a.trim; } PlanesReplaced(); Sfx("jingle_money", 0.5f); if (!Shooting) Save.Write(); } }, new RadialDial.Item { Label = "Leave them", Icon = "waving-hand", Pick = () => { } } }, new RadialDial.Options { Icon = "artist-palette" }); }
            Pots(); Plane();
        }
        static int AirSeats(OwnedPlane p) => Airline.Seats(p.Spec);

        /// The terminal's front with your colors on it, a gate desk, and what your people wear.
        static void DrawBrand(AirSheet s, Color sign, Color sign2, Color main, Color trim)
        {
            void R(float x0, float y0, float x1, float y1, Color low, Color high) => s.Quad(new Vector2(x0, y0), new Vector2(x0, y1), new Vector2(x1, y1), new Vector2(x1, y0), low, high, high, low); void B(float x0, float y0, float x1, float y1, Color c) => R(x0, y0, x1, y1, c, c); Color K(string h) => Shapes.Hex(h);
            // The front: a glass hall under a long roof, a band with the name on it, doors.
            R(1140, 130, 1592, 350, K("#BFD9EC"), K("#8FB9DA")); B(1140, 130, 1592, 146, K("#8A9098")); R(1160, 146, 1572, 292, K("#4E7593"), K("#7FA6C2")); for (int i = 0; i <= 12; i++) B(1160 + i * 34.3f - 1.5f, 146, 1160 + i * 34.3f + 1.5f, 292, K("#E6EBF0")); B(1160, 216, 1572, 219, K("#E6EBF0")); B(1150, 292, 1582, 340, sign); B(1150, 286, 1582, 292, sign2); s.Quad(new Vector2(1140, 340), new Vector2(1170, 354), new Vector2(1562, 354), new Vector2(1592, 340), K("#DDE3E8"), K("#F4F6F8"), K("#F4F6F8"), K("#DDE3E8")); foreach (float x in new[] { 1240f, 1366, 1492 }) { B(x - 22, 146, x + 22, 192, K("#1E2C3A")); B(x - 28, 192, x + 28, 200, sign2); B(x - 1, 146, x + 1, 192, K("#8FA3B8")); }
            // The gate: a desk with your color on it, the sign over the door.
            R(880, 130, 1130, 350, K("#33475A"), K("#4A6076")); B(880, 130, 1130, 146, K("#2B4C78")); B(950, 146, 1062, 172, K("#22303F")); B(944, 172, 1068, 202, sign); B(896, 146, 936, 192, K("#EDEFF1")); B(896, 154, 936, 184, sign);
            // Two of your people.
            void Who(float x, Color coat, bool suit, Color skin, Color hair) { B(x - 15, 146, x - 2, 200, K("#1E2430")); B(x + 2, 146, x + 15, 200, K("#1E2430")); s.Quad(new Vector2(x - 19, 196), new Vector2(x - 25, 262), new Vector2(x + 25, 262), new Vector2(x + 19, 196), coat, coat, coat, coat); foreach (int e in new[] { -1, 1 }) { s.Line(new Vector2(x + e * 24, 256), new Vector2(x + e * 31, 206), 6.5f, coat); s.Disc(new Vector2(x + e * 31, 200), 6, skin); } if (suit) { s.Quad(new Vector2(x, 226), new Vector2(x - 9, 262), new Vector2(x + 9, 262), new Vector2(x, 226), Color.white, Color.white, Color.white, Color.white); s.Quad(new Vector2(x, 226), new Vector2(x - 3, 258), new Vector2(x + 3, 258), new Vector2(x, 226), trim, trim, trim, trim); s.Box(new Vector2(x + 14, 244), new Vector2(10, 5), 0, K("#C9A227")); } else { s.Line(new Vector2(x - 20, 222), new Vector2(x + 20, 222), 3, K("#E8EDF2")); s.Line(new Vector2(x - 21, 236), new Vector2(x + 21, 236), 2, main); } B(x - 6, 260, x + 6, 272, skin); s.Disc(new Vector2(x, 288), 19, hair); s.Disc(new Vector2(x, 283), 16, skin); }
            Who(1008, main, true, K("#C98F6B"), K("#2A1C14")); Who(1090, trim, false, K("#F0C8A8"), K("#6B4423"));
        }
    }

    /// Tells somebody when the page it sits on has gone.
    public class AirGone : MonoBehaviour { public Action Then; void OnDestroy() => Then?.Invoke(); }
}
