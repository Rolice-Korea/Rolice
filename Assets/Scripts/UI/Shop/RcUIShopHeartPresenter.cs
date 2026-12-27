using System;
using Cysharp.Threading.Tasks;
using Engine.UI;
using Rolice.Define;
using Rolice.System;
using Rolice.System.Backend;
using Rolice.System.Economy;
using UnityEngine;

namespace Rolice.UI
{
    /// <summary>
    /// 하트 충전 팝업 프레젠터.
    /// 잼을 소모해 하트를 최대치까지 충전한다 (잼 차감 선행 → 성공 시 하트 증가).
    /// </summary>
    public class RcUIShopHeartPresenter : RcUIPresenter<RcUIShopHeartPanel>
    {
        private bool processing;

        protected override void OnInitialize()
        {
            Panel.OnCloseClicked  += HandleClose;
            Panel.OnRefillClicked += HandleRefill;

            RcPlayerState.Instance.OnCurrencyChanged += HandleCurrencyChanged;
            RcHeartManager.Instance.OnChanged        += Refresh;

            Refresh();
        }

        protected override void OnDispose()
        {
            Panel.OnCloseClicked  -= HandleClose;
            Panel.OnRefillClicked -= HandleRefill;

            RcPlayerState.Instance.OnCurrencyChanged -= HandleCurrencyChanged;
            RcHeartManager.Instance.OnChanged        -= Refresh;
        }

        private void HandleCurrencyChanged(RcCurrencyType type)
        {
            if (type is RcCurrencyType.Gem or RcCurrencyType.Heart) Refresh();
        }

        private void Refresh()
        {
            if (Panel == null) return;

            int hearts = RcHeartManager.Instance.Count;
            int gems   = RcBackendServices.Economy.GetBalance(RcCurrencyType.Gem);
            int cost   = Panel.GemCostPerHeart;
            var check  = RcShopSystem.CanRefillHeart(cost);

            Panel.SetHeartCount(hearts, RcHeartManager.MaxHearts);
            Panel.SetGemBalance(gems);
            Panel.SetCostText(check == RcHeartRefillCheck.Full ? "가득 참" : $"{cost} 💎");
            Panel.SetRefillInteractable(!processing && check == RcHeartRefillCheck.Ok);
        }

        private void HandleClose() => Panel.RequestClose();

        private void HandleRefill() => HandleRefillAsync().Forget();

        private async UniTaskVoid HandleRefillAsync()
        {
            if (processing) return;

            int cost = Panel.GemCostPerHeart;
            if (RcShopSystem.CanRefillHeart(cost) != RcHeartRefillCheck.Ok) return;

            processing = true;
            Panel.SetRefillInteractable(false);
            try
            {
                await RcShopSystem.RefillHeartAsync(cost);
            }
            catch (Exception e)
            {
                Debug.LogError($"[RcUIShopHeart] 충전 실패: {e.Message}");
            }
            finally
            {
                processing = false;
                Refresh();
            }
        }
    }
}
