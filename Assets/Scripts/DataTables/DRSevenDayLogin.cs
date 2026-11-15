//------------------------------------------------------------
// 配置表：七日登录奖励
// 数据来源：Assets/StreamingAssets/LubanConfig/tbsevendaylogin.json
//------------------------------------------------------------

namespace CasualGame
{
    /// <summary>七日登录某一天的奖励；同一天可以配多行，界面会把它们并排显示。</summary>
    public class DRSevenDayLogin
    {
        public int Id { get; set; }

        /// <summary>第几天（1-7）。</summary>
        public int Day { get; set; }

        /// <summary>物品类型，见 <see cref="ItemType"/>。</summary>
        public int ItemType { get; set; }

        public int Count { get; set; }

        /// <summary>是否为无限体力奖励（此时 count 不生效）。</summary>
        public bool IsInfiniteEnergy { get; set; }

        /// <summary>无限体力的时长（分钟）。</summary>
        public int EnergyMinutes { get; set; }

        public int SortOrder { get; set; }
    }
}
