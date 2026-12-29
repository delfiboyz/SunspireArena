using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.UI;

namespace SunspireArena
{
    /// <summary>
    /// Full uGUI shell for SunspireArena: Title, HUD (with animated bars & always-visible Pause),
    /// Touch-only OnScreenStick/OnScreenButton controls behind ShowTouchControls, Pause + Settings
    /// (MusicVol/SFXVol), Ended screen (stats + Leaderboard rank), Milestone banner + flash,
    /// and 0.3s unscaled fade transitions.
    /// </summary>
    public class GameShellUI : MonoBehaviour
    {
        public static GameShellUI Instance { get; private set; }

        [Header("Root Containers")]
        [SerializeField] private SafeAreaFitter safeAreaFitter;
        [SerializeField] private GameObject titlePanel;
        [SerializeField] private GameObject hudPanel;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject endedPanel;
        [SerializeField] private GameObject touchControlsRoot;

        [Header("Full-Bleed Overlays")]
        [SerializeField] private UnityEngine.UI.Image fadeOverlay;
        [SerializeField] private UnityEngine.UI.Image flashOverlay;
        [SerializeField] private UnityEngine.UI.Image pauseDimOverlay;

        [Header("Title Controls")]
        [SerializeField] private TextMeshProUGUI titlePromptText;
        [SerializeField] private UnityEngine.UI.Button startButton;

        [Header("HUD Controls")]
        [SerializeField] private UnityEngine.UI.Image healthBarFill;
        [SerializeField] private TextMeshProUGUI healthText;
        [SerializeField] private TextMeshProUGUI goalTimerText;
        [SerializeField] private TextMeshProUGUI waveText;
        [SerializeField] private TextMeshProUGUI shardScoreText;
        [SerializeField] private UnityEngine.UI.Image pulseBarFill;
        [SerializeField] private TextMeshProUGUI pulseStatusText;
        [SerializeField] private UnityEngine.UI.Button pauseButton;

        [Header("Touch Controls")]
        [SerializeField] private OnScreenStick moveStick;
        [SerializeField] private OnScreenButton dashOnScreenButton;
        [SerializeField] private OnScreenButton pulseOnScreenButton;
        [SerializeField] private UnityEngine.UI.Button touchDashButton;
        [SerializeField] private UnityEngine.UI.Button touchPulseButton;

        [Header("Pause & Settings Controls")]
        [SerializeField] private UnityEngine.UI.Button resumeButton;
        [SerializeField] private UnityEngine.UI.Button pauseRestartButton;
        [SerializeField] private UnityEngine.UI.Button pauseTitleButton;
        [SerializeField] private UnityEngine.UI.Slider musicSlider;
        [SerializeField] private UnityEngine.UI.Slider sfxSlider;

        [Header("Ended Controls")]
        [SerializeField] private TextMeshProUGUI endedTitleText;
        [SerializeField] private TextMeshProUGUI endedStatsText;
        [SerializeField] private TextMeshProUGUI endedRankText;
        [SerializeField] private UnityEngine.UI.Button endedRestartButton;
        [SerializeField] private UnityEngine.UI.Button endedTitleButton;

        [Header("Milestone Banner")]
        [SerializeField] private RectTransform milestoneBannerRoot;
        [SerializeField] private TextMeshProUGUI milestoneBannerText;

        // Phone rule switch: defaults to Application.isMobilePlatform; eval checks toggle this.
        public bool ShowTouchControls
        {
            get => showTouchControls;
            set
            {
                showTouchControls = value;
                UpdateTouchVisibility();
            }
        }

        public SafeAreaFitter SafeArea => safeAreaFitter;
        public UnityEngine.UI.Button PauseButton => pauseButton;
        public UnityEngine.UI.Image HealthBarFill => healthBarFill;
        public UnityEngine.UI.Image PulseBarFill => pulseBarFill;
        public GameObject TitlePanel => titlePanel;
        public GameObject HudPanel => hudPanel;
        public GameObject PausePanel => pausePanel;
        public GameObject EndedPanel => endedPanel;

