using System;
using System.Collections.Generic;
using DG.Tweening;
using Engine.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Rolice.UI
{
    /// <summary>
    /// 로비 중앙 하단 보드 크기 선택 패널 (세로 고정 스택, 1클릭 즉시 시작).
    /// </summary>
    public class RcStageSelectPanel : RcUIPanel
    {
        [Header("References")]
        [SerializeField] private Transform contentParent;
        [SerializeField] private RcStageItemWidget itemTemplate;

        private readonly List<RcStageItemWidget> itemPool = new();
        private readonly List<StageItemData> currentItems = new();

        private RcStageSelectPresenter presenter;
        private Sequence entrySequence;

        public struct StageItemData
        {
            public int GridSize;
            public string Label;
            public RcStageState State;
        }

        public event Action<int> OnGridSizeSelected;

        protected override void Awake()
        {
            base.Awake();
            if (itemTemplate != null)
                itemTemplate.gameObject.SetActive(false);
        }

        protected override void OnOpen()
        {
            presenter = new RcStageSelectPresenter();
            presenter.Bind(this);
        }

        protected override void OnBeforeClose()
        {
            entrySequence?.Kill();
            presenter?.Unbind();
            presenter = null;
        }

        private void OnDestroy()
        {
            entrySequence?.Kill();
            foreach (var item in itemPool)
            {
                if (item == null) continue;
                item.OnItemSelected -= HandleItemClicked;
                item.Cleanup();
            }
            itemPool.Clear();
        }

        public void SetupItems(IReadOnlyList<StageItemData> items)
        {
            currentItems.Clear();
            if (contentParent == null || itemTemplate == null || items == null) return;

            for (int i = 0; i < items.Count; i++)
                currentItems.Add(items[i]);

            foreach (var widget in itemPool)
                widget.gameObject.SetActive(false);

            for (int i = 0; i < currentItems.Count; i++)
            {
                RcStageItemWidget widget;
                if (i < itemPool.Count)
                {
                    widget = itemPool[i];
                }
                else
                {
                    widget = Instantiate(itemTemplate, contentParent);
                    widget.Initialize();
                    widget.OnItemSelected += HandleItemClicked;
                    itemPool.Add(widget);
                }

                var data = currentItems[i];
                widget.gameObject.SetActive(true);
                widget.transform.SetSiblingIndex(i + 1); // 비활성 템플릿(0번) 다음으로 위→아래 정렬 보장
                widget.SetData(i, data.Label, data.State);
                widget.SetCarouselVisual(1f, 1f);
                widget.SetSelected(true);
            }

            // 비활성 템플릿 복제본을 SetActive(true)로 전환할 때 LayoutGroup 더티 알림이 누락되므로 즉시 강제 리빌드한다.
            if (contentParent is RectTransform contentRect)
                LayoutRebuilder.ForceRebuildLayoutImmediate(contentRect);
        }

        public void PlayEntryAnimation()
        {
            entrySequence?.Kill();
            entrySequence = DOTween.Sequence();

            const float staggerStep = 0.06f;
            for (int i = 0; i < currentItems.Count && i < itemPool.Count; i++)
            {
                var widget = itemPool[i];
                widget.EvaluateCarousel(0f);

                float delay = i * staggerStep;
                entrySequence.Insert(delay,
                    DOTween.To(() => 0f, v => widget.EvaluateCarousel(v), 1f, 0.22f)
                           .SetEase(Ease.OutBack));
            }

            entrySequence.Play();
        }

        private void HandleItemClicked(int clickedIndex)
        {
            if (clickedIndex < 0 || clickedIndex >= currentItems.Count) return;

            if (clickedIndex < itemPool.Count)
                itemPool[clickedIndex].PlaySelectAnimation();

            OnGridSizeSelected?.Invoke(currentItems[clickedIndex].GridSize);
        }
    }
}
