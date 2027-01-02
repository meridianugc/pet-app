using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Maple Police cruisers come after you when you're wanted and in a car: lights flashing,
    /// siren wailing. Box you in and stop, and they pull you out. Outrun them, break the line
    /// of sight, and the wanted level fades. Plus crew jobs: guard a drop or hit a Viper stash,
    /// and the odd Viper ambush when you're out at night with a lot of dirty cash.
    public partial class Life
    {
        class Cruiser
        {
            public Car Car;
            public float Speed, Pinned, Leave = -1;
            public bool Swat, Deployed;
            public readonly List<CarDoor> Doors = new List<CarDoor>();
            public Renderer Red, Blue;
            public Light Lamp;
        }

        readonly List<Cruiser> cruisers = new List<Cruiser>();
        static readonly Car.Model PoliceModel = new Car.Model { Brand = "Maple", Name = "Police", Kit = "police", Price = 0, TopSpeed = 24, Accel = 8, Paint = "#1E2A50" };
        float cruiserClock;
        AudioSource siren;

        /// The nearest spot on a street, at home and abroad. y: about how high you are, so it's not the bridge over you.
        bool StreetPoint(Vector3 near, float y, out Vector3 at)
        {
            at = default; if (LandHere == null) { var n = Town.NearestNode(near); if (n != null) at = n.P; return n != null; }
            EnsureRoadGraph(); if (CurbNear(near, out at, out _) < 0) return false; at.y = PocketPet.Town.GroundY(at.x, at.z, y); return true;
        }

        void ChaseTick(float dt)
        {
            copSeen = false;
            var target = MePos;
            bool onFoot = !InCar && !PlaneUp && Save.wanted >= 2 && !HiddenAt(target);
            int want = Save.wanted <= 0 ? 0 : InCar ? Mathf.Min(Save.wanted, 3) : onFoot ? Mathf.Min(Save.wanted - 1, 3) : 0;
            int live = cruisers.FindAll(c => c.Leave < 0 && !c.Swat).Count;
            cruiserClock -= dt;
            if (live < want && cruiserClock <= 0)
            {
                cruiserClock = 6;
                for (int tries = 0; tries < 12; tries++)
                {
                    var p = target + Quaternion.Euler(0, Random.Range(0, 360f), 0) * Vector3.forward * Random.Range(34f, 46f);
                    if (!StreetPoint(p, target.y, out var at)) break;
                    if (Flat(at - target).magnitude < 26) continue;
                    SpawnCruiser(at, Quaternion.LookRotation(Flat(target - at) + Vector3.forward * 1e-4f).eulerAngles.y);
                    break;
                }
            }
            if (want == 0) foreach (var c in cruisers) if (c.Leave < 0 && !(c.Swat && Save.wanted >= 5)) c.Leave = Time.time;

            bool flash = Mathf.Repeat(Time.time * 3.2f, 1) < 0.5f;
            for (int i = cruisers.Count - 1; i >= 0; i--)
            {
                var c = cruisers[i];
                if (c.Car == null) { cruisers.RemoveAt(i); continue; }
                var pos = c.Car.transform.position;
                var to = Flat(target - pos);
                float d = to.magnitude;
                if (c.Deployed && c.Leave >= 0 && d < 70 && InView(pos)) c.Leave = Mathf.Max(c.Leave, Time.time - 6);
                if (c.Leave >= 0 && (Time.time - c.Leave > 8 || d > 70)) { Car.All.Remove(c.Car); Destroy(c.Car.gameObject); cruisers.RemoveAt(i); continue; }

                // Chase: steer at you, slow down when close so they box you in instead of ramming.
                var dir = c.Leave >= 0 ? c.Car.transform.forward : to.normalized;
                float top = c.Leave >= 0 ? 10 : Mathf.Lerp(8, 17 + Save.wanted * 2.2f, Mathf.InverseLerp(5, 22, d));
                if (!InCar && d < (c.Swat ? 13 : 17) || c.Deployed) top = 0;
                if (hurtCars.TryGetValue(c.Car, out var shot)) { if (shot.Driver) { top = 0; dir = Quaternion.Euler(0, 25, 0) * c.Car.transform.forward; } else if (shot.Flat != 0) { top *= 0.5f; dir = Quaternion.Euler(0, Mathf.Sin(Time.time * 5) * 14, 0) * dir; } }
                if (!c.Swat && !c.Deployed && !InCar && c.Leave < 0 && c.Speed < 0.6f && d < 24 && !(shot != null && shot.Driver)) CopsOut(c);
                c.Speed = Mathf.MoveTowards(c.Speed, top, (top > c.Speed ? 9 : 16) * dt);
                float yaw = c.Car.transform.eulerAngles.y;
                float wantYaw = Quaternion.LookRotation(dir + Vector3.forward * 1e-4f).eulerAngles.y;
                float rate = Mathf.Lerp(160, 70, Mathf.InverseLerp(4, 20, c.Speed));
                yaw = Mathf.MoveTowardsAngle(yaw, wantYaw, rate * dt);
                var fwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                var next = pos + fwd * c.Speed * dt;
                if (!Town.Walkable(next + fwd * 2.2f))
                {
                    // A wall ahead: try steering left or right around it.
                    bool turned = false;
                    foreach (var off in new[] { 45f, -45f, 90f, -90f })
                    {
                        var f2 = Quaternion.Euler(0, yaw + off, 0) * Vector3.forward;
                        if (Town.Walkable(pos + f2 * 3)) { yaw = Mathf.MoveTowardsAngle(c.Car.transform.eulerAngles.y, yaw + off, rate * 1.5f * dt); turned = true; break; }
                    }
                    c.Speed *= turned ? 0.9f : 0.3f;
                    fwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                    next = pos + fwd * c.Speed * dt;
                    if (!Town.Walkable(next + fwd * 1.5f)) next = pos;
                }
                if (next.z < -5000) next.y = PocketPet.Town.GroundY(next.x, next.z, pos.y);
                c.Car.Drive(next, Quaternion.Euler(0, yaw, 0), c.Speed, top < c.Speed - 1);

                // The light bar.
                c.Red.sharedMaterial = flash ? SirenOn(true) : SirenOff;
                c.Blue.sharedMaterial = !flash ? SirenOn(false) : SirenOff;
                c.Lamp.color = flash ? Shapes.Hex("#FF3B30") : Shapes.Hex("#2F6BFF");
                c.Lamp.intensity = darkness > 0.3f ? 3 : 1.6f;

                // Pulled over: a cruiser right on you while you're barely moving.
                if (c.Leave < 0 && InCar && d < 5.5f && Mathf.Abs(MyCar.Speed) < 2.5f)
                {
                    c.Pinned += dt;
                    if (c.Pinned > 0.6f && Time.time - arrestShown > 1.5f) { arrestShown = Time.time; Hud.Say("Step out of the vehicle!", Hud.Coral, 1.4f); }
                    if (c.Pinned > 2.6f) { Arrested(); return; }
                }
                else c.Pinned = Mathf.Max(0, c.Pinned - dt);
                if (c.Leave < 0 && d < 38 && Clear(pos, target)) copSeen = true;
            }

            // The siren, louder as they get closer.
            if (siren == null)
            {
                siren = gameObject.AddComponent<AudioSource>();
                siren.clip = Siren();
                siren.loop = true; siren.volume = 0; siren.playOnAwake = false;
            }
            float near = float.MaxValue;
            foreach (var c in cruisers) if (c.Car != null && c.Leave < 0) near = Mathf.Min(near, (c.Car.transform.position - target).magnitude);
            float vol = near < 80 ? Mathf.Lerp(0.32f, 0.04f, near / 80f) : 0;
            if (vol > 0 && !siren.isPlaying) siren.Play();
            siren.volume = Mathf.MoveTowards(siren.volume, vol, Time.unscaledDeltaTime);
            if (siren.volume <= 0.001f && siren.isPlaying) siren.Stop();
        }

        static Material sirenRed, sirenBlue, sirenOff;
        static Material SirenOff => sirenOff ??= Shapes.Mat(Shapes.Hex("#3A3F4C"), 0.6f);
        static Material SirenOn(bool red) => red ? (sirenRed ??= Shapes.Glow(Shapes.Hex("#FF3B30"))) : (sirenBlue ??= Shapes.Glow(Shapes.Hex("#2F6BFF")));

        Cruiser SpawnCruiser(Vector3 at, float yaw, Car.Model model = null, string kit = "police")
        {
            var car = Car.Spawn(transform, model ?? PoliceModel, at, yaw, kit);
            car.Ai = true;
            var top = new GameObject("Light bar").transform;
            top.SetParent(car.Body, false);
            float roof = Catalog.LocalBounds(car.Body, car.Body).max.y;
            top.localPosition = new Vector3(0, roof + 0.06f, -0.1f);
            // The Blender cruiser has its own light bar (SirenR / SirenB); flash those instead.
            var red = BlenderCar.Part(car.Body, "SirenR")?.gameObject;
            var blue = BlenderCar.Part(car.Body, "SirenB")?.gameObject;
            if (red == null || blue == null)
            {
                red = Shapes.RoundedBox(top, new Vector3(-0.32f, 0, 0), new Vector3(0.5f, 0.14f, 0.26f), SirenOff, "Red", false, 0.04f);
                blue = Shapes.RoundedBox(top, new Vector3(0.32f, 0, 0), new Vector3(0.5f, 0.14f, 0.26f), SirenOff, "Blue", false, 0.04f);
            }
            else top.localPosition = new Vector3(0, roof - 0.1f, 0);
            var lamp = new GameObject("Siren light").AddComponent<Light>();
            lamp.transform.SetParent(top, false);
            lamp.transform.localPosition = new Vector3(0, 0.4f, 0);
            lamp.type = LightType.Point; lamp.range = 11; lamp.shadows = LightShadows.None;
            var cr = new Cruiser { Car = car, Red = red.GetComponent<Renderer>(), Blue = blue.GetComponent<Renderer>(), Lamp = lamp, Speed = 10 };
            cruisers.Add(cr);
            if (cruisers.Count == 1 && model == null) Toast("Police cruisers are after you! Outrun them and break their line of sight.", true);
            return cr;
        }

        void ClearCruisers()
        {
            foreach (var c in cruisers) if (c.Car != null) { Car.All.Remove(c.Car); Destroy(c.Car.gameObject); }
            cruisers.Clear();
            if (siren != null) { siren.Stop(); siren.volume = 0; }
        }

        static AudioClip sirenClip;

        /// A two-tone wail made on the fly.
        static AudioClip Siren()
        {
            if (sirenClip != null) return sirenClip;
            const int rate = 22050;
            float len = 2f;
            var data = new float[(int)(rate * len)];
            float phase = 0;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)rate;
                float hz = 650 + 260 * Mathf.Sin(t / len * Mathf.PI * 2);
                phase += 2 * Mathf.PI * hz / rate;
                data[i] = (Mathf.Sin(phase) * 0.6f + Mathf.Sin(phase * 2) * 0.15f) * 0.5f;
            }
            sirenClip = AudioClip.Create("siren", data.Length, 1, rate, false);
            sirenClip.SetData(data, 0);
            return sirenClip;
        }

        // ---------- Crew jobs ----------

        static readonly string[] JobNames = { "Guard the drop", "Hit the Viper stash" };
        int jobKind = -1, jobStage, jobWave, jobDay = -1, jobSpot;
        long jobUntil;
        GameObject jobLoot;
        float ambushClock = 60, jobClock = 30;

        bool CanTakeJob => Save.dealOn && Save.guns.Count > 0 && Save.runners > 0 && jobKind < 0 && jobDay != Save.day && NightOut((int)Save.minute);

        void OfferJob(bool asked)
        {
            if (!CanTakeJob) return;
            jobKind = Random.Range(0, JobNames.Length);
            jobSpot = Random.Range(0, RideSpots.Length);
            jobStage = 0; jobWave = 0;
            jobDay = Save.day;
            jobUntil = Now + 150;
            string who = RunnerName(Random.Range(0, Mathf.Max(1, Save.runners)));
            string place = RideSpots[jobSpot].name.TrimEnd('.');
            Buzz();
            string text = jobKind == 0
                ? "\"Drop going down at " + place + ". Vipers know about it. Watch my back?\"  $1,200"
                : "\"Found the Vipers' stash at " + place + ". Three guards. You in?\"  $1,800 + product";
            var go = RideSpots[jobSpot].at; string job = JobNames[jobKind];
            if (asked)
            {
                // You asked for work, so the route goes straight there.
                Toast("Text from " + who + ": " + text, false);
                SetWaypoint(go, job);
            }
            else
            {
                // A text out of nowhere never takes over the route you're on: tap Go if you want it.
                jobUntil = Now + 240;
                Notify("job" + Save.day + jobKind, who, text, "Go", () => SetWaypoint(go, job), 8, () => jobKind >= 0 && jobStage == 0);
            }
        }

        void JobTick(float dt)
        {
            if ((StoryOn || handOn) && jobKind < 0) return;
            // A rare Viper ambush when you're out late with a fat roll of dirty cash.
            if (Save.dealOn && Save.guns.Count > 0 && Save.dirty >= 800 && NightOut((int)Save.minute) && !InFight && jobKind < 0 && !InCar && !Inside && You.InTown(You.transform.position))
            {
                ambushClock -= dt;
                if (ambushClock <= 0)
                {
                    ambushClock = Random.Range(150f, 300f);
                    if (Random.value < 0.35f)
                    {
                        for (int i = 0; i < 2; i++)
                        {
                            var spot = You.transform.position + Quaternion.Euler(0, Random.Range(0, 360f), 0) * Vector3.forward * 15;
                            if (Town.Walkable(spot)) SpawnFoe(0, spot, i == 0 ? 5 : 6, 55, false);
                        }
                        Hud.Say("Vipers! They're after the cash!", Hud.Coral, 2.4f);
                        Toast("Viper ambush! Fight them off or run.", true);
                    }
                }
            }
            // Now and then the crew texts you a job after dark.
            if (CanTakeJob && !InFight)
            {
                jobClock -= dt;
                if (jobClock <= 0) { jobClock = 60; if (Random.value < 0.25f) OfferJob(false); }
            }
            if (jobKind < 0) return;
            var at = RideSpots[jobSpot].at;
            if (jobStage == 0)
            {
                if (Now > jobUntil) { if (waypointName == JobNames[jobKind]) Toast("The job fell through. You took too long.", true); EndJob(); return; }
                // The guards on the stash are there before you are, and don't know you're coming.
                if (!InCar && (You.transform.position - at).magnitude < (jobKind == 1 ? 36 : 11))
                {
                    jobStage = 1;
                    SetSpeed(1);
                    if (jobKind == 1)
                    {
                        jobLoot = new GameObject("Viper stash");
                        jobLoot.transform.SetParent(Town.transform, false);
                        jobLoot.transform.position = at + new Vector3(1.6f, 0, 1.2f);
                        var bag = Shapes.Mat(Shapes.Hex("#2E7D4F"), 0.3f);
                        Shapes.RoundedBox(jobLoot.transform, new Vector3(0, 0.3f, 0), new Vector3(0.9f, 0.6f, 0.6f), Shapes.Mat(Shapes.Hex("#8A6A45"), 0.2f), "Crate", false, 0.04f);
                        Shapes.RoundedBox(jobLoot.transform, new Vector3(0, 0.78f, 0), new Vector3(0.6f, 0.32f, 0.36f), bag, "Bag", false, 0.1f);
                        for (int i = 0; i < 3; i++) { var f = SpawnFoe(0, at + Quaternion.Euler(0, i * 120, 0) * Vector3.forward * 6, i == 1 ? 6 : 5, 65, true); f.Mission = true; MakeCalm(f, at); }
                        Toast("Three Vipers guard the stash, and they haven't seen you. Sneak up on them or go in loud.", true);
                    }
                    else
                    {
                        Toast("The drop's done. Now watch for Vipers...", false);
                        jobWave = 1;
                        for (int i = 0; i < 2; i++) SpawnFoe(0, at + Quaternion.Euler(0, 60 + i * 120, 0) * Vector3.forward * 13, 5, 55, true).Mission = true;
                    }
                    gunOut = CanFight;
                }
                return;
            }
            if (jobStage == 1 && foes.Exists(f => f.Mission && f.GaveUp))
            {
                // You walked off the job and the Vipers left too.
                gaveUpToast = false;
                Toast("You left the job, so it fell through.", true);
                EndJob();
                return;
            }
            if (jobStage == 1 && !foes.Exists(f => f.Mission && f.Active))
            {
                if (jobKind == 0 && jobWave == 1)
                {
                    jobWave = 2;
                    Hud.Say("More of them!", Hud.Coral, 2);
                    for (int i = 0; i < 3; i++) SpawnFoe(0, at + Quaternion.Euler(0, 200 + i * 60, 0) * Vector3.forward * 14, i == 0 ? 6 : 5, 60, true).Mission = true;
                    return;
                }
                if (jobKind == 0) { FinishJob(1200, "The drop went through. Your crew owes you one."); return; }
                jobStage = 2;
                var t = jobLoot.AddComponent<Thing>();
                t.Id = "stash"; t.Title = "Viper stash";
                t.Stand = jobLoot.transform.position + new Vector3(0, 0, -1.1f); t.Face = 0;
                var box = jobLoot.AddComponent<BoxCollider>(); box.center = new Vector3(0, 0.5f, 0); box.size = new Vector3(1.1f, 1.2f, 0.9f);
                t.Add(new Act { Name = "Grab the stash", Minutes = 3, Anim = "pickup", Loop = false, Line = "Thanks, Vipers.", OnDone = l => l.GrabStash() });
                Toast("Guards down. Grab the stash before they wake up!");
            }
        }

        void GrabStash()
        {
            int good = Random.Range(0, Crystal);
            Save.dealStock[good] += 6;
            FinishJob(1800, "You grabbed the stash: $1,800 and 6 " + Goods[good].name.ToLower() + ".");
        }

        void FinishJob(int pay, string text)
        {
            DirtyEarn(pay);
            Save.heat = Mathf.Min(100, Save.heat + 6);
            Burst(You.Head, CrewColor);
            Sfx("jingle_money", 0.6f);
            Toast(text + "  +$" + pay.ToString("N0") + " dirty");
            EndJob();
        }

        void EndJob()
        {
            if (jobLoot != null) Destroy(jobLoot);
            jobLoot = null;
            // Only take down the job's own route, never one you set yourself.
            if (jobKind >= 0 && waypoint != null && waypointName == JobNames[jobKind]) ClearWaypoint(false);
            jobKind = -1;
        }
    }
}