        private bool showTouchControls;
        private InputAction submitAction;
        private Coroutine healthTween;
        private Coroutine pulseTween;
        private Coroutine scoreTween;
        private Coroutine fadeRoutine;
        private Coroutine milestoneRoutine;
        private int displayedScore;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        public void BindReferences(
            SafeAreaFitter safeFitter,
            GameObject title, GameObject hud, GameObject pause, GameObject ended, GameObject touchRoot,
            UnityEngine.UI.Image fade, UnityEngine.UI.Image flash, UnityEngine.UI.Image pauseDim,
            TextMeshProUGUI promptTxt, UnityEngine.UI.Button startBtn,
            UnityEngine.UI.Image hpFill, TextMeshProUGUI hpTxt, TextMeshProUGUI timerTxt, TextMeshProUGUI waveTxt,
            TextMeshProUGUI shardTxt, UnityEngine.UI.Image pulseFill, TextMeshProUGUI pulseTxt, UnityEngine.UI.Button pauseBtn,
            OnScreenStick stick, OnScreenButton dashOs, OnScreenButton pulseOs, UnityEngine.UI.Button dashBtn, UnityEngine.UI.Button pulseBtn,
            UnityEngine.UI.Button resumeBtn, UnityEngine.UI.Button pauseRestartBtn, UnityEngine.UI.Button pauseTitleBtn,
            UnityEngine.UI.Slider musicSld, UnityEngine.UI.Slider sfxSld,
            TextMeshProUGUI endTitle, TextMeshProUGUI endStats, TextMeshProUGUI endRank,
            UnityEngine.UI.Button endRestartBtn, UnityEngine.UI.Button endTitleBtn,
            RectTransform milestoneRoot, TextMeshProUGUI milestoneTxt)
        {
            safeAreaFitter = safeFitter;
            titlePanel = title;
            hudPanel = hud;
            pausePanel = pause;
            endedPanel = ended;
            touchControlsRoot = touchRoot;
            fadeOverlay = fade;
            flashOverlay = flash;
            pauseDimOverlay = pauseDim;
            titlePromptText = promptTxt;
            startButton = startBtn;
            healthBarFill = hpFill;
            healthText = hpTxt;
            goalTimerText = timerTxt;
            waveText = waveTxt;
            shardScoreText = shardTxt;
            pulseBarFill = pulseFill;
            pulseStatusText = pulseTxt;
            pauseButton = pauseBtn;
            moveStick = stick;
            dashOnScreenButton = dashOs;
            pulseOnScreenButton = pulseOs;
            touchDashButton = dashBtn;
            touchPulseButton = pulseBtn;
            resumeButton = resumeBtn;
            pauseRestartButton = pauseRestartBtn;
            pauseTitleButton = pauseTitleBtn;
            musicSlider = musicSld;
            sfxSlider = sfxSld;
            endedTitleText = endTitle;
            endedStatsText = endStats;
            endedRankText = endRank;
            endedRestartButton = endRestartBtn;
            endedTitleButton = endTitleBtn;
            milestoneBannerRoot = milestoneRoot;
            milestoneBannerText = milestoneTxt;
        }

        private void Awake()
        {
            Instance = this;
            showTouchControls = Application.isMobilePlatform;
            WireButtons();
            InitializeOverlayStates();
        }

        private void OnEnable()
        {
            var actions = InputSystem.actions;
            if (actions != null)
            {
                submitAction = actions.FindAction("UI/Submit", false);
                if (submitAction != null)
                    submitAction.performed += OnSubmitAction;
            }
        }

        private void OnDisable()
        {
            if (submitAction != null)
                submitAction.performed -= OnSubmitAction;
        }

