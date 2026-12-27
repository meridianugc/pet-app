using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// What sneaking looks like on screen: an arc by the crosshair that fills up and points at whoever is getting
    /// suspicious, how much noise you're making, a knife button that lights up when you can use it, and a phone over
    /// the head of anybody calling the police.
    public partial class Life
    {
        class Arc { public RectTransform Root; public Image Back, Fill; }

        readonly List<Arc> arcs = new List<Arc>();
        RectTransform arcUi, noiseCard;
        readonly Image[] noiseBars = new Image[10];
        Image knifeImg, knifeRing, chokeImg, bottleImg, bottleRing, whistleImg, whistleRing, bodyImg, dumpImg, shirtImg, callImg, callRing, noiseIcon;
        Text bodyCaption, dumpCaption, knifeCaption; string firePic = "crosshair", aimPic = "aim", bodyPic = "drag", dumpPic = "dumpster";
        const float ArcWide = 46;

        void SetUpStealthHud()
        {
            Image Button(string icon, float x, float y, float size, System.Action press, string caption, out Text text, RectTransform on)
            {
                Hud.RoundButton(on, icon, HudDark, Color.white, size, press, out var img); AtCorner(img, x, y, size / 2); Hud.AddCaption(img.transform, caption); text = img.transform.Find("Caption").GetComponent<Text>(); return img;
            }
            knifeImg = Button("knife", 130, 432, 96, PressKnife, "Knife", out knifeCaption, gunUi); knifeRing = RingPart("Push", knifeImg.transform, Color.white, 104, 0.08f); knifeRing.fillAmount = 0;
            chokeImg = Button("choke", 240, 468, 78, PressChoke, "Choke", out _, gunUi);
            bottleImg = Button("bottle", 404, 318, 74, PressBottle, "Bottle", out _, gunUi); bottleRing = RingPart("Wait", bottleImg.transform, new Color(1, 1, 1, 0.5f), 78, 0.07f);
            whistleImg = Button("whistle", 392, 428, 74, PressWhistle, "Whistle", out _, gunUi); whistleRing = RingPart("Wait", whistleImg.transform, new Color(1, 1, 1, 0.5f), 78, 0.07f);
            bodyImg = Button("drag", 420, 97, 92, PressBody, "Drag", out bodyCaption, combatUi);
            dumpImg = Button("dumpster", 535, 97, 92, PressDump, "Dump", out dumpCaption, combatUi);

            // How loud you are.
            var card = Ui.Panel("Noise", gunUi, HudDark, false, 1.2f); card.raycastTarget = false; noiseCard = card.rectTransform;
            Ui.Place(noiseCard, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 26), new Vector2(268, 50));
            noiseIcon = Ui.Panel("Icon", card.transform, Color.white); noiseIcon.type = Image.Type.Simple; noiseIcon.sprite = Icons.Get("noise"); noiseIcon.raycastTarget = false;
            Ui.Place(noiseIcon.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(16, 0), new Vector2(34, 34));
            for (int i = 0; i < 10; i++)
            {
                var b = Ui.Panel("Bar", card.transform, Color.white, false, 8f); b.raycastTarget = false; noiseBars[i] = b;
                Ui.Place(b.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(62 + i * 19, 0), new Vector2(11, 12 + i * 1.8f));
            }

            // Blood on your clothes.
            shirtImg = RoundPart("Bloody", combatUi, HudDark, 62, Vector2.zero); Ui.Place(shirtImg.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(232, -118), new Vector2(62, 62));
            var shirt = RoundPart("Shirt", shirtImg.transform, Shapes.Hex("#E2463A"), 40, Vector2.zero); shirt.sprite = Icons.Get("bloody");

            arcUi = Ui.Rect("Suspicion", Hud.Root); arcUi.anchorMin = arcUi.anchorMax = arcUi.pivot = new Vector2(0.5f, 0.5f); arcUi.anchoredPosition = Vector2.zero; arcUi.sizeDelta = Vector2.zero; arcUi.SetAsFirstSibling();
            for (int i = 0; i < 5; i++)
            {
                var root = Ui.Rect("Arc", arcUi); root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0.5f); root.sizeDelta = Vector2.zero;
                var back = RingPart("Back", root, new Color(0, 0, 0, 0.45f), 214, 0.075f); back.fillAmount = ArcWide / 360; back.rectTransform.localRotation = Quaternion.Euler(0, 0, ArcWide / 2);
                arcs.Add(new Arc { Root = root, Back = back, Fill = RingPart("Fill", root, Color.white, 214, 0.075f) }); root.gameObject.SetActive(false);
            }
            callImg = RoundPart("Calling", Hud.Root, new Color(0.75f, 0.12f, 0.1f, 0.92f), 58, Vector2.zero); callImg.rectTransform.anchorMin = callImg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f); callImg.transform.SetAsFirstSibling();
            var phone = RoundPart("Phone", callImg.transform, Color.white, 32, Vector2.zero); phone.sprite = Icons.Get("phone"); callRing = RingPart("Going", callImg.transform, Color.white, 66, 0.08f); callImg.gameObject.SetActive(false);
        }

        static void Show(Component c, bool on) { if (c.gameObject.activeSelf != on) c.gameObject.SetActive(on); }

        void SetIcon(Image button, ref string was, string icon, string caption)
        {
            if (was == icon) return; was = icon;
            button.transform.Find("Icon").GetComponent<Image>().sprite = Icons.Get(icon); var c = button.transform.Find("Caption"); if (c != null) c.GetComponent<Text>().text = caption;
        }

        void StealthHudTick(bool show, bool on)
        {
            float now = Time.time; bool knife = on && knifeOut, struggle = grab != null && grab.Kind == KnifeHands.Move.Struggle, sneaky = on && now - sneakAt < 1.5f;
            SetIcon(fireImg, ref firePic, struggle ? "slash" : knife ? "slash" : "crosshair", knife || struggle ? "Slash" : "Fire");
            SetIcon(aimImg, ref aimPic, knife ? "shield" : "aim", knife ? "Block" : "Aim");
            Show(shirtImg, show && Save.bloodOn > 0.3f);
            bool body = show && (dragging != null || bodyNear != null), dump = show && (dragging != null ? binNear != null || trunkNear && Save.trunkBodies < TrunkHolds : binNear != null && Save.trunkBodies > 0 && CarBy(binNear.Value)) && dumping == null;
            Show(bodyImg, body && dumping == null); Show(dumpImg, dump);
            if (body) { SetIcon(bodyImg, ref bodyPic, dragging != null ? "drop" : "drag", dragging != null ? "Let go" : "Drag"); bodyImg.color = dragging != null ? HudOn : HudDark; }
            if (dump) { SetIcon(dumpImg, ref dumpPic, binNear != null ? "dumpster" : "trunk", binNear != null ? "Dump" : "Trunk"); dumpImg.color = HudOn; }

            // Whoever is on the phone.
            bool call = false;
            if (callers.Count > 0 && !Hud.Busy && callers[0].who != null)
            {
                var c = callers[0]; var p = Rig.Cam.WorldToScreenPoint(c.who.transform.position + Vector3.up * 2.15f);
                if (p.z > 0 && RectTransformUtility.ScreenPointToLocalPointInRectangle(Hud.Root, p, null, out var local)) { call = true; callImg.rectTransform.anchoredPosition = local; callRing.fillAmount = Mathf.InverseLerp(c.from, c.at, now); }
            }
            Show(callImg, call);

            // Who's getting suspicious, and which way they are.
            int n = 0;
            if (on && Rig.Mode == CameraRig.View.Overview)
                foreach (var f in foes)
                {
                    if (n >= arcs.Count) break;
                    bool caught = !f.Calm && f.Active && now - f.Seen < 0.7f && now - spottedAt < 3;
                    if (!caught && (!f.Active || !f.Calm || f.Held_ || f.Wary < 0.03f)) continue;
                    var a = arcs[n++]; var to = Flat(f.Pos - You.transform.position); float yaw = Mathf.DeltaAngle(Rig.Yaw, Quaternion.LookRotation(to + Vector3.forward * 1e-4f).eulerAngles.y), k = caught ? 1 : Mathf.Clamp01(f.Wary);
                    Show(a.Root, true); a.Root.localRotation = Quaternion.Euler(0, 0, -yaw); a.Fill.fillAmount = ArcWide / 360 * k; a.Fill.rectTransform.localRotation = Quaternion.Euler(0, 0, ArcWide / 2 * k);
                    a.Fill.color = caught ? Shapes.Hex(Mathf.Repeat(now * 6, 1) < 0.5f ? "#FF3B30" : "#FFFFFF") : k < 0.6f ? Color.Lerp(Color.white, Shapes.Hex("#FFC93C"), k / 0.6f) : Color.Lerp(Shapes.Hex("#FFC93C"), Shapes.Hex("#FF3B30"), (k - 0.6f) / 0.4f);
                }
            for (int i = n; i < arcs.Count; i++) Show(arcs[i].Root, false);
            if (!on) return;

            bool ready = takeFoe != null && takeKind != KnifeHands.Move.Choke, chokes = takeFoe != null && takeKind != KnifeHands.Move.Down && takeKind != KnifeHands.Move.Struggle;
            Show(knifeImg, Save.knife >= 0 || struggle); Show(chokeImg, chokes && grab == null);
            knifeImg.color = struggle ? Shapes.Hex("#E2463A") : ready ? HudOn : knife ? new Color(0.35f, 0.42f, 0.55f, 0.85f) : HudDark; chokeImg.color = HudOn;
            float beat = ready || struggle ? 1 + 0.05f * Mathf.Sin(Time.unscaledTime * (struggle ? 22 : 8)) : 1; knifeImg.rectTransform.localScale = Vector3.one * beat;
            knifeRing.fillAmount = struggle ? grab.Power : 0;
            string say = struggle ? "Tap fast!" : ready ? takeKind == KnifeHands.Move.Struggle ? "Fight" : "Take down" : knife && Save.gun >= 0 ? "Gun" : "Knife"; if (knifeCaption.text != say) knifeCaption.text = say;
            Show(bottleImg, sneaky && !HandsBusy); Show(whistleImg, sneaky && !HandsBusy);
            bottleRing.fillAmount = Mathf.Clamp01((bottleReady - now) / 5); whistleRing.fillAmount = Mathf.Clamp01((whistleReady - now) / 4);

            Show(noiseCard, sneaky || Silenced(GunNow) || knife);
            if (noiseCard.gameObject.activeSelf)
            {
                int lit = noiseShown < 1 ? 0 : Mathf.Clamp(Mathf.CeilToInt(Mathf.InverseLerp(Mathf.Log(1.4f), Mathf.Log(100), Mathf.Log(noiseShown)) * 10), 1, 10);
                for (int i = 0; i < 10; i++) noiseBars[i].color = i >= lit ? new Color(1, 1, 1, 0.2f) : lit <= 4 ? Color.white : lit <= 7 ? Shapes.Hex("#FFC93C") : Shapes.Hex("#FF5A4E");
            }
        }
    }
}
