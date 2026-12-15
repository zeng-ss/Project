using System.Collections.Generic;
using Custom.Activity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CasualGame
{
    public class TopActivityForm : ActivityUIFormBase<TopActivity>
    {
        [Header("顶部")] [SerializeField] private TMP_Text timeTxt, progressTxt, redTxt;
        [SerializeField] private Image progressFill;
        [SerializeField] private RectTransform[] multiplierSlots;
        [SerializeField] private RectTransform slotRed;

        [Tooltip("进度条满进度时的宽度；0 = 按 Bar 宽度自动算")] [SerializeField]
        private float fillFullWidth;

        [SerializeField] private LoopListBase loopList;
        [SerializeField] private LoopListItemBase cellPrefab;
        [SerializeField] private Button closeBtn;


        private readonly List<TopActivityStageItemData> _items = new();
        private float _fillHeight;

        protected override void OnOpen(object userData)
        {
            base.OnOpen(userData);

            BindBtn(closeBtn);

            InitProgressBar();
            Activity?.RefreshTimeState();

            BuildList();
            Refresh();
            loopList.ScrollTo(Activity!.MaxStage - Activity.Stage, 0.2f);
        }

        protected override void OnClose(bool isShutdown, object userData)
        {
            RewardPreviewPanel.HideCurrent();
            base.OnClose(isShutdown, userData);
        }

        private void BuildList()
        {
            if (_items.Count > 0) return;
            List<DRTopActivity> stages = TopActivity.GetAllStages();
            stages.Reverse();
            foreach (DRTopActivity row in stages) _items.Add(new TopActivityStageItemData { Row = row });
            loopList.Init(_items, cellPrefab);
        }

        public void Refresh()
        {
            TopActivity activity = Activity;
            if (activity == null) return;

            timeTxt.text = activity.GetRemainTimeText();
            progressTxt.text = activity.AllDone ? "All Finished!" : $"{activity.Helmet}/{activity.NeedHelmet}";
            SetProgress(activity.AllDone ? 1f : activity.Progress);
            var multiplier = TopActivity.GetMultiplierByStreak(activity.Streak);
            redTxt.text = activity.Streak <= 1 ? "x1" : $"x{multiplier}";
            slotRed.anchoredPosition = multiplierSlots[TopActivity.MultiplierIndex(multiplier)].anchoredPosition;

            foreach (TopActivityStageItemData item in _items)
            {
                item.Done = item.Row.Stage < activity.Stage;
                item.Current = item.Row.Stage == activity.Stage;
            }

            loopList.RefreshAllItems();
        }

        // ---------------- 进度条（改宽度，不用 fillAmount） ----------------

        private void InitProgressBar()
        {
            RectTransform rect = progressFill.rectTransform;
            _fillHeight = rect.sizeDelta.y;

            if (fillFullWidth <= 0f)
            {
                var bar = rect.parent as RectTransform;
                fillFullWidth = bar != null ? bar.rect.width - rect.anchoredPosition.x * 2f : rect.sizeDelta.x;
            }

            progressFill.fillAmount = 1f;
        }

        private void SetProgress(float progress)
        {
            progressFill.rectTransform.sizeDelta = new Vector2(fillFullWidth * Mathf.Clamp01(progress), _fillHeight);
        }
    }
}