using System.Collections.Generic;
using CasualGame;
using Framework;
using UnityEngine;

namespace Custom.Activity
{
    public class CupActivityData : ActivityData
    {
        public int CurrentCupNum { get; set; }

        public int CurrentRank { get; set; }

        public CupActivityData(int activityId) : base(activityId)
        {
        }
    }

    public class CupRankItemData : LoopListItemDataBase
    {
        public int Rank;
        public string Name;
        public int AvatarId;
        public int CupNum;
        public bool IsPlayer;
        public List<ItemData> Rewards;
    }

    public class CupActivity : HomeActivity<CupActivityData>
    {
        private const int RankCount = 50;
        public const int WinCupsPerLevel = 3;
        private const int BotCount = RankCount - 1;

        private static readonly string[] BotPrefixes =
        {
            "Mocha", "Latte", "Coco", "Bean", "Milk", "Sugar", "Hazel", "Maple",
            "Berry", "Caramel", "Vanilla", "Almond", "Choco", "Cream", "Honey", "Nutty"
        };

        public override ActivityType ActivityType => ActivityType.CupRank;

        public override ActivityPos ActivityPos => ActivityPos.Right;

        public override int ShowPriority => 40;

        public override int GetTextKey() => 0;

        public override string GetIconName() => string.Empty;

        protected override UIFormType HomeClickForm => UIFormType.CupUIForm;

        protected override CupActivityData CreateActivityData() => new((int)ActivityType);

        public override void ResetProgress()
        {
            base.ResetProgress();
            Data.CurrentCupNum = 0;
            Data.CurrentRank = 0;
        }

        public override void Initial() => CheckCycle();

        public override int RedPointCount() => 0;

        private void AddCup(int count)
        {
            if (count <= 0) return;

            CheckCycle();
            Data.CurrentCupNum += count;
            SaveImmediately();
        }

        public static void AddCup()
            => ActivityManager.GetActivity<CupActivity>().AddCup(WinCupsPerLevel);

        // 当前期号，用来判断是否换期
        private int CurrentCycle => ActivityInfo?.GetCurrentCycleNumber() ?? 0;

        // 换期时清空本期数据
        private void CheckCycle()
        {
            int cycle = CurrentCycle;
            if (Data.cycleNum == cycle) return;

            Data.cycleNum = cycle;
            ResetProgress();
            Save();
        }

        // 本期已经进行了多少小时 机器人按这个增长 
        private float ElapsedHours
        {
            get
            {
                if (ActivityInfo.Duration <= 0) return 0f;

                long remain = GetCurrentEndTimestamp();
                if (remain < 0) return ActivityInfo.Duration;

                return Mathf.Clamp(ActivityInfo.Duration - remain / 3600f, 0f, ActivityInfo.Duration);
            }
        }

        /// 生成 50 条排名 已按 Cup 降序编号
        public List<CupRankItemData> BuildRankList()
        {
            CheckCycle();

            var list = new List<CupRankItemData>(RankCount);
            var random = new System.Random(CurrentCycle * 7919 + 12345);
            float hours = ElapsedHours;
            // 机器人头像随机取玩家可选的头像，老板用的头像跟存档一致
            AvatarCatalog catalog = AvatarCatalog.Instance;
            int avatarCount = catalog != null ? catalog.Avatars.Count : 0;

            // 机器人两天（ActivityInfo.Duration）模拟下来的 Cup：一赢 +3，所以都按 3 的倍数取。
            // 第一名结算 180~210，后面每名递减 3 或 6（随机），越往后越低；中途按已进行时间等比例涨。
            int durationHours = ActivityInfo != null && ActivityInfo.Duration > 0 ? ActivityInfo.Duration : 48;
            float progress = Mathf.Clamp01(hours / durationHours);

            int finalCup = 3 * random.Next(60, 71); // 3×60=180 ~ 3×70=210
            for (int i = 0; i < BotCount; i++)
            {
                if (i > 0)
                {
                    int step = random.NextDouble() < 0.3 ? 6 : 3;
                    finalCup = Mathf.Max(0, finalCup - step);
                }

                list.Add(new CupRankItemData
                {
                    Name = $"{BotPrefixes[i % BotPrefixes.Length]}{i + 1:00}",
                    AvatarId = avatarCount > 0 ? catalog.Avatars[random.Next(0, avatarCount)].id : 1,
                    // 当前时刻的 Cup = 最终值 × 进度，向下取整到 3 的倍数（一局 +3）
                    CupNum = 3 * Mathf.FloorToInt(finalCup * progress / 3f + 0.0001f),
                });
            }

            string userName = ProxyManager.UserProxy.userModel.userName;
            list.Add(new CupRankItemData
            {
                Name = string.IsNullOrEmpty(userName) ? "You" : userName,
                AvatarId = ProxyManager.UserProxy.userModel.userAvatar,
                CupNum = Data.CurrentCupNum,
                IsPlayer = true,
            });

            list.Sort((a, b) => b.CupNum.CompareTo(a.CupNum));

            for (int i = 0; i < list.Count; i++)
            {
                CupRankItemData item = list[i];
                int rank = i + 1;
                item.Rank = rank;
                if (rank <= 10)
                {
                    var rewards = new List<ItemData>(6);
                    foreach (var pair in GameRoot.Config.GetTable<DRCupRank>().GetDataById(i + 1).RewardMap)
                    {
                        rewards.Add(new ItemData(pair.Key, pair.Value));
                    }

                    item.Rewards = rewards;
                }

                if (item.IsPlayer && Data.CurrentRank != item.Rank)
                {
                    Data.CurrentRank = item.Rank;
                    Save();
                }
            }

            return list;
        }
    }
}