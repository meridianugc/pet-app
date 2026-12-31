using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Do = PocketPet.TowerSky.Do;
using Flight = PocketPet.TowerSky.Flight;
using Told = PocketPet.TowerSky.Order;
using Quirk = PocketPet.TowerSky.Quirk;
using AtcTalk = PocketPet.TowerSky.Talk;

namespace PocketPet
{
    /// What you've done in towers, and who you pay to do it when you're away.
    [Serializable] public class TowerJob { public int rank, good, shifts, best, moved, crew, goodDay = -1; public bool goodEast, taught; }

    /// Working the tower, at Eastgate and at Maple. You sit up in the glass with the real airport below: planes come in, taxi, push
    /// back and leave because you said so. TowerSky has the rules; here are the planes, the voices, the seat and the money.
    /// LifeControlHud.cs has the radar, the tags and the dial.
    public partial class Life
    {
        static readonly Vector3 AtcSit = new Vector3(1600 + 2.95f, 0, 1046 - 1.35f);
        class AtcShip { public TowerSky.Slot S; public Transform T, Legs, Tug; public AudioSource Hum; public float Low, Roll; public bool Up; }
        class AtcShift
        {
            public TowerSky Sky; public bool East, Ready, Over, Left; public int Role, Most; public readonly List<AtcShip> Ships = new List<AtcShip>(); public Vector3 Eye; public float Yaw, Pitch, Fov = 62, FovTo = 62, T, End, Shake, Far, Near, FovWas, Fog0, Fog1; public Flight Pick; public Transform Deer, Truck; public float TruckZ; public readonly List<GameObject> Hidden = new List<GameObject>(), Things = new List<GameObject>(); public AudioSource Hiss;
            public readonly List<(string who, string text, int voice, bool hot, float at)> Air = new List<(string, string, int, bool, float)>(); public float SpeakFree; public bool Pine, Dragging;
        }
        AtcShift shift; public bool InShift => shift != null;
        static readonly (string name, string say, string icon)[] AtcRanks =
        {
            ("Ground", "Push them back, find them a gate, keep them off each other's noses.", "delivery-truck"), ("Tower", "The runway's yours. One at a time.", "airplane-arrival"),
            ("Approach", "The runway and the sky round it. Circles, speeds, who's first.", "compass"), ("Chief", "All of it, all at once.", "crown"),
        };
        static readonly int[] RankNeeds = { 3, 4, 6 }; static readonly float[] RankPay = { 1, 1.7f, 2.6f, 4 };

        // ---------- Sitting down ----------

        public void AtcDial(bool east)
        {
            var j = Save.tower; var items = new List<RadialDial.Item>(); for (int i = 0; i < 4; i++)
            {
                int role = i; bool can = i <= j.rank; items.Add(new RadialDial.Item { Label = AtcRanks[i].name, Sub = can ? AtcRanks[i].say : i == j.rank + 1 ? (RankNeeds[i - 1] - j.good) + " more good shift" + (RankNeeds[i - 1] - j.good == 1 ? "" : "s") + " as " + AtcRanks[i - 1].name.ToLowerInvariant() : "One step at a time.", Icon = AtcRanks[i].icon, Enabled = can, Current = i == j.rank, Pick = () => AtcSitDown(east, role) });
            }
            if (east && OwnField) items.Add(new RadialDial.Item { Label = "Your crew", Sub = j.crew == 0 ? "Nobody works here when you don't." : j.crew + " on the payroll.", Icon = "busts-in-silhouette", Pick = AtcCrewDial });
            int load = AtcLoad(); Hud.OpenDial(east ? "Eastgate Tower" : "Maple Tower", items, new RadialDial.Options { Icon = "microphone", Text = load >= 9 ? "\"Everybody decided to fly today. Sit down. Quick.\"" : load >= 6 ? "\"It's picking up out there. Which chair do you want?\"" : "\"Quiet so far. Don't say that word out loud. Which chair?\"" });
        }

        void AtcCrewDial()
        {
            var j = Save.tower; var items = new List<RadialDial.Item>(); if (j.crew < 3) items.Add(new RadialDial.Item { Label = "Hire one", Sub = "$1,100 a day out of the airline's purse. Fewer of your flights leave late.", Icon = "handshake", Pick = () => { j.crew++; Hud.Say(Pick("\"I'll take nights. Everybody hates nights.\"", "\"I did eleven years at a bigger one than this.\"", "\"Is the coffee free?\""), Hud.Mint, 3); if (!Shooting) Save.Write(); } });
            if (j.crew > 0) items.Add(new RadialDial.Item { Label = "Let one go", Sub = "They'll find work.", Icon = "waving-hand", Pick = () => { j.crew--; if (!Shooting) Save.Write(); } }); Hud.OpenDial("Tower crew", items, new RadialDial.Options { Icon = "busts-in-silhouette", Text = j.crew + " of 3 chairs filled." });
        }

