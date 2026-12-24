using System;
using Engine.UI;
using Rolice;
using Rolice.Define;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Rolice.UI
{
    /// <summary>
    /// 상점 슬롯의 시각 상태.
    /// 우선순위(presenter 결정): Selected > Owned > Locked > Normal.
    /// 문자열 이름이 곧 RcUIStateMachine 상태 키 (애니메이션은 에디터에서 바인딩).
    /// </summary>
    public enum RcShopItemState
    {
        Normal,
        Selected,
        Owned,
        Locked,
    }

    /// <summary>
    /// 상점 UI에서 개별 판매 아이템(아이콘 + 수량)과 하단 가격(재화 아이콘 + 금액)을 표시하는 슬롯 위젯.
    /// </summary>
    public class RcUIShopItem : RcUIWidget
    {
        private static readonly Color PriceActiveColor = Color.white;
        private static readonly Color PriceOwnedColor  = new(0.65f, 0.65f, 0.65f, 1f);

        [Header("UI References")]
        [SerializeField] private RcButton   button;
        [SerializeField] private Image      skinImage;
        [SerializeField] private GameObject quantityRoot;
        [SerializeField] private TMP_Text   quantityText;
        [SerializeField] private Image      currencyIconImage;
        [SerializeField] private TMP_Text   priceText;

        [Header("Currency Icons")]
        [SerializeField] private Sprite heartIconSprite;
        [SerializeField] private Sprite goldIconSprite;
        [SerializeField] private Sprite gemIconSprite;

        [Header("State")]
        [SerializeField] private RcUIStateMachine stateMachine;

        private int itemIndex;
        private bool dimPrice;
        private Action<int> onClicked;

        public int ItemIndex => itemIndex;

        public override void Initialize()
        {
            if (button != null)
                button.OnClick += HandleClick;
        }

        public override void Cleanup()
        {
            if (button != null)
                button.OnClick -= HandleClick;

            onClicked = null;
        }

        public void Setup(
            int index,
            Color previewColor,
            Sprite iconSprite,
            RcCurrencyType? productCurrencyType,
            string quantityLabel,
            string price,
            RcShopCostType? costIconType,
            bool isPriceDimmed,
            Action<int> callback)
        {
            itemIndex = index;
            dimPrice  = isPriceDimmed;
            onClicked = callback;

            if (iconSprite == null && productCurrencyType.HasValue)
                iconSprite = GetCurrencySprite(productCurrencyType.Value);

            if (skinImage != null)
            {
                if (iconSprite != null)
                {
                    skinImage.sprite = iconSprite;
                    skinImage.color  = Color.white;
                }
                else
                {
                    skinImage.sprite = null;
                    skinImage.color  = previewColor;
                }
            }

            bool hasQuantity = !string.IsNullOrEmpty(quantityLabel);
            if (quantityRoot != null)
                quantityRoot.SetActive(hasQuantity);
            if (quantityText != null)
                quantityText.text = hasQuantity ? quantityLabel : string.Empty;

            if (currencyIconImage != null)
            {
                Sprite costSprite = costIconType switch
                {
                    RcShopCostType.Gold => goldIconSprite,
                    RcShopCostType.Gem  => gemIconSprite,
                    _                   => null,
                };

                bool showIcon = costSprite != null;
                currencyIconImage.gameObject.SetActive(showIcon);
                if (showIcon)
                {
                    currencyIconImage.sprite = costSprite;
                    currencyIconImage.color  = Color.white;
                }
            }

            if (priceText != null)
            {
                priceText.text = price;
                if (priceText.transform.parent is RectTransform priceRowRect)
                    LayoutRebuilder.ForceRebuildLayoutImmediate(priceRowRect);
            }
        }

        public void SetState(RcShopItemState state)
        {
            if (stateMachine != null)
                stateMachine.SetState(state.ToString());

            if (priceText != null)
                priceText.color = (state == RcShopItemState.Owned || dimPrice) ? PriceOwnedColor : PriceActiveColor;
        }

        private Sprite GetCurrencySprite(RcCurrencyType currencyType) => currencyType switch
        {
            RcCurrencyType.Heart => heartIconSprite,
            RcCurrencyType.Gem   => gemIconSprite,
            RcCurrencyType.Gold  => goldIconSprite,
            _                    => null,
        };

        private void HandleClick()
        {
            onClicked?.Invoke(itemIndex);
        }
    }
}
