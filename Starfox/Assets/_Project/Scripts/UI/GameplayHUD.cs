using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Starfox.Core;
using Starfox.Player;
using Starfox.Level;

namespace Starfox.UI
{
    /// <summary>
    /// HUD de combat estil Starfox 64.
    /// Mostra la barra d'escut dinàmica amb codi de colors i parpelleig crític,
    /// comptador de vides, bombes restants, indicador de nivell de làser,
    /// notificació de checkpoints, flaix de dany i barra de salut del Boss.
    /// </summary>
    public class GameplayHUD : MonoBehaviour
    {
        [Header("Escut del Jugador")]
        [SerializeField] private Slider shieldSlider;
        [SerializeField] private Image shieldFillImage;
        [SerializeField] private TMP_Text shieldPercentText;
        [SerializeField] private Color fullShieldColor = new Color(0.2f, 0.9f, 0.3f);
        [SerializeField] private Color midShieldColor = new Color(0.95f, 0.85f, 0.15f);
        [SerializeField] private Color lowShieldColor = new Color(0.95f, 0.2f, 0.2f);
        [SerializeField] private float shieldLerpSpeed = 5f;

        [Header("Vides i Recursos")]
        [SerializeField] private TMP_Text livesText;
        [SerializeField] private Image[] lifeIcons;
        [SerializeField] private TMP_Text bombsText;
        [SerializeField] private Image[] bombIcons;
        [SerializeField] private TMP_Text laserLevelText;

        [Header("Barra de Salut del Boss")]
        [SerializeField] private GameObject bossContainer;
        [SerializeField] private TMP_Text bossNameText;
        [SerializeField] private Slider bossHealthSlider;
        [SerializeField] private Image bossFillImage;
        [SerializeField] private float bossHealthLerpSpeed = 3f;

        [Header("Alertes i Feedback Visual")]
        [SerializeField] private CanvasGroup damageFlashGroup;
        [SerializeField] private CanvasGroup checkpointBannerGroup;
        [SerializeField] private TMP_Text checkpointBannerText;

        private float targetShieldRatio = 1f;
        private float currentShieldRatio = 1f;
        private int lastDisplayedShieldPercent = -1;
        private float targetBossHealthRatio = 1f;
        private float currentBossHealthRatio = 1f;
        private bool isBossActive = false;
        private Coroutine checkpointCoroutine;
        private Coroutine damageFlashCoroutine;
        private Coroutine hideBossBarCoroutine;

        private void Awake()
        {
            if (bossContainer != null)
            {
                bossContainer.SetActive(false);
            }
            if (damageFlashGroup != null)
            {
                damageFlashGroup.alpha = 0f;
            }
            if (checkpointBannerGroup != null)
            {
                checkpointBannerGroup.alpha = 0f;
            }
        }

        private void OnEnable()
        {
            GameEvents.OnGameStateChanged += HandleGameStateChanged;
            GameEvents.OnPlayerRespawned += HandlePlayerRespawned;
            GameEvents.OnShieldChanged += UpdateShield;
            GameEvents.OnLivesChanged += UpdateLives;
            GameEvents.OnBombsChanged += UpdateBombs;
            GameEvents.OnLaserLevelChanged += UpdateLaserLevel;
            GameEvents.OnPlayerDamaged += TriggerDamageFlash;
            GameEvents.OnCheckpointReached += ShowCheckpointNotification;
            GameEvents.OnBossSpawned += ShowBossBar;
            GameEvents.OnBossHealthChanged += UpdateBossHealth;
            GameEvents.OnBossDefeated += HideBossBar;
        }

        private void OnDisable()
        {
            GameEvents.OnGameStateChanged -= HandleGameStateChanged;
            GameEvents.OnPlayerRespawned -= HandlePlayerRespawned;
            GameEvents.OnShieldChanged -= UpdateShield;
            GameEvents.OnLivesChanged -= UpdateLives;
            GameEvents.OnBombsChanged -= UpdateBombs;
            GameEvents.OnLaserLevelChanged -= UpdateLaserLevel;
            GameEvents.OnPlayerDamaged -= TriggerDamageFlash;
            GameEvents.OnCheckpointReached -= ShowCheckpointNotification;
            GameEvents.OnBossSpawned -= ShowBossBar;
            GameEvents.OnBossHealthChanged -= UpdateBossHealth;
            GameEvents.OnBossDefeated -= HideBossBar;

            StopAllCoroutines();
            checkpointCoroutine = null;
            damageFlashCoroutine = null;
            hideBossBarCoroutine = null;
            isBossActive = false;

            if (damageFlashGroup != null) damageFlashGroup.alpha = 0f;
            if (checkpointBannerGroup != null) checkpointBannerGroup.alpha = 0f;
            if (bossContainer != null) bossContainer.SetActive(false);
        }

