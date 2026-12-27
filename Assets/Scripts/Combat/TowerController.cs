using System.Collections.Generic;
using UnityEngine;

namespace Emberwatch
{
    /// <summary>
    /// A tower is one Meshy character standing on a pad. Attacks are timed here; the actual
    /// damage is carried by a projectile so a kill in flight can be resolved consistently.
    /// </summary>
    public sealed class TowerController : MonoBehaviour
    {
        public TowerPad Pad { get; private set; }
        public TowerKind Kind { get; private set; }
        public int Level { get; private set; }
        public int TotalInvested { get; private set; }
        public TowerStats Stats { get { return Balance.GetTowerStats(Kind, Level); } }
        public float Range { get { return Stats.Range; } }

        private GameManager _manager;
        private string _charId;
        private float _height;
        private Transform _visualRoot;
        private LineRenderer _rangeRing;
        private bool _rangeVisible;
        private float _cooldown;
        private float _pulse;
        private float _currentYaw;
        private float _desiredYaw;
        private float _initialYaw;
        private float _yawVelocity;
        private float _actionRemaining;
        private CharacterAnimation _animation;
        private readonly List<TargetCandidate> _candidates = new List<TargetCandidate>();

        public void Initialize(GameManager manager, TowerPad pad, TowerKind kind)
        {
            _manager = manager;
            Pad = pad;
            Kind = kind;
            Level = 1;
            TotalInvested = Balance.TowerCost(kind);
            _charId = CharacterCatalog.ForTower(kind);
            _height = CharacterVisualFactory.HeightFor(_charId, 1f);

            _visualRoot = new GameObject("Visual").transform;
            _visualRoot.SetParent(transform, false);
            _visualRoot.localPosition = Vector3.zero;
            manager.Visuals.CreateWrapper(_charId, 1f, Color.white, _visualRoot);
            _animation = _visualRoot.GetComponentInChildren<CharacterAnimation>(true);
            if (_animation != null && _animation.HasIdle)
            {
                _animation.PlayIdle(1f);
            }

            Vector2 toRoad = ArenaLayout.NearestPathPoint(new Vector2(transform.position.x, transform.position.z))
                             - new Vector2(transform.position.x, transform.position.z);
            _initialYaw = toRoad.sqrMagnitude > 0.0001f ? Mathf.Atan2(toRoad.x, toRoad.y) * Mathf.Rad2Deg : 0f;
            _currentYaw = _initialYaw;
            _desiredYaw = _initialYaw;
            _visualRoot.localRotation = Quaternion.Euler(0f, _currentYaw, 0f);
            _cooldown = 0.25f;

            Color ringColor = Kind == TowerKind.Ranger ? VisualPalette.Gold : VisualPalette.Cyan;
            _rangeRing = VisualPalette.CreateGroundRing(transform, "RangeRing",
                new Vector3(0f, -ArenaLayout.PadTopY + 0.212f, 0f), Stats.Range, ringColor, 0.065f, 80);
            _rangeRing.gameObject.SetActive(false);
        }

        public void Upgrade()
        {
            if (Level >= Balance.MaxTowerLevel)
            {
                return;
            }

            Level++;
            TotalInvested += Balance.UpgradeCost(Kind, Level - 1);
            _pulse = 1f;
            RefreshRangeRing();
        }

        public void SetRangeVisible(bool visible)
        {
            _rangeVisible = visible;
            if (_rangeRing != null)
            {
                _rangeRing.gameObject.SetActive(visible);
            }
        }

        private void RefreshRangeRing()
        {
            if (_rangeRing == null)
            {
                return;
            }

            float radius = Stats.Range;
            const int segments = 80;
            for (int i = 0; i < segments; i++)
            {
                float angle = (i / (float)segments) * Mathf.PI * 2f;
                _rangeRing.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius));
            }
        }

        private void Update()
        {
            if (_manager == null || !_manager.IsBattlePhase || _manager.IsPaused)
            {
                return;
            }

            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            EnemyController target = null;
            if (_manager.Phase == GamePhase.Combat)
            {
                _cooldown = Mathf.Max(0f, _cooldown - dt);
                if (_cooldown <= 0f)
                {
                    target = FindTarget();
                    if (target != null)
                    {
                        FireAt(target);
                    }
                }
            }

            _actionRemaining = Mathf.Max(0f, _actionRemaining - dt);
            if (_actionRemaining <= 0f && _animation != null && _animation.HasIdle)
            {
                _animation.PlayIdle(1f);
            }

            if (target != null)
            {
                Vector3 toTarget = target.transform.position - transform.position;
                _desiredYaw = Mathf.Atan2(toTarget.x, toTarget.z) * Mathf.Rad2Deg;
            }
            else
            {
                _desiredYaw = _initialYaw;
            }

            _currentYaw = Mathf.SmoothDampAngle(_currentYaw, _desiredYaw, ref _yawVelocity, 0.16f, 260f, dt);
            _pulse = Mathf.Max(0f, _pulse - dt * 5.2f);
            _visualRoot.localPosition = Vector3.zero;
            _visualRoot.localRotation = Quaternion.Euler(0f, _currentYaw, 0f);
            float scale = 1f + _pulse * 0.035f;
            _visualRoot.localScale = new Vector3(scale, 1f + _pulse * 0.05f, scale);
        }

        private EnemyController FindTarget()
        {
            IReadOnlyList<EnemyController> enemies = _manager.Enemies;
            _candidates.Clear();
            for (int i = 0; i < enemies.Count; i++)
            {
                EnemyController enemy = enemies[i];
                if (enemy == null || !enemy.IsAlive)
                {
                    continue;
                }

                Vector3 delta = enemy.transform.position - transform.position;
                delta.y = 0f;
                _candidates.Add(new TargetCandidate(enemy.Id, enemy.PathProgress, delta.sqrMagnitude));
            }

            int best = TargetingRules.ChooseBest(_candidates, Stats.Range * Stats.Range);
            if (best < 0)
            {
                return null;
            }

            int bestId = _candidates[best].Id;
            for (int i = 0; i < enemies.Count; i++)
            {
                if (enemies[i] != null && enemies[i].Id == bestId)
                {
                    return enemies[i];
                }
            }

            return null;
        }

        private void FireAt(EnemyController target)
        {
            _cooldown = Stats.Interval;
            _pulse = 1f;
            Vector3 forward = target.transform.position - transform.position;
            forward.y = 0f;
            if (forward.sqrMagnitude > 0.0001f)
            {
                forward.Normalize();
            }

            Vector3 origin = transform.position + Vector3.up * (_height * 0.60f) + forward * 0.32f;
            _manager.SpawnProjectile(Kind, origin, target, Stats.Damage, Stats.SplashRadius, Stats.ProjectileSpeed);
            _manager.PlayTowerAttackSound(Kind);

            if (_animation != null && _animation.HasAttack && _animation.AttackLength > 0.01f)
            {
                float desiredDuration = Mathf.Max(0.2f, Stats.Interval * 0.95f);
                // Ranger fires every 0.65s while its Archery_Shot source is 5s long, so allow
                // a brisk playback rate that completes the draw-and-release before the next shot.
                float speed = Mathf.Clamp(_animation.AttackLength / desiredDuration, 1f, 9f);
                _actionRemaining = Mathf.Max(0.12f, _animation.PlayAttack(speed));
            }
        }
    }
}
