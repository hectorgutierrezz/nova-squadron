using System.Collections;
using UnityEngine;

namespace Starfox.Core
{
    /// <summary>
    /// Utilitat global de Game Feel i "Juice" (Bloc 7 FIB VJ).
    /// Proporciona micro-congelació de temps (Hit-Stop) per transmetre contundència en impactes crítics,
    /// xocs contra estructures sòlides i detonacions de bombes intel·ligents,
    /// sense trencar el temps del menú de pausa ni les animacions de la interfície.
    /// </summary>
    public class GameFeelHelper : MonoBehaviour
    {
        public static GameFeelHelper Instance { get; private set; }

        private Coroutine hitStopCoroutine;
        private bool isHitStopActive = false;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnEnable()
        {
            GameEvents.OnGameStateChanged += HandleGameStateChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnGameStateChanged -= HandleGameStateChanged;
        }

        private void HandleGameStateChanged(GameState state)
        {
            if (state != GameState.Playing && hitStopCoroutine != null)
            {
                StopCoroutine(hitStopCoroutine);
                hitStopCoroutine = null;
                isHitStopActive = false;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                if (isHitStopActive)
                {
                    Time.timeScale = 1f;
                }
                Instance = null;
            }
        }

        /// <summary>
        /// Aplica una micro-pausa en el temps (Hit-Stop) d'uns pocs mil·lisegons
        /// per donar pes físic dramàtic a una acció contundent.
        /// </summary>
        /// <param name="duration">Durada del congelament en segons reals (Time.unscaledDeltaTime).</param>
        /// <param name="slowdownFactor">Escala de temps durant el hit-stop (0f per congelació completa, 0.05f per càmera ultra lenta).</param>
        public static void TriggerHitStop(float duration = 0.04f, float slowdownFactor = 0f)
        {
            if (Instance != null)
            {
                Instance.DoHitStop(duration, slowdownFactor);
            }
        }

        public void DoHitStop(float duration, float slowdownFactor)
        {
            if (duration <= 0f) return;

            // No aplicar hit-stop si el joc ja està en pausa o en estat de menú
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
            {
                return;
            }

            if (hitStopCoroutine != null)
            {
                StopCoroutine(hitStopCoroutine);
            }

            hitStopCoroutine = StartCoroutine(HitStopRoutine(duration, slowdownFactor));
        }

        private IEnumerator HitStopRoutine(float duration, float slowdownFactor)
        {
            isHitStopActive = true;
            Time.timeScale = Mathf.Clamp01(slowdownFactor);

            float timer = 0f;
            while (timer < duration)
            {
                timer += Time.unscaledDeltaTime;
                yield return null;
            }

            // Restablir escala normal de temps només si el joc continua en estat Playing
            if (GameManager.Instance == null || GameManager.Instance.CurrentState == GameState.Playing)
            {
                Time.timeScale = 1f;
            }

            isHitStopActive = false;
            hitStopCoroutine = null;
        }
    }
}
