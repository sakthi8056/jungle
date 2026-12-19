using System;
using System.Collections.Generic;
using UnityEngine;

namespace JungleQuest
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Serializable]
        public class NamedAudioClip
        {
            public string key;
            public AudioClip clip;
        }

        [Header("Audio Clips")]
        [SerializeField] private NamedAudioClip[] ambienceClips;
        [SerializeField] private NamedAudioClip[] sfxClips;

        [Header("Pooling")]
        [SerializeField] private int sfxSourcePoolSize = 10;

        private readonly Dictionary<string, AudioClip> _ambienceMap = new Dictionary<string, AudioClip>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, AudioClip> _sfxMap = new Dictionary<string, AudioClip>(StringComparer.OrdinalIgnoreCase);

        private AudioSource _ambienceA;
        private AudioSource _ambienceB;
        private AudioSource[] _sfxPool;
        private int _sfxIndex;
        private bool _usingSourceA = true;
        private float _fadeSpeed = 1.2f;
        private float _targetAmbienceVol = 0.65f;
        private bool _isFading;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            if (transform.parent == null)
            {
                DontDestroyOnLoad(gameObject);
            }

            BuildLookupTables();
            CreateSources();
            ApplySettings(SaveSystem.Current.settings);
        }

        private void BuildLookupTables()
        {
            _ambienceMap.Clear();
            if (ambienceClips != null)
            {
                for (int i = 0; i < ambienceClips.Length; i++)
                {
                    if (ambienceClips[i] != null && !string.IsNullOrEmpty(ambienceClips[i].key) && ambienceClips[i].clip != null)
                    {
                        _ambienceMap[ambienceClips[i].key] = ambienceClips[i].clip;
                    }
                }
            }

            _sfxMap.Clear();
            if (sfxClips != null)
            {
                for (int i = 0; i < sfxClips.Length; i++)
                {
                    if (sfxClips[i] != null && !string.IsNullOrEmpty(sfxClips[i].key) && sfxClips[i].clip != null)
                    {
                        _sfxMap[sfxClips[i].key] = sfxClips[i].clip;
                    }
                }
            }
        }

        private void CreateSources()
        {
            _ambienceA = gameObject.AddComponent<AudioSource>();
            _ambienceA.loop = true;
            _ambienceA.playOnAwake = false;
            _ambienceA.spatialBlend = 0f;

            _ambienceB = gameObject.AddComponent<AudioSource>();
            _ambienceB.loop = true;
            _ambienceB.playOnAwake = false;
            _ambienceB.spatialBlend = 0f;

            int count = Mathf.Max(4, sfxSourcePoolSize);
            _sfxPool = new AudioSource[count];
            for (int i = 0; i < count; i++)
            {
                AudioSource src = gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0f;
                _sfxPool[i] = src;
            }
        }

        private void Update()
        {
            if (!_isFading) return;

            AudioSource incoming = _usingSourceA ? _ambienceA : _ambienceB;
            AudioSource outgoing = _usingSourceA ? _ambienceB : _ambienceA;

            float dt = Time.unscaledDeltaTime;
            incoming.volume = Mathf.MoveTowards(incoming.volume, _targetAmbienceVol, dt * _fadeSpeed);
            outgoing.volume = Mathf.MoveTowards(outgoing.volume, 0f, dt * _fadeSpeed);

            if (outgoing.volume <= 0.001f && Mathf.Abs(incoming.volume - _targetAmbienceVol) <= 0.005f)
            {
                outgoing.Stop();
                outgoing.volume = 0f;
                incoming.volume = _targetAmbienceVol;
                _isFading = false;
            }
        }

        public void ApplySettings(GameSettingsData settings)
        {
            if (settings == null) return;
            AudioListener.volume = settings.isMuted ? 0f : settings.masterVolume;
            _targetAmbienceVol = settings.isMuted ? 0f : settings.musicVolume * 0.7f;
            AudioSource active = _usingSourceA ? _ambienceA : _ambienceB;
            if (active != null && !_isFading)
            {
                active.volume = _targetAmbienceVol;
            }
        }

        public void PlayAmbience(string key)
        {
            if (string.IsNullOrEmpty(key)) return;
            AudioClip clip;
            if (!_ambienceMap.TryGetValue(key, out clip) || clip == null) return;

            AudioSource current = _usingSourceA ? _ambienceA : _ambienceB;
            if (current != null && current.isPlaying && current.clip == clip)
            {
                return;
            }

            _usingSourceA = !_usingSourceA;
            AudioSource next = _usingSourceA ? _ambienceA : _ambienceB;
            next.clip = clip;
            next.volume = 0f;
            next.Play();
            _isFading = true;
        }

        public void PlaySfx(string key, float volumeScale = 1f, float pitchJitter = 0.05f)
        {
            if (string.IsNullOrEmpty(key) || _sfxPool == null || _sfxPool.Length == 0) return;
            GameSettingsData settings = SaveSystem.Current.settings;
            if (settings.isMuted || settings.sfxVolume <= 0.001f) return;

            AudioClip clip;
            if (!_sfxMap.TryGetValue(key, out clip) || clip == null) return;

            AudioSource src = _sfxPool[_sfxIndex];
            _sfxIndex = (_sfxIndex + 1) % _sfxPool.Length;

            src.clip = clip;
            src.volume = Mathf.Clamp01(settings.sfxVolume * volumeScale);
            src.pitch = pitchJitter > 0f ? UnityEngine.Random.Range(1f - pitchJitter, 1f + pitchJitter) : 1f;
            src.Play();
        }

        public void PlayFootstep(bool isWood)
        {
            if (isWood)
            {
                PlaySfx("Footstep_Wood_1", 0.42f, 0.08f);
            }
            else
            {
                PlaySfx(UnityEngine.Random.value > 0.5f ? "Footstep_Dirt_1" : "Footstep_Dirt_2", 0.36f, 0.08f);
            }
        }

        public void RegisterClips(NamedAudioClip[] newAmbience, NamedAudioClip[] newSfx)
        {
            ambienceClips = newAmbience;
            sfxClips = newSfx;
            BuildLookupTables();
        }
    }
}
