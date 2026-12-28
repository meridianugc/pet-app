using UnityEngine;

namespace PocketPet
{
    /// The tower's two lifts. Walk into the open cabin and it goes; at the other end you walk out. The cabin's floor is a
    /// roof deck that moves (Rooftops.cs), so you can stroll about and look out on the way up. CityParisTower.cs has the tower.
    public partial class Life
    {
        class TowerLift { public int Which; public Transform Cab; public Rooftops.Deck Floor; public float Y, Low, High, Glide = -1; public bool Riding, Up, Armed = true; public Vector3 From, To; public bool Out; }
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
                    var l = towerLifts[i] = new TowerLift { Which = i, Cab = go.transform, Low = i == 0 ? 0 : Paris.Deck2, High = i == 0 ? Paris.Deck2 : Paris.Deck3 }; l.Y = l.Low; l.Floor = Rooftops.Add(new Rect(-99999, -99999, 1, 1), -9000, 1); Place(l);
                }
            }
            float dt = Time.deltaTime; if (!InCar) foreach (var l in towerLifts) LiftTick(l, dt);
            MuseumTick(dt);
        }

        void Place(TowerLift l) { l.Cab.position = Paris.LiftAt(l.Which, l.Y); }

        void LiftTick(TowerLift l, float dt)
        {
            var me = You.transform.position; float half = l.Which == 0 ? 60 : 30;
            if (l.Glide >= 0)
            {
                // Walking in or out by yourself, straight through the door.
                l.Glide = Mathf.Min(1, l.Glide + dt * 1.9f / Mathf.Max(0.5f, Flat(l.To - l.From).magnitude)); var p = Vector3.Lerp(l.From, l.To, l.Glide); You.InAir = true; You.transform.position = upLast = p; You.Look.Play("walk", false, true); var d = Flat(l.To - l.From); if (d.sqrMagnitude > 0.01f) You.transform.rotation = Quaternion.Slerp(You.transform.rotation, Quaternion.LookRotation(d), dt * 8);
                if (l.Glide < 1) return; l.Glide = -1; You.InAir = false; You.Look.Play("idle");
                if (!l.Out) { l.Riding = true; l.Up = l.Y < (l.Low + l.High) / 2; Rooftops.On = l.Floor; Rooftops.Aloft = true; Floor(l); Sfx("car_door_c", 0.35f); }
                else { bool up = l.Y > (l.Low + l.High) / 2; Rooftops.On = up ? l.Which == 0 ? Paris.Platforms[1] : Paris.Platforms[2] : l.Which == 0 ? null : Paris.Platforms[1]; Rooftops.Aloft = Rooftops.On != null; var at = l.To; at.y = Rooftops.On?.Y ?? 0; You.transform.position = upLast = at; l.Floor.Area = new Rect(-99999, -99999, 1, 1); l.Armed = false; if (up && l.Which == 1 && Save.First("towertop")) { Save[Need.Fun] += 35; Toast("The top of the tower. The whole city's at your feet."); } }
                return;
            }
            if (l.Riding)
            {
                // Something took you off it (a flight home, the hospital).
                if (Rooftops.On != l.Floor) { l.Riding = false; AirSounds.Ride("lift", 0); return; }
                float goal = l.Up ? l.High : l.Low, left = Mathf.Abs(goal - l.Y), gone = Mathf.Abs(l.Y - (l.Up ? l.Low : l.High)), v = Mathf.Max(0.35f, Mathf.Min(LiftSpeed, Mathf.Sqrt(2 * 2.4f * Mathf.Max(0.02f, Mathf.Min(left, gone + 0.05f)))));
                var was = Paris.LiftAt(l.Which, l.Y); l.Y = Mathf.MoveTowards(l.Y, goal, v * dt); var now = Paris.LiftAt(l.Which, l.Y); Place(l); Floor(l); AirSounds.Ride("lift", v / LiftSpeed); var to = me + now - was; to.y = l.Floor.Y; You.transform.position = upLast = to;
                if (Mathf.Abs(l.Y - goal) > 0.001f) return;
                l.Riding = false; AirSounds.Ride("lift", 0); Sfx("car_door_b", 0.3f); Go(l, You.transform.position, Paris.LiftOut(l.Which, l.Up), true); return;
            }
            // Waiting. It comes to the end you're at, while you're still a way off.
            if (Flat(me - l.Cab.position).sqrMagnitude > half * half) return;
            bool high = me.y > (l.Low + l.High) / 2; float want = high ? l.High : l.Low; if (l.Which == 1 && me.y < l.Low - 5) return;
            var gate = Paris.LiftOut(l.Which, high); float far = Flat(me - gate).magnitude; if (Mathf.Abs(me.y - gate.y) > 2) return;
            if (!l.Armed) { if (far > 2.2f) l.Armed = true; return; }
            if (Mathf.Abs(l.Y - want) > 0.001f) { l.Y = Mathf.MoveTowards(l.Y, want, LiftSpeed * 1.6f * dt); Place(l); return; }
            if (far > 1.5f || !You.Moving || You.OnPath || You.Current != null || OnLadder || Leaping || Vector3.Dot(You.Heading.normalized, Flat(l.Cab.position - me).normalized) < 0.5f) return;
            if (Speed == 0) SetSpeed(1); gunOut = false; Go(l, me, Paris.LiftAt(l.Which, l.Y), false);
        }

        static void Go(TowerLift l, Vector3 from, Vector3 to, bool outOf) { l.Glide = 0; l.Out = outOf; from.y = to.y; l.From = from; l.To = to; }

        static void Floor(TowerLift l) { var c = l.Cab.position; l.Floor.Y = l.Y + 0.02f; l.Floor.Area = new Rect(c.x - 0.95f, c.z - 0.95f, 1.9f, 1.9f); }
    }
}
