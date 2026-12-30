using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Two of you, one runway. One flies, the other sits up in the glass and brings them home: the real plane on the radar and out the
    /// window, a cross that shows how far off the way down they are, and a thumb on it says "left", "right", "up", "down" in their ear.
    /// The one flying has a microphone, and can ask to be talked down with nothing but fog in the windshield.
    public partial class Life
    {
        class TowerMate { public int Strip, End; public string Run = "36"; public float Heard; }
        TowerMate towerMate; bool talkClear, talkBlind, mateClear, mateBlind; float talkTold, matePaid, talkOnDue; int talkDay = -1, talkTimes; string talkOut; Image talkMic; RectTransform talkTag, talkBox; Image talkLand, talkRound, talkGo, talkWait; Text talkWord, talkFar; AirSheet talkCross; Vector2 talkOff; string talkGave; float talkGaveAt;
        static readonly Color TalkBlue = Shapes.Hex("#62A8FF");

        void TalkSend(string line) { talkOut = line; if (Linked) link.Send(line, true); }

        // ---------- What comes over the radio ----------

        void TalkHeard(string[] p)
        {
            if (p.Length < 2 || mate == null) return; string who = MateName; switch (p[1])
            {
                case "on":
                    if (p.Length < 5) return; int strip = Pi(p[2]); if (Abroad.Here != null || strip < 0 || strip >= Strips().Count) return; bool news = towerMate == null || towerMate.Strip != strip; towerMate = new TowerMate { Strip = strip, End = Pi(p[3]) == 1 ? 1 : 0, Run = p[4].Length > 4 ? p[4].Substring(0, 4) : p[4], Heard = Time.unscaledTime }; if (!news) break;
                    if (InPlane) { PlayClip(AirSounds.Clip("under_radio"), 0.3f); Hud.Say(who + " just sat down in the tower at " + Strips()[strip].Name + ". There's a microphone.", TalkBlue, 5); } else if (!InShift) Toast(who + " is up in the tower at " + Strips()[strip].Name + ". Go fly something."); break;
                case "off": if (towerMate != null && InPlane) Hud.Say(who + " left the tower. You've got this.", Hud.Gold, 3.5f); TalkEnd(); break;
                case "o": if (p.Length >= 3 && towerMate != null && InPlane && flyer != null) TalkTold(p[2]); break;
                case "a": if (p.Length >= 3 && InShift) TalkAsked(p[2]); break;
                case "down": if (p.Length >= 3 && InShift) TalkDown(Mathf.Clamp(Pi(p[2]), 1, 100)); break;
            }
        }

        /// Up here in the plane: a voice you know, telling you what to do.
        void TalkTold(string order)
        {
            var t = towerMate; string run = Digits(t.Run); string line = order switch
            {
                "land" => Pick("You're number one. Cleared to land, runway " + t.Run + ".", "Runway " + t.Run + " is all yours. Bring it in."), "around" => Pick("Go around, go around. Power up, same thing again.", "Not this one. Go around, no rush."), "left" => Pick("A little left.", "Left a touch."), "right" => Pick("A little right.", "Right a touch."), "up" => Pick("You're low. Bring it up.", "Up a little, you're under it."), "down" => Pick("You're high. Ease it down.", "Down a bit more."), "good" => Pick("That's perfect. Hold that.", "Right on it. Don't touch anything.", "Lovely. Just like that."), "slow" => "Slow it down a little.", "go" => Pick("Cleared for takeoff. Have a good one.", "Runway " + t.Run + ", off you go."), "wait" => Pick("Hold it there a second.", "Wait for this one to get out of the way."), _ => null
            };
            if (line == null) return; if (order == "land") { talkClear = true; flyGo = t.Strip; } if (order == "around") talkClear = false; talkTold = Time.time; PlayClip(AirSounds.Clip("under_radio"), 0.22f); bool woman = mate != null && mate.Model.Contains("Female"); Voice.Say(line.Replace("runway " + t.Run, "runway" + run).Replace("Runway " + t.Run, "Runway" + run), woman, 4, 1, 1.12f, 0.9f, true); Hud.Say(MateName + ": " + line, order is "around" or "wait" ? Hud.Gold : order == "good" ? Hud.Mint : TalkBlue, order is "land" or "around" or "go" ? 4 : 2.2f); Haptics.Hit(order == "around" ? 0.8f : 0.25f);
        }

        /// Down there in the chair: they want something.
        void TalkAsked(string what)
        {
            string line = what switch { "land" => Pick("Tower, I'd like to come home.", "Tower, coming in to land. If that's all right with you."), "blind" => "Tower, I can't see a thing. You're going to have to talk me down.", "go" => "Tower, ready to go.", "help" => Pick("Tower, something's wrong up here. I need that runway.", "Tower, I'm in trouble. Clear everybody out."), "hello" => Pick("Tower, I can see you from here. Wave.", "Tower, just saying hi."), _ => null }; if (line == null) return;
            if (what == "blind") mateBlind = true; if (what is "land" or "blind" or "help") mateClear = false; PlayClip(AirSounds.Clip("under_radio"), 0.25f); Voice.Say(line, mate != null && mate.Model.Contains("Female"), 4, 1, 1.08f, 0.9f, true); AtcCaption(MateName, MateName + ": " + line, what is "help" or "blind", false, 5); if (matePlane != null) AtcFace(matePlane.position); talkGaveAt = 0; Haptics.Hit(0.5f);
        }

        // ---------- In the plane ----------

        /// The microphone beside the lever, while somebody you know is in the tower.
        void TalkMicTick()
        {
            if (towerMate != null && (Time.unscaledTime - towerMate.Heard > 25 || Abroad.Here != null)) TalkEnd(); bool on = towerMate != null && aloft == null; if (talkMic == null) { if (!on) return; talkMic = PicButton("microphone", new Vector2(-412, 288), 104, TalkDial); } On(talkMic.gameObject, on); if (!on) return; var tint = talkClear ? Hud.Mint : TalkBlue; if (talkMic.color != tint) talkMic.color = tint;
        }

        void TalkDial()
        {
            if (towerMate == null || flyer == null) return; int strip = towerMate.Strip; var items = new List<RadialDial.Item>(); void Ask(string label, string sub, string icon, string key, System.Action also = null) => items.Add(new RadialDial.Item { Label = label, Sub = sub, Icon = icon, Pick = () => { if (towerMate == null || flyer == null) { Hud.Say(MateName + " just left the tower.", Hud.Gold, 3); return; } also?.Invoke(); PlayClip(AirSounds.Clip("under_radio"), 0.2f); TalkSend("W|a|" + key); } });
            if (flyer.OnGround) Ask("Ready to go", "Ask for the runway.", "airplane-departure", "go");
            else { Ask("Coming home", "Ask to land at " + Strips()[towerMate.Strip].Name + ".", "airplane-arrival", "land", () => flyGo = strip); if (!talkBlind && odd == null && oddFog <= 0) Ask("Talk me down", "Fog right up to the glass. " + MateName + " is your eyes. Pays three times as much.", "umbrella-with-rain-drops", "blind", () => { talkBlind = true; oddFog = 340; flyGo = strip; }); if (Trouble != null) Ask("Emergency", "Clear everybody out of the way.", "warning", "help"); }
            if (talkBlind) items.Add(new RadialDial.Item { Label = "Enough fog", Sub = "Let me see it.", Icon = "sun", Pick = TalkClearUp }); Ask("Say hi", "It's lonely up here.", "waving-hand", "hello"); Hud.OpenDial(MateName + " in the tower", items, new RadialDial.Options { Icon = "microphone", Text = talkClear ? "The runway's yours." : "They can see you on the radar." });
        }
        void TalkClearUp() { if (talkBlind && odd == null) oddFog = 0; talkBlind = false; }
        void TalkEnd() { TalkClearUp(); talkClear = false; towerMate = null; }

        /// Wheels stopped on the runway they cleared you for: you both get something for it.
        void TalkLanded(Strip s, int score) { if (towerMate == null || !talkClear || Strips().IndexOf(s) != towerMate.Strip) { TalkClearUp(); return; } bool blind = talkBlind; TalkClearUp(); talkClear = false; TalkSend("W|down|" + score); TalkPay(score, blind); }
        void TalkPay(int score, bool blind)
        {
            if (talkDay != Save.day) { talkDay = Save.day; talkTimes = 0; } int pay = Mathf.RoundToInt((blind ? 2400 : 800) * (0.3f + score / 100f) / (1 + talkTimes++ * 0.5f) / 50) * 50; Earn(pay, "Landed together"); Sfx("jingle_skill", 0.6f); Toast((blind ? "Down through the fog, together" : "Down, together") + "  ·  +$" + pay.ToString("N0") + " each");
        }

        // ---------- In the tower ----------

        bool MateUp => matePlane != null && mate != null && InShift; bool MateHigh => MateUp && matePlane.position.y - FlyFloor(matePlane.position) > 3;
        int TalkStrip(out int end) { var run = shift.Sky.F.Land; int best = 0; float low = 1e9f; var list = Strips(); for (int i = 0; i < list.Count; i++) { float d = Mathf.Min(Flat(list[i].A - run.Start).magnitude, Flat(list[i].B - run.Start).magnitude); if (d < low) { low = d; best = i; } } end = Vector3.Dot(list[best].Way(0), run.Way) > 0 ? 0 : 1; return best; }

        void TalkDown(int score)
        {
            if (matePaid > Time.time || !mateClear) return; matePaid = Time.time + 20; bool blind = mateBlind; mateBlind = mateClear = false; Hud.Say(score >= 90 ? MateName + " greased it. " + score + "." : score >= 65 ? MateName + " is down. " + score + "." : MateName + " is down. Most of the plane is, too.", Hud.Mint, 4); TalkPay(score, blind);
        }

        void TalkGive(string order)
        {
            if (!MateUp) return; if (order == talkGave && Time.time - talkGaveAt < 1.2f) return; talkGave = order; talkGaveAt = Time.time; if (order is "land") mateClear = true; if (order == "around") mateClear = false; PlayClip(AirSounds.Clip("under_radio"), 0.2f); Haptics.Hit(0.25f); TalkSend("W|o|" + order);
            AtcCaption("You", MateName + ", " + (order switch { "land" => "cleared to land, runway " + shift.Sky.F.Land.Name, "around" => "go around", "left" => "a little left", "right" => "a little right", "up" => "you're low", "down" => "you're high", "good" => "that's perfect", "slow" => "slow down a little", "go" => "cleared for takeoff", _ => "hold it there" }) + ".", false, true, 1.4f);
        }

        /// How far they are from the way down: metres right of it, metres above it, and how far out.
        (float side, float over, float away) TalkGlide() { int i = TalkStrip(out int end); var s = Strips()[i]; var d = s.Way(end); var r = matePlane.position - s.Aim(end); float away = -(r.x * d.x + r.z * d.z); return (r.x * d.z - r.z * d.x, matePlane.position.y - s.A.y - Mathf.Max(0, away) * Mathf.Tan(s.Glide[end] * Mathf.Deg2Rad), away); }

        void TalkHud()
        {
            talkTag = talkBox = null; talkCross = null; if (atcUi == null) return; var zero = Vector2.zero; var mid = new Vector2(0.5f, 0.5f); var right = new Vector2(1, 0);
            var tag = Ui.Panel("Mate tag", atcUi, TalkBlue, true); Ui.Shadow(tag, 0.35f, 6); talkTag = tag.rectTransform; Ui.Place(talkTag, zero, mid, zero, new Vector2(200, 54)); var art = Hud.Art(talkTag, ActIcons.Art("airplane"), zero, 36); Ui.Place(art.rectTransform, new Vector2(0, 0.5f), mid, new Vector2(30, 0), new Vector2(36, 36)); talkWord = Ui.Label("Word", talkTag, "", 23, Color.white, true, TextAnchor.MiddleLeft); Ui.Place(talkWord.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(54, 0), new Vector2(136, 46)); Hud.Fit(talkWord, 13); var press = tag.gameObject.AddComponent<Button>(); press.onClick.AddListener(() => { if (MateUp) AtcFace(matePlane.position); });
            // The cross: they're the dot. Tap the side they should go to; tap the middle when it's right.
            talkBox = Ui.Rect("Talk down", atcUi); Ui.Place(talkBox, right, right, new Vector2(-40, 300), new Vector2(236, 236)); talkCross = AirSheet.Make("Cross", talkBox, TalkDraw, true); var grab = talkCross.gameObject.AddComponent<AirGrab>(); grab.Up = v => { v -= Vector2.one * 118; if (v.magnitude < 36) TalkGive("good"); else TalkGive(Mathf.Abs(v.x) > Mathf.Abs(v.y) ? v.x < 0 ? "left" : "right" : v.y > 0 ? "up" : "down"); }; Ui.OwnSheet(talkBox);
            talkFar = Ui.Label("Far", talkBox, "", 23, Color.white, true); Ui.Place(talkFar.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0), new Vector2(0, 6), new Vector2(236, 32)); var sh = talkFar.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, 0.7f);
            Image Pic(string icon, Vector2 at, Color c, string order) { Hud.RoundButton(atcUi, "camera", c, Color.white, 104, () => TalkGive(order), out var img); img.type = Image.Type.Simple; foreach (Transform x in img.transform) x.gameObject.SetActive(false); Hud.Art(img.transform, ActIcons.Art(icon), zero, 58); Ui.Place(img.rectTransform, right, right, at, new Vector2(104, 104)); return img; }
            talkLand = Pic("airplane-arrival", new Vector2(-292, 432), TalkBlue, "land"); talkRound = Pic("warning", new Vector2(-292, 312), Hud.Glass, "around"); talkGo = Pic("airplane-departure", new Vector2(-292, 432), TalkBlue, "go"); talkWait = Pic("cross-mark", new Vector2(-292, 312), Hud.Glass, "wait");
        }

        static float TalkBend(float v, float full) => Mathf.Sign(v) * Mathf.Sqrt(Mathf.Clamp01(Mathf.Abs(v) / full));
        void TalkDraw(AirSheet a)
        {
            var c = Vector2.one * 118; a.Disc(c, 116, new Color(0.85f, 0.9f, 0.96f, 0.9f)); a.Disc(c, 112, Shapes.Hex("#14263F"), Shapes.Hex("#081120")); var soft = new Color(1, 1, 1, 0.28f); bool on = talkOff.magnitude < 0.34f; a.Disc(c, 38, on ? new Color(0.24f, 0.86f, 0.59f, 0.35f) : new Color(1, 1, 1, 0.08f)); a.Line(c - Vector2.right * 74, c + Vector2.right * 74, 1.2f, soft); a.Line(c - Vector2.up * 74, c + Vector2.up * 74, 1.2f, soft); for (int i = -2; i <= 2; i++) if (i != 0) { a.Disc(c + new Vector2(i * 30, 0), 3, soft); a.Disc(c + new Vector2(0, i * 30), 3, soft); }
            // The arrow that would help glows.
            foreach (var d in new[] { Vector2.left, Vector2.right, Vector2.up, Vector2.down }) { bool need = !on && (Mathf.Abs(talkOff.x) > Mathf.Abs(talkOff.y) ? d.x != 0 && Mathf.Sign(d.x) != Mathf.Sign(talkOff.x) : d.y != 0 && Mathf.Sign(d.y) != Mathf.Sign(talkOff.y)); float beat = 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 7); var col = need ? new Color(Hud.Gold.r, Hud.Gold.g, Hud.Gold.b, beat) : new Color(1, 1, 1, 0.35f); var tip = c + d * 105; var side = new Vector2(d.y, d.x) * 13; a.Line(new[] { tip - d * 16 + side, tip, tip - d * 16 - side }, need ? 4 : 2.6f, col); }
            var p = c + new Vector2(talkOff.x, talkOff.y) * 72; a.Disc(p, 13, new Color(0, 0, 0, 0.35f)); a.Disc(p, 10, on ? Hud.Mint : TalkBlue); a.Disc(p, 4, Color.white);
        }

        void TalkTick(AtcShift s, float dt)
        {
            if (Linked || Shooting) if ((talkOnDue -= dt) <= 0) { talkOnDue = 7; TalkSend("W|on|" + TalkStrip(out int e) + "|" + e + "|" + s.Sky.F.Land.Name); } if (talkTag == null) return; bool up = MateUp && Hud.Dial == null && !s.Over, high = MateHigh; On(talkTag.gameObject, up); (float side, float over, float away) = up ? TalkGlide() : (0f, 0f, 0f); bool near = up && Flat(matePlane.position - s.Eye).magnitude < 6500, coming = up && high && away > 40 && away < 6500 && Mathf.Abs(side) < 2400 && (mateClear || mateBlind); On(talkBox.gameObject, coming); On(talkLand.gameObject, near && high && !mateClear); On(talkRound.gameObject, near && high && mateClear); On(talkGo.gameObject, near && !high); On(talkWait.gameObject, near && !high); if (!up) { mateClear &= MateUp; return; }
            float w = atcUi.rect.width, h = atcUi.rect.height; var v = Rig.Cam.WorldToViewportPoint(matePlane.position + Vector3.up * 9); bool seen = v.z > 0 && v.x > 0.03f && v.x < 0.97f && v.y > 0.03f && v.y < 0.95f; Vector2 p; if (seen) p = new Vector2(v.x * w, v.y * h + 40); else { var d = matePlane.position - s.Eye; p = new Vector2(Mathf.DeltaAngle(s.Yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg) < 0 ? 122 : w - 122, h * 0.5f + 130); } p.x = Mathf.Clamp(p.x, 112, w - 112); p.y = Mathf.Clamp(p.y, 60, h - 44); if (p.x < 470 && p.y < 380) p.y = 396; if (p.x > w - 420 && p.y < 580) p.x = w - 520; talkTag.anchoredPosition = p; if (talkWord.text != MateName) talkWord.text = MateName;
            if (!coming) return; float kt = matePlaneV.magnitude * FlightModel.ToKnots; talkOff = Vector2.Lerp(talkOff, new Vector2(TalkBend(side, 60 + away * 0.18f), TalkBend(over, 14 + away * 0.05f)), 1 - Mathf.Exp(-6 * dt)); string far = (away / 1609).ToString("0.0") + " mi  ·  " + Mathf.RoundToInt(kt / 5) * 5 + " kt"; if (talkFar.text != far) talkFar.text = far; talkCross.SetVerticesDirty();
        }

        /// Nobody else gets the runway while they're on it, or nearly.
        bool TalkHolds(TowerSky.Run r)
        {
            if (!MateUp || r.Strip != shift.Sky.F.Land.Strip) return false; var at = matePlane.position; var w = r.Way; var d = at - r.Start; float along = d.x * w.x + d.z * w.z, side = Mathf.Abs(d.x * w.z - d.z * w.x); if (at.y < 12 && along > -20 && along < r.Long + 20 && side < 40) return true; if (!mateClear) return false; float away = TalkGlide().away; return away > 0 && away < 1900;
        }
        void TalkRadar(AirSheet a, Vector2 mid) { if (!MateUp) return; var p = OnRadar(matePlane.position); if ((p - mid).magnitude > RadarR - 8) p = mid + (p - mid).normalized * (RadarR - 10); float k = Mathf.Repeat(Time.unscaledTime * 0.9f, 1); a.Disc(p, 6 + k * 18, new Color(TalkBlue.r, TalkBlue.g, TalkBlue.b, 0), new Color(TalkBlue.r, TalkBlue.g, TalkBlue.b, 0.6f * (1 - k))); a.Plane(p, new Vector2(Mathf.Sin(matePlaneYaw * Mathf.Deg2Rad), Mathf.Cos(matePlaneYaw * Mathf.Deg2Rad)), 19, TalkBlue, Color.white); }
    }
}