        /// Their wages, once a day. No money, no controllers.
        void AtcPay() { var j = Save.tower; if (j.crew <= 0 || !AirOn) return; int due = j.crew * 1100; if (Air.A.purse >= due) { Air.A.purse -= due; return; } j.crew = 0; Notify("towercrew" + Save.day, "Eastgate Tower", "Nobody got paid, so nobody's up there.", null, null, 6); }
        float AtcHelp(OwnedPlane p) { var j = Save.tower; bool east = BaseOf(p) == "EAS"; float k = east ? j.crew * 0.2f : 0; if (j.goodDay == Save.day && j.goodEast == east) k = Mathf.Max(k, 0.85f); return k; }

        /// How many will want something at the same time: the hour, the weather, the holidays and plain luck.
        int AtcLoad()
        {
            float h = Save.minute / 60f; float n = 3; if (h > 6.5f && h < 9.5f || h > 16 && h < 19.5f) n += 3; else if (h > 9.5f && h < 22) n += 1.5f; if (Weather.Rain > 0.5f || Weather.Snow > 0.5f) n += 2; if (Season.Dressed != Season.Day.None) n += 1.5f; n += Mathf.Repeat(Mathf.Sin(Save.day * 12.99f + Mathf.Floor(h) * 4.1f) * 4375.5f, 3) - 1; return Mathf.Clamp(Mathf.RoundToInt(n), 3, 12);
        }

        void AtcSitDown(bool east, int role)
        {
            if (shift != null || InPlane || InCar || Town == null) return; You.ResetAll(); PlayClip(AirSounds.Clip("under_door"), 0.35f); bool done = false; Through(() => { AtcOpen(east, role); done = true; }, () => done && (shift == null || shift.Ready));
        }

        void AtcOpen(bool east, int role)
        {
            TowerSky.Field field; if (east) field = new TowerSky.Eastgate { Flow = Luck() < 0.6f ? 0 : 1 }; else { var free = new List<(Vector3, float, string)>(PocketPet.Town.FreeStands); foreach (var st in LentStands()) free.Add((st.Wall + Quaternion.Euler(0, st.Yaw, 0) * new Vector3(0, 0, -24), st.Yaw, st.Label)); free.RemoveAll(f => MapleGates.Stands.Exists(st => st.Label == f.Item3 && st.Gate >= 0 && MapleGates.Mine[st.Gate])); field = new TowerSky.Maple(free); }
            var s = shift = new AtcShift { East = east, Role = role }; int most = s.Most = Mathf.Clamp(AtcLoad(), 3, new[] { 5, 7, 9, 12 }[role]); s.Sky = new TowerSky(field, UnityEngine.Random.Range(1, 1 << 29)) { Most = most, Ground = role is 1 or 2, Runway = role == 0, Sky = role >= 2, Night = darkness > 0.5f, Until = 330 + role * 50 }; s.Sky.Wind = s.Sky.WindTo = field.Flow == 0 ? -UnityEngine.Random.Range(3f, 9f) : UnityEngine.Random.Range(3f, 9f); s.Sky.Say = AtcHeard; s.Sky.Guest = TalkHolds; s.Sky.Coming = () => mateClear && MateHigh; talkOnDue = 0; mateClear = mateBlind = false;
            s.Far = Rig.Cam.farClipPlane; s.Near = Rig.Cam.nearClipPlane; s.FovWas = Rig.Cam.fieldOfView; s.Fog0 = RenderSettings.fogStartDistance; s.Fog1 = RenderSettings.fogEndDistance; s.Pine = pineViewLock; pineViewLock = true;
            s.Eye = east ? AtcSit + Vector3.up * (TowerHigh + 0.45f + 1.66f) : new Vector3(560, Workplace.CabY + 1.6f, 1160 - 4.0f); s.Yaw = east ? 78 : 196; s.Pitch = 7; garageRide = true; You.gameObject.SetActive(false); Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Hud.SetFight(true); Hud.Stick.Unlock(); if (!east) cabView = false;
            PocketPet.Beyond.Show(Town, true); HideRooms(true); ShapeShelf.FarView(true);
            // The field's own traffic makes room, and so does whoever's only standing there for show.
            if (east) { if (fieldTraffic != null) { StopCoroutine(fieldTraffic); fieldTraffic = null; } DropMover(); fieldGateFull = false; foreach (var t in fieldRoot.GetComponentsInChildren<Transform>()) if (t.name.StartsWith("At gate ") || t.name.StartsWith("On stand ")) AtcHide(t.gameObject); }
            else { AirTraffic.Hold = true; while (nearStands.Count > 0) FarAgain(nearStands[0]); foreach (var st in LentStands()) { var jet = st.Far != null ? st.Far.Find("Plane") : null; if (jet != null) AtcHide(jet.gameObject); } }
            airRunBusy |= east ? 1 : 2; if (AirSounds.Clip("under_radio") != null) { s.Hiss = gameObject.AddComponent<AudioSource>(); s.Hiss.clip = AirSounds.Clip("under_hiss") ?? AirSounds.Clip("under_radio"); s.Hiss.loop = false; s.Hiss.volume = 0.12f; }
            StartCoroutine(AtcShips(s, Mathf.Min(field.Gates.Count - 1, most + 3)));
        }
        /// Stands at Maple whose plane only stands there for show: while you're in the chair they're gates like any other. A gate you rent is your own plane's.
        List<MapleGates.Stand> LentStands() => MapleGates.Stands.FindAll(st => st.Root != null && Town.ParkedJets.Contains(st.Root) && st.S != null && !(st.Gate >= 0 && MapleGates.Mine[st.Gate]));
        void AtcHide(GameObject g) { if (g.activeSelf) { g.SetActive(false); shift.Hidden.Add(g); } }

