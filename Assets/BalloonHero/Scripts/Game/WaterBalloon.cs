using UnityEngine;

namespace BalloonHero
{
    /// <summary>던진 물풍선: 포물선으로 날기 → 터지기(고무막이 벗겨지고 물이 무너짐).</summary>
    public sealed class WaterBalloon : MonoBehaviour
    {
        public const float Radius = 0.24f, Gravity = 12f, Speed = 16f;
        const float PeelSeconds = 0.16f, WaterSeconds = 0.38f, SpreadSeconds = 0.62f, BurstScale = 1.9f;

        static readonly int ColorId = Shader.PropertyToID("_Color"), PoleId = Shader.PropertyToID("_Pole"),
            PeelId = Shader.PropertyToID("_Peel"), SeedId = Shader.PropertyToID("_Seed"), TId = Shader.PropertyToID("_T");
        static readonly Color[] Colors =
        {
            new Color(1f, 0.16f, 0.40f), new Color(1f, 0.62f, 0.06f), new Color(0.10f, 0.80f, 0.45f), new Color(0.60f, 0.25f, 1f)
        };

        MeshRenderer latex, water, range, crown;
        TrailRenderer trail;
        MaterialPropertyBlock block;
        Vector3 velocity, pole;
        float size = 1f;
        Color color;
        float popAge, seed, passing, life = 6f;
        Transform dragon;
        static Mesh dragonMesh;
        static int crowns;       // 지금 튀고 있는 물 왕관 수. 너무 많으면 휴대폰이 느려진다

        public bool Popped { get; private set; }
        public int Damage { get; private set; }
        public float Splash { get; private set; }
        /// <summary>직접 던진 것인지(자동 스킬이면 false).</summary>
        public bool Thrown { get; private set; }
        public bool Homing { get; private set; }
        public Villain Target { get; set; }
        /// <summary>앞으로 더 꿰뚫을 수 있는 횟수(물의 용).</summary>
        public int Pierce { get; private set; }
        /// <summary>방금 꿰뚫어서 잠깐 맞지 않는 동안.</summary>
        public bool Passing => passing > 0f;
        /// <summary>터지면 작은 물풍선으로 갈라진다.</summary>
        public bool Splits { get; set; }
        public bool IsDragon => dragon != null;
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
            b.range = Surf.Puddle(b.transform, splash);
            b.range.enabled = false;
            b.crown = Surf.Wave(b.transform, Vector3.zero, true);
            b.crown.enabled = false;
            b.trail = Surf.Trail(b.transform, Radius * size * (thrown ? 1.3f : 1.9f), thrown ? 0.16f : 0.32f, thrown ? new Color(0.45f, 0.82f, 1f, 0.55f) : new Color(0.16f, 0.66f, 1f, 0.9f));
            b.Paint(0f);
            return b;
        }

        public WaterBalloon Chase(Villain target) { Homing = true; Target = target; return this; }

        /// <summary>황금 물살: 금빛으로 바꾼다.</summary>
        public WaterBalloon Gild()
        {
            color = new Color(1f, 0.72f, 0.10f);
            trail.startColor = trail.endColor = new Color(1f, 0.80f, 0.25f, 0.95f);
            trail.time = 0.26f;
            Paint(0f);
            return this;
        }

        /// <summary>물의 용으로 바꾼다. 악당을 꿰뚫고 다음 악당을 쫓는다.</summary>
        public WaterBalloon ToDragon(int hits)
        {
            Pierce = hits - 1;
            latex.enabled = false;
            if (dragonMesh == null) dragonMesh = BakeDragon();
            dragon = Parts.Solid(transform, dragonMesh, Color.white, Vector3.zero, Vector3.one * 0.52f, default, 0.35f).transform;
            trail.time = 0.75f;
            trail.widthMultiplier = 0.85f;
            trail.startColor = trail.endColor = new Color(0.12f, 0.62f, 1f, 1f);
            return this;
        }

