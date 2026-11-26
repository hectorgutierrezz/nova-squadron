using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Starfox.Core;
using Starfox.Player;

namespace Starfox.Enemies
{
    /// <summary>
    /// Classe base abstracta per a tots els enemics del joc.
    /// Gestiona vida, resposta visual i sonora a impactes, seqüència no instantània de mort
    /// i generació opcional de recompenses (drops).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public abstract class EnemyBase : MonoBehaviour, IDamageable
    {
        [Header("Salut i Estat")]
        [SerializeField] protected float maxHealth = 50f;
        [SerializeField] protected float currentHealth;
        [SerializeField] protected int scoreValue = 100;

        [Header("Drops i Recompenses")]
        [Range(0f, 1f)]
        [SerializeField] protected float dropChance = 0.35f;
        [SerializeField] protected GameObject[] dropPrefabs;

        [Header("Feedback de Dany")]
        [SerializeField] protected ParticleSystem hitVFX;
        [SerializeField] protected AudioSource audioSource;
        [SerializeField] protected AudioClip hitSFX;

        [Header("Seqüència de Mort (Prohibida desaparició sobtada)")]
        [SerializeField] protected ParticleSystem deathExplosionVFX;
        [SerializeField] protected AudioClip deathSFX;
        [SerializeField] protected string deathExplosionPoolKey = "BombExplosionVFX";
        [SerializeField] protected float deathSequenceDuration = 0.6f;

        [Header("Optimització de Despawn")]
        [Tooltip("Distància darrere del raïl a partir de la qual l'enemic es desactiva.")]
        [SerializeField] protected float despawnDistanceBehindRail = 35f;

        protected bool isDead = false;
        protected Collider mainCollider;
        protected RailMover cachedRail;
        protected Transform targetPlayer;
        protected List<Renderer> cachedRenderers = new List<Renderer>();
        protected Coroutine hitFlashCoroutine;

        protected Vector3 initialPosition;
        protected Quaternion initialRotation;
        protected Vector3 initialScale = Vector3.one;
        private bool hasCachedInitialTransform = false;

        public float CurrentHealth => currentHealth;
        public float MaxHealth => maxHealth;
        public bool IsDead => isDead;

        protected virtual void Awake()
        {
            CacheInitialTransformIfNeeded();
            mainCollider = GetComponent<Collider>();
            GetComponentsInChildren(true, cachedRenderers);
            currentHealth = maxHealth;
        }

        protected void CacheInitialTransformIfNeeded()
        {
            if (hasCachedInitialTransform) return;
            hasCachedInitialTransform = true;
            initialPosition = transform.position;
            initialRotation = transform.rotation;
            initialScale = transform.localScale;
        }

        protected virtual void Start()
        {
            FindReferences();
        }

        protected virtual void OnEnable()
        {
            CacheInitialTransformIfNeeded();
            isDead = false;
            currentHealth = maxHealth;
            if (mainCollider != null) mainCollider.enabled = true;
            SetRenderersEnabled(true);
            transform.localScale = initialScale;
        }

        /// <summary>
        /// Restableix completament l'enemic al seu estat i posició originals (per a reinici d'onades/checkpoints).
        /// </summary>
        public virtual void ResetEnemy()
        {
            CacheInitialTransformIfNeeded();
            StopAllCoroutines();
            hitFlashCoroutine = null;

            isDead = false;
            currentHealth = maxHealth;
            transform.SetPositionAndRotation(initialPosition, initialRotation);
            transform.localScale = initialScale;

            if (mainCollider == null) mainCollider = GetComponent<Collider>();
            if (mainCollider != null) mainCollider.enabled = true;
            if (cachedRenderers.Count == 0) GetComponentsInChildren(true, cachedRenderers);
            SetRenderersEnabled(true);

            gameObject.SetActive(true);
        }

        protected virtual void Update()
        {
            if (isDead) return;

            // Despawn si queda molt enrere del raïl
            CheckRailCulling();
        }

        protected void FindReferences()
        {
            if (cachedRail == null) cachedRail = FindAnyObjectByType<RailMover>();
            if (targetPlayer == null)
            {
                var player = FindAnyObjectByType<PlayerShipController>();
                if (player != null) targetPlayer = player.transform;
            }
        }

        public virtual void TakeDamage(float amount)
        {
            if (isDead) return;

            currentHealth = Mathf.Max(0f, currentHealth - amount);

            // Feedback visual d'impacte
            if (hitVFX != null) hitVFX.Play();
            if (audioSource != null && hitSFX != null) audioSource.PlayOneShot(hitSFX);

            TriggerHitFlash();

            if (currentHealth <= 0f)
            {
                Die();
            }
        }

        protected virtual void TriggerHitFlash()
        {
            if (hitFlashCoroutine != null) StopCoroutine(hitFlashCoroutine);
            hitFlashCoroutine = StartCoroutine(HitFlashRoutine());
        }

        protected virtual IEnumerator HitFlashRoutine()
        {
            // Parpelleig ràpid per indicar dany rebut
            SetRenderersEnabled(false);
            yield return new WaitForSeconds(0.06f);
            SetRenderersEnabled(true);
            hitFlashCoroutine = null;
        }

        protected virtual void Die()
        {
            if (isDead) return;
            isDead = true;

            if (mainCollider != null) mainCollider.enabled = false;

            // Efectes d'explosió
            if (deathExplosionVFX != null)
            {
                deathExplosionVFX.transform.position = transform.position;
                deathExplosionVFX.Play();
            }
            else if (ObjectPool.Instance != null && ObjectPool.Instance.HasPool(deathExplosionPoolKey))
            {
                ObjectPool.Instance.Spawn(deathExplosionPoolKey, transform.position, Quaternion.identity);
            }

            if (deathSFX != null)
            {
                AudioSource.PlayClipAtPoint(deathSFX, transform.position);
            }

            // Generació de drop opcional
            TrySpawnDrop();

            // Seqüència de destrucció gradual (mai desaparició sobtada)
            StartCoroutine(DeathSequenceRoutine());
        }

        protected virtual IEnumerator DeathSequenceRoutine()
        {
            float elapsed = 0f;
            Vector3 initialScale = transform.localScale;

            // Animació de contracció/rotació ràpida abans de desactivar
            while (elapsed < deathSequenceDuration)
            {
                elapsed += Time.deltaTime;
                float progress = elapsed / deathSequenceDuration;

                // Rotació descontrolada i encongiment
                transform.Rotate(new Vector3(180f, 260f, 120f) * Time.deltaTime);
                transform.localScale = Vector3.Lerp(initialScale, Vector3.zero, progress);

                yield return null;
            }

            SetRenderersEnabled(false);
            gameObject.SetActive(false);
        }

        protected virtual void TrySpawnDrop()
        {
            if (dropPrefabs == null || dropPrefabs.Length == 0) return;

            if (Random.value <= dropChance)
            {
                int index = Random.Range(0, dropPrefabs.Length);
                GameObject prefab = dropPrefabs[index];
                if (prefab != null)
                {
                    GameObject dropped = Instantiate(prefab, transform.position, Quaternion.identity);
                    if (dropped.TryGetComponent<Starfox.Level.PickupBase>(out var pickup))
                    {
                        pickup.IsRuntimeDrop = true;
                    }
                }
            }
        }

        protected virtual void CheckRailCulling()
        {
            if (cachedRail == null) FindReferences();
            if (cachedRail == null) return;

            // Si el raïl ja ha superat l'enemic per més distància del marge permès
            if (transform.position.z < cachedRail.transform.position.z - despawnDistanceBehindRail)
            {
                gameObject.SetActive(false);
            }
        }

        protected void SetRenderersEnabled(bool enabled)
        {
            for (int i = 0; i < cachedRenderers.Count; i++)
            {
                if (cachedRenderers[i] != null) cachedRenderers[i].enabled = enabled;
            }
        }
    }
}
