using System.Linq;
using NUnit.Framework;

namespace BalloonHero.Tests
{
    public class RunModelTests
    {
        static RunModel Playing(int chapter = 1, int seed = 7) { var m = new RunModel(seed); m.StartChapter(chapter); return m; }

        static void LevelUp(RunModel m) => m.Drink(m.Config.XpNeed - m.Xp);

        static RunModel At(int level, int chapter = 1, int seed = 7)
        {
            var m = Playing(chapter, seed);
            while (m.Level < level) { LevelUp(m); Assert.IsTrue(m.Choose(0)); }
            return m;
        }

        /// <summary>원하는 스킬이 나올 때까지 진행해 1레벨을 얻은 모델.</summary>
        static RunModel With(SkillId id)
        {
            for (int seed = 0; seed < 500; seed++)
            {
                var m = Playing(1, seed);
                for (int s = 0; s < 3; s++)
                {
                    LevelUp(m);
                    int i = m.Choices.ToList().FindIndex(c => c.Id == id);
                    m.Choose(i < 0 ? 0 : i);
                    if (i >= 0) return m;
                }
            }
            throw new AssertionException("스킬이 나오지 않음: " + id);
        }

        [Test]
        public void ThreeHurtsLoseTheGame()
        {
            var m = Playing();
            for (int i = 0; i < 3; i++) { Assert.AreEqual(HurtResult.LostLife, m.Hurt()); m.Tick(RunModel.SafeSeconds + 0.1f); }
            Assert.AreEqual(RunState.Lost, m.State);
            Assert.AreEqual(0, m.Lives);
        }

        [Test]
        public void SafeTimeIgnoresHurt()
        {
            var m = Playing();
            m.Hurt();
            Assert.AreEqual(HurtResult.Ignored, m.Hurt());
            Assert.AreEqual(2, m.Lives);
        }

        [Test]
        public void KillingAloneDoesNotLevelUp()
        {
            var m = Playing();
            for (int i = 0; i < 100; i++) m.Kill(VillainKind.Walker, false);
            Assert.AreEqual(1, m.Level);
            Assert.AreEqual(100, m.Kills);
            Assert.AreEqual(100 * RunModel.Points(VillainKind.Walker), m.Score);
        }

        [Test]
        public void DrinkingEnoughDropletsLevelsUpAndDealsCards()
        {
            var m = Playing();
            m.Drink(m.Config.XpNeed - 1);
            Assert.AreEqual(RunState.Playing, m.State);
            m.Drink(1);
            Assert.AreEqual(2, m.Level);
            Assert.AreEqual(RunState.Picking, m.State);
            Assert.AreEqual(3, m.Choices.Count);
            Assert.AreEqual(3, m.Choices.Select(c => c.Id).Distinct().Count());
            Assert.IsTrue(m.Choices.All(c => Skills.Attacks(c.Id)), "첫 카드는 공격 스킬");
        }

        [Test]
        public void ExtraDropletsCarryOverToNextLevels()
        {
            var m = Playing();
            int two = m.Config.XpNeed + new LevelConfig(1, 2).XpNeed;
            m.Drink(two + 3);
            Assert.AreEqual(2, m.Level, "한 번에 한 레벨씩 고른다");
            m.Choose(0);
            Assert.AreEqual(3, m.Level);
            Assert.AreEqual(RunState.Picking, m.State);
            m.Choose(0);
            Assert.AreEqual(3, m.Xp);
            Assert.AreEqual(RunState.Playing, m.State);
        }

        [Test]
        public void EveryLevelGivesOnePickAndStopsAt25()
        {
            var m = At(25);
            Assert.AreEqual(LevelConfig.MaxLevel, m.Level);
            Assert.AreEqual(24, Skills.All.Sum(m.LevelOf));
            m.Drink(100000);
            Assert.AreEqual(25, m.Level);
            Assert.AreEqual(RunState.Playing, m.State);
        }

        [Test]
        public void SameSkillUpgradesUpToMax()
        {
            for (int seed = 0; seed < 30; seed++)
            {
                var m = At(25, 1, seed);
                Assert.IsTrue(Skills.All.All(id => m.LevelOf(id) <= Skills.MaxLevel));
                Assert.AreEqual(m.Owned.Count, m.Owned.Distinct().Count());
            }
        }

        static int BossesUntilQuiet(RunModel m)
        {
            int n = 0;
            for (int i = 0; i < 40; i++) { m.Tick(5f); if (m.TrySpawn(0, out var k) && k == VillainKind.Boss) n++; }
            return n;
        }

