using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketPet
{
    public partial class DriveHud
    {
        /// How quick the steering is, -1 calm to 1 quick. 0 is how the game comes.
        public static float SteerTune;

        static float Tuned(float calm, float normal, float quick) => SteerTune < 0 ? Mathf.Lerp(normal, calm, -SteerTune) : Mathf.Lerp(normal, quick, SteerTune);

        /// What the thumb asks for, bent to taste: calm gives finer control around the middle, quick gets there with less thumb.
        public static float Bend(float x)
        {
            if (x == 0) return 0;
            return Mathf.Sign(x) * Mathf.Min(1, Tuned(1, 1.15f, 1.8f) * Mathf.Pow(Mathf.Abs(x), Tuned(1.6f, 1, 1)));
        }

        /// How fast the front wheels follow the thumb, how hard the tires pull the car round, and how soon the body follows.
        /// 1 is how it was up to TestFlight 458, which was too slow to turn.
        public static float SteerPace => Tuned(0.8f, 1.6f, 2.4f);
        public static float SteerBite => Tuned(1, 1.2f, 1.45f);
        public static float SteerSnap => Tuned(1, 1.35f, 1.8f);

        SteerSlider steerCard;
        public RectTransform SteerCard => steerCard != null ? (RectTransform)steerCard.transform : null;
        /// The slider, up top while you drive on, so you feel each change as you make it. The check puts it away.
        public void ShowSteer(Action<float> set)
        {
            if (steerCard == null)
            {
                steerCard = SteerSlider.Build(placePill.parent, () => steerCard.gameObject.SetActive(false));
                Ui.Place((RectTransform)steerCard.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -90), SteerSlider.Size + new Vector2(96, 0));
            }
            steerCard.Set = set; steerCard.Show(SteerTune); steerCard.gameObject.SetActive(true);
        }
    }

    /// A bar you slide between calm and quick, with a little steering wheel that turns with your thumb on it.
    public class SteerSlider : MonoBehaviour, IPointerDownHandler, IDragHandler, IInitializePotentialDragHandler
    {
        public static readonly Vector2 Size = new Vector2(560, 104);
        public Action<float> Set;
        const float Long = 340;
        RectTransform bar, knob, wheel, fill; float value;

        public static SteerSlider Build(Transform parent, Action done)
        {
            var card = Hud.Card("Steering", parent, new Color(0.07f, 0.09f, 0.15f, 0.86f)); card.raycastTarget = true;
            var s = card.gameObject.AddComponent<SteerSlider>();
            var middle = new Vector2(0, 0.5f);
            s.wheel = Ui.Rect("Wheel", card.transform); Ui.Place(s.wheel, middle, new Vector2(0.5f, 0.5f), new Vector2(62, 0), new Vector2(72, 72));
            var rim = Ui.Panel("Rim", s.wheel, Color.white); rim.sprite = Icons.Get("wheel"); rim.type = Image.Type.Simple; rim.raycastTarget = false; Ui.Stretch(rim.rectTransform, -14, -14, -14, -14);

            var track = Ui.Panel("Bar", card.transform, new Color(1, 1, 1, 0.2f), false, 4f); track.raycastTarget = false; s.bar = track.rectTransform;
            Ui.Place(s.bar, middle, middle, new Vector2(148, 12), new Vector2(Long, 14));
            var f = Ui.Panel("Fill", s.bar, Hud.Mint, false, 4f); f.raycastTarget = false; s.fill = f.rectTransform;
            var tick = Ui.Panel("Middle", s.bar, new Color(1, 1, 1, 0.7f)); tick.sprite = null; tick.raycastTarget = false; Ui.Place(tick.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4, 30));
            var k = Ui.Panel("Knob", s.bar, Color.white, true); k.type = Image.Type.Simple; k.raycastTarget = false; Ui.Shadow(k, 0.3f, 3); s.knob = k.rectTransform;
            void Word(string text, float x) { var w = Ui.Label(text, card.transform, text, 20, new Color(1, 1, 1, 0.8f), true); w.raycastTarget = false; Ui.Place(w.rectTransform, middle, new Vector2(0.5f, 0.5f), new Vector2(148 + x, -32), new Vector2(110, 26)); }
            Word("Calm", 14); Word("Normal", Long / 2); Word("Quick", Long - 14);
            if (done != null) { Hud.RoundButton(card.transform, "check", Hud.Mint, Hud.Ink, 76, done, out var ok); ok.type = Image.Type.Simple; Ui.Place(ok.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-16, 0), new Vector2(76, 76)); }
            return s;
        }

        public void Show(float v)
        {
            value = v; float x = v * Long / 2; bool left = x < 0;
            Ui.Place(knob, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, 0), new Vector2(46, 46));
            Ui.Place(fill, new Vector2(0.5f, 0.5f), new Vector2(left ? 1 : 0, 0.5f), Vector2.zero, new Vector2(Mathf.Abs(x), 14));
        }

        public void OnInitializePotentialDrag(PointerEventData e) => e.useDragThreshold = false;
        public void OnPointerDown(PointerEventData e) => At(e);
        public void OnDrag(PointerEventData e) => At(e);
        void At(PointerEventData e)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(bar, e.position, null, out var p)) return;
            float v = Mathf.Clamp((p.x - bar.rect.center.x) / (Long / 2), -1, 1); if (Mathf.Abs(v) < 0.08f) v = 0;      // it catches in the middle
            if (v == 0 && value != 0) Life.Sfx("ui_click_002", 0.4f);
            Show(v); Set?.Invoke(v);
        }

        float turned;
        /// The little wheel does what the car's would.
        public void Turn(float steer) { if (Mathf.Abs(turned - steer) < 0.004f) return; turned = steer; wheel.localRotation = Quaternion.Euler(0, 0, -steer * 100); }
    }

    public partial class Life
    {
        bool steerDirty, steerTold;

        void TuneSteer(float v) { Save.steerTune = DriveHud.SteerTune = v; steerDirty = true; }

        void OpenSteer() { if (InCar) Dash.ShowSteer(TuneSteer); }

        void SteerTick()
        {
            if (steerDirty && !Input.GetMouseButton(0)) { steerDirty = false; if (!Shooting) Save.Write(); }
            var card = Dash.SteerCard;
            if (card != null && card.gameObject.activeInHierarchy) card.GetComponent<SteerSlider>().Turn(MyCar != null ? MyCar.SteerNow : 0);
            // Said once, on a calm stretch of road.
            if (steerTold || MyCar == null || MyCar.Speed < 8 || StripOn || SlideOn || GpOn || Save.wanted > 0 || Shooting) return;
            steerTold = true; if (Save.First("steer slider")) Toast("Cars turn quicker now. Hold the horn and pick Steering to set it your way.");
        }
    }
}
