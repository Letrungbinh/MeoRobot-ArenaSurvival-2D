using UnityEngine;

namespace ArenaSurvival
{
    /// <summary>
    /// Adds lively 2D procedural motion to the Player: breathing idle bob, stride squash-and-stretch,
    /// directional lean, aiming weapon turret with firing recoil, hit flash, pickup scale-pop, and dust puffs.
    /// </summary>
    public class PlayerVisualFX : MonoBehaviour
    {
        [Header("Visual Children")]
        [SerializeField] private Transform bodyVisual;
        [SerializeField] private SpriteRenderer bodyRenderer;
        [SerializeField] private Transform shadowTransform;
        [SerializeField] private Transform weaponPivot;
        [SerializeField] private Transform weaponSpriteTransform;
        [SerializeField] private SpriteRenderer shieldBubbleRenderer;

        [Header("Sprite Frame Animation")]
        [Tooltip("Ordered walk/run cycle sprites (e.g., StrideA, MidBounce, StrideB, MidBounce).")]
        [SerializeField] private Sprite[] runFrames;
        [Tooltip("Optional resting idle sprite (defaults to initial SpriteRenderer sprite).")]
        [SerializeField] private Sprite idleSprite;
        [Tooltip("Optional action pose shown briefly when firing the Air Cannon.")]
        [SerializeField] private Sprite shootSprite;
        [SerializeField] private float runAnimFps = 10f;
        [SerializeField] private float shootPoseDuration = 0.13f;
        [SerializeField] private float runHopHeight = 0.13f;

        [Header("Movement & Idle Life")]
        [SerializeField] private float idleBobSpeed = 3.5f;
        [SerializeField] private float idleBobAmount = 0.035f;
        [SerializeField] private float runStrideSpeed = 13f;
        [SerializeField] private float runSquashAmount = 0.08f;
        [SerializeField] private float moveLeanDegrees = 7f;
        [SerializeField] private float dustInterval = 0.16f;

        [Header("Combat & Pickup Juice")]
        [SerializeField] private float weaponRecoilDistance = 0.16f;
        [SerializeField] private float weaponRecoilRecovery = 14f;
        [SerializeField] private float pickupPopScale = 0.16f;
        [SerializeField] private float hitFlashDuration = 0.14f;

        private Rigidbody2D _rb;
        private PlayerController _playerController;
        private Vector3 _baseBodyScale = Vector3.one;
        private Vector3 _baseBodyLocalPos;
        private Vector3 _baseShadowScale = Vector3.one;
        private Vector3 _baseWeaponLocalPos;
        private Vector3 _baseShieldScale = Vector3.one;
        private Color _originalBodyColor = Color.white;
        private Color _originalShieldColor = Color.cyan;

        private Vector2 _bodyRecoilOffset;
        private float _recoilOffset;
        private float _popAmount;
        private float _hitFlashTimer;
        private float _dustTimer;
        private float _lastHealth = -1f;
        private float _targetWeaponAngle;
        private float _animTime;
        private float _shootPoseTimer;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _playerController = GetComponent<PlayerController>();

            if (bodyVisual == null)
            {
                bodyVisual = transform;
            }

            if (bodyRenderer == null)
            {
                bodyRenderer = GetComponentInChildren<SpriteRenderer>();
            }

            _baseBodyScale = bodyVisual.localScale;
            _baseBodyLocalPos = bodyVisual.localPosition;
            if (bodyRenderer != null)
            {
                _originalBodyColor = bodyRenderer.color;
                if (idleSprite == null)
                {
                    idleSprite = bodyRenderer.sprite;
                }
            }

            if (shadowTransform == null)
            {
                Transform foundShadow = transform.Find("Shadow");
                if (foundShadow != null) shadowTransform = foundShadow;
            }

            if (shadowTransform != null)
            {
                _baseShadowScale = shadowTransform.localScale;
            }

            if (weaponSpriteTransform != null)
            {
                _baseWeaponLocalPos = weaponSpriteTransform.localPosition;
            }

