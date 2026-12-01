using UnityEngine;
using Starfox.Player;

namespace Starfox.Level
{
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
