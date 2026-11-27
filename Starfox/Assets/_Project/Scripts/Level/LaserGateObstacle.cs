using System.Collections;
using UnityEngine;

namespace Starfox.Level
{
    /// <summary>
    /// Obstacle 2: Porta o Barrera Làser Intermitent / Pilars Mòbils.
    /// Bloqueja una secció del túnel amb un feix làser o columna que s'activa i desactiva
    /// periòdicament, obligant al jugador a calibrar el ritme i navegar pel buit lliure.
    /// </summary>
    public class LaserGateObstacle : ObstacleBase
    {
        [Header("Comportament del Feix Làser")]
        [SerializeField] private GameObject laserBeamVisual;
        [SerializeField] private Collider laserBeamCollider;
        [SerializeField] private float activeDuration = 2.0f;
        [SerializeField] private float inactiveDuration = 2.0f;
        [SerializeField] private float warningDuration = 0.5f;

        [Header("Efectes de Càrrega i Feix")]
        [SerializeField] private AudioSource beamAudioSource;
        [SerializeField] private AudioClip beamActiveLoopSFX;
        [SerializeField] private AudioClip warningSFX;
        [SerializeField] private ParticleSystem warningParticles;

        private Coroutine cycleCoroutine;
        private bool isBeamActive = true;
        private Collider rootCollider;
        private WaitForSeconds waitActive;
        private WaitForSeconds waitInactive;
        private WaitForSeconds waitBlink;

        protected override void Awake()
        {
            base.Awake();

            // Rigidbody cinemàtic a l'arrel perquè les col·lisions d'un laserBeamCollider fill es propaguin a ObstacleBase
            if (!TryGetComponent<Rigidbody>(out var rb))
            {
                rb = gameObject.AddComponent<Rigidbody>();
            }
            rb.isKinematic = true;
            rb.useGravity = false;

            rootCollider = GetComponent<Collider>();
            if (laserBeamCollider == null && laserBeamVisual != null)
            {
                laserBeamCollider = laserBeamVisual.GetComponent<Collider>();
            }
            if (laserBeamCollider == null)
            {
                laserBeamCollider = rootCollider;
            }

            if (beamAudioSource != null && beamActiveLoopSFX != null)
            {
                beamAudioSource.clip = beamActiveLoopSFX;
                beamAudioSource.loop = true;
            }

            waitActive = new WaitForSeconds(Mathf.Max(0.1f, activeDuration));
            waitInactive = new WaitForSeconds(Mathf.Max(0f, inactiveDuration - warningDuration));
            waitBlink = new WaitForSeconds(0.1f);
        }

        private void OnEnable()
        {
            if (cycleCoroutine != null) StopCoroutine(cycleCoroutine);
            cycleCoroutine = StartCoroutine(LaserCycleRoutine());
        }

        private void OnDisable()
        {
            if (cycleCoroutine != null)
            {
                StopCoroutine(cycleCoroutine);
                cycleCoroutine = null;
            }
            if (warningParticles != null) warningParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (beamAudioSource != null && beamAudioSource.isPlaying) beamAudioSource.Stop();
            isBeamActive = false;
        }

        public void ResetObstacle()
        {
            if (cycleCoroutine != null)
            {
                StopCoroutine(cycleCoroutine);
                cycleCoroutine = null;
            }
            if (warningParticles != null) warningParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (beamAudioSource != null && beamAudioSource.isPlaying) beamAudioSource.Stop();

            SetBeamState(true);
            gameObject.SetActive(true);
            if (isActiveAndEnabled)
            {
                cycleCoroutine = StartCoroutine(LaserCycleRoutine());
            }
        }

        private IEnumerator LaserCycleRoutine()
        {
            while (true)
            {
                // 1. Estat Actiu: el làser danya en xocar
                SetBeamState(true);
                yield return waitActive;

                // 2. Estat Inactiu: pas lliure
                SetBeamState(false);
                yield return waitInactive;

                // 3. Telegrafia d'avís abans de reactivar (parpelleig / partícules)
                if (warningParticles != null) warningParticles.Play();
                if (beamAudioSource != null && warningSFX != null) beamAudioSource.PlayOneShot(warningSFX);

                float warnElapsed = 0f;
                bool blink = false;
                while (warnElapsed < warningDuration)
                {
                    warnElapsed += 0.1f;
                    blink = !blink;
                    if (laserBeamVisual != null && laserBeamVisual != gameObject)
                    {
                        laserBeamVisual.SetActive(blink);
                    }
                    yield return waitBlink;
                }
            }
        }

        private void SetBeamState(bool active)
        {
            isBeamActive = active;
            if (laserBeamVisual != null && laserBeamVisual != gameObject)
            {
                laserBeamVisual.SetActive(active);
            }

            if (laserBeamCollider != null) laserBeamCollider.enabled = active;
            // Desactivar també el collider arrel si és distint del fill per evitar bloquejar trets amb la porta apagada
            if (rootCollider != null && rootCollider != laserBeamCollider)
            {
                rootCollider.enabled = active;
            }

            if (beamAudioSource != null && beamActiveLoopSFX != null)
            {
                if (active)
                {
                    if (beamAudioSource.clip != beamActiveLoopSFX) beamAudioSource.clip = beamActiveLoopSFX;
                    beamAudioSource.loop = true;
                    beamAudioSource.Play();
                }
                else
                {
                    beamAudioSource.Stop();
                }
            }
        }

        protected override void HandlePlayerContact(GameObject target)
        {
            if (!isBeamActive) return;
            base.HandlePlayerContact(target);
        }
    }
}
