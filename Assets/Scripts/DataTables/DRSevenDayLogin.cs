//------------------------------------------------------------
// 配置表：七日登录奖励
// 数据来源：Assets/StreamingAssets/LubanConfig/tbsevendaylogin.json
//------------------------------------------------------------

using System.Collections.Generic;
using Newtonsoft.Json;

namespace CasualGame
{
    public class DRSevenDayLogin
    {
        public int Id { get; set; }

        public int Day { get; set; }

        /// <summary>
        /// 奖励字典：物品类型 → 数量。类型 1 是体力，数量就是分钟数（无限体力），不需要额外字段。
        /// Luban 的 map 生成成 [[类型,数量],...]，用转换器读成字典。
        /// </summary>
        [JsonConverter(typeof(ArrayToDictionaryConverter<int, int>))]
        public Dictionary<int, int> RewardMap { get; set; } = new();

        public List<ItemData> ItemDatas
        {
            get
            {
                var items = new List<ItemData>(7);
                foreach (var pair in RewardMap)
                {
                    items.Add(new ItemData(pair.Key, pair.Value));
                }

                return items;
            }
        }
    }
}