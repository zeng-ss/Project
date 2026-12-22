using System;
using UnityEngine;
using UnityEngine.UI;

namespace CasualGame
{
    /// <summary>
    /// 把普通 ParticleSystem 的粒子画到 UI 网格上（不走 UIParticle 插件）。
    /// 用法：和 ParticleSystem 挂在同一个节点上，粒子系统在 Inspector 里照常配
    /// （本地空间模拟、单位即 UI 像素），ParticleSystemRenderer 关掉，只由这个 Graphic 输出四边形。
    /// 节点自身的 localScale 可以整体缩放粒子（描边/大小随之等比）。
    /// </summary>
    [RequireComponent(typeof(ParticleSystem))]
    public class UiParticleGraphic : MaskableGraphic
    {
        /// <summary>整体视觉缩放（不动 transform.localScale，避免和粒子系统自身缩放叠加）</summary>
        [SerializeField] private float _sizeScale = 1f;

        private ParticleSystem _ps;
        private ParticleSystem.Particle[] _buffer = Array.Empty<ParticleSystem.Particle>();

        protected override void Awake()
        {
            base.Awake();
            _ps = GetComponent<ParticleSystem>();
            raycastTarget = false;

            // 自带的粒子渲染器会再画一份到世界空间（被 UI 盖住），关掉
            ParticleSystemRenderer psRenderer = GetComponent<ParticleSystemRenderer>();
            if (psRenderer != null) psRenderer.enabled = false;
        }

        public void Play()
        {
            _ps.Play();
            SetVerticesDirty();
        }

        public void SetSizeScale(float scale)
        {
            if (Mathf.Approximately(_sizeScale, scale)) return;
            _sizeScale = scale;
            SetVerticesDirty();
        }

        public void StopAndClear()
        {
            _ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            SetVerticesDirty();
        }

        private void LateUpdate()
        {
            // 粒子还在飞就每帧重建网格；停了但还残留最后一帧时也要再刷一次清掉
            if (_ps.particleCount > 0 || _ps.IsAlive(true)) SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_ps == null) return;

            int count = _ps.particleCount;
            if (count == 0) return;

            if (_buffer.Length < count) _buffer = new ParticleSystem.Particle[count];
            count = _ps.GetParticles(_buffer, count);

            bool worldSpace = _ps.main.simulationSpace == ParticleSystemSimulationSpace.World;

            for (int i = 0; i < count; i++)
            {
                ParticleSystem.Particle p = _buffer[i];
                float size = p.GetCurrentSize(_ps);
                if (size <= 0.01f) continue;

                Color32 color = p.GetCurrentColor(_ps);
                float half = size * 0.5f * _sizeScale;
                float rad = p.rotation * Mathf.Deg2Rad;
                float cos = Mathf.Cos(rad);
                float sin = Mathf.Sin(rad);

                // 世界空间模拟的粒子（拖尾）会留在原地，这里换算回本地坐标再乘缩放
                Vector3 pos = worldSpace ? transform.InverseTransformPoint(p.position) : p.position;
                pos *= _sizeScale;
                Vector3 right = new Vector3(cos, sin) * half;
                Vector3 up = new Vector3(-sin, cos) * half;

                int start = vh.currentVertCount;
                vh.AddVert(pos - right - up, color, new Vector2(0f, 0f));
                vh.AddVert(pos - right + up, color, new Vector2(0f, 1f));
                vh.AddVert(pos + right + up, color, new Vector2(1f, 1f));
                vh.AddVert(pos + right - up, color, new Vector2(1f, 0f));
                vh.AddTriangle(start, start + 1, start + 2);
                vh.AddTriangle(start, start + 2, start + 3);
            }
        }
    }
}
