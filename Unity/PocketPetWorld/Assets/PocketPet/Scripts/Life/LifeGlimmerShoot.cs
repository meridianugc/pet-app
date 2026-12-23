using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Glimmer's camera. The game camera swings round in front of you and the screen becomes a
    /// viewfinder: drag to move the camera, pick a pose on the dial, tap a filter, press the
    /// shutter. The photo is a real shot of the world, kept on the phone and shown in your feed.
    /// Reels need a tripod: six seconds of you moving while the camera glides past.
    public partial class Life
    {
        bool shooting, shootReel, recording;
        int shootPose, shootFilter, shootLens = 1, lastPose = -1;
        float shootOrbit, shootLift, recT, fovKeep, nearKeep, yawKeep, pitchKeep, distKeep;
        Rect boundsKeep; Vector3 focusKeep; Transform followKeep; CameraRig.View modeKeep;
        RectTransform shootUi;
        Image shootFlash, recDot, recBar;
        Text shootPlaceText, recText, lensText;
        Image poseArt;
        readonly List<Image> filterRings = new List<Image>();
        float[] gradeKeep; Color filterKeep;
        Texture2D shotTex;

        static readonly (string name, string icon, string clip, PocketPet.Gesture.Kind hands)[] Poses =
        {
            ("Natural", "smiling-face-with-sunglasses", "idle", PocketPet.Gesture.Kind.None),
            ("Arms crossed", "busts-in-silhouette", "idle", PocketPet.Gesture.Kind.Arms),
            ("Point at the camera", "round-pushpin", "idle", PocketPet.Gesture.Kind.Point),
            ("Cheer", "party-popper", "victory", PocketPet.Gesture.Kind.None),
            ("Coffee sip", "hot-beverage", "idle", PocketPet.Gesture.Kind.Sip),
            ("On the phone", "mobile-phone", "idle", PocketPet.Gesture.Kind.Text),
            ("Salute", "saluting-face", "idle", PocketPet.Gesture.Kind.Salute),
            ("Talk to the camera", "speech-balloon", "idle", PocketPet.Gesture.Kind.Talk),
            ("Jump shot", "running-shoe", "jump", PocketPet.Gesture.Kind.None),
        };

        static readonly (string name, string hex, Color tint, float sat, float contrast)[] Filters =
        {
            ("None", "#FFFFFF", Color.white, 0, 0),
            ("Golden", "#F2B15C", new Color(1f, 0.9f, 0.74f), 12, 8),
            ("Cool", "#7FB2E8", new Color(0.84f, 0.92f, 1f), 0, 4),
            ("Film", "#C9B08A", new Color(1f, 0.95f, 0.88f), -28, -8),
            ("Mono", "#9A9A9A", Color.white, -100, 18),
            ("Vivid", "#E8497A", Color.white, 38, 14),
            ("Dusk", "#B07CC8", new Color(0.96f, 0.82f, 0.96f), 6, 6),
        };

        string CanShoot() =>
            InCar ? "Get out of the car first" : Sniping ? "Put the rifle away first" : shooting || live ? "You're already filming" : Shooting ? "Not now!" : null;

        void StartShoot(bool reel)
        {
            var why = CanShoot();
            if (why != null) { Toast(why, true); return; }
            if (reel && !Save.glimGear.Contains(1)) { Toast("Reels need a tripod. Spark Lab on Main Street sells them.", true); return; }
            if (!Save.glimOn) { Save.glimOn = true; Save.glimFit = OutfitKey(); }
            Hud.CloseModal();
            shooting = true; shootReel = reel; recording = false;
            shootOrbit = 0; shootLift = 0; shootLens = reel || InStudio || sparkIn ? 1 : 0;
            if (shootPose >= Poses.Length) shootPose = 0;
            You.ResetAll();
            modeKeep = Rig.Mode; boundsKeep = Rig.Bounds; focusKeep = Rig.Focus; followKeep = Rig.FollowTarget; yawKeep = Rig.Yaw; pitchKeep = Rig.Pitch; distKeep = Rig.Distance;
            fovKeep = Rig.Cam.fieldOfView; nearKeep = Rig.Cam.nearClipPlane;
            Rig.Mode = CameraRig.View.Scope;
            Rig.Cam.nearClipPlane = 0.05f;
            if (Lighting.Grade != null) { gradeKeep = new[] { Lighting.Grade.saturation.value, Lighting.Grade.contrast.value }; filterKeep = Lighting.Grade.colorFilter.value; }
            BuildShootUi();
            ApplyPose(shootPose);
            ApplyFilter(shootFilter);
            Hud.Safe.gameObject.SetActive(false);
            shootUi.gameObject.SetActive(true);
            Sfx("ui_open_002", 0.4f);
            if (Save.First("glimshoot")) Toast(reel ? "Pick a pose, then hit record. You'll move for six seconds while the camera glides by." : "Drag to move the camera. Pick a pose and a filter, then tap the shutter.");
        }

        void EndShoot()
        {
            if (!shooting) return;
            shooting = false; recording = false;
            if (shootUi != null) shootUi.gameObject.SetActive(false);
            Hud.Safe.gameObject.SetActive(true);
            if (Lighting.Grade != null && gradeKeep != null) { Lighting.Grade.saturation.value = gradeKeep[0]; Lighting.Grade.contrast.value = gradeKeep[1]; Lighting.Grade.colorFilter.value = filterKeep; }
            Rig.Cam.fieldOfView = fovKeep; Rig.Cam.nearClipPlane = nearKeep;
            Rig.Mode = modeKeep == CameraRig.View.Scope ? CameraRig.View.Overview : modeKeep;
            Rig.Bounds = boundsKeep; Rig.Yaw = yawKeep; Rig.Pitch = pitchKeep; Rig.Distance = distKeep;
            Rig.Focus = You.transform.position; Rig.FollowTarget = followKeep ?? You.transform;
            Rig.Snap();
            if (ShopIn != null) Rig.EnterRoom(You.transform.eulerAngles.y);
            if (You.Hands != null) You.Hands.Set(PocketPet.Gesture.Kind.None);
            You.Look.Play("idle");
        }

        void ShootTick()
        {
            if (!shooting) return;
            if (InCar) { EndShoot(); return; }
            var me = You.transform;
            bool selfie = shootLens == 0;
            float orbit = shootOrbit;
            if (recording)
            {
                recT += Time.deltaTime;
                float t = Mathf.Clamp01(recT / 6f);
                orbit = shootOrbit + Mathf.Lerp(-28, 28, Mathf.SmoothStep(0, 1, t));
                if (recBar != null) recBar.fillAmount = t;
                if (recDot != null) recDot.color = new Color(1, 0.23f, 0.18f, Mathf.PingPong(recT * 2, 1) * 0.6f + 0.4f);
                if (recText != null) recText.text = "REC  0:0" + Mathf.Min(6, Mathf.FloorToInt(recT));
                if (recT >= 2f && recT - Time.deltaTime < 2f) You.Look.Play("victory", true);
                if (recT >= 4.2f && recT - Time.deltaTime < 4.2f) You.Look.Play(shootPose == 8 ? "victory" : "jump", true);
                if (recT >= 6f) { recording = false; StartCoroutine(Snap(true)); }
            }
            float dist = selfie ? 0.85f : 3.1f;
            float h = (selfie ? 1.75f : 1.3f) + shootLift;
            var at = me.position + Quaternion.Euler(0, me.eulerAngles.y + orbit, 0) * Vector3.forward * dist + Vector3.up * h;
            var look = me.position + Vector3.up * (selfie ? 1.58f : 1.05f + shootLift * 0.3f);
            Rig.Cam.transform.SetPositionAndRotation(at, Quaternion.LookRotation(look - at));
            Rig.Cam.fieldOfView = selfie ? 66 : 44;
            if (shootPlaceText != null) shootPlaceText.text = PlaceNow() + (GoldenHour ? "   ☀ golden hour" : "") + (shootReel ? "   ·   trending: " + Trend() : "");
        }

        void BuildShootUi()
        {
            if (shootUi != null) Destroy(shootUi.gameObject);
            filterRings.Clear();
            shootUi = Ui.Rect("Glimmer camera", Hud.Root);
            Ui.Stretch(shootUi);
            float cw = Mathf.Max(1200, Hud.Root.rect.width), fw = 664, side = (cw - fw) / 2;

            // Drag anywhere to move the camera.
            var pad = Ui.Panel("Drag", shootUi, new Color(0, 0, 0, 0));
            Ui.Stretch(pad.rectTransform);
            pad.gameObject.AddComponent<ShopSpin>().Drag = d => { if (recording) return; shootOrbit = Mathf.Clamp(shootOrbit - d.x * 0.22f, -110, 110); shootLift = Mathf.Clamp(shootLift + d.y * 0.004f, -0.7f, 1.0f); };

            // The 4:5 frame: everything outside it is dimmed, with corner marks.
            foreach (int e in new[] { -1, 1 })
            {
                var dim = Ui.Panel("Dim", shootUi, new Color(0, 0, 0, 0.5f)); dim.raycastTarget = false;
                Ui.Place(dim.rectTransform, new Vector2(e < 0 ? 0 : 1, 0.5f), new Vector2(e < 0 ? 0 : 1, 0.5f), Vector2.zero, new Vector2(side, 2000));
            }
            foreach (int ex in new[] { -1, 1 }) foreach (int ey in new[] { -1, 1 })
                {
                    var c = new Vector2(ex * (fw / 2 - 24), ey * (415 - 24));
                    var a = Ui.Panel("Mark", shootUi, new Color(1, 1, 1, 0.9f)); a.raycastTarget = false;
                    Ui.Place(a.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), c + new Vector2(-ex * 18, 0), new Vector2(40, 4));
                    var b = Ui.Panel("Mark", shootUi, new Color(1, 1, 1, 0.9f)); b.raycastTarget = false;
                    Ui.Place(b.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), c + new Vector2(0, -ey * 18), new Vector2(4, 40));
                }

            // Where you are, golden hour, the trend.
            var chip = Ui.Panel("Place", shootUi, new Color(0, 0, 0, 0.45f), false, 3f); chip.raycastTarget = false;
            Ui.Place(chip.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -16), new Vector2(620, 44));
            shootPlaceText = Ui.Label("Text", chip.transform, "", 20, Color.white, true);
            Hud.Fit(shootPlaceText, 12);
            Ui.Stretch(shootPlaceText.rectTransform, 12, 12, 0, 0);

            var close = Hud.RoundButton(shootUi, "close", new Color(0, 0, 0, 0.55f), Color.white, 84, () => { if (!recording) EndShoot(); }, out _);
            Ui.Place((RectTransform)close.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(26, -22), new Vector2(84, 84));

            // Right side: pose, shutter, lens.
            float rx = -side / 2;
            var pose = Ui.Panel("Pose", shootUi, new Color(0, 0, 0, 0.5f), true);
            Ui.Place(pose.rectTransform, new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(rx, 210), new Vector2(118, 118));
            pose.gameObject.AddComponent<Button>().onClick.AddListener(() => { if (!recording) OpenPoses(); });
            poseArt = Hud.Art(pose.transform, ActIcons.Art(Poses[shootPose].icon), Vector2.zero, 72);
            var pl = Ui.Label("Label", shootUi, "Pose", 18, Color.white, true); pl.raycastTarget = false;
            Ui.Place(pl.rectTransform, new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(rx, 136), new Vector2(160, 26));

            var ring = Ui.Panel("Shutter", shootUi, Color.white, true);
            Ui.Place(ring.rectTransform, new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(rx, 0), new Vector2(150, 150));
            var inner = Ui.Panel("Button", ring.transform, shootReel ? new Color(0.92f, 0.22f, 0.2f) : new Color(0.93f, 0.93f, 0.93f), true);
            Ui.Place(inner.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(120, 120));
            var hole = Ui.Panel("Gap", ring.transform, new Color(0.1f, 0.1f, 0.12f), true); hole.raycastTarget = false;
            Ui.Place(hole.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(132, 132));
            hole.transform.SetSiblingIndex(0);
            ring.gameObject.AddComponent<Button>().onClick.AddListener(Shutter);

            var lens = Ui.Panel("Lens", shootUi, new Color(0, 0, 0, 0.5f), true);
            Ui.Place(lens.rectTransform, new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(rx, -200), new Vector2(104, 104));
            lens.gameObject.AddComponent<Button>().onClick.AddListener(() => { if (recording) return; shootLens = 1 - shootLens; lensText.text = shootLens == 0 ? "Selfie" : "Wide"; Sfx("ui_click_002", 0.4f); });
            Hud.Art(lens.transform, ActIcons.Art(shootLens == 0 ? "mobile-phone" : "camera"), Vector2.zero, 60);
            lensText = Ui.Label("Label", shootUi, shootLens == 0 ? "Selfie" : "Wide", 18, Color.white, true); lensText.raycastTarget = false;
            Ui.Place(lensText.rectTransform, new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(rx, -270), new Vector2(160, 26));

            // Left side: the filters, as color chips.
            float lx = side / 2;
            for (int i = 0; i < Filters.Length; i++)
            {
                int k = i; var f = Filters[i];
                float y = 300 - i * 96;
                var halo = Ui.Panel("Ring", shootUi, Hud.Gold, true);
                Ui.Place(halo.rectTransform, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(lx, y), new Vector2(72, 72));
                halo.enabled = i == shootFilter;
                filterRings.Add(halo);
                var sw = Ui.Panel("Filter", shootUi, Shapes.Hex(f.hex), true);
                Ui.Place(sw.rectTransform, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(lx, y), new Vector2(62, 62));
                sw.gameObject.AddComponent<Button>().onClick.AddListener(() => { ApplyFilter(k); Sfx("ui_click_002", 0.35f); });
                var nm = Ui.Label("Name", shootUi, f.name, 15, Color.white, true); nm.raycastTarget = false;
                Ui.Place(nm.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(lx + 40, y), new Vector2(90, 24));
                nm.alignment = TextAnchor.MiddleLeft;
            }

            // Recording: a red dot, the time and a bar across the top of the frame.
            recDot = Ui.Panel("Rec", shootUi, new Color(1, 0.23f, 0.18f), true); recDot.raycastTarget = false;
            Ui.Place(recDot.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(fw / 2 - 120, -90), new Vector2(20, 20));
            recText = Ui.Label("Time", shootUi, "REC  0:00", 20, Color.white, true, TextAnchor.MiddleLeft); recText.raycastTarget = false;
            Ui.Place(recText.rectTransform, new Vector2(0.5f, 1), new Vector2(0, 0.5f), new Vector2(fw / 2 - 104, -90), new Vector2(140, 28));
            var barBg = Ui.Panel("Bar", shootUi, new Color(1, 1, 1, 0.25f)); barBg.raycastTarget = false;
            Ui.Place(barBg.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -70), new Vector2(fw - 40, 6));
            recBar = Ui.Panel("Fill", barBg.transform, new Color(1, 0.3f, 0.25f)); recBar.raycastTarget = false;
            recBar.type = Image.Type.Filled; recBar.fillMethod = Image.FillMethod.Horizontal; recBar.fillAmount = 0;
            Ui.Stretch(recBar.rectTransform);
            foreach (var g in new Graphic[] { recDot, recText, barBg }) g.gameObject.SetActive(shootReel);

            shootFlash = Ui.Panel("Flash", shootUi, new Color(1, 1, 1, 0)); shootFlash.raycastTarget = false;
            Ui.Stretch(shootFlash.rectTransform);
        }

        void OpenPoses()
        {
            var items = new List<RadialDial.Item>();
            for (int i = 0; i < Poses.Length; i++)
            {
                int k = i; var p = Poses[i];
                items.Add(new RadialDial.Item { Label = p.name, Icon = p.icon, Current = k == shootPose, Pick = () => ApplyPose(k) });
            }
            Hud.OpenDial("Pose", items, new RadialDial.Options { Icon = "camera-with-flash" });
        }

        void ApplyPose(int k)
        {
            shootPose = k;
            var p = Poses[k];
            if (You.Hands != null) You.Hands.Set(p.hands);
            You.Look.Play(p.clip, true);
            if (poseArt != null) poseArt.sprite = ActIcons.Art(p.icon);
        }

        void ApplyFilter(int k)
        {
            shootFilter = k;
            for (int i = 0; i < filterRings.Count; i++) filterRings[i].enabled = i == k;
            if (Lighting.Grade == null || gradeKeep == null) return;
            var f = Filters[k];
            Lighting.Grade.saturation.value = Mathf.Clamp(gradeKeep[0] + f.sat, -100, 100);
            Lighting.Grade.contrast.value = Mathf.Clamp(gradeKeep[1] + f.contrast, -100, 100);
            Lighting.Grade.colorFilter.value = f.tint;
        }

        void Shutter()
        {
            if (!shooting || recording || Hud.Busy) return;
            if (shootReel) { recording = true; recT = 0; Sfx("ui_pluck_001", 0.5f); return; }
            StartCoroutine(Snap(false));
        }

        /// Shoots the frame into a picture (the game camera draws one frame into it), then reviews it.
        IEnumerator Snap(bool reel)
        {
            Sfx("ui_click_002", 0.9f);
            var rt = new RenderTexture(432, 540, 24) { antiAliasing = 2, name = "Glimmer shot" };
            shootUi.gameObject.SetActive(false);
            yield return null;
            // Draw one frame straight into the picture (no waiting for the end of the frame, which some players never reach).
            var was = Rig.Cam.targetTexture;
            Rig.Cam.targetTexture = rt;
            Rig.Cam.Render();
            Rig.Cam.targetTexture = was;
            shootUi.gameObject.SetActive(true);
            if (shotTex != null) Destroy(shotTex);
            shotTex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            var keep = RenderTexture.active;
            RenderTexture.active = rt; shotTex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); shotTex.Apply();
            RenderTexture.active = keep;
            rt.Release(); Destroy(rt);
            for (float t = 0; t < 0.35f; t += Time.unscaledDeltaTime) { shootFlash.color = new Color(1, 1, 1, 0.9f * (1 - t / 0.35f)); yield return null; }
            shootFlash.color = new Color(1, 1, 1, 0);
            Review(reel);
        }

        /// What made this post good, as picture chips: (icon, words, bonus).
        List<(string icon, string text, float bonus)> PostBonuses(bool reel)
        {
            var list = new List<(string, string, float)>();
            string place = PlaceNow();
            bool scenic = AwayAbroad() || You.transform.position.x < Mtn.East - 6;
            foreach (var w in new[] { "Pier", "Beach", "Palm", "Downtown", "Skyline", "Harbor", "Marina", "Club", "Lounge", "Villa", "Manor", "Circuit", "Dragway", "Drift", "Garage", "Bay" }) if (place.Contains(w)) scenic = true;
            if (InStudio || sparkIn) list.Add(("camera-with-flash", sparkIn ? "Spark Lab's set" : "Your studio", sparkIn ? 0.4f : 0.1f));
            else if (scenic) list.Add(("sunset", "Great spot", 0.3f));
            bool newPlace = true; int seen = 0;
            for (int i = Save.glimFeed.Count - 1; i >= 0 && seen < 3; i--, seen++) if (Save.glimFeed[i].Split('|')[1] == place) newPlace = false;
            if (newPlace && Save.glimFeed.Count > 0) list.Add(("world-map", "Somewhere new", 0.2f));
            else if (!newPlace) list.Add(("thinking-face", "Same spot again", -0.15f));
            float h = Save.minute / 60f;
            bool night = h >= 20 || h < 5;
            if (GoldenHour) list.Add(("sun", "Golden hour", 0.25f));
            else if (night && (place.Contains("Downtown") || place.Contains("Skyline") || place.Contains("Bay") || InClub)) list.Add(("night-with-stars", "City lights", 0.15f));
            var f = Filters[shootFilter].name;
            if ((f == "Golden" && GoldenHour) || (f == "Mono" && night) || (f == "Vivid" && (place.Contains("Palm") || place.Contains("Beach"))) || (f == "Film" && scenic)) list.Add(("artist-palette", f + " filter fits", 0.1f));
            if (shootPose != lastPose && shootPose != 0) list.Add((Poses[shootPose].icon, "Fresh pose", 0.1f));
            if (OutfitKey() != Save.glimFit) list.Add(("t-shirt", "New outfit", 0.15f));
            if (mate != null && Linked && (mate.transform.position - You.transform.position).magnitude < 3.5f) list.Add(("red-heart", "With " + MateName, 0.4f));
            if (Mochi != null && !MochiAway && (Mochi.transform.position - You.transform.position).magnitude < 3f) list.Add(("dog-face", "Mochi cameo", 0.2f));
            int gear = reel ? GearSum(g => g.Reel, InStudio) : GearSum(g => g.Photo, InStudio);
            if (gear > 0) list.Add(("light-bulb", "Your gear", gear / 100f));
            int cre = SkillLevel(Skill.Creativity);
            if (cre > 0) list.Add(("artist-palette", "Creativity " + cre, cre * 0.04f));
            if (reel && TrendFits()) list.Add(("chart-increasing", "On trend", 0.5f));
            return list;
        }

        bool TrendFits()
        {
            float h = Save.minute / 60f; string place = PlaceNow();
            switch (Trend())
            {
                case "outfit check": return OutfitKey() != Save.glimFit;
                case "golden hour": return GoldenHour;
                case "car spotting": return MyCar != null && (MyCar.transform.position - You.transform.position).magnitude < 8;
                case "coffee runs": return shootPose == 4;
                case "city nights": return (h >= 20 || h < 5) && (place.Contains("Downtown") || place.Contains("Skyline") || place.Contains("Bay"));
                case "beach days": return place.Contains("Palm") || place.Contains("Beach");
                case "pet cameos": return Mochi != null && !MochiAway && (Mochi.transform.position - You.transform.position).magnitude < 3f;
                case "couple goals": return mate != null && Linked && (mate.transform.position - You.transform.position).magnitude < 3.5f;
            }
            return false;
        }

        /// The photo, big, with what makes it good. Post it or try again.
        void Review(bool reel)
        {
            var bonus = PostBonuses(reel);
            Hud.OpenModal(reel ? "Your reel" : "Your photo", new Vector2(1180, 700), out var body);
            var frame = Ui.Panel("Frame", body, Color.white, false, 2f);
            Ui.Place(frame.rectTransform, TopLeft, TopLeft, new Vector2(0, 0), new Vector2(440, 550));
            var img = Ui.Rect("Photo", frame.transform).gameObject.AddComponent<RawImage>();
            img.texture = shotTex; img.raycastTarget = false;
            Ui.Place(img.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(424, 530));
            if (reel) Hud.Art(frame.transform, ActIcons.Art("clapper-board"), new Vector2(170, 225), 52);
            var who = Ui.Label("Who", body, Handle + "  ·  " + PlaceNow(), 24, Color.white, true, TextAnchor.UpperLeft);
            Hud.Fit(who, 14);
            Ui.Place(who.rectTransform, TopLeft, TopLeft, new Vector2(470, 0), new Vector2(640, 34));
            for (int i = 0; i < bonus.Count && i < 12; i++)
            {
                var b = bonus[i];
                float x = 470 + (i % 4) * 160, y = -50 - (i / 4) * 150;
                var cell = Ui.Panel("Chip", body, new Color(1, 1, 1, b.bonus < 0 ? 0.03f : 0.08f), false, 2f); cell.raycastTarget = false;
                Ui.Place(cell.rectTransform, TopLeft, TopLeft, new Vector2(x, y), new Vector2(150, 140));
                Hud.Art(cell.transform, ActIcons.Art(b.icon), new Vector2(0, 26), 62);
                var t = Ui.Label("Text", cell.transform, b.text, 16, Color.white, true); Hud.Fit(t, 10);
                Ui.Place(t.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(140, 24));
                var v = Ui.Label("Bonus", cell.transform, (b.bonus >= 0 ? "+" : "") + Mathf.RoundToInt(b.bonus * 100) + "%", 20, b.bonus >= 0 ? Hud.Mint : new Color(1, 0.5f, 0.45f), true);
                Ui.Place(v.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 6), new Vector2(140, 26));
            }
            if (bonus.Count == 0) { var none = Ui.Label("None", body, "A nice everyday post. Golden hour, a great spot, a new outfit, your partner or Mochi in the shot, and gear from Spark Lab all bring more likes.", 20, Hud.Muted, false, TextAnchor.UpperLeft); Ui.Place(none.rectTransform, TopLeft, TopLeft, new Vector2(470, -60), new Vector2(620, 120)); }
            var deal = Save.glimDeal >= 0 && Save.glimDeal < Deals.Length ? Deals[Save.glimDeal] : null;
            if (deal != null)
            {
                bool fits = deal.Kind == (reel ? 1 : 0) && deal.Fits(this);
                var d = Ui.Label("Deal", body, (fits ? "✓ This is what " + deal.Brand + " asked for" : deal.Brand + " deal: " + deal.Ask), 18, fits ? Hud.Gold : Hud.Muted, true, TextAnchor.UpperLeft);
                Hud.Fit(d, 11);
                Ui.Place(d.rectTransform, TopLeft, TopLeft, new Vector2(470, -510), new Vector2(640, 44));
            }
            var post = Hud.Pill(body, "Post it", Hud.Mint, new Color(0.05f, 0.1f, 0.08f), 26, () => { Hud.CloseModal(); PostIt(reel, bonus); });
            Ui.Place((RectTransform)post.transform, TopLeft, TopLeft, new Vector2(470, -580), new Vector2(300, 70));
            var again = Hud.Pill(body, "Try again", new Color(1, 1, 1, 0.14f), Color.white, 24, () => Hud.CloseModal());
            Ui.Place((RectTransform)again.transform, TopLeft, TopLeft, new Vector2(790, -580), new Vector2(240, 70));
        }

        void PostIt(bool reel, List<(string icon, string text, float bonus)> bonus)
        {
            float q = reel ? 1.6f : 1f;
            foreach (var b in bonus) q *= 1 + b.bonus;
            float reach = 40 + Save.glimFollowers * 0.16f;
            bool viral = UnityEngine.Random.value < 0.07f + (reel ? 0.03f : 0);
            int likes = Mathf.Max(3, Mathf.RoundToInt(reach * 0.35f * q * UnityEngine.Random.Range(0.85f, 1.2f) * (viral ? UnityEngine.Random.Range(3f, 7f) : 1)));
            int gain = Mathf.RoundToInt(likes * (Save.glimFollowers < 1000 ? 0.16f : 0.1f));
            int pay = Save.glimFollowers >= 1000 ? Mathf.RoundToInt(likes * 0.01f) : 0;

            int id = Save.glimPosts++;
            if (reel) Save.glimReels++;
            try
            {
                Directory.CreateDirectory(GlimDir);
                if (shotTex == null) throw new Exception("no picture taken");
                File.WriteAllBytes(Path.Combine(GlimDir, id + ".jpg"), shotTex.EncodeToJPG(84));
                var keep = new Texture2D(2, 2); keep.LoadImage(shotTex.EncodeToJPG(84)); glimPics[id] = keep;
                if (id >= 40) { var old = Path.Combine(GlimDir, (id - 40) + ".jpg"); if (File.Exists(old)) File.Delete(old); glimPics.Remove(id - 40); }
            }
            catch (Exception e) { Debug.LogWarning("Glimmer photo not saved: " + e.Message); }
            Save.glimFeed.Add(id + "|" + PlaceNow().Replace("|", " ") + "|" + likes + "|" + Filters[shootFilter].name + "|" + (reel ? 1 : 0));
            while (Save.glimFeed.Count > 40) Save.glimFeed.RemoveAt(0);
            Save.glimFollowers += gain;
            Save.glimBest = Mathf.Max(Save.glimBest, likes);
            Save.glimLastDay = Save.day;
            if (pay > 0) { HustleEarn(pay); Save.glimEarned += pay; }
            lastPose = shootPose;
            CheckDeal(reel ? 1 : 0);
            Save.glimFit = OutfitKey();
            Save.needs[(int)Need.Fun] = Mathf.Min(100, Save.needs[(int)Need.Fun] + 8);
            GainXp(Skill.Creativity, reel ? 45 : 25);
            Sfx(viral ? "jingle_skill" : "ui_pluck_001", 0.6f);
            Toast((viral ? "It went viral! " : "Posted! ") + "♥ " + Short(likes) + "  ·  +" + Short(gain) + " followers" + (pay > 0 ? "  ·  +$" + pay : ""));
            Save.Write();
        }
    }
}
