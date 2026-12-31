using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketPet
{
    /// The front of a safe with your ear against it. Turn the dial with a finger: a wheel inside drops with a heavier
    /// click when it's on its number, and the needle jumps. Hold it there and it sets. Three of them and it's open.
    public class SafePanel : MonoBehaviour
    {
        class Knob : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
        {
            public SafePanel Panel; float was;
            float Angle(PointerEventData e) { RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform.parent, e.position, e.pressEventCamera, out var p); p -= ((RectTransform)transform).anchoredPosition; return Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg; }
            public void OnPointerDown(PointerEventData e) { was = Angle(e); Panel.held = true; }
            public void OnPointerUp(PointerEventData e) => Panel.held = false;
            public void OnDrag(PointerEventData e) { float a = Angle(e); Panel.Turn(Mathf.DeltaAngle(was, a)); was = a; }
        }

        /// The stock circle is stretched from its corners, so anything big comes out square: a true one for the dial.
        static Sprite round;
        internal static void Round(Image i)
        {
            if (round == null)
            {
                const int n = 512; var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp }; var px = new Color32[n * n];
                for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float dx = x + 0.5f - n / 2, dy = y + 0.5f - n / 2; px[y * n + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(n / 2 - 1 - Mathf.Sqrt(dx * dx + dy * dy)))); }
                tex.SetPixels32(px); tex.Apply(false, true); round = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect);
            }
            i.sprite = round; i.type = Image.Type.Simple;
        }

        static SafePanel open; public static bool IsOpen => open != null;
        Life life; Action done; RectTransform dial, needle; readonly Image[] lamps = new Image[3]; readonly int[] numbers = new int[3]; int set; float angle, needleNow, still, ending = -1, lastTurn; int lastTick; bool held; Text mark;

        public static void Open(Life life, Action done)
        {
            var layer = life.Hud.OpenOverlay("The safe"); var shade = Ui.Panel("Shade", layer, new Color(0.01f, 0.01f, 0.01f, 0.6f)); shade.sprite = null; Ui.Stretch(shade.rectTransform); shade.gameObject.AddComponent<Button>().onClick.AddListener(life.Hud.CloseModal);
            var p = layer.gameObject.AddComponent<SafePanel>(); open = p; p.life = life; p.done = done; var mid = new Vector2(0.5f, 0.5f);
            for (int i = 0; i < 3; i++) do p.numbers[i] = UnityEngine.Random.Range(8, 93); while (i > 0 && Mathf.Abs(Mathf.DeltaAngle(p.numbers[i] * 3.6f, p.numbers[i - 1] * 3.6f)) < 50);
            var door = Ui.Panel("Door", layer, new Color(0.16f, 0.19f, 0.18f)); Ui.Place(door.rectTransform, mid, mid, Vector2.zero, new Vector2(1000, 800)); Ui.Shadow(door, 0.5f, 18);
            var edge = Ui.Panel("Edge", door.transform, new Color(0.72f, 0.57f, 0.28f, 0.55f)); Ui.Stretch(edge.rectTransform, 22, 22, 22, 22); edge.raycastTarget = false; var inner = Ui.Panel("Inner", door.transform, new Color(0.13f, 0.155f, 0.15f)); Ui.Stretch(inner.rectTransform, 27, 27, 27, 27); inner.raycastTarget = false;
            foreach (var (x, y) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) }) { var b = Ui.Panel("Bolt", door.transform, new Color(0.62f, 0.5f, 0.27f), true); b.raycastTarget = false; Ui.Place(b.rectTransform, mid, mid, new Vector2(x * 440, y * 340), new Vector2(44, 44)); Ui.Shadow(b, 0.5f, 4); }
            // The dial: a hundred lines, a number every ten.
            var rim = Ui.Panel("Rim", door.transform, new Color(0.7f, 0.72f, 0.74f), true); Round(rim); rim.raycastTarget = false; Ui.Place(rim.rectTransform, mid, mid, new Vector2(-130, -10), new Vector2(620, 620)); Ui.Shadow(rim, 0.6f, 12);
            var face = Ui.Panel("Dial", door.transform, new Color(0.055f, 0.06f, 0.065f), true); Round(face); Ui.Place(face.rectTransform, mid, mid, new Vector2(-130, -10), new Vector2(580, 580)); p.dial = face.rectTransform; face.gameObject.AddComponent<Knob>().Panel = p;
            for (int i = 0; i < 100; i++)
            {
                float a = i * 3.6f; bool ten = i % 10 == 0, five = i % 5 == 0; var t = Ui.Panel("Line", face.transform, new Color(0.95f, 0.95f, 0.92f, ten ? 1 : 0.75f)); t.sprite = null; t.raycastTarget = false; float len = ten ? 40 : five ? 30 : 20; var dir = Quaternion.Euler(0, 0, -a) * Vector2.up;
                Ui.Place(t.rectTransform, mid, mid, (Vector2)dir * (276 - len / 2), new Vector2(ten ? 6 : 3, len)); t.rectTransform.localRotation = Quaternion.Euler(0, 0, -a);
                if (ten) { var n = Ui.Label("Number", face.transform, i.ToString(), 44, new Color(0.95f, 0.95f, 0.92f), true); n.raycastTarget = false; Ui.Place(n.rectTransform, mid, mid, (Vector2)dir * 204, new Vector2(90, 60)); n.rectTransform.localRotation = Quaternion.Euler(0, 0, -a); }
            }
            var knob = Ui.Panel("Grip", face.transform, new Color(0.78f, 0.79f, 0.8f), true); Round(knob); knob.raycastTarget = false; Ui.Place(knob.rectTransform, mid, mid, Vector2.zero, new Vector2(270, 270)); Ui.Shadow(knob, 0.6f, 9);
            for (int i = 0; i < 24; i++) { var g = Ui.Panel("Groove", knob.transform, new Color(0, 0, 0, 0.28f)); g.sprite = null; g.raycastTarget = false; var dir = Quaternion.Euler(0, 0, i * 15) * Vector2.up; Ui.Place(g.rectTransform, mid, mid, (Vector2)dir * 118, new Vector2(6, 30)); g.rectTransform.localRotation = Quaternion.Euler(0, 0, i * 15); }
            var cap = Ui.Panel("Cap", knob.transform, new Color(0.66f, 0.67f, 0.69f), true); Round(cap); cap.raycastTarget = false; Ui.Place(cap.rectTransform, mid, mid, Vector2.zero, new Vector2(150, 150));
            var point = Ui.Panel("Pointer", door.transform, new Color(0.93f, 0.33f, 0.24f)); point.raycastTarget = false; Ui.Place(point.rectTransform, mid, mid, new Vector2(-130, 306), new Vector2(16, 46));
            // What you hear: a needle that jumps, and a lamp for every wheel that's set.
            var gauge = Ui.Panel("Gauge", door.transform, new Color(0.93f, 0.9f, 0.82f)); gauge.raycastTarget = false; Ui.Place(gauge.rectTransform, mid, mid, new Vector2(345, 120), new Vector2(230, 180)); Ui.Shadow(gauge, 0.4f, 6);
            for (int i = 0; i <= 8; i++) { var l = Ui.Panel("Mark", gauge.transform, i > 6 ? new Color(0.8f, 0.2f, 0.15f) : new Color(0.15f, 0.15f, 0.15f)); l.sprite = null; l.raycastTarget = false; float a = 56 - i * 14; var dir = Quaternion.Euler(0, 0, a) * Vector2.up; Ui.Place(l.rectTransform, new Vector2(0.5f, 0), mid, new Vector2(0, 26) + (Vector2)dir * 118, new Vector2(5, 20)); l.rectTransform.localRotation = Quaternion.Euler(0, 0, a); }
            var nd = Ui.Panel("Needle", gauge.transform, new Color(0.75f, 0.14f, 0.1f)); nd.sprite = null; nd.raycastTarget = false; Ui.Place(nd.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 26), new Vector2(5, 112)); p.needle = nd.rectTransform;
            for (int i = 0; i < 3; i++) { var ring = Ui.Panel("Lamp ring", door.transform, new Color(0.62f, 0.5f, 0.27f), true); ring.raycastTarget = false; Ui.Place(ring.rectTransform, mid, mid, new Vector2(275 + i * 70, -40), new Vector2(56, 56)); p.lamps[i] = Ui.Panel("Lamp", ring.transform, new Color(0.1f, 0.13f, 0.1f), true); p.lamps[i].raycastTarget = false; Ui.Stretch(p.lamps[i].rectTransform, 7, 7, 7, 7); }
            p.mark = Ui.Label("Number now", door.transform, "0", 84, new Color(0.93f, 0.8f, 0.5f), true); p.mark.raycastTarget = false; Ui.Place(p.mark.rectTransform, mid, mid, new Vector2(345, -160), new Vector2(230, 110));
        }

        float Off => Mathf.Abs(Mathf.DeltaAngle(angle, numbers[set] * 3.6f)) / 3.6f;

        void Turn(float by)
        {
            if (ending >= 0) return; angle = Mathf.Repeat(angle + by, 360); lastTurn = Time.unscaledTime; int tick = Mathf.RoundToInt(angle / 3.6f) % 100; if (tick == lastTick) return;
            lastTick = tick; mark.text = tick.ToString(); bool on = set < 3 && tick == numbers[set]; AirSounds.Under(on ? "safe_clunk" : "safe_tick", on ? 1 : 0.35f); if (on) Life.Buzz();
        }

        /// For the test tour: turn it like a careful finger would.
        public static bool Feel(float speed) { if (open == null || open.set >= 3) return false; float left = Mathf.DeltaAngle(open.angle, open.numbers[open.set] * 3.6f); if (Mathf.Abs(left) > 0.3f) open.Turn(Mathf.Clamp(left, -speed, speed)); return true; }

        void Update()
        {
            float dt = Time.unscaledDeltaTime; dial.localRotation = Quaternion.Euler(0, 0, angle); float near = set < 3 ? Mathf.Exp(-Off * Off / 7) : 1;
            needleNow = Mathf.Lerp(needleNow, Mathf.Clamp01(near * 0.95f + 0.05f + Mathf.PerlinNoise(Time.unscaledTime * 6, 0) * 0.07f), 1 - Mathf.Exp(-dt * 11)); needle.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(56, -56, needleNow));
            for (int i = 0; i < 3; i++) lamps[i].color = Color.Lerp(lamps[i].color, i < set ? new Color(0.3f, 0.95f, 0.5f) : new Color(0.1f, 0.13f, 0.1f), dt * 8);
            if (ending >= 0) { ending += dt; if (ending > 0.7f) { var go = done; ending = -100; life.Hud.CloseModal(); go(); } return; }
            if (set < 3 && Off < 0.75f && Time.unscaledTime - lastTurn > 0.12f) still += dt; else still = 0;
            if (still < 0.45f) return; still = 0; set++; AirSounds.Under("latch", 0.9f); Life.Buzz(); if (set == 3) ending = 0;
        }

        void OnDestroy() { if (open == this) open = null; }
    }

    /// A page held up close: typed paper with a picture clipped to it, or one of the photos from below.
    public class PaperPanel : MonoBehaviour
    {
        static PaperPanel open; public static bool IsOpen => open != null; RectTransform page; float age;

        /// picture: 1 to 8 the photo of that level on its own, 10 and up a picture clipped to the page, -1 none.
        public static void Open(Life life, string title, string date, string text, string foot, int picture)
        {
            var layer = life.Hud.OpenOverlay("A page"); var shade = Ui.Panel("Shade", layer, new Color(0.02f, 0.02f, 0.02f, 0.55f)); shade.sprite = null; Ui.Stretch(shade.rectTransform); shade.gameObject.AddComponent<Button>().onClick.AddListener(life.Hud.CloseModal);
            var p = layer.gameObject.AddComponent<PaperPanel>(); open = p; var mid = new Vector2(0.5f, 0.5f); bool photo = picture >= 1 && picture <= 8; var ink = new Color(0.16f, 0.14f, 0.12f);
            var paper = Ui.Panel("Paper", layer, photo ? new Color(0.97f, 0.96f, 0.92f) : new Color(0.93f, 0.89f, 0.78f)); paper.sprite = null; paper.raycastTarget = false; Ui.Place(paper.rectTransform, mid, mid, Vector2.zero, photo ? new Vector2(900, 790) : new Vector2(picture >= 10 ? 1240 : 860, 830)); Ui.Shadow(paper, 0.5f, 14); p.page = paper.rectTransform;
            RawImage Pic(Transform on, string file, Vector2 at, Vector2 size) { var tex = Resources.Load<Texture2D>("PocketPet/UnderPhotos/" + file); var g = new GameObject("Picture", typeof(RectTransform)); g.transform.SetParent(on, false); var r = g.AddComponent<RawImage>(); r.texture = tex; r.raycastTarget = false; if (tex == null) r.color = new Color(0.4f, 0.36f, 0.3f); Ui.Place(r.rectTransform, mid, mid, at, size); return r; }
            if (photo)
            {
                Pic(paper.transform, "level" + picture, new Vector2(0, 55), new Vector2(820, 590)); var note = Ui.Label("Note", paper.transform, foot, 34, new Color(0.13f, 0.17f, 0.36f), false); note.fontStyle = FontStyle.Italic; note.raycastTarget = false; Ui.Place(note.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 34), new Vector2(820, 60)); return;
            }
            for (int i = 0; i < 2; i++) { var stain = Ui.Panel("Stain", paper.transform, new Color(0.5f, 0.33f, 0.12f, 0.055f), true); SafePanel.Round(stain); stain.raycastTarget = false; Ui.Place(stain.rectTransform, new Vector2(1, 0), mid, new Vector2(-130 + i * 8, 120), Vector2.one * (170 - i * 34)); }
            float left = 70, wide = picture >= 10 ? 640 : 720; var tl = new Vector2(0, 1);
            var head = Ui.Label("Title", paper.transform, title, 38, ink, true, TextAnchor.UpperLeft); head.raycastTarget = false; Ui.Place(head.rectTransform, tl, tl, new Vector2(left, -58), new Vector2(wide, 100)); var rule = Ui.Panel("Rule", paper.transform, new Color(0.16f, 0.14f, 0.12f, 0.6f)); rule.sprite = null; rule.raycastTarget = false; Ui.Place(rule.rectTransform, tl, tl, new Vector2(left, -156), new Vector2(wide, 3));
            var body = Ui.Label("Body", paper.transform, text, 29, ink, false, TextAnchor.UpperLeft); body.raycastTarget = false; body.lineSpacing = 1.12f; Ui.Place(body.rectTransform, tl, tl, new Vector2(left, -186), new Vector2(wide, 540));
            var end = Ui.Label("Foot", paper.transform, foot, 25, new Color(0.45f, 0.12f, 0.1f), true, TextAnchor.LowerLeft); end.raycastTarget = false; Ui.Place(end.rectTransform, Vector2.zero, Vector2.zero, new Vector2(left, 42), new Vector2(wide, 44));
            if (picture < 10) return;
            var card = Ui.Panel("Print", paper.transform, new Color(0.98f, 0.97f, 0.94f)); card.sprite = null; card.raycastTarget = false; Ui.Place(card.rectTransform, new Vector2(1, 1), mid, new Vector2(-268, -290), new Vector2(430, 370)); card.rectTransform.localRotation = Quaternion.Euler(0, 0, -4); Ui.Shadow(card, 0.35f, 7); Pic(card.transform, picture >= 20 ? "level" + (picture - 20) : "story" + (picture - 10), new Vector2(0, 14), new Vector2(390, 281));
            var clip = Ui.Panel("Clip", paper.transform, new Color(0.62f, 0.64f, 0.67f)); clip.raycastTarget = false; Ui.Place(clip.rectTransform, new Vector2(1, 1), mid, new Vector2(-290, -98), new Vector2(26, 84)); clip.rectTransform.localRotation = Quaternion.Euler(0, 0, -4);
        }

        void Update() { age += Time.unscaledDeltaTime; if (page == null) return; float k = 1 - Mathf.Pow(1 - Mathf.Clamp01(age / 0.22f), 3); page.localScale = Vector3.one * Mathf.Lerp(0.82f, 1, k); page.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(-7, -0.7f, k)); }
        void OnDestroy() { if (open == this) open = null; }
    }
}
