using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Starfox.Core;
using Starfox.Player;

namespace Starfox.Enemies
{
    public enum BossPhase
    {
        Dormant,
        Intro,
        Phase1_Wings,
        Phase2_CoreExposed,
        Phase3_Enraged,
        Defeated
    }

    /// <summary>
    /// Controlador principal del Boss Final (Requeriment #4 del PDF).
    /// Executa un combat èpic en múltiples fases:
    /// 1. Destrucció de subsistemes d'ala (BossWeakpoint) mentre el nucli està blindat.
    /// 2. Caiguda de l'escut i exposició del nucli central amb escombrat làser telegrafiat.
    /// 3. Fase crítica enfurismada a <30% de vida amb llançament combinat de míssils i ràfegues.
    /// 4. Seqüència de destrucció no instantània (cataracta de multi-explosions, fallada estructural i explosió final massiva).
    /// </summary>
    public class BossController : MonoBehaviour
    {
        [Header("Identificació i Vida Global")]
        [SerializeField] private string bossDisplayName = "NAU NODRISSA 'GORGON-64'";
        [SerializeField] private float maxHealth = 600f;
        private float currentHealth;

        [Header("Punts Dèbils i Subsistemes")]
        [SerializeField] private BossWeakpoint leftWingWeakpoint;
        [SerializeField] private BossWeakpoint rightWingWeakpoint;
        [SerializeField] private BossWeakpoint coreWeakpoint;
        [SerializeField] private GameObject coreShieldVisual;

        [Header("Armament del Boss")]
        [SerializeField] private Transform[] laserFirePoints;
        [SerializeField] private BossLaserBeam sweepLaserBeam;
        [SerializeField] private GameObject bossMissilePrefab;
        [SerializeField] private Transform[] missileLaunchPoints;

        [Header("Paràmetres de Moviment en Arena")]
        [SerializeField] private float hoverWidth = 10f;
        [SerializeField] private float hoverHeight = 4f;
        [SerializeField] private float hoverSpeed = 1.2f;
        [SerializeField] private float tiltAngle = 18f;

        [Header("Cadència d'Atac")]
        [SerializeField] private float laserBurstInterval = 2.2f;
        [SerializeField] private float missileInterval = 5.0f;
        [SerializeField] private float sweepBeamInterval = 7.5f;

        // Valors originals de cadència per restaurar-los exactament en ResetBoss()
        private float originalLaserBurstInterval;
        private float originalMissileInterval;
        private float originalSweepBeamInterval;

        [Header("Feedback de Fase Crítica (<30%)")]
        [SerializeField] private Light[] emergencyAlarmLights;
        [SerializeField] private AudioClip alarmKlaxonSFX;
        [SerializeField] private ParticleSystem criticalSmokeVFX;

        [Header("Seqüència de Mort (Illusion of Life)")]
        [SerializeField] private Transform[] explosionBurstPoints;
        [SerializeField] private ParticleSystem explosionVFXPrefab;
        [SerializeField] private ParticleSystem finalMassiveExplosionVFX;
        [SerializeField] private AudioClip burstExplosionSFX;
        [SerializeField] private AudioClip finalDetonationSFX;

        private BossPhase currentPhase = BossPhase.Dormant;
        private Transform playerShip;
        private Vector3 initialLocalPosition;
        private Vector3 initialScale = Vector3.one;
        private AudioSource audioSource;

        private float laserTimer = 0f;
        private float missileTimer = 0f;
        private float beamTimer = 0f;
        private bool isEnraged = false;

        public BossPhase CurrentPhase => currentPhase;
        public float CurrentHealth => currentHealth;
        public float MaxHealth => maxHealth;
        public string BossDisplayName => bossDisplayName;

        private void Awake()
        {
            initialLocalPosition = transform.position;
            initialScale = transform.localScale;
            currentHealth = maxHealth;

            // Guardar valors originals de cadència per restaurar-los exactament en ResetBoss()
            originalLaserBurstInterval = laserBurstInterval;
            originalMissileInterval = missileInterval;
            originalSweepBeamInterval = sweepBeamInterval;

            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 0.5f;
            }

            if (coreShieldVisual != null) coreShieldVisual.SetActive(true);
            if (criticalSmokeVFX != null) criticalSmokeVFX.Stop();

            // En estat Dormant, els punts dèbils encara no reben dany abans d'entrar a l'arena
            SetWeakpointsDormant();
            SetEmergencyLights(false);
        }

