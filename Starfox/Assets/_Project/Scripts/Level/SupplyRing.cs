using UnityEngine;
using Starfox.Player;

namespace Starfox.Level
{
    /// <summary>
    /// Objecte recol·lible 1: Supply Ring.
    /// Anell energètic daurat/platejat que restaura parcialment l'escut de la nau (+35).
    /// </summary>
    public class SupplyRing : PickupBase
    {
        [Header("Efecte d'Escut")]
        [SerializeField] private float shieldRestoreAmount = 35f;

        protected override void OnCollected(GameObject playerShip)
        {
            var health = playerShip.GetComponent<PlayerHealthShield>();
            if (health == null) health = playerShip.GetComponentInParent<PlayerHealthShield>();

            if (health != null)
            {
                health.HealShield(shieldRestoreAmount);
            }
        }
    }
}
