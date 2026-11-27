using UnityEngine;
using Starfox.Core;

namespace Starfox.Player
{
    /// <summary>
    /// Controla el moviment de la nau a l'espai local X/Y restringit pel raïl,
    /// l'orientació visual (banking i pitch) i l'apuntat amb ratolí cap a un pla de mira 3D.
    /// </summary>
    [DefaultExecutionOrder(-10)]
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
        [Range(5f, 75f)]
        [Tooltip("Semi-angle màxim del con d'apuntat frontal en graus.")]
        [SerializeField] private float maxAimAngle = 25f;

        [Header("Game Feel: Recoil & Illusion of Life")]
        [Tooltip("Velocitat de recuperació del retrocés de tret.")]
        [SerializeField] private float recoilRecoverySpeed = 10f;
        [Tooltip("Angle màxim d'inclinació mecànica de les ales en maniobrar (Secondary Action).")]
        [SerializeField] private float maxWingFlexAngle = 10f;
        [SerializeField] private float wingFlexSpeed = 12f;

        private ArwingShipHierarchy hierarchy;
        private BarrelRoll barrelRoll;

        private Vector2 currentVelocity;
        private Vector2 velocitySmooth;
        private Vector3 currentAimPoint;
        private Quaternion smoothedVisualRotation = Quaternion.identity;
        private float currentRecoilOffset = 0f;
        private float currentWingFlex = 0f;
        private Vector3 visualsInitialLocalPos = Vector3.zero;
        private Quaternion leftWingInitialRot = Quaternion.identity;
        private Quaternion rightWingInitialRot = Quaternion.identity;

        public Vector3 CurrentAimPoint => currentAimPoint;
        public float AimPlaneDistance => aimPlaneDistance;

        private void Awake()
        {
            hierarchy = GetComponent<ArwingShipHierarchy>();
            barrelRoll = GetComponent<BarrelRoll>();
            if (railMover == null) railMover = GetComponentInParent<RailMover>();
            if (mainCamera == null) mainCamera = Camera.main;

            Vector3 forward = transform.parent != null ? transform.parent.forward : Vector3.forward;
            currentAimPoint = transform.position + forward * aimPlaneDistance;

            Transform visuals = hierarchy != null ? hierarchy.VisualsContainer : transform;
            smoothedVisualRotation = visuals.localRotation;
            if (visuals != transform)
            {
                visualsInitialLocalPos = visuals.localPosition;
            }
            if (hierarchy != null)
            {
                if (hierarchy.LeftWing != null) leftWingInitialRot = hierarchy.LeftWing.localRotation;
                if (hierarchy.RightWing != null) rightWingInitialRot = hierarchy.RightWing.localRotation;
            }
        }

        private void Update()
        {
            if (Time.timeScale <= 0f) return;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
            {
                currentVelocity = Vector2.zero;
                velocitySmooth = Vector2.zero;
                return;
            }

            HandleMovement();
            HandleAiming();
            HandleVisualRotation();
        }

        public void ResetShipState(Vector3 newLocalPosition)
        {
            currentVelocity = Vector2.zero;
            velocitySmooth = Vector2.zero;
            currentRecoilOffset = 0f;
            currentWingFlex = 0f;
            transform.localPosition = newLocalPosition;

            if (barrelRoll != null)
            {
                barrelRoll.CancelRoll();
            }

            Vector3 forward = transform.parent != null ? transform.parent.forward : Vector3.forward;
            currentAimPoint = transform.position + forward * aimPlaneDistance;
            smoothedVisualRotation = Quaternion.identity;

            Transform visuals = hierarchy != null ? hierarchy.VisualsContainer : transform;
            visuals.localRotation = Quaternion.identity;
            if (visuals != transform)
            {
                visuals.localPosition = visualsInitialLocalPos;
            }

            if (hierarchy != null)
            {
                if (hierarchy.LeftWing != null) hierarchy.LeftWing.localRotation = leftWingInitialRot;
                if (hierarchy.RightWing != null) hierarchy.RightWing.localRotation = rightWingInitialRot;
            }

            // Netejar esteles (TrailRenderer) per evitar línies estirades en teletransportar-se a un checkpoint
            TrailRenderer[] trails = GetComponentsInChildren<TrailRenderer>(true);
            for (int i = 0; i < trails.Length; i++)
            {
                trails[i].Clear();
            }
        }

        /// <summary>
        /// Aplica un retrocés visual físic (Recoil) sobre el contenidor visual de la nau.
        /// </summary>
        public void ApplyRecoil(float amount)
        {
            currentRecoilOffset = Mathf.Clamp(currentRecoilOffset + amount, 0f, 0.5f);
        }