        private void Start()
        {
            var player = FindAnyObjectByType<PlayerShipController>();
            if (player != null) playerShip = player.transform;

            // Subscripció als punts dèbils (dany en temps real i destrucció)
            if (leftWingWeakpoint != null)
            {
                leftWingWeakpoint.OnWeakpointDamaged += HandleWeakpointDamaged;
                leftWingWeakpoint.OnWeakpointDestroyed += HandleSubsystemDestroyed;
            }
            if (rightWingWeakpoint != null)
            {
                rightWingWeakpoint.OnWeakpointDamaged += HandleWeakpointDamaged;
                rightWingWeakpoint.OnWeakpointDestroyed += HandleSubsystemDestroyed;
            }
            if (coreWeakpoint != null)
            {
                coreWeakpoint.OnWeakpointDamaged += HandleWeakpointDamaged;
                coreWeakpoint.OnWeakpointDestroyed += HandleCoreDestroyed;
            }
        }

        private void OnDestroy()
        {
            if (leftWingWeakpoint != null)
            {
                leftWingWeakpoint.OnWeakpointDamaged -= HandleWeakpointDamaged;
                leftWingWeakpoint.OnWeakpointDestroyed -= HandleSubsystemDestroyed;
            }
            if (rightWingWeakpoint != null)
            {
                rightWingWeakpoint.OnWeakpointDamaged -= HandleWeakpointDamaged;
                rightWingWeakpoint.OnWeakpointDestroyed -= HandleSubsystemDestroyed;
            }
            if (coreWeakpoint != null)
            {
                coreWeakpoint.OnWeakpointDamaged -= HandleWeakpointDamaged;
                coreWeakpoint.OnWeakpointDestroyed -= HandleCoreDestroyed;
            }
        }

        private void Update()
        {
            if (currentPhase == BossPhase.Dormant || currentPhase == BossPhase.Defeated)
            {
                return;
            }

            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
            {
                return;
            }

            UpdateBossMovement();
            UpdateBossCombat();
        }

        #region Moviment Flotant i Cinemàtica d'Arena
        private void UpdateBossMovement()
        {
            float speedMultiplier = isEnraged ? 1.6f : 1.0f;
            float time = Time.time * hoverSpeed * speedMultiplier;

            // Patró en 8 / Lissajous per donar presència viva i dinàmica
            float offsetX = Mathf.Sin(time) * hoverWidth;
            float offsetY = Mathf.Cos(time * 2f) * hoverHeight;
            float tiltZ = -Mathf.Cos(time) * tiltAngle;

            Vector3 targetPos = initialLocalPosition + new Vector3(offsetX, offsetY, 0f);
            transform.position = Vector3.Lerp(transform.position, targetPos, Time.deltaTime * 3f);
            transform.rotation = Quaternion.Euler(0f, 180f, tiltZ);
        }
        #endregion

        #region Rutines de Combat per Fases
        private void UpdateBossCombat()
        {
            float delta = Time.deltaTime;
            laserTimer += delta;
            missileTimer += delta;
            beamTimer += delta;

            // Ràfegues de trets làser bàsics
            if (laserTimer >= laserBurstInterval)
            {
                laserTimer = 0f;
                FireLaserBursts();
            }

            // Llançament de míssils guiats
            if (missileTimer >= missileInterval)
            {
                missileTimer = 0f;
                LaunchMissiles();
            }

            // Feix làser escombrat (només actiu quan el nucli està exposat o en rage)
            if (currentPhase >= BossPhase.Phase2_CoreExposed && sweepLaserBeam != null && !sweepLaserBeam.IsFiring)
            {
                if (beamTimer >= sweepBeamInterval)
                {
                    beamTimer = 0f;
                    sweepLaserBeam.FireTelegraphedBeam(playerShip);
                }
            }

            // Comprovació de pas a fase crítica enfurismada
            if (!isEnraged && currentHealth <= (maxHealth * 0.3f))
            {
                EnterEnragedPhase();
            }
        }

        private void FireLaserBursts()
        {
            if (laserFirePoints == null || laserFirePoints.Length == 0) return;

            for (int i = 0; i < laserFirePoints.Length; i++)
            {
                Transform fp = laserFirePoints[i];
                if (fp == null) continue;

                Vector3 targetPos = playerShip != null ? playerShip.position : fp.position + fp.forward * 50f;
                Vector3 toTarget = targetPos - fp.position;
                Vector3 shootDir = toTarget.sqrMagnitude > 0.001f ? toTarget.normalized : fp.forward;

                if (ObjectPool.Instance != null)
                {
                    ObjectPool.Instance.Spawn("EnemyLaser", fp.position, Quaternion.LookRotation(shootDir));
                }
                // EnemyLaserProjectile es desplaça sol per transform.forward — no cal Launch()
            }
        }

        private void LaunchMissiles()
        {
            if (bossMissilePrefab == null || missileLaunchPoints == null) return;

            int count = isEnraged ? missileLaunchPoints.Length : 1;
            for (int i = 0; i < count; i++)
            {
                Transform lp = missileLaunchPoints[i % missileLaunchPoints.Length];
                if (lp != null)
                {
                    Instantiate(bossMissilePrefab, lp.position, lp.rotation);
                }
            }
        }
        #endregion

