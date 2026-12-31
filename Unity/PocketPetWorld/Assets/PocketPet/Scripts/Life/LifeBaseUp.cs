using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What your money puts up at Post Nine: a gym, an armory, a field hospital, watchtowers, a proper helipad and a bar. Each of
    /// them has a board with a drawing on it where it would stand, and does something for you once it's there. And one night, in month
    /// two, they come for the place: through the gate, with mortars first and a truck that isn't going to stop.
    public partial class Life
    {
        internal const int UpGym = 0, UpArmory = 1, UpHospital = 2, UpTowers = 3, UpPad = 4, UpBar = 5; const int AttackStage = 35;
        internal class PostUp { public string Name, Icon, Prop, Says, Does, Button; public int Cost; public (float x, float z, int yaw)[] At; public Vector3 Sign; }
        internal static readonly PostUp[] PostUps =
        {
            new PostUp { Name = "Gym", Icon = "person-lifting-weights", Prop = "gym", Cost = 4000, At = new[] { (198f, -32.5f, 0) }, Sign = new Vector3(198, -32.5f, 0), Button = "boxing-glove", Says = "Boone wants a bench. Vance wants everybody to stop carrying water with their backs.", Does = "Everything that hits you out there hits a tenth less" },
            new PostUp { Name = "Armory", Icon = "handgun", Prop = "armory", Cost = 6500, At = new[] { (211.5f, -17f, 90) }, Sign = new Vector3(210.6f, -17, 90), Button = "wrench", Says = "Right now the rifles live under a tarp, next to the onions.", Does = "One more of everything on the radio, every time you go out" },
            new PostUp { Name = "Field hospital", Icon = "hospital", Prop = "medtent", Cost = 8000, At = new[] { (171f, -14.5f, 0) }, Sign = new Vector3(171, -14.5f, 0), Button = "syringe", Says = "Four real beds, a lamp you can see by, and a table that isn't also where we eat.", Does = "Your people heal twice as fast, and you leave patched up" },
            new PostUp { Name = "Watchtowers", Icon = "eyes", Prop = "tower", Cost = 7000, At = new[] { (210.8f, -5.2f, 0), (149.2f, -60.6f, 180) }, Sign = new Vector3(208.6f, -4.6f, 40), Button = null, Says = "Two corners nobody's watching. Imani has said so. Twice. That's a speech, for her.", Does = "Two guns up high, and half as many shells get walked in at night" },
            new PostUp { Name = "Helipad", Icon = "helicopter", Prop = "padlights", Cost = 9000, At = new[] { (200.5f, -54f, 0) }, Sign = new Vector3(190.4f, -47.6f, 20), Button = null, Says = "Kite lands on a painted square, in the dark, and says a word every time. Give him lights. And fuel.", Does = "Kite can come once more on every job" },
            new PostUp { Name = "Bar", Icon = "beer-mug", Prop = "bar", Cost = 5000, At = new[] { (211.5f, -27f, 90) }, Sign = new Vector3(210, -27, 90), Button = "beer-mug", Says = "It's four pallets and a fridge. It's the most important building in the war.", Does = "Everybody trusts you a little more every morning" },
        };
        /// What of each of them is in the way, measured from the thing itself: x, z, x, z and how tall.
        static readonly float[][] UpSolid =
        {
            new[] { -4, -3, -3.5f, -2.75f, 2.6f, -4, 2.75f, -3.5f, 3, 2.6f, -3.5f, 0.5f, -1.25f, 0.75f, 1.3f, -2.75f, -0.5f, -2, 0.5f, 0.5f, -2.75f, 0.75f, -2, 1, 0.5f, -1, 0.75f, -0.5f, 1, 1.6f, -1, 1, -0.5f, 1.25f, 2.6f, -1, 1.25f, -0.5f, 1.5f, 1.6f, -0.75f, 2, -0.5f, 2.25f, 2.6f, -0.5f, -2.5f, 0.25f, -0.75f, 0.6f, -0.5f, 1, 0.5f, 1.25f, 1.5f, -0.25f, -3, 0.25f, -2.75f, 2.6f, -0.25f, 2.75f, 0.25f, 3, 2.6f, 0.5f, 0.75f, 1, 1, 1.6f, 0.5f, 1, 1, 1.25f, 2.6f, 0.5f, 1.25f, 1, 1.5f, 1.6f, 0.5f, 2, 0.75f, 2.25f, 2.6f, 2, 0, 2.5f, 0.5f, 2.6f, 2.5f, -2.25f, 3.5f, -1.5f, 0.9f, 2.75f, -2.5f, 3.25f, -2.25f, 0.8f, 3.25f, 1, 4, 1.75f, 0.7f, 3.5f, -3, 4, -2.75f, 2.6f, 3.5f, 2.75f, 4, 3, 2.6f },
            new[] { -3.25f, -1.5f, -2.75f, -1, 2.6f, -3.25f, -1, -2.75f, 1, 1.6f, -3.25f, 1, -2.75f, 1.5f, 2.6f, -2.75f, -1, -2, -0.5f, 0.9f, -2.75f, -0.5f, -2.5f, -0.25f, 0.9f, -2.75f, 0.75f, 1.5f, 1, 1.6f, -2.75f, 1, -2, 1.5f, 1.6f, -2.25f, -0.5f, -2, -0.25f, 0.5f, -2, -1.25f, -1, -0.5f, 0.5f, -2, 1, -1.75f, 1.25f, 2.6f, -2, 1.25f, 2.75f, 1.5f, 1.6f, -1.75f, 1, -1.25f, 1.25f, 1.6f, -1.25f, 1, -0.75f, 1.25f, 2.6f, -0.75f, 1, -0.25f, 1.25f, 1.6f, -0.25f, 1, 0, 1.25f, 2.6f, 0, 1, 0.75f, 1.25f, 1.6f, 0.75f, 1, 1, 1.25f, 2.6f, 1, 1, 1.5f, 1.25f, 1.6f, 1.5f, 0, 2.75f, 1, 1.1f, 1.5f, 1, 1.75f, 1.25f, 2.6f, 1.75f, 1, 2.75f, 1.25f, 1.6f, 2.75f, -1.5f, 3.25f, -1, 2.6f, 2.75f, -1, 3.25f, 1, 1.6f, 2.75f, 1, 3.25f, 1.5f, 2.6f },
            new[] { -3.75f, -4.75f, -3.25f, -4.25f, 2.6f, -3.75f, -2.75f, -3.25f, -2.5f, 2.6f, -3.75f, -1, -3.25f, -0.75f, 2.6f, -3.75f, 0.75f, -3.25f, 1, 2.6f, -3.75f, 2.5f, -2.5f, 2.75f, 2.6f, -3.75f, 4.25f, -3.25f, 4.75f, 2.6f, -3.5f, -4.25f, -3.25f, -2.75f, 2.6f, -3.5f, -2.5f, -3.25f, -1, 2.6f, -3.5f, -0.75f, -3.25f, 0.75f, 2.6f, -3.5f, 1, -3.25f, 2.5f, 2.6f, -3.5f, 2.75f, -3, 4.25f, 2.6f, -3, -4, -1.75f, -2.5f, 1, -3, -2.5f, -2.25f, -2.25f, 0.8f, -3, -2.25f, -2, -2, 1.1f, -3, -2, -2, -1.75f, 0.7f, -3, -1, -1.75f, 0.5f, 0.8f, -3, 0.5f, -2.25f, 1, 0.9f, -3, 1, -2, 1.25f, 1.1f, -3, 4, -2.5f, 4.25f, 2.6f, -2.75f, 2.75f, -2.5f, 4, 2.6f, -2.25f, -2.5f, -1.75f, -2.25f, 1.5f, -2.25f, 0.5f, -2, 0.75f, 1, -2.25f, 0.75f, -2, 1, 1.3f, -2, -2.25f, -1.75f, -2, 2.6f, -2, 0.5f, -1.75f, 0.75f, 0.7f, -2, 0.75f, -1.75f, 1.25f, 2.6f, -0.5f, 1.5f, 0.5f, 3.75f, 1, 1.75f, -4, 3, -2.5f, 1, 1.75f, -2.5f, 2.25f, -2.25f, 1.5f, 1.75f, -2.25f, 2, -2, 2.6f, 1.75f, -0.75f, 3, 0.75f, 1, 1.75f, 0.75f, 2, 1.25f, 2.6f, 2, -2.25f, 3, -2, 1.1f, 2, -2, 3, -1.75f, 0.7f, 2, -1, 3, -0.75f, 0.7f, 2, 0.75f, 2.25f, 1, 1.3f, 2, 1, 3, 1.25f, 1.1f, 2.25f, -2.5f, 3, -2.25f, 0.8f, 2.25f, 0.75f, 3, 1, 0.8f, 2.5f, 2.5f, 2.75f, 4.25f, 2.6f, 2.75f, 2.5f, 3.75f, 2.75f, 2.6f, 2.75f, 4, 3.5f, 4.25f, 2.6f, 3, 2.75f, 3.5f, 4, 2.6f, 3.25f, -4.75f, 3.5f, 2.5f, 2.6f, 3.25f, 4.25f, 3.75f, 4.75f, 2.6f, 3.5f, -4.75f, 3.75f, -4.25f, 2.6f, 3.5f, -2.75f, 3.75f, -2.5f, 2.6f, 3.5f, -1, 3.75f, -0.75f, 2.6f, 3.5f, 0.75f, 3.75f, 1, 2.6f },
            new[] { -1.75f, -1.75f, -1.5f, -1.5f, 0.9f, -1.75f, -1.5f, -1.5f, -1.25f, 1.2f, -1.75f, 0.5f, -1.25f, 1.25f, 0.9f, -1.75f, 1.25f, -1.5f, 1.5f, 1.2f, -1.75f, 1.5f, -1.5f, 1.75f, 0.9f, -1.5f, -1.75f, -1.25f, -1.5f, 1.4f, -1.5f, -1.5f, -1.25f, -1.25f, 2.6f, -1.5f, -1, -1.25f, -0.5f, 2.6f, -1.5f, -0.5f, -1.25f, 0, 1.5f, -1.5f, 0, -1.25f, 0.5f, 1.2f, -1.5f, 1.25f, -1.25f, 1.5f, 2.6f, -1.5f, 1.5f, -1.25f, 1.75f, 1.4f, -1, -1.5f, -0.5f, -1.25f, 2.6f, -1, 1.25f, -0.5f, 1.5f, 2.6f, -0.5f, -1.5f, 0, -1.25f, 1.5f, -0.5f, 1.25f, 0, 1.5f, 1.5f, -0.5f, 1.5f, 0.5f, 1.75f, 2.6f, 0, -1.5f, 0.5f, -1.25f, 1.2f, 0, 1.25f, 0.5f, 1.5f, 1.2f, 0.5f, -1.5f, 1, -1.25f, 0.9f, 0.5f, 1.25f, 1, 1.75f, 0.9f, 0.75f, -1.75f, 1.25f, -1.5f, 0.6f, 1, -1.5f, 1.25f, -1.25f, 0.6f, 1, 1.25f, 1.25f, 1.75f, 0.6f, 1.25f, -1.75f, 1.5f, -1.5f, 1.4f, 1.25f, -1.5f, 1.5f, -1.25f, 2.6f, 1.25f, -1, 1.5f, -0.5f, 2.6f, 1.25f, -0.5f, 1.5f, 0, 1.5f, 1.25f, 0, 1.5f, 0.5f, 1.2f, 1.25f, 0.5f, 1.5f, 1, 0.9f, 1.25f, 1, 1.75f, 1.25f, 0.6f, 1.25f, 1.25f, 1.5f, 1.5f, 2.6f, 1.25f, 1.5f, 1.5f, 1.75f, 1.4f, 1.5f, -1.75f, 1.75f, -1.5f, 0.9f, 1.5f, -1.5f, 1.75f, -1.25f, 1.2f, 1.5f, 0.75f, 1.75f, 1, 0.6f, 1.5f, 1.25f, 1.75f, 1.5f, 1.2f, 1.5f, 1.5f, 1.75f, 1.75f, 0.9f },
            new[] { -9.25f, 9.25f, -8.75f, 11.25f, 0.7f, -8.75f, 9.25f, -6, 11.25f, 0.9f, -5.75f, 9.75f, -4.75f, 10.5f, 0.7f, -4.75f, 9.5f, -4.5f, 10, 0.4f, 9.5f, 8.25f, 9.75f, 8.5f, 2.6f },
            new[] { -2.75f, -2, -2.5f, 2, 2.6f, -2.5f, -2, -2.25f, -1.75f, 2.6f, -2.5f, 0.25f, -2.25f, 0.75f, 2.6f, -2.5f, 1.75f, 2.75f, 2, 2.6f, -2, -1.25f, 1.25f, -0.5f, 1.2f, -2, 1.5f, 2, 1.75f, 2.6f, -1.75f, -2, -1.25f, -1.25f, 0.8f, -0.75f, -2, -0.25f, -1.25f, 0.8f, 0.25f, -2, 0.75f, -1.25f, 0.8f, 1.25f, -2, 1.75f, -1.25f, 0.8f, 1.25f, -1.25f, 2.25f, -1, 1.1f, 1.25f, -1, 2, -0.5f, 1.4f, 2, -1, 2.25f, -0.5f, 1.1f, 2.25f, -2, 2.75f, -1.75f, 2.6f, 2.5f, -1.75f, 2.75f, 1.75f, 2.6f }
        };

        internal bool HasUp(int k) => (Save.baseUp & 1 << k) != 0;
        Transform upsRoot; readonly List<FightMap.Box> upBoxes = new List<FightMap.Box>(); readonly List<Vector2Int> upCells = new List<Vector2Int>(); readonly List<Avatar> towerMen = new List<Avatar>(); readonly float[] towerNext = new float[2];

        /// Everything that's been paid for, standing where it stands, and a board on two stakes for what hasn't.
        void UpsStand()
        {
            UpsGone(); if (karsa == null || karsa.Varos == null || karsa.Varos.Zone > 0) return; upsRoot = new GameObject("What you've built").transform; upsRoot.SetParent(karsa.transform, false); upsRoot.position = Vector3.zero;
            for (int k = 0; k < PostUps.Length; k++)
            {
                var u = PostUps[k]; if (!HasUp(k)) { var s = WarProps.Put("siteplan", upsRoot); s.SetPositionAndRotation(CT(u.Sign.x, u.Sign.y), Quaternion.Euler(0, u.Sign.z, 0)); continue; }
                foreach (var (x, z, yaw) in u.At)
                {
                    var t = WarProps.Put(u.Prop, upsRoot); t.SetPositionAndRotation(CT(x, z), Quaternion.Euler(0, yaw, 0)); var cover = new Dictionary<Vector2Int, float>(); var v = UpSolid[k];
                    for (int i = 0; i + 4 < v.Length; i += 5)
                    {
                        var a = t.rotation * new Vector3(v[i], 0, v[i + 1]) + t.position; var b = t.rotation * new Vector3(v[i + 2], 0, v[i + 3]) + t.position; var r = Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.z, b.z), Mathf.Max(a.x, b.x), Mathf.Max(a.z, b.z)); var box = new FightMap.Box { R = r, Top = v[i + 4] }; upBoxes.Add(box); FightMap.Sills.Add(box);
                        for (int cx = Mathf.FloorToInt(r.xMin); cx < r.xMax; cx++) for (int cz = Mathf.FloorToInt(r.yMin); cz < r.yMax; cz++) { var c = new Vector2Int(cx, cz); float part = (Mathf.Min(r.xMax, cx + 1) - Mathf.Max(r.xMin, cx)) * (Mathf.Min(r.yMax, cz + 1) - Mathf.Max(r.yMin, cz)); cover[c] = (cover.TryGetValue(c, out var was) ? was : 0) + part; }
                    }
                    foreach (var kv in cover) if (kv.Value > 0.22f && !karsa.Grid.IsBlocked(kv.Key)) { karsa.Grid.Block(kv.Key); upCells.Add(kv.Key); }
                    if (k == UpTowers) { var man = Avatar.Spawn(upsRoot, towerMen.Count == 0 ? "Casual_Male" : "Casual3_Female", 2 + towerMen.Count * 2, 1, 111, 111, "In the tower", -1, 1, 1); man.transform.SetPositionAndRotation(t.position + t.rotation * new Vector3(0, 6.22f, -0.1f), t.rotation); man.Play("idle", true, true); man.AutoLook = false; ArmyKit.Hat(man, ArmyKit.Helmet); Vests.Wear(man, 2, CamoHex); towerMen.Add(man); }
                }
            }
        }
        void UpsGone() { foreach (var b in upBoxes) FightMap.Sills.Remove(b); upBoxes.Clear(); if (karsa != null && karsa.Grid != null) foreach (var c in upCells) karsa.Grid.Block(c, false); upCells.Clear(); towerMen.Clear(); if (upsRoot != null) Destroy(upsRoot.gameObject); upsRoot = null; }

        /// The nearest board or building with something to do at it.
        void UpsNear(Vector3 me, ref float near, ref string spot, ref string says, ref string icon, ref System.Action act)
        {
            for (int k = 0; k < PostUps.Length; k++)
            {
                var u = PostUps[k]; bool has = HasUp(k); if (has && u.Button == null) continue; var at = has ? CT(u.At[0].x, u.At[0].z) : CT(u.Sign.x, u.Sign.y); float r = Flat(at - me).magnitude; if (r > (has ? k == UpGym ? 3.4f : 3 : 2.3f) || r > near) continue;
                near = r; int w = k; spot = "up" + k + has; says = has ? u.Name : "Build: " + u.Name; icon = has ? u.Button : "hammer"; act = () => { if (has) UpUse(w); else UpAsk(w); };
            }
        }

        void UpAsk(int k)
        {
            var u = PostUps[k]; Hud.OpenDial(u.Name, new List<RadialDial.Item> { new RadialDial.Item { Label = "Build it", Icon = "hammer", Tag = "$" + u.Cost.ToString("N0"), Enabled = CanBuy(Save, u.Cost), Sub = CanBuy(Save, u.Cost) ? u.Does : "You haven't got $" + u.Cost.ToString("N0"), Pick = () => { if (!contractBusy) StartCoroutine(UpBuild(k)); } }, new RadialDial.Item { Label = "Not now", Icon = "waving-hand", Pick = () => { } } }, new RadialDial.Options { Icon = u.Icon, Text = u.Says + "\n\n" + u.Does + "." });
        }
        IEnumerator UpBuild(int k)
        {
            contractBusy = tourBusy = true; var u = PostUps[k]; Spend(u.Cost, u.Name + " at Post Nine"); yield return Curtain(1, 0.5f); Save.baseUp |= 1 << k; UpsStand(); var me = You.transform.position; if (!karsa.Grid.Stand(me, 0.35f) || k == UpGym || k == UpHospital) { var at = CT(u.Sign.x, u.Sign.y); You.Place(CityStand(new Vector2(at.x - (k == UpGym ? 6.5f : k == UpHospital ? 0 : 4), at.z - (k == UpHospital ? 7 : 0)), 5), k == UpHospital ? 0 : 90); DeployCamera(k == UpHospital ? 0 : 90); Rig.ShoulderFrom(k == UpHospital ? 0 : 90); }
            Sfx("impactPlate_light_000", 0.5f); yield return new WaitForSeconds(0.5f); Sfx("impactPlate_light_000", 0.6f); yield return new WaitForSeconds(0.4f); yield return Curtain(0, 0.7f); contractBusy = tourBusy = false; tourSpot = "?"; foreach (var h in OnPayroll) Trusts(h, 2); Hud.Say(u.Name + "   " + u.Does, Hud.Gold, 4); Sfx("jingle_skill", 0.6f); if (!Shooting) Save.Write();
        }
        void UpUse(int k)
        {
            Sfx("ui_click_002", 0.5f);
            switch (k)
            {
                case UpGym: StartCoroutine(UpTrain()); break;
                case UpArmory: OpenGunBench(new List<int> { issuedGun }, issuedGun); break;
                case UpHospital: Save.hp = 100; Hud.Say("Patched up", Hud.Mint, 1.6f); StartCoroutine(TourPause(1.4f)); break;
                case UpBar: if (Save.roundDay == Save.tourDay) { Radio("Boone", "You already bought. Sit down. Somebody else can be nice today.", 3); StartCoroutine(TourPause(1.5f)); } else if (CanBuy(Save, 300)) { ARound(squad.Count > 2 ? squad[2].Body : null); StartCoroutine(TourPause(1.5f)); } break;
            }
        }
        IEnumerator UpTrain() { tourBusy = true; HandsOf(You.Look).Set(PocketPet.Gesture.Kind.Box); yield return new WaitForSeconds(3); HandsOf(You.Look).Set(PocketPet.Gesture.Kind.None); Save.needs[(int)Need.Energy] = Mathf.Max(5, Save.needs[(int)Need.Energy] - 6); Save.needs[(int)Need.Fun] = Mathf.Min(100, Save.needs[(int)Need.Fun] + 15); NpcLine(squad.Count > 1 ? squad[1].Body : null, new[] { "Elbows in. In. There.", "One more. You always have one more.", "The bag isn't Reece. Fine. The bag can be Reece." }[Random.Range(0, 3)], 2.6f); tourBusy = false; }
        /// What a morning does for a place that has them.
        void UpsMorning() { if (HasUp(UpHospital)) foreach (var h in Save.hands) if (h.back > Save.tourDay) h.back--; if (HasUp(UpBar)) foreach (var h in OnPayroll) Trusts(h, 1); }

        // ---------- The night they come ----------

        class BombTruck { public Transform T; public float V, Hp = 230; public bool Gone; }
        BombTruck bombTruck; int gateWave; float gateNext, gateShell; bool gateHeld, gateLost;
        bool NightDue => Save.tourTwo > 0 && (Save.baseHeld == 0 ? PassCount >= 3 : PassCount >= 1 && Random.value < 0.2f);

        IEnumerator NightAtTheGate()
        {
            TourLight(true, new Vector2(182, -12), new Vector2(164.6f, -30.4f), new Vector2(196, -28), new Vector2(180, 14)); var (door, yaw) = TourPlace("door"); TourClear(); SquadBack(); missionStage = AttackStage; mission = ContractMission; stageAt = karsaFightAt = Time.time; RadioFresh(); pulledUp = false; lakeNoGun = false; gunOut = true; mag = -1; magGun = -1; Save.hp = 100; Save.plates = PlatesMost; Save.armor = ArmorFull; gateWave = 0; gateNext = Time.time + 9; gateShell = Time.time + 1.5f; gateHeld = gateLost = false; bombTruck = null;
            You.Place(CityStand(new Vector2(door.x, door.z), 3), yaw); DeployCamera(yaw); Rig.ShoulderFrom(yaw); SquadRound(CT(168, -30)); AllIn(); squadGoal = CT(180, -20); bagsLeft = 0; yield return null; yield return null; yield return Curtain(0, 0.4f); contractBusy = false; SetObjective(CT(180, -16), "Get to the gate"); Radio("Imani", "Headlights off, engines on. A lot of them. They're coming HERE.", 3.4f);
            while (!gateHeld && !gateLost && OnContract && missionStage == AttackStage) yield return null; squadGoal = null;
        }

        /// So many through the streets to the gate, and in.
        IEnumerator GateWave(int n)
        {
            int put = 0; wavesComing++; for (int tries = 0; tries < 240 && put < n; tries++)
            {
                if (missionStage != AttackStage) break; if (tries % 8 == 7) yield return null; var at = CT(Random.Range(150f, 212f), Random.Range(16f, 58f)); if (!karsa.Grid.Stand(at, 0.4f) || SeenByYou(at) && Flat(at - You.transform.position).magnitude < 60) continue; var goal = CityStandAt(Random.Range(160f, 202f), Random.Range(-32f, -14f), 5); var cells = karsa.Grid.FindPath(HouseGrid.ToCell(at), HouseGrid.ToCell(goal)); yield return null; if (cells.Count < 12 || cells.Count > 150) continue;
                int end = Mathf.Max(3, cells.Count - Random.Range(0, 12)); var way = new List<Vector3> { at }; for (int i = 1; i < end; i++) if (i == end - 1 || cells[i + 1] - cells[i] != cells[i] - cells[i - 1]) way.Add(HouseGrid.ToWorld(cells[i])); int k = Mathf.Min(n - put, Random.Range(2, 4)); for (int i = 0; i < k; i++) { way[0] = CityStand(new Vector2(at.x, at.z) + Random.insideUnitCircle * 2.2f, 3); Ash(way.ToArray(), i == 0 && Random.value < 0.3f); } put += k; yield return new WaitForSeconds(Random.Range(0.4f, 2));
            }
            wavesComing = Mathf.Max(0, wavesComing - 1); karsaFightAt = Time.time;
        }

        void AttackTick(float dt, Vector3 me, int left)
        {
            jobButtonUp = false; WatcherTick(dt); TowerGuns(dt); BombTruckTick(dt, me); if (!Bandage(dt, me)) ShowScoreButton(null); KarsaStragglers(left); if (gateHeld || gateLost) return;
            if (Time.time > gateShell && gateWave < 2) { gateShell = Time.time + Random.Range(2.4f, 5) * (HasUp(UpTowers) ? 2 : 1); for (int i = 0; i < 20; i++) { var o = Random.insideUnitCircle.normalized * Random.Range(9f, 22f); var at = me + new Vector3(o.x, 0, o.y); if (at.z > karsa.O.z - 3 || !WalkableHere(at)) continue; StartCoroutine(TheirShell(at, 44)); break; } }
            if (Time.time > gateNext && gateWave < 4 && (gateWave == 0 || left <= 1 && wavesComing == 0))
            {
                gateWave++; gateNext = Time.time + (gateWave == 4 ? 9999 : 14); karsaFightAt = Time.time; StartCoroutine(GateWave(3 + gateWave)); if (gateWave == 2 || gateWave == 4 && Save.baseHeld > 0) StartCoroutine(TruckComes(5)); foreach (var a in squad) if (a.Active) a.Hp = 100;
                Side(new[] { "Dalton", "Boone", "Vance", "Dalton" }[gateWave - 1], new[] { "Gate! Everybody on the GATE!", "They're not stopping! Why aren't they stopping?", "I've got two on the ground back here! Keep them OUT of here!", "That's the last of them. That has to be the last. Hold!" }[gateWave - 1], 3); JobText("Hold the gate"); if (objBeacon != null) objBeacon.SetActive(false);
            }
            if (gateWave > 0) JobText(bombTruck != null && !bombTruck.Gone ? "SHOOT THE TRUCK" : left > 0 ? "Hold the gate   " + left + " left" : "Hold the gate"); if (gateWave == 4 && left == 0 && wavesComing == 0 && (bombTruck == null || bombTruck.Gone) && Time.time - karsaFightAt > 3) { gateHeld = true; HaltFight(); }
        }

        /// It comes down the long street with no lights on, and it isn't going to turn.
        IEnumerator TruckComes(float wait)
        {
            yield return new WaitForSeconds(wait); if (missionStage != AttackStage) yield break; var t = new GameObject("It isn't stopping").transform; t.SetParent(tourLoose, false); WarProps.Put("guntruck", t); for (int i = 0; i < 4; i++) { var w = WarProps.Put("truckwheel", t); w.localPosition = new Vector3(i % 2 == 0 ? 1.12f : -1.12f, 0.57f, i < 2 ? 1.9f : -1.85f); w.localRotation = Quaternion.Euler(0, i % 2 == 1 ? 180 : 0, 0); }
            t.SetPositionAndRotation(CT(180, 104), Quaternion.Euler(0, 180, 0)); bombTruck = new BombTruck { T = t, V = 5 }; foreach (int s in new[] { -1, 1 }) { var l = Shapes.Box(t, new Vector3(s * 0.8f, 1.05f, 2.75f), new Vector3(0.22f, 0.16f, 0.04f), Shapes.Glow(new Color(1, 0.93f, 0.7f)), "Light"); l.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; } Radio("Imani", "TRUCK! Down the middle! It's not slowing down! Shoot the TRUCK!", 3);
        }
        void BombTruckTick(float dt, Vector3 me)
        {
            var b = bombTruck; if (b == null || b.Gone || b.T == null) return; b.V = Mathf.MoveTowards(b.V, 10.5f, dt * 2); var p = b.T.position + Vector3.back * b.V * dt; float x = CT(180, 0).x; p.x = Mathf.Lerp(p.x, x + Mathf.Sin(Time.time * 1.4f) * 0.5f, dt * 2); b.T.position = p; foreach (Transform w in b.T) if (w.name == "truckwheel") w.Rotate(b.V * dt / 0.57f * Mathf.Rad2Deg * (w.localPosition.x < 0 ? -1 : 1), 0, 0, Space.Self);
            foreach (var a in squad) if (a.Active && Time.time > a.NextShot && Flat(a.Pos - p).magnitude < 55 && Clear(a.Pos, p) && Random.value < dt * 3) { var end = p + Vector3.up * Random.Range(0.6f, 2.1f); Shot(a.Pos + Vector3.up * 1.4f, end, Arms.Guns[GunKey("m4a1")], false); Spark(end, true); b.Hp -= 3; }
            if (b.Hp <= 0) { TruckGoes(b, false); return; } if (p.z < karsa.O.z - 5) TruckGoes(b, true);
        }
        void TruckGoes(BombTruck b, bool inside)
        {
            b.Gone = true; var p = b.T.position; Blow(p + Vector3.up * 0.5f, 13, 190, false, 3); WarLight.Flash(p + Vector3.up * 3, 70, 46, 0.4f); Flames.Burn(p + Vector3.up * 0.8f, 1.6f, 90, false, tourLoose); b.T.rotation *= Quaternion.Euler(-7, 14, 23); foreach (Transform w in b.T) if (w.name != "guntruck") w.gameObject.SetActive(false); PassBlock(p, 180, 2.4f, 5, 2);
            if (inside) { Radio("Dalton", "It's IN! They blew the gate! They're all coming in!", 3); StartCoroutine(GateWave(6)); } else Radio("Boone", "YES! Did you see that? DID YOU SEE THAT?", 2.6f);
        }
        void TruckShot(Vector3 from, Vector3 end) { var b = bombTruck; if (b == null || b.Gone || b.T == null) return; var way = (end - from).normalized; var q = b.T.position + Vector3.up * 1.2f; float t = Vector3.Dot(q - from, way); if (t < 0 || (from + way * t - q).magnitude > 1.7f) return; Spark(from + way * Mathf.Max(0, t - 1.2f), true); b.Hp -= Arms.Guns[issuedGun].Damage * 0.8f; }

        /// The two up there, if they're there.
        void TowerGuns(float dt)
        {
            for (int i = 0; i < towerMen.Count && i < 2; i++)
            {
                var m = towerMen[i]; if (m == null || Time.time < towerNext[i]) continue; Foe t = null; float best = 62; var from = m.transform.position + Vector3.up * 1.45f; foreach (var f in foes) if (f.Active && f.Team == 2) { float d = Flat(f.Pos - m.transform.position).magnitude; if (d < best && FightClear(from, f.Pos + Vector3.up * 1.2f)) { best = d; t = f; } } if (t == null) { towerNext[i] = Time.time + 0.5f; continue; }
                towerNext[i] = Time.time + (Random.value < 0.12f ? 1.6f : 0.11f); m.transform.rotation = Quaternion.LookRotation(Flat(t.Pos - m.transform.position)); var gun = Arms.Guns[GunKey("m60")]; bool hit = Random.value < 0.12f; var end = t.Pos + new Vector3(Random.Range(-1f, 1f), hit ? 1.1f : Random.Range(0.05f, 1.6f), Random.Range(-1f, 1f)); Shot(from + m.transform.forward * 0.8f, end, gun, false); if (hit) HitFoe(t, gun.Damage, t.Pos + Vector3.up * 1.1f); else Spark(end, false);
            }
        }

        string GateHeldSays()
        {
            Save.baseHeld++; int pay = 6000; Earn(pay, "Harrow Group, Post Nine"); string news = SquadAfterJob(true, 0); foreach (var h in OnPayroll) Trusts(h, 4); if (!Shooting) Save.Write(); return "The post held   +$" + pay.ToString("N0") + news.Replace("\n\n", "   ");
        }

        // ---------- Somebody in a clean coat ----------

        /// After a few jobs in the mountains there's a visitor by the helipad.
        bool CorvusWaits => Save.tourTwo > 0 && PassCount >= 5 && Save.corvusSaid == 0;
        void CorvusStands()
        {
            if (!CorvusWaits) return; var b = TourPerson("Ms. Hale", "Casual2_Female", 1, 5, 103, 1, CityStandAt(193.4f, -48.6f, 3), 300); atPost.Add(new PostBody { B = b, Who = -2, Icon = "briefcase", Says = () => "Ms. Hale, from Corvus", Do = CorvusTalks });
        }
        void CorvusTalks() => Hud.OpenDial("Corvus Holdings", new List<RadialDial.Item>
        {
            new RadialDial.Item { Label = "Take the envelope", Icon = "money-bag", Tag = "$15,000", Sub = "It's only a retainer. Dalton is watching from the hall", Pick = () => { Save.corvusSaid = 1; Earn(15000, "Corvus Holdings"); foreach (var h in OnPayroll) Trusts(h, -8); CorvusLeaves("We'll call. You won't like the number, so it won't show one."); } },
            new RadialDial.Item { Label = "Ask what they want", Icon = "thinking-face", Sub = "People who answer that question always tell you something", Pick = () => { Save.corvusSaid = 3; CorvusLeaves("A port. A refinery. A quiet road between them. We're nearly there. You've been very helpful, both sides of you."); } },
            new RadialDial.Item { Label = "Walk her to her helicopter", Icon = "waving-hand", Sub = "And carry her bag, so it goes too", Pick = () => { Save.corvusSaid = 2; foreach (var h in OnPayroll) Trusts(h, 6); CorvusLeaves("What a shame. Do keep the pen."); } },
        }, new RadialDial.Options { Icon = "briefcase", MustPick = true, Text = "Her shoes are clean. Nobody's shoes are clean here.\n\n\"Harrow gives you a tent,\" she says. \"We noticed you put up the rest yourself. We like people who put things up. We pay three times what they pay, and nobody at Corvus has ever been shot at twice.\"" });
        void CorvusLeaves(string line) { var p = atPost.Find(a => a.Who == -2); if (p != null) { if (p.B != null) { NpcLine(p.B, line, 4.6f); Destroy(p.B.gameObject, 6); tourFolk.Remove(p.B); } atPost.Remove(p); } if (!Shooting) Save.Write(); }
    }
}
