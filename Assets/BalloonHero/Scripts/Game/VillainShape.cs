using UnityEngine;

namespace BalloonHero
{
    /// <summary>악당의 공통 부위와 기본 모양. 챕터별 몬스터는 Monsters.cs에 있다. 반지름 1짜리를 메시 하나로 굽는다. 얼굴을 -z로 만들고 통째로 돌려 +z가 앞이 되게 한다.</summary>
    public static partial class VillainShape
    {
        static readonly Color Ink = new Color(0.06f, 0.05f, 0.11f), Bone = new Color(1f, 0.93f, 0.80f, 1.6f), Tooth = new Color(1f, 0.98f, 0.92f, 2f),
            Gold = new Color(1f, 0.74f, 0.16f, 3.2f), Gum = new Color(0.36f, 0.02f, 0.10f), Tongue = new Color(0.95f, 0.30f, 0.38f, 1.8f);

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Color Cloth(float r, float g, float b) => new Color(r, g, b, 0.25f);
        static Color Mix(Color a, Color b, float k) => Color.Lerp(a, b, k);

        static float Sq(float x) => x * x;

        static void Walker(Kit k, Color c, Color dark, Color deep)
        {
            // 도둑 가면: 눈을 두르고 뒤에서 묶는다
            var mask = Cloth(0.10f, 0.09f, 0.17f);
            k.Band(62f, 87f, 0.035f, mask);
            k.Ball(V(0f, 0.26f, 1.0f), V(0.13f, 0.10f, 0.09f), mask);
            for (int s = -1; s <= 1; s += 2) k.Tube(new[] { V(0f, 0.26f, 1.02f), V(s * 0.14f, 0.12f, 1.22f), V(s * 0.24f, -0.12f, 1.30f) }, 0.07f, 0.12f, mask, mask, 6, 3, 0.25f);
            Eyes(k, 0.33f, 0.22f, V(0.25f, 0.28f, 0.16f), mask, new Color(1f, 0.74f, 0.12f), c, 4f, 20f);
            Brows(k, 0.33f, 0.56f, 0.24f, 0.075f, deep);
            Grin(k, -0.25f, 0.36f, 0.26f, 0.08f, 5);
            Horns(k, 0.46f, 0.15f, 0.50f, 0.18f);
            Tail(k, c, dark);
            Arms(k, c, dark, false);
            Feet(k, dark, deep);
        }

        static void Runner(Kit k, Color c, Color dark, Color deep)
        {
            // 불꽃처럼 뒤로 넘긴 머리
            Color hot = new Color(1f, 0.90f, 0.30f, 1.4f), tip = new Color(1f, 0.34f, 0.08f, 1.4f);
            for (int i = 0; i < 4; i++)
                for (int s = i == 0 ? 0 : -1; s <= (i == 0 ? 0 : 1); s += 2)
                {
                    float y = 1.02f - 0.10f * i, z = -0.18f + 0.20f * i, x = s * (0.10f + 0.07f * i);
                    k.Tube(new[] { V(x, y - 0.14f, z), V(x * 1.5f, y + 0.24f, z + 0.10f), V(x * 1.9f, y + 0.40f, z + 0.46f), V(x * 2f, y + 0.36f, z + 0.74f) }, 0.21f - 0.02f * i, 0.02f, tip, hot, 7, 3, 1f, Kit.Still, 0.25f);
                }
            // 달리기 선수 머리띠와 번호표
            k.Band(44f, 55f, 0.05f, Cloth(0.98f, 0.98f, 1f));
            k.Band(48f, 51f, 0.075f, Cloth(0.20f, 0.42f, 0.95f));
            Eyes(k, 0.30f, 0.22f, V(0.24f, 0.31f, 0.16f), dark, new Color(0.25f, 0.80f, 0.35f), c, 16f, 14f);
            Brows(k, 0.30f, 0.60f, 0.20f, 0.06f, deep);
            // 혀를 내민 신난 입
            k.Decal(Kit.Mouth(-0.17f, 0.30f, 0.27f, 0.07f), 1.012f, Gum, Ink);
            k.Decal(Kit.Oval(0f, -0.185f, 0.21f, 0.045f), 1.03f, Tooth, 0.3f);
            k.Tube(new[] { k.On(0.06f, -0.33f, 1.0f), k.On(0.10f, -0.42f, 1.10f), k.On(0.13f, -0.56f, 1.12f) }, 0.10f, 0.09f, Tongue, Tongue, 8, 3, 0.45f);
            Arms(k, c, dark, false);
            for (int s = -1; s <= 1; s += 2)
            {
                float part = s < 0 ? Kit.FootL : Kit.FootR;
                Color shoe = new Color(0.16f, 0.36f, 0.95f, 1.6f), sole = new Color(1f, 1f, 1f, 1f);
                k.Tube(new[] { V(s * 0.36f, -0.80f, 0f), V(s * 0.40f, -1.05f, 0f) }, 0.13f, 0.11f, dark, dark, 7, 2, 1f, part);
                k.Ball(V(s * 0.40f, -1.14f, 0.02f), V(0.23f, 0.17f, 0.24f), shoe, part);
                k.Ball(V(s * 0.40f, -1.18f, -0.24f), V(0.22f, 0.14f, 0.26f), shoe, part);
                k.Ball(V(s * 0.40f, -1.28f, -0.11f), V(0.26f, 0.06f, 0.42f), sole, part, 0f, 8);
                k.Tube(new[] { V(s * 0.62f, -1.08f, 0.12f), V(s * 0.65f, -1.18f, -0.05f), V(s * 0.60f, -1.10f, -0.26f) }, 0.03f, 0.03f, sole, sole, 5, 2, 1f, part, 0.4f);
            }
        }

