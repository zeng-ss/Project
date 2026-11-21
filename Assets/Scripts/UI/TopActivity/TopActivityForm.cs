using System.Collections.Generic;
using Custom.Activity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CasualGame
{
    /// <summary>
    /// 顶部横条活动面板（Drive-In Cinema）：
    /// 上方是 TeamBattle 的 Spine 动画（直接挂在面板上，不走 Addressables）+ 当前头盔进度 + 倍率，
    /// 下面是无限循环列表，一行一个阶段（左竖条 + 阶段圆，右边奖励卡片）。
    /// </summary>
    public class TopActivityForm : ScaleDialog
    {
        [Header("顶部")]
        [SerializeField] private TMP_Text timeTxt;
        [SerializeField] private TMP_Text progressTxt;
        [SerializeField] private Image progressFill;
        [SerializeField] private TMP_Text streakTxt;
        [Tooltip("进度条满进度时的宽度；0 = 按 Bar 宽度自动算")]
        [SerializeField] private float fillFullWidth;

        [Header("阶段列表")]
        [SerializeField] private LoopListBase loopList;
        [SerializeField] private LoopListItemBase cellPrefab;

        [Header("按钮")]
        [SerializeField] private Button closeBtn;

        private static TopActivity Activity => ActivityManager.GetActivity<TopActivity>();

        private static readonly int[] Multipliers = { 1, 5, 10, 50, 100 };

        private readonly List<TopActivityStageItemData> _items = new();
        private float _fillHeight;

        protected override void OnOpen(object userData)
        {
            base.OnOpen(userData);

            closeBtn.onClick.RemoveAllListeners();
            closeBtn.onClick.AddListener(Close);

            InitProgressBar();
            Activity?.RefreshTimeState();

            BuildList();
            Refresh();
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
            // 配置 1→8，面板从下往上，所以倒着摆（8 在最上面）
            stages.Reverse();

            foreach (DRTopActivity row in stages) _items.Add(new TopActivityStageItemData { Row = row });

            loopList.Init(_items, cellPrefab);
        }

        public void Refresh()
        {
            TopActivity activity = Activity;
            if (activity == null) return;

            timeTxt.text = activity.IsActivated
                ? "Ends in " + activity.GetRemainTimeText()
                : "Starts in " + activity.GetNextRoundRemainTimeText();

            progressTxt.text = activity.AllDone ? "MAX" : $"{activity.Helmet}/{activity.NeedHelmet}";
            SetProgress(activity.AllDone ? 1f : activity.Progress);
            //streakTxt.text = $"Win streak {activity.Streak}   x{activity.Multiplier}";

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
