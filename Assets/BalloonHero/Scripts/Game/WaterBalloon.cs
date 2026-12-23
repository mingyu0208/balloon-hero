using UnityEngine;

namespace BalloonHero
{
    /// <summary>던진 물풍선: 포물선으로 날기 → 터지기(고무막이 벗겨지고 물이 무너짐).</summary>
    public sealed class WaterBalloon : MonoBehaviour
    {
        public const float Radius = 0.24f, Gravity = 12f, Speed = 16f;
        const float PeelSeconds = 0.16f, WaterSeconds = 0.38f, BurstScale = 1.9f;

        static readonly int ColorId = Shader.PropertyToID("_Color"), PoleId = Shader.PropertyToID("_Pole"),
            PeelId = Shader.PropertyToID("_Peel"), SeedId = Shader.PropertyToID("_Seed"), TId = Shader.PropertyToID("_T");
        static readonly Color[] Colors =
        {
            new Color(1f, 0.16f, 0.40f), new Color(1f, 0.62f, 0.06f), new Color(0.10f, 0.80f, 0.45f), new Color(0.60f, 0.25f, 1f)
        };

        MeshRenderer latex, water, range;
        MaterialPropertyBlock block;
        Vector3 velocity, pole;
        float size = 1f;
        Color color;
        float popAge, seed;

        public bool Popped { get; private set; }
        public int Damage { get; private set; }
        public float Splash { get; private set; }
        /// <summary>직접 던진 것인지(자동 스킬이면 false).</summary>
        public bool Thrown { get; private set; }
        public bool Homing { get; private set; }
        public Villain Target { get; set; }
        public Vector3 Position => transform.position;
        public float HitRadius => Radius * size;
        public Color WaterTint => Color.Lerp(color, new Color(0.22f, 0.66f, 1f), 0.88f);

        /// <summary>from에서 던져 to를 정확히 지나가는 초기 속도.</summary>
        public static Vector3 Aim(Vector3 from, Vector3 to)
        {
            Vector3 d = to - from;
            float t = Mathf.Max(0.12f, d.magnitude / Speed);
            return d / t + Vector3.up * 0.5f * Gravity * t;
        }

        public static WaterBalloon Create(Transform parent, Vector3 from, Vector3 startVelocity, int index, int damage, float splash, float size, bool thrown)
        {
            var b = new GameObject("Water Balloon").AddComponent<WaterBalloon>();
            b.transform.SetParent(parent, false);
            b.transform.position = from;
            b.velocity = startVelocity;
            b.Damage = damage; b.Splash = splash; b.size = size; b.Thrown = thrown;
            b.color = thrown ? Colors[index % Colors.Length] : new Color(0.10f, 0.72f, 0.95f);
            b.seed = Random.Range(0f, 40f);
            b.block = new MaterialPropertyBlock();
            b.latex = Parts.Add(b.transform, MeshFactory.SmallBalloon, Materials.Latex, Vector3.zero, Vector3.one * Radius * size);
            // 물 덩어리가 크면 악당이 가려지므로 크기를 제한하고, 실제 범위는 옅은 원으로 보여준다
            b.water = Parts.Add(b.transform, MeshFactory.Water(), Materials.Water, Vector3.zero, Vector3.one * Radius * BurstScale * Mathf.Min(size, 1.25f));
            b.water.enabled = false;
            b.range = Parts.Dot(b.transform, Color.clear, splash * 2f, 0.25f);
            b.range.enabled = false;
            b.Paint(0f);
            return b;
        }

        public WaterBalloon Chase(Villain target) { Homing = true; Target = target; return this; }

        public void Fly(float dt)
        {
            if (Homing && Target != null && Target.Alive)
            {
                Vector3 to = Target.Position - transform.position;
                velocity = Vector3.RotateTowards(velocity, to.normalized * 13f, 9f * dt, 50f * dt);
            }
            else velocity += Vector3.down * Gravity * dt;
            transform.position += velocity * dt;
            // 매듭이 뒤로 끌리도록 진행 방향의 반대쪽을 위로 돌리고 물이 출렁이게 한다
            transform.rotation = Quaternion.FromToRotation(Vector3.up, -velocity.normalized);
            float w = Mathf.Sin(Time.time * 26f + seed) * 0.09f;
            transform.localScale = new Vector3(1f - w, 1f + w, 1f - w);
        }

        public void Pop()
        {
            Popped = true;
            transform.rotation = Quaternion.identity;
            pole = velocity.normalized;
            transform.localScale = Vector3.one;
            water.enabled = range.enabled = true;
            // 터진 범위는 땅에 깔린 원으로 보여준다
            range.transform.SetPositionAndRotation(new Vector3(transform.position.x, 0.04f, transform.position.z), Quaternion.Euler(90f, 0f, 0f));
            Destroy(gameObject, 3f);
        }

        void Update()
        {
            if (!Popped) return;
            popAge += Time.deltaTime;
            float k = Mathf.Clamp01(popAge / PeelSeconds);
            Paint(Mathf.Lerp(0.12f, 2.95f, k));
            latex.transform.localPosition = -pole * popAge * 3f;
            if (popAge > PeelSeconds + 0.15f) latex.enabled = false;
            block.Clear();
            block.SetColor(ColorId, WaterTint);
            block.SetVector(PoleId, pole);
            block.SetFloat(SeedId, seed);
            block.SetFloat(TId, Mathf.Clamp01(popAge / WaterSeconds));
            water.SetPropertyBlock(block);
            Parts.Tint(range, new Color(0.55f, 0.9f, 1f, 0.42f * (1f - Mathf.Clamp01(popAge / WaterSeconds))), 0.25f);
            if (popAge >= WaterSeconds) Destroy(gameObject);
        }

        void Paint(float peel)
        {
            block.Clear();
            block.SetColor(ColorId, color);
            block.SetVector(PoleId, peel > 0f ? pole : Vector3.back);
            block.SetFloat(PeelId, peel);
            block.SetFloat(SeedId, seed);
            latex.SetPropertyBlock(block);
        }
    }
}
