using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// What you see on a flight of your own: where from and where to with a little plane between them, how they feel in the
    /// back, the ring in the sky you climb through, the rings down to the runway, the sea of clouds, and the people in the seats.
    public partial class Life
    {
        // ---------- At the top of the screen ----------

        RectTransform tripUi, tripPlane, tripPin; Image tripHeart, tripPinArt, tripFill, autoBack, walkBack, ringBack, runwayBack; Text tripNote, tripFar; Button tripSkip;
        const float TripLine = 260;

        void TripHud(bool on)
        {
            if (tripUi != null) { Destroy(tripUi.gameObject); tripUi = null; } if (tripPin != null) { Destroy(tripPin.gameObject); tripPin = null; } if (!on || trip == null) return; var t = trip; var mid = new Vector2(0.5f, 0.5f); var left = new Vector2(0, 0.5f); var top = new Vector2(0.5f, 1);
            var pill = Ui.Panel("Trip", Hud.Safe, Hud.Glass, true); pill.raycastTarget = false; Ui.Shadow(pill, 0.25f, 5); tripUi = pill.rectTransform; Ui.Place(tripUi, top, new Vector2(0, 1), new Vector2(72, -36), new Vector2(92 + TripLine + 176, 76));
            var bg = Hud.Art(tripUi, Icons.Get("heart"), Vector2.zero, 48); bg.color = new Color(1, 1, 1, 0.22f); Ui.Place(bg.rectTransform, left, mid, new Vector2(42, 0), new Vector2(48, 48)); tripHeart = Hud.Art(tripUi, Icons.Get("heart"), Vector2.zero, 48); Ui.Place(tripHeart.rectTransform, left, mid, new Vector2(42, 0), new Vector2(48, 48)); tripHeart.type = Image.Type.Filled; tripHeart.fillMethod = Image.FillMethod.Vertical; tripHeart.fillOrigin = 0;
            Text Word(string s, int size, Color c, float x, float y, float w) { var l = Ui.Label("Word", tripUi, s, size, c, true, TextAnchor.MiddleCenter); Ui.Place(l.rectTransform, left, mid, new Vector2(x, y), new Vector2(w, 40)); return l; }
            float x0 = 112; Word(t.Start.Code, 25, Color.white, x0, 8, 80); Word(t.Goal.Code, 25, Color.white, x0 + TripLine + 80, 8, 80); float a = x0 + 40, len = TripLine; var line = Ui.Panel("Line", tripUi, new Color(1, 1, 1, 0.2f), false, 8); line.raycastTarget = false; Ui.Place(line.rectTransform, left, left, new Vector2(a, 8), new Vector2(len, 5)); tripFill = Ui.Panel("Done", tripUi, Hud.Mint, false, 8); tripFill.raycastTarget = false; Ui.Place(tripFill.rectTransform, left, left, new Vector2(a, 8), new Vector2(0, 5));
            var pl = Hud.Art(tripUi, ActIcons.Art("airplane"), Vector2.zero, 38); tripPlane = pl.rectTransform; Ui.Place(tripPlane, left, mid, new Vector2(a, 8), new Vector2(38, 38)); tripPlane.localRotation = Quaternion.Euler(0, 0, -45); tripNote = Word("", 18, Hud.Muted, x0 + 40 + len / 2, -22, len + 60);
            tripSkip = Hud.Pill(tripUi, "Skip", new Color(1, 1, 1, 0.2f), Color.white, 24, () => { if (aloft != null) skipping = true; }); Ui.Place((RectTransform)tripSkip.transform, new Vector2(1, 0.5f), left, new Vector2(12, 0), new Vector2(120, 58)); tripSkip.gameObject.SetActive(false);
            if (flyUi == null) return;
            var pin = Ui.Panel("Next", flyUi, Color.white, true); pin.type = Image.Type.Simple; pin.raycastTarget = false; Ui.Shadow(pin, 0.35f, 6); tripPin = pin.rectTransform; tripPin.SetAsFirstSibling(); Ui.Place(tripPin, Vector2.zero, mid, Vector2.zero, new Vector2(74, 74)); tripPinArt = Hud.Art(tripPin, ActIcons.Art("airplane-departure"), Vector2.zero, 50); tripFar = Ui.Label("Far", tripPin, "", 22, Color.white, true, TextAnchor.MiddleCenter); Ui.Place(tripFar.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0, -2), new Vector2(150, 30)); var edge = tripFar.gameObject.AddComponent<Outline>(); edge.effectColor = new Color(0, 0, 0, 0.7f);
        }

        void TripHudTick(float dt)
        {
            var t = trip; if (t == null || tripUi == null) return; tripHeart.fillAmount = 0.08f + 0.92f * t.Mood; tripHeart.color = t.Mood > 0.7f ? Shapes.Hex("#FF5C7A") : t.Mood > 0.35f ? Hud.Gold : Hud.Coral; float k; string note;
            if (t.Boarding) { k = 0; note = t.On + " of " + t.People + " aboard"; } else if (aloft != null) { k = 0.12f + 0.76f * aloft.T / aloft.Long; int left = Mathf.RoundToInt(Air_(t) * (1 - aloft.T / aloft.Long) / 5) * 5; note = !aloft.Built && aloft.T >= aloft.Long ? "Waiting for a slot to land" : left <= 5 ? "Starting down" : Hours(left) + " to go"; } else if (!t.Up) { k = 0.02f; note = "Taxi to the runway"; } else if (t.To != null && !t.R.B.Near) { k = 0.94f; note = "On the way down"; } else { k = 0.08f; note = t.To != null ? t.Goal.Name : "Climb through the ring"; if (t.To != null && flyer != null && t.From != null && t.From != t.To) k = Mathf.Clamp01(1 - Flat(t.To.Mid - flyer.Pos).magnitude / Mathf.Max(1, Flat(t.To.Mid - t.From.Mid).magnitude)); }
            if (tripNote.text != note) tripNote.text = note; float x = 152 + TripLine * k; tripPlane.anchoredPosition = new Vector2(x, 8); tripFill.rectTransform.sizeDelta = new Vector2(TripLine * k, 5); On(tripSkip.gameObject, aloft != null && Trouble == null && aloft.T < aloft.Long - 3 && !skipping); PinTick(t);
        }

        /// The picture that hangs over where to go next: the start of the runway, the ring, the runway you're landing on.
        void PinTick(MyTrip t)
        {
            if (tripPin == null) return; bool show = InPlane && flyer != null && aloft == null && inCabin == null && !(t.Up && flyer.OnGround); Vector3 at = default; string icon = "airplane-departure"; if (show) { if (!t.Up) { var s = t.From; if (s == null) show = false; else { at = s.A + s.Way(0) * 20 + Vector3.up * 4; if (Flat(at - flyer.Pos).magnitude < 60) show = false; } } else if (t.To == null) { at = t.Gate; icon = PortIcon(t.Goal); } else { at = t.To.Aim(t.End) + Vector3.up * 12; icon = "airplane-arrival"; } }
            On(tripPin.gameObject, show); if (show) PinAt(tripPin, tripPinArt, tripFar, at, icon);
        }

        void PinAt(RectTransform pin, Image art, Text far, Vector3 at, string icon)
        {
            var v = Rig.Cam.WorldToViewportPoint(at); float w = flyUi.rect.width, h = flyUi.rect.height; var p = new Vector2((v.x - 0.5f) * w, (v.y - 0.5f) * h); if (v.z < 0) p = -p * 9; bool off = v.z < 0 || Mathf.Abs(p.x) > w * 0.5f - 60 || p.y > h * 0.5f - 60 || p.y < -h * 0.5f + 60; if (off) { float k = PocketPet.Num.Max(Mathf.Abs(p.x) / (w * 0.5f - 70), Mathf.Abs(p.y) / (h * 0.5f - 150), 1); p /= k; }
            p.y = Mathf.Min(p.y, h * 0.5f - 210); pin.anchoredPosition = new Vector2(p.x + w / 2, p.y + h / 2); var pic = ActIcons.Art(icon); if (pic != null && art.sprite != pic) art.sprite = pic; float d = Flat(at - flyer.Pos).magnitude; string s = d > 950 ? (d / 1609).ToString("0.0") + " mi" : Mathf.RoundToInt(d * 1.0936f / 10) * 10 + " yd"; if (far.text != s) far.text = s;
        }

        // ---------- Three more buttons beside the lever ----------

        Image PicButton(string icon, Vector2 at, float size, Action tap)
        {
            var right = new Vector2(1, 0); Hud.RoundButton(flyUi, "camera", Hud.Glass, Color.white, size, tap, out var img); img.type = Image.Type.Simple; foreach (Transform c in img.transform) c.gameObject.SetActive(false); Hud.Art(img.transform, ActIcons.Art(icon), Vector2.zero, size * 0.56f); Ui.Place(img.rectTransform, right, right, at, new Vector2(size, size)); return img;
        }

        void FlyButtonsTick()
        {
            if (flyUi == null || flyer == null) return; if (autoBack == null) { autoBack = PicButton("robot", new Vector2(-180, 402), 100, () => AutoOn(!flyAuto)); walkBack = PicButton("busts-in-silhouette", new Vector2(-296, 288), 100, WalkCabin); ringBack = PicButton("bullseye", new Vector2(-296, 402), 100, () => { Save.airline.noRings = !Save.airline.noRings; if (Save.airline.noRings) DropRings(); else if (trip != null && trip.To != null) PutRings(trip.To, trip.End); Hud.Say(Save.airline.noRings ? "No rings. You know the way down." : "Rings on.", Hud.Mint, 2); }); runwayBack = PicButton("delivery-truck", new Vector2(-296, 402), 100, () => Through(ToTheRunway, () => flyAir.Ready)); }
            TalkMicTick(); bool crew = trip != null && trip.Crew, up = !flyer.OnGround; On(autoBack.gameObject, up && !crew && flySky.Big); var tint = flyAuto ? Hud.Mint : Hud.Glass; if (autoBack.color != tint) autoBack.color = tint; On(walkBack.gameObject, CanWalk && Trouble == null); On(ringBack.gameObject, up && aloft == null && trip != null && trip.To != null && (rings.Count > 0 || Save.airline.noRings)); On(runwayBack.gameObject, trip != null && !trip.Up && !up && flyer.V < 4 && trip.From != null && Flat(trip.From.A - flyer.Pos).magnitude > 60 && veil <= 0);
        }

        // ---------- Rings ----------

        static Mesh torus;
        static Mesh Torus()
        {
            if (torus != null) return torus; const int N = 40, M = 8; var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>(); for (int i = 0; i <= N; i++) for (int j = 0; j <= M; j++) { float a = i * Mathf.PI * 2 / N, b = j * Mathf.PI * 2 / M; var c = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0); var o = c * Mathf.Cos(b) + Vector3.forward * Mathf.Sin(b); v.Add(c + o * 0.028f); n.Add(o); }
            for (int i = 0; i < N; i++) for (int j = 0; j < M; j++) { int k = i * (M + 1) + j; t.AddRange(new[] { k, k + M + 1, k + 1, k + 1, k + M + 1, k + M + 2 }); } torus = new Mesh { name = "Sky ring" }; torus.SetVertices(v); torus.SetNormals(n); torus.SetTriangles(t, 0); torus.RecalculateBounds(); return torus;
        }
        Transform RingAt(Vector3 at, Vector3 way, float r, Color c)
        {
            var g = new GameObject("Sky ring"); g.transform.SetParent(transform, false); g.transform.SetPositionAndRotation(at, Quaternion.LookRotation(way)); g.transform.localScale = Vector3.one * r; g.AddComponent<MeshFilter>().sharedMesh = Torus(); var m = g.AddComponent<MeshRenderer>(); m.sharedMaterial = Shapes.Glow(c); m.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return g.transform;
        }

        Transform gate; void PutGate(Vector3 at, Vector3 way) { DropGate(); gate = RingAt(at, way, 62, new Color(0.35f, 1.5f, 1.0f)); }
        void DropGate() { if (gate != null) Destroy(gate.gameObject); gate = null; }
        void GateTick() { if (gate == null || flyer == null) return; var to = Flat(gate.position - flyer.Pos); if (to.sqrMagnitude > 100) gate.rotation = Quaternion.Slerp(gate.rotation, Quaternion.LookRotation(to), Time.deltaTime); gate.localScale = Vector3.one * (62 + 2 * Mathf.Sin(Time.time * 2.4f)); }

        readonly List<Transform> rings = new List<Transform>(); int ringGot;
        void DropRings() { foreach (var r in rings) if (r != null) Destroy(r.gameObject); rings.Clear(); }
        /// Down the glide path, a little smaller each time.
        void PutRings(Strip s, int end)
        {
            DropRings(); ringGot = 0; if (Save.airline != null && Save.airline.noRings || s == null) return; var d = s.Way(end); float glide = Mathf.Tan(s.Glide[end] * Mathf.Deg2Rad), wide = flySky.Big ? flySky.Air.S.Span : 6; foreach (float back in new[] { 1240f, 1000, 780, 580, 400, 240 }) { var at = s.Aim(end) - d * back + Vector3.up * back * glide; float floor = FlyFloor(new Vector3(at.x, 900, at.z)); at.y = Mathf.Max(at.y + (flySky.Big ? flySky.Air.S.Belly : 1), floor + wide + 8); rings.Add(RingAt(at, d, Mathf.Clamp(wide * 0.7f + back * 0.012f + 5, 13, 44), new Color(0.35f, 1.5f, 1.0f))); }
        }
        void RingsTick()
        {
            if (rings.Count == 0 || flyer == null) return; for (int i = rings.Count - 1; i >= 0; i--) { var r = rings[i]; if (r == null) { rings.RemoveAt(i); continue; } var o = r.InverseTransformPoint(flyer.Pos + Vector3.up * 2) * r.localScale.x; if (o.z < 0) continue; bool through = new Vector2(o.x, o.y).magnitude < r.localScale.x && o.z < 60; if (through) { ringGot++; Sfx("ui_pluck_001", 0.35f + ringGot * 0.05f); Haptics.Hit(0.15f); } rings.RemoveAt(i); Destroy(r.gameObject); }
        }

        // ---------- Above the clouds ----------

        Transform sky; readonly List<Transform> skyRows = new List<Transform>(); const float SkyLong = 2400;
        /// A white deck far below with heaps on it, in four stretches that follow one another round and round.
        void SkyOn(bool on, float high = 1600)
        {
            if (!on) { if (sky != null) { foreach (var f in sky.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null && f.sharedMesh.name == Kit.KitMesh) Destroy(f.sharedMesh); Destroy(sky.gameObject); } sky = null; skyRows.Clear(); return; } if (sky != null) return; sky = new GameObject("Over the clouds").transform; sky.SetParent(transform, false); var at = new Vector3(0, high, -15000);
            var k = new Kit(); var white = Shapes.Mat(Shapes.Hex("#F6F8FB"), 0.05f); var shade = Shapes.Mat(Shapes.Hex("#E1E7EF"), 0.05f); float deck = -250; var rnd = new System.Random(UnityEngine.Random.Range(0, 999)); float R() => (float)rnd.NextDouble();
            k.Ground(shade, new Rect(-0.5f, -2600, SkyLong + 1, 5200), deck, 0.01f);
            for (int i = 0; i < 150; i++) { float z = -2500 + R() * 5000, r = (30 + R() * 130) * (1 + Mathf.Abs(z) / 3200), x = R() * SkyLong; k.Dome(i % 3 == 0 ? shade : white, new Vector3(x, deck - r * 0.16f, z), r, r * (0.3f + R() * 0.34f), 12, 4); if (R() < 0.45f) k.Dome(white, new Vector3(x + r * 0.7f, deck - r * 0.12f, z + r * 0.4f), r * 0.66f, r * 0.34f, 10, 3); }
            // Towers of it here and there, off to the sides, and wisps at your own height.
            for (int i = 0; i < 5; i++) { float x = R() * SkyLong, z = (R() < 0.5f ? -1 : 1) * (560 + R() * 1300); for (int j = 0; j < 5; j++) { float r = 150 - j * 22; k.Dome(j % 2 == 0 ? white : shade, new Vector3(x + (R() - 0.5f) * 90, deck + j * 58 - 20, z + (R() - 0.5f) * 90), r, r * 0.75f, 12, 5); } }
            var row = new GameObject("Stretch").transform; row.SetParent(sky, false); k.Build(row, "Clouds", false); for (int i = 0; i < 4; i++) { var r = i == 0 ? row : Instantiate(row.gameObject, sky).transform; r.position = at + Vector3.right * ((i - 1.5f) * SkyLong - SkyLong / 2); skyRows.Add(r); }
        }
        void SkyScroll(float by) { foreach (var r in skyRows) { var p = r.position; p.x -= by; if (p.x < -2 * SkyLong - SkyLong * 0.5f) p.x += SkyLong * 4; r.position = p; } }

        // ---------- The people in the seats ----------

        class Sitter { public AirCabin.Spot At; public Avatar Who; public int Look; public string Guest; public bool Met, Hidden; }
        readonly List<Sitter> sitters = new List<Sitter>(); readonly List<Avatar> standing = new List<Avatar>(); AirCabin sittersIn; float seatDue; int sitUp; const int MostSitters = 10;

        void DropSeats() { foreach (var s in sitters) if (s.Who != null) Destroy(s.Who.gameObject); foreach (var a in standing) if (a != null) Destroy(a.gameObject); sitters.Clear(); standing.Clear(); sitUp = 0; sittersIn = null; }

        /// Who sits where on this leg.
        void FolkSeats()
        {
            DropSeats(); var t = trip; var c = inCabin != null ? inCabin.C : flightCabin; if (t == null || c == null) return; sittersIn = c; var seats = c.Spots.FindAll(s => s.Kind == "seat" || s.Kind == "bed"); if (seats.Count == 0) return; var rng = new System.Random(t.Seed * 31 + (t.Back ? 7 : 0)); for (int i = seats.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (seats[i], seats[j]) = (seats[j], seats[i]); }
            int all = Airline.Seats(t.St.S), n = Mathf.Clamp(Mathf.RoundToInt(seats.Count * (t.Boarding ? t.On : t.People) / (float)Mathf.Max(1, all)), t.People > 0 && !t.Boarding ? 1 : 0, seats.Count); if (t.Crew && n >= seats.Count) n = seats.Count - 1; for (int i = 0; i < n; i++) sitters.Add(new Sitter { At = seats[i], Look = rng.Next(1, 9000), Guest = (i == 0 || t.T.who == "team" && i < 14) && !string.IsNullOrEmpty(t.T.who) ? t.T.who : null });
        }

        Avatar SomeBody(Transform on, int look, string model = null) { var b = Avatar.Bodies[look % Avatar.Bodies.Length].model; return Avatar.Spawn(on, model ?? b, 1 + look % 5, look / 2 % 6, 100 + look / 3 % 8, 1 + look / 5 % 5, "Passenger"); }

        /// Only the ones near you are really there.
        void SeatsTick()
        {
            var t = trip; var c = inCabin != null ? inCabin.C : flightCabin; if (t == null || c == null || c.T == null) return; if (t.Boarding && sitters.Count < Mathf.RoundToInt(c.Spots.FindAll(s => s.Kind == "seat" || s.Kind == "bed").Count * t.On / (float)Mathf.Max(1, Airline.Seats(t.St.S))) || sittersIn != c) FolkSeats();
            if (Time.unscaledTime < seatDue) return; seatDue = Time.unscaledTime + 0.09f; bool see = c.T.gameObject.activeInHierarchy; var me = inCabin != null ? inCabin.Seat != null ? inCabin.Seat.At : inCabin.Pit ? new Vector3(0, c.Start.y, c.Start.z) : inCabin.Me : c.Start; Sitter best = null, last = null; float low = 13, far = 0;
            foreach (var s in sitters) { float d = (s.At.At - me).magnitude + (Mathf.Abs(s.At.At.y - me.y) > 1.6f ? 30 : 0); if (s.Who != null) { if (!see || d > 16) { Destroy(s.Who.gameObject); s.Who = null; sitUp--; } else if (d > far) { far = d; last = s; } } else if (see && !s.Hidden && d < low && (inCabin == null || inCabin.Seat != s.At)) { low = d; best = s; } }
            if (best == null) return; if (sitUp >= MostSitters) { if (last != null && far > low + 3) { Destroy(last.Who.gameObject); last.Who = null; sitUp--; } return; }
            var who = best.Guest != null ? Airline.Who(best.Guest, t.T.seen) : (null, null, best.Look); var a = best.Who = SomeBody(c.T, who.Item3 + best.Look % 7 * (best.Guest != null ? 0 : 1), who.Item2); sitUp++; SitDown(a, best.At, best.Look);
        }

        static void SitDown(Avatar a, AirCabin.Spot at, int look) { var l = SeatLook(at); a.transform.localPosition = at.At + Vector3.up * (0.45f + Sim.SitLift) + l * 0.05f; a.transform.localRotation = Quaternion.LookRotation(l) * Quaternion.Euler(0, look % 9 - 4, 0); a.Freeze("sitdown"); }

        Sitter SitterAt(AirCabin.Spot s) { if (trip == null) return null; foreach (var x in sitters) if (x.At == s && !x.Hidden) return x; return null; }

        static readonly string[] SeatTalk =
        {
            "\"Are you the captain? Who's flying?\"", "\"My first time up. Is that noise normal?\"", "\"I built a wing like that once. Out of balsa.\"", "\"She's asleep. Please don't wake her.\"", "\"Can you see my house from up front?\"", "\"I'm getting married tomorrow. Or I'm not. I've got till we land.\"", "\"I fly this every week. You're the first one who came to say hello.\"", "\"Do you ever get bored of it? No. I wouldn't either.\"",
            "\"My father flew mail over these mountains.\"", "\"Is it true you all eat different dinners?\"", "\"I've had the window for two hours and I haven't read a page.\"", "\"It's a job interview. Tell me I look awake.\"", "\"Forty years I've been scared of this. Turns out it's nice.\"", "\"My ears popped. Is that you?\"", "\"I brought a cake. It's under the seat. Don't bank too hard.\"", "\"We're surprising her. She thinks I'm in Ohio.\"", "\"You've got a nice voice on the speaker.\"", "\"I was going to complain about something, but I forgot what.\"",
        };
        void TalkTo(Sitter s)
        {
            Haptics.Hit(0.1f); if (s.Who != null) s.Who.transform.localRotation *= Quaternion.Euler(0, UnityEngine.Random.Range(-10, 10), 0); if (s.Guest != null) { var g = Airline.Who(s.Guest, trip.T.seen); Hud.Say(g.name + ": " + (SpecialSays(s.Guest) ?? Pick("\"Captain! I didn't know it was you today.\"", "\"I asked for this seat. I always ask for this seat.\"", "\"Long story. I'll tell you when I get home.\"")), Hud.Gold, 4); } else Hud.Say(SeatTalk[(s.Look + trip.Said++ * 5) % SeatTalk.Length], Hud.Mint, 3.6f);
            if (!s.Met) { s.Met = true; trip.Mood = Mathf.Min(1, trip.Mood + 0.05f); trip.T.rate += 0.03f; Save.needs[(int)Need.Social] = Mathf.Min(100, Save.needs[(int)Need.Social] + 5); }
        }
    }
}
