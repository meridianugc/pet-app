using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// A backup camera: shifting into reverse pops up a live view from the back bumper at the
    /// top of the screen, mirrored like a real one, with parking guide lines and a sensor that
    /// turns from green to red as you get close to a wall, a car or a tree.
    public partial class Life
    {
        Camera rearCam;
        RenderTexture rearTex;
        RectTransform rearCard;
        Text rearSensor;
        Image rearDot;
        float rearBeep;

        void BuildRearCam()
        {
            rearTex = new RenderTexture(640, 360, 16) { name = "Rear camera" };
            var go = new GameObject("Rear camera");
            go.transform.SetParent(transform, false);
            rearCam = go.AddComponent<Camera>();
            rearCam.fieldOfView = 96;
            rearCam.nearClipPlane = 0.05f; rearCam.farClipPlane = 90;
            rearCam.targetTexture = rearTex;
            rearCam.depth = -5;
            rearCam.clearFlags = CameraClearFlags.Skybox;

            var card = Hud.Card("Rear camera", Hud.Safe, new Color(0.06f, 0.07f, 0.1f, 0.96f));
            rearCard = card.rectTransform;
            Ui.Place(rearCard, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -16), new Vector2(600, 372));
            var view = new GameObject("View", typeof(RectTransform)).AddComponent<RawImage>();
            view.transform.SetParent(card.transform, false);
            view.texture = rearTex;
            view.uvRect = new Rect(1, 0, -1, 1);   // mirrored, like a real backup camera
            view.raycastTarget = false;
            Ui.Stretch(view.rectTransform, 10, 10, 44, 10);

            // Guide lines: green far, yellow middle, red close, narrowing into the distance.
            var guides = Ui.Rect("Guides", view.transform);
            Ui.Stretch(guides);
            (float y0, float y1, string hex)[] bands = { (8, 92, "#E5484D"), (92, 176, "#F2C14E"), (176, 250, "#3DDC97") };
            foreach (var side in new[] { -1f, 1f })
            {
                foreach (var (y0, y1, hex) in bands)
                {
                    float x0 = side * (210 - y0 * 0.42f), x1 = side * (210 - y1 * 0.42f);
                    var line = Ui.Panel("Guide", guides, Shapes.Hex(hex), false, 4f);
                    line.raycastTarget = false;
                    var rt = line.rectTransform;
                    float len = Mathf.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0));
                    rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0);
                    rt.pivot = new Vector2(0.5f, 0);
                    rt.sizeDelta = new Vector2(6, len);
                    rt.anchoredPosition = new Vector2(x0, y0);
                    rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(x0 - x1, y1 - y0) * Mathf.Rad2Deg);
                    var c = line.color; c.a = 0.85f; line.color = c;
                }
                // Short cross ticks where the colors change.
                foreach (var y in new[] { 92f, 176f })
                {
                    var tick = Ui.Panel("Tick", guides, new Color(1, 1, 1, 0.7f), false, 4f);
                    tick.raycastTarget = false;
                    Ui.Place(tick.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(side * (210 - y * 0.42f - 14), y), new Vector2(34, 4));
                }
            }

            rearDot = Ui.Panel("Dot", card.transform, Hud.Coral, true);
            rearDot.type = Image.Type.Simple;
            Ui.Place(rearDot.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -15), new Vector2(14, 14));
            var title = Ui.Label("Title", card.transform, "REAR CAMERA", 17, Color.white, true, TextAnchor.MiddleLeft);
            Ui.Place(title.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(42, -8), new Vector2(240, 28));
            rearSensor = Ui.Label("Sensor", card.transform, "", 17, Hud.Mint, true, TextAnchor.MiddleRight);
            Ui.Place(rearSensor.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-16, -8), new Vector2(300, 28));
            rearCard.gameObject.SetActive(false);
            rearCam.enabled = false;
        }

        /// Shows the view while you're in reverse; hides it the moment you shift back to drive.
        void RearCamTick()
        {
            bool on = InCar && MyCar != null && reverseGear && !liftBusy && !Hud.Busy;
            if (on && rearCam == null) BuildRearCam();
            if (rearCam == null) return;
            if (rearCard.gameObject.activeSelf != on) { rearCard.gameObject.SetActive(on); if (on) Sfx("ui_click_002", 0.35f); }
            rearCam.enabled = on;
            if (!on) return;

            var t = MyCar.transform;
            rearCam.transform.position = t.position - t.forward * (MyCar.Length * 0.5f + 0.05f) + Vector3.up * 1.0f;
            rearCam.transform.rotation = Quaternion.LookRotation(-t.forward, Vector3.up) * Quaternion.Euler(20, 0, 0);
            if (MyCar.Tow is Trailer tow) { rearCam.transform.position = tow.P(0, tow.K.Box ? 2.3f : 0.9f, tow.K.Hinge.x - 0.15f); rearCam.transform.rotation = Quaternion.LookRotation(tow.P(0, 0, -1) - tow.P(0, 0, 0), Vector3.up) * Quaternion.Euler(tow.K.Box ? 30 : 20, 0, 0); t = tow.Shell.transform; }
            else if (towNear != null) { rearCam.transform.position = t.position - t.forward * (MyCar.Length * 0.5f + 0.02f) + Vector3.up * 1.35f; rearCam.transform.rotation = Quaternion.LookRotation(-t.forward, Vector3.up) * Quaternion.Euler(44, 0, 0); }      // down at the ball
            rearDot.enabled = Mathf.Repeat(Time.unscaledTime, 1f) < 0.6f;

            // Parking sensor: how far back is the nearest thing in the way?
            float gap = 99;
            var back = t.position - t.forward * ((MyCar.Tow != null ? MyCar.Tow.Shell.Length : MyCar.Length) * 0.5f);
            for (float d = 0.2f; d <= 3.01f; d += 0.2f)
            {
                var p = back - t.forward * d;
                var q = new Vector2(p.x, p.z);
                bool hit = false;
                foreach (var r in Car.Solids) if (r.Contains(q)) { hit = true; break; }
                if (!hit) foreach (var other in Car.All) if (other != MyCar && other.Haul == null && other.Riding == null && (other.transform.position - p).sqrMagnitude < 1.4f * 1.4f) { hit = true; break; }
                if (hit) { gap = d; break; }
            }
            if (gap > 3) { rearSensor.text = "ALL CLEAR"; rearSensor.color = Hud.Mint; return; }
            rearSensor.text = gap < 0.7f ? "STOP" : gap.ToString("0.0") + " m";
            rearSensor.color = gap < 0.7f ? Hud.Coral : gap < 1.6f ? Hud.Gold : Hud.Mint;
            rearBeep -= Time.unscaledDeltaTime;
            if (rearBeep <= 0 && Mathf.Abs(MyCar.Speed) > 0.05f)
            {
                Sfx("ui_click_002", 0.3f);
                rearBeep = Mathf.Lerp(0.12f, 0.7f, gap / 3f);
            }
        }
    }
}
