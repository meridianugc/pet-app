using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PocketPet
{
    /// One button, two answers: a tap, or a press held for a moment.
    public class TapOrHold : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public Action Tap, Hold; public float After = 0.35f;
        float since = -1;
        public void OnPointerDown(PointerEventData e) { since = Time.unscaledTime; transform.localScale = Vector3.one * 0.95f; }
        public void OnPointerUp(PointerEventData e) { if (since >= 0) Tap?.Invoke(); Release(); }
        public void OnPointerExit(PointerEventData e) => Release();
        void OnDisable() => Release();
        void Release() { since = -1; transform.localScale = Vector3.one; }
        void Update() { if (since >= 0 && Time.unscaledTime - since > After) { Release(); Hold?.Invoke(); } }
    }
}
