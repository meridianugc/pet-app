using UnityEngine;

namespace PocketPet
{
    /// The shower routine at home: your sim opens the glass door, steps in, shuts it, and steam
    /// rolls out the top. When they're done the door swings open, they step out in a towel, and
    /// a cartoon whirlwind spins them back into their clothes.
    public partial class Life
    {
        Thing homeShower;
        Transform showerHinge;
        Quaternion doorShut, doorOpen;
        float doorAmount, doorWant;
        ParticleSystem steam, whirl;
        GameObject towel;
        Vector3 showerIn, showerOut, showerFacing;
        Sim.Job showerJob;
        float introT = -1, outroT = -1;

        void SetUpShower()
        {
            homeShower = Home.Things.Find(t => t.Id == "shower");
            if (homeShower == null) return;
            showerIn = new Vector3(homeShower.Seat.x, 0, homeShower.Seat.z);
            showerOut = new Vector3(homeShower.Stand.x, 0, homeShower.Stand.z);
            var d = showerOut - showerIn; d.y = 0; d.Normalize();
            // The door goes on whichever face of the stall points at the stand spot.
            var fx = Mathf.Abs(d.x) > Mathf.Abs(d.z) ? new Vector3(Mathf.Sign(d.x), 0, 0) : new Vector3(0, 0, Mathf.Sign(d.z));
            showerFacing = fx;
            var b = new Bounds(homeShower.transform.position, Vector3.zero);
            foreach (var r in homeShower.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
            float reach = Mathf.Abs(fx.x) > 0 ? b.extents.x : b.extents.z;
            var center = new Vector3(b.center.x, 0, b.center.z) + fx * (reach + 0.03f);
            var right = Vector3.Cross(Vector3.up, fx).normalized;
            float width = Mathf.Min(0.86f, (Mathf.Abs(fx.x) > 0 ? b.size.z : b.size.x) - 0.12f);

            var hinge = new GameObject("Shower door").transform;
            hinge.SetParent(Home.transform, false);
            hinge.position = center - right * (width / 2);
            hinge.rotation = Quaternion.LookRotation(fx);
            showerHinge = hinge;
            var glass = Shapes.Mat(new Color(0.78f, 0.9f, 0.97f), 0.95f);
            var chrome = Shapes.Mat(Shapes.Hex("#C9CED8"), 0.9f);
            var localRight = hinge.InverseTransformDirection(right);
            Shapes.Box(hinge, localRight * (width / 2) + Vector3.up * 1.0f, Abs(localRight * width) + new Vector3(0, 1.9f, 0) + Abs(Vector3.forward * 0.03f), glass, "Glass");
            Shapes.Box(hinge, localRight * (width / 2) + Vector3.up * 1.96f, Abs(localRight * width) + new Vector3(0, 0.04f, 0) + Abs(Vector3.forward * 0.05f), chrome, "Top rail");
            Shapes.Box(hinge, localRight * (width - 0.08f) + Vector3.up * 1.05f + Vector3.forward * 0.04f, new Vector3(0.03f, 0.4f, 0.03f), chrome, "Handle");
            doorShut = hinge.localRotation;
            float sign = Mathf.Sign(Vector3.Cross(right, fx).y);
            doorOpen = Quaternion.AngleAxis(100 * sign, Vector3.up) * doorShut;

            steam = MakeSteam(Home.transform, new Vector3(b.center.x, b.max.y - 0.1f, b.center.z));
            You.Started += j => { if (j.Thing == homeShower) { showerJob = j; introT = 0; outroT = -1; } };
            You.Finished += j => { if (j.Act.Name.Contains("hower") || j.Act.Name.Contains("wim")) WashOff(); if (j == showerJob) { showerJob = null; introT = -1; outroT = 0; } };
        }

        static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

        static ParticleSystem MakeSteam(Transform parent, Vector3 at)
        {
            var go = new GameObject("Steam");
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            go.transform.rotation = Quaternion.Euler(-90, 0, 0);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true; main.startLifetime = 2.6f; main.startSpeed = 0.45f; main.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
            main.startColor = new Color(1, 1, 1, 0.45f); main.maxParticles = 80; main.gravityModifier = -0.02f;
            var em = ps.emission; em.rateOverTime = 14;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 18; shape.radius = 0.35f;
            var size = ps.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 0.6f, 1, 1.8f));
            var col = ps.colorOverLifetime; col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(new Gradient { colorKeys = new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, alphaKeys = new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(0.5f, 0.2f), new GradientAlphaKey(0, 1) } });
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = Resources.Load<Material>("PocketPet/Particle");
            return ps;
        }

        void ShowerTick()
        {
            if (showerHinge == null) return;
            float dt = Time.deltaTime;
            doorAmount = Mathf.MoveTowards(doorAmount, doorWant, dt * 2.4f);
            showerHinge.localRotation = Quaternion.Slerp(doorShut, doorOpen, Mathf.SmoothStep(0, 1, doorAmount));

            if (introT >= 0 && You.Current != showerJob)
            {
                // Cancelled some other way (a reset): tidy up.
                introT = -1; showerJob = null; doorWant = 0;
                if (steam.isPlaying) steam.Stop();
            }
            if (introT >= 0)
            {
                introT += dt;
                doorWant = introT < 1.2f ? 1 : 0;
                if (introT > 0.45f && introT < 1.15f)
                {
                    float k = Mathf.SmoothStep(0, 1, (introT - 0.45f) / 0.7f);
                    You.transform.position = Vector3.Lerp(showerOut, showerIn, k);
                    You.transform.rotation = Quaternion.Slerp(Quaternion.LookRotation(-showerFacing), Quaternion.LookRotation(showerFacing), Mathf.Clamp01((introT - 0.8f) / 0.35f));
                }
                if (introT >= 1.15f && introT < 1.6f) { You.transform.position = showerIn; You.transform.rotation = Quaternion.LookRotation(showerFacing); }
                if (introT >= 1.4f && !steam.isPlaying) { steam.Play(); Sfx("ui_open_002", 0.25f); }
            }

            if (outroT >= 0)
            {
                float before = outroT;
                outroT += dt;
                if (before == 0) { steam.Stop(); doorWant = 1; PutOnTowel(); }
                if (outroT > 0.35f && outroT < 1.0f && !You.Moving)
                {
                    float k = Mathf.SmoothStep(0, 1, (outroT - 0.35f) / 0.65f);
                    You.transform.position = Vector3.Lerp(showerIn, showerOut, k);
                    You.transform.rotation = Quaternion.LookRotation(showerFacing);
                }
                if (outroT > 1.1f) doorWant = 0;
                if (before < 1.7f && outroT >= 1.7f) StartWhirl();
                if (outroT >= 1.7f && outroT < 2.9f)
                {
                    float k = (outroT - 1.7f) / 1.2f;
                    float spin = Mathf.SmoothStep(0, 1, k) * 360 * 4;
                    You.Look.Body.localRotation = Quaternion.Euler(0, spin, 0);
                    if (towel != null && k > 0.5f) { Burst(You.transform.position + Vector3.up * 1.0f, new Color(0.85f, 0.95f, 1f)); Destroy(towel); towel = null; }
                }
                if (outroT >= 2.9f)
                {
                    You.Look.Body.localRotation = Quaternion.identity;
                    if (towel != null) { Destroy(towel); towel = null; }
                    if (whirl != null) whirl.Stop();
                    outroT = -1;
                }
            }
        }

        void PutOnTowel()
        {
            if (towel != null) Destroy(towel);
            Transform hips = null;
            foreach (var t in You.Look.Body.GetComponentsInChildren<Transform>())
            {
                string n = t.name.ToLowerInvariant();
                if (n.Contains("hips") || n.Contains("pelvis")) { hips = t; break; }
            }
            towel = new GameObject("Towel");
            towel.transform.SetParent(transform, false);
            var cloth = Shapes.Mat(Shapes.Hex("#F4F1EA"), 0.1f);
            var stripe = Shapes.Mat(Shapes.Hex("#4FA3C7"), 0.2f);
            Shapes.Cylinder(towel.transform, new Vector3(0, -0.12f, 0), new Vector3(0.44f, 0.22f, 0.36f), cloth, "Wrap");
            Shapes.Cylinder(towel.transform, new Vector3(0, -0.02f, 0), new Vector3(0.45f, 0.025f, 0.37f), stripe, "Stripe");
            Shapes.Cylinder(towel.transform, new Vector3(0, -0.28f, 0), new Vector3(0.45f, 0.025f, 0.37f), stripe, "Stripe");
            Shapes.RoundedBox(towel.transform, new Vector3(0.12f, -0.1f, 0.18f), new Vector3(0.1f, 0.16f, 0.04f), cloth, "Tuck", false, 0.02f);
            // A second towel slung around the shoulders.
            Shapes.RoundedBox(towel.transform, new Vector3(0, 0.42f, -0.02f), new Vector3(0.42f, 0.07f, 0.3f), cloth, "Shoulder towel", false, 0.03f);
            Shapes.RoundedBox(towel.transform, new Vector3(-0.1f, 0.3f, 0.12f), new Vector3(0.08f, 0.24f, 0.04f), cloth, "Towel end", false, 0.02f);
            Shapes.RoundedBox(towel.transform, new Vector3(0.1f, 0.3f, 0.12f), new Vector3(0.08f, 0.24f, 0.04f), cloth, "Towel end", false, 0.02f);
            var h = towel.AddComponent<GunHold>();
            h.Hand = hips != null ? hips : You.transform;
            h.Owner = You.Look.Body;
            h.Offset = hips != null ? new Vector3(0, 0.05f, 0) : new Vector3(0, 0.95f, 0);
        }

        void StartWhirl()
        {
            if (whirl == null)
            {
                var go = new GameObject("Whirlwind");
                go.transform.SetParent(transform, false);
                go.transform.rotation = Quaternion.Euler(-90, 0, 0);
                whirl = go.AddComponent<ParticleSystem>();
                whirl.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = whirl.main;
                main.loop = true; main.startLifetime = 0.7f; main.startSpeed = 0f; main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.2f);
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.75f, 0.9f, 1f, 0.9f), new Color(1, 1, 1, 0.9f));
                main.simulationSpace = ParticleSystemSimulationSpace.Local; main.maxParticles = 300;
                var em = whirl.emission; em.rateOverTime = 220;
                var shape = whirl.shape; shape.shapeType = ParticleSystemShapeType.Circle; shape.radius = 0.5f; shape.radiusThickness = 0.2f;
                var vel = whirl.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.Local;
                vel.x = new ParticleSystem.MinMaxCurve(0); vel.y = new ParticleSystem.MinMaxCurve(0); vel.z = new ParticleSystem.MinMaxCurve(2.4f);
                vel.orbitalZ = new ParticleSystem.MinMaxCurve(14f);
                vel.radial = new ParticleSystem.MinMaxCurve(0.25f);
                var col = whirl.colorOverLifetime; col.enabled = true;
                col.color = new ParticleSystem.MinMaxGradient(new Gradient { colorKeys = new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, alphaKeys = new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) } });
                go.GetComponent<ParticleSystemRenderer>().sharedMaterial = Resources.Load<Material>("PocketPet/Particle");
            }
            whirl.transform.position = You.transform.position + Vector3.up * 0.05f;
            whirl.Play();
            Sfx("jingle_skill", 0.35f);
        }
    
        System.Collections.IEnumerator ShowerShots(System.Func<string, float, System.Collections.IEnumerator> snap)
        {
            if (homeShower == null) yield break;
            Hud.CloseModal();
            if (ShopIn != null) LeaveVilla();
            You.ResetAll(); You.Grid = null;
            Save.minute = 8 * 60;
            You.Place(homeShower.Stand, homeShower.Face);
            You.Enqueue(homeShower, homeShower.Get("Quick rinse"));
            void Cam() { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Bounds = new Rect(-8, -14, 30, 32); Rig.Focus = new Vector3(8.0f, 1.0f, 8.8f); Rig.Yaw = 20; Rig.Pitch = 52; Rig.Distance = 6.5f; }
            Cam();
            yield return snap("140-shower-steam", 4f);
            float wait = 0;
            while (outroT < 0.6f && wait < 40) { wait += Time.unscaledDeltaTime; Cam(); yield return null; }
            yield return snap("141-shower-towel", 0.05f);
            while (outroT >= 0 && outroT < 2.15f && wait < 50) { wait += Time.unscaledDeltaTime; yield return null; }
            yield return snap("142-shower-whirl", 0.0f);
        }
    }
}
