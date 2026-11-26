using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Starfox.Core;
using Starfox.Player;
using Starfox.Enemies;

namespace Starfox.Level
{
    /// <summary>
    /// Gestiona els elements decoratius del nivell (edificis, ponts, columnes, arcs) que posseeixen col·lisió
    /// i infligeixen dany d'escut sòlid a la nau Arwing (Requeriment #3 del PDF).
    /// Suporta opcionalment elements destruïbles (antenes, sitges, estructures febles) que implementen IDamageable.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class BuildingObstacle : MonoBehaviour, IDamageable
    {
        [Header("Configuració de Col·lisió Sòlida")]
        [Tooltip("Dany aplicat a l'escut del jugador en cas de col·lisió.")]
        [SerializeField] private float collisionDamage = 25f;
        [Tooltip("Força d'expulsió / rebot sobre la nau per evitar que quedi encastada.")]
        [SerializeField] private float pushbackForce = 12f;

        [Header("Feedback Audiovisual d'Impacte")]
        [SerializeField] private ParticleSystem collisionSparksVFX;
        [SerializeField] private AudioClip collisionSFX;
        [SerializeField] private float cameraShakeIntensity = 0.35f;
        [SerializeField] private float cameraShakeDuration = 0.3f;

        [Header("Opció de Destrucció (IDamageable)")]
        [Tooltip("Si és cert, l'edifici o estructura es pot danyar i destruir amb làsers/bombes.")]
        [SerializeField] private bool isDestructible = false;
        [SerializeField] private float maxHealth = 80f;
        [SerializeField] private ParticleSystem destructionExplosionVFX;
        [SerializeField] private AudioClip destructionSFX;
        [SerializeField] private GameObject dropOnDestroyPrefab;
        [Range(0f, 1f)]
        [SerializeField] private float dropProbability = 0.4f;

        [Header("Materials i Hit-Flash")]
        [SerializeField] private Renderer targetRenderer;
        [SerializeField] private Color hitFlashColor = Color.white;
        [SerializeField] private float hitFlashDuration = 0.08f;

        private float currentHealth;
        private bool isDestroyed = false;
        private AudioSource audioSource;
        private Collider col;
        private Color originalColor = Color.white;
        private bool hasCachedInitialState = false;
        private Vector3 initialScale = Vector3.one;
        private Coroutine flashCoroutine;

        public bool IsDead => isDestroyed;
        public float CurrentHealth => currentHealth;
        public float MaxHealth => maxHealth;

        private void Awake()
        {
            col = GetComponent<Collider>();
            currentHealth = maxHealth;
            CacheInitialStateIfNeeded();

            // Assegurar un AudioSource configurat
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 0.7f;
            }

            // Assegurar l'etiqueta "Building"
            if (!gameObject.CompareTag("Building") && !gameObject.CompareTag("Obstacle") && !gameObject.CompareTag("Environment"))
            {
                gameObject.tag = "Building";
            }
        }

        private void CacheInitialStateIfNeeded()
        {
            if (hasCachedInitialState) return;
            hasCachedInitialState = true;
            initialScale = transform.localScale;

            if (targetRenderer == null)
            {
                targetRenderer = GetComponentInChildren<Renderer>();
            }
            if (targetRenderer != null)
            {
                originalColor = targetRenderer.material.color;
            }
        }

