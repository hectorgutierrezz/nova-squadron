using UnityEngine;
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
            // Assegurar tag Obstacle per a les físiques
            if (gameObject.tag != "Obstacle")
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
            var health = target.GetComponent<PlayerHealthShield>();
            if (health == null) health = target.GetComponentInParent<PlayerHealthShield>();

            if (health != null && !health.IsDead)
            {
                // Dany sòlid: el Barrel Roll no immunitza
                health.TakeDamage(collisionDamage, isSolidCollision: true);

                if (collisionSparksVFX != null) collisionSparksVFX.Play();
                if (collisionSFX != null) AudioSource.PlayClipAtPoint(collisionSFX, transform.position);
            }
        }
    }
}
