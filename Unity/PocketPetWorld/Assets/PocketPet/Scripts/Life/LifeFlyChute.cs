using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Out of the door with a parachute on your back. You fall, steering a little with the stick, pull the big
    /// button (or it opens by itself at the last moment), and glide: left and right turn, forward dives, back
    /// brakes for a soft landing. Come down anywhere. The plane flies on without you until it finds something.
    public partial class Life
    {
        bool flyBail, chuteOpen, ghostDown; Avatar chuteMan; Transform chuteWing; Vector3 chutePos, chuteV; float chuteYaw, chuteFull, chuteClock, chuteSwing, chuteLean, chuteArmed; Button bailButton; Image bailBack, bailRing;
        RectTransform chuteUi; Button chuteButton; Text chuteFeet; RectTransform chuteHand;
        const float ChuteAuto = 95;

        bool CanBail => InPlane && !jetOut && !flyCrashed && !flyBail && flyer != null && !flyer.OnGround && flyer.Pos.y - flyGround > 105 && trip == null && odd == null && aloft == null && !flyAuto && (flyJob == null || flyJob.Aboard.Count == 0) && !MateAboard;

        /// Two taps: the first arms it, so a stray thumb doesn't cost you a plane.
        void BailTap()
        {
            if (!CanBail) return; if (Time.time > chuteArmed) { chuteArmed = Time.time + 2.5f; Haptics.Hit(0.4f); Sfx("ui_click_002", 0.5f); Hud.Say("Tap again to jump. The plane won't wait for you.", Hud.Gold, 2.4f); return; }
            Bail();
        }

        void MakeBailButton()
        {
            bailButton = Hud.RoundButton(flyUi, "check", Hud.Glass, Color.white, 104, BailTap, out bailBack); bailBack.type = Image.Type.Simple; Ui.Place(bailBack.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-180, 412), new Vector2(104, 104));
            foreach (Transform c in bailBack.transform) c.gameObject.SetActive(false); Hud.Art(bailBack.transform, ActIcons.Art("parachute"), Vector2.zero, 66);
            bailRing = Ui.Rect("Ring", bailBack.transform).gameObject.AddComponent<Image>(); bailRing.sprite = Icons.Ring(0.1f); bailRing.color = Hud.Coral; bailRing.raycastTarget = false; bailRing.type = Image.Type.Filled; bailRing.fillMethod = Image.FillMethod.Radial360; bailRing.fillOrigin = (int)Image.Origin360.Top; Ui.Place(bailRing.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(116, 116));
        }

        void BailButtonTick() { if (bailButton == null) return; On(bailButton.gameObject, CanBail); float left = chuteArmed - Time.time; bailRing.fillAmount = Mathf.Clamp01(left / 2.5f); bailBack.transform.localScale = Vector3.one * (left > 0 ? 1.12f + 0.05f * Mathf.Sin(Time.time * 14) : 1); }

        void Bail()
        {
            var f = flyer; if (f == null) return; if (flyJob != null) { JobHud(false); flyJob = null; RunOver(); }
            flyBail = true; ghostDown = false; chuteOpen = false; chuteFull = 0; chuteClock = 0; chuteSwing = 0; chuteLean = 0; chuteArmed = 0; HideFlyHud(); Hud.SetFight(true); flySky.Close(false); FlyView1(false);
            chutePos = f.Pos + Quaternion.Euler(0, f.Yaw, 0) * new Vector3(-1.9f, 0.4f, -0.4f); chuteV = f.Velocity * 0.85f + Vector3.down * 1.5f; chuteYaw = f.Yaw;
            chuteMan = Avatar.Spawn(transform, Save.body, Save.skin, Save.hair, Save.top, Save.bottom, "You", Save.under, Save.socks, Save.shoes); chuteMan.Play("jump"); chuteMan.Freeze("jump");
            // The pack on your back.
            var pack = Shapes.RoundedBox(chuteMan.transform, new Vector3(0, 1.22f, -0.21f), new Vector3(0.34f, 0.46f, 0.16f), FM("#1F2A44", 0.2f), "Pack", false, 0.06f); foreach (int e in new[] { -1, 1 }) Shapes.RoundedBox(pack.transform.parent, new Vector3(e * 0.12f, 1.26f, 0.0f), new Vector3(0.05f, 0.44f, 0.34f), FM("#15171C", 0.2f), "Harness", false, 0.02f);
            PlayClip(CarSound.Any("thud"), 0.3f); Haptics.Hit(0.5f); MakeCanopy(); MakeChuteUi(); if (flyIdle != null) flyIdle.volume = 0;
        }

        void MakeChuteUi()
        {
            if (chuteUi != null) Destroy(chuteUi.gameObject); chuteUi = Ui.Rect("Parachute", Hud.Safe); Ui.Stretch(chuteUi); var right = new Vector2(1, 0); var mid = new Vector2(0.5f, 0.5f);
            chuteButton = Hud.RoundButton(chuteUi, "check", Hud.Mint, Hud.Ink, 180, OpenChute, out var b); b.type = Image.Type.Simple; Ui.Place(b.rectTransform, right, right, new Vector2(-90, 130), new Vector2(180, 180)); foreach (Transform c in b.transform) c.gameObject.SetActive(false); Hud.Art(b.transform, ActIcons.Art("parachute"), Vector2.zero, 118);
            var dial = Ui.Panel("Height", chuteUi, new Color(0.09f, 0.13f, 0.20f, 0.88f), true); dial.type = Image.Type.Simple; dial.raycastTarget = false; Ui.Shadow(dial, 0.25f, 5); Ui.Place(dial.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 26), new Vector2(172, 172));
            // Red is where it's too low to wait any longer.
            Image Arc(Color c, float from, float to) { var a = Ui.Rect("Arc", dial.transform).gameObject.AddComponent<Image>(); a.sprite = Icons.Ring(0.09f); a.color = c; a.raycastTarget = false; a.type = Image.Type.Filled; a.fillMethod = Image.FillMethod.Radial360; a.fillOrigin = (int)Image.Origin360.Bottom; a.fillClockwise = true; a.fillAmount = (to - from) * 0.75f; Ui.Place(a.rectTransform, mid, mid, Vector2.zero, new Vector2(154, 154)); a.rectTransform.localRotation = Quaternion.Euler(0, 0, -45 - from * 270); return a; }
            Arc(Shapes.Hex("#FF5A4E"), 0, 0.125f); Arc(Hud.Gold, 0.135f, 0.25f); Arc(Hud.Mint, 0.26f, 1);
            chuteFeet = Ui.Label("Feet", dial.transform, "0", 46, Color.white, true); Ui.Place(chuteFeet.rectTransform, mid, mid, new Vector2(0, 6), new Vector2(150, 56)); var u = Ui.Label("Unit", dial.transform, "FEET", 20, Hud.Muted, true); Ui.Place(u.rectTransform, mid, mid, new Vector2(0, -34), new Vector2(150, 28));
            chuteHand = Ui.Rect("Hand", dial.transform); Ui.Place(chuteHand, mid, mid, Vector2.zero, new Vector2(10, 10)); var tip = Ui.Panel("Tip", chuteHand, Color.white, false, 4); tip.raycastTarget = false; Ui.Place(tip.rectTransform, mid, mid, new Vector2(0, 70), new Vector2(7, 30));
        }

        void OpenChute()
        {
            if (chuteOpen || !flyBail && drop != Dive.Falling || chuteMan == null) return; chuteOpen = true; chuteSwing = 34; On(chuteButton.gameObject, false);
            chuteWing = new GameObject("Parachute").transform; chuteWing.SetParent(chuteMan.transform, false); var look = new Material(Shapes.Mat(Shapes.Hex("#E8542A"), 0.25f));
            chuteWing.gameObject.AddComponent<MeshFilter>().sharedMesh = canopy; chuteWing.gameObject.AddComponent<MeshRenderer>().material = look; var strings = new GameObject("Lines"); strings.transform.SetParent(chuteWing, false); strings.AddComponent<MeshFilter>().sharedMesh = canopyLines; strings.AddComponent<MeshRenderer>().sharedMaterial = FM("#E9E6DC", 0.1f);
            chuteWing.localScale = new Vector3(0.08f, 0.9f, 0.3f); PlayClip(CarSound.Any("thud"), 0.6f); Haptics.Hit(0.9f); flyShake = 0.7f;
        }

        void ChuteTick(float dt)
        {
            GhostTick(dt); if (chuteMan == null) { ChuteDown(false); return; }
            var stick = flyStick != null ? flyStick() : Hud.Busy ? Vector2.zero : Hud.Stick.Value; chuteClock += dt; var wind = AirWind(); float floor = FlyFloor(chutePos), high = chutePos.y - floor; if (!chuteOpen && high < ChuteAuto) OpenChute();
            var way = Quaternion.Euler(0, chuteYaw, 0); Vector3 want; float quick;
            if (!chuteOpen)
            {
                // Arms and legs steer you: a slow drift the way you push.
                chuteYaw += stick.x * 55 * dt; want = way * new Vector3(0, 0, 4 + Mathf.Max(0, stick.y) * 16) + wind; want.y = -52 + stick.y * -4; quick = 0.32f;
            }
            else
            {
                chuteFull = Mathf.MoveTowards(chuteFull, 1, dt / 1.7f); chuteLean = Mathf.Lerp(chuteLean, stick.x, 1 - Mathf.Exp(-dt * 3)); chuteYaw += chuteLean * 62 * dt * chuteFull; float brake = Mathf.Max(0, -stick.y), dive = Mathf.Max(0, stick.y);
                want = way * new Vector3(0, 0, Mathf.Lerp(10.5f + dive * 4, 4.5f, brake)) + wind; want.y = -Mathf.Lerp(5.6f + dive * 5 + Mathf.Abs(chuteLean) * 2.5f, high < 12 ? 1.7f : 3.6f, brake); want.y = Mathf.Lerp(-46, want.y, Mathf.Pow(chuteFull, 0.6f)); quick = 0.5f + chuteFull * 1.6f;
            }
            chuteV = Vector3.Lerp(chuteV, want, 1 - Mathf.Exp(-dt * quick)); var next = chutePos + chuteV * dt;
            // Walls turn you away; a roof is something you run along until it ends.
            if (flyAir != null && high > 1.5f)
            {
                if (flyAir.Hit(next + Vector3.up * 1.2f) || flyAir.Hit(next + Vector3.up * 1.2f + Flat(chuteV).normalized * 1.3f)) { next = new Vector3(chutePos.x, next.y, chutePos.z) - Flat(chuteV).normalized * 2 * dt; chuteYaw += 80 * dt * (chuteLean < 0 ? -1 : 1); chuteV = new Vector3(-chuteV.x * 0.2f, chuteV.y, -chuteV.z * 0.2f); Haptics.Hit(0.3f); }
                else if (flyAir.Hit(next - Vector3.up * 0.2f)) { next.y = chutePos.y; if (chuteOpen) { next += way * Vector3.forward * 4 * dt; chuteMan.Play("run"); } chuteV.y = 0; }
            }
            chutePos = next; floor = FlyFloor(chutePos); high = chutePos.y - floor; flyAir?.Follow(chutePos, chuteV);
            chuteSwing = Mathf.Lerp(chuteSwing, 2.5f, dt * 0.8f); var t = chuteMan.transform; t.position = chutePos;
            var lean = chuteOpen ? Quaternion.Euler(Mathf.Sin(chuteClock * 1.9f) * chuteSwing * 0.5f + stick.y * 7, chuteYaw, -chuteLean * 24 + Mathf.Sin(chuteClock * 1.5f) * chuteSwing * 0.6f) : Quaternion.Euler(Mathf.Lerp(20, 78 + stick.y * 10, chuteClock / 1.2f), chuteYaw, -stick.x * 22 + Mathf.Sin(chuteClock * 1.6f) * 4);
            t.rotation = Quaternion.Slerp(t.rotation, lean, 1 - Mathf.Exp(-dt * 5)); if (chuteWing != null) chuteWing.localScale = new Vector3(Mathf.SmoothStep(0.08f, 1, chuteFull), Mathf.Lerp(0.9f, 1, chuteFull), Mathf.Lerp(0.3f, 1, chuteFull));
            // Beside and above, looking where you're going.
            flyShake = Mathf.MoveTowards(flyShake, 0, dt * 1.4f); FlyLooking(dt); var cam = Rig.Cam; var c = cam.transform; flyCamYaw = Mathf.LerpAngle(flyCamYaw, chuteYaw, 1 - Mathf.Exp(-dt * 2.2f)); float back = Mathf.Lerp(5.2f, 13.5f, chuteFull);
            var mid = chutePos + Vector3.up * Mathf.Lerp(0.7f, 2.9f, chuteFull); var aim = Quaternion.Euler(Mathf.Clamp((chuteOpen ? 17 : 38) + flyLookUp, -30, 85), flyCamYaw + flyLook, 0); var at = mid - aim * Vector3.forward * back; at.y = Mathf.Max(at.y, FlyFloor(at) + 0.8f);
            flyCam = Vector3.Lerp(flyCam, at, 1 - Mathf.Exp(-dt * 16)); if ((flyCam - at).sqrMagnitude > 400) flyCam = at; if (flyWatch != null) flyWatch(); else { c.position = flyCam + Random.insideUnitSphere * (flyShake * 0.12f + (chuteOpen ? 0 : 0.015f)); c.rotation = Quaternion.LookRotation(mid - flyCam); }
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, chuteOpen ? 56 : 66, dt * 3); cam.nearClipPlane = 0.3f; Rig.Focus = chutePos; Rig.Yaw = chuteYaw; Sky.Dip = Mathf.Clamp(c.position.y / FlyView, 0.004f, 0.4f); You.transform.position = chutePos;
            if (flyWind != null) { float q = Mathf.InverseLerp(4, 52, chuteV.magnitude); flyWind.volume = 0.05f + q * 0.6f; flyWind.pitch = 0.85f + q * 0.4f; }
            Hud.SetFight(true); if (chuteUi != null) { float feet = Mathf.Max(0, high) * 3.28f; Show(chuteFeet, Mathf.RoundToInt(feet / (feet > 200 ? 10 : 1)) * (feet > 200 ? 10 : 1)); chuteHand.localRotation = Quaternion.Euler(0, 0, 135 - Mathf.Clamp01(feet / 2500) * 270); chuteButton.transform.localScale = Vector3.one * (1 + 0.05f * Mathf.Sin(Time.time * (high < 200 ? 16 : 7))); }
            float down = FlySurface(chutePos) == 1 ? PocketPet.Town.OceanY : floor; if (chutePos.y <= down + 0.05f) ChuteDown(-chuteV.y > 7.5f);
        }

        /// The plane without a pilot: a slow turn, nose sinking, until the ground.
        void GhostTick(float dt)
        {
            if (ghostDown || fieldPlane == null || flyer == null) return; var f = flyer; var stick = new Vector2(0.3f, -0.16f); int n = Mathf.CeilToInt(dt / 0.017f); bool hit = false; float floor = 0;
            for (int i = 0; i < n && !hit; i++) { floor = FlyFloor(f.Pos); f.Step(dt / n, stick, floor, 1); hit = f.Touched || f.Pos.y < floor + 0.4f; }
            fieldPlane.SetPositionAndRotation(f.Pos, Quaternion.Euler(-f.Pitch, f.Yaw, -f.Bank)); flySky.Rpm = 2200; if (!hit && flyAir != null && (f.Pos - chutePos).sqrMagnitude < 500 * 500) hit = flyAir.Hit(f.Pos + Vector3.up);
            float far = (Rig.Cam.transform.position - f.Pos).magnitude; if (flyEngine != null) { flyEngine.volume = 0.5f * Mathf.InverseLerp(700, 20, far) * (hit ? 0 : 1); if (flyEngine2 != null) flyEngine2.volume = flyEngine.volume; }
            if (!hit) return; ghostDown = true; bool wet = FlySurface(f.Pos) == 1 && f.Pos.y < 3; if (wet) SeaSplash(f.Pos, 4, PocketPet.Town.OceanY); else PlaneBlast(f.Pos + Vector3.up, f.Velocity); PlayClip(CarSound.Any("crash"), Mathf.InverseLerp(900, 60, far)); fieldPlane.gameObject.SetActive(false);
        }

        void ChuteDown(bool hard)
        {
            var at = chutePos; float yaw = chuteYaw; bool wet = FlySurface(at) == 1; if (wet) SeaSplash(at, 1.2f, PocketPet.Town.OceanY); PlayClip(CarSound.Any("thud"), hard ? 0.8f : 0.35f); Haptics.Hit(hard ? 1 : 0.4f);
            if (chuteMan != null) { if (chuteWing != null) { chuteWing.SetParent(transform, true); StartCoroutine(ClothDown(chuteWing, wet)); } Destroy(chuteMan.gameObject); } chuteMan = null; chuteWing = null; if (chuteUi != null) Destroy(chuteUi.gameObject); chuteUi = null; flyBail = false;
            if (skyJump) { SkyLanded(at, yaw, hard); return; }
            bool twin = PlaneTwin, dark = PlaneDark; bool big = PlaneBig; int bill = big ? WreckBill : dark ? 40000 : twin ? 24000 : 9500; Save.billsDue += bill; if (big) Wrecked(); else if (dark) Save.jetBackDay = Save.day + 2; else if (twin) Save.kestrelBackDay = Save.day + 2; else Save.planeBackDay = Save.day + 1; LeavePlane(true); if (hard) Save.hp = Mathf.Max(20, Save.hp - 30);
            var spot = Landing(at, wet); You.ResetAll(); You.Place(spot, yaw); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Focus = spot; Rig.Yaw = yaw; Rig.Pitch = 22; Rig.Distance = 12; Rig.Snap();
            Toast((hard ? "You came in hot, but you're walking. " : "Down in one piece. ") + "The plane is gone: $" + bill.ToString("N0") + ", and the shop has another ready " + (twin || dark || big ? "in two days." : "tomorrow."));
            GainXp(Skill.Fitness, 25); if (!Shooting) Save.Write();
        }

        /// Where your feet can really be: right there, or the nearest free spot (in the sea, inside the buoys).
        Vector3 Landing(Vector3 at, bool wet)
        {
            if (wet) { var r = PocketPet.Town.SwimArea; bool river = at.x > PocketPet.Town.RiverW && at.x < PocketPet.Town.RiverE && at.z > PocketPet.Town.SandEdge; if (!river) return new Vector3(Mathf.Clamp(at.x, r.xMin + 4, r.xMax - 4), 0, Mathf.Clamp(at.z, r.yMin + 6, r.yMax - 3)); }
            var w = Town.World; at.x = Mathf.Clamp(at.x, w.xMin + 8, w.xMax - 8); at.z = Mathf.Clamp(at.z, w.yMin + 8, w.yMax - 8); bool Free(Vector3 q) => Town.Walkable(q) && FlySurface(q) != 1 && Mathf.Abs(PocketPet.Town.GroundY(q.x, q.z, at.y + 1) - PocketPet.Town.GroundY(q.x + 1.5f, q.z, at.y + 1)) < 1.2f;
            for (float d = 0; d < 260; d += d < 20 ? 1.5f : 6) for (int a = 0; a < (d == 0 ? 1 : 16); a++) { var q = at + Quaternion.Euler(0, a * 22.5f, 0) * Vector3.forward * d; if (Free(q)) { q.y = PocketPet.Town.GroundY(q.x, q.z, at.y + 1); return q; } }
            return Town.FieldStand;
        }

        System.Collections.IEnumerator ClothDown(Transform wing, bool wet)
        {
            float k = 0; var from = wing.rotation; var to = Quaternion.Euler(-94, from.eulerAngles.y, 0); while (k < 1.6f && wing != null) { k += Time.deltaTime; wing.rotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0, 1, k / 1.5f)); wing.localScale = new Vector3(1, Mathf.Lerp(1, 0.5f, k / 1.5f), 1); yield return null; }
            float t0 = Time.time; while (wing != null && Time.time - t0 < 45) { if (wet) wing.position += Vector3.down * Time.deltaTime * 0.15f; yield return new WaitForSeconds(0.1f); if (wet && Time.time - t0 > 9) break; }
            if (wing != null) { Destroy(wing.GetComponent<MeshRenderer>().sharedMaterial); Destroy(wing.gameObject); }
        }
    }
}
