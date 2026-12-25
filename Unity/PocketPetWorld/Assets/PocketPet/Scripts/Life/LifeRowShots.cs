using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// OnlyShots "rowshops" (1500+): goes into each of the six Summit Street shops, takes pictures from
    /// eye level and does everything in there the way a player would. rowshops-report.txt.
    public partial class Life
    {
        IEnumerator RowShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0, shot = 1500;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "rowshops-report.txt"), log.ToString()); }
            void Check(string what, bool ok) { if (!ok) bad++; Note((ok ? "ok    " : "FAILED ") + what); }
            Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar();
            SetSpeed(1); Save.day = 10; Save.minute = 13 * 60; Save.money = 2000000; Save.wanted = 0; CameraRig.CloseInside = true;

            IEnumerator Eye(string name, Vector3 from, Vector3 to, float fov = 62, float wait = 1.2f)
            {
                Hud.CloseModal(); Hud.CloseMenu(); Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Rig.Focus = to; Rig.Cam.fieldOfView = fov; Rig.Cam.nearClipPlane = 0.06f;
                Rig.Cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
                yield return snap(shot++ + "-" + name, wait);
            }
            IEnumerator Finish(string what)
            {
                float w = 0; while ((You.Current != null || You.Queue.Count > 0) && w < 25) { w += Time.deltaTime; yield return null; }
                Check(what + (w < 25 ? "" : ", still at it after 25 s, at " + (You.transform.position - ShopIn.O).ToString("0.0")), w < 25); You.ResetAll();
            }

            IEnumerator Sat() { float w = 0; while (!You.Sitting && w < 15) { w += Time.deltaTime; yield return null; } yield return new WaitForSeconds(0.35f); }

            foreach (var s in Shops)
            {
                Save.realty.biz.Remove(s.id); EnterRow(s.id); var r = ShopIn; yield return null;
                yield return snap(shot++ + "-" + s.id + "-walk-in", 2.5f);
                yield return Eye(s.id + "-in", r.O + V(1.0f, 1.75f, 1.0f), r.O + V(11, 1.1f, 9.4f));
                yield return Eye(s.id + "-out", r.O + V(16.8f, 1.9f, s.id == "carwash" ? 5.9f : 8.2f), r.O + V(5.5f, 0.9f, 0.6f));
                switch (s.id)
                {
                    case "carwash":
                        yield return Eye("tunnel", r.O + V(3.2f, 1.6f, 5.6f), r.O + V(8, 1.1f, 9.2f)); yield return Eye("tunnel-far", r.O + V(14.6f, 1.65f, 5.6f), r.O + V(9, 1.1f, 9.2f)); break;
                    case "laundromat":
                        yield return Eye("washers", r.O + V(6.2f, 1.6f, 9.0f), r.O + V(4.6f, 0.8f, 11.6f), 52); yield return Eye("dryers", r.O + V(3.6f, 1.65f, 5.0f), r.O + V(0.6f, 1.0f, 8.0f), 58); break;
                    case "drycleaners":
                        yield return Eye("rail", r.O + V(3.0f, 1.65f, 4.6f), r.O + V(8, 1.5f, 8)); yield return Eye("presses", r.O + V(7.6f, 1.6f, 9.5f), r.O + V(4, 0.9f, 11.2f)); break;
                    case "diner":
                        yield return Eye("counter", r.O + V(10.6f, 1.6f, 4.4f), r.O + V(6, 1.0f, 7.4f)); yield return Eye("booths", r.O + V(6.6f, 1.6f, 4.2f), r.O + V(5, 0.7f, 1.2f), 56); yield return Eye("jukebox", r.O + V(15.0f, 1.5f, 4.6f), r.O + V(17.6f, 0.9f, 5.5f), 50); break;
                    case "barber":
                        yield return Eye("chairs", r.O + V(7.6f, 1.65f, 7.6f), r.O + V(5.0f, 1.2f, 11.6f)); yield return Eye("pole", r.O + V(10.2f, 1.6f, 9.2f), r.O + V(11.6f, 1.6f, 12), 50); break;
                    case "tattoo":
                        yield return Eye("beds", r.O + V(7.2f, 1.65f, 6.6f), r.O + V(4.6f, 0.8f, 9.4f)); yield return Eye("flash", r.O + V(3.6f, 1.65f, 6.0f), r.O + V(0, 1.7f, 7.8f), 58); break;
                }
                int parts = 0, tris = 0; foreach (var f in r.GetComponentsInChildren<MeshFilter>(true)) { parts++; if (f.sharedMesh != null) for (int i = 0; i < f.sharedMesh.subMeshCount; i++) tris += (int)f.sharedMesh.GetIndexCount(i) / 3; }
                Note($"   {s.id}: {parts} renderers, {tris / 1000}k triangles, {PerfLog.UsedGb:0.00} GB");
                Check(s.id + ": has a manager, a desk and a counter", r.Boss != null && r.St.ContainsKey("ceo") && (r.St.ContainsKey("work")));

                // Everything a customer can do, then everything an owner can.
                Rig.Mode = CameraRig.View.Overview; Rig.EnterRoom(50); BuyShop(s.id); Check(s.id + ": bought", OwnsShop(s.id));
                foreach (var t in r.Things.ToArray())
                    foreach (var a in t.Acts.ToArray())
                    {
                        if (t == r.Exit || a.App || a.Name.StartsWith("Buy " + s.name) || a.Name == "Try on other clothes") continue;
                        if (a.Name.StartsWith("Run cash")) { Save.dealOn = true; Save.dirty = 500; }
                        string no = DoorBlock(t, a); if (no != null) { Check(s.id + ": " + a.Name + " is blocked: " + no, false); continue; }
                        int had = Save.money; You.Enqueue(t, a); yield return null; yield return Finish(s.id + ": " + t.Title + " -> " + a.Name); Hud.CloseModal();
                        if (a.Name.StartsWith("Full wash"))
                        {
                            float g = 0; bool began = false; while (g < 90 && !(began && r.Turning.YourWay < 0)) { g += Time.deltaTime; if (r.Turning.YourWay > 0.42f && !began) { began = true; yield return Eye("your-car", r.O + V(5.0f, 1.7f, 5.7f), r.O + V(7.6f, 0.9f, 9.2f), 66); } yield return null; }
                            Check("your car went through the wash and came out" + (began ? "" : ", never saw it") + $" ({g:0} s)", began && r.Turning.YourWay < 0); Hud.CloseModal(); Rig.Mode = CameraRig.View.Overview;
                        }
                    }
                if (s.id == "drycleaners") { You.Enqueue(r.St["mirror"], r.St["mirror"].Acts[0]); yield return Finish("the fitting mirror"); Check("the wardrobe opens at the mirror", Hud.Covered); Hud.CloseModal(); }
                if (s.id == "barber")
                {
                    int was = Save.hair; OpenHairDial(r.St["hair"]); yield return snap(shot++ + "-hair-wheel", 1.0f); var it = Hud.Dial != null ? Hud.Dial.Find("Copper") : null; Check("the wheel has copper hair", it != null && it.Enabled);
                    if (it != null) { Hud.CloseMenu(); it.Pick(); yield return Sat(); yield return Eye("in-the-chair", r.O + V(8.2f, 1.5f, 8.6f), r.O + V(9.8f, 1.0f, 10), 62, 0.2f); yield return Finish("hair colored"); Check("your hair is copper now, it was " + was, Save.hair == 4); }
                }
                if (s.id == "tattoo")
                {
                    OpenInkDial(r.St["tattoo"]); yield return snap(shot++ + "-place-wheel", 1.0f); Hud.CloseMenu(); OpenInkDesigns(r.St["tattoo"], 0); yield return snap(shot++ + "-design-wheel", 1.0f);
                    var it = Hud.Dial != null ? Hud.Dial.Find("Swallow") : null; Check("the wheel has the swallow", it != null && it.Enabled);
                    if (it != null) { Hud.CloseMenu(); it.Pick(); yield return Sat(); yield return Eye("getting-inked", r.O + V(8.9f, 1.55f, 7.2f), r.O + V(8.7f, 0.9f, 9), 62, 0.2f); yield return Finish("inked"); Check("a swallow on your forearm", Save.ink[0] == 1); }
                    SetInk(1, 7); SetInk(2, 2); Hud.CloseModal();
                    You.Place(r.O + V(13.5f, 0, 8.0f), 180); yield return new WaitForSeconds(0.8f); var me = You.transform.position; var h = You.Look.Hand.position; h.x = 2 * me.x - h.x; // the ink is on the left arm
                    foreach (var (n, off) in new[] { ("ink-arm", V(0.42f, 0.25f, -0.42f)), ("ink-hand", V(0.36f, 0.12f, -0.12f)) }) yield return Eye(n, h + off, h + V(0, n == "ink-arm" ? 0.16f : 0, 0), 36);
                    yield return Eye("ink-neck", V(me.x + 0.42f, r.O.y + 1.6f, me.z - 0.45f), V(me.x + 0.03f, r.O.y + 1.47f, me.z), 34);
                    OpenInkOff(r.St["tattoo"]); Check("laser lists three tattoos", Hud.Dial != null && Hud.Dial.Find("Rose") != null); Hud.CloseMenu(); SetInk(2, 0); Check("the rose is gone", Save.ink[2] == 0);
                }
                Hud.CloseModal(); Hud.CloseMenu(); You.ResetAll(); Rig.Mode = CameraRig.View.Overview; r.Exit.Acts[0].OnDone(this); yield return null;
                Check(s.id + ": back outside at its door", ShopIn == null && Flat(You.transform.position - Town.ShopStand(s.id)).magnitude < 1.5f);
            }
            yield return snap(shot++ + "-street", 2f);
            Note(bad == 0 ? "all good" : bad + " problems"); Note("done");
        }
    }
}
