using Custom.Activity;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CasualGame
{
    /// <summary>
    /// 七日登录的普通奖励格（Day1-6），预制体 Day1.prefab。
    /// 内容不写死，由面板按天 Setup，再 Refresh 成当前状态。
    /// 奖励固定，图标只在内容真的变化时才重新加载。
    /// </summary>
    public class SevenDayLoginCell : SevenDayLoginCellBase
    {
        [SerializeField] private Image card;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text dayTxt;
        [SerializeField] private TMP_Text countTxt;
        [SerializeField] private GameObject check;

        private static Sprite _cardSprite;
        private static Sprite _cardActiveSprite;

        private int _day;
        private AtlasLoader _atlas;
        private Tween _tween;

        // 上次显示的奖励，没变就不重复加载图标
        private int _lastItemType = int.MinValue;
        private int _lastCount;
        private bool _lastInfinite;

        /// <summary>由面板在生成时调用，告诉格子自己是第几天。</summary>
        public void Setup(int day, AtlasLoader atlas)
        {
            _day = day;
            _atlas = atlas;
            dayTxt.text = $"Day{day}";
        }

        public override void Refresh()
        {
            SevenDayLoginActivity login = ActivityManager.GetActivity<SevenDayLoginActivity>();
            if (login == null) return;

            bool claimed = _day <= login.ClaimedCount;
            bool claimable = login.CanClaimToday && _day == login.NextDay;

            var rewards = login.GetDayRewards(_day);
            DRSevenDayLogin reward = rewards.Count > 0 ? rewards[0] : null;
            countTxt.text = reward != null ? SevenDayLoginActivity.Describe(reward) : string.Empty;
            LoadIcon(reward);

            check.SetActive(claimed);
            card.sprite = claimable
                ? _cardActiveSprite ??= Resources.Load<Sprite>("Activity/seven_card_active")
                : _cardSprite ??= Resources.Load<Sprite>("Activity/seven_card");

            // 高亮卡是亮黄色，文字改深棕才看得清
            dayTxt.color = claimable ? new Color(0.42f, 0.23f, 0.05f) : new Color(1f, 0.95f, 0.86f);
            countTxt.color = claimable ? new Color(0.32f, 0.17f, 0.03f) : Color.white;

            // 未解锁的格子压暗，让今天能领的那个跳出来
            icon.color = claimable || claimed ? Color.white : new Color(1f, 1f, 1f, 0.45f);
            countTxt.alpha = claimable ? 1f : claimed ? 0.9f : 0.55f;
        }

        public override void PlayAnimation()
        {
            _tween?.Kill(true);
            transform.localScale = Vector3.zero;

            // 依次弹出来，能领的那个弹完继续呼吸
            Sequence sequence = DOTween.Sequence().SetUpdate(true).SetDelay(_day * 0.1f);
            sequence.Append(transform.DOScale(Vector3.one, 0.5f).SetEase(Ease.OutBack));

            SevenDayLoginActivity login = ActivityManager.GetActivity<SevenDayLoginActivity>();
            if (login.CanClaimToday && _day == login.NextDay)
            {
                sequence.Append(transform.DOScale(1.05f, 0.8f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine));
            }

            _tween = sequence;
        }

        private void LoadIcon(DRSevenDayLogin reward)
        {
            if (reward == null)
            {
                if (icon.enabled) icon.enabled = false;
                return;
            }

            if (_lastItemType == reward.ItemType
                && _lastCount == reward.Count
                && _lastInfinite == reward.IsInfiniteEnergy) return;

            _lastItemType = reward.ItemType;
            _lastCount = reward.Count;
            _lastInfinite = reward.IsInfiniteEnergy;

            icon.enabled = true;
            if (reward.IsInfiniteEnergy)
            {
                icon.sprite = Resources.Load<Sprite>("Activity/lucky_energy");
                return;
            }

            _atlas.LoadSprite(icon, new ItemData(reward.ItemType, reward.Count).GetSpritePath());
        }

        private void OnDisable() => _tween?.Kill();
    }
}