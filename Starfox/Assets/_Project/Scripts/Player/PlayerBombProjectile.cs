using System.Collections.Generic;
using UnityEngine;
using Starfox.Core;
using Starfox.Enemies;

namespace Starfox.Player
{
    /// <summary>
    /// Projectil de bomba intel·ligent que viatja cap al punt d'apuntat i detona
    /// per contacte o temps límit aplicant dany en àrea amb OverlapSphere.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    [RequireComponent(typeof(Rigidbody))]
    public class PlayerBombProjectile : MonoBehaviour
    {
        [Header("Cinemàtica")]
        [Tooltip("Velocitat en espai món (amb raïl a 25 u/s, 62.5 u/s recorre 45u en 1.2s).")]
        [SerializeField] private float speed = 62.5f;
        [SerializeField] private float lifetime = 1.2f;

        [Header("Dany en Àrea (Explosió)")]
        [SerializeField] private float explosionRadius = 15f;
        [SerializeField] private float baseDamage = 150f;

        [Header("Pools & VFX")]
        [SerializeField] private string bombPoolKey = "PlayerBomb";
        [SerializeField] private string explosionVFXPoolKey = "BombExplosionVFX";
        [SerializeField] private AudioClip explosionSFX;

        private float currentLifetime = 0f;
        private bool hasDetonated = false;
        private TrailRenderer[] cachedTrails;
        private ParticleSystem[] cachedParticles;

        private void Awake()
        {
            if (TryGetComponent<Rigidbody>(out var rb))
            {
                rb.isKinematic = true;
                rb.useGravity = false;
            }

            if (TryGetComponent<Collider>(out var col))
            {
                col.isTrigger = true;
            }

            cachedTrails = GetComponentsInChildren<TrailRenderer>(true);
            cachedParticles = GetComponentsInChildren<ParticleSystem>(true);
        }

        private void OnEnable()
        {
            currentLifetime = 0f;
            hasDetonated = false;

            if (cachedTrails != null)
            {
                for (int i = 0; i < cachedTrails.Length; i++) cachedTrails[i].Clear();
            }
            if (cachedParticles != null)
            {
                for (int i = 0; i < cachedParticles.Length; i++) { cachedParticles[i].Clear(true); cachedParticles[i].Play(true); }
            }
        }

        private void Update()
        {
            if (hasDetonated || Time.timeScale <= 0f) return;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing) return;

            transform.position += transform.forward * (speed * Time.deltaTime);

            currentLifetime += Time.deltaTime;
            if (currentLifetime >= lifetime)
            {
                Detonate();
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (hasDetonated) return;

            // Ignorar la nau del jugador, els propis projectils i triggers invisibles de nivell/pickups/làsers enemics
            if (other.CompareTag("Player") || other.GetComponentInParent<PlayerShipController>() != null) return;
            if (other.GetComponent<PlayerLaserProjectile>() != null || other.GetComponent<PlayerBombProjectile>() != null) return;
            if (other.GetComponent<EnemyLaserProjectile>() != null) return;
            if (other.GetComponent<Starfox.Level.CheckpointTrigger>() != null ||
                other.GetComponent<Starfox.Level.WaveTrigger>() != null ||
                other.GetComponentInParent<Starfox.Level.PickupBase>() != null) return;
            if (other.isTrigger &&
                other.GetComponentInParent<IDamageable>() == null &&
                !other.CompareTag("Obstacle") &&
                !other.CompareTag("Building") &&
                !other.CompareTag("Environment"))
            {
                return;
            }

            Detonate();
        }

        public void Detonate()
        {
            if (hasDetonated) return;
            hasDetonated = true;

            // Dany en àrea amb OverlapSphere evitant aplicar doble dany al mateix objectiu amb múltiples colliders
            Collider[] hits = Physics.OverlapSphere(transform.position, explosionRadius);
            HashSet<IDamageable> damagedTargets = new HashSet<IDamageable>();
            foreach (var hit in hits)
            {
                if (hit.CompareTag("Player") || hit.transform.IsChildOf(transform)) continue;
                IDamageable target = hit.TryGetComponent<IDamageable>(out var directTarget)
                    ? directTarget
                    : hit.GetComponentInParent<IDamageable>();

                if (target != null && damagedTargets.Add(target))
                {
                    target.TakeDamage(baseDamage);
                }
            }

            // Invocar VFX d'explosió del pool
            if (ObjectPool.Instance != null && ObjectPool.Instance.HasPool(explosionVFXPoolKey))
            {
                ObjectPool.Instance.Spawn(explosionVFXPoolKey, transform.position, Quaternion.identity);
            }

            if (explosionSFX != null)
            {
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlaySFX(explosionSFX, 1f);
                }
                else
                {
                    Vector3 soundPos = Camera.main != null ? Camera.main.transform.position : transform.position;
                    AudioSource.PlayClipAtPoint(explosionSFX, soundPos, 1f);
                }
            }

            CameraShake.TriggerShake(0.35f, 0.45f);
            GameFeelHelper.TriggerHitStop(0.04f);

            ReturnToPool();
        }

        public void ForceReturnToPool()
        {
            hasDetonated = true;
            ReturnToPool();
        }

        private void ReturnToPool()
        {
            if (ObjectPool.Instance != null && ObjectPool.Instance.HasPool(bombPoolKey))
            {
                ObjectPool.Instance.Despawn(bombPoolKey, gameObject);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(transform.position, explosionRadius);
        }
    }
}
