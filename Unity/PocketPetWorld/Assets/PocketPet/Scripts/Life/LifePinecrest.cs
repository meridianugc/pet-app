using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Pinecrest life (part 1): falling snow and long mountain views up there, the plow that
    /// works the pass, the flashing chains sign, and pie at the diner and cocoa at the store.
    public partial class Life
    {
        ParticleSystem snowfall; ParticleSystemRenderer snowRenderer;
        bool pineView, pineViewLock;
        Car plow;
        Renderer[] plowBeacons;
        List<Vector2> plowLaneUp, plowLaneDown;
        float plowS, chainBlink;
        bool plowUp = true;

        void SetUpPinecrest()
        {
            if (Town == null) return;
            // Snow that falls around the camera whenever it's up in the mountains.
            var go = new GameObject("Snowfall");
            go.transform.SetParent(transform, false);
            snowfall = go.AddComponent<ParticleSystem>();
            snowfall.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = snowfall.main;
            main.loop = true; main.startLifetime = 8; main.startSpeed = 0;
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
            main.startColor = new Color(1, 1, 1, 0.9f); main.maxParticles = 3500;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = snowfall.emission; em.rateOverTime = 0;
            var sh = snowfall.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(70, 1, 70);
            var vel = snowfall.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.3f, 0.7f); vel.y = new ParticleSystem.MinMaxCurve(-1.7f, -1.1f); vel.z = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);
            var noise = snowfall.noise; noise.enabled = true; noise.strength = 0.35f; noise.frequency = 0.35f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = Resources.Load<Material>("PocketPet/Particle");
            snowfall.Play();

            // The snowplow, up and down the pass in the outside lane.
            plowLaneUp = Lane(Mtn.Pass.P, 1, 4.3f);
            var rev = (Vector2[])Mtn.Pass.P.Clone(); Array.Reverse(rev);
            plowLaneDown = Lane(rev, 0, 4.3f);
            var spec = new Car.Model { Brand = "Pinecrest", Name = "Snowplow", Kit = "bl-hauler", TopSpeed = 12, Paint = "#F28C28" };
            plow = Car.Spawn(transform, spec, new Vector3(-700, 0, 400), 270, "bl-hauler", 2.4f);
            plow.Ai = true;
            var t = plow.transform;
            var blade = Shapes.Box(t, new Vector3(0, 0.55f, plow.Length / 2 + 0.6f), new Vector3(3.4f, 1.0f, 0.25f), Shapes.Mat(Shapes.Hex("#F2C230"), 0.4f), "Plow blade");
            blade.transform.localRotation = Quaternion.Euler(0, 18, 0);
            plowBeacons = new Renderer[2];
            for (int i = 0; i < 2; i++)
                plowBeacons[i] = Shapes.Ball(t, new Vector3(i == 0 ? -0.5f : 0.5f, 2.12f, 0.1f), 0.28f, Shapes.Glow(Shapes.Hex("#FFB020")), "Plow beacon").GetComponent<Renderer>();
            plowS = 260;

            // The diner and the general store on Main Street.
            Spot("pinediner", "Pine Cone Diner", Town.PineDinerDoor, Town.PineDinerYaw,
                new Act { Name = "Pie and coffee · $9", Minutes = 25, Cost = 9, Main = Need.Hunger, Gain = 95, Also = new[] { (Need.Fun, 25f) }, Prop = "plate", Line = "Best cherry pie in the mountains." },
                new Act { Name = "Hot cocoa · $4", Minutes = 5, Cost = 4, Main = Need.Fun, Gain = 120, Also = new[] { (Need.Hunger, 40f) }, Prop = "mug", Line = "Extra marshmallows." },
                new Act { Name = "Lumberjack breakfast · $16", Minutes = 35, Cost = 16, Main = Need.Hunger, Gain = 150, Also = new[] { (Need.Energy, 20f) }, Prop = "plate", Line = "Pancakes stacked to the ceiling." });
            Spot("pinestore", "Pinecrest General Store", Town.PineStoreDoor, Town.PineStoreYaw,
                new Act { Name = "Buy hot cocoa · $4", Minutes = 5, Cost = 4, Main = Need.Fun, Gain = 120, Also = new[] { (Need.Hunger, 40f) }, Prop = "mug", Line = "Warms you right up." },
                new Act { Name = "Buy trail mix · $6", Minutes = 5, Cost = 6, Main = Need.Hunger, Gain = 240, Line = "Mostly the chocolate bits." },
                new Act { Name = "Browse the shelves", Minutes = 20, Main = Need.Fun, Gain = 45, Line = "They sell everything here. Even snowshoes." });
            SetUpPinecrestSki();
            SetUpPineLife();
        }

        void Spot(string id, string title, Vector3 stand, float face, params Act[] acts)
        {
            var go = new GameObject(title);
            go.transform.SetParent(transform, false);
            var fwd = Quaternion.Euler(0, face, 0) * Vector3.forward;
            go.transform.position = stand + fwd * 1.6f;
            go.transform.rotation = Quaternion.Euler(0, face, 0);
            var box = go.AddComponent<BoxCollider>(); box.center = new Vector3(0, 1.2f, 0); box.size = new Vector3(2.2f, 2.4f, 1.2f);
            var t = go.AddComponent<Thing>();
            t.Id = id; t.Title = title; t.Stand = stand; t.Face = face;
            foreach (var a in acts) t.Add(a);
        }

        /// A lane line beside a road's center line, mitred at each corner. start skips the
        /// first corners (the flat run out of the city).
        static List<Vector2> Lane(Vector2[] p, int start, float off)
        {
            var o = new List<Vector2>();
            for (int i = start; i < p.Length; i++)
            {
                Vector2 R(Vector2 d) => new Vector2(d.y, -d.x);
                Vector2 dIn = i > 0 ? (p[i] - p[i - 1]).normalized : (p[i + 1] - p[i]).normalized;
                Vector2 dOut = i < p.Length - 1 ? (p[i + 1] - p[i]).normalized : dIn;
                var m = R(dIn) + R(dOut);
                if (m.sqrMagnitude < 1e-4f) m = R(dIn);
                // Mitre: keep the lane the same distance from both legs.
                float k = off / Mathf.Max(0.3f, Vector2.Dot(m.normalized, R(dIn)));
                o.Add(p[i] + m.normalized * k);
            }
            return o;
        }

        static float LaneLength(List<Vector2> l) { float s = 0; for (int i = 1; i < l.Count; i++) s += (l[i] - l[i - 1]).magnitude; return s; }

        static Vector2 LaneAt(List<Vector2> l, float s, out Vector2 dir)
        {
            for (int i = 1; i < l.Count; i++)
            {
                float len = (l[i] - l[i - 1]).magnitude;
                if (s <= len || i == l.Count - 1) { dir = (l[i] - l[i - 1]).normalized; return l[i - 1] + dir * Mathf.Min(s, len); }
                s -= len;
            }
            dir = Vector2.right; return l[0];
        }

        bool pineWest;

        void PinecrestTick()
        {
            if (Town == null || snowfall == null) return;
            float dt = Time.deltaTime;
            // Snow and the view.
            var cam = Rig.Cam.transform.position;
            Town.PineLod(cam);
            bool north = Abroad.Here != null && Abroad.Here.Id == "norrland" && !Inside || InWestSnow(cam);
            bool up = north || Mtn.Snowy(cam) || (Rig.Focus.x < Mtn.East - 30 && Rig.Focus.z > -560);
            snowfall.transform.position = cam + Vector3.up * 12 + Rig.Cam.transform.forward * 14;
            var em = snowfall.emission; bool storm = StormView(out float stormNear, out float stormFar, out float stormFalls); em.rateOverTime = stormFalls * (Inside ? 0 : 1) + (up ? (north ? NorthSnow : 420 + 900 * Weather.Snow * (0.4f + Weather.Gust)) : 0);
            bool roofed = !Inside && Indoors(cam); if (snowRenderer == null) snowRenderer = snowfall.GetComponent<ParticleSystemRenderer>(); if (snowRenderer.enabled == roofed) snowRenderer.enabled = !roofed;      // none falls in a tunnel
            bool coast = !Inside && cam.x < -70 && cam.x > Mtn.East && cam.z < -625;
            if (!pineViewLock)
            {
                if (Abroad.Here != null && (Abroad.Here.Id is "west" or "hakone" or "garmisch" or "zurich" or "zermatt" or "vienna" or "salzburg" or "prague" or "budapest" or "warsaw" or "krakow" or "newyork" or "dubai" or "barcelona" or "madrid" or "seville" or "ibiza" or "lisbon" or "porto" or "oslo" or "bergen" or "helsinki" or "reykjavik" or "athens" or "santorini" or "dubrovnik" or "belgrade" or "bucharest" or "istanbul" or "vesuvius" or "modena" || EuroCity.Of(Abroad.Here.Id) is Capital) && !Inside)
                {
                    // The whole bay, from the pier to the mountains and downtown behind.
                    Rig.Cam.farClipPlane = 3600; RenderSettings.fogStartDistance = 500; RenderSettings.fogEndDistance = 3500; if (storm) { RenderSettings.fogStartDistance = stormNear; RenderSettings.fogEndDistance = stormFar; } pineWest = true;
                }
                else if (pineWest) { pineWest = false; Rig.Cam.farClipPlane = Reach.Far; RenderSettings.fogStartDistance = InCar ? Reach.FogNearCar : Reach.FogNear; RenderSettings.fogEndDistance = InCar ? Reach.FogFarCar : Reach.FogFar; }
                else if (up && north)
                {
                    // Clear arctic air: see the fells and the northern lights.
                    Rig.Cam.farClipPlane = 2200;
                    RenderSettings.fogStartDistance = 260;
                    RenderSettings.fogEndDistance = 1900;
                }
                else if (up)
                {
                    Rig.Cam.farClipPlane = 1100;
                    RenderSettings.fogStartDistance = InCar ? 150 : 110;
                    RenderSettings.fogEndDistance = InCar ? 760 : 600;
                }
                else if (coast)
                {
                    // Sea air: see the whole coastline, from the beach houses out to the point.
                    Rig.Cam.farClipPlane = 700;
                    RenderSettings.fogStartDistance = 130;
                    RenderSettings.fogEndDistance = 620;
                }
                else if (pineView)
                {
                    Rig.Cam.farClipPlane = Reach.Far;
                    RenderSettings.fogStartDistance = InCar ? Reach.FogNearCar : Reach.FogNear;
                    RenderSettings.fogEndDistance = InCar ? Reach.FogFarCar : Reach.FogFar;
                }
            }
            pineView = up || coast;
            // The chains sign flashes.
            chainBlink += dt;
            bool on = chainBlink % 1f < 0.5f;
            for (int i = 0; i < Town.ChainLights.Count; i++) Town.ChainLights[i].enabled = i == 0 ? on : !on;
            // First visits.
            var me = InCar && MyCar != null ? MyCar.transform.position : You.transform.position;
            if (me.x < Mtn.East - 10)
            {
                if (InCar && Mtn.OnPath(me.x, me.z, 2) == Mtn.Pass && Save.First("pinepass"))
                    Toast("Pinecrest Pass: the road is icy up here. Brake early before the hairpins, and off-road tires grip better.");
                if (Mtn.Valley.Contains(new Vector2(me.x, me.z)) && Save.First("pinecrest"))
                    Toast("Welcome to Pinecrest! Pie at the Pine Cone Diner, cocoa at the general store, and the lake's just south of Main Street.");
            }
            PlowTick(dt);
            PinecrestSkiTick(dt);
            PineLifeTick();
        }

        void PlowTick(float dt)
        {
            if (plow == null) return;
            var lane = plowUp ? plowLaneUp : plowLaneDown;
            float total = LaneLength(lane);
            plowS += 8.5f * dt;
            if (plowS > total - 2) { plowUp = !plowUp; plowS = 2; lane = plowUp ? plowLaneUp : plowLaneDown; }
            var p2 = LaneAt(lane, plowS, out var d2);
            LaneAt(lane, plowS + 4, out var ahead);
            var look = (d2 + ahead).normalized;
            var p = new Vector3(p2.x, Mtn.H(p2.x, p2.y), p2.y);
            float rise = Mtn.H(p2.x + look.x * 2, p2.y + look.y * 2) - p.y;
            var dir = new Vector3(look.x, rise / 2, look.y).normalized;
            plow.Drive(p, Quaternion.Slerp(plow.transform.rotation, Quaternion.LookRotation(dir), Mathf.Min(1, dt * 5)), 8.5f, false);
            plow.SetLights(Save.minute < 7 * 60 || Save.minute > 18 * 60);
            bool blink = Time.time % 0.8f < 0.4f;
            plowBeacons[0].enabled = blink; plowBeacons[1].enabled = !blink;
        }
    }
}
