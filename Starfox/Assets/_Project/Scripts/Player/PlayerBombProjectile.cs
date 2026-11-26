using UnityEngine;
using Starfox.Core;
using Starfox.Enemies;

namespace Starfox.Player
{
    /// <summary>
    /// Projectil de bomba intel·ligent que viatja cap al punt d'apuntat i detona
    /// per contacte o temps límit aplicant dany en àrea amb OverlapSphere.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    [RequireComponent(typeof(Rigidbody))]
    public class PlayerBombProjectile : MonoBehaviour
    {
        [Header("Cinemàtica")]
        [Tooltip("Velocitat en espai món (amb raïl a 25 u/s, 62.5 u/s recorre 45u en 1.2s).")]
        [SerializeField] private float speed = 62.5f;
        [SerializeField] private float lifetime = 1.2f;

        [Header("Dany en Àrea (Explosió)")]
        [SerializeField] private float explosionRadius = 15f;
        [SerializeField] private float baseDamage = 150f;

        [Header("Pools & VFX")]
        [SerializeField] private string bombPoolKey = "PlayerBomb";
        [SerializeField] private string explosionVFXPoolKey = "BombExplosionVFX";
        [SerializeField] private AudioClip explosionSFX;

        private float currentLifetime = 0f;
        private bool hasDetonated = false;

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
            currentLifetime = 0f;
            hasDetonated = false;
        }

        private void Update()
        {
            if (hasDetonated) return;

            transform.position += transform.forward * (speed * Time.deltaTime);

            currentLifetime += Time.deltaTime;
            if (currentLifetime >= lifetime)
            {
                Detonate();
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (hasDetonated) return;

            // Ignorar la nau del jugador i els propis projectils
            if (other.CompareTag("Player") || other.GetComponentInParent<PlayerShipController>() != null) return;
            if (other.GetComponent<PlayerLaserProjectile>() != null || other.GetComponent<PlayerBombProjectile>() != null) return;

            Detonate();
        }

        public void Detonate()
        {
            if (hasDetonated) return;
            hasDetonated = true;

            // Dany en àrea amb OverlapSphere
            Collider[] hits = Physics.OverlapSphere(transform.position, explosionRadius);
            foreach (var hit in hits)
            {
                if (hit.CompareTag("Player") || hit.transform.IsChildOf(transform)) continue;
                if (hit.TryGetComponent<IDamageable>(out var target))
                {
                    target.TakeDamage(baseDamage);
                }
                else
                {
                    var parentTarget = hit.GetComponentInParent<IDamageable>();
                    if (parentTarget != null) parentTarget.TakeDamage(baseDamage);
                }
            }

            // Invocar VFX d'explosió del pool
            if (ObjectPool.Instance != null && ObjectPool.Instance.HasPool(explosionVFXPoolKey))
            {
                ObjectPool.Instance.Spawn(explosionVFXPoolKey, transform.position, Quaternion.identity);
            }

            if (explosionSFX != null)
            {
                AudioSource.PlayClipAtPoint(explosionSFX, transform.position);
            }

            ReturnToPool();
        }

        private void ReturnToPool()
        {
            if (ObjectPool.Instance != null)
            {
                ObjectPool.Instance.Despawn(bombPoolKey, gameObject);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(transform.position, explosionRadius);
        }
    }
}
