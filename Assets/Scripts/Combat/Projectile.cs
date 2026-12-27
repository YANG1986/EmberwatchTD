using UnityEngine;
using UnityEngine.Rendering;

namespace Emberwatch
{
    /// <summary>
    /// A simple travelling shot. An arrow fizzles if its target dies before impact; an arcane
    /// orb keeps flying to its last aim point and resolves only its splash there.
    /// </summary>
    public sealed class Projectile : MonoBehaviour
    {
        private GameManager _manager;
        private EnemyController _target;
        private TowerKind _kind;
        private Vector3 _lastAimPoint;
        private float _damage;
        private float _splashRadius;
        private float _speed;
        private float _age;

        public void Initialize(GameManager manager, TowerKind kind, Vector3 start, EnemyController target,
            float damage, float splashRadius, float speed)
        {
            _manager = manager;
            _kind = kind;
            _target = target;
            _damage = damage;
            _splashRadius = splashRadius;
            _speed = speed;
            _lastAimPoint = target != null ? target.AimPoint : start;
            transform.position = start;
            BuildVisual();
            Vector3 initialDirection = _lastAimPoint - start;
            if (initialDirection.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.LookRotation(initialDirection.normalized, Vector3.up);
            }
        }

        private void BuildVisual()
        {
            if (_kind == TowerKind.Ranger)
            {
                Material arrowMaterial = VisualPalette.CreateLit(VisualPalette.BrightGold, 0.3f, true, VisualPalette.Gold);
                VisualPalette.CreatePrimitive(PrimitiveType.Cube, transform, "Arrow",
                    Vector3.zero, new Vector3(0.075f, 0.075f, 0.56f), Quaternion.identity, arrowMaterial);
                VisualPalette.CreatePrimitive(PrimitiveType.Cube, transform, "Fletching",
                    new Vector3(0f, 0f, -0.25f), new Vector3(0.17f, 0.045f, 0.15f), Quaternion.identity, arrowMaterial);
            }
            else
            {
                Material orbMaterial = VisualPalette.CreateLit(VisualPalette.Violet, 0.35f, true, VisualPalette.Violet);
                Material coreMaterial = VisualPalette.CreateLit(new Color(0.92f, 0.82f, 1f), 0.2f, true, Color.white);
                VisualPalette.CreatePrimitive(PrimitiveType.Sphere, transform, "ArcaneOrb",
                    Vector3.zero, Vector3.one * 0.30f, Quaternion.identity, orbMaterial);
                VisualPalette.CreatePrimitive(PrimitiveType.Sphere, transform, "ArcaneCore",
                    new Vector3(0f, 0f, -0.11f), Vector3.one * 0.14f, Quaternion.identity, coreMaterial);
            }

            TrailRenderer trail = gameObject.AddComponent<TrailRenderer>();
            trail.time = _kind == TowerKind.Ranger ? 0.10f : 0.22f;
            trail.startWidth = _kind == TowerKind.Ranger ? 0.08f : 0.28f;
            trail.endWidth = 0f;
            trail.minVertexDistance = 0.06f;
            trail.alignment = LineAlignment.View;
            trail.shadowCastingMode = ShadowCastingMode.Off;
            trail.receiveShadows = false;
            trail.material = VisualPalette.CreateLineMaterial(
                _kind == TowerKind.Ranger ? new Color(1f, 0.8f, 0.45f, 0.85f) : new Color(0.72f, 0.52f, 1f, 0.8f));
        }

        private void Update()
        {
            if (_manager == null || _manager.Phase != GamePhase.Combat)
            {
                Destroy(gameObject);
                return;
            }

            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            _age += dt;
            if (_age > 5f)
            {
                Destroy(gameObject);
                return;
            }

            if (_target != null)
            {
                if (_target.IsAlive)
                {
                    _lastAimPoint = _target.AimPoint;
                }
                else
                {
                    _target = null;
                }
            }

            Vector3 delta = _lastAimPoint - transform.position;
            float distance = delta.magnitude;
            float step = _speed * dt;
            if (distance <= step + 0.08f)
            {
                transform.position = _lastAimPoint;
                _manager.ResolveProjectileImpact(_kind, _lastAimPoint, _target, _damage, _splashRadius);
                Destroy(gameObject);
                return;
            }

            Vector3 direction = delta / distance;
            transform.position += direction * step;
            if (direction.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
            }
        }
    }
}
