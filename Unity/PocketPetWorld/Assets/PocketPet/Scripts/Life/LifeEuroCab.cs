using UnityEngine;

namespace PocketPet
{
    /// Driving the train. Walk to the door behind the nose and the driver lets you have the seat: push the stick up for
    /// power, pull it down to brake, mind the limit, and stop with your nose at the yellow board. All the way from one
    /// platform to another city's, through the dark and the country between.
    public partial class Life
    {
        class EuroCabin0 { public Transform Room, Lever, Board; public Transform[] Needles; public float S, V, Hand, Over, Mark, Fov, Near; public int Way, Car; public bool On, Easing; public Transform Follow; public CameraRig.View View; }

        EuroCabin0 euroCab;
        bool EuroDriving => euroCab != null;

        /// The car at the head of your train, and whether you're at the door to its cab.
        bool EuroAtCab(EuroRail line)
        {
            if (!EuroAboard || euroSeat >= 0 || euroCab != null || euroTrip != null && euroTrip.Skip) return false; int way = EuroWayNext(); int front = way < 0 != euroFlip[euroTrain] ? 0 : EuroRail.Cars - 1; return euroCar == front && euroLocal.z > 11.1f && Mathf.Abs(euroLocal.x) < 0.9f;
        }

        int EuroWayNext() { var d = euroDo[euroTrain]; return d.Way != 0 ? d.Way : d.Stop == 1 ? -1 : 1; }

        void EuroCabIn()
        {
            var c = euroCab = new EuroCabin0 { Way = EuroWayNext(), Car = euroCar, View = Rig.Mode, Follow = Rig.FollowTarget, Fov = Rig.Cam.fieldOfView, Near = Rig.Cam.nearClipPlane }; Town.Heron = IsHeron(euroTrain); Town.HeronStyle = HeronStyleOf(euroCar); c.Room = Town.EuroCab(euroCars[euroTrain, euroCar].T, out c.Needles, out c.Lever).transform; Town.Heron = false;
            You.ResetAll(); You.Mover = RailHold; euroLocal = new Vector3(0, EuroRail.FloorY, 12.3f); euroLast = You.transform.position = euroCars[euroTrain, euroCar].T.TransformPoint(euroLocal); /* ResetAll puts your feet at zero, and on a viaduct that's a fall off the train */ Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Rig.Cam.fieldOfView = 64; Rig.Cam.nearClipPlane = 0.12f; Sfx("cloth1", 0.4f);
            Hud.Say("Up is power, down is brake. Nose at the yellow board.", Hud.Gold, 4.5f);
        }

        void EuroCabOut()
        {
            var c = euroCab; if (c == null) return; euroCab = null; if (c.On && euroTrip == null && euroLine != null && EuroAboard) euroTime = euroLine.When(euroTrain, c.S, c.Way); if (c.Room != null) Destroy(c.Room.gameObject); if (c.Board != null) Destroy(c.Board.gameObject);
            Rig.Mode = c.View; Rig.FollowTarget = c.Follow != null ? c.Follow : You.transform; Rig.Cam.fieldOfView = c.Fov; Rig.Cam.nearClipPlane = c.Near; if (!EuroAboard) return; You.Mover = null; You.ResetAll(); euroLocal = new Vector3(0, EuroRail.FloorY, 11.9f); var t = euroCars[euroTrain, euroCar].T; euroLast = You.transform.position = t.TransformPoint(euroLocal); Rig.Yaw = t.eulerAngles.y + 180; Rig.Snap();
        }

        /// What the lever asks for, in meters a second every second.
        static float EuroPush(float hand) => hand > 0 ? hand * 2.5f : hand * 3.1f;

