using System;
using UnityEngine;

namespace BalloonHero
{
    /// <summary>챕터 10개 × 악당 5종의 이름, 색, 생김새. 움직임과 세기는 종류(VillainKind)가 정하고 여기서는 겉모습만 정한다.</summary>
    public static partial class VillainShape
    {
        sealed class Look
        {
            public readonly string Name; public readonly Color Main; public readonly Color? Belly; public readonly Action<Kit, Color, Color, Color> Dress;
            public Look(string name, int main, Action<Kit, Color, Color, Color> dress, int belly = -1) { Name = name; Main = Rgb(main); Dress = dress; if (belly >= 0) Belly = Rgb(belly); }
        }

        // 순서는 VillainKind와 같다: 졸개, 날쌘돌이, 날개, 투척꾼, 대장
        static readonly Look[][] All =
        {
            new[] { new Look("무당벌레", 0xE8342E, Ladybug), new Look("들토끼", 0xC98F5A, Rabbit, 0xFFF0DC), new Look("꿀벌", 0xFFC21E, Bee), new Look("고슴도치", 0x9A6A44, Hedgehog, 0xF6DDB8), new Look("장수풍뎅이 대장", 0x7A3E1C, BeetleBoss) },
            new[] { new Look("꽃게", 0xF0522E, Crab, 0xFFD8B0), new Look("아기 상어", 0x4E86B8, Shark, 0xF4FAFF), new Look("갈매기", 0xF2F4F8, Gull), new Look("문어", 0xB04AC8, Octopus), new Look("해적 문어 선장", 0x2A8A8E, PirateBoss) },
            new[] { new Look("도둑", 0xE64068, Walker), new Look("길고양이", 0x5A5E78, Cat, 0xE4E6F0), new Look("드론", 0x3E6AE0, Drone), new Look("모자 신사", 0x38B26A, Thrower), new Look("로봇 대장", 0x7888A8, RobotBoss) },
            new[] { new Look("버섯 병사", 0xF0DCC0, MushroomWalker), new Look("숲 고블린", 0x5AA84A, Goblin), new Look("달빛 나방", 0x7A5AD0, Moth, 0xE8D8FF), new Look("버섯 마법사", 0x3EB0A0, MushroomMage), new Look("버섯 대왕", 0xE8CFB0, MushroomBoss) },
            new[] { new Look("눈사람", 0xEAF3FF, Snowman), new Look("펭귄", 0x2A3A5E, Penguin, 0xFFFFFF), new Look("눈올빼미", 0xDDE8F6, Owl, 0xFFFFFF), new Look("설인", 0x9CC8EC, Yeti, 0xE8F6FF), new Look("얼음 대왕", 0x3E9AE0, IceBoss) },
            new[] { new Look("미라", 0xE4D4AA, Mummy), new Look("전갈", 0xC8642A, Scorpion, 0xF0B070), new Look("독수리", 0x7A4E32, Vulture, 0xE8C8A0), new Look("선인장", 0x4EA452, Cactus), new Look("파라오", 0xC89048, PharaohBoss) },
            new[] { new Look("개구리", 0x6AB83A, Frog, 0xF0F0B0), new Look("악어", 0x4E7A3A, Crocodile, 0xD8D890), new Look("왕모기", 0x6A5A6E, Mosquito, 0xD87878), new Look("늪 마녀", 0x7AA860, Witch), new Look("늪 괴물", 0x46663A, SwampBoss) },
            new[] { new Look("용암 덩어리", 0x5A3A3E, LavaRock), new Look("불꽃 도깨비", 0xFF6B29, Runner), new Look("불새", 0xF2502A, Phoenix, 0xFFD060), new Look("화산 거북", 0x8A5040, VolcanoTurtle, 0xF0A860), new Look("용암 드래곤", 0xC22A1E, DragonBoss, 0xFFB050) },
            new[] { new Look("외계인", 0x62D86A, Alien), new Look("우주 로봇", 0xB8C4DC, SpaceBot), new Look("비행접시", 0x9A6AF0, Saucer), new Look("우주 비행사", 0xF0683E, Astronaut), new Look("별의 황제", 0x4A3AB8, StarBoss) },
            new[] { new Look("해골 병사", 0xEEE6D2, Skeleton), new Look("늑대인간", 0x5E4A5C, Werewolf, 0xB8A4B0), new Look("흡혈박쥐", 0x9E4DF2, Flyer), new Look("흑마법사", 0x4E8A9E, Warlock), new Look("대마왕", 0xCC1F42, DemonBoss) }
        };

        static Look Of(int chapter, VillainKind kind) => All[(chapter - 1) % All.Length][(int)kind];
        public static string NameOf(int chapter, VillainKind kind) => Of(chapter, kind).Name;
        public static Color MainColor(int chapter, VillainKind kind) => Kit.Shine(Of(chapter, kind).Main, 1f);

        public static Mesh Bake(int chapter, VillainKind kind, bool lite)
        {
            var look = Of(chapter, kind);
            Color c = Kit.Shine(look.Main, 1.5f), top = Mix(c, Kit.Shine(Color.white, 1.5f), 0.12f), low = Mix(c, Ink, 0.26f), dark = Mix(c, Ink, 0.45f), deep = Mix(c, Ink, 0.7f);
            var k = new Kit { Lite = lite, Root = Matrix4x4.Rotate(Quaternion.Euler(0f, 180f, 0f)) };
            switch (kind)
            {
                case VillainKind.Runner: k.Shape = a => 1f / Mathf.Sqrt(Sq(Mathf.Sin(a) / 0.86f) + Sq(Mathf.Cos(a) / 1.08f)); break;
                case VillainKind.Flyer: k.Shape = a => 0.93f + 0.05f * Mathf.Cos(a * 2f); break;
                default: k.Shape = a => 0.98f - 0.07f * Mathf.Cos(a) - 0.03f * Mathf.Cos(a * 2f); break;     // 아래가 묵직한 몸
            }
            bool boss = kind == VillainKind.Boss;
            k.Body(top, low, boss ? 26 : 16, boss ? 40 : 26);
            // 배는 가운데만 밝고 가장자리는 몸 색으로 번진다
            k.Decal(Kit.Oval(0f, -0.46f, 0.60f, 0.42f), 1.008f, look.Belly ?? Mix(c, Bone, 0.62f), Mix(top, low, 0.55f), 0f, look.Belly.HasValue ? 0.7f : 0.35f);
            for (int s = -1; s <= 1; s += 2) k.Decal(Kit.Oval(s * 0.62f, -0.10f, 0.17f, 0.11f, 12), 1.012f, Mix(c, new Color(1f, 0.25f, 0.30f), 0.6f), Mix(top, c, 0.6f));
            look.Dress(k, c, dark, deep);
            if (kind == VillainKind.Thrower || boss) Spike.AddShape(k, V(-1.05f, 0.35f, -0.35f), 1f / Villain.SizeOf(kind), Kit.Ammo);
            return k.Bake(look.Name);
        }

        static readonly Color[] Gems = { new Color(0.15f, 0.80f, 1f, 3f), new Color(1f, 0.25f, 0.40f, 3f), new Color(0.35f, 0.95f, 0.45f, 3f) };
        static readonly Color White = new Color(0.97f, 0.98f, 1f, 1f), Steel = new Color(0.62f, 0.68f, 0.80f, 3f), Snow = new Color(0.94f, 0.97f, 1f, 0.5f);

        /// <summary>졸개와 투척꾼에게 흔히 쓰는 얼굴.</summary>
        static void Face(Kit k, Color c, Color dark, Color deep, Color iris, bool grin = true, float angry = 16f, float x = 0.32f)
        {
            Eyes(k, x, 0.22f, V(0.25f, 0.28f, 0.16f), dark, iris, c, 5f, angry);
            Brows(k, x, 0.56f, 0.23f, 0.07f, deep);
            if (grin) Grin(k, -0.24f, 0.32f, 0.22f, 0.08f, 5);
        }

        // ================= 1. 초록 들판 =================
        static void Ladybug(Kit k, Color c, Color dark, Color deep)
        {
            Color black = new Color(0.08f, 0.07f, 0.11f, 2f);
            k.Band(0f, 40f, 0.03f, black);
            // 등딱지 가운데 줄과 점무늬
            for (int i = 0; i < 7; i++) { float a = (28f + i * 22f) * Mathf.Deg2Rad; k.Ball(V(0f, Mathf.Cos(a), Mathf.Sin(a)) * k.Shape(a), V(0.05f, 0.20f, 0.05f), black, Kit.Still, 0f, 6); }
            foreach (var p in new[] { V(0.55f, 0.35f, 0.75f), V(-0.55f, 0.35f, 0.75f), V(0.62f, -0.30f, 0.72f), V(-0.62f, -0.30f, 0.72f), V(0.95f, 0.18f, 0.20f), V(-0.95f, 0.18f, 0.20f) })
            {
                var d = p.normalized;
                k.Add(MeshFactory.Ball(8), Matrix4x4.TRS(d * k.Shape(Mathf.Acos(d.y)), Quaternion.FromToRotation(Vector3.up, d), V(0.20f, 0.035f, 0.20f)), black);
            }
            Antennae(k, black, black);
            Face(k, c, black, Ink, new Color(0.35f, 0.75f, 0.25f));
            Arms(k, black, Ink, false);
            Feet(k, black, Ink);
        }

        static void Rabbit(Kit k, Color c, Color dark, Color deep)
        {
            Ears(k, V(0.28f, 0.85f, 0.02f), V(0.40f, 1.45f, 0.10f), V(0.62f, 1.95f, 0.38f), 0.22f, 0.07f, c, Rgb(0xFFB0B8));
            Eyes(k, 0.32f, 0.24f, V(0.23f, 0.29f, 0.16f), dark, new Color(0.85f, 0.18f, 0.25f), c, 10f, 14f);
            Brows(k, 0.32f, 0.60f, 0.20f, 0.05f, deep);
            for (int s = -1; s <= 1; s += 2) k.Ball(k.On(s * 0.12f, -0.14f, 1.02f), V(0.16f, 0.12f, 0.10f), Rgb(0xFFF0DC), Kit.Still, 0f, 8);
            k.Ball(k.On(0f, -0.03f, 1.08f), V(0.08f, 0.06f, 0.06f), Rgb(0xF06A80, 2f), Kit.Still, 0f, 7);
            for (int s = -1; s <= 1; s += 2) k.Box(k.On(s * 0.055f, -0.30f, 1.03f), V(0.10f, 0.17f, 0.04f), Tooth);
            Whiskers(k, White);
            k.Ball(V(0f, -0.50f, 0.95f), 0.26f, Rgb(0xFFF6E8, 0.3f), Kit.Still, 0f, 8);
            Arms(k, c, dark, false);
            Feet(k, c, dark, Rgb(0xFFF0DC));
        }

