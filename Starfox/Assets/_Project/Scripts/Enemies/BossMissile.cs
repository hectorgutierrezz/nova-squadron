using System.Collections;
using UnityEngine;
using Starfox.Core;
using Starfox.Player;

namespace Starfox.Enemies
{
    /// <summary>
    /// Míssil pesat guiat llançat pel Boss Final.
    /// S'orienta progressivament cap a la nau del jugador i pot ser abatut per trets làser (IDamageable).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class BossMissile : MonoBehaviour, IDamageable
    {
        [Header("Cinemàtica i Guiatge")]
        [SerializeField] private float speed = 22f;
        [SerializeField] private float turnRate = 45f; // graus per segon
        [SerializeField] private float maxLifetime = 6f;
        [SerializeField] private float damage = 25f;

        [Header("Vida (Destruïble pel Jugador)")]
        [SerializeField] private float health = 15f;

        [Header("VFX i SFX")]
        [SerializeField] private ParticleSystem explosionVFX;
        [SerializeField] private AudioClip launchSFX;
        [SerializeField] private AudioClip explosionSFX;

        private Transform playerTarget;
        private AudioSource audioSource;
        private bool isExploded = false;
        private float lifeTimer = 0f;
        private float maxHealth = 15f;

        public bool IsDead => isExploded;
        public float CurrentHealth => health;
        public float MaxHealth => maxHealth;

        private void Awake()
        {
            maxHealth = Mathf.Max(1f, health);

            if (TryGetComponent<Collider>(out var col))
            {
                col.isTrigger = true;
            }

            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 0.8f;
            }

            if (!gameObject.CompareTag("EnemyProjectile") && !gameObject.CompareTag("Enemy"))
            {
                gameObject.tag = "EnemyProjectile";
            }
        }

        private void Start()
        {
            var player = FindAnyObjectByType<PlayerShipController>();
            if (player != null)
            {
                playerTarget = player.transform;
            }

            if (audioSource != null && launchSFX != null)
            {
                audioSource.PlayOneShot(launchSFX);
            }
        }

        private void Update()
        {
            if (isExploded || Time.timeScale <= 0f) return;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing) return;

            lifeTimer += Time.deltaTime;
            if (lifeTimer >= maxLifetime)
            {
                Detonate(hitPlayer: false);
                return;
            }

            // Guiatge suau cap a la posició del jugador (amb guarda contra vector nul)
            if (playerTarget != null)
            {
                Vector3 toTarget = playerTarget.position - transform.position;
                if (toTarget.sqrMagnitude > 0.0001f)
                {
                    Quaternion targetRot = Quaternion.LookRotation(toTarget.normalized);
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, turnRate * Time.deltaTime);
                }
            }

            // Desplaçament continu endavant
            transform.position += transform.forward * (speed * Time.deltaTime);
        }

        public void TakeDamage(float amount)
        {
            if (isExploded || amount <= 0f) return;

            health = Mathf.Max(0f, health - amount);
            if (health <= 0f)
            {
                Detonate(hitPlayer: false);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (isExploded) return;

            if (other.CompareTag("Player") || other.GetComponentInParent<PlayerShipController>() != null)
            {
                var playerHealth = other.GetComponentInParent<PlayerHealthShield>();
                if (playerHealth != null)
                {
                    if (playerHealth.IsDead) return;
                    playerHealth.TakeSolidCollisionDamage(damage);
                }
                Detonate(hitPlayer: true);
                return;
            }

            if (!other.isTrigger && (other.CompareTag("Obstacle") || other.CompareTag("Building") || other.CompareTag("Environment")))
            {
                Detonate(hitPlayer: false);
            }
        }

        private void Detonate(bool hitPlayer)
        {
            isExploded = true;

            if (explosionVFX != null)
            {
                explosionVFX.transform.parent = null;
                explosionVFX.Play();
                Destroy(explosionVFX.gameObject, 2f);
            }

            if (explosionSFX != null)
            {
                if (AudioManager.Instance != null)
                    AudioManager.Instance.PlaySFXAtPosition(explosionSFX, transform.position, 1f);
                else
                    AudioSource.PlayClipAtPoint(explosionSFX, transform.position, 1f);
            }

            if (hitPlayer && CameraShake.Instance != null)
            {
                CameraShake.Instance.Shake(0.35f, 0.3f);
            }

            Destroy(gameObject);
        }
    }
}
