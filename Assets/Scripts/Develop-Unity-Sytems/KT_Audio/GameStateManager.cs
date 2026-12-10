using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

namespace KT_Audio
{
    public class GameStateManager : MonoBehaviour
    {
        [SerializeField] private int _maxLives = 3;
        [SerializeField] private AudioManager _audioManager;

        public int CurrentLives { get; private set; }
        public int MaxLives => _maxLives;
        public bool IsPaused { get; private set; }
        public bool IsGameOver { get; private set; }

        public event Action<int, int> LivesChanged;
        public event Action<bool> PauseStateChanged;
        public event Action GameOverTriggered;

        private void Awake()
        {
            Time.timeScale = 1f;
            CurrentLives = _maxLives;
            IsPaused = false;
            IsGameOver = false;
        }

        private void Start()
        {
            LivesChanged?.Invoke(CurrentLives, _maxLives);
        }

        private void Update()
        {
            if (!IsGameOver && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                TogglePause();
            }
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
        }

        public void TogglePause()
        {
            SetPaused(!IsPaused);
        }

        public void SetPaused(bool paused)
        {
            if (IsGameOver || IsPaused == paused)
            {
                return;
            }

            IsPaused = paused;
            Time.timeScale = IsPaused ? 0f : 1f;
            PauseStateChanged?.Invoke(IsPaused);
        }

        public void LoseLife()
        {
            if (IsGameOver)
            {
                return;
            }

            CurrentLives = Mathf.Max(0, CurrentLives - 1);
            LivesChanged?.Invoke(CurrentLives, _maxLives);

            if (CurrentLives <= 0)
            {
                IsGameOver = true;
                IsPaused = false;
                Time.timeScale = 0f;
                PauseStateChanged?.Invoke(false);
                GameOverTriggered?.Invoke();
            }
        }

        public void RestartScene()
        {
            Time.timeScale = 1f;
            _audioManager.SaveSettings();

            Scene active = SceneManager.GetActiveScene();
            if (active.buildIndex >= 0)
            {
                SceneManager.LoadScene(active.buildIndex);
                return;
            }

#if UNITY_EDITOR
            EditorSceneManager.LoadSceneInPlayMode(active.path, new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(active.name);
#endif
        }
    }
}
