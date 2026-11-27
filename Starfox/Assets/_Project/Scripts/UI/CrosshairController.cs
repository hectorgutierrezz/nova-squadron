using UnityEngine;
using Starfox.Core;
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

        private PlayerHealthShield playerHealth;

        private void Awake()
        {
            if (mainCamera == null) mainCamera = Camera.main;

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
            if (shipTransform != null)
            {
                playerHealth = shipTransform.GetComponent<PlayerHealthShield>();
            }
        }

        private void LateUpdate()
        {
            bool shouldShow = Time.timeScale > 0f &&
                              (GameManager.Instance == null || GameManager.Instance.CurrentState == GameState.Playing) &&
                              (playerHealth == null || !playerHealth.IsDead);

            if (!shouldShow)
            {
                SetReticlesActive(false);
                return;
            }

            if (mainCamera == null) mainCamera = Camera.main;
            if (mainCamera == null) return;

            if (shipTransform != null)
            {
                Vector3 farWorldPoint = shipController != null
                    ? shipController.CurrentAimPoint
                    : shipTransform.position + shipTransform.forward * aimDistance;

                Vector3 nearWorldPoint = Vector3.Lerp(shipTransform.position, farWorldPoint, innerReticleDepthRatio);

                PositionReticleFromWorld(outerReticle, farWorldPoint);
                PositionReticleFromWorld(innerReticle, nearWorldPoint);
            }
            else
            {
                if (outerReticle != null)
                {
                    if (!outerReticle.gameObject.activeSelf) outerReticle.gameObject.SetActive(true);
                    SetReticleScreenPosition(outerReticle, Input.mousePosition);
                }
                if (innerReticle != null && innerReticle.gameObject.activeSelf)
                {
                    innerReticle.gameObject.SetActive(false);
                }
            }
        }

        private void SetReticlesActive(bool active)
        {
            if (innerReticle != null && innerReticle.gameObject.activeSelf != active)
                innerReticle.gameObject.SetActive(active);
            if (outerReticle != null && outerReticle.gameObject.activeSelf != active)
                outerReticle.gameObject.SetActive(active);
        }

        private void PositionReticleFromWorld(RectTransform reticle, Vector3 worldPoint)
        {
            if (reticle == null) return;

            Vector3 screenPoint = mainCamera.WorldToScreenPoint(worldPoint);
            if (screenPoint.z <= 0f)
            {
                if (reticle.gameObject.activeSelf) reticle.gameObject.SetActive(false);
                return;
            }

            if (!reticle.gameObject.activeSelf) reticle.gameObject.SetActive(true);
            SetReticleScreenPosition(reticle, screenPoint);
        }

        private void SetReticleScreenPosition(RectTransform reticle, Vector2 screenPoint)
        {
            Canvas canvas = reticle.GetComponentInParent<Canvas>();
            Canvas rootCanvas = canvas != null ? canvas.rootCanvas : null;

            if (rootCanvas != null && rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
            {
                RectTransform parentRect = reticle.parent as RectTransform;
                Camera uiCamera = rootCanvas.worldCamera != null ? rootCanvas.worldCamera : mainCamera;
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
