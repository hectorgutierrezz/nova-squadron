using System.Collections;
using UnityEngine;

namespace Starfox.Core
{
    /// <summary>
    /// Gestiona el tremolor suau de càmera (Camera Shake) quan la nau rep dany,
    /// xoca o detona bombes i explosions grans.
    /// </summary>
    [DefaultExecutionOrder(15)]
    public class CameraShake : MonoBehaviour
    {
        public static CameraShake Instance { get; private set; }

        [Header("Configuració")]
        [SerializeField] private float defaultDamageDuration = 0.3f;
        [SerializeField] private float defaultDamageMagnitude = 0.35f;

        private Vector3 originalLocalPos;
        private Coroutine shakeCoroutine;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            originalLocalPos = transform.localPosition;
        }

        private void OnEnable()
        {
            GameEvents.OnPlayerDamaged += HandlePlayerDamaged;
            GameEvents.OnPlayerDied += HandlePlayerDied;
        }

        private void OnDisable()
        {
            GameEvents.OnPlayerDamaged -= HandlePlayerDamaged;
            GameEvents.OnPlayerDied -= HandlePlayerDied;

            if (shakeCoroutine != null)
            {
                StopCoroutine(shakeCoroutine);
                shakeCoroutine = null;
            }
            transform.localPosition = originalLocalPos;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public static void TriggerShake(float duration = 0.3f, float magnitude = 0.35f)
        {
            if (Instance != null)
            {
                Instance.Shake(duration, magnitude);
            }
        }

        public void Shake(float duration, float magnitude)
        {
            if (shakeCoroutine != null)
            {
                StopCoroutine(shakeCoroutine);
            }
            shakeCoroutine = StartCoroutine(ShakeRoutine(duration, magnitude));
        }

        private void HandlePlayerDamaged()
        {
            Shake(defaultDamageDuration, defaultDamageMagnitude);
        }

        private void HandlePlayerDied()
        {
            Shake(0.8f, 0.8f);
        }

        private IEnumerator ShakeRoutine(float duration, float magnitude)
        {
            float elapsed = 0f;

            while (elapsed < duration)
            {
                float strength = (1f - (elapsed / duration)) * magnitude;
                float x = (Random.value * 2f - 1f) * strength;
                float y = (Random.value * 2f - 1f) * strength;

                transform.localPosition = originalLocalPos + new Vector3(x, y, 0f);

                elapsed += Time.deltaTime;
                yield return null;
            }

            transform.localPosition = originalLocalPos;
            shakeCoroutine = null;
        }
    }
}
