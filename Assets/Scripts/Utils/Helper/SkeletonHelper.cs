using System;
using System.Collections.Generic;
using Spine;
using Spine.Unity;
using UnityEngine;

namespace CasualGame
{
    public static class SkeletonHelper
    {
        /// <summary>图集材质 → 转成 UI 用的运行时副本，避免每次刷新都新建。</summary>
        private static readonly Dictionary<Material, Material> _uiMaterials = new();

        private const string GraphicShaderName = "Spine/SkeletonGraphic";

        /// <summary>
        /// 播放单个动画（基础接口）
        /// </summary>
        public static void SetupSkeleton(SkeletonGraphic graphic, string animationName = null, bool loop = true)
        {
            graphic.gameObject.SetActive(true);
            graphic.Initialize(true);
            ApplyAtlasMaterial(graphic);
            PlayAnimation(graphic, animationName, loop);
        }

        /// <summary>
        /// 只切换动画，不重新初始化骨架/材质。已经 Setup 过的骨架刷新时用这个。
        /// </summary>
        public static void PlayAnimation(SkeletonGraphic graphic, string animationName = null, bool loop = true)
        {
            if (graphic == null || graphic.Skeleton == null) return;

            graphic.gameObject.SetActive(true);
            SkeletonData data = graphic.Skeleton.Data;
            Spine.Animation animation = string.IsNullOrEmpty(animationName)
                ? data.Animations.Items[0]
                : data.FindAnimation(animationName) ?? data.Animations.Items[0];

            graphic.AnimationState.ClearTracks();
            graphic.Skeleton.SetToSetupPose();
            graphic.AnimationState.SetAnimation(0, animation, loop);
        }

        /// <summary>
        /// 播放连续动画：先播放前置动画（不循环），播完后自动衔接后续动画（循环）。
        /// 并支持在前置动画播放结束时触发回调。
        /// </summary>
        /// <param name="graphic">目标 SkeletonGraphic</param>
        /// <param name="firstAnimName">第一个播放的动画（如 "Open" 或 "In"）</param>
        /// <param name="loopAnimName">第二个循环播放的动画（如 "Idle" 或 "Loop"）</param>
        /// <param name="onFirstAnimComplete">第一个动画播放完毕时的回调</param>
        public static void PlaySequence(SkeletonGraphic graphic, string firstAnimName, string loopAnimName,
            Action onFirstAnimComplete = null)
        {
            graphic.gameObject.SetActive(true);
            graphic.Initialize(true);
            ApplyAtlasMaterial(graphic);

            SkeletonData data = graphic.Skeleton.Data;
            Spine.Animation firstAnim = data.FindAnimation(firstAnimName);
            Spine.Animation loopAnim = data.FindAnimation(loopAnimName);

            if (firstAnim == null || loopAnim == null)
            {
                Debug.LogError(
                    $"[Spine] 找不到指定的动画: 第一个 '{firstAnimName}' ({(firstAnim == null ? "丢失" : "存在")}), 第二个 '{loopAnimName}' ({(loopAnim == null ? "丢失" : "存在")})");
                return;
            }

            graphic.AnimationState.ClearTracks();
            graphic.Skeleton.SetToSetupPose();

            // 1. 播放第一个动画
            TrackEntry entry = graphic.AnimationState.SetAnimation(0, firstAnim, false);

            // 2. 绑定完成回调
            if (onFirstAnimComplete != null)
            {
                // 注意：使用 Lambda 表达式会导致闭包。
                // 动画完整播完一次会自动解绑，一般情况下没问题。
                // 若遇到特殊重复触发问题，可改为独立的方法并在触发后手动 -=。
                entry.Complete += (t) => { onFirstAnimComplete.Invoke(); };
            }

            // 3. 排队播放循环动画
            graphic.AnimationState.AddAnimation(0, loopAnim, true, 0f);
        }

        /// <summary>
        /// 套用图集自带材质。
        /// 图集里常同时带一个 Multiply 之类的混合模式变体（做遮罩用），直接取第一个会拿到它；
        /// 另外素材包的材质多半是给 MeshRenderer 的 Spine/Skeleton，放到 SkeletonGraphic 上会渲染成黑底，
        /// 这里统一换成 SkeletonGraphic 的 shader。
        /// </summary>
        private static void ApplyAtlasMaterial(SkeletonGraphic graphic)
        {
            Material source = null;

            foreach (Material material in graphic.skeletonDataAsset.atlasAssets[0].Materials)
            {
                if (material == null) continue;
                source ??= material;

                if (material.shader != null && material.shader.name.Contains("Multiply")) continue;

                source = material;
                break;
            }

            if (source == null) return;

            graphic.material = ToGraphicMaterial(source);
        }

        private static Material ToGraphicMaterial(Material source)
        {
            if (source.shader.name == GraphicShaderName) return source;

            if (_uiMaterials.TryGetValue(source, out Material cached) && cached != null) return cached;

            Shader shader = Shader.Find(GraphicShaderName);
            if (shader == null) return source;

            var uiMaterial = new Material(source) { shader = shader };
            if (uiMaterial.HasProperty("_StraightAlphaInput")) uiMaterial.SetFloat("_StraightAlphaInput", 1f);
            uiMaterial.EnableKeyword("_STRAIGHT_ALPHA_INPUT");

            _uiMaterials[source] = uiMaterial;
            return uiMaterial;
        }
    }
}