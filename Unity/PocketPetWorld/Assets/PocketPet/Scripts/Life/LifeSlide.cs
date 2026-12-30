using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Sliding: crouch while you're sprinting and you go down on one hip, a good four meters in half a second, and come up
    /// still sprinting, so the next one can follow. And looking round: hold the eye and slide your thumb, and your head
    /// turns while you keep going where you were going.
    public partial class Life
    {
        const float SlideTime = 0.52f, SlideRest = 0.5f;
        float slideLeft, slideAgain, slideFast; Vector3 slideDir; ParticleSystem slideDust; Image lookImg;

        bool Sliding => slideLeft > 0;
        bool CanSlide => !Sliding && Time.time > slideAgain && You.Run && You.Moving && You.Pace > 4 && !Aiming && !inCover && !Leaping && !OnLadder && rollLeft <= 0 && vaultAt < 0 && !HandsBusy && !dying && !InCar && You.Bike == null && Rooftops.On == null
            && !(You.Swim != null && You.Swim.Swimming) && You.Current == null;

        void Slide()
        {
            slideDir = Flat(You.Heading).normalized; if (slideDir.sqrMagnitude < 0.5f) return;
            slideLeft = SlideTime; slideFast = Mathf.Max(You.Pace, 5.5f); crouched = false; You.ResetAll(); You.Look.Play("idle");
            Sfx("impactSoft_medium_00" + Random.Range(0, 2), 0.45f); SlidePuff(16);
        }

        /// While you're down. The speed goes over into the sprint you come up in.
        bool SlideMove(float dt)
        {
            if (!Sliding) return false;
            slideLeft -= dt; float k = 1 - Mathf.Clamp01(slideLeft / SlideTime); var t = You.transform;
            float v = slideFast * Mathf.Lerp(1.55f, 1.0f, k * k); var step = slideDir * v * dt; var went = You.Slide(step); t.position += went;
            // The thumb still steers a little.
            if (Hud.Stick != null && Hud.Stick.Value.sqrMagnitude > 0.1f) { var s = Hud.Stick.Value; slideDir = Vector3.RotateTowards(slideDir, (Quaternion.Euler(0, Rig.Yaw, 0) * new Vector3(s.x, 0, s.y)).normalized, dt * 0.9f, 0); }
            if (!You.AimYaw.HasValue) t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(slideDir), dt * 18); else t.rotation = Quaternion.Slerp(t.rotation, Quaternion.Euler(0, You.AimYaw.Value, 0), dt * 18);
            if (Random.value < dt * 40) SlidePuff(1);
            bool hit = dt > 0 && went.sqrMagnitude < step.sqrMagnitude * 0.2f; if (hit) slideLeft = 0;
            if (Sliding) return true;
            slideAgain = Time.time + SlideRest; You.MoverCarry = hit ? Vector3.zero : slideDir * slideFast; Sfx("footstep_concrete_00" + Random.Range(0, 5), 0.4f); return true;
        }

        void SlidePuff(int n)
        {
            if (slideDust == null)
            {
                var go = new GameObject("Slide dust"); go.transform.SetParent(transform, false); slideDust = go.AddComponent<ParticleSystem>(); slideDust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var m = slideDust.main; m.loop = false; m.playOnAwake = false; m.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 1.1f); m.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.5f); m.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.5f); m.startColor = new Color(0.72f, 0.62f, 0.48f, 0.42f);
                m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 60; m.gravityModifier = -0.03f; m.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f);
                var e = slideDust.emission; e.enabled = false; var s = slideDust.shape; s.shapeType = ParticleSystemShapeType.Hemisphere; s.radius = 0.22f; go.transform.rotation = Quaternion.Euler(-90, 0, 0);
                var f = slideDust.colorOverLifetime; f.enabled = true; f.color = new ParticleSystem.MinMaxGradient(new Gradient { colorKeys = new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, alphaKeys = new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) } });
                var z = slideDust.sizeOverLifetime; z.enabled = true; z.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, 0.5f, 1, 1.6f));
                var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = Resources.Load<Material>("PocketPet/Particle"); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            slideDust.transform.position = You.transform.position + slideDir * 0.35f + Vector3.up * 0.06f; slideDust.Emit(n);
        }

        // ---------- Looking round ----------

        /// The eye, over the big buttons and clear of the phone: there while you're running or a gun is out.
        void LookRoundTick(bool on)
        {
            if (lookImg == null)
            {
                if (!on) return;
                Hud.RoundButton(Hud.Safe, "eye", HudDark, Color.white, 76, null, out lookImg); AtCorner(lookImg, 300, 520, 38);
                var hold = lookImg.gameObject.AddComponent<HoldButton>(); hold.Changed = v => Rig.LookRound = v; hold.Dragged = d => Rig.LookBy(d);
            }
            if (lookImg.gameObject.activeSelf != on) lookImg.gameObject.SetActive(on);
            if (!on || firing || Aiming) Rig.LookRound = false;
            lookImg.color = Rig.LookRound ? HudOn : HudDark;
        }
    }
}
