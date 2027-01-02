using System;
using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// Zermatt: the rack railway up to the Gornergrat (it works like the lifts in LifeParis.cs, along a track), the two gates
    /// at the top where you walk through and ski, and the electric boxes that are the only cars in the village.
    public partial class Life
    {
        TowerLift rackCar; bool rackArmed;

        static Mtn.Run AlpsRunOf(int n) => n < 2 ? Chamonix.Runs[n] : Zermatt.Runs[n - 2];

        void ZermattTick()
        {
            var land = Abroad.Here; if (land == null || land.Id != "zermatt" || !land.Built || land.Root == null) { if (rackCar != null) { Rooftops.Decks.Remove(rackCar.Floor); rackCar = null; } return; }
            if (rackCar == null || rackCar.Cab == null)
            {
                if (rackCar != null) Rooftops.Decks.Remove(rackCar.Floor); var go = new GameObject("Rack railway"); go.transform.SetParent(land.Root, false); Zermatt.Car(go.transform);
                rackCar = new TowerLift { Which = 5, Rack = true, Cab = go.transform, Low = Zermatt.CarLow, High = Zermatt.CarHigh, Y = Zermatt.CarLow, At = Zermatt.CarAt, Turn = Zermatt.CarTurn, Gate = Zermatt.CarGate, Pace = 15 }; rackCar.Floor = Rooftops.Add(new Rect(-99999, -99999, 1, 1), -9000, 1); Place(rackCar);
            }
            float dt = Time.deltaTime; if (ski != null) { if (ski.index >= AlpsRun) SkiTick(dt); return; } if (InCar || palmBusy) return; LiftTick(rackCar, dt);
            var me = You.transform.position; if (rackCar.Glide >= 0 || rackCar.Riding || me.y < Zermatt.Top - 3) { rackArmed = false; return; }
            float near = 99; int at = 0; for (int i = 0; i < 2; i++) { float d = Flat(me - Zermatt.Gates[i]).magnitude; if (d < near) { near = d; at = i; } } if (near > 2.6f) { rackArmed = true; return; } if (!rackArmed || near > 1.1f || !You.Moving || Speed == 0) return; rackArmed = false; AlpsSki(2 + at);
        }

        static Car.Model ElectricTaxi(int n) => new Car.Model { Brand = "Taugwalder", Name = "E-Mobil", Kit = "built", Price = 72000, TopSpeed = 7, Accel = 1.8f, Grip = 0.9f, Paint = "#F2F0EA", Width = 1.44f, Build = c => LondonRides.ETaxi(c, n) };

        /// For the "eurozermatt" tour: the places, the ride both ways, and both runs skied.
        IEnumerator ZermattShots(Func<string, Vector3, Vector3, float, float, IEnumerator> look, Action<string, bool> test, Func<float, float, float, Vector3> at, Func<string, float, IEnumerator> snap)
        {
            const float T = Zermatt.Top; yield return look("kirchbruecke", at(24, 1.7f, -86), at(-150, 60, -500), 70, 9); yield return look("hinterdorf", at(48, 1.7f, -68), at(110, 3, -66), 78, 14); yield return look("rack-station", at(240, 1.7f, 72), at(168, 2, 60), 74, 11); yield return look("rack-bridge", at(376, 6, -190), at(450, 40, -214), 74, 11); yield return look("gornergrat", at(540, 3, -900), at(600, 10, -940), 78, 12); yield return look("gornergrat-horn", at(560, 1.7f, -910), at(-640, 420, -1720), 60, 9); yield return look("igloos-night", at(298, 1.7f, -546), at(298, 2, -590), 78, 21); yield return look("village-night", at(-60, 60, 300), at(-40, 10, -100), 66, 20.5f);
            Hud.Root.gameObject.SetActive(true); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Cam.fieldOfView = 60; Save.minute = 11 * 60; SetSpeed(1); You.ResetAll(); Rooftops.On = null; var gate = Zermatt.CarGate(false); You.Place(gate, 180); upLast = gate; Abroad.Stream(gate, true); yield return null; yield return null; test("the rack railway is there", rackCar != null); if (rackCar == null) yield break;
            for (int up = 1; up >= 0; up--)
            {
                float t = 0, off = 0; bool rode = false, half = false; rackCar.Armed = true; Go(rackCar, You.transform.position, rackCar.At(rackCar.Y), false); while (t < 200) { t += Time.deltaTime; rode |= rackCar.Riding; if (rackCar.Riding) off = Mathf.Max(off, Flat(You.transform.position - rackCar.Cab.position).magnitude); if (rode && !half && up == 1 && rackCar.Y > Zermatt.RackLen * 0.45f) { half = true; yield return snap("2070-in-the-car", 0.1f); } if (rode && !rackCar.Riding && rackCar.Glide < 0) break; yield return null; }
                var p = You.transform.position; if (Rooftops.On == null && Mathf.Abs(p.y) < 0.05f) p.y = Abroad.Feet; test($"rack railway {(up == 1 ? "up" : "down")} to {p.y:0} m in {t:0} s, never more than {off:0.0} m from the middle", rode && off < 1.6f && Mathf.Abs(p.y - (up == 1 ? T : 0)) < 0.4f && Town.Walkable(p)); if (up == 1) yield return snap("2071-top", 1);
            }
            Save.skiGearDay = Save.day; for (int i = 0; i < 2; i++)
            {
                var run = Zermatt.Runs[i]; AlpsSki(2 + i); yield return null; test(run.Name + ": off you go", ski != null); if (ski == null) continue; var k = ski; float t = 0, dip = 0; bool a = false; while (ski != null && t < 200) { t += Time.deltaTime; if (!a && k.s > run.Total * 0.3f) { a = true; yield return snap(2072 + i + "-ski", 0.05f); } dip = Mathf.Max(dip, Mathf.Abs(You.transform.position.y - Abroad.H(You.transform.position.x, You.transform.position.z))); yield return null; }
                yield return null; var p = You.transform.position; test($"{run.Name}, {run.Total:0} m and {run.Prof[0] - run.Prof[run.Prof.Length - 1]:0} m down in {t:0} s, gates {k.gatesHit}/{k.gatesTotal}, never more than {dip:0.0} m off the snow", ski == null && !palmBusy && Town.Walkable(p) && dip < 6);
            }
            Save.minute = 13 * 60; You.ResetAll();
        }
    }

    public static partial class LondonRides
    {
        /// The electric box itself: flat sheets, a windscreen, a bench in the back, a rack for skis.
        public static void EBox(Kit k, Vector3 at, Quaternion q, string hex, bool wheels = true)
        {
            var paint = M(hex, 0.45f); var glass = M("#24323C", 0.95f); var black = M("#1B1C20", 0.25f); var steel = M("#A9AFB5", 0.7f); var lamp = Shapes.Glow(Shapes.Hex("#FFF6DE")); void B(Material m, float x0, float x1, float y0, float y1, float z0, float z1) => k.Box(m, at + q * new Vector3((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), new Vector3(x1 - x0, y1 - y0, z1 - z0), q, Vector2.one, true, true);
            B(black, -0.66f, 0.66f, 0.22f, 0.4f, -1.8f, 1.8f); B(paint, -0.7f, 0.7f, 0.4f, 1.05f, -1.85f, 1.85f); B(paint, -0.7f, 0.7f, 1.78f, 1.96f, -1.86f, 1.78f); B(glass, -0.67f, 0.67f, 1.05f, 1.78f, -1.8f, 1.72f); foreach (int e in new[] { -1, 1 }) { foreach (float z in new[] { -1.8f, -0.62f, 0.52f, 1.68f }) B(paint, e < 0 ? -0.705f : 0.63f, e < 0 ? -0.63f : 0.705f, 1.05f, 1.78f, z - 0.05f, z + 0.05f); B(lamp, e * 0.5f - 0.1f, e * 0.5f + 0.1f, 0.68f, 0.84f, 1.85f, 1.88f); B(M("#B8141E", 0.7f), e * 0.58f - 0.06f, e * 0.58f + 0.06f, 0.6f, 0.86f, -1.88f, -1.85f); B(black, e * 0.71f - 0.012f, e * 0.71f + 0.012f, 0.5f, 1.74f, -0.03f, -0.01f); B(steel, e * 0.73f - 0.02f, e * 0.73f + 0.02f, 0.96f, 1, 0.08f, 0.24f); B(steel, e * 0.5f - 0.02f, e * 0.5f + 0.02f, 1.96f, 2.1f, -1.5f, 1.2f); if (wheels) foreach (float z in new[] { -1.15f, 1.15f }) k.Tube(black, at + q * new Vector3(e * 0.54f, 0.27f, z), at + q * new Vector3(e * 0.71f, 0.27f, z), 0.27f, 14); }
            B(black, -0.6f, 0.6f, 0.44f, 0.56f, 1.85f, 1.92f); for (int i = 0; i < 4; i++) B(M(new[] { "#E2463F", "#2D6CDF", "#F2C230", "#3E9E5C" }[i], 0.6f), -0.4f + i * 0.24f, -0.31f + i * 0.24f, 2.1f, 2.13f, -0.9f, 0.85f);
        }
        public static void ETaxi(Car c, int n) { string hex = new[] { "#F2F0EA", "#2F5A3E", "#B5242B" }[n % 3]; c.Length = 3.8f; c.Width = 1.44f; Put(c, "ebox" + n % 3, k => EBox(k, Vector3.zero, Quaternion.identity, hex, false)); Wheels(c, 0.62f, 0.27f, 0.16f, "#A9AFB5", 1.15f, -1.15f); }
    }
}
