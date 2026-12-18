using UnityEngine;
using Starfox.Core;

namespace Starfox.Player
{
    /// <summary>
    /// Gestiona l'inventari i llançament de Bombes intel·ligents amb el botó dret del ratolí (RMB).
    /// </summary>
    [RequireComponent(typeof(PlayerShipController))]
    [RequireComponent(typeof(ArwingShipHierarchy))]
    public class BombWeapon : MonoBehaviour
    {
        [Header("Inventari")]
        [SerializeField] private int initialBombs = 3;
        [SerializeField] private int maxBombs = 5;
        [SerializeField] private float cooldownBetweenBombs = 1.5f;

        [Header("Configuració de Pool")]
        [SerializeField] private string bombPoolKey = "PlayerBomb";

        [Header("Àudio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip launchSFX;

        public int CurrentBombs { get; private set; }

        private PlayerShipController controller;
        private ArwingShipHierarchy hierarchy;
        private PlayerBombProjectile activeBomb;
        private float nextBombTime = 0f;

        private void Awake()
        {
            controller = GetComponent<PlayerShipController>();
            hierarchy = GetComponent<ArwingShipHierarchy>();
            CurrentBombs = initialBombs;
        }

        private void Start()
        {
            GameEvents.TriggerBombsChanged(CurrentBombs);
        }

        private void Update()
        {
            if (Time.timeScale <= 0f) return;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing) return;

            // Botó dret del ratolí (RMB): si ja hi ha una bomba volant, detonar-la remotament (estil Starfox 64!)
            if (Input.GetMouseButtonDown(1))
            {
                if (activeBomb != null && activeBomb.IsActiveInFlight)
                {
                    activeBomb.Detonate();
                    activeBomb = null;
                }
                else if (Time.time >= nextBombTime && CurrentBombs > 0)
                {
                    LaunchBomb();
                }
            }
        }

        public void AddBomb(int amount = 1)
        {
            CurrentBombs = Mathf.Clamp(CurrentBombs + amount, 0, maxBombs);
            GameEvents.TriggerBombsChanged(CurrentBombs);
        }

        public void SetBombs(int amount)
        {
            CurrentBombs = Mathf.Clamp(amount, 0, maxBombs);
            GameEvents.TriggerBombsChanged(CurrentBombs);
        }

        public void ResetBombs()
        {
            CurrentBombs = initialBombs;
            GameEvents.TriggerBombsChanged(CurrentBombs);
        }

        private void LaunchBomb()
        {
            if (ObjectPool.Instance == null || !ObjectPool.Instance.HasPool(bombPoolKey)) return;

            Transform muzzle = hierarchy.CenterMuzzle != null ? hierarchy.CenterMuzzle : transform;
            Vector3 aimTarget = controller != null
                ? controller.CurrentAimPoint
                : muzzle.position + muzzle.forward * 45f;

            Vector3 direction = aimTarget - muzzle.position;
            if (direction.sqrMagnitude < 0.0001f)
            {
                direction = muzzle.forward;
            }
            Quaternion rotation = Quaternion.LookRotation(direction.normalized);

            GameObject bombObj = ObjectPool.Instance.Spawn(bombPoolKey, muzzle.position, rotation);
            if (bombObj == null) return;

            activeBomb = bombObj.GetComponent<PlayerBombProjectile>();
            CurrentBombs--;
            nextBombTime = Time.time + cooldownBetweenBombs;
            GameEvents.TriggerBombsChanged(CurrentBombs);

            // Game Feel: Contundent retrocés de llançament de bomba
            if (controller != null)
            {
                controller.ApplyRecoil(0.22f);
            }

            if (audioSource != null && launchSFX != null)
            {
                audioSource.PlayOneShot(launchSFX);
            }
        }
    }
}