        [Test]
        public void BossComesOnceEveryFiveLevels()
        {
            Assert.AreEqual(0, BossesUntilQuiet(At(4)));
            Assert.AreEqual(1, BossesUntilQuiet(At(5)));
            Assert.AreEqual(5, BossesUntilQuiet(At(25)), "5, 10, 15, 20, 25에서 하나씩 쌓인다");
        }

        [Test]
        public void SpawnStopsWhenCrowdedExceptBoss()
        {
            var m = At(3);
            m.Tick(5f);
            Assert.IsFalse(m.TrySpawn(m.Config.MaxAlive, out _));
            var b = At(5);
            b.Tick(5f);
            Assert.IsTrue(b.TrySpawn(999, out var kind));
            Assert.AreEqual(VillainKind.Boss, kind);
        }

        [Test]
        public void OnlyFinalBossWinsTheChapter()
        {
            var m = At(25);
            m.Kill(VillainKind.Boss, false);
            Assert.AreEqual(RunState.Playing, m.State);
            m.Kill(VillainKind.Boss, true);
            Assert.AreEqual(RunState.Won, m.State);
        }

        [Test]
        public void BossGivesBackOneLife()
        {
            var m = Playing();
            m.Hurt();
            m.Kill(VillainKind.Boss, false);
            Assert.AreEqual(3, m.Lives);
            m.Kill(VillainKind.Boss, false);
            Assert.AreEqual(3, m.Lives);
        }

        [Test]
        public void ShieldBlocksOnceThenRecharges()
        {
            var m = With(SkillId.Shield);
            m.Tick(RunModel.SafeAfterPick + 0.1f);
            Assert.AreEqual(HurtResult.Blocked, m.Hurt());
            Assert.AreEqual(3, m.Lives);
            m.Tick(1.1f);
            Assert.AreEqual(HurtResult.LostLife, m.Hurt());
            m.Tick(Skills.ShieldEvery(1));
            Assert.IsTrue(m.ShieldUp);
        }

        [Test]
        public void NewSkillsOpenOneByOneWithChapters()
        {
            for (int c = 2; c <= LevelConfig.Chapters; c++) Assert.AreEqual(1, Skills.All.Count(id => Skills.UnlockedAt(id) == c), c + "단계의 새 스킬");
            for (int seed = 0; seed < 60; seed++)
            {
                int c = 1 + seed % 10;
                var m = At(25, c, seed);
                Assert.IsTrue(m.Owned.All(id => Skills.UnlockedAt(id) <= c));
                Assert.LessOrEqual(m.Owned.Count, RunModel.MaxOwned);
                Assert.AreEqual(24, Skills.All.Sum(m.LevelOf));
            }
        }

        [Test]
        public void FifthLevelAwakensAndIsStronger()
        {
            foreach (var id in Skills.All) Assert.AreNotEqual(Skills.Name(id), Skills.AwakeName(id));
            Assert.IsFalse(Skills.Awake(4));
            Assert.IsTrue(Skills.Awake(5));
            Assert.Greater(Skills.Damage(5) - Skills.Damage(4), 1);
            Assert.Greater(Skills.ThrowCount(5) - Skills.ThrowCount(4), 1);
        }

        [Test]
        public void BombsAreKeptAndUsedOneAtATime()
        {
            var m = Playing();
            Assert.IsFalse(m.UseBomb());
            for (int i = 0; i < RunModel.MaxBombs; i++) Assert.IsTrue(m.PickUp(ItemKind.Bomb));
            Assert.IsFalse(m.PickUp(ItemKind.Bomb));
            Assert.AreEqual(RunModel.MaxBombs, m.Bombs);
            Assert.IsTrue(m.UseBomb());
            Assert.AreEqual(RunModel.MaxBombs - 1, m.Bombs);
            m.StartChapter(2);
            Assert.AreEqual(0, m.Bombs);
        }

        [Test]
        public void BoxesGiveEverythingButHeartsOnlyWhenHurt()
        {
            var m = Playing();
            var full = Enumerable.Range(0, 2000).Select(_ => m.OpenBox()).ToList();
            Assert.IsFalse(full.Contains(ItemKind.Heart));
            Assert.IsTrue(full.Contains(ItemKind.Magnet) && full.Contains(ItemKind.Bomb) && full.Contains(ItemKind.Drops));
            Assert.Greater(full.Count(i => i == ItemKind.Drops), 900);
            for (int i = 0; i + RunModel.MagnetWithin <= full.Count; i++)
                Assert.IsTrue(full.Skip(i).Take(RunModel.MagnetWithin).Contains(ItemKind.Magnet), "자석이 너무 오래 안 나옴");
            m.Hurt();
            Assert.IsTrue(Enumerable.Range(0, 2000).Any(_ => m.OpenBox() == ItemKind.Heart));
            Assert.IsTrue(m.PickUp(ItemKind.Heart));
            Assert.AreEqual(3, m.Lives);
        }

