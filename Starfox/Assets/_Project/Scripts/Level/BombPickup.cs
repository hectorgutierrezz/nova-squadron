using UnityEngine;
using Starfox.Player;

namespace Starfox.Level
{
    /// <summary>
    /// Objecte recol·lible 3: Bomb Pickup.
    /// Afegeix +1 bomba intel·ligent a l'inventari del jugador (fins al màxim de 5).
    /// </summary>
    public class BombPickup : PickupBase
    {
        [Header("Efecte de Bomba")]
        [SerializeField] private int bombsToAdd = 1;

        protected override void OnCollected(GameObject playerShip)
        {
            var weapon = playerShip.GetComponent<BombWeapon>();
            if (weapon == null) weapon = playerShip.GetComponentInParent<BombWeapon>();

            if (weapon != null)
            {
                weapon.AddBomb(bombsToAdd);
            }
        }
    }
}
