using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Flying together: your partner's plane on your screen, and the seat beside them. Walk up while it's standing
    /// and a round button with a plane on it appears; tap it and you're in the right-hand seat for the whole
    /// flight, from takeoff to wherever they put it down.
    public partial class Life
    {
        Transform matePlane; Skylark mateSky; int matePlaneKind = -1; string matePlaneId = ""; Vector3 matePlaneAt, matePlaneV; float matePlaneYaw, matePlanePitch, matePlaneBank, matePlaneRpm, matePlaneHeard; Avatar matePilot, mateBeside; bool mateRides;
        bool flyRide; Button rideButton, rideDoor; RectTransform rideUi; Vector3 rideLast;
        const int PlaneKind = 300, RideKind = 400;

        /// Your partner is in the seat beside you.
        bool MateAboard => InPlane && mateRides && mate != null;

        /// What goes out with where you are, ten times a second: which plane, and how it hangs in the air.
        string PlaneState()
        {
            if (flyRide) return "|" + RideKind + "|0|0|0|0|0|0|0";
            if (suitOn) return SuitState();
            if (!InPlane || flyBail || flyCrashed || fieldPlane == null || flyer == null) return null;
            var p = flyer.Pos; return "|" + (PlaneKind + (PlaneBig ? 3 : PlaneDark ? 2 : PlaneTwin ? 1 : 0)) + "|" + F(p.x) + "|" + F(p.z) + "|" + F(flyer.Yaw) + "|" + F(p.y) + "|" + F(flyer.Pitch) + "|" + F(flyer.Bank) + "|" + F(flySky.Rpm) + (PlaneBig ? PlaneLook() : "");
        }

        /// Which one, and in whose colors, so it's really yours they see.
        string PlaneLook() { var paint = flight != null ? flight.Paint : Jet.MapleAir; return "|" + flySky.Air.S.Id + "|" + paint.Body + "|" + paint.Tail + "|" + paint.Stripe + "|" + paint.Engine; }
        static Jet.Livery LookHeard(string[] p, out AirSpec spec)
        {
            spec = AirSpec.Medium; if (p.Length < 24) return Jet.MapleAir; var s = AirSpec.Of(p[19]); if (s != null) spec = s; string C(int i, string or) => p[i].Length == 7 && ColorUtility.TryParseHtmlString(p[i], out _) ? p[i] : or; return new Jet.Livery { Name = "", Body = C(20, "#F4F5F7"), Tail = C(21, "#C8372D"), Stripe = C(22, "#C8372D"), Engine = C(23, "#E8EAEE") };
        }

        /// True if they're in the air (or beside you), so there's no car and nobody on foot to show.
        bool MatePlaneHeard(string[] p, int kind)
        {
            if (kind >= SuitSky && kind < SuitSky + 20 && p.Length >= 19) { mateRides = false; MatePlaneGone(); MateSuitHeard(p, kind - SuitSky); return true; } MateSuitGone();
            mateRides = kind == RideKind; if (kind < PlaneKind || kind >= RideKind || p.Length < 19) { MatePlaneGone(); return mateRides; }
            var at = new Vector3(Pf(p[12]), Pf(p[15]), Pf(p[13])); float since = Mathf.Clamp(Time.unscaledTime - matePlaneHeard, 0.05f, 1);
            if (matePlane == null || matePlaneKind != kind || matePlaneId != (p.Length > 19 ? p[19] : ""))
            {
                MatePlaneGone(); matePlaneKind = kind; matePlaneId = p.Length > 19 ? p[19] : ""; var look = LookHeard(p, out var spec); mateSky = kind == PlaneKind + 3 ? Skylark.Build(transform, at, Pf(p[14]), spec, look) : Skylark.Build(transform, at, Pf(p[14]), null, kind == PlaneKind + 1, kind == PlaneKind + 2); matePlane = mateSky.transform; matePlaneV = Vector3.zero; mateSky.enabled = true;
                if (mate != null) matePilot = Seated(mate.Model, mate.Skin, mate.Hair, mate.Top, mate.Bottom, matePlane, -0.262f);
            }
            else if ((at - matePlaneAt).sqrMagnitude < 200 * 200) matePlaneV = Vector3.Lerp(matePlaneV, (at - matePlaneAt) / since, 0.5f); else matePlaneV = Vector3.zero;
            matePlaneAt = at; matePlaneYaw = Pf(p[14]); matePlanePitch = Pf(p[16]); matePlaneBank = Pf(p[17]); matePlaneRpm = Pf(p[18]); matePlaneHeard = Time.unscaledTime; return true;
        }

        Avatar Seated(string model, int skin, int hair, int top, int bottom, Transform plane, float x)
        {
            var a = Avatar.Spawn(plane, model, skin, hair, top, bottom, "Aboard"); a.transform.localPosition = new Vector3(x, 1.19f + Sim.SitLift, -0.02f); a.transform.localRotation = Quaternion.identity; a.Freeze("sitdown"); return a;
        }

        void MatePlaneGone() { if (flyRide) RideOver(); if (matePlane != null) Destroy(matePlane.gameObject); matePlane = null; mateSky = null; matePilot = null; matePlaneKind = -1; }

        void MatePlaneTick(float dt)
        {
            // Them beside you, in your own plane.
            bool aboard = MateAboard && mate != null && fieldPlane != null; if (aboard && mateBeside == null) mateBeside = Seated(mate.Model, mate.Skin, mate.Hair, mate.Top, mate.Bottom, fieldPlane, 0.262f); else if (!aboard && !flyRide && mateBeside != null) { Destroy(mateBeside.gameObject); mateBeside = null; }
            if (matePlane == null) { if (rideButton != null) On(rideButton.gameObject, false); return; }
            if (Time.unscaledTime - matePlaneHeard > 12) { MatePlaneGone(); return; }
            // It flies on between two messages the way it was going.
            var want = matePlaneAt + matePlaneV * Mathf.Min(Time.unscaledTime - matePlaneHeard, 0.4f); float k = 1 - Mathf.Exp(-dt * 7); matePlane.position = (matePlane.position - want).sqrMagnitude > 80 * 80 ? want : Vector3.Lerp(matePlane.position + matePlaneV * dt, want, k);
            matePlane.rotation = Quaternion.Slerp(matePlane.rotation, Quaternion.Euler(-matePlanePitch, matePlaneYaw, -matePlaneBank), k); mateSky.Rpm = matePlaneRpm; mateSky.Knots = matePlaneV.magnitude * FlightModel.ToKnots; mateSky.Feet = matePlaneAt.y * 3.28f; mateSky.Heading = matePlaneYaw; mateSky.Pitch = matePlanePitch; mateSky.Bank = matePlaneBank; mateSky.Beam(FlyDark > 0.35f);
            if (flyRide) { if (rideButton != null) On(rideButton.gameObject, false); RideAlongTick(dt); return; }
            bool near = !InPlane && !InCar && !fieldFlying && You.gameObject.activeInHierarchy && matePlaneV.magnitude < 2 && Flat(matePlane.position - You.transform.position).magnitude < 8 && !Hud.Busy;
            if (near && rideButton == null) { rideButton = Hud.RoundButton(Hud.Safe, "check", Hud.Mint, Hud.Ink, 150, RideWithMate, out var b); b.type = Image.Type.Simple; Ui.Place(b.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 190), new Vector2(150, 150)); foreach (Transform c in b.transform) c.gameObject.SetActive(false); Hud.Art(b.transform, ActIcons.Art("airplane-departure"), Vector2.zero, 98); }
            if (rideButton != null) { On(rideButton.gameObject, near); rideButton.transform.localScale = Vector3.one * (1 + 0.04f * Mathf.Sin(Time.time * 6)); }
        }

        void RideWithMate()
        {
            if (flyRide || InPlane || matePlane == null || InCar) return; Hud.Dial?.Close(); Hud.CloseModal(); flyRide = true; fieldFlying = true; if (fieldTraffic != null) { StopCoroutine(fieldTraffic); fieldTraffic = null; } DropMover();
            You.ResetAll(); You.gameObject.SetActive(false); FlyViewOn(matePlane.position, matePlaneYaw); mateBeside = Seated(Save.body, Save.skin, Save.hair, Save.top, Save.bottom, matePlane, 0.262f); FlySounds(true); flyCockpit = false; rideLast = matePlane.position; MakeRideUi(); mateSky.SetMap(TownPicture()); Hud.Say("Enjoy the view. Tap the camera to look out from your seat.", Hud.Mint, 3.5f);
        }

        void MakeRideUi()
        {
            if (rideUi != null) Destroy(rideUi.gameObject); rideUi = Ui.Rect("Riding", Hud.Safe); Ui.Stretch(rideUi); var right = new Vector2(1, 0);
            Hud.RoundButton(rideUi, "camera", Hud.Glass, Color.white, 110, () => { flyCockpit = !flyCockpit; mateSky?.Close(flyCockpit); if (mateBeside != null) mateBeside.gameObject.SetActive(!flyCockpit); flyLook = flyLookUp = 0; }, out var cam); cam.type = Image.Type.Simple; Ui.Place(cam.rectTransform, right, right, new Vector2(-60, 120), new Vector2(110, 110));
            rideDoor = Hud.RoundButton(rideUi, "door", Hud.Mint, Hud.Ink, 110, RideOver, out var door); door.type = Image.Type.Simple; Ui.Place(door.rectTransform, right, right, new Vector2(-190, 120), new Vector2(110, 110));
        }

        void RideAlongTick(float dt)
        {
            Hud.SetFight(true); rideLast = matePlane.position; FlyLooking(dt); var t = matePlane; var cam = Rig.Cam; var c = cam.transform; float speed = Mathf.InverseLerp(20, 65, matePlaneV.magnitude); RenderSettings.fogStartDistance = 420; RenderSettings.fogEndDistance = FlyView - 150; cam.farClipPlane = FlyView;
            if (flyCockpit) { c.position = t.TransformPoint(mateSky.Big ? Vector3.Scale(mateSky.Eyes, new Vector3(-1, 1, 1)) : mateSky.Dark ? mateSky.Eyes + new Vector3(0, 0.12f, -1.3f) : new Vector3(-Skylark.Eye.x, Skylark.Eye.y, Skylark.Eye.z)); c.rotation = Quaternion.Slerp(t.rotation, Quaternion.Euler(-matePlanePitch * 0.85f, matePlaneYaw, 0), 0.14f) * Quaternion.Euler(7.5f + flyLookUp, flyLook, 0); cam.fieldOfView = 64; cam.nearClipPlane = 0.13f; }
            else
            {
                flyCamYaw = Mathf.LerpAngle(flyCamYaw, matePlaneYaw, 1 - Mathf.Exp(-dt * 2.5f)); var aim = Quaternion.Euler(Mathf.Clamp(11 + flyLookUp, -40, 80), flyCamYaw + flyLook, 0); var mid = t.position + Vector3.up * mateSky.Middle; var at = mid - aim * Vector3.forward * Mathf.Lerp(12, 14.5f, speed) * mateSky.Size; at.y = Mathf.Max(at.y, FlyFloor(at) + 1.1f);
                c.position = at; c.rotation = Quaternion.LookRotation(mid + Vector3.up * 0.9f + aim * Vector3.forward * 12 - at); cam.fieldOfView = Mathf.Lerp(50, 60, speed); cam.nearClipPlane = 0.5f;
            }
            Rig.Focus = t.position; Rig.Yaw = matePlaneYaw; Sky.Dip = Mathf.Clamp(c.position.y / FlyView, 0.004f, 0.4f); You.transform.position = t.position; On(rideDoor.gameObject, matePlaneV.magnitude < 1 && t.position.y - FlyFloor(t.position) < 1);
            if (flyEngine != null && flyIdle != null) { flyRpm = Mathf.Lerp(flyRpm, matePlaneRpm, 1 - Mathf.Exp(-dt * 6)); float mix = Mathf.Clamp01(Mathf.InverseLerp(1150, 1950, flyRpm)) * Mathf.PI / 2, loud = flyCockpit ? 0.74f : 1; flyEngine.pitch = Mathf.Clamp(flyRpm / 2445, 0.45f, 1.3f); flyIdle.pitch = Mathf.Clamp(flyRpm / 1080, 0.6f, 1.9f); flyEngine.volume = loud * Mathf.Sin(mix) * 0.6f; flyIdle.volume = loud * Mathf.Cos(mix) * 0.42f; flyWind.volume = speed * speed * (flyCockpit ? 0.42f : 0.26f); }
        }

        /// Out at wherever it stopped (or, if it's gone, at the nearest ground to where it was).
        void RideOver()
        {
            if (!flyRide) return; flyRide = false; if (mateBeside != null) Destroy(mateBeside.gameObject); mateBeside = null; mateSky?.Close(false); if (rideUi != null) Destroy(rideUi.gameObject); rideUi = null; Hud.SetFight(false); FlySounds(false); FlyViewOff(); fieldFlying = false; fieldNextTraffic = Time.time + 25;
            var p = matePlane != null ? matePlane.position + matePlane.rotation * new Vector3(2.8f, 0, 0) : rideLast; var spot = Landing(p, FlySurface(p) == 1); You.gameObject.SetActive(true); You.Place(spot, matePlaneYaw - 90); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Focus = spot; Rig.Yaw = matePlaneYaw - 90; Rig.Pitch = 30; Rig.Distance = 16; Rig.Snap();
        }
    }
}