        static void Bee(Kit k, Color c, Color dark, Color deep)
        {
            Color black = new Color(0.12f, 0.08f, 0.07f, 1.2f);
            Stripes(k, black, 100f, 126f, 150f);
            k.Tube(new[] { V(0f, -0.52f, 0.76f), V(0f, -0.70f, 1.10f), V(0f, -0.86f, 1.36f) }, 0.17f, 0.01f, black, black, 8, 3);
            Antennae(k, black, black);
            InsectWings(k, new Color(0.80f, 0.94f, 1f, 3f), new Color(1f, 1f, 1f, 3f), 0.34f, 0.25f);
            Face(k, c, black, black, new Color(0.45f, 0.25f, 0.10f), true, 18f);
            Dangle(k, black, black);
        }

        static void Hedgehog(Kit k, Color c, Color dark, Color deep)
        {
            Spines(k, 46, 0.085f, 0.42f, Rgb(0x4A2E1E), Rgb(0xF0DCB8));
            Ears(k, V(0.58f, 0.68f, -0.30f), V(0.70f, 0.84f, -0.32f), V(0.76f, 0.94f, -0.32f), 0.16f, 0.08f, c, Rgb(0xFFC0A8));
            k.Decal(Kit.Oval(0f, 0.12f, 0.62f, 0.50f, 24), 1.006f, Rgb(0xF6DDB8), Rgb(0xE8C090), 0f, 0.7f);
            Face(k, Rgb(0xE0B080), dark, deep, new Color(0.40f, 0.22f, 0.10f), true, 14f);
            k.Tube(new[] { k.On(0f, -0.04f, 0.95f), k.On(0f, -0.03f, 1.18f) }, 0.15f, 0.07f, Rgb(0xF0D0A0), Rgb(0xF0D0A0), 8, 2);
            k.Ball(k.On(0f, -0.02f, 1.24f), 0.085f, new Color(0.10f, 0.06f, 0.08f, 3f), Kit.Still, 0f, 8);
            Arms(k, c, dark, true);
            Feet(k, dark, deep);
        }

        static void BeetleBoss(Kit k, Color c, Color dark, Color deep)
        {
            Color shell = new Color(0.42f, 0.17f, 0.08f, 3.4f), edge = new Color(0.16f, 0.07f, 0.05f, 3f);
            Shell(k, shell, edge, new Color(0.56f, 0.24f, 0.10f, 3.4f));
            // 끝이 갈라진 커다란 뿔
            k.Tube(new[] { V(0f, 0.74f, -0.42f), V(0f, 1.18f, -0.86f), V(0f, 1.66f, -0.98f), V(0f, 2.02f, -0.80f) }, 0.24f, 0.12f, edge, shell, 12, 7);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Tube(new[] { V(0f, 1.96f, -0.84f), V(s * 0.22f, 2.18f, -0.86f), V(s * 0.46f, 2.22f, -1.0f) }, 0.12f, 0.02f, shell, shell, 8, 4);
                k.Tube(new[] { V(s * 0.50f, 0.74f, -0.05f), V(s * 0.72f, 1.06f, -0.20f), V(s * 0.70f, 1.36f, -0.48f) }, 0.17f, 0.02f, edge, shell, 9, 5);
            }
            Crown(k, Gold, Rgb(0x3E8E2E, 0.4f), Gems, 0.78f, 0.86f);
            Pads(k, shell, Gold);
            BossFace(k, edge, new Color(1f, 0.72f, 0.05f), dark);
            BossMouth(k, true);
            Belt(k, Rgb(0x3A6A24, 0.7f), Gold, false);
            Arms(k, edge, Ink, true, Gold);
            Feet(k, edge, Ink, Bone);
        }

        // ================= 2. 노을 해변 =================
        static void Crab(Kit k, Color c, Color dark, Color deep)
        {
            // 자루 끝에 달린 눈
            for (int s = -1; s <= 1; s += 2) k.Tube(new[] { V(s * 0.30f, 0.80f, -0.25f), V(s * 0.36f, 1.12f, -0.34f) }, 0.10f, 0.10f, c, c, 8, 2);
            for (int s = -1; s <= 1; s += 2)
            {
                var socket = Matrix4x4.TRS(V(s * 0.37f, 1.30f, -0.38f), Quaternion.identity, V(0.25f, 0.27f, 0.24f));
                k.Eye(socket, c, new Color(0.10f, 0.35f, 0.60f), new Vector2(s * -8f, -6f), 38f);
                k.Lid(socket, 12f, s * 18f, c);
            }
            Grin(k, 0.10f, 0.44f, 0.34f, 0.10f, 6);
            Spots(k, Mix(c, Color.white, 0.45f), 0.07f, 0f, 0.52f, 0.52f, -0.48f, 0.56f, 0.30f, 0.66f, -0.66f, 0.36f);
            Pincers(k, c, Rgb(0xFFF0D8), 1.25f);
            SideLegs(k, c, deep);
        }

        static void Shark(Kit k, Color c, Color dark, Color deep)
        {
            Leaf(k, V(0f, 0.72f, 0.30f), V(0f, 1.62f, 0.78f), 0.34f, 0.07f, Vector3.right, c, dark);
            Leaf(k, V(0f, -0.25f, 0.85f), V(0f, 0.55f, 1.62f), 0.20f, 0.06f, Vector3.right, c, dark);
            Leaf(k, V(0f, -0.25f, 0.85f), V(0f, -0.72f, 1.42f), 0.16f, 0.06f, Vector3.right, c, dark);
            for (int s = -1; s <= 1; s += 2)
            {
                Leaf(k, V(s * 0.72f, -0.22f, 0f), V(s * 1.42f, -0.62f, 0.22f), 0.24f, 0.06f, Vector3.up, c, dark, s < 0 ? Kit.ArmR : Kit.ArmL);
                for (int i = 0; i < 3; i++) k.Tube(new[] { k.On(s * (0.74f + i * 0.055f), 0.05f, 1.01f), k.On(s * (0.74f + i * 0.055f), -0.22f, 1.01f) }, 0.022f, 0.022f, deep, deep, 5, 2);
            }
            k.Tube(new[] { k.On(0f, 0.36f, 0.80f), k.On(0f, 0.24f, 1.26f) }, 0.34f, 0.10f, c, c, 12, 4, 1.2f);
            Eyes(k, 0.42f, 0.26f, V(0.19f, 0.23f, 0.15f), dark, new Color(0.10f, 0.12f, 0.20f), c, 6f, 24f);
            Brows(k, 0.42f, 0.54f, 0.18f, 0.06f, deep);
            k.Decal(Kit.Mouth(-0.08f, 0.50f, 0.42f, -0.10f), 1.012f, Gum, Ink);
            for (int i = -4; i <= 4; i++) { Fang(k, i * 0.105f, -0.09f - 0.10f * Sq(i / 4.4f), 0.055f, 0.13f, -1f); if (Mathf.Abs(i) < 4) Fang(k, i * 0.10f + 0.03f, -0.46f + 0.16f * Sq(i / 4f), 0.045f, 0.10f, 1f); }
            Feet(k, dark, deep, White);
        }

        static void Gull(Kit k, Color c, Color dark, Color deep)
        {
            Color grey = Rgb(0x8A98B0), black = Rgb(0x23283A);
            FeatherWings(k, White, black);
            for (int i = -1; i <= 1; i++) Leaf(k, V(0f, -0.35f, 0.78f), V(i * 0.32f, -0.52f, 1.42f), 0.15f, 0.05f, Vector3.up, White, grey);
            for (int i = 0; i < 3; i++) k.Tube(new[] { V(0f, 0.86f, -0.05f + i * 0.12f), V(0.04f, 1.12f, 0.08f + i * 0.16f) }, 0.08f, 0.01f, White, grey, 6, 2);
            Eyes(k, 0.34f, 0.24f, V(0.25f, 0.27f, 0.16f), grey, new Color(1f, 0.72f, 0.10f), White, 6f, 20f);
            Brows(k, 0.34f, 0.56f, 0.22f, 0.06f, black);
            Beak(k, -0.04f, 0.20f, 0.72f, Rgb(0xFF9A1E, 2f), Rgb(0xE07A10, 2f), true);
            Dangle(k, Rgb(0xFF9A1E), Rgb(0xFF9A1E));
        }

        static void Octopus(Kit k, Color c, Color dark, Color deep)
        {
            Tentacles(k, c, Rgb(0xFFC8E8));
            Spots(k, Mix(c, Color.white, 0.4f), 0.09f, 0f, 0.12f, 0.80f, -0.30f, 0.76f, 0.52f, 0.66f, -0.62f, 0.52f);
            Face(k, c, dark, deep, new Color(1f, 0.75f, 0.15f), false);
            // 먹물을 뿜는 주둥이
            k.Tube(new[] { k.On(0f, -0.20f, 0.94f), k.On(0f, -0.20f, 1.24f) }, 0.15f, 0.17f, c, Mix(c, Color.white, 0.25f), 10, 2);
            k.Ball(k.On(0f, -0.20f, 1.35f), V(0.12f, 0.12f, 0.05f), Ink, Kit.Still, 0f, 8);
            // 조개껍데기 투구
            for (int i = -2; i <= 2; i++) Leaf(k, V(0f, 0.72f, 0.05f), V(i * 0.32f, 1.30f - 0.07f * i * i, 0.02f), 0.16f, 0.12f, Vector3.forward, Rgb(0xFFD0B0, 2f), Rgb(0xFF8A7A, 2f));
            Arms(k, c, dark, true);
        }

        static void PirateBoss(Kit k, Color c, Color dark, Color deep)
        {
            Tentacles(k, c, Rgb(0xC8FFE8));
            Mantle(k, Cloth(0.42f, 0.07f, 0.12f), Gold, null);
            // 해적 선장 모자
            var felt = Cloth(0.10f, 0.08f, 0.14f);
            k.Ball(V(0f, 0.86f, 0.05f), V(0.66f, 0.46f, 0.56f), felt, Kit.Still, 0f, 12);
            Leaf(k, V(-1.12f, 0.90f, -0.18f), V(1.12f, 0.90f, -0.18f), 0.58f, 0.13f, V(0f, 0.25f, -1f), felt, felt, Kit.Still, 0f, 14);
            k.Tube(new[] { V(-1.08f, 0.98f, -0.24f), V(-0.55f, 1.34f, -0.36f), V(0f, 1.48f, -0.40f), V(0.55f, 1.34f, -0.36f), V(1.08f, 0.98f, -0.24f) }, 0.055f, 0.055f, Gold, Gold, 7, 6);
            k.Ball(V(0f, 1.12f, -0.36f), V(0.19f, 0.18f, 0.08f), Bone, Kit.Still, 0.2f, 9).Box(V(0f, 0.95f, -0.36f), V(0.17f, 0.09f, 0.10f), Bone);
            for (int s = -1; s <= 1; s += 2) { k.Ball(V(s * 0.075f, 1.12f, -0.44f), 0.05f, Ink, Kit.Still, 0f, 6); k.Tube(new[] { V(-s * 0.30f, 0.86f, -0.34f), V(s * 0.30f, 1.02f, -0.36f) }, 0.035f, 0.035f, Bone, Bone, 5, 1); }
            BossFace(k, deep, new Color(1f, 0.62f, 0.05f), dark);
            // 안대
            k.Ball(k.On(0.31f, 0.25f, 1.10f), V(0.27f, 0.25f, 0.13f), Ink, Kit.Still, 0f, 10);
            k.Band(66f, 70f, 0.05f, Ink, 40, V(0f, 0f, -14f));
            BossMouth(k, false);
            // 문어 다리 수염
            for (int i = -3; i <= 3; i++) k.Tube(new[] { k.On(i * 0.11f, -0.52f, 1.02f), k.On(i * 0.15f, -0.72f, 1.22f), k.On(i * 0.20f, -0.84f, 1.10f) + V(0f, -0.12f - 0.05f * (i & 1), 0f) }, 0.10f, 0.03f, c, Mix(c, Color.white, 0.3f), 7, 3);
            Belt(k, Rgb(0x3A2014, 0.9f), Gold, true);
            Arms(k, c, dark, true, Gold);
        }

