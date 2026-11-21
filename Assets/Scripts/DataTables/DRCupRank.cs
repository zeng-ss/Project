using System.Collections.Generic;
using Newtonsoft.Json;

namespace CasualGame
{
    public class DRCupRank
    {
        public int Id { get; set; }

        public int Rank { get; set; }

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