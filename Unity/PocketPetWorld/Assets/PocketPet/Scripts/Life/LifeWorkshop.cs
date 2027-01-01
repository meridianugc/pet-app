using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// The work hall: your plane stands in the middle of it and you go round her. Tap a part and she tells you what could be
    /// bolted on and how worn it is; a crew does it while you watch, or you pick up the wrench. Whatever changes is on her at
    /// once, outside and in, and stays on her everywhere else.
    public partial class Life
    {
        class WorksSpot { public string Key, Icon; public int Part = -1; public Vector3 At; public float Yaw, Pitch = 12, Dist; public int View; public RectTransform R; public Image Back, Ring; }
        class WorksVisit
        {
            public Stood St; public OwnedPlane P; public Transform Root; public Skylark Ship; public AirCabin Cabin; public float Yaw = 142, Pitch = 13, Dist, YawTo = 142, PitchTo = 13, DistTo, Far0, Aisle, LookYaw, LookPitch, Spin, Flap; public Vector3 Look, LookTo; public int View; public bool Drag, Busy, Over, Brake;
            public readonly List<WorksSpot> Spots = new List<WorksSpot>(); public WorksSpot At; public readonly List<Avatar> Crew = new List<Avatar>(); public readonly List<Vector3> CrewTo = new List<Vector3>(); public Vector3 Face; public float Far, Near, Fov, Fog0, Fog1; public AudioSource Hum;
        }
        WorksVisit works; bool InWorks => works != null; const float WorksUp = 1500;

        static bool CanFreight(AirSpec s) => !s.Hauler && s.Stock.seats >= 8 && s.Id is not ("cj4" or "lear" or "g650" or "kingair" or "pc12" or "lear45" or "cl650" or "f8x" or "conc");

        /// Why she can't go in, or null.
        string WorksNo(OwnedPlane p) => AirAway(p) ? "She's out on a trip" : flight != null && flight.Own == p || inCabin != null && inCabin.St.Own == p && InPlane ? "You're flying her" : p.land != "" ? "Bring her home first" : null;

        void WorksEnter(OwnedPlane p)
        {
            string no = p == null ? "Pick a plane first" : WorksNo(p); if (no != null) { Toast(no, true); return; } if (works != null || InPlane) return; Hud.CloseModal(); if (inCabin != null) OffPlane(); PlanStood(); var st = stood.Find(s => s.Own == p); if (st == null) return; bool done = false; Through(() => { StartCoroutine(WorksOpen(st, () => done = true)); }, () => done);
        }

        IEnumerator WorksOpen(Stood st, Action ready)
        {
            var w = works = new WorksVisit { St = st, P = st.Own }; var cam = Rig.Cam; w.Far = cam.farClipPlane; w.Near = cam.nearClipPlane; w.Fov = cam.fieldOfView; w.Fog0 = RenderSettings.fogStartDistance; w.Fog1 = RenderSettings.fogEndDistance; You.ResetAll(); garageRide = true; You.gameObject.SetActive(false); Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Hud.SetFight(true); Hud.Stick.Unlock();
            w.Root = new GameObject("Work hall").transform; w.Root.SetParent(transform, false); w.Root.position = new Vector3(You.transform.position.x, WorksUp, You.transform.position.z); var s = st.Own.Spec; w.Look = w.LookTo = Middle(s); w.Dist = w.DistTo = w.Far0 = WorksFar(s); yield return null; AirYard.WorkHall(w.Root, s, st.Own.fin); yield return null; yield return WorksShip(w); if (works != w) yield break;
            for (int i = 0; i < 3; i++) { var a = Avatar.Spawn(w.Root, i == 1 ? "Worker_Female" : "Worker_Male", 1 + i * 2, i, 107, 1, "Mechanic"); w.Crew.Add(a); w.CrewTo.Add(Vector3.zero); } WorksCrew(w, null, true);
            w.Hum = gameObject.AddComponent<AudioSource>(); w.Hum.clip = AirSounds.Clip("under_hangar"); w.Hum.loop = true; w.Hum.volume = 0.3f; if (w.Hum.clip != null) w.Hum.Play(); WorksSpots(w); WorksHud(true); ready?.Invoke(); if (!Save.planesSeen.Contains("works")) { Save.planesSeen.Add("works"); Hud.Say("Drag to walk round her. Tap a part to see what could go on it.", Hud.Mint, 6); }
        }

        static Vector3 Middle(AirSpec s) => new Vector3(0, s.Belly + s.Tall * 0.45f, s.Z(s.Length * 0.46f)); static float WorksFar(AirSpec s) => PocketPet.Num.Min(Mathf.Max(s.Length, s.Span * 2) * 0.72f, Mathf.Max(s.Span + 8, 15) * 1.25f, 48);

        /// All of her, a piece at a time, and only then the old one away.
        IEnumerator WorksShip(WorksVisit w)
        {
            var s = w.P.Spec; w.St.S = s; var ship = Skylark.Build(w.Root, w.Root.position, 0, s, w.P.Paint); ship.enabled = false; ship.gameObject.SetActive(false); yield return null; if (works != w) { FreePlane(ship.transform); yield break; } ship.SetMap(TownPicture()); ship.Close(true); yield return null; if (works != w) { FreePlane(ship.transform); yield break; } var cabin = ship.Air.Cabin(ship.transform); yield return null; if (works != w) { FreePlane(ship.transform); yield break; }
            var old = w.Ship; w.Ship = ship; w.Cabin = cabin; if (old != null) FreePlane(old.transform); ship.gameObject.SetActive(true); WorksShow(w);
        }

        void WorksShow(WorksVisit w) { if (w.Ship == null) return; w.Ship.Close(w.View == 2); if (w.Cabin != null && w.Cabin.T != null) On(w.Cabin.T.gameObject, w.View == 1); }

        void WorksSpots(WorksVisit w)
        {
            foreach (var x in w.Spots) if (x.R != null) Destroy(x.R.gameObject); w.Spots.Clear(); var s = w.P.Spec; var edge = w.Ship.Air.Edges(); float u = Mathf.Clamp(s.U, 0.4f, 1.6f); void Add(string key, string icon, int part, Vector3 at, float yaw, float pitch, float dist, int view = 0) => w.Spots.Add(new WorksSpot { Key = key, Icon = icon, Part = part, At = at, Yaw = yaw, Pitch = pitch, Dist = dist, View = view });
            bool nose = s.Power == AirSpec.Drive.Nose; var eng = nose ? new Vector3(0, s.Belly + s.Tall * 0.4f, s.NoseD - 0.4f) : new Vector3(s.EngineX, s.EngineY, s.EngineX > 0 && !s.Delta ? edge[10].z : s.EngineFront(s.EngineX)); Add("Engines", "gear", AirFit.Engines, eng, nose ? 158 : 200, 6, Mathf.Max(4.2f, s.EngineR * 6.5f + 2.5f)); Add("Wheels", "automobile", AirFit.Wheels, new Vector3(-s.GearX, 0.7f * u, 0), 122, 4, 3.4f + 2.6f * u);
            Add("Wingtips", "airplane", -1, edge[6] + Vector3.up * 0.2f, 214, 10, 4.5f + s.Span * 0.32f); Add("Body", "hammer", AirFit.Body, new Vector3(-s.Half, s.Belly + s.Tall * 0.55f, s.Z(s.Length * 0.68f)), 68, 8, 6 + s.Half * 3.4f); Add("Cockpit", "desktop-computer", AirFit.Deck, new Vector3(0, w.Ship.Eyes.y + 0.3f, w.Ship.Eyes.z + 0.6f), 160, 8, 7, 2);
            if (!s.SitOnly) Add("Cabin", "chair", AirFit.Cabin, new Vector3(-s.Half, s.Mid + s.WinTop, s.Z(s.Length * 0.40f)), 90, 6, 8, 1); else if (s.Fit != null && s.Fit.worn[AirFit.Cabin] > 0.02f) Add("Cabin", "chair", AirFit.Cabin, new Vector3(-s.Half * 0.5f, w.Ship.Eyes.y, w.Ship.Eyes.z - 1.2f), 120, 14, 4.4f);
            if (CanFreight(s)) Add("Freight", "package", -1, new Vector3(-s.Half, s.Belly + s.Tall * 0.62f, s.Z(s.BigDoor > 0 ? s.BigDoor : Mathf.Lerp(s.WindowsFrom, s.WingD, 0.42f))), 78, 7, 7 + s.Half * 2.6f); Add("Paint", "artist-palette", -1, new Vector3(0, s.FinTop - 0.8f * u, s.Z(s.FinD + (s.Length - s.FinD) * 0.5f)), 62, 10, w.Far0 * 0.95f);
        }

        // ---------- The crew ----------

        /// Off to the part, or back to their bench.
        void WorksCrew(WorksVisit w, WorksSpot at, bool now = false)
        {
            var s = w.P.Spec; for (int i = 0; i < w.Crew.Count; i++)
            {
                Vector3 to; if (at == null || at.View != 0) to = new Vector3(-Mathf.Max(s.Span * 0.55f, s.Half + 3) - i * 1.1f, 0, s.NoseD * 0.55f - i * 1.7f); else { var side = Quaternion.Euler(0, (i - 1) * 62 + (at.At.x < -0.2f ? -90 : at.At.x > 0.2f ? 90 : 0), 0) * Vector3.forward; to = new Vector3(at.At.x, 0, at.At.z) + side * (1.5f + (at.Key == "Engines" ? s.EngineR : at.Key == "Body" ? 0.4f : 0.2f)); if (Mathf.Abs(to.x) < s.Half + 0.5f && s.Belly < 1.9f && to.z < s.NoseD && to.z > s.Z(s.Length)) to.x = Mathf.Sign(at.At.x == 0 ? i - 0.5f : at.At.x) * (s.Half + 0.8f); }
                w.CrewTo[i] = to; if (now) { w.Crew[i].transform.localPosition = to; w.Crew[i].transform.localRotation = Quaternion.Euler(0, 90 + i * 30, 0); w.Crew[i].Play("idle", false, true); HandsOf(w.Crew[i]).Set(i == 0 ? PocketPet.Gesture.Kind.Clipboard : i == 1 ? PocketPet.Gesture.Kind.Wipe : PocketPet.Gesture.Kind.Arms); }
            }
            w.Face = at != null ? at.At : Vector3.zero;
        }

        void WorksCrewTick(WorksVisit w, float dt)
        {
            for (int i = 0; i < w.Crew.Count; i++) { var a = w.Crew[i]; if (a == null) continue; var t = a.transform; var to = w.CrewTo[i] - t.localPosition; to.y = 0; bool go = to.magnitude > 0.12f; if (go) { t.localPosition += to.normalized * Mathf.Min(to.magnitude, dt * (w.Busy ? 5.2f : 1.7f)); t.localRotation = Quaternion.Slerp(t.localRotation, Quaternion.LookRotation(to), dt * 9); a.Play(w.Busy ? "run" : "walk", false, false); HandsOf(a).Set(PocketPet.Gesture.Kind.None); continue; } var f = w.Face - t.localPosition; f.y = 0; if (w.Busy && f.sqrMagnitude > 0.05f) t.localRotation = Quaternion.Slerp(t.localRotation, Quaternion.LookRotation(f), dt * 8); a.Play("idle", false, false); HandsOf(a).Set(w.Busy ? i == 2 ? PocketPet.Gesture.Kind.Point : PocketPet.Gesture.Kind.Repair : i == 0 ? PocketPet.Gesture.Kind.Clipboard : i == 1 ? PocketPet.Gesture.Kind.Wipe : PocketPet.Gesture.Kind.Arms); }
        }

        // ---------- Every frame ----------

        void WorksTick()
        {
            var w = works; if (w == null) return; float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f); Hud.SetFight(true); if (Rig.Mode != CameraRig.View.Scope) Rig.Mode = CameraRig.View.Scope; var cam = Rig.Cam; float k = 1 - Mathf.Exp(-dt * 4.2f); w.Yaw = Mathf.LerpAngle(w.Yaw, w.YawTo, k); w.Pitch = Mathf.Lerp(w.Pitch, w.PitchTo, k); w.Dist = Mathf.Lerp(w.Dist, w.DistTo, k); w.Look = Vector3.Lerp(w.Look, w.LookTo, k); var root = w.Root.position; if (w.Ship == null) { cam.transform.SetPositionAndRotation(root + new Vector3(0, 3, 6), Quaternion.identity); return; } var s = w.P.Spec;
            if (w.View == 0)
            {
                var turn = Quaternion.Euler(w.Pitch, w.Yaw, 0); var at = w.Look - turn * Vector3.forward * w.Dist; float hx = Mathf.Max(s.Span + 8, 15) - 1.3f, high = Mathf.Max(8.5f, s.FinTop + 4.5f) - 1.7f; at = new Vector3(Mathf.Clamp(at.x, -hx, hx), Mathf.Clamp(at.y, 0.55f, high), Mathf.Clamp(at.z, s.Z(s.Length) - 8.6f, s.NoseD + 11.4f)); cam.transform.SetPositionAndRotation(root + at, Quaternion.LookRotation(w.Look - at)); cam.fieldOfView = 50;
            }
            else if (w.View == 2) { cam.transform.SetPositionAndRotation(root + w.Ship.Eyes, Quaternion.Euler(12 + w.LookPitch, w.LookYaw, 0)); cam.fieldOfView = 64; w.Ship.Air.CockpitTick(dt, Mathf.Sin(Time.time * 0.7f) * 0.2f, 0, 0.1f, 0, Mathf.Sin(Time.time * 0.5f) * 3, Mathf.Sin(Time.time * 0.4f) * 8, 0, 0, 0.05f); }
            else if (w.Cabin != null)
            {
                // Down the aisle and back at a stroll, looking wherever you drag.
                var c = w.Cabin; float lo = 1e9f, hi = -1e9f; foreach (var q in c.Strips) if (Mathf.Abs(q.Y((q.Z0 + q.Z1) / 2) - c.Start.y) < 0.4f) { lo = Mathf.Min(lo, q.Z0); hi = Mathf.Max(hi, q.Z1); } if (!w.Drag && Hud.Dial == null) w.Aisle += dt * 0.05f; float t = Mathf.PingPong(w.Aisle, 1); var foot = OnTheAisle(c, new Vector3(c.Start.x * 0.2f, c.Start.y, Mathf.Lerp(hi - 1, lo + 1, t))); float face = Mathf.Repeat(w.Aisle, 2) < 1 ? 180 : 0; w.Spin = Mathf.MoveTowardsAngle(w.Spin, face, dt * 90); cam.transform.SetPositionAndRotation(root + foot + Vector3.up * c.Tall, Quaternion.Euler(4 + w.LookPitch, w.Spin + w.LookYaw, 0)); cam.fieldOfView = 64; c.Tick(dt, foot);
            }
            cam.nearClipPlane = w.View == 0 ? 0.15f : 0.05f; cam.farClipPlane = 260; RenderSettings.fogStartDistance = 400; RenderSettings.fogEndDistance = 900; Rig.Focus = cam.transform.position; w.Flap = Mathf.MoveTowards(w.Flap, w.Brake ? 1 : 0, dt * 0.7f); w.Ship.Air.Tick(dt, w.Flap * 30, 0, 0, 0, w.Brake ? 0.3f : 0.02f, w.Brake ? 30 : 0, 0, true, w.Brake); WorksCrewTick(w, dt); WorksHudTick(w);
        }

        /// The hall has its own light: the lamps up there, whatever the hour is outside. The sun stands in for them.
        void WorksLight()
        {
            bool dim = works.View == 1 && works.P.fit.Has(AirFit.Mood); RenderSettings.ambientSkyColor = new Color(0.80f, 0.83f, 0.88f) * (dim ? 0.8f : 1); RenderSettings.ambientEquatorColor = new Color(0.66f, 0.68f, 0.70f) * (dim ? 0.8f : 1); RenderSettings.ambientGroundColor = new Color(0.50f, 0.50f, 0.50f) * (dim ? 0.8f : 1);
            if (Lighting.Sun != null) { Lighting.Sun.transform.rotation = Quaternion.Euler(66, 24, 0); Lighting.Sun.color = new Color(1, 0.98f, 0.94f); Lighting.Sun.intensity = works.View == 1 ? 0.35f : 0.95f; } if (Lighting.Grade != null) Lighting.Grade.postExposure.value = 0.1f;
        }

        // ---------- What's drawn over it ----------

        RectTransform worksUi, worksBack; Text worksName; Image worksOut;
        void WorksHud(bool on)
        {
            if (worksUi != null) Destroy(worksUi.gameObject); if (worksBack != null) Destroy(worksBack.gameObject); worksUi = worksBack = null; if (!on) return; var w = works; var zero = Vector2.zero; var mid = new Vector2(0.5f, 0.5f); var right = new Vector2(1, 0); worksBack = Ui.Rect("Round her", Hud.Safe); Ui.Stretch(worksBack); worksBack.SetAsFirstSibling(); var touch = AirSheet.Make("Touch", worksBack, x => { var r = ((RectTransform)x.transform).rect; var c = new Color(0, 0, 0, 0); x.Quad(zero, new Vector2(0, r.height), new Vector2(r.width, r.height), new Vector2(r.width, 0), c, c, c, c); }, true); var grab = touch.gameObject.AddComponent<AirGrab>(); Vector2 last = zero;
            grab.Down = v => { last = v; w.Drag = true; }; grab.Move = v => { var d = v - last; last = v; if (w.View == 0) { w.YawTo += d.x * 0.22f; w.PitchTo = Mathf.Clamp(w.PitchTo - d.y * 0.14f, -12, 58); } else { w.LookYaw += d.x * 0.12f; w.LookPitch = Mathf.Clamp(w.LookPitch - d.y * 0.1f, -50, 60); } }; grab.Up = _ => w.Drag = false;
            worksUi = Ui.Rect("Work hall", Hud.Safe); Ui.Stretch(worksUi); worksUi.SetSiblingIndex(1); Ui.OwnSheet(worksUi); var plate = Ui.Panel("Plane", worksUi, Hud.Glass, false, 1.4f); plate.raycastTarget = false; Ui.Place(plate.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -26), new Vector2(620, 62)); worksName = Ui.Label("Name", plate.transform, "", 28, Color.white, true, TextAnchor.MiddleCenter); Ui.Stretch(worksName.rectTransform);
            foreach (var x in w.Spots)
            {
                var spot = x; Hud.RoundButton(worksUi, "camera", Color.white, Color.white, 86, () => WorksTap(spot), out var img); img.type = Image.Type.Simple; foreach (Transform c in img.transform) c.gameObject.SetActive(false); Hud.Art(img.transform, ActIcons.Art(x.Icon), zero, 50); x.Back = img; x.R = img.rectTransform; Ui.Place(x.R, zero, mid, zero, Vector2.one * 86); var ring = Ui.Rect("Wear", x.R).gameObject.AddComponent<Image>(); ring.sprite = Icons.Ring(0.09f); ring.raycastTarget = false; ring.type = Image.Type.Filled; ring.fillMethod = Image.FillMethod.Radial360; ring.fillOrigin = 2; Ui.Place(ring.rectTransform, mid, mid, zero, Vector2.one * 100); x.Ring = ring;
            }
            Hud.RoundButton(worksUi, "door", Hud.Mint, Hud.Ink, 116, () => { if (w.Busy || Hud.Dial != null) return; if (w.View != 0 || w.At != null) WorksBack(); else WorksLeave(); }, out worksOut); worksOut.type = Image.Type.Simple; Ui.Place(worksOut.rectTransform, right, right, new Vector2(-40, 40), new Vector2(116, 116));
        }

        void WorksHudTick(WorksVisit w)
        {
            if (worksUi == null) return; float wide = worksUi.rect.width, high = worksUi.rect.height; bool show = !w.Busy && w.View == 0 && w.At == null && Hud.Dial == null; var fit = w.P.fit; string name = w.P.Spec.Name + "  " + w.P.tail + "  $" + Funds.ToString("N0"); if (worksName.text != name) worksName.text = name; On(worksOut.gameObject, !w.Busy && Hud.Dial == null);
            var cam = Rig.Cam; for (int i = 0; i < w.Spots.Count; i++)
            {
                var x = w.Spots[i]; if (x.R == null) continue; var v = cam.WorldToViewportPoint(w.Root.position + x.At); bool on = show && v.z > 0.3f && v.x > 0.03f && v.x < 0.97f && v.y > 0.05f && v.y < 0.93f; On(x.R.gameObject, on); if (!on) continue; var p = new Vector2(v.x * wide, v.y * high); for (int tries = 0; tries < 4; tries++) for (int j = 0; j < i; j++) { var o = w.Spots[j].R; if (o == null || !o.gameObject.activeSelf) continue; var d = p - o.anchoredPosition; if (d.magnitude < 104) p = o.anchoredPosition + (d.sqrMagnitude < 1 ? Vector2.up : d.normalized) * 104; } x.R.anchoredPosition = p;
                float worn = x.Part >= 0 ? fit.worn[x.Part] : 0; bool lamp = x.Part >= 0 && fit.light == x.Part; x.Ring.fillAmount = x.Part < 0 ? 0 : 1 - worn; x.Ring.color = worn > 0.75f ? Hud.Coral : worn > 0.45f ? Hud.Gold : Hud.Mint; x.R.localScale = Vector3.one * (lamp || worn > 0.75f ? 1 + 0.08f * Mathf.Sin(Time.unscaledTime * 6) : 1); x.Back.color = lamp ? Hud.Gold : Color.white;
            }
        }

        // ---------- A part of her ----------

        void WorksTap(WorksSpot x)
        {
            var w = works; if (w == null || w.Busy) return; w.At = x; w.LookYaw = w.LookPitch = 0; if (x.View != 0) { WorksLook(x.View); WorksDial(x); return; } w.LookTo = x.At; w.YawTo = w.Yaw + Mathf.DeltaAngle(w.Yaw, x.Yaw); w.PitchTo = x.Pitch; w.DistTo = x.Dist; WorksDial(x);
        }

        void WorksLook(int view) { var w = works; if (w == null || w.View == view) return; w.View = view; w.Aisle = 0; w.Spin = 180; WorksShow(w); }

        /// A step back, to all of her.
        void WorksBack() { var w = works; if (w == null) return; w.At = null; WorksLook(0); w.Brake = false; var s = w.P.Spec; w.LookTo = Middle(s); w.DistTo = w.Far0; w.PitchTo = 13; }

        void WorksDial(WorksSpot x)
        {
            var w = works; if (w == null) return; var p = w.P; var fit = p.fit; var s = p.Spec; int price = s.Stock.price; var items = new List<RadialDial.Item>(); bool prop = s.Props || s.Power == AirSpec.Drive.Nose; string about = null;
            void Buy(string label, string sub, string icon, int cost, bool now, Action<AirFit> put, string say) => items.Add(new RadialDial.Item { Label = label, Sub = now ? "On her already." : Funds < cost ? "You're $" + (cost - Funds).ToString("N0") + " short. " + sub : sub, Icon = icon, Tag = now ? "" : "$" + cost.ToString("N0"), Current = now, Enabled = !now && Funds >= cost, Pick = () => WorksDo(x, label, cost, put, say) });
            void Mends(int part)
            {
                float worn = fit.worn[part]; int full = fit.MendCost(price, part, false), own = fit.MendCost(price, part, true); string how = Mathf.RoundToInt(worn * 100) + "% worn. "; about = worn < 0.03f ? "Good as new." : how + (part == AirFit.Cabin ? worn > 0.6f ? "Passengers have started taking pictures." : "Crumbs, scuffs, one mystery stain." : worn > 0.9f ? "She's not leaving the ground like this for long." : worn > 0.6f ? "Late flights and amber lights live here." : "Fine for now."); if (worn < 0.03f && fit.light != part) return; if (fit.light == part) about = "This is what lit the amber light. " + about;
                items.Add(new RadialDial.Item { Label = part == AirFit.Cabin ? "Clean her out" : "Put it right", Sub = how + "The crew does it while you watch.", Icon = "mechanic", Tag = "$" + full.ToString("N0"), Enabled = Funds >= full, Pick = () => WorksDo(x, "Repairs", full, f => f.Mend(part), Pick("Good as new.", "Signed off, stamped, done.")) }); items.Add(new RadialDial.Item { Label = "Do it yourself", Sub = "Only the parts. The rest is your two hands.", Icon = part == AirFit.Cabin ? "sponge" : "wrench", Tag = "$" + own.ToString("N0"), Enabled = Funds >= own, Pick = () => WorksHands(x, part, own) });
            }
            switch (x.Key)
            {
                case "Engines": Mends(AirFit.Engines); Buy(prop ? "One more blade" : "Bigger fans", "11% more push, 8% less fuel." + (prop ? "" : " The fans grow, and so do the cowls."), "gear", AirFit.FanCost(price, 1), fit.fans == 1, f => f.fans = 1, "Bigger, and quieter. The neighbors won't mind."); Buy(prop ? "Curved blades" : "Newest engines", "24% more push, 17% less fuel, and " + (prop ? "two more blades on every prop." : "saw-tooth edges on the back."), "airplane-departure", AirFit.FanCost(price, 2), fit.fans == 2, f => f.fans = 2, "Listen to that. No, listen. You can't hear them."); break;
                case "Wheels": Mends(AirFit.Wheels); Buy("Carbon brakes", "She stops in a fifth less runway. Gold discs, if anybody kneels down to look.", "automobile", AirFit.StopCost(price, 1), fit.stops == 1, f => f.stops = 1, "Go easy on the first stop. Everybody's coffee moves."); Buy(prop ? "Carbon and reverse" : "Brakes and reversers", prop ? "The props push backward too. Half as much runway again." : "The engines open up and blow forward. Stops half again as hard.", "left-arrow", AirFit.StopCost(price, 2), fit.stops == 2, f => f.stops = 2, "Hold on to something the first time you pull that lever."); break;
                case "Wingtips": Buy("Winglets", "Turned-up tips. 5% less fuel, and she glides longer.", "airplane", AirFit.TipCost(price, 1), fit.tips == 1, f => f.tips = 1, "Now she looks fast standing still."); Buy("Split tips", "One blade up, one down. 9% less fuel and more reach.", "airplane-departure", AirFit.TipCost(price, 2), fit.tips == 2, f => f.tips = 2, "Somebody with a very good computer drew those."); break;
                case "Body": Mends(AirFit.Body); if (items.Count == 0) items.Add(new RadialDial.Item { Label = "Colors", Sub = "Nothing to fix. You could always paint her.", Icon = "artist-palette", Pick = () => PaintDial(w.St) }); break;
                case "Cockpit": Mends(AirFit.Deck); Buy("Glass screens", "Wide, sharp, edge to edge. Everything where you're already looking.", "television", AirFit.DeckCost(price, 1), fit.deck == 1, f => f.deck = 1, "The old dials are going on somebody's wall."); Buy("Lands herself", "Glass, and an autopilot that puts her on the runway. Fog, night, doesn't matter.", "robot", AirFit.DeckCost(price, 2), fit.deck == 2, f => f.deck = 2, "Turn the autopilot on near a runway, and take your hands away."); Buy("Runway on the glass", "All of that, and the runway drawn in light on a pane in front of you, right through the fog.", "eyes", AirFit.DeckCost(price, 3), fit.deck == 3, f => f.deck = 3, "Look through it, not at it."); break;
                case "Cabin": Mends(AirFit.Cabin); if (s.SitOnly || fit.Freight) { if (fit.Freight) about += " Boxes don't complain, though."; break; } if (!Airline.Small(s)) items.Add(new RadialDial.Item { Label = "Seats", Sub = "Pack them in, or give them room and charge for it.", Icon = "chair", Pick = () => WorksSeats(x) }); foreach (var (bit, label, sub, icon, say) in new[] { (AirFit.Mood, "Mood lights", "Violet for boarding, sunrise for landing.", "light-bulb", "It feels like a different airplane."), (AirFit.Screens, "Screens", "One in the back of every seat. The longer the flight, the more they love you.", "television", "Nobody's going to look out of the window again."), (AirFit.Wifi, "Wifi", "A dome on her back and bars on their phones.", "mobile-phone", "There's a new dome on the roof. It's already being complained about."), (AirFit.Bar, "A bar", "Bottles, glasses, somebody to talk to.", "cocktail-glass", "First round's on the airline.") }) if (bit != AirFit.Screens && bit != AirFit.Bar || !Airline.Small(s)) Buy(label, sub, icon, AirFit.ExtraCost(price, bit), fit.Has(bit), f => f.cabin |= bit, say); break;
                case "Freight": Buy("Fly boxes", "Seats out, windows closed, a door you could drive through and rollers down the floor. Boxes don't mind when they fly.", "package", AirFit.HoldCost(price), fit.Freight, f => f.hold = 1, "She's a truck now. A very fast truck."); Buy("Fly people", "Seats back in, windows back out.", "busts-in-silhouette", AirFit.PlanCost(price, 0), !fit.Freight, f => f.hold = 0, "Smells of new carpet, and a little of parcels."); break;
                case "Paint": PaintDial(w.St); return;
            }
            Hud.OpenDial(x.Key, items, new RadialDial.Options { Icon = x.Icon, Confirm = true, Text = about, Offset = new Vector2(x.View == 0 ? 330 : 0, 0), Closed = WorksBack });
        }

        void WorksSeats(WorksSpot x)
        {
            var w = works; var fit = w.P.fit; var s = w.P.Spec; int price = s.Stock.price, stock = s.Stock.seats; var items = new List<RadialDial.Item>(); for (int i = 0; i < 4; i++) { int to = i; int cost = AirFit.PlanCost(price, to), n = new AirFit { plan = to }.Seats(stock); bool now = fit.plan == to; items.Add(new RadialDial.Item { Label = new[] { "As she came", "Pack them in", "Business up front", "First class" }[i], Sub = now ? "That's how she's laid out." : n + " seats. " + new[] { "A bit of everything.", "Knees against the seat ahead. Best on short, cheap hops.", "Wide seats in front that go for a lot more.", "Doors, beds and a lamp each. Pays on the long ones." }[i], Icon = new[] { "airplane", "busts-in-silhouette", "briefcase", "crown" }[i], Tag = now ? "" : "$" + cost.ToString("N0"), Current = now, Enabled = !now && Funds >= cost, Pick = () => WorksDo(x, "New seats", cost, f => f.plan = to, new[] { "Back the way they made her.", "You could fit one more in the restroom.", "Champagne before takeoff. For them.", "Try 1A. Go on, nobody's looking." }[to]) }); } Hud.OpenDial("Seats", items, new RadialDial.Options { Icon = "chair", Confirm = true, Closed = () => WorksDial(x) });
        }

        // ---------- Doing it ----------

        void WorksDo(WorksSpot x, string what, int cost, Action<AirFit> put, string say) { var w = works; if (w == null || w.Busy || Funds < cost) return; Spend(cost, what); w.P.fit.spent += cost; int key = w.P.fit.Key; put(w.P.fit); if (!Shooting) Save.Write(); StartCoroutine(WorksWatch(w, x, key != w.P.fit.Key, say)); }

        /// A few seconds of a long day: they come running, sparks and rattling, and there it is.
        IEnumerator WorksWatch(WorksVisit w, WorksSpot x, bool built, string say)
        {
            w.Busy = true; w.At = x; WorksCrew(w, x); var sparks = new List<ParticleSystem>(); Vector3 at = w.Root.position + x.At; if (x.View == 0) { for (int i = 0; i < 2; i++) { var ps = Sparks(w.Root); ps.transform.position = at + new Vector3((i - 0.5f) * 0.6f, 0, 0); sparks.Add(ps); } } float t = 0; int beat = 0; bool swapped = !built; if (built) StartCoroutine(WorksSwap(w, () => swapped = true)); float yaw = w.YawTo;
            while (works == w && (t < 2.6f || !swapped && t < 9)) { t += Mathf.Min(Time.unscaledDeltaTime, 0.1f); if (t > 0.5f + beat * 0.34f) { beat++; if (beat % 3 == 0) PlayClip(CarSound.Any("thud"), 0.25f); else Sfx(beat % 2 == 0 ? "impactPlate_light_000" : beat % 5 == 0 ? "impactPlate_heavy_001" : "impactTin_medium_001", 0.4f); foreach (var ps in sparks) if (beat % 2 == 0) ps.Play(); else ps.Stop(); } if (!w.Drag) w.YawTo = yaw + t * 6; yield return null; }
            foreach (var ps in sparks) if (ps != null) Destroy(ps.gameObject); if (works != w) yield break; w.Busy = false; WorksCrew(w, null); Burst(at + Vector3.up * 0.4f, Hud.Gold); Sfx("jingle_money", 0.35f); Hud.Say(say, Hud.Mint, 4); GainXp(Skill.Mechanic, 12); if (x.Key == "Wheels" && w.P.fit.stops == 2 && built) { w.Brake = true; PlayClip(AirSounds.Clip("takeoff"), 0.25f); yield return new WaitForSecondsRealtime(3.2f); w.Brake = false; } else yield return new WaitForSecondsRealtime(1.1f); if (works == w && w.At == x && !w.Busy && Hud.Dial == null) WorksDial(x);
        }

        IEnumerator WorksSwap(WorksVisit w, Action done) { yield return WorksShip(w); if (works == w) { var keep = w.At?.Key; var ui = worksUi != null; WorksSpots(w); if (ui) WorksHud(true); w.At = w.Spots.Find(s => s.Key == keep); } done(); }

        /// Your own hands on it. A bad job is still a job, just less of one.
        void WorksHands(WorksSpot x, int part, int cost)
        {
            var w = works; if (w == null || w.Busy || Funds < cost) return; Spend(cost, "Parts"); w.P.fit.spent += cost; w.Busy = true; void Done(float k)
            {
                if (works != w) return; w.Busy = false; var f = w.P.fit; if (k > 0.8f) f.Mend(part); else { f.worn[part] *= 1 - Mathf.Clamp01(k + 0.12f); f.mended++; if (f.light == part && f.worn[part] < 0.5f) f.light = -1; } GainXp(Skill.Mechanic, Mathf.RoundToInt(20 + 50 * k)); if (!Shooting) Save.Write(); if (k > 0.8f) Burst(w.Root.position + x.At, Hud.Gold); Sfx(k > 0.5f ? "jingle_money" : "impactSoft_medium_000", 0.4f); Hud.Say(k > 0.8f ? Pick("The chief looked it over twice and couldn't find anything to say.", "Better than new. They want to know if you're free Tuesday.") : k > 0.45f ? Pick("It'll hold. It'll hold for a good while.", "Not pretty, but it's right.") : Pick("Well, it's back on. Mostly.", "The chief's going over it again, quietly, so you don't notice."), k > 0.45f ? Hud.Mint : Hud.Gold, 4.5f); if (Hud.Dial == null) WorksDial(x);
            }
            switch (part) { case AirFit.Engines: BoltGame.Open(Hud.Safe, 8, "Turn each bolt until it bites, then let go", Done); break; case AirFit.Wheels: BoltGame.Open(Hud.Safe, 6, "Turn each bolt until it bites, then let go", Done); break; case AirFit.Body: Rhythm(10, 0.5f, 0.12f, "hammer", "Hit the rivet as the ring closes", Done); break; case AirFit.Cabin: WipeGame.Open(Hud.Safe, "Rub it all off before they board", Done); break; default: LampGame.Open(Hud.Safe, "Watch", Done); break; }
        }

        // ---------- Out ----------

        void WorksLeave() { var w = works; if (w == null || w.Busy || w.Over) return; w.Over = true; Through(WorksClose, null); }

        void WorksClose()
        {
            var w = works; if (w == null) return; works = null; WorksHud(false); if (w.Hum != null) Destroy(w.Hum); if (w.Ship != null) { FreePlane(w.Ship.transform); } if (w.Root != null) FreePlane(w.Root); var cam = Rig.Cam; cam.farClipPlane = w.Far; cam.nearClipPlane = w.Near; cam.fieldOfView = w.Fov; RenderSettings.fogStartDistance = w.Fog0; RenderSettings.fogEndDistance = w.Fog1; garageRide = false; Hud.SetFight(false); You.gameObject.SetActive(true); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Focus = You.transform.position; Rig.Snap(); w.St.S = w.P.Spec; if (w.St.Up) Stand(w.St); if (readyFor == w.St) DropReady(); if (!Shooting) Save.Write();
        }
    }
}
