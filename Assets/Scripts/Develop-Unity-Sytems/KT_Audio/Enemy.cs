using UnityEngine;

namespace KT_Audio
{
    [RequireComponent(typeof(Rigidbody), typeof(Collider))]
    public class Enemy : MonoBehaviour
    {
        [SerializeField] private float _moveSpeed = 3.2f;
        [SerializeField, Range(2f, 3f)] private float _damageRadius = 2.5f;
        [SerializeField] private float _destroyAfterDeathDelay = 1.5f;
        [SerializeField] private Rigidbody _rigidbody;
        [SerializeField] private Collider _collider;

        private Transform _playerTarget;
        private GameStateManager _gameStateManager;
        private AudioManager _audioManager;

        public bool IsDead { get; private set; }

        public void Initialize(Transform playerTarget, GameStateManager gameFlowManager, AudioManager audioManager)
        {
            _playerTarget = playerTarget;
            _gameStateManager = gameFlowManager;
            _audioManager = audioManager;
        }

        private void Update()
        {
            if (IsDead || _gameStateManager.IsPaused || _gameStateManager.IsGameOver)
            {
                return;
            }

            Vector3 targetPos = new Vector3(_playerTarget.position.x, transform.position.y, _playerTarget.position.z);
            Vector3 toTarget = targetPos - transform.position;

            if (toTarget.sqrMagnitude <= _damageRadius * _damageRadius)
            {
                ReachPlayer();
                return;
            }

            Vector3 dir = toTarget.normalized;
            transform.position += dir * (_moveSpeed * Time.deltaTime);
            transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
        }

        public void Die()
        {
            if (IsDead)
            {
                return;
            }

            IsDead = true;
            _collider.enabled = false;
            _rigidbody.isKinematic = false;
            _rigidbody.useGravity = true;

            _audioManager.PlayEnemyDeath();
            _audioManager.TriggerMobHitDistortion();

            Destroy(gameObject, _destroyAfterDeathDelay);
        }

        private void ReachPlayer()
        {
            if (IsDead)
            {
                return;
            }

            IsDead = true;
            _collider.enabled = false;
            _gameStateManager.LoseLife();
            Destroy(gameObject);
        }
    }
}
