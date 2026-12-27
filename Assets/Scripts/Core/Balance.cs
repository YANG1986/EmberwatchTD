using System;
using System.Collections.Generic;

namespace Emberwatch
{
    public enum TowerKind
    {
        Ranger = 0,
        Mage = 1
    }

    public enum EnemyKind
    {
        Grunt = 0,
        Wolf = 1,
        OgreGuard = 2,
        OgreWarlord = 3
    }

    public enum GamePhase
    {
        MainMenu = 0,
        Preparation = 1,
        Combat = 2,
        Victory = 3,
        Defeat = 4
    }

    public readonly struct TowerStats
    {
        public readonly float Range;
        public readonly float Damage;
        public readonly float Interval;
        public readonly float SplashRadius;
        public readonly float ProjectileSpeed;

        public TowerStats(float range, float damage, float interval, float splashRadius, float projectileSpeed)
        {
            Range = range;
            Damage = damage;
            Interval = interval;
            SplashRadius = splashRadius;
            ProjectileSpeed = projectileSpeed;
        }

        public float DamagePerSecond
        {
            get { return Interval <= 0f ? 0f : Damage / Interval; }
        }
    }

    public readonly struct EnemyStats
    {
        public readonly int MaxHealth;
        public readonly float Speed;
        public readonly int LeakDamage;
        public readonly int Reward;
        public readonly float VisualScale;
        public readonly float SpawnGap;

        public EnemyStats(int maxHealth, float speed, int leakDamage, int reward, float visualScale, float spawnGap)
        {
            MaxHealth = maxHealth;
            Speed = speed;
            LeakDamage = leakDamage;
            Reward = reward;
            VisualScale = visualScale;
            SpawnGap = spawnGap;
        }
    }

    public readonly struct WaveGroup
    {
        public readonly EnemyKind Kind;
        public readonly int Count;

        public WaveGroup(EnemyKind kind, int count)
        {
            Kind = kind;
            Count = count;
        }
    }

    /// <summary>
    /// All gameplay numbers live here so EditMode tests can hold the balance contract
    /// without creating a scene. Rendering and input never own a rule.
    /// </summary>
    public static class Balance
    {
        public const int StartingGold = 120;
        public const int StartingLives = 20;
        public const int MaxWaves = 5;
        public const int MaxTowerLevel = 3;
        public const int PadCount = 6;
        public const float StartingPreparationSeconds = 30f;
        public const float BetweenWavePreparationSeconds = 20f;
        public const float FirstSpawnDelay = 0.6f;
        public const float WolfNoiseOffset = 0.17f;

        public static readonly TowerKind[] BuildableTowers = { TowerKind.Ranger, TowerKind.Mage };

