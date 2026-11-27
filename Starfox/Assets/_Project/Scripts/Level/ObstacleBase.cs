using UnityEngine;
using Starfox.Core;
using Starfox.Player;

namespace Starfox.Level
{
    /// <summary>
    /// Classe base per a obstacles del nivell que obliguen al jugador a esquivar amb WASD.
    /// Provoca dany d'impacte sòlid a l'escut (el Barrel Roll NO protegeix contra xocs sòlids).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public abstract class ObstacleBase : MonoBehaviour
    {
        [Header("Dany de Col·lisió Sòlida")]
        [SerializeField] protected float collisionDamage = 35f;
        [SerializeField] protected ParticleSystem collisionSparksVFX;
        [SerializeField] protected AudioClip collisionSFX;

        protected virtual void Awake()
        {
            // Assegurar tag Obstacle sense assignacions de string
            if (!gameObject.CompareTag("Obstacle"))
            {
                gameObject.tag = "Obstacle";
            }
        }

        protected virtual void OnTriggerEnter(Collider other)
        {
            HandlePlayerContact(other.gameObject);
        }

        protected virtual void OnCollisionEnter(Collision collision)
        {
            HandlePlayerContact(collision.gameObject);
        }

        protected virtual void HandlePlayerContact(GameObject target)
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing) return;

            var health = target.GetComponent<PlayerHealthShield>();
            if (health == null) health = target.GetComponentInParent<PlayerHealthShield>();

            if (health != null && !health.IsDead && !health.IsInvulnerable)
            {
                // Dany sòlid: el Barrel Roll no immunitza
                health.TakeDamage(collisionDamage, isSolidCollision: true);

                if (collisionSparksVFX != null) collisionSparksVFX.Play();
                if (collisionSFX != null)
                {
                    if (AudioManager.Instance != null)
                        AudioManager.Instance.PlaySFXAtPosition(collisionSFX, transform.position);
                    else
                        AudioSource.PlayClipAtPoint(collisionSFX, transform.position);
                }
            }
        }
    }
}
