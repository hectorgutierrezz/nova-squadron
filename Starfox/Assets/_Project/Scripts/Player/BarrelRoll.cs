using System.Collections;
using UnityEngine;

namespace Starfox.Player
{
    /// <summary>
    /// Gestiona la maniobra del Barrel Roll (doble gir ràpid sobre l'eix Z local)
    /// proporcionant una finestra d'invulnerabilitat temporal davant projectils.
    /// </summary>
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

        public bool IsRolling => isRolling;
        public bool IsInvulnerable => isRolling;

        private void Awake()
        {
            hierarchy = GetComponent<ArwingShipHierarchy>();
        }

        private void Update()
        {
            // Activació amb la tecla Espai
            if (Input.GetKeyDown(KeyCode.Space) && CanRoll())
            {
                // Determinar direcció del gir segons l'input horitzontal (A/D o Fletxes)
                float hInput = Input.GetAxisRaw("Horizontal");
                int rollDirection = hInput < 0 ? 1 : -1; // 1: Esquerra, -1: Dreta

                StartCoroutine(PerformRoll(rollDirection));
            }
        }

        public bool CanRoll()
        {
            return !isRolling && (Time.time >= lastRollTime + cooldown);
        }

        private IEnumerator PerformRoll(int direction)
        {
            isRolling = true;
            lastRollTime = Time.time;

            if (shieldSpiralVFX != null) shieldSpiralVFX.Play();
            if (audioSource != null && rollSound != null) audioSource.PlayOneShot(rollSound);

            Transform targetVisuals = hierarchy != null ? hierarchy.VisualsContainer : transform;
            Quaternion startRot = targetVisuals.localRotation;

            float elapsed = 0f;
            while (elapsed < rollDuration)
            {
                elapsed += Time.deltaTime;
                float progress = elapsed / rollDuration;

                // Rotació sobre l'eix Z
                float currentAngle = Mathf.Lerp(0f, totalDegrees * direction, progress);
                targetVisuals.localRotation = Quaternion.Euler(0f, 0f, currentAngle);

                yield return null;
            }

            // Retorn a la rotació inicial
            targetVisuals.localRotation = startRot;

            if (shieldSpiralVFX != null) shieldSpiralVFX.Stop();
            isRolling = false;
        }
    }
}
