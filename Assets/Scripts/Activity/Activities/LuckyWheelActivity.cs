using CasualGame;
using Framework;
using UnityEngine;

namespace Custom.Activity
{
    public class LuckyWheelActivityData : ActivityData
    {
        /// <summary>今天已经转了几次。</summary>
        public int SpinsUsed { get; set; }

        /// <summary>上次重置的日期（yyyyMMdd），跨天自动恢复次数。</summary>
        public int LastResetDay { get; set; }

        public LuckyWheelActivityData(int activityId) : base(activityId)
        {
        }
    }

    /// <summary>
    /// 幸运转盘：每天若干次免费抽奖，按 tbluckywheel 的权重抽一个扇区并发放奖励。
    /// 数据存 ActivityModel.ActivityData[105]（JSON），随 UserProxy 一起存档。
    /// </summary>
    public class LuckyWheelActivity : HomeActivity<LuckyWheelActivityData>
    {
        /// <summary>每天免费次数。</summary>
        private const int DailyFreeSpins = 1;

        public override ActivityType ActivityType => ActivityType.LuckyWheel;

        public override ActivityPos ActivityPos => ActivityPos.Right;

        public override int ShowPriority => 20;

        public override string GetIconName() => "icon_wheel";

        public override string GetEntranceName() => "Lucky Wheel";

        public override int GetTextKey() => 0;

        protected override UIFormType HomeClickForm => UIFormType.Undefined;

        protected override LuckyWheelActivityData CreateActivityData() => new((int)ActivityType.LuckyWheel);

        public int MaxSpins => DailyFreeSpins;

        /// <summary>今天还剩几次。</summary>
        public int RemainSpins
        {
            get
            {
                ResetIfNewDay();
                return Mathf.Max(0, DailyFreeSpins - Data.SpinsUsed);
            }
        }

        /// <summary>还有次数就亮红点。</summary>
        public override int RedPointCount() => RemainSpins > 0 ? 1 : 0;

        public override void Initial() => ResetIfNewDay();

        /// <summary>清空当日抽取次数和日期标记，下次进来又是一次新的。</summary>
        public override void ResetProgress()
        {
            base.ResetProgress();
            Data.SpinsUsed = 0;
            Data.LastResetDay = 0;
        }

        public override void ClickActivityUI()
        {
            int unlockLv = ActivityInfo?.UnlockLv ?? 0;
            if (ProxyManager.UserProxy.GameLevel < unlockLv)
            {
                UIManager.Toast($"Level {unlockLv} unlocks Lucky Wheel");
                return;
            }

            UIMgr.Instance.OpenUIForm(UIFormType.LuckyWheelForm);
        }

        /// <summary>按权重抽一个扇区。</summary>
        public DRLuckyWheel Roll()
        {
            ConfigTable<DRLuckyWheel> table = GameRoot.Config.GetTable<DRLuckyWheel>();

            int totalWeight = 0;
            foreach (var row in table.GetAllDataRows()) totalWeight += Mathf.Max(0, row.Weight);

            int roll = Random.Range(0, totalWeight);
            DRLuckyWheel last = null;
            foreach (var row in table.GetAllDataRows())
            {
                last = row;
                roll -= Mathf.Max(0, row.Weight);
                if (roll < 0) return row;
            }

            return last;
        }

        /// <summary>消耗一次机会，没次数返回 false。</summary>
        public bool ConsumeSpin()
        {
            ResetIfNewDay();
            if (Data.SpinsUsed >= DailyFreeSpins) return false;

            Data.SpinsUsed++;
            SaveImmediately();
            return true;
        }

        /// <summary>发奖：一个扇区可能配多个奖励，全部发。</summary>
        public void GrantReward(DRLuckyWheel reward) => RewardUtil.Grant(reward.RewardMap);

        /// <summary>扇区角标文案，多奖励时补一个 +N。</summary>
        public static string DescribeReward(DRLuckyWheel reward)
        {
            var map = reward.RewardMap;
            if (map == null || map.Count == 0) return string.Empty;

            foreach (var pair in map)
            {
                string text = RewardUtil.Describe(pair.Key, pair.Value);
                return map.Count > 1 ? $"{text} +{map.Count - 1}" : text;
            }

            return string.Empty;
        }

        private void ResetIfNewDay()
        {
            int today = TodayKey();
            if (Data.LastResetDay == today) return;

            Data.LastResetDay = today;
            Data.SpinsUsed = 0;
            Save();
        }

        private static int TodayKey()
        {
            System.DateTime now = System.DateTimeOffset
                .FromUnixTimeSeconds(ActivityHelper.NowSeconds).ToLocalTime().DateTime;
            return now.Year * 10000 + now.Month * 100 + now.Day;
        }
    }
}
