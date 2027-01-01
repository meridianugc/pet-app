using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// The risky side of flying: Los Halcones' load picked up from a boat, low enough that the coast guard's radar
    /// misses you; the police helicopter that comes after a plane; bridges flown under for cash.
    public partial class Life
    {
        // ---------- The Halcones run ----------

        float flyRadar, runToldLow; int runGoods, runBags; Transform runBoat, runBag; LineRenderer runLine; float runHook; Vector3 runBoatAt; float runBoatYaw;
        const float RadarFloor = 76;        // 250 feet: over this, once you're past the beach, they can see you
        static readonly Vector3 RunBoatStart = new Vector3(640, 0, -1080);

        /// Loads the job up: the boat's out there, the money's paid, nothing's aboard yet.
        void StartHalconesRun()
        {
            int t = FieldTier; runGoods = HalconesGood(); if (runGoods < 0) return; runBags = t >= 3 ? 1500 : t == 2 ? 600 : 250;
            if (InPlane || fieldFlying || fieldPlane == null || planeOut || FlyBlock(Save) != null) return;
            int cost = Mathf.RoundToInt(Goods[runGoods].buy * 0.3f) * runBags; if (Save.money + Save.dirty < cost) { Toast("You need $" + cost.ToString("N0") + " for the load.", true); return; }
            BoardPlane(); if (!InPlane) return;
            PayMixed(cost); flyRadar = 0; runHook = 0; runBoatAt = RunBoatStart; runBoatYaw = 78;
            flyJob = new FlyJob { Kind = 3, Land = Strips()[0] }; flyJob.Stops.Add(new Stop { Name = "The boat", Icon = "motor-boat", At = runBoatAt, Near = 26, Low = -5, High = 26 });
            runBoat = MakeRunBoat(); JobHud(true);
            Hud.Say("Out to the boat and back. Past the beach, stay under 250 feet or the coast guard sees you.", Hud.Gold, 6);
        }

        Transform MakeRunBoat()
        {
            var t = new GameObject("Halcones boat").transform; t.SetParent(transform, false); t.SetPositionAndRotation(runBoatAt, Quaternion.Euler(0, runBoatYaw, 0)); Skylark.Dress(t, "bl-gofast");
            // Two of them aboard, and the load on a line between two poles: that's what your hook takes.
            for (int i = 0; i < 2; i++) { var a = Avatar.Spawn(t, Avatar.Bodies[(3 + i * 4) % Avatar.Bodies.Length].model, 2 + i, i, 10, 4, "Halcon"); a.transform.localPosition = new Vector3(i == 0 ? -0.42f : 0.5f, 0.33f, i == 0 ? 0.0f : -1.2f); a.Play("idle"); }
            var pole = FM("#B9BEC4", 0.6f); foreach (int e in new[] { -1, 1 }) Shapes.Cylinder(t, new Vector3(e * 1.1f, 4.2f, -4.9f), new Vector3(0.07f, 3.4f, 0.07f), pole, "Pole");
            Rope(t, new Vector3(-1.1f, 7.6f, -4.9f), new Vector3(1.1f, 7.6f, -4.9f)); runBag = MakeLoad(t); runBag.localPosition = new Vector3(0, 1.25f, -4.9f); runLine = Rope(t, new Vector3(0, 7.55f, -4.9f), new Vector3(0, 1.8f, -4.9f));
            var lamp = Shapes.Ball(t, new Vector3(0, 2.6f, -3.88f), 0.22f, Shapes.Glow(new Color(2.4f, 1.9f, 1.1f)), "Lamp"); t.gameObject.AddComponent<PlaneSpin>().Init(null, lamp);
            return t;
        }

        LineRenderer Rope(Transform on, Vector3 a, Vector3 b)
        {
            var l = new GameObject("Rope").AddComponent<LineRenderer>(); l.transform.SetParent(on, false); l.useWorldSpace = false; l.positionCount = 2; l.SetPosition(0, a); l.SetPosition(1, b); l.startWidth = l.endWidth = 0.05f; l.sharedMaterial = FM("#D8CBA8", 0.1f); l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return l;
        }

        /// Four duffels strapped together under a net.
        Transform MakeLoad(Transform on)
        {
            var t = new GameObject("Load").transform; t.SetParent(on, false); var bag = FM("#30343A", 0.15f); var strap = FM("#E8742A", 0.2f); var handle = FM("#15171A", 0.3f);
            for (int i = 0; i < 4; i++)
            {
                var p = new Vector3((i % 2 - 0.5f) * 0.52f, (i / 2) * 0.42f, 0); Shapes.RoundedBox(t, p, new Vector3(0.5f, 0.4f, 1.05f), bag, "Duffel", false, 0.18f);
                foreach (int e in new[] { -1, 1 }) Shapes.RoundedBox(t, p + new Vector3(0, 0, e * 0.27f), new Vector3(0.52f, 0.42f, 0.06f), handle, "Strap", false, 0.02f);
            }
            Shapes.RoundedBox(t, new Vector3(0, 0.21f, 0), new Vector3(1.1f, 0.9f, 0.09f), strap, "Sling", false, 0.03f); return t;
        }

        void RunTick(float dt, FlyJob j)
        {
            var f = flyer; var s = j.Stops[0];
            if (runBoat != null)
            {
                // It never stops: ten knots along the coast, nose up and down on the swell.
                runBoatAt += Quaternion.Euler(0, runBoatYaw, 0) * Vector3.forward * 5 * dt; if (runBoatAt.x > 1300) runBoatYaw = 258; else if (runBoatAt.x < 500) runBoatYaw = 78;
                float sway = Time.time; runBoat.SetPositionAndRotation(runBoatAt + Vector3.up * (PocketPet.Town.OceanY + 0.1f * Mathf.Sin(sway * 1.3f)), Quaternion.Slerp(runBoat.rotation, Quaternion.Euler(-3 + 2.2f * Mathf.Sin(sway * 1.1f), runBoatYaw, 3 * Mathf.Sin(sway * 0.8f)), dt)); s.At = runBoatAt;
                if (s.Done && (runBoat.position - f.Pos).sqrMagnitude > 900 * 900) { Destroy(runBoat.gameObject); runBoat = null; }
            }
            // The load swings in under you, then up through the door.
            if (runHook > 0 && runBag != null)
            {
                runHook -= dt; float k = Mathf.SmoothStep(0, 1, Mathf.Clamp01(1 - runHook / 6)); var on = fieldPlane; var hang = new Vector3(Mathf.Sin(Time.time * 2.2f) * 1.6f * (1 - k), Mathf.Lerp(-6.5f, 0.9f, k), Mathf.Lerp(-9, -0.8f, k));
                runBag.position = Vector3.Lerp(runBag.position, on.TransformPoint(hang), 1 - Mathf.Exp(-dt * 14)); runBag.rotation = Quaternion.Slerp(runBag.rotation, on.rotation, dt * 4); runLine.useWorldSpace = true; runLine.SetPosition(0, on.TransformPoint(new Vector3(-0.6f, 0.8f, -0.6f))); runLine.SetPosition(1, runBag.position + Vector3.up * 0.6f);
                if (runHook <= 0) { Destroy(runBag.gameObject); Destroy(runLine.gameObject); runBag = null; Hud.Say("It's aboard. Home, and stay low.", Hud.Mint, 3); }
            }
            // The radar: it only looks out over the water.
            float high = f.Pos.y; bool past = f.Pos.z < PocketPet.Town.SandEdge; bool seen = !f.OnGround && past && high > RadarFloor;
            flyRadar = Mathf.Clamp01(flyRadar + (seen ? dt * Mathf.Lerp(0.07f, 0.34f, Mathf.InverseLerp(RadarFloor, RadarFloor + 120, high)) : -dt * 0.05f));
            if (seen && Time.time > runToldLow) { runToldLow = Time.time + 9; Hud.Say("Too high! Get down under 250 feet.", Hud.Coral, 2.4f); Haptics.Hit(0.4f); }
            if (flyRadar >= 1 && Save.wanted < 3) { Save.wanted = 3; lostFor = 0; flyRadar = 0.6f; Save.heat = Mathf.Min(100, Save.heat + 8); Toast("The coast guard has you on radar. They've sent the helicopter.", true); }
        }

        /// The hook has the line: up it comes.
        void HookLoad(Stop s)
        {
            s.Done = true; runHook = 6; if (runBag != null) { runBag.SetParent(transform, true); runLine.transform.SetParent(transform, true); }
            PlayClip(CarSound.Any("thud"), 0.5f); Haptics.Hit(0.8f); flyShake = 0.4f; Hud.Say("Hooked it!", Hud.Mint, 2);
        }

        void RunDone(FlyJob j)
        {
            j.Down = true;
            if (Save.wanted > 0) { Save.heat = Mathf.Min(100, Save.heat + 14); Toast("You led them right to the field. The load's gone.", true); }
            else
            {
                Save.dealStock[runGoods] += runBags; AddQuality(runGoods, runBags, 3); Save.heat = Mathf.Min(100, Save.heat + 4); Save.fieldRuns++; GainXp(Skill.Driving, 60);
                FlyStars(flyLast < 0.8f ? 3 : flyLast < 1.8f ? 2 : 1); Sfx("jingle_money", 0.6f); Toast(runBags + " " + Goods[runGoods].name.ToLower() + " in your stash. Nobody saw a thing.");
            }
            JobHud(false); flyJob = null; RunOver(); if (!Shooting) Save.Write();
        }

        void RunOver() { if (runBoat != null) Destroy(runBoat.gameObject); if (runBag != null) Destroy(runBag.gameObject); if (runLine != null) Destroy(runLine.gameObject); runBoat = runBag = null; runLine = null; runHook = 0; flyRadar = 0; }

        // ---------- The helicopter ----------

        Vector3 heliV; float heliWait, heliShot, flyHurt; bool heliTold; ParticleSystem hurtSmoke;
        /// How well it can see you right now, for the test tour.
        bool heliSees;

        /// After you in the air: as fast as you are, never closer than a few lengths, and it needs to see you.
        void SkyChase(float dt)
        {
            var f = flyer; if (heli == null)
            {
                heliWait += dt; if (heliWait < 3.5f || !PlaneUp) return;
                BuildHeli(); var back = Quaternion.Euler(0, f.Yaw + 150, 0) * Vector3.forward * 330; heli.position = f.Pos + back + Vector3.up * 50; heliV = f.Velocity * 0.8f; heli.rotation = Quaternion.LookRotation(Flat(-back)); heliTold = false; heliShot = 6;
            }
            if (!heliTold) { heliTold = true; Hud.Say("Police helicopter behind you. Break its line of sight.", Hud.Coral, 4); Haptics.Hit(0.6f); }
            var me = f.Pos + Vector3.up * 1.2f; var to = me - heli.position; float far = to.magnitude;
            // Behind and a little above, drifting from side to side; up and over whatever is in front of it.
            var goal = f.Pos - Quaternion.Euler(0, f.Yaw, 0) * Vector3.forward * 62 + Quaternion.Euler(0, f.Yaw + 90, 0) * Vector3.forward * Mathf.Sin(Time.time * 0.35f) * 30 + Vector3.up * 13;
            float clear = 0; for (int i = 0; i <= 4; i++) { var p = heli.position + heliV * (i * 0.7f); clear = PocketPet.Num.Max(clear, FlyFloor(p) + 16, flyAir != null ? flyAir.Top(p.x, p.z) + 13 : 0); }
            goal.y = Mathf.Max(goal.y, clear); var want = (goal - heli.position) * 0.55f + (f.OnGround ? Vector3.zero : f.Velocity); want.y = Mathf.Clamp((goal.y - heli.position.y) * 0.9f, -14, 17); var flat = Vector3.ClampMagnitude(Flat(want), 59); want = new Vector3(flat.x, want.y, flat.z);
            heliV = Vector3.MoveTowards(heliV, want, dt * 15); heli.position += heliV * dt; if (heli.position.y < clear - 7) heli.position += Vector3.up * Mathf.Min(24 * dt, clear - 7 - heli.position.y);
            // Nose down to go fast, leaning into its turns.
            var side = heli.InverseTransformDirection(want - heliV); var face = Flat(heliV).sqrMagnitude > 64 ? Flat(heliV) : Flat(to); if (face.sqrMagnitude > 0.1f) heli.rotation = Quaternion.Slerp(heli.rotation, Quaternion.LookRotation(face) * Quaternion.Euler(Mathf.Clamp(Flat(heliV).magnitude * 0.27f, 0, 15), 0, Mathf.Clamp(-side.x * 1.6f, -28, 28)), dt * 1.9f);
            SpinHeli(dt); heliSees = far < 420 && !SkyBlocked(heli.position, me);
            heliSpot.enabled = FlyDark > 0.3f && far < 240; if (heliSpot.enabled) { heliSpot.range = 260; heliSpot.transform.rotation = Quaternion.Slerp(heliSpot.transform.rotation, Quaternion.LookRotation(to), dt * 3); }
            if (heliSound != null) heliSound.volume = Mathf.MoveTowards(heliSound.volume, 0.5f * Mathf.InverseLerp(420, 40, far), dt * 0.5f);
            if (heliSees && !flyBail) copSeen = true; if (far > 900) { heli.position = f.Pos + (heli.position - f.Pos).normalized * 700 + Vector3.up * 30; }
            // Three stars and it stops asking nicely.
            if (Save.wanted < 3 || !heliSees || far > 150 || f.OnGround || flyBail) { heliShot = Mathf.Max(heliShot, 1.2f); return; }
            if ((heliShot -= dt) > 0) return; heliShot = UnityEngine.Random.Range(0.9f, 1.9f);
            float skill = Mathf.Lerp(0.42f, 0.12f, far / 150) * (Mathf.Abs(f.Bank) > 25 ? 0.45f : 1); bool hit = UnityEngine.Random.value < skill; var miss = hit ? Vector3.zero : UnityEngine.Random.insideUnitSphere * 5; Tracer(heli.position + heli.forward * 1.5f, me + miss + f.Velocity * 0.05f, 0.07f); PlayClip(Arms.Sound("rifle"), 0.4f * Mathf.InverseLerp(200, 30, far)); if (hit) PlayClip(CarSound.Any("thud"), 0.5f);
            if (!hit) return;
            flyHurt += 0.11f; flyShake = Mathf.Max(flyShake, 0.45f); Haptics.Hit(0.7f); Bullets.Burst(f.Pos + Vector3.up * 1.3f + f.Forward, Vector3.up, -f.Forward, Bullets.Kind.Metal, 1.2f);
            if (flyHurt > 0.45f && hurtSmoke == null) { HurtSmoke(); Hud.Say("The engine's hit. She's losing power.", Hud.Coral, 3); }
            if (flyHurt >= 1) Hud.Say("Engine out! Find somewhere to put her down.", Hud.Coral, 4);
        }

        /// Is something solid between these two?
        bool SkyBlocked(Vector3 a, Vector3 b)
        {
            if (flyAir == null) return false; float d = Vector3.Distance(a, b); int n = Mathf.Clamp(Mathf.CeilToInt(d / 5), 2, 70);
            for (int i = 1; i < n; i++) { var p = Vector3.Lerp(a, b, i / (float)n); if (flyAir.Hit(p) || p.y < FlyFloor(p) - 1.5f) return true; }
            return false;
        }

        void SpinHeli(float dt) { if (heliRotor != null) heliRotor.Rotate(0, 1400 * dt, 0, Space.Self); if (heliTail != null) heliTail.Rotate(2000 * dt, 0, 0, Space.Self); }

        void HurtSmoke()
        {
            hurtSmoke = Cloud("Engine smoke", new Vector3(0, 1.4f, 2.2f), fieldPlane, false, 160); var m = hurtSmoke.main; m.startLifetime = 2.6f; m.startSpeed = 1.2f; m.startSize = new ParticleSystem.MinMaxCurve(0.7f, 1.5f); m.startColor = new Color(0.2f, 0.2f, 0.21f, 0.6f);
            var e = hurtSmoke.emission; e.rateOverTime = 42; var sh = hurtSmoke.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.25f;
            FadePuff(hurtSmoke, 0.5f, 3.2f, new[] { (new Color(0.5f, 0.5f, 0.52f), 0f), (Color.white, 1f) }, new[] { (0f, 0f), (0.8f, 0.08f), (0f, 1f) }); hurtSmoke.Play();
        }

        /// What the bullets did to the engine, and what fixing it costs when you climb out.
        void HurtTick() { if (flyHurt <= 0) return; if (flyHurt >= 1) flyer.Dry = true; else if (flyHurt > 0.45f) flyer.Lever = Mathf.Min(flyer.Lever, 1.1f - flyHurt * 0.55f); }
        void HurtOver(bool wreck) { if (hurtSmoke != null) Destroy(hurtSmoke.gameObject); hurtSmoke = null; heliWait = 0; heliSees = false; if (flyHurt > 0 && !wreck) { int bill = Mathf.RoundToInt(flyHurt * 60) * 100; Save.billsDue += bill; Toast("Bullet holes in the cowling. The shop wants $" + bill.ToString("N0") + "."); } flyHurt = 0; }

        // ---------- Bridges ----------

        int underKey; float underLow, underGap; Vector3 flyWas;

        /// Under a road deck, or between the towers of a real bridge, and out the other side in one piece: that pays,
        /// once a day for each.
        void BridgeTick(float dt)
        {
            var f = flyer; var p = f.Pos; var was = flyWas; flyWas = p; if (f.OnGround) { underKey = 0; return; }
            float deck = Town.DeckAbove(p.x, p.z, p.y + 1.5f, 0.5f);
            if (deck < 9000 && deck - p.y < 60) { if (underKey == 0) underLow = 99; underKey = 1000000 + Mathf.RoundToInt(p.x / 170) * 1000 + Mathf.RoundToInt(p.z / 170); underLow = Mathf.Min(underLow, p.y - flyGround); underGap = 0; }
            else if (underKey != 0 && (underGap += dt) > 0.3f) { int key = underKey; underKey = 0; FlownUnder(key, "Under the bridge", underLow < 3 ? 1000 : 500); }
            // The two big ones over the river: through the red towers of the Bay Bridge, and the arches of the coast bridge.
            const float w = PocketPet.Town.RiverW, e = PocketPet.Town.RiverE; float mid = (w + e) / 2;
            void Gate(int key, string name, float x, float z, float half, float top, int cash) { if ((was.x - x) * (p.x - x) < 0 && Mathf.Abs(p.x - was.x) < 60 && Mathf.Abs(p.z - z) < half && p.y < top) FlownUnder(key, name, cash); }
            foreach (float x in new[] { w + 30, e - 30 }) Gate(1 + (x > mid ? 1 : 0), "Through the Bay Bridge towers", x, PocketPet.Town.BridgeZ, 7, 21, 2500); Gate(3, "Under the arches", mid, PocketPet.Town.CoastZ, 6.5f, 13, 3000);
        }

        void FlownUnder(int key, string what, int cash)
        {
            if (flyCrashed) return; if (Save.bridgeDay != Save.day) { Save.bridgeDay = Save.day; Save.bridges.Clear(); }
            if (Save.bridges.Contains(key)) return; Save.bridges.Add(key); Save.bridgeCount++; Save.money += cash; Sfx("jingle_skill", 0.5f); Haptics.Hit(0.4f); BridgeShow(cash); Hud.Say(what + "!", Hud.Mint, 1.8f);
        }

        RectTransform bridgeUi; float bridgeUntil;
        /// The picture of a bridge and what it paid, for two seconds.
        void BridgeShow(int cash)
        {
            if (flyUi == null) return; if (bridgeUi != null) Destroy(bridgeUi.gameObject); var mid = new Vector2(0.5f, 0.5f); bridgeUi = Ui.Rect("Bridge", flyUi); Ui.Place(bridgeUi, mid, mid, new Vector2(0, 190), new Vector2(420, 130)); bridgeUntil = Time.time + 2.2f;
            var pic = Ui.Panel("Picture", bridgeUi, Color.white, true); pic.type = Image.Type.Simple; pic.raycastTarget = false; Ui.Shadow(pic, 0.3f, 6); Ui.Place(pic.rectTransform, mid, mid, new Vector2(-110, 0), new Vector2(116, 116)); Hud.Art(pic.transform, ActIcons.Art("bridge-at-night"), Vector2.zero, 82);
            var t = Ui.Label("Cash", bridgeUi, "+$" + cash.ToString("N0"), 58, Hud.Mint, true, TextAnchor.MiddleLeft); Ui.Place(t.rectTransform, mid, mid, new Vector2(100, 0), new Vector2(270, 80)); var edge = t.gameObject.AddComponent<Outline>(); edge.effectColor = new Color(0, 0, 0, 0.6f); edge.effectDistance = new Vector2(2, -2);
        }
        void BridgeShowTick() { if (bridgeUi == null) return; float left = bridgeUntil - Time.time; bridgeUi.localScale = Vector3.one * (left > 2 ? Mathf.Lerp(1.3f, 1, (2.2f - left) / 0.2f) : Mathf.Clamp01(left / 0.2f)); if (left <= 0) { Destroy(bridgeUi.gameObject); bridgeUi = null; } }
    }
}
