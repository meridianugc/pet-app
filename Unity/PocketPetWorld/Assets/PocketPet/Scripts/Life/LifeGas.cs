using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// Filling up: the hose comes off the nearest pump and into the car, and the pump counts gallons and dollars.
    public partial class Life
    {
        /// What a tank holds, for the numbers on the pump.
        const float TankGallons = 14;

        IEnumerator Fill(int cost)
        {
            filling = true;
            Sfx("ui_confirmation_002", 0.5f);
            var car = MyCar; float from = car.Fuel, gallons = (100 - from) / 100 * TankGallons; var stood = car.transform.position;
            var hose = Town.PumpBy(stood, out var pump, out var turn, out _) ? Town.FuelHose(pump, turn, car) : null;
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 2.6f)
            {
                float done = Mathf.SmoothStep(0, 1, t);
                if (car == null || car != MyCar || (car.transform.position - stood).sqrMagnitude > 0.6f) break;   // you drove off: it's paid for, so it counts
                car.Fuel = Mathf.Lerp(from, 100, done);
                Dash.SetAction((gallons * done).ToString("0.0") + " gal  ·  $" + (cost * done).ToString("0.00"), null);
                yield return null;
            }
            if (car != null) car.Fuel = 100;
            if (hose != null) Town.PutBack(hose);
            filling = false;
            Toast("Tank's full. That was $" + cost + ".");
            SaveCar();
        }

        /// A scratch ticket: mostly nothing, now and then a little, once in a blue moon a lot.
        public void Scratch()
        {
            float r = Random.value;
            if (r < 0.001f) Earn(1000, "Jackpot on a scratch ticket!");
            else if (r < 0.031f) Earn(50, "Lucky scratch ticket!");
            else if (r < 0.231f) Earn(10, "Scratch ticket winner");
            else Toast("No luck this time.");
        }
    }

    public partial class Town
    {
        /// The hose from a pump to the car's filler, with the nozzle in it.
        public GameObject FuelHose(Vector3 pump, Quaternion turn, Car car)
        {
            var t = car.transform; bool bike = car.Spec != null && car.Spec.Bike;
            // The filler is on the back fender, on the pump's side.
            float side = Vector3.Dot(pump - t.position, t.right) > 0 ? 1 : -1, wide = car.Width / 2;
            var cap = bike ? t.TransformPoint(V(0, 1.0f, 0.15f)) : t.TransformPoint(V(side * wide * 0.92f, 0.86f, -car.Length * 0.31f));
            var outward = bike ? Vector3.up : t.right * side;
            // Off the pump's nearest face.
            var face = turn * Vector3.right; if (Vector3.Dot(face, cap - pump) < 0) face = -face;
            var top = pump + face * 0.3f + Vector3.up * 1.62f; var grip = cap + outward * 0.2f + Vector3.up * 0.05f;
            var go = new GameObject("Fuel hose"); var k = new Kit { Chart = true };
            var rubber = Pt("#17181A", 0.3f); float far = (grip - top).magnitude; var a = top + face * 0.5f + Vector3.down * 0.5f; var b = grip + outward * 0.45f + Vector3.down * 0.75f; var last = top;
            for (int i = 1; i <= 26; i++)
            {
                float q = i / 26f, p = 1 - q; var at = p * p * p * top + 3 * p * p * q * a + 3 * p * q * q * b + q * q * q * grip;
                at.y = Mathf.Max(at.y - Mathf.Min(0.5f, far * 0.12f) * 4 * q * p * p, pump.y - 0.13f); if (i == 26) at = grip;
                k.Tube(rubber, last, at, 0.022f, 8, false); last = at;
            }
            k.Tube(Pt("#2F8F4E", 0.45f), grip, cap + outward * 0.09f + Vector3.up * 0.03f, 0.042f, 12); k.Tube(Pt("#1D2025", 0.5f), grip + Vector3.down * 0.07f, cap + outward * 0.1f + Vector3.down * 0.05f, 0.012f, 6); k.Tube(Nickel, cap + outward * 0.09f + Vector3.up * 0.03f, cap - outward * 0.03f, 0.017f, 10);
            k.Build(go.transform, "Hose", true, true);
            return go;
        }

        public void PutBack(GameObject go) => TakeIn(go);
    }
}
