using Custom.Activity;
using Spine.Unity;
using UnityEngine;

namespace CasualGame
{
    public class PiggyBankActivityButton : ActivityButton
    {
        private const string EmptyAnimation = "Empty";
        private const string NormalAnimation = "Normal";
        private const string FullAnimation = "Full";
        private const string GoldBackAnimation = "Gold_Back";
        private const string GoldFrontAnimation = "Gold_Front";

        private SkeletonGraphic _goldBack;
        private SkeletonGraphic _goldFront;

        public override void Setup(IHomeActivity homeActivity)
        {
            // 名字 / 红点 / 锁罩走基类，否则按钮上会留着预制体的默认文字
            base.Setup(homeActivity);

            if (_goldBack == null)
            {
                _goldBack = CreateGoldLayer("Gold_Back", 0);
                _goldFront = CreateGoldLayer("Gold_Front", IconSpine.transform.GetSiblingIndex() + 1);
            }

            if (homeActivity is PiggyBankActivity piggyBank)
            {
                bool hasCoin = piggyBank.CurrentCoinNum > 0;

                _goldBack.gameObject.SetActive(hasCoin);
                _goldFront.gameObject.SetActive(hasCoin);
                if (hasCoin) SkeletonHelper.SetupSkeleton(_goldBack, GoldBackAnimation);
                SkeletonHelper.SetupSkeleton(IconSpine, piggyBank.IsFull ? FullAnimation : hasCoin ? NormalAnimation : EmptyAnimation);
                if (hasCoin) SkeletonHelper.SetupSkeleton(_goldFront, GoldFrontAnimation);
            }
            else
            {
                Debug.LogError("参数错误!!!");
            }
        }

        private SkeletonGraphic CreateGoldLayer(string layerName, int siblingIndex)
        {
            var source = (RectTransform)IconSpine.transform;
            var rect = new GameObject(layerName, typeof(RectTransform)).GetComponent<RectTransform>();

            rect.SetParent(source.parent, false);
            rect.anchorMin = source.anchorMin;
            rect.anchorMax = source.anchorMax;
            rect.pivot = source.pivot;
            rect.sizeDelta = source.sizeDelta;
            rect.anchoredPosition = source.anchoredPosition;
            rect.localScale = source.localScale;
            rect.SetSiblingIndex(siblingIndex);

            var graphic = rect.gameObject.AddComponent<SkeletonGraphic>();
            graphic.skeletonDataAsset = IconSpine.skeletonDataAsset;
            graphic.initialSkinName = "";
            graphic.startingLoop = true;
            graphic.raycastTarget = false;

            return graphic;
        }
    }
}