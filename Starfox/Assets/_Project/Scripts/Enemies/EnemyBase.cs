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
        protected PlayerHealthShield targetPlayerHealth;
        protected List<Renderer> cachedRenderers = new List<Renderer>();
        protected Coroutine hitFlashCoroutine;

        protected Vector3 initialPosition;
        protected Quaternion initialRotation;
        protected Vector3 initialScale = Vector3.one;
        private bool hasCachedInitialTransform = false;
        private Vector3 lastPlayerPos;
        private Vector3 estimatedPlayerVelocity;
        private bool hasTrackedPlayerPos = false;

        public float CurrentHealth => currentHealth;
        public float MaxHealth => maxHealth;
        public bool IsDead => isDead;

        protected virtual void Awake()
        {
            CacheInitialTransformIfNeeded();
            mainCollider = GetComponent<Collider>();
            CacheMeshRenderers();
            currentHealth = maxHealth;
        }

        private void CacheMeshRenderers()
        {
            cachedRenderers.Clear();
            var all = new List<Renderer>();
            GetComponentsInChildren(true, all);
            for (int i = 0; i < all.Count; i++)
            {
                Renderer r = all[i];
                if (r != null && !(r is ParticleSystemRenderer) && !(r is TrailRenderer))
                {
                    cachedRenderers.Add(r);
                }
            }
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
            hasTrackedPlayerPos = false;
            estimatedPlayerVelocity = Vector3.zero;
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
            hasTrackedPlayerPos = false;
            estimatedPlayerVelocity = Vector3.zero;
            currentHealth = maxHealth;
            transform.SetPositionAndRotation(initialPosition, initialRotation);
            transform.localScale = initialScale;

            if (mainCollider == null) mainCollider = GetComponent<Collider>();
            if (mainCollider != null) mainCollider.enabled = true;
            if (cachedRenderers.Count == 0) CacheMeshRenderers();
            SetRenderersEnabled(true);

            if (hitVFX != null) hitVFX.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (deathExplosionVFX != null) deathExplosionVFX.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            gameObject.SetActive(true);
        }

        protected bool IsPlayerAliveAndPlaying()
        {
            if (Time.timeScale <= 0f) return false;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing) return false;
            if (targetPlayer == null) FindReferences();
            if (targetPlayerHealth != null && targetPlayerHealth.IsDead) return false;
            return true;
        }

        protected void UpdatePlayerVelocityTracking()
        {
            if (targetPlayer == null || Time.deltaTime <= 0.0001f) return;
            Vector3 currentPos = targetPlayer.position;
            if (hasTrackedPlayerPos)
            {
                Vector3 instantVel = (currentPos - lastPlayerPos) / Time.deltaTime;
                // Evita pics per teletransport
                if (instantVel.sqrMagnitude < 250f * 250f)
                {
                    estimatedPlayerVelocity = Vector3.Lerp(estimatedPlayerVelocity, instantVel, 1f - Mathf.Exp(-10f * Time.deltaTime));
                }
            }
            lastPlayerPos = currentPos;
            hasTrackedPlayerPos = true;
        }

        /// <summary>
        /// Predicció d'objectiu (Jx + Vx * dt) segons els apunts d'IA (Tracking predictiu).
        /// </summary>
        protected Vector3 PredictTargetPosition(Vector3 origin, float projectileSpeed, float leadFactor = 0.65f)
        {
            if (targetPlayer == null) return origin + transform.forward * 50f;
            float dist = Vector3.Distance(origin, targetPlayer.position);
            float travelTime = projectileSpeed > 0.1f ? Mathf.Clamp(dist / projectileSpeed, 0f, 1.5f) : 0f;
            return targetPlayer.position + estimatedPlayerVelocity * (travelTime * leadFactor);
        }

        protected virtual void Update()
        {
            if (isDead) return;
            if (Time.timeScale <= 0f) return;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing) return;

            UpdatePlayerVelocityTracking();

            // Despawn si queda molt enrere del raïl
            CheckRailCulling();
        }

        protected void FindReferences()
        {
            if (cachedRail == null) cachedRail = FindAnyObjectByType<RailMover>();
            if (targetPlayer == null)
            {
                var player = FindAnyObjectByType<PlayerShipController>();
                if (player != null)
                {
                    targetPlayer = player.transform;
                    targetPlayerHealth = player.GetComponent<PlayerHealthShield>();
                }
            }
        }

        public virtual void TakeDamage(float amount)
        {
            if (isDead || amount <= 0f) return;

            currentHealth = Mathf.Max(0f, currentHealth - amount);

            // Feedback visual d'impacte
            if (hitVFX != null) hitVFX.Play();
            if (audioSource != null && hitSFX != null) audioSource.PlayOneShot(hitSFX);

            if (currentHealth <= 0f)
            {
                Die();
            }
            else
            {
                TriggerHitFlash();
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
            if (!isDead) SetRenderersEnabled(true);
            hitFlashCoroutine = null;
        }

        protected virtual void Die()
        {
            if (isDead) return;
            isDead = true;

            if (hitFlashCoroutine != null)
            {
                StopCoroutine(hitFlashCoroutine);
                hitFlashCoroutine = null;
            }
            SetRenderersEnabled(true);

            if (mainCollider != null) mainCollider.enabled = false;

            // Efectes d'explosió (prioritza pool si hi ha VFX pooled perquè no s'encongeixi amb l'enemic)
            if (ObjectPool.Instance != null && ObjectPool.Instance.HasPool(deathExplosionPoolKey))
            {
                ObjectPool.Instance.Spawn(deathExplosionPoolKey, transform.position, Quaternion.identity);
            }
            else if (deathExplosionVFX != null)
            {
                deathExplosionVFX.transform.position = transform.position;
                deathExplosionVFX.Play();
            }

            if (deathSFX != null)
            {
                if (AudioManager.Instance != null)
                    AudioManager.Instance.PlaySFXAtPosition(deathSFX, transform.position);
                else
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
            Vector3 startScale = transform.localScale;
            float safeDuration = Mathf.Max(0.05f, deathSequenceDuration);

            // Animació de contracció/rotació ràpida abans de desactivar
            while (elapsed < safeDuration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / safeDuration);

                // Rotació descontrolada i encongiment
                transform.Rotate(new Vector3(180f, 260f, 120f) * Time.deltaTime);
                transform.localScale = Vector3.Lerp(startScale, Vector3.zero, progress);

                yield return null;
            }

            SetRenderersEnabled(false);
            gameObject.SetActive(false);
        }

        protected virtual void TrySpawnDrop()
        {
            if (dropChance <= 0f || dropPrefabs == null || dropPrefabs.Length == 0) return;

            if (Random.value < dropChance)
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

        protected virtual bool CheckRailCulling()
        {
            if (cachedRail == null) FindReferences();
            if (cachedRail == null) return false;

            // Si el raïl ja ha superat l'enemic per més distància del marge permès
            if (transform.position.z < cachedRail.transform.position.z - despawnDistanceBehindRail)
            {
                gameObject.SetActive(false);
                return true;
            }
            return false;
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
