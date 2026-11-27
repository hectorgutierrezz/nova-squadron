using UnityEngine;

namespace Starfox.Core
{
    /// <summary>
    /// Gestiona el tremolor suau de càmera (Camera Shake) quan la nau rep dany,
    /// xoca o detona bombes i explosions grans.
    /// Compatible tant si comparteix GameObject amb RailCameraFollower com si va en una càmera filla/independent.
    /// </summary>
    [DefaultExecutionOrder(15)]
    public class CameraShake : MonoBehaviour
    {
        public static CameraShake Instance { get; private set; }

        [Header("Configuració")]
        [SerializeField] private float defaultDamageDuration = 0.3f;
        [SerializeField] private float defaultDamageMagnitude = 0.35f;
        [SerializeField] private float noiseFrequency = 28f;

        private float shakeDurationRemaining = 0f;
        private float shakeTotalDuration = 0f;
        private float shakeMagnitude = 0f;
        private float noiseTime = 0f;
        private Vector3 currentShakeOffset = Vector3.zero;
        private Vector3 lastAppliedLocalOffset = Vector3.zero;
        private Behaviour railFollowerOnSameObject;

        public Vector3 CurrentShakeOffset => currentShakeOffset;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticInstance() => Instance = null;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            railFollowerOnSameObject = GetComponent("RailCameraFollower") as Behaviour;
        }

        private void OnEnable()
        {
            if (Instance != this) return;
            GameEvents.OnPlayerDamaged += HandlePlayerDamaged;
            GameEvents.OnPlayerDied += HandlePlayerDied;
        }

        private void OnDisable()
        {
            if (Instance != this) return;
            GameEvents.OnPlayerDamaged -= HandlePlayerDamaged;
            GameEvents.OnPlayerDied -= HandlePlayerDied;

            ClearShakeTransformOffset();
            shakeDurationRemaining = 0f;
            shakeTotalDuration = 0f;
            shakeMagnitude = 0f;
            currentShakeOffset = Vector3.zero;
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
            if (duration <= 0f || magnitude <= 0f) return;

            // Comparar contra la intensitat efectiva actual (evita reiniciar un shake gegant ja gairebé acabat al 100%)
            float currentEffective = (shakeTotalDuration > 0f && shakeDurationRemaining > 0f)
                ? (shakeDurationRemaining / shakeTotalDuration) * shakeMagnitude
                : 0f;

            shakeMagnitude = Mathf.Max(currentEffective, magnitude);
            shakeTotalDuration = Mathf.Max(shakeDurationRemaining, duration);
            shakeDurationRemaining = shakeTotalDuration;
        }

        private void HandlePlayerDamaged()
        {
            Shake(defaultDamageDuration, defaultDamageMagnitude);
        }

        private void HandlePlayerDied()
        {
            Shake(0.8f, 0.8f);
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Paused)
            {
                currentShakeOffset = Vector3.zero;
                return;
            }

            if (shakeDurationRemaining <= 0f)
            {
                currentShakeOffset = Vector3.zero;
                shakeMagnitude = 0f;
                shakeTotalDuration = 0f;
                return;
            }

            // Utilitzem unscaledDeltaTime + PerlinNoise perquè el tremolor sigui independent dels FPS i visible durant Hit-Stop
            float dt = Time.unscaledDeltaTime;
            noiseTime += dt * noiseFrequency;

            float normalizedRemaining = shakeTotalDuration > 0f ? Mathf.Clamp01(shakeDurationRemaining / shakeTotalDuration) : 0f;
            float strength = normalizedRemaining * shakeMagnitude;
            float x = (Mathf.PerlinNoise(noiseTime, 0.37f) * 2f - 1f) * strength;
            float y = (Mathf.PerlinNoise(0.73f, noiseTime) * 2f - 1f) * strength;
            currentShakeOffset = new Vector3(x, y, 0f);

            shakeDurationRemaining -= dt;
            if (shakeDurationRemaining <= 0f)
            {
                shakeDurationRemaining = 0f;
                shakeTotalDuration = 0f;
                shakeMagnitude = 0f;
                currentShakeOffset = Vector3.zero;
            }
        }

        private void LateUpdate()
        {
            // Si RailCameraFollower és al mateix GameObject i està actiu, ell ja suma CurrentShakeOffset.
            if (railFollowerOnSameObject != null && railFollowerOnSameObject.enabled) return;

            transform.localPosition -= lastAppliedLocalOffset;
            lastAppliedLocalOffset = currentShakeOffset;
            transform.localPosition += lastAppliedLocalOffset;
        }

        private void ClearShakeTransformOffset()
        {
            if ((railFollowerOnSameObject == null || !railFollowerOnSameObject.enabled) && lastAppliedLocalOffset != Vector3.zero)
            {
                transform.localPosition -= lastAppliedLocalOffset;
                lastAppliedLocalOffset = Vector3.zero;
            }
        }
    }
}
