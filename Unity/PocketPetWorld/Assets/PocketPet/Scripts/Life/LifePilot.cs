using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Your best landing at one runway, and what you did it in.
    [Serializable]
    public class LandBest { public string strip, plane; public int score; }

    /// What a plane has been through (her logbook, her dents, what people call her, the ways she's odd) and what you've done
    /// in the air: a score for every landing, a best at every runway, check rides with an examiner beside you, and medals.
    public partial class Life
    {
        // ---------- Her logbook ----------

        void Log(OwnedPlane p, string what) { p.log.Add(Save.day + "|" + what); if (p.log.Count > 40) p.log.RemoveAt(1); }

        /// What her name adds to her price.
        static float Worth(OwnedPlane p) => 1 + Mathf.Min(p.fame, 60) / 100;

        /// The ways a plane can be odd: what you'd notice, and what it does. Fuel is how thirsty she is. The first ten belong to the lost ones.
        static readonly (string say, Action<FlightModel> does, float fuel)[] Quirks =
        {
            ("", f => { }, 1),
            ("The cabin smells of hay on warm days, and she stops shorter than any plane her size.", f => f.Grip *= 1.12f, 1),
            ("She floats. Cut the power early or she'll sail right past the mark.", f => f.Mass *= 0.93f, 1),
            ("She sips fuel. Somebody did something to those tanks, and it wasn't in any manual.", f => { }, 0.78f),
            ("There's still sand in the throttle. She thinks about it before she gives you the power.", f => f.Quick *= 0.78f, 1),
            ("Cold hands, warm engines. She climbs like she's still late for somebody.", f => f.Pull *= 1.08f, 1.04f),
            ("She'd rather go fast. Always would.", f => { f.TooFast *= 1.05f; f.Pull *= 1.05f; }, 1.06f),
            ("The bar light comes on by itself after dark, and the left engine hums in B flat.", f => f.Pull *= 1.02f, 1),
            ("Nothing scares her. Brakes, tires and frame were all built to be set on fire.", f => f.Grip *= 1.15f, 1),
            ("She's jumpy. The least touch on the stick and she's off.", f => f.Lean *= 1.08f, 1),
            ("One reading light in the back never goes off. There's no bulb in it.", f => f.Quick *= 1.06f, 1),
            ("The left engine always starts second, and always catches up.", f => f.Quick *= 0.9f, 1),
            ("She leaps off the ground a little before you think she will.", f => f.Mass *= 0.96f, 1),
            ("Her brakes squeal, and they mean it.", f => f.Grip *= 1.08f, 1),
            ("She drinks. Better to top her up before anywhere far.", f => f.Pull *= 1.05f, 1.14f),
            ("She likes it best a little slow, and she'll tell you when you're pushing.", f => f.TooFast *= 0.97f, 0.9f),
        };

        /// What people end up calling a plane, by how she's been treated.
        static readonly string[] SweetNames = { "Duchess", "Butter", "Sunday", "Ginger", "Goldie", "Clementine", "Maple", "Juniper", "Honey", "Daisy" }, RoughNames = { "Bruiser", "Clunker", "Hopscotch", "Thumper", "Pogo", "Rattles", "Bam Bam", "Crash" };

        /// Called with the controls in your hands.
        void OwnWays() { if (flight == null || flight.Own == null || flyer == null || flight.Own.quirk <= 0) return; Quirks[Mathf.Min(flight.Own.quirk, Quirks.Length - 1)].does(flyer); }
        float Thirst => flight != null && flight.Own != null ? Quirks[Mathf.Clamp(flight.Own.quirk, 0, Quirks.Length - 1)].fuel : 1;

        /// Engines off after a flight: a line in the book, and now and then you notice something about her.
        void PlaneFlown(OwnedPlane p)
        {
            if (p.flights == 1) { Log(p, "First flight with you."); if (p.quirkAt == 0) p.quirkAt = UnityEngine.Random.Range(3, 8); if (p.nickAt == 0) p.nickAt = UnityEngine.Random.Range(5, 13); }
            if (p.quirk == 0 && p.quirkAt > 0 && p.flights >= p.quirkAt) { p.quirk = UnityEngine.Random.Range(11, Quirks.Length); Log(p, Quirks[p.quirk].say); Hud.Say(Quirks[p.quirk].say, Hud.Gold, 6); }
            foreach (int n in new[] { 25, 100, 250 }) if (p.flights == n) { p.fame += 3; Log(p, n + " flights."); }
        }

        /// Some morning, people have started calling her something. Nobody plans it.
        void PlaneNames()
        {
            foreach (var p in Save.planes)
            {
                if (p.nick != "" || p.nickAt == 0 || p.flights < p.nickAt || UnityEngine.Random.value > 0.4f) continue; var from = p.dents > 1 ? RoughNames : SweetNames; string nick = from[UnityEngine.Random.Range(0, from.Length)]; if (Save.planes.Exists(o => o.nick == nick)) continue;
                p.nick = nick; p.fame += 4; Log(p, "Everybody calls her " + nick + " now."); Notify("nick" + p.tail, "Hank", (p.dents > 1 ? "After those landings of yours, the crew's started calling the " : "I don't know who started it, but everybody's calling the ") + p.Spec.Name + " " + nick + ". Suits her.", "Paint it on", () => { p.name = nick.ToUpper(); stoodFor = null; var st = stood.Find(x => x.Own == p); if (st != null && st.Up) Stand(st); if (!Shooting) Save.Write(); }, 7); return;
            }
        }

        void OpenLogbook(Stood st)
        {
            var p = st.Own; Hud.OpenStory("airplane", p.nick != "" ? p.nick : p.Spec.Name, new Vector2(1180, 660), out var body);
            void At(RectTransform r, float x, float y, float w, float h) => Ui.Place(r, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -y), new Vector2(w, h));
            At(Ui.Label("Tail", body, p.Spec.Name + "  ·  " + p.tail, 24, Hud.Gold, true, TextAnchor.UpperLeft).rectTransform, 0, 0, 800, 34);
            // Four dials across, like the ones in front of you.
            Dial(body, 90, 130, 0.5f + 0.5f * Mathf.Clamp01(p.flights / 100f), p.flights.ToString(), "Flights", Shapes.Hex("#7CC4F0")); Dial(body, 290, 130, Mathf.Clamp01(p.hours / 60), p.hours < 60 ? Mathf.RoundToInt(p.hours) + " m" : (p.hours / 60).ToString("0.0") + " h", "In the air", Hud.Mint);
            Dial(body, 490, 130, Mathf.Max(0, p.best) / 100f, p.best < 0 ? "-" : p.best.ToString(), "Best landing", Hud.Gold); Dial(body, 690, 130, Mathf.Clamp01(p.fame / 60), "+" + Mathf.RoundToInt(Worth(p) * 100 - 100) + "%", "Her name's worth", Hud.Coral);
            float y = 262; if (p.quirk > 0 && (p.find > 0 || p.flights >= p.quirkAt)) { At(Ui.Label("Quirk", body, Quirks[Mathf.Min(p.quirk, Quirks.Length - 1)].say, 25, Color.white, false, TextAnchor.UpperLeft).rectTransform, 0, y, 1120, 70); y += 76; }
            int lines = Mathf.Min(p.log.Count, y > 300 ? 5 : 7); for (int i = 0; i < lines; i++) { var e = p.log[p.log.Count - 1 - i]; int bar = e.IndexOf('|'); At(Ui.Label("Day", body, "Day " + e.Substring(0, bar), 21, Hud.Muted, true, TextAnchor.UpperLeft).rectTransform, 0, y, 130, 40); var t = Ui.Label("Line", body, e.Substring(bar + 1), 23, Color.white, false, TextAnchor.UpperLeft); At(t.rectTransform, 140, y, 980, 40); y += 42; }
            if (p.log.Count == 0) At(Ui.Label("Line", body, "Nothing in it yet. Take her up.", 24, Hud.Muted, false, TextAnchor.UpperLeft).rectTransform, 0, y, 900, 40);
        }

        /// A round dial on a page: a ring filled as far as it goes, what it reads, and what it is.
        static void Dial(Transform on, float x, float y, float full, string reads, string what, Color color, float size = 132)
        {
            var o = Ui.Rect("Dial", on); Ui.Place(o, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(x, -y), Vector2.one * size); RingOf(o, new Color(1, 1, 1, 0.14f), size).fillAmount = 1; RingOf(o, color, size).fillAmount = full;
            var t = Ui.Label("Reads", o, reads, Mathf.RoundToInt(size * 0.25f), Color.white, true); Ui.Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size * 0.4f)); var w = Ui.Label("What", o, what, 19, Hud.Muted); Ui.Place(w.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0, -6), new Vector2(200, 28));
        }

        static Image RingOf(Transform on, Color color, float size)
        {
            var img = new GameObject("Ring", typeof(RectTransform)).AddComponent<Image>(); img.transform.SetParent(on, false); img.sprite = Icons.Ring(0.13f); img.color = color; img.raycastTarget = false; img.type = Image.Type.Filled; img.fillMethod = Image.FillMethod.Radial360; img.fillOrigin = (int)Image.Origin360.Top; img.fillClockwise = true;
            Ui.Place(img.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * size); return img;
        }

        // ---------- A score for every landing ----------

        Vector3 touchAt; float touchSink;

        /// The first touch is what counts: where, how hard, how straight. Called from the moment the wheels meet the ground.
        void FirstTouch() { if (flyBounces == 1) { touchAt = flyer.Pos; touchSink = flyer.TouchSink; } if (flight != null && flight.Own != null && flyer.TouchSink > 3.1f) { flight.Own.dents++; Log(flight.Own, "Came down hard" + (StripAt(flyer.Pos, 4) is Strip s ? " at " + s.Name : "") + ". It shows."); } }

        /// Out of 100: how softly, how near the middle, how near the mark, and one touch is enough.
        int LandingScore(Strip s, int touches)
        {
            var d = s.B - s.A; d.y = 0; d.Normalize(); var r = touchAt - s.A; float half = s.Half; bool old = false; if (s.Old != null && Mathf.Abs(r.x * d.z - r.z * d.x) > s.Half + 3) { old = true; var (a, b, h) = s.Old.Value; d = b - a; d.y = 0; d.Normalize(); r = touchAt - a; half = h; }
            float off = Mathf.Abs(r.x * d.z - r.z * d.x), along = r.x * d.x + r.z * d.z, lost = Mathf.Max(0, touchSink - 0.75f) * 17 + Mathf.Max(0, off / half - 0.06f) * 34 + (touches - 1) * 9;
            if (!old) { bool down = Vector3.Dot(flyer.Forward, d) > 0; float mark = down ? s.Mark[0] : s.Long - s.Mark[1]; lost += Mathf.Max(0, Mathf.Abs(along - mark) / s.Long - 0.05f) * 62; }
            return Mathf.Clamp(Mathf.RoundToInt(100 - lost), 1, 100);
        }

        void Landed(Strip s, int touches)
        {
            int score = LandingScore(s, touches); Save.landings++; var best = Save.landBest.Find(b => b.strip == s.Name); int was = best != null ? best.score : 0; string plane = flight != null ? flight.S.Name : flySky.Big ? "Boeing 737" : "Skylark";
            if (score > was) { if (best == null) Save.landBest.Add(best = new LandBest { strip = s.Name }); best.score = score; best.plane = plane; }
            if (flight != null && flight.Own is OwnedPlane p) { if (!p.log.Exists(e => e.EndsWith("Landed at " + s.Name + " for the first time."))) { Log(p, "Landed at " + s.Name + " for the first time."); p.fame += 1; } if (score > p.best) { if (score >= 90) { p.fame += 1; Log(p, "A " + score + " at " + s.Name + ". Her best yet."); } p.best = score; } if (flyer.Dry) { p.fame += 5; Log(p, "Glided in to " + s.Name + " with the tanks empty."); } }
            ShowScore(score, s.Name, was); if (score >= 97) { Save.butters++; Medal(0); } if (Save.landings >= 100) Medal(6); if (flyer.Dry) Medal(7); bool all = Abroad.Here == null; foreach (var x in Strips()) if (FieldTier > 0 || x != Strips()[0]) all &= Save.landBest.Exists(b => b.strip == x.Name && b.score >= 90); if (all) Medal(1);
            CheckLanded(score); TalkLanded(s, score);
        }

        RectTransform landUi;
        void ShowScore(int score, string where, int was)
        {
            if (flyUi == null) return; if (landUi != null) Destroy(landUi.gameObject); var o = landUi = Ui.Rect("Landing score", flyUi); var mid = new Vector2(0.5f, 0.5f); Ui.Place(o, mid, mid, new Vector2(0, 300), Vector2.one * 170); RingOf(o, new Color(0.05f, 0.07f, 0.13f, 0.75f), 170).fillAmount = 1; var fill = RingOf(o, score >= 85 ? Hud.Mint : score >= 60 ? Hud.Gold : Hud.Coral, 170); fill.fillAmount = 0;
            var n = Ui.Label("Score", o, "0", 58, Color.white, true); Ui.Place(n.rectTransform, mid, mid, new Vector2(0, 6), new Vector2(170, 70)); var t = Ui.Label("Where", o, score > was && was > 0 ? "New best at " + where : was > score ? "Best here: " + was : where, 24, Color.white, true); Ui.Place(t.rectTransform, new Vector2(1, 0.5f), new Vector2(0, 0.5f), new Vector2(18, 0), new Vector2(420, 60)); t.alignment = TextAnchor.MiddleLeft; foreach (var x in new[] { n, t }) { var sh = x.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, 0.7f); sh.effectDistance = new Vector2(2, -2); }
            StartCoroutine(ScoreUp(o, fill, n, score));
        }

        IEnumerator ScoreUp(RectTransform o, Image fill, Text n, int score)
        {
            float t = 0; while (t < 5.5f && o != null) { t += Time.deltaTime; float u = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / 0.9f)); fill.fillAmount = u * score / 100; n.text = Mathf.RoundToInt(u * score).ToString(); yield return null; } if (o != null) Destroy(o.gameObject);
        }

        // ---------- AirMedals ----------

        static readonly (string name, string say, string icon)[] AirMedals =
        {
            ("Butter", "A landing of 97 or better.", "star"), ("Every threshold", "90 or better at every runway you know.", "airplane-arrival"), ("Six sets of wings", "A check ride passed in every class.", "airplane"), ("Second wind", "Bring one lost plane back to life.", "wrench"),
            ("The search party", "Find all ten lost planes.", "compass"), ("Nobody left behind", "Restore all ten.", "trophy"), ("A hundred down", "100 landings.", "military-medal"), ("Dead stick", "Land with the tanks empty.", "parachute"),
        };

        void Medal(int i) { if ((Save.pilotMedals & 1 << i) != 0) return; Save.pilotMedals |= 1 << i; Sfx("jingle_skill", 0.7f); Toast("Medal: " + AirMedals[i].name); if (!Shooting) Save.Write(); }

        // ---------- Check rides ----------

        static readonly (string name, string icon)[] Ratings = { ("Single engine", "airplane"), ("Twin props", "airplane-departure"), ("Private jets", "star"), ("Regional", "airplane-arrival"), ("Airliners", "world-map"), ("The heavies", "crown") };
        static int ClassOf(string id) => id switch { "sr22" or "cub" or "a5" or "caravan" or "kodiak" or "pc12" => 0, "kestrel" or "dhc6s" or "dc3" => 1, "sf50" or "lear45" or "cl650" or "f8x" => 2, "dash8" or "crj7" or "a220" => 3, "767" or "a330" or "777" or "767f" or "747f" or "conc" => 5, "baron" => 1, "kingair" => 1, "dhc6" => 1, "cj4" => 2, "lear" => 2, "g650" => 2, "atr72" => 3, "e175" => 3, "cv440" => 3, "787" => 5, "747" => 5, _ => 4 };

        class CheckRide { public int Class, Step = -1; public readonly List<string> Todo = new List<string>(); public float Held, Aim, Fuss; public Image Fill; public Text Say; public RectTransform Ui; public bool Over; }
        CheckRide checkRide; int checkNext = -1;

        void BookCheck(Stood st) { checkNext = ClassOf(st.S.Id); Hud.CloseModal(); StepAboard(st); if (InCabin) Buckle(); Say("Captain June Ashford. I'll be sitting right here, and I don't talk much. Start her up."); }

        /// With the engines running she decides what she wants to see. It's never the same three things in the same order.
        void CheckStart()
        {
            int c = checkNext; checkNext = -1; checkRide = null; if (c < 0 || flight == null || ClassOf(flight.S.Id) != c) return; var r = checkRide = new CheckRide { Class = c }; var all = new List<string> { "steep", "slow", "level", "turn", "climb" }; r.Todo.Add("up");
            for (int i = 0; i < 3; i++) { int k = UnityEngine.Random.Range(0, all.Count); r.Todo.Add(all[k]); all.RemoveAt(k); } r.Todo.Add("land");
            var mid = new Vector2(0.5f, 1); r.Ui = PocketPet.Ui.Rect("Check ride", flyUi); PocketPet.Ui.Place(r.Ui, mid, mid, new Vector2(0, -150), new Vector2(92, 92)); RingOf(r.Ui, new Color(0.05f, 0.07f, 0.13f, 0.7f), 92).fillAmount = 1; r.Fill = RingOf(r.Ui, Hud.Mint, 92); r.Fill.fillAmount = 0; Hud.Art(r.Ui, ActIcons.Art("military-medal"), Vector2.zero, 46);
            r.Say = PocketPet.Ui.Label("Ask", r.Ui, "", 25, Color.white, true, TextAnchor.MiddleLeft); PocketPet.Ui.Place(r.Say.rectTransform, new Vector2(1, 0.5f), new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(460, 80)); var sh = r.Say.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, 0.75f); sh.effectDistance = new Vector2(2, -2); CheckNext();
        }

        void CheckNext()
        {
            var r = checkRide; r.Step++; r.Held = 0; r.Fuss = 0; var f = flyer; string s = r.Todo[r.Step], ask = ""; int lean = Mathf.RoundToInt(Mathf.Min(f.Lean * 0.62f, 35) / 5) * 5;
            switch (s)
            {
                case "up": ask = "Take us up to 800 feet"; break; case "steep": r.Aim = lean; ask = "A steep turn. " + lean + " degrees, and hold it"; break; case "slow": ask = "Flaps out. Show me slow, and don't stall"; break;
                case "level": r.Aim = f.Pos.y; ask = "Hold this height. Just hold it"; break; case "turn": r.Aim = Mathf.Repeat(Mathf.Round(f.Yaw / 10) * 10 + UnityEngine.Random.Range(6, 16) * 10, 360); ask = "Turn to " + (r.Aim < 1 ? "360" : r.Aim.ToString("000")) + ", and stay on it"; break; case "climb": r.Aim = f.Pos.y + 150; ask = "500 feet higher, nice and steady"; break;
                default: ask = "Take us down. Any runway. I want 60 or better"; break;
            }
            r.Say.text = ask; Say(ask + "."); Sfx("ui_click_002", 0.4f);
        }

        void CheckTick(float dt)
        {
            var r = checkRide; if (r == null || r.Over || flyer == null) return; if (flight == null) { CheckEnd(false, null); return; } var f = flyer; float need = 6; bool good; float show = -1;
            switch (r.Todo[r.Step])
            {
                case "up": show = Mathf.InverseLerp(flyGround, flyGround + 244, f.Pos.y); if (!f.OnGround && f.Pos.y - flyGround > 244) CheckNext(); r.Fill.fillAmount = show; return;
                case "steep": need = 7; good = !f.OnGround && Mathf.Abs(f.Bank) > r.Aim - 4 && f.Pos.y - flyGround > 60; break;
                case "slow": need = 6; good = !f.OnGround && f.FlapSetting >= 1 && f.V < f.StallSpeed * 1.4f && !f.Stalled; break;
                case "level": need = 10; good = !f.OnGround && Mathf.Abs(f.Pos.y - r.Aim) < 14; if (Mathf.Abs(f.Pos.y - r.Aim) > 40) { r.Aim = f.Pos.y; } break;
                case "turn": need = 5; good = !f.OnGround && Mathf.Abs(Mathf.DeltaAngle(f.Yaw, r.Aim)) < 8; break;
                case "climb": show = Mathf.InverseLerp(r.Aim - 150, r.Aim, f.Pos.y); r.Fill.fillAmount = show; if (f.Pos.y >= r.Aim) CheckNext(); return;
                default: r.Fill.fillAmount = 0; return;
            }
            r.Held = good ? r.Held + dt : Mathf.Max(0, r.Held - dt * 0.5f); r.Fill.fillAmount = r.Held / need; r.Fuss += dt; if (r.Fuss > 45) { r.Fuss = 0; Say(new[] { "Take your time. I've got a book.", "Again.", "You're thinking about it. Don't." }[UnityEngine.Random.Range(0, 3)]); } if (r.Held >= need) { if (UnityEngine.Random.value < 0.6f) Hud.Say(new[] { "Mm.", "Good.", "That'll do.", "I've seen worse. Recently." }[UnityEngine.Random.Range(0, 4)], Hud.Mint, 2); CheckNext(); }
        }

        void CheckLanded(int score)
        {
            var r = checkRide; if (r == null || r.Over) return; if (r.Todo[r.Step] != "land") { Say("We're not done up there."); return; }
            if (score < 60) { Say(score + ". Go round and give me another one."); return; } CheckEnd(true, score);
        }

        void CheckEnd(bool passed, int? score)
        {
            var r = checkRide; if (r == null || r.Over) return; r.Over = true; if (r.Ui != null) Destroy(r.Ui.gameObject); checkRide = null; if (!passed) return;
            Save.planeRatings |= 1 << r.Class; Burst(flyer.Pos + Vector3.up * 3, Hud.Gold); Sfx("jingle_skill", 0.7f); Toast("Rated: " + Ratings[r.Class].name); Say(score >= 90 ? "I didn't write anything down. That's a compliment. Wings are yours." : "You'll do. Wings are yours."); if (flight != null && flight.Own != null) Log(flight.Own, "Check ride passed in her: " + Ratings[r.Class].name.ToLower() + "."); if (Save.planeRatings == 63) Medal(2); if (!Shooting) Save.Write();
        }

        // ---------- Your own book ----------

        void OpenPilotBook(Stood st)
        {
            Hud.OpenStory("military-medal", "Your wings", new Vector2(1240, 720), out var body); void At(RectTransform r, float x, float y, float w, float h) => Ui.Place(r, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -y), new Vector2(w, h));
            Color dim = new Color(1, 1, 1, 0.22f);
            for (int i = 0; i < 6; i++) { bool has = (Save.planeRatings & 1 << i) != 0; var o = Ui.Rect("Rating", body); At(o, i * 196, 0, 180, 120); RingOf(o, has ? Hud.Gold : dim, 96).fillAmount = 1; var a = Hud.Art(o, ActIcons.Art(Ratings[i].icon), Vector2.zero, 52); if (a != null && !has) a.color = dim; var t = Ui.Label("Class", o, Ratings[i].name, 20, has ? Color.white : Hud.Muted, has); Ui.Place(t.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0, 4), new Vector2(190, 28)); }
            for (int i = 0; i < AirMedals.Length; i++) { bool has = (Save.pilotMedals & 1 << i) != 0; var o = Ui.Rect("Medal", body); At(o, i % 4 * 294, 176 + i / 4 * 84, 286, 74); var a = Hud.Art(o, ActIcons.Art(AirMedals[i].icon), new Vector2(-112, 0), 54); if (a != null && !has) a.color = dim; var t = Ui.Label("Name", o, AirMedals[i].name, 21, has ? Hud.Gold : Color.white, true, TextAnchor.UpperLeft); At(t.rectTransform, 64, 6, 220, 28); var w = Ui.Label("For", o, AirMedals[i].say, 17, Hud.Muted, false, TextAnchor.UpperLeft); At(w.rectTransform, 64, 32, 220, 44); }
            int n = 0; foreach (var b in Save.landBest) { if (n >= 7) break; Dial(body, 64 + n * 168, 424, b.score / 100f, b.score.ToString(), b.strip, b.score >= 85 ? Hud.Mint : b.score >= 60 ? Hud.Gold : Hud.Coral, 104); n++; } if (n == 0) At(Ui.Label("None", body, "Land somewhere and your score at that runway goes here.", 24, Hud.Muted, false, TextAnchor.UpperLeft).rectTransform, 0, 400, 900, 40);
            int c = ClassOf(st.S.Id); bool rated = (Save.planeRatings & 1 << c) != 0; string no = FlyBlockMine(st); if (!rated) { var go = Hud.Pill(body, "Check ride: " + Ratings[c].name, no == null ? Hud.Mint : new Color(1, 1, 1, 0.12f), no == null ? Hud.Ink : Hud.Muted, 25, () => { if (no != null) { Toast(no, true); return; } BookCheck(st); }); Ui.Place((RectTransform)go.transform, new Vector2(1, 0), new Vector2(1, 0), Vector2.zero, new Vector2(480, 74)); }
        }
    }
}
