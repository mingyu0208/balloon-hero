using UnityEngine;

namespace BalloonHero
{
    /// <summary>악당 하나. 주인공을 쫓아온다. 종류마다 메시 하나를 같이 써서 수십 명이 나와도 가볍다. 앞쪽은 +z.</summary>
    public sealed class Villain : MonoBehaviour
    {
        const float DieSeconds = 0.7f;
        static readonly Color Ink = new Color(0.07f, 0.05f, 0.12f), Bone = new Color(1f, 0.95f, 0.85f);
        static readonly int PhaseId = Shader.PropertyToID("_Phase"), FlashId = Shader.PropertyToID("_Flash"), AmmoId = Shader.PropertyToID("_Ammo"), ColorId = Shader.PropertyToID("_Color");
        static readonly Mesh[] Meshes = new Mesh[5];
        static MaterialPropertyBlock block;

        Transform body;
        MeshRenderer skin;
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
        public bool WantsThrow { get; private set; }
        public float OrbitLock { get; set; }
        public int LastWave { get; set; } = -1;
        public Vector3 Velocity { get; private set; }
        public Vector3 Position => transform.position;
        public Vector3 ThrowPoint => transform.position + Quaternion.Euler(0f, yaw, 0f) * new Vector3(1.05f, 0.35f, 0.35f) * Radius;

        public static Color MainColor(VillainKind kind)
        {
            switch (kind)
            {
                case VillainKind.Runner: return new Color(1f, 0.42f, 0.16f);
                case VillainKind.Flyer: return new Color(0.62f, 0.30f, 0.95f);
                case VillainKind.Thrower: return new Color(0.22f, 0.70f, 0.42f);
                case VillainKind.Boss: return new Color(0.80f, 0.12f, 0.26f);
                default: return new Color(0.90f, 0.26f, 0.42f);
            }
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
            v.body.gameObject.AddComponent<MeshFilter>().sharedMesh = MeshOf(kind);
            return v;
        }

        static Mesh MeshOf(VillainKind kind)
        {
            int i = (int)kind;
            return Meshes[i] != null ? Meshes[i] : Meshes[i] = Bake(kind);
        }