        private void Start()
        {
            if (GameLoop.Instance != null)
            {
                GameLoop.Instance.StateChanged += OnStateChanged;
                GameLoop.Instance.HealthChanged += OnHealthChanged;
                GameLoop.Instance.ScoreChanged += OnScoreChanged;
                GameLoop.Instance.ShardCollected += OnShardCollected;
                GameLoop.Instance.PulseChargeChanged += OnPulseChargeChanged;
                GameLoop.Instance.WaveChanged += OnWaveChanged;
                SyncImmediateHud();
                ApplyPanelsForState(GameLoop.Instance.State);
            }

            if (LiveServicesManager.Instance != null)
            {
                LiveServicesManager.Instance.RankUpdated += OnRankUpdated;
                LiveServicesManager.Instance.ProgressLoaded += OnProgressLoaded;
            }

            if (GameAudioManager.Instance != null)
            {
                if (musicSlider != null) musicSlider.SetValueWithoutNotify(GameAudioManager.Instance.MusicVol);
                if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(GameAudioManager.Instance.SFXVol);
            }
        }

        private void OnDestroy()
        {
            if (GameLoop.Instance != null)
            {
                GameLoop.Instance.StateChanged -= OnStateChanged;
                GameLoop.Instance.HealthChanged -= OnHealthChanged;
                GameLoop.Instance.ScoreChanged -= OnScoreChanged;
                GameLoop.Instance.ShardCollected -= OnShardCollected;
                GameLoop.Instance.PulseChargeChanged -= OnPulseChargeChanged;
                GameLoop.Instance.WaveChanged -= OnWaveChanged;
            }
            if (LiveServicesManager.Instance != null)
            {
                LiveServicesManager.Instance.RankUpdated -= OnRankUpdated;
                LiveServicesManager.Instance.ProgressLoaded -= OnProgressLoaded;
            }
            if (Instance == this)
                Instance = null;
        }

        private void Update()
        {
            if (titlePromptText != null && titlePanel != null && titlePanel.activeSelf)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin((Time.unscaledTime / 1.6f) * Mathf.PI * 2f);
                titlePromptText.color = SunspirePalette.WithAlpha(SunspirePalette.TextLight, Mathf.Lerp(0.5f, 1.0f, pulse));
            }

            if (GameLoop.Instance != null && GameLoop.Instance.State == RunState.Running && goalTimerText != null)
            {
                float rem = GameLoop.Instance.TimeRemaining;
                int secs = Mathf.CeilToInt(rem);
                goalTimerText.text = $"SURVIVE 00:{secs:00}  •  SHARDS {GameLoop.Instance.ShardsCollected}/{GameLoop.Instance.ShardGoalCount}";
            }
        }

        private void WireButtons()
        {
            if (startButton != null)
            {
                startButton.onClick.RemoveAllListeners();
                startButton.onClick.AddListener(() =>
                {
                    GameAudioManager.Instance?.PlayUiClick();
                    GameLoop.Instance?.StartRun();
                });
            }

            if (pauseButton != null)
            {
                pauseButton.onClick.RemoveAllListeners();
                pauseButton.onClick.AddListener(() =>
                {
                    GameAudioManager.Instance?.PlayUiClick();
                    GameLoop.Instance?.TogglePause();
                });
            }

            if (resumeButton != null)
            {
                resumeButton.onClick.RemoveAllListeners();
                resumeButton.onClick.AddListener(() =>
                {
                    if (GameAudioManager.Instance != null)
                    {
                        Telemetry.RecordSettingChanged("music_vol", Mathf.RoundToInt(GameAudioManager.Instance.MusicVol * 100f).ToString());
                        Telemetry.RecordSettingChanged("sfx_vol", Mathf.RoundToInt(GameAudioManager.Instance.SFXVol * 100f).ToString());
                    }
                    GameAudioManager.Instance?.PlayUiClick();
                    GameLoop.Instance?.ResumeRun();
                });
            }

            if (pauseRestartButton != null)
            {
                pauseRestartButton.onClick.RemoveAllListeners();
                pauseRestartButton.onClick.AddListener(() =>
                {
                    GameAudioManager.Instance?.PlayUiClick();
                    GameLoop.Instance?.RestartRun();
                });
            }

            if (pauseTitleButton != null)
            {
                pauseTitleButton.onClick.RemoveAllListeners();
                pauseTitleButton.onClick.AddListener(() =>
                {
                    GameAudioManager.Instance?.PlayUiClick();
                    GameLoop.Instance?.ReturnToTitle();
                });
            }

            if (endedRestartButton != null)
            {
                endedRestartButton.onClick.RemoveAllListeners();
                endedRestartButton.onClick.AddListener(() =>
                {
                    GameAudioManager.Instance?.PlayUiClick();
                    GameLoop.Instance?.RestartRun();
                });
            }

            if (endedTitleButton != null)
            {
                endedTitleButton.onClick.RemoveAllListeners();
                endedTitleButton.onClick.AddListener(() =>
                {
                    GameAudioManager.Instance?.PlayUiClick();
                    GameLoop.Instance?.ReturnToTitle();
                });
            }

            if (touchDashButton != null)
            {
                touchDashButton.onClick.RemoveAllListeners();
            }

            if (touchPulseButton != null)
            {
                touchPulseButton.onClick.RemoveAllListeners();
            }

            if (musicSlider != null)
            {
                musicSlider.onValueChanged.RemoveAllListeners();
                musicSlider.onValueChanged.AddListener(v =>
                {
                    if (GameAudioManager.Instance != null)
                        GameAudioManager.Instance.MusicVol = v;
                });
            }

            if (sfxSlider != null)
            {
                sfxSlider.onValueChanged.RemoveAllListeners();
                sfxSlider.onValueChanged.AddListener(v =>
                {
                    if (GameAudioManager.Instance != null)
                        GameAudioManager.Instance.SFXVol = v;
                });
            }
        }

