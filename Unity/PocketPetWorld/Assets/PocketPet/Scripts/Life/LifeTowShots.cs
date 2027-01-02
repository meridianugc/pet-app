using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// The "tow" test tour: buys both trailers, backs up to one, hitches, loads, straps, tows, backs it round a corner,
    /// overloads a small truck, and looks at all of it. Writes what happened to tow-report.txt.
    public partial class Life
    {
        IEnumerator TowShots(System.Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "tow-report.txt"), log.ToString()); }
            void Check(string what, bool ok) { if (!ok) bad++; Note((ok ? "ok    " : "FAIL  ") + what); }
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; Rig.Snap(); }
            void Chase() { Rig.Mode = CameraRig.View.Chase; Rig.Walker = MyCar.transform; Rig.Yaw = 0; Rig.LookPitch = 14; Rig.TowBack = MyCar.Tow != null ? MyCar.Tow.K.Box ? 11.5f : 8.5f : 0; Rig.TowUp = MyCar.Tow != null ? MyCar.Tow.K.Box ? 2.8f : 1.8f : 0; Rig.Snap(); }
            int Named(string kit) => System.Array.FindIndex(Car.Lineup, m => m.Kit == kit);
            void PutCar(Vector3 at, float yaw) { MyCar.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); MyCar.Stop(); }
            IEnumerator Drive(float seconds, System.Action each, System.Func<bool> until = null)
            {
                Time.captureDeltaTime = 1 / 30f; Rig.Cam.enabled = false;
                for (float s = 0; s < seconds && InCar; s += Time.deltaTime) { each(); if (until != null && until()) break; yield return null; }
                Rig.Cam.enabled = true; Time.captureDeltaTime = 0;
            }
            void Pedals(float gas, float steer, bool brake) { Dash.ShotGas = gas; Dash.ShotSteer = steer; Dash.ShotBrake = brake; }
            bool Do(Trailer t, string id, string name = null) { TowActs(t); var th = t.Spots.Find(s => s.Id == id); if (th == null || th.Acts.Count == 0) { Note("  nothing to do at " + id); return false; } var a = name == null ? th.Acts[0] : th.Get(name); if (a == null) return false; a.OnDone(this); return true; }
            // Standing where a person would, is this what the big button offers?
            IEnumerator Offers(Trailer t, string id) { TowActs(t); var th = t.Spots.Find(s => s.Id == id); var at = th.Stand; at.y = 0; Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; You.Place(at, Quaternion.LookRotation(Flat(th.transform.position - at)).eulerAngles.y); Rig.Yaw = You.transform.eulerAngles.y; Rig.Snap(); yield return new WaitForSecondsRealtime(2); LookAround(); Check("standing at the " + th.Title.ToLower() + " it offers " + (reachNow != null ? reachNow.Title + ": " + (reachNow.Acts.Count > 0 ? reachNow.Acts[0].Name : "nothing") : "nothing"), reachNow == th); }
            string At(Trailer t) => t.A.ToString("0.0") + " yaw " + t.Yaw.ToString("0");

            Hud.CloseModal(); You.ResetAll(); Save.minute = 11 * 60; Save.money = 400000; Save.day = 9; if (!Save.carClaimed) { ClaimCar(); Hud.CloseModal(); }
            Rig.Bounds = Town.CamBounds; Rig.MaxDistanceOverride = 260; Traffic.Paused = true;
            You.Place(new Vector3(-372, 0, 78.5f), 290); yield return new WaitForSecondsRealtime(6);

            // ---------- The yard ----------
            Cam(new Vector3(-381, 1.5f, 85), 285, 15, 24); yield return snap("3900-yard", 3);
            var sale = Trailer.All.FindAll(t => t.ForSale); Check("two trailers for sale", sale.Count == 2);
            if (sale.Count < 2) { Note(bad + " FAILED"); yield break; }
            Cam(sale[0].P(0, 0.8f, 0), 60, 14, 9); yield return snap("3901-open", 2); Cam(sale[1].P(0, 1.2f, -1), 62, 10, 11); yield return snap("3902-enclosed", 2);
            TrailerDial(sale[0]); yield return snap("3903-buy", 1.5f); Hud.CloseMenu(); Hud.CloseModal();
            Check("nobody walks through one", !Town.Walkable(sale[0].P(0, 0, 0)) || Trailer.Stops(sale[0].P(3, 0, 0), sale[0].P(1.2f, 0, 0))); Check("the ramp lets you on", !Trailer.Stops(sale[0].P(0, 0, sale[0].K.Rear - 0.4f), sale[0].P(0, 0, sale[0].K.Rear + 0.1f)));
            var open = BuyTrailer(0, "#A51D22"); Check("bought the open one", open != null && Save.trailers.Count == 1); yield return Offers(sale[0], "trailersale"); yield return Offers(sale[1], "trailersale"); yield return Offers(open, "ramp");

            // ---------- Two cars: a Ranger to pull, a Supra to race ----------
            int truck = Named("bl-ranger"), race = Named("bl-supra"); Note("ranger " + truck + " supra " + race);
            OwnedCar Make(int i) => new OwnedCar { model = i, paint = Car.Lineup[i].Paint };
            Save.fleet.Clear(); Save.fleet.Add(Make(race)); Save.fleet.Add(Make(truck)); Save.fleet.Add(Make(Named("bl-maverick"))); Save.fleet.Add(Make(Named("bl-f250"))); RefreshFleet();
            void Take(string kit, Vector3 at, float yaw) { if (InCar) { MyCar.Stop(); ExitCar(); } int i = Save.fleet.FindIndex(o => o.model == Named(kit)); if (i >= 0) SwapTo(i, false, at, yaw); else PutCar(at, yaw); You.Place(at + Vector3.right * 2, 0); EnterCar(); }
            var c0 = open.CouplerAt; Take("bl-ranger", c0 + new Vector3(9, 0, 0.5f), 90); yield return null; yield return null; Chase(); Pedals(0, 0, false);

            // ---------- Back up to it on the pedals ----------
            yield return Drive(25, () => { float off = MyCar.Ball.z - open.CouplerAt.z, want = MyCar.Ball.x - open.CouplerAt.x; bool go = MyCar.Speed > -Mathf.Clamp(want * 0.5f, 0.5f, 1.5f); Pedals(0, Mathf.Clamp(off * 0.9f + Mathf.DeltaAngle(90, MyCar.transform.eulerAngles.y) * 0.06f, -1, 1), go); }, () => TowAction(out var say, out var on) && on != null && say.StartsWith("Drop") && Mathf.Abs(MyCar.Ball.x - open.CouplerAt.x) < 0.3f);
            Pedals(0, 0, false); yield return null; bool can = TowAction(out var text, out var act); Note("  ball " + MyCar.Ball.ToString("0.00") + " coupler " + open.CouplerAt.ToString("0.00") + " speed " + MyCar.Speed.ToString("0.00") + " says " + text); Check("backed up to the ball by the pedals", can && act != null);
            yield return snap("3904-at-the-ball", 1.5f); if (act == null) { PutCar(new Vector3(c0.x + MyCar.BallBack + 0.3f, 0, c0.z), 90); yield return null; TowAction(out text, out act); } act?.Invoke(); Check("hitched", MyCar.Tow == open);
            yield return new WaitForSecondsRealtime(1.5f); Cam(open.CouplerAt + Vector3.up * 0.5f, 205, 14, 4.2f); yield return snap("3905-hitched", 1);
            ExitCar(); Check("the truck is kept on the hitch", Save.carGarage == open.S.id && Save.carBay == 1); yield return Offers(open, "coupler"); Check("chains", Do(open, "coupler", "Clip the chains") && open.S.chains); yield return null; Cam(open.CouplerAt + Vector3.up * 0.5f, 198, 32, 3.0f); yield return snap("3906-chains", 1);

            // ---------- Load the Supra ----------
            Check("ramp", Do(open, "ramp") && open.S.ramp); for (float w0 = 0; w0 < 15 && !open.RampDown; w0 += Time.unscaledDeltaTime) yield return null; Check("ramp is down", open.RampDown);
            Take("bl-supra", open.P(0.3f, 0, open.RampEnd - 5), 90); yield return null; yield return null; Check("the truck stayed hitched in the fleet", open.Puller != null && open.Puller != MyCar && open.Puller.Tow == open);
            Chase(); yield return snap("3907-lined-up", 1); TowAction(out text, out act); Note("  behind the ramp it says " + text);
            yield return Drive(20, () => Pedals(MyCar.Speed < 1.8f ? 1 : 0, 0, false), () => open.Local(MyCar.transform.position).y > open.RampEnd + 1.2f); Pedals(0, 0, false); Cam(open.P(0, 0.8f, -2), 20, 8, 9); yield return snap("3908-on-the-ramp", 0.3f);
            yield return Drive(20, () => { float z = open.Local(MyCar.transform.position).y; Pedals(z < 0.1f && MyCar.Speed < 1.4f ? 1 : 0, 0, z > 0.0f && MyCar.Speed > 0.2f); }, () => open.Local(MyCar.transform.position).y > 0 && Mathf.Abs(MyCar.Speed) < 0.3f); Pedals(0, 0, false); MyCar.Stop(); yield return null;
            TowAction(out text, out act); Note("  on the deck it says " + text + ", at " + open.Local(MyCar.transform.position).ToString("0.00") + " height " + MyCar.transform.position.y.ToString("0.00")); Check("drove on", MyCar.OnDeck == open && open.WheelsOn(MyCar)); ExitCar(); Check("the car is kept on the deck", Save.carGarage == open.S.id && Save.carBay == 0 && open.Load == MyCar);
            Note("  you stand at " + You.transform.position.ToString("0.0") + " walkable " + Town.Walkable(You.transform.position)); for (int i = 0; i < 4; i++) yield return Offers(open, "strap" + i); for (int i = 0; i < 4; i++) Do(open, "strap" + i); Check("four straps", open.S.straps == 15); Do(open, "ramp"); yield return new WaitForSecondsRealtime(2);
            Cam(open.P(0, 0.8f, 0), 150, 16, 9); yield return snap("3909-strapped", 1); Cam(open.P(0.8f, 0.7f, 2), 140, 20, 3.5f); yield return snap("3910-strap-close", 1);
            Note("  weight " + open.Weight.ToString("0") + " tongue " + open.Tongue.ToString("0.0") + " sways from " + (open.SwaySpeed(open.Puller) * 2.237f).ToString("0") + " mph");

            // ---------- Save, load ----------
            string json = JsonUtility.ToJson(Save); Check("trailer is in the save", json.Contains("\"trailers\":[{")); TrailersOut(); RefreshFleet(); var mine = MyCar; TowMind(mine, Save.carGarage, Save.carBay); yield return null; yield return null; open = Trailer.ById(Trailer.FirstId);
            Check("all back after a restart", open != null && open.Puller != null && open.Load == mine && open.S.straps == 15 && open.S.chains); open.ShowStraps();

            // ---------- On the road ----------
            int ti = Save.fleet.FindIndex(o => o.garage == open.S.id && o.bay == 1); Check("the truck is found", ti >= 0); TakeFromGarage(ti); yield return null; yield return null; Check("driving with it on", InCar && MyCar.Tow == open && open.Load != null); Chase();
            MyCar.Bumped += v => Note("  bump " + v.ToString("0.0") + " truck " + MyCar.transform.position.ToString("0.0") + " trailer " + At(open));
            yield return Drive(12, () => Pedals(MyCar.Speed < 7 ? 1 : 0, 0, false), () => MyCar.transform.position.x > -300); Check("pulls out of the yard", MyCar.transform.position.x > -345); Note("  truck " + MyCar.transform.position.ToString("0.0") + " trailer " + At(open)); yield return snap("3911-pulling-out", 0.3f);
            // Straight and fast on the strip: how long to 60 with and without, and back to nothing.
            IEnumerator Sprint(string what, float top)
            {
PutCar(new Vector3(Town.StripX + Town.StripLane, 0, Town.StripStart + 4), 0); yield return null; yield return null;
                float clock = 0, most = 0, told = 1; var from = MyCar.transform.position; yield return Drive(40, () => { Pedals(1, 0, false); clock += Time.deltaTime; if (clock > told) { told += 4; if (MyCar.Speed < 2) Note("    at " + MyCar.transform.position.ToString("0.00") + " speed " + MyCar.Speed.ToString("0.00") + " gas " + MyCar.Throttle.ToString("0.0") + " brake " + MyCar.Brake.ToString("0.0") + " hit " + MyCar.HitMine.ToString("0.0") + " " + (MyCar.Tow != null ? MyCar.Tow.Held + " touched " + MyCar.Tow.Shell.Against + " ramp " + MyCar.Tow.S.ramp + " straps " + MyCar.Tow.S.straps : "")); } if (MyCar.Tow != null) most = Mathf.Max(most, Mathf.Abs(MyCar.Tow.Swing)); }, () => MyCar.Speed > top || (MyCar.transform.position - from).magnitude > 480);
                float v = MyCar.Speed, got = clock; var b = MyCar.transform.position; clock = 0; Pedals(0, 0, true); yield return Drive(20, () => { Pedals(0, 0, MyCar.Speed > 0.3f); clock += Time.deltaTime; }, () => MyCar.Speed < 0.4f); Pedals(0, 0, false); MyCar.Stop();
                Note("  " + what + ": " + (v * 2.237f).ToString("0") + " mph after " + got.ToString("0.0") + " s, stops in " + (MyCar.transform.position - b).magnitude.ToString("0") + " m, most sway " + most.ToString("0.0"));
            }
            yield return Sprint("Ranger, Supra on the open trailer", 24); Chase(); yield return snap("3912-rolling", 0.3f);

            // ---------- Backing it round, the easy way ----------
            PutCar(new Vector3(Town.StripX - 4, 0, 760), 0); yield return null; yield return null; yield return Drive(6, () => Pedals(MyCar.Speed < 5 ? 1 : 0, 0, false)); float y0 = open.Yaw; yield return Drive(3.5f, () => Pedals(0, 1, MyCar.Speed > -2.4f)); float turned = Mathf.DeltaAngle(y0, open.Yaw); Note("  thumb right for 3.5 s: trailer turned " + turned.ToString("0") + ", folded " + Mathf.DeltaAngle(MyCar.transform.eulerAngles.y, open.Yaw).ToString("0")); Check("the trailer swings the way you push, no jackknife", Mathf.Abs(turned) > 12 && Mathf.Abs(Mathf.DeltaAngle(MyCar.transform.eulerAngles.y, open.Yaw)) < 50); yield return snap("3913-backing", 0.2f);
            yield return Drive(7, () => Pedals(0, 0, MyCar.Speed > -2.4f)); float fold = Mathf.DeltaAngle(MyCar.transform.eulerAngles.y, open.Yaw); Note("  let go: folded " + fold.ToString("0")); Check("it straightens when you let go", Mathf.Abs(fold) < 8); Pedals(0, 0, false); MyCar.Stop();

            // ---------- Too much for it ----------
            Save.fleet.ForEach(o => { if (o.garage == open.S.id && o.bay == 1) o.garage = 0; }); ExitCar(); DropHitch(open, true); Take("bl-maverick", MyCar.transform.position, MyCar.transform.eulerAngles.y); yield return null; PutCar(open.CouplerAt + open.Root.forward * MyCar.BallBack, open.Yaw); yield return null; HitchUp(open); open.S.chains = true; Check("a Maverick takes it too", MyCar.Tow == open); yield return new WaitForSecondsRealtime(1); Cam(MyCar.transform.position + Vector3.up, MyCar.transform.eulerAngles.y + 90, 6, 13); yield return snap("3914-squat", 1); yield return Sprint("Maverick, Supra on the open trailer", 24);

            // ---------- The enclosed one behind the F-250 ----------
            MyCar.Stop(); ExitCar(); DropHitch(open, true); open.A = new Vector3(-364, 0, 80); open.Yaw = 90; open.Note(); var box = BuyTrailer(1, "#15171B"); Check("bought the enclosed one", box != null); if (box != null)
            {
                Take("bl-f250", box.CouplerAt + new Vector3(3, 0, 0), 90); yield return null; PutCar(box.CouplerAt + box.Root.forward * MyCar.BallBack, box.Yaw); yield return null; HitchUp(box); ExitCar(); Do(box, "coupler", "Clip the chains"); Do(box, "ramp"); yield return new WaitForSecondsRealtime(2);
                Cam(box.P(0, 1.1f, -2.5f), 62, 8, 8); yield return snap("3915-enclosed-open", 1);
                foreach (var o in Save.fleet) if (o.model == race) o.garage = 0; if (open.Load != null) { open.LetOff(open.Load); } RefreshFleet(); Take("bl-supra", box.P(0, 0, box.RampEnd - 4), 90); yield return null; yield return null; bool w = TowAction(out text, out act); Note("  behind the box it says " + text); Check("the winch is offered", w && act != null); act?.Invoke(); yield return Drive(20, () => Pedals(0, 0, false)); yield return null;
                Check("winched on and parked", !InCar && box.Load == MyCar); Note("  Supra at " + box.Local(MyCar.transform.position).ToString("0.00") + " height " + MyCar.transform.position.y.ToString("0.00")); yield return Offers(box, "strapR"); yield return Offers(box, "strapF"); Do(box, "strapR"); Do(box, "strapF"); yield return Offers(box, "ramp"); Check("four straps in the box", box.S.straps == 15); Cam(box.P(0, 1.1f, -3), 75, 6, 6); yield return snap("3916-inside", 1);
                You.Place(box.P(0.9f, 0, box.RampEnd + 0.3f), box.Yaw); Do(box, "ramp"); yield return new WaitForSecondsRealtime(2); Cam(box.P(0, 1.3f, 2), 200, 9, 15); yield return snap("3917-closed-up", 1);
                int f = Save.fleet.FindIndex(o => o.garage == box.S.id && o.bay == 1); TakeFromGarage(f); yield return null; yield return null; Check("driving the F-250", InCar && MyCar.Tow == box); yield return Sprint("F-250, Supra in the enclosed trailer", 27); Chase(); yield return snap("3918-behind", 0.5f); Cam(MyCar.transform.position - MyCar.transform.forward * 4 + Vector3.up, MyCar.transform.eulerAngles.y + 145, 8, 19); yield return snap("3919-rig", 1);
            }
            Pedals(-1, 0, false); Traffic.Paused = false; Note(bad == 0 ? "ALL GOOD" : bad + " FAILED");
        }
    }
}
