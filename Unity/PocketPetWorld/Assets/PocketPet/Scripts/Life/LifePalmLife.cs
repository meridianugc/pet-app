using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Palm Shores part 3, beach life: cliffside homes (sold in Realty, live in them or rent
    /// them to vacationers), lifeguard shifts with rescues, bonfires every night, fireworks
    /// over the pier on Friday and Saturday, beach volleyball (Sunday tournament), beach
    /// dates, and buyers for big loads at the Boardwalk, the Strip and the cliffside parties.
    public partial class Life
    {
        public static readonly string[] BeachHomeNames = { "Bluff House", "Sea Glass Villa", "Sunset Point", "The Overlook", "Casa Marea", "Cliffside Manor" };
        public static readonly int[] BeachHomePrice = { 450000, 620000, 780000, 950000, 1150000, 1400000 };
        static int BeachNightly(int i) => BeachHomePrice[i] / 200;
        public const int GuardPay = 140, GuardPerRescue = 80, VolleyEntry = 25, VolleyPrize = 400;

        void SetUpPalmLife()
        {
            if (Town == null) return;
            // Buyers for big loads (Palm Shores is on the road network, so vans and cars reach it too).
            AddMarket(new Market { Crew = "The Boardwalk crowd", Place = "the Boardwalk", City = "Palm Shores", At = new Vector3(200, 0, -650), Premium = 0.9f, Likes = Velvet, Coast = true });
            AddMarket(new Market { Crew = "Strip bar promoters", Place = "the Strip", City = "Palm Shores", At = new Vector3(520, 0, -546), Premium = 0.95f, Likes = Crystal });
            AddMarket(new Market { Crew = "Cliffside party hosts", Place = "the Cliffside mansions", City = "Palm Shores", At = new Vector3(-300, 0, -648), Premium = 1.0f, Likes = Halo, Coast = true });

            // The cliffside homes.
            for (int i = 0; i < Town.BeachHomeX.Length; i++)
            {
                int k = i;
                var stand = Town.BeachHomeStand(i);
                var t = PalmSpot("beachhome" + i, BeachHomeNames[i], new Vector3(stand.x, i == 5 ? Manor.Top : 0, i == 5 ? -730.1f : -651.9f), new Vector3(i == 5 ? 2.6f : 5f, 3f, 0.6f), stand, 180);
                t.Add(new Act { Name = "About this house", Minutes = 0, OnDone = l => l.Toast(l.BeachHomeAbout(k)) });
                t.Add(new Act { Name = "Buy " + BeachHomeNames[i] + " · $" + BeachHomePrice[i].ToString("N0"), Minutes = 5, Line = "We'll take it.", Blocked = s => s.beachHomes[k] > 0 ? "It's yours" : !CanBuy(s, BeachHomePrice[k]) ? ShortBy(s, BeachHomePrice[k]) : null, OnDone = l => l.BuyBeachHome(k) });
                t.Add(new Act { Name = "Rent it to vacationers", Minutes = 1, Blocked = s => s.beachHomes[k] == 0 ? "You don't own it" : s.beachHomes[k] == 2 ? "Already rented out" : null, OnDone = l => { l.Save.beachHomes[k] = 2; l.Toast(BeachHomeNames[k] + " is listed: about $" + BeachNightly(k).ToString("N0") + " a night, paid every morning."); } });
                t.Add(new Act { Name = "Take it off the rental site", Minutes = 1, Blocked = s => s.beachHomes[k] != 2 ? "It isn't rented out" : null, OnDone = l => { l.Save.beachHomes[k] = 1; l.Toast(BeachHomeNames[k] + " is all yours again."); } });
                HomeDoorActs(t, "beach" + k);
                if (i == 5) continue;      // Cliffside Manor: walk in and use the real rooms
                t.Add(new Act { Name = "Relax on the ocean deck", Minutes = 60, Main = Need.Fun, Gain = 35, Also = new[] { (Need.Energy, 15f) }, Anim = "idle", Line = "I could live out here.", Blocked = s => BeachHomeUse(s, k) });
                t.Add(new Act { Name = "Swim in the infinity pool", Minutes = 45, Main = Need.Fun, Gain = 30, Also = new[] { (Need.Hygiene, 25f), (Need.Energy, -5f) }, Trains = Skill.Fitness, Xp = 40, Anim = "run", Line = "Best pool on the coast.", Blocked = s => BeachHomeUse(s, k) });
                t.Add(new Act { Name = "Throw a pool party · $600", Minutes = 180, Cost = 600, Main = Need.Social, Gain = 80, Also = new[] { (Need.Fun, 60f) }, Trains = Skill.Charisma, Xp = 40, Anim = "victory", Line = "Everybody in the pool!", Blocked = s => BeachHomeUse(s, k) });
            }

            SetUpManor();

            // Lifeguard shifts at the three towers.
            for (int i = 0; i < Town.LifeguardX.Length; i++)
            {
                int k = i;
                var stand = Town.LifeguardStand(i);
                var t = PalmSpot("lifeguard" + i, "Lifeguard tower", stand + new Vector3(-1.0f, 0, 0), new Vector3(0.6f, 2.4f, 2.4f), stand, 270);
                t.Add(new Act { Name = "Work a lifeguard shift · $" + GuardPay + " + rescues", Minutes = 240, Main = Need.Fun, Gain = 10, Also = new[] { (Need.Energy, -20f) }, Trains = Skill.Fitness, Xp = 90, Anim = "idle", Line = "Eyes on the water.",
                    Blocked = s => PalmBlocked() ?? (s.minute < 8 * 60 || s.minute > 16 * 60 ? "Shifts start between 8 AM and 4 PM" : s.guardDay == s.day ? "One shift a day" : null), OnDone = l => l.StartCoroutine(l.GuardRescues(k)) });
                t.Add(new Act { Name = "Ask about lifeguarding", Minutes = 2, Anim = "idle", Line = "Are you hiring?", OnDone = l => l.Toast("\"Four-hour shifts, $" + GuardPay + " plus $" + GuardPerRescue + " for every swimmer you pull out. Start any time from 8 to 4.\"" + (l.Save.guardRescues > 0 ? "  Your rescues so far: " + l.Save.guardRescues + "." : "")) });
            }

            // Bonfires.
            for (int i = 0; i < Town.FirePitX.Length; i++)
            {
                var at = new Vector3(Town.FirePitX[i], 0, Town.FirePitZ);
                var t = PalmSpot("bonfire" + i, "Bonfire pit", at, new Vector3(2.6f, 1.2f, 2.6f), at + new Vector3(0, 0, 2.6f), 180);
                t.Add(new Act { Name = "Sit by the bonfire", Minutes = 45, Main = Need.Fun, Gain = 30, Also = new[] { (Need.Social, 20f) }, Anim = "idle", Line = "Nothing beats a beach fire.", Blocked = s => !BonfireTime(s) ? "The fires are lit from 7 PM to 1 AM" : null });
                t.Add(new Act { Name = "Roast marshmallows", Minutes = 20, Main = Need.Hunger, Gain = 10, Also = new[] { (Need.Fun, 15f) }, Anim = "pickup", Line = "Golden brown. Perfect.", Blocked = s => !BonfireTime(s) ? "The fires are lit from 7 PM to 1 AM" : null });
            }

            // Beach volleyball.
            foreach (var x in new[] { 110f, 160f })
            {
                var t = PalmSpot("volley" + x, "Volleyball court", new Vector3(x, 0, -676), new Vector3(9, 2.2f, 0.4f), new Vector3(x - 2, 0, -673.6f), 180);
                t.Add(new Act { Name = "Play a pickup game", Minutes = 1, Anim = "idle", Blocked = s => PalmBlocked(), OnDone = l => l.StartCoroutine(l.Volley(false)) });
                t.Add(new Act { Name = "Enter the Sunday tournament · $" + VolleyEntry, Minutes = 1, Anim = "idle", Blocked = s => PalmBlocked() ?? (DayName(s.day) != "Sunday" ? "Sundays only" : s.volleyDay == s.day ? "You played it today" : !CanBuy(s, VolleyEntry) ? "Needs $" + VolleyEntry : null), OnDone = l => l.StartCoroutine(l.Volley(true)) });
            }

            BuildBeachDates();
        }

        static bool BonfireTime(LifeSave s) => s.minute >= 19 * 60 || s.minute < 60;

        string BeachHomeUse(LifeSave s, int k) => s.beachHomes[k] == 0 ? "You don't own it" : s.beachHomes[k] == 2 ? "Vacationers are staying here (take it off the rental site first)" : null;

        static readonly string[] BeachHomeLooks =
        {
            "a grey-shingled Malibu beach house with white decks, stacked right over the sand.",
            "three white floors of glass and rooftop lounge, steps from the surf.",
            "board-formed concrete and cedar with a floating top floor that catches every sunset.",
            "four curved floors of glass with a tower stair and a roof pergola.",
            "a Spanish villa with clay tiles, arches, a turret and bougainvillea over the garage.",
            "a mansion of sweeping white curves on its own rock point: a round glass living room over the Pacific, an infinity pool, a car gallery and a workshop hung off the cliff.",
        };

        string BeachHomeAbout(int k)
        {
            int st = Save.beachHomes[k];
            return BeachHomeNames[k] + ": " + BeachHomeLooks[k] + " "
                + (st == 0 ? "$" + BeachHomePrice[k].ToString("N0") + ". Live in it, or rent it out for about $" + BeachNightly(k).ToString("N0") + " a night."
                : st == 1 ? "Yours. Rent it out for about $" + BeachNightly(k).ToString("N0") + " a night."
                : "Yours, rented to vacationers: about $" + BeachNightly(k).ToString("N0") + " a night.");
        }

        void BuyBeachHome(int k)
        {
            if (Save.beachHomes[k] > 0 || !CanBuy(Save, BeachHomePrice[k])) return;
            PayBusiness(BeachHomePrice[k], BeachHomeNames[k]);
            Save.beachHomes[k] = 1;
            JustBought("beach" + k);
            Sfx("jingle_skill", 0.7f);
            Burst(You.Head, Shapes.Hex("#47C6E0"));
            Toast(BeachHomeNames[k] + " is yours! Relax on the deck, throw pool parties, or rent it to vacationers from the Realty app.");
        }

        /// Every morning at 9: vacation rent from the homes you've listed.
        void BeachHomesPayout()
        {
            Save.beachPaidDay = Save.day;
            int total = 0, nights = 0;
            for (int i = 0; i < Save.beachHomes.Length; i++)
            {
                if (Save.beachHomes[i] != 2) continue;
                bool weekend = Save.day % 7 == 0 || Save.day % 7 == 6 || Save.day % 7 == 5;
                if (UnityEngine.Random.value > (weekend ? 0.95f : 0.72f)) continue;      // an empty night
                int rent = Mathf.RoundToInt(BeachNightly(i) * (weekend ? 1.25f : 1f));
                total += rent; nights++;
            }
            if (total <= 0) return;
            Save.money += total;
            Save.beachTotal += total;
            Toast("Vacation rentals: " + nights + (nights == 1 ? " house" : " houses") + " booked last night, +$" + total.ToString("N0") + ".");
        }

        /// The Realty app's Beach homes tab.
        void BeachHomesTab(RectTransform body)
        {
            for (int i = 0; i < BeachHomeNames.Length; i++)
            {
                int k = i, col = i % 3, row = i / 3;
                int st = Save.beachHomes[i];
                var card = Hud.Card("Home", body, new Color(1, 1, 1, 0.07f));
                Ui.Place(card.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(col * 418, -40 - row * 262), new Vector2(406, 250));
                var band = Ui.Panel("Band", card.transform, Shapes.Hex("#5FA9C9"), false, 1.6f);
                Ui.Place(band.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(12, -12), new Vector2(382, 84));
                var photo = new GameObject("Photo", typeof(RectTransform)).AddComponent<UnityEngine.UI.RawImage>();
                photo.transform.SetParent(band.transform, false);
                photo.texture = Resources.Load<Texture2D>("PocketPet/Homes/beach" + i); photo.raycastTarget = false;
                Ui.Place(photo.rectTransform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(382, 84));
                var n = Ui.Label("Name", card.transform, BeachHomeNames[i], 23, Color.white, true, TextAnchor.UpperLeft);
                Ui.Place(n.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -100), new Vector2(380, 30));
                string info = (st == 0 ? "$" + BeachHomePrice[i].ToString("N0") : st == 1 ? "Yours  ·  you live here" : "Yours  ·  rented to vacationers")
                    + "\nAbout $" + BeachNightly(i).ToString("N0") + " a night as a vacation rental";
                var d = Ui.Label("Info", card.transform, info, 17, Hud.Muted, false, TextAnchor.UpperLeft);
                Ui.Place(d.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -132), new Vector2(380, 52));
                string label = st == 0 ? "Buy" : st == 1 ? "Rent it out" : "Stop renting";
                bool ok = st > 0 || CanBuy(Save, BeachHomePrice[i]);
                var b = Hud.Pill(card.transform, label, ok ? Hud.Mint : new Color(1, 1, 1, 0.1f), ok ? Hud.Ink : Hud.Muted, 19, () =>
                {
                    if (Save.beachHomes[k] == 0) { if (CanBuy(Save, BeachHomePrice[k])) BuyBeachHome(k); else { Toast(ShortBy(Save, BeachHomePrice[k]), true); return; } }
                    else Save.beachHomes[k] = Save.beachHomes[k] == 1 ? 2 : 1;
                    OpenRealtyApp(3);
                });
                Ui.Place((RectTransform)b.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(14, 12), new Vector2(186, 50));
                var go = Hud.Pill(card.transform, "Go there", new Color(1, 1, 1, 0.12f), Color.white, 19, () => { Hud.CloseModal(); SetWaypoint(Town.BeachHomeStand(k), BeachHomeNames[k]); });
                Ui.Place((RectTransform)go.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(206, 12), new Vector2(186, 50));
            }
        }

        // ---------- Lifeguarding ----------

        IEnumerator GuardRescues(int tower)
        {
            BeginPalmGame();
            Save.guardDay = Save.day;
            float x = Town.LifeguardX[tower];
            // Up in the tower, watching the water.
            You.Place(new Vector3(x, 2.6f, -669.2f), 180);
            PalmCam(new Vector3(x, 2.5f, -676), 20, 14, 18);
            yield return Wait(1.0f);
            int saved = 0, calls = UnityEngine.Random.Range(1, 4);
            var swimmer = new GameObject("Swimmer in trouble").transform; swimmer.SetParent(transform, false);
            Shapes.Ball(swimmer, Vector3.zero, 0.45f, PM("#C99A7A", 0.3f), "Head").transform.localPosition = Vector3.zero;
            var arm = Shapes.Pill(swimmer, new Vector3(0.3f, 0.5f, 0), new Vector3(0.12f, 0.4f, 0.12f), PM("#C99A7A", 0.3f), "Arm").transform;
            arm.localPosition = new Vector3(0.3f, 0.5f, 0);
            for (int c = 0; c < calls; c++)
            {
                var at = new Vector3(x + UnityEngine.Random.Range(-25f, 25f), Town.OceanY + 0.1f, Town.SandEdge - UnityEngine.Random.Range(20f, 55f));
                swimmer.position = at;
                swimmer.gameObject.SetActive(true);
                Hud.Say("Swimmer in trouble!", Hud.Coral, 1.8f);
                Buzz();
                PalmCam(at + Vector3.up, 10, 16, 16);
                for (float t = 0; t < 1.2f; t += Time.deltaTime) { arm.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 14) * 40); yield return null; }
                float spot = 0, swim = 0;
                yield return MiniMeter("Spot them!", "Tap when the marker's on the swimmer", 3.0f, 0.28f, p => spot = MeterScore(p, 0.28f));
                if (spot > 0.35f) yield return MiniMash("Swim out!", "Tap fast", 3.5f, 18, p => swim = p);
                if (spot > 0.35f && swim >= 0.6f)
                {
                    saved++;
                    You.Place(new Vector3(at.x, 0, at.z + 1.2f), 180);
                    PalmCam(at + Vector3.up, 10, 18, 9);
                    Hud.Say("Got them! Back to shore.", Hud.Mint, 1.6f);
                    yield return Wait(1.3f);
                }
                else { Hud.Say("Another guard got there first.", Hud.Gold, 1.6f); yield return Wait(1.0f); }
                swimmer.gameObject.SetActive(false);
            }
            Destroy(swimmer.gameObject);
            int pay = GuardPay + saved * GuardPerRescue;
            Save.money += pay;
            Save.guardShifts++; Save.guardRescues += saved;
            Sfx("jingle_money", 0.5f);
            Toast("Lifeguard shift done: " + saved + " of " + calls + (calls == 1 ? " rescue" : " rescues") + ", +$" + pay + ".");
            EndPalmGame(Town.LifeguardStand(tower), 270);
        }

        // ---------- Volleyball ----------

        IEnumerator Volley(bool tournament)
        {
            BeginPalmGame();
            if (tournament) { Spend(VolleyEntry, "Volleyball tournament"); Save.volleyDay = Save.day; }
            float x = 110;
            if ((You.transform.position - new Vector3(160, 0, -676)).sqrMagnitude < (You.transform.position - new Vector3(110, 0, -676)).sqrMagnitude) x = 160;
            You.Place(new Vector3(x - 2, 0, -673.2f), 180);
            PalmCam(new Vector3(x, 1.4f, -676), 300, 14, 13);
            int won = 0, games = tournament ? 3 : 1;
            for (int g = 0; g < games; g++)
            {
                int points = 0;
                for (int r = 0; r < 3; r++)
                {
                    float q = 0;
                    yield return MiniMeter((tournament ? "Match " + (g + 1) + " of 3 · " : "") + "Spike " + (r + 1), "Tap in the green", 2.8f + g * 0.4f, 0.26f, p => q = MeterScore(p, 0.26f));
                    You.Look.Play("jump", true);
                    if (q > 0.6f) { points++; Hud.Say("Kill!", Hud.Mint, 1.0f); } else Hud.Say("Dug out", Hud.Gold, 1.0f);
                    yield return Wait(0.7f);
                }
                if (points >= 2) won++;
                else if (tournament) break;
            }
            Save[Need.Fun] += 25; Save[Need.Social] += 15;
            Save.skills[(int)Skill.Fitness] += 6;
            if (tournament && won == 3)
            {
                Save.money += VolleyPrize;
                Sfx("jingle_money", 0.6f);
                Burst(You.Head, Hud.Gold);
                Toast("You won the Sunday tournament! +$" + VolleyPrize + ".");
            }
            else Toast(tournament ? "Out after " + (won + 1) + (won == 0 ? " match." : " matches.") + " Next Sunday!" : won == 1 ? "Good game! You took it." : "Close one. Rematch?");
            EndPalmGame(new Vector3(x - 2, 0, -673.6f), 180);
        }

        // ---------- Fireworks ----------

        float fireworkClock;

        void FireworksTick()
        {
            string dn = DayName(Save.day);
            bool night = (dn == "Friday" || dn == "Saturday") && Save.minute >= 21 * 60 && Save.minute < 22 * 60 + 30;
            if (!night || (You.transform.position - new Vector3(Town.PierX, 0, Town.PierEnd)).sqrMagnitude > 600 * 600) return;
            fireworkClock -= Time.deltaTime;
            if (fireworkClock > 0) return;
            fireworkClock = UnityEngine.Random.Range(0.35f, 0.9f);
            string[] colors = { "#FF5A5F", "#FFD166", "#3DDC97", "#4F9BD9", "#E86A9A", "#FFFFFF" };
            var at = new Vector3(Town.PierX + UnityEngine.Random.Range(-40f, 40f), UnityEngine.Random.Range(32f, 55f), Town.PierEnd - UnityEngine.Random.Range(10f, 60f));
            Firework(at, Shapes.Hex(colors[UnityEngine.Random.Range(0, colors.Length)]));
            Sfx("impactSoft_medium_000", 0.25f);
            if (Save.First("fireworks")) Toast("Fireworks over Sunset Pier! Every Friday and Saturday at 9 PM.");
        }

        /// A big firework shell: a wide sphere of bright sparks that fall and fade, visible from across the beach.
        void Firework(Vector3 at, Color color, float big = 1)
        {
            var go = new GameObject("Firework");
            go.transform.position = at;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 0.3f; main.loop = false; main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f * Mathf.Sqrt(big), 2.0f * Mathf.Sqrt(big)); if (Shooting) main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            main.startSpeed = new ParticleSystem.MinMaxCurve(11f * big, 15f * big); main.startSize = new ParticleSystem.MinMaxCurve(0.7f * Mathf.Sqrt(big), 1.1f * Mathf.Sqrt(big));
            main.startColor = color; main.gravityModifier = 0.35f; main.maxParticles = 320;
            var em = ps.emission; em.rateOverTime = 0; em.SetBursts(new[] { new ParticleSystem.Burst(0, (short)Mathf.Min(320, 130 * big)) });
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = 0.5f;
            var drag = ps.limitVelocityOverLifetime; drag.enabled = true; drag.dampen = 0.12f; drag.limit = 3f * big;
            var col = ps.colorOverLifetime; col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(new Gradient { colorKeys = new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, alphaKeys = new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 0.6f), new GradientAlphaKey(0, 1) } });
            var size = ps.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0.3f));
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = Resources.Load<Material>("PocketPet/Particle");
            // Every third spark draws a tail behind it.
            var tail = ps.trails; tail.enabled = true; tail.ratio = 0.34f; tail.lifetime = 0.22f; tail.minVertexDistance = 0.8f; tail.dieWithParticles = true; tail.inheritParticleColor = true; tail.widthOverTrail = new ParticleSystem.MinMaxCurve(0.45f, AnimationCurve.Linear(0, 1, 1, 0)); r.trailMaterial = r.sharedMaterial;
            ps.Play();
            // A quick flash of light on the water below.
            var light = new GameObject("Flash").AddComponent<Light>();
            light.transform.SetParent(go.transform, false);
            light.type = LightType.Point; light.color = color; light.range = 90; light.intensity = 4;
            StartCoroutine(FadeFlash(light));
            Destroy(go, 3);
        }

        IEnumerator FadeFlash(Light l)
        {
            for (float t = 0; t < 0.6f && l; t += Time.deltaTime) { l.intensity = 4 * (1 - t / 0.6f); yield return null; }
            if (l) l.enabled = false;
        }

        // ---------- Beach dates ----------

        static Vector3 PierBench => new Vector3(Town.PierX - 6, 0, Town.PierEnd - 37.4f);

        void BuildBeachDates()
        {
            // A bench at the end of the pier, facing the sunset.
            var bench = new GameObject("Sunset bench").transform; bench.SetParent(transform, false);
            bench.position = PierBench;
            var wood = PM("#9C7A52", 0.3f);
            var seatBox = Shapes.Box(bench, Vector3.zero, new Vector3(2.4f, 0.1f, 0.6f), wood, "Seat"); seatBox.transform.localPosition = new Vector3(0, 0.45f, 0);
            var back = Shapes.Box(bench, Vector3.zero, new Vector3(2.4f, 0.6f, 0.08f), wood, "Back"); back.transform.localPosition = new Vector3(0, 0.8f, 0.3f);
            foreach (var dx in new[] { -1.05f, 1.05f }) { var leg = Shapes.Box(bench, Vector3.zero, new Vector3(0.08f, 0.45f, 0.5f), PM("#3A3F4A", 0.5f), "Leg"); leg.transform.localPosition = new Vector3(dx, 0.22f, 0); }
            // Two logs by the first bonfire.
            foreach (var dx in new[] { -1.6f, 1.6f })
            {
                var log = Shapes.Cylinder(transform, Vector3.zero, new Vector3(0.45f, 0.8f, 0.45f), PM("#7A5A44", 0.1f), "Log seat");
                log.transform.position = new Vector3(Town.FirePitX[0] + dx, 0.22f, Town.FirePitZ + 1.9f);
                log.transform.rotation = Quaternion.Euler(0, 0, 90);
            }
            var spots = new[]
            {
                (PierBench + new Vector3(0, 0, 1.4f), 180f, PierBench + new Vector3(-0.55f, 0, 0), "Have the date", "Look at that sky.", 30f, 25f, "mug"),
                (Town.TikiAt + new Vector3(-1.5f, 0, 5.0f), 180f, Town.TikiAt + new Vector3(-1.5f, 0, 3.6f), "Have the date", "Two mai tais, please!", 40f, 45f, "plate"),
                (new Vector3(Town.FirePitX[0] - 1.6f, 0, Town.FirePitZ + 3.4f), 180f, new Vector3(Town.FirePitX[0] - 1.6f, 0, Town.FirePitZ + 1.9f), "Have the date", "I love the sound of the waves.", 35f, 20f, (string)null),
            };
            for (int i = 0; i < spots.Length; i++)
            {
                var (stand, face, seat, act, line, fun, hunger, prop) = spots[i];
                int spot = 2 + i;
                var go = new GameObject("Beach date " + spot); go.transform.SetParent(transform, false); go.transform.position = seat;
                var box = go.AddComponent<BoxCollider>(); box.center = new Vector3(0, 0.5f, 0); box.size = new Vector3(1.2f, 1.0f, 1.0f);
                var t = go.AddComponent<Thing>();
                t.Id = "beachdate" + spot; t.Title = DateNames[spot];
                t.Stand = stand; t.Face = face; t.Seat = seat; t.SeatYaw = face; t.SeatHeight = 0.45f;
                var also = hunger > 0 ? new[] { (Need.Fun, fun), (Need.Hunger, hunger) } : new[] { (Need.Fun, fun) };
                t.Add(new Act { Name = act, Minutes = 60, Cost = DateCost[spot], Main = Need.Social, Gain = 75, Also = also, Trains = Skill.Charisma, Xp = 30, Pose = Pose.Sit, Prop = prop, Line = line,
                    Blocked = s => dateWith == null || dateSpot != spot ? "No date planned here" : null, OnDone = l => l.RunDate() });
                if (spot == 3) t.Add(new Act { Name = "Have a mai tai · $14", Minutes = 30, Cost = 14, Main = Need.Fun, Gain = 20, Pose = Pose.Sit, Prop = "cup", Line = "Tastes like vacation." });
                dateThings[spot] = t;
            }
        }

        /// Where your date sits at a beach date spot (next to you).
        static Vector3 BeachDateSeat(int spot) => spot == 2 ? PierBench + new Vector3(0.55f, 0, 0)
            : spot == 3 ? Town.TikiAt + new Vector3(0, 0, 3.6f)
            : new Vector3(Town.FirePitX[0] + 1.6f, 0, Town.FirePitZ + 1.9f);

        void PalmLifeTick()
        {
            if (Town == null) return;
            Town.BonfiresLit = BonfireTime(Save);
            if (Save.minute >= 9 * 60 && Save.beachPaidDay != Save.day) BeachHomesPayout();
            FireworksTick();
        }
    }
}
