using UnityEngine;
using Starfox.Core;

namespace Starfox.Player
{
    /// <summary>
    /// Projectil làser disparat pel jugador que viatja a alta velocitat cap al punt d'apuntat.
    /// </summary>
    public class PlayerLaserProjectile : MonoBehaviour
    {
        [Header("Paràmetres")]
        [SerializeField] private float speed = 120f;
        [SerializeField] private float lifetime = 2.5f;
        [SerializeField] private float damage = 25f;
        [SerializeField] private string poolKey = "PlayerLaser";

        private float currentLifeTime = 0f;

        private void OnEnable()
        {
            currentLifeTime = 0f;
        }

        private void Update()
        {
            transform.position += transform.forward * (speed * Time.deltaTime);

            currentLifeTime += Time.deltaTime;
            if (currentLifeTime >= lifetime)
            {
                ReturnToPool();
            }
        }

        public void SetDamage(float newDamage)
        {
            damage = newDamage;
        }

        private void OnTriggerEnter(Collider other)
        {
            // Ignorar el jugador
            if (other.CompareTag("Player")) return;

            // Detecció d'enemics (IDamageable del Bloc 4)
            // if (other.TryGetComponent<IDamageable>(out var target)) target.TakeDamage(damage);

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