        static readonly Jet.Livery[] AtcPaint = { Jet.MapleAir, Jet.Skyline, Jet.AureliaAir, Jet.Nordvind }; static readonly string[] AtcLines = { "Maple", "Skyline", "Aurelia", "Nordvind" };
        /// The planes for this shift, built one a frame behind the cloud: yours that live here, the airlines', and small ones.
        IEnumerator AtcShips(AtcShift s, int n)
        {
            var mine = Save.planes.FindAll(p => BaseOf(p) == (s.East ? "EAS" : "MPL") && p.trip == null && p.Spec.Span < 40); string[] big = { "737", "max8", "a320", "a321", "a220", "e175", "crj7", "atr72" }, small = { "cj4", "lear45", "sf50", "kingair", "pc12", "caravan", "kodiak", "baron", "sr22" };
            for (int i = 0; i < n; i++)
            {
                AirSpec spec; Jet.Livery paint; var slot = new TowerSky.Slot { I = i }; if (i < Mathf.Min(mine.Count, n / 3)) { var p = mine[i]; spec = p.Spec; paint = p.Paint; slot.Mine = true; slot.Tail = p.tail; slot.Call = (AirName.Length > 0 && AirOn ? Proper(AirName) : "Eastgate") + " " + (100 + i * 7); }
                else if (i % 3 == 2) { spec = AirSpec.Of(small[UnityEngine.Random.Range(0, small.Length)]); paint = SummitPaint[UnityEngine.Random.Range(0, SummitPaint.Length)]; slot.Small = true; } else { int a = UnityEngine.Random.Range(0, 4); spec = i % 5 == 4 ? AirSpec.Of(i % 2 == 0 ? "atr72" : "dash8") : AirSpec.Of(big[UnityEngine.Random.Range(0, big.Length)]); paint = AtcPaint[a]; slot.Line = AtcLines[a]; }
                slot.Id = spec.Id; slot.Small |= Airline.Small(spec) && spec.Length < 18; slot.Half = spec.Span / 2; slot.Length = spec.Length;
                var ship = new AtcShip { S = slot, T = Airframe.Parked(transform, "Traffic " + i, Vector3.down * 400, 0, spec, paint, true, true), Low = spec.Belly }; ship.Legs = ship.T.Find("Legs"); var hum = ship.Hum = ship.T.gameObject.AddComponent<AudioSource>(); hum.clip = spec.Props || spec.Power == AirSpec.Drive.Nose ? CarSound.Clip("propeller") : AirSounds.Clip("takeoff"); hum.spatialBlend = 1; hum.minDistance = 40; hum.maxDistance = 1100; hum.rolloffMode = AudioRolloffMode.Logarithmic; hum.loop = true; hum.volume = 0; hum.playOnAwake = false; ship.T.gameObject.SetActive(false);
                s.Ships.Add(ship); s.Sky.Pool.Add(slot); yield return null; if (shift != s) yield break;
            }
            Transform Made(string name, Action<Kit, Transform> draw) { var g = new GameObject(name); g.transform.SetParent(transform, false); var k = new Kit { Chart = true }; draw(k, g.transform); k.Build(g.transform, name, true, true); g.SetActive(false); s.Things.Add(g); return g.transform; }
            for (int i = 0; i < 3; i++) Made("Pushback tug", (k, t) => RampGear.Pushback(k, Vector3.zero, 0)); yield return null; s.Truck = Made("Bird truck", (k, t) => RampGear.FollowMe(k, Vector3.zero, 0, t)); AddCritter("deer", "A deer", 0, new Rect(-900, -900, 1, 1), Shapes.Mat(Shapes.Hex("#9C7350"), 0.2f), true, 1.25f); { var c = critters[critters.Count - 1]; critters.RemoveAt(critters.Count - 1); s.Deer = c.t; foreach (var b in s.Deer.GetComponentsInChildren<Collider>()) Destroy(b); var spot = s.Deer.GetComponent<Thing>(); if (spot != null) Destroy(spot); s.Things.Add(s.Deer.gameObject); s.Deer.gameObject.SetActive(false); }
            yield return null; s.Sky.Open(Mathf.Min(s.Sky.Most / 2 + 1, s.Sky.F.Gates.Count / 2)); AtcHud(true); AtcShow(s, 0.02f); s.Ready = true; if (!Save.tower.taught) { Save.tower.taught = true; Hud.Say(s.Role == 0 ? "Drag to look round. A plane with a coral tag wants something. Tap it." : "Drag to look round. Tap a plane, or tap it on the radar.", Hud.Mint, 6); }
        }
        static string Proper(string s) { var w = s.ToLowerInvariant().Split(' '); for (int i = 0; i < w.Length; i++) if (w[i].Length > 0) w[i] = char.ToUpperInvariant(w[i][0]) + w[i].Substring(1); return string.Join(" ", w); }

