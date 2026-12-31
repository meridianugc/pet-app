using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// The corner map in a war zone: the zone's own walls from above, the squad in green, where to go in gold,
    /// and an enemy in red for as long as you'd still hear where the shot came from.
    public partial class DriveHud
    {
        RectTransform warMap; Image mapFrame; Texture2D warArt; Vector2 warMid; readonly List<Image> warDots = new List<Image>();
        const float WarDot = 13;

        /// zone: the ground it covers, in the world. solids: what stops you, in the world.
        public void WarMap(Rect zone, List<Rect> solids, List<Rect> streets, List<Rect> beds = null)
        {
            NoWarMap();
            int Dots = zone.width > 200 ? 2 : 3, w = (int)zone.width * Dots, h = (int)zone.height * Dots; var px = new Color32[w * h];
            Color32 ground = new Color32(74, 77, 76, 255), road = new Color32(132, 134, 128, 255), wall = new Color32(24, 27, 30, 255);
            void Fill(Rect r, Color32 c)
            {
                int x0 = Mathf.Clamp(Mathf.FloorToInt((r.xMin - zone.xMin) * Dots), 0, w), x1 = Mathf.Clamp(Mathf.CeilToInt((r.xMax - zone.xMin) * Dots), 0, w);
                int z0 = Mathf.Clamp(Mathf.FloorToInt((r.yMin - zone.yMin) * Dots), 0, h), z1 = Mathf.Clamp(Mathf.CeilToInt((r.yMax - zone.yMin) * Dots), 0, h);
                for (int z = z0; z < z1; z++) for (int x = x0; x < x1; x++) px[z * w + x] = c;
            }
            for (int i = 0; i < px.Length; i++) px[i] = ground;
            if (beds != null) foreach (var r in beds) Fill(r, new Color32(96, 88, 70, 255)); foreach (var r in streets) Fill(r, road); foreach (var r in solids) Fill(r, wall);
            warArt = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "War map" }; warArt.SetPixels32(px); warArt.Apply(false, true);
            warMap = Ui.Rect("War map", mapRotor); var art = warMap.gameObject.AddComponent<RawImage>(); art.texture = warArt; art.raycastTarget = false;
            Ui.Place(warMap, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, zone.size * MapScale); warMid = zone.center;
            mapContent.gameObject.SetActive(false); if (mapFrame != null) mapFrame.color = new Color32(58, 60, 58, 255);
        }

        public void NoWarMap()
        {
            if (warMap == null) return;
            Destroy(warMap.gameObject); Destroy(warArt); warMap = null; warArt = null; warDots.Clear();
            mapContent.gameObject.SetActive(true); if (mapFrame != null) mapFrame.color = Shapes.Hex("#6E9C66"); mapPut = new Vector2(1e6f, 0);
        }

        /// Everyone worth a dot. far: stays on the rim when it's off the map (the way to go).
        public void WarMarks(Vector3 at, float zoom, List<(Vector3 at, Color color, bool far)> marks)
        {
            if (warMap == null) return;
            var me = new Vector2(at.x, at.z); warMap.anchoredPosition = (warMid - me) * MapScale;
            for (int i = 0; i < Mathf.Max(marks.Count, warDots.Count); i++)
            {
                if (i >= warDots.Count)
                {
                    var d = Ui.Panel("Mark", warMap, Color.white, true); d.type = Image.Type.Simple; d.raycastTarget = false;
                    Ui.Place(d.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * WarDot); warDots.Add(d);
                }
                var dot = warDots[i]; bool on = i < marks.Count; if (dot.gameObject.activeSelf != on) dot.gameObject.SetActive(on); if (!on) continue;
                var p = new Vector2(marks[i].at.x, marks[i].at.z); if (marks[i].far) p = me + Vector2.ClampMagnitude(p - me, 80 / (MapScale * zoom));
                dot.rectTransform.anchoredPosition = (p - warMid) * MapScale; if (dot.color != marks[i].color) dot.color = marks[i].color;
            }
        }
    }
}
