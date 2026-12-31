using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Dropping in: you stand in the back of the company's freighter, the light goes green, you walk off the ramp and fall three
    /// thousand feet with two of the others beside you. Pull when you dare, steer, and put it on the roof. Through your own eyes or from
    /// behind, by day or in the dark. Dry Lake uses it twice; contracts can start with it.
    public partial class Life
    {
        enum Dive { None, Aboard, Falling, Canopy, Landed }
        Dive drop; Transform dropPlane, dropLight; Vector3 dropAt, dropGoal, dropV, dropInside; float dropT, dropYaw, dropPitch, dropFar, dropNear, dropFov; readonly List<(Avatar who, Transform wing, Vector3 off, float go)> dropMates = new List<(Avatar, Transform, Vector3, float)>(); readonly List<Transform> dropProps = new List<Transform>(); bool dropGreen, dropHard; Light dropLamp; Transform dropMark; Renderer[] dropSkin; bool dropHid; System.Action<float, bool> dropDone;
        const float DropHigh = 915, DropSpeed = 46;
        Transform DropRoot => lakeOn ? lakeLoose : tourLoose;

        /// Into the plane, already on its way: goal is where to put your feet, and what to do once they're there.
        void DropStart(Vector3 goal, System.Action<float, bool> done)
        {
            dropGoal = goal; dropDone = done; drop = Dive.Aboard; dropT = 0; dropGreen = dropHard = false; lakeRide = armyScript = lakeNoGun = true; You.ResetAll(); gunOut = false; LeaveCover(); ShowPlayer(false); Rig.Mode = CameraRig.View.Scope;
            dropFar = Rig.Cam.farClipPlane; dropNear = Rig.Cam.nearClipPlane; dropFov = Rig.Cam.fieldOfView; Rig.Cam.farClipPlane = 3200; Rig.Cam.nearClipPlane = 0.1f; flyLook = flyLookUp = 0; flyShake = 0; chuteOpen = false; chuteFull = chuteClock = chuteSwing = chuteLean = 0; dropMates.Clear(); dropProps.Clear();
            var from = new Vector3(goal.x - 4, goal.y + DropHigh, goal.z - 640); dropPlane = WarProps.Put("jumpplane", DropRoot); dropPlane.position = from;
            foreach (float x in new[] { -9.2f, -4.6f, 4.6f, 9.2f }) { var p = WarProps.Put("jumpprop", dropPlane); p.localPosition = new Vector3(x, 2.72f, 10.6f - Mathf.Abs(x) * 0.03f); dropProps.Add(p); }
            var box = Shapes.RoundedBox(dropPlane, new Vector3(1.36f, 1.72f, 0.06f), new Vector3(0.10f, 0.16f, 0.06f), Shapes.Glow(Shapes.Hex("#FF2A1E")), "Light", false, 0.02f); dropLight = box.transform; dropLamp = new GameObject("Jump light").AddComponent<Light>(); dropLamp.transform.SetParent(dropPlane, false); dropLamp.transform.localPosition = new Vector3(0.7f, 1.9f, 1.4f); dropLamp.type = LightType.Point; dropLamp.range = 9; dropLamp.intensity = 2.2f; dropLamp.color = new Color(1, 0.2f, 0.12f); dropLamp.shadows = LightShadows.None;
            chuteMan = DropMan(Save.body, Save.skin, Save.hair, "You"); chuteMan.transform.SetParent(dropPlane, false); dropInside = new Vector3(0, 0, 7.6f); dropYaw = 180; dropPitch = 4;
            int n = 0; foreach (int i in dropAlone ? new int[0] : new[] { 0, 3 }) { var b = DropMan(SquadModels[i], (i * 2 + 1) % 6, (i * 3) % 8, SquadNames[i]); b.transform.SetParent(dropPlane, false); b.transform.localPosition = new Vector3(n == 0 ? -0.55f : 0.6f, 0, 2.6f + n * 1.4f); b.transform.localRotation = Quaternion.Euler(0, 180, 0); b.Play("idle", true, true); dropMates.Add((b, null, new Vector3(n == 0 ? -5.5f : 6.5f, 1.5f - n * 3, 5 + n * 3), 0.2f + n * 0.7f)); n++; }
            dropSkin = null; dropHid = false; MakeCanopy(); dropMark = LandingRing(goal); FlySounds(true); if (flyIdle != null) flyIdle.volume = 0;
            if (dropAlone) Hud.Say("The pilot holds up one finger. One pass. No second one.", Hud.Gold, 4); else Radio("Dalton", WarLight.Night ? "Same roof, no sun. Goggles on. Follow the ring and trust your hands." : "Light goes green, you walk. Don't run, don't think. See the ring down there? That's a roof. Be on it.", 4.8f); if (objBeacon != null) objBeacon.SetActive(false);
        }

        /// A ring painted on the roof, with a dot in the middle: seen from both sides, sized to its transform.
        Transform LandingRing(Vector3 at)
        {
            const int N = 48; var v = new Vector3[N * 4 + 4]; var ix = new List<int>(); void Band(int from, float a, float b)
            {
                for (int i = 0; i <= N; i++) { float q = i * Mathf.PI * 2 / N; var d = new Vector3(Mathf.Cos(q), 0, Mathf.Sin(q)); v[from + i * 2] = d * a; v[from + i * 2 + 1] = d * b; if (i == N) continue; int k = from + i * 2; ix.AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 }); }
            }
            Band(0, 0.41f, 0.5f); Band(N * 2 + 2, 0, 0.055f); var n = new Vector3[v.Length]; for (int i = 0; i < n.Length; i++) n[i] = Vector3.up; var m = new Mesh { name = "Landing ring", vertices = v, normals = n }; m.SetTriangles(ix, 0); m.RecalculateBounds();
            var go = new GameObject("Where to land"); go.transform.SetParent(DropRoot, false); go.transform.position = at + Vector3.up * 0.07f; go.transform.localScale = new Vector3(3.4f, 1, 3.4f); go.AddComponent<MeshFilter>().sharedMesh = m; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = Shapes.Glow(new Color(1, 0.72f, 0.2f)); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return go.transform;
        }

        Avatar DropMan(string model, int skin, int hair, string name)
        {
            var b = Avatar.Spawn(DropRoot, model, skin, hair, 111, 111, name, -1, 1, 2); ArmyKit.Hat(b, ArmyKit.Helmet); Vests.Wear(b, 2, CamoHex); Shapes.RoundedBox(b.transform, new Vector3(0, 1.22f, -0.27f), new Vector3(0.36f, 0.50f, 0.18f), FM("#4B4A3A", 0.2f), "Pack", false, 0.06f); return b;
        }

        static Vector3 DropLocal(Vector3 inside) { float z = inside.z; return new Vector3(inside.x, z < 0 ? z * 0.303f : 0, z); }

        /// How high the ground is under you: the roofs of the compound count.
        float DropFloor(Vector3 p)
        {
            if (karsa.Varos != null) { foreach (var l in karsa.Varos.Ladders) if (l.foot.Contains(new Vector2(p.x, p.z))) return l.top; return 0; }
            float x = p.x - karsa.O.x, z = p.z - karsa.O.z; if (x > 45.7f && x < 66.3f && z > 131.7f && z < 146.3f) return 3.52f; if (x > 66.3f && x < 75.7f && z > 112.8f && z < 121.2f || x > 38.3f && x < 46.2f && z > 113.8f && z < 122.2f) return 3.12f; return 0;
        }

        void DropTick(float dt)
        {
            if (drop == Dive.None) return; dropT += dt; var stick = Hud.Busy ? Vector2.zero : Hud.Stick.Value; foreach (var p in dropProps) if (p != null) p.Rotate(0, 0, 1900 * dt, Space.Self); if (dropPlane != null) dropPlane.position += Vector3.forward * DropSpeed * dt; FlyLooking(dt);
            if (drop == Dive.Aboard) { DropAboard(dt, stick); return; }
            if (dropPlane != null && dropPlane.position.z - dropAt.z > 1500) { Destroy(dropPlane.gameObject); dropPlane = null; }
            DropMates(dt); if (drop == Dive.Landed) { DropView(dt); return; }
            chuteClock += dt; float floor = DropFloor(dropAt), high = dropAt.y - floor; bool open = chuteOpen; if (!open && high < 105) OpenChute(); if (!open && chuteOpen) { drop = Dive.Canopy; SkyPose.On(chuteMan).Hangs = true; }
            var way = Quaternion.Euler(0, dropYaw, 0); Vector3 want; float quick; var wind = new Vector3(1.3f, 0, 0.6f);
            if (!chuteOpen) { dropYaw += stick.x * 58 * dt; want = way * new Vector3(0, 0, 3 + Mathf.Max(0, stick.y) * 17) + wind; want.y = -52 - Mathf.Max(0, stick.y) * 7 - Mathf.Min(0, stick.y) * 6; quick = 0.34f; }
            else
            {
                chuteFull = Mathf.MoveTowards(chuteFull, 1, dt / 1.7f); chuteLean = Mathf.Lerp(chuteLean, stick.x, 1 - Mathf.Exp(-dt * 3)); dropYaw += chuteLean * 64 * dt * chuteFull; float brake = Mathf.Max(0, -stick.y), dive = Mathf.Max(0, stick.y);
                want = way * new Vector3(0, 0, Mathf.Lerp(10.5f + dive * 4, 3.6f, brake)) + wind; want.y = -Mathf.Lerp(5.6f + dive * 5 + Mathf.Abs(chuteLean) * 2.4f, high < 12 ? 1.7f : 3.6f, brake); want.y = Mathf.Lerp(-46, want.y, Mathf.Pow(chuteFull, 0.6f)); quick = 0.5f + chuteFull * 1.6f;
            }
            dropV = Vector3.Lerp(dropV, want, 1 - Mathf.Exp(-dt * quick)); var next = dropAt + dropV * dt; float under = DropFloor(next);
            // Into the side of a house: you slide down the wall instead of through it.
            if (under > floor + 0.5f && next.y < under - 0.25f) { next.x = dropAt.x; next.z = dropAt.z; dropV.x *= 0.2f; dropV.z *= 0.2f; under = floor; }
            dropAt = next; chuteSwing = Mathf.Lerp(chuteSwing, 2.5f, dt * 0.8f); var t = chuteMan.transform; t.position = dropAt; var lean = chuteOpen ? Quaternion.Euler(Mathf.Sin(chuteClock * 1.9f) * chuteSwing * 0.5f + stick.y * 7, dropYaw, -chuteLean * 24 + Mathf.Sin(chuteClock * 1.5f) * chuteSwing * 0.6f) : Quaternion.Euler(Mathf.Lerp(20, 76 + stick.y * 12, chuteClock / 1.2f), dropYaw, -stick.x * 22 + Mathf.Sin(chuteClock * 1.6f) * 4);
            t.rotation = Quaternion.Slerp(t.rotation, lean, 1 - Mathf.Exp(-dt * 5)); if (chuteWing != null) chuteWing.localScale = new Vector3(Mathf.SmoothStep(0.08f, 1, chuteFull), Mathf.Lerp(0.9f, 1, chuteFull), Mathf.Lerp(0.3f, 1, chuteFull)); flyShake = Mathf.MoveTowards(flyShake, 0, dt * 1.4f);
            if (flyWind != null) { float q = Mathf.InverseLerp(4, 54, dropV.magnitude); flyWind.volume = 0.06f + q * 0.65f; flyWind.pitch = 0.85f + q * 0.4f; } if (flyEngine != null) flyEngine.volume = dropPlane == null ? 0 : 0.35f * Mathf.InverseLerp(420, 10, (dropPlane.position - dropAt).magnitude);
            if (chuteUi != null) { float feet = Mathf.Max(0, high) * 3.28f; Show(chuteFeet, Mathf.RoundToInt(feet / (feet > 200 ? 10 : 1)) * (feet > 200 ? 10 : 1)); chuteHand.localRotation = Quaternion.Euler(0, 0, 135 - Mathf.Clamp01(feet / 3000) * 270); chuteButton.transform.localScale = Vector3.one * (1 + 0.05f * Mathf.Sin(Time.time * (high < 220 ? 16 : 7))); }
            objective = dropGoal; if (dropAt.y <= under + 0.04f) DropDown(under); DropView(dt);
        }

        /// On your feet in the hold: the stick walks you, the ramp goes down, and then there's nothing under it.
        void DropAboard(float dt, Vector2 stick)
        {
            if (!dropGreen && dropT > 6.5f) { dropGreen = true; dropLight.GetComponent<Renderer>().sharedMaterial = Shapes.Glow(Shapes.Hex("#2BE86A")); dropLamp.color = new Color(0.2f, 1, 0.42f); Sfx("ui_confirmation_002", 0.9f); Haptics.Hit(0.7f); if (dropAlone) Hud.Say("GREEN", Hud.Mint, 1.4f); else Radio("Dalton", "GREEN! Go, go, go!", 1.8f); }
            if (flyEngine != null) flyEngine.volume = 0.34f; if (flyWind != null) flyWind.volume = Mathf.Lerp(0.55f, 0.2f, dropInside.z / 8);
            float look = dropYaw + flyLook; var go = Quaternion.Euler(0, look, 0) * new Vector3(stick.x, 0, stick.y) * 2.6f; dropInside += go * dt; dropInside.x = Mathf.Clamp(dropInside.x, -0.95f, 0.95f); dropInside.z = Mathf.Clamp(dropInside.z, dropGreen ? -3.6f : 0.7f, 10.4f); bool walks = go.sqrMagnitude > 0.2f; var t = chuteMan.transform; t.localPosition = DropLocal(dropInside); if (walks) t.localRotation = Quaternion.Slerp(t.localRotation, Quaternion.LookRotation(go), dt * 8); else t.localRotation = Quaternion.Slerp(t.localRotation, Quaternion.Euler(0, look, 0), dt * 5); chuteMan.Play(walks ? "walk" : "idle", false, true);
            // The two before you don't wait to be asked.
            if (dropGreen) for (int i = 0; i < dropMates.Count; i++) { var (who, wing, off, wait) = dropMates[i]; if (who == null || who.transform.parent != dropPlane) continue; float since = dropT - 6.5f - wait; if (since < 0) continue; var p = who.transform.localPosition; p.z -= 3.4f * dt; who.transform.localPosition = new Vector3(p.x, p.z < 0 ? p.z * 0.303f : 0, p.z); who.Play("run", false, true); if (p.z < -3.3f) { who.transform.SetParent(DropRoot, true); who.Play("jump"); who.Freeze("jump"); SkyPose.On(who); } }
            if (dropInside.z < -3.3f || dropT > 15) { DropOut(); return; } DropView(dt); DropMates(dt);
        }

        void DropOut()
        {
            drop = Dive.Falling; var t = chuteMan.transform; dropAt = t.position; t.SetParent(DropRoot, true); chuteMan.Play("jump"); chuteMan.Freeze("jump"); SkyPose.On(chuteMan); dropV = Vector3.forward * DropSpeed * 0.72f + Vector3.down * 2; float back = Mathf.DeltaAngle(0, dropYaw + flyLook); dropYaw = Quaternion.LookRotation(Flat(dropGoal - dropAt)).eulerAngles.y; if (Mathf.Abs(Mathf.DeltaAngle(back, dropYaw)) < 60) dropYaw = back; flyLook = flyLookUp = 0; chuteClock = 0; flyShake = 0.6f; Haptics.Hit(0.6f); MakeChuteUi();
            foreach (var m in dropMates) if (m.who != null && m.who.transform.parent == dropPlane) { m.who.transform.SetParent(DropRoot, true); m.who.Play("jump"); m.who.Freeze("jump"); SkyPose.On(m.who); }
        }

        /// Dalton and Imani on the way down: a little ahead of you, then under their own cloth.
        void DropMates(float dt)
        {
            for (int i = 0; i < dropMates.Count; i++)
            {
                var (who, wing, off, wait) = dropMates[i]; if (who == null || who.transform.parent == dropPlane) continue; var t = who.transform; bool falling = drop == Dive.Aboard || drop == Dive.Falling; var way = Quaternion.Euler(0, dropYaw, 0);
                if (drop == Dive.Aboard) { t.position += (Vector3.down * 24 + Vector3.forward * 26) * dt; t.rotation = Quaternion.Slerp(t.rotation, Quaternion.Euler(76, 0, 0), dt * 2); continue; }
                if (wing == null && (chuteOpen || dropAt.y < 260 - i * 40)) { wing = new GameObject("Their parachute").transform; wing.SetParent(t, false); wing.gameObject.AddComponent<MeshFilter>().sharedMesh = canopy; wing.gameObject.AddComponent<MeshRenderer>().sharedMaterial = FM("#6E7358", 0.2f); var s = new GameObject("Lines").transform; s.SetParent(wing, false); s.gameObject.AddComponent<MeshFilter>().sharedMesh = canopyLines; s.gameObject.AddComponent<MeshRenderer>().sharedMaterial = FM("#E9E6DC", 0.1f); wing.localScale = new Vector3(0.1f, 0.9f, 0.3f); dropMates[i] = (who, wing, off, wait); SkyPose.On(who).Hangs = true; }
                Vector3 goal; if (wing == null) { goal = dropAt + way * off + Vector3.up * Mathf.Sin(dropT * 0.9f + i * 2) * 1.2f; t.position = Vector3.Lerp(t.position, goal, 1 - Mathf.Exp(-dt * 1.6f)) + Vector3.up * dropV.y * dt * 0.9f; t.rotation = Quaternion.Slerp(t.rotation, Quaternion.Euler(74, dropYaw + Mathf.Sin(dropT + i) * 8, Mathf.Sin(dropT * 1.3f + i * 2) * 9), dt * 3); }
                else { wing.localScale = Vector3.Lerp(wing.localScale, Vector3.one, dt * 1.6f); var land = dropGoal + new Vector3(i == 0 ? -5 : 4.6f, 0, i == 0 ? 2.5f : -3); float floor = DropFloor(t.position); if (t.position.y > floor + 0.05f) { var to = Flat(land - t.position); var step = to.normalized * Mathf.Min(9.5f, to.magnitude * 0.6f) + Vector3.down * (t.position.y > 150 ? 11 : 5.2f); t.position += step * dt; if (t.position.y < floor) t.position = new Vector3(t.position.x, floor, t.position.z); t.rotation = Quaternion.Slerp(t.rotation, Quaternion.Euler(0, Quaternion.LookRotation(to + Vector3.forward * 1e-3f).eulerAngles.y, Mathf.Sin(dropT + i * 2) * 5), dt * 1.5f); } else if (wing.gameObject.activeSelf) { wing.gameObject.SetActive(false); SkyPose.Off(who); who.Play("idle", true, true); t.rotation = Quaternion.Euler(0, t.eulerAngles.y, 0); } }
            }
        }

        void DropDown(float floor)
        {
            dropHard = -dropV.y > 8; float off = Flat(dropAt - dropGoal).magnitude; drop = Dive.Landed; dropT = 0; dropAt.y = floor; var t = chuteMan.transform; t.SetPositionAndRotation(dropAt, Quaternion.Euler(0, dropYaw, 0)); SkyPose.Off(chuteMan); chuteMan.Play("idle", true, true); PlayClip(CarSound.Any("thud"), dropHard ? 0.8f : 0.35f); Haptics.Hit(dropHard ? 1 : 0.4f); Bullets.Burst(dropAt, Vector3.up, Vector3.down, Bullets.Kind.Stone, 2);
            if (chuteWing != null) { chuteWing.SetParent(DropRoot, true); StartCoroutine(ClothDown(chuteWing, false)); } chuteWing = null; if (chuteUi != null) Destroy(chuteUi.gameObject); chuteUi = null; if (flyWind != null) flyWind.volume = 0.04f; if (flyEngine != null) flyEngine.volume = 0; dropDone?.Invoke(floor > 1 || DropFloor(dropGoal) < 1 ? off : off + 12, dropHard);
        }

        /// Falling, your eyes are on the ring, as far down as it is.
        float DropLook(float least, float most) => Mathf.Clamp(Mathf.Atan2(dropAt.y - dropGoal.y, Mathf.Max(1, Flat(dropGoal - dropAt).magnitude)) * Mathf.Rad2Deg, least, most);

        void DropView(float dt)
        {
            var cam = Rig.Cam; var c = cam.transform; bool eyes = CameraRig.FirstPerson && drop != Dive.Landed; if (dropSkin == null || eyes != dropHid) { dropSkin ??= chuteMan.GetComponentsInChildren<Renderer>(true); dropHid = eyes; foreach (var r in dropSkin) if (r != null) r.enabled = !eyes; }
            if (drop == Dive.Aboard)
            {
                var turn = Quaternion.Euler(dropPitch + flyLookUp, dropYaw + flyLook, 0); var head = chuteMan.transform.position + Vector3.up * 1.66f; float shake = 0.006f; c.position = (eyes ? head : head + turn * new Vector3(0.45f, 0.05f, -1.5f)) + Random.insideUnitSphere * shake; c.rotation = turn; cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 64, dt * 4); Rig.Focus = head; You.transform.position = new Vector3(head.x, 0, head.z); return;
            }
            if (eyes)
            {
                // Falling, you look down past your hands; under the cloth you look out, and up at it if you want.
                float down = chuteOpen ? 24 : DropLook(46, 82); var turn = Quaternion.Euler(Mathf.Clamp(down + flyLookUp, -70, 88), dropYaw + flyLook, chuteOpen ? -chuteLean * 14 : 0); var head = dropAt + (chuteOpen ? Vector3.up * 1.62f : Quaternion.Euler(0, dropYaw, 0) * new Vector3(0, 0.35f, 1.55f)); c.position = head + Random.insideUnitSphere * (flyShake * 0.08f + (chuteOpen ? 0 : 0.012f)); c.rotation = Quaternion.Slerp(c.rotation, turn, 1 - Mathf.Exp(-dt * 9)); cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, chuteOpen ? 66 : 76, dt * 3);
            }
            else
            {
                float back = drop == Dive.Landed ? 5.4f : Mathf.Lerp(5.2f, 13.5f, chuteFull); flyCamYaw = Mathf.LerpAngle(flyCamYaw, dropYaw, 1 - Mathf.Exp(-dt * 2.2f)); var mid = dropAt + Vector3.up * (drop == Dive.Landed ? 1.2f : Mathf.Lerp(0.7f, 2.9f, chuteFull)); var aim = Quaternion.Euler(Mathf.Clamp((drop == Dive.Landed ? 16 : chuteOpen ? 17 : DropLook(46, 74)) + flyLookUp, -30, 85), flyCamYaw + flyLook + (drop == Dive.Landed ? 150 : 0), 0); var at = mid - aim * Vector3.forward * back; at.y = Mathf.Max(at.y, DropFloor(at) + 0.7f);
                flyCam = Vector3.Lerp(flyCam, at, 1 - Mathf.Exp(-dt * 16)); if ((flyCam - at).sqrMagnitude > 400) flyCam = at; c.position = flyCam + Random.insideUnitSphere * (flyShake * 0.12f + (chuteOpen ? 0 : 0.015f)); c.rotation = Quaternion.LookRotation(mid - flyCam); cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, chuteOpen ? 56 : 66, dt * 3);
            }
            Rig.Focus = dropAt; Rig.Yaw = dropYaw; You.transform.position = new Vector3(dropAt.x, 0, dropAt.z); if (dropMark != null) { float far = (c.position - dropGoal).magnitude; dropMark.localScale = new Vector3(Mathf.Clamp(far * 0.028f, 3.4f, 20), 1, Mathf.Clamp(far * 0.028f, 3.4f, 20)); }
        }

        /// From up here you see for miles, so the haze starts much further out. After the light has set its own.
        void DropLate()
        {
            if (drop == Dive.None || drop == Dive.Landed && DropFloor(dropAt) >= 0 && dropT > 1) return; float high = drop == Dive.Aboard ? DropHigh : dropAt.y, k = Mathf.InverseLerp(20, 320, high); RenderSettings.fogStartDistance = Mathf.Lerp(8, WarLight.Night ? 350 : 500, k); RenderSettings.fogEndDistance = Mathf.Lerp(WarLight.Night ? 190 : 330, WarLight.Night ? 1900 : 2600, k); Rig.Cam.farClipPlane = RenderSettings.fogEndDistance + 20;       // past the haze there's only haze, and the game's own town
        }

        /// The plane, the cloth and the wind go; the view is the game's again.
        void DropEnd()
        {
            if (drop == Dive.None) return; drop = Dive.None; dropDone = null; if (chuteMan != null) Destroy(chuteMan.gameObject); chuteMan = null; chuteWing = null; if (chuteUi != null) Destroy(chuteUi.gameObject); chuteUi = null; foreach (var m in dropMates) if (m.who != null) Destroy(m.who.gameObject); dropMates.Clear(); dropProps.Clear(); if (dropPlane != null) Destroy(dropPlane.gameObject); dropPlane = null; dropMark = null; chuteOpen = false; FlySounds(false); flyShake = 0; flyLook = flyLookUp = 0;
            Rig.Cam.farClipPlane = dropFar; Rig.Cam.nearClipPlane = dropNear; Rig.Cam.fieldOfView = dropFov; lakeRide = armyScript = lakeNoGun = false; ShowPlayer(true); DeployCamera(0);
        }

        // ---------- Day 6 and 7 at the camp ----------

        void JumpDay()
        {
            You.Place(K(60, 20), 0); foreach (var a in squad) { a.Body.gameObject.SetActive(false); if (a.Held != null) a.Held.SetActive(false); } for (int i = 0; i < 4; i++) lakePosts[i] = (K(56 + i * 2, 20), 0);
            DropStart(K(54.4f, 139) + Vector3.up * 3.52f, (off, hard) => LakeDone(104 - off * 3.1f - (hard ? 22 : 0), (off < 3 ? "Both boots in the ring." : off < 9 ? "On the roof. " + Mathf.RoundToInt(off) + " meters off the ring, and nobody will ask." : off < 30 ? "Close enough to hit it with a stone. Not close enough." : "Dalton looks at the roof. Then he looks at you, all the way over there.") + (hard ? " You came down like a dropped wardrobe." : " You stood up out of it like you'd stepped off a bus.")));
        }

        void JumpDayTick(float dt) { DropTick(dt); if (drop == Dive.Aboard || drop == Dive.Falling || drop == Dive.Canopy) { objectiveText = drop == Dive.Aboard ? dropGreen ? "Walk off the ramp" : "Wait for the green light" : "Land in the ring"; ShowObjective(); } }
    }
}
