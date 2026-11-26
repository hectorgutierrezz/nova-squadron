using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Starfox.Core;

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
            GameEvents.OnShieldChanged -= UpdateShield;
            GameEvents.OnLivesChanged -= UpdateLives;
            GameEvents.OnBombsChanged -= UpdateBombs;
            GameEvents.OnLaserLevelChanged -= UpdateLaserLevel;
            GameEvents.OnPlayerDamaged -= TriggerDamageFlash;
            GameEvents.OnCheckpointReached -= ShowCheckpointNotification;
            GameEvents.OnBossSpawned -= ShowBossBar;
            GameEvents.OnBossHealthChanged -= UpdateBossHealth;
            GameEvents.OnBossDefeated -= HideBossBar;
        }

        private void Start()
        {
            // Sincronitza valors inicials des de GameManager si existeix
            if (GameManager.Instance != null)
            {
                UpdateLives(GameManager.Instance.CurrentLives);
            }
        }

        private void Update()
        {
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
                shieldSlider.value = currentShieldRatio;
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

            // Parpelleig crític si l'escut està a < 25%
            if (currentShieldRatio > 0f && currentShieldRatio <= 0.25f)
            {
                float flash = Mathf.PingPong(Time.unscaledTime * 4f, 1f);
                shieldColor = Color.Lerp(shieldColor, Color.white, flash * 0.7f);
            }

            if (shieldFillImage != null)
            {
                shieldFillImage.color = shieldColor;
            }

            if (shieldPercentText != null)
            {
                shieldPercentText.text = $"{Mathf.CeilToInt(currentShieldRatio * 100f)}%";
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
                    laserLevelText.text = "LASER: SINGLE";
                    laserLevelText.color = Color.cyan;
                    break;
                case 2:
                    laserLevelText.text = "LASER: TWIN";
                    laserLevelText.color = Color.green;
                    break;
                case 3:
                    laserLevelText.text = "LASER: HYPER";
                    laserLevelText.color = new Color(1f, 0.4f, 0f);
                    break;
                default:
                    laserLevelText.text = $"LASER: LVL {level}";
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
                bossHealthSlider.value = 1f;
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
                bossHealthSlider.value = currentBossHealthRatio;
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

        private IEnumerator FadeOutBossBarRoutine()
        {
            yield return new WaitForSeconds(1.5f);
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
            // Si el jugador retrocedeix / reapareix abans de l'arena (tecles 0-2 o respawn CP2), amagar la barra del Boss
            if (index < 3 && isBossActive)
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
