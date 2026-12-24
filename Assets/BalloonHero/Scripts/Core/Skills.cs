using System;

namespace BalloonHero
{
    public enum SkillId { Homing, Orbit, Meteor, Wave, Freeze, Shield, Multi, Big, Rapid, Power, Magnet, Boots,
        Tornado, Thunder, Mine, Icicle, Geyser, Swamp, Steam, Vortex, Rainbow,      // 2~10단계에서 하나씩 열린다
        Heal }

    /// <summary>스킬 이름, 설명, 레벨별 수치. 카드에 적힌 숫자와 실제 효과가 모두 여기서 나온다.</summary>
    public static class Skills
    {
        public const int MaxLevel = 5;

        /// <summary>레벨이 있는 스킬 전부(회복은 그때그때 쓰는 카드라 빠진다).</summary>
        public static readonly SkillId[] All =
        {
            SkillId.Homing, SkillId.Orbit, SkillId.Meteor, SkillId.Wave, SkillId.Freeze,
            SkillId.Shield, SkillId.Multi, SkillId.Big, SkillId.Rapid, SkillId.Power,
            SkillId.Magnet, SkillId.Boots,
            SkillId.Tornado, SkillId.Thunder, SkillId.Mine, SkillId.Icicle, SkillId.Geyser,
            SkillId.Swamp, SkillId.Steam, SkillId.Vortex, SkillId.Rainbow
        };

        /// <summary>스스로 악당을 공격하는 스킬인지.</summary>
        public static bool Attacks(SkillId id) => id <= SkillId.Wave || IsNew(id);
        /// <summary>저절로 발동하는 스킬인지. 나머지는 던지기나 몸을 강화한다.</summary>
        public static bool IsAuto(SkillId id) => id <= SkillId.Shield || IsNew(id);
        static bool IsNew(SkillId id) => id >= SkillId.Tornado && id < SkillId.Heal;
        /// <summary>이 스킬이 처음 열리는 단계. 그 뒤 단계에서도 계속 나온다.</summary>
        public static int UnlockedAt(SkillId id) => IsNew(id) ? id - SkillId.Tornado + 2 : 1;
        /// <summary>5레벨이 되면 각성해서 더 강하고 화려하게 바뀐다.</summary>
        public static bool Awake(int lv) => lv >= MaxLevel;
        public static bool IsBody(SkillId id) => id == SkillId.Magnet || id == SkillId.Boots;

        // ---- 레벨별 수치(레벨 0이면 없는 상태) ----
        public static int HomingCount(int lv) => (lv + 1) / 2;
        public const int DragonHits = 5;        // 물의 용이 꿰뚫는 횟수
        public static float HomingEvery(int lv) => 2.4f - 0.2f * lv;
        public static int OrbitCount(int lv) => Awake(lv) ? 12 : lv + 1;
        public static int MeteorCount(int lv) => 1 + lv / 2;
        public static float MeteorEvery(int lv) => 4.2f - 0.3f * lv;
        public static float WaveEvery(int lv) => 6f - 0.6f * lv;
        public static float WaveSize(int lv) => Awake(lv) ? 11.5f : 5f + 0.9f * lv;
        public static float FreezeEvery(int lv) => 11f - 0.8f * lv;
        public static float FreezeSeconds(int lv) => 1f + 0.3f * lv;
        public static float ShieldEvery(int lv) => Awake(lv) ? 7f : 30f - 4f * lv;
        public static int ThrowCount(int lv) => Awake(lv) ? 8 : 1 + lv;
        public static float SplashRadius(int lv) => 0.8f + 0.28f * lv;
        public static float ThrowInterval(int lv) => 0.40f * (float)Math.Pow(0.87, Awake(lv) ? 7 : lv);
        public static int Damage(int lv) => Awake(lv) ? 8 : 1 + lv;
        public static float DrinkRange(int lv) => Awake(lv) ? 13f : 1.7f + 0.9f * lv;
        public static float MoveSpeed(int lv) => 5.8f * (1f + 0.07f * lv);

