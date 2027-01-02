using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Your trailers: buying one off the yard at Auto World, hitching it by hand, loading a car and strapping it down.
    /// A car on a trailer or hitched to one is "parked" there (Trailer is its garage: bay 0 the deck, bay 1 the hitch),
    /// so it's still there next time you play.
    public partial class Life
    {
        public const int MostTrailers = 4;
        static readonly (string name, string hex)[] TrailerPaints = { ("Black", "#15171B"), ("White", "#ECEBE6"), ("Red", "#A51D22"), ("Blue", "#1F3F7A"), ("Charcoal", "#4A4E55"), ("Orange", "#D9601E") };
        Trailer towNear; float towBlink, towNoted, rampSaid;

        // ---------- Standing them out in the world ----------

        void TrailersOut()
        {
            foreach (var t in new List<Trailer>(Trailer.All)) if (t != null) Destroy(t.gameObject);
            Trailer.All.Clear(); towNear = null;
            for (int i = 0; i < Save.trailers.Count; i++)
            {
                var s = Save.trailers[i]; if (s.id < Trailer.FirstId) s.id = Trailer.FirstId + i;
                if (s.z < -5000 || s.y < -3 || s.y > 60) { var (at, yaw) = YardSpot(); s.x = at.x; s.y = 0; s.z = at.z; s.yaw = yaw; var b = at - Quaternion.Euler(0, yaw, 0) * Vector3.back * (TrailerKind.All[s.kind].Coupler + 2.8f); s.tx = b.x; s.ty = 0; s.tz = b.z; s.tyaw = yaw; }      // left behind in another land: they bring it home
                DressTrailer(Trailer.Spawn(transform, s));
            }
            for (int k = 0; k < TrailerKind.All.Length; k++) DressForSale(Trailer.Spawn(transform, new TrailerSave { id = 1, kind = k, x = Town.YardX, z = Town.YardZ[k], yaw = 270, ramp = true, paint = TrailerPaints[k == 0 ? 2 : 0].hex }, true));
        }

        /// An open spot in the yard for one you've just bought: its nose toward the way out.
        (Vector3 at, float yaw) YardSpot()
        {
            foreach (float z in new[] { 85f, 80f, 90f }) { var at = new Vector3(Town.YardX + 15.5f, 0, z); if (!Trailer.All.Exists(t => (t.A - at).sqrMagnitude < 16)) return (at, 90); }
            return (new Vector3(Town.YardX + 27, 0, 85), 90);
        }

        // ---------- The things you put your hands on ----------

        static Thing TowSpot(Trailer t, string id, string title, Vector3 at, Vector3 size, Vector3 stand)
        {
            var go = new GameObject(title); go.transform.SetParent(t.Root, false); go.transform.localPosition = at; var c = go.AddComponent<BoxCollider>(); c.size = size; c.isTrigger = true;
            var th = go.AddComponent<Thing>(); th.Id = id; th.Title = title; th.Dynamic = true; th.Stand = stand; t.Spots.Add(th); return th;
        }

        void DressTrailer(Trailer t)
        {
            var k = t.K;
            TowSpot(t, "coupler", "Hitch", new Vector3(0, 0.6f, k.Coupler - 0.35f), new Vector3(0.7f, 0.9f, 1.0f), default);
            if (k.Box) TowSpot(t, "ramp", "Ramp", new Vector3(k.Out + 0.1f, 1.1f, k.Rear - 0.1f), new Vector3(0.5f, 1.8f, 0.6f), default);      // the latch on the corner, clear of the straps inside
            else TowSpot(t, "ramp", "Ramp", new Vector3(0, 0.9f, k.Rear - 0.45f), new Vector3(1.7f, 1.6f, 0.7f), default);
            if (k.Box)
            {
                TowSpot(t, "strapF", "Front straps", new Vector3(k.Out + 0.12f, 1.1f, 2.78f), new Vector3(0.4f, 1.9f, 0.9f), default);
                TowSpot(t, "strapR", "Back straps", new Vector3(0, 0.8f, k.Rear + 0.45f), new Vector3(2.0f, 1.0f, 0.7f), default);
            }
            else for (int i = 0; i < 4; i++) TowSpot(t, "strap" + i, "Strap", new Vector3((i % 2 == 0 ? -1 : 1) * (k.Out + 0.05f), 0.7f, k.Rings[i < 2 ? 0 : 1] * 0.92f), new Vector3(0.45f, 0.9f, 0.8f), default);
            TowActs(t);
        }

        void DressForSale(Trailer t)
        {
            var th = TowSpot(t, "trailersale", t.K.Name, new Vector3(0, 1, (t.K.Rear + t.K.Nose) / 2), new Vector3(t.K.Out * 2 + 0.5f, 2, t.K.Nose - t.K.Rear + 0.6f), t.P(t.K.Out + 1, 0, 0));
            th.Add(new Act { Name = "Buy it  ·  $" + t.K.Price.ToString("N0"), Minutes = 0, Dial = true, Blocked = s => s.trailers.Count >= MostTrailers ? "You have " + MostTrailers + " trailers already" : CanBuy(s, t.K.Price) ? null : "It's $" + t.K.Price.ToString("N0"), OnDone = l => l.TrailerDial(t) });
        }

        /// What each part offers right now: one thing at a time.
        void TowActs(Trailer t)
        {
            if (t.ForSale) return;
            foreach (var th in t.Spots)
            {
                th.Acts.Clear(); var k = t.K; var s = t.S;
                void One(string name, Action<Life> act, string anim = "pickup", string sound = null) => th.Add(new Act { Name = name, Minutes = 0, Anim = anim, Loop = false, Sound = sound, OnDone = act });
                switch (th.Id)
                {
                    case "coupler":
                        th.Stand = t.P(-0.95f, 0, k.Coupler - 0.5f); th.Face = t.Yaw + 90; if (!s.hitched) break;
                        if (!s.chains) { One("Clip the chains", l => { s.chains = true; Sfx("under_latch", 0.8f); l.TowActs(t); }); One("Jack it up and unhook", l => l.DropHitch(t, true)); } else One("Unclip the chains", l => { s.chains = false; Sfx("under_latch", 0.6f); l.TowActs(t); });
                        break;
                    case "ramp":
                        th.Stand = k.Box ? t.P(k.Out + 0.65f, 0, k.Rear - 0.3f) : t.P(1.25f, 0, k.Rear - 1); th.Face = t.Yaw - 60;
                        One(s.ramp ? "Close the ramp" : "Drop the ramp", l => l.SwingRamp(t)); break;
                    case "strapF": case "strapR":
                        bool front = th.Id == "strapF"; int pair = front ? 3 : 12; th.Stand = front ? t.P(k.Out + 0.6f, 0, 2.78f) : t.P(0, 0, k.Rear - 0.7f); th.Face = front ? t.Yaw - 90 : t.Yaw;
                        if (t.Load != null && (front || s.ramp)) { bool tied = (s.straps & pair) == pair; One(tied ? "Loosen these straps" : "Strap it down", l => l.Strap(t, pair, !tied)); }
                        break;
                    default:
                        int i = th.Id[5] - '0'; bool on = (s.straps & 1 << i) != 0; float side = i % 2 == 0 ? -1 : 1; th.Stand = t.P(side * (k.Out + 0.6f), 0, k.Rings[i < 2 ? 0 : 1] * 0.92f); th.Face = t.Yaw - side * 90;
                        if (t.Load != null) One(on ? "Loosen the strap" : "Ratchet the strap", l => l.Strap(t, 1 << i, !on)); break;
                }
            }
        }

        void SwingRamp(Trailer t)
        {
            if (t.Entering != null && t.Takes(t.Entering) && !t.WheelsOn(t.Entering)) { Toast("There's a car on the ramp.", true); return; }
            var me = t.Local(You.transform.position); if (t.S.ramp && Mathf.Abs(me.x) < t.K.In && me.y > t.RampEnd) { var p = t.P(t.K.Out + 0.5f, 0, t.K.Rear - 0.8f); You.Place(new Vector3(p.x, 0, p.z), t.Yaw - 90); }
            t.S.ramp = !t.S.ramp; Sfx("metal_hit", 0.5f); TowActs(t);
        }

        void Strap(Trailer t, int bits, bool on)
        {
            if (on) t.S.straps |= bits; else t.S.straps &= ~bits; t.ShowStraps(); Sfx("ui_click_002", 0.7f); Haptics.Hit(0.3f); TowActs(t);
            if (t.S.straps == 15) Toast(t.Load.Spec.Name + " is tied down at all four corners. " + Balance(t));
        }

        static string Balance(Trailer t) => t.Tongue < 9 ? "It sits too far back, so the trailer will sway." : t.Tongue > 17 ? "It sits far forward, heavy on the hitch." : "The weight sits right.";

        // ---------- Hitched and loaded ----------

        /// A car of yours that's parked on a trailer or hitched to one has just been put there.
        void TowMind(Car car, int garage, int bay)
        {
            if (car == null) return; if (TrailerKind.Rated(car.Spec) > 0) car.ShowBall();
            var t = garage >= Trailer.FirstId ? Trailer.ById(garage) : null; if (t == null) return;
            if (bay == 1) t.Hitch(car);
            else { t.Hold(car, LoadPounds(car)); if (car.GetComponent<Thing>() is Thing th) { var at = StepOffDeck(t); th.Dynamic = true; th.Stand = at; th.Face = t.Yaw - 90; } }
            TowActs(t);
        }

        static float LoadPounds(Car c) => c.Spec.Weight > 1 ? c.Spec.Weight * c.Spec.WeightX : 3400;

        /// Beside the trailer, or behind it when there's no room.
        Vector3 StepOffDeck(Trailer t)
        {
            foreach (float side in new[] { -1f, 1f }) { var p = t.P(side * (t.K.Out + 0.65f), 0, 0); p.y = t.A.y; if (Town.Walkable(p)) return p; }
            var b = t.P(0, 0, t.RampEnd - 0.8f); b.y = t.A.y; return b;
        }

        /// Called when you get out. True: it's on a trailer or pulling one, so that's where it stays.
        bool TowParked()
        {
            if (MyCar.Tow != null) { Save.carGarage = MyCar.Tow.S.id; Save.carBay = 1; MyCar.Tow.Note(); TowActs(MyCar.Tow); return true; }
            var t = MyCar.OnDeck; if (t == null || !t.WheelsOn(MyCar)) return false;
            t.Park(MyCar); Save.carGarage = t.S.id; Save.carBay = 0; TowMind(MyCar, Save.carGarage, 0);
            Toast(MyCar.Spec.Name + " is on. " + Balance(t) + " Now strap it down."); return true;
        }

        /// Why a car can't be driven off its trailer yet.
        bool TowLocked(Trailer t, int bay)
        {
            if (bay != 0) return false; string why = t.S.straps != 0 ? "Take the straps off first." : !t.RampDown ? "Drop the ramp first." : null; if (why != null) Toast(why, true); return why != null;
        }

        void DropHitch(Trailer t, bool byHand)
        {
            if (Save.carGarage == t.S.id && Save.carBay == 1) Save.carGarage = 0; foreach (var o in Save.fleet) if (o.garage == t.S.id && o.bay == 1) o.garage = 0;
            t.Unhitch(); TowActs(t); if (byHand) Sfx("metal_hit", 0.5f);
        }

        void TowTick()
        {
            if (Trailer.All.Count == 0) return; var at = InCar && MyCar != null ? MyCar.transform.position : You.transform.position; float most = 0;
            foreach (var t in Trailer.All)
            {
                bool near = (t.A - at).sqrMagnitude < 260 * 260; if (t.Root.gameObject.activeSelf != near) t.Root.gameObject.SetActive(near); if (t.ForSale) continue;
                // Whoever should be here isn't any more (sold, called away, swapped home): let go of it.
                bool Has(int bay) => Save.carGarage == t.S.id && Save.carBay == bay || Save.fleet.Exists(o => o.garage == t.S.id && o.bay == bay);
                if (t.S.hitched && !Has(1)) { DropHitch(t, false); } if (t.Load != null && !Has(0)) { t.LetOff(t.Load); TowActs(t); } else if (t.Load == null && t.S.straps != 0) { t.S.straps = 0; TowActs(t); }
                if (t.Heat > most) most = t.Heat;
            }
            if ((towNoted -= Time.deltaTime) < 0)
            {
                towNoted = 1; towNear = null; float best = 64;
                foreach (var t in Trailer.All) { if (t.ForSale) continue; t.Note(); if (!InCar) TowActs(t); if (InCar && t.Puller == null && MyCar.Tow == null && TrailerKind.Rated(MyCar.Spec) > 0 && (t.CouplerAt - MyCar.Ball).sqrMagnitude is float d && d < best && Vector3.Dot(t.CouplerAt - MyCar.transform.position, MyCar.transform.forward) < 0) { best = d; towNear = t; } }
            }
            Rig.TowBack = Mathf.MoveTowards(Rig.TowBack, InCar && MyCar.Tow is Trailer on ? on.K.Box ? 11.5f : 8.5f : 0, Time.deltaTime * 9); Rig.TowUp = Mathf.MoveTowards(Rig.TowUp, InCar && MyCar.Tow is Trailer up ? up.K.Box ? 2.8f : 1.8f : 0, Time.deltaTime * 3);
            if (most > 0.6f && InCar && Save.First("tow heat")) Toast("The brakes are smoking. This load is too heavy for this truck, so go easy downhill.", true);
        }

        /// While you drive: a ramp that's down holds you, and the first wag gets a word.
        void TowDrive()
        {
            // Backing onto the coupler: it knocks against the truck and stops you, so you can't roll past it.
            if (MyCar.Tow == null && towNear != null && towNear.Puller == null && MyCar.Speed < 0 && MyCar.Speed > -2.5f) { var d = MyCar.transform.InverseTransformDirection(towNear.CouplerAt - MyCar.Ball); if (d.z > -0.12f && d.z < 0.3f && Mathf.Abs(d.x) < 0.7f) { MyCar.Stop(); MyCar.Throttle = 0; Haptics.Hit(0.3f); } }
            if (MyCar.Tow == null) { if (MyCar.OnDeck != null) { MyCar.Handbrake = MyCar.Nitro = false; MyCar.Throttle *= 0.6f; } return; }
            MyCar.Handbrake = false; var t = MyCar.Tow; string why = t.S.ramp ? "The ramp is still down." : t.Load != null && t.S.straps == 0 ? "Nothing is holding the " + t.Load.Spec.Name + ". Strap it down first." : null;
            if (why != null && Mathf.Abs(MyCar.Speed) < 1.5f) { if (MyCar.Throttle > 0.1f && Time.time > rampSaid) { rampSaid = Time.time + 5; Toast(why, true); } MyCar.Throttle = 0; MyCar.Brake = 1; if (MyCar.Reverse) MyCar.Stop(); }
            if (Mathf.Abs(t.Swing) > 5 && Save.First("tow sway")) Toast("It's swaying. Come off the gas and let it settle. Keep the car's weight forward on the trailer.", true);
            if (!t.S.chains && Mathf.Abs(t.Swing) > 9) Breakaway();
        }

        /// No chains on, and it jumped off the ball.
        void Breakaway() { var t = MyCar.Tow; if (t == null || t.S.chains) return; DropHitch(t, false); Car.Crunch(t.CouplerAt, 9); Toast("The trailer jumped off the ball. Clip the chains next time.", true); }

        // ---------- From behind the wheel ----------

        bool TowAction(out string text, out Action act)
        {
            text = null; act = null; if (!OwnCar || Mathf.Abs(MyCar.Speed) > 2.5f || tucking) return false; bool still = Mathf.Abs(MyCar.Speed) < 0.8f;
            if (MyCar.OnDeck is Trailer deck) { if (!still || !deck.WheelsOn(MyCar)) return true; var q = deck.Local(MyCar.transform.position); float off = q.y - deck.K.Best; text = "Park it here  ·  " + (off < -0.55f ? "too far back" : off > 0.6f ? "heavy up front" : "balanced"); act = ExitCar; return true; }
            if (MyCar.Tow != null) return false; int rated = TrailerKind.Rated(MyCar.Spec);
            foreach (var t in Trailer.All)
            {
                if (t.ForSale || (t.A - MyCar.transform.position).sqrMagnitude > 400) continue;
                float gap = (t.CouplerAt - MyCar.Ball).magnitude, turned = Mathf.Abs(Mathf.DeltaAngle(MyCar.transform.eulerAngles.y, t.Yaw));
                if (t.Puller == null && gap < 1.3f && turned < 60)
                {
                    if (rated == 0) { text = "No hitch on this one"; return true; }
                    if (gap > 0.75f || !still) { text = gap > 0.75f ? "Almost there, " + (gap * 3.28f).ToString("0.0") + " ft" : "Stop right here"; return true; }
                    if (t.Load == MyCar) return false; text = "Drop it on the ball"; act = () => HitchUp(t); return true;
                }
                if (!still || t.Load != null || !t.RampDown || MyCar.Width > t.K.In * 2 + 0.22f) continue; var p = t.Local(MyCar.transform.position); if (turned > 90) turned = 180 - turned;
                if (Mathf.Abs(p.x) < 1.2f && turned < 25 && p.y < t.RampEnd && p.y > t.RampEnd - 8) { text = "Winch it on"; act = () => StartCoroutine(WinchOn(t)); return true; }
            }
            return false;
        }

        void HitchUp(Trailer t)
        {
            MyCar.Stop(); var go = MyCar.transform.position - MyCar.Ball; var to = t.CouplerAt + go; to.y = MyCar.transform.position.y; MyCar.transform.position = to;      // the last few inches
            Save.carGarage = t.S.id; Save.carBay = 1; t.Hitch(MyCar); TowActs(t); Sfx("metal_hit", 0.8f); Haptics.Hit(0.7f); int rated = TrailerKind.Rated(MyCar.Spec);
            string w = t.Weight.ToString("N0") + " lb behind a truck that pulls " + rated.ToString("N0") + "."; if (t.Weight > rated) Toast("On the ball, but it's too much: " + w, true); else Toast("On the ball. " + w + " Get out and clip the chains.");
        }

        /// The cable pulls it up the ramp to where it balances.
        IEnumerator WinchOn(Trailer t)
        {
            if (tucking || !InCar) yield break; tucking = true; var car = MyCar; car.Stop(); bool back = Mathf.Abs(Mathf.DeltaAngle(car.transform.eulerAngles.y, t.Yaw)) > 90; float goal = Mathf.Min(t.K.Best, t.K.Stop - car.Length / 2);
            for (float time = 0; time < 14 && InCar && MyCar == car; time += Time.deltaTime)
            {
                var q = t.Local(car.transform.position); if (q.y >= goal - 0.02f) break; float go = Mathf.Min(Time.deltaTime, 0.05f) * 1.9f; var p = t.P(Mathf.MoveTowards(q.x, 0, go * 0.5f), 0, Mathf.Min(goal, q.y + go)); p.y = car.transform.position.y;
                car.Throttle = car.Brake = 0; car.transform.SetPositionAndRotation(p, Quaternion.Euler(0, Mathf.MoveTowardsAngle(car.transform.eulerAngles.y, t.Yaw + (back ? 180 : 0), go * 14), 0)); yield return null;
            }
            car.Stop(); tucking = false; if (InCar && MyCar == car && car.OnDeck == t) ExitCar();
        }

        // ---------- Buying one ----------

        void TrailerDial(Trailer shown)
        {
            var items = new List<RadialDial.Item>();
            foreach (var p in TrailerPaints)
            {
                var c = p; items.Add(new RadialDial.Item { Label = c.name, Swatch = Shapes.Hex(c.hex), Tag = "$" + shown.K.Price.ToString("N0"), Sub = shown.K.Box ? "One car, tool wall, spares and a tent. " + (shown.K.Empty + shown.K.Gear).ToString("N0") + " lb empty" : "One car and four straps. " + (shown.K.Empty + shown.K.Gear).ToString("N0") + " lb empty",
                    Enabled = CanBuy(Save, shown.K.Price), Pick = () => BuyTrailer(shown.S.kind, c.hex) });
            }
            Hud.OpenDial(shown.K.Name, items, new RadialDial.Options { Confirm = true });
        }

        Trailer BuyTrailer(int kind, string hex)
        {
            var k = TrailerKind.All[kind]; if (Save.trailers.Count >= MostTrailers || !CanBuy(Save, k.Price)) return null; Spend(k.Price, k.Name); var (at, yaw) = YardSpot(); int id = Trailer.FirstId; while (Save.trailers.Exists(s => s.id == id)) id++;
            var save = new TrailerSave { id = id, kind = kind, paint = hex, x = at.x, z = at.z, yaw = yaw }; Save.trailers.Add(save); var t = Trailer.Spawn(transform, save); DressTrailer(t); Sfx("ui_confirmation_002", 0.5f);
            Toast("It's yours, parked at the front of the yard. Back your truck up to it."); return t;
        }
    }
}