        static void Flyer(Kit k, Color c, Color dark, Color deep)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                // 큰 귀와 분홍 귓속
                k.Tube(new[] { V(s * 0.44f, 0.64f, 0f), V(s * 0.62f, 1.05f, 0.02f), V(s * 0.66f, 1.46f, 0.08f) }, 0.30f, 0.03f, c, dark, 9, 4, 0.45f);
                k.Tube(new[] { V(s * 0.46f, 0.74f, -0.09f), V(s * 0.61f, 1.05f, -0.09f), V(s * 0.65f, 1.32f, 0f) }, 0.18f, 0.02f, new Color(1f, 0.52f, 0.68f), new Color(0.9f, 0.35f, 0.6f), 8, 3, 0.4f);
                // 날개 막과 그 위의 뼈마디
                float part = s < 0 ? Kit.WingR : Kit.WingL;
                var root = Matrix4x4.TRS(V(s * 0.78f, 0.2f, 0.15f), Quaternion.identity, V(s * 1.15f, 1.25f, 1f));
                k.Paint(MeshFactory.Wing, root, p => Kit.Shine(Mix(Mix(c, Ink, 0.35f), new Color(1f, 0.35f, 0.62f), p.x * 0.55f), 0.8f), part);
                Vector3 At(float x, float y) => root.MultiplyPoint3x4(V(x, y, 0f));
                Vector3 wrist = At(0.55f, 0.55f);
                k.Tube(new[] { At(-0.1f, 0.05f), At(0.25f, 0.42f), wrist }, 0.085f, 0.06f, dark, dark, 6, 3, 1f, part);
                foreach (var e in new[] { At(1.3f, 0.35f), At(1.05f, -0.3f), At(0.6f, -0.4f), At(0.15f, -0.3f) }) k.Tube(new[] { wrist, Vector3.Lerp(wrist, e, 0.5f) + Vector3.up * 0.04f, e }, 0.055f, 0.02f, dark, dark, 5, 3, 1f, part);
                k.Tube(new[] { wrist, wrist + V(s * 0.02f, 0.14f, -0.04f), wrist + V(-s * 0.05f, 0.24f, -0.08f) }, 0.06f, 0.01f, Bone, Bone, 5, 2, 1f, part);
                // 대롱거리는 발
                k.Tube(new[] { V(s * 0.28f, -0.82f, 0f), V(s * 0.30f, -1.04f, -0.04f) }, 0.09f, 0.08f, dark, dark, 6, 2);
                for (int i = -1; i <= 1; i++) k.Tube(new[] { V(s * 0.30f, -1.05f, -0.04f), V(s * 0.30f + i * 0.09f, -1.13f, -0.16f), V(s * 0.30f + i * 0.11f, -1.24f, -0.18f) }, 0.055f, 0.01f, dark, Bone, 5, 2);
            }
            Eyes(k, 0.34f, 0.18f, V(0.29f, 0.32f, 0.17f), dark, new Color(1f, 0.30f, 0.34f), c, 14f, 15f);
            Brows(k, 0.34f, 0.57f, 0.22f, 0.06f, deep);
            k.Ball(k.On(0f, 0.00f, 1.0f), V(0.08f, 0.06f, 0.06f), deep);
            k.Decal(Kit.Mouth(-0.24f, 0.27f, 0.20f, 0.07f), 1.012f, Gum, Ink);
            for (int s = -1; s <= 1; s += 2) Fang(k, s * 0.15f, -0.215f, 0.055f, 0.18f, -1f);
        }

        static void Thrower(Kit k, Color c, Color dark, Color deep)
        {
            // 비스듬히 쓴 높은 모자
            var old = k.Root;
            k.Root = old * Matrix4x4.TRS(V(0.04f, 0.74f, 0.02f), Quaternion.Euler(6f, 0f, -10f), Vector3.one);
            var felt = Cloth(0.20f, 0.13f, 0.32f);
            k.Add(MeshFactory.TopHat, Matrix4x4.Scale(V(0.92f, 0.92f, 0.92f)), felt);
            k.Add(MeshFactory.Ring, V(0f, 0.20f, 0f), V(0.53f, 0.95f, 0.53f), new Color(0.86f, 0.16f, 0.24f, 0.6f));
            k.Box(V(0f, 0.20f, -0.60f), V(0.24f, 0.19f, 0.06f), Gold).Box(V(0f, 0.20f, -0.625f), V(0.13f, 0.09f, 0.06f), Ink);
            k.Tube(new[] { V(0.50f, 0.20f, 0.05f), V(0.74f, 0.52f, 0.12f), V(0.98f, 0.62f, 0.32f) }, 0.10f, 0.03f, new Color(1f, 0.36f, 0.30f, 0.4f), new Color(1f, 0.82f, 0.35f, 0.4f), 7, 4, 0.25f);
            k.Root = old;
            // 탄띠
            k.Band(112f, 124f, 0.045f, new Color(0.42f, 0.24f, 0.12f, 0.7f), 36, V(0f, 0f, 16f));
            var strap = Quaternion.Euler(0f, 0f, 16f);
            for (int i = -2; i <= 2; i++)
            {
                if (i == 0) continue;
                float a = i * 0.30f;
                var p = strap * V(Mathf.Sin(a) * 0.93f, -0.50f, -Mathf.Cos(a) * 0.93f);
                k.Ball(p * 1.0f, 0.085f, Gold, Kit.Still, 0f, 7);
            }
            Eyes(k, 0.32f, 0.22f, V(0.24f, 0.26f, 0.16f), dark, new Color(0.95f, 0.45f, 0.10f), c, 6f, 12f);
            // 외알 안경
            var lens = k.Socket(0.32f, 0.22f, Vector3.one, -0.10f);
            k.Add(MeshFactory.Ring, lens * Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(90f, 0f, 0f), V(0.30f, 0.34f, 0.32f)), Gold);
            k.Tube(new[] { k.On(0.56f, 0.10f, 1.09f), k.On(0.70f, -0.12f, 1.07f), k.On(0.74f, -0.36f, 1.04f) }, 0.018f, 0.018f, Gold, Gold, 5, 3);
            Brows(k, 0.32f, 0.53f, 0.22f, 0.07f, deep);
            k.Ball(k.On(0f, 0.02f, 1.03f), V(0.14f, 0.11f, 0.12f), Mix(c, new Color(1f, 0.4f, 0.35f), 0.35f), Kit.Still, 0f, 8);
            Grin(k, -0.24f, 0.24f, 0.16f, 0.05f, 4);
            // 말아 올린 콧수염
            for (int s = -1; s <= 1; s += 2)
                k.Tube(new[] { k.On(s * 0.03f, -0.12f, 1.06f), k.On(s * 0.24f, -0.19f, 1.09f), k.On(s * 0.44f, -0.12f, 1.09f), k.On(s * 0.50f, 0.02f, 1.07f), k.On(s * 0.42f, 0.05f, 1.09f) }, 0.085f, 0.02f, deep, deep, 7, 4);
            Arms(k, c, dark, true);
            Feet(k, new Color(0.30f, 0.17f, 0.10f, 1.4f), Ink);
        }

        // ---- 여럿이 같이 쓰는 부위 ----
        static void Eyes(Kit k, float x, float y, Vector3 size, Color rim, Color iris, Color lid, float open, float angry, bool slit = false, float glow = 0f)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                var socket = k.Socket(s * x, y, size);
                k.Eye(socket, rim, iris, new Vector2(s * -9f, -6f), 36f, slit, glow);
                k.Lid(socket, open, s * angry, Kit.Shine(lid, 1f));
            }
        }

        static void Brows(Kit k, float x, float y, float wide, float thick, Color color)
        {
            color.a = 0.5f;
            for (int s = -1; s <= 1; s += 2)
                k.Tube(new[] { k.On(s * (x - wide * 0.85f), y - 0.13f, 1.08f), k.On(s * x, y - 0.015f, 1.09f), k.On(s * (x + wide), y + 0.02f, 1.05f) }, thick, thick * 0.35f, color, color, 7, 4);
        }

        /// <summary>이를 드러낸 웃음.</summary>
        static void Grin(Kit k, float y, float w, float h, float curve, int teeth)
        {
            k.Decal(Kit.Mouth(y + 0.012f, w + 0.03f, h + 0.03f, curve), 1.010f, Ink);
            k.Decal(Kit.Mouth(y, w, h, curve), 1.016f, Gum);
            k.Decal(Kit.Oval(0f, y - h * 0.68f, w * 0.42f, h * 0.20f, 12), 1.022f, Tongue);
            for (int i = 0; i < teeth; i++)
            {
                float u = (i + 0.5f) / teeth * 2f - 1f, x = u * w * 0.86f;
                Fang(k, x, y + curve * u * u + 0.005f, w * 0.80f / teeth, Mathf.Abs(u) > 0.5f ? h * 0.62f : h * 0.36f, -1f);
            }
        }

        static void Fang(Kit k, float x, float y, float width, float length, float dir)
            => k.Tube(new[] { k.On(x, y, 1.0f), k.On(x, y + dir * length * 0.5f, 1.045f), k.On(x * 0.98f, y + dir * length, 1.03f) }, width, width * 0.12f, Tooth, Tooth, 6, 2, 0.7f, Kit.Still, 0.25f);

        static void Horns(Kit k, float x, float width, float height, float bend)
        {
            Color root = Mix(Bone, new Color(0.55f, 0.32f, 0.25f), 0.5f);
            for (int s = -1; s <= 1; s += 2)
                k.Tube(new[] { V(s * x, 0.72f, 0f), V(s * (x + bend), 0.72f + height * 0.45f, 0f), V(s * (x + bend * 0.75f), 0.72f + height, -0.10f) }, width, 0.015f, root, Bone, 9, 6, 1f, Kit.Still, 0f, 0.05f);
        }

        static void Tail(Kit k, Color c, Color dark)
        {
            k.Tube(new[] { V(0f, -0.60f, 0.78f), V(0.08f, -0.72f, 1.16f), V(0.20f, -0.45f, 1.42f), V(0.14f, -0.12f, 1.46f) }, 0.10f, 0.05f, c, dark, 7, 4);
            k.Tube(new[] { V(0.14f, -0.14f, 1.46f), V(0.12f, 0.02f, 1.46f), V(0.10f, 0.18f, 1.45f) }, 0.15f, 0.01f, dark, dark, 8, 2, 0.4f);
        }

        /// <summary>어깨에서 손까지. armed면 오른손을 들어 가시공을 받친다.</summary>
        static void Arms(Kit k, Color c, Color dark, bool armed, Color? cuff = null)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                bool hold = armed && s < 0;     // 통째로 돌리고 나면 -x가 오른쪽
                float part = hold ? Kit.Still : s < 0 ? Kit.ArmR : Kit.ArmL;
                Vector3 shoulder = V(s * 0.84f, -0.08f, -0.05f), elbow = hold ? V(s * 1.18f, -0.22f, -0.18f) : V(s * 1.12f, -0.30f, -0.05f), hand = hold ? V(s * 1.08f, 0.04f, -0.34f) : V(s * 1.14f, -0.54f, -0.26f);
                k.Tube(new[] { shoulder, elbow, hand }, 0.15f, 0.10f, c, Mix(c, dark, 0.7f), 8, 3, 1f, part);
                if (cuff.HasValue) k.Add(MeshFactory.Ring, Matrix4x4.TRS(Vector3.Lerp(elbow, hand, 0.68f), Quaternion.FromToRotation(Vector3.up, hand - elbow), V(0.135f, 0.8f, 0.135f)), cuff.Value, part);
                var turn = hold ? Quaternion.Euler(0f, 0f, 0f) : Quaternion.Euler(-155f, 0f, s * 8f);
                k.Hand(Matrix4x4.TRS(hand, turn, V((hold ? -s : s) * -0.155f, 0.155f, 0.155f)), Mix(c, dark, 0.7f), Bone, 0.55f, part);
            }
        }

        static void Feet(Kit k, Color boot, Color sole, Color? claws = null)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                float part = s < 0 ? Kit.FootL : Kit.FootR;
                k.Tube(new[] { V(s * 0.38f, -0.74f, 0f), V(s * 0.42f, -0.98f, 0f) }, 0.19f, 0.17f, boot, boot, 9, 2, 1f, part);
                k.Ball(V(s * 0.43f, -1.02f, -0.12f), V(0.27f, 0.17f, 0.36f), boot, part, 0f, 9);
                k.Ball(V(s * 0.43f, -1.13f, -0.12f), V(0.29f, 0.055f, 0.39f), sole, part, 0f, 7);
                for (int i = -1; i <= 1; i++)
                    k.Tube(new[] { V(s * 0.43f + i * 0.13f, -1.05f, -0.40f), V(s * 0.43f + i * 0.14f, -1.05f, -0.52f), V(s * 0.43f + i * 0.14f, -1.12f, -0.60f) }, 0.07f, 0.01f, claws ?? Bone, claws ?? Bone, 6, 2, 1f, part);
            }
        }
    }
}
