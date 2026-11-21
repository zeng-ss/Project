//------------------------------------------------------------
// 配置表：幸运转盘奖励位
// 数据来源：Assets/StreamingAssets/LubanConfig/tbluckywheel.json
//------------------------------------------------------------

using System.Collections.Generic;
using Newtonsoft.Json;

namespace CasualGame
{
    public class DRLuckyWheel
    {
        public int Id { get; set; }

        /// <summary>抽中权重。</summary>
        public int Weight { get; set; }

        /// <summary>
        /// 奖励字典：物品类型 → 数量。类型 1 是体力，数量就是分钟数（无限体力）。
        /// 一个扇区可以配多个奖励，抽中后一起发。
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