using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "trade" (shots 2560-2599): freight beside the planes, the night side loaded through the dials, Agent Calder, customs and
    /// the dog, rivals on the map, and the tower with a partner in it, from both ends of the radio.
    public partial class Life
    {
        IEnumerator TradeShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0; void Note(string x) { log.AppendLine(x); File.WriteAllText(Path.Combine(folder, "trade-report.txt"), log.ToString()); } void Check(bool ok, string x) { if (!ok) bad++; Note((ok ? "PASS " : "FAIL ") + x); }
            var said = new HashSet<string>(); void Hear(string text, string trace, LogType type) { if (type == LogType.Exception && said.Add(text)) Check(false, "broke: " + text + " " + trace.Split('\n')[0]); } Application.logMessageReceived += Hear;
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); SetSpeed(1); Save.wanted = 0; Save.heat = 0; Save.money = 40000000; Save.day = 23; Save.minute = 11 * 60; Weather.Force = 0; Rig.Bounds = Town.CamBounds; Save.planes.Clear(); stoodFor = null; flyStick = () => Vector2.zero;
            IEnumerator Until(Func<bool> done, float most) => TourWait(done, most);
            IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }
            IEnumerator Clear() { yield return Until(() => veil <= 0 && veilTo <= 0, 60); }
            bool Take(string label) { var d = Hud.Dial; var it = d != null ? d.Find(label) : null; if (it == null || !it.Enabled) { Check(false, "no choice \"" + label + "\" on " + (d != null ? d.Title : "a dial that isn't there")); return false; } d.Close(); it.Pick?.Invoke(); return true; }
            OwnedPlane Get(string id) { var s = AirSpec.Of(id); var p = new OwnedPlane { id = id, tail = "N" + (110 + Save.planes.Count * 37) + "NT", since = Save.day, stand = FleetFree(s), fuel = 1 }; var home = HomeOf(p); p.At = home.at; p.yaw = home.yaw; Save.planes.Add(p); return p; }
            IEnumerator Beside(OwnedPlane p) { You.gameObject.SetActive(true); You.Place(p.At + Quaternion.Euler(0, p.yaw, 0) * new Vector3(-p.Spec.Half - 6, 0, p.Spec.NoseD), 0); Rig.Snap(); stoodDue = 0; yield return Until(() => stood.Exists(x => x.Own == p && x.Up), 60); Check(stood.Exists(x => x.Own == p && x.Up), p.id + ": standing at home"); }
            IEnumerator Eye(string name, Vector3 at, Vector3 to, float fov = 60) { Hud.Root.gameObject.SetActive(false); Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; for (int i = 0; i < 6; i++) { Rig.Focus = at; Rig.Cam.transform.SetPositionAndRotation(at, Quaternion.LookRotation(to - at)); Rig.Cam.fieldOfView = fov; yield return null; } yield return snap(name, 0.1f); Hud.Root.gameObject.SetActive(true); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; }
            int Tris(Transform on) { int n = 0; foreach (var m in on.GetComponentsInChildren<MeshFilter>()) if (m.sharedMesh != null) for (int i = 0; i < m.sharedMesh.subMeshCount; i++) n += (int)m.sharedMesh.GetIndexCount(i) / 3; return n; }

            // ---------- Freight you can see ----------
            var jet = Get("737"); You.Place(jet.At + new Vector3(0, 0, 30), 0); var a = Air; a.Applicants(true); var ny = a.Open(AirWorld.Of("MPL"), AirWorld.Of("JFK"), Save.day); var tokyo = a.Open(AirWorld.Of("MPL"), AirWorld.Of("LAX"), Save.day); a.Add(jet, ny); a.Staff(jet); jet.trip = null; yield return Beside(jet); var st = stood.Find(x => x.Own == jet); if (st == null) { Note(bad + " FAILED"); yield break; }
            float saved = (float)a.A.clock; var spot = PalletSpot(st.S, 1); Vector3 W(float x, float y, float z) => st.At + Quaternion.Euler(0, st.Yaw, 0) * new Vector3(x, y, z); a.A.loads.Clear(); a.A.loads.Add(new AirLoad { id = 901, tons = 2, all = 2, pay = 5200, what = "bicycles", who = "Greta", port = "JFK", icon = "package", due = a.A.clock + 5000 }); yield return Until(() => st.Freight == 1, 8); Check(st.Freight == 1, "a pallet came for the people's freight"); a.A.loads.Clear(); yield return Until(() => st.Freight == 0, 8); Check(st.Freight == 0, "and it went when they changed their mind");

            // ---------- Something of yours ----------
            for (int i = 0; i < Save.dealStock.Length; i++) Save.dealStock[i] = 200; PlaneDial(st); yield return null; if (Take("Something of yours")) { yield return snap("2560-what-goes-in", 0.6f); Take(Goods[0].name); yield return null; yield return snap("2561-under-what", 0.6f); Take(Airline.Covers[0].name); yield return null; yield return snap("2562-how-much", 0.6f); Take("Half the pallet"); yield return Frames(3); }
            Check(jet.hid > 0 && Save.dealStock[0] == 200 - jet.hid, jet.hid + " went into the hold, out of the stash"); Check(st.Freight == 1, "and there's a pallet beside her"); PlaneDial(st); yield return null; Take("Take it back out"); yield return Frames(3); Check(jet.hid == 0 && Save.dealStock[0] == 200 && st.Freight == 0, "it comes back out again");
            jet.hid = 10; for (int c = 0; c < Airline.Covers.Length; c++) { jet.hidCover = c; FreightChanged(jet); yield return null; var at = W(spot.center.x, 0.6f, spot.center.y); yield return Eye("256" + (3 + c) + "-under-" + Airline.Covers[c].name.ToLowerInvariant().Replace(" ", "-"), at + Quaternion.Euler(0, st.Yaw, 0) * new Vector3(2.4f, 1.1f, 1.5f), at, 50); } Note("  the last pallet: " + Tris(st.Bits.Find("Pallets")) + " triangles");
            Check(!Town.Walkable(W(spot.center.x, 0, spot.center.y)), "you can't walk through it"); jet.hid = 0; a.A.loads.Add(new AirLoad { id = 902, tons = 5, all = 5, pay = 5200, what = "bicycles", who = "Greta", port = "JFK", icon = "package", due = a.A.clock + 5000 }); FreightChanged(jet); yield return null; yield return Eye("2569-freight-waiting", W(st.S.Half + 12, 2.2f, st.S.Z(st.S.Length * 0.35f)), W(0, 1.6f, st.S.Z(st.S.Length * 0.6f)), 62); a.A.loads.Clear(); FreightChanged(jet); yield return null; Check(Town.Walkable(W(spot.center.x, 0, spot.center.y)), "the ground's clear again");

            // ---------- Sold, or not ----------
            int dirty = Save.dirty; jet.hid = 20; a.Night(jet, 9000); Check(Save.dirty > dirty, "sold for cash you can't bank"); jet.hid = 0; float heat = Save.heat; a.Busted(jet, false); Check(Save.heat > heat && jet.shopDay > Save.day, "caught: the heat's up and she's kept until day " + jet.shopDay); jet.shopDay = 0; Save.heat = 0; Save.wanted = 0;

            // ---------- Agent Calder ----------
            a.A.eye = 70; calderShot = true; calderDay = -1; You.Place(W(-st.S.Half - 20, 0, 0), 0); yield return Until(() => calder != null, 10); Check(calder != null, "she's standing by the plane"); if (calder != null) { var at = calder.transform.position; You.Place(at + Quaternion.Euler(0, st.Yaw, 0) * new Vector3(-2, 0, 0), st.Yaw + 90); yield return Frames(5); yield return Eye("2570-agent-calder", at + Quaternion.Euler(0, st.Yaw, 0) * new Vector3(-2.6f, 1.65f, 1.4f), at + Vector3.up * 1.35f, 52); CalderDial(); yield return snap("2571-talk-to-her", 0.6f); float eye = a.A.eye; Take("Look inside"); yield return null; Check(a.A.eye < eye, "a clean hold calms her down: " + eye + " to " + a.A.eye); yield return Until(() => calder == null, 20); Check(calder == null, "and she goes"); } calderShot = false; a.A.eye = 0;

            // ---------- Customs ----------
            You.Place(W(st.S.Half + 9, 0, st.S.NoseD * 0.2f), 0); StampCome(st); yield return Until(() => stampT > 8, 30); Check(stamp != null, "an officer and a dog"); if (stamp != null) { var at = stampMan.transform.position; yield return Eye("2572-customs", at + Quaternion.Euler(0, st.Yaw, 0) * new Vector3(4.5f, 1.7f, 2.5f), at + Vector3.up * 0.9f, 55); yield return Until(() => stamp == null, 70); Check(stamp == null, "they went home"); }

            // ---------- Rivals ----------
            a.A.foes.Clear(); a.A.foes.Add(new AirFoe { route = ny.id, who = 0, price = 0.8f }); a.A.foes.Add(new AirFoe { route = tokyo.id, who = 2, price = 1.1f }); a.A.loads.Add(new AirLoad { id = 903, tons = 3, all = 3, pay = 5400, what = "tulip bulbs", who = "Greta", port = "JFK", icon = "tulip", due = a.A.clock + 3000 }); OpenAirMap(); yield return snap("2573-rivals-on-the-map", 0.8f); OpenAirRoute(ny); yield return snap("2574-somebody-elses-price", 0.8f); Hud.CloseModal(); a.A.foes.Clear(); a.A.loads.Clear();

            // ---------- Your partner flies, you talk ----------
            You.Place(Town.FieldStand, 0); BuyBiz("eastgate"); Hud.CloseModal(); Save.fieldTier = 3; ApplyField(); FieldTick(); Heard("H|Jess|Casual2_Female|2|4|3|1|0|0|1|1"); string Fly(Vector3 p, float yaw, string id = "737", string body = "#F4F5F7", string fin = "#5E3FA8") => "S|town|0|0|0|0|1|idle|0|0|1|303|" + F(p.x) + "|" + F(p.z) + "|" + F(yaw) + "|" + F(p.y) + "|-2|0|2000|" + id + "|" + body + "|" + fin + "|#29B6C9|#F0F1F3";
            You.Place(AtcSit, 100); ParkingGarage.FootY = TowerHigh + 0.45f; Rig.Snap(); Save.tower = new TowerJob { rank = 3, taught = true }; AtcSitDown(true, 3); yield return Until(() => shift != null && shift.Ready && veil <= 0 && veilTo <= 0, 120); Check(shift != null && shift.Ready, "in the chair"); if (shift != null)
            {
                shift.Sky.Events = false; atcHands = (x, dt) => x.Sky.Assist(dt); int i = TalkStrip(out int end); var s = Strips()[i]; var d = s.Way(end); var over = new Vector3(d.z, 0, -d.x); float glide = Mathf.Tan(s.Glide[end] * Mathf.Deg2Rad); Vector3 On(float away, float side, float high) => s.Aim(end) - d * away + over * side + Vector3.up * (away * glide + high); Check(Vector3.Dot(d, shift.Sky.F.Land.Way) > 0.99f, "the cross points at runway " + shift.Sky.F.Land.Name + " of " + s.Name);
                IEnumerator Bring(float from, float to, float side, float high, float seconds) { for (float t = 0; t < seconds; t += 0.1f) { Heard(Fly(On(Mathf.Lerp(from, to, t / seconds), side, high), s.Yaw(end))); float w = Time.time; while (Time.time - w < 0.1f) yield return null; } }
                yield return Bring(3600, 3300, 260, 60, 3); Check(MateUp && MateHigh, "they're on the radar"); Check(mateSky != null && mateSky.Big && mateSky.Air.S.Id == "737", "in the plane they really fly: " + mateSky?.Air?.S.Id); Check(talkTag.gameObject.activeSelf && talkLand.gameObject.activeSelf && !talkBox.gameObject.activeSelf, "their tag is up, and you can clear them"); AtcFace(matePlane.position); yield return Bring(3300, 3200, 260, 60, 1); yield return snap("2575-jess-on-the-radar", 0);
                Heard("W|a|blind"); Check(mateBlind, "they asked to be talked down"); TalkGive("land"); Check(mateClear && talkOut == "W|o|land", "cleared, and it went out"); yield return Bring(2600, 2500, 200, 50, 2); Check(talkBox.gameObject.activeSelf && talkOff.x > 0.3f && talkOff.y > 0.2f, "the cross says right of it and high: " + talkOff); yield return snap("2576-talk-them-down", 0); TalkGive("left"); Check(talkOut == "W|o|left", "a little left"); yield return Bring(1500, 1300, 0, 0, 2.5f); Check(talkOff.magnitude < 0.34f, "right on it: " + talkOff); Check(TalkHolds(shift.Sky.F.Land), "nobody else gets the runway"); AtcFace(matePlane.position); shift.Fov = shift.FovTo = 30; yield return Bring(1300, 900, 0, 0, 2); yield return snap("2577-coming-home", 0); int cash = Save.money; Heard("W|down|92"); Check(Save.money > cash && !mateClear, "paid together: $" + (Save.money - cash)); cash = Save.money; Heard("W|down|92"); Check(Save.money == cash, "but only once");
                Heard(Fly(s.Aim(end) + d * 300, s.Yaw(end), "nothing", "red", "#12")); yield return Frames(3); Check(mateSky != null, "a plane it doesn't know still shows"); bool heldOff = shift.Sky.Most <= 12; atcHands = null; AtcUp(); yield return Until(() => shift == null && veil <= 0 && veilTo <= 0, 60); Check(shift == null && talkOut == "W|off", "out of the chair, and they know");
            }
            Heard("S|town|0|0|0|0|1|idle|0|0|1|-1|0|0|0"); yield return Frames(3);

            // ---------- You fly, they talk ----------
            ParkingGarage.FootY = 0; You.Place(fieldPark + new Vector3(-3, 0, 0), 0); yield return Frames(6); BoardPlane(); yield return Frames(4); Check(InPlane, "in the plane"); if (InPlane)
            {
                int k = Strips().FindIndex(x => Mathf.Min((x.A - new Vector3(1728, 0, 664)).magnitude, (x.B - new Vector3(1728, 0, 664)).magnitude) < 300); if (k < 0) k = 1; Heard("W|on|" + k + "|0|36"); yield return Frames(3); Check(towerMate != null && talkMic != null && talkMic.gameObject.activeSelf, "a microphone, because somebody you know is up there"); var s = Strips()[k]; var d = s.Way(0); var f = flyer; void Put(float away) { f.Pos = s.Aim(0) - d * away + Vector3.up * (away * Mathf.Tan(s.Glide[0] * Mathf.Deg2Rad)); f.Yaw = s.Yaw(0); f.V = 36; f.Lever = f.Power = 0.5f; f.Gamma = 0; f.Pitch = 2; f.Bank = 0; f.OnGround = false; f.Stalled = false; flyAloft = 30; flyCamYaw = f.Yaw; }
                Put(2400); yield return Frames(3); TalkDial(); yield return snap("2578-the-microphone", 0.5f); Put(2400); Take("Talk me down"); Check(talkBlind && oddFog > 0 && talkOut == "W|a|blind", "fog up to the glass, and they've been asked"); yield return Frames(4); Heard("W|o|land"); Check(talkClear && flyGo == k, "cleared, and the arrow points there"); yield return Frames(2); Put(700); yield return Frames(4); yield return snap("2579-nothing-but-fog", 0); Heard("W|o|left"); yield return snap("2580-a-little-left", 0); int cash = Save.money; TalkLanded(s, 88); Check(Save.money > cash && oddFog == 0 && talkOut == "W|down|88", "down through it, together: $" + (Save.money - cash)); Put(1500); Heard("W|off"); yield return Frames(3); Check(towerMate == null && !talkMic.gameObject.activeSelf, "and the microphone goes when they do"); LeavePlane(true); yield return Clear();
            }
            Heard("W|o"); Heard("W|on|99|0|36"); Heard("W"); Check(towerMate == null, "nonsense on the radio does nothing"); DropMate(); flyStick = null; Application.logMessageReceived -= Hear; Note(bad == 0 ? "ALL PASS" : bad + " FAILED");
        }
    }
}
