using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The people of the Flats: some sit slumped against the walls, some pace the sidewalk
    /// muttering or yelling at nobody. On dealer nights it's a rush: buyers walk right up to
    /// you every few seconds and pay well, but heat climbs twice as fast and the bust risk
    /// is higher while you're here.
    public partial class Life
    {
        class FlatsGuy
        {
            public Avatar Body;
            public bool Sits;
            public Vector3 A, B;
            public float T, Speed, Pause, NextLine;
            public int Dir = 1;
        }

        class RushBuyer
        {
            public Avatar Body;
            public Thing Thing;
            public int Good, Qty, Pay;
            public float Until;
            public bool Arrived;
        }

        readonly List<FlatsGuy> flatsGuys = new List<FlatsGuy>();
        readonly List<RushBuyer> rushBuyers = new List<RushBuyer>();
        readonly List<Light> flatsLamps = new List<Light>();
        readonly Dictionary<Light, float> flatsNeon = new Dictionary<Light, float>();
        float rushClock, rushNext = 15;
        bool flatsPinned;

        bool InFlats
        {
            get { var p = MePos; return PocketPet.Town.FlatsArea.Contains(new Vector2(p.x, p.z)); }
        }

        void SetUpFlats()
        {
            if (Town == null) return;
            foreach (var l in Town.StreetLights)
                if (PocketPet.Town.FlatsArea.Contains(new Vector2(l.transform.position.x, l.transform.position.z))) flatsLamps.Add(l);
            foreach (var l in Town.FlatsLights) { flatsLamps.Add(l); flatsNeon[l] = l.intensity; }

            // Sitters against the walls, slumped over.
            int n = 0;
            for (int i = 0; i < Town.FlatsWalls.Count && n < 9; i += 2, n++)
            {
                var at = Town.FlatsWalls[i];
                var a = Avatar.Spawn(Town.transform, Avatar.Bodies[(i * 5 + 1) % 5].model, (i * 3) % 6, (i * 7) % 8, (i % 5) + 1, i % 3, "Local");
                a.transform.position = at + Vector3.up * 0.02f;
                // Face away from the wall, toward the street.
                a.transform.rotation = Quaternion.LookRotation(Flat(NearestBeatDir(at)) + Vector3.forward * 1e-4f);
                if (i % 3 != 0)
                {
                    // The ones sitting up have an old crate under them.
                    Shapes.Box(Town.transform, at + Vector3.up * 0.21f, new Vector3(0.44f, 0.42f, 0.4f), Look.Wood("#7A5A3E", 1), "Crate").transform.rotation = a.transform.rotation;
                    a.transform.position = at + Vector3.up * (0.42f + Sim.SitLift);
                }
                a.Play(i % 3 == 0 ? "defeat" : "sitdown");
                flatsGuys.Add(new FlatsGuy { Body = a, Sits = true, NextLine = Time.time + UnityEngine.Random.Range(6f, 20f) });
                StartCoroutine(FreezeLater(a, i % 3 == 0 ? "defeat" : "sitdown", 2.5f));
            }

            // Pacers walking a stretch of sidewalk and back, stopping now and then.
            for (int i = 0; i < Town.FlatsBeats.Count; i++)
            {
                for (int j = 0; j < 2; j++)
                {
                    var (s, e) = Town.FlatsBeats[i];
                    var a = Avatar.Spawn(Town.transform, Avatar.Bodies[(i * 2 + j * 3) % 5].model, (i + j * 2) % 6, (i * 3 + j) % 8, (i + j) % 5 + 1, (i + j) % 3, "Local");
                    var g = new FlatsGuy { Body = a, A = s, B = e, T = UnityEngine.Random.value, Speed = UnityEngine.Random.Range(0.7f, 1.2f), Dir = j == 0 ? 1 : -1, NextLine = Time.time + UnityEngine.Random.Range(4f, 16f) };
                    a.transform.position = Vector3.Lerp(s, e, g.T);
                    flatsGuys.Add(g);
                }
            }
        }

        Vector3 NearestBeatDir(Vector3 at)
        {
            // The direction from a wall spot to the closest sidewalk, so sitters face the street.
            Vector3 best = Vector3.forward; float bestD = float.MaxValue;
            foreach (var (a, b) in Town.FlatsBeats)
            {
                var p = ClosestOn(a, b, at);
                float d = (p - at).sqrMagnitude;
                if (d < bestD && d > 0.01f) { bestD = d; best = p - at; }
            }
            return best;
        }

        static Vector3 ClosestOn(Vector3 a, Vector3 b, Vector3 p)
        {
            var ab = b - a;
            float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(0.001f, ab.sqrMagnitude));
            return a + ab * t;
        }

        /// Someone nearby says a line out loud, with a bubble over where they stand.
        void NpcLine(Avatar who, string line, float seconds = 3f, string spoken = null)
        {
            if (who == null || string.IsNullOrEmpty(line)) return;
            var p = who.transform.position + Vector3.up * 2.1f;
            var t = who.transform;
            Hud.Reply(() => t != null ? t.position + Vector3.up * 2.1f : p, line, seconds);
            Voice.Of(who, spoken ?? line, MePos, true);
        }

        IEnumerator FreezeLater(Avatar a, string clip, float wait)
        {
            yield return new WaitForSeconds(wait);
            if (a != null) a.Freeze(clip);
        }

        float lodClock;

        void FlatsTick(bool night)
        {
            if (Town == null) return;
            using (FrameParts.In("what's in view")) Town.SeeFrom(Rig.Cam.transform.position);
            using (FrameParts.In("switching town parts")) Town.TurnTick();
            if ((lodClock -= Time.unscaledDeltaTime) <= 0) { lodClock = 0.25f; using (FrameParts.In("near and far town")) Town.CityLod(Rig.Cam.transform.position); }
            using (FrameParts.In("shop fronts")) Town.FrontsTick();
            using (FrameParts.In("main street rooms")) Town.RoomsStep();
            using (FrameParts.In("sidewalks")) Town.NetTick();
            using (FrameParts.In("gas stations")) Town.GasLod(Rig.Cam.transform.position);
            using (FrameParts.In("ships")) PocketPet.Town.ShipLod(Rig.Cam.transform.position);
            if (!flatsPinned && Save.dealOn)
            {
                flatsPinned = true;
                Town.Pins.Add((new Vector2(234, -140), Shapes.Hex("#8B7D63"), "The Flats"));
            }
            var me = MePos;
            float dt = Time.deltaTime;

            // Lamps that buzz and cut out.
            foreach (var l in flatsLamps)
            {
                if (l == null || !l.enabled) continue;
                float seed = l.GetInstanceID() * 0.137f;
                float n = Mathf.PerlinNoise(Time.time * 3.1f, seed);
                float baseI = flatsNeon.TryGetValue(l, out var b) ? b : Mathf.Lerp(0, 1.2f, darkness);
                l.intensity = baseI * (n < 0.28f ? 0.05f : n < 0.36f ? 0.5f : 1f);
            }

            // People: only bother when you're near enough to see them.
            bool close = (new Vector2(me.x, me.z) - PocketPet.Town.FlatsArea.center).magnitude < 110;
            foreach (var g in flatsGuys)
            {
                if (g.Body == null) continue;
                if (g.Body.gameObject.activeSelf != close) g.Body.gameObject.SetActive(close);
                if (!close) continue;
                float dist = (g.Body.transform.position - me).magnitude;
                if (!g.Sits)
                {
                    if (g.Pause > 0) { g.Pause -= dt; g.Body.Play("idle"); }
                    else
                    {
                        float len = Mathf.Max(1, (g.B - g.A).magnitude);
                        g.T += g.Dir * g.Speed * dt / len;
                        if (g.T >= 1 || g.T <= 0) { g.T = Mathf.Clamp01(g.T); g.Dir = -g.Dir; g.Pause = UnityEngine.Random.Range(1.5f, 5f); }
                        else if (UnityEngine.Random.value < dt * 0.04f) g.Pause = UnityEngine.Random.Range(2f, 6f);
                        var pos = Vector3.Lerp(g.A, g.B, g.T);
                        var dir = (g.B - g.A) * g.Dir; dir.y = 0;
                        g.Body.transform.position = pos;
                        if (dir.sqrMagnitude > 0.001f) g.Body.transform.rotation = Quaternion.Slerp(g.Body.transform.rotation, Quaternion.LookRotation(dir), dt * 5);
                        g.Body.Play("walk", false, true);
                    }
                }
                // Somebody shouts or mutters once in a while, if you're close enough to hear.
                if (Time.time > g.NextLine)
                {
                    g.NextLine = Time.time + UnityEngine.Random.Range(10f, 26f);
                    if (dist < 14 && !Inside)
                    {
                        string line = g.Sits ? Lines.Mumble() : Lines.Yell();
                        NpcLine(g.Body, line, 3.2f);
                        if (!g.Sits && UnityEngine.Random.value < 0.4f) { g.Pause = 2.5f; g.Body.Play("punch", true); }
                    }
                }
            }

            RushTick(true, me);   // walk-up buyers any hour
        }

        void RushTick(bool night, Vector3 me)
        {
            // Walk-up buyers: rush nights in the Flats, on foot, while you have product.
            for (int i = rushBuyers.Count - 1; i >= 0; i--)
            {
                var r = rushBuyers[i];
                if (r.Body == null) { rushBuyers.RemoveAt(i); continue; }
                var to = me - r.Body.transform.position; to.y = 0;
                if (Time.time > r.Until || !InFlats || InCar)
                {
                    if (r.Arrived) Toast("The buyer gave up and walked off.");
                    Destroy(r.Body.gameObject); rushBuyers.RemoveAt(i); continue;
                }
                if (to.magnitude > 1.4f)
                {
                    r.Body.transform.position += to.normalized * Mathf.Min(to.magnitude - 1.3f, 2.6f * Time.deltaTime);
                    r.Body.transform.rotation = Quaternion.Slerp(r.Body.transform.rotation, Quaternion.LookRotation(to), Time.deltaTime * 6);
                    r.Body.Play("walk", false, true);
                }
                else
                {
                    r.Body.Play("idle");
                    r.Body.transform.rotation = Quaternion.Slerp(r.Body.transform.rotation, Quaternion.LookRotation(to + Vector3.forward * 1e-4f), Time.deltaTime * 6);
                    if (!r.Arrived)
                    {
                        r.Arrived = true;
                        string ask = Lines.RushAsk();
                        NpcLine(r.Body, ask + "  (" + r.Qty + " " + Goods[r.Good].name.ToLower() + ", $" + r.Pay + ")", 4.5f, ask);
                        r.Thing.Refresh();
                    }
                }
            }

            if (!Save.dealOn || Save.kingpinMode || !night || !InFlats || InCar || Inside || Stock() == 0 || PartnerAround) { rushClock = 0; return; }
            rushClock += Time.deltaTime;
            if (rushClock < rushNext || rushBuyers.Count >= 2) return;
            rushClock = 0;
            rushNext = UnityEngine.Random.Range(12f, 25f) * (Save.openShop ? 0.7f : 1f);
            NewRushBuyer(me);
        }

        void NewRushBuyer(Vector3 me)
        {
            var have = new List<int>();
            for (int g = 0; g < Goods.Length; g++) if (Save.dealStock[g] > 0 && !BulkOnly(g)) have.Add(g);
            if (have.Count == 0) return;
            int good = have[UnityEngine.Random.Range(0, have.Count)];
            int qty = Mathf.Min(Save.dealStock[good], UnityEngine.Random.Range(1, 4));
            // Flats buyers pay a bit more: they want it now.
            int pay = qty * Mathf.RoundToInt(StreetPrice(good, You.transform.position) * UnityEngine.Random.Range(1.05f, 1.3f));

            // Come from somewhere just out of view on the sidewalk.
            var ang = UnityEngine.Random.Range(0f, 360f);
            var from = me + Quaternion.Euler(0, ang, 0) * Vector3.forward * UnityEngine.Random.Range(11f, 15f);
            from.y = 0;
            var r = PocketPet.Town.FlatsArea;
            from.x = Mathf.Clamp(from.x, r.xMin + 2, r.xMax - 2); from.z = Mathf.Clamp(from.z, r.yMin + 2, r.yMax - 2);
            int k = rushBuyers.Count + Save.dealSales;
            var a = Avatar.Spawn(Town.transform, Avatar.Bodies[k % 5].model, k % 6, (k * 3) % 8, k % 5 + 1, k % 3, "Buyer");
            a.Mirror = true;
            a.transform.position = from;
            var col = a.gameObject.AddComponent<CapsuleCollider>(); col.center = new Vector3(0, 0.8f, 0); col.height = 1.6f; col.radius = 0.4f;
            var t = a.gameObject.AddComponent<Thing>();
            t.Id = "rushbuyer"; t.Title = "Buyer";
            t.Dynamic = true; t.Follow = a.transform;
            var buyer = new RushBuyer { Body = a, Thing = t, Good = good, Qty = qty, Pay = pay, Until = Time.time + 45 };
            t.Add(new Act
            {
                Name = "Sell " + qty + " " + Goods[good].name.ToLower() + " · $" + pay + " · " + Mathf.RoundToInt(BustRisk() * 100) + "% risk",
                Minutes = 1, Anim = "pickup", Loop = false, Line = "Here.",
                Blocked = s => s.wanted > 0 ? "Not with the police after you" : null,
                OnDone = l => l.RushDeal(buyer),
            });
            t.Add(new Act { Name = "Wave them off", Minutes = 0, Line = "Not now.", OnDone = l => { buyer.Until = 0; } });
            t.Refresh();
            rushBuyers.Add(buyer);
            Sfx("ui_click_002", 0.3f);
        }

        void RushDeal(RushBuyer r)
        {
            if (Save.dealStock[r.Good] < r.Qty) { Toast("You don't have enough left.", true); r.Until = 0; return; }
            Save.dealStock[r.Good] -= r.Qty;
            r.Until = 0;
            if (UnityEngine.Random.value < BustRisk()) { Busted(); return; }
            // Twice the usual heat: everybody's watching in the Flats.
            Save.heat = Mathf.Min(100, Save.heat + 2 * (6 + r.Good * 3 + r.Qty));
            Save.dealSales += r.Qty;
            Save.lastDealDay = Save.day;
            DirtyEarn(r.Pay);
            string thanks = Lines.BuyerThanks();
            NpcLine(r.Body, thanks, 2.5f);
            Toast("Flats sale. +$" + r.Pay + " dirty cash   Heat " + Mathf.RoundToInt(Save.heat) + "/100  (2x in the Flats)", Save.heat >= 60);
            if (Save.heat >= 70) Hud.Say("It's getting hot out here. Time to go.", Hud.Coral, 4);
        }

        IEnumerator CityShots(Func<string, float, IEnumerator> snap)
        {
            if (Town == null) yield break;
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            Save.minute = 16 * 60;
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null;
            Rig.Bounds = Town.CamBounds;
            Rig.Focus = new Vector3(560, 0, -136); Rig.Yaw = 200; Rig.Pitch = 58; Rig.Distance = 60;
            Rig.Snap();
            lodClock = 0;
            yield return snap("178-city-aerial", 3.0f);
            Rig.Focus = new Vector3(PocketPet.Town.LoopE, 0, -150); Rig.Yaw = 160; Rig.Pitch = 22; Rig.Distance = 40;
            Rig.Snap(); lodClock = 0;
            yield return snap("179-loop-exit", 2.5f);
            You.Place(new Vector3(478, 0, -103.5f), 90);
            Rig.Focus = You.transform.position + Vector3.up * 1.5f; Rig.Yaw = 250; Rig.Pitch = 12; Rig.Distance = 12;
            Rig.Snap(); lodClock = 0;
            yield return snap("180-city-street", 3.0f);
            // Skyline Downtown and the I-5 ring.
            Rig.Focus = new Vector3(500, 0, 300); Rig.Yaw = 200; Rig.Pitch = 48; Rig.Distance = 120;
            Rig.Snap(); lodClock = 0;
            yield return snap("180a-skyline-aerial", 3.0f);
            Rig.Focus = new Vector3(PocketPet.Town.RingE, 0, 260); Rig.Yaw = 180; Rig.Pitch = 16; Rig.Distance = 38;
            Rig.Snap(); lodClock = 0;
            yield return snap("180b-i5-gantry", 2.5f);
            OpenMap();
            yield return snap("181-big-map", 1.5f);
            Hud.CloseModal();
            You.Place(new Vector3(8, 0, -8), 0);
        }

        IEnumerator FlatsShots(Func<string, float, IEnumerator> snap)
        {
            if (Town == null) yield break;
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            // The highway from above, with its exit signs.
            Save.day = 5; Save.minute = 14 * 60;
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null;
            Rig.Focus = new Vector3(PocketPet.Town.HighwayX, 0, -90); Rig.Yaw = 200; Rig.Pitch = 38; Rig.Distance = 55;
            yield return snap("168-route9", 2.0f);
            // The Flats at night.
            Save.minute = 22 * 60;
            Save.dealOn = true; Save.dealStock = new[] { 6, 4, 2, 0, 0, 0, 0, 0, 0 }; Save.heat = 20;
            You.Place(new Vector3(204, 0, -110), 0);
            Rig.Focus = new Vector3(222, 0, -125); Rig.Yaw = 150; Rig.Pitch = 34; Rig.Distance = 48;
            yield return snap("169-flats-overview", 3.0f);
            // Street level: sitters and pacers.
            Rig.Focus = new Vector3(204, 1, -106); Rig.Yaw = 20; Rig.Pitch = 16; Rig.Distance = 10;
            yield return snap("170-flats-street", 3.0f);
            // A rush buyer walks up.
            NewRushBuyer(You.transform.position);
            if (rushBuyers.Count > 0) { var b = rushBuyers[rushBuyers.Count - 1]; b.Body.transform.position = You.transform.position + You.transform.forward * 1.3f; }
            Rig.FollowTarget = null; Rig.Focus = You.transform.position + Vector3.up; Rig.Yaw = 70; Rig.Pitch = 20; Rig.Distance = 6;
            yield return snap("171-flats-rush", 1.5f);
            foreach (var r in rushBuyers) if (r.Body != null) Destroy(r.Body.gameObject);
            rushBuyers.Clear();
            Save.dealOn = false; Save.dealStock = new int[9]; Save.heat = 0;
        }
    }
}
