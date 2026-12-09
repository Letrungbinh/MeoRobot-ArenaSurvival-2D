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

        [Range(0f, 1f)]
        [SerializeField] private float masterBgmVolume = 0.35f;

        [SerializeField] private bool bgmEnabled = true;

        private const string SfxVolumePrefKey = "ArenaSurvival_SFXVol";
        private const string BgmVolumePrefKey = "ArenaSurvival_BGMVol";
        private const string BgmEnabledPrefKey = "ArenaSurvival_BGMEnabled";
        private const int SampleRate = 22050;

        private AudioSource _sfxSource;
        private AudioSource _bgmSource;
        private float _pauseDuckScale = 1f;
        private float _bgmDuckScale = 1f;

        public float MasterSfxVolume => masterSfxVolume;
        public float MasterBgmVolume => masterBgmVolume;
        public bool IsBgmEnabled => bgmEnabled;
        private AudioClip _bgmClip;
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
            masterBgmVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(BgmVolumePrefKey, masterBgmVolume));
            bgmEnabled = PlayerPrefs.GetInt(BgmEnabledPrefKey, bgmEnabled ? 1 : 0) == 1;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;

            _bgmSource = gameObject.AddComponent<AudioSource>();
            _bgmSource.playOnAwake = false;
            _bgmSource.loop = true;
            _bgmSource.spatialBlend = 0f;

            SynthesizeAllClips();
            _bgmClip = CreateProceduralSynthwaveBgm("BGM_CyberCatStreetLoop");
            _bgmSource.clip = _bgmClip;
            UpdateBgmSourceVolume();
        }

        private void Start()
        {
            EnsureBgmPlaying();
        }

        public void EnsureBgmPlaying()
        {
            if (_bgmSource == null || _bgmClip == null) return;
            UpdateBgmSourceVolume();

            if (bgmEnabled && masterBgmVolume > 0.005f)
            {
                if (!_bgmSource.isPlaying)
                {
                    _bgmSource.Play();
                }
            }
            else if (_bgmSource.isPlaying)
            {
                _bgmSource.Pause();
            }
        }

        public void SetMasterVolume(float volume)
        {
            masterSfxVolume = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat(SfxVolumePrefKey, masterSfxVolume);
            PlayerPrefs.Save();
        }

        public void SetBgmVolume(float volume)
        {
            masterBgmVolume = Mathf.Clamp01(volume);
            if (masterBgmVolume > 0.005f && !bgmEnabled)
            {
                bgmEnabled = true;
                PlayerPrefs.SetInt(BgmEnabledPrefKey, 1);
            }

            PlayerPrefs.SetFloat(BgmVolumePrefKey, masterBgmVolume);
            PlayerPrefs.Save();
            EnsureBgmPlaying();
        }

        public void SetBgmEnabled(bool enabled)
        {
            bgmEnabled = enabled;
            PlayerPrefs.SetInt(BgmEnabledPrefKey, bgmEnabled ? 1 : 0);
            PlayerPrefs.Save();
            EnsureBgmPlaying();
        }

        public bool ToggleBgmEnabled()
        {
            SetBgmEnabled(!bgmEnabled);
            return bgmEnabled;
        }

        public void SetPausedDucking(bool isPaused)
        {
            _pauseDuckScale = isPaused ? 0.5f : 1f;
            _bgmDuckScale = isPaused ? 0.45f : 1f;
            UpdateBgmSourceVolume();
        }

        private void UpdateBgmSourceVolume()
        {
            if (_bgmSource == null) return;
            _bgmSource.volume = bgmEnabled ? (masterBgmVolume * _bgmDuckScale * 0.55f) : 0f;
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
            // Unlock WebGL BGM smoothly on any user-triggered SFX if autoplay was initially gated by browser
            if (bgmEnabled && masterBgmVolume > 0.005f && _bgmSource != null && !_bgmSource.isPlaying)
            {
                _bgmSource.Play();
            }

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

        /// <summary>
        /// Synthesizes a light, upbeat 16-second (8-bar @ 120 BPM) seamless retro-electronic BGM loop
        /// in A minor (Am -> F -> C -> G) with warm synth bass, bell arpeggio, playful arcade lead, and soft drums.
        /// Zero external audio files required — ideal for lightweight WebGL builds.
        /// </summary>
        private static AudioClip CreateProceduralSynthwaveBgm(string clipName)
        {
            const int totalSteps = 128; // 8 bars * 16 sixteenth-note steps @ 120 BPM = 16.0 seconds exact
            const float stepSec = 0.125f;
            int samplesPerStep = Mathf.RoundToInt(stepSec * SampleRate);
            int totalSamples = totalSteps * samplesPerStep;
            float[] mix = new float[totalSamples];

            // Chord roots (MIDI notes): Am (2 bars), F (2 bars), C (2 bars), G (2 bars)
            int[] bassRoots = { 45, 45, 41, 41, 48, 48, 43, 43 }; // A2, F2, C3, G2
            int[][] arpChords =
            {
                new[] { 57, 60, 64, 69 }, // Am
                new[] { 57, 60, 64, 69 },
                new[] { 53, 57, 60, 65 }, // F
                new[] { 53, 57, 60, 65 },
                new[] { 60, 64, 67, 72 }, // C
                new[] { 60, 64, 67, 72 },
                new[] { 55, 59, 62, 67 }, // G
                new[] { 55, 59, 62, 67 }
            };

            // Playful, melodic 8-bar lead (MIDI notes per 8th-note slot, 0 = rest, 64 slots total)
            int[] leadMelody =
            {
                // Bar 1-2 (Am)
                69, 0, 72, 76, 74, 0, 72, 0,
                69, 0, 64, 67, 69, 0, 0,  0,
                // Bar 3-4 (F)
                65, 0, 69, 72, 74, 0, 72, 0,
                69, 0, 65, 0,  0,  0, 0,  0,
                // Bar 5-6 (C)
                72, 0, 76, 79, 76, 0, 74, 0,
                72, 0, 67, 72, 74, 0, 0,  0,
                // Bar 7-8 (G -> resolves cleanly back to Am)
                74, 0, 71, 74, 76, 0, 74, 71,
                67, 0, 71, 0,  0,  0, 0,  0
            };

            uint noiseSeed = 0x5A17C321u;

            // Layer 1: Warm pulsing 8th-note Synth Bass
            for (int eighth = 0; eighth < 64; eighth++)
            {
                int bar = eighth / 8;
                int root = bassRoots[bar];
                int midi = (eighth % 2 == 1) ? root + 12 : root;
                float freq = MidiToFreq(midi);
                int start = eighth * samplesPerStep * 2;
                int len = Mathf.RoundToInt(samplesPerStep * 1.85f);
                float phase = 0f;

                for (int j = 0; j < len && (start + j) < totalSamples; j++)
                {
                    float t = (float)j / len;
                    phase += (2f * Mathf.PI * freq) / SampleRate;
                    float env = Mathf.Min(1f, j / 90f) * Mathf.Exp(-t * 2.6f);
                    float wave = Mathf.Sin(phase) * 0.78f + Mathf.Sin(phase * 2f) * 0.22f;
                    mix[start + j] += wave * env * 0.26f;
                }
            }

            // Layer 2: Soft sparkling 16th-note Bell Arpeggio
            for (int step = 0; step < totalSteps; step++)
            {
                int bar = step / 16;
                int[] chord = arpChords[bar];
                int midi = chord[step % 4];
                float freq = MidiToFreq(midi);
                int start = step * samplesPerStep;
                int len = Mathf.RoundToInt(samplesPerStep * 1.35f);
                float phase = 0f;

                for (int j = 0; j < len && (start + j) < totalSamples; j++)
                {
                    float t = (float)j / len;
                    phase += (2f * Mathf.PI * freq) / SampleRate;
                    float env = Mathf.Min(1f, j / 70f) * Mathf.Exp(-t * 4.4f);
                    float tri = (2f / Mathf.PI) * Mathf.Asin(Mathf.Sin(phase));
                    float wave = Mathf.Sin(phase) * 0.65f + tri * 0.35f;
                    mix[start + j] += wave * env * 0.14f;
                }
            }

            // Layer 3: Catchy Retro Arcade Lead Melody
            for (int eighth = 0; eighth < leadMelody.Length; eighth++)
            {
                int midi = leadMelody[eighth];
                if (midi <= 0) continue;

                float baseFreq = MidiToFreq(midi);
                int start = eighth * samplesPerStep * 2;
                int len = Mathf.RoundToInt(samplesPerStep * 2.5f);
                float phase = 0f;

                for (int j = 0; j < len && (start + j) < totalSamples; j++)
                {
                    float t = (float)j / len;
                    float vib = 1f + Mathf.Sin(j * (2f * Mathf.PI * 5.2f / SampleRate)) * 0.004f;
                    phase += (2f * Mathf.PI * baseFreq * vib) / SampleRate;
                    float attack = Mathf.Min(1f, j / 140f);
                    float decay = Mathf.Exp(-t * 2.2f) * (1f - t * 0.35f);
                    float tri = (2f / Mathf.PI) * Mathf.Asin(Mathf.Sin(phase));
                    float wave = tri * 0.62f + Mathf.Sin(phase) * 0.28f + Mathf.Sin(phase * 2f) * 0.10f;
                    mix[start + j] += wave * attack * decay * 0.19f;
                }
            }

            // Layer 4: Light Electronic Drum Groove (Kick on 1 & 3, Soft Snare on 2 & 4, Crisp Off-beat Hi-Hat)
            for (int step = 0; step < totalSteps; step++)
            {
                int stepInBar = step % 16;
                int start = step * samplesPerStep;

                if (stepInBar == 0 || stepInBar == 8)
                {
                    // Warm Kick
                    int len = Mathf.RoundToInt(0.11f * SampleRate);
                    float phase = 0f;
                    for (int j = 0; j < len && (start + j) < totalSamples; j++)
                    {
                        float t = (float)j / len;
                        float freq = Mathf.Lerp(132f, 44f, Mathf.Pow(t, 0.45f));
                        phase += (2f * Mathf.PI * freq) / SampleRate;
                        float env = Mathf.Exp(-t * 5.2f);
                        mix[start + j] += Mathf.Sin(phase) * env * 0.30f;
                    }
                }
                else if (stepInBar == 4 || stepInBar == 12)
                {
                    // Soft Snare
                    int len = Mathf.RoundToInt(0.085f * SampleRate);
                    float phase = 0f;
                    float lp = 0f;
                    for (int j = 0; j < len && (start + j) < totalSamples; j++)
                    {
                        float t = (float)j / len;
                        phase += (2f * Mathf.PI * 195f) / SampleRate;
                        noiseSeed = noiseSeed * 1664525u + 1013904223u;
                        float n = ((noiseSeed >> 16) / 32768f) - 1f;
                        lp = lp * 0.65f + n * 0.35f;
                        float env = Mathf.Exp(-t * 6.5f);
                        mix[start + j] += (Mathf.Sin(phase) * 0.35f + lp * 0.65f) * env * 0.17f;
                    }
                }
                else if (stepInBar % 2 == 1 || stepInBar == 2 || stepInBar == 6 || stepInBar == 10 || stepInBar == 14)
                {
                    // Subtle Crisp Hi-Hat
                    int len = Mathf.RoundToInt(0.028f * SampleRate);
                    float prev = 0f;
                    for (int j = 0; j < len && (start + j) < totalSamples; j++)
                    {
                        float t = (float)j / len;
                        noiseSeed = noiseSeed * 1664525u + 1013904223u;
                        float n = ((noiseSeed >> 16) / 32768f) - 1f;
                        float hp = n - prev;
                        prev = n;
                        float accent = (stepInBar % 4 == 2) ? 0.085f : 0.042f;
                        mix[start + j] += hp * Mathf.Exp(-t * 9f) * accent;
                    }
                }
            }

            // Soft saturation limiter + 6ms seamless loop edge fade
            int loopFade = Mathf.Max(1, Mathf.FloorToInt(0.006f * SampleRate));
            for (int i = 0; i < totalSamples; i++)
            {
                float x = mix[i];
                float soft = x / (1f + 0.35f * Mathf.Abs(x));
                mix[i] = Mathf.Clamp(soft * ComputeFadeEnvelope(i, totalSamples, loopFade), -0.95f, 0.95f);
            }

            var clip = AudioClip.Create(clipName, totalSamples, 1, SampleRate, false);
            clip.SetData(mix, 0);
            return clip;
        }

        private static float MidiToFreq(int midiNote)
        {
            return 440f * Mathf.Pow(2f, (midiNote - 69) / 12f);
        }
    }
}
