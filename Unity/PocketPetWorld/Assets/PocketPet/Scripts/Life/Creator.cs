using System;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Create your character: name, look, skin, hair, outfit colors, then your life's dream.
    public class Creator : MonoBehaviour
    {
        Life life;
        RectTransform panel, page0, page1, buttons0, buttons1;
        InputField nameField;
        Vector3 spot = new Vector3(2.6f, 0, 2.2f);
        bool editing;

        // The live preview: a little stage far from town with its own camera.
        static readonly Vector3 Stage = new Vector3(820, 500, 820);      // high up: the hills reached the old spot and buried the legs
        Transform stageRoot;
        Camera previewCam;
        RenderTexture previewTex;
        Avatar preview;
        Text previewName;
        float spin = 20, spinVel, lastX;
        bool turning;
        RectTransform view;

        public static Creator Open(Life life, bool edit = false)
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
            c.editing = edit;
            c.BuildStage();
            c.Build((RectTransform)go.transform);
            if (!edit) c.Frame();
            return c;
        }

        void Frame()
        {
            // First run: your home in the background, you and Mochi in the living room.
            var you = life.You;
            you.ResetAll();
            you.transform.position = spot;
            you.transform.rotation = Quaternion.Euler(0, 210, 0);
            life.Mochi.transform.position = spot + new Vector3(1.0f, 0, -0.6f);
            life.Mochi.transform.rotation = Quaternion.Euler(0, 200, 0);
            life.Rig.FollowTarget = null;
            life.Rig.Yaw = 30; life.Rig.Pitch = 50; life.Rig.Distance = 17f;
            life.Rig.Focus = new Vector3(7, 0, 5);
            life.Home.AllWallsDown = true;
        }

        public void Tick()
        {
            if (!editing) life.You.transform.position = spot;
            // Drag on the preview to turn your character around.
            if (Input.GetMouseButton(0) && view != null)
            {
                float x = Input.mousePosition.x;
                if (Input.GetMouseButtonDown(0)) turning = RectTransformUtility.RectangleContainsScreenPoint(view, Input.mousePosition, null);
                else if (turning) { float dx = x - lastX; spin -= dx * 0.4f; spinVel = -dx * 3; }
                lastX = x;
            }
            else turning = false;
            spinVel = Mathf.Lerp(spinVel, 0, Time.unscaledDeltaTime * 4);
            spin += (spinVel + 14) * Time.unscaledDeltaTime;
            if (preview != null) preview.transform.localRotation = Quaternion.Euler(0, spin, 0);
            if (previewName != null) previewName.text = life.Save.name;
        }

        void BuildStage()
        {
            stageRoot = new GameObject("Character preview").transform;
            stageRoot.position = Stage;
            Shapes.Cylinder(stageRoot, new Vector3(0, 0.04f, 0), new Vector3(1.15f, 0.04f, 1.15f), Shapes.Mat(Shapes.Hex("#E9EEF6"), 0.4f), "Platform");
            Shapes.Cylinder(stageRoot, new Vector3(0, 0.035f, 0), new Vector3(1.22f, 0.03f, 1.22f), Shapes.Glow(Hud.Mint), "Rim");
            var key = new GameObject("Key light").AddComponent<Light>();
            key.transform.SetParent(stageRoot, false);
            key.transform.localPosition = new Vector3(1.2f, 2.6f, 2.2f);
            key.type = LightType.Point; key.range = 7; key.intensity = 2.2f; key.color = Shapes.Hex("#FFF1DE");
            var fill = new GameObject("Fill light").AddComponent<Light>();
            fill.transform.SetParent(stageRoot, false);
            fill.transform.localPosition = new Vector3(-1.8f, 1.6f, 1.2f);
            fill.type = LightType.Point; fill.range = 6; fill.intensity = 1.1f; fill.color = Shapes.Hex("#CFE2FF");

            previewTex = new RenderTexture(900, 1040, 24) { antiAliasing = 4, name = "Character preview" };
            previewCam = new GameObject("Preview camera").AddComponent<Camera>();
            previewCam.transform.SetParent(stageRoot, false);
            previewCam.transform.localPosition = new Vector3(0, 1.25f, 4.1f);
            previewCam.transform.LookAt(Stage + new Vector3(0, 0.94f, 0));
            previewCam.fieldOfView = 30;
            previewCam.nearClipPlane = 0.1f; previewCam.farClipPlane = 12;
            previewCam.clearFlags = CameraClearFlags.SolidColor;
            previewCam.backgroundColor = Shapes.Hex("#1B2338");
            previewCam.targetTexture = previewTex;
            Restyle();
        }

        /// Puts your current look on the preview (and on you in the world).
        void Restyle()
        {
            var s = life.Save;
            life.You.Restyle(s);
            if (preview == null)
            {
                preview = Avatar.Spawn(stageRoot, s.body, s.skin, s.hair, s.top, s.bottom, "Preview", s.under, s.socks, s.shoes);
                preview.transform.localPosition = new Vector3(0, 0.09f, 0);
            }
            else preview.Rebuild(s.body, s.skin, s.hair, s.top, s.bottom, s.under, s.socks, s.shoes);
            preview.Play("idle", true, true);
            foreach (var r in preview.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }

        /// For the screenshot tour: put on another look.
        public void TryLook(string body) { life.Save.body = body; Restyle(); Repaint(); }

        void OnDestroy()
        {
            if (stageRoot != null) Destroy(stageRoot.gameObject);
            if (previewTex != null) { previewTex.Release(); Destroy(previewTex); }
        }

        void Build(RectTransform root)
        {
            var s = life.Save;
            var bg = Hud.Card("Panel", root, new Color(0.08f, 0.1f, 0.17f, 0.9f));
            panel = bg.rectTransform;
            panel.anchorMin = new Vector2(0, 0); panel.anchorMax = new Vector2(0, 1); panel.pivot = new Vector2(0, 0.5f);
            panel.offsetMin = new Vector2(40, 30); panel.offsetMax = new Vector2(820, -30);

            // Live preview on the right.
            var pcard = Hud.Card("Preview", root, new Color(0.08f, 0.1f, 0.17f, 0.78f));
            var cr = pcard.rectTransform;
            cr.anchorMin = new Vector2(1, 0); cr.anchorMax = new Vector2(1, 1); cr.pivot = new Vector2(1, 0.5f);
            cr.offsetMin = new Vector2(-640, 130); cr.offsetMax = new Vector2(-40, -30);
            var glow = Ui.Panel("Glow", pcard.transform, new Color(0.24f, 0.86f, 0.59f, 0.10f), true);
            Ui.Place(glow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -20), new Vector2(460, 460));
            var raw = new GameObject("View", typeof(RectTransform)).AddComponent<RawImage>();
            raw.transform.SetParent(pcard.transform, false);
            raw.texture = previewTex;
            Ui.Stretch(raw.rectTransform, 30, 30, 70, 52);
            view = raw.rectTransform;
            previewName = Ui.Label("Name", pcard.transform, s.name, 32, Color.white, true, TextAnchor.UpperCenter);
            Ui.Place(previewName.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -20), new Vector2(560, 44));
            var turnHint = Ui.Label("Hint", pcard.transform, "Drag to turn around", 18, Hud.Muted, false, TextAnchor.LowerCenter);
            Ui.Place(turnHint.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 16), new Vector2(560, 28));
            buttons0 = Ui.Rect("Buttons", root);
            Ui.Stretch(buttons0);
            buttons1 = Ui.Rect("Buttons", root);
            Ui.Stretch(buttons1);

            var brand = Ui.Label("Brand", panel, "POCKET LIFE", 20, Hud.Mint, true, TextAnchor.UpperLeft);
            Ui.Place(brand.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -30), new Vector2(400, 28));

            // ----- Page 1: who you are -----
            page0 = Ui.Rect("Look", panel);
            Ui.Stretch(page0);
            var title = Ui.Label("Title", page0, editing ? "Change your look" : "Create your character", 40, Color.white, true, TextAnchor.UpperLeft);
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
            Section(page0, "Style and hairdo", -208);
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
                    Restyle();
                    Repaint();
                });
                bodyPills[i] = pill;
            }
            Swatches(page0, "Skin", Avatar.SkinTones, s.skin, -362, v => { life.Save.skin = v; Restyle(); }, 40);
            Swatches(page0, "Hair color", Avatar.HairColors, s.hair, -446, v => { life.Save.hair = v; Restyle(); }, 40);

            // Clothes: pick a piece, then its color.
            Section(page0, "Clothes", -530);
            for (int i = 0; i < Pieces.Length; i++)
            {
                int index = i;
                var pill = Hud.Pill(page0, Pieces[i], new Color(1, 1, 1, 0.1f), Color.white, 19, () => { Life.Sfx("ui_click_002", 0.4f); piece = index; ShowPiece(); });
                Ui.Place((RectTransform)pill.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40 + i * 140, -562), new Vector2(130, 46));
                pill.GetComponent<Shadow>().enabled = false;
                piecePills[i] = pill;
            }
            pieceRow = Ui.Rect("PieceColors", page0);
            Ui.Stretch(pieceRow);
            ShowPiece();

            var next = Hud.Pill(buttons0, editing ? "Next: your dream  ›" : "Next: your dream", Hud.Mint, Hud.Ink, 26, () => ShowPage(1));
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
                Ui.Place(card.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40 + i % 3 * 238, -164 - i / 3 * 236), new Vector2(226, 224));
                Hud.Art(card.transform, ActIcons.Art(DreamPics[i]), new Vector2(0, 32), 124);
                var n = Ui.Label("Name", card.transform, d.name, 23, Color.white, true);
                Hud.Fit(n, 14);
                Ui.Place(n.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 38), new Vector2(210, 32));
                var l = Ui.Label("Line", card.transform, d.line, 16, Hud.Muted, false);
                Hud.Fit(l, 11);
                Ui.Place(l.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(210, 26));
                var btn = card.gameObject.AddComponent<Button>();
                btn.onClick.AddListener(() => { Life.Sfx("ui_select_003", 0.5f); life.Save.dream = Dreams.All[index].id; Repaint(); });
                dreamCards[i] = card;
            }
            var back = Hud.Pill(buttons1, "Back", new Color(1, 1, 1, 0.14f), Color.white, 24, () => ShowPage(0));
            Ui.Place((RectTransform)back.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-390, 30), new Vector2(170, 72));
            var go = Hud.Pill(buttons1, editing ? "Save my look" : "Start my life", Hud.Mint, Hud.Ink, 28, Finish);
            Ui.Place((RectTransform)go.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-40, 30), new Vector2(330, 72));
            ShowPage(0);
            Repaint();
        }

        readonly Button[] bodyPills = new Button[12];

        static readonly string[] Pieces = { "Top", "Shirt", "Pants", "Socks", "Shoes" };
        readonly Button[] piecePills = new Button[5];
        RectTransform pieceRow;
        int piece;

        /// Shows the color swatches for the clothing piece picked above them.
        void ShowPiece()
        {
            var s = life.Save;
            for (int i = 0; i < piecePills.Length; i++)
            {
                if (piecePills[i] == null) continue;
                bool on = i == piece;
                ((Image)piecePills[i].targetGraphic).color = on ? Hud.Mint : new Color(1, 1, 1, 0.1f);
                piecePills[i].GetComponentInChildren<Text>().color = on ? Hud.Ink : Color.white;
            }
            for (int i = pieceRow.childCount - 1; i >= 0; i--) Destroy(pieceRow.GetChild(i).gameObject);
            string[] colors; int now; Action<int> set;
            switch (piece)
            {
                case 1: colors = Avatar.TopColors; now = s.under; set = v => life.Save.under = v; break;
                case 2: colors = Avatar.BottomColors; now = s.bottom; set = v => life.Save.bottom = v; break;
                case 3: colors = Avatar.SockColors; now = s.socks; set = v => life.Save.socks = v; break;
                case 4: colors = Avatar.ShoeColors; now = s.shoes; set = v => life.Save.shoes = v; break;
                default: colors = Avatar.TopColors; now = s.top; set = v => life.Save.top = v; break;
            }
            string[] names = { "Top or sweater color", "Shirt underneath (collar and cuffs)", "Pants color", "Socks color", "Shoes color" };
            Swatches(pieceRow, names[piece], colors, now, -622, v => { set(v); Restyle(); }, 40);
        }
        readonly Image[] dreamCards = new Image[5];
        static readonly string[] DreamPics = { "briefcase", "man-cook", "racing-car", "shield", "stethoscope" };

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

        static void Section(RectTransform parent, string label, float y, float x = 40)
        {
            var l = Ui.Label("Section", parent, label.ToUpperInvariant(), 18, Hud.Muted, true, TextAnchor.UpperLeft);
            Ui.Place(l.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, y), new Vector2(560, 26));
        }

        public void ShowPage(int i)
        {
            Life.Sfx("ui_click_002", 0.4f);
            page0.gameObject.SetActive(i == 0);
            page1.gameObject.SetActive(i == 1);
            buttons0.gameObject.SetActive(i == 0);
            buttons1.gameObject.SetActive(i == 1);
        }

        public void Finish()
        {
            Life.Sfx("ui_confirmation_002", 0.6f);
            life.Home.AllWallsDown = false;
            Destroy(gameObject);
            if (editing) life.EditDone(); else life.CreatorDone();
        }

        /// A row of round color swatches with a label; the picked one gets a ring.
        public static void Swatches(RectTransform parent, string label, string[] colors, int selected, float y, Action<int> pick, float x = 0)
        {
            Section(parent, label, y, x == 0 ? 40 : x);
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
