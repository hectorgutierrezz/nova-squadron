using System.Collections;
using UnityEngine;
using Starfox.Core;

namespace Starfox.Player
{
    /// <summary>
    /// Gestiona la maniobra del Barrel Roll (doble gir ràpid sobre l'eix Z local)
    /// proporcionant una finestra d'invulnerabilitat temporal davant projectils.
    /// </summary>
    [DefaultExecutionOrder(-15)]
    public class BarrelRoll : MonoBehaviour
    {
        [Header("Configuració")]
        [Tooltip("Durada de la maniobra en segons.")]
        [SerializeField] private float rollDuration = 0.45f;
        [Tooltip("Temps d'espera mínim entre maniobres.")]
        [SerializeField] private float cooldown = 1.0f;
        [Tooltip("Angle total de gir (normalment 360 o 720 graus).")]
        [SerializeField] private float totalDegrees = 720f;

        [Header("Efectes")]
        [SerializeField] private ParticleSystem shieldSpiralVFX;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip rollSound;

        private bool isRolling = false;
        private float lastRollTime = -999f;
        private ArwingShipHierarchy hierarchy;
        private PlayerShipController shipController;
        private Coroutine rollCoroutine;

        public bool IsRolling => isRolling;
        public bool IsInvulnerable => isRolling;
        public float CurrentRollOffset { get; private set; }

        private void Awake()
        {
            hierarchy = GetComponent<ArwingShipHierarchy>();
            shipController = GetComponent<PlayerShipController>();
        }

        private void OnDisable()
        {
            if (rollCoroutine != null)
            {
                StopCoroutine(rollCoroutine);
                rollCoroutine = null;
            }
            isRolling = false;
            CurrentRollOffset = 0f;
            if (shieldSpiralVFX != null) shieldSpiralVFX.Stop();
        }

        private void Update()
        {
            if (Time.timeScale <= 0f) return;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing) return;

            // Activació amb la tecla Espai
            if (Input.GetKeyDown(KeyCode.Space) && CanRoll())
            {
                // Determinar direcció del gir segons l'input horitzontal (A/D o Fletxes)
                float hInput = Input.GetAxisRaw("Horizontal");
                int rollDirection = hInput < 0 ? 1 : -1; // 1: Esquerra, -1: Dreta

                rollCoroutine = StartCoroutine(PerformRoll(rollDirection));
            }
        }

        public bool CanRoll()
        {
            return !isRolling && (Time.time >= lastRollTime + cooldown);
        }

        private IEnumerator PerformRoll(int direction)
        {
            isRolling = true;
            CurrentRollOffset = 0f;
            lastRollTime = Time.time;

            if (shieldSpiralVFX != null) shieldSpiralVFX.Play();
            if (audioSource != null && rollSound != null) audioSource.PlayOneShot(rollSound);

            Transform targetVisuals = hierarchy != null ? hierarchy.VisualsContainer : transform;
            Quaternion standaloneStartRot = targetVisuals.localRotation;

            float elapsed = 0f;
            float safeDuration = Mathf.Max(0.05f, rollDuration);

            while (elapsed < safeDuration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / safeDuration);
                float eased = progress * progress * (3f - 2f * progress);

                CurrentRollOffset = Mathf.Lerp(0f, totalDegrees * direction, eased);

                // Si hi ha PlayerShipController, ell compon CurrentRollOffset sobre el banking/apuntat en directe
                if (shipController == null)
                {
                    targetVisuals.localRotation = standaloneStartRot * Quaternion.Euler(0f, 0f, CurrentRollOffset);
                }

                yield return null;
            }

            CurrentRollOffset = 0f;
            if (shipController == null)
            {
                targetVisuals.localRotation = standaloneStartRot;
            }

            if (shieldSpiralVFX != null) shieldSpiralVFX.Stop();
            isRolling = false;
            rollCoroutine = null;
        }
    }
}
