using System.Collections.Generic;
using CasualGame;
using Framework;

namespace Custom.Activity
{
    public class TopActivityData : ActivityData
    {
        /// 当前连赢次数
        public int Streak { get; set; }

        /// 当前阶段
        public int Stage { get; set; } = 1;

        /// 当前阶段已累计的头盔数
        public int HelmetNum { get; set; }

        public TopActivityData(int activityId) : base(activityId)
        {
        }
    }

    public class TopActivity : HomeActivity<TopActivityData>
    {
        /// 连赢次数对应的头盔倍率
        private static int GetMultiplier(int streak) => streak switch
        {
            >= 5 => 100,
            4 => 50,
            3 => 10,
            2 => 5,
            _ => 1,
        };

        public override ActivityType ActivityType => ActivityType.TopActivity;

        public override ActivityPos ActivityPos => ActivityPos.Top;

        public override bool ShowEntry => true;

        public override int ShowPriority => 0;

        public override string GetEntranceName() => "Drive-In Cinema";

        public override int GetTextKey() => 0;

        public override string GetIconName() => string.Empty;

        public override int RedPointCount() => CanClaim ? 1 : 0;

        protected override UIFormType HomeClickForm => UIFormType.TopActivityForm;

        protected override TopActivityData CreateActivityData() => new((int)ActivityType);

        // 每次通关的倍率排队，横条一次播一次，避免几次连赢攒成 +150 这种超过上限的数字
        private static readonly List<int> PendingGains = new();

        public static bool HasPendingGain => PendingGains.Count > 0;

        /// <summary>队列里所有还没播的加头盔总数：横条拿它换算出"动画开始前"的显示值。</summary>
        public static int PendingGainTotal
        {
            get
            {
                int total = 0;
                foreach (int gain in PendingGains) total += gain;
                return total;
            }
        }

        /// <summary>取走队首的加头盔数量，后面的下次再播。</summary>
        public static int TakePendingGain()
        {
            if (PendingGains.Count == 0) return 0;

            int gain = PendingGains[0];
            PendingGains.RemoveAt(0);
            return gain;
        }

        public override void Initial() => CheckCycle();

        /// <summary>调试时间跳变后重算周期：换期就清空连赢与阶段进度。</summary>
        public void RefreshTimeState() => CheckCycle();

        public override void Activate() => Data.isEnabled = true;

        public override void Close() => Data.isEnabled = false;

        // ---------------- 连赢与头盔 ----------------

        public void AddWin()
        {
            CheckCycle();
            Data.Streak++;
            int gain = GetMultiplier(Data.Streak);
            Data.HelmetNum += gain;
            PendingGains.Add(gain);
            SaveImmediately();
        }

        /// <summary>记录一次失败：连赢清零。</summary>
        public void AddLose()
        {
            CheckCycle();
            if (Data.Streak == 0) return;
            Data.Streak = 0;
            SaveImmediately();
        }

        // ---------------- 阶段与奖励 ----------------

        /// <summary>配置表里全部阶段，按 Stage 升序。</summary>
        public static List<DRTopActivity> GetAllStages()
        {
            var rows = new List<DRTopActivity>();
            ConfigTable<DRTopActivity> table = GameRoot.Config.GetTable<DRTopActivity>();
            if (table == null) return rows;

            foreach (DRTopActivity row in table.GetAllDataRows()) rows.Add(row);
            rows.Sort((a, b) => a.Stage.CompareTo(b.Stage));
            return rows;
        }

        public int Stage => Data.Stage;
        public int Streak => Data.Streak;

        /// <summary>
        /// 横条上倍率文字上一次播到的值：横条拿它当这次 x10 → x50 补间的起点。
        /// 和档位框停在哪个格子上一样是显示状态，不存档，每次运行都从 x1 开始。
        /// </summary>
        public int ShownMultiplier { get; private set; } = 1;

        /// <summary>倍率文字补间结束后记一下，下次从这里继续涨。</summary>
        public void RecordShownMultiplier(int multiplier) => ShownMultiplier = multiplier;

        public int MaxStage
        {
            get
            {
                List<DRTopActivity> rows = GetAllStages();
                return rows.Count > 0 ? rows[^1].Stage : 0;
            }
        }

        /// <summary>所有阶段都领完了。</summary>
        public bool AllDone => Stage > MaxStage;

        public DRTopActivity StageConfig
        {
            get
            {
                foreach (DRTopActivity row in GetAllStages())
                {
                    if (row.Stage == Stage) return row;
                }

                return null;
            }
        }

        public int NeedHelmet => StageConfig?.NeedHelmet ?? 0;

        public int Helmet => Data.HelmetNum;

        /// <summary>当前阶段进度 0~1，主页横条用。</summary>
        public float Progress => NeedHelmet > 0 ? UnityEngine.Mathf.Clamp01(Data.HelmetNum / (float)NeedHelmet) : 0f;

        /// <summary>还有奖励没领 / 动画没播：用来挡住"开始游戏"按钮。</summary>
        public bool HasPendingReward => HasPendingGain || CanClaim;

        /// <summary>当前阶段满了，可以领奖。</summary>
        public bool CanClaim => !AllDone && NeedHelmet > 0 && Data.HelmetNum >= NeedHelmet;

        public List<ItemData> TryClaim()
        {
            CheckCycle();
            if (!CanClaim) return null;

            DRTopActivity config = StageConfig;
            var rewards = config.ItemDatas;

            RewardUtil.Grant(config.RewardMap);

            Data.Stage++;
            Data.HelmetNum -= config.NeedHelmet;
            SaveImmediately();
            return rewards;
        }

        // ---------------- 周期 ----------------

        // 当前期号，用来判断是否换期
        private int CurrentCycle => ActivityInfo?.GetCurrentCycleNumber() ?? 0;

        /// 换期时清空连赢与进度
        private void CheckCycle()
        {
            int cycle = CurrentCycle;
            if (Data.cycleNum == cycle) return;

            Data.cycleNum = cycle;
            Data.Streak = 0;
            Data.Stage = 1;
            Data.HelmetNum = 0;
            ShownMultiplier = 1;
            PendingGains.Clear();
            Save();
        }
    }
}