        /// <summary>반지름 1짜리 악당을 메시 하나로 굽는다. 얼굴을 -z로 만들고 통째로 돌려 +z가 앞이 되게 한다.</summary>
        static Mesh Bake(VillainKind kind)
        {
            Color c = MainColor(kind), dark = Color.Lerp(c, Ink, 0.55f);
            var k = new Kit { Root = Matrix4x4.Rotate(Quaternion.Euler(0f, 180f, 0f)) };
            bool boss = kind == VillainKind.Boss;
            k.Ball(Vector3.zero, kind == VillainKind.Runner ? new Vector3(0.88f, 1.08f, 0.88f) : Vector3.one, c, Kit.Still, 0f, boss ? 22 : 14);
            k.Ball(new Vector3(0f, -0.42f, -0.36f), new Vector3(0.62f, 0.48f, 0.6f), Color.Lerp(c, Bone, 0.45f), Kit.Still, 0f, 9);
            if (kind == VillainKind.Walker) k.Ball(new Vector3(0f, 0.18f, -0.08f), new Vector3(0.98f, 0.27f, 0.95f), Ink, Kit.Still, 0f, 9);     // 도둑 가면

            float size = boss ? 0.22f : 0.26f;
            for (int s = -1; s <= 1; s += 2)
            {
                const float gap = 0.36f, y = 0.16f;
                float z = -Mathf.Sqrt(0.92f - gap * gap - y * y);
                k.Ball(new Vector3(s * gap, y, z), new Vector3(size, size * 1.2f, size * 0.5f), Color.white, Kit.Still, 0.6f, 7);
                k.Ball(new Vector3(s * gap * 0.92f, y - size * 0.1f, z - size * 0.38f), new Vector3(size * 0.5f, size * 0.6f, size * 0.25f), new Color(0.75f, 0.05f, 0.08f), Kit.Still, boss ? 0.8f : 0f, 6);
                k.Add(MeshFactory.Ball(5), new Vector3(s * gap, y + size * 1.05f, z - size * 0.25f), new Vector3(size * 1.25f, size * 0.3f, size * 0.4f), Ink, new Vector3(0f, 0f, s * 24f));
                k.Post(new Vector3(s * 0.2f, -0.24f, -0.99f), 0.07f, 0f, 0.17f, Color.white, 5, new Vector3(180f, 0f, 0f), Kit.Still, 0.4f);
            }
            k.Ball(new Vector3(0f, -0.30f, -0.93f), new Vector3(0.36f, 0.11f, 0.08f), Ink, Kit.Still, 0f, 5);

            switch (kind)
            {
                case VillainKind.Walker: Horns(k, 0.42f, 0.17f, 0.42f, 24f); break;
                case VillainKind.Runner:
                    // 번개처럼 뒤로 누운 뿔 머리
                    for (int i = 0; i < 3; i++) k.Post(new Vector3(0f, 0.92f - 0.16f * i, 0.05f + 0.22f * i), 0.2f, 0f, 0.62f - 0.08f * i, new Color(1f, 0.82f, 0.2f), 7, new Vector3(38f + 14f * i, 0f, 0f));
                    break;
                case VillainKind.Flyer:
                    Horns(k, 0.40f, 0.16f, 0.36f, 14f);
                    k.Add(MeshFactory.Wing, new Vector3(-0.78f, 0.2f, 0.15f), new Vector3(-1.15f, 1.25f, 1f), dark, default, Kit.WingR);     // 돌리고 나면 +x쪽
                    k.Add(MeshFactory.Wing, new Vector3(0.78f, 0.2f, 0.15f), new Vector3(1.15f, 1.25f, 1f), dark, default, Kit.WingL);
                    break;
                case VillainKind.Thrower:
                    k.Add(MeshFactory.Hat, new Vector3(0f, 0.66f, 0f), new Vector3(0.86f, 0.85f, 0.86f), Ink, new Vector3(0f, 0f, -9f));
                    k.Ball(new Vector3(0.02f, 0.86f, 0f), new Vector3(0.52f, 0.08f, 0.52f), new Color(1f, 0.78f, 0.2f), Kit.Still, 0f, 6);
                    break;
                case VillainKind.Boss:
                    Horns(k, 0.80f, 0.2f, 0.62f, 52f);
                    var gold = new Color(1f, 0.76f, 0.16f);
                    k.Add(MeshFactory.Crown, new Vector3(0f, 0.84f, 0f), new Vector3(0.52f, 0.42f, 0.52f), gold);
                    for (int i = 0; i < 7; i++)
                    {
                        float a = i * Mathf.PI * 2f / 7f;
                        var p = new Vector3(Mathf.Sin(a) * 0.47f, 1.07f, -Mathf.Cos(a) * 0.47f);
                        k.Post(p, 0.12f, 0f, 0.26f, gold, 6).Ball(p + Vector3.up * 0.27f, 0.05f, new Color(0.2f, 0.85f, 1f), Kit.Still, 0.8f, 4);
                    }
                    // 휘날리는 망토
                    for (int i = -3; i < 3; i++)
                    {
                        Vector3 At(float a, float y, float r) => new Vector3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r);
                        float a0 = i * 0.36f, a1 = a0 + 0.36f;
                        k.Quad(At(a0, 0.55f, 0.95f), At(a1, 0.55f, 0.95f), At(a1, -1.05f, 1.5f), At(a0, -1.05f, 1.5f), new Color(0.24f, 0.06f, 0.30f), Kit.Leaf);
                    }
                    break;
            }
            if (kind != VillainKind.Flyer)
                for (int s = -1; s <= 1; s += 2)
                {
                    k.Ball(new Vector3(s * 0.42f, -1f, -0.12f), new Vector3(0.32f, 0.20f, 0.38f), dark, s < 0 ? Kit.FootL : Kit.FootR, 0f, 6);
                    k.Ball(new Vector3(s * 1.02f, -0.18f, -0.25f), 0.22f, dark, Kit.Still, 0f, 6);
                }
            if (kind == VillainKind.Thrower || boss) Spike.AddShape(k, new Vector3(-1.05f, 0.35f, -0.35f), 1f / SizeOf(kind), Kit.Ammo);
            return k.Bake(kind.ToString());
        }

        static void Horns(Kit k, float x, float width, float height, float tilt)
        {
            for (int s = -1; s <= 1; s += 2)
                k.Post(new Vector3(s * x, Mathf.Sqrt(1f - x * x) * 0.92f, 0f), width, 0f, height, Bone, 8, new Vector3(0f, 0f, -s * tilt));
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
