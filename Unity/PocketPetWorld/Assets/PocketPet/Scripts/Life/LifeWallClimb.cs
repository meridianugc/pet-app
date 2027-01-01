using UnityEngine;

namespace PocketPet
{
    /// Climbing by hand. Come up to any wall outdoors that's too tall to jump over and Jump says Climb: the stick then
    /// takes you up, down and sideways over it, in and out with its ledges and window frames (a small picture of the wall
    /// in front of you says where it really is). At the top you pull yourself up onto whatever is there. Jump lets go.
    public partial class Life
    {
        const float WallGap = 0.36f, WallHalf = 1.5f, WallEye = 1.35f, WallBack = 0.9f;

        bool onWall; int wallPart;                      // 0 climbing, 1 pulling yourself up over the edge, 2 round something that sticks out
        Vector3 wallInto; float wallWent, wallAsked = -9; Vector3 wallAskedAt;
        GunProbe.Look wallLook; float wallLookAt = -9;   // the wall as last seen
        Vector3 mantleFrom, mantleTo, mantleEdge; float mantleAt, mantleTime, mantleOut;
        // The wall in front of you while you're still on your feet.
        GunProbe.Look faceLook; float faceAt = -9, faceAsk = -9, faceFar; Vector3 faceMe, faceDir; bool faceGood;

        /// Outdoors, where walls can be climbed: anywhere but in rooms, garages and under the ground.
        bool CanClimbWalls => GunProbe.Works && Town.I != null && !Inside && !AtWork && ShopIn == null && !InTower && !Deployed && Basement.Here == null && !Lab.Down && Vessel.Here == null && ParkingGarage.At(You.transform.position) == null;

        /// Could you stand on the ground here? Asked from up on a roof too, where only the roof's edges count otherwise.
        bool CanStandAt(Vector3 p)
        {
            var on = Rooftops.On; Rooftops.On = null; p.y = 0;
            bool ok = ParkingGarage.At(p) == null && FeetOk(p, p, out _);
            Rooftops.On = on; return ok;
        }

        // ---------- Finding a wall ----------

        /// Is there a wall right ahead that you could climb? waiting: it's still being looked at.
        bool WallAhead(Vector3 me, Vector3 dir, out bool waiting)
        {
            waiting = false;
            if (!CanClimbWalls) return false;
            float feet = Rooftops.On != null ? Rooftops.On.Y : SandFeet.Ground(me), hit = -1;
            for (float d = 0.15f; d < 1.5f && hit < 0; d += 0.15f)
            {
                var p = me + dir * d;
                if (Rooftops.On != null ? RoofMap.At(p) > feet + 1.3f : !FeetOk(me + dir * (d - 0.15f), p, out _)) hit = d;
            }
            if (hit < 0) return false;
            bool fresh = Time.time - faceAt < 0.8f && (faceMe - me).sqrMagnitude < 0.16f && Vector3.Dot(faceDir, dir) > 0.94f;
            if (!fresh || Time.time - faceAt > 0.3f)
            {
                if (Time.time - faceAsk > 0.12f)
                {
                    var from = me; from.y = feet + WallEye; float far = hit;
                    if (GunProbe.AskWall(from, dir, WallHalf, look =>
                    {
                        faceLook = look; faceAt = Time.time; faceMe = me; faceDir = dir;
                        faceGood = IsWall(look, feet, far, out faceFar);
                    })) faceAsk = Time.time;
                }
                waiting = !fresh;
            }
            return fresh && faceGood;
        }

        /// Something to hold on to nearly all the way from your knees to over your head.
        static bool IsWall(GunProbe.Look look, float feet, float hit, out float far)
        {
            var rows = new System.Collections.Generic.List<float>();
            for (float y = feet + 0.5f; y < feet + 2.3f; y += 0.19f) rows.Add(Near(look, -0.3f, 0.3f, y, y));
            rows.Sort(); far = rows[0];
            // The nearest thing may be a planter or a step in front of it: the wall is what most of the rows are on.
            for (int i = 0; i < rows.Count && rows[i] < hit + 1.7f; i++)
            {
                int on = 0; for (int j = i; j < rows.Count && rows[j] < rows[i] + 0.7f; j++) on++;
                if (on >= rows.Count * 0.6f) { far = rows[i]; return true; }
            }
            return false;
        }

