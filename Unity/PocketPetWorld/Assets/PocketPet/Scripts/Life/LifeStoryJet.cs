using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Flying out in the West for the story: a borrowed black jet, the same sums, gauges and levers as your own planes, rings to
    /// fly through and somewhere flat to put her down.
    public partial class Life
    {
        bool jetOut; string jetCrash; Transform jetWas; Skylark storyJet; Vector3[] jetRings; Vector3 jetLand; int jetNext; float jetSink;

        void BoardJet(Vector3 at, float yaw)
        {
            if (InCar) { MyCar.Stop(); ExitCar(); } storyJet = Skylark.Build(transform, at, yaw, null, false, true); storyThings.Add(storyJet.gameObject); jetWas = fieldPlane; fieldPlane = storyJet.transform; flySky = storyJet; storyJet.enabled = true;
            flyer = FlightModel.Dark(); flyer.Park(at, yaw); flyFuel = 1; flyHome = at; flyGround = at.y; flyGo = 0; flyCrashed = flyCockpit = flyLeft = flyBail = false; flySince = flyAloft = flyWorst = flyBlocked = flyShake = flyLook = flyLookUp = flyRoll = 0; flyBounces = 0; jetCrash = null; jetSink = 0; fieldFlying = true;
            You.ResetAll(); You.gameObject.SetActive(false); InPlane = jetOut = true; flyNear = Rig.Cam.nearClipPlane; flyFov = Rig.Cam.fieldOfView; Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; flyCamYaw = yaw; flyCam = at + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 6, -21); FlySounds(true); BuildFlyHud();
        }

        /// Out of her, wherever she stands.
        void JetOver()
        {
            if (!jetOut) return; jetOut = InPlane = fieldFlying = false; HideFlyHud(); FlySounds(false); Rig.Cam.nearClipPlane = flyNear; Rig.Cam.fieldOfView = flyFov; Sky.Dip = 0; var at = flyer.Pos; float yaw = flyer.Yaw; flyer = null; fieldPlane = jetWas; jetWas = null;
            if (storyJet != null) { storyJet.Close(false); storyJet.Beam(false); storyJet.Rpm = storyJet.Throttle = storyJet.RollSpeed = 0; } You.gameObject.SetActive(true); var beside = at + Quaternion.Euler(0, yaw, 0) * new Vector3(-5.4f, 0, 4.2f); Abroad.Feet = Abroad.H(beside.x, beside.z); beside.y = 0;
            You.Place(beside, yaw + 90); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.ShoulderFrom(yaw + 90); Rig.Snap();
        }

        void JetFlight(float dt)
        {
            var f = flyer; if (jetCrash != null) return; var stick = Shooting && storyTest ? JetHand(f) : flyStick != null ? flyStick() : Hud.Busy ? Vector2.zero : Hud.Stick.Value; int steps = Mathf.Max(1, Mathf.CeilToInt(dt / 0.017f)); f.Wind = Vector3.zero;
            for (int i = 0; i < steps; i++)
            {
                flyGround = Abroad.H(f.Pos.x, f.Pos.z); f.Step(dt / steps, stick, flyGround, 0);
                if (f.Touched)
                {
                    f.Touched = false; jetSink = Mathf.Max(jetSink, f.TouchSink); var a = f.Forward; float slope = Mathf.Abs(Abroad.H(f.Pos.x + a.x * 6, f.Pos.z + a.z * 6) - flyGround) / 6;
                    if (f.TouchSink > 5.6f || f.TouchPitch < -9 && f.TouchSink > 2.6f) { JetCrash("You hit the ground too hard"); return; } if (Mathf.Abs(f.TouchBank) > 26) { JetCrash("A wing tip caught the ground"); return; } if (slope > 0.25f) { JetCrash("You flew into the hillside"); return; }
                    PlayClip(CarSound.Clip("skid"), 0.4f); Haptics.Hit(0.4f); flyShake = Mathf.Max(flyShake, 0.3f + f.TouchSink * 0.15f); foreach (int e in new[] { -1, 1 }) Bullets.Burst(f.Pos + Quaternion.Euler(0, f.Yaw, 0) * new Vector3(e * 2.2f, 0.1f, -1), Vector3.up, -a, Bullets.Kind.Soft, 3);
                }
                if (f.Pos.y - flyGround < 5 && f.V > 6 && JetBlocked(f)) { JetCrash("You hit something"); return; }
            }
            flyAloft = f.OnGround ? 0 : flyAloft + dt; PosePlane(0, dt); Abroad.Feet = flyGround; You.transform.position = new Vector3(f.Pos.x, 0, f.Pos.z);
            flyShake = Mathf.MoveTowards(flyShake, 0, dt * 1.6f); if (f.Shake > 0.05f) Haptics.Rumble(f.Shake * 0.5f, f.Stalled ? 14 : 9); FlyCamera(dt); FlyEngine(dt); FlyHudTick(dt);
        }

        /// Rolling out across the desert she brushes a bush or a lone Joshua tree aside: only walls, rocks and planes stop her there.
        bool JetBlocked(FlightModel f)
        {
            var q = new Vector2(f.Pos.x, f.Pos.z); if (!Abroad.CarBlocked(q, false)) return false; var l = Abroad.At(q); return !f.OnGround || l == null || l.OnWater(q) || Abroad.ByPlane(q) || l.Hit(q, f.Pos.y + 1, 1.6f);
        }

        void JetCrash(string why)
        {
            jetCrash = why; flyer.V = 0; flyer.Lever = 0; Haptics.Hit(1); PlayClip(CarSound.Any("thud"), 1); Bullets.Burst(flyer.Pos + Vector3.up, Vector3.up, Vector3.up, Bullets.Kind.Soft, 8); Flames.Burn(flyer.Pos + Vector3.up * 1.5f, 1.6f, 20, true, fieldPlane);
        }

        /// The test tour's hands: take off, ring after ring, and down.
        Vector2 JetHand(FlightModel f)
        {
            bool down = jetNext >= jetRings.Length; if (f.OnGround) { f.Lever = down ? 0 : 1; return new Vector2(0, !down && f.V > f.LiftSpeed * 1.03f ? 0.7f : 0); }
            // She floats a long way over the ground, so she comes down well before the middle of the lake: later and she rolls out among the old airliners.
            var to = (down ? jetLand : jetRings[jetNext]) - f.Pos; float d = Flat(to).magnitude, want = down ? Mathf.Clamp((d - 450) * 0.085f, 0, 130) - (f.Pos.y - jetLand.y) : to.y, turn = Mathf.DeltaAngle(f.Yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg); bool flare = down && f.Pos.y - flyGround < 14;
            f.Lever = down ? f.V > 58 || flare ? 0 : 0.35f : f.V < 82 ? 0.85f : 0.3f; 
            // Low down: let her sink, ever more gently. Holding the nose up here only floats her along to the end of the lake.
            if (flare) return new Vector2(0, Mathf.Clamp((-f.V * Mathf.Sin(f.Gamma * Mathf.Deg2Rad) - Mathf.Max(0.9f, (f.Pos.y - flyGround) * 0.45f)) * 0.22f, -0.4f, 0.5f));
            float g = Mathf.Atan2(want, Mathf.Max(down ? 220 : d * 0.7f, 160)) * Mathf.Rad2Deg / 21; return new Vector2(Mathf.Clamp(turn / 24, -1, 1), Mathf.Clamp(Mathf.Sign(g) * Mathf.Pow(Mathf.Abs(g), 0.74f), -1, 1));
        }

        GameObject SkyRing(Vector3 at, Vector3 from, bool now)
        {
            var g = Prop("Sky ring", at, Yaw(from, at)); var k = new Kit(); var glow = Shapes.Glow(Shapes.Hex(now ? "#FFB02E" : "#6E7F92")); const int N = 28; const float R = 44; for (int i = 0; i < N; i++) { float a = i * Mathf.PI * 2 / N, b = (i + 1) * Mathf.PI * 2 / N; k.Tube(glow, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * R, new Vector3(Mathf.Cos(b), Mathf.Sin(b), 0) * R, now ? 1.7f : 1, 6, false); }
            var made = k.Build(g.transform, "Ring", false, false); made.transform.localPosition = Vector3.zero; made.transform.localRotation = Quaternion.identity; return g;
        }

        /// Take her off, fly her through the rings, and land her where it says.
        IEnumerator JetRun(Vector3 from, float yaw, Vector3[] rings, Vector3 land, string place, string text, Who with, string start, string[] talk)
        {
            jetRings = rings; jetLand = land; jetNext = 0; from.y = Abroad.H(from.x, from.z); BoardJet(from, yaw); pilot = Pilot.Fly; Goal("airplane", "Throttle all the way up. Pull up when it turns green"); if (start != null) StoryLine(with, start); float chat = Time.time + 16; int said = 0; bool off = false; var ring = SkyRing(rings[0], from, true); var then = rings.Length > 1 ? SkyRing(rings[1], rings[0], false) : null;
            while (true)
            {
                if (jetCrash != null) { yield return Hold_(1.4f); StoryFail(jetCrash); yield return null; } if (!jetOut) { StoryFail("You left her behind"); yield return null; } var f = flyer; bool last = jetNext >= rings.Length;
                if (!off && !f.OnGround && f.Pos.y - flyGround > 12) { off = true; Goal("airplane", text + "  1 of " + rings.Length, rings[0], "Ring 1"); }
                if (off && talk != null && Time.time > chat && said < talk.Length) { var l = talk[said++]; chat = Time.time + LineTime(l) + 9; StoryLine(with, l); }
                if (!last)
                {
                    float d = (f.Pos + Vector3.up * 2 - rings[jetNext]).magnitude; if (d > 6500) { StoryFail("You lost the way"); yield return null; }
                    if (off && d < 60)
                    {
                        Sfx("ui_open_002", 0.8f); Haptics.Hit(0.2f); Drop(ring); storyThings.Remove(ring); if (then != null) { Drop(then); storyThings.Remove(then); } jetNext++;
                        if (jetNext < rings.Length) { ring = SkyRing(rings[jetNext], rings[jetNext - 1], true); then = jetNext + 1 < rings.Length ? SkyRing(rings[jetNext + 1], rings[jetNext], false) : null; Goal("airplane", text + "  " + (jetNext + 1) + " of " + rings.Length, rings[jetNext], "Ring " + (jetNext + 1)); } else { then = null; Goal("airplane", "Throttle down. Put her on " + place, land, place); }
                    }
                    else if (off && f.OnGround && f.V < 2) { StoryFail("You set her down too soon"); yield return null; }
                }
                else if (f.OnGround)
                {
                    if (f.V > 4) { if (chipText.text != "Lever all the way down. That's the brakes") GoalText("Lever all the way down. That's the brakes"); } else if (Flat(f.Pos - land).magnitude > 1700) { StoryFail("That isn't " + place); yield return null; } else if (f.V < 1) break;
                }
                yield return null;
            }
            if (jetSink > 2.6f) Tale.style = false; Hud.Say(jetSink < 1 ? "Butter. You barely felt the wheels" : jetSink < 2.6f ? "Smooth landing" : "Firm, but she's down", Hud.Mint, 2.6f); pilot = Pilot.None; yield return Hold_(0.8f); JetOver();
        }
    }
}
