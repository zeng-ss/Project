//------------------------------------------------------------
// 配置表：幸运转盘奖励位
// 数据来源：Assets/StreamingAssets/LubanConfig/tbluckywheel.json
//------------------------------------------------------------

namespace CasualGame
{
    /// <summary>转盘一个扇区的奖励，weight 为抽中权重。</summary>
    public class DRLuckyWheel
    {
        public int Id { get; set; }
        public int ItemType { get; set; }
        public int Count { get; set; }
        public int Weight { get; set; }

        /// <summary>是否为无限体力奖励（此时 count 不生效）。</summary>
        public bool IsInfiniteEnergy { get; set; }

        /// <summary>无限体力的时长（分钟）。</summary>
        public int EnergyMinutes { get; set; }
    }
}
