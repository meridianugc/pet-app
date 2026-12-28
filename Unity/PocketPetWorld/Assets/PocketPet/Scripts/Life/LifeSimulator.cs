using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The motion simulator in hangar 1: a cockpit on six legs where everything goes wrong and nobody gets hurt. Any plane you
    /// know, any bad day you like. Hit the ground and the lights come up and you're back where it started. One of your pilots
    /// rides along in the other seat when there's somebody about, and learns from it.
    public partial class Life
    {
        static readonly Vector3 SimAt = new Vector3(1623.4f, 0, 1464.2f), SimFoot = new Vector3(1618.6f, 0, 1464.2f);
        Thing simSpot; AirSpec simPlane; int simDay = -1; readonly HashSet<string> simTaught = new HashSet<string>(); float oddFog;

        void SimStation() { simSpot = FieldSpot2("fieldsim", "Simulator", SimFoot, 90, V3(2, 2.4f, 1.6f)); simSpot.Add(new Act { Name = "Climb in", Minutes = 0, Dial = true, OnDone = x => x.SimDial() }); }

        static readonly (string name, string say, string icon)[] SimDays =
        {
            ("Just land it", "A mile out, nice day, nobody watching.", "airplane-arrival"), ("Engine out", "One quits just as you leave the ground.", "warning"), ("Both engines", "Half a mile up over Maple, and it's gone quiet.", "cross-mark"),
            ("Storm", "Gusts straight across the runway, and rain.", "high-voltage"), ("Fog", "You'll see the runway about when you're on it.", "eyes"), ("Mesa Airstrip", "The short one, up on the rock.", "snow-capped-mountain"), ("Surprise me", "Don't ask.", "joystick"),
        };

        /// First which plane, then what kind of day.
        void SimDial()
        {
            var can = new List<AirSpec>(); void Add(AirSpec s) { if (s != null && !can.Contains(s) && can.Count < 8) can.Add(s); } Add(simPlane); foreach (var p in Save.planes) Add(p.Spec); foreach (var s in new[] { AirSpec.Medium, AirSpec.SR22, AirSpec.Citation, AirSpec.ATR, AirSpec.Jumbo, AirSpec.Dreamliner, AirSpec.Concorde, AirSpec.Dakota }) Add(s); var items = new List<RadialDial.Item>();
            foreach (var s in can) { var spec = s; items.Add(new RadialDial.Item { Label = s.Name, Sub = s.Card.say, Icon = s.Power == AirSpec.Drive.Nose ? "airplane-departure" : "airplane", Current = s == simPlane, Pick = () => { simPlane = spec; SimDayDial(); } }); }
            Hud.OpenDial("Which cockpit?", items, new RadialDial.Options { Icon = "pilot", Text = "It pitches, it rolls, it shakes. It can't kill you." });
        }

        void SimDayDial()
        {
            var items = new List<RadialDial.Item>(); for (int i = 0; i < SimDays.Length; i++) { int day = i; items.Add(new RadialDial.Item { Label = SimDays[i].name, Sub = SimDays[i].say, Icon = SimDays[i].icon, Pick = () => SimStart(day) }); }
            Hud.OpenDial(simPlane.Name, items, new RadialDial.Options { Icon = "airplane", Text = "What kind of day is it?" });
        }

        void SimStart(int day)
        {
            if (InPlane || fieldFlying || simPlane == null) return; You.ResetAll(); PlayClip(AirSounds.Clip("under_door"), 0.5f);
            Through(() =>
            {
                var o = new Odd { Key = "sim", Sim = true, Day = day, Land = Strips()[1] }; odd = o; if (!Lend(simPlane, Jet.MapleAir, Strips()[1].A, 0)) { OddClear(); return; } flyJob = new FlyJob { Kind = 10, Land = o.Land }; SimSet(); FlyView1(true); JobHud(true);
                var mate = SimMate(); if (mate != null) Hud.Say(mate.First + " takes the other seat. \"" + Pick("What have you got for us?", "I had coffee. I'm ready.", "Go on. Break something.") + "\"", Hud.Mint, 4);
            }, () => flyAir == null || flyAir.Ready);
        }

        /// The pilot of yours who needs it most, if one's on the ground.
        AirHand SimMate() { if (simDay != Save.day) { simDay = Save.day; simTaught.Clear(); } if (!AirOn) return null; AirHand best = null; foreach (var c in Air.A.crew) if (c.role == 0 && c.off <= Air.A.clock && !simTaught.Contains(c.name) && !Save.planes.Exists(p => p.tail == c.plane && p.trip != null) && (best == null || c.skill < best.skill)) best = c; return best; }

        /// Puts you at the beginning of the bad day, as often as you like.
        void SimSet()
        {
            var o = odd; var f = flyer; if (o == null || f == null) return; var fresh = FlightModel.For(simPlane.Id); f.Pull = fresh.Pull; f.Watts = fresh.Watts; f.Mass = fresh.Mass; f.Quick = fresh.Quick; f.Dry = false; flyFuel = 1; flyHurt = 0; if (hurtSmoke != null) HurtOver(false); woundTurn = 0; oddWind = Vector3.zero; oddFog = 0; airRough = 0; flyCrashed = false; flyWorst = 0; flyBounces = 0; flyShake = 0; flyAuto = false; later.Clear(); DropRings(); o.T = 0; o.Down = false; o.Tick = null; o.Over = null; o.Tries++;
            int day = o.Day == 6 ? UnityEngine.Random.Range(0, 6) : o.Day; var m = Strips()[1]; o.Land = flyJob.Land = m; bool small = !flySky.Air.S.SitOnly && flySky.Air.S.Card.need > 900;
            if (day == 1)
            {
                f.Park(m.A + m.Way(0) * (flySky.Air.S.Length * 0.8f + 4), m.Yaw(0)); f.FlapSetting = 1; flyPaved = true; flyAloft = 0; flyCamYaw = f.Yaw; flyAir.Follow(f.Pos, Vector3.zero); float due = UnityEngine.Random.Range(2.5f, 9f); float side = Luck() < 0.5f ? -1 : 1; bool one = simPlane.Power == AirSpec.Drive.Nose; Hud.Say("Take off when you like. Something's going to happen.", Hud.Mint, 4);
                o.Tick = dt => { if (f.OnGround || due < 0) return; due -= dt; if (due >= 0) return; flyShake = 1.2f; Haptics.Hit(1); PlayClip(CarSound.Any("thud"), 1); if (one) { flyFuel = 0; Hud.Say("Engine's gone. Nose down. Pick somewhere flat.", Hud.Coral, 4); } else { f.Pull *= 0.52f; f.Watts *= 0.52f; woundTurn = side * 0.17f; Hud.Say((side < 0 ? "Left" : "Right") + " engine's gone. Hold her straight, climb gently, come round.", Hud.Coral, 5); } }; return;
            }
            if (day == 2) { int e = Luck() < 0.5f ? 0 : 1; var d = m.Way(e); var at = m.Mid - d * 1900 + new Vector3(d.z, 0, -d.x) * UnityEngine.Random.Range(-500f, 500f); at.y = 560; Fling(at, m.Yaw(e), 2, 0); flyFuel = 0; f.Power = 0; Hud.Say("Both quit. You've got height and you've got one try. Best speed's just into the green.", Hud.Coral, 5.5f); return; }
            var s = m; if (day == 5) { s = Strips().Find(x => x.Icon == "snow-capped-mountain") ?? Strips()[2]; if (small) Hud.Say(simPlane.Name + " on Mesa. Nobody's ever done that. That's what this is for.", Hud.Gold, 5); } o.Land = flyJob.Land = s; int end = EasyEnd(s); LineUp(s, end, day == 4 ? 1900 : 1500);
            if (day == 3) { var d = s.Way(end); float cross = Luck() < 0.5f ? -1 : 1, gust = 0; var side = new Vector3(d.z, 0, -d.x) * cross; o.Tick = dt => { gust = Mathf.PerlinNoise(o.T * 0.35f, 4.4f); oddWind = side * (6 + 8 * gust) - d * 2; airRough = 0.3f + gust * 0.3f; if (!f.OnGround) { flyShake = Mathf.Max(flyShake, 0.12f + 0.25f * gust); f.Bank += (Mathf.PerlinNoise(o.T * 1.9f, 9) - 0.5f) * dt * 34; } if (UnityEngine.Random.value < dt * 0.12f) Lightning(false); }; Hud.Say("Twenty-five knots across, gusting. Point her into it, straighten at the last second.", Hud.Gold, 5); }
            if (day == 4) { oddFog = 330; o.Tick = dt => { oddFog = Mathf.Lerp(330, 470, Mathf.PerlinNoise(o.T * 0.1f, 2)); }; Hud.Say("Follow the rings. If you don't see lights at two hundred feet, go round.", Hud.Gold, 5); }
        }

        /// The ground, or a tower, or a wing tip. The picture freezes, the lights come up.
        void SimCrash(string why)
        {
            if (veilHold || veilTo > 0) return; veilHold = true; Sfx("ui_error_004", 0.7f); Haptics.Hit(0.8f); flyer.Shake = 0; Hud.Say(why + " " + Pick("Again.", "Good thing it's a box.", "From the top.", "Nobody saw that."), Hud.Coral, 3); var o = odd; if (inCabin != null) BackToControls(); Through(() => { if (odd == o && InPlane) SimSet(); }, () => flyAir.Ready);
        }

        /// Down in one piece: what the instructor's screen says, and what your pilot took from it.
        void SimLanded(int score)
        {
            var o = odd; if (o == null || o.Down) return; o.Down = true; ShowScore(score, SimDays[o.Day].name, 0); var mate = SimMate(); string say = score >= 85 ? Pick("\"Do that in a real one and they'll name a drink after you.\"", "\"Textbook.\"") : score >= 60 ? "\"You'd have walked away from it.\"" : "\"You'd have walked away. The plane wouldn't.\""; GainXp(Skill.Driving, 15 + score / 4);
            if (mate != null) { simTaught.Add(mate.name); float was = mate.skill, hard = o.Day == 0 ? 0.12f : o.Day == 6 ? 0.34f : 0.26f; mate.skill = Mathf.Min(10, mate.skill + hard * (0.5f + score / 160f) * (mate.quirk == 3 ? 1.6f : 1) * (1.15f - mate.skill * 0.1f)); mate.mood = Mathf.Min(100, mate.mood + 4); say = mate.First + ": " + Pick("\"Okay. Okay. Now I know what that feels like.\"", "\"Can I have a go at that one?\"", "\"I'd have pulled up. I'd have been wrong.\"") + "  Skill " + was.ToString("0.0") + " to " + mate.skill.ToString("0.0"); }
            Hud.Say(say, score >= 60 ? Hud.Mint : Hud.Gold, 4.5f); Then(3.4f, () => { if (odd == o && InPlane) SimMore(); });
        }

        void SimMore() => Hud.OpenDial(simPlane.Name, new List<RadialDial.Item>
        {
            new RadialDial.Item { Label = "Again", Sub = "Same day, same trouble. Roughly.", Icon = "airplane-departure", Pick = () => Through(SimSet, () => flyAir.Ready) },
            new RadialDial.Item { Label = "Climb out", Sub = "The door's behind you.", Icon = "door", Pick = SimOut },
        }, new RadialDial.Options { Icon = "pilot", Text = "The legs hiss and settle.", MustPick = true });

        void SimOut()
        {
            if (odd == null || !odd.Sim) return; Through(() =>
            {
                odd.Down = true; LeavePlane(); TwinGone(); ParkingGarage.FootY = 0; You.Place(SimFoot, 270); ParkingGarage.FootY = 0; Rig.Focus = You.transform.position; Rig.Yaw = 270; Rig.Snap(); PlayClip(AirSounds.Clip("under_hiss"), 0.5f);
            }, () => fieldParts.Count == 0 || fieldParts.Exists(p => p.Name == "Hangar 1" && p.Root != null));
        }
    }
}