        static Mesh BakeDragon()
        {
            var k = new Kit();
            Color skin = new Color(0.10f, 0.55f, 0.98f, 3f), light = new Color(0.62f, 0.95f, 1f, 3f), horn = new Color(1f, 0.93f, 0.72f, 2f);
            Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
            k.Ball(V(0f, 0f, 0f), V(0.52f, 0.46f, 0.62f), skin, Kit.Still, 0.2f, 12);
            k.Tube(new[] { V(0f, 0.02f, 0.3f), V(0f, 0f, 0.75f), V(0f, -0.02f, 1.12f) }, 0.38f, 0.24f, skin, light, 10, 4, 1f, Kit.Still, 0.2f);          // 주둥이
            k.Tube(new[] { V(0f, -0.26f, 0.2f), V(0f, -0.38f, 0.65f), V(0f, -0.36f, 0.95f) }, 0.22f, 0.12f, light, light, 8, 3, 1f, Kit.Still, 0.2f);     // 아래턱
            for (int s = -1; s <= 1; s += 2)
            {
                k.Ball(V(s * 0.30f, 0.26f, 0.36f), 0.13f, new Color(1f, 0.95f, 0.45f), Kit.Still, 1f, 8).Ball(V(s * 0.35f, 0.29f, 0.45f), 0.06f, new Color(0.05f, 0.05f, 0.15f), Kit.Still, 0f, 6);
                k.Tube(new[] { V(s * 0.24f, 0.36f, -0.1f), V(s * 0.42f, 0.72f, -0.45f), V(s * 0.36f, 0.95f, -0.95f) }, 0.12f, 0.01f, horn, horn, 7, 4);
                k.Tube(new[] { V(s * 0.20f, 0.02f, 1.05f), V(s * 0.62f, 0.10f, 0.95f), V(s * 0.95f, -0.12f, 0.45f), V(s * 1.0f, 0.05f, -0.1f) }, 0.05f, 0.01f, light, light, 5, 4, 1f, Kit.Leaf, 0.5f);  // 수염
                k.Tube(new[] { V(s * 0.45f, 0f, -0.05f), V(s * 0.82f, 0.16f, -0.35f), V(s * 0.98f, 0.10f, -0.85f) }, 0.24f, 0.02f, skin, light, 7, 3, 0.3f, Kit.Still, 0.3f);         // 아가미 지느러미
                for (int i = 0; i < 3; i++) k.Tube(new[] { V(s * 0.17f, -0.14f, 0.62f + i * 0.17f), V(s * 0.17f, -0.32f, 0.64f + i * 0.17f) }, 0.05f, 0.01f, Color.white, Color.white, 5, 1);
            }
            for (int i = 0; i < 4; i++) k.Tube(new[] { V(0f, 0.36f - i * 0.03f, 0.1f - i * 0.28f), V(0f, 0.78f - i * 0.06f, -0.2f - i * 0.34f) }, 0.17f, 0.01f, light, Color.white, 6, 2, 0.4f, Kit.Still, 0.4f);
            return k.Bake("Water Dragon");
        }

        /// <summary>악당 하나를 꿰뚫었다.</summary>
        public void Pass(Villain next) { Pierce--; passing = 0.16f; Target = next; }

        public void Fly(float dt)
        {
            passing -= dt;
            life -= dt;
            if (life <= 0f) Pierce = 0;
            if (Homing && Target != null && Target.Alive)
            {
                Vector3 to = Target.Position - transform.position;
                velocity = Vector3.RotateTowards(velocity, to.normalized * 13f, 9f * dt, 50f * dt);
            }
            else velocity += Vector3.down * Gravity * dt;
            transform.position += velocity * dt;
            if (dragon != null)
            {
                // 쫓을 악당이 있으면 땅에 부딪히지 않고 스치듯 난다
                if (Pierce > 0 && transform.position.y < 0.5f) { transform.position = new Vector3(transform.position.x, 0.5f, transform.position.z); velocity.y = Mathf.Abs(velocity.y) * 0.4f; }
                transform.rotation = Quaternion.LookRotation(velocity);
                return;
            }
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
            trail.emitting = false;
            // 공중에서 터지면 왕관 모양은 어색하므로 땅 가까이에서만 튀게 한다
            if (dragon != null) dragon.gameObject.SetActive(false);
            crown.enabled = transform.position.y < 1.6f && crowns < 14;
            if (crown.enabled) crowns++;
            crown.transform.position = new Vector3(transform.position.x, 0.03f, transform.position.z);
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
            water.enabled = popAge < WaterSeconds;
            float age = Mathf.Clamp01(popAge / SpreadSeconds), rise = Mathf.Sin(Mathf.Pow(age, 0.6f) * Mathf.PI);
            Surf.SetPuddle(range, new Color(0.24f, 0.70f, 1f, 1f), age, seed);
            Surf.SetWave(crown, Splash * (0.25f + 0.50f * (1f - (1f - age) * (1f - age))), rise * (0.35f + 0.32f * Splash), 0.16f + 0.10f * Splash, 1f - age * age, seed, 0.9f);
            if (popAge >= SpreadSeconds) Destroy(gameObject);
        }

        void OnDestroy() { if (Popped && crown.enabled) crowns--; }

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