        /// How far the nearest thing in this part of the picture is, along the way it looks. s is sideways from the
        /// middle, y a height in the world. 99: nothing.
        static float Near(GunProbe.Look look, float s0, float s1, float y0, float y1)
        {
            int n = look.Size; float best = 99;
            int Col(float s) => Mathf.Clamp(Mathf.FloorToInt((s / look.Half * 0.5f + 0.5f) * n), 0, n - 1);
            int Row(float y) => Mathf.FloorToInt(((y - look.Origin.y) / look.Half * 0.5f + 0.5f) * n);
            int r0 = Mathf.Max(0, Row(y0)), r1 = Mathf.Min(n - 1, Row(y1)), c0 = Col(s0), c1 = Col(s1);
            for (int r = r0; r <= r1; r++) for (int c = c0; c <= c1; c++) { float d = look.Far[r * n + c]; if (d >= 0 && d < best) best = d; }
            return best;
        }

        /// Straight into the wall, from how much further off it is on one side than on the other.
        static Vector3 Into(GunProbe.Look look)
        {
            int n = look.Size; var all = new System.Collections.Generic.List<float>(); int a = n / 2 - 3, b = n / 2 + 2; float wide = (b - a) * look.Half * 2 / n;
            for (int r = 1; r < n - 1; r++) { float l = look.Far[r * n + a], q = look.Far[r * n + b]; if (l >= 0 && q >= 0 && Mathf.Abs(l - q) < wide) all.Add((q - l) / wide); }
            if (all.Count < 4) return look.Forward;
            all.Sort(); var w = look.Right + look.Forward * all[all.Count / 2];
            return Vector3.Cross(w, Vector3.up).normalized;
        }

        // ---------- On it ----------

        void GetOnWall()
        {
            if (You.Current != null) You.ResetAll();
            if (Speed == 0) SetSpeed(1);
            gunOut = false; firing = false; leapWanted = -1; ladderNear = null;
            var p = You.transform.position; p.y = Rooftops.On != null ? Rooftops.On.Y : SandFeet.Ground(p);
            onWall = true; wallPart = 0; wallWent = 0; wallInto = Into(faceLook); wallLook = faceLook; wallLookAt = faceAt; wallAsked = -9;
            Rooftops.On = null; Rooftops.Aloft = true;
            p.y += 0.25f; You.transform.position = upLast = p; You.InAir = true; You.Carry = Vector3.zero;
            You.Look.Play("idle", true, true); Sfx("impactGeneric_light_000", 0.35f);
        }

