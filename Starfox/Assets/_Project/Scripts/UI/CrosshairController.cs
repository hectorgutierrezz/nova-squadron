using UnityEngine;

namespace Starfox.UI
{
    /// <summary>
    /// Gestiona els reticles d'apuntat: un reticle proper seguint la nau
    /// i un reticle llunyà seguint el cursor del ratolí per donar sensació de profunditat 3D.
    /// </summary>
    public class CrosshairController : MonoBehaviour
    {
        [Header("Objectes visuals dels reticles (Canvas UI)")]
        [SerializeField] private RectTransform innerReticle;
        [SerializeField] private RectTransform outerReticle;

        [Header("Referències 3D")]
        [SerializeField] private Transform shipTransform;
        [SerializeField] private Camera mainCamera;

        [Header("Configuració")]
        [SerializeField] private float aimDistance = 45f;

        private void Awake()
        {
            if (mainCamera == null) mainCamera = Camera.main;
        }

        private void Update()
        {
            // Reticle exterior: segueix la posició del cursor del ratolí a la pantalla
            if (outerReticle != null)
            {
                outerReticle.position = Input.mousePosition;
            }

            // Reticle interior: es projecta des del front de la nau cap al món
            if (innerReticle != null && shipTransform != null && mainCamera != null)
            {
                Vector3 worldNearPoint = shipTransform.position + Vector3.forward * (aimDistance * 0.4f);
                Vector3 screenNearPoint = mainCamera.WorldToScreenPoint(worldNearPoint);

                // Comprovar que estigui davant de la càmera
                if (screenNearPoint.z > 0)
                {
                    innerReticle.position = screenNearPoint;
                }
            }
        }
    }
}
