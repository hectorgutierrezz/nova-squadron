using System;
using System.Collections;
using UnityEngine;
using Starfox.Core;

namespace Starfox.Enemies
{
    /// <summary>
    /// Punts dèbils o subsistemes destruïbles del Boss Final (canons d'ala, generador d'escut, nucli).
    /// Implementa IDamageable, amb hit-flash, foc residual i notificació al BossController.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class BossWeakpoint : MonoBehaviour, IDamageable
    {
        [Header("Identificació")]
        [SerializeField] private string weakpointName = "Canó d'Ala Esquerre";

        [Header("Vida")]
        [SerializeField] private float maxHealth = 150f;
        private float currentHealth;
        private bool isDestroyed = false;

        [Header("Feedback Audiovisual")]
        [SerializeField] private Renderer targetRenderer;
        [SerializeField] private Color hitFlashColor = Color.white;
        [SerializeField] private float hitFlashDuration = 0.08f;
        [SerializeField] private ParticleSystem hitSparksVFX;
        [SerializeField] private ParticleSystem destructionExplosionVFX;
        [SerializeField] private ParticleSystem persistentDamageFireVFX;
        [SerializeField] private AudioClip hitSFX;
        [SerializeField] private AudioClip destructionSFX;

        public event Action<BossWeakpoint, float> OnWeakpointDamaged;
        public event Action<BossWeakpoint> OnWeakpointDestroyed;

        private Collider col;
        private Color originalColor = Color.white;
        private bool hasCachedInitialColor = false;
        private bool isVulnerable = true;
        private Coroutine flashCoroutine;
        private AudioSource audioSource;

        public string WeakpointName => weakpointName;
        public float MaxHealth => maxHealth;
        public float CurrentHealth => currentHealth;
        public bool IsDead => isDestroyed;
        public bool IsDestroyed => isDestroyed;
        public bool IsVulnerable => isVulnerable;

        private void Awake()
        {
            col = GetComponent<Collider>();
            currentHealth = maxHealth;

            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 0.6f;
            }

            CacheOriginalColorIfNeeded();

            if (persistentDamageFireVFX != null)
            {
                persistentDamageFireVFX.Stop();
            }

            if (!gameObject.CompareTag("Boss") && !gameObject.CompareTag("Enemy"))
            {
                gameObject.tag = "Boss";
            }
        }

        private void CacheOriginalColorIfNeeded()
        {
            if (hasCachedInitialColor) return;
            if (targetRenderer == null)
            {
                targetRenderer = GetComponentInChildren<Renderer>();
            }
            if (targetRenderer != null)
            {
                originalColor = targetRenderer.material.color;
                hasCachedInitialColor = true;
            }
        }

        public void SetVulnerable(bool vulnerable)
        {
            isVulnerable = vulnerable;
        }

        public void TakeDamage(float amount)
        {
            if (isDestroyed) return;

            if (!isVulnerable)
            {
                // Feedback visual de blindatge (escut actiu), però sense rebre dany
                if (hitSparksVFX != null) hitSparksVFX.Play();
                if (audioSource != null && hitSFX != null) audioSource.PlayOneShot(hitSFX);
                return;
            }

            float prevHealth = currentHealth;
            currentHealth = Mathf.Max(0f, currentHealth - amount);
            float appliedDamage = prevHealth - currentHealth;

            if (hitSparksVFX != null) hitSparksVFX.Play();
            if (audioSource != null && hitSFX != null) audioSource.PlayOneShot(hitSFX);

            if (flashCoroutine != null) StopCoroutine(flashCoroutine);
            flashCoroutine = StartCoroutine(HitFlashRoutine());

            OnWeakpointDamaged?.Invoke(this, appliedDamage);

            if (currentHealth <= 0f)
            {
                DestroyWeakpoint();
            }
        }

        private IEnumerator HitFlashRoutine()
        {
            CacheOriginalColorIfNeeded();
            if (targetRenderer != null)
            {
                targetRenderer.material.color = hitFlashColor;
                yield return new WaitForSeconds(hitFlashDuration);
                if (targetRenderer != null && hasCachedInitialColor)
                {
                    targetRenderer.material.color = originalColor;
                }
            }
            flashCoroutine = null;
        }

        private void DestroyWeakpoint()
        {
            isDestroyed = true;
            if (col != null) col.enabled = false;

            if (destructionExplosionVFX != null)
            {
                destructionExplosionVFX.Play();
            }

            if (persistentDamageFireVFX != null)
            {
                persistentDamageFireVFX.Play();
            }

            if (audioSource != null && destructionSFX != null)
            {
                audioSource.PlayOneShot(destructionSFX);
            }

            if (CameraShake.Instance != null)
            {
                CameraShake.Instance.Shake(0.3f, 0.35f);
            }

            OnWeakpointDestroyed?.Invoke(this);
        }

        public void ResetWeakpoint()
        {
            StopAllCoroutines();
            flashCoroutine = null;
            isDestroyed = false;
            currentHealth = maxHealth;
            if (col != null) col.enabled = true;
            if (persistentDamageFireVFX != null) persistentDamageFireVFX.Stop();
            if (targetRenderer != null && hasCachedInitialColor)
            {
                targetRenderer.material.color = originalColor;
            }
        }
    }
}
