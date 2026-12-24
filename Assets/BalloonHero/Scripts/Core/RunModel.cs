using System;
using System.Collections.Generic;

namespace BalloonHero
{
    /// <summary>Picking은 레벨이 올라 스킬을 고르는 중, Won은 마지막 대장을 잡아 단계를 끝낸 상태.</summary>
    public enum RunState { Title, Playing, Paused, Picking, Won, Lost }
    public enum VillainKind { Walker, Runner, Flyer, Thrower, Boss }
    public enum HurtResult { Ignored, Blocked, LostLife }

    /// <summary>단계와 레벨별 난이도 표. 밸런스를 바꾸려면 여기만 고치면 된다.</summary>
    public readonly struct LevelConfig
    {
        public const int Chapters = 10, MaxLevel = 25, BossEvery = 5;

        public readonly float SpawnInterval;
        public readonly int MaxAlive;               // 한꺼번에 돌아다니는 악당 수
        public readonly float Speed;
        public readonly float RunnerChance, FlyerChance, ThrowerChance;
        public readonly bool HasBoss, IsFinal;
        public readonly int BossHp;
        public readonly int XpNeed;                 // 다음 레벨까지 먹어야 하는 물방울
        readonly int hp;

        public LevelConfig(int chapter, int level)
        {
            if (chapter < 1 || chapter > Chapters) throw new ArgumentOutOfRangeException(nameof(chapter));
            if (level < 1 || level > MaxLevel) throw new ArgumentOutOfRangeException(nameof(level));
            int s = level - 1;
            bool first = chapter == 1;
            float c = first ? 0f : 1.8f + 0.8f * (chapter - 1);     // 1단계는 쉽고 짧게, 2단계부터 확 어려워진다
            float late = s / (MaxLevel - 1f);       // 0(레벨 1)에서 1(레벨 25)까지
            HasBoss = level % BossEvery == 0;
            IsFinal = level == MaxLevel;
            SpawnInterval = Math.Max(0.24f, 1.15f - 0.034f * s - 0.02f * c);
            MaxAlive = Math.Min(60, 14 + (int)(1.4f * s) + (int)(c / 2f));
            Speed = Math.Min(4.4f, 2.2f + 0.035f * s + 0.045f * c);
            RunnerChance = first && level < 3 ? 0f : Math.Min(0.30f, 0.12f + 0.01f * (s + c * 0.5f));
            FlyerChance = first && level < 2 ? 0f : Math.Min(0.26f, 0.12f + 0.01f * (s + c * 0.5f));
            ThrowerChance = first && level < 5 ? 0f : Math.Min(0.16f, 0.05f + 0.006f * (s + c * 0.5f));
            hp = 1 + (int)(Math.Pow(late, 1.5) * (7f + 1.2f * c));
            BossHp = (int)((14f + 1.6f * s + 0.3f * s * s) * (1f + 0.12f * c * late) * (IsFinal ? 1.6f : 1f));
            if (first) BossHp = BossHp * 6 / 10;
            XpNeed = first ? 5 + s : 6 + (int)(2.2f * s);
        }

        public int HpOf(VillainKind kind)
        {
            switch (kind)
            {
                case VillainKind.Boss: return BossHp;
                case VillainKind.Runner:
                case VillainKind.Flyer: return (hp + 1) / 2;    // 작고 빠른 대신 약하다
                default: return hp;
            }
        }

        /// <param name="roll">0 이상 1 미만의 난수</param>
        public VillainKind Pick(double roll)
        {
            if (roll < RunnerChance) return VillainKind.Runner;
            if (roll < RunnerChance + FlyerChance) return VillainKind.Flyer;
            if (roll < RunnerChance + FlyerChance + ThrowerChance) return VillainKind.Thrower;
            return VillainKind.Walker;
        }
    }

    /// <summary>상자에서 나오는 것.</summary>
    public enum ItemKind { Drops, Magnet, Bomb, Heart }

    /// <summary>
    /// 게임 규칙의 유일한 주인. 유니티에 의존하지 않으므로 에디터 없이도 테스트할 수 있다.
    /// 상태는 이 클래스의 메서드로만 바뀐다.
    /// </summary>
    public sealed class RunModel
    {
        public const int MaxLives = 3;
        public const int ChoiceCount = 3;
        public const int MaxOwned = 8;               // 서로 다른 스킬은 여기까지. 그 뒤로는 업그레이드만 나온다
        public const int MaxBombs = 3;
        public const float SafeSeconds = 2f;         // 맞은 뒤 무적 시간
        public const float SafeAfterPick = 0.8f;     // 카드를 고르고 다시 움직일 때까지 봐주는 시간

        readonly Random random;
        readonly int[] levels = new int[Skills.All.Length];
        readonly List<SkillId> owned = new List<SkillId>();
        readonly List<SkillChoice> choices = new List<SkillChoice>();
        float throwLeft, spawnLeft;
        int bossesDue;

