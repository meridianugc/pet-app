using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// The screen while you wear the suit: Splinters under the thumb with one mark for each that's ready, up and down
    /// beside it, one dial with your speed, height and the heat round it, and the way home (or to the next raft) at
    /// the top. In the helmet there's the edge of the visor too, that glows as the cell heats up and cracks when you hit things.
    public partial class Life
    {
        RectTransform suitUi, suitArrow; Text suitMph, suitFeet; Image suitHeat, suitHeatBack, suitGoArt, suitFireImg, suitUpImg, suitDownImg, suitFill; Image hushImg, dawnImg; Button suitDoor; GameObject visorUi; VisorArt visorRim, visorCracks; readonly Image[] suitPips = new Image[24]; readonly List<Image> suitMarksUi = new List<Image>(); RectTransform suitAimDot;
        int suitWay = 1; Image strikeImg, guardImg, lanceImg, strikeArt, lanceFill, flareFill, hullRing, houndRing, houndRingBack; readonly List<Image> shotMarks = new List<Image>(); float suitMphShown, suitFeetShown;

        void BuildSuitHud()
        {
            Hud.SetFight(true); if (suitUi == null) MakeSuitHud(); suitUi.gameObject.SetActive(true); suitMphShown = 0; suitFeetShown = suitFly.Pos.y * 3.28f; suitDoor.gameObject.SetActive(false);
        }

        void MakeSuitHud()
        {
            var mid = new Vector2(0.5f, 0.5f); suitUi = Ui.Rect("Suit", Hud.Safe); Ui.Stretch(suitUi);
            // The visor goes over the whole screen, under everything else, past the safe edges.
            visorUi = Ui.Rect("Visor", Hud.Safe.parent).gameObject; var full = (RectTransform)visorUi.transform; Ui.Stretch(full); full.SetAsFirstSibling(); Ui.OwnSheet(full); visorUi.GetComponent<GraphicRaycaster>().enabled = false;
            VisorArt Art(string name, VisorArt.Kind kind) { var r = Ui.Rect(name, full); Ui.Stretch(r); var v = r.gameObject.AddComponent<VisorArt>(); v.What = kind; v.raycastTarget = false; return v; }
            Art("Frame", VisorArt.Kind.Frame).color = new Color(0.02f, 0.022f, 0.028f, 1); visorRim = Art("Rim", VisorArt.Kind.Rim); visorCracks = Art("Cracks", VisorArt.Kind.Cracks); visorCracks.color = new Color(1, 1, 1, 0); Ui.OwnSheet(visorRim); Ui.OwnSheet(visorCracks);

            void Hold(string icon, float x, float y, float r, System.Action<bool> on, out Image img)
            {
                var b = Hud.RoundButton(suitUi, icon, HudDark, Color.white, r * 2, null, out img); AtCorner(img, x, y, r); var h = b.gameObject.AddComponent<HoldButton>(); h.Changed = on; h.Dragged = SuitLookBy;
            }
            Hold("up", 258, 270, 68, d => suitUpHeld = d, out suitUpImg); Hold("up", 300, 97, 60, d => suitDownHeld = d, out suitDownImg); suitDownImg.transform.Find("Icon").localRotation = Quaternion.Euler(0, 0, 180);
            Hold("crosshair", 97, 150, 82, PressSplinters, out suitFireImg);
            for (int i = 0; i < suitPips.Length; i++) { bool more = i >= 12; float a = (90 - (i % 12 + (more ? 0.5f : 0)) * 30) * Mathf.Deg2Rad; suitPips[i] = RoundPart("Ready", suitFireImg.transform, Hud.Gold, 13, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (more ? 84 : 69)); if (more && SplinterMost <= 12) suitPips[i].enabled = false; }
            Hud.RoundButton(suitUi, "camera", HudDark, Color.white, 100, () => SuitView(!suitInside), out var cam); AtCorner(cam, 97, 480, 46);
            // Hands, shield and flares, and the Lance, with a ring that fills while they come back.
            Hold("fist", 440, 97, 62, PressStrike, out strikeImg); strikeArt = strikeImg.transform.Find("Icon").GetComponent<Image>(); Hold("shield", 97, 345, 58, PressGuard, out guardImg); Hold("lance", 237, 415, 56, d => { if (d) FireLance(); }, out lanceImg);
            // A suit that can go out like a lamp has that where the others have the Lance.
            Hud.RoundButton(suitUi, "moon", HudDark, Color.white, 112, SuitHush, out hushImg); AtCorner(hushImg, 237, 415, 56);
            Hud.RoundButton(suitUi, "sun", HudDark, Color.white, 112, SuitDawn, out dawnImg); AtCorner(dawnImg, 237, 415, 56); hushImg.gameObject.SetActive(false); dawnImg.gameObject.SetActive(false);
            Image Fill(Image on, float size) { var r = RingPart("Ready ring", on.transform, Hud.Gold, size, 0.07f); r.type = Image.Type.Filled; r.fillMethod = Image.FillMethod.Radial360; r.fillOrigin = (int)Image.Origin360.Top; return r; } lanceFill = Fill(lanceImg, 108); flareFill = Fill(guardImg, 112);
            houndRingBack = RingPart("Hound back", suitUi, new Color(0, 0, 0, 0.3f), 104, 0.05f); houndRing = Fill(houndRingBack, 104); houndRing.color = Hud.Coral; houndRingBack.transform.SetAsFirstSibling(); houndRingBack.gameObject.SetActive(false);
            suitDoor = Hud.RoundButton(suitUi, "door", Hud.Mint, Hud.Ink, 108, LeaveSuit, out var door); AtCorner(door, 420, 255, 54);

            // Speed in the middle, height under it, heat around both.
            var bg = Ui.Panel("Dial", suitUi, new Color(0.07f, 0.075f, 0.09f, 0.82f), true); bg.type = Image.Type.Simple; bg.raycastTarget = false; Ui.Shadow(bg, 0.25f, 5); Ui.OwnSheet(bg); Ui.Place(bg.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(26, -20), new Vector2(196, 196));
            suitHeatBack = RingPart("Heat ring", bg.transform, new Color(1, 1, 1, 0.13f), 184, 0.1f); suitHeat = RingPart("Heat", bg.transform, Hud.Gold, 184, 0.1f);
            foreach (var r in new[] { suitHeatBack, suitHeat }) { r.fillOrigin = (int)Image.Origin360.Bottom; r.rectTransform.localRotation = Quaternion.Euler(0, 0, -45); r.fillAmount = 0.75f; }
            hullRing = RingPart("Plates", bg.transform, new Color(1, 1, 1, 0.75f), 156, 0.05f); hullRing.fillOrigin = (int)Image.Origin360.Bottom; hullRing.rectTransform.localRotation = Quaternion.Euler(0, 0, -45); hullRing.fillAmount = 0.75f;
            Text Line(string name, int size, Color c, float y) { var t = Ui.Label(name, bg.transform, "0", size, c, true); Ui.Place(t.rectTransform, mid, mid, new Vector2(0, y), new Vector2(150, size + 14)); return t; }
            suitMph = Line("Speed", 58, Color.white, 14); suitFeet = Line("Height", 26, new Color(1, 0.82f, 0.5f), -32); var flame = Hud.Art(bg.transform, Icons.Get("up"), new Vector2(0, -74), 26); flame.color = new Color(1, 1, 1, 0.5f);

            // The way: home, the rafts, or the Hound. A tap changes which.
            Hud.RoundButton(suitUi, "home", HudDark, Color.white, 104, () => suitWay = (suitWay + 1) % 3, out var ring); ring.type = Image.Type.Simple; Ui.Place(ring.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -22), new Vector2(104, 104)); suitGoArt = ring.transform.Find("Icon").GetComponent<Image>();
            suitArrow = Ui.Rect("Arrow", ring.transform); Ui.Place(suitArrow, mid, mid, Vector2.zero, new Vector2(104, 104)); var tip = Hud.Art(suitArrow, Icons.Get("play1"), new Vector2(0, 47), 40); tip.color = Hud.Gold; tip.rectTransform.localRotation = Quaternion.Euler(0, 0, 90);

            var dot = RingPart("Aim", suitUi, new Color(1, 1, 1, 0.8f), 26, 0.16f); suitAimDot = dot.rectTransform; suitAimDot.SetAsFirstSibling();
            for (int i = 0; i < 24; i++) { var m = RingPart("Lock", suitUi, Hud.Gold, 74, 0.09f); m.transform.SetAsFirstSibling(); RoundPart("Dot", m.transform, Hud.Gold, 9, Vector2.zero); m.gameObject.SetActive(false); suitMarksUi.Add(m); }
        }

        void HideSuitHud()
        {
            suitUpHeld = suitDownHeld = false; if (suitUi != null) suitUi.gameObject.SetActive(false); if (visorUi != null) visorUi.SetActive(false); SuitWayOff(); Hud.SetFight(false);
        }

        /// Jets out, or in again.
        void SuitHush()
        {
            var f = suitFly; if (!suitOn || !f.Hush || f.Locked) return; f.Quiet = !f.Quiet; Haptics.Hit(0.4f); PlayClip(AirSounds.Clip(f.Quiet ? "under_hiss" : "suit_light"), f.Quiet ? 0.35f : 0.6f);
            if (f.Quiet && Save.First("hush")) Hud.Say("Jets out. It glides, and nobody hears it. Look down to go faster.", Hud.Gold, 4);
        }

        static readonly Color SuitCool = Shapes.Hex("#FFC36B"), SuitHot = Shapes.Hex("#FF4B2B");

        void SuitHudTick(float dt)
        {
            Hud.SetFight(true); if (suitUi == null) return; var f = suitFly; float k = 1 - Mathf.Exp(-dt * 10);
            suitMphShown = Mathf.Lerp(suitMphShown, f.Speed * SuitFlight.ToMph, k); suitFeetShown = Mathf.Lerp(suitFeetShown, Mathf.Max(0, f.Pos.y - (f.Aloft ? 0 : f.Pos.y - flyGround)) * 3.28f, k); if (f.Swim) suitFeetShown = SeaDeep * 3.28f; Show(suitMph, Mathf.RoundToInt(suitMphShown)); int feet = Mathf.RoundToInt(suitFeetShown); Show(suitFeet, feet > 200 ? feet / 10 * 10 : feet);
            bool blink = Mathf.Repeat(Time.time, 0.36f) < 0.18f; var hot = f.Locked ? blink ? SuitHot : Color.white : Color.Lerp(SuitCool, SuitHot, Mathf.InverseLerp(0.45f, 0.95f, f.Heat)); float fill = Mathf.Round(f.Heat * 200) / 200 * 0.75f;
            if (suitHeat.fillAmount != fill) suitHeat.fillAmount = fill; if (suitHeat.color != hot) suitHeat.color = hot;
            void Paint(Image i, bool on) { var c = on ? new Color(1, 0.66f, 0.28f, 0.9f) : HudDark; if (i.color != c) i.color = c; }
            Paint(suitUpImg, suitUpHeld); Paint(suitDownImg, suitDownHeld); Paint(suitFireImg, suitAiming); On(suitDownImg.gameObject, f.Aloft); On(lanceImg.gameObject, !f.Hush && !SuitNow.Swims && !SuitNow.Dawn); On(dawnImg.gameObject, SuitNow.Dawn); if (SuitNow.Dawn) { var dc = DawnReady ? Color.Lerp(HudDark, new Color(1, 0.72f, 0.3f, 0.95f), 0.35f + 0.65f * f.Heat) : HudDark; if (dawnImg.color != dc) dawnImg.color = dc; } On(hushImg.gameObject, f.Hush); if (f.Hush) { var hc = f.Quiet ? new Color(0.42f, 0.55f, 0.95f, 0.95f) : HudDark; if (hushImg.color != hc) hushImg.color = hc; } On(suitDoor.gameObject, SuitDoorOk());
            for (int i = 0; i < suitPips.Length; i++) { var c = i < Mathf.FloorToInt(splinters + 0.001f) ? Hud.Gold : new Color(1, 1, 1, 0.16f); if (suitPips[i].color != c) suitPips[i].color = c; }

            var next = suitWay == 1 ? NextRaft() : null; bool dog = suitWay == 2; var goal = WingsOn && goalAt != null ? goalAt.Value : dog ? hound != null ? houndAt : HoundDen : next != null ? next.At : suitDown ? Lab.Mouth : suitHome; bool sent = SuitWay(out var wayAt, out _, out _); if (sent) goal = wayAt; else if (SuitWestern) goal = CloudGate(true); var pic = Icons.Get(WingsOn && goalAt != null ? "aim" : sent ? "pin" : SuitWestern ? "home" : dog ? "hound" : next != null ? "aim" : "home"); if (suitGoArt.sprite != pic) suitGoArt.sprite = pic; var to = Flat(goal - f.Pos);
            suitArrow.localRotation = Quaternion.Slerp(suitArrow.localRotation, Quaternion.Euler(0, 0, -Mathf.DeltaAngle(suitYaw, Quaternion.LookRotation(to.sqrMagnitude > 1 ? to : Vector3.forward).eulerAngles.y)), 1 - Mathf.Exp(-dt * 8));

            SuitWayTick(dt); FightHud();
            for (int i = 0; i < suitMarksUi.Count; i++)
            {
                var m = suitMarksUi[i]; bool on = i < locked.Count && locked[i].Alive; Vector2 at = default; if (on) { var sp = Rig.Cam.WorldToScreenPoint(locked[i].At); on = sp.z > 0 && RectTransformUtility.ScreenPointToLocalPointInRectangle(suitUi, sp, null, out at); } On(m.gameObject, on); if (!on) continue;
                m.rectTransform.anchoredPosition = at; float since = Time.time - lockedAt[i]; m.rectTransform.localScale = Vector3.one * Mathf.Lerp(2.1f, 1, Mathf.Clamp01(since / 0.14f));
            }
            if (visorUi.activeSelf)
            {
                var rim = Color.Lerp(new Color(1, 0.66f, 0.3f, 0.35f), new Color(1, 0.32f, 0.14f, 1), f.Heat); if (f.Locked && blink) rim = new Color(1, 0.9f, 0.8f, 1); rim = Ui.Ease(visorRim.color, rim, k); if (visorRim.color != rim) visorRim.color = rim;
                var cr = new Color(1, 1, 1, Mathf.Round(Mathf.Clamp01(suitCrack * 1.3f) * 40) / 40 * 0.8f); if (visorCracks.color != cr) visorCracks.color = cr; On(visorCracks.gameObject, cr.a > 0.01f);
            }
        }

        /// The hands' button shows what a tap does right now; the rings show what's ready; and round the Hound, how much of it is left.
        void FightHud()
        {
            bool wreckComing = thrown.Exists(h => h.Flung && (h.T.position - suitFly.Pos).sqrMagnitude < 45 * 45), blink = Mathf.Repeat(Time.time, 0.2f) < 0.1f; var pic = Icons.Get(hefted != null ? "aim" : wreckComing || Liftable(out _, out _) ? "grab" : "fist"); if (strikeArt.sprite != pic) strikeArt.sprite = pic;
            void Paint(Image i, Color c) { if (i.color != c) i.color = c; } var on = new Color(1, 0.66f, 0.28f, 0.9f); Paint(strikeImg, wreckComing && blink ? Hud.Coral : strikeHeld ? on : HudDark); Paint(guardImg, guardHeld ? on : HudDark); Paint(lanceImg, lanceUp ? on : HudDark);
            void Fill(Image i, float v) { v = Mathf.Round(v * 60) / 60; if (i.fillAmount != v) i.fillAmount = v; } Fill(lanceFill, LanceReady); Fill(flareFill, FlareReady); Fill(hullRing, suitHull / 100 * 0.75f); Paint(hullRing, SuitStage >= 3 ? SuitHot : new Color(1, 1, 1, 0.75f));
            bool Place(Image m, Vector3 at, bool edge)
            {
                var sp = Rig.Cam.WorldToScreenPoint(at); if (sp.z < 0) { if (!edge) return false; sp = new Vector3(Screen.width - sp.x, -Screen.height, 1); } if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(suitUi, sp, null, out var p)) return false;
                if (edge) { var r = suitUi.rect; p.x = Mathf.Clamp(p.x, r.xMin + 60, r.xMax - 60); p.y = Mathf.Clamp(p.y, r.yMin + 60, r.yMax - 60); } m.rectTransform.anchoredPosition = p; return true;
            }
            bool show = HoundUp && houndNow != HoundIs.Wake && Place(houndRingBack, hound.Middle, false); On(houndRingBack.gameObject, show); if (show) { float far = (hound.Middle - Rig.Cam.transform.position).magnitude; houndRingBack.rectTransform.localScale = Vector3.one * Mathf.Clamp(34 / Mathf.Max(far, 1), 0.6f, 2.2f); Fill(houndRing, houndHp / HoundFull); }
            // Missiles on their way to you, at the edge of the screen if they're behind.
            while (shotMarks.Count < houndShots.Count) { var m = RingPart("Incoming", suitUi, Hud.Coral, 58, 0.14f); RoundPart("Dot", m.transform, Hud.Coral, 14, Vector2.zero); m.transform.SetAsFirstSibling(); shotMarks.Add(m); }
            for (int i = 0; i < shotMarks.Count; i++) { bool live = i < houndShots.Count && houndShots[i].On && houndShots[i].After == null && Place(shotMarks[i], houndShots[i].T.position, true); On(shotMarks[i].gameObject, live); if (live) shotMarks[i].rectTransform.localScale = Vector3.one * (blink ? 1.25f : 1); }
        }
    }

    /// The inside edge of the helmet, drawn as a band of shapes so only the edge of the screen is painted.
    public class VisorArt : MaskableGraphic
    {
        public enum Kind { Frame, Rim, Cracks }
        public Kind What;
        /// The Mule's helmet: a wide slot cut with a torch, not a visor.
        public bool Slot;
        const int N = 72;

        /// The opening: wide, a little lower in the middle at the top and cut in at the lower corners for the jaw.
        Vector2 Edge(Rect r, float a, float grow)
        {
            if (Slot)
            {
                float cx = Mathf.Cos(a), sy = Mathf.Sin(a), q = Mathf.Pow(Mathf.Pow(Mathf.Abs(cx), 9) + Mathf.Pow(Mathf.Abs(sy), 9), -1f / 9), rough = (Mathf.Sin(a * 23) + Mathf.Sin(a * 41 + 1)) * r.height * 0.0022f;
                return r.center + new Vector2(cx * q * r.width * 0.488f, (sy * q * 0.405f + 0.012f) * r.height) + new Vector2(cx, sy) * (grow + rough);
            }
            float c = Mathf.Cos(a), s = Mathf.Sin(a), p = 4.2f, k = Mathf.Pow(Mathf.Pow(Mathf.Abs(c), p) + Mathf.Pow(Mathf.Abs(s), p), -1 / p), x = c * k, y = s * k;
            float brow = y > 0 ? 0.05f * Mathf.Exp(-x * x * 9) : 0, jaw = y < 0 ? 0.10f * Mathf.InverseLerp(0.35f, 1, Mathf.Abs(x)) * -y : 0;
            return r.center + new Vector2(x * (0.965f - jaw * 0.7f) * r.width / 2, (y * 0.93f - Mathf.Sign(y) * (brow + jaw)) * r.height / 2) + new Vector2(c, s) * grow;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); var r = rectTransform.rect; float u = r.height / 1000;
            if (What == Kind.Cracks) { Cracks(vh, r, u); return; }
            float[] at = What == Kind.Frame ? new[] { -46 * u, -6 * u, 16 * u, 0 } : new[] { -9 * u, -1 * u, 5 * u, 20 * u }; float[] a = What == Kind.Frame ? new[] { 0, 0.5f, 1, 1f } : new[] { 0, 1, 0.55f, 0f };
            for (int i = 0; i <= N; i++) for (int k = 0; k < 4; k++)
            {
                float t = i * Mathf.PI * 2 / N; var p = Edge(r, t, at[k]);
                if (What == Kind.Frame && k == 3) { float c = Mathf.Cos(t), s = Mathf.Sin(t), m = 1 / Mathf.Max(Mathf.Abs(c) , Mathf.Abs(s)); p = r.center + new Vector2(c * m * (r.width / 2 + 40), s * m * (r.height / 2 + 40)); }
                var col = color; col.a *= a[k]; vh.AddVert(p, col, Vector4.zero);
            }
            for (int i = 0; i < N; i++) for (int k = 0; k < 3; k++) { int o = i * 4 + k; vh.AddTriangle(o, o + 1, o + 5); vh.AddTriangle(o, o + 5, o + 4); }
        }

        /// Three stars of cracks, up in the corners where they don't hide what you're aiming at.
        void Cracks(VertexHelper vh, Rect r, float u)
        {
            var rng = new System.Random(11); float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            void Line(Vector2 a, Vector2 b, float w0, float w1, float al)
            {
                var n = (b - a).normalized; n = new Vector2(-n.y, n.x); int o = vh.currentVertCount; var c = color; c.a *= al; vh.AddVert(a - n * w0, c, Vector4.zero); vh.AddVert(a + n * w0, c, Vector4.zero); vh.AddVert(b + n * w1, c, Vector4.zero); vh.AddVert(b - n * w1, c, Vector4.zero); vh.AddTriangle(o, o + 1, o + 2); vh.AddTriangle(o, o + 2, o + 3);
            }
            foreach (var (x, y, size) in new[] { (0.13f, 0.80f, 230f), (0.90f, 0.70f, 170f), (0.72f, 0.95f, 120f) })
            {
                var c = new Vector2(Mathf.Lerp(r.xMin, r.xMax, x), Mathf.Lerp(r.yMin, r.yMax, y)); int arms = 9; var rings = new Vector2[arms];
                for (int i = 0; i < arms; i++)
                {
                    float a = (i + R(-0.3f, 0.3f)) * Mathf.PI * 2 / arms; var p = c; float len = size * R(0.5f, 1.15f) * u; for (int k = 0; k < 4; k++) { a += R(-0.28f, 0.28f); var q = p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * len / 4; Line(p, q, (2.2f - k * 0.5f) * u, (1.7f - k * 0.5f) * u, 1 - k * 0.2f); p = q; if (k == 0) rings[i] = q; }
                }
                for (int i = 0; i < arms; i++) if (i % 3 != 1) Line(rings[i], rings[(i + 1) % arms], 1.1f * u, 1.1f * u, 0.7f);
            }
        }
    }
}
