using UnityEngine;
using Starfox.Player;

namespace Starfox.Level
{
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
