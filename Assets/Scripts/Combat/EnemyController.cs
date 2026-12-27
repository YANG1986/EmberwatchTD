using UnityEngine;
using UnityEngine.Rendering;

namespace Emberwatch
{
    /// <summary>
    /// One walking enemy: path progress, health, reward/leak resolution and the Meshy
    /// skeletal animations for walking, being hit and dying.
    /// </summary>
    public sealed class EnemyController : MonoBehaviour
    {
        public int Id { get; private set; }
        public EnemyKind Kind { get; private set; }
        public EnemyStats Stats { get; private set; }
        public float Health { get; private set; }
        public float MaxHealth { get; private set; }
        public float PathProgress { get; private set; }
        public bool IsAlive { get; private set; }
        public bool IsResolved { get { return !IsAlive; } }

        public Vector3 AimPoint
        {
            get { return transform.position + Vector3.up * _aimHeight; }
        }

        private GameManager _manager;
        private string _charId;
        private float _extraScale;
        private float _aimHeight;
        private float _laneOffset;
        private Transform _visualRoot;
        private GameObject _wrapper;
        private Renderer[] _renderers;
        private MaterialPropertyBlock _propertyBlock;
        private Color _baseTint;
        private Transform _barRoot;
        private Transform _barFill;
        private Material _barFillMaterial;
        private float _barWidth;
        private float _flash;
        private bool _flashApplied;
        private float _aliveTime;
        private float _deathElapsed;
        private float _deathDuration = 0.42f;
        private float _hitRemaining;
        private float _moveSpeed = 1f;
        private bool _wasKilled;
        private CharacterAnimation _animation;

        public void Initialize(GameManager manager, int id, EnemyKind kind)
        {
            _manager = manager;
            Id = id;
            Kind = kind;
            Stats = Balance.GetEnemyStats(kind);
            MaxHealth = Stats.MaxHealth;
            Health = MaxHealth;
            PathProgress = 0f;
            IsAlive = true;
            _charId = CharacterCatalog.ForEnemy(kind);
            _extraScale = Stats.VisualScale;
            _baseTint = CharacterCatalog.EnemyTint(kind);
            _aimHeight = CharacterVisualFactory.HeightFor(_charId, _extraScale) * 0.56f;
            _laneOffset = (kind == EnemyKind.OgreGuard || kind == EnemyKind.OgreWarlord)
                ? 0f
                : ((id * 37) % 5 - 2) * 0.11f;

            _visualRoot = new GameObject("Visual").transform;
            _visualRoot.SetParent(transform, false);
            _wrapper = manager.Visuals.CreateWrapper(_charId, _extraScale, _baseTint, _visualRoot);
            _renderers = _wrapper.GetComponentsInChildren<Renderer>(true);
            _propertyBlock = new MaterialPropertyBlock();
            _animation = _wrapper.GetComponentInChildren<CharacterAnimation>(true);
            _moveSpeed = CharacterCatalog.GetMotion(_charId).MoveSpeed;
            if (_animation != null)
            {
                if (_animation.HasMove)
                {
                    _animation.PlayMove(_moveSpeed);
                }
                else if (_animation.HasIdle)
                {
                    _animation.PlayIdle(1f);
                }
            }

            BuildHealthBar();
            SnapToRoute(true);
        }

        private void BuildHealthBar()
        {
            float width = Kind == EnemyKind.OgreWarlord ? 1.9f : (Kind == EnemyKind.OgreGuard ? 1.3f : 1.02f);
            _barWidth = width;
            float height = Kind == EnemyKind.OgreWarlord ? 0.16f : 0.11f;
            float head = CharacterVisualFactory.HeadHeightFor(_charId, _extraScale);

            GameObject barObject = new GameObject("HealthBar");
            barObject.transform.SetParent(transform, false);
            _barRoot = barObject.transform;
            _barRoot.localScale = Vector3.one;

            Material backgroundMaterial = VisualPalette.CreateLineMaterial(new Color(0.03f, 0.035f, 0.04f, 0.92f));
            Transform background = MakeQuad(_barRoot, "Back", new Vector3(0f, 0f, 0f), new Vector3(width + 0.08f, height + 0.05f, 1f), backgroundMaterial);
            background.SetAsFirstSibling();
            _barFillMaterial = VisualPalette.CreateLineMaterial(VisualPalette.Green);
            _barFill = MakeQuad(_barRoot, "Fill", new Vector3(0f, 0f, -0.02f), new Vector3(width, height, 1f), _barFillMaterial);
            _barRoot.position = transform.position + Vector3.up * head;
            UpdateHealthBar();
        }

