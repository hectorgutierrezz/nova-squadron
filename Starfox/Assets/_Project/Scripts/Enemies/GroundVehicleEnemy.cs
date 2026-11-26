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
        private float patrolDirection = 1f;
        private float nextFireTime = 0f;

        protected override void Start()
        {
            base.Start();
            startPosition = transform.position;
            nextFireTime = Time.time + Random.Range(1.0f, 2.0f);
        }

        protected override void Update()
        {
            if (isDead) return;
            base.Update();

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

            Vector3 directionToPlayer = targetPlayer.position - turretPivot.position;
            Quaternion targetRot = Quaternion.LookRotation(directionToPlayer);

            // Restringir el pitch ascendent per no girar cap al terra
            Vector3 euler = targetRot.eulerAngles;
            float pitch = euler.x;
            if (pitch > 180f) pitch -= 360f;
            pitch = Mathf.Clamp(pitch, minPitchAngle, maxPitchAngle);

            Quaternion clampedRot = Quaternion.Euler(pitch, euler.y, 0f);
            turretPivot.rotation = Quaternion.Slerp(turretPivot.rotation, clampedRot, turretRotationSpeed * Time.deltaTime);
        }

        private void HandleShooting()
        {
            if (targetPlayer == null) return;

            float dist = Vector3.Distance(transform.position, targetPlayer.position);
            bool isFacingPlayer = transform.position.z > targetPlayer.position.z - 5f;

            if (isFacingPlayer && dist <= fireRange && Time.time >= nextFireTime)
            {
                nextFireTime = Time.time + fireInterval;
                FireAscendingShot();
            }
        }

        private void FireAscendingShot()
        {
            Transform muzzle = muzzlePoint != null ? muzzlePoint : (turretPivot != null ? turretPivot : transform);
            Vector3 aimDir = (targetPlayer.position - muzzle.position).normalized;
            Quaternion rot = Quaternion.LookRotation(aimDir);

            if (ObjectPool.Instance != null && ObjectPool.Instance.HasPool(projectilePoolKey))
            {
                ObjectPool.Instance.Spawn(projectilePoolKey, muzzle.position, rot);
            }

            if (muzzleVFX != null) muzzleVFX.Play();
            if (audioSource != null && fireSFX != null) audioSource.PlayOneShot(fireSFX);
        }
    }
}
