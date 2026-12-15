using System.Collections.Generic;
using Custom.Activity;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CasualGame
{
    public class SevenDayLoginDay7 : SevenDayLoginCellBase
    {
        [SerializeField] private Image card;
        [SerializeField] private TMP_Text dayTxt;
        [SerializeField] private RectTransform rewardRoot;
        [SerializeField] private GameObject rewardTemplate, check;

        /// <summary>奖励之间的横向间距（模板宽 104 + 14）。</summary>
        private const float RewardStep = 118f;

        /// <summary>克隆出来的奖励项，建一次后一直复用。</summary>
        private class RewardView
        {
            public GameObject go;
            public RectTransform rect;
            public Image icon;
            public TMP_Text count;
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
            bool claimed = login.IsDayClaimed(total);
            _claimable = login.CanClaimToday && login.CycleDay == total;
            bool missed = login.IsDayMissed(total);

            dayTxt.text = "Day7";
            card.sprite = _day7Sprite ??= Resources.Load<Sprite>("Activity/seven_day7");
            RefreshRewards(login.GetDayRewards(total));

            check.SetActive(claimed);

            // 漏签：Day7 也一样整张压黑
            card.color = missed ? new Color(0.13f, 0.12f, 0.12f, 1f) : Color.white;
            dayTxt.color = missed ? new Color(0.52f, 0.5f, 0.48f, 1f) : new Color(1f, 0.98f, 0.9f, 1f);
            foreach (RewardView view in _rewards)
            {
                view.icon.color = missed ? new Color(0.4f, 0.4f, 0.43f, 0.35f) : Color.white;
                view.count.color = missed ? new Color(0.52f, 0.5f, 0.48f, 0.75f) : Color.white;
            }
        }

        public override void PlayAnimation()
        {
            _tween?.Kill(true);
            transform.localScale = Vector3.zero;

            Sequence sequence = DOTween.Sequence().SetUpdate(true).SetDelay(0.5f);
            sequence.Append(transform.DOScale(Vector3.one, 0.5f).SetEase(Ease.OutBack));

            if (_claimable)
            {
                sequence.Append(transform.DOScale(1.025f, 0.9f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine));
            }

            _tween = sequence;
        }

        /// <summary>数量不够才补建，多余的隐藏，永远不销毁。</summary>
        private void RefreshRewards(Dictionary<int, int> rewards)
        {
            var list = new List<KeyValuePair<int, int>>(rewards);
            while (_rewards.Count < list.Count) _rewards.Add(CreateRewardView());

            for (int i = 0; i < _rewards.Count; i++)
            {
                RewardView view = _rewards[i];
                bool used = i < list.Count;
                view.go.SetActive(used);
                if (!used) continue;

                KeyValuePair<int, int> reward = list[i];
                view.rect.anchoredPosition = new Vector2((i - (list.Count - 1) * 0.5f) * RewardStep, 0f);
                view.count.text = RewardUtil.Describe(reward.Key, reward.Value);
                _atlas.LoadSprite(view.icon, new ItemData(reward.Key, reward.Value).GetSpritePath());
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

        private void OnDisable() => _tween?.Kill();
    }
}