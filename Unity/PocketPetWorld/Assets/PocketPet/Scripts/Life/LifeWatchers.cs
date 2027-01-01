using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What watches for you at night: cameras that turn on their posts, and people with lamps. A camera sees a suit in its
    /// light but not Blackout with its jets out; a person sees whatever their lamp is on. Everybody hears jets close by.
    public partial class Life
    {
        class NightEye { public Transform Body, Head; public Avatar Who; public LineRenderer Light; public Func<Vector3> Ride; public float Turn, Swing = 50, Pace = 0.5f, Dip = 12, Far = 60, Half = 11, Shift; public bool Human; public Vector3 A, B; public float Went; public bool Back; }
        readonly List<NightEye> eyes = new List<NightEye>(); float alarm, alarmBeep; bool alarmShows;

        /// A camera on a post, or on whatever carries it: a hood, a lens, and the light it looks along.
        NightEye PutEye(Vector3 at, float turn, float far, bool human = false, Func<Vector3> ride = null)
        {
            var e = new NightEye { Turn = turn, Far = far, Human = human, Ride = ride, Shift = eyes.Count * 1.7f }; var t = e.Body = new GameObject(human ? "Lamp" : "Camera").transform; t.SetParent(WingRoot, false); t.position = at; e.Head = new GameObject("Head").transform; e.Head.SetParent(t, false);
            if (!human)
            {
                Material dark = Shapes.Mat(Shapes.Hex("#24272C"), 0.45f), steel = Shapes.Mat(Shapes.Hex("#8B9096"), 0.6f), red = Shapes.Glow(Shapes.Hex("#FF3B30")), glass = Shapes.Mat(Shapes.Hex("#0B0D10"), 0.95f); var k = new Kit();
                if (ride == null) { k.Cyl(dark, Vector3.zero, 0.2f, 0.06f, 14); k.Tube(steel, Vector3.zero, Vector3.up * 2.5f, 0.055f, 10); k.Tube(dark, new Vector3(0.05f, 0.3f, 0.06f), new Vector3(0.05f, 2.4f, 0.06f), 0.014f, 5); foreach (float y in new[] { 0.6f, 1.4f, 2.1f }) k.Cyl(dark, Vector3.up * y, 0.066f, 0.04f, 10); }
                k.Build(t, "Post"); e.Head.localPosition = Vector3.up * (ride == null ? 2.62f : 0); var h = new Kit(); h.Box(steel, new Vector3(0, -0.06f, 0), new Vector3(0.1f, 0.16f, 0.12f)); h.Box(dark, new Vector3(0, 0.1f, 0.05f), new Vector3(0.2f, 0.18f, 0.5f)); h.Box(steel, new Vector3(0, 0.205f, 0.1f), new Vector3(0.26f, 0.025f, 0.62f)); h.Tube(dark, new Vector3(0, 0.1f, 0.3f), new Vector3(0, 0.1f, 0.38f), 0.085f, 14); h.Tube(glass, new Vector3(0, 0.1f, 0.375f), new Vector3(0, 0.1f, 0.386f), 0.068f, 14); h.Box(red, new Vector3(0.075f, 0.16f, 0.306f), new Vector3(0.022f, 0.022f, 0.012f)); h.Build(e.Head, "Eye");
            }
            var l = e.Light = new GameObject("Light") { layer = 1 }.AddComponent<LineRenderer>(); l.transform.SetParent(e.Head, false); l.useWorldSpace = false; l.positionCount = 5; l.sharedMaterial = Suit.Soft(); l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; for (int i = 0; i < 5; i++) l.SetPosition(i, new Vector3(0, 0.1f, 0.4f + far * i / 4f));
            l.widthCurve = AnimationCurve.Linear(0, 0.02f, 1, 1); l.widthMultiplier = 2 * far * Mathf.Tan(e.Half * Mathf.Deg2Rad); var c = human ? new Color(1, 0.93f, 0.78f) : new Color(1, 0.36f, 0.3f); var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(c, 0), new GradientColorKey(c, 1) }, new[] { new GradientAlphaKey(0.34f, 0), new GradientAlphaKey(0.13f, 0.4f), new GradientAlphaKey(0, 1) }); l.colorGradient = g; eyes.Add(e); return e;
        }

        /// Somebody walking to and fro with a lamp.
        NightEye PutGuard(Vector3 a, Vector3 b, int look)
        {
            var e = PutEye(a, 0, 26, true); e.Half = 15; e.A = a; e.B = b; e.Light.widthMultiplier = 2 * 26 * Mathf.Tan(15 * Mathf.Deg2Rad); e.Who = Avatar.Spawn(e.Body, "Suit_Male", look % 5, look % 4, 1, 1, "Guard"); e.Who.transform.localPosition = Vector3.zero; e.Head.localPosition = new Vector3(0.22f, 1.25f, 0.3f); e.Dip = 5; e.Swing = 14; return e;
        }

        void EyesAway() { eyes.Clear(); alarm = 0; if (alarmShows) { alarmShows = false; GoalBar(-1, default); } }

        /// Can this one see that far, or is there a wall between? What it stands on doesn't count.
        bool EyeClear(Vector3 from, Vector3 to) { var d = to - from; float far = d.magnitude; for (float s = 3; s < far - 2; s += 2) if (flyAir != null && flyAir.Hit(from + d * (s / far))) return false; return true; }

        /// How alarmed they are, 0 to 1. bar: show it on the goal card.
        void EyesTick(float dt, bool bar)
        {
            var me = suitOn ? SuitChest : MePos + Vector3.up; bool dark = suitOn && suitFly.Hush && suitFly.Quiet, loud = suitOn && suitFly.Aloft && !suitFly.Quiet; float up = 0;
            foreach (var e in eyes)
            {
                if (e.Body == null) continue; float t = Time.time * e.Pace + e.Shift;
                if (e.Ride != null) { e.Body.position = e.Ride(); }
                if (e.Who != null)
                {
                    float len = Flat(e.B - e.A).magnitude; bool rest = e.Went <= 0 || e.Went >= len; e.Went += rest ? 0 : dt * 1.35f * (e.Back ? -1 : 1);
                    if (rest) { e.Shift += dt; if (e.Shift > 2.4f) { e.Shift = 0; e.Back = e.Went >= len; e.Went = Mathf.Clamp(e.Went, 0.01f, len - 0.01f); } } var way = e.Back ? e.A - e.B : e.B - e.A; e.Turn = Mathf.MoveTowardsAngle(e.Turn, Yaw(way), dt * 110); e.Body.SetPositionAndRotation(Vector3.Lerp(e.A, e.B, e.Went / Mathf.Max(0.1f, len)), Quaternion.Euler(0, e.Turn, 0)); e.Who.Play(rest ? "idle" : "walk", false, true);
                    e.Head.localRotation = Quaternion.Euler(e.Dip, Mathf.Sin(Time.time * 0.9f) * e.Swing, 0);
                }
                else e.Head.rotation = Quaternion.Euler(e.Dip, e.Turn + Mathf.Sin(t) * e.Swing, 0);
                if (!suitOn) continue; var from = e.Head.position; var to = me - from; float far = to.magnitude; if (loud && far < 58) up = Mathf.Max(up, 0.55f * suitFly.Thrust * (1.2f - far / 58));
                if (far > e.Far || dark && !e.Human || Vector3.Angle(e.Head.forward, to) > e.Half + 1.2f / Mathf.Max(1.5f, far) * 57 || !EyeClear(from, me)) continue; up = Mathf.Max(up, e.Human ? 1.1f : 0.8f);
            }
            alarm = Mathf.Clamp01(alarm + (up > 0 ? up : -0.22f) * dt); if (up > 0 && (alarmBeep -= dt) < 0) { alarmBeep = Mathf.Lerp(0.6f, 0.14f, alarm); Sfx("ui_click_005", 0.5f); Haptics.Hit(0.25f); }
            if (bar) { bool on = alarm > 0.02f; if (on) GoalBar(alarm, Hud.Coral); else if (alarmShows) GoalBar(-1, default); alarmShows = on; }
        }
    }
}
