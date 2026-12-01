using System.Collections;
using UnityEngine;
using Starfox.Core;
using Starfox.Player;

namespace Starfox.Enemies
{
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
        private readonly RaycastHit[] hitBuffer = new RaycastHit[16];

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

        private void OnDisable()
        {
            StopBeam();
        }

        public void FireTelegraphedBeam(Transform playerTarget)
        {
            if (isFiring || !isActiveAndEnabled) return;
            StartCoroutine(BeamSequenceRoutine(playerTarget));
        }

        private IEnumerator BeamSequenceRoutine(Transform target)
        {
            isFiring = true;

            // Càrrega: avís visual i sonor mentre el canó apunta al jugador
            if (chargeParticles != null) chargeParticles.Play();
            if (audioSource != null && chargeSFX != null) audioSource.PlayOneShot(chargeSFX);

            if (chargeLineRenderer != null)
            {
                chargeLineRenderer.enabled = true;
            }

            float chargeTimer = 0f;
            Vector3 lockedAimDirection = transform.forward;
            while (chargeTimer < chargeDuration)
            {
                if (Time.timeScale <= 0f || (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing))
                {
                    yield return null;
                    continue;
                }

                chargeTimer += Time.deltaTime;
                Vector3 aimPos = target != null ? target.position : transform.position + transform.forward * beamLength;
                Vector3 toAim = aimPos - transform.position;
                if (toAim.sqrMagnitude > 0.001f)
                {
                    lockedAimDirection = toAim.normalized;
                    transform.rotation = Quaternion.LookRotation(lockedAimDirection, Vector3.up);
                }

                if (chargeLineRenderer != null)
                {
                    chargeLineRenderer.SetPosition(0, transform.position);
                    chargeLineRenderer.SetPosition(1, aimPos);
                }

                yield return null;
            }

            if (chargeLineRenderer != null) chargeLineRenderer.enabled = false;
            if (chargeParticles != null) chargeParticles.Stop();

            // Tret: escombrat de -sweepAngle/2 a +sweepAngle/2 al voltant de la direcció avisada
            if (firingMuzzleParticles != null) firingMuzzleParticles.Play();
            if (audioSource != null && fireSFX != null) audioSource.PlayOneShot(fireSFX);
            if (beamLineRenderer != null) beamLineRenderer.enabled = true;

            if (CameraShake.Instance != null)
            {
                CameraShake.Instance.Shake(fireDuration, 0.25f);
            }

            float fireTimer = 0f;
            float safeFireDuration = Mathf.Max(0.05f, fireDuration);
            Quaternion lockedLocalRot = transform.localRotation;

            while (fireTimer < safeFireDuration)
            {
                if (Time.timeScale <= 0f || (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing))
                {
                    yield return null;
                    continue;
                }

                fireTimer += Time.deltaTime;
                float progress = Mathf.Clamp01(fireTimer / safeFireDuration);

                // D'esquerra a dreta, amb acceleració i frenada suaus
                float eased = progress * progress * (3f - 2f * progress);
                float angle = Mathf.Lerp(-sweepAngle * 0.5f, sweepAngle * 0.5f, eased);
                transform.localRotation = lockedLocalRot * Quaternion.Euler(0f, angle, 0f);

                Vector3 startPos = transform.position;
                Vector3 endPos = startPos + transform.forward * beamLength;

                // El feix travessa el boss, els projectils i els triggers invisibles
                // NonAlloc + ordenació per inserció: evita crear un array i una lambda cada frame
                int hitCount = Physics.SphereCastNonAlloc(startPos, 1.2f, transform.forward, hitBuffer, beamLength, hitLayers);
                if (hitCount > 0)
                {
                    SortHitsByDistance(hitCount);
                    for (int i = 0; i < hitCount; i++)
                    {
                        RaycastHit hit = hitBuffer[i];
                        Collider col = hit.collider;
                        if (col == null) continue;

                        if (col.CompareTag("Boss") || col.GetComponentInParent<BossController>() != null || col.GetComponentInParent<BossWeakpoint>() != null) continue;
                        if (col.GetComponent<PlayerLaserProjectile>() != null || col.GetComponent<PlayerBombProjectile>() != null ||
                            col.GetComponent<EnemyLaserProjectile>() != null || col.GetComponent<BossMissile>() != null) continue;
                        if (col.GetComponent<Starfox.Level.CheckpointTrigger>() != null ||
                            col.GetComponent<Starfox.Level.WaveTrigger>() != null ||
                            col.GetComponentInParent<Starfox.Level.PickupBase>() != null) continue;

                        if (col.CompareTag("Player") || col.GetComponentInParent<PlayerShipController>() != null)
                        {
                            endPos = hit.point;
                            var playerHealth = col.GetComponentInParent<PlayerHealthShield>();
                            if (playerHealth != null)
                            {
                                playerHealth.TakeContinuousDamage(damagePerSecond * Time.deltaTime, isSolidCollision: true);
                            }
                            break;
                        }

                        if (!col.isTrigger)
                        {
                            endPos = hit.point;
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

            // Final: el canó torna a la posició de repòs
            transform.localRotation = initialLocalRotation;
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

        private void SortHitsByDistance(int count)
        {
            for (int i = 1; i < count; i++)
            {
                RaycastHit current = hitBuffer[i];
                int j = i - 1;
                while (j >= 0 && hitBuffer[j].distance > current.distance)
                {
                    hitBuffer[j + 1] = hitBuffer[j];
                    j--;
                }
                hitBuffer[j + 1] = current;
            }
        }
    }
}
