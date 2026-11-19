using System.Collections.Generic;
using UnityEngine;

namespace CasualGame
{
    public class LuckyWheelSector : RewardCell
    {
        /// <summary>数字离图标的距离（图标半径 + 文字半高），保证朝向圆心时不压到轮盘边缘。</summary>
        [SerializeField] private float labelOffset = 70f;

        /// <summary>摆到转盘的某个方向并刷新奖励表现。</summary>
        public void Setup(DRLuckyWheel reward, Vector2 direction, float radius, AtlasLoader atlas)
        {
            var rect = (RectTransform)transform;
            rect.anchoredPosition = direction * radius;
            CountRect.anchoredPosition = -direction * labelOffset;

            var items = new List<ItemData>(reward.RewardMap.Count);
            foreach (KeyValuePair<int, int> pair in reward.RewardMap) items.Add(new ItemData(pair.Key, pair.Value));

            if (items.Count > 1)
            {
                // 多奖励用宝箱
                SetMultipleData(items, 3).Forget();
                return;
            }

            if (items.Count == 1) SetData(items[0], atlas, 0);
        }
    }
}