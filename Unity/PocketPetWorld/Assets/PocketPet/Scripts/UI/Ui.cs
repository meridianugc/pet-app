using System;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Small helpers for building a clean, rounded, iOS-feeling interface in code.
    public static class Ui
    {
        static Font font;
        static Font boldFont;
        static Font signFont, boardFont;
        static Sprite rounded, circle;

        public static readonly Color Ink = Shapes.Hex("#2E2440");
        public static readonly Color InkSoft = Shapes.Hex("#6E6384");
        public static readonly Color Card = new Color(1, 1, 1, 0.94f);
        public static readonly Color Accent = Shapes.Hex("#7C5CFF");

        public static Font Font => font ??= Pick(new[] { "AvenirNext-DemiBold", "Avenir Next Demi Bold", "Avenir Next", "Helvetica Neue", "Arial" });
        public static Font Bold => boldFont ??= Pick(new[] { "AvenirNext-Bold", "Avenir Next Bold", "AvenirNext-DemiBold", "Helvetica Neue Bold", "Arial Bold" });
        /// The same letters as Bold on a texture of their own, for signs out in the world, so a street full of them can't push the screen's text off its texture.
        public static Font SignFont => signFont ??= Lettered(Pick(new[] { "AvenirNext-Bold", "Avenir Next Bold", "AvenirNext-DemiBold", "Helvetica Neue Bold", "Arial Bold" }));
        /// And once more for the lit boards over the highway: they try many sizes for every new message, which would fill the signs' texture and spoil their letters.
        public static Font BoardFont => boardFont ??= Pick(new[] { "AvenirNext-Bold", "Avenir Next Bold", "AvenirNext-DemiBold", "Helvetica Neue Bold", "Arial Bold" });

        /// The two sizes Town.Sign draws at.
        public const int SignSmall = 40, SignBig = 88;
        const string SignLetters = " ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789ÀÈÉÌÒÙàèéìòùÄÅÖäåö.,:;!?&'’\"+-–/()#$%·";

        /// Puts every letter a sign can need on the texture at once, so it's settled before the first sign is drawn.
        static Font Lettered(Font f)
        {
            f.RequestCharactersInTexture(SignLetters, SignBig); f.RequestCharactersInTexture(SignLetters, SignSmall);
            return f;
        }

        static Font Pick(string[] names)
        {
            try
            {
                var f = Font.CreateDynamicFontFromOSFont(names, 48);
                if (f != null) return f;
            }
            catch (Exception) { }
            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        public static Sprite Rounded => rounded ??= MakeRounded(96, 40);
        public static Sprite Circle => circle ??= MakeRounded(96, 47);

        static Sprite MakeRounded(int size, int radius)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(0, Mathf.Max(radius - x - 0.5f, x + 0.5f - (size - radius)));
                    float dy = Mathf.Max(0, Mathf.Max(radius - y - 0.5f, y + 0.5f - (size - radius)));
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(radius - d + 0.5f)));
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        }

        /// Gives something that moves or changes often its own sheet. Anything that changes makes the phone lay out its whole
        /// sheet again, so what keeps still must not share one with it.
        public static void OwnSheet(Component c)
        {
            if (c.GetComponent<Canvas>() != null) return;
            c.gameObject.AddComponent<Canvas>(); c.gameObject.AddComponent<GraphicRaycaster>();
        }

        /// Toward a color, and exactly there once the eye can't tell: a color that keeps creeping is drawn anew every frame.
        public static Color Ease(Color from, Color to, float t)
        {
            var c = Color.Lerp(from, to, t);
            return Mathf.Abs(c.r - to.r) + Mathf.Abs(c.g - to.g) + Mathf.Abs(c.b - to.b) + Mathf.Abs(c.a - to.a) < 0.008f ? to : c;
        }

        public static Vector2 Ease(Vector2 from, Vector2 to, float t)
        {
            var p = Vector2.Lerp(from, to, t);
            return (p - to).sqrMagnitude < 0.01f ? to : p;
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        public static Image Panel(string name, Transform parent, Color color, bool circleShape = false, float pixelsPerUnit = 1f)
        {
            var rect = Rect(name, parent);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = circleShape ? Circle : Rounded;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = pixelsPerUnit;
            if (!circleShape && pixelsPerUnit <= 0) { image.sprite = null; image.type = Image.Type.Simple; }   // 0 = square corners (it used to come out as an oval)
            image.color = color;
            return image;
        }

        public static void Shadow(Graphic graphic, float alpha = 0.18f, float distance = 6)
        {
            var shadow = graphic.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.15f, 0.1f, 0.25f, alpha);
            shadow.effectDistance = new Vector2(0, -distance);
        }

        static readonly System.Reflection.FieldInfo LettersOf = Room("m_TextCache"), SizesOf = Room("m_TextCacheForLayout");
        static System.Reflection.FieldInfo Room(string name) => typeof(Text).GetField(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

        public static Text Label(string name, Transform parent, string text, int size, Color color, bool bold = false, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var rect = Rect(name, parent);
            // The engine gives every text room for 50 letters twice over, 45 KB, before it knows what it says. With
            // thousands of signs and buttons that was 70 MB. The room grows by itself for a text that gets longer.
            var go = rect.gameObject; go.SetActive(false);
            var label = go.AddComponent<Text>();
            LettersOf?.SetValue(label, new TextGenerator(text != null ? text.Length : 0));
            SizesOf?.SetValue(label, new TextGenerator(0));
            go.SetActive(true);
            label.font = bold ? Bold : Font;
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.alignment = anchor;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;
            return label;
        }

        public static void Stretch(RectTransform rect, float left = 0, float right = 0, float top = 0, float bottom = 0)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        public static void Place(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        public static Button Button(string name, Transform parent, string text, Color color, Color textColor, int fontSize, Action onClick)
        {
            var image = Panel(name, parent, color);
            Shadow(image, 0.16f, 5);
            var button = image.gameObject.AddComponent<Button>();
            var colors = button.colors;
            colors.pressedColor = new Color(0.85f, 0.85f, 0.9f);
            colors.fadeDuration = 0.06f;
            button.colors = colors;
            button.onClick.AddListener(() => onClick?.Invoke());
            var label = Label("Text", image.transform, text, fontSize, textColor, true);
            Stretch(label.rectTransform, 12, 12, 4, 4);
            return button;
        }
    }
}
