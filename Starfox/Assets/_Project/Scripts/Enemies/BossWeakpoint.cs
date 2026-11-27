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

        private static readonly int BaseColorPropId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorPropId = Shader.PropertyToID("_Color");

        private Collider col;
        private Color originalColor = Color.white;
        private bool hasCachedInitialColor = false;
        private bool isVulnerable = true;
        private Coroutine flashCoroutine;
        private AudioSource audioSource;
        private MaterialPropertyBlock propBlock;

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
                Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    if (renderers[i] != null && !(renderers[i] is ParticleSystemRenderer) && !(renderers[i] is TrailRenderer))
                    {
                        targetRenderer = renderers[i];
                        break;
                    }
                }
            }
            if (targetRenderer != null && targetRenderer.sharedMaterial != null)
            {
                Material shared = targetRenderer.sharedMaterial;
                originalColor = shared.HasProperty(BaseColorPropId)
                    ? shared.GetColor(BaseColorPropId)
                    : (shared.HasProperty(ColorPropId) ? shared.GetColor(ColorPropId) : Color.white);
                propBlock ??= new MaterialPropertyBlock();
                hasCachedInitialColor = true;
            }
        }

        private void ApplyFlashColor(Color color)
        {
            if (targetRenderer == null || targetRenderer.sharedMaterial == null) return;
            propBlock ??= new MaterialPropertyBlock();
            targetRenderer.GetPropertyBlock(propBlock);
            if (targetRenderer.sharedMaterial.HasProperty(BaseColorPropId)) propBlock.SetColor(BaseColorPropId, color);
            if (targetRenderer.sharedMaterial.HasProperty(ColorPropId)) propBlock.SetColor(ColorPropId, color);
            targetRenderer.SetPropertyBlock(propBlock);
        }

        private void ClearFlashColor()
        {
            if (targetRenderer == null) return;
            targetRenderer.SetPropertyBlock(null);
        }

        public void SetVulnerable(bool vulnerable)
        {
            isVulnerable = vulnerable;
        }

        public void TakeDamage(float amount)
        {
            if (isDestroyed || amount <= 0f) return;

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

            if (currentHealth > 0f)
            {
                if (flashCoroutine != null) StopCoroutine(flashCoroutine);
                flashCoroutine = StartCoroutine(HitFlashRoutine());
            }
            else
            {
                ClearFlashColor();
            }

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
                ApplyFlashColor(hitFlashColor);
                yield return new WaitForSeconds(hitFlashDuration);
                ClearFlashColor();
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
            if (hitSparksVFX != null) hitSparksVFX.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (destructionExplosionVFX != null) destructionExplosionVFX.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (persistentDamageFireVFX != null) persistentDamageFireVFX.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ClearFlashColor();
        }
    }
}
