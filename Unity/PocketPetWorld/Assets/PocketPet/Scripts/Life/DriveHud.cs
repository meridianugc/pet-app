using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// The dashboard while you drive: a steering stick, gas and brake pedals you hold,
    /// a speedometer dial, fuel gauge, horn, headlights, get-out button, a heading-up
    /// minimap of the town and a pill that names where you are.
    public partial class DriveHud : MonoBehaviour
    {
        public Joystick Wheel { get; private set; }
        public float Gas { get; private set; }
        public float Brake { get; private set; }
        public bool Drift { get; private set; }
        public bool Nitro { get; private set; }
        public float NitroFill = 1;
        Image nosImg, nosBar; RectTransform nos;
        Image nosLeft; bool nosLatched, nosWasHeld; int gasFinger = -1;
        public bool ShotDrift;                    // screenshot tour
        Image driftImg; RectTransform drift;
        public float Steer => Wheel != null ? Bend(Wheel.Value.x) : 0;
        public bool LightsOn;
        public float ShotGas = -1, ShotSteer;     // used by the screenshot tour
        public bool ShotBrake;     // the test driver's foot on the brake
        public event Action Honk, GetOut, LightsToggled, MapPressed, MapHeld, HornHeld, PhoneTapped, PhoneHeld, RadioTap, RadioHold;
        /// Buttons the steering thumb can reach: a touch on one never grabs the wheel.
        public readonly List<RectTransform> KeepOff = new List<RectTransform>();
        Image hornImg, phoneImg; public Image HornImage => hornImg; public Image PhoneImage => phoneImg; HudPress hornPress; public int HornFinger => hornPress.Finger;
        public void ToggleLights() { LightsOn = !LightsOn; LightsToggled?.Invoke(); }

        Hud hud;
        public Vector2? ShotPress;                // screenshot tour: a pretend finger, in screen points
        // Fingers that came down while a card covered the dashboard. They stay dead until lifted,
        // so a finger left over from the map can't land on a pedal when it closes.
        readonly HashSet<int> stale = new HashSet<int>();
        bool staleMouse;

        /// True while the big map (or any other card) is over the dashboard: the pedals and wheel are off.
        bool CoveredTick()
        {
            bool covered = hud.Covered;
            if (covered)
            {
                for (int i = 0; i < Input.touchCount; i++) stale.Add(Input.GetTouch(i).fingerId);
                staleMouse = true;
                gasFinger = -1;
                return true;
            }
            if (stale.Count > 0)
                stale.RemoveWhere(id =>
                {
                    for (int i = 0; i < Input.touchCount; i++) { var t = Input.GetTouch(i); if (t.fingerId == id) return t.phase == TouchPhase.Began; }
                    return true;
                });
            if (!Input.GetMouseButton(0) || Input.GetMouseButtonDown(0)) staleMouse = false;
            return false;
        }

        RectTransform root, gas, brake;
        Image gasImg, brakeImg, speedArc, fuelFill;
        Text speedText, gearText, fuelText, placeText, brakeLabel;
        public RectTransform PlacePill => placePill;
        /// The rear camera needs the room: the name of the street waits.
        public void PlaceAway(bool away) { float k = away ? 0 : 1; if (placeSheet == null) placeSheet = placePill.gameObject.AddComponent<CanvasGroup>(); if (placeSheet.alpha != k) { placeSheet.alpha = k; placeSheet.ignoreParentGroups = false; } }
        CanvasGroup placeSheet;
        RectTransform mapRotor, mapContent, placePill;
        Button action; Text actionText; Action actionPick;
        const float MapScale = 1.5f;

        static readonly Color Glass = Hud.Glass;

        public static DriveHud Build(Hud hud, Town town)
        {
            var r = Ui.Rect("Driving", hud.Safe);
            Ui.Stretch(r);
            var d = r.gameObject.AddComponent<DriveHud>();
            d.root = r;
            d.hud = hud;
            d.Lay(town);
            r.gameObject.SetActive(false);
            return d;
        }

        /// Racing an F1 car: the drift pedal becomes the battery boost, and the street things
        /// (horn, lights, door, fuel, town map, place name) make room for the race display.
        public bool Racing { get; private set; }
        readonly List<GameObject> street = new List<GameObject>();
        Text driftLabel;
        public void Formula(bool on)
        {
            if (Racing == on) return;
            Racing = on;
            if (on) ShowNitro(false);
            foreach (var g in street) if (g != null) g.SetActive(!on);
            driftLabel.text = on ? "BOOST" : "DRIFT";
            driftImg.transform.Find("Icon").GetComponent<Image>().sprite = Icons.Get(on ? "bolt" : "swap");
        }

        /// On two wheels the drift pedal lifts the front instead, and a small dial shows how far up it is.
        public void Bike(bool on, string lift = "WHEELIE")
        {
            if (!Racing) { driftLabel.text = on ? lift : "DRIFT"; driftImg.transform.Find("Icon").GetComponent<Image>().sprite = Icons.Get(on ? "up" : "swap"); }
            if (!on) Balance(0, 0, 0);
        }

        RectTransform tilt, tiltNeedle, tiltMark; Text tiltText;
        public void Balance(float up, float balance, float meters)
        {
            bool show = up > 4 && balance > 0;
            if (tilt == null)
            {
                if (!show) return;
                tilt = Ui.Rect("Balance", root); Ui.Place(tilt, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 126), new Vector2(220, 170));
                var back = Ui.Panel("Back", tilt, Glass, false, 1.4f); Ui.Stretch(back.rectTransform); back.raycastTarget = false;
                RectTransform Hand(string n, Color c, float from, float len, float wide)
                {
                    var pin = Ui.Rect(n, tilt); Ui.Place(pin, new Vector2(1, 0), new Vector2(0.5f, 0.5f), new Vector2(-58, 48), Vector2.zero);
                    var bar = Ui.Panel("Bar", pin, c, false, 1); bar.sprite = null; bar.raycastTarget = false;
                    Ui.Place(bar.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(1, 0.5f), new Vector2(-from, 0), new Vector2(len, wide));
                    return pin;
                }
                for (int a = 0; a <= 75; a += 15) Hand("Tick", new Color(1, 1, 1, a == 75 ? 0 : 0.35f), 92, 10, 3).localEulerAngles = new Vector3(0, 0, -a);
                Hand("Over", Hud.Coral, 88, 16, 5).localEulerAngles = new Vector3(0, 0, -Car.TooFar);
                tiltMark = Hand("Point", Hud.Mint, 86, 20, 14);
                tiltNeedle = Hand("Needle", Color.white, 0, 96, 6);
                tiltText = Ui.Label("Feet", tilt, "", 22, Hud.Gold, true, TextAnchor.LowerCenter); tiltText.raycastTarget = false;
                Ui.Place(tiltText.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 8), new Vector2(200, 30));
            }
            if (tilt.gameObject.activeSelf != show) tilt.gameObject.SetActive(show);
            if (!show) return;
            tiltMark.localEulerAngles = new Vector3(0, 0, -balance); tiltNeedle.localEulerAngles = new Vector3(0, 0, -up);
            int feet = Mathf.RoundToInt(meters * 3.28f / 5) * 5; string t = feet + " ft"; if (tiltText.text != t) tiltText.text = t;
        }

        // ---------- The radio ----------

        RectTransform radioFace, ticker; Image radioBadge; Text radioFreq, radioWords; readonly RectTransform[] radioBars = new RectTransform[5]; readonly float[] radioWave = new float[64];
        Station radioShown; bool radioLit; string radioSays; float radioRoll, radioBarAt;

        void LayRadio()
        {
            var face = Hud.Card("Radio", root, Glass); radioFace = face.rectTransform; street.Add(face.gameObject);
            Ui.Place(radioFace, new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(-40, 30), new Vector2(300, 86));
            face.gameObject.AddComponent<Canvas>(); face.gameObject.AddComponent<GraphicRaycaster>();      // it moves all the time: redraw only this
            face.raycastTarget = true;
            var press = face.gameObject.AddComponent<TapOrHold>(); press.Tap = () => RadioTap?.Invoke(); press.Hold = () => RadioHold?.Invoke();
            radioBadge = new GameObject("Badge", typeof(RectTransform)).AddComponent<Image>(); radioBadge.transform.SetParent(face.transform, false); radioBadge.raycastTarget = false;
            Ui.Place(radioBadge.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(8, 0), new Vector2(70, 70));
            radioFreq = Ui.Label("Freq", face.transform, "", 30, Color.white, true, TextAnchor.UpperLeft); radioFreq.raycastTarget = false;
            Ui.Place(radioFreq.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(88, -8), new Vector2(120, 38));
            for (int i = 0; i < radioBars.Length; i++)
            {
                var bar = Ui.Panel("Bar", face.transform, Color.white); bar.sprite = null; bar.raycastTarget = false; radioBars[i] = bar.rectTransform;
                Ui.Place(radioBars[i], new Vector2(1, 1), new Vector2(0.5f, 0), new Vector2(-74 + i * 13, -42), new Vector2(8, 4));
            }
            var slot = Ui.Rect("Slot", face.transform); Ui.Place(slot, new Vector2(0, 0), new Vector2(0, 0), new Vector2(88, 8), new Vector2(198, 28)); slot.gameObject.AddComponent<RectMask2D>();
            radioWords = Ui.Label("Words", slot, "", 19, Hud.Muted, true, TextAnchor.MiddleLeft); radioWords.raycastTarget = false; radioWords.horizontalOverflow = HorizontalWrapMode.Overflow;
            ticker = radioWords.rectTransform; Ui.Place(ticker, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(198, 28));
        }

        /// The radio's own little display: the station, bars that move with the music, and the DJ's words running by.
        public void Radio(Station s, bool show, AudioSource from, string says)
        {
            if (radioFace == null) return;
            bool on = show && !Racing; if (radioFace.gameObject.activeSelf != on) radioFace.gameObject.SetActive(on);
            if (!on) return;
            if (s != radioShown || !radioLit)
            {
                radioShown = s; radioLit = true; radioSays = null; radioBadge.sprite = s != null ? s.Badge : Icons.Get("play1"); radioBadge.color = s != null ? Color.white : new Color(1, 1, 1, 0.25f);
                radioFreq.text = s != null ? s.Freq : "OFF"; radioFreq.color = s != null ? s.Color : Hud.Muted;
                foreach (var b in radioBars) { b.gameObject.SetActive(s != null); b.GetComponent<Image>().color = s != null ? s.Color : Color.clear; }
            }
            string words = s == null ? "Tap to turn on" : says ?? s.Name + "  ·  " + s.Titles[s.Song];
            if (words != radioSays) { radioSays = words; radioWords.text = words; radioRoll = 0; }
            float over = Mathf.Max(0, radioWords.preferredWidth - 190);
            if (over > 0) { radioRoll += Time.unscaledDeltaTime * (says != null ? Mathf.Max(60, over / Mathf.Max(1, words.Length / 15f)) : 40); ticker.anchoredPosition = new Vector2(-Mathf.Clamp(radioRoll - 40, 0, over + (says != null ? 0 : 30)), 0); if (says == null && radioRoll > over + 140) radioRoll = 0; }
            else ticker.anchoredPosition = Vector2.zero;
            if (s == null || from == null || Time.unscaledTime < radioBarAt) return;
            radioBarAt = Time.unscaledTime + 0.07f; if (from.isPlaying) from.GetOutputData(radioWave, 0); else Array.Clear(radioWave, 0, radioWave.Length);
            for (int i = 0; i < radioBars.Length; i++)
            {
                float top = 0; for (int k = 0; k < 12; k++) top = Mathf.Max(top, Mathf.Abs(radioWave[i * 12 + k]));
                radioBars[i].sizeDelta = new Vector2(8, Mathf.Lerp(radioBars[i].sizeDelta.y, 4 + Mathf.Clamp01(top * 2.2f) * 26, 0.6f));
            }
        }

        public bool ShotNitro;
        public void StopNitro() => nosLatched = false;
        public void ShowNitro(bool on)
        {
            if (nos == null || nos.gameObject.activeSelf == on) return;
            nos.gameObject.SetActive(on);
            if (nosLeft != null) nosLeft.gameObject.SetActive(on);
            if (!on) nosLatched = false;
            // Horn, lights and Get out stand in their own column left of the pedals, so NOS and the minimap never cover them.
        }
        public void Show(bool on) { root.gameObject.SetActive(on); if (!on) { Gas = Brake = 0; nosLatched = false; } }

        void Lay(Town town)
        {
            // Steering on the left.
            Wheel = Joystick.Build(root);
            Wheel.SteerOnly = true;
            Wheel.Covered = () => hud.Covered;
            Wheel.Blocked = at => KeepOff.Exists(k => k != null && k.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(k, at, null));
            Ui.Place((RectTransform)Wheel.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(60, 50), new Vector2(230, 230));
            var steerCap = Ui.Label("Steer", Wheel.transform, "STEER", 18, new Color(0.1f, 0.12f, 0.2f, 0.55f), true);
            Ui.Place(steerCap.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(160, 24));

            // Pedals on the right.
            gasImg = Pedal("Gas", new Vector2(-30, 36), new Vector2(185, 350), Hud.Mint, "up", "GAS", out gas, out _);
            brakeImg = Pedal("Brake", new Vector2(-227, 36), new Vector2(194, 196), Hud.Coral, "pause", "BRAKE", out brake, out brakeLabel);
            driftImg = Pedal("Drift", new Vector2(-227, 244), new Vector2(194, 142), Hud.Gold, "swap", "DRIFT", out drift, out driftLabel);
            nosImg = Pedal("Nitro", new Vector2(-227, 398), new Vector2(194, 84), Shapes.Hex("#5AB8FF"), "up", "NOS", out nos, out _);
            nosBar = Ui.Panel("Fill", nos, Shapes.Hex("#5AB8FF"), false, 1f);
            nosBar.sprite = null;
            Ui.Place(nosBar.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(14, 8), new Vector2(166, 6));
            nos.gameObject.SetActive(false);
            // A second NOS button for the steering thumb, just above the wheel. A tap on either fires the whole
            // bottle (tap again to save the rest), and you can slide your gas thumb up onto NOS without letting go of the gas.
            Hud.RoundButton(root, "up", Shapes.Hex("#2F6FB8"), Color.white, 92, () => { nosLatched = !nosLatched && NitroFill > 0.03f; }, out nosLeft);
            Thumbs.Put(nosLeft.rectTransform, new Vector2(175, 346), new Vector2(92, 92), true, 1, "nos2");
            Hud.AddCaption(nosLeft.transform, "NOS");
            nosLeft.gameObject.SetActive(false);

            // Get out, and the horn: holding it shows everything else (lights, the map, the window). The phone keeps its spot.
            hornPress = Hud.PressButton(root, "horn", Glass, Color.white, 112, () => Honk?.Invoke(), () => HornHeld?.Invoke(), out hornImg);
            Thumbs.Put(hornImg.rectTransform, new Vector2(494, 132), new Vector2(112, 112), false, 1, "horn");
            Hud.RoundButton(root, "door", Glass, Color.white, 100, () => GetOut?.Invoke(), out var doorImg); doorImg.type = Image.Type.Simple;
            Thumbs.Put(doorImg.rectTransform, new Vector2(494, 318), new Vector2(100, 100), false, 1, "door");
            Hud.PressButton(root, "phone", Glass, Color.white, 104, () => PhoneTapped?.Invoke(), () => PhoneHeld?.Invoke(), out phoneImg);
            Thumbs.Put(phoneImg.rectTransform, new Vector2(66, 505), new Vector2(104, 104));
            Hud.AddCaption(hornImg.transform, "Horn"); Hud.AddCaption(doorImg.transform, "Get out"); Hud.AddCaption(phoneImg.transform, "Phone");
            nosLeft.type = Image.Type.Simple; KeepOff.Add(nosLeft.rectTransform);

            BuildPaddles(root);

            // Speedometer, bottom center.
            var dial = Hud.Card("Speedometer", root, Glass);
            dial.sprite = Ui.Circle; dial.type = Image.Type.Simple;
            Ui.Place(dial.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-400, 14), new Vector2(228, 228));   // left of center, so the car stays in view
            var track = Arc(dial.transform, new Color(1, 1, 1, 0.13f), 0.75f);
            speedArc = Arc(dial.transform, Hud.Mint, 0);
            for (int i = 0; i <= 8; i++)
            {
                var tick = Ui.Panel("Tick", dial.transform, new Color(1, 1, 1, i % 2 == 0 ? 0.55f : 0.25f));
                tick.sprite = null;
                var tr = tick.rectTransform;
                tr.anchorMin = tr.anchorMax = new Vector2(0.5f, 0.5f);
                tr.sizeDelta = new Vector2(3, i % 2 == 0 ? 14 : 8);
                float ang = 225 - i / 8f * 270;
                tr.localRotation = Quaternion.Euler(0, 0, ang - 90);
                tr.anchoredPosition = new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad)) * 82;
            }
            speedText = Ui.Label("Speed", dial.transform, "0", 70, Color.white, true);
            Ui.Place(speedText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 14), new Vector2(200, 90));
            var unit = Ui.Label("Unit", dial.transform, "MPH", 18, Hud.Muted, true);
            Ui.Place(unit.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -36), new Vector2(120, 24));
            var gearBg = Ui.Panel("Gear", dial.transform, new Color(1, 1, 1, 0.12f), false, 3f);
            Ui.Place(gearBg.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 26), new Vector2(54, 38));
            gearText = Ui.Label("Letter", gearBg.transform, "P", 24, Color.white, true);
            Ui.Stretch(gearText.rectTransform);

            dialRect = dial.rectTransform;
            perfText = Ui.Label("Smoothness", root, "", 22, Color.white, true, TextAnchor.UpperLeft);
            Ui.Place(perfText.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -96), new Vector2(640, 130));
            perfText.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.8f);
            perfText.gameObject.SetActive(false);

            // Fuel gauge beside it.
            var fuel = Hud.Card("Fuel", root, Glass);
            Ui.Place(fuel.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(-268, 30), new Vector2(210, 86));
            var pump = new GameObject("Icon", typeof(RectTransform)).AddComponent<Image>();
            pump.transform.SetParent(fuel.transform, false);
            pump.sprite = Icons.Get("fuel"); pump.raycastTarget = false;
            Ui.Place(pump.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(16, 0), new Vector2(40, 40));
            fuelText = Ui.Label("Percent", fuel.transform, "70%", 22, Color.white, true, TextAnchor.UpperLeft);
            Ui.Place(fuelText.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(66, -12), new Vector2(130, 30));
            var barBg = Ui.Panel("Bar", fuel.transform, new Color(1, 1, 1, 0.12f), false, 4f);
            Ui.Place(barBg.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(66, 18), new Vector2(124, 12));
            fuelFill = Ui.Panel("Fill", barBg.transform, Hud.Gold, false, 4f);
            fuelFill.rectTransform.anchorMin = Vector2.zero; fuelFill.rectTransform.anchorMax = Vector2.one;
            fuelFill.rectTransform.pivot = new Vector2(0, 0.5f);
            fuelFill.rectTransform.offsetMin = fuelFill.rectTransform.offsetMax = Vector2.zero;

            // The map, top left, with your health round its left side and armor round the right. It stays put when you
            // get out of the car, so it hangs on the screen itself and not on the dashboard.
            mapCorner = Ui.Rect("Map corner", hud.Safe);
            Ui.Place(mapCorner, new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, -12), new Vector2(208, 208));
            mapCorner.gameObject.AddComponent<Canvas>();      // it turns as you walk; the rest of the screen isn't laid out again with it
            mapCorner.gameObject.AddComponent<GraphicRaycaster>();
            Image Round(Color color, bool left)
            {
                var a = new GameObject("Ring", typeof(RectTransform)).AddComponent<Image>(); a.transform.SetParent(mapCorner, false);
                a.sprite = Icons.Ring(0.055f); a.color = color; a.raycastTarget = false; a.type = Image.Type.Filled;
                a.fillMethod = Image.FillMethod.Radial360; a.fillOrigin = (int)Image.Origin360.Bottom; a.fillClockwise = left; a.fillAmount = 0.49f;
                Ui.Stretch(a.rectTransform); return a;
            }
            Round(new Color(0.05f, 0.07f, 0.12f, 0.7f), true); Round(new Color(0.05f, 0.07f, 0.12f, 0.7f), false);
            healthArc = Round(Shapes.Hex("#3DDC97"), true); armorArc = Round(Shapes.Hex("#5AA9FF"), false);
            var frame = Ui.Panel("Minimap", mapCorner, Shapes.Hex("#6E9C66"), true);
            frame.type = Image.Type.Simple; mapFrame = frame;
            Ui.Place(frame.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(184, 184));
            frame.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var mapPress = frame.gameObject.AddComponent<HudPress>(); mapPress.Tap = () => MapPressed?.Invoke(); mapPress.Hold = () => MapHeld?.Invoke();
            mapRotor = Ui.Rect("Rotor", frame.transform);
            Ui.Place(mapRotor, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            mapContent = Ui.Rect("Content", mapRotor);
            Ui.Place(mapContent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            // Thousands of pieces, and only a few dozen are ever in the circle: each is made the first time you come near it
            // (CullMap). Making them all took over a second of every launch.
            mapStrips = Ui.Rect("Home", mapContent); Ui.Place(mapStrips, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var shapes = new List<(Rect area, Color color, int layer)>(town.Map);
            shapes.Sort((a, b) => a.layer.CompareTo(b.layer));
            foreach (var (area, color, layer) in shapes) mapBits.Add(new MapBit { Area = area, Color = color, Square = layer >= 2 });
            foreach (var (at, color, label) in town.Pins) mapBits.Add(new MapBit { Area = new Rect(at, Vector2.zero), Color = color, Pin = true });
            var ring = new GameObject("Ring", typeof(RectTransform)).AddComponent<Image>();
            ring.transform.SetParent(mapCorner, false);
            ring.sprite = Icons.Ring(0.03f); ring.color = new Color(1, 1, 1, 0.75f); ring.raycastTarget = false;
            Ui.Place(ring.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(184, 184));
            var me = new GameObject("You", typeof(RectTransform)).AddComponent<Image>();
            me.transform.SetParent(frame.transform, false);
            me.sprite = Icons.Get("play1"); me.color = Color.white; me.raycastTarget = false;
            Ui.Place(me.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(34, 34));
            me.rectTransform.localRotation = Quaternion.Euler(0, 0, 90); meArrow = me.rectTransform;
            var meShadow = me.gameObject.AddComponent<Shadow>(); meShadow.effectColor = new Color(0, 0, 0, 0.5f); meShadow.effectDistance = new Vector2(0, -2);
            var north = Ui.Label("N", ring.transform, "N", 18, Color.white, true);
            Ui.Place(north.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -2), new Vector2(30, 30));
            northLabel = north.rectTransform;
            // A goal on the map (a ride pickup or drop-off), with an arrow on the rim when it's far.
            targetDot = Ui.Panel("Goal", mapContent, Hud.Gold, true);
            targetDot.type = Image.Type.Simple; targetDot.raycastTarget = false;
            Ui.Place(targetDot.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(24, 24));
            var goalRim = Ui.Panel("Rim", targetDot.transform, Color.white, true);
            goalRim.type = Image.Type.Simple; goalRim.raycastTarget = false;
            Ui.Stretch(goalRim.rectTransform, -4, -4, -4, -4);
            goalRim.transform.SetAsFirstSibling();
            targetDot.gameObject.SetActive(false);
            // Your own waypoint, picked on the big map.
            wayDot = new GameObject("Waypoint", typeof(RectTransform)).AddComponent<Image>();
            wayDot.transform.SetParent(mapContent, false);
            wayDot.sprite = Icons.Get("pin"); wayDot.color = WayColor; wayDot.raycastTarget = false;
            Ui.Place(wayDot.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30, 30));
            wayDot.rectTransform.pivot = new Vector2(0.5f, 0.25f);
            wayDot.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.5f);
            wayDot.gameObject.SetActive(false);
            targetArrow = new GameObject("Goal arrow", typeof(RectTransform)).AddComponent<Image>();
            targetArrow.transform.SetParent(ring.transform, false);
            targetArrow.sprite = Icons.Get("play1"); targetArrow.raycastTarget = false;
            Ui.Place(targetArrow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(34, 34));
            targetArrow.gameObject.SetActive(false);

            ShowMap(false);

            // Where you are, top center.
            var pill = Hud.Card("Place", root, Glass);
            placePill = pill.rectTransform;
            Ui.Place(placePill, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -22), new Vector2(330, 58));
            var pin = Ui.Panel("Dot", pill.transform, Hud.Mint, true);
            Ui.Place(pin.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(20, 0), new Vector2(16, 16));
            placeText = Ui.Label("Name", pill.transform, "Maple Lane", 26, Color.white, true);
            Ui.Stretch(placeText.rectTransform, 40, 18, 4, 4);

            LayRadio(); KeepOff.Add(radioFace);
            foreach (var c in new Component[] { hornImg, phoneImg, doorImg, fuel, pill }) street.Add(c.gameObject);

            // A context action (fill up, call a tow...).
            action = Hud.Pill(root, "Fill up", Hud.Mint, Hud.Ink, 28, () => actionPick?.Invoke());
            Ui.Place((RectTransform)action.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-40, 268), new Vector2(380, 76));
            Ui.Shadow((Graphic)action.targetGraphic, 0.3f, 6);
            actionText = action.GetComponentInChildren<Text>();
            action.gameObject.SetActive(false);
        }

        /// Everything drawn on the minimap and where it is, so only what's near the car is switched on.
        class MapBit { public GameObject Go; public Rect Area; public Color Color; public bool Square, Pin; }
        readonly List<MapBit> mapBits = new List<MapBit>(); readonly List<int> mapMade = new List<int>(); RectTransform mapStrips;

        /// Piece number i, laid in between the ones already there so they still cover each other in the same order.
        GameObject MakeBit(int i)
        {
            var b = mapBits[i]; Image img;
            if (b.Pin)
            {
                img = Ui.Panel("Pin", mapStrips, Color.white, true); img.type = Image.Type.Simple;
                Ui.Place(img.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), b.Area.position * MapScale, new Vector2(19, 19));
                var rim = Ui.Panel("Fill", img.transform, b.Color, true); rim.type = Image.Type.Simple; Ui.Stretch(rim.rectTransform, 3, 3, 3, 3); rim.raycastTarget = false;
            }
            else
            {
                img = Ui.Panel("Shape", mapStrips, b.Color, false, 6f); if (b.Square) img.sprite = null;
                Ui.Place(img.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), b.Area.center * MapScale, b.Area.size * MapScale);
            }
            img.raycastTarget = false; int at = ~mapMade.BinarySearch(i); mapMade.Insert(at, i); img.transform.SetSiblingIndex(at);
            return b.Go = img.gameObject;
        }
        Vector2 mapCulledAt = new Vector2(99999, 0);

        // Abroad the minimap shows the country instead: its own strips and pins, laid under the waypoint.
        Abroad.Land mapLand; int mapLandWays;
        readonly List<MapArt> landArt = new List<MapArt>();
        readonly List<(GameObject go, Vector2 at)> landPins = new List<(GameObject, Vector2)>();

        /// The pins to show in a country: where, what color, and is it yours. Set by Life.
        public Func<Abroad.Land, List<(Vector2 at, Color color, bool mine)>> PinsAbroad;

        /// Puts a country's map on the minimap (or, with null, home's back).
        void ShowLand(Abroad.Land l)
        {
            if (l == mapLand && (l == null || l.Ways.Count == mapLandWays)) return;
            mapLand = l; mapLandWays = l == null ? 0 : l.Ways.Count; mapCulledAt = new Vector2(99999, 0);
            foreach (var a in landArt) if (a != null) Destroy(a.gameObject);
            foreach (var p in landPins) if (p.go != null) Destroy(p.go);
            landArt.Clear(); landPins.Clear();
            if (l == null) return;
            // Everything is drawn around the country's middle, so far from home the numbers stay small.
            landArt.AddRange(MapArt.Lay(l, mapContent, l.Origin, MapScale));
            for (int i = 0; i < landArt.Count; i++) { landArt[i].rectTransform.anchoredPosition = l.Origin * MapScale; landArt[i].transform.SetSiblingIndex(i); }
            int under = landArt.Count;
            if (PinsAbroad != null)
                foreach (var (at, color, mine) in PinsAbroad(l))
                {
                    var dot = Ui.Panel("Pin", mapContent, Color.white, true); dot.type = Image.Type.Simple; dot.raycastTarget = false;
                    float size = mine ? 25 : 17; Ui.Place(dot.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), at * MapScale, new Vector2(size, size));
                    var rim = Ui.Panel("Fill", dot.transform, color, true); rim.type = Image.Type.Simple; rim.raycastTarget = false; Ui.Stretch(rim.rectTransform, 3, 3, 3, 3);
                    dot.transform.SetSiblingIndex(under++); dot.gameObject.SetActive(false); landPins.Add((dot.gameObject, at));
                }
        }

        /// Bought or sold something abroad: draw its pins again next time.
        public void PinsChanged() { if (mapLand != null) mapLandWays = -1; }

        void CullMap(Vector2 at)
        {
            ShowLand(Abroad.Here != null && Abroad.Here.Built && Abroad.Here.Area.Contains(at) ? Abroad.Here : null);
            if ((at - mapCulledAt).sqrMagnitude < 15 * 15) return;
            mapCulledAt = at;
            const float r = 92 / MapScale + 30;     // the circle, and room to drive before the next look
            foreach (var a in landArt) a.Near(at, r);
            foreach (var (go, p) in landPins) { bool on = (p - at).sqrMagnitude < r * r; if (go.activeSelf != on) go.SetActive(on); }
            for (int i = 0; i < mapBits.Count; i++)
            {
                var b = mapBits[i]; var area = b.Area; bool on = area.xMin < at.x + r && area.xMax > at.x - r && area.yMin < at.y + r && area.yMax > at.y - r;
                if (b.Go == null) { if (on) MakeBit(i); } else if (b.Go.activeSelf != on) b.Go.SetActive(on);
            }
        }

        // Hold the speedometer for two seconds to show or hide how smoothly the game is running.
        RectTransform dialRect; Text perfText; float perfHold;

        public void ShowPerf(bool on) => perfText.gameObject.SetActive(on);

        void PerfTick()
        {
            if (Held(dialRect)) { if (perfHold >= 0) perfHold += Time.unscaledDeltaTime; if (perfHold > 2) { perfHold = -1; perfText.gameObject.SetActive(!perfText.gameObject.activeSelf); } }
            else perfHold = 0;
            if (perfText.gameObject.activeSelf) { var t = DriveLog.Summary; if (perfText.text != t) perfText.text = t; }
        }

        RectTransform northLabel;
        Image targetDot, targetArrow, wayDot;
        Vector3? target, waypoint;
        public static readonly Color WayColor = Shapes.Hex("#4FA3FF");

        /// Shows (or with null hides) your own waypoint on the minimap.
        public void SetWaypoint(Vector3? at)
        {
            waypoint = at;
            wayDot.gameObject.SetActive(at != null);
            if (at != null) wayDot.rectTransform.anchoredPosition = new Vector2(at.Value.x, at.Value.z) * MapScale;
        }

        public void SetTarget(Vector3? at, Color color)
        {
            target = at;
            targetDot.gameObject.SetActive(at != null);
            if (at == null) { targetArrow.gameObject.SetActive(false); return; }
            targetDot.color = color; targetArrow.color = color;
            targetDot.rectTransform.anchoredPosition = new Vector2(at.Value.x, at.Value.z) * MapScale;
        }

        Image Arc(Transform parent, Color color, float amount)
        {
            var img = new GameObject("Arc", typeof(RectTransform)).AddComponent<Image>();
            img.transform.SetParent(parent, false);
            img.sprite = Icons.Ring(0.09f);
            img.color = color;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Radial360;
            img.fillOrigin = (int)Image.Origin360.Bottom;
            img.fillClockwise = true;
            img.fillAmount = amount;
            img.raycastTarget = false;
            Ui.Stretch(img.rectTransform, 16, 16, 16, 16);
            img.rectTransform.localRotation = Quaternion.Euler(0, 0, -45);
            return img;
        }

        Image Pedal(string name, Vector2 pos, Vector2 size, Color accent, string icon, string caption, out RectTransform rect, out Text label)
        {
            var img = Hud.Card(name, root, Glass);
            img.pixelsPerUnitMultiplier = 2.2f;
            rect = img.rectTransform;
            // Given by the bottom right corner, kept by the middle.
            Thumbs.Put(rect, new Vector2(size.x / 2 - pos.x, size.y / 2 + pos.y), size, false, 1, name == "Nitro" ? "nos" : name.ToLowerInvariant());
            var stripe = Ui.Panel("Accent", img.transform, accent, false, 4f);
            Ui.Place(stripe.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -12), new Vector2(size.x - 40, 8));
            var ic = new GameObject("Icon", typeof(RectTransform)).AddComponent<Image>();
            ic.transform.SetParent(img.transform, false);
            ic.sprite = Icons.Get(icon); ic.color = accent; ic.raycastTarget = false;
            Ui.Place(ic.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 8), new Vector2(54, 54));
            label = Ui.Label("Caption", img.transform, caption, 20, Color.white, true);
            Ui.Place(label.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(size.x, 26));
            for (int i = 0; i < 3; i++)
            {
                var groove = Ui.Panel("Groove", img.transform, new Color(1, 1, 1, 0.06f), false, 4f);
                Ui.Place(groove.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 48 + i * 10), new Vector2(size.x - 50, 4));
            }
            return img;
        }

        /// Shows a button above the dial, or hides it with null.
        public void SetAction(string text, Action pick)
        {
            actionPick = pick;
            action.gameObject.SetActive(text != null);
            if (text != null && actionText.text != text) actionText.text = text;
        }

        /// The finger that pressed GAS keeps the gas on while it stays down, even if it slides up onto NOS.
        /// Slid across onto BRAKE it lets go of the gas, and picks it up again on the way back.
        bool GasFingerDown()
        {
            bool found = false, braking = false;
            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i);
                if (t.phase == TouchPhase.Began && RectTransformUtility.RectangleContainsScreenPoint(gas, t.position, null)) gasFinger = t.fingerId;
                if (t.fingerId != gasFinger || t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) continue;
                found = true; braking = RectTransformUtility.RectangleContainsScreenPoint(brake, t.position, null);
            }
            if (!found) gasFinger = -1;
            return found && !braking;
        }

        bool Held(RectTransform r)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i);
                if (t.fingerId == Wheel.Finger || stale.Contains(t.fingerId)) continue;
                if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) continue;
                if (RectTransformUtility.RectangleContainsScreenPoint(r, t.position, null)) return true;
            }
            if (ShotPress != null && RectTransformUtility.RectangleContainsScreenPoint(r, ShotPress.Value, null)) return true;
            if (Input.touchCount == 0 && !staleMouse && Input.GetMouseButton(0) && RectTransformUtility.RectangleContainsScreenPoint(r, Input.mousePosition, null)) return true;
            return false;
        }

        void Update()
        {
            using var part = FrameParts.In("driving screen");
            if (CoveredTick())
            {
                Gas = Brake = 0; Drift = Nitro = false; nosWasHeld = false; perfHold = 0;
                Press(gasImg, false); Press(brakeImg, false); Press(driftImg, false); Press(nosImg, false);
                return;
            }
            bool g = Held(gas) || GasFingerDown(), b = Held(brake);
            if (ShotGas >= 0) { g = ShotGas > 0.5f; b = ShotBrake; }
            Gas = Mathf.MoveTowards(Gas, g ? 1 : 0, Time.unscaledDeltaTime * 5);
            Brake = b ? 1 : 0;
            Press(gasImg, g);
            Press(brakeImg, b);
            Drift = Held(drift) || ShotDrift;
            Press(driftImg, Drift);
            bool nh = nos.gameObject.activeSelf && Held(nos);
            if (nh && !nosWasHeld) nosLatched = !nosLatched && NitroFill > 0.03f;   // a tap fires the whole bottle
            nosWasHeld = nh;
            if (NitroFill <= 0.01f) nosLatched = false;
            Nitro = nos.gameObject.activeSelf && (nh || nosLatched || ShotNitro);
            Press(nosImg, Nitro);
            if (nosLeft != null) nosLeft.color = Nitro ? Shapes.Hex("#5AB8FF") : Shapes.Hex("#2F6FB8");
            nosBar.rectTransform.sizeDelta = new Vector2(166 * Mathf.Clamp01(NitroFill), 6);
            PerfTick();
        }

        static void Press(Image img, bool down)
        {
            var target = Vector3.one * (Thumbs.SizeOf(img) * (down ? 0.94f : 1));
            img.rectTransform.localScale = Vector3.Lerp(img.rectTransform.localScale, target, Time.unscaledDeltaTime * 20);
            img.color = Color.Lerp(img.color, down ? new Color(0.2f, 0.24f, 0.34f, 0.92f) : Glass, Time.unscaledDeltaTime * 20);
        }

        string lastPlace;

        // ---------- The map in the corner ----------

        RectTransform mapCorner, meArrow; Image healthArc, armorArc;
        float mapZoom = 1, mapTurn = -999, meTurn = -999; Vector2 mapPut = new Vector2(1e6f, 0); float hpShown = -1, armorShown = -1;
        public bool Showing => root.gameObject.activeSelf;
        public bool MapShown => mapCorner.gameObject.activeSelf;
        public void ShowMap(bool on) { if (mapCorner.gameObject.activeSelf != on) mapCorner.gameObject.SetActive(on); }

        public void Health(float hp, float armor)
        {
            hp = Mathf.Round(Mathf.Clamp01(hp) * 100) / 100; armor = Mathf.Round(Mathf.Clamp01(armor) * 100) / 100;
            if (hp != hpShown) { hpShown = hp; healthArc.fillAmount = 0.49f * hp; healthArc.color = hp < 0.3f ? Hud.Coral : Shapes.Hex("#3DDC97"); }
            if (armor != armorShown) { armorShown = armor; armorArc.fillAmount = 0.49f * armor; }
        }

        /// The map around a spot, turned so `heading` is up; the arrow points the way you face. Nothing is touched while you stand still.
        public void MapAt(Vector3 at, float heading, float facing, float zoom = 1)
        {
            var p = new Vector2(at.x, at.z);
            bool moved = (p - mapPut).sqrMagnitude > 0.01f, turned = Mathf.Abs(Mathf.DeltaAngle(heading, mapTurn)) > 0.4f, scaled = zoom != mapZoom;
            if (moved) { mapPut = p; CullMap(p); mapContent.anchoredPosition = -p * MapScale; }
            if (scaled) { mapZoom = zoom; mapRotor.localScale = Vector3.one * zoom; }
            if (turned)
            {
                mapTurn = heading;
                mapRotor.localRotation = Quaternion.Euler(0, 0, heading);
                var n = Quaternion.Euler(0, 0, heading) * Vector3.up * 84;
                northLabel.anchoredPosition = new Vector2(n.x, n.y - 92);
                northLabel.anchorMin = northLabel.anchorMax = new Vector2(0.5f, 1);
                wayDot.rectTransform.localRotation = Quaternion.Euler(0, 0, -heading);   // pin stays upright as the map turns
            }
            float face = Mathf.DeltaAngle(facing, heading);
            if (Mathf.Abs(Mathf.DeltaAngle(face, meTurn)) > 0.4f) { meTurn = face; meArrow.localRotation = Quaternion.Euler(0, 0, 90 + face); }
            var goal = target ?? waypoint;
            if (goal == null) { if (targetArrow.gameObject.activeSelf) targetArrow.gameObject.SetActive(false); return; }
            if (target != null) targetDot.rectTransform.localScale = Vector3.one * (1 + Mathf.Sin(Time.unscaledTime * 5) * 0.15f);
            targetArrow.color = target != null ? targetDot.color : WayColor;
            var rel = (Vector2)(Quaternion.Euler(0, 0, heading) * (new Vector2(goal.Value.x - at.x, goal.Value.z - at.z) * MapScale * zoom));
            bool far = rel.magnitude > 88;
            if (targetArrow.gameObject.activeSelf != far) targetArrow.gameObject.SetActive(far);
            if (!far) return;
            var dir = rel.normalized;
            var spot = dir * 78;
            if ((targetArrow.rectTransform.anchoredPosition - spot).sqrMagnitude < 0.2f) return;
            targetArrow.rectTransform.anchoredPosition = spot;
            targetArrow.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        }

        /// Updates the dial, fuel, map and place pill from the car.
        public void Refresh(Car car, string place, Vector3 mapAt, float heading)
        {
            float mph = car.Kmh / 1.609f;
            speedText.text = Mathf.RoundToInt(mph).ToString();
            float t = Mathf.Clamp01(Mathf.Abs(car.Speed) / (Racing ? 92f : Mathf.Max(33f, car.Spec.TopSpeed * 0.9f)));
            speedArc.fillAmount = Mathf.Lerp(speedArc.fillAmount, 0.75f * t, Time.unscaledDeltaTime * 10);
            speedArc.color = Color.Lerp(Hud.Mint, Hud.Coral, Mathf.InverseLerp(0.55f, 1f, t));
            gearText.text = Racing ? (car.Speed < 1 ? "N" : Mathf.Clamp(1 + (int)(Mathf.Pow(car.Speed / 92f, 1.25f) * 8), 1, 8).ToString()) : car.Reverse ? "R" : Mathf.Abs(car.Speed) < 0.2f && Gas < 0.05f ? "P" : car.Shifting && car.Gears > 1 ? (Car.Paddles ? "" : "D") + car.Gear : "D";
            ShowPaddles(car);
            brakeLabel.text = car.Reverse ? "REVERSE" : "BRAKE";
            fuelText.text = Mathf.CeilToInt(car.Fuel) + "%";
            fuelText.color = car.Fuel < 15 ? Hud.Coral : Color.white;
            fuelFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp(car.Fuel / 100f, 0.06f, 1), 1);
            fuelFill.color = car.Fuel < 15 ? Hud.Coral : Hud.Gold;
            DriveLog.Place = place;
            MapAt(mapAt, heading, heading);
            if (place != lastPlace)
            {
                lastPlace = place;
                placeText.text = place;
                placePill.localScale = Vector3.one * 1.12f;
            }
            placePill.localScale = Vector3.Lerp(placePill.localScale, Vector3.one, Time.unscaledDeltaTime * 6);
        }
    }
}
