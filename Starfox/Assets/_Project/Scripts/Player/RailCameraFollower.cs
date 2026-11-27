using UnityEngine;
using Starfox.Core;

namespace Starfox.Player
{
    /// <summary>
    /// Càmera en 3a persona que acompanya el raïl amb amortiment suau (damping)
    /// cap a la posició de la nau en els eixos X i Y.
    /// </summary>
    [DefaultExecutionOrder(10)]
    public class RailCameraFollower : MonoBehaviour
    {
        [Header("Objectius")]
        [SerializeField] private Transform railTransform;
        [SerializeField] private Transform shipTransform;

        [Header("Distància i Offset")]
        [SerializeField] private Vector3 offset = new Vector3(0f, 2.5f, -9f);

        [Header("Suavitzat i Límits (Damping)")]
        [SerializeField] private float smoothSpeedX = 5f;
        [SerializeField] private float smoothSpeedY = 5f;
        [Range(0f, 1f)]
        [Tooltip("Fracció del desplaçament lateral/vertical de la nau que segueix la càmera per mantenir el corredor enquadrat.")]
        [SerializeField] private float followRatio = 0.8f;

        private RailMover railMover;
        private CameraShake cameraShakeOnSelf;
        private Vector3 unshakenPosition;

        private void Awake()
        {
            if (railTransform == null)
            {
                railMover = FindAnyObjectByType<RailMover>();
                if (railMover != null) railTransform = railMover.transform;
            }
            else
            {
                railMover = railTransform.GetComponent<RailMover>();
            }

            if (shipTransform == null && railMover != null)
            {
                shipTransform = railMover.PlayerShip;
            }

            cameraShakeOnSelf = GetComponent<CameraShake>();
            unshakenPosition = transform.position;
        }

        private void OnEnable()
        {
            GameEvents.OnPlayerRespawned += HandlePlayerRespawned;
        }

        private void OnDisable()
        {
            GameEvents.OnPlayerRespawned -= HandlePlayerRespawned;
        }

        private void HandlePlayerRespawned(Vector3 respawnPosition)
        {
            SnapToTarget();
        }

        private void Start()
        {
            SnapToTarget();
        }

        public void SnapToTarget()
        {
            if (railTransform == null || shipTransform == null) return;

            unshakenPosition = ComputeTargetPosition();
            transform.position = unshakenPosition;
            transform.LookAt(shipTransform.position + Vector3.forward * 15f);
        }

        private void LateUpdate()
        {
            if (railTransform == null || shipTransform == null) return;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Paused) return;

            Vector3 desired = ComputeTargetPosition();
            float tx = 1f - Mathf.Exp(-smoothSpeedX * Time.deltaTime);
            float ty = 1f - Mathf.Exp(-smoothSpeedY * Time.deltaTime);

            float nextX = Mathf.Lerp(unshakenPosition.x, desired.x, tx);
            float nextY = Mathf.Lerp(unshakenPosition.y, desired.y, ty);

            unshakenPosition = new Vector3(nextX, nextY, desired.z);

            Vector3 shakeOffset = cameraShakeOnSelf != null ? cameraShakeOnSelf.CurrentShakeOffset : Vector3.zero;
            transform.position = unshakenPosition + shakeOffset;

            // Lleugera mirada cap a la part davantera de la nau
            Vector3 lookTarget = shipTransform.position + Vector3.forward * 15f;
            transform.LookAt(lookTarget);
        }

        private Vector3 ComputeTargetPosition()
        {
            float shipOffsetX = shipTransform.position.x - railTransform.position.x;
            float shipOffsetY = shipTransform.position.y - railTransform.position.y;

            float targetX = railTransform.position.x + shipOffsetX * followRatio + offset.x;
            float targetY = railTransform.position.y + shipOffsetY * followRatio + offset.y;

            if (railMover != null)
            {
                targetX = Mathf.Clamp(targetX, railTransform.position.x - railMover.LimitX, railTransform.position.x + railMover.LimitX);
                targetY = Mathf.Clamp(targetY, railTransform.position.y - railMover.LimitY, railTransform.position.y + railMover.LimitY);
            }

            float targetZ = railTransform.position.z + offset.z;
            return new Vector3(targetX, targetY, targetZ);
        }
    }
}
