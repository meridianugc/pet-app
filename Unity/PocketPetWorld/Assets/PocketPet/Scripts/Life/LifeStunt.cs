using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Aerobatics in the planes built for them. One button lets the stick turn the plane itself instead of holding a bank, smoke
    /// comes on, and the camera goes round with you: through a loop the world turns over, and rolling the plane turns in the picture.
    public partial class Life
    {
        Button stuntButton; Image stuntBack; ParticleSystem stuntSmoke; Vector3 stuntUp = Vector3.up, stuntWay = Vector3.forward; float pullSaid; Color stuntTint = Color.white;

        bool CanStunt => InPlane && flyer != null && flySky != null && flySky.Big && flyer.RollRate > 0;
        bool Stunting => flyer != null && flyer.Wild;

        void MakeStuntButton()
        {
            stuntButton = Hud.RoundButton(flyUi, "check", Hud.Glass, Color.white, 108, () => { if (CanStunt && !flyer.OnGround) SetStunt(!flyer.Wild); }, out stuntBack); stuntBack.type = Image.Type.Simple; Ui.Place(stuntBack.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-306, 268), new Vector2(108, 108));
            foreach (Transform c in stuntBack.transform) c.gameObject.SetActive(false); Hud.Art(stuntBack.transform, ActIcons.Art("roller-coaster"), Vector2.zero, 70);
        }

        void SetStunt(bool on)
        {
            if (flyer == null || flyer.Wild == on) return; flyer.Loosen(on); stuntUp = Vector3.up; stuntWay = flyer.Forward; Haptics.Hit(0.25f); Sfx("ui_click_002", 0.5f); if (on && Save.airline.show.loops++ < 3) Hud.Say("Across rolls her, back pulls her round. Let go and she holds.", Hud.Mint, 4);
        }

        /// Called with the rest of the picture in the air.
        void StuntHudTick()
        {
            if (stuntButton == null) return; bool can = CanStunt && !flyer.OnGround && !flyAuto && (odd == null || odd.Key != "race"); On(stuntButton.gameObject, can); if (!can) return; stuntBack.color = flyer.Wild ? Hud.Mint : Hud.Glass;
        }

        void StuntTick(float dt)
        {
            bool on = Stunting && !flyCrashed; if (on && stuntSmoke == null && fieldPlane != null) stuntSmoke = SmokeOn(fieldPlane, new Vector3(0, 0.7f, -flySky.Air.S.Length * 0.35f), stuntTint, 900);
            if (stuntSmoke != null) { var e = stuntSmoke.emission; e.enabled = on; } if (!on) return;
            // The ground's coming up and there's just about time.
            var f = flyer; float high = f.Pos.y - flyGround, sink = -f.Climb; if (sink > 12 && high / sink < 2.6f && Time.time > pullSaid) { pullSaid = Time.time + 1.1f; Haptics.Hit(0.8f); Hud.Say(Mathf.Abs(f.Bank) > 100 ? "Roll and pull!" : "Pull!", Hud.Coral, 0.9f); }
        }

        /// White or colored smoke that hangs in the air behind a plane.
        static ParticleSystem SmokeOn(Transform plane, Vector3 at, Color c, int most)
        {
            var ps = Cloud("Show smoke", at, plane, false, most); var m = ps.main; m.loop = true; m.duration = 5; m.startLifetime = new ParticleSystem.MinMaxCurve(5.5f, 7.5f); m.startSpeed = 0.3f; m.startSize = new ParticleSystem.MinMaxCurve(1.6f, 2.4f); m.gravityModifier = 0; m.startColor = Color.white;
            var e = ps.emission; e.rateOverTime = 0; e.rateOverDistance = 0.42f; var s = ps.shape; s.shapeType = ParticleSystemShapeType.Sphere; s.radius = 0.25f; FadePuff(ps, 0.7f, 3.4f, new[] { (c, 0f), (c, 1f) }, new[] { (0f, 0f), (0.62f, 0.02f), (0.45f, 0.5f), (0f, 1f) }); ps.Play(); return ps;
        }

        /// Behind her, turning over when she turns over. Pulling carries "up" along with the plane; otherwise the picture finds level again.
        void StuntCamera(float dt)
        {
            FlyLooking(dt); var f = flyer; var cam = Rig.Cam; var c = cam.transform; var t = fieldPlane; float buzz = f.Shake * 0.022f + flyShake * 0.12f, tt = Time.time; var jig = new Vector3(Mathf.PerlinNoise(tt * 17, 0) - 0.5f, Mathf.PerlinNoise(0, tt * 19) - 0.5f, 0) * buzz * 2;
            if (flyCockpit)
            {
                c.position = t.TransformPoint(flySky.Eyes + jig * 0.5f + new Vector3(0, 0, -f.Load * 0.004f)); c.rotation = t.rotation * Quaternion.Euler(4 + flyLookUp + jig.y * 40 - Mathf.Clamp(f.Elevator, -1, 1) * 5, flyLook, 0); cam.fieldOfView = 66; cam.nearClipPlane = 0.13f;
            }
            else
            {
                var way = f.Pivot ? stuntWay : f.Forward; var turn = Quaternion.FromToRotation(stuntWay, way); stuntWay = way; stuntUp = turn * stuntUp; stuntUp = Vector3.ProjectOnPlane(stuntUp, way).normalized; if (stuntUp.sqrMagnitude < 0.5f) stuntUp = Vector3.ProjectOnPlane(t.up, way).normalized;
                float pull = Mathf.InverseLerp(0.1f, 0.35f, Mathf.Abs(f.Elevator)), flat = Mathf.InverseLerp(0.85f, 0.4f, Mathf.Abs(way.y)); var level = Vector3.ProjectOnPlane(Vector3.up, way).normalized; if (level.sqrMagnitude > 0.5f) { float off = Vector3.SignedAngle(stuntUp, level, way), step = Mathf.Clamp(off * 3, -150, 150) * (1 - pull) * flat * dt; stuntUp = Quaternion.AngleAxis(step, way) * stuntUp; }
                var look = Quaternion.LookRotation(way, stuntUp) * Quaternion.Euler(9 + flyLookUp, flyLook, 0); float back = (14 + 4 * Mathf.InverseLerp(40, 110, f.V)) * flySky.Size; var mid = t.position + stuntUp * flySky.Middle * 0.6f; var want = mid - look * Vector3.forward * back + stuntUp * 1.2f; want.y = Mathf.Max(want.y, FlyFloor(want) + 1.1f);
                flyCam = Vector3.Lerp(flyCam, want, 1 - Mathf.Exp(-dt * 14)); if ((flyCam - want).magnitude > 9) flyCam = want + (flyCam - want).normalized * 9; c.position = flyCam + look * jig * 3; c.rotation = Quaternion.LookRotation(mid + look * Vector3.forward * 10 - flyCam, stuntUp); cam.fieldOfView = 58; cam.nearClipPlane = 0.5f; flyCamYaw = f.Yaw; flyRoll = 0;
            }
            Rig.Focus = f.Pos; Rig.Yaw = f.Yaw;
        }
    }
}
