using Engine.UI;
using UnityEngine;

namespace Rolice.UI
{
    public class RcCurrencyHudPanel : RcUIPanel
    {
        [SerializeField] private RcCurrencyWidget heartWidget;
        [SerializeField] private RcCurrencyWidget gemWidget;
        [SerializeField] private RcCurrencyWidget goldWidget;

        public RcCurrencyWidget HeartWidget => heartWidget;
        public RcCurrencyWidget GemWidget   => gemWidget;
        public RcCurrencyWidget GoldWidget  => goldWidget;

        private RcCurrencyHudPresenter presenter;

        protected override void OnOpen()
        {
            if (heartWidget != null) heartWidget.Initialize();
            if (gemWidget != null)   gemWidget.Initialize();
            if (goldWidget != null)  goldWidget.Initialize();

            presenter = new RcCurrencyHudPresenter();
            presenter.Bind(this);
        }

        protected override void OnBeforeClose()
        {
            presenter?.Unbind();
            presenter = null;

            if (heartWidget != null) heartWidget.Cleanup();
            if (gemWidget != null)   gemWidget.Cleanup();
            if (goldWidget != null)  goldWidget.Cleanup();
        }
    }
}
