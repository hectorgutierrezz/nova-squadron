using UnityEngine;
using Starfox.Player;

namespace Starfox.Level
{
    public class LaserUpgrade : PickupBase
    {
        protected override void OnCollected(GameObject playerShip)
        {
            var weapon = playerShip.GetComponent<LaserWeapon>();
            if (weapon == null) weapon = playerShip.GetComponentInParent<LaserWeapon>();

            if (weapon != null)
            {
                weapon.UpgradeLaser();
            }
        }
    }
}
