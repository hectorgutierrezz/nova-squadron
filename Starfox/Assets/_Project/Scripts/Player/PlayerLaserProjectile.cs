using UnityEngine;
using Starfox.Core;
using Starfox.Enemies;

namespace Starfox.Player
{
    /// <summary>
    /// Projectil làser disparat pel jugador que viatja a alta velocitat cap al punt d'apuntat.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    [RequireComponent(typeof(Rigidbody))]
    public class PlayerLaserProjectile : MonoBehaviour
    {
        [Header("Paràmetres")]
        [SerializeField] private float speed = 120f;
        [SerializeField] private float lifetime = 2.5f;
        [SerializeField] private float damage = 25f;
        [SerializeField] private string poolKey = "PlayerLaser";
        [SerializeField] private string impactVFXPoolKey = "LaserImpactVFX";

        private float currentLifeTime = 0f;
        private bool hasImpacted = false;
        private TrailRenderer[] cachedTrails;
        private ParticleSystem[] cachedParticles;

        private void Awake()
        {
            if (TryGetComponent<Rigidbody>(out var rb))
            {
                rb.isKinematic = true;
                rb.useGravity = false;
            }

            if (TryGetComponent<Collider>(out var col))
            {
                col.isTrigger = true;
            }

            cachedTrails = GetComponentsInChildren<TrailRenderer>(true);
            cachedParticles = GetComponentsInChildren<ParticleSystem>(true);
        }

        private void OnEnable()
        {
            currentLifeTime = 0f;
            hasImpacted = false;

            if (cachedTrails != null)
            {
                for (int i = 0; i < cachedTrails.Length; i++) cachedTrails[i].Clear();
            }
            if (cachedParticles != null)
            {
                for (int i = 0; i < cachedParticles.Length; i++) { cachedParticles[i].Clear(true); cachedParticles[i].Play(true); }
            }
        }

        private void Update()
        {
            if (hasImpacted || Time.timeScale <= 0f) return;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing) return;

            float stepDistance = speed * Time.deltaTime;
            Vector3 origin = transform.position;
            Vector3 dir = transform.forward;

            // Swept Raycast anti-tunneling (a 120 u/s un làser pot saltar 2-4m per frame)
            if (stepDistance > 0.001f && Physics.Raycast(origin, dir, out RaycastHit hit, stepDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
            {
                if (!ShouldIgnoreCollider(hit.collider))
                {
                    transform.position = hit.point;
                    ProcessImpact(hit.collider);
                    return;
                }
            }

            transform.position = origin + dir * stepDistance;

            currentLifeTime += Time.deltaTime;
            if (currentLifeTime >= lifetime)
            {
                hasImpacted = true;
                ReturnToPool();
            }
        }

        public void SetDamage(float newDamage)
        {
            damage = newDamage;
        }

        private bool ShouldIgnoreCollider(Collider other)
        {
            if (other == null) return true;
            if (other.CompareTag("Player") || other.GetComponentInParent<PlayerShipController>() != null) return true;
            if (other.GetComponent<PlayerLaserProjectile>() != null || other.GetComponent<PlayerBombProjectile>() != null) return true;
            if (other.GetComponent<EnemyLaserProjectile>() != null) return true;
            if (other.GetComponent<Starfox.Level.CheckpointTrigger>() != null ||
                other.GetComponent<Starfox.Level.WaveTrigger>() != null ||
                other.GetComponentInParent<Starfox.Level.PickupBase>() != null) return true;
            if (other.isTrigger &&
                other.GetComponentInParent<IDamageable>() == null &&
                !other.CompareTag("Obstacle") &&
                !other.CompareTag("Building") &&
                !other.CompareTag("Environment"))
            {
                return true;
            }
            return false;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (hasImpacted || ShouldIgnoreCollider(other)) return;
            ProcessImpact(other);
        }

        private void ProcessImpact(Collider other)
        {
            hasImpacted = true;

            // Detecció d'enemics i entitats destructibles (IDamageable)
            if (other.TryGetComponent<IDamageable>(out var target))
            {
                target.TakeDamage(damage);
            }
            else
            {
                var parentTarget = other.GetComponentInParent<IDamageable>();
                if (parentTarget != null) parentTarget.TakeDamage(damage);
            }

            if (ObjectPool.Instance != null && ObjectPool.Instance.HasPool(impactVFXPoolKey))
            {
                ObjectPool.Instance.Spawn(impactVFXPoolKey, transform.position, Quaternion.LookRotation(-transform.forward));
            }

            ReturnToPool();
        }

        public void ForceReturnToPool()
        {
            hasImpacted = true;
            ReturnToPool();
        }

        private void ReturnToPool()
        {
            if (ObjectPool.Instance != null && ObjectPool.Instance.HasPool(poolKey))
            {
                ObjectPool.Instance.Despawn(poolKey, gameObject);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }
    }
}
