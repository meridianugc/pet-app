using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace PocketPet
{
    /// Wearing the Mule. The stick walks it, slowly, and past its rim it lumbers; the big button is the claw, and held down it's
    /// the torch. Everything it does warms the salt on its back, and at the top it locks up for a few seconds. It never mends:
    /// what's shot off it stays on the floor. Its hull starts whole again at every gate, because Ines is good with a hammer.
    public partial class Life
    {
        bool muleOn, muleInside, muleFell, mulePinned; Vector3 muleAt, muleVel; float muleHeat, muleBase, muleHull = 100, muleYaw, muleTurn, muleStuckTill = -9, muleShake, muleFloor, muleBack = 3.2f, muleTired = 1, muleHurtAt = -9; int muleLost, muleFeet; bool muleHeld, muleTorch, muleDue; float muleDown, mulePunchAt = -9, muleClock, muleTold;
        RectTransform muleUi; Image muleFist, muleHeatRing, muleHullRing; Text muleNumber; GameObject muleSlot; VisorArt muleRim; AudioSource muleBreath, muleBurn;
        readonly Dictionary<Foe, Renderer[]> foeSkin = new Dictionary<Foe, Renderer[]>(); float foeLitAt;
        /// The test tour walks with these instead of thumbs.
        Func<Vector2> muleStick;

        float MuleTop => Recalls("plates") ? 1.4f : 1; float MuleArm => Recalls("arm") ? 1.6f : 1; float MuleCell => Recalls("cell") ? 0.6f : 1;
        Vector3 MuleAhead => Quaternion.Euler(-suitTilt, suitYaw, 0) * Vector3.forward; bool MuleStuck => Time.time < muleStuckTill;

        /// Into it, wherever it stands.
        void MuleUp(Vector3 at, float yaw, int lost)
        {
            if (mule == null) mule = MuleSuit.Build(mine.transform, at, yaw); foreach (string p in MuleSuit.PieceNames) mule.ShowPiece(p, true); MuleShape(); mule.Whole(lost); muleLost = lost; mule.Slump = 0;
            Hud.Dial?.Close(); Hud.CloseModal(); You.ResetAll(); gunOut = firing = fistsOn = false; You.gameObject.SetActive(false); muleOn = InPlane = true; flyer = null; flyCrashed = flyBail = false; suitFinger = -99;
            muleHull = 100; muleHeat = muleBase; muleStuckTill = -9; muleHeld = muleTorch = muleDue = mulePinned = muleFell = false; muleVel = Vector3.zero; muleTired = 1; Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; pineViewLock = true; MulePut(at, yaw); MuleHud(); MuleView(!CameraRig.ThirdPerson);
            AudioSource Loop(string name, string clip) { var a = new GameObject(name).AddComponent<AudioSource>(); a.transform.SetParent(mule.transform, false); a.clip = AirSounds.Clip(clip); a.loop = true; a.spatialBlend = 0; a.volume = 0; a.playOnAwake = false; if (a.clip != null) a.Play(); return a; } if (muleBreath == null) { muleBreath = Loop("Breathing", "suit_breath"); muleBurn = Loop("Burning", "suit_burn"); muleBurn.pitch = 1.7f; }
        }

        void MulePut(Vector3 at, float yaw) { at.y = mine.MineFloor(at); muleAt = at; muleFloor = at.y; muleYaw = suitYaw = suitCamYaw = yaw; suitTilt = 0; muleVel = Vector3.zero; mule.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); You.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); flyGround = at.y; mule.Tick(0.4f); MuleCamera(1); }

        /// Out of it. It stays where it stands; you're put beside it.
        void MuleOff()
        {
            if (!muleOn) return; muleOn = InPlane = mulePinned = false; pineViewLock = false; if (muleUi != null) muleUi.gameObject.SetActive(false); if (muleSlot != null) muleSlot.SetActive(false); Hud.SetFight(false); WarLight.Headlight(default, default, 1, 0); foreach (var a in new[] { muleBreath, muleBurn }) if (a != null) Destroy(a.gameObject); muleBreath = muleBurn = null;
            if (mule != null) { mule.Inside(false); mule.Torch = false; } Rig.Cam.nearClipPlane = 0.1f; You.gameObject.SetActive(true); You.ResetAll(); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; foeSkin.Clear();
        }

        void MuleView(bool inside) { muleInside = inside; mule?.Inside(inside); suitCamYaw = suitYaw; muleBack = 1.4f; if (muleSlot != null) muleSlot.SetActive(inside); }

        // ---------- The screen ----------

        void MuleHud()
        {
            Hud.SetFight(true); if (muleUi == null)
            {
                muleUi = Ui.Rect("Mule", Hud.Safe); Ui.Stretch(muleUi); muleSlot = Ui.Rect("Slot", Hud.Safe.parent).gameObject; var full = (RectTransform)muleSlot.transform; Ui.Stretch(full); full.SetAsFirstSibling(); Ui.OwnSheet(full); muleSlot.GetComponent<GraphicRaycaster>().enabled = false;
                VisorArt Art(string name, VisorArt.Kind kind) { var r = Ui.Rect(name, full); Ui.Stretch(r); var v = r.gameObject.AddComponent<VisorArt>(); v.Slot = true; v.What = kind; v.raycastTarget = false; return v; } Art("Frame", VisorArt.Kind.Frame).color = new Color(0.035f, 0.030f, 0.026f, 1); muleRim = Art("Rim", VisorArt.Kind.Rim); Ui.OwnSheet(muleRim);
                Hud.RoundButton(muleUi, "fist", HudDark, Color.white, 164, null, out muleFist); AtCorner(muleFist, 97, 150, 82); var h = muleFist.gameObject.AddComponent<HoldButton>(); h.Changed = PressMule; h.Dragged = SuitLookBy;
                Hud.RoundButton(muleUi, "camera", HudDark, Color.white, 100, () => MuleView(!muleInside), out var cam); AtCorner(cam, 97, 480, 46);
                // One dial: the level you're on, the plates you have left round it, and the heat round that.
                var bg = Ui.Panel("Dial", muleUi, new Color(0.075f, 0.068f, 0.06f, 0.84f), true); bg.type = Image.Type.Simple; bg.raycastTarget = false; Ui.Shadow(bg, 0.25f, 5); Ui.OwnSheet(bg); Ui.Place(bg.rectTransform, Vector2.one, Vector2.one, new Vector2(-26, -20), new Vector2(186, 186));
                Image Ring(string name, Color c, float size, float thick) { var r = RingPart(name, bg.transform, c, size, thick); r.fillOrigin = (int)Image.Origin360.Bottom; r.rectTransform.localRotation = Quaternion.Euler(0, 0, -45); r.fillAmount = 0.75f; return r; } Ring("Heat back", new Color(1, 1, 1, 0.13f), 174, 0.1f); muleHeatRing = Ring("Heat", Hud.Gold, 174, 0.1f); Ring("Hull back", new Color(1, 1, 1, 0.10f), 144, 0.07f); muleHullRing = Ring("Hull", Color.white, 144, 0.07f);
                var mid = new Vector2(0.5f, 0.5f); muleNumber = Ui.Label("Level", bg.transform, "9", 66, Color.white, true); Ui.Place(muleNumber.rectTransform, mid, mid, new Vector2(0, 8), new Vector2(120, 80)); var flame = Hud.Art(bg.transform, ActIcons.Art("fire"), new Vector2(0, -66), 34); flame.raycastTarget = false;
            }
            muleUi.gameObject.SetActive(true);
        }

        void MuleHudTick(float dt)
        {
            Hud.SetFight(true); bool blink = Mathf.Repeat(Time.time, 0.34f) < 0.17f; void Fill(Image i, float v) { v = Mathf.Round(Mathf.Clamp01(v) * 150) / 150 * 0.75f; if (i.fillAmount != v) i.fillAmount = v; } void Paint(Graphic i, Color c) { if (i.color != c) i.color = c; }
            Fill(muleHeatRing, muleHeat); Paint(muleHeatRing, MuleStuck ? blink ? SuitHot : Color.white : Color.Lerp(SuitCool, SuitHot, Mathf.InverseLerp(0.5f, 0.95f, muleHeat))); Fill(muleHullRing, muleHull / 100); Paint(muleHullRing, muleHull < 30 ? SuitHot : new Color(1, 1, 1, 0.8f)); Paint(muleFist, muleTorch ? new Color(1, 0.6f, 0.22f, 0.95f) : MuleStuck ? new Color(0.35f, 0.10f, 0.06f, 0.7f) : HudDark); On(muleFist.gameObject, !mulePinned); string n = MuleLevel; if (muleNumber.text != n) muleNumber.text = n;
            if (!muleInside) return; var rim = Color.Lerp(new Color(1, 0.55f, 0.22f, 0.10f), new Color(1, 0.32f, 0.10f, 0.95f), muleHeat * muleHeat); if (MuleStuck && blink) rim = new Color(1, 0.8f, 0.6f, 1); if (Time.time - muleHurtAt < 0.12f) rim = new Color(1, 0.12f, 0.06f, 1); rim = Ui.Ease(muleRim.color, rim, 1 - Mathf.Exp(-dt * 14)); Paint(muleRim, rim);
        }

        // ---------- Every frame ----------

        void MuleTick()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.1f); if (dt <= 0 || mine == null || mule == null) return; Rig.Mode = CameraRig.View.Scope; float yawWas = suitYaw; SuitLooking(dt); suitTilt = Mathf.Clamp(suitTilt, -58, 58);
            var stick = Hud.Busy || mulePinned || cuffed ? Vector2.zero : muleStick != null ? muleStick() : Hud.Stick.Value; bool rim = muleStick != null ? stick.magnitude > 0.95f : Hud.Stick.Rim || Hud.Stick.Locked; if (muleStick == null && Hud.Stick.Locked && stick.y < 0.5f && !Hud.Busy && !mulePinned) stick = new Vector2(stick.x, 1);
            // Four hundred pounds: slow to get going, and it leans into it.
            bool stuck = MuleStuck; float top = (stuck ? 0 : muleTorch ? 1.2f : rim ? 3.2f : 2.0f) * muleTired; if (mule.Punching) top *= 0.45f; var want = Quaternion.Euler(0, suitYaw, 0) * new Vector3(stick.x, 0, stick.y) * top; if (stick.y < -0.2f) want *= 0.7f; muleVel = Vector3.MoveTowards(muleVel, want, dt * (want.magnitude > muleVel.magnitude ? 3.4f : 6.5f)); MuleStep(muleVel * dt);
            float face = Mathf.DeltaAngle(muleYaw, suitYaw), turn = Mathf.Clamp(face, -1, 1) == 0 ? 0 : Mathf.Clamp(face * 5, -150, 150) * (stuck ? 0.15f : 1); if (muleInside && Mathf.Abs(face) > 50) turn = Mathf.Sign(face) * Mathf.Max(Mathf.Abs(turn), 320); muleYaw = Mathf.Abs(turn * dt) >= Mathf.Abs(face) ? suitYaw : muleYaw + turn * dt; muleTurn = Mathf.Lerp(muleTurn, turn, 1 - Mathf.Exp(-dt * 8));
            muleFloor = Mathf.Lerp(muleFloor, mine.MineFloor(muleAt), 1 - Mathf.Exp(-dt * 12)); muleAt.y = muleFloor; flyGround = muleFloor;

            MuleHands(dt); MuleCools(dt); mule.transform.SetPositionAndRotation(muleAt, Quaternion.Euler(0, muleYaw, 0)); mule.Pace = muleVel.magnitude; mule.Turn = muleTurn; mule.Look = Mathf.DeltaAngle(muleYaw, suitYaw); mule.LookUp = -suitTilt; mule.Heat = muleHeat; mule.Stuck = stuck; mule.Torch = muleTorch; mule.TorchWay = MuleAhead; mule.Tick(dt); You.transform.SetPositionAndRotation(muleAt, Quaternion.Euler(0, muleYaw, 0));
            if (mule.Steps != muleFeet) { muleFeet = mule.Steps; float k = Mathf.InverseLerp(0.4f, 3.2f, muleVel.magnitude); Sfx("impactPlate_heavy_001", 0.10f + 0.12f * k); Sfx("impactSoft_medium_001", 0.25f + 0.2f * k); muleShake = Mathf.Max(muleShake, 0.10f + 0.14f * k); Haptics.Hit(0.12f + 0.12f * k); }
            muleShake = Mathf.MoveTowards(muleShake, 0, dt * 1.5f); MuleCamera(dt); var lamp = mule.LampAt; float glare = mule.LampOn && muleTired > 0.05f ? 2.6f * Mathf.Clamp01(muleTired * 1.6f) * (muleTired < 0.9f && Mathf.PerlinNoise(Time.time * 9, 3) < 0.4f ? 0.25f : 1) : 0; WarLight.Headlight(lamp, MuleAhead, 30, glare);
            if (muleBreath != null) { muleBreath.volume = Mathf.Lerp(muleBreath.volume, muleInside ? 0.16f + muleHeat * 0.3f : 0.03f, dt * 3); muleBreath.pitch = 1 + muleHeat * 0.3f; muleBurn.volume = Mathf.MoveTowards(muleBurn.volume, muleTorch ? 0.32f : 0, dt * 3); }
            FoesInMine(dt); MuleHudTick(dt);
        }

        /// Along the wall when the wall is in the way.
        void MuleStep(Vector3 by)
        {
            var g = mine.Grid; const float room = 0.46f; int n = Mathf.Max(1, Mathf.CeilToInt(by.magnitude / 0.08f)); by /= n;
            for (int i = 0; i < n; i++)
            {
                bool Ok(Vector3 p) => g.Stand(p, room) || !g.Stand(muleAt, room - 0.02f) && g.Stand(p, 0.1f); var x = new Vector3(by.x, 0, 0); var z = new Vector3(0, 0, by.z);
                if (Ok(muleAt + by)) muleAt += by; else if (Mathf.Abs(by.x) > 1e-5f && Ok(muleAt + x)) { muleAt += x; muleVel.z *= 0.9f; } else if (Mathf.Abs(by.z) > 1e-5f && Ok(muleAt + z)) { muleAt += z; muleVel.x *= 0.9f; } else
                {
                    // A post or a crate you'd nearly miss: along it and past its edge, rather than stopping dead on it.
                    var ahead = by.normalized; var side = Vector3.Cross(Vector3.up, ahead); float best = 0; for (int e = -1; e <= 1; e += 2) for (float s = 0.1f; s < 0.75f; s += 0.1f) { var q = muleAt + side * (e * s); if (!Ok(q)) break; if (!Ok(q + ahead * 0.12f)) continue; if (best == 0 || s < Mathf.Abs(best)) best = e * s; break; }
                    bool round = best != 0 && Ok(muleAt + side * (Mathf.Sign(best) * by.magnitude * 0.8f)); if (round) muleAt += side * (Mathf.Sign(best) * by.magnitude * 0.8f); if (!round) { muleVel *= 0.6f; return; }
                }
            }
        }

        void MuleCamera(float dt)
        {
            var cam = Rig.Cam; var c = cam.transform; float t = Time.time, ease = 1 - Mathf.Exp(-dt * 6); var jig = new Vector3(Mathf.PerlinNoise(t * 15, 0) - 0.5f, Mathf.PerlinNoise(0, t * 17) - 0.5f, 0) * muleShake * 0.22f; cam.farClipPlane = 260;
            if (muleInside) { var look = Quaternion.Euler(-suitTilt + jig.y * 30, suitYaw + jig.x * 24, 0); c.position = mule.EyeAt + look * new Vector3(0, 0, 0.04f) + jig * 0.3f; c.rotation = look; cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 66, ease); cam.nearClipPlane = 0.07f; }
            else
            {
                suitCamYaw = Mathf.LerpAngle(suitCamYaw, suitYaw, 1 - Mathf.Exp(-dt * 14)); muleBack = Mathf.Lerp(muleBack, 3.3f, 1 - Mathf.Exp(-dt * 3)); var aim = Quaternion.Euler(-suitTilt + 6, suitCamYaw, 0); var mid = muleAt + Vector3.up * 1.95f; var want = mid + aim * new Vector3(0.75f, 0.12f, -muleBack); var at = mine.MineCamera(mid, want); float got = (at - mid).magnitude; if (got < muleBack - 0.5f) muleBack = Mathf.Max(0.6f, Mathf.Lerp(muleBack, got, 1 - Mathf.Exp(-dt * 10)));
                at.y = Mathf.Max(at.y, mine.MineFloor(at) + 0.25f); c.position = at + aim * jig; c.rotation = Quaternion.Euler(-suitTilt + 3, suitCamYaw, 0); cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 60, ease); cam.nearClipPlane = 0.12f;
            }
            Rig.Focus = muleAt; Rig.Yaw = suitYaw;
        }

        // ---------- Heat ----------

        void MuleWarm(float by) { if (MuleStuck) return; muleHeat += by * MuleCell; if (muleHeat < 1) return; muleHeat = 1; muleStuckTill = Time.time + 3.2f; muleTorch = false; Sfx("ui_error_004", 0.6f); AirSounds.Under("hiss", 0.9f); Haptics.Hit(1); if (muleTold < 2) { muleTold++; Hud.Say("Too hot. It locks up until the salt settles.", Hud.Coral, 3); } }
        void MuleCools(float dt)
        {
            if (muleVel.magnitude > 2.4f) MuleWarm(0.012f * dt); if (MuleStuck) { muleHeat = Mathf.Lerp(1, 0.55f, 1 - (muleStuckTill - Time.time) / 3.2f); if (Random.value < dt * 9) Steam(1); return; }
            muleHeat = Mathf.MoveTowards(muleHeat, Mathf.Max(muleBase, 0), dt * (muleTorch ? 0 : muleHeat > muleBase ? 0.055f : 0.1f)); if (muleHeat > 0.8f && Random.value < dt * 3) Steam(0.5f);
        }
        void Steam(float k) { var at = mule.BackAt + Random.insideUnitSphere * 0.2f; Bullets.Burst(at, Vector3.up, Vector3.down, Bullets.Kind.Soft, 0.8f * k, new Color(0.9f, 0.88f, 0.86f, 0.5f)); if (Random.value < 0.3f) AirSounds.Under("hiss", 0.25f * k); }

        // ---------- The claw and the torch ----------

        void PressMule(bool down)
        {
            if (down) { if (!muleOn || MuleStuck || mulePinned) return; muleHeld = true; muleDown = Time.time; return; }
            if (!muleHeld) return; muleHeld = false; bool burned = muleTorch; muleTorch = false; if (burned || !muleOn || MuleStuck || mule.Punching) return; mulePunchAt = Time.time; muleDue = true; mule.Punch(); Sfx("punch_air", 0.7f);
        }

        void MuleHands(float dt)
        {
            if (muleDue && Time.time - mulePunchAt > MuleSuit.Lands) { muleDue = false; MulePunchLands(); }
            muleTorch = muleHeld && Time.time - muleDown > 0.22f && !MuleStuck && !mulePinned && !mule.Punching && mule.Has("ForeL"); if (!muleTorch) return; MuleWarm(0.15f * dt); var tip = mule.TipAt; WarLight.Flash(tip + MuleAhead * 1.1f, 8, 5.5f + Mathf.Sin(Time.time * 61), 0.05f); if ((muleClock -= dt) > 0) return; muleClock = 0.1f; TorchBurns(tip, MuleAhead, 0.1f);
        }

        void MulePunchLands()
        {
            var d = MuleAhead; var from = mule.ChestAt; var at = from + d * 1.35f; bool hit = false; MuleWarm(0.045f);
            foreach (var f in foes.ToArray()) { if (!f.Alive) continue; var to = f.Pos + Vector3.up * 1.1f - from; if (Flat(to).magnitude > 2.4f || Vector3.Angle(Flat(d), Flat(to)) > 48 || Mathf.Abs(to.y) > 1.8f) continue; hit = true; lastShotFrom = from; lastShotPower = 3; fallAs = Falling.Limp; HitFoe(f, 220, f.Pos + Vector3.up * 1.2f); }
            if (MuleStrikes(at, MuleArm, false)) hit = true; if (!hit && (mine.MineRoof(at) < at.y || !mine.Grid.Stand(at))) { hit = true; Bullets.Burst(at, -d + Vector3.up * 0.3f, d, Bullets.Kind.Stone, 2); }
            if (!hit) return; Sfx("punch_big", 0.8f); PlayClip(CarSound.Any("thud"), 0.6f); Haptics.Hit(1); muleShake = Mathf.Max(muleShake, 0.7f);
        }

        /// A long flame out of the glove: it goes through people, and into steel a bit at a time.
        void TorchBurns(Vector3 from, Vector3 d, float secs)
        {
            for (float r = 0.2f; r < 2.1f; r += 0.25f)
            {
                var at = from + d * r; foreach (var f in foes.ToArray()) if (f.Alive && (f.Pos + Vector3.up - at).sqrMagnitude < 0.65f) { lastShotFrom = from; lastShotPower = 1; HitFoe(f, 300 * secs, at); }
                if (MuleStrikes(at, secs * 1.5f * MuleArm, true) || mine.MineRoof(at) < at.y || at.y < mine.MineFloor(at)) { Bullets.Burst(at, -d + Vector3.up * 0.5f, d, Bullets.Kind.Metal, 1.5f); if (Random.value < 0.3f) Sfx("metal_hit", 0.14f); Haptics.Hit(0.12f); return; }
            }
        }

        // ---------- What it takes ----------

        void MuleHurt(float dmg, Vector3 at)
        {
            if (muleFell || mulePinned) return; muleHurtAt = Time.time; float was = muleHull; muleHull -= dmg * 0.42f / MuleTop; if (Shooting && !tourDies) muleHull = Mathf.Max(muleHull, 6); MuleWarm(0.010f); mule.Knock(); Spark(at, true); Sfx(Random.value < 0.5f ? "impactPlate_light_000" : "metal_hit", 0.4f); Haptics.Hit(0.3f); muleShake = Mathf.Max(muleShake, 0.22f);
            if (Mathf.FloorToInt(was / 34) != Mathf.FloorToInt(Mathf.Max(muleHull, 0) / 34) && muleLost < PlatesBy(mine.Id == "climb" ? climbAt : 0)) LosePlate(at - mule.ChestAt); if (muleHull > 0) return; muleHull = 0; muleFell = true; AirSounds.Under("breaker", 0.6f);
        }

        /// The next plate comes off, and you hear it land.
        void LosePlate(Vector3 way) { while (muleLost < MuleSuit.Plates.Length) { string p = MuleSuit.Plates[muleLost++]; if (!mule.Drop(p, muleFloor, -Flat(way).normalized, mine.transform)) continue; Sfx("impactPlate_heavy_001", 0.7f); Haptics.Hit(0.6f); return; } }
        public static void Clank(Vector3 at, float hard) => Sfx(hard > 0.4f ? "impactPlate_heavy_001" : "impactPlate_light_000", 0.15f + 0.5f * hard);

        // ---------- The guards, when they mean it ----------

        /// Somebody with a scarf and a rifle, at a spot of this place.
        Foe PitFoe(float x, float z, string gun = "ak47", float hp = 80)
        {
            var f = SpawnFoe(0, mine.MineNear(x, z, 0.35f), GunKey(gun), hp, false, foes.Count % 2 == 0 ? 106 : 103, 103, "Guard"); f.Story = true; f.Body.transform.SetParent(mine.transform, true); if (f.Held != null) f.Held.transform.SetParent(mine.transform, true); ArmyKit.Hat(f.Body, ArmyKit.Scarf, "ScarfBlack"); return f;
        }
        bool PitFight => foes.Exists(f => f.Active);

        /// They stand on the floor that's there, in the light that's there.
        void FoesInMine(float dt)
        {
            foreach (var f in foes) if (f.Body != null && !f.Down) { var t = f.Body.transform; var p = t.position; p.y = mine.MineFloor(p); t.position = p; } if (Time.time < foeLitAt || mine.War.Lamps == null) return; foeLitAt = Time.time + 0.12f;
            foreach (var f in foes) if (f.Body != null) { if (!foeSkin.TryGetValue(f, out var s)) { var l = new List<Renderer>(f.Body.GetComponentsInChildren<Renderer>(true)); if (f.Held != null) l.AddRange(f.Held.GetComponentsInChildren<Renderer>(true)); foeSkin[f] = s = l.ToArray(); } LightUp(s, f.Pos); }
        }
        /// Whoever is left behind a gate gives up on it.
        void FoesGone() { foreach (var f in foes.ToArray()) if (!f.Down) { Remove(f); foes.Remove(f); } gaveUpToast = false; lockFoe = null; }
    }
}
