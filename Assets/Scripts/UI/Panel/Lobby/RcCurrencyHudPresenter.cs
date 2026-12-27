using System;
using Cysharp.Threading.Tasks;
using Engine.UI;
using Rolice.Define;
using Rolice.System;
using UnityEngine;

namespace Rolice.UI
{
    public class RcCurrencyHudPresenter : RcUIPresenter<RcCurrencyHudPanel>
    {
        protected override void OnInitialize()
        {
            if (Panel.HeartWidget != null) Panel.HeartWidget.OnClicked += OnCurrencyPlusClicked;
            if (Panel.GemWidget != null)   Panel.GemWidget.OnClicked   += OnCurrencyPlusClicked;
            if (Panel.GoldWidget != null)  Panel.GoldWidget.OnClicked  += OnCurrencyPlusClicked;

            RcPlayerState.Instance.OnCurrencyChanged += RefreshAmount;
            RcAdRewardService.Instance.OnChanged     += RefreshGemAdHighlight;

            RefreshAmount(RcCurrencyType.Heart);
            RefreshAmount(RcCurrencyType.Gem);
            RefreshAmount(RcCurrencyType.Gold);
            RefreshGemAdHighlight();
        }

        protected override void OnDispose()
        {
            if (Panel.HeartWidget != null) Panel.HeartWidget.OnClicked -= OnCurrencyPlusClicked;
            if (Panel.GemWidget != null)   Panel.GemWidget.OnClicked   -= OnCurrencyPlusClicked;
            if (Panel.GoldWidget != null)  Panel.GoldWidget.OnClicked  -= OnCurrencyPlusClicked;

            RcPlayerState.Instance.OnCurrencyChanged -= RefreshAmount;
            RcAdRewardService.Instance.OnChanged     -= RefreshGemAdHighlight;
        }

        private void RefreshAmount(RcCurrencyType type)
        {
            var widget = type switch
            {
                RcCurrencyType.Heart => Panel.HeartWidget,
                RcCurrencyType.Gem   => Panel.GemWidget,
                RcCurrencyType.Gold  => Panel.GoldWidget,
                _                    => null,
            };

            if (widget != null)
                widget.SetAmount(RcPlayerState.Instance.GetCurrency(type.ToKey()));
        }

        private void RefreshGemAdHighlight() => RefreshGemAdHighlightAsync().Forget();

        private async UniTaskVoid RefreshGemAdHighlightAsync()
        {
            if (Panel == null || Panel.GemWidget == null) return;

            try
            {
                bool canClaim = await RcAdRewardService.Instance.CanClaimAsync();
                if (Panel == null || Panel.GemWidget == null) return;
                Panel.GemWidget.SetHighlight(canClaim);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[RcCurrencyHud] 광고 하이라이트 상태 조회 실패: {e.Message}");
                if (Panel != null && Panel.GemWidget != null)
                    Panel.GemWidget.SetHighlight(false);
            }
        }

        private void OnCurrencyPlusClicked() => RcUIManager.Instance.OpenShopPanel(RcShopTabType.Currency);
    }
}
