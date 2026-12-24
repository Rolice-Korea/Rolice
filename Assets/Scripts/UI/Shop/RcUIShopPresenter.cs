using System;
using System.Collections.Generic;
using System.Globalization;
using Cysharp.Threading.Tasks;
using Engine.UI;
using Rolice;
using Rolice.Define;
using Rolice.System;
using UnityEngine;

namespace Rolice.UI
{
    /// <summary>
    /// 메인 상점 UI 프레젠터 (Sticker / Currency 전용).
    /// </summary>
    public class RcUIShopPresenter : RcUIPresenter<RcUIShopPanel>
    {
        private static readonly Color CurrencyFallbackColor = new(1f, 0.84f, 0f, 1f);

        private RcShopTabType currentTab    = RcShopTabType.Sticker;
        private int           selectedIndex = -1;
        private RcShopRow?    selectedRow;
        private bool          adCanClaim;
        private bool          adStatusLoaded;

        private readonly List<RcShopRow> currentRows = new();

        private struct ItemVisual
        {
            public Color           Color;
            public Sprite          Icon;
            public RcCurrencyType? ProductCurrency;
            public string          QuantityLabel;
            public string          Name;
        }

        protected override void OnInitialize()
        {
            currentTab = Panel.InitialTab;

            Panel.OnCloseClicked += HandleClose;
            Panel.OnBuyClicked   += HandleBuy;
            Panel.OnTabChanged   += HandleTabChanged;
            RefreshView();
            RefreshAdAvailabilityAsync().Forget();

            RcLobbyCube.Instance?.RestoreActiveSkin();
            RcLobbyCube.Instance?.SlideToPreview();
        }

        protected override void OnDispose()
        {
            Panel.OnCloseClicked -= HandleClose;
            Panel.OnBuyClicked   -= HandleBuy;
            Panel.OnTabChanged   -= HandleTabChanged;

            RcLobbyCube.Instance?.RestoreActiveSkin();
            RcLobbyCube.Instance?.SlideToCenter();
        }

        // ─── Refresh ────────────────────────────────────────────────────────

        private void RefreshView()
        {
            Panel.SelectTab((int)currentTab);
            currentRows.Clear();

            var itemType = TabToItemType(currentTab);
            var rows     = RcDataTableManager.ShopDataTable?.GetItemsByType(itemType);

            if (rows == null || rows.Count == 0)
            {
                Panel.RefreshItemList((int)currentTab, 0, null);
                UpdateSelectedDisplay();
                return;
            }

            foreach (var r in rows) currentRows.Add(r);

            Panel.RefreshItemList((int)currentTab, currentRows.Count, (index, widget) =>
            {
                var row    = currentRows[index];
                var visual = GetVisual(row);
                ResolveSlotPriceDisplay(row, out string priceLabel, out RcShopCostType? costIconType, out bool dimPrice);

                widget.Setup(
                    index,
                    visual.Color,
                    visual.Icon,
                    visual.ProductCurrency,
                    visual.QuantityLabel,
                    priceLabel,
                    costIconType,
                    dimPrice,
                    HandleItemSelected);
                widget.SetState(ResolveState(row, index));
            });

            UpdateSelectedDisplay();
        }

        /// <summary>선택만 바뀐 경우 — Setup 재호출 없이 슬롯 상태만 경량 갱신.</summary>
        private void RefreshSelectionStates()
        {
            Panel.RefreshItemStates((int)currentTab, (index, widget) =>
            {
                if (index < 0 || index >= currentRows.Count) return;
                widget.SetState(ResolveState(currentRows[index], index));
            });
            UpdateSelectedDisplay();
        }

