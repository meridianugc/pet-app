using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// An on-screen thumbstick. Put a thumb down inside the ring and slide; Value is
    /// the push from -1..1 on each axis. Tracks its own finger so the other hand can
    /// turn the camera at the same time.
    public class Joystick : MonoBehaviour
    {
        public Vector2 Value { get; private set; }
        public int Finger { get; private set; } = -99;
        RectTransform ring, knob;
        Canvas canvas;

        public static Joystick Build(RectTransform parent)
        {
            var ringImage = Ui.Panel("Joystick", parent, new Color(1, 1, 1, 0.55f), true);
            Ui.Shadow(ringImage, 0.15f, 4);
            ringImage.type = Image.Type.Simple;
            var j = ringImage.gameObject.AddComponent<Joystick>();
            j.ring = ringImage.rectTransform;
            Ui.Place(j.ring, new Vector2(0, 0), new Vector2(0, 0), new Vector2(26, 30), new Vector2(150, 150));
            var knobImage = Ui.Panel("Knob", j.ring, Shapes.Hex("#3DDC97"), true);
            knobImage.type = Image.Type.Simple;
            j.knob = knobImage.rectTransform;
            Ui.Place(j.knob, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(64, 64));
            j.canvas = parent.GetComponentInParent<Canvas>();
            return j;
        }

        bool Inside(Vector2 screen)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(ring, screen, null, out var local)) return false;
            return local.magnitude < ring.rect.width * 0.75f;
        }

        void Update()
        {
            Vector2? point = null;
            bool released = false;
            if (Input.touchCount > 0)
            {
                for (int i = 0; i < Input.touchCount; i++)
                {
                    var t = Input.GetTouch(i);
                    if (Finger == -99 && t.phase == TouchPhase.Began && Inside(t.position)) Finger = t.fingerId;
                    if (t.fingerId != Finger) continue;
                    if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) released = true;
                    else point = t.position;
                }
                if (Finger != -99 && point == null) released = true;
            }
            else if (Input.GetMouseButton(0))
            {
                if (Finger == -99 && Input.GetMouseButtonDown(0) && Inside(Input.mousePosition)) Finger = -1;
                if (Finger == -1) point = Input.mousePosition;
            }
            else if (Finger != -99) released = true;

            if (released || point == null)
            {
                if (released) Finger = -99;
                Value = Vector2.zero;
                knob.anchoredPosition = Vector2.Lerp(knob.anchoredPosition, Vector2.zero, Time.deltaTime * 20);
                return;
            }
            RectTransformUtility.ScreenPointToLocalPointInRectangle(ring, point.Value, null, out var p);
            float radius = ring.rect.width * 0.4f;
            var clamped = Vector2.ClampMagnitude(p, radius);
            knob.anchoredPosition = clamped;
            // A small push already goes full speed in that direction: past a tiny dead zone,
            // speed ramps up quickly and the direction is always exact (diagonals included).
            float push = clamped.magnitude / radius;
            const float dead = 0.1f, full = 0.5f;
            Value = push < dead ? Vector2.zero : clamped.normalized * Mathf.Lerp(0.45f, 1f, Mathf.Clamp01((push - dead) / (full - dead)));
        }
    }
}
