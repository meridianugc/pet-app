using System;
using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// The vault elevator as one continuous ride: the car rises off the vault floor up a lit
    /// shaft, two steel flaps in the front lawn swing open above it, and it comes up out of the
    /// ground and drives off to the street. Going down is the same in reverse. No fades.
    ///
    /// The vault lives far from the house, so the ride runs in two identical shafts: one over
    /// the vault's elevator plate and one under the lawn hatch. Halfway up, with the camera
    /// looking down inside the shaft, the car hops from one to the other at the same height
    /// relative to the walls, so you never see the join.
    public partial class Life
    {
        const float RideSwap = 8f;      // metres up the vault shaft where the car hops across
        const float RideTotal = 18f;    // vault floor to the lawn
        const float RideCamDist = 7f, RideCamPitch = 80f;

        Transform hatchLeft, hatchRight, hatchPlate;
        GameObject vaultShaft, homeShaftLights;
        Light[] hatchBeacons;
        float hatchOpen;
        bool rideBeacons;

        void SetUpLiftRide()
        {
            var steel = Shapes.Mat(Shapes.Hex("#8D949F"), 0.85f);
            var plateMat = Shapes.Mat(Shapes.Hex("#6E747E"), 0.8f);
            var yellow = Shapes.Mat(Shapes.Hex("#F2C14E"), 0.4f);
            var dark = Shapes.Mat(Shapes.Hex("#15171C"), 0.2f);
            var H = Home.LiftAt;

            // ----- The hatch in the lawn -----
            var root = new GameObject("Car lift hatch").transform;
            root.SetParent(transform, true);
            // Hazard frame around the opening.
            Shapes.Box(root, new Vector3(H.x, 0.03f, H.z - 2.86f), new Vector3(3.5f, 0.06f, 0.22f), yellow, "Frame");
            Shapes.Box(root, new Vector3(H.x, 0.03f, H.z + 2.86f), new Vector3(3.5f, 0.06f, 0.22f), yellow, "Frame");
            Shapes.Box(root, new Vector3(H.x - 1.66f, 0.03f, H.z), new Vector3(0.22f, 0.06f, 5.9f), yellow, "Frame");
            Shapes.Box(root, new Vector3(H.x + 1.66f, 0.03f, H.z), new Vector3(0.22f, 0.06f, 5.9f), yellow, "Frame");
            for (int i = 0; i < 8; i++)
            {
                Shapes.Box(root, new Vector3(H.x - 1.4f + i * 0.4f, 0.062f, H.z - 2.86f), new Vector3(0.14f, 0.012f, 0.23f), dark, "Chevron");
                Shapes.Box(root, new Vector3(H.x - 1.4f + i * 0.4f, 0.062f, H.z + 2.86f), new Vector3(0.14f, 0.012f, 0.23f), dark, "Chevron");
            }
            // Two flaps hinged on the long sides, like bomb-bay doors that open upward.
            hatchLeft = Flap(root, H + new Vector3(-1.55f, 0.06f, 0), 1, steel, yellow);
            hatchRight = Flap(root, H + new Vector3(1.55f, 0.06f, 0), -1, steel, yellow);
            // Amber beacons on short posts at two corners.
            hatchBeacons = new Light[2];
            int b = 0;
            foreach (var c in new[] { new Vector3(-1.85f, 0, -3.05f), new Vector3(1.85f, 0, 3.05f) })
            {
                Shapes.Cylinder(root, H + c + new Vector3(0, 0.35f, 0), new Vector3(0.07f, 0.35f, 0.07f), steel, "Beacon post");
                var ball = Shapes.Ball(root, H + c + new Vector3(0, 0.78f, 0), 0.16f, Shapes.Glow(Shapes.Hex("#FFB020")), "Beacon");
                ball.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var l = new GameObject("Beacon light").AddComponent<Light>();
                l.transform.SetParent(root, false);
                l.transform.position = H + c + new Vector3(0, 1.0f, 0);
                l.type = LightType.Point; l.range = 5; l.intensity = 0; l.color = Shapes.Hex("#FFB020"); l.shadows = LightShadows.None;
                hatchBeacons[b++] = l;
            }
            // The plate the car rides on, waiting just under the flaps.
            hatchPlate = new GameObject("Hatch plate").transform;
            hatchPlate.SetParent(root, false);
            hatchPlate.position = new Vector3(H.x, -0.15f, H.z);
            LiftPlate(hatchPlate, steel, plateMat, yellow);

            // ----- The shaft under the lawn: y -18 .. 0 -----
            var shaft = new GameObject("Lift shaft").transform;
            shaft.SetParent(root, false);
            ShaftWalls(shaft, H, -18.4f, -0.03f, -18f);
            Shapes.Box(shaft, new Vector3(H.x, -18.3f, H.z), new Vector3(3.4f, 0.2f, 5.8f), Shapes.Mat(Shapes.Hex("#1C1F26"), 0.3f), "Pit");
            homeShaftLights = new GameObject("Shaft lights");
            homeShaftLights.transform.SetParent(shaft, false);
            foreach (var y in new[] { -14f, -8f, -2f }) ShaftLight(homeShaftLights.transform, H + new Vector3(0, y, 0));
            homeShaftLights.SetActive(false);

            // ----- The same shaft over the vault's elevator plate: y 3.2 .. 30 -----
            var vs = Vault.VaultSpot;
            vaultShaft = new GameObject("Vault lift shaft");
            vaultShaft.transform.SetParent(Vault.transform, true); vaultShaftHome = vaultShaft.transform.position;
            ShaftWalls(vaultShaft.transform, vs, 3.2f, 30f, 4f);
            foreach (var y in new[] { 4f, 10f, 16f, 22f }) ShaftLight(vaultShaft.transform, vs + new Vector3(0, y, 0));
            vaultShaft.SetActive(false);
        }

        Transform Flap(Transform root, Vector3 hinge, int side, Material steel, Material yellow)
        {
            var pivot = new GameObject(side > 0 ? "Flap left" : "Flap right").transform;
            pivot.SetParent(root, false);
            pivot.position = hinge;
            float cx = side * 0.775f;
            Shapes.Box(pivot, new Vector3(cx, 0, 0), new Vector3(1.53f, 0.08f, 5.5f), steel, "Flap");
            for (int i = 0; i < 9; i++) Shapes.Box(pivot, new Vector3(cx, 0.045f, -2.4f + i * 0.6f), new Vector3(1.3f, 0.012f, 0.06f), Shapes.Mat(Shapes.Hex("#767C86"), 0.8f), "Tread");
            Shapes.Box(pivot, new Vector3(side * 1.45f, 0.046f, 0), new Vector3(0.1f, 0.014f, 5.4f), yellow, "Edge");
            Shapes.Box(pivot, new Vector3(side * 0.08f, 0.05f, 0), new Vector3(0.12f, 0.1f, 5.5f), Shapes.Mat(Shapes.Hex("#4A4F58"), 0.7f), "Hinge");
            return pivot;
        }

        void LiftPlate(Transform plate, Material steel, Material tread, Material yellow)
        {
            Shapes.Box(plate, new Vector3(0, -0.02f, 0), new Vector3(2.9f, 0.1f, 5.3f), steel, "Plate");
            for (int i = -6; i <= 6; i++) Shapes.Box(plate, new Vector3(0, 0.034f, i * 0.4f), new Vector3(2.7f, 0.006f, 0.05f), tread, "Tread");
            foreach (var x in new[] { -0.8f, 0.8f }) Shapes.Box(plate, new Vector3(x, 0.06f, 2.2f), new Vector3(0.5f, 0.08f, 0.14f), yellow, "Wheel stop");
        }

        /// Four concrete walls round a 3.1 x 5.5 shaft, with a glowing band every 2 m
        /// (so the climb reads as motion) and a steel guide rail in each corner.
        void ShaftWalls(Transform parent, Vector3 c, float y0, float y1, float firstBand)
        {
            var concrete = Look.Concrete(1.2f);
            var steel = Shapes.Mat(Shapes.Hex("#8D949F"), 0.85f);
            var band = Shapes.Glow(Shapes.Hex("#5CE1E6"));
            var hazard = Shapes.Mat(Shapes.Hex("#F2C14E"), 0.4f);
            float h = y1 - y0, ym = (y0 + y1) / 2;
            Shapes.Box(parent, c + new Vector3(-1.75f, ym, 0), new Vector3(0.4f, h, 6.0f), concrete, "Shaft wall");
            Shapes.Box(parent, c + new Vector3(1.75f, ym, 0), new Vector3(0.4f, h, 6.0f), concrete, "Shaft wall");
            Shapes.Box(parent, c + new Vector3(0, ym, -2.95f), new Vector3(3.9f, h, 0.4f), concrete, "Shaft wall");
            Shapes.Box(parent, c + new Vector3(0, ym, 2.95f), new Vector3(3.9f, h, 0.4f), concrete, "Shaft wall");
            for (float y = firstBand; y < y1 - 0.2f; y += 2f)
            {
                bool marker = Mathf.RoundToInt(y) % 6 == 0;
                var m = marker ? hazard : band;
                Shapes.Box(parent, c + new Vector3(-1.54f, y, 0), new Vector3(0.03f, marker ? 0.16f : 0.06f, 5.4f), m, "Band");
                Shapes.Box(parent, c + new Vector3(1.54f, y, 0), new Vector3(0.03f, marker ? 0.16f : 0.06f, 5.4f), m, "Band");
                Shapes.Box(parent, c + new Vector3(0, y, -2.74f), new Vector3(3.0f, marker ? 0.16f : 0.06f, 0.03f), m, "Band");
                Shapes.Box(parent, c + new Vector3(0, y, 2.74f), new Vector3(3.0f, marker ? 0.16f : 0.06f, 0.03f), m, "Band");
            }
            foreach (var x in new[] { -1.45f, 1.45f })
                foreach (var z in new[] { -2.65f, 2.65f })
                    Shapes.Box(parent, c + new Vector3(x, ym, z), new Vector3(0.14f, h, 0.14f), steel, "Guide rail");
        }

        void ShaftLight(Transform parent, Vector3 at)
        {
            var l = new GameObject("Shaft light").AddComponent<Light>();
            l.transform.SetParent(parent, false);
            l.transform.position = at;
            l.type = LightType.Point; l.range = 8; l.intensity = 1.3f; l.color = Shapes.Hex("#EAF4FF"); l.shadows = LightShadows.None;
        }

        /// Flaps, beacons: every frame.
        void HatchTick()
        {
            if (hatchBeacons == null) return;
            float k = rideBeacons && rideRig == null ? (Mathf.Repeat(Time.time * 2f, 1f) < 0.5f ? 1.8f : 0.15f) : 0;
            foreach (var l in hatchBeacons) l.intensity = k;
            // A ride that stopped moving (its coroutine was cut off) never leaves you stuck.
            if (inRide && Time.unscaledTime - rideBeat > 3f)
            {
                inRide = false;
                Debug.LogWarning("Lift ride stalled; recovering");
                RecoverRide(rideUp);
            }
        }

        void SetHatch(float open)
        {
            hatchOpen = open;
            float a = 104f * Mathf.SmoothStep(0, 1, open);
            hatchLeft.localRotation = Quaternion.Euler(0, 0, a);
            hatchRight.localRotation = Quaternion.Euler(0, 0, -a);
        }

        IEnumerator SwingHatch(float to, float secs)
        {
            float from = hatchOpen;
            Sfx("ui_open_002", 0.45f);
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / secs) { SetHatch(Mathf.Lerp(from, to, t)); yield return null; }
            SetHatch(to);
            Sfx("ui_close_002", 0.4f);
        }

        /// Looking down the shaft at the car from a few metres above it.
        void RideCam(Vector3 car, float yaw, float pitch, float dist)
        {
            var rot = Quaternion.Euler(pitch, yaw, 0);
            Rig.Cam.transform.SetPositionAndRotation(car + Vector3.up * 1.0f - rot * Vector3.forward * dist, rot);
        }

        /// Where the car is at s metres along the ride (0 = vault floor, RideTotal = the lawn).
        Vector3 RidePos(float s) => s < RideSwap
            ? new Vector3(BaseAt.x, s, BaseAt.z)
            : new Vector3(TopAt.x, s - RideTotal, TopAt.z);

        void RidePlace(Transform car, float s)
        {
            var p = RidePos(s);
            bool home = s >= RideSwap;
            car.SetPositionAndRotation(p, Quaternion.Euler(0, home ? rideTopYaw : BaseYaw, 0));
            if (home) TopPlate.position = p;
            else BasePlate.position = p;
        }

        /// The whole way up from the vault floor to the lawn, then off down to Maple Lane.
        /// You ride in the car (hidden); at the end you have the wheel.
        IEnumerator RideUp(Car ride) => SafeRide(RideUpSteps(ride), true, true);
        IEnumerator RideDown(Car ride) => SafeRide(RideDownSteps(ride), false, true);

        IEnumerator RideUpSteps(Car ride)
        {
            var car = ride.transform;
            RigUp(180);
            ride.Stop();
            ride.Running = true;
            ride.SetLights(true);
            You.ResetAll();
            You.gameObject.SetActive(false);
            Mochi.Ride(car);
            rideBeacons = true;
            Hud.CloseMenu();
            // Ease the camera from wherever it is to looking down on the car.
            Rig.Mode = CameraRig.View.Scope;
            Rig.FollowTarget = null;
            var cam = Rig.Cam.transform;
            Vector3 p0 = cam.position; Quaternion r0 = cam.rotation;
            RidePlace(car, 0);
            Sfx("ui_open_002", 0.4f);
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 1.3f)
            {
                RideCam(car.position, BaseYaw, RideCamPitch, RideCamDist);
                float k = Mathf.SmoothStep(0, 1, t);
                cam.SetPositionAndRotation(Vector3.Lerp(p0, cam.position, k), Quaternion.Slerp(r0, cam.rotation, k));
                yield return null;
            }
            RideShafts(true);
            if (Under.Kind != "built") TopPlate.position = RidePos(RideSwap);
            // Up we go.
            const float Secs = 8.5f;
            bool swapped = false, flapsGoing = false;
            for (float t = 0; t < Secs; t += Time.unscaledDeltaTime)
            {
                float s = RideTotal * Mathf.SmoothStep(0, 1, t / Secs);
                if (!swapped && s >= RideSwap && OutInBuilt(ride)) { BasePlate.position = new Vector3(BaseAt.x, 0, BaseAt.z); RideShafts(false); rideBeacons = rideBay = false; Sfx("ui_confirmation_002", 0.4f); yield break; }
                if (!swapped && s >= RideSwap)
                {
                    swapped = true;
                    // Out of the vault (nobody sees: the walls look the same).
                    if (Below) ExitVault(RideExit);
                    You.gameObject.SetActive(false);
                    Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null;
                    Mochi.Ride(car);
                    BasePlate.position = new Vector3(BaseAt.x, 0, BaseAt.z);
                }
                if (rideRig == null && !flapsGoing && s >= RideTotal - 9.5f) { flapsGoing = true; StartCoroutine(SwingHatch(1, 1.6f)); }
                RidePlace(car, s);
                if (s >= RideSwap) TopCam(car.position, s); else RideCam(car.position, BaseYaw, RideCamPitch, RideCamDist);
                yield return null;
            }
            RidePlace(car, RideTotal);
            while (rideRig == null && hatchOpen < 1) yield return null;
            RideShafts(false);
            Sfx("ui_confirmation_002", 0.4f);
            yield return rideRig != null ? DriveOffGarage(ride) : DriveOffHatch(ride);
            RigDown(); rideBay = false;
            rideBeacons = false;
        }

        /// The shafts and their lights are only there while something's in them.
        void RideShafts(bool on)
        {
            if (vaultShaft != null) { vaultShaft.transform.position = BaseAt - Vault.VaultSpot + vaultShaftHome; vaultShaft.SetActive(on); }
            if (homeShaftLights != null) homeShaftLights.SetActive(on && rideRig == null);
        }
        Vector3 vaultShaftHome;

        /// Where you'd be standing if you weren't in the car.
        Vector3 RideExit { get { if (rideGarage == null) return Home.LiftAt + new Vector3(-2.6f, 0, -1f); var p = rideGarage.At(0, 0, -9); p.y = 0; return p; } }

        /// Off the plate, a right turn onto Maple Lane, and the flaps close behind you.
        IEnumerator DriveOffHatch(Car ride)
        {
            var car = ride.transform;
            var H = Home.LiftAt;
            Vector3 a = new Vector3(H.x, 0, H.z), b = new Vector3(H.x, 0, -9.2f), c = new Vector3(H.x - 1.2f, 0, -10.4f), d = new Vector3(H.x - 7.5f, 0, -10.4f);
            const float Secs = 4.2f;
            bool closing = false;
            float yawCam = 180, pitch = RideCamPitch, dist = RideCamDist;
            Vector3 focus = car.position;
            for (float t = 0; t < Secs; t += Time.unscaledDeltaTime)
            {
                float u = Mathf.SmoothStep(0, 1, t / Secs);
                var pos = Bezier(a, b, c, d, u);
                var ahead = Bezier(a, b, c, d, Mathf.Min(1, u + 0.02f)) - pos;
                float yaw = ahead.sqrMagnitude > 1e-6f ? Mathf.Atan2(ahead.x, ahead.z) * Mathf.Rad2Deg : car.eulerAngles.y;
                car.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
                if (!closing && (pos - a).magnitude > 4.2f)
                {
                    closing = true;
                    hatchPlate.position = new Vector3(H.x, -0.15f, H.z);
                    StartCoroutine(SwingHatch(0, 1.5f));
                }
                // The camera tips up from looking down the shaft to sitting behind the car.
                float k = 1 - Mathf.Exp(-Time.unscaledDeltaTime * 2.2f);
                yawCam = Mathf.LerpAngle(yawCam, yaw, k);
                pitch = Mathf.Lerp(pitch, 30, k);
                dist = Mathf.Lerp(dist, 9.5f, k);
                focus = Vector3.Lerp(focus, pos, 1 - Mathf.Exp(-Time.unscaledDeltaTime * 6f));
                RideCam(focus, yawCam, pitch, dist);
                yield return null;
            }
            car.SetPositionAndRotation(d, Quaternion.Euler(0, 270, 0));
            ride.Stop();
            if (!closing) { hatchPlate.position = new Vector3(H.x, -0.15f, H.z); StartCoroutine(SwingHatch(0, 1.5f)); }
        }

        static Vector3 Bezier(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float u)
        {
            float v = 1 - u;
            return v * v * v * a + 3 * v * v * u * b + 3 * v * u * u * c + u * u * u * d;
        }

        /// Pull onto the hatch and ride it all the way down into the vault.
        IEnumerator RideDownSteps(Car ride)
        {
            var car = ride.transform;
            var H = Home.LiftAt;
            rideBay = false;
            var here = Under.Kind == "maple" ? null : RaiseGarage(Under);
            // Nose in or tail in, whichever way it's already pointing.
            RigUp(here != null && Mathf.Abs(Mathf.DeltaAngle(car.eulerAngles.y, here.Yaw)) > 90 ? 180 : 0);
            ride.Stop();
            ride.Player = false;
            ride.Throttle = ride.Brake = ride.Steer = 0;
            Dash.SetAction("Going down...", null);
            Rig.Walker = null;
            Rig.Mode = CameraRig.View.Scope;
            Rig.FollowTarget = null;
            rideBeacons = true;
            var cam = Rig.Cam.transform;
            Vector3 p0 = cam.position; Quaternion r0 = cam.rotation;
            // The plate comes up flush as the flaps open, then the car eases onto it.
            if (rideRig != null) yield return PullIntoGarage(ride);
            else
            {
                hatchPlate.position = new Vector3(H.x, 0, H.z);
                StartCoroutine(SwingHatch(1, 1.4f));
                Vector3 from = car.position; float yaw0 = car.eulerAngles.y;
                var to = new Vector3(H.x, 0, H.z);
                for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 2.0f)
                {
                    float k = Mathf.SmoothStep(0, 1, t);
                    car.SetPositionAndRotation(Vector3.Lerp(from, to, k), Quaternion.Euler(0, Mathf.LerpAngle(yaw0, 180, k), 0));
                    RideCam(car.position, 180, RideCamPitch, RideCamDist);
                    cam.SetPositionAndRotation(Vector3.Lerp(p0, cam.position, k), Quaternion.Slerp(r0, cam.rotation, k));
                    yield return null;
                }
                while (hatchOpen < 1) yield return null;
                }
            RideShafts(true);
            BasePlate.position = RidePos(RideSwap - 0.01f);
            const float Secs = 8.5f;
            bool swapped = false, closing = false;
            for (float t = 0; t < Secs; t += Time.unscaledDeltaTime)
            {
                float s = RideTotal * (1 - Mathf.SmoothStep(0, 1, t / Secs));
                if (rideRig == null && !closing && s < RideTotal - 6f) { closing = true; StartCoroutine(SwingHatch(0, 1.6f)); }
                if (!swapped && s < RideSwap)
                {
                    swapped = true;
                    if (rideRig == null) hatchPlate.position = new Vector3(H.x, -0.15f, H.z);
                }
                RidePlace(car, s);
                if (s >= RideSwap) TopCam(car.position, s); else RideCam(car.position, BaseYaw, RideCamPitch, RideCamDist);
                yield return null;
            }
            RidePlace(car, 0);
            RideShafts(false);
            RigDown();
            rideBeacons = false;
            hatchPlate.position = new Vector3(H.x, -0.15f, H.z);
            SetHatch(0);
            Sfx("ui_confirmation_002", 0.4f);
        }

        /// Runs a ride, and if anything in it throws, puts everything right instead of leaving
        /// the camera staring down an empty shaft.
        IEnumerator SafeRide(IEnumerator steps, bool up, bool top = false)
        {
            if (top) { inRide = true; rideUp = up; }
            while (true)
            {
                rideBeat = Time.unscaledTime;
                if (top && !inRide) yield break;   // the watchdog already put things right
                object cur;
                try
                {
                    if (!steps.MoveNext()) break;
                    cur = steps.Current;
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                    inRide = false;
                    RecoverRide(up);
                    yield break;
                }
                if (cur is IEnumerator inner) yield return SafeRide(inner, up);
                else yield return cur;
            }
            if (top) inRide = false;
        }

        bool inRide, rideUp;
        float rideBeat;

        bool rideRecovering;

        void RecoverRide(bool up)
        {
            if (rideRecovering) return;
            rideRecovering = true;
            rideBeacons = false;
            var g = rideGarage; var street = g != null ? g.At(0, 0, -10) : Vector3.zero;
            if (BasePlate != null) BasePlate.position = new Vector3(BaseAt.x, 0, BaseAt.z);
            RideShafts(false); RigDown(); rideBay = false;
            var H = Home.LiftAt;
            if (hatchPlate != null) hatchPlate.position = new Vector3(H.x, -0.15f, H.z);
            if (Vault != null && Vault.VaultLift != null) Vault.VaultLift.position = new Vector3(Vault.VaultSpot.x, 0, Vault.VaultSpot.z);
            SetHatch(0);
            liftBusy = false;
            if (MyCar == null) SpawnMyCar(false);
            if (up)
            {
                // Out on the street, keys in hand.
                if (Below) ExitVault(g != null ? new Vector3(street.x, 0, street.z) : H + new Vector3(-2.6f, 0, -1f));
                Save.carBelow = false;
                MyCar.transform.SetPositionAndRotation(g != null ? street : new Vector3(H.x - 7.5f, 0, -10.4f), Quaternion.Euler(0, g != null ? g.Yaw + 180 : 270, 0));
                MyCar.Stop();
                You.gameObject.SetActive(true);
                if (!InCar) EnterCar(); else { Rig.Mode = CameraRig.View.Chase; Rig.Walker = MyCar.transform; Rig.Snap(); }
            }
            else
            {
                // Parked on the vault elevator, you standing beside it.
                if (InCar) { MyCar.Stop(); ExitCar(); }
                MyCar.transform.SetPositionAndRotation(Vault.VaultSpot, Quaternion.identity);
                MyCar.Stop();
                Save.carBelow = true;
                EnterVault(true);
                You.gameObject.SetActive(true);
            }
            SaveCar(); PlaceCarThing();
            Toast("The elevator hiccuped, so it put you straight " + (up ? "out on the street." : "down in the vault."));
            rideRecovering = false;
        }

        /// Stopped on (or right by) the lawn hatch?
        bool OnHatch(Vector3 p) => new Vector2(p.x - Home.LiftAt.x, p.z - Home.LiftAt.z).magnitude < 3.2f;

        /// Driving: down through the lawn hatch with your own car.
        IEnumerator HatchDown()
        {
            if (liftBusy || MyCar == null || superOut) yield break;
            liftBusy = true;
            // If the Phantom's own bay plate is busy that's fine; it lives on Bay 2.
            yield return RideDown(MyCar);
            var car = MyCar.transform;
            liftBusy = false;
            ExitCar();
            liftBusy = true;
            car.SetPositionAndRotation(Vault.VaultSpot, Quaternion.identity);
            MyCar.Stop();
            Save.carBelow = true;
            SaveCar();
            PlaceCarThing();
            EnterVault(true);
            liftBusy = false;
            if (Save.First("vault")) Toast("Welcome to the vault! Tap your car and Drive to ride the elevator back up.");
        }

        // ---------- Screenshot tour ----------

        IEnumerator LiftShots(System.Func<string, float, IEnumerator> snap)
        {
            Hud.CloseModal();
            if (InCar) ExitCar();
            Save.minute = 11 * 60;
            Save.gunRoom = true; ApplyGunRoom();
            VaultWithHideout();
            ApplyTunnel();
            // The hatch in the lawn, closed.
            You.ResetAll(); You.Grid = null;
            You.Place(Home.LiftAt + new Vector3(-2.8f, 0, -1.5f), 90);
            Rig.Mode = CameraRig.View.Overview; Rig.Bounds = Town.CamBounds; Rig.FollowTarget = null;
            Rig.Focus = Home.LiftAt; Rig.Yaw = 20; Rig.Pitch = 34; Rig.Distance = 13; Rig.Snap();
            yield return snap("340-lift-hatch", 2.5f);
            // The tunnel's vault end: open now.
            if (SecretRoom != null)
            {
                ShopIn = SecretRoom; You.ResetAll(); You.Grid = SecretRoom.Grid;
                You.Place(SecretRoom.TunnelVaultEnd + new Vector3(3.5f, 0, 0), 270);
                Rig.Mode = CameraRig.View.Overview; Rig.Bounds = SecretRoom.Bounds; Rig.FollowTarget = null;
                Rig.Focus = SecretRoom.TunnelVaultEnd + new Vector3(1.5f, 0, 0); Rig.Yaw = 300; Rig.Pitch = 34; Rig.Distance = 11; Rig.Snap();
                yield return snap("341-tunnel-open", 2.0f);
                // Walk into the end of it: you come out in the vault.
                You.Place(SecretRoom.TunnelVaultEnd + new Vector3(0.6f, 0, 0), 270);
                yield return snap("342-through-to-vault", 1.5f);
            }
            // Car in the vault, ride it up.
            if (ShopIn != Vault) EnterVault(true);
            Save.carBelow = true;
            MyCar.transform.SetPositionAndRotation(Vault.VaultSpot, Quaternion.identity); MyCar.Stop();
            PlaceCarThing();
            Rig.Focus = Vault.VaultSpot + Vector3.up * 0.6f; Rig.Yaw = 30; Rig.Pitch = 30; Rig.Distance = 9; Rig.Snap();
            yield return snap("343-vault-car", 1.5f);
            StartCoroutine(LiftUp(true));
            yield return snap("344-ride-start", 1.6f);
            yield return snap("345-ride-shaft", 1.4f);
            yield return snap("346-ride-flaps", 1.6f);
            yield return snap("347-ride-top", 1.6f);
            yield return snap("348-drive-off", 1.6f);
            float wait = 0;
            while ((liftBusy || !InCar) && wait < 20) { wait += Time.unscaledDeltaTime; yield return null; }
            yield return snap("349-on-the-street", 1.0f);
            // Back down through the hatch.
            MyCar.transform.SetPositionAndRotation(Home.LiftAt + new Vector3(0, 0, -1.5f), Quaternion.Euler(0, 180, 0)); MyCar.Stop();
            StartCoroutine(HatchDown());
            yield return snap("350-down-flaps", 1.8f);
            yield return snap("351-down-shaft", 3.0f);
            wait = 0;
            while (liftBusy && wait < 20) { wait += Time.unscaledDeltaTime; yield return null; }
            yield return snap("352-down-vault", 1.0f);
            // The Phantom goes up the same way.
            StartCoroutine(SuperUp());
            yield return snap("353-phantom-rolls-on", 1.8f);
            yield return snap("354-phantom-shaft", 4.0f);
            wait = 0;
            while ((liftBusy || !InCar) && wait < 25) { wait += Time.unscaledDeltaTime; yield return null; }
            yield return snap("355-phantom-out", 1.0f);
            if (InCar) ExitCar();
        }
    }
}
