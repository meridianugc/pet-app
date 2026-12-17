using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// The town map: open it from the Map button (on foot) or by tapping the minimap
    /// (driving). Pick a place or tap anywhere to set a waypoint; a blue beam marks it in
    /// the world, an arrow at the top of the screen points the way, and it clears when you arrive.
    public partial class Life
    {
        Vector3? waypoint;
        string waypointName;
        GameObject wayBeam;
        RectTransform navPill, navArrow;
        Text navText;
        RectTransform mapArea;
        float mapScale;
        Rect mapWorld;

        void SetUpMap()
        {
            Hud.MapPressed += OpenMap;
            Dash.MapPressed += OpenMap;

            // A tall see-through beam with a bobbing pin, so the spot shows from far away.
            wayBeam = new GameObject("Waypoint beam");
            wayBeam.transform.SetParent(transform, false);
            var glow = Shapes.Glow(DriveHud.WayColor);
            var beam = Shapes.Cylinder(wayBeam.transform, new Vector3(0, 6, 0), new Vector3(0.5f, 6, 0.5f), glow, "Beam");
            var r = beam.GetComponent<Renderer>();
            var m = new Material(r.sharedMaterial);
            var c = DriveHud.WayColor; c.a = 0.35f;
            m.color = c;
            if (m.HasProperty("_Surface")) { m.SetFloat("_Surface", 1); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = 3000; m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha); m.SetInt("_ZWrite", 0); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); }
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Shapes.Cylinder(wayBeam.transform, new Vector3(0, 0.03f, 0), new Vector3(2.2f, 0.02f, 2.2f), glow, "Ring").GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var pin = Shapes.Ball(wayBeam.transform, new Vector3(0, 3, 0), 0.9f, glow, "Pin");
            pin.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            wayBeam.SetActive(false);

            // The guide pill at the top: an arrow that points the way and the distance left.
            var pill = Hud.Card("Nav", Hud.Root, Hud.Glass);
            navPill = pill.rectTransform;
            Ui.Place(navPill, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -92), new Vector2(420, 62));
            var disc = Ui.Panel("Disc", pill.transform, DriveHud.WayColor, true);
            disc.type = Image.Type.Simple; disc.raycastTarget = false;
            Ui.Place(disc.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(46, 46));
            var arrow = new GameObject("Arrow", typeof(RectTransform)).AddComponent<Image>();
            arrow.transform.SetParent(disc.transform, false);
            arrow.sprite = Icons.Get("play1"); arrow.raycastTarget = false;
            Ui.Place(arrow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30, 30));
            navArrow = arrow.rectTransform;
            navText = Ui.Label("Text", pill.transform, "", 24, Color.white, true, TextAnchor.MiddleLeft);
            Ui.Stretch(navText.rectTransform, 68, 56, 4, 4);
            var x = Hud.Pill(pill.transform, "×", new Color(1, 1, 1, 0.12f), Color.white, 26, () => ClearWaypoint(false));
            x.GetComponent<Shadow>().enabled = false;
            Ui.Place((RectTransform)x.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-8, 0), new Vector2(44, 44));
            navPill.gameObject.SetActive(false);
        }

        Vector3 MePos => InCar && MyCar != null ? MyCar.transform.position : You.transform.position;

        Action wayArrive;

        public void SetWaypoint(Vector3 at, string name, Action arrive = null)
        {
            wayArrive = arrive;
            at.y = 0;
            waypoint = at;
            waypointName = name;
            wayBeam.transform.position = at;
            wayBeam.SetActive(true);
            Dash.SetWaypoint(at);
            navPill.gameObject.SetActive(true);
            navPill.localScale = Vector3.one * 1.12f;
            Sfx("ui_select_003", 0.5f);
            routeClock = 0;
            Toast("Waypoint set: " + name + (InCar ? ". Follow the blue line." : ". Follow the blue arrow."));
        }

        void ClearWaypoint(bool arrived)
        {
            if (waypoint == null) return;
            if (arrived) { Toast("You made it to " + waypointName + "!"); Sfx("jingle_skill", 0.5f); Burst(waypoint.Value + Vector3.up * 1.5f, DriveHud.WayColor); }
            var then = arrived ? wayArrive : null;
            wayArrive = null;
            then?.Invoke();
            waypoint = null;
            wayBeam.SetActive(false);
            Dash.SetWaypoint(null);
            navPill.gameObject.SetActive(false);
        }

        void MapTick()
        {
            RouteTick(waypoint != null && InCar && !Inside);
            if (waypoint == null) return;
            if (Inside) { navPill.gameObject.SetActive(false); return; }
            navPill.gameObject.SetActive(true);
            var me = MePos;
            var d = waypoint.Value - me; d.y = 0;
            float dist = d.magnitude;
            if (dist < (InCar ? 9f : 3.5f)) { ClearWaypoint(true); return; }
            // Point the arrow the way to go, relative to where the camera looks.
            var fwd = Rig.Cam.transform.forward; fwd.y = 0;
            float ang = Vector3.SignedAngle(fwd.sqrMagnitude > 0.001f ? fwd : Vector3.forward, d, Vector3.up);
            navArrow.localRotation = Quaternion.Euler(0, 0, 90 - ang);
            navArrow.gameObject.SetActive(!InCar);   // driving: the blue line on the road shows the way
            string far = dist >= 100 ? (Mathf.Round(dist / 10) * 10).ToString("0") + " m" : Mathf.RoundToInt(dist) + " m";
            navText.text = waypointName + "  ·  " + far;
            navPill.localScale = Vector3.Lerp(navPill.localScale, Vector3.one, Time.unscaledDeltaTime * 6);
            wayBeam.transform.GetChild(2).localPosition = new Vector3(0, 3 + Mathf.Sin(Time.time * 2.5f) * 0.35f, 0);
            float s = Mathf.Lerp(1f, 2.4f, Mathf.InverseLerp(20, 150, dist));   // bigger from far away
            wayBeam.transform.localScale = new Vector3(s, 1, s);
        }

        // ---------- The big map ----------

        public void OpenMap()
        {
            if (Inside) { Toast("Head outside to use the map."); return; }
            var card = Hud.OpenModal("Map", new Vector2(1560, 780), out var body);
            var w = Town.World;
            mapWorld = w;
            float areaW = 1000, areaH = 650;
            mapScale = Mathf.Min(areaW / w.width, areaH / w.height);
            var frame = Ui.Panel("Map", body, Shapes.Hex("#7FAF72"), false, 2f);
            Ui.Place(frame.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 0), new Vector2(w.width * mapScale, w.height * mapScale));
            frame.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            mapArea = frame.rectTransform;
            var shapes = new List<(Rect area, Color color, int layer)>(Town.Map);
            shapes.Sort((a, b) => a.layer.CompareTo(b.layer));
            foreach (var (area, color, layer) in shapes)
            {
                if (layer == 0) continue;
                var img = Ui.Panel("Shape", frame.transform, color, false, 6f);
                if (layer >= 2) img.sprite = null;
                img.raycastTarget = false;
                Ui.Place(img.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), MapPoint(area.center), area.size * mapScale);
            }
            // Tap anywhere on the map to drop a waypoint there.
            var tap = frame.gameObject.AddComponent<Button>();
            tap.transition = Selectable.Transition.None;
            tap.onClick.AddListener(() =>
            {
                Vector2 screen = Input.touchCount > 0 ? Input.GetTouch(0).position : (Vector2)Input.mousePosition;
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(mapArea, screen, null, out var local)) return;
                var world = new Vector3(local.x / mapScale + mapWorld.center.x, 0, local.y / mapScale + mapWorld.center.y);
                Hud.CloseModal();
                SetWaypoint(world, NearPlace(world));
            });
            var labelRects = new List<Rect>();
            foreach (var (at, color, label) in Town.Pins)
            {
                var dot = Ui.Panel("Pin", frame.transform, Color.white, true);
                dot.type = Image.Type.Simple; dot.raycastTarget = false;
                Ui.Place(dot.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), MapPoint(at), new Vector2(24, 24));
                var rim = Ui.Panel("Fill", dot.transform, color, true);
                rim.type = Image.Type.Simple; rim.raycastTarget = false;
                Ui.Stretch(rim.rectTransform, 3, 3, 3, 3);
                var name = Ui.Label("Label", frame.transform, label, 16, Color.white, true, TextAnchor.MiddleCenter);
                name.raycastTarget = false;
                // Keep labels from piling on top of each other: try above, below, then the sides.
                float lw = label.Length * 9 + 16;
                var spot = MapPoint(at) + new Vector2(0, 22);
                foreach (var off in new[] { new Vector2(0, 22), new Vector2(0, -24), new Vector2(lw / 2 + 14, 0), new Vector2(-lw / 2 - 14, 0), new Vector2(0, 44), new Vector2(0, -46) })
                {
                    var r = new Rect(MapPoint(at) + off - new Vector2(lw / 2, 11), new Vector2(lw, 22));
                    if (!labelRects.Exists(o => o.Overlaps(r))) { spot = MapPoint(at) + off; labelRects.Add(r); break; }
                }
                Ui.Place(name.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), spot, new Vector2(lw, 24));
                var sh = name.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, 0.75f); sh.effectDistance = new Vector2(1, -1.5f);
            }
            if (waypoint != null)
            {
                var wp = new GameObject("Waypoint", typeof(RectTransform)).AddComponent<Image>();
                wp.transform.SetParent(frame.transform, false);
                wp.sprite = Icons.Get("pin"); wp.color = DriveHud.WayColor; wp.raycastTarget = false;
                Ui.Place(wp.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), MapPoint(new Vector2(waypoint.Value.x, waypoint.Value.z)), new Vector2(40, 40));
                wp.rectTransform.pivot = new Vector2(0.5f, 0.25f);
                wp.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.5f);
            }
            // You.
            var me = MePos;
            var you = new GameObject("You", typeof(RectTransform)).AddComponent<Image>();
            you.transform.SetParent(frame.transform, false);
            you.sprite = Icons.Get("play1"); you.color = Color.white; you.raycastTarget = false;
            var mp = MapPoint(new Vector2(Mathf.Clamp(me.x, w.xMin + 2, w.xMax - 2), Mathf.Clamp(me.z, w.yMin + 2, w.yMax - 2)));
            Ui.Place(you.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), mp, new Vector2(30, 30));
            float heading = InCar ? MyCar.transform.eulerAngles.y : You.transform.eulerAngles.y;
            you.rectTransform.localRotation = Quaternion.Euler(0, 0, 90 - heading);
            var halo = Ui.Panel("Halo", frame.transform, new Color(1, 1, 1, 0.3f), true);
            halo.type = Image.Type.Simple; halo.raycastTarget = false;
            Ui.Place(halo.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), mp, new Vector2(46, 46));
            halo.transform.SetSiblingIndex(you.transform.GetSiblingIndex());
            var hint = Ui.Label("Hint", body, "Tap a place on the list, or anywhere on the map, to set a waypoint.", 18, Hud.Muted, false, TextAnchor.UpperLeft);
            Ui.Place(hint.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -w.height * mapScale - 8), new Vector2(1000, 26));

            // Places, nearest first.
            float listX = w.width * mapScale + 24, listW = 1492 - listX;
            var head = Ui.Label("Places", body, "PLACES", 18, Hud.Muted, true, TextAnchor.UpperLeft);
            Ui.Place(head.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(listX, 0), new Vector2(listW, 26));
            var places = new List<(Vector2 at, Color color, string label)>(Town.Pins);
            var me2 = new Vector2(me.x, me.z);
            places.Sort((a, b) => (a.at - me2).sqrMagnitude.CompareTo((b.at - me2).sqrMagnitude));
            // Your homes always sit at the top of the list.
            int Rank(string l) => l == "Home" ? 0 : l.Contains("cottage") || l.Contains("Cottage") ? 1 : l == "Your villa" ? 2 : 9;
            var homes = places.FindAll(p => Rank(p.label) < 9);
            homes.Sort((a, b) => Rank(a.label).CompareTo(Rank(b.label)));
            places.RemoveAll(p => Rank(p.label) < 9);
            places.InsertRange(0, homes);
            int rows = Mathf.Min(places.Count, waypoint != null ? 10 : 11);
            for (int i = 0; i < rows; i++)
            {
                var (at, color, label) = places[i];
                var row = Hud.Card("Place", body, new Color(1, 1, 1, 0.07f));
                Ui.Place(row.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(listX, -32 - i * 54), new Vector2(listW, 48));
                var dot = Ui.Panel("Dot", row.transform, color, true);
                dot.type = Image.Type.Simple; dot.raycastTarget = false;
                Ui.Place(dot.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(18, 18));
                var n = Ui.Label("Name", row.transform, label, 21, Color.white, true, TextAnchor.MiddleLeft);
                Ui.Stretch(n.rectTransform, 44, 110, 2, 2);
                float dist = (at - me2).magnitude;
                var dl = Ui.Label("Dist", row.transform, dist < 1000 ? Mathf.RoundToInt(dist) + " m" : (dist / 1000).ToString("0.0") + " km", 18, Hud.Muted, false, TextAnchor.MiddleRight);
                Ui.Stretch(dl.rectTransform, listW - 110, 16, 2, 2);
                var b = row.gameObject.AddComponent<Button>();
                var place = (at, label);
                b.onClick.AddListener(() => { Hud.CloseModal(); SetWaypoint(new Vector3(place.at.x, 0, place.at.y), place.label); });
            }
            if (waypoint != null)
            {
                var clear = Hud.Pill(body, "Clear waypoint", new Color(1, 1, 1, 0.14f), Color.white, 22, () => { ClearWaypoint(false); Hud.CloseModal(); });
                Ui.Place((RectTransform)clear.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(listX, -32 - rows * 54 - 6), new Vector2(listW, 52));
            }
        }

        Vector2 MapPoint(Vector2 world) => (world - mapWorld.center) * mapScale;

        /// A friendly name for a dropped pin: the nearest place, or the district.
        string NearPlace(Vector3 at)
        {
            var p = new Vector2(at.x, at.z);
            string best = null; float bestD = 14;
            foreach (var (pin, _, label) in Town.Pins) { float d = (pin - p).magnitude; if (d < bestD) { bestD = d; best = label; } }
            return best ?? Town.District(at);
        }

        IEnumerator MapShots(Func<string, float, IEnumerator> snap)
        {
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            Save.minute = 10 * 60;
            You.Place(new Vector3(5.5f, 0, -8.5f), 180);
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Yaw = 0; Rig.Pitch = 48; Rig.Distance = 13;
            OpenMap();
            yield return snap("89-map", 1.5f);
            Hud.CloseModal();
            SetWaypoint(new Vector3(-24, 0, -50.5f), "Fresh Basket");
            You.Place(new Vector3(-4, 0, -16.6f), 250);
            Rig.FollowTarget = You.transform; Rig.Focus = You.transform.position; Rig.Yaw = 250; Rig.Pitch = 40; Rig.Distance = 14;
            Rig.Snap();
            yield return snap("90-waypoint-walk", 2.5f);
            EnterCar();
            yield return snap("91-waypoint-drive", 2.5f);
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = (MePos + waypoint.Value) / 2; Rig.Yaw = 0; Rig.Pitch = 72; Rig.Distance = 70;
            yield return snap("91b-route-line", 2.0f);
            ExitCar();
            ClearWaypoint(false);
        }
    }
}
