using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Does tapping what you see work? OnlyShots "deskcheck" (980-989): goes into every business you can
    /// buy and taps the middle of every desk, counter and person in it, the way a finger does. Then the
    /// airfield for real: tap flight ops, build Eastgate Regional, tap the desk there. deskcheck-report.txt.
    public partial class Life
    {
        IEnumerator DeskCheckShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "deskcheck-report.txt"), log.ToString()); }
            void Check(string what, bool ok) { if (!ok) bad++; Note((ok ? "ok    " : "FAILED ") + what); }
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar();
            SetSpeed(1); Save.minute = 13 * 60; Save.money = Mathf.Max(Save.money, 20000000);

            // Looks at a thing from where you'd stand to use it, a few steps back, at eye level.
            Vector2 Look(Thing t)
            {
                var c = t.GetComponentInChildren<Collider>().bounds.center;
                var from = t.Stand + Quaternion.Euler(0, t.Face, 0) * Vector3.back * 1.4f; from.y = c.y;
                var d = c - from; d.y = 0; if (d.sqrMagnitude < 0.01f) d = Quaternion.Euler(0, t.Face, 0) * Vector3.forward;
                Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = c; Rig.Yaw = Quaternion.LookRotation(d).eulerAngles.y; Rig.Pitch = 24; Rig.Distance = Mathf.Clamp(d.magnitude, 2.2f, 5); Rig.Snap();
                return Rig.Cam.WorldToScreenPoint(c);
            }
            IEnumerator TapOn(string where, Thing t, bool say)
            {
                if (t == null) yield break;
                bool acts = t.Menu != null || t.Acts.Exists(a => !a.Hidden); if (!acts) yield break;
                var b = t.GetComponentInChildren<Collider>().bounds;
                Look(t); yield return null; var at = Look(t); Physics.SyncTransforms();
                Hud.CloseModal(); Hud.CloseMenu(); Tap(at);
                string got = Hud.Dial != null && !Hud.Dial.Closing ? Hud.Dial.Title : You.Current != null ? "started " + You.Current.Act.Name : "nothing";
                bool ok = got == t.Title || You.Current != null && You.Current.Thing == t;
                if (b.size.x < 0.5f && b.size.z < 0.5f || b.size.y < 0.55f && b.size.y > 0.25f) { ok = false; got += ", tap area only " + b.size.ToString("0.0"); }
                if (!ok || say) Check(where + ": tap " + t.Title + " -> " + got, ok);
            }

            int rooms = 0, desks = 0;
            foreach (var d in Ceo.Defs)
            {
                if (Town.Site(d.Id) == null) { Note("no door in town: " + d.Id); continue; }
                EnterBiz(d.Id); if (!bizRooms.TryGetValue(d.Id, out var room)) { Check(d.Id + ": has a room", false); continue; }
                yield return null; rooms++;
                foreach (var t in room.St.Values) { desks++; You.ResetAll(); yield return TapOn(d.Id, t, false); }
                You.ResetAll(); yield return TapOn(d.Id, room.Boss, false);
                foreach (var p in room.GetComponentsInChildren<Avatar>()) if (p.transform.Find("Body/Stand-in") != null) Check(d.Id + ": " + p.name + " is a plain pill (" + p.Model + ")", false);
                Hud.CloseModal(); Hud.CloseMenu(); You.ResetAll(); LeaveBiz(); DropBiz(d.Id); yield return null;
            }
            foreach (var s in Shops)
            {
                EnterRow(s.id); var room = ShopIn; yield return null; rooms++;
                foreach (var t in room.St.Values) { desks++; You.ResetAll(); yield return TapOn(s.id, t, false); }
                You.ResetAll(); yield return TapOn(s.id, room.Boss, false);
                foreach (var p in room.GetComponentsInChildren<Avatar>()) if (p.transform.Find("Body/Stand-in") != null) Check(s.id + ": " + p.name + " is a plain pill (" + p.Model + ")", false);
                Hud.CloseModal(); Hud.CloseMenu(); You.ResetAll(); LeaveRow(); DropBiz(RowKey + s.id); yield return null;
            }
            Check(desks + " desks and counters in " + rooms + " businesses, " + bad + " don't work", bad == 0);

            // Walks up and does it, like a player.
            IEnumerator Do(string thing, string act)
            {
                var room = bizRooms["eastgate"]; var t = thing == "boss" ? room.Boss : room.St[thing];
                You.ResetAll(); yield return TapOn("eastgate stage " + FieldTier, t, true);
                var it = Hud.Dial != null ? Hud.Dial.Find(act) : null; Check("the wheel has " + act, it != null && it.Enabled); if (it == null) yield break;
                Hud.Dial.Close(); it.Pick(); float w = 0; while (You.Current != null && w < 20) { w += Time.deltaTime; yield return null; }
                yield return null; Check(act + " after " + w.ToString("0") + " s", w < 20);
            }
            void Inside() { Rig.Mode = CameraRig.View.Overview; var r = bizRooms["eastgate"]; You.Place(r.Entry, 0); Rig.Bounds = r.Bounds; Rig.Focus = r.Center; Rig.Yaw = 0; Rig.Pitch = 46; Rig.Distance = 20; Rig.Snap(); Rig.EnterRoom(50); }
            BuyBiz("eastgate"); Hud.CloseModal(); FieldTick();
            EnterBiz("eastgate"); yield return snap("980-office", 2f);
            var ops = bizRooms["eastgate"].St["ops"]; Look(ops); yield return snap("981-flight-ops", 1.5f);
            Tap(Look(ops)); yield return snap("982-flight-ops-wheel", 1.2f);
            Hud.CloseMenu(); Hud.CloseModal(); yield return null;
            Look(bizRooms["eastgate"].Boss); yield return snap("983-hank", 1.2f);
            foreach (string s in new[] { "ceo", "buy", "boss" }) { yield return Do(s, "Build Eastgate Regional"); Check("  the upgrade opens from " + s, Hud.Dial != null && Hud.Dial.Title == "Grow the airfield"); Hud.CloseMenu(); Hud.CloseModal(); yield return null; Inside(); }
            yield return Do("ops", "Build Eastgate Regional"); yield return snap("984-grow-wheel", 1.2f);
            var reg = Hud.Dial != null ? Hud.Dial.Find("Eastgate Regional") : null; int had = Save.money;
            Check("Eastgate Regional can be bought here", reg != null && reg.Enabled);
            if (reg != null) { Hud.Dial.Close(); reg.Pick(); }
            yield return null; Check("it's Regional now: stage " + FieldTier + ", paid $" + (had - Save.money).ToString("N0"), FieldTier == 2);
            yield return snap("985-regional-inside", 2.5f);
            Look(bizRooms["eastgate"].St["ops"]); yield return snap("986-regional-ops", 1.5f);
            foreach (string s in new[] { "ops", "ceo", "buy", "boss" }) { yield return Do(s, "Build Eastgate International"); Check("  the upgrade opens from " + s, Hud.Dial != null && Hud.Dial.Title == "Grow the airfield"); Hud.CloseMenu(); Hud.CloseModal(); yield return null; Inside(); }
            yield return Do("ops", "Fly"); Check("  the flights open", Hud.Dial != null && Hud.Dial.Title == "Fly"); yield return snap("987-fly-wheel", 1.2f); Hud.CloseMenu(); Hud.CloseModal();
            yield return Do("seat", "Sit and watch"); LeaveBiz();
            var plane = fieldPlaneThing; if (plane != null) { You.Place(plane.Stand, 0); yield return TapOn("outside", plane, true); Hud.CloseMenu(); Hud.CloseModal(); }
            You.ResetAll(); Save.fieldTier = 3; DropBiz("eastgate"); ApplyField(); EnterBiz("eastgate"); yield return snap("988-international-inside", 2.5f);
            foreach (var t in bizRooms["eastgate"].St.Values) { You.ResetAll(); yield return TapOn("eastgate stage 3", t, true); }
            Hud.CloseMenu(); Hud.CloseModal(); LeaveBiz();
            Note(bad == 0 ? "all good" : bad + " problems"); Note("done");
        }
    }
}
