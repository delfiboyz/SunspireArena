using UnityEngine;

namespace SunspireArena
{
    /// <summary>
    /// Synthesized PCM audio manager with MusicVol and SFXVol gain controls
    /// (headless floor gain layer; AudioMixer creation is the first human-session upgrade).
    /// Ducks music/ambient by -6 dB during Pause.
    /// </summary>
    public class GameAudioManager : MonoBehaviour
    {
        public static GameAudioManager Instance { get; private set; }

        [Range(0f, 1f)] [SerializeField] private float musicVol = 0.75f;
        [Range(0f, 1f)] [SerializeField] private float sfxVol = 0.85f;

        private const int SampleRate = 44100;
        private const float PauseDuckGain = 0.5012f; // -6 dB

        private AudioSource ambientSource;
        private AudioSource sfx2DSource;
        private AudioSource sfxWorldSource;

        private AudioClip pickupClip;
        private AudioClip milestoneClip;
        private AudioClip loseClip;
        private AudioClip uiClickClip;
        private AudioClip dashClip;
        private AudioClip pulseClip;
        private AudioClip hitClip;
        private AudioClip ambientClip;

        private bool isDucked;

        public float MusicVol
        {
            get => musicVol;
            set
            {
                musicVol = Mathf.Clamp01(value);
                ApplyVolumes();
            }
        }

        public float SFXVol
        {
            get => sfxVol;
            set
            {
                sfxVol = Mathf.Clamp01(value);
                ApplyVolumes();
            }
        }

        public AudioSource AmbientSource => ambientSource;
        public AudioSource SfxSource => sfx2DSource;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private void Awake()
        {
            Instance = this;
            EnsureSources();
            GenerateClips();
            ApplyVolumes();
        }

        private void OnEnable()
        {
            if (GameLoop.Instance != null)
                Subscribe(GameLoop.Instance);
        }

        private void Start()
        {
            if (GameLoop.Instance != null)
                Subscribe(GameLoop.Instance);

            if (ambientSource != null && ambientClip != null && !ambientSource.isPlaying)
            {
                ambientSource.clip = ambientClip;
                ambientSource.loop = true;
                ambientSource.Play();
            }
        }

