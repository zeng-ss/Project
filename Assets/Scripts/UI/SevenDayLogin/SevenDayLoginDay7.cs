using System.Collections.Generic;
using Custom.Activity;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CasualGame
{
    /// <summary>
    /// 第七天的组合大奖横幅，预制体 Day7.prefab。
    /// 奖励项只在第一次刷新时创建，之后复用同一批，只更新内容，不销毁重建。
    /// </summary>
    public class SevenDayLoginDay7 : SevenDayLoginCellBase
    {
        [SerializeField] private Image card;
        [SerializeField] private TMP_Text dayTxt;
        [SerializeField] private RectTransform rewardRoot;
        [SerializeField] private GameObject rewardTemplate;
        [SerializeField] private GameObject check;

        /// <summary>奖励之间的横向间距（模板宽 104 + 14）。</summary>
        private const float RewardStep = 118f;

        /// <summary>克隆出来的奖励项，建一次后一直复用。</summary>
        private class RewardView
        {
            public GameObject go;
            public RectTransform rect;
            public Image icon;
            public TMP_Text count;

            // 上次显示的奖励，没变就不重复加载图标
            public int itemType = int.MinValue;
            public int itemCount;
            public bool infiniteEnergy;
        }

        private readonly List<RewardView> _rewards = new();
        private AtlasLoader _atlas;
        private Tween _tween;
        private bool _claimable;
        private static Sprite _day7Sprite;

        public void Setup(AtlasLoader atlas) => _atlas = atlas;

        public override void Refresh()
        {
            SevenDayLoginActivity login = ActivityManager.GetActivity<SevenDayLoginActivity>();
            if (login == null) return;

            int total = SevenDayLoginActivity.TotalDays;
            bool claimed = total <= login.ClaimedCount;
            _claimable = login.CanClaimToday && login.NextDay == total;

            dayTxt.text = "Day7";
            card.sprite = _day7Sprite ??= Resources.Load<Sprite>("Activity/seven_day7");
            RefreshRewards(login.GetDayRewards(total));

            check.SetActive(claimed);
        }

        public override void PlayAnimation()
        {
            _tween?.Kill(true);
            transform.localScale = Vector3.zero;

            Sequence sequence = DOTween.Sequence().SetUpdate(true).SetDelay(0.8f);
            sequence.Append(transform.DOScale(Vector3.one, 0.5f).SetEase(Ease.OutBack));

            if (_claimable)
            {
                sequence.Append(transform.DOScale(1.025f, 0.9f)
                    .SetLoops(-1, LoopType.Yoyo)
                    .SetEase(Ease.InOutSine));
            }

            _tween = sequence;
        }

        /// <summary>数量不够才补建，多余的隐藏，永远不销毁。</summary>
        private void RefreshRewards(List<DRSevenDayLogin> rewards)
        {
            while (_rewards.Count < rewards.Count) _rewards.Add(CreateRewardView());

            for (int i = 0; i < _rewards.Count; i++)
            {
                RewardView view = _rewards[i];
                bool used = i < rewards.Count;
                view.go.SetActive(used);
                if (!used) continue;

                DRSevenDayLogin reward = rewards[i];
                view.rect.anchoredPosition = new Vector2((i - (rewards.Count - 1) * 0.5f) * RewardStep, 0f);
                view.count.text = SevenDayLoginActivity.Describe(reward);
                RefreshIcon(view, reward);
            }
        }

        private RewardView CreateRewardView()
        {
            GameObject go = Instantiate(rewardTemplate, rewardRoot, false);
            go.SetActive(true);
            go.name = $"Reward_{_rewards.Count + 1}";

            return new RewardView
            {
                go = go,
                rect = (RectTransform)go.transform,
                icon = go.transform.Find("Icon").GetComponent<Image>(),
                count = go.transform.Find("Count").GetComponent<TMP_Text>(),
            };
        }

        private void RefreshIcon(RewardView view, DRSevenDayLogin reward)
        {
            if (view.itemType == reward.ItemType
                && view.itemCount == reward.Count
                && view.infiniteEnergy == reward.IsInfiniteEnergy) return;

            view.itemType = reward.ItemType;
            view.itemCount = reward.Count;
            view.infiniteEnergy = reward.IsInfiniteEnergy;

            if (reward.IsInfiniteEnergy)
            {
                view.icon.sprite = Resources.Load<Sprite>("Activity/lucky_energy");
                return;
            }

            _atlas.LoadSprite(view.icon, new ItemData(reward.ItemType, reward.Count).GetSpritePath());
        }

        private void OnDisable() => _tween?.Kill();
    }
}