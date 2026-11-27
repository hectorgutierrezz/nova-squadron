using System.Collections;
using UnityEngine;
using Starfox.Core;

namespace Starfox.Enemies
{
    /// <summary>
    /// Enemic 1: Nau Interceptor Aèria.
    /// Realitza maniobres de vol sinuoses en espai local, orienta el morro cap al jugador
    /// i dispara ràfegues de trets làser quan el jugador és dins del seu rang.
    /// </summary>
    public class InterceptorEnemy : EnemyBase
    {
        [Header("Cinemàtica i Patró de Vol")]
        [SerializeField] private float forwardSpeed = 15f;
        [SerializeField] private float weaveAmplitudeX = 6f;
        [SerializeField] private float weaveFrequencyX = 1.5f;
        [SerializeField] private float weaveAmplitudeY = 3f;
        [SerializeField] private float weaveFrequencyY = 2f;
        [SerializeField] private float maxBankAngle = 35f;

        [Header("Sistema d'Armes Làser")]
        [SerializeField] private float fireRange = 90f;
        [SerializeField] private float burstCooldown = 2.2f;
        [SerializeField] private int burstCount = 2;
        [SerializeField] private float burstInterval = 0.2f;
        [SerializeField] private Transform[] muzzles;
        [SerializeField] private string laserPoolKey = "EnemyLaser";
        [SerializeField] private AudioClip laserSFX;

        private float flightTime = 0f;
        private float nextFireTime = 0f;
        private bool isAttacking = false;
        private Vector3 initialLocalPos;

        protected override void Awake()
        {
            base.Awake();
            initialLocalPos = initialPosition;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            flightTime = 0f;
            isAttacking = false;
            nextFireTime = Time.time + Random.Range(0.5f, 1.5f);
        }

        protected override void Start()
        {
            base.Start();
            nextFireTime = Time.time + Random.Range(0.5f, 1.5f);
        }

        public override void ResetEnemy()
        {
            base.ResetEnemy();
            initialLocalPos = initialPosition;
            flightTime = 0f;
            isAttacking = false;
            nextFireTime = Time.time + Random.Range(0.5f, 1.5f);
        }

        protected override void Update()
        {
            if (isDead || !IsPlayerAliveAndPlaying()) return;
            UpdatePlayerVelocityTracking();
            if (CheckRailCulling()) return;

            HandleFlightMovement();
            HandleCombat();
        }

        private void HandleFlightMovement()
        {
            flightTime += Time.deltaTime;

            // Avanç en Z i ondulació suau començant exactament a initialLocalPos (sense pop al frame 1)
            Vector3 pos = transform.position;
            pos += Vector3.forward * (forwardSpeed * Time.deltaTime);

            float offsetX = Mathf.Sin(flightTime * weaveFrequencyX) * weaveAmplitudeX;
            float offsetY = (1f - Mathf.Cos(flightTime * weaveFrequencyY)) * 0.5f * weaveAmplitudeY;

            pos.x = initialLocalPos.x + offsetX;
            pos.y = initialLocalPos.y + offsetY;
            transform.position = pos;

            // Inclinació (Banking) composta amb Quaternions + Slerp (sense Gimbal Lock ni roll invertit)
            float dirX = Mathf.Cos(flightTime * weaveFrequencyX);
            float targetRoll = dirX * maxBankAngle;

            Quaternion baseRot;
            if (targetPlayer != null)
            {
                Vector3 toPlayer = targetPlayer.position - transform.position;
                baseRot = toPlayer.sqrMagnitude > 0.001f
                    ? Quaternion.LookRotation(toPlayer.normalized, Vector3.up)
                    : Quaternion.Euler(0f, 180f, 0f);
            }
            else
            {
                baseRot = Quaternion.Euler(0f, 180f, 0f);
            }

            Quaternion targetRot = baseRot * Quaternion.AngleAxis(targetRoll, Vector3.forward);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 1f - Mathf.Exp(-6f * Time.deltaTime));
        }

        private void HandleCombat()
        {
            if (targetPlayer == null || isAttacking) return;

            float distToPlayer = Vector3.Distance(transform.position, targetPlayer.position);
            bool isFacingPlayer = transform.position.z > targetPlayer.position.z + 2f;

            if (isFacingPlayer && distToPlayer <= fireRange && Time.time >= nextFireTime)
            {
                nextFireTime = Time.time + burstCooldown;
                StartCoroutine(FireBurstRoutine());
            }
        }

        private IEnumerator FireBurstRoutine()
        {
            isAttacking = true;
            for (int i = 0; i < burstCount; i++)
            {
                if (isDead || targetPlayer == null || !IsPlayerAliveAndPlaying()) break;
                if (transform.position.z <= targetPlayer.position.z + 2f) break;

                Transform muzzle = (muzzles != null && muzzles.Length > 0 && muzzles[i % muzzles.Length] != null)
                    ? muzzles[i % muzzles.Length]
                    : transform;

                Vector3 predictedPos = PredictTargetPosition(muzzle.position, 55f);
                Vector3 toTarget = predictedPos - muzzle.position;
                if (toTarget.sqrMagnitude > 0.0001f)
                {
                    Quaternion rot = Quaternion.LookRotation(toTarget.normalized);

                    if (ObjectPool.Instance != null && ObjectPool.Instance.HasPool(laserPoolKey))
                    {
                        ObjectPool.Instance.Spawn(laserPoolKey, muzzle.position, rot);
                    }

                    if (audioSource != null && laserSFX != null)
                    {
                        audioSource.PlayOneShot(laserSFX);
                    }
                }

                yield return new WaitForSeconds(burstInterval);
            }
            isAttacking = false;
        }
    }
}