        [Test]
        public void BossCallsHeroByName()
        {
            Assert.AreEqual("민규야", BossTalk.Call("민규"));
            Assert.AreEqual("철민아", BossTalk.Call("철민"));
            Assert.AreEqual("Kim", BossTalk.Call("Kim"));
            for (int c = 1; c <= LevelConfig.Chapters; c++)
                foreach (var line in new[] { BossTalk.Hello(c, "하늘"), BossTalk.Goodbye(c, "하늘") })
                {
                    StringAssert.Contains("하늘", line);
                    StringAssert.DoesNotContain("{", line);
                }
            Assert.AreEqual(LevelConfig.Chapters, Enumerable.Range(1, 10).Select(c => BossTalk.Hello(c, "하늘")).Distinct().Count());
        }

        [Test]
        public void NamesAreCleaned()
        {
            Assert.AreEqual(BossTalk.DefaultName, BossTalk.Clean("  ", _ => true));
            Assert.AreEqual(BossTalk.DefaultName, BossTalk.Clean(null, _ => true));
            Assert.AreEqual("b하늘b", BossTalk.Clean(" <b>하늘</b>", c => c != '/'));
            Assert.AreEqual(BossTalk.MaxName, BossTalk.Clean("가나다라마바사아자차", _ => true).Length);
            Assert.AreEqual("민규", BossTalk.Clean("민\u0001규", _ => true));
        }

        [Test]
        public void PauseStopsEverything()
        {
            var m = Playing();
            m.Pause();
            m.Tick(10f);
            Assert.AreEqual(0f, m.Seconds);
            Assert.IsFalse(m.TrySpawn(0, out _));
            Assert.IsFalse(m.TryThrow());
            Assert.AreEqual(HurtResult.Ignored, m.Hurt());
            m.Resume();
            Assert.AreEqual(RunState.Playing, m.State);
        }

        [Test]
        public void NewChapterStartsFresh()
        {
            var m = At(8);
            m.Hurt();
            m.StartChapter(2);
            Assert.AreEqual(1, m.Level);
            Assert.AreEqual(3, m.Lives);
            Assert.AreEqual(0, m.Owned.Count);
            Assert.AreEqual(0, m.Score);
            Assert.AreEqual(2, m.Chapter);
        }

        [Test]
        public void DifficultyNeverDropsAsLevelsRise()
        {
            for (int c = 1; c <= LevelConfig.Chapters; c++)
                for (int s = 2; s <= LevelConfig.MaxLevel; s++)
                {
                    LevelConfig a = new LevelConfig(c, s - 1), b = new LevelConfig(c, s);
                    Assert.GreaterOrEqual(b.MaxAlive, a.MaxAlive);
                    Assert.GreaterOrEqual(b.XpNeed, a.XpNeed);
                    Assert.GreaterOrEqual(b.Speed, a.Speed);
                    Assert.LessOrEqual(b.SpawnInterval, a.SpawnInterval);
                    Assert.GreaterOrEqual(b.HpOf(VillainKind.Walker), a.HpOf(VillainKind.Walker));
                    Assert.Less(b.RunnerChance + b.FlyerChance + b.ThrowerChance, 1f);
                }
        }

        [Test]
        public void WrongValuesAreRejected()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new LevelConfig(11, 1));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new LevelConfig(1, 26));
            var m = Playing();
            Assert.IsFalse(m.Choose(0));
            m.Drink(-5);
            Assert.AreEqual(0, m.Xp);
        }

        [Test]
        public void EveryCardHasTextAndNumbersImprove()
        {
            foreach (var id in Skills.All)
                for (int lv = 1; lv <= Skills.MaxLevel; lv++)
                {
                    Assert.IsNotEmpty(Skills.Name(id));
                    Assert.IsNotEmpty(Skills.Describe(id, lv));
                    if (lv > 1) Assert.AreNotEqual(Skills.Describe(id, lv - 1), Skills.Describe(id, lv), id + " " + lv);
                }
        }
    }
}
