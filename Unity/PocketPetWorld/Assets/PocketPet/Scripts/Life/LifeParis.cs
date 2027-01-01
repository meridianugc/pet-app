using UnityEngine;

namespace PocketPet
{
    /// The tower's two lifts. Walk into the open cabin and it goes; at the other end you walk out. The cabin's floor is a
    /// roof deck that moves (Rooftops.cs), so you can stroll about and look out on the way up. CityParisTower.cs has the tower.
    public partial class Life
    {
        class TowerLift { public bool Rack; public System.Func<float, Quaternion> Turn; public float Mid => Rack ? (At(Low).y + At(High).y) / 2 : (Low + High) / 2; public int Which; public Transform Cab; public Rooftops.Deck Floor; public float Y, Low, High, Glide = -1; public bool Riding, Up, Armed = true; public Vector3 From, To; public bool Out; public System.Func<float, Vector3> At; public System.Func<bool, Vector3> Gate; public Rooftops.Deck LowOn, HighOn; public float Pace = LiftSpeed; }
        TowerLift[] towerLifts;
        const float LiftSpeed = 9;      // meters a second at full speed

        void ParisTick()
        {
            var land = Abroad.Here; if (land == null || land.Id != "paris" || !land.Built || land.Root == null) { if (towerLifts != null) { foreach (var l in towerLifts) Rooftops.Decks.Remove(l.Floor); towerLifts = null; } MuseumLeave(); return; }
            if (towerLifts == null || towerLifts[0].Cab == null)
            {
                if (towerLifts != null) foreach (var l in towerLifts) Rooftops.Decks.Remove(l.Floor);
                towerLifts = new TowerLift[2]; for (int i = 0; i < 2; i++)
                {
                    var go = new GameObject(i == 0 ? "Tower lift" : "Summit lift"); go.transform.SetParent(land.Root, false); Paris.Cabin(go.transform, i == 0 ? 90 : 0);
                    var l = towerLifts[i] = new TowerLift { Which = i, Cab = go.transform, Low = i == 0 ? 0 : Paris.Deck2, High = i == 0 ? Paris.Deck2 : Paris.Deck3 }; int which = i; l.At = y => Paris.LiftAt(which, y); l.Gate = up => Paris.LiftOut(which, up); l.LowOn = i == 0 ? null : Paris.Platforms[1]; l.HighOn = Paris.Platforms[i + 1]; l.Y = l.Low; l.Floor = Rooftops.Add(new Rect(-99999, -99999, 1, 1), -9000, 1); Place(l);
                }
            }
            float dt = Time.deltaTime; if (!InCar) foreach (var l in towerLifts) LiftTick(l, dt);
            MuseumTick(dt);
            TowerNight(land.Root);
        }

        // Every other city's lifts, straight up (EuroCityShapes.cs).
        TowerLift[] cityLifts; string cityLiftsOf; GameObject cityLiftsIn;
        void CityLiftTick()
        {
            var land = Abroad.Here; var city = land == null || !land.Built || land.Root == null ? null : EuroCity.Of(land.Id);
            if (cityLifts != null && (city == null || cityLiftsOf != land.Id || cityLiftsIn == null)) { foreach (var l in cityLifts) Rooftops.Decks.Remove(l.Floor); cityLifts = null; }
            if (city == null || city.Lifts.Count == 0 && city.Slopes.Count == 0) return;
            if (cityLifts == null)
            {
                cityLiftsOf = land.Id; cityLiftsIn = new GameObject("Lifts"); cityLiftsIn.transform.SetParent(land.Root, false); cityLifts = new TowerLift[city.Lifts.Count + city.Slopes.Count];
                for (int i = 0; i < city.Slopes.Count; i++) { var r = city.Slopes[i]; var go = new GameObject("Funicular"); go.transform.SetParent(cityLiftsIn.transform, false); Salzburg.FuniCar(go.transform); var l = cityLifts[city.Lifts.Count + i] = new TowerLift { Which = 6, Rack = true, Cab = go.transform, Low = r.Low, High = r.High, Y = r.Low, At = r.At, Turn = r.Turn, Gate = r.Gate, Pace = r.Pace }; l.Floor = Rooftops.Add(new Rect(-99999, -99999, 1, 1), -9000, 1); Place(l); }
                for (int i = 0; i < city.Lifts.Count; i++)
                {
                    var w = city.Lifts[i]; var go = new GameObject("Lift"); go.transform.SetParent(cityLiftsIn.transform, false); Paris.Cabin(go.transform, w.Yaw);
                    var l = cityLifts[i] = new TowerLift { Cab = go.transform, Rack = w.Foot > 0.1f, High = w.High, Pace = w.Pace, HighOn = w.Deck, At = y => w.At + Vector3.up * y, Gate = up => up ? w.Top : w.Low }; l.Floor = Rooftops.Add(new Rect(-99999, -99999, 1, 1), -9000, 1); Place(l);
                }
            }
            if (!InCar) foreach (var l in cityLifts) LiftTick(l, Time.deltaTime);
        }

