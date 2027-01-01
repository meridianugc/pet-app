using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// The suit out west. You fly over the mountain where the freeway goes under it, into the clouds, and come out of them
    /// over Santa Monica: the same way a car goes, only higher. The land over there is laid out while you're in the white.
    public partial class Life
    {
        // ---------- Where you're headed ----------

        bool SuitWestern => Abroad.Here == Abroad.Coast && suitFly.Pos.z < -5000;
        /// The gate over the freeway tunnel, on this side and on the other.
        static Vector3 CloudGate(bool west) => west ? WestDive.Mouth + WestDive.By : WestDive.Mouth;
        /// In the suit: the spot to fly to now, and how far it is all the way to where you're really going.
        bool SuitWay(out Vector3 at, out string name, out float left)
        {
            at = default; name = null; left = 0; if (!suitOn || InMine || waypoint == null || WingsOn && goalAt != null) return false; var me = Flat(suitFly.Pos); at = waypoint.Value; name = waypointName;
            var t = Trip; string here = Save.abroad ?? "";
            if (t != null && t.Land != here && ByRoad(here, t.Land)) { at = CloudGate(here == "west"); name = t.Name; left = Flat(at - me).magnitude + Flat(t.At - CloudGate(here != "west")).magnitude; }
            else left = Flat(at - me).magnitude;
            return true;
        }

        // ---------- What's in the way over there ----------

        readonly List<(Rect foot, float from, float top)> westTops = new List<(Rect, float, float)>(); Vector3 westTopsAt = Vector3.one * 1e9f; float westTopsNext;
        /// The buildings round the suit, as solid blocks from the ground to the roof.
        void WestTops(Vector3 p)
        {
            if (Time.time < westTopsNext && Flat(p - westTopsAt).sqrMagnitude < 30 * 30) return; westTopsNext = Time.time + 0.5f; westTopsAt = p; westTops.Clear();
            foreach (var q in westNear) if (q.Ready && q.Roofs.Count > 0 && q.Far(p) < 130) foreach (var (foot, top) in q.Roofs) { var r = q.W(foot); if (top > 2.2f && p.x > r.xMin - 130 && p.x < r.xMax + 130 && p.z > r.yMin - 130 && p.z < r.yMax + 130) westTops.Add((r, q.At.y - 3, q.At.y + top)); }
        }
        bool WestHit(Vector3 p) { WestTops(p); foreach (var (r, lo, hi) in westTops) if (p.y > lo && p.y < hi && r.Contains(new Vector2(p.x, p.z))) return true; return false; }
        float WestTop(float x, float z) { float best = 0; foreach (var (r, _, hi) in westTops) if (hi > best && r.Contains(new Vector2(x, z))) best = hi; return best; }

        /// What you can run into, here or out west, and what's drawn far off.
        void SuitAirFor(Vector3 at)
        {
            flyAir?.Close(); if (SuitWestern) { westTopsNext = 0; flyAir = new AirMap(at) { Also = WestHit, AlsoTop = WestTop }; Beyond.Show(Town, false); ShapeShelf.FarView(false); RaftsAway(); return; }
            flyAir = new AirMap(at); StartCoroutine(flyAir.Start(Town.Roofs));
        }

        // ---------- Through the clouds ----------

        float cloudK, cloudT; int cloudStep; bool cloudWest; RectTransform cloudUi; Image cloudBack; readonly List<(RectTransform at, Image art, float turn, float born, float size)> cloudPuffs = new List<(RectTransform, Image, float, float, float)>(); Sprite cloudArt;
        /// How long the last crossing took from white to clear (test tours).
        public float CloudTook { get; private set; }
        bool InClouds => cloudStep > 0;
        /// On the way there by air: the land starts to go up as you come near.
        bool SuitHeadsWest => InClouds && cloudWest || Trip is TripTo t && t.Land == "west" && !WingsOn;

        /// Over the gate and headed for the other side?
        bool CloudsAhead(Vector3 p)
        {
            if (InMine || Lab.Down || UnderSea || WingsOn || HoundUp || suitLent > 0 || !suitFly.Aloft) return false; bool west = SuitWestern; if (!west && (Abroad.Here != null || p.z < -5000)) return false;
            var t = Trip; bool going = t != null && t.Land != Save.abroad && ByRoad(Save.abroad ?? "", t.Land); var d = Flat(p - CloudGate(west)); float head = Mathf.DeltaAngle(suitFly.Yaw, 270);
            if (going) return d.magnitude < 170 || !west && p.x < WestDive.Mouth.x - 40;
            return !west && p.x < WestDive.Mouth.x - 330 && Mathf.Abs(head) < 60;      // nobody asked, but straight on west is where it is
        }

        void CloudsIn() { cloudWest = !SuitWestern; cloudStep = 1; cloudT = 0; if (cloudUi == null) MakeClouds(); cloudUi.gameObject.SetActive(true); PlayClip(AirSounds.Clip("under_hiss"), 0.25f); }

        /// Every frame in the white: it flies itself, straight on, until there's something to fly over.
        bool CloudFlight(float dt)
        {
            if (cloudStep == 0) { if (!CloudsAhead(suitFly.Pos)) return false; CloudsIn(); }
            cloudT += Time.unscaledDeltaTime; var f = suitFly; float yaw = cloudWest ? 270 : 90; if (cloudStep < 3) suitYaw = Mathf.MoveTowardsAngle(suitYaw, cloudStep == 2 ? CloudYaw() : yaw, dt * 50); suitTilt = Mathf.MoveTowards(suitTilt, 2, dt * 20);
            if (cloudStep == 1) { cloudK = Mathf.MoveTowards(cloudK, 1, dt / 1.1f); if (cloudK >= 1) { CloudSwap(); cloudStep = 2; cloudT = 0; } }
            else if (cloudStep == 2)
            {
                bool laid = !cloudWest || westWhole && !westNear.Exists(p => !p.Ready && p.Far(f.Pos) < Mathf.Min(p.Up, 300)); if (cloudT > 2.2f && laid || cloudT > 60) { cloudStep = 3; CloudTook = cloudT; Perf?.Write($"{DateTime.Now:HH:mm:ss} CLOUDS {(cloudWest ? "west" : "home")} {cloudT:0.0} s, {PerfLog.UsedGb:0.00} GB"); if (cloudWest && Save.First("suitwest")) Hud.Say("Santa Monica, from above.", Hud.Gold, 3.5f); }
            }
            else { cloudK = Mathf.MoveTowards(cloudK, 0, dt / 1.7f); if (cloudK <= 0) { cloudStep = 0; cloudUi.gameObject.SetActive(false); return false; } }
            DrawClouds(); if (cloudStep == 3) return false;
            // Held at speed, on the spot while the land comes: in the white nobody can tell.
            var go = Quaternion.Euler(0, suitYaw, 0) * Vector3.forward; f.Throw(cloudStep == 2 ? f.Pos : f.Pos + go * 60 * dt + Vector3.up * 6 * dt, go * 60); f.Heat = Mathf.MoveTowards(f.Heat, 0.15f, dt * 0.25f); return true;
        }

        float CloudYaw() { var t = Trip; var to = t != null && t.Land == (Save.abroad ?? "") ? t.At : waypoint ?? (cloudWest ? West.W(0, 0, -60) : Lab.Mouth); to = Flat(to - suitFly.Pos); return to.sqrMagnitude > 1 ? Quaternion.LookRotation(to).eulerAngles.y : cloudWest ? 270 : 90; }

        /// The change itself, in the thick of it.
        void CloudSwap()
        {
            var coast = Abroad.Coast; var f = suitFly; var was = f.Pos; bool west = cloudWest; var to = CloudGate(west); SplintersAway(); RaftsAway();
            Abroad.Here = west ? coast : null; Save.abroad = west ? coast.Id : ""; if (coast.Root != null) coast.Root.gameObject.SetActive(west); float floor = west ? Abroad.H(to.x, to.z) : Mtn.In(to.x, to.z) ? Mtn.Grid(to.x, to.z) : 0; to.y = Mathf.Max(floor + 170, Mathf.Min(was.y, 320)); f.Pos = to; suitCamHigh = to.y; suitYaw = suitCamYaw = CloudYaw();
            ClearWaypoint(false, true); if (west) { Abroad.Feet = Mathf.Max(0, floor); You.transform.position = Flat(to); } else { You.transform.position = Flat(to); WestGone(Flat(to)); }
            if (Mochi != null && !Mochi.Riding && !west) Mochi.transform.position = You.transform.position; Rig.Carry(to - was); Rig.Bounds = Town.CamBounds; Physics.SyncTransforms(); suitDeck = new SuitDeck(); SuitAirFor(to); if (!west) { Beyond.Show(Town, true); ShapeShelf.FarView(true); SetUpRafts(); }
            tripLand = null; tripAsk = false; var t = Trip; if (t != null && t.Land == Save.abroad) { tripLand = Save.abroad; WayToDoor(t); }
        }

        /// Nobody's over there any more.
        void WestGone(Vector3 me) { WestPeopleTick(false, me); WestSittersTick(false, me); WestSkiTick(false, me); StudioTick(false, me); OddJobsTick(false, me); BallTick(false, me); }

        void CloudsOff() { cloudStep = 0; cloudK = 0; if (cloudUi != null) cloudUi.gameObject.SetActive(false); }

        void MakeClouds()
        {
            cloudUi = Ui.Rect("Clouds", Hud.Safe.parent); Ui.Stretch(cloudUi); cloudUi.SetAsFirstSibling(); Ui.OwnSheet(cloudUi); cloudBack = Ui.Rect("White", cloudUi).gameObject.AddComponent<Image>(); cloudBack.raycastTarget = false; Ui.Stretch(cloudBack.rectTransform);
            const int S = 128; var tex = new Texture2D(S, S, TextureFormat.RGBA32, true) { name = "Cloud", wrapMode = TextureWrapMode.Clamp }; var px = new Color32[S * S];
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                float u = (x + 0.5f) / S * 2 - 1, v = (y + 0.5f) / S * 2 - 1, r = Mathf.Sqrt(u * u + v * v), n = 0, a = 0.5f, q = 2.3f; for (int o = 0; o < 4; o++) { n += Mathf.PerlinNoise(u * q + 7.3f * o + 9, v * q + 3.1f * o + 9) * a; q *= 2; a *= 0.5f; }
                px[y * S + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01((n - 0.18f - r * r * 0.62f) * 2.4f) * Mathf.Clamp01((1 - r) * 5)));
            }
            tex.SetPixels32(px); tex.Apply(true, true); cloudArt = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f));
            for (int i = 0; i < 16; i++) { var img = Ui.Rect("Puff", cloudUi).gameObject.AddComponent<Image>(); img.sprite = cloudArt; img.raycastTarget = false; Ui.Place(img.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * 900); cloudPuffs.Add((img.rectTransform, img, i * 137.5f, i / 16f, 0.7f + (i * 7 % 10) * 0.06f)); }
        }

        /// The white itself, and wisps of it coming at you and past.
        void DrawClouds()
        {
            float day = 1 - FlyDark; var light = Color.Lerp(new Color(0.10f, 0.12f, 0.17f), Color.Lerp(RenderSettings.fogColor, Color.white, 0.55f), day); light.a = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.25f, 0.95f, cloudK)); cloudBack.color = light;
            foreach (var (at, art, turn, born, size) in cloudPuffs)
            {
                float k = Mathf.Repeat(born + Time.unscaledTime * 0.62f, 1), a = turn * Mathf.Deg2Rad, far = k * k; at.anchoredPosition = new Vector2(Mathf.Cos(a) * 1500, Mathf.Sin(a) * 800) * far; at.localRotation = Quaternion.Euler(0, 0, turn + k * 14); at.localScale = Vector3.one * size * (0.35f + far * 2.6f);
                var c = Color.Lerp(light, day > 0.5f ? Color.white : new Color(0.30f, 0.34f, 0.44f), 0.65f); c.a = Mathf.Clamp01(k * 4) * Mathf.Clamp01((1 - k) * 2.5f) * Mathf.Clamp01(cloudK * 2.2f) * 0.85f; art.color = c;
            }
        }

        // ---------- The way, in the helmet ----------

        RectTransform wayTape, wayMark, wayTurn; Image wayBack; CanvasGroup wayGroup; Text wayName, wayLeftUi; Image wayPip, wayEdge; readonly List<(RectTransform at, Text word, Image tick, float deg)> wayTicks = new List<(RectTransform, Text, Image, float)>(); readonly LineRenderer[] wayChevron = new LineRenderer[6]; float waySlide, wayPace; int wayShown = -1; string wayTold;
        const float TapeWide = 620, TapeDegrees = 100;

        void MakeSuitWay()
        {
            var mid = new Vector2(0.5f, 0.5f); var top = new Vector2(0.5f, 1);
            // A ribbon of the compass along the brow, with a pin on it where you're headed.
            wayTape = Ui.Rect("Compass", suitUi); Ui.Place(wayTape, top, top, new Vector2(0, -132), new Vector2(TapeWide, 46)); Ui.OwnSheet(wayTape); wayGroup = wayTape.gameObject.AddComponent<CanvasGroup>(); wayGroup.blocksRaycasts = wayGroup.interactable = false;
            string[] letters = { "N", "E", "S", "W" };
            for (int i = 0; i < 24; i++)
            {
                bool big = i % 6 == 0, half = i % 3 == 0; var r = Ui.Rect("Tick", wayTape); Ui.Place(r, mid, mid, Vector2.zero, new Vector2(60, 46)); var t = Ui.Panel("Line", r, Color.white, false); t.sprite = null; t.raycastTarget = false; Ui.Place(t.rectTransform, top, top, new Vector2(0, -2), new Vector2(3, half ? 15 : 9));
                Text w = null; if (big) { w = Ui.Label("Letter", r, letters[i / 6], 25, Color.white, true); Ui.Place(w.rectTransform, mid, mid, new Vector2(0, -8), new Vector2(60, 32)); } wayTicks.Add((r, w, t, i * 15));
            }
            var pip = Hud.Art(wayTape, Icons.Get("pin"), Vector2.zero, 34); pip.color = DriveHud.WayColor; wayPip = pip;
            // Round the place itself: a ring with its name, how far and how long.
            var ring = RingPart("Going to", suitUi, DriveHud.WayColor, 84, 0.07f); wayMark = ring.rectTransform; wayEdge = ring; wayMark.SetAsFirstSibling(); wayTurn = Ui.Rect("Turn", wayMark); Ui.Place(wayTurn, mid, mid, Vector2.zero, new Vector2(84, 84)); var tip = Hud.Art(wayTurn, Icons.Get("play1"), new Vector2(0, 58), 34); tip.color = DriveHud.WayColor; tip.rectTransform.localRotation = Quaternion.Euler(0, 0, 90);
            RoundPart("Dot", wayMark, Color.white, 12, Vector2.zero); wayBack = Ui.Panel("Back", wayMark, new Color(0.05f, 0.08f, 0.13f, 0.72f), false, 2); wayBack.raycastTarget = false; Ui.Place(wayBack.rectTransform, mid, mid, new Vector2(0, -79), new Vector2(200, 84)); wayName = Ui.Label("Name", wayMark, "", 25, Color.white, true); Ui.Place(wayName.rectTransform, mid, mid, new Vector2(0, -62), new Vector2(420, 34)); wayLeftUi = Ui.Label("Far", wayMark, "", 23, new Color(0.86f, 0.94f, 1), true); Ui.Place(wayLeftUi.rectTransform, mid, mid, new Vector2(0, -91), new Vector2(420, 32)); foreach (var t in new[] { wayName, wayLeftUi }) { var s = t.gameObject.AddComponent<Shadow>(); s.effectColor = new Color(0, 0, 0, 0.75f); s.effectDistance = new Vector2(1.5f, -1.5f); }
            Hud.RoundButton(suitUi, "map", HudDark, Color.white, 84, () => { if (!Hud.Covered && !OnContract && !InMine && !InClouds) OpenMap(); }, out var map); map.type = Image.Type.Simple; Ui.Place(map.rectTransform, top, top, new Vector2(-112, -32), new Vector2(84, 84));
            for (int i = 0; i < wayChevron.Length; i++)
            {
                var l = wayChevron[i] = new GameObject("This way") { layer = 1 }.AddComponent<LineRenderer>(); l.transform.SetParent(transform, false); l.useWorldSpace = true; l.positionCount = 3; l.sharedMaterial = Suit.Soft(false); l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; l.numCornerVertices = 2; l.enabled = false;
            }
        }

        static string HowFar(float m) => m >= 995 ? (m / 1000).ToString("0.0") + " km" : Mathf.Max(0, Mathf.RoundToInt(m / 10) * 10) + " m";

        void SuitWayTick(float dt)
        {
            if (wayTape == null) MakeSuitWay(); bool go = SuitWay(out var at, out var name, out float left); var f = suitFly; var cam = Rig.Cam; On(wayTape.gameObject, !InMine);
            if (!InMine)
            {
                float look = cam.transform.eulerAngles.y, per = TapeWide / TapeDegrees; void Put(RectTransform r, float off, bool keep) { float x = Mathf.Clamp(off, -TapeDegrees / 2, TapeDegrees / 2); bool on = keep || Mathf.Abs(off) < TapeDegrees / 2; On(r.gameObject, on); if (on) r.anchoredPosition = new Vector2(x * per, r.anchoredPosition.y); }
                foreach (var (r, word, tick, deg) in wayTicks) { float off = Mathf.DeltaAngle(look, deg); Put(r, off, false); if (!r.gameObject.activeSelf) continue; float fade = Mathf.Round(Mathf.Clamp01((1 - Mathf.Abs(off) / (TapeDegrees / 2)) * 3) * 12) / 12; var c = new Color(1, 1, 1, 0.85f * fade); if (tick.color != c) tick.color = c; if (word != null && word.color != c) word.color = c; }
                On(wayPip.gameObject, go); if (go) { float off = Mathf.DeltaAngle(look, Yaw(f.Pos, at)); wayPip.rectTransform.anchoredPosition = new Vector2(0, 30); Put(wayPip.rectTransform, off, true); }
            }
            bool mark = go && !InClouds; On(wayMark.gameObject, mark);
            if (mark)
            {
                // Held over the roof of the place from far off, and down on its doorstep as you come in.
                float flat = Flat(at - f.Pos).magnitude, floor = PocketPet.Town.GroundY(at.x, at.z, 0), up = Mathf.Lerp(2, 40, Mathf.InverseLerp(40, 500, flat)); var aim = new Vector3(at.x, floor + up, at.z); var sp = cam.WorldToScreenPoint(aim); var r = suitUi.rect; bool behind = sp.z < 0; if (behind) sp = new Vector3(Screen.width - sp.x, Screen.height - sp.y, 1);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(suitUi, sp, null, out var p); var c = r.center; float hx = r.width * 0.3f, hy = r.height / 2 - 190; var d = p - c; float over = Mathf.Max(Mathf.Abs(d.x) / hx, Mathf.Abs(d.y) / hy); bool edge = behind || over > 1; if (edge) { if (d.sqrMagnitude < 1) d = Vector2.right; d /= Mathf.Max(Mathf.Abs(d.x) / hx, Mathf.Abs(d.y) / hy); }
                wayMark.anchoredPosition = c + d; On(wayTurn.gameObject, edge); if (edge) wayTurn.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90);
                // How long at this speed, or at an easy cruise while you're still standing about.
                float closing = Mathf.Max(Vector3.Dot(Flat(f.Vel), Flat(at - f.Pos).normalized), 0); wayPace = Mathf.Lerp(wayPace, closing > 12 ? closing : f.Top * 0.7f, 1 - Mathf.Exp(-dt * 1.5f)); int secs = Mathf.CeilToInt(left / Mathf.Max(wayPace, 8)), key = Mathf.RoundToInt(left / 10) * 1000 + Mathf.Min(secs, 999);
                if (key != wayShown || wayTold != name) { wayShown = key; wayTold = name; wayName.text = name; wayLeftUi.text = flat < 45 && left < 60 ? f.Aloft ? "Set down here" : "You're here" : HowFar(left) + "  ·  " + secs / 60 + ":" + (secs % 60).ToString("00"); wayBack.rectTransform.sizeDelta = new Vector2(Mathf.Max(wayName.preferredWidth, wayLeftUi.preferredWidth) + 44, 84); }
            }
            // And arrows in the air ahead, sliding the way you should go: over what stands in between, and down at the end.
            bool lead = mark && f.Aloft && Flat(at - f.Pos).magnitude > 55; waySlide = Mathf.Repeat(waySlide + dt * 1.1f, 1); var to = Flat(at - f.Pos); float all = to.magnitude; if (lead) to /= all;
            for (int i = 0; i < wayChevron.Length; i++)
            {
                var l = wayChevron[i]; float s = 26 + (i + waySlide) * 17; bool on = lead && s < all - 12; if (l.enabled != on) l.enabled = on; if (!on) continue;
                float end = Mathf.InverseLerp(260, 40, all - s), y = Mathf.Lerp(f.Pos.y + 1.2f, PocketPet.Town.GroundY(at.x, at.z, 0) + 3, end * end); var q = Flat(f.Pos) + to * s; y = PocketPet.Num.Max(y, FlyFloor(new Vector3(q.x, y, q.z)) + 5, flyAir != null && end < 0.9f ? flyAir.Top(q.x, q.z) + 5 : 0); q.y = y; var side = Right(to) * 3.2f; float a = Mathf.Clamp01((i + waySlide) * 1.2f) * Mathf.Clamp01((wayChevron.Length - i - waySlide) * 0.8f);
                l.SetPosition(0, q - side - to * 3.4f); l.SetPosition(1, q); l.SetPosition(2, q + side - to * 3.4f); l.widthMultiplier = 1.1f; var col = DriveHud.WayColor; col.a = a; l.startColor = l.endColor = col;
            }
        }

        void SuitWayOff() { foreach (var l in wayChevron) if (l != null) l.enabled = false; CloudsOff(); }
    }
}
