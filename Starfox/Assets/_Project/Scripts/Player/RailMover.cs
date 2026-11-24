using UnityEngine;
using Starfox.Core;

namespace Starfox.Player
{
    /// <summary>
    /// Gestiona l'avanç constant al llarg de l'eix Z (raïl recte de Starfox)
    /// i defineix els límits rectangulars X/Y per a la nau del jugador.
    /// </summary>
    [DefaultExecutionOrder(-20)]
    public class RailMover : MonoBehaviour
    {
        [Header("Velocitat d'avanç en el raïl (+Z)")]
        [SerializeField] private float forwardSpeed = 25f;
        [SerializeField] private bool isPaused = false;

        [Header("Límits del corredor (espai local X i Y)")]
        [Tooltip("Amplada màxima cap als costats (+/- X).")]
        [SerializeField] private float limitX = 14f;
        [Tooltip("Alçada màxima amunt/avall (+/- Y).")]
        [SerializeField] private float limitY = 8f;

        [Header("Seguiment de la nau")]
        [SerializeField] private Transform playerShip;

        public float ForwardSpeed => forwardSpeed;
        public float LimitX => limitX;
        public float LimitY => limitY;
        public bool IsPaused => isPaused;
        public Transform PlayerShip => playerShip;

        private void Awake()
        {
            if (playerShip == null)
            {
                var controller = GetComponentInChildren<PlayerShipController>();
                if (controller != null) playerShip = controller.transform;
            }
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
            {
                return;
            }

            if (!isPaused)
            {
                // Avanç continu en Z (espai món)
                transform.position += Vector3.forward * (forwardSpeed * Time.deltaTime);
            }
        }

        public void SetSpeed(float newSpeed)
        {
            forwardSpeed = newSpeed;
        }

        public void SetPause(bool pause)
        {
            isPaused = pause;
        }

        /// <summary>
        /// Reposiciona el raïl a una posició Z determinada (utilitzat per Checkpoints o Hotkeys 0-3).
        /// </summary>
        public void TeleportToZ(float targetZ)
        {
            Vector3 pos = transform.position;
            pos.z = targetZ;
            transform.position = pos;
        }

        private void OnDrawGizmos()
        {
            // Dibuix dels límits del túnel en groc a l'Editor
            Gizmos.color = Color.yellow;
            Vector3 center = transform.position;
            Gizmos.DrawWireCube(center, new Vector3(limitX * 2f, limitY * 2f, 1f));

            // Projecció de la direcció d'avanç
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(center, center + Vector3.forward * 20f);
        }
    }
}
