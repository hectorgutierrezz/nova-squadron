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
        [Tooltip("Velocitat en espai món (80 u/s permet arribar fins al Boss a 60-80m i esquadrons llunyans).")]
        [SerializeField] private float speed = 80f;
        [SerializeField] private float lifetime = 1.45f;
        [Tooltip("Radi de proximitat: detona automàticament en acostar-se a un enemic o punt dèbil del Boss.")]
        [SerializeField] private float proximityFuseRadius = 6.5f;
        [Tooltip("Assistència suau de guiatge (homing) cap a l'enemic més proper al con d'apuntat.")]
        [SerializeField] private float homingTurnRate = 55f;

        [Header("Dany en Àrea (Explosió)")]
        [SerializeField] private float explosionRadius = 24f;
        [SerializeField] private float baseDamage = 180f;
        [Tooltip("Multiplicador de dany contra punts dèbils del Boss perquè les bombes no saltin fases d'un sol tret.")]
        [SerializeField] private float bossWeakpointDamageMultiplier = 0.65f;

        [Header("Pools & VFX")]
        [SerializeField] private string bombPoolKey = "PlayerBomb";
        [SerializeField] private string explosionVFXPoolKey = "BombExplosionVFX";
        [SerializeField] private AudioClip explosionSFX;

        private float currentLifetime = 0f;
        private bool hasDetonated = false;
        private Transform lockedTarget;
        private TrailRenderer[] cachedTrails;
        private ParticleSystem[] cachedParticles;

        public bool IsActiveInFlight => gameObject.activeInHierarchy && !hasDetonated;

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
            lockedTarget = null;

            if (cachedTrails != null)
            {
                for (int i = 0; i < cachedTrails.Length; i++) cachedTrails[i].Clear();
            }
            if (cachedParticles != null)
            {
                for (int i = 0; i < cachedParticles.Length; i++) { cachedParticles[i].Clear(true); cachedParticles[i].Play(true); }
            }

            AcquireSoftTarget();
        }

        private void AcquireSoftTarget()
        {
            Collider[] candidates = Physics.OverlapSphere(transform.position + transform.forward * 55f, 55f);
            float bestScore = float.MaxValue;
            Transform best = null;

            for (int i = 0; i < candidates.Length; i++)
            {
                Collider c = candidates[i];
                if (c == null || c.CompareTag("Player")) continue;
                IDamageable dmg = c.TryGetComponent<IDamageable>(out var d) ? d : c.GetComponentInParent<IDamageable>();
                if (dmg == null || dmg.IsDead) continue;

                // Només guiar cap a enemics o punts dèbils del Boss (no edificis)
                if (!c.CompareTag("Enemy") && !c.CompareTag("Boss") &&
                    c.GetComponentInParent<EnemyBase>() == null &&
                    c.GetComponentInParent<BossWeakpoint>() == null)
                {
                    continue;
                }

                Vector3 toTarget = c.bounds.center - transform.position;
                float dist = toTarget.magnitude;
                if (dist < 4f || dist > 110f) continue;

                float angle = Vector3.Angle(transform.forward, toTarget);
                if (angle > 24f) continue;

                float score = angle * 2.5f + dist * 0.25f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = c.transform;
                }
            }

            lockedTarget = best;
        }

        private void Update()
        {
            if (hasDetonated || Time.timeScale <= 0f) return;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing) return;

            // Guiatge suau cap a l'objectiu adquirit (estil Smart Bomb de Starfox 64)
            if (lockedTarget != null && lockedTarget.gameObject.activeInHierarchy)
            {
                IDamageable dmg = lockedTarget.GetComponentInParent<IDamageable>();
                if (dmg != null && !dmg.IsDead)
                {
                    Vector3 toTarget = lockedTarget.position - transform.position;
                    if (toTarget.sqrMagnitude > 1f)
                    {
                        Quaternion desired = Quaternion.LookRotation(toTarget.normalized);
                        transform.rotation = Quaternion.RotateTowards(transform.rotation, desired, homingTurnRate * Time.deltaTime);
                    }
                }
                else
                {
                    lockedTarget = null;
                }
            }

            float stepDist = speed * Time.deltaTime;

            // Swept SphereCast anti-tunneling
            if (Physics.SphereCast(transform.position, 1.1f, transform.forward, out RaycastHit hit, stepDist, ~0, QueryTriggerInteraction.Collide))
            {
                if (!ShouldIgnoreCollider(hit.collider))
                {
                    transform.position = hit.point;
                    Detonate();
                    return;
                }
            }

            transform.position += transform.forward * stepDist;

            // Espoleta de proximitat: detona en passar a prop d'un enemic o punt dèbil del Boss
            if (currentLifetime > 0.08f && proximityFuseRadius > 0f)
            {
                Collider[] nearby = Physics.OverlapSphere(transform.position, proximityFuseRadius);
                for (int i = 0; i < nearby.Length; i++)
                {
                    Collider c = nearby[i];
                    if (c == null || c.CompareTag("Player") || c.transform.IsChildOf(transform)) continue;
                    if (c.CompareTag("Enemy") || c.CompareTag("Boss") ||
                        c.GetComponentInParent<EnemyBase>() != null ||
                        c.GetComponentInParent<BossWeakpoint>() != null)
                    {
                        IDamageable dmg = c.TryGetComponent<IDamageable>(out var d) ? d : c.GetComponentInParent<IDamageable>();
                        if (dmg != null && !dmg.IsDead)
                        {
                            Detonate();
                            return;
                        }
                    }
                }
            }

            currentLifetime += Time.deltaTime;
            if (currentLifetime >= lifetime)
            {
                Detonate();
            }
        }

        private bool ShouldIgnoreCollider(Collider other)
        {
            if (other == null) return true;
            if (other.CompareTag("Player") || other.GetComponentInParent<PlayerShipController>() != null) return true;
            if (other.GetComponent<PlayerLaserProjectile>() != null || other.GetComponent<PlayerBombProjectile>() != null) return true;
            if (other.GetComponent<EnemyLaserProjectile>() != null) return true;
            if (other.GetComponent<Starfox.Level.CheckpointTrigger>() != null ||
                other.GetComponent<Starfox.Level.WaveTrigger>() != null ||
                other.GetComponentInParent<Starfox.Level.PickupBase>() != null) return true;
            if (other.isTrigger &&
                other.GetComponentInParent<IDamageable>() == null &&
                !other.CompareTag("Obstacle") &&
                !other.CompareTag("Building") &&
                !other.CompareTag("Environment"))
            {
                return true;
            }
            return false;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (hasDetonated || ShouldIgnoreCollider(other)) return;
            Detonate();
        }

        public void Detonate()
        {
            if (hasDetonated) return;
            hasDetonated = true;

            // Dany en àrea amb OverlapSphere: recollim primer els objectius vàlids ABANS d'aplicar dany
            // (evita que destruir les dues ales en el mateix frame exposi i danyi el nucli protegit en el mateix bucle!)
            Collider[] hits = Physics.OverlapSphere(transform.position, explosionRadius);
            HashSet<IDamageable> damagedTargets = new HashSet<IDamageable>();
            List<IDamageable> targetsToDamage = new List<IDamageable>();
            foreach (var hit in hits)
            {
                if (hit.CompareTag("Player") || hit.transform.IsChildOf(transform)) continue;
                IDamageable target = hit.TryGetComponent<IDamageable>(out var directTarget)
                    ? directTarget
                    : hit.GetComponentInParent<IDamageable>();

                if (target == null || target.IsDead) continue;
                if (target is BossWeakpoint wp && !wp.IsVulnerable) continue;

                if (damagedTargets.Add(target))
                {
                    targetsToDamage.Add(target);
                }
            }

            for (int i = 0; i < targetsToDamage.Count; i++)
            {
                IDamageable target = targetsToDamage[i];
                float dmg = target is BossWeakpoint ? baseDamage * bossWeakpointDamageMultiplier : baseDamage;
                target.TakeDamage(dmg);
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
