using UnityEngine;

namespace PocketPet
{
    /// A local out for a walk abroad: strolls back and forth between two points at an easy
    /// pace, follows the hills, and stops now and then to look around. Only ticks while its
    /// tile is switched on, so a whole city of them costs nothing far away.
    public class Stroller : MonoBehaviour
    {
        Avatar look;
        Vector3 a, b;
        float t, speed, pause, len;
        bool back, walking;

        public void Set(Avatar avatar, Vector3 from, Vector3 to, float at, bool reverse, float pace)
        {
            look = avatar; a = from; b = to; t = at; back = reverse; speed = pace;
            len = Mathf.Max(1, (b - a).magnitude);
            pause = Random.Range(0f, 3f);
            Place();
        }

        void Place()
        {
            var p = Vector3.Lerp(a, b, t);
            p.y = Abroad.Here != null && Abroad.Here.Decks.Count == 0 ? Abroad.Level(p.x, p.z, 0) : Abroad.H(p.x, p.z);
            transform.position = p;
            var dir = (back ? a - b : b - a); dir.y = 0;
            if (dir.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(dir);
        }

        void Update()
        {
            using var part = FrameParts.In("strollers");
            if (look == null) return;
            if (Scared.On(look)) { walking = false; return; }
            if (pause > 0)
            {
                pause -= Time.deltaTime;
                if (walking) { walking = false; look.Play("idle", false, true); }
                return;
            }
            if (!walking) { walking = true; look.Play("walk", false, true); }
            t += (back ? -1 : 1) * speed * Time.deltaTime / len;
            if (t >= 1 || t <= 0) { t = Mathf.Clamp01(t); back = !back; pause = Random.Range(1.5f, 5f); }
            else if (Random.value < 0.0008f) pause = Random.Range(2f, 6f);
            Place();
        }
    }
}
