using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Emberwatch
{
    /// <summary>
    /// The single owner of a run. World clicking, HUD buttons and PlayMode tests all enter
    /// through the same build/upgrade/wave methods; scene objects only mirror this state.
    /// </summary>
    public sealed class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public event Action Changed;
        public event Action<string> ToastRequested;

        public GamePhase Phase { get; private set; } = GamePhase.MainMenu;
        public bool IsPaused { get; private set; }
        public int Speed { get; private set; } = 1;
        public int Gold { get; private set; }
        public int Lives { get; private set; }
        public int WaveIndex { get; private set; }
        public int Kills { get; private set; }
        public float PrepTime { get; private set; }
        public int PendingSpawnCount { get { return _pendingSpawns.Count; } }
        public int AliveEnemyCount { get { return _enemies.Count; } }
        public TowerPad SelectedPad { get; private set; }
        public TowerController SelectedTower { get; private set; }
        public TowerPad[] Pads { get; private set; }
        public Camera GameCamera { get; private set; }
        public EnemyController Boss { get; private set; }
        public CharacterVisualFactory Visuals { get; private set; }
        public ProceduralAudio Audio { get; private set; }
        public Transform EntitiesRoot { get; private set; }
        public Transform ProjectileRoot { get; private set; }
        public Transform VfxRoot { get; private set; }
        public GameUI UI { get; private set; }
        public IReadOnlyList<TowerController> Towers { get { return _towers; } }
        public IReadOnlyList<EnemyController> Enemies { get { return _enemies; } }
        public float PrepSecondsForDisplay { get { return Phase == GamePhase.Preparation && WaveIndex == 0 ? Balance.StartingPreparationSeconds : Balance.BetweenWavePreparationSeconds; } }

        public bool IsBattlePhase
        {
            get { return Phase == GamePhase.Preparation || Phase == GamePhase.Combat; }
        }

        private readonly List<EnemyController> _enemies = new List<EnemyController>();
        private readonly List<TowerController> _towers = new List<TowerController>();
        private readonly List<Projectile> _projectiles = new List<Projectile>();
        private readonly List<EnemyKind> _pendingSpawns = new List<EnemyKind>();
        private readonly List<RaycastResult> _uiRaycastResults = new List<RaycastResult>();
        private ArenaBuildResult _arena;
        private Transform _portalCrystal;
        private Vector3 _portalCrystalLocalBase;
        private Light _portalLight;
        private float _spawnTimer;
        private int _nextEnemyId = 1;
        private bool _initialized;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            UIFactory.Initialize();
            Application.targetFrameRate = 60;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            Visuals = new CharacterVisualFactory();
            Audio = gameObject.AddComponent<ProceduralAudio>();
            Audio.Initialize();

            VfxRoot = new GameObject("Vfx").transform;
            VfxRoot.SetParent(transform, false);

            EntitiesRoot = new GameObject("Entities").transform;
            EntitiesRoot.SetParent(transform, false);
            ProjectileRoot = new GameObject("Projectiles").transform;
            ProjectileRoot.SetParent(transform, false);

            _arena = ArenaBuilder.Build(transform);
            Pads = _arena.Pads;
            GameCamera = _arena.Camera;
            _portalCrystal = _arena.PortalCrystal;
            _portalCrystalLocalBase = _portalCrystal != null ? _portalCrystal.localPosition : Vector3.zero;
            _portalLight = _arena.PortalLight;

            Gold = Balance.StartingGold;
            Lives = Balance.StartingLives;

            GameObject uiObject = new GameObject("GameUI");
            uiObject.transform.SetParent(transform, false);
            UI = uiObject.AddComponent<GameUI>();
            UI.Build(this);

            _initialized = true;
            EnterMenu();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            Time.timeScale = 1f;
        }

        private void Update()
        {
            AnimatePortal();

            if (!_initialized)
            {
                return;
            }

            if (Phase == GamePhase.MainMenu)
            {
                if (Input.GetKeyDown(KeyCode.Return))
                {
                    StartGame();
                }

                return;
            }

            if (Phase == GamePhase.Victory || Phase == GamePhase.Defeat)
            {
                if (Input.GetKeyDown(KeyCode.Return))
                {
                    Restart();
                }

                return;
            }

            HandleHotkeys();

            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
            {
                TogglePause();
            }

            if (IsPaused)
            {
                return;
            }

            HandleWorldPointer();

            if (Phase == GamePhase.Preparation)
            {
                PrepTime = Mathf.Max(0f, PrepTime - Time.deltaTime);
                if (PrepTime <= 0f)
                {
                    StartNextWave();
                }
            }
            else if (Phase == GamePhase.Combat)
            {
                TickSpawning();
            }
        }

        private void AnimatePortal()
        {
            float time = Time.unscaledTime;
            // v3 uses a fixed high-detail crystal shrine instead of the old floating primitive
            // crystal, so the sculpture stays grounded while its light and orbit shards move.
            if (_portalCrystal != null)
            {
                _portalCrystal.localPosition = _portalCrystalLocalBase + Vector3.up * (Mathf.Sin(time * 1.7f) * 0.12f);
                _portalCrystal.Rotate(Vector3.up, 24f * Time.unscaledDeltaTime, Space.World);
            }

            if (_portalLight != null)
            {
                _portalLight.intensity = 2.7f + Mathf.Sin(time * 2.4f) * 0.45f;
            }
        }

        private void HandleHotkeys()
        {
            if (Input.GetKeyDown(KeyCode.Alpha1))
            {
                TryBuildFromSelectedPad(TowerKind.Ranger);
            }

            if (Input.GetKeyDown(KeyCode.Alpha2))
            {
                TryBuildFromSelectedPad(TowerKind.Mage);
            }

            if (Input.GetKeyDown(KeyCode.U))
            {
                if (SelectedTower != null)
                {
                    TryUpgrade(SelectedTower);
                }
                else
                {
                    Toast("先选择一座已建成的防御塔");
                }
            }

            if (Input.GetKeyDown(KeyCode.Space))
            {
                if (Phase == GamePhase.Preparation)
                {
                    StartNextWave();
                }
                else if (Phase == GamePhase.Combat)
                {
                    Toast("本波尚未结束");
                }
            }

            if (Input.GetKeyDown(KeyCode.Tab))
            {
                ToggleSpeed();
            }

            if (Input.GetKeyDown(KeyCode.M))
            {
                ToggleMute();
            }
        }

        private void HandleWorldPointer()
        {
            if (IsPaused)
            {
                return;
            }

            if (Input.GetMouseButtonDown(1))
            {
                if (SelectedPad != null || SelectedTower != null)
                {
                    ClearSelection();
                }

                return;
            }

            if (!Input.GetMouseButtonDown(0))
            {
                return;
            }

            if (IsPointerOverUi())
            {
                return;
            }

            if (GameCamera == null)
            {
                return;
            }

            Ray ray = GameCamera.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit, 100f))
            {
                TowerPad pad = hit.collider.GetComponentInParent<TowerPad>();
                if (pad != null)
                {
                    if (pad.Tower != null)
                    {
                        SelectTower(pad.Tower);
                    }
                    else
                    {
                        SelectPad(pad);
                    }

                    return;
                }
            }

            if (SelectedPad != null || SelectedTower != null)
            {
                ClearSelection();
            }
        }

        /// <summary>
        /// EventSystem.IsPointerOverGameObject relies on per-pointer state that can stay
        /// stale after a full-screen menu is disabled in WebGL. A fresh graphic raycast
        /// at the current mouse position is deterministic across editor, native and WebGL.
        /// </summary>
        private bool IsPointerOverUi()
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null)
            {
                return false;
            }

            PointerEventData pointer = new PointerEventData(eventSystem) { position = Input.mousePosition };
            _uiRaycastResults.Clear();
            eventSystem.RaycastAll(pointer, _uiRaycastResults);
            return _uiRaycastResults.Count > 0;
        }

        public void StartGame()
        {
            CleanupEntities();
            ResetRunState();
            Phase = GamePhase.Preparation;
            PrepTime = Balance.StartingPreparationSeconds;
            Time.timeScale = 1f;
            ClearSelectionInternal();
            Audio.Play(AudioCue.Horn, 0.55f);
            UI.ShowBanner("边关告急", "在空塔台布置游侠与法师，抵挡五波进攻");
            NotifyChanged();
        }

        public void Restart()
        {
            StartGame();
        }

        public void ReturnToMenu()
        {
            CleanupEntities();
            ResetRunState();
            Phase = GamePhase.MainMenu;
            Time.timeScale = 1f;
            ClearSelectionInternal();
            NotifyChanged();
        }

        private void EnterMenu()
        {
            Phase = GamePhase.MainMenu;
            ResetRunState();
            ClearSelectionInternal();
            NotifyChanged();
        }

        private void ResetRunState()
        {
            Gold = Balance.StartingGold;
            Lives = Balance.StartingLives;
            WaveIndex = 0;
            Kills = 0;
            PrepTime = 0f;
            Speed = 1;
            IsPaused = false;
            Time.timeScale = 1f;
            Boss = null;
            _spawnTimer = 0f;
            _pendingSpawns.Clear();
            _nextEnemyId = 1;
        }

        public void StartNextWave()
        {
            if (Phase != GamePhase.Preparation || IsPaused || WaveIndex < 0 || WaveIndex >= Balance.MaxWaves)
            {
                return;
            }

            _pendingSpawns.Clear();
            IReadOnlyList<WaveGroup> groups = Balance.GetWave(WaveIndex);
            for (int i = 0; i < groups.Count; i++)
            {
                for (int n = 0; n < groups[i].Count; n++)
                {
                    _pendingSpawns.Add(groups[i].Kind);
                }
            }

            Phase = GamePhase.Combat;
            _spawnTimer = Balance.FirstSpawnDelay;
            PrepTime = 0f;
            Audio.Play(AudioCue.Horn, 0.72f);
            UI.ShowBanner("第 " + (WaveIndex + 1) + " 波",
                WaveIndex == Balance.MaxWaves - 1 ? "独眼督军率领部落压境" : "守住传送门");
            NotifyChanged();
        }

        private void TickSpawning()
        {
            if (_pendingSpawns.Count == 0)
            {
                return;
            }

            _spawnTimer -= Time.deltaTime;
            if (_spawnTimer > 0f)
            {
                return;
            }

            EnemyKind kind = _pendingSpawns[0];
            _pendingSpawns.RemoveAt(0);
            SpawnEnemy(kind);
            _spawnTimer = _pendingSpawns.Count > 0
                ? Mathf.Max(0.15f, Balance.GetEnemyStats(_pendingSpawns[0]).SpawnGap)
                : 0f;
        }

        private void SpawnEnemy(EnemyKind kind)
        {
            GameObject enemyObject = new GameObject("Enemy_" + kind + "_" + _nextEnemyId);
            enemyObject.transform.SetParent(EntitiesRoot, false);
            EnemyController enemy = enemyObject.AddComponent<EnemyController>();
            int id = _nextEnemyId++;
            enemy.Initialize(this, id, kind);
            _enemies.Add(enemy);
            if (kind == EnemyKind.OgreWarlord)
            {
                Boss = enemy;
            }

            Vector3 spawnPosition = enemy.transform.position + Vector3.up * 0.9f;
            VfxManager.Burst(VfxRoot, spawnPosition, new Color(1f, 0.5f, 0.2f, 0.85f), 6, 1.4f, 0.22f, 0.38f);
        }

        public void OnEnemyResolved(EnemyController enemy, bool killed)
        {
            if (enemy == null || !_enemies.Remove(enemy))
            {
                return;
            }

            if (ReferenceEquals(Boss, enemy))
            {
                Boss = null;
            }

            Vector3 effectPosition = enemy.transform.position + Vector3.up * 0.8f;
            if (killed)
            {
                Kills++;
                Gold += enemy.Stats.Reward;
                VfxManager.Burst(VfxRoot, effectPosition, new Color(1f, 0.82f, 0.4f, 1f), 10, 2.4f, 0.18f, 0.45f);
                Audio.Play(AudioCue.Coin, 0.42f);
                NotifyChanged();
                CheckWaveCleared();
            }
            else
            {
                int leak = enemy.Stats.LeakDamage;
                Lives = Balance.ClampLivesAfterLeak(Lives, leak);
                Vector3 portalPosition = new Vector3(ArenaLayout.PortalPoint.x, ArenaLayout.PathTopY + 0.8f, ArenaLayout.PortalPoint.y);
                VfxManager.RingWave(VfxRoot, new Vector3(portalPosition.x, 0.19f, portalPosition.z), VisualPalette.Cyan, 1.0f, 2.6f, 0.42f, 0.12f);
                VfxManager.Burst(VfxRoot, portalPosition, VisualPalette.Cyan, 12, 2.5f, 0.22f, 0.5f);
                if (enemy.Kind == EnemyKind.OgreWarlord)
                {
                    UI.ShakeCamera(0.35f);
                }

                Audio.Play(AudioCue.PortalHit, 0.6f);
                if (Lives <= 0)
                {
                    EnterDefeat();
                    return;
                }

                Toast("-" + leak + " 传送门生命");
                NotifyChanged();
                CheckWaveCleared();
            }
        }

        private void CheckWaveCleared()
        {
            if (Phase != GamePhase.Combat)
            {
                return;
            }

            if (_pendingSpawns.Count == 0 && _enemies.Count == 0)
            {
                CompleteWave();
            }
        }

        private void CompleteWave()
        {
            int cleared = WaveIndex + 1;
            int bonus = Balance.WaveClearBonus(cleared);
            Gold += bonus;
            WaveIndex = cleared;

            if (Balance.WaveLeadsToVictory(cleared, Lives))
            {
                EnterVictory();
                return;
            }

            Phase = GamePhase.Preparation;
            PrepTime = Balance.BetweenWavePreparationSeconds;
            Audio.Play(AudioCue.Upgrade, 0.42f);
            UI.ShowBanner("第 " + cleared + " 波已击退", "清波奖励 +" + bonus + " 金币 · 准备下一波");
            NotifyChanged();
        }

        private void EnterVictory()
        {
            Phase = GamePhase.Victory;
            IsPaused = false;
            Time.timeScale = 0f;
            ClearProjectiles();
            Audio.Play(AudioCue.Victory, 0.8f);
            Vector3 portal = new Vector3(ArenaLayout.PortalPoint.x, 0.2f, ArenaLayout.PortalPoint.y);
            VfxManager.RingWave(VfxRoot, portal, VisualPalette.BrightGold, 1.0f, 5.5f, 0.9f, 0.13f);
            VfxManager.Burst(VfxRoot, portal + Vector3.up * 1.6f, VisualPalette.BrightGold, 26, 4f, 0.24f, 1.0f);
            NotifyChanged();
        }

        private void EnterDefeat()
        {
            Phase = GamePhase.Defeat;
            IsPaused = false;
            Time.timeScale = 0f;
            ClearProjectiles();
            Audio.Play(AudioCue.Defeat, 0.85f);
            NotifyChanged();
        }

        public void TogglePause()
        {
            if (Phase != GamePhase.Preparation && Phase != GamePhase.Combat)
            {
                return;
            }

            IsPaused = !IsPaused;
            Time.timeScale = IsPaused ? 0f : Speed;
            Audio.Play(AudioCue.Click, 0.4f);
            NotifyChanged();
        }

        public void SetPaused(bool paused)
        {
            if (!IsBattlePhase || IsPaused == paused)
            {
                return;
            }

            TogglePause();
        }

        public void ToggleSpeed()
        {
            if (!IsBattlePhase)
            {
                return;
            }

            Speed = Speed == 1 ? 2 : 1;
            if (!IsPaused)
            {
                Time.timeScale = Speed;
            }

            Audio.Play(AudioCue.Click, 0.3f);
            NotifyChanged();
        }

        public void ToggleMute()
        {
            Audio.ToggleMuted();
            Audio.Play(AudioCue.Click, 0.3f);
            NotifyChanged();
        }

        public void TryBuildFromSelectedPad(TowerKind kind)
        {
            if (SelectedPad != null && SelectedPad.Tower == null)
            {
                TryBuild(SelectedPad, kind);
                return;
            }

            if (SelectedTower != null)
            {
                Toast("这座塔台已经有防御塔");
                return;
            }

            Toast("先点击一个空塔台");
        }

        public bool TryBuild(TowerPad pad, TowerKind kind)
        {
            if (!IsBattlePhase || IsPaused)
            {
                return false;
            }

            if (pad == null || !IsPad(pad))
            {
                return false;
            }

            if (pad.Tower != null)
            {
                Toast("这座塔台已经有防御塔");
                return false;
            }

            int cost = Balance.TowerCost(kind);
            if (!Balance.CanAfford(Gold, cost))
            {
                Audio.Play(AudioCue.Deny, 0.45f);
                Toast("金币不足：还需要 " + (cost - Gold) + " 金币");
                return false;
            }

            Gold -= cost;
            GameObject towerObject = new GameObject("Tower_" + kind + "_" + pad.Index);
            towerObject.transform.SetParent(EntitiesRoot, false);
            towerObject.transform.position = pad.MountPoint;
            towerObject.transform.rotation = Quaternion.identity;
            TowerController tower = towerObject.AddComponent<TowerController>();
            tower.Initialize(this, pad, kind);
            pad.Tower = tower;
            _towers.Add(tower);
            SelectTower(tower);

            Vector3 ringPosition = new Vector3(pad.transform.position.x, 0.2f, pad.transform.position.z);
            VfxManager.RingWave(VfxRoot, ringPosition, KindColor(kind), 0.35f, 1.9f, 0.42f, 0.085f);
            VfxManager.Burst(VfxRoot, pad.MountPoint + Vector3.up * 0.6f, KindColor(kind), 10, 2.0f, 0.2f, 0.5f);
            Audio.Play(AudioCue.Build, 0.6f);
            NotifyChanged();
            return true;
        }

        public bool TryUpgrade(TowerController tower)
        {
            if (!IsBattlePhase || IsPaused || tower == null || !_towers.Contains(tower))
            {
                return false;
            }

            if (tower.Level >= Balance.MaxTowerLevel)
            {
                Toast("这座防御塔已满级");
                return false;
            }

            int cost = Balance.UpgradeCost(tower.Kind, tower.Level);
            if (!Balance.CanAfford(Gold, cost))
            {
                Audio.Play(AudioCue.Deny, 0.45f);
                Toast("金币不足：还需要 " + (cost - Gold) + " 金币");
                return false;
            }

            Gold -= cost;
            tower.Upgrade();
            SelectTower(tower);
            Vector3 ringPosition = new Vector3(tower.Pad.transform.position.x, 0.2f, tower.Pad.transform.position.z);
            VfxManager.RingWave(VfxRoot, ringPosition, KindColor(tower.Kind), 0.7f, 2.3f, 0.5f, 0.09f);
            VfxManager.Burst(VfxRoot, tower.transform.position + Vector3.up * 1.2f, VisualPalette.BrightGold, 14, 2.4f, 0.2f, 0.55f);
            Audio.Play(AudioCue.Upgrade, 0.6f);
            NotifyChanged();
            return true;
        }

        private bool IsPad(TowerPad pad)
        {
            for (int i = 0; i < Pads.Length; i++)
            {
                if (ReferenceEquals(Pads[i], pad))
                {
                    return true;
                }
            }

            return false;
        }

        private static Color KindColor(TowerKind kind)
        {
            return kind == TowerKind.Ranger ? VisualPalette.Gold : VisualPalette.Violet;
        }

        public void SelectPad(TowerPad pad)
        {
            if (!IsBattlePhase || pad == null || !IsPad(pad))
            {
                return;
            }

            if (pad.Tower != null)
            {
                SelectTower(pad.Tower);
                return;
            }

            ClearSelectionVisuals();
            SelectedPad = pad;
            SelectedTower = null;
            pad.SetHighlighted(true);
            Audio.Play(AudioCue.Click, 0.25f);
            NotifyChanged();
        }

        public void SelectTower(TowerController tower)
        {
            if (!IsBattlePhase || tower == null || tower.Pad == null)
            {
                return;
            }

            ClearSelectionVisuals();
            SelectedTower = tower;
            SelectedPad = tower.Pad;
            SelectedPad.SetHighlighted(true);
            SelectedTower.SetRangeVisible(true);
            NotifyChanged();
        }

        public void ClearSelection()
        {
            if (SelectedPad == null && SelectedTower == null)
            {
                return;
            }

            ClearSelectionInternal();
            NotifyChanged();
        }

        private void ClearSelectionInternal()
        {
            ClearSelectionVisuals();
            SelectedPad = null;
            SelectedTower = null;
        }

        private void ClearSelectionVisuals()
        {
            if (SelectedPad != null)
            {
                SelectedPad.SetHighlighted(false);
            }

            if (SelectedTower != null)
            {
                SelectedTower.SetRangeVisible(false);
            }
        }

        public void SpawnProjectile(TowerKind kind, Vector3 origin, EnemyController target, float damage, float splashRadius, float speed)
        {
            if (Phase != GamePhase.Combat || target == null || !target.IsAlive)
            {
                return;
            }

            GameObject projectileObject = new GameObject("Projectile_" + kind);
            projectileObject.transform.SetParent(ProjectileRoot, false);
            Projectile projectile = projectileObject.AddComponent<Projectile>();
            projectile.Initialize(this, kind, origin, target, damage, splashRadius, speed);
            _projectiles.Add(projectile);
        }

        public void PlayTowerAttackSound(TowerKind kind)
        {
            Audio.Play(kind == TowerKind.Ranger ? AudioCue.Bow : AudioCue.Magic, 0.42f);
        }

        public void ResolveProjectileImpact(TowerKind kind, Vector3 impactPoint, EnemyController target, float damage, float splashRadius)
        {
            if (Phase != GamePhase.Combat)
            {
                return;
            }

            EnemyController primary = (target != null && target.IsAlive) ? target : null;
            Vector3 groundPoint = new Vector3(impactPoint.x, 0.14f, impactPoint.z);

            if (kind == TowerKind.Ranger)
            {
                if (primary != null)
                {
                    primary.TakeDamage(damage);
                    VfxManager.Burst(VfxRoot, impactPoint, new Color(1f, 0.86f, 0.55f, 1f), 5, 1.4f, 0.15f, 0.28f);
                    Audio.Play(AudioCue.Hit, 0.3f);
                }
                else
                {
                    VfxManager.Burst(VfxRoot, impactPoint, new Color(0.8f, 0.75f, 0.65f, 0.5f), 2, 0.7f, 0.11f, 0.22f);
                }

                return;
            }

            EnemyController[] snapshot = _enemies.ToArray();
            if (primary != null)
            {
                primary.TakeDamage(damage);
            }

            float splashSqr = splashRadius * splashRadius;
            for (int i = 0; i < snapshot.Length; i++)
            {
                EnemyController enemy = snapshot[i];
                if (enemy == null || ReferenceEquals(enemy, primary) || !enemy.IsAlive)
                {
                    continue;
                }

                Vector3 delta = enemy.transform.position - groundPoint;
                delta.y = 0f;
                if (delta.sqrMagnitude <= splashSqr)
                {
                    enemy.TakeDamage(damage);
                }
            }

            VfxManager.RingWave(VfxRoot, groundPoint, VisualPalette.Violet, 0.35f, splashRadius, 0.38f, 0.09f);
            VfxManager.Burst(VfxRoot, impactPoint, new Color(0.72f, 0.52f, 1f, 1f), 14, 2.6f, 0.22f, 0.5f);
            Audio.Play(AudioCue.Hit, 0.34f);
        }

        public void AddGold(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            Gold += amount;
            NotifyChanged();
        }

        public void LoseLives(int amount)
        {
            if (amount <= 0 || !IsBattlePhase)
            {
                return;
            }

            Lives = Balance.ClampLivesAfterLeak(Lives, amount);
            if (Lives <= 0)
            {
                EnterDefeat();
            }
            else
            {
                NotifyChanged();
            }
        }

        public void ClearProjectiles()
        {
            for (int i = 0; i < _projectiles.Count; i++)
            {
                if (_projectiles[i] != null)
                {
                    Destroy(_projectiles[i].gameObject);
                }
            }

            _projectiles.Clear();
            if (ProjectileRoot != null)
            {
                for (int i = ProjectileRoot.childCount - 1; i >= 0; i--)
                {
                    Destroy(ProjectileRoot.GetChild(i).gameObject);
                }
            }
        }

        private void CleanupEntities()
        {
            ClearProjectiles();
            _enemies.Clear();
            _towers.Clear();
            _pendingSpawns.Clear();
            Boss = null;
            if (EntitiesRoot != null)
            {
                for (int i = EntitiesRoot.childCount - 1; i >= 0; i--)
                {
                    Destroy(EntitiesRoot.GetChild(i).gameObject);
                }
            }

            if (Pads != null)
            {
                for (int i = 0; i < Pads.Length; i++)
                {
                    Pads[i].Tower = null;
                    Pads[i].SetHighlighted(false);
                }
            }
        }

        public void Toast(string message)
        {
            ToastRequested?.Invoke(message);
        }

        public void NotifyChanged()
        {
            Changed?.Invoke();
        }

        public bool HasAllMeshyAssets()
        {
            if (Visuals == null || Visuals.MissingAssetCount > 0)
            {
                return false;
            }

            for (int i = 0; i < CharacterCatalog.AllIds.Length; i++)
            {
                CharacterDef def = CharacterCatalog.Get(CharacterCatalog.AllIds[i]);
                if (Resources.Load<GameObject>(def.ModelResource) == null ||
                    Resources.Load<Texture2D>(def.TextureResource) == null)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