        private void OnDisable()
        {
            if (GameLoop.Instance != null)
                Unsubscribe(GameLoop.Instance);
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        private void Subscribe(GameLoop loop)
        {
            loop.StateChanged -= OnStateChanged;
            loop.StateChanged += OnStateChanged;
            loop.ShardCollected -= OnShardCollected;
            loop.ShardCollected += OnShardCollected;
            loop.MilestoneReached -= OnMilestoneReached;
            loop.MilestoneReached += OnMilestoneReached;
            loop.HealthChanged -= OnHealthChanged;
            loop.HealthChanged += OnHealthChanged;
        }

        private void Unsubscribe(GameLoop loop)
        {
            loop.StateChanged -= OnStateChanged;
            loop.ShardCollected -= OnShardCollected;
            loop.MilestoneReached -= OnMilestoneReached;
            loop.HealthChanged -= OnHealthChanged;
        }

        private void OnStateChanged(RunState state)
        {
            isDucked = state == RunState.Paused;
            ApplyVolumes();

            if (state == RunState.Won)
                PlayMilestone();
            else if (state == RunState.Lost)
                PlayLose();
        }

        private void OnShardCollected(int total, int delta, Vector3 worldPos)
        {
            PlayPickup(worldPos);
        }

        private void OnMilestoneReached(string label)
        {
            PlayMilestone();
        }

        private void OnHealthChanged(int current, int max)
        {
            if (current < max)
                PlayHit();
        }

        public void PlayPickup(Vector3 worldPos)
        {
            if (sfxWorldSource == null || pickupClip == null) return;
            sfxWorldSource.transform.position = worldPos;
            sfxWorldSource.pitch = Random.Range(0.92f, 1.08f);
            sfxWorldSource.volume = sfxVol * 0.85f;
            sfxWorldSource.PlayOneShot(pickupClip);
        }

        public void PlayMilestone()
        {
            if (sfx2DSource == null || milestoneClip == null) return;
            sfx2DSource.pitch = 1f;
            sfx2DSource.volume = sfxVol * 0.9f;
            sfx2DSource.PlayOneShot(milestoneClip);
        }

        public void PlayLose()
        {
            if (sfx2DSource == null || loseClip == null) return;
            sfx2DSource.pitch = 1f;
            sfx2DSource.volume = sfxVol * 0.85f;
            sfx2DSource.PlayOneShot(loseClip);
        }

        public void PlayUiClick()
        {
            if (sfx2DSource == null || uiClickClip == null) return;
            sfx2DSource.pitch = Random.Range(0.96f, 1.04f);
            sfx2DSource.volume = sfxVol * 0.65f;
            sfx2DSource.PlayOneShot(uiClickClip);
        }

        public void PlayDash()
        {
            if (sfx2DSource == null || dashClip == null) return;
            sfx2DSource.pitch = Random.Range(0.95f, 1.08f);
            sfx2DSource.volume = sfxVol * 0.65f;
            sfx2DSource.PlayOneShot(dashClip);
        }

        public void PlayPulse()
        {
            if (sfx2DSource == null || pulseClip == null) return;
            sfx2DSource.pitch = 1f;
            sfx2DSource.volume = sfxVol * 0.9f;
            sfx2DSource.PlayOneShot(pulseClip);
        }

        public void PlayHit()
        {
            if (sfx2DSource == null || hitClip == null) return;
            sfx2DSource.pitch = Random.Range(0.92f, 1.05f);
            sfx2DSource.volume = sfxVol * 0.85f;
            sfx2DSource.PlayOneShot(hitClip);
        }

        public void ApplyVolumes()
        {
            float duck = isDucked ? PauseDuckGain : 1f;
            if (ambientSource != null)
                ambientSource.volume = musicVol * 0.32f * duck;
            if (sfx2DSource != null)
                sfx2DSource.volume = sfxVol;
            if (sfxWorldSource != null)
                sfxWorldSource.volume = sfxVol;
        }

        private void EnsureSources()
        {
            ambientSource = CreateSource("AmbientBedSource", 0f);
            sfx2DSource = CreateSource("Sfx2DSource", 0f);
            sfxWorldSource = CreateSource("SfxWorldSource", 1f);
            sfxWorldSource.minDistance = 4f;
            sfxWorldSource.maxDistance = 32f;
        }

        private AudioSource CreateSource(string childName, float spatialBlend)
        {
            var existing = transform.Find(childName);
            GameObject go = existing != null ? existing.gameObject : new GameObject(childName);
            go.transform.SetParent(transform, false);
            var src = go.GetComponent<AudioSource>();
            if (src == null) src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = spatialBlend;
            return src;
        }

        private void GenerateClips()
        {
            pickupClip = BuildPickupBlip();
            milestoneClip = BuildTriadSting("MilestoneSting", new[] { 523.25f, 659.25f, 783.99f });
            loseClip = BuildTriadSting("LoseSting", new[] { 392.00f, 349.23f, 293.66f });
            uiClickClip = BuildUiClick();
            dashClip = BuildDashWhoosh();
            pulseClip = BuildPulseBurst();
            hitClip = BuildHitThud();
            ambientClip = BuildAmbientBed();
        }

        private static AudioClip BuildPickupBlip()
        {
            int samples = Mathf.RoundToInt(SampleRate * 0.095f);
            float[] data = new float[samples];
            float phase = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)samples;
                float freq = Mathf.Lerp(880f, 1320f, t);
                phase += (2f * Mathf.PI * freq) / SampleRate;
                float decay = Mathf.Exp(-t * 4.5f);
                data[i] = Mathf.Sin(phase) * decay * 0.55f * EdgeEnvelope(i, samples);
            }
            return MakeClip("PickupBlip", data);
        }

        private static AudioClip BuildTriadSting(string name, float[] notes)
        {
            float noteDur = 0.12f;
            float stride = 0.095f;
            float totalDur = stride * (notes.Length - 1) + noteDur + 0.08f;
            int samples = Mathf.RoundToInt(SampleRate * totalDur);
            float[] data = new float[samples];

            for (int n = 0; n < notes.Length; n++)
            {
                int start = Mathf.RoundToInt(n * stride * SampleRate);
                int len = Mathf.RoundToInt((noteDur + 0.06f) * SampleRate);
                float freq = notes[n];
                for (int j = 0; j < len && start + j < samples; j++)
                {
                    float t = j / (float)len;
                    float s = Mathf.Sin(2f * Mathf.PI * freq * (j / (float)SampleRate));
                    float harmonic = 0.25f * Mathf.Sin(2f * Mathf.PI * freq * 2f * (j / (float)SampleRate));
                    float env = Mathf.Exp(-t * 3.5f) * EdgeEnvelope(j, len);
                    data[start + j] += (s + harmonic) * env * 0.34f;
                }
            }

            for (int i = 0; i < samples; i++)
                data[i] = Mathf.Clamp(data[i], -0.95f, 0.95f);

            return MakeClip(name, data);
        }

