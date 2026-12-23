using UnityEngine;

namespace BalloonHero
{
    /// <summary>악당이 던지는 가시공. 피하거나 물풍선으로 떨어뜨릴 수 있다.</summary>
    public sealed class Spike : MonoBehaviour
    {
        public const float Radius = 0.26f;
        const float Gravity = 7f;
        static Mesh mesh;
        Vector3 velocity;

        public Vector3 Position => transform.position;

        public static void AddShape(Kit k, Vector3 at, float scale, float part)
        {
            k.Ball(at, 0.19f * scale, new Color(0.24f, 0.24f, 0.32f), part, 0f, 7);
            for (int i = 0; i < 10; i++)
            {
                // 구 위에 고르게 퍼진 방향
                float y = 1f - 2f * (i + 0.5f) / 10f, r = Mathf.Sqrt(1f - y * y), a = i * 2.39996f;
                var d = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                k.Post(at + d * 0.16f * scale, 0.07f * scale, 0f, 0.18f * scale, new Color(1f, 0.36f, 0.24f), 5, Quaternion.FromToRotation(Vector3.up, d).eulerAngles, part, 0.6f);
            }
        }

        public static Spike Create(Transform parent, Vector3 from, Vector3 target, float speed)
        {
            if (mesh == null) { var k = new Kit(); AddShape(k, Vector3.zero, 1.25f, Kit.Still); mesh = k.Bake("Spike"); }
            var r = Parts.Solid(parent, mesh, Color.white, from, Vector3.one);
            var s = r.gameObject.AddComponent<Spike>();
            Vector3 d = target - from;
            float t = Mathf.Max(0.6f, d.magnitude / speed);
            s.velocity = d / t + Vector3.up * 0.5f * Gravity * t;
            return s;
        }

        public void Fly(float dt)
        {
            velocity += Vector3.down * Gravity * dt;
            transform.position += velocity * dt;
            transform.Rotate(420f * dt, 130f * dt, 0f);
        }
    }
}
