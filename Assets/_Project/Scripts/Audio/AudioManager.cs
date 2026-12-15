using System.Collections.Generic;
using DG.Tweening;
using Elevator.Core.Audio;
using Elevator.Core.Settings;
using UnityEngine;

namespace Elevator.Audio
{
    /// <summary>
    /// Persistent audio router. Listens to the SFX and ambience channels and plays the
    /// library clips. Volumes: Master = AudioListener (GameSettings), Music/Ambience and
    /// SFX = per-source volume, updated live when settings change.
    /// </summary>
    public sealed class AudioManager : MonoBehaviour
    {
        private sealed class Voice
        {
            public AudioSource Source;
            public float BaseVolume;
        }

        private AudioConfigSO _config;
        private readonly List<Voice> _sfx = new List<Voice>();
        private readonly Dictionary<SoundId, float> _lastPlayed = new Dictionary<SoundId, float>();
        private Voice _ambienceA, _ambienceB;
        private Voice _ambienceCurrent;
        private SoundId _ambienceId = SoundId.None;
        private int _nextVoice;

        public static AudioManager Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            if (Instance != null) return;
            var config = Resources.Load<AudioConfigSO>(AudioConfigSO.ResourcePath);
            if (config == null)
            {
                Debug.LogWarning("[Audio] Resources/AudioConfig not found. Run Elevator/Setup/Build All.");
                return;
            }
            var go = new GameObject("[AudioManager]");
            DontDestroyOnLoad(go);
            go.AddComponent<AudioManager>().Init(config);
        }

        private void Init(AudioConfigSO config)
        {
            Instance = this;
            _config = config;
            for (int i = 0; i < Mathf.Max(1, config.SfxVoices); i++) _sfx.Add(CreateVoice($"SFX_{i}", false));
            _ambienceA = CreateVoice("Ambience_A", true);
            _ambienceB = CreateVoice("Ambience_B", true);

            if (config.SfxChannel != null) config.SfxChannel.Raised += PlaySfx;
            SfxGate.Changed += OnSfxGate;
            if (config.AmbienceChannel != null) config.AmbienceChannel.Raised += PlayAmbience;
            GameSettings.Changed += ApplyVolumes;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_config == null) return;
            if (_config.SfxChannel != null) _config.SfxChannel.Raised -= PlaySfx;
            SfxGate.Changed -= OnSfxGate;
            if (_config.AmbienceChannel != null) _config.AmbienceChannel.Raised -= PlayAmbience;
            GameSettings.Changed -= ApplyVolumes;
        }

        private Voice CreateVoice(string name, bool loop)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            source.ignoreListenerPause = false;
            return new Voice { Source = source };
        }

        // ------------------------------------------------------------- UI buttons

        // Every UI button clicks with the same sound. Buttons made at runtime (rebind rows,
        // reward cards) are picked up by the periodic scan. A button that already plays the
        // click itself is not doubled: the library's MinInterval drops the second play.
        private readonly HashSet<int> _wiredButtons = new HashSet<int>();
        private float _nextButtonScan;

        private void Update()
        {
            if (Time.unscaledTime < _nextButtonScan) return;
            _nextButtonScan = Time.unscaledTime + 0.5f;
            foreach (UnityEngine.UI.Button b in FindObjectsByType<UnityEngine.UI.Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!_wiredButtons.Add(b.GetInstanceID())) continue;
                b.onClick.AddListener(PlayButtonClick);
            }
        }

        private void PlayButtonClick() => PlaySfx(SoundId.UiClick);

        // ------------------------------------------------------------------ SFX

        public void PlaySfx(SoundId id)
        {
            if (id == SoundId.None || _config.Library == null || SfxGate.Muted) return;
            if (!_config.Library.TryGet(id, out SoundEntry entry)) return;

            float now = Time.unscaledTime;
            if (_lastPlayed.TryGetValue(id, out float last) && now - last < entry.MinInterval) return;
            _lastPlayed[id] = now;

            Voice voice = NextFreeVoice();
            voice.BaseVolume = entry.Volume;
            voice.Source.clip = entry.PickClip();
            voice.Source.pitch = Random.Range(entry.PitchMin, Mathf.Max(entry.PitchMin, entry.PitchMax));
            voice.Source.volume = entry.Volume * GameSettings.SfxVolume;
            voice.Source.Play();
        }

        // Cutscene starts: cut every effect still ringing (sirens, footsteps, hits).
        private void OnSfxGate(bool muted)
        {
            if (!muted) return;
            foreach (Voice v in _sfx) if (v.Source.isPlaying) v.Source.Stop();
        }

        private Voice NextFreeVoice()
        {
            for (int i = 0; i < _sfx.Count; i++)
            {
                Voice v = _sfx[(_nextVoice + i) % _sfx.Count];
                if (!v.Source.isPlaying)
                {
                    _nextVoice = (_nextVoice + i + 1) % _sfx.Count;
                    return v;
                }
            }
            // All busy: steal the next one in the ring (roughly the oldest).
            Voice stolen = _sfx[_nextVoice];
            _nextVoice = (_nextVoice + 1) % _sfx.Count;
            return stolen;
        }

        // ------------------------------------------------------------------ ambience

        public void PlayAmbience(SoundId id)
        {
            if (id == _ambienceId) return;
            _ambienceId = id;
            float fade = _config.AmbienceFadeSeconds;

            Voice old = _ambienceCurrent;
            if (old != null) FadeVoice(old, 0f, fade, stopAtEnd: true);

            // Same track under another name (one soundtrack for explore / combat / boss): keep it
            // playing instead of crossfading into a restart.
            if (old != null && id != SoundId.None && _config.Library != null && _config.Library.TryGet(id, out SoundEntry same)
                && same.Clip != null && old.Source.clip == same.Clip && old.Source.isPlaying)
            {
                old.Source.DOKill();
                old.BaseVolume = same.Volume;
                FadeVoice(old, same.Volume * GameSettings.MusicVolume, fade, stopAtEnd: false);
                return;
            }

            if (id == SoundId.None || _config.Library == null || !_config.Library.TryGet(id, out SoundEntry entry))
            {
                _ambienceCurrent = null;
                return;
            }

            Voice next = old == _ambienceA ? _ambienceB : _ambienceA;
            next.Source.DOKill();
            next.BaseVolume = entry.Volume;
            next.Source.clip = entry.Clip;
            next.Source.pitch = 1f;
            next.Source.volume = 0f;
            next.Source.Play();
            FadeVoice(next, entry.Volume * GameSettings.MusicVolume, fade, stopAtEnd: false);
            _ambienceCurrent = next;
        }

        private static void FadeVoice(Voice voice, float target, float duration, bool stopAtEnd)
        {
            AudioSource s = voice.Source;
            s.DOKill();
            DOTween.To(() => s.volume, v => s.volume = v, target, duration)
                .SetUpdate(true)
                .SetTarget(s)
                .OnComplete(() => { if (stopAtEnd) s.Stop(); });
        }

        // ------------------------------------------------------------------ volumes

        private void ApplyVolumes()
        {
            float sfx = GameSettings.SfxVolume;
            foreach (Voice v in _sfx)
            {
                if (v.Source.isPlaying) v.Source.volume = v.BaseVolume * sfx;
            }
            if (_ambienceCurrent != null)
            {
                _ambienceCurrent.Source.DOKill();
                _ambienceCurrent.Source.volume = _ambienceCurrent.BaseVolume * GameSettings.MusicVolume;
            }
        }
    }
}
