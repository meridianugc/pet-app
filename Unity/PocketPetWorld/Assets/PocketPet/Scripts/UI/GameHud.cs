using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketPet
{
    /// Everything drawn over the 3D world: the pet card, need meters, the ring of
    /// actions that opens when you tap something, and the pet's speech bubble.
    public class GameHud : MonoBehaviour
    {
        public event Action FollowPressed;

        RectTransform root, safe, ring, bubble, card;
        Text bubbleText, nameText, doingText, moodText;
        Image moodDot;
        readonly Dictionary<NeedKind, Image> fills = new Dictionary<NeedKind, Image>();
        readonly List<GameObject> ringItems = new List<GameObject>();
        RectTransform needsPanel;
        Pet pet;
        Camera cam;
        float bubbleUntil;
        Vector3 ringWorld;
        Canvas canvas;

        public static GameHud Build(Transform parent, Pet pet, Camera cam)
        {
            var go = new GameObject("Hud");
            go.transform.SetParent(parent, false);
            var hud = go.AddComponent<GameHud>();
            hud.pet = pet;
            hud.cam = cam;
            hud.Construct();
            return hud;
        }

        void Construct()
        {
            canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = false;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(390, 844);
            scaler.matchWidthOrHeight = 0.5f;
            scaler.referencePixelsPerUnit = 100;
            gameObject.AddComponent<GraphicRaycaster>();
            if (FindFirstObjectByType<EventSystem>() == null)
            {
                var events = new GameObject("EventSystem");
                events.AddComponent<EventSystem>();
                events.AddComponent<StandaloneInputModule>();
            }
            root = (RectTransform)transform;
            safe = Ui.Rect("Safe", root);
            safe.gameObject.AddComponent<SafeArea>();
            Ui.Stretch(safe);

            BuildCard();
            BuildNeeds();
            BuildBubble();
            ring = Ui.Rect("Ring", root);
            Ui.Stretch(ring);

            pet.Says += Say;
        }

        void BuildCard()
        {
            var image = Ui.Panel("PetCard", safe, Ui.Card);
            Ui.Shadow(image);
            card = image.rectTransform;
            Ui.Place(card, new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, -10), new Vector2(230, 64));
            moodDot = Ui.Panel("Mood", card, Shapes.Hex("#8BD17C"), true);
            Ui.Place(moodDot.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(44, 44));
            moodText = Ui.Label("Face", moodDot.transform, "^_^", 15, Color.white, true);
            Ui.Stretch(moodText.rectTransform);
            nameText = Ui.Label("Name", card, pet.Name, 19, Ui.Ink, true, TextAnchor.LowerLeft);
            Ui.Place(nameText.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0), new Vector2(64, 0), new Vector2(160, 26));
            doingText = Ui.Label("Doing", card, "", 13, Ui.InkSoft, false, TextAnchor.UpperLeft);
            Ui.Place(doingText.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 1), new Vector2(64, -1), new Vector2(160, 22));

            var follow = Ui.Button("Follow", safe, "Find " + pet.Name, Ui.Card, Ui.Accent, 14, () => FollowPressed?.Invoke());
            Ui.Place((RectTransform)follow.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-14, -10), new Vector2(110, 44));
        }

        void BuildNeeds()
        {
            var image = Ui.Panel("Needs", safe, Ui.Card);
            Ui.Shadow(image, 0.2f, 8);
            needsPanel = image.rectTransform;
            Ui.Place(needsPanel, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(362, 112));
            var kinds = Needs.All;
            for (int i = 0; i < kinds.Length; i++)
            {
                int col = i % 2, row = i / 2;
                var cell = Ui.Rect(Needs.Name(kinds[i]), needsPanel);
                Ui.Place(cell, new Vector2(0, 1), new Vector2(0, 1), new Vector2(16 + col * 170, -12 - row * 32), new Vector2(160, 28));
                var label = Ui.Label("Label", cell, Needs.Name(kinds[i]), 13, Ui.Ink, true, TextAnchor.MiddleLeft);
                Ui.Place(label.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(70, 24));
                var track = Ui.Panel("Track", cell, new Color(0.9f, 0.88f, 0.94f));
                Ui.Place(track.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(72, 0), new Vector2(84, 12));
                var fill = Ui.Panel("Fill", track.transform, Needs.Tint(kinds[i]));
                fill.rectTransform.anchorMin = Vector2.zero;
                fill.rectTransform.anchorMax = new Vector2(1, 1);
                fill.rectTransform.pivot = new Vector2(0, 0.5f);
                fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
                fills[kinds[i]] = fill;
            }
        }

        void BuildBubble()
        {
            var image = Ui.Panel("Bubble", root, Color.white);
            Ui.Shadow(image, 0.2f, 5);
            bubble = image.rectTransform;
            bubble.pivot = new Vector2(0.5f, 0);
            bubble.sizeDelta = new Vector2(190, 46);
            var tail = Ui.Panel("Tail", bubble, Color.white, true);
            Ui.Place(tail.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, -2), new Vector2(14, 14));
            tail.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            bubbleText = Ui.Label("Text", bubble, "", 14, Ui.Ink, true);
            Ui.Stretch(bubbleText.rectTransform, 12, 12, 4, 4);
            bubble.gameObject.SetActive(false);
        }

        public void Say(string line)
        {
            bubbleText.text = line;
            float width = Mathf.Clamp(bubbleText.preferredWidth + 30, 90, 260);
            bubble.sizeDelta = new Vector2(width, 44);
            bubble.gameObject.SetActive(true);
            bubbleUntil = Time.time + 3.5f;
        }

        // ---------- Action ring ----------

        public bool RingOpen => ringItems.Count > 0;

        public void OpenRing(Vector3 world, string title, List<(string label, Color color, Action pick)> options)
        {
            CloseRing();
            ringWorld = world;
            var center = Ui.Rect("Center", ring);
            ringItems.Add(center.gameObject);
            var titleBg = Ui.Panel("Title", center, new Color(0.18f, 0.14f, 0.26f, 0.88f));
            Ui.Place(titleBg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Mathf.Max(90, title.Length * 9 + 24), 30));
            var titleText = Ui.Label("Text", titleBg.transform, title, 13, Color.white, true);
            Ui.Stretch(titleText.rectTransform);
            int n = options.Count;
            float radius = 92;
            for (int i = 0; i < n; i++)
            {
                float angle = (n == 1 ? 90 : 90 + (i - (n - 1) / 2f) * 58) * Mathf.Deg2Rad;
                var (label, color, pick) = options[i];
                var button = Ui.Button(label, center, label, Color.white, Ui.Ink, 14, () => { CloseRing(); pick(); });
                var rect = (RectTransform)button.transform;
                Ui.Place(rect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(Mathf.Cos(angle) * radius * 1.25f, Mathf.Sin(angle) * radius), new Vector2(Mathf.Max(96, label.Length * 8.5f + 30), 40));
                var dot = Ui.Panel("Dot", rect, color, true);
                Ui.Place(dot.rectTransform, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(14, 0), new Vector2(10, 10));
                rect.localScale = Vector3.zero;
                ringItems.Add(rect.gameObject);
            }
            PositionRing();
        }

        public void CloseRing()
        {
            foreach (var item in ringItems) if (item != null) Destroy(item);
            ringItems.Clear();
        }

        void PositionRing()
        {
            if (ringItems.Count == 0) return;
            var screen = cam.WorldToScreenPoint(ringWorld);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(ring, screen, null, out var local);
            var size = ring.rect.size;
            local.x = Mathf.Clamp(local.x, -size.x / 2 + 130, size.x / 2 - 130);
            local.y = Mathf.Clamp(local.y, -size.y / 2 + 170, size.y / 2 - 160);
            ((RectTransform)ringItems[0].transform).anchoredPosition = local;
        }

        public bool IsOverUi(Vector2 screen)
        {
            if (RectTransformUtility.RectangleContainsScreenPoint(needsPanel, screen, null)) return true;
            if (RectTransformUtility.RectangleContainsScreenPoint(card, screen, null)) return true;
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(Input.touchCount > 0 ? Input.GetTouch(0).fingerId : -1);
        }

        void Update()
        {
            foreach (var pair in fills)
            {
                float v = pet.Needs.Get(pair.Key);
                var rect = pair.Value.rectTransform;
                rect.anchorMax = new Vector2(Mathf.Lerp(rect.anchorMax.x, Mathf.Max(0.08f, v), Time.deltaTime * 6), 1);
                pair.Value.color = v < 0.25f ? Color.Lerp(Needs.Tint(pair.Key), Shapes.Hex("#FF5A5A"), 0.5f + Mathf.Sin(Time.time * 6) * 0.3f) : Needs.Tint(pair.Key);
            }
            float mood = pet.Needs.Mood;
            moodDot.color = mood > 0.66f ? Shapes.Hex("#7ED07A") : mood > 0.4f ? Shapes.Hex("#FFC24B") : Shapes.Hex("#FF7B7B");
            moodText.text = mood > 0.66f ? "^_^" : mood > 0.4f ? "o_o" : ";_;";
            nameText.text = pet.Name;
            doingText.text = pet.Doing;

            // The bubble floats above the pet's head.
            if (bubble.gameObject.activeSelf)
            {
                if (Time.time > bubbleUntil) bubble.gameObject.SetActive(false);
                var screen = cam.WorldToScreenPoint(pet.transform.position + Vector3.up * (pet.Body.Height + 0.5f));
                RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, null, out var local);
                bubble.anchoredPosition = local + new Vector2(0, 8);
                bubble.anchorMin = bubble.anchorMax = new Vector2(0.5f, 0.5f);
            }

            // The ring pops open with a little spring.
            for (int i = 1; i < ringItems.Count; i++)
            {
                var t = ringItems[i].transform;
                t.localScale = Vector3.Lerp(t.localScale, Vector3.one, Time.deltaTime * (14 - i));
            }
            PositionRing();
        }
    }

    /// Keeps the HUD clear of the notch and the home indicator.
    public class SafeArea : MonoBehaviour
    {
        Rect last;
        void Update()
        {
            var area = Screen.safeArea;
            if (area == last || Screen.width == 0) return;
            last = area;
            var rect = (RectTransform)transform;
            rect.anchorMin = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
            rect.anchorMax = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
