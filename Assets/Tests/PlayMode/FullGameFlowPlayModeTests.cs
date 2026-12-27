using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Emberwatch.Tests
{
    public sealed class FullGameFlowPlayModeTests
    {
        private static string ArtifactDirectory
        {
            get { return Path.GetFullPath(Path.Combine(Application.dataPath, "..", "TestArtifacts")); }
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
        public IEnumerator AllFiveMeshyCharacters_LoadAtAuthoredMetreHeight()
        {
            yield return WaitForManager();
            GameManager manager = GameManager.Instance;
            Assert.IsTrue(manager.HasAllMeshyAssets(), "All five FBX models and base-colour textures must exist.");
            Screen.SetResolution(1600, 900, false);
            yield return null;

            for (int i = 0; i < CharacterCatalog.AllIds.Length; i++)
            {
                string id = CharacterCatalog.AllIds[i];
                CharacterDef def = CharacterCatalog.Get(id);
                GameObject parent = new GameObject("AssetProof_" + id);
                parent.transform.position = Vector3.zero;
                GameObject wrapper = manager.Visuals.CreateWrapper(id, 1f, Color.white, parent.transform);
                yield return null;

                Assert.IsNull(wrapper.transform.Find("MISSING_MESHY_MODEL"), "A placeholder was used for " + id);
                SkinnedMeshRenderer skinned = wrapper.GetComponentInChildren<SkinnedMeshRenderer>(true);
                Assert.IsNotNull(skinned, id + " should be a skinned Meshy character");
                Assert.IsNotNull(skinned.sharedMesh, id + " should have a skinned mesh");
                Transform pivot = wrapper.transform.Find("RigPivot");
                Assert.IsNotNull(pivot, id + " should have a RigPivot");
                Assert.That(pivot.localScale.x, Is.EqualTo(1f).Within(0.001f), id + " uses authored rig metres and extraScale 1");
                Renderer[] renderers = wrapper.GetComponentsInChildren<Renderer>(true);
                Assert.Greater(renderers.Length, 0, "No renderer for " + id);

                // Animated SkinnedMeshRenderer.bounds are deliberately conservative and can
                // exceed the geometric silhouette. Use the actual skeleton's vertical span
                // as the metre-scale sanity check instead (rejects 0.01x or 100x rigs).
                float minBoneY = float.MaxValue;
                float maxBoneY = float.MinValue;
                Assert.Greater(skinned.bones.Length, 0, "No skeleton bones for " + id);
                foreach (Transform bone in skinned.bones)
                {
                    Assert.IsNotNull(bone, id + " has a null skeleton bone");
                    minBoneY = Mathf.Min(minBoneY, bone.position.y);
                    maxBoneY = Mathf.Max(maxBoneY, bone.position.y);
                }

                float boneSpan = maxBoneY - minBoneY;
                Assert.That(boneSpan, Is.InRange(def.TargetHeight * 0.35f, def.TargetHeight * 1.25f),
                    id + " skeleton span should be in authored metres, not collapsed or unscaled");
                Assert.That(minBoneY, Is.InRange(-0.2f, def.TargetHeight * 0.6f),
                    id + " feet bones should sit near the wrapper origin, not metres below/above");
                foreach (Renderer renderer in renderers)
                {
                    if (renderer is ParticleSystemRenderer || renderer is LineRenderer || renderer is TrailRenderer)
                    {
                        continue;
                    }

                    Assert.IsNotNull(renderer.sharedMaterial, id + " renderer has no material");
                    Assert.IsNotNull(renderer.sharedMaterial.mainTexture, id + " material has no Meshy texture");
                }

                UnityEngine.Object.Destroy(parent);
                yield return null;
            }

            Assert.AreEqual(0, manager.Visuals.MissingAssetCount, "No Meshy character should fall back to a placeholder.");
        }

        [UnityTest]
        public IEnumerator VictoryPath_BuildsUpgradesPausesAndClearsAllFiveWaves()
        {
            yield return WaitForManager();
            GameManager manager = GameManager.Instance;
            Assert.IsTrue(manager.HasAllMeshyAssets(), "Meshy assets are required for the full-flow test.");
            Screen.SetResolution(1600, 900, false);
            yield return null;
            yield return null;

            Assert.AreEqual(GamePhase.MainMenu, manager.Phase);
            yield return Capture("01-menu.png");

            manager.StartGame();
            yield return null;
            Assert.AreEqual(GamePhase.Preparation, manager.Phase);
            Assert.AreEqual(Balance.StartingGold, manager.Gold);
            Assert.AreEqual(Balance.StartingLives, manager.Lives);

            manager.AddGold(5000);
            for (int i = 0; i < manager.Pads.Length; i++)
            {
                TowerKind kind = i % 2 == 0 ? TowerKind.Ranger : TowerKind.Mage;
                manager.SelectPad(manager.Pads[i]);
                Assert.IsTrue(manager.TryBuild(manager.Pads[i], kind), "Build pad " + i);
                TowerController tower = manager.Pads[i].Tower;
                Assert.IsNotNull(tower);
                Assert.AreEqual(kind, tower.Kind);
                Assert.IsTrue(manager.TryUpgrade(tower));
                Assert.IsTrue(manager.TryUpgrade(tower));
                Assert.AreEqual(3, tower.Level);
            }

            Assert.AreEqual(6, manager.Towers.Count);
            Assert.AreEqual(4130, manager.Gold, "Start + granted gold - all six level-three towers");
            foreach (TowerPad pad in manager.Pads)
            {
                Assert.IsNotNull(pad.Tower);
                Assert.AreEqual(3, pad.Tower.Level);
            }

            // Let the start banner, any build feedback and the opening build rings finish
            // so the clean preparation/selection screenshots show the real idle UI.
            yield return new WaitForSecondsRealtime(2.45f);
            manager.ClearSelection();
            yield return null;
            yield return null;
            yield return Capture("02-preparation.png");

            manager.SelectTower(manager.Pads[0].Tower);
            yield return null;
            yield return null;
            yield return Capture("03-tower-selected.png");

            manager.ClearSelection();
            manager.TogglePause();
            yield return null;
            Assert.IsTrue(manager.IsPaused);
            Assert.AreEqual(0f, Time.timeScale, 0.0001f);
            yield return Capture("07-pause.png");
            manager.TogglePause();
            yield return null;
            Assert.IsFalse(manager.IsPaused);
            Assert.AreEqual(1f, Time.timeScale, 0.0001f);

            manager.ToggleSpeed();
            Assert.AreEqual(2, manager.Speed);
            Assert.AreEqual(2f, Time.timeScale, 0.0001f);
            manager.ToggleSpeed();
            Assert.AreEqual(1, manager.Speed);
            Assert.AreEqual(1f, Time.timeScale, 0.0001f);

            // Compress the real-time wait for CI; pause/resume logic was exercised above
            // at normal speed. All waves, movement, projectiles and rewards stay real.
            Time.timeScale = 5f;
            for (int wave = 0; wave < Balance.MaxWaves; wave++)
            {
                Assert.AreEqual(GamePhase.Preparation, manager.Phase, "Preparation before wave " + (wave + 1));
                Assert.AreEqual(wave, manager.WaveIndex, "Wave index before wave " + (wave + 1));
                manager.StartNextWave();
                Assert.AreEqual(GamePhase.Combat, manager.Phase, "Combat after starting wave " + (wave + 1));

                if (wave == 0)
                {
                    yield return WaitUntil(() => manager.Enemies.Count >= 3, 12f, "first wave enemies spawned");
                    yield return Capture("04-combat.png");
                }

                if (wave == Balance.MaxWaves - 1)
                {
                    yield return WaitUntil(() => manager.Boss != null || manager.Phase != GamePhase.Combat, 35f, "warlord spawned");
                    if (manager.Phase == GamePhase.Combat && manager.Boss != null && manager.Boss.IsAlive)
                    {
                        float previous = Time.timeScale;
                        Time.timeScale = 0f;
                        yield return null;
                        yield return null;
                        Assert.IsTrue(manager.Boss.IsAlive);
                        Assert.Greater(manager.Boss.Health, 0f);
                        yield return Capture("05-boss.png");
                        Time.timeScale = previous;
                    }
                }

                yield return WaitUntil(() => manager.Phase == GamePhase.Preparation || manager.Phase == GamePhase.Victory ||
                                           manager.Phase == GamePhase.Defeat, 45f, "wave " + (wave + 1) + " resolved");
                if (manager.Phase == GamePhase.Defeat)
                {
                    Assert.Fail("Defeat during the upgraded six-tower victory path at wave " + (wave + 1));
                }

                if (manager.Phase == GamePhase.Victory)
                {
                    Assert.AreEqual(Balance.MaxWaves - 1, wave, "Victory may only arrive after the fifth wave");
                    break;
                }
            }

            Assert.AreEqual(GamePhase.Victory, manager.Phase, "Six level-three towers should beat all five waves");
            Assert.AreEqual(0f, Time.timeScale, 0.0001f);
            Assert.AreEqual(0, manager.Visuals.MissingAssetCount, "No Meshy asset fell back to a placeholder during play");
            yield return null;
            yield return null;
            yield return Capture("06-victory.png");

            manager.Restart();
            yield return null;
            Assert.AreEqual(GamePhase.Preparation, manager.Phase);
            Assert.AreEqual(Balance.StartingGold, manager.Gold);
            Assert.AreEqual(Balance.StartingLives, manager.Lives);
            Assert.AreEqual(0, manager.Kills);
            Assert.AreEqual(0, manager.WaveIndex);
            Assert.AreEqual(0, manager.Towers.Count);
            Assert.AreEqual(0, manager.Enemies.Count);
            Assert.AreEqual(0, manager.PendingSpawnCount);
            Assert.AreEqual(1f, Time.timeScale, 0.0001f);
            foreach (TowerPad pad in manager.Pads)
            {
                Assert.IsTrue(pad.IsEmpty, "Restart must clear every pad");
            }
        }

        [UnityTest]
        public IEnumerator DefeatPath_LeakLowersLivesThenRestartResetsTheRun()
        {
            yield return WaitForManager();
            GameManager manager = GameManager.Instance;
            Screen.SetResolution(1600, 900, false);
            yield return null;

            manager.StartGame();
            Assert.AreEqual(GamePhase.Preparation, manager.Phase);
            manager.StartNextWave();
            Assert.AreEqual(GamePhase.Combat, manager.Phase);

            Time.timeScale = 8f;
            yield return WaitUntil(() => manager.Lives < Balance.StartingLives || manager.Phase == GamePhase.Defeat,
                15f, "the first undefended grunt reaches the portal");
            Assert.GreaterOrEqual(manager.Lives, 0);
            Assert.Less(manager.Lives, Balance.StartingLives, "A leaked grunt must cost portal life");
            Assert.AreEqual(0, manager.Kills, "No towers were built, so no enemy should be killed");
            Assert.AreEqual(GamePhase.Combat, manager.Phase, "One grunt leak must not end a 20-life run");

            Time.timeScale = 1f;
            manager.LoseLives(999);
            yield return null;
            Assert.AreEqual(GamePhase.Defeat, manager.Phase);
            Assert.AreEqual(0, manager.Lives);
            Assert.AreEqual(0f, Time.timeScale, 0.0001f);
            yield return null;
            yield return Capture("08-defeat.png");

            manager.Restart();
            yield return null;
            Assert.AreEqual(GamePhase.Preparation, manager.Phase);
            Assert.AreEqual(Balance.StartingLives, manager.Lives);
            Assert.AreEqual(Balance.StartingGold, manager.Gold);
            Assert.AreEqual(1f, Time.timeScale, 0.0001f);
            Assert.AreEqual(0, manager.Enemies.Count);
            Assert.AreEqual(0, manager.PendingSpawnCount);
        }

        private static IEnumerator WaitForManager()
        {
            float deadline = Time.realtimeSinceStartup + 15f;
            while (GameManager.Instance == null && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.IsNotNull(GameManager.Instance, "GameBootstrap did not create GameManager");
            yield return null;
        }

        private static IEnumerator WaitUntil(Func<bool> condition, float timeoutSeconds, string label)
        {
            float deadline = Time.realtimeSinceStartup + timeoutSeconds;
            while (!condition() && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.IsTrue(condition(), "Timed out after " + timeoutSeconds.ToString("0.#") + "s waiting for: " + label);
        }

        private static IEnumerator Capture(string fileName)
        {
            Directory.CreateDirectory(ArtifactDirectory);
            string path = Path.Combine(ArtifactDirectory, fileName);
            if (File.Exists(path))
            {
                File.Delete(path);
            }

            yield return null;
            Assert.IsTrue(GameManager.Instance.UI.CaptureToPng(path, 1600, 900), "CaptureToPng failed for " + fileName);
            yield return null;
            Assert.IsTrue(File.Exists(path), "Screenshot was not written: " + path);
            Assert.Greater(new FileInfo(path).Length, 1024, "Screenshot looks empty: " + path);
        }
    }
}
