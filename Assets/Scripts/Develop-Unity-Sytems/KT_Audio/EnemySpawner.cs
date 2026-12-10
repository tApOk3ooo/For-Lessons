using UnityEngine;

namespace KT_Audio
{
    public class EnemySpawner : MonoBehaviour
    {
        [Header("Spawn Config")]
        [SerializeField] private Enemy _enemyPrefab;
        [SerializeField] private Transform _playerTarget;
        [SerializeField] private GameStateManager _gameStateManager;
        [SerializeField] private AudioManager _audioManager;

        [Header("Timing & Area")]
        [SerializeField] private float _spawnInterval = 2f;
        [SerializeField] private float _spawnRangeX = 6.5f;
        [SerializeField] private float _spawnZ = 20f;
        [SerializeField] private float _spawnY = 0.55f;

        private float _spawnTimer;

        private void Update()
        {
            if (_gameStateManager.IsPaused || _gameStateManager.IsGameOver)
            {
                return;
            }

            _spawnTimer -= Time.deltaTime;

            if (_spawnTimer <= 0f)
            {
                _spawnTimer = _spawnInterval;
                SpawnMob();
            }
        }

        private void SpawnMob()
        {
            Vector3 spawnPosition = new Vector3(Random.Range(-_spawnRangeX, _spawnRangeX), _spawnY, _spawnZ);

            Enemy enemy = Instantiate(_enemyPrefab, spawnPosition, Quaternion.Euler(0f, 180f, 0f));
            enemy.Initialize(_playerTarget, _gameStateManager, _audioManager);
        }
    }
}
