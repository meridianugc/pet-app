using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace PocketPet
{
    /// Who you love and what you've told them.
    [Serializable]
    public class LoveSave
    {
        public string who = ""; public int ring = -1, worn = -1, place = -1, wear, weddingDay = -1, wedOn = -1, weddings; public bool engaged, married, livesIn, away; public List<string> guests = new List<string>();
        public int movedDay = -1, fixUps, fixDay = -1, borrowDay = -1, borrowed = -1, foundDay = -1, ateDay = -1, lied, awayDay = -1, arrests, loot, seenDay = -1; public float trust = 70; public bool knows, straight;
        public string kid = ""; public int kidDay = -1, kidAsk = -1, kidLook, rideDay = -1, rides, drawings, drawDay = -1, kidKnows = -1, askDay = -1; public bool kidOk;
        public string tripWho = "", tripCity = ""; public int tripDay = -1, tripStage; public List<string> tripDone = new List<string>();
        public int nights, night = -1, nightDay = -1; public string nightWho = ""; public int[] nightDone = new int[8];
    }

    /// Living together. They come home from their own day, cook, eat with you, watch TV on their side of the sofa and sleep on theirs of the
    /// bed. They move the furniture's little things around, take your car to work, and one evening they find the money. What you say then
    /// decides how the rest of it goes: come clean, keep lying, or go straight and mean it.
    public partial class Life
    {
        internal enum HomeDo { None, Bed, Coffee, Cook, Eat, Sofa, Read, Tidy, Cash, Draw, Play, Stand }

        /// Somebody who lives with you: the way round the furniture, and what they're doing.
        class Housemate
        {
            public Avatar A; public HomeDo Do, Was; public Vector3 Goal; public float Yaw, Seat, Stuck, PathAt, Next; public bool There, Lie; public List<Vector2Int> Path; public int Step; public HouseGrid Grid; public Thing At;
        }

        struct Stage { public HouseGrid G; public List<Thing> T; public Transform Root; public Vector3 Door; public string Key; public Thing Of(string id) => T.Find(x => x != null && x.Id == id); }

        readonly Housemate loveMate = new Housemate(); string loveStage; Transform loveSet; float loveSaid, loveIn, loveGone; Transform loveMeal, loveCash; bool loveScene; int borrowStep; RaceDriver borrowBot; string lovePans;

        /// The home you're in (or on the lawn of), if somebody could live there.
        Stage? HomeStage()
        {
            if (InHouse) return null; if (ShopIn != null) { if (ShopIn.Things.Find(x => x != null && x.Id == "bed") == null || ShopIn.Things.Find(x => x != null && x.Id == "stove") == null || ShopIn.Things.Find(x => x != null && x.Id == "table") == null) return null; return new Stage { G = ShopIn.Grid, T = ShopIn.Things, Root = ShopIn.transform, Door = ShopIn.Exit != null ? ShopIn.Exit.Stand : You.transform.position, Key = ShopIn.name + ShopIn.O }; }
            if (Inside || Flat(MePos - new Vector3(7, 0, 4)).sqrMagnitude > 55 * 55 || Mathf.Abs(MePos.y) > 4) return null; return new Stage { G = Home.Grid, T = Home.Things, Root = Home.transform, Door = new Vector3(5.5f, 0, -0.6f), Key = "maple" };
        }

        void LoveTick()
        {
            if (L == null || !Save.created && !Shooting) return; float dt = Time.deltaTime; var me = InCar ? MePos : You.transform.position; WeddingTick(dt, me); if (wedOn) return; NightTick(dt, me); if (nightOn) return;
            var st = HomeStage(); if (st == null) loveStage = null; else if (st.Value.Key != loveStage) { loveStage = st.Value.Key; DressHome(st.Value); }
            MateTick(dt, me, st); KidTick(dt, me, st); BorrowTick(dt); if (Save.wanted >= 2 && L.knows && L.livesIn && !L.away && loveSaid < Time.time && Love != null && st == null) { loveSaid = Time.time + 400; Notify("lookout", Love.P.First, Pick(new[] { "There's a car across the street with two men in it. Don't come home yet.", "They drove past twice. I turned the lights off. Take the long way.", "Are you okay? Don't tell me where. Just say okay." }), null, null, 6); }
        }

        bool PartnerIn => L.livesIn && !L.away && Love != null;
        static bool Weekend(int day) => !Careers.IsWorkday(day);

        /// What somebody who lives here would be doing now.
        HomeDo MateDoes(int hourly)
        {
            float h = Save.minute / 60f; if (h >= 22.7f || h < 6.6f) return HomeDo.Bed; if (h < 8) return HomeDo.Coffee; if (!Weekend(Save.day) && h < 17) return HomeDo.None; if (h >= 17 && h < 18.4f || Weekend(Save.day) && h >= 12 && h < 12.8f) return HomeDo.Cook; if (h >= 18.4f && h < 19.4f) return HomeDo.Eat; if (h >= 19.4f) return hourly % 3 == 2 ? HomeDo.Read : HomeDo.Sofa;
            return (hourly % 4) switch { 0 => HomeDo.Tidy, 1 => HomeDo.Read, 2 => HomeDo.Sofa, _ => HomeDo.Coffee };
        }

        void MateTick(float dt, Vector3 me, Stage? st)
        {
            var t = Love; if (t == null) return; bool mine = t.Mode == 4; if (!PartnerIn || t.Mode == 2 || t.Mode == 5 || t.Mode == 8 || guest == t) { if (mine) LetGo(t); return; }
            var does = st == null ? HomeDo.None : loveScene ? HomeDo.Cash : MateDoes((int)(Now / 60)); if (st == null || does == HomeDo.None) { if (mine && (st == null || !Seen(t.Look.transform.position))) LetGo(t); if (st == null) loveGone += dt; if (mine && st != null) { var h0 = loveMate; if (h0.Do != HomeDo.Stand) { h0.Do = HomeDo.Stand; Aim(h0, st.Value, st.Value.Door, 180, 0, false); GetUp(h0); } h0.Grid = st.Value.G; Steps(h0, dt, me); if (h0.There) LetGo(t); } return; }
            var s = st.Value; var m = loveMate; if (!mine) { if (guest != null) return; t.Mode = 4; t.Route.Clear(); t.Arrived = null; StandUpTownie(t); t.Look.gameObject.SetActive(true); m.A = t.Look; m.Do = HomeDo.None; m.Grid = s.G; RingOn(t.Look, L.married ? L.worn : -1); }
            if (m.A != t.Look || m.Grid != s.G) { m.A = t.Look; m.Do = HomeDo.None; m.Grid = s.G; } if (Scared.On(m.A) || TalkingTo(t)) return;
            // They found it. It's all on the table.
            if (!loveScene && Suspicious && does != HomeDo.Bed) { loveScene = true; does = HomeDo.Cash; }
            if (m.Do != does) { bool first = m.Do == HomeDo.None; GetUp(m); m.Do = does; Give(m, s, does); if (first && !Seen(m.Goal) || first && Save.day != L.seenDay && loveGone > 6) { m.A.transform.position = m.Goal; Settle(m); } else if (first) m.A.transform.position = s.Door; }
            Steps(m, dt, me); if (InCar) return; float near = Flat(m.A.transform.position - me).magnitude; bool close = near < 1.5f && Mathf.Abs(m.A.transform.position.y - me.y) < 1.2f;
            if (m.Do == HomeDo.Cash) { if (m.There && near < 4.5f && !Hud.Busy) StartCoroutine(TheMoney(t)); return; }
            // Hello, when you come in after a while.
            if (loveGone > 90 && near < 6 && does != HomeDo.Bed) { loveGone = 0; m.A.LookAt = me + Vector3.up * 1.6f; Reply(t, Hello(t)); } if (near > 7) m.A.LookAt = null;
            if (does == HomeDo.Eat || does == HomeDo.Cook && m.There) SetDinner(s, does == HomeDo.Eat); else if (loveMeal != null && does != HomeDo.Cook) { Destroy(loveMeal.gameObject); loveMeal = null; }
            if (does == HomeDo.Eat && m.There && L.ateDay != Save.day) { var tab = s.Of("table"); if (tab != null && You.Current == null && Flat(tab.transform.position - me).magnitude < 2.6f + 0.5f || tab != null && Flat(tab.Stand - me).magnitude < 1.6f) { JobButton("fork-and-knife-with-plate", () => Dinner(t, tab), 0, Hud.Mint); return; } }
            if (close && !Hud.Busy && does != HomeDo.Bed && You.Current == null) JobButton("kiss-mark", () => StartCoroutine(QuickKiss(t)), 0, Pink);
            if (does == HomeDo.Bed || loveSaid > Time.time || near > 5 || !m.There) return; loveSaid = Time.time + 55; Reply(t, HomeTalk(t, does));
        }

        void LetGo(Townie t) { GetUp(loveMate); t.Mode = 0; t.SpotIndex = -1; t.Look.LookAt = null; loveMate.Do = HomeDo.None; loveMate.A = null; if (loveMeal != null) { Destroy(loveMeal.gameObject); loveMeal = null; } if (loveCash != null) { Destroy(loveCash.gameObject); loveCash = null; } loveScene = false; if (Slot(Save.minute) < 0) { t.Look.gameObject.SetActive(false); t.Mode = 3; } else PlaceForNow(t, true); }

        void Aim(Housemate m, Stage s, Vector3 at, float yaw, float seat, bool lie) { m.Goal = at; m.Yaw = yaw; m.Seat = seat; m.Lie = lie; m.There = false; m.Path = null; m.Stuck = 0; m.PathAt = 0; }

        /// Where each thing is done. The sofa, the table and the bed have your side and theirs.
        void Give(Housemate m, Stage s, HomeDo what, float share = 0.62f)
        {
            Thing at = s.Of(what switch { HomeDo.Bed => "bed", HomeDo.Coffee => "coffee", HomeDo.Cook => "stove", HomeDo.Eat => "table", HomeDo.Cash => "table", HomeDo.Sofa => "sofa", HomeDo.Read => "armchair", HomeDo.Tidy => "bookcase", HomeDo.Draw => "table", _ => "table" }) ?? s.Of(what == HomeDo.Read ? "sofa" : what == HomeDo.Coffee ? "stove" : what == HomeDo.Tidy ? "dresser" : "table"); m.At = at; if (at == null) return;
            var turn = Quaternion.Euler(0, at.SeatYaw, 0);
            switch (what)
            {
                case HomeDo.Bed: Aim(m, s, at.Seat + turn * Vector3.right * share, at.SeatYaw, 0, true); break;
                case HomeDo.Sofa: Aim(m, s, at.Seat + turn * Vector3.right * share, at.SeatYaw, at.SeatHeight > 0 ? at.SeatHeight : 0.45f, false); break;
                case HomeDo.Read: Aim(m, s, at.Seat, at.SeatYaw, at.SeatHeight > 0 ? at.SeatHeight : 0.45f, false); break;
                case HomeDo.Eat: case HomeDo.Draw: { var mid = Bulk(at.transform).center; var off = Flat(at.Seat - mid); var seat = mid - off; seat.y = at.Seat.y; if (what == HomeDo.Draw) seat = Flat(mid) + Quaternion.Euler(0, 90, 0) * off * 1.15f + Vector3.up * at.Seat.y; Aim(m, s, off.magnitude > 0.3f ? seat : at.Stand, off.magnitude > 0.3f ? Quaternion.LookRotation(Flat(mid - seat)).eulerAngles.y : at.Face, off.magnitude > 0.3f && ChairNear(at, seat) ? at.SeatHeight > 0 ? at.SeatHeight : 0.45f : 0, false); break; }
                default: Aim(m, s, at.Stand, at.Face, 0, false); break;
            }
            if (what == HomeDo.Cash) PileCash(at);
        }

        static bool ChairNear(Thing table, Vector3 at) { foreach (var r in table.transform.parent.GetComponentsInChildren<Renderer>()) { if (r.transform.IsChildOf(table.transform)) continue; var b = r.bounds; if (b.size.x < 1 && b.size.z < 1 && b.size.y > 0.5f && b.size.y < 1.4f && Mathf.Abs(b.center.x - at.x) < 0.4f && Mathf.Abs(b.center.z - at.z) < 0.4f) return true; } return false; }

        static Bounds Bulk(Transform t) { var all = t.GetComponentsInChildren<Renderer>(); if (all.Length == 0) return new Bounds(t.position, Vector3.one * 0.5f); var b = all[0].bounds; foreach (var r in all) b.Encapsulate(r.bounds); return b; }

        void GetUp(Housemate m)
        {
            if (m.A == null) return; HandsOf(m.A).Set(PocketPet.Gesture.Kind.None); if (!m.There) return; m.There = false; var t = m.A.transform; m.A.Body.localRotation = Quaternion.identity; if (m.Seat > 0 || m.Lie) { var stand = m.At != null ? m.At.Stand : t.position; stand.y = m.At != null ? m.At.Stand.y : 0; t.position = stand; } m.A.Play("idle", true, true); if (lovePans != null) { lovePans = null; foreach (Transform c in t) if (c.name == "Held") Destroy(c.gameObject); }
        }

        void Settle(Housemate m)
        {
            m.There = true; m.Stuck = 0; var t = m.A.transform; var hands = HandsOf(m.A); t.rotation = Quaternion.Euler(0, m.Yaw, 0); if (m.Lie) { t.position = m.Goal + Vector3.up * 0.12f; m.A.Play("idle", false, true); m.A.Body.localRotation = Quaternion.Euler(-90, 0, 0); return; }
            if (m.Seat > 0) { t.position = new Vector3(m.Goal.x, m.Goal.y + (m.Goal.y > 0.3f && m.Goal.y < 0.7f ? 0 : m.Seat) + Sim.SitLift, m.Goal.z); m.A.Freeze("sitdown"); } else { t.position = m.Goal; m.A.Play("idle", false, true); }
            switch (m.Do) { case HomeDo.Coffee: hands.Set(PocketPet.Gesture.Kind.Sip); break; case HomeDo.Cook: hands.Set(PocketPet.Gesture.Kind.Pour, m.At?.Touch); break; case HomeDo.Tidy: hands.Set(PocketPet.Gesture.Kind.Wipe, m.At?.Touch); break; case HomeDo.Read: hands.Set(PocketPet.Gesture.Kind.Text); break; case HomeDo.Eat: hands.Set(PocketPet.Gesture.Kind.Rest); break; case HomeDo.Draw: hands.Set(PocketPet.Gesture.Kind.Write); break; case HomeDo.Cash: hands.Set(PocketPet.Gesture.Kind.Arms); break; case HomeDo.Sofa: hands.Set(PocketPet.Gesture.Kind.Rest); break; }
        }

        /// Walking there: round the furniture and round you.
        void Steps(Housemate m, float dt, Vector3 me)
        {
            if (m.There || m.A == null) return; var t = m.A.transform; var walkTo = (m.Seat > 0 || m.Lie) && m.At != null ? m.At.Stand : m.Goal; var to = Flat(walkTo - t.position); if (to.magnitude < 0.14f || m.Stuck > 5) { Settle(m); return; } float now = Time.time;
            if (m.Path == null || now > m.PathAt) { m.PathAt = now + 2.5f; var a = HouseGrid.ToCell(t.position); var b = HouseGrid.ToCell(walkTo); if (!m.Grid.Walkable(a)) a = m.Grid.NearestWalkable(a, b); if (!m.Grid.Walkable(b)) b = m.Grid.NearestWalkable(b, a); m.Path = m.Grid.FindPath(a, b); m.Step = m.Path != null && m.Path.Count > 1 && Flat(HouseGrid.ToWorld(m.Path[0]) - t.position).magnitude < 0.75f ? 1 : 0; }
            var next = m.Path != null && m.Step < m.Path.Count - 1 ? HouseGrid.ToWorld(m.Path[m.Step]) : walkTo; var way = Flat(next - t.position); if (way.magnitude < 0.3f && m.Path != null && m.Step < m.Path.Count - 1) { m.Step++; return; } var push = Vector3.zero; var off = Flat(t.position - me); float d = off.magnitude; if (d < 0.8f && d > 0.01f) push = off / d * (0.8f - d) + Vector3.Cross(Vector3.up, off / d) * (0.8f - d);
            float speed = 1.25f * m.A.transform.localScale.y; var move = (way.normalized + push * 1.4f).normalized * Mathf.Min(speed * dt, way.magnitude); var was = t.position; var want = was + move; if (m.Grid.Walkable(HouseGrid.ToCell(want)) || !m.Grid.Walkable(HouseGrid.ToCell(was))) t.position = want; else t.position += way.normalized * speed * dt * 0.6f; if ((t.position - was).magnitude < speed * dt * 0.3f || m.Path == null) m.Stuck += dt; t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(way + Vector3.forward * 1e-4f), dt * 7); m.A.Play("walk", false, true);
        }

        string Hello(Townie t)
        {
            float h = Save.minute / 60f; if (Save.arrests > L.arrests) return "They called me from the station. THE STATION."; if (h < 5) return "Do you know what time it is?"; if (L.trust < 35) return "Oh. You're home."; if (!L.married && L.movedDay == Save.day) return "Hi, roommate."; if (h > 17 && h < 19.4f && L.ateDay != Save.day) return "Hey you. Sit down in a minute, I'm cooking.";
            return Pick(new[] { "There you are.", "Hi, you.", "Good day? Bad day? Medium day?", "Shoes. Shoes! I just did the floor.", "Come here. I missed your face." });
        }

        string HomeTalk(Townie t, HomeDo does) => does switch
        {
            HomeDo.Cook => Pick(new[] { "Taste this. More salt? It's more salt.", "Don't lift the lid. I can hear you lifting the lid.", "It's my grandmother's recipe. Sort of. She'd hate it." }),
            HomeDo.Sofa => Pick(new[] { "No spoilers. I mean it.", "They're so going to break up in this one.", "Your feet are on my side.", "One more episode. It's a short one. It isn't." }),
            HomeDo.Read => Pick(new[] { "Mm? Sorry. It's getting good.", "Listen to this sentence.", "Somebody in this book is hiding something. It's always the nice one." }),
            HomeDo.Tidy => Pick(new[] { "Why do we own three staplers?", "I found a receipt for a crowbar. Do we have a crowbar?", "There. Doesn't that look better? Say it looks better." }),
            HomeDo.Coffee => Pick(new[] { "Don't talk to me yet. Okay, now you can.", "You were talking in your sleep. Who's \"the driver\"?", "I made enough for you. It's a lot. We're awake people now." }),
            HomeDo.Eat => L.ateDay == Save.day ? "That was a good one, right?" : "It's getting cold!", _ => "Hm?"
        };

        IEnumerator QuickKiss(Townie t)
        {
            if (wedOn) yield break; wedOn = true; ShowScoreButton(null); var m = loveMate; bool seated = m.There && m.Seat > 0; var a = You.transform; var b = t.Look.transform; You.ResetAll(); if (!seated) { var way = Flat(a.position - b.position).normalized; b.rotation = Quaternion.LookRotation(way); a.rotation = Quaternion.LookRotation(-way); var from = a.position; var close = b.position + way * 0.5f; close.y = a.position.y; Sfx("ui_confirmation_002", 0.2f); yield return Over(1.5f, x => { a.position = Vector3.Lerp(from, close, Mathf.Sin(x * Mathf.PI)); WoundPose.On(You.Look).Bend = WoundPose.On(t.Look).Bend = 0.14f * Mathf.Sin(x * Mathf.PI); }); a.position = from; WoundPose.Off(You.Look); WoundPose.Off(t.Look); }
            else yield return Over(1.0f, x => WoundPose.On(You.Look).Bend = 0.5f * Mathf.Sin(x * Mathf.PI)); WoundPose.Off(You.Look); Burst(t.Head, Pink); if (kissDay != Save.day) { kissDay = Save.day; L.trust = Mathf.Min(100, L.trust + 1); t.B.romance = Mathf.Min(100, t.B.romance + 3); t.B.lastDay = Save.day; Save[Need.Social] = Mathf.Min(100, Save[Need.Social] + 15); } Reply(t, L.trust < 35 ? "..." : Pick(new[] { "Mm. Hi.", "Coffee breath. I don't care.", "What was that for?", "Again tomorrow, please." })); wedOn = false; m.Next = Time.time + 6;
        }
        int kissDay = -1;

        // ---------- Dinner ----------

        /// The pan while it's cooking, then two plates across from each other.
        void SetDinner(Stage s, bool served)
        {
            string want = served ? "Dinner" : "Pan"; if (loveMeal != null && loveMeal.name == want) return; if (loveMeal != null) Destroy(loveMeal.gameObject); var th = s.Of(served ? "table" : "stove"); if (th == null) return; loveMeal = new GameObject(want).transform; loveMeal.SetParent(transform, false); var b = Bulk(th.transform); var k = new Kit(); var black = Shapes.Mat(Shapes.Hex("#23242A"), 0.6f); var china = Shapes.Mat(Shapes.Hex("#F7F4EE"), 0.75f); int dish = Save.day % 3; var food = Shapes.Mat(Shapes.Hex(new[] { "#D9A23C", "#B5482E", "#7FA65A" }[dish]), 0.35f); var green = Shapes.Mat(Shapes.Hex("#4E8F3A"), 0.3f);
            if (!served) { float top = 0.95f; if (b.max.y > 0.7f && b.max.y < 1.15f) top = b.max.y; var c = new Vector3(b.center.x - 0.12f, top + 0.012f, b.center.z); k.Cyl(black, c, 0.135f, 0.05f, 22, true, 0.5f, 0.155f); k.Cyl(food, c + Vector3.up * 0.03f, 0.125f, 0.022f, 20); k.Tube(black, c + new Vector3(0.14f, 0.045f, 0), c + new Vector3(0.36f, 0.07f, 0.02f), 0.012f, 8); for (int i = 0; i < 7; i++) k.Dome(i % 2 == 0 ? green : food, c + new Vector3(Mathf.Cos(i * 2.4f), 0, Mathf.Sin(i * 2.4f)) * 0.07f + Vector3.up * 0.05f, 0.018f, 0.014f, 8, 3); k.Build(loveMeal, "Pan"); return; }
            var mid = new Vector3(b.center.x, Mathf.Min(b.max.y, 0.8f), b.center.z); if (b.max.y > 1.0f) mid.y = 0.79f; var off = Flat(th.Seat - mid); if (off.sqrMagnitude < 0.05f) off = Vector3.back; off = off.normalized * Mathf.Min(0.26f, off.magnitude * 0.4f);
            foreach (int e in new[] { -1, 1 }) { var c = mid + off * e + Vector3.up * 0.003f; k.Cyl(china, c, 0.085f, 0.014f, 28, true, 0.5f, 0.128f); k.Dome(food, c + Vector3.up * 0.012f, 0.072f, 0.034f, 16, 4); k.Dome(green, c + new Vector3(0.05f, 0.012f, 0.03f), 0.026f, 0.02f, 8, 3); var side = Vector3.Cross(off.normalized, Vector3.up); var steel = Shapes.Mat(Shapes.Hex("#D3D7DC"), 0.85f); foreach (int q in new[] { -1, 1 }) k.Box(steel, c + side * 0.165f * q + Vector3.up * 0.004f, new Vector3(0.014f, 0.004f, 0.17f), Quaternion.LookRotation(off), Vector2.one, true); var g = c + side * 0.17f + off.normalized * -0.13f; k.Cyl(Town.Fit.HouseGlass, g, 0.028f, 0.09f, 14, true, 0.5f, 0.034f); }
            k.Build(loveMeal, "Plates"); Town.Fit.Make(loveMeal, "candles", mid + Vector3.up * 0.002f, 0, new Vector3(0.2f, 0.2f, 0.2f), 1);
        }

        void Dinner(Townie t, Thing table)
        {
            if (You.Current != null) return; L.ateDay = Save.day; ShowScoreButton(null); You.Use(table, new Act { Name = "Dinner together", Minutes = 40, Main = Need.Hunger, Gain = 95, Also = new[] { (Need.Social, 45f), (Need.Fun, 15f) }, Pose = Pose.Sit, Prop = "plate", Hidden = true, Line = Pick(new[] { "This smells incredible.", "Is that saffron?", "You made this? For real?" }), OnDone = l => { L.trust = Mathf.Min(100, L.trust + 3); t.B.friend = Mathf.Min(100, t.B.friend + 2); t.B.lastDay = Save.day; Reply(t, DinnerTalk(t)); Save.Write(); } }); if (Speed == 0) SetSpeed(1);
        }

        string DinnerTalk(Townie t) => L.kid != "" && UnityEngine.Random.value < 0.4f ? L.kid + " said your name for show and tell today." : L.knows ? Pick(new[] { "I don't want details. I want you home by eleven.", "I told my sister you're in logistics. You're in logistics.", "Be careful this week. Please." }) : L.lied > 0 ? "So. How's the... \"friend\"? The one with the bag." : Pick(new[] { "We should do this every night. We should also order in every night.", "Tell me one good thing and one bad thing.", "My mother asked what you do again. I said it's complicated." });

        // ---------- The money ----------

        bool Suspicious => !L.knows && !loveScene && L.movedDay >= 0 && Save.day - L.movedDay >= 2 && Save.dirty + Save.safeCash > 15000 && (L.foundDay < 0 || Save.day - L.foundDay >= 5) && Save.minute > 17 * 60 && Save.wanted == 0;

        void PileCash(Thing table)
        {
            if (loveCash != null) return; loveCash = new GameObject("The money").transform; loveCash.SetParent(transform, false); var b = Bulk(table.transform); var c = new Vector3(b.center.x, b.max.y > 1.0f ? 0.79f : b.max.y, b.center.z); var k = new Kit(); var green = Shapes.Mat(Shapes.Hex("#6E8F63"), 0.2f); var band = Shapes.Mat(Shapes.Hex("#E9DFC2"), 0.2f); var bag = Shapes.Mat(Shapes.Hex("#2B2D33"), 0.15f); int n = Mathf.Clamp((Save.dirty + Save.safeCash) / 5000, 4, 34); var rng = new System.Random(4);
            for (int i = 0; i < n; i++) { int col = i % 8, up = i / 8; var p = c + new Vector3(-0.45f + col % 4 * 0.18f + (float)rng.NextDouble() * 0.02f, 0.018f + up * 0.034f, -0.1f + col / 4 * 0.1f); float yaw = (float)rng.NextDouble() * 14 - 7; k.Box(green, p, new Vector3(0.156f, 0.032f, 0.066f), yaw, 0.5f, true, true); k.Box(band, p, new Vector3(0.03f, 0.033f, 0.067f), yaw); }
            k.Box(bag, c + new Vector3(0.44f, 0.10f, 0), new Vector3(0.24f, 0.2f, 0.34f), 8, 0.5f, true); k.Tube(bag, c + new Vector3(0.40f, 0.2f, -0.08f), c + new Vector3(0.40f, 0.27f, 0), 0.012f, 6); k.Tube(bag, c + new Vector3(0.40f, 0.27f, 0), c + new Vector3(0.40f, 0.2f, 0.08f), 0.012f, 6); k.Build(loveCash, "Bricks and a bag");
        }

        IEnumerator TheMoney(Townie t)
        {
            if (wedOn) yield break; wedOn = true; ShowScoreButton(null); var a = t.Look; var p = t.P; int said = -1; HandsOf(a).Set(PocketPet.Gesture.Kind.Arms); You.ResetAll(); float w0 = 0; void Face() { var to = Flat(You.transform.position - a.transform.position) + Vector3.forward * 1e-4f; a.transform.rotation = Quaternion.Slerp(a.transform.rotation, Quaternion.LookRotation(to), Time.deltaTime * 5); a.LookAt = You.Head; }
            Reply(t, L.lied > 0 ? "It's back. There's more of it. And you said it was a friend's." : L.foundDay >= 0 ? "I wasn't looking for it. I was looking for the good scissors." : "I was looking for the good scissors."); yield return Over(3, x => Face()); Reply(t, "What is this?"); yield return Over(1.6f, x => Face());
            var items = new List<RadialDial.Item> { new RadialDial.Item { Label = "Come clean", Icon = "red-heart", Sub = "All of it. The money, the nights, everything", Tint = Hud.Mint, Pick = () => said = 0 }, new RadialDial.Item { Label = "Keep lying", Icon = "joker", Sub = L.lied > 0 ? "The friend again" : "\"I'm holding it for a friend\"", Tint = Hud.Coral, Pick = () => said = 1 }, new RadialDial.Item { Label = "Go straight", Icon = "check-mark-button", Sub = "Tell the truth, and promise it stops. It has to stop", Tint = Hud.Gold, Pick = () => said = 2 } };
            Hud.OpenDial("What is this?", items, new RadialDial.Options { Icon = "money-bag", MustPick = true }); while (said < 0) { w0 += Time.unscaledDeltaTime; if (Shooting && w0 > 3 && moneyPick >= 0) { Hud.Dial?.Close(); said = moneyPick; } Face(); yield return null; }
            L.foundDay = Save.day; HandsOf(a).Set(PocketPet.Gesture.Kind.Talk);
            if (said == 1) { float cool = SkillLevel(Skill.Charisma) * 0.6f; L.lied++; L.trust = Mathf.Max(0, L.trust - Mathf.Max(6, 11 + L.lied * 5 - cool)); Voice.Of(You.Look, L.lied > 1 ? "Same friend. He's... still having trouble." : "I'm holding it for a friend. He's having some trouble with his bank.", MePos); yield return Over(3.4f, x => Face()); Reply(t, L.trust < 30 ? "I'm not stupid. I just love you. Those aren't the same thing." : "A friend. Okay. ...Okay."); }
            else
            {
                L.knows = true; Voice.Of(You.Look, said == 2 ? "It's mine. I did things to get it. And I'm done. I'm really done." : "It's mine. Sit down. I'll tell you all of it.", MePos); yield return Over(4.0f, x => Face()); L.trust = Mathf.Max(said == 2 ? 80 : 60, L.trust + (said == 2 ? 15 : 5)); L.loot = Save.dirty + Save.safeCash; L.straight = said == 2;
                Reply(t, said == 2 ? "Then put it in the safe and don't bring home any more of it. I'll believe you. Don't make me stupid for it." : p.Trait switch { People.Trait.Goofy => "So the crowbar WAS ours.", People.Trait.Confident => "Your bookkeeping is terrible. Move over.", People.Trait.Shy => "I think I knew. I just wanted you to say it.", People.Trait.Warm => "You could have told me. You can always tell me. Are you safe?", People.Trait.Upbeat => "Okay. Okay okay okay. I'm going for a run. I'm coming BACK. I'm just going for a run.", _ => "Thank you for not lying. I hate this. I love you. Both." });
            }
            yield return Over(3.2f, x => Face()); a.LookAt = null; HandsOf(a).Set(PocketPet.Gesture.Kind.None); if (loveCash != null) { Destroy(loveCash.gameObject); loveCash = null; Sfx("impactSoft_medium_000", 0.4f); } loveScene = false; loveMate.Do = HomeDo.None; wedOn = false; Toast(said == 1 ? p.First + " doesn't believe you. Not really." : said == 2 ? "You promised. New dirty money from here on breaks it." : p.First + " knows. They'll warn you when somebody's watching the house."); Save.Write();
        }
        internal int moneyPick = -1;

        /// Every night adds up: what they saw, what they heard, and whether you were there for dinner.
        void LoveNewDay()
        {
            var t = Love; if (L == null) return; if (t == null) { KidNewDay(); return; } int got = Save.dirty + Save.safeCash; int took = Save.arrests - L.arrests; bool lives = L.livesIn && !L.away;
            if (lives)
            {
                if (took > 0) { L.trust -= (L.knows ? 6 : 14) * took; Notify("lovejail", t.P.First, L.knows ? "I got the lawyer. Come home. We'll talk when you've slept." : "Why did the police have your phone? Why did they answer it?", null, null, 6); } if (L.ateDay < Save.day - 3 && Save.day - L.movedDay > 3) L.trust -= 2; if (!L.knows && L.lied > 0) L.trust -= 1; if (L.straight && got > L.loot + 500) { L.straight = false; L.trust -= 28; Notify("broke", t.P.First, "You promised me. There's new money in there. I counted it last week. I COUNT it.", null, null, 7); } else L.trust += L.straight ? 2 : 1; L.loot = L.straight ? Mathf.Min(L.loot, got) : got; L.trust = Mathf.Clamp(L.trust, 0, 100);
                if (L.trust < 22) { L.away = true; L.awayDay = Save.day; Notify("left", t.P.First, "I'm at my sister's. I left you the plant. I don't know how long. Don't call today.", null, null, 8); } else if (L.trust < 40) Toast(t.P.First + " is quiet lately. Be home for dinner. Mean it.", true);
                if (Save.day - Mathf.Max(L.fixDay, L.movedDay) >= 3 && L.fixUps < 8) { L.fixUps++; L.fixDay = Save.day; loveStage = null; }
                L.borrowDay = !Weekend(Save.day) && (Save.day * 7 + 3) % 10 < 3 ? Save.day : -1;
            }
            else if (L.away) { L.trust = Mathf.Min(60, L.trust + 2); if (Save.day - L.awayDay > 14 && L.trust < 30) { t.B.partner = t.B.dating = false; t.B.romance = 20; bool wed = L.married; L.married = L.engaged = L.livesIn = L.away = false; L.who = ""; Notify("over", t.P.First, wed ? "I sent the papers. You'll be fine. You always are. That was sort of the problem." : "I got my things. Take care of yourself.", null, null, 8); } }
            L.arrests = Save.arrests; L.seenDay = -1; KidNewDay();
        }

        /// Your partner's dial grows with you: moving in, the wedding, a family, asking them to come back.
        /// It's over: the drawer, the picture and the ring go with them. A child stays with you.
        void LoveOver(Townie t)
        {
            if (Love != t && L.who != t.P.Id) return; if (t.Mode == 4) LetGo(t); if (L.weddingDay >= 0 && !L.married) { ClearWedding(); L.weddingDay = -1; } L.engaged = L.married = L.livesIn = L.away = false; L.who = ""; L.ring = -1; L.trust = 70; L.wedOn = -1; if (L.kidAsk >= 0 && L.kid == "") { L.kidAsk = -1; L.kidOk = false; } loveStage = null; RingOn(You.Look, -1); Save.Write();
        }

        void LoveItems(Townie t, List<(string, string, bool, Action)> items)
        {
            var b = t.B; if (!b.partner) return; if (L.who == "") L.who = t.P.Id;
            if (L.away) { items.Add(("Come home", L.trust < 34 ? t.P.First + " isn't ready. Flowers, dates, time" : "Say it like you mean it", L.trust >= 34, () => Talk(t, "Come home", 12, "The house is too quiet. Come home.", () => { L.away = false; L.trust = Mathf.Max(L.trust, 45); Bump(t, 5, 5, "The plant better be alive."); Save.Write(); }))); return; }
            if (!L.livesIn) items.Add(("Move in together", b.dates < 4 ? "A few more dates first" : "One key, two people", b.dates >= 4, () => Talk(t, "Move in together", 8, "What if you just... stayed?", () => { L.livesIn = true; L.movedDay = Save.day; L.loot = Save.dirty + Save.safeCash; L.arrests = Save.arrests; Bump(t, 8, 5, "I've had a bag packed for a week."); Toast(t.P.First + " lives with you now, at every home you own."); Save.Write(); })));
            if (L.engaged && L.weddingDay < 0) items.Add(("The wedding", "The place, the people, the outfit", true, () => WeddingPlans(t))); else if (L.engaged && !L.married) items.Add(("Change the wedding", "Another place, other people. You pay again", true, () => { L.weddingDay = -1; ClearWedding(); WeddingPlans(t); }));
            if (L.married && L.kid == "" && L.kidAsk < 0) items.Add(("A family", L.trust < 60 ? "Not while things are like this" : Save.day - L.wedOn < 2 ? "Enjoy the honeymoon first" : "Somebody out there needs a home", L.trust >= 60 && Save.day - L.wedOn >= 2, () => Talk(t, "A family", 15, "There are kids who need a home. We have a home.", () => AskFamily(t))));
        }

        // ---------- What they change ----------

        /// A little more of them in the house every few days, and the wedding picture where everybody sees it.
        void DressHome(Stage s)
        {
            if (loveSet != null) Destroy(loveSet.gameObject); loveSet = null; foreach (var (g, c) in kidCells) g?.Block(c, false); kidCells.Clear(); loveMate.Grid = null; if (!L.livesIn && L.kid == "") return; loveSet = new GameObject("Theirs").transform; loveSet.SetParent(s.Root, true); int n = L.fixUps + 1; var root = loveSet;
            Vector3 Top(string id, float side = 0) { var th = s.Of(id); if (th == null) return Vector3.zero; var b = Bulk(th.transform); return new Vector3(b.center.x, b.max.y, b.center.z) + Quaternion.Euler(0, th.Face, 0) * new Vector3(side, 0, 0); }
            void Put(string maker, Vector3 at, float yaw, Vector3 size, int seed) { if (at == Vector3.zero) return; try { Town.Fit.Make(root, maker, at, yaw, size, seed); } catch (Exception e) { Debug.LogWarning("theirs: " + maker + " " + e.Message); } }
            if (L.livesIn)
            {
                if (n >= 1) Put("bouquet", Top("table", 0.35f), 0, new Vector3(0.24f, 0.34f, 0.24f), 2); if (n >= 2) PlaceBy(s, "tv", at => Catalog.Spawn(root, new[] { "pottedPlant", "plantSmall1" }, at, 20, new Vector3(0.55f, 1.25f, 0.55f), true, "Their plant")); if (n >= 3) Put("candles", Top("dresser", -0.25f), 0, new Vector3(0.22f, 0.2f, 0.22f), 1);
                if (n >= 4) { var th = s.Of("sofa"); if (th != null) { var k = new Kit(); var turn = Quaternion.Euler(0, th.SeatYaw, 0); int i = 0; foreach (float x in new[] { -0.85f, 0.95f }) { var c = new Vector3(th.Seat.x, 0, th.Seat.z) + turn * new Vector3(x, 0.62f, -0.22f); k.Box(Shapes.Mat(Shapes.Hex(new[] { "#D98C6A", "#5F8F8A" }[i++]), 0.12f), c, new Vector3(0.40f, 0.36f, 0.13f), turn * Quaternion.Euler(-18, 0, 12), Vector2.one, true, true); } k.Build(root, "Cushions"); } }
                if (n >= 5) PlaceBy(s, "armchair", at => Catalog.Spawn(root, new[] { "lampRoundFloor", "lampSquareFloor" }, at, 0, new Vector3(0.45f, 1.6f, 0.45f), true, "Their lamp")); if (n >= 6) { var th = s.Of("sofa"); if (th != null) { var k = new Kit(); var c = Flat(th.Seat) + Quaternion.Euler(0, th.SeatYaw, 0) * new Vector3(0, 0, 1.5f); var red = Shapes.Mat(Shapes.Hex("#A8483C"), 0.05f); var cream = Shapes.Mat(Shapes.Hex("#EADDC4"), 0.05f); float y = th.Stand.y + 0.032f; for (int i = 0; i < 9; i++) k.Box(i % 2 == 0 ? red : cream, new Vector3(c.x, y, c.z) + Quaternion.Euler(0, th.SeatYaw, 0) * new Vector3(-1.28f + i * 0.32f, 0, 0), new Vector3(0.32f, 0.008f, 1.5f), th.SeatYaw); k.Build(root, "Their rug", false); } }
                if (n >= 7) Put("bouquet", Top("bookcase"), 0, new Vector3(0.26f, 0.36f, 0.26f), 5); if (n >= 8) PlaceBy(s, "bed", at => Catalog.Spawn(root, new[] { "pottedPlant", "plantSmall2" }, at, 70, new Vector3(0.6f, 1.5f, 0.6f), true, "Another plant"));
                if (File.Exists(WedPicture)) { var th = s.Of("dresser"); if (th != null) { var at = Top("dresser", 0.28f); Frame(root, at, th.Face + 180, WedPicture, 0.34f); } }
            }
            if (L.kid != "") DressKid(s); Reach.Sort(root);
            if (L.fixDay == Save.day && L.seenDay != Save.day && Love != null) { L.seenDay = Save.day; Hud.Say(Love.P.First + ": " + Pick(new[] { "Notice anything?", "I moved some things. Don't move them back.", "It was on sale. Everything was on sale." }), Pink, 3.4f); }
        }

        /// The first clear spot at the side of something, with nothing in it and still room to walk past.
        void PlaceBy(Stage s, string id, Action<Vector3> put)
        {
            var th = s.Of(id); if (th == null) return; var b = Bulk(th.transform); foreach (var d in new[] { new Vector3(b.extents.x + 0.4f, 0, 0), new Vector3(-b.extents.x - 0.4f, 0, 0), new Vector3(0, 0, b.extents.z + 0.4f), new Vector3(0, 0, -b.extents.z - 0.4f) }) { var at = new Vector3(b.center.x, th.Stand.y, b.center.z) + d; var c = HouseGrid.ToCell(at); if (!s.G.Walkable(c) || Flat(at - th.Stand).magnitude < 0.75f) continue; int open = 0; foreach (var o in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right }) if (s.G.Walkable(c + o) && !s.G.HasWall(c, c + o)) open++; if (open > 2) continue; put(at); return; }
        }

        static Material PictureMat(Texture2D tex) { var m = new Material(Shapes.Mat(Color.white, 0.35f)) { name = "A picture of theirs" }; m.mainTexture = tex; if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex); m.color = Color.white; return m; }

        void Frame(Transform root, Vector3 at, float yaw, string file, float w)
        {
            var tex = new Texture2D(2, 2); try { if (!tex.LoadImage(File.ReadAllBytes(file))) return; } catch (Exception) { return; } float h = w * tex.height / tex.width; var holder = new GameObject("Framed picture").transform; holder.SetParent(root, false); holder.position = at + Vector3.up * (h / 2 + 0.025f); holder.rotation = Quaternion.Euler(-9, yaw, 0); var k = new Kit(); var gold = Shapes.Mat(Shapes.Hex("#C9A45C"), 0.8f); k.Box(gold, new Vector3(0, 0, -0.006f), new Vector3(w + 0.05f, h + 0.05f, 0.014f), 0, 0.5f, true, true); var m = PictureMat(tex); k.Quad(m, new Vector3(w / 2, -h / 2, 0.0025f), new Vector3(w / 2, h / 2, 0.0025f), new Vector3(-w / 2, h / 2, 0.0025f), new Vector3(-w / 2, -h / 2, 0.0025f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Build(holder, "Frame");
        }

        // ---------- Your car ----------

        /// "Took the car." They walk out to it and drive off. It's parked by wherever they work until five, and it always comes home different.
        void BorrowTick(float dt)
        {
            var t = Love; if (!PartnerIn || MyCar == null) { borrowStep = 0; return; }
            if (borrowStep == 1) { if (borrowBot == null || InCar) { borrowStep = 0; return; } borrowBot.Step(dt, true); if (borrowBot.S > 90 && !Seen(MyCar.transform.position) || borrowBot.S > 260 || borrowBot.Done) { borrowBot = null; borrowStep = 0; MyCar.Stop(); MyCar.Ai = false; MyCar.Running = false; BorrowPark(t); } return; }
            if (L.borrowed >= 0 && !InCar && (Save.minute >= 17 * 60 || Save.day != L.borrowed)) { var at = MyCar.transform.position; bool still = Flat(at - borrowedAt).magnitude < 4 || borrowedAt == Vector3.zero; L.borrowed = -1; if (!still || Seen(at)) return; var (home, yaw) = CarHomeSpot(0); if (Seen(home)) { L.borrowed = Save.day; return; } MyCar.transform.SetPositionAndRotation(home, Quaternion.Euler(0, yaw, 0)); MyCar.Stop(); SaveCar(); PlaceCarThing(); Notify("carback", t.P.First, Pick(new[] { "Car's back. I put gas in it. You're welcome.", "Your car's home. The scratch was there before. It was, right?", "I changed your radio station. It's better now.", "Car's back. There may be a small ticket in the glove box. Very small." }), null, null, 5); Save.radio = Save.day % 3 == 0 ? (Save.radio + 1) % Station.All.Length : Save.radio; if (Save.day % 4 == 1) Spend(Mathf.Min(35, Save.money), "Parking ticket"); return; }
            if (L.borrowDay != Save.day || L.borrowed >= 0 || InCar || Save.minute < 7.9f * 60 || Save.minute > 8.6f * 60 || CarSpotHere() != 0 || ScoreOn || Save.wanted > 0 || CarBays.At(MyCar.transform.position) != null || Flat(MyCar.transform.position - You.transform.position).magnitude < 4) return;
            L.borrowDay = -1; L.borrowed = Save.day; Notify("took", t.P.First, Pick(new[] { "Took the car! Mine's making the noise again. Back by five.", "Borrowing your car. I'll be careful. Define careful.", "I have your keys. This is a text to say I have your keys." }), null, null, 5);
            var spot = BorrowSpot(t); if (Flat(You.transform.position - MyCar.transform.position).magnitude < 60) { try { var way = RoadRoute(MyCar.transform.position, spot); UnblockCar(); MyCar.Running = true; MyCar.Ai = true; Sfx("car_door", 0.5f); borrowBot = new RaceDriver(MyCar, RaceLine.Of(way, 0), 5, 13, 0.7f, RaceLine.Side); borrowBot.Facing(MyCar.transform.eulerAngles.y); borrowStep = 1; return; } catch (Exception e) { Debug.LogWarning("borrow: " + e.Message); } } BorrowPark(t);
        }
        Vector3 borrowedAt;
        static Vector3 BorrowSpot(Townie t) { var at = People.Spots[t.P.Spots[1]].at; return at == Vector3.zero ? new Vector3(22, 0, -50) : at; }

        void BorrowPark(Townie t)
        {
            var near = BorrowSpot(t); var way = RoadRoute(CarHomeSpot(0).at, near); var a = way[way.Count - 1]; var along = way.Count > 1 ? Flat(a - way[way.Count - 2]).normalized : Vector3.forward; var at = a + Vector3.Cross(Vector3.up, along) * 3.3f; at.y = Town.GroundY(at.x, at.z, 1); UnblockCar(); MyCar.transform.SetPositionAndRotation(at, Quaternion.LookRotation(along)); MyCar.Stop(); borrowedAt = at; SaveCar(); PlaceCarThing();
        }
    }
}
