using UnityEngine;
using Starfox.Player;

namespace Starfox.Level
{
    /// <summary>
    /// Objecte recol·lible 2: Laser Upgrade.
    /// Millora el nivell del làser del jugador (Nivell 1 -> 2 -> 3).
    /// Segons el PDF, es perden totes les millores si la nau és destruïda.
    /// </summary>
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
