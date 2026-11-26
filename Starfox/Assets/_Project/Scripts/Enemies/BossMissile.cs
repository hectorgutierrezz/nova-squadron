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

        public bool IsDead => isExploded;
        public float CurrentHealth => health;
        public float MaxHealth => 15f;

        private void Awake()
        {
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
            if (isExploded) return;

            lifeTimer += Time.deltaTime;
            if (lifeTimer >= maxLifetime)
            {
                Detonate(hitPlayer: false);
                return;
            }

            // Guiatge suau cap a la posició del jugador
            if (playerTarget != null)
            {
                Vector3 targetDir = (playerTarget.position - transform.position).normalized;
                Quaternion targetRot = Quaternion.LookRotation(targetDir);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, turnRate * Time.deltaTime);
            }

            // Desplaçament continu endavant
            transform.position += transform.forward * (speed * Time.deltaTime);
        }

        public void TakeDamage(float amount)
        {
            if (isExploded) return;

            health -= amount;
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
                    playerHealth.TakeSolidCollisionDamage(damage);
                }
                Detonate(hitPlayer: true);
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
