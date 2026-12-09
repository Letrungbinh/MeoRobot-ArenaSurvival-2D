using UnityEngine;

namespace ArenaSurvival
{
    /// <summary>
    /// Procedural arcade sound synthesizer using AudioClip.Create (zero external audio files,
    /// tiny WebGL footprint, clean 5 ms fade envelopes to prevent clicks).
    /// </summary>
    public class SoundManager : MonoBehaviour
    {
        public static SoundManager Instance { get; private set; }

        [Header("Gain Settings")]
        [Range(0f, 1f)]
        [SerializeField] private float masterSfxVolume = 0.45f;

        private const string SfxVolumePrefKey = "ArenaSurvival_SFXVol";
        private const int SampleRate = 22050;

        private AudioSource _sfxSource;
        private float _pauseDuckScale = 1f;

        public float MasterSfxVolume => masterSfxVolume;
        private AudioClip _shootClip;
        private AudioClip _hitClip;
        private AudioClip _enemyDeathClip;
        private AudioClip _expPickupClip;
        private AudioClip _levelUpClip;
        private AudioClip _playerHurtClip;
        private AudioClip _uiClickClip;
        private AudioClip _powerupClip;
        private AudioClip _shieldBlockClip;
        private AudioClip _shotgunClip;
        private AudioClip _laserClip;
        private AudioClip _novaClip;
        private AudioClip _victoryClip;
        private AudioClip _bossWarningClip;

