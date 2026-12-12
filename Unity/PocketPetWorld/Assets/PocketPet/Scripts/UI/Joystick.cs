using System;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// A floating on-screen thumbstick. Put a thumb down anywhere in the lower-left
    /// corner and the stick jumps under it; slide to move. Value is the push on each
    /// axis: the direction is always exact (diagonals included) and its length runs
    /// 0..1 past a small dead zone, so a light push walks and a full push runs.
    /// Tracks its own finger, so another finger can turn the camera at the same time.
    public class Joystick : MonoBehaviour
    {
        public Vector2 Value { get; private set; }
        public float Push => Value.magnitude;
        public int Finger { get; private set; } = -99;
        /// True when a screen point is over some other button, so the stick shouldn't grab it.
        public Func<Vector2, bool> Blocked;
        /// Above this push your sim breaks into a run.
        public const float RunPush = 0.78f;
        /// Steering wheel mode: only left and right count, straight from the thumb's offset.
        public bool SteerOnly;

        RectTransform ring, knob, zone;
        Image ringImage, knobImage, arrow;
        Vector2 home, center;
        float active;

        const float Dead = 0.08f, Full = 0.85f;

        public static Joystick Build(RectTransform parent)
        {
            // The touch zone: the lower-left corner of the screen.
            var zoneRect = Ui.Rect("Stick zone", parent);
            zoneRect.anchorMin = new Vector2(0, 0); zoneRect.anchorMax = new Vector2(0.24f, 0.62f);
            zoneRect.offsetMin = zoneRect.offsetMax = Vector2.zero;

            var ringImage = Ui.Panel("Joystick", parent, new Color(1, 1, 1, 0.42f), true);
            Ui.Shadow(ringImage, 0.15f, 4);
            ringImage.type = Image.Type.Simple;
            ringImage.raycastTarget = false;
            var j = ringImage.gameObject.AddComponent<Joystick>();
            j.zone = zoneRect;
            j.ring = ringImage.rectTransform;
            j.ringImage = ringImage;
            Ui.Place(j.ring, new Vector2(0, 0), new Vector2(0, 0), new Vector2(26, 30), new Vector2(150, 150));
            var inner = Ui.Panel("Inner", j.ring, new Color(1, 1, 1, 0.18f), true);
            inner.type = Image.Type.Simple; inner.raycastTarget = false;
            Ui.Stretch(inner.rectTransform, 22, 22, 22, 22);
            // A little arrow on the rim that points where you're going.
            j.arrow = new GameObject("Arrow", typeof(RectTransform)).AddComponent<Image>();
            j.arrow.transform.SetParent(j.ring, false);
            j.arrow.sprite = Icons.Get("play1"); j.arrow.color = new Color(1, 1, 1, 0); j.arrow.raycastTarget = false;
            Ui.Place(j.arrow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30, 30));
            j.knobImage = Ui.Panel("Knob", j.ring, Shapes.Hex("#3DDC97"), true);
            j.knobImage.type = Image.Type.Simple; j.knobImage.raycastTarget = false;
            Ui.Shadow(j.knobImage, 0.25f, 3);
            j.knob = j.knobImage.rectTransform;
            Ui.Place(j.knob, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(70, 70));
            return j;
        }

        void Start() { home = ring.anchoredPosition; center = home; }

        bool Local(RectTransform r, Vector2 screen, out Vector2 local) => RectTransformUtility.ScreenPointToLocalPointInRectangle(r, screen, null, out local);

        bool InZone(Vector2 screen)
        {
            if (Blocked != null && Blocked(screen)) return false;
            if (Local(ring, screen, out var l) && l.magnitude < ring.rect.width * 0.75f) return true;
            return RectTransformUtility.RectangleContainsScreenPoint(zone, screen, null);
        }

        /// Moves the stick so its middle sits under the thumb (kept fully on screen).
        void Grab(Vector2 screen)
        {
            var parent = (RectTransform)ring.parent;
            if (!Local(parent, screen, out var p)) return;
            // anchoredPosition is the ring's lower-left corner (anchor and pivot at 0,0 of the parent).
            var size = ring.rect.size;
            var corner = p - parent.rect.min - size / 2;
            corner.x = Mathf.Max(corner.x, 8); corner.y = Mathf.Max(corner.y, 8);
            center = corner;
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
                    if (Finger == -99 && t.phase == TouchPhase.Began && InZone(t.position)) { Finger = t.fingerId; Grab(t.position); }
                    if (t.fingerId != Finger) continue;
                    if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) released = true;
                    else point = t.position;
                }
                if (Finger != -99 && point == null) released = true;
            }
            else if (Input.GetMouseButton(0))
            {
                if (Finger == -99 && Input.GetMouseButtonDown(0) && InZone(Input.mousePosition)) { Finger = -1; Grab(Input.mousePosition); }
                if (Finger == -1) point = Input.mousePosition;
            }
            else if (Finger != -99) released = true;

            float dt = Time.unscaledDeltaTime;
            if (released || point == null)
            {
                if (released) Finger = -99;
                Value = Vector2.zero;
                center = Vector2.Lerp(center, home, dt * 10);
                ring.anchoredPosition = center;
                knob.anchoredPosition = Vector2.Lerp(knob.anchoredPosition, Vector2.zero, dt * 22);
                Visuals(0, dt);
                return;
            }
            ring.anchoredPosition = Vector2.Lerp(ring.anchoredPosition, center, dt * 30);
            Local(ring, point.Value, out var p);
            p -= ring.rect.center;
            float radius = ring.rect.width * 0.42f;
            // Past the rim the stick follows the thumb, so turning back never feels stuck.
            if (p.magnitude > radius * 1.35f)
            {
                var over = p - p.normalized * radius * 1.35f;
                center += over;
                p -= over;
            }
            var clamped = Vector2.ClampMagnitude(p, radius);
            knob.anchoredPosition = clamped;
            float push = clamped.magnitude / radius;
            float amount = Mathf.Clamp01((push - Dead) / (Full - Dead));
            if (SteerOnly)
            {
                float x = clamped.x / radius;
                Value = new Vector2(Mathf.Abs(x) < 0.06f ? 0 : Mathf.Sign(x) * Mathf.Clamp01((Mathf.Abs(x) - 0.06f) / 0.88f), 0);
                amount = 0;
            }
            else Value = push < Dead ? Vector2.zero : clamped.normalized * amount;
            Visuals(amount, dt);
        }

        void Visuals(float amount, float dt)
        {
            active = Mathf.MoveTowards(active, Finger != -99 ? 1 : 0, dt * 6);
            ringImage.color = new Color(1, 1, 1, Mathf.Lerp(0.42f, 0.6f, active));
            bool run = amount >= RunPush;
            var want = run ? Hud.Gold : Hud.Mint;
            knobImage.color = Color.Lerp(knobImage.color, want, dt * 12);
            knob.localScale = Vector3.one * Mathf.Lerp(1f, 1.12f, amount);
            var c = arrow.color;
            c.a = Mathf.MoveTowards(c.a, amount > 0.05f ? 0.95f : 0, dt * 8);
            arrow.color = c;
            if (Value.sqrMagnitude > 0.0001f)
            {
                float ang = Mathf.Atan2(Value.y, Value.x) * Mathf.Rad2Deg;
                arrow.rectTransform.localRotation = Quaternion.Euler(0, 0, ang);
                arrow.rectTransform.anchoredPosition = Value.normalized * (ring.rect.width * 0.5f + 4);
            }
        }
    }
}