        public static int TornadoCount(int lv) => Awake(lv) ? 3 : (lv + 1) / 2;
        public static float TornadoEvery(int lv) => 6.2f - 0.4f * lv;
        public static float TornadoSize(int lv) => Awake(lv) ? 2.3f : 1.2f + 0.1f * lv;
        public static int ThunderCount(int lv) => Awake(lv) ? 9 : 1 + lv;
        public static float ThunderEvery(int lv) => 3.6f - 0.25f * lv;
        public static int MineCount(int lv) => Awake(lv) ? 5 : 1 + lv / 3;
        public static float MineEvery(int lv) => 2.8f - 0.25f * lv;
        public static int IcicleCount(int lv) => Awake(lv) ? 14 : 1 + lv;
        public static float IcicleEvery(int lv) => 2.6f - 0.18f * lv;
        public static int GeyserCount(int lv) => Awake(lv) ? 8 : 1 + (lv + 1) / 2;
        public static float GeyserEvery(int lv) => 4.6f - 0.35f * lv;
        public static float SwampSize(int lv) => Awake(lv) ? 5.2f : 2.2f + 0.3f * lv;
        public static float SteamSize(int lv) => Awake(lv) ? 4.8f : 1.9f + 0.3f * lv;
        public static float VortexSize(int lv) => Awake(lv) ? 8f : 3.6f + 0.4f * lv;
        public static float VortexEvery(int lv) => 8f - 0.6f * lv;
        public static int RainbowCount(int lv) => Awake(lv) ? 4 : (lv + 1) / 2;
        public static float RainbowEvery(int lv) => 6.4f - 0.4f * lv;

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
                case SkillId.Tornado: return "물회오리";
                case SkillId.Thunder: return "번개 구름";
                case SkillId.Mine: return "물방울 지뢰";
                case SkillId.Icicle: return "고드름 창";
                case SkillId.Geyser: return "간헐천";
                case SkillId.Swamp: return "거품 늪";
                case SkillId.Steam: return "뜨거운 증기";
                case SkillId.Vortex: return "은하 소용돌이";
                case SkillId.Rainbow: return "물보라 무지개";
                default: return "하트";
            }
        }

        public static string AwakeName(SkillId id)
        {
            switch (id)
            {
                case SkillId.Homing: return "물의 용";
                case SkillId.Orbit: return "쌍둥이 소용돌이";
                case SkillId.Meteor: return "황금 별똥별";
                case SkillId.Wave: return "쓰나미";
                case SkillId.Freeze: return "절대 영도";
                case SkillId.Shield: return "폭발 방패";
                case SkillId.Multi: return "물풍선 난사";
                case SkillId.Big: return "분열 폭탄";
                case SkillId.Rapid: return "번개 손";
                case SkillId.Power: return "황금 물살";
                case SkillId.Magnet: return "초강력 자석";
                case SkillId.Boots: return "물길 질주";
                case SkillId.Tornado: return "용오름";
                case SkillId.Thunder: return "천둥 폭풍";
                case SkillId.Mine: return "지뢰밭";
                case SkillId.Icicle: return "얼음 창 폭풍";
                case SkillId.Geyser: return "대폭발 온천";
                case SkillId.Swamp: return "거품 바다";
                case SkillId.Steam: return "증기 폭풍";
                case SkillId.Vortex: return "블랙홀 은하";
                case SkillId.Rainbow: return "무지개 바람개비";
                default: return Name(id);
            }
        }

        public static string Describe(SkillId id, int lv)
        {
            if (Awake(lv))
                switch (id)
                {
                    case SkillId.Homing: return "물로 된 용 " + HomingCount(lv) + "마리가\n악당을 " + DragonHits + "번씩\n꿰뚫고 날아다님";
                    case SkillId.Orbit: return "물방울 " + OrbitCount(lv) + "개가\n두 겹으로 엇갈려\n돌며 휩쓸어 버림";
                    case SkillId.Meteor: return "거대한 별똥별이\n떨어진 자리마다\n파도가 터져 나옴";
                    case SkillId.Wave: return "산더미 같은 파도가\n세 번 연달아\n몰아침";
                    case SkillId.Freeze: return "모두 얼리고\n얼음 가시로\n피해 3배를 줌";
                    case SkillId.Shield: return "막는 순간 파도가\n폭발하고 " + Sec(ShieldEvery(lv)) + "면\n다시 생김";
                    case SkillId.Multi: return "한 번에\n물풍선 " + ThrowCount(lv) + "발을\n쏟아 냄";
                    case SkillId.Big: return "터진 물풍선이\n셋으로 갈라져\n또 터짐";
                    case SkillId.Rapid: return "번쩍이는 손놀림\n던지는 속도가\n" + Math.Round(ThrowInterval(0) / ThrowInterval(lv), 1).ToString("0.0") + "배";
                    case SkillId.Power: return "황금 물풍선\n모든 물 공격의\n피해가 " + Damage(lv) + "로 증가";
                    case SkillId.Magnet: return "화면 안의\n물방울을 모두\n빨아들임";
                    case SkillId.Boots: return (7 * lv) + "% 빨라지고\n달린 자리마다\n물길이 솟구침";
                    case SkillId.Tornado: return "하늘까지 닿는\n거대한 용오름 " + TornadoCount(lv) + "개가\n모두 휩쓸어 감";
                    case SkillId.Thunder: return "번개 " + ThunderCount(lv) + "줄기가\n한꺼번에 쏟아짐\n" + Sec(ThunderEvery(lv)) + "마다";
                    case SkillId.Mine: return "한 번에\n지뢰 " + MineCount(lv) + "개를\n둘레에 뿌림";
                    case SkillId.Icicle: return "사방으로\n얼음 창 " + IcicleCount(lv) + "개를\n쏟아 냄";
                    case SkillId.Geyser: return "큰 물기둥 " + GeyserCount(lv) + "개가\n동시에 터져\n악당을 날려 버림";
                    case SkillId.Swamp: return "거대한 거품 바다가\n나를 따라다니며\n악당을 붙잡음";
                    case SkillId.Steam: return "증기가 넓게 퍼져\n닿는 악당을\n두 배로 빨리 태움";
                    case SkillId.Vortex: return "거대한 블랙홀이\n모두 끌어모아\n피해 5배로 폭발";
                    case SkillId.Rainbow: return "무지개 " + RainbowCount(lv) + "개가\n바람개비처럼 돌며\n화면을 쓸어버림";
                }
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
                case SkillId.Tornado: return "떠돌며 악당을\n빨아들이는 회오리\n" + TornadoCount(lv) + "개, " + Sec(TornadoEvery(lv)) + "마다";
                case SkillId.Thunder: return "악당 " + ThunderCount(lv) + "명에게\n번개가 침\n" + Sec(ThunderEvery(lv)) + "마다 (피해 2배)";
                case SkillId.Mine: return "지나간 자리에\n지뢰 " + MineCount(lv) + "개를 놓음\n" + Sec(MineEvery(lv)) + "마다";
                case SkillId.Icicle: return "악당을 꿰뚫는\n얼음 창 " + IcicleCount(lv) + "개를\n" + Sec(IcicleEvery(lv)) + "마다 발사";
                case SkillId.Geyser: return "악당 발밑에서\n물기둥 " + GeyserCount(lv) + "개가\n" + Sec(GeyserEvery(lv)) + "마다 솟음";
                case SkillId.Swamp: return "악당을 느리게 하고\n피해를 주는 늪\n크기 " + SwampSize(lv).ToString("0.0");
                case SkillId.Steam: return "내 둘레의 악당이\n계속 피해를 입음\n범위 " + SteamSize(lv).ToString("0.0");
                case SkillId.Vortex: return "악당을 한곳에\n모았다가 터뜨림\n" + Sec(VortexEvery(lv)) + "마다 (피해 3배)";
                case SkillId.Rainbow: return "솟아오른 무지개\n" + RainbowCount(lv) + "개가 돌며 쓸어버림\n" + Sec(RainbowEvery(lv)) + "마다";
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
