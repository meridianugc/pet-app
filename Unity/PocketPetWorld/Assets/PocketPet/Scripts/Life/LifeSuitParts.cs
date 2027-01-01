using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The parts you can bolt onto a suit. Each hangs on its own stand along the rock in the lab: walk up to it and it goes on
    /// the suit you wear, where everybody can see it, and it does what it looks like it does. Tap the empty stand and it's back.
    public partial class Life
    {
        SuitKind suitNow; int suitNowFor;
        /// The suit you're in, with what's bolted on it counted.
        SuitKind SuitNow { get { if (suitNow == null || suitNowFor != SuitIs) SuitTuned(); return suitNow; } }
        void SuitTuned() { suitNow = SuitKind.Of(SuitIs).Copy(); suitNowFor = SuitIs; foreach (var id in PartsOn(SuitIs)) SuitPart.Of(id)?.Does(suitNow); splinters = Mathf.Min(splinters, suitNow.Splinters); }

        List<string> PartsOn(int suit) { var on = new List<string>(); if (SuitKind.Of(suit).Bare) return on; string key = suit + "|"; foreach (var f in Save.suits.fitted) if (f.StartsWith(key)) on.Add(f.Substring(key.Length)); return on; }
        bool PartOn(int suit, string id) => Save.suits.fitted.Contains(suit + "|" + id);

        // ---------- The stands ----------

        class PartStand { public Transform T, Part; public string Id; }
        readonly List<PartStand> stands = new List<PartStand>(); Material standGlow;
        static Vector3 PartStandAt(int i) => Lab.Stand4(i);

        /// One a frame, once you're down there, and what's on the suit isn't on the stand.
        void LabStands()
        {
            if (!Lab.Yours) { PartsAway(); return; } Lab.Stands = true; if (stands.Count < SuitPart.All.Length) { if (Lab.Down && !LabBusy) stands.Add(BuildStand(stands.Count)); return; }
            foreach (var s in stands) { bool here = !PartOn(SuitIs, s.Id); if (s.Part.gameObject.activeSelf != here) s.Part.gameObject.SetActive(here); if (here && Lab.Down) s.Part.localRotation = Quaternion.Euler(0, Mathf.Sin(Time.time * 0.4f + s.T.position.x) * 24, 0); }
        }

        void PartsAway() { foreach (var s in stands) if (s.T != null) Destroy(s.T.gameObject); stands.Clear(); Lab.Stands = false; if (standGlow != null) Destroy(standGlow); standGlow = null; }

        PartStand BuildStand(int i)
        {
            var p = SuitPart.All[i]; var t = new GameObject("Stand: " + p.Name).transform; t.SetParent(transform, false); var at = PartStandAt(i); t.SetPositionAndRotation(at, Quaternion.LookRotation(Flat(Manor.At(4, -69) - at)));
            if (standGlow == null) standGlow = new Material(Shapes.Glow(Shapes.Hex("#FFB066"))); var dark = Shapes.Mat(Shapes.Hex("#202328"), 0.7f); var steel = Shapes.Mat(Shapes.Hex("#8C9096"), 0.75f); var copper = Shapes.Mat(Shapes.Hex("#A8623A"), 0.7f); var k = new Kit();
            // A round foot with a lit edge, a post up the back, and an arm out to each piece.
            k.Cyl(dark, Vector3.zero, 0.54f, 0.07f, 40, true, 0.5f, 0.50f); k.Cyl(standGlow, Vector3.up * 0.07f, 0.47f, 0.012f, 40); k.Cyl(dark, Vector3.up * 0.075f, 0.44f, 0.05f, 40, true, 0.5f, 0.41f); k.Cyl(copper, Vector3.up * 0.125f, 0.075f, 0.05f, 24, true, 0.5f, 0.055f);
            bool wide = p.Id != "slabs"; float mid = p.Id == "slabs" ? 1.62f : 1.36f; k.Tube(steel, new Vector3(0, 0.12f, 0), new Vector3(0, mid + 0.02f, 0), 0.030f, 16); k.Tube(dark, new Vector3(0, 0.75f, 0), new Vector3(0, 0.86f, 0), 0.040f, 16); k.Tube(copper, new Vector3(0, mid - 0.05f, 0), new Vector3(0, mid + 0.04f, 0), 0.042f, 16);
            foreach (int s in new[] { -1, 1 })
            {
                if (wide) { k.Tube(steel, new Vector3(0, mid, 0), new Vector3(s * 0.20f, mid, 0), 0.016f, 12); k.Tube(dark, new Vector3(s * 0.18f, mid, 0), new Vector3(s * 0.225f, mid, 0), 0.026f, 12); }
                else { k.Tube(steel, new Vector3(0, mid, 0), new Vector3(s * 0.10f, mid, 0.13f), 0.014f, 12); k.Tube(steel, new Vector3(0, 1.02f, 0), new Vector3(s * 0.11f, 1.02f, 0.10f), 0.014f, 12); }
            }
            k.Build(t, "Stand", false); return new PartStand { T = t, Id = p.Id, Part = Suit.Loose(p, t, standGlow) };
        }

        // ---------- On and off ----------

        SuitPart fitting; float fitAt; bool fitOn, fitDone;

        /// You see it done: the suit in its case, the part going on, and sparks off the bolts.
        void SwapPart(SuitPart p)
        {
            if (suit == null || suitOn || LabBusy || spray != null || fitting != null) return; if (SuitNow.Bare) { Hud.Say("No room for that on the " + SuitNow.Name + ".", Hud.Gold, 2.4f); return; } Hud.Dial?.Close(); Hud.CloseModal(); You.ResetAll();
            fitting = p; fitAt = 0; fitOn = !PartOn(SuitIs, p.Id); fitDone = false; Sfx("shop_wrench", 0.5f); PartsLook();
        }

        void PartsLook()
        {
            if (fitting == null) return; if (suit == null || suitOn || !Lab.Down) { BoltNow(); fitting = null; return; }
            float dt = Mathf.Min(Time.deltaTime, 0.05f); fitAt += dt; if (!fitDone && fitAt > 0.55f) BoltNow();
            var at = suit.transform.position; float low = fitting.Id == "burners" ? 0.5f : fitting.Id == "cells" ? 0.85f : fitting.Id == "racks" ? 1.6f : 1.15f, q = Mathf.SmoothStep(0, 1, fitAt / 2.6f), a = suit.transform.eulerAngles.y + Mathf.Lerp(-42, 38, q); var look = at + Vector3.up * low; var eye = at + Quaternion.Euler(0, a, 0) * Vector3.forward * 2.7f + Vector3.up * (low + 0.35f);
            Rig.Mode = CameraRig.View.Scope; Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye)); Rig.Cam.fieldOfView = 44; Rig.Cam.nearClipPlane = 0.08f; Rig.Focus = at;
            if (fitAt < 2.6f) return; fitting = null; Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Snap();
        }

        void BoltNow()
        {
            if (fitDone) return; fitDone = true; string key = SuitIs + "|" + fitting.Id; Save.suits.fitted.Remove(key); if (fitOn) Save.suits.fitted.Add(key); if (!Shooting) Save.Write(); SuitTuned(); splinters = suitNow.Splinters; if (suit == null) return; suit.Fit(PartsOn(SuitIs));
            var at = suit.transform.position; float up = fitting.Id == "burners" ? 0.4f : fitting.Id == "cells" ? 0.75f : fitting.Id == "racks" ? 1.65f : 1.3f; var side = suit.transform.right; foreach (int s in new[] { -1, 1 }) Bullets.Burst(at + side * s * 0.26f + Vector3.up * up, side * s + Vector3.up * 0.4f, -side * s, Bullets.Kind.Metal, 0.8f);
            Sfx("impactPlate_heavy_001", 0.6f); PlayClip(AirSounds.Clip("under_latch"), 0.6f); Haptics.Hit(0.6f); Hud.Say(fitOn ? fitting.Good + ", " + fitting.Bad + "." : fitting.Name + " back on their stand.", Hud.Gold, 2.4f);
        }
    }
}