        public RunModel(int? seed = null) => random = seed.HasValue ? new Random(seed.Value) : new Random();

        public RunState State { get; private set; } = RunState.Title;
        public int Chapter { get; private set; } = 1;
        public int Level { get; private set; } = 1;
        public int Xp { get; private set; }
        public LevelConfig Config { get; private set; } = new LevelConfig(1, 1);
        public int Lives { get; private set; } = MaxLives;
        public int Score { get; private set; }
        public int Kills { get; private set; }
        /// <summary>가지고 있는 폭탄 수. 새 단계를 시작하면 없어진다.</summary>
        public int Bombs { get; private set; }
        public float Seconds { get; private set; }
        public float SafeLeft { get; private set; }
        public float ShieldLeft { get; private set; }   // 방패가 다시 생기기까지 남은 시간
        public bool IsSafe => SafeLeft > 0f;
        public bool ShieldUp => LevelOf(SkillId.Shield) > 0 && ShieldLeft <= 0f;
        public bool IsMaxLevel => Level == LevelConfig.MaxLevel;
        public int Damage => Skills.Damage(LevelOf(SkillId.Power));

        /// <summary>고른 순서대로 늘어놓은 내 스킬.</summary>
        public IReadOnlyList<SkillId> Owned => owned;
        public IReadOnlyList<SkillChoice> Choices => choices;
        public int LevelOf(SkillId id) => id == SkillId.Heal ? 0 : levels[(int)id];

        public event Action<RunState> StateChanged;
        public event Action ChapterStarted;

        /// <summary>단계를 레벨 1부터 시작한다. 스킬과 목숨도 처음으로 돌아간다.</summary>
        public void StartChapter(int chapter)
        {
            var first = new LevelConfig(chapter, 1);     // 잘못된 단계면 아무것도 바꾸기 전에 멈춘다
            Chapter = chapter;
            Level = 1;
            Config = first;
            Xp = Score = Kills = Bombs = bossesDue = 0;
            Seconds = SafeLeft = ShieldLeft = throwLeft = 0f;
            spawnLeft = 1f;
            Lives = MaxLives;
            Array.Clear(levels, 0, levels.Length);
            owned.Clear();
            choices.Clear();
            State = RunState.Playing;
            ChapterStarted?.Invoke();
            StateChanged?.Invoke(State);
        }

        public void ToTitle() => Set(RunState.Title);
        public void Pause() { if (State == RunState.Playing) Set(RunState.Paused); }
        public void Resume() { if (State == RunState.Paused) Set(RunState.Playing); }

        public void Tick(float dt)
        {
            if (State != RunState.Playing) return;
            Seconds += dt;
            SafeLeft = Math.Max(0f, SafeLeft - dt);
            ShieldLeft = Math.Max(0f, ShieldLeft - dt);
            throwLeft = Math.Max(0f, throwLeft - dt);
            spawnLeft -= dt;
        }

        /// <summary>새 악당이 나올 차례면 종류를 알려준다. 대장은 자리가 없어도 나온다.</summary>
        /// <param name="alive">지금 돌아다니는 악당 수</param>
        public bool TrySpawn(int alive, out VillainKind kind)
        {
            kind = VillainKind.Walker;
            if (State != RunState.Playing || spawnLeft > 0f) return false;
            if (bossesDue > 0) { bossesDue--; kind = VillainKind.Boss; }
            else if (alive >= Config.MaxAlive) return false;
            else kind = Config.Pick(random.NextDouble());
            spawnLeft = Config.SpawnInterval * (0.75f + 0.5f * (float)random.NextDouble());
            return true;
        }

        public bool TryThrow()
        {
            if (State != RunState.Playing || throwLeft > 0f) return false;
            throwLeft = Skills.ThrowInterval(LevelOf(SkillId.Rapid));
            return true;
        }

        /// <summary>악당을 쓰러뜨렸다. 레벨은 떨어진 물방울을 먹어야 오른다.</summary>
        /// <param name="final">레벨 25에서 나온 마지막 대장인지</param>
        public void Kill(VillainKind kind, bool final)
        {
            if (State != RunState.Playing) return;
            Kills++;
            Score += Points(kind);
            if (kind != VillainKind.Boss) return;
            // 대장을 이기면 잃은 목숨 하나를 돌려받는다
            Lives = Math.Min(MaxLives, Lives + 1);
            if (final) Set(RunState.Won);
        }

        /// <summary>물방울을 먹었다. 카드를 고르는 중에 먹은 것도 쌓아 둔다.</summary>
        public void Drink(int amount)
        {
            if (State != RunState.Playing && State != RunState.Picking || amount <= 0) return;
            Score += amount * 10;
            if (IsMaxLevel) return;
            Xp += amount;
            if (State == RunState.Playing) TryLevelUp();
        }

