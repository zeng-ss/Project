using CasualGame;
using Framework;
using UnityEngine;

namespace Custom.Activity
{
    public class PiggyBankActivityData : ActivityData
    {
        public int CurrentCoinNum { get; set; }
        public bool IsFull => CurrentCoinNum >= MaxCoinNum;
        public int CurrentSortOrder { get; set; }

        public int MaxCoinNum
        {
            get
            {
                var table = GameRoot.Config.GetTable<DRPiggyBank>();
                DRPiggyBank dr = table?.GetDataById(CurrentSortOrder);
                if (dr != null) return dr.CoinNum;

                // 超出配置范围：退回最大 id 那一档，避免越界后 NRE
                DRPiggyBank last = null;
                if (table != null)
                {
                    foreach (var row in table.GetAllDataRows())
                    {
                        if (last == null || row.Id > last.Id) last = row;
                    }
                }
                return last != null ? last.CoinNum : 1;
            }
        }

        public PiggyBankActivityData(int activityId) : base(activityId)
        {
        }
    }

    /// <summary>
    /// 存钱罐活动：玩家每获得一笔金币，按比例存进罐子；点入口时一次性领出。
    /// 数据存 ActivityModel.ActivityData[104]（JSON），随 UserProxy 一起存档。
    /// </summary>
    public class PiggyBankActivity : HomeActivity<PiggyBankActivityData>
    {
        /// <summary>容量上限，满了不再累积。</summary>
        private const int MaxCoinNum = 5000;

        /// <summary>每笔金币收入存进存钱罐的比例。</summary>
        private const float SaveRatio = 0.1f;

        public override ActivityType ActivityType => ActivityType.PiggyBank;

        public override ActivityPos ActivityPos => ActivityPos.Left;

        public override int ShowPriority => 10;

        public override string GetIconName() => "icon_piggy";

        public override string GetEntranceName() => "PiggyBank";

        public override int GetTextKey() => 0;

        protected override UIFormType HomeClickForm => UIFormType.Undefined;

        protected override PiggyBankActivityData CreateActivityData() => new((int)ActivityType.PiggyBank);

        /// <summary>罐子里当前存了多少金币。</summary>
        public int CurrentCoinNum => Data.CurrentCoinNum;

        public int Capacity => Data.MaxCoinNum;

        public bool IsFull => Data.IsFull;

        /// <summary>只有存满才可领，也才亮红点。</summary>
        public override int RedPointCount() => Data.IsFull ? 1 : 0;

        /// <summary>入口进度 = 罐子里已存金币 / 当前档位容量。</summary>
        public override float EntryProgress => Capacity > 0 ? Mathf.Clamp01(CurrentCoinNum / (float)Capacity) : 0f;

        /// <summary>是否已存满、可以领取。</summary>
        public bool CanClaim => Data.IsFull;

        public override void Initial()
        {
            // 旧存档没有档位号时从第一档开始
            if (Data.CurrentSortOrder <= 0) Data.CurrentSortOrder = 1;
        }

        /// <summary>清空罐子里的金币，档位回到第一档。</summary>
        public override void ResetProgress()
        {
            base.ResetProgress();
            Data.CurrentCoinNum = 0;
            Data.CurrentSortOrder = 1;
        }

        /// <summary>
        /// 玩家获得金币时调用，按比例存进存钱罐。
        /// 领取走 Claim()，不会反向再存入，不会死循环。
        /// </summary>
        public void AddCoin(int coinAmount)
        {
            if (coinAmount <= 0 || !Data.isEnabled || Data.IsFull) return;

            int save = Mathf.Max(1, Mathf.RoundToInt(coinAmount * SaveRatio));
            Data.CurrentCoinNum = Mathf.Min(Data.MaxCoinNum, Data.CurrentCoinNum + save);

            Save();
        }

        /// <summary>当前档位序号（从 1 开始）。</summary>
        public int TierIndex => Mathf.Max(1, Data.CurrentSortOrder);

        /// <summary>当前档位目标金币数。</summary>
        public int TierTarget => Data.MaxCoinNum;

        /// <summary>配置里一共有几档。</summary>
        public int TierCount
        {
            get
            {
                var table = GameRoot.Config.GetTable<DRPiggyBank>();
                return Mathf.Max(1, table != null ? table.Count : 1);
            }
        }

        private bool IsLastTier => TierIndex >= TierCount;

        /// <summary>存满后才能领走全部金币，未满返回 0。领完立刻切到下一档。</summary>
        public int Claim()
        {
            if (!Data.IsFull) return 0;

            int amount = Data.CurrentCoinNum;
            Data.CurrentCoinNum = 0;

            ProxyManager.UserProxy.AddItem((int)ItemType.Coin, amount);

            // 不是最后一档才推进，最后一档领完停在原地（已通关）
            if (!IsLastTier) Data.CurrentSortOrder = Mathf.Min(TierIndex + 1, TierCount);

            SaveImmediately();
            return amount;
        }

        /// <summary>花对应档位直接拿走金币（当前不接真实支付，先跑通流程）。</summary>
        public bool Purchase(int coinNum)
        {
            if (coinNum <= 0 || !Data.IsFull) return false;

            ProxyManager.UserProxy.AddItem((int)ItemType.Coin, coinNum);
            Data.CurrentCoinNum = 0;
            SaveImmediately();
            return true;
        }

        public override void ClickActivityUI()
        {
            int unlockLv = ActivityInfo?.UnlockLv ?? 0;
            if (ProxyManager.UserProxy.GameLevel < unlockLv)
            {
                UIManager.Toast($"Level {unlockLv} unlocks Piggy Bank");
                return;
            }

            UIMgr.Instance.OpenUIForm(UIFormType.PiggyBankForm);
        }
    }
}