        void Place(TowerLift l) { l.Cab.position = l.At(l.Y); if (l.Turn != null) l.Cab.rotation = l.Turn(l.Y); }

        void LiftTick(TowerLift l, float dt)
        {
            var me = You.transform.position; float half = l.Low < 1 ? 60 : 30; if (l.Rack && !Rooftops.Aloft && !l.Riding && l.Glide < 0 && Mathf.Abs(me.y) < 0.05f) me.y = SandFeet.Feet;      // on a hill or down a cliff your own height stays 0
            if (l.Glide >= 0)
            {
                // Walking in or out by yourself, straight through the door.
                l.Glide = Mathf.Min(1, l.Glide + dt * 1.9f / Mathf.Max(0.5f, Flat(l.To - l.From).magnitude)); var p = Vector3.Lerp(l.From, l.To, l.Glide); You.InAir = true; You.transform.position = upLast = p; You.Look.Play("walk", false, true); var d = Flat(l.To - l.From); if (d.sqrMagnitude > 0.01f) You.transform.rotation = Quaternion.Slerp(You.transform.rotation, Quaternion.LookRotation(d), dt * 8);
                if (l.Glide < 1) return; l.Glide = -1; You.InAir = false; You.Look.Play("idle");
                if (!l.Out) { l.Riding = true; l.Up = l.Y < (l.Low + l.High) / 2; Rooftops.On = l.Floor; Rooftops.Aloft = true; Floor(l); Sfx("car_door_c", 0.35f); }
                else { bool up = l.Y > (l.Low + l.High) / 2; Rooftops.On = up ? l.HighOn : l.LowOn; Rooftops.Aloft = Rooftops.On != null; var at = l.To; at.y = Rooftops.On?.Y ?? (l.Rack ? Abroad.H(at.x, at.z) : 0); if (l.Rack && Rooftops.On == null) { Abroad.Feet = at.y; at.y = 0; } You.transform.position = upLast = at; l.Floor.Area = new Rect(-99999, -99999, 1, 1); l.Armed = false; if (up && l.Which == 1 && Save.First("towertop")) { Save[Need.Fun] += 35; Toast("The top of the tower. The whole city's at your feet."); } }
                return;
            }
            if (l.Riding)
            {
                // Something took you off it (a flight home, the hospital).
                if (Rooftops.On != l.Floor) { l.Riding = false; AirSounds.Ride("lift", 0); return; }
                float goal = l.Up ? l.High : l.Low, left = Mathf.Abs(goal - l.Y), gone = Mathf.Abs(l.Y - (l.Up ? l.Low : l.High)), v = Mathf.Max(0.35f, Mathf.Min(l.Pace, Mathf.Sqrt(2 * 2.4f * Mathf.Max(0.02f, Mathf.Min(left, gone + 0.05f)))));
                var was = l.At(l.Y); l.Y = Mathf.MoveTowards(l.Y, goal, v * dt); var now = l.At(l.Y); Place(l); Floor(l); AirSounds.Ride("lift", v / l.Pace); var stood = Flat(me - was); if (stood.sqrMagnitude > 16) stood = Vector3.zero; var to = now + stood; to.y = l.Floor.Y; You.transform.position = upLast = to;
                if (Mathf.Abs(l.Y - goal) > 0.001f) return;
                l.Riding = false; AirSounds.Ride("lift", 0); Sfx("car_door_b", 0.3f); Go(l, You.transform.position, l.Gate(l.Up), true); return;
            }
            // Waiting. It comes to the end you're at, while you're still a way off.
            if (Flat(me - l.Gate(me.y > l.Mid)).sqrMagnitude > half * half) return;
            bool high = me.y > l.Mid; float want = high ? l.High : l.Low; if (!l.Rack && l.Low > 1 && me.y < l.Low - 5) return;
            var gate = l.Gate(high); float far = Flat(me - gate).magnitude; if (Mathf.Abs(me.y - gate.y) > 2) return;
            if (!l.Armed) { if (far > 2.2f) l.Armed = true; return; }
            if (l.Rack && Mathf.Abs(l.Y - want) > 130) l.Y = want + (high ? -130 : 130); if (Mathf.Abs(l.Y - want) > 0.001f) { l.Y = Mathf.MoveTowards(l.Y, want, l.Pace * 1.6f * dt); Place(l); return; }
            if (far > 1.5f || !You.Moving || You.OnPath || You.Current != null || OnLadder || Leaping || Vector3.Dot(You.Heading.normalized, Flat(l.Cab.position - me).normalized) < 0.5f) return;
            if (Speed == 0) SetSpeed(1); gunOut = false; Go(l, me, l.At(l.Y), false);
        }

        static void Go(TowerLift l, Vector3 from, Vector3 to, bool outOf) { l.Glide = 0; l.Out = outOf; if (!l.Rack) from.y = to.y; l.From = from; l.To = to; }

        static void Floor(TowerLift l) { var c = l.Cab.position; l.Floor.Y = (l.Rack ? c.y : l.Y) + 0.02f; l.Floor.Area = new Rect(c.x - 0.95f, c.z - 0.95f, 1.9f, 1.9f); }
    }
}
