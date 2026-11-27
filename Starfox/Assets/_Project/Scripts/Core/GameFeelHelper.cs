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
        private float activeEffectRemaining = 0f;
        private float defaultFixedDeltaTime = 0.02f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticInstance() => Instance = null;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            defaultFixedDeltaTime = Time.fixedDeltaTime;
            DontDestroyOnLoad(gameObject);
        }

        private void OnEnable()
        {
            if (Instance != this) return;
            GameEvents.OnGameStateChanged += HandleGameStateChanged;
        }

        private void OnDisable()
        {
            if (Instance != this) return;
            GameEvents.OnGameStateChanged -= HandleGameStateChanged;
            RestoreTimeScaleIfPlaying();
        }

        private void HandleGameStateChanged(GameState state)
        {
            if (state != GameState.Playing)
            {
                CancelTimeScaleEffect();
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                RestoreTimeScaleIfPlaying();
                Instance = null;
            }
        }

        public void CancelTimeScaleEffect()
        {
            if (hitStopCoroutine != null)
            {
                StopCoroutine(hitStopCoroutine);
                hitStopCoroutine = null;
            }
            isHitStopActive = false;
            activeEffectRemaining = 0f;
            Time.fixedDeltaTime = defaultFixedDeltaTime;
        }

        private void RestoreTimeScaleIfPlaying()
        {
            bool wasActive = isHitStopActive;
            CancelTimeScaleEffect();
            if (wasActive && (GameManager.Instance == null || GameManager.Instance.CurrentState == GameState.Playing))
            {
                Time.timeScale = 1f;
            }
        }

        /// <summary>
        /// Aplica una micro-pausa en el temps (Hit-Stop) o càmera lenta controlada.
        /// </summary>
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

            // No deixar que un micro hit-stop curt trepitgi una càmera lenta dramàtica més llarga (p. ex. mort del Boss)
            if (isHitStopActive && activeEffectRemaining > duration * 1.5f)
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
            activeEffectRemaining = duration;

            float clampedScale = Mathf.Clamp01(slowdownFactor);
            Time.timeScale = clampedScale;
            Time.fixedDeltaTime = clampedScale > 0.001f ? defaultFixedDeltaTime * clampedScale : defaultFixedDeltaTime;

            float timer = 0f;
            while (timer < duration)
            {
                if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
                {
                    isHitStopActive = false;
                    activeEffectRemaining = 0f;
                    hitStopCoroutine = null;
                    Time.fixedDeltaTime = defaultFixedDeltaTime;
                    yield break;
                }

                timer += Time.unscaledDeltaTime;
                activeEffectRemaining = Mathf.Max(0f, duration - timer);
                yield return null;
            }

            // Restablir escala normal de temps només si el joc continua en estat Playing
            if (GameManager.Instance == null || GameManager.Instance.CurrentState == GameState.Playing)
            {
                Time.timeScale = 1f;
            }

            Time.fixedDeltaTime = defaultFixedDeltaTime;
            isHitStopActive = false;
            activeEffectRemaining = 0f;
            hitStopCoroutine = null;
        }
    }
}
