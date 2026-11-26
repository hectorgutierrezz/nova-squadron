using System.Collections;
using UnityEngine;
using Starfox.Enemies;
using Starfox.Core;

namespace Starfox.Level
{
    /// <summary>
    /// Obstacle 1: Asteroide / Bloc Rocós Flotant.
    /// Rota lliurement en 3 dimensions i pot creuar el corredor en deriva lateral.
    /// És destructible si rep trets làser continuats o una bomba intel·ligent.
    /// </summary>
    public class AsteroidObstacle : ObstacleBase, IDamageable
    {
        [Header("Cinemàtica de l'Asteroide")]
        [SerializeField] private Vector3 tumbleAxis = new Vector3(0.5f, 1f, 0.2f);
        [SerializeField] private float tumbleSpeed = 45f;
        [SerializeField] private Vector3 driftVelocity = Vector3.zero;

        [Header("Resistència i Destrucció")]
        [SerializeField] private bool isDestructible = true;
        [SerializeField] private float maxHealth = 60f;
        [SerializeField] private ParticleSystem destructionVFX;
        [SerializeField] private AudioClip destructionSFX;
        [SerializeField] private string explosionPoolKey = "BombExplosionVFX";

        private float currentHealth;
        private bool isDestroyed = false;

        public float CurrentHealth => currentHealth;
        public float MaxHealth => maxHealth;
        public bool IsDead => isDestroyed;

        protected override void Awake()
        {
            base.Awake();
            currentHealth = maxHealth;
            tumbleAxis = tumbleAxis.normalized;
        }

        private void Update()
        {
            if (isDestroyed) return;

            // Rotació lliure 3D
            transform.Rotate(tumbleAxis, tumbleSpeed * Time.deltaTime, Space.Self);

            // Deriva espacial
            if (driftVelocity != Vector3.zero)
            {
                transform.position += driftVelocity * Time.deltaTime;
            }
        }

        public void TakeDamage(float amount)
        {
            if (!isDestructible || isDestroyed) return;

            currentHealth -= amount;

            if (currentHealth <= 0f)
            {
                DestroyAsteroid();
            }
        }

        private void DestroyAsteroid()
        {
            if (isDestroyed) return;
            isDestroyed = true;

            // Efectes de destrucció (roques / pols / explosió)
            if (destructionVFX != null)
            {
                destructionVFX.transform.position = transform.position;
                destructionVFX.Play();
            }
            else if (ObjectPool.Instance != null && ObjectPool.Instance.HasPool(explosionPoolKey))
            {
                ObjectPool.Instance.Spawn(explosionPoolKey, transform.position, Quaternion.identity);
            }

            if (destructionSFX != null)
            {
                AudioSource.PlayClipAtPoint(destructionSFX, transform.position);
            }

            // Desactivació no instantània amb escalat ràpid
            StartCoroutine(DisintegrateRoutine());
        }

        private IEnumerator DisintegrateRoutine()
        {
            float elapsed = 0f;
            float duration = 0.2f;
            Vector3 startScale = transform.localScale;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                transform.localScale = Vector3.Lerp(startScale, Vector3.zero, elapsed / duration);
                yield return null;
            }

            gameObject.SetActive(false);
        }
    }
}