        private void Start()
        {
            // Sincronitza tots els valors inicials del HUD
            if (GameManager.Instance != null)
            {
                UpdateLives(GameManager.Instance.CurrentLives);
            }

            var health = FindAnyObjectByType<PlayerHealthShield>();
            if (health != null)
            {
                float ratio = health.MaxShield > 0f ? Mathf.Clamp01(health.CurrentShield / health.MaxShield) : 1f;
                targetShieldRatio = ratio;
                currentShieldRatio = ratio;
                UpdateShieldVisuals();
            }

            var bombWeapon = FindAnyObjectByType<BombWeapon>();
            if (bombWeapon != null) UpdateBombs(bombWeapon.CurrentBombs);

            var laserWeapon = FindAnyObjectByType<LaserWeapon>();
            if (laserWeapon != null) UpdateLaserLevel(laserWeapon.CurrentLevel);
        }

        private void HandleGameStateChanged(GameState state)
        {
            if (state == GameState.GameOver || state == GameState.Victory || state == GameState.MainMenu)
            {
                HideBossBarImmediate();
                if (damageFlashCoroutine != null) { StopCoroutine(damageFlashCoroutine); damageFlashCoroutine = null; }
                if (damageFlashGroup != null) damageFlashGroup.alpha = 0f;
                if (checkpointCoroutine != null) { StopCoroutine(checkpointCoroutine); checkpointCoroutine = null; }
                if (checkpointBannerGroup != null) checkpointBannerGroup.alpha = 0f;
            }
            else if (state == GameState.Paused)
            {
                if (damageFlashGroup != null) damageFlashGroup.alpha = 0f;
            }
        }

        private void HandlePlayerRespawned(Vector3 respawnPos)
        {
            // Snap immediat de l'escut a 100% per evitar un fals parpelleig crític en passar per <= 25%
            targetShieldRatio = 1f;
            currentShieldRatio = 1f;
            lastDisplayedShieldPercent = -1;
            UpdateShieldVisuals();

            float bossZ = LevelController.Instance != null ? LevelController.Instance.BossArenaZ : 6375f;
            if (respawnPos.z < bossZ - 10f)
            {
                HideBossBarImmediate();
            }
        }

        private void Update()
        {
            if (Time.timeScale <= 0f) return;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing) return;

            UpdateShieldVisuals();
            UpdateBossVisuals();
        }

        #region Escut
        private void UpdateShield(float current, float max)
        {
            targetShieldRatio = max > 0f ? Mathf.Clamp01(current / max) : 0f;
        }

        private void UpdateShieldVisuals()
        {
            currentShieldRatio = Mathf.MoveTowards(currentShieldRatio, targetShieldRatio, shieldLerpSpeed * Time.deltaTime);

            if (shieldSlider != null)
            {
                shieldSlider.normalizedValue = currentShieldRatio;
            }

            // Canvi cromàtic dinàmic
            Color shieldColor;
            if (currentShieldRatio > 0.5f)
            {
                shieldColor = Color.Lerp(midShieldColor, fullShieldColor, (currentShieldRatio - 0.5f) * 2f);
            }
            else
            {
                shieldColor = Color.Lerp(lowShieldColor, midShieldColor, currentShieldRatio * 2f);
            }

            // Parpelleig crític només durant Playing (Time.time es congela en Pausa)
            if (currentShieldRatio > 0f && currentShieldRatio <= 0.25f)
            {
                float flash = Mathf.PingPong(Time.time * 4f, 1f);
                shieldColor = Color.Lerp(shieldColor, Color.white, flash * 0.7f);
            }

            if (shieldFillImage != null)
            {
                shieldFillImage.color = shieldColor;
            }

            if (shieldPercentText != null)
            {
                int pct = Mathf.CeilToInt(currentShieldRatio * 100f);
                if (pct != lastDisplayedShieldPercent)
                {
                    lastDisplayedShieldPercent = pct;
                    shieldPercentText.text = $"{pct}%";
                }
                shieldPercentText.color = shieldColor;
            }
        }
        #endregion

        #region Vides i Bombes
        private void UpdateLives(int lives)
        {
            if (livesText != null)
            {
                livesText.text = $"x{lives}";
            }

            if (lifeIcons != null && lifeIcons.Length > 0)
            {
                for (int i = 0; i < lifeIcons.Length; i++)
                {
                    if (lifeIcons[i] != null)
                    {
                        lifeIcons[i].enabled = (i < lives);
                    }
                }
            }
        }

        private void UpdateBombs(int bombs)
        {
            if (bombsText != null)
            {
                bombsText.text = $"x{bombs}";
            }

            if (bombIcons != null && bombIcons.Length > 0)
            {
                for (int i = 0; i < bombIcons.Length; i++)
                {
                    if (bombIcons[i] != null)
                    {
                        bombIcons[i].enabled = (i < bombs);
                    }
                }
            }
        }

