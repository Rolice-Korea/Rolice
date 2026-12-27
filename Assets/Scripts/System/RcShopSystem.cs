using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Rolice.Define;
using Rolice.System.Backend;
using Rolice.System.Economy;
using UnityEngine;

namespace Rolice.System
{
    /// <summary>코스메틱 구매 검증 결과.</summary>
    public enum RcShopBuyCheck
    {
        Ok,
        NoEffect,
        Owned,
        NotEnoughCurrency,
        AdUnavailable,
        AdFailed,
    }

    /// <summary>하트 충전 검증 결과.</summary>
    public enum RcHeartRefillCheck
    {
        Ok,
        Full,
        NotEnoughGem,
    }

    /// <summary>
    /// 상점 구매 로직을 전담하는 정적 시스템.
    /// 검증(CanXxx)과 처리(XxxAsync)를 분리하고, 처리는 시작할 때 검증을 다시 거친다.
    /// 재화·보유 아이템은 IEconomyService, 하트는 RcHeartManager 가 보관한다.
    /// UI 문구와 중복 클릭 방지는 Presenter 가 담당한다.
    /// </summary>
    public static class RcShopSystem
    {
        // ─── 상품 목록 ──────────────────────────────────────────────────────

        /// <summary>아이템 타입별 상품 목록. 상점 테이블의 행 순서를 유지한다. 없으면 빈 목록.</summary>
        public static List<RcShopDataRow> GetRowsByType(RcItemType itemType)
        {
            var result    = new List<RcShopDataRow>();
            var shopTable = RcDataTableManager.ShopDataTable;
            var itemTable = RcDataTableManager.ItemDataTable;
            if (shopTable == null || shopTable.Rows == null || itemTable == null) return result;

            foreach (var row in shopTable.Rows)
            {
                if (itemTable.FindById(row.ItemId) is not { } item)
                {
                    Debug.LogWarning($"[RcShopSystem] 아이템 테이블에 없는 상품: {row.ItemId}");
                    continue;
                }

                if (item.ItemType == itemType) result.Add(row);
            }

            return result;
        }

        // ─── 코스메틱 구매 ──────────────────────────────────────────────────

        /// <summary>재구매 불가 아이템을 이미 보유 중인지.</summary>
        public static bool IsOwned(RcShopDataRow row)
            => row.Effect != null
            && !row.Effect.IsRepurchasable
            && RcBackendServices.Economy.HasItem(row.ItemId.ToString());

        public static RcShopBuyCheck CanBuy(RcShopDataRow row)
        {
            if (row.Effect == null) return RcShopBuyCheck.NoEffect;
            if (IsOwned(row))       return RcShopBuyCheck.Owned;

            if (TryResolveCostCurrency(row.CostType, out var currencyType)
                && RcBackendServices.Economy.GetBalance(currencyType) < row.CostValue)
                return RcShopBuyCheck.NotEnoughCurrency;

            return RcShopBuyCheck.Ok;
        }

        /// <summary>재화 차감·광고 시청(Free면 생략) 후 Effect를 발동한다. 예외는 호출부가 처리.</summary>
        public static async UniTask<RcShopBuyCheck> BuyAsync(RcShopDataRow row)
        {
            var check = CanBuy(row);
            if (check != RcShopBuyCheck.Ok) return check;

            if (row.CostType == RcShopCostType.Advertisement)
            {
                bool canClaim = await RcAdRewardService.Instance.CanClaimAsync();
                if (!canClaim)
                {
                    Debug.Log("[RcShopSystem] 광고 보상 수령 불가(쿨타임/비로그인)");
                    return RcShopBuyCheck.AdUnavailable;
                }

                bool watched = await RcBackendServices.Ads.ShowRewardedAdAsync();
                if (!watched)
                {
                    Debug.Log("[RcShopSystem] 광고 시청 실패 또는 취소");
                    return RcShopBuyCheck.AdFailed;
                }

                await RcBackendServices.AdReward.RecordRewardAsync();
            }
            else if (TryResolveCostCurrency(row.CostType, out var currencyType))
            {
                bool spent = await RcBackendServices.Economy.SpendAsync(currencyType, row.CostValue);
                if (!spent)
                {
                    Debug.Log($"[RcShopSystem] 잔액 부족: {currencyType} {row.CostValue}");
                    return RcShopBuyCheck.NotEnoughCurrency;
                }
            }

            await row.Effect.ApplyAsync(row.ItemId);
            Debug.Log($"[RcShopSystem] 구매 완료: {row.ItemId}");
            return RcShopBuyCheck.Ok;
        }

        // ─── 하트 충전 ──────────────────────────────────────────────────────

        public static RcHeartRefillCheck CanRefillHeart(int gemCost)
        {
            if (RcHeartManager.Instance.IsFull) return RcHeartRefillCheck.Full;
            if (RcBackendServices.Economy.GetBalance(RcCurrencyType.Gem) < gemCost)
                return RcHeartRefillCheck.NotEnoughGem;
            return RcHeartRefillCheck.Ok;
        }

        /// <summary>잼을 차감하고 하트 1개를 충전한다. 실제 추가된 개수를 반환. 예외는 호출부가 처리.</summary>
        public static async UniTask<int> RefillHeartAsync(int gemCost)
        {
            if (CanRefillHeart(gemCost) != RcHeartRefillCheck.Ok) return 0;

            bool spent = await RcBackendServices.Economy.SpendAsync(RcCurrencyType.Gem, gemCost);
            if (!spent)
            {
                Debug.Log("[RcShopSystem] 잼 부족");
                return 0;
            }

            int added = await RcHeartManager.Instance.RefillAsync(1);

            // 가득 차서 하트가 들어가지 못한 경우 잼 환불 (경합 방어)
            if (added <= 0)
            {
                await RcBackendServices.Economy.AddAsync(RcCurrencyType.Gem, gemCost);
                Debug.LogWarning("[RcShopSystem] 충전 실패(가득 참) → 잼 환불");
            }
            else
            {
                Debug.Log($"[RcShopSystem] 충전 완료: +{added}");
            }

            return added;
        }

        // ─── Helpers ────────────────────────────────────────────────────────

        private static bool TryResolveCostCurrency(RcShopCostType costType, out RcCurrencyType currencyType)
        {
            switch (costType)
            {
                case RcShopCostType.Gem:
                    currencyType = RcCurrencyType.Gem;
                    return true;
                case RcShopCostType.Gold:
                    currencyType = RcCurrencyType.Gold;
                    return true;
                default:
                    currencyType = default;
                    return false;
            }
        }
    }
}
