using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// The paid flights, flown by you from the first push of the throttle to the last yard of the taxi:
    /// two tourists round three sights, three jumpers up to 2,000 feet, one passenger in a hurry to another
    /// airfield, or six guests down the coast in the Kestrel. A picture floats over where to go next. How gently
    /// you fly fills or empties the heart at the top of the screen, and that and the landing set the tip.
    public partial class Life
    {
        class FlyJob
        {
            public int Kind; public readonly List<Stop> Stops = new List<Stop>(); public Strip Land; public float Mood = 1, Drop = -1, Flown; public int Pay; public bool Down;
            public readonly List<Avatar> Aboard = new List<Avatar>();
            public Stop Next { get { foreach (var s in Stops) if (!s.Done) return s; return null; } }
        }
        class Stop { public string Name, Icon; public Vector3 At; public float Near = 260, Low, High = 420; public bool Done; }

        FlyJob flyJob; Transform keptPlane; float jobFlash, jobSaid;
        const float JumpFrom = 610;          // 2,000 feet

        bool PlaneTwin => flySky != null && flySky.Twin;
        /// The Nightjar out of Hangar Zero.
        bool PlaneDark => flySky != null && flySky.Dark;
        /// An airliner (Airframe.cs), lent to you by the airline.
        bool PlaneBig => flySky != null && flySky.Big;
        /// It roars like a jet, not like a propeller.
        bool PlaneJets => PlaneDark || PlaneBig && !flySky.Air.S.Props;
        /// She's out, and your own plane (if you have one) is put aside; it was standing out somewhere itself.
        bool lentOut, lentPlaneOut;

        Vector3? SightAt(string name) { foreach (var (at, _, n) in Town.Pins) if (n == name) return new Vector3(at.x, 0, at.y); return null; }

        /// kind: 0 scenic, 1 skydive, 2 sunset charter in the Kestrel, 4 a passenger to another field.
        void StartFlyJob(int kind)
        {
            if (InPlane || fieldFlying || fieldPlane == null || planeOut || FlyBlock(Save) != null || kind == 2 && KestrelBlock() != null) return;
            TwinGone();
            int t = FieldTier; var home = Strips()[0]; var job = new FlyJob { Kind = kind, Land = home };
            void See(params string[] names)
            {
                foreach (var n in names) { if (job.Stops.Count >= 3) return; if (SightAt(n) is Vector3 at) { at.y = Mtn.In(at.x, at.z) ? Mtn.Grid(at.x, at.z) : 0; job.Stops.Add(new Stop { Name = n, Icon = PlacePics.TryGetValue(n, out var p) ? p : "camera", At = at }); } }
            }
            if (kind == 0)
            {
                var trips = new[] { new[] { "Silver Bay Circuit", "Skyline Downtown", "Coast Highway" }, new[] { "Sunset Pier", "Cliffside", "Skyline Downtown" }, new[] { "Skyline Downtown", "Pinecrest", "Red Mesa" }, new[] { "Bay Bridge", "The Harbor", "Sunset Pier" }, new[] { "Redline Dragway", "Pinecrest Pass summit", "Maple City" } };
                See(trips[(Save.day + Save.fieldFlights) % trips.Length]); job.Pay = 350 + t * 100 + 120 * job.Stops.Count;
            }
            else if (kind == 1)
            {
                // Over your own field, or every other time over the beach.
                bool beach = Save.fieldJumps % 6 >= 3; job.Pay = 900 + t * 200;
                job.Stops.Add(new Stop { Name = beach ? "Main Beach" : home.Name, Icon = "parachute", At = beach ? V3(400, 0, -668) : V3(1790, 0, 860), Near = 240, Low = JumpFrom - 15, High = 5000 });
            }
            else if (kind == 2) { See("Coast Highway", "Sunset Pier", "Cliffside"); foreach (var s in job.Stops) s.Near = 320; job.Pay = t >= 3 ? 4200 : 2600; }
            else { job.Land = Strips()[1 + (Save.day + Save.fieldFlights) % 3]; job.Pay = job.Land.Icon == "snow-capped-mountain" ? 2200 : 1200; }

            if (kind == 2) { keptPlane = fieldPlane; keptPlane.gameObject.SetActive(false); fieldPlane = Skylark.Build(fieldRoot.transform, fieldPark, fieldParkYaw, null, true).transform; }
            BoardPlane(); if (!InPlane) { PutKestrelAway(); return; }
            flyJob = job; if (kind == 2) flyFuel = 1; Aboard(job, kind == 0 ? 2 : kind == 1 ? 3 : kind == 2 ? 6 : 1); JobHud(true);
            Hud.Say(kind == 0 ? "Three sights, low and slow. Gentle hands get the tip." : kind == 1 ? "Take them up to 2,000 feet over the target." : kind == 2 ? "Six guests and champagne. Down the coast and home, smoothly." : "One passenger for " + job.Land.Name + ". Follow the arrow.", Hud.Mint, 4.5f);
        }

        /// They sit in the back where you can see them through the windows.
        void Aboard(FlyJob job, int n)
        {
            for (int i = 0; i < n; i++)
            {
                int who = (Save.day * 5 + Save.fieldFlights * 3 + i * 7) & 1023; var a = Avatar.Spawn(fieldPlane, Avatar.Bodies[who % Avatar.Bodies.Length].model, who % 6, (who / 3) % 8, (who / 2 + i) % 12, (who / 5) % 8, "Passenger");
                bool two = PlaneTwin; int row = i / 2; float x = (i % 2 == 0 ? 1 : -1) * (two ? 0.26f : 0.23f); if (job.Kind == 1 && i == 2) { x = 0.262f; row = -1; }     // the third jumper rides up front
                a.transform.localPosition = new Vector3(x, 1.19f + Sim.SitLift, row < 0 ? -0.02f : -1.02f - row * 0.92f); a.transform.localRotation = Quaternion.identity; a.Freeze("sitdown"); job.Aboard.Add(a);
            }
        }

        // ---------- Every frame ----------

        void FlyJobTick(float dt)
        {
            var j = flyJob; if (j == null || flyer == null) return; var f = flyer; j.Flown += dt; if (j.Kind == 3) RunTick(dt, j); else if (j.Kind == 10) { OddTick(dt, j); if (flyJob != j || flyCrashed) return; } else if (j.Kind == 5) { NightTick(dt, j); if (flyJob != j) return; }
            // What they feel: steep banks, being pressed into the seat or lifted out of it, the shaking before a stall.
            float rough = Mathf.InverseLerp(38, 54, Mathf.Abs(f.Bank)) * 0.05f + Mathf.InverseLerp(1.5f, 2.3f, f.Load) * 0.12f + Mathf.InverseLerp(0.55f, 0, f.Load) * (f.OnGround ? 0 : 0.12f) + (f.Stalled ? 0.22f : 0);
            if (j.Kind != 10 || odd.Folk != null) j.Mood = Mathf.Clamp01(j.Mood - rough * dt * (j.Kind == 1 ? 0.3f : 1) + (rough <= 0 && !f.OnGround ? 0.006f * dt : 0));
            if (rough > 0.09f && Time.time > jobSaid && j.Kind != 1 && j.Kind != 3 && j.Kind != 5 && j.Kind != 10) { jobSaid = Time.time + 14; Hud.Say(f.Stalled ? "\"Is it supposed to shake like that?!\"" : "\"Whoa, easy up there!\"", Hud.Coral, 2.2f); }
            var s = j.Next;
            if (s != null && !f.OnGround)
            {
                var to = s.At - f.Pos; float high = f.Pos.y - s.At.y; to.y = 0; bool over = to.magnitude < s.Near && high < s.High && high > s.Low;
                if (j.Kind == 1 || j.Kind == 10 && odd.DropAt) On(jumpButton.gameObject, over); else if (over && s.Near > 0) { if (j.Kind == 10) { if (odd.Over != null) odd.Over(s); else { s.Done = true; Sfx("ui_confirmation_002", 0.5f); } } else if (j.Kind == 3) HookLoad(s); else if (j.Kind == 5) CatchLoad(s); else Saw(s); }
            }
            else if (jumpButton != null) On(jumpButton.gameObject, false);
            JobHudTick(j);
            // Down where they wanted to go and standing still: that's the job.
            if (!j.Down && j.Kind != 5 && !(odd != null && odd.Sim) && s == null && f.OnGround && f.V < 0.7f && f.Lever < 0.05f && StripAt(f.Pos, j.Land == Strips()[0] ? 70 : 14) == j.Land) JobDone(j);
        }

        /// Close enough for pictures: they lean to the window and shoot.
        void Saw(Stop s)
        {
            s.Done = true; Sfx("ui_confirmation_002", 0.5f); Haptics.Hit(0.2f); StartCoroutine(Flashes());
            Hud.Say(flyJob.Next == null ? s.Name + ". That's all of them, take us home." : s.Name + ". \"Look at that!\"", Hud.Mint, 2.6f);
            IEnumerator Flashes()
            {
                var bulb = new GameObject("Camera flash").AddComponent<Light>(); bulb.transform.SetParent(fieldPlane, false); bulb.transform.localPosition = new Vector3(0, 1.8f, -1.2f); bulb.range = 3; bulb.intensity = 0; bulb.color = new Color(0.9f, 0.95f, 1); bulb.shadows = LightShadows.None;
                for (int i = 0; i < 4 && bulb != null; i++) { bulb.intensity = 9; yield return new WaitForSeconds(0.06f); if (bulb == null) yield break; bulb.intensity = 0; yield return new WaitForSeconds(0.25f + 0.2f * (i & 1)); }
                if (bulb != null) Destroy(bulb.gameObject);
            }
        }

        /// The door's open and out they go. How near they come down to the target is up to where you let them out,
        /// and to the wind that carries them on the way.
        void JumpersAway()
        {
            var j = flyJob; var s = j?.Next; if (j == null || j.Kind != 1 || s == null || !InPlane) return;
            s.Done = true; On(jumpButton.gameObject, false); var wind = AirWind(); float fall = Mathf.Max(20, flyer.Pos.y - s.At.y);
            // Freefall to 900 feet, then half a minute and more under the canopy. They can steer some of it back.
            var land = flyer.Pos + flyer.Velocity * 2.2f + wind * 24; land.y = 0; var miss = land - s.At; miss.y = 0; float left = Mathf.Max(0, miss.magnitude - 110); land = s.At + miss.normalized * left;
            j.Drop = Mathf.Clamp01(1 - left / 160); int n = j.Aboard.Count;
            for (int i = 0; i < n; i++) StartCoroutine(Jumper(j.Aboard[i], i, land + Quaternion.Euler(0, i * 120, 0) * Vector3.forward * (4 + i * 3), wind));
            j.Aboard.Clear(); Sfx("ui_confirmation_002", 0.4f); Haptics.Hit(0.4f); GustIn(3.5f);
            Hud.Say(j.Drop > 0.85f ? "Right over the target. Three good canopies!" : j.Drop > 0.4f ? "Jumpers away. They'll have to steer for it." : "Too far out. That's a long walk back for them.", j.Drop > 0.4f ? Hud.Mint : Hud.Gold, 3.4f);
        }

        float flyDoorOpen; void GustIn(float seconds) => flyDoorOpen = Time.time + seconds;

        static Mesh canopy, canopyLines;

        /// A square parachute: nine cells of cloth in an arch, and the lines down to the harness.
        static void MakeCanopy()
        {
            if (canopy != null) return; const int Cells = 9, Across = 4; var v = new List<Vector3>(); var t = new List<int>(); var line = new List<Vector3>(); var lt = new List<int>();
            Vector3 P(float u, float w, bool top)
            {
                // u across the span -1..1, w front to back 0..1.
                float a = u * 0.62f, cell = Mathf.Abs(Mathf.Sin((u + 1) * 0.5f * Cells * Mathf.PI)), thick = 0.42f * Mathf.Pow(Mathf.Max(0, Mathf.Sin(Mathf.PI * Mathf.Clamp01(0.12f + w * 0.88f))), 0.7f), r = 5.6f + (top ? thick + cell * 0.12f : -cell * 0.05f);
                return new Vector3(Mathf.Sin(a) * r, Mathf.Cos(a) * r - (1 - w) * 0.22f, 1.35f - w * 2.6f);
            }
            int N = Cells * 4;
            // Each skin has an outside and an inside, so the open mouth and the tail are lit cloth too.
            foreach (bool top in new[] { true, false }) foreach (bool up in new[] { true, false })
            {
                int at = v.Count; for (int i = 0; i <= N; i++) for (int k = 0; k <= Across; k++) v.Add(P(i * 2f / N - 1, k / (float)Across, top));
                for (int i = 0; i < N; i++) for (int k = 0; k < Across; k++) { int q = at + i * (Across + 1) + k; int[] f = { q, q + Across + 1, q + 1, q + 1, q + Across + 1, q + Across + 2 }; if (up) t.AddRange(f); else t.AddRange(new[] { f[0], f[2], f[1], f[3], f[5], f[4] }); }
            }
            canopy = new Mesh { name = "Canopy" }; canopy.SetVertices(v); canopy.SetTriangles(t, 0); canopy.RecalculateNormals(); canopy.RecalculateBounds();
            void Line(Vector3 a, Vector3 b) { int k = line.Count; const float R = 0.008f; foreach (var o in new[] { new Vector3(-R, 0, 0), new Vector3(R, 0, 0) }) { line.Add(a + o); line.Add(b + o); } foreach (var o in new[] { new Vector3(0, 0, -R), new Vector3(0, 0, R) }) { line.Add(a + o); line.Add(b + o); } for (int q = 0; q < 2; q++) { int z = k + q * 4; lt.AddRange(new[] { z, z + 1, z + 2, z + 2, z + 1, z + 3, z, z + 2, z + 1, z + 2, z + 3, z + 1 }); } }
            for (int i = 0; i <= Cells; i += 1) foreach (float w in new[] { 0.06f, 0.4f, 0.78f }) { float u = i * 2f / Cells - 1; Line(P(u, w, false), new Vector3(Mathf.Sign(u + 0.001f) * 0.22f, 1.5f, 0.05f - w * 0.12f)); }
            canopyLines = new Mesh { name = "Canopy lines" }; canopyLines.SetVertices(line); canopyLines.SetTriangles(lt, 0); var lit = new Vector3[line.Count]; for (int i = 0; i < lit.Length; i++) lit[i] = Vector3.up; canopyLines.normals = lit; canopyLines.RecalculateBounds();
        }

        IEnumerator Jumper(Avatar a, int i, Vector3 land, Vector3 wind)
        {
            yield return new WaitForSeconds(0.15f + i * 0.8f); if (a == null || fieldPlane == null) yield break; MakeCanopy();
            var t = a.transform; t.SetParent(transform, true); t.position = fieldPlane.TransformPoint(new Vector3(-1.1f, 0.9f, -0.6f)); a.Play("jump"); a.Freeze("jump");
            var v = flyer != null ? flyer.Velocity : Vector3.zero; float yaw = flyer != null ? flyer.Yaw : 0, clock = 0; string[] cloth = { "#E8542A", "#2D6CDF", "#F0B429" };
            // Belly down, arms out, falling faster and faster.
            float open = Mathf.Max(130, land.y + 275 - i * 22);
            while (t.position.y > open) { float dt = Time.deltaTime; clock += dt; v = Vector3.MoveTowards(v, new Vector3(wind.x, -52, wind.z), dt * 13); t.position += v * dt; t.rotation = Quaternion.Euler(Mathf.Lerp(20, 82, clock / 1.4f), yaw + Mathf.Sin(clock * 0.9f + i) * 14, Mathf.Sin(clock * 1.7f + i * 2) * 7); yield return null; }
            var wing = new GameObject("Parachute").transform; wing.SetParent(t, false); var look = new Material(Shapes.Mat(Shapes.Hex(cloth[i % 3]), 0.25f)); 
            wing.gameObject.AddComponent<MeshFilter>().sharedMesh = canopy; wing.gameObject.AddComponent<MeshRenderer>().sharedMaterial = look;
            var strings = new GameObject("Lines"); strings.transform.SetParent(wing, false); strings.AddComponent<MeshFilter>().sharedMesh = canopyLines; strings.AddComponent<MeshRenderer>().sharedMaterial = FM("#E9E6DC", 0.1f);
            float full = 0, swing = 38;
            while (t.position.y > land.y + 0.05f)
            {
                float dt = Time.deltaTime; clock += dt; full = Mathf.MoveTowards(full, 1, dt / 1.6f); swing = Mathf.Lerp(swing, 3, dt * 0.7f); wing.localScale = new Vector3(Mathf.SmoothStep(0.08f, 1, full), Mathf.Lerp(0.9f, 1, full), Mathf.Lerp(0.3f, 1, full));
                float high = t.position.y - land.y, down = Mathf.Lerp(high < 9 ? 2.4f : 9, 40, Mathf.Pow(1 - full, 3)), left = Mathf.Max(high / 9, 0.5f);
                var flat = land - t.position; flat.y = 0; var go = Vector3.ClampMagnitude(flat / left, 13); v = Vector3.Lerp(v, new Vector3(go.x, -down, go.z), 1 - Mathf.Exp(-dt * (2 + full * 2))); t.position += v * dt;
                if (go.sqrMagnitude > 1) yaw = Mathf.LerpAngle(yaw, Quaternion.LookRotation(go).eulerAngles.y, dt * 0.9f);
                t.rotation = Quaternion.Euler(Mathf.Sin(clock * 1.9f) * swing * 0.5f, yaw, Mathf.Sin(clock * 1.5f + i) * swing); yield return null;
            }
            // Down: a few steps, the cloth falls behind, and off they go.
            t.position = new Vector3(t.position.x, land.y, t.position.z); t.rotation = Quaternion.Euler(0, yaw, 0); a.Play("run"); float k = 0; var back = wing.localPosition;
            while (k < 1.6f) { float dt = Time.deltaTime; k += dt; t.position += t.forward * dt * 2.4f * (1.6f - k); wing.localRotation = Quaternion.Euler(-Mathf.SmoothStep(0, 96, k / 1.5f), 0, 0); wing.localScale = new Vector3(1, Mathf.Lerp(1, 0.55f, k / 1.5f), 1); yield return null; }
            a.Play("victory"); yield return new WaitForSeconds(40); Destroy(look); Destroy(t.gameObject);
        }

        // ---------- Paid ----------

        void JobDone(FlyJob j)
        {
            if (j.Kind == 10) { OddDone(j); return; } if (j.Kind == 3) { RunDone(j); return; }
            j.Down = true; float land = flyLast < 0.8f ? 1 : flyLast < 1.6f ? 0.8f : flyLast < 2.8f ? 0.5f : 0.15f;
            float good = j.Kind == 1 ? Mathf.Max(0, j.Drop) : j.Mood * 0.6f + land * 0.4f; bool night = FlyDark > 0.5f;
            int tip = Mathf.RoundToInt(j.Pay * (j.Kind == 1 ? 0.5f : 0.6f) * good * good / 10) * 10, extra = night ? j.Pay / 4 : 0, pay = (j.Kind == 1 ? Mathf.RoundToInt(j.Pay * (0.5f + 0.5f * good)) : j.Pay) + tip + extra;
            if (j.Kind == 1) Save.fieldJumps += 3; Earn(pay, FieldTiers[Mathf.Max(1, FieldTier)].name); Save.fieldEarned += pay; GainXp(Skill.Driving, 30 + 30 * good);
            FlyStars(good > 0.8f ? 3 : good > 0.5f ? 2 : good > 0.2f ? 1 : 0); Sfx("jingle_money", 0.6f);
            string word = j.Kind == 1 ? good > 0.85f ? "All three landed on the target." : good > 0.4f ? "They came down close enough." : "The jumpers are still walking back." : good > 0.8f ? "\"Best flight of my life!\"" : good > 0.5f ? "\"Thanks for the ride.\"" : "\"I need to sit down for a minute.\"";
            Toast("+$" + pay.ToString("N0") + "  ·  " + word); WalkOff(j); JobHud(false); flyJob = null;
            if (!Shooting) Save.Write();
        }

        /// They climb down and walk away from the plane by themselves.
        void WalkOff(FlyJob j)
        {
            var out1 = fieldPlane; for (int i = 0; i < j.Aboard.Count; i++) if (j.Aboard[i] != null) StartCoroutine(Off(j.Aboard[i], i)); j.Aboard.Clear();
            IEnumerator Off(Avatar a, int i)
            {
                yield return new WaitForSeconds(0.4f + i * 0.9f); if (a == null) yield break; if (out1 == null) { Destroy(a.gameObject); yield break; }
                var t = a.transform; bool two = PlaneTwin; t.SetParent(transform, true); var p = out1.TransformPoint(new Vector3(two ? -1.4f : -1.9f, 0, two ? -3.3f : -0.9f)); p.y = PocketPet.Town.GroundY(p.x, p.z, p.y + 1); t.position = p;
                // Away behind the wing, never through the propeller.
                float yaw = out1.eulerAngles.y + 205 + i * 9; a.Play("walk", false, true); float walked = 0;
                while (walked < 46 && a != null) { float dt = Time.deltaTime; walked += dt * 1.35f; t.rotation = Quaternion.Slerp(t.rotation, Quaternion.Euler(0, yaw, 0), dt * 5); var q = t.position + t.forward * dt * 1.35f; if (Town.Solids.Exists(r => r.Contains(new Vector2(q.x, q.z)) && !r.Contains(new Vector2(t.position.x, t.position.z)))) { yaw += 35 * dt * 4; yield return null; continue; } q.y = PocketPet.Town.GroundY(q.x, q.z, q.y + 0.5f); t.position = q; yield return null; }
                if (a != null) Destroy(a.gameObject);
            }
        }

        /// The flight's over, one way or another.
        void EndJob(bool wreck)
        {
            var j = flyJob; flyJob = null; JobHud(false); if (j != null && j.Kind == 10) { OddOver(wreck); return; } if (j != null && j.Kind == 5) { NightOver(j, wreck); return; } if (j != null && j.Kind == 3) { RunOver(); if (!j.Down && !wreck) Toast(j.Next == null ? "You left the load in the plane. Los Halcones came and took it back." : "You never made it to the boat.", true); return; }
            if (j != null)
            {
                if (!j.Down) { foreach (var a in j.Aboard) if (a != null) Destroy(a.gameObject); j.Aboard.Clear(); if (!wreck) Toast("You left before the job was done. Nobody pays for that.", true); }
            }
        }

        string KestrelBlock() => FieldTier < 2 ? "Needs a paved runway" : Save.kestrelBackDay > Save.day ? "In the shop" : null;

        string LinerBlock() => FieldTier < 3 ? "Needs the long runway" : Save.linerBackDay > Save.day ? "In the shop" : null;

        /// Maple Air's 737, standing at the start of the runway with the engines ready. It's the airline's, like the Kestrel is the field's.
        void FlyLiner()
        {
            if (InPlane || fieldFlying || fieldPlane == null || planeOut || FlyBlock(Save) != null || LinerBlock() != null) return;
            lentFree = false; TwinGone(); keptPlane = fieldPlane; keptPlane.gameObject.SetActive(false); fieldPlane = Skylark.Build(fieldRoot.transform, new Vector3(Town.FieldRunX, 0, RunZ0(3) + 34), 0, AirSpec.Medium, Jet.MapleAir).transform;
            BoardPlane(); if (!InPlane) { PutKestrelAway(); return; }
            flyer.FlapSetting = 1; Hud.Say("One notch of flaps, full power, and pull up at " + Mathf.RoundToInt(flyer.LiftSpeed * FlightModel.ToKnots / 5) * 5 + " knots. Come in slow with all three.", Hud.Mint, 6);
        }

        /// The Kestrel, standing where you left it. Your own plane comes back once you've walked away from it.
        Transform twinLeft;
        void LeaveTwin() { if (keptPlane == null && !lentOut) return; twinLeft = fieldPlane; }
        void TwinGone()
        {
            if (twinLeft == null) return; twinLeft = null; PlaneSolid(false); PutKestrelAway();
            if (fieldPlane != null) { PlaneSolid(true); if (planeOut) { planeAt = fieldPlane.position; planeAtYaw = fieldPlane.eulerAngles.y; PlaneSpot(planeAt, planeAtYaw); } else PlaneSpot(fieldPark, fieldParkYaw); }
        }

        /// The Kestrel belongs to the field: the crew takes her, and your own plane stands where it stood.
        void PutKestrelAway()
        {
            if (keptPlane == null && !lentOut) return;
            if (fieldPlane != null && fieldPlane != keptPlane) Destroy(fieldPlane.gameObject);
            fieldPlane = keptPlane; keptPlane = null; if (fieldPlane != null) fieldPlane.gameObject.SetActive(true); if (lentOut) { lentOut = false; planeOut = lentPlaneOut; }
        }

        // ---------- On the screen ----------

        RectTransform jobUi, jobPin; Image jobHeart, jobPinArt; Text jobFar; Button jumpButton; readonly List<(Image back, Image art, Image tick)> jobPics = new List<(Image, Image, Image)>();

        void JobHud(bool on)
        {
            if (jobUi != null) { Destroy(jobUi.gameObject); Destroy(jobPin.gameObject); Destroy(jumpButton.gameObject); jobUi = jobPin = null; jumpButton = null; jobPics.Clear(); }
            if (!on || flyUi == null || flyJob == null) return; var mid = new Vector2(0.5f, 0.5f); var top = new Vector2(0.5f, 1);
            // The sights in a row, ticked off as you pass them, with how your passengers feel in front.
            int n = flyJob.Stops.Count; var pill = Ui.Panel("Job", flyUi, Hud.Glass, true); pill.raycastTarget = false; Ui.Shadow(pill, 0.25f, 5); jobUi = pill.rectTransform; Ui.Place(jobUi, top, new Vector2(0, 1), new Vector2(72, -36), new Vector2(82 + n * 74, 76));
            if (flyJob.Kind == 3 || flyJob.Kind == 5)
            {
                // The coast guard's radar: the ring fills red while they can see you.
                var bg = Ui.Rect("Radar", jobUi).gameObject.AddComponent<Image>(); bg.sprite = Icons.Ring(0.13f); bg.color = new Color(1, 1, 1, 0.2f); bg.raycastTarget = false; Ui.Place(bg.rectTransform, new Vector2(0, 0.5f), mid, new Vector2(42, 0), new Vector2(60, 60));
                jobHeart = Ui.Rect("Seen", jobUi).gameObject.AddComponent<Image>(); jobHeart.sprite = Icons.Ring(0.13f); jobHeart.raycastTarget = false; Ui.Place(jobHeart.rectTransform, new Vector2(0, 0.5f), mid, new Vector2(42, 0), new Vector2(60, 60)); jobHeart.type = Image.Type.Filled; jobHeart.fillMethod = Image.FillMethod.Radial360; jobHeart.fillOrigin = (int)Image.Origin360.Top;
                var eye = Hud.Art(jobUi, ActIcons.Art("eyes"), Vector2.zero, 32); Ui.Place(eye.rectTransform, new Vector2(0, 0.5f), mid, new Vector2(42, 0), new Vector2(32, 32));
            }
            else if (flyJob.Kind != 1 && (flyJob.Kind != 10 || odd.Metered))
            {
                var pic = flyJob.Kind == 10 && odd.Meter != null ? ActIcons.Art(odd.Meter) : Icons.Get("heart"); var bg = Hud.Art(jobUi, pic, Vector2.zero, 48); bg.color = new Color(1, 1, 1, 0.22f); Ui.Place(bg.rectTransform, new Vector2(0, 0.5f), mid, new Vector2(42, 0), new Vector2(48, 48));
                jobHeart = Hud.Art(jobUi, pic, Vector2.zero, 48); Ui.Place(jobHeart.rectTransform, new Vector2(0, 0.5f), mid, new Vector2(42, 0), new Vector2(48, 48)); jobHeart.type = Image.Type.Filled; jobHeart.fillMethod = Image.FillMethod.Vertical; jobHeart.fillOrigin = 0;
            }
            else { jobHeart = null; jobUi.sizeDelta = new Vector2(18 + n * 74, 76); }
            for (int i = 0; i < n; i++)
            {
                float x = (jobHeart == null ? 46 : 112) + i * 74; var back = Ui.Panel("Sight", jobUi, Color.white, true); back.type = Image.Type.Simple; back.raycastTarget = false; Ui.Place(back.rectTransform, new Vector2(0, 0.5f), mid, new Vector2(x, 0), new Vector2(62, 62));
                var art = Hud.Art(back.transform, ActIcons.Art(flyJob.Stops[i].Icon) ?? Icons.Get("camera"), Vector2.zero, 42); var tick = Hud.Art(back.transform, Icons.Get("check"), new Vector2(18, -18), 28); tick.color = Hud.Mint; jobPics.Add((back, art, tick));
            }
            // The picture hanging over where to go next.
            var pin = Ui.Panel("Next", flyUi, Color.white, true); pin.type = Image.Type.Simple; pin.raycastTarget = false; Ui.Shadow(pin, 0.35f, 6); jobPin = pin.rectTransform; jobPin.SetAsFirstSibling(); Ui.Place(jobPin, Vector2.zero, mid, Vector2.zero, new Vector2(74, 74)); jobPinArt = Hud.Art(jobPin, Icons.Get("pin"), Vector2.zero, 50);
            jobFar = Ui.Label("Far", jobPin, "", 22, Color.white, true, TextAnchor.MiddleCenter); Ui.Place(jobFar.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0, -2), new Vector2(150, 30)); var edge = jobFar.gameObject.AddComponent<Outline>(); edge.effectColor = new Color(0, 0, 0, 0.7f);
            // The big green button when it's time to jump.
            jumpButton = Hud.RoundButton(flyUi, "check", Hud.Mint, Hud.Ink, 150, () => { if (odd != null) odd.Drop?.Invoke(); else JumpersAway(); }, out var jump); jump.type = Image.Type.Simple; Ui.Place(jump.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-330, 150), new Vector2(150, 150));
            foreach (Transform c in jump.transform) c.gameObject.SetActive(false); Hud.Art(jump.transform, ActIcons.Art(odd != null ? odd.Key == "fire" ? "droplet" : "package" : "parachute"), Vector2.zero, 96); jumpButton.gameObject.SetActive(false);
        }

        void JobHudTick(FlyJob j)
        {
            if (jobUi == null) return;
            if ((j.Kind == 3 || j.Kind == 5) && jobHeart != null) { jobHeart.fillAmount = flyRadar; jobHeart.color = flyRadar > 0.6f && Mathf.Repeat(Time.time, 0.4f) < 0.2f ? Color.white : Shapes.Hex("#FF3B30"); }
            else if (jobHeart != null) { jobHeart.fillAmount = 0.08f + 0.92f * j.Mood; jobHeart.color = j.Mood > 0.7f ? Shapes.Hex("#FF5C7A") : j.Mood > 0.35f ? Hud.Gold : Hud.Coral; }
            var next = j.Next; for (int i = 0; i < jobPics.Count; i++) { var s = j.Stops[i]; var (back, art, tick) = jobPics[i]; back.color = s.Done ? new Color(1, 1, 1, 0.35f) : s == next ? Color.white : new Color(1, 1, 1, 0.65f); On(tick.gameObject, s.Done); }
            Vector3 at = next != null ? next.At + Vector3.up * (j.Kind == 1 || j.Kind == 5 ? 0 : j.Kind == 3 ? 9 : 60) : (j.Kind == 5 ? HatchAt : j.Land.Mid) + Vector3.up * 12; var cam = Rig.Cam; var v = cam.WorldToViewportPoint(at); float w = flyUi.rect.width, h = flyUi.rect.height;
            var p = new Vector2((v.x - 0.5f) * w, (v.y - 0.5f) * h); if (v.z < 0) p = -p * 9; bool off = v.z < 0 || Mathf.Abs(p.x) > w * 0.5f - 60 || p.y > h * 0.5f - 60 || p.y < -h * 0.5f + 60;
            if (off) { float k = PocketPet.Num.Max(Mathf.Abs(p.x) / (w * 0.5f - 70), Mathf.Abs(p.y) / (h * 0.5f - 150), 1); p /= k; }
            // Clear of the row of pictures at the top.
            p.y = Mathf.Min(p.y, h * 0.5f - 210); jobPin.anchoredPosition = new Vector2(p.x + w / 2, p.y + h / 2);
            var pic = ActIcons.Art(next != null ? next.Icon : j.Land.Icon); if (pic != null) { jobPinArt.sprite = pic; jobPinArt.color = Color.white; }
            float far = new Vector2(at.x - flyer.Pos.x, at.z - flyer.Pos.z).magnitude; bool jump = j.Kind == 1 && next != null && flyer.Pos.y < next.Low;
            jobFar.text = jump ? Mathf.RoundToInt(flyer.Pos.y * 3.28f / 50) * 50 + " / 2,000 ft" : far > 950 ? (far / 1609).ToString("0.0") + " mi" : Mathf.RoundToInt(far * 1.0936f / 10) * 10 + " yd";
            On(jobPin.gameObject, j.Kind == 5 || !(next == null && flyer.OnGround && StripAt(flyer.Pos, 40) == j.Land));
            jumpButton.transform.localScale = Vector3.one * (1 + 0.05f * Mathf.Sin(Time.time * 8));
        }
    }
}
