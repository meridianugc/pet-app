using System;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// What the new parts and the old ones do while you're flying: a cockpit that lands itself, the runway drawn on the glass
    /// when there's nothing but fog behind it, and the amber light that comes on when you've been putting something off.
    public partial class Life
    {
        AirFit FitNow => flight?.Own?.fit;
        int DeckNow => FitNow?.deck ?? 0;
        bool LandsHerself => DeckNow >= 2 && flight.S.Fit != null;

        // ---------- Down by herself ----------

        Strip autoStrip; int autoEnd;
        /// Where the autopilot means to put her down, if this cockpit can.
        bool AutoGoal(out Strip s, out int end)
        {
            s = null; end = 0; if (!LandsHerself || trip != null && trip.Crew) return false; if (trip != null) { s = trip.To; end = trip.End; return s != null; }
            s = GoStrip; if (s == null) return false; if (s != autoStrip) { autoStrip = s; autoEnd = EasyEnd(s); } end = autoEnd; return true;
        }
        /// How wide she turns at this speed: a big jet needs over a mile and a half to come about.
        static float Bend(float v) => Mathf.Max(150, v * v / 4.9f); bool autoOut;

        /// Where to point her until she's lined up: out beside the runway the other way if she's too close in, then round onto it.
        float AutoYaw(Strip s, int end, out bool nearIt)
        {
            var f = flyer; var d = s.Way(end); var r = s.Aim(end) - f.Pos; float away = r.x * d.x + r.z * d.z, side = r.z * d.x - r.x * d.z, wide = Bend(Mathf.Min(f.V, f.StallSpeed * 1.5f)), gate = 2500 + wide * 0.9f; nearIt = away * away + side * side < 1e8f;
            if (away < gate * 0.8f) autoOut = true; else if (away > gate + wide * 0.4f && Mathf.Abs(side) > wide * 1.4f || away > gate + wide * 3.5f) autoOut = false; float turn = autoOut ? 180 - Mathf.Clamp(((side >= 0 ? 1 : -1) * wide * 2.2f - side) / wide * 45, -70, 70) : -Mathf.Sign(side) * Mathf.Acos(Mathf.Clamp(1 - Mathf.Abs(side) / (wide * 1.5f), away > gate * 3 ? -0.2f : 0.4f, 1)) * Mathf.Rad2Deg; return s.Yaw(end) + turn;
        }
        /// How far over what's below she keeps, on the way in: less and less as the runway comes up.
        static float Over(float left) => Mathf.Clamp(left * 0.042f, 25, 90);
        /// Nothing between here and the runway that would keep her up too high to get down after it.
        bool ClearIn(Strip s, int end, float away)
        {
            var aim = s.Aim(end); var d = s.Way(end); var r = aim - flyer.Pos; if (Mathf.Abs(r.x * d.z - r.z * d.x) < 60) return true; float glide = Mathf.Tan(s.Glide[end] * Mathf.Deg2Rad);
            for (float a = away; a > 700; a -= 130) { float floor = FlyFloor(Vector3.Lerp(aim, flyer.Pos, a / away)) - s.A.y; if (floor > 30 && floor + Over(a) - a * glide > (a - 700) * 0.04f) return false; }
            return true;
        }
        /// True while she's looking after it, so nobody hands her back to you.
        bool AutoLands()
        {
            var f = flyer; if (landTo != null)
            {
                if (f.OnGround && f.V < 0.5f) { landTo = null; flyAuto = false; if (inCabin != null) BackToControls(); Hud.Say(Pick("Parked itself on the numbers. Show-off.", "Down. You can uncross your arms now.", "She did that better than you do."), Hud.Mint, 3.5f); return true; }
                if (inCabin == null && (flyStick != null ? flyStick() : Hud.Stick.Value).magnitude > 0.6f) AutoOn(false); return true;
            }
            if (f.OnGround || !AutoGoal(out var s, out int end)) return false; var d = s.Way(end); var r = s.Aim(end) - f.Pos; float away = r.x * d.x + r.z * d.z, side = Mathf.Abs(r.x * d.z - r.z * d.x), off = Mathf.Abs(Mathf.DeltaAngle(f.Yaw, s.Yaw(end))), bend = Bend(f.V);
            // Only once there's room left to straighten out, slow down and come down.
            if (away > 900 + Mathf.Max(0, f.V - f.StallSpeed * 1.45f) * 45 + bend * (off / 57.3f * 1.1f + Mathf.Sqrt(2 * side / bend) * 0.9f) && side < 90 + away * 0.25f && off < 70 && f.Pos.y - s.A.y - away * Mathf.Tan(s.Glide[end] * Mathf.Deg2Rad) < (away - 700) * 0.075f && ClearIn(s, end, away)) { autoOut = false; landTo = s; landEnd = end; Hud.Say(Pick("She's got the runway. Sit on your hands.", "Locked on. She'll take it from here."), Hud.Mint, 3); Sfx("ui_pluck_001", 0.5f); }
            return true;
        }

        // ---------- What the weather does to the view ----------

        /// Down in the murk you see what there is to see. Up on top of it the sky's clear.
        void FlyMurk()
        {
            if (oddFog > 0 || Abroad.Here != null || aloft != null || odd != null && odd.Away) return; float thick = Mathf.Max(Weather.Mist, Mathf.Max(Weather.Rain * 0.35f, Weather.Snow * 0.6f)); if (thick < 0.02f || flyer == null) return; thick *= 1 - Mathf.InverseLerp(130, 420, flyer.Pos.y - flyGround);
            RenderSettings.fogStartDistance = Mathf.Lerp(420, 40, thick); RenderSettings.fogEndDistance = Mathf.Lerp(FlyView - 150, 520, Mathf.Sqrt(thick));
        }

        // ---------- The runway on the glass ----------

        RectTransform deckGlassUi; readonly Image[] glassLine = new Image[13]; RectTransform glassRing;
        void DeckGlassTick()
        {
            bool show = flyCockpit && flyer != null && inCabin == null && aloft == null && !flyCrashed && Mathf.Abs(flyLook) < 40 && FitNow != null && DeckNow >= 3; if (!show) { if (deckGlassUi != null) On(deckGlassUi.gameObject, false); return; }
            if (deckGlassUi == null)
            {
                deckGlassUi = Ui.Rect("Runway on the glass", flyUi); Ui.Stretch(deckGlassUi); deckGlassUi.SetAsFirstSibling(); var lit = new Color(0.35f, 1f, 0.62f, 0.92f);
                for (int i = 0; i < glassLine.Length; i++) { var l = Ui.Rect("Line", deckGlassUi).gameObject.AddComponent<Image>(); l.color = lit; l.raycastTarget = false; l.rectTransform.anchorMin = l.rectTransform.anchorMax = Vector2.zero; l.rectTransform.pivot = new Vector2(0, 0.5f); glassLine[i] = l; }
                var ring = Ui.Rect("Where she's going", deckGlassUi).gameObject.AddComponent<Image>(); ring.sprite = Icons.Ring(0.14f); ring.color = lit; ring.raycastTarget = false; glassRing = ring.rectTransform; glassRing.anchorMin = glassRing.anchorMax = Vector2.zero; glassRing.sizeDelta = new Vector2(30, 30);
            }
            On(deckGlassUi.gameObject, true); var cam = Rig.Cam; var c = cam.transform; float w = deckGlassUi.rect.width, h = deckGlassUi.rect.height, tan = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad), wide = tan * cam.aspect; int n = 0; var f = flyer;
            Vector2 Flat2(Vector3 v) => new Vector2((v.x / (v.z * wide) * 0.5f + 0.5f) * w, (v.y / (v.z * tan) * 0.5f + 0.5f) * h);
            void Line(Vector3 a, Vector3 b, float thick, bool sky = false)
            {
                if (n >= glassLine.Length) return; var l = glassLine[n++]; Vector3 p = sky ? c.InverseTransformDirection(a) : c.InverseTransformPoint(a), q = sky ? c.InverseTransformDirection(b) : c.InverseTransformPoint(b); float near = sky ? 0.05f : 1; if (p.z < near && q.z < near) { On(l.gameObject, false); return; }
                if (p.z < near) p = Vector3.Lerp(p, q, (near - p.z) / (q.z - p.z)); else if (q.z < near) q = Vector3.Lerp(q, p, (near - q.z) / (p.z - q.z)); Vector2 s = Flat2(p), e = Flat2(q), d = e - s; if (d.sqrMagnitude < 0.5f) { On(l.gameObject, false); return; } On(l.gameObject, true); l.rectTransform.anchoredPosition = s; l.rectTransform.sizeDelta = new Vector2(Mathf.Min(d.magnitude, 6000), thick); l.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            }
            // The level line, and a tick three degrees under it: hold the ring on that and she comes down just right.
            Vector3 Sky(float yaw, float up) => Quaternion.Euler(-up, f.Yaw + yaw, 0) * Vector3.forward; Line(Sky(-26, 0), Sky(-3, 0), 3, true); Line(Sky(3, 0), Sky(26, 0), 3, true); Line(Sky(-9, -3), Sky(-5, -3), 2.5f, true); Line(Sky(5, -3), Sky(9, -3), 2.5f, true);
            var strip = trip != null && trip.To != null ? trip.To : f.OnGround ? StripAt(f.Pos, 30) ?? GoStrip : GoStrip; int end = strip == null ? 0 : trip != null && trip.To == strip ? trip.End : Vector3.Dot(strip.Way(0), Quaternion.Euler(0, f.Yaw, 0) * Vector3.forward) >= 0 ? 0 : 1;
            if (strip != null && Flat(strip.Mid - f.Pos).magnitude < 5200)
            {
                var d = strip.Way(end); var o = new Vector3(d.z, 0, -d.x) * strip.Half; Vector3 a = end == 0 ? strip.A : strip.B, b = end == 0 ? strip.B : strip.A, lift = Vector3.up * 0.3f; a += lift; b += lift; var aim = strip.Aim(end) + lift;
                Line(a - o, a + o, 3.5f); Line(b - o, b + o, 2.5f); Line(a - o, b - o, 3); Line(a + o, b + o, 3); foreach (int s in new[] { -1, 1 }) Line(aim + o * (s * 0.25f), aim + o * (s * 0.75f), 4); if (!f.OnGround) { var far = a - d * 900; Line(far, a, 1.5f); }
            }
            for (; n < glassLine.Length; n++) On(glassLine[n].gameObject, false);
            var v = f.Velocity.sqrMagnitude > 25 ? c.InverseTransformDirection(f.Velocity.normalized) : Vector3.zero; On(glassRing.gameObject, v.z > 0.2f && !f.OnGround); if (v.z > 0.2f) glassRing.anchoredPosition = Flat2(v);
        }

        // ---------- Wear ----------

        /// The wheels came down: gently costs nothing.
        void WornByLanding(float hard) { var f = FitNow; if (f == null) return; float k = Mathf.Clamp01((hard - 1.4f) / 3.2f); f.worn[AirFit.Wheels] = Mathf.Min(1, f.worn[AirFit.Wheels] + 0.09f * k); f.worn[AirFit.Body] = Mathf.Min(1, f.worn[AirFit.Body] + 0.05f * k); }
        /// A flight of your own, home again. Trips count theirs when they're over.
        void WornByFlying(OwnedPlane p) { if (p == null || trip != null) return; p.fit.Fly(flySince / 60, 0, new System.Random(UnityEngine.Random.Range(0, 1 << 30))); }

        public static readonly string[] PartNames = { "Engines", "Wheels", "Body", "Cockpit", "Cabin" }, PartIcons = { "gear", "automobile", "airplane", "desktop-computer", "chair" };

        // ---------- The amber light ----------

        Image lampPic; float lampAt = -1, lampFor; bool lampSet;
        void LampTick(float dt)
        {
            var fit = FitNow; bool on = fit != null && fit.light >= 0 && inCabin == null && flyUi != null; if (on && lampPic == null) { lampPic = Ui.Panel("Amber light", flyUi, new Color(0.09f, 0.13f, 0.20f, 0.9f), true); lampPic.type = Image.Type.Simple; lampPic.raycastTarget = false; Ui.Shadow(lampPic, 0.3f, 5); var top = new Vector2(0.5f, 1); Ui.Place(lampPic.rectTransform, top, top, new Vector2(0, -118), new Vector2(84, 84)); Hud.Art(lampPic.transform, ActIcons.Art("warning"), Vector2.zero, 52); }
            if (lampPic != null) { On(lampPic.gameObject, on); if (on) lampPic.rectTransform.localScale = Vector3.one * (1 + 0.06f * Mathf.Sin(Time.time * 5)); }
            // Out on your own, with nobody in the back: it can come on any time you've let something go.
            if (fit == null || trip != null || flyer == null) return; if (flyer.OnGround) { lampAt = -1; lampSet = false; lampFor = 0; return; } if (!lampSet) { lampSet = true; lampAt = fit.light < 0 && Luck() < fit.Risk * 1.5f && !Shooting ? UnityEngine.Random.Range(12f, 130f) : -1; } if (lampAt < 0) return; lampFor += dt; if (lampFor < lampAt) return; lampAt = -1; LampOn(true);
        }

        /// Which part it is: the more worn, the likelier.
        int LampOn(bool alone)
        {
            var fit = FitNow; if (fit == null) return 0; float sum = 0; for (int i = 0; i < 4; i++) sum += Mathf.Pow(fit.worn[i], 3); float r = Luck() * sum; int part = 0; for (int i = 0; i < 4; i++) { r -= Mathf.Pow(fit.worn[i], 3); if (r <= 0) { part = i; break; } } fit.light = part; AirSounds.Chime(); Haptics.Hit(0.6f); if (!alone) return part;
            string say = LampSays(part); switch (part) { case AirFit.Engines: flyer.Pull *= 0.8f; flyer.Watts *= 0.8f; flyShake = 0.6f; break; case AirFit.Body: flyShake = 0.8f; break; case AirFit.Deck: if (flyAuto) AutoOn(false); break; } Hud.Say(say + " Get her to the hangar after this one.", Hud.Gold, 6); return part;
        }
        static string LampSays(int part) => part switch { AirFit.Engines => Pick("Amber light. Oil pressure's sagging on one side.", "Amber light. Something's running hotter than it should."), AirFit.Wheels => Pick("Amber light. It says the brakes are worn down to nothing.", "Amber light. One of the tires is losing air."), AirFit.Body => Pick("Amber light. A panel's rattling somewhere behind you.", "Amber light. There's a whistle in the wing that wasn't there yesterday."), _ => Pick("Amber light. Half the screens blinked and came back.", "Amber light. Two of the instruments don't agree.") };

        void Lamp()
        {
            int part = LampOn(false); var fit = FitNow; if (fit == null) { Trouble = null; return; } bool real = troubleTruth >= 0 ? troubleTruth % 2 == 1 : Luck() < 0.25f + 0.6f * fit.worn[part];
            void Bites() { switch (part) { case AirFit.Engines: Trouble = new Mishap { Key = "engine" }; EngineQuits(); return; case AirFit.Wheels: TurnBack(false); Settled("There goes a tire, up here of all places. Land her long and keep your feet off the brakes.", -0.35f, Hud.Coral); return; case AirFit.Body: airRough = 0.8f; flyShake = 1; Late(20); Settled("The panel let go. You flew the rest of it low and slow, with a noise like a snare drum.", -0.45f, Hud.Coral); return; default: Late(12); Settled("The screens went dark, one at a time. You flew it on a compass and a watch, and nobody back there knew.", -0.1f, Hud.Gold, 0.05f); return; } }
            Choice("Up front", "warning", LampSays(part), ("Press on", "It's amber, not red.", "right-arrow", () => { if (real) Then(UnityEngine.Random.Range(3f, 9f), () => { if (aloft != null) Bites(); else Settled(null, 0); }); else { fit.light = part; Settled(Pick("It went out again by itself. They do that. Until they don't.", "Nothing came of it. You'll want that looked at."), 0); } }),
                (flightCabin != null && flightCabin.CanWalk ? "Look out of the window" : null, "Go back over the wing and see for yourself.", "eyes", () => { GoBack(null); var c = CabinNow; var seat = c.Spots.Find(s => s.Kind == "seat" && Mathf.Abs(s.At.z - flight.S.Z(flight.S.WingD + flight.S.Root * 0.5f)) < 2.2f) ?? c.Spots.Find(s => s.Kind == "seat"); if (seat == null) { Settled(null, 0); return; } DoAt(OnTheAisle(c, seat.At), "Look out", "eyes", () => Choice("Over the wing", "eyes", real ? part switch { AirFit.Engines => "A thin gray line behind the engine, and it's getting thicker.", AirFit.Wheels => "Nothing to see. But you can hear something flapping under the floor.", AirFit.Body => "A corner of a panel's up, and it's beating on the wing.", _ => "The wing's fine. The lights in here keep dipping, though." } : "Clean wing, steady flap, sun on the metal. Not a thing.", ("Press on", real ? "It's your name on the door." : "A bad bulb. It has to be.", "right-arrow", () => { if (real) Bites(); else Settled("A bad bulb. You told the co-pilot you knew.", 0.05f); }), ("Turn back", "Better a late plane than a lost one.", "airplane-arrival", () => { TurnBack(real); Settled(real ? "Good eyes. The mechanics whistled when they saw it." : "There was nothing wrong with her. Everybody was very polite about it.", real ? 0.2f : -0.3f); }))); }),
                ("Turn back", "Home, and let somebody with a wrench look at it.", "airplane-arrival", () => { TurnBack(real); Settled(real ? "Right call. It wouldn't have lasted the trip." : "It was the bulb. The bulb!", real ? 0.15f : -0.3f); }));
        }
    }
}
