using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The Maple & Western, alive: the line is built when you come near, a freight comes through every minute or two, blows for the
    /// crossing, and the gates come down. It stops for you if you stand in its way. Also what it takes to be up on a moving train:
    /// the floors you can stand on, and getting from one to the next. The robbery is LifeScoreTrain.cs.
    public partial class Life
    {
        const float RailCruise = 11.5f;
        Transform railRoot; readonly Transform[] railCars = new Transform[Town.TrainLens.Length]; readonly List<Transform> railArms = new List<Transform>(); readonly List<GameObject> railLamps = new List<GameObject>(); IEnumerator railSteps;
        bool railRuns, railRed, railBlown, railShown; float railNose, railV, railTail, railTailV, railWait = 20, railGate, railBell, railToot; float? railStop; int railCut = 99;
        AudioSource railHorn, railNear, railRoll, railDing; Light railBeam; readonly List<Light> railInside = new List<Light>(); Transform railDoor; float railDoorAt, railDoorGoal;

        bool RailReady => railRoot != null && railSteps == null;
        /// Where a car's middle is along the line, and the car itself.
        float CarX(int car) => (car >= railCut ? railTail : railNose) + Town.TrainOff(car);
        float CarV(int car) => car >= railCut ? railTailV : railV;
        Vector3 OnCar(int car, Vector3 local) => new Vector3(CarX(car) - local.z, Town.RailTop + local.y, Town.RailZ + local.x);
        Vector3 InCarSpace(int car, Vector3 world) => new Vector3(world.z - Town.RailZ, world.y - Town.RailTop, CarX(car) - world.x);

        void RailTick()
        {
<<<<<<< HEAD
            float dt = Time.deltaTime; var me = InCar ? MePos : suitOn ? suitFly.Pos : You.transform.position; bool home = Abroad.Here == null && ShopIn == null && me.z > -5000 && me.z < Workplace.From;
            float far = home ? new Vector2(Mathf.Max(0, Town.RailW - me.x, me.x - Town.RailE), me.z - Town.RailZ).magnitude : 99999;
=======
            float dt = Time.deltaTime; var me = InCar ? MePos : You.transform.position; bool home = Abroad.Here == null && ShopIn == null && me.z > -5000 && me.z < Workplace.From;
            float far = home ? new Vector2(PocketPet.Num.Max(0, Town.RailW - me.x, me.x - Town.RailE), me.z - Town.RailZ).magnitude : 99999;
>>>>>>> 3165aaf9a2b35cd2241cfe139db847ce16a16c73
            if (railRoot == null) { if (far > 560 && !TrainRun) return; railRoot = new GameObject("Maple & Western").transform; railRoot.SetParent(Town.transform, false); railSteps = RailBuild(); }
            else if (far > 900 && !TrainRun) { RailGone(); return; }
            if (railSteps != null) { var clock = System.Diagnostics.Stopwatch.StartNew(); while (railSteps != null && clock.Elapsed.TotalMilliseconds < 3) if (!railSteps.MoveNext()) railSteps = null; if (railSteps != null) return; }
            if (!railRuns) { railV = 0; if (!TrainRun && !(crewRoot != null && sc == 7) && far < 520 && (railWait -= dt) <= 0) TrainComes(); } else TrainRolls(dt, me);
            GatesTick(dt, me); if (railDoor != null) { railDoorAt = Mathf.MoveTowards(railDoorAt, railDoorGoal, dt * 1.6f); railDoor.localPosition = new Vector3(railDoor.localPosition.x, 0, Town.MailDoorZ - 1.95f * railDoorAt); }
            AboardTick(dt);
        }

        IEnumerator RailBuild()
        {
            railArms.Clear(); railLamps.Clear(); railInside.Clear(); var s = Town.RailSteps(railRoot, railArms, railLamps); while (s.MoveNext()) yield return null;
            for (int i = 0; i < railCars.Length; i++) { var t = new GameObject("Train car " + i).transform; t.SetParent(railRoot, false); t.localRotation = Quaternion.Euler(0, 270, 0); t.gameObject.SetActive(false); railCars[i] = t; var c = Town.TrainCarSteps(t, i); while (c.MoveNext()) yield return null; yield return null; }
            railBeam = railCars[0].GetComponentInChildren<Light>(true); railInside.AddRange(railCars[Town.TrainMail].GetComponentsInChildren<Light>(true)); railDoor = railCars[Town.TrainMail].Find("Side door");
            AudioSource Source(string name, string clip, bool loop, float near, float reach) { var a = new GameObject(name).AddComponent<AudioSource>(); a.transform.SetParent(railRoot, false); a.clip = clip == null ? null : AirSounds.Clip(clip); a.loop = loop; a.playOnAwake = false; a.spatialBlend = 1; a.minDistance = near; a.maxDistance = reach; a.dopplerLevel = 0.4f; a.volume = 0; return a; }
            railHorn = Source("Horn", null, false, 40, 900); railNear = Source("Engine", "train_near", true, 12, 260); railRoll = Source("Wheels", "train_roll", true, 9, 200); railDing = Source("Crossing bell", null, false, 7, 150); railDing.transform.position = new Vector3(Town.RailCrossX + 5.75f, 4.4f, Town.RailZ - 3.7f); railHorn.volume = 1; railDing.volume = 0.55f; railGate = 0; railWait = UnityEngine.Random.Range(6f, 20f);
        }

        void RailGone()
        {
            railSteps = null; railRuns = false; railCut = 99; railStop = null; railRed = false; Town.RailOver.Clear(); Town.CrossingShut = false; TrainFolkGone(); foreach (var f in railRoot.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null && f.sharedMesh.name == Kit.KitMesh) Destroy(f.sharedMesh); Destroy(railRoot.gameObject); railRoot = railDoor = null; railBeam = null; railInside.Clear(); railArms.Clear(); railLamps.Clear();
        }

        /// Out of the east tunnel.
        void TrainComes()
        {
            railRuns = true; railNose = Town.RailE + 14; railV = RailCruise; railCut = 99; railStop = null; railBlown = false; railDoorAt = railDoorGoal = 0; for (int i = 0; i < Town.MailBags.Length; i++) { var b = railCars[Town.TrainMail].Find("Bag " + i); if (b != null) b.gameObject.SetActive(TrainFull); } var lk = railDoor.Find("Strong lock"); if (lk != null) lk.gameObject.SetActive(true); TrainFolk();
        }

        void TrainEnds() { railRuns = false; railWait = UnityEngine.Random.Range(60f, 130f); foreach (var c in railCars) if (c != null) c.gameObject.SetActive(false); Town.RailOver.Clear(); TrainFolkGone(); railCut = 99; railNear.Stop(); railRoll.Stop(); }

        void TrainRolls(float dt, Vector3 me)
        {
            // It isn't going to run you over: it stops, and it lets you know how it feels about that.
            float ahead = railNose - me.x; bool onLine = railRush == 0 && trainFloor < 0 && trainHop < 0 && Mathf.Abs(me.z - Town.RailZ) < (InCar ? 3.1f : 2.1f) && me.y < 3 && ahead > -1 && ahead < 60; if (onLine && (railToot -= dt) <= 0) { railToot = 4; RailBlow("train_toot"); }
            float goal = CasingTrain ? 6 : RailCruise, brake = 1.1f; if (railRush == 1) goal = 25; else if (railRush == 2) { goal = 0; brake = suitPush ? 3.6f : 0.9f; } else if (railRush == 3) { goal = 0; brake = 9; } else if (onLine) { goal = 0; brake = 3.4f; } else if (railStop.HasValue) { float left = railNose - railStop.Value; goal = Mathf.Min(goal, left <= 0.02f ? 0 : Mathf.Max(0.25f, Mathf.Sqrt(2 * 0.95f * left))); brake = 2.2f; }
            railV = Mathf.MoveTowards(railV, goal, (goal < railV ? brake : 0.75f) * dt); if (railStop.HasValue && railNose - railV * dt < railStop.Value) { railNose = railStop.Value; railV = 0; } else railNose -= railV * dt;
            if (railCut < 99) { railTailV = Mathf.MoveTowards(railTailV, 0, 0.85f * dt); railTail -= railTailV * dt; }
            if (!railBlown && railNose < Town.RailCrossX + 168) { railBlown = true; RailBlow("train_horn"); }
            Town.RailOver.Clear(); float nearest = 1e9f; Vector3 at = Vector3.zero; for (int i = 0; i < railCars.Length; i++)
            {
                float x = CarX(i); bool on = x < Town.RailE + 21 && x > Town.RailW - 21; if (railCars[i].gameObject.activeSelf != on) railCars[i].gameObject.SetActive(on); railCars[i].localPosition = new Vector3(x, Town.RailTop, Town.RailZ); if (!on) continue;
                float half = Town.TrainLens[i] / 2 - 0.72f; Town.RailOver.Add(new Vector2(x - half, x + half)); float d = Mathf.Abs(x - me.x); if (d < nearest) { nearest = d; at = new Vector3(Mathf.Clamp(me.x, x - half, x + half), 1, Town.RailZ); }
            }
            float loud = Mathf.Clamp01(railV / RailCruise); railNear.transform.position = new Vector3(railNose + 9, 2, Town.RailZ); railNear.volume = railCars[0].gameObject.activeSelf ? 0.35f + 0.6f * loud : 0; railNear.pitch = 0.82f + 0.18f * loud; if (!railNear.isPlaying) railNear.Play(); railRoll.transform.position = nearest < 1e8f ? at : railNear.transform.position; float rolls = nearest < 1e8f ? Mathf.Clamp01(Mathf.Max(railV, railCut < 99 ? railTailV : 0) / RailCruise) : 0; railRoll.volume = 0.95f * rolls; railRoll.pitch = 0.7f + 0.3f * rolls; if (!railRoll.isPlaying) railRoll.Play();
            bool dark = Save.minute > 18.6f * 60 || Save.minute < 6.5f * 60; if (railBeam != null && railBeam.enabled != dark) railBeam.enabled = dark; bool inside = (OnCar(Town.TrainMail, Vector3.zero) - me).sqrMagnitude < 45 * 45; foreach (var l in railInside) if (l != null && l.enabled != inside) l.enabled = inside;
            // Nobody walks through a train.
            if (trainFloor < 0 && trainHop < 0 && !InCar && !suitOn && Town.OnRailBody(me.x, me.z, 0.12f)) { var p = me; p.z = Town.RailZ + (me.z >= Town.RailZ ? 1.78f : -1.78f); You.transform.position = p; if (railV > 3) { Hurt(18, p); Haptics.Hit(0.8f); } }
            bool gone = railNose + Town.TrainOff(Mathf.Min(railCut, railCars.Length) - 1) < Town.RailW - 22; if (gone) { if (railCut >= 99) TrainEnds(); else { railV = 0; if (!TrainRun && Flat(me - OnCar(Town.TrainMail, Vector3.zero)).magnitude > 260) TrainEnds(); } }
        }

        void RailBlow(string clip) { var c = AirSounds.Clip(clip); if (c == null || railHorn == null) return; railHorn.transform.position = new Vector3(railNose + 6, 4.5f, Town.RailZ); railHorn.Stop(); railHorn.clip = c; railHorn.Play(); }

        /// The gates, their lamps and their bell, and the signals along the line.
        void GatesTick(float dt, Vector3 me)
        {
            bool shut = false; if (railRuns) foreach (var r in Town.RailOver) if (r.x < Town.RailCrossX + 6 && r.y > Town.RailCrossX - 6) shut = true; if (railRuns && railNose > Town.RailCrossX && railNose < Town.RailCrossX + 150 && (railV > 0.3f || railNose < Town.RailCrossX + 25)) shut = true;
            Town.CrossingShut = shut; railGate = Mathf.MoveTowards(railGate, shut ? 1 : 0, dt / 4.5f); for (int i = 0; i < railArms.Count; i++) railArms[i].localRotation = Quaternion.Euler(0, 0, (i == 0 ? -86 : 86) * (1 - Mathf.SmoothStep(0, 1, railGate)));
            int gate = Town.RailGantries.Length * 4; bool left = Mathf.Repeat(Time.time, 1.1f) < 0.55f; for (int i = gate; i < railLamps.Count; i++) { bool on = (shut || railGate > 0.02f) && (i - gate) % 2 == 0 == left; if (railLamps[i].activeSelf != on) railLamps[i].SetActive(on); }
            for (int n = 0; n < Town.RailGantries.Length && n * 4 + 3 < railLamps.Count; n++) { float x = Town.RailGantries[n]; bool red = railRed || railRuns && railNose < x + 12 && railNose + Town.TrainLength > x - 340; for (int e = 0; e < 2; e++) { var g = railLamps[n * 4 + e * 2]; var r = railLamps[n * 4 + e * 2 + 1]; if (g.activeSelf == red) g.SetActive(!red); if (r.activeSelf != red) r.SetActive(red); } }
            if (shut || railGate > 0.3f) { if ((railBell -= dt) <= 0) { railBell = 0.36f; var c = Resources.Load<AudioClip>("PocketPet/Audio/impactBell_heavy_000"); if (c != null && Flat(me - railDing.transform.position).magnitude < 150) railDing.PlayOneShot(c, 0.8f); } }
        }

        // ---------- Up on it ----------

        /// Somewhere you can stand on the train: which car, from where to where along it, how wide, how high, and what's in the way.
        class RailFloor { public int Car; public float Z0, Z1, Half, Y; public Rect[] In = Array.Empty<Rect>(); }
        const int RailRoomFloor = 5;
        static readonly RailFloor[] RailFloors =
        {
            new RailFloor { Car = Town.TrainFlat, Z0 = 0.4f, Z1 = 7.35f, Half = 1.2f, Y = 1.11f }, new RailFloor { Car = Town.TrainCoil, Z0 = -6.2f, Z1 = 6.2f, Half = 0.95f, Y = 3.0f }, new RailFloor { Car = Town.TrainMail, Z0 = -8.3f, Z1 = -7.55f, Half = 1.1f, Y = Town.MailFloor }, new RailFloor { Car = Town.TrainMail, Z0 = -7.7f, Z1 = 7.7f, Half = 0.62f, Y = Town.MailRoof }, new RailFloor { Car = Town.TrainMail, Z0 = 7.55f, Z1 = 8.3f, Half = 1.1f, Y = Town.MailFloor },
            new RailFloor { Car = Town.TrainMail, Z0 = -6.95f, Z1 = 6.95f, Half = 1.16f, Y = Town.MailFloor, In = new[] { Rect.MinMaxRect(0.72f, 1.1f, 1.5f, 5.7f), Rect.MinMaxRect(-1.5f, 6.15f, -0.62f, 7), Rect.MinMaxRect(0.45f, 6.25f, 1.1f, 7), Rect.MinMaxRect(-1.5f, 3.7f, -0.3f, 5.6f), Rect.MinMaxRect(-1.5f, -2.4f, -0.72f, -1.1f), Rect.MinMaxRect(-1.5f, -3.37f, -0.82f, -3.23f), Rect.MinMaxRect(0.12f, -3.37f, 1.5f, -3.23f), Rect.MinMaxRect(-0.92f, -4.4f, -0.82f, -3.3f), Rect.MinMaxRect(0.6f, -7, 1.5f, -3.55f) } },
        };
        int trainFloor = -1, trainTo = -1; float trainHop = -1; Vector3 trainFrom, trainLand;

        /// Whether you can stand there: on the floor you're on, clear of what's on it.
        bool RailOk(Vector3 p) { if (trainFloor < 0) return true; var f = RailFloors[trainFloor]; var q = InCarSpace(f.Car, p); if (Mathf.Abs(q.x) > f.Half || q.z < f.Z0 || q.z > f.Z1) return false; foreach (var r in f.In) if (q.x > r.xMin - 0.16f && q.x < r.xMax + 0.16f && q.z > r.yMin - 0.16f && q.z < r.yMax + 0.16f) return false; return true; }

        /// Over to another floor (or, with -1, down to the ground at a spot in the world).
        void HopTo(int floor, Vector3 to, bool jump = true)
        {
            if (trainHop >= 0) return; trainTo = floor; trainLand = to; trainFrom = floor >= 0 ? InCarSpace(RailFloors[floor].Car, You.transform.position) : You.transform.position; trainHop = 0; You.ResetAll(); if (jump) You.Look.Play("jump", true); Sfx("impactGeneric_light_000", 0.4f); You.Mover = RailHold; Town.RailAboard = true; Town.RailStep = (a, b) => RailOk(b);
        }
        /// While you're being carried, nothing else moves you.
        bool RailHold(Vector3 push, bool run, float dt) => true;

        void AboardTick(float dt)
        {
            if (trainHop >= 0)
            {
                float far = (trainLand - trainFrom).magnitude; trainHop += dt / Mathf.Clamp(far * 0.2f, 0.45f, 1.0f); float t = Mathf.Clamp01(trainHop), s = Mathf.SmoothStep(0, 1, t); var p = Vector3.Lerp(trainFrom, trainLand, s); p.y += Mathf.Sin(t * Mathf.PI) * (0.35f + Mathf.Max(0, trainLand.y - trainFrom.y) * 0.25f); You.transform.position = trainTo >= 0 ? OnCar(RailFloors[trainTo].Car, p) : p;
                if (trainHop < 1) return; trainHop = -1; trainFloor = trainTo; You.Mover = null; Sfx("impactMetal_heavy_001", 0.3f); Haptics.Hit(0.3f); if (trainFloor < 0) { Town.RailAboard = false; Town.RailStep = null; var g = You.transform.position; g.y = 0; You.transform.position = g; You.Look.Play("idle"); } return;
            }
            if (trainFloor < 0) return; var f = RailFloors[trainFloor]; var at = You.transform.position; at.x -= CarV(f.Car) * dt; var q = InCarSpace(f.Car, at); q.x = Mathf.Clamp(q.x, -f.Half, f.Half); q.z = Mathf.Clamp(q.z, f.Z0, f.Z1); q.y = f.Y; You.transform.position = OnCar(f.Car, q);
        }

        /// Whatever happened, you're standing on the ground beside it.
        void OffTrain()
        {
            if (trainFloor >= 0 || trainHop >= 0) { trainFloor = -1; trainHop = -1; var p = You.transform.position; You.ResetAll(); You.Place(new Vector3(p.x, 0, Town.RailZ - 2.6f), 180); } You.Mover = null; Town.RailAboard = false; Town.RailStep = null;
        }
    }
}
