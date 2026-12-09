using System;
using TMPro;
using UnityEngine;

namespace ArenaSurvival
{
    /// <summary>
    /// Individual upgrade choice card rendered inside the Level-Up modal.
    /// Uses fully qualified UnityEngine.UI types to avoid ambiguity with UIElements.
    /// </summary>
    public class UpgradeCardUI : MonoBehaviour
    {
        [Header("Card Elements")]
        [SerializeField] private UnityEngine.UI.Button selectButton;
        [SerializeField] private UnityEngine.UI.Image accentBarImage;
        [SerializeField] private UnityEngine.UI.Image iconImage;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text statBadgeText;
        [SerializeField] private TMP_Text descriptionText;

        [Header("Optional Audio Hook")]
        [SerializeField] private AudioSource uiAudioSource;
        [SerializeField] private AudioClip clickSfx;

        private UpgradeData _currentData;
        private Action<UpgradeData> _onSelectedCallback;

        private void Awake()
        {
            if (selectButton != null)
            {
                selectButton.onClick.AddListener(HandleCardClicked);
            }
        }

        private void OnDestroy()
        {
            if (selectButton != null)
            {
                selectButton.onClick.RemoveListener(HandleCardClicked);
            }
        }

        /// <summary>
        /// Populates the card visuals from an UpgradeData asset and binds the selection callback.
        /// </summary>
        public void Setup(UpgradeData data, Action<UpgradeData> onSelected)
        {
            _currentData = data;
            _onSelectedCallback = onSelected;

            if (data == null)
            {
                Hide();
                return;
            }

            if (titleText != null)
            {
                titleText.text = data.UpgradeTitle;
            }

            if (statBadgeText != null)
            {
                statBadgeText.text = data.StatBadge;
                statBadgeText.color = data.AccentColor;
            }

            if (descriptionText != null)
            {
                descriptionText.text = data.Description;
            }

            if (accentBarImage != null)
            {
                accentBarImage.color = data.AccentColor;
            }

            if (iconImage != null)
            {
                iconImage.sprite = data.Icon;
                iconImage.enabled = data.Icon != null;
            }

            gameObject.SetActive(true);
        }

        public void Hide()
        {
            _currentData = null;
            _onSelectedCallback = null;
            gameObject.SetActive(false);
        }

        private void HandleCardClicked()
        {
            if (_currentData == null)
            {
                return;
            }

            if (uiAudioSource != null && clickSfx != null)
            {
                uiAudioSource.PlayOneShot(clickSfx);
            }
            else
            {
                SoundManager.Instance?.PlayUiClick();
            }

            _onSelectedCallback?.Invoke(_currentData);
        }
    }
}
