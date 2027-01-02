using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// The car you follow or chase never gets lost on you: a tag in its own color floats over it, through walls, with how far it is. Out of
    /// view the tag sits at the edge of the screen and points to it. It's the pin on both maps, and the blue line leads to it when it's out of sight.
    public partial class Life
    {
        [DefaultExecutionOrder(900)] class AfterCamera : MonoBehaviour { public System.Action Do; void LateUpdate() => Do?.Invoke(); }
        Car tail; string tailName; RectTransform tailTag, tailTip; Text tailText; Image tailBack; float tailNext, tailGone, tailShown; Vector3 tailPut; int tailMeters = -1;
        bool Tailing => tail != null && tail.gameObject.activeInHierarchy;

        void Watch(Car c, string name, string paint)
        {
            if (c == null) { Unwatch(); return; } ClearWaypoint(false, true); tail = c; tailName = char.ToUpper(name[0]) + name.Substring(1); if (tailName.StartsWith("The ")) tailName = char.ToUpper(tailName[4]) + tailName.Substring(5); tailNext = 0; tailGone = 9; tailMeters = -1;
            if (tailTag == null)
            {
                new GameObject("Tail").AddComponent<AfterCamera>().Do = TailTick;
                var back = Ui.Panel("Tail tag", Hud.Root, Hud.Gold, false, 16); back.raycastTarget = false; tailBack = back; tailTag = back.rectTransform; tailTag.pivot = new Vector2(0.5f, 0); tailTag.sizeDelta = new Vector2(190, 46); tailTag.SetAsFirstSibling();
                tailText = Ui.Label("Who", tailTag, "", 25, Color.white, true); Ui.Stretch(tailText.rectTransform, 10, 10, 2, 2); tailText.raycastTarget = false; Hud.Fit(tailText, 15);
                var tip = new GameObject("Tip", typeof(RectTransform)).AddComponent<Image>(); tip.transform.SetParent(tailTag, false); tip.sprite = Icons.Get("play1"); tip.raycastTarget = false; tailTip = tip.rectTransform; tailTip.sizeDelta = new Vector2(46, 46); tailTip.anchorMin = tailTip.anchorMax = new Vector2(0.5f, 0.5f);
            }
            // In the car's own color, unless that's too dark to see.
            var hue = Shapes.Hex(paint); Color.RGBToHSV(hue, out float h, out float s, out float v); if (v < 0.5f || s < 0.35f) hue = Shapes.Hex("#FF8A1F"); tailBack.color = hue; tailTip.GetComponent<Image>().color = hue; float light = hue.r * 0.3f + hue.g * 0.59f + hue.b * 0.11f; tailText.color = light > 0.62f ? Shapes.Hex("#14161C") : Color.white;
        }

        void Unwatch()
        {
            if (tail is null) return; tail = null; if (tailTag != null) tailTag.gameObject.SetActive(false);
            if (waypoint != null) { wayQuiet = true; ClearWaypoint(false, true); }
        }

        /// In front of the camera and nothing in between.
        bool TailSeen(float far) { if (!Tailing) return false; var at = tail.transform.position; var p = Rig.Cam.WorldToViewportPoint(at + Vector3.up); return p.z > 0 && p.z < far && p.x > 0.06f && p.x < 0.94f && p.y > 0.08f && p.y < 0.92f && Clear(Rig.Cam.transform.position, at); }

        /// Every frame, once the camera stands where it will: the tag, and the pin on the maps.
        void TailTick()
        {
            if (tail is null) return; if (!Tailing) { Unwatch(); return; }
            var at = tail.transform.position; float dist = Flat(at - MePos).magnitude; bool hide = sceneOn || Hud.Covered || storyFail != null || OffMap || !StoryOn; if (tailTag.gameObject.activeSelf == hide) tailTag.gameObject.SetActive(!hide); if (hide) return;
            var p = Rig.Cam.WorldToViewportPoint(at + Vector3.up * (tail.transform.localScale.y * 2.5f)); bool on = p.z > 0.5f && p.x > 0.05f && p.x < 0.95f && p.y > 0.12f && p.y < 0.86f; var spot = new Vector2(p.x, p.y); float turn = -90; var tip = new Vector2(0, -34);
            if (!on)
            {
                // To the edge, the way you'd have to turn; clear of the stick, the pedals and the chip with the goal.
                var d = spot - Vector2.one * 0.5f; if (p.z <= 0.5f) { d = -d; d.y = -Mathf.Abs(d.y) * 0.3f; } if (d.sqrMagnitude < 1e-5f) d = Vector2.right; float wide = d.x < 0 ? 0.36f : 0.34f, k = Mathf.Min(wide / Mathf.Max(Mathf.Abs(d.x), 1e-4f), 0.2f / Mathf.Max(Mathf.Abs(d.y), 1e-4f)); spot = Vector2.one * 0.5f + new Vector2(0, 0.06f) + d * k;
                var way = new Vector2(d.x * Rig.Cam.aspect, d.y).normalized; turn = Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg; tip = new Vector2(way.x * 116, way.y * 42);
            }
            tailTag.anchorMin = tailTag.anchorMax = spot; tailTag.anchoredPosition = on ? new Vector2(0, 34) : Vector2.zero; tailTip.anchoredPosition = tip; tailTip.localRotation = Quaternion.Euler(0, 0, turn); tailTag.localScale = Vector3.one * (on ? Mathf.Lerp(1.05f, 0.85f, dist / 200) : 1 + Mathf.Sin(Time.unscaledTime * 6) * 0.05f);
            int m = Mathf.RoundToInt(dist / 5) * 5; if (m != tailMeters) { tailMeters = m; tailText.text = tailName + "  " + m + " m"; }
            // The maps and the line. A way is a search, so only now and then.
            bool seen = on && dist < 60; tailGone = seen ? 0 : tailGone + Time.deltaTime; if (Time.unscaledTime < tailNext && waypoint != null) return;
            if (waypoint == null || (at - tailPut).sqrMagnitude > 36) { tailPut = at; waypoint = new Vector3(at.x, 0, at.z); waypointName = tailName; wayQuiet = true; Dash.SetWaypoint(waypoint); } tailNext = Time.unscaledTime + 1;
            if (wayBeam.activeSelf) wayBeam.SetActive(false); if (navPill.gameObject.activeSelf) navPill.gameObject.SetActive(false);
        }

        /// The one you follow waits at the curb until you've really seen the car, then pulls out slowly.
        IEnumerator UntilSeen(string name)
        {
            float seen = 0, wait = 0; GoalText("There's " + name + "'s car. Get behind it"); while (seen < 0.9f && wait < 15) { float d = FarFrom(tail.transform.position); seen = TailSeen(60) ? seen + Time.deltaTime : 0; if (d < 75 && InCar) wait += Time.deltaTime; yield return null; }
        }

        /// Behind a car without being seen, until it's there. Fall back and it dawdles: you can lose it, but not in one wrong turn.
        IEnumerator Shadow(Wheel w, string name, float top)
        {
            var car = w.Car; string stay = "Follow " + name + ". Not too close"; GoalText(stay); float seen = 0, lost = 0, since = 0; int said = 0;
            while (!w.There)
            {
                float d = FarFrom(car.transform.position), dt = Time.deltaTime, far = Mathf.InverseLerp(95, 210, d); bool near = d < 15 && w.S > 40; since += dt;
                seen = Mathf.Clamp01(seen + dt * (near ? Mathf.Lerp(0.42f, 0.12f, d / 15) : -0.07f)); lost = d > 210 ? lost + dt : Mathf.Max(0, lost - dt * 2); w.Top = top * (d > 150 ? 0.16f : d > 110 ? 0.38f : d > 75 ? 0.62f : 1); if (since < 8) w.Top = Mathf.Min(w.Top, Mathf.Lerp(6, top, since / 8));
                if (seen > 0.45f) Tale.style = false; if (seen >= 1) { StoryFail(name + " saw you"); yield return null; } if (lost > 14) { StoryFail("You lost " + name); yield return null; } if (Save.wanted > 0 && d < 60) { StoryFail("The sirens gave you away"); yield return null; }
                int say = near ? 1 : far > 0.3f ? 2 : far < 0.1f ? 0 : said; if (say != said) { said = say; GoalText(say == 1 ? "Too close. Drop back" : say == 2 ? name + " is getting away" : stay); }
                GoalBar(seen > 0.02f ? seen : far, seen > 0.02f ? Hud.Coral : Hud.Gold); yield return null;
            }
            GoalBar(-1, default); Unwatch();
        }
    }
}
