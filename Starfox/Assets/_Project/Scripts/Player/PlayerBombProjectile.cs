using System.Collections.Generic;
using UnityEngine;
using Starfox.Core;
using Starfox.Enemies;

namespace Starfox.Player
{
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

            // S'ignoren la nau, els altres projectils del jugador, els làsers enemics i els triggers de nivell i d'ítems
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

        // Buffers compartits per no generar escombraries a cada explosió
        private static readonly Collider[] overlapBuffer = new Collider[64];
        private static readonly HashSet<IDamageable> damagedTargets = new HashSet<IDamageable>();

        public void Detonate()
        {
            if (hasDetonated) return;
            hasDetonated = true;

            // Dany en àrea; el HashSet evita danyar dues vegades un objectiu amb diversos colliders
            int hitCount = Physics.OverlapSphereNonAlloc(transform.position, explosionRadius, overlapBuffer);
            damagedTargets.Clear();
            for (int i = 0; i < hitCount; i++)
            {
                Collider hit = overlapBuffer[i];
                if (hit.CompareTag("Player") || hit.transform.IsChildOf(transform)) continue;
                IDamageable target = hit.TryGetComponent<IDamageable>(out var directTarget)
                    ? directTarget
                    : hit.GetComponentInParent<IDamageable>();

                if (target != null && damagedTargets.Add(target))
                {
                    target.TakeDamage(baseDamage);
                }
            }
            damagedTargets.Clear();

            if (ObjectPool.Instance != null && ObjectPool.Instance.HasPool(explosionVFXPoolKey))
            {
                ObjectPool.Instance.Spawn(explosionVFXPoolKey, transform.position, Quaternion.identity);
            }

            if (explosionSFX != null)
            {
                if (AudioManager.Instance != null)
                    AudioManager.Instance.PlaySFXAtPosition(explosionSFX, transform.position);
                else
                    AudioSource.PlayClipAtPoint(explosionSFX, transform.position);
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
