using System;
using System.Collections.Generic;
using Engine.UI;
using UnityEngine;

namespace Rolice.UI
{
    /// <summary>
    /// 가방 UI의 전체 뷰(View)를 담당하는 클래스 (보유 스티커 단일 목록).
    /// </summary>
    public class RcUIBagPanel : RcUIPanel
    {
        public void OpenManaged()
        {
            RcUIManager.Instance.OpenBagPanel();
        }

        [Header("Bind Widgets")]
        [SerializeField] private Transform itemListParent;

        [Header("Widget Class")]
        [SerializeField] private RcUIBagItem itemTemplate;

        [Header("Buttons")]
        [SerializeField] private RcButton applyButton;
        [SerializeField] private RcButton resetButton;
        [SerializeField] private RcButton closeButton;

        [Header("Preview & Info")]
        [SerializeField] private GameObject previewRoot;
        [SerializeField] private TMPro.TMP_Text skinNameText;

        private RcUIBagPresenter presenter;
        private readonly List<RcUIBagItem> itemPool = new();

        public event Action OnCloseClicked;
        public event Action OnApplyClicked;
        public event Action OnResetClicked;

        protected override void Awake()
        {
            base.Awake();

            if (closeButton != null) closeButton.OnClick += () => OnCloseClicked?.Invoke();
            if (applyButton != null) applyButton.OnClick += () => OnApplyClicked?.Invoke();
            if (resetButton != null) resetButton.OnClick += () => OnResetClicked?.Invoke();

            if (itemTemplate != null) itemTemplate.gameObject.SetActive(false);
        }

        protected override void OnOpen()
        {
            presenter = new RcUIBagPresenter();
            presenter.Bind(this);
        }

        protected override void OnBeforeClose()
        {
            presenter?.Unbind();
            presenter = null;
        }

        public void SetSelectedSkinName(string name)
        {
            if (skinNameText != null)
                skinNameText.text = name;
        }

        public void RefreshItemList(int count, Action<int, RcUIBagItem> binder)
        {
            if (itemListParent == null) return;

            foreach (var item in itemPool)
                item.gameObject.SetActive(false);

            for (int i = 0; i < count; i++)
            {
                RcUIBagItem widget;
                if (i < itemPool.Count)
                {
                    widget = itemPool[i];
                }
                else
                {
                    widget = Instantiate(itemTemplate, itemListParent);
                    widget.Initialize();
                    itemPool.Add(widget);
                }

                widget.gameObject.SetActive(true);
                binder?.Invoke(i, widget);
            }
        }

        private void OnDestroy()
        {
            foreach (var item in itemPool)
                item.Cleanup();
        }
    }
}
