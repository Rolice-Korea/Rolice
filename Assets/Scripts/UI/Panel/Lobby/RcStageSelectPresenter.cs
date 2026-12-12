using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Engine.UI;
using Rolice.System;

namespace Rolice.UI
{
    public class RcStageSelectPresenter : RcUIPresenter<RcStageSelectPanel>
    {
        private static readonly int[] GridSizes = { 4, 5, 6 };

        private readonly List<RcStageSelectPanel.StageItemData> itemBuffer = new(GridSizes.Length);
        private bool isStarting;

        protected override void OnInitialize()
        {
            Panel.OnGridSizeSelected += HandleGridSizeSelected;
            RefreshGridSizeList();
        }

        protected override void OnDispose()
        {
            Panel.OnGridSizeSelected -= HandleGridSizeSelected;
        }

        public void RefreshGridSizeList()
        {
            itemBuffer.Clear();
            for (int i = 0; i < GridSizes.Length; i++)
            {
                int size = GridSizes[i];
                itemBuffer.Add(new RcStageSelectPanel.StageItemData
                {
                    GridSize = size,
                    Label    = $"{size}x{size}",
                    State    = RcStageState.Unlocked,
                });
            }

            Panel.SetupItems(itemBuffer);
            Panel.PlayEntryAnimation();
        }

        private void HandleGridSizeSelected(int gridSize)
        {
            StartGameAsync(gridSize).Forget();
        }

        private async UniTaskVoid StartGameAsync(int gridSize)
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
            RcGameFlowManager.Instance.StartRandomGame(gridSize);
        }
    }
}
