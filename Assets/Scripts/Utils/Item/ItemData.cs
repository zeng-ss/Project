using System;
using UnityEngine;

namespace CasualGame
{
    [Serializable]
    public class ItemData
    {
        public int id;
        public int num;

        public ItemData(int id)
        {
            this.id = id;
            num = 1;
            DrItem();
        }

        public ItemData(int id, int num)
        {
            this.id = id;
            this.num = num;
            DrItem();
        }

        [NonSerialized] private DRItem _drItem;

        private void DrItem()
        {
            _drItem ??= ProxyManager.UserProxy.ItemTables.GetDataById(id);

            if (_drItem != null) return;
            Log.Error(" cant find dr item id={0}", id);
            id = 1;
            _drItem = ProxyManager.UserProxy.ItemTables.GetDataById(id);
        }

        public void SetNum(int num)
        {
            this.num = num;
        }

        public string StyleNum()
        {
            return ItemUtils.GetNumByStyle(_drItem, num);
        }

        public string MultStyleNum()
        {
            return ItemUtils.GetMultNumByStyle(_drItem, num);
        }

        public string GetSpritePath() => BuildPath(GetIconName());

        /// <summary>单个图标：飞行特效、奖励飞入这类场景用，金币固定取单枚的那张。</summary>
        public string GetSingleSpritePath() => BuildPath(GetIconName(true));

        private static string BuildPath(string iconName) =>
            AtlasLoader.SpritePath + Constant.AtlasId.Item + "/" + iconName + ".png";

        /// <summary>
        /// 图标名。金币按数量分档（1 枚 Coin_1、≤200 Coin_2、再多 Coin_3）；
        /// forceFirst = true 时固定取配置里的第一张，不看数量。
        /// </summary>
        public string GetIconName(bool forceFirst = false)
        {
            string[] iconNames = _drItem.Icons.Split(',');

            int index = 0;
            if (!forceFirst && id == (int)ItemType.Coin)
            {
                index = num switch
                {
                    <= 1 => 1,
                    <= 200 => 2,
                    _ => 3
                } - 1;      // 配置里是 Coin_1..Coin_n，这里换成 0 基下标
            }

            return iconNames[Mathf.Clamp(index, 0, iconNames.Length - 1)];
        }
    }
}