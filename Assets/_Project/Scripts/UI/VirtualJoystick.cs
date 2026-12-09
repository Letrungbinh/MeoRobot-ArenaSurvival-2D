using UnityEngine;
using UnityEngine.EventSystems;

namespace ArenaSurvival
{
    /// <summary>
    /// Floating Hybrid-Casual Virtual Joystick (Survivor.io style) supporting both Desktop Mouse Drag
    /// and Mobile/WebGL Touch input in parallel with WASD / Arrow Keys.
    /// Hidden when untouched; spawns right where the user presses on the arena and auto-resets on Pause/Level-Up.
    /// </summary>
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, ICancelHandler
    {
        public static Vector2 ActiveDirection { get; private set; }

        [Header("UI References")]
        [SerializeField] private RectTransform touchZoneRect;
        [SerializeField] private RectTransform backgroundRing;
        [SerializeField] private RectTransform thumbKnob;

        [Header("Feel & Responsiveness")]
        [Tooltip("Maximum drag radius in Canvas reference pixels.")]
        [Min(20f)]
        [SerializeField] private float handleRange = 68f;

        [Tooltip("Normalized deadzone (0..1) to ignore tiny accidental clicks.")]
        [Range(0f, 0.35f)]
        [SerializeField] private float deadZone = 0.08f;

        [Tooltip("Allow subtle dynamic follow when dragging beyond max radius for effortless one-hand kiting.")]
        [SerializeField] private bool dynamicOriginFollow = true;

        private int _activePointerId = int.MinValue;
        private Vector2 _originLocalPos;

        private void Awake()
        {
            if (touchZoneRect == null)
            {
                touchZoneRect = transform as RectTransform;
            }

            ResetJoystick();
        }

        private void Update()
        {
            // Auto-release cleanly if the game pauses (Level-Up modal, Pause menu, Game Over) mid-drag
            if (_activePointerId != int.MinValue && Time.timeScale <= 0f)
            {
                ResetJoystick();
            }
        }

        private void OnDisable()
        {
            ResetJoystick();
        }

        private void OnDestroy()
        {
            ActiveDirection = Vector2.zero;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (Time.timeScale <= 0f || touchZoneRect == null) return;
            if (eventData.button != PointerEventData.InputButton.Left && eventData.pointerId < 0) return;
            if (_activePointerId != int.MinValue) return;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    touchZoneRect,
                    eventData.position,
                    eventData.pressEventCamera,
                    out Vector2 localPoint))
            {
                return;
            }

            _activePointerId = eventData.pointerId;
            _originLocalPos = localPoint;
            ActiveDirection = Vector2.zero;

            if (backgroundRing != null)
            {
                backgroundRing.anchoredPosition = _originLocalPos;
                backgroundRing.gameObject.SetActive(true);
            }

            if (thumbKnob != null)
            {
                thumbKnob.anchoredPosition = Vector2.zero;
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (Time.timeScale <= 0f || eventData.pointerId != _activePointerId || touchZoneRect == null)
            {
                return;
            }

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    touchZoneRect,
                    eventData.position,
                    eventData.pressEventCamera,
                    out Vector2 currentLocal))
            {
                return;
            }

            Vector2 delta = currentLocal - _originLocalPos;
            float dist = delta.magnitude;

            if (dynamicOriginFollow && dist > handleRange)
            {
                Vector2 dir = delta / dist;
                _originLocalPos = currentLocal - (dir * handleRange);
                delta = dir * handleRange;
                dist = handleRange;

                if (backgroundRing != null)
                {
                    backgroundRing.anchoredPosition = _originLocalPos;
                }
            }

            Vector2 clamped = dist > handleRange ? (delta / dist) * handleRange : delta;
            if (thumbKnob != null)
            {
                thumbKnob.anchoredPosition = clamped;
            }

            float normalizedMag = Mathf.Clamp01(dist / handleRange);
            if (normalizedMag < deadZone)
            {
                ActiveDirection = Vector2.zero;
            }
            else
            {
                // Smooth analog curve from deadZone..1.0 so players can micro-dodge or sprint at full speed
                float scaledMag = Mathf.InverseLerp(deadZone, 1f, normalizedMag);
                ActiveDirection = (clamped / Mathf.Max(0.001f, clamped.magnitude)) * scaledMag;
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId == _activePointerId)
            {
                ResetJoystick();
            }
        }

        public void OnCancel(BaseEventData eventData)
        {
            ResetJoystick();
        }

        public void ResetJoystick()
        {
            _activePointerId = int.MinValue;
            ActiveDirection = Vector2.zero;

            if (thumbKnob != null)
            {
                thumbKnob.anchoredPosition = Vector2.zero;
            }

            if (backgroundRing != null)
            {
                backgroundRing.gameObject.SetActive(false);
            }
        }
    }
}
