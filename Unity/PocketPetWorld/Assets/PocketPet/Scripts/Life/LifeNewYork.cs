using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// New York's moving parts: the subway you ride, the orange ferry, jumping off the towers with a parachute, the three-card man, the
    /// ball that comes down at midnight and the steam in the streets. The places are in CityNewYork*.cs.
    public partial class Life
    {
        const int SubFare = 3, LeapPay = 1500, MonteBet = 100; float nyDim = 1; Light nyLamp; bool subPaid; readonly List<GameObject> nySteam = new List<GameObject>();
        static readonly Rect NoFloor = new Rect(-99999, -99999, 1, 1);

        void WireNewYork(Abroad.Land land)
        {
            var m = SpotThing(land.Root, "monte", "Slick Eddie, three cards", new Aurelia.DoorSpot { Door = MonteAt, Stand = MonteAt + Vector3.back * 1.9f, Face = 0, Ok = true }, new Vector3(1.4f, 1.8f, 0.8f));
            m.Add(new Act { Name = "Find the queen", Minutes = 1, Main = Need.Fun, Gain = 6, Anim = "idle", Blocked = s => s.monteDay == s.day && s.monteWins < 0 ? "He ran from you today" : monte != null ? "Watch the cards" : CanBuy(s, MonteBet) ? null : "A hundred to play", OnDone = l => l.MonteGo() });
        }

        void NewYorkTick()
        {
            var land = Abroad.Here; if (land == null || land.Id != "newyork" || !land.Built || land.Root == null) { if (nyLamp != null || subs[0] != null || subs[1] != null || ferry != null || baseRun != null && land == null || monteMan != null || ballRoot != null) NewYorkGone(); return; }
            float dt = Time.deltaTime; var me = InCar ? MePos : You.transform.position;
            if (nyLamp == null) { nyLamp = new GameObject("Tunnel light").AddComponent<Light>(); nyLamp.transform.SetParent(land.Root, false); nyLamp.type = LightType.Point; nyLamp.color = Shapes.Hex("#FFF4DC"); nyLamp.range = 26; nyLamp.intensity = 0; nyLamp.shadows = LightShadows.None; }
            if (nySteam.Count == 0 || nySteam[0] == null) { nySteam.Clear(); foreach (var (x, z) in new[] { (-60f, 221f), (20, 221), (-60, 146), (22, 60), (-72, -120), (122, 221) }) { var go = new GameObject("Manhole"); go.transform.SetParent(land.Root, false); go.transform.position = NewYork.N3(x, 0.05f, z); Steam(go.transform); nySteam.Add(go); } }
            foreach (var s in nySteam) { bool near = Flat(s.transform.position - me).sqrMagnitude < 110 * 110; if (s.activeSelf != near) s.SetActive(near); }
            SubTick(land, me, dt); FerryTick(land, me, dt); BaseTick(me, dt); MonteTick(land, me, dt); BallTick(land, me, dt); EyeTick(land, dt);
            bool below = !InCar && baseRun == null && me.y < -3; if (below != CameraRig.Below) CameraRig.Below = below;
            nyDim = Mathf.MoveTowards(nyDim, below ? 0.6f : 1, dt * 0.8f); if (nyDim < 0.999f) { RenderSettings.ambientSkyColor *= nyDim; RenderSettings.ambientEquatorColor *= nyDim; RenderSettings.ambientGroundColor *= nyDim; }
            nyLamp.intensity = Mathf.MoveTowards(nyLamp.intensity, below ? 1.7f : 0, dt * 3); nyLamp.transform.position = me + Vector3.up * 2.05f;
            if (Save.torchUp == 0 && Rooftops.On != null && Rooftops.On == NewYork.Torch) { Save.torchUp = 1; Save[Need.Fun] += 40; GainXp(Skill.Fitness, 30); Sfx("jingle_skill", 0.6f); Toast("They closed this ladder in 1916. You're standing in her torch."); }
        }

        void NewYorkGone()
        {
            for (int i = 0; i < 2; i++) SubDrop(i); if (ferry != null) { Rooftops.Decks.Remove(ferry.Floor); if (ferry.Root != null) Destroy(ferry.Root.gameObject); ferry = null; NyHum("tug", 0); } BaseEnd(); MonteEnd(); if (monteMan != null) Destroy(monteMan.gameObject); if (monteRoot != null) Destroy(monteRoot.gameObject); monteRoot = null;
            if (ballRoot != null) Destroy(ballRoot.gameObject); ballRoot = null; ballWas = -1; foreach (var s in nySteam) if (s != null) Destroy(s); nySteam.Clear(); if (nyLamp != null) Destroy(nyLamp.gameObject); nyLamp = null; nyDim = 1; subPaid = false; CameraRig.Below = false;
        }

        /// The lifts, the trains and the ferry share one loop: only the one that started it may stop it.
        string nyHum; void NyHum(string name, float v) { if (v > 0.001f) { nyHum = name; AirSounds.Ride(name, v); } else if (nyHum == name) { nyHum = null; AirSounds.Ride(name, 0); } }

        // ---------- The subway ----------

        /// One train on its own track. It runs to one end, turns, and runs back, and stops everywhere.
        class SubTrain
        {
            public Transform Root, LeafA, LeafB; public Rooftops.Deck Floor; public float X, Z, V, Dwell, Door, Glide = -1; public int Side, Dir, Next; public bool At, Riding, Out, Told; public Vector3 From, To; public readonly List<Avatar> Riders = new List<Avatar>(); public Avatar Dancer; public bool Tipped; public int Stops;
        }
        readonly SubTrain[] subs = new SubTrain[2];
        const float SubFast = 22, SubStay = 9; SubTrain SubOn { get { foreach (var t in subs) if (t != null && (t.Riding || t.Glide >= 0)) return t; return null; } }

        void SubDrop(int i)
        {
            var t = subs[i]; if (t == null) return; Rooftops.Decks.Remove(t.Floor); if (t.Riding || t.Glide >= 0) { NyHum("metro", 0); You.InAir = false; } if (t.Root != null) Destroy(t.Root.gameObject); subs[i] = null;
        }

        int SubStop(Vector3 me) { if (me.y > -4) return -1; float z = me.z - NewYork.OZ; for (int i = 0; i < 5; i++) if (Mathf.Abs(z - NewYork.StopZ(i)) < NewYork.PlatLong / 2 + 2 && Mathf.Abs(me.x - NewYork.OX - NewYork.LineX) < 6) return i; return -1; }

        void SubTick(Abroad.Land land, Vector3 me, float dt)
        {
            float z = me.z - NewYork.OZ; bool near = !InCar && me.y < 40 && Mathf.Abs(me.x - NewYork.OX - NewYork.LineX) < 45; if (near && me.y > -1) { near = false; for (int i = 0; i < 5; i++) if (Mathf.Abs(z - NewYork.Stops[i] - 6) < 40) near = true; }
            if (SubOn != null) near = true; if (me.y > -0.5f) subPaid = false; if (!near) { for (int i = 0; i < 2; i++) SubDrop(i); return; }
            for (int i = 0; i < 2; i++) if (subs[i] == null || subs[i].Root == null)
            {
                if (subs[i] != null) Rooftops.Decks.Remove(subs[i].Floor); var go = new GameObject("Subway train"); go.transform.SetParent(land.Root, false); var t = subs[i] = new SubTrain { Root = go.transform, X = i == 0 ? NewYork.TrackE : NewYork.TrackW, Side = i == 0 ? -1 : 1, Dir = i == 0 ? 1 : -1 }; NewYork.Train(go.transform, t.Side, out t.LeafA, out t.LeafB); t.Floor = Rooftops.Add(NoFloor, -9000, 1);
                int best = 0; for (int s = 1; s < 5; s++) if (Mathf.Abs(NewYork.StopZ(s) - z) < Mathf.Abs(NewYork.StopZ(best) - z)) best = s; SubSend(t, best, i == 0 ? 200 : 330); SubRiders(t, i); break;      // one a frame
            }
            int stop = SubStop(me); foreach (var t in subs) if (t != null) SubRun(t, me, stop, dt);
        }

        /// Puts a train back in the dark, on its way to this stop.
        void SubSend(SubTrain t, int stop, float back)
        {
            int dir = stop == 0 ? -1 : stop == 4 ? 1 : t == subs[0] ? 1 : -1; t.Dir = dir; t.Next = stop; t.At = false; t.Door = 0; t.V = SubFast * 0.8f; float half = NewYork.CarLong * NewYork.Cars / 2; t.Z = Mathf.Clamp(NewYork.StopZ(stop) - dir * back, NewYork.LineS + half + 1, NewYork.LineN - half - 1); SubPlace(t);
        }

        void SubPlace(SubTrain t)
        {
            t.Root.position = NewYork.N3(t.X, NewYork.PlatY, t.Z + 0.012f * Mathf.Sin(Time.time * 9) * Mathf.Min(1, t.V / 10)); float slide = 0.6f * Mathf.SmoothStep(0, 1, t.Door); t.LeafA.localPosition = Vector3.back * slide; t.LeafB.localPosition = Vector3.forward * slide;
            if (!t.Riding && !(t.Glide >= 0 && !t.Out)) return; float half = NewYork.CarLong * NewYork.Cars / 2 - 0.5f; var c = NewYork.N3(t.X, 0, t.Z); t.Floor.Y = NewYork.PlatY + 0.02f; t.Floor.Area = new Rect(c.x - 0.74f, c.z - half, 1.48f, half * 2); t.Floor.Blocks.Clear();
            for (int car = 0; car < NewYork.Cars; car++) { for (int d = 0; d < 3; d++) t.Floor.Blocks.Add(new Rect(c.x - 0.13f, c.z + NewYork.DoorZ(car, d) + 1.47f, 0.26f, 0.26f)); if (car == 0) continue; float j = c.z + (car - NewYork.Cars / 2f) * NewYork.CarLong; foreach (int e in new[] { -1, 1 }) t.Floor.Blocks.Add(new Rect(e < 0 ? c.x - 0.75f : c.x + 0.36f, j - 0.5f, 0.39f, 1)); }
        }

        /// The people already on it, minding their own business.
        void SubRiders(SubTrain t, int seed)
        {
            string[] who = { "Casual3_Female", "Suit_Male", "Casual_Bald", "OldClassy_Female", "Casual2_Male" }; for (int i = 0; i < 5; i++)
            {
                int car = i < 3 ? 1 + (seed + i) % 2 : i == 3 ? 0 : 3, d = (i + seed) % 2, side = i % 2 == 0 ? 1 : -1; var a = Avatar.Spawn(t.Root, who[(i + seed * 2) % 5], (i + seed) % 5, i + 1, (i * 3 + seed) % 8, (i + 2) % 8, "Rider"); a.transform.localPosition = new Vector3(side * 1.02f, 0.46f + Sim.SitLift, NewYork.DoorZ(car, d) + 2.2f + i * 0.35f); a.transform.localRotation = Quaternion.Euler(0, side > 0 ? -90 : 90, 0); a.Freeze("sitdown"); t.Riders.Add(a);
            }
        }

        void SubRun(SubTrain t, Vector3 me, int stop, float dt)
        {
            float was = t.Z, goal = NewYork.StopZ(t.Next); if (t.At)
            {
                bool hold = t.Glide >= 0; if (!hold) t.Dwell -= dt; t.Door = Mathf.MoveTowards(t.Door, t.Dwell > 1 || hold ? 1 : 0, dt * 1.3f);
                if (t.Dwell <= 0 && t.Door <= 0) { t.At = false; if (t.Next == 0) t.Dir = 1; else if (t.Next == 4) t.Dir = -1; t.Next += t.Dir; t.Told = false; t.Stops++; }
                else if (t.Dwell <= 1.6f && t.Dwell + dt > 1.6f && (t.Riding || stop == t.Next)) { Sfx("impactBell_heavy_000", 0.12f); if (t.Riding) Hud.Say("Stand clear of the closing doors, please.", Hud.Gold, 2.2f); }
            }
            else
            {
                // While you wait, the next one is never far off. It only ever jumps ahead where you can't see it.
                float left = Mathf.Abs(goal - t.Z); if (stop >= 0 && !t.Riding && t.Glide < 0 && Mathf.Abs(t.Z - (me.z - NewYork.OZ)) > 130 && (t.Next != stop || left > 235)) { SubSend(t, stop, t == subs[0] ? 200 : 230); goal = NewYork.StopZ(t.Next); left = Mathf.Abs(goal - t.Z); was = t.Z; }
                t.V = Mathf.Min(t.V + 2.4f * dt, Mathf.Min(SubFast, Mathf.Sqrt(2 * 2.2f * left) + 0.2f)); t.Z = Mathf.MoveTowards(t.Z, goal, t.V * dt);
                if (t.Riding && !t.Told && left < 260 && t.V > 6) { t.Told = true; bool last = t.Next == 0 || t.Next == 4; Hud.Say("Next stop: " + NewYork.StopNames[t.Next] + "." + (last ? " End of the line. This train turns around." : ""), Hud.Gold, 3.4f); }
                if (Mathf.Abs(goal - t.Z) < 0.01f) { t.Z = goal; t.V = 0; t.At = true; t.Dwell = SubStay; if (t.Riding || stop == t.Next) { Sfx("car_door_b", 0.3f); if (t.Riding) { Hud.Say(NewYork.StopNames[t.Next], Color.white, 2.4f); Save.subRides++; } } }
            }
            SubPlace(t); float loud = Mathf.Clamp01(t.V / SubFast); if (t.Riding) NyHum("metro", 0.25f + loud * 0.75f); else if (SubOn == null && stop >= 0 && (t == subs[0] || subs[0] == null || Mathf.Abs(subs[0].Z - z0(me)) > Mathf.Abs(t.Z - z0(me)))) NyHum("metro", loud * Mathf.InverseLerp(150, 20, Mathf.Abs(t.Z - z0(me)))); else if (SubOn == null && stop < 0 && t == subs[0]) NyHum("metro", 0);
            float z0(Vector3 p) => p.z - NewYork.OZ;
            if (t.Glide >= 0)
            {
                t.Glide = Mathf.Min(1, t.Glide + dt * 1.9f / Mathf.Max(0.5f, Flat(t.To - t.From).magnitude)); var p = Vector3.Lerp(t.From, t.To, t.Glide); You.InAir = true; You.transform.position = upLast = p; You.Look.Play("walk", false, true); var d = Flat(t.To - t.From); if (d.sqrMagnitude > 0.01f) You.transform.rotation = Quaternion.Slerp(You.transform.rotation, Quaternion.LookRotation(d), dt * 8); if (t.Glide < 1) return;
                t.Glide = -1; You.InAir = false; You.Look.Play("idle"); Rooftops.Aloft = true;
                if (!t.Out) { t.Riding = true; Rooftops.On = t.Floor; if (Save.First("subway")) Toast("The 1 train. Stand, walk through the cars, and step out wherever it stops."); SubShow(t); }
                else { t.Riding = false; Rooftops.On = NewYork.Plats[t.Next]; t.Floor.Area = NoFloor; t.Dwell = Mathf.Max(t.Dwell, 2.2f); if (t.Dancer != null) Destroy(t.Dancer.gameObject); t.Dancer = null; t.Out = false; Save[Need.Fun] += 4; }
                return;
            }
            bool open = t.At && t.Door > 0.85f && t.Dwell > 1.2f; float edge = NewYork.OX + t.X + t.Side * 1.42f;
            if (t.Riding)
            {
                if (Rooftops.On != t.Floor) { t.Riding = false; t.Floor.Area = NoFloor; NyHum("metro", 0); return; }      // taken off it: a flight home, the hospital
                var to = me; to.z += t.Z - was; to.y = t.Floor.Y; You.transform.position = upLast = to; me = to; SubDance(t, me);
                if (!open || !Walks(t.Side)) return; float dz = SubDoorBy(t, me.z, 0.75f); if (float.IsNaN(dz) || (me.x - NewYork.OX - t.X) * t.Side < 0.3f) return; SubStep(t, me, new Vector3(NewYork.OX + NewYork.LineX - t.Side * 3.12f, NewYork.PlatY, dz), true);
            }
            else if (stop >= 0 && stop == t.Next && SubOn == null && open && t.Dwell > 1.6f && Mathf.Abs(me.x - edge) < 1.15f && Walks(-t.Side))
            {
                float dz = SubDoorBy(t, me.z, 0.8f); if (float.IsNaN(dz)) return; if (!subPaid) { subPaid = true; if (CanBuy(Save, SubFare)) Spend(SubFare, "Subway fare"); else Hud.Say("You ducked under the turnstile. Nobody looked up.", Hud.Gold, 2.6f); }
                SubStep(t, me, new Vector3(NewYork.OX + t.X + t.Side * 0.2f, NewYork.PlatY + 0.02f, dz), false);
            }
            bool Walks(int way) => You.Moving && !You.OnPath && You.Current == null && !Leaping && You.Heading.normalized.x * way > 0.55f;
        }

        static float SubDoorBy(SubTrain t, float z, float within) { float best = float.NaN; for (int c = 0; c < NewYork.Cars; c++) for (int d = 0; d < 3; d++) { float at = NewYork.OZ + t.Z + NewYork.DoorZ(c, d); if (Mathf.Abs(at - z) < within) best = at; } return best; }

        void SubStep(SubTrain t, Vector3 from, Vector3 to, bool outOf) { if (Speed == 0) SetSpeed(1); gunOut = false; from.y = to.y; t.From = from; t.To = to; t.Out = outOf; t.Glide = 0; }

        /// Every third ride somebody shouts "Showtime".
        void SubShow(SubTrain t)
        {
            if ((Save.subRides + Save.day) % 3 != 1) return; float z = You.transform.position.z - NewYork.OZ - t.Z; t.Tipped = false; t.Dancer = Avatar.Spawn(t.Root, "Casual2_Male", 3, 2, 5, 1, "Showtime"); t.Dancer.transform.localPosition = new Vector3(0, 0, Mathf.Clamp(z + (z > 0 ? -3.4f : 3.4f), -30, 30)); t.Dancer.transform.localRotation = Quaternion.Euler(0, z > 0 ? 0 : 180, 0); t.Dancer.Play("victory", false, true); NpcLine(t.Dancer, "What time is it? Showtime!", 3.5f);
        }
        void SubDance(SubTrain t, Vector3 me)
        {
            var d = t.Dancer; if (d == null) return; if (Time.time % 5 < Time.deltaTime) d.Play(new[] { "jump", "roll", "victory" }[(int)(Time.time / 5) % 3], false, true); if (t.Tipped || Hud.Busy || (d.transform.position - me).magnitude > 3) return;
            JobButton("money-with-wings", () => { if (t.Tipped || t.Dancer == null) return; t.Tipped = true; if (CanBuy(Save, 5)) Spend(5, "Tip on the train"); Save[Need.Fun] += 12; Save[Need.Social] += 8; NpcLine(t.Dancer, "Respect. Get home safe, everybody.", 3); });
        }

        // ---------- The orange ferry ----------

        class LibertyBoat { public Transform Root; public Rooftops.Deck Floor; public float S, V, Wait = 12, Glide = -1; public bool South, Riding, Out; public Vector3 From, To; }
        LibertyBoat ferry; const float FerryPace = 7.5f, FerryDeck = 0.12f;

        void FerryTick(Abroad.Land land, Vector3 me, float dt)
        {
            float far = Mathf.Min(Flat(me - NewYork.FerryN).magnitude, Flat(me - NewYork.FerryS).magnitude); if (ferry == null || ferry.Root == null)
            {
                if (ferry != null) { Rooftops.Decks.Remove(ferry.Floor); ferry = null; } if (far > 260) return; var go = new GameObject("Liberty ferry"); go.transform.SetParent(land.Root, false); FerryDraw(go.transform); ferry = new LibertyBoat { Root = go.transform, Floor = Rooftops.Add(NoFloor, -9000, 1), South = (me - NewYork.FerryN).sqrMagnitude > (me - NewYork.FerryS).sqrMagnitude }; ferry.S = ferry.South ? 1 : 0;
            }
            var f = ferry; if (far > 420 && !f.Riding) { Rooftops.Decks.Remove(f.Floor); Destroy(f.Root.gameObject); ferry = null; NyHum("tug", 0); return; }
            float len = (NewYork.FerryS - NewYork.FerryN).magnitude, was = f.S; int end = f.S <= 0 ? 0 : f.S >= 1 ? 1 : -1; var gateN = NewYork.FerryN + Vector3.forward * 15.6f; var gateS = NewYork.FerryS + Vector3.back * 15.6f; bool atN = Flat(me - gateN).magnitude < 26, atS = Flat(me - gateS).magnitude < 26, waits = !f.Riding && f.Glide < 0 && (end == 0 && atS || end == 1 && atN);
            if (end >= 0 && f.V <= 0) { if (f.Glide < 0) f.Wait -= dt * (waits ? 4 : 1); if (f.Wait <= 0) { f.V = 0.1f; f.South = end == 1; if (f.Riding || waits) AirSounds.Under("tug", 0.3f); } }
            else { float left = (f.South ? f.S : 1 - f.S) * len; f.V = Mathf.Min(f.V + dt * 0.9f, Mathf.Min(f.Riding ? FerryPace : FerryPace * 1.5f, Mathf.Sqrt(2 * 0.8f * left) + 0.12f)); f.S = Mathf.MoveTowards(f.S, f.South ? 0 : 1, f.V * dt / len); if (f.S <= 0 || f.S >= 1) { f.V = 0; f.Wait = 14; if (f.Riding) { Save[Need.Fun] += 10; Hud.Say(f.S >= 1 ? "Liberty Island. Boats back to Manhattan all day." : "Battery Park. Watch your step.", Hud.Gold, 3); } } }
            var c = Vector3.Lerp(NewYork.FerryN, NewYork.FerryS, f.S); float bob = Mathf.Sin(Time.time * 0.9f) * 0.012f * Mathf.Min(1, f.V); f.Root.SetPositionAndRotation(c + Vector3.up * bob, Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 0.7f) * 0.35f * Mathf.Min(1, f.V / 3)));
            if (f.Riding || f.Glide >= 0 && !f.Out) { f.Floor.Y = FerryDeck; f.Floor.Area = new Rect(c.x - 4.3f, c.z - 14.3f, 8.6f, 28.6f); f.Floor.Blocks.Clear(); foreach (int e in new[] { -1, 1 }) { f.Floor.Blocks.Add(new Rect(c.x + e * 1.2f - 0.6f, c.z - 7.2f, 1.2f, 14.4f)); foreach (float pz in new[] { -9f, 0, 9 }) f.Floor.Blocks.Add(new Rect(c.x + e * 3.9f - 0.25f, c.z + pz - 0.25f, 0.5f, 0.5f)); foreach (int s in new[] { -1, 1 }) f.Floor.Blocks.Add(new Rect(e < 0 ? c.x - 4.4f : c.x + 3.3f, s < 0 ? c.z - 14.4f : c.z + 12.2f, 1.1f, 2.2f)); } }
            if (SubOn == null) NyHum("tug", f.Riding || Flat(me - c).magnitude < 60 ? Mathf.Clamp01(0.15f + f.V / FerryPace * 0.5f) * Mathf.InverseLerp(60, 16, f.Riding ? 0 : Flat(me - c).magnitude) : 0);
            if (f.Glide >= 0)
            {
                f.Glide = Mathf.Min(1, f.Glide + dt * 1.9f / Mathf.Max(0.5f, Flat(f.To - f.From).magnitude)); var p = Vector3.Lerp(f.From, f.To, f.Glide); You.InAir = true; You.transform.position = upLast = p; You.Look.Play("walk", false, true); var d = Flat(f.To - f.From); if (d.sqrMagnitude > 0.01f) You.transform.rotation = Quaternion.Slerp(You.transform.rotation, Quaternion.LookRotation(d), dt * 8); if (f.Glide < 1) return;
                f.Glide = -1; You.InAir = false; You.Look.Play("idle"); if (!f.Out) { f.Riding = true; Rooftops.On = f.Floor; Rooftops.Aloft = true; f.Wait = Mathf.Min(f.Wait, 5); if (Save.First("ladyferry")) Toast("Free, and the best view in the city. Stay on deck for her."); } else { f.Riding = false; f.Out = false; Rooftops.On = null; Rooftops.Aloft = false; f.Floor.Area = NoFloor; f.Wait = 9; } return;
            }
            if (f.Riding) { if (Rooftops.On != f.Floor) { f.Riding = false; f.Floor.Area = NoFloor; return; } me += Vector3.Lerp(NewYork.FerryN, NewYork.FerryS, f.S) - Vector3.Lerp(NewYork.FerryN, NewYork.FerryS, was); me.y = FerryDeck; You.transform.position = upLast = me; }
            end = f.S <= 0 ? 0 : f.S >= 1 ? 1 : -1; if (end < 0 || f.V > 0 || InCar || !You.Moving || You.OnPath || You.Current != null || Leaping) return; int way = end == 0 ? 1 : -1; float gz = end == 0 ? gateN.z : gateS.z, run = You.Heading.normalized.z * way, off = Mathf.Abs(me.x - gateN.x);
            if (f.Riding && run > 0.55f && off < 3 && (me.z - c.z) * way > 13.4f) FerryStep(f, me, new Vector3(me.x, 0, gz + way * 1.2f), true); else if (!f.Riding && SubOn == null && run < -0.55f && off < 3 && Mathf.Abs(me.y) < 1 && (me.z - c.z) * way > 14 && (me.z - c.z) * way < 17) FerryStep(f, me, new Vector3(Mathf.Clamp(me.x, c.x - 2.6f, c.x + 2.6f), FerryDeck, c.z + way * 12.6f), false);
        }

        void FerryStep(LibertyBoat f, Vector3 from, Vector3 to, bool outOf) { if (Speed == 0) SetSpeed(1); gunOut = false; f.From = from; f.To = to; f.Out = outOf; f.Glide = 0; }

        static void FerryDraw(Transform root)
        {
            Material C(string h, float s = 0.35f) => Shapes.Mat(Shapes.Hex(h), s); var orange = C("#E8702A"); var deckM = PocketPet.Surf.Get("concrete", "#6E7276", 1) ?? C("#6E7276"); var white = C("#EFEDE6"); var glass = Town.Fit.HouseGlass; var dark = C("#22262C"); var wood = PocketPet.Look.Wood("#A8743E"); var glow = Shapes.Glow(Shapes.Hex("#FFF2D0")); var k = new Kit();
            void B(Material m, float x0, float x1, float y0, float y1, float z0, float z1) => k.Box(m, new Vector3((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), new Vector3(x1 - x0, y1 - y0, z1 - z0), 0, 0.5f, true, true);
            // The hull: the same at both ends, because it never turns round.
            var o = new[] { new Vector2(3.4f, -15), new Vector2(4.4f, -12), new Vector2(4.8f, -8), new Vector2(4.8f, 8), new Vector2(4.4f, 12), new Vector2(3.4f, 15), new Vector2(-3.4f, 15), new Vector2(-4.4f, 12), new Vector2(-4.8f, 8), new Vector2(-4.8f, -8), new Vector2(-4.4f, -12), new Vector2(-3.4f, -15) };
            for (int i = 0; i < o.Length; i++) { var a = o[i]; var b = o[(i + 1) % o.Length]; Vector3 V(Vector2 p, float y, float s = 1) => new Vector3(p.x * s, y, p.y * s); k.Face(orange, V(b, -2.6f, 0.94f), V(b, FerryDeck), V(a, FerryDeck), V(a, -2.6f, 0.94f), Vector2.one * 0.2f); k.Tri(deckM, new Vector3(0, FerryDeck, 0), V(b, FerryDeck), V(a, FerryDeck), Vector2.zero, b * 0.3f, a * 0.3f); if (i == 5 || i == 11) continue; foreach (float y in new[] { 0.45f, 0.8f, 1.12f }) k.Tube(white, V(a, FerryDeck + y), V(b, FerryDeck + y), 0.03f, 5, false); int n = Mathf.Max(1, Mathf.RoundToInt((b - a).magnitude / 1.6f)); for (int j = 0; j <= n; j++) { var p = Vector2.Lerp(a, b, j / (float)n); k.Tube(white, V(p, FerryDeck), V(p, FerryDeck + 1.12f), 0.035f, 5); } k.Tube(dark, V(a, -0.25f, 1.01f), V(b, -0.25f, 1.01f), 0.14f, 6, false); }
            // Open sides, long benches down the middle, a roof on posts.
            foreach (int e in new[] { -1, 1 }) { foreach (float z in new[] { -9f, 0, 9 }) k.Cyl(orange, new Vector3(e * 3.9f, FerryDeck, z), 0.13f, 2.9f, 8); for (int i = 0; i < 4; i++) { float z = -5.4f + i * 3.6f; B(wood, e * 1.2f - 0.5f, e * 1.2f + 0.5f, FerryDeck + 0.4f, FerryDeck + 0.47f, z - 1.6f, z + 1.6f); B(wood, e * 0.72f - 0.03f, e * 0.72f + 0.03f, FerryDeck + 0.47f, FerryDeck + 0.95f, z - 1.6f, z + 1.6f); foreach (int j in new[] { -1, 1 }) B(dark, e * 1.2f - 0.4f, e * 1.2f + 0.4f, FerryDeck, FerryDeck + 0.4f, z + j * 1.3f - 0.05f, z + j * 1.3f + 0.05f); } }
            B(white, -4.7f, 4.7f, 3, 3.1f, -10.6f, 10.6f); B(orange, -4.8f, 4.8f, 3.1f, 3.45f, -10.8f, 10.8f); for (int i = 0; i < 6; i++) B(glow, -0.12f, 0.12f, 2.95f, 3, -9 + i * 3.6f - 0.6f, -9 + i * 3.6f + 0.6f);
            // Upstairs: a cabin all windows, a wheelhouse at each end, a stack in the middle.
            B(orange, -3.7f, 3.7f, 3.45f, 4.3f, -8, 8); B(glass, -3.62f, 3.62f, 4.3f, 5.35f, -7.9f, 7.9f); foreach (int e in new[] { -1, 1 }) for (int i = 0; i <= 8; i++) B(orange, e * 3.66f - 0.06f, e * 3.66f + 0.06f, 4.3f, 5.35f, -8 + i * 2 - 0.09f, -8 + i * 2 + 0.09f); B(orange, -3.8f, 3.8f, 5.35f, 5.8f, -8.1f, 8.1f);
            foreach (int e in new[] { -1, 1 }) { float z = e * 5.6f; B(orange, -1.6f, 1.6f, 5.8f, 6.6f, z - 1.4f, z + 1.4f); B(glass, -1.55f, 1.55f, 6.6f, 7.6f, z - 1.35f, z + 1.35f); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) B(orange, a * 1.55f - 0.07f, a * 1.55f + 0.07f, 6.6f, 7.6f, z + b * 1.35f - 0.07f, z + b * 1.35f + 0.07f); B(white, -1.8f, 1.8f, 7.6f, 7.78f, z - 1.6f, z + 1.6f); k.Tube(white, new Vector3(0, 7.78f, z), new Vector3(0, 10, z), 0.05f, 5); k.Dome(e > 0 ? Shapes.Glow(Color.green) : Shapes.Glow(Color.red), new Vector3(0, 10, z), 0.12f, 0.16f, 8, 3); }
            k.Cyl(orange, new Vector3(0, 5.8f, 0), 1.05f, 3, 16); k.Cyl(dark, new Vector3(0, 8.8f, 0), 1.08f, 0.6f, 16); foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 3; i++) k.Tube(white, new Vector3(e * 4.86f, 3.28f, -7 + i * 7), new Vector3(e * 4.98f, 3.28f, -7 + i * 7), 0.42f, 14);
            k.Build(root, "Ferry", true, true); foreach (int e in new[] { -1, 1 }) Jet.Letters(root, new Vector3(e * 3.86f, 3.87f, 0), e * 90, "LIBERTY ISLAND", "#F6F1E4", 9, 0.62f);
            string[] who = { "Casual2_Female", "OldClassy_Male", "Casual_Male" }; for (int i = 0; i < 3; i++) { int e = i % 2 == 0 ? 1 : -1; var a = Avatar.Spawn(root, who[i], i + 1, i + 2, i + 3, i + 1, "Sightseer"); a.transform.localPosition = new Vector3(e * 1.28f, FerryDeck + 0.47f + Sim.SitLift, -4 + i * 3.4f); a.transform.localRotation = Quaternion.Euler(0, e * 90, 0); a.Freeze("sitdown"); }
        }

        // ---------- Off the tops of the towers ----------

        class BaseRun { public Vector3 At, V, Push; public float Yaw, Full, Clock, Swing, Lean, Drop; public bool Open, Glide; public Transform Wing; }
        BaseRun baseRun; bool BaseHold(Vector3 push, bool run, float dt) { if (baseRun == null) return false; baseRun.Push = push; return true; }

        /// Any roof more than twenty-five meters up, near its edge: the pack is on your back.
        void BaseTick(Vector3 me, float dt)
        {
            if (baseRun != null) { BaseFly(dt); return; }
            var on = Rooftops.On; if (on == null || on.Y < 25 || InCar || Hud.Busy || ScoreOn || OnLadder || Leaping || gunOut || You.InAir || NoLeap(on) || !NewYork.Leaps.Contains(on) && !on.Mapped) return; Vector3 way;
            if (on.Mapped) way = You.transform.forward; else { var a = on.Area; float w = me.x - a.xMin, e = a.xMax - me.x, s = me.z - a.yMin, n = a.yMax - me.z, least = Mathf.Min(Mathf.Min(w, e), Mathf.Min(s, n)); if (TowerCity.LeapDecks != null && TowerCity.LeapDecks.Contains(on)) { way = Flat(me - new Vector3(a.center.x, 0, a.center.y)); if (way.magnitude < a.width * 0.32f) return; way = way.normalized; } else { if (least > 2) return; way = least == w ? Vector3.left : least == e ? Vector3.right : least == s ? Vector3.back : Vector3.forward; } }
            if (Save.First("basejump")) Hud.Say("There's a parachute in your bag. Tap it when you've got the nerve.", Hud.Gold, 4); if (on == Rio.Ramp) JobButton("parachute", GliderGo, 1, Hud.Gold); else JobButton("parachute", () => BaseGo(way));
        }

        static (Vector3 at, string name) LeapNear(Vector3 at) { var best = TowerCity.LeapRings[0]; foreach (var q in TowerCity.LeapRings) if (Flat(q.at - at).sqrMagnitude < Flat(best.at - at).sqrMagnitude) best = q; return best; }
        bool NoLeap(Rooftops.Deck on) => ferry != null && on == ferry.Floor || abra != null && on == abra.Floor;

        void BaseGo(Vector3 way)
        {
            if (baseRun != null || Rooftops.On == null) return; if (Speed == 0) SetSpeed(1); var at = You.transform.position; You.ResetAll(); gunOut = false; Rooftops.On = null; Rooftops.Aloft = true; float yaw = Quaternion.LookRotation(way).eulerAngles.y;
            baseRun = new BaseRun { At = at + way * 2.2f + Vector3.up * 1.4f, V = way * 7 + Vector3.up * 2.4f, Yaw = yaw, Drop = at.y }; You.Mover = BaseHold; You.InAir = true; You.Look.Freeze("jump"); Rig.Yaw = yaw; Rig.ShoulderPitch = 34; Sfx("cloth1", 0.6f); Haptics.Hit(0.6f); MakeCanopy();
        }

        void BaseOpen()
        {
            var b = baseRun; if (b == null || b.Open) return; b.Open = true; b.Swing = 30; b.Wing = new GameObject("Parachute").transform; b.Wing.SetParent(You.transform, false); b.Wing.gameObject.AddComponent<MeshFilter>().sharedMesh = canopy; b.Wing.gameObject.AddComponent<MeshRenderer>().material = new Material(Shapes.Mat(Shapes.Hex("#E8542A"), 0.25f));
            var strings = new GameObject("Lines"); strings.transform.SetParent(b.Wing, false); strings.AddComponent<MeshFilter>().sharedMesh = canopyLines; strings.AddComponent<MeshRenderer>().sharedMaterial = FM("#E9E6DC", 0.1f); b.Wing.localScale = new Vector3(0.08f, 0.9f, 0.3f); PlayClip(CarSound.Any("thud"), 0.6f); Haptics.Hit(0.9f); Rig.ShoulderPitch = 14;
        }

        /// How high what's under this spot is: a tower, a filed roof, a roof seen from above, or the street.
        float BaseFloor(Vector3 p, out Rooftops.Deck deck)
        {
            float y = Abroad.H(p.x, p.z); deck = Rooftops.Under(p, p.y + 1.2f); if (deck != null && deck.Y > y) y = deck.Y; else deck = null; var q = new Vector2(p.x, p.z);
            foreach (var (r, top) in NewYork.Towers) if (top > y && top < p.y + 1.2f && r.Contains(q)) { y = top; deck = Rooftops.Found; }
            if (RoofMap.Knows(p, 1, 6)) { float h = RoofMap.Floor(p); if (h > y + 0.4f && h < p.y + 1.2f) { y = h; deck = Rooftops.Found; } } return y;
        }

        bool BaseWall(Vector3 p) { var q = new Vector2(p.x, p.z); foreach (var (r, top) in NewYork.Towers) if (top > p.y + 1.2f && r.Contains(q)) return true; if (RoofMap.Knows(p, 1, 6)) { float h = RoofMap.At(p); if (h > p.y + 1.2f && h < p.y + 60) return true; } return p.y < 8 && Abroad.Here.Hit(q, p.y + 1); }

        void BaseFly(float dt)
        {
            var b = baseRun; if (InCar || dying || You.Mover != BaseHold || (You.transform.position - b.At).magnitude > 8 && b.Clock > 0) { BaseEnd(); return; }
            b.Clock += dt; float floor = BaseFloor(b.At, out _), high = b.At.y - floor; if (high < 45) RoofMap.Look(b.At); if (!b.Open && b.Clock > 0.5f && high < Mathf.Max(38, -b.V.y * 1.5f)) BaseOpen();
            var way = Quaternion.Euler(0, b.Yaw, 0); var local = Quaternion.Inverse(Quaternion.Euler(0, Rig.Yaw, 0)) * b.Push; var stick = Vector2.ClampMagnitude(new Vector2(local.x, local.z), 1); Vector3 want; float quick;
            if (!b.Open) { b.Yaw += stick.x * 55 * dt; want = way * new Vector3(0, 0, 6 + Mathf.Max(0, stick.y) * 16); want.y = -52; quick = 0.3f; }
            else { b.Full = Mathf.MoveTowards(b.Full, 1, dt / 1.5f); b.Lean = Mathf.Lerp(b.Lean, stick.x, 1 - Mathf.Exp(-dt * 3)); b.Yaw += b.Lean * 62 * dt * b.Full; float brake = Mathf.Max(0, -stick.y), dive = Mathf.Max(0, stick.y); want = way * new Vector3(0, 0, Mathf.Lerp(10.5f + dive * 4, 4.5f, brake)); want.y = -Mathf.Lerp(5.6f + dive * 5 + Mathf.Abs(b.Lean) * 2.5f, high < 12 ? 1.7f : 3.6f, brake); want.y = Mathf.Lerp(-46, want.y, Mathf.Pow(b.Full, 0.6f)); quick = 0.6f + b.Full * 1.8f; if (b.Glide) { want = way * new Vector3(0, 0, Mathf.Lerp(13 + dive * 10, 7.5f, brake)); want.y = -Mathf.Lerp(1.45f + dive * 3.2f + Mathf.Abs(b.Lean) * 0.8f, high < 8 ? 1 : 1.9f, brake); } }
            b.V = Vector3.Lerp(b.V, want, 1 - Mathf.Exp(-dt * quick)); var next = b.At + b.V * dt;
            if (b.Clock > 0.25f && (BaseWall(next) || BaseWall(next + Flat(b.V).normalized * 1.4f))) { next = new Vector3(b.At.x, next.y, b.At.z) - Flat(b.V).normalized * 3 * dt; b.Yaw += 95 * dt * (b.Lean < 0 ? -1 : 1); b.V = new Vector3(-b.V.x * 0.25f, b.V.y, -b.V.z * 0.25f); Haptics.Hit(0.3f); }
            floor = BaseFloor(new Vector3(next.x, b.At.y, next.z), out var deck); b.At = next; b.Swing = Mathf.Lerp(b.Swing, 2.5f, dt * 0.8f); var t = You.transform;
            var lean = b.Open ? Quaternion.Euler(Mathf.Sin(b.Clock * 1.9f) * b.Swing * 0.4f + stick.y * 6, b.Yaw, -b.Lean * 22 + Mathf.Sin(b.Clock * 1.5f) * b.Swing * 0.5f) : Quaternion.Euler(Mathf.Lerp(10, 62, b.Clock / 1.4f), b.Yaw, -stick.x * 18); t.SetPositionAndRotation(b.At, Quaternion.Slerp(t.rotation, lean, 1 - Mathf.Exp(-dt * 5))); upLast = b.At; You.InAir = true; Rooftops.Aloft = true; Rooftops.On = null; if (You.Look.Current != "jump") You.Look.Freeze("jump");
            if (b.Glide) { t.rotation = Quaternion.Euler(b.At.y - floor < 6 ? 20 : 74, b.Yaw, -b.Lean * 24); if (b.Wing != null) b.Wing.SetPositionAndRotation(b.At + Vector3.up * 0.4f, Quaternion.Euler(-b.V.y * 1.5f, b.Yaw, -b.Lean * 26)); } else if (b.Wing != null) b.Wing.localScale = new Vector3(Mathf.SmoothStep(0.08f, 1, b.Full), Mathf.Lerp(0.9f, 1, b.Full), Mathf.Lerp(0.3f, 1, b.Full)); eyesBack = CameraRig.Clock + 0.2f; Rig.Yaw = Mathf.LerpAngle(Rig.Yaw, b.Yaw, 1 - Mathf.Exp(-dt * 2.4f)); AirSounds.Ride("slide", Mathf.InverseLerp(4, 52, b.V.magnitude) * 0.7f);
            if (!b.Open) JobButton("parachute", BaseOpen, Mathf.Clamp01(1 - (high - 38) / 120), high < 80 ? Hud.Coral : Hud.Mint); if (b.At.y <= floor + 0.05f && b.V.y < 0) BaseLand(floor, deck);
        }

        void BaseLand(float floor, Rooftops.Deck deck)
        {
            var b = baseRun; var at = b.At; at.y = floor; bool hard = -b.V.y > 9, wet = deck == null && Abroad.Here.OnWater(new Vector2(at.x, at.z)); float yaw = b.Yaw, fell = b.Drop - floor; if (b.Wing != null && b.Glide) { b.Wing.SetPositionAndRotation(at + Vector3.up * 0.2f - Quaternion.Euler(0, yaw, 0) * Vector3.forward * 1.5f, Quaternion.Euler(-6, yaw, 4)); Destroy(b.Wing.gameObject, 40); b.Wing = null; } if (b.Wing != null) { b.Wing.SetParent(Abroad.Here.Root, true); StartCoroutine(ClothDown(b.Wing, wet)); b.Wing = null; }
            BaseEnd(); if (wet) AirSounds.Under("splash", 0.7f); PlayClip(CarSound.Any("thud"), hard ? 0.8f : 0.35f); Haptics.Hit(hard ? 1 : 0.4f);
            if (deck != null) { if (deck == Rooftops.Found) deck.Y = floor; You.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); Rooftops.On = deck; Rooftops.Aloft = true; }
            else { Rooftops.On = null; Rooftops.Aloft = false; You.Place(BaseSpot(at), yaw); } upLast = You.transform.position; Rig.Yaw = yaw; if (hard) Save.hp = Mathf.Max(20, Save.hp - 25);
            var (ring, park) = LeapNear(at); float off = Flat(at - ring).magnitude; int score = deck != null || wet || off > 30 ? 0 : Mathf.Clamp(Mathf.RoundToInt(100 - Mathf.Max(0, off - 1) * 3.2f), 1, 100); Save[Need.Fun] += 22; GainXp(Skill.Fitness, 16);
            if (score == 0) { Hud.Say(wet ? TowerCity.LeapWet : deck != null ? "That's somebody's roof. The pack is folded: you can go again from the edge." : Mathf.RoundToInt(fell) + " meters. The painted ring at " + park + " is where they pay you.", Hud.Gold, 4.5f); return; }
            bool best = score > Save.leapBest; if (best) Save.leapBest = score; string more = ""; if (Save.leapDay != Save.day) { Save.leapDay = Save.day; int pay = LeapPay * score / 100; Save.money += pay; Sfx("cash_rustle", 0.6f); more = " The crowd passed a hat: $" + pay.ToString("N0") + "."; } Sfx("jingle_skill", 0.6f); Toast(park + ", " + score + " out of 100" + (best ? ", your best." : ".") + more);
        }

        Vector3 BaseSpot(Vector3 at) { at.y = Abroad.H(at.x, at.z); Abroad.Feet = at.y; for (float d = 0; d < 200; d += d < 20 ? 1.5f : 5) for (int a = 0; a < (d == 0 ? 1 : 16); a++) { var q = at + Quaternion.Euler(0, a * 22.5f, 0) * Vector3.forward * d; q.y = Abroad.Feet = Abroad.H(q.x, q.z); if (q.y > -1 && Town.Walkable(q)) return q; } Abroad.Feet = at.y; return at; }      // what counts as a wall depends on how high your feet are

        void BaseEnd() { var b = baseRun; if (b == null) return; baseRun = null; if (b.Wing != null) Destroy(b.Wing.gameObject); if (You.Mover == BaseHold) You.Mover = null; You.InAir = false; Rooftops.Aloft = Rooftops.On != null; AirSounds.Ride("slide", 0); You.Look.Play("idle"); }

        // ---------- Three cards ----------

        static Vector3 MonteAt => NewYork.N3(-87, 0.06f, 270); class MonteRun { public int Queen, Swaps, Point, A, B, Pick = -1; public float T, Move; public int[] Slot = { 0, 1, 2 }; public string Phase = "show"; }
        Avatar monteMan; Transform monteRoot; readonly Transform[] monteCards = new Transform[3]; MonteRun monte;
        static Vector3 MonteSlot(float s) => new Vector3((s - 1) * 0.34f, 0.985f, -0.78f);

        void MonteTick(Abroad.Land land, Vector3 me, float dt)
        {
            float far = Flat(me - MonteAt).magnitude; bool here = !(Save.monteDay == Save.day && Save.monteWins < 0) || monte != null; if (Save.monteDay != Save.day && Save.monteWins < 0) Save.monteWins = 0;
            if (monteMan == null && here && far < 60 && me.y > -3) { monteMan = Avatar.Spawn(land.Root, "Casual3_Male", 2, 3, 6, 4, "Slick Eddie"); monteMan.transform.SetPositionAndRotation(MonteAt, Quaternion.Euler(0, 180, 0)); monteMan.Play("idle", false, true); }
            else if (monteMan != null && (far > 85 || !here)) { Destroy(monteMan.gameObject); monteMan = null; }
            if (far > 90) { if (monteRoot != null) Destroy(monteRoot.gameObject); monteRoot = null; MonteEnd(); return; }
            if (monteRoot == null)
            {
                monteRoot = new GameObject("Three cards").transform; monteRoot.SetParent(land.Root, false); monteRoot.position = MonteAt; var k = new Kit(); var box = PocketPet.Look.Wood("#8A6A44"); k.Box(box, new Vector3(0, 0.45f, -0.75f), new Vector3(1.1f, 0.9f, 0.5f), 0, 1, true, true); k.Box(Shapes.Mat(Shapes.Hex("#1F5E3E"), 0.05f), new Vector3(0, 0.93f, -0.75f), new Vector3(1.24f, 0.06f, 0.62f), 0, 1, true, true); k.Build(monteRoot, "Crate", true, true);
                for (int i = 0; i < 3; i++) { var c = monteCards[i] = new GameObject("Card").transform; c.SetParent(monteRoot, false); var q = new Kit(); q.Box(Shapes.Mat(Shapes.Hex("#F6F2E8"), 0.4f), new Vector3(0, 0.004f, 0), new Vector3(0.2f, 0.004f, 0.29f), 0, 1, true, true); q.Box(Shapes.Mat(Shapes.Hex("#1F3E8E"), 0.4f), new Vector3(0, 0.0075f, 0), new Vector3(0.17f, 0.003f, 0.26f), 0, 1, true, true); var ink = Shapes.Mat(Shapes.Hex(i == 0 ? "#C8202E" : "#17191C"), 0.3f); q.Box(ink, new Vector3(0, 0.0005f, 0), new Vector3(0.075f, 0.003f, 0.075f), 45, 1, true, true); if (i == 0) { q.Box(Shapes.Mat(Shapes.Hex("#E8B23A"), 0.6f), new Vector3(0, 0.0004f, 0.08f), new Vector3(0.09f, 0.003f, 0.03f), 0, 1, true, true); q.Box(ink, new Vector3(0, 0.0004f, -0.085f), new Vector3(0.09f, 0.003f, 0.04f), 0, 1, true, true); } q.Build(c, "Card", false, true); c.localPosition = MonteSlot(i); }
            }
            var m = monte; if (m == null) return; if (far > 5 || InCar) { Hud.Say("You walked off. He kept the hundred.", Hud.Coral, 2.5f); MonteEnd(); return; }
            m.T += dt; float flip = 0; if (m.Phase == "show") { flip = m.T < 1.3f ? 1 : 0; if (m.T > 1.8f) { m.Phase = "mix"; m.T = 0; m.Swaps = 4 + Mathf.Min(7, Save.monteWins * 2); MonteSwap(m); } }
            else if (m.Phase == "mix") { m.Move += dt / Mathf.Max(0.2f, 0.52f - Save.monteWins * 0.07f); if (m.Move >= 1) { (m.Slot[m.A], m.Slot[m.B]) = (m.Slot[m.B], m.Slot[m.A]); if (--m.Swaps <= 0) { m.Phase = "pick"; m.T = 0; m.A = m.B = -1; if (monteMan != null) NpcLine(monteMan, "Where's the lady? Say when.", 3); } else MonteSwap(m); } }
            else if (m.Phase == "pick") { m.Point = (int)(m.T / 0.75f) % 3; JobButton("joker", MontePick, m.T / 0.75f % 1, Hud.Gold); }
            else if (m.T > 1.5f) { MonteDone(); return; }
            for (int i = 0; i < 3; i++)
            {
                float at = m.Slot[i], lift = 0, back = 0; if (m.Phase == "mix" && (i == m.A || i == m.B)) { float e = Mathf.SmoothStep(0, 1, m.Move); at = Mathf.Lerp(at, m.Slot[i == m.A ? m.B : m.A], e); back = (i == m.A ? 1 : -1) * 0.13f * Mathf.Sin(e * Mathf.PI); } bool chosen = m.Phase == "pick" && m.Slot[i] == m.Point; if (chosen) lift = 0.05f; bool face = m.Phase == "show" && i == 0 && flip > 0 || m.Phase == "end" && (m.Slot[i] == m.Pick || m.T > 0.6f && i == 0);
                monteCards[i].localPosition = Vector3.Lerp(monteCards[i].localPosition, MonteSlot(at) + new Vector3(0, lift + (face ? 0.02f : 0), back), 1 - Mathf.Exp(-dt * 26)); monteCards[i].localRotation = Quaternion.Slerp(monteCards[i].localRotation, Quaternion.Euler(face ? 180 : chosen ? -14 : 0, 0, 0), 1 - Mathf.Exp(-dt * 14));
            }
        }

        static void MonteSwap(MonteRun m) { m.Move = 0; m.A = UnityEngine.Random.Range(0, 3); m.B = (m.A + UnityEngine.Random.Range(1, 3)) % 3; }

        void MonteGo()
        {
            if (monte != null || !CanBuy(Save, MonteBet)) return; if (Save.monteDay != Save.day) { Save.monteDay = Save.day; Save.monteWins = 0; } Spend(MonteBet, "Three-card monte"); monte = new MonteRun(); int s = UnityEngine.Random.Range(0, 3); monte.Slot = new[] { s, (s + 1) % 3, (s + 2) % 3 }; Rig.ShoulderPitch = 30; if (monteMan != null) NpcLine(monteMan, "Red lady wins, black cards lose. Watch the lady.", 3);
        }

        void MontePick() { var m = monte; if (m == null || m.Phase != "pick") return; m.Pick = m.Point; m.Phase = "end"; m.T = 0; Sfx("ui_click_002", 0.6f); }

        void MonteDone()
        {
            var m = monte; bool won = m.Slot[0] == m.Pick; MonteEnd(); if (!won) { Sfx("ui_error_004", 0.4f); if (monteMan != null) NpcLine(monteMan, "So close! Everybody saw that. Go again?", 3); return; }
            Save.monteWins++; int pay = MonteBet * (Save.monteWins + 1); Save.money += pay; Save[Need.Fun] += 8; Sfx("cash_rustle", 0.6f); Hud.Say("+$" + pay.ToString("N0"), Hud.Mint, 2); if (Save.monteWins < 4) { if (monteMan != null) NpcLine(monteMan, new[] { "Beginner's luck. Faster this time.", "You got eyes, huh?", "My cousin's watching you now." }[Save.monteWins - 1], 3); return; }
            Save.monteWins = -1; Sfx("whistle", 0.5f); GainXp(Skill.Charisma, 25); Toast("Somebody whistled \"cops\" and he was gone, cards and all. Four in a row. Nobody beats Eddie four times.");
        }
        void MonteEnd() { monte = null; }

        // ---------- The ball ----------

        Transform ballRoot; float ballWas = -1; ParticleSystem confetti;
        void BallTick(Abroad.Land land, Vector3 me, float dt)
        {
            var at = NewYork.BallAt(NewYork.BallTop); float far = Flat(me - at).magnitude; if (ballRoot == null)
            {
                if (far > 330) return; ballRoot = new GameObject("The ball").transform; ballRoot.SetParent(land.Root, false); string[] hue = { "#FFFFFF", "#FFD24A", "#FF7AD0", "#7AC8FF" }; for (int h = 0; h < 2; h++) { var half = new GameObject("Half").transform; half.SetParent(ballRoot, false); half.localRotation = Quaternion.Euler(h * 180, 0, 0); var k = new Kit(); const int N = 12, R = 4; for (int r = 0; r < R; r++) for (int n = 0; n < N; n++) { Vector3 V(int a, int b) { float u = a * 2 * Mathf.PI / N, v = b * Mathf.PI / 2 / R; return new Vector3(Mathf.Cos(u) * Mathf.Cos(v), Mathf.Sin(v), Mathf.Sin(u) * Mathf.Cos(v)) * 1.9f; } var m = Shapes.Glow(Shapes.Hex(hue[(n + r * 3 + h) % 4])); k.Face(m, V(n + 1, r), V(n + 1, r + 1), V(n, r + 1), V(n, r), Vector2.one); } k.Build(half, "Glass", false, true); }
            }
            float minute = Save.minute, drop = minute >= 1435 ? (minute - 1435) / 5 : minute < 20 ? 1 : 0; ballRoot.position = NewYork.BallAt(Mathf.Lerp(NewYork.BallTop, NewYork.BallLow, drop)); ballRoot.Rotate(0, dt * (drop > 0 ? 50 : 14), 0, Space.World);
            bool near = far < 170 && !InCar && me.y > -3; if (near && ballWas < 1435 && ballWas > 0 && minute >= 1435) Hud.Say("Everybody looks up. Ten, nine, eight...", Hud.Gold, 3.5f); if (near && ballWas >= 1435 && minute < 20) BallDown(land); ballWas = minute;
        }

        void BallDown(Abroad.Land land)
        {
            PlayClip(Resources.Load<AudioClip>("PocketPet/Holiday/cheer"), 0.7f); Haptics.Hit(0.5f); Save[Need.Fun] += 25; Save[Need.Social] += 15; if (Save.ballYear == 0) { Toast("Midnight in Times Square. A stranger hugged you, and you hugged back."); Sfx("jingle_skill", 0.5f); } Save.ballYear++; if (confetti != null) Destroy(confetti.gameObject);
            confetti = Cloud("Confetti", NewYork.N3(-80, 34, 262), null, false, 700); confetti.transform.SetParent(land.Root, true); var m = confetti.main; m.duration = 9; m.loop = false; m.startLifetime = new ParticleSystem.MinMaxCurve(9, 14); m.startSpeed = 1; m.startSize = new ParticleSystem.MinMaxCurve(0.09f, 0.2f); m.gravityModifier = 0.03f; m.startColor = new ParticleSystem.MinMaxGradient(Shapes.Hex("#FFD24A"), Shapes.Hex("#FF5AA0")); var e = confetti.emission; e.rateOverTime = 75; var s = confetti.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(70, 1, 44); confetti.Play(); Destroy(confetti.gameObject, 24);
        }

        // ---------- The tour ----------

        IEnumerator NewYorkShots(Func<string, Vector3, Vector3, float, float, IEnumerator> look, Action<string, bool> test, Func<string, float, IEnumerator> snap)
        {
            Vector3 W(float x, float y, float z) => NewYork.N3(x, y, z); yield return look("skyline-dusk", W(560, 60, -520), W(0, 90, 60), 60, 19); yield return look("times-square-night", W(-60, 1.7f, 284), W(-96, 24, 236), 76, 22); yield return look("empire-view", W(-35, 190, 160), W(-20, 60, -300), 70, 18); yield return look("grand-central", W(180, 1.7f, 200), W(180, 8, 240), 78, 12); yield return look("brooklyn-bridge", W(150, 8, -330), W(320, 40, -300), 66, 18);
            IEnumerator Play(float seconds) { for (float t = 0; t < seconds; t += Time.deltaTime) yield return null; } IEnumerator Until(Func<bool> done, float limit) { for (float t = 0; t < limit && !done(); t += Time.deltaTime) yield return null; }
            IEnumerator Stand(Vector3 p, float yaw, Rooftops.Deck on = null) { You.ResetAll(); Rooftops.On = null; Rooftops.Aloft = false; if (on == null) You.Place(p, yaw); else { p.y = on.Y; You.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0)); Rooftops.On = on; Rooftops.Aloft = true; } upLast = You.transform.position; Rig.Yaw = yaw; Rig.Snap(); Abroad.Stream(p, true); yield return Play(0.6f); }
            Hud.Root.gameObject.SetActive(true); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Cam.fieldOfView = 60; SetSpeed(1); Save.minute = 11 * 60; int money = Save.money, minute = (int)Save.minute;
            // One stop on the subway.
            yield return Stand(W(-65.2f, 0, NewYork.StopZ(2) + NewYork.DoorZ(2, 1)), 90, NewYork.Plats[2]); yield return snap("2450-times-square-station", 0.1f); yield return Until(() => subs[0] != null && subs[0].At && subs[0].Next == 2 && subs[0].Door > 0.9f, 30); var sub = subs[0]; test("a train comes and opens its doors", sub != null && sub.At && sub.Door > 0.9f); if (sub == null) yield break; yield return snap("2451-doors-open", 0.05f);
            float dz = SubDoorBy(sub, You.transform.position.z, 0.9f); test("a door is where you stand", !float.IsNaN(dz)); if (float.IsNaN(dz)) dz = NewYork.OZ + sub.Z + NewYork.DoorZ(2, 1); SubStep(sub, You.transform.position, new Vector3(NewYork.OX + sub.X - 0.2f, NewYork.PlatY, dz), false); yield return Until(() => sub.Riding, 5); test("you're on it", sub.Riding && Rooftops.On == sub.Floor); yield return Until(() => sub.V > 12, 25); yield return snap("2452-riding-the-1", 0.05f); int next = sub.Next; yield return Until(() => sub.At && sub.Next == next && sub.Door > 0.9f, 40); test("it brought you to " + NewYork.StopNames[next], sub.At && sub.Riding && SubStop(You.transform.position) == next);
            SubStep(sub, You.transform.position, new Vector3(NewYork.OX + NewYork.LineX + 3.12f, NewYork.PlatY, SubDoorBy(sub, dz + NewYork.StopZ(next) - NewYork.StopZ(2), 1)), true); yield return Until(() => !sub.Riding && sub.Glide < 0, 5); test("and you're on the platform", Rooftops.On == NewYork.Plats[next] && NewYork.Plats[next].Open(You.transform.position)); yield return snap("2453-the-platform", 0.1f);
            // Up into the light, and over the water.
            yield return Stand(W(-140, 0, -468), 180); test("the pier can be stood on", Town.Walkable(You.transform.position)); yield return Until(() => ferry != null && ferry.S <= 0 && ferry.V <= 0, 60); test("the ferry's in", ferry != null && ferry.S <= 0); if (ferry != null) { yield return snap("2454-the-ferry", 0.1f); FerryStep(ferry, You.transform.position, NewYork.FerryN + new Vector3(3.4f, FerryDeck, 12.6f) - Vector3.right, false); yield return Until(() => ferry.Riding, 6); test("you're on deck", ferry.Riding && ferry.Floor.Open(You.transform.position)); yield return Until(() => ferry.S > 0.55f, 40); Rig.Yaw = 180; yield return snap("2455-out-to-the-lady", 0.1f); yield return Until(() => ferry.S >= 1 && ferry.V <= 0, 150); FerryStep(ferry, You.transform.position, NewYork.FerryS + Vector3.back * 16.8f, true); yield return Until(() => !ferry.Riding && ferry.Glide < 0, 120); test($"and on her island ({ferry.S:0.00} of the way, glide {ferry.Glide:0.0}, deck {Rooftops.On != null}, {You.transform.position - NewYork.FerryS})", Rooftops.On == null && Town.Walkable(You.transform.position)); }
            // Off the Empire State, and off the torch.
            Save.leapBest = 0; Save.leapDay = -1; foreach (var (deck, p, way, name) in new[] { (NewYork.Empire, W(-15, 0, 182), Vector3.right, "2456-off-the-empire"), (NewYork.Torch, W(-145.6f, 0, -705.6f), Vector3.back, "2458-off-the-torch") }) { test(name + " has a deck", deck != null); if (deck == null) continue; yield return Stand(p, Quaternion.LookRotation(way).eulerAngles.y, deck); test("there's room at the edge", deck.Open(You.transform.position)); BaseGo(way); test("you jumped", baseRun != null); yield return Play(1.6f); yield return snap(name, 0.05f); if (baseRun != null) BaseOpen(); yield return Play(2.5f); if (name[3] == '6') yield return snap("2457-under-the-canopy", 0.05f); yield return Until(() => baseRun == null, 400); test("you came down somewhere you can stand", baseRun == null && (Rooftops.On != null || Town.Walkable(You.transform.position))); }
            // Three cards, and midnight.
            Save.monteDay = -1; Save.monteWins = 0; Save.money = Mathf.Max(Save.money, 5000); yield return Stand(MonteAt + Vector3.back * 1.9f, 0); MonteGo(); test("the cards are out", monte != null && monteMan != null); yield return snap("2459-three-cards", 0.6f); yield return Until(() => monte != null && monte.Phase == "pick", 12); if (monte != null) { Time.captureDeltaTime = 0.05f; yield return Until(() => monte.Point == monte.Slot[0], 9); Time.captureDeltaTime = 0; MontePick(); yield return Until(() => monte == null, 4); } test("the lady pays", Save.monteWins == 1);
            Save.minute = 1434; yield return Stand(W(-84, 0, 266), 215); yield return Until(() => Save.minute > 1436 || Save.minute < 60, 20); Rig.ShoulderPitch = -20; yield return snap("2460-the-ball", 0.1f); int seen = Save.ballYear; Save.minute = 1438.5f; yield return Until(() => Save.ballYear > seen, 90); yield return Play(1.5f); test($"the ball came down (minute {Save.minute:0}, {Flat(You.transform.position - NewYork.BallAt(NewYork.BallTop)).magnitude:0} m off)", Save.ballYear > seen); yield return snap("2461-midnight", 0.1f); Save.money = money; Save.minute = minute; Save.leapBest = 0; Save.leapDay = -1; Save.monteDay = -1; Save.monteWins = 0; Rooftops.On = null; Rooftops.Aloft = false; You.ResetAll();
        }
    }
}