        private float _lastPickupTime;
        private int _pickupComboStep;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            masterSfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxVolumePrefKey, masterSfxVolume));

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;

            SynthesizeAllClips();
        }

        public void SetMasterVolume(float volume)
        {
            masterSfxVolume = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat(SfxVolumePrefKey, masterSfxVolume);
        }

        public void SetPausedDucking(bool isPaused)
        {
            _pauseDuckScale = isPaused ? 0.5f : 1f;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void SynthesizeAllClips()
        {
            _shootClip = CreateSweepClip("SFX_Shoot", 0.065f, 760f, 290f, waveform: 1, volume: 0.30f);
            _hitClip = CreateSweepClip("SFX_Hit", 0.045f, 320f, 130f, waveform: 2, volume: 0.28f);
            _enemyDeathClip = CreateDeathClip("SFX_EnemyDeath", 0.12f, volume: 0.42f);
            _expPickupClip = CreateSweepClip("SFX_ExpPickup", 0.09f, 880f, 1340f, waveform: 0, volume: 0.34f);
            _levelUpClip = CreateArpeggioClip("SFX_LevelUp", new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.095f, volume: 0.45f);
            _playerHurtClip = CreateSweepClip("SFX_PlayerHurt", 0.14f, 190f, 75f, waveform: 1, volume: 0.50f);
            _uiClickClip = CreateSweepClip("SFX_UiClick", 0.035f, 950f, 620f, waveform: 0, volume: 0.35f);
            _powerupClip = CreateArpeggioClip("SFX_Powerup", new[] { 659.25f, 880f, 1174.66f }, 0.065f, volume: 0.42f);
            _shieldBlockClip = CreateSweepClip("SFX_ShieldBlock", 0.08f, 1280f, 640f, waveform: 0, volume: 0.38f);
            _shotgunClip = CreateDeathClip("SFX_Shotgun", 0.11f, volume: 0.44f);
            _laserClip = CreateSweepClip("SFX_Laser", 0.11f, 1480f, 420f, waveform: 1, volume: 0.34f);
            _novaClip = CreateSweepClip("SFX_Nova", 0.13f, 520f, 980f, waveform: 0, volume: 0.38f);
            _victoryClip = CreateArpeggioClip("SFX_Victory", new[] { 523.25f, 659.25f, 783.99f, 1046.5f, 1318.51f }, 0.10f, volume: 0.52f);
            _bossWarningClip = CreateSweepClip("SFX_BossWarning", 0.34f, 165f, 110f, waveform: 1, volume: 0.52f);
        }

        public void PlayShoot()
        {
            PlayClip(_shootClip, 0.38f, Random.Range(0.92f, 1.08f));
        }

        public void PlayHit()
        {
            PlayClip(_hitClip, 0.32f, Random.Range(0.90f, 1.12f));
        }

        public void PlayEnemyDeath()
        {
            PlayClip(_enemyDeathClip, 0.48f, Random.Range(0.88f, 1.14f));
        }

        public void PlayExpPickup()
        {
            if (Time.unscaledTime - _lastPickupTime < 0.45f)
            {
                _pickupComboStep = Mathf.Min(_pickupComboStep + 1, 8);
            }
            else
            {
                _pickupComboStep = 0;
            }

            _lastPickupTime = Time.unscaledTime;
            float pitch = 1f + (_pickupComboStep * 0.045f) + Random.Range(-0.02f, 0.02f);
            PlayClip(_expPickupClip, 0.44f, pitch);
        }

        public void PlayLevelUp()
        {
            PlayClip(_levelUpClip, 0.65f, 1f);
        }

        public void PlayPlayerHurt()
        {
            PlayClip(_playerHurtClip, 0.65f, Random.Range(0.94f, 1.04f));
        }

        public void PlayUiClick()
        {
            PlayClip(_uiClickClip, 0.55f, 1f);
        }

        public void PlayPowerup()
        {
            PlayClip(_powerupClip, 0.58f, Random.Range(0.96f, 1.04f));
        }

        public void PlayShieldBlock()
        {
            PlayClip(_shieldBlockClip, 0.48f, Random.Range(0.92f, 1.12f));
        }

        public void PlayShotgun()
        {
            PlayClip(_shotgunClip, 0.52f, Random.Range(0.90f, 1.08f));
        }

        public void PlayLaser()
        {
            PlayClip(_laserClip, 0.46f, Random.Range(0.95f, 1.06f));
        }

        public void PlayNova()
        {
            PlayClip(_novaClip, 0.48f, Random.Range(0.94f, 1.06f));
        }

        public void PlayVictory()
        {
            PlayClip(_victoryClip, 0.72f, 1f);
        }

        public void PlayBossWarning()
        {
            PlayClip(_bossWarningClip, 0.70f, 1f);
        }

        private void PlayClip(AudioClip clip, float volumeScale, float pitch)
        {
            if (_sfxSource == null || clip == null || masterSfxVolume <= 0.001f) return;
            _sfxSource.pitch = pitch;
            _sfxSource.PlayOneShot(clip, masterSfxVolume * _pauseDuckScale * volumeScale);
        }

        private static AudioClip CreateSweepClip(string name, float duration, float startFreq, float endFreq, int waveform, float volume)
        {
            int samples = Mathf.Max(64, Mathf.CeilToInt(duration * SampleRate));
            float[] data = new float[samples];
            float phase = 0f;
            int fadeSamples = Mathf.Max(1, Mathf.FloorToInt(0.005f * SampleRate));

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float freq = Mathf.Lerp(startFreq, endFreq, t);
                phase += (2f * Mathf.PI * freq) / SampleRate;

                float raw = waveform switch
                {
                    1 => Mathf.Sign(Mathf.Sin(phase)) * 0.55f + Mathf.Sin(phase) * 0.45f,
                    2 => Mathf.Sin(phase) * 0.6f + (((i * 1103515245 + 12345) & 0x7fff) / 16384f - 1f) * 0.4f,
                    _ => Mathf.Sin(phase)
                };

                float decay = 1f - t;
                float env = ComputeFadeEnvelope(i, samples, fadeSamples) * decay;
                data[i] = raw * env * volume;
            }

            var clip = AudioClip.Create(name, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateDeathClip(string name, float duration, float volume)
        {
            int samples = Mathf.Max(64, Mathf.CeilToInt(duration * SampleRate));
            float[] data = new float[samples];
            float phase = 0f;
            int fadeSamples = Mathf.Max(1, Mathf.FloorToInt(0.005f * SampleRate));
            uint seed = 0x12345678u;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float freq = Mathf.Lerp(260f, 70f, t);
                phase += (2f * Mathf.PI * freq) / SampleRate;

                seed = seed * 1664525u + 1013904223u;
                float noise = ((seed >> 16) / 32768f) - 1f;
                float tone = Mathf.Sin(phase);
                float env = ComputeFadeEnvelope(i, samples, fadeSamples) * Mathf.Pow(1f - t, 1.35f);

                data[i] = (tone * 0.55f + noise * 0.45f) * env * volume;
            }

            var clip = AudioClip.Create(name, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateArpeggioClip(string name, float[] notes, float noteDuration, float volume)
        {
            float totalDuration = notes.Length * noteDuration + 0.14f;
            int samples = Mathf.CeilToInt(totalDuration * SampleRate);
            float[] data = new float[samples];
            int fadeSamples = Mathf.Max(1, Mathf.FloorToInt(0.005f * SampleRate));

            for (int n = 0; n < notes.Length; n++)
            {
                int startSample = Mathf.FloorToInt(n * noteDuration * SampleRate);
                int lenSamples = Mathf.FloorToInt((noteDuration + 0.12f) * SampleRate);
                float phase = 0f;

                for (int j = 0; j < lenSamples && (startSample + j) < samples; j++)
                {
                    float t = (float)j / lenSamples;
                    phase += (2f * Mathf.PI * notes[n]) / SampleRate;
                    float wave = Mathf.Sin(phase) * 0.75f + Mathf.Sin(phase * 2f) * 0.25f;
                    float env = ComputeFadeEnvelope(j, lenSamples, fadeSamples) * (1f - t * 0.85f);
                    data[startSample + j] = Mathf.Clamp(data[startSample + j] + wave * env * volume, -1f, 1f);
                }
            }

            var clip = AudioClip.Create(name, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static float ComputeFadeEnvelope(int index, int total, int fadeSamples)
        {
            if (index < fadeSamples) return (float)index / fadeSamples;
            int fromEnd = total - 1 - index;
            if (fromEnd < fadeSamples) return (float)fromEnd / fadeSamples;
            return 1f;
        }
    }
}
