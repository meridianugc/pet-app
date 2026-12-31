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
        /// The thumb has slid out past the rim: that's how you ask to run. Running is set by the game when you do.
        public bool Rim { get; private set; }
        /// The stick is pushed all the way to its edge, or beyond (up on the padlock too). On foot that's a run.
        public bool AllTheWay { get; private set; }
        /// Screenshot tours walk with a full push; one that wants the real thing (a full push runs) turns this on.
        public bool ShotRuns;
        public bool Running;
        /// Steering wheel mode: only left and right count, straight from the thumb's offset.
        public bool SteerOnly;
        /// True while a card (the big map) covers the screen: the stick lets go and ignores touches.
        public Func<bool> Covered;
        /// Slide the thumb up past the rim onto the padlock and hold it there a moment: let go and you
        /// keep running, straight ahead of the camera. Touch the stick again to take over.
        public bool Locked { get; private set; }
        public bool CanLock;
        public event Action<bool> LockChanged;
        public Vector2? ShotThumb;                // screenshot tour: a pretend thumb, in screen points
        public Vector2? ShotPush;                 // the same, as a push: (0, 1) is all the way up

        RectTransform ring, knob, zone;
        Image ringImage, knobImage, arrow, padlock, padFill, padIcon;
        bool armed; float lockHold, padShown;
        Vector2 home, center;
        float active;

        const float Dead = 0.08f, Full = 0.85f;
        const float LockSlide = 1.65f, LockTime = 0.35f;     // how far up (in stick radii) and how long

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
            Ui.OwnSheet(ringImage);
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
            // The padlock above the stick, shown while you push up. It fills as you hold on it.
            j.padlock = Ui.Panel("Run lock", j.ring, new Color(0.09f, 0.11f, 0.18f, 0), true);
            j.padlock.type = Image.Type.Simple; j.padlock.raycastTarget = false;
            Ui.Place(j.padlock.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(76, 76));
            j.padFill = new GameObject("Fill", typeof(RectTransform)).AddComponent<Image>();
            j.padFill.transform.SetParent(j.padlock.transform, false);
            j.padFill.sprite = Icons.Ring(0.12f); j.padFill.raycastTarget = false;
            j.padFill.type = Image.Type.Filled; j.padFill.fillMethod = Image.FillMethod.Radial360; j.padFill.fillOrigin = (int)Image.Origin360.Top; j.padFill.fillAmount = 0;
            Ui.Stretch(j.padFill.rectTransform, -4, -4, -4, -4);
            j.padIcon = new GameObject("Icon", typeof(RectTransform)).AddComponent<Image>();
            j.padIcon.transform.SetParent(j.padlock.transform, false);
            j.padIcon.sprite = Icons.Get("lock"); j.padIcon.raycastTarget = false;
            Ui.Place(j.padIcon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(42, 42));
            j.padlock.gameObject.SetActive(false);
            return j;
        }

        void OnDisable() { Finger = -99; Value = Vector2.zero; Rim = AllTheWay = false; Unlock(); }

        public void Unlock() => SetLock(false);

        void SetLock(bool on)
        {
            armed = false; lockHold = 0;
            if (Locked == on) return;
            Locked = on;
            LockChanged?.Invoke(on);
        }

        void Start() { drawn = ring.anchoredPosition; size0 = ring.sizeDelta; Lay(); }

        /// Your own place for it (Thumbs): moved, resized, or on the other side for left-handed.
        Vector2 drawn, size0; int seen; float laidWide;
        void Lay()
        {
            seen = Thumbs.Version; var parent = (RectTransform)ring.parent; laidWide = parent.rect.width; var spot = Thumbs.Of("stick"); bool right = Thumbs.LeftHanded;
            ring.sizeDelta = size0 * spot.Size; var middle = drawn + size0 / 2 + spot.Move; if (right) middle.x = laidWide - middle.x;
            home = center = middle - ring.sizeDelta / 2; ring.anchoredPosition = home;
            var off = new Vector2(right ? -spot.Move.x : spot.Move.x, spot.Move.y); zone.anchorMin = new Vector2(right ? 0.76f : 0, 0); zone.anchorMax = new Vector2(right ? 1 : 0.24f, 0.62f); zone.offsetMin = zone.offsetMax = off;
        }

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
            if (seen != Thumbs.Version || Mathf.Abs(((RectTransform)ring.parent).rect.width - laidWide) > 1) Lay();
            Vector2? point = null;
            bool released = false;
            if (Covered != null && Covered()) released = Finger != -99;
            else if (ShotPush != null)
            {
                var rest = new Vector2(Screen.width * 0.16f, Screen.height * 0.25f);
                if (Finger == -99) { Finger = -2; SetLock(false); Grab(rest); }
                point = rest + ShotPush.Value * (ring.rect.width * 0.42f * ring.lossyScale.x * 0.98f);
            }
            else if (ShotThumb != null)
            {
                if (Finger == -99) { Finger = -2; SetLock(false); Grab(ShotThumb.Value); }
                point = ShotThumb;
            }
            else if (Input.touchCount > 0)
            {
                for (int i = 0; i < Input.touchCount; i++)
                {
                    var t = Input.GetTouch(i);
                    if (Finger == -99 && t.phase == TouchPhase.Began && InZone(t.position)) { Finger = t.fingerId; SetLock(false); Grab(t.position); }
                    if (t.fingerId != Finger) continue;
                    if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) released = true;
                    else point = t.position;
                }
                if (Finger != -99 && point == null) released = true;
            }
            else if (Input.GetMouseButton(0))
            {
                if (Finger == -99 && Input.GetMouseButtonDown(0) && InZone(Input.mousePosition)) { Finger = -1; SetLock(false); Grab(Input.mousePosition); }
                if (Finger == -1) point = Input.mousePosition;
            }
            else if (Finger != -99) released = true;

            float dt = Time.unscaledDeltaTime;
            if (released || point == null)
            {
                if (released) { Finger = -99; if (armed) SetLock(true); armed = false; lockHold = 0; }
                Value = Locked ? Vector2.up : Vector2.zero;
                center = Ui.Ease(center, home, dt * 10);
                ring.anchoredPosition = center;
                knob.anchoredPosition = Ui.Ease(knob.anchoredPosition, Locked ? new Vector2(0, ring.rect.width * 0.42f) : Vector2.zero, dt * 22);
                Rim = AllTheWay = false;
                Visuals(Locked ? 1 : 0, dt);
                return;
            }
            ring.anchoredPosition = Vector2.Lerp(ring.anchoredPosition, center, dt * 30);
            Local(ring, point.Value, out var p);
            p -= ring.rect.center;
            float radius = ring.rect.width * 0.42f;
            // Pushed up, the stick stays put so the thumb can reach the padlock above it.
            bool up = CanLock && !SteerOnly && p.y > radius * 0.9f && p.y < radius * 6f && Mathf.Abs(p.x) < Mathf.Max(radius * 0.55f, p.y * 0.45f);
            bool onLock = up && p.y > radius * LockSlide;
            lockHold = onLock ? lockHold + dt : 0;
            if (onLock && !armed && lockHold >= LockTime) { armed = true; Life.Sfx("ui_click_002", 0.6f); }
            else if (!onLock) armed = false;       // slid back off it
            padShown = Mathf.MoveTowards(padShown, up ? 1 : 0, dt * 7);
            // Past the rim the stick follows the thumb, so turning back never feels stuck.
            if (!up && p.magnitude > radius * 1.35f)
            {
                var over = p - p.normalized * radius * 1.35f;
                center += over;
                p -= over;
            }
            var clamped = Vector2.ClampMagnitude(p, radius);
            knob.anchoredPosition = clamped;
            float push = clamped.magnitude / radius;
            Rim = !SteerOnly && p.magnitude > radius * (Rim ? 1.02f : 1.18f);
            AllTheWay = !SteerOnly && (ShotThumb == null || ShotRuns || Rim) && p.magnitude > radius * (AllTheWay ? 0.88f : 0.97f);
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
            bool run = SteerOnly ? amount >= RunPush : Running;
            var want = run ? Hud.Gold : Hud.Mint;
            knobImage.color = Ui.Ease(knobImage.color, want, dt * 12);
            knob.localScale = Vector3.one * Mathf.Lerp(1f, 1.12f, amount);
            if (Finger == -99) padShown = Mathf.MoveTowards(padShown, Locked ? 1 : 0, dt * 7);
            bool pad = padShown > 0.01f;
            if (padlock.gameObject.activeSelf != pad) padlock.gameObject.SetActive(pad);
            if (pad)
            {
                bool shut = Locked || armed;
                padlock.color = shut ? new Color(Hud.Gold.r, Hud.Gold.g, Hud.Gold.b, padShown) : new Color(0.09f, 0.11f, 0.18f, 0.8f * padShown);
                padIcon.color = shut ? new Color(Hud.Ink.r, Hud.Ink.g, Hud.Ink.b, padShown) : new Color(1, 1, 1, padShown);
                padFill.color = new Color(Hud.Gold.r, Hud.Gold.g, Hud.Gold.b, padShown);
                padFill.fillAmount = shut ? 1 : Mathf.Clamp01(lockHold / LockTime);
                padlock.rectTransform.localScale = Vector3.one * (shut ? 1.12f : 1);
            }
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
