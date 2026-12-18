using UnityEngine;
using Starfox.Core;

namespace Starfox.Player
{
    /// <summary>
    /// Sistema d'armes làser del jugador amb suport per a 3 nivells de potència:
    /// Nivell 1: Làser simple central
    /// Nivell 2: Doble làser des de les ales
    /// Nivell 3: Doble làser potenciat ràpid
    /// </summary>
    [RequireComponent(typeof(PlayerShipController))]
    [RequireComponent(typeof(ArwingShipHierarchy))]
    public class LaserWeapon : MonoBehaviour
    {
        [Header("Nivell d'Arma")]
        [Range(1, 3)]
        [SerializeField] private int currentLevel = 1;

        [Header("Cadència de Tret (Trets per segon)")]
        [SerializeField] private float fireRateLevel1 = 3.5f;
        [SerializeField] private float fireRateLevel2 = 4.5f;
        [SerializeField] private float fireRateLevel3 = 6.0f;

        [Header("Dany per Nivell")]
        [SerializeField] private float damageLevel1 = 25f;
        [SerializeField] private float damageLevel2 = 30f;
        [SerializeField] private float damageLevel3 = 40f;

        [Header("Configuració de Pool")]
        [SerializeField] private string laserPoolKey = "PlayerLaser";

        [Header("Àudio i VFX")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip laserSFX;
        [SerializeField] private ParticleSystem muzzleFlashVFX;

        private PlayerShipController controller;
        private ArwingShipHierarchy hierarchy;
        private float nextFireTime = 0f;

        public int CurrentLevel => currentLevel;

        private void Awake()
        {
            controller = GetComponent<PlayerShipController>();
            hierarchy = GetComponent<ArwingShipHierarchy>();
        }

        private void Start()
        {
            GameEvents.TriggerLaserLevelChanged(currentLevel);
        }

        private void Update()
        {
            if (Time.timeScale <= 0f) return;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing) return;

            // Disparar amb el botó esquerre del ratolí (LMB)
            if (Input.GetMouseButton(0) && Time.time >= nextFireTime)
            {
                FireLaser();
            }
        }

        public void UpgradeLaser()
        {
            currentLevel = Mathf.Clamp(currentLevel + 1, 1, 3);
            GameEvents.TriggerLaserLevelChanged(currentLevel);
        }

        public void SetLaserLevel(int level)
        {
            currentLevel = Mathf.Clamp(level, 1, 3);
            GameEvents.TriggerLaserLevelChanged(currentLevel);
        }

        public void ResetLaserLevel()
        {
            currentLevel = 1;
            GameEvents.TriggerLaserLevelChanged(currentLevel);
        }

        private void FireLaser()
        {
            float currentFireRate = currentLevel == 1 ? fireRateLevel1 : (currentLevel == 2 ? fireRateLevel2 : fireRateLevel3);
            nextFireTime = Time.time + (1f / Mathf.Max(0.1f, currentFireRate));

            Vector3 aimTarget = controller != null
                ? controller.CurrentAimPoint
                : transform.position + transform.forward * 45f;

            switch (currentLevel)
            {
                case 1:
                    SpawnLaserFromMuzzle(hierarchy.CenterMuzzle, aimTarget, damageLevel1);
                    break;
                case 2:
                    SpawnLaserFromMuzzle(hierarchy.LeftMuzzle, aimTarget, damageLevel2);
                    SpawnLaserFromMuzzle(hierarchy.RightMuzzle, aimTarget, damageLevel2);
                    break;
                case 3:
                    SpawnLaserFromMuzzle(hierarchy.LeftMuzzle, aimTarget, damageLevel3);
                    SpawnLaserFromMuzzle(hierarchy.RightMuzzle, aimTarget, damageLevel3);
                    break;
            }

            if (muzzleFlashVFX != null)
            {
                muzzleFlashVFX.Play();
            }

            // Game Feel: Recoil físic sobre la nau
            if (controller != null)
            {
                controller.ApplyRecoil(currentLevel == 3 ? 0.08f : 0.05f);
            }

            if (audioSource != null && laserSFX != null)
            {
                audioSource.PlayOneShot(laserSFX);
            }
        }

        private void SpawnLaserFromMuzzle(Transform muzzle, Vector3 target, float damage)
        {
            if (muzzle == null) return;

            Vector3 direction = target - muzzle.position;
            if (direction.sqrMagnitude < 0.0001f)
            {
                direction = muzzle.forward;
            }
            Quaternion rotation = Quaternion.LookRotation(direction.normalized);

            GameObject laserObj = null;
            if (ObjectPool.Instance != null && ObjectPool.Instance.HasPool(laserPoolKey))
            {
                laserObj = ObjectPool.Instance.Spawn(laserPoolKey, muzzle.position, rotation);
            }

            if (laserObj != null)
            {
                if (laserObj.TryGetComponent<PlayerLaserProjectile>(out var laserComp))
                {
                    laserComp.SetDamage(damage);
                }
            }
        }
    }
}