        // ---------- Every frame ----------

        Action<AtcShift, float> atcHands;      // the test tours work the tower with this
        void AtcTick()
        {
            var s = shift; if (s == null) return; float dt = Mathf.Min(Time.deltaTime, 0.1f); Hud.SetFight(true); AtcCamera(s, dt); if (!s.Ready || dt <= 0) return; s.Sky.Most = MateHigh ? Mathf.Min(s.Most, 4) : s.Most;
            if (!s.Over) { s.T += dt; atcHands?.Invoke(s, dt); if (shift != s) return; } s.Sky.Tick(dt); AtcShow(s, dt); AtcRadio(s); AtcHudTick(s, dt); if (shift != s) return;
            if (!s.Over && (s.Sky.Crashes > 0 && s.Sky.Closed)) { s.Over = true; s.End = 7; } if (!s.Over && s.Sky.Clock > s.Sky.Until && (s.Sky.Busy == 0 || s.Sky.Clock > s.Sky.Until + 100)) { s.Over = true; s.End = 1.5f; }
            if (s.Over && !s.Left && (s.End -= dt) <= 0) { s.Left = true; AtcDone(s); }
        }

        void AtcCamera(AtcShift s, float dt)
        {
            var cam = Rig.Cam; if (Rig.Mode != CameraRig.View.Scope) Rig.Mode = CameraRig.View.Scope; s.Fov = Mathf.Lerp(s.Fov, s.FovTo, 1 - Mathf.Exp(-9 * dt)); if (s.FovTo < 40 && s.Pick != null && s.Pick.Now != Do.Gone && !s.Dragging) { var d = s.Pick.At + Vector3.up * 3 - s.Eye; s.Yaw = Mathf.LerpAngle(s.Yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 1 - Mathf.Exp(-5 * dt)); s.Pitch = Mathf.Lerp(s.Pitch, -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, 1 - Mathf.Exp(-5 * dt)); }
            s.Shake = Mathf.MoveTowards(s.Shake, 0, dt * 0.8f); var jolt = s.Shake > 0 ? UnityEngine.Random.insideUnitSphere * s.Shake * 0.06f : Vector3.zero; cam.transform.SetPositionAndRotation(s.Eye + jolt, Quaternion.Euler(s.Pitch, s.Yaw, 0)); Rig.Focus = s.Eye; cam.fieldOfView = s.Fov; cam.nearClipPlane = 0.12f; cam.farClipPlane = 4300;
            float thick = Mathf.Max(Weather.Mist, Mathf.Max(Weather.Rain * 0.45f, Weather.Snow * 0.6f)); RenderSettings.fogStartDistance = Mathf.Lerp(1100, 160, thick); RenderSettings.fogEndDistance = Mathf.Lerp(4300, 1050, thick);
        }