            if (shieldBubbleRenderer != null)
            {
                _baseShieldScale = shieldBubbleRenderer.transform.localScale;
                _originalShieldColor = shieldBubbleRenderer.color;
                shieldBubbleRenderer.enabled = false;
            }
        }

        private void OnEnable()
        {
            if (_playerController != null)
            {
                _playerController.OnHealthChanged += HandleHealthChanged;
            }

            ExpGem.OnExpCollected += HandleExpCollected;
        }

        private void OnDisable()
        {
            if (_playerController != null)
            {
                _playerController.OnHealthChanged -= HandleHealthChanged;
            }

            ExpGem.OnExpCollected -= HandleExpCollected;
        }

        private void HandleHealthChanged(float current, float max)
        {
            if (_lastHealth >= 0f && current < _lastHealth)
            {
                _hitFlashTimer = hitFlashDuration;
                _popAmount = -0.14f;
                VFXManager.Instance?.PlayPlayerHit(transform.position);
                SoundManager.Instance?.PlayPlayerHurt();
            }

            _lastHealth = current;
        }

        private void HandleExpCollected(int amount)
        {
            _popAmount = pickupPopScale;
            VFXManager.Instance?.PlayExpPickup(transform.position);
            VFXManager.Instance?.SpawnExpPopup(transform.position, amount);
            SoundManager.Instance?.PlayExpPickup();
        }

        /// <summary>
        /// Aims the weapon pivot toward the fired direction, faces Cyber-Cat toward the target when idle,
        /// and triggers Air Cannon recoil kickback.
        /// </summary>
        public void NotifyWeaponFired(Vector2 direction)
        {
            _targetWeaponAngle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            _recoilOffset = weaponRecoilDistance;
            _bodyRecoilOffset = -direction.normalized * 0.11f;
            _popAmount = Mathf.Max(_popAmount, 0.07f);
            _shootPoseTimer = shootPoseDuration;

            if (bodyRenderer != null && (_rb == null || _rb.linearVelocity.sqrMagnitude < 0.1f))
            {
                if (direction.x < -0.05f) bodyRenderer.flipX = true;
                else if (direction.x > 0.05f) bodyRenderer.flipX = false;
            }
        }

