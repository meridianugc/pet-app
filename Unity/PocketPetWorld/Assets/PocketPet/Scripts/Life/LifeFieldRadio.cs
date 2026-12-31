using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// The radio: what the company can send you in a fight. A drone that marks everybody for a while, smoke, mortars, a run by
    /// Kite with the door guns, a crate under a parachute. You get so many of each on a contract, then they're gone.
    public partial class Life
    {
        enum Call { Drone, Smoke, Mortars, Kite, Supplies }
        static readonly (string icon, string name, string does, int most)[] FieldCalls =
        {
            ("drone", "Scout drone", "Marks everyone it sees for 25 seconds", 2), ("smoke", "Smoke", "A wall of it where you point. They can't see through", 2), ("mortar", "Mortars", "Eight rounds where you point. Stay well back", 1),
            ("heli", "Kite", "Comes down the street with the door guns going", 1), ("supply", "Supplies", "Plates, grenades and a medic's bag, by parachute", 1),
        };
        readonly int[] callsLeft = new int[5]; Image radioImg; string radioPic = "radio"; int marking = -1; float markUntil, droneUntil; Transform markRing, scout; LineRenderer markLine;
        readonly List<(Vector3 at, float until, ParticleSystem cloud)> smokes = new List<(Vector3, float, ParticleSystem)>(); readonly List<Image> droneTags = new List<Image>();
        Transform supplyCrate, crateChute; Vector3 crateAt; float crateFall = -1; const float SmokeWide = 4.4f;

        void RadioFresh() { for (int i = 0; i < 5; i++) callsLeft[i] = FieldCalls[i].most + (i == 0 && RoleIs(DroneHand) ? 3 : 0) + (InKarsaCity && Save.tourDay > 0 ? (HasUp(UpArmory) && i != 3 ? 1 : 0) + (HasUp(UpPad) && i == 3 ? 1 : 0) : 0); marking = -1; droneUntil = 0; }

        void PressRadio()
        {
            if (marking >= 0) { var at = MarkSpot(); int k = marking; marking = -1; Answer((Call)k, at); return; }
            var items = new List<RadialDial.Item>();
            for (int i = 0; i < FieldCalls.Length; i++)
            {
                int k = i; var c = FieldCalls[i]; bool busy = i == (int)Call.Kite && kiteAt >= 0;
                items.Add(new RadialDial.Item { Label = c.name, Sub = callsLeft[i] <= 0 ? "None left on this one" : c.does, Tag = callsLeft[i] > 0 ? callsLeft[i].ToString() : "", Art = Icons.Get(c.icon), Enabled = callsLeft[i] > 0 && !busy, Pick = () => RadioOrder((Call)k) });
            }
            Hud.OpenDial("Radio", items);
        }

        void RadioOrder(Call c)
        {
            if (c == Call.Drone || c == Call.Kite) { Answer(c, You.transform.position); return; }
            marking = (int)c; markUntil = Time.time + 14; Sfx("ui_open_002", 0.4f);
        }

        Vector3 MarkSpot()
        {
            var cam = Rig.Cam.transform; float ground = You.transform.position.y; var me = Flat(You.transform.position); Vector3 at;
            if (FightMap.On && FightMap.Ray(cam.position, cam.forward, 60, out var hit, false, true)) at = hit.Point + Flat(hit.Normal) * 0.7f;
            else at = cam.forward.y < -0.02f ? cam.position + cam.forward * Mathf.Min(60, (ground - cam.position.y) / cam.forward.y) : cam.position + Flat(cam.forward).normalized * 45;
            var d = Flat(at) - me; if (d.magnitude > 55) at = me + d.normalized * 55; at.y = ground; return at;
        }

        void Answer(Call c, Vector3 at)
        {
            if (callsLeft[(int)c] <= 0) return; callsLeft[(int)c]--;
            switch (c)
            {
                case Call.Drone: Radio("Harrow", "Two-One, eyes are over you now.", 2.4f); droneUntil = Time.time + (RoleIs(DroneHand) ? 45 : 25); break;
                case Call.Smoke: Radio("Harrow", "Two-One, smoke on its way.", 2); StartCoroutine(SmokeDown(at)); break;
                case Call.Mortars: Radio("Harrow", "Rounds out. Keep your heads down.", 2.6f); StartCoroutine(MortarsDown(at)); break;
                case Call.Kite: SendKite(); break;
                case Call.Supplies: Radio("Harrow", "Crate's away. Look up.", 2.4f); DropCrate(at); break;
            }
        }

        // ---------- Smoke ----------

        IEnumerator SmokeDown(Vector3 at)
        {
            yield return new WaitForSeconds(0.7f); StartCoroutine(Whistle(at, 0.9f)); yield return new WaitForSeconds(0.9f); if (!OnContract) yield break;
            Sfx("blast", 0.3f * Mathf.Clamp01(1.1f - Flat(at - You.transform.position).magnitude / 70)); var can = WarProps.Put("smokecan", warLoose != null ? warLoose : transform); can.SetPositionAndRotation(at + Vector3.up * 0.04f, Quaternion.Euler(90, Random.value * 360, 0));
            var go = new GameObject("Smoke screen"); go.transform.position = at; var p = go.AddComponent<ParticleSystem>(); p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            float k = WarLight.Night ? 0.05f : 0.72f; var m = p.main; m.loop = false; m.duration = 15; m.startLifetime = new ParticleSystem.MinMaxCurve(6, 8); m.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.3f); m.startSize = new ParticleSystem.MinMaxCurve(2.6f, 4.2f);
            m.startColor = new Color(k, k * 0.98f, k * 0.94f, 0.62f); m.maxParticles = 70; m.simulationSpace = ParticleSystemSimulationSpace.World; m.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f); m.gravityModifier = -0.004f;
            var e = p.emission; e.rateOverTime = 7; e.SetBursts(new[] { new ParticleSystem.Burst(0, 16), new ParticleSystem.Burst(0.6f, 12) }); var s = p.shape; s.shapeType = ParticleSystemShapeType.Sphere; s.radius = 2.2f; s.position = Vector3.up * 1.1f; s.scale = new Vector3(1, 0.5f, 1);
            var l = p.limitVelocityOverLifetime; l.enabled = true; l.dampen = 0.12f; l.limit = 0.2f; var z = p.sizeOverLifetime; z.enabled = true; z.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, 0.35f, 1, 1.35f)); var r = p.rotationOverLifetime; r.enabled = true; r.z = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);
            var f = p.colorOverLifetime; f.enabled = true; f.color = new ParticleSystem.MinMaxGradient(new Gradient { colorKeys = new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, alphaKeys = new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.12f), new GradientAlphaKey(0.8f, 0.7f), new GradientAlphaKey(0, 1) } });
            var look = go.GetComponent<ParticleSystemRenderer>(); look.sharedMaterial = Resources.Load<Material>("PocketPet/Particle"); look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; look.maxParticleSize = 1.2f;
            p.Play(); smokes.Add((at, Time.time + 19, p)); Destroy(go, 24);
        }

        /// A screen of smoke stands between two people.
        bool Smoked(Vector3 a, Vector3 b)
        {
            if (smokes.Count == 0) return false; Vector3 p = Flat(a), q = Flat(b), d = q - p; float len = d.magnitude; if (len < 2) return false;
            foreach (var (at, until, _) in smokes)
            {
                float since = until - Time.time; if (since < 0 || since > 18) continue; var c = Flat(at); float k = Mathf.Clamp01(Vector3.Dot(c - p, d) / (len * len)); if ((p + d * k - c).magnitude < SmokeWide * 0.72f) return true;
            }
            return false;
        }

        // ---------- Mortars ----------

        IEnumerator MortarsDown(Vector3 at)
        {
            for (int i = 0; i < 3; i++) { PlayClip(Resources.Load<AudioClip>("PocketPet/Places/thunder_far"), 0.22f); yield return new WaitForSeconds(0.35f); }
            yield return new WaitForSeconds(1.1f);
            for (int i = 0; i < 8; i++)
            {
                if (!OnContract || karsa == null) yield break; var off = Random.insideUnitCircle * (i == 0 ? 1.2f : 6); var hit = at + new Vector3(off.x, 0, off.y); StartCoroutine(Shell(hit)); yield return new WaitForSeconds(Random.Range(0.35f, 0.75f));
            }
        }
        IEnumerator Shell(Vector3 at) { yield return Whistle(at, 1.0f); if (!OnContract || karsa == null) yield break; Blow(at, 7.5f, 170, true, 1.35f); WarLight.Flash(at + Vector3.up * 1.5f, 30, 26, 0.2f); }

        static AudioClip whistle;
        /// Something falling, for this long: the pitch comes down with it.
        IEnumerator Whistle(Vector3 at, float secs)
        {
            if (whistle == null)
            {
                const int Rate = 22050; int n = Rate; var d = new float[n]; double turn = 0; var r = new System.Random(5); float air = 0;
                for (int i = 0; i < n; i++) { float t = i / (float)n; turn += Mathf.Lerp(2300, 780, t * t) / Rate; air = Mathf.Lerp(air, (float)r.NextDouble() * 2 - 1, 0.25f); d[i] = (Mathf.Sin((float)(turn * 2 * System.Math.PI)) * 0.35f + air * 0.5f) * t * t * Mathf.Clamp01((1 - t) * 40); }
                whistle = AudioClip.Create("Falling", n, 1, Rate, false); whistle.SetData(d, 0);
            }
            PlayClip(whistle, 0.6f * Mathf.Clamp01(1.15f - Flat(at - You.transform.position).magnitude / 90)); yield return new WaitForSeconds(secs);
        }

        // ---------- The crate ----------

        void DropCrate(Vector3 at)
        {
            // Somewhere a person can walk up to.
            if (!WalkableHere(at)) for (int i = 0; i < 40; i++) { var o = Random.insideUnitCircle * (1 + i * 0.25f); var q = at + new Vector3(o.x, 0, o.y); if (WalkableHere(q)) { at = q; break; } }
            if (supplyCrate != null) Destroy(supplyCrate.gameObject); crateAt = at; crateFall = 0; supplyCrate = WarProps.Put("crate", warLoose != null ? warLoose : transform); supplyCrate.rotation = Quaternion.Euler(0, Random.value * 360, 0); crateChute = WarProps.Put("chute", supplyCrate);
        }

        void CrateTick(float dt)
        {
            if (supplyCrate == null) return;
            if (crateFall >= 0)
            {
                crateFall += dt; float k = crateFall / 7.5f; float h = Mathf.Lerp(34, 0, k); var sway = new Vector3(Mathf.Sin(crateFall * 1.3f), 0, Mathf.Cos(crateFall * 1.1f)) * (0.9f * (1 - k));
                supplyCrate.position = crateAt + sway + Vector3.up * h; supplyCrate.rotation = Quaternion.Euler(Mathf.Sin(crateFall * 1.7f) * 5 * (1 - k), supplyCrate.eulerAngles.y + dt * 6, Mathf.Cos(crateFall * 1.4f) * 5 * (1 - k));
                if (k >= 1) { crateFall = -1; supplyCrate.position = crateAt; supplyCrate.rotation = Quaternion.Euler(0, supplyCrate.eulerAngles.y, 0); Sfx("impactWood_light_000", 0.9f); Bullets.Burst(crateAt, Vector3.up, Vector3.down, Bullets.Kind.Stone, 2.4f); }
                return;
            }
            if (crateChute != null) { float s = crateChute.localScale.y - dt * 0.55f; if (s < 0.05f) { Destroy(crateChute.gameObject); crateChute = null; } else { crateChute.localScale = new Vector3(1 + (1 - s) * 0.25f, s, 1 + (1 - s) * 0.25f); crateChute.localPosition += new Vector3(dt * 0.9f, 0, 0); } }
            if (Flat(supplyCrate.position - You.transform.position).magnitude > 1.7f) return;
            Save.plates = PlatesMost; Save.armor = ArmorFull; Save.hp = 100; yourLimp = 0; Save.throwables[0] = Mathf.Min(ThrowMost, Save.throwables[0] + 2); chargesLeft = Mathf.Max(chargesLeft, 2); foreach (var a in squad) if (!a.Down) a.Hp = 100;
            Sfx("ui_confirmation_002", 0.6f); Sfx("impactPlate_light_000", 0.6f); Hud.Say("Plates, grenades, patched up", Hud.Mint, 2); Destroy(supplyCrate.gameObject); supplyCrate = null;
        }

        // ---------- Every frame ----------

        void RadioTick(float dt, bool show)
        {
            smokes.RemoveAll(s => s.until < Time.time); bool on = show && OnContract && !lakeOn && mission >= 0 && squad.Exists(a => a.Active); CrateTick(dt); ScoutTick(dt);
            if (radioImg == null) { if (!on) return; Hud.RoundButton(combatUi, "radio", HudDark, Color.white, 88, PressRadio, out radioImg); AtLeft(radioImg, 350, 330, 44); Hud.AddCaption(radioImg.transform, "Radio"); }
            Show(radioImg, on); if (!on || Time.time > markUntil || dying) marking = -1; SetIcon(radioImg, ref radioPic, marking >= 0 ? FieldCalls[marking].icon : "radio", marking >= 0 ? "Send it" : "Radio"); radioImg.color = marking >= 0 ? HudReady : HudDark;
            if (marking < 0) { if (markRing != null && markRing.gameObject.activeSelf) markRing.gameObject.SetActive(false); return; }
            if (markRing == null)
            {
                markRing = new GameObject("Mark").transform; markRing.SetParent(transform, false); markLine = markRing.gameObject.AddComponent<LineRenderer>(); markLine.sharedMaterial = new Material(Resources.Load<Material>("PocketPet/Particle")); markLine.useWorldSpace = false; markLine.loop = true; markLine.positionCount = 40; markLine.alignment = LineAlignment.TransformZ;
                markLine.widthMultiplier = 0.16f; markLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; for (int i = 0; i < 40; i++) { float a = i * Mathf.PI / 20; markLine.SetPosition(i, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0)); }
            }
            markRing.gameObject.SetActive(true); float wide = marking == (int)Call.Mortars ? 7 : marking == (int)Call.Smoke ? SmokeWide : 1.4f; var tint = marking == (int)Call.Mortars ? new Color(1, 0.3f, 0.2f, 0.9f) : new Color(1, 0.82f, 0.4f, 0.9f); markLine.startColor = markLine.endColor = tint;
            markRing.SetPositionAndRotation(MarkSpot() + Vector3.up * 0.12f, Quaternion.Euler(90, 0, 0)); markRing.localScale = Vector3.one * wide * (1 + 0.03f * Mathf.Sin(Time.time * 7));
        }

        /// The drone hangs over the street, and everybody it sees has a mark over them, walls or not.
        void ScoutTick(float dt)
        {
            bool on = Time.time < droneUntil && OnContract;
            if (on && scout == null) { scout = WarProps.Put("drone", warLoose != null ? warLoose : transform); for (int i = 0; i < 4; i++) { var b = WarProps.Put("blade", scout); b.localPosition = new Vector3(i % 2 == 0 ? -0.21f : 0.21f, 0.05f, i < 2 ? -0.2f : 0.2f); } scout.position = You.transform.position + new Vector3(0, 26, -14); }
            if (scout != null)
            {
                var goal = You.transform.position + Flat(Rig.Cam.transform.forward).normalized * 9 + Vector3.up * (on ? 9.5f : 34) + new Vector3(Mathf.Sin(Time.time * 0.7f) * 2.4f, Mathf.Sin(Time.time * 1.9f) * 0.2f, Mathf.Cos(Time.time * 0.5f) * 2.4f); var was = scout.position; scout.position = Vector3.MoveTowards(was, Vector3.Lerp(was, goal, dt * 1.6f), dt * 14);
                var v = (scout.position - was) / Mathf.Max(dt, 1e-3f); scout.rotation = Quaternion.Slerp(scout.rotation, Quaternion.Euler(v.z * 1.6f, Rig.Yaw, -v.x * 1.6f), dt * 4); foreach (Transform b in scout) if (b.name == "blade") b.Rotate(0, 2600 * dt, 0, Space.Self);
                if (!on && scout.position.y > You.transform.position.y + 28) { Destroy(scout.gameObject); scout = null; }
            }
            int n = 0;
            if (on && Hud.Walking) foreach (var f in foes)
            {
                if (!f.Active || f.Team != 2 || n >= 14) continue; var v = Rig.Cam.WorldToViewportPoint(BodyParts.Of(f.Body).Head + Vector3.up * 0.32f); if (v.z < 0.5f || v.x < 0 || v.x > 1 || v.y < 0 || v.y > 1) continue;
                if (n >= droneTags.Count) { var t = Ui.Panel("Seen", Hud.Root, new Color(1, 0.29f, 0.24f, 0.95f)); t.sprite = null; t.raycastTarget = false; t.transform.SetAsFirstSibling(); var r0 = t.rectTransform; r0.anchorMin = r0.anchorMax = Vector2.zero; r0.pivot = Vector2.one / 2; r0.localRotation = Quaternion.Euler(0, 0, 45); t.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.6f); droneTags.Add(t); }
                var tag = droneTags[n++]; Show(tag, true); var size = Hud.Root.rect.size; tag.rectTransform.anchoredPosition = new Vector2(v.x * size.x, v.y * size.y); tag.rectTransform.sizeDelta = Vector2.one * Mathf.Clamp(130 / v.z, 9, 17);
            }
            for (int i = n; i < droneTags.Count; i++) Show(droneTags[i], false);
        }

        void RadioGone()
        {
            marking = -1; droneUntil = 0; crateFall = -1; foreach (var (_, _, c) in smokes) if (c != null) Destroy(c.gameObject); smokes.Clear(); if (supplyCrate != null) Destroy(supplyCrate.gameObject); supplyCrate = null; if (scout != null) Destroy(scout.gameObject); scout = null;
            if (markRing != null) markRing.gameObject.SetActive(false); foreach (var t in droneTags) Show(t, false); if (radioImg != null) Show(radioImg, false);
        }
    }
}