        /// Before the trains move: your hand on the lever, and where that puts yours.
        void EuroCabTick(EuroRail line, float dt)
        {
            var c = euroCab; if (c == null) return; if (!EuroAboard || InCar) { EuroCabOut(); return; }
            float want = Hud.Busy || Hud.Stick == null ? 0 : Mathf.Clamp(Hud.Stick.Value.y * 1.15f, -1, 1); if (Mathf.Abs(want) < 0.12f) want = 0; c.Hand = Mathf.MoveTowards(c.Hand, want, dt * 2.6f);
            if (euroTrip != null)
            {
                // Out in the country there's nothing to hit: faster or slower, as you like it.
                c.On = false; c.Way = 1; return;
            }
            if (!c.On)
            {
                var d = line.Train(euroTrain, euroTime); if (d.Stop >= 0 || d.Gone) return; c.On = true; c.Easing = false; c.S = d.S; c.V = d.V; c.Way = d.Way; c.Over = 0; int s = c.Way < 0 ? 0 : 1; bool stops = s < line.Count; c.Mark = stops ? line.Stops[s].Middle : float.NaN;
                if (c.Board != null) Destroy(c.Board.gameObject); c.Board = null;
                if (stops) { float nose = (EuroRail.Cars / 2f - 0.5f) * EuroRail.CarLength + 17.3f, at = c.Mark + c.Way * nose; var p = line.At(euroTrain, at); line.Mid(at, out var ahead); ahead *= c.Way; c.Board = Town.EuroStopBoard(euroRoot).transform; c.Board.SetPositionAndRotation(p + Vector3.Cross(Vector3.up, ahead).normalized * (euroTrain == 0 == c.Way > 0 ? -1.95f : 1.95f), Quaternion.LookRotation(Flat(ahead))); }
            }
            if (float.IsNaN(c.Mark) && c.Way > 0 && c.S > line.Length - 80) { EuroCabOut(); return; }
            float left = float.IsNaN(c.Mark) ? 9999 : (c.Mark - c.S) * c.Way;
            if (c.Easing) { c.V = 0; c.S = Mathf.MoveTowards(c.S, c.Mark, dt * 2); if (Mathf.Abs(c.S - c.Mark) < 0.01f) EuroCabArrive(line); return; }
            float limit = line.Limit(c.S), push = EuroPush(c.Hand) - 0.02f; if (c.V < 0.4f && c.Hand <= 0) push = Mathf.Min(push, -0.3f);
            // Over the limit for too long, and the train looks after itself.
            bool fast = c.V > limit + 3; c.Over = fast ? c.Over + dt : 0; if (c.Over > 2.5f) { push = -2.6f; if (c.Hand > 0) c.Hand = 0; }
            if (left < 2 && left > -40 && c.V > 0) push = Mathf.Min(push, left < -1 ? -5 : push); c.V = Mathf.Clamp(c.V + push * dt, 0, 64); c.S += c.V * c.Way * dt; left = float.IsNaN(c.Mark) ? 9999 : (c.Mark - c.S) * c.Way;
            if (left < -7) { c.S = c.Mark + c.Way * 7; c.V = 0; Sfx("impactMetal_heavy_001", 0.6f); Haptics.Hit(0.6f); EuroCabStopped(-7); } else if (c.V < 0.03f && left < 12) EuroCabStopped(left);
        }

        void EuroCabStopped(float left)
        {
            var c = euroCab; c.V = 0; c.Easing = true; int cm = Mathf.RoundToInt(Mathf.Abs(left) * 100); bool best = Save.railStop < 0 || cm < Save.railStop; if (best) Save.railStop = cm; int pay = cm <= 30 ? 800 : cm <= 100 ? 450 : cm <= 300 ? 200 : cm <= 700 ? 60 : 0;
            Hud.Say(cm <= 30 ? cm + " cm off. They felt nothing back there." : cm < 700 || left > 0 ? (cm < 100 ? cm + " cm" : (cm / 100f).ToString("0.0") + " m") + (left > 0 ? " short of the board" : " past the board") : "That was the buffer.", cm <= 100 ? Hud.Mint : cm <= 700 ? Hud.Gold : Hud.Coral, 4); if (pay > 0) Earn(pay, best && cm <= 300 ? "Your best stop yet" : "The driver's share"); if (!Shooting) Save.Write();
        }

        void EuroCabArrive(EuroRail line)
        {
            var c = euroCab; c.On = false; c.Easing = false; euroTime = line.When(euroTrain, c.Mark, c.Way) + 0.05f; if (line.Train(euroTrain, euroTime).Stop < 0) euroTime += 0.3f; AddMinutes(euroLeft); euroLeft = 0; EuroCabOut();
        }

        /// After they've moved: your eyes at the windscreen, and the dials.
        void EuroCabLook(EuroRail line)
        {
            var c = euroCab; if (c == null || c.Room == null) return; var t = euroCars[euroTrain, c.Car].T; var d = euroDo[euroTrain]; float v = d.V; var turn = t.rotation * Quaternion.Euler(5.5f - c.Hand * 0.6f, 0, 0); Rig.Cam.transform.SetPositionAndRotation(t.TransformPoint(Town.CabEye), turn);
            var tilt = Quaternion.Euler(32, 0, 0); c.Needles[0].localRotation = tilt * Quaternion.Euler(0, 0, 130 - Mathf.Clamp01(v / 71) * 260); float left = c.On && !float.IsNaN(c.Mark) ? Mathf.Abs(c.Mark - c.S) : 1000; c.Needles[1].localRotation = tilt * Quaternion.Euler(0, 0, 130 - Mathf.Clamp01(left / 1000) * 260); c.Lever.localRotation = Quaternion.Euler(c.Hand * 34, 0, 0);
        }

        /// What's on the strip at the top while you drive.
        string EuroCabText()
        {
            var c = euroCab; if (c == null || !c.On) return null; int kmh = Mathf.RoundToInt(c.V * 4.2f), lim = Mathf.RoundToInt(euroLine.Limit(c.S) * 4.2f / 10) * 10; float left = (c.Mark - c.S) * c.Way; return kmh + " km/h   ·   limit " + lim + (float.IsNaN(c.Mark) || left > 2000 ? "" : "   ·   board " + (left < 0 ? "behind you" : left < 20 ? left.ToString("0.0") + " m" : Mathf.RoundToInt(left / 5) * 5 + " m"));
        }
    }
}
