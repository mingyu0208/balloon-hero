using UnityEngine;

namespace BalloonHero
{
    /// <summary>악당 하나. 주인공을 쫓아온다. 종류마다 메시 하나를 같이 써서 수십 명이 나와도 가볍다. 앞쪽은 +z.</summary>
    public sealed class Villain : MonoBehaviour
    {
        const float DieSeconds = 0.7f;
        static readonly int PhaseId = Shader.PropertyToID("_Phase"), FlashId = Shader.PropertyToID("_Flash"), AmmoId = Shader.PropertyToID("_Ammo"), ColorId = Shader.PropertyToID("_Color");
        static readonly Mesh[] Meshes = new Mesh[10];     // 앞 다섯은 가까이, 뒤 다섯은 멀리서 볼 가벼운 판
        static MaterialPropertyBlock block;
        static int chapter = 1;

        Transform body;
        MeshRenderer skin;
        MeshFilter filter;
        Vector3 knock, fall;
        float speed, age, seed, throwLeft, flash, yaw, dieAge, spin, hover;

        public VillainKind Kind { get; private set; }
        public float Radius { get; private set; }
        public int Hp { get; private set; }
        public int MaxHp { get; private set; }
        public bool Alive { get; private set; } = true;
        /// <summary>레벨 25에서 나온 마지막 대장.</summary>
        public bool Final { get; set; }
        public bool Frozen { get; set; }
        /// <summary>느려져 있는 남은 시간(거품 늪).</summary>
        public float Slow { get; set; }
        public bool WantsThrow { get; private set; }
        public float OrbitLock { get; set; }
        public int LastWave { get; set; } = -1;
        public Vector3 Velocity { get; private set; }
        public Vector3 Position => transform.position;
        public Vector3 ThrowPoint => transform.position + Quaternion.Euler(0f, yaw, 0f) * new Vector3(1.05f, 0.35f, 0.35f) * Radius;

        /// <summary>단계가 바뀌면 그 단계의 몬스터 모양으로 새로 굽는다.</summary>
        public static void UseChapter(int number)
        {
            if (chapter == number) return;
            chapter = number;
            for (int i = 0; i < Meshes.Length; i++) if (Meshes[i] != null) { Destroy(Meshes[i]); Meshes[i] = null; }
        }

        public static float SizeOf(VillainKind kind)
        {
            switch (kind)
            {
                case VillainKind.Runner: return 0.46f;
                case VillainKind.Flyer: return 0.46f;
                case VillainKind.Thrower: return 0.62f;
                case VillainKind.Boss: return 1.55f;
                default: return 0.58f;
            }
        }

        public static Villain Create(Transform parent, VillainKind kind, Vector3 ground, float speed, int hp)
        {
            var v = new GameObject(kind.ToString()).AddComponent<Villain>();
            v.transform.SetParent(parent, false);
            v.Kind = kind;
            v.Hp = v.MaxHp = hp;
            v.Radius = SizeOf(kind);
            v.seed = Random.Range(0f, 20f);
            v.speed = speed * Random.Range(0.88f, 1.12f) * (kind == VillainKind.Runner ? 1.5f : kind == VillainKind.Boss ? 0.85f : 1f);
            v.throwLeft = Random.Range(1.5f, 3f);
            v.hover = kind == VillainKind.Flyer ? Random.Range(1.3f, 2.2f) : v.Radius * 1.18f;
            v.transform.position = new Vector3(ground.x, v.hover, ground.z);
            v.body = Parts.Pivot("Body", v.transform, Vector3.zero);
            v.body.localScale = Vector3.zero;
            v.skin = v.body.gameObject.AddComponent<MeshRenderer>();
            v.skin.sharedMaterial = Materials.Solid;
            v.filter = v.body.gameObject.AddComponent<MeshFilter>();
            v.filter.sharedMesh = MeshOf(kind, kind != VillainKind.Boss);
            return v;
        }

        static Mesh MeshOf(VillainKind kind, bool lite)
        {
            int i = (int)kind + (lite ? 5 : 0);
            return Meshes[i] != null ? Meshes[i] : Meshes[i] = VillainShape.Bake(chapter, kind, lite);
        }

