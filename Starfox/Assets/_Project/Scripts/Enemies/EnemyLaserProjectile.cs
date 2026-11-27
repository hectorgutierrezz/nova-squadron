using UnityEngine;
using Starfox.Core;
using Starfox.Player;

namespace Starfox.Enemies
{
    /// <summary>
    /// Projectil làser disparat pels enemics contra la nau del jugador.
    /// Pot ser deflectat pel Barrel Roll de la nau si està activa la invulnerabilitat.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    [RequireComponent(typeof(Rigidbody))]
    public class EnemyLaserProjectile : MonoBehaviour
    {
        [Header("Cinemàtica")]
        [SerializeField] private float speed = 55f;
        [SerializeField] private float lifetime = 3.5f;
        [SerializeField] private float damage = 20f;

        [Header("Pool & VFX")]
        [SerializeField] private string poolKey = "EnemyLaser";
        [SerializeField] private string impactVFXPoolKey = "LaserImpactVFX";

        private float currentLifetime = 0f;
        private bool hasImpacted = false;
        private float defaultSpeed;
        private float defaultDamage;
        private TrailRenderer[] cachedTrails;
        private ParticleSystem[] cachedParticles;

        private void Awake()
        {
            defaultSpeed = speed;
            defaultDamage = damage;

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
            currentLifetime = 0f;
            hasImpacted = false;
            speed = defaultSpeed;
            damage = defaultDamage;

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

            transform.position += transform.forward * (speed * Time.deltaTime);

            currentLifetime += Time.deltaTime;
            if (currentLifetime >= lifetime)
            {
                hasImpacted = true;
                ReturnToPool();
            }
        }

        public void SetDamage(float newDamage)
        {
            damage = newDamage;
        }

        public void SetSpeed(float newSpeed)
        {
            speed = newSpeed;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (hasImpacted) return;

            // Ignorar altres enemics, el Boss, míssils del Boss, projectils i triggers invisibles de nivell/pickups
            if (other.CompareTag("Enemy") || other.GetComponentInParent<EnemyBase>() != null) return;
            if (other.CompareTag("Boss") || other.GetComponentInParent<BossController>() != null || other.GetComponentInParent<BossWeakpoint>() != null) return;
            if (other.CompareTag("EnemyProjectile") || other.GetComponent<EnemyLaserProjectile>() != null || other.GetComponentInParent<BossMissile>() != null) return;
            if (other.GetComponent<PlayerLaserProjectile>() != null || other.GetComponent<PlayerBombProjectile>() != null) return;
            if (other.GetComponent<Starfox.Level.CheckpointTrigger>() != null ||
                other.GetComponent<Starfox.Level.WaveTrigger>() != null ||
                other.GetComponentInParent<Starfox.Level.PickupBase>() != null) return;
            if (other.isTrigger &&
                other.GetComponentInParent<PlayerHealthShield>() == null &&
                !other.CompareTag("Obstacle") &&
                !other.CompareTag("Building") &&
                !other.CompareTag("Environment"))
            {
                return;
            }

            hasImpacted = true;

            // Si col·lideix amb la nau del jugador
            if (other.TryGetComponent<PlayerHealthShield>(out var playerHealth))
            {
                playerHealth.TakeDamage(damage, isSolidCollision: false);
            }
            else
            {
                var parentHealth = other.GetComponentInParent<PlayerHealthShield>();
                if (parentHealth != null)
                {
                    parentHealth.TakeDamage(damage, isSolidCollision: false);
                }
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
