using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Living with the suit lab under Cliffside Manor. The Saltfire stands in its case down there: tap it, walk to the
    /// platform, and four arms put it on you plate by plate. Hold Up and it takes you out through the tunnel; fly back
    /// at the tunnel's mouth and it brings you in, and the arms take the suit off again.
    /// Lab knows the floors, LabRoom draws it, LifeSuit does the flying.
    public partial class Life
    {
        LabRoom labRoom; bool suitDown, labCave; readonly List<Thing> labThings = new List<Thing>(); readonly Transform[] labCars = new Transform[3]; int labCarNext; float labCarAt;
        enum LabDoes { Nothing, WalkOver, Dress, Launch, Return, Undress } LabDoes labDoes; float labClock, labSkip = 1; int labLeg;
        bool LabBusy => labDoes != LabDoes.Nothing && labDoes != LabDoes.WalkOver;

        /// Where it takes you when it brings you home.
        Vector3 SuitDock => suitDown ? Lab.Platform : suitHome; float SuitDockYaw => suitDown ? 270 : suitHomeYaw;

        void LabSuitHome() { var m = LabCase(SuitIs, out float face); suitHome = m; suitHomeYaw = face; }
        /// The case of each suit, counted as in the plan: 1 is the Saltfire's.
        static Vector3 LabCase(int suit, out float face)
        {
            int slot = Array.IndexOf(LabOrder, suit); float a = LabAngles[slot], r = a * Mathf.Deg2Rad; face = 270 - a; float far = suit == 5 ? 14.25f : 13.9f; return Manor.At(4 + far * Mathf.Cos(r), -69 + far * Mathf.Sin(r), 3.3f);
        }
        static readonly int[] LabOrder = { 0, 1, 2, 3, 5, 4, 6, 7 }; static readonly float[] LabAngles = { 161.8f, 143.6f, 125.4f, 107.2f, 90, 72.8f, 54.6f, 36.4f };
        static readonly string[] LabNames = { "The Mule", "The Saltfire", "Sunchaser", "Blackout", "Frostline", "Anvil", "Undertow", "Daybreak" };

        // ---------- Every frame ----------

        void LabTick()
        {
            Lab.Yours = Save.beachHomes[ManorHome] > 0 || WingsOpen; if (Suit.Sprayed == null) SprayOn(); if (Suit.Fitted == null) Suit.Fitted = PartsOn; SprayLook(); PartsLook(); LabPeople(); var eye = Rig.Cam.transform.position; var me = suitOn ? suitFly.Pos : MePos; float far = Flat((suitOn ? me : eye) - Manor.At(4, -75)).magnitude;
            bool flying = suitOn && suitFly.Aloft; float near = flying ? 420 : 190;
            if (labRoom == null && (far < near || LabAhead)) labRoom = LabRoom.Put(transform); else if (labRoom != null && far > near + 110 && !Lab.Down && !LabAhead) LabGone();
            if (!suitOn) { if (InPlane || InCar || Inside) Lab.Put(Lab.Level.Up, me); else if (labDoes != LabDoes.Dress && labDoes != LabDoes.Undress) Lab.Follow(me); }
            bool cave = Lab.Down && !suitOn; if (cave != labCave) { labCave = cave; if (cave) CameraRig.Cave = Lab.Fit; else if (CameraRig.Cave == Lab.Fit) CameraRig.Cave = null; }
            if (labRoom == null) { labDoes = LabDoes.Nothing; return; }
            // From the drive and the front of the house there's only rock to see.
            labRoom.Show(Lab.Down || Manor.Indoors(eye) || eye.z < Manor.At(0, -84).z || eye.x < Manor.At(-34, 0).x);
            if (!labRoom.Ready) return;
            LabRock(eye);
            if (Lab.Yours != labThings.Count > 0 || labThings.Count > 0 && labWired != LabWants) LabWire(Lab.Yours); LabRack(); LabStands();
            if (Lab.Down || Manor.Indoors(eye)) LabCars(Mathf.Min(Time.deltaTime, 0.1f)); if (Lab.Down) LabLives(Mathf.Min(Time.deltaTime, 0.1f));
            if (Lab.At == Lab.Level.Below && !suitOn) { labRoom.Under(new Vector3(me.x, SandFeet.Ground(me), me.z), 0.34f); if (Save.First("suitlab")) Hud.Say("Your suit lab. The Saltfire is in its case.", Hud.Gold, 4); }
            if (suit != null) labRoom.Under(suit.transform.position, 0.5f);
            LabDoing(Mathf.Min(Time.deltaTime, 0.05f));
        }

        /// Looking at rock, the town behind it isn't drawn. The sea shows through the glass to the south and down the tunnel to the west.
        void LabRock(Vector3 eye)
        {
            var c = Rig.Cam.transform; float yaw = Mathf.DeltaAngle(0, c.eulerAngles.y), wide = Mathf.Atan(Mathf.Tan(Rig.Cam.fieldOfView * Mathf.Deg2Rad / 2) * Rig.Cam.aspect) * Mathf.Rad2Deg + 3; bool deck = eye.z < Manor.At(0, -81).z, on = Lab.At == Lab.Level.Below && eye.y < Manor.Top - 0.6f && eye.x > Lab.Mouth.x + 2 && Mathf.Abs(Mathf.DeltaAngle(0, c.eulerAngles.x)) < 50 && yaw - wide > (deck ? -68 : -78) && yaw + wide < (deck ? 68 : 150);
            Reach.Rock = on ? 70 : 0;
        }

        void LabGone()
        {
            Reach.Rock = 0;
            LabWire(false); labDoes = LabDoes.Nothing; LabRackAway(); PartsAway(); Destroy(labRoom.gameObject); labRoom = null; labArms = null; labCarNext = 0; Lab.Cars = false; for (int i = 0; i < 3; i++) labCars[i] = null;
        }

        /// After the sky and the sun have been set for this frame.
        void LabLight() { if (labRoom == null) return; bool down = Lab.Down; if (!down) labRoom.Left(); labRoom.Light(suitOn ? suitFly.Pos : MePos, down); }

        /// The drawings in light turn slowly, and flicker once in a while.
        void LabLives(float dt)
        {
            float t = Time.time;
            for (int i = 0; i < 8; i++) { if (i == 1) continue; var g = labRoom.Piece("ghost" + i); if (g == null) continue; if (Built(i)) { labRoom.Ghost("ghost" + i, 0, 0); continue; } g.localRotation = Quaternion.Euler(0, Mathf.Sin(t * 0.32f + i * 1.7f) * 16, 0); labRoom.Ghost("ghost" + i, 0.85f + 0.12f * Mathf.Sin(t * 1.3f + i) - (Mathf.PerlinNoise(t * 3, i * 7) > 0.86f ? 0.4f : 0), 1); }
            var table = labRoom.Piece("tableghost"); if (table != null) table.localRotation = Quaternion.Euler(0, t * 14 % 360, 0);
            if (!LabBusy) LabArmsRest(dt);
        }

        // ---------- What's down there ----------

        bool Built(int i) => SuitKind.Real(i) && Save.suits.built.Contains(i);
        /// The other suits you've built, each at rest in its own case. One comes in at a time, so none of them is felt.
        readonly Suit[] labRack = new Suit[8]; float labRackAt; int labWired; int LabWants => SuitIs * 100 + Save.suits.built.Count + (LabInes != null ? 1000 : 0) + Save.suits.fitted.Count * 10000;
        void LabRack()
        {
            for (int i = 1; i < 8; i++)
            {
                bool there = Lab.Yours && suitDown && i != SuitIs && Built(i); if (there == (labRack[i] != null)) { if (there) { labRack[i].Damage = StageAt(suitHulls[i]); labRoom.Under(labRack[i].transform.position, 0.5f); if (Lab.Down) suitHulls[i] = Mathf.Min(100, suitHulls[i] + Time.deltaTime * 4); } continue; }
                if (!there) { Destroy(labRack[i].gameObject); labRack[i] = null; continue; } if (Time.time < labRackAt || LabBusy) continue; labRackAt = Time.time + 0.4f;
                var at = LabCase(i, out float face); labRack[i] = Suit.Build(transform, at, face, i); labRack[i].Damage = StageAt(suitHulls[i]); labRack[i].Rest();
            }
        }
        void LabRackAway() { for (int i = 0; i < 8; i++) { if (labRack[i] != null) Destroy(labRack[i].gameObject); labRack[i] = null; } }

        /// Swap suits: the one you had is back in its case, and this is the one you put on.
        void SuitChoose(int i)
        {
            if (i == SuitIs || suitOn || !Built(i)) return; SuitAway(); if (labRack[i] != null) { Destroy(labRack[i].gameObject); labRack[i] = null; }
            SuitIs = Save.suits.worn = i; FindSuitHome(); PutSuit(suitHome, suitHomeYaw); labRackAt = 0;
        }
        void LabTake(int i) { if (suitOn || InPlane || LabBusy) return; SuitChoose(i); LabSuitUp(); }

        void LabWire(bool on)
        {
            foreach (var t in labThings) if (t != null) Destroy(t.gameObject); labThings.Clear(); if (!on) { LabRackAway(); return; } labWired = LabWants; Func<LifeSave, string> mine = s => WingsOpen ? null : BeachHomeUse(s, ManorHome);
            Thing Spot(string id, string title, Vector3 at, Vector3 size, Vector3 stand)
            {
                var d = Flat(at - stand); stand.y = 0; var t = PalmSpot(id, title, at, size, stand, Quaternion.LookRotation(d).eulerAngles.y); t.Seat = stand; labThings.Add(t); return t;
            }
            for (int i = 0; i < 8; i++)
            {
                if (i == SuitIs) continue; var at = LabCase(i, out float face); string name = LabNames[i]; var front = Quaternion.Euler(0, face, 0) * Vector3.forward;
                var spot = Spot("labcase" + i, name, at + front * 0.7f, V3(2, 2.6f, 1.2f), LabFront(at, front)); int which = i;
                if (Built(i)) spot.Add(new Act { Name = "Suit up", Minutes = 0, Blocked = s => InPlane || Deployed || InPrison ? "Not now" : null, OnDone = l => l.LabTake(which) });
                else spot.Add(new Act { Name = "Look at the drawing", Minutes = 0, OnDone = l => l.Hud.Say(name + ". Only a drawing so far.", Hud.Gold, 3) });
            }
            Spot("labbench", "Drawing table", Manor.At(3.5f, -97.6f, Lab.Deck), V3(2.2f, 1.9f, 1.6f), LabNear(Manor.At(3.5f, -95.6f, Lab.Deck)))
                .Add(new Act { Name = "Work on the next suit", Minutes = 45, Main = Need.Fun, Gain = 30, Trains = Skill.Mechanic, Xp = 60, Anim = "pickup", Line = "Lighter. It has to be lighter.", Blocked = mine })
                .Add(new Act { Name = "Paint the suit", Minutes = 0, Blocked = mine, OnDone = l => l.OpenSpray() });
            if (LabInes != null) { var a = LabInes; var to = Quaternion.Euler(0, a.Yaw, 0) * Vector3.forward; Spot("labines", "Ines", a.At + Vector3.up * 0.05f, V3(0.9f, 1.8f, 0.9f), LabNear(a.At + Quaternion.Euler(0, 100, 0) * to * 1.3f)).Add(new Act { Name = "Talk to Ines", Minutes = 0, OnDone = l => l.InesDial() }); }
            for (int i = 0; i < SuitPart.All.Length; i++)
            {
                var p = SuitPart.All[i]; var at = PartStandAt(i); var to = Flat(Manor.At(4, -69) - at).normalized; bool has = PartOn(SuitIs, p.Id); Spot("suitpart" + i, p.Name, at + Vector3.up * 0.1f, V3(1.1f, 2, 1.1f), LabFront(at, to))
                    .Add(new Act { Name = has ? "Take them off the suit" : p.Good + ", " + p.Bad, Minutes = 0, OnDone = l => l.SwapPart(p) });
            }
            Spot("labcars", "The cars", Lab.Round(1), V3(4, 1.7f, 4), LabNear(Lab.Round(1) + Vector3.left * 4)).Add(new Act { Name = "Admire the collection", Minutes = 20, Main = Need.Fun, Gain = 25, Trains = Skill.Mechanic, Xp = 15, Anim = "idle", Line = "One for every kind of Sunday.", Blocked = mine });
        }

        static Vector3 LabFront(Vector3 at, Vector3 front) { for (float d = 1.6f; d < 5; d += 0.2f) if (Lab.Open(at + front * d) && Lab.Open(at + front * (d + 0.3f))) return at + front * (d + 0.3f); return at + front * 3; }
        static Vector3 LabNear(Vector3 p) { for (float r = 0; r < 4; r += 0.4f) for (int a = 0; a < 12; a++) { var q = p + Quaternion.Euler(0, a * 30, 0) * Vector3.forward * r; if (Lab.Open(q)) return q; } return p; }

        Thing LabSuitThing()
        {
            var front = Quaternion.Euler(0, suitHomeYaw, 0) * Vector3.forward; var stand = LabFront(suitHome, front); stand.y = 0; var t = PalmSpot("saltfire", SuitKind.Of(SuitIs).Name, suitHome + front * 0.7f, V3(2, 2.6f, 1.2f), stand, suitHomeYaw + 180); t.Seat = stand;
            t.Add(new Act { Name = "Suit up", Minutes = 0, Blocked = s => !Lab.Yours ? "Not yours" : InPlane || Deployed || InPrison ? "Not now" : null, OnDone = l => l.LabSuitUp() }); return t;
        }

        /// Three cars on their turntables, one at a time so none of them is felt.
        void LabCars(float dt)
        {
            if (labCarNext < 3 && Time.time > labCarAt)
            {
                labCarAt = Time.time + 0.4f; int i = labCarNext++; var prefab = Catalog.Find(new[] { "bl-300sl", "bl-cobra", "bl-countach" }[i]); if (prefab == null) return;
                var h = new GameObject("Lab car").transform; h.SetParent(labRoom.transform, false); h.position = Lab.Round(i) + Vector3.up * 0.005f; h.rotation = Quaternion.Euler(0, 40 + i * 110, 0);
                var m = Instantiate(prefab, h, false); BlenderCar.Dress(m, Shapes.Hex(new[] { "#C9CDD2", "#15306B", "#B3161B" }[i])); Catalog.Fit(h, m.transform, new Vector3(2.0f, 0, 20f), true); labCars[i] = h; Lab.Cars = true;
            }
            for (int i = 0; i < 3; i++) if (labCars[i] != null) { labCars[i].Rotate(0, dt * 5, 0); labRoom.Under(labCars[i].position, 1.5f); }
        }

        // ---------- The arms ----------

        class LabArm { public Transform Base, Lower, Upper, Hand; public Vector3 Ahead, Rest, Tip; public float A1, A2, L1, L2; }
        LabArm[] labArms;

        bool LabArmsReady()
        {
            if (labArms != null) return true; if (labRoom == null || !labRoom.Ready) return false; var list = new LabArm[4];
            for (int i = 0; i < 4; i++)
            {
                var a = new LabArm { Base = labRoom.Piece($"arm{i}.0"), Lower = labRoom.Piece($"arm{i}.1"), Upper = labRoom.Piece($"arm{i}.2"), Hand = labRoom.Piece($"arm{i}.3") }; if (a.Base == null || a.Lower == null || a.Upper == null || a.Hand == null) return false;
                a.Ahead = Flat(Lab.Platform - a.Base.position).normalized; Vector3 p = a.Lower.position, q = a.Upper.position, r = a.Hand.position; a.L1 = (q - p).magnitude; a.L2 = (r - q).magnitude;
                a.A1 = Mathf.Atan2(q.y - p.y, Vector3.Dot(q - p, a.Ahead)) * Mathf.Rad2Deg; a.A2 = Mathf.Atan2(r.y - q.y, Vector3.Dot(r - q, a.Ahead)) * Mathf.Rad2Deg; a.Rest = a.Tip = r + a.Ahead * LabGrip; list[i] = a;
            }
            labArms = list; return true;
        }
        const float LabGrip = 0.36f;

        /// The fingers go to tip, the hand level and pointing the way the arm does. Returns where they got to.
        static Vector3 LabReach(LabArm a, Vector3 tip)
        {
            var s = a.Lower.position; s = new Vector3(a.Base.position.x, s.y, a.Base.position.z); var d = Flat(tip - s); if (d.sqrMagnitude < 0.01f) d = a.Ahead * 0.1f; var ahead = d.normalized; float x = Mathf.Max(0.35f, d.magnitude - LabGrip), y = tip.y - s.y, len = Mathf.Clamp(Mathf.Sqrt(x * x + y * y), 0.5f, a.L1 + a.L2 - 0.01f);
            float up = Mathf.Atan2(y, x) * Mathf.Rad2Deg, in1 = Mathf.Acos(Mathf.Clamp((a.L1 * a.L1 + len * len - a.L2 * a.L2) / (2 * a.L1 * len), -1, 1)) * Mathf.Rad2Deg, t1 = up + in1; float ex = Mathf.Cos(t1 * Mathf.Deg2Rad) * a.L1, ey = Mathf.Sin(t1 * Mathf.Deg2Rad) * a.L1, wx = Mathf.Cos(up * Mathf.Deg2Rad) * len, wy = Mathf.Sin(up * Mathf.Deg2Rad) * len, t2 = Mathf.Atan2(wy - ey, wx - ex) * Mathf.Rad2Deg;
            var turn = Quaternion.FromToRotation(a.Ahead, ahead); if (Vector3.Dot(a.Ahead, ahead) < -0.999f) turn = Quaternion.Euler(0, 180, 0); var side = Vector3.Cross(Vector3.up, a.Ahead);
            a.Base.rotation = turn; a.Lower.rotation = turn * Quaternion.AngleAxis(a.A1 - t1, side); a.Upper.rotation = turn * Quaternion.AngleAxis(a.A2 - t2, side); a.Hand.rotation = turn; return a.Tip = a.Hand.position + ahead * LabGrip;
        }

        void LabArmsRest(float dt) { if (!LabArmsReady()) return; foreach (var a in labArms) if ((a.Tip - a.Rest).sqrMagnitude > 1e-5f) LabReach(a, Vector3.MoveTowards(a.Tip, a.Rest, dt * 1.6f)); }

        /// One trip of one arm: which plates it brings, when it sets off, and what's done where.
        class LabTrip { public int Arm; public float At; public string[] Parts; public Transform[] T; public Vector3[] Home; public Quaternion[] Turn; public List<Renderer> Shapes; public Vector3 Middle, From; public bool On; }
        readonly List<LabTrip> labTrips = new List<LabTrip>(); const float LabCarry = 1.05f; float labLong;

        /// Which arm brings what, feet first. You look west, out of the tunnel: 1 and 2 are in front of you, 0 and 3 behind.
        void LabPlan()
        {
            labTrips.Clear(); if (!LabArmsReady() || suit == null) return; float at = 0.7f;
            void Trip(int arm, float when, params string[] parts)
            {
                var t = new LabTrip { Arm = arm, At = when, Parts = parts, Shapes = new List<Renderer>() }; var ts = new List<Transform>(); foreach (var p in parts) { var x = suit.Piece(p, t.Shapes); if (x != null) ts.Add(x); } if (ts.Count == 0 || t.Shapes.Count == 0) return;
                t.T = ts.ToArray(); t.Home = ts.ConvertAll(x => x.localPosition).ToArray(); t.Turn = ts.ConvertAll(x => x.localRotation).ToArray(); var b = t.Shapes[0].bounds; foreach (var r in t.Shapes) if (r is MeshRenderer) b.Encapsulate(r.bounds); t.Middle = b.center;
                var a = labArms[arm]; var out_ = -a.Ahead; t.From = new Vector3(a.Base.position.x, Lab.Hall + 0.55f, a.Base.position.z) + Quaternion.Euler(0, arm % 2 == 0 ? 62 : -62, 0) * out_ * 1.5f; labTrips.Add(t);
            }
            Trip(1, at, "FootR", "ShinR"); Trip(2, at + 0.25f, "FootL", "ShinL"); Trip(0, at + 0.9f, "ThighR"); Trip(3, at + 1.15f, "ThighL"); Trip(1, at + 1.9f, "Hips");
            Trip(2, at + 2.3f, "ForeArmL"); Trip(3, at + 2.75f, "UpperArmL"); Trip(0, at + 2.6f, "UpperArmR"); Trip(1, at + 3.5f, "ForeArmR"); Trip(2, at + 3.95f, "Chest"); Trip(0, at + 4.4f, "WingR"); Trip(3, at + 4.6f, "WingL"); Trip(1, at + 5.1f, "ShoulderR"); Trip(2, at + 5.55f, "ShoulderL"); Trip(1, at + 6.7f, "Head"); labLong = at + 6.7f + LabCarry + 0.55f;
        }

        /// Everything where it is at time t. forward: they're putting it on. back: the same thing the other way round.
        void LabAssemble(float t, float dt, bool on)
        {
            for (int i = 0; i < 4; i++)
            {
                LabTrip now = null; foreach (var p in labTrips) if (p.Arm == i && t >= p.At - 0.45f && t <= p.At + LabCarry + 0.4f) { now = p; if (t < p.At + LabCarry + 0.1f) break; }
                var a = labArms[i]; if (now == null) { LabReach(a, Vector3.MoveTowards(a.Tip, a.Rest, dt * 3)); continue; }
                var end = now.Middle - Flat(Lab.Platform - a.Base.position).normalized * 0.16f; float q = (t - now.At) / LabCarry; Vector3 want;
                if (q < 0) want = Vector3.Lerp(a.Tip, now.From, 1 - Mathf.Exp(-dt * 12)); else if (q < 1) { float e = q * q * q * (q * (6 * q - 15) + 10); want = Vector3.Lerp(now.From, end, e) + Vector3.up * Mathf.Sin(e * Mathf.PI) * 0.45f; } else want = Vector3.Lerp(end, a.Rest, Mathf.SmoothStep(0, 1, (q - 1.12f) * 2.2f));
                LabReach(a, Vector3.MoveTowards(a.Tip, want, dt * 9 + 0.02f));
            }
            foreach (var p in labTrips)
            {
                float q = (t - p.At) / LabCarry; bool there = q >= 1, seen = q > 0; foreach (var r in p.Shapes) if (r != null && r.enabled != seen) r.enabled = seen; if (!seen) { p.On = false; continue; }
                var a = labArms[p.Arm]; float e = Mathf.Clamp01(q); e = e * e * e * (e * (6 * e - 15) + 10); var off = there ? Vector3.zero : a.Tip + Flat(Lab.Platform - a.Base.position).normalized * 0.16f - p.Middle; var spin = Quaternion.Slerp(Quaternion.Euler(18, (p.Arm % 2 == 0 ? -1 : 1) * 95, 0), Quaternion.identity, Mathf.Clamp01(e * 1.15f)); float big = Mathf.Clamp01(q * 7);
                for (int k = 0; k < p.T.Length; k++)
                {
                    var x = p.T[k]; if (x == null) continue; x.localPosition = p.Home[k]; x.localRotation = p.Turn[k]; if (there) { x.localScale = Vector3.one; continue; }
                    var at = x.position; x.SetPositionAndRotation(p.Middle + spin * (at - p.Middle) + off, spin * x.rotation); x.localScale = Vector3.one * big;
                }
                if (there != p.On)
                {
                    p.On = there; if (there == on)
                    {
                        bool heavy = p.Parts[0] == "Chest" || p.Parts[0] == "Head" || p.Parts[0] == "Hips"; Sfx(heavy ? "impactPlate_heavy_001" : "impactPlate_light_000", heavy ? 0.55f : 0.4f); PlayClip(AirSounds.Clip("under_latch"), heavy ? 0.6f : 0.35f); Haptics.Hit(heavy ? 0.6f : 0.3f);
                        var d = Flat(p.Middle - Lab.Platform); if (d.sqrMagnitude < 0.01f) d = -a.Ahead; Bullets.Burst(p.Middle + d.normalized * 0.12f, d.normalized + Vector3.up * 0.4f, -d.normalized, Bullets.Kind.Metal, heavy ? 0.7f : 0.4f);
                    }
                }
            }
        }

        // ---------- Putting it on, flying out, coming in ----------

        void LabSuitUp()
        {
            if (labRoom == null || !labRoom.Ready || suitOn || InPlane || suit == null || LabBusy) return; if (!Lab.Down) { WearSuit(); return; }
            Hud.Dial?.Close(); Hud.CloseModal(); labDoes = LabDoes.WalkOver; labClock = 0; labLeg = 0; You.WalkTo(Flat(LabWay[0]));
        }
        /// Between the two front arms, then onto the plate.
        static readonly Vector3[] LabWay = { Manor.At(-1.4f, -69), Manor.At(4, -69) };

        void LabDressBegins()
        {
            var p = Lab.Platform; You.ResetAll(); You.Place(new Vector3(p.x, 0, p.z), 270); You.Look.Play("idle"); SuitAway(); suit = Suit.Build(transform, p, 270, SuitIs); suit.Damage = SuitStage; suit.Rest(); LabPlan(); if (labTrips.Count == 0) { labDoes = LabDoes.Nothing; WearSuit(); return; }
            labDoes = LabDoes.Dress; labClock = 0; labSkip = 1; Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; PlayClip(AirSounds.Clip("under_jetlift"), 0.4f); LabAssemble(0, 0.02f, true); if (gunOut) gunOut = false;
        }

        void LabDoing(float dt)
        {
            if (labDoes == LabDoes.Nothing || dt <= 0) return; labClock += dt * labSkip;
            if (labDoes == LabDoes.WalkOver)
            {
                float left = Flat(You.transform.position - LabWay[labLeg]).magnitude; if (left < 0.35f && labLeg == 0) { labLeg = 1; You.WalkTo(Flat(LabWay[1])); return; }
                if (left < 0.25f && labLeg == 1 || labClock > 14) { LabDressBegins(); return; }
                // Pushing the stick calls it off; standing still means the way was barred, and then it's only a step.
                if (Hud.Stick.Value.sqrMagnitude > 0.05f) labDoes = LabDoes.Nothing; else if (!You.Moving && labClock > 0.6f) { if (labLeg == 0) { labLeg = 1; You.Place(Flat(LabWay[0]), 90); You.WalkTo(Flat(LabWay[1])); labClock = 1; } else LabDressBegins(); }
                return;
            }
            if (labDoes == LabDoes.Dress || labDoes == LabDoes.Undress)
            {
                if (suit == null) { labDoes = LabDoes.Nothing; if (labSlim != null) labSlim.Back(); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; return; }
                if (labClock > 0.8f && Input.GetMouseButtonDown(0)) labSkip = 5; bool on = labDoes == LabDoes.Dress; var p = Lab.Platform; You.transform.SetPositionAndRotation(new Vector3(p.x, 0, p.z), Quaternion.Euler(0, 270, 0)); Lab.Put(Lab.Level.Below, p);
                LabAssemble(on ? labClock : labLong - labClock * 1.35f, dt * labSkip * (on ? 1 : 1.35f), on); LabSlim(); LabCamera(on ? labClock / labLong : 1 - labClock * 1.35f / labLong);
                if (on ? labClock > labLong : labClock * 1.35f > labLong) { if (on) LabDressed(); else LabUndressed(); }
            }
        }

        /// Slowly round you, from your feet up to the helmet.
        void LabCamera(float k)
        {
            k = Mathf.SmoothStep(0, 1, Mathf.Clamp01(k)); var p = Lab.Platform; float a = Mathf.Lerp(281, 258, k), high = Mathf.Lerp(0.75f, 1.75f, k), back = Mathf.Lerp(3.5f, 2.2f, k); var look = p + Vector3.up * Mathf.Lerp(0.7f, 1.62f, k); var at = p + Quaternion.Euler(0, a, 0) * Vector3.forward * back + Vector3.up * high;
            Rig.Mode = CameraRig.View.Scope; Rig.Cam.transform.SetPositionAndRotation(at, Quaternion.LookRotation(look - at)); Rig.Cam.fieldOfView = Mathf.Lerp(58, 50, k); Rig.Cam.nearClipPlane = 0.1f; Rig.Focus = p; Rig.Yaw = 270;
        }

        /// Once plates are on, the limb inside them is drawn in, so no clothes poke out between them.
        void LabSlim()
        {
            if (labSlim == null) { if (You.Look == null) return; labSlim = You.gameObject.GetComponent<LabSlimmer>(); if (labSlim == null) labSlim = You.gameObject.AddComponent<LabSlimmer>(); }
            bool On(string part) { foreach (var t in labTrips) if (t.On && Array.IndexOf(t.Parts, part) >= 0) return true; return false; }
            labSlim.Leg[0] = On("ShinL") && On("ThighL"); labSlim.Leg[1] = On("ShinR") && On("ThighR"); labSlim.Arm[0] = On("ForeArmL") && On("UpperArmL"); labSlim.Arm[1] = On("ForeArmR") && On("UpperArmR"); labSlim.Belly = On("Hips") && On("Chest"); labSlim.Head = On("Head");
        }
        LabSlimmer labSlim;

        void LabAllOn() { foreach (var p in labTrips) { for (int k = 0; k < p.T.Length; k++) if (p.T[k] != null) { p.T[k].localPosition = p.Home[k]; p.T[k].localRotation = p.Turn[k]; p.T[k].localScale = Vector3.one; } foreach (var r in p.Shapes) if (r != null) r.enabled = true; } labTrips.Clear(); if (suit != null) { int was = suit.Damage; suit.Damage = 0; suit.Damage = was; } }

        void LabDressed()
        {
            LabAllOn(); labDoes = LabDoes.Nothing; if (labSlim != null) labSlim.Back(); suitInside = !CameraRig.ThirdPerson; WearSuit(); Lab.Put(Lab.Level.Below, Lab.Platform); PlayClip(AirSounds.Clip("under_hiss"), 0.5f); Hud.Say("Hold the arrow to fly out through the tunnel.", Hud.Gold, 5);
        }

        /// The door button by the platform: the arms take it off you. Anywhere else down here you just step out of it.
        bool LabLeave()
        {
            if (!Lab.Down || labRoom == null || !labRoom.Ready || Flat(suitFly.Pos - Lab.Platform).magnitude > 4) return false; LabTakeOff(); return true;
        }

        void LabTakeOff()
        {
            suitFly.Stand(Lab.Platform, 270); LeaveSuitNow(Lab.Platform, 270); Lab.Put(Lab.Level.Below, Lab.Platform); var p = Lab.Platform; You.Place(new Vector3(p.x, 0, p.z), 270); You.Look.Play("idle"); if (suitThing != null) Destroy(suitThing.gameObject); suitThing = null;
            if (suit == null || Flat(suit.transform.position - p).sqrMagnitude > 0.01f) { SuitAway(); suit = Suit.Build(transform, p, 270, SuitIs); suit.Damage = SuitStage; suit.Rest(); } LabPlan(); if (labTrips.Count == 0) { LabUndressed(); return; }
            labDoes = LabDoes.Undress; labClock = 0; labSkip = 1; Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; PlayClip(AirSounds.Clip("under_hiss"), 0.5f); LabAssemble(labLong, 0.02f, false);
        }

        void LabUndressed()
        {
            labTrips.Clear(); labDoes = LabDoes.Nothing; if (labSlim != null) labSlim.Back(); SuitAway(); PutSuit(suitHome, suitHomeYaw); var p = Lab.Platform; You.Place(new Vector3(p.x, 0, p.z), 270); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Focus = p; Rig.Yaw = 270; Rig.Pitch = 22; Rig.Distance = 12; Rig.Snap();
        }

        static Vector3 LabBeside(Vector3 at, float yaw) { at.y = 0; for (float r = 1.5f; r < 5; r += 0.5f) for (int i = 0; i < 12; i++) { var q = at + Quaternion.Euler(0, yaw + (i % 2 == 0 ? 1 : -1) * (i + 1) / 2 * 30, 0) * Vector3.forward * r; if (Lab.Open(q)) return q; } return at; }

        // The way through the tunnel: points, and how fast.
        readonly List<Vector3> labWay = new List<Vector3>(); float labFast, labDone, labFull; float labToldRoom;

        void LabLaunch()
        {
            if (LabBusy) return; var p = suitFly.Pos;
            if (!Lab.InHall(p) || labRoom == null) { if (Time.time > labToldRoom) { labToldRoom = Time.time + 4; Hud.Say("Take off from the hall, below the glass.", Hud.Gold, 3); } return; }
            labWay.Clear(); labWay.Add(p); var m = p - Manor.At(0, 0); if (m.x > 21) labWay.Add(Manor.At(18.5f, -67.8f, 5)); if (m.x > -9) labWay.Add(p + Vector3.up * 1.7f); if (m.x > -9 && Mathf.Abs(m.z + 69) > 0.5f) labWay.Add(Manor.At(-3, -69, 5)); if (m.x > -12) labWay.Add(Manor.At(-12, -69, 5)); labWay.Add(Manor.At(Mathf.Min(-30, m.x - 6), -69, 4.9f)); labWay.Add(Lab.Mouth + new Vector3(0, 2, 0)); labWay.Add(Lab.Mouth + new Vector3(-34, 6, 0));
            labDoes = LabDoes.Launch; labDone = 0; labFast = 0; labFull = LabLength(); labClock = 0; PlayClip(AirSounds.Clip("suit_light"), 0.8f); PlayClip(AirSounds.Clip("suit_launch"), 0.7f); Haptics.Hit(0.7f); SuitDust(p.y, false, 1.4f);
        }

        float LabLength() { float n = 0; for (int i = 1; i < labWay.Count; i++) n += (labWay[i] - labWay[i - 1]).magnitude; return n; }
        /// This far along, with the corners rounded off.
        Vector3 LabAlong(float d)
        {
            Vector3 Sharp(float s) { s = Mathf.Clamp(s, 0, labFull); for (int i = 1; i < labWay.Count; i++) { float l = (labWay[i] - labWay[i - 1]).magnitude; if (s <= l) return Vector3.Lerp(labWay[i - 1], labWay[i], l > 0 ? s / l : 1); s -= l; } return labWay[labWay.Count - 1]; }
            float w = Mathf.Min(1.8f, Mathf.Min(d, labFull - d)); return (Sharp(d - w) + Sharp(d) * 2 + Sharp(d + w) + Sharp(d - w * 0.5f) + Sharp(d + w * 0.5f)) / 6;
        }

        /// The suit flies itself through the rock. True while it does.
        bool LabFlight(float dt)
        {
            var f = suitFly;
            if (labDoes == LabDoes.Nothing)
            {
                if (!f.Aloft) { Lab.Follow(f.Pos); return false; } Lab.Put(Lab.Level.Up, f.Pos); if (!suitDown || labRoom == null || !labRoom.Ready || HoundUp || f.Stagger > 0 || !Lab.Calling(f.Pos, f.Vel)) return false;
                labWay.Clear(); labWay.Add(f.Pos); labWay.Add(Lab.Mouth + new Vector3(-3, 2, 0)); labWay.Add(Manor.At(-30, -69, 4.9f)); labWay.Add(Manor.At(-6, -69, 5)); labWay.Add(Lab.Platform + Vector3.up * 1.7f); labWay.Add(Lab.Platform); labFull = LabLength(); labDone = 0; labFast = Mathf.Clamp(f.Speed, 14, 60); labDoes = LabDoes.Return; suitAiming = false; if (Save.First("suitlabin")) Hud.Say("It knows the way in.", Hud.Gold, 3);
            }
            if (labDoes != LabDoes.Launch && labDoes != LabDoes.Return) return false;
            bool out_ = labDoes == LabDoes.Launch; labClock += dt; float left = labFull - labDone;
            if (out_) labFast = Mathf.MoveTowards(labFast, labDone < 2.5f ? 3.2f : 48, dt * (labDone < 2.5f ? 5 : 21)); else labFast = Mathf.MoveTowards(labFast, Mathf.Clamp(Mathf.Sqrt(2 * 11 * Mathf.Max(0, left - 2)) + 1.3f, 1.3f, 60), dt * 40);
            var was = f.Pos; labDone += labFast * dt; var now = LabAlong(labDone); var v = (LabAlong(Mathf.Min(labDone + 0.4f, labFull)) - LabAlong(Mathf.Max(0, labDone - 0.4f))).normalized * labFast; bool wings = labFast > 17;
            float yaw = Flat(v).sqrMagnitude > 1 ? Quaternion.LookRotation(Flat(v)).eulerAngles.y : f.Yaw; if (!out_ && left < 9) yaw = Mathf.LerpAngle(90, 270, Mathf.SmoothStep(0, 1, 1 - left / 9)); f.Yaw = out_ ? Mathf.MoveTowardsAngle(f.Yaw, yaw, dt * 260) : yaw; f.Pos = now; f.Vel = v; suitYaw = f.Yaw; suitTilt = Mathf.MoveTowards(suitTilt, 0, dt * 40);
            bool rock = now.x > Lab.Mouth.x; Lab.Put(rock ? Lab.Level.Below : Lab.Level.Up, now); f.Thrust = Mathf.MoveTowards(f.Thrust, out_ ? 1 : 0.55f, dt * 4); f.Heat = Mathf.Clamp(f.Heat, 0.1f, 0.6f);
            suit.transform.SetPositionAndRotation(now, Quaternion.Euler(0, f.Yaw, 0)); suit.Now = wings ? Suit.Pose.Cruise : Suit.Pose.Hover; suit.Heat = f.Heat; suit.Thrust = f.Thrust; suit.Pace = wings ? labFast : 0; suit.Climb = wings ? Mathf.Asin(Mathf.Clamp(v.y / Mathf.Max(labFast, 1), -1, 1)) * Mathf.Rad2Deg : 0; suit.Side = 0; suit.Lean = wings ? 0 : out_ ? 16 : -12; suit.Open = wings ? rock ? 0.55f : 1 : 0.3f; suit.Look = suit.LookUp = 0; suit.Aim = 0; suit.Tick(dt);
            flyGround = rock ? Lab.Hall : 0; flyShake = Mathf.Max(flyShake, 0.08f + labFast * 0.006f); flyAir.Follow(f.Pos, f.Vel); if (rock) labRoom.Under(new Vector3(now.x, Lab.Hall, now.z), 0.8f); if (labFast < 6 && rock && UnityEngine.Random.value < dt * 9) SuitPuffs(new Vector3(now.x, Lab.Floor(now), now.z), false, 2, 0.6f, 3);
            LabChase(dt, v); Sky.Dip = Mathf.Clamp(Rig.Cam.transform.position.y / FlyView, 0.004f, 0.4f); SuitSounds(dt); SuitHudTick(dt); flyShake = Mathf.MoveTowards(flyShake, 0, dt * 1.6f);
            if (labDone < labFull - 0.02f) return true;
            labDoes = LabDoes.Nothing; suitCamYaw = suitYaw; suitCamHigh = f.Pos.y; if (out_) { Lab.Put(Lab.Level.Up, f.Pos); f.Throw(f.Pos, v); suitYaw = f.Yaw; suitTilt = 5; return true; }
            f.Stand(Lab.Platform, 270); SuitDown(5, false); LabTakeOff(); return true;
        }

        /// Behind you through the rock, never through its walls.
        void LabChase(float dt, Vector3 v)
        {
            var f = suitFly; var cam = Rig.Cam; var c = cam.transform; float t = Time.time; var jig = new Vector3(Mathf.PerlinNoise(t * 17, 0) - 0.5f, Mathf.PerlinNoise(0, t * 19) - 0.5f, 0) * flyShake * 0.2f;
            if (suitInside) { var look = Quaternion.Euler(-suitTilt + jig.y * 50, f.Yaw + jig.x * 40, 0); c.position = suit.HeadAt + look * new Vector3(0, 0, 0.05f) + jig * 0.4f; c.rotation = look; cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 72, 1 - Mathf.Exp(-dt * 6)); cam.nearClipPlane = 0.08f; Rig.Focus = f.Pos; Rig.Yaw = suitYaw; return; }
            suitCamYaw = Mathf.LerpAngle(suitCamYaw, f.Yaw, 1 - Mathf.Exp(-dt * 7)); var aim = Quaternion.Euler(6, suitCamYaw, 0); var mid = f.Pos + Vector3.up * 1.6f; float back = Mathf.Lerp(3.4f, 5.2f, Mathf.InverseLerp(4, 40, labFast)); suitCamBack = Mathf.Lerp(suitCamBack, back, 1 - Mathf.Exp(-dt * 3)); var want = mid - aim * Vector3.forward * suitCamBack; if (Lab.Down) want = Lab.Fit(mid, want);
            c.position = want + aim * jig * 3; c.rotation = Quaternion.LookRotation(mid + Vector3.up * 0.15f - want); cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, Mathf.Lerp(56, 68, Mathf.InverseLerp(5, 45, labFast)), 1 - Mathf.Exp(-dt * 6)); cam.nearClipPlane = 0.12f; suitCamHigh = f.Pos.y; Rig.Focus = f.Pos; Rig.Yaw = suitYaw;
        }
    }

    /// Draws the body in under the suit's plates while the arms dress you, after the body has been posed for the frame.
    [DefaultExecutionOrder(900)]
    public class LabSlimmer : MonoBehaviour
    {
        public readonly bool[] Leg = new bool[2], Arm = new bool[2]; public bool Belly, Head; readonly Transform[] bones = new Transform[7]; readonly Vector3[] was = new Vector3[7]; Transform root;
        static readonly string[] Names = { "UpperLeg.L", "UpperLeg.R", "UpperArm.L", "UpperArm.R", "Abdomen", "Neck", "Head" };

        void LateUpdate()
        {
            if (root == null) { Find(); if (root == null) return; }
            for (int i = 0; i < 7; i++)
            {
                if (bones[i] == null) continue; float thin = i < 2 ? (Leg[i] ? 0.02f : 1) : i < 4 ? (Arm[i - 2] ? 0.02f : 1) : i == 4 ? (Belly ? 0.72f : 1) : i == 5 ? (Belly && bones[4] != null ? 1 / 0.72f : 1) : Head ? 0.02f : 1;
                bones[i].localScale = i == 4 || i == 5 ? new Vector3(was[i].x * thin, was[i].y, was[i].z * thin) : was[i] * thin;
            }
        }
        void Find() { foreach (var t in GetComponentsInChildren<Transform>()) { int i = System.Array.IndexOf(Names, t.name); if (i >= 0 && bones[i] == null) { bones[i] = t; was[i] = t.localScale; root = t; } } }
        /// The body as it was.
        public void Back() { for (int i = 0; i < 7; i++) if (bones[i] != null) bones[i].localScale = was[i]; Leg[0] = Leg[1] = Arm[0] = Arm[1] = Belly = Head = false; Destroy(this); }
    }
}
