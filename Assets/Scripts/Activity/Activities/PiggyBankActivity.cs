using CasualGame;
using UnityEngine;

namespace Custom.Activity
{
    public class PiggyBankActivityData : ActivityData
    {
        public int CurrentCoinNum { get; set; }
        public int MaxCoinNum { get; set; }
        public bool IsFull => CurrentCoinNum >= MaxCoinNum;

        public PiggyBankActivityData(int activityId, int maxCoinNum) : base(activityId)
        {
            CurrentCoinNum = 0;
            MaxCoinNum = maxCoinNum;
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

        protected override PiggyBankActivityData CreateActivityData() => new((int)ActivityType.PiggyBank, MaxCoinNum);

        /// <summary>罐子里当前存了多少金币。</summary>
        public int CurrentCoinNum => Data.CurrentCoinNum;

        public int Capacity => Data.MaxCoinNum;

        public bool IsFull => Data.IsFull;

        /// <summary>有金币可领就亮红点。</summary>
        public override int RedPointCount() => Data.CurrentCoinNum > 0 ? 1 : 0;

        public override void Initial()
        {
            // 旧存档没有 MaxCoinNum 时补上，避免容量为 0 导致永远存不进去
            if (Data.MaxCoinNum <= 0) Data.MaxCoinNum = MaxCoinNum;
        }

        public override void Activate()
        {
            Data.isEnabled = true;
        }

        public override void Close()
        {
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

        /// <summary>领走罐子里所有金币，返回实际领取数量。</summary>
        public int Claim()
        {
            if (Data.CurrentCoinNum <= 0) return 0;

            int amount = Data.CurrentCoinNum;
            Data.CurrentCoinNum = 0;

            ProxyManager.UserProxy.AddItem((int)ItemType.Coin, amount);
            SaveImmediately();

            return amount;
        }

        /// <summary>花对应档位直接拿走金币（当前不接真实支付，先跑通流程）。</summary>
        public bool Purchase(int coinNum)
        {
            if (coinNum <= 0) return false;

            ProxyManager.UserProxy.AddItem((int)ItemType.Coin, coinNum);
            Data.CurrentCoinNum = 0;
            SaveImmediately();
            return true;
        }

        public override void ClickActivityUI()
        {
            int unlockLv = ActivityInfo != null ? ActivityInfo.UnlockLv : 0;
            if (ProxyManager.UserProxy.GameLevel < unlockLv)
            {
                UIManager.Toast($"Level {unlockLv} unlocks Piggy Bank");
                return;
            }

            Framework.UIMgr.Instance.OpenUIForm(UIFormType.PiggyBankForm);
        }
    }
}