        /// Puts every plane where the rules have it.
        void AtcShow(AtcShift s, float dt)
        {
            int tug = 0; foreach (var ship in s.Ships)
            {
                Flight f = null; foreach (var x in s.Sky.All) if (x.Slot == ship.S.I) { f = x; break; } bool on = f != null; if (ship.T.gameObject.activeSelf != on) { ship.T.gameObject.SetActive(on); if (on) { ship.Roll = 0; ship.Hum.volume = 0; if (ship.Hum.clip != null) ship.Hum.Play(); } } if (!on) continue;
                bool belly = f.Close && f.Truth % 2 == 1 && f.Now is Do.Coming or Do.Rolling or Do.Off && f.Close, wheels = f.At.y < 190 && !belly && !(f.Q == Quirk.Gear && f.Truth % 2 == 1) || f.At.y < 1 && !belly; if (ship.Legs != null && ship.Legs.gameObject.activeSelf != wheels) ship.Legs.gameObject.SetActive(wheels); var at = f.At; if (belly) at.y = Mathf.Max(at.y - ship.Low, -ship.Low + 0.05f); if (f.Now == Do.Wreck) at.y -= ship.Low * 0.7f;
                float roll = f.Air ? -f.Bank : f.Now == Do.Wreck ? 9 : 0; ship.T.SetPositionAndRotation(at, Quaternion.Euler(-f.Pitch, f.Yaw, roll));
                float loud = f.Now == Do.Takeoff ? 1 : f.Now == Do.Rolling && f.V > 25 ? 0.7f : f.Now == Do.Coming ? 0.35f : f.Moving ? 0.14f : 0; ship.Hum.volume = Mathf.MoveTowards(ship.Hum.volume, loud * 0.75f, dt * 0.6f); ship.Hum.pitch = 0.7f + 0.35f * Mathf.Clamp01(f.V / 70);
                if (f.Now == Do.Push && tug < 3) { var t = s.Things[tug++].transform; t.gameObject.SetActive(true); var nose = Quaternion.Euler(0, f.Yaw, 0); t.SetPositionAndRotation(f.At + nose * new Vector3(0, 0, f.Length * 0.4f + 3.4f), nose * Quaternion.Euler(0, 180, 0)); }
                if (belly && f.Now == Do.Rolling && Luck() < dt * 14) Bullets.Burst(at + Vector3.up * (ship.Low + 0.2f), Vector3.up, -f.On.Way, Bullets.Kind.Metal, 3);
            }
            for (; tug < 3; tug++) if (s.Things.Count > tug && s.Things[tug].activeSelf) s.Things[tug].SetActive(false); var sky = s.Sky; if (s.Deer == null) return; bool deer = sky.AnimalFor > 0; if (s.Deer.gameObject.activeSelf != deer) s.Deer.gameObject.SetActive(deer); if (deer) { float go = sky.AnimalFor < 7 ? (7 - sky.AnimalFor) * 7 : 0; s.Deer.SetPositionAndRotation(sky.AnimalAt + new Vector3(go + Mathf.Sin(sky.Clock * 0.4f) * 2, go > 0 ? Mathf.Abs(Mathf.Sin(sky.Clock * 7)) * 0.7f : 0, Mathf.Sin(sky.Clock * 0.23f) * 3), Quaternion.Euler(0, go > 0 ? 90 : sky.Clock * 14, 0)); }
            bool drive = deer && s.TruckZ > 0; if (s.Truck.gameObject.activeSelf != drive) s.Truck.gameObject.SetActive(drive); if (drive) { s.TruckZ = Mathf.MoveTowards(s.TruckZ, 0.01f, dt * 16); s.Truck.SetPositionAndRotation(sky.AnimalAt + new Vector3(-6 - s.TruckZ, 0, 0), Quaternion.Euler(0, 90, 0)); } else s.TruckZ = 0;
        }

        // ---------- The radio ----------

        static string Digits(string s) { var b = new System.Text.StringBuilder(); string[] w = { "zero", "one", "two", "three", "four", "five", "six", "seven", "eight", "niner" }; foreach (char c in s) if (char.IsDigit(c)) b.Append(' ').Append(w[c - '0']); else b.Append(c); return b.ToString(); }

        /// What a plane is told, the way you'd say it.
        string OrderSaid(Flight f, Told o, TowerSky.Gate g)
        {
            string land = shift.Sky.F.Land.Name, off = shift.Sky.F.Leave.Name; switch (o)
            {
                case Told.Land: return "cleared to land, runway " + land; case Told.GoAround: return "go around"; case Told.Orbit: return "make one big circle where you are"; case Told.Resume: return "come on in when you're round"; case Told.Slower: return "slow down"; case Told.Faster: return "best speed"; case Told.Push: return "push back, taxi to runway " + off;
                case Told.Hold: return "stop right there"; case Told.Move: return "carry on"; case Told.LineUp: return "line up on " + off + " and wait"; case Told.TakeOff: return "cleared for takeoff, runway " + off; case Told.Abort: return "stop, stop, stop"; case Told.Gate: return "taxi to gate " + (g?.Name ?? ""); case Told.SayAgain: return "that's not what I said. Listen again"; case Told.GearDown: return "your wheels are down"; case Told.GearUp: return "your wheels are not down. We'll have the trucks out"; case Told.Wake: return "are you with us?"; default: return "";
            }
        }