        private void UpdateLaserLevel(int level)
        {
            if (laserLevelText == null) return;

            switch (level)
            {
                case 1:
                    laserLevelText.text = "LASER: NIVELL 1";
                    laserLevelText.color = Color.cyan;
                    break;
                case 2:
                    laserLevelText.text = "LASER: NIVELL 2";
                    laserLevelText.color = Color.green;
                    break;
                case 3:
                    laserLevelText.text = "LASER: NIVELL 3";
                    laserLevelText.color = new Color(1f, 0.4f, 0f);
                    break;
                default:
                    laserLevelText.text = $"LASER: LVL {level}";
                    laserLevelText.color = Color.white;
                    break;
            }
        }
        #endregion

        #region Barra de Boss
        private void ShowBossBar(string bossName, float maxHealth)
        {
            if (hideBossBarCoroutine != null)
            {
                StopCoroutine(hideBossBarCoroutine);
                hideBossBarCoroutine = null;
            }

            isBossActive = true;
            targetBossHealthRatio = 1f;
            currentBossHealthRatio = 1f;

            if (bossContainer != null)
            {
                bossContainer.SetActive(true);
            }

            if (bossNameText != null)
            {
                bossNameText.text = string.IsNullOrEmpty(bossName) ? "BOSS" : bossName.ToUpper();
            }

            if (bossHealthSlider != null)
            {
                bossHealthSlider.normalizedValue = 1f;
            }

            if (bossFillImage != null)
            {
                bossFillImage.color = new Color(1f, 0.6f, 0f);
            }
        }

        private void UpdateBossHealth(float current, float max)
        {
            if (!isBossActive) return;
            targetBossHealthRatio = max > 0f ? Mathf.Clamp01(current / max) : 0f;
        }

        private void UpdateBossVisuals()
        {
            if (!isBossActive) return;

            currentBossHealthRatio = Mathf.MoveTowards(currentBossHealthRatio, targetBossHealthRatio, bossHealthLerpSpeed * Time.deltaTime);

            if (bossHealthSlider != null)
            {
                bossHealthSlider.normalizedValue = currentBossHealthRatio;
            }

            if (bossFillImage != null)
            {
                bossFillImage.color = Color.Lerp(new Color(0.9f, 0.1f, 0.1f), new Color(1f, 0.6f, 0f), currentBossHealthRatio);
            }
        }

        private void HideBossBar()
        {
            isBossActive = false;
            if (hideBossBarCoroutine != null)
            {
                StopCoroutine(hideBossBarCoroutine);
            }
            hideBossBarCoroutine = StartCoroutine(FadeOutBossBarRoutine());
        }

        private void HideBossBarImmediate()
        {
            isBossActive = false;
            if (hideBossBarCoroutine != null)
            {
                StopCoroutine(hideBossBarCoroutine);
                hideBossBarCoroutine = null;
            }
            if (bossContainer != null)
            {
                bossContainer.SetActive(false);
            }
        }

        private IEnumerator FadeOutBossBarRoutine()
        {
            yield return new WaitForSeconds(0.8f);
            if (bossContainer != null)
            {
                bossContainer.SetActive(false);
            }
            hideBossBarCoroutine = null;
        }
        #endregion

        #region Notificacions i Flaixos
        private void TriggerDamageFlash()
        {
            if (damageFlashGroup == null) return;
            if (damageFlashCoroutine != null)
            {
                StopCoroutine(damageFlashCoroutine);
            }
            damageFlashCoroutine = StartCoroutine(DamageFlashRoutine());
        }

        private IEnumerator DamageFlashRoutine()
        {
            damageFlashGroup.alpha = 0.5f;
            float elapsed = 0f;
            float duration = 0.25f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                damageFlashGroup.alpha = Mathf.Lerp(0.5f, 0f, elapsed / duration);
                yield return null;
            }

            damageFlashGroup.alpha = 0f;
            damageFlashCoroutine = null;
        }

        private void ShowCheckpointNotification(int index)
        {
            if (index < 3)
            {
                HideBossBarImmediate();
            }

            if (index == 0 || checkpointBannerGroup == null) return;

            if (checkpointCoroutine != null)
            {
                StopCoroutine(checkpointCoroutine);
            }
            checkpointCoroutine = StartCoroutine(CheckpointBannerRoutine(index));
        }

        private IEnumerator CheckpointBannerRoutine(int index)
        {
            if (checkpointBannerText != null)
            {
                checkpointBannerText.text = index == 3 ? "ARENA FINAL - BOSS FIGHT!" : $"CHECKPOINT {index} ASSOLIT!";
            }

            // Fade In
            float timer = 0f;
            while (timer < 0.3f)
            {
                timer += Time.deltaTime;
                checkpointBannerGroup.alpha = Mathf.Lerp(0f, 1f, timer / 0.3f);
                yield return null;
            }

            checkpointBannerGroup.alpha = 1f;
            yield return new WaitForSeconds(2.0f);

            // Fade Out
            timer = 0f;
            while (timer < 0.5f)
            {
                timer += Time.deltaTime;
                checkpointBannerGroup.alpha = Mathf.Lerp(1f, 0f, timer / 0.5f);
                yield return null;
            }

            checkpointBannerGroup.alpha = 0f;
            checkpointCoroutine = null;
        }
        #endregion
    }
}
