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

        protected override void Awake()
        {
            base.Awake();
            if (laserBeamCollider == null && laserBeamVisual != null)
            {
                laserBeamCollider = laserBeamVisual.GetComponent<Collider>();
            }
            if (laserBeamCollider == null)
            {
                laserBeamCollider = GetComponent<Collider>();
            }
        }

        private void OnEnable()
        {
            cycleCoroutine = StartCoroutine(LaserCycleRoutine());
        }

        private void OnDisable()
        {
            if (cycleCoroutine != null)
            {
                StopCoroutine(cycleCoroutine);
                cycleCoroutine = null;
            }
        }

        private IEnumerator LaserCycleRoutine()
        {
            while (true)
            {
                // 1. Estat Actiu: el làser danya en xocar
                SetBeamState(true);
                yield return new WaitForSeconds(activeDuration);

                // 2. Estat Inactiu: pas lliure
                SetBeamState(false);
                yield return new WaitForSeconds(Mathf.Max(0f, inactiveDuration - warningDuration));

                // 3. Telegrafia d'avís abans de reactivar (parpelleig / partícules)
                if (warningParticles != null) warningParticles.Play();
                if (beamAudioSource != null && warningSFX != null) beamAudioSource.PlayOneShot(warningSFX);

                float warnElapsed = 0f;
                bool blink = false;
                while (warnElapsed < warningDuration)
                {
                    warnElapsed += 0.1f;
                    blink = !blink;
                    if (laserBeamVisual != null) laserBeamVisual.SetActive(blink);
                    yield return new WaitForSeconds(0.1f);
                }
            }
        }

        private void SetBeamState(bool active)
        {
            isBeamActive = active;
            if (laserBeamVisual != null) laserBeamVisual.SetActive(active);
            if (laserBeamCollider != null) laserBeamCollider.enabled = active;

            if (beamAudioSource != null && beamActiveLoopSFX != null)
            {
                if (active && !beamAudioSource.isPlaying) beamAudioSource.Play();
                else if (!active && beamAudioSource.isPlaying) beamAudioSource.Stop();
            }
        }

        protected override void HandlePlayerContact(GameObject target)
        {
            if (!isBeamActive) return;
            base.HandlePlayerContact(target);
        }
    }
}
