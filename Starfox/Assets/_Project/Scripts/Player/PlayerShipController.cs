using UnityEngine;

namespace Starfox.Player
{
    /// <summary>
    /// Controla el moviment de la nau a l'espai local X/Y restringit pel raïl,
    /// l'orientació visual (banking i pitch) i l'apuntat amb ratolí cap a un pla de mira 3D.
    /// </summary>
    [RequireComponent(typeof(ArwingShipHierarchy))]
    public class PlayerShipController : MonoBehaviour
    {
        [Header("Referències")]
        [SerializeField] private RailMover railMover;
        [SerializeField] private Camera mainCamera;

        [Header("Velocitat i Mobilitat")]
        [SerializeField] private float horizontalSpeed = 18f;
        [SerializeField] private float verticalSpeed = 14f;
        [SerializeField] private float smoothTime = 0.08f;

        [Header("Rotació Visual (Banking & Pitch)")]
        [Tooltip("Inclinació de les ales en girar horitzontalment.")]
        [SerializeField] private float maxBankAngle = 45f;
        [Tooltip("Inclinació del morro en pujar o baixar.")]
        [SerializeField] private float maxPitchAngle = 25f;
        [SerializeField] private float rotationSpeed = 8f;

        [Header("Apuntat amb Ratolí")]
        [Tooltip("Distància per davant de la nau on es projecta el punt de mira.")]
        [SerializeField] private float aimPlaneDistance = 45f;
        [SerializeField] private float maxAimAngle = 20f;

        private ArwingShipHierarchy hierarchy;
        private BarrelRoll barrelRoll;

        private Vector2 currentVelocity;
        private Vector3 localPosition;
        private Vector3 currentAimPoint;

        public Vector3 CurrentAimPoint => currentAimPoint;

        private void Awake()
        {
            hierarchy = GetComponent<ArwingShipHierarchy>();
            barrelRoll = GetComponent<BarrelRoll>();
            if (mainCamera == null) mainCamera = Camera.main;

            localPosition = transform.localPosition;
        }

        private void Update()
        {
            HandleMovement();
            HandleAiming();
            HandleVisualRotation();
        }

        private void HandleMovement()
        {
            float inputX = Input.GetAxis("Horizontal"); // A/D o Fletxes
            float inputY = Input.GetAxis("Vertical");   // W/S o Fletxes

            // Càlcul de la nova posició en espai local respecte al raïl
            float targetX = localPosition.x + inputX * horizontalSpeed * Time.deltaTime;
            float targetY = localPosition.y + inputY * verticalSpeed * Time.deltaTime;

            // Restringir als límits del raïl (si hi ha RailMover assignat)
            float limitX = railMover != null ? railMover.LimitX : 14f;
            float limitY = railMover != null ? railMover.LimitY : 8f;

            targetX = Mathf.Clamp(targetX, -limitX, limitX);
            targetY = Mathf.Clamp(targetY, -limitY, limitY);

            // Desplaçament suau
            localPosition.x = Mathf.SmoothDamp(localPosition.x, targetX, ref currentVelocity.x, smoothTime);
            localPosition.y = Mathf.SmoothDamp(localPosition.y, targetY, ref currentVelocity.y, smoothTime);

            transform.localPosition = localPosition;
        }

        private void HandleAiming()
        {
            if (mainCamera == null) return;

            // Projectar la posició de la pantalla del ratolí cap a un pla 3D davant de la nau
            Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
            Plane aimPlane = new Plane(-mainCamera.transform.forward, transform.position + Vector3.forward * aimPlaneDistance);

            if (aimPlane.Raycast(ray, out float enter))
            {
                currentAimPoint = ray.GetPoint(enter);
            }
            else
            {
                currentAimPoint = transform.position + Vector3.forward * aimPlaneDistance;
            }
        }

        private void HandleVisualRotation()
        {
            // Si estem fent un Barrel Roll, el rotador del BarrelRoll té el control de la malla
            if (barrelRoll != null && barrelRoll.IsRolling) return;

            float inputX = Input.GetAxis("Horizontal");
            float inputY = Input.GetAxis("Vertical");

            // Banking: rotació sobre Z local en moure's a esquerra/dreta
            float targetRoll = -inputX * maxBankAngle;

            // Pitch: rotació sobre X local en pujar/baixar
            float targetPitch = -inputY * maxPitchAngle;

            // Lleuger Yaw cap al punt de mira
            Vector3 aimDirection = (currentAimPoint - transform.position).normalized;
            Vector3 localAimDir = transform.parent != null ? transform.parent.InverseTransformDirection(aimDirection) : aimDirection;
            float targetYaw = Mathf.Clamp(localAimDir.x * 20f, -maxAimAngle, maxAimAngle);

            Quaternion targetRotation = Quaternion.Euler(targetPitch, targetYaw, targetRoll);

            Transform visuals = hierarchy != null ? hierarchy.VisualsContainer : transform;
            visuals.localRotation = Quaternion.Slerp(visuals.localRotation, targetRotation, rotationSpeed * Time.deltaTime);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(currentAimPoint, 1.0f);
            Gizmos.DrawLine(transform.position, currentAimPoint);
        }
    }
}
