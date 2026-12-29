using System;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Leaderboards;
using UnityEngine;

namespace SunspireArena
{
    [Serializable]
    public class PlayerProgressData
    {
        public int bestScore;
        public int totalShards;
        public int wins;
        public int runsPlayed;
        public float musicVol = 0.75f;
        public float sfxVol = 0.85f;
    }

    /// <summary>
    /// Live floor: wires Cloud Save (PlayerSave), Remote Config kill switch (LiveOps)
    /// with periodic + focus re-fetch, and Leaderboards (sunspire_high_scores) on top of
    /// PlayerAuthentication's anonymous PlayerId. Degrades gracefully when offline or unprovisioned.
    /// </summary>
    public class LiveServicesManager : MonoBehaviour
    {
        public static LiveServicesManager Instance { get; private set; }

        public const string LeaderboardId = "sunspire_high_scores";
        private const string LocalCacheKey = "SunspireArena_ProgressCache";

        [SerializeField] private float remoteConfigRefetchInterval = 60f;

        public bool IsLiveOpsEnabled { get; private set; } = true;
        public bool IsSignedIn => UnityServices.State == ServicesInitializationState.Initialized
                                  && AuthenticationService.Instance != null
                                  && AuthenticationService.Instance.IsSignedIn
                                  && !string.IsNullOrEmpty(AuthenticationService.Instance.PlayerId);
        public string PlayerId => IsSignedIn ? AuthenticationService.Instance.PlayerId : string.Empty;
        public PlayerProgressData Progress { get; private set; } = new PlayerProgressData();
        public string LastRankDisplay { get; private set; } = "Rank: --";
        public bool HasRefetchedRemoteConfig { get; private set; }

        public event Action<string> RankUpdated;
        public event Action<PlayerProgressData> ProgressLoaded;

        private float refetchTimer;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private void Awake()
        {
            Instance = this;
            LoadLocalFallback();
        }

        private async void Start()
        {
            if (GameLoop.Instance != null)
            {
                GameLoop.Instance.StateChanged += OnStateChanged;
                GameLoop.Instance.MilestoneReached += OnMilestoneReached;
            }

            await RefreshLiveOpsAndLoadAsync();
        }

        private void Update()
        {
            refetchTimer += Time.unscaledDeltaTime;
            if (refetchTimer >= remoteConfigRefetchInterval)
            {
                refetchTimer = 0f;
                _ = RefetchKillSwitchAsync();
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus)
            {
                _ = RefetchKillSwitchAsync();
            }
        }

        private void OnApplicationQuit()
        {
            SaveLocalFallback();
            if (IsLiveOpsEnabled && IsSignedIn)
            {
                _ = SaveProgressCloudAsync();
            }
        }

        private void OnDestroy()
        {
            if (GameLoop.Instance != null)
            {
                GameLoop.Instance.StateChanged -= OnStateChanged;
                GameLoop.Instance.MilestoneReached -= OnMilestoneReached;
            }
            if (Instance == this)
                Instance = null;
        }

        public async Task<bool> RefetchKillSwitchAsync()
        {
            IsLiveOpsEnabled = await LiveOps.IsEnabledAsync();
            HasRefetchedRemoteConfig = true;
            return IsLiveOpsEnabled;
        }

        private async Task RefreshLiveOpsAndLoadAsync()
        {
            bool signedIn = await PlayerAuthentication.SignedIn;
            if (!signedIn)
            {
                LastRankDisplay = "Rank: offline";
                RankUpdated?.Invoke(LastRankDisplay);
                ProgressLoaded?.Invoke(Progress);
                return;
            }

            await RefetchKillSwitchAsync();
            if (!IsLiveOpsEnabled)
            {
                LastRankDisplay = "Rank: paused (LiveOps off)";
                RankUpdated?.Invoke(LastRankDisplay);
                ProgressLoaded?.Invoke(Progress);
                return;
            }

            var loaded = await PlayerSave.LoadAsync<PlayerProgressData>(null);
            if (loaded != null)
            {
                Progress.bestScore = Mathf.Max(Progress.bestScore, loaded.bestScore);
                Progress.totalShards = Mathf.Max(Progress.totalShards, loaded.totalShards);
                Progress.wins = Mathf.Max(Progress.wins, loaded.wins);
                Progress.runsPlayed = Mathf.Max(Progress.runsPlayed, loaded.runsPlayed);
                Progress.musicVol = loaded.musicVol;
                Progress.sfxVol = loaded.sfxVol;
                SaveLocalFallback();
            }

            if (GameAudioManager.Instance != null)
            {
                GameAudioManager.Instance.MusicVol = Progress.musicVol;
                GameAudioManager.Instance.SFXVol = Progress.sfxVol;
            }

            ProgressLoaded?.Invoke(Progress);
        }

