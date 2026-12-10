using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace KT_Audio
{
    public class CannonController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GameStateManager _gameStateManager;
        [SerializeField] private AudioManager _audioManager;
        [SerializeField] private BulletProjectile _bulletPrefab;
        [SerializeField] private Transform _muzzlePoint;

        [Header("Movement & Shooting")]
        [SerializeField] private float _moveSpeed = 8f;
        [SerializeField] private float _maxOffsetX = 6.5f;
        [SerializeField] private float _bulletSpeed = 26f;

        private void Update()
        {
            if (_gameStateManager.IsPaused || _gameStateManager.IsGameOver)
            {
                return;
            }

            HandleMovement();
            HandleShooting();
        }

        private void HandleMovement()
        {
            float moveInput = 0f;
            if (Keyboard.current.aKey.isPressed)
            {
                moveInput -= 1f;
            }
            if (Keyboard.current.dKey.isPressed)
            {
                moveInput += 1f;
            }

            if (Mathf.Approximately(moveInput, 0f))
            {
                return;
            }

            Vector3 position = transform.position;
            position.x = Mathf.Clamp(position.x + moveInput * _moveSpeed * Time.deltaTime, -_maxOffsetX, _maxOffsetX);
            transform.position = position;
        }

        private void HandleShooting()
        {
            if (!Mouse.current.leftButton.wasPressedThisFrame)
            {
                return;
            }

            BulletProjectile bullet = Instantiate(_bulletPrefab, _muzzlePoint.position, _muzzlePoint.rotation);

            bullet.Launch(_muzzlePoint.forward * _bulletSpeed, _audioManager);

            _audioManager.PlayShot();
        }
    }
}
