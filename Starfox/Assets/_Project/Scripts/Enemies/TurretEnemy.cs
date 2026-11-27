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
        private Quaternion initialYawLocalRot = Quaternion.identity;
        private Quaternion initialPitchLocalRot = Quaternion.identity;

        protected override void Awake()
        {
            base.Awake();
            if (yawPivot != null) initialYawLocalRot = yawPivot.localRotation;
            if (pitchPivot != null) initialPitchLocalRot = pitchPivot.localRotation;
        }

        protected override void Start()
        {
            base.Start();
            nextFireTime = Time.time + Random.Range(1.0f, 2.5f);
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            isAttacking = false;
            nextFireTime = Time.time + Random.Range(1.0f, 2.5f);
        }

        protected override void Die()
        {
            isAttacking = false;
            if (chargeVFX != null) chargeVFX.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            base.Die();
        }

        public override void ResetEnemy()
        {
            base.ResetEnemy();
            isAttacking = false;
            nextFireTime = Time.time + Random.Range(1.0f, 2.5f);
            if (yawPivot != null) yawPivot.localRotation = initialYawLocalRot;
            if (pitchPivot != null) pitchPivot.localRotation = initialPitchLocalRot;
            if (chargeVFX != null) chargeVFX.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        protected override void Update()
        {
            if (isDead || !IsPlayerAliveAndPlaying()) return;
            UpdatePlayerVelocityTracking();
            if (CheckRailCulling()) return;

            HandleAiming();
            HandleCombatFlow();
        }

        private void HandleAiming()
        {
            if (targetPlayer == null) return;

            float t = 1f - Mathf.Exp(-trackingSpeed * Time.deltaTime);

            // Yaw: rotació horitzontal des de la posició real del pivot
            if (yawPivot != null)
            {
                Vector3 predicted = PredictTargetPosition(yawPivot.position, 55f);
                Vector3 toPlayerYaw = predicted - yawPivot.position;
                Vector3 flatDir = new Vector3(toPlayerYaw.x, 0f, toPlayerYaw.z);
                if (flatDir.sqrMagnitude > 0.01f)
                {
                    Quaternion targetYaw = Quaternion.LookRotation(flatDir);
                    yawPivot.rotation = Quaternion.Slerp(yawPivot.rotation, targetYaw, t);
                }
            }

            // Pitch: rotació vertical local respecte al pare (respecta jerarquia sense lluitar contra yawPivot)
            if (pitchPivot != null)
            {
                Vector3 predicted = PredictTargetPosition(pitchPivot.position, 55f);
                Vector3 toPlayerPitch = predicted - pitchPivot.position;
                if (toPlayerPitch.sqrMagnitude > 0.01f)
                {
                    if (yawPivot != null && pitchPivot.IsChildOf(yawPivot))
                    {
                        Vector3 localDir = yawPivot.InverseTransformDirection(toPlayerPitch.normalized);
                        float pitchDeg = -Mathf.Atan2(localDir.y, Mathf.Max(0.01f, localDir.z)) * Mathf.Rad2Deg;
                        pitchDeg = Mathf.Clamp(pitchDeg, -75f, 45f);
                        Quaternion targetLocalPitch = Quaternion.Euler(pitchDeg, 0f, 0f);
                        pitchPivot.localRotation = Quaternion.Slerp(pitchPivot.localRotation, targetLocalPitch, t);
                    }
                    else
                    {
                        Quaternion targetPitch = Quaternion.LookRotation(toPlayerPitch);
                        pitchPivot.rotation = Quaternion.Slerp(pitchPivot.rotation, targetPitch, t);
                    }
                }
            }
        }

        private void HandleCombatFlow()
        {
            if (targetPlayer == null || isAttacking) return;

            float dist = Vector3.Distance(transform.position, targetPlayer.position);
            bool isFacingPlayer = transform.position.z > targetPlayer.position.z + 4f;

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

            if (isDead || targetPlayer == null || !IsPlayerAliveAndPlaying() || transform.position.z <= targetPlayer.position.z + 2f)
            {
                if (chargeVFX != null) chargeVFX.Stop();
                isAttacking = false;
                yield break;
            }

            // 2. Fase de tret alternat doble amb predicció d'objectiu
            for (int i = 0; i < shotsPerBurst; i++)
            {
                if (isDead || targetPlayer == null || !IsPlayerAliveAndPlaying()) break;
                if (transform.position.z <= targetPlayer.position.z + 2f) break;

                Transform activeMuzzle = (i % 2 == 0)
                    ? (leftMuzzle != null ? leftMuzzle : transform)
                    : (rightMuzzle != null ? rightMuzzle : transform);

                Vector3 predictedPos = PredictTargetPosition(activeMuzzle.position, 55f);
                Vector3 toTarget = predictedPos - activeMuzzle.position;
                if (toTarget.sqrMagnitude > 0.0001f)
                {
                    Quaternion rot = Quaternion.LookRotation(toTarget.normalized);

                    if (ObjectPool.Instance != null && ObjectPool.Instance.HasPool(laserPoolKey))
                    {
                        ObjectPool.Instance.Spawn(laserPoolKey, activeMuzzle.position, rot);
                    }

                    if (audioSource != null && laserSFX != null)
                    {
                        audioSource.PlayOneShot(laserSFX);
                    }
                }

                yield return new WaitForSeconds(timeBetweenShots);
            }

            nextFireTime = Time.time + fireCooldown;
            isAttacking = false;
        }
    }
}