        void WallMove(float dt)
        {
            if (wallPart == 1) { MantleMove(dt); return; }
            if (wallPart == 2) { RoundMove(dt); return; }
            var t = You.transform; var p = t.position; var side = Vector3.Cross(Vector3.up, wallInto);
            var stick = Hud.Stick != null ? Hud.Stick.Value : Vector2.zero; if (stick.sqrMagnitude < 0.03f) stick = Vector2.zero;
            float quick = You.Run ? 1.55f : 1, x = stick.x * 1.35f * quick, y = stick.y * 1.55f * quick;
            if (Mathf.Abs(x) < 0.3f * Mathf.Abs(y)) x = 0; if (Mathf.Abs(y) < 0.3f * Mathf.Abs(x)) y = 0;     // a thumb is never quite straight
            if (Time.time - wallLookAt > 0.9f) x = y = 0;

            var w = wallLook; float body = Vector3.Dot(p - w.Origin, w.Forward), off = Vector3.Dot(p - w.Origin, w.Right), feet = p.y;
            float N(float s0, float s1, float y0, float y1) => Near(w, off + s0, off + s1, feet + y0, feet + y1);
            if (y > 0)
            {
                // Something sticks out over your head further than you could lean round.
                if (N(-0.25f, 0.25f, 1.95f, 2.45f) < body - 0.55f) { if (RoundTheLip(p, feet)) return; AskRound(p); y = 0; }
                if (TopEdge(w, off, feet, body, out float edge))
                {
                    var over = p; over.y = edge; RoofMap.Look(over + wallInto * 1.5f);
                    // The top of a dumpster or a pile of bags, and the wall goes on behind it: not over it and down into the gap.
                    bool more = N(-0.25f, 0.25f, edge - feet + 0.3f, edge - feet + 1.2f) < body + 2.2f;
                    if (feet > edge - 1.75f && OverTheEdge(p, wallInto, edge, out var land) && !(more && land.y < SandFeet.Ground(land) + 0.5f)) { StartMantle(new Vector3(p.x, edge, p.z) + wallInto * (WallGap - 0.05f), wallInto, land); return; }
                    // A ledge too narrow to stand on: past it, if the wall goes on above.
                    if (!(more && RoofMap.Knows(over)) && feet + y * dt > edge - 1.2f) y = Mathf.Max(0, (edge - 1.2f - feet) / Mathf.Max(dt, 1e-3f));
                }
            }
            if (x != 0)
            {
                float e = Mathf.Sign(x), next = N(e > 0 ? 0.35f : -0.8f, e > 0 ? 0.8f : -0.35f, 0.9f, 1.9f);
                if (next > body + WallGap + 0.8f || next < body - 0.4f) x = 0;
            }
            var go = new Vector2(x, y);
            p += side * x * dt + Vector3.up * y * dt; wallWent += go.magnitude * dt;
            // In and out with whatever the wall does.
            float at = N(-0.28f, 0.28f, 0.1f, 1.85f);
            if (at < 50) p += w.Forward * Mathf.Clamp(Mathf.Clamp(at - WallGap - body, -1.2f, 1.2f), -2.4f * dt, 2.4f * dt);

            // Down on something.
            if (y < 0)
            {
                float ground = SandFeet.Ground(p), roof = RoofMap.Knows(p, 1, 8) ? RoofMap.Floor(p) : -99;
                if (feet > ground + 3) RoofMap.Look(p);
                if (roof > ground + 0.5f && roof < feet + 0.3f && p.y <= roof + 0.05f && RoofMap.Land(p - wallInto * 0.25f, out float stand) && Mathf.Abs(stand - roof) < 0.4f) { OffWall(p - wallInto * 0.25f, stand, Rooftops.Found); return; }
                if (p.y <= ground + 0.05f)
                {
                    foreach (float d in new[] { 0, 0.15f, 0.3f, 0.5f, 0.8f }) if (CanStandAt(p - wallInto * d)) { OffWall(p - wallInto * d, 0, null); return; }
                    p.y = ground + 0.05f;
                }
            }

            // Look again once you've moved.
            if (Time.time - wallAsked > 0.11f && ((p - wallAskedAt).sqrMagnitude > 0.008f || Time.time - wallLookAt > 0.45f))
            {
                wallAsked = Time.time; wallAskedAt = p; var into = wallInto;
                GunProbe.AskWall(p - into * WallBack + Vector3.up * WallEye, into, WallHalf, look =>
                {
                    if (!onWall || wallPart != 0) return;
                    wallLook = look; wallLookAt = Time.time;
                    var n = Into(look); if (Vector3.Angle(n, wallInto) < 40) wallInto = Vector3.Slerp(wallInto, n, 0.35f);
                });
            }
            t.position = upLast = p;
            t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(wallInto), 1 - Mathf.Exp(-dt * 12));
            Rig.EyesBack = -wallInto * 0.34f;
            if (Rig.Eyes && Rig.LookedAgo > 1) Rig.ShoulderPitch = Mathf.Lerp(Rig.ShoulderPitch, y < 0 ? 26 : y > 0 ? -16 : Rig.ShoulderPitch, 1 - Mathf.Exp(-dt * 3));
            if (go.sqrMagnitude > 0.01f && Mathf.FloorToInt(wallWent / 0.35f) != Mathf.FloorToInt((wallWent - go.magnitude * dt) / 0.35f)) Sfx("footstep_concrete_00" + Random.Range(0, 5), 0.14f);
            var pose = ClimbPose.On(You.Look); pose.Reach = (side * x + Vector3.up * y).normalized; pose.Wall(p, wallInto, wallWent, OnTheWall);
        }

