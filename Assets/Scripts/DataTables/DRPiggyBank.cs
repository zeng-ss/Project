//------------------------------------------------------------
// 配置表：存钱罐档位
// 数据来源：Assets/StreamingAssets/LubanConfig/tbpiggybank.json
//------------------------------------------------------------

namespace CasualGame
{
    /// <summary>存钱罐购买档位：花钱直接拿走对应数量的金币。</summary>
    public class DRPiggyBank
    {
        public int Id { get; set; }
        public int CoinNum { get; set; }
        public string ProductId { get; set; }
        public int SortOrder { get; set; }
    }
}