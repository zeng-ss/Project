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
        private bool _goldReady;

        protected override string SpineAsset => "Spine_UI_Banner_PiggyBank_SkeletonData";

        protected override string SpineAniName
        {
            get
            {
                if (Activity is not PiggyBankActivity piggyBank) return NormalAnimation;

                bool hasCoin = piggyBank.CurrentCoinNum > 0;
                return piggyBank.IsFull ? FullAnimation : hasCoin ? NormalAnimation : EmptyAnimation;
            }
        }

        protected override float Scale => 0.16f;

        /// <summary>罐子骨架就绪后再建金币层，前后各一层，只建这一次。</summary>
        protected override void OnIconSpineReady()
        {
            if (_goldBack == null)
            {
                _goldBack = CreateGoldLayer("Gold_Back", 0);
                _goldFront = CreateGoldLayer("Gold_Front", IconSpine.transform.GetSiblingIndex() + 1);
                SetPosition(_goldBack.transform);
                SetPosition(_goldFront.transform);
                SetPosition(IconSpine.transform);
            }

            RefreshGoldLayers();
        }

        /// <summary>骨架已经初始化，刷新只切显隐/动画，不重新初始化。</summary>
        protected override void OnIconSpineRefreshed() => RefreshGoldLayers();

        private void RefreshGoldLayers()
        {
            bool hasCoin = Activity is PiggyBankActivity piggyBank && piggyBank.CurrentCoinNum > 0;

            _goldBack.gameObject.SetActive(hasCoin);
            _goldFront.gameObject.SetActive(hasCoin);
            if (!hasCoin)
            {
                _goldReady = false;
                return;
            }

            // 变成有金币时才播一次，之后刷新不重播
            if (_goldReady) return;

            _goldReady = true;
            SkeletonHelper.SetupSkeleton(_goldBack, GoldBackAnimation);
            SkeletonHelper.SetupSkeleton(_goldFront, GoldFrontAnimation);
        }

        private void SetPosition(Transform tran)
        {
            tran.transform.localPosition = new Vector3(tran.transform.localPosition.x, 184, 0);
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