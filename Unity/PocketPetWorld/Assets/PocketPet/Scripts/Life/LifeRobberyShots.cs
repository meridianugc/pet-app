using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tours "robbery" (pictures 1460-1489) and "eyesrobbery" (1490-1509, through your own eyes): every kind of
    /// clerk, mugging on the sidewalk, picking pockets well and badly, things found, and the pawn shop.
    /// Report: robbery-report.txt.
    public partial class Life
    {
        IEnumerator RobberyShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0; bool eyes = OnlyShots == "eyesrobbery"; int n0 = eyes ? 1490 : 1460;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "robbery-report.txt"), log.ToString()); }
            void Check(string what, bool ok, string more = "") { if (!ok) bad++; Note((ok ? "PASS  " : "FAIL  ") + what + "  (" + more + ")"); }
            var errors = new List<string>();
            Application.LogCallback hook = (msg, stack, type) => { if (type == LogType.Exception || type == LogType.Error) if (errors.Count < 40) errors.Add(type + ": " + msg + "\n" + stack); };
            Application.logMessageReceived += hook;
            bool aim = false;
            void Hold() { Save.hp = 100; if (aim) { lastShotAt = Time.time; aimOn = true; } }
            int drawn = Rig.Cam.cullingMask; Rig.Cam.cullingMask = 0;      // the town is only drawn for the pictures: many times faster on the test machine
            IEnumerator Play(float seconds) { float end = Time.time + seconds; while (Time.time < end) { Hold(); yield return null; } }
            IEnumerator Until(Func<bool> done, float seconds) { float end = Time.time + seconds; while (Time.time < end && !done()) { Hold(); yield return null; } }
            IEnumerator Still(string name) { Time.timeScale = 0; Rig.Cam.cullingMask = drawn; yield return null; yield return null; yield return snap(name, 0); Rig.Cam.cullingMask = 0; Time.timeScale = 1; }
            void Look(Vector3 eye, Vector3 at, float fov) { Rig.Mode = CameraRig.View.Scope; Rig.Cam.fieldOfView = fov; Rig.Cam.nearClipPlane = 0.05f; Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye)); }
            void Back(float yaw) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.ShoulderFrom(yaw); Rig.Snap(); }
            void Face(Avatar a) { var to = Flat(a.transform.position - You.transform.position); float yaw = Quaternion.LookRotation(to).eulerAngles.y; You.transform.rotation = Quaternion.Euler(0, yaw, 0); Back(yaw); }
            void Stand(Vector3 p, float yaw) { LeaveCover(); You.ResetAll(); You.Place(p, yaw); Back(yaw); }
            void Empty(float reach) { foreach (var a in UnityEngine.Object.FindObjectsByType<Avatar>(FindObjectsSortMode.None)) if (a != You.Look && !a.Limp && (a.transform.position - You.transform.position).sqrMagnitude < reach * reach) a.gameObject.SetActive(false); }
            var made = new List<Avatar>();
            Avatar Man(Vector3 at, float yaw, int look) { var a = Avatar.Spawn(Town.transform, look % 2 == 0 ? "Casual_Male" : "Casual2_Female", 1 + look % 4, look % 6, look * 3 % 8, look % 5, "Test person"); a.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); a.Play("idle", false, true); made.Add(a); return a; }
            void Clean()
            {
                foreach (var b in brawls.ToArray()) Release(b, Scared.Doing.Watch, 0); brawls.Clear(); collar = null; Mine.Take(null); foreach (var c in cornered.ToArray()) Uncorner(c, Scared.Doing.Watch, 0); cornered.Clear(); ClearFoes();
                foreach (var h in Haul.Live.ToArray()) Destroy(h.gameObject); foreach (var a in made) if (a != null) Destroy(a.gameObject); made.Clear(); threatened = null; Save.wanted = 0; stickCallAt = -1; fistsOn = false; pickHeld = false;
            }
            void Gun(bool on) { aim = on; gunOut = on; knifeOut = false; if (on) { lastShotAt = Time.time; aimOn = true; } else { aimOn = false; aimHeld = false; } }

            Time.captureDeltaTime = 1 / 30f; Hud.CloseModal(); Hud.CloseMenu(); if (InCar) ExitCar(); You.ResetAll(); SetSpeed(1);
            Save.day = 10; Save.minute = 15 * 60; Save.hp = 100; Save.wanted = 0; Save.dealOn = true; Save.guns = new List<int> { 0 }; Save.gun = 0; Save.ammo = new[] { 900, 900, 300, 900 }; Save.robbed.Clear(); Save.robbedDay.Clear();
            for (int i = 0; i < Save.loot.Length; i++) Save.loot[i] = 0; CameraRig.ThirdPerson = !eyes; Rig.Bounds = Town.CamBounds;
            Vector3 street = new Vector3(-22, 0, -60.6f); Stand(street, 90); yield return Play(3); Empty(30);

            // What each thing looks like, on the sidewalk.
            if (!eyes)
            {
                for (int i = 0; i < Haul.All.Length; i++) { var h = Haul.Make(Town.transform, Haul.All[i].Key, street + new Vector3(2 + i % 6 * 0.75f, 0.02f, i < 6 ? -0.5f : 1.0f), 180); h.House = this; }
                yield return Play(0.2f); Look(street + new Vector3(3.9f, 1.9f, -2.7f), street + new Vector3(3.9f, 0.2f, 0.3f), 58); yield return Still("1460-things"); Look(street + new Vector3(3.2f, 0.75f, -1.7f), street + new Vector3(3.2f, 0.05f, -0.5f), 48); yield return Still("1460-things-close"); Back(90); Clean();
            }

            // A clerk of every kind, across the counter.
            var kinds = new[] { Cornered.Kind.Calm, Cornered.Kind.Shaky, Cornered.Kind.Stubborn, Cornered.Kind.Button, Cornered.Kind.Shotgun };
            var shops = new[] { "coffee", "pawn", "flowers", "bank" }; int at = 0; Keeper till = null;
            foreach (var id in shops)
            {
                Clean(); Gun(false); if (Ceo.Def(id) == null) { Note("no shop called " + id); continue; }
                EnterBiz(id); yield return Play(1.2f); till = ShopIn.GetComponentInChildren<Keeper>(true); Check(id + " has somebody behind the till", till != null); if (till == null) { LeaveBiz(); yield return Play(0.5f); continue; }
                Check(id + ": a gun is allowed in here", ShopFight);
                var who = till.GetComponent<Avatar>(); var spot = who.transform.position; float turn = who.transform.eulerAngles.y;
                foreach (var kind in id == "coffee" ? kinds : new[] { kinds[at++ % 2 == 0 ? 0 : 1] })
                {
                    Clean(); who.transform.SetPositionAndRotation(spot, Quaternion.Euler(0, turn, 0)); if (Scared.On(who)) { yield return Play(1); }
                    // In front of them, where a customer stands.
                    var f = spot + Quaternion.Euler(0, turn, 0) * new Vector3(0, 0, 2.3f); f.y = ShopIn.Entry.y; You.ResetAll(); You.transform.position = f; Face(who); Gun(true); yield return Play(0.2f); Face(who); Corner(who, kind); var c = cornered.Find(x => x.Who == who); if (c == null) { Check(kind + " starts", false); continue; }
                    float dirty = Save.dirty; yield return Play(1.5f); string tag = (n0 + 1) + "-" + id + "-" + kind.ToString().ToLower();
                    yield return Still(tag + "-a"); if (!eyes) { var mid = (f + spot) / 2; Look(mid + Quaternion.Euler(0, turn + 90, 0) * new Vector3(0, 1.75f, 2.4f), mid + Vector3.up * 1.15f, 55); yield return Still(tag + "-side"); Face(who); }
                    if (kind == Cornered.Kind.Shotgun)
                    {
                        yield return Until(() => foes.Exists(x => x.Shop), 6); Check("the shotgun comes up", foes.Exists(x => x.Shop), foes.Count + " foes"); yield return Play(0.4f); yield return Still(tag + "-up"); ClearFoes(); break;
                    }
                    if (kind == Cornered.Kind.Stubborn) { yield return Until(() => c.Now == Cornered.Do.Refuse, 4); Check("one of them says no", c.Now == Cornered.Do.Refuse); yield return Still(tag + "-no"); firedAt = Time.time; }
                    yield return Until(() => c.Gave, 14); Check(id + ", " + kind + ": hands it over", c.Gave, c.Now + ", $" + c.Cash); yield return Play(0.5f); yield return Still(tag + "-money"); 
                    var bag = Haul.Live.Find(h => h.Kind.Key == "bag"); if (bag != null) { var p = bag.transform.position; if (!eyes) { Look(p + Flat(You.transform.position - p).normalized * 1.3f + Vector3.up * 0.7f, p + Vector3.up * 0.1f, 45); yield return Still(tag + "-bag"); Face(who); } var to = Flat(p); You.transform.position = new Vector3(to.x, f.y, to.z) + Flat(You.transform.position - p).normalized * 0.7f; yield return Play(1.2f); }
                    Check(id + ", " + kind + ": the money is yours", Save.dirty > dirty, "+$" + (Save.dirty - dirty));
                    if (kind == Cornered.Kind.Button) Check("the police are on their way", stickCallAt > 0 || Save.wanted > 0, stickCallAt.ToString("0") + " at " + Time.time.ToString("0"));
                }
                Clean(); Gun(false); LeaveBiz(); yield return Play(0.6f); Empty(30);
            }
            Stand(street, 90); yield return Play(0.5f); Empty(30);

            // On the sidewalk.
            foreach (var kind in new[] { Cornered.Kind.Calm, Cornered.Kind.Runner, Cornered.Kind.Fighter, Cornered.Kind.Armed })
            {
                Clean(); Stand(street, 90); var a = Man(street + new Vector3(2.6f, 0, 0), 270, 2 + (int)kind); yield return Play(0.4f); Empty(0); Gun(true); yield return Play(0.2f); Corner(a, kind); var c = cornered.Find(x => x.Who == a); yield return Play(1.25f); string tag = (n0 + 8) + "-mug-" + kind.ToString().ToLower(); yield return Still(tag);
                if (kind == Cornered.Kind.Calm) { yield return Until(() => c.Gave, 6); Check("they give you their wallet", c.Gave); yield return Play(0.3f); if (!eyes) { Look(street + new Vector3(1.3f, 1.4f, -2.2f), street + new Vector3(1.6f, 0.7f, 0), 55); yield return Still(tag + "-wallet"); Back(90); } }
                if (kind == Cornered.Kind.Runner) { yield return Until(() => !cornered.Contains(c) && Scared.On(a), 3); Check("this one runs", !cornered.Contains(c) && Scared.On(a)); yield return Play(0.6f); yield return Still(tag + "-gone"); } if (kind == Cornered.Kind.Fighter) Check("this one swings", BrawlOf(a) != null); if (kind == Cornered.Kind.Armed) { yield return Until(() => foes.Count > 0, 3); Check("this one has a gun too", foes.Count > 0); yield return Play(0.4f); yield return Still(tag + "-gun"); }
            }

            // Pockets: from behind, walking with them, and done badly.
            {
                Clean(); Gun(false); Stand(street, 90); var a = Man(street + new Vector3(1.0f, 0, 0), 90, 6); picked.Clear(); yield return Play(0.5f); Check("their pocket shows", mark == a, mark == null ? "nobody" : markHas); yield return Still((n0 + 12) + "-the-mark");
                float before = Save.dirty; int had = 0; foreach (int n in Save.loot) had += n; int picks = Save.picks; pickHeld = true; yield return Play(0.45f); yield return Still((n0 + 13) + "-hand-in"); if (!eyes) { Look(street + new Vector3(0.5f, 1.35f, -1.7f), street + new Vector3(0.55f, 1.0f, 0), 45); yield return Still((n0 + 13) + "-hand-in-side"); Back(90); } yield return Until(() => Save.picks > picks || BrawlOf(a) != null, 5); pickHeld = false;
                int has = 0; foreach (int n in Save.loot) has += n; Check("a clean lift", Save.picks > picks && (Save.dirty > before || has > had), "$" + (Save.dirty - before) + ", " + (has - had) + " things"); yield return Play(0.6f);
                Clean(); Stand(street, 90); a = Man(street + new Vector3(0.9f, 0, 0), 90, 7); picked.Clear(); yield return Play(0.5f); if (mark == a) Felt(); yield return Play(0.45f); var b = BrawlOf(a); Check("caught by the wrist", b != null && b.Now == Scuffle.Do.Grip, b == null ? "no" : b.Now.ToString()); yield return Still((n0 + 14) + "-wrist"); if (!eyes) { Look(street + new Vector3(0.4f, 1.5f, -1.8f), street + new Vector3(0.45f, 1.1f, 0), 45); yield return Still((n0 + 14) + "-wrist-side"); Back(90); }
                yield return Play(2.2f); Check("then it's a fight", b != null && b.Now != Scuffle.Do.Grip, b == null ? "gone" : b.Now.ToString());
            }

            // Selling it.
            Clean(); Save.loot[1] = 2; Save.loot[3] = 1; Save.loot[7] = 1; EnterBiz("pawn"); yield return Play(1); { float was = Save.dirty; Check("something to sell", PawnBlocked() == null); PawnAll(); Check("the pawn shop pays", Save.dirty > was + 1500, "+$" + (Save.dirty - was)); yield return Play(0.3f); yield return Still((n0 + 16) + "-pawn"); Check("and now there's nothing left", PawnBlocked() != null); } LeaveBiz(); yield return Play(0.4f);

            Clean(); Application.logMessageReceived -= hook; Rig.Cam.cullingMask = drawn; Time.captureDeltaTime = 0; foreach (var e in errors) Note("ERROR  " + e); Check("no errors", errors.Count == 0, errors.Count.ToString()); Note(bad == 0 ? "ALL GOOD" : bad + " FAILED");
        }
    }
}
