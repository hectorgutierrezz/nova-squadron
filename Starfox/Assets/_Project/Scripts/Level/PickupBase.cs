using System.Collections;
using UnityEngine;
using Starfox.Core;
using Starfox.Player;

namespace Starfox.Level
{
    /// <summary>
    /// Classe base per a tots els objectes recol·libles (Pickups).
    /// Assegura rotació constant, brillantor i absorció animada no instantània (requisit PDF).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public abstract class PickupBase : MonoBehaviour
    {
        [Header("Animació de Flotació")]
        [SerializeField] private float rotationSpeed = 90f;
        [SerializeField] private float bobAmplitude = 0.3f;
        [SerializeField] private float bobFrequency = 2f;

        [Header("Feedback de Recollida (Prohibida desaparició sobtada)")]
        [SerializeField] private ParticleSystem collectVFX;
        [SerializeField] private AudioClip collectSFX;
        [SerializeField] private float absorptionDuration = 0.25f;

        private Collider triggerCollider;
        private RailMover cachedRail;
        private bool isCollected = false;
        private Vector3 startPos;
        private Vector3 initialPosition;
        private Quaternion initialRotation;
        private Vector3 initialScale = Vector3.one;
        private bool hasCachedInitialTransform = false;
        private float seed;

        private const float DespawnDistanceBehindRail = 35f;

        /// <summary>
        /// Cert si aquest objecte ha estat dropejat dinàmicament per un enemic (per netejar-lo en fer respawn).
        /// </summary>
        public bool IsRuntimeDrop { get; set; }

        protected virtual void Awake()
        {
            CacheInitialTransformIfNeeded();
            triggerCollider = GetComponent<Collider>();
            if (triggerCollider != null) triggerCollider.isTrigger = true;
            seed = Random.Range(0f, 10f);
        }

        private void CacheInitialTransformIfNeeded()
        {
            if (hasCachedInitialTransform) return;
            hasCachedInitialTransform = true;
            initialPosition = transform.position;
            initialRotation = transform.rotation;
            initialScale = transform.localScale;
        }

        protected virtual void Start()
        {
            startPos = initialPosition;
            cachedRail = FindAnyObjectByType<RailMover>();
        }

        /// <summary>
        /// Restableix l'ítem al seu estat original per si s'ha de reiniciar una onada/secció.
        /// </summary>
        public void ResetPickup()
        {
            CacheInitialTransformIfNeeded();
            StopAllCoroutines();
            isCollected = false;
            transform.SetPositionAndRotation(initialPosition, initialRotation);
            transform.localScale = initialScale;
            startPos = initialPosition;

            if (triggerCollider == null) triggerCollider = GetComponent<Collider>();
            if (triggerCollider != null) triggerCollider.enabled = true;

            gameObject.SetActive(true);
        }

        protected virtual void Update()
        {
            if (isCollected || Time.timeScale <= 0f) return;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing) return;

            // Culling per Z quan l'ítem queda enrere de la càmera
            if (cachedRail == null) cachedRail = FindAnyObjectByType<RailMover>();
            if (cachedRail != null && transform.position.z < cachedRail.transform.position.z - DespawnDistanceBehindRail)
            {
                if (IsRuntimeDrop) Destroy(gameObject);
                else gameObject.SetActive(false);
                return;
            }

            // Rotació contínua sobre l'eix Y
            transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime, Space.World);

            // Flotació vertical suau
            float newY = startPos.y + Mathf.Sin((Time.time + seed) * bobFrequency) * bobAmplitude;
            transform.position = new Vector3(transform.position.x, newY, transform.position.z);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (isCollected) return;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing) return;

            // Verificar si qui el recull és la nau del jugador VIVA
            PlayerShipController ship = other.GetComponent<PlayerShipController>();
            if (ship == null) ship = other.GetComponentInParent<PlayerShipController>();

            if (ship != null)
            {
                var health = ship.GetComponent<PlayerHealthShield>();
                if (health != null && health.IsDead) return;

                isCollected = true;
                if (triggerCollider != null) triggerCollider.enabled = false;

                // Executar l'efecte específic
                OnCollected(ship.gameObject);

                // Feedback visual i sonor
                if (collectVFX != null) collectVFX.Play();
                if (collectSFX != null)
                {
                    if (AudioManager.Instance != null)
                        AudioManager.Instance.PlaySFXAtPosition(collectSFX, transform.position);
                    else
                        AudioSource.PlayClipAtPoint(collectSFX, transform.position);
                }

                // Animació d'absorció (contracció / atracció ràpida cap a la nau)
                StartCoroutine(AbsorbRoutine(ship.transform));
            }
        }

        /// <summary>
        /// Mètode abstracte on cada ítem aplica el seu efecte concret (escut, làser, bomba).
        /// </summary>
        protected abstract void OnCollected(GameObject playerShip);

        private IEnumerator AbsorbRoutine(Transform playerTransform)
        {
            float elapsed = 0f;
            float safeDuration = Mathf.Max(0.05f, absorptionDuration);
            Vector3 startScale = transform.localScale;
            Vector3 startPosition = transform.position;

            while (elapsed < safeDuration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / safeDuration);

                // Atracció ràpida cap a la nau i escala a zero
                if (playerTransform != null)
                {
                    transform.position = Vector3.Lerp(startPosition, playerTransform.position, progress);
                }
                transform.localScale = Vector3.Lerp(startScale, Vector3.zero, progress);

                yield return null;
            }

            if (IsRuntimeDrop)
            {
                Destroy(gameObject);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }
    }
}