        private Transform MakeQuad(Transform parent, string name, Vector3 localPosition, Vector3 localScale, Material material)
        {
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = name;
            Collider collider = quad.GetComponent<Collider>();
            if (collider != null)
            {
                Destroy(collider);
            }

            quad.transform.SetParent(parent, false);
            quad.transform.localPosition = localPosition;
            quad.transform.localRotation = Quaternion.identity;
            quad.transform.localScale = localScale;
            MeshRenderer renderer = quad.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return quad.transform;
        }

        private void UpdateHealthBar()
        {
            if (_barFill == null)
            {
                return;
            }

            float ratio = MaxHealth <= 0f ? 0f : Mathf.Clamp01(Health / MaxHealth);
            float fillWidth = _barWidth * ratio;
            _barFill.localScale = new Vector3(Mathf.Max(0.0001f, fillWidth), _barRoot.GetChild(0).localScale.y * 0.68f, 1f);
            _barFill.localPosition = new Vector3(-(_barWidth - fillWidth) * 0.5f, 0f, -0.02f);
            _barFillMaterial.color = ratio > 0.55f
                ? Color.Lerp(new Color(0.94f, 0.76f, 0.30f), VisualPalette.Green, (ratio - 0.55f) / 0.45f)
                : Color.Lerp(VisualPalette.Red, new Color(0.94f, 0.76f, 0.30f), ratio / 0.55f);
        }

        private void Update()
        {
            if (_manager == null)
            {
                return;
            }

            if (!IsAlive)
            {
                UpdateDeath();
                return;
            }

            float dt = Time.deltaTime;
            if (dt <= 0f || _manager.Phase != GamePhase.Combat)
            {
                if (_flash > 0f)
                {
                    _flash = Mathf.Max(0f, _flash - Time.unscaledDeltaTime * 6f);
                    ApplyFlash();
                }
                return;
            }

            _aliveTime += dt;
            PathProgress += Stats.Speed * dt;
            SnapToRoute(false);

            if (PathProgress >= ArenaLayout.Route.TotalLength)
            {
                ReachPortal();
                return;
            }

            _hitRemaining = Mathf.Max(0f, _hitRemaining - dt);
            if (_hitRemaining <= 0f && _animation != null && _animation.HasMove)
            {
                _animation.PlayMove(_moveSpeed);
            }

            UpdateVisualPose();

            if (_flash > 0f)
            {
                _flash = Mathf.Max(0f, _flash - Time.unscaledDeltaTime * 6f);
                ApplyFlash();
            }
        }

        private void LateUpdate()
        {
            if (_barRoot == null || !IsAlive || _manager == null)
            {
                return;
            }

            Camera camera = _manager.GameCamera;
            if (camera == null)
            {
                return;
            }

            _barRoot.position = transform.position + Vector3.up * CharacterVisualFactory.HeadHeightFor(_charId, _extraScale);
            _barRoot.rotation = camera.transform.rotation;
        }

        private void SnapToRoute(bool snapRotation)
        {
            Vector2 point = ArenaLayout.Route.Sample(PathProgress, out Vector2 direction);
            Vector2 perpendicular = new Vector2(-direction.y, direction.x);
            point += perpendicular * _laneOffset;
            transform.position = new Vector3(point.x, ArenaLayout.PathTopY, point.y);
            if (snapRotation && direction.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.LookRotation(new Vector3(direction.x, 0f, direction.y), Vector3.up);
            }
            else if (direction.sqrMagnitude > 0.0001f)
            {
                Quaternion desired = Quaternion.LookRotation(new Vector3(direction.x, 0f, direction.y), Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, desired, Mathf.Clamp01(Time.deltaTime * 7.5f));
            }
        }