        private void Update()
        {
            if (Time.timeScale <= 0f)
            {
                return;
            }

            float dt = Time.deltaTime;
            Vector2 velocity = _rb != null ? _rb.linearVelocity : Vector2.zero;
            float speed = velocity.magnitude;
            bool isMoving = speed > 0.25f;

            // Smooth pop decay back to baseline scale
            _popAmount = Mathf.MoveTowards(_popAmount, 0f, dt * 1.4f);
            if (_shootPoseTimer > 0f)
            {
                _shootPoseTimer -= dt;
            }

            // Sprite frame-by-frame animation (run cycle / shoot recoil pose / idle)
            if (isMoving)
            {
                float speedScale = Mathf.Clamp(speed / 5.5f, 0.65f, 1.8f);
                _animTime += dt * runAnimFps * speedScale;
            }

            if (bodyRenderer != null)
            {
                if (_shootPoseTimer > 0f && shootSprite != null)
                {
                    bodyRenderer.sprite = shootSprite;
                }
                else if (isMoving && runFrames != null && runFrames.Length > 0)
                {
                    int frameIdx = Mathf.FloorToInt(_animTime) % runFrames.Length;
                    if (runFrames[frameIdx] != null)
                    {
                        bodyRenderer.sprite = runFrames[frameIdx];
                    }
                }
                else if (idleSprite != null)
                {
                    bodyRenderer.sprite = idleSprite;
                }
            }

            float hopOffset = 0f;
            if (bodyVisual != null && bodyVisual != transform)
            {
                float sx = 1f + _popAmount;
                float sy = 1f + _popAmount;
                float tilt = 0f;

                if (isMoving)
                {
                    float stridePhase = Time.time * runStrideSpeed;
                    float stride = Mathf.Sin(stridePhase);
                    hopOffset = Mathf.Abs(stride) * runHopHeight;
                    sx += stride * runSquashAmount;
                    sy -= stride * runSquashAmount;
                    tilt = -Mathf.Clamp(velocity.x, -1f, 1f) * moveLeanDegrees;

                    _dustTimer -= dt;
                    if (_dustTimer <= 0f)
                    {
                        _dustTimer = dustInterval;
                        VFXManager.Instance?.PlayFootstepDust(transform.position + new Vector3(0f, -0.35f, 0f));
                    }
                }
                else
                {
                    float breath = Mathf.Sin(Time.time * idleBobSpeed) * idleBobAmount;
                    hopOffset = Mathf.Max(0f, breath) * 0.6f;
                    sx += breath;
                    sy -= breath * 0.8f;
                }

                _bodyRecoilOffset = Vector2.Lerp(_bodyRecoilOffset, Vector2.zero, dt * 15f);
                bodyVisual.localPosition = _baseBodyLocalPos + new Vector3(_bodyRecoilOffset.x, _bodyRecoilOffset.y + hopOffset, 0f);
                bodyVisual.localScale = new Vector3(_baseBodyScale.x * sx, _baseBodyScale.y * sy, _baseBodyScale.z);
                bodyVisual.localRotation = Quaternion.Lerp(bodyVisual.localRotation, Quaternion.Euler(0f, 0f, tilt), dt * 12f);
            }

            if (shadowTransform != null)
            {
                float shadowFactor = 1f - Mathf.Clamp01(hopOffset * 1.4f) * 0.22f;
                shadowTransform.localScale = new Vector3(_baseShadowScale.x * shadowFactor, _baseShadowScale.y * shadowFactor, _baseShadowScale.z);
            }

            // Aiming weapon turret + recoil recovery
            if (weaponPivot != null)
            {
                Quaternion desiredRot = Quaternion.Euler(0f, 0f, _targetWeaponAngle);
                weaponPivot.localRotation = Quaternion.Lerp(weaponPivot.localRotation, desiredRot, dt * 22f);

                bool pointingLeft = Mathf.Abs(Mathf.DeltaAngle(0f, _targetWeaponAngle)) > 90f;
                Vector3 pivotScale = weaponPivot.localScale;
                pivotScale.y = pointingLeft ? -Mathf.Abs(pivotScale.y) : Mathf.Abs(pivotScale.y);
                weaponPivot.localScale = pivotScale;
            }

            if (weaponSpriteTransform != null)
            {
                _recoilOffset = Mathf.Lerp(_recoilOffset, 0f, dt * weaponRecoilRecovery);
                weaponSpriteTransform.localPosition = _baseWeaponLocalPos - new Vector3(_recoilOffset, 0f, 0f);
            }

            // Hurt flash feedback (crimson red flash so it stands out on Cyber-Cat)
            if (bodyRenderer != null)
            {
                if (_hitFlashTimer > 0f)
                {
                    _hitFlashTimer -= dt;
                    bodyRenderer.color = Color.Lerp(_originalBodyColor, ArenaPalette.DangerRed, 0.72f);
                }
                else
                {
                    bodyRenderer.color = _originalBodyColor;
                }
            }

            // Protective Shield energy dome animation (pulses while active, blinks in final 1.5s)
            if (shieldBubbleRenderer != null && _playerController != null)
            {
                bool active = _playerController.IsShielded && !_playerController.IsDead;
                shieldBubbleRenderer.enabled = active;
                if (active)
                {
                    float rem = _playerController.ShieldRemaining;
                    float pulse = 1f + Mathf.Sin(Time.time * 7f) * 0.045f;
                    shieldBubbleRenderer.transform.localScale = _baseShieldScale * pulse;
                    shieldBubbleRenderer.transform.Rotate(0f, 0f, 32f * dt);

                    float alphaScale = rem < 1.5f ? Mathf.Lerp(0.22f, 1f, Mathf.Abs(Mathf.Sin(Time.time * 16f))) : 1f;
                    shieldBubbleRenderer.color = new Color(
                        _originalShieldColor.r,
                        _originalShieldColor.g,
                        _originalShieldColor.b,
                        _originalShieldColor.a * alphaScale);
                }
            }
        }
    }
}
