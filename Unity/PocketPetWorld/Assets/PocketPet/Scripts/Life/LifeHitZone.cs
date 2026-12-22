using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// A hit contract's search zone: a red circle painted on the street around where the target
    /// is walking (never centered on them), and an arrow on screen pointing at it with how far it
    /// is. You still have to pick the right person out of the crowd and the lookalikes inside it.
    public partial class Life
    {
        const float ZoneR = 26;
        GameObject zoneRing;
        Vector3 zoneAt;
        RectTransform zoneArrow, zoneTag;
        Text zoneTagText, zoneArrowText;

        void ZoneStart()
        {
            if (contract == null) return;
            PlaceZone();
        }

        void PlaceZone()
        {
            var p = contract.Pos;
            var off = Quaternion.Euler(0, Random.Range(0, 360f), 0) * Vector3.forward * Random.Range(0.25f, 0.55f) * ZoneR;
            zoneAt = new Vector3(p.x + off.x, p.y, p.z + off.z);
            if (zoneRing == null)
            {
                zoneRing = new GameObject("Hit zone");
                var mat = Shapes.Glow(Shapes.Hex("#FF3B30"));
                const int n = 56;
                float seg = 2 * Mathf.PI * ZoneR / n * 1.08f;
                for (int i = 0; i < n; i++)
                {
                    float a = i * 360f / n;
                    var dir = Quaternion.Euler(0, a, 0) * Vector3.forward;
                    var b = Shapes.Box(zoneRing.transform, dir * ZoneR, new Vector3(seg, 0.05f, 0.9f), mat, "Zone edge");
                    b.transform.localRotation = Quaternion.Euler(0, a, 0);
                    if (i % 7 == 0)
                    {
                        // Short posts round the edge so the circle reads from a long way off.
                        Shapes.Box(zoneRing.transform, dir * ZoneR + Vector3.up * 0.9f, new Vector3(0.22f, 1.8f, 0.22f), mat, "Zone post");
                    }
                }
            }
            zoneRing.transform.position = zoneAt + Vector3.up * 0.06f;
            zoneRing.SetActive(true);
        }

        void ZoneHide()
        {
            if (zoneRing != null) zoneRing.SetActive(false);
            if (zoneArrow != null) zoneArrow.gameObject.SetActive(false);
            if (zoneTag != null) zoneTag.gameObject.SetActive(false);
        }

        void BuildZoneUi()
        {
            zoneArrow = Ui.Rect("Zone arrow", scopeUi);
            zoneArrow.sizeDelta = new Vector2(150, 150);
            var disc = Ui.Panel("Disc", zoneArrow, new Color(0.86f, 0.15f, 0.12f, 0.92f), true);
            Ui.Place(disc.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(86, 86));
            var ic = new GameObject("Icon", typeof(RectTransform)).AddComponent<Image>();
            ic.transform.SetParent(disc.transform, false);
            ic.sprite = Icons.Get("up");
            ic.raycastTarget = false;
            Ui.Place(ic.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(52, 52));
            zoneArrowText = Ui.Label("Dist", zoneArrow, "", 22, Color.white, true);
            Ui.Place(zoneArrowText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1), new Vector2(0, -50), new Vector2(260, 60));
            zoneArrowText.alignment = TextAnchor.UpperCenter;
            disc.raycastTarget = false; zoneArrowText.raycastTarget = false;

            zoneTag = Ui.Rect("Zone tag", scopeUi);
            zoneTag.sizeDelta = new Vector2(300, 60);
            var bg = Ui.Panel("Bg", zoneTag, new Color(0.86f, 0.15f, 0.12f, 0.85f), false, 2f);
            Ui.Stretch(bg.rectTransform);
            bg.raycastTarget = false;
            zoneTagText = Ui.Label("Text", zoneTag, "", 22, Color.white, true);
            Ui.Stretch(zoneTagText.rectTransform);
            zoneTagText.alignment = TextAnchor.MiddleCenter;
            zoneTagText.raycastTarget = false;
        }

        void ZoneTick()
        {
            if (contract == null || perch == null || camBullet != null || camHoldUntil > 0 || contract.Body == null) { ZoneHide(); return; }
            if (zoneRing == null || !zoneRing.activeSelf) PlaceZone();
            // They walk out of it: Vic's spotter calls in a fresh area.
            var flat = contract.Pos - zoneAt; flat.y = 0;
            if (flat.magnitude > ZoneR * 0.95f) { PlaceZone(); Toast("Vic: \"They moved. New area's marked.\""); }
            if (zoneArrow == null) BuildZoneUi();

            var cam = Rig.Cam;
            float dist = (zoneAt - Eye).magnitude;
            var sp = cam.WorldToScreenPoint(zoneAt + Vector3.up * 2);
            var ui = (RectTransform)scopeUi;
            float k = ui.rect.height / Mathf.Max(1, Screen.height);
            var size = ui.rect.size;
            var c = new Vector2(sp.x * k, sp.y * k) - size / 2;
            bool behind = sp.z < 0;
            if (behind) c = -c;
            float mx = size.x / 2 - 110, my = size.y / 2 - 120;
            bool onScreen = !behind && Mathf.Abs(c.x) < mx && Mathf.Abs(c.y) < my;

            if (onScreen)
            {
                zoneArrow.gameObject.SetActive(false);
                // In the wide view a tag floats over the circle; through the glass it gets out of the way.
                bool tag = !scoped;
                zoneTag.gameObject.SetActive(tag);
                if (tag)
                {
                    zoneTag.anchorMin = zoneTag.anchorMax = new Vector2(0.5f, 0.5f);
                    zoneTag.anchoredPosition = c + new Vector2(0, 46);
                    zoneTagText.text = "Search here · " + Mathf.RoundToInt(dist) + " m";
                }
            }
            else
            {
                zoneTag.gameObject.SetActive(false);
                zoneArrow.gameObject.SetActive(true);
                if (c.sqrMagnitude < 1) c = Vector2.up;
                float s = Mathf.Min(mx / Mathf.Max(0.001f, Mathf.Abs(c.x)), my / Mathf.Max(0.001f, Mathf.Abs(c.y)));
                var edge = c * s;
                zoneArrow.anchorMin = zoneArrow.anchorMax = new Vector2(0.5f, 0.5f);
                zoneArrow.anchoredPosition = edge;
                float ang = Mathf.Atan2(c.y, c.x) * Mathf.Rad2Deg - 90;
                zoneArrow.GetChild(0).localRotation = Quaternion.Euler(0, 0, ang);
                zoneArrowText.text = "Target area\n" + Mathf.RoundToInt(dist) + " m";
            }
        }
    }
}
