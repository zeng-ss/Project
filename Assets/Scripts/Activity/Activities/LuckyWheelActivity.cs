using CasualGame;
using Framework;
using UnityEngine;

namespace Custom.Activity
{
    public class LuckyWheelActivityData : ActivityData
    {
        /// <summary>上次重置的日期（yyyyMMdd），跨天自动恢复次数。</summary>
        public int LastResetDay { get; set; }

        public bool HasSpinToday { get; set; }

        public LuckyWheelActivityData(int activityId) : base(activityId)
        {
        }
    }

    public class LuckyWheelActivity : HomeActivity<LuckyWheelActivityData>
    {
        public override ActivityType ActivityType => ActivityType.LuckyWheel;

        public override ActivityPos ActivityPos => ActivityPos.Right;

        public override int ShowPriority => 20;

        public override string GetIconName() => "icon_wheel";

        public override string GetEntranceName() => "Lucky Wheel";

        public override int GetTextKey() => 0;

        protected override UIFormType HomeClickForm => UIFormType.Undefined;

        protected override LuckyWheelActivityData CreateActivityData() => new((int)ActivityType.LuckyWheel);

        public override int RedPointCount() => Data.HasSpinToday ? 1 : 0;

        public override void Initial() => ResetIfNewDay();

        /// 清空当日抽取次数和日期标记，下次进来又是一次新的
        public override void ResetProgress()
        {
            base.ResetProgress();
            Data.HasSpinToday = false;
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

        /// 按权重抽一个扇区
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

        /// 消耗一次机会，没次数返回 false
        public bool ConsumeSpin()
        {
            ResetIfNewDay();
            if (Data.HasSpinToday) return false;

            Data.HasSpinToday = true;
            SaveImmediately();
            return true;
        }

        /// 发奖：一个扇区可能配多个奖励，全部发
        public void GrantReward(DRLuckyWheel reward) => RewardUtil.Grant(reward.RewardMap);

        /// 扇区角标文案，多奖励时补一个 +N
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
            Data.HasSpinToday = false;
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