        #region Transicions de Fases
        public void ActivateBoss()
        {
            if (currentPhase != BossPhase.Dormant) return;

            currentPhase = BossPhase.Phase1_Wings;
            currentHealth = maxHealth;

            // Activar vulnerabilitat de les ales i mantenir el nucli protegit fins abatre-les
            if (leftWingWeakpoint != null) leftWingWeakpoint.SetVulnerable(true);
            if (rightWingWeakpoint != null) rightWingWeakpoint.SetVulnerable(true);
            if (coreWeakpoint != null) coreWeakpoint.SetVulnerable(false);

            RecalculateBossHealth();
            GameEvents.TriggerBossSpawned(bossDisplayName, maxHealth);
            GameEvents.TriggerBossHealthChanged(currentHealth, maxHealth);

            bool leftDown = leftWingWeakpoint == null || leftWingWeakpoint.IsDestroyed;
            bool rightDown = rightWingWeakpoint == null || rightWingWeakpoint.IsDestroyed;
            if (leftDown && rightDown)
            {
                ExposeCorePhase();
            }

            if (CameraShake.Instance != null)
            {
                CameraShake.Instance.Shake(0.4f, 0.6f);
            }
        }

        private void HandleWeakpointDamaged(BossWeakpoint wp, float damage)
        {
            if (currentPhase == BossPhase.Dormant || currentPhase == BossPhase.Defeated) return;

            RecalculateBossHealth();

            if (!isEnraged && currentHealth > 0f && currentHealth <= (maxHealth * 0.3f))
            {
                EnterEnragedPhase();
            }
        }

        private void RecalculateBossHealth()
        {
            float totalMax = 0f;
            float totalCurrent = 0f;

            if (leftWingWeakpoint != null)
            {
                totalMax += leftWingWeakpoint.MaxHealth;
                totalCurrent += leftWingWeakpoint.CurrentHealth;
            }
            if (rightWingWeakpoint != null)
            {
                totalMax += rightWingWeakpoint.MaxHealth;
                totalCurrent += rightWingWeakpoint.CurrentHealth;
            }
            if (coreWeakpoint != null)
            {
                totalMax += coreWeakpoint.MaxHealth;
                totalCurrent += coreWeakpoint.CurrentHealth;
            }

            if (totalMax > 0f)
            {
                currentHealth = (totalCurrent / totalMax) * maxHealth;
            }
            GameEvents.TriggerBossHealthChanged(currentHealth, maxHealth);
        }

        private void SetWeakpointsDormant()
        {
            if (leftWingWeakpoint != null) leftWingWeakpoint.SetVulnerable(false);
            if (rightWingWeakpoint != null) rightWingWeakpoint.SetVulnerable(false);
            if (coreWeakpoint != null) coreWeakpoint.SetVulnerable(false);
        }

        private void HandleSubsystemDestroyed(BossWeakpoint wp)
        {
            RecalculateBossHealth();

            // Comprovar si totes dues ales estan abatudes per exposar el nucli
            bool leftDown = leftWingWeakpoint == null || leftWingWeakpoint.IsDestroyed;
            bool rightDown = rightWingWeakpoint == null || rightWingWeakpoint.IsDestroyed;

            if (leftDown && rightDown && currentPhase == BossPhase.Phase1_Wings)
            {
                ExposeCorePhase();
            }
        }

        private void ExposeCorePhase()
        {
            currentPhase = BossPhase.Phase2_CoreExposed;

            // Col·lapse de l'escut central i exposició del nucli al dany
            if (coreShieldVisual != null)
            {
                coreShieldVisual.SetActive(false);
            }
            if (coreWeakpoint != null)
            {
                coreWeakpoint.SetVulnerable(true);
            }

            if (CameraShake.Instance != null)
            {
                CameraShake.Instance.Shake(0.5f, 0.5f);
            }
        }

        private void EnterEnragedPhase()
        {
            isEnraged = true;
            currentPhase = BossPhase.Phase3_Enraged;

            laserBurstInterval *= 0.65f;
            missileInterval *= 0.65f;
            sweepBeamInterval *= 0.75f;

            SetEmergencyLights(true);

            if (criticalSmokeVFX != null) criticalSmokeVFX.Play();
            if (audioSource != null && alarmKlaxonSFX != null) audioSource.PlayOneShot(alarmKlaxonSFX);

            if (CameraShake.Instance != null)
            {
                CameraShake.Instance.Shake(0.6f, 0.8f);
            }
        }

        private void HandleCoreDestroyed(BossWeakpoint core)
        {
            currentHealth = 0f;
            GameEvents.TriggerBossHealthChanged(0f, maxHealth);
            StartCoroutine(EpicDestructionSequence());
        }

