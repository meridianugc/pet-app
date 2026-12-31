using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace PocketPet
{
    /// Down in the salt mine: who's there, where they walk, what the guards can see, the one button for whatever is in front of
    /// you, and the way in and out. The missions themselves are in LifeMineStory.cs. Home waits while you're here: the clock
    /// there stands still, and nothing you own is touched.
    [Serializable]
    public class MineSave
    {
        public int level, lost;             // on the way up: gates behind you, and plates left on the floor
        public int saved; public bool blown;    // how many walked out, and whether there is still a mine
        public int next;                    // the mission you're up to
        public bool door;                   // the steel door has a hole in it
        public List<string> built = new List<string>();     // what's on the stand
        public List<string> picks = new List<string>();     // what you chose, for people to bring up later
    }

    public partial class Life
    {
        Workplace mine; bool mineBusy; bool InMine => mine != null && ShopIn == mine; MineSave Pit => Save.mine;
        Vector3 mineFrom; float mineFace; HouseGrid mineGridWas; CameraRig.View mineViewWas; Rect mineBoundsWas; float[] mineNeeds; int mineHp;

        /// Somebody down here: a prisoner at work, or a guard on his round.
        class Digger
        {
            public Avatar Look; public string Name; public bool Guard, There, Run, Sit; public Vector3 Goal; public Vector3[] Round, Usual; public int Leg, Step; public float Yaw = -1, NextAt, PathAt, Stuck, Speed = 1.25f, Hold = 4; public List<Vector2Int> Path; public PocketPet.Gesture.Kind Does; public GameObject Held; public Renderer[] Skin; public float LitAt;
        }
        readonly List<Digger> diggers = new List<Digger>(); Digger teo, ines, pike;
        RectTransform mineUi; Image mineImg, mineRing; string minePic = ""; Transform mineMark; float mineSeen; Digger mineSeer; Armful mineLoad; string mineLoadName;
        // The one thing the button does right now.
        Vector3 workAt; float workReach; string workIcon, workWord; int workHits, workDone; Action<int> workEach; float workedAt; bool workOn;
        readonly Stack<IEnumerator> mineRun = new Stack<IEnumerator>(); bool mineCaught, mineWatch;

        void SetUpMineHud()
        {
            mineUi = Ui.Rect("Mine", Hud.Safe); Ui.Stretch(mineUi); Hud.RoundButton(mineUi, "person", HudOn, Color.white, 128, MinePress, out mineImg); AtCorner(mineImg, 180, 300, 64); Hud.AddCaption(mineImg.transform, "Talk"); mineRing = RingPart("Going", mineImg.transform, Color.white, 142, 0.09f); mineRing.fillAmount = 0; var hold = mineImg.gameObject.AddComponent<HoldButton>(); hold.Changed = d => mineHeld = d; hold.Dragged = Rig.LookBy; mineUi.gameObject.SetActive(false);
        }

        // ---------- In and out ----------

        /// Whether the way in is on the dial.
        static readonly bool MineOpen = true;
        void GoToMine()
        {
            if (mineBusy || Deployed || InMine) return;
            if (AtWork || ShopIn != null || InCar || InTower || InFight || Underground || suitOn || StoryOn || Abroad.Here != null || Save.wanted > 0) { Toast("Finish up here first.", true); return; }
            StartCoroutine(IntoMine());
        }

        IEnumerator IntoMine()
        {
            bool bags = Pit.next < 1; mineBusy = true; Hud.CloseModal(); yield return Curtain(1, 0.5f);
            mineFrom = You.transform.position; mineFace = You.transform.eulerAngles.y; mineGridWas = You.Grid; mineViewWas = Rig.Mode; mineBoundsWas = Rig.Bounds; mineNeeds = (float[])Save.needs.Clone(); mineHp = Mathf.RoundToInt(Save.hp); if (bags) yield return RoadOrNot();
            bool up = Pit.next == 5; mine = Workplace.Build(transform, up ? "climb" : "mine", new Vector3(4800, 0, up ? 820 : 420)); climbUsed = doorPunched = doorDown = false; muleDoorAt = -1; trail.Clear(); System.Array.Clear(gateHits, 0, gateHits.Length); WarLight.You = mine.Entry; WarLight.Begin(false, mine.War.Lamps); CameraRig.Cave = mine.MineCamera;
            You.Look.Rebuild(Save.body, Save.skin, Save.hair, 104, 103, 104, 1, 0); You.Hands?.Restart(); gunOut = false; fistsOn = false; Save.hp = Mathf.Max(Save.hp, 70);
            if (!up) { if (Pit.door) mine.MineDoorFalls(1); mine.MineGate(false, true); FillMine(); ShowMule(); } StepInto(mine, up ? mine.MineNear(10, 15.9f) : mine.MineNear(28, 34), 0); Rig.Bounds = new Rect(mine.O.x - 60, mine.O.z - 60, mine.W + 120, mine.D + 120);
            for (int i = 0; i < 4; i++) yield return null; Resources.UnloadUnusedAssets(); mineBusy = false; StartPit();
        }

        /// On the road to the mine or in it: a curtain lies between them and the town, so its big shapes can go.
        public bool DeepAway => mine != null || road != null;

        /// Behind a curtain, back in the town: the shapes around you first, for two and a half seconds at most.
        IEnumerator TownBack()
        {
            float until = Time.realtimeSinceStartup + 2.5f; int quiet = 0; ShapeShelf.Hurry = true;
            while (quiet < 18 && Time.realtimeSinceStartup < until) { yield return null; quiet = ShapeShelf.Settled ? quiet + 1 : 0; }
            ShapeShelf.Hurry = false;
        }

        /// Back to where you were. The mission starts over next time; everything finished stays finished.
        void LeaveMine() { if (!mineBusy && InMine) StartCoroutine(OutOfMine()); }

        IEnumerator OutOfMine()
        {
            mineBusy = true; Hud.CloseModal(); yield return Curtain(1, 0.4f); CloseMine(); yield return null; yield return null; Resources.UnloadUnusedAssets(); yield return TownBack(); yield return Curtain(0, 0.7f); mineBusy = false;
        }

        void CloseMine()
        {
            TorchGone();
            if (mine == null) return; if (suitOn) SuitOffBelow(You.transform.position, 0); BelowAway(); mineRun.Clear(); foreach (var f in foes.ToArray()) Remove(f); foes.Clear(); foeSkin.Clear(); lockFoe = null; gaveUpToast = false; FightMap.Stop(); FightMap.Exact = null; FightMap.ExactTops = null; WarLight.Moon = 1; workOn = false; mineWatch = false; StoryChip(false); PutMineLoad(); if (mineMark != null) Destroy(mineMark.gameObject); mineMark = null; Show(mineUi, false);
            foreach (var d in diggers) { if (d.Held != null) Destroy(d.Held); if (d.Look != null) Destroy(d.Look.gameObject); } diggers.Clear(); muleSkin = null; teo = ines = pike = null; NoMule(); if (mineCell != null) Destroy(mineCell.gameObject); mineCell = null;
            CameraRig.Cave = null; WarLight.End(); ShopIn = null; TakeDown(ref mine); You.Restyle(Save); You.Hands?.Restart(); You.ResetAll(); You.Cap = 1; crouched = false; if (mineNeeds != null) System.Array.Copy(mineNeeds, Save.needs, Mathf.Min(mineNeeds.Length, Save.needs.Length)); Save.hp = Mathf.Max(Save.hp, mineHp);
            You.Grid = mineGridWas; You.Place(mineFrom, mineFace); Rig.Mode = mineViewWas; Rig.Bounds = mineBoundsWas; Rig.FollowTarget = You.transform; Rig.Focus = mineFrom; Rig.Yaw = mineFace; Rig.Snap(); if (!Shooting) Save.Write();
        }

        // ---------- The people ----------

        static readonly Who
            Teo = new Who { Id = "teo", Name = "Teo Lark", Model = "Casual2_Male", Skin = 3, Hair = 2, Top = 104, Bottom = 103, Color = "#4F7D8A", Voice = 1, Pitch = 1.08f, Rate = 1.05f },
            Ines = new Who { Id = "ines", Name = "Ines Marrow", Model = "Casual3_Female", Skin = 2, Hair = 5, Top = 104, Bottom = 103, Color = "#B9713A", Voice = 2, Pitch = 0.98f, Rate = 0.98f },
            Pike = new Who { Id = "pike", Name = "Old Pike", Model = "Casual_Bald", Skin = 1, Hair = 0, Top = 104, Bottom = 103, Color = "#77735F", Voice = 2, Pitch = 0.82f, Rate = 0.9f },
            Rusk = new Who { Id = "rusk", Name = "Sergeant Rusk", Model = "Casual3_Male", Skin = 0, Hair = 1, Top = 106, Bottom = 106, Color = "#5E2E2A", Voice = 3, Pitch = 0.78f, Rate = 0.95f };

        Digger Mate(Who w, float x, float z, float yaw, PocketPet.Gesture.Kind does = PocketPet.Gesture.Kind.None)
        {
            var a = Avatar.Spawn(mine.transform, w.Model, w.Skin, w.Hair, w.Top, w.Bottom, w.Name); var d = new Digger { Look = a, Name = w.Name, Goal = mine.MineNear(x, z), Yaw = yaw, Does = does }; a.transform.SetPositionAndRotation(d.Goal, Quaternion.Euler(0, yaw, 0)); a.Play("idle", false, true); diggers.Add(d); return d;
        }

        Digger MineGuard(string name, params Vector2[] round)
        {
            int i = diggers.Count; var d = Mate(new Who { Name = name, Model = MilitiaModels[i % MilitiaModels.Length], Skin = i % 5, Hair = i % 4, Top = i % 2 == 0 ? 106 : 103, Bottom = 103 }, round[0].x, round[0].y, 0); d.Guard = true; d.Round = Array.ConvertAll(round, r => mine.MineNear(r.x, r.y)); d.Speed = 1.05f; d.NextAt = Time.time + 2 + i % 3;
            ArmyKit.Hat(d.Look, ArmyKit.Scarf, "ScarfBlack"); d.Held = Arms.Make(mine.transform, GunKey("ak47")); var h = d.Held.AddComponent<GunHold>(); h.Hand = d.Look.Hand; h.Owner = d.Look.transform; return d;
        }

        void FillMine()
        {
            teo = Mate(Teo, 29.2f, 35.6f, 200); ines = Mate(Ines, 59.6f, 83.1f, 0, PocketPet.Gesture.Kind.Wipe); pike = Mate(Pike, 14.4f, 26.6f, 90, PocketPet.Gesture.Kind.Rest);
            // Everybody else has a job: at the wrecks, at the rock, at the carts.
            var more = new (float x, float z, float yaw, PocketPet.Gesture.Kind does, string body, int skin, int hair)[] { (69.4f, 43.8f, 150, PocketPet.Gesture.Kind.Repair, "Casual_Male", 4, 1), (76.6f, 58.2f, 280, PocketPet.Gesture.Kind.Lift, "Casual2_Male", 0, 3), (43.6f, 45.2f, 160, PocketPet.Gesture.Kind.Lift, "Casual3_Male", 2, 4), (92.2f, 31.0f, 90, PocketPet.Gesture.Kind.Push, "Casual_Bald", 5, 0), (22.8f, 48.6f, 40, PocketPet.Gesture.Kind.Lift, "Casual2_Female", 1, 2), (57.2f, 74.6f, 200, PocketPet.Gesture.Kind.Carry, "Casual_Male", 2, 5) };
            foreach (var m in more) { var d = Mate(new Who { Name = "Prisoner", Model = m.body, Skin = m.skin, Hair = m.hair, Top = diggers.Count % 3 == 0 ? 103 : 104, Bottom = diggers.Count % 2 == 0 ? 104 : 103 }, m.x, m.z, m.yaw, m.does); }
            MineGuard("Sergeant Rusk", new Vector2(44, 53), new Vector2(62, 54), new Vector2(76, 54), new Vector2(66, 62), new Vector2(48, 53)); MineGuard("Guard", new Vector2(50.5f, 75.5f), new Vector2(57.4f, 66), new Vector2(46, 60), new Vector2(41, 53), new Vector2(57.4f, 66)); MineGuard("Guard", new Vector2(30, 48.6f), new Vector2(14, 50.5f), new Vector2(8.5f, 54), new Vector2(38, 49.6f)); MineGuard("Guard", new Vector2(88, 42.6f), new Vector2(93.6f, 36), new Vector2(92, 20.4f), new Vector2(60, 19.6f), new Vector2(92, 22));
        }

        void SendTo(Digger d, Vector3 at, float yaw = -1, bool run = false, PocketPet.Gesture.Kind does = PocketPet.Gesture.Kind.None) { if (d == null || d.Look == null) return; if (d.Look.TryGetComponent<PocketPet.Gesture>(out var g)) g.Clear(); GetUp(d); d.Goal = at; d.Yaw = yaw; d.Run = run; d.Does = does; d.There = false; d.Path = null; d.Stuck = 0; }
        void GetUp(Digger d) { if (!d.Sit) return; d.Sit = false; var p = mine.MineNear(d.Look.transform.position.x - mine.O.x, d.Look.transform.position.z - mine.O.z); d.Look.transform.position = p; d.Look.Play("idle", true, true); }
        void SitDown(Digger d, Vector3 at, float yaw) { d.Goal = at; d.There = true; d.Sit = true; d.Look.transform.SetPositionAndRotation(at + Vector3.up * (0.45f + Sim.SitLift), Quaternion.Euler(0, yaw, 0)); d.Look.Freeze("sitdown"); }

        void DiggerTick(Digger d, float dt)
        {
            var a = d.Look; if (a == null || d.Sit) return; var t = a.transform; float now = Time.time;
            if (d.Guard && d.There && now > d.NextAt && d != mineSeer) { d.Leg = (d.Leg + 1) % d.Round.Length; SendTo(d, d.Round[d.Leg]); }
            if (d.There) { a.Play("idle", false, true); if (d.Yaw >= 0) t.rotation = Quaternion.Slerp(t.rotation, Quaternion.Euler(0, d.Yaw, 0), dt * 5); else if (d.Guard && d != mineSeer) t.Rotate(0, Mathf.Sin(now * 0.7f + d.Leg) * 26 * dt, 0); return; }
            var to = Flat(d.Goal - t.position); if (to.magnitude < 0.16f || d.Stuck > 3 && to.magnitude < 1.6f) { d.There = true; d.Run = false; d.NextAt = now + d.Hold; if (d.Does != PocketPet.Gesture.Kind.None) HandsOf(a).Set(d.Does); return; }
            var g = mine.Grid;
            if (d.Path == null || now > d.PathAt) { d.PathAt = now + 2.4f; var p0 = HouseGrid.ToCell(t.position); var p1 = HouseGrid.ToCell(d.Goal); if (!g.Walkable(p0)) p0 = g.NearestWalkable(p0, p1); if (!g.Walkable(p1)) p1 = g.NearestWalkable(p1, p0); d.Path = g.FindPath(p0, p1); d.Step = d.Path != null && d.Path.Count > 1 ? 1 : 0; }
            bool last = d.Path == null || d.Path.Count == 0 || d.Step >= d.Path.Count - 1; var next = last ? d.Goal : HouseGrid.ToWorld(d.Path[d.Step]); var way = Flat(next - t.position); if (!last && way.magnitude < 0.45f) { d.Step++; return; } if (way.sqrMagnitude < 0.0004f) { d.Stuck += dt; return; }
            Vector3 push = Vector3.zero; void Away(Vector3 p) { var off = Flat(t.position - p); float m = off.magnitude; if (m < 0.8f && m > 0.01f) push += off / m * (0.8f - m) + Vector3.Cross(Vector3.up, off / m) * (0.8f - m) * 0.8f; } Away(You.transform.position); foreach (var o in diggers) if (o != d && o.Look != null) Away(o.Look.transform.position);
            float speed = d.Run ? 3.6f : d.Speed; var move = Vector3.ClampMagnitude((way.normalized + push * 1.4f).normalized * speed * dt, way.magnitude); var was = t.position; var want = was + move;
            // Along the wall when the wall is in the way; free of it when somehow already in it.
            if (g.Stand(want, 0.18f) || !g.Stand(was, 0.16f)) t.position = want; else if (g.Stand(was + new Vector3(move.x, 0, 0), 0.18f) && Mathf.Abs(move.x) > 0.001f) t.position = was + new Vector3(move.x, 0, 0); else if (g.Stand(was + new Vector3(0, 0, move.z), 0.18f) && Mathf.Abs(move.z) > 0.001f) t.position = was + new Vector3(0, 0, move.z);
            float went = (t.position - was).magnitude; d.Stuck = went < speed * dt * 0.3f ? d.Stuck + dt : Mathf.Max(0, d.Stuck - dt); if (d.Stuck > 6) { t.position = mine.MineNear(next.x - mine.O.x, next.z - mine.O.z); d.Stuck = 0; }
            t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(way), dt * 7); a.Play(d.Run ? "run" : "walk", false, true);
        }

        // ---------- Their own light ----------

        static MaterialPropertyBlock lampBlock; static readonly UnityEngine.Rendering.SphericalHarmonicsL2[] lampOne = new UnityEngine.Rendering.SphericalHarmonicsL2[1]; Renderer[] muleSkin; float muleLitAt, gateLitAt;
        static void LightUp(Renderer[] skin, Vector3 at)
        {
            lampBlock ??= new MaterialPropertyBlock(); lampBlock.Clear(); lampOne[0] = WarLight.At(at); lampBlock.CopySHCoefficientArraysFrom(lampOne);
            foreach (var r in skin) if (r != null) { r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.CustomProvided; r.SetPropertyBlock(lampBlock); }
        }
        void LampTick()
        {
            var me = You.transform.position; int left = 4; foreach (var d in diggers)
            {
                if (left == 0) break; if (d.Look == null || Time.time < d.LitAt) continue; left--; d.LitAt = Time.time + (Flat(d.Look.transform.position - me).magnitude < 25 ? 0.1f : 0.4f);
                if (d.Skin == null) { var l = new List<Renderer>(d.Look.GetComponentsInChildren<Renderer>(true)); if (d.Held != null) l.AddRange(d.Held.GetComponentsInChildren<Renderer>(true)); d.Skin = l.ToArray(); } LightUp(d.Skin, d.Look.transform.position);
            }
            if (mine.Id == "climb" && Time.time > gateLitAt) { gateLitAt = Time.time + 0.1f; for (int i = 0; i <= mine.PitGates; i++) { var at = i < mine.PitGates ? mine.PitGateAt(i) : mine.Floored(mine.P0(62, 0, 113.8f)); if (Flat(at - me).magnitude < 24) LightUp(mine.GateSkin(i), at + Vector3.up * 0.5f + Flat(me - at).normalized * 0.7f); } }
            if (mule != null && Time.time > muleLitAt) { muleLitAt = Time.time + 0.15f; muleSkin ??= mule.Skin; LightUp(muleSkin, mule.transform.position + (muleOn ? Vector3.zero : mule.transform.forward * 0.8f)); }
        }

        /// The guard who can see you now: in front of him, not too far, nothing in between. Bent low you're harder to see.
        Digger MineSpotter() => MineSees(You.transform.position);
        Digger MineSees(Vector3 me)
        {
            float far = (crouched ? 7.5f : You.Run ? 17 : 13) * Mathf.Lerp(1, 0.75f, mineNight); foreach (var d in diggers) { if (!d.Guard || d.Look == null) continue; var to = Flat(me - d.Look.transform.position); float m = to.magnitude; if (m > far || m > 1.7f && Vector3.Angle(d.Look.transform.forward, to) > 52) continue; if (mine.MineClear(d.Look.transform.position, me)) return d; } return null;
        }

        // ---------- Every frame ----------

        void MineTick(float dt)
        {
            if (mine == null) return; if (cuffed) You.Cap = 0; mine.MineTick(dt); WarLight.You = You.transform.position + Vector3.up; dt = Mathf.Min(dt, 0.1f); for (int i = 0; i < Save.needs.Length; i++) Save.needs[i] = Mathf.Max(Save.needs[i], 45); Save.hp = Mathf.Max(Save.hp, 40);
            for (int i = 0; i < diggers.Count; i++) { var d = diggers[i]; DiggerTick(d, dt); if (d.Look != null && !d.Sit) { var p = d.Look.transform.position; p.y = mine.MineFloor(p); d.Look.transform.position = p; } } TrailTick(); DoorFallTick(dt); if (mine.War.Lamps != null) LampTick(); WatchTick(dt); if (mineBusy) return; PitTick(); MineButton(); MarkTick(); TorchTick(dt); SeeRing();
        }

        /// While you're carrying something you shouldn't, eyes on you fill the bar.
        void WatchTick(float dt)
        {
            if (!mineWatch || mineCaught || cuffed) { if (mineSeen > 0) { mineSeen = 0; mineSeer = null; GoalBar(-1, default); } return; }
            var s = MineSpotter(); if (s != null) { if (mineSeer == null && mineSeen <= 0) { NpcLine(s.Look, Random.value < 0.5f ? "You. Stop there." : "What's that you've got?", 1.6f); Sfx("ui_error_004", 0.35f); } mineSeer = s; s.Look.transform.rotation = Quaternion.Slerp(s.Look.transform.rotation, Quaternion.LookRotation(Flat(You.transform.position - s.Look.transform.position) + Vector3.forward * 0.001f), dt * 6); float near = Mathf.InverseLerp(14, 2, Flat(You.transform.position - s.Look.transform.position).magnitude); mineSeen += dt * Mathf.Lerp(0.4f, 1.5f, near) * (crouched ? 0.65f : 1); }
            else { mineSeen = Mathf.Max(0, mineSeen - dt * 0.55f); if (mineSeen <= 0) mineSeer = null; }
            GoalBar(mineSeen > 0 ? mineSeen : -1, Hud.Coral); if (mineSeen >= 1) { mineCaught = true; mineSeen = 0; GoalBar(-1, default); }
        }

        void MineButton()
        {
            bool near = WorkNear; if (near && !mineUi.gameObject.activeSelf) mineUi.SetAsLastSibling(); Show(mineUi, near); if (!near) { mineHeld = false; return; } if (mineHeld && workHits > 1) MinePress(); if (!workOn) return;
            SetIcon(mineImg, ref minePic, workIcon, workWord); var pic = ActIcons.Art(workIcon); if (pic != null) mineImg.transform.Find("Icon").GetComponent<Image>().sprite = pic; var cap = mineImg.transform.Find("Caption"); if (cap != null) cap.GetComponent<Text>().text = workWord; if (muleOn) AtCorner(mineImg, 300, 118, 64); else BigSpot(mineImg); mineImg.color = HudOn; mineRing.fillAmount = workHits > 1 ? workDone / (float)workHits : 0;
        }

        void MinePress()
        {
            if (!workOn || Time.time < workedAt + (workHits > 1 ? 0.38f : 0.1f)) return; if (Speed == 0) SetSpeed(1); workedAt = Time.time; workDone++; workEach?.Invoke(workDone); if (workHits > 1) { if (torchHeld == null && toolHeld == null) You.Hands?.Press(You.transform.position + You.transform.forward * 0.6f + Vector3.up * 1.0f); Haptics.Hit(0.3f); }
        }

        /// A slow ring on the floor where the next thing is.
        void MarkTick()
        {
            bool on = goalAt != null && chip != null && chip.gameObject.activeSelf && !sceneOn; if (mineMark == null) { if (!on) return; var g = new GameObject("Where next"); g.transform.SetParent(mine.transform, false); var l = g.AddComponent<LineRenderer>(); l.useWorldSpace = false; l.loop = true; l.positionCount = 40; l.sharedMaterial = Suit.Soft(); l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; l.widthMultiplier = 0.09f; l.alignment = LineAlignment.TransformZ; g.transform.rotation = Quaternion.Euler(90, 0, 0); for (int i = 0; i < 40; i++) l.SetPosition(i, new Vector3(Mathf.Cos(i / 40f * 6.2832f), Mathf.Sin(i / 40f * 6.2832f), 0)); mineMark = g.transform; }
            if (mineMark.gameObject.activeSelf != on) mineMark.gameObject.SetActive(on); if (!on) return; mineMark.position = goalAt.Value + Vector3.up * 0.06f; float k = 0.5f + 0.5f * Mathf.Sin(Time.time * 3); mineMark.localScale = Vector3.one * (0.55f + 0.12f * k); var line = mineMark.GetComponent<LineRenderer>(); line.startColor = line.endColor = new Color(1, 0.78f, 0.34f, 0.45f + 0.35f * k);
        }

        // ---------- In your arms ----------

        void TakeMineLoad(string name)
        {
            PutMineLoad(); var g = new GameObject(name); var k = new Kit(); var olive = Shapes.Mat(Shapes.Hex("#4E5638"), 0.35f); var rust = Shapes.Mat(Shapes.Hex("#6B3A22"), 0.2f); var steel = Shapes.Mat(Shapes.Hex("#77736D"), 0.6f); var salt = PocketPet.Surf.Get("plaster", "#E6DCD2") ?? Shapes.Mat(Shapes.Hex("#E6DCD2"), 0.3f); var v = Vector3.zero;
            switch (name)
            {
                case "plate": k.Box(olive, v, new Vector3(0.62f, 0.035f, 0.44f), Quaternion.Euler(3, 4, -4), Vector2.one, true, true); k.Box(rust, new Vector3(0.05f, 0.05f, -0.03f), new Vector3(0.5f, 0.03f, 0.36f), Quaternion.Euler(-2, -9, 3), Vector2.one, true, true); for (int i = 0; i < 6; i++) k.Tube(steel, new Vector3(-0.24f + i * 0.095f, 0.06f, 0.10f), new Vector3(-0.24f + i * 0.095f, 0.085f, 0.10f), 0.012f, 6); break;
                case "salt": k.Box(salt, v, new Vector3(0.46f, 0.3f, 0.34f), Quaternion.Euler(0, 6, 0), Vector2.one, true, true); break;
                case "arm": k.Tube(steel, new Vector3(-0.34f, 0, 0), new Vector3(0.05f, 0, 0), 0.075f, 14); k.Tube(olive, new Vector3(0.0f, 0, 0), new Vector3(0.36f, 0.02f, 0), 0.045f, 12); k.Tube(rust, new Vector3(-0.38f, 0, -0.07f), new Vector3(-0.38f, 0, 0.07f), 0.05f, 10); k.Tube(rust, new Vector3(0.38f, 0.02f, -0.06f), new Vector3(0.38f, 0.02f, 0.06f), 0.045f, 10); break;
                case "legs": foreach (float z in new[] { -0.1f, 0.1f }) { k.Box(olive, new Vector3(0, 0, z), new Vector3(0.6f, 0.13f, 0.15f), Quaternion.Euler(0, 0, z * 20), Vector2.one, true, true); k.Tube(steel, new Vector3(-0.3f, 0.09f, z), new Vector3(0.3f, 0.09f, z), 0.02f, 8); } break;
                case "tips": k.Box(rust, v, new Vector3(0.3f, 0.14f, 0.2f), Quaternion.identity, Vector2.one, true, true); for (int i = 0; i < 4; i++) k.Tube(steel, new Vector3(-0.1f + i * 0.065f, 0.07f, 0), new Vector3(-0.1f + i * 0.065f, 0.2f, 0.02f), 0.014f, 8, true, 0.006f); break;
                case "cell": k.Tube(steel, new Vector3(-0.2f, 0, 0), new Vector3(-0.15f, 0, 0), 0.105f, 16); k.Tube(steel, new Vector3(0.15f, 0, 0), new Vector3(0.2f, 0, 0), 0.105f, 16); k.Tube(Shapes.Glow(new Color(1, 0.56f, 0.2f)), new Vector3(-0.15f, 0, 0), new Vector3(0.15f, 0, 0), 0.082f, 16); for (int i = 0; i < 4; i++) { var q = Quaternion.Euler(i * 90 + 45, 0, 0) * Vector3.up * 0.095f; k.Tube(rust, q - Vector3.right * 0.16f, q + Vector3.right * 0.16f, 0.012f, 6); } break;
            }
            k.Build(g.transform, "Load", true, true); g.transform.SetParent(mine.transform, true); mineLoad = g.AddComponent<Armful>(); mineLoadName = name; Sfx(name == "salt" ? "impactSoft_medium_000" : "impactPlate_heavy_001", 0.45f);
        }
        void PutMineLoad() { if (mineLoad != null) Destroy(mineLoad.gameObject); mineLoad = null; mineLoadName = null; }

        // ---------- What's on the stand ----------

        MuleSuit mule;
        void ShowMule()
        {
            if (mule == null) mule = MuleSuit.Build(mine.transform, mine.O + mine.War.Spot("stand") + new Vector3(0, 0.12f, 0.35f), 180);
            foreach (string p in MuleSuit.PieceNames) mule.ShowPiece(p, Pit.built.Contains(p)); MuleShape(); MuleHeat(Pit.built.Contains("Back") && Pit.next > 3 ? 0.35f : 0);
        }
        /// The seams of it: black when it's cold, orange when the cell is in.
        void MuleHeat(float k) { if (mule != null) mule.Shine(k); }
        void NoMule() { if (muleOn) MuleOff(); if (mule != null) Destroy(mule.gameObject); mule = null; muleSkin = null; }
        void PutOn(string part, bool save = true) { if (!Pit.built.Contains(part)) Pit.built.Add(part); if (mule != null) { mule.ShowPiece(part, true); Bullets.Burst(mule.MiddleOf(part), Vector3.up, Vector3.down, Bullets.Kind.Metal, 1.4f); } Sfx("metal_hit", 0.7f); }
    }
}
