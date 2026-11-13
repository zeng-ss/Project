using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.Serialization;

namespace CasualGame
{
    public class RewardCell : AttachPoolPrefabBase
    {
        [FormerlySerializedAs("m_Icon")] [SerializeField]
        private Image mIcon;

        [FormerlySerializedAs("m_Count")] [SerializeField]
        private TextMeshProUGUI mCount;

        public void SetData(ItemData data, AtlasLoader atlasLoader)
        {
            mCount.text = data.StyleNum();
            if (data.id == (int)ItemType.Coin)
            {
                mIcon.rectTransform.sizeDelta = new Vector2(270, 150);
                atlasLoader.LoadSprite(mIcon, data.GetSpritePath(1));
            }
            else
            {
                atlasLoader.LoadSprite(mIcon, data.GetSpritePath());
            }
        }
    }
}