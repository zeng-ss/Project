//------------------------------------------------------------
// 配置表：顶部横条活动（头盔连赢）阶段与奖励
// 数据来源：Assets/StreamingAssets/LubanConfig/tbtopactivity.json
//------------------------------------------------------------

using System.Collections.Generic;
using Newtonsoft.Json;

namespace CasualGame
{
    public class DRTopActivity
    {
        public int Id { get; set; }

        /// <summary>第几阶段，从 1 开始，递增。</summary>
        public int Stage { get; set; }

        /// <summary>达成该阶段需要的头盔数。</summary>
        public int NeedHelmet { get; set; }

        /// <summary>
        /// 奖励字典：物品类型 → 数量。类型 1 是体力，数量就是分钟数（无限体力）。
        /// 一个阶段可以配多个奖励，领取时一起发。
        /// </summary>
        [JsonConverter(typeof(ArrayToDictionaryConverter<int, int>))]
        public Dictionary<int, int> RewardMap { get; set; } = new();

        private List<ItemData> _itemDatas;

        public List<ItemData> ItemDatas
        {
            get
            {
                if (_itemDatas == null)
                {
                    _itemDatas = new List<ItemData>(7);
                    foreach (var pair in RewardMap)
                    {
                        _itemDatas.Add(new ItemData(pair.Key, pair.Value));
                    }
                }

                return _itemDatas;
            }
        }
    }
}