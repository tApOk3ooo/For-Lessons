using UnityEngine;
using UnityEngine.UI;

namespace KT_Audio
{
    public class AudioGameUI : MonoBehaviour
    {
        [Header("Core")]
        [SerializeField] private GameStateManager _gameStateManager;
        [SerializeField] private AudioManager _audioManager;

        [Header("HUD")]
        [SerializeField] private Text _livesText;

        [Header("Pause Menu")]
        [SerializeField] private GameObject _pausePanel;
        [SerializeField] private Slider _musicSlider;
        [SerializeField] private Toggle _musicRadioToggle;
        [SerializeField] private Slider _vfxSlider;
        [SerializeField] private Toggle _vfxRadioToggle;
        [SerializeField] private Button _resumeButton;

        [Header("Game Over")]
        [SerializeField] private GameObject _gameOverPanel;
        [SerializeField] private Button _restartButton;

        private void Awake()
        {
            _resumeButton.onClick.AddListener(OnResumeButtonClicked);
            _restartButton.onClick.AddListener(OnRestartClicked);

            _musicSlider.onValueChanged.AddListener(OnMusicSliderChanged);
            _musicRadioToggle.onValueChanged.AddListener(OnMusicRadioToggled);
            _vfxSlider.onValueChanged.AddListener(OnVfxSliderChanged);
            _vfxRadioToggle.onValueChanged.AddListener(OnVfxRadioToggled);
        }

        private void OnEnable()
        {
            _gameStateManager.LivesChanged += UpdateLives;
            _gameStateManager.PauseStateChanged += HandlePauseChanged;
            _gameStateManager.GameOverTriggered += HandleGameOver;
        }

        private void OnDisable()
        {
            _gameStateManager.LivesChanged -= UpdateLives;
            _gameStateManager.PauseStateChanged -= HandlePauseChanged;
            _gameStateManager.GameOverTriggered -= HandleGameOver;
        }

        private void Start()
        {
            _pausePanel.SetActive(false);
            _gameOverPanel.SetActive(false);

            SyncAudioControls();

            UpdateLives(_gameStateManager.CurrentLives, _gameStateManager.MaxLives);
        }

        private void SyncAudioControls()
        {
            _musicSlider.SetValueWithoutNotify(_audioManager.MusicVolume);
            _musicRadioToggle.SetIsOnWithoutNotify(_audioManager.IsMusicEnabled);
            _vfxSlider.SetValueWithoutNotify(_audioManager.VfxVolume);
            _vfxRadioToggle.SetIsOnWithoutNotify(_audioManager.IsVfxEnabled);
        }

        private void UpdateLives(int current, int max)
        {
            _livesText.text = $"Жизни: {current} / {max}";
        }

        private void HandlePauseChanged(bool isPaused)
        {
            _pausePanel.SetActive(isPaused);

            if (isPaused)
            {
                SyncAudioControls();
            }
        }

        private void HandleGameOver()
        {
            _pausePanel.SetActive(false);
            _gameOverPanel.SetActive(true);
        }

        private void OnResumeButtonClicked()
        {
            _audioManager.PlayButtonClick();
            _gameStateManager.SetPaused(false);
        }

        private void OnRestartClicked()
        {
            _audioManager.PlayButtonClick();
            _gameStateManager.RestartScene();
        }

        private void OnMusicSliderChanged(float value)
        {
            _audioManager.SetMusicVolume(value);
        }

        private void OnMusicRadioToggled(bool isOn)
        {
            _audioManager.SetMusicEnabled(isOn);
            _audioManager.PlayButtonClick();
        }

        private void OnVfxSliderChanged(float value)
        {
            _audioManager.SetVfxVolume(value);
        }

        private void OnVfxRadioToggled(bool isOn)
        {
            _audioManager.SetVfxEnabled(isOn);
            _audioManager.PlayButtonClick();
        }
    }
}