        private void SetEmergencyLights(bool enable)
        {
            if (emergencyAlarmLights == null) return;
            for (int i = 0; i < emergencyAlarmLights.Length; i++)
            {
                if (emergencyAlarmLights[i] != null) emergencyAlarmLights[i].enabled = enable;
            }
        }
        #endregion

        #region Seqüència No Instantània de Destrucció (Illusion of Life)
        private IEnumerator EpicDestructionSequence()
        {
            currentPhase = BossPhase.Defeated;

            // Aturar qualsevol feix làser actiu
            if (sweepLaserBeam != null) sweepLaserBeam.StopBeam();

            // Breu alentiment cinemàtic d'impacte
            Time.timeScale = 0.35f;
            yield return new WaitForSecondsRealtime(0.4f);
            Time.timeScale = 1f;

            // 1. Cascada de multi-explosions localitzades al llarg de l'estructura
            int burstCount = explosionBurstPoints != null && explosionBurstPoints.Length > 0 ? explosionBurstPoints.Length : 6;
            for (int i = 0; i < burstCount; i++)
            {
                Vector3 burstPos = (explosionBurstPoints != null && i < explosionBurstPoints.Length && explosionBurstPoints[i] != null)
                    ? explosionBurstPoints[i].position
                    : transform.position + UnityEngine.Random.insideUnitSphere * 6f;

                if (explosionVFXPrefab != null)
                {
                    var fx = Instantiate(explosionVFXPrefab, burstPos, Quaternion.identity);
                    fx.Play();
                    Destroy(fx.gameObject, 3f);
                }

                if (audioSource != null && burstExplosionSFX != null)
                {
                    audioSource.PlayOneShot(burstExplosionSFX);
                }

                if (CameraShake.Instance != null)
                {
                    CameraShake.Instance.Shake(0.4f, 0.25f);
                }

                // Inclinació inercial i caiguda gradual de la nau
                transform.position += Vector3.down * 0.8f;
                transform.Rotate(Vector3.forward * 4f);

                yield return new WaitForSeconds(0.45f);
            }

            // 2. Gran Detonació Cataclísmica Final
            if (finalMassiveExplosionVFX != null)
            {
                finalMassiveExplosionVFX.transform.parent = null;
                finalMassiveExplosionVFX.Play();
                Destroy(finalMassiveExplosionVFX.gameObject, 5f);
            }

            if (finalDetonationSFX != null)
            {
                AudioSource.PlayClipAtPoint(finalDetonationSFX, transform.position, 1f);
            }

            if (CameraShake.Instance != null)
            {
                CameraShake.Instance.Shake(0.85f, 1.2f);
            }

            // 3. Desaparició gradual en caiguda
            float fadeOutTimer = 0f;
            Vector3 startScale = transform.localScale;
            while (fadeOutTimer < 1.0f)
            {
                fadeOutTimer += Time.deltaTime;
                transform.position += (Vector3.down * 15f + Vector3.forward * 10f) * Time.deltaTime;
                transform.localScale = Vector3.Lerp(startScale, Vector3.zero, fadeOutTimer / 1.0f);
                yield return null;
            }

            gameObject.SetActive(false);

            // 4. Notificar la victòria al sistema
            GameEvents.TriggerBossDefeated();
        }
        #endregion

        /// <summary>
        /// Restableix l'estat del Boss si el jugador reapareix a un checkpoint anterior.
        /// </summary>
        public void ResetBoss()
        {
            StopAllCoroutines();
            if (sweepLaserBeam != null) sweepLaserBeam.StopBeam();

            currentPhase = BossPhase.Dormant;
            currentHealth = maxHealth;
            isEnraged = false;
            laserTimer = 0f;
            missileTimer = 0f;
            beamTimer = 0f;

            // Restaurar exactament els valors de l'inspector (no hardcoded)
            laserBurstInterval = originalLaserBurstInterval;
            missileInterval = originalMissileInterval;
            sweepBeamInterval = originalSweepBeamInterval;
            // Salvaguarda: assegurar que el timeScale no queda bloquejat si la seqüència de mort va ser interrompuda
            Time.timeScale = 1f;

            transform.position = initialLocalPosition;
            transform.localScale = initialScale;
            transform.rotation = Quaternion.Euler(0f, 180f, 0f);

            if (coreShieldVisual != null) coreShieldVisual.SetActive(true);
            if (criticalSmokeVFX != null) criticalSmokeVFX.Stop();
            SetEmergencyLights(false);

            if (leftWingWeakpoint != null) leftWingWeakpoint.ResetWeakpoint();
            if (rightWingWeakpoint != null) rightWingWeakpoint.ResetWeakpoint();
            if (coreWeakpoint != null) coreWeakpoint.ResetWeakpoint();
            SetWeakpointsDormant();

            gameObject.SetActive(true);
        }
    }
}
