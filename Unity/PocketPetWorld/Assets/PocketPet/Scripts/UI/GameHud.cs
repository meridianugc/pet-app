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
        public event Action BuildPressed;
        public event Action<Outdoors.Place> GoPressed;
        public RectTransform Safe => safe;
        public bool Running { get; private set; }
        public event System.Action<bool> RunToggled;
        UnityEngine.UI.Image runImage;
        Text runText;
        public Outdoors World;

        RectTransform root, safe, ring, bubble, card;
        Text bubbleText, nameText, doingText, moodText, levelText, bricksText, toastText;
        Image xpFill;
        RectTransform toast, mapPanel, rightColumn, bricksChip, profile, letterButton, wishChip;
        Text wishText;
        public event Action LetterPressed;
        public event Action<bool> WalkToggled;
        public event Action ViewToggled;
        public event Action UsePressed;
        public Joystick Stick { get; private set; }
        public bool Walking { get; private set; }
        RectTransform walkUi, useButton;
        Text useText, viewText;
        readonly Queue<string> toasts = new Queue<string>();
        float toastUntil;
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
            // Landscape: the screen is always 390 points tall in UI units.
            scaler.referenceResolution = new Vector2(844, 390);
            scaler.matchWidthOrHeight = 1f;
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
            BuildToast();
            ring = Ui.Rect("Ring", root);
            Ui.Stretch(ring);

            pet.Says += Say;
        }

        void BuildCard()
        {
            var image = Ui.Panel("PetCard", safe, Ui.Card);
            Ui.Shadow(image);
            card = image.rectTransform;
            image.gameObject.AddComponent<Button>().onClick.AddListener(ToggleProfile);
            Ui.Place(card, new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, -10), new Vector2(236, 74));
            moodDot = Ui.Panel("Mood", card, Shapes.Hex("#8BD17C"), true);
            Ui.Place(moodDot.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(44, 44));
            moodText = Ui.Label("Face", moodDot.transform, "^_^", 15, Color.white, true);
            Ui.Stretch(moodText.rectTransform);
            nameText = Ui.Label("Name", card, pet.Name, 19, Ui.Ink, true, TextAnchor.LowerLeft);
            Ui.Place(nameText.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0), new Vector2(64, 0), new Vector2(166, 26));
            nameText.rectTransform.anchoredPosition = new Vector2(64, 6);
            doingText = Ui.Label("Doing", card, "", 13, Ui.InkSoft, false, TextAnchor.UpperLeft);
            Ui.Place(doingText.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 1), new Vector2(64, 5), new Vector2(160, 22));
            // Level and growth bar.
            var badge = Ui.Panel("Level", card, Ui.Accent, true);
            Ui.Place(badge.rectTransform, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(48, -16), new Vector2(24, 24));
            levelText = Ui.Label("Text", badge.transform, "1", 12, Color.white, true);
            Ui.Stretch(levelText.rectTransform);
            var track = Ui.Panel("XpTrack", card, new Color(0.9f, 0.88f, 0.94f));
            Ui.Place(track.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(64, 10), new Vector2(158, 8));
            xpFill = Ui.Panel("Fill", track.transform, Ui.Accent);
            xpFill.rectTransform.anchorMin = Vector2.zero;
            xpFill.rectTransform.anchorMax = new Vector2(0.1f, 1);
            xpFill.rectTransform.offsetMin = xpFill.rectTransform.offsetMax = Vector2.zero;

            // Bricks you've earned for building.
            var chip = Ui.Panel("Bricks", safe, Ui.Card);
            Ui.Shadow(chip, 0.14f, 4);
            bricksChip = chip.rectTransform;
            Ui.Place(bricksChip, new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, -92), new Vector2(104, 32));
            var brick = Ui.Panel("Icon", chip.transform, Shapes.Hex("#E46F5B"));
            Ui.Place(brick.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(20, 13));
            bricksText = Ui.Label("Count", chip.transform, "0", 14, Ui.Ink, true, TextAnchor.MiddleLeft);
            Ui.Place(bricksText.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(36, 0), new Vector2(64, 28));

            var letter = Ui.Button("Letter", safe, "", Shapes.Hex("#FFF1E0"), Ui.Ink, 13, () => LetterPressed?.Invoke());
            letterButton = (RectTransform)letter.transform;
            Ui.Place(letterButton, new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, -176), new Vector2(150, 40));
            var wish = Ui.Button("Wish", safe, "", Ui.Card, Ui.Ink, 12, ShowGoals);
            wishChip = (RectTransform)wish.transform;
            Ui.Place(wishChip, new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, -132), new Vector2(236, 36));
            var cloud = Ui.Panel("Cloud", wishChip, Shapes.Hex("#B98CFF"), true);
            Ui.Place(cloud.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(16, 16));
            wishText = wish.GetComponentInChildren<Text>();
            wishText.alignment = TextAnchor.MiddleLeft;
            Ui.Stretch(wishText.rectTransform, 34, 8, 2, 2);
            var envelope = Ui.Panel("Envelope", letterButton, Shapes.Hex("#FF7FA6"));
            Ui.Place(envelope.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(26, 18));
            var envelopeText = letter.GetComponentInChildren<Text>();
            envelopeText.text = "A note for you!";
            Ui.Stretch(envelopeText.rectTransform, 40, 6, 2, 2);
            letterButton.gameObject.SetActive(false);

            rightColumn = Ui.Rect("Buttons", safe);
            Ui.Place(rightColumn, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-14, -10), new Vector2(110, 210));
            var walk = Ui.Button("Walk", rightColumn, "Walk", Shapes.Hex("#FF9F5A"), Color.white, 15, () => SetWalking(true));
            Ui.Place((RectTransform)walk.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(0, -156), new Vector2(110, 44));
            BuildWalkUi();
            var follow = Ui.Button("Follow", rightColumn, "Find " + pet.Name, Ui.Card, Ui.Accent, 14, () => FollowPressed?.Invoke());
            Ui.Place((RectTransform)follow.transform, new Vector2(1, 1), new Vector2(1, 1), Vector2.zero, new Vector2(110, 44));
            var build = Ui.Button("Build", rightColumn, "Build", Ui.Accent, Color.white, 15, () => BuildPressed?.Invoke());
            Ui.Place((RectTransform)build.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(0, -52), new Vector2(110, 44));
            var go = Ui.Button("Go", rightColumn, "Go out", Shapes.Hex("#5FAE5A"), Color.white, 15, ToggleMap);
            Ui.Place((RectTransform)go.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(0, -104), new Vector2(110, 44));
        }

        void BuildNeeds()
        {
            var image = Ui.Panel("Needs", safe, Ui.Card);
            Ui.Shadow(image, 0.2f, 8);
            needsPanel = image.rectTransform;
            Ui.Place(needsPanel, new Vector2(0, 0), new Vector2(0, 0), new Vector2(14, 10), new Vector2(456, 76));
            var kinds = Needs.All;
            for (int i = 0; i < kinds.Length; i++)
            {
                int col = i % 3, row = i / 3;
                var cell = Ui.Rect(Needs.Name(kinds[i]), needsPanel);
                Ui.Place(cell, new Vector2(0, 1), new Vector2(0, 1), new Vector2(12 + col * 148, -8 - row * 32), new Vector2(146, 28));
                var label = Ui.Label("Label", cell, Needs.Name(kinds[i]), 13, Ui.Ink, true, TextAnchor.MiddleLeft);
                Ui.Place(label.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(66, 24));
                var track = Ui.Panel("Track", cell, new Color(0.9f, 0.88f, 0.94f));
                Ui.Place(track.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(66, 0), new Vector2(70, 12));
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

        // ---------- Walking with the joystick ----------

        void BuildWalkUi()
        {
            walkUi = Ui.Rect("WalkUi", safe);
            Ui.Stretch(walkUi);
            Stick = Joystick.Build(walkUi);
            var done = Ui.Button("Done", walkUi, "Done", Ui.Card, Ui.Accent, 14, () => SetWalking(false));
            Ui.Place((RectTransform)done.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-14, -10), new Vector2(110, 44));
            var view = Ui.Button("View", walkUi, "First person", Ui.Card, Ui.Ink, 13, () => ViewToggled?.Invoke());
            Ui.Place((RectTransform)view.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-14, -62), new Vector2(110, 40));
            viewText = view.GetComponentInChildren<Text>();
            var use = Ui.Button("Use", walkUi, "", Ui.Accent, Color.white, 15, () => UsePressed?.Invoke());
            useButton = (RectTransform)use.transform;
            Ui.Place(useButton, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-22, 56), new Vector2(150, 64));
            useText = use.GetComponentInChildren<Text>();
            useButton.gameObject.SetActive(false);
            var run = Ui.Button("Run", walkUi, "Run", Shapes.Hex("#FF8A5B"), Color.white, 15, () =>
            {
                Running = !Running;
                runImage.color = Running ? Shapes.Hex("#E4572E") : Shapes.Hex("#FF8A5B");
                runText.text = Running ? "Running!" : "Run";
                RunToggled?.Invoke(Running);
            });
            Ui.Place((RectTransform)run.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-22, 132), new Vector2(120, 50));
            runImage = run.GetComponent<UnityEngine.UI.Image>();
            runText = run.GetComponentInChildren<Text>();
            var hint = Ui.Label("Hint", walkUi, "Drag anywhere to look around", 12, new Color(1, 1, 1, 0.9f));
            Ui.Place(hint.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 6), new Vector2(300, 20));
            walkUi.gameObject.SetActive(false);
        }

        public void SetWalking(bool on)
        {
            if (Walking == on) return;
            Walking = on;
            walkUi.gameObject.SetActive(on);
            needsPanel.gameObject.SetActive(!on);
            rightColumn.gameObject.SetActive(!on);
            if (profile != null) ToggleProfile();
            if (mapPanel != null) ToggleMap();
            CloseRing();
            WalkToggled?.Invoke(on);
        }

        public void PressView() => ViewToggled?.Invoke();

        public void SetViewLabel(bool eyes) => viewText.text = eyes ? "Behind view" : "First person";

        /// Shows the Use button for whatever is close by, or hides it.
        public void SetUse(string title)
        {
            useButton.gameObject.SetActive(title != null);
            if (title != null) useText.text = title.Length > 16 ? title.Substring(0, 15) + "…" : title;
        }

        // ---------- Toasts ----------

        void BuildToast()
        {
            var image = Ui.Panel("Toast", safe, new Color(0.18f, 0.14f, 0.26f, 0.92f));
            toast = image.rectTransform;
            Ui.Place(toast, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -12), new Vector2(380, 48));
            toastText = Ui.Label("Text", toast, "", 14, Color.white, true);
            Ui.Stretch(toastText.rectTransform, 14, 14, 4, 4);
            toast.gameObject.SetActive(false);
        }

        /// A banner across the top for level-ups, firsts and build messages.
        public void ShowToast(string text)
        {
            if (toast.gameObject.activeSelf && Time.time < toastUntil) { toasts.Enqueue(text); return; }
            toastText.text = text;
            toast.gameObject.SetActive(true);
            toast.localScale = Vector3.one * 0.6f;
            toastUntil = Time.time + 3.2f;
        }

        // ---------- Map ----------

        public void CloseSheets()
        {
            if (profile != null) { Destroy(profile.gameObject); profile = null; }
            if (mapPanel != null) ToggleMap();
        }

        public void OpenMap() { if (mapPanel == null) ToggleMap(); }

        void ToggleMap()
        {
            if (mapPanel != null) { Destroy(mapPanel.gameObject); mapPanel = null; return; }
            if (profile != null) ToggleProfile();
            CloseRing();
            var image = Ui.Panel("Map", safe, Ui.Card);
            Ui.Shadow(image, 0.2f, 8);
            mapPanel = image.rectTransform;
            var places = World != null ? World.Places : new List<Outdoors.Place>();
            int rows = (places.Count + 3) / 4;
            Ui.Place(mapPanel, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 10), new Vector2(712, 58 + rows * 50));
            var title = Ui.Label("Title", mapPanel, "Where to?", 17, Ui.Ink, true, TextAnchor.MiddleLeft);
            Ui.Place(title.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, -8), new Vector2(200, 32));
            var next = Unlocks.Next(pet.Progress);
            if (next != null)
            {
                var nextLabel = Ui.Label("Next", mapPanel, "Next up · " + next, 12, Ui.InkSoft, false, TextAnchor.MiddleLeft);
                Ui.Place(nextLabel.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(130, -8), new Vector2(480, 32));
            }
            var close = Ui.Button("Close", mapPanel, "Close", Color.white, Ui.Ink, 13, ToggleMap);
            Ui.Place((RectTransform)close.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-12, -8), new Vector2(74, 32));
            for (int i = 0; i < places.Count; i++)
            {
                var place = places[i];
                bool open = Unlocks.Open(place.Name, pet.Progress);
                var label = open ? place.Name : place.Name + "  · Lv " + Unlocks.LevelFor(place.Name);
                var button = Ui.Button(place.Name, mapPanel, label, !open ? Shapes.Hex("#E4E2EA") : i == 0 ? Shapes.Hex("#FFF1E0") : Color.white, open ? Ui.Ink : Ui.InkSoft, 14, () => { ToggleMap(); GoPressed?.Invoke(place); });
                Ui.Place((RectTransform)button.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(12 + (i % 4) * 172, -48 - (i / 4) * 50), new Vector2(166, 42));
            }
        }

        // ---------- Profile ----------

        /// Tapping the pet card shows who the pet is becoming: personality and skills.
        public void ToggleProfile()
        {
            if (profile != null) { Destroy(profile.gameObject); profile = null; return; }
            if (mapPanel != null) ToggleMap();
            var holder = ScrollSheet("Profile", Ui.Card, 444);
            var p = pet.Progress;
            var title = Ui.Label("Title", holder, pet.Name, 20, Ui.Ink, true, TextAnchor.MiddleLeft);
            Ui.Place(title.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -10), new Vector2(220, 30));
            var sub = Ui.Label("Stage", holder, Progress.StageName(pet.Stage) + "  ·  Level " + p.level + "  ·  " + p.xp + "/" + p.XpToNext + " XP", 13, Ui.InkSoft, false, TextAnchor.MiddleLeft);
            Ui.Place(sub.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -38), new Vector2(320, 20));
            var job = Careers.Current(p);
            var jobText = Ui.Label("Job", holder, job != null
                ? "Job: " + Careers.Title(p) + " (" + job.Name + ")  ·  " + p.careerShifts + "/" + Careers.ShiftsPerPromotion + " great shifts to promotion"
                : pet.Stage >= LifeStage.Teen ? "No job yet. Visit a workplace in town to get one!" : "Can get a job as a teen (level " + Progress.StageStart(LifeStage.Teen) + ").", 12, Ui.Accent, true, TextAnchor.MiddleLeft);
            Ui.Place(jobText.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -58), new Vector2(330, 20));
            var close = Ui.Button("Close", holder, "Close", Color.white, Ui.Ink, 13, ToggleProfile);
            Ui.Place((RectTransform)close.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-12, -10), new Vector2(74, 32));
            var actions = new (string, Action)[] { ("Diary", ShowDiary), ("Goals", ShowGoals), ("Album", ShowAlbum), ("Outfits", ShowOutfits), ("Name", () => AskName(false)) };
            for (int i = 0; i < actions.Length; i++)
            {
                var (label, act) = actions[i];
                var b = Ui.Button(label, holder, label, i == 0 ? Ui.Accent : Shapes.Hex("#F4EFFF"), i == 0 ? Color.white : Ui.Accent, 12, act);
                Ui.Place((RectTransform)b.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(10 + i * 69, 12), new Vector2(65, 38));
            }

            var traitBox = Ui.Panel("Personality", holder, Shapes.Hex("#F4EFFF"));
            Ui.Place(traitBox.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -84), new Vector2(330, 58));
            var character = p.Character;
            var traitName = Ui.Label("Trait", traitBox.transform, character.HasValue ? "Personality: " + Personality.Name(character.Value) : "Personality: still forming", 14, Ui.Accent, true, TextAnchor.MiddleLeft);
            Ui.Place(traitName.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(12, -6), new Vector2(310, 22));
            var traitText = Ui.Label("About", traitBox.transform, character.HasValue ? Personality.Describe(character.Value) : "How you raise " + pet.Name + " will shape who it becomes.", 12, Ui.InkSoft, false, TextAnchor.MiddleLeft);
            Ui.Place(traitText.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(12, -28), new Vector2(310, 22));

            var header = Ui.Label("Skills", holder, "Skills", 15, Ui.Ink, true, TextAnchor.MiddleLeft);
            Ui.Place(header.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -150), new Vector2(200, 22));
            var skills = Personality.Skills;
            for (int i = 0; i < skills.Length; i++)
            {
                var s = skills[i];
                float xp = p.SkillXp(s);
                var row = Ui.Rect(Personality.Name(s), holder);
                Ui.Place(row, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -178 - i * 29), new Vector2(326, 24));
                var label = Ui.Label("Name", row, Personality.Name(s), 13, Ui.Ink, true, TextAnchor.MiddleLeft);
                Ui.Place(label.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(92, 22));
                var track = Ui.Panel("Track", row, new Color(0.9f, 0.88f, 0.94f));
                Ui.Place(track.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(96, 0), new Vector2(170, 12));
                var fill = Ui.Panel("Fill", track.transform, Personality.Tint(s));
                fill.rectTransform.anchorMin = Vector2.zero;
                fill.rectTransform.anchorMax = new Vector2(Mathf.Max(0.05f, Personality.LevelFraction(xp)), 1);
                fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
                var lvl = Ui.Label("Level", row, "Lv " + Personality.Level(xp), 13, Ui.InkSoft, true, TextAnchor.MiddleRight);
                Ui.Place(lvl.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), Vector2.zero, new Vector2(52, 22));
            }
        }

        public RectTransform OpenSheet(string titleText, Color color, float height)
        {
            if (profile != null) ToggleProfile();
            if (mapPanel != null) ToggleMap();
            var content = ScrollSheet("Profile", color, height);
            var title = Ui.Label("Title", content, titleText, 20, Ui.Ink, true, TextAnchor.MiddleLeft);
            Ui.Place(title.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -10), new Vector2(250, 30));
            var close = Ui.Button("Close", content, "Close", Color.white, Ui.Ink, 13, ToggleProfile);
            Ui.Place((RectTransform)close.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-12, -10), new Vector2(74, 32));
            return content;
        }

        /// A sheet on the right side of the screen. Taller content scrolls inside it.
        /// Sets profile to the sheet (so Close removes it) and returns where to put things.
        RectTransform ScrollSheet(string name, Color color, float height)
        {
            var image = Ui.Panel(name, safe, color);
            Ui.Shadow(image, 0.2f, 8);
            profile = image.rectTransform;
            float room = Mathf.Max(200, (safe.rect.height > 1 ? safe.rect.height : 370) - 16);
            float h = Mathf.Min(height, room);
            Ui.Place(profile, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-12, 0), new Vector2(362, h));
            if (height <= h) return profile;
            var view = Ui.Rect("View", profile);
            Ui.Stretch(view);
            view.gameObject.AddComponent<RectMask2D>();
            var content = Ui.Rect("Content", view);
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(0.5f, 1);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(0, height);
            var scroll = profile.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = view;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 20;
            return content;
        }

        /// Every first and milestone, newest first, with the day it happened.
        void ShowAlbum()
        {
            var sheet = OpenSheet("Memories", Shapes.Hex("#FFF9F0"), 440);
            var items = new List<(string, string)>();
            for (int i = pet.Journal.days.Count - 1; i >= 0; i--)
                foreach (var f in pet.Journal.days[i].firsts) items.Add((Journal.Pretty(pet.Journal.days[i].date), f));
            if (items.Count == 0)
            {
                var empty = Ui.Label("Empty", sheet, "Firsts and milestones will be saved here as they happen.", 14, Ui.InkSoft);
                Ui.Place(empty.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300, 60));
                return;
            }
            for (int i = 0; i < items.Count && i < 9; i++)
            {
                var card = Ui.Panel("Memory", sheet, Color.white);
                Ui.Place(card.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -52 - i * 42), new Vector2(334, 38));
                var star = Ui.Panel("Star", card.transform, Shapes.Hex("#FFC93C"), true);
                Ui.Place(star.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(16, 16));
                var text = Ui.Label("Text", card.transform, items[i].Item2, 13, Ui.Ink, true, TextAnchor.MiddleLeft);
                Ui.Place(text.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(34, 0), new Vector2(200, 34));
                var when = Ui.Label("When", card.transform, items[i].Item1, 11, Ui.InkSoft, false, TextAnchor.MiddleRight);
                Ui.Place(when.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-10, 0), new Vector2(100, 34));
            }
        }

        /// Outfits to put on, with the locked ones showing how to get them.
        void ShowOutfits()
        {
            var sheet = OpenSheet(pet.Name + "'s outfits", Ui.Card, 360);
            var all = Wardrobe.All;
            for (int i = 0; i <= all.Count; i++)
            {
                var o = i < all.Count ? all[i] : null;
                bool open = o == null || Wardrobe.Unlocked(o, pet.Progress);
                bool wearing = o == null ? string.IsNullOrEmpty(pet.Progress.outfit) : pet.Progress.outfit == o.Id;
                string label = o == null ? "Nothing" : o.Name;
                var b = Ui.Button(label, sheet, "", wearing ? Ui.Accent : open ? Color.white : new Color(0.93f, 0.92f, 0.96f), Ui.Ink, 12, () =>
                {
                    if (!open) { ShowToast(o.Name + ": " + o.Unlock); return; }
                    pet.Dress(o?.Id);
                    ShowOutfits();
                });
                var rect = (RectTransform)b.transform;
                Ui.Place(rect, new Vector2(0, 1), new Vector2(0, 1), new Vector2(12 + (i % 3) * 114, -52 - (i / 3) * 76), new Vector2(108, 68));
                var name = Ui.Label("Name", rect, label, 13, wearing ? Color.white : open ? Ui.Ink : Ui.InkSoft, true);
                Ui.Place(name.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -12), new Vector2(104, 20));
                var sub = Ui.Label("Sub", rect, wearing ? "Wearing" : open ? "Tap to wear" : o.Unlock, 11, wearing ? Color.white : Ui.InkSoft);
                Ui.Place(sub.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -36), new Vector2(104, 18));
            }
        }

        /// Asks for the pet's name. On first launch it can't be skipped.
        public void AskName(bool firstTime)
        {
            var sheet = OpenSheet(firstTime ? "Welcome home!" : "Rename", Ui.Card, 230);
            if (firstTime) Destroy(sheet.Find("Close").gameObject);
            var prompt = Ui.Label("Prompt", sheet, firstTime ? "Your new baby just arrived. What's its name?" : "What should we call your pet?", 14, Ui.InkSoft);
            Ui.Place(prompt.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -48), new Vector2(330, 40));
            var bg = Ui.Panel("Input", sheet, Shapes.Hex("#F4EFFF"));
            Ui.Place(bg.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -96), new Vector2(300, 50));
            var text = Ui.Label("Text", bg.transform, "", 20, Ui.Ink, true);
            text.supportRichText = false;
            Ui.Stretch(text.rectTransform, 14, 14, 4, 4);
            var placeholder = Ui.Label("Placeholder", bg.transform, "Name", 20, Ui.InkSoft, true);
            Ui.Stretch(placeholder.rectTransform, 14, 14, 4, 4);
            var input = bg.gameObject.AddComponent<InputField>();
            input.textComponent = text;
            input.placeholder = placeholder;
            input.characterLimit = 14;
            input.text = pet.Name;
            var save = Ui.Button("Save", sheet, firstTime ? "That's the one!" : "Save", Ui.Accent, Color.white, 16, () =>
            {
                if (string.IsNullOrWhiteSpace(input.text)) return;
                pet.Rename(input.text);
                ToggleProfile();
                Say(Voice.Speak(pet.Stage, "That's me! I'm " + pet.Name + "!"));
            });
            Ui.Place((RectTransform)save.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 16), new Vector2(220, 46));
        }

        /// Today's wishes, life dreams, and the collection of treasures.
        public void ShowGoals() => ShowGoalsTab(0);

        public void ShowGoalsTab(int tab)
        {
            var tabs = new[] { "Wishes & dreams", "Treasures", "Friends" };
            var sheet = OpenSheet(tabs[tab], Ui.Card, tab == 0 ? 700 : tab == 1 ? 530 : 520);
            for (int i = 0; i < tabs.Length; i++)
            {
                int index = i;
                var b = Ui.Button(tabs[i], sheet, tabs[i], i == tab ? Ui.Accent : Color.white, i == tab ? Color.white : Ui.Ink, 12, () => ShowGoalsTab(index));
                Ui.Place((RectTransform)b.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(14 + i * 112, -46), new Vector2(106, 30));
            }
            var p = pet.Progress;
            float y = -86;
            if (tab == 0)
            {
                Goals.Refresh(p);
                int streak = Daily.CurrentStreak(p);
                Header(sheet, "Today" + (streak > 0 ? "  ·  " + streak + "-day streak" : "") + "  ·  finish all " + Daily.PerDay + " for +" + Daily.StreakReward(streak + 1), ref y);
                foreach (var w in p.wishes)
                {
                    var k = Goals.Kind(w.id);
                    if (k == null) continue;
                    Row(sheet, ref y, k.Text + (k.Count > 1 ? " (" + w.done + "/" + k.Count + ")" : ""), "+25 bricks", Shapes.Hex("#B98CFF"), -1);
                }
                if (p.wishes.Count == 0) Row(sheet, ref y, "All wishes came true today!", "", Shapes.Hex("#7ED07A"), -1);
                y -= 6;
                var weekly = Daily.ThisWeek(p);
                Header(sheet, "This week", ref y);
                Row(sheet, ref y, weekly.Text, p.weeklyDone ? "Done!" : Math.Min(p.weeklyCount, weekly.Target) + "/" + weekly.Target, p.weeklyDone ? Shapes.Hex("#7ED07A") : Shapes.Hex("#6FD3FF"), Math.Min(1f, p.weeklyCount / (float)weekly.Target));
                y -= 6;
                Header(sheet, "Dreams", ref y);
                // Unfinished dreams first, closest to done at the top; finished ones after.
                var dreams = new List<Goals.Dream>(Goals.Dreams);
                dreams.Sort((a, b) =>
                {
                    bool da = p.dreamsDone.Contains(a.Id), db = p.dreamsDone.Contains(b.Id);
                    if (da != db) return da ? 1 : -1;
                    float fa = a.Value(pet) / (float)Mathf.Max(1, a.Target), fb = b.Value(pet) / (float)Mathf.Max(1, b.Target);
                    return fb.CompareTo(fa);
                });
                if (dreams.Count > 9) dreams.RemoveRange(9, dreams.Count - 9);
                foreach (var d in dreams)
                {
                    int v = Mathf.Min(d.Value(pet), d.Target);
                    bool done = p.dreamsDone.Contains(d.Id);
                    Row(sheet, ref y, d.Text, done ? "Done!" : v + "/" + d.Target, done ? Shapes.Hex("#7ED07A") : Shapes.Hex("#FFC93C"), d.Target > 0 ? v / (float)d.Target : 0);
                }
            }
            else if (tab == 2)
            {
                Header(sheet, "Neighbors", ref y);
                foreach (var kind in Friends.All)
                {
                    var f = p.friends?.Find(x => x.id == kind.Id);
                    int pts = f?.points ?? 0;
                    int level = Friends.Level(pts), next = Friends.NextAt(pts);
                    string text = kind.Name + " the " + kind.Species + (pts == 0 ? "  (not met yet)" : "");
                    Row(sheet, ref y, text, pts == 0 ? "Say hi!" : Friends.Levels[level], Shapes.Hex(kind.Fur), next > 0 ? pts / (float)next : 1);
                }
                y -= 6;
                Header(sheet, "Town event this week", ref y);
                var ev = TownEvents.ThisWeek;
                string ribbon = TownEvents.RibbonThisWeek(p);
                Row(sheet, ref y, ev.Name + (TownEvents.Active ? "  (on now!)" : "  (Fri to Sun)"), ribbon != null ? ribbon + " ribbon" : "", Shapes.Hex(ev.Color), -1);
                Row(sheet, ref y, "Gold ribbons won", TownEvents.Golds(p).ToString(), Shapes.Hex("#FFD45C"), -1);
                y -= 6;
                Header(sheet, "Family", ref y);
                var kid = Family.Babies.Find(b => b.Id == p.kid);
                if (kid != null) Row(sheet, ref y, kid.Name + " the " + kid.Species + ", level " + p.kidLevel, "Chapter 2", Shapes.Hex(kid.Fur), Mathf.Min(1, p.kidLevel / 10f));
                else Row(sheet, ref y, p.level >= 10 ? "Visit Little Paws in town to adopt" : "Grow up to level 10 to adopt a little one", "Chapter 1", Shapes.Hex("#FF9DB5"), -1);
                Row(sheet, ref y, "Builder bots", Mathf.Max(1, p.bots) + " of 3", Shapes.Hex("#FFC94A"), -1);
            }
            else
            {
                foreach (var set in Goals.Sets)
                {
                    var items = Goals.Treasures.FindAll(t => t.Set == set);
                    int found = items.FindAll(t => p.collection.Contains(t.Id)).Count;
                    Header(sheet, set + "  " + found + "/" + items.Count, ref y);
                    for (int i = 0; i < items.Count; i++)
                    {
                        var t = items[i];
                        bool have = p.collection.Contains(t.Id);
                        var chip = Ui.Panel(t.Name, sheet, have ? Color.white : new Color(0.94f, 0.93f, 0.97f));
                        Ui.Place(chip.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(14 + i * 67, y), new Vector2(63, 62));
                        var dot = Ui.Panel("Dot", chip.transform, have ? Shapes.Hex(t.Color) : new Color(0.8f, 0.78f, 0.86f), true);
                        Ui.Place(dot.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -6), new Vector2(26, 26));
                        var name = Ui.Label("Name", chip.transform, have ? t.Name : "???", 10, have ? Ui.Ink : Ui.InkSoft, true);
                        Ui.Place(name.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 4), new Vector2(62, 26));
                    }
                    y -= 72;
                }
                var hint = Ui.Label("Hint", sheet, "Treasures turn up on trips outside, at the pond, on hikes and while cooking.", 12, Ui.InkSoft);
                Ui.Place(hint.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 10), new Vector2(330, 34));
            }
        }

        static void Header(RectTransform sheet, string text, ref float y)
        {
            var h = Ui.Label("Header", sheet, text, 14, Ui.Ink, true, TextAnchor.MiddleLeft);
            Ui.Place(h.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, y), new Vector2(320, 22));
            y -= 26;
        }

        static void Row(RectTransform sheet, ref float y, string text, string right, Color color, float fraction)
        {
            var card = Ui.Panel("Row", sheet, Color.white);
            Ui.Place(card.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, y), new Vector2(334, 34));
            var dot = Ui.Panel("Dot", card.transform, color, true);
            Ui.Place(dot.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(14, 14));
            var label = Ui.Label("Text", card.transform, text, 12, Ui.Ink, true, TextAnchor.MiddleLeft);
            Ui.Place(label.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(32, fraction >= 0 ? 4 : 0), new Vector2(230, 22));
            var r = Ui.Label("Right", card.transform, right, 11, Ui.InkSoft, true, TextAnchor.MiddleRight);
            Ui.Place(r.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-10, 0), new Vector2(80, 22));
            if (fraction >= 0)
            {
                var track = Ui.Panel("Track", card.transform, new Color(0.9f, 0.88f, 0.94f));
                Ui.Place(track.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(32, 5), new Vector2(220, 5));
                var fill = Ui.Panel("Fill", track.transform, color);
                fill.rectTransform.anchorMin = Vector2.zero;
                fill.rectTransform.anchorMax = new Vector2(Mathf.Max(0.03f, fraction), 1);
                fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
            }
            y -= 38;
        }

        /// Shows or hides the envelope that means a note is waiting.
        public void SetLetterWaiting(bool waiting) => letterButton.gameObject.SetActive(waiting);

        /// A note, on paper.
        public void ShowLetter(string text)
        {
            var sheet = OpenSheet("A note for you", Shapes.Hex("#FFF6E6"), 380);
            var paper = Ui.Panel("Paper", sheet, Color.white);
            Ui.Place(paper.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -52), new Vector2(330, 310));
            var body = Ui.Label("Text", paper.transform, text, 16, Ui.Ink, false, TextAnchor.UpperLeft);
            Ui.Stretch(body.rectTransform, 18, 18, 18, 18);
            var heart = Ui.Panel("Heart", sheet, Shapes.Hex("#FF7FA6"), true);
            Ui.Place(heart.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-28, 20), new Vector2(22, 22));
        }

        /// The pet's diary: today's entry and the days before, in its own words.
        void ShowDiary()
        {
            if (profile != null) ToggleProfile();
            var image = Ui.Panel("Profile", safe, Shapes.Hex("#FFF9F0"));
            Ui.Shadow(image, 0.2f, 8);
            profile = image.rectTransform;
            Ui.Place(profile, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(362, 420));
            var title = Ui.Label("Title", profile, pet.Name + "'s diary", 20, Ui.Ink, true, TextAnchor.MiddleLeft);
            Ui.Place(title.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -10), new Vector2(240, 30));
            var close = Ui.Button("Close", profile, "Close", Color.white, Ui.Ink, 13, ToggleProfile);
            Ui.Place((RectTransform)close.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-12, -10), new Vector2(74, 32));
            var today = pet.Journal.Today;
            var days = pet.Journal.days;
            float y = -52;
            for (int i = days.Count - 1; i >= 0 && i >= days.Count - 4; i--)
            {
                var day = days[i];
                var when = Ui.Label("When", profile, Journal.Pretty(day.date), 13, Ui.Accent, true, TextAnchor.MiddleLeft);
                Ui.Place(when.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, y), new Vector2(320, 20));
                var text = Ui.Label("Entry", profile, Journal.Write(day, pet.Stage, day == today ? pet.Needs : null), 13, Ui.Ink, false, TextAnchor.UpperLeft);
                Ui.Place(text.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, y - 22), new Vector2(326, 64));
                y -= 92;
            }
        }

        /// True when no sheet or menu is open, so a system prompt won't interrupt anything.
        public bool IsCalm => profile == null && mapPanel == null && !RingOpen;

        /// Hides the play HUD while building.
        public void SetPlayVisible(bool on)
        {
            needsPanel.gameObject.SetActive(on);
            rightColumn.gameObject.SetActive(on);
            if (!on && mapPanel != null) ToggleMap();
            if (!on && profile != null) ToggleProfile();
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
            if (needsPanel.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(needsPanel, screen, null)) return true;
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
            nameText.text = pet.Name + "  ·  " + Progress.StageName(pet.Stage);
            nameText.fontSize = nameText.text.Length > 20 ? 13 : nameText.text.Length > 15 ? 15 : 19;
            doingText.text = pet.Doing;
            levelText.text = pet.Progress.level.ToString();
            xpFill.rectTransform.anchorMax = new Vector2(Mathf.Lerp(xpFill.rectTransform.anchorMax.x, Mathf.Max(0.04f, pet.Progress.XpFraction), Time.deltaTime * 5), 1);
            bricksText.text = pet.Progress.bricks.ToString();
            var firstWish = pet.Progress.wishes != null && pet.Progress.wishes.Count > 0 ? Goals.Kind(pet.Progress.wishes[0].id) : null;
            wishChip.gameObject.SetActive(firstWish != null && rightColumn.gameObject.activeSelf && !Walking);
            if (firstWish != null)
            {
                int left = pet.Progress.wishes.Count, streak = Daily.CurrentStreak(pet.Progress);
                wishText.text = pet.Name + " " + firstWish.Text.Substring(0, 1).ToLowerInvariant() + firstWish.Text.Substring(1) + (left > 1 ? "  (+" + (left - 1) + ")" : "") + (streak > 0 ? "  · streak " + streak : "");
            }

            if (toast.gameObject.activeSelf)
            {
                toast.localScale = Vector3.Lerp(toast.localScale, Vector3.one, Time.deltaTime * 14);
                if (Time.time > toastUntil)
                {
                    if (toasts.Count > 0) { toastUntil = 0; toast.gameObject.SetActive(false); ShowToast(toasts.Dequeue()); }
                    else toast.gameObject.SetActive(false);
                }
            }

            // The bubble floats above the pet's head.
            if (bubble.gameObject.activeSelf)
            {
                if (Time.time > bubbleUntil) bubble.gameObject.SetActive(false);
                var screen = cam.WorldToScreenPoint(pet.transform.position + Vector3.up * (pet.HeadHeight + 0.5f));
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
