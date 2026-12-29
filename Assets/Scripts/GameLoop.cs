using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SunspireArena
{
    public enum RunState
    {
        Ready,
        Running,
        Paused,
        Won,
        Lost
    }

    /// <summary>
    /// Single owner of SunspireArena run state, goal progress, pressure, and transitions.
    /// Shell UI, Game Feel, Live Services, and Telemetry subscribe to these events.
    /// </summary>
    public class GameLoop : MonoBehaviour
    {
        public static GameLoop Instance { get; private set; }

        [Header("Goal & Pressure")]
        [SerializeField] private float survivalGoalSeconds = 60f;
        [SerializeField] private int shardGoalCount = 15;
        [SerializeField] private int maxHealth = 3;
        [SerializeField] private int shardsPerPulse = 3;

        public RunState State { get; private set; } = RunState.Ready;
        public float ElapsedSeconds { get; private set; }
        public float TimeRemaining => Mathf.Max(0f, survivalGoalSeconds - ElapsedSeconds);
        public float SurvivalGoalSeconds => survivalGoalSeconds;
        public int ShardGoalCount => shardGoalCount;
        public int ShardsCollected { get; private set; }
        public int Score { get; private set; }
        public int CurrentHealth { get; private set; }
        public int MaxHealth => maxHealth;
        public int WaveIndex { get; private set; } = 1;
        public int PulseCharges { get; private set; }
        public float PulseChargeProgress => Mathf.Clamp01((float)pulseChargeAccumulator / Mathf.Max(1, shardsPerPulse));

        private int pulseChargeAccumulator;
        private int lastMilestoneTier;

        public event Action<RunState> StateChanged;
        public event Action<int, int, Vector3> ShardCollected;
        public event Action<int, int> HealthChanged;
        public event Action<int> ScoreChanged;
        public event Action<int> WaveChanged;
        public event Action<string> MilestoneReached;
        public event Action<int> PulseChargeChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;
            ResetRunCounters();
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
            Time.timeScale = 1f;
        }

        private void Update()
        {
            if (State != RunState.Running)
                return;

            ElapsedSeconds += Time.deltaTime;

            int newWave = 1 + Mathf.FloorToInt(ElapsedSeconds / 20f);
            if (newWave > WaveIndex)
            {
                WaveIndex = newWave;
                WaveChanged?.Invoke(WaveIndex);
                MilestoneReached?.Invoke($"WAVE {WaveIndex}");
            }

            if (ElapsedSeconds >= survivalGoalSeconds)
            {
                Win();
            }
        }

        public void StartRun()
        {
            if (State != RunState.Ready)
                return;

            ResetRunCounters();
            Time.timeScale = 1f;
            SetState(RunState.Running);
        }

        public void PauseRun()
        {
            if (State != RunState.Running)
                return;

            Time.timeScale = 0f;
            SetState(RunState.Paused);
        }

        public void ResumeRun()
        {
            if (State != RunState.Paused)
                return;

            Time.timeScale = 1f;
            SetState(RunState.Running);
        }

        public void TogglePause()
        {
            if (State == RunState.Running) PauseRun();
            else if (State == RunState.Paused) ResumeRun();
        }

        public void Win()
        {
            if (State != RunState.Running)
                return;

            Score += 250 + CurrentHealth * 50;
            ScoreChanged?.Invoke(Score);
            Time.timeScale = 1f;
            SetState(RunState.Won);
        }

        public void Lose()
        {
            if (State != RunState.Running)
                return;

            Time.timeScale = 1f;
            SetState(RunState.Lost);
        }

        public void RestartRun()
        {
            Telemetry.OnBeforeSceneReload(returningToTitle: false);
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void ReturnToTitle()
        {
            Telemetry.OnBeforeSceneReload(returningToTitle: true);
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void AddShard(int amount = 1, Vector3 worldPos = default)
        {
            if (State != RunState.Running || amount <= 0)
                return;

            ShardsCollected += amount;
            Score += amount * 100;
            ScoreChanged?.Invoke(Score);

            pulseChargeAccumulator += amount;
            while (pulseChargeAccumulator >= shardsPerPulse)
            {
                pulseChargeAccumulator -= shardsPerPulse;
                PulseCharges++;
                PulseChargeChanged?.Invoke(PulseCharges);
            }

            ShardCollected?.Invoke(ShardsCollected, amount, worldPos);

            int tier = ShardsCollected / 5;
            if (tier > lastMilestoneTier && ShardsCollected < shardGoalCount)
            {
                lastMilestoneTier = tier;
                MilestoneReached?.Invoke($"SOLAR SURGE x{tier}");
            }

            if (ShardsCollected >= shardGoalCount)
            {
                Win();
            }
        }

        public bool ConsumePulseCharge()
        {
            if (State != RunState.Running || PulseCharges <= 0)
                return false;

            PulseCharges--;
            PulseChargeChanged?.Invoke(PulseCharges);
            return true;
        }

        public void AddBonusScore(int points)
        {
            if (State != RunState.Running || points <= 0)
                return;

            Score += points;
            ScoreChanged?.Invoke(Score);
        }

        public void TakeDamage(int amount = 1)
        {
            if (State != RunState.Running || amount <= 0)
                return;

            CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
            HealthChanged?.Invoke(CurrentHealth, maxHealth);

            if (CurrentHealth <= 0)
            {
                Lose();
            }
        }

        public void SetGoalSeconds(float seconds)
        {
            survivalGoalSeconds = Mathf.Max(5f, seconds);
        }

        private void ResetRunCounters()
        {
            ElapsedSeconds = 0f;
            ShardsCollected = 0;
            Score = 0;
            CurrentHealth = maxHealth;
            WaveIndex = 1;
            PulseCharges = 1; // Start with 1 pulse ready so player can immediately test/use it
            pulseChargeAccumulator = 0;
            lastMilestoneTier = 0;
        }

        private void SetState(RunState next)
        {
            if (State == next)
                return;
            State = next;
            StateChanged?.Invoke(State);
        }
    }
}
