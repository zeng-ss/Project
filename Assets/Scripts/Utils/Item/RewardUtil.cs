using System.Collections.Generic;

namespace CasualGame
{
    /// <summary>
    /// 活动奖励的发放与显示：配置里 itemType=1 就是无限体力，数量即分钟数。
    /// </summary>
    public static class RewardUtil
    {
        /// <summary>发奖：体力加无限时长，其它进背包并刷新货币栏。</summary>
        public static void Grant(IEnumerable<KeyValuePair<int, int>> rewards)
        {
            if (rewards == null) return;

            foreach (var reward in rewards)
            {
                if (reward.Key == (int)ItemType.Energy)
                {
                    EnergyManager.AddUnlimitedMinutes(reward.Value);
                    continue;
                }

                ProxyManager.UserProxy.AddItem(reward.Key, reward.Value);
                ProxyManager.UserProxy.NotifyCurrency(reward.Key);
            }
        }

        /// <summary>角标文案：体力 30m、金币数量、道具 xN。</summary>
        public static string Describe(int itemType, int count)
        {
            if (itemType == (int)ItemType.Energy) return $"{count}m";
            return itemType == (int)ItemType.Coin ? count.ToString() : $"x{count}";
        }

        /// <summary>取第一个奖励，单格/扇区展示用。</summary>
        public static bool TryGetFirst(Dictionary<int, int> map, out KeyValuePair<int, int> reward)
        {
            reward = default;
            if (map == null || map.Count == 0) return false;

            foreach (var pair in map)
            {
                reward = pair;
                return true;
            }

            return false;
        }
    }
}
