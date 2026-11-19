using System.Collections.Generic;
using Custom.Activity;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CasualGame
{
    public class SevenDayLoginCell : SevenDayLoginCellBase
    {
        [SerializeField] private Image card, icon;
        [SerializeField] private TMP_Text dayTxt, countTxt;
        [SerializeField] private GameObject check;

        private static Sprite _cardSprite, _cardActiveSprite;

        private int _day;
        private AtlasLoader _atlas;
        private Tween _tween;

        // 上次显示的奖励，没变就不重复加载图标
        private int _lastItemType = int.MinValue;
        private int _lastCount;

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
            bool claimable = login.CanClaimToday && _day == login.NextCanClaimDay;

            bool hasReward = RewardUtil.TryGetFirst(login.GetDayRewards(_day), out KeyValuePair<int, int> reward);
            countTxt.text = hasReward ? RewardUtil.Describe(reward.Key, reward.Value) : string.Empty;
            LoadIcon(hasReward, reward.Key, reward.Value);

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
            Sequence sequence = DOTween.Sequence().SetUpdate(true).SetDelay(_day * 0.07f);
            sequence.Append(transform.DOScale(Vector3.one, 0.3f).SetEase(Ease.OutBack));

            SevenDayLoginActivity login = ActivityManager.GetActivity<SevenDayLoginActivity>();
            if (login.CanClaimToday && _day == login.NextCanClaimDay)
            {
                sequence.Append(transform.DOScale(1.1f, 0.5f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine));
            }

            _tween = sequence;
        }

        private void LoadIcon(bool hasReward, int itemType, int count)
        {
            if (!hasReward)
            {
                if (icon.enabled) icon.enabled = false;
                return;
            }

            if (_lastItemType == itemType && _lastCount == count) return;

            _lastItemType = itemType;
            _lastCount = count;

            icon.enabled = true;
            if (itemType == (int)ItemType.Energy)
            {
                icon.sprite = Resources.Load<Sprite>("Activity/lucky_energy");
                return;
            }

            _atlas.LoadSprite(icon, new ItemData(itemType, count).GetSpritePath());
        }

        private void OnDisable() => _tween?.Kill();
    }
}