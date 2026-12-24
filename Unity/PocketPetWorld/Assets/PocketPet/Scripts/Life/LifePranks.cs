using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Co-op part 2, the playful side: pranks on your partner. Tap them for the prank dial
    /// (water balloon, sneak up and scare them, whoopee cushion, TP their house at night), or
    /// walk up to their parked car and hot-wire it for a joyride. Each prank plays on both
    /// phones. A stolen car comes back wherever the thief leaves it, with a pin to find it.
    public partial class Life
    {
        // Your partner's parked car, as their phone reports it ("C|kind|x|z|yaw").
        Car mateParked;
        int mateParkedKind = -1;
        bool joyride;                 // you're driving your partner's car
        float parkedClock;
        // Your own car, taken by your partner.
        bool carStolen;
        Vector3 stolenFrom;
        float stolenYaw;
        // Toilet paper: on your house (from the save) and on theirs (only while you're here).
        GameObject tpMine, tpTheirs;
        string tpTheirsAt = "";
        AudioClip whoopeeClip;

        static readonly Color Splash = new Color(0.45f, 0.75f, 1f);

        // ---------- The prank dial ----------

        List<Hud.Choice> PrankChoices()
        {
            var list = new List<Hud.Choice>();
            float d = mate == null ? 99 : (mate.transform.position - You.transform.position).magnitude;
            bool seen = mate != null && mateShown && !InCar;
            bool behind = seen && d < 6 && Vector3.Dot(mate.transform.forward, (You.transform.position - mate.transform.position).normalized) < -0.2f;
            bool theyreSitting = matePose == 1;
            bool night = Save.minute >= 20 * 60 || Save.minute < 5 * 60;
            var where = MateHouse(out var houseAt);
            bool atTheirs = where != "" && (You.transform.position - houseAt).magnitude < 26;
            list.Add(new Hud.Choice { Title = "Water balloon", Icon = "droplet", Sub = !seen ? "They need to be in sight" : d > 14 ? "Get within throwing range" : "Splash!", Enabled = seen && d <= 14, Pick = () => StartCoroutine(ThrowBalloon()) });
            list.Add(new Hud.Choice { Title = "Sneak up and scare them", Icon = "eyes", Sub = !seen ? "They need to be in sight" : !behind ? "Get behind them first, close" : "Boo!", Enabled = behind, Pick = () => StartCoroutine(Boo()) });
            list.Add(new Hud.Choice { Title = "Whoopee cushion", Icon = "face-with-tears-of-joy", Sub = !seen || d > 6 ? "Get close to them" : !theyreSitting ? "Wait until they sit down" : "Slip it under them", Enabled = seen && d <= 6 && theyreSitting, Pick = () => DoWhoopee(true) });
            list.Add(new Hud.Choice { Title = "TP their house", Icon = "toilet", Sub = where == "" ? "You don't know where they live yet" : !night ? "Wait until dark (8 PM)" : !atTheirs ? "Go to their " + (where == "cottage" ? "cottage" : "house") + " first" : tpTheirs != null ? "Already done. Beautiful." : "Rolls and rolls of it",
                Enabled = where != "" && night && atTheirs && tpTheirs == null && !InCar, Pick = () => StartCoroutine(TpTheirHouse(where)) });
            list.Add(new Hud.Choice { Title = "Steal their car", Icon = "key", Sub = mateParked != null ? "Their car is parked nearby. Walk up and tap it" : "Their car isn't parked anywhere near", Enabled = mateParked != null && !InCar, Pick = () => { if (mateParked != null) { var t = mateParked.GetComponent<Thing>(); if (t != null) GoTo(t, t.Acts[0].Name); } } });
            return list;
        }

        void OpenPranks()
        {
            if (!Linked && link != null) { Toast("Your partner isn't connected right now."); return; }
            Hud.OpenDial("Prank " + MateName, PrankDialItems(), new RadialDial.Options { Icon = "face-with-tears-of-joy", Text = "Pranks play on both phones. Nothing breaks, nobody gets hurt, and a stolen car always comes back." });
        }

        List<RadialDial.Item> PrankDialItems()
        {
            var items = new List<RadialDial.Item>();
            foreach (var c in PrankChoices())
            {
                var pick = c.Pick;
                items.Add(new RadialDial.Item { Label = c.Title, Sub = c.Sub, Icon = c.Icon, Enabled = c.Enabled, Tint = Hud.Coral, Pick = () => pick() });
            }
            return items;
        }

        /// Where your partner lives: their cottage if they own one, or their house on Maple Lane
        /// (it looks just like yours, at the same spot) while you're visiting.
        string MateHouse(out Vector3 at)
        {
            at = Vector3.zero;
            if (mate == null) return "";
            if (MateOwnsCottage) { at = Town.CottageDoor; return "cottage"; }
            if (visiting) { at = Home.FrontDoor; return "home"; }
            return "";
        }

        // ---------- Water balloon ----------

        IEnumerator ThrowBalloon()
        {
            if (mate == null) yield break;
            You.ResetAll();
            var to = mate.transform.position - You.transform.position; to.y = 0;
            if (to.sqrMagnitude > 0.01f) You.transform.rotation = Quaternion.LookRotation(to);
            You.Look.Play("punch", true);
            link?.Send("R|balloon", true);
            Save.pranks++;
            yield return Wait(0.25f);
            if (mate == null) yield break;
            yield return BalloonFlight(You.Head + You.transform.forward * 0.3f, mate.transform, true);
        }

        /// A wobbly blue balloon arcs to the target and bursts in a spray of water.
        IEnumerator BalloonFlight(Vector3 from, Transform target, bool mine)
        {
            var ball = Shapes.Ball(transform, from, 0.2f, Shapes.Mat(new Color(0.3f, 0.6f, 1f, 1f), 0.9f), "Water balloon");
            float t = 0, time = 0.65f;
            Sfx("ui_click_005", 0.4f);
            while (t < time && target != null)
            {
                t += Time.deltaTime;
                float k = t / time;
                var end = target.position + Vector3.up * 1.45f;
                var p = Vector3.Lerp(from, end, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 1.4f;
                ball.transform.position = p;
                float wob = 1 + Mathf.Sin(t * 28) * 0.12f;
                ball.transform.localScale = new Vector3(0.2f * wob, 0.24f / wob, 0.2f * wob);
                yield return null;
            }
            var at = ball.transform.position;
            Destroy(ball);
            for (int i = 0; i < 3; i++) Burst(at + UnityEngine.Random.insideUnitSphere * 0.25f, Splash);
            Sfx("impactSoft_heavy_000", 0.7f);
            Buzz();
            if (mine) Hud.Say("Direct hit! " + MateName + " is soaked.", Splash, 2.6f);
            else
            {
                You.Look.Play("recievehit", true);
                Hud.Say(MateName + " got you with a water balloon!", Splash, 3f);
                StartCoroutine(Drip(You.Head));
            }
        }

        /// A few seconds of dripping after a soaking.
        IEnumerator Drip(Vector3 head)
        {
            for (int i = 0; i < 6; i++)
            {
                Burst(You.Head + Vector3.down * 0.3f + UnityEngine.Random.insideUnitSphere * 0.2f, Splash);
                yield return Wait(0.5f);
            }
        }

        // ---------- Boo ----------

        IEnumerator Boo()
        {
            if (mate == null) yield break;
            You.ResetAll();
            var behindAt = mate.transform.position - mate.transform.forward * 0.7f;
            You.WalkTo(behindAt);
            float wait = 3;
            while (You.Moving && wait > 0) { wait -= Time.deltaTime; yield return null; }
            if (mate == null) yield break;
            var to = mate.transform.position - You.transform.position; to.y = 0;
            if (to.sqrMagnitude > 0.01f) You.transform.rotation = Quaternion.LookRotation(to);
            You.Look.Play("victory", true);
            link?.Send("R|boo", true);
            Save.pranks++;
            Sfx("ui_error_004", 0.8f);
            Hud.Say("BOO!", Hud.Coral, 1.6f);
            StartCoroutine(Jump(mate.transform, 0.3f));
            yield return Wait(1.2f);
            Hud.Say(MateName + " jumped a mile.", Pink, 2.4f);
        }

        /// A startled hop, done on whoever got scared.
        IEnumerator Jump(Transform who, float height)
        {
            if (who == null) yield break;
            float t = 0;
            var body = who.childCount > 0 ? who.GetChild(0) : who;
            var start = body.localPosition;
            while (t < 0.45f && body != null)
            {
                t += Time.deltaTime;
                body.localPosition = start + Vector3.up * Mathf.Sin(t / 0.45f * Mathf.PI) * height;
                yield return null;
            }
            if (body != null) body.localPosition = start;
        }

        // ---------- Whoopee cushion ----------

        void DoWhoopee(bool mine)
        {
            if (whoopeeClip == null) whoopeeClip = MakeWhoopee();
            var at = mine ? (mate != null ? mate.transform.position : You.transform.position) : You.transform.position;
            AudioSource.PlayClipAtPoint(whoopeeClip, at + Vector3.up * 0.5f, 1f);
            Buzz();
            if (mine)
            {
                link?.Send("R|whoopee", true);
                Save.pranks++;
                You.Look.Play("victory", true);
                Hud.Say("PRRRBBT. " + MateName + " sat right on it.", Hud.Gold, 2.8f);
            }
            else Hud.Say("PRRRBBT! " + MateName + " slipped a whoopee cushion under you.", Hud.Gold, 3.2f);
        }

        /// A rubbery raspberry: a buzzing low tone that sputters and falls.
        static AudioClip MakeWhoopee()
        {
            const int rate = 22050;
            int n = (int)(rate * 0.85f);
            var data = new float[n];
            var rng = new System.Random(7);
            float phase = 0;
            for (int i = 0; i < n; i++)
            {
                float k = i / (float)n;
                float f = Mathf.Lerp(150, 62, k) + Mathf.Sin(k * 60) * 12;
                phase += f / rate;
                float buzz = Mathf.Sign(Mathf.Sin(phase * Mathf.PI * 2)) * 0.6f + Mathf.Sin(phase * Mathf.PI * 4) * 0.25f;
                float sputter = 0.65f + 0.35f * Mathf.Sin(k * 95);
                float env = Mathf.Clamp01(k * 30) * Mathf.Clamp01((1 - k) * 4);
                data[i] = (buzz * sputter + ((float)rng.NextDouble() - 0.5f) * 0.25f) * env * 0.6f;
            }
            var clip = AudioClip.Create("whoopee", n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // ---------- TP their house ----------

        IEnumerator TpTheirHouse(string where)
        {
            You.ResetAll();
            float score = 0;
            yield return MiniMash("TP the house", "Tap fast to throw the rolls", 6, 30, s => score = s);
            tpTheirsAt = where;
            if (tpTheirs != null) Destroy(tpTheirs);
            tpTheirs = BuildTp(where, 0.5f + score * 0.5f);
            link?.Send("R|tp|" + where + "|" + F(score), true);
            Save.pranks++;
            Sfx("jingle_skill", 0.5f);
            Hud.Say(score > 0.8f ? "A masterpiece. Every tree, every gutter." : "That'll take them a while to clean up.", Hud.Gold, 3f);
        }

        /// Streamers of toilet paper over the front of a house: draped from the eaves, hung in loops
        /// over the yard, and a few rolls lying in the grass.
        GameObject BuildTp(string where, float amount)
        {
            var root = new GameObject("Toilet paper").transform;
            root.SetParent(transform, false);
            var paper = Shapes.Mat(new Color(0.97f, 0.97f, 0.95f), 0.05f);
            var rng = new System.Random(where == "cottage" ? 31 : 17);
            float x0, x1, eave, front, yard;
            if (where == "cottage") { x0 = TownCottageFoot.xMin; x1 = TownCottageFoot.xMax; eave = 3.55f; front = TownCottageFoot.yMin - 0.35f; yard = -1; }
            else { x0 = Home.Grid.MinX; x1 = Home.Grid.MinX + Home.Grid.Width; eave = 2.72f; front = -0.2f; yard = -1; }
            int drapes = Mathf.RoundToInt(Mathf.Lerp(6, 14, amount));
            for (int i = 0; i < drapes; i++)
            {
                float x = Mathf.Lerp(x0 + 0.3f, x1 - 0.3f, (i + (float)rng.NextDouble() * 0.6f) / drapes);
                float len = 1.2f + (float)rng.NextDouble() * (eave - 1.4f);
                Ribbon(root, new Vector3(x, eave, front), new Vector3(x + ((float)rng.NextDouble() - 0.5f) * 0.6f, eave - len, front - 0.05f - (float)rng.NextDouble() * 0.2f), 0.1f, paper, rng);
            }
            // Loops swung across the front yard, and a couple over the walk.
            int loops = Mathf.RoundToInt(Mathf.Lerp(3, 7, amount));
            for (int i = 0; i < loops; i++)
            {
                float xa = Mathf.Lerp(x0, x1, (float)rng.NextDouble()), xb = xa + ((float)rng.NextDouble() - 0.5f) * 6f;
                float za = front + yard * (1.5f + (float)rng.NextDouble() * 4f), zb = za + yard * (1 + (float)rng.NextDouble() * 3f);
                Swag(root, new Vector3(xa, 1.8f + (float)rng.NextDouble() * 0.9f, za), new Vector3(xb, 1.6f + (float)rng.NextDouble() * 1.0f, zb), 0.6f + (float)rng.NextDouble() * 0.5f, paper, rng);
            }
            // Spent rolls in the grass.
            for (int i = 0; i < 5; i++)
            {
                var p = new Vector3(Mathf.Lerp(x0, x1, (float)rng.NextDouble()), 0.06f, front + yard * (0.8f + (float)rng.NextDouble() * 5f));
                var roll = Shapes.Cylinder(root, p, new Vector3(0.12f, 0.06f, 0.12f), paper, "Roll");
                roll.transform.rotation = Quaternion.Euler(90, (float)rng.NextDouble() * 360, 0);
                Ribbon(root, p, p + new Vector3(((float)rng.NextDouble() - 0.5f) * 2.4f, 0, ((float)rng.NextDouble() - 0.5f) * 2.4f), 0.1f, paper, rng, true);
            }
            foreach (var r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Reach.Sort(root);
            return root.gameObject;
        }

        static Rect TownCottageFoot => Town.CottageFoot;

        /// A strip of paper hanging (or lying) from a to b, a little twisted, in short flat pieces.
        static void Ribbon(Transform root, Vector3 a, Vector3 b, float width, Material m, System.Random rng, bool flat = false)
        {
            int n = Mathf.Max(2, Mathf.CeilToInt((b - a).magnitude / 0.35f));
            for (int i = 0; i < n; i++)
            {
                var p = Vector3.Lerp(a, b, (i + 0.5f) / n);
                if (!flat) p.x += Mathf.Sin(i * 1.7f) * 0.04f;
                var seg = (b - a) / n;
                var go = Shapes.Box(root, p, new Vector3(width, seg.magnitude * 1.08f, 0.006f), m, "Paper");
                var up = seg.normalized;
                var side = Vector3.Cross(up, Vector3.up).sqrMagnitude < 0.01f ? Vector3.right : Vector3.Cross(up, Vector3.up).normalized;
                var fwd = Vector3.Cross(side, up);
                go.transform.rotation = Quaternion.LookRotation(fwd, up) * Quaternion.Euler(0, Mathf.Sin(i * 0.9f + (float)rng.NextDouble()) * 40, 0);
            }
        }

        /// A sagging loop of paper between two high points (over branches and gutters).
        static void Swag(Transform root, Vector3 a, Vector3 b, float sag, Material m, System.Random rng)
        {
            const int n = 10;
            var prev = a;
            for (int i = 1; i <= n; i++)
            {
                float k = i / (float)n;
                var p = Vector3.Lerp(a, b, k) + Vector3.down * Mathf.Sin(k * Mathf.PI) * sag;
                Ribbon(root, prev, p, 0.09f, m, rng);
                prev = p;
            }
        }

        // ---------- Your own house got TP'd ----------

        void LoadTp()
        {
            if (tpMine != null) Destroy(tpMine);
            tpMine = null;
            if (string.IsNullOrEmpty(Save.tpAt)) return;
            tpMine = BuildTp(Save.tpAt, 0.9f);
            var at = Save.tpAt == "cottage" ? Town.CottageStand : Home.FrontDoor + new Vector3(0, 0, -2.6f);
            var col = tpMine.AddComponent<BoxCollider>();
            col.center = at + new Vector3(0, 1.2f, 0); col.size = new Vector3(6, 2.4f, 3);
            var t = tpMine.AddComponent<Thing>();
            t.Id = "tp"; t.Title = "Toilet paper everywhere";
            t.Stand = at; t.Face = Save.tpAt == "cottage" ? 0 : 0;
            t.Add(new Act { Name = "Clean up the toilet paper", Minutes = 0, Anim = "pickup", Loop = false, Line = "Who DID this. (I know who did this.)", OnDone = l => l.StartCoroutine(l.CleanTp()) });
        }

        IEnumerator CleanTp()
        {
            float s = 0;
            yield return MiniMash("Clean up", "Tap fast to pull it all down", 7, 32, v => s = v);
            Save.tpAt = ""; Save.tpBy = "";
            LoadTp();
            link?.Send("R|tpclean", true);
            Sfx("jingle_skill", 0.5f);
            Toast(s >= 1 ? "Spotless. Plotting your revenge yet?" : "Mostly clean. You'll find bits of it for weeks.");
        }

        // ---------- Stealing their car ----------

        /// Every couple of seconds: where your car is parked, so your partner can find it.
        void SendParked()
        {
            parkedClock += Time.unscaledDeltaTime;
            if (parkedClock < 2) return;
            parkedClock = 0;
            bool parked = OwnCar && !InCar && !carStolen && !Save.carBelow && MyCar.gameObject.activeInHierarchy && !Inside;
            if (!parked) { link.Send("C|-1", false); return; }
            var p = MyCar.transform.position;
            link.Send("C|" + CarKind(MyCar) + "|" + F(p.x) + "|" + F(p.z) + "|" + F(MyCar.transform.eulerAngles.y), false);
        }

        void MateParkedHeard(string[] p)
        {
            if (joyride) return;   // that car is yours for now
            int kind = p.Length >= 2 ? Pi(p[1]) : -1;
            if (kind < 0 || p.Length < 5) { ClearMateParked(); return; }
            var at = new Vector3(Pf(p[2]), 0, Pf(p[3]));
            at.y = Town.GroundY(at.x, at.z, 0);
            float yaw = Pf(p[4]);
            // Their Maple Lane driveway is your driveway on screen: only show it when you're over there.
            if ((AtHomeLot(at) && !visiting) || (MyCar != null && !InCar && (MyCar.transform.position - at).sqrMagnitude < 25)) { ClearMateParked(); return; }
            if (mateParked == null || mateParkedKind != kind)
            {
                ClearMateParked();
                var spec = CarSpec(kind);
                mateParked = Car.Spawn(transform, spec, at, yaw, null, spec.Kit == "rgs-monster-truck" ? 2.8f : 2.1f);
                mateParked.Fuel = 100;
                mateParked.SetUpSound();
                mateParked.Running = false;
                mateParkedKind = kind;
                var t = mateParked.gameObject.AddComponent<Thing>();
                t.Id = "matecar";
                t.Add(new Act { Name = "Hot-wire it", Minutes = 0, Anim = "idle", Line = "They left it right here...", Blocked = s => InCar ? "Get out of your car first" : s.wanted > 0 ? "Not with the police on you" : null, OnDone = l => l.StartCoroutine(l.Hotwire()) });
                t.Add(new Act { Name = "Leave it alone", Minutes = 0, Anim = "idle", Line = "Not today.", OnDone = l => { } });
            }
            else if ((mateParked.transform.position - at).sqrMagnitude > 0.25f || Mathf.Abs(Mathf.DeltaAngle(mateParked.transform.eulerAngles.y, yaw)) > 3)
            {
                mateParked.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
                mateParked.Stop();
            }
            var thing = mateParked.GetComponent<Thing>();
            thing.Title = MateName + "'s " + mateParked.Spec.Full;
            thing.Stand = mateParked.DriverDoor;
            thing.Face = mateParked.transform.eulerAngles.y + 90;
        }

        void ClearMateParked()
        {
            if (mateParked != null && !joyride) Destroy(mateParked.gameObject);
            if (!joyride) { mateParked = null; mateParkedKind = -1; }
        }

        /// Three quick taps under the dash, then it's yours until you get out.
        IEnumerator Hotwire()
        {
            if (mateParked == null || InCar || riding) yield break;
            You.ResetAll();
            You.transform.rotation = Quaternion.Euler(0, mateParked.transform.eulerAngles.y + 90, 0);
            float total = 0;
            for (int i = 0; i < 3; i++)
            {
                float pos = 0;
                yield return MiniMeter("Hot-wire it  ·  wire " + (i + 1) + " of 3", "Tap when the marker hits green", 3.2f + i * 0.6f, 0.3f, v => pos = v);
                float s = MeterScore(pos, 0.3f);
                total += s;
                if (s < 0.4f) Sfx("ui_error_004", 0.5f); else Sfx("ui_click_005", 0.6f);
            }
            if (mateParked == null) yield break;
            if (total < 1.2f) { Hud.Say("Sparks, no start. Try again.", Hud.Coral, 2.4f); yield break; }
            StartJoyride();
        }

        void StartJoyride()
        {
            var car = mateParked;
            rentOld = MyCar;
            MyCar = car;
            riding = true;
            joyride = true;
            car.Fuel = 100;
            EnterCar();
            link?.Send("R|stolen", true);
            Save.pranks++;
            Hud.Say("It started! Drive it anywhere. Get out when you're done and it stays there.", Hud.Gold, 3.6f);
        }

        /// Called from EndRide when you step out of a car that isn't yours.
        void JoyrideEnded(Car car)
        {
            if (!joyride || car != mateParked) return;
            joyride = false;
            var p = car.transform.position;
            link?.Send("R|back|" + F(p.x) + "|" + F(p.z) + "|" + F(car.transform.eulerAngles.y) + "|" + Uri.EscapeDataString(NearestPlace(p)), true);
            Toast("You left " + MateName + "'s car here. They'll get a pin to find it.");
            Destroy(car.gameObject);
            mateParked = null; mateParkedKind = -1;
        }

        /// The closest pin to a spot, for "it's parked by ..." messages.
        string NearestPlace(Vector3 p)
        {
            string best = "the road"; float bd = 60 * 60;
            foreach (var (at, _, label) in Town.Pins)
            {
                float d = (new Vector2(p.x, p.z) - at).sqrMagnitude;
                if (d < bd) { bd = d; best = label; }
            }
            return best;
        }

        // ---------- What your partner did to you ----------

        void PrankHeard(string[] p)
        {
            if (p.Length < 2) return;
            switch (p[1])
            {
                case "balloon":
                    if (mate != null) StartCoroutine(BalloonFlight(mate.transform.position + Vector3.up * 1.5f + mate.transform.forward * 0.3f, You.transform, false));
                    break;
                case "boo":
                    StartCoroutine(Jump(You.transform, 0.35f));
                    You.Look.Play("recievehit", true);
                    Sfx("ui_error_004", 0.8f);
                    Buzz();
                    Hud.Say("AAH! " + MateName + " snuck up on you.", Hud.Coral, 3f);
                    break;
                case "whoopee":
                    DoWhoopee(false);
                    break;
                case "tp":
                    if (p.Length < 3) break;
                    Save.tpAt = p[2] == "cottage" && Save.cottage > 0 ? "cottage" : "home";
                    Save.tpBy = MateName;
                    LoadTp();
                    Notify("tp" + Save.day, "Neighbors", "Your " + (Save.tpAt == "cottage" ? "cottage" : "house") + " just got TP'd. Every tree. Every gutter. " + MateName + " is standing right there, looking innocent.", "Take a look", () => SetWaypoint(Save.tpAt == "cottage" ? Town.CottageStand : Home.FrontDoor, "Your house"), 6);
                    break;
                case "tpclean":
                    if (tpTheirs != null) Destroy(tpTheirs);
                    tpTheirs = null;
                    break;
                case "stolen":
                    if (MyCar == null || InCar || carStolen) break;
                    carStolen = true;
                    stolenFrom = MyCar.transform.position; stolenYaw = MyCar.transform.eulerAngles.y;
                    MyCar.gameObject.SetActive(false);
                    Buzz();
                    Notify("stolen" + Save.day + "_" + Time.frameCount, "Car alarm", "Your " + MySpec().Full + " is GONE. " + MateName + " just hot-wired it and drove off. You can see them on the road.", "Chase them", () => { if (mate != null && mateCar != null) SetWaypoint(mateCar.transform.position, MateName); }, 7);
                    break;
                case "back":
                    if (p.Length < 5) break;
                    var at = new Vector3(Pf(p[2]), 0, Pf(p[3]));
                    string near = p.Length >= 6 ? Uri.UnescapeDataString(p[5]) : "the road";
                    ReturnMyCar(at, Pf(p[4]));
                    Notify("back" + Save.day + "_" + Time.frameCount, MateName, "\"Your car's by " + near + ". Thanks for the ride ;)\"", "Take me there", () => SetWaypoint(MyCar.transform.position, "Your car"), 7);
                    break;
            }
        }

        void ReturnMyCar(Vector3 at, float yaw)
        {
            if (!carStolen || MyCar == null) { carStolen = false; return; }
            carStolen = false;
            at.y = Town.GroundY(at.x, at.z, 0);
            MyCar.gameObject.SetActive(true);
            MyCar.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
            MyCar.Stop();
            PlaceCarThing();
        }

        /// The link dropped or your partner left: nothing stays borrowed.
        void PranksEnd()
        {
            if (joyride && InCar) ExitCar();
            joyride = false;
            ClearMateParked();
            if (carStolen) { ReturnMyCar(stolenFrom, stolenYaw); Toast("Your car is back where you left it."); }
            if (tpTheirs != null) Destroy(tpTheirs);
            tpTheirs = null;
        }

        void PrankTick()
        {
            if (Linked) SendParked();
            // Their Maple Lane house is yours on screen, so their TP only shows while you visit.
            if (tpTheirs != null && tpTheirsAt == "home") tpTheirs.SetActive(visiting);
            if (tpMine != null && Save.tpAt == "home") tpMine.SetActive(!visiting);
        }
    }
}
