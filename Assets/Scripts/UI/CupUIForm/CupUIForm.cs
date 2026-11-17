using System.Collections.Generic;
using System.Linq;
using Custom.Activity;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CasualGame
{
    public class CupUIForm : ScaleDialog
    {
        [Header("列表")] [SerializeField] private LoopListBase loopList;
        [SerializeField] private LoopListItemBase cellPrefab;
        [SerializeField] private CupRankCell myCell;

        [Header("文本与按钮")] [SerializeField] private TMP_Text timeTxt;
        [SerializeField] private TMP_Text tipTxt;
        [SerializeField] private Button closeBtn;

        /// 滑入动画的起始横向偏移
        private const float SlideOffsetX = 1050;
        private static CupActivity Cup => ActivityManager.GetActivity<CupActivity>();

        private readonly List<CupRankItemData> _items = new();
        private float _timer;

        // 玩家在列表里的下标，-1 表示没有玩家数据
        private int _meIndex = -1;

        protected override void OnOpen(object userData)
        {
            base.OnOpen(userData);

            closeBtn.onClick.RemoveAllListeners();
            closeBtn.onClick.AddListener(Close);

            loopList.Scrolled -= RefreshMyRowVisible;
            loopList.Scrolled += RefreshMyRowVisible;

            RefreshList();
            RefreshTime();
        }

        protected override void OnUpdate(float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(elapseSeconds, realElapseSeconds);

            _timer += realElapseSeconds;
            if (_timer < 1f) return;
            _timer = 0f;
            RefreshTime();
        }

        private void RefreshList()
        {
            _items.Clear();
            _items.AddRange(Cup.BuildRankList());
            loopList.Init(_items, cellPrefab);

            CupRankItemData me = _items.FirstOrDefault(item => item.IsPlayer);
            _meIndex = me != null ? _items.IndexOf(me) : -1;
            if (me == null) return;

            myCell.OnRefresh(me);
            myCell.Rect.sizeDelta = new Vector2(880, myCell.Rect.sizeDelta.y);
            // loopList.ScrollTo(Mathf.Max(0, me.Rank - 3), 0.8f);
            RefreshMyRowVisible();
            loopList.PlaySlideIn();
            PlayMyCellIntro();
        }

        private void PlayMyCellIntro()
        {
            if (!myCell.gameObject.activeSelf) return;

            RectTransform rect = myCell.Rect;
            rect.DOKill();
            rect.anchoredPosition = new Vector2(SlideOffsetX, rect.anchoredPosition.y);
            rect.DOAnchorPosX(0f, 0.4f).SetDelay(0.1f).SetEase(Ease.OutCubic);
        }

        private void RefreshMyRowVisible()
        {
            if (_meIndex < 0) return;
            myCell.gameObject.SetActive(!loopList.IsIndexVisible(_meIndex));
        }

        protected override void OnClose(bool isShutdown, object userData)
        {
            loopList.Scrolled -= RefreshMyRowVisible;
            RewardPreviewPanel.HideCurrent();
            base.OnClose(isShutdown, userData);
        }

        private void RefreshTime()
        {
            if (Cup == null) return;

            if (Cup.IsActivated)
            {
                timeTxt.text = "Ends in " + Cup.GetRemainTimeText();
                tipTxt.text = "Tap the chest to preview rank rewards";
            }
            else
            {
                timeTxt.text = "Starts in " + Cup.GetNextRoundRemainTimeText();
                tipTxt.text = "Cup is closed, come back later";
            }
        }
    }
}