        /// The nearest spot on the wall to a hand or a foot.
        Vector3 OnTheWall(Vector3 q)
        {
            float s = Vector3.Dot(q - wallLook.Origin, wallLook.Right), far = Near(wallLook, s - 0.05f, s + 0.05f, q.y - 0.05f, q.y + 0.05f), body = Vector3.Dot(q - wallLook.Origin, wallLook.Forward);
            return q + wallLook.Forward * (Mathf.Clamp(far, body + 0.12f, body + 0.5f) - body);
        }

        /// Where the wall in front of you ends, if that's in the picture: open air over it for a person to get through.
        static bool TopEdge(GunProbe.Look w, float off, float feet, float body, out float edge)
        {
            float top = w.Origin.y + w.Half; edge = 0;
            for (float y = feet + 0.4f; y < Mathf.Min(feet + 2.5f, top - 0.35f); y += 0.09f)
                if (Near(w, off - 0.25f, off + 0.25f, y, Mathf.Min(y + 0.9f, top)) > body + WallGap + 0.7f) { edge = y; return true; }
            return false;
        }

        /// Under the eaves: a hand out to the rim, and round it onto the roof.
        bool RoundTheLip(Vector3 p, float feet)
        {
            RoofMap.Look(p); if (!RoofMap.Knows(p, 1.5f)) return false;
            float lip = RoofMap.At(p); if (lip < feet + 1.5f || lip > feet + 3.0f) return false;
            for (float d = 0.1f; d < 1.9f; d += 0.1f)
            {
                var rim = p - wallInto * d; float high = RoofMap.At(rim); if (high > lip + 0.4f) return false;
                if (high > feet + 1) { lip = high; continue; }
                if (!OverTheEdge(rim, wallInto, lip, out var land)) return false;
                var edge = rim + wallInto * 0.08f; edge.y = lip; StartMantle(edge, wallInto, land); mantleOut = d + 0.2f; mantleTime += d * 0.3f; return true;
            }
            return false;
        }

        // ---------- Round an awning ----------

        Vector3 roundFrom, roundLip; float roundAsked = -9, roundAt, roundTime, roundOut, roundUp;

        /// An awning, a sign or a balcony over your head, and the wall goes on above it: a wider picture from further
        /// back says how far it sticks out and where there's room for you on the wall again.
        void AskRound(Vector3 p)
        {
            if (Time.time - roundAsked < 0.5f) return;
            const float Back = 2.3f, Up = 3.6f, Tall = 2.6f; float feet = p.y; var into = wallInto;
            if (!GunProbe.AskWall(p - into * Back + Vector3.up * Up, into, Tall, look =>
            {
                if (!onWall || wallPart != 0 || (You.transform.position - p).sqrMagnitude > 0.04f) return;
                float D(float y) => Near(look, -0.3f, 0.3f, y, y);
                const float Row = 0.16f;
                for (float up = 2; up < 4.2f; up += Row)
                {
                    int rows = 0, wall = 0; bool room = true;
                    for (float y = up; y < up + 1.9f && room; y += Row) { float d = D(feet + y); rows++; room = d > Back - 0.1f; if (d < Back + 1.1f) wall++; }
                    if (!room || wall < rows * 0.6f) continue;
                    float near = 99, lip = up; for (float y = 1.5f; y < up; y += Row) { float d = D(feet + y); if (d < near - 0.02f) { near = d; lip = y; } }
                    if (near < 0.2f) return;        // further than anyone could reach round
                    roundFrom = p; roundOut = Mathf.Max(0, Back - near) + 0.4f; roundUp = up + 0.1f; roundLip = p - into * (Back - near) + Vector3.up * (lip + 0.1f);
                    roundAt = 0; roundTime = 0.4f + 0.35f * roundOut + 0.4f * roundUp; wallPart = 2; return;
                }
            })) return;
            roundAsked = Time.time;
        }

