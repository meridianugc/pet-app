using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketPet
{
    /// The on-screen layer: a hint line at the top, the care tray at the bottom
    /// (hand, bottle, diaper, cloth), and a big celebration card for each "first".
    public class Hud : MonoBehaviour
    {
        public event Action<Tool> ToolPicked;

        Canvas canvas;
        RectTransform trayRect;
        Text hint;
        CanvasGroup hintGroup;
        RectTransform card;
        Text cardTitle, cardDate;
        Image[] toolButtons;
        Font font;

        static readonly Color Ink = Shapes.Hex("#4A3466");
        static readonly Color Cream = Shapes.Hex("#FFF8F0");
        static readonly Color Pink = Shapes.Hex("#FF8FB1");

        public static Hud Build(Transform parent)
        {
            var go = new GameObject("Hud");
            go.transform.SetParent(parent, false);
            var hud = go.AddComponent<Hud>();
            hud.Construct();
            return hud;
        }

        void Construct()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1170, 2532);
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();
            if (FindFirstObjectByType<EventSystem>() == null)
            {
                var events = new GameObject("EventSystem");
                events.AddComponent<EventSystem>();
                events.AddComponent<StandaloneInputModule>();
            }

            var safe = Panel("Safe", transform as RectTransform, Color.clear);
            safe.gameObject.AddComponent<SafeArea>();
            Stretch(safe);

            // Hint pill along the top.
            var hintPill = Panel("Hint", safe, new Color(1, 1, 1, 0.88f), true);
            hintPill.anchorMin = new Vector2(0.06f, 1);
            hintPill.anchorMax = new Vector2(0.94f, 1);
            hintPill.pivot = new Vector2(0.5f, 1);
            hintPill.sizeDelta = new Vector2(0, 150);
            hintPill.anchoredPosition = new Vector2(0, -150);
            hintGroup = hintPill.gameObject.AddComponent<CanvasGroup>();
            hint = Label(hintPill, "", 46, Ink);
            Stretch(hint.rectTransform, 30);
            hintGroup.alpha = 0;

            // Care tray along the bottom.
            trayRect = Panel("Tray", safe, new Color(1, 1, 1, 0.92f), true);
            trayRect.anchorMin = new Vector2(0.05f, 0);
            trayRect.anchorMax = new Vector2(0.95f, 0);
            trayRect.pivot = new Vector2(0.5f, 0);
            trayRect.sizeDelta = new Vector2(0, 230);
            trayRect.anchoredPosition = new Vector2(0, 40);
            var tools = new[] { (Tool.Hand, "Hand", "#FFD3A8"), (Tool.Bottle, "Bottle", "#9FD3FF"), (Tool.Diaper, "Diaper", "#FFFFFF"), (Tool.Cloth, "Cloth", "#A8E6C1") };
            toolButtons = new Image[tools.Length];
            for (int i = 0; i < tools.Length; i++)
            {
                var (tool, name, color) = tools[i];
                var button = Panel(name, trayRect, Shapes.Hex(color), true);
                button.anchorMin = button.anchorMax = new Vector2((i + 0.5f) / tools.Length, 0.5f);
                button.sizeDelta = new Vector2(190, 190);
                var outline = button.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(Ink.r, Ink.g, Ink.b, 0.25f);
                outline.effectDistance = new Vector2(3, -3);
                var label = Label(button, name, 36, Ink);
                Stretch(label.rectTransform);
                var b = button.gameObject.AddComponent<Button>();
                var picked = tool;
                int index = i;
                b.onClick.AddListener(() => { Select(index); ToolPicked?.Invoke(picked); });
                toolButtons[i] = button.GetComponent<Image>();
            }
            Select(0);

            // Celebration card for firsts.
            card = Panel("FirstCard", safe, Cream, true);
            card.anchorMin = card.anchorMax = new Vector2(0.5f, 0.62f);
            card.sizeDelta = new Vector2(900, 360);
            var banner = Label(card, "A new first!", 44, Pink);
            banner.rectTransform.anchorMin = new Vector2(0, 0.66f);
            banner.rectTransform.anchorMax = new Vector2(1, 0.95f);
            banner.rectTransform.offsetMin = banner.rectTransform.offsetMax = Vector2.zero;
            cardTitle = Label(card, "", 66, Ink);
            cardTitle.fontStyle = FontStyle.Bold;
            cardTitle.rectTransform.anchorMin = new Vector2(0, 0.3f);
            cardTitle.rectTransform.anchorMax = new Vector2(1, 0.7f);
            cardTitle.rectTransform.offsetMin = cardTitle.rectTransform.offsetMax = Vector2.zero;
            cardDate = Label(card, "", 34, new Color(Ink.r, Ink.g, Ink.b, 0.6f));
            cardDate.rectTransform.anchorMin = new Vector2(0, 0.06f);
            cardDate.rectTransform.anchorMax = new Vector2(1, 0.3f);
            cardDate.rectTransform.offsetMin = cardDate.rectTransform.offsetMax = Vector2.zero;
            card.gameObject.SetActive(false);
        }

        void Select(int index)
        {
            for (int i = 0; i < toolButtons.Length; i++)
                toolButtons[i].transform.localScale = Vector3.one * (i == index ? 1.1f : 0.92f);
        }

        public void SelectTool(Tool tool) => Select((int)tool);

        public bool IsOverUi(Vector2 screen)
        {
            return RectTransformUtility.RectangleContainsScreenPoint(trayRect, screen, null)
                || (card.gameObject.activeSelf && RectTransformUtility.RectangleContainsScreenPoint(card, screen, null));
        }

        Coroutine hintRoutine;
        string currentHint;

        public void Hint(string text)
        {
            if (text == currentHint) return;
            currentHint = text;
            if (hintRoutine != null) StopCoroutine(hintRoutine);
            hintRoutine = StartCoroutine(ShowHint(text));
        }

        IEnumerator ShowHint(string text)
        {
            while (hintGroup.alpha > 0) { hintGroup.alpha -= Time.deltaTime * 5; yield return null; }
            if (string.IsNullOrEmpty(text)) yield break;
            hint.text = text;
            while (hintGroup.alpha < 1) { hintGroup.alpha += Time.deltaTime * 4; yield return null; }
            yield return new WaitForSeconds(6f);
            while (hintGroup.alpha > 0) { hintGroup.alpha -= Time.deltaTime * 2; yield return null; }
        }

        public void Celebrate(FirstEntry entry)
        {
            StartCoroutine(ShowCard(entry));
        }

        IEnumerator ShowCard(FirstEntry entry)
        {
            cardTitle.text = entry.title;
            cardDate.text = entry.date + "  ·  saved to the scrapbook";
            card.gameObject.SetActive(true);
            for (float t = 0; t < 1; t += Time.deltaTime * 3)
            {
                float s = 1 + Mathf.Sin(t * Mathf.PI) * 0.12f;
                card.localScale = Vector3.one * Mathf.Lerp(0.3f, 1, t) * s;
                yield return null;
            }
            card.localScale = Vector3.one;
            yield return new WaitForSeconds(3.5f);
            for (float t = 1; t > 0; t -= Time.deltaTime * 3)
            {
                card.localScale = Vector3.one * t;
                yield return null;
            }
            card.gameObject.SetActive(false);
        }

        // ---------- Small UI helpers ----------

        static Sprite rounded;

        static Sprite Rounded
        {
            get
            {
                if (rounded != null) return rounded;
                const int size = 64, radius = 28;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float dx = Mathf.Max(0, Mathf.Max(radius - x, x - (size - 1 - radius)));
                        float dy = Mathf.Max(0, Mathf.Max(radius - y, y - (size - 1 - radius)));
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(radius - d + 0.5f)));
                    }
                }
                tex.Apply();
                rounded = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
                return rounded;
            }
        }

        RectTransform Panel(string name, RectTransform parent, Color color, bool roundedCorners = false)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent ?? transform, false);
            if (color.a > 0)
            {
                var image = go.AddComponent<Image>();
                image.color = color;
                if (roundedCorners)
                {
                    image.sprite = Rounded;
                    image.type = Image.Type.Sliced;
                    image.pixelsPerUnitMultiplier = 0.5f;
                }
            }
            return rect;
        }

        Text Label(RectTransform parent, string text, int size, Color color)
        {
            var go = new GameObject("Label", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var label = go.AddComponent<Text>();
            label.font = font;
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.alignment = TextAnchor.MiddleCenter;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.raycastTarget = false;
            return label;
        }

        static void Stretch(RectTransform rect, float inset = 0)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, 0);
            rect.offsetMax = new Vector2(-inset, 0);
        }
    }

    /// Keeps the HUD clear of the notch and home indicator.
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