        private async UniTaskVoid RefreshAdAvailabilityAsync()
        {
            try
            {
                bool next = await RcAdRewardService.Instance.CanClaimAsync();
                if (Panel == null) return;

                bool changed = !adStatusLoaded || adCanClaim != next;
                adStatusLoaded = true;
                adCanClaim     = next;

                if (changed && currentTab == RcShopTabType.Currency)
                    RefreshView();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[RcUIShop] 광고 가능 여부 조회 실패: {e.Message}");
                adStatusLoaded = true;
                adCanClaim     = false;
                if (currentTab == RcShopTabType.Currency)
                    RefreshView();
            }
        }

        // ─── State / Visual ─────────────────────────────────────────────────

        private RcShopItemState ResolveState(RcShopRow row, int index)
        {
            if (index == selectedIndex) return RcShopItemState.Selected;
            if (RcShopSystem.IsOwned(row)) return RcShopItemState.Owned;
            return RcShopItemState.Normal;
        }

        private ItemVisual GetVisual(RcShopRow row)
        {
            switch (row.ItemType)
            {
                case RcItemType.Sticker:
                {
                    var table = RcDataTableManager.StickerTable;
                    if (table != null && table.TryFind(row.ItemId, out var sticker))
                    {
                        var name = !string.IsNullOrEmpty(sticker.Name) ? sticker.Name : row.ItemId.ToString();
                        return new ItemVisual { Color = Color.white, Icon = sticker.Icon, Name = name };
                    }
                    return new ItemVisual { Color = Color.white, Icon = null, Name = row.ItemId.ToString() };
                }
                case RcItemType.Currency:
                {
                    if (row.Effect is RcAddCurrencyEffect currencyEffect)
                    {
                        string qty  = $"x{currencyEffect.Amount:N0}";
                        string name = $"{currencyEffect.CurrencyType} {qty}";
                        return new ItemVisual
                        {
                            Color           = CurrencyFallbackColor,
                            Icon            = null,
                            ProductCurrency = currencyEffect.CurrencyType,
                            QuantityLabel   = qty,
                            Name            = name,
                        };
                    }
                    return new ItemVisual { Color = CurrencyFallbackColor, Icon = null, Name = row.ItemId.ToString() };
                }
                default:
                    return new ItemVisual { Color = Color.white, Icon = null, Name = row.ItemId.ToString() };
            }
        }

        // ─── Selected Display ────────────────────────────────────────────────

        private void UpdateSelectedDisplay()
        {
            if (Panel == null) return;

            if (selectedIndex < 0 || !selectedRow.HasValue)
            {
                Panel.SetSelectedItemName("");
                Panel.SetSelectedItemPrice("");
                Panel.SetBuyButtonInteractable(false);
                return;
            }

            var row = selectedRow.Value;
            Panel.SetSelectedItemName(GetVisual(row).Name);

            if (RcShopSystem.IsOwned(row))
            {
                Panel.SetSelectedItemPrice("Owned");
                Panel.SetBuyButtonInteractable(false);
                return;
            }

            if (row.CostType == RcShopCostType.Ad)
            {
                Panel.SetSelectedItemPrice(FormatAdPriceLabel());
                Panel.SetBuyButtonInteractable(adStatusLoaded && adCanClaim && row.Effect != null);
                return;
            }

            Panel.SetSelectedItemPrice(FormatCost(row));
            Panel.SetBuyButtonInteractable(row.Effect != null);
        }

        // ─── Handlers ───────────────────────────────────────────────────────

        private void HandleTabChanged(int index)
        {
            var next = (RcShopTabType)index;
            if (currentTab == next) return;
            currentTab    = next;
            selectedIndex = -1;
            selectedRow   = null;

            RcLobbyCube.Instance?.RestoreActiveSkin();
            RefreshView();
        }

        private void HandleItemSelected(int index)
        {
            selectedIndex = index;
            selectedRow   = (index >= 0 && index < currentRows.Count)
                ? currentRows[index]
                : (RcShopRow?)null;

            if (selectedRow.HasValue)
                PreviewItem(selectedRow.Value);

            RefreshSelectionStates();
        }

