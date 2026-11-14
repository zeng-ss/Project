using Spine;
using Spine.Unity;

namespace CasualGame
{
    public static class SkeletonHelper
    {
        public static void SetupSkeleton(SkeletonGraphic graphic, string animationName = null, bool loop = true)
        {
            graphic.gameObject.SetActive(true);
            graphic.Initialize(true);
            ApplyAtlasMaterial(graphic);
            SkeletonData data = graphic.Skeleton.Data;
            // 不传动画名（或名字不存在）时退回第一个；spine 4.1 的 FindAnimation(null) 会抛异常
            Animation animation = string.IsNullOrEmpty(animationName)
                ? data.Animations.Items[0]
                : data.FindAnimation(animationName) ?? data.Animations.Items[0];
            graphic.AnimationState.ClearTracks();
            graphic.Skeleton.SetToSetupPose();
            graphic.AnimationState.SetAnimation(0, animation, loop);
        }

        /// 套用图集自带材质
        private static void ApplyAtlasMaterial(SkeletonGraphic graphic)
        {
            var materials = graphic.skeletonDataAsset.atlasAssets[0].Materials.GetEnumerator();
            if (materials.MoveNext()) graphic.material = materials.Current;
        }
    }
}