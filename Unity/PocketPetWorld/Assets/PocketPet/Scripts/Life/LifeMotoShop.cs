using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Iron Horse Cycles, inside: four bikes to walk up to, hear, ride and buy, a wall hung with the real parts, and
    /// the lift, where your own bike gets them bolted on. Every part shows on the bike as you swipe to it.
    public partial class Life
    {
        const int Showroom = 4;
        readonly Car[] motoShow = new Car[Showroom];
        GameObject motoWall; int motoWallAt; Avatar motoHost; bool motoSolid;

        void SetUpMotoShop()
        {
            var go = new GameObject("Bike lift"); go.transform.SetParent(Town.IronInside, false); go.transform.position = Town.IronLift; go.transform.rotation = Quaternion.Euler(0, Town.IronLiftYaw, 0);
            var box = go.AddComponent<BoxCollider>(); box.center = new Vector3(0, 0.45f, 0); box.size = new Vector3(1.1f, 1.2f, 2.5f);
            var t = go.AddComponent<Thing>();
            t.Id = "motolift"; t.Title = "Bike lift"; t.Stand = Town.IronLift + new Vector3(-1.9f, -Town.IronLift.y, 0.4f); t.Face = 100;
            t.Add(new Act { Name = "Work on my bike", Minutes = 0, Line = "Let's put something on it.", Blocked = s => s.motos.Count == 0 ? "Buy a motorcycle first" : null, OnDone = l => l.OpenMotoShop(Mathf.Max(0, Save.motos.IndexOf(motoOf))) });
            var desk = new GameObject("Iron Horse counter"); desk.transform.SetParent(Town.IronInside, false); desk.transform.position = Town.IronCounter;
            var db = desk.AddComponent<BoxCollider>(); db.center = new Vector3(0, 0.9f, -0.4f); db.size = new Vector3(4.4f, 1.9f, 1.7f);
            var d = desk.AddComponent<Thing>();
            d.Id = "motodesk"; d.Title = "Dale"; d.Stand = Town.IronCounter + new Vector3(0, 0, 1.3f); d.Face = 180;
            d.Add(new Act { Name = "See the bikes", Minutes = 0, Line = "What have you got?", OnDone = l => l.OpenMotoStand(0) });
            d.Add(new Act { Name = "Parts for my bike", Minutes = 0, Line = "I want to change some things.", Blocked = s => s.motos.Count == 0 ? "Buy a motorcycle first" : null, OnDone = l => l.OpenMotoShop(Mathf.Max(0, Save.motos.IndexOf(motoOf))) });
            // Bikes on plinths are solid.
            for (int i = 0; i < Showroom; i++) { var p = Town.IronSpot(i); var r = new Rect(p.x - 1.35f, p.z - 0.95f, 2.7f, 1.9f); Town.Solids.Add(r); }
        }

        void MotoShopTick()
        {
            if (Town == null || Town.IronRoot == null) return;
            if (!motoSolid) { motoSolid = true; for (int i = 0; i < Showroom; i++) { var p = Town.IronSpot(i); Car.Solids.Add(new Rect(p.x - 1.35f, p.z - 0.95f, 2.7f, 1.9f)); } }
            var at = InCar && MyCar != null ? MyCar.transform.position : You.transform.position; var H = Town.IronHall;
            float far = Abroad.Here != null || Inside ? 9999 : Mathf.Max(Mathf.Abs(at.x - H.center.x) - H.width / 2, Mathf.Abs(at.z - H.center.y) - H.height / 2);
            void See(Transform t, bool on) { if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on); }
            See(Town.IronRoot, far < 260); See(Town.IronInside, far < 70);
            if (far > 90) { if (motoShow[0] != null || motoHost != null || motoWall != null) ClearMotoShop(); return; }
            if (far < 55) StockMotoShop();
            foreach (var l in Town.IronLights) { bool on = far < 30; if (l.enabled != on) l.enabled = on; }
            float inside = Mathf.Clamp01(1 - far / 6);
            if (inside > 0.01f)
            {
                RenderSettings.ambientSkyColor = Color.Lerp(RenderSettings.ambientSkyColor, Shapes.Hex("#B9A48C"), inside * 0.6f);
                RenderSettings.ambientEquatorColor = Color.Lerp(RenderSettings.ambientEquatorColor, Shapes.Hex("#9C8872"), inside * 0.6f);
                RenderSettings.ambientGroundColor = Color.Lerp(RenderSettings.ambientGroundColor, Shapes.Hex("#6A5A4A"), inside * 0.6f);
            }
            var cam = Rig.Cam.transform.position;
            See(Town.IronRoof, cam.y < Town.IronTop - 0.1f || !H.Contains(new Vector2(Rig.Focus.x, Rig.Focus.z)));
            if (standNow >= 0 && motoShow[standNow] != null) { if (Rig.Dragged) standHeld = true; if (!standHeld) Rig.Yaw += Time.unscaledDeltaTime * 9; motoShow[standNow].ShowroomSound(Time.deltaTime); }
            if (shopMoto != null) shopMoto.ShowroomSound(Time.deltaTime);
        }

        /// One thing a frame: Dale, then a bike, then the wall, part by part.
        void StockMotoShop()
        {
            if (Time.frameCount % 3 != 0) return;
            if (motoHost == null)
            {
                motoHost = Avatar.Spawn(Town.IronInside, "Casual_Bald", 1, 0, 9, 9, "Dale");
                motoHost.transform.SetPositionAndRotation(Town.IronCounter + new Vector3(-0.5f, 0, -0.95f), Quaternion.identity); motoHost.Play("idle", false, true);
                return;
            }
            for (int i = 0; i < Showroom; i++)
            {
                if (motoShow[i] != null) continue;
                int n = i; var o = new OwnedMoto { model = i }; var spec = Motorcycles.Spec(o);
                var c = motoShow[i] = Car.Spawn(Town.IronInside, spec, Town.IronSpot(i), Town.IronSpotYaw);
                c.Running = false; c.enabled = false; Car.All.Remove(c);
                var t = c.gameObject.AddComponent<Thing>();
                t.Id = "motoshow" + i; t.Title = spec.Full; t.Stand = Town.IronSpot(i) + new Vector3(2.3f, -Town.IronSpot(i).y, 0.7f); t.Face = 250;
                t.Add(new Act { Name = "Look it over", Minutes = 0, Line = "Now that's a motorcycle.", OnDone = l => l.OpenMotoStand(n) });
                t.Add(new Act { Name = "Take it for a ride", Minutes = 0, Line = "Mind if I take it out?", OnDone = l => l.TryMoto(n) });
                return;
            }
            if (motoWall == null) { motoWall = new GameObject("Parts wall"); motoWall.transform.SetParent(Town.IronInside, false); motoWallAt = 0; }
            if (motoWallAt >= Hung.Length) return;
            var h = Hung[motoWallAt++];
            var part = DirtBike.Loose(motoWall.transform, h.model, h.slot, h.option);
            if (part != null) part.transform.SetPositionAndRotation(new Vector3(Town.IronDoorX + h.x, h.y, Town.IronHall.yMin + 0.62f), Quaternion.Euler(0, h.yaw, 0));
        }

        /// What hangs on the back wall: exhausts and tanks side on, bars and wheels face out.
        static readonly (int model, Motorcycles.Slot slot, int option, float x, float y, float yaw)[] Hung =
        {
            (0, Motorcycles.Slot.Wheels, 1, -5.9f, 3.45f, 90), (0, Motorcycles.Slot.Wheels, 2, -5.1f, 3.45f, 90), (1, Motorcycles.Slot.Wheels, 1, -4.25f, 3.45f, 90), (2, Motorcycles.Slot.Wheels, 1, -3.4f, 3.45f, 90),
            (2, Motorcycles.Slot.Wheels, 3, 3.4f, 3.45f, 90), (3, Motorcycles.Slot.Wheels, 1, 4.25f, 3.45f, 90), (3, Motorcycles.Slot.Wheels, 3, 5.05f, 3.45f, 90), (1, Motorcycles.Slot.Wheels, 3, 5.85f, 3.45f, 90),
            (1, Motorcycles.Slot.Bars, 2, -2.1f, 3.5f, 0), (2, Motorcycles.Slot.Bars, 0, -0.75f, 3.5f, 0), (3, Motorcycles.Slot.Bars, 1, 0.65f, 3.6f, 0), (0, Motorcycles.Slot.Bars, 1, 2.1f, 3.6f, 0),
            (0, Motorcycles.Slot.Exhaust, 3, -5.4f, 2.45f, 90), (1, Motorcycles.Slot.Exhaust, 2, -3.6f, 2.45f, 90), (2, Motorcycles.Slot.Exhaust, 0, -1.5f, 2.45f, 90), (1, Motorcycles.Slot.Exhaust, 3, 0.9f, 2.45f, 90), (3, Motorcycles.Slot.Exhaust, 1, 3.0f, 2.45f, 90), (2, Motorcycles.Slot.Exhaust, 2, 4.8f, 2.45f, 90),
            (1, Motorcycles.Slot.Seat, 1, -5.7f, 1.6f, 90), (2, Motorcycles.Slot.Seat, 2, -4.4f, 1.7f, 90), (0, Motorcycles.Slot.Turbo, 1, -3.0f, 1.65f, 90), (1, Motorcycles.Slot.Intake, 1, 3.0f, 1.65f, 90), (2, Motorcycles.Slot.Intake, 2, 3.7f, 1.65f, 90), (0, Motorcycles.Slot.Nitro, 1, 4.5f, 1.65f, 90), (0, Motorcycles.Slot.Brakes, 1, 5.4f, 1.65f, 90),
        };

        void ClearMotoShop()
        {
            for (int i = 0; i < Showroom; i++) if (motoShow[i] != null) { Destroy(motoShow[i].gameObject); motoShow[i] = null; }
            if (motoHost != null) Destroy(motoHost.gameObject); motoHost = null;
            if (motoWall != null) Destroy(motoWall); motoWall = null;
        }

        /// What the action button offers when you ride in.
        bool MotoShopAction(out string text, out Action act)
        {
            text = null; act = null;
            if (!OnMoto || Mathf.Abs(moto.Speed) > 0.6f) return false;
            var p = moto.transform.position; if (!Town.IronArea.Contains(new Vector2(p.x, p.z))) return false;
            if (motoLoan) { int m = motoOf.model; text = "Buy the " + moto.Spec.Name + "  ·  " + Cash(moto.Spec.Price); act = () => { ExitCar(); if (!InCar) BuyMoto(m, null); }; return true; }
            if (motoOf == null) return false;      // they don't sell parts for the dirt bike
            int at = Save.motos.IndexOf(motoOf); if (at < 0) return false;
            text = "Work on your " + moto.Spec.Name; act = () => { ExitCar(); if (!InCar) { You.ResetAll(); OpenMotoShop(at); } };
            return true;
        }

        void TryMoto(int model)
        {
            if (InCar || riding) return;
            Hud.CloseModal(); You.ResetAll();
            DropMoto();
            BringMoto(new OwnedMoto { model = model }, Town.IronOut, 0, true);
            RideMoto();
            Toast("Take it as far as you like. Get off and Iron Horse picks it up.");
        }

        void BuyMoto(int model, string paint)
        {
            var b = Motorcycles.All[model];
            if (!CanBuy(Save, b.Price)) { Toast("You need " + Cash(b.Price) + " for the " + b.Name + ".", true); return; }
            PayBusiness(b.Price, b.Full);
            var o = new OwnedMoto { model = model, paint = paint ?? "" }; Save.motos.Add(o);
            Hud.CloseModal(); if (!riding) { DropMoto(); BringMoto(o, Town.IronOut, 0, false); }
            Sfx("jingle_money", 0.6f); Burst(Town.IronOut + Vector3.up, Hud.Gold);
            Hud.Say("Your " + b.Full + " is out front.", Hud.Gold, 3.5f);
        }

        // ---------- Up close to a bike on its plinth ----------

        int standNow = -1; bool standHeld; string standPaint; Text standName, standPrice, standLine; RectTransform standBars, standDots;

        void OpenMotoStand(int i)
        {
            if (InCar) return;
            var root = Hud.OpenOverlay("Bike"); root.gameObject.AddComponent<UiGone>().Gone = MotoStandGone; Hud.SetGameUi(true); Sfx("ui_maximize_003", 0.45f);
            var head = Hud.Card("Head", root, Hud.Glass); Ui.Place(head.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -150), new Vector2(600, 340));
            Text L(float y, int size, Color c) { var l = Ui.Label("Line", head.transform, "", size, c, true, TextAnchor.UpperLeft); Ui.Place(l.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(26, y), new Vector2(550, size * 1.4f)); return l; }
            standName = L(-20, 36, Color.white); standPrice = L(-70, 30, Hud.Gold); standLine = L(-114, 20, Hud.Muted);
            standBars = Ui.Rect("Bars", head.transform); Ui.Place(standBars, new Vector2(0, 1), new Vector2(0, 1), new Vector2(26, -166), new Vector2(550, 150));
            Hud.RoundButton(root, "close", Hud.Glass, Color.white, 84, () => Hud.CloseModal(), out var close); Ui.Place(close.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-40, -36), new Vector2(84, 84));
            standDots = Ui.Rect("Paints", root); Ui.Place(standDots, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 196), new Vector2(1000, 70));
            void Do(float x, string icon, string label, Color bg, Action act, float size = 120)
            {
                var b = Ui.Panel(label, root, bg, true); Ui.Shadow(b, 0.35f, 5); Ui.Place(b.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(x, 58), new Vector2(size, size));
                b.gameObject.AddComponent<Button>().onClick.AddListener(() => { Sfx("ui_click_002", 0.5f); act(); }); Hud.Art(b.transform, ActIcons.Art(icon), Vector2.zero, size * 0.62f); Hud.AddCaption(b.transform, label);
            }
            Do(-420, "left-arrow", "Last one", Hud.Glass, () => ShowMoto(standNow - 1), 100);
            Do(-210, "megaphone", "Rev it", Hud.Glass, () => { if (motoShow[standNow] != null) motoShow[standNow].RevUp(); });
            Do(0, "key", "Take it out", new Color(Hud.Mint.r, Hud.Mint.g, Hud.Mint.b, 0.75f), () => TryMoto(standNow));
            Do(210, "handshake", "Buy it", new Color(Hud.Gold.r, Hud.Gold.g, Hud.Gold.b, 0.75f), () => BuyMoto(standNow, standPaint));
            Do(420, "right-arrow", "Next one", Hud.Glass, () => ShowMoto(standNow + 1), 100);
            standNow = -1; ShowMoto(i);
        }

        void ShowMoto(int i)
        {
            i = (i + Showroom) % Showroom; RestMoto(); standNow = i; standPaint = null; standHeld = false;
            while (motoShow[i] == null && Town.IronInside.gameObject.activeInHierarchy) { int before = Time.frameCount; StockNow(i); if (motoShow[i] != null) break; }
            var b = Motorcycles.All[i]; var spec = Motorcycles.Spec(new OwnedMoto { model = i });
            standName.text = b.Full; standPrice.text = Cash(b.Price) + "   ·   0-60 in " + Sixty(spec); standLine.text = b.Line;
            foreach (Transform t in standBars) Destroy(t.gameObject);
            MiniBar(standBars, 0, 0, 260, "Top speed  ·  " + Mathf.RoundToInt(spec.TopSpeed * 2.237f) + " mph", Mathf.InverseLerp(20, 50, spec.TopSpeed)); MiniBar(standBars, 290, 0, 260, "Acceleration", Mathf.InverseLerp(6, 20, spec.Accel));
            MiniBar(standBars, 0, 66, 260, "Leans to  ·  " + Mathf.RoundToInt(b.Shape.MaxLean) + "°", Mathf.InverseLerp(15, 60, b.Shape.MaxLean)); MiniBar(standBars, 290, 66, 260, "Grip in corners", Mathf.InverseLerp(0.7f, 1.45f, spec.Grip));
            StandDots();
            var p = Town.IronSpot(i); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.PanOnDrag = false;
            Rig.Focus = p + new Vector3(0, 0.25f, 0); Rig.Yaw = Town.IronSpotYaw + 215; Rig.Pitch = 12; Rig.Distance = 4.3f; Rig.Snap();
            if (motoShow[i] != null) motoShow[i].SetLights(true); Sfx("ui_click_002", 0.4f);
        }

        void StockNow(int i)
        {
            var spec = Motorcycles.Spec(new OwnedMoto { model = i });
            var c = motoShow[i] = Car.Spawn(Town.IronInside, spec, Town.IronSpot(i), Town.IronSpotYaw); c.Running = false; c.enabled = false; Car.All.Remove(c);
        }

        void StandDots()
        {
            foreach (Transform t in standDots) Destroy(t.gameObject);
            var hexes = new List<string> { Motorcycles.All[standNow].Paint }; for (int i = 1; i < 12; i++) if (Motorcycles.CodePaints[i] != hexes[0]) hexes.Add(Motorcycles.CodePaints[i]);
            for (int i = 0; i < hexes.Count; i++)
            {
                string hex = hexes[i]; bool factory = i == 0, on = factory ? standPaint == null : standPaint == hex;
                var ring = Ui.Panel("Ring", standDots, on ? Color.white : new Color(0, 0, 0, 0.45f), true); Ui.Place(ring.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2((i - (hexes.Count - 1) / 2f) * 84, 0), Vector2.one * 68);
                var dot = Ui.Panel("Dot", ring.transform, Shapes.Hex(hex), true); dot.raycastTarget = false; Ui.Place(dot.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * 56);
                ring.gameObject.AddComponent<Button>().onClick.AddListener(() => { standPaint = factory ? null : hex; if (motoShow[standNow] != null) BlenderCar.SetPaint(motoShow[standNow].Body.gameObject, Shapes.Hex(hex)); Sfx("ui_click_002", 0.45f); StandDots(); });
            }
        }

        void RestMoto()
        {
            if (standNow < 0 || motoShow[standNow] == null) return;
            var c = motoShow[standNow]; c.SetLights(false); c.QuietDown(); if (standPaint != null) BlenderCar.SetPaint(c.Body.gameObject, Shapes.Hex(c.Spec.Paint));
        }

        void MotoStandGone()
        {
            if (this == null || Rig == null) return;
            RestMoto(); standNow = -1; standPaint = null; Hud.SetGameUi(false);
            if (InCar) return;
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Pitch = 46; Rig.Distance = 13; Rig.Snap();
        }

        // ---------- The lift: parts for your own bike ----------

        class MotoSlot { public string Name; public int Part; public Vector3 Look; public float Turn, Up, Far; }
        // Part: a Motorcycles.Slot, or -1 paint, -2 underglow. Look: where on the bike; Turn: from which side (0 = from behind, 90 = from its left).
        static readonly MotoSlot[] MotoSlots =
        {
            new MotoSlot { Name = "Paint", Part = -1, Look = new Vector3(0, 0.6f, 0), Turn = 225, Up = 12, Far = 3.6f }, new MotoSlot { Name = "Underglow", Part = -2, Look = new Vector3(0, 0.4f, 0), Turn = 250, Up = 5, Far = 3.4f },
            new MotoSlot { Name = "Exhaust", Part = 0, Look = new Vector3(0.15f, 0.5f, -0.4f), Turn = 300, Up = 8, Far = 2.8f }, new MotoSlot { Name = "Bars", Part = 1, Look = new Vector3(0, 1.0f, 0.3f), Turn = 205, Up = 16, Far = 2.5f },
            new MotoSlot { Name = "Wheels", Part = 2, Look = new Vector3(0, 0.4f, 0.4f), Turn = 245, Up = 6, Far = 3.1f }, new MotoSlot { Name = "Brakes", Part = 3, Look = new Vector3(0, 0.35f, 0.7f), Turn = 70, Up = 5, Far = 1.9f },
            new MotoSlot { Name = "Intake", Part = 4, Look = new Vector3(0.1f, 0.6f, 0.1f), Turn = 250, Up = 10, Far = 2.2f }, new MotoSlot { Name = "Body", Part = 5, Look = new Vector3(0, 0.7f, 0), Turn = 220, Up = 10, Far = 3.3f },
            new MotoSlot { Name = "Seat", Part = 6, Look = new Vector3(0, 0.8f, -0.45f), Turn = 310, Up = 22, Far = 2.5f }, new MotoSlot { Name = "Turbo", Part = 7, Look = new Vector3(0, 0.45f, 0.15f), Turn = 110, Up = 8, Far = 2.2f },
            new MotoSlot { Name = "Nitrous", Part = 8, Look = new Vector3(0, 0.5f, -0.1f), Turn = 265, Up = 8, Far = 2.4f }, new MotoSlot { Name = "Suspension", Part = 9, Look = new Vector3(0, 0.45f, -0.3f), Turn = 280, Up = 6, Far = 2.6f }, new MotoSlot { Name = "Sidecar", Part = 10, Look = new Vector3(0.3f, 0.5f, 0), Turn = 235, Up = 16, Far = 4.4f },
        };

        Car shopMoto; int shopMotoAt; OwnedMoto motoKept; List<MotoSlot> motoRow; int motoSlotAt; PartCarousel motoCards; RectTransform motoChips; Text motoStats, motoTitle; bool motoChanged;

        void OpenMotoShop(int at)
        {
            if (InCar || Save.motos.Count == 0) return;
            shopMotoAt = Mathf.Clamp(at, 0, Save.motos.Count - 1);
            var root = Hud.OpenOverlay("Bike lift"); root.gameObject.AddComponent<UiGone>().Gone = MotoShopGone; Hud.SetGameUi(true); Sfx("ui_maximize_003", 0.45f); motoChanged = false;
            if (moto != null) moto.gameObject.SetActive(false);
            var spin = Ui.Panel("Spin", root, new Color(0, 0, 0, 0), true); Ui.Stretch(spin.rectTransform); spin.raycastTarget = true; spin.transform.SetAsFirstSibling();
            spin.gameObject.AddComponent<ShopSpin>().Drag = d => { if (Rig == null) return; Rig.Yaw += d.x * 0.25f; Rig.Pitch = Mathf.Clamp(Rig.Pitch - d.y * 0.15f, 2, 70); };
            var head = Hud.Card("Head", root, Hud.Glass); Ui.Place(head.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -150), new Vector2(600, 100));
            motoTitle = Ui.Label("Bike", head.transform, "", 30, Color.white, true, TextAnchor.UpperLeft); Ui.Place(motoTitle.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -14), new Vector2(560, 40));
            motoStats = Ui.Label("Stats", head.transform, "", 20, Hud.Gold, true, TextAnchor.UpperLeft); Ui.Place(motoStats.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -58), new Vector2(560, 30));
            Hud.RoundButton(root, "close", Hud.Glass, Color.white, 84, () => Hud.CloseModal(), out var close); Ui.Place(close.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-40, -36), new Vector2(84, 84));
            if (Save.motos.Count > 1) { Hud.RoundButton(root, "swap", Hud.Glass, Color.white, 84, () => { MotoOnLift((shopMotoAt + 1) % Save.motos.Count); }, out var next); Ui.Place(next.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(656, -158), new Vector2(84, 84)); Hud.AddCaption(next.transform, "Next bike"); }
            motoChips = Ui.Rect("Parts", root); Ui.Place(motoChips, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -292), new Vector2(1500, 96));
            motoCards = PartCarousel.Open(root, "", new List<PartCarousel.Card>(), 0, MotoFocus, MotoButton, MotoPress);
            MotoOnLift(shopMotoAt);
        }

        MotoSlot MSlot => motoRow[Mathf.Clamp(motoSlotAt, 0, motoRow.Count - 1)];

        void MotoOnLift(int at)
        {
            shopMotoAt = at; motoKept = Save.motos[at].Copy(); motoTitle.text = Motorcycles.All[motoKept.model].Full;
            motoRow = new List<MotoSlot>(); foreach (var s in MotoSlots) if (s.Part < 0 || Motorcycles.All[motoKept.model].Parts[s.Part] != null) motoRow.Add(s);
            foreach (Transform c in motoChips) Destroy(c.gameObject);
            const float w = 96, gap = 8; float x0 = -(motoRow.Count * (w + gap) - gap) / 2 + w / 2;
            for (int i = 0; i < motoRow.Count; i++)
            {
                int ii = i; var s = motoRow[i]; var chip = Ui.Panel("Chip", motoChips, Hud.Glass, false, 1.6f); Ui.Place(chip.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(x0 + i * (w + gap), 0), new Vector2(w, 96));
                chip.gameObject.AddComponent<Button>().onClick.AddListener(() => { Sfx("ui_click_002", 0.45f); MotoPick(ii); });
                if (s.Part < 0)
                {
                    var art = new GameObject("Art", typeof(RectTransform)).AddComponent<Image>(); art.transform.SetParent(chip.transform, false); art.sprite = PartArt.Get(s.Part == -1 ? "paint" : "underglow"); art.preserveAspect = true; art.raycastTarget = false;
                    Ui.Place(art.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -2), new Vector2(62, 62));
                }
                else
                {
                    int n = Motorcycles.All[motoKept.model].Parts[s.Part].Length > 2 ? 1 : 1, model = motoKept.model; var slot = (Motorcycles.Slot)s.Part;
                    Photo.Into(chip.transform, new Vector2(0.5f, 1), new Vector2(0, -4), new Vector2(84, 60), "mp" + model + slot + n, new Color(0.13f, 0.15f, 0.2f), r => DirtBike.Loose(r, model, slot, n) ?? MotoPhotoOf(r, new OwnedMoto { model = model }), PhotoTurn(slot), 8);
                }
                var l = Ui.Label("Name", chip.transform, s.Name, 13, Color.white, true, TextAnchor.LowerCenter); Ui.Place(l.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 4), new Vector2(w - 4, 30));
            }
            motoShown = null; MotoShow(motoKept); MotoPick(0);
        }

        static float PhotoTurn(Motorcycles.Slot s) => s == Motorcycles.Slot.Bars || s == Motorcycles.Slot.Body ? 205 : s == Motorcycles.Slot.Turbo ? 100 : s == Motorcycles.Slot.Sidecar ? 235 : 275;

        string motoShown;
        /// The bike on the lift wearing this.
        void MotoShow(OwnedMoto o)
        {
            string key = MotoKey(o); if (key == motoShown && shopMoto != null) return;
            motoShown = key; if (shopMoto != null) Destroy(shopMoto.gameObject);
            shopMoto = Car.Spawn(Town.IronRoot, Motorcycles.Spec(o), Town.IronLift, Town.IronLiftYaw); shopMoto.SetUpSound(); shopMoto.Running = false; shopMoto.enabled = false; Car.All.Remove(shopMoto);
            var s = Motorcycles.Spec(o); motoStats.text = "0-60 in " + Sixty(s) + "   ·   top " + Mathf.RoundToInt(s.TopSpeed * 2.237f) + " mph   ·   grip " + s.Grip.ToString("0.00");
        }

        void MotoPick(int s)
        {
            motoSlotAt = s; int i = 0; foreach (Transform c in motoChips) { if (c == null) continue; var img = c.GetComponent<Image>(); if (img != null && c.name == "Chip") { int on = motoChips.childCount - motoRow.Count + s; img.color = i == on ? new Color(Hud.Mint.r, Hud.Mint.g, Hud.Mint.b, 0.55f) : Hud.Glass; } i++; }
            MotoShow(motoKept); shopMoto.SetLights(MSlot.Part == -2);
            var t = shopMoto.transform; float far = MSlot.Far;
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.PanOnDrag = false; Rig.Focus = t.TransformPoint(MSlot.Look) - Vector3.up * (0.085f * far); Rig.Yaw = t.eulerAngles.y + MSlot.Turn; Rig.Pitch = MSlot.Up + 4; Rig.Distance = far * 1.25f;
            motoCards.Show(MotoCardList(), MotoCur(), MSlot.Name);
        }

        static int MotoOf(OwnedMoto o, MotoSlot s) => s.Part >= 0 ? Motorcycles.Has(o, (Motorcycles.Slot)s.Part) : s.Part == -1 ? Array.FindIndex(Motorcycles.CodePaints, 1, x => x == o.paint) is int k && k > 0 ? k : 0 : Array.FindIndex(Glows, x => x.hex == o.glow) + 1;
        int MotoCur() => MotoOf(motoKept, MSlot);
        static OwnedMoto MotoWith(OwnedMoto o, MotoSlot s, int i) { o = o.Copy(); if (s.Part >= 0) o.fit[s.Part] = i; else if (s.Part == -1) o.paint = Motorcycles.CodePaints[i]; else o.glow = i == 0 ? "" : Glows[i - 1].hex; return o; }
        int MotoCost(int i) => i == 0 ? 0 : Shop(MSlot.Part >= 0 ? Motorcycles.All[motoKept.model].Parts[MSlot.Part][i].Price : MSlot.Part == -1 ? 500 : 350);
        static readonly string[] MotoPaintNames = { "Factory", "Race red", "Burnt orange", "Taxi yellow", "Lime", "Cobalt blue", "Midnight purple", "White", "Silver", "Black", "Hot pink", "Seafoam", "Desert tan", "Oxblood", "Sky blue", "Acid green" };

        List<PartCarousel.Card> MotoCardList()
        {
            var l = new List<PartCarousel.Card>(); int cur = MotoCur(), model = motoKept.model; var s = MSlot;
            if (s.Part == -1) for (int i = 0; i < MotoPaintNames.Length; i++) l.Add(Card(MotoPaintNames[i], i == 0 ? "As it came" : "Gloss, tank to tail", null, Shapes.Hex(i == 0 ? Motorcycles.All[model].Paint : Motorcycles.CodePaints[i]), i == cur, i == 0 ? "Free" : Cash(MotoCost(i))));
            else if (s.Part == -2) { l.Add(Card("None", "Stock", null, null, cur == 0, "Free")); for (int i = 0; i < Glows.Length; i++) l.Add(Card(Glows[i].name, "LED underglow", null, Shapes.Hex(Glows[i].hex), i + 1 == cur, Cash(MotoCost(i + 1)))); }
            else
            {
                var row = Motorcycles.All[model].Parts[s.Part]; var slot = (Motorcycles.Slot)s.Part; string paint = motoKept.paint;
                for (int i = 0; i < row.Length; i++)
                {
                    int n = i; var p = row[i]; string gain = p.Hp > 0 ? "  ·  +" + Mathf.RoundToInt(p.Hp * 100) + "% power" : p.Grip > 0 ? "  ·  +" + Mathf.RoundToInt(p.Grip * 100) + "% grip" : "";
                    var c = Card(p.Name, p.Sub + gain, null, null, i == cur, i == 0 ? "Free" : Cash(MotoCost(i)));
                    c.Shot = "mp" + model + slot + n + (slot == Motorcycles.Slot.Body || slot == Motorcycles.Slot.Seat || slot == Motorcycles.Slot.Sidecar ? paint : ""); c.Turn = PhotoTurn(slot);
                    c.Model = r => DirtBike.Loose(r, model, slot, n, paint) ?? MotoPhotoOf(r, new OwnedMoto { model = model, paint = paint });
                    l.Add(c);
                }
            }
            return l;
        }

        void MotoFocus(int i) { if (shopMoto == null || motoKept == null) return; MotoShow(MotoWith(motoKept, MSlot, i)); if (MSlot.Part == -2) shopMoto.SetLights(true); if (MSlot.Part == 0 || MSlot.Part == 4 || MSlot.Part == 7) shopMoto.RevUp(2.4f); }

        (string, Color, bool) MotoButton(int i) => motoKept == null ? ("", Hud.Mint, false) : SwapBtn(i, MotoCur(), MotoCost(i), MSlot.Part < 0 ? 0 : MotoCost(MotoCur()));

        void MotoPress(int i)
        {
            SwapPay(MotoCost(i), MSlot.Part < 0 ? 0 : MotoCost(MotoCur()), MSlot.Name);
            motoKept = MotoWith(motoKept, MSlot, i); var o = Save.motos[shopMotoAt]; o.paint = motoKept.paint; o.glow = motoKept.glow; o.fit = (int[])motoKept.fit.Clone(); motoChanged = true;
            Sfx(MSlot.Part < 0 ? "ui_open_002" : "shop_wrench", 0.55f); Burst(shopMoto.transform.position + Vector3.up * 0.9f, Hud.Gold); MotoShow(motoKept); motoCards.Show(MotoCardList(), i, MSlot.Name);
        }

        void MotoShopGone()
        {
            if (this == null || Rig == null) return;
            if (shopMoto != null) Destroy(shopMoto.gameObject); shopMoto = null; motoCards = null; Hud.SetGameUi(false);
            var o = Save.motos[shopMotoAt];
            if (motoChanged || moto == null || motoOf != o) { DropMoto(); if (moto == null) BringMoto(o, Town.IronOut, 0, false); Toast("Your " + moto.Spec.Name + " is out front."); }
            else moto.gameObject.SetActive(true);
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Pitch = 46; Rig.Distance = 13; Rig.Snap();
        }
    }
}
