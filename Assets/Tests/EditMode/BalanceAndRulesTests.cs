using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Emberwatch.Tests
{
    public sealed class BalanceAndRulesTests
    {
        [Test]
        public void StartingResources_MatchDesign()
        {
            Assert.AreEqual(120, Balance.StartingGold);
            Assert.AreEqual(20, Balance.StartingLives);
            Assert.AreEqual(5, Balance.MaxWaves);
            Assert.AreEqual(6, Balance.PadCount);
            Assert.AreEqual(3, Balance.MaxTowerLevel);
            Assert.AreEqual(30f, Balance.StartingPreparationSeconds);
            Assert.AreEqual(20f, Balance.BetweenWavePreparationSeconds);
        }

        [Test]
        public void FiveWaves_HaveDesignedComposition()
        {
            IReadOnlyList<WaveGroup> wave0 = Balance.GetWave(0);
            Assert.AreEqual(1, wave0.Count);
            Assert.AreEqual(EnemyKind.Grunt, wave0[0].Kind);
            Assert.AreEqual(6, wave0[0].Count);

            IReadOnlyList<WaveGroup> wave1 = Balance.GetWave(1);
            Assert.AreEqual(2, wave1.Count);
            Assert.AreEqual(6, wave1[0].Count);
            Assert.AreEqual(5, wave1[1].Count);

            IReadOnlyList<WaveGroup> wave2 = Balance.GetWave(2);
            Assert.AreEqual(8, wave2[0].Count);
            Assert.AreEqual(6, wave2[1].Count);

            IReadOnlyList<WaveGroup> wave3 = Balance.GetWave(3);
            Assert.AreEqual(EnemyKind.OgreGuard, wave3[2].Kind);
            Assert.AreEqual(1, wave3[2].Count);

            IReadOnlyList<WaveGroup> wave4 = Balance.GetWave(4);
            Assert.AreEqual(EnemyKind.OgreWarlord, wave4[2].Kind);
            Assert.AreEqual(1, wave4[2].Count);

            int total = 0;
            for (int i = 0; i < Balance.MaxWaves; i++)
            {
                total += Balance.CountEnemiesInWave(i);
            }

            Assert.AreEqual(57, total);
            Assert.Throws<System.ArgumentOutOfRangeException>(() => Balance.GetWave(5));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => Balance.GetWave(-1));
        }

        [Test]
        public void TowerCosts_AndUpgradeCosts_MatchDesign()
        {
            Assert.AreEqual(40, Balance.TowerCost(TowerKind.Ranger));
            Assert.AreEqual(65, Balance.TowerCost(TowerKind.Mage));

            Assert.AreEqual(35, Balance.UpgradeCost(TowerKind.Ranger, 1));
            Assert.AreEqual(55, Balance.UpgradeCost(TowerKind.Ranger, 2));
            Assert.AreEqual(55, Balance.UpgradeCost(TowerKind.Mage, 1));
            Assert.AreEqual(80, Balance.UpgradeCost(TowerKind.Mage, 2));
            Assert.AreEqual(0, Balance.UpgradeCost(TowerKind.Ranger, 3));
            Assert.AreEqual(0, Balance.UpgradeCost(TowerKind.Mage, 0));
        }

        [Test]
        public void UpgradeStats_AreCumulative_AndDoNotChangeInterval()
        {
            TowerStats ranger1 = Balance.GetTowerStats(TowerKind.Ranger, 1);
            TowerStats ranger2 = Balance.GetTowerStats(TowerKind.Ranger, 2);
            TowerStats ranger3 = Balance.GetTowerStats(TowerKind.Ranger, 3);
            Assert.AreEqual(9f, ranger1.Damage, 0.001f);
            Assert.AreEqual(13.05f, ranger2.Damage, 0.001f);
            Assert.AreEqual(18f, ranger3.Damage, 0.001f);
            Assert.AreEqual(6.5f, ranger1.Range, 0.001f);
            Assert.AreEqual(7.2f, ranger2.Range, 0.001f);
            Assert.AreEqual(7.9f, ranger3.Range, 0.001f);
            Assert.AreEqual(0.65f, ranger1.Interval, 0.001f);
            Assert.AreEqual(0.65f, ranger3.Interval, 0.001f);
            Assert.AreEqual(0f, ranger1.SplashRadius, 0.001f);

            TowerStats mage1 = Balance.GetTowerStats(TowerKind.Mage, 1);
            TowerStats mage2 = Balance.GetTowerStats(TowerKind.Mage, 2);
            TowerStats mage3 = Balance.GetTowerStats(TowerKind.Mage, 3);
            Assert.AreEqual(24f, mage1.Damage, 0.001f);
            Assert.AreEqual(34.8f, mage2.Damage, 0.001f);
            Assert.AreEqual(48f, mage3.Damage, 0.001f);
            Assert.AreEqual(6.0f, mage1.Range, 0.001f);
            Assert.AreEqual(6.6f, mage2.Range, 0.001f);
            Assert.AreEqual(7.2f, mage3.Range, 0.001f);
            Assert.AreEqual(2.4f, mage1.SplashRadius, 0.001f);
            Assert.AreEqual(2.7f, mage2.SplashRadius, 0.001f);
            Assert.AreEqual(3.0f, mage3.SplashRadius, 0.001f);
            Assert.AreEqual(2.2f, mage1.Interval, 0.001f);
            Assert.AreEqual(2.2f, mage3.Interval, 0.001f);
        }

        [Test]
        public void EnemyStats_MatchDesign_AndBossIsDistinct()
        {
            EnemyStats grunt = Balance.GetEnemyStats(EnemyKind.Grunt);
            EnemyStats wolf = Balance.GetEnemyStats(EnemyKind.Wolf);
            EnemyStats guard = Balance.GetEnemyStats(EnemyKind.OgreGuard);
            EnemyStats boss = Balance.GetEnemyStats(EnemyKind.OgreWarlord);

            Assert.AreEqual(60, grunt.MaxHealth);
            Assert.AreEqual(2.2f, grunt.Speed, 0.001f);
            Assert.AreEqual(1, grunt.LeakDamage);
            Assert.AreEqual(6, grunt.Reward);

            Assert.AreEqual(40, wolf.MaxHealth);
            Assert.AreEqual(3.9f, wolf.Speed, 0.001f);
            Assert.AreEqual(5, wolf.Reward);

            Assert.AreEqual(420, guard.MaxHealth);
            Assert.AreEqual(4, guard.LeakDamage);
            Assert.AreEqual(25, guard.Reward);

            Assert.AreEqual(1300, boss.MaxHealth);
            Assert.AreEqual(10, boss.LeakDamage);
            Assert.AreEqual(80, boss.Reward);
            Assert.Greater(boss.MaxHealth, guard.MaxHealth);
            Assert.Greater(boss.Reward, guard.Reward);
        }

        [Test]
        public void WaveRewardsAndLives_FollowRules()
        {
            Assert.AreEqual(26, Balance.WaveClearBonus(1));
            Assert.AreEqual(32, Balance.WaveClearBonus(2));
            Assert.AreEqual(38, Balance.WaveClearBonus(3));
            Assert.AreEqual(44, Balance.WaveClearBonus(4));
            Assert.AreEqual(50, Balance.WaveClearBonus(5));

            Assert.AreEqual(20, Balance.ClampLivesAfterLeak(20, 0));
            Assert.AreEqual(19, Balance.ClampLivesAfterLeak(20, 1));
            Assert.AreEqual(3, Balance.ClampLivesAfterLeak(7, 4));
            Assert.AreEqual(0, Balance.ClampLivesAfterLeak(3, 10));
            Assert.AreEqual(7, Balance.ClampLivesAfterLeak(7, -5));

            Assert.IsTrue(Balance.CanAfford(40, 40));
            Assert.IsFalse(Balance.CanAfford(39, 40));
            Assert.IsFalse(Balance.CanAfford(100, -1));
        }

        [Test]
        public void Victory_NeedsAllFiveWavesClearedAndPositiveLives()
        {
            Assert.IsFalse(Balance.WaveLeadsToVictory(4, 20));
            Assert.IsFalse(Balance.WaveLeadsToVictory(5, 0));
            Assert.IsFalse(Balance.WaveLeadsToVictory(6, 0));
            Assert.IsTrue(Balance.WaveLeadsToVictory(5, 1));
            Assert.IsTrue(Balance.WaveLeadsToVictory(6, 5));
        }

        [Test]
        public void Targeting_PicksFurthestProgress_ThenLowestId_AndRespectsRange()
        {
            var candidates = new List<TargetCandidate>
            {
                new TargetCandidate(7, 10f, 4f),
                new TargetCandidate(3, 22f, 9f),
                new TargetCandidate(5, 22f, 1f),
                new TargetCandidate(1, 99f, 101f) // out of range
            };
            int best = TargetingRules.ChooseBest(candidates, 100f);
            Assert.AreEqual(1, best, "equal progress should choose lower instance id");

            int ranged = TargetingRules.ChooseBest(candidates, 8f);
            Assert.AreEqual(2, ranged, "the distance^2=9 candidate is outside range, so the id=5 wolf wins");

            var none = new List<TargetCandidate> { new TargetCandidate(1, 50f, 50f) };
            Assert.AreEqual(-1, TargetingRules.ChooseBest(none, 10f));
            Assert.AreEqual(-1, TargetingRules.ChooseBest(new List<TargetCandidate>(), 10f));
        }

        [Test]
        public void ProgressTie_BreakerIsStable()
        {
            var a = new TargetCandidate(9, 15f, 0f);
            var b = new TargetCandidate(4, 15f, 0f);
            var c = new TargetCandidate(12, 15.00005f, 0f);
            Assert.IsFalse(TargetingRules.IsBetter(a, b));
            Assert.IsTrue(TargetingRules.IsBetter(b, a));
            Assert.IsFalse(TargetingRules.IsBetter(c, a), "tiny floating-point noise must not beat the lower id");
            Assert.IsTrue(TargetingRules.IsBetter(a, new TargetCandidate(1, 14.9f, 0f)));
        }

        [Test]
        public void ArenaLayout_PadsStayInsideBoardAndClearOfRoad()
        {
            for (int i = 0; i < ArenaLayout.PadData.Length; i++)
            {
                Vector2 p = ArenaLayout.PadData[i];
                Assert.GreaterOrEqual(ArenaLayout.DistanceToPath(p), 2f, "Pad " + i + " is too close to the road");
                Assert.LessOrEqual(Mathf.Abs(p.x), ArenaLayout.HalfWidth - 1.5f);
                Assert.LessOrEqual(Mathf.Abs(p.y), ArenaLayout.HalfDepth - 1.5f);
            }

            Assert.Greater(ArenaLayout.DistanceToPath(ArenaLayout.SpawnPoint), 0.5f);
            Assert.Greater(ArenaLayout.DistanceToPath(ArenaLayout.PortalPoint), 0.5f);
            Assert.Less(ArenaLayout.Route.TotalLength, 60f);
            Assert.Greater(ArenaLayout.Route.TotalLength, 35f);
        }

        [Test]
        public void PathRoute_SamplesStartEndAndContinuousDirection()
        {
            PathRoute route = ArenaLayout.Route;
            Vector2 start = route.Sample(0f, out Vector2 startDir);
            Vector2 end = route.Sample(route.TotalLength, out Vector2 endDir);
            Assert.AreEqual(route.GetPoint(0), start);
            Assert.AreEqual(route.GetPoint(route.PointCount - 1), end);
            Assert.AreEqual(1f, startDir.magnitude, 0.001f);
            Assert.AreEqual(1f, endDir.magnitude, 0.001f);
            Assert.Greater(startDir.x, 0.99f, "first road segment should travel +X");
            Assert.Greater(endDir.x, 0.99f, "last road segment should travel +X");

            Vector2 middle = route.Sample(route.TotalLength * 0.5f, out Vector2 middleDir);
            Assert.AreEqual(1f, middleDir.magnitude, 0.001f);
            Assert.That(middle.x, Is.InRange(-14f, 14f));
            Assert.That(middle.y, Is.InRange(-9f, 9f));
            Assert.AreEqual(Vector2.zero, route.Sample(0f, out _) - start);
            Assert.AreEqual(end, route.Sample(route.TotalLength + 100f, out _), "sampling past the end clamps to the portal");
        }

        [Test]
        public void CharacterCatalog_CoversFiveDistinctMeshyCharacters()
        {
            Assert.AreEqual(5, CharacterCatalog.AllIds.Length);
            var ids = new HashSet<string>();
            var models = new HashSet<string>();
            var textures = new HashSet<string>();
            for (int i = 0; i < CharacterCatalog.AllIds.Length; i++)
            {
                CharacterDef def = CharacterCatalog.Get(CharacterCatalog.AllIds[i]);
                Assert.IsTrue(ids.Add(def.Id));
                Assert.IsTrue(models.Add(def.ModelResource));
                Assert.IsTrue(textures.Add(def.TextureResource));
                Assert.Greater(def.TargetHeight, 1f);
                Assert.IsFalse(string.IsNullOrEmpty(def.DisplayName));
            }

            Assert.AreEqual(CharacterCatalog.Mage, CharacterCatalog.ForTower(TowerKind.Mage));
            Assert.AreEqual(CharacterCatalog.Ranger, CharacterCatalog.ForTower(TowerKind.Ranger));
            Assert.AreEqual(CharacterCatalog.Grunt, CharacterCatalog.ForEnemy(EnemyKind.Grunt));
            Assert.AreEqual(CharacterCatalog.Wolf, CharacterCatalog.ForEnemy(EnemyKind.Wolf));
            Assert.AreEqual(CharacterCatalog.Ogre, CharacterCatalog.ForEnemy(EnemyKind.OgreGuard));
            Assert.AreEqual(CharacterCatalog.Ogre, CharacterCatalog.ForEnemy(EnemyKind.OgreWarlord));
            Assert.Throws<System.ArgumentException>(() => CharacterCatalog.Get("missing"));
        }
    }
}
