using System;
using DG.Tweening;
using UnityEngine;

namespace CasualGame.CoffeeAway
{
    /// <summary>
    /// 钥匙表现：染色、待机自转、飞向锁、到达回调。
    /// 挂在 PF_PadlockKey 预制体上。
    /// </summary>
    public class PadlockKeyView : AttachPoolPrefabBase
    {
        [SerializeField] private Renderer[] renderers;

        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private MaterialPropertyBlock _mpb;
        private Tween _idleTween;
        private Tween _flyTween;

        public void Setup(Color color)
        {
            if (renderers == null || renderers.Length == 0) renderers = GetComponentsInChildren<Renderer>(true);
            _mpb ??= new MaterialPropertyBlock();

            foreach (Renderer r in renderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(_mpb);
                _mpb.SetColor(ColorId, color);
                _mpb.SetColor(BaseColorId, color);
                r.SetPropertyBlock(_mpb);
            }

            var vector3 = transform.localPosition;
            vector3.y = 3.3f;
            transform.localPosition = vector3;
            PlayIdleSpin();
        }

        private void PlayIdleSpin(float duration = 2.4f)
        {
            _idleTween?.Kill();
            _idleTween = transform.DOLocalRotate(new Vector3(0f, 360f, 0f), duration, RotateMode.LocalAxisAdd)
                .SetLoops(-1, LoopType.Restart)
                .SetEase(Ease.Linear);
        }

        public void StopIdle()
        {
            _idleTween?.Kill();
            _idleTween = null;
        }

        // 回池时把动画和姿势清干净，下次复用才不会是歪的/缩放的
        public override void DeSpawn()
        {
            base.DeSpawn();
            StopIdle();
            _flyTween?.Kill();
            _flyTween = null;
            transform.localRotation = Quaternion.identity;
            transform.localScale = Vector3.one;
        }

        public void FlyTo(Vector3 worldPos, Action onArrive, float duration = 2f)
        {
            StopIdle();
            _flyTween?.Kill();
            transform.SetParent(null, true);

            float scale = transform.localScale.x;
            _flyTween = DOTween.Sequence()
                .Append(transform.DOJump(worldPos, 5f, 1, duration).SetEase(Ease.Linear))
                .Join(transform.DOScale(scale * 2f, duration / 2))
                .Insert(duration / 2, transform.DOScale(scale, duration / 2))
                .OnComplete(() => onArrive?.Invoke());
        }

        private void OnDestroy()
        {
            _idleTween?.Kill();
            _flyTween?.Kill();
        }
    }
}