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

        public event Action<BossWeakpoint> OnWeakpointDestroyed;

        private Collider col;
        private Material originalMaterial;
        private Coroutine flashCoroutine;
        private AudioSource audioSource;

        public string WeakpointName => weakpointName;
        public float MaxHealth => maxHealth;
        public float CurrentHealth => currentHealth;
        public bool IsDead => isDestroyed;
        public bool IsDestroyed => isDestroyed;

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

            if (targetRenderer == null)
            {
                targetRenderer = GetComponentInChildren<Renderer>();
            }

            if (targetRenderer != null)
            {
                originalMaterial = targetRenderer.material;
            }

            if (persistentDamageFireVFX != null)
            {
                persistentDamageFireVFX.Stop();
            }

            if (!gameObject.CompareTag("Boss") && !gameObject.CompareTag("Enemy"))
            {
                gameObject.tag = "Boss";
            }
        }

        public void TakeDamage(float amount)
        {
            if (isDestroyed) return;

            currentHealth -= amount;

            if (hitSparksVFX != null) hitSparksVFX.Play();
            if (audioSource != null && hitSFX != null) audioSource.PlayOneShot(hitSFX);

            if (flashCoroutine != null) StopCoroutine(flashCoroutine);
            flashCoroutine = StartCoroutine(HitFlashRoutine());

            if (currentHealth <= 0f)
            {
                currentHealth = 0f;
                DestroyWeakpoint();
            }
        }

        private IEnumerator HitFlashRoutine()
        {
            if (targetRenderer != null)
            {
                targetRenderer.material.color = hitFlashColor;
                yield return new WaitForSeconds(hitFlashDuration);
                if (targetRenderer != null && originalMaterial != null)
                {
                    targetRenderer.material.color = originalMaterial.color;
                }
            }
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
            isDestroyed = false;
            currentHealth = maxHealth;
            if (col != null) col.enabled = true;
            if (persistentDamageFireVFX != null) persistentDamageFireVFX.Stop();
            if (targetRenderer != null && originalMaterial != null)
            {
                targetRenderer.material.color = originalMaterial.color;
            }
        }
    }
}
