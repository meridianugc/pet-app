using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PocketPet
{
    /// Test tour "steer": the slider moved with a pretend finger while driving, and what the same thumb then does to the
    /// car at each setting, slow and fast. Report: steer-report.txt.
    public partial class Life
    {
        IEnumerator SteerShots(System.Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "steer-report.txt"), log.ToString()); }
            void Check(string what, bool ok, string more = "") { if (!ok) bad++; Note((ok ? "PASS  " : "FAIL  ") + what + (more == "" ? "" : "  (" + more + ")")); }
            Application.LogCallback hook = (msg, trace, type) => { if (type == LogType.Error || type == LogType.Exception) { bad++; Note(type + ": " + msg + "\n" + trace); } };
            Application.logMessageReceived += hook;
            Hud.CloseModal(); You.ResetAll(); Save.minute = 14 * 60; Save.day = 9; Save.wanted = 0; if (!Save.carClaimed) { ClaimCar(); Hud.CloseModal(); }
            Check("a save starts in the middle", Save.steerTune == 0 && DriveHud.SteerTune == 0);
            Rig.Bounds = Town.CamBounds; You.Place(MyCar.DriverDoor, 0); yield return null; EnterCar(); Hud.CloseModal(); Traffic.Paused = true; Rig.Mode = CameraRig.View.Chase; Dash.ShotGas = -1;
            var line = new Vector3(60, 0, Town.RunwayZ); line.y = Town.GroundY(line.x, line.z, 1); float unit = Hud.Canvas.scaleFactor;
            void Put(float speed) { MyCar.transform.SetPositionAndRotation(line, Quaternion.Euler(0, 90, 0)); MyCar.Stop(); MyCar.Fuel = 100; if (speed > 0) MyCar.Launch(speed); Rig.Snap(); }
            Vector2 At(Component c, float along = 0.5f) { var r = (RectTransform)c.transform; return r.TransformPoint(new Vector3(Mathf.Lerp(r.rect.xMin, r.rect.xMax, along), r.rect.center.y, 0)); }

            // The way in: hold the horn, pick Steering.
            Put(0); yield return new WaitForSeconds(1); CarDial(); yield return snap("1920-dial", 0.8f); if (Hud.Dial != null) Hud.CloseMenu(); yield return new WaitForSecondsRealtime(0.6f);
            OpenSteer(); yield return null; yield return null; var card = Dash.SteerCard; Check("the slider is up", card != null && card.gameObject.activeInHierarchy); Check("you can still drive under it", !Hud.Covered);
            var bar = card.Find("Bar"); var es = EventSystem.current; var slider = card.GetComponent<SteerSlider>();
            void Slide(float to) { var e = new PointerEventData(es) { position = At(bar, to) }; var hits = new System.Collections.Generic.List<RaycastResult>(); es.RaycastAll(e, hits); if (hits.Count == 0 || hits[0].gameObject.GetComponentInParent<SteerSlider>() != slider) Check("a finger on the bar reaches it", false, hits.Count == 0 ? "nothing there" : hits[0].gameObject.name); slider.OnPointerDown(e); slider.OnDrag(e); }

            // The same thumb at every setting.
            Time.captureDeltaTime = 1 / 60f; var stick = Dash.Wheel; var middle = At(stick); float radius = ((RectTransform)stick.transform).rect.width * 0.42f * unit;
            float[] sets = { 0, 0.5f, 1 }; string[] names = { "calm", "normal", "quick" }; var half = new float[3, 2]; var full = new float[3, 2]; var wait = new float[3];
            for (int i = 0; i < 3; i++)
            {
                Slide(sets[i]); yield return null; Check(names[i] + " is set", Mathf.Abs(DriveHud.SteerTune - (sets[i] * 2 - 1)) < 0.03f && Save.steerTune == DriveHud.SteerTune, DriveHud.SteerTune.ToString("0.00"));
                for (int v = 0; v < 2; v++)
                    for (int push = 0; push < 2; push++)
                    {
                        float speed = v == 0 ? 12 : 45; Put(speed); stick.ShotThumb = middle; yield return null; yield return null; stick.ShotThumb = middle + Vector2.right * radius * (push == 0 ? 0.5f : 1);
                        float yaw = 0, last = 90, reach = -1; int n = 0;
                        for (; n < 50; n++)
                        {
                            MyCar.Launch(speed); yield return null; float y = MyCar.transform.eulerAngles.y; if (n >= 30) yaw += Mathf.DeltaAngle(last, y); last = y; if (reach < 0 && MyCar.SteerNow > 0.95f) reach = n / 60f;
                            if (n == 45 && push == 0 && v == 1) { Time.captureDeltaTime = 0; yield return snap("192" + (1 + i) + "-half-thumb-" + names[i], 0.1f); Time.captureDeltaTime = 1 / 60f; last = MyCar.transform.eulerAngles.y; }
                        }
                        stick.ShotThumb = null; yield return null; yield return null;
                        if (push == 0) half[i, v] = yaw / (20 / 60f); else { full[i, v] = yaw / (20 / 60f); if (v == 0) wait[i] = reach; }
                    }
                Note("       " + names[i] + ": half a thumb turns " + half[i, 0].ToString("0.0") + " degrees a second at 27 mph, " + half[i, 1].ToString("0.0") + " at 100; all the way " + full[i, 0].ToString("0.0") + " and " + full[i, 1].ToString("0.0") + "; wheels all the way over after " + wait[i].ToString("0.00") + " s");
            }
            for (int v = 0; v < 2; v++)
            {
                string at = v == 0 ? " at 27 mph" : " at 100 mph";
                Check("half a thumb: calm under normal under quick" + at, half[0, v] < half[1, v] * 0.8f && half[1, v] < half[2, v] * 0.95f && half[0, v] > 0);
                Check("all the way over turns tighter too" + at, full[1, v] > full[0, v] * 1.1f && full[2, v] > full[1, v] * 1.1f && full[2, v] < full[0, v] * 1.7f);
            }
            Check("quick gets there sooner, calm later", wait[2] > 0 && wait[2] < wait[1] && wait[1] < wait[0]);
            Time.captureDeltaTime = 0;

            // It catches in the middle, goes away with the check, comes back with the save, and stands on the buttons page too.
            Slide(0.52f); Check("it catches in the middle", DriveHud.SteerTune == 0); Slide(0.8f); float kept = DriveHud.SteerTune;
            card.GetComponentInChildren<UnityEngine.UI.Button>().onClick.Invoke(); yield return null; Check("the check puts it away", !card.gameObject.activeSelf); Check("and keeps it", Save.steerTune == kept && kept > 0.5f);
            MyCar.Stop(); ExitCar(); thumbSet = 2; OpenButtons(); yield return snap("1925-buttons-page", 0.6f); Hud.CloseModal(); yield return null;
            Check("a save without it loads in the middle", ((LifeSave)JsonUtility.FromJson("{}", Save.GetType())).steerTune == 0); Check("and one with it comes back", Mathf.Abs(((LifeSave)JsonUtility.FromJson(JsonUtility.ToJson(Save), Save.GetType())).steerTune - kept) < 0.001f);
            TuneSteer(0); Traffic.Paused = false; Note(bad == 0 ? "ALL GOOD" : bad + " FAILED"); Application.logMessageReceived -= hook;
        }
    }
}
