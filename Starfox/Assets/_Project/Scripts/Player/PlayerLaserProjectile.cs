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
        }

        private void OnEnable()
        {
            currentLifeTime = 0f;
            hasImpacted = false;
        }

        private void Update()
        {
            if (hasImpacted) return;

            transform.position += transform.forward * (speed * Time.deltaTime);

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

        private void OnTriggerEnter(Collider other)
        {
            if (hasImpacted) return;

            // Ignorar la nau del jugador, els propis projectils i triggers invisibles de nivell/pickups/projectils enemics
            if (other.CompareTag("Player") || other.GetComponentInParent<PlayerShipController>() != null) return;
            if (other.GetComponent<PlayerLaserProjectile>() != null || other.GetComponent<PlayerBombProjectile>() != null) return;
            if (other.GetComponent<EnemyLaserProjectile>() != null) return;
            if (other.GetComponent<Starfox.Level.CheckpointTrigger>() != null ||
                other.GetComponent<Starfox.Level.WaveTrigger>() != null ||
                other.GetComponentInParent<Starfox.Level.PickupBase>() != null) return;
            if (other.isTrigger &&
                other.GetComponentInParent<IDamageable>() == null &&
                !other.CompareTag("Obstacle") &&
                !other.CompareTag("Building") &&
                !other.CompareTag("Environment"))
            {
                return;
            }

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
            if (ObjectPool.Instance != null)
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
