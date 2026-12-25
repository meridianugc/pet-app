using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace PocketPet
{
    /// Cloud screenshots of the rooms you can walk into (OnlyShots "insides", or one part of them:
    /// "insides1" workplaces and shops, "insides2" and "insides3" businesses, "insides4" homes and nights out, "insides5" the towers, "insides6" the tower floors at eye height, room by room).
    public partial class Life
    {
        IEnumerator InsideShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new System.Text.StringBuilder();
            string part = OnlyShots.Substring("insides".Length); int shot = 1000 + (part.Length > 0 ? (part[0] - '1') * 100 : 0);
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar();
            SetSpeed(1); Save.day = 10; Save.minute = 13 * 60; Save.money = 20000;
            CameraRig.CloseInside = true;

            IEnumerator Eye(Workplace w, string name, Vector3 from, Vector3 to, float fov = 62)
            {
                Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Rig.Focus = w.O + to; Rig.Cam.fieldOfView = fov; Rig.Cam.nearClipPlane = 0.08f;
                Rig.Cam.transform.SetPositionAndRotation(w.O + from, Quaternion.LookRotation(to - from));
                yield return snap(shot + "-" + name, 1.2f);
                log.AppendLine($"{shot}-{name}: {(Perf != null ? Perf.Fps : 0):0} fps, {PerfLog.UsedGb:0.00} GB"); shot++;
            }
            // Four looks at a room: as you walk in, from the far corner back to the windows, along the back wall, and from above.
            IEnumerator Room(Workplace w, string name, params (Vector3 from, Vector3 to)[] more)
            {
                if (w == null) { log.AppendLine(name + ": no room"); yield break; }
                ShopIn = w; You.ResetAll(); You.Grid = w.Grid; You.Place(w.Entry, 90); MochiAway = true;
                Rig.Mode = CameraRig.View.Overview; Rig.Bounds = w.Bounds; Rig.EnterRoom(w.EntryYaw + 5);
                yield return snap(shot + "-" + name + "-walk-in", 2.5f); shot++;
                float W = w.W, D = w.D;
                yield return Eye(w, name + "-in", new Vector3(1.0f, 1.75f, 1.0f), new Vector3(W * 0.62f, 1.1f, D * 0.78f));
                yield return Eye(w, name + "-out", new Vector3(W - 1.2f, 1.9f, D - 1.6f), new Vector3(W * 0.3f, 1.0f, 0.5f));
                foreach (var (from, to) in more) yield return Eye(w, name, from, to, 52);
                Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = w.Center; Rig.Yaw = 0; Rig.Pitch = 48; Rig.Distance = 18; Rig.Snap();
                yield return snap(shot + "-" + name + "-above", 1.2f); shot++;
                int r = 0, tris = 0; foreach (var f in w.GetComponentsInChildren<MeshFilter>(true)) { r++; if (f.sharedMesh != null) for (int i = 0; i < f.sharedMesh.subMeshCount; i++) tris += (int)f.sharedMesh.GetIndexCount(i) / 3; }
                log.AppendLine($"   {name}: {r} renderers, {tris / 1000}k triangles");
            }
            Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
            IEnumerator Biz(string id, params (Vector3, Vector3)[] more) { EnterBiz(id); yield return null; yield return Room(ShopIn, id, more); }

            if (part == "" || part == "1")
            {
                yield return Room(JobRoom("chef"), "kitchen", (V(9.5f, 1.65f, 8.9f), V(8.6f, 1.1f, 12)), (V(7.2f, 1.6f, 1.0f), V(13, 0.8f, 4)));
                yield return Room(JobRoom("mechanic"), "garage", (V(9, 1.7f, 9), V(7.5f, 1.1f, 12)), (V(2.4f, 1.7f, 4), V(7, 1.2f, 7)));
                yield return Room(JobRoom("medical"), "clinic", (V(12.4f, 1.7f, 7), V(16.4f, 0.9f, 10.4f)), (V(6.6f, 1.65f, 9.4f), V(5.6f, 1.1f, 12)));
                yield return Room(JobRoom("police"), "police", (V(9, 1.7f, 9.2f), V(8, 1.4f, 12)), (V(7.2f, 1.7f, 5), V(5, 0.8f, 7.6f)));
                yield return Room(JobRoom("pharmacy"), "pharmacy", (V(12.6f, 1.7f, 8), V(15.4f, 1.3f, 12)), (V(3.6f, 1.7f, 3.5f), V(10, 0.9f, 3.6f)));
                Outfitters.StockGuns(); yield return Room(Outfitters, "guns", (V(6, 1.7f, 9), V(6, 1.3f, 12)), (V(8.2f, 1.7f, 2), V(14, 1.0f, 8)));
            }
            if (part == "" || part == "2")
            {
                yield return Biz("bolt", (V(11, 1.7f, 8.9f), V(9.6f, 1.1f, 12)));
                yield return Biz("coffee", (V(12.4f, 1.7f, 5.4f), V(12.6f, 1.1f, 7.4f)));
                yield return Biz("pizza", (V(10.2f, 1.7f, 8.8f), V(10.2f, 1.2f, 12)));
                yield return Biz("bank", (V(9.5f, 1.7f, 8.9f), V(9.5f, 1.6f, 12)));
                yield return Biz("lumen", (V(2, 1.7f, 6), V(7, 0.9f, 5.4f)));
                yield return Biz("records", (V(8, 1.7f, 4.4f), V(8, 1.0f, 8)));
                yield return Biz("news", (V(7.4f, 1.7f, 4), V(9, 1.2f, 10)));
                yield return Biz("hawks", (V(4, 1.7f, 6), V(9, 1.0f, 11)));
            }
            if (part == "" || part == "3")
            {
                yield return Biz("brewery", (V(12.6f, 1.7f, 5), V(8, 1.2f, 9)));
                yield return Biz("gym", (V(7, 1.7f, 8), V(5, 0.9f, 11)));
                yield return Biz("spa", (V(9.4f, 1.7f, 8), V(13, 1.1f, 11.4f)));
                yield return Biz("storage", (V(6, 1.7f, 6), V(7, 1.2f, 12)));
                yield return Biz("golf", (V(6, 1.7f, 6), V(1.4f, 1.1f, 9.6f)));
                yield return Biz("karts", (V(6, 1.7f, 6), V(10, 1.0f, 11)));
                yield return Biz("pawn", (V(9, 1.7f, 8.6f), V(7, 1.1f, 12)));
                yield return Biz("flowers", (V(5, 1.7f, 5), V(5, 1.0f, 9.6f)));
            }
            if (part == "" || part == "4")
            {
                yield return Room(Villa, "villa", (V(8.2f, 1.7f, 5.6f), V(3, 0.8f, 2)), (V(13.6f, 1.7f, 2.2f), V(10, 1.0f, 6.6f)), (V(6.4f, 1.7f, 7.6f), V(2.6f, 0.7f, 11)), (V(17.4f, 1.7f, 7.6f), V(15, 0.9f, 11)));
                yield return Room(Cottage, "cottage", (V(6.6f, 1.7f, 2.4f), V(3, 0.9f, 6.6f)), (V(13.6f, 1.7f, 2.6f), V(11, 1.0f, 6.8f)), (V(6.4f, 1.7f, 7.6f), V(2.6f, 0.7f, 11)), (V(17.4f, 1.7f, 7.6f), V(13, 0.9f, 11)));
                yield return Room(Bowl, "bowl", (V(8, 1.7f, 2.2f), V(12, 0.8f, 12)), (V(6, 1.7f, 6.4f), V(3, 1.0f, 10)));
                yield return Room(Club, "club"); yield return Room(LoungeRoom, "lounge"); yield return Room(Vault, "vault"); yield return Room(SecretRoom, "hideout", (V(1, 1.7f, 3), V(14, 1.3f, 3)), (V(36.6f, 1.75f, 1.2f), V(26, 1.0f, 12)), (V(21.5f, 1.75f, 12.8f), V(33, 0.9f, 5)));
                var camp = Camp; if (camp != null) yield return Room(camp, "camp", (V(35, 1.8f, 21), V(29, 1.0f, 29)), (V(39.5f, 1.8f, 4.0f), V(39, 0.9f, 11)), (V(30, 1.8f, 12), V(30, 1.0f, 15)), (V(30, 1.8f, 4.0f), V(30, 1.2f, 9)));
                Save.minute = 21 * 60; yield return Room(Villa, "villa-night");
            }
            if (part == "" || part == "5")
            {
                // The Brightside office, where the desk job is.
                IEnumerator Desk(string name, Vector3 from, Vector3 to)
                {
                    Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Rig.Focus = Office.O + to; Rig.Cam.fieldOfView = 62; Rig.Cam.nearClipPlane = 0.08f;
                    Rig.Cam.transform.SetPositionAndRotation(Office.O + from, Quaternion.LookRotation(to - from));
                    yield return snap(shot + "-office-" + name, 1.2f); shot++;
                }
                You.ResetAll(); You.Grid = Office.Grid; You.Place(Office.Entry, 90); Rig.Mode = CameraRig.View.Overview; Rig.Bounds = Office.Bounds; Rig.EnterRoom(60);
                yield return snap(shot + "-office-walk-in", 2.5f); shot++;
                yield return Desk("in", V(1.0f, 1.75f, 1.0f), V(12, 1.0f, 10)); yield return Desk("out", V(15.6f, 1.8f, 14.6f), V(6, 0.9f, 3)); yield return Desk("break", V(7.5f, 1.7f, 9), V(1.5f, 0.9f, 15));
                yield return Desk("morgan", V(17.6f, 1.75f, 9.7f), V(21.5f, 1.0f, 14.5f)); yield return Desk("meeting", V(17.5f, 1.75f, 6.8f), V(21.5f, 0.8f, 2.6f));
                Rig.Mode = CameraRig.View.Overview; Rig.Focus = Office.Center; Rig.Yaw = 0; Rig.Pitch = 50; Rig.Distance = 21; Rig.Snap(); yield return snap(shot + "-office-above", 1.2f); shot++;
                // Floors of the towers: as you step out of the elevator, two ways across the floor, and from above.
                IEnumerator Floor(int kind, int f, string name)
                {
                    if (!InTower || towerIn != kind) { if (InTower) LeaveTower(); EnterTower(kind, f); } else BuildFloor(kind, f);
                    You.ResetAll(); You.Grid = Tower.Grid; You.Place(f == 1 ? Tower.O + V(14, 0, 2.4f) : Tower.CabOutside, f == 1 ? 0 : 180); TowerCamera(true);
                    // Everything you can use has to be within reach on foot.
                    var from = HouseGrid.ToCell(You.transform.position); int ok = 0;
                    foreach (var t in Tower.Things)
                    {
                        if (t == null) continue; var to = HouseGrid.ToCell(t.Stand); var path = from == to ? null : Tower.Grid.FindPath(from, to);
                        if (from == to || (path != null && path.Count > 0 && path[path.Count - 1] == to)) ok++; else log.AppendLine($"   OUT OF REACH {name}: {t.Id} at {t.Stand - Tower.O}");
                    }
                    log.AppendLine($"   {name}: {ok} of {Tower.Things.Count} things in reach");
                    yield return snap(shot + "-" + name + "-walk-in", 2.5f); shot++;
                    yield return Eye(Tower, name + "-left", V(13, 1.75f, 9.4f), V(2, 0.9f, 4)); yield return Eye(Tower, name + "-right", V(13, 1.75f, 9.4f), V(25, 0.9f, 14));
                    CameraRig.CloseInside = false; TowerCamera(true); yield return snap(shot + "-" + name + "-above", 1.2f); shot++; CameraRig.CloseInside = true;
                }
                BuyTower(0, true); BuyTower(1, false); Hud.CloseModal();
                yield return Floor(0, 1, "halden-lobby"); yield return Floor(0, 3, "tenant"); yield return Floor(0, 8, "food-court"); yield return Floor(0, 12, "tower-gym"); yield return Floor(0, 18, "security"); yield return Floor(0, 24, "executive");
                yield return Floor(1, 1, "vantage-lobby"); yield return Floor(1, 6, "apartments"); yield return Floor(1, 23, "sky-lounge"); yield return Floor(1, 24, "penthouse");
                yield return Floor(0, 25, "halden-roof"); yield return Floor(1, 2, "mail-room"); yield return Floor(1, 25, "vantage-roof"); yield return Floor(2, 1, "highrise-lobby"); yield return Floor(2, 2, "open-office"); yield return Floor(2, 3, "call-center"); yield return Floor(2, 25, "roof");
                LeaveTower();
            }
            if (part == "6")
            {
                // The tower floors at eye height, room by room.
                BuyTower(0, true); BuyTower(1, false); Hud.CloseModal();
                IEnumerator Look(int kind, int f, string name, params (float x, float z, float yaw, float down)[] spots)
                {
                    if (!InTower || towerIn != kind) { if (InTower) LeaveTower(); EnterTower(kind, f); } else BuildFloor(kind, f);
                    You.ResetAll(); You.Grid = Tower.Grid; You.Place(f == 1 ? Tower.O + V(14, 0, 2.4f) : Tower.CabOutside, f == 1 ? 0 : 180); TowerCamera(true);
                    yield return snap(shot + "-" + name + "-walk-in", 2.5f); shot++;
                    foreach (var s in spots) { var from = V(s.x, 1.65f, s.z); yield return Eye(Tower, name, from, from + Quaternion.Euler(s.down, s.yaw, 0) * Vector3.forward * 4, 66); }
                    int r = 0, tris = 0; foreach (var m in Tower.GetComponentsInChildren<MeshFilter>(true)) { r++; if (m.sharedMesh != null) for (int i = 0; i < m.sharedMesh.subMeshCount; i++) tris += (int)m.sharedMesh.GetIndexCount(i) / 3; }
                    log.AppendLine($"   {name}: {r} renderers, {tris} triangles");
                }
                yield return Look(1, 2, "pool", (16.2f, 10.6f, 235, 8), (1.4f, 9.9f, 110, 8), (2.4f, 13.6f, 0, 6), (24, 10, 330, 6), (24.5f, 7.6f, 210, 10));
                yield return Look(1, 3, "laundry", (9.0f, 11.8f, 310, 8), (20.7f, 12, 40, 8), (16.5f, 9, 180, 8));
                yield return Look(1, 6, "home1", (6.5f, 12.2f, 0, 6), (22.4f, 12, 10, 8), (7.4f, 6.9f, 190, 8), (21.2f, 6.6f, 170, 8)); yield return Look(1, 7, "home2", (6.4f, 12.2f, 0, 8), (22.4f, 12, 20, 8), (7.0f, 6.8f, 190, 8));
                yield return Look(1, 24, "penthouse", (4.5f, 7.6f, 120, 8), (7.2f, 16, 190, 8), (1, 16.2f, 130, 8), (26.4f, 3.5f, 250, 8), (20.6f, 6.5f, 95, 8), (20.7f, 13, 60, 10), (17, 16, 130, 4));
                yield return Look(1, 25, "vantage-roof", (18.6f, 4.4f, 40, 10), (1.5f, 13.2f, 120, 12), (24.5f, 3, 320, 8), (16, 14.2f, 265, 6));
                yield return Look(0, 1, "halden-lobby", (14, 14.5f, 185, 6)); yield return Look(0, 2, "mail-room", (22, 1.2f, 350, 8)); yield return Look(0, 4, "tenant", (14, 12.5f, 160, 10)); yield return Look(0, 16, "conference", (10, 16.8f, 150, 8));
                yield return Look(2, 1, "highrise-lobby", (14, 2, 0, 6)); yield return Look(2, 3, "highrise-office", (6.2f, 12.7f, 10, 10), (9.1f, 12.6f, 5, 8), (14, 13.4f, 300, 6));
                LeaveTower();
            }
            CameraRig.ThirdPerson = true; ShopIn = null; You.Grid = null; You.Place(new Vector3(0, 0, -57), 0); Rig.Mode = CameraRig.View.Overview; Rig.Bounds = Town.CamBounds;
            File.WriteAllText(Path.Combine(folder, "insides-report.txt"), log.ToString());
        }
    }
}
