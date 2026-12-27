using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Engine.UI;
using Rolice.System;

namespace Rolice.UI
{
    public class RcStageSelectPresenter : RcUIPresenter<RcStageSelectPanel>
    {
        private readonly List<RcStageSelectPanel.StageItemData> itemBuffer = new();
        private bool isStarting;

        protected override void OnInitialize()
        {
            Panel.OnStageSelected += HandleStageSelected;
            RefreshStageList();
        }

        protected override void OnDispose()
        {
            Panel.OnStageSelected -= HandleStageSelected;
        }

        public void RefreshStageList()
        {
            itemBuffer.Clear();
            foreach (var stage in RcDataTableManager.StageDataTable.Rows)
            {
                itemBuffer.Add(new RcStageSelectPanel.StageItemData
                {
                    StageId = stage.Id,
                    Label   = $"{stage.RowCount} x {stage.ColumnCount}",
                    State   = RcStageState.Unlocked,
                });
            }

            Panel.SetupItems(itemBuffer);
            Panel.PlayEntryAnimation();
        }

        private void HandleStageSelected(uint stageId)
        {
            StartGameAsync(stageId).Forget();
        }

        private async UniTaskVoid StartGameAsync(uint stageId)
        {
            if (isStarting) return;
            isStarting = true;

            bool heartSpent = false;
            await RcSystemDialogManager.Instance.ShowUntilSuccessAsync(async () =>
            {
                heartSpent = await RcHeartManager.Instance.TrySpendAsync();
            }, "Connection failed.\nPlease retry.");

            if (!heartSpent)
            {
                RcUIManager.Instance.Open<RcUIShopHeartPanel>();
                isStarting = false;
                return;
            }

            isStarting = false;
            RcGameFlowManager.Instance.StartStage(stageId);
        }
    }
}