        private void OnMilestoneReached(string label)
        {
            if (GameLoop.Instance == null) return;
            Progress.bestScore = Mathf.Max(Progress.bestScore, GameLoop.Instance.Score);
            SaveLocalFallback();
            if (IsLiveOpsEnabled)
                _ = SaveProgressCloudAsync();
        }

        private async void OnStateChanged(RunState state)
        {
            if (state != RunState.Won && state != RunState.Lost)
                return;
            if (GameLoop.Instance == null)
                return;

            Progress.runsPlayed++;
            Progress.totalShards += GameLoop.Instance.ShardsCollected;
            if (state == RunState.Won) Progress.wins++;
            if (GameLoop.Instance.Score > Progress.bestScore)
                Progress.bestScore = GameLoop.Instance.Score;
            if (GameAudioManager.Instance != null)
            {
                Progress.musicVol = GameAudioManager.Instance.MusicVol;
                Progress.sfxVol = GameAudioManager.Instance.SFXVol;
            }

            SaveLocalFallback();

            // Always gate live calls behind kill switch
            await RefetchKillSwitchAsync();
            if (!IsLiveOpsEnabled)
            {
                LastRankDisplay = "Rank: unavailable (LiveOps off)";
                RankUpdated?.Invoke(LastRankDisplay);
                return;
            }

            await SaveProgressCloudAsync();
            await SubmitAndFetchRankAsync(GameLoop.Instance.Score);
        }

        public async Task<bool> SaveProgressCloudAsync()
        {
            if (!IsLiveOpsEnabled || !IsSignedIn)
                return false;
            return await PlayerSave.SaveAsync(Progress);
        }

        public async Task<string> SubmitAndFetchRankAsync(int score)
        {
            if (!IsLiveOpsEnabled || !IsSignedIn)
            {
                LastRankDisplay = "Rank: unavailable";
                RankUpdated?.Invoke(LastRankDisplay);
                return LastRankDisplay;
            }

            try
            {
                await LeaderboardsService.Instance.AddPlayerScoreAsync(LeaderboardId, score);
                Telemetry.RecordPostScore(score, LeaderboardId);
                var entry = await LeaderboardsService.Instance.GetPlayerScoreAsync(LeaderboardId);
                LastRankDisplay = entry != null ? $"Rank: #{entry.Rank + 1}" : "Rank: unavailable";
            }
            catch (Exception)
            {
                // Graceful degradation when leaderboard resource has not been deployed yet
                LastRankDisplay = "Rank: unavailable";
            }

            RankUpdated?.Invoke(LastRankDisplay);
            return LastRankDisplay;
        }

        private void SaveLocalFallback()
        {
            try
            {
                PlayerPrefs.SetString(LocalCacheKey, JsonUtility.ToJson(Progress));
                PlayerPrefs.Save();
            }
            catch (Exception)
            {
                // Ignore PlayerPrefs errors in restricted environments
            }
        }

        private void LoadLocalFallback()
        {
            try
            {
                string raw = PlayerPrefs.GetString(LocalCacheKey, string.Empty);
                if (!string.IsNullOrEmpty(raw))
                {
                    var parsed = JsonUtility.FromJson<PlayerProgressData>(raw);
                    if (parsed != null) Progress = parsed;
                }
            }
            catch (Exception)
            {
                Progress = new PlayerProgressData();
            }
        }
    }
}
