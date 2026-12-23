using System;

namespace BalloonHero
{
    public enum SkillId { Homing, Orbit, Meteor, Wave, Freeze, Shield, Multi, Big, Rapid, Power, Magnet, Boots, Heal }

    /// <summary>스킬 이름, 설명, 레벨별 수치. 카드에 적힌 숫자와 실제 효과가 모두 여기서 나온다.</summary>
    public static class Skills
    {
        public const int MaxLevel = 5;

        /// <summary>레벨이 있는 스킬 전부(회복은 그때그때 쓰는 카드라 빠진다).</summary>
        public static readonly SkillId[] All =
        {
            SkillId.Homing, SkillId.Orbit, SkillId.Meteor, SkillId.Wave, SkillId.Freeze,
            SkillId.Shield, SkillId.Multi, SkillId.Big, SkillId.Rapid, SkillId.Power,
            SkillId.Magnet, SkillId.Boots
        };

        /// <summary>스스로 악당을 공격하는 스킬인지.</summary>
        public static bool Attacks(SkillId id) => id <= SkillId.Wave;
        /// <summary>저절로 발동하는 스킬인지. 나머지는 던지기나 몸을 강화한다.</summary>
        public static bool IsAuto(SkillId id) => id <= SkillId.Shield;
        public static bool IsBody(SkillId id) => id == SkillId.Magnet || id == SkillId.Boots;

        // ---- 레벨별 수치(레벨 0이면 없는 상태) ----
        public static int HomingCount(int lv) => (lv + 1) / 2;
        public static float HomingEvery(int lv) => 2.4f - 0.2f * lv;
        public static int OrbitCount(int lv) => lv + 1;
        public static int MeteorCount(int lv) => 1 + lv / 2;
        public static float MeteorEvery(int lv) => 4.2f - 0.3f * lv;
        public static float WaveEvery(int lv) => 6f - 0.6f * lv;
        public static float WaveSize(int lv) => 5f + 0.9f * lv;
        public static float FreezeEvery(int lv) => 11f - 0.8f * lv;
        public static float FreezeSeconds(int lv) => 1f + 0.3f * lv;
        public static float ShieldEvery(int lv) => 30f - 4f * lv;
        public static int ThrowCount(int lv) => 1 + lv;
        public static float SplashRadius(int lv) => 0.8f + 0.28f * lv;
        public static float ThrowInterval(int lv) => 0.40f * (float)Math.Pow(0.87, lv);
        public static int Damage(int lv) => 1 + lv;
        public static float DrinkRange(int lv) => 1.7f + 0.9f * lv;
        public static float MoveSpeed(int lv) => 5.8f * (1f + 0.07f * lv);

        public static string Name(SkillId id)
        {
            switch (id)
            {
                case SkillId.Homing: return "유도 물풍선";
                case SkillId.Orbit: return "회전 물방울";
                case SkillId.Meteor: return "물벼락";
                case SkillId.Wave: return "파도";
                case SkillId.Freeze: return "얼음 파동";
                case SkillId.Shield: return "물방울 방패";
                case SkillId.Multi: return "여러 발 던지기";
                case SkillId.Big: return "왕 물풍선";
                case SkillId.Rapid: return "빠른 손";
                case SkillId.Power: return "강한 물살";
                case SkillId.Magnet: return "물방울 자석";
                case SkillId.Boots: return "빠른 발";
                default: return "하트";
            }
        }

        public static string Describe(SkillId id, int lv)
        {
            switch (id)
            {
                case SkillId.Homing: return "악당을 쫓아가는\n물풍선 " + HomingCount(lv) + "발을\n" + Sec(HomingEvery(lv)) + "마다 발사";
                case SkillId.Orbit: return "물방울 " + OrbitCount(lv) + "개가\n내 주위를 돌며\n악당을 공격";
                case SkillId.Meteor: return "하늘에서 큰 물풍선\n" + MeteorCount(lv) + "개가 " + Sec(MeteorEvery(lv)) + "마다\n떨어짐 (피해 2배)";
                case SkillId.Wave: return "사방으로 퍼지는\n파도가 " + Sec(WaveEvery(lv)) + "마다\n악당을 밀어냄";
                case SkillId.Freeze: return Sec(FreezeEvery(lv)) + "마다\n모든 악당을\n" + Sec(FreezeSeconds(lv)) + " 동안 얼림";
                case SkillId.Shield: return "공격을 한 번 막음\n" + Sec(ShieldEvery(lv)) + " 뒤에\n다시 생김";
                case SkillId.Multi: return "한 번에\n물풍선 " + ThrowCount(lv) + "발을\n던짐";
                case SkillId.Big: return "물풍선이 커지고\n터지는 범위가\n" + Math.Round(SplashRadius(lv) / SplashRadius(0), 1).ToString("0.0") + "배";
                case SkillId.Rapid: return "던지는 속도가\n" + Math.Round(ThrowInterval(0) / ThrowInterval(lv), 1).ToString("0.0") + "배";
                case SkillId.Power: return "모든 물 공격의\n피해가 " + Damage(lv) + "로\n증가";
                case SkillId.Magnet: return "물방울을 끌어오는\n거리가\n" + Math.Round(DrinkRange(lv) / DrinkRange(0), 1).ToString("0.0") + "배";
                case SkillId.Boots: return "움직이는 속도가\n" + (7 * lv) + "%\n빨라짐";
                default: return "잃은 목숨\n1개 회복";
            }
        }

        static string Sec(float s) => s.ToString("0.#") + "초";
    }

    /// <summary>고를 수 있는 카드 한 장.</summary>
    public readonly struct SkillChoice
    {
        public readonly SkillId Id;
        public readonly int Level;      // 고르면 되는 레벨
        public SkillChoice(SkillId id, int level) { Id = id; Level = level; }
    }
}
