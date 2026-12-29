using System.Collections;
using Unity.Cinemachine;
using UnityEngine;

namespace SunspireArena
{
    /// <summary>
    /// Owns every feel response: collector scale pop, floating pickup text,
    /// Cinemachine impulse shake, unscaled hit-stop (pause-safe), and worked milestones.
    /// </summary>
    public class GameFeelManager : MonoBehaviour
    {
        public static GameFeelManager Instance { get; private set; }

        [Header("Tunables")]
        [SerializeField] private float hitStopScale = 0.05f;
        [SerializeField] private float defaultHitStopDuration = 0.06f;
        [SerializeField] private float shakeMultiplier = 1f;

        private CinemachineImpulseSource impulseSource;
        private Coroutine hitStopRoutine;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private void Awake()
        {
            Instance = this;
            impulseSource = GetComponent<CinemachineImpulseSource>();
            if (impulseSource == null)
                impulseSource = gameObject.AddComponent<CinemachineImpulseSource>();
        }

        private void Start()
        {
            if (GameLoop.Instance != null)
            {
                GameLoop.Instance.ShardCollected += OnShardCollected;
                GameLoop.Instance.HealthChanged += OnHealthChanged;
                GameLoop.Instance.MilestoneReached += OnMilestoneReached;
                GameLoop.Instance.StateChanged += OnStateChanged;
            }
        }

        private void OnDestroy()
        {
            if (GameLoop.Instance != null)
            {
                GameLoop.Instance.ShardCollected -= OnShardCollected;
                GameLoop.Instance.HealthChanged -= OnHealthChanged;
                GameLoop.Instance.MilestoneReached -= OnMilestoneReached;
                GameLoop.Instance.StateChanged -= OnStateChanged;
            }
            if (Instance == this)
                Instance = null;
        }

        public void TriggerCameraImpulse(float strength = 0.4f)
        {
            if (impulseSource == null) return;
            impulseSource.GenerateImpulse(Vector3.one * (strength * shakeMultiplier));
        }

        public void TriggerHitStop(float duration = -1f)
        {
            if (GameLoop.Instance != null && GameLoop.Instance.State == RunState.Paused)
                return;

            float d = duration > 0f ? duration : defaultHitStopDuration;
            if (hitStopRoutine != null)
                StopCoroutine(hitStopRoutine);
            hitStopRoutine = StartCoroutine(HitStopCoroutine(d));
        }

        private IEnumerator HitStopCoroutine(float duration)
        {
            Time.timeScale = hitStopScale;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                if (GameLoop.Instance != null && GameLoop.Instance.State == RunState.Paused)
                {
                    Time.timeScale = 0f;
                    hitStopRoutine = null;
                    yield break;
                }
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            if (GameLoop.Instance == null || GameLoop.Instance.State != RunState.Paused)
                Time.timeScale = 1f;
            hitStopRoutine = null;
        }

        private void OnShardCollected(int total, int delta, Vector3 worldPos)
        {
            Vector3 pos = worldPos == default && PlayerController.Instance != null
                ? PlayerController.Instance.transform.position
                : worldPos;

            PlayerController.Instance?.Motion?.TriggerPickupPop();
            VfxPool.Instance?.EmitPickup(pos + Vector3.up * 0.45f);
            FloatingPopupText.Spawn(pos, $"+{delta * 100}", SunspirePalette.AccentSolar);
            TriggerCameraImpulse(0.16f);
        }

        private void OnHealthChanged(int current, int max)
        {
            if (current >= max) return;
            TriggerCameraImpulse(0.65f);
            TriggerHitStop(0.065f);
            if (PlayerController.Instance != null)
                FloatingPopupText.Spawn(PlayerController.Instance.transform.position, "-1 HP", SunspirePalette.DangerCrimson);
        }

        private void OnMilestoneReached(string label)
        {
            TriggerMilestoneMoment(label);
        }

        private void OnStateChanged(RunState state)
        {
            if (state == RunState.Won)
                TriggerVictoryBurstOnly();
            else if (state == RunState.Lost)
                TriggerCameraImpulse(0.8f);
        }

        public void TriggerVictoryBurstOnly()
        {
            Vector3 origin = PlayerController.Instance != null
                ? PlayerController.Instance.transform.position
                : Vector3.zero;
            VfxPool.Instance?.EmitMilestoneConfetti(origin);
            GameShellUI.Instance?.PlayAccentFlashOnly();
        }

        public void TriggerMilestoneMoment(string title)
        {
            Vector3 origin = PlayerController.Instance != null
                ? PlayerController.Instance.transform.position
                : Vector3.zero;
            VfxPool.Instance?.EmitMilestoneConfetti(origin);
            GameShellUI.Instance?.PlayMilestoneBanner(title);
        }
    }
}
