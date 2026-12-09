using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace ArenaSurvival
{
    /// <summary>
    /// Unified game shell state machine: Lobby (Title), Playing, Paused, and Ended (Victory/Game Over).
    /// </summary>
    public enum GameState
    {
        Lobby,
        Playing,
        Paused,
        Ended
    }

    /// <summary>
    /// Manages the complete game shell and survival HUD:
    /// - Lobby / Title screen with live city street backdrop, animated portraits, Best Record, and SFX slider
    /// - Live survival HUD (HP/EXP/Shield bars, survival clock + goal, kills, simultaneous weapon bar)
    /// - Pause menu (ESC/P or HUD button), Level-Up 3-card upgrade modal, and Victory / Game Over screens.
    /// </summary>
    public class HUDManager : MonoBehaviour
    {
        private const string BestTimePrefKey = "ArenaSurvival_BestTime";
        private const string BestKillsPrefKey = "ArenaSurvival_BestKills";
        private const string BestLevelPrefKey = "ArenaSurvival_BestLevel";
        private const string BestStageClearedPrefKey = "ArenaSurvival_BestStageCleared";

        // When true, Restart/Play Again jumps directly into gameplay without revisiting the Lobby.
        private static bool _skipLobbyOnNextLoad;

        [Header("Gameplay References")]
        [SerializeField] private PlayerController playerController;
        [SerializeField] private AutoWeapon autoWeapon;
        [SerializeField] private WaveSpawner waveSpawner;
        [SerializeField] private ExperienceManager experienceManager;

        [Header("Lobby / Title Screen")]
        [SerializeField] private GameObject lobbyPanelRoot;
        [SerializeField] private TMP_Text lobbySubtitleText;
        [SerializeField] private UnityEngine.UI.Button playButton;
        [SerializeField] private RectTransform playButtonRect;
        [SerializeField] private TMP_Text lobbyBestRecordText;
        [SerializeField] private TMP_Text lobbyPromptText;
        [SerializeField] private RectTransform lobbyHeroPortrait;
        [SerializeField] private RectTransform lobbyEnemyPortrait;
        [SerializeField] private UnityEngine.UI.Image lobbyHeroImage;
        [SerializeField] private UnityEngine.UI.Image lobbyEnemyImage;
        [SerializeField] private Sprite[] lobbyHeroAnimFrames;
        [SerializeField] private Sprite[] lobbyEnemyAnimFrames;
        [SerializeField] private UnityEngine.UI.Slider lobbyVolumeSlider;
        [SerializeField] private TMP_Text lobbyVolumeText;
        [SerializeField] private UnityEngine.UI.Slider lobbyBgmSlider;
        [SerializeField] private TMP_Text lobbyBgmText;
        [SerializeField] private List<UnityEngine.UI.Button> lobbyStageButtons = new();
        [SerializeField] private List<UnityEngine.UI.Image> lobbyStageBorders = new();

        [Header("Lobby Sub-Menus (Kỷ lục / Âm thanh / Hướng dẫn)")]
        [SerializeField] private UnityEngine.UI.Button lobbyRecordsButton;
        [SerializeField] private UnityEngine.UI.Button lobbyAudioButton;
        [SerializeField] private UnityEngine.UI.Button lobbyGuideButton;
        [SerializeField] private GameObject recordsModalRoot;
        [SerializeField] private TMP_Text recordsBestTimeText;
        [SerializeField] private TMP_Text recordsBestKillsText;
        [SerializeField] private TMP_Text recordsBestLevelText;
        [SerializeField] private TMP_Text recordsStageClearedText;
        [SerializeField] private UnityEngine.UI.Button recordsResetButton;
        [SerializeField] private UnityEngine.UI.Button recordsCloseButton;
        [SerializeField] private GameObject audioModalRoot;
        [SerializeField] private UnityEngine.UI.Button audioMuteButton;
        [SerializeField] private TMP_Text audioMuteButtonLabel;
        [SerializeField] private UnityEngine.UI.Button audioBgmToggleButton;
        [SerializeField] private TMP_Text audioBgmToggleButtonLabel;
        [SerializeField] private UnityEngine.UI.Button audioTestSfxButton;
        [SerializeField] private UnityEngine.UI.Button audioCloseButton;
        [SerializeField] private GameObject guideModalRoot;
        [SerializeField] private UnityEngine.UI.Button guideCloseButton;

        [Header("Boss Encounter HUD (Stage 3)")]
        [SerializeField] private GameObject bossHealthBarRoot;
        [SerializeField] private UnityEngine.UI.Image bossHealthFillImage;
        [SerializeField] private TMP_Text bossHealthText;
        [SerializeField] private GameObject bossWarningBannerRoot;
        [SerializeField] private TMP_Text bossWarningBannerText;

        [Header("Gameplay HUD Toggle List")]
        [Tooltip("HUD panels hidden while in Lobby and shown during Playing.")]
        [SerializeField] private List<GameObject> gameplayHudElements = new();

        [Header("Pause Menu")]
        [SerializeField] private UnityEngine.UI.Button hudPauseButton;
        [SerializeField] private GameObject pausePanelRoot;
        [SerializeField] private UnityEngine.UI.Button resumeButton;
        [SerializeField] private UnityEngine.UI.Button pauseRestartButton;
        [SerializeField] private UnityEngine.UI.Button pauseLobbyButton;
        [SerializeField] private UnityEngine.UI.Slider pauseVolumeSlider;
        [SerializeField] private TMP_Text pauseVolumeText;
        [SerializeField] private UnityEngine.UI.Slider pauseBgmSlider;
        [SerializeField] private TMP_Text pauseBgmText;

        [Header("Top HUD — Timer, Wave & Kills")]
        [SerializeField] private TMP_Text timerText;
        [SerializeField] private TMP_Text waveText;
        [SerializeField] private TMP_Text killCountText;

        [Header("Player Bars — HP, EXP & Shield")]
        [SerializeField] private UnityEngine.UI.Image healthFillImage;
        [SerializeField] private TMP_Text healthValueText;
        [SerializeField] private UnityEngine.UI.Image expFillImage;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private GameObject shieldStatusRoot;
        [SerializeField] private UnityEngine.UI.Image shieldFillImage;
        [SerializeField] private TMP_Text shieldTimerText;

        [Header("Level-Up Upgrade Panel")]
        [SerializeField] private GameObject upgradePanelRoot;
        [SerializeField] private TMP_Text levelUpHeaderText;
        [SerializeField] private List<UpgradeCardUI> upgradeCards = new();

        [Header("Weapon Loadout Bar (Simultaneous Active)")]
        [SerializeField] private List<UnityEngine.UI.Button> weaponSlotButtons = new();
        [SerializeField] private List<UnityEngine.UI.Image> weaponSlotBorders = new();
        [SerializeField] private List<TMP_Text> weaponSlotLabels = new();

        [Header("End-of-Run Panel (Game Over / Victory)")]
        [SerializeField] private GameObject gameOverPanelRoot;
        [SerializeField] private TMP_Text endTitleText;
        [SerializeField] private UnityEngine.UI.Image endAccentBar;
        [SerializeField] private TMP_Text finalTimeText;
        [SerializeField] private TMP_Text finalKillsText;
        [SerializeField] private TMP_Text finalLevelText;
        [SerializeField] private UnityEngine.UI.Button restartButton;
        [SerializeField] private TMP_Text restartButtonLabel;
        [SerializeField] private UnityEngine.UI.Button nextStageButton;
        [SerializeField] private UnityEngine.UI.Button endLobbyButton;

        [Header("Feedback Overlays & Smooth Bars")]
        [SerializeField] private UnityEngine.UI.Image screenFlashOverlay;
        [SerializeField] private UnityEngine.UI.Image transitionFadeOverlay;
        [SerializeField] private float barLerpSpeed = 10f;

        [Header("Optional Audio Hooks")]
        [SerializeField] private AudioSource uiAudioSource;
        [SerializeField] private AudioClip levelUpSfx;
        [SerializeField] private AudioClip gameOverSfx;

        private GameState _state = GameState.Playing;
        private int _killCount;
        private int _lastDisplayedSecond = -1;
        private float _targetHealthRatio = 1f;
        private float _targetExpRatio;
        private float _targetBossHealthRatio = 1f;
        private string _activeBossName = "VUA ZOMBIE TITAN";
        private float _bossWarningTimer;
        private float _lastKnownHealth = -1f;
        private float _flashAlpha;
        private Color _flashColor = Color.clear;
        private float _fadeAlpha;
        private bool _syncingSliders;
        private float _lastNonZeroVolume = 0.45f;

        private Vector2 _heroBasePos;
        private Vector2 _enemyBasePos;
        private Vector3 _playBtnBaseScale = Vector3.one;

        public GameState CurrentState => _state;

        private void Awake()
        {
            if (playerController == null) playerController = FindAnyObjectByType<PlayerController>();
            if (autoWeapon == null && playerController != null) autoWeapon = playerController.GetComponent<AutoWeapon>();
            if (autoWeapon == null) autoWeapon = FindAnyObjectByType<AutoWeapon>();
            if (waveSpawner == null) waveSpawner = FindAnyObjectByType<WaveSpawner>();
            if (experienceManager == null) experienceManager = FindAnyObjectByType<ExperienceManager>();

            if (upgradePanelRoot != null) upgradePanelRoot.SetActive(false);
            if (gameOverPanelRoot != null) gameOverPanelRoot.SetActive(false);
            if (pausePanelRoot != null) pausePanelRoot.SetActive(false);
            if (shieldStatusRoot != null) shieldStatusRoot.SetActive(false);
            if (bossHealthBarRoot != null) bossHealthBarRoot.SetActive(false);
            if (bossWarningBannerRoot != null) bossWarningBannerRoot.SetActive(false);
            if (nextStageButton != null) nextStageButton.gameObject.SetActive(false);
            CloseAllLobbySubModals();

            if (screenFlashOverlay != null)
            {
                screenFlashOverlay.color = new Color(0f, 0f, 0f, 0f);
                screenFlashOverlay.raycastTarget = false;
            }

            if (transitionFadeOverlay != null)
            {
                transitionFadeOverlay.color = new Color(ArenaPalette.FloorDeep.r, ArenaPalette.FloorDeep.g, ArenaPalette.FloorDeep.b, 0f);
                transitionFadeOverlay.raycastTarget = false;
            }

            if (lobbyHeroPortrait != null) _heroBasePos = lobbyHeroPortrait.anchoredPosition;
            if (lobbyEnemyPortrait != null) _enemyBasePos = lobbyEnemyPortrait.anchoredPosition;
            if (playButtonRect != null) _playBtnBaseScale = playButtonRect.localScale;

            WireButton(playButton, StartGameFromLobby);
            WireButton(lobbyRecordsButton, OpenRecordsModal);
            WireButton(lobbyAudioButton, OpenAudioModal);
            WireButton(lobbyGuideButton, OpenGuideModal);
            WireButton(recordsResetButton, ResetBestRecords);
            WireButton(recordsCloseButton, CloseLobbySubModalsWithClick);
            WireButton(audioMuteButton, ToggleAudioMute);
            WireButton(audioBgmToggleButton, ToggleBgmMute);
            WireButton(audioTestSfxButton, PlayTestAudioSfx);
            WireButton(audioCloseButton, CloseLobbySubModalsWithClick);
            WireButton(guideCloseButton, CloseLobbySubModalsWithClick);
            WireButton(hudPauseButton, TogglePause);
            WireButton(resumeButton, ResumeGame);
            WireButton(pauseRestartButton, RestartGame);
            WireButton(pauseLobbyButton, ReturnToLobby);
            WireButton(restartButton, RestartGame);
            WireButton(nextStageButton, AdvanceToNextStage);
            WireButton(endLobbyButton, ReturnToLobby);

            for (int i = 0; i < lobbyStageButtons.Count && i < StageSession.TotalStages; i++)
            {
                UnityEngine.UI.Button stageBtn = lobbyStageButtons[i];
                if (stageBtn == null) continue;
                int capturedIndex = i;
                stageBtn.onClick.AddListener(() => SelectLobbyStage(capturedIndex));
            }

            if (lobbyVolumeSlider != null) lobbyVolumeSlider.onValueChanged.AddListener(HandleVolumeSliderChanged);
            if (pauseVolumeSlider != null) pauseVolumeSlider.onValueChanged.AddListener(HandleVolumeSliderChanged);
            if (lobbyBgmSlider != null) lobbyBgmSlider.onValueChanged.AddListener(HandleBgmSliderChanged);
            if (pauseBgmSlider != null) pauseBgmSlider.onValueChanged.AddListener(HandleBgmSliderChanged);

            for (int i = 0; i < weaponSlotButtons.Count && i < AutoWeapon.WeaponCount; i++)
            {
                UnityEngine.UI.Button btn = weaponSlotButtons[i];
                if (btn != null) btn.enabled = false;
            }
        }

        private static void WireButton(UnityEngine.UI.Button button, UnityEngine.Events.UnityAction action)
        {
            if (button != null) button.onClick.AddListener(action);
        }

        private void OnEnable()
        {
            if (playerController != null)
            {
                playerController.OnHealthChanged += HandleHealthChanged;
                playerController.OnShieldChanged += HandleShieldChanged;
                playerController.OnPlayerDied += HandlePlayerDied;
            }

            if (autoWeapon != null)
            {
                autoWeapon.OnWeaponStateChanged += HandleWeaponStateChanged;
            }

            if (waveSpawner != null)
            {
                waveSpawner.OnVictoryReached += HandleVictoryReached;
                waveSpawner.OnBossWarningTriggered += HandleBossWarning;
            }

            BossController.OnBossSpawned += HandleBossSpawned;
            BossController.OnBossHealthChanged += HandleBossHealthChanged;
            BossController.OnBossDefeated += HandleBossDefeatedHud;

            if (experienceManager != null)
            {
                experienceManager.OnExpChanged += HandleExpChanged;
                experienceManager.OnLevelUpChoicesReady += HandleLevelUpChoicesReady;
                experienceManager.OnUpgradeApplied += HandleUpgradeApplied;
            }

            EnemyController.OnAnyEnemyKilled += HandleEnemyKilled;
        }

        private void OnDisable()
        {
            if (playerController != null)
            {
                playerController.OnHealthChanged -= HandleHealthChanged;
                playerController.OnShieldChanged -= HandleShieldChanged;
                playerController.OnPlayerDied -= HandlePlayerDied;
            }

            if (autoWeapon != null)
            {
                autoWeapon.OnWeaponStateChanged -= HandleWeaponStateChanged;
            }

            if (waveSpawner != null)
            {
                waveSpawner.OnVictoryReached -= HandleVictoryReached;
                waveSpawner.OnBossWarningTriggered -= HandleBossWarning;
            }

            BossController.OnBossSpawned -= HandleBossSpawned;
            BossController.OnBossHealthChanged -= HandleBossHealthChanged;
            BossController.OnBossDefeated -= HandleBossDefeatedHud;

            if (experienceManager != null)
            {
                experienceManager.OnExpChanged -= HandleExpChanged;
                experienceManager.OnLevelUpChoicesReady -= HandleLevelUpChoicesReady;
                experienceManager.OnUpgradeApplied -= HandleUpgradeApplied;
            }

            EnemyController.OnAnyEnemyKilled -= HandleEnemyKilled;
        }

        private void Start()
        {
            _killCount = 0;

            if (playerController != null)
            {
                HandleHealthChanged(playerController.CurrentHealth, playerController.MaxHealth);
            }

            if (experienceManager != null)
            {
                HandleExpChanged(experienceManager.CurrentExp, experienceManager.ExpToNextLevel, experienceManager.CurrentLevel);
            }

            SyncVolumeUI(SoundManager.Instance != null ? SoundManager.Instance.MasterSfxVolume : 0.45f);
            SyncBgmUI(
                SoundManager.Instance != null ? SoundManager.Instance.MasterBgmVolume : 0.35f,
                SoundManager.Instance == null || SoundManager.Instance.IsBgmEnabled);
            UpdateKillCountDisplay();
            UpdateSurvivalClock(forceUpdate: true);
            RefreshWeaponHotbar();
            RefreshLobbyBestRecord();
            RefreshLobbyStageSelection();

            bool startInLobby = lobbyPanelRoot != null && !_skipLobbyOnNextLoad;
            _skipLobbyOnNextLoad = false;

            if (startInLobby)
            {
                EnterLobbyState();
            }
            else
            {
                EnterPlayingState(withFade: true);
            }
        }

        private void EnterLobbyState()
        {
            _state = GameState.Lobby;
            Time.timeScale = 0f;
            SoundManager.Instance?.SetPausedDucking(true);
            SoundManager.Instance?.EnsureBgmPlaying();

            if (lobbyPanelRoot != null) lobbyPanelRoot.SetActive(true);
            CloseAllLobbySubModals();
            if (pausePanelRoot != null) pausePanelRoot.SetActive(false);
            if (gameOverPanelRoot != null) gameOverPanelRoot.SetActive(false);
            if (upgradePanelRoot != null) upgradePanelRoot.SetActive(false);
            SetGameplayHudVisible(false);

            TriggerTransitionFade(0.85f);
        }

        private void EnterPlayingState(bool withFade)
        {
            _state = GameState.Playing;
            Time.timeScale = 1f;
            SoundManager.Instance?.SetPausedDucking(false);
            SoundManager.Instance?.EnsureBgmPlaying();

            if (lobbyPanelRoot != null) lobbyPanelRoot.SetActive(false);
            CloseAllLobbySubModals();
            if (pausePanelRoot != null) pausePanelRoot.SetActive(false);
            SetGameplayHudVisible(true);

            if (withFade)
            {
                TriggerTransitionFade(0.75f);
            }
        }

        private void SetGameplayHudVisible(bool visible)
        {
            for (int i = 0; i < gameplayHudElements.Count; i++)
            {
                if (gameplayHudElements[i] != null)
                {
                    gameplayHudElements[i].SetActive(visible);
                }
            }
        }

        public void SelectLobbyStage(int stageIndex)
        {
            SoundManager.Instance?.PlayUiClick();
            StageSession.SelectedStageIndex = stageIndex;
            waveSpawner?.ApplyStage(stageIndex);
            RefreshLobbyStageSelection();
            UpdateSurvivalClock(forceUpdate: true);
        }

        private void RefreshLobbyStageSelection()
        {
            int selected = StageSession.SelectedStageIndex;

            for (int i = 0; i < lobbyStageBorders.Count && i < StageSession.TotalStages; i++)
            {
                if (lobbyStageBorders[i] == null) continue;
                StageDefinition def = waveSpawner != null ? waveSpawner.GetStageDefinition(i) : StageSession.CreateDefaultStages()[i];
                lobbyStageBorders[i].color = (i == selected)
                    ? def.accentColor
                    : new Color(0.16f, 0.22f, 0.32f, 0.90f);
            }

            if (lobbySubtitleText != null && waveSpawner != null)
            {
                StageDefinition active = waveSpawner.GetStageDefinition(selected);
                lobbySubtitleText.text = $"{active.stageCode}: {active.stageName}  |  {active.goalSubtitle}";
                lobbySubtitleText.color = active.accentColor;
            }
        }

        public void StartGameFromLobby()
        {
            if (_state != GameState.Lobby) return;
            CloseAllLobbySubModals();
            SoundManager.Instance?.PlayPowerup();
            EnterPlayingState(withFade: true);
        }

        private bool IsAnyLobbySubModalOpen =>
            (recordsModalRoot != null && recordsModalRoot.activeSelf) ||
            (audioModalRoot != null && audioModalRoot.activeSelf) ||
            (guideModalRoot != null && guideModalRoot.activeSelf);

        public void OpenRecordsModal()
        {
            if (_state != GameState.Lobby) return;
            CloseAllLobbySubModals();
            RefreshLobbyBestRecord();
            SoundManager.Instance?.PlayUiClick();
            if (recordsModalRoot != null) recordsModalRoot.SetActive(true);
        }

        public void OpenAudioModal()
        {
            if (_state != GameState.Lobby) return;
            CloseAllLobbySubModals();
            SyncVolumeUI(SoundManager.Instance != null ? SoundManager.Instance.MasterSfxVolume : 0.45f);
            SyncBgmUI(
                SoundManager.Instance != null ? SoundManager.Instance.MasterBgmVolume : 0.35f,
                SoundManager.Instance == null || SoundManager.Instance.IsBgmEnabled);
            SoundManager.Instance?.PlayUiClick();
            if (audioModalRoot != null) audioModalRoot.SetActive(true);
        }

        public void OpenGuideModal()
        {
            if (_state != GameState.Lobby) return;
            CloseAllLobbySubModals();
            SoundManager.Instance?.PlayUiClick();
            if (guideModalRoot != null) guideModalRoot.SetActive(true);
        }

        public void CloseLobbySubModalsWithClick()
        {
            SoundManager.Instance?.PlayUiClick();
            CloseAllLobbySubModals();
        }

        private void CloseAllLobbySubModals()
        {
            if (recordsModalRoot != null) recordsModalRoot.SetActive(false);
            if (audioModalRoot != null) audioModalRoot.SetActive(false);
            if (guideModalRoot != null) guideModalRoot.SetActive(false);
        }

        public void ResetBestRecords()
        {
            PlayerPrefs.SetInt(BestTimePrefKey, 0);
            PlayerPrefs.SetInt(BestKillsPrefKey, 0);
            PlayerPrefs.SetInt(BestLevelPrefKey, 1);
            PlayerPrefs.SetInt(BestStageClearedPrefKey, 0);
            PlayerPrefs.Save();
            SoundManager.Instance?.PlayUiClick();
            RefreshLobbyBestRecord();
        }

        public void ToggleAudioMute()
        {
            float current = SoundManager.Instance != null ? SoundManager.Instance.MasterSfxVolume : 0.45f;
            float next = current > 0.005f ? 0f : Mathf.Max(0.25f, _lastNonZeroVolume);
            SoundManager.Instance?.SetMasterVolume(next);
            SyncVolumeUI(next);
            if (next > 0.005f) SoundManager.Instance?.PlayUiClick();
        }

        public void ToggleBgmMute()
        {
            if (SoundManager.Instance == null) return;
            bool nowEnabled = SoundManager.Instance.ToggleBgmEnabled();
            if (nowEnabled && SoundManager.Instance.MasterBgmVolume <= 0.005f)
            {
                SoundManager.Instance.SetBgmVolume(0.35f);
            }

            SyncBgmUI(SoundManager.Instance.MasterBgmVolume, SoundManager.Instance.IsBgmEnabled);
            SoundManager.Instance.PlayUiClick();
        }

        public void PlayTestAudioSfx()
        {
            SoundManager.Instance?.PlayPowerup();
        }

        public void TogglePause()
        {
            if (_state == GameState.Playing)
            {
                if (experienceManager != null && experienceManager.IsChoosingUpgrade) return;
                PauseGame();
            }
            else if (_state == GameState.Paused)
            {
                ResumeGame();
            }
        }

        public void PauseGame()
        {
            if (_state != GameState.Playing) return;
            _state = GameState.Paused;
            Time.timeScale = 0f;
            SoundManager.Instance?.SetPausedDucking(true);
            SoundManager.Instance?.PlayUiClick();
            if (pausePanelRoot != null) pausePanelRoot.SetActive(true);
        }

        public void ResumeGame()
        {
            if (_state != GameState.Paused) return;
            _state = GameState.Playing;
            Time.timeScale = 1f;
            SoundManager.Instance?.SetPausedDucking(false);
            SoundManager.Instance?.PlayUiClick();
            if (pausePanelRoot != null) pausePanelRoot.SetActive(false);
        }

        private void HandleVolumeSliderChanged(float value)
        {
            if (_syncingSliders) return;
            SoundManager.Instance?.SetMasterVolume(value);
            SyncVolumeUI(value);
        }

        private void HandleBgmSliderChanged(float value)
        {
            if (_syncingSliders) return;
            SoundManager.Instance?.SetBgmVolume(value);
            SyncBgmUI(value, SoundManager.Instance == null || SoundManager.Instance.IsBgmEnabled);
        }

        private void SyncVolumeUI(float value)
        {
            _syncingSliders = true;
            if (value > 0.01f) _lastNonZeroVolume = value;
            if (lobbyVolumeSlider != null) lobbyVolumeSlider.value = value;
            if (pauseVolumeSlider != null) pauseVolumeSlider.value = value;

            string pct = $"HIỆU ỨNG  {Mathf.RoundToInt(value * 100f)}%";
            if (lobbyVolumeText != null) lobbyVolumeText.text = pct;
            if (pauseVolumeText != null) pauseVolumeText.text = pct;
            if (audioMuteButtonLabel != null)
            {
                audioMuteButtonLabel.text = value <= 0.005f ? "BẬT HIỆU ỨNG" : "TẮT HIỆU ỨNG";
            }
            _syncingSliders = false;
        }

        private void SyncBgmUI(float value, bool enabled)
        {
            _syncingSliders = true;
            float displayVal = enabled ? value : 0f;
            if (lobbyBgmSlider != null) lobbyBgmSlider.value = value;
            if (pauseBgmSlider != null) pauseBgmSlider.value = value;

            string pct = enabled ? $"NHẠC NỀN  {Mathf.RoundToInt(displayVal * 100f)}%" : "NHẠC NỀN  TẮT";
            if (lobbyBgmText != null) lobbyBgmText.text = pct;
            if (pauseBgmText != null) pauseBgmText.text = pct;
            if (audioBgmToggleButtonLabel != null)
            {
                audioBgmToggleButtonLabel.text = enabled ? "TẮT NHẠC NỀN" : "BẬT NHẠC NỀN";
            }
            _syncingSliders = false;
        }

        private void RefreshLobbyBestRecord()
        {
            int bestSec = PlayerPrefs.GetInt(BestTimePrefKey, 0);
            int bestKills = PlayerPrefs.GetInt(BestKillsPrefKey, 0);
            int bestLevel = Mathf.Max(1, PlayerPrefs.GetInt(BestLevelPrefKey, 1));
            int clearedStage = PlayerPrefs.GetInt(BestStageClearedPrefKey, 0);

            if (lobbyBestRecordText != null)
            {
                lobbyBestRecordText.text = $"KỶ LỤC  {FormatTime(bestSec)}    |    HẠ GỤC TỐT NHẤT  {bestKills}";
            }

            if (recordsBestTimeText != null) recordsBestTimeText.text = FormatTime(bestSec);
            if (recordsBestKillsText != null) recordsBestKillsText.text = $"{bestKills} ZOMBIE";
            if (recordsBestLevelText != null) recordsBestLevelText.text = $"CẤP {bestLevel}";
            if (recordsStageClearedText != null)
            {
                recordsStageClearedText.text = clearedStage switch
                {
                    >= 3 => "ĐÃ PHÁ ĐẢO (HẠ BOSS!)",
                    2 => "ĐÃ VƯỢT MÀN 2",
                    1 => "ĐÃ VƯỢT MÀN 1",
                    _ => "CHƯA VƯỢT MÀN"
                };
            }
        }

        private void SaveBestRecords(int survivedSeconds, int kills, int level, int clearedStageNumber)
        {
            int prevTime = PlayerPrefs.GetInt(BestTimePrefKey, 0);
            int prevKills = PlayerPrefs.GetInt(BestKillsPrefKey, 0);
            int prevLevel = PlayerPrefs.GetInt(BestLevelPrefKey, 1);
            int prevStage = PlayerPrefs.GetInt(BestStageClearedPrefKey, 0);

            if (survivedSeconds > prevTime) PlayerPrefs.SetInt(BestTimePrefKey, survivedSeconds);
            if (kills > prevKills) PlayerPrefs.SetInt(BestKillsPrefKey, kills);
            if (level > prevLevel) PlayerPrefs.SetInt(BestLevelPrefKey, level);
            if (clearedStageNumber > prevStage) PlayerPrefs.SetInt(BestStageClearedPrefKey, clearedStageNumber);
            PlayerPrefs.Save();
        }

        private void TriggerTransitionFade(float startAlpha)
        {
            if (transitionFadeOverlay == null) return;
            _fadeAlpha = startAlpha;
            transitionFadeOverlay.color = new Color(ArenaPalette.FloorDeep.r, ArenaPalette.FloorDeep.g, ArenaPalette.FloorDeep.b, _fadeAlpha);
        }

        private void Update()
        {
            float unscaledDt = Time.unscaledDeltaTime;

            // Smooth fade-out transition on state entry (0.3s unscaled)
            if (transitionFadeOverlay != null && _fadeAlpha > 0f)
            {
                _fadeAlpha = Mathf.MoveTowards(_fadeAlpha, 0f, unscaledDt * 2.8f);
                transitionFadeOverlay.color = new Color(ArenaPalette.FloorDeep.r, ArenaPalette.FloorDeep.g, ArenaPalette.FloorDeep.b, _fadeAlpha);
            }

            if (screenFlashOverlay != null && _flashAlpha > 0f)
            {
                _flashAlpha = Mathf.MoveTowards(_flashAlpha, 0f, unscaledDt * 1.8f);
                screenFlashOverlay.color = new Color(_flashColor.r, _flashColor.g, _flashColor.b, _flashAlpha);
            }

            if (_state == GameState.Lobby)
            {
                AnimateLobby(Time.unscaledTime);
                if (IsAnyLobbySubModalOpen)
                {
                    if (IsPauseKeyPressed())
                    {
                        CloseLobbySubModalsWithClick();
                    }
                    return;
                }

                if (IsConfirmKeyPressed())
                {
                    StartGameFromLobby();
                }
                return;
            }

            if (IsPauseKeyPressed() && (_state == GameState.Playing || _state == GameState.Paused))
            {
                TogglePause();
            }

            if (healthFillImage != null)
            {
                healthFillImage.fillAmount = Mathf.Lerp(healthFillImage.fillAmount, _targetHealthRatio, unscaledDt * barLerpSpeed);
            }

            if (expFillImage != null)
            {
                expFillImage.fillAmount = Mathf.Lerp(expFillImage.fillAmount, _targetExpRatio, unscaledDt * barLerpSpeed);
            }

            if (bossHealthFillImage != null && bossHealthBarRoot != null && bossHealthBarRoot.activeSelf)
            {
                bossHealthFillImage.fillAmount = Mathf.Lerp(bossHealthFillImage.fillAmount, _targetBossHealthRatio, unscaledDt * barLerpSpeed);
            }

            if (_bossWarningTimer > 0f)
            {
                _bossWarningTimer -= unscaledDt;
                if (_bossWarningTimer <= 0f && bossWarningBannerRoot != null)
                {
                    bossWarningBannerRoot.SetActive(false);
                }
            }

            if (_state != GameState.Playing)
            {
                return;
            }

            UpdateSurvivalClock(forceUpdate: false);
        }

        private void AnimateLobby(float t)
        {
            if (lobbyHeroPortrait != null)
            {
                lobbyHeroPortrait.anchoredPosition = _heroBasePos + new Vector2(0f, Mathf.Sin(t * 2.4f) * 12f);
            }

            if (lobbyEnemyPortrait != null)
            {
                lobbyEnemyPortrait.anchoredPosition = _enemyBasePos + new Vector2(0f, Mathf.Sin(t * 2.4f + 1.8f) * 10f);
            }

            if (lobbyHeroImage != null && lobbyHeroAnimFrames != null && lobbyHeroAnimFrames.Length > 0)
            {
                int idx = Mathf.FloorToInt(t * 6.5f) % lobbyHeroAnimFrames.Length;
                if (lobbyHeroAnimFrames[idx] != null) lobbyHeroImage.sprite = lobbyHeroAnimFrames[idx];
            }

            if (lobbyEnemyImage != null && lobbyEnemyAnimFrames != null && lobbyEnemyAnimFrames.Length > 0)
            {
                int idx = Mathf.FloorToInt(t * 5.2f) % lobbyEnemyAnimFrames.Length;
                if (lobbyEnemyAnimFrames[idx] != null) lobbyEnemyImage.sprite = lobbyEnemyAnimFrames[idx];
            }

            if (playButtonRect != null)
            {
                float pulse = 1f + Mathf.Sin(t * 3.8f) * 0.032f;
                playButtonRect.localScale = _playBtnBaseScale * pulse;
            }

            if (lobbyPromptText != null)
            {
                float alpha = Mathf.Lerp(0.48f, 1.0f, 0.5f + 0.5f * Mathf.Sin(t * 3.9f));
                Color c = lobbyPromptText.color;
                lobbyPromptText.color = new Color(c.r, c.g, c.b, alpha);
            }
        }

        private static bool IsConfirmKeyPressed()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            return kb != null && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame);
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space);
#else
            return false;
