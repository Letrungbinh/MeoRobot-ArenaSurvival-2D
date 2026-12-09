using System.Collections;
using UnityEngine;

namespace ArenaSurvival
{
    /// <summary>
    /// Smooth 2D top-down camera follow combined with unscaled-time camera shake
    /// (WaitForSecondsRealtime) so shake routines never stall when Time.timeScale = 0.
    /// </summary>
    public class CameraShake : MonoBehaviour
    {
        public static CameraShake Instance { get; private set; }

        [Header("Follow Target")]
        [Tooltip("Target Transform to follow smoothly (usually the Player). Auto-resolved if left empty.")]
        [SerializeField] private Transform target;

        [Tooltip("Camera follow smoothing speed. Higher values snap tighter.")]
        [Min(1f)]
        [SerializeField] private float followSpeed = 10f;

        [SerializeField] private Vector3 followOffset = new(0f, 0f, -10f);

        [Header("Default Shake")]
        [Min(0.01f)]
        [SerializeField] private float defaultDuration = 0.12f;

        [Min(0f)]
        [SerializeField] private float defaultMagnitude = 0.16f;

        [Header("Auto Feedback")]
        [Tooltip("Automatically trigger a subtle shake when the player takes damage.")]
        [SerializeField] private bool shakeOnPlayerHit = true;

        private PlayerController _playerController;
        private Vector3 _basePosition;
        private Vector3 _shakeOffset;
        private Coroutine _shakeCoroutine;
        private float _lastKnownHealth = -1f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;

            if (target == null)
            {
                _playerController = FindAnyObjectByType<PlayerController>();
                if (_playerController != null)
                {
                    target = _playerController.transform;
                }
            }
            else
            {
                _playerController = target.GetComponent<PlayerController>();
            }

            _basePosition = target != null ? target.position + followOffset : transform.position;
            transform.position = _basePosition;
        }

        private void OnEnable()
        {
            if (_playerController != null)
            {
                _playerController.OnHealthChanged += HandlePlayerHealthChanged;
            }
        }

        private void OnDisable()
        {
            if (_playerController != null)
            {
                _playerController.OnHealthChanged -= HandlePlayerHealthChanged;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void HandlePlayerHealthChanged(float currentHealth, float maxHealth)
        {
            if (shakeOnPlayerHit && _lastKnownHealth >= 0f && currentHealth < _lastKnownHealth)
            {
                Shake(defaultDuration, defaultMagnitude);
            }

            _lastKnownHealth = currentHealth;
        }

        private void LateUpdate()
        {
            if (target != null)
            {
                Vector3 desiredPos = target.position + followOffset;
                float t = 1f - Mathf.Exp(-followSpeed * Time.unscaledDeltaTime);
                _basePosition = Vector3.Lerp(_basePosition, desiredPos, t);
            }

            transform.position = _basePosition + _shakeOffset;
        }

        /// <summary>
        /// Triggers a camera shake using WaitForSecondsRealtime so pause states never freeze the coroutine.
        /// </summary>
        public void Shake(float duration = -1f, float magnitude = -1f)
        {
            float finalDuration = duration > 0f ? duration : defaultDuration;
            float finalMagnitude = magnitude >= 0f ? magnitude : defaultMagnitude;

            if (_shakeCoroutine != null)
            {
                StopCoroutine(_shakeCoroutine);
            }

            _shakeCoroutine = StartCoroutine(ShakeRoutine(finalDuration, finalMagnitude));
        }

        private IEnumerator ShakeRoutine(float duration, float magnitude)
        {
            const float stepInterval = 1f / 60f;
            var waitStep = new WaitForSecondsRealtime(stepInterval);
            float elapsed = 0f;

            while (elapsed < duration)
            {
                float progress = elapsed / duration;
                float damper = 1f - progress;
                Vector2 randomOffset = Random.insideUnitCircle * (magnitude * damper);
                _shakeOffset = new Vector3(randomOffset.x, randomOffset.y, 0f);

                yield return waitStep;
                elapsed += stepInterval;
            }

            _shakeOffset = Vector3.zero;
            _shakeCoroutine = null;
        }
    }
}
