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
        private float nextRollAllowedTime = 0f;
        private float rollElapsed = 0f;
        private int activeDirection = -1;
        private Quaternion standaloneStartRot = Quaternion.identity;
        private ArwingShipHierarchy hierarchy;
        private PlayerShipController shipController;

        public bool IsRolling => isRolling;
        public bool IsInvulnerable => isRolling;
        public float CurrentRollOffset { get; private set; }

        private void Awake()
        {
            hierarchy = GetComponent<ArwingShipHierarchy>();
            shipController = GetComponent<PlayerShipController>();
        }

        private void OnEnable()
        {
            GameEvents.OnGameStateChanged += HandleGameStateChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnGameStateChanged -= HandleGameStateChanged;
            CancelRoll();
        }

        private void HandleGameStateChanged(GameState state)
        {
            if (state != GameState.Playing && state != GameState.Paused)
            {
                CancelRoll();
            }
        }

        public void CancelRoll()
        {
            if (isRolling && shipController == null)
            {
                Transform targetVisuals = hierarchy != null ? hierarchy.VisualsContainer : transform;
                targetVisuals.localRotation = standaloneStartRot;
            }

            isRolling = false;
            rollElapsed = 0f;
            CurrentRollOffset = 0f;
            if (shieldSpiralVFX != null) shieldSpiralVFX.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private void Update()
        {
            if (Time.timeScale <= 0f) return;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing) return;

            // Si hi ha un Barrel Roll en curs, actualitzar-lo aquí abans de PlayerShipController (-10) sense lag de corrutina
            if (isRolling)
            {
                float safeDuration = Mathf.Max(0.05f, rollDuration);
                rollElapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(rollElapsed / safeDuration);
                float eased = progress * progress * (3f - 2f * progress);

                CurrentRollOffset = Mathf.Lerp(0f, totalDegrees * activeDirection, eased);

                if (shipController == null)
                {
                    Transform targetVisuals = hierarchy != null ? hierarchy.VisualsContainer : transform;
                    targetVisuals.localRotation = standaloneStartRot * Quaternion.Euler(0f, 0f, CurrentRollOffset);
                }

                if (progress >= 1f)
                {
                    FinishRoll();
                }
                return;
            }

            // Activació amb la tecla Espai
            if (Input.GetKeyDown(KeyCode.Space) && CanRoll())
            {
                float hInput = Input.GetAxisRaw("Horizontal");
                StartRoll(hInput < 0 ? 1 : -1); // 1: Esquerra, -1: Dreta
            }
        }

        public bool CanRoll()
        {
            return !isRolling && (Time.time >= nextRollAllowedTime);
        }

        private void StartRoll(int direction)
        {
            isRolling = true;
            rollElapsed = 0f;
            activeDirection = direction;
            CurrentRollOffset = 0f;

            Transform targetVisuals = hierarchy != null ? hierarchy.VisualsContainer : transform;
            standaloneStartRot = targetVisuals.localRotation;

            if (shieldSpiralVFX != null) shieldSpiralVFX.Play();
            if (audioSource != null && rollSound != null) audioSource.PlayOneShot(rollSound);
        }

        private void FinishRoll()
        {
            CurrentRollOffset = 0f;
            if (shipController == null)
            {
                Transform targetVisuals = hierarchy != null ? hierarchy.VisualsContainer : transform;
                targetVisuals.localRotation = standaloneStartRot;
            }
            if (shieldSpiralVFX != null) shieldSpiralVFX.Stop();
            isRolling = false;
            nextRollAllowedTime = Time.time + cooldown;
        }
    }
}
