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

        private float shakeDurationRemaining = 0f;
        private float shakeTotalDuration = 0f;
        private float shakeMagnitude = 0f;
        private Vector3 currentShakeOffset = Vector3.zero;
        private Vector3 lastAppliedLocalOffset = Vector3.zero;
        private Component railFollowerOnSameObject;

        public Vector3 CurrentShakeOffset => currentShakeOffset;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            railFollowerOnSameObject = GetComponent("RailCameraFollower");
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

            ClearShakeTransformOffset();
            shakeDurationRemaining = 0f;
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

            // Mantenir el pic més intens si ja hi havia un tremolor actiu
            shakeTotalDuration = Mathf.Max(shakeDurationRemaining, duration);
            shakeDurationRemaining = shakeTotalDuration;
            shakeMagnitude = Mathf.Max(shakeMagnitude, magnitude);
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
            if (shakeDurationRemaining <= 0f)
            {
                currentShakeOffset = Vector3.zero;
                shakeMagnitude = 0f;
                return;
            }

            if (Time.timeScale <= 0f) return;

            float normalizedRemaining = shakeTotalDuration > 0f ? Mathf.Clamp01(shakeDurationRemaining / shakeTotalDuration) : 0f;
            float strength = normalizedRemaining * shakeMagnitude;
            float x = (Random.value * 2f - 1f) * strength;
            float y = (Random.value * 2f - 1f) * strength;
            currentShakeOffset = new Vector3(x, y, 0f);

            shakeDurationRemaining -= Time.deltaTime;
            if (shakeDurationRemaining <= 0f)
            {
                shakeDurationRemaining = 0f;
                shakeMagnitude = 0f;
            }
        }

        private void LateUpdate()
        {
            // Si RailCameraFollower és al mateix GameObject, ell ja suma CurrentShakeOffset sobre la posició neta.
            if (railFollowerOnSameObject != null) return;

            transform.localPosition -= lastAppliedLocalOffset;
            lastAppliedLocalOffset = currentShakeOffset;
            transform.localPosition += lastAppliedLocalOffset;
        }

        private void ClearShakeTransformOffset()
        {
            if (railFollowerOnSameObject == null && lastAppliedLocalOffset != Vector3.zero)
            {
                transform.localPosition -= lastAppliedLocalOffset;
                lastAppliedLocalOffset = Vector3.zero;
            }
        }
    }
}