        private void UpdateVisualPose()
        {
            float spawn = Mathf.SmoothStep(0.35f, 1f, Mathf.Clamp01(_aliveTime / 0.24f));
            float hit = 1f + _flash * 0.035f;
            _visualRoot.localPosition = Vector3.zero;
            _visualRoot.localRotation = Quaternion.identity;
            _visualRoot.localScale = Vector3.one * spawn * hit;
        }

        public void TakeDamage(float damage)
        {
            if (!IsAlive || damage <= 0f)
            {
                return;
            }

            Health -= damage;
            _flash = 1f;
            ApplyFlash();
            UpdateHealthBar();
            if (Health <= 0f)
            {
                Health = 0f;
                ResolveKilled();
            }
            else if (_hitRemaining <= 0f && _animation != null && _animation.HasHit)
            {
                // A short flinch layered between walk steps; do not re-trigger for every
                // projectile so a focused grunt still shows its gait.
                float hitLength = _animation.PlayHit(1.35f);
                _hitRemaining = Mathf.Clamp(hitLength, 0.25f, 0.6f);
            }
        }

        private void ApplyFlash()
        {
            if (_renderers == null)
            {
                return;
            }

            if (_flash <= 0f)
            {
                if (_flashApplied)
                {
                    for (int i = 0; i < _renderers.Length; i++)
                    {
                        if (_renderers[i] != null)
                        {
                            _renderers[i].SetPropertyBlock(null);
                        }
                    }

                    _flashApplied = false;
                }

                return;
            }

            Color color = Color.Lerp(_baseTint, Color.white, _flash);
            _propertyBlock.Clear();
            _propertyBlock.SetColor("_BaseColor", color);
            _propertyBlock.SetColor("_Color", color);
            for (int i = 0; i < _renderers.Length; i++)
            {
                Renderer renderer = _renderers[i];
                if (renderer == null || renderer is ParticleSystemRenderer || renderer is LineRenderer || renderer is TrailRenderer)
                {
                    continue;
                }

                renderer.SetPropertyBlock(_propertyBlock);
            }

            _flashApplied = true;
        }

        private void ResolveKilled()
        {
            IsAlive = false;
            _wasKilled = true;
            _deathElapsed = 0f;
            BeginDeathAnimation();
            HideBar();
            _manager.OnEnemyResolved(this, true);
        }

        private void ReachPortal()
        {
            if (!IsAlive)
            {
                return;
            }

            IsAlive = false;
            _wasKilled = false;
            _deathElapsed = 0f;
            BeginDeathAnimation();
            HideBar();
            _manager.OnEnemyResolved(this, false);
        }

        private void BeginDeathAnimation()
        {
            if (_animation != null && _animation.HasDeath)
            {
                _deathDuration = Mathf.Clamp(_animation.PlayDeath(1f), 0.42f, 3.2f);
            }
            else
            {
                _deathDuration = 0.42f;
            }
        }

        private void HideBar()
        {
            if (_barRoot != null)
            {
                _barRoot.gameObject.SetActive(false);
            }
        }

        private void UpdateDeath()
        {
            _deathElapsed += Time.deltaTime;
            bool hasClip = _animation != null && _animation.HasDeath;
            if (!hasClip)
            {
                // Only used when an asset is missing or a clip failed to import.
                float t = Mathf.Clamp01(_deathElapsed / _deathDuration);
                if (_wasKilled)
                {
                    _visualRoot.localScale = Vector3.one * Mathf.Lerp(1f, 0.12f, t);
                    _visualRoot.localRotation = Quaternion.Euler(0f, 0f, t * 68f);
                    _visualRoot.localPosition = new Vector3(0f, -t * 0.16f, 0f);
                }
                else
                {
                    _visualRoot.localScale = Vector3.one * Mathf.Lerp(1f, 0.35f, t);
                    _visualRoot.localPosition = new Vector3(0.25f * t, -t * 0.45f, 0f);
                }
            }

            if (_deathElapsed >= _deathDuration)
            {
                Destroy(gameObject);
            }
        }
    }
}