        // ================= 3. 밤의 도시 =================
        static void Cat(Kit k, Color c, Color dark, Color deep)
        {
            Ears(k, V(0.46f, 0.72f, -0.02f), V(0.58f, 1.02f, 0f), V(0.66f, 1.34f, 0.04f), 0.27f, 0.02f, c, Rgb(0xFF9AB0));
            Stripes(k, deep, 24f, 40f);
            Eyes(k, 0.32f, 0.22f, V(0.26f, 0.28f, 0.16f), dark, new Color(0.55f, 1f, 0.30f), c, 10f, 18f, true, 0.5f);
            for (int s = -1; s <= 1; s += 2) k.Ball(k.On(s * 0.11f, -0.16f, 1.02f), V(0.15f, 0.11f, 0.10f), White, Kit.Still, 0f, 8);
            k.Ball(k.On(0f, -0.06f, 1.08f), V(0.07f, 0.05f, 0.05f), Rgb(0xFF6A8A, 2f), Kit.Still, 0f, 6);
            for (int s = -1; s <= 1; s += 2) Fang(k, s * 0.10f, -0.26f, 0.05f, 0.14f, -1f);
            Whiskers(k, White);
            // 방울 목걸이와 긴 꼬리
            k.Band(108f, 116f, 0.05f, Rgb(0xE8304A, 1.5f));
            k.Ball(k.On(0f, -0.40f, 1.10f), 0.11f, Gold, Kit.Still, 0f, 9);
            k.Tube(new[] { V(0f, -0.55f, 0.72f), V(0.10f, -0.45f, 1.20f), V(0.28f, 0.10f, 1.42f), V(0.12f, 0.62f, 1.36f), V(-0.12f, 0.88f, 1.46f) }, 0.12f, 0.07f, c, deep, 8, 5);
            Arms(k, c, White, false);
            Feet(k, c, dark, White);
        }

        static void Drone(Kit k, Color c, Color dark, Color deep)
        {
            k.Band(84f, 98f, 0.05f, Steel);
            // 네 귀퉁이의 프로펠러
            for (int s = -1; s <= 1; s += 2)
                for (int z = -1; z <= 1; z += 2)
                {
                    Vector3 h = V(s * 1.12f, 0.62f, z * 0.58f);
                    k.Tube(new[] { V(s * 0.62f, 0.25f, z * 0.34f), h }, 0.09f, 0.08f, dark, dark, 7, 1);
                    k.Post(h, 0.12f, 0.09f, 0.18f, Steel, 9);
                    k.Add(MeshFactory.Ring, h + V(0f, 0.18f, 0f), V(0.46f, 0.42f, 0.46f), dark);
                    for (int i = 0; i < 3; i++) { float a = i * 2.094f + s + z; Leaf(k, h + V(0f, 0.2f, 0f), h + V(Mathf.Cos(a) * 0.42f, 0.2f, Mathf.Sin(a) * 0.42f), 0.08f, 0.02f, Vector3.up, Steel, White); }
                }
            // 외눈 카메라
            var lens = k.Socket(0f, 0.12f, Vector3.one * 0.46f, 0.12f);
            k.Add(MeshFactory.Ring, lens * Matrix4x4.TRS(V(0f, 0f, -0.35f), Quaternion.Euler(90f, 0f, 0f), V(1.05f, 1.6f, 1.05f)), Steel);
            k.Eye(lens, Ink, new Color(1f, 0.18f, 0.22f), new Vector2(0f, -4f), 44f, false, 0.8f);
            k.Lid(lens, 14f, 0f, dark);
            Spots(k, new Color(0.3f, 1f, 0.6f), 0.045f, 1f, -0.22f, -0.52f, 0f, -0.56f, 0.22f, -0.52f);
            k.Tube(new[] { V(0f, 0.92f, 0.1f), V(0f, 1.36f, 0.16f) }, 0.035f, 0.02f, Steel, Steel, 5, 1);
            k.Ball(V(0f, 1.40f, 0.16f), 0.08f, new Color(1f, 0.25f, 0.2f), Kit.Still, 1f, 7);
        }

        static void RobotBoss(Kit k, Color c, Color dark, Color deep)
        {
            Color neon = new Color(0.15f, 0.95f, 1f), pink = new Color(1f, 0.25f, 0.65f);
            Stripes(k, Mix(Steel, Ink, 0.35f), 40f, 92f);
            for (int i = 0; i < 14; i++) { float a = i * 0.4488f; k.Ball(V(Mathf.Sin(a) * 1.02f, -0.02f, Mathf.Cos(a) * 1.02f), 0.05f, Steel, Kit.Still, 0f, 6); }
            // 네온 바이저 눈
            k.Decal(Kit.Oval(0f, 0.24f, 0.74f, 0.27f, 28), 1.03f, new Color(0.03f, 0.04f, 0.10f, 3f));
            for (int s = -1; s <= 1; s += 2)
            {
                k.Tube(new[] { k.On(s * 0.12f, 0.16f, 1.05f), k.On(s * 0.34f, 0.24f, 1.05f), k.On(s * 0.56f, 0.38f, 1.05f) }, 0.075f, 0.055f, pink, pink, 7, 3, 1f, Kit.Still, 1f);
                // 귀처럼 솟은 안테나와 어깨의 굴뚝
                k.Post(V(s * 0.92f, 0.36f, 0f), 0.17f, 0.17f, 0.26f, Steel, 10, V(0f, 0f, -s * 70f));
                k.Tube(new[] { V(s * 1.10f, 0.44f, 0f), V(s * 1.30f, 1.30f, 0.05f) }, 0.05f, 0.03f, Steel, Steel, 6, 1);
                k.Ball(V(s * 1.31f, 1.36f, 0.05f), 0.11f, neon, Kit.Still, 1f, 8);
                k.Post(V(s * 0.42f, 0.52f, 0.72f), 0.15f, 0.17f, 0.80f, dark, 10, V(12f, 0f, 0f));
                k.Ball(V(s * 0.42f, 1.32f, 0.89f), V(0.14f, 0.05f, 0.14f), new Color(1f, 0.55f, 0.15f), Kit.Still, 1f, 7);
            }
            // 스피커 입
            k.Decal(Kit.Oval(0f, -0.30f, 0.44f, 0.17f, 24), 1.02f, Ink);
            for (int i = -4; i <= 4; i++) k.Tube(new[] { k.On(i * 0.085f, -0.21f + 0.006f * i * i, 1.04f), k.On(i * 0.085f, -0.39f - 0.006f * -i * i, 1.04f) }, 0.022f, 0.022f, neon, neon, 5, 1, 1f, Kit.Still, 0.9f);
            // 사이렌 왕관
            Crown(k, Gold, new Color(1f, 0.15f, 0.2f, 3f), new[] { neon, pink }, 0.80f, 0.9f);
            Pads(k, Mix(Steel, Ink, 0.4f), Gold);
            k.Decal(Kit.Oval(0f, -0.66f, 0.17f, 0.15f, 18), 1.04f, White, neon, 1f);
            Arms(k, Steel, dark, true, neon);
            Feet(k, dark, Ink, Steel);
        }

        // ================= 4. 버섯 숲 =================
        static void MushroomWalker(Kit k, Color c, Color dark, Color deep)
        {
            MushroomCap(k, V(0f, 0.52f, 0.05f), 1.28f, 0.92f, Rgb(0xE8487A), Rgb(0xFFF6E0), Rgb(0xF6D8C8), 0.3f);
            Eyes(k, 0.31f, 0.12f, V(0.24f, 0.27f, 0.16f), dark, new Color(0.60f, 0.25f, 0.85f), c, 4f, 18f);
            Grin(k, -0.30f, 0.32f, 0.22f, 0.08f, 5);
            Arms(k, c, dark, false);
            Feet(k, Rgb(0x8A5A3E), Ink, Rgb(0x7CFFD8));
        }

        static void Goblin(Kit k, Color c, Color dark, Color deep)
        {
            Ears(k, V(0.74f, 0.28f, 0f), V(1.18f, 0.46f, 0.06f), V(1.66f, 0.78f, 0.20f), 0.22f, 0.01f, c, Rgb(0xF0A090));
            // 나뭇잎 모자
            for (int i = 0; i < 6; i++) { float a = i * 1.047f + 0.5f; Leaf(k, V(0f, 1.05f, 0f), V(Mathf.Sin(a) * 0.86f, 0.60f, Mathf.Cos(a) * 0.80f), 0.30f, 0.05f, Vector3.up, Rgb(0x2E7A3E), Rgb(0x9ADA5A)); }
            k.Tube(new[] { V(0f, 1.0f, 0f), V(0.05f, 1.30f, 0.05f), V(0.22f, 1.46f, 0.10f) }, 0.07f, 0.04f, Rgb(0x6A4A2A), Rgb(0x6A4A2A), 6, 3);
            Eyes(k, 0.31f, 0.18f, V(0.25f, 0.24f, 0.16f), dark, new Color(1f, 0.85f, 0.15f), c, 4f, 22f, true, 0.4f);
            k.Tube(new[] { k.On(0f, 0.06f, 0.95f), k.On(0f, -0.02f, 1.34f), k.On(0f, -0.12f, 1.46f) }, 0.13f, 0.07f, c, Mix(c, Rgb(0xFF6A5A), 0.5f), 9, 3);
            Grin(k, -0.26f, 0.38f, 0.20f, 0.12f, 6);
            Belt(k, Rgb(0x6A4428, 0.7f), Gold, false);
            Arms(k, c, dark, false);
            Feet(k, Rgb(0x6A4428), Ink);
        }

