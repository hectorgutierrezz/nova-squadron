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

        private static readonly int BaseColorPropId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorPropId = Shader.PropertyToID("_Color");

        private float currentHealth;
        private bool isDestroyed = false;
        private AudioSource audioSource;
        private Collider col;
        private bool hasCachedInitialState = false;
        private Vector3 initialScale = Vector3.one;
        private Coroutine flashCoroutine;
        private MaterialPropertyBlock propBlock;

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
            if (targetRenderer != null)
            {
                propBlock ??= new MaterialPropertyBlock();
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
            if (targetRenderer != null)
            {
                targetRenderer.SetPropertyBlock(null);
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
                // En OnCollisionEnter, contact.normal apunta cap a aquest collider; invertir-lo empeny el jugador cap enfora
                Vector3 pushDirection = contact.normal != Vector3.zero ? -contact.normal : (collision.transform.position - transform.position).normalized;

                ApplyCollisionToPlayer(collision.gameObject, contactPoint, pushDirection);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (isDestroyed) return;

            if (other.CompareTag("Player") || other.GetComponentInParent<PlayerShipController>() != null)
            {
                Vector3 contactPoint = transform.position;
                bool canClosestPoint = !(other is MeshCollider mc && !mc.convex);
                if (canClosestPoint) contactPoint = other.ClosestPoint(transform.position);
                Vector3 pushDirection = (other.transform.position - transform.position).normalized;

                ApplyCollisionToPlayer(other.gameObject, contactPoint, pushDirection);
            }
        }

        private void ApplyCollisionToPlayer(GameObject playerObj, Vector3 hitPoint, Vector3 pushNormal)
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing) return;

            var health = playerObj.GetComponentInParent<PlayerHealthShield>();
            if (health != null && (health.IsDead || health.IsInvulnerable)) return;

            if (health != null)
            {
                health.TakeSolidCollisionDamage(collisionDamage);
            }

            var shipController = playerObj.GetComponentInParent<PlayerShipController>();
            if (shipController != null)
            {
                // Impuls d'expulsió independent dels FPS i restringit als límits del raïl
                Vector2 xyPush = new Vector2(pushNormal.x, pushNormal.y);
                if (xyPush.sqrMagnitude < 0.001f)
                {
                    Vector3 fromCenter = shipController.transform.position - transform.position;
                    xyPush = new Vector2(fromCenter.x, fromCenter.y);
                }
                if (xyPush.sqrMagnitude > 0.001f)
                {
                    float pushDist = Mathf.Clamp(pushbackForce * 0.1f, 0.5f, 3.0f);
                    Vector3 localPos = shipController.transform.localPosition;
                    Vector2 pushDir = xyPush.normalized;
                    localPos.x += pushDir.x * pushDist;
                    localPos.y += pushDir.y * pushDist;

                    var rail = shipController.GetComponentInParent<RailMover>();
                    float limX = rail != null ? rail.LimitX : 14f;
                    float limY = rail != null ? rail.LimitY : 8f;
                    localPos.x = Mathf.Clamp(localPos.x, -limX, limX);
                    localPos.y = Mathf.Clamp(localPos.y, -limY, limY);
                    shipController.transform.localPosition = localPos;
                }
            }

            // Feedback VFX / SFX / Shake (arguments correctes: duration, magnitude)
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
                CameraShake.Instance.Shake(cameraShakeDuration, cameraShakeIntensity);
            }

            // Game Feel: Micro congelament de temps per contundència de xoc físic
            GameFeelHelper.TriggerHitStop(0.04f);
        }
        #endregion

        #region IDamageable (Estructures Destruïbles)
        public void TakeDamage(float amount)
        {
            if (!isDestructible || isDestroyed || amount <= 0f) return;

            currentHealth = Mathf.Max(0f, currentHealth - amount);

            if (currentHealth <= 0f)
            {
                ClearFlashColor();
                StartCoroutine(DestructionRoutine());
            }
            else
            {
                if (flashCoroutine != null) StopCoroutine(flashCoroutine);
                flashCoroutine = StartCoroutine(HitFlashRoutine());
            }
        }

        private IEnumerator HitFlashRoutine()
        {
            CacheInitialStateIfNeeded();
            if (targetRenderer != null)
            {
                ApplyFlashColor(hitFlashColor);
                yield return new WaitForSeconds(hitFlashDuration);
                ClearFlashColor();
            }
            flashCoroutine = null;
        }

        private IEnumerator DestructionRoutine()
        {
            isDestroyed = true;

            if (col != null) col.enabled = false;

            if (ObjectPool.Instance != null && ObjectPool.Instance.HasPool("BombExplosionVFX"))
            {
                ObjectPool.Instance.Spawn("BombExplosionVFX", transform.position, Quaternion.identity);
            }
            else if (destructionExplosionVFX != null)
            {
                destructionExplosionVFX.Play();
            }

            if (destructionSFX != null)
            {
                if (AudioManager.Instance != null)
                    AudioManager.Instance.PlaySFXAtPosition(destructionSFX, transform.position);
                else
                    AudioSource.PlayClipAtPoint(destructionSFX, transform.position);
            }

            if (CameraShake.Instance != null)
            {
                CameraShake.Instance.Shake(0.45f, cameraShakeIntensity * 1.3f);
            }

            // Drop opcional d'un ítem marcat com a runtime drop per netejar-lo en respawn/0-3
            if (dropOnDestroyPrefab != null && dropProbability > 0f && Random.value < dropProbability)
            {
                GameObject dropped = Instantiate(dropOnDestroyPrefab, transform.position + Vector3.up * 1.5f, Quaternion.identity);
                if (dropped.TryGetComponent<PickupBase>(out var pickup))
                {
                    pickup.IsRuntimeDrop = true;
                }
            }

            // Animació no instantània de col·lapse (reducció suau d'escala)
            Vector3 startScale = transform.localScale;
            float elapsed = 0f;
            float collapseTime = 0.5f;

            while (elapsed < collapseTime)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / collapseTime);
                transform.localScale = Vector3.Lerp(startScale, Vector3.zero, t);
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
            ClearFlashColor();
            gameObject.SetActive(true);
        }
    }
}
