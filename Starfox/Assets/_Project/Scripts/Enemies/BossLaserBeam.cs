using System.Collections;
using UnityEngine;
using Starfox.Core;
using Starfox.Player;

namespace Starfox.Enemies
{
    /// <summary>
    /// Canó làser pesat telegrafiat del Boss Final.
    /// Fase 1: Telegrafia amb feix guia d'avís i so de càrrega d'energia.
    /// Fase 2: Descàrrega d'un feix d'alta energia que escombra l'arena i infligeix dany continu/crític.
    /// </summary>
    public class BossLaserBeam : MonoBehaviour
    {
        [Header("Configuració del Feix")]
        [SerializeField] private float beamLength = 80f;
        [SerializeField] private float damagePerSecond = 40f;
        [SerializeField] private LayerMask hitLayers = ~0;

        [Header("Temps i Escombrat")]
        [Tooltip("Temps de càrrega prèvia amb avís telegrafiat (segons).")]
        [SerializeField] private float chargeDuration = 1.2f;
        [Tooltip("Durada de l'emissió del feix de màxima potència (segons).")]
        [SerializeField] private float fireDuration = 2.0f;
        [Tooltip("Angle d'escombrat horitzontal durant el tret (graus).")]
        [SerializeField] private float sweepAngle = 35f;

        [Header("Components Visuals")]
        [SerializeField] private LineRenderer chargeLineRenderer;
        [SerializeField] private LineRenderer beamLineRenderer;
        [SerializeField] private ParticleSystem chargeParticles;
        [SerializeField] private ParticleSystem firingMuzzleParticles;

        [Header("Efectes Sonors")]
        [SerializeField] private AudioClip chargeSFX;
        [SerializeField] private AudioClip fireSFX;

        private AudioSource audioSource;
        private bool isFiring = false;
        private Quaternion initialLocalRotation;

        public bool IsFiring => isFiring;

        private void Awake()
        {
            initialLocalRotation = transform.localRotation;
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 0.7f;
            }

            if (chargeLineRenderer != null) chargeLineRenderer.enabled = false;
            if (beamLineRenderer != null) beamLineRenderer.enabled = false;
        }

        /// <summary>
        /// Inicia la seqüència telegrafiada de tret làser.
        /// </summary>
        public void FireTelegraphedBeam(Transform playerTarget)
        {
            if (isFiring) return;
            StartCoroutine(BeamSequenceRoutine(playerTarget));
        }

        private IEnumerator BeamSequenceRoutine(Transform target)
        {
            isFiring = true;

            // 1. Fase de Càrrega i Telegrafia (avís visual + sonor)
            if (chargeParticles != null) chargeParticles.Play();
            if (audioSource != null && chargeSFX != null) audioSource.PlayOneShot(chargeSFX);

            if (chargeLineRenderer != null)
            {
                chargeLineRenderer.enabled = true;
            }

            float chargeTimer = 0f;
            while (chargeTimer < chargeDuration)
            {
                chargeTimer += Time.deltaTime;
                Vector3 aimPos = target != null ? target.position : transform.position + transform.forward * beamLength;

                if (chargeLineRenderer != null)
                {
                    chargeLineRenderer.SetPosition(0, transform.position);
                    chargeLineRenderer.SetPosition(1, aimPos);
                }

                yield return null;
            }

            if (chargeLineRenderer != null) chargeLineRenderer.enabled = false;
            if (chargeParticles != null) chargeParticles.Stop();

            // 2. Fase de Tret Potent amb Escombrat
            if (firingMuzzleParticles != null) firingMuzzleParticles.Play();
            if (audioSource != null && fireSFX != null) audioSource.PlayOneShot(fireSFX);
            if (beamLineRenderer != null) beamLineRenderer.enabled = true;

            if (CameraShake.Instance != null)
            {
                CameraShake.Instance.Shake(0.25f, fireDuration);
            }

            float fireTimer = 0f;
            Quaternion baseRot = transform.localRotation;

            while (fireTimer < fireDuration)
            {
                fireTimer += Time.deltaTime;
                float progress = fireTimer / fireDuration;

                // Escombrat d'esquerra a dreta en l'eix Y local
                float angle = Mathf.Sin(progress * Mathf.PI) * sweepAngle - (sweepAngle * 0.5f);
                transform.localRotation = baseRot * Quaternion.Euler(0f, angle, 0f);

                Vector3 startPos = transform.position;
                Vector3 endPos = startPos + transform.forward * beamLength;

                // Test de col·lisió travessant el propi cos del Boss, projectils i triggers invisibles
                RaycastHit[] hits = Physics.SphereCastAll(startPos, 1.2f, transform.forward, beamLength, hitLayers);
                if (hits != null && hits.Length > 0)
                {
                    System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
                    for (int i = 0; i < hits.Length; i++)
                    {
                        Collider col = hits[i].collider;
                        if (col == null) continue;

                        if (col.CompareTag("Boss") || col.GetComponentInParent<BossController>() != null || col.GetComponentInParent<BossWeakpoint>() != null) continue;
                        if (col.GetComponent<PlayerLaserProjectile>() != null || col.GetComponent<PlayerBombProjectile>() != null ||
                            col.GetComponent<EnemyLaserProjectile>() != null || col.GetComponent<BossMissile>() != null) continue;
                        if (col.GetComponent<Starfox.Level.CheckpointTrigger>() != null ||
                            col.GetComponent<Starfox.Level.WaveTrigger>() != null ||
                            col.GetComponentInParent<Starfox.Level.PickupBase>() != null) continue;

                        if (col.CompareTag("Player") || col.GetComponentInParent<PlayerShipController>() != null)
                        {
                            endPos = hits[i].point;
                            var playerHealth = col.GetComponentInParent<PlayerHealthShield>();
                            if (playerHealth != null)
                            {
                                playerHealth.TakeSolidCollisionDamage(damagePerSecond * Time.deltaTime);
                            }
                            break;
                        }

                        if (!col.isTrigger)
                        {
                            endPos = hits[i].point;
                            break;
                        }
                    }
                }

                if (beamLineRenderer != null)
                {
                    beamLineRenderer.SetPosition(0, startPos);
                    beamLineRenderer.SetPosition(1, endPos);
                }

                yield return null;
            }

            // 3. Finalització i retorn a repòs
            transform.localRotation = baseRot;
            if (beamLineRenderer != null) beamLineRenderer.enabled = false;
            if (firingMuzzleParticles != null) firingMuzzleParticles.Stop();

            isFiring = false;
        }

        public void StopBeam()
        {
            StopAllCoroutines();
            transform.localRotation = initialLocalRotation;
            if (chargeLineRenderer != null) chargeLineRenderer.enabled = false;
            if (beamLineRenderer != null) beamLineRenderer.enabled = false;
            if (chargeParticles != null) chargeParticles.Stop();
            if (firingMuzzleParticles != null) firingMuzzleParticles.Stop();
            isFiring = false;
        }
    }
}
