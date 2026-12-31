using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// How the story is shown: who's who, phone calls that ring until you pick up, scenes with a camera of their own,
    /// the goal card at the left, what you say (always on the picture dial), and the medals at the end.
    public partial class Life
    {
        /// Somebody in the story: how they look, and how they sound.
        class Who { public string Id, Name, Model, Color, Hat; public int Skin, Hair, Top, Bottom, Voice; public float Pitch = 1, Rate = 1; public bool Her => Model != null && Model.Contains("Female"); }

        static readonly Who
            Crane = new Who { Id = "crane", Name = "Silas Crane", Model = "Suit_Male", Skin = 1, Hair = 5, Top = 1, Bottom = 1, Color = "#7A1F2B", Voice = 3, Pitch = 0.84f, Rate = 0.9f },
            Nico = new Who { Id = "nico", Name = "Nico Vale", Model = "Casual2_Male", Skin = 2, Hair = 0, Top = 1, Bottom = 0, Color = "#2F6F8F", Voice = 1, Pitch = 1.04f, Rate = 1.03f },
            Hale = new Who { Id = "hale", Name = "Det. Ruth Hale", Model = "Suit_Female", Skin = 4, Hair = 0, Top = 10, Bottom = 1, Color = "#1E5F74", Voice = 2, Pitch = 0.94f, Rate = 0.97f },
            Josie = new Who { Id = "josie", Name = "Josie Bell", Model = "Casual2_Female", Skin = 1, Hair = 4, Top = 9, Bottom = 0, Color = "#C9762E", Voice = 1, Pitch = 1.1f, Rate = 1.05f },
            OldVic = new Who { Id = "vic", Name = "Vic", Model = "Casual_Bald", Skin = 4, Hair = 0, Top = 1, Bottom = 1, Color = "#5E4B8B", Voice = 2, Pitch = 0.88f, Rate = 0.98f },
            Dray = new Who { Id = "dray", Name = "Dray", Model = "Casual3_Male", Skin = 0, Hair = 0, Top = 1, Bottom = 1, Color = "#44474F", Voice = 4, Pitch = 0.8f, Rate = 0.95f },
            Dutch = new Who { Id = "dutch", Name = "Dutch", Model = "Casual_Bald", Skin = 1, Hair = 0, Top = 3, Bottom = 1, Color = "#8A3A2E", Voice = 3, Pitch = 0.78f, Rate = 0.98f };

        Who me_; Who Me { get { var l = You.Look; me_ ??= new Who { Id = "me", Color = "#3DDC97", Voice = 0 }; me_.Name = Save.name; me_.Model = l.Model; me_.Skin = l.Skin; me_.Hair = l.Hair; me_.Top = l.Top; me_.Bottom = l.Bottom; me_.Pitch = l.Female ? 1.06f : 0.96f; return me_; } }

        Avatar Cast(Who w, Vector3 at, float yaw)
        {
            var a = Mine_(Avatar.Spawn(Town.transform, w.Model, w.Skin, w.Hair, w.Top, w.Bottom, w.Name)); a.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); a.Play("idle", true, true); if (w.Hat != null) HatOn.Put(a, w.Hat); acting[w.Id] = a; return a;
        }

        Avatar Thug(Vector3 at, float yaw, int look) { var a = Mine_(Avatar.Spawn(Town.transform, look % 2 == 0 ? "Suit_Male" : "Casual3_Male", look % 5, look % 3, 1, 1, "Crane's man")); a.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); a.Play("idle", true, true); return a; }

        static void Turn(Avatar a, Vector3 to) { if (a != null) a.transform.rotation = Quaternion.Euler(0, Yaw(a.transform.position, to), 0); }

        /// Somebody walks there, on their own feet.
        IEnumerator Stroll(Avatar a, Vector3 to, float speed = 1.45f, Func<bool> stop = null)
        {
            float stuck = 0; a.Play(speed > 2.5f ? "run" : "walk", false, true); a.SetRate(speed > 2.5f ? speed / 4f : speed / 1.4f);
            while (a != null)
            {
                var d = Flat(to - a.transform.position); if (d.magnitude < 0.25f || stop != null && stop()) break; float dt = Time.deltaTime; var dir = d.normalized; bool moved = false;
                foreach (float off in new[] { 0f, 35, -35, 70, -70 })
                {
                    var go = Quaternion.Euler(0, off, 0) * dir; var p = a.transform.position + go * speed * dt; if (!Town.Walkable(p + go * 0.3f) && stuck < 3) continue;
                    a.transform.position = Footing(p); a.transform.rotation = Quaternion.Slerp(a.transform.rotation, Quaternion.LookRotation(go), dt * 8); moved = true; break;
                }
                stuck = moved ? Mathf.Max(0, stuck - dt) : stuck + dt; yield return null;
            }
            if (a != null) { a.SetRate(1); a.Play("idle", false, true); }
        }

        void Face(Image dot, Who w, float size) => FacePhoto(dot, new People.Person { Id = "story-" + w.Id + (w == me_ ? w.Model + w.Skin + w.Hair + w.Top : ""), Name = w.Name, Color = w.Color, Model = w.Model, Skin = w.Skin, Hair = w.Hair, Top = w.Top, Bottom = w.Bottom }, size);

        // ---------- The goal card ----------

        RectTransform chip; Image chipArt, chipBar, chipBarBg; Text chipText, chipFar; Vector3? goalAt; string goalName; float chipClock, bar = -1;

        void SetUpStory()
        {
            var card = Hud.Card("Story goal", Hud.Safe, Hud.Glass); chip = card.rectTransform; At(chip, 22, 150, 430, 96); card.gameObject.AddComponent<Button>().onClick.AddListener(TapGoal);
            var rim = Ui.Panel("Rim", card.transform, Hud.Gold, false, 4); rim.raycastTarget = false; At(rim.rectTransform, 0, 14, 6, 68);
            chipArt = Hud.Art(card.transform, null, Vector2.zero, 62); At(chipArt.rectTransform, 18, 17, 62, 62);
            chipText = Words(card.transform, "", 94, 8, 322, 56, 23, Color.white); chipText.horizontalOverflow = HorizontalWrapMode.Wrap; chipFar = Words(card.transform, "", 94, 62, 322, 26, 18, Hud.Gold);
            chipBarBg = Ui.Panel("Bar", card.transform, new Color(1, 1, 1, 0.14f), false, 4); chipBarBg.raycastTarget = false; At(chipBarBg.rectTransform, 94, 68, 312, 12);
            chipBar = Ui.Panel("Fill", chipBarBg.transform, Hud.Mint, false, 4); chipBar.raycastTarget = false; chipBar.rectTransform.anchorMin = Vector2.zero; chipBar.rectTransform.offsetMin = chipBar.rectTransform.offsetMax = Vector2.zero; chipBar.rectTransform.anchorMax = Vector2.one;
            chip.gameObject.SetActive(false); BuildFlags();
        }

        /// What to do next, in a few words and a picture. With a place, the blue line goes there.
        void Goal(string icon, string text, Vector3? at = null, string place = null)
        {
            StoryChip(true); chipArt.sprite = ActIcons.Art(icon); GoalText(text); goalAt = at; goalName = place ?? text; chipFar.text = ""; chipClock = 0;
            if (at != null) ShowWay(); else if (waypoint != null && wayQuiet) ClearWaypoint(false, true);
        }

        void GoalText(string text) { if (chipText != null) chipText.text = text; chip.localScale = Vector3.one * 1.08f; }
        void ShowWay() { if (goalAt == null) return; wayQuiet = true; SetWaypoint(goalAt.Value, goalName); wayQuiet = true; }

        /// How something is going: a closeness, somebody's health, how much you've heard. Below zero puts the bar away.
        void GoalBar(float v, Color c) { bar = v; if (chipBar == null) return; Show(chipBarBg, v >= 0); chipBar.color = c; chipBar.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(v), 1); }
        void StoryChip(bool on) { if (chip == null || chip.gameObject.activeSelf == on) return; chip.gameObject.SetActive(on); if (on) { chipText.text = ""; chipFar.text = ""; GoalBar(-1, default); } else goalAt = null; }

        void TapGoal()
        {
            if (InMine) { PitDial(); return; } if (WingsOn) { WingDial(); return; }
            if (!StoryOn || sceneOn) return;
            Hud.OpenDial(Tales[Tale.playing].Name, new List<RadialDial.Item>
            {
                new RadialDial.Item { Label = "Show the way", Sub = goalAt != null ? "The blue line back to it" : "There's no one place to go right now", Icon = "compass", Enabled = goalAt != null, Pick = ShowWay },
                new RadialDial.Item { Label = "From the top", Sub = "Start this mission again", Icon = "clapper-board", Pick = () => { bool again = Tale.again; int m = Tale.playing; CloseScene(); HangUp(); TidyPart(); StartMission(m, again); } },
                new RadialDial.Item { Label = "Not now", Sub = Tales[Tale.playing].Side ? "They'll be there next time" : "They'll call you again later. Nothing is lost", Icon = "crescent-moon", Pick = StopStory },
            }, new RadialDial.Options { Icon = Tales[Tale.playing].Art });
        }

        // ---------- Phone calls ----------

        RectTransform call; Text callName, callText; int answer; AudioSource ringer; Image callHalo;

        void CallCard(Who w, bool ringing)
        {
            HangUp(); var c = Hud.Card("Call", Hud.Safe, new Color(0.07f, 0.09f, 0.15f, 0.94f)); call = c.rectTransform; At(call, 22, 256, ringing ? 430 : 620, 128); c.raycastTarget = !ringing; if (!ringing) c.gameObject.AddComponent<Button>().onClick.AddListener(() => skip = true);
            callHalo = Ui.Panel("Halo", c.transform, Shapes.Hex("#3DDC97"), true); callHalo.raycastTarget = false; At(callHalo.rectTransform, 12, 12, 104, 104);
            var dot = Ui.Panel("Face", c.transform, Shapes.Hex(w.Color), true); dot.raycastTarget = false; At(dot.rectTransform, 18, 18, 92, 92); Face(dot, w, 92);
            callName = Words(c.transform, w.Name, 130, 12, ringing ? 150 : 460, 34, 22, ringing ? Color.white : Hud.Gold); callText = Words(c.transform, ringing ? "Calling you" : "", 130, 46, ringing ? 150 : 474, 74, ringing ? 18 : 22, ringing ? Hud.Muted : Color.white, ringing ? TextAnchor.UpperLeft : TextAnchor.UpperLeft, false);
            callText.horizontalOverflow = HorizontalWrapMode.Wrap;
            if (!ringing) return;
            void Round(string art, string color, float x, int said) { Hud.RoundButton(c.transform, "phone", Shapes.Hex(color), Color.clear, 66, () => answer = said, out var img); At(img.rectTransform, x, 31, 66, 66); Pic(img.transform, art, 13, 13, 40); }
            Round("telephone-receiver", "#2FAE66", 354, 1); Round("cross-mark", "#3A3F4C", 280, -1);
        }

        void HangUp() { if (call != null) Destroy(call.gameObject); call = null; callText = null; if (ringer != null) ringer.Stop(); }

        void RingTone(bool on)
        {
            if (ringer == null) { ringer = gameObject.AddComponent<AudioSource>(); ringer.playOnAwake = false; ringer.loop = true; ringer.volume = 0.4f; ringer.clip = AirSounds.Clip("under_phone_ring"); }
            if (on) ringer.Play(); else ringer.Stop();
        }

        /// The phone rings. Pick up and the mission starts; let it go and they write, and try again later.
        IEnumerator Ring(int m)
        {
            var def = Tales[m]; CallCard(def.From, true); RingTone(true); Buzz(); answer = 0; float until = Time.unscaledTime + 22;
            while (answer == 0 && (storyTest || Time.unscaledTime < until && StoryFree)) { if (Mathf.Repeat(Time.unscaledTime, 2) < Time.unscaledDeltaTime) Buzz(); yield return null; }
            RingTone(false);
            if (answer != 1)
            {
                HangUp(); storyWait = 300; if (answer < 0) AirSounds.Under("phone_down", 0.4f); int at = m;
                Notify("story" + m, def.From.Name, def.Text, "Call back", () => { if (!StoryOn && Tale.next == at && StoryFree) { storyRun.Clear(); storyRun.Push(PickedUp(at)); } else storyWait = Mathf.Min(storyWait, 5); }, 6, () => !StoryOn && Tale.next == at);
                yield break;
            }
            yield return PickedUp(m);
        }

        IEnumerator PickedUp(int m) { AirSounds.Under("phone_up", 0.4f); CallCard(Tales[m].From, false); yield return Tales[m].Call(); AirSounds.Under("phone_down", 0.35f); HangUp(); StartMission(m, false); }

        /// A call in the middle of a mission: it rings a moment, then you pick up by yourself.
        IEnumerator Phone(Who w, params (Who who, string line)[] lines)
        {
            CallCard(w, true); RingTone(true); Buzz(); answer = 0; float until = Time.time + 4; while (answer <= 0 && Time.time < until) yield return null;
            RingTone(false); AirSounds.Under("phone_up", 0.4f); CallCard(w, false); foreach (var (who, line) in lines) yield return Tell(who, line); AirSounds.Under("phone_down", 0.35f); HangUp();
        }

        // ---------- Somebody says something ----------

        bool skip;
        static float LineTime(string line) => Mathf.Max(1.8f, 0.8f + line.Length * 0.058f);

        /// One line, spoken and written: at the bottom of a scene, on the phone card, or in a bubble over their head.
        IEnumerator Tell(Who w, string line, Avatar a = null, bool shot = true)
        {
            Voice.Say(line, w.Her, w.Voice, w.Pitch, w.Rate, 1, true); float left = LineTime(line); skip = false;
            if (sceneOn) { if (a != null && shot) ShotOf(a); subName.text = w.Name; subName.color = w == me_ ? Hud.Mint : Hud.Gold; subText.text = line; Gesturing(a, true); }
            else if (call != null) { callName.text = w.Name; callName.color = w == me_ ? Hud.Mint : Hud.Gold; callText.text = line; }
            else if (a != null) { var t = a.transform; var p = t.position; Hud.Reply(() => t != null ? t.position + Vector3.up * 2.1f : p + Vector3.up * 2.1f, line, left); }
            else Hud.Say(line, Shapes.Hex(w.Color), left);
            while ((left -= Time.deltaTime) > 0 && !skip) yield return null;
            if (skip) { Voice.Stop(); skip = false; } Gesturing(a, false); if (sceneOn) subText.text = subName.text = "";
        }

        void Gesturing(Avatar a, bool on) { if (a == null || a.Limp) return; var g = a.GetComponent<Gesture>(); if (g == null) { if (!on) return; g = a.gameObject.AddComponent<Gesture>(); } if (on) g.Set(PocketPet.Gesture.Kind.Talk); else g.Clear(); }

        /// What you say or do, on the dial. The answer is in chose.
        int chose;
        IEnumerator Choose(string title, string situation, params (string label, string icon, string sub)[] ways)
        {
            chose = -1; var items = new List<RadialDial.Item>(); for (int i = 0; i < ways.Length; i++) { int k = i; items.Add(new RadialDial.Item { Label = ways[i].label, Icon = ways[i].icon, Sub = ways[i].sub, Pick = () => chose = k }); }
            void Open() => Hud.OpenDial(title, items, new RadialDial.Options { Icon = "speech-balloon", Text = situation, MustPick = true });
            Open(); while (chose < 0) { if (Hud.Dial == null || Hud.Dial.Closing && chose < 0 && !Hud.Busy) { yield return null; if (chose < 0 && Hud.Dial == null) Open(); } yield return null; }
        }

        // ---------- Scenes ----------

        bool sceneOn; RectTransform scene_; Text subName, subText; CanvasGroup controls; Vector3 eyeAt, eyeTo, eyePush; float eyeFov = 40, sceneFrom, keptNear;

        /// The controls go away, black bars come in, and the camera is the story's until CloseScene.
        void OpenScene()
        {
            if (sceneOn) return; sceneOn = true; SetSpeed(1); Hud.CloseModal(); HangUp(); gunOut = firing = fistsOn = false; LeaveCover(); You.ResetAll(); if (Rig.FollowTarget != You.transform && !InCar) Rig.FollowTarget = You.transform;
            controls ??= Hud.Safe.gameObject.AddComponent<CanvasGroup>(); controls.alpha = 0; controls.blocksRaycasts = controls.interactable = false; Hud.Stick.Unlock();
            scene_ = Ui.Rect("Scene", Hud.Root); Ui.Stretch(scene_); var tap = scene_.gameObject.AddComponent<Image>(); tap.color = Color.clear; scene_.gameObject.AddComponent<Button>().onClick.AddListener(() => skip = true);
            foreach (int e in new[] { 0, 1 }) { var b = Ui.Panel("Bar", scene_, Color.black); b.sprite = null; b.raycastTarget = false; b.rectTransform.anchorMin = new Vector2(0, e); b.rectTransform.anchorMax = new Vector2(1, e); b.rectTransform.pivot = new Vector2(0.5f, e); b.rectTransform.sizeDelta = new Vector2(0, e == 0 ? 170 : 84); b.rectTransform.anchoredPosition = Vector2.zero; }
            subName = Ui.Label("Name", scene_, "", 24, Hud.Gold, true); Ui.Place(subName.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 124), new Vector2(900, 34)); subName.raycastTarget = false;
            subText = Ui.Label("Line", scene_, "", 31, Color.white, false); Hud.Fit(subText, 20); subText.horizontalOverflow = HorizontalWrapMode.Wrap; Ui.Place(subText.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(1300, 92)); subText.raycastTarget = false;
            keptNear = Rig.Cam.nearClipPlane;
        }

        void CloseScene()
        {
            if (!sceneOn) return; sceneOn = false; if (scene_ != null) Destroy(scene_.gameObject); if (tape != null) Destroy(tape.gameObject); tape = null; Voice.Stop(); controls.alpha = 1; controls.blocksRaycasts = controls.interactable = true;
            Rig.Cam.nearClipPlane = keptNear; if (InCar) { Rig.Walker = MyCar.transform; Rig.Mode = CameraRig.View.Chase; } else { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.ShoulderFrom(You.transform.eulerAngles.y); } Rig.Snap();
        }

        void EyeFrom(Vector3 from, Vector3 at, float fov = 40, Vector3 push = default) { eyeAt = from; eyeTo = at; eyeFov = fov; eyePush = push; sceneFrom = Time.time; AimScene(); }

        void AimScene()
        {
            Rig.Mode = CameraRig.View.Scope; Rig.Cam.fieldOfView = eyeFov; Rig.Cam.nearClipPlane = 0.08f; var p = eyeAt + eyePush * Mathf.Min(8, Time.time - sceneFrom);
            Rig.Cam.transform.SetPositionAndRotation(p, Quaternion.LookRotation(eyeTo - p));
        }

        readonly List<Avatar> table = new List<Avatar>();       // who's in this conversation; you count
        /// Where somebody's feet are. Abroad you're kept at height 0 and only your body is lifted, so the camera looked up from under the street.
        Vector3 StoodAt(Avatar a) => a == You.Look ? YouAt : a.transform.position;
        /// Over the shoulder of whoever they're talking to.
        void ShotOf(Avatar a)
        {
            var from = a == You.Look ? table.Find(x => x != null && x != You.Look) : You.Look; if (from == null) from = You.Look; Vector3 p = StoodAt(a), q = StoodAt(from); var d = Flat(p - q); if (d.sqrMagnitude < 0.05f) d = a.transform.forward * -1; d.Normalize();
            float side = a == You.Look ? -1 : 1; var eye = q - d * 0.75f + Right(d) * 0.62f * side + Vector3.up * 1.68f; for (int i = 0; i < 4 && !Clear(eye, p); i++) eye += d * 0.35f; EyeFrom(eye, p + Vector3.up * 1.5f + Right(d) * 0.18f * side, 36, d * 0.035f);
        }

        /// You and them, face to face at arm's length and a half, with a view of both first.
        IEnumerator Meet(Avatar who, params Avatar[] others)
        {
            OpenScene(); table.Clear(); table.Add(You.Look); table.Add(who); table.AddRange(others); var at = who.transform.position; var from = Flat(You.transform.position - at); if (from.magnitude < 0.3f) from = who.transform.forward; from.Normalize();
            var spot = Spot(at + from * 1.7f, 0.3f); You.ResetAll(); You.Place(spot, Yaw(spot, at)); Turn(who, spot); foreach (var o in others) Turn(o, spot); var mid = (at + spot) / 2 + Vector3.up * 1.35f; var side = Right(from);
            if (!Clear(mid, mid + side * 3.4f)) side = -side; EyeFrom(mid + side * 3.3f + Vector3.up * 0.25f - from * 0.6f, mid, 44, -side * 0.08f); yield return Hold_(1.5f);
        }

        RectTransform tape;
        /// The scene seen through a security camera: green-gray, with a red dot and the time.
        void TapeLook(string where)
        {
            tape = Ui.Rect("Tape", scene_); Ui.Stretch(tape); tape.SetAsFirstSibling(); var tint = Ui.Panel("Tint", tape, new Color(0.18f, 0.34f, 0.28f, 0.38f)); tint.sprite = null; tint.raycastTarget = false; Ui.Stretch(tint.rectTransform);
            for (int i = 0; i < 44; i++) { var l = Ui.Panel("Line", tape, new Color(0, 0, 0, 0.11f)); l.sprite = null; l.raycastTarget = false; l.rectTransform.anchorMin = new Vector2(0, i / 44f); l.rectTransform.anchorMax = new Vector2(1, i / 44f + 0.009f); l.rectTransform.offsetMin = l.rectTransform.offsetMax = Vector2.zero; }
            var dot = Ui.Panel("Rec", tape, Shapes.Hex("#E2362C"), true); dot.raycastTarget = false; At(dot.rectTransform, 60, 112, 26, 26); var t = Words(tape, "REC   " + where + "   02:14 AM", 100, 104, 900, 42, 28, new Color(0.9f, 1, 0.94f)); t.raycastTarget = false;
        }

        // ---------- Every frame ----------

        void StageTick()
        {
            if (sceneOn) { AimScene(); if (Save.hp < 60) Save.hp = 60; if (Hud.Dial != null && !Hud.Dial.Closing) Hud.Dial.transform.SetAsLastSibling(); }
            if (call != null && callHalo != null) { float k = answer == 0 && callText != null && callText.text == "Calling you" ? 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7) : 0.25f; callHalo.color = new Color(0.24f, 0.86f, 0.59f, k); }
            if (chip == null || !chip.gameObject.activeSelf) return;
            chip.localScale = Vector3.MoveTowards(chip.localScale, Vector3.one, Time.unscaledDeltaTime * 0.4f);
            if ((chipClock -= Time.unscaledDeltaTime) > 0) return; chipClock = 0.3f;
            if (clockEnd > Time.time) { int left = Mathf.CeilToInt(clockEnd - Time.time); chipFar.text = left / 60 + ":" + (left % 60).ToString("00") + " left"; } else if (goalAt != null && bar < 0) { float d = Flat(goalAt.Value - (suitOn ? suitFly.Pos : MePos)).magnitude; chipFar.text = d < 12 ? "Right here" : d < 1000 ? Mathf.RoundToInt(d) + " m" : (d / 1000).ToString("0.0") + " km"; } else chipFar.text = "";
        }

        // ---------- Black screens and the end of a mission ----------

        RectTransform Dark(string why, bool again)
        {
            var r = Ui.Rect("Dark", Hud.Root); Ui.Stretch(r); var b = Ui.Panel("Black", r, Color.black); b.sprite = null; Ui.Stretch(b.rectTransform); r.gameObject.AddComponent<CanvasGroup>().alpha = 0;
            if (again) Hud.Art(r, ActIcons.Art("clapper-board"), new Vector2(0, 70), 150); var t = Ui.Label("Why", r, why, 40, Color.white, true); Ui.Place(t.rectTransform, Center, Center, new Vector2(0, -60), new Vector2(1300, 60));
            if (again) { var u = Ui.Label("Back", r, "Back to the last checkpoint", 24, Hud.Muted); Ui.Place(u.rectTransform, Center, Center, new Vector2(0, -112), new Vector2(900, 40)); } return r;
        }

        static void Shade(RectTransform r, float a) { if (r != null) r.GetComponent<CanvasGroup>().alpha = Mathf.Clamp01(a); }
        IEnumerator Lift(RectTransform r) { for (float t = 0; t < 0.6f; t += Time.unscaledDeltaTime) { Shade(r, 1 - t / 0.6f); yield return null; } if (r != null) Destroy(r.gameObject); }

        IEnumerator PassCard(int m, int won, int respect, float time)
        {
            while (Hud.Busy || sceneOn) yield return null;
            var def = Tales[m]; Sfx("jingle_skill", 0.8f); var card = Hud.Card(def.Side ? "Job done" : "Mission passed", Hud.Safe, new Color(0.07f, 0.09f, 0.15f, 0.95f)); Ui.Place(card.rectTransform, Center, Center, new Vector2(0, 90), new Vector2(820, 330)); bool gone = false; card.gameObject.AddComponent<Button>().onClick.AddListener(() => gone = true);
            Pic(card.transform, def.Art, 34, 34, 120); Words(card.transform, def.Name, 180, 34, 600, 60, 44, Color.white); Words(card.transform, (def.Side ? "$" + respect.ToString("N0") : "+" + respect + " respect") + "   ·   " + (int)(time / 60) + ":" + ((int)time % 60).ToString("00"), 180, 96, 600, 40, 26, Hud.Gold);
            var what = new[] { ("shield", "No restarts"), ("running-shoe", "Under " + Mathf.RoundToInt(def.Par / 60) + " min"), (def.MedalArt, def.Medal) };
            for (int i = 0; i < 3; i++)
            {
                bool got = (won & 1 << i) != 0; var b = Box(card.transform, 34 + i * 254, 176, 240, 126, new Color(1, 1, 1, got ? 0.12f : 0.04f)); var pic = Pic(b.transform, what[i].Item1, 14, 16, 64); pic.color = new Color(1, 1, 1, got ? 1 : 0.25f); if (got) Pic(b.transform, "glowing-star", 166, 16, 56);
                Words(b.transform, what[i].Item2, 14, 84, 214, 34, 20, got ? Color.white : Hud.Muted);
            }
            for (float t = 0; t < 7 && !gone; t += storyTest ? Time.deltaTime : Time.unscaledDeltaTime) { card.rectTransform.localScale = Vector3.one * Mathf.Min(1, 0.8f + t * 1.2f); yield return null; }
            if (card != null) Destroy(card.gameObject);
        }

        // ---------- The story on your phone ----------

        int storyAct = -1;

        /// The six acts as pictures along the top, and a card for every mission of the one you're looking at: play the next
        /// one, or a finished one again for the medals you're missing.
        void OpenStoryApp() { storyAct = Tale.next < StoryCount ? Tales[Tale.next].Act : Tales[StoryCount - 1].Act; StoryPage(); }

        void StoryPage()
        {
            var body = PhonePage("Untouchable", "clapper-board", OpenPhone); const float gap = 16, top = 104; float tab = (PhoneW - gap * 5) / 6; int open = Tale.next < StoryCount ? Tales[Tale.next].Act : 5;
            for (int a = 0; a < 6; a++)
            {
                int act = a; bool there = a <= open && Array.Exists(Tales, x => x.Act == act); var t = PhotoCard(body, a * (tab + gap), 0, tab, top, null, null, Shapes.Hex(!there ? "#20242F" : a == storyAct ? "#C2872B" : "#234B63"), a == storyAct, there ? () => { storyAct = act; StoryPage(); } : (Action)null);
                var pic = Pic(t, there ? ActNames[a].art : "locked", 12, 18, 66); if (!there) pic.color = new Color(1, 1, 1, 0.3f); if (!there) continue;
                Words(t, ActNames[a].name, 88, 14, tab - 96, 34, 22, Color.white); int respect = a == 0 ? Tale.respect : Tale.west[a - 1]; Pic(t, "crown", 88, 52, 30); Words(t, respect.ToString(), 124, 52, tab - 132, 32, 22, Hud.Gold);
            }
            var mine = new List<int>(); for (int i = 0; i < Tales.Length; i++) if (Tales[i].Act == storyAct) mine.Add(i); int across = Mathf.Max(4, (mine.Count + 1) / 2); float w = (PhoneW - gap * (across - 1)) / across, h = (PhoneH - top - gap * 2) / 2, art_ = Mathf.Min(116, w - 60);
            for (int n = 0; n < mine.Count; n++)
            {
                int m = mine[n]; var def = Tales[m]; bool done = (Tale.medals[m] & 8) != 0, next = m == Tale.next, now = StoryOn && Tale.playing == m; Action go = null;
                if (done || next && StoryReady) go = () => { if (now) { Hud.CloseModal(); ShowWay(); return; } Hud.CloseModal(); if (StoryOn || !StoryFree) { Toast(StoryOn ? "Finish the one you're on first." : "Not right now.", true); return; } storyRun.Clear(); if (done) StartMission(m, m < Tale.next); else storyRun.Push(PickedUp(m)); };
                var c = PhotoCard(body, n % across * (w + gap), top + gap + n / across * (h + gap), w, h, null, null, Shapes.Hex(done ? "#234B63" : next ? "#7A1F2B" : "#20242F"), now, go);
                var art = Pic(c, done || next ? def.Art : "locked", (w - art_) / 2, 24, art_); if (!done && !next) art.color = new Color(1, 1, 1, 0.3f);
                Words(c, done || next ? def.Name : "", 16, h - 108, w - 32, 42, across > 5 ? 22 : 27, Color.white);
                if (done) for (int k = 0; k < 3; k++) { var s = Pic(c, k == 0 ? "shield" : k == 1 ? "running-shoe" : def.MedalArt, 16 + k * 50, h - 60, 42); if ((Tale.medals[m] & 1 << k) == 0) s.color = new Color(1, 1, 1, 0.18f); }
                else if (next) Words(c, now ? "You're on it" : "Call " + def.From.Name.Split(' ')[0], 16, h - 58, w - 32, 36, 21, Hud.Gold);
            }
        }
    }
}
