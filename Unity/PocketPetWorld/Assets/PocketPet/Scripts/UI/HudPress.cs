using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PocketPet
{
    /// A button with two jobs: a tap does the obvious thing, holding it shows more (usually a dial).
    /// A short press still counts when the thumb slides a little, because people press while running.
    public class HudPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public const float HoldFor = 0.32f;

        public Action Tap, Hold;
        /// The finger holding it down (-1 is the mouse), so a dial can take the press over and be slid on.
        public int Finger { get; private set; } = -99;

        /// How big it is when nobody touches it.
        public float Rest { get => rest; set { rest = value; if (!down) transform.localScale = new Vector3(value, value, 1); } }
        float rest = 1;

        float heldFor; bool down, held;

        public void OnPointerDown(PointerEventData e)
        {
            if (down) return;
            down = true; held = false; heldFor = 0; Finger = e.pointerId;
            transform.localScale = new Vector3(rest * 0.93f, rest * 0.93f, 1);
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (!down || e.pointerId != Finger) return;
            bool tap = !held;
            Let();
            if (!tap) return;
            Life.Sfx("ui_click_002", 0.5f);
            Tap?.Invoke();
        }

        void Update()
        {
            if (!down || held || Hold == null) return;
            heldFor += Mathf.Min(Time.unscaledDeltaTime, 0.08f);      // one slow frame never turns a tap into a hold
            if (heldFor < HoldFor) return;
            held = true;
            Life.Sfx("ui_click_002", 0.35f);
            Hold();
        }

        void Let() { down = false; transform.localScale = new Vector3(rest, rest, 1); }
        void OnDisable() { Let(); held = false; }
    }
}
