using UnityEngine;
using Starfox.Player;

namespace Starfox.UI
{
    /// <summary>
    /// Gestiona els reticles d'apuntat: un reticle proper alineat amb la línia de tret de la nau
    /// i un reticle llunyà al punt 3D de convergència del ratolí per donar sensació de profunditat.
    /// </summary>
    [DefaultExecutionOrder(20)]
    public class CrosshairController : MonoBehaviour
    {
        [Header("Objectes visuals dels reticles (Canvas UI)")]
        [SerializeField] private RectTransform innerReticle;
        [SerializeField] private RectTransform outerReticle;

        [Header("Referències 3D")]
        [SerializeField] private Transform shipTransform;
        [SerializeField] private PlayerShipController shipController;
        [SerializeField] private Camera mainCamera;

        [Header("Configuració")]
        [SerializeField] private float aimDistance = 45f;
        [Range(0.1f, 0.9f)]
        [SerializeField] private float innerReticleDepthRatio = 0.4f;

        private Canvas parentCanvas;

        private void Awake()
        {
            if (mainCamera == null) mainCamera = Camera.main;
            parentCanvas = GetComponentInParent<Canvas>();

            if (shipController == null && shipTransform != null)
            {
                shipController = shipTransform.GetComponent<PlayerShipController>();
            }
            if (shipController == null)
            {
                shipController = FindAnyObjectByType<PlayerShipController>();
            }
            if (shipTransform == null && shipController != null)
            {
                shipTransform = shipController.transform;
            }
        }

        private void LateUpdate()
        {
            if (mainCamera == null) mainCamera = Camera.main;
            if (mainCamera == null) return;

            if (shipTransform != null)
            {
                Vector3 farWorldPoint = shipController != null
                    ? shipController.CurrentAimPoint
                    : shipTransform.position + Vector3.forward * aimDistance;

                Vector3 nearWorldPoint = Vector3.Lerp(shipTransform.position, farWorldPoint, innerReticleDepthRatio);

                PositionReticleFromWorld(outerReticle, farWorldPoint);
                PositionReticleFromWorld(innerReticle, nearWorldPoint);
            }
            else if (outerReticle != null)
            {
                SetReticleScreenPosition(outerReticle, Input.mousePosition);
            }
        }

        private void PositionReticleFromWorld(RectTransform reticle, Vector3 worldPoint)
        {
            if (reticle == null) return;

            Vector3 screenPoint = mainCamera.WorldToScreenPoint(worldPoint);
            if (screenPoint.z <= 0f) return;

            SetReticleScreenPosition(reticle, screenPoint);
        }

        private void SetReticleScreenPosition(RectTransform reticle, Vector2 screenPoint)
        {
            if (parentCanvas != null && parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
            {
                RectTransform parentRect = reticle.parent as RectTransform;
                Camera uiCamera = parentCanvas.worldCamera != null ? parentCanvas.worldCamera : mainCamera;
                if (parentRect != null && RectTransformUtility.ScreenPointToWorldPointInRectangle(parentRect, screenPoint, uiCamera, out Vector3 worldPos))
                {
                    reticle.position = worldPos;
                }
            }
            else
            {
                reticle.position = screenPoint;
            }
        }
    }
}
