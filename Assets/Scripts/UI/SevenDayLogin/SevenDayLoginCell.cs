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

            bool claimed = login.IsDayClaimed(_day);
            bool claimable = login.CanClaimToday && _day == login.CycleDay;
            bool missed = login.IsDayMissed(_day);

            bool hasReward = RewardUtil.TryGetFirst(login.GetDayRewards(_day), out KeyValuePair<int, int> reward);
            countTxt.text = hasReward ? RewardUtil.Describe(reward.Key, reward.Value) : string.Empty;
            _atlas.LoadSprite(icon, new ItemData(reward.Key, reward.Value).GetSpritePath());

            check.SetActive(claimed);
            card.color = Color.white;

            // 漏签：翻篇没领的那天整格压黑，不能再补
            if (missed)
            {
                card.sprite = _cardSprite ??= Resources.Load<Sprite>("Activity/seven_card");
                card.color = new Color(143 / 255f, 143 / 255f, 143 / 255f, 1f);
                dayTxt.color = new Color(0.52f, 0.5f, 0.48f, 1f);
                countTxt.color = new Color(0.5f, 0.48f, 0.46f, 0.75f);
                icon.color = new Color(0.4f, 0.4f, 0.43f, 0.35f);
                return;
            }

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
            if (login.CanClaimToday && _day == login.CycleDay)
            {
                sequence.Append(transform.DOScale(1.1f, 0.5f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine));
            }

            _tween = sequence;
        }

        private void OnDisable() => _tween?.Kill();
    }
}