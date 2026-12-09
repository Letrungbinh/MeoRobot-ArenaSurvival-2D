using TMPro;
using UnityEngine;

namespace ArenaSurvival
{
    /// <summary>
    /// Pooled floating world-space popup for combat damage numbers, XP pickups, and level-up callouts.
    /// Animates with OutBack pop-in, upward drift, and alpha fade with zero Instantiate/Destroy overhead.
    /// </summary>
    public class DamagePopup : MonoBehaviour, IPoolable
    {
        [Header("Animation")]
        [SerializeField] private TMP_Text valueText;
        [SerializeField] private float lifetime = 0.55f;
        [SerializeField] private float floatSpeed = 1.6f;
        [SerializeField] private float peakScale = 1.25f;
        [SerializeField] private string defaultPoolTag = "DamagePopup";

        private string _poolTag;
        private float _elapsed;
        private float _duration;
        private Color _baseColor = Color.white;
        private Vector3 _driftVelocity;
        private Vector3 _initialScale = Vector3.one;

        private void Awake()
        {
            if (valueText == null)
            {
                valueText = GetComponentInChildren<TMP_Text>();
            }

            _initialScale = transform.localScale;
            _poolTag = defaultPoolTag;
        }

        public void OnSpawnFromPool()
        {
            _elapsed = 0f;
            _duration = lifetime;
            _poolTag = defaultPoolTag;
            transform.localScale = _initialScale * 0.4f;
        }

        public void OnReturnToPool()
        {
            _elapsed = 0f;
            transform.localScale = _initialScale;
        }

        public void Initialize(string text, Color color, float scaleMultiplier = 1f, string poolTagOverride = null)
        {
            _elapsed = 0f;
            _duration = lifetime;
            _baseColor = color;
            _poolTag = string.IsNullOrWhiteSpace(poolTagOverride) ? defaultPoolTag : poolTagOverride;

            if (valueText != null)
            {
                valueText.text = text;
                valueText.color = color;
            }

            float randomX = Random.Range(-0.45f, 0.45f);
            _driftVelocity = new Vector3(randomX, floatSpeed, 0f);
            _initialScale = Vector3.one * Mathf.Max(0.4f, scaleMultiplier);
            transform.localScale = _initialScale * 0.45f;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _elapsed += dt;

            if (_elapsed >= _duration)
            {
                ReturnToPool();
                return;
            }

            float t = _elapsed / _duration;
            float speedDamp = 1f - (t * 0.65f);
            transform.position += _driftVelocity * (speedDamp * dt);

            // Snappy pop-in during first 25%, settle smoothly afterward
            float scaleFactor = t < 0.25f
                ? Mathf.Lerp(0.45f, peakScale, t / 0.25f)
                : Mathf.Lerp(peakScale, 0.92f, (t - 0.25f) / 0.75f);
            transform.localScale = _initialScale * scaleFactor;

            if (valueText != null)
            {
                float alpha = t < 0.55f ? 1f : Mathf.Clamp01(1f - ((t - 0.55f) / 0.45f));
                valueText.color = new Color(_baseColor.r, _baseColor.g, _baseColor.b, alpha);
            }
        }

        private void ReturnToPool()
        {
            if (ObjectPooler.Instance != null)
            {
                ObjectPooler.Instance.ReturnToPool(_poolTag, gameObject);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }
    }
}
