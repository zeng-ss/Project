using System.Collections.Generic;
using CasualGame;
using Framework;
using UnityEngine;

namespace Custom.Activity
{
    public class SevenDayLoginActivityData : ActivityData
    {
        /// <summary>已经领到第几天（0 表示一天都没领）。</summary>
        public int ClaimedDays { get; set; }

        /// <summary>上次领取日期（yyyyMMdd），同一天只能领一天。</summary>
        public int LastClaimDay { get; set; }

        public SevenDayLoginActivityData(int activityId) : base(activityId)
        {
        }
    }

    /// <summary>
    /// 七日登录：活动期内每天可领一天奖励，第 7 天是一组大奖。
    /// 奖励来自 tbsevendaylogin.json（DRSevenDayLogin），同一天可以配多行。
    /// 数据存 ActivityModel.ActivityData[102]（JSON），随 UserProxy 一起存档。
    /// </summary>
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

        /// <summary>已经领到的天数。</summary>
        public int ClaimedCount => Mathf.Clamp(Data.ClaimedDays, 0, TotalDays);

        /// <summary>接下来能领的是第几天。</summary>
        public int NextDay => Mathf.Min(ClaimedCount + 1, TotalDays);

        /// <summary>七天全部领完。</summary>
        public bool AllClaimed => ClaimedCount >= TotalDays;

        /// <summary>今天还能领（每天最多领一天）。</summary>
        public bool CanClaimToday => !AllClaimed && Data.LastClaimDay != TodayKey();

        /// <summary>还有奖励没领就亮红点。</summary>
        public override int RedPointCount() => CanClaimToday ? 1 : 0;

        public override void Initial()
        {
        }

        public override void Activate() => Data.isEnabled = true;

        public override void Close()
        {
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

        /// <summary>某一天的全部奖励，按 sortOrder 排。</summary>
        public List<DRSevenDayLogin> GetDayRewards(int day)
        {
            var rewards = new List<DRSevenDayLogin>();
            ConfigTable<DRSevenDayLogin> table = GameRoot.Config.GetTable<DRSevenDayLogin>();
            if (table == null) return rewards;

            foreach (var row in table.GetAllDataRows())
            {
                if (row.Day == day) rewards.Add(row);
            }

            rewards.Sort((a, b) => a.SortOrder.CompareTo(b.SortOrder));
            return rewards;
        }

        /// <summary>领今天的奖励，领不到返回 null。</summary>
        public List<DRSevenDayLogin> Claim()
        {
            if (!CanClaimToday) return null;

            List<DRSevenDayLogin> rewards = GetDayRewards(NextDay);
            Grant(rewards);

            Data.ClaimedDays = ClaimedCount + 1;
            Data.LastClaimDay = TodayKey();
            SaveImmediately();
            return rewards;
        }

        /// <summary>发奖：金币/道具进背包，无限体力按时长叠加。</summary>
        public static void Grant(IEnumerable<DRSevenDayLogin> rewards)
        {
            foreach (var reward in rewards)
            {
                if (reward.IsInfiniteEnergy)
                {
                    EnergyManager.AddUnlimitedMinutes(reward.EnergyMinutes);
                    continue;
                }

                ProxyManager.UserProxy.AddItem(reward.ItemType, reward.Count);
                ProxyManager.UserProxy.NotifyCurrency(reward.ItemType);
            }
        }

        /// <summary>奖励角标文案：金币给数量，道具给 xN，无限体力给分钟。</summary>
        public static string Describe(DRSevenDayLogin reward)
        {
            if (reward.IsInfiniteEnergy) return $"{reward.EnergyMinutes}m";
            return reward.ItemType == (int)ItemType.Coin ? reward.Count.ToString() : $"x{reward.Count}";
        }

        private static int TodayKey()
        {
            System.DateTime now = System.DateTime.Now;
            return now.Year * 10000 + now.Month * 100 + now.Day;
        }
    }
}
