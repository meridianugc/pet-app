using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// A black eye: it swells up over a few hits and fades over a couple of days (or a few minutes, on somebody you'll
    /// never see again).
    public class Bruise : MonoBehaviour
    {
        Avatar body; GameObject mark; Material paint; float dark; Transform bound;

        public float Dark => dark;

        public static Bruise On(Avatar a) { if (!a.TryGetComponent<Bruise>(out var b)) { b = a.gameObject.AddComponent<Bruise>(); b.body = a; } return b; }

        public void Hit() => Set(Mathf.Min(1, dark + 0.4f));

        public void Set(float k)
        {
            dark = Mathf.Clamp01(k);
            if (dark < 0.03f) { if (mark != null) Destroy(mark); mark = null; return; }
            if (mark == null || bound != body.Body) Place();
            if (paint != null) paint.SetFloat("_Bruise", dark);
        }

        void Place()
        {
            if (mark != null) Destroy(mark); mark = null; if (body.Body == null) return; bound = body.Body;
            Transform head = null; foreach (var t in bound.GetComponentsInChildren<Transform>()) if (t.name == "Head") { head = t; break; }
            if (head == null) return;
            var turn = Quaternion.Euler(0, body.transform.eulerAngles.y, 0); if (paint == null) { paint = Gore.BruisePaint(); if (paint == null) return; }
            mark = new GameObject("Black eye"); mark.transform.SetPositionAndRotation(BodyParts.Of(body).Head + turn * new Vector3(-0.034f, -0.058f, 0.085f), turn);
            mark.AddComponent<MeshFilter>().sharedMesh = Gore.StainShape; var r = mark.AddComponent<MeshRenderer>(); r.sharedMaterial = paint; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mark.transform.SetParent(head, true); float s = Mathf.Max(1e-4f, Mathf.Abs(head.lossyScale.x)); mark.transform.localScale = new Vector3(0.068f, 0.056f, 0.11f) / s;
        }

        void OnDestroy() { if (paint != null) Destroy(paint); if (mark != null) Destroy(mark); }
    }

    /// A punch bag swinging from its chain.
    public class BagSway : MonoBehaviour
    {
        Vector3 rest, top, tilt, speed; Quaternion turned; bool moving;

        public static readonly List<BagSway> Live = new List<BagSway>();
        void OnEnable() => Live.Add(this);
        void OnDisable() => Live.Remove(this);

        public void Hit(Vector3 way, float power)
        {
            if (top == Vector3.zero)
            {
                rest = transform.position; turned = transform.rotation; var b = new Bounds(rest, Vector3.zero);
                foreach (var r in GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds); top = new Vector3(rest.x, b.max.y, rest.z);
            }
            moving = true; speed += Vector3.Cross(Vector3.up, way.normalized) * power * 3.2f;
        }

        void Update()
        {
            if (!moving) return; float dt = Mathf.Min(Time.deltaTime, 0.04f); speed += (-tilt * 26 - speed * 1.5f) * dt; tilt += speed * dt; tilt = Vector3.ClampMagnitude(tilt, 24);
            var q = Quaternion.AngleAxis(tilt.magnitude, tilt.sqrMagnitude > 1e-6f ? tilt.normalized : Vector3.right); transform.SetPositionAndRotation(top + q * (rest - top), q * turned);
            if (tilt.sqrMagnitude < 0.01f && speed.sqrMagnitude < 0.05f) { transform.SetPositionAndRotation(rest, turned); tilt = speed = Vector3.zero; moving = false; }
        }
    }
}
