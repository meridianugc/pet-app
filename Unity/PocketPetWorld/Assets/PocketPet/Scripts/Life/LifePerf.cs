using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The performance shop at Row Motors Service: twelve kinds of parts, each from stock to
    /// Street, Sport and Race. Every stage shows real gains in power, 0-60, top speed,
    /// handling and braking.
    public partial class Life
    {
        static readonly (string name, string what, int[] cost, float top, float accel, float grip, float brake, float loud)[] PerfParts =
        {
            ("Turbo", "Big power up top", new[] { 2500, 6000, 12000 }, 0.05f, 0.10f, 0, 0, 0.05f),
            ("Supercharger", "Instant boost off the line", new[] { 3000, 7000, 14000 }, 0.03f, 0.12f, 0, 0, 0.08f),
            ("Camshaft", "Revs higher, pulls harder", new[] { 900, 2200, 4500 }, 0.04f, 0.05f, 0, 0, 0.04f),
            ("Cold air intake", "Breathes better", new[] { 500, 1200, 2500 }, 0.02f, 0.04f, 0, 0, 0.03f),
            ("Exhaust", "Freer flow, a meaner sound", new[] { 600, 1500, 3000 }, 0.03f, 0.04f, 0, 0, 0.25f),
            ("Internals", "Forged pistons, rods and crank", new[] { 2000, 5000, 10000 }, 0.05f, 0.06f, 0, 0, 0),
            ("ECU tune", "Fuel and timing maps", new[] { 800, 1800, 3500 }, 0.04f, 0.05f, 0, 0, 0),
            ("Transmission", "Quicker, shorter shifts", new[] { 1200, 2800, 6000 }, 0.01f, 0.07f, 0, 0, 0),
            ("Suspension", "Coilovers and sway bars", new[] { 1000, 2500, 5500 }, 0, 0, 0.08f, 0, 0),
            ("Tires", "Stickier rubber", new[] { 700, 1600, 3200 }, 0, 0.02f, 0.09f, 0.10f, 0),
            ("Brakes", "Big brake kit", new[] { 600, 1400, 3000 }, 0, 0, 0, 0.25f, 0),
            ("Lightweight", "Carbon panels, light seats", new[] { 1500, 3500, 7000 }, 0.01f, 0.05f, 0.03f, 0.05f, 0),
        };
        static readonly string[] PerfStage = { "Stock", "Street", "Sport", "Race" };

        int PerfLevel(int i) => Save.carParts != null && i < Save.carParts.Length ? Mathf.Clamp(Save.carParts[i], 0, 3) : 0;

        (float top, float accel, float grip, float brake, float loud) PerfGains()
        {
            float top = 0, accel = 0, grip = 0, brake = 0, loud = 0;
            for (int i = 0; i < PerfParts.Length; i++)
            {
                int l = PerfLevel(i);
                var p = PerfParts[i];
                top += p.top * l; accel += p.accel * l; grip += p.grip * l; brake += p.brake * l; loud += p.loud * l;
            }
            return (top, accel, grip, brake, loud);
        }

        /// Horsepower shown in the shop. Gearing, tires and weight make the car quicker without adding horsepower,
        /// so their share (Model.Chassis) is taken back out.
        static int Horsepower(Car.Model m) => m.Real ? m.HorsesNow : Mathf.RoundToInt(m.Accel * m.TopSpeed * 1.25f / Mathf.Max(0.5f, m.Chassis));

        static string PowerLine(Car.Model m) => Horsepower(m).ToString("N0") + " hp" + (m.Real ? "  ·  " + m.TorqueNow.ToString("N0") + " lb-ft" : "");

        /// Realistic power gains: the share of the car's stock horsepower each stage adds (Street, Sport, Race).
        /// Boost is the big one (a Race turbo kit is twin turbos, about +55%); bolt-ons add a few percent each.
        /// Turbo and supercharger together (twin-charging) don't simply stack: the smaller one counts 40%.
        static readonly float[][] PerfHp =
        {
            new[] { 0f, 0.20f, 0.36f, 0.55f },   // turbo
            new[] { 0f, 0.16f, 0.30f, 0.45f },   // supercharger
            new[] { 0f, 0.03f, 0.06f, 0.09f },   // cam
            new[] { 0f, 0.02f, 0.03f, 0.04f },   // intake
            new[] { 0f, 0.02f, 0.04f, 0.06f },   // exhaust
            new[] { 0f, 0.02f, 0.04f, 0.06f },   // internals (forged, holds more boost)
            new[] { 0f, 0.04f, 0.07f, 0.10f },   // ECU tune
        };
        static bool AddsHp(int part) => part < PerfHp.Length;

        /// What the parts do to the car: engine power (hp), and how much quicker gearing, tires and weight make it.
        (float hp, float accel, float top, float chassis) PerfMults()
        {
            float t = PerfHp[0][PerfLevel(0)], sc = PerfHp[1][PerfLevel(1)];
            float boost = Mathf.Max(t, sc) + 0.4f * Mathf.Min(t, sc);
            float na = 0; for (int i = 2; i < PerfHp.Length; i++) na += PerfHp[i][PerfLevel(i)];
            float hp = 1 + boost + na + Save.carStage * 0.04f;
            float chassis = 1 + PerfLevel(7) * 0.035f + PerfLevel(9) * 0.015f + PerfLevel(11) * 0.03f;   // transmission, tires, lightweight
            // Power splits between pull (accel) and top speed; together they make the horsepower.
            return (hp, Mathf.Pow(hp, 0.65f) * chassis, Mathf.Pow(hp, 0.35f), chassis);
        }

        /// Puts the fitted parts and any engine swap onto a car with real figures.
        void Tune(Car.Model m)
        {
            var e = Pick(Engines, Look0.engine);
            float hp = m.Hp, tq = m.Torque;
            if (e.id != "") { hp = Mathf.Max(hp, e.hp); tq = Mathf.Max(tq, e.torque); }
            float boost = 0, bolt = Save.carStage * 0.04f;
            if (!m.Electric || e.id != "")
            {
                float t = PerfHp[0][PerfLevel(0)], sc = PerfHp[1][PerfLevel(1)];
                boost = Mathf.Max(t, sc) + 0.4f * Mathf.Min(t, sc);
                for (int i = 2; i < PerfHp.Length; i++) bolt += PerfHp[i][PerfLevel(i)];
            }
            else bolt += PerfHp[6][PerfLevel(6)];          // an electric car only has its software to turn up
            // A small engine can be doubled. One that already makes a thousand horsepower is close to what it can take.
            float room = 1.55f / (1 + hp / 900);
            m.PowerX = hp / m.Hp * (1 + (boost + bolt) * room);
            m.TorqueX = tq / Mathf.Max(m.Torque, 1) * (1 + (boost + bolt * 0.7f) * room);
            m.TireX = 1 + PerfLevel(9) * 0.06f;
            m.ShiftX = 1 + PerfLevel(7) * 0.015f;
            m.WeightX = 1 - PerfLevel(11) * 0.025f;
            m.Unlocked = Mathf.Max(PerfLevel(6), Save.carStage) / 3f;
        }

        /// Seconds from 0 to 60 mph, worked out with the same engine math the car drives with.
        static float ZeroToSixty(Car.Model m, float target = 26.8f)
        {
            if (m.Real) return m.Power.TimeTo(target);
            float v = 0, t = 0, dt = 0.02f;
            while (v < target && t < 30)
            {
                if (v >= m.TopSpeed - 0.05f) return 99;
                v += m.Accel * (1 - Mathf.Clamp01(v / m.TopSpeed) * 0.85f) * dt;
                v -= (0.6f + v * 0.04f) * dt;
                t += dt;
            }
            return t;
        }

        /// 0-60 for cars that get there; slower cars show 0-40 instead.
        static string Sixty(Car.Model m)
        {
            float s = ZeroToSixty(m);
            if (s < 30) return "0-60 " + s.ToString("0.0") + "s";
            float f = ZeroToSixty(m, 17.9f);
            return f < 30 ? "0-40 " + f.ToString("0.0") + "s" : "0-30 " + ZeroToSixty(m, 13.4f).ToString("0.0") + "s";
        }

        void EnsurePerf()
        {
            if (Save.carParts != null && Save.carParts.Length >= PerfParts.Length) return;
            var old = Save.carParts ?? new int[0];
            Save.carParts = new int[PerfParts.Length];
            Array.Copy(old, Save.carParts, Mathf.Min(old.Length, Save.carParts.Length));
        }

        void OpenPerf()
        {
            if (MyCar == null) return;
            EnsurePerf();
            var now = MySpec();
            string head = PowerLine(now) + "  ·  " + Sixty(now) + "  ·  top " + Mathf.RoundToInt(now.TopSpeed * 2.237f) + " mph  ·  grip " + now.Grip.ToString("0.00");
            var items = new List<(string, string, bool, Action)>();
            string far = CarAtBay ? null : "Drive your car here first";
            for (int i = 0; i < PerfParts.Length; i++)
            {
                int idx = i, l = PerfLevel(i);
                var p = PerfParts[i];
                string name = p.name + "  ·  " + PerfProduct(idx, l);
                if (l >= 3) { items.Add((name, "Maxed out", false, null)); continue; }
                int cost = Shop(p.cost[l]);
                string gain = AddsHp(idx) ? "+" + Mathf.RoundToInt(Horsepower(WithPart(idx)) - Horsepower(now)) + " hp" : p.grip > 0 ? "+" + Mathf.RoundToInt(p.grip * 100) + "% grip" : "+" + Mathf.RoundToInt(p.brake * 100) + "% braking";
                items.Add((name, far ?? PerfProduct(idx, l + 1) + " · $" + cost.ToString("N0") + " · " + gain, far == null && CanBuy(Save, cost), () => BuyPart(idx, cost)));
            }
            Tiles("Performance  ·  " + head, items, 4);
        }

        Car.Model WithPart(int i)
        {
            Save.carParts[i]++;
            var m = MySpec();
            Save.carParts[i]--;
            return m;
        }

        void BuyPart(int i, int cost)
        {
            EnsurePerf();
            if (Save.carParts[i] >= 3 || !CanBuy(Save, cost)) return;
            var before = MySpec();
            PayBusiness(cost, PerfParts[i].name);
            Save.carParts[i]++;
            MyCar.Spec = MySpec();
            ApplyEngineMods(MyCar);
            Burst(MyCar.transform.position + Vector3.up * 1.5f, Hud.Gold);
            Sfx("shop_wrench", 0.6f);
            var after = MyCar.Spec;
            Toast(PerfProduct(i, Save.carParts[i]) + " installed! " + Horsepower(before) + " → " + Horsepower(after) + " hp, " + Sixty(after) + ", top " + Mathf.RoundToInt(after.TopSpeed * 2.237f) + " mph.");
            OpenPerf();
        }

        // ---------- Screenshot tour ----------

        IEnumerator DriveShots(Func<string, float, IEnumerator> snap)
        {
            Hud.CloseModal();
            You.ResetAll();
            Save.day = 3; Save.minute = 14 * 60;
            Save.money = 60000;
            Save.carClaimed = true;
            if (MyCar == null) yield break;
            // The performance shop.
            if (InCar) ExitCar();
            SaveCar();
            UnblockCar();
            MyCar.transform.SetPositionAndRotation(BayAt, Quaternion.Euler(0, 180, 0));
            MyCar.Stop();
            You.Place(bayThing.Stand, 270);
            Save.carParts = new int[PerfParts.Length];
            Save.carParts[0] = 2; Save.carParts[4] = 1; Save.carParts[8] = 1;
            MyCar.Spec = MySpec();
            OpenPerf();
            yield return snap("215-performance-shop", 1.2f);
            Hud.CloseModal();

            // The new driving camera down Main Street.
            EnterCar();
            MyCar.transform.SetPositionAndRotation(new Vector3(-28, 0, -62 - Town.Lane), Quaternion.Euler(0, 90, 0));
            MyCar.Stop();
            Rig.Snap();
            Dash.ShotGas = 1; Dash.ShotSteer = 0;
            yield return snap("216-driving-view", 3.0f);

            // A drift on the highway.
            Dash.ShotGas = 0;
            MyCar.transform.SetPositionAndRotation(new Vector3(60, 0, 65.5f), Quaternion.Euler(0, 90, 0));
            MyCar.Stop();
            Rig.Snap();
            Dash.ShotGas = 1; Dash.ShotSteer = 0;
            yield return new WaitForSeconds(3.2f);
            Dash.ShotSteer = 0.9f; Dash.ShotDrift = true;
            yield return snap("217-drift", 1.1f);
            Dash.ShotDrift = false; Dash.ShotGas = -1; Dash.ShotSteer = 0;
            ExitCar();
        }
    }
}
