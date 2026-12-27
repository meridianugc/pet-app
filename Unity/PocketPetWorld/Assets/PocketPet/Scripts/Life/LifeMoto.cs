using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Your motorcycles out on the road. Any of them is under you the moment you call it. Hold WHEELIE with the gas
    /// on and ride the balance point, lean till a knee drags, thread between two cars, and come off if you get it wrong.
    public partial class Life
    {
        OwnedMoto motoOf;          // which of yours the bike in the world is (null: the dirt bike)
        bool motoLoan;             // it belongs to the shop, out for a ride
        float wheelieRun, kneeFor, kneeAt;
        int kneeCorners;
        readonly Dictionary<Car, float> passZ = new Dictionary<Car, float>();
        float passL = -9, passR = -9, splitAt = -9;

        static string MotoKey(OwnedMoto o) => "ride-moto" + o.model + o.paint + o.glow + string.Join("", o.fit);

        static GameObject MotoPhotoOf(Transform parent, OwnedMoto o)
        {
            var c = Car.Spawn(parent, Motorcycles.Spec(o), parent.position, 100);
            c.Running = false; c.enabled = false; c.GetComponent<DirtBike>().enabled = false;
            Car.All.Remove(c);
            return c.gameObject;
        }

        void CallMoto() => CallMoto(null);

        void CallMoto(OwnedMoto o)
        {
            if (BikeBlocked() != null || Away || riding) return;
            if (You.Bike != null) You.Bike.Dismount();
            You.ResetAll();
            var (at, yaw, here) = BikeSpot(1.05f);
            at.y = Town.GroundY(at.x, at.z, SandFeet.Ground(at));
            BringMoto(o, at, yaw, false);
            if (here) RideMoto();
            else { Toast("Your " + moto.Spec.Name + " is out front, by the gate."); Sfx("ui_pluck_001", 0.4f); }
        }

        /// Puts one of your motorcycles (null: the dirt bike) at a spot, on its stand.
        void BringMoto(OwnedMoto o, Vector3 at, float yaw, bool loan)
        {
            if (moto != null && (motoOf != o || motoLoan != loan)) DropMoto();
            if (moto == null)
            {
                moto = Car.Spawn(transform, o == null ? DirtBike.Spec : Motorcycles.Spec(o), at, yaw);
                motoOf = o; motoLoan = loan;
                moto.SetUpSound();
                moto.Bumped += MotoBump;
                moto.Landed += Landed;
                moto.LoopedOut += () => ThrownOff(-moto.transform.forward, 0.9f, 8, "Too far back!");
                moto.WheelDown += WheelieOver;
                moto.GetComponent<DirtBike>().Passenger = Mochi;
                var t = moto.gameObject.AddComponent<Thing>();
                t.Id = "moto"; t.Title = moto.Spec.Full;
                t.Add(new Act { Name = o == null ? "Ride the dirt bike" : "Hop on", Minutes = 0.5f, Anim = "idle", Blocked = s => PalmBlocked(), OnDone = l => l.RideMoto() });
            }
            moto.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
            moto.Stop(); moto.Running = false; moto.GetComponent<DirtBike>().Fallen = 0;
            PlaceMotoThing();
        }

        void DropMoto()
        {
            if (moto == null || MyCar == moto) return;
            Destroy(moto.gameObject); moto = null; motoOf = null; motoLoan = false;
        }

        void RideMoto()
        {
            if (InCar || riding || moto == null) return;
            rentOld = MyCar;
            MyCar = moto;
            riding = true;
            moto.Fuel = 100;
            moto.GetComponent<DirtBike>().Seat(Save.body, Save.skin, Save.hair, Save.top, Save.bottom, Save.under, Save.socks, Save.shoes);
            wheelieRun = kneeFor = 0; passZ.Clear();
            EnterCar();
            moto.NitroCap = motoOf != null && Motorcycles.Has(motoOf, Motorcycles.Slot.Nitro) > 0 ? 5 : 0; moto.NitroLeft = moto.NitroCap;
            moto.RevUp(1.2f);
            if (Save.First("moto ride")) Toast("Hold WHEELIE with the gas on to lift the front. Ease off the gas at the green mark to stay up.");
        }

        /// Called from EndRide: you stepped off, and it stays right there on its stand.
        void MotoEnded(Car car)
        {
            Rig.CloseChase = false; Dash.Bike(false);
            if (car == null || car != moto) return;
            moto.GetComponent<DirtBike>().Empty();
            PlaceMotoThing();
            if (motoLoan) Toast("Leave it here. Iron Horse will send somebody for it.");
        }

        // ---------- On the move ----------

        void MotoTick(float dt)
        {
            if (!OnMoto || dt <= 0) { if (wheelieRun > 0) wheelieRun = 0; return; }
            float v = moto.Speed;
            if (moto.Wheelie > 8) { wheelieRun += v * dt; if (wheelieRun > 25) Wild("wheelie"); Save[Need.Fun] += dt * 1.5f; }
            Dash.Balance(moto.Wheelie, moto.Spec.Balance, wheelieRun);

            var rig = moto.GetComponent<DirtBike>();
            if (rig.KneeDown) { kneeFor += dt; Haptics.Rumble(0.18f, 11); }
            else if (kneeFor > 0)
            {
                if (kneeFor > 0.7f)
                {
                    kneeCorners = Time.time - kneeAt < 12 ? kneeCorners + 1 : 1; kneeAt = Time.time;
                    Hud.Say("Knee down" + (kneeCorners > 1 ? "  ·  " + kneeCorners + " corners in a row" : ""), Hud.Mint, 2);
                    GainXp(Skill.Driving, 3 + kneeCorners); Save[Need.Fun] += 3; Wild("knee down");
                }
                kneeFor = 0;
            }
            Between(v);
        }

        void WheelieOver(float top)
        {
            float far = wheelieRun; wheelieRun = 0;
            if (top > 12) { Sfx("impactSoft_medium_000", 0.35f); Rig.Knock(5 + top * 0.09f); Haptics.Hit(top / 90); }
            if (far < 12 || !OnMoto) return;
            bool best = far > Save.bestWheelie; if (best) Save.bestWheelie = far;
            Hud.Say("Wheelie  ·  " + Mathf.RoundToInt(far * 3.28f) + " ft" + (best ? "  ·  new best!" : ""), Hud.Gold, 2.6f);
            GainXp(Skill.Driving, Mathf.Min(far * 0.12f, 30)); Save[Need.Fun] += Mathf.Min(far * 0.06f, 10);
        }

        /// Riding the line between two cars: one close on the left and one close on the right inside a breath.
        void Between(float v)
        {
            if (v < 9) { passZ.Clear(); return; }
            var t = moto.transform; Car near = null;
            foreach (var c in Car.All)
            {
                if (c == null || c == moto || !c.gameObject.activeInHierarchy) continue;
                var d = c.transform.position - t.position;
                if (d.sqrMagnitude > 14 * 14 || Mathf.Abs(d.y) > 2) { if (passZ.Count > 0) passZ.Remove(c); continue; }
                float z = Vector3.Dot(d, t.forward), x = Vector3.Dot(d, t.right);
                bool passed = passZ.TryGetValue(c, out float was) && was > 0 && z <= 0;
                passZ[c] = z;
                float gap = Mathf.Abs(x) - c.Width / 2 - moto.Width / 2;
                if (!passed || gap > 1.15f || gap < -0.1f || Vector3.Angle(c.transform.forward, t.forward) is float a && a > 25 && a < 155) continue;
                if (x < 0) passL = Time.time; else passR = Time.time;
                near = c;
            }
            if (near == null || Mathf.Abs(passL - passR) > 0.8f || Time.time - splitAt < 0.8f) return;
            splitAt = Time.time; passL = passR = -9;
            Save.splits++;
            moto.NitroLeft = Mathf.Min(moto.NitroCap, moto.NitroLeft + moto.NitroCap * 0.35f);
            Hud.Say("Split the lane at " + Mathf.RoundToInt(v * 2.237f) + " mph" + (moto.NitroCap > 0 ? "  ·  NOS +" : ""), Hud.Mint, 2.2f);
            GainXp(Skill.Driving, 5 + v * 0.2f); Save[Need.Fun] += 4; Haptics.Hit(0.35f); Wild("lane split");
            near.Honk();
        }

        // ---------- Coming off ----------

        void MotoBump(float v)
        {
            Haptics.Hit(v / 16); Rig.Knock(v);
            if (moto.OnlyRubbed) return;
            Car.Crunch(moto.transform.position, v);
            float hard = moto.Wheelie > 15 ? 7 : moto.Spec.Width > 1.2f ? 17 : 11;      // three wheels are harder to come off
            if (v > hard) ThrownOff(moto.transform.forward, Mathf.Clamp(v / 12, 0.9f, 2.2f), Mathf.Clamp(v * 1.1f, 8, 30), OneOf("That's gonna hurt.", "Over the bars!", "Ouch."));
        }

        void ThrownOff(Vector3 dir, float power, float hurts, string say)
        {
            if (!OnMoto || dying) return;
            var bike = moto; var rig = bike.GetComponent<DirtBike>(); float was = bike.Speed;
            bike.Stop();
            var from = bike.transform.position;
            ExitCar();
            if (InCar) { Rig.Knock(14); return; }       // up on a bridge there's nowhere to land: you hang on
            You.ResetAll();
            var land = from + Vector3.up * 0.02f; land.y = You.transform.position.y;
            if (Town.Walkable(land)) You.Place(land, Quaternion.LookRotation(Flat(dir)).eulerAngles.y);
            dying = true;                                // no hands, no steering, until you're back up
            rig.Fallen = Random.value < 0.5f ? -1 : 1;
            Gore.Ragdoll(You.Look, You.transform.position + Vector3.up * 1.0f, (Flat(dir) + Vector3.up * 0.35f).normalized, power, 0.35f);
            Save.hp = Mathf.Max(20, Save.hp - hurts); lastHurtAt = Time.time;
            Sfx("impactSoft_medium_000", 0.7f); Hud.Say(say, Hud.Coral, 2.2f); Wild("crashed a motorcycle");
            StartCoroutine(SlideOut(bike, Mathf.Min(was, 14)));
            StartCoroutine(BackOnFeet());
        }

        /// The bike goes on without you, on its side, throwing sparks.
        IEnumerator SlideOut(Car bike, float v)
        {
            var dir = bike.transform.forward; float spark = 0;
            while (bike != null && v > 0.4f && bike != MyCar)
            {
                float dt = Time.deltaTime; v = Mathf.MoveTowards(v, 0, 9 * dt);
                var next = bike.transform.position + dir * v * dt;
                if (!Town.Walkable(next + dir * 1.1f)) break;
                next.y = Town.GroundY(next.x, next.z, next.y);
                bike.transform.SetPositionAndRotation(next, bike.transform.rotation * Quaternion.Euler(0, v * 9 * dt, 0));
                if ((spark -= dt) < 0) { spark = 0.06f; Bullets.Burst(next + Vector3.up * 0.05f, Vector3.up, dir, Bullets.Kind.Metal, 0.6f); }
                yield return null;
            }
            if (bike != null && bike == moto) { bike.Stop(); PlaceMotoThing(); }
        }

        IEnumerator BackOnFeet()
        {
            yield return new WaitForSeconds(2.4f);
            var at = You.transform.position;
            foreach (var b in You.Look.GetComponentsInChildren<Rigidbody>()) if (b.name == "Hips") { at.x = b.position.x; at.z = b.position.z; }
            Gore.GetUp(You.Look, false);
            if (Town.Walkable(at)) You.Place(at, You.transform.eulerAngles.y);
            dying = false;
            if (moto != null) moto.GetComponent<DirtBike>().Passenger = Mochi;
        }
    }
}