#endif
        }

        private static bool IsPauseKeyPressed()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            return kb != null && (kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame);
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P);
#else
            return false;
#endif
        }

        private void UpdateSurvivalClock(bool forceUpdate)
        {
            float elapsed = waveSpawner != null ? waveSpawner.ElapsedTime : 0f;
            int totalSeconds = Mathf.FloorToInt(elapsed);

            if (forceUpdate || totalSeconds != _lastDisplayedSecond)
            {
                _lastDisplayedSecond = totalSeconds;
                if (timerText != null)
                {
                    timerText.text = FormatTime(totalSeconds);
                }

                if (waveText != null && waveSpawner != null)
                {
                    StageDefinition stage = waveSpawner.ActiveStage;
                    string code = stage != null ? stage.stageCode : "MÀN 1";
                    if (waveSpawner.IsBossActive)
                    {
                        waveText.text = $"{code}  |  HẠ GỤC BOSS!";
                    }
                    else if (waveSpawner.IsBossStage)
                    {
                        int rem = Mathf.Max(0, Mathf.CeilToInt(waveSpawner.WinSurvivalSeconds - elapsed));
                        waveText.text = $"{code}  |  BOSS SAU {FormatTime(rem)}";
                    }
                    else
                    {
                        int goalSec = Mathf.RoundToInt(waveSpawner.WinSurvivalSeconds);
                        waveText.text = $"{code}  |  MỤC TIÊU {FormatTime(goalSec)}";
                    }
                }
            }
        }

        private void HandleBossWarning(string bossName)
        {
            TriggerScreenFlash(ArenaPalette.DangerRed, 0.35f);
            _bossWarningTimer = 2.8f;

            if (bossWarningBannerText != null)
            {
                bossWarningBannerText.text = $"CẢNH BÁO: {bossName} ĐÃ XUẤT HIỆN!";
            }

            if (bossWarningBannerRoot != null)
            {
                bossWarningBannerRoot.SetActive(true);
            }

            UpdateSurvivalClock(forceUpdate: true);
        }

        private void HandleBossSpawned(string bossName, float currentHp, float maxHp)
        {
            _activeBossName = string.IsNullOrEmpty(bossName) ? "VUA ZOMBIE TITAN" : bossName;
            _targetBossHealthRatio = maxHp > 0f ? Mathf.Clamp01(currentHp / maxHp) : 1f;
            if (bossHealthFillImage != null) bossHealthFillImage.fillAmount = _targetBossHealthRatio;
            if (bossHealthText != null) bossHealthText.text = $"{_activeBossName}   {Mathf.CeilToInt(currentHp)} / {Mathf.CeilToInt(maxHp)}";
            if (bossHealthBarRoot != null) bossHealthBarRoot.SetActive(true);
        }

        private void HandleBossHealthChanged(float currentHp, float maxHp)
        {
            _targetBossHealthRatio = maxHp > 0f ? Mathf.Clamp01(currentHp / maxHp) : 0f;
            if (bossHealthText != null)
            {
                bossHealthText.text = $"{_activeBossName}   {Mathf.CeilToInt(currentHp)} / {Mathf.CeilToInt(maxHp)}";
            }
        }

        private void HandleBossDefeatedHud()
        {
            if (bossHealthBarRoot != null) bossHealthBarRoot.SetActive(false);
            if (bossWarningBannerRoot != null) bossWarningBannerRoot.SetActive(false);
        }

        private void HandleHealthChanged(float currentHealth, float maxHealth)
        {
            _targetHealthRatio = maxHealth > 0f ? Mathf.Clamp01(currentHealth / maxHealth) : 0f;

            if (_lastKnownHealth < 0f && healthFillImage != null)
            {
                healthFillImage.fillAmount = _targetHealthRatio;
            }
            else if (currentHealth < _lastKnownHealth)
            {
                TriggerScreenFlash(ArenaPalette.DangerRed, 0.28f);
            }

            _lastKnownHealth = currentHealth;

            if (healthValueText != null)
            {
                healthValueText.text = $"{Mathf.CeilToInt(currentHealth)} / {Mathf.CeilToInt(maxHealth)}";
            }
        }

        private void HandleExpChanged(int currentExp, int expToNextLevel, int currentLevel)
        {
            _targetExpRatio = expToNextLevel > 0 ? Mathf.Clamp01((float)currentExp / expToNextLevel) : 0f;

            if (levelText != null)
            {
                levelText.text = $"CẤP {currentLevel}";
            }
        }

        private void HandleShieldChanged(float remaining, float maxDuration)
        {
            bool active = remaining > 0.01f && _state == GameState.Playing;
            if (shieldStatusRoot != null && shieldStatusRoot.activeSelf != active)
            {
                shieldStatusRoot.SetActive(active);
            }

            if (!active) return;

            if (shieldFillImage != null)
            {
                shieldFillImage.fillAmount = maxDuration > 0f ? Mathf.Clamp01(remaining / maxDuration) : 0f;
            }

            if (shieldTimerText != null)
            {
                shieldTimerText.text = $"KHIÊN  {remaining:F1}s";
            }
        }

        private void TriggerScreenFlash(Color color, float alpha)
        {
            if (screenFlashOverlay == null) return;
            _flashColor = color;
            _flashAlpha = alpha;
            screenFlashOverlay.color = new Color(color.r, color.g, color.b, alpha);
        }

        private void HandleEnemyKilled(EnemyController _)
        {
            _killCount++;
            UpdateKillCountDisplay();
        }

        private void UpdateKillCountDisplay()
        {
            if (killCountText != null)
            {
                killCountText.text = $"HẠ GỤC  {_killCount}";
            }
        }

        private void HandleLevelUpChoicesReady(int newLevel, List<UpgradeData> choices)
        {
            if (_state != GameState.Playing || upgradePanelRoot == null)
            {
                return;
            }

            if (levelUpHeaderText != null)
            {
                levelUpHeaderText.text = $"LÊN CẤP {newLevel} — CHỌN NÂNG CẤP";
            }

            for (int i = 0; i < upgradeCards.Count; i++)
            {
                UpgradeCardUI card = upgradeCards[i];
                if (card == null) continue;

                if (choices != null && i < choices.Count)
                {
                    card.Setup(choices[i], HandleCardSelected);
                }
                else
                {
                    card.Hide();
                }
            }

            upgradePanelRoot.SetActive(true);
            TriggerScreenFlash(ArenaPalette.LevelUpGold, 0.25f);

            if (uiAudioSource != null && levelUpSfx != null)
            {
                uiAudioSource.PlayOneShot(levelUpSfx);
            }
        }

        private void HandleCardSelected(UpgradeData selectedUpgrade)
        {
            experienceManager?.SelectUpgrade(selectedUpgrade);
        }

        private void HandleUpgradeApplied(UpgradeData _)
        {
            if (upgradePanelRoot != null && (experienceManager == null || !experienceManager.IsChoosingUpgrade))
            {
                upgradePanelRoot.SetActive(false);
            }
        }

        private void HandleWeaponStateChanged(WeaponType _, int __)
        {
            RefreshWeaponHotbar();
        }

        private void RefreshWeaponHotbar()
        {
            if (autoWeapon == null || weaponSlotLabels.Count == 0) return;

            for (int i = 0; i < weaponSlotLabels.Count && i < AutoWeapon.WeaponCount; i++)
            {
                WeaponType type = (WeaponType)i;
                bool unlocked = autoWeapon.IsWeaponUnlocked(type);
                int tier = autoWeapon.GetWeaponTier(type);
                Color accent = AutoWeapon.GetWeaponAccentColor(type);

                if (weaponSlotLabels[i] != null)
                {
                    string name = AutoWeapon.GetWeaponDisplayName(type);
                    weaponSlotLabels[i].text = unlocked
                        ? $"{name}\nHOẠT ĐỘNG  C{tier}"
                        : $"{name}\nCHƯA MỞ";
                    weaponSlotLabels[i].color = unlocked
                        ? Color.white
                        : new Color(0.42f, 0.48f, 0.58f, 0.85f);
                }

                if (weaponSlotBorders.Count > i && weaponSlotBorders[i] != null)
                {
                    weaponSlotBorders[i].color = unlocked
                        ? accent
                        : new Color(0.14f, 0.19f, 0.28f, 0.85f);
                }
            }
        }

        private void HandlePlayerDied()
        {
            ShowEndScreen(isVictory: false);
        }

        private void HandleVictoryReached()
        {
            if (playerController != null)
            {
                VFXManager.Instance?.PlayLevelUpBurst(playerController.transform.position);
            }

            TriggerScreenFlash(ArenaPalette.LevelUpGold, 0.35f);
            SoundManager.Instance?.PlayVictory();
            ShowEndScreen(isVictory: true);
        }

        private void ShowEndScreen(bool isVictory)
        {
            if (_state == GameState.Ended)
            {
                return;
            }

            _state = GameState.Ended;
            Time.timeScale = 0f;
            SoundManager.Instance?.SetPausedDucking(false);

            if (upgradePanelRoot != null) upgradePanelRoot.SetActive(false);
            if (pausePanelRoot != null) pausePanelRoot.SetActive(false);
            if (shieldStatusRoot != null) shieldStatusRoot.SetActive(false);
            if (bossHealthBarRoot != null) bossHealthBarRoot.SetActive(false);
            if (bossWarningBannerRoot != null) bossWarningBannerRoot.SetActive(false);

            bool hasNextStage = isVictory && StageSession.HasNextStage;
            int stageNumber = StageSession.SelectedStageIndex + 1;
            Color headerColor = isVictory ? ArenaPalette.LevelUpGold : ArenaPalette.DangerRed;

            if (endTitleText != null)
            {
                if (!isVictory) endTitleText.text = "THẤT BẠI";
                else if (hasNextStage) endTitleText.text = $"QUA MÀN {stageNumber}!";
                else endTitleText.text = "CHIẾN THẮNG! ĐÃ HẠ BOSS!";
                endTitleText.color = headerColor;
            }

            if (endAccentBar != null)
            {
                endAccentBar.color = headerColor;
            }

            if (nextStageButton != null)
            {
                nextStageButton.gameObject.SetActive(hasNextStage);
            }

            if (restartButtonLabel != null)
            {
                restartButtonLabel.text = "CHƠI LẠI";
            }

            int totalSeconds = Mathf.FloorToInt(waveSpawner != null ? waveSpawner.ElapsedTime : 0f);
            int level = experienceManager != null ? experienceManager.CurrentLevel : 1;
            SaveBestRecords(totalSeconds, _killCount, level, isVictory ? stageNumber : 0);

            if (finalTimeText != null)
            {
                finalTimeText.text = isVictory
                    ? $"HOÀN THÀNH MÀN {stageNumber}   {FormatTime(totalSeconds)}"
                    : $"SINH TỒN MÀN {stageNumber}   {FormatTime(totalSeconds)}";
            }
            if (finalKillsText != null) finalKillsText.text = $"ZOMBIE ĐÃ HẠ   {_killCount}";
            if (finalLevelText != null) finalLevelText.text = $"CẤP ĐỘ ĐẠT ĐƯỢC   {level}";

            if (gameOverPanelRoot != null)
            {
                gameOverPanelRoot.SetActive(true);
            }

            if (!isVictory && uiAudioSource != null && gameOverSfx != null)
            {
                uiAudioSource.PlayOneShot(gameOverSfx);
            }
        }

        /// <summary>
        /// Advances directly to the next stage (Stage 1 -> Stage 2 -> Stage 3 Boss).
        /// </summary>
        public void AdvanceToNextStage()
        {
            SoundManager.Instance?.PlayPowerup();
            StageSession.SelectedStageIndex = Mathf.Min(StageSession.TotalStages - 1, StageSession.SelectedStageIndex + 1);
            _skipLobbyOnNextLoad = true;
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        /// <summary>
        /// Immediately starts a fresh match, skipping the Lobby screen.
        /// </summary>
        public void RestartGame()
        {
            SoundManager.Instance?.PlayUiClick();
            _skipLobbyOnNextLoad = true;
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        /// <summary>
        /// Reloads the scene cleanly and returns to the Lobby / Title screen.
        /// </summary>
        public void ReturnToLobby()
        {
            SoundManager.Instance?.PlayUiClick();
            _skipLobbyOnNextLoad = false;
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private static string FormatTime(int totalSeconds)
        {
            int minutes = totalSeconds / 60;
            int seconds = totalSeconds % 60;
            return $"{minutes:00}:{seconds:00}";
        }
    }
}
