using DG.Tweening;
using UnityEngine;

namespace CasualGame.CoffeeAway
{
    /// <summary>
    /// 车辆表现模块
    /// </summary>
    public partial class Vehicle
    {
        [SerializeField] private ParticleSystem m_HideUnlock;
        [SerializeField] private GameObject m_OutLine;

        private Tween m_IdleTween;
        private bool _wantIdle; // 进场动画期间前置车辆也需呼吸，但呼吸必须等进入容器动画完成后再启动
        private bool _popping; // 补位弹出（0→1 放大）期间先不起呼吸

        public void SetFront(bool active)
        {
            m_OutLine?.SetActive(active);
            _wantIdle = active;
            if (active)
            {
                // 仍在进场动画中（OnRoad/Entering）时只记录意愿，等状态切到 InHolder 再呼吸
                if (IsState(VehicleState.InHolder)) DoIdle();
            }
            else
            {
                StopIdle();
            }
        }

        private void DoIdle()
        {
            // 补位弹出（从 0 放大）期间不呼吸，等弹出播完再起
            if (_popping) return;
            if (m_IdleTween != null && m_IdleTween.IsActive()) return;
            m_IdleTween = transform.DOScale(1.05f, 1f).SetLoops(-1, LoopType.Yoyo);
        }

        private void StopIdle()
        {
            if (m_IdleTween == null) return;
            m_IdleTween.Kill();
            m_IdleTween = null;
            // 呼吸动画被中断（如容器完成）时，把缩放平滑还原到 1，避免停在中间值
            if (!Mathf.Approximately(transform.localScale.x, 1f))
            {
                transform.DOScale(Vector3.one, 0.05f).SetEase(Ease.OutQuad);
            }
        }

        // 状态机切到 InHolder 时由 ChangeState 回调：进场动画完成后再启动呼吸
        private void StartIdleIfWanted()
        {
            if (_wantIdle && IsState(VehicleState.InHolder)) DoIdle();
        }

        // 缩放消失动画，播完回调回收
        public void DoScaleAni()
        {
            transform.DOKill(true);
            transform.DOScale(Vector3.zero, 0.2f).SetEase(Ease.InBack).OnComplete(() =>
            {
                SpawnFactory.VehiclePool.DeSpawn(this);
            });
        }

        public void RefreshRenderLayer() => ApplyRenderLayer();

        #region 锁链钥匙

        private PadlockKeyView _keyView;

        public bool HasKey => _keyView != null;

        private void AttachKeyIcon()
        {
            // 先把自己旧的那把还回池，保证一个杯子只挂一把
            ClearKeyIcon();

            _keyView = SpawnFactory.HolderPool.Spawn<PadlockKeyView>(SpawnFactory.PADLOCK_KEY_IDX, transform);
            _keyView?.Setup(SpawnFactory.GetColor(KeyColor));
        }

        /// <summary>
        /// 把钥匙还回池（只会还一次）：之前解绑时没有把 _keyView 置空，
        /// 同一个钥匙会被重复塞进池里，之后两次 Spawn 拿到同一把，
        /// 结果就是"问号杯上没有钥匙"和"没点出去钥匙就自己飞走"。
        /// </summary>
        private void ClearKeyIcon()
        {
            if (!HasKey) return;

            PadlockKeyView key = _keyView;
            _keyView = null;
            if (key != null) SpawnFactory.HolderPool.DeSpawn(key);
        }

        public void ReleaseKey(Vector3 targetPosition, System.Action onArrive)
        {
            if (!HasKey) return;

            PadlockKeyView key = _keyView;
            _keyView = null;
            key.FlyTo(targetPosition, () =>
            {
                onArrive?.Invoke();
                if (key != null) SpawnFactory.HolderPool.DeSpawn(key);
            });
        }

        /// <summary>问号杯揭开换成新对象时，把钥匙状态和图标交接过去，别让玩家丢钥匙。</summary>
        protected void TransferKeyTo(Vehicle other)
        {
            if (other == null) return;

            other.CarriesKey = CarriesKey;
            other.KeyColor = KeyColor;
            if (!CarriesKey) return;

            // 新杯子重建图标（重新走池），旧杯子的直接回收
            other.AttachKeyIcon();
            ClearKeyIcon();
        }

        #endregion

        public void SetVisible(bool visible)
        {
            _cachedRenderers ??= GetComponentsInChildren<Renderer>(true);
            foreach (Renderer r in _cachedRenderers)
            {
                // 粒子（解锁特效）不参与显隐
                if (r is ParticleSystemRenderer) continue;
                r.enabled = visible;
            }
        }

        private Renderer[] _cachedRenderers;

        private void ApplyRenderLayer()
        {
            int layer = CoffeeAwayGame.Instance?.Core?.GetVehicleRenderLayer(this)
                        ?? Constant.Layer.DefaultLayerId;
            gameObject.SetLayerRecursively(layer);
        }

        public void ShowUnlock()
        {
            if (m_HideUnlock == null)
            {
                Log.Error("Hide unlock component is invalid.");
                return;
            }

            m_HideUnlock.gameObject.SetActive(true);
            m_HideUnlock.Play();
        }

        private void ResetView()
        {
            StopIdle();
            _wantIdle = false;
            transform.DOKill(true);
            m_PopTween?.Kill();
            m_PopTween = null;
            _popping = false;
            transform.localScale = Vector3.one;
            m_HideUnlock?.gameObject.SetActive(false);
            // 回收时把显隐恢复，否则在隧道里被藏起来的杯子复用到普通容器会一直看不见
            SetVisible(true);
            // 钥匙图标不能跟着复用走
            ClearKeyIcon();
        }
    }
}