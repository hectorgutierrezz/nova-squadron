using UnityEngine;
using Starfox.Core;

namespace Starfox.Enemies
{
    /// <summary>
    /// Enemic 2: Vehicle Terrestre (Hovertank / Rover).
    /// Avança o patrulla per la superfície inferior del canó/carretera, orienta el seu canó
    /// superior cap a l'alçada del jugador i dispara projectils ascendents terra-aire.
    /// </summary>
    public class GroundVehicleEnemy : EnemyBase
    {
        [Header("Patrulla Terrestre")]
        [SerializeField] private float patrolSpeed = 6f;
        [SerializeField] private float patrolWidth = 10f;
        [SerializeField] private float forwardSpeed = 0f;

        [Header("Torreta i Punteria")]
        [SerializeField] private Transform turretPivot;
        [SerializeField] private float turretRotationSpeed = 4f;
        [SerializeField] private float minPitchAngle = -10f;
        [SerializeField] private float maxPitchAngle = 65f;

        [Header("Sistema de Tret Terra-Aire")]
        [SerializeField] private float fireRange = 75f;
        [SerializeField] private float fireInterval = 2.5f;
        [SerializeField] private Transform muzzlePoint;
        [SerializeField] private string projectilePoolKey = "EnemyLaser";
        [SerializeField] private AudioClip fireSFX;
        [SerializeField] private ParticleSystem muzzleVFX;

        private Vector3 startPosition;
        private Quaternion initialTurretRotation = Quaternion.identity;
        private float patrolDirection = 1f;
        private float nextFireTime = 0f;

        protected override void Awake()
        {
            base.Awake();
            if (turretPivot != null) initialTurretRotation = turretPivot.localRotation;
        }

        protected override void Start()
        {
            base.Start();
            startPosition = initialPosition;
            nextFireTime = Time.time + Random.Range(1.0f, 2.0f);
        }

        public override void ResetEnemy()
        {
            base.ResetEnemy();
            startPosition = initialPosition;
            patrolDirection = 1f;
            nextFireTime = Time.time + Random.Range(1.0f, 2.0f);
            if (turretPivot != null) turretPivot.localRotation = initialTurretRotation;
            if (muzzleVFX != null) muzzleVFX.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        protected override void Update()
        {
            if (isDead || !IsPlayerAliveAndPlaying()) return;
            UpdatePlayerVelocityTracking();
            if (CheckRailCulling()) return;

            HandlePatrol();
            HandleTurretAiming();
            HandleShooting();
        }

        private void HandlePatrol()
        {
            Vector3 pos = transform.position;

            // Moviment lateral de patrulla entre els límits de la carretera
            pos.x += patrolDirection * patrolSpeed * Time.deltaTime;
            pos.z += forwardSpeed * Time.deltaTime;

            if (pos.x > startPosition.x + patrolWidth)
            {
                pos.x = startPosition.x + patrolWidth;
                patrolDirection = -1f;
            }
            else if (pos.x < startPosition.x - patrolWidth)
            {
                pos.x = startPosition.x - patrolWidth;
                patrolDirection = 1f;
            }

            transform.position = pos;
        }

        private void HandleTurretAiming()
        {
            if (targetPlayer == null || turretPivot == null) return;

            Vector3 predictedTarget = PredictTargetPosition(turretPivot.position, 55f);
            Vector3 directionToPlayer = predictedTarget - turretPivot.position;
            if (directionToPlayer.sqrMagnitude < 0.001f) return;

            Quaternion targetRot = Quaternion.LookRotation(directionToPlayer);

            // A Unity, inclinar el canó cap amunt (+Y) correspon a un angle X negatiu:
            // així [-maxPitchAngle, -minPitchAngle] preserva correctament el signe de minPitchAngle.
            Vector3 euler = targetRot.eulerAngles;
            float pitch = euler.x;
            if (pitch > 180f) pitch -= 360f;
            float minXRot = Mathf.Min(-maxPitchAngle, -minPitchAngle);
            float maxXRot = Mathf.Max(-maxPitchAngle, -minPitchAngle);
            pitch = Mathf.Clamp(pitch, minXRot, maxXRot);

            Quaternion clampedRot = Quaternion.Euler(pitch, euler.y, 0f);
            float t = 1f - Mathf.Exp(-turretRotationSpeed * Time.deltaTime);
            turretPivot.rotation = Quaternion.Slerp(turretPivot.rotation, clampedRot, t);
        }

        private void HandleShooting()
        {
            if (targetPlayer == null) return;

            float dist = Vector3.Distance(transform.position, targetPlayer.position);
            bool isFacingPlayer = transform.position.z > targetPlayer.position.z + 2f;

            if (isFacingPlayer && dist <= fireRange && Time.time >= nextFireTime)
            {
                nextFireTime = Time.time + fireInterval;
                FireAscendingShot();
            }
        }

        private void FireAscendingShot()
        {
            Transform muzzle = muzzlePoint != null ? muzzlePoint : (turretPivot != null ? turretPivot : transform);
            Vector3 predictedPos = PredictTargetPosition(muzzle.position, 55f);
            Vector3 toTarget = predictedPos - muzzle.position;
            if (toTarget.sqrMagnitude < 0.0001f) return;

            Quaternion rot = Quaternion.LookRotation(toTarget.normalized);

            if (ObjectPool.Instance != null && ObjectPool.Instance.HasPool(projectilePoolKey))
            {
                ObjectPool.Instance.Spawn(projectilePoolKey, muzzle.position, rot);
            }

            if (muzzleVFX != null) muzzleVFX.Play();
            if (audioSource != null && fireSFX != null) audioSource.PlayOneShot(fireSFX);
        }
    }
}
