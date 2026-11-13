using System.Collections.Generic;
using System.Linq;
using System;

namespace CasualGame
{
    public static class ItemUtils
    {
        /// <summary>
        /// 获取Item的数量文本
        /// </summary>
        public static string GetNumByStyle(DRItem item, int num)
        {
            if (item == null) return num.ToString();

            ItemShowStyle style = item.GetItemShowStyle();
            return style switch
            {
                ItemShowStyle.Add or ItemShowStyle.Mult => $"x{num}",
                ItemShowStyle.Time => GetDurationTxt(num),
                ItemShowStyle.Empty => num.ToString(),
                _ => ""
            };
        }

        public static string GetMultNumByStyle(DRItem item, int num)
        {
            ItemShowStyle style = item.GetItemShowStyle();
            return style switch
            {
                ItemShowStyle.Time => GetDurationTxt(num),
                ItemShowStyle.Add => $"x{num}",
                _ => $"x{num}"
            };
        }

        /// <summary>
        /// 获取时间长度
        /// </summary>
        private static string GetDurationTxt(int num)
        {
            var durationMin = num / 60;
            int hour = durationMin / 60;
            int min = durationMin % 60;
            if (hour > 0)
            {
                if (min > 0)
                {
                    return $"{hour}h{min}m";
                }

                return $"{hour}h";
            }

            return $"{min}m";
        }

        public static List<ItemData> GetItems(string rewardStr, bool removeRepeat = false)
        {
            List<ItemData> retList = new List<ItemData>();

            if (rewardStr == "-1" || rewardStr == "-1.0" || string.IsNullOrEmpty(rewardStr)) //空数据
            {
                return retList;
            }

            try
            {
                string[] rewards = rewardStr.Split(';');

                foreach (var reward in rewards)
                {
                    string[] rewardItem = reward.Split(',');

                    ItemData item = new ItemData(int.Parse(rewardItem[0]), int.Parse(rewardItem[1]));
                    retList.Add(item);
                }

                return removeRepeat ? GetItemsByFilter(retList) : retList;
            }
            catch (Exception ex)
            {
                Log.Error("解析异常 ex:{0}   reward:{1}", ex.Message, rewardStr);

                return retList;
            }
        }

        /// <summary>
        /// 过滤重复奖励
        /// </summary>
        /// <param name="items"></param>
        private static List<ItemData> GetItemsByFilter(List<ItemData> items)
        {
            Dictionary<int, ItemData> allItems = new Dictionary<int, ItemData>();
            foreach (var item in items)
            {
                if (!allItems.TryGetValue(item.id, out var itemData))
                {
                    allItems.Add(item.id, item);
                }
                else
                {
                    itemData.num += item.num;
                }
            }

            return allItems.Values.ToList();
        }
    }
}