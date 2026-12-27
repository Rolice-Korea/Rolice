using System.Collections.Generic;
using Engine.UI;
using Rolice.System;
using Rolice.System.Backend;
using UnityEngine;

namespace Rolice.UI
{
    /// <summary>
    /// 가방 UI 프레젠터. Default(스티커 없음) + 상점에서 구매한 스티커 목록만 표시하고 장착한다.
    /// </summary>
    public class RcUIBagPresenter : RcUIPresenter<RcUIBagPanel>
    {
        private static readonly Color DefaultEmptyStickerSlotColor = new(0.2f, 0.2f, 0.2f, 1f);

        private uint activeStickerId;
        private uint selectedStickerId;

        // 0번 = Default(스티커 없음), 이후 = 보유 스티커
        private readonly List<RcStickerDataRow> ownedStickers = new();

        protected override void OnInitialize()
        {
            activeStickerId = RcPlayerState.Instance.Data.SelectedStickerId;
            var table = RcDataTableManager.Instance != null ? RcDataTableManager.StickerDataTable : null;
            if (activeStickerId != RcStickerDataTable.NoneId && (table == null || table.FindById(activeStickerId) == null))
            {
                RcStickerSystem.Equip(RcStickerDataTable.NoneId);
                activeStickerId = RcStickerDataTable.NoneId;
            }

            selectedStickerId = activeStickerId;

            Panel.OnCloseClicked += HandleClose;
            Panel.OnApplyClicked += HandleApply;
            Panel.OnResetClicked += HandleReset;

            RefreshView();

            RcLobbyCube.Instance?.RestoreActiveSkin();
            RcLobbyCube.Instance?.SlideToPreview();
        }

        protected override void OnDispose()
        {
            Panel.OnCloseClicked -= HandleClose;
            Panel.OnApplyClicked -= HandleApply;
            Panel.OnResetClicked -= HandleReset;

            RcLobbyCube.Instance?.RestoreActiveSkin();
            RcLobbyCube.Instance?.SlideToCenter();
        }

        private void RefreshView()
        {
            ownedStickers.Clear();

            ownedStickers.Add(new RcStickerDataRow
            {
                Id   = RcStickerDataTable.NoneId,
                Name = "Default",
            });

            var table   = RcDataTableManager.Instance != null ? RcDataTableManager.StickerDataTable : null;
            var economy = RcBackendServices.Economy;
            if (table != null && table.Rows != null && economy != null)
            {
                foreach (var row in table.Rows)
                {
                    if (row.Id == RcStickerDataTable.NoneId) continue;
                    if (economy.HasItem(row.Id.ToString()))
                        ownedStickers.Add(row);
                }
            }

            var itemTable = RcDataTableManager.Instance != null ? RcDataTableManager.ItemDataTable : null;
            Panel.RefreshItemList(ownedStickers.Count, (index, widget) =>
            {
                var entry = ownedStickers[index];
                var icon  = itemTable != null ? itemTable.FindById(entry.Id)?.Icon : null;
                widget.Setup(index, DefaultEmptyStickerSlotColor, icon, HandleItemSelected);
                widget.SetState(selectedStickerId == entry.Id, false);
            });

            UpdateSelectedNameDisplay();
        }

        private void UpdateSelectedNameDisplay()
        {
            if (Panel == null) return;
            Panel.SetSelectedSkinName(ResolveStickerName(selectedStickerId));
        }

        private static string ResolveStickerName(uint stickerId)
        {
            if (stickerId == RcStickerDataTable.NoneId)
                return "Default";

            var table = RcDataTableManager.Instance != null ? RcDataTableManager.StickerDataTable : null;
            if (table != null && table.FindById(stickerId) is { } data && !string.IsNullOrEmpty(data.Name))
                return data.Name;

            return stickerId.ToString();
        }

        private void HandleItemSelected(int index)
        {
            if (index < 0 || index >= ownedStickers.Count) return;

            selectedStickerId = ownedStickers[index].Id;
            RcLobbyCube.Instance?.PreviewSticker(selectedStickerId);

            UpdateSelectedNameDisplay();
            RefreshView();
        }

        private void HandleApply()
        {
            RcStickerSystem.Equip(selectedStickerId);
            activeStickerId = selectedStickerId;

            RcLobbyCube.Instance?.RestoreActiveSkin();
            Debug.Log($"[RcUIBag] Sticker Applied: {activeStickerId}");
        }

        private void HandleReset()
        {
            selectedStickerId = activeStickerId;
            RcLobbyCube.Instance?.RestoreActiveSkin();
            RefreshView();
        }

        private void HandleClose()
        {
            Panel.Close();
        }
    }
}
