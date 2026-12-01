using UnityEngine;
using Starfox.Core;
using Starfox.Player;

namespace Starfox.Level
{
    [RequireComponent(typeof(Collider))]
    public class CheckpointTrigger : MonoBehaviour
    {
        [Header("Configuració")]
        [Tooltip("Índex del checkpoint (1: Checkpoint 1, 2: Checkpoint 2, 3: Boss Arena).")]
        [SerializeField] private int checkpointIndex = 1;

        [Header("Feedback Visual i Auditiu")]
        [SerializeField] private ParticleSystem activationVFX;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip reachSFX;

        private bool isTriggered = false;

        private void Awake()
        {
            if (TryGetComponent<Collider>(out var col))
            {
                col.isTrigger = true;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (isTriggered) return;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing) return;

            // Només compta la nau del jugador si és viva
            if (other.CompareTag("Player") || other.GetComponentInParent<PlayerShipController>() != null)
            {
                var health = other.GetComponentInParent<PlayerHealthShield>();
                if (health != null && health.IsDead) return;

                // No es retrocedeix si ja s'havia assolit aquest checkpoint o un de posterior
                if (GameManager.Instance != null && GameManager.Instance.CurrentCheckpointIndex >= checkpointIndex)
                {
                    isTriggered = true;
                    return;
                }

                isTriggered = true;

                if (activationVFX != null) activationVFX.Play();
                if (audioSource != null && reachSFX != null) audioSource.PlayOneShot(reachSFX);

                GameEvents.TriggerCheckpointReached(checkpointIndex);
            }
        }

        public void ResetTrigger()
        {
            isTriggered = false;
        }

        public void MarkAsTriggered()
        {
            isTriggered = true;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.cyan;
            if (TryGetComponent<BoxCollider>(out var box))
            {
                Gizmos.matrix = transform.localToWorldMatrix;
                Gizmos.DrawWireCube(box.center, box.size);
            }
            else
            {
                Gizmos.DrawWireCube(transform.position, new Vector3(30f, 20f, 2f));
            }
        }
    }
}