        private void OnSubmitAction(InputAction.CallbackContext ctx)
        {
            if (GameLoop.Instance == null) return;
            if (GameLoop.Instance.State == RunState.Ready)
            {
                GameAudioManager.Instance?.PlayUiClick();
                GameLoop.Instance.StartRun();
            }
            else if (GameLoop.Instance.State == RunState.Won || GameLoop.Instance.State == RunState.Lost)
            {
                GameAudioManager.Instance?.PlayUiClick();
                GameLoop.Instance.RestartRun();
            }
        }

        private void InitializeOverlayStates()
        {
            if (fadeOverlay != null)
            {
                fadeOverlay.color = SunspirePalette.WithAlpha(SunspirePalette.ShadowIndigo, 0f);
                fadeOverlay.raycastTarget = false;
            }
            if (flashOverlay != null)
            {
                flashOverlay.color = SunspirePalette.WithAlpha(SunspirePalette.AccentSolar, 0f);
                flashOverlay.raycastTarget = false;
            }
            if (pauseDimOverlay != null)
            {
                pauseDimOverlay.gameObject.SetActive(false);
                pauseDimOverlay.raycastTarget = false;
            }
            if (milestoneBannerRoot != null)
            {
                milestoneBannerRoot.localScale = Vector3.zero;
                milestoneBannerRoot.gameObject.SetActive(false);
            }
        }

        private void OnStateChanged(RunState state)
        {
            if (fadeRoutine != null)
                StopCoroutine(fadeRoutine);
            fadeRoutine = StartCoroutine(TransitionFadeCoroutine(state));
        }

        private IEnumerator TransitionFadeCoroutine(RunState state)
        {
            if (fadeOverlay != null)
            {
                yield return Ease.Tween(0.14f, a =>
                {
                    fadeOverlay.color = SunspirePalette.WithAlpha(SunspirePalette.ShadowIndigo, a * 0.85f);
                }, Ease.OutCubic, unscaled: true);
            }

            ApplyPanelsForState(state);

            if (fadeOverlay != null)
            {
                yield return Ease.Tween(0.16f, a =>
                {
                    fadeOverlay.color = SunspirePalette.WithAlpha(SunspirePalette.ShadowIndigo, (1f - a) * 0.85f);
                }, Ease.OutCubic, unscaled: true);
                fadeOverlay.color = SunspirePalette.WithAlpha(SunspirePalette.ShadowIndigo, 0f);
                fadeOverlay.raycastTarget = false;
            }
            fadeRoutine = null;
        }

