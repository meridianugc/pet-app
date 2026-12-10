using System;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Create your character: name, look, skin, hair, outfit colors, then your life's dream.
    public class Creator : MonoBehaviour
    {
        Life life;
        RectTransform panel, page0, page1;
        InputField nameField;
        Vector3 spot = new Vector3(2.6f, 0, 2.2f);

        public static Creator Open(Life life)
        {
            var go = new GameObject("Creator", typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1800, 830);
            scaler.matchWidthOrHeight = 1f;
            go.AddComponent<GraphicRaycaster>();
            var c = go.AddComponent<Creator>();
            c.life = life;
            c.Build((RectTransform)go.transform);
            c.Frame();
            return c;
        }

        void Frame()
        {
            var you = life.You;
            you.ResetAll();
            you.transform.position = spot;
            you.transform.rotation = Quaternion.Euler(0, 210, 0);
            life.Mochi.transform.position = spot + new Vector3(1.0f, 0, -0.6f);
            life.Mochi.transform.rotation = Quaternion.Euler(0, 200, 0);
            float camYaw = 30;
            var right = Quaternion.Euler(0, camYaw, 0) * Vector3.right;
            life.Rig.FollowTarget = null;
            life.Rig.Yaw = camYaw; life.Rig.Pitch = 10; life.Rig.Distance = 4.6f;
            life.Rig.Focus = spot + Vector3.up * 0.55f - right * 1.35f;
            life.Home.AllWallsDown = true;
        }

        public void Tick()
        {
            // Keep the pose steady while choosing.
            life.You.transform.position = spot;
        }

        void Build(RectTransform root)
        {
            var s = life.Save;
            var bg = Hud.Card("Panel", root, new Color(0.08f, 0.1f, 0.17f, 0.9f));
            panel = bg.rectTransform;
            panel.anchorMin = new Vector2(0, 0); panel.anchorMax = new Vector2(0, 1); panel.pivot = new Vector2(0, 0.5f);
            panel.offsetMin = new Vector2(40, 30); panel.offsetMax = new Vector2(820, -30);

            var brand = Ui.Label("Brand", panel, "POCKET LIFE", 20, Hud.Mint, true, TextAnchor.UpperLeft);
            Ui.Place(brand.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -30), new Vector2(400, 28));

            // ----- Page 1: who you are -----
            page0 = Ui.Rect("Look", panel);
            Ui.Stretch(page0);
            var title = Ui.Label("Title", page0, "Create your character", 40, Color.white, true, TextAnchor.UpperLeft);
            Ui.Place(title.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -60), new Vector2(700, 54));

            // Name.
            var field = Ui.Panel("Name", page0, new Color(1, 1, 1, 0.1f), false, 2f);
            Ui.Place(field.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -128), new Vector2(700, 64));
            var text = Ui.Label("Text", field.transform, s.name, 30, Color.white, true, TextAnchor.MiddleLeft);
            text.raycastTarget = true;
            Ui.Stretch(text.rectTransform, 24, 24, 4, 4);
            var hint = Ui.Label("Hint", field.transform, "Your name", 30, new Color(1, 1, 1, 0.35f), false, TextAnchor.MiddleLeft);
            Ui.Stretch(hint.rectTransform, 24, 24, 4, 4);
            nameField = field.gameObject.AddComponent<InputField>();
            nameField.textComponent = text;
            nameField.placeholder = hint;
            nameField.characterLimit = 14;
            nameField.text = s.name;
            nameField.onValueChanged.AddListener(v => { if (v.Trim().Length > 0) life.Save.name = v.Trim(); });

            // Look.
            Section(page0, "Look", -208);
            for (int i = 0; i < Avatar.Bodies.Length; i++)
            {
                int index = i;
                var b = Avatar.Bodies[i];
                bool f = b.model.Contains("Female");
                var pill = Hud.Pill(page0, b.label + (f ? "  F" : "  M"), b.model == s.body ? Hud.Mint : new Color(1, 1, 1, 0.1f), b.model == s.body ? Hud.Ink : Color.white, 18, null);
                Ui.Place((RectTransform)pill.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40 + (i % 6) * 118, -246 - (i / 6) * 54), new Vector2(110, 46));
                pill.GetComponent<Shadow>().enabled = false;
                pill.onClick.AddListener(() =>
                {
                    life.Save.body = Avatar.Bodies[index].model;
                    life.You.Restyle(life.Save);
                    Repaint();
                });
                bodyPills[i] = pill;
            }
            Swatches(page0, "Skin", Avatar.SkinTones, s.skin, -368, v => { life.Save.skin = v; life.You.Restyle(life.Save); }, 40);
            Swatches(page0, "Hair", Avatar.HairColors, s.hair, -466, v => { life.Save.hair = v; life.You.Restyle(life.Save); }, 40);
            Swatches(page0, "Top", Avatar.TopColors, s.top, -564, v => { life.Save.top = v; life.You.Restyle(life.Save); }, 40);
            Swatches(page0, "Bottoms", Avatar.BottomColors, s.bottom, -662, v => { life.Save.bottom = v; life.You.Restyle(life.Save); }, 40);

            var next = Hud.Pill(page0, "Next: your dream", Hud.Mint, Hud.Ink, 26, () => ShowPage(1));
            Ui.Place((RectTransform)next.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-40, 30), new Vector2(330, 72));

            // ----- Page 2: your dream -----
            page1 = Ui.Rect("Dream", panel);
            Ui.Stretch(page1);
            var t2 = Ui.Label("Title", page1, "What's your dream?", 40, Color.white, true, TextAnchor.UpperLeft);
            Ui.Place(t2.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -60), new Vector2(700, 54));
            var sub = Ui.Label("Sub", page1, "It shapes your goals. You can do everything either way.", 22, Hud.Muted, false, TextAnchor.UpperLeft);
            Ui.Place(sub.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -116), new Vector2(700, 30));
            for (int i = 0; i < Dreams.All.Length; i++)
            {
                int index = i;
                var d = Dreams.All[i];
                var card = Hud.Card("Dream", page1, new Color(1, 1, 1, 0.08f));
                Ui.Place(card.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -164 - i * 96), new Vector2(700, 84));
                var n = Ui.Label("Name", card.transform, d.name, 28, Color.white, true, TextAnchor.UpperLeft);
                Ui.Place(n.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(26, -10), new Vector2(600, 36));
                var l = Ui.Label("Line", card.transform, d.line, 20, Hud.Muted, false, TextAnchor.UpperLeft);
                Ui.Place(l.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(26, -48), new Vector2(600, 28));
                var btn = card.gameObject.AddComponent<Button>();
                btn.onClick.AddListener(() => { Life.Sfx("ui_select_003", 0.5f); life.Save.dream = Dreams.All[index].id; Repaint(); });
                dreamCards[i] = card;
            }
            var back = Hud.Pill(page1, "Back", new Color(1, 1, 1, 0.1f), Color.white, 24, () => ShowPage(0));
            Ui.Place((RectTransform)back.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(40, 30), new Vector2(170, 72));
            var go = Hud.Pill(page1, "Start my life", Hud.Mint, Hud.Ink, 28, Finish);
            Ui.Place((RectTransform)go.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-40, 30), new Vector2(330, 72));
            ShowPage(0);
            Repaint();
        }

        readonly Button[] bodyPills = new Button[12];
        readonly Image[] dreamCards = new Image[5];

        void Repaint()
        {
            var s = life.Save;
            for (int i = 0; i < bodyPills.Length; i++)
            {
                if (bodyPills[i] == null) continue;
                bool on = Avatar.Bodies[i].model == s.body;
                ((Image)bodyPills[i].targetGraphic).color = on ? Hud.Mint : new Color(1, 1, 1, 0.1f);
                bodyPills[i].GetComponentInChildren<Text>().color = on ? Hud.Ink : Color.white;
            }
            for (int i = 0; i < dreamCards.Length; i++)
            {
                if (dreamCards[i] == null) continue;
                bool on = Dreams.All[i].id == s.dream;
                dreamCards[i].color = on ? new Color(0.24f, 0.86f, 0.59f, 0.3f) : new Color(1, 1, 1, 0.08f);
            }
        }

        static void Section(RectTransform parent, string label, float y)
        {
            var l = Ui.Label("Section", parent, label.ToUpperInvariant(), 18, Hud.Muted, true, TextAnchor.UpperLeft);
            Ui.Place(l.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, y), new Vector2(300, 26));
        }

        public void ShowPage(int i)
        {
            Life.Sfx("ui_click_002", 0.4f);
            page0.gameObject.SetActive(i == 0);
            page1.gameObject.SetActive(i == 1);
        }

        public void Finish()
        {
            Life.Sfx("ui_confirmation_002", 0.6f);
            life.Home.AllWallsDown = false;
            Destroy(gameObject);
            life.CreatorDone();
        }

        /// A row of round color swatches with a label; the picked one gets a ring.
        public static void Swatches(RectTransform parent, string label, string[] colors, int selected, float y, Action<int> pick, float x = 0)
        {
            Section(parent, label, y);
            var rings = new Image[colors.Length];
            for (int i = 0; i < colors.Length; i++)
            {
                int index = i;
                var ring = Ui.Panel("Ring", parent, i == selected ? Color.white : new Color(1, 1, 1, 0), true);
                Ui.Place(ring.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x + i * 62, y - 32), new Vector2(54, 54));
                var dot = Ui.Panel("Swatch", ring.transform, Shapes.Hex(colors[i]), true);
                Ui.Place(dot.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(44, 44));
                rings[i] = ring;
                var b = ring.gameObject.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                b.onClick.AddListener(() =>
                {
                    Life.Sfx("ui_click_002", 0.4f);
                    for (int k = 0; k < rings.Length; k++) rings[k].color = k == index ? Color.white : new Color(1, 1, 1, 0);
                    pick(index);
                });
            }
        }
    }
}
