using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tours of the West. "westlook" and "westfar": pictures at eye level and from afar, with draw counts, memory and
    /// a walk down the pier (1700-1779). "westdrive": from Pinecrest through the tunnel, up the coast highway and home again,
    /// watching for jolts, pieces that come too late and slow steps. "westmem": eight round trips, memory after each.
    public partial class Life
    {
        /// Eye and target in shore metres (West.cs), heights above the ground there unless `up` says above zero.
        static (string name, float hour, bool up, Vector3 eye, Vector3 target, float fov)[] WestViews(string tour) => tour == "westhills" ? HillViews() : tour == "westhillhouses" ? HillHouseViews() : tour == "westmansions" ? MansionViews() : tour == "westgetty" ? GettyViews() : tour == "westvilla" ? VillaViews() : tour == "westgriffith" ? GriffithViews() : tour == "westpasadena" ? PasadenaViews() : tour == "westnorth" ? NorthViews() : tour == "westeast" ? EastViews() : tour == "westsouthbay" ? SouthBayViews() : tour == "westmarina" ? MarinaViews() : tour == "westarlington" ? ArlingtonViews() : tour == "westcountry" ? CountryViews() : tour == "westlife" ? PlaceViews() : tour == "westheavy" ? Array.FindAll(CityViews(), v => v.Item1.StartsWith("3313")).Concat(Array.FindAll(LotViews(), v => v.Item1.StartsWith("3412") || v.Item1.StartsWith("3423"))).ToArray() : tour == "westcity" ? CityViews() : tour == "westlots" ? LotViews() : tour == "westvalley" || tour == "westlamore" ? ValleyViews(tour) : tour == "westshore" ? ShoreViews() : tour == "westroads" ? WestRoadViews() : tour == "westfive" ? FiveViews() : tour == "westvenice" ? VeniceViews() : tour == "westvillage" ? VillageViews() : tour == "westmalibu" ? MalibuViews() : tour == "westla" || tour == "westla2" ? LaViews(tour) : tour.StartsWith("westtexas") ? TexasViews(tour) : tour.StartsWith("westmountains") ? MountainViews(tour) : tour == "westdesert" || tour == "westdesert2" ? DesertViews(tour) : tour == "westfreeways" ? FreewayViews() : tour == "westlook" ? new[]
        {
            ("1700-pier-arch", 13f, false, V3(3, 1.7f, 74), V3(0, 7, 40), 66f),
            ("1701-ocean-ave", 13f, false, V3(-30, 1.7f, 74), V3(-130, 5, 70), 66f),
            ("1702-ocean-shops-close", 13f, false, V3(-150, 1.7f, 71), V3(-156, 2.8f, 82), 70f),
            ("1703-santa-monica-blvd", 13f, false, V3(-196, 1.7f, 90), V3(-203, 6, 200), 66f),
            ("1704-second-street", 13f, false, V3(-320, 1.7f, 130), V3(-420, 5, 141), 66f),
            ("1705-park", 13f, false, V3(-260, 1.7f, 44), V3(-340, 3, 38), 70f),
            ("1706-park-rail-view", 13f, false, V3(-420, 1.7f, 30), V3(-200, -14, -160), 70f),
            ("1707-bridge-down", 13f, true, V3(0, 19.4f, 42), V3(0, 8, -60), 66f),
            ("1708-pier-deck", 13f, true, V3(0, 8.7f, -50), V3(-4, 11, -150), 70f),
            ("1709-pier-park", 13f, true, V3(8, 8.7f, -170), V3(-50, 16, -190), 74f),
            ("1710-wheel", 13f, true, V3(-6, 8.7f, -224), V3(28, 22, -200), 78f),
            ("1711-pier-end", 13f, true, V3(0, 8.7f, -285), V3(0, 8, -330), 70f), ("1711b-end-of-the-trail", 13f, true, V3(1.5f, 8.7f, -262), V3(0, 9, -285), 70f),
            ("1712-under-the-pier", 13f, false, V3(-30, 1.7f, -60), V3(10, 4, -120), 72f),
            ("1713-beach", 13f, false, V3(-240, 1.7f, -70), V3(-60, 7, -160), 66f),
            ("1714-beach-towers", 13f, false, V3(-420, 1.7f, -100), V3(-520, 3, -80), 66f),
            ("1715-pch-south", 13f, false, V3(-380, 1.7f, -6), V3(-200, 7, 0), 66f),
            ("1716-beach-houses", 13f, false, V3(-1216, 1.7f, West.C(-1216) - 4), V3(-1260, 4, West.C(-1260) - 22), 72f),
            ("1717-houses-from-sand", 13f, false, V3(-1216, 1.7f, West.C(-1216) - 74), V3(-1270, 5, West.C(-1270) - 32), 72f),
            ("1718-incline", 13f, false, V3(-660, 1.7f, 25), V3(-540, 6, 38), 66f),
            ("1719-canyon", 13f, false, V3(-905, 1.7f, 30), V3(-890, 8, 200), 70f),
            ("1720-chautauqua", 13f, false, V3(-1000, 1.7f, 138), V3(-940, -4, 90), 70f),
            ("1721-palisades-street", 13f, false, V3(-1200, 1.7f, West.C(-1200) + 84), V3(-1300, 4, West.C(-1300) + 78), 66f),
            ("1722-palisades-house", 13f, false, V3(-1226, 1.7f, West.C(-1226) + 84), V3(-1232, 4, West.C(-1232) + 60), 74f),
            ("1723-sunset", 13f, false, V3(-1716, 1.7f, West.C(-1716) + 60), V3(-1722, 6, West.C(-1720) - 40), 70f),
            ("1724-road-end", 13f, false, V3(-1800, 1.7f, West.C(-1800)), V3(-1850, 3, West.C(-1850)), 66f),
            ("1725-tunnel-mouth", 13f, true, V3(West.TubeX - 6, 1.7f, 60), V3(West.TubeX, 6, 110), 70f),
            ("1726-in-the-tunnel", 13f, true, V3(West.TubeX - 5, West.TubeY(330) + 1.7f, West.TubeEnd - 330), V3(West.TubeX - 3, 1, 200), 70f),
            ("1730-pier-cafe", 13, true, V3(-20, 8.7f, -275), V3(-28, 8.6f, -293), 62f), ("1731-swing-ride", 13, true, V3(6, 8.7f, -270), V3(27, 13, -287), 62f),
            ("1800-promenade", 13f, false, V3(-118, 1.7f, 212), V3(-190, 4, 214), 68f), ("1801-promenade-dino", 13f, false, V3(-240, 1.7f, 208.5f), V3(-250, 2.4f, 214), 66f), ("1802-promenade-cinema", 13f, false, V3(-262, 1.7f, 208), V3(-244, 6, 226), 70f),
            ("1803-promenade-wilshire", 13f, false, V3(-404, 1.7f, 214), V3(-330, 5, 214), 66f), ("1804-place-way-in", 13f, false, V3(-108, 1.7f, 214), V3(-50, 5, 214), 68f), ("1805-place-court", 13f, false, V3(-34, 1.7f, 199), V3(-56, 5, 226), 74f),
            ("1806-place-terrace", 13f, true, V3(-36, West.TownY + 4.6f + 1.7f, 228.5f), V3(-62, West.TownY + 4.5f, 222), 74f), ("1807-fourth-street", 13f, false, V3(-240, 1.7f, 284), V3(-340, 6, 292), 66f), ("1808-fifth-street", 13f, false, V3(-460, 1.7f, 363), V3(-360, 5, 372), 66f),
            ("1809-colorado-place", 13f, false, V3(4, 1.7f, 205), V3(-40, 6, 214), 70f), ("1810-promenade-from-above", 13f, true, V3(-60, 78, 150), V3(-190, 18, 224), 62f), ("1811-night-promenade", 21.5f, false, V3(-118, 1.7f, 212), V3(-190, 4, 214), 68f),
            ("1727-night-ocean-ave", 21.5f, false, V3(-30, 1.7f, 74), V3(-130, 5, 70), 66f),
            ("1760-carousel-hall", 13f, true, V3(3, 8.7f, -58), V3(24, 10, -58), 74f), ("1761-carousel-inside", 13f, true, V3(16, 8.7f, -49), V3(25, 9.6f, -58), 74f), ("1762-arcade", 13f, true, V3(-4, 8.7f, -58), V3(-24, 10, -58), 74f), ("1763-arcade-inside", 13f, true, V3(-15, 8.7f, -58), V3(-30, 8.4f, -54), 74f), ("1764-pier-shops", 13f, true, V3(0, 8.7f, -70), V3(24, 8.6f, -88), 74f),
            ("1765-ship-and-cups", 13f, true, V3(-24, 8.7f, -128), V3(-32, 12, -145), 78f), ("1766-ride-court", 13f, true, V3(-27, 8.7f, -200), V3(-31, 10, -172), 74f), ("1767-muscle-beach", 13f, false, V3(82, 1.7f, -54), V3(56, 3, -68), 72f), ("1768-shore-camps", 13f, false, V3(-510, 1.7f, -54), V3(-600, 2, -76), 70f), ("1769-dunes-path", 13f, false, V3(-1130, 1.7f, West.C(-1130) - 48), V3(-1220, 3, West.C(-1220) - 40), 70f),
            ("1770-beach-washrooms", 13f, false, V3(-1012, 1.7f, West.C(-1012) - 52), V3(-998, 2, West.C(-1000) - 65), 72f), ("1771-canyon-corner", 13f, false, V3(-900, 1.7f, 4), V3(-918, 4, 34), 72f), ("1772-canyon-shops", 13f, false, V3(-895, 1.7f, 62), V3(-912, 3, 34), 74f), ("1773-ocean-ave-curb", 13f, false, V3(-140, 1.7f, 74), V3(-190, 3, 77), 72f), ("1774-fourth-street-shops", 13f, false, V3(-150, 1.7f, 301), V3(-180, 3, 305), 74f), ("1775-second-street-corner", 13f, false, V3(-190, 1.7f, 146), V3(-215, 4, 140), 74f),
            ("1776-night-arcade", 21.5f, true, V3(2, 8.7f, -48), V3(-24, 11, -62), 74f),
            ("1728-night-pier", 21.5f, true, V3(0, 8.7f, -60), V3(6, 14, -180), 70f),
            ("1729-night-pch", 21.5f, false, V3(-380, 1.7f, -6), V3(-200, 7, 0), 66f),
        } : new[]
        {
            ("1740-pier-from-above", 13f, true, V3(-190, 60, 30), V3(0, 6, -190), 62f),
            ("1741-bay-from-pier", 13f, true, V3(-10, 9, -308), V3(-900, 40, 60), 62f),
            ("1742-city-from-pier", 13f, true, V3(6, 9, -308), V3(10, 40, 100), 74f),
            ("1743-downtown-from-bluffs", 13f, false, V3(-1215, 9, West.C(-1215) + 78), V3(0, 30, 420), 60f),
            ("1744-coast-north", 13f, false, V3(-760, 1.7f, 34), V3(-1500, 20, -60), 60f),
            ("1745-palisades-from-beach", 13f, false, V3(-1150, 1.7f, West.C(-1150) - 100), V3(-1350, 34, 60), 66f),
            ("1746-mountains", 13f, true, V3(-700, 90, -500), V3(-1500, 90, 700), 62f),
            ("1747-blocks-from-above", 13f, true, V3(-60, 95, -30), V3(-330, 18, 130), 62f),
            ("1748-canyon-from-above", 13f, true, V3(-760, 95, -120), V3(-960, 6, 120), 62f),
            ("1749-palisades-from-above", 13f, true, V3(-1060, 110, West.C(-1060) - 110), V3(-1300, 26, 30), 62f),
            ("1750-sunset-blvd-from-above", 13f, true, V3(-1560, 105, West.C(-1560) - 120), V3(-1730, 6, 0), 62f),
            ("1751-tunnel-from-above", 13f, true, V3(60, 60, -60), V3(West.TubeX, 6, 100), 62f),
            ("1752-whole-mile", 13f, true, V3(-700, 420, -900), V3(-800, 0, 60), 74f),
            ("1753-sundown-pier", 19.2f, false, V3(-150, 1.7f, -40), V3(0, 14, -220), 66f),
            ("1754-sundown-bluffs", 19.2f, false, V3(-420, 1.7f, 30), V3(-60, 4, -260), 66f),
            ("1755-sundown-pch", 19.2f, false, V3(-1080, 1.7f, West.C(-1080) - 5), V3(-1240, 14, West.C(-1240)), 62f),
            ("1756-night-from-bluffs", 21.5f, false, V3(-1130, 2, West.C(-1130) + 62), V3(0, 20, 0), 60f),
            ("1757-night-whole-pier", 21.5f, true, V3(-190, 60, 30), V3(0, 6, -190), 62f),
        };

        IEnumerator WestShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); var errors = new Dictionary<string, int>();
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, OnlyShots + "-report.txt"), log.ToString()); }
            void Heard(string text, string stack, LogType type)
            {
                if (type != LogType.Exception && type != LogType.Error && type != LogType.Assert) return;
                string key = text.Split('\n')[0] + "  @ " + (stack ?? "").Split('\n')[0]; errors.TryGetValue(key, out int n); errors[key] = n + 1; if (n == 0) Note("ERROR " + key);
            }
            Application.logMessageReceived += Heard;
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar();
            SetSpeed(1); Save.day = 8; Save.minute = 13 * 60; Save.money = 50000; Save.wanted = 0;
            if (!Save.carClaimed) { ClaimCar(); Hud.CloseModal(); }
            CameraRig.ThirdPerson = true; yield return new WaitForSecondsRealtime(3f);
            if (OnlyShots == "westdrive") yield return WestDriveTour(snap, Note);
            else if (OnlyShots == "westmap") yield return WestMapShots(snap, Note);
            else if (OnlyShots == "westmem") yield return WestMemory(Note);
            else if (OnlyShots == "westski") yield return WestSkiTour(snap, Note);
            else if (OnlyShots == "weststudio") yield return StudioTour(snap, Note);
            else if (OnlyShots == "westfive") { yield return WestLooks(snap, Note); yield return FiveTour(snap, Note); }
            else if (OnlyShots == "westfreeways") { yield return WestLooks(snap, Note); yield return FreewayTour(snap, Note); }
            else if (OnlyShots == "westlaroads" || OnlyShots == "westvalleyroads") yield return LaRoadTour(snap, Note);
            else if (OnlyShots == "westdesertroads") yield return DesertRoadTour(snap, Note);
            else if (OnlyShots == "westtexasroads") yield return TexasRoadTour(snap, Note);
            else if (OnlyShots == "westmountainroads") yield return MountainRoadTour(snap, Note);
            else if (OnlyShots == "westclosed") yield return WestClosedTour(snap, Note);
            else if (OnlyShots == "westwalls") yield return WestWallsTour(snap, Note);
            else if (OnlyShots == "weststeps") yield return WestStepsTour(snap, Note);
            else if (OnlyShots == "westhillroads") yield return HillRoadTour(snap, Note);
            else if (OnlyShots == "westmarinaroads") yield return MarinaRoadTour(snap, Note);
            else if (OnlyShots == "westpasadenaroads") yield return PasadenaRoadTour(snap, Note);
            else if (OnlyShots == "westnorthroads") yield return NorthRoadTour(snap, Note);
            else if (OnlyShots == "westeastroads") yield return EastRoadTour(snap, Note);
            else if (OnlyShots == "westsouthroads") yield return SouthRoadTour(snap, Note);
            else if (OnlyShots == "westpierstairs") yield return PierStairsTour(snap, Note);
            else if (OnlyShots == "westrides") yield return WestRidesTour(snap, Note);
            else if (OnlyShots == "westreunion" || OnlyShots == "westinside") yield return ReunionTour(snap, Note);
            else if (OnlyShots == "westbumps" || OnlyShots == "westbluff") yield return WestBumpsTour(snap, Note);
            else if (OnlyShots.StartsWith("westhomes") || OnlyShots.StartsWith("westbiz")) yield return WestEstateTour(snap, Note);
            else if (OnlyShots.StartsWith("westgarage")) yield return WestGarageTour(snap, Note);
            else if (OnlyShots == "westprone") yield return WestProne(snap, Note);
            else if (OnlyShots == "westroadside") yield return RoadsideWest(snap, Note);
            else if (OnlyShots.StartsWith("westgas")) yield return WestGasTour(snap, Note);
            else { yield return WestLooks(snap, Note); if (OnlyShots == "westroads") yield return WestRoadTour(snap, Note); }
            foreach (var e in errors) Note("ERROR x" + e.Value + "  " + e.Key);
            Note(errors.Count == 0 ? "no errors" : errors.Count + " kinds of error"); Application.logMessageReceived -= Heard;
        }

        /// Lying prone on Santa Monica's streets and up on the Palisades bluff: the scope eye must sit just
        /// above the ground there, not under it (Trenton saw the palms from underneath).
        IEnumerator WestProne(Func<string, float, IEnumerator> snap, Action<string> note)
        {
            var land = Abroad.Coast;
            westSteps.Clear(); westSteps.Push(BuildWest(land)); while (!westWhole && Advance(westSteps)) { }
            Abroad.Here = land; Save.abroad = "west"; land.Root.gameObject.SetActive(true); You.ResetAll(); You.Grid = null;
            Save.guns = new List<int> { 0, Arms.Hawkeye }; Save.gun = 0; Save.ammo = new[] { 48, 0, 0, 80 };
            int k = 0;
            foreach (var (name, s, yaw) in new[] { ("ocean-avenue", V3(-300, 0, 72.9f), 270f), ("palisades", V3(-1200, 0, West.C(-1200) + 90), 270f), ("beach", V3(-120, 0, -60), 0f) })
            {
                var at = West.W(s); at.y = Abroad.Level(at.x, at.z, 60); Abroad.Feet = at.y;
                WestRush(at);
                You.ResetAll(); You.Place(at, yaw); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Yaw = yaw; Rig.Snap();
                for (int i = 0; i < 20; i++) yield return null;
                GoProne();
                for (int i = 0; i < 20; i++) yield return null;
                var eye = Rig.Cam.transform.position; float ground = Abroad.Level(eye.x, eye.z, at.y + 1);
                note($"{(eye.y > ground + 0.1f && eye.y < ground + 1.2f ? "PASS" : "FAIL")}  prone on {name}: standing at height {at.y:0.00}, eye {eye.y:0.00}, ground under the eye {ground:0.00}, in the nest {perch != null}");
                yield return snap((1617 + k++) + "-prone-" + name, 2f);
                if (perch != null) LeaveNest(false);
                yield return null;
            }
        }

        /// Draws and triangles over four pictures: two slices of the shadows take turns, so one picture alone says too little or too much.
        static readonly long[] weighed = new long[4];
        static IEnumerator Weigh4(Unity.Profiling.ProfilerRecorder draws, Unity.Profiling.ProfilerRecorder tris)
        {
            long d = 0, t = 0, dm = 0, tm = 0; for (int f = 0; f < 3; f++) yield return null; for (int f = 0; f < 4; f++) { yield return null; d += draws.LastValue; t += tris.LastValue; dm = Math.Max(dm, draws.LastValue); tm = Math.Max(tm, tris.LastValue); }
            weighed[0] = d / 4; weighed[1] = t / 4; weighed[2] = dm; weighed[3] = tm;
        }

        /// What a heavy view is made of: what's in the picture by name, and what's left when each kind is put out. Everything stands still meanwhile.
        IEnumerator WestWeigh(Action<string> note, Unity.Profiling.ProfilerRecorder draws, Unity.Profiling.ProfilerRecorder tris)
        {
            string Plain(string s) => System.Text.RegularExpressions.Regex.Replace(s, "[0-9(].*", "").Trim(); var kinds = new Dictionary<string, List<Renderer>>(); float pace = Time.timeScale; Time.timeScale = 0;
            foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!r.isVisible || r.forceRenderingOff) continue; var t = r.transform; string top = "", mine = Plain(t.parent != null ? t.parent.name : t.name); bool someone = r is SkinnedMeshRenderer, car = false;
                while (t != null) { if (t.name.StartsWith("bl-")) car = true; if (t.name.StartsWith("LA ") || t.name.StartsWith("City") || t.name.StartsWith("Texas") || t.name.StartsWith("West")) top = Plain(t.name); t = t.parent; }
                string key = someone ? "people" : car ? "cars" : top + " / " + mine; if (!kinds.TryGetValue(key, out var k)) kinds[key] = k = new List<Renderer>(); k.Add(r);
            }
            long Corners(List<Renderer> l) { long n = 0; foreach (var r in l) { var m = r is SkinnedMeshRenderer s ? s.sharedMesh : r.TryGetComponent<MeshFilter>(out var mf) ? mf.sharedMesh : null; if (m != null) for (int q = 0; q < m.subMeshCount; q++) n += m.GetIndexCount(q); } return n; }
            yield return Weigh4(draws, tris); long all = weighed[0], whole = weighed[1]; note($"     over four pictures: {all} draws, {whole / 1000}k triangles; the heaviest {weighed[2]} and {weighed[3] / 1000}k");
            var big = new List<string>(kinds.Keys); var size = new Dictionary<string, long>(); foreach (var k in big) size[k] = Corners(kinds[k]); big.Sort((a, b) => size[b].CompareTo(size[a]));
            for (int i = 0; i < 16 && i < big.Count; i++)
            {
                var l = kinds[big[i]]; foreach (var r in l) if (r != null) r.forceRenderingOff = true; yield return Weigh4(draws, tris); note($"     {big[i]}: {l.Count} shapes, {all - weighed[0]} draws, {(whole - weighed[1]) / 1000}k triangles"); foreach (var r in l) if (r != null) r.forceRenderingOff = false;
                if (i > 3) continue; l.RemoveAll(r => r == null); l.Sort((a, b) => Corners(new List<Renderer> { b }).CompareTo(Corners(new List<Renderer> { a }))); string line = ""; for (int z = 0; z < 6 && z < l.Count; z++) { var o = l[z].bounds.center; var at = West.S(o.x, o.z); line += $"  {l[z].name} {Corners(new List<Renderer> { l[z] }) / 3000}k at {at.x:0},{at.y:0}"; } note("         biggest:" + line);
            }
            if (QualitySettings.renderPipeline is UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)
            {
                Light sun = RenderSettings.sun; var kept = sun != null ? sun.shadows : LightShadows.None; if (sun != null) sun.shadows = LightShadows.None; yield return Weigh4(draws, tris); long d0 = weighed[0], t0 = weighed[1]; note($"     all the shadows: {all - d0} draws, {(whole - t0) / 1000}k triangles");
                Grove.Gone = true; yield return Weigh4(draws, tris); note($"     the trees without their shadows: {d0 - weighed[0]} draws, {(t0 - weighed[1]) / 1000}k triangles"); Grove.Gone = false; if (sun != null) sun.shadows = kept;
            }
            Grove.Gone = true; yield return Weigh4(draws, tris); note($"     all the trees together: {all - weighed[0]} draws, {(whole - weighed[1]) / 1000}k triangles"); Grove.Gone = false; note("     trees: " + Grove.Tally()); yield return Weigh4(draws, tris); note($"     and whole again: {weighed[0]} draws, {weighed[1] / 1000}k triangles"); Time.timeScale = pace;
        }

        /// The same picture twice, with and without what the buildings hide: it has to be the same picture.
        string HidRight()
        {
            Color32[] Shot()
            {
                var rt = RenderTexture.GetTemporary(480, 270, 24); var was = Rig.Cam.targetTexture; Rig.Cam.targetTexture = rt; Rig.Cam.Render(); Rig.Cam.targetTexture = was;
                var on = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(480, 270, TextureFormat.RGBA32, false); t.ReadPixels(new Rect(0, 0, 480, 270), 0, 0); RenderTexture.active = on; RenderTexture.ReleaseTemporary(rt); var c = t.GetPixels32(); Destroy(t); return c;
            }
            // Whole, hidden, whole again: only dots that are the same in both whole ones count, the rest is moving leaves, people and glare.
            var eye = Rig.Cam.transform.position; int Far(Color32 p, Color32 q) => Mathf.Abs(p.r - q.r) + Mathf.Abs(p.g - q.g) + Mathf.Abs(p.b - q.b);
            Horizon.Off = true; Town.WestSight.Look(eye); Shot(); var b = Shot(); Horizon.Off = false; Town.WestSight.Look(eye, true); int hid = Town.WestSight.Hidden; var a = Shot(); Horizon.Off = true; Town.WestSight.Look(eye); var c = Shot(); Horizon.Off = false; Town.WestSight.Look(eye, true);
            var odd = new bool[a.Length]; int off = 0; long x = 0, y = 0; for (int i = 0; i < a.Length; i++) if (Far(b[i], c[i]) < 15 && Far(a[i], b[i]) > 45 && Far(a[i], c[i]) > 45) { off++; odd[i] = true; x += i % 480; y += i / 480; }
            // Loose dots are edges that land a hair differently; something missing is a patch of them side by side.
            int patch = 0, px = 0, py = 0; var heap = new Stack<int>(); for (int i = 0; i < odd.Length; i++) { if (!odd[i]) continue; int n = 0; odd[i] = false; heap.Push(i); while (heap.Count > 0) { int j = heap.Pop(); n++; for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) { int u = j % 480 + dx, v = j / 480 + dy; if (u < 0 || v < 0 || u >= 480 || v >= 270) continue; int q = v * 480 + u; if (odd[q]) { odd[q] = false; heap.Push(q); } } } if (n > patch) { patch = n; px = i % 480; py = i / 480; } }
            return $"     {(patch < 9 ? "PASS" : "FAIL")}  hidden behind buildings: {hid} of {Town.WestSight.Count} pieces, {off} of {a.Length} dots differ, the largest patch {patch} at {px / 4.8f:0}% across, {py / 2.7f:0}% up";
        }

        IEnumerator WestLooks(Func<string, float, IEnumerator> snap, Action<string> note)
        {
            using var draws = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count");
            using var tris = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Triangles Count");
            var land = Abroad.Coast; float began = Time.realtimeSinceStartup;
            westSteps.Clear(); westSteps.Push(BuildWest(land)); while (!westWhole && Advance(westSteps)) { }
            note($"land and horizon: {Time.realtimeSinceStartup - began:0.0} s, {HeldMB()} MB held");
            Abroad.Here = land; Save.abroad = "west"; land.Root.gameObject.SetActive(true); You.ResetAll(); You.Grid = null;
            foreach (var v in WestViews(OnlyShots))
            {
                Vector3 S(Vector3 p) => West.W(p.x, (v.up ? 0 : West.Ground(p.x, p.z)) + p.y, p.z);
                Vector3 eye = S(v.eye), target = S(v.target); Save.minute = v.hour * 60;
                var back = eye - (target - eye).normalized * 3; back.y = Abroad.Level(back.x, back.z, eye.y); Abroad.Feet = back.y; You.Place(back, 0);
                Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Rig.Focus = target; Rig.Cam.fieldOfView = v.fov; Rig.Cam.nearClipPlane = 0.5f;
                Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye)); PocketPet.Town.ScrubRush = true;
                yield return null; began = Time.realtimeSinceStartup; WestRush(eye); Town.FrontsNow(eye); float took = Time.realtimeSinceStartup - began;
                // The shops' own windows and rooms come a bit at a time.
                for (int i = 0; i < 40; i++) yield return null;
                yield return snap(v.name, 3f);
                if (OnlyShots == "westlook" || OnlyShots == "westla" || OnlyShots == "westvillage") note(HidRight());
                yield return Weigh4(draws, tris); note($"{v.name}: draws {weighed[2]}, triangles {weighed[3]}, {HeldMB()} MB held, {WestUp} pieces up ({took:0.0} s){(v.up || Town.Walkable(new Vector3(eye.x, 0, eye.z)) ? "" : ", nobody could stand here")}"); if (weighed[2] > 4200 || weighed[3] > 2850000 || OnlyShots == "westheavy") yield return WestWeigh(note, draws, tris);
            }
            if (OnlyShots == "westhills" || OnlyShots == "westhillhouses" || OnlyShots == "westmansions" || OnlyShots == "westgetty" || OnlyShots == "westgriffith" || OnlyShots == "westvilla" || OnlyShots == "westeast" || OnlyShots == "westnorth" || OnlyShots == "westpasadena" || OnlyShots == "westsouthbay" || OnlyShots == "westmarina" || OnlyShots == "westarlington" || OnlyShots == "westheavy" || OnlyShots == "westroads" || OnlyShots == "westcountry" || OnlyShots == "westshore" || OnlyShots == "westlife" || OnlyShots == "westcity" || OnlyShots == "westlots" || OnlyShots == "westvalley" || OnlyShots == "westlamore") { Rig.Mode = CameraRig.View.Overview; yield break; }
            if (OnlyShots == "westfreeways" || OnlyShots == "westfive") { Rig.Mode = CameraRig.View.Overview; yield break; }
            if (OnlyShots.StartsWith("westdesert") || OnlyShots.StartsWith("westtexas") || OnlyShots.StartsWith("westmountains")) { if (OnlyShots.StartsWith("westtexas")) TexasChecks(Walk, note); else if (OnlyShots.StartsWith("westmountains")) MountainChecks(Walk, note); else DesertChecks(Walk, note); foreach (var line in Town.ShopFloorReport()) note(line); note(WestWhole()); Rig.Mode = CameraRig.View.Overview; yield break; }
            if (OnlyShots.StartsWith("westla")) { LaChecks(Walk, note); foreach (var line in Town.ShopFloorReport()) note(line); note(WestWhole()); Rig.Mode = CameraRig.View.Overview; yield break; }
            if (OnlyShots == "westvenice" || OnlyShots == "westvillage" || OnlyShots == "westmalibu") { if (OnlyShots == "westvenice") VeniceChecks(Walk); else if (OnlyShots == "westmalibu") MalibuChecks(Walk); else VillageChecks(Walk); foreach (var line in Town.ShopFloorReport()) note(line); note(WestWhole()); Rig.Mode = CameraRig.View.Overview; yield break; }
            // On foot from Ocean Avenue to the end of the pier, down the footbridge, and up and down the streets.
            void Walk(string what, float half, params Vector3[] line)
            {
                var at = West.W(line[0]); Abroad.Feet = at.y = Abroad.Level(at.x, at.z, line[0].y); int bad = 0; string first = ""; float jump = 0, went = 0;
                for (int i = 0; i + 1 < line.Length; i++)
                {
                    Vector3 a = West.W(line[i]), b = West.W(line[i + 1]); a.y = b.y = 0; float len = (b - a).magnitude;
                    for (float s = 0; s <= len; s += 0.25f)
                    {
                        var p = Vector3.Lerp(a, b, s / len); p.y = at.y; bool ok = Town.StepOk(at, p); float y = Abroad.Level(p.x, p.z, at.y);
                        if (!ok) { bad++; if (first == "") { var q = West.S(p.x, p.z); first = $" first at {q.x:0.0},{q.y:0.0} height {at.y:0.0}, ground {y:0.0}"; } }
                        jump = Mathf.Max(jump, Mathf.Abs(y - at.y)); p.y = y; Abroad.Feet = y; at = p; went += 0.25f;
                    }
                }
                note($"{(bad == 0 ? "PASS" : "FAIL")}  walk {what}: {went:0} m, {bad} blocked steps{first}, biggest step up or down {jump:0.00} m, ends at height {at.y:0.0}");
            }
            WestRush(West.W(0, 0, 0)); Walk("down the pier", 1, V3(3, 18, 57), V3(3, 0, -300)); WestRush(West.W(-300, 0, 0)); Walk("the footbridge", 1, V3(-300, 18, 50), V3(-300, 0, -60));
            WestRush(West.W(-200, 0, 214)); Walk("the Promenade", 1, V3(-110, 18, 209.4f), V3(-392, 0, 209.4f)); Walk("through Santa Monica Place", 1, V3(-6, 18, 208.8f), V3(-108, 0, 208.8f)); Walk("up to the terrace and down", 1, V3(-60, 18, 208), V3(-60, 0, 228), V3(-40, 0, 228), V3(-40, 0, 208)); Walk("4th Street", 1, V3(-10, 18, 284), V3(-780, 0, 284)); Walk("5th Street", 1, V3(-10, 18, 377.6f), V3(-780, 0, 377.6f)); WestRush(West.W(-300, 0, 0));
            Walk("Ocean Avenue", 1, V3(-20, 18, 72.9f), V3(-700, 0, 72.9f)); Walk("the beach under the pier", 1, V3(-120, 0, -60), V3(80, 0, -60)); WestRush(West.W(-1300, 0, 60)); Walk("the Palisades", 1, V3(-1200, 36, West.C(-1200) + 90), V3(-1300, 0, West.C(-1300) + 84), V3(-1400, 0, West.C(-1400) + 84));
            foreach (var line in Town.ShopFloorReport()) note(line);
            foreach (var s in land.Spots) { Abroad.Feet = s.at.y; note($"{(Town.Walkable(s.at) ? "PASS" : "FAIL")}  map spot {s.name}"); }
            note(WestWhole());
            Rig.Mode = CameraRig.View.Overview;
        }

        /// Puts you in your car on the road to the tunnel.
        IEnumerator WestSetOff()
        {
            Abroad.Here = null; Save.abroad = ""; MyCar.gameObject.SetActive(true); MyCar.Stop(); MyCar.transform.SetPositionAndRotation(new Vector3(-1100, 0.05f, Town.I10WEndZ + Town.DiagOff), Quaternion.Euler(0, 270, 0));
            You.Place(MyCar.DriverDoor, 0); yield return null; if (!InCar) EnterCar(); Hud.CloseModal(); Rig.Snap(); yield return new WaitForSecondsRealtime(1);
        }

        class WestRun { public float Clock, Jolt, CamJolt, Drop, Moved; public int Hops, Late, Frames; public float LateLast; public string JoltAt = "", CamAt = "", LateAt = ""; public readonly List<float> Slow = new List<float>(); }

        /// Follows a line of points at up to `top`, the way a careful person would.
        IEnumerator WestFollow(List<Vector3> line, float top, WestRun r, Func<string, float, IEnumerator> snap, List<(float at, string name)> shots, Action<string> note)
        {
            string InFront() { string s = ""; foreach (var o in Car.All) { if (o == MyCar || o == null || !o.isActiveAndEnabled) continue; var rel = MyCar.transform.InverseTransformPoint(o.transform.position); if (rel.z > -6 && rel.z < 40 && Mathf.Abs(rel.x) < 7) s += $"{o.name} {rel.x:0.0} to the side, {rel.z:0} m on, {o.Speed:0.0} m/s{(o.Upset ? " (shoved)" : "")}; "; } return s == "" ? "nothing" : s; }
            // Behind a car that waits its turn at a crossing you wait too: the town's cars let each other through in a few seconds.
            bool Held() { foreach (var o in Car.All) { if (o == MyCar || o == null || !o.isActiveAndEnabled) continue; var rel = MyCar.transform.InverseTransformPoint(o.transform.position); if (rel.z > 0 && rel.z < 14 && Mathf.Abs(rel.x) < 2.2f && Mathf.Abs(rel.y) < 3 && Mathf.Abs(o.Speed) < 1) return true; } return false; }
            int k = 1, mask = Rig.Cam.cullingMask; float still = 0, best = 1e9f; var was = MyCar.transform.position; var camWas = Rig.Cam.transform.position; bool land = Abroad.Here != null; float next = 0, done = 0;
            Time.captureDeltaTime = 1 / 30f;
            while (k < line.Count && r.Clock < Mathf.Max(400, line.Count * 0.8f))
            {
                // The line is written in the West's own metres; at home the same road lies one tunnel over.
                Vector3 off = Abroad.Here == null ? -WestDive.By : Vector3.zero, p = MyCar.transform.position; var to = line[k] + off; var from = line[k - 1] + off; float dt = Time.deltaTime; r.Clock += dt; r.Frames++;
                var flat = new Vector2(to.x - p.x, to.z - p.z); if (flat.magnitude < 7) { k++; still = 0; best = 1e9f; continue; }
                var dir = to - from; dir.y = 0; float len = dir.magnitude; dir /= Mathf.Max(len, 0.01f); float along = Mathf.Clamp(Vector3.Dot(p - from, dir), 0, len); if (k == line.Count - 1 && along > len - 7) break; if (k < line.Count - 1 && along >= len && flat.magnitude < 40) { k++; still = 0; best = 1e9f; continue; }      // went by a little wide: on to the next, not round and back
                float bend = 99, way = len - along; for (int b = k; b + 1 < line.Count && way < 60; b++) { Vector3 u = line[b] - line[b - 1], w = line[b + 1] - line[b]; u.y = w.y = 0; float turned = Vector3.Angle(u, w) * Mathf.Deg2Rad; if (turned > 0.01f) bend = Mathf.Min(bend, Mathf.Sqrt(7 * Mathf.Max(8, (u.magnitude + w.magnitude) / 2 / turned) + 9 * Mathf.Max(0, way))); way += w.magnitude; }
                float ahead = 9 + Mathf.Abs(MyCar.Speed) * 0.45f; int j = k; var aim = to; float left = ahead - (len - along); while (left > 0 && j + 1 < line.Count) { var seg = line[j + 1] - line[j]; seg.y = 0; if (left < seg.magnitude) { aim = line[j] + off + seg.normalized * left; break; } left -= seg.magnitude; aim = line[++j] + off; }
                if (left <= 0) aim = from + dir * Mathf.Min(along + ahead, len); aim.y = p.y;
                Dash.ShotSteer = GarageTour.Steer(p, MyCar.transform.eulerAngles.y, aim); float max = Mathf.Abs(Dash.ShotSteer) > 0.5f ? 11 : Mathf.Min(top, bend);
                // Behind someone slower: follow them.
                foreach (var o in Car.All) { if (o == MyCar || o == null || !o.isActiveAndEnabled) continue; var rel = MyCar.transform.InverseTransformPoint(o.transform.position); if (rel.z > 0 && rel.z < 26 && Mathf.Abs(rel.x) < 2 && Mathf.Abs(rel.y) < 3) max = Mathf.Min(max, Mathf.Max(0, rel.z - 8) * 0.9f); } Dash.ShotGas = MyCar.Speed < max ? 1 : 0; Dash.ShotBrake = MyCar.Speed > max + 2; MyCar.Fuel = 100; Save.wanted = 0;
                if (flat.magnitude < best - 1.5f) { best = flat.magnitude; still = 0; } else still += dt;
                if (still > (Held() ? 12 : 3)) { r.Hops++; still = 0; best = 1e9f; var s0 = West.S(p.x - off.x, p.z - off.z); note($"  stuck at shore {s0.x:0},{s0.y:0} height {p.y:0.0}: moved on; in front: {InFront()} (in the world at {p.x:0.0},{p.z:0.0}, {MyCar.Speed:0.0} m/s, gas {Dash.ShotGas}, brake {Dash.ShotBrake}, turning {Dash.ShotSteer:0.00}, step {k} of {line.Count}, {flat.magnitude:0.0} m to go, {MyCar.Around()})"); int f = Mathf.Min(k + 4, line.Count - 1); MyCar.Stop(); var d2 = line[f] - line[f - 1]; d2.y = 0; MyCar.transform.SetPositionAndRotation(line[f] + off + Vector3.up * 0.05f, Quaternion.LookRotation(d2)); k = f; Rig.Snap(); was = MyCar.transform.position; camWas = Rig.Cam.transform.position; }
                Rig.Cam.cullingMask = r.Frames % 30 == 0 ? mask : 0;
                float speed = Mathf.Abs(MyCar.Speed); yield return null;
                var now = MyCar.transform.position; bool there = Abroad.Here != null; Vector3 hop = there == land ? Vector3.zero : there ? WestDive.By : -WestDive.By; var stepped = now - was - hop; float flatStep = new Vector2(stepped.x, stepped.z).magnitude;
                if (there != land) { note($"  {(there ? "went over to the West" : "came home")} at {speed:0.0} m/s: car {(flatStep - speed / 30):0.000} m off, height {stepped.y:0.000}, camera {(Rig.Cam.transform.position - camWas - hop).magnitude:0.00} m (one frame's drive is {speed / 30:0.00})"); }
                float jolt = Mathf.Abs(flatStep - Mathf.Abs(MyCar.Speed) / 30); if (jolt > r.Jolt && r.Frames > 5) { r.Jolt = jolt; var s1 = West.S(now.x, now.z); r.JoltAt = $"{s1.x:0},{s1.y:0}"; }
                r.Drop = Mathf.Max(r.Drop, Mathf.Abs(stepped.y)); float swung = (Rig.Cam.transform.position - camWas - hop).magnitude - speed / 30; if (swung > r.CamJolt) { r.CamJolt = swung; r.CamAt = $"{done:0} m along, frame {r.Frames}"; } done += flatStep; r.Moved += flatStep;
                was = now; camWas = Rig.Cam.transform.position; land = there;
                if (there && Abroad.TunnelAt(now) == null) foreach (var q in Town.WestParcels) if (!q.Ready && q.Up > 200 && q.Far(now) < Mathf.Min(q.Up * 0.5f, 200)) { r.Late++; r.LateLast = done; if (r.LateAt.Length < 300 && !r.LateAt.Contains(q.Name)) r.LateAt += q.Name + " at " + q.Far(now).ToString("0") + " m; "; }
                if (done > next) { next += 200; var s2 = West.S(now.x, now.z); note($"  {done,5:0} m  {(there ? "shore " + s2.x.ToString("0") + "," + s2.y.ToString("0") : "home " + now.x.ToString("0") + "," + now.z.ToString("0"))}  height {now.y:0.0}  {speed:0} m/s  {HeldMB()} MB  pieces up {WestUp}  slowest step {WestWorst:0.0} ms"); WestWorst = 0; }
                while (shots != null && shots.Count > 0 && done > shots[0].at) { Rig.Cam.cullingMask = mask; Time.captureDeltaTime = 0; MyCar.Stop(); Dash.ShotGas = 0; Dash.ShotSteer = 0; Vector3 heldAt = MyCar.transform.position; var heldTurn = MyCar.transform.rotation; yield return snap(shots[0].name, 1f); MyCar.Stop(); MyCar.transform.SetPositionAndRotation(heldAt, heldTurn); shots.RemoveAt(0); Time.captureDeltaTime = 1 / 30f; was = MyCar.transform.position; camWas = Rig.Cam.transform.position; land = Abroad.Here != null; }
            }
            Rig.Cam.cullingMask = mask; Dash.ShotGas = 0; Dash.ShotSteer = 0; Dash.ShotBrake = false; MyCar.Stop(); Time.captureDeltaTime = 0;
        }

        /// The lane line from the end of I-10 to a spot on the coast highway, in the West's metres.
        static List<Vector3> WestLane(float toX, bool home)
        {
            var mid = new List<Vector3>(); mid.Add(new Vector3(-1150, 0, Town.I10WEndZ) + WestDive.By);
            foreach (var p in WestDive.Line) if (WestDive.In(p) < 0) mid.Add(p + WestDive.By);
            foreach (var p in West.Pch.P) { if (p.x < toX) break; mid.Add(West.W(p)); }
            var line = new List<Vector3>();
            for (int i = 0; i < mid.Count; i++) { var d = mid[Mathf.Min(i + 1, mid.Count - 1)] - mid[Mathf.Max(i - 1, 0)]; d.y = 0; line.Add(mid[i] + Vector3.Cross(Vector3.up, d.normalized) * (home ? -8.1f : 8.1f)); }
            if (home) line.Reverse(); return line;
        }

        IEnumerator WestDriveTour(Func<string, float, IEnumerator> snap, Action<string> note)
        {
            Save.minute = 16 * 60; yield return WestSetOff(); note($"at the end of I-10: {HeldMB()} MB");
            var there = new List<(float, string)> { (140, "1760-new-end-of-i10"), (215, "1761-home-mouth"), (262, "1762-inside-home-side"), (300, "1763-inside-west-side"), (560, "1764-climbing-out"), (690, "1765-out-at-the-coast"), (860, "1766-past-the-pier"), (1300, "1767-under-the-park"), (1900, "1768-canyon"), (2350, "1769-palisades") };
            var r = new WestRun(); yield return WestFollow(WestLane(-1780, false), 27, r, snap, there, note); Sum("west", r);
            MyCar.transform.SetPositionAndRotation(WestLane(-1780, true)[0] + Vector3.up * 0.05f, Quaternion.LookRotation(Flat(WestLane(-1780, true)[3] - WestLane(-1780, true)[0]))); Rig.Snap(); yield return null;
            r = new WestRun(); yield return WestFollow(WestLane(-1780, true), 38, r, snap, new List<(float, string)> { (700, "1770-heading-back"), (1750, "1771-pier-ahead"), (2200, "1772-into-the-tunnel"), (2700, "1773-home-again") }, note); Sum("home, fast", r);
            for (int i = 0; i < 90; i++) yield return null; note($"back at Pinecrest: {(Abroad.Here == null ? "PASS home" : "FAIL still over there")}, {HeldMB()} MB");
            var slow = new List<string>(); foreach (var kv in WestSlow) slow.Add($"{kv.Value,6:0.0} ms  {kv.Key}"); slow.Sort(); slow.Reverse(); note("longest single steps:"); foreach (var l in slow) note("  " + l);
            void Sum(string what, WestRun q) => note($"{(q.Hops == 0 && q.Late == 0 && q.Jolt < 0.6f ? "PASS" : "FAIL")}  {what}: {q.Moved:0} m in {q.Clock:0} s, stuck {q.Hops}, biggest jolt {q.Jolt:0.00} m at {q.JoltAt}, camera {q.CamJolt:0.00} m at {q.CamAt}, biggest drop in a frame {q.Drop:0.00} m, late pieces {q.Late}, the last one {q.LateLast:0} m along, {q.LateAt}");
        }

        /// Is any shape over there missing? Shapes shared by many copies must never be freed with one piece.
        string WestWhole()
        {
            int all = 0, gone = 0; var names = new List<string>();
            foreach (var f in Abroad.Coast.Root.GetComponentsInChildren<MeshFilter>(true)) { all++; if (f.sharedMesh != null) continue; gone++; var t = f.transform; string n = t.name; for (int i = 0; i < 3 && t.parent != null; i++) { t = t.parent; n = t.name + "/" + n; } if (names.Count < 6 && !names.Contains(n)) names.Add(n); }
            return $"{(gone == 0 ? "PASS" : "FAIL")}  {gone} of {all} shapes missing {string.Join("; ", names)}";
        }

        /// Eight times there and back. What's left over after each must not grow.
        IEnumerator WestMemory(Action<string> note)
        {
            IEnumerator Clean() { var op = Resources.UnloadUnusedAssets(); while (!op.isDone) yield return null; GC.Collect(); yield return null; }
            yield return WestSetOff(); yield return Clean(); long most = 0; var held = new List<long>(); string lastWhole = ""; note($"before: {HeldMB()} MB");
            // What's held settles after a few trips; a leak doesn't. So: the average of trips 3 to 6 against 13 to 16, and what it is made of.
            // The C library keeps freed space in ever more scattered bits on this Linux computer (a phone has another one): so what the
            // game really has in use is judged, and what's held is only noted.
            long InUse(string b) { long N(string key) { int at = b.IndexOf(key); if (at < 0) return 0; var m = System.Text.RegularExpressions.Regex.Match(b.Substring(at + key.Length), "\\d+"); return m.Success ? long.Parse(m.Value) : 0; } return N("system current") + N("total mmap") - N("total rest") - N("total fast"); } var books = new List<long>();
            // Big pieces always go straight back to the computer when freed, or its library learns to keep them and hides what the game does.
            try { mallopt(-3, 131072); } catch (Exception) { }
            const int Trips = 16; Dictionary<string, int> sixth = null;
            for (int trip = 1; trip <= Trips; trip++)
            {
                for (int i = 0; i < 4; i++) yield return null;
                MyCar.Stop(); MyCar.transform.position = new Vector3(WestDive.Mouth.x - WestDive.Out - 3, West.TubeY(WestDive.Out + 3), WestDive.Mouth.z + 8.1f); for (int i = 0; i < 20 && Abroad.Here == null; i++) yield return null;
                if (Abroad.Here == null) { note("FAIL  never got over there"); yield break; }
                foreach (float x in new[] { 120f, -100, -500, -900, -1300, -1700 })
                {
                    MyCar.Stop(); MyCar.transform.position = West.W(x, 0.05f, West.C(x) + 8.1f); Rig.Snap(); yield return null; WestRush(MePos); for (int i = 0; i < 25; i++) yield return null; most = Math.Max(most, HeldMB());
                    if (x == -100) { for (int i = 0; i < 90; i++) yield return null; lastWhole = WestWhole(); if (!lastWhole.StartsWith("PASS")) note($"  trip {trip}: " + lastWhole); } if (trip == 1 || trip == Trips) note($"  trip {trip} at {x:0}: {HeldMB()} MB, {WestUp} pieces up");
                }
                MyCar.Stop(); MyCar.transform.position = West.W(West.TubeX, West.TubeY(WestDive.Back - 4), West.TubeEnd - WestDive.Back + 4); for (int i = 0; i < 20 && Abroad.Here != null; i++) yield return null;
                MyCar.transform.position = new Vector3(-300, 6, Town.I10WZ); Rig.Snap(); for (int i = 0; i < 30; i++) yield return null; yield return Clean(); held.Add(HeldMB()); books.Add(InUse(Books(Application.temporaryCachePath)));
                if (trip == Trips) note(lastWhole);
                long MB(long b) => b >> 20; int Many<T>() where T : UnityEngine.Object => Resources.FindObjectsOfTypeAll<T>().Length;
                note($"trip {trip}: home with {held[held.Count - 1]} MB, the West is {(Abroad.Coast.Built ? "still up" : "put away")}; engine {MB(UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong())} of {MB(UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong())} MB, scripts {MB(UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong())} of {MB(UnityEngine.Profiling.Profiler.GetMonoHeapSizeLong())} MB, {Many<Mesh>()} shapes, {Many<Texture>()} pictures, {Many<Material>()} paints, {Many<GameObject>()} things");
                // What the C library has handed out, and what it only keeps for later: a leak shows in the first, scattered free space in the second.
                if (trip == 1 || trip % 3 == 0 || trip == Trips) note("    held by kind: " + HeldKinds());
                note("    C library: " + Books(Application.temporaryCachePath)); var paints = Resources.FindObjectsOfTypeAll<Material>().GroupBy(m => m.name + " / " + (m.shader != null ? m.shader.name : "")).ToDictionary(g => g.Key, g => g.Count());
                if (trip == 6) sixth = paints; if (trip == Trips) { note("    paints that grew since trip 6: " + string.Join(", ", paints.Select(p => (p.Key, n: p.Value - (sixth.TryGetValue(p.Key, out int had) ? had : 0))).Where(p => p.n > 0).OrderByDescending(p => p.n).Take(8).Select(p => p.Key + " +" + p.n))); long full = HeldMB(); try { malloc_trim(UIntPtr.Zero); } catch (Exception) { } yield return null; note($"    after the C library gave back what it kept: {full} to {HeldMB()} MB; " + Books(Application.temporaryCachePath)); }
            }
            long early = (held[2] + held[3] + held[4] + held[5]) / 4, late = (held[Trips - 1] + held[Trips - 2] + held[Trips - 3] + held[Trips - 4]) / 4;
            long used0 = (books[2] + books[3] + books[4] + books[5]) / 4, used1 = (books[Trips - 1] + books[Trips - 2] + books[Trips - 3] + books[Trips - 4]) / 4;
            note($"{(used0 > 0 && used1 - used0 < 25 && late - early < 100 ? "PASS" : "FAIL")}  from trips 3 to 6 to trips {Trips - 3} to {Trips}: in use {used0} to {used1} MB, held with the scattered free space {early} to {late} MB, most held {most} MB");
        }
    }
}
