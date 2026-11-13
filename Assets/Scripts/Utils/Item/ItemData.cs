using System;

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

        public string StyleNum()
        {
            return ItemUtils.GetNumByStyle(_drItem, num);
        }

        public string MultStyleNum()
        {
            return ItemUtils.GetMultNumByStyle(_drItem, num);
        }

        public string GetSpritePath(int index = 0)
        {
            string assetPath = AtlasLoader.SpritePath + Constant.AtlasId.Item + "/" + GetIconName(index) + ".png";
            return assetPath;
        }

        public string GetIconName(int index = 0)
        {
            string[] iconNames = _drItem.Icons.Split(",");
            return iconNames[index];
        }
    }
}