        public static int TowerCost(TowerKind kind)
        {
            switch (kind)
            {
                case TowerKind.Ranger: return 40;
                case TowerKind.Mage: return 65;
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        public static string TowerName(TowerKind kind)
        {
            switch (kind)
            {
                case TowerKind.Ranger: return "游侠塔";
                case TowerKind.Mage: return "奥术塔";
                default: return kind.ToString();
            }
        }

        public static string TowerBlurb(TowerKind kind)
        {
            switch (kind)
            {
                case TowerKind.Ranger: return "快速单体 · 优先瞄准最靠近终点的敌人";
                case TowerKind.Mage: return "奥术爆炸 · 同时伤害范围内的敌人";
                default: return string.Empty;
            }
        }

        public static int UpgradeCost(TowerKind kind, int currentLevel)
        {
            if (currentLevel < 1 || currentLevel >= MaxTowerLevel)
            {
                return 0;
            }

            switch (kind)
            {
                case TowerKind.Ranger:
                    return currentLevel == 1 ? 35 : 55;
                case TowerKind.Mage:
                    return currentLevel == 1 ? 55 : 80;
                default:
                    return 0;
            }
        }

        public static TowerStats GetTowerStats(TowerKind kind, int level)
        {
            int index = Math.Max(0, Math.Min(MaxTowerLevel - 1, level - 1));
            float damageMultiplier = index == 0 ? 1f : (index == 1 ? 1.45f : 2.0f);

            switch (kind)
            {
                case TowerKind.Ranger:
                    return new TowerStats(
                        6.5f + 0.7f * index,
                        9f * damageMultiplier,
                        0.65f,
                        0f,
                        20f);
                case TowerKind.Mage:
                    return new TowerStats(
                        6.0f + 0.6f * index,
                        24f * damageMultiplier,
                        2.2f,
                        2.4f + 0.3f * index,
                        12f);
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        public static EnemyStats GetEnemyStats(EnemyKind kind)
        {
            switch (kind)
            {
                case EnemyKind.Grunt:
                    return new EnemyStats(60, 2.2f, 1, 6, 1.0f, 0.78f);
                case EnemyKind.Wolf:
                    return new EnemyStats(40, 3.9f, 1, 5, 1.0f, 0.55f);
                case EnemyKind.OgreGuard:
                    return new EnemyStats(420, 1.6f, 4, 25, 1.0f, 1.4f);
                case EnemyKind.OgreWarlord:
                    return new EnemyStats(1300, 1.3f, 10, 80, 1.18f, 1.4f);
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        public static string EnemyName(EnemyKind kind)
        {
            switch (kind)
            {
                case EnemyKind.Grunt: return "掠夺者";
                case EnemyKind.Wolf: return "荒原座狼";
                case EnemyKind.OgreGuard: return "食人魔卫兵";
                case EnemyKind.OgreWarlord: return "独眼督军";
                default: return kind.ToString();
            }
        }

        public static IReadOnlyList<WaveGroup> GetWave(int zeroBasedWave)
        {
            if (zeroBasedWave < 0 || zeroBasedWave >= MaxWaves)
            {
                throw new ArgumentOutOfRangeException(nameof(zeroBasedWave));
            }

            switch (zeroBasedWave)
            {
                case 0:
                    return new[] { new WaveGroup(EnemyKind.Grunt, 6) };
                case 1:
                    return new[] { new WaveGroup(EnemyKind.Grunt, 6), new WaveGroup(EnemyKind.Wolf, 5) };
                case 2:
                    return new[] { new WaveGroup(EnemyKind.Grunt, 8), new WaveGroup(EnemyKind.Wolf, 6) };
                case 3:
                    return new[] { new WaveGroup(EnemyKind.Grunt, 6), new WaveGroup(EnemyKind.Wolf, 6), new WaveGroup(EnemyKind.OgreGuard, 1) };
                default:
                    return new[] { new WaveGroup(EnemyKind.Grunt, 6), new WaveGroup(EnemyKind.Wolf, 6), new WaveGroup(EnemyKind.OgreWarlord, 1) };
            }
        }

        public static int CountEnemiesInWave(int zeroBasedWave)
        {
            int count = 0;
            IReadOnlyList<WaveGroup> groups = GetWave(zeroBasedWave);
            for (int i = 0; i < groups.Count; i++)
            {
                count += groups[i].Count;
            }

            return count;
        }

        public static int WaveClearBonus(int oneBasedWave)
        {
            return 20 + 6 * Math.Max(1, oneBasedWave);
        }

        public static bool CanAfford(int gold, int cost)
        {
            return cost >= 0 && gold >= cost;
        }

        public static int ClampLivesAfterLeak(int lives, int leakDamage)
        {
            return Math.Max(0, lives - Math.Max(0, leakDamage));
        }

        public static bool WaveLeadsToVictory(int clearedWaveCount, int lives)
        {
            return clearedWaveCount >= MaxWaves && lives > 0;
        }
    }

    public readonly struct TargetCandidate
    {
        public readonly int Id;
        public readonly float PathProgress;
        public readonly float SqrDistance;

        public TargetCandidate(int id, float pathProgress, float sqrDistance)
        {
            Id = id;
            PathProgress = pathProgress;
            SqrDistance = sqrDistance;
        }
    }

    public static class TargetingRules
    {
        public const float ProgressEpsilon = 0.0001f;

        /// <summary>Returns the best candidate index, or -1 when no candidate is in range.</summary>
        public static int ChooseBest(IReadOnlyList<TargetCandidate> candidates, float rangeSqr)
        {
            int bestIndex = -1;
            for (int i = 0; i < candidates.Count; i++)
            {
                TargetCandidate c = candidates[i];
                if (c.SqrDistance > rangeSqr)
                {
                    continue;
                }

                if (bestIndex < 0 || IsBetter(c, candidates[bestIndex]))
                {
                    bestIndex = i;
                }
            }

            return bestIndex;
        }

        public static bool IsBetter(TargetCandidate candidate, TargetCandidate currentBest)
        {
            if (candidate.PathProgress > currentBest.PathProgress + ProgressEpsilon)
            {
                return true;
            }

            if (candidate.PathProgress < currentBest.PathProgress - ProgressEpsilon)
            {
                return false;
            }

            return candidate.Id < currentBest.Id;
        }
    }
}
