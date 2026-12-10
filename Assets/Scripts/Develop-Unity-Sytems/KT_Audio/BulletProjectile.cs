using UnityEngine;

namespace KT_Audio
{
    [RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
    public class BulletProjectile : MonoBehaviour
    {
        [SerializeField] private float _lifetime = 5f;
        [SerializeField] private Rigidbody _rigidbody;

        private AudioManager _audioManager;

        public void Launch(Vector3 velocity, AudioManager audioManager)
        {
            _audioManager = audioManager;
            _rigidbody.linearVelocity = velocity;
            Destroy(gameObject, _lifetime);
        }

        private void OnCollisionEnter(Collision collision)
        {
            _audioManager.PlayImpact();

            if (collision.collider.TryGetComponent(out Enemy enemy) && !enemy.IsDead)
            {
                enemy.Die();
                Destroy(gameObject);
            }
        }
    }
}
