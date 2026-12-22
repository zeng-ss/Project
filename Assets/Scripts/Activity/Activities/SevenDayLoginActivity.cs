using System.Collections.Generic;
using CasualGame;
using Framework;
using UnityEngine;

namespace Custom.Activity
{
    public class SevenDayLoginActivityData : ActivityData
    {
        /// <summary>已领取的天：bit0 = Day1 … bit6 = Day7（漏签的天永远是 0）。</summary>
        public int ClaimedMask { get; set; }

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

        public override int GetTextKey() => 0;

        protected override UIFormType HomeClickForm => UIFormType.SevenDayLoginForm;

        protected override SevenDayLoginActivityData CreateActivityData() => new((int)ActivityType.SevenDayLogin);

        /// <summary>存档里的领取记录是不是本期的（换期后旧记录作废）。</summary>
        private bool IsCurrentCycle
        {
            get
            {
                DRActivityInfo info = ActivityInfo;
                if (info == null || info.Duration == -1) return true;
                int cycle = info.GetCurrentCycleNumber();
                return cycle < 0 || Data.cycleNum == cycle;
            }
        }

        /// <summary>
        /// 今天是本期第几天（按日历天数走，1 起；活动窗口外可能为 0 或大于 7）。
        /// 漏签不补：没领的那天过去就过去了，第二天照样往后走。
        /// </summary>
        public int CycleDay => ActivityInfo?.GetCycleDayNumber() ?? 0;

        /// <summary>用于展示的今天（夹在 1 ~ 7）。</summary>
        public int TodayDay => Mathf.Clamp(CycleDay, 1, TotalDays);

        public bool IsDayClaimed(int day)
            => day >= 1 && day <= TotalDays && IsCurrentCycle && (Data.ClaimedMask & (1 << (day - 1))) != 0;

        /// <summary>漏签：已经过去的、没领的天（格子变黑，不能再补领）。</summary>
        public bool IsDayMissed(int day)
            => day >= 1 && day <= TotalDays && day < CycleDay && !IsDayClaimed(day);

        /// <summary>今天还能领：今天是活动期内且今天这份还没领。</summary>
        public bool CanClaimToday => CycleDay >= 1 && CycleDay <= TotalDays && !IsDayClaimed(CycleDay);

        /// <summary>已经领到的天数。</summary>
        public int ClaimedCount
        {
            get
            {
                if (!IsCurrentCycle) return 0;

                int mask = Data.ClaimedMask & ((1 << TotalDays) - 1);
                int count = 0;
                for (; mask != 0; mask &= mask - 1) count++;
                return count;
            }
        }

        /// <summary>七天全部领完（漏签过就不可能全领完）。</summary>
        public bool AllClaimed => ClaimedCount >= TotalDays;

        /// <summary>今天能领的就是今天这一天。</summary>
        public int NextCanClaimDay => TodayDay;

        /// <summary>主页入口进度按天数算：Day N / 7，不再按已领数量。</summary>
        public override float EntryProgress => Mathf.Clamp01(TodayDay / (float)TotalDays);

        public override int RedPointCount() => CanClaimToday ? 1 : 0;

        public override void Initial()
        {
            ResetIfNewCycle();
            SanitizeClaimedMask();
        }

        public override void NewDay()
        {
            base.NewDay();
            ResetIfNewCycle();
            SanitizeClaimedMask();
            Save();
        }

        public override void ResetProgress()
        {
            base.ResetProgress();
            Data.ClaimedMask = 0;
        }

        /// <summary>
        /// 清掉不可能存在的"未来天"领取记录：只能领今天这一天，所以 bit 只该落在 1~CycleDay。
        /// 之前的 bug 会把空记录写成全 1（127），下次打开面板就全显示已领取；这里自动把这种脏数据清空。
        /// </summary>
        private void SanitizeClaimedMask()
        {
            int validDays = Mathf.Clamp(CycleDay, 0, TotalDays);
            int futureMask = ((1 << TotalDays) - 1) & ~((1 << validDays) - 1);
            if ((Data.ClaimedMask & futureMask) == 0) return;

            Data.ClaimedMask = 0;
            Save();
        }

        public override void ClickActivityUI()
        {
            if (BlockClickIfUnavailable()) return;
            UIMgr.Instance.OpenUIForm(UIFormType.SevenDayLoginForm);
        }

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

        public Dictionary<int, int> Claim()
        {
            ResetIfNewCycle();
            SanitizeClaimedMask();
            if (!CanClaimToday) return null;

            int day = CycleDay;
            Dictionary<int, int> rewards = GetDayRewards(day);
            RewardUtil.Grant(rewards);

            Data.ClaimedMask |= 1 << (day - 1);
            SaveImmediately();
            return rewards;
        }
    }
}
