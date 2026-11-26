using System.Collections;
using UnityEngine;
using Starfox.Core;

namespace Starfox.Enemies
{
    /// <summary>
    /// Enemic 3: Canó Emplaçat / Torreta Estacionària.
    /// Fixat sobre estructures, ponts o plataformes. Rota el capçal cap al jugador,
    /// mostra una telegrafia breu de càrrega visual/sonora i dispara ràfegues dobles de làser.
    /// </summary>
    public class TurretEnemy : EnemyBase
    {
        [Header("Articulació de la Torreta")]
        [Tooltip("Transform que rota en Yaw (horitzontal).")]
        [SerializeField] private Transform yawPivot;
        [Tooltip("Transform dels canons que s'inclina en Pitch (vertical).")]
        [SerializeField] private Transform pitchPivot;
        [SerializeField] private float trackingSpeed = 5f;

        [Header("Telegrafia d'Atac")]
        [Tooltip("Temps de preparació abans de disparar.")]
        [SerializeField] private float chargeDuration = 0.6f;
        [SerializeField] private ParticleSystem chargeVFX;
        [SerializeField] private AudioClip chargeSFX;

        [Header("Ràfega de Tret Doble")]
        [SerializeField] private float fireRange = 85f;
        [SerializeField] private float fireCooldown = 3.0f;
        [SerializeField] private int shotsPerBurst = 4;
        [SerializeField] private float timeBetweenShots = 0.18f;
        [SerializeField] private Transform leftMuzzle;
        [SerializeField] private Transform rightMuzzle;
        [SerializeField] private string laserPoolKey = "EnemyLaser";
        [SerializeField] private AudioClip laserSFX;

        private bool isAttacking = false;
        private float nextFireTime = 0f;

        protected override void Start()
        {
            base.Start();
            nextFireTime = Time.time + Random.Range(1.0f, 2.5f);
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            isAttacking = false;
        }

        public override void ResetEnemy()
        {
            base.ResetEnemy();
            isAttacking = false;
            nextFireTime = Time.time + Random.Range(1.0f, 2.5f);
        }

        protected override void Update()
        {
            if (isDead) return;
            base.Update();

            HandleAiming();
            HandleCombatFlow();
        }

        private void HandleAiming()
        {
            if (targetPlayer == null) return;

            Vector3 toPlayer = targetPlayer.position - transform.position;

            // Yaw: rotació horitzontal
            if (yawPivot != null)
            {
                Vector3 flatDir = new Vector3(toPlayer.x, 0f, toPlayer.z);
                if (flatDir.sqrMagnitude > 0.01f)
                {
                    Quaternion targetYaw = Quaternion.LookRotation(flatDir);
                    yawPivot.rotation = Quaternion.Slerp(yawPivot.rotation, targetYaw, trackingSpeed * Time.deltaTime);
                }
            }

            // Pitch: rotació vertical dels canons
            if (pitchPivot != null && toPlayer.sqrMagnitude > 0.01f)
            {
                Quaternion targetPitch = Quaternion.LookRotation(toPlayer);
                pitchPivot.rotation = Quaternion.Slerp(pitchPivot.rotation, targetPitch, trackingSpeed * Time.deltaTime);
            }
        }

        private void HandleCombatFlow()
        {
            if (targetPlayer == null || isAttacking) return;

            float dist = Vector3.Distance(transform.position, targetPlayer.position);
            bool isFacingPlayer = transform.position.z > targetPlayer.position.z - 2f;

            if (isFacingPlayer && dist <= fireRange && Time.time >= nextFireTime)
            {
                StartCoroutine(AttackSequenceRoutine());
            }
        }

        private IEnumerator AttackSequenceRoutine()
        {
            isAttacking = true;

            // 1. Fase de telegrafia (Càrrega de brillantor / SFX)
            if (chargeVFX != null) chargeVFX.Play();
            if (audioSource != null && chargeSFX != null) audioSource.PlayOneShot(chargeSFX);

            yield return new WaitForSeconds(chargeDuration);

            if (isDead)
            {
                isAttacking = false;
                yield break;
            }

            // 2. Fase de tret alternat doble
            for (int i = 0; i < shotsPerBurst; i++)
            {
                if (isDead || targetPlayer == null) break;

                Transform activeMuzzle = (i % 2 == 0)
                    ? (leftMuzzle != null ? leftMuzzle : transform)
                    : (rightMuzzle != null ? rightMuzzle : transform);

                Vector3 aimDir = (targetPlayer.position - activeMuzzle.position).normalized;
                Quaternion rot = Quaternion.LookRotation(aimDir);

                if (ObjectPool.Instance != null && ObjectPool.Instance.HasPool(laserPoolKey))
                {
                    ObjectPool.Instance.Spawn(laserPoolKey, activeMuzzle.position, rot);
                }

                if (audioSource != null && laserSFX != null)
                {
                    audioSource.PlayOneShot(laserSFX);
                }

                yield return new WaitForSeconds(timeBetweenShots);
            }

            nextFireTime = Time.time + fireCooldown;
            isAttacking = false;
        }
    }
}
