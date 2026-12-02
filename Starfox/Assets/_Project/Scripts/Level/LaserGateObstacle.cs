using System.Collections;
using UnityEngine;

namespace Starfox.Level
{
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
                beamAudioSource.volume = 0.3f; // el brunzit en bucle no ha de tapar la resta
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
                // Actiu: el làser fa mal
                SetBeamState(true);
                yield return waitActive;

                // Inactiu: es pot passar
                SetBeamState(false);
                yield return waitInactive;

                // Avís abans de tornar-se a encendre: parpelleig i partícules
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
            // També es desactiva el collider de l'arrel, si n'hi ha un altre, perquè la porta apagada no aturi els trets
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
