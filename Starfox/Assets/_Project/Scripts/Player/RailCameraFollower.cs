using UnityEngine;

namespace Starfox.Player
{
    /// <summary>
    /// Càmera en 3a persona que acompanya el raïl amb amortiment suau (damping)
    /// cap a la posició de la nau en els eixos X i Y.
    /// </summary>
    public class RailCameraFollower : MonoBehaviour
    {
        [Header("Objectius")]
        [SerializeField] private Transform railTransform;
        [SerializeField] private Transform shipTransform;

        [Header("Distància i Offset")]
        [SerializeField] private Vector3 offset = new Vector3(0f, 2.5f, -9f);

        [Header("Suavitzat (Damping)")]
        [SerializeField] private float smoothSpeedX = 5f;
        [SerializeField] private float smoothSpeedY = 5f;

        private void LateUpdate()
        {
            if (railTransform == null || shipTransform == null) return;

            // La posició Z va estrictament vinculada al raïl
            float targetZ = railTransform.position.z + offset.z;

            // Les posicions X i Y segueixen la nau amb lerp suau
            float currentX = transform.position.x;
            float currentY = transform.position.y;

            float targetX = Mathf.Lerp(currentX, shipTransform.position.x + offset.x, smoothSpeedX * Time.deltaTime);
            float targetY = Mathf.Lerp(currentY, shipTransform.position.y + offset.y, smoothSpeedY * Time.deltaTime);

            transform.position = new Vector3(targetX, targetY, targetZ);

            // Lleugera mirada cap a la part davantera de la nau
            Vector3 lookTarget = shipTransform.position + Vector3.forward * 15f;
            transform.LookAt(lookTarget);
        }
    }
}
