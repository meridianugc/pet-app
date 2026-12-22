using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The guns on show: the real models, racked by type at Maple Outfitters and on the
    /// armory wall at home, where only the guns you own hang.
    public partial class Workplace
    {
        readonly List<Transform> racks = new List<Transform>();
        Transform gunCounter, gunCase;
        bool stocked;

        /// Fills the shop's racks the first time you walk in, so they cost nothing until then.
        public void StockGuns()
        {
            if (stocked) return;
            stocked = true;
            var handguns = Arms.OfType(Arms.Pistol, false);
            handguns.AddRange(Arms.OfType(Arms.Revolver, false));
            int[] types = { -1, Arms.Smg, Arms.Shotgun, Arms.Rifle };
            for (int i = 0; i < racks.Count; i++)
                Hang(racks[i], i == 0 ? handguns : Arms.OfType(types[i], false), new Vector3(0, 1.6f, 0.17f), 2.06f, 1.2f, 1.7f);
            // Under the glass and on top of it.
            var show = new[] { 0, 9, 12, 14 };
            for (int k = 0; k < show.Length; k++) Side(Arms.Make(gunCounter, show[k], 1.6f), V(-1.9f + k * 0.9f, 0.5f, -0.44f));
            var big = Arms.Make(gunCounter, System.Array.FindIndex(Arms.Guns, g => g.Key == "deagle"), 1.3f);
            big.transform.localPosition = V(-0.4f, 0.95f, 0.05f);
            big.transform.localRotation = Quaternion.Euler(0, 120, 90);
            var saw = Arms.Make(gunCounter, System.Array.FindIndex(Arms.Guns, g => g.Key == "m249"), 1.1f);
            saw.transform.localPosition = V(-1.9f, 1.2f, 0.05f);
            saw.transform.localRotation = Quaternion.Euler(0, 100, 0);
            // Sniper rifles, one above the other in the lit case.
            var snipers = Arms.OfType(Arms.SniperRifle, false);
            for (int k = 0; k < snipers.Count; k++)
            {
                var g = Arms.Make(gunCase, snipers[k], 1.25f);
                g.transform.localPosition = V(-0.24f + 0.16f * (k % 2), 1.2f + k * 0.26f, -0.3f);
            }
        }

        /// The armory wall at home shows exactly the guns you own.
        public void HangGuns(List<int> own)
        {
            for (int i = gunBoard.childCount - 1; i >= 0; i--) Destroy(gunBoard.GetChild(i).gameObject);
            var list = new List<int>(own);
            list.Sort((a, b) => Arms.Guns[a].Type != Arms.Guns[b].Type ? Arms.Guns[a].Type.CompareTo(Arms.Guns[b].Type) : Arms.Guns[a].Price.CompareTo(Arms.Guns[b].Price));
            Hang(gunBoard, list, new Vector3(0, 1.72f, 0), 7.4f, 2.15f, 2.1f);
        }

        static void Side(GameObject gun, Vector3 at)
        {
            gun.transform.localRotation = Quaternion.Euler(0, 90, 0);
            gun.transform.localPosition = at;
        }

        /// Hangs guns side-on in rows, as large as they fit: each gun is placed by its real length and height.
        static void Hang(Transform board, List<int> guns, Vector3 middle, float width, float height, float biggest)
        {
            if (guns.Count == 0) return;
            var made = new List<(GameObject go, Rect box)>();
            foreach (var g in guns)
            {
                var go = Arms.Make(board, g);
                Side(go, Vector3.zero);
                // Size on the board: x along it, y up, from the model's own bounds.
                Bounds b = new Bounds(new Vector3(0, 0.03f, 0.05f), new Vector3(0.03f, 0.15f, 0.2f));
                foreach (var f in go.GetComponentsInChildren<MeshFilter>())
                {
                    if (f.sharedMesh == null) continue;
                    var m = go.transform.worldToLocalMatrix * f.transform.localToWorldMatrix;
                    var mb = f.sharedMesh.bounds;
                    b = new Bounds(m.MultiplyPoint3x4(mb.center), Vector3.zero);
                    for (int k = 0; k < 8; k++) b.Encapsulate(m.MultiplyPoint3x4(mb.center + Vector3.Scale(mb.extents, new Vector3((k & 1) * 2 - 1, (k & 2) - 1, (k & 4) / 2 - 1))));
                }
                foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                made.Add((go, new Rect(b.min.z, b.min.y, b.size.z, b.size.y)));
            }
            const float gap = 0.05f;
            for (float s = biggest; ; s *= 0.93f)
            {
                var rows = new List<List<int>> { new List<int>() };
                float x = 0;
                for (int i = 0; i < made.Count; i++)
                {
                    float w = made[i].box.width * s + gap;
                    if (x + w > width && rows[rows.Count - 1].Count > 0) { rows.Add(new List<int>()); x = 0; }
                    rows[rows.Count - 1].Add(i); x += w;
                }
                float total = 0;
                foreach (var row in rows) { float tall = 0; foreach (var i in row) tall = Mathf.Max(tall, made[i].box.height); total += tall * s + gap; }
                if ((total > height || made.Exists(m => m.box.width * s > width)) && s > 0.3f) continue;
                float y = middle.y + total / 2;
                foreach (var row in rows)
                {
                    float tall = 0, wide = -gap;
                    foreach (var i in row) { tall = Mathf.Max(tall, made[i].box.height); wide += made[i].box.width * s + gap; }
                    float space = row.Count > 1 ? Mathf.Min(0.25f, (width - wide) / (row.Count - 1)) : 0;
                    float at = middle.x - (wide + space * (row.Count - 1)) / 2;
                    foreach (var i in row)
                    {
                        var box = made[i].box;
                        made[i].go.transform.localScale = Vector3.one * s;
                        made[i].go.transform.localPosition = new Vector3(at - box.xMin * s, y - tall * s / 2 - box.center.y * s, middle.z);
                        at += box.width * s + gap + space;
                    }
                    y -= tall * s + gap;
                }
                return;
            }
        }
    }
}