        /// Out to its edge, up past it by the hands, and back in to the wall.
        void RoundMove(float dt)
        {
            roundAt = Mathf.Min(1, roundAt + dt / roundTime); float k = roundAt;
            float Ease(float a, float b) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, k));
            var p = roundFrom - wallInto * roundOut * Ease(0, 0.25f) * (1 - Ease(0.75f, 1)) + Vector3.up * roundUp * Ease(0.18f, 0.8f);
            You.transform.position = upLast = p; You.transform.rotation = Quaternion.Slerp(You.transform.rotation, Quaternion.LookRotation(wallInto), 1 - Mathf.Exp(-dt * 12));
            var side = Vector3.Cross(Vector3.up, wallInto) * 0.25f; ClimbPose.On(You.Look).Hang(roundLip - side, roundLip + side, wallInto, k > 0.1f && k < 0.72f);
            Rig.EyesBack = -wallInto * 0.34f;
            if (k >= 1) { wallPart = 0; wallLookAt = wallAsked = roundAsked = -9; Sfx("footstep_concrete_00" + Random.Range(0, 5), 0.3f); }
        }

        /// Somewhere to stand just past the edge you're hanging from.
        bool OverTheEdge(Vector3 body, Vector3 into, float edge, out Vector3 land)
        {
            land = default; var look = body + into * 1.5f; look.y = edge; RoofMap.Look(look);
            if (!RoofMap.Knows(look, 2)) return false;
            // Straight ahead first, then a step to either side: at the top of a steep gable only the ridge will hold you.
            // In Karsa you're past the ladder's rails before you let go, and down on the roof rather than up on the wall round it.
            bool past = OnLadder && !onWall && InKarsaCity; for (int go = past ? 0 : 1; go < 2; go++)
            for (int i = 0; i < 7; i++) for (float d = go == 0 ? 1.15f : 0.55f; d < 2.9f; d += 0.1f)
            {
                var q = body + into * d + Vector3.Cross(Vector3.up, into) * ((i + 1) / 2 * (i % 2 == 0 ? -0.3f : 0.3f));
                if (!RoofMap.Land(q, out float y) || y < edge - 3.2f || y > edge + 0.5f) continue;
                if (RoofMap.Peak(body + into * WallGap, q) > edge + 1.0f) { if (past && go == 0) continue; break; }
                if (go == 0) { bool lower = false; for (float e = 0.2f; e < 1 && !lower; e += 0.2f) { float h = RoofMap.Floor(q + into * e); lower = h < y - 0.3f && h > y - 1.6f; } if (lower) continue; }
                q.y = y; land = q; return true;
            }
            return false;
        }

        // ---------- Up over the edge ----------

        void StartMantle(Vector3 edge, Vector3 into, Vector3 land)
        {
            onWall = true; wallPart = 1; wallInto = into; mantleEdge = edge; mantleFrom = You.transform.position; mantleTo = land; mantleAt = 0; mantleOut = 0;
            float up = Mathf.Max(edge.y, land.y) - mantleFrom.y; mantleTime = 0.35f + 0.3f * Mathf.Max(0.4f, up) + 0.1f * Flat(land - mantleFrom).magnitude + 0.22f * Mathf.Max(0, edge.y - land.y - 0.8f);
            Rooftops.On = null; Rooftops.Aloft = true; You.InAir = true;
        }

        void MantleMove(float dt)
        {
            mantleAt = Mathf.Min(1, mantleAt + dt / mantleTime); float k = mantleAt, over = Mathf.Max(mantleEdge.y + 0.04f, mantleTo.y);
            var p = Vector3.Lerp(mantleFrom, mantleTo, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.45f, 1, k)));
            // Out round whatever sticks out over you, and back in on top of it.
            p -= wallInto * mantleOut * Mathf.SmoothStep(0, 1, k / 0.3f) * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.5f, 0.85f, k)));
            p.y = k < 0.65f ? Mathf.Lerp(mantleFrom.y, over, Mathf.SmoothStep(0, 1, k / 0.65f)) : Mathf.Lerp(over, mantleTo.y, Mathf.InverseLerp(0.8f, 1, k));
            You.transform.position = upLast = p;
            You.transform.rotation = Quaternion.Slerp(You.transform.rotation, Quaternion.LookRotation(wallInto), 1 - Mathf.Exp(-dt * 12));
            var pose = ClimbPose.On(You.Look); var side = Vector3.Cross(Vector3.up, wallInto) * 0.25f;
            pose.Hang(mantleEdge - side, mantleEdge + side, wallInto, k < 0.7f);
            pose.Tuck = 0.45f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.3f, 0.6f, k)) * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.75f, 1, k)));
            Rig.EyesBack = -wallInto * 0.34f * (1 - Mathf.InverseLerp(0.4f, 0.7f, k));
            if (Rig.Eyes && Rig.LookedAgo > 1) Rig.ShoulderPitch = Mathf.Lerp(Rig.ShoulderPitch, 4, 1 - Mathf.Exp(-dt * 4));
            if (k >= 1) OffWall(mantleTo, mantleTo.y, Rooftops.Found);
        }

        void OffWall(Vector3 at, float y, Rooftops.Deck deck)
        {
            DropLadder(); at.y = y; if (deck != null && deck.Mapped) deck.Y = y;
            Rooftops.On = deck; Rooftops.Aloft = deck != null; You.transform.position = upLast = at; You.Look.Play("idle");
            Sfx("footstep_concrete_00" + Random.Range(0, 5), 0.6f);
        }

        /// Jump, on a wall: push off and drop to whatever is below.
        void WallLetGo()
        {
            if (wallPart != 0) return;
            var p = You.transform.position; var back = -wallInto; float ground = SandFeet.Ground(p);
            RoofMap.Look(p);
            foreach (float d in new[] { 0.7f, 1.0f, 0.4f, 1.4f, 0.15f, 2.0f })
            {
                var q = p + back * d; Rooftops.Deck deck = null; float y = 0;
                if (RoofMap.Knows(p, 2.2f, 10) && RoofMap.Land(q, out float roof) && roof < p.y + 0.2f && roof > SandFeet.Ground(q) + 1.2f) { deck = Rooftops.Found; y = roof; }
                else if (!CanStandAt(q)) continue;
                DropLadder(); FallTo(p, back, q, deck, y); return;
            }
        }

        /// Off whatever you were on, down to here.
        void FallTo(Vector3 from, Vector3 dir, Vector3 to, Rooftops.Deck deck, float y)
        {
            float low = deck != null ? y : SandFeet.Ground(to);
            hurdle = new Hurdle { From = Flat(from), Dir = dir, Near = 0.05f, Far = 0.2f, Land = Flat(to), LandY = deck != null ? y : 0, Low = low, Deck = deck, FromUp = true, Fly = true, Drop = from.y - low, Time = FallTime(from.y - low, 0.6f) };
            hurdleOn = true; StartLeap();
        }

        // ---------- On a roof nobody filed ----------

        /// Your feet follow the roof as it's drawn. Down on the ground again, you're just walking.
        void FeetOnRoof(ref Vector3 me)
        {
            var on = Rooftops.On; RoofMap.Look(me, !You.Moving);
            if (!RoofMap.Knows(me)) return;
            float h = RoofMap.Floor(me);
            if (Mathf.Abs(h - on.Y) < 0.7f) on.Y = Mathf.Lerp(on.Y, h, 1 - Mathf.Exp(-Time.deltaTime * 16));
            else if (h < on.Y)
            {
                // What you stood on is gone (a truck that drove off).
                var land = me; bool roof = RoofMap.Land(land, out float y) && y > SandFeet.Ground(land) + 1.2f;
                if (roof || CanStandAt(land)) { FallTo(me, You.Heading, land, roof ? on : null, y); return; }
            }
            if (on.Y - SandFeet.Ground(me) < 0.35f && CanStandAt(me)) { Rooftops.On = null; Rooftops.Aloft = false; me.y = 0; You.transform.position = me; }
        }

        /// Up on a roof that was filed by hand, once it's been seen from above: its real edges count from then on.
        void KnowTheRoof(Vector3 me)
        {
            var on = Rooftops.On; if (on == null || on.Mapped || on.Kept || on.Area.width < 3.2f || on.Area.height < 3.2f || !CanClimbWalls) return;
            RoofMap.Look(me, true);
            if (!RoofMap.Knows(me) || !RoofMap.Land(me, out float y) || Mathf.Abs(y - on.Y) > 0.3f) return;
            Rooftops.Found.Y = on.Y; Rooftops.On = Rooftops.Found;
        }
    }
}