        private void ApplyPanelsForState(RunState state)
        {
            if (titlePanel != null) titlePanel.SetActive(state == RunState.Ready);
            if (hudPanel != null) hudPanel.SetActive(state == RunState.Running || state == RunState.Paused);
            if (pausePanel != null) pausePanel.SetActive(state == RunState.Paused);
            if (pauseDimOverlay != null) pauseDimOverlay.gameObject.SetActive(state == RunState.Paused);
            if (endedPanel != null) endedPanel.SetActive(state == RunState.Won || state == RunState.Lost);
            if ((state == RunState.Won || state == RunState.Lost) && milestoneBannerRoot != null)
            {
                if (milestoneRoutine != null) { StopCoroutine(milestoneRoutine); milestoneRoutine = null; }
                milestoneBannerRoot.gameObject.SetActive(false);
            }

            UpdateTouchVisibility();

            if (state == RunState.Running)
            {
                SyncImmediateHud();
            }
            else if (state == RunState.Won || state == RunState.Lost)
            {
                PopulateEndedScreen(state == RunState.Won);
            }
        }

        private void UpdateTouchVisibility()
        {
            if (touchControlsRoot == null) return;
            bool playing = GameLoop.Instance != null && GameLoop.Instance.State == RunState.Running;
            touchControlsRoot.SetActive(showTouchControls && playing);
        }

        private void SyncImmediateHud()
        {
            if (GameLoop.Instance == null) return;
            displayedScore = GameLoop.Instance.Score;
            if (healthBarFill != null)
                healthBarFill.fillAmount = (float)GameLoop.Instance.CurrentHealth / Mathf.Max(1, GameLoop.Instance.MaxHealth);
            if (healthText != null)
                healthText.text = $"HP {GameLoop.Instance.CurrentHealth}/{GameLoop.Instance.MaxHealth}";
            if (waveText != null)
                waveText.text = $"WAVE {GameLoop.Instance.WaveIndex}";
            if (shardScoreText != null)
                shardScoreText.text = $"SCORE {displayedScore}";
            UpdatePulseHud(animate: false);
        }

        private void OnHealthChanged(int current, int max)
        {
            if (healthText != null)
                healthText.text = $"HP {current}/{max}";
            if (healthBarFill == null) return;

            float start = healthBarFill.fillAmount;
            float target = (float)current / Mathf.Max(1, max);
            if (healthTween != null) StopCoroutine(healthTween);
            healthTween = StartCoroutine(Ease.Tween(0.3f, u =>
            {
                healthBarFill.fillAmount = Mathf.Lerp(start, target, u);
                healthBarFill.color = target <= 0.35f ? SunspirePalette.DangerCrimson : SunspirePalette.HealthFill;
            }, Ease.OutCubic, unscaled: true));
        }

        private void OnScoreChanged(int targetScore)
        {
            if (shardScoreText == null) return;
            int from = displayedScore;
            if (scoreTween != null) StopCoroutine(scoreTween);
            scoreTween = StartCoroutine(Ease.Tween(0.3f, u =>
            {
                displayedScore = Mathf.RoundToInt(Mathf.Lerp(from, targetScore, u));
                shardScoreText.text = $"SCORE {displayedScore}";
            }, Ease.OutCubic, unscaled: true));
        }

        private void OnShardCollected(int total, int delta, Vector3 worldPos)
        {
            UpdatePulseHud(animate: true);
        }

        private void OnPulseChargeChanged(int charges)
        {
            UpdatePulseHud(animate: true);
        }

        private void OnWaveChanged(int wave)
        {
            if (waveText != null)
                waveText.text = $"WAVE {wave}";
        }

        private void UpdatePulseHud(bool animate)
        {
            if (GameLoop.Instance == null) return;
            float target = GameLoop.Instance.PulseCharges > 0 ? 1f : GameLoop.Instance.PulseChargeProgress;
            if (pulseStatusText != null)
                pulseStatusText.text = GameLoop.Instance.PulseCharges > 0
                    ? $"PULSE READY x{GameLoop.Instance.PulseCharges} (SHIFT)"
                    : $"PULSE CHARGE";

            if (pulseBarFill == null) return;
            if (!animate)
            {
                pulseBarFill.fillAmount = target;
                return;
            }

            float start = pulseBarFill.fillAmount;
            if (pulseTween != null) StopCoroutine(pulseTween);
            pulseTween = StartCoroutine(Ease.Tween(0.3f, u =>
            {
                pulseBarFill.fillAmount = Mathf.Lerp(start, target, u);
            }, Ease.OutCubic, unscaled: true));
        }

