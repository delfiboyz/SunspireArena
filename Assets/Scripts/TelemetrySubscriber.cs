using UnityEngine;

namespace SunspireArena
{
    /// <summary>
    /// Single bus subscriber translating GameLoop and PlayerController events
    /// into Insights Events contexts and point events through Telemetry.
    /// </summary>
    public class TelemetrySubscriber : MonoBehaviour
    {
        private RunState lastState = RunState.Ready;
        private bool initialScreenReported;

        private void OnEnable()
        {
            BindEvents();
        }

        private void Start()
        {
            BindEvents();
            if (!initialScreenReported && GameLoop.Instance != null && GameLoop.Instance.State == RunState.Ready)
            {
                initialScreenReported = true;
                Telemetry.EnterTitleScreen();
            }
        }

        private void OnDisable()
        {
            UnbindEvents();
        }

        private void BindEvents()
        {
            if (GameLoop.Instance != null)
            {
                GameLoop.Instance.StateChanged -= OnStateChanged;
                GameLoop.Instance.StateChanged += OnStateChanged;
                GameLoop.Instance.ShardCollected -= OnShardCollected;
                GameLoop.Instance.ShardCollected += OnShardCollected;
                GameLoop.Instance.WaveChanged -= OnWaveChanged;
                GameLoop.Instance.WaveChanged += OnWaveChanged;
            }

            if (PlayerController.Instance != null)
            {
                PlayerController.Instance.PulseReleased -= OnPulseReleased;
                PlayerController.Instance.PulseReleased += OnPulseReleased;
            }
        }

        private void UnbindEvents()
        {
            if (GameLoop.Instance != null)
            {
                GameLoop.Instance.StateChanged -= OnStateChanged;
                GameLoop.Instance.ShardCollected -= OnShardCollected;
                GameLoop.Instance.WaveChanged -= OnWaveChanged;
            }

            if (PlayerController.Instance != null)
            {
                PlayerController.Instance.PulseReleased -= OnPulseReleased;
            }
        }

        private void OnStateChanged(RunState next)
        {
            var loop = GameLoop.Instance;
            if (loop == null) return;

            if (next == RunState.Running && lastState == RunState.Ready)
            {
                initialScreenReported = true;
                Telemetry.OnRunStarted();
            }
            else if (next == RunState.Paused)
            {
                Telemetry.OnPaused();
            }
            else if (next == RunState.Running && lastState == RunState.Paused)
            {
                Telemetry.OnResumed();
            }
            else if (next == RunState.Won)
            {
                string reason = loop.ShardsCollected >= loop.ShardGoalCount ? "shard_goal" : "survived";
                int prevBest = LiveServicesManager.Instance != null ? LiveServicesManager.Instance.Progress.bestScore : 0;
                bool isPb = loop.Score > prevBest;
                Telemetry.OnRunEnded(true, reason, loop.ShardsCollected, loop.ShardGoalCount, loop.Score, isPb);
            }
            else if (next == RunState.Lost)
            {
                int prevBest = LiveServicesManager.Instance != null ? LiveServicesManager.Instance.Progress.bestScore : 0;
                bool isPb = loop.Score > prevBest;
                Telemetry.OnRunEnded(false, "health_depleted", loop.ShardsCollected, loop.ShardGoalCount, loop.Score, isPb);
            }

            lastState = next;
        }

        private void OnShardCollected(int total, int delta, Vector3 worldPos)
        {
            Telemetry.RecordShardEarned(delta, total);
        }

        private void OnWaveChanged(int wave)
        {
            Telemetry.OnWaveChanged(wave);
        }

        private void OnPulseReleased(Vector3 origin, float radius)
        {
            Telemetry.RecordPulseUsed();
        }
    }
}
