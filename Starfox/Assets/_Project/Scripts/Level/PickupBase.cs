using System.Collections;
using UnityEngine;
using Starfox.Core;
using Starfox.Player;

namespace Starfox.Level
{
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
        private Transform collectVFXParent;
        private Vector3 collectVFXLocalPos;

        private const float DespawnDistanceBehindRail = 35f;

        public bool IsRuntimeDrop { get; set; }

        protected virtual void Awake()
        {
            CacheInitialTransformIfNeeded();
            triggerCollider = GetComponent<Collider>();
            if (triggerCollider != null) triggerCollider.isTrigger = true;

            if (collectVFX != null)
            {
                collectVFXParent = collectVFX.transform.parent;
                collectVFXLocalPos = collectVFX.transform.localPosition;
            }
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

            // collectVFXParent és null si l'ítem encara no ha passat per Awake (onada mai activada)
            if (collectVFX != null && collectVFXParent != null && collectVFX.transform.parent != collectVFXParent)
            {
                collectVFX.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                collectVFX.transform.SetParent(collectVFXParent, false);
                collectVFX.transform.localPosition = collectVFXLocalPos;
            }

            gameObject.SetActive(true);
        }

        protected virtual void Update()
        {
            if (isCollected || Time.timeScale <= 0f) return;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing) return;

            // L'ítem es desactiva quan queda enrere del raïl
            if (cachedRail == null) cachedRail = FindAnyObjectByType<RailMover>();
            if (cachedRail != null && transform.position.z < cachedRail.transform.position.z - DespawnDistanceBehindRail)
            {
                if (IsRuntimeDrop) Destroy(gameObject);
                else gameObject.SetActive(false);
                return;
            }

            transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime, Space.World);

            float newY = startPos.y + Mathf.Sin((Time.time + seed) * bobFrequency) * bobAmplitude;
            transform.position = new Vector3(transform.position.x, newY, transform.position.z);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (isCollected) return;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing) return;

            // Només el recull la nau del jugador si és viva
            PlayerShipController ship = other.GetComponent<PlayerShipController>();
            if (ship == null) ship = other.GetComponentInParent<PlayerShipController>();

            if (ship != null)
            {
                var health = ship.GetComponent<PlayerHealthShield>();
                if (health != null && health.IsDead) return;

                isCollected = true;
                if (triggerCollider != null) triggerCollider.enabled = false;

                OnCollected(ship.gameObject);

                if (collectVFX != null)
                {
                    // Es desenganxa perquè les partícules no es tallin quan l'ítem es desactiva
                    collectVFX.transform.SetParent(null, true);
                    collectVFX.Play();
                    if (IsRuntimeDrop) Destroy(collectVFX.gameObject, 2f);
                }
                if (collectSFX != null)
                {
                    if (AudioManager.Instance != null)
                        AudioManager.Instance.PlaySFXAtPosition(collectSFX, transform.position);
                    else
                        AudioSource.PlayClipAtPoint(collectSFX, transform.position);
                }

                // L'ítem no desapareix de cop: s'encongeix mentre va cap a la nau
                StartCoroutine(AbsorbRoutine(ship.transform));
            }
        }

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
