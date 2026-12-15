using System;
using Engine.UI;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace Rolice.UI
{
    public class RcCurrencyWidget : RcUIWidget
    {
        [FormerlySerializedAs("button")]
        [SerializeField] private RcButton plusButton;
        [SerializeField] private Image iconImage;
        [SerializeField] private TMP_Text amountText;

        [Header("Highlight (Optional)")]
        [SerializeField] private GameObject highlightObject;

        public event Action OnClicked;

        public override void Initialize()
        {
            if (plusButton != null)
                plusButton.OnClick += HandleClick;

            SetHighlight(false);
        }

        public override void Cleanup()
        {
            if (plusButton != null)
                plusButton.OnClick -= HandleClick;

            OnClicked = null;
        }

        public void SetAmount(int amount)
        {
            if (amountText != null)
                amountText.text = amount.ToString();
        }

        public void SetIcon(Sprite sprite)
        {
            if (iconImage != null)
                iconImage.sprite = sprite;
        }

        /// <summary>
        /// 무료 광고 보상 가능 여부 등 + 버튼의 하이라이트 테두리 표시 상태를 제어한다.
        /// </summary>
        public void SetHighlight(bool active)
        {
            if (highlightObject != null)
                highlightObject.SetActive(active);
        }

        private void HandleClick() => OnClicked?.Invoke();
    }
}
