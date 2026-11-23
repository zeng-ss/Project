using System.Collections.Generic;
using CasualGame;
using Framework;
using UnityEngine;

namespace Custom.Activity
{
    public class SevenDayLoginActivityData : ActivityData
    {
        /// 已经领到第几天
        public int ClaimedDays { get; set; }

        /// 上次领取日期（yyyyMMdd），同一天只能领一天
        public int LastClaimDay { get; set; }

        public SevenDayLoginActivityData(int activityId) : base(activityId)
        {
        }
    }

    public class SevenDayLoginActivity : HomeActivity<SevenDayLoginActivityData>
    {
        public const int TotalDays = 7;

        public override ActivityType ActivityType => ActivityType.SevenDayLogin;

        public override ActivityPos ActivityPos => ActivityPos.Left;

        public override int ShowPriority => 30;

        public override string GetIconName() => "icon_calendar";

        public override string GetEntranceName() => "Login Pass";

        public override int GetTextKey() => 0;

        protected override UIFormType HomeClickForm => UIFormType.SevenDayLoginForm;

        protected override SevenDayLoginActivityData CreateActivityData() => new((int)ActivityType.SevenDayLogin);

        /// 已经领到的天数
        public int ClaimedCount => Mathf.Clamp(Data.ClaimedDays, 0, TotalDays);

        /// 接下来能领的是第几天
        public int NextCanClaimDay => Mathf.Min(ClaimedCount + 1, TotalDays);

        /// 七天全部领完
        public bool AllClaimed => ClaimedCount >= TotalDays;

        /// 今天还能领
        public bool CanClaimToday => !AllClaimed && Data.LastClaimDay != TodayKey();

        public override int RedPointCount() => CanClaimToday ? 1 : 0;

        public override void Initial() => ResetIfNewCycle();

        /// <summary>清空领取进度，新一期从第一天重新开始。</summary>
        public override void ResetProgress()
        {
            base.ResetProgress();
            Data.ClaimedDays = 0;
            Data.LastClaimDay = 0;
        }

        public override void ClickActivityUI()
        {
            int unlockLv = ActivityInfo?.UnlockLv ?? 0;
            if (ProxyManager.UserProxy.GameLevel < unlockLv)
            {
                UIManager.Toast($"Level {unlockLv} unlocks Login Pass");
                return;
            }

            UIMgr.Instance.OpenUIForm(UIFormType.SevenDayLoginForm);
        }

        /// <summary>某一天的全部奖励，同一天多行会合并成一个字典。</summary>
        public Dictionary<int, int> GetDayRewards(int day)
        {
            var rewards = new Dictionary<int, int>();
            ConfigTable<DRSevenDayLogin> table = GameRoot.Config.GetTable<DRSevenDayLogin>();
            if (table == null) return rewards;

            foreach (var row in table.GetAllDataRows())
            {
                if (row.Day != day) continue;
                foreach (var reward in row.RewardMap) rewards[reward.Key] = reward.Value;
            }

            return rewards;
        }

        /// <summary>领今天的奖励，领不到返回 null。</summary>
        public Dictionary<int, int> Claim()
        {
            ResetIfNewCycle();
            if (!CanClaimToday) return null;

            Dictionary<int, int> rewards = GetDayRewards(NextCanClaimDay);
            RewardUtil.Grant(rewards);

            Data.ClaimedDays = ClaimedCount + 1;
            Data.LastClaimDay = TodayKey();
            SaveImmediately();
            return rewards;
        }

        private static int TodayKey()
        {
            System.DateTime now = System.DateTimeOffset
                .FromUnixTimeSeconds(ActivityHelper.NowSeconds).ToLocalTime().DateTime;
            return now.Year * 10000 + now.Month * 100 + now.Day;
        }
    }
}