using UnityEngine;
using Starfox.Core;
using Starfox.Player;

namespace Starfox.Level
{
    [RequireComponent(typeof(Collider))]
    public abstract class ObstacleBase : MonoBehaviour
    {
        [Header("Dany de Col·lisió Sòlida")]
        [SerializeField] protected float collisionDamage = 35f;
        [SerializeField] protected ParticleSystem collisionSparksVFX;
        [SerializeField] protected AudioClip collisionSFX;

        protected virtual void Awake()
        {
            // Tag Obstacle (CompareTag no genera strings)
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
                // Xoc sòlid: el barrel roll no en protegeix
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
