using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Maple Police HQ in Maple City: officers walk between the doors and the lot, patrol
    /// cruisers pull out, drive a loop of the city and come back. And the response grows with
    /// the wanted level: a long chase brings backup (up to 3 stars), 3 stars puts roadblocks
    /// across the road ahead of your car, 4 stars sends the helicopter (its spotlight keeps you
    /// in sight unless you get inside or far away from it), 5 stars rolls out the SWAT van,
    /// which unloads an armored team.
    public partial class Life
    {
        class Patrol
        {
            public Car Car;
            public int Bay;
            public List<Vector3> Path = new List<Vector3>();
            public int Step;
            public float Wait, Speed;
            public bool Out;
        }

        class Officer { public Avatar Body; public Vector3 Home, Goal; public float Wait, NextLine; }

        class Roadblock { public GameObject Root; public Rect Solid; public float Until; }

        static readonly string[] OfficerLines =
        {
            "Coffee run after shift?", "Quiet on Grand today.", "Sarge wants the report by five.", "Anybody seen my radio?",
            "Back to the beat.", "Unit twelve, heading out.", "Long night yesterday.", "Keep it safe out there.",
        };

        readonly List<Patrol> patrols = new List<Patrol>();
        readonly List<Officer> officers = new List<Officer>();
        Roadblock roadblock;
        float roadblockClock, seenFor;
        Transform heli, heliRotor, heliTail;
        Light heliSpot;
        AudioSource heliSound;
        float swatClock;
        static readonly Car.Model SwatModel = new Car.Model { Brand = "Maple", Name = "SWAT", Kit = "van", Price = 0, TopSpeed = 20, Accel = 7, Paint = "#15171C" };

        void SetUpPolice()
        {
            if (Town == null || Town.HQBays.Count == 0) return;
            // Two patrol cars in empty bays.
            int made = 0;
            for (int i = 0; i < Town.HQBays.Count && made < 2; i++)
            {
                if (i % 3 == 1) continue;   // a parked cruiser is already there
                var at = Town.HQBays[i];
                var car = Car.Spawn(transform, PoliceModel, at, 180, "police");
                car.Ai = true;
                patrols.Add(new Patrol { Car = car, Bay = i, Wait = 8 + made * 25 });
                made++;
            }
            // Officers going in and out.
            for (int i = 0; i < 4; i++)
            {
                var body = Avatar.Spawn(Town.transform, i % 2 == 0 ? "Casual3_Male" : "Worker_Female", (i * 2) % 6, (i * 3) % 8, 2, 0, "Officer");
                var home = Town.HQDoor + new Vector3(-3 + i * 2, 0, 0.5f);
                body.transform.position = home;
                var cap = Shapes.Cylinder(body.transform, new Vector3(0, 1.82f, 0), new Vector3(0.3f, 0.06f, 0.3f), Shapes.Mat(Shapes.Hex("#1E2A50"), 0.4f), "Cap");
                cap.AddComponent<CapFollow>().Body = body;
                officers.Add(new Officer { Body = body, Home = home, Goal = home, Wait = 2 + i * 3, NextLine = Time.time + 10 + i * 6 });
            }
        }

        void PoliceTick(float dt)
        {
            if (Town == null) return;
            HQTick(dt);
            if (Save.wanted <= 0) { seenFor = 0; ClearRoadblock(); HeliTick(dt, false); return; }

            // Backup: a long chase where they keep seeing you climbs to 3 stars.
            if (copSeen) seenFor += dt;
            if (seenFor > 50 && Save.wanted < 3)
            {
                seenFor = 0;
                Save.wanted++;
                Toast("They called for backup. Wanted level " + Save.wanted + ".", true);
            }
            RoadblockTick(dt);
            HeliTick(dt, Save.wanted >= 4);
            SwatTick(dt);
        }

        // ---------- HQ life ----------

        void HQTick(float dt)
        {
            var me = MePos;
            bool near = (new Vector2(me.x - Town.HQDoor.x, me.z - Town.HQDoor.z)).magnitude < 160;
            foreach (var o in officers)
            {
                if (o.Body == null) continue;
                if (o.Body.gameObject.activeSelf != near) o.Body.gameObject.SetActive(near);
                if (!near) continue;
                var to = o.Goal - o.Body.transform.position; to.y = 0;
                if (to.magnitude > 0.3f)
                {
                    o.Body.transform.position += to.normalized * Mathf.Min(to.magnitude, 1.4f * dt);
                    o.Body.transform.rotation = Quaternion.Slerp(o.Body.transform.rotation, Quaternion.LookRotation(to), dt * 6);
                    o.Body.Play("walk", false, true);
                }
                else
                {
                    o.Body.Play("idle");
                    if ((o.Wait -= dt) <= 0)
                    {
                        o.Wait = Random.Range(5f, 14f);
                        // Back and forth between the doors and a car in the lot.
                        bool atDoor = (o.Goal - o.Home).magnitude < 0.5f;
                        o.Goal = atDoor && Town.HQBays.Count > 0 ? Town.HQBays[Random.Range(0, Town.HQBays.Count)] + new Vector3(1.4f, 0, 0.5f) : o.Home;
                    }
                }
                if (Time.time > o.NextLine && (o.Body.transform.position - me).magnitude < 10)
                {
                    o.NextLine = Time.time + Random.Range(14f, 30f);
                    NpcLine(o.Body, OfficerLines[Random.Range(0, OfficerLines.Length)], 2.8f);
                }
            }
            foreach (var p in patrols) PatrolTick(p, dt);
        }

        void PatrolTick(Patrol p, float dt)
        {
            if (p.Car == null) return;
            var bay = Town.HQBays[p.Bay];
            if (p.Path.Count == 0)
            {
                if ((p.Wait -= dt) > 0) return;
                // Head out on a loop: out the gate, to a far corner of the city and back.
                p.Path.Clear();
                p.Path.Add(new Vector3(bay.x, 0, Town.HQGate.z - 6));
                var gate = Town.NearestNode(Town.HQGate);
                var dest = Town.Nodes[Random.Range(0, Town.Nodes.Count)];
                for (int tries = 0; tries < 20 && ((dest.P - Town.HQGate).magnitude < 80 || (dest.P - Town.HQGate).magnitude > 260 || dest.H.Highway || dest.V.Highway); tries++)
                    dest = Town.Nodes[Random.Range(0, Town.Nodes.Count)];
                var there = NodePath(gate.Index, dest.Index);
                var back = NodePath(dest.Index, gate.Index);
                var pts = new List<Vector3>();
                foreach (var i in there) pts.Add(Town.Nodes[i].P);
                for (int i = 1; i < back.Count; i++) pts.Add(Town.Nodes[back[i]].P);
                // Keep to the right lane.
                for (int i = 0; i < pts.Count; i++)
                {
                    var dir = i + 1 < pts.Count ? pts[i + 1] - pts[i] : pts[i] - pts[Mathf.Max(0, i - 1)];
                    dir.y = 0;
                    var right = dir.sqrMagnitude > 0.01f ? new Vector3(dir.z, 0, -dir.x).normalized : Vector3.zero;
                    p.Path.Add(pts[i] + right * Town.Lane);
                }
                p.Path.Add(new Vector3(bay.x, 0, Town.HQGate.z - 6));
                p.Path.Add(bay);
                p.Step = 0; p.Out = true; p.Speed = 0;
                return;
            }
            var pos = p.Car.transform.position;
            var goal = p.Path[p.Step];
            var to = goal - pos; to.y = 0;
            bool last = p.Step == p.Path.Count - 1;
            if (to.magnitude < (last ? 0.4f : 2.6f))
            {
                p.Step++;
                if (p.Step >= p.Path.Count)
                {
                    p.Path.Clear(); p.Out = false; p.Wait = Random.Range(20f, 45f); p.Speed = 0;
                    p.Car.Drive(bay, Quaternion.Euler(0, 180, 0), 0, true);
                }
                return;
            }
            float top = last || p.Step >= p.Path.Count - 2 ? 3.5f : 10f;
            p.Speed = Mathf.MoveTowards(p.Speed, top, 5 * dt);
            float yaw = Mathf.MoveTowardsAngle(p.Car.transform.eulerAngles.y, Quaternion.LookRotation(to).eulerAngles.y, 120 * dt);
            var fwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            p.Car.Drive(pos + fwd * p.Speed * dt, Quaternion.Euler(0, yaw, 0), p.Speed, false);
        }

        List<int> NodePath(int a, int b)
        {
            var nodes = Town.Nodes;
            int n = nodes.Count;
            var dist = new float[n]; var prev = new int[n]; var done = new bool[n];
            for (int i = 0; i < n; i++) { dist[i] = float.MaxValue; prev[i] = -1; }
            dist[a] = 0;
            for (int k = 0; k < n; k++)
            {
                int u = -1; float best = float.MaxValue;
                for (int i = 0; i < n; i++) if (!done[i] && dist[i] < best) { best = dist[i]; u = i; }
                if (u < 0 || u == b) break;
                done[u] = true;
                foreach (var v in nodes[u].Links)
                {
                    float d = dist[u] + (nodes[u].P - nodes[v].P).magnitude;
                    if (d < dist[v]) { dist[v] = d; prev[v] = u; }
                }
            }
            var chain = new List<int>();
            for (int c = b; c >= 0; c = prev[c]) { chain.Add(c); if (c == a) break; }
            chain.Reverse();
            return chain;
        }

        // ---------- 3 stars: roadblocks ----------

        void RoadblockTick(float dt)
        {
            if (roadblock != null && (Save.wanted < 3 || Time.time > roadblock.Until)) ClearRoadblock();
            if (Save.wanted < 3 || !InCar || MyCar == null || roadblock != null) return;
            if ((roadblockClock -= dt) > 0) return;
            roadblockClock = 22;
            var me = MyCar.transform.position;
            var fwd = MyCar.transform.forward; fwd.y = 0; fwd.Normalize();
            Town.Node best = null; float bd = float.MaxValue;
            foreach (var n in Town.Nodes)
            {
                var to = n.P - me; to.y = 0;
                float d = to.magnitude;
                if (d < 60 || d > 150 || Vector3.Dot(to / d, fwd) < 0.8f) continue;
                if (d < bd) { bd = d; best = n; }
            }
            if (best == null) return;
            // Across the road you're coming in on, short of the crossing.
            var dir = best.P - me; dir.y = 0;
            var axis = Mathf.Abs(dir.x) > Mathf.Abs(dir.z) ? new Vector3(Mathf.Sign(dir.x), 0, 0) : new Vector3(0, 0, Mathf.Sign(dir.z));
            var road = axis.x != 0 ? best.H : best.V;
            var cross = axis.x != 0 ? best.V : best.H;
            var at = best.P - axis * (cross.Width / 2 + 9);
            var side = new Vector3(axis.z, 0, -axis.x);
            var root = new GameObject("Roadblock");
            root.transform.SetParent(Town.transform, false);
            root.transform.position = at;
            float half = road.Width / 2;
            Catalog.Spawn(root.transform, new[] { "police", "sedan" }, at + side * (half * 0.45f), Quaternion.LookRotation(side).eulerAngles.y + 20, new Vector3(2.0f, 0, 4.3f), true, "Block car");
            Catalog.Spawn(root.transform, new[] { "police", "sedan" }, at - side * (half * 0.45f), Quaternion.LookRotation(-side).eulerAngles.y - 20, new Vector3(2.0f, 0, 4.3f), true, "Block car");
            var stripe = Shapes.Mat(Shapes.Hex("#F2F2F2"), 0.3f);
            var orange = Shapes.Mat(Shapes.Hex("#F26B1D"), 0.3f);
            for (int i = -1; i <= 1; i++)
            {
                var b = at - axis * 3 + side * (i * half * 0.6f);
                var bar = Shapes.Box(root.transform, b + Vector3.up * 0.9f, new Vector3(axis.x != 0 ? 0.15f : 2.2f, 0.3f, axis.x != 0 ? 2.2f : 0.15f), orange, "Barrier");
                Shapes.Box(root.transform, b + Vector3.up * 0.9f - axis * 0.01f, new Vector3(axis.x != 0 ? 0.16f : 0.5f, 0.31f, axis.x != 0 ? 0.5f : 0.16f), stripe, "Stripe");
                Shapes.Box(root.transform, b + Vector3.up * 0.4f, new Vector3(0.12f, 0.8f, 0.12f), Shapes.Mat(Shapes.Hex("#3A3F4C"), 0.5f), "Leg");
            }
            for (int i = -2; i <= 2; i++) Catalog.Spawn(root.transform, new[] { "cone", "cone-flat" }, at - axis * 6 + side * (i * half * 0.4f), 0, new Vector3(0.5f, 0, 0.5f), true, "Cone");
            var rect = new Rect(Mathf.Min(at.x - side.x * half, at.x + side.x * half) - 1.2f, Mathf.Min(at.z - side.z * half, at.z + side.z * half) - 1.2f, Mathf.Abs(side.x) * road.Width + 2.4f, Mathf.Abs(side.z) * road.Width + 2.4f);
            Car.Solids.Add(rect);
            roadblock = new Roadblock { Root = root, Solid = rect, Until = Time.time + 45 };
            // Two officers behind it.
            SpawnFoe(1, at - axis * 1.5f + side * 1.2f, 0, 60, false);
            SpawnFoe(1, at - axis * 1.5f - side * 1.2f, 0, 60, false);
            Toast("Roadblock ahead on " + road.Name + "! Turn off before you hit it.", true);
            Buzz();
        }

        void ClearRoadblock()
        {
            if (roadblock == null) return;
            Car.Solids.Remove(roadblock.Solid);
            if (roadblock.Root != null) Destroy(roadblock.Root);
            roadblock = null;
        }

        // ---------- 4 stars: the helicopter ----------

        void HeliTick(float dt, bool want)
        {
            if (!want)
            {
                if (heli != null)
                {
                    // Fly off and go away.
                    heli.position += (heli.forward + Vector3.up * 0.4f) * 22 * dt;
                    if (heliSound != null) heliSound.volume = Mathf.MoveTowards(heliSound.volume, 0, dt * 0.3f);
                    if (heli.position.y > 90) { Destroy(heli.gameObject); heli = null; }
                }
                return;
            }
            var me = MePos;
            if (heli == null)
            {
                BuildHeli();
                heli.position = me + new Vector3(-80, 45, -80);
                Toast("Police helicopter overhead! Its spotlight keeps you in sight. Get inside or get far away.", true);
            }
            // Circle above you, a little behind.
            float t = Time.time * 0.35f;
            var goal = me + new Vector3(Mathf.Cos(t) * 14, 26, Mathf.Sin(t) * 14);
            var step = goal - heli.position;
            float speed = 17;
            heli.position += step.normalized * Mathf.Min(step.magnitude, speed * dt);
            var look = me - heli.position; look.y = 0;
            if (look.sqrMagnitude > 0.1f) heli.rotation = Quaternion.Slerp(heli.rotation, Quaternion.LookRotation(look) * Quaternion.Euler(8, 0, 0), dt * 1.5f);
            heliRotor.Rotate(0, 1400 * dt, 0, Space.Self);
            heliTail.Rotate(2000 * dt, 0, 0, Space.Self);
            heliSpot.enabled = darkness > 0.3f;
            heliSpot.transform.rotation = Quaternion.LookRotation(me - heliSpot.transform.position);
            if (heliSound != null) heliSound.volume = Mathf.MoveTowards(heliSound.volume, 0.22f, dt * 0.3f);
            // The spotlight keeps you seen while it's close and you're out in the open.
            float flat = new Vector2(heli.position.x - me.x, heli.position.z - me.z).magnitude;
            if (flat < 45 && !HiddenAt(me)) copSeen = true;   // a roof hides you, at home too
        }

        void BuildHeli()
        {
            var g = new GameObject("Police helicopter");
            g.transform.SetParent(transform, false);
            heli = g.transform;
            var navy = Shapes.Mat(Shapes.Hex("#1E2A50"), 0.6f);
            var white = Shapes.Mat(Shapes.Hex("#E8EAEE"), 0.5f);
            var dark = Shapes.Mat(Shapes.Hex("#15171C"), 0.4f);
            var glass = Shapes.Mat(Shapes.Hex("#89B4E8"), 0.95f);
            Shapes.RoundedBox(heli, new Vector3(0, 0, 0), new Vector3(2.2f, 2.0f, 4.4f), navy, "Body", false, 0.8f);
            Shapes.RoundedBox(heli, new Vector3(0, 0.2f, 1.6f), new Vector3(1.9f, 1.5f, 1.6f), glass, "Canopy", false, 0.6f);
            Shapes.Box(heli, new Vector3(0, -0.2f, 0), new Vector3(2.25f, 0.35f, 3.6f), white, "Stripe");
            Shapes.Box(heli, new Vector3(0, 0.3f, -4.2f), new Vector3(0.4f, 0.4f, 4.6f), navy, "Tail boom");
            Shapes.Box(heli, new Vector3(0, 1.0f, -6.3f), new Vector3(0.15f, 1.4f, 0.8f), navy, "Fin");
            foreach (var x in new[] { -0.9f, 0.9f })
            {
                Shapes.Box(heli, new Vector3(x, -1.35f, 0), new Vector3(0.12f, 0.12f, 3.6f), dark, "Skid");
                Shapes.Box(heli, new Vector3(x, -1.1f, 0.8f), new Vector3(0.08f, 0.5f, 0.08f), dark, "Strut");
                Shapes.Box(heli, new Vector3(x, -1.1f, -0.8f), new Vector3(0.08f, 0.5f, 0.08f), dark, "Strut");
            }
            var hub = new GameObject("Rotor").transform;
            hub.SetParent(heli, false);
            hub.localPosition = new Vector3(0, 1.2f, 0);
            Shapes.Box(hub, Vector3.zero, new Vector3(11, 0.06f, 0.4f), dark, "Blade");
            Shapes.Box(hub, Vector3.zero, new Vector3(0.4f, 0.06f, 11), dark, "Blade");
            heliRotor = hub;
            var tail = new GameObject("Tail rotor").transform;
            tail.SetParent(heli, false);
            tail.localPosition = new Vector3(0.25f, 1.0f, -6.4f);
            Shapes.Box(tail, Vector3.zero, new Vector3(0.04f, 1.6f, 0.18f), dark, "Blade");
            heliTail = tail;
            var spot = new GameObject("Spotlight").AddComponent<Light>();
            spot.transform.SetParent(heli, false);
            spot.transform.localPosition = new Vector3(0, -1.2f, 1.6f);
            spot.type = LightType.Spot; spot.spotAngle = 26; spot.range = 70; spot.intensity = 9; spot.color = Shapes.Hex("#F5F2E8"); spot.shadows = LightShadows.None;
            heliSpot = spot;
            heliSound = g.AddComponent<AudioSource>();
            heliSound.clip = RotorClip(); heliSound.loop = true; heliSound.volume = 0; heliSound.Play();
        }

        static AudioClip rotorClip;

        static AudioClip RotorClip()
        {
            if (rotorClip != null) return rotorClip;
            const int rate = 22050;
            var data = new float[rate];
            var rng = new System.Random(4);
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)rate;
                float thump = Mathf.Pow(Mathf.Max(0, Mathf.Sin(t * Mathf.PI * 2 * 11)), 8);
                data[i] = ((float)rng.NextDouble() * 2 - 1) * (0.08f + thump * 0.5f);
            }
            rotorClip = AudioClip.Create("Rotor", data.Length, 1, rate, false);
            rotorClip.SetData(data, 0);
            return rotorClip;
        }

        // ---------- 5 stars: SWAT ----------

        void SwatTick(float dt)
        {
            if (Save.wanted < 5) return;
            var me = MePos;
            Cruiser van = cruisers.Find(c => c.Swat && c.Leave < 0);
            if (van == null)
            {
                if ((swatClock -= dt) > 0) return;
                swatClock = 40;
                for (int tries = 0; tries < 12; tries++)
                {
                    var p = me + Quaternion.Euler(0, Random.Range(0, 360f), 0) * Vector3.forward * Random.Range(45f, 60f);
                    var node = Town.NearestNode(p);
                    if (node == null || (node.P - me).magnitude < 30) continue;
                    var cr = SpawnCruiser(node.P, Quaternion.LookRotation(Flat(me - node.P) + Vector3.forward * 1e-4f).eulerAngles.y, SwatModel, "van");
                    cr.Swat = true;
                    Toast("SWAT is rolling in! An armored team is coming for you.", true);
                    break;
                }
                return;
            }
            // On foot, the van stops close and the team piles out.
            if (!van.Deployed && !InCar && van.Car != null && (van.Car.transform.position - me).magnitude < 18)
            {
                van.Deployed = true;
                var at = van.Car.transform.position;
                for (int i = 0; i < 4; i++)
                {
                    var spot = at + Quaternion.Euler(0, i * 90, 0) * Vector3.forward * 2.5f;
                    var f = SpawnFoe(1, spot, 4, 90, false);
                    f.Armor = 80; f.Style = Manner.Swat; f.Helmet = f.Helmet ?? ArmyKit.Hat(f.Body, ArmyKit.Helmet); if (i == 0) f.Shield = Riot.On(f.Body);
                    foreach (var r in f.Body.GetComponentsInChildren<Renderer>())
                        if (r.gameObject.name == "Cap") r.sharedMaterial = Shapes.Mat(Shapes.Hex("#111214"), 0.3f);
                }
                Hud.Say("\"SWAT! Hands where we can see them!\"", Hud.Coral, 3);
                Voice.Say("SWAT! Hands where we can see them!", false, 4, 0.8f, 1.05f, 1f, true);
            }
        }

        // ---------- Screenshot tour ----------

        System.Collections.IEnumerator PoliceShots(System.Func<string, float, System.Collections.IEnumerator> snap)
        {
            if (Town == null || Town.HQBays.Count == 0) yield break;
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            Save.minute = 15 * 60;
            You.Place(Town.HQGate + new Vector3(6, 0, 3), 180);
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null;
            Rig.Focus = Town.HQDoor + new Vector3(0, 2, 6); Rig.Yaw = 180; Rig.Pitch = 42; Rig.Distance = 30;
            Rig.Snap();
            yield return snap("182-police-hq", 3.0f);
            // Helicopter at night.
            Save.minute = 22 * 60 + 30;
            Save.wanted = 4;
            You.Place(new Vector3(560, 0, -143.5f), 90);
            HeliTick(0.016f, true);
            heli.position = You.transform.position + new Vector3(6, 18, 6);
            Rig.Focus = You.transform.position + Vector3.up * 8; Rig.Yaw = 225; Rig.Pitch = 40; Rig.Distance = 30;
            Rig.Snap();
            yield return snap("183-helicopter", 2.0f);
            Save.wanted = 0; ClearFoes(); ClearCruisers();
            if (heli != null) { Destroy(heli.gameObject); heli = null; }
            Save.minute = 15 * 60;
            You.Place(new Vector3(8, 0, -8), 0);
        }
    }
}
