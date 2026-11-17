using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Framework;
using Spine.Unity;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Unity.VisualScripting;

namespace CasualGame
{
    public class RewardCell : AttachPoolPrefabBase
    {
        [SerializeField] private Image mIcon;
        [SerializeField] private TextMeshProUGUI mCount;
        [SerializeField] private SkeletonGraphic treasureGraphic;
        private Button _showRewardPanelBtn;

        private string SpineAsset => "Treasure";

        public void SetData(ItemData data, AtlasLoader atlasLoader, int coinIdx = 1)
        {
            treasureGraphic?.gameObject.SetActive(false);
            mCount.text = data.StyleNum();
            if (data.id == (int)ItemType.Coin)
            {
                if (coinIdx == 1) mIcon.rectTransform.sizeDelta = new Vector2(270, 150);
                atlasLoader.LoadSprite(mIcon, data.GetSpritePath(coinIdx));
            }
            else
            {
                atlasLoader.LoadSprite(mIcon, data.GetSpritePath());
            }
        }

        public async UniTaskVoid SetMultipleData(List<ItemData> data, int rank = 0)
        {
            mCount?.gameObject.SetActive(false);
            mIcon?.gameObject.SetActive(false);
            var address = rank switch
            {
                >= 1 and <= 2 => $"{SpineAsset}{rank}",
                >= 3 and <= 10 => $"{SpineAsset}{3}",
                _ => $"{SpineAsset}{4}"
            };

            var spineAsset = await GameRoot.Res.LoadAsset<SkeletonDataAsset>(address);
            if (spineAsset == null)
            {
                Debug.LogError($"[RewardCell] 刷新失败: {SpineAsset}");
                return;
            }

            treasureGraphic.skeletonDataAsset = spineAsset;
            SkeletonHelper.SetupSkeleton(treasureGraphic, "Icon");

            if (_showRewardPanelBtn == null) _showRewardPanelBtn = transform.GetChild(0).AddComponent<Button>();
            _showRewardPanelBtn.onClick.RemoveAllListeners();
            _showRewardPanelBtn.onClick.AddListener(() => RewardPreviewPanel.Show((RectTransform)transform, data));
        }
    }
}