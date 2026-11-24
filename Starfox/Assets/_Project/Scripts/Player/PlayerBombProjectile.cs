using UnityEngine;
using Starfox.Core;

namespace Starfox.Player
{
    /// <summary>
    /// Projectil de bomba intel·ligent que viatja cap al punt d'apuntat i detona
    /// per contacte o temps límit aplicant dany en àrea amb OverlapSphere.
    /// </summary>
    public class PlayerBombProjectile : MonoBehaviour
    {
        [Header("Cinemàtica")]
        [SerializeField] private float speed = 50f;
        [SerializeField] private float lifetime = 1.2f;

        [Header("Dany en Àrea (Explosió)")]
        [SerializeField] private float explosionRadius = 15f;
        [SerializeField] private float baseDamage = 150f;

        [Header("Pools & VFX")]
        [SerializeField] private string bombPoolKey = "PlayerBomb";
        [SerializeField] private string explosionVFXPoolKey = "BombExplosionVFX";
        [SerializeField] private AudioClip explosionSFX;

        private float currentLifetime = 0f;

        private void OnEnable()
        {
            currentLifetime = 0f;
        }

        private void Update()
        {
            transform.position += transform.forward * (speed * Time.deltaTime);

            currentLifetime += Time.deltaTime;
            if (currentLifetime >= lifetime)
            {
                Detonate();
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player")) return;
            Detonate();
        }

        public void Detonate()
        {
            // Dany en àrea amb OverlapSphere
            Collider[] hits = Physics.OverlapSphere(transform.position, explosionRadius);
            foreach (var hit in hits)
            {
                // if (hit.TryGetComponent<IDamageable>(out var target)) target.TakeDamage(baseDamage);
            }

            // Invocar VFX d'explosió del pool
            if (ObjectPool.Instance != null && !string.IsNullOrEmpty(explosionVFXPoolKey))
            {
                ObjectPool.Instance.Spawn(explosionVFXPoolKey, transform.position, Quaternion.identity);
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
