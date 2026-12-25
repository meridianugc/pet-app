using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketPet
{
    /// What's on the screen while you fly: the stick on the left, a tall throttle lever under the right thumb with
    /// flaps and camera beside it, a speed dial and a height dial, the way home at the top, and the four approach
    /// lights when you're lined up to land (two white and two red is just right). Pictures, no menus.
    public partial class Life
    {
        RectTransform flyUi, flyArrow, flyKnotHand, flyFeetHand; ThrottleLever flyLever;
        Text flyKnots, flyFeet; Image flySlow, flyGood, flyFast, flyFeetFill, flyHome1; Button flyDoor; GameObject flyPapi, flyHomeRing, flyPull; readonly GameObject[] flyDials = new GameObject[2];
        readonly Image[] flyPapiDots = new Image[4], flyFlapDots = new Image[3], flyStarPics = new Image[3]; RectTransform flyStarRow;
        float flyKnotShown, flyFeetShown, flyStarsUntil;

        void BuildFlyHud()
        {
            Hud.SetFight(true); MakeFlyHud();
            flyUi.gameObject.SetActive(true); flyLever.Set(0); flyStarRow.gameObject.SetActive(false); flyPapi.SetActive(false); flyPull.SetActive(false); flyDoor.gameObject.SetActive(false);
            flyKnotShown = flyFeetShown = 0; FlyView1(flyCockpit);
        }

        /// Made while you walk up to the plane, so climbing in is instant.
        void MakeFlyHud()
        {
            if (flyUi == null)
            {
                flyUi = Ui.Rect("Flying", Hud.Safe); Ui.Stretch(flyUi);
                var right = new Vector2(1, 0); var mid = new Vector2(0.5f, 0.5f);
                // The throttle.
                var track = Ui.Panel("Throttle", flyUi, Hud.Glass, true); Ui.Shadow(track, 0.25f, 5);
                Ui.Place(track.rectTransform, right, right, new Vector2(-46, 96), new Vector2(92, 400));
                flyLever = track.gameObject.AddComponent<ThrottleLever>(); flyLever.Build(v => { if (flyer != null) flyer.Lever = v; });
                // Flaps (three dots for how far they're down), the camera, and the door when you've stopped.
                Hud.RoundButton(flyUi, "flaps", Hud.Glass, Color.white, 116, () => { if (flyer != null) flyer.FlapSetting = (flyer.FlapSetting + 1) % 4; }, out var flap);
                Ui.Place(flap.rectTransform, right, right, new Vector2(-172, 128), new Vector2(116, 116));
                for (int i = 0; i < 3; i++)
                {
                    flyFlapDots[i] = Ui.Panel("Dot", flap.transform, new Color(1, 1, 1, 0.35f), true); flyFlapDots[i].type = Image.Type.Simple; flyFlapDots[i].raycastTarget = false;
                    Ui.Place(flyFlapDots[i].rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2((i - 1) * 26, -10), new Vector2(16, 16));
                }
                Hud.RoundButton(flyUi, "camera", Hud.Glass, Color.white, 100, () => FlyView1(!flyCockpit), out var cam);
                Ui.Place(cam.rectTransform, right, right, new Vector2(-180, 288), new Vector2(100, 100));
                flyDoor = Hud.RoundButton(flyUi, "door", Hud.Mint, Hud.Ink, 116, () => LeavePlane(), out var door);
                flap.type = cam.type = door.type = Image.Type.Simple;
                Ui.Place(door.rectTransform, right, right, new Vector2(-316, 128), new Vector2(116, 116));

                // The two dials.
                RectTransform Dial(string name, float x, string unit, out Text number, out RectTransform hand)
                {
                    var bg = Ui.Panel(name, flyUi, new Color(0.09f, 0.13f, 0.20f, 0.88f), true); bg.type = Image.Type.Simple; bg.raycastTarget = false; Ui.Shadow(bg, 0.25f, 5);
                    Ui.Place(bg.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(x, 26), new Vector2(172, 172));
                    number = Ui.Label("Number", bg.transform, "0", 46, Color.white, true); Ui.Place(number.rectTransform, mid, mid, new Vector2(0, 6), new Vector2(150, 56));
                    var u = Ui.Label("Unit", bg.transform, unit, 20, Hud.Muted, true); Ui.Place(u.rectTransform, mid, mid, new Vector2(0, -34), new Vector2(150, 28));
                    hand = Ui.Rect("Hand", bg.transform); Ui.Place(hand, mid, mid, Vector2.zero, new Vector2(10, 10));
                    var tip = Ui.Panel("Tip", hand, Color.white, false, 4); tip.raycastTarget = false; Ui.Place(tip.rectTransform, mid, mid, new Vector2(0, 70), new Vector2(7, 30));
                    flyDials[x < 0 ? 0 : 1] = bg.gameObject; return bg.rectTransform;
                }
                // Arcs run 270 degrees clockwise from the lower left.
                Image Arc(RectTransform on, Color c, float from, float to)
                {
                    var a = Ui.Rect("Arc", on).gameObject.AddComponent<Image>(); a.sprite = Icons.Ring(0.09f); a.color = c; a.raycastTarget = false;
                    a.type = Image.Type.Filled; a.fillMethod = Image.FillMethod.Radial360; a.fillOrigin = (int)Image.Origin360.Bottom; a.fillClockwise = true; a.fillAmount = (to - from) * 0.75f;
                    Ui.Place(a.rectTransform, mid, mid, Vector2.zero, new Vector2(154, 154)); a.rectTransform.localRotation = Quaternion.Euler(0, 0, -45 - from * 270); a.transform.SetAsFirstSibling();
                    return a;
                }
                var speed = Dial("Speed", -100, "KNOTS", out flyKnots, out flyKnotHand);
                flySlow = Arc(speed, Shapes.Hex("#FF5A4E"), 0, 0.3f); flyGood = Arc(speed, Hud.Mint, 0.3f, 0.8f); flyFast = Arc(speed, Hud.Gold, 0.8f, 1);
                var high = Dial("Height", 100, "FEET", out flyFeet, out flyFeetHand);
                Arc(high, new Color(1, 1, 1, 0.16f), 0, 1); flyFeetFill = Arc(high, Shapes.Hex("#62A8FF"), 0, 1); flyFeetFill.transform.SetSiblingIndex(1);

                // Pull up now: a green arrow over the speed dial.
                var pull = Ui.Panel("Pull up", flyUi, Hud.Mint, true); pull.type = Image.Type.Simple; pull.raycastTarget = false; flyPull = pull.gameObject;
                Ui.Place(pull.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(64, 250), new Vector2(84, 84));
                Hud.Art(pull.transform, Icons.Get("up"), Vector2.zero, 48).color = Hud.Ink;

                // The way back to the runway.
                var ring = Ui.Panel("Home", flyUi, Hud.Glass, true); ring.type = Image.Type.Simple; ring.raycastTarget = false; Ui.Shadow(ring, 0.25f, 5); flyHomeRing = ring.gameObject;
                Ui.Place(ring.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -22), new Vector2(104, 104));
                Hud.Art(ring.transform, Icons.Get("runway"), Vector2.zero, 46).color = Color.white;
                flyArrow = Ui.Rect("Arrow", ring.transform); Ui.Place(flyArrow, mid, mid, Vector2.zero, new Vector2(104, 104));
                flyHome1 = Hud.Art(flyArrow, Icons.Get("play1"), new Vector2(0, 47), 40); flyHome1.color = Hud.Gold; flyHome1.rectTransform.localRotation = Quaternion.Euler(0, 0, 90);
                // The approach lights, as you'd see them beside the runway.
                var pill = Ui.Panel("Approach", flyUi, Hud.Glass, true); pill.raycastTarget = false; Ui.Shadow(pill, 0.25f, 5); flyPapi = pill.gameObject;
                Ui.Place(pill.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -140), new Vector2(214, 56));
                for (int i = 0; i < 4; i++)
                {
                    flyPapiDots[i] = Ui.Panel("Light", pill.transform, Color.white, true); flyPapiDots[i].type = Image.Type.Simple; flyPapiDots[i].raycastTarget = false;
                    Ui.Place(flyPapiDots[i].rectTransform, mid, mid, new Vector2((i - 1.5f) * 48, 0), new Vector2(32, 32));
                }
                // How the landing went, in stars.
                flyStarRow = Ui.Rect("Stars", flyUi); Ui.Place(flyStarRow, new Vector2(0.5f, 0.5f), mid, new Vector2(0, 150), new Vector2(360, 110));
                for (int i = 0; i < 3; i++) flyStarPics[i] = Hud.Art(flyStarRow, Icons.Get("badge"), new Vector2((i - 1) * 110, i == 1 ? 14 : 0), i == 1 ? 116 : 92);
                flyUi.gameObject.SetActive(false);
            }
        }

        void HideFlyHud()
        {
            if (flyUi != null) flyUi.gameObject.SetActive(false);
            Hud.SetFight(false);
        }

        /// Inside, the plane's own gauges tell you how fast and how high.
        void FlyView1(bool inside) { flyCockpit = inside; foreach (var d in flyDials) if (d != null) d.SetActive(!inside); flySky?.Close(inside); flyLook = flyLookUp = 0; flyRoll = 0; if (fieldPlane != null) flyCamYaw = fieldPlane.eulerAngles.y; }

        static float KnotArc(float knots) => Mathf.Clamp01(knots / 160);

        void FlyHudTick(float dt)
        {
            Hud.SetFight(true);
            if (flyUi == null || flyer == null) return;
            var f = flyer; float knots = f.V * FlightModel.ToKnots, feet = Mathf.Max(0, f.Pos.y) * 3.28f, k = 1 - Mathf.Exp(-dt * 9);
            flyKnotShown = Mathf.Lerp(flyKnotShown, knots, k); flyFeetShown = Mathf.Lerp(flyFeetShown, feet, k);
            flyLever.Set(f.Lever);
            // Green starts where she'll lift off, or in the air a little above where she'd stall.
            float slow = KnotArc((f.OnGround ? f.LiftSpeed * 0.97f : f.StallSpeed * 1.14f) * FlightModel.ToKnots), fast = KnotArc(132);
            void Span(Image a, float from, float to) { a.fillAmount = Mathf.Max(0, to - from) * 0.75f; a.rectTransform.localRotation = Quaternion.Euler(0, 0, -45 - from * 270); }
            Span(flySlow, 0, slow - 0.012f); Span(flyGood, slow, fast - 0.012f); Span(flyFast, fast, 1); Span(flyFeetFill, 0, Mathf.Clamp01(flyFeetShown / 3300));
            flyKnotHand.localRotation = Quaternion.Euler(0, 0, 135 - KnotArc(flyKnotShown) * 270); flyFeetHand.localRotation = Quaternion.Euler(0, 0, 135 - Mathf.Clamp01(flyFeetShown / 3300) * 270);
            bool low = !f.OnGround && KnotArc(knots) < slow;
            Show(flyKnots, Mathf.RoundToInt(flyKnotShown)); Show(flyFeet, Mathf.RoundToInt(flyFeetShown / (flyFeetShown > 200 ? 10 : 1)) * (flyFeetShown > 200 ? 10 : 1));
            flyKnots.color = low && Mathf.Repeat(Time.time, 0.4f) < 0.2f ? Shapes.Hex("#FF5A4E") : Color.white;
            On(flyPull, f.OnGround && f.Lever > 0.5f && KnotArc(knots) > slow && f.Pitch < 3);
            flyPull.transform.localScale = Vector3.one * (1 + 0.08f * Mathf.Sin(Time.time * 9));
            for (int i = 0; i < 3; i++) flyFlapDots[i].color = i < f.FlapSetting ? Hud.Mint : new Color(1, 1, 1, 0.35f);
            On(flyDoor.gameObject, f.OnGround && f.V < 0.7f && f.Lever < 0.05f && f.Pos.y < 1.2f + (Mtn.In(f.Pos.x, f.Pos.z) ? 400 : 0) && Town.World.Contains(new Vector2(f.Pos.x, f.Pos.z)));

            // Home: the arrow turns around the ring, from where you're looking.
            var to = new Vector3(Town.FieldRunX, 0, (RunZ0(FieldTier) + RunZ1(FieldTier)) / 2) - f.Pos; to.y = 0;
            On(flyHomeRing, !f.OnGround || !flyOnField);
            flyArrow.localRotation = Quaternion.Slerp(flyArrow.localRotation, Quaternion.Euler(0, 0, -Mathf.DeltaAngle(Rig.Cam.transform.eulerAngles.y, Quaternion.LookRotation(to.sqrMagnitude > 1 ? to : Vector3.forward).eulerAngles.y)), 1 - Mathf.Exp(-dt * 8));
            bool lined = Approach(out float angle, out _); On(flyPapi, lined);
            if (lined) { int white = Whites(angle); for (int i = 0; i < 4; i++) flyPapiDots[i].color = i >= 4 - white ? Color.white : Shapes.Hex("#FF3B30"); }
            if (flyStarRow.gameObject.activeSelf)
            {
                float left = flyStarsUntil - Time.time; if (left <= 0) flyStarRow.gameObject.SetActive(false);
                flyStarRow.localScale = Vector3.one * (left > 2.7f ? Mathf.Lerp(1.25f, 1, (3 - left) / 0.3f) : 1);
            }
        }

        static void On(GameObject g, bool on) { if (g.activeSelf != on) g.SetActive(on); }
        static readonly string[] numerals = new string[4200];
        static void Show(Text t, int n) { n = Mathf.Clamp(n, 0, numerals.Length - 1); var s = numerals[n] ??= n.ToString(); if (!ReferenceEquals(t.text, s)) t.text = s; }

        void FlyStars(int n)
        {
            if (flyStarRow == null) return;
            flyStarRow.gameObject.SetActive(true); flyStarsUntil = Time.time + 3;
            for (int i = 0; i < 3; i++) flyStarPics[i].color = i < n ? Hud.Gold : new Color(0.1f, 0.12f, 0.18f, 0.55f);
        }

        // ---------- The approach lights ----------

        const float GlideAngle = 4.2f;
        static int Whites(float angle) => angle > GlideAngle + 1.3f ? 4 : angle > GlideAngle + 0.5f ? 3 : angle > GlideAngle - 0.5f ? 2 : angle > GlideAngle - 1.3f ? 1 : 0;
        /// Where each end's wheels should meet the runway.
        Vector3 Aim(int end) => new Vector3(Town.FieldRunX, 0, end == 0 ? RunZ0(FieldTier) + 45 : RunZ1(FieldTier) - 45);

        /// Lined up with one end of your runway, coming in. angle: how steeply you look down at it.
        bool Approach(out float angle, out int end)
        {
            angle = 0; end = 0; var f = flyer;
            if (f == null || f.OnGround || FieldTier < 1 || flyAloft < 12) return false;
            end = Mathf.Abs(Mathf.DeltaAngle(f.Yaw, 0)) < 90 ? 0 : 1; var aim = Aim(end); float away = (aim.z - f.Pos.z) * (end == 0 ? 1 : -1);
            if (away < 25 || away > 1500 || Mathf.Abs(f.Pos.x - aim.x) > 40 + away * 0.35f || Mathf.Abs(Mathf.DeltaAngle(f.Yaw, end == 0 ? 0 : 180)) > 40) return false;
            angle = Mathf.Atan2(f.Pos.y, away) * Mathf.Rad2Deg; return true;
        }

        GameObject papiRoot; readonly Renderer[,] papi = new Renderer[2, 4]; int papiShown = -1;

        /// Four real lamps beside each end of the runway.
        void PapiLights(bool on)
        {
            if (papiRoot != null) Destroy(papiRoot); papiRoot = null; papiShown = -1;
            if (!on || FieldTier < 1) return;
            papiRoot = new GameObject("Approach lights"); papiRoot.transform.SetParent(Town.transform, false);
            for (int e = 0; e < 2; e++)
                for (int i = 0; i < 4; i++)
                {
                    // Always on the pilot's left, reading white from the outside in.
                    float side = e == 0 ? -1 : 1, x = Town.FieldRunX + side * (RunHalf(FieldTier) + 5 + (3 - i) * 3.2f), z = Aim(e).z;
                    Shapes.Box(papiRoot.transform, new Vector3(x, 0.45f, z), new Vector3(1.1f, 0.5f, 0.9f), FM("#E8742A", 0.4f), "Lamp housing"); Shapes.Box(papiRoot.transform, new Vector3(x, 0.12f, z), new Vector3(0.14f, 0.24f, 0.5f), FM("#5A6068"), "Lamp foot");
                    papi[e, i] = Shapes.Ball(papiRoot.transform, new Vector3(x, 0.5f, z + (e == 0 ? -0.4f : 0.4f)), 0.85f, Shapes.Glow(Color.white), "Lamp").GetComponent<Renderer>();
                }
        }

        void PapiTick()
        {
            if (papiRoot == null) return;
            var eye = Rig.Cam.transform.position; int code = 0; var white = Shapes.Glow(new Color(1.8f, 1.8f, 1.7f)); var red = Shapes.Glow(new Color(2.0f, 0.12f, 0.08f));
            for (int e = 0; e < 2; e++) { float away = (Aim(e).z - eye.z) * (e == 0 ? 1 : -1); code = code * 5 + (away > 10 ? Whites(Mathf.Atan2(eye.y, away) * Mathf.Rad2Deg) : 4); }
            // From far off a lamp is still a bright dot, not a hundredth of a pixel.
            float size = Mathf.Clamp((eye - Aim(0)).magnitude * 0.0045f, 0.7f, 5);
            for (int e = 0; e < 2; e++) { float s = Mathf.Clamp((eye - Aim(e)).magnitude * 0.0036f, 0.7f, 3.4f); for (int i = 0; i < 4; i++) papi[e, i].transform.localScale = Vector3.one * s; }
            if (code == papiShown) return; papiShown = code;
            for (int e = 0; e < 2; e++) { int n = e == 0 ? code / 5 : code % 5; for (int i = 0; i < 4; i++) papi[e, i].sharedMaterial = i >= 4 - n ? white : red; }
        }
    }

    /// The throttle: slide anywhere on it. All the way down is idle, and on the ground that's the brakes too.
    public class ThrottleLever : MonoBehaviour, IPointerDownHandler, IDragHandler, IInitializePotentialDragHandler, IPointerUpHandler
    {
        System.Action<float> changed; RectTransform me, fill, handle; float value, grabbed, from; bool held;
        const float End = 46;

        public void Build(System.Action<float> on)
        {
            changed = on; me = (RectTransform)transform; var low = new Vector2(0.5f, 0);
            for (int i = 0; i <= 5; i++) foreach (int e in new[] { -1, 1 })
            {
                var t = Ui.Panel("Tick", me, new Color(1, 1, 1, 0.4f), false, 8); t.raycastTarget = false; Ui.Place(t.rectTransform, low, new Vector2(0.5f, 0.5f), new Vector2(e * 27, End + i * 0.2f * Travel), new Vector2(12, 4));
            }
            var f = Ui.Panel("Fill", me, Hud.Mint, true, 4); f.raycastTarget = false; fill = f.rectTransform; Ui.Place(fill, low, low, new Vector2(0, End - 12), new Vector2(24, 24));
            var h = Ui.Panel("Handle", me, Color.white, false, 1.6f); h.raycastTarget = false; Ui.Shadow(h, 0.35f, 5); handle = h.rectTransform; Ui.Place(handle, low, new Vector2(0.5f, 0.5f), new Vector2(0, End), new Vector2(132, 64));
            var line = Ui.Panel("Line", handle, Hud.Ink, false, 8); line.raycastTarget = false; Ui.Place(line.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(70, 8));
            Set(0);
        }

        float Travel => 400 - End * 2;

        public void Set(float v)
        {
            if (held || fill == null) return;
            value = v; Draw();
        }

        void Draw() { handle.anchoredPosition = new Vector2(0, End + value * Travel); fill.sizeDelta = new Vector2(24, 24 + value * Travel); }

        bool Where(PointerEventData e, out float v)
        {
            v = 0; if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(me, e.position, e.pressEventCamera, out var p)) return false;
            v = (p.y - me.rect.yMin - End) / Travel; return true;
        }

        public void OnInitializePotentialDrag(PointerEventData e) => e.useDragThreshold = false;
        /// Grab the handle and it moves with your thumb; touch the track and it goes there.
        public void OnPointerDown(PointerEventData e) { held = true; if (!Where(e, out float v)) return; grabbed = v; from = Mathf.Abs(v - value) < 0.13f ? value : v; Move(v); }
        public void OnDrag(PointerEventData e) { if (Where(e, out float v)) Move(v); }
        public void OnPointerUp(PointerEventData e) => held = false;
        void OnDisable() => held = false;

        void Move(float v)
        {
            value = Mathf.Clamp01(from + v - grabbed); if (value < 0.035f) value = 0; if (value > 0.975f) value = 1;
            Draw(); changed?.Invoke(value);
        }
    }
}