        /// Something happened, or somebody has something to say about it.
        void AtcHeard(Flight f, AtcTalk t)
        {
            var s = shift; if (s == null) return; string say = null; bool hot = false; var sky = s.Sky; string land = sky.F.Land.Name, off = sky.F.Leave.Name; switch (t)
            {
                case AtcTalk.Inbound: if (s.Role == 0) break; say = Pick("with you, inbound " + sky.F.Name + ".", "good " + (Save.minute < 720 ? "morning" : Save.minute < 1080 ? "afternoon" : "evening") + ", we're coming to see you.", "has the field in sight.", "inbound, and somebody back here's already asking about bags."); break;
                case AtcTalk.Final: say = Pick("on final, " + land + ".", "four miles, looking for a clearance.", "final " + land + ", are we good?"); break;
                case AtcTalk.WantGate: if (s.Role is 1 or 2) break; say = Pick("clear of the runway. Where do you want us?", "off the runway, gate please.", "we're down and we're clear. Which gate?"); break;
                case AtcTalk.WantPush: if (s.Role is 1 or 2) break; say = Pick("at gate " + f.Gate?.Name + ", ready to push.", "all aboard, doors shut, ready when you are.", "ready to go. Everyone's sitting down, even 14C."); break;
                case AtcTalk.AtLine: if (s.Role == 0) break; say = Pick("holding short, " + off + ", ready.", "ready for departure.", "at the line and ready to roll."); break;
                case AtcTalk.Readback: if (f.Next is Told o) { say = o switch { Told.GreenLight or Told.RedLight => null, Told.Wake => f.Naps > 1 ? null : "uh. Yes. Go ahead.", Told.GearDown => "down it is. Thank you.", Told.GearUp => "okay. Okay. Telling them to brace.", Told.GoAround => "going around.", Told.Abort => "stopping!", _ => Cap(OrderSaid(f, o, f.NextGate)) + "." }; } else say = "going around."; break;
                case AtcTalk.Refuse: if (f.Q == Quirk.NoRadio) { AtcNote("No answer. Their radio's dead. Use the light gun."); break; } say = f.Fuel < 9000 ? "unable. We don't have the fuel to go round again." : "unable, sorry."; hot = true; break;
                case AtcTalk.GoingAround: if (!sky.Mine(f) && s.Role == 0) break; say = "going around."; hot = true; break;
                case AtcTalk.NoRunway: if (s.Role > 0) { say = "nobody said we could land. Going around."; hot = true; } break;
                case AtcTalk.Landed: if (f.Q is Quirk.Fuel or Quirk.Sick) say = f.Q == Quirk.Fuel ? "down. I don't want to tell you what the gauge says." : "down. The ambulance is right here. Thank you."; else if (f.Q == Quirk.First) say = "was that okay? That was my first one."; break;
                case AtcTalk.Airborne: if (f.Mine) AtcNote(Pick("That's one of yours, on time.", "There goes yours.")); else if (Luck() < 0.18f) say = Pick("see you tomorrow.", "thanks for the help. Nice airport.", "we're off."); break;
                case AtcTalk.Bored: say = f.Q == Quirk.Argues ? Pick("we were here before that other one. Just saying.", "are you new?", "I've got a schedule, you know.") : Pick("still here.", "did you forget us?", "any news for us?"); break;
                case AtcTalk.Angry: say = Pick("we've got a hundred people looking at their watches.", "we'll be late now. That's on you.", "I'd like your name, please."); hot = true; break;
                case AtcTalk.NoseToNose: AtcNote("Nose to nose. A tug had to drag one of them out."); hot = true; break;
                case AtcTalk.NearMiss: say = Pick("there's somebody on the runway! Going around!", "whoa. Going around. What was THAT?"); hot = true; s.Shake = 0.6f; Haptics.Hit(0.8f); break;
                case AtcTalk.TooClose: say = Pick("we've got company up here. Very close.", "I can read their tail number."); hot = true; Haptics.Hit(0.5f); break;
                case AtcTalk.StoppedShort: say = Pick("we're down, but there's somebody right in front of us!", "that was close. There's a plane on this runway, Tower."); hot = true; s.Shake = 0.3f; Haptics.Hit(0.5f); break;
                case AtcTalk.BlockedWarning: hot = true; s.Shake = 0.3f; break;
                case AtcTalk.Crash: hot = true; AtcCrash(s); break;
                case AtcTalk.Fuel: say = "we're low on fuel. We need to be first."; hot = true; break;
                case AtcTalk.FuelOut: say = "that's it, both engines. We're putting it down in a field."; hot = true; s.Shake = 0.5f; break;
                case AtcTalk.Sick: say = "passenger's collapsed back here. We need down, quick as you can."; hot = true; break;
                case AtcTalk.WrongTurn: say = "there's already somebody at that gate."; break;
                case AtcTalk.GearAsk: say = "I've got no green light for the wheels. Can you look at us as we go by?"; hot = true; break;
                case AtcTalk.GearLook: say = "coming past you now. Are they down?"; hot = true; break;
                case AtcTalk.Belly: say = f.Known ? "you said they were down!" : "sliding. Sliding. We're stopped. Everybody's fine."; hot = true; s.Shake = 0.4f; break;
                case AtcTalk.Awake: say = Pick("sorry, sorry. We're here. Long night.", "uh, yes. Awake. Go ahead."); break;
                case AtcTalk.Vip: say = Pick("we have the governor aboard, for what that's worth.", "I've got a movie star who hates waiting."); break;
                case AtcTalk.Animal: AtcNote("Deer on the runway."); hot = true; break; case AtcTalk.AnimalGone: AtcNote("Runway's clear again."); break;
                case AtcTalk.Wind: AtcNote("The wind's come round. They're landing with it behind them."); break; case AtcTalk.Resumed: say = Pick("say again?", "sorry, one more time?"); break;
            }
            if (say != null) AtcPut(f.Call, f.Call + ", " + say, f.Voice, hot);
        }
        static string Cap(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);
        void AtcPut(string who, string text, int voice, bool hot) { var l = shift.Air; if (hot) l.Insert(0, (who, text, voice, true, Time.time)); else l.Add((who, text, voice, false, Time.time)); if (l.Count > 7) l.RemoveAt(l.FindIndex(x => !x.hot) is var i && i >= 0 ? i : l.Count - 1); }
        void AtcNote(string text) => Hud.Say(text, Hud.Gold, 4);