        /// <summary>악당이나 가시공에 맞았다.</summary>
        public HurtResult Hurt()
        {
            if (State != RunState.Playing || IsSafe) return HurtResult.Ignored;
            if (ShieldUp)
            {
                ShieldLeft = Skills.ShieldEvery(LevelOf(SkillId.Shield));
                SafeLeft = 1f;
                return HurtResult.Blocked;
            }
            Lives--;
            SafeLeft = SafeSeconds;
            if (Lives <= 0) Set(RunState.Lost);
            return HurtResult.LostLife;
        }

        /// <summary>카드 한 장을 고르고 계속한다.</summary>
        public bool Choose(int index)
        {
            if (State != RunState.Picking || index < 0 || index >= choices.Count) return false;
            SkillId id = choices[index].Id;
            if (id == SkillId.Heal) Lives = Math.Min(MaxLives, Lives + 1);
            else
            {
                if (levels[(int)id]++ == 0) owned.Add(id);
                if (id == SkillId.Shield) ShieldLeft = 0f;
            }
            choices.Clear();
            SafeLeft = Math.Max(SafeLeft, SafeAfterPick);
            Set(RunState.Playing);
            TryLevelUp();       // 물방울을 한꺼번에 많이 먹었으면 이어서 또 고른다
            return true;
        }

        /// <summary>상자를 터뜨렸을 때 나올 것. 하트는 목숨이 닳았을 때만 나온다.</summary>
        public ItemKind OpenBox()
        {
            double r = random.NextDouble();
            if (r < 0.22 || dryBoxes >= MagnetWithin - 1) { dryBoxes = 0; return ItemKind.Magnet; }
            dryBoxes++;
            if (r < 0.35) return ItemKind.Bomb;
            if (r < 0.53 && Lives < MaxLives) return ItemKind.Heart;
            return ItemKind.Drops;
        }

        /// <summary>운이 나빠도 이만큼 상자를 열면 자석이 한 번은 나온다.</summary>
        public const int MagnetWithin = 5;
        int dryBoxes;

        /// <summary>폭탄이나 하트를 주웠다. 가득 차 있으면 점수로 바꾸고 false.</summary>
        public bool PickUp(ItemKind item)
        {
            if (State != RunState.Playing) return false;
            if (item == ItemKind.Bomb && Bombs < MaxBombs) { Bombs++; return true; }
            if (item == ItemKind.Heart && Lives < MaxLives) { Lives++; return true; }
            if (item == ItemKind.Magnet) return true;
            Score += 500;
            return false;
        }

        public bool UseBomb()
        {
            if (State != RunState.Playing || Bombs == 0) return false;
            Bombs--;
            return true;
        }

        public static int Points(VillainKind kind)
        {
            switch (kind)
            {
                case VillainKind.Runner: return 150;
                case VillainKind.Flyer: return 150;
                case VillainKind.Thrower: return 200;
                case VillainKind.Boss: return 2000;
                default: return 100;
            }
        }

        /// <summary>쓰러진 악당이 떨어뜨리는 물방울 수.</summary>
        public static int Drops(VillainKind kind)
        {
            switch (kind)
            {
                case VillainKind.Thrower: return 2;
                case VillainKind.Boss: return 15;
                default: return 1;
            }
        }

        void TryLevelUp()
        {
            if (IsMaxLevel || Xp < Config.XpNeed) return;
            Xp -= Config.XpNeed;
            Level++;
            Config = new LevelConfig(Chapter, Level);
            if (IsMaxLevel) Xp = 0;
            if (Config.HasBoss) bossesDue++;
            DealChoices();
            Set(RunState.Picking);
        }

        void DealChoices()
        {
            choices.Clear();
            bool armed = owned.Exists(Skills.Attacks);
            var pool = new List<SkillId>();
            foreach (var id in Skills.All)
                if (LevelOf(id) < Skills.MaxLevel && Skills.UnlockedAt(id) <= Chapter && (LevelOf(id) > 0 || owned.Count < MaxOwned) && (armed || Skills.Attacks(id))) pool.Add(id);   // 첫 카드는 공격 스킬만
            if (Lives < MaxLives && armed) pool.Add(SkillId.Heal);
            while (choices.Count < ChoiceCount && pool.Count > 0)
            {
                // 이미 가진 스킬이 조금 더 잘 나와 업그레이드하기 쉽다
                double total = 0;
                foreach (var id in pool) total += Weight(id);
                double roll = random.NextDouble() * total;
                int i = 0;
                while (i < pool.Count - 1 && (roll -= Weight(pool[i])) >= 0) i++;
                choices.Add(new SkillChoice(pool[i], LevelOf(pool[i]) + 1));
                pool.RemoveAt(i);
            }
        }

        double Weight(SkillId id) => LevelOf(id) > 0 ? 2.2 : Chapter > 1 && Skills.UnlockedAt(id) == Chapter ? 3.0 : 1.0;     // 이 단계의 새 스킬은 자주 보여 준다

        void Set(RunState s)
        {
            if (State == s) return;
            State = s;
            StateChanged?.Invoke(s);
        }
    }
}