        private static AudioClip BuildUiClick()
        {
            int samples = Mathf.RoundToInt(SampleRate * 0.022f);
            float[] data = new float[samples];
            var rng = new System.Random(107);
            float prev = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)samples;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                float hp = white - prev * 0.65f;
                prev = white;
                data[i] = hp * Mathf.Exp(-t * 9f) * 0.45f * EdgeEnvelope(i, samples);
            }
            return MakeClip("UiClick", data);
        }

        private static AudioClip BuildDashWhoosh()
        {
            int samples = Mathf.RoundToInt(SampleRate * 0.14f);
            float[] data = new float[samples];
            var rng = new System.Random(42);
            float lp = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)samples;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                float cutoff = Mathf.Lerp(0.18f, 0.04f, t);
                lp += cutoff * (white - lp);
                float env = Mathf.Sin(t * Mathf.PI) * 0.6f;
                data[i] = lp * env * EdgeEnvelope(i, samples);
            }
            return MakeClip("DashWhoosh", data);
        }

        private static AudioClip BuildPulseBurst()
        {
            int samples = Mathf.RoundToInt(SampleRate * 0.32f);
            float[] data = new float[samples];
            float p1 = 0f, p2 = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)samples;
                float f1 = Mathf.Lerp(260f, 520f, 1f - Mathf.Pow(1f - t, 2f));
                float f2 = f1 * 1.5f;
                p1 += (2f * Mathf.PI * f1) / SampleRate;
                p2 += (2f * Mathf.PI * f2) / SampleRate;
                float env = Mathf.Exp(-t * 4.2f) * EdgeEnvelope(i, samples);
                data[i] = (Mathf.Sin(p1) * 0.55f + Mathf.Sin(p2) * 0.3f) * env;
            }
            return MakeClip("PulseBurst", data);
        }

        private static AudioClip BuildHitThud()
        {
            int samples = Mathf.RoundToInt(SampleRate * 0.18f);
            float[] data = new float[samples];
            float phase = 0f;
            var rng = new System.Random(91);
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)samples;
                float freq = Mathf.Lerp(175f, 58f, t);
                phase += (2f * Mathf.PI * freq) / SampleRate;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.25f * Mathf.Exp(-t * 12f);
                float body = Mathf.Sin(phase) * Mathf.Exp(-t * 6f) * 0.7f;
                data[i] = Mathf.Clamp((body + noise) * EdgeEnvelope(i, samples), -0.95f, 0.95f);
            }
            return MakeClip("HitThud", data);
        }

        private static AudioClip BuildAmbientBed()
        {
            int samples = SampleRate * 6;
            float[] data = new float[samples];
            var rng = new System.Random(2026);
            float brown = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)samples;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                brown = Mathf.Clamp(brown * 0.985f + white * 0.045f, -0.6f, 0.6f);
                float swell = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * t);
                float pad = (Mathf.Sin(2f * Mathf.PI * 146.83f * (i / (float)SampleRate)) * 0.14f
                           + Mathf.Sin(2f * Mathf.PI * 220.00f * (i / (float)SampleRate)) * 0.08f) * (0.45f + 0.55f * swell);
                // Seamless cross-window envelope on loop edges
                float loopEnv = EdgeEnvelope(i, samples, 0.08f);
                data[i] = (brown * 0.35f + pad) * loopEnv;
            }
            return MakeClip("AmbientBed", data);
        }

        private static float EdgeEnvelope(int index, int total, float fadeSeconds = 0.005f)
        {
            int fadeSamples = Mathf.Max(1, Mathf.RoundToInt(SampleRate * fadeSeconds));
            if (index < fadeSamples) return index / (float)fadeSamples;
            int tail = total - 1 - index;
            if (tail < fadeSamples) return tail / (float)fadeSamples;
            return 1f;
        }

        private static AudioClip MakeClip(string name, float[] samples)
        {
            var clip = AudioClip.Create(name, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