        static void Moth(Kit k, Color c, Color dark, Color deep)
        {
            InsectWings(k, Rgb(0x8A5AE8), Rgb(0x7CFFE0), 0.62f, 0.3f, Rgb(0xFFF0A0));
            for (int i = 0; i < 12; i++) { float a = i * 0.5236f; k.Ball(V(Mathf.Sin(a) * 0.78f, -0.36f, -Mathf.Cos(a) * 0.78f), 0.20f, Rgb(0xF0E4FF, 0.2f), Kit.Still, 0f, 6); }
            // 깃털 더듬이
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 5; i++)
                {
                    float u = i / 4f;
                    Vector3 p = V(s * (0.24f + 0.42f * u), 0.86f + 0.62f * u, -0.18f - 0.10f * u);
                    Leaf(k, p, p + V(s * 0.24f, 0.05f, -0.02f), 0.06f, 0.03f, Vector3.forward, Rgb(0xF0E4FF), Rgb(0x7CFFE0), Kit.Still, 0.3f, 5);
                    Leaf(k, p, p + V(-s * 0.06f, 0.24f, -0.02f), 0.06f, 0.03f, Vector3.forward, Rgb(0xF0E4FF), Rgb(0x7CFFE0), Kit.Still, 0.3f, 5);
                }
            Eyes(k, 0.35f, 0.20f, V(0.29f, 0.33f, 0.17f), dark, new Color(0.30f, 1f, 0.85f), c, 16f, 12f, false, 0.5f);
            Brows(k, 0.35f, 0.58f, 0.20f, 0.05f, deep);
            Grin(k, -0.24f, 0.18f, 0.13f, 0.05f, 3);
            Dangle(k, dark, dark);
        }

        static void MushroomMage(Kit k, Color c, Color dark, Color deep)
        {
            PointHat(k, Rgb(0x5A2E9E, 0.4f), Rgb(0x7CFFD8), Rgb(0xFFE07A), true, 0.8f);
            // 모자챙 위에 돋은 작은 버섯들
            foreach (var p in new[] { V(-0.66f, 0.74f, -0.42f), V(0.74f, 0.66f, -0.20f), V(-0.50f, 0.76f, 0.60f) })
            {
                k.Post(p, 0.07f, 0.05f, 0.18f, Rgb(0xF2E2D0), 6);
                k.Ball(p + V(0f, 0.20f, 0f), V(0.17f, 0.12f, 0.17f), Rgb(0x5AE0FF), Kit.Still, 0.7f, 8);
            }
            Face(k, c, dark, deep, new Color(1f, 0.55f, 0.95f), false, 12f);
            // 이끼 수염
            for (int i = -3; i <= 3; i++) k.Tube(new[] { k.On(i * 0.12f, -0.16f, 1.02f), k.On(i * 0.13f, -0.42f, 1.14f), k.On(i * 0.09f, -0.72f + 0.05f * i * i, 1.16f) }, 0.11f, 0.02f, Rgb(0xD8F0D0, 0.4f), Rgb(0x8ADAA0, 0.4f), 7, 3);
            Arms(k, c, dark, true);
            Feet(k, Rgb(0x5A2E9E), Ink, Rgb(0xFFE07A));
        }

        static void MushroomBoss(Kit k, Color c, Color dark, Color deep)
        {
            MushroomCap(k, V(0f, 0.62f, 0.08f), 1.62f, 1.02f, Rgb(0xC0248E), Rgb(0x8AFFE0), Rgb(0xF6C8D8), 0.75f);
            Crown(k, Gold, Rgb(0x5A2E9E, 0.4f), Gems, 1.56f, 0.82f);
            // 어깨와 등에 돋은 새끼 버섯
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 3; i++)
                {
                    Vector3 p = V(s * (0.92f - 0.16f * i), 0.10f - 0.24f * i, 0.30f + 0.26f * i), d = p.normalized;
                    float w = 0.34f - 0.05f * i;
                    k.Tube(new[] { p, p + d * 0.26f }, 0.10f, 0.08f, c, c, 7, 1);
                    k.Add(MeshFactory.Ball(k.Lite ? 5 : 8), Matrix4x4.TRS(p + d * 0.28f, Quaternion.FromToRotation(Vector3.up, d), V(w, w * 0.55f, w)), i % 2 == 0 ? Rgb(0x5A7CF0) : Rgb(0xF09A3A), Kit.Still, 0.25f);
                }
            Eyes(k, 0.31f, 0.14f, V(0.23f, 0.22f, 0.15f), deep, new Color(0.40f, 1f, 0.75f), dark, -2f, 22f, true, 0.7f);
            BossMouth(k, true);
            for (int i = -4; i <= 4; i++) k.Tube(new[] { k.On(i * 0.12f, -0.58f, 1.0f), k.On(i * 0.14f, -0.78f, 1.16f) }, 0.09f, 0.02f, Rgb(0x6AB88A, 0.3f), Rgb(0x3E7A5A, 0.3f), 6, 2);
            Arms(k, c, dark, true, Gold);
            Feet(k, Rgb(0x7A4A34), Ink, Rgb(0x8AFFE0));
        }

        // ================= 5. 얼음 나라 =================
        static void Snowman(Kit k, Color c, Color dark, Color deep)
        {
            Color coal = new Color(0.10f, 0.11f, 0.16f, 1.6f);
            Scarf(k, Rgb(0xE03A4E, 0.3f), Rgb(0xFFFFFF, 0.3f));
            // 양동이 모자
            k.Post(V(0f, 0.74f, 0.02f), 0.58f, 0.42f, 0.66f, Rgb(0x3E6AC0, 2f), 16, V(0f, 0f, 8f));
            k.Add(MeshFactory.Ring, Matrix4x4.TRS(V(0f, 0.77f, 0.02f), Quaternion.Euler(0f, 0f, 8f), V(0.60f, 0.8f, 0.60f)), Gold);
            Eyes(k, 0.31f, 0.24f, V(0.23f, 0.26f, 0.16f), Rgb(0x8AA8D0), new Color(0.15f, 0.40f, 0.80f), Rgb(0xC8DCF4), 4f, 20f);
            Brows(k, 0.31f, 0.56f, 0.22f, 0.07f, coal);
            k.Tube(new[] { k.On(0f, 0.02f, 0.95f), k.On(0f, 0f, 1.35f), k.On(0f, -0.04f, 1.72f) }, 0.14f, 0.015f, Rgb(0xFF8A2E), Rgb(0xFFA04E), 10, 5, 1f, Kit.Still, 0f, 0.04f);
            for (int i = -3; i <= 3; i++) k.Ball(k.On(i * 0.10f, -0.32f + 0.012f * i * i, 1.02f), 0.05f, coal, Kit.Still, 0f, 6);
            for (int i = 0; i < 2; i++) k.Ball(k.On(0f, -0.56f - 0.2f * i, 1.02f), 0.075f, coal, Kit.Still, 0f, 7);
            // 나뭇가지 팔
            for (int s = -1; s <= 1; s += 2)
            {
                float part = s < 0 ? Kit.ArmR : Kit.ArmL;
                Color bark = Rgb(0x6A4428, 0.4f);
                Vector3 h = V(s * 1.42f, 0.02f, -0.36f);
                k.Tube(new[] { V(s * 0.84f, -0.08f, -0.05f), V(s * 1.16f, -0.18f, -0.18f), h }, 0.07f, 0.05f, bark, bark, 6, 3, 1f, part);
                for (int i = -1; i <= 1; i++) k.Tube(new[] { h, h + V(s * (0.12f + 0.05f * i), 0.24f, i * 0.14f - 0.05f) }, 0.04f, 0.015f, bark, bark, 5, 1, 1f, part);
            }
            Feet(k, Snow, Rgb(0xB8CCE8), Snow);
        }

        static void Penguin(Kit k, Color c, Color dark, Color deep)
        {
            k.Decal(Kit.Oval(0f, -0.14f, 0.66f, 0.72f, 28), 1.010f, White, White);
            k.Decal(Kit.Oval(0f, 0.62f, 0.13f, 0.30f, 14), 1.014f, c, c);
            Eyes(k, 0.29f, 0.24f, V(0.21f, 0.26f, 0.15f), White, new Color(0.15f, 0.45f, 0.85f), c, 8f, 18f);
            Brows(k, 0.29f, 0.56f, 0.20f, 0.06f, Rgb(0xFFD23E));
            Beak(k, -0.02f, 0.17f, 0.50f, Rgb(0xFF9A1E, 2f), Rgb(0xE0701A, 2f));
            for (int s = -1; s <= 1; s += 2) Leaf(k, V(s * 0.72f, 0.10f, 0f), V(s * 1.34f, -0.62f, 0.10f), 0.24f, 0.08f, V(s, 0.8f, 0f), c, dark, s < 0 ? Kit.ArmR : Kit.ArmL);
            for (int i = -1; i <= 1; i++) k.Tube(new[] { V(i * 0.05f, 1.0f, 0f), V(i * 0.14f, 1.32f, 0.10f), V(i * 0.26f, 1.42f, 0.34f) }, 0.07f, 0.01f, Rgb(0xFFD23E), Rgb(0xFF9A1E), 6, 3);
            Scarf(k, Rgb(0x2EB0C8, 0.3f), Rgb(0x9AF0FF, 0.3f));
            Feet(k, Rgb(0xFF9A1E), Rgb(0xC86A10), Rgb(0xFFC060));
        }

        static void Owl(Kit k, Color c, Color dark, Color deep)
        {
            FeatherWings(k, White, Rgb(0x8AA8D0));
            Ears(k, V(0.50f, 0.68f, -0.10f), V(0.68f, 0.98f, -0.10f), V(0.86f, 1.26f, -0.02f), 0.20f, 0.01f, White, Rgb(0x8AA8D0));
            for (int s = -1; s <= 1; s += 2) k.Decal(Kit.Oval(s * 0.32f, 0.20f, 0.36f, 0.40f, 22), 1.012f, White, Rgb(0xA8C0E0));
            Eyes(k, 0.32f, 0.20f, V(0.29f, 0.31f, 0.17f), Rgb(0x6A88B8), new Color(1f, 0.78f, 0.10f), Rgb(0xC0D4EE), 12f, 20f, false, 0.4f);
            Beak(k, -0.04f, 0.12f, 0.34f, Rgb(0xFFB43E, 2f), Rgb(0xE08A1E, 2f), true);
            Spots(k, Rgb(0x9AB4D8), 0.05f, 0f, -0.28f, -0.42f, 0f, -0.38f, 0.28f, -0.42f, -0.15f, -0.58f, 0.15f, -0.58f, 0f, -0.74f);
            Dangle(k, Rgb(0xFFB43E), Ink);
        }

        static void Yeti(Kit k, Color c, Color dark, Color deep)
        {
            Spines(k, 58, 0.15f, 0.30f, c, Snow, 0f);
            k.Decal(Kit.Oval(0f, 0.10f, 0.60f, 0.46f, 24), 1.010f, Rgb(0x5E8AC0), Rgb(0x7AA8DC), 0f, 0.7f);
            Horns(k, 0.52f, 0.15f, 0.46f, 0.22f);
            Face(k, Rgb(0x5E8AC0), dark, deep, new Color(0.65f, 1f, 1f), false, 16f);
            k.Decal(Kit.Mouth(-0.18f, 0.40f, 0.30f, 0.06f), 1.016f, Gum, Ink);
            for (int s = -1; s <= 1; s += 2) { Fang(k, s * 0.26f, -0.40f, 0.075f, 0.24f, 1f); Fang(k, s * 0.10f, -0.18f, 0.05f, 0.10f, -1f); }
            Arms(k, c, Snow, true);
            Feet(k, c, dark, Rgb(0x3E5A88));
        }

        static void IceBoss(Kit k, Color c, Color dark, Color deep)
        {
            Color ice = new Color(0.55f, 0.88f, 1f, 4f), frost = new Color(0.94f, 0.99f, 1f, 4f);
            Mantle(k, Cloth(0.10f, 0.24f, 0.58f), Snow, Snow);
            SpikeCrown(k, 12, 0.95f, ice, frost, 0.45f);
            k.Add(MeshFactory.Ring, V(0f, 0.80f, 0f), V(0.52f, 0.9f, 0.52f), Steel);
            Pads(k, ice, frost, 0.35f);
            BossFace(k, deep, new Color(0.60f, 1f, 1f), dark, false);
            BossMouth(k, false);
            // 고드름 수염
            for (int i = -4; i <= 4; i++)
            {
                float len = 0.62f - 0.09f * Mathf.Abs(i);
                Vector3 a = k.On(i * 0.12f, -0.52f + 0.02f * i * i, 1.02f);
                k.Tube(new[] { a, a + V(i * 0.01f, -len * 0.5f, -0.12f), a + V(i * 0.01f, -len, -0.10f) }, 0.11f, 0.01f, Snow, ice, 7, 3, 1f, Kit.Still, 0.2f);
            }
            for (int s = -1; s <= 1; s += 2) k.Tube(new[] { k.On(s * 0.03f, -0.12f, 1.06f), k.On(s * 0.32f, -0.20f, 1.12f), k.On(s * 0.60f, -0.36f, 1.12f) }, 0.12f, 0.01f, Snow, frost, 8, 4);
            Arms(k, c, frost, true, Steel);
            Feet(k, dark, Ink, frost);
        }

        // ================= 6. 사막 유적 =================
        static void Mummy(Kit k, Color c, Color dark, Color deep)
        {
            // 엇갈려 감긴 붕대. 눈 자리는 비워 둔다
            Color a = Rgb(0xF2E6C4, 0.25f), b = Rgb(0xD0BC8C, 0.25f);
            float[] at = { 14f, 27f, 40f, 52f, 96f, 108f, 121f, 134f, 148f };
            for (int i = 0; i < at.Length; i++) k.Band(at[i] - 6.5f, at[i] + 6.5f, 0.045f + 0.012f * (i % 2), i % 2 == 0 ? a : b, 32, V(0f, 0f, (i % 3 - 1) * 9f));
            k.Decal(Kit.Oval(0f, 0.22f, 0.72f, 0.24f, 26), 1.016f, Rgb(0x2A1E20), Rgb(0x4A3428));
            Eyes(k, 0.31f, 0.22f, V(0.22f, 0.24f, 0.15f), Ink, new Color(0.45f, 1f, 0.35f), b, 6f, 14f, false, 0.7f);
            Grin(k, -0.26f, 0.30f, 0.16f, 0.03f, 4);
            // 풀려서 날리는 붕대 끝
            k.Tube(new[] { V(0.40f, 0.80f, 0.45f), V(0.70f, 1.05f, 0.85f), V(0.62f, 0.92f, 1.30f), V(0.92f, 1.10f, 1.62f) }, 0.12f, 0.09f, a, b, 6, 4, 0.2f, Kit.Leaf);
            k.Tube(new[] { V(-0.60f, -0.50f, 0.60f), V(-0.95f, -0.62f, 1.0f), V(-0.85f, -0.90f, 1.35f) }, 0.11f, 0.08f, a, b, 6, 4, 0.2f, Kit.Leaf);
            Arms(k, a, b, false, b);
            Feet(k, a, b, Rgb(0x8A7450));
        }

        static void Scorpion(Kit k, Color c, Color dark, Color deep)
        {
            // 등 위로 말려 올라간 마디 꼬리와 독침
            Vector3 last = V(0f, -0.35f, 0.80f);
            for (int i = 0; i < 6; i++)
            {
                float a = i * 0.42f;
                Vector3 p = V(0f, -0.30f + Mathf.Sin(a) * 1.0f + i * 0.17f, 0.92f + Mathf.Cos(a * 1.25f) * 0.42f - i * 0.06f);
                k.Ball(p, V(0.22f, 0.20f, 0.22f) * (1.08f - 0.07f * i), i % 2 == 0 ? c : dark, Kit.Still, 0f, 8);
                last = p;
            }
            k.Tube(new[] { last + V(0f, 0.10f, -0.10f), last + V(0f, 0.32f, -0.40f), last + V(0f, 0.12f, -0.72f) }, 0.20f, 0.01f, dark, new Color(0.65f, 1f, 0.25f, 3f), 9, 5, 1f, Kit.Still, 0.3f);
            Stripes(k, dark, 30f, 58f);
            Face(k, c, dark, deep, new Color(1f, 0.90f, 0.20f), false, 22f, 0.30f);
            for (int s = -1; s <= 1; s += 2) k.Tube(new[] { k.On(s * 0.20f, -0.20f, 1.0f), k.On(s * 0.22f, -0.32f, 1.18f), k.On(s * 0.06f, -0.42f, 1.22f) }, 0.09f, 0.01f, dark, Bone, 7, 3);
            Pincers(k, c, deep, 1.05f);
            SideLegs(k, c, deep);
        }

        static void Vulture(Kit k, Color c, Color dark, Color deep)
        {
            FeatherWings(k, c, Rgb(0x2E1E1A), 1.12f);
            k.Decal(Kit.Oval(0f, 0.30f, 0.66f, 0.52f, 24), 1.010f, Rgb(0xE8907A), Rgb(0xD87860), 0f, 0.8f);
            for (int i = 0; i < 12; i++) { float a = i * 0.5236f; k.Ball(V(Mathf.Sin(a) * 0.82f, -0.26f, -Mathf.Cos(a) * 0.82f), 0.20f, Rgb(0xFFF4E0, 0.2f), Kit.Still, 0f, 6); }
            for (int i = -1; i <= 1; i++) Leaf(k, V(0f, -0.35f, 0.78f), V(i * 0.34f, -0.60f, 1.40f), 0.16f, 0.05f, Vector3.up, c, Rgb(0x2E1E1A));
            for (int i = 0; i < 3; i++) k.Tube(new[] { V((i - 1) * 0.1f, 0.88f, 0f), V((i - 1) * 0.24f, 1.18f, 0.14f) }, 0.05f, 0.01f, dark, Ink, 5, 2);
            Eyes(k, 0.33f, 0.26f, V(0.23f, 0.24f, 0.16f), Rgb(0xA84A3E), new Color(1f, 0.85f, 0.20f), Rgb(0xD87860), 2f, 24f);
            Brows(k, 0.33f, 0.54f, 0.22f, 0.07f, deep);
            Beak(k, -0.02f, 0.19f, 0.66f, Rgb(0xF0C060, 2f), Rgb(0xC89038, 2f), true);
            Dangle(k, Rgb(0xE0A860), Ink);
        }

        static void Cactus(Kit k, Color c, Color dark, Color deep)
        {
            // 세로 골
            for (int i = 0; i < 14; i++)
            {
                float a = i * Mathf.PI * 2f / 14f;
                if (Mathf.Cos(a) > 0.55f) continue;     // 얼굴 자리
                Vector3 P(float deg) { float e = deg * Mathf.Deg2Rad; return V(Mathf.Sin(e) * Mathf.Sin(a), Mathf.Cos(e), -Mathf.Sin(e) * Mathf.Cos(a)) * k.Shape(e) * 0.99f; }
                k.Tube(new[] { P(18f), P(52f), P(90f), P(128f), P(158f) }, 0.075f, 0.075f, Mix(c, Color.white, 0.18f), dark, 6, 3);
            }
            Spines(k, 44, 0.028f, 0.20f, Rgb(0xFFF4D0), Rgb(0xFFFFFF), 0.2f);
            // 머리에 핀 꽃
            for (int i = 0; i < 7; i++) { float a = i * 0.8976f; Leaf(k, V(0f, 0.90f, 0f), V(Mathf.Sin(a) * 0.42f, 1.20f, Mathf.Cos(a) * 0.42f), 0.14f, 0.05f, Vector3.up, Rgb(0xFFD0E0), Rgb(0xFF4E92)); }
            k.Ball(V(0f, 1.04f, 0f), 0.14f, Rgb(0xFFD84A), Kit.Still, 0.3f, 8);
            Face(k, c, dark, deep, new Color(0.95f, 0.55f, 0.15f));
            Arms(k, c, dark, true);
            Feet(k, Rgb(0xC87A4A), Rgb(0x8A4E2E), Rgb(0xFFF4D0));
        }

        static void PharaohBoss(Kit k, Color c, Color dark, Color deep)
        {
            Color blue = new Color(0.10f, 0.26f, 0.72f, 1.6f);
            // 줄무늬 두건: 머리 위와 어깨로 흘러내리는 천
            for (int i = 0; i < 6; i++) k.Band(i * 9f, i * 9f + 9.5f, 0.09f, i % 2 == 0 ? Gold : blue, 40, V(-14f, 0f, 0f));
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 6; i++)
                {
                    float y = 0.56f - i * 0.21f, w = 0.80f + 0.10f * Mathf.Sin(i * 0.6f) + 0.03f * i;
                    k.Ball(V(s * w * 1.08f, y, -0.10f), V(0.26f + 0.015f * i, 0.135f, 0.32f), i % 2 == 0 ? Gold : blue, Kit.Still, 0f, 10);
                }
            // 이마의 코브라
            k.Tube(new[] { k.On(0f, 0.66f, 1.08f), k.On(0f, 0.80f, 1.34f), V(0f, 1.42f, -0.90f), V(0f, 1.62f, -1.06f) }, 0.12f, 0.10f, Gold, Gold, 9, 5);
            Leaf(k, V(0f, 1.10f, -0.86f), V(0f, 1.62f, -0.98f), 0.22f, 0.06f, Vector3.forward, Gold, Rgb(0x2EB0A0, 3f));
            for (int s = -1; s <= 1; s += 2) k.Ball(V(s * 0.07f, 1.66f, -1.14f), 0.035f, new Color(1f, 0.2f, 0.2f), Kit.Still, 1f, 6);
            BossFace(k, Ink, new Color(0.25f, 0.95f, 1f), dark, false);
            for (int s = -1; s <= 1; s += 2) k.Tube(new[] { k.On(s * 0.52f, 0.22f, 1.04f), k.On(s * 0.70f, 0.14f, 1.03f), k.On(s * 0.78f, 0.22f, 1.03f) }, 0.05f, 0.015f, blue, blue, 6, 3);
            Grin(k, -0.22f, 0.40f, 0.22f, 0.07f, 6);
            // 땋은 턱수염과 목걸이
            for (int i = 0; i < 5; i++) k.Ball(k.On(0f, -0.54f, 1.12f) + V(0f, -0.13f * i, -0.03f * i), V(0.12f, 0.085f, 0.12f), i % 2 == 0 ? blue : Gold, Kit.Still, 0f, 8);
            for (int i = 0; i < 3; i++) k.Band(119f + i * 6f, 125f + i * 6f, 0.05f, i == 1 ? Rgb(0x2EB0A0, 3f) : Gold, 40);
            Arms(k, c, dark, true, Gold);
            Feet(k, Gold, blue, Bone);
        }

        // ================= 7. 안개 늪 =================
        static void Frog(Kit k, Color c, Color dark, Color deep)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 at = V(s * 0.48f, 0.80f, -0.24f);
                k.Ball(at + V(0f, 0f, 0.08f), 0.38f, c, Kit.Still, 0f, 11);
                var socket = Matrix4x4.TRS(at + V(0f, 0.05f, -0.12f), Quaternion.identity, Vector3.one * 0.30f);
                k.Eye(socket, c, new Color(1f, 0.72f, 0.08f), new Vector2(s * -8f, -8f), 42f);
                k.Lid(socket, 8f, s * 14f, dark);
                k.Decal(Kit.Oval(s * 0.12f, 0.30f, 0.035f, 0.05f, 8), 1.014f, deep);
            }
            // 옆으로 크게 찢어진 입과 늘어진 혀
            k.Decal(Kit.Mouth(0.04f, 0.72f, 0.36f, 0.12f, 16), 1.012f, Gum, Ink);
            k.Tube(new[] { k.On(0.04f, -0.12f, 1.0f), k.On(0.08f, -0.30f, 1.14f), k.On(0.14f, -0.54f, 1.16f) }, 0.18f, 0.15f, Tongue, Tongue, 9, 4, 0.4f);
            foreach (var p in new[] { V(0.35f, 0.62f, 0.75f), V(-0.45f, 0.42f, 0.82f), V(0.10f, 0.25f, 1.0f), V(0.68f, 0.05f, 0.72f), V(-0.70f, -0.15f, 0.68f) }) k.Ball(p.normalized * 0.98f, 0.12f, dark, Kit.Still, 0f, 7);
            Arms(k, c, Mix(c, Rgb(0xF0F0B0), 0.4f), false);
            Feet(k, c, dark, Rgb(0xF0F0B0));
        }

        static void Crocodile(Kit k, Color c, Color dark, Color deep)
        {
            Snout(k, -0.12f, V(0.46f, 0.24f, 0.72f), c, 5);
            for (int i = 0; i < 6; i++) { float a = (8f + i * 21f) * Mathf.Deg2Rad; Vector3 d = V(0f, Mathf.Cos(a), Mathf.Sin(a)), p = d * k.Shape(a); for (int s = -1; s <= 1; s += 2) k.Tube(new[] { p * 0.95f + V(s * 0.13f, 0f, 0f), p + d * 0.24f + V(s * 0.17f, 0f, 0f) }, 0.13f, 0.02f, dark, Mix(c, Rgb(0xD8D890), 0.4f), 6, 1); }
            k.Tube(new[] { V(0f, -0.60f, 0.70f), V(0.10f, -0.78f, 1.20f), V(0.30f, -0.72f, 1.68f), V(0.18f, -0.55f, 2.05f) }, 0.30f, 0.03f, c, dark, 9, 5, 1f, Kit.Still, 0f, 0.05f);
            Eyes(k, 0.32f, 0.40f, V(0.23f, 0.26f, 0.18f), dark, new Color(1f, 0.85f, 0.10f), c, 4f, 20f, true, 0.4f);
            Brows(k, 0.32f, 0.68f, 0.20f, 0.07f, deep);
            Arms(k, c, dark, false);
            Feet(k, c, dark, Bone);
        }

        static void Mosquito(Kit k, Color c, Color dark, Color deep)
        {
            InsectWings(k, new Color(0.75f, 0.85f, 0.85f, 3f), new Color(0.92f, 1f, 0.95f, 3f), 0.26f, 0.2f);
            Stripes(k, Rgb(0xE0DCD0), 112f, 134f);
            k.Tube(new[] { k.On(0f, -0.10f, 0.94f), k.On(0f, -0.16f, 1.5f), k.On(0f, -0.30f, 2.1f) }, 0.12f, 0.01f, dark, Rgb(0xE84A4A), 8, 5);
            Antennae(k, dark, dark, 0f, 0.46f, 0.05f);
            Eyes(k, 0.38f, 0.24f, V(0.33f, 0.35f, 0.18f), dark, new Color(0.95f, 0.20f, 0.20f), c, 10f, 18f, false, 0.4f);
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 3; i++) k.Tube(new[] { V(s * 0.50f, -0.55f, -0.15f + i * 0.25f), V(s * 0.98f, -0.42f, -0.20f + i * 0.35f), V(s * 1.02f, -1.18f, -0.25f + i * 0.45f) }, 0.045f, 0.015f, dark, deep, 5, 3);
        }

        static void Witch(Kit k, Color c, Color dark, Color deep)
        {
            PointHat(k, Cloth(0.20f, 0.12f, 0.28f), Rgb(0x8AC83A, 0.6f), Gold, true);
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 4; i++) k.Tube(new[] { V(s * 0.58f, 0.52f, -0.20f + i * 0.24f), V(s * 0.98f, 0.10f, -0.22f + i * 0.28f), V(s * (0.92f + 0.05f * i), -0.42f, -0.18f + i * 0.30f) }, 0.13f, 0.03f, Rgb(0x7A3E9A, 0.6f), Rgb(0xB87AD0, 0.6f), 6, 4);
            Face(k, c, dark, deep, new Color(0.85f, 0.30f, 0.95f), true, 18f);
            k.Tube(new[] { k.On(0f, 0.12f, 0.95f), k.On(0f, 0.0f, 1.32f), k.On(0f, -0.14f, 1.36f) }, 0.13f, 0.05f, c, Mix(c, deep, 0.2f), 9, 4);
            k.Ball(k.On(0.07f, 0.0f, 1.34f), 0.045f, dark, Kit.Still, 0f, 6);
            Belt(k, Rgb(0x3A2A48, 0.7f), Gold, false);
            Arms(k, c, dark, true);
            Feet(k, Rgb(0x3A2A48), Ink, Gold);
        }

        static void SwampBoss(Kit k, Color c, Color dark, Color deep)
        {
            Color bark = Rgb(0x5A4230, 0.4f), moss = Rgb(0x8AA84A, 0.3f), glow = Rgb(0xD8FF6A);
            // 나뭇가지 뿔
            for (int s = -1; s <= 1; s += 2)
            {
                k.Tube(new[] { V(s * 0.46f, 0.70f, 0f), V(s * 0.80f, 1.18f, 0.02f), V(s * 0.96f, 1.72f, -0.05f), V(s * 1.30f, 2.08f, 0f) }, 0.19f, 0.03f, bark, bark, 8, 5, 1f, Kit.Still, 0f, 0.08f);
                k.Tube(new[] { V(s * 0.84f, 1.26f, 0f), V(s * 1.22f, 1.40f, -0.14f), V(s * 1.50f, 1.32f, -0.20f) }, 0.11f, 0.02f, bark, bark, 7, 4);
                k.Tube(new[] { V(s * 0.92f, 1.60f, 0f), V(s * 0.70f, 1.92f, -0.08f) }, 0.09f, 0.02f, bark, bark, 6, 2);
                for (int i = 0; i < 3; i++) { Vector3 p = V(s * (0.82f + 0.26f * i), 1.24f + 0.10f * i, -0.02f - 0.06f * i); k.Tube(new[] { p, p + V(0.03f, -0.30f, 0f), p + V(-0.02f, -0.62f, 0.03f) }, 0.05f, 0.015f, moss, moss, 5, 2, 0.5f, Kit.Leaf); }
                k.Ball(V(s * 1.30f, 2.10f, 0f), 0.09f, glow, Kit.Still, 1f, 7);
            }
            // 이끼 머리털과 덩굴 수염
            Spines(k, 54, 0.13f, 0.34f, dark, moss);
            for (int i = -5; i <= 5; i++)
            {
                float len = 0.78f - 0.06f * Mathf.Abs(i);
                Vector3 a = k.On(i * 0.12f, -0.50f + 0.012f * i * i, 1.02f);
                k.Tube(new[] { a, a + V(0.03f * (i & 1), -len * 0.5f, -0.14f), a + V(0f, -len, -0.06f) }, 0.085f, 0.02f, moss, dark, 6, 3, 0.7f, Kit.Leaf);
            }
            MushroomCap(k, V(0.78f, 0.40f, 0.42f), 0.36f, 0.24f, Rgb(0xE08A3A), Rgb(0xFFF0C0), Rgb(0xF0D0A0));
            MushroomCap(k, V(-0.86f, 0.28f, 0.30f), 0.28f, 0.20f, Rgb(0xC85A8A), Rgb(0xFFF0C0), Rgb(0xF0D0A0));
            BossFace(k, Ink, glow, deep);
            BossMouth(k, true);
            Arms(k, c, dark, true, bark);
            Feet(k, bark, Ink, moss);
        }

        // ================= 8. 용암 지대 =================
        static void LavaRock(Kit k, Color c, Color dark, Color deep)
        {
            var hot = new Color(1f, 0.52f, 0.10f);
            // 굳은 바위 판 사이로 용암이 비친다
            k.Band(30f, 150f, 0.004f, hot);
            var r = new System.Random(5);
            for (int i = 0; i < 30; i++)
            {
                float y = 0.96f - 1.86f * (i + 0.5f) / 30f, q = Mathf.Sqrt(1f - y * y), a = i * 2.39996f;
                var d = V(Mathf.Cos(a) * q, y, Mathf.Sin(a) * q);
                if (d.z < -0.55f && y > -0.5f && y < 0.55f) continue;
                k.Rock(d * 0.92f, Vector3.one * 0.27f, Mix(c, Rgb(0x2E2028), 0.4f * (i % 3)), r, 4, 0.22f);
            }
            k.Decal(Kit.Oval(0f, 0.04f, 0.68f, 0.56f, 26), 1.02f, c, dark, 0f, 0.7f);
            for (int s = -1; s <= 1; s += 2) k.Tube(new[] { k.On(s * 0.60f, 0.42f, 1.03f), k.On(s * 0.50f, 0.02f, 1.03f), k.On(s * 0.66f, -0.24f, 1.03f), k.On(s * 0.46f, -0.50f, 1.03f) }, 0.035f, 0.02f, hot, hot, 5, 3, 1f, Kit.Still, 1f);
            Eyes(k, 0.28f, 0.22f, V(0.21f, 0.23f, 0.15f), Ink, new Color(1f, 0.65f, 0.10f), dark, 2f, 24f, false, 0.9f);
            k.Decal(Kit.Mouth(-0.20f, 0.34f, 0.24f, 0.07f), 1.03f, new Color(1f, 0.80f, 0.25f), hot, 1f);
            Arms(k, c, dark, false);
            Feet(k, dark, Ink, hot);
        }

        static void Phoenix(Kit k, Color c, Color dark, Color deep)
        {
            Color hot = Rgb(0xFFE060), red = Rgb(0xE02A1A);
            FeatherWings(k, red, hot, 1.15f);
            for (int i = 0; i < 5; i++) { float x = (i - 2) * 0.10f; k.Tube(new[] { V(x, 0.82f, 0f), V(x * 2f, 1.24f, 0.10f), V(x * 3.2f, 1.42f + 0.1f * (i % 2), 0.42f) }, 0.12f, 0.01f, c, hot, 7, 4, 1f, Kit.Still, 0.4f); }
            for (int i = -1; i <= 1; i++) k.Tube(new[] { V(i * 0.12f, -0.45f, 0.72f), V(i * 0.34f, -0.72f, 1.30f), V(i * 0.62f, -0.52f, 1.85f) }, 0.15f, 0.02f, red, hot, 7, 5, 0.4f, Kit.Leaf, 0.4f);
            Eyes(k, 0.33f, 0.22f, V(0.25f, 0.28f, 0.16f), dark, new Color(1f, 0.92f, 0.30f), c, 8f, 20f, false, 0.5f);
            Brows(k, 0.33f, 0.56f, 0.22f, 0.06f, deep);
            Beak(k, -0.06f, 0.16f, 0.46f, Rgb(0xFFC23E, 2f), Rgb(0xE08A1E, 2f), true);
            Dangle(k, Rgb(0xFFB43E), Ink);
        }

        static void VolcanoTurtle(Kit k, Color c, Color dark, Color deep)
        {
            Color rock = Rgb(0x54383C, 0.6f), hot = new Color(1f, 0.55f, 0.10f);
            Shell(k, rock, dark, Rgb(0x74484A, 0.6f));
            // 등 위의 작은 화산
            k.Post(V(0f, 0.62f, 0.42f), 0.66f, 0.30f, 0.72f, rock, 11, V(14f, 0f, 0f));
            k.Ball(V(0f, 1.32f, 0.60f), V(0.28f, 0.10f, 0.28f), hot, Kit.Still, 1f, 9);
            for (int i = 0; i < 5; i++) { float a = i * 1.2566f + 0.3f; Vector3 d = V(Mathf.Sin(a), 0f, Mathf.Cos(a)); k.Tube(new[] { V(0f, 1.32f, 0.60f) + d * 0.24f, V(0f, 1.05f, 0.53f) + d * 0.46f, V(0f, 0.78f, 0.46f) + d * 0.62f }, 0.09f, 0.04f, Rgb(0xFFD040), hot, 6, 3, 1f, Kit.Still, 1f); }
            for (int i = 0; i < 3; i++) k.Ball(V(0.10f * (i - 1), 1.56f + 0.20f * i, 0.62f + 0.05f * i), 0.10f - 0.02f * i, hot, Kit.Still, 1f, 6);
            Face(k, c, dark, deep, new Color(1f, 0.60f, 0.10f), true, 16f);
            Arms(k, c, dark, true);
            Feet(k, c, dark, Bone);
        }

        static void DragonBoss(Kit k, Color c, Color dark, Color deep)
        {
            Color hot = new Color(1f, 0.62f, 0.12f), plate = Rgb(0x3A1A20, 2.2f);
            BatWings(k, Rgb(0x6A1420), hot, plate, 1.35f, 0.15f);
            BigHorns(k, plate, hot, null, 0.35f);
            for (int i = 0; i < 7; i++) { float a = (-8f + i * 20f) * Mathf.Deg2Rad; Vector3 d = V(0f, Mathf.Cos(a), Mathf.Sin(a)), p = d * k.Shape(Mathf.Abs(a)); k.Tube(new[] { p * 0.95f, p + d * 0.24f + V(0f, 0f, 0.08f), p + d * 0.46f + V(0f, 0f, 0.22f) }, 0.18f, 0.01f, plate, hot, 7, 3, 0.5f, Kit.Still, 0.4f); }
            k.Tube(new[] { V(0f, -0.60f, 0.72f), V(0.20f, -0.80f, 1.30f), V(0.62f, -0.62f, 1.78f), V(0.74f, -0.18f, 2.06f) }, 0.30f, 0.08f, c, dark, 11, 6, 1f, Kit.Still, 0f, 0.05f);
            Leaf(k, V(0.72f, -0.24f, 2.02f), V(0.80f, 0.34f, 2.30f), 0.24f, 0.07f, Vector3.right, plate, hot, Kit.Still, 0.4f);
            Snout(k, -0.16f, V(0.50f, 0.28f, 0.46f), c, 5);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Tube(new[] { V(s * 0.20f, 0.05f, -1.52f), V(s * 0.30f, 0.28f, -1.66f), V(s * 0.24f, 0.48f, -1.62f) }, 0.07f, 0.01f, hot, Rgb(0xFFE070), 6, 3, 1f, Kit.Leaf, 0.9f);
                k.Tube(new[] { k.On(s * 0.80f, 0.02f, 0.96f), V(s * 1.16f, 0.06f, -0.20f), V(s * 1.36f, 0.24f, 0.05f) }, 0.15f, 0.01f, plate, hot, 7, 3, 0.4f);
            }
            for (int i = 0; i < 4; i++) k.Tube(new[] { k.On(-0.36f + 0.03f * i, -0.48f - 0.12f * i, 1.02f), k.On(0f, -0.52f - 0.12f * i, 1.03f), k.On(0.36f - 0.03f * i, -0.48f - 0.12f * i, 1.02f) }, 0.028f, 0.028f, hot, hot, 5, 3, 1f, Kit.Still, 0.8f);
            Eyes(k, 0.33f, 0.30f, V(0.23f, 0.22f, 0.15f), Ink, new Color(1f, 0.85f, 0.15f), dark, -2f, 24f, true, 0.8f);
            Brows(k, 0.33f, 0.56f, 0.30f, 0.11f, plate);
            Arms(k, c, dark, true);
            Feet(k, dark, Ink, Bone);
        }

        // ================= 9. 별빛 우주 =================
        static void Alien(Kit k, Color c, Color dark, Color deep)
        {
            Antennae(k, c, new Color(1f, 0.45f, 0.85f), 0.9f, 0.46f, 0.13f);
            // 눈 세 개
            Eyes(k, 0.42f, 0.14f, V(0.23f, 0.28f, 0.16f), dark, new Color(0.60f, 0.25f, 0.95f), c, 10f, 12f, false, 0.3f);
            var mid = k.Socket(0f, 0.38f, V(0.25f, 0.29f, 0.17f));
            k.Eye(mid, dark, new Color(0.60f, 0.25f, 0.95f), new Vector2(0f, -6f), 38f, false, 0.3f);
            k.Lid(mid, 10f, 0f, c);
            Grin(k, -0.26f, 0.34f, 0.20f, 0.10f, 4);
            Spots(k, Rgb(0xC8FF7A), 0.07f, 0.5f, 0.62f, 0.52f, -0.62f, 0.50f, 0.30f, 0.74f, -0.34f, 0.72f);
            // 은빛 우주복 띠
            k.Band(116f, 138f, 0.05f, Steel);
            k.Ball(k.On(0f, -0.60f, 1.06f), V(0.14f, 0.12f, 0.06f), new Color(1f, 0.45f, 0.85f), Kit.Still, 0.9f, 8);
            Arms(k, c, dark, false);
            Feet(k, Steel, Ink, Rgb(0x66E0FF));
        }

        static void SpaceBot(Kit k, Color c, Color dark, Color deep)
        {
            Color neon = new Color(0.30f, 0.90f, 1f);
            Stripes(k, Rgb(0x5A6AA0, 2.5f), 30f, 104f);
            k.Decal(Kit.Oval(0f, 0.20f, 0.62f, 0.32f, 26), 1.03f, new Color(0.04f, 0.05f, 0.14f, 3f));
            for (int s = -1; s <= 1; s += 2)
            {
                k.Decal(Kit.Oval(s * 0.25f, 0.22f, 0.11f, 0.15f, 14), 1.045f, White, neon, 1f);
                k.Ball(V(s * 0.90f, 0.22f, 0f), V(0.13f, 0.24f, 0.24f), Rgb(0xFF7A3E, 2f), Kit.Still, 0f, 9);
                // 등에 멘 로켓
                k.Tube(new[] { V(s * 0.32f, -0.45f, 0.95f), V(s * 0.32f, 0.35f, 0.95f) }, 0.22f, 0.18f, Rgb(0xFF7A3E, 2f), White, 10, 2);
                k.Tube(new[] { V(s * 0.32f, -0.70f, 0.96f), V(s * 0.32f, -0.95f, 1.02f), V(s * 0.32f, -1.22f, 1.10f) }, 0.15f, 0.01f, Rgb(0xFFF0A0), Rgb(0xFF6A1E), 7, 3, 1f, Kit.Leaf, 1f);
            }
            k.Tube(new[] { k.On(-0.18f, -0.04f, 1.05f), k.On(0f, -0.09f, 1.05f), k.On(0.18f, -0.04f, 1.05f) }, 0.03f, 0.03f, neon, neon, 5, 3, 1f, Kit.Still, 1f);
            k.Tube(new[] { V(0f, 1.0f, 0f), V(0f, 1.42f, 0f) }, 0.05f, 0.03f, Steel, Steel, 6, 1);
            k.Ball(V(0f, 1.50f, 0f), 0.12f, new Color(1f, 0.35f, 0.45f), Kit.Still, 1f, 8);
            Spots(k, neon, 0.05f, 1f, -0.20f, -0.52f, 0f, -0.52f, 0.20f, -0.52f);
            Arms(k, Steel, dark, false, neon);
            Feet(k, Rgb(0x5A6AA0, 2f), Ink, Steel);
        }

        static void Saucer(Kit k, Color c, Color dark, Color deep)
        {
            // 접시와 둘레의 불빛
            k.Ball(V(0f, -0.38f, 0f), V(1.62f, 0.30f, 1.62f), Steel, Kit.Still, 0f, 14);
            k.Add(MeshFactory.Ring, V(0f, -0.38f, 0f), V(1.55f, 1.0f, 1.55f), Rgb(0x5A6AA0, 3f));
            for (int i = 0; i < 12; i++) { float a = i * 0.5236f; k.Ball(V(Mathf.Sin(a) * 1.60f, -0.36f, Mathf.Cos(a) * 1.60f), 0.11f, i % 2 == 0 ? new Color(0.40f, 1f, 1f) : new Color(1f, 0.50f, 0.90f), Kit.Still, 1f, 6); }
            k.Tube(new[] { V(0f, -0.62f, 0f), V(0f, -1.02f, 0f) }, 0.42f, 0.62f, new Color(0.55f, 1f, 0.95f), new Color(0.75f, 1f, 1f), 12, 2, 1f, Kit.Leaf, 0.9f);
            Antennae(k, c, new Color(0.40f, 1f, 1f), 0.9f, 0.40f, 0.11f);
            Eyes(k, 0.34f, 0.26f, V(0.27f, 0.31f, 0.17f), dark, new Color(0.25f, 0.90f, 0.95f), c, 10f, 16f, false, 0.5f);
            Brows(k, 0.34f, 0.62f, 0.20f, 0.05f, deep);
            Grin(k, -0.06f, 0.24f, 0.14f, 0.05f, 4);
        }

        static void Astronaut(Kit k, Color c, Color dark, Color deep)
        {
            Color suit = new Color(0.92f, 0.94f, 1f, 1.2f);
            // 둥근 헬멧 테두리와 뒤통수, 산소통
            k.Band(0f, 34f, 0.10f, suit, 36, V(-24f, 0f, 0f));
            k.Band(98f, 112f, 0.12f, suit);
            for (int i = 0; i < 20; i++)
            {
                float a = i * 0.31416f, b = a + 0.31416f;
                Vector3 P(float t) => k.On(Mathf.Cos(t) * 0.76f, 0.16f + Mathf.Sin(t) * 0.56f, 1.06f);
                k.Tube(new[] { P(a), P(b) }, 0.10f, 0.10f, i % 5 == 0 ? Rgb(0xFF7A3E) : suit, suit, 7, 1);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                k.Tube(new[] { V(s * 0.30f, -0.45f, 0.98f), V(s * 0.30f, 0.45f, 0.98f) }, 0.25f, 0.25f, Steel, Steel, 10, 1);
                k.Tube(new[] { V(s * 0.30f, 0.60f, 0.95f), V(s * 0.72f, 0.62f, 0.55f), k.On(s * 0.74f, -0.10f, 1.10f) }, 0.06f, 0.06f, Rgb(0x5A6AA0), Rgb(0x5A6AA0), 6, 4);
            }
            Face(k, c, dark, deep, new Color(0.25f, 0.80f, 1f), true, 14f);
            k.Band(122f, 146f, 0.04f, suit);
            k.Box(k.On(0f, -0.58f, 1.08f), V(0.34f, 0.20f, 0.08f), Rgb(0x5A6AA0));
            for (int i = -1; i <= 1; i++) k.Ball(k.On(i * 0.10f, -0.58f, 1.13f), 0.04f, Gems[i + 1], Kit.Still, 1f, 6);
            Arms(k, suit, Rgb(0xFF7A3E), true, Rgb(0xFF7A3E));
            Feet(k, suit, Rgb(0x5A6AA0), suit);
        }

        static void StarBoss(Kit k, Color c, Color dark, Color deep)
        {
            Color star = new Color(1f, 0.88f, 0.35f, 3f), neon = new Color(0.45f, 0.95f, 1f);
            Mantle(k, Cloth(0.08f, 0.05f, 0.26f), star, null);
            // 토성 고리
            k.Add(MeshFactory.Ring, Matrix4x4.TRS(V(0f, -0.28f, 0f), Quaternion.Euler(-16f, 0f, 12f), V(1.50f, 0.5f, 1.50f)), star, Kit.Still, 0.35f);
            k.Add(MeshFactory.Ring, Matrix4x4.TRS(V(0f, -0.28f, 0f), Quaternion.Euler(-16f, 0f, 12f), V(1.72f, 0.35f, 1.72f)), neon, Kit.Still, 0.5f);
            // 별 왕관
            Crown(k, star, Rgb(0x7A3AD0, 1f), new[] { neon, new Color(1f, 0.5f, 0.9f, 3f) }, 0.80f, 1f);
            for (int i = 0; i < 5; i++) { float a = i * 1.2566f; Leaf(k, V(0f, 1.62f, -0.10f), V(Mathf.Sin(a) * 0.40f, 1.62f + Mathf.Cos(a) * 0.40f, -0.10f), 0.12f, 0.08f, Vector3.forward, star, star, Kit.Still, 0.8f); }
            var r = new System.Random(3);
            for (int i = 0; i < 26; i++) { float x = (float)r.NextDouble() * 1.7f - 0.85f, y = (float)r.NextDouble() * 1.7f - 0.85f; if (x * x + y * y < 0.80f && !(Mathf.Abs(x) < 0.6f && y > -0.6f && y < 0.55f)) k.Decal(Kit.Oval(x, y, 0.025f, 0.025f, 6), 1.014f, White, 1f); }
            Pads(k, Rgb(0x2A2278, 3f), star, 0.5f);
            BossFace(k, Ink, neon, deep, false);
            BossMouth(k, false);
            // 떠도는 작은 행성
            k.Ball(V(1.36f, 0.98f, 0.30f), 0.21f, new Color(1f, 0.50f, 0.75f, 2f), Kit.Still, 0.25f, 9).Ball(V(-1.44f, 1.16f, 0.10f), 0.15f, neon, Kit.Still, 0.3f, 8);
            Arms(k, c, dark, true, star);
            Feet(k, Rgb(0x2A2278, 3f), Ink, star);
        }

        // ================= 10. 대마왕 성 =================
        static void Skeleton(Kit k, Color c, Color dark, Color deep)
        {
            // 움푹 파인 눈구멍 속의 붉은 불빛
            for (int s = -1; s <= 1; s += 2)
            {
                k.Decal(Kit.Oval(s * 0.33f, 0.18f, 0.25f, 0.27f, 20), 1.012f, Ink, Rgb(0x4A3A40));
                k.Ball(k.On(s * 0.32f, 0.18f, 1.0f), V(0.11f, 0.12f, 0.08f), new Color(1f, 0.25f, 0.20f), Kit.Still, 1f, 9);
                k.Decal(Kit.Oval(s * 0.055f, -0.10f, 0.04f, 0.09f, 8), 1.014f, Ink);
            }
            Brows(k, 0.33f, 0.52f, 0.26f, 0.09f, Mix(c, dark, 0.3f));
            k.Decal(Kit.Mouth(-0.26f, 0.42f, 0.20f, 0.05f), 1.012f, Ink);
            for (int i = -3; i <= 3; i++) { Fang(k, i * 0.115f, -0.255f + 0.004f * i * i, 0.055f, 0.09f, -1f); Fang(k, i * 0.11f, -0.445f + 0.012f * i * i, 0.05f, 0.08f, 1f); }
            // 뿔 달린 낡은 투구
            Color iron = Rgb(0x4A4458, 2.4f);
            k.Band(0f, 46f, 0.08f, iron, 34, V(-10f, 0f, 0f));
            k.Band(42f, 50f, 0.12f, Rgb(0x8A6A3E, 2.6f), 34, V(-10f, 0f, 0f));
            for (int s = -1; s <= 1; s += 2) k.Tube(new[] { V(s * 0.62f, 0.72f, 0.05f), V(s * 1.0f, 0.88f, 0.05f), V(s * 1.10f, 1.26f, -0.05f) }, 0.15f, 0.01f, Rgb(0x6A5A50), Bone, 9, 5);
            for (int i = 0; i < 3; i++) k.Tube(new[] { k.On(-0.40f + 0.04f * i, -0.58f - 0.11f * i, 1.02f), k.On(0f, -0.62f - 0.11f * i, 1.06f), k.On(0.40f - 0.04f * i, -0.58f - 0.11f * i, 1.02f) }, 0.04f, 0.04f, White, White, 6, 3);
            Arms(k, c, White, false);
            Feet(k, iron, Ink, Bone);
        }

        static void Werewolf(Kit k, Color c, Color dark, Color deep)
        {
            Ears(k, V(0.44f, 0.74f, 0f), V(0.58f, 1.10f, 0.02f), V(0.62f, 1.50f, 0.10f), 0.25f, 0.01f, c, Rgb(0xC87A8A));
            Spines(k, 46, 0.14f, 0.32f, dark, c);
            Snout(k, -0.14f, V(0.30f, 0.22f, 0.42f), Mix(c, White, 0.25f), 3);
            k.Ball(k.On(0f, 0.02f, 0.92f) + V(0f, 0f, -0.58f), V(0.12f, 0.09f, 0.09f), new Color(0.08f, 0.05f, 0.08f, 3f), Kit.Still, 0f, 8);
            Eyes(k, 0.32f, 0.28f, V(0.22f, 0.22f, 0.15f), deep, new Color(1f, 0.75f, 0.10f), c, 2f, 26f, true, 0.7f);
            Brows(k, 0.32f, 0.56f, 0.24f, 0.08f, deep);
            k.Tube(new[] { V(0f, -0.50f, 0.78f), V(0.10f, -0.42f, 1.24f), V(0.22f, 0.02f, 1.60f) }, 0.12f, 0.20f, c, dark, 9, 4);
            k.Tube(new[] { V(0.22f, 0.02f, 1.60f), V(0.24f, 0.34f, 1.72f) }, 0.20f, 0.01f, dark, White, 8, 2);
            Arms(k, c, dark, false);
            Feet(k, c, dark, Bone);
        }

        static void Warlock(Kit k, Color c, Color dark, Color deep)
        {
            // 얼굴을 깊이 가린 두건과 떠 있는 눈
            Color robe = Cloth(0.20f, 0.08f, 0.26f), rune = new Color(1f, 0.25f, 0.55f);
            k.Band(0f, 52f, 0.12f, robe, 34, V(16f, 0f, 0f));
            k.Tube(new[] { V(0f, 0.90f, 0.20f), V(0f, 1.24f, 0.50f), V(0.10f, 1.26f, 0.96f) }, 0.42f, 0.03f, robe, robe, 11, 5);
            for (int i = 0; i < 18; i++)
            {
                float a = i * 0.34907f, b = a + 0.34907f;
                Vector3 P(float t) => k.On(Mathf.Cos(t) * 0.74f, 0.14f + Mathf.Sin(t) * 0.60f, 1.06f);
                k.Tube(new[] { P(a), P(b) }, 0.12f, 0.12f, robe, robe, 7, 1);
            }
            k.Band(100f, 158f, 0.06f, robe);
            Eyes(k, 0.30f, 0.20f, V(0.24f, 0.24f, 0.16f), Ink, rune, dark, 4f, 22f, true, 0.9f);
            Brows(k, 0.30f, 0.50f, 0.22f, 0.07f, deep);
            Grin(k, -0.22f, 0.30f, 0.18f, 0.08f, 5);
            for (int i = -2; i <= 2; i++) k.Ball(k.On(i * 0.22f, -0.56f - 0.03f * (2 - Mathf.Abs(i)), 1.08f), V(0.05f, 0.07f, 0.04f), rune, Kit.Still, 1f, 6);
            Arms(k, robe, c, true, Gold);
            Feet(k, robe, Ink, Bone);
        }

        static void DemonBoss(Kit k, Color c, Color dark, Color deep)
        {
            Color armor = new Color(0.24f, 0.20f, 0.36f, 2.6f), velvet = Cloth(0.30f, 0.06f, 0.40f);
            BigHorns(k, Mix(Bone, new Color(0.45f, 0.25f, 0.25f), 0.45f), Bone, Gold);
            Pads(k, armor, Gold);
            Crown(k, Gold, velvet, Gems);
            Mantle(k, velvet, Gold, new Color(1f, 0.96f, 0.90f, 0.2f));
            BossFace(k, Mix(deep, Ink, 0.4f), new Color(1f, 0.72f, 0.05f), dark);
            BossMouth(k, true);
            Belt(k, new Color(0.20f, 0.11f, 0.09f, 0.9f), Gold, true);
            Arms(k, c, dark, true, Gold);
            Feet(k, armor, Ink, Bone);
        }
    }
}
