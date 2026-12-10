using System.Collections;
using UnityEngine;

namespace KT_Audio
{
    public class AudioManager : MonoBehaviour
    {
        private const string MusicVolumeKey = "KT_Audio_MusicVolume";
        private const string MusicEnabledKey = "KT_Audio_MusicEnabled";
        private const string VfxVolumeKey = "KT_Audio_VfxVolume";
        private const string VfxEnabledKey = "KT_Audio_VfxEnabled";

        [Header("Audio Sources")]
        [SerializeField] private AudioSource _musicSource;
        [SerializeField] private AudioSource _sfxSource;
        [SerializeField] private AudioDistortionFilter _musicDistortionFilter;

        [Header("Audio Clips")]
        [SerializeField] private AudioClip _mainThemeClip;
        [SerializeField] private AudioClip _buttonClickClip;
        [SerializeField] private AudioClip _shotClip;
        [SerializeField] private AudioClip _impactClip;
        [SerializeField] private AudioClip _enemyDeathClip;

        [Header("Hit Distortion")]
        [SerializeField, Range(0.3f, 0.5f)] private float _hitDistortionDuration = 0.4f;
        [SerializeField, Range(0.1f, 0.95f)] private float _hitDistortionLevel = 0.72f;

        private Coroutine _distortionRoutine;

        public float MusicVolume { get; private set; } = 0.5f;
        public bool IsMusicEnabled { get; private set; } = true;
        public float VfxVolume { get; private set; } = 0.85f;
        public bool IsVfxEnabled { get; private set; } = true;

        private void Awake()
        {
            LoadSettings();
            ConfigureSources();
        }

        public void SetMusicVolume(float volume)
        {
            MusicVolume = Mathf.Clamp01(volume);
            ApplyMusicSettings();
            SaveSettings();
        }

        public void SetMusicEnabled(bool isEnabled)
        {
            IsMusicEnabled = isEnabled;
            ApplyMusicSettings();
            SaveSettings();
        }

        public void SetVfxVolume(float volume)
        {
            VfxVolume = Mathf.Clamp01(volume);
            ApplyVfxSettings();
            SaveSettings();
        }

        public void SetVfxEnabled(bool isEnabled)
        {
            IsVfxEnabled = isEnabled;
            ApplyVfxSettings();
            SaveSettings();
        }

        public void SaveSettings()
        {
            PlayerPrefs.SetFloat(MusicVolumeKey, MusicVolume);
            PlayerPrefs.SetInt(MusicEnabledKey, IsMusicEnabled ? 1 : 0);
            PlayerPrefs.SetFloat(VfxVolumeKey, VfxVolume);
            PlayerPrefs.SetInt(VfxEnabledKey, IsVfxEnabled ? 1 : 0);
            PlayerPrefs.Save();
        }

        public void PlayButtonClick()
        {
            PlaySfx(_buttonClickClip);
        }

        public void PlayShot()
        {
            PlaySfx(_shotClip);
        }

        public void PlayImpact()
        {
            PlaySfx(_impactClip);
        }

        public void PlayEnemyDeath()
        {
            PlaySfx(_enemyDeathClip);
        }

        public void TriggerMobHitDistortion()
        {
            if (_distortionRoutine != null)
            {
                StopCoroutine(_distortionRoutine);
            }

            _distortionRoutine = StartCoroutine(HitDistortionRoutine());
        }

        private void LoadSettings()
        {
            MusicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolumeKey, 0.5f));
            IsMusicEnabled = PlayerPrefs.GetInt(MusicEnabledKey, 1) == 1;
            VfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(VfxVolumeKey, 0.85f));
            IsVfxEnabled = PlayerPrefs.GetInt(VfxEnabledKey, 1) == 1;
        }

        private void ConfigureSources()
        {
            _musicSource.clip = _mainThemeClip;
            _musicSource.loop = true;
            _musicSource.spatialBlend = 0f;
            ApplyMusicSettings();
            _musicSource.Play();

            _sfxSource.loop = false;
            _sfxSource.spatialBlend = 0f;
            ApplyVfxSettings();

            _musicDistortionFilter.distortionLevel = _hitDistortionLevel;
            _musicDistortionFilter.enabled = false;
        }

        private void ApplyMusicSettings()
        {
            _musicSource.volume = MusicVolume;
            _musicSource.mute = !IsMusicEnabled;
        }

        private void ApplyVfxSettings()
        {
            _sfxSource.volume = VfxVolume;
            _sfxSource.mute = !IsVfxEnabled;
        }

        private void PlaySfx(AudioClip clip)
        {
            if (!IsVfxEnabled)
            {
                return;
            }

            _sfxSource.PlayOneShot(clip);
        }

        private IEnumerator HitDistortionRoutine()
        {
            _musicDistortionFilter.distortionLevel = _hitDistortionLevel;
            _musicDistortionFilter.enabled = true;

            yield return new WaitForSecondsRealtime(_hitDistortionDuration);

            _musicDistortionFilter.enabled = false;
            _distortionRoutine = null;
        }
    }
}