        private static void PreviewItem(RcShopRow row)
        {
            var cube = RcLobbyCube.Instance;
            if (cube == null) return;

            if (row.ItemType == RcItemType.Sticker)
                cube.PreviewSticker(row.ItemId);
            else
                cube.RestoreActiveSkin();
        }

        private void HandleBuy() => HandleBuyAsync().Forget();

        private async UniTaskVoid HandleBuyAsync()
        {
            if (!selectedRow.HasValue || selectedRow.Value.Effect == null)
            {
                Debug.LogWarning("[RcUIShop] 선택된 아이템 없음 또는 Effect 미설정");
                return;
            }

            var row = selectedRow.Value;

            if (RcShopSystem.IsOwned(row)) return;

            Panel.SetBuyButtonInteractable(false);
            try
            {
                var result = await RcShopSystem.BuyAsync(row);
                switch (result)
                {
                    case RcShopBuyCheck.NotEnoughCurrency:
                        Panel.SetSelectedItemPrice("Not Enough");
                        Panel.SetBuyButtonInteractable(true);
                        return;
                    case RcShopBuyCheck.AdUnavailable:
                        adStatusLoaded = true;
                        adCanClaim     = false;
                        RefreshView();
                        return;
                    case RcShopBuyCheck.AdFailed:
                        Panel.SetSelectedItemPrice("AD Failed");
                        Panel.SetBuyButtonInteractable(true);
                        return;
                }

                if (row.CostType == RcShopCostType.Ad)
                {
                    adStatusLoaded = true;
                    adCanClaim     = false;
                }

                RefreshView();
                RefreshAdAvailabilityAsync().Forget();
            }
            catch (Exception e)
            {
                Debug.LogError($"[RcUIShop] 구매 실패: {e.Message}");
                Panel.SetBuyButtonInteractable(true);
            }
        }

        private void HandleClose() => Panel.Close();

        // ─── Helpers ────────────────────────────────────────────────────────

        private static RcItemType TabToItemType(RcShopTabType tab) => tab switch
        {
            RcShopTabType.Sticker  => RcItemType.Sticker,
            RcShopTabType.Currency => RcItemType.Currency,
            _                      => RcItemType.Sticker,
        };

        private void ResolveSlotPriceDisplay(
            RcShopRow row,
            out string label,
            out RcShopCostType? costIconType,
            out bool dimPrice)
        {
            if (RcShopSystem.IsOwned(row))
            {
                label        = "Owned";
                costIconType = null;
                dimPrice     = true;
                return;
            }

            switch (row.CostType)
            {
                case RcShopCostType.Gold:
                case RcShopCostType.Gem:
                    label        = $"{row.CostValue:N0}";
                    costIconType = row.CostType;
                    dimPrice     = false;
                    break;
                case RcShopCostType.Ad:
                    label        = FormatAdPriceLabel();
                    costIconType = null;
                    dimPrice     = !adStatusLoaded || !adCanClaim;
                    break;
                default:
                    label        = "Free";
                    costIconType = null;
                    dimPrice     = false;
                    break;
            }
        }

        private string FormatAdPriceLabel()
        {
            if (!adStatusLoaded) return "...";
            if (adCanClaim) return "View Ad";

            DateTime nextResetUtc   = DateTime.SpecifyKind(DateTime.UtcNow.Date.AddDays(1), DateTimeKind.Utc);
            DateTime nextResetLocal = nextResetUtc.ToLocalTime();
            return $"Reset {nextResetLocal.ToString("HH:mm", CultureInfo.InvariantCulture)}";
        }

        private static string FormatCost(RcShopRow row) => row.CostType switch
        {
            RcShopCostType.Free => "Free",
            RcShopCostType.Gold => $"{row.CostValue:N0} G",
            RcShopCostType.Ad   => "View Ad",
            _                   => $"{row.CostValue:N0} Gem",
        };
    }
}
