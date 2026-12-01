using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Starfox.Core;

namespace Starfox.Player
{
    [RequireComponent(typeof(Collider))]
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(ArwingShipHierarchy))]
    [RequireComponent(typeof(PlayerShipController))]
    [DefaultExecutionOrder(-5)]
    public class PlayerHealthShield : MonoBehaviour
    {
        [Header("Escut del Jugador")]
        [SerializeField] private float maxShield = 100f;
        [SerializeField] private float currentShield = 100f;
        [SerializeField] private float lowShieldThreshold = 25f;

        [Header("Invulnerabilitat i I-Frames")]
        [Tooltip("Temps d'invulnerabilitat temporal després de rebre un impacte.")]
        [SerializeField] private float postHitInvulnerabilityDuration = 0.5f;
        [Tooltip("Temps d'invulnerabilitat en reaparèixer d'un checkpoint.")]
        [SerializeField] private float respawnInvulnerabilityDuration = 2.0f;

        [Header("Dany per Defecte")]
        [SerializeField] private float defaultProjectileDamage = 20f;
        [SerializeField] private float defaultSolidCollisionDamage = 35f;

        [Header("Efectes Visuals i VFX")]
        [SerializeField] private ParticleSystem hitSparksVFX;
        [SerializeField] private ParticleSystem deathExplosionVFX;
        [SerializeField] private string deathExplosionPoolKey = "BombExplosionVFX";

        [Header("Efectes Sonors (SFX)")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip hitSFX;
        [SerializeField] private AudioClip deflectionSFX;
        [SerializeField] private AudioClip lowShieldWarningSFX;
        [SerializeField] private AudioClip deathExplosionSFX;

        private ArwingShipHierarchy hierarchy;
        private PlayerShipController shipController;
        private BarrelRoll barrelRoll;
        private LaserWeapon laserWeapon;
        private BombWeapon bombWeapon;
        private RailMover railMover;
        private Collider shipCollider;

        private bool isDead = false;
        private bool isInvulnerable = false;
        private float nextWarningSoundTime = 0f;
        private float nextContinuousFeedbackTime = 0f;
        private Coroutine invulnerabilityCoroutine;
        private List<Renderer> cachedRenderers = new List<Renderer>();

        public float CurrentShield => currentShield;
        public float MaxShield => maxShield;
        public bool IsDead => isDead;
        public bool IsInvulnerable => isInvulnerable;

        private void Awake()
        {
            hierarchy = GetComponent<ArwingShipHierarchy>();
            shipController = GetComponent<PlayerShipController>();
            barrelRoll = GetComponent<BarrelRoll>();
            laserWeapon = GetComponent<LaserWeapon>();
            bombWeapon = GetComponent<BombWeapon>();
            railMover = GetComponentInParent<RailMover>();

            if (TryGetComponent<Rigidbody>(out var rb))
            {
                rb.isKinematic = true;
                rb.useGravity = false;
            }

            if (TryGetComponent<Collider>(out var col))
            {
                shipCollider = col;
                col.isTrigger = true;
            }

            // Només els renderers de malla; les partícules i les esteles no han de parpellejar
            var allRenderers = new List<Renderer>();
            if (hierarchy != null && hierarchy.VisualsContainer != null)
            {
                hierarchy.VisualsContainer.GetComponentsInChildren(true, allRenderers);
            }
            else
            {
                GetComponentsInChildren(true, allRenderers);
            }
            for (int i = 0; i < allRenderers.Count; i++)
            {
                Renderer r = allRenderers[i];
                if (r != null && !(r is ParticleSystemRenderer) && !(r is TrailRenderer))
                {
                    cachedRenderers.Add(r);
                }
            }

            currentShield = maxShield;
        }

        private void Start()
        {
            GameEvents.TriggerShieldChanged(currentShield, maxShield);
        }

        private void OnEnable()
        {
            GameEvents.OnPlayerRespawned += HandlePlayerRespawned;
        }

        private void OnDisable()
        {
            GameEvents.OnPlayerRespawned -= HandlePlayerRespawned;

            if (invulnerabilityCoroutine != null)
            {
                StopCoroutine(invulnerabilityCoroutine);
                invulnerabilityCoroutine = null;
            }
            isInvulnerable = false;
            SetRenderersVisible(true);
        }

        public void TakeDamage(float damage, bool isSolidCollision = false)
        {
            if (isDead || damage <= 0f || Time.timeScale <= 0f) return;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing) return;

            // Durant el barrel roll els projectils es desvien sense fer mal
            if (!isSolidCollision && barrelRoll != null && barrelRoll.IsInvulnerable)
            {
                OnProjectileDeflected();
                return;
            }

            // Invulnerabilitat temporal després d'un impacte o d'una reaparició
            if (isInvulnerable) return;

            ApplyShieldDamage(damage, triggerIFrames: true, playFeedback: true);
        }

        public void TakeContinuousDamage(float damage, bool isSolidCollision = true)
        {
            if (isDead || damage <= 0f || Time.timeScale <= 0f) return;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing) return;

            if (!isSolidCollision && barrelRoll != null && barrelRoll.IsInvulnerable)
            {
                if (Time.time >= nextContinuousFeedbackTime)
                {
                    nextContinuousFeedbackTime = Time.time + 0.2f;
                    OnProjectileDeflected();
                }
                return;
            }

            if (isInvulnerable) return;

            bool playFeedback = Time.time >= nextContinuousFeedbackTime;
            if (playFeedback) nextContinuousFeedbackTime = Time.time + 0.25f;

            ApplyShieldDamage(damage, triggerIFrames: false, playFeedback: playFeedback);
        }

        private void ApplyShieldDamage(float damage, bool triggerIFrames, bool playFeedback)
        {
            currentShield = Mathf.Max(0f, currentShield - damage);
            GameEvents.TriggerShieldChanged(currentShield, maxShield);

            if (playFeedback)
            {
                GameEvents.TriggerPlayerDamaged();
                if (hitSparksVFX != null) hitSparksVFX.Play();
                if (audioSource != null && hitSFX != null) audioSource.PlayOneShot(hitSFX);
            }

            // Alarma d'escut baix (<= 25%)
            if (currentShield > 0f && currentShield <= lowShieldThreshold && Time.time >= nextWarningSoundTime)
            {
                nextWarningSoundTime = Time.time + 2.5f;
                if (audioSource != null && lowShieldWarningSFX != null)
                {
                    audioSource.PlayOneShot(lowShieldWarningSFX);
                }
            }

            if (currentShield <= 0f)
            {
                ExecuteDestructionSequence();
            }
            else if (triggerIFrames)
            {
                StartInvulnerability(postHitInvulnerabilityDuration, 0.08f);
            }
        }

        public void TakeSolidCollisionDamage(float damage) => TakeDamage(damage, isSolidCollision: true);

        public void HealShield(float amount)
        {
            if (isDead) return;

            currentShield = Mathf.Clamp(currentShield + amount, 0f, maxShield);
            GameEvents.TriggerShieldChanged(currentShield, maxShield);
        }

        private void OnProjectileDeflected()
        {
            if (hitSparksVFX != null) hitSparksVFX.Play();
            if (audioSource != null && deflectionSFX != null)
            {
                audioSource.PlayOneShot(deflectionSFX);
            }
        }

        private void ExecuteDestructionSequence()
        {
            if (isDead) return;
            isDead = true;

            if (invulnerabilityCoroutine != null)
            {
                StopCoroutine(invulnerabilityCoroutine);
                invulnerabilityCoroutine = null;
            }
            isInvulnerable = false;

            // S'atura el raïl i es desactiven els controls
            if (railMover == null) railMover = GetComponentInParent<RailMover>();
            if (railMover != null) railMover.SetPause(true);

            if (shipController != null) shipController.enabled = false;
            if (barrelRoll != null)
            {
                barrelRoll.CancelRoll();
                barrelRoll.enabled = false;
            }
            if (laserWeapon != null)
            {
                laserWeapon.ResetLaserLevel(); // En morir es perden les millores del làser
                laserWeapon.enabled = false;
            }
            if (bombWeapon != null) bombWeapon.enabled = false;
            if (shipCollider != null) shipCollider.enabled = false;

            // Els propulsors s'apaguen mentre la nau és destruïda
            if (hierarchy != null)
            {
                if (hierarchy.LeftEngineVFX != null) hierarchy.LeftEngineVFX.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                if (hierarchy.RightEngineVFX != null) hierarchy.RightEngineVFX.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }

            // S'amaga el model però no l'arrel: els scripts del jugador han de continuar actius
            Transform visuals = hierarchy != null ? hierarchy.VisualsContainer : transform;
            if (visuals != transform)
            {
                visuals.gameObject.SetActive(false);
            }
            else
            {
                SetRenderersVisible(false);
            }

            // Explosió: si l'efecte penja de Visuals ha d'estar actiu; si no, s'usa el pool
            if (deathExplosionVFX != null && deathExplosionVFX.gameObject.activeInHierarchy)
            {
                deathExplosionVFX.transform.position = transform.position;
                deathExplosionVFX.Play();
            }
            else if (ObjectPool.Instance != null && ObjectPool.Instance.HasPool(deathExplosionPoolKey))
            {
                ObjectPool.Instance.Spawn(deathExplosionPoolKey, transform.position, Quaternion.identity);
            }

            if (audioSource != null && deathExplosionSFX != null)
            {
                audioSource.PlayOneShot(deathExplosionSFX);
            }

            GameEvents.TriggerPlayerDied();
        }

        private void HandlePlayerRespawned(Vector3 newPosition)
        {
            isDead = false;
            nextWarningSoundTime = 0f;
            nextContinuousFeedbackTime = 0f;
            currentShield = maxShield;
            GameEvents.TriggerShieldChanged(currentShield, maxShield);

            // Es tornen a mostrar el model i els propulsors
            Transform visuals = hierarchy != null ? hierarchy.VisualsContainer : transform;
            if (visuals != transform)
            {
                visuals.gameObject.SetActive(true);
            }
            else
            {
                SetRenderersVisible(true);
            }

            if (hierarchy != null)
            {
                if (hierarchy.LeftEngineVFX != null) { hierarchy.LeftEngineVFX.Clear(true); hierarchy.LeftEngineVFX.Play(true); }
                if (hierarchy.RightEngineVFX != null) { hierarchy.RightEngineVFX.Clear(true); hierarchy.RightEngineVFX.Play(true); }
            }

            // Es reactiven els controls, les col·lisions i les armes
            if (shipCollider != null) shipCollider.enabled = true;
            if (shipController != null) shipController.enabled = true;
            if (barrelRoll != null)
            {
                barrelRoll.enabled = true;
                barrelRoll.CancelRoll();
            }
            if (laserWeapon != null) laserWeapon.enabled = true;
            if (bombWeapon != null) bombWeapon.enabled = true;

            // No es crida railMover.SetPause(false): CheckpointManager ja el reprèn abans de
            // disparar OnPlayerRespawned, i LevelController decideix si s'ha de quedar aturat a l'arena del boss

            // Invulnerabilitat temporal després de reaparèixer, amb parpelleig
            StartInvulnerability(respawnInvulnerabilityDuration, 0.12f);
        }

        private void StartInvulnerability(float duration, float blinkInterval)
        {
            if (invulnerabilityCoroutine != null)
            {
                StopCoroutine(invulnerabilityCoroutine);
            }
            invulnerabilityCoroutine = StartCoroutine(InvulnerabilityRoutine(duration, blinkInterval));
        }

        private IEnumerator InvulnerabilityRoutine(float duration, float blinkInterval)
        {
            isInvulnerable = true;
            float elapsed = 0f;
            bool visible = true;

            while (elapsed < duration)
            {
                elapsed += blinkInterval;
                visible = !visible;
                SetRenderersVisible(visible);
                yield return new WaitForSeconds(blinkInterval);
            }

            SetRenderersVisible(true);
            isInvulnerable = false;
            invulnerabilityCoroutine = null;
        }

        private void SetRenderersVisible(bool visible)
        {
            for (int i = 0; i < cachedRenderers.Count; i++)
            {
                if (cachedRenderers[i] != null)
                {
                    cachedRenderers[i].enabled = visible;
                }
            }
        }

        #region Detecció Física de Col·lisions
        private void OnTriggerEnter(Collider other)
        {
            HandleCollision(other.gameObject);
        }

        private void OnCollisionEnter(Collision collision)
        {
            HandleCollision(collision.gameObject);
        }

        private void HandleCollision(GameObject target)
        {
            if (isDead) return;

            // S'ignoren el jugador, els seus fills i els seus projectils
            if (target.CompareTag("Player") || target.transform.IsChildOf(transform)) return;
            if (target.GetComponent<PlayerLaserProjectile>() != null || target.GetComponent<PlayerBombProjectile>() != null) return;

            // Les entitats amb script propi (LaserGateObstacle, BuildingObstacle, BossMissile,
            // EnemyLaserProjectile) ja apliquen el seu dany i els seus efectes; aquí no es fa res
            // per no duplicar el dany
            if (target.GetComponentInParent<Starfox.Enemies.EnemyLaserProjectile>() != null ||
                target.GetComponentInParent<Starfox.Enemies.BossMissile>() != null ||
                target.GetComponentInParent<Starfox.Level.ObstacleBase>() != null ||
                target.GetComponentInParent<Starfox.Level.BuildingObstacle>() != null)
            {
                return;
            }

            // Projectils enemics sense script propi
            if (target.CompareTag("EnemyProjectile"))
            {
                TakeDamage(defaultProjectileDamage, isSolidCollision: false);
                return;
            }

            // Xoc amb geometria sense script propi o amb el boss
            if (target.CompareTag("Obstacle") || target.CompareTag("Building") || target.CompareTag("Environment") ||
                target.CompareTag("Boss") ||
                target.GetComponentInParent<Starfox.Enemies.BossWeakpoint>() != null ||
                target.GetComponentInParent<Starfox.Enemies.BossController>() != null)
            {
                TakeDamage(defaultSolidCollisionDamage, isSolidCollision: true);
                return;
            }

            // Xoc amb una nau enemiga (l'enemic no rep mal si el jugador és invulnerable)
            if (target.CompareTag("Enemy") || target.GetComponentInParent<Starfox.Enemies.EnemyBase>() != null)
            {
                bool wasInvulnerable = isInvulnerable;
                TakeDamage(defaultSolidCollisionDamage, isSolidCollision: true);
                if (!wasInvulnerable)
                {
                    if (target.TryGetComponent<Starfox.Enemies.IDamageable>(out var enemy))
                    {
                        enemy.TakeDamage(50f);
                    }
                    else
                    {
                        var parentEnemy = target.GetComponentInParent<Starfox.Enemies.IDamageable>();
                        if (parentEnemy != null) parentEnemy.TakeDamage(50f);
                    }
                }
                return;
            }
        }
        #endregion
    }
}
