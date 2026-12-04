using Engine.UI;
using Rolice.Define;
using Rolice.System;

namespace Rolice.UI
{
    public class RcCurrencyHudPresenter : RcUIPresenter<RcCurrencyHudPanel>
    {
        protected override void OnInitialize()
        {
            if (Panel.HeartWidget != null) Panel.HeartWidget.OnClicked += OnHeartClicked;
            if (Panel.GemWidget != null)   Panel.GemWidget.OnClicked   += OnGemClicked;
            if (Panel.GoldWidget != null)  Panel.GoldWidget.OnClicked  += OnGoldClicked;

            RcPlayerState.Instance.OnProgressChanged += Refresh;
            Refresh();
        }

        protected override void OnDispose()
        {
            if (Panel.HeartWidget != null) Panel.HeartWidget.OnClicked -= OnHeartClicked;
            if (Panel.GemWidget != null)   Panel.GemWidget.OnClicked   -= OnGemClicked;
            if (Panel.GoldWidget != null)  Panel.GoldWidget.OnClicked  -= OnGoldClicked;

            if (RcPlayerState.Instance != null)
                RcPlayerState.Instance.OnProgressChanged -= Refresh;
        }

        private void Refresh()
        {
            var state = RcPlayerState.Instance;
            if (state == null) return;

            if (Panel.HeartWidget != null) Panel.HeartWidget.SetAmount(state.GetCurrency(RcCurrencyId.Heart.ToKey()));
            if (Panel.GemWidget != null)   Panel.GemWidget.SetAmount(state.GetCurrency(RcCurrencyId.Gem.ToKey()));
            if (Panel.GoldWidget != null)  Panel.GoldWidget.SetAmount(state.GetCurrency(RcCurrencyId.Gold.ToKey()));
        }

        private void OnHeartClicked() => RcUIManager.Instance.Open<RcUIShopHeartPanel>();
        private void OnGemClicked()   => RcUIManager.Instance.Open<RcUIShopGemPanel>();
        private void OnGoldClicked()  => RcUIManager.Instance.OpenShopPanel();
    }
}
