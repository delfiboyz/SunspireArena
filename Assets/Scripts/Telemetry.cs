using Unity.Insights.Events;
using UnityEngine;

namespace SunspireArena
{
    /// <summary>
    /// Single owner of Insights Events bootstrap, strict LIFO context stack,
    /// and registry-backed point events for SunspireArena.
    /// </summary>
    public static class Telemetry
    {
        private static bool configured;
        private static bool sessionOpen;
        private static bool titleOpen;
        private static bool playOpen;
        private static bool hudOpen;
        private static bool attemptOpen;
        private static bool phaseOpen;
        private static bool pauseOpen;
        private static bool endedOpen;
        private static string currentPhaseId;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            configured = false;
            sessionOpen = false;
            titleOpen = false;
            playOpen = false;
            hudOpen = false;
            attemptOpen = false;
            phaseOpen = false;
            pauseOpen = false;
            endedOpen = false;
            currentPhaseId = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            if (configured) return;
            configured = true;

            // PlayerAuthentication.cs already invokes UnityServices.InitializeAsync();
            // do not call InitializeAsync a second time here.
            // Never call EnterSession() at BeforeSceneLoad (engine session id is stamped at first scene load).
            Events.Configure()
                .WithSandbox(Debug.isDebugBuild || Application.isEditor)
                .Add(Collectors.Log())
                .Add(Collectors.GameTelemetry())
                .Apply();

#if UNITY_WEBGL && !UNITY_EDITOR
            Application.quitting += OnWebGLQuitting;
#endif
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureSessionFallbackAfterSceneLoad()
        {
            EnsureSessionOpen();
        }

        private static void EnsureSessionOpen()
        {
            if (!configured) Bootstrap();
            if (sessionOpen) return;
            sessionOpen = true;
            Events.EnterSession();
        }

        public static void EnterTitleScreen()
        {
            EnsureSessionOpen();
            CloseEndedIfOpen();
            ClosePlayStackIfOpen(Outcome.Abandoned, "returned_to_title");

            if (!titleOpen)
            {
                titleOpen = true;
                Events.EnterScreen("scr_title", NavDirection.Replace, overlay: false);
            }
        }

        public static void OnRunStarted()
        {
            EnsureSessionOpen();
            CloseEndedIfOpen();

            if (titleOpen)
            {
                titleOpen = false;
                Events.ExitScreen(Outcome.Completed);
            }

            if (!playOpen)
            {
                playOpen = true;
                Events.EnterPlay("mode_arena");
            }

            if (!hudOpen)
            {
                hudOpen = true;
                Events.EnterScreen("scr_hud", NavDirection.DrillIn, overlay: false);
            }

            if (!attemptOpen)
            {
                attemptOpen = true;
                Events.EnterAttempt("node_sunspire_arena", difficulty: "standard");
            }

            EnterWavePhase(1);
        }

        public static void OnWaveChanged(int waveIndex)
        {
            if (!attemptOpen) return;
            if (phaseOpen)
            {
                phaseOpen = false;
                Events.ExitPhase(Outcome.Completed);
            }
            EnterWavePhase(waveIndex);
        }

        public static void OnPaused()
        {
            EnsureSessionOpen();
            if (!pauseOpen)
            {
                pauseOpen = true;
                Events.EnterScreen("scr_pause", NavDirection.DrillIn, overlay: true);
            }
        }

        public static void OnResumed()
        {
            if (pauseOpen)
            {
                pauseOpen = false;
                Events.ExitScreen(Outcome.Completed);
            }
        }

        public static void OnRunEnded(bool won, string reason, int shards, int shardGoal, int score, bool isPersonalBest)
        {
            EnsureSessionOpen();
            Outcome outcome = won ? Outcome.Completed : Outcome.Failed;

            if (pauseOpen)
            {
                pauseOpen = false;
                Events.ExitScreen(Outcome.Abandoned);
            }

            if (phaseOpen)
            {
                phaseOpen = false;
                Events.ExitPhase(outcome, reason);
            }

            if (attemptOpen)
            {
                attemptOpen = false;
                Events.ExitAttempt(
                    outcome,
                    outcomeReason: reason,
                    difficulty: "standard",
                    objectivesDone: shards,
                    objectivesTotal: shardGoal,
                    score: score,
                    pb: isPersonalBest);
            }

            if (hudOpen)
            {
                hudOpen = false;
                Events.ExitScreen(Outcome.Completed);
            }

            if (playOpen)
            {
                playOpen = false;
                Events.ExitPlay(outcome, reason);
            }

            if (!endedOpen)
            {
                endedOpen = true;
                Events.EnterScreen("scr_ended", NavDirection.DrillIn, overlay: true);
            }
        }

        public static void OnBeforeSceneReload(bool returningToTitle)
        {
            string reason = returningToTitle ? "returned_to_title" : "restarted";
            CloseEndedIfOpen();
            ClosePlayStackIfOpen(Outcome.Abandoned, reason);
            if (titleOpen)
            {
                titleOpen = false;
                Events.ExitScreen(Outcome.Abandoned);
            }
        }

        public static void RecordShardEarned(int delta, int balanceAfter)
        {
            EnsureSessionOpen();
            Events.SendResourceEarn(
                resource: "res_solar_shard",
                amount: delta,
                balanceAfter: balanceAfter,
                reason: "arena_pickup");
        }

        public static void RecordPulseUsed()
        {
            EnsureSessionOpen();
            Events.SendPowerupUsed(powerup: "solar_pulse", usageContext: "arena_combat");
        }

        public static void RecordSettingChanged(string settingName, string value)
        {
            EnsureSessionOpen();
            Events.SendSettingsChanged(setting: settingName, value: value);
        }

        public static void RecordPostScore(int score, string boardId)
        {
            EnsureSessionOpen();
            Events.SendPostScore(score: score, node: "node_sunspire_arena", board: boardId);
        }

        private static void EnterWavePhase(int waveIndex)
        {
            int clamped = Mathf.Clamp(waveIndex, 1, 4);
            currentPhaseId = $"phase_wave_{clamped}";
            phaseOpen = true;
            Events.EnterPhase(currentPhaseId);
        }

        private static void CloseEndedIfOpen()
        {
            if (endedOpen)
            {
                endedOpen = false;
                Events.ExitScreen(Outcome.Completed);
            }
        }

        private static void ClosePlayStackIfOpen(Outcome outcome, string reason)
        {
            if (pauseOpen)
            {
                pauseOpen = false;
                Events.ExitScreen(outcome);
            }
            if (phaseOpen)
            {
                phaseOpen = false;
                Events.ExitPhase(outcome, reason);
            }
            if (attemptOpen)
            {
                attemptOpen = false;
                Events.ExitAttempt(outcome, outcomeReason: reason, difficulty: "standard");
            }
            if (hudOpen)
            {
                hudOpen = false;
                Events.ExitScreen(outcome);
            }
            if (playOpen)
            {
                playOpen = false;
                Events.ExitPlay(outcome, reason);
            }
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        private static void OnWebGLQuitting()
        {
            CloseEndedIfOpen();
            ClosePlayStackIfOpen(Outcome.Quit, null);
            if (titleOpen)
            {
                titleOpen = false;
                Events.ExitScreen(Outcome.Quit);
            }
            if (sessionOpen)
            {
                sessionOpen = false;
                Events.ExitSession(Outcome.Quit);
            }
        }
#endif
    }
}
