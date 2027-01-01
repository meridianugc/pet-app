using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketPet
{
    /// A thumb for the test tours: it presses what is really on top at that spot of the screen, so a button with something
    /// lying over it can't pass.
    public partial class Life
    {
        internal static bool ThumbWatch; float thumbAt; readonly HashSet<string> thumbSaid = new HashSet<string>(); readonly Dictionary<string, float> thumbOnce = new Dictionary<string, float>(); readonly List<RaycastResult> thumbHits = new List<RaycastResult>();

        static Vector2 ThumbSpot(RectTransform r) => RectTransformUtility.WorldToScreenPoint(null, r.TransformPoint(r.rect.center));
        /// What a finger would touch in the middle of this button, or null when it's the button itself.
        string ThumbBlocked(Image b)
        {
            var es = EventSystem.current; if (es == null) return "no touch at all"; if (!b.gameObject.activeInHierarchy) return "nothing: it isn't shown"; var spot = ThumbSpot(b.rectTransform); if (spot.x < 0 || spot.y < 0 || spot.x > Screen.width || spot.y > Screen.height) return "the edge of the screen";
            thumbHits.Clear(); es.RaycastAll(new PointerEventData(es) { position = spot }, thumbHits); if (thumbHits.Count == 0) return "nothing under the finger"; var top = thumbHits[0].gameObject.transform; return top == b.transform || top.IsChildOf(b.transform) ? null : top.name + " in " + (top.parent != null ? top.parent.name : "-");
        }
        /// Press it as a finger does. Says so in the log (an error, so the tour fails) when something is in the way.
        bool Thumb(Image b, string what)
        {
            var bad = ThumbBlocked(b); if (bad != null) { if (thumbSaid.Add("press " + what)) Debug.LogError("No thumb can press \"" + what + "\": the finger lands on " + bad); return false; }
            var e = new PointerEventData(EventSystem.current) { position = ThumbSpot(b.rectTransform), pointerId = 0, button = PointerEventData.InputButton.Left }; ExecuteEvents.Execute(b.gameObject, e, ExecuteEvents.pointerDownHandler); ExecuteEvents.Execute(b.gameObject, e, ExecuteEvents.pointerUpHandler); ExecuteEvents.Execute(b.gameObject, e, ExecuteEvents.pointerClickHandler); return true;
        }
        /// The story's one button, pressed through the screen.
        bool ThumbWork() { if (Hud.Busy) return false; if (!mineImg.gameObject.activeInHierarchy) return false; return Thumb(mineImg, workWord + ", " + (chipText != null ? chipText.text : "")); }

        /// While a story tour runs: every button that shows has to be free to press.
        void ThumbTick()
        {
            if (!ThumbWatch || Time.unscaledTime < thumbAt || Hud.Busy || Hud.Covered || curtain != null && curtain.gameObject.activeInHierarchy && curtain.color.a > 0.05f) { thumbOnce.Clear(); return; } thumbAt = Time.unscaledTime + 0.5f; if (!(InMine || workOn || StoryOn || WingsOn || suitOn)) return;
            foreach (var b in Hud.Safe.GetComponentsInChildren<Selectable>(false))
            {
                var img = b.targetGraphic as Image; if (img == null || !img.raycastTarget || !b.IsInteractable()) continue; var bad = ThumbBlocked(img); if (bad == null || bad.StartsWith("Notification")) { thumbOnce.Remove(img.name); continue; }
                // Something passing by is all right. Something that stays there is not.
                if (!thumbOnce.TryGetValue(img.name, out float since)) { thumbOnce[img.name] = Time.unscaledTime; continue; } if (Time.unscaledTime - since > 1.4f && thumbSaid.Add(img.name + bad)) Debug.LogError("Button \"" + img.name + "\" is covered by " + bad + " at \"" + (chipText != null ? chipText.text : "") + "\"");
            }
        }
    }
}