        /// One voice at a time on the frequency, with the click and the hiss round it.
        void AtcRadio(AtcShift s)
        {
            if (Time.time < s.SpeakFree) return; s.Air.RemoveAll(x => !x.hot && Time.time - x.at > 9); if (s.Air.Count == 0) return; var (who, text, voice, hot, _) = s.Air[0]; s.Air.RemoveAt(0); float take = 0.9f + text.Length * 0.052f; s.SpeakFree = Time.time + take; if (s.Hiss != null && s.Hiss.clip != null) { s.Hiss.Stop(); s.Hiss.Play(); } PlayClip(AirSounds.Clip("under_radio"), 0.16f);
            bool woman = voice >= 0 && voice % 5 < 2; if (voice >= 0) Voice.Say(Digits(text), woman, voice * 7 + 3, 0.86f + voice * 13 % 30 / 100f, hot ? 1.22f : 1.1f, 0.85f); AtcCaption(who, text, hot, voice < 0, take + 1.6f);
        }

        /// You say it, they say it back, and then they do it.
        void AtcOrder(Flight f, Told o, TowerSky.Gate g = null)
        {
            var s = shift; if (s == null || !s.Sky.Can(f).Contains(o)) return; if (o is Told.GreenLight or Told.RedLight) { PlayClip(AirSounds.Clip("chime"), 0.3f); AtcNote(o == Told.GreenLight ? "Green light. They rocked their wings." : "Red light."); } else { PlayClip(AirSounds.Clip("under_radio"), 0.2f); AtcCaption("You", f.Call + ", " + OrderSaid(f, o, g) + ".", false, true, 1.6f); } s.Sky.Tell(f, o, g); Haptics.Hit(0.25f);
        }

        // ---------- When it goes wrong, and when it's over ----------

        void AtcCrash(AtcShift s)
        {
            var at = (s.Sky.HitA.At + s.Sky.HitB.At) / 2; s.Pick = s.Sky.HitA; s.FovTo = 30; s.Shake = 1; Haptics.Hit(1); var fire = Blaze(new Vector3(at.x, Mathf.Max(0, at.y), at.z), 0.55f); s.Things.Add(fire); PlayClip(CarSound.Any("crash"), 1); foreach (var l in s.Air.ToArray()) if (!l.hot) s.Air.Remove(l); AtcPut("Ground", "Crash, crash, crash. Everybody roll.", 3, true);
        }

