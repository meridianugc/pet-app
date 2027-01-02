using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Grenades, Molotovs and flashbangs, and what an explosion does to everybody and everything near it.
    public partial class Life
    {
        const int FragPrice = 180, MolotovPrice = 90, ThrowMost = 6;
        readonly List<(Flames.Blaze fire, bool mine)> blazes = new List<(Flames.Blaze, bool)>();
        readonly List<Foe> blown = new List<Foe>();
        float burnClock, blindUntil = -9, throwReady; Image whiteout; AudioSource ringing;
        Thrown.Kind tossing; bool tossGone = true; float tossFrom = -9;

        // ---------- Yours ----------

        void PressToss(Thrown.Kind kind)
        {
            if (HandsBusy || Swinging || dying || !tossGone || Time.time < throwReady || rollLeft > 0 || vaultAt >= 0 || Save.throwables[(int)kind] <= 0) return;
            Save.throwables[(int)kind]--; throwReady = Time.time + 1.1f; throwFrom = tossFrom = lastShotAt = Time.time; tossing = kind; tossGone = false; aimHeld = aimOn = false;
            if (kind == Thrown.Kind.Frag) PlayClip(Arms.Sound("empty"), 0.6f); else Sfx("knife_swing_c", 0.25f);
        }

        void TossTick()
        {
            if (tossGone || Time.time < tossFrom + 0.36f) return;
            tossGone = true; var to = aimPoint; var me = You.transform.position; var flat = Flat(to - me);
            if (flat.magnitude > 26 || aimPoint == Vector3.zero) { to = me + (flat.sqrMagnitude > 1 ? flat.normalized : You.transform.forward) * 26; to.y = me.y; }
            ThrowFrom(You.Look, tossing, to, null);
        }

        /// Out of somebody's left hand, to land about there. By: whoever threw it, null for you.
        void ThrowFrom(Avatar who, Thrown.Kind kind, Vector3 to, Foe by)
        {
            if (by != null) who.React("throw", 0.8f, 1.5f);
            var from = LeftHand(who).position; if (from.y < who.transform.position.y + 0.8f) from = who.transform.position + Vector3.up * 1.6f + who.transform.forward * 0.4f;
            float ground = FightMap.On ? FightMap.GroundAt(to) : who.transform.position.y; to.y = Mathf.Max(ground, to.y);
            Thrown.Throw(kind, from, to, ground, (at, n) => Lands(kind, at, by));
        }

        void Lands(Thrown.Kind kind, Vector3 at, Foe by)
        {
            float ground = FightMap.On ? FightMap.GroundAt(at) : You.transform.position.y;
            if (kind == Thrown.Kind.Flash) { FlashAt(at); return; }
            if (kind == Thrown.Kind.Frag) { Blow(at, 8.5f, 150, by == null, 1); return; }
            Sfx("glass_break", 0.8f * Mathf.Clamp01(1.05f - Flat(at - MePos).magnitude / 45)); at.y = ground;
            var fire = Flames.Burn(at, 2.3f, 13); blazes.Add((fire, by == null)); burnClock = 0;
            if (by == null) Loud(at);
        }

        /// Everybody hears it, and whoever is out there runs.
        void Loud(Vector3 at)
        {
            if (!Complying) firedAt = Time.time; Alarm(at); LoudShot(at, true);
            if (You.InTown(at) && !Deployed) ShotsFired();
        }

        // ---------- Explosions ----------

        /// The camera takes the hit too, on foot or in a car.
        void Jar(float v) { if (InCar) Rig.Knock(v); else Rig.KickBy(v * 0.16f, Random.Range(-0.12f, 0.12f) * v); }

        void Blow(Vector3 at, float reach, float dmg, bool mine, float size)
        {
            float ground = FightMap.On ? FightMap.GroundAt(at) : 0; at.y = Mathf.Max(at.y, ground + 0.15f);
            Flames.Blast(at, size, ground); float near = Flat(at - MePos).magnitude;
            Sfx("blast", Mathf.Clamp01(1.15f - near / 130)); if (size > 1.2f) Sfx("blast_b", Mathf.Clamp01(1.1f - near / 130));
            Deafen(near, size); if (near < 60) { Jar(Mathf.Lerp(16, 2, near / 60) * size); Haptics.Hit(Mathf.Clamp01(1.2f - near / 40)); }
            Bullets.Burst(at, Vector3.up, Vector3.down, Bullets.Kind.Stone, 3);
            if (mine) Loud(at);
            // How much of it gets to somebody there: less with distance, and most of it stops at a wall.
            float Gets(Vector3 p) { float d = (p - at).magnitude; if (d > reach) return 0; float k = 1 - d / reach; k = Mathf.Min(1, k * 1.35f); return FightMap.On && !FightMap.Clear(at + Vector3.up * 0.5f, p) ? k * 0.22f : k; }
            void From(float k) { lastShotFrom = at - Vector3.up * 0.8f; lastShotPower = Mathf.Lerp(1.2f, 3.4f, k); hitSide = Random.Range(0, 2); }
            blown.Clear(); blown.AddRange(foes);
            foreach (var f in blown)
            {
                if (!f.Alive || f.Held_ || !foes.Contains(f)) continue;
                var chest = f.Pos + Vector3.up; float k = Gets(chest); if (k <= 0.02f) continue;
                if (f.Shield != null) { f.Shield.Left -= dmg * k; k *= 0.35f; }
                From(k); if (k > 0.45f) fallAs = Falling.Limp; HitFoe(f, dmg * k, chest + (at - chest).normalized * 0.13f, k > 0.3f || Random.value < 0.4f ? BodyParts.Part.Chest : BodyParts.Part.Leg);
            }
            foreach (var a in allies.ToArray()) if (a.Active) { float k = Gets(a.Pos + Vector3.up); if (k > 0.02f) { From(k); HurtAlly(a, dmg * k * 0.6f, a.Pos + Vector3.up); } }
            if (!mine || near < 30)
            {
                var me = MePos + Vector3.up; float k = Gets(me);
                if (k > 0.02f) { From(k); hitPart = BodyParts.Part.Chest; Hurt(dmg * k * (InCar ? 0.25f : 0.55f), me + (at - me).normalized * 0.13f); }
            }
            GatherStreet(at, reach * 0.62f);
            foreach (var a in street.ToArray()) { var p = a.transform.position + Vector3.up; float k = Gets(p); if (k > 0.3f) DropPasserby(a, p, (p - at).normalized, 2.4f); }
            foreach (var c in Car.All.ToArray()) if (c != null && c.isActiveAndEnabled) { float d = Flat(c.transform.position - at).magnitude - c.Length * 0.4f; if (d < reach * 0.6f) HurtCar(c, 115 * Mathf.Clamp01(1.2f - d / (reach * 0.6f)), mine); }
        }

        // ---------- Fire ----------

        void Scald(Foe f, float dmg, Vector3 from)
        {
            lastShotFrom = from; lastShotPower = 0.3f; hitSide = 0; f.Hp -= dmg;
            if (f.Hp <= 0) { f.HitDir = Vector3.up * 0.1f; f.HitAt = f.Pos + Vector3.up; f.HitPower = 0.2f; KnockDown(f); }
        }

        void BurnTick(float dt)
        {
            blazes.RemoveAll(b => b.fire == null || b.fire.Out);
            if (blazes.Count == 0 && !foes.Exists(f => f.Alight != null && !f.Alight.Out) || (burnClock -= dt) > 0) return;
            burnClock = 0.35f;
            // Whoever caught fire goes on burning after they run out of it.
            blown.Clear(); blown.AddRange(foes); foreach (var f in blown) if (f.Alive && !f.Held_ && f.Alight != null && !f.Alight.Out) Scald(f, 4, f.Pos);
            foreach (var (fire, mine) in blazes.ToArray())
            {
                var at = fire.transform.position; float r = fire.Radius + 0.8f;      // as far as the flames reach on screen
                blown.Clear(); blown.AddRange(foes);
                foreach (var f in blown)
                {
                    if (!f.Alive || f.Held_ || Flat(f.Pos - at).magnitude > r) continue;
                    f.HasHide = false; f.Think = Mathf.Min(f.Think, Time.time);
                    if (f.Alight != null && f.Alight.Out) f.Alight = null;      // caught again
                    Scald(f, 9, at); f.HurtAt = f.Engaged = Time.time; f.NextShot = Mathf.Max(f.NextShot, Time.time + 0.7f);
                    if (f.Alight == null) { f.Alight = Flames.Burn(f.Pos + Vector3.up * 0.9f, 0.28f, 5, false, f.Body.transform); Cry(f.Body, "scream", 0.7f); }
                    if (f.Alive && f.Calm) Rouse(f, 0.1f);
                }
                if (!InCar && !dying && !muleOn && !suitOn && Flat(You.transform.position - at).magnitude < fire.Radius + 0.35f) { lastShotFrom = at; lastShotPower = 0.2f; BurnYou(5); }
                foreach (var c in Car.All.ToArray()) if (c != null && c.isActiveAndEnabled && Flat(c.transform.position - at).magnitude < fire.Radius + c.Width * 0.6f) HurtCar(c, 6, mine);
            }
        }

        void BurnYou(float dmg)
        {
            Save.hp -= dmg; lastHurtAt = Time.time; var c = hurt.color; c.a = Mathf.Min(0.42f, c.a + 0.16f); hurt.color = c;
            if (Shooting) Save.hp = Mathf.Max(Save.hp, 35);
            if (Save.hp <= 0) { hitPart = BodyParts.Part.Leg; Hurt(1, You.transform.position + Vector3.up); }
        }

        // ---------- Flashbangs ----------

        void FlashAt(Vector3 at)
        {
            var glare = new GameObject("Flash").AddComponent<Light>(); glare.transform.position = at + Vector3.up * 0.6f; glare.type = LightType.Point; glare.range = 30; glare.intensity = 40; glare.shadows = LightShadows.None; Destroy(glare.gameObject, 0.12f);
            Sfx("bang_flash", Mathf.Clamp01(1.1f - Flat(at - MePos).magnitude / 60));
            float d = (at - You.Head).magnitude; if (InCar || dying || d > 13) return;
            // Behind something solid or looking away, it's only loud.
            bool open = !FightMap.On || FightMap.Clear(at + Vector3.up * 0.4f, You.Head); bool looking = Vector3.Angle(Rig.Cam.transform.forward, at - Rig.Cam.transform.position) < 70;
            float hard = (1 - d / 16) * (open ? 1 : 0.3f) * (looking ? 1 : 0.5f); blindUntil = Time.time + 3.6f * hard; Jar(10 * hard);
        }

        void BlindTick()
        {
            float left = Mathf.Max(0, blindUntil - Time.time);
            if (whiteout == null)
            {
                if (left <= 0) return;
                whiteout = Ui.Panel("Flash", Hud.Root, Color.white); whiteout.sprite = null; whiteout.raycastTarget = false; Ui.Stretch(whiteout.rectTransform); whiteout.transform.SetAsFirstSibling();
                ringing = gameObject.AddComponent<AudioSource>(); ringing.clip = Ringing(); ringing.loop = true;
            }
            bool on = left > 0; if (whiteout.gameObject.activeSelf != on) whiteout.gameObject.SetActive(on);
            if (on) { whiteout.color = new Color(1, 1, 1, Mathf.Clamp01(left / 1.7f)); if (!ringing.isPlaying) ringing.Play(); ringing.volume = 0.22f * Mathf.Clamp01(left / 1.5f); bloom = Mathf.Max(bloom, 3); } else if (ringing.isPlaying) ringing.Stop();
        }

        /// The tone in your ears afterward.
        static AudioClip Ringing()
        {
            const int Rate = 22050; var d = new float[Rate]; for (int i = 0; i < Rate; i++) { float t = i / (float)Rate; d[i] = (Mathf.Sin(t * 6.28318f * 3900) + 0.4f * Mathf.Sin(t * 6.28318f * 3907)) * 0.3f; }
            var c = AudioClip.Create("Ringing", Rate, 1, Rate, false); c.SetData(d, 0); return c;
        }

        // ---------- Buttons ----------

        /// One Throw button: a tap throws what you threw last, holding it lets you pick.
        Image throwImg; Text throwText; string throwPic = "grenade"; Thrown.Kind throwNext = Thrown.Kind.Frag;

        void SetUpBlastHud()
        {
            Hud.PressButton(gunUi, "grenade", HudDark, Color.white, 108, () => PressToss(throwNext), () => { ThrowDial(); SlideOnDial(throwImg); }, out throwImg); AtCorner(throwImg, 436, 110, 54); Hud.AddCaption(throwImg.transform, "Throw");
            var dot = RoundPart("Count", throwImg.transform, HudOn, 34, new Vector2(38, 38)); throwText = Ui.Label("N", dot.transform, "", 20, Hud.Ink, true, TextAnchor.MiddleCenter); Ui.Stretch(throwText.rectTransform);
        }

        void BlastHudTick()
        {
            int a = Save.throwables[0], b = Save.throwables[1]; bool any = a + b > 0 && !HandsBusy && !rangeOn; Show(throwImg, any); if (!any) return;
            if (Save.throwables[(int)throwNext] <= 0) throwNext = a > 0 ? Thrown.Kind.Frag : Thrown.Kind.Molotov;
            SetIcon(throwImg, ref throwPic, throwNext == Thrown.Kind.Frag ? "grenade" : "molotov", "Throw"); string n = Save.throwables[(int)throwNext].ToString(); if (throwText.text != n) throwText.text = n;
        }

        void ThrowDial()
        {
            void Now(Thrown.Kind k) { throwNext = k; PressToss(k); }
            Hud.OpenDial("Throw", new List<RadialDial.Item>
            {
                new RadialDial.Item { Label = "Grenade", Sub = "Clears out whoever is hiding", Tag = Save.throwables[0].ToString(), Art = Icons.Get("grenade"), Enabled = Save.throwables[0] > 0, Current = throwNext == Thrown.Kind.Frag, Pick = () => Now(Thrown.Kind.Frag) },
                new RadialDial.Item { Label = "Molotov", Sub = "Sets the ground on fire", Tag = Save.throwables[1].ToString(), Art = Icons.Get("molotov"), Enabled = Save.throwables[1] > 0, Current = throwNext == Thrown.Kind.Molotov, Pick = () => Now(Thrown.Kind.Molotov) },
                new RadialDial.Item { Label = "Bottle", Sub = "The noise draws them away from you", Art = Icons.Get("bottle"), Enabled = Time.time >= bottleReady, Pick = PressBottle },
            });
        }

        /// Two for sale on the counter at Vic's, as pictures with a price.
        void ThrowableTray(RectTransform body)
        {
            for (int i = 0; i < 2; i++)
            {
                var kind = (Thrown.Kind)i; int price = i == 0 ? FragPrice : MolotovPrice; bool can = Save.throwables[i] < ThrowMost && Save.money + Save.dirty >= price;
                var tray = Hud.Card(kind.ToString(), body, Shapes.Hex("#5A3A34")); Ui.Place(tray.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-342 - i * 172, 4), new Vector2(162, 62));
                var pic = Hud.Art(tray.transform, Icons.Get(i == 0 ? "grenade" : "molotov"), new Vector2(-50, 0), 46); pic.raycastTarget = false;
                var tag = Ui.Label("Price", tray.transform, "$" + price + "\n" + Save.throwables[i] + "/" + ThrowMost, 19, can ? Color.white : Hud.Muted, true, TextAnchor.MiddleCenter); Ui.Stretch(tag.rectTransform, 62, 0, 4, 0); tag.raycastTarget = false;
                int k = i; tray.gameObject.AddComponent<Button>().onClick.AddListener(() => { if (Save.throwables[k] >= ThrowMost || Save.money + Save.dirty < price) { Sfx("ui_error_004", 0.4f); return; } PayMixed(price); Save.throwables[k]++; Sfx("jingle_money", 0.4f); OpenVicArms(); });
            }
        }

        partial class Foe { public Flames.Blaze Alight; }
    }

    /// Something in the air: a grenade that bounces and rolls until its time is up, or a bottle with a burning rag.
    public class Thrown : MonoBehaviour
    {
        public enum Kind { Frag, Molotov, Flash }
        Kind kind; Vector3 speed, spin; float floor, age, fuse; System.Action<Vector3, Vector3> done; bool resting;

        public static Thrown Throw(Kind kind, Vector3 from, Vector3 to, float ground, System.Action<Vector3, Vector3> done)
        {
            var go = new GameObject(kind.ToString()); go.transform.position = from; Model(go.transform, kind);
            var t = go.AddComponent<Thrown>(); var d = to - from; float far = new Vector3(d.x, 0, d.z).magnitude; if (kind != Kind.Molotov) d *= 0.86f;      // it rolls the rest
            float time = Mathf.Clamp(far / 13f, 0.45f, 1.8f);
            t.kind = kind; t.speed = d / time - Physics.gravity * time / 2; t.spin = new Vector3(540, 60, 120); t.floor = ground; t.done = done; t.fuse = kind == Kind.Frag ? 3.0f : 1.9f; return t;
        }

        public static void Model(Transform t, Kind kind)
        {
            var steel = Shapes.Mat(Shapes.Hex("#8C9094"), 0.75f);
            if (kind == Kind.Frag)
            {
                var olive = Shapes.Mat(Shapes.Hex("#3E4A2C"), 0.35f); var b = Shapes.Ball(t, Vector3.zero, 0.064f, olive, "Body"); b.transform.localScale = new Vector3(0.062f, 0.074f, 0.062f);
                for (int i = -1; i <= 1; i++) Shapes.Cylinder(t, new Vector3(0, i * 0.017f, 0), new Vector3(i == 0 ? 0.064f : 0.059f, 0.002f, i == 0 ? 0.064f : 0.059f), Shapes.Mat(Shapes.Hex("#2B341E"), 0.3f), "Groove");
                Shapes.Cylinder(t, new Vector3(0, 0.043f, 0), new Vector3(0.026f, 0.011f, 0.026f), steel, "Fuze"); var lever = Shapes.RoundedBox(t, new Vector3(0.026f, 0.022f, 0), new Vector3(0.005f, 0.062f, 0.014f), steel, "Lever", false, 0.002f); lever.transform.localRotation = Quaternion.Euler(0, 0, 14);
            }
            else if (kind == Kind.Flash)
            {
                var dark = Shapes.Mat(Shapes.Hex("#2A2D31"), 0.5f); Shapes.Cylinder(t, Vector3.zero, new Vector3(0.042f, 0.052f, 0.042f), dark, "Body"); Shapes.Cylinder(t, new Vector3(0, 0.01f, 0), new Vector3(0.043f, 0.006f, 0.043f), Shapes.Mat(Shapes.Hex("#C9A63A"), 0.4f), "Band");
                Shapes.Cylinder(t, new Vector3(0, 0.06f, 0), new Vector3(0.024f, 0.012f, 0.024f), steel, "Fuze");
            }
            else
            {
                var glass = Shapes.Mat(Shapes.Hex("#7A4A1E"), 0.92f); Shapes.Cylinder(t, Vector3.zero, new Vector3(0.066f, 0.075f, 0.066f), glass, "Body"); Shapes.Ball(t, new Vector3(0, 0.075f, 0), 0.064f, glass, "Shoulder"); Shapes.Cylinder(t, new Vector3(0, 0.125f, 0), new Vector3(0.026f, 0.045f, 0.026f), glass, "Neck");
                var rag = Shapes.RoundedBox(t, new Vector3(0.008f, 0.19f, 0), new Vector3(0.03f, 0.07f, 0.018f), Shapes.Mat(Shapes.Hex("#C9BFA8"), 0.1f), "Rag", false, 0.008f); rag.transform.localRotation = Quaternion.Euler(0, 0, -18);
                Flames.Burn(t.position + Vector3.up * 0.2f, 0.05f, 6, false, t).transform.localScale = Vector3.one * 0.5f;
            }
        }

        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0) return; age += dt;
            if (kind != Kind.Molotov && age >= fuse) { End(transform.position, Vector3.up); return; }
            if (resting) return;
            speed += Physics.gravity * dt; var p = transform.position; var step = speed * dt; var at = p + step; var n = Vector3.zero;
            if (age > 0.12f && FightMap.On && FightMap.Ray(p, step.normalized, step.magnitude + 0.05f, out var wall, true, false, null, null)) { at = wall.Point + wall.Normal * 0.04f; n = wall.Normal; }
            else if (at.y <= floor + 0.04f || age > 5) { at.y = floor + 0.04f; n = Vector3.up; }
            if (n != Vector3.zero)
            {
                if (kind == Kind.Molotov) { End(at, n); return; }
                float into = -Vector3.Dot(speed, n); speed = Vector3.Reflect(speed, n) * 0.42f; spin *= 0.6f;
                if (into > 1 && Avatar.Player != null) Life.Sfx("impactPlate_light_000", 0.3f * Mathf.Clamp01(1.1f - (Avatar.Player.position - at).magnitude / 25));
                if (n.y > 0.9f && speed.magnitude < 0.6f) resting = true;
            }
            transform.position = at; transform.rotation = Quaternion.Euler(spin * dt) * transform.rotation;
        }

        void End(Vector3 at, Vector3 n) { var d = done; done = null; Destroy(gameObject); d?.Invoke(at, n); }
    }
}
