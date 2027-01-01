using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The bong beside your couch, and what smoking it does: your character plays the whole thing out by hand
    /// (BongScene.cs), then walks about properly high for a few minutes. Every home you own has one, because every home's
    /// couch does what the one on Maple Lane does. Your girlfriend's cottage doesn't.
    public partial class Life
    {
        public const string SmokeIt = "Smoke the bong";
        readonly List<Thing> bongSeats = new List<Thing>(); Thing bongSeat; BongArt.Set bongSet; float bongLook, highLine = 20, drunkLine = 14, showUntil = -1; Sim.Job bongJob; bool took;

        /// How high you are right now, 0..1. One bowl shows plainly.
        float Stoned => Mathf.Clamp01(Save.high);

        void SetUpHigh()
        {
            foreach (var t in Home.Things.ToArray())
            {
                if (t == null) continue;
                if (t.Id == "sofa" || t.Id.EndsWith("couch")) { t.Add(SmokeAct()); BongBeside(t); }
                if (t.Id != "fridge") continue;
                t.Add(new Act { Name = "Crack open a beer", Minutes = 15, Cost = 4, Main = Need.Fun, Gain = 50, Prop = "beer", Line = "Cheers to me.", OnDone = l => l.Sip(1) });
                t.Add(new Act { Name = "Pour a whiskey", Minutes = 15, Cost = 9, Main = Need.Fun, Gain = 50, Prop = "whiskey", Line = "Just the one.", OnDone = l => l.Sip(1.5f) });
            }
            You.Started += j => { if (j.Act.Name == SmokeIt) { bongJob = j; took = false; } };
            You.Finished += Sober;
        }

        /// Minutes of the game's clock at normal speed: the scene's own seconds are read off it.
        static Act SmokeAct() => new Act { Name = SmokeIt, Minutes = BongScene.Long * 0.6f, Hold = true, Pose = Pose.Sit, Line = "Alright. Let's do this.", Blocked = s => s.high > 1.25f ? "You're high enough already" : null };

        void BongBeside(Thing seat) { if (seat != null && !bongSeats.Contains(seat)) bongSeats.Add(seat); }

        /// Coffee and water take the edge off, sleep clears it.
        void Sober(Sim.Job j)
        {
            if (j.Act.Minutes <= 0) return; string n = j.Act.Name.ToLowerInvariant();
            if (n == "sleep") { Save.buzz = Save.high = 0; } else if (n.Contains("coffee") || n.Contains("water") || n.Contains("espresso")) Save.buzz = Mathf.Max(0, Save.buzz - 0.8f);
        }

        void HighTick()
        {
            float dt = Time.deltaTime; if (Save.high > 0) Save.high = Mathf.Max(0, Save.high - dt / 200f);
            CameraRig.High = Mathf.MoveTowards(CameraRig.High, Stoned, Time.unscaledDeltaTime * 0.22f); Lighting.SetHigh(CameraRig.High);
            var w = Wobble.On(You.Look); w.Drunk = CameraRig.Woozy; w.High = CameraRig.High; w.Free = CanStagger; int fell = w.Stumbles;
            if (fell != stumblesSeen) { stumblesSeen = fell; if (w.Stumble > 0) { Sfx("footstep_wood_00" + Random.Range(0, 5), 0.5f); if (Rig.Eyes) CameraRig.Reel = w.Side * Mathf.Lerp(0.5f, 1, CameraRig.Woozy); } }
            // Munchies.
            if (CameraRig.High > 0.1f && You.Current == null) Save[Need.Hunger] -= dt * 0.16f * CameraRig.High;
            Ramble(dt); BongTick();
        }
        int stumblesSeen;

        /// On your own feet on solid ground with nothing to fall off.
        bool CanStagger => Hud.Walking && !InCar && !garageRide && !onCoaster && !Sniping && !dying && You.Current == null && !You.Sitting && !You.Lying && You.Bike == null && !You.InAir && !Aloft && !(You.Swim != null && You.Swim.Swimming) && Vessel.Here == null && !gunOut && !Hud.Busy;

        static readonly string[] HighTalk =
        {
            "Whoa... have my hands always been this big?", "I could eat a whole pizza. Two pizzas.", "Everything is so soft right now.", "Wait. What was I doing?", "Mochi, you're like... a really good dog.",
            "Is time going slow, or is it me?", "That was smooth. That was really smooth.", "Chips. I need chips.", "Man... colors, though.", "I'm gonna stand here for a second. Or an hour.",
        };
        static readonly string[] DrunkTalk = { "Hic!", "I'm fine. I'm totally fine.", "Who keeps moving the floor?", "I love you guys. I love everybody.", "Hic! 'Scuse me.", "One more. Just one more.", "Why are there two of everything?", "I could drive. No. No I couldn't." };

        void Ramble(float dt)
        {
            if (Hud.Busy || InCar || You.Current != null || gunOut) return;
            if (CameraRig.High > 0.25f) { highLine -= dt; if (highLine <= 0) { highLine = Random.Range(22f, 40f); Say(HighTalk[Random.Range(0, HighTalk.Length)]); return; } } else highLine = Mathf.Min(highLine, 4);
            if (CameraRig.Woozy > 0.5f) { drunkLine -= dt; if (drunkLine <= 0) { drunkLine = Random.Range(18f, 34f); Say(DrunkTalk[Random.Range(0, DrunkTalk.Length)]); } } else drunkLine = Mathf.Min(drunkLine, 5);
        }

        /// The table with everything on it stands by the nearest couch of yours.
        void BongTick()
        {
            bongLook -= Time.unscaledDeltaTime;
            if (bongLook <= 0)
            {
                bongLook = 0.4f; bongSeats.RemoveAll(t => t == null); Thing best = null; float near = 11; var me = You.transform.position;
                foreach (var t in bongSeats) { if (!t.gameObject.activeInHierarchy) continue; float d = (t.Seat - me).magnitude - (t == bongSeat ? 1 : 0); if (d < near) { near = d; best = t; } }
                if (best != bongSeat || best != null && (bongSet == null || bongSet.Table == null))
                {
                    if (bongJob == null || You.Current != bongJob) { if (bongSet != null && bongSet.Table != null) { foreach (var x in bongSet.Table.GetComponents<Thing>()) { Home.Things.Remove(x); } Destroy(bongSet.Table.gameObject); } bongSet = null; bongSeat = best; if (best != null) SetOut(best); }
                }
            }
            var job = You.Current;
            if (job != null && job == bongJob && job.Step == Sim.Job.Phase.Do && job.Act.Minutes > 0 && bongSet != null && bongSet.Table != null)
            {
                var scene = BongScene.For(You.Look); if (!scene.On) { PutAway(); scene.Begin(bongSet, () => You.Current == job && job.Step == Sim.Job.Phase.Do && job.Act.Minutes > 0 ? job.Elapsed / 0.6f : -1, Rig, null); }
                if (!took && job.Elapsed / 0.6f > BongScene.Inhaled) { took = true; Toke(0.85f); }
            }
            if (job != bongJob && bongJob != null) { if (took) showUntil = CameraRig.Clock + 7; bongJob = null; }
        }

        void PutAway() { gunOut = firing = crouched = false; }

        void Toke(float much)
        {
            Save.high = Mathf.Min(1.5f, Save.high + much); Save[Need.Fun] += 30; highLine = 5; drunkLine = Mathf.Max(drunkLine, 15);
            if (Save.First("bong")) Toast("You're high. It wears off in a few minutes. Food sounds amazing.");
        }

        /// Just drank or smoked: the view stays back a moment so you see yourself. Read by EyesTick.
        bool WatchMe => CameraRig.Clock < showUntil && You.Current == null && !gunOut && !InCar;

        void SetOut(Thing seat)
        {
            var turn = Quaternion.Euler(0, seat.SeatYaw, 0); float floor = seat.Stand.y; if (Mathf.Abs(floor - seat.Seat.y) > 1) floor = seat.Seat.y; var sit = new Vector3(seat.Seat.x, floor, seat.Seat.z);
            Vector3 best = Vector3.zero; bool found = false;
            foreach (var (x, z) in new[] { (0.42f, 0.56f), (-0.42f, 0.56f), (0.43f, 0.62f), (-0.43f, 0.62f), (0.50f, 0.70f), (-0.50f, 0.70f), (0.62f, 0.55f), (-0.62f, 0.55f) })
            {
                var p = sit + turn * new Vector3(x, 0, z); if (best == Vector3.zero) best = p; bool free = true;
                foreach (var c in Physics.OverlapCapsule(p + Vector3.up * 0.25f, p + Vector3.up * 0.55f, 0.15f, ~0, QueryTriggerInteraction.Ignore)) if (!c.transform.IsChildOf(You.transform) && !c.transform.IsChildOf(seat.transform) && !c.transform.IsChildOf(Mochi.transform)) free = false;
                if (free) { best = p; found = true; break; }
            }
            if (!found) Debug.Log("[PocketPet] The bong's table stands close to something by " + seat.Title);
            bongSet = BongArt.Make(seat.transform.parent, best, seat.SeatYaw);
            var go = bongSet.Table.gameObject; var box = go.AddComponent<BoxCollider>(); box.isTrigger = false; box.center = new Vector3(0, 0.45f, 0); box.size = new Vector3(0.38f, 0.9f, 0.38f);
            var t = go.AddComponent<Thing>(); t.Id = "bong"; t.Title = "Bong"; t.Stand = seat.Stand; t.Face = seat.Face; t.Seat = seat.Seat; t.SeatYaw = seat.SeatYaw; t.SeatHeight = seat.SeatHeight; t.Add(SmokeAct());
        }

        // ---------- Two players: they see it too ----------

        /// What goes at the end of your state line: how drunk, how high, and how far into the bong you are (-1 not).
        string HighState() { var s = You.Look.GetComponent<BongScene>(); return "|W;" + F(CameraRig.Woozy) + ";" + F(CameraRig.High) + ";" + F(s != null && s.On ? s.At : -1); }

        float mateBong = -1; BongArt.Set mateSet; float mateHighAt;
        /// Takes it off the end of theirs.
        string[] MateWoozy(string[] p)
        {
            if (p.Length == 0 || !p[p.Length - 1].StartsWith("W;")) return p;
            var w = p[p.Length - 1].Split(';'); System.Array.Resize(ref p, p.Length - 1); if (mate == null || w.Length < 4) return p;
            var b = Wobble.On(mate); b.Drunk = Pf(w[1]); b.High = Pf(w[2]); b.Free = true; float at = Pf(w[3]); mateHighAt = Time.unscaledTime;
            if (at < 0) { mateBong = -1; return p; }
            if (Mathf.Abs(at - mateBong) > 1.5f || mateBong < 0) mateBong = at;
            var scene = BongScene.For(mate);
            if (!scene.On && at < 16)
            {
                var me = mate.transform; if (mateSet == null || mateSet.Table == null) { var turn = Quaternion.Euler(0, mateYaw, 0); var spot = mateWant + turn * new Vector3(0.43f, -0.40f, 0.62f); mateSet = bongSet != null && bongSet.Table != null && (bongSet.Table.position - spot).magnitude < 1.2f ? bongSet : BongArt.Make(null, spot, mateYaw); }
                scene.Begin(mateSet, () => { if (mateBong < 0 || Time.unscaledTime - mateHighAt > 4) return -1; mateBong += Time.deltaTime; return mateBong; }, null, () => { if (mateSet != null && mateSet != bongSet && mateSet.Table != null) Destroy(mateSet.Table.gameObject); mateSet = null; });
            }
            return p;
        }
    }
}