        private void HandleMovement()
        {
            float inputX = Input.GetAxis("Horizontal"); // A/D o Fletxes
            float inputY = Input.GetAxis("Vertical");   // W/S o Fletxes

            // Suavitzat independent del framerate sobre la velocitat objectiu
            Vector2 targetVel = new Vector2(inputX * horizontalSpeed, inputY * verticalSpeed);
            currentVelocity.x = Mathf.SmoothDamp(currentVelocity.x, targetVel.x, ref velocitySmooth.x, smoothTime);
            currentVelocity.y = Mathf.SmoothDamp(currentVelocity.y, targetVel.y, ref velocitySmooth.y, smoothTime);

            Vector3 localPos = transform.localPosition;
            localPos.x += currentVelocity.x * Time.deltaTime;
            localPos.y += currentVelocity.y * Time.deltaTime;

            // Restringir als límits del raïl (si hi ha RailMover assignat)
            float limitX = railMover != null ? railMover.LimitX : 14f;
            float limitY = railMover != null ? railMover.LimitY : 8f;

            if (localPos.x <= -limitX && currentVelocity.x < 0f) currentVelocity.x = 0f;
            else if (localPos.x >= limitX && currentVelocity.x > 0f) currentVelocity.x = 0f;

            if (localPos.y <= -limitY && currentVelocity.y < 0f) currentVelocity.y = 0f;
            else if (localPos.y >= limitY && currentVelocity.y > 0f) currentVelocity.y = 0f;

            localPos.x = Mathf.Clamp(localPos.x, -limitX, limitX);
            localPos.y = Mathf.Clamp(localPos.y, -limitY, limitY);

            transform.localPosition = localPos;
        }

        private void HandleAiming()
        {
            Vector3 forward = transform.parent != null ? transform.parent.forward : Vector3.forward;
            Vector3 planeCenter = transform.position + forward * aimPlaneDistance;

            if (mainCamera == null) mainCamera = Camera.main;
            if (mainCamera == null)
            {
                currentAimPoint = planeCenter;
                return;
            }

            // Projectar la posició de la pantalla del ratolí cap al pla frontal perpendicular al raïl
            Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
            Plane aimPlane = new Plane(-forward, planeCenter);

            if (aimPlane.Raycast(ray, out float enter) && enter > 0f)
            {
                Vector3 rawPoint = ray.GetPoint(enter);
                Vector3 offset = rawPoint - planeCenter;

                // Limitar l'apuntat al con frontal (±maxAimAngle)
                float maxRadius = Mathf.Tan(maxAimAngle * Mathf.Deg2Rad) * aimPlaneDistance;
                if (offset.magnitude > maxRadius)
                {
                    offset = offset.normalized * maxRadius;
                }

                currentAimPoint = planeCenter + offset;
            }
            else
            {
                currentAimPoint = planeCenter;
            }
        }

        private void HandleVisualRotation()
        {
            float inputX = Input.GetAxis("Horizontal");
            float inputY = Input.GetAxis("Vertical");

            // Banking: rotació sobre Z local en moure's a esquerra/dreta
            float targetRoll = -inputX * maxBankAngle;

            // Orientació del morro (Yaw i Pitch) cap al punt de mira dins el con
            Vector3 aimDirection = (currentAimPoint - transform.position).normalized;
            Vector3 localAimDir = transform.parent != null ? transform.parent.InverseTransformDirection(aimDirection) : aimDirection;

            float aimYaw = Mathf.Atan2(localAimDir.x, Mathf.Max(0.01f, localAimDir.z)) * Mathf.Rad2Deg;
            float aimPitch = -Mathf.Atan2(localAimDir.y, Mathf.Max(0.01f, localAimDir.z)) * Mathf.Rad2Deg;

            float targetYaw = Mathf.Clamp(aimYaw * 0.7f, -maxAimAngle, maxAimAngle);
            float targetPitch = Mathf.Clamp((-inputY * maxPitchAngle) + (aimPitch * 0.5f), -(maxPitchAngle + maxAimAngle), maxPitchAngle + maxAimAngle);

            Quaternion targetRotation = Quaternion.Euler(targetPitch, targetYaw, targetRoll);
            float t = 1f - Mathf.Exp(-rotationSpeed * Time.deltaTime);
            smoothedVisualRotation = Quaternion.Slerp(smoothedVisualRotation, targetRotation, t);

            Transform visuals = hierarchy != null ? hierarchy.VisualsContainer : transform;

            // 1. Aplicació del Recoil físic suau (només si hi ha contenidor visual fill per no sobreescriure la nau)
            currentRecoilOffset = Mathf.MoveTowards(currentRecoilOffset, 0f, recoilRecoverySpeed * Time.deltaTime);
            if (visuals != transform)
            {
                visuals.localPosition = visualsInitialLocalPos + new Vector3(0f, 0f, -currentRecoilOffset);
            }

            // 2. Rotació base (Pitch / Yaw / Roll) i Barrel Roll
            if (barrelRoll != null && barrelRoll.IsRolling)
            {
                // Compondre el gir del Barrel Roll sobre la rotació base sense salts visuals
                visuals.localRotation = smoothedVisualRotation * Quaternion.Euler(0f, 0f, barrelRoll.CurrentRollOffset);
            }
            else
            {
                visuals.localRotation = smoothedVisualRotation;
            }

            // 3. Illusion of Life: Acció Secundària a les ales (Wing Flex / Flaps) independent dels FPS
            if (hierarchy != null)
            {
                float targetFlex = inputX * maxWingFlexAngle;
                float flexT = 1f - Mathf.Exp(-wingFlexSpeed * Time.deltaTime);
                currentWingFlex = Mathf.Lerp(currentWingFlex, targetFlex, flexT);

                if (hierarchy.LeftWing != null)
                {
                    hierarchy.LeftWing.localRotation = leftWingInitialRot * Quaternion.Euler(-currentWingFlex, 0f, 0f);
                }
                if (hierarchy.RightWing != null)
                {
                    hierarchy.RightWing.localRotation = rightWingInitialRot * Quaternion.Euler(currentWingFlex, 0f, 0f);
                }
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(currentAimPoint, 1.0f);
            Gizmos.DrawLine(transform.position, currentAimPoint);
        }
    }
}
