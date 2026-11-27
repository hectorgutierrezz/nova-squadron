using System.Collections;
using UnityEngine;
using Starfox.Enemies;
using Starfox.Core;
using Starfox.Player;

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

        [Header("Optimització i Visibilitat")]
        [SerializeField] private float driftActivationDistance = 160f;
        [SerializeField] private float despawnDistanceBehindRail = 35f;

        private float currentHealth;
        private bool isDestroyed = false;
        private Collider col;
        private RailMover cachedRail;
        private Vector3 initialPosition;
        private Quaternion initialRotation;
        private Vector3 initialScale = Vector3.one;
        private bool hasCachedInitialTransform = false;

        public float CurrentHealth => currentHealth;
        public float MaxHealth => maxHealth;
        public bool IsDead => isDestroyed;

        protected override void Awake()
        {
            base.Awake();
            CacheInitialTransformIfNeeded();
            col = GetComponent<Collider>();
            currentHealth = maxHealth;
            tumbleAxis = tumbleAxis.sqrMagnitude > 0.001f ? tumbleAxis.normalized : Vector3.up;
        }

        private void Start()
        {
            cachedRail = FindAnyObjectByType<RailMover>();
        }

        private void CacheInitialTransformIfNeeded()
        {
            if (hasCachedInitialTransform) return;
            hasCachedInitialTransform = true;
            initialPosition = transform.position;
            initialRotation = transform.rotation;
            initialScale = transform.localScale;
        }

        public void ResetObstacle()
        {
            CacheInitialTransformIfNeeded();
            StopAllCoroutines();
            isDestroyed = false;
            currentHealth = maxHealth;
            transform.SetPositionAndRotation(initialPosition, initialRotation);
            transform.localScale = initialScale;

            if (col == null) col = GetComponent<Collider>();
            if (col != null) col.enabled = true;

            gameObject.SetActive(true);
        }

        private void Update()
        {
            if (isDestroyed || Time.timeScale <= 0f) return;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing) return;

            if (cachedRail == null) cachedRail = FindAnyObjectByType<RailMover>();
            if (cachedRail != null)
            {
                float deltaZ = transform.position.z - cachedRail.transform.position.z;
                if (deltaZ < -despawnDistanceBehindRail)
                {
                    gameObject.SetActive(false);
                    return;
                }

                // Només aplicar deriva lateral quan el jugador és a prop perquè l'asteroide no escapi abans d'hora
                if (driftVelocity != Vector3.zero && deltaZ <= driftActivationDistance)
                {
                    transform.position += driftVelocity * Time.deltaTime;
                }
            }
            else if (driftVelocity != Vector3.zero)
            {
                transform.position += driftVelocity * Time.deltaTime;
            }

            // Rotació lliure 3D
            transform.Rotate(tumbleAxis, tumbleSpeed * Time.deltaTime, Space.Self);
        }

        protected override void HandlePlayerContact(GameObject target)
        {
            if (isDestroyed) return;
            base.HandlePlayerContact(target);
        }

        public void TakeDamage(float amount)
        {
            if (!isDestructible || isDestroyed || amount <= 0f) return;

            currentHealth = Mathf.Max(0f, currentHealth - amount);

            if (currentHealth <= 0f)
            {
                DestroyAsteroid();
            }
        }

        private void DestroyAsteroid()
        {
            if (isDestroyed) return;
            isDestroyed = true;
            if (col != null) col.enabled = false;

            // Prioritzar VFX pooled perquè l'escalat a 0 no encongeixi les partícules
            if (ObjectPool.Instance != null && ObjectPool.Instance.HasPool(explosionPoolKey))
            {
                ObjectPool.Instance.Spawn(explosionPoolKey, transform.position, Quaternion.identity);
            }
            else if (destructionVFX != null)
            {
                destructionVFX.transform.position = transform.position;
                destructionVFX.Play();
            }

            if (destructionSFX != null)
            {
                if (AudioManager.Instance != null)
                    AudioManager.Instance.PlaySFXAtPosition(destructionSFX, transform.position);
                else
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