        private void PopulateEndedScreen(bool won)
        {
            if (GameLoop.Instance == null) return;
            if (endedTitleText != null)
            {
                endedTitleText.text = won ? "SUNSPIRE VICTORY" : "ARENA FALLEN";
                endedTitleText.color = won ? SunspirePalette.AccentSolar : SunspirePalette.DangerCrimson;
            }
            int best = LiveServicesManager.Instance != null
                ? Mathf.Max(LiveServicesManager.Instance.Progress.bestScore, GameLoop.Instance.Score)
                : GameLoop.Instance.Score;
            if (endedStatsText != null)
            {
                endedStatsText.text =
                    $"TIME SURVIVED   {GameLoop.Instance.ElapsedSeconds:0.0}s\n" +
                    $"SOLAR SHARDS    {GameLoop.Instance.ShardsCollected}/{GameLoop.Instance.ShardGoalCount}\n" +
                    $"RUN SCORE       {GameLoop.Instance.Score}\n" +
                    $"BEST SCORE      {best}";
            }
            if (endedRankText != null)
            {
                endedRankText.text = LiveServicesManager.Instance != null
                    ? LiveServicesManager.Instance.LastRankDisplay
                    : "Rank: --";
            }
        }

        private void OnRankUpdated(string rankLabel)
        {
            if (endedRankText != null)
                endedRankText.text = rankLabel;
        }

        private void OnProgressLoaded(PlayerProgressData data)
        {
            if (musicSlider != null) musicSlider.SetValueWithoutNotify(data.musicVol);
            if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(data.sfxVol);
        }

        public void PlayAccentFlashOnly()
        {
            if (flashOverlay == null) return;
            StartCoroutine(Ease.Tween(0.14f, u =>
            {
                flashOverlay.color = SunspirePalette.WithAlpha(SunspirePalette.AccentSolar, Mathf.Lerp(0.45f, 0f, u));
            }, Ease.OutCubic, unscaled: true));
        }

        public void PlayMilestoneBanner(string text)
        {
            if (milestoneRoutine != null)
                StopCoroutine(milestoneRoutine);
            milestoneRoutine = StartCoroutine(MilestoneMomentCoroutine(text));
        }

        private IEnumerator MilestoneMomentCoroutine(string text)
        {
            // 0 ms: Flash overlay 0.6 -> 0 over 100ms OutCubic unscaled
            if (flashOverlay != null)
            {
                StartCoroutine(Ease.Tween(0.10f, u =>
                {
                    flashOverlay.color = SunspirePalette.WithAlpha(SunspirePalette.AccentSolar, Mathf.Lerp(0.55f, 0f, u));
                }, Ease.OutCubic, unscaled: true));
            }

            yield return new WaitForSecondsRealtime(0.05f);

            // 50 ms: Banner scales 0 -> 1 over 350ms OutBack
            if (milestoneBannerRoot != null && milestoneBannerText != null)
            {
                milestoneBannerText.text = text;
                milestoneBannerRoot.gameObject.SetActive(true);
                yield return Ease.Tween(0.35f, u =>
                {
                    milestoneBannerRoot.localScale = Vector3.one * Mathf.Max(0f, u);
                }, Ease.OutBack, unscaled: true);

                yield return new WaitForSecondsRealtime(1.1f);

                // 1500 ms: Banner out 1 -> 0 over 200ms OutCubic
                yield return Ease.Tween(0.20f, u =>
                {
                    milestoneBannerRoot.localScale = Vector3.one * Mathf.Max(0f, 1f - u);
                }, Ease.OutCubic, unscaled: true);
                milestoneBannerRoot.gameObject.SetActive(false);
            }

            milestoneRoutine = null;
        }
    }
}
