using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using Framework;
using Spine.Unity;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Unity.VisualScripting;
using Sequence = DG.Tweening.Sequence;

namespace CasualGame
{
    public class RewardCell : AttachPoolPrefabBase
    {
        [SerializeField] private Image mIcon;
        [SerializeField] private TextMeshProUGUI mCount;
        [SerializeField] private SkeletonGraphic treasureGraphic;
        private Button _showRewardPanelBtn;


        private string SpineAsset => "Treasure";

        /// 数量文字，外部要让它保持正立时用 
        public RectTransform CountRect => (RectTransform)mCount.transform;

        public void SetData(ItemData data, AtlasLoader atlasLoader)
        {
            treasureGraphic?.gameObject.SetActive(false);
            // 池子复用时可能是从「宝箱」状态切回来的，图标和数量要重新打开
            mIcon.gameObject.SetActive(true);
            mCount?.gameObject.SetActive(true);
            _showRewardPanelBtn?.onClick.RemoveAllListeners();
            if (mCount != null) mCount.text = data.StyleNum();

            // 金币显示哪一档由 ItemData.GetSpritePath() 按数量决定
            atlasLoader.LoadSprite(mIcon, data.GetSpritePath());
        }

        public async UniTaskVoid SetMultipleData(List<ItemData> data, int rank = 2)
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
            //SkeletonHelper.SetupSkeleton(treasureGraphic, rank == 2 ? "Close_Full" : "Icon");
            SkeletonHelper.SetupSkeleton(treasureGraphic, "Icon");

            if (_showRewardPanelBtn == null) _showRewardPanelBtn = transform.GetChild(0).AddComponent<Button>();
            _showRewardPanelBtn.onClick.RemoveAllListeners();
            _showRewardPanelBtn.onClick.AddListener(() => RewardPreviewPanel.Show((RectTransform)transform, data));
        }

        public void MoveToTarget(Vector3 startPos, Vector3 targetPos, float delay, float duration = 0.3f,
            System.Action onComplete = null)
        {
            var rect = (RectTransform)transform;
            rect.DOKill();
            rect.localPosition = startPos;
            rect.localScale = Vector3.zero;

            Sequence sequence = DOTween.Sequence().SetDelay(delay);
            sequence.Append(rect.DOScale(Vector3.one, duration).SetEase(Ease.OutBack));
            sequence.Join(rect.DOLocalMove(targetPos, duration).SetEase(Ease.OutCubic));
            if (onComplete != null) sequence.OnComplete(() => onComplete.Invoke());
        }
    }
}