        public void Step(Vector3 hero, World world, float dt)
        {
            WantsThrow = false;
            var p = Position;
            Vector3 to = hero - p;
            to.y = 0f;
            float distance = to.magnitude, pace = speed;
            Vector3 dir = distance > 0.05f ? to / distance : Vector3.forward;
            yaw = Mathf.LerpAngle(yaw, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, 1f - Mathf.Exp(-8f * dt));

            if (Kind == VillainKind.Thrower || Kind == VillainKind.Boss)
            {
                if (Kind == VillainKind.Thrower && distance < 7f) pace = distance < 4.5f ? -speed * 0.6f : 0f;
                if (distance < 14f) throwLeft -= dt;
                if (throwLeft <= 0f) { WantsThrow = true; throwLeft = Kind == VillainKind.Boss ? 2.4f : 3.2f; }
            }
            else
            {
                // 똑바로만 오면 한 줄로 겹치므로 조금씩 비틀거리며 온다
                dir = Quaternion.Euler(0f, Mathf.Sin(age * 0.9f + seed) * 24f * Mathf.Clamp01(distance / 6f), 0f) * dir;
            }
            if (Slow > 0f) { Slow -= dt; pace *= 0.45f; }
            Velocity = dir * pace;
            knock = Vector3.MoveTowards(knock, Vector3.zero, 26f * dt);
            p += (Velocity + knock) * dt;
            if (Kind == VillainKind.Flyer)
            {
                float goal = Mathf.Lerp(hover + Mathf.Sin(age * 2.4f + seed) * 0.35f, hero.y, Mathf.Clamp01(1f - (distance - 1f) / 4f));
                p.y = Mathf.MoveTowards(p.y, Mathf.Max(goal, 0.6f), 2.6f * dt);
            }
            else p = world.PushOut(p, Radius * 0.8f);
            transform.position = p;
        }

        /// <summary>겹친 악당끼리 밀어내거나 멀어진 악당을 옮길 때 쓴다.</summary>
        public void Shift(Vector3 by) => transform.position += by;
        public void MoveTo(Vector3 ground) => transform.position = new Vector3(ground.x, hover, ground.z);
        public void Knock(Vector3 push) => knock = Kind == VillainKind.Boss ? push * 0.35f : push;

        /// <returns>쓰러졌으면 true</returns>
        public bool Damage(int amount)
        {
            Hp = Mathf.Max(0, Hp - amount);
            flash = 1f;
            return Hp == 0;
        }

        public void Die(Vector3 push)
        {
            Alive = WantsThrow = Frozen = false;
            fall = push * Random.Range(3f, 5f) + Vector3.up * Random.Range(4.5f, 6.5f);
            spin = Random.Range(400f, 700f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (!Frozen) age += dt;
            flash = Mathf.Max(0f, flash - dt * 6f);
            float step = age * (Kind == VillainKind.Boss ? 5f : 4f + speed * 2.2f) + seed;
            if (Alive)
            {
                float bob = Mathf.Abs(Mathf.Sin(step)), sq = (0.5f - bob) * 0.09f + flash * 0.15f, grow = Mathf.Clamp01(age * 3f);
                body.localScale = new Vector3(1f + sq, 1f - sq, 1f + sq) * Radius * grow;
                body.localPosition = Vector3.up * (Kind == VillainKind.Flyer ? 0f : bob * 0.13f * Radius);
                body.localRotation = Quaternion.Euler(Kind == VillainKind.Runner ? 14f : 0f, yaw, Mathf.Sin(step) * 5f);
            }
            else
            {
                dieAge += dt;
                fall += Vector3.down * 16f * dt;
                transform.position += fall * dt;
                body.Rotate(Vector3.Cross(Vector3.up, fall).normalized, spin * dt, Space.World);
                body.localScale = Vector3.one * Radius * Mathf.Clamp01((DieSeconds - dieAge) / 0.4f);
                if (dieAge >= DieSeconds) { Destroy(gameObject); return; }
            }
            if (Kind != VillainKind.Boss && Camera.main is Camera cam) filter.sharedMesh = MeshOf(Kind, (cam.transform.position - Position).sqrMagnitude > 49f);
            if (block == null) block = new MaterialPropertyBlock();
            block.Clear();
            block.SetColor(ColorId, Color.white);
            block.SetFloat(PhaseId, step);
            block.SetFloat(FlashId, Mathf.Max(flash, Frozen ? 0.55f : 0f));
            // 던지기 직전에 가시공이 커져서 미리 알아챌 수 있다
            block.SetFloat(AmmoId, Alive ? Mathf.Clamp01(1.25f - Mathf.Max(0f, throwLeft - 0.25f) * 0.9f) : 0f);
            skin.SetPropertyBlock(block);
        }
    }
}