        #region Col·lisió amb el Jugador
        private void OnCollisionEnter(Collision collision)
        {
            if (isDestroyed) return;

            if (collision.gameObject.CompareTag("Player") || collision.gameObject.GetComponentInParent<PlayerShipController>() != null)
            {
                ContactPoint contact = collision.contacts.Length > 0 ? collision.contacts[0] : default;
                Vector3 contactPoint = contact.point;
                Vector3 pushDirection = contact.normal != Vector3.zero ? contact.normal : (collision.transform.position - transform.position).normalized;

                ApplyCollisionToPlayer(collision.gameObject, contactPoint, pushDirection);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (isDestroyed) return;

            if (other.CompareTag("Player") || other.GetComponentInParent<PlayerShipController>() != null)
            {
                Vector3 contactPoint = other.ClosestPoint(transform.position);
                Vector3 pushDirection = (other.transform.position - transform.position).normalized;

                ApplyCollisionToPlayer(other.gameObject, contactPoint, pushDirection);
            }
        }

        private void ApplyCollisionToPlayer(GameObject playerObj, Vector3 hitPoint, Vector3 pushNormal)
        {
            var health = playerObj.GetComponentInParent<PlayerHealthShield>();
            if (health != null)
            {
                health.TakeSolidCollisionDamage(collisionDamage);
            }

            var shipController = playerObj.GetComponentInParent<PlayerShipController>();
            if (shipController != null)
            {
                // Empeny lleugerament la nau en el pla X/Y per desenganxar-la de l'estructura
                Vector2 xyPush = new Vector2(pushNormal.x, pushNormal.y);
                if (xyPush.sqrMagnitude < 0.001f)
                {
                    Vector3 fromCenter = shipController.transform.position - transform.position;
                    xyPush = new Vector2(fromCenter.x, fromCenter.y);
                }
                if (xyPush.sqrMagnitude > 0.001f)
                {
                    Vector3 localPush = new Vector3(xyPush.x, xyPush.y, 0f).normalized * pushbackForce;
                    shipController.transform.position += localPush * Time.deltaTime;
                }
            }

            // Feedback VFX / SFX / Shake
            if (collisionSparksVFX != null)
            {
                collisionSparksVFX.transform.position = hitPoint;
                collisionSparksVFX.Play();
            }

            if (audioSource != null && collisionSFX != null)
            {
                audioSource.PlayOneShot(collisionSFX);
            }

            if (CameraShake.Instance != null)
            {
                CameraShake.Instance.Shake(cameraShakeIntensity, cameraShakeDuration);
            }

            // Game Feel: Micro congelament de temps per contundència de xoc físic
            GameFeelHelper.TriggerHitStop(0.04f);
        }
        #endregion

        #region IDamageable (Estructures Destruïbles)
        public void TakeDamage(float amount)
        {
            if (!isDestructible || isDestroyed) return;

            currentHealth -= amount;

            if (flashCoroutine != null) StopCoroutine(flashCoroutine);
            flashCoroutine = StartCoroutine(HitFlashRoutine());

            if (currentHealth <= 0f)
            {
                currentHealth = 0f;
                StartCoroutine(DestructionRoutine());
            }
        }

        private IEnumerator HitFlashRoutine()
        {
            CacheInitialStateIfNeeded();
            if (targetRenderer != null)
            {
                targetRenderer.material.color = hitFlashColor;
                yield return new WaitForSeconds(hitFlashDuration);
                if (targetRenderer != null)
                {
                    targetRenderer.material.color = originalColor;
                }
            }
            flashCoroutine = null;
        }

        private IEnumerator DestructionRoutine()
        {
            isDestroyed = true;

            if (col != null) col.enabled = false;

            if (destructionExplosionVFX != null)
            {
                destructionExplosionVFX.Play();
            }

            if (audioSource != null && destructionSFX != null)
            {
                audioSource.PlayOneShot(destructionSFX);
            }

            if (CameraShake.Instance != null)
            {
                CameraShake.Instance.Shake(cameraShakeIntensity * 1.5f, 0.45f);
            }

            // Drop opcional d'un ítem
            if (dropOnDestroyPrefab != null && Random.value <= dropProbability)
            {
                Instantiate(dropOnDestroyPrefab, transform.position + Vector3.up * 1.5f, Quaternion.identity);
            }

            // Animació no instantània de col·lapse (reducció suau d'escala amb fum)
            Vector3 initialScale = transform.localScale;
            float elapsed = 0f;
            float collapseTime = 0.5f;

            while (elapsed < collapseTime)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / collapseTime;
                transform.localScale = Vector3.Lerp(initialScale, Vector3.zero, t);
                yield return null;
            }

            gameObject.SetActive(false);
        }
        #endregion

        public void ResetObstacle()
        {
            CacheInitialStateIfNeeded();
            StopAllCoroutines();
            flashCoroutine = null;

            isDestroyed = false;
            currentHealth = maxHealth;
            transform.localScale = initialScale;
            if (col == null) col = GetComponent<Collider>();
            if (col != null) col.enabled = true;
            if (targetRenderer != null)
            {
                targetRenderer.material.color = originalColor;
            }
            gameObject.SetActive(true);
        }
    }
}