        void AtcDone(AtcShift s)
        {
            var sky = s.Sky; var j = Save.tower; bool crash = sky.Crashes > 0; int score = Mathf.Clamp(Mathf.RoundToInt(sky.Score), 0, 120), moved = sky.Landed + sky.Left; float grade = crash ? 0 : score >= 95 ? 1.35f : score >= 75 ? 1 : score >= 50 ? 0.7f : 0.4f; int pay = Mathf.RoundToInt(sky.Pay * RankPay[s.Role] * grade / 10) * 10; j.shifts++; j.moved += moved; if (!crash) j.best = Mathf.Max(j.best, score); bool good = !crash && score >= 90 && moved >= 5; string news = null;
            if (good && s.Role == j.rank && j.rank < 3) { j.good++; if (j.good >= RankNeeds[j.rank]) { j.rank++; j.good = 0; news = "They're giving you " + AtcRanks[j.rank].name + "."; } } if (pay > 0) Earn(pay, s.East ? "Eastgate Tower" : "Maple Tower");
            if (good && AirOn) { j.goodDay = Save.day; j.goodEast = s.East; int saved = 0; foreach (var p in Save.planes) if (p.trip != null && p.trip.late > 0 && p.trip.left > Air.A.clock && BaseOf(p) == (s.East ? "EAS" : "MPL")) { p.trip.left = Math.Max(Air.A.clock + 2, p.trip.left - p.trip.late); p.trip.late = 0; saved++; } if (Save.planes.Count > 0) { Air.A.stars = Mathf.Min(5, Air.A.stars + 0.03f); if (news == null) news = saved > 0 ? "Your own flights got away on time." : "Your own flights will leave on time today."; } }
            if (crash && AirOn && s.East && OwnField) { Air.A.stars = Mathf.Max(1, Air.A.stars - 0.4f); news = "It's on every channel, with your airport behind it."; } GainXp(Skill.Charisma, 10 + moved * 2); if (!Shooting) Save.Write();
            string text = crash ? sky.Mine(sky.HitA) || s.Role == 3 ? "Two planes, one place. There'll be an inquiry, and nobody's paying you for today." : "There was a crash on your watch. Nobody's paying anybody for today." : moved + " planes moved" + (sky.Misses > 0 ? ", " + sky.Misses + " close call" + (sky.Misses > 1 ? "s" : "") : "") + ". " + (score >= 95 ? "\"I've seen it done worse by people with medals.\"" : score >= 75 ? "\"Not bad. Go eat something.\"" : score >= 50 ? "\"Everybody lived.\"" : "\"We need to talk about today.\"") + "  $" + pay.ToString("N0"); if (news != null) text += "\n" + news;
            Hud.OpenDial(crash ? "Shift over" : score >= 90 ? "Good shift" : "Shift over", new List<RadialDial.Item> { new RadialDial.Item { Label = "One more", Sub = "The chair's still warm.", Icon = "microphone", Pick = () => { bool east = s.East; int role = Mathf.Min(s.Role + (news != null && news.StartsWith("They're giving") ? 1 : 0), Save.tower.rank); bool done = false; Through(() => { AtcClose(false); AtcOpen(east, role); done = true; }, () => done && (shift == null || shift.Ready)); } }, new RadialDial.Item { Label = "Hand over", Sub = "Somebody else's sky.", Icon = "door", Pick = AtcUp } }, new RadialDial.Options { Icon = crash ? "warning" : "microphone", Text = text, MustPick = true });
        }

        /// Out of the chair and on your feet again.
        void AtcUp() { if (shift != null) Through(() => AtcClose(true), null); }

        void AtcClose(bool stand)
        {
            var s = shift; if (s == null) return; TalkSend("W|off"); shift = null; AtcHud(false); foreach (var x in s.Ships) if (x.T != null) FreePlane(x.T); foreach (var g in s.Things) if (g != null) FreePlane(g.transform); foreach (var g in s.Hidden) if (g != null) g.SetActive(true); if (s.Hiss != null) Destroy(s.Hiss); airRunBusy &= s.East ? ~1 : ~2; if (!s.East) AirTraffic.Hold = false; else fieldNextTraffic = Time.time + 20; PocketPet.Beyond.Show(Town, false); HideRooms(false); ShapeShelf.FarView(false); pineViewLock = s.Pine;
            Rig.Cam.farClipPlane = s.Far; Rig.Cam.nearClipPlane = s.Near; Rig.Cam.fieldOfView = s.FovWas; RenderSettings.fogStartDistance = s.Fog0; RenderSettings.fogEndDistance = s.Fog1; if (!stand) return; garageRide = false; Hud.SetFight(false); You.gameObject.SetActive(true); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform;
            if (!s.East) { BackInCab(); return; } var foot = AtcSit; You.Place(foot, 100); ParkingGarage.FootY = TowerHigh + 0.45f; Rig.Focus = You.transform.position; Rig.Yaw = 100; Rig.Pitch = 8; Rig.Distance = 4; Rig.ShoulderFrom(100); Rig.Snap();
        }
    }
}
