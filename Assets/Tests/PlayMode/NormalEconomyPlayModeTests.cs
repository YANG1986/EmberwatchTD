using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Emberwatch.Tests
{
    /// <summary>
    /// A second, non-cheated victory path: starts with the real 120 gold, buys towers and
    /// upgrades only when earned income allows it, and never calls AddGold or damages
    /// enemies directly. It plays at 5x speed but keeps all movement, projectiles, rewards
    /// and wave rules real.
    /// </summary>
    public sealed class NormalEconomyPlayModeTests
    {
        private struct Purchase
        {
            public readonly bool Build;
            public readonly TowerKind Kind;
            public readonly int Pad;

            public Purchase(bool build, TowerKind kind, int pad)
            {
                Build = build;
                Kind = kind;
                Pad = pad;
            }
        }

        [UnityTearDown]
        public IEnumerator ResetAfterTest()
        {
            Time.timeScale = 1f;
            if (GameManager.Instance != null)
            {
                GameManager.Instance.ReturnToMenu();
            }

            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator StartingGold_WithEarnedIncomeOnly_ClearsAllFiveWaves()
        {
            float deadline = Time.realtimeSinceStartup + 15f;
            while (GameManager.Instance == null && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            GameManager manager = GameManager.Instance;
            Assert.IsNotNull(manager);
            Assert.IsTrue(manager.HasAllMeshyAssets());

            List<Purchase> plan = BuildPlan();
            int nextPurchase = 0;

            manager.StartGame();
            Assert.AreEqual(Balance.StartingGold, manager.Gold);
            SpendWhatYouCan(manager, plan, ref nextPurchase);

            Time.timeScale = 5f;
            for (int wave = 0; wave < Balance.MaxWaves; wave++)
            {
                Assert.AreEqual(GamePhase.Preparation, manager.Phase, "Expected preparation before wave " + (wave + 1));
                Assert.AreEqual(wave, manager.WaveIndex);
                SpendWhatYouCan(manager, plan, ref nextPurchase);
                manager.StartNextWave();
                Assert.AreEqual(GamePhase.Combat, manager.Phase);

                float waveDeadline = Time.realtimeSinceStartup + 45f;
                while ((manager.Phase == GamePhase.Combat) && Time.realtimeSinceStartup < waveDeadline)
                {
                    SpendWhatYouCan(manager, plan, ref nextPurchase);
                    yield return null;
                }

                Assert.AreNotEqual(GamePhase.Combat, manager.Phase,
                    "Wave " + (wave + 1) + " did not resolve in time");
                Assert.AreNotEqual(GamePhase.Defeat, manager.Phase,
                    "The earned-income build order was defeated on wave " + (wave + 1)
                    + " (lives " + manager.Lives + ", gold " + manager.Gold + ")");
                if (manager.Phase == GamePhase.Victory)
                {
                    Assert.AreEqual(Balance.MaxWaves - 1, wave);
                    break;
                }
            }

            Assert.AreEqual(GamePhase.Victory, manager.Phase,
                "A simple earned-income build order should be able to clear all five waves");
            Assert.Greater(manager.Lives, 0);
            Assert.AreEqual(0, manager.Visuals.MissingAssetCount);

            int totalSpent = 0;
            for (int i = 0; i < manager.Pads.Length; i++)
            {
                if (manager.Pads[i].Tower != null)
                {
                    totalSpent += manager.Pads[i].Tower.TotalInvested;
                }
            }

            Assert.Greater(totalSpent, Balance.StartingGold, "Earned income must be used, not just the starting gold");
            Debug.Log("[Emberwatch] Earned-income run cleared 5 waves: lives=" + manager.Lives
                      + ", spent=" + totalSpent + ", remainingGold=" + manager.Gold
                      + ", purchases=" + nextPurchase + "/" + plan.Count);
        }

        private static List<Purchase> BuildPlan()
        {
            return new List<Purchase>
            {
                new Purchase(true, TowerKind.Ranger, 0),
                new Purchase(true, TowerKind.Ranger, 2),
                new Purchase(true, TowerKind.Ranger, 4),
                new Purchase(false, TowerKind.Ranger, 0),
                new Purchase(true, TowerKind.Ranger, 1),
                new Purchase(false, TowerKind.Ranger, 2),
                new Purchase(false, TowerKind.Ranger, 0),
                new Purchase(true, TowerKind.Ranger, 3),
                new Purchase(false, TowerKind.Ranger, 2),
                new Purchase(true, TowerKind.Mage, 5),
                new Purchase(false, TowerKind.Ranger, 4),
                new Purchase(false, TowerKind.Ranger, 1),
                new Purchase(false, TowerKind.Ranger, 3),
                new Purchase(false, TowerKind.Ranger, 4),
                new Purchase(false, TowerKind.Ranger, 3),
                new Purchase(false, TowerKind.Ranger, 1),
                new Purchase(false, TowerKind.Mage, 5),
                new Purchase(false, TowerKind.Mage, 5)
            };
        }

        private static void SpendWhatYouCan(GameManager manager, List<Purchase> plan, ref int nextPurchase)
        {
            while (nextPurchase < plan.Count)
            {
                Purchase purchase = plan[nextPurchase];
                TowerPad pad = manager.Pads[purchase.Pad];
                if (purchase.Build)
                {
                    if (pad.Tower != null)
                    {
                        nextPurchase++;
                        continue;
                    }

                    int cost = Balance.TowerCost(purchase.Kind);
                    if (manager.Gold < cost)
                    {
                        return;
                    }

                    manager.TryBuild(pad, purchase.Kind);
                    nextPurchase++;
                }
                else
                {
                    TowerController tower = pad.Tower;
                    if (tower == null || tower.Level >= Balance.MaxTowerLevel)
                    {
                        nextPurchase++;
                        continue;
                    }

                    int cost = Balance.UpgradeCost(tower.Kind, tower.Level);
                    if (manager.Gold < cost)
                    {
                        return;
                    }

                    manager.TryUpgrade(tower);
                    nextPurchase++;
                }
            }
        